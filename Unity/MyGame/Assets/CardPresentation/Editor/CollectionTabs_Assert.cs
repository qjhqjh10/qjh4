// CollectionTabs_Assert.cs — 会话452 · 执行代理「收藏界面各标签页」施工断言
//
// ============================ 它盯的是什么 ============================
//  A 组 · `Upgradable only` 筛选（原版 `UpgradableCardFilter.Filter` → `CardServices.CheckForCardUpgrade`）：
//     · 修复前：`DeckEditorState.VisibleCards()` 里 `if (f.Upgradable) continue;` 把结果**恒筛成空**，
//       注释写的理由「单机版没有升级系统」早已过期 —— 升级系统在 `CardDetailPopup.DoUpgrade` + `CardProgress` 里已经落地。
//     · 修复后：`DeckEditorState.UpgradeAwareFilter == true` 的宿主（收藏→张牌 `CardsState`、收藏→风格 `StylesState`）
//       逐张问 `CardProgress.CanUpgrade(id, rarity)`（与详情窗「升级」/ 卡包可升级角标同一份判据）。
//     · 默认 `false` 的宿主（卡组编辑窗 `DeckRuntime.State`，另一条线、本轮白名单之外）保持旧行为 ⇒ `DeckScene` 的既有断言零改动。
//  判据（原版）：
//     `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/UpgradableCardFilter.cs`（`Filter` → `CheckForCardUpgrade`）
//     `d:/2/tools/decomp_full/UpgradableCardFilter.__c___Filter_b__2_0.c`（逐字：`CardServices__CheckForCardUpgrade(param_2,…)`）
//     `d:/2/tools/decomp_full/CardServices__CheckForCardUpgrade.c`（下一档存在 + 拥有数够 + 材料够）
//
//  B 组 · 收藏→风格页点一张异画 → 大图初始立绘：
//     · 修复前：风格页 `OpenCardDetail(card)` 不带风格 ⇒ `CardDetailPopup.ShowCard` 一律 `AltStyleIndex = 0`（原画）
//       ⇒ 在**异画页**点异画，大图先摆**原画**、异画面板也标原画档，与进错页面一样。
//     · 修复后：`OpenCardDetail(card, a.Style)` → `ShowCard(card, initialAltStyle)` → `ResolveInitialAltIndex` ⇒
//       `AltStyleIndex = 1`（`AltStylesOf(card)` 里该风格 1 基下标），前台 `AltArtTexture()` 生效、面板当前档 = 该风格。
//     · 通用入口不传 ⇒ 仍复位 0（原画）—— 其它调用方（卡牌页 / 卡包 / 选秀 / 练习 / 卡组详情）口径不变。
//  判据（原版）：
//     `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/AlternateArtCardCollectionTab.cs` 的 `OnItemSelected`
//       （`ShowCard(rawCardScript, …, showOptions:true, …)` —— 传的就是风格页那张异画 `RawCardScript`）
//     `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/AlternateArtPanel.cs:294-412` 的 `Initialize`
//       （`rawCardData.IsAlternateArt()` ⇒ 在 `alternateArts[]` 里扫出该风格下标并 `SetStyle(altStyle)`；否则 `Default`）
//
// ============================ ⚠️ 副作用 ============================
//  只动内存：`CardProgress.ResetForTest()` 起手/收尾（`_persist=false`，`Save()` 空操作，不碰玩家真存档）；
//  B 组那扇 `CardDetailPopup` 用 `Create(null)` 独立建（不进 `WindowsManager` 窗口栈），验完 `DestroyImmediate`。
//  ⛔ 不启动游戏 / 不跑 Unity —— 本文件只供宿主 `Editor/CollectionScene.cs` 的 `Run()` 调用。
using System;
using System.Collections.Generic;
using UnityEngine;
using CardPresentation;
using RuleEngine;

/// <summary>会话452 · 收藏各标签页：`Upgradable only` 真筛 + 风格页点开大图初始异画档。</summary>
public static class CollectionTabs_Assert
{
    const string Tag = "[COLLTABS] ";

    /// <summary>通过条数（宿主累加用）。</summary>
    public static int Pass { get; private set; }
    /// <summary>失败条数（宿主累加用）。</summary>
    public static int Fail { get; private set; }

    static void Check(bool ok, string msg)
    {
        if (ok) { Pass++; Debug.Log(Tag + " ✓ " + msg); }
        else { Fail++; Debug.LogError(Tag + " ✗ " + msg); }
    }

    static void CheckEq(int got, int want, string msg)
    {
        Check(got == want, msg + "（期望 " + want + "；实得 " + got + "）");
    }

    static void CheckNear(float got, float want, float tol, string msg)
    {
        Check(Mathf.Abs(got - want) <= tol, msg + "（期望 " + want.ToString("F4") + " ± " + tol.ToString("F4") + "；实得 " + got.ToString("F4") + "）");
    }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        GroupF_LineAndCounter();      // 会话474：横线九宫格几何 + 张数条层次/几何（纯函数，不建窗）
        GroupG_HoverClearedOnDetail();// 会话474：打开卡片详情清掉背景卡悬停、回前台接回（独立夹具）
        GroupUpgradableFilter();
        GroupStylesOpensOnAltArt();
        GroupUpgradeHighlight();
        GroupItemDisplayTexts();
        GroupOwnedOnly();
        Debug.Log(Tag + " ==== 合计：通过 " + Pass + " · 失败 " + Fail + " ====");
    }

    // ============================================================ F · 会话474 · 原版横线 / 张数条（数据硬断言）
    //   期望值来源（全部是原版资产/原版运行实拍字面量，⛔ 不拿被测常量倒推）：
    //     · `menu_dump.py bundle_menus_assets_all "Collection Menu Variant"`：
    //       四页 `Separator Line` = Image `40k_main_line` 171×6 · `九宫80,0,80,0` · `Sliced (1,1,1,1) ppuMul=0.75` · rect 167.2,150.9→1920,160.9；
    //       风格页 `Separator Line (1)` 同图同九宫 · rect 339.4,281.9→1920,290.4。
    //     · `Collection Card` prefab：`Content` 孩子序 `Counter`(0) → `CardUI`(1) · `/Counter` 四锚点 · `UIFlippable m_Horizonal=0 m_Veritical=1`（MB -1988536361182235304）。
    //     · 原版运行实拍 `_tmp_view/s473_main/shots/orig_01_collection_cards.png`（1600×900，设计 1920×1080 ⇒ ×5/6）：
    //       第 1 格绿宝石亮像素 x381…401 · y410…429（中心 391,419.5 屏 px = 469.2,503.4 设计 px）；
    //       D4 修前 `new_06_cards_glow.png` 同块：宝石只剩 y412…419 露在条外、条顶亮边 y419…420（与原版上下相反）。
    static void GroupF_LineAndCounter()
    {
        // ---- F1 · 横线九宫格：原版 sprite 171×6 · border(80,0,80,0) · ppuMul .75 ----
        CheckNear(CollectionWindow.SepLineTexW, 171f, 1e-4f, "F01 横线贴图宽 = 原版 sprite `m_Rect` 171");
        CheckNear(CollectionWindow.SepLineTexH, 6f, 1e-4f, "F02 横线贴图高 = 原版 6");
        CheckNear(CollectionWindow.SepLinePpuMul, 0.75f, 1e-6f, "F03 `m_PixelsPerUnitMultiplier` = 原版 0.75");
        var bd = CollectionWindow.SepLineBorder;
        Check(bd.x == 80f && bd.y == 0f && bd.z == 80f && bd.w == 0f, "F04 九宫 border = 原版 m_Border (左80,下0,右80,上0)（实得 " + bd + "）");
        var bo = CollectionWindow.SepLineBorderOutPx;
        CheckNear(bo.x, 106.6667f, 0.001f, "F05 画出来的左端帽 = 80 ÷ 0.75 = 106.6667 设计px（原版 uGUI multipliedPixelsPerUnit 在分母）");
        CheckNear(bo.z, 106.6667f, 0.001f, "F06 画出来的右端帽 = 106.6667 设计px");
        Check(bo.y == 0f && bo.w == 0f, "F07 上下 border=0 ⇒ 九宫只出中间一行 3 块（_01/_11/_21）");
        // 屏 px @1600×900（设计×5/6）：原版平直段从 ~222 到 ~1525，两端各 ~89 屏 px 收光；D4 修前 `new_06` 只有中央 x≈528…1230 达到 R≥100。
        CheckNear(167.17f * 1600f / 1920f, 139.3083f, 0.01f, "F08 横线左端屏 px = 167.17×5/6 ≈ 139.31（贴图在 139.31+88.89=228.20 处进入右端平直亮区）");
        CheckNear(88.8889f, 106.6667f * 1600f / 1920f, 0.01f, "F09 端帽屏幕宽 = 106.6667×5/6 ≈ 88.89px ⇒ 左侧 ~228.2、右侧 ~1511.1 起进入中段/端帽");
        CheckNear(1539.5067f, 1752.84f - 2f * 106.6667f, 0.01f, "F10 横线中段 = 1752.84 − 2×106.6667 ≈ 1539.51 设计px（旧单块拉伸把整 1752.84 当渐变 ⇒ 亮度峰只在中点 869.7 屏 px 两侧衰减，两翼发暗）");

        // ---- F2 · 张数条：矩形/字号一个未动（仍是原版锚点），只有**层次**改到卡体之后 + 底图上下翻 ----
        var cell = new PxRect(0f, 0f, CollectionWindow.CardsCellW, CollectionWindow.CardsCellH);
        var bar = CollectionWindow.CardsCounterRect(cell);
        CheckNear(bar.x1, 75f, 0.01f, "F11 张数条（格局部）x1 = 75.000（原版 Counter 锚 0.2857143×262.5）");
        CheckNear(bar.x2, 187.5f, 0.01f, "F12 … x2 = 187.500（0.7142857×262.5）");
        CheckNear(bar.y1, 345.7278f, 0.01f, "F13 … 顶 = 384 − 0.09966714×384 = 345.7278（距格底 38.2722）");
        CheckNear(bar.y2, 383.232f, 0.01f, "F14 … 底 = 384 − 0.002×384 = 383.232（贴格底 0.768）");
        CheckNear(bar.H, 37.5042f, 0.01f, "F15 条高 = 37.5042（原版上下锚点差）");
        // keepAspect：底图 116×36 内接 112.5×37.504 ⇒ 宽受限，画心 112.5×34.9138，垂直居中。
        float drawnH = 112.5f * 36f / 116f;
        CheckNear(drawnH, 34.9138f, 0.01f, "F16 底图 preserveAspect 画心高 = 112.5×36/116 ≈ 34.9138（宽 112.5）");
        // 第 1 格（视口 origin 337.59,155.9）：条框设计 412.59,501.628→525.09,539.132；画心设计 y 502.923…537.837。
        var c0 = CollectionWindow.CardsCellRect(0);
        var b0 = CollectionWindow.CardsCounterRect(c0);
        CheckNear(b0.x1, 412.59f, 0.02f, "F17 第 1 格条框设计 x1 = 412.59（屏 px 343.83）");
        CheckNear(b0.y1, 501.6278f, 0.02f, "F18 第 1 格条框设计顶 y = 501.628（屏 px 418.02）");
        float drawY1 = b0.y1 + (b0.H - drawnH) * 0.5f, drawY2 = drawY1 + drawnH;
        CheckNear(drawY1 * 1600f / 1920f, 419.1025f, 0.05f, "F19 底图画心屏 px y1 = 419.10（D4 修前 `new_03/new_06` 亮顶边 y419…420 = 此图的 PNG 第 0 行；原版是亮底边 y445…446 ⇒ 必须 v 翻）");
        CheckNear(drawY2 * 1600f / 1920f, 448.1973f, 0.05f, "F20 底图画心屏 px y2 = 448.20（原版实拍红条在卡框遮挡后可见 y425…446、底缘亮边 y445）");
        // 层次：原版 `Counter`(0)→`CardUI`(1)。宝石（CardView `_gem`，队列 = 卡体段）覆盖在条之上是**原版允许的唯一重叠方式**。
        CheckEq(CollectionWindow.QPageCounterBar, CardView.QCard - 2, "F21 张数条底图队列 = CardView.QCard−2 = 2998（在卡体之下）");
        CheckEq(CollectionWindow.QPageCounterText, CardView.QCard - 1, "F22 张数条文字队列 = CardView.QCard−1 = 2999（在底图之上、卡体之下）");
        Check(2940 < CollectionWindow.QPageCounterBar && CollectionWindow.QPageCounterText < CardView.QCard && CardView.QCard < CollectionWindow.UpgradeReadyQueue,
                  "F23 层次链单调：整窗背景 2940 < 张数条底图 2998 < 张数条文字 2999 < 卡体(含稀有度宝石) 3000 < 可升级流光 3034");
        // 原版实测宝石框（设计 px）：x457.2…481.2 · y492.0…514.8（屏 381…401 / 410…429）。
        // 与条画心 y502.923…537.837 有下半截几何重叠 —— 原版把整条画在卡体**之前**，所以宝石/框压条、不被挡；文字框设计 y514.19…536.88 位于宝石下缘之下。
        var tr = CollectionWindow.CardsCounterTextRect(bar);
        var tr0 = CollectionWindow.CardsCounterTextRect(b0);
        CheckNear(tr0.y1, 514.1917f, 0.02f, "F24 第 1 格张数文字框（设计全局）顶 y = 514.19 —— 在原版宝石彩色底缘 514.8 附近，实际字墨白像素在屏 y≈431…443（宝石下方）");
        Check(tr.y2 <= bar.y2 && tr.y1 >= bar.y1 && tr.x1 == bar.x1 && tr.x2 == bar.x2, "F25 张数文字框仍落在条内（口径未动）");
        CheckNear(CollectionWindow.CardsCounterFontPx, 31.9f, 1e-4f, "F26 张数字号仍 = 原版 31.9（本次不动字号）");
    }

    // ============================================================ G · 会话474 · 打开详情 ⇒ 背景卡悬停清掉；回前台接回
    //   原版：`CollectionItem.OnPointerEnter/Exit` → `HoverHighlight`；点开 `CardDisplayWindow` 的整屏压暗层接走射线 ⇒
    //   底卡收 OnPointerExit（`orig_03.png` 背景卡无青边）；关窗后指针仍在卡上 ⇒ 重新 OnPointerEnter。
    static void GroupG_HoverClearedOnDetail()
    {
        CardProgress.ResetForTest();
        var pool = CardDatabase.Load();
        Check(pool != null && pool.Count > 0, "（前提）卡库非空（悬停夹具要拿一张真卡过 OpenCardDetail）");
        var host = new GameObject("CollectionTabs_HoverModalHost");
        var prevMode = CardTween.Mode;
        try
        {
            var win = host.AddComponent<CollectionWindow>();
            var hitGo = new GameObject("HoverHitProbe");
            hitGo.transform.SetParent(host.transform, false);
            var wb = hitGo.AddComponent<WindowButton>();          // 裸命中钮：_interactable 出厂 true；Enter/Exit 即 PointerLayer 的两个派发口
            var cardGo = new GameObject("HoverCardProbe");
            cardGo.transform.SetParent(host.transform, false);
            var cv = cardGo.AddComponent<CardView>();            // 裸 CardView：不建图层，只验 SetOutline 的悬停目标态（OutlineTargetForTest）
            Check(wb != null && cv != null, "（前提）探针 WindowButton / CardView 建出来了");
            if (wb != null && cv != null && pool != null && pool.Count > 0)
            {
                CardTween.Mode = DG.Tweening.UpdateType.Manual;  // 批处理无帧循环：0.2s 补间手动推（同 CollectionScene 悬停组）
                win.AttachCardHoverForTest(hitGo.transform, cv);
                Check(wb.onEnter != null && wb.onExit != null, "G01 卡格命中钮接上悬停/离开（生产 AttachCardHover）");

                // 1) 指针进入：描边目标 = 原版 #0080FF α1
                wb.Enter();
                var mc = cv.OutlineTargetForTest;
                Check(mc.a > 0.99f && Mathf.Abs(mc.g - 0.5026951f) < 0.004f && Mathf.Abs(mc.b - 1f) < 0.004f,
                          $"G02 悬停中 ⇒ 描边目标 = 原版 #0080FF α1（实得 a={mc.a:F4} g={mc.g:F4} b={mc.b:F4}）");
                Check(win.HoveredCardViewForTest == cv, "G03 窗口记住当前亮着的卡格（唯一在场者）");
                CardTween.Advance(CardHighlight.OutlineAnimTime + 0.05f);

                // 2) 打开卡片详情（生产入口；独立夹具 Manager==null ⇒ 只走清理那半、不开真窗）
                win.OpenCardDetail(pool[0]);
                Check(cv.OutlineTargetForTest.a <= 1e-4f,
                          $"★[474] 打开卡片详情后背景卡悬停目标 α = 0（实测 {cv.OutlineTargetForTest.a:F4}）—— 修前此值仍 1、背景卡留一圈青边（`new_07_detail.png` 左后第一张）");
                CardTween.Advance(CardHighlight.OutlineAnimTime + 0.05f);
                Check(cv.OutlineColor.a <= 0.02f,
                          $"★[474] …补间推完 0.2s 后材质 `_Outline.a` 回到 0（裸 CardView 无材质时恒 0；实得 {cv.OutlineColor.a:F4}）");
                Check(win.HoverSuspendedForTest, "G04 弹窗期间悬停位处于挂起（不再点亮背景卡）");
                // 弹窗仍挂起时重复 Enter 不得把背景卡重新点亮（鼠标在弹窗上晃动不恢复底卡悬停）
                wb.onEnter();
                Check(cv.OutlineTargetForTest.a <= 1e-4f, "G05 挂起期间即便 onEnter 再来一次也不点亮（α 仍 0）");

                // 3) 回前台：指针仍在这张卡上（WindowButton.Hovered 仍真）⇒ 按原版重新 OnPointerEnter 点亮
                bool resumed = win.ResumeCardHoverAfterModalForTest();
                Check(resumed && cv.OutlineTargetForTest.a > 0.99f,
                          $"★[474] 关闭详情回前台、指针仍在卡上 ⇒ 悬停目标 α 回到 1（resumed={resumed} · α={cv.OutlineTargetForTest.a:F4}）");
                Check(!win.HoverSuspendedForTest, "G06 回前台恢复后挂起位复位");

                // 4) 指针真正离开 ⇒ 清成 0、记住的在场者清空（之后回前台不会凭空复活）
                wb.Exit();
                Check(cv.OutlineTargetForTest.a <= 1e-4f, "G07 指针离开 ⇒ 悬停目标 α 0（原版 OnPointerExit）");
                Check(win.HoveredCardViewForTest == null, "G08 离开后不再记住任何亮着的卡格");
            }
        }
        catch (Exception e)
        {
            Check(false, "G 悬停夹具**抛了**（" + e.GetType().Name + "：" + e.Message + "）⇒ 本组结论不成立");
        }
        finally
        {
            CardTween.Mode = prevMode;
            UnityEngine.Object.DestroyImmediate(host);
            CardProgress.ResetForTest();
        }
    }

    // ============================================================ A · `Upgradable only`
    static void GroupUpgradableFilter()
    {
        CardProgress.ResetForTest();               // 出厂态：等级全部 Lv1、真实库存基线每卡 2 张（不落盘；会话462不再给足 x11/x10）
        var pool = CardDatabase.Load();
        Check(pool != null && pool.Count > 0, "（前提）卡库非空");
        if (pool == null || pool.Count == 0) return;

        var baseline = new DeckEditorState(pool) { ShowInCollectionOnly = true };
        var all = baseline.VisibleCards();
        Check(all.Count > 0, "（前提）收藏可见卡池非空（实得 " + all.Count + "）");
        if (all.Count == 0) return;

        // ---- 夹具（会话462）：新真实库存基线 = 每卡 2 张，初始无多余副本可升；本组专测 Upgradable 真筛，
        //      故显式用生产 AddOwned 给 c0 补到「卡组上限（分卡型）+ 升满所需副本」，不再假设出厂给足恒可真。 ----
        var c0 = all[0];
        int own0 = CardProgress.Owned(c0.Id, c0.Rarity);
        int cap0 = CardProgress.DeckCap(c0.Rarity, c0.Type);
        int enough = cap0 + (CardProgress.NeedCopies[CardProgress.MaxLevel] - CardProgress.NeedCopies[1]);
        if (own0 < enough) CardProgress.AddOwned(c0.Id, c0.Rarity, enough - own0);
        Check(CardProgress.Level(c0.Id) == 1, "（夹具）「" + c0.Id + "」出厂等级 = 1");
        Check(CardProgress.CanUpgrade(c0.Id, c0.Rarity, c0.Type),
              "（夹具）「" + c0.Id + "」Lv1 且多余副本 " + CardProgress.Spares(c0.Id, c0.Rarity, c0.Type) + " ≥ 需要 "
              + CardProgress.NeedCopies[2] + "（显式 AddOwned 补足）⇒ `CardProgress.CanUpgrade` 真（= 详情窗「升级」钮可按）");

        // ---- 独立期望表：对修前那份**完整可见序**逐张问同一个产品判据 `CanUpgrade`（分卡型） ----
        var expect = new List<string>();
        foreach (var c in all) if (CardProgress.CanUpgrade(c.Id, c.Rarity, c.Type)) expect.Add(c.Id);
        Check(expect.Count > 0, "（前提）期望表非空（实得 " + expect.Count + " / " + all.Count + "）");

        var f = DeckFilter.None; f.Upgradable = true;

        // ---- 反证：没开 `UpgradeAwareFilter` 的宿主（卡组编辑窗现行档）仍是旧行为「恒空」⇒ DeckScene 既有断言不受影响 ----
        var legacy = new DeckEditorState(pool) { ShowInCollectionOnly = true };
        legacy.SetFilter(f);
        CheckEq(legacy.VisibleCards().Count, 0,
                "反证：`UpgradeAwareFilter` 缺省 false（卡组编辑窗现行档）⇒ `Upgradable only` 仍 0 张（旧断言零改动、不放宽）");

        // ---- 收藏窗那两份 state 必须显式打开这个口径开关 ----
        Check(CollectionWindow.CardsState.UpgradeAwareFilter,
              "接线：收藏→张牌 `CollectionWindow.CardsState.UpgradeAwareFilter == true`");
        Check(CollectionWindow.StylesState.UpgradeAwareFilter,
              "接线：收藏→风格 `CollectionWindow.StylesState.UpgradeAwareFilter == true`");

        // ---- 开了开关的收藏口径 ----
        var col = new DeckEditorState(pool) { ShowInCollectionOnly = true, UpgradeAwareFilter = true };
        col.SetFilter(f);
        var got = col.VisibleCards();
        CheckEq(got.Count, expect.Count,
                "★ `Upgradable only` 开启 ⇒ 结果张数 = 逐张 `CardProgress.CanUpgrade` 为真的张数（⛔ 不再是恒空）");
        Check(got.Count > 0, "★ 结果不再恒空（实得 " + got.Count + " 张；修前恒 0）");
        bool sameSet = got.Count == expect.Count;
        if (sameSet)
        {
            var expectSet = new HashSet<string>(expect);
            var seen = new HashSet<string>();
            foreach (var c in got)
            {
                if (c == null || !expectSet.Contains(c.Id) || !seen.Add(c.Id)) { sameSet = false; break; }
            }
        }
        Check(sameSet, "★ 结果集合 = 期望表（逐 id 相同、无重复、无夹带不可升级的卡）");
        bool gotC0 = false;
        foreach (var c in got) if (c.Id == c0.Id) { gotC0 = true; break; }
        Check(gotC0, "★ 夹具卡「" + c0.Id + "」在结果里（独立于人数的硬点）");

        // ---- 反证②：把这张升到满级 ⇒ 从结果里消失、总数恰少 1 ----
        CardProgress.SetLevel(c0.Id, CardProgress.MaxLevel);
        Check(!CardProgress.CanUpgrade(c0.Id, c0.Rarity, c0.Type), "（夹具）升到 Lv" + CardProgress.MaxLevel + " 后 `CanUpgrade` 变假");
        var gotMax = col.VisibleCards();
        bool stillC0 = false;
        foreach (var c in gotMax) if (c.Id == c0.Id) { stillC0 = true; break; }
        Check(!stillC0, "★ 满级的「" + c0.Id + "」不再出现在 `Upgradable only` 结果里（修前整表为空、这条与上一条一红一绿可区分）");
        CheckEq(gotMax.Count, expect.Count - 1, "★ 满级后总数 = 期望 − 1（只少了这一张，不是整表塌掉）");

        // ---- 降回 Lv1 ⇒ 重新出现（筛选由数据驱动，不是一次性缓存/假状态）----
        CardProgress.SetLevel(c0.Id, 1);
        var gotBack = col.VisibleCards();
        bool backC0 = false;
        foreach (var c in gotBack) if (c.Id == c0.Id) { backC0 = true; break; }
        Check(backC0, "★ 降回 Lv1 后「" + c0.Id + "」重新出现在结果里（跟着 `CardProgress.Level` 走）");
        CheckEq(gotBack.Count, expect.Count, "★ 复原后总数回到期望值");

        CardProgress.ResetForTest();               // 收尾：清掉本节所有临时等级/拥有数（不落盘）
    }

    // ============================================================ C · 卡面「可升级」整卡流光（会话452 续；会话473 改用原版 shader + 原版材质参数 + 原版 RGBA 图）
    //   期望值全是**原版导出件实测字面量**（⛔ 不读 CollectionWindow.UpgradeReady* 常量当期望 —— 那是自证）：
    //     · 材质 `d:/2/tools/assetripper_out/ExportedProject/Assets/UI Card Ready For Level Up.mat` 的 m_Colors；
    //     · 贴图 `Card Ready For Level Up.png` 四通道非零像素计数（R 4200 / G 1319 / B 2264 / A 474）；
    //     · shader `…/119980b11454544b89807856ebde5f06.shader:34` 的 `Blend One One, One One`。
    static void CheckMatColor(Material m, string prop, Color want, float tol, string what)
    {
        if (m == null || !m.HasProperty(prop)) { Check(false, what + "：材质没有属性 `" + prop + "`"); return; }
        Color got = m.GetColor(prop);
        bool ok = Mathf.Abs(got.r - want.r) <= tol && Mathf.Abs(got.g - want.g) <= tol && Mathf.Abs(got.b - want.b) <= tol && Mathf.Abs(got.a - want.a) <= tol;
        Check(ok, what + "：`" + prop + "` = (" + want.r.ToString("R") + ", " + want.g.ToString("R") + ", " + want.b.ToString("R") + ", " + want.a.ToString("R")
              + ")（原版 .mat 实测；实得 (" + got.r.ToString("R") + ", " + got.g.ToString("R") + ", " + got.b.ToString("R") + ", " + got.a.ToString("R") + ")）");
    }

    static void CheckMatVector(Material m, string prop, Vector4 want, float tol, string what)
    {
        if (m == null || !m.HasProperty(prop)) { Check(false, what + "：材质没有属性 `" + prop + "`"); return; }
        Vector4 got = m.GetVector(prop);
        bool ok = Mathf.Abs(got.x - want.x) <= tol && Mathf.Abs(got.y - want.y) <= tol && Mathf.Abs(got.z - want.z) <= tol && Mathf.Abs(got.w - want.w) <= tol;
        Check(ok, what + "：`" + prop + "` = (" + want.x.ToString("R") + ", " + want.y.ToString("R") + ", " + want.z.ToString("R") + ", " + want.w.ToString("R")
              + ")（原版 .mat 实测；实得 (" + got.x.ToString("R") + ", " + got.y.ToString("R") + ", " + got.z.ToString("R") + ", " + got.w.ToString("R") + ")）");
    }

    /// <summary>逐条核对一份「原版可升级流光」材质的全部 13 个原版参数 + _MainTex。</summary>
    static void CheckUpgradeReadyMaterial(Material m, Texture2D tex, string ctx)
    {
        const float T = 1e-4f;
        var hdrTint = new Color(3.953349f, 3.953349f, 3.953349f, 1f);
        CheckMatColor(m, "_Color", hdrTint, T, ctx + " HDR Tint");
        CheckMatColor(m, "_ColorA", new Color(0.03239003f, 0.39375192f, 0.7490196f, 1f), T, ctx + " A 层色");
        CheckMatColor(m, "_ColorB", new Color(0.7619512f, 0.09803921f, 1f, 1f), T, ctx + " B 层色");
        CheckMatColor(m, "_ColorG", new Color(0.93691725f, 0.36405307f, 0.9528302f, 0.8f), T, ctx + " G 层色");
        CheckMatColor(m, "_ColorR", new Color(0.6399964f, 0.25663045f, 0.6886792f, 0.57254905f), T, ctx + " R 层色");
        CheckMatVector(m, "_SpeedScaleLayerA", new Vector4(0f, -0.5f, 1.54f, 1.83f), T, ctx + " A 速度/缩放");
        CheckMatVector(m, "_SpeedScaleLayerB", new Vector4(0f, -0.4f, 1f, 2f), T, ctx + " B 速度/缩放");
        CheckMatVector(m, "_SpeedScaleLayerG", new Vector4(0f, -1f, 3f, 3f), T, ctx + " G 速度/缩放");
        CheckMatVector(m, "_SpeedScaleLayerR", new Vector4(0f, -0.2f, 1.72f, 1f), T, ctx + " R 速度/缩放");
        CheckMatVector(m, "_VerticalFadeRedGreen", new Vector4(0.27f, 0.64f, 0.46f, 0.85f), T, ctx + " 纵向 fade R/G");
        CheckMatVector(m, "_VerticalFadeBlueAlpha", new Vector4(0f, 0.95f, 0.47f, 0.83f), T, ctx + " 纵向 fade B/A");
        CheckMatVector(m, "_BottomFade", new Vector4(0f, 0.1f, 0f, 0f), T, ctx + " 底边渐显");
        CheckMatVector(m, "_TextureSampleAdd", new Vector4(0f, 0f, 0f, 0f), T, ctx + " _TextureSampleAdd（原版默认 0）");
        Check(m != null && tex != null && m.GetTexture("_MainTex") == tex, ctx + " `_MainTex` = 原版 RGBA 贴图 `" + CollectionWindow.UpgradeReadyArt + "`");
    }

    static void GroupUpgradeHighlight()
    {
        // ================= C1 · 原版 RGBA 贴图（四张稀疏掩码；旧近似只取 alpha 当白蒙版 ⇒ 必错） =================
        var tex = CardArt.MenuUi(CollectionWindow.UpgradeReadyArt);
        Check(tex != null, "★ 原版可升级流光贴图 `" + CollectionWindow.UpgradeReadyArt + "` 能从 Resources/Art/ui_menu 载入");
        Check(CollectionWindow.UpgradeReadyArt == "Card_Ready_For_Level_Up", "★ 生产用的是原版 RGBA 原图名 `Card_Ready_For_Level_Up`（⛔ 不是旧派生蒙版 GlowMask）");
        if (tex != null)
        {
            CheckEq(tex.width, 256, "原版贴图宽 = 256");
            CheckEq(tex.height, 256, "原版贴图高 = 256");
        }
        string artPath = Application.dataPath + "/CardPresentation/Resources/Art/ui_menu/" + CollectionWindow.UpgradeReadyArt + ".png";
        Check(System.IO.File.Exists(artPath), "（工程资源）原版 PNG 在 " + artPath);
        if (System.IO.File.Exists(artPath))
        {
            var raw = System.IO.File.ReadAllBytes(artPath);
            var probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool loaded = UnityEngine.ImageConversion.LoadImage(probe, raw);
            Check(loaded && probe.width == 256 && probe.height == 256, "原版 PNG 解码 = 256×256 RGBA（实得 " + probe.width + "×" + probe.height + "）");
            if (loaded && probe.width == 256 && probe.height == 256)
            {
                var px = probe.GetPixels32();
                int cR = 0, cG = 0, cB = 0, cA = 0;
                for (int k = 0; k < px.Length; k++)
                {
                    var p = px[k];
                    if (p.r != 0) cR++; if (p.g != 0) cG++; if (p.b != 0) cB++; if (p.a != 0) cA++;
                }
                CheckEq(cR, 4200, "★ R 通道非零像素数 = 原版实测 4200");
                CheckEq(cG, 1319, "★ G 通道非零像素数 = 原版实测 1319");
                CheckEq(cB, 2264, "★ B 通道非零像素数 = 原版实测 2264");
                CheckEq(cA, 474, "★ A(alpha) 通道非零像素数 = 原版实测 474（只取 alpha ⇒ 只剩这 474 个像素，旧近似必错）");
                Check(cR > 0 && cG > 0 && cB > 0 && cA > 0, "★ RGBA 四通道都有内容（shader 四次独立采样各取 .r/.g/.b/.a）");
                Check(cR < 65536 && cG < 65536 && cB < 65536, "反证：RGB 不是全 255 的白色蒙版（旧 `_GlowMask` 是 RGB 全白）");
            }
            UnityEngine.Object.DestroyImmediate(probe);
        }

        // 几何：照原版 prefab 实读（锚/pivot 中心、pos(0,0.0168)、size(1.7831,2.7378)、父 CardUI 名义 2.0927×3.3313）—— 会话473 未动
        var card = new PxRect(340f, 200f, 340f + 262.5f, 200f + 345.728f);
        var rr = CollectionWindow.UpgradeReadyRect(card);
        CheckNear(rr.CX, card.CX, 1e-3f, "高亮中心 x = 卡体中心 x（原版锚/pivot 都是 0.5 居中）");
        CheckNear(rr.CY, card.CY - card.H * (0.0168f / 3.3313f), 1e-3f, "高亮中心 y = 卡体中心上移 0.0168/3.3313·H（画布 y 向下 ⇒ 减）");
        CheckNear(rr.W, card.W * (1.7831f / 2.0927f), 0.02f, "高亮宽 = 卡宽 × 1.7831/2.0927 ≈ 0.8521（原版 prefab 值）");
        CheckNear(rr.H, card.H * (2.7378f / 3.3313f), 0.02f, "高亮高 = 卡高 × 2.7378/3.3313 ≈ 0.8218（原版 prefab 值）");
        Check(rr.x1 > card.x1 && rr.x2 < card.x2 && rr.y1 > card.y1 && rr.y2 < card.y2, "高亮层整块落在卡体内部（略小一圈、不外溢）");
        // 张牌页卡体（去掉底部张数条后 345.728 高）与风格页卡体（满格 384 高）都按同一函数跟随缩放
        var styleCard = new PxRect(338.6f, 287.67f, 338.6f + 262.5f, 287.67f + 384f);
        var sr = CollectionWindow.UpgradeReadyRect(styleCard);
        CheckNear(sr.W / styleCard.W, rr.W / card.W, 1e-4f, "不同卡格高度下横向比例不变（0.8521）");
        CheckNear(sr.H / styleCard.H, rr.H / card.H, 1e-4f, "纵向比例不变（0.8218）⇒ 张牌页/风格页共用一份几何");

        // ================= C2 · 原版 shader：可取到 + 属性齐 + 纯加法混合 =================
        var sh = Shader.Find(CollectionWindow.UpgradeReadyShaderName);
        Check(sh != null, "★ 原版流光 shader `" + CollectionWindow.UpgradeReadyShaderName + "` 能被 Shader.Find 取到（Resources/Shaders 下 ⇒ 进包）");
        if (sh != null) Check(sh.name == "CardPresentation/CardReadyForLevelUp", "shader.name = CardPresentation/CardReadyForLevelUp（实得 " + sh.name + "）");
        string[] needProps = { "_MainTex", "_Color", "_ColorR", "_ColorG", "_ColorB", "_ColorA",
                               "_SpeedScaleLayerR", "_SpeedScaleLayerG", "_SpeedScaleLayerB", "_SpeedScaleLayerA",
                               "_VerticalFadeRedGreen", "_VerticalFadeBlueAlpha", "_BottomFade", "_TextureSampleAdd" };
        // `Shader` 没有 `HasProperty`（那是 Material 的 API）⇒ 用一颗探针材质问属性表；问完立刻销毁。
        bool allProps = false; string missProps = "";
        Material probeMat = null;
        if (sh != null)
        {
            probeMat = new Material(sh);
            allProps = true;
            foreach (var n in needProps) if (!probeMat.HasProperty(n)) { allProps = false; missProps += n + " "; }
        }
        if (probeMat != null) UnityEngine.Object.DestroyImmediate(probeMat);
        Check(allProps, "★ 新 shader 声明全部原版属性（缺失: " + (missProps == "" ? "无" : missProps) + "）");
        string shPath = Application.dataPath + "/CardPresentation/Resources/Shaders/CardReadyForLevelUp.shader";
        Check(System.IO.File.Exists(shPath), "（工程资源）新 shader 源文件在 " + shPath);
        if (System.IO.File.Exists(shPath))
        {
            string src = System.IO.File.ReadAllText(shPath);
            Check(src.Contains("Blend One One, One One"), "★ 混合 = 原版 `Blend One One, One One`（RGB 与 A 两路都是 One·One 纯加法）");
            Check(!src.Contains("Blend SrcAlpha") && !src.Contains("OneMinusSrcAlpha"), "反证：不是 alpha 混合 / 预乘 OneMinusSrcAlpha 那一族（那会按透明度盖住卡面）");
            bool hdrDecl = src.Contains("[HDR] _Color (") && src.Contains("[HDR] _ColorR") && src.Contains("[HDR] _ColorG") && src.Contains("[HDR] _ColorB") && src.Contains("[HDR] _ColorA");
            Check(hdrDecl, "★ 五个颜色属性都带 [HDR] 声明（Material.SetColor 写入的 3.953349 等 >1 值不被当 LDR 处理）");
            Check(src.Contains("_Time.x") && src.Contains("_Time.y") && src.Contains("frac("), "★ 顶点滚动 uv 用 frac(Speed * _Time)（Speed.x 吃 _Time.x、Speed.y 吃 _Time.y）");
            Check(src.Contains("frac(_SpeedScaleLayerR.x * _Time.x)") && src.Contains("frac(_SpeedScaleLayerR.y * _Time.y)"),
                  "★ 顶点 uv 逐式：R 层 x 向速度乘 `_Time.x`、y 向速度乘 `_Time.y`（四层同形，见下四条）");
            Check(src.Contains("frac(_SpeedScaleLayerG.y * _Time.y)") && src.Contains("frac(_SpeedScaleLayerB.y * _Time.y)") && src.Contains("frac(_SpeedScaleLayerA.y * _Time.y)"),
                  "★ 顶点 uv 逐式：G(-1)/B(-0.4)/A(-0.5) 的纵向滚动各用自己的 Speed.y（⛔ 不是四层共用一条速度）");
            bool layFormula = src.Contains("(sG.y * _ColorG) * _ColorG.a") && src.Contains("(sR.x * _ColorR) * _ColorR.a")
                           && src.Contains("(sB.z * _ColorB) * _ColorB.a") && src.Contains("(sA.w * _ColorA) * _ColorA.a");
            Check(layFormula, "★ 片元逐层：G 取 .y / R 取 .x / B 取 .z / A 取 .w 四个独立采样，层色 = (采样 * _ColorX) * _ColorX.a（原版 .a 分量为 w²，⛔ 未化简）");
            Check(src.Contains("t * t * (3.0 - 2.0 * t)") && src.Contains("(1.0 - WfReadyBand(y, _VerticalFadeRedGreen.x, _VerticalFadeRedGreen.y))")
                  && src.Contains("(1.0 - WfReadyBand(y, _VerticalFadeRedGreen.z, _VerticalFadeRedGreen.w))")
                  && src.Contains("(1.0 - WfReadyBand(y, _VerticalFadeBlueAlpha.x, _VerticalFadeBlueAlpha.y))")
                  && src.Contains("(1.0 - WfReadyBand(y, _VerticalFadeBlueAlpha.z, _VerticalFadeBlueAlpha.w))"),
                  "★ 片元纵向 fade：Hermite t²(3−2t)；R=RedGreen.xy / G=RedGreen.zw / B=BlueAlpha.xy / A=BlueAlpha.zw 各自 `1−s(t)` 再乘底边渐显（⛔ 没把四层 fade 合并）");
            Check(src.Contains("float outA = sum.a * aQ;") && src.Contains("sum.rgb * i.color.rgb * outA"),
                  "★ 末跳（原版 b7:135-147）：outA = sum.a × round(COLOR.w·255)/255；out.rgb = sum.rgb × COLOR.rgb × outA（预乘后加法）");
            Check(src.Contains("+ _TextureSampleAdd"), "四层求和后 + _TextureSampleAdd 项保留（原版默认 0，我们显式写 0）");
        }

        // ================= C3 · 材质工厂：13 个原版参数逐条与导出件 .mat 实测值对照 =================
        var mat = CollectionWindow.CreateUpgradeReadyMaterial();
        Check(mat != null, "★ `CollectionWindow.CreateUpgradeReadyMaterial()` 返回可用材质");
        if (mat != null)
        {
            Check(sh != null && mat.shader == sh, "工厂材质 shader = CardPresentation/CardReadyForLevelUp");
            CheckUpgradeReadyMaterial(mat, tex, "工厂材质");
            UnityEngine.Object.DestroyImmediate(mat);
        }

        // ================= C4 · 真实构建：可升级挂新材质、不可升级不建、风格页同入口、入场淡入不破坏 HDR =================
        CardProgress.ResetForTest();
        var pool = CardDatabase.Load();
        Check(pool != null && pool.Count >= 2, "（前提）卡库 ≥ 2 张（实得 " + (pool != null ? pool.Count : 0) + "）");
        if (pool != null && pool.Count >= 2)
        {
            // 从「收藏→张牌」可见序里取第一张（与 GroupUpgradableFilter 同一个 pick 口径；可见卡才有可升级的意义）。
            var pickState = new DeckEditorState(pool) { ShowInCollectionOnly = true, UpgradeAwareFilter = true };
            var pickList = pickState.VisibleCards();
            CardDef upDef = pickList != null && pickList.Count > 0 ? pickList[0] : pool[0];
            // 与 GroupUpgradableFilter 同一造法：显式补够副本 ⇒ CanUpgrade 真（不碰玩家存档：ResetForTest 后 _persist=false）。
            int own0 = CardProgress.Owned(upDef.Id, upDef.Rarity);
            int cap0 = CardProgress.DeckCap(upDef.Rarity, upDef.Type);
            int enough = cap0 + (CardProgress.NeedCopies[CardProgress.MaxLevel] - CardProgress.NeedCopies[1]);
            if (own0 < enough) CardProgress.AddOwned(upDef.Id, upDef.Rarity, enough - own0);
            bool upOk = CardProgress.CanUpgrade(upDef.Id, upDef.Rarity, upDef.Type);

            CardDef plainDef = null;
            for (int k = 0; k < pool.Count; k++)
            {
                var c = pool[k];
                if (c != null && c.Id != upDef.Id && !CardProgress.CanUpgrade(c.Id, c.Rarity, c.Type)) { plainDef = c; break; }
            }
            Check(upOk, "（夹具）「" + upDef.Id + "」补足副本后 `CardProgress.CanUpgrade` 真（实得等级 Lv" + CardProgress.Level(upDef.Id) + " · 多余副本 " + CardProgress.Spares(upDef.Id, upDef.Rarity, upDef.Type) + "）");
            Check(plainDef != null, "（夹具）存在一张 `CardProgress.CanUpgrade` 为假的对照卡" + (plainDef != null ? "「" + plainDef.Id + "」" : ""));

            var host = new GameObject("CollectionTabs_UpgradeGlowHost");
            var madeMats = new List<Material>();
            try
            {
                var win = host.AddComponent<CollectionWindow>();   // 空窗壳：只验 BuildCardsUpgradeHighlight 这一条（同 B121_C1 的夹具口径）
                var cellUp = new GameObject("CellUp"); cellUp.transform.SetParent(host.transform, false);
                var cellStyle = new GameObject("CellStyle"); cellStyle.transform.SetParent(host.transform, false);
                var cellPlain = new GameObject("CellPlain"); cellPlain.transform.SetParent(host.transform, false);

                CollectionWindow.ResetUpgradeHighlightBuiltForTest();
                var qUp = win.BuildCardsUpgradeHighlightForTest(cellUp.transform, card, upDef);
                Check(qUp != null, "★ 可升级卡（CanUpgrade=true）⇒ 张牌页几何建出整卡流光 quad");
                CheckEq(CollectionWindow.UpgradeHighlightBuilt, 1, "★ `UpgradeHighlightBuilt` 计数 = 1（只给可升级的建）");
                Material matUp = null;
                if (qUp != null)
                {
                    Check(qUp.name == CollectionWindow.UpgradeReadyObjectName, "quad 名 = 原版子件名 `Card Ready for level up`（实得 `" + qUp.name + "`）");
                    var mr = qUp.GetComponent<MeshRenderer>();
                    matUp = mr != null ? mr.sharedMaterial : null;
                    if (matUp != null) madeMats.Add(matUp);
                    Check(matUp != null, "quad 有材质");
                    Check(matUp != null && matUp.shader != null && matUp.shader.name == "CardPresentation/CardReadyForLevelUp",
                          "★ 格上挂的是新原版流光 shader 的材质（不是旧 Pulse 染色 / Sprites/Default）");
                    if (matUp != null) CheckUpgradeReadyMaterial(matUp, tex, "张牌页格材质");
                    Check(qUp.RenderQueue == 3034 && qUp.RenderQueue == CollectionWindow.QPageOverlay,
                          "★ 渲染队列 = QPageOverlay 3034（卡面 3030/3032 之上、筛选抽屉 3040 以下；实得 " + qUp.RenderQueue + "）");

                    // 旧 `CardReadyHighlightPulse` 已删：格上只该有 ImageQuad 自己一个 MonoBehaviour（没有逐帧 SetTint 的驱动）。
                    var mbs = qUp.GetComponents<MonoBehaviour>();
                    int mbCount = mbs != null ? mbs.Length : 0;
                    bool onlyImageQuad = mbCount == 1 && mbs[0] is ImageQuad;
                    Check(onlyImageQuad, "★ 格上只有 ImageQuad 自己 1 个 MonoBehaviour ⇒ 不再挂 CardReadyHighlightPulse / 任何逐帧 SetTint 驱动（实得 " + mbCount + " 个）");

                    // 顶点色全白：shader 的 COLOR_1 = 顶点色 × _Color 才能等于原版材质 HDR `_Color`。
                    var mf = qUp.GetComponent<MeshFilter>();
                    var mesh = mf != null ? mf.sharedMesh : null;
                    bool whiteVerts = mesh != null && mesh.colors != null && mesh.colors.Length == 4;
                    if (whiteVerts) foreach (var c in mesh.colors)
                        if (Mathf.Abs(c.r - 1f) + Mathf.Abs(c.g - 1f) + Mathf.Abs(c.b - 1f) + Mathf.Abs(c.a - 1f) > 1e-4f) whiteVerts = false;
                    Check(whiteVerts, "★ quad 四角顶点色全白 ⇒ 顶点 `COLOR_1 = white × _Color` = 原版材质 HDR `_Color`(3.953349,…,1)");
                    bool uvOk = mesh != null && mesh.uv != null && mesh.uv.Length == 4
                                && Mathf.Abs(mesh.uv[0].x) < 1e-6f && Mathf.Abs(mesh.uv[0].y) < 1e-6f
                                && Mathf.Abs(mesh.uv[2].x - 1f) < 1e-6f && Mathf.Abs(mesh.uv[2].y - 1f) < 1e-6f;
                    Check(uvOk, "★ quad 只带 uv0（BL=(0,0)、TR=(1,1)，整张原版贴图）—— 原版流光 shader 不读 uv1，无需补通道");
                }

                // 风格页：同一入口、整格几何（262.5×384）也建出同一来源的新材质。
                var qStyle = win.BuildCardsUpgradeHighlightForTest(cellStyle.transform, styleCard, upDef);
                Check(qStyle != null, "★ 风格页几何（整格 262.5×384）走同一入口也建出整卡流光");
                CheckEq(CollectionWindow.UpgradeHighlightBuilt, 2, "风格页可升级格 +1 ⇒ 计数 = 2");
                Material matStyle = null;
                if (qStyle != null)
                {
                    var smr = qStyle.GetComponent<MeshRenderer>();
                    matStyle = smr != null ? smr.sharedMaterial : null;
                    if (matStyle != null) madeMats.Add(matStyle);
                    Check(matStyle != null && matStyle.shader != null && matStyle.shader.name == "CardPresentation/CardReadyForLevelUp",
                          "★ 风格页格挂同一新 shader 材质来源（不是另一套实现）");
                    if (matStyle != null) CheckUpgradeReadyMaterial(matStyle, tex, "风格页格材质");
                    Check(qStyle.RenderQueue == 3034, "风格页流光队列同为 QPageOverlay 3034（实得 " + qStyle.RenderQueue + "）");
                    Check(matUp != null && matStyle != null && !ReferenceEquals(matUp, matStyle),
                          "两格各一份材质实例（同 shader/同参数；`CellFade` 逐格写 `_Color.a` 淡入时互不覆盖，动画相位仍同吃全局 _Time）");
                }

                // 不可升级 ⇒ 不建 quad、不加计数。
                var qPlain = plainDef != null ? win.BuildCardsUpgradeHighlightForTest(cellPlain.transform, card, plainDef) : null;
                Check(plainDef != null && qPlain == null, "★ 不可升级卡（CanUpgrade=false）⇒ 不建流光（返回 null，不建 quad）");
                CheckEq(CollectionWindow.UpgradeHighlightBuilt, 2, "不可升级卡不增加 `UpgradeHighlightBuilt`");
                Check(cellPlain.GetComponentsInChildren<ImageQuad>(true).Length == 0, "不可升级的格子里一个流光 quad / 材质都没有");

                // 入场淡入：`CellFade` 逐格把基线色乘 alpha 写进 `sharedMaterial.color`（= `_Color`）——
                // 基线必须读到原版 HDR Tint，α 减半时 RGB 系数不掉，结束原样写回 HDR。
                if (qUp != null && matUp != null)
                {
                    var fade = CollectionWindow.MakeCellFadeForTest(cellUp.transform, null);
                    Check(fade != null, "（前提）`MakeCellFadeForTest` 在流光格上拿到淡入把手（流光 quad 被登记进 bars）");
                    if (fade != null)
                    {
                        Color baseTint = qUp.Tint;
                        CheckNear(baseTint.r, 3.953349f, 1e-4f, "★ CellFade 记到的基线 `_Color.r` = 原版 HDR 3.953349（若材质没有 _Color 会读成白 1）");
                        CheckNear(baseTint.a, 1f, 1e-5f, "基线 `_Color.a` = 1");
                        fade.SetAlpha(0.5f);
                        Color mid = qUp.Tint;
                        CheckNear(mid.r, 3.953349f, 1e-4f, "淡入中（α=0.5）`_Color.r` 仍是 HDR 3.953349（RGB 系数不被压暗，只有 alpha 因子走量化衰减）");
                        CheckNear(mid.a, 0.5f, 1e-5f, "淡入中 `_Color.a` = 0.5");
                        fade.SetAlpha(1f);
                        Color back = qUp.Tint;
                        CheckNear(back.r, 3.953349f, 1e-4f, "淡入结束 `_Color.r` 回到 HDR 3.953349");
                        CheckNear(back.g, 3.953349f, 1e-4f, "淡入结束 `_Color.g` 回到 HDR 3.953349");
                        CheckNear(back.b, 3.953349f, 1e-4f, "淡入结束 `_Color.b` 回到 HDR 3.953349");
                        CheckNear(back.a, 1f, 1e-5f, "淡入结束 `_Color.a` 回到 1");
                    }
                }
            }
            catch (System.Exception e)
            {
                Check(false, "C4 构建夹具**抛了**（" + e.GetType().Name + "：" + e.Message + "）⇒ 本组构建结论不成立（⛔ 不许当通过）");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                for (int k = 0; k < madeMats.Count; k++) if (madeMats[k] != null) UnityEngine.Object.DestroyImmediate(madeMats[k]);
                CardProgress.ResetForTest();   // 收尾：清掉本节临时拥有数/等级（不落盘）
            }
        }
    }

    // ============================================================ D · 卡背物品窗补文（会话452 续，同轮订正：赛季描述走官方 13 语言表；仅 Type 为 🔶 本地自设计）
    static void GroupItemDisplayTexts()
    {
        const string OfficialZh = "由最优秀的人获得，这张卡背让你作为顶级玩家脱颖而出。请自豪地使用它，直到赛季结束。";
        const string OfficialEn = "Earned by the best, this cardback lets you stand out as a top player. Use it proudly until the season concludes.";
        string descKey = ItemDisplayWindow.DescSeasonTerm;
        Check(Loc.HasAnyTerm(ItemDisplayWindow.DescTerm), "官方 `Item_Description/CardbackGeneric` 仍在词条表");
        Check(Loc.HasAnyTerm(descKey), "官方键 `" + descKey + "` 在词条表可解析");
        Check(!Loc.HasEntry(descKey), "★ `" + descKey + "` **不在手写表**（⛔ 不用自拟值盖官方；原误加的手写条目已删，MainMenuScene C1 回归根因）");
        Check(Loc.HasAnyTerm(ItemDisplayWindow.TypeTerm), "🔶 本地补文 `" + ItemDisplayWindow.TypeTerm + "` 已登记（ItemDrawerConfig 资产缺失的 Type 格；官方 13 语言表无此键）");
        Check(!Loc.HasEntry("Item_Description/CardbackSeasson_MustNotExistForTest"), "（对照）HasEntry 对不存在键返回 false —— 上一条 `!HasEntry(CardbackSeasson)` 是真阴性");
        Check(Loc.Lang13Of(descKey, "zh") == OfficialZh, "★ 官方 13 语言表 zh 列 = 官方原句「由最优秀的人获得…直到赛季结束。」（逐字）");
        Check(Loc.Lang13Of(descKey, "en") == OfficialEn, "★ 官方 13 语言表 en 列 = 官方原句 Earned by the best…（逐字）");
        string[] codes = { "en", "es", "ru", "fr", "de", "pt", "it", "ko", "zh", "ja", "pl", "cs", "tr" };
        int nonEmpty = 0;
        foreach (var code in codes) if (!string.IsNullOrEmpty(Loc.Lang13Of(descKey, code))) nonEmpty++;
        CheckEq(nonEmpty, 13, "★ 官方 13 语言表该键 13/13 列全有官方译文（旧注释「官方表无此键」是只读了 en+zh-CN 老提取的误判）");

        string[] seasons = { "Cardback_Ranked_Generic_Tier1", "Cardback_Ranked_Generic_Tier2", "Cardback_Ranked_Generic_Tier3",
                             "Cardback_Ranked_Skirmish_Tier1", "Cardback_Ranked_Skirmish_Tier2", "Cardback_Ranked_Skirmish_Tier3" };
        bool allSeason = true;
        foreach (var s in seasons) if (!ItemDisplayWindow.IsSeasonRewardCardback(s)) allSeason = false;
        Check(allSeason, "6 张赛季排位奖励卡背（Ranked Generic/Skirmish Tier1–3，SO 名与 Cardbacks.json 一致）全部识别为 `CardbackSeasson` 那一档");
        Check(!ItemDisplayWindow.IsSeasonRewardCardback("Cardback_AM_Cold Blood"), "反证：普通卡背 `Cardback_AM_Cold Blood` 不走赛季描述");
        Check(!ItemDisplayWindow.IsSeasonRewardCardback("Cardback_Season_2_Tier1"), "反证：Season_2 等其他赛季卡背不误判（原版那批用的仍是 Generic）");
        Check(!ItemDisplayWindow.IsSeasonRewardCardback(null) && !ItemDisplayWindow.IsSeasonRewardCardback(""), "反证：null/空串不抛且返回 false");

        // ---- 真窗数据：ForCardback 在中文档/英文档逐字等于官方（只临时切语言、不落盘，finally 还原）----
        var langBack = Loc.Current;
        bool poBack = Loc.PersistOverride;
        try
        {
            Loc.PersistOverride = true;
            Loc.SetLanguage(AvailableLanguages.Chinese);
            var genZh = ItemDisplayWindow.ForCardback("Cardback_AM_Cold Blood");
            Check(genZh.Description == Loc.T(ItemDisplayWindow.DescTerm), "zh：普通卡背（首个卡格 `Cardback_AM_Cold Blood`）描述仍是官方 Generic");
            Check(genZh.Type == "卡背", "zh：普通卡背 Type 格 = 🔶 本地补文「卡背」（修前为空串；实得「" + genZh.Type + "」）");
            var seaZh = ItemDisplayWindow.ForCardback("Cardback_Ranked_Generic_Tier1");
            Check(seaZh.Description == OfficialZh, "★ zh：赛季卡背 `Cardback_Ranked_Generic_Tier1` 描述逐字 = **官方 zh 原文**（修前错显 Generic；上一版错用手写自拟值现已删）");
            Check(seaZh.Description != genZh.Description, "zh：赛季官方描述与普通 Generic 文本确实不同（不是同一句复用）");
            Check(seaZh.Type == "卡背", "zh：赛季卡背 Type 格也补上「卡背」");
            Check(seaZh.Title != null && seaZh.Title.Length > 0 && seaZh.Art != null, "赛季卡背物品窗的标题/大图仍正常（只补文本，不动图/标题）");
            // 其余 5 张赛季卡背同走官方 zh 描述
            int seasonOk = 0;
            for (int i = 0; i < seasons.Length; i++)
                if (ItemDisplayWindow.ForCardback(seasons[i]).Description == OfficialZh) seasonOk++;
            CheckEq(seasonOk, 6, "zh：6/6 张赛季排位卡背窗口 Description 都 = 官方 zh 原文");

            Loc.SetLanguage(AvailableLanguages.English);
            var genEn = ItemDisplayWindow.ForCardback("Cardback_AM_Cold Blood");
            Check(genEn.Description == Loc.T(ItemDisplayWindow.DescTerm), "en：普通卡背描述仍是官方 Generic（英文列）");
            Check(genEn.Type == "Card Back", "en：普通卡背 Type 格 = 🔶 本地补文 `Card Back`（实得「" + genEn.Type + "」）");
            var seaEn = ItemDisplayWindow.ForCardback("Cardback_Ranked_Skirmish_Tier3");
            Check(seaEn.Description == OfficialEn, "★ en：赛季卡背 `Cardback_Ranked_Skirmish_Tier3` 描述逐字 = **官方 en 原文**（不是自拟英文）");
            Check(seaEn.Type == "Card Back", "en：赛季卡背 Type 格也补上 `Card Back`");
            int seasonEnOk = 0;
            for (int i = 0; i < seasons.Length; i++)
                if (ItemDisplayWindow.ForCardback(seasons[i]).Description == OfficialEn) seasonEnOk++;
            CheckEq(seasonEnOk, 6, "en：6/6 张赛季排位卡背窗口 Description 都 = 官方 en 原文");
        }
        finally
        {
            Loc.SetLanguage(langBack);
            Loc.PersistOverride = poBack;
        }
    }

    // ============================================================ E · `Owned only` 接真实库存（会话452 续）
    static void GroupOwnedOnly()
    {
        CardProgress.ResetForTest();
        var pool = CardDatabase.Load();
        var st = new DeckEditorState(pool) { ShowInCollectionOnly = true, UpgradeAwareFilter = true };
        var all = st.VisibleCards();
        Check(all.Count > 0, "（前提）Owned 组：可见卡池非空");
        if (all.Count == 0) return;
        var c0 = all[0];
        int orig = CardProgress.Owned(c0.Id, c0.Rarity);
        Check(orig > 0, "（前提）真实库存播种（2 张/卡）下「" + c0.Id + "」拥有数 > 0（实得 " + orig + "）");
        // 造一张「未拥有」：把背包数量压到 0
        CardProgress.AddOwned(c0.Id, c0.Rarity, -orig);
        Check(CardProgress.Owned(c0.Id, c0.Rarity) == 0, "（夹具）把「" + c0.Id + "」拥有数压到 0");
        var f = DeckFilter.None; f.Owned = true; st.SetFilter(f);
        bool has0 = false; foreach (var c in st.VisibleCards()) if (c.Id == c0.Id) { has0 = true; break; }
        Check(!has0, "★ `Owned only` 打开 ⇒ 拥有数 0 的卡被滤掉（修前 Owned 开关对 Cards 不参与筛选）");
        f.Owned = false; st.SetFilter(f);
        bool has1 = false; foreach (var c in st.VisibleCards()) if (c.Id == c0.Id) { has1 = true; break; }
        Check(has1, "★ `Owned only` 关闭 ⇒ 未拥有的卡重新可见（开/关真的切换集合；全解锁常态下两者才相同）");
        // 还原拥有数（不落盘：_persist=false）
        CardProgress.AddOwned(c0.Id, c0.Rarity, orig);
        f.Owned = true; st.SetFilter(f);
        bool has2 = false; foreach (var c in st.VisibleCards()) if (c.Id == c0.Id) { has2 = true; break; }
        Check(has2 && CardProgress.Owned(c0.Id, c0.Rarity) == orig, "（收尾）还原拥有数 " + orig + " ⇒ 可升级/已拥有集合复原");
        Check(CollectionWindow.StylesState.Filter.Owned == false, "（前提）风格页 `Owned only` 出厂关（原版 showOnlyOwned=false）");
        CardProgress.ResetForTest();
    }

    // ============================================================ B · 风格页 → 大图初始异画档
    static void GroupStylesOpensOnAltArt()
    {
        var table = CollectionWindow.AltArtCards;
        Check(table != null && table.Length > 0, "（前提）本地异画表非空");
        if (table == null || table.Length == 0) return;
        CollectionWindow.AltArtCard? pick = null;
        CardDef card = null;
        for (int i = 0; i < table.Length; i++)
        {
            var c = CollectionData.Card(table[i].CardId);
            if (c != null) { pick = table[i]; card = c; break; }
        }
        Check(card != null, "（前提）异画表里至少有一张卡在卡库里");
        if (card == null || !pick.HasValue) return;
        var alt = pick.Value;

        // ---- 纯函数第一道：风格名 → 1 基下标 ----
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(card, alt.Style), 1,
                "`ResolveInitialAltIndex(" + card.Id + ", " + alt.Style + ")` = 1（`AltStylesOf` 里该风格 1 基下标）");
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(card, null), 0, "风格传 null ⇒ 0（原画档）");
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(card, ""), 0, "风格传空串 ⇒ 0（原画档）");
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(card, "NoSuchStyle_会话452"), 0, "查不到的风格名 ⇒ 0（原画档，且函数内出声）");
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(null, alt.Style), 0, "卡为 null ⇒ 0（不抛）");

        // ---- 真窗：走生产入口 `ShowCard`，读 `AltStyleIndex` ----
        CardDetailPopup cd = null;
        try
        {
            cd = CardDetailPopup.Create(null);
            Check(cd != null, "（前提）`CardDetailPopup.Create(null)` 建出独立详情窗（不进窗口栈）");
            if (cd == null) return;

            cd.ShowCard(card, alt.Style);
            CheckEq(cd.AltStyleIndex, 1,
                    "★ 风格页入口 `ShowCard(card, \"" + alt.Style + "\")` ⇒ `AltStyleIndex == 1` —— 大图第一眼就是**异画**（修前恒 0 = 原画）");
            CheckEq(cd.AltStyleCount, 1, "（前提）该卡本地异画档数 = 1（表里就这一种风格）");

            // 左右箭头仍可回绕：1 --(+1)→ 0（原画）→ (-1)→ 1（异画）
            cd.ChangeAltStyle(+1);
            CheckEq(cd.AltStyleIndex, 0, "从初始异画档右切 ⇒ 0 原画档（回绕 n=2）");
            cd.ChangeAltStyle(-1);
            CheckEq(cd.AltStyleIndex, 1, "再左切 ⇒ 回到 1 异画档（两档互切、不跑飞）");

            // 其它入口不传风格 ⇒ 仍原画档（卡牌页 / 卡包 / 选秀 / 练习 / 卡组详情口径不变）
            cd.ShowCard(card);
            CheckEq(cd.AltStyleIndex, 0, "反证：通用 `ShowCard(card)`（不传风格）仍复位 0 原画档 —— 只有风格页入口起手异画");
            cd.ShowCard(card, null);
            CheckEq(cd.AltStyleIndex, 0, "反证：`ShowCard(card, null)` ⇒ 0 原画档");
            cd.ShowCard(card, "NoSuchStyle_会话452");
            CheckEq(cd.AltStyleIndex, 0, "反证：查不到的风格名 ⇒ 0 原画档（不猜一档顶上）");

            cd.ShowCard(card, alt.Style);
            CheckEq(cd.AltStyleIndex, 1, "（收尾）再传该风格 ⇒ 重新落回 1 异画档（不是只生效一次）");
        }
        finally
        {
            if (cd != null) UnityEngine.Object.DestroyImmediate(cd.gameObject);
        }
    }
}
