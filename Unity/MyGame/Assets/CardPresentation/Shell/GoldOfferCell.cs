// GoldOfferCell.cs — 会话447（SHELL-SHOP-001 续）：Gold Tab 真页的独立格子 builder —— 原版 `InApp Shop Container`（`InAppOfferContainer`）。
//
// ============================ 原版真值（d:/2 prefab 实读）============================
//  · 来源：`d:/2/新解包资源/assets_full/bundle_menus_assets_all/GameObject/InApp Shop Container.json` + 其 MB；
//    `menu_dump.py bundle_menus_assets_all "InApp Shop Container" --depth 8 --root-size 372.9x427.9 --relative --no-sprite`
//    （以 Flexible `itemSize 372.9×427.9` 归一 · 左上原点 y 向下；模板自带的示例字 '2000 Gold' / 'Gold Item' / '$19.99'）：
//      根 `InApp Shop Container`           0,0→372.9,427.9        FlexibleLayoutSizeOption,InAppOfferContainer
//        raycast target                     0,0→372.9,427.9        透明 EverguildButton（整格；OnClick → 原版开 offer Popup）
//        background                         0,0→372.9,427.9        Image（运行期 BackgroundImage；模板无图）
//          foreground                       0,0→372.9,427.9        Image Simple+preserveAspect（运行期 ForegroundImage；模板无图）
//          name-bg                          2.5,270.2→370.1,428.9  无图黑底 alpha 0.431
//            name                           13.5,275.6→359.1,329.6 fs42/base46 auto[10~42] Left/Capline 白 字距-3 NoWrap → nameText
//            subtitle                       13.5,325.6→359.1,360.6 fs34/base36 auto[10~34] Left/Midline 灰(0.717,0.717,0.717,1) 折行1 → categoryText
//            Price Display Button           11.3,364.6→261.2,421.3 249.88×56.66 PriceDisplayButton
//              Generic UI Button            11.3,364.6→261.2,421.3 `40K_button` Simple+preserveAspect 色(0.902,0.637,0.18,1)（SpriteSwap）→ 原版 target
//                Button Text                INACT（坏样板，不抄）
//                Price Display              20.8,369.9→249.8,416.8 229.00×46.88 HLG spacing0 ctrlW0 ctrlH1 align=4(MiddleCenter) ARF 宽控高 4.8848 · PriceDisplay
//                  icon                     INACT/0×0（真钱走文本重载 icon=null ⇒ 本 build 不建）
//                  text                     模板 '300,00' fs44.9/base39 auto[12~54] Center/Capline 白 NoWrap CSF h:Preferred
//            WebShop Button Square Variant   273.4,364.3→359.1,421.3 —— 真钱外链钮；`InAppOfferContainer.OnInitialize` 调 `OfferAllowsShow(false)`，本页不建（⛔ 不跳真钱网页）
//          Offer Price Discount Badge       221.6,220.2→372.6,371.2 rot-8.6° `40k_OfferBadge` + Previous Price / '$19.99' → 仅 iapData 折扣时由 Refresh 打开 ⇒ 无数据不建
//          Badge (On Offer!)                0,0.9→274.1,66.7 `WF_Special offer_Value` 'On Offer!' → 仅折扣时 ⇒ 不建
//          TimedOffer / New                 INACT（-174 模板位）⇒ 不建
//  · 反编译 `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/InAppOfferContainer.cs`：
//      OnInitialize：nameText.text = offer name；categoryText.text = GetLabel(SubTitle)；foreground/background = LoadAsset(ForegroundImage/BackgroundImage)；
//      Refresh：priceDisplayButton.Setup(offer)；previousPriceGO/onOfferLabel 由 iapData 折扣开关决定（无折扣/无 IAP 数据 ⇒ SetActive(false)）。
//      OnClick：OpenWindow(GetComponentReference(Popup))。
//  · 反编译 `PriceDisplayButton.cs:52-145`：真钱 → `iapData = shopElement.GetIapData()`；null ⇒ `priceDisplay.Setup("--")`（无图标）+ `Interactable = flag && iapData != null = false`。
//
// ============================ 我们的接线（如实标）============================
//  · 只由 `ShopTabPage.BuildGrid` 在 `Builder == GoldInAppOfferCell` 的页（生产 `store.gold`）调用；节名 `InAppShopContainer_<i>`。
//    与 Catalog `BuildCell` / Packs `BoosterOfferCell` 彻底分家。⛔ 不把 CardShop 模板拉来画金币包。
//  · 整卡 `raycast target` → `onWholeClick`（`ShopTabPage.RequestGoldInfo`：原版 OnClick→Popup；离线 Gold 详情弹窗未复刻，当前只记请求+出声，如实列缺口）。
//    价钮 Hit → `onPriceClick`（`ShopTabPage.ClickOfferPrice → Buy → RefusePriceNotPayable`：真钱无 IAP ⇒ BuyRealMoney，不扣款/不支付/不入库）。
//    队列：视觉 Bg3023 < Foreground3024 < NameBg3025 < Name3026 < Subtitle3027 < PriceBg3029 < PriceText3031 < 整卡命中3032 < 价钮命中3033（与 BoosterOfferCell 同段；PointerLayer 取队列最高）。
//  · 价格文字 / 灰硬禁唯一来源 = `ShopPriceRules` + `ShopTabPage.PriceTextOf/PriceButtonBlocked`（⛔ 不在此另写一套价规）。
//  · 缺图（production：BackgroundArt=Art=null 因金包艺术本地无导出）⇒ 不建 background/foreground 节点，⛔ 不画灰板/别的图冒充；name-bg 黑半透明条仍按原版几何画。
//  · 🔶 自己设计（非原版）：整卡点击在离线只出声（原版开 Popup）；Popup/WebShop/折扣角/On Offer 在无远程数据时一律不建（见上）。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🆕 会话447：原版 `InApp Shop Container`（`InAppOfferContainer`）独立 builder —— Gold Tab 真页专用。判据/自设计 → 文件头。</summary>
    public static class GoldOfferCell
    {
        // ---- 原版几何（372.9×427.9 归一；相对格左上角、y 向下，逐字出 InApp Shop Container dump）----
        public const float RootW = 372.9f, RootH = 427.9f;
        public static readonly PxRect RaycastTargetRect = new PxRect(0f, 0f, 372.9f, 427.9f);
        public static readonly PxRect BackgroundRect = new PxRect(0f, 0f, 372.9f, 427.9f);
        /// <summary>注意：InApp 族的 foreground 与 Booster Offer Container **不同** —— 归一是整格 0,0→372.9×427.9（不是 -11.3,-34→383.9,419.5）。</summary>
        public static readonly PxRect ForegroundRect = new PxRect(0f, 0f, 372.9f, 427.9f);
        public static readonly PxRect NameBgRect = new PxRect(2.5f, 270.2f, 370.1f, 428.9f);
        public static readonly PxRect NameRect = new PxRect(13.5f, 275.6f, 359.1f, 329.6f);
        public static readonly PxRect SubtitleRect = new PxRect(13.5f, 325.6f, 359.1f, 360.6f);
        public static readonly PxRect PriceButtonRect = new PxRect(11.3f, 364.6f, 261.2f, 421.3f);
        public static readonly PxRect PriceDisplayRect = new PxRect(20.8f, 369.9f, 249.8f, 416.8f);
        /// <summary>原版 WebShop Button Square Variant（真钱外链）。`OfferAllowsShow(false)` / 离线无真钱外链 ⇒ 不建；仅作真值留档。</summary>
        public static readonly PxRect WebShopButtonRect = new PxRect(273.4f, 364.3f, 359.1f, 421.3f);

        // ---- 原版字号/颜色（InApp Shop Container 归一 dump 字面量）----
        public const float NameFs = 42f, NameBase = 46f, NameMin = 10f, NameMax = 42f, NameCharSpacing = -3f;
        public const float SubtitleFs = 34f, SubtitleBase = 36f, SubtitleMin = 10f, SubtitleMax = 34f;
        /// <summary>⚠️ InApp 族价格文字四格与 Booster Offer 族不同：fs44.9 / base39 / auto[12~54]（Booster 族是 40/39/[13.46~40]）。</summary>
        public const float PriceFs = 44.9f, PriceBase = 39f, PriceMin = 12f, PriceMax = 54f;
        public const float NameBgAlpha = 0.431f;
        public static readonly Color NameColor = new Color(1f, 1f, 1f, 1f);
        public static readonly Color SubtitleColor = new Color(0.717f, 0.717f, 0.717f, 1f);
        public static readonly Color PriceTextColor = new Color(1f, 1f, 1f, 1f);
        public static readonly Color PriceButtonTint = new Color(0.902f, 0.637f, 0.18f, 1f);   // `40K_button` 的 m_Color（= ShopTabPage.PriceTint）
        public const string PriceButtonArt = "40K_button";

        // ---- 渲染队列（页内 3020–3033，与 BoosterOfferCell 同段；两族不同页不共页）----
        public const int QGoldBg = 3023, QGoldForeground = 3024, QGoldNameBg = 3025, QGoldName = 3026, QGoldSubtitle = 3027,
                         QGoldPriceBg = 3029, QGoldPriceText = 3031, QGoldHitWhole = 3032, QGoldPriceHit = 3033;

        static bool _artGapNoted;

        static PxRect Map(PxRect cell, PxRect inner)
        {
            float sx = cell.W / RootW, sy = cell.H / RootH;
            if (Mathf.Abs(sx - 1f) < 1e-4f && Mathf.Abs(sy - 1f) < 1e-4f)
                return new PxRect(cell.x1 + inner.x1, cell.y1 + inner.y1, cell.x1 + inner.x2, cell.y1 + inner.y2);
            return new PxRect(cell.x1 + inner.x1 * sx, cell.y1 + inner.y1 * sy, cell.x1 + inner.x2 * sx, cell.y1 + inner.y2 * sy);
        }

        /// <summary>自检用：缺艺术资源缺口说明是否已出过一次声（不是失败）。</summary>
        public static bool ArtGapNotedForTest { get { return _artGapNoted; } }
        public static void ResetArtGapNoteForTest() { _artGapNoted = false; }

        /// <summary>建一格 `InApp Shop Container`。
        /// <param name="priceText">价签文字（`ShopTabPage.PriceTextOf`：真钱未知 IAP ⇒ `--`）。</param>
        /// <param name="priceBlocked">价钮是否硬禁（`ShopTabPage.PriceButtonBlocked`：真钱无 IAP ⇒ true）。</param>
        /// <param name="onWholeClick">整卡透明命中 → `ShopTabPage.RequestGoldInfo`。</param>
        /// <param name="onPriceClick">价钮命中 → `ShopTabPage.ClickOfferPrice`（硬禁时不会派发；直调仍由数据层拒）。</param>
        public static void Build(MainMenuSubmenuWindow win, Transform cell, PxRect cellRect, int idx, ShopOffer o,
                                 string priceText, bool priceBlocked,
                                 System.Action onWholeClick, System.Action onPriceClick)
        {
            if (win == null || cell == null || o.Name == null) return;

            // ① `raycast target`：整格透明命中区（原版 EverguildButton；OnClick → Popup）。队列低于价钮。
            {
                var rh = MenuDraw.Hit(cell, "raycast target", Map(cellRect, RaycastTargetRect), QGoldHitWhole,
                                      () => { if (onWholeClick != null) onWholeClick(); }, clickCue: WindowSounds.PurchaseCue);
                var rwb = rh != null ? rh.GetComponent<WindowButton>() : null;
                if (rwb != null) rwb.Interactable = true;
                if (rh == null) Debug.LogWarning("[Shop][GoldOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的整卡命中区没建出来（视口外/建失败）⇒ 整卡点不动");
            }

            // ② `background`：原版运行期 BackgroundImage。金包资源本地无导出 ⇒ o.BackgroundArt == null ⇒ 不建节点（⛔ 不画替代图）。
            if (!string.IsNullOrEmpty(o.BackgroundArt))
            {
                var bgTex = BoosterOfferShelf.OfferArtTexture(o.BackgroundArt);
                if (bgTex != null) MenuDraw.Rect(cell, bgTex, Map(cellRect, BackgroundRect), "background", QGoldBg, null, false);
                else Debug.LogWarning("[Shop][GoldOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` background `" + o.BackgroundArt + "` 取不到贴图 ⇒ 不画");
            }
            else if (!_artGapNoted)
            {
                _artGapNoted = true;
                Debug.Log("[Shop][GoldOfferCell] 🔶 Gold 包 background/foreground 艺术资源本地无导出（" + (o.BackgroundSource ?? "") + "）⇒ 本页只画 name-bg/name/subtitle/价钮（不拿阵营卡包图/金币图标冒充）");
            }

            // ③ `foreground`：原版运行期 ForegroundImage（Simple + preserveAspect，整格 0,0→372.9×427.9）。同为 Missing ⇒ 不建。
            if (!string.IsNullOrEmpty(o.Art))
            {
                var fgTex = BoosterOfferShelf.OfferArtTexture(o.Art);
                if (fgTex != null) MenuDraw.Rect(cell, fgTex, Map(cellRect, ForegroundRect), "foreground", QGoldForeground, null, true);
                else Debug.LogWarning("[Shop][GoldOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` foreground `" + o.Art + "` 取不到贴图 ⇒ 不画");
            }

            // ④ `name-bg`：无图黑底 alpha 0.431（name/subtitle/Price Display Button 的父件）
            var nbRect = Map(cellRect, NameBgRect);
            var nbQ = win.Rect(cell, null, nbRect, "name-bg", QGoldNameBg, new Color(0f, 0f, 0f, NameBgAlpha));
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
                    lb.SetRenderQueue(QGoldName);
                    MenuDraw.AlignLeft(lb, nr);
                    MenuDraw.SetVAlign(lb, Label.VAlign.Capline, nr);
                }
            }

            // ⑥ `subtitle`：灰 (0.717,0.717,0.717,1) · fs34/base36/auto[10~34] · Left/Midline · 折行 1
            {
                var sr = Map(cellRect, SubtitleRect);
                var lb = win.Text(nbParent, o.Type ?? "", sr.x1, sr.x2, sr.y1, sr.y2, 5, SubtitleColor, "subtitle",
                                  SubtitleFs, wrapPx: sr.W, autoMinPx: SubtitleMin, autoMaxPx: SubtitleMax, autoBasePx: SubtitleBase,
                                  face: TmpFont.Face.LatinCardBody);
                if (lb != null)
                {
                    lb.SetRenderQueue(QGoldSubtitle);
                    MenuDraw.AlignLeft(lb, sr);
                    MenuDraw.SetVAlign(lb, Label.VAlign.Midline, sr);
                }
            }

            // ⑦ `Price Display Button` → `Generic UI Button`（40K_button · preserveAspect · 色 0.902,0.637,0.18）→ `Price Display`（text）
            //    真钱 IAP 原版走 `priceDisplay.Setup(buttonText)` 文本重载：icon 关掉（dump 里 icon 就是 INACT 0×0）⇒ 不建 icon 节点。
            {
                var pr = Map(cellRect, PriceButtonRect);
                var pdr = Map(cellRect, PriceDisplayRect);
                var priceBtn = MainMenuSubmenuWindow.Node(nbParent, "Price Display Button", pr);
                var genericQ = win.Rect(priceBtn, PriceButtonArt, pr, "Generic UI Button", QGoldPriceBg, PriceButtonTint, true);
                if (genericQ == null)
                    Debug.LogWarning("[Shop][GoldOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的价格钮底图 `" + PriceButtonArt + "` 取不到 ⇒ 缺底图（不拿别的图顶替）");
                Transform genericNode = genericQ != null ? genericQ.transform : MainMenuSubmenuWindow.Node(priceBtn, "Generic UI Button", pr);
                var pdNode = MainMenuSubmenuWindow.Node(genericNode, "Price Display", pdr);

                // 价格文字：原版 `Price Display/text` fs44.9/base39/auto[12~54] · Center/Capline · 白 · NoWrap；HLG align=4 ⇒ 整块在 Price Display 里居中。
                var tl = win.Text(pdNode, priceText ?? ShopPriceRules.Dash, pdr.x1, pdr.x2, pdr.y1, pdr.y2, 5,
                                  PriceTextColor, "text", PriceFs, wrapPx: pdr.W, autoMinPx: PriceMin, autoMaxPx: PriceMax,
                                  autoBasePx: PriceBase, face: TmpFont.Face.LatinCardBody);
                if (tl != null)
                {
                    tl.SetWrapping(false);
                    tl.SetRenderQueue(QGoldPriceText);
                    MenuDraw.SetVAlign(tl, Label.VAlign.Capline, pdr);
                }

                // 价钮命中：独立 WindowButton（队列 QGoldPriceHit > QGoldHitWhole）；硬禁 ⇒ 灰材质 + Interactable=false（A3/A4）。
                var hit = MenuDraw.Hit(priceBtn, "Hit", pr, QGoldPriceHit,
                                       () => { if (onPriceClick != null) onPriceClick(); },
                                       genericQ, PriceButtonArt, clickCue: WindowSounds.PurchaseCue);
                var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
                if (wb == null)
                    Debug.LogWarning("[Shop][GoldOfferCell] 第 " + (idx + 1) + " 格 `" + o.Name + "` 的价钮命中区没建出来 ⇒ 价钮点不动");
                else
                {
                    if (priceBlocked) wb.SetSoftDisabled(true);
                    wb.Interactable = !priceBlocked;
                }
            }

            // ⑧ 原版模板里存在、但离线没有真实数据的件：WebShop Button Square Variant（真钱外链，原版 OfferAllowsShow(false)）·
            //    Offer Price Discount Badge / Previous Price（仅 iapData 折扣）· Badge 'On Offer!'（仅折扣）· TimedOffer / New（出厂 INACT）⇒ 一律不建。
            //    ⛔ 不伪造折扣、原价删除线、限时角标；不打开外部真钱网页。
        }
    }
}
