// B103F4_Assert.cs — 执行代理 `B103_F4`（2026-10-30 · 第一百零三会话 · 波 1）
//
// ============================ 这件活是什么 ============================
// `资料/完全复刻/判据/AUD06_链路验收_第2轮.md` §六·6.1 / §6.2 的两条「**断言通过、玩家那条路可以整个坏掉**」：
//
// ① `FP-FORGE-02`（锻造领奖）：玩家那颗钮走 `Shell/ForgeTab.cs:1241 ClaimCell → ForgeData.ClaimAll`
//    （原版「点任意格 = 一次全领」），而 `Editor/RewardsScene.cs:3643` 驱动的是**单格** `ForgeData.Claim`。
//    🔴 **2026-10-30（本代理现读）就地校正 AUD06 的一句话**：AUD06 说「玩家真实走的那条路零断言」——
//    **不准确**：`Editor/RewardsScene.cs:4592` 的 A441 那一击**已经**是「点 `ClaimHit` 节点」的真路径了。
//    真正缺的是**语义**：那一击的夹具里**只有一格可领**（`ForgeData.Init` 每个阵营的 `points` 恰好等于本格门槛）
//    ⇒ 「一次全领」这条口径**从来没有被压到过**（只领一格也照样全绿）。
//    ⇒ 本文件补的正是那一格：**三格同时可领、点一下、断三格一起变已领**。
//
// ② `FP-FORGE-05`（卡包详情窗）：自检只直调 `ShopTabPage.OpenBoosterInfo(0)`（= 公开口），
//    玩家那颗（`Shell/ShopTabPage.cs:562` 的 `InfoHit`）与**原版那条链**（`TryOpenContainerArmy`）都零断言。
//
// ============================ 判据（⛔ 不是我挑的）============================
// ① `ForgeRewardItemContainer__ClickClaim.c` → `Everguild.LiveOps.Forge.CollectRewards`：
//    回包 `RewardService.Collect(rewards, showAnimation: 1, …)`（全文与出处见 `Shell/ForgeTab.cs` 的 `ClaimCell` 方法头）；
//    `Everguild/LiveOps/Forge.cs:54-61` 的 `GetRewardsToCollect()` = `rewards.Skip(rewardsCollected).Where(r => currentPoints >= r.Points)`
//    ⇒ **经验够几档就一次领几档**（本仓等价物 = `Shell/ForgeData.cs:262 ClaimAll`）。
// ② 原版 `RankedDeckSelector.OnGoToStoreButtonClick`（`cpp2il/out_cpp2il_dev_ilspy/RankedDeckSelector.cs:527-545`）：
//    `var openData = new ShopWindow.OpenData { army = currentArmy };` ＋ `startTab = BoosterShopTab` ⇒ 开商店**直奔卡包页**；
//    `BoosterShopTab.OnOpen`（`out_cpp2il_dev_ilspy/BoosterShopTab.cs:76`）⇒ `TryOpenContainerArmy(openData)`；
//    方法体（第一权威 `decomp_full/BoosterShopTab__TryOpenContainerArmy.c` + ILSpy `:89-140`）逐句 =
//      `army == Neutral ⇒ return` → 遍历报价、`cardArmy` 相符的那件 `GetComponent<ShopOfferContainer>()?.OpenContainer()`
//      → **`context.army = CardArmy.Neutral`**（消费掉这次提示，⇒ 再切回本页不会重复开）。
//    🔴 **本代理的结论：原版这条链【是通的】，不是「判据为空」**（判 D 的三个前提一个都不成立）：
//      · 有调用点：`BoosterShopTab.OnOpen`（`out_cpp2il_dev_ilspy/BoosterShopTab.cs:76`，`decomp_full/BoosterShopTab__OnOpen.c` 同）；
//      · 唯一生产者 `RankedDeckSelector.OnGoToStoreButtonClick` 存在且赋 `army = currentArmy`（非 Neutral）；
//      · 不是内联假象：`.c` 与 ILSpy 都给出了**完整可读**的方法体（见上）。
//    ⇒ 所以**不**按铁律 11 例外① 判「判据为空」，本文件按**真链路**补断言。
//    ⚠️ 同时如实记一条**与原版的差异**（不改代码、只记账）：原版那颗「开详情窗」的入口是
//    `ShopOfferContainer.OnClick()`（`decomp_full/ShopOfferContainer__OnClick.c` = 无条件 `OpenContainer()`，
//    `OpenContainer` 取 offer 的 `Popup` 引用、**取不到才**回落 `base.OnClick()` 的购买路）。
//    我们那批格是 `CatalogItemContainer` 那族（只画抽屉、没有 popup 引用）⇒ **点主图开窗这一颗是我们补的**。
//    它**不是** `TryOpenContainerArmy` 的等价物（那条链由 `Setup()` 自动触发、只在带阵营提示时走）——
//    两者是**两条不同的玩家入口**，本文件两条各断一次。
//
// ============================ 怎么用（宿主接线归调度台）============================
//   `Editor/RewardsScene.cs`（锻造页在那里）：
//       B103F4_Assert.RunForge(win);
//       pass += B103F4_Assert.Pass; fail += B103F4_Assert.Fail;
//   `Editor/ShopScene.cs`（商店）：
//       B103F4_Assert.RunShop(win.Manager);   // 它自己建/拆自己的商店窗
//       pass += B103F4_Assert.Pass; fail += B103F4_Assert.Fail;
//
//   ⚠️ **两个入口各自有 sink**（`Pass` / `Fail` 是两者之和）—— 失败不会记进别人账上。
//   ⚠️ `RunForge(null)` 会自己建一扇 `RewardsWindow`；`RunShop(null)` 会用 `WindowsManager.EnsureHost()`。
//      两者**都会开全屏窗**（`OpenWindow` 的 Fullscreen 支会 `HideAllWindows`）⇒ 接线时**放在该宿主那一段的末尾**，
//      跑完它自己 `Close()`（`Close` → `NotifyClosed` → `ShowPreviousWindow`，把宿主的窗带回来）+ `DestroyImmediate`。
//   ⚠️ `RunForge` 会改 `ForgeData`（**全局静态**）⇒ 它在 `finally` 里把**已领格数 / 经验 / 选中阵营**逐项还原并 `Refresh()`。
//
// ============================ 🔴 灭自证（🧨 改坏法写在各条文案里）============================
//   · F6：把 `Shell/ForgeTab.cs` 的 `ClaimCell` 里 `ForgeData.ClaimAll(a, out why)` 改回**只领一格**
//         （`ForgeData.Claim(a, i, out why); n = 1;`）⇒ F6 红（实得 lv0+1）+ F7 红（窗里只有 1 条奖励）。
//   · F8：反过来「不看经验、把整条轨道全领掉」⇒ F8 红（第 lv0+K 格也会变 Collected）。
//       ⇒ F6 与 F8 **结构上不可能同时绿**：一个只领一格、一个全领，两边的读数互相排斥。
//   · S9：删掉 `Shell/ShopTabPage.cs` 的 `TryOpenContainerArmy` 末尾那句 `ctx.army = ArmyIcons.Neutral;`
//         ⇒ 开完商店之后 `OpenData.army` 仍是那个阵营 ⇒ S9 红。
//         （⚠️ 「切走再切回不重开」那条**不能**当它的证据 —— 本仓 `ShopWindow.Open()` 会把 `_openData` 清空，
//           第二次 `Setup` 在 `ctx == null` 就返回了，见那一节的注释。）
//   · S12：把 `InfoHit` 的 `() => OpenBoosterInfo(idx)` 写成固定下标 ⇒ S12 红（弹窗 `Index` 对不上）。
//   · 🆕 **2026-10-31（`B106_W44`）D 段（弹窗内购买后的收尾）**：
//     D2 删掉 `Shell/BoosterInfoPopup.cs` 的 `Buy()` 里那句 `_buyBtn.SetSoftDisabled(true)`
//        ⇒ D2（价签变灰）红、D3（真灰）红，而 D1（拥有数 +1）**仍绿** ⇒ 三条互相独立、缺一不可。
//     D4 把 `Buy()` 里那句改成 `Close()`（= 原版**没有**的「买完关窗」）⇒ D4（窗没关）红。
using System;
using CardPresentation;
using UnityEngine;

/// <summary>执行代理 `B103_F4`：锻造领奖的「一次全领」+ 卡包详情窗的两条玩家入口（AUD06 §6.1 / §6.2）。</summary>
public static class B103F4_Assert
{
    static readonly CheckSink _forge = new CheckSink("[B103F4·Forge] ") { Near = MenuNearStyle.Compact2 };
    static readonly CheckSink _shop = new CheckSink("[B103F4·Shop] ") { Near = MenuNearStyle.Compact2 };

    /// <summary>两段合计（宿主按下面两行取值接线即可）。</summary>
    public static int Pass { get { return _forge.Pass + _shop.Pass; } }
    public static int Fail { get { return _forge.Fail + _shop.Fail; } }

    static void FC<T>(T got, T want, string msg) { MenuCheck.Check(_forge, got, want, msg); }
    static void FT(bool c, string msg) { MenuCheck.True(_forge, c, msg); }
    static void SC<T>(T got, T want, string msg) { MenuCheck.Check(_shop, got, want, msg); }
    static void ST(bool c, string msg) { MenuCheck.True(_shop, c, msg); }

    // ============================================================ 真的点一下（命中走 PointerLayer）

    /// <summary>把一颗按钮**按它渲出来那一块的中心**点一下（走 `PointerLayer` 真路径）。
    /// <para>与 `Editor/RewardsScene.cs:566 ClickButtonByQuad` **同一套三步**（渲出来那块的中心 → 设计帧换算 →
    /// `PointerLayer.ButtonAt/ClickAt`），但那份是**那个宿主的私有件**（拿它的 `Check` 去断会把失败记进别人账）
    /// ⇒ 这里按本文件的 sink 重写一份。**判据（中心怎么量）只此一份**：`MenuDraw.QuadRectPx` +
    /// `MenuCheck.PointerFramePxFromDesign`，⛔ 别在这里再手搓一遍乘 108。</para></summary>
    static bool ClickByQuad(CheckSink s, Transform node, WindowButton wb, string what)
    {
        var q = node != null ? node.GetComponentInChildren<ImageQuad>() : null;
        float x1, y1, x2, y2;
        if (!MenuDraw.QuadRectPx(q, out x1, out y1, out x2, out y2))
        {
            MenuCheck.True(s, false, what + "：量不到它渲出来的矩形（没有 `ImageQuad` ⇒ 真鼠标点不到）");
            return false;
        }
        var c = MenuCheck.PointerFramePxFromDesign(new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f), q.transform);
        var pl = PointerLayer.Instance;
        var got = pl != null ? pl.ButtonAt(c.x, c.y) : null;
        bool premiseOk = pl != null && wb != null && got == wb;
        // 🆕 **2026-10-31（`B106_W79`）**：失败时**指名**（原来只有「引用不等」四个字，查不下去）——
        //   中心那颗**是谁**（名字 / 所属窗 / 所属商店页的宿主状态 / 父链）+ 这一点上**全部候选**。
        //   判据 → `报告/B106_D5.md` §三·「还缺什么」①②③；只读口 = `PointerLayer.ButtonsAtForTest` +
        //   `ShopTabPage.OwnerWin`（两处都追加在类尾）。
        string why = pl == null
            ? " —— ⚠️ 这一刻 `PointerLayer` 根本取不到（真鼠标这条路没得走）"
            : " —— 中心 (" + c.x.ToString("F1") + ", " + c.y.ToString("F1") + ")";
        if (!premiseOk && pl != null)
            why += " —— 实得 = " + HitIdentity(got) + "；这一点上的全部候选 = " + CandidatesAt(c.x, c.y);
        MenuCheck.True(s, premiseOk,
            what + "：（前提）它**渲出来那一块的中心**命中的就是这一颗（引用相等 ⇒ 真鼠标点得到）" + why);
        return pl != null && pl.ClickAt(c.x, c.y);
    }

    // ============================================================ ① FP-FORGE-02

    /// <summary>`FP-FORGE-02`：**打玩家入口**（那颗 `ClaimHit`）⇒ 断「**一次全领**」。
    /// <paramref name="win"/> 传宿主已经开着的那扇奖励窗；传 `null` 就自己建一扇（跑完拆掉）。</summary>
    public static void RunForge(RewardsWindow win = null)
    {
        _forge.Pass = 0; _forge.Fail = 0;
        MenuCheck.Section(_forge, "B103_F4 ① FP-FORGE-02：点 `ClaimHit` ⇒ **一次全领**（原版 `ClickClaim` → `Forge.CollectRewards`）");

        RewardsWindow own = null;
        int prevVisual = -1;
        string origArmy = ForgeData.Selected;
        string army = origArmy;
        int lv0 = 0, p0 = 0;
        bool restoreNeeded = false;
        try
        {
            if (win == null)
            {
                var mgr = WindowsManager.EnsureHost();
                own = RewardsWindow.Create(mgr);
                mgr.OpenWindow(own);
                win = own;
            }
            FT(win != null, "（前提）拿到了一扇 `RewardsWindow`（锻造页在里面）");
            if (win == null) return;

            var tabNode = MenuCheck.FindChild(win.transform, "Forge Tab");
            var ft = tabNode != null ? tabNode.GetComponent<ForgeTab>() : null;
            FT(ft != null, "（前提）`Forge Tab` 节点上挂着 `ForgeTab`");
            if (ft == null) return;

            FT(win.tabButtons != null, "（前提）奖励窗的左栏键建出来了");
            if (win.tabButtons != null)
            {
                prevVisual = win.tabButtons.CurrentVisualIndex;
                win.tabButtons.Click(2);                       // 视觉第 3 键 = Forge（`RewardsWindow.Buttons` 第 3 项）
            }
            // 前提：锻造成了**当前页**（`PointerLayer` 的命中表只收激活链上的 quad ⇒ 页不亮就点不到）
            FT(win.CurrentTab == WindowTabType.Forge, "（前提）锻造页现在是当前页（`CurrentTab == Forge`）");

            var track = MenuCheck.FindChild(ft.transform, "Rewards Scroll View");
            var content = track != null ? MenuCheck.FindChild(track, "Rewards Content") : null;
            FT(content != null, "（前提）奖励轨道的内容节点 `Rewards Content` 找得到");
            if (content == null) return;

            // ---- 挑一个等级不贴顶的阵营（本段要连领 3 格）----
            lv0 = ForgeData.LevelOf(army); p0 = ForgeData.PointsOf(army);
            if (lv0 > ForgeData.MaxLevel - 3)
            {
                foreach (var a in ForgeData.Armies)
                    if (ForgeData.LevelOf(a) <= ForgeData.MaxLevel - 3) { army = a; break; }
                if (army != origArmy) ft.SelectArmy(army);     // = 生产入口（换阵营）
                lv0 = ForgeData.LevelOf(army); p0 = ForgeData.PointsOf(army);
            }
            FT(lv0 <= ForgeData.MaxLevel - 3,
                "（前提）`" + army + "` 的已领格数 = " + lv0 + "（≤ " + (ForgeData.MaxLevel - 3) + "，够连领 3 格）");

            const int K = 3;
            int need = ForgeData.NeededAt(lv0 + K - 1);        // 三格全部达标所需的**累计**经验
            if (ForgeData.PointsOf(army) < need) ForgeData.AddPoints(army, need - ForgeData.PointsOf(army));
            restoreNeeded = true;                              // 从这里起 `ForgeData` 已被改过
            FT(ForgeData.PointsOf(army) >= need,
                "（前提）经验推到够连领 " + K + " 格（= `NeededAt(" + (lv0 + K - 1) + ")` = " + need + "）");
            FT(ForgeData.LevelOf(army) == lv0, "（前提）此刻已领格数仍是 " + lv0 + "（一格都还没领）");

            ft.Refresh(); ft.FocusClaimable();                  // 生产刷新 + 把该领那格对到视口中心

            FC(ForgeData.StateAt(army, lv0), ForgeData.ToCollect,
                "（前提）第 " + (lv0 + 1) + " 格是 `ToCollect`（0 基 " + lv0 + "）");
            for (int k = 1; k < K; k++)
                FC(ForgeData.StateAt(army, lv0 + k), ForgeData.ToCollectButFirstRedeemThePrevious,
                    "（前提）第 " + (lv0 + k + 1) + " 格 = `ToCollectButFirstRedeemThePrevious`"
                    + "（经验够、前面还没领 —— 原版这一档**不开 Claim 钮**，所以整条轨道上只有第 " + (lv0 + 1) + " 格有钮）");

            var cell = MenuCheck.FindChild(content, "ForgeCell_" + lv0);
            FT(cell != null, "（前提）第 " + (lv0 + 1) + " 格的节点 `ForgeCell_" + lv0 + "` 建出来了（在视口里）");
            var hit = cell != null ? cell.Find("ClaimHit") : null;
            var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
            FT(wb != null, "（前提）这一格有 `ClaimHit`（玩家真点得到的那颗命中区）");
            if (wb == null) return;

            FC(RewardWindowFixture.OpenRewardWindowCount(), 0, "（前提）点之前场上没有遗留的领奖窗");
            bool clicked = ClickByQuad(_forge, hit, wb, "锻造轨道第 " + (lv0 + 1) + " 格的 `ClaimHit`");
            FT(clicked, "…这一下点在它**渲出来那块的中心**上（走 `PointerLayer` 真命中，⛔ 不是直调 `ClaimCell`）");

            // ---- 结果：**一次全领** ----
            FC(ForgeData.LevelOf(army), lv0 + K,
                "★★ 点**一格** ⇒ 已领格数一次跳到 **" + (lv0 + K) + "**（= 原版 `Forge.CollectRewards` 的"
                + " `Skip(rewardsCollected).Where(points >= r.Points)`：经验够几档就一次领几档）"
                + "｜🧨 `ClaimCell` 改回「只领那一格」⇒ 这里是 " + (lv0 + 1) + " ⇒ 本条红");

            var rw = RewardWindowFixture.FindOpenRewardWindow();
            FT(rw != null, "★ …而且弹了领奖窗（原版 `RewardService.Collect(rewards, showAnimation: 1, …)`）");
            if (rw != null)
            {
                var rc = rw.Context;
                FC(rc != null && rc.Rewards != null ? rc.Rewards.Length : -1, K,
                    "★★ 窗里铺的是**本批全部 " + K + " 条**奖励（= 回包里那个**数组**，⛔ 不是单条）"
                    + "｜🧨 只领一格 ⇒ 这里是 1 ⇒ 红");
            }
            RewardWindowFixture.DismissRewardWindows();          // 弹窗会把底窗压到 Background ⇒ 先关掉再读页面

            // ---- 结果：三格全 Collected、第 4 格**没被多领** ----
            for (int k = 0; k < K; k++)
                FC(ForgeData.StateAt(army, lv0 + k), ForgeData.Collected,
                    "★ 第 " + (lv0 + k + 1) + " 格被一起领掉（`Collected`）");
            FT(ForgeData.StateAt(army, lv0 + K) != ForgeData.Collected,
                "★★ 第 " + (lv0 + K + 1) + " 格**没有**被多领（经验还不够它 —— 一次全领 ≠ 全轨清空）"
                + "｜🧨 让 `ClaimAll` 不看经验把整条轨道全领 ⇒ 本条红（与上一条 `LevelOf` 互相钉死）");
            FT(!ForgeData.HasToCollect(army), "★ 领完 ⇒ `hasToCollectReward` 变假（可领光效灭）");

            int hits = 0;
            foreach (var t in content.GetComponentsInChildren<Transform>(true))
                if (t.name == "ClaimHit") hits++;
            FC(hits, 0, "★ 重建之后整条轨道上**一个 Claim 钮都不剩**（重建走的是 `Refresh()`，不是我们手摆的）");
        }
        finally
        {
            // ---- 还原（`ForgeData` 是全局静态；后面几张截图还要拍「可领态」）----
            if (restoreNeeded)
            {
                ForgeData.SetLevelForTest(army, lv0);
                int cur = ForgeData.PointsOf(army);
                if (cur != p0) ForgeData.AddPoints(army, p0 - cur);
            }
            if (win != null && win.tabButtons != null)
            {
                var tabNode2 = MenuCheck.FindChild(win.transform, "Forge Tab");
                var ft2 = tabNode2 != null ? tabNode2.GetComponent<ForgeTab>() : null;
                if (ft2 != null)
                {
                    if (army != origArmy) ft2.SelectArmy(origArmy);
                    else { ft2.Refresh(); ft2.FocusClaimable(); }
                }
                if (prevVisual >= 0 && prevVisual != win.tabButtons.CurrentVisualIndex)
                    win.tabButtons.Click(prevVisual);
            }
            if (own != null)
            {
                RewardWindowFixture.DismissRewardWindows();
                own.Close();
                UnityEngine.Object.DestroyImmediate(own.gameObject);
            }
        }
    }

    // ============================================================ ② FP-FORGE-05

    /// <summary>`FP-FORGE-05`：卡包详情窗的**两条玩家入口**各打一次 ——
    /// ① 原版链 `BoosterShopTab.TryOpenContainerArmy`（带阵营提示开商店 ⇒ 自动开对应那件 + 消费掉提示）；
    /// ② 我们补的那颗 `InfoHit`（点卡包格的主图 ⇒ 开详情窗）。
    /// <para>⚠️ 它自己建/拆商店窗（`WindowsManager.OpenWindow` 的 Fullscreen 支会 `HideAllWindows`）⇒
    /// 宿主接线时放在那一段**末尾**。跑完逐扇 `Close()`（`NotifyClosed` → `ShowPreviousWindow` 把底窗带回来）。</para></summary>
    public static void RunShop(WindowsManager mgr = null)
    {
        _shop.Pass = 0; _shop.Fail = 0;
        MenuCheck.Section(_shop, "B103_F4 ② FP-FORGE-05：卡包详情窗的两条玩家入口（原版 `TryOpenContainerArmy` / 我们的 `InfoHit`）");

        if (mgr == null) mgr = WindowsManager.EnsureHost();
        ST(mgr != null, "（前提）有 `WindowsManager`（两条链都要靠它开窗）");
        if (mgr == null) return;

        // 🆕 **2026-10-31（`B106_W79`）**：**进场基线** —— 本段自己建任何窗之前，场上不许已经有
        //   「宿主窗已销毁、页却仍激活」的 `ShopTabPage`。这一条与 ② 段 B 开头那条**成对**：
        //   两条一起把「陈旧页是【本段之前】就有的」还是「【本段 A 段】自己造出来的」分开（红在哪一条就知道）。
        CheckNoOrphanShopPages(_shop, "进场基线（本段建窗之前）");

        int armyUM = ArmyIcons.Id("Ultramarines");
        int armyDA = ArmyIcons.Id("DarkAngels");
        ST(armyUM > 0 && armyDA > 0, "（前提）阵营表查得到 Ultramarines / DarkAngels（实测 " + armyUM + " / " + armyDA + "）");

        // ---- A：原版链 —— 带阵营提示开商店 ⇒ 落卡包页 + 自动开对应那件的详情窗 + 消费掉提示 ----
        ShopWindow w = null;
        try
        {
            var ctx = new ShopWindow.OpenData(armyUM);
            w = ShopWindow.Create(mgr, ctx);
            ST(w != null, "（前提）商店窗建得出来（`ShopWindow.Create(mgr, OpenData)`）");
            if (w == null) return;
            mgr.OpenWindow(w);                                    // = 原版 `OpenWindow(shopWindow, openData, …)` 那一跳

            SC(w.CurrentTab, WindowTabType.ShopCrates,
                "★ 带阵营提示开商店 ⇒ 落在 **Boosters/Crates 页**（原版 `GameWindowWithTabsOptions.startTab = BoosterShopTab`）"
                + "｜🧨 `StartVisualIndex` 里那条 `army != Neutral` 分支删掉 ⇒ 本条红（会落第 1 页 Cards）");

            var page = w.PageOf(ShopTabPage.CratesPage);
            ST(page != null, "（前提）第 5 页（Crates/Boosters）的 `ShopTabPage` 拿得到");
            if (page != null)
            {
                SC(page.LastAutoOpenedOffer, 0,
                    "★★ 原版 `TryOpenContainerArmy` 真的跑了：按 `OpenData.army` 命中**第 1 件**（`Ultramarines Booster`，`_cards[0]`）"
                    + "｜🧨 把 `Setup()` 末尾那句 `TryOpenContainerArmy()` 删掉 ⇒ 这里是 −1 ⇒ 红");

                var pop = page.LastBoosterInfo;
                ST(pop != null, "★★ …并且**真的开了那件的详情窗**（原版 `ShopOfferContainer.OpenContainer()` 那一跳）");
                if (pop != null)
                {
                    SC(pop.Page, ShopTabPage.CratesPage, "★ …弹窗的页 = Crates 页（4）");
                    SC(pop.Index, 0, "★ …弹窗的件号 = 0（= 命中的那件；⛔ 不是「随便开第 0 件」—— 页与件号一起断）");
                    pop.Close();                                  // 弹窗会把商店窗压到 Background ⇒ 关掉再往下
                }
                SC(ctx.army, ArmyIcons.Neutral,
                    "★★ 那次提示被**消费掉**了（原版 `context.army = CardArmy.Neutral`，`.c` 末句）"
                    + "｜🧨 删掉 `Shell/ShopTabPage.cs` 的 `TryOpenContainerArmy` 末尾那句 ⇒ 本条红");

                // 提示只消费一次：**切走再切回**不该再自动开一次。
                // 🔴 **2026-10-30（本代理查实，如实标）**：这一条今天**测得比原版粗** —— 本仓
                //   `Shell/ShopWindow.cs:167` 的 `Open()` 末尾会 `_openData = null`（`B103_R1` 2026-10-30 加的），
                //   而 `Context = _openData ?? Data as OpenData`、`OpenWindow` 又把 `Data` 清成 null
                //   ⇒ 第二次 `Setup` 在 `TryOpenContainerArmy` 的第一句 `if (ctx == null) return;` 就走了，
                //   **比原版早一句**（原版 `data` 一直在，只是 `army` 被清成 Neutral）。
                //   ⇒ 「消费」这件事真正钉住的是上面那条 `ctx.army == ArmyIcons.Neutral`；
                //     本条只钉**玩家可见结果**（切回来不会再弹一扇），不假装能区分这两条路。
                int popupsNow = mgr.GetOpenWindow<BoosterInfoPopup>() != null ? 1 : 0;
                SC(popupsNow, 0, "（编排）关掉之后场上没有开着的卡包详情窗");
                w.tabButtons.Click(0);                            // 切到 Cards 页
                w.tabButtons.Click(4);                            // 再切回 Crates 页（= 重新跑一次 `Setup → TryOpenContainerArmy`）
                SC(page.LastAutoOpenedOffer, -1,
                    "★★ 切走再切回 ⇒ **不再自动开**（玩家的那个提示只消费一次）"
                    + "｜⚠️ 今天它在 `ctx == null` 那一句就返回（见本段注释），⛔ 别把这条当「消费」的证据");
                ST(mgr.GetOpenWindow<BoosterInfoPopup>() == null,
                    "★ …而且场上**没有多出一扇**卡包详情窗");
            }
        }
        finally
        {
            if (w != null) { BoosterInfoPopup p; if ((p = mgr.GetOpenWindow<BoosterInfoPopup>()) != null) p.Close(); w.Close(); UnityEngine.Object.DestroyImmediate(w.gameObject); }
        }

        // ---- B：我们那颗 `InfoHit` —— 点卡包格的主图 ⇒ 开详情窗（⛔ 不是直调 `OpenBoosterInfo`）----
        ShopWindow w2 = null;
        try
        {
            CheckNoOrphanShopPages(_shop, "② 段 B 建 w2 之前（点 `InfoHit` 的那一现场）");
            w2 = ShopWindow.Create(mgr);                          // 不带提示 ⇒ 落第 1 页（Cards）
            ST(w2 != null, "（前提）第二扇商店窗建得出来");
            if (w2 == null) return;
            mgr.OpenWindow(w2);
            // 🆕 会话444（B2 Phase B 第一片）迁移：现实页0 = 真实 Packs（BoosterShopTab → ShopCrates），格 = `BoosterOfferCell` 的 `BoosterOfferContainer_i`。
            //   整卡入口节点名 = `raycast target`（原版 EverguildButton；旧 Catalog `InfoHit` 已随假卡包下线）→ 同一条 `OpenBoosterInfo(idx)`。
            SC(w2.CurrentTab, WindowTabType.ShopCrates, "（前提）不带阵营提示 ⇒ 落真实 Packs 页（`ShopCrates`；旧 Cards 假卡包页已撤）");

            var page0 = w2.PageOf(0);
            ST(page0 != null, "（前提）第 1 页（真实 Packs）的 `ShopTabPage` 拿得到");
            if (page0 != null)
            {
                var cell0 = page0.transform.Find("Packs Scroll View/Viewport/Content/BoosterOfferContainer_0");
                ST(cell0 != null, "（前提）真实 Packs 第 1 格 `BoosterOfferContainer_0` 在");
                var infoHit = cell0 != null ? cell0.Find("raycast target") : null;
                var infoWb = infoHit != null ? infoHit.GetComponent<WindowButton>() : null;
                ST(infoWb != null, "（前提）真实卡包格上有整卡命中区 `raycast target`（透明 WindowButton；原版整卡 OnClick→OpenContainer）");
                if (infoWb != null)
                {
                    bool ok = ClickByQuad(_shop, infoHit, infoWb, "真实 Packs 第 1 件的整卡命中区 `raycast target`");
                    ST(ok, "…这一下点在它**渲出来那块的中心**上（真鼠标点得到；`PointerLayer.ButtonAt` 选中整卡 WindowButton）");
                    var pop = page0.LastBoosterInfo;
                    ST(pop != null, "★★ 点**整卡** ⇒ 开出卡包详情窗（原版整卡 OnClick→OpenContainer 的复刻入口）"
                        + "｜🧨 删掉 `BoosterOfferCell` 的整卡 `MenuDraw.Hit(cell, \"raycast target\", …)` ⇒ 前面前提先红、这里也红");
                    if (pop != null)
                    {
                        SC(pop.Page, 0, "★ …弹窗的页 = 0（真实 Packs）");
                        SC(pop.Index, 0,
                            "★★ …件号 = **被点的那一件**（0）｜🧨 把 `() => OpenBoosterInfo(idx)` 写成固定下标 ⇒ 本条红");
                        pop.Close();
                    }
                }
            }
        }
        finally
        {
            if (w2 != null) { BoosterInfoPopup p; if ((p = mgr.GetOpenWindow<BoosterInfoPopup>()) != null) p.Close(); w2.Close(); UnityEngine.Object.DestroyImmediate(w2.gameObject); }
        }

        // ---- C：负例 —— 阵营在卡包页上**没有对应那件** ⇒ 不弹窗、也**不消费**提示 ----
        ShopWindow w3 = null;
        try
        {
            var ctxDA = new ShopWindow.OpenData(armyDA);          // DarkAngels：`_cards` 那四件里没有它
            w3 = ShopWindow.Create(mgr, ctxDA);
            ST(w3 != null, "（前提）第三扇商店窗建得出来（带一个**本页没有对应卡包**的阵营）");
            if (w3 == null) return;
            mgr.OpenWindow(w3);

            var page = w3.PageOf(ShopTabPage.CratesPage);
            ST(page != null, "（前提）Crates 页在");
            if (page != null)
            {
                SC(page.LastAutoOpenedOffer, -1,
                    "★ 本页没有 DarkAngels 的卡包 ⇒ **不自动开**（原版这一支不出声、也不开窗）");
                ST(mgr.GetOpenWindow<BoosterInfoPopup>() == null, "★ …场上没有卡包详情窗");
                SC(ctxDA.army, armyDA,
                    "★★ …而且那个提示**原样留着**（原版只在**命中**那一支写 `= 0`，⛔ 别「顺手清掉」）"
                    + "｜🧨 把 `ctx.army = Neutral` 挪到 for 循环之前 ⇒ 本条红");
            }
        }
        finally
        {
            if (w3 != null) { BoosterInfoPopup p; if ((p = mgr.GetOpenWindow<BoosterInfoPopup>()) != null) p.Close(); w3.Close(); UnityEngine.Object.DestroyImmediate(w3.gameObject); }
        }

        // ---- D：🆕 2026-10-31（`B106_W44`）弹窗内购买 ⇒ **收尾**（价签灰了 / 窗没关 / 拥有数 +1）----
        //
        // 判据（第一权威 = 反编译）= 原版 `BoosterInfoPopup.ProcessPurchase`
        //   （ILSpy `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/BoosterInfoPopup.cs:331-360`；
        //    `.c` = `d:/2/tools/decomp_full/BoosterInfoPopup__ProcessPurchase.c`）前四句逐字：
        //   `if (loading) return;` → `loading = true;` → `priceDisplayButton.Interactable = false;` → 发起购买；
        //   成功/失败两个回调**都只** `loading = false` + `refreshCallback`（= `Refresh()`）—— **两个都不 `Close()`**。
        // ⇒ 收尾 = **价签置灰 + 刷新，窗不关**。
        //
        // ⚠️ 为什么不用第 1 页第 1 件（`B106_W27` 报告 §③-1 那份补丁的写法）—— 两条现读的反证：
        //   ① 那件 `Owned = 3`（`ShopData._cards[0]`）⇒ `ShopTabPage.Buy` 的第二个 `else if (IsOwnedCell(idx))`
        //      直接 `RefuseOwned` ⇒ **买了也不 +1**，断言恒红；
        //   ② 第 4/5 页（Crates）是**容器档** ⇒ 买完开的是**全屏**开包窗，`OpenWindow` 的全屏支会
        //      `HideAllWindows`（= `CurrentState = Closed`）⇒ 本窗被关掉，测不到「窗不关」。
        // ⇒ 用第 3 页（Items）第 3 件 `Avatar Border: Servo`：`Owned = 0` · 无限购（`AvailableMax = 0`）·
        //   `600 ≤ 余额 2000` · **商品档** ⇒ 买完只压上一扇**领奖窗**（本窗变 `Background`，**不是** `Closed`）。
        ShopWindow w4 = null;
        try
        {
            w4 = ShopWindow.Create(mgr);
            ST(w4 != null, "（前提）第四扇商店窗建得出来（弹窗内购买那一段）");
            if (w4 == null) return;
            mgr.OpenWindow(w4);

            const int pgD = 2, cellD = 2;                     // Items 页第 3 件 = `Avatar Border: Servo`
            var pageD = w4.PageOf(pgD);
            ST(pageD != null, "（前提）第 3 页（Items）的 `ShopTabPage` 拿得到");
            if (pageD == null) return;

            int ownedBefore = ShopData.OwnedOf(pgD, cellD);
            SC(ownedBefore, 0, "（前提）这一件**未拥有** —— 否则 `Buy` 走「已拥有」那一支、根本进不了购买链");
            ST(ShopData.Offers(pgD).Length > cellD && ShopData.Offers(pgD)[cellD].Type != "Booster Pack",
                "（前提）它是**商品档**（买完开领奖窗；容器档会开全屏开包窗、把本窗关掉）");
            ST(!ShopData.SoldOut(pgD, cellD) && ShopTabPage.CanAfford(pgD, cellD),
                "（前提）没有售罄、也买得起（`SoldOut == false` 且 `CanAfford == true`）");

            var pop = pageD.OpenBoosterInfo(cellD);
            ST(pop != null, "（前提）开了这一件的卡包详情窗（走 `OpenBoosterInfo` —— 与 `InfoHit` 同一条入口）");
            if (pop != null)
            {
                // 价签命中区 = `Price Display` 的**直接子件** `Hit`（`MenuDraw.Hit(pd, "Hit", …)` 的父是 `pd`）。
                // ⛔ **别用 `MenuCheck.FindChild(pop.transform, "Hit")`** —— 它是递归子树，会先抓到关窗钮/工具提示
                //    那两颗（判据 → `Editor/MenuCheck.cs` 的 `FindChild` doc 里那条 2026-10-31 的提醒）。
                var priceNode = MenuCheck.FindChild(pop.transform, "Price Display");
                var buyHit = priceNode != null ? priceNode.Find("Hit") : null;
                var wbBuy = buyHit != null ? buyHit.GetComponent<WindowButton>() : null;
                ST(wbBuy != null, "（前提）价签有命中区（`Price Display/Hit`）且上面挂着 `WindowButton`");
                ST(WindowButton.GrayShaderAvailable,
                    "（前提）原版灰化 shader 取得到 —— 取不到时「变灰」会**静默失效**（`RefreshGray` 只出一条警告、`GrayedForTest` 恒假）");
                if (wbBuy != null)
                {
                    ST(!wbBuy.SoftDisabled, "（前置）买之前价签**没有**被置灰");
                    // 🆕 2026-10-31（`B107_W4`）：**先断「这一下真的进了购买入口」** —— 只看拥有数时，
                    //   「没点」（命中区/onClick 没落到 `Buy()` 上）与「点了没生效」（进了购买但被拒）是**同一个红法**，
                    //   修的人会去查错地方。计数口 = `Shell/BoosterInfoPopup.cs` 类尾的 `BuyCallsForTest`。
                    int buyCallsBefore = pop.BuyCallsForTest;
                    wbBuy.ClickForTest();                     // ⛔ 不是直调 `pop.Buy()`：点的是玩家那颗钮的真 onClick
                    SC(pop.BuyCallsForTest - buyCallsBefore, 1,
                        "★ D0 这一下**真的进了 `BoosterInfoPopup.Buy`**（`BuyCallsForTest` +1）"
                        + "｜🧨 把价签 `Price Display/Hit` 的 onClick 从 `Buy()` 改成别的（或点到别的命中区）⇒ 本条单独红");
                    SC(ShopData.OwnedOf(pgD, cellD) - ownedBefore, 1,
                        "★ D1 弹窗内点购买 ⇒ **拥有数 +1**（`BoosterInfoPopup.Buy` → `ShopTabPage.Buy` → `ShopData.Buy`）");
                    ST(wbBuy.SoftDisabled,
                        "★ D2 …而且**价签变灰**（原版 `ProcessPurchase` 第 3 句 `priceDisplayButton.Interactable = false`；"
                        + "我们这一侧 = `SetSoftDisabled(true)`，调度台 2026-10-29 软禁用口径）"
                        + "｜🧨 删掉 `Shell/BoosterInfoPopup.cs` 的 `Buy()` 里那句 `_buyBtn.SetSoftDisabled(true)` ⇒ 本条红");
                    ST(wbBuy.GrayedForTest, "★ D3 …是**真灰**（换了 `Everguild/UI/Greyscale` 材质，⛔ 不是只有一个布尔）");
                    ST(pop.CurrentState != WindowState.Closed,
                        "★ D4 **本窗没被关掉**（原版那条链只置灰 + `Refresh()`，两个回调都不 `Close()`）；"
                        + "此刻状态 = " + pop.CurrentState + "（领奖窗压在上面 ⇒ `Background` 是正常的，不是「关了」）"
                        + "｜🧨 把 `Buy()` 那句置灰改成 `Close()` ⇒ 本条红");
                    RewardWindowFixture.DismissRewardWindows();    // = 玩家点「继续」那一下（同一条生产路径）
                    SC(pop.CurrentState, WindowState.Open,
                        "★ D5 领奖窗关掉之后**本窗回到前台**（`NotifyClosed → ShowPreviousWindow`）—— 整条链没有一帧是 `Closed`");
                }
                pop.Close();
            }
        }
        finally
        {
            if (w4 != null) { BoosterInfoPopup p; if ((p = mgr.GetOpenWindow<BoosterInfoPopup>()) != null) p.Close(); w4.Close(); UnityEngine.Object.DestroyImmediate(w4.gameObject); }
        }
    }

    // ============================================================ 🆕 2026-10-31（`B106_W79`）：指名性 + 场景卫生
    //
    // 背景（判据 → `报告/B106_D5.md` §三）：`shop.log:131964` 的 `ClickByQuad` 前提红 + `:132014` 的级联，
    //   铁证是紧跟着那条 **全日志唯一一次** `[Shop] 没有 WindowsManager ⇒ 开不了 Booster Info Popup`
    //   （早退条件 `ShopTabPage.cs:951` = `_win == null || _win.Manager == null`）
    //   ⇒ 点到的**确实是一颗 `InfoHit`**（所以 `:360` 那条绿），但那是**一具陈旧页的**：
    //   同一像素上两颗 `InfoHit`，平局链判给了陈旧那颗。
    // ⇒ 那一步原来的文案只说「引用不等」，**不说是谁**、也没有「这一点上还有谁」的口子。
    //   下面三个只读件 + 一条卫生断言把它补上（⛔ 都不改任何被测实现）。

    /// <summary>`Transform` 的父链名（`A/B/C` 形式）—— 陈旧页挂在谁下面，一眼看得出。</summary>
    static string PathOf(Transform t)
    {
        if (t == null) return "<null>";
        var sb = new System.Text.StringBuilder();
        for (var x = t; x != null; x = x.parent)
        {
            if (sb.Length > 0) sb.Insert(0, '/');
            sb.Insert(0, x.name);
        }
        return sb.ToString();
    }

    /// <summary>一颗命中区**是谁**：名字 · 所属 `GameWindow`（类型/状态/`Manager`）· 所属 `ShopTabPage` 的宿主状态 · 父链。
    /// ⛔ 只读；只在失败文案里拼（正常路径不调，零开销）。</summary>
    static string HitIdentity(WindowButton b)
    {
        if (b == null) return "null（这一点上没有命中区）";
        var sb = new System.Text.StringBuilder();
        sb.Append('`').Append(b.name).Append('`');

        var win = b.GetComponentInParent<GameWindow>(true);
        sb.Append(" · 窗 = ");
        if (win == null) sb.Append("<不属于任何 `GameWindow`>");
        else
        {
            sb.Append('`').Append(win.name).Append("`（").Append(win.GetType().Name).Append(" · ").Append(win.CurrentState).Append('）');
            if (win.Manager == null) sb.Append(" ⚠️ 它的 `Manager == null`（`OpenBoosterInfo` 会在这一档早退）");
        }

        var pg = b.GetComponentInParent<ShopTabPage>(true);
        sb.Append(" · 商店页 = ");
        if (pg == null) sb.Append("<不属于任何 `ShopTabPage`>");
        else
        {
            var owner = pg.OwnerWin;
            sb.Append('`').Append(pg.name).Append("`（宿主 ");
            if (owner == null)
                sb.Append("**已销毁 / 从没 `SetHost` 过** ⇒ `OpenBoosterInfo` 的第一句 `_win == null` 就早退了")
                  .Append("（页自己激活 = ").Append(pg.gameObject.activeInHierarchy ? "真" : "假").Append('）');
            else
                sb.Append('`').Append(owner.name).Append("` 活着 · `Manager` ")
                  .Append(owner.Manager == null ? "== null ⚠️" : "非空").Append('）');
        }

        sb.Append(" · 父链 = ").Append(PathOf(b.transform));
        return sb.ToString();
    }

    /// <summary>画布像素点 `(px,py)` 上**全部候选命中区**的指名清单（`PointerLayer.ButtonsAtForTest` 一跳转发，
    /// 口径见那个口的 doc：**未排序、不含教程期过滤** ⇒ 是「参与挑赢家的那张表」，⛔ 不是渲染序）。</summary>
    static string CandidatesAt(float px, float py)
    {
        var bs = PointerLayer.ButtonsAtForTest(px, py);
        if (bs == null || bs.Count == 0) return "0 颗（这一点上没有任何候选命中区）";
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < bs.Count; i++)
        {
            if (i > 0) sb.Append("｜");
            sb.Append('#').Append(i + 1).Append(' ').Append(HitIdentity(bs[i]));
        }
        return "共 " + bs.Count + " 颗：" + sb;
    }

    /// <summary>**场景卫生**：场上不许有「宿主窗已销毁 / 从没 `SetHost` 过、页却仍激活」的 `ShopTabPage`。
    /// <para>为什么非断不可：这种页上的 `InfoHit` 与活窗的同名命中区**同像素重叠**，点中了只会打一条
    /// `[Shop] 没有 WindowsManager` 就**静默早退**（`Shell/ShopTabPage.cs` 的 `OpenBoosterInfo` 第一句）——
    /// 玩家侧表现就是「点了没反应」，自检侧表现就是「前提红 + 后续断言级联红」
    /// （`shop.log:131964` / `:132014`）。判据 → `报告/B106_D5.md` §三。</para>
    /// <para>⚠️ 夹具用 `SetHost(null, null, _)` 建的**裸页**（`Editor/B97_SHOP2_Assert.cs` / `Editor/ShopFamilyAssertB94S1.cs`）
    /// 同样会被这条抓到 —— 它们本来就没有宿主，所以**必须自己 `DestroyImmediate` 之后才许留场**（两处都已这么做）。</para>
    /// </summary>
    static void CheckNoOrphanShopPages(CheckSink s, string when)
    {
        var all = UnityEngine.Object.FindObjectsByType<ShopTabPage>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int scanned = 0, bad = 0;
        var names = new System.Text.StringBuilder();
        for (int i = 0; i < all.Length; i++)
        {
            var pg = all[i];
            if (pg == null) continue;
            if (!pg.gameObject.activeInHierarchy) continue;       // 关着的页无害（命中表收不到它）
            scanned++;
            var owner = pg.OwnerWin;
            if (owner != null && owner.gameObject.activeInHierarchy) continue;
            bad++;
            if (names.Length > 0) names.Append('｜');
            names.Append('`').Append(PathOf(pg.transform)).Append('`');
            if (owner != null) names.Append("（宿主 `").Append(owner.name).Append("` 的物体**不激活**）");
        }
        MenuCheck.True(s, bad == 0,
            "（卫生·" + when + "）场上**没有**「宿主窗已销毁 / 从没 `SetHost` 过、页却仍激活」的 `ShopTabPage`"
            + " —— 这种页的 `InfoHit` 点了只会打一条 `[Shop] 没有 WindowsManager` 就静默早退，"
            + "而且会和活窗的同名命中区**同像素重叠**（判据 → `报告/B106_D5.md` §三）"
            + (bad == 0 ? "（扫到 " + scanned + " 页激活，宿主全在）"
                        : " —— ⚠️ 抓到 " + bad + " 页（扫到 " + scanned + " 页激活）：" + names));
    }

    // ============================================================ ③ FP-SOCIAL-03「加入 = 服务器出声」半条
    //
    // 判据（第一权威 = 反编译）：
    //   · `AllianceListEntry.TryJoin`（`decomp_full/AllianceListEntry__TryJoin.c`）= `ShowPopUp("MainMenu/GenericWait")`
    //     → `AlliancesManager.JoinGroup(groupId, cb)`；`AlliancesManager__JoinGroup.c` 第二跳 =
    //     `AlliancesController.JoinGroup` ⇒ PlayFab Groups（**服务器**）；
    //   · `AllianceInvitationEntry.HandleJoin`（`decomp_full/AllianceInvitationEntry__HandleJoin.c`）= 同形状，
    //     转调 `AlliancesManager.AcceptInvitation`。
    //   ⇒ 本地没有联盟后端（原版已关服 = P3「玩家账户 / 云后端」）⇒ 点「加入」只能**出声**，
    //     ⛔ 不许假装成功（不加成员、不改列表）。落地 = `Shell/AllianceSearchTab.RefuseJoinServer`
    //     （邀请行 / 公开行**共用的唯一出口**）。
    //
    // 本段**只走玩家那条路**：真建一扇 `SocialWindow` → 喂一条 Open 的夹具 → `RebuildForTest()` →
    //   点行尾那颗 `Join`（`Entry/Generic UI Button/Hit` 的 `WindowButton.ClickForTest`，与真点同一个 `Click()`）。
    //
    // 三条断言互相独立、缺一不可：
    //   J1 点了**真的有提示**（`MessageToast.ShowCount` +1 且文案里带「服务器」）
    //      ｜🧨 把 `RefuseJoinServer` 里的 `MessageToast.Show(...)` 删回只打日志 ⇒ J1 红（改前就是这样）。
    //   J2 **没有假装成功**：联盟表条数与那行的成员数**一个都没变**
    //      ｜🧨 让出口顺手 `Members++` / 把联盟从表里删掉 ⇒ J2 红。
    //   J3 **走的是「加入」这一个出口**（`JoinRefusals` +1、指名到那一个联盟、来源 = 公开列表）
    //      ｜🧨 把 onClick 接到别的分支 ⇒ J3 红。
    //   J4 **邀请行**那颗「加入」也走同一个出口（`LastJoinSource` = 邀请、邀请表条数不变）。
    //   J5 🆕 **建盟 `Continue`**（原版 `CreateAllianceMenu.TryCreateAlliance` → PlayFab CloudScript `0x42C`）
    //      也走同一个出口：有提示 · `ServerRefusals` +1 · `LastServerAction` = 建盟 · 对象 = Name 输入框的值 ·
    //      联盟表条数与 `SocialData.AllianceName` 都不变（⛔ 不许「点了就当建好了」）
    //      ｜🧨 把 `Continue` 接回只打日志 ⇒ J5 红。
    //
    // ⚠️ **宿主接线归调度台**（本文件既有两段的接线方式同此）：现在**没有任何宿主**调本入口 ⇒
    //   `Editor/MainMenuScene.cs` 那条接线行加一句即可（`_forge` / `_shop` 在那边是 0 ⇒ 用 `AllyPass/AllyFail`
    //   只加本段，⛔ 别用 `Pass/Fail` —— 那几个是「锻造 + 商店」的合计）：
    //       B103F4_Assert.RunAllianceJoin(); _sink.Pass += B103F4_Assert.AllyPass; _sink.Fail += B103F4_Assert.AllyFail;
    // ⚠️ 它会**临时改写** `SocialData.OpenAlliances`（一条夹具）并建一扇 `SocialWindow`；`finally` 里逐条还原、
    //   重画、拆窗、并**只拆自己建的那颗 `MessageToast`**（宿主里本来有别人的就不动）。

    static readonly CheckSink _ally = new CheckSink("[B103F4·Ally] ") { Near = MenuNearStyle.Compact2 };

    /// <summary>本段的合计（**不含**锻造/商店那两段）。</summary>
    public static int AllyPass { get { return _ally.Pass; } }
    public static int AllyFail { get { return _ally.Fail; } }

    static void AC<T>(T got, T want, string msg) { MenuCheck.Check(_ally, got, want, msg); }
    static void AT(bool c, string msg) { MenuCheck.True(_ally, c, msg); }

    /// <summary>`FP-SOCIAL-03`：点「加入」⇒ **真的出声**（要服务器）+ 联盟列表**没变**。自建/自拆 `SocialWindow`。</summary>
    public static void RunAllianceJoin()
    {
        _ally.Pass = 0; _ally.Fail = 0;
        MenuCheck.Section(_ally, "B103_F4 ③ FP-SOCIAL-03：点「加入」⇒ 走真实提示（要服务器）、联盟列表不变");

        var backup = new System.Collections.Generic.List<SocialData.AllianceListing>(SocialData.OpenAlliances);
        var invBackup = new System.Collections.Generic.List<SocialData.Invitation>(SocialData.Invitations);
        SocialWindow own = null;
        AllianceSearchTab view = null;
        bool toastCreatedHere = MessageToast.Instance == null;   // 只拆**我们自己建的**那一颗
        try
        {
            SocialData.OpenAlliances.Clear();
            SocialData.OpenAlliances.Add(new SocialData.AllianceListing
            {
                Name = "B107_W4 夹具联盟", Region = "Global", Members = 5, MemberMax = 20, Privacy = 0
            });

            own = SocialWindow.Create(null);
            AT(own != null, "（前提）`SocialWindow` 建得出来（`Create(null)`，同 `B102ALLY_Assert` 的夹具写法）");
            if (own == null) return;
            own.Open();
            view = own.PageAlliances != null ? own.PageAlliances.Search : null;
            AT(view != null, "（前提）`Alliances` 页的 `AllianceSearchTab` 拿得到");
            if (view == null) return;
            view.ShowJoin();
            view.RebuildForTest();

            var list = view.OpenListForTest;
            AT(list != null, "（前提）`Open Alliances` 的行容器在");
            var row = list != null ? MenuCheck.FindChild(list, "Entry") : null;
            AT(row != null, "（前提）夹具那一行建出来了（`Entry`）");
            var btn = row != null ? row.Find("Generic UI Button") : null;
            AT(btn != null, "（前提）行尾那颗「加入」在（`Entry/Generic UI Button`）");
            var hit = btn != null ? btn.Find("Hit") : null;
            var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
            AT(wb != null, "（前提）它挂着命中区 `Hit` + `WindowButton`");
            AT(wb != null && wb.Interactable, "（前提）这一颗**可点**（Privacy=Open · Members 5 < 20）");

            var mt = MessageToast.Ensure();
            AT(mt != null && mt.Built, "（前提）瞬时提示宿主建出来了（`MessageToast.Ensure`）");
            int show0 = mt != null ? mt.ShowCount : 0;
            view.ResetJoinForTest();
            int n0 = SocialData.OpenAlliances.Count;
            int mem0 = n0 > 0 ? SocialData.OpenAlliances[0].Members : -1;

            if (wb != null) wb.ClickForTest();         // = 真点走同一个 `Click()`

            int show1 = mt != null ? mt.ShowCount : 0;
            string txt = mt != null ? mt.LastShownText : null;
            AC(show1 - show0, 1, "★ J1 点「加入」⇒ **真的有提示**（`MessageToast.ShowCount` +1）"
                + "｜🧨 把出口里的 `MessageToast.Show` 删回只打日志 ⇒ 本条红（改前就是这样）");
            AT(!string.IsNullOrEmpty(txt) && txt.Contains("服务器"),
                "★ J1 …而且文案说明了**要服务器**（实得：\"" + (txt ?? "<null>") + "\"）");
            AC(SocialData.OpenAlliances.Count, n0, "★ J2 **没有假装成功**：联盟表条数不变");
            AC(SocialData.OpenAlliances.Count > 0 ? SocialData.OpenAlliances[0].Members : -1, mem0,
                "★ J2 …而且那行的成员数一个都没变（⛔ 不许「点了就当入盟」）");
            AC(view.JoinRefusals, 1, "★ J3 走的是「加入」这一个出口（`JoinRefusals` +1）");
            AC(view.LastJoinAlliance, "B107_W4 夹具联盟", "★ J3 …指名到**被点的那个联盟**");
            AC(view.LastJoinSource, "公开列表", "★ J3 …来源 = 公开列表行（⛔ 不是邀请行）");

            // ---- J4：**第二颗「加入」**（邀请行，原版 `AllianceInvitationEntry.HandleJoin`）—— 同一个出口 ----
            //   ⚠️ 两族行的「加入」是**两颗不同的钮**（`Entry/Generic UI Button` vs `Invitation List Entry/Join`），
            //   只断一颗会漏掉另一颗被接回 `Say(...)` 的回归。
            SocialData.Invitations.Clear();
            SocialData.Invitations.Add(new SocialData.Invitation
            {
                Name = "B107_W4 邀请联盟", Region = "Global", Members = 5, MemberMax = 20
            });
            view.ShowJoin();                                   // 重跑 `FillInvitations`（同一条生产路）
            var invNode = MenuCheck.FindChild(view.transform, "Invitations");
            var invList = invNode != null ? invNode.Find("List") : null;
            var invRow = invList != null ? MenuCheck.FindChild(invList, "Invitation List Entry") : null;
            AT(invRow != null, "（前提）邀请行建出来了（`Invitations/List/Invitation List Entry`）");
            var invBtn = invRow != null ? invRow.Find("Join") : null;
            var invHit = invBtn != null ? invBtn.Find("Hit") : null;
            var invWb = invHit != null ? invHit.GetComponent<WindowButton>() : null;
            AT(invWb != null, "（前提）邀请行尾那颗「加入」挂着 `Hit` + `WindowButton`");
            AT(invWb != null && invWb.Interactable, "（前提）这一颗**可点**（Members 5 < 20）");
            int showI0 = mt != null ? mt.ShowCount : 0;
            view.ResetJoinForTest();
            int invN0 = SocialData.Invitations.Count;
            if (invWb != null) invWb.ClickForTest();
            AC((mt != null ? mt.ShowCount : 0) - showI0, 1,
                "★ J4 **邀请行**的「加入」也真的出声（`MessageToast.ShowCount` +1）—— 两族行共用同一个出口"
                + "｜🧨 只改公开行、邀请行接回 `Say(...)` ⇒ 本条红");
            AC(view.JoinRefusals, 1, "★ J4 …走的是同一个出口（`JoinRefusals` +1）");
            AC(view.LastJoinSource, "邀请", "★ J4 …来源 = 邀请行（⛔ 不是公开列表）");
            AC(view.LastJoinAlliance, "B107_W4 邀请联盟", "★ J4 …指名到**那张邀请里的联盟**");
            AC(SocialData.Invitations.Count, invN0, "★ J4 **没有假装成功**：邀请表条数不变（⛔ 不许「点了就当接受了」）");

            // ---- J5：**建盟 `Continue`**（原版 `CreateAllianceMenu.TryCreateAlliance`）—— 同一个出口 ----
            //   判据（`decomp_full/CreateAllianceMenu__TryCreateAlliance.c`）：`ShowPopUp("MainMenu/GenericWait")`
            //   → 读 Name/Desc/语言/隐私 → `AlliancesManager__CreateGroup.c` →
            //   `AlliancesController__CreateGroup.c` 的 `PlayfabWrapper.GenericCloudScriptHandler(0x42C, …)`
            //   ⇒ PlayFab CloudScript（**服务器**）⇒ 本地同样只能出声、⛔ 不许假装建好了。
            view.ShowCreate();                                 // 切到建盟表（原版 `ShowCreateAllianceMenu` 那条生产路）
            var createView = MenuCheck.FindChild(view.transform, "Create Alliance View");
            AT(createView != null, "（前提）建盟表建出来了（`Create Alliance View`）");
            var priceBtn = createView != null ? createView.Find("Price Display Button") : null;
            var contHit = priceBtn != null ? priceBtn.Find("Hit") : null;
            var contWb = contHit != null ? contHit.GetComponent<WindowButton>() : null;
            AT(contWb != null, "（前提）建盟 `Continue` 那颗钮挂着 `Hit` + `WindowButton`");
            AT(contWb != null && contWb.Interactable, "（前提）这一颗**可点**");
            AT(view.NameInput != null && view.DescInput != null, "（前提）建盟两格输入件在（`NameInput`/`DescInput`）");
            if (view.NameInput != null) view.NameInput.SetValue("B107_W4 建盟测试");
            if (view.DescInput != null) view.DescInput.SetValue("B107_W4 描述");
            int showC0 = mt != null ? mt.ShowCount : 0;
            view.ResetJoinForTest();
            int openC0 = SocialData.OpenAlliances.Count;
            string allyC0 = SocialData.AllianceName;
            if (contWb != null) contWb.ClickForTest();
            AC((mt != null ? mt.ShowCount : 0) - showC0, 1,
                "★ J5 建盟 `Continue` ⇒ **真的有提示**（`MessageToast.ShowCount` +1）"
                + "｜🧨 把 `Continue` 接回只打日志的写法 ⇒ 本条红（改前就是这样）");
            AC(view.ServerRefusals, 1, "★ J5 …走的是同一个出口（`ServerRefusals` +1）");
            AC(view.LastServerAction, "建盟", "★ J5 …动作 = 建盟（⛔ 不是加入）");
            AC(view.LastServerSource, "建盟表", "★ J5 …来源 = 建盟表");
            AC(view.LastServerSubject, "B107_W4 建盟测试",
                "★ J5 …对象 = Name 输入框里那一刻的值（证明输入真的被消费，不是空转）");
            AC(SocialData.OpenAlliances.Count, openC0, "★ J5 **没有假装成功**：联盟列表条数不变");
            AC(SocialData.AllianceName, allyC0, "★ J5 …而且没有把「本盟名字」写成刚建的那个（⛔ 不许「点了就当建好了」）");
            AC(view.LastCreateName, "B107_W4 建盟测试",
                "★ J5 …同一跳仍然收下 Name（`LastCreateName` 读口，`B102_ALLY` 的 A2 依赖它）");
        }
        catch (Exception e)
        {
            AT(false, "断言段抛异常（后面的条目没跑完）：" + e);
        }
        finally
        {
            if (view != null) { view.ResetJoinForTest(); view.ResetLastCreateForTest(); }
            SocialData.OpenAlliances.Clear();
            SocialData.OpenAlliances.AddRange(backup);
            SocialData.Invitations.Clear();
            SocialData.Invitations.AddRange(invBackup);
            try
            {
                if (view != null)
                {
                    view.ShowJoin();       // 重跑 `FillInvitations`（邀请列）
                    view.RebuildForTest(); // 公开联盟列
                }
            }
            catch (Exception e) { Debug.LogWarning("[B103F4·Ally] 还原后重画失败：" + e.Message); }
            if (own != null) SocialWindow.DestroySafe(own.gameObject);
            if (toastCreatedHere) MessageToast.DisposeForTest();   // 只拆本件建的那颗（宿主里别人的不动）
            Debug.Log(_ally.P + "=== B103F4·Ally 合计：" + _ally.Pass + " 通过 / " + _ally.Fail + " 失败 ===");
        }
    }
}
