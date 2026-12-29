// B473_DetailTutorial_Assert.cs — 会话473 · 卡片大图「非原版多余叠层清理 + 右栏/底栏位置对齐 + 收藏蓝手总闸」断言
//
// 用户 2026-12-29 报（原版离线客户端实拍 `_tmp_view/s473_main/shots/orig_03/orig_05/orig_07.png` 为判据）：
//   ① 大图里浮着白字 Melee Attack / Ranged Attack / Health Points / Energy Cost 与一个灰箭头 —— 原版正常运行一颗都没有；
//   ② 创建副本钮被自定义「创建副本」四个字叠住 —— 原版是白字「1」+ 斜放的绿色通配符卡图；
//   ③ 右下升级面板多出标题「将此张牌降级或升级」—— 原版只有右上书本图标，无标题；
//   ④ 右栏两块面板比原版偏上（旧 PanelGap=40 自设折中）；「降级/升级」两颗钮比原版窄（旧 117.19 宽 vs 原版≈181.8）；
//   ⑤ 底部 lore 文字比原版高 8 屏幕 px（同字形平移）；
//   ⑥ 打开收藏→张牌页左上蓝色手势 —— 来自 WildcardTutorial 在新 guest 档自动启动（并非 MenuTutorialFlow）。
//
// 判绿红：`grep "^\[B473DT\]"`；末尾 `B473 详情/教程 合计：✓ N / ✗ M`。
// 用法（⚠️ 要主对话跑 —— 子代理不许 `-executeMethod`）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod B473_DetailTutorial_Assert.Run -logFile -
using System;
using UnityEngine;
using RuleEngine;
using CardPresentation;
using WarpforgeVFX;

public static class B473_DetailTutorial_Assert
{
    const string Tag = "[B473DT] ";
    static int _pass, _fail;
    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log(Tag + "PASS " + msg); }
        else { _fail++; Debug.LogError(Tag + "FAIL " + msg); }
    }

    static void Near(float got, float want, float tol, string msg)
    {
        Check(Mathf.Abs(got - want) <= tol, msg + $"（实得 {got:F3} · 期望 {want:F3} ± {tol:F3}）");
    }

    static void NearRect(PxRect got, float x1, float y1, float x2, float y2, float tol, string msg)
    {
        bool ok = Mathf.Abs(got.x1 - x1) <= tol && Mathf.Abs(got.y1 - y1) <= tol
               && Mathf.Abs(got.x2 - x2) <= tol && Mathf.Abs(got.y2 - y2) <= tol;
        Check(ok, msg + $"（实得 [{got.x1:F2},{got.y1:F2}]→[{got.x2:F2},{got.y2:F2}] · 期望 [{x1:F2},{y1:F2}]→[{x2:F2},{y2:F2}] ±{tol}）");
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t != null && t.name == name) return t;
        return null;
    }

    static bool QuadOf(Transform root, string name, out PxRect r)
    {
        r = default(PxRect);
        var t = FindDeep(root, name);
        var q = t != null ? t.GetComponent<ImageQuad>() : null;
        if (q == null) return false;
        r = MenuDraw.QuadRectPx(q);
        return true;
    }

    /// <summary>挑一张可合成、有官方 Lore 的样本（优先 Uriel Ventris —— 与用户原版实拍/重跑截图同一张）。</summary>
    static CardDef PickSample(System.Collections.Generic.List<CardDef> pool)
    {
        CardDef any = null;
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++)
        {
            var d = pool[i];
            if (d == null || string.IsNullOrEmpty(d.Id)) continue;
            string rar = (d.Rarity ?? "").ToLowerInvariant();
            if (rar != "common" && rar != "rare" && rar != "epic" && rar != "legendary") continue;
            string lore = null;
            try { lore = Loc.Lore(d.Id); } catch { }
            if (string.IsNullOrEmpty(lore)) continue;
            if (any == null) any = d;
            if (!string.IsNullOrEmpty(d.Name) && d.Name.IndexOf("Uriel", StringComparison.OrdinalIgnoreCase) >= 0) return d;
        }
        return any;
    }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        var keepTier = CardView.DebugFrameTier;
        bool keepBig = CardView.BigCardOverdraw;
        bool keepSound = WFSoundPlayer.Enabled;
        GameObject go = null;
        Debug.Log(Tag + "===== B473 大图非原版叠层清理 + 原版位置 + 蓝手总闸 =====");
        try
        {
            // ------------------------------------------------------------------ A · 收藏张牌页蓝手：菜单教程总闸（纯判据）
            Check(!MenuTutorialFlow.AutoStart, "A1 `MenuTutorialFlow.AutoStart == false`（2026-10-18 用户口径：菜单引导默认不自动启动）");
            Check(!WildcardTutorial.AutoStartGateOpen(true, false),
                  "A2 ★★ `AutoStartGateOpen(isPlaying=true, requested=false)` = false ⇒ 正常 Player 里 `WildcardTutorial.TryStart` 不自动起、不画 Tier.Wildcards 蓝手"
                + "｜🧨 把 TryStart 里的总闸删掉 ⇒ 红");
            Check(WildcardTutorial.AutoStartGateOpen(true, true),
                  "A3 ★ 显式 `-wfftue` ⇒ `MenuTutorialRequested=true` ⇒ 闸开、照原版起（教程真正需要时仍可显示指针）");
            Check(WildcardTutorial.AutoStartGateOpen(false, false),
                  "A4 `-batchmode` 自检（isPlaying=false）⇒ 闸不拦，既有 FP-TUT-02 直接调 TryStart 驱动状态机仍可跑（自动启动策略由 A2 单独钉）");
            Check(!MenuTutorialFlow.MenuTutorialRequested, "A5 当前进程（无 `-wfftue`）`MenuTutorialRequested=false`（A2 的真实入参）");

            // ------------------------------------------------------------------ B · 真建一扇菜单大图窗，读实际建出来的节点 / 四边
            CardView.DebugFrameTier = 0;
            CardView.BigCardOverdraw = true;
            WFSoundPlayer.Enabled = false;
            var pool = CardDatabase.Load();
            var sample = PickSample(pool);
            Check(sample != null, "B0 前提：卡池里找到一张可合成且有官方 Lore 的样本（否则下面图形断言验不到）");
            if (sample == null) return;

            go = new GameObject("B473_detail_tutorial_popup");
            var pop = go.AddComponent<CardDetailPopup>();
            pop.ShowCard(sample);                      // 无 WindowsManager 的自检支：SetActive(true) + Build()
            Check(pop.HasCard && pop.SlotView(0) != null, "B1 前提：详情窗建出来了（主卡 CardView 在；样本 " + sample.Id + " " + sample.Name + "）");

            // ---- B1 · TutorialObjs：容器在且 active（原版出厂态），可视子树默认全关 ----
            var disp = FindDeep(pop.transform, "Card Display");
            var tut = FindDeep(disp, "TutorialObjs");
            var unit = FindDeep(tut, "UnitObjs");
            var energy = FindDeep(tut, "EnergyText");
            Check(tut != null && tut.gameObject.activeSelf,
                  "B2 ★ `Card Display/TutorialObjs` 仍在、容器 activeSelf=true（原版场景 m_IsActive:1；旧 B117F9 仍绿）");
            Check(unit != null && energy != null && FindDeep(tut, "MeleeText") != null && FindDeep(tut, "RangedText") != null
                  && FindDeep(tut, "HealthText") != null && FindDeep(tut, "Arrow") != null,
                  "B3 ★ 结构完整：UnitObjs ▸ {MeleeText,RangedText,HealthText} · EnergyText ▸ Arrow 都在树里（只是不显示）");
            Check(unit != null && !unit.gameObject.activeSelf,
                  "B4 ★★ `UnitObjs` 默认 **inactive** ⇒ Melee Attack / Ranged Attack / Health Points 三颗白字不画"
                + "｜🧨 改回常显 ⇒ 红（对应原版 orig_03 主卡左侧/右侧无任何英文字）");
            Check(energy != null && !energy.gameObject.activeSelf && !FindDeep(tut, "Arrow").gameObject.activeInHierarchy,
                  "B5 ★★ `EnergyText` 默认 **inactive** ⇒ Energy Cost 不压在创建按钮上，其下 Arrow 灰箭头也不画"
                + "｜🧨 改回常显 ⇒ 红（对应原版 orig_03 创建按钮上只有标题/1+通配符/说明）");
            Check(!pop.MenuTutorialObjsVisible, "B6 读口 `MenuTutorialObjsVisible == false`（正常非教程态）");
            pop.SetMenuTutorialObjsVisible(true);
            Check(pop.MenuTutorialObjsVisible && unit.gameObject.activeSelf && energy.gameObject.activeSelf,
                  "B7 真正需要教程标注时 `SetMenuTutorialObjsVisible(true)` 可整体打开（字+箭头仍在，不是一刀切删功能）");
            pop.SetMenuTutorialObjsVisible(false);
            Check(!pop.MenuTutorialObjsVisible && !unit.gameObject.activeSelf && !energy.gameObject.activeSelf,
                  "B8 再关回默认态 ⇒ 两子树重新隐藏");

            // ---- B2 · 创建副本面板：原版 1 + 通配符图标；自定义「创建副本」四字已去掉 ----
            var craftPanel = FindDeep(pop.transform, "Crafting Panel");
            Check(craftPanel != null, "B9 前提：样本可合成 ⇒ `Crafting Panel` 建出来");
            if (craftPanel != null)
            {
                var craftText = FindDeep(craftPanel, "Craft Text");
                var craftTextLb = craftText != null ? craftText.GetComponent<Label>() : null;
                var craftIcon = FindDeep(craftPanel, "Craft Icon");
                Check(craftText != null && craftTextLb != null && craftTextLb.Text == "1" && craftText.gameObject.activeInHierarchy,
                      "B10 ★★ `Craft Text` 在白字显示「1」（原版 Button Text：Right/Capline 40px；对应 orig_03 按钮内白字 1）"
                    + "｜🧨 不建或印成「创建副本」⇒ 红");
                Check(craftIcon != null && craftIcon.gameObject.activeInHierarchy,
                      "B11 ★★ `Craft Icon` 绿色通配符图标建出来且可见（原版 WC icon ×1.5 preserveAspect；对应 orig_03 斜放绿卡图）");
                Check(FindDeep(craftPanel, "Craft Label") == null,
                      "B12 ★★ 自定义 `Craft Label`（「创建副本」叠字）**不再建**｜🧨 还在 ⇒ 红（用户 2026-12-29 报的多余叠层）");
            }

            // ---- B3 · 升级面板：标题不显示，两颗钮=原版实测尺寸/位置 ----
            var upgPanel = FindDeep(pop.transform, "Upgrade Panel");
            Check(upgPanel != null, "B13 前提：`Upgrade Panel` 建出来");
            var upgTitle = FindDeep(upgPanel, "Upgrade Title");
            Check(upgTitle != null && !upgTitle.gameObject.activeSelf && !upgTitle.gameObject.activeInHierarchy,
                  "B14 ★★ `Upgrade Title`（「将此张牌降级或升级」）**不显示**（activeSelf=false；原版 orig_03 右下只有书本图标，无标题）"
                + "｜🧨 改回常显 ⇒ 红");
            Check(pop.TitleOf("Upgrade") == "将此张牌降级或升级",
                  "B15 节点仍在且读口 `TitleOf(\"Upgrade\")` 文本不变（旧账的 TitleOf 断言不因隐藏而炸）");

            PxRect r;
            // 两块面板底图（真实 QuadRectPx）：模板中心为轴、原版实测矮高 + 总位移
            if (craftPanel != null && QuadOf(craftPanel, "Background", out r))
                NearRect(r, 1294f, 207.575f, 1744f, 463.575f, 0.6f,
                         "B17 ★★ Crafting Panel 底图最终设计 rect = 模板中心 278.575 + 位移57 ±128（= 原版实拍金边 178..372 屏幕 px 的对应矩）");
            else Check(false, "B17 前提：量到 Crafting Panel 的 Background 底图 quad");
            var upgBg = FindDeep(upgPanel, "Background");
            if (upgBg != null && QuadOf(upgPanel, "Background", out r))
                NearRect(r, 1294f, 587.43f, 1744f, 840.43f, 0.6f,
                         "B18 ★★ Upgrade Panel 底图最终设计 rect = 模板中心 541.93 + 总位移172 ±126.5（旧 PanelGap=40 只在 451.12..712.74 ⇒ 红）");
            else Check(false, "B18 前提：量到 Upgrade Panel 的 Background 底图 quad");

            if (QuadOf(craftPanel, "Craft Bg", out r))
                NearRect(r, 1384f, 301.29f, 1654f, 361.95f, 0.6f, "B19 创建副本按钮整块随面板下移 57：最终 1384,301.29→1654,361.95（原版金框屏幕 y252..301）");
            else Check(false, "B19 前提：量到 Craft Bg quad");

            if (QuadOf(craftPanel, "Craft Icon", out r))
                NearRect(r, 1506.842f, 293.558f, 1567.927f, 369.543f, 1.2f,
                         "B20 ★★ Craft Icon 实绘 61.085×75.985（原版 RT sd147.115×50.657 × scale1.5、pivot(0,0.5) 贴左、41:51 preserveAspect）+ 下移57；对应原版绿卡图屏幕 x≈1256..1307 y≈245..308");
            else Check(false, "B20 前提：量到 Craft Icon quad");

            if (QuadOf(upgPanel, "Downgrade Bg", out r))
                NearRect(r, 1332.5f, 696.96f, 1514.3f, 758.51f, 0.6f,
                         "B21 ★★ 「降级」钮 rect = 1332.5..1514.3 × 696.96..758.51（宽181.8；对应原版金框屏幕 x≈1112..1261 y≈582..630；旧窄钮 1384..1501.19 且高 40 更靠上 ⇒ 红）");
            else Check(false, "B21 前提：量到 Downgrade Bg quad");
            if (QuadOf(upgPanel, "Upgrade Bg", out r))
                NearRect(r, 1523.7f, 696.96f, 1705.5f, 758.51f, 0.6f,
                         "B22 ★★ 「升级」钮 rect = 1523.7..1705.5 × 696.96..758.51（宽181.8、间隙9.4、关于面板中心x=1519对称；对应原版灰框屏幕 x≈1271..1419 y≈582..630）");
            else Check(false, "B22 前提：量到 Upgrade Bg quad");

            var downText = FindDeep(upgPanel, "Downgrade Text");
            var upText = FindDeep(upgPanel, "Upgrade Text");
            Check(downText != null && upText != null && downText.gameObject.activeInHierarchy && upText.gameObject.activeInHierarchy,
                  "B23 两颗钮的中文标签「降级」「升级」都在且可见（40px，原版字墨高27屏幕 px；旧36px只有24px）");
            Check(pop.DowngradeHit != null && pop.UpgradeHit != null, "B24 两颗钮的命中区 `DowngradeHit` / `UpgradeHit` 都在（行为接线未动）");

            // ---- B4 · 底部 lore：框/圆钮未动，字框整体下移 9.6 设计 px ----
            Near(CardWinBox.LoreMenuInkDy, 9.6f, 1e-3f, "B25 `CardWinBox.LoreMenuInkDy == 9.6`（原版字形比本仓 Label 低 8 屏幕 px ×1.2）");
            var lore = FindDeep(pop.transform, "LoreText");
            Check(lore != null, "B26 前提：样本有官方 Lore ⇒ `LoreText` 在");
            if (lore != null)
            {
                var p = MenuCheck.DesignPx(lore.transform);
                float wantCy = (CardWinBox.LoreT + CardWinBox.LoreMenuInkDy + CardWinBox.LoreB + CardWinBox.LoreMenuInkDy) * 0.5f;
                Near(p.y, wantCy, 0.8f, "B27 ★★ LoreText 框心下移到 999.45 设计 px（屏幕≈832.9；原版字墨 y818..845 / 原 D4 y811..837 ⇒ 需下移 8px）");
                Near(p.x, (CardWinBox.LoreL + CardWinBox.LoreR) * 0.5f, 0.8f, "B28 LoreText 框心 x 仍= 960（水平不动：原版与 D4 墨迹 x316..1267 已逐列吻合）");
            }
        }
        catch (Exception e)
        {
            _fail++;
            Debug.LogError(Tag + "FAIL 宿主抛异常（后面的断言没跑到，⛔ 别读成通过）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
            CardView.DebugFrameTier = keepTier;
            CardView.BigCardOverdraw = keepBig;
            WFSoundPlayer.Enabled = keepSound;
        }
        Debug.Log("B473 详情/教程 合计：✓ " + _pass + " / ✗ " + _fail + "（共 " + (_pass + _fail) + " 条）");
    }
}
