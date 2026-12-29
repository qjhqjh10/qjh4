// B474_DetailLayout_Assert.cs — 会话474 · 卡片大图（`CardDetailPopup`）四缺陷断言
//
// 用户 2026-12-29 报（原版离线客户端实拍 `d:/4/_tmp_view/s474_main/shots/o01_style_detail_open.png` /
// `flash/orig_open_070.png` 为判据，D4 修前 `shots/a06_style_detail.png` / `a04_detail_open.png`）：
//   ① 大图下面的卡牌数量（红条计数）挡住稀有度宝石；`x1/1` 后面的小卡图标发暗像在底板下一层；
//   ② 打开大图后卡顶被游戏顶栏截住 —— 旧 D4 把整条顶栏抬亮、截住卡顶。原版像素对照（`o00_orig` vs `o01_style_detail_open` / `cmp_topbars_4rows.png`）：
//      头像/名字/信封/齿轮被遮罩压暗（×0.2275），**只有上排资源药丸区 x630..1500 仍全亮** —— `ResourcesBarController.ToggleOverlay`
//      抬的是 Resources Bar 自己的 Canvas（order+1）。⇒ D4 `TopBar.ToggleOverlay(true)` 现**只抬 `Upper bar ▸ Resources Bar` 子树**，
//      头像/名字/信封/齿轮/条底留原档被压暗；`CardDetailPopup` 恢复 4 处 true / 3 处 false；本件 A 段源码 + 运行期双重钉住；
//   ③ 打开大图瞬间一道白/蓝/金炫光闪过 —— 展示窗光效层的 10 颗粒子被 active + playOnAwake 自动开播；
//   ④ 风格页（有异画的卡：三块面板）右栏布局错：Craft 偏低、Upgrade 与 AltArt 叠在一起、英文自定义标题。
//
// 本件只断**产品代码建出来的真实节点 / 组件 / 渲染队列 / 矩形 / 文本**（期望值写原版实测或官方表字面量，⛔ 不读被测私有常量自证）；
// 画面观感（宝石是否整颗露出、顶栏 chrome 压暗/资源区保亮的像素值、抓帧是否无炫光、中文标题视觉宽度）由主对话真机实拍验收。
//
// 判绿红：`grep "^\[B474\]"`；末尾 `B474 大图布局 … 合计：✓ N / ✗ M`。
// 用法（⚠️ 要主对话跑 —— 子代理不许 `-executeMethod`）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod B474_DetailLayout_Assert.Run -logFile -
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using RuleEngine;
using CardPresentation;
using WarpforgeVFX;

public static class B474_DetailLayout_Assert
{
    const string Tag = "[B474] ";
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

    /// <summary>按名字取真实 `ImageQuad` 并用 `MenuDraw.QuadRectPx` 量它当前的设计 px 矩形（同 `B473_DetailTutorial_Assert.QuadOf`）。</summary>
    static bool QuadOf(Transform root, string name, out PxRect r)
    {
        r = default(PxRect);
        var t = FindDeep(root, name);
        var q = t != null ? t.GetComponent<ImageQuad>() : null;
        if (q == null) return false;
        r = MenuDraw.QuadRectPx(q);
        return true;
    }

    /// <summary>一格卡**卡面各层**的队列区间（`MeshRenderer.sharedMaterial.renderQueue`）。
    /// ⚠️ 排除 `ImageQuad`（挂在主卡 `2DCard` 下的 `CardDisplayEffects` 图件 —— 不是卡面层；同 `B473_SwapOrder_Assert.QueueSpan`）。</summary>
    static bool CardFaceQueueSpan(CardView v, out int mn, out int mx)
    {
        mn = int.MaxValue; mx = int.MinValue;
        if (v == null) return false;
        int n = 0;
        foreach (var mr in v.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null || mr.sharedMaterial == null) continue;
            if (mr.GetComponent<ImageQuad>() != null) continue;
            int q = mr.sharedMaterial.renderQueue;
            if (q < mn) mn = q;
            if (q > mx) mx = q;
            n++;
        }
        return n > 0;
    }

    /// <summary>去注释（`//` 与 `/* *\/`），字符串/字符字面量原样保留 —— 用来判「非注释代码里还有没有某个调用」。</summary>
    static string StripComments(string src)
    {
        if (src == null) return null;
        var sb = new StringBuilder(src.Length);
        int i = 0, n = src.Length;
        while (i < n)
        {
            char c = src[i];
            char d = i + 1 < n ? src[i + 1] : '\0';
            if (c == '/' && d == '/')
            {
                while (i < n && src[i] != '\n') i++;
                continue;
            }
            if (c == '/' && d == '*')
            {
                i += 2;
                while (i + 1 < n && !(src[i] == '*' && src[i + 1] == '/')) i++;
                i = Math.Min(n, i + 2);
                sb.Append(' ');
                continue;
            }
            if (c == '"')
            {
                bool verbatim = i > 0 && src[i - 1] == '@';
                sb.Append(c); i++;
                while (i < n)
                {
                    char e = src[i]; sb.Append(e); i++;
                    if (verbatim)
                    {
                        if (e == '"') { if (i < n && src[i] == '"') { sb.Append(src[i]); i++; } else break; }
                    }
                    else
                    {
                        if (e == '\\' && i < n) { sb.Append(src[i]); i++; }
                        else if (e == '"') break;
                    }
                }
                continue;
            }
            if (c == '\'')
            {
                sb.Append(c); i++;
                while (i < n)
                {
                    char e = src[i]; sb.Append(e); i++;
                    if (e == '\\' && i < n) { sb.Append(src[i]); i++; }
                    else if (e == '\'') break;
                }
                continue;
            }
            sb.Append(c); i++;
        }
        return sb.ToString();
    }

    static int CountRegex(string s, string pattern)
    {
        if (s == null) return 0;
        return Regex.Matches(s, pattern).Count;
    }

    /// <summary>挑一张**没有异画**、可合成、有官方 Lore 的样本（优先 Uriel Ventris —— 与会话473 实拍同一张）。</summary>
    static CardDef PickPlainSample(List<CardDef> pool)
    {
        CardDef any = null;
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++)
        {
            var d = pool[i];
            if (d == null || string.IsNullOrEmpty(d.Id)) continue;
            string rar = (d.Rarity ?? "").ToLowerInvariant();
            if (rar != "common" && rar != "rare" && rar != "epic" && rar != "legendary") continue;
            if (CardDetailPopup.HasAltArtStyle(d.Id)) continue;          // 必然走「两块面板」那一态
            string lore = null;
            try { lore = Loc.Lore(d.Id); } catch { }
            if (string.IsNullOrEmpty(lore)) continue;
            if (any == null) any = d;
            if (!string.IsNullOrEmpty(d.Name) && d.Name.IndexOf("Uriel", StringComparison.OrdinalIgnoreCase) >= 0) return d;
        }
        return any;
    }

    /// <summary>光效层休眠核验：10 颗粒子全部 inactive / 不播 / 零粒子；4 条图件层仍 inactive；层还在、件数 14 不变。</summary>
    static void CheckDormant(string tag, Transform layer)
    {
        Check(layer != null, tag + " 前提：光效层 `Card Display Effects` 建出来了");
        if (layer == null) return;

        var psArr = layer.GetComponentsInChildren<ParticleSystem>(true);
        Check(psArr.Length == 10, tag + " 粒子节点数 = 10（实得 " + psArr.Length + "）—— 只改休眠，⛔ 不删件/不改 DTO");
        int activeSelf = 0, activeInHierarchy = 0, playing = 0, emitted = 0, nullPs = 0;
        var names = new List<string>();
        string firstActive = "";
        for (int i = 0; i < psArr.Length; i++)
        {
            var ps = psArr[i];
            if (ps == null) { nullPs++; continue; }
            names.Add(ps.name);
            if (ps.gameObject.activeSelf) { activeSelf++; if (firstActive.Length == 0) firstActive = ps.name; }
            if (ps.gameObject.activeInHierarchy) activeInHierarchy++;
            if (ps.isPlaying) playing++;
            if (ps.particleCount > 0) emitted++;
        }
        Check(nullPs == 0 && activeSelf == 0 && activeInHierarchy == 0 && playing == 0 && emitted == 0,
              tag + " ★★ 粒子全部休眠（首帧即静默）：activeSelf=true " + activeSelf + " · activeInHierarchy=true " + activeInHierarchy
            + " · isPlaying " + playing + " · particleCount>0 " + emitted
            + (firstActive.Length > 0 ? "（仍开着的第一颗：" + firstActive + "）" : "")
            + " —— 原版 Glow Explosion / Lighting Rays 父件默认关、Swirl×4 属万用牌按钮环境粒子");
        string[] want = { "Glow Explosion Up", "Glow Explosion R", "Glow Explosion Down", "Sparks R", "Sparks RL",
                          "Ray Right", "Swirl", "Swirl_297", "Swirl_304", "Swirl_314" };
        var missing = new List<string>();
        for (int i = 0; i < want.Length; i++) if (!names.Contains(want[i])) missing.Add(want[i]);
        Check(missing.Count == 0, tag + " 10 颗都在（缺：" + (missing.Count == 0 ? "无" : string.Join(",", missing.ToArray()))
            + "；实得 " + string.Join(",", names.ToArray()) + "）—— 节点/组件/参数/队列保留，待真正升级事件显式激活");

        var quads = layer.GetComponentsInChildren<ImageQuad>(true);
        Check(quads.Length == 4, tag + " 图件载体 = 4（实得 " + quads.Length + "）—— 粒子 10 + 图件 4 = 件数 14 不变（日志「光效层建好：14 件」）");
        int imgActive = 0;
        for (int i = 0; i < quads.Length; i++)
        {
            var q = quads[i];
            if (q == null) continue;
            var host = q.transform.parent != null ? q.transform.parent.gameObject : q.gameObject;
            if (host.activeSelf || q.gameObject.activeInHierarchy) imgActive++;
        }
        Check(imgActive == 0, tag + " 4 条图件层仍全部 inactive（实得 active " + imgActive + "）—— `BuildImage` 行为不动");
        var lu = FindDeep(layer, "Level Up Effect");
        var lud = FindDeep(layer, "Level Up Effect Down");
        Check(lu != null && !lu.gameObject.activeSelf && lud != null && !lud.gameObject.activeSelf,
              tag + " `Level Up Effect` 与子件 `Level Up Effect Down` 都在且 inactive（实得 "
            + (lu != null ? lu.gameObject.activeSelf.ToString() : "无") + " / " + (lud != null ? lud.gameObject.activeSelf.ToString() : "无") + "）");
    }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        var keepTier = CardView.DebugFrameTier;
        bool keepBig = CardView.BigCardOverdraw;
        bool keepSound = WFSoundPlayer.Enabled;
        GameObject goAlt = null, goPlain = null, goSingle = null, goFxHost = null, goUnderHost = null, goTop = null;
        TopBar.Parts keepTopLast = TopBar.LastBuilt;
        string bumpId = null, bumpRarity = null; int bumpN = 0;
        Debug.Log(Tag + "===== B474 大图四缺陷：计数条层级 / 顶栏只抬资源条 overlay / 光效粒子休眠 / 风格页右栏三块面板 =====");
        try
        {
            CardView.DebugFrameTier = 0;
            CardView.BigCardOverdraw = true;
            WFSoundPlayer.Enabled = false;

            // ================================================================== A · 顶栏 overlay（缺陷2 精确修订）：源码调用点 + 运行期只抬 `Resources Bar`
            // 用户 2026-12-29 原版↔D4 四行像素对照（`_tmp_view/s474_main/shots/cmp_topbars_4rows.png`）：
            //   原版正常 o00 → 详情 o01：头像 84.7→19.2 · 名字 52.8→11.9 · 信封 84.5→19.1 · 齿轮 45.7→10.4（被遮罩压暗）；
            //   **资源药丸区 x630..1500 53.3/45.0/50.6 → 48.9/45.3/48.3 基本不变、仍全亮**。反编译 `ResourcesBarController.ToggleOverlay`
            //   抬的是 Resources Bar 自己的 Canvas（order+1），不含 Player Profile/名字/信封/齿轮。
            //   ⇒ 旧 D4 全抬整条 Root 错（全亮）；会话474 首版「一处 true 都不调」也错（资源区 48.9→14.3 过暗）。
            //   现订正：`TopBar.ToggleOverlay(true)` **只抬 `Parts.Root ▸ Resources Bar` 子树**；CardDetailPopup 恢复 4 处 true / 3 处 false。
            string srcPath = Path.Combine(Application.dataPath, "CardPresentation/Shell/CardDetailPopup.cs");
            string raw = File.Exists(srcPath) ? File.ReadAllText(srcPath) : null;
            Check(raw != null, "A0 前提：读得到 `CardPresentation/Shell/CardDetailPopup.cs`（" + srcPath + "）");
            if (raw != null)
            {
                string code = StripComments(raw);
                int nTrue = CountRegex(code, @"ToggleOverlay\s*\(\s*TopBar\.LastBuilt\s*,\s*true\s*\)");
                int nFalse = CountRegex(code, @"ToggleOverlay\s*\(\s*TopBar\.LastBuilt\s*,\s*false\s*\)");
                Check(nTrue == 4, "A1 ★★ CardDetailPopup 恢复原版调用点：非注释代码里 `ToggleOverlay(TopBar.LastBuilt, true)` = **4 处**"
                    + "（ShowCard Manager 支 / ShowCard 无 Manager 支 / Open / ToFocus；实得 " + nTrue + "）"
                    + " —— 抬的是 `TopBar.ToggleOverlay` 的 `Resources Bar` 子树（只资源图标/药丸底/数字），头像/名字/信封/齿轮/条底仍留原档被遮罩压暗"
                    + "｜🧨 少恢复（如全不抬）或漏一处 ⇒ 红");
                Check(nFalse == 3, "A2 `ToggleOverlay(TopBar.LastBuilt, false)` = 3 处（ToBackground/Close/Hide；实得 " + nFalse + "）—— 关窗逐件还原");
            }

            // ---- 运行期：按生产同入口 `TopBar.Build` 真建一份顶栏（独立夹具，同 ShellScene ⑦ / TopBarBorder_Assert），读真实 ImageQuad/Label 材质队列 ----
            goTop = new GameObject("B474_topbar_fixture");
            var tb = TopBar.Build(goTop.transform, null);
            Check(tb != null && tb.Root != null, "A3 前提：顶栏夹具 `TopBar.Build` 建出来了");
            if (tb != null && tb.Root != null)
            {
                const int shadeQ = 3105;                                 // CardDetailPopup.QShade（private；压暗层档 —— chrome 必须留在其下）
                int shift = TopBar.QBarOverlayBase - TopBar.QBarPanel;   // 3120 − 2986 = 134
                var tbRes = tb.Root.Find("Resources Bar");
                Check(tbRes != null && tbRes.gameObject.activeInHierarchy,
                      "A4 前提：`Upper bar` 下有 `Resources Bar` 节点（overlay 唯一目标；它是 `BuildResourcesBar` 建的直系子件）");
                if (tbRes != null)
                {
                    var resQuads = new List<ImageQuad>();
                    foreach (var q in tbRes.GetComponentsInChildren<ImageQuad>(true)) if (q != null) resQuads.Add(q);
                    var resLabels = new List<Label>();
                    foreach (var l in tbRes.GetComponentsInChildren<Label>(true)) if (l != null) resLabels.Add(l);
                    var chromeQuads = new List<ImageQuad>();
                    foreach (var q in tb.Root.GetComponentsInChildren<ImageQuad>(true)) if (q != null && !q.transform.IsChildOf(tbRes)) chromeQuads.Add(q);
                    var chromeLabels = new List<Label>();
                    foreach (var l in tb.Root.GetComponentsInChildren<Label>(true)) if (l != null && !l.transform.IsChildOf(tbRes)) chromeLabels.Add(l);
                    Check(resQuads.Count > 0 && resLabels.Count > 0,
                          "A5 前提：`Resources Bar` 子树有真实渲染件（ImageQuad " + resQuads.Count + " · Label " + resLabels.Count + "）");
                    Check(chromeQuads.Count > 0 && chromeLabels.Count > 0,
                          "A6 前提：顶栏 chrome 非资源件在（ImageQuad " + chromeQuads.Count + " · Label " + chromeLabels.Count + "：条底/头像/盾框/名字/信封/齿轮…）");

                    var resQ0 = new List<int>(); foreach (var q in resQuads) resQ0.Add(q.RenderQueue);
                    var resL0 = new List<int>(); foreach (var l in resLabels) resL0.Add(l.RenderQueue);
                    var chrQ0 = new List<int>(); foreach (var q in chromeQuads) chrQ0.Add(q.RenderQueue);
                    var chrL0 = new List<int>(); foreach (var l in chromeLabels) chrL0.Add(l.RenderQueue);
                    int resOutOfBand = 0, chrOutOfBand = 0;
                    for (int i = 0; i < resQ0.Count; i++) if (resQ0[i] < TopBar.QBarPanel || resQ0[i] >= TopBar.QBarOverlayBase) resOutOfBand++;
                    for (int i = 0; i < resL0.Count; i++) if (resL0[i] < TopBar.QBarPanel || resL0[i] >= TopBar.QBarOverlayBase) resOutOfBand++;
                    for (int i = 0; i < chrQ0.Count; i++) if (chrQ0[i] >= shadeQ) chrOutOfBand++;
                    for (int i = 0; i < chrL0.Count; i++) if (chrL0[i] >= shadeQ) chrOutOfBand++;
                    Check(resOutOfBand == 0, "A7 前提：overlay 前资源件都在常档 [" + TopBar.QBarPanel + "," + TopBar.QBarOverlayBase + ")（越界 " + resOutOfBand + "）");
                    Check(chrOutOfBand == 0, "A8 前提：overlay 前 chrome 非资源件全部 < " + shadeQ + "（越界 " + chrOutOfBand + "）");

                    // 点名 chrome（头像盾框 / 玩家名 / 齿轮）—— 有 Parts 引用，可逐个对照
                    var gearQuad = tb.SettingsHit != null ? tb.SettingsHit.GetComponent<ImageQuad>() : null;
                    bool namedReady = tb.TopAvatarBorder != null && tb.PlayerName != null && gearQuad != null;
                    int avB0 = tb.TopAvatarBorder != null ? tb.TopAvatarBorder.RenderQueue : -1;
                    int nm0 = tb.PlayerName != null ? tb.PlayerName.RenderQueue : -1;
                    int gear0 = gearQuad != null ? gearQuad.RenderQueue : -1;

                    TopBar.ToggleOverlay(tb, true);
                    Check(tb.OverlayOn, "A9 overlay on ⇒ `Parts.OverlayOn == true`");
                    int wantTargets = resQuads.Count + resLabels.Count;
                    int gotTargets = TopBar.OverlayTargetCountForTest(tb);
                    Check(gotTargets == wantTargets && tb.OverlayTargets.Count == wantTargets && tb.OverlaySavedQ.Count == wantTargets,
                          "A10 ★★ on 只登记 `Resources Bar` 子树的件：OverlayTargetCountForTest=" + gotTargets + " · 资源件 ImageQuad " + resQuads.Count
                        + " + Label " + resLabels.Count + " = " + wantTargets + "（旧实现会把整条 Root 的件都登记进去）");
                    int outsiderTargets = 0;
                    for (int i = 0; i < tb.OverlayTargets.Count; i++)
                    {
                        var c = tb.OverlayTargets[i] as Component;
                        if (c == null || !c.transform.IsChildOf(tbRes)) outsiderTargets++;
                    }
                    Check(outsiderTargets == 0, "A11 ★ 保存表里 " + tb.OverlayTargets.Count + " 件全部是 `Resources Bar` 的后代（非资源件混入 " + outsiderTargets + "）");

                    int rqBad = 0, rlBad = 0, rqLow = 0, rlLow = 0;
                    string rqSample = "", rlSample = "";
                    for (int i = 0; i < resQuads.Count; i++)
                    {
                        int now = resQuads[i].RenderQueue;
                        if (now != resQ0[i] + shift) rqBad++;
                        if (now < TopBar.QBarOverlayBase) rqLow++;
                        if (i < 4) rqSample += (i > 0 ? " · " : "") + (resQuads[i].Texture != null ? resQuads[i].Texture.name : resQuads[i].gameObject.name) + " " + resQ0[i] + "→" + now;
                    }
                    for (int i = 0; i < resLabels.Count; i++)
                    {
                        int now = resLabels[i].RenderQueue;
                        if (now != resL0[i] + shift) rlBad++;
                        if (now < TopBar.QBarOverlayBase) rlLow++;
                        if (i < 2) rlSample += (i > 0 ? " · " : "") + "「" + resLabels[i].Text + "」" + resL0[i] + "→" + now;
                    }
                    Check(rqBad == 0 && rlBad == 0,
                          "A12 ★★ on 后 `Resources Bar` 全部渲染件各 +" + shift + "（2986→3120 档）：ImageQuad " + resQuads.Count + " 颗失配 " + rqBad
                        + " · Label " + resLabels.Count + " 颗失配 " + rlBad + "｜示例 " + rqSample + " · " + rlSample);
                    Check(rqLow == 0 && rlLow == 0,
                          "A13 ★ on 后资源件全部 ≥ QBarOverlayBase(" + TopBar.QBarOverlayBase + ")（低于者 quad " + rqLow + " · label " + rlLow + "）—— 画在详情窗最高 QCdHit 3118 之上");

                    int cqChanged = 0, clChanged = 0, cqHigh = 0, clHigh = 0;
                    for (int i = 0; i < chromeQuads.Count; i++)
                    {
                        int now = chromeQuads[i].RenderQueue;
                        if (now != chrQ0[i]) cqChanged++;
                        if (now >= shadeQ) cqHigh++;
                    }
                    for (int i = 0; i < chromeLabels.Count; i++)
                    {
                        int now = chromeLabels[i].RenderQueue;
                        if (now != chrL0[i]) clChanged++;
                        if (now >= shadeQ) clHigh++;
                    }
                    Check(cqChanged == 0 && clChanged == 0,
                          "A14 ★★ on 后 chrome 非资源件逐件保持原队列：ImageQuad " + chromeQuads.Count + " 颗变了 " + cqChanged
                        + " · Label " + chromeLabels.Count + " 颗变了 " + clChanged + "（⛔ 旧实现整条 Root 全抬 +134 ⇒ 这里会全变 ⇒ 红）");
                    Check(cqHigh == 0 && clHigh == 0,
                          "A15 ★ on 后 chrome 非资源件全部仍 < " + shadeQ + "（越界 quad " + cqHigh + " · label " + clHigh + "）—— 留在 QShade 遮罩之下被压暗");
                    Check(namedReady && tb.TopAvatarBorder.RenderQueue == avB0 && avB0 < shadeQ
                          && tb.PlayerName.RenderQueue == nm0 && nm0 < shadeQ
                          && gearQuad.RenderQueue == gear0 && gear0 < shadeQ,
                          "A16 ★ 点名 chrome 未动且仍在遮罩下：头像盾框 " + avB0 + "→" + (tb.TopAvatarBorder != null ? tb.TopAvatarBorder.RenderQueue : -1)
                        + " · 玩家名 " + nm0 + "→" + (tb.PlayerName != null ? tb.PlayerName.RenderQueue : -1)
                        + " · 齿轮 " + gear0 + "→" + (gearQuad != null ? gearQuad.RenderQueue : -1) + "（均应为原值且 < " + shadeQ + "）");

                    TopBar.ToggleOverlay(tb, false);
                    Check(!tb.OverlayOn && tb.OverlayTargets.Count == 0 && tb.OverlaySavedQ.Count == 0,
                          "A17 overlay off ⇒ `OverlayOn=false`、保存表清空（实得 On=" + tb.OverlayOn + " · targets " + tb.OverlayTargets.Count + " · saved " + tb.OverlaySavedQ.Count + "）");
                    int rqRestoreBad = 0, rlRestoreBad = 0, chrBrokeAfterOff = 0;
                    for (int i = 0; i < resQuads.Count; i++) if (resQuads[i].RenderQueue != resQ0[i]) rqRestoreBad++;
                    for (int i = 0; i < resLabels.Count; i++) if (resLabels[i].RenderQueue != resL0[i]) rlRestoreBad++;
                    for (int i = 0; i < chromeQuads.Count; i++) if (chromeQuads[i].RenderQueue != chrQ0[i]) chrBrokeAfterOff++;
                    for (int i = 0; i < chromeLabels.Count; i++) if (chromeLabels[i].RenderQueue != chrL0[i]) chrBrokeAfterOff++;
                    Check(rqRestoreBad == 0 && rlRestoreBad == 0,
                          "A18 ★★ off 后资源件逐件还原原队列：ImageQuad 失配 " + rqRestoreBad + "/" + resQuads.Count + " · Label 失配 " + rlRestoreBad + "/" + resLabels.Count);
                    Check(chrBrokeAfterOff == 0, "A19 off 不影响 chrome（非资源件被改动 " + chrBrokeAfterOff + " 件）");
                }
            }
            // A 段夹具收尾：销毁临时顶栏并还原 `TopBar.LastBuilt`（后面的 ShowCard 不应打到这个夹具上；也防它留给别的段）
            if (goTop != null) { UnityEngine.Object.DestroyImmediate(goTop); goTop = null; }
            TopBar.LastBuilt = keepTopLast;

            var pool = CardDatabase.Load();
            Check(pool != null && pool.Count > 0, "B0 前提：卡池 `CardDatabase.Load()` 载入（实得 " + (pool != null ? pool.Count : 0) + " 张）");
            if (pool == null || pool.Count == 0) return;

            // ================================================================== B · 有异画样本：风格页三块面板回转（缺陷4）+ 计数条层级（缺陷1）+ 光效休眠（缺陷3）
            var altDef = CardDatabase.FindById(pool, "UM76");
            Check(altDef != null, "B1 前提：卡池里有 UM76（Lieutenant Titus / 副官提图斯 —— 风格页实拍那张）");
            if (altDef == null) return;
            Check(CardDetailPopup.HasAltArtStyle("UM76") && CardDetailPopup.AltStylesOf("UM76").Count > 0,
                  "B2 前提：UM76 的 `AltStylesOf` 非空（" + CardDetailPopup.AltStylesOf("UM76").Count + " 档）⇒ 走「三块面板」那一态");
            Debug.Log(Tag + "INFO 样本 UM76：" + altDef.Name + " · rarity=" + altDef.Rarity + " · type=" + altDef.Type + " · faction=" + altDef.Faction);

            // 计数条要断的是 **Duplicate Counter**（spares>0）那一支；出厂真实库存 2 张、UM76 是督军（上限 1）⇒ 正常已有 1 张多余。
            // 若本进程背包态异常导致 spares<=0，用生产口 AddOwned 临时补足并在 finally 还原（同 CollectionScene A691 的做法）。
            int spares0 = CardProgress.Spares(altDef.Id, altDef.Rarity, altDef.Type);
            if (spares0 <= 0)
            {
                int owned0 = CardProgress.Owned(altDef.Id, altDef.Rarity);
                int cap0 = CardProgress.DeckCap(altDef.Rarity, altDef.Type);
                bumpN = Mathf.Max(1, cap0 - owned0 + 1);
                bumpId = altDef.Id; bumpRarity = altDef.Rarity;
                CardProgress.AddOwned(altDef.Id, altDef.Rarity, bumpN);
                Debug.Log(Tag + "INFO 计数条夹具：UM76 spares=" + spares0 + "（owned " + owned0 + " / cap " + cap0 + "）⇒ 临时 AddOwned(+" + bumpN + ")，收尾还原");
            }
            int sparesNow = CardProgress.Spares(altDef.Id, altDef.Rarity, altDef.Type);
            Check(sparesNow > 0, "B3 前提：UM76 的多余副本 spares > 0（实得 " + sparesNow + "）⇒ `BuildCounter` 走 `Duplicate Counter` 分支");

            goAlt = new GameObject("B474_alt_popup");
            var popAlt = goAlt.AddComponent<CardDetailPopup>();
            popAlt.ShowCard(altDef);
            Check(popAlt.HasCard && popAlt.SlotView(0) != null, "B4 前提：有异画详情窗建出来了（主卡 CardView 在；槽数 " + popAlt.SlotCount + "）");
            if (popAlt.SlotView(0) == null) return;

            var craftPanel = FindDeep(popAlt.transform, "Crafting Panel");
            var upgPanel = FindDeep(popAlt.transform, "Upgrade Panel");
            var altPanel = FindDeep(popAlt.transform, "Alternate Art Panel");
            Check(craftPanel != null && upgPanel != null && altPanel != null, "B5 前提：三块面板节点都在（Crafting / Upgrade / Alternate Art）");
            Check(craftPanel != null && craftPanel.gameObject.activeInHierarchy && upgPanel != null && upgPanel.gameObject.activeInHierarchy
                  && altPanel != null && altPanel.gameObject.activeInHierarchy,
                  "B6 ★ 有异画 ⇒ 三块面板全部 **activeInHierarchy**（原版 `AlternateArtPanel.Initialize` SetActive(…,1)；实拍 o01 三块独立面板）");

            PxRect r;
            if (craftPanel != null && QuadOf(craftPanel, "Background", out r))
                NearRect(r, 1294f, 150.575f, 1744f, 406.575f, 0.6f,
                    "B7 ★★ 有异画 · Crafting Panel 底图 = 模板位 [1294,150.575,1744,406.575]（**不加**运行下移；原版三块态实测 rect）");
            else Check(false, "B7 前提：量到 Crafting Panel 的 Background quad");
            if (upgPanel != null && QuadOf(upgPanel, "Background", out r))
                NearRect(r, 1294f, 415.43f, 1744f, 668.43f, 0.6f,
                    "B8 ★★ 有异画 · Upgrade Panel 底图 = 模板位 [1294,415.43,1744,668.43]（与 Craft 不再错位、不再和 AltArt 叠成一条）");
            else Check(false, "B8 前提：量到 Upgrade Panel 的 Background quad");
            if (altPanel != null && QuadOf(altPanel, "Background", out r))
                NearRect(r, 1294f, 673.42f, 1744f, 903.01f, 0.6f,
                    "B9 ★★ 有异画 · Alternate Art Panel 底图 = 模板位 [1294,673.42,1744,903.01]（独立第三块，原版实测 rect）");
            else Check(false, "B9 前提：量到 Alternate Art Panel 的 Background quad");

            if (upgPanel != null && QuadOf(upgPanel, "Downgrade Bg", out r))
                NearRect(r, 1332.5f, 524.96f, 1514.3f, 586.51f, 0.6f,
                    "B10 ★★ 有异画 · 「降级」钮回到模板带 [1332.5,524.96,1514.3,586.51]（原版三块态实测；不是 696.96 那一档）");
            else Check(false, "B10 前提：量到 Downgrade Bg quad");
            if (upgPanel != null && QuadOf(upgPanel, "Upgrade Bg", out r))
                NearRect(r, 1523.7f, 524.96f, 1705.5f, 586.51f, 0.6f,
                    "B11 ★★ 有异画 · 「升级」钮回到模板带 [1523.7,524.96,1705.5,586.51]（宽181.8 · 间隙9.4 · y524.96..586.51）");
            else Check(false, "B11 前提：量到 Upgrade Bg quad");
            if (craftPanel != null && QuadOf(craftPanel, "Craft Bg", out r))
                NearRect(r, 1384f, 244.29f, 1654f, 304.95f, 0.6f,
                    "B12 ★ 有异画 · 创建副本按钮 `Craft Bg` 随父停在模板位 [1384,244.29,1654,304.95]（旧 +57 ⇒ 301.29..361.95）");
            else Check(false, "B12 前提：量到 Craft Bg quad");
            if (craftPanel != null && QuadOf(craftPanel, "Craft Icon", out r))
                NearRect(r, 1506.842f, 236.558f, 1567.927f, 312.543f, 1.2f,
                    "B13 ★ Craft Icon 模板位 [1506.842,236.558,1567.927,312.543]（原版 RT ×1.5、41:51 preserveAspect；旧下移57）");
            else Check(false, "B13 前提：量到 Craft Icon quad");

            // ---- 标题：官方词条 MenuDeck/AlternateArtTtile = 替代艺术 / Alternate Art，可见 ----
            string wantTitle = Loc.T("MenuDeck/AlternateArtTtile");
            string langNote = Loc.Current == AvailableLanguages.Chinese ? "中文档"
                            : Loc.Current == AvailableLanguages.English ? "英文档" : ("其它语档 " + Loc.Current);
            bool langOk = Loc.Current == AvailableLanguages.Chinese ? wantTitle == "替代艺术"
                        : Loc.Current == AvailableLanguages.English ? wantTitle == "Alternate Art"
                        : !string.IsNullOrEmpty(wantTitle) && wantTitle != "MenuDeck/AlternateArtTtile";
            Check(langOk, "B14 ★★ `Loc.T(\"MenuDeck/AlternateArtTtile\")` 取到官方 13 语表值（" + langNote + " ⇒「" + wantTitle
                + "」；表内 zh=替代艺术 / en=Alternate Art）—— 旧 D4 是写死英文 `Alternate art (owned)`");
            var altTitle = altPanel != null ? FindDeep(altPanel, "AltArt Title") : null;
            var altTitleLb = altTitle != null ? altTitle.GetComponent<Label>() : null;
            Check(altTitle != null && altTitleLb != null && altTitle.gameObject.activeSelf && altTitle.gameObject.activeInHierarchy,
                  "B15 ★★ `Alternate Art Panel/AltArt Title` 在且可见（activeSelf+activeInHierarchy）—— 旧实拍里它和升级钮/logo 挤成一团");
            Check(altTitleLb != null && altTitleLb.Text == wantTitle && popAlt.TitleOf("AltArt") == wantTitle,
                  "B16 ★★ AltArt Title 文本 = `Loc.T(\"MenuDeck/AlternateArtTtile\")` =「" + (altTitleLb != null ? altTitleLb.Text : "<null>")
                + "」（TitleOf 读口「" + popAlt.TitleOf("AltArt") + "」）—— 原版风格页大图同一行「左箭头 + 替代艺术 + 右箭头」");
            Debug.Log(Tag + "INFO Loc.Current=" + Loc.Current + " · AltArt Title 期望「" + wantTitle + "」· 实得「" + (altTitleLb != null ? altTitleLb.Text : "<null>") + "」");

            // ================================================================== C · 有异画样本：计数条整组在卡格之下、图标在底板之上（缺陷1）
            var counterRoot = FindDeep(popAlt.transform, "Card Counter");
            Check(counterRoot != null, "C0 前提：`Card Counter` 在");
            var dupBox = counterRoot != null ? FindDeep(counterRoot, "Duplicate Counter") : null;
            var singleBox = counterRoot != null ? FindDeep(counterRoot, "Single Counter") : null;
            Check(dupBox != null && dupBox.gameObject.activeInHierarchy && singleBox == null,
                  "C1 前提：UM76（spares=" + sparesNow + "）⇒ `Duplicate Counter` 在且可见、`Single Counter` 不建（两棵不同的树，结构未动）");
            if (dupBox != null)
            {
                var bgT = FindDeep(dupBox, "Background");
                var bgQ = bgT != null ? bgT.GetComponent<ImageQuad>() : null;
                int bgQv = bgQ != null ? bgQ.RenderQueue : -1;
                var bgMr = bgT != null ? bgT.GetComponent<MeshRenderer>() : null;
                int bgMrQ = bgMr != null && bgMr.sharedMaterial != null ? bgMr.sharedMaterial.renderQueue : -1;
                Check(bgQ != null && bgQv == 3106 && bgMrQ == 3106,
                      "C2 ★★ 计数条底板 `Duplicate Counter/Background` 渲染队列 = **3106**（ImageQuad.ReadQueue=" + bgQv + " · MeshRenderer.sharedMaterial.renderQueue=" + bgMrQ + "）"
                    + " —— 旧 3116（在卡格 3106..3110 之上盖住宝石）；现落入「遮罩 3105 之上、卡格之下」的新档");

                string[] inkNames = { "Counter", "Slash", "Duplicates text" };
                bool inkOk = true; string inkLog = "";
                for (int i = 0; i < inkNames.Length; i++)
                {
                    var t = FindDeep(dupBox, inkNames[i]);
                    var lb = t != null ? t.GetComponent<Label>() : null;
                    int q = lb != null ? lb.RenderQueue : -1;
                    inkLog += inkNames[i] + "=" + q + " ";
                    if (lb == null || q != 3107 || q <= bgQv) inkOk = false;
                }
                Check(inkOk, "C3 ★★ 计数条三颗文字渲染队列全部 = **3107** 且严格高于底板（" + inkLog.Trim() + "；期望 3107 > 3106）"
                    + " —— 旧为 3117（在卡之上）");
                var lbC = FindDeep(dupBox, "Counter") != null ? FindDeep(dupBox, "Counter").GetComponent<Label>() : null;
                var lbSl = FindDeep(dupBox, "Slash") != null ? FindDeep(dupBox, "Slash").GetComponent<Label>() : null;
                var lbX2 = FindDeep(dupBox, "Duplicates text") != null ? FindDeep(dupBox, "Duplicates text").GetComponent<Label>() : null;
                int parsed; bool txtOk = lbC != null && lbSl != null && lbX2 != null && lbC.Text != null && lbC.Text.StartsWith("x")
                                       && lbSl.Text == "/ " && int.TryParse(lbX2.Text, out parsed);
                Check(txtOk, "C4 三颗文字内容/分支未动：Counter「" + (lbC != null ? lbC.Text : "<null>") + "」· Slash「" + (lbSl != null ? lbSl.Text : "<null>")
                    + "」· Duplicates text「" + (lbX2 != null ? lbX2.Text : "<null>") + "」（x{min} + \"/ \" + {spares}）");

                var dupImgT = FindDeep(dupBox, "Duplicate image");
                var dupImgQ = dupImgT != null ? dupImgT.GetComponent<ImageQuad>() : null;
                int dupQv = dupImgQ != null ? dupImgQ.RenderQueue : -1;
                Check(dupImgQ != null && dupImgT.gameObject.activeInHierarchy && dupQv == 3107 && dupQv > bgQv,
                      "C5 ★★ `Duplicate image`（`x1/1` 后面的小卡图标）渲染队列 = **3107**（实得 " + dupQv + "）> 底板 " + bgQv
                    + " 且仍 active —— 旧与底板同为 3116+同平面 ⇒ 谁盖谁不定、实拍发暗像在下一层；现严格在底板上面与文字同档");

                var shadeT = FindDeep(popAlt.transform, "Menu Dark Background");
                var shadeQ = shadeT != null ? shadeT.GetComponent<ImageQuad>() : null;
                int shadeQv = shadeQ != null ? shadeQ.RenderQueue : -1;
                Check(shadeQ != null && shadeQv < bgQv, "C6 压暗层（" + shadeQv + "）< 计数条底板（" + bgQv + "）—— 顺序链 3105 遮罩 < 3106 底板 < 3107 文字/图标 < 3108+ 卡格 < 3115 面板");

                // ---- 卡格队列：整叠在计数条之上 ----
                int sc = popAlt.SlotCount;
                int frontMin, frontMax; bool okFront = CardFaceQueueSpan(popAlt.SlotView(0), out frontMin, out frontMax);
                int frontWant = 3108 + sc - 1;               // CardFan.QueueFor(0, count, base 3108) = base + count-1
                Check(okFront && frontMin == frontMax && frontMin == frontWant,
                      $"C7 ★★ 主卡槽 0 卡面整档队列 = **{frontWant}**（= 新基 3108 + SlotCount {sc} − 1；实得 {frontMin}..{frontMax}）—— 卡格基数 3106→3108，相对次序不变，仍 < QCd 3115");
                int badSlots = 0; string slotLog = "";
                for (int i = 0; i < sc; i++)
                {
                    int mn, mx; bool ok = CardFaceQueueSpan(popAlt.SlotView(i), out mn, out mx);
                    slotLog += "槽" + i + "=" + (ok ? (mn == mx ? mn.ToString() : mn + ".." + mx) : "无") + " ";
                    if (!ok || mn != mx || mn <= 3107 || mn < 3108 || mn > 3112) badSlots++;
                }
                Check(badSlots == 0, $"C8 ★★ 全部 {sc} 格卡面队列都严格 > 3107 且落在 3108..3112（{slotLog.Trim()}）—— 卡格整叠压在计数条之上，宝石盖在红条上");
            }

            // ================================================================== D · 有异画样本：光效层粒子休眠（缺陷3）
            // 🔴 **2026-12-29 首跑订正（主对话 Unity 实跑 B474：59 PASS / 2 FAIL，仅 D0/D1 两红 = 断言定位错了中间层；产品与真 Player 正常）**：
            //   `CardDisplayEffects.BuildUnder2DCard(twoDCard)` 的生产路径 = `BuildInto(twoDCard, 1f)` ⇒ 10 颗粒子 / 4 条图件
            //   **直接**挂在传入的 `SlotViews[0].FaceRoot`（= CardView 内层 `2DCard`）下面、返回值也是这个 `2DCard`；
            //   它**不建**名为 `Card Display Effects` 的中间层（只有旧入口 `Build(cardParent, px)` 才 `new GameObject("Card Display Effects")`，
            //   那一档由下面 D2 覆盖）。旧 D0 去主卡子树里按中间层名找 ⇒ 恒 null ⇒ D0/D1 误红（D3 直接拿返回值当 root 已 PASS）。
            //   ⇒ D1 改为从生产窗主卡子树里的真实粒子/图件反查它们所在的那一层根（父节点），并核：
            //     ① `Glow Explosion Up`（10 粒子之一）存在；② 它的父 = 图件 `Level Up Effect` 的父 = 同一层根；
            //     ③ 该层根名 = `2DCard`、是主卡 `SlotView(0)` 的**严格后代**（仍挂在主卡 2DCard 下，非卡根/别处）；
            //     ④ 该层根下还有 `Side Border Left`（4 图件里的另一条）⇒ 确认找到的就是整层。然后对**这个真实根**跑与 D3 完全相同的 CheckDormant。
            var mainCardT = popAlt.SlotView(0).transform;
            var fxProbe = FindDeep(mainCardT, "Glow Explosion Up");
            var fxProbeParent = fxProbe != null ? fxProbe.parent : null;
            var fxProbeImg = FindDeep(mainCardT, "Level Up Effect");
            var fxProbeImgParent = fxProbeImg != null ? fxProbeImg.parent : null;
            var fxLayer = fxProbeParent;                 // 生产路径的「层根」= 主卡内层 `2DCard`（FaceRoot）本身
            bool fxIsStrictMainDescendant = fxLayer != null && fxLayer != mainCardT && fxLayer.IsChildOf(mainCardT);
            bool fxUnder2DCard = fxLayer != null && fxLayer.name == "2DCard"
                              && fxIsStrictMainDescendant
                              && fxProbeImgParent == fxLayer
                              && FindDeep(fxLayer, "Side Border Left") != null;
            Check(fxProbe != null && fxUnder2DCard,
                  "D0 前提：生产窗主卡的光效件仍直接挂在主卡内层 `2DCard` 下（原版 `2DCard ▸ {Glow Explosion…, Level Up Effect, …}` 挂点未动；"
                + "`BuildUnder2DCard` 本身不建同名 `Card Display Effects` 中间层，旧入口那一档见 D2）："
                + "`Glow Explosion Up` " + (fxProbe != null ? "在" : "**缺**")
                + " · 父=" + (fxProbeParent != null ? fxProbeParent.name : "<null>")
                + " · `Level Up Effect` 父=" + (fxProbeImgParent != null ? fxProbeImgParent.name : "<null>")
                + " · 层根=`" + (fxLayer != null ? fxLayer.name : "<null>") + "`"
                + " · 严格后代于主卡 `" + mainCardT.name + "`=" + fxIsStrictMainDescendant
                + " · 同根双证(粒子父==图件父)=" + (fxProbeParent != null && fxProbeImgParent == fxProbeParent)
                + " · 根下 `Side Border Left` 在=" + (fxLayer != null && FindDeep(fxLayer, "Side Border Left") != null));
            CheckDormant("D1·生产窗", fxUnder2DCard ? fxLayer : null);

            // 旧入口 Build() 也走 BuildInto ⇒ 同样休眠
            goFxHost = new GameObject("B474_fx_build_host");
            var fxOld = CardDisplayEffects.Build(goFxHost.transform, 1000f);
            CheckDormant("D2·旧入口Build", fxOld);

            // BuildUnder2DCard() 直接调用（独立夹具，不依赖详情窗）
            goUnderHost = new GameObject("B474_fx_under_host");
            var twoD = new GameObject("2DCard").transform;
            twoD.SetParent(goUnderHost.transform, false);
            var fxUnder = CardDisplayEffects.BuildUnder2DCard(twoD);
            CheckDormant("D3·BuildUnder2DCard", fxUnder);

            // ================================================================== E · 无异画样本：两块面板仍按会话473实拍下移（不得回归）
            var plainDef = PickPlainSample(pool);
            Check(plainDef != null, "E0 前提：卡池里找到一张无异画、可合成、有 Lore 的样本");
            if (plainDef != null)
            {
                Debug.Log(Tag + "INFO 无异画样本：" + plainDef.Id + " " + plainDef.Name + " · rarity=" + plainDef.Rarity + " · type=" + plainDef.Type);
                Check(!CardDetailPopup.HasAltArtStyle(plainDef.Id) && CardDetailPopup.AltStylesOf(plainDef.Id).Count == 0,
                      "E1 前提：样本 `" + plainDef.Id + "` 不在异画表里（`AltStylesOf` 空）⇒ 走「两块面板」那一态");
                goPlain = new GameObject("B474_plain_popup");
                var popPlain = goPlain.AddComponent<CardDetailPopup>();
                popPlain.ShowCard(plainDef);
                Check(popPlain.HasCard && popPlain.SlotView(0) != null, "E2 前提：无异画详情窗建出来了");
                var pCraft = FindDeep(popPlain.transform, "Crafting Panel");
                var pUpg = FindDeep(popPlain.transform, "Upgrade Panel");
                var pAlt = FindDeep(popPlain.transform, "Alternate Art Panel");
                Check(pAlt != null && !pAlt.gameObject.activeSelf && !pAlt.gameObject.activeInHierarchy,
                      "E3 ★★ 无异画 ⇒ `Alternate Art Panel` 仍建着但整块 inactive（activeSelf=false；原版 `AlternateArtPanel.Initialize` SetActive(0)）");
                Check(popPlain.TitleOf("AltArt") == "Alternate art",
                      "E4 无异画隐藏节点仍走旧字符串「Alternate art」（实得「" + popPlain.TitleOf("AltArt") + "」；`CollectionScene` 旧断言不受影响）");
                var altTitlePlain = pAlt != null ? FindDeep(pAlt, "AltArt Title") : null;
                Check(altTitlePlain != null && !altTitlePlain.gameObject.activeInHierarchy, "E5 隐藏态 AltArt Title 不可见（标题本地化只在 has==true 那一支生效）");
                if (pCraft != null && QuadOf(pCraft, "Background", out r))
                    NearRect(r, 1294f, 207.575f, 1744f, 463.575f, 0.6f,
                        "E6 ★★ 无异画 · Crafting Panel 底图仍 = [1294,207.575,1744,463.575]（模板中心 278.575 + 下移 57 ±128 —— 会话473 实拍不回退）");
                else Check(false, "E6 前提：量到无异画 Crafting Panel 的 Background quad");
                if (pUpg != null && QuadOf(pUpg, "Background", out r))
                    NearRect(r, 1294f, 587.43f, 1744f, 840.43f, 0.6f,
                        "E7 ★★ 无异画 · Upgrade Panel 底图仍 = [1294,587.43,1744,840.43]（模板中心 541.93 + 下移 172 ±126.5 —— 会话473 实拍不回退）");
                else Check(false, "E7 前提：量到无异画 Upgrade Panel 的 Background quad");
                if (pCraft != null && QuadOf(pCraft, "Craft Bg", out r))
                    NearRect(r, 1384f, 301.29f, 1654f, 361.95f, 0.6f, "E8 无异画 · Craft Bg 仍随面板下移 57 ⇒ [1384,301.29,1654,361.95]（同 B473DT B19）");
                else Check(false, "E8 前提：量到无异画 Craft Bg quad");
                if (pUpg != null && QuadOf(pUpg, "Downgrade Bg", out r))
                    NearRect(r, 1332.5f, 696.96f, 1514.3f, 758.51f, 0.6f, "E9 无异画 · Downgrade Bg 仍 = [1332.5,696.96,1514.3,758.51]（下移 172；同 B473DT B21）");
                else Check(false, "E9 前提：量到无异画 Downgrade Bg quad");
                if (pUpg != null && QuadOf(pUpg, "Upgrade Bg", out r))
                    NearRect(r, 1523.7f, 696.96f, 1705.5f, 758.51f, 0.6f, "E10 无异画 · Upgrade Bg 仍 = [1523.7,696.96,1705.5,758.51]（下移 172；同 B473DT B22）");
                else Check(false, "E10 前提：量到无异画 Upgrade Bg quad");
            }

            // ================================================================== F · 另一支计数条（Single Counter，spares==0）也受同批队列修复
            CardDef singleDef = null;
            for (int i = 0; i < pool.Count; i++)
            {
                var d = pool[i];
                if (d == null || string.IsNullOrEmpty(d.Id) || string.IsNullOrEmpty(d.Name)) continue;
                if (CardProgress.Spares(d.Id, d.Rarity, d.Type) != 0) continue;
                if ((d.Rarity ?? "").ToLowerInvariant() != "common") continue;
                singleDef = d; break;
            }
            Check(singleDef != null, "F0 前提：卡池里找到一张真实库存下 spares==0 的普通卡（走 `Single Counter` 那棵树）");
            if (singleDef != null)
            {
                Debug.Log(Tag + "INFO Single 支样本：" + singleDef.Id + " " + singleDef.Name + " · rarity=" + singleDef.Rarity + " · type=" + singleDef.Type);
                goSingle = new GameObject("B474_single_popup");
                var popS = goSingle.AddComponent<CardDetailPopup>();
                popS.ShowCard(singleDef);
                var sRoot = FindDeep(popS.transform, "Card Counter");
                var sBox = sRoot != null ? FindDeep(sRoot, "Single Counter") : null;
                var sDup = sRoot != null ? FindDeep(sRoot, "Duplicate Counter") : null;
                Check(sBox != null && sBox.gameObject.activeInHierarchy && sDup == null,
                      "F1 前提：`Single Counter` 在且可见、`Duplicate Counter` 不建（另一棵树结构未动）");
                if (sBox != null)
                {
                    var sbgT = FindDeep(sBox, "Background");
                    var sbg = sbgT != null ? sbgT.GetComponent<ImageQuad>() : null;
                    int sbgQ = sbg != null ? sbg.RenderQueue : -1;
                    var scLb = FindDeep(sBox, "Counter") != null ? FindDeep(sBox, "Counter").GetComponent<Label>() : null;
                    int scQ = scLb != null ? scLb.RenderQueue : -1;
                    Check(sbg != null && sbgQ == 3106, "F2 ★ Single Counter 底板 `Background` 渲染队列 = 3106（实得 " + sbgQ + "；旧 3116 在卡之上）");
                    Check(scLb != null && scQ == 3107 && scQ > sbgQ && scLb.Text != null && scLb.Text.StartsWith("x"),
                          "F3 ★ Single Counter 的 `Counter` 文字队列 = 3107（实得 " + scQ + "）> 底板 " + sbgQ + "；文案「" + (scLb != null ? scLb.Text : "<null>") + "」（x{min}）—— 旧 3117");
                    int scCount = popS.SlotCount; int badS = 0; string slog = "";
                    for (int i = 0; i < scCount; i++)
                    {
                        int mn, mx; bool ok = CardFaceQueueSpan(popS.SlotView(i), out mn, out mx);
                        slog += "槽" + i + "=" + (ok ? mn.ToString() : "无") + " ";
                        if (!ok || mn != mx || mn <= 3107) badS++;
                    }
                    Check(scCount >= 1 && badS == 0, "F4 ★ Single 支卡面各层也全部 > 3107（" + slog.Trim() + "）—— 卡格压在计数条之上");
                }
            }
        }
        catch (Exception e)
        {
            _fail++;
            Debug.LogError(Tag + "FAIL 宿主抛异常（后面的断言没跑到，⛔ 别读成通过）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (goAlt != null) UnityEngine.Object.DestroyImmediate(goAlt);
            if (goPlain != null) UnityEngine.Object.DestroyImmediate(goPlain);
            if (goSingle != null) UnityEngine.Object.DestroyImmediate(goSingle);
            if (goFxHost != null) UnityEngine.Object.DestroyImmediate(goFxHost);
            if (goUnderHost != null) UnityEngine.Object.DestroyImmediate(goUnderHost);
            if (goTop != null) UnityEngine.Object.DestroyImmediate(goTop);
            TopBar.LastBuilt = keepTopLast;
            if (bumpId != null && bumpN > 0)
            {
                try { CardProgress.AddOwned(bumpId, bumpRarity, -bumpN); } catch (Exception ex) { Debug.LogWarning(Tag + "还原临时拥有数失败：" + ex.Message); }
            }
            CardView.DebugFrameTier = keepTier;
            CardView.BigCardOverdraw = keepBig;
            WFSoundPlayer.Enabled = keepSound;
        }
        Debug.Log("B474 大图布局（计数条层级/顶栏只抬资源条overlay/光效粒子休眠/风格页右栏） 合计：✓ " + _pass + " / ✗ " + _fail + "（共 " + (_pass + _fail) + " 条）");
    }
}
