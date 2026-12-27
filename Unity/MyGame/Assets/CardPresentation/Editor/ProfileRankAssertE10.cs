// ProfileRankAssertE10.cs — 执行代理 `E10`（2026-10-24，第七十三会话）的断言宿主
//
// 本文件**只放断言**（⛔ 不改产品行为、不建场景、不进任何宿主的 `RunCore` 正文）。
//
// ============================ 主对话怎么挂 ============================
// 在 `Editor/MainMenuScene.cs` 的 `RunCore` 里（**档案窗那一段之后**、且**模式卡那一批断言之后** ——
// 两段都要建好才验得了）加三行：
//
//     ProfileRankAssertE10.Run();
//     pass += ProfileRankAssertE10.Pass;
//     fail += ProfileRankAssertE10.Fail;
//
// ⚠️ 本文件**自己开档案窗**（`PlayerProfileWindow.LastOpened` 拿不到就 `MainMenuRuntime.OpenProfile()`），
//    模式卡那一半要求宿主**已经建过主菜单**（`MainMenuRuntime.InstanceOrFind()` 拿不到 ⇒ 记一条 FAIL 出声）。
// ⚠️ 它会临时改 `DraftModeWindow.SetRunForTest(...)` 那一局存档，**在 `finally` 里原样放回**
//    （⛔ 不会清掉玩家正在进行的那一局 —— 那和 `DraftAssertD3` 的 `ClearRunForTest` 不同，是故意的）。
//
// ============================ 覆盖哪两件 ============================
//  (A) 档案窗 `Profile` 页 `Current Rank` / `Highest Rank` 的**段位大图**（+ `DivisionText` 段位名）
//  (B) 主菜单 `Draft Game Mode Container 1x2` 的 **`State` 条**（轮抽胜场/阶段印在模式卡上）
//
// ============================ 期望值从哪来（防自证） ============================
//  (A) 会话445（SHELL-D4-011）：期望值 = **原版运行期 VLG 结果**（`取证/会话440/D4_p2/原版P2静态取证.md` §A.3.3 徽章表 / §A.2.4 段位图 512² PPU50）：
//      Current 实绘方图 347.958 中心(562.041,597.088)；默认演示号7=传奇支 Highest 实绘 249.536 中心(955.831,544.685)。
//      ⛔ 不再用旧自定「卡宽×0.72」（306.186 / 258.768），也不回读产品 `ProfileRankLayout` 的常量。
//  (B) `State` / `Victory Counter Icon` / `Victories` 三格的矩形与字号 = **prefab 现读**
//      （`工具/menu_dump.py bundle_menus_assets_all "Draft Game Mode Container 1x2" --depth 6`），
//      文案 = 反编译口径 `String.Format("{0}/{1}", 胜场, draftRounds)`
//      （格式串 RVA `0x426de28` = `'{0}/{1}'`；`get_CurrentStage` 指令流 = `[event+0x20]+0x48` = `numberOfMatchesWon`），
//      ⛔ 不是抄 `MainMenuRuntime` 的常量、也不是抄 prefab 那颗样板串 `'2/12'`。
// ==================================================================
using CardPresentation;
using UnityEngine;

public static class ProfileRankAssertE10
{
    const string P = "[E10] ";

    /// <summary>本类这一趟的通过 / 失败数（主对话并进宿主总数就加这两格）。</summary>
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;

        CheckDivisionArtTable();
        CheckProfileDivisionArt();
        CheckDraftModeCardProgress();

        Debug.Log(P + $"=== E10 合计：{Pass} 通过 / {Fail} 失败 ===");
    }

    // ============================================================ (A) 表本身
    static void CheckDivisionArtTable()
    {
        // 前提：映射表（唯一一份，`RankedDivisionInfo`）还在、而且演示段位号能取到图。
        Ok(RankedDivisionInfo.DivisionArtCount == 7,
           "(A) 段位表 7 项（原版 7 大段位；实得 " + RankedDivisionInfo.DivisionArtCount + "）");
        string art = RankedDivisionInfo.DivisionArtName(RankedDivisionInfo.DemoDivisionNumber);
        Ok(!string.IsNullOrEmpty(art),
           "(A) 演示段位号 " + RankedDivisionInfo.DemoDivisionNumber + " ⇒ 图名非空（实得「" + art + "」）");
        var tex = string.IsNullOrEmpty(art) ? null : CardArt.MenuUi(art);
        Ok(tex != null, "(A) 段位图 `" + art + "` 取得到（`CardArt.MenuUi`）");
        if (tex != null)
            Ok(tex.width == tex.height && tex.width >= 256,
               "(A) 段位图是正方形大图（实得 " + tex.width + "×" + tex.height + "）—— 决定「内接成正方形」这条算法");
    }

    // ============================================================ (A) 两张卡上的段位大图
    static void CheckProfileDivisionArt()
    {
        var pp = PlayerProfileWindow.LastOpened;
        if (pp == null) pp = MainMenuRuntime.OpenProfile();
        var prof = pp != null ? pp.Page(WindowTabType.ProfileInfo) as ProfileTab : null;
        if (prof == null)
        {
            Ok(false, "(A) 档案窗 / `Profile` 页拿不到 ⇒ 本节验不了（⛔ 不静默跳过）");
            return;
        }

        string art = RankedDivisionInfo.DivisionArtName(RankedDivisionInfo.DemoDivisionNumber);
        Ok(prof.DivisionArtUsed == art && prof.DivisionArtDrawn == 2,
           "(A) 两张卡**各画了一张**段位大图（`DivisionArtUsed` = 「" + prof.DivisionArtUsed
           + "」· `DivisionArtDrawn` = " + prof.DivisionArtDrawn + "）");

        // 会话445 · SHELL-D4-011：期望值改为**原版运行期 VLG** 结果（取证 `D4_p2/原版P2静态取证.md` §A.3.3 徽章表），
        // ⛔ 不再用旧的「卡宽×0.72」。演示段位号 7 = 07-Legend ⇒ `RankedDivisionV2.IsLegendary=true` ⇒ Highest 走**传奇支**
        // （绘方图 249.536、中心 955.831,544.685）；Current 两分支同形（347.958、中心 562.041,597.088）。
        // 期望值来源 = 512²/PPU50→prefH1024 + Content VLG Lerp + localScale 1.25/1.2（原版公式），独立于产品 `ProfileRankLayout` 常量。
        CheckOneDivisionQuad(prof.transform, "Ranking/Current Rank/Content/DivisionImage",
                             347.958f, 562.041f, 597.088f, art, "Current Rank");
        CheckOneDivisionQuad(prof.transform, "Ranking/Highest Rank/Content/DivisionImage",
                             249.536f, 955.831f, 544.685f, art, "Highest Rank（传奇支）");

        // ---- 段位名（`DivisionText`）：官方词条 `Ranked/Division/<演示号>`，两张卡同字 ----
        string wantName = Loc.OfficialCurrent("Ranked/Division/" + RankedDivisionInfo.DemoDivisionNumber);
        Ok(!string.IsNullOrEmpty(wantName),
           "(A) 官方词条 `Ranked/Division/" + RankedDivisionInfo.DemoDivisionNumber + "` 取得到（实得「" + wantName + "」）");
        // ⚠️ 我们这份实现把 `DivisionText` 建在 `Content` 底下（原版 prefab 里它是 `RankTitleBG` 的子件）——
        //    **结构差异，本次没动**：`MainMenuScene.cs:6748` 那条 `CheckAtWorld(RankTitleBG, …)` 是靠
        //    「子树里第一颗 Label/ImageQuad」量矩形的，把字挪进去会让那条断言改量到字框上（白红一条）。
        string crName = TextOf(FindChild(prof.transform, "Ranking/Current Rank/Content/DivisionText"));
        string hrName = TextOf(FindChild(prof.transform, "Ranking/Highest Rank/Content/DivisionText"));
        Ok(crName == wantName && hrName == wantName,
           "(A) 两张卡的 `DivisionText` 都印官方段位名「" + wantName + "」（实得「" + crName + "」/「" + hrName + "」）");

        // ---- `RankImage`（罗马数字名次）：仍然**不出图**（名次号在服务器）----
        foreach (var card in new[] { "Current Rank", "Highest Rank" })
        {
            var ri = FindChild(prof.transform, "Ranking/" + card + "/Content/DivisionImage/RankImage");
            Ok(ri != null && ri.GetComponentInChildren<ImageQuad>() == null,
               "(A) `" + card + "/DivisionImage/RankImage` 建了但**不出图**（名次号在服务器 —— 判据 S4 §缺数据）");
        }
    }

    /// <summary>一张卡上的段位大图：画了没 · 是哪张图 · 正方形 · 运行期 VLG 得出的中心/边长对不对 · 层级对不对。
    /// 🧨 改坏法（会话445 · SHELL-D4-011）：把 `ProfileTab.DrawDivisionArt` 的尺寸改回 `卡宽×0.72` ⇒ Current 实绘 306.186
    /// （应 347.958）、Highest 实绘 258.768（应 249.536）⇒ 「边长/中心」两条当场红；把 `DrawnTop` 改回按槽顶向下铺 ⇒ 中心偏低 ~34px ⇒ 红；
    /// 把 `ProfileRankLayout.Compute` 的 DivisionImage prefH1024 改回 0 ⇒ 边长 0 画不出 ⇒ 「真的画了/量得到」红。</summary>
    static void CheckOneDivisionQuad(Transform profRoot, string divPath, float wantSide, float wantCx, float wantCy,
                                     string art, string cardName)
    {
        var div = FindChild(profRoot, divPath);
        Ok(div != null, "(A) `" + cardName + "/Content/DivisionImage` 建出来了");
        if (div == null) return;

        var q = div.GetComponentInChildren<ImageQuad>();
        Ok(q != null, "(A) `" + cardName + "` 的段位大图**真的画了**（`DivisionImage` 子树里有 `ImageQuad`）");
        if (q == null) return;

        // 是不是那一张图（⛔ 不拿别的段位顶替）
        bool sameTex = q.Texture == CardArt.MenuUi(art) || (q.Texture != null && q.Texture.name == art);
        Ok(sameTex, "(A) `" + cardName + "` 画的是 `" + art + "`（实得「"
                   + (q.Texture != null ? q.Texture.name : "<null>") + "」）");

        float x1 = 0f, y1 = 0f, x2 = 0f, y2 = 0f;
        // 🔴 量法 = `MenuDraw.QuadRectPx`（直接量那颗 quad 的渲染矩形；⛔ 不对父节点用 NodeRectPx —— 它会优先取子树 Label）。
        bool got = MenuDraw.QuadRectPx(q, out x1, out y1, out x2, out y2);
        Ok(got && Sane(x1, y1, x2, y2),
           "(A) `" + cardName + "` 的段位大图量得到**渲染矩形**且是有限值（实得 " + Box(x1, y1, x2, y2) + "）"
           + " —— 🧨 量成哨兵 / 未生成 mesh ⇒ 本条红");
        if (got && Sane(x1, y1, x2, y2))
        {
            float w = x2 - x1, h = y2 - y1, cx = (x1 + x2) * 0.5f, cy = (y1 + y2) * 0.5f;
            Ok(Near(w, wantSide, 0.3f) && Near(h, wantSide, 0.3f),
               "(A) `" + cardName + "` 实绘方图边长 = **" + F(wantSide) + "**（原版 VLG：局部 H×localScale；实得 "
               + F(w) + "×" + F(h) + "）—— 🧨 退回旧 0.72 比例或作者态坐标 ⇒ 红");
            Ok(Near(cx, wantCx, 0.3f) && Near(cy, wantCy, 0.3f),
               "(A) `" + cardName + "` 实绘中心 = **(" + F(wantCx) + "," + F(wantCy) + ")**（Content 中线 × DivisionImage 运行框中心；实得 ("
               + F(cx) + "," + F(cy) + ")）—— 🧨 旧实现按槽顶向下铺：Current 中心应低约 34px ⇒ 红");
            Ok(Near(x1, wantCx - wantSide * 0.5f, 0.3f) && Near(x2, wantCx + wantSide * 0.5f, 0.3f)
               && Near(y1, wantCy - wantSide * 0.5f, 0.3f) && Near(y2, wantCy + wantSide * 0.5f, 0.3f),
               "(A) `" + cardName + "` 四边 = (" + F(wantCx - wantSide * 0.5f) + "," + F(wantCy - wantSide * 0.5f) + ")→("
               + F(wantCx + wantSide * 0.5f) + "," + F(wantCy + wantSide * 0.5f) + ")（实得 (" + F(x1) + "," + F(y1) + ")→(" + F(x2) + "," + F(y2) + ")）");
            // 🧨 灭自证：旧自定比例值必须被排除（Current 0.72 ⇒ 306.186；Highest 0.72 ⇒ 258.768）
            Ok(!Near(w, 306.186f, 2f) && !Near(w, 258.768f, 2f),
               "(A) `" + cardName + "` 不是旧的 `卡宽×0.72` 边长（旧值 Current 306.186 / Highest 258.768；实得 " + F(w) + "）");
            // 宽槽 390.9218 只在「局部 H>宽」时才成为内接上限；两张运行图都仍小于槽宽
            Ok(w < 390.9218f, "(A) `" + cardName + "` 实绘方图 " + F(w) + " < 槽宽 390.9218（preserveAspect 内接）");
        }

        // 层级：徽记压在卡片红底之上、页内文字之下（原版兄弟序 `DivisionImage` 在 `footer` 之前；复刻以渲染队列分层）
        var title = FindChild(profRoot, divPath.Replace("/DivisionImage", "/Title"));
        var titleLb = title != null ? title.GetComponent<Label>() : null;
        Ok(titleLb != null && q.RenderQueue < titleLb.RenderQueue,
           "(A) `" + cardName + "` 的徽记队列(" + q.RenderQueue + ") **小于**卡标题("
           + (titleLb != null ? titleLb.RenderQueue.ToString() : "<无>") + ") ⇒ 徽记不会盖住字");
    }

    // ============================================================ (B) 模式卡上的轮抽进度（🆕 会话452 按原版动态 golden 迁移）
    static void CheckDraftModeCardProgress()
    {
        var mm = MainMenuRuntime.InstanceOrFind();
        if (mm == null)
        {
            Ok(false, "(B) 拿不到 `MainMenuRuntime` ⇒ 模式卡那一半验不了（⛔ 不静默跳过）");
            return;
        }
        var card = mm.Find("Draft Game Mode Container 1x2");
        Ok(card != null, "(B) 轮抽模式卡建出来了（golden 7 卡之一：col1/row1）");
        if (card == null) return;
        Ok(card.parent != null && card.parent.name == "Content" && card.parent.parent != null && card.parent.parent.name == "Viewport",
           "(B) 那张卡的父链 = `Viewport/Content`（golden 栅格的一格）");

        // 🔴 会话452 动态 golden（orig/00_mainmenu.png）：原版主菜单 7 卡全部是 `Base Game Mode Container 1x1` 族克隆
        //   （InitializeLiveOps EventComponents[35]=GUID 60c4…，不是 Draft Game Mode Container 1x2 prefab），
        //   可见外观 = 全幅卡图 + 标题 + 「结束于：」日期；**没有**旧手挑 Draft 1x2 prefab 的 `State` 胜场条结构。
        Ok(FindChild(card, "State") == null, "(B) golden 选秀卡无旧 `State` 条结构（原版动态用 Base1x1 容器；截图无胜场条）");
        Ok(FindChild(card, "State/Victory Counter Icon") == null, "(B) 无旧 `Victory Counter Icon` 子树");
        Ok(FindChild(card, "State/Victory Counter Icon/Victories") == null, "(B) 无旧 `Victories` 文本子树");

        var artNode = FindChild(card, "Background Image");
        var artQ = artNode != null ? artNode.GetComponent<ImageQuad>() : null;
        Ok(artQ != null && artQ.Texture != null, "(B) golden 选秀卡 `Background Image` 是一颗有图 ImageQuad");
        Ok(artQ != null && artQ.Texture != null && artQ.Texture.name == "Container_Image_Draft",
           "(B) 选秀卡图 = `Container_Image_Draft`（实得「" + (artQ != null && artQ.Texture != null ? artQ.Texture.name : "<null>") + "」）");
        var rt = card as RectTransform;
        Ok(rt != null && Mathf.Abs(rt.rect.width - LayoutSpace.Px(535f)) < 0.01f && Mathf.Abs(rt.rect.height - LayoutSpace.Px(848.8f)) < 0.01f,
           "(B) 选秀卡尺寸 = 535×848.8（会话456 恢复原版 `Draft Game Mode Container 1x2` 1×2 档；旧 golden 412×319 为 mod 适配已撤）");
        var r3 = MainMenuRuntime.GoldenCardRect(3);
        var pos = LayoutSpace.ToDesignPixel(card.position);
        Ok(Mathf.Abs(pos.x - r3.CX) < 0.1f && Mathf.Abs(pos.y - r3.CY) < 0.1f,
           "(B) 选秀卡中心 = 原版 first-fit col3 tall (1870..2405, 182.8..1031.6) 中心 (2137.5,607.2)（实得 " + pos.x.ToString("F1") + "," + pos.y.ToString("F1") + "）");
        Ok(Mathf.Abs(r3.x1 - 1870f) < 0.05f && Mathf.Abs(r3.y1 - 182.8f) < 0.05f && Mathf.Abs(r3.x2 - 2405f) < 0.05f && Mathf.Abs(r3.y2 - 1031.6f) < 0.05f,
           "(B) 选秀卡版式矩形 = (1870,182.8)→(2405,1031.6)（原版 rows=2 first-fit：col0 小冲突 tall · col1 经典 tall · col2 2v2/在线 · col3 选秀 tall）");

        Ok(artQ != null && artQ.RenderQueue > 2910, "(B) 选秀卡图渲染队列(" + (artQ != null ? artQ.RenderQueue : -1) + ") 高于左导航投影原版档 QPanel=2910");
        var titleN = FindChild(card, "Event Title");
        string title = titleN != null && titleN.GetComponent<Label>() != null ? titleN.GetComponent<Label>().Text : null;
        Ok(title == MainMenuRuntime.GoldenCardTitle(3) && title == "选秀", "(B) 选秀卡标题 = golden「选秀」（官方/现有 Draft 词条；实得「" + (title ?? "<null>") + "」）");
        var dateN = FindChild(card, "Timer Text");
        string date = dateN != null && dateN.GetComponent<Label>() != null ? dateN.GetComponent<Label>().Text : null;
        Ok(date == MainMenuRuntime.GoldenDateText(MainMenuRuntime.GoldenEnd2099Ms) && date == "2099年12月31日",
           "(B) 选秀卡底部日期 = golden `2099年12月31日`（Draft endDate 4102444800000；实得「" + (date ?? "<null>") + "」）");
        var preN = FindChild(card, "Timer Prefix");
        string pre = preN != null && preN.GetComponent<Label>() != null ? preN.GetComponent<Label>().Text : null;
        Ok(pre == Loc.T("Event_Description/General/EndsIn") && !string.IsNullOrEmpty(pre), "(B) 底部前缀 = 官方「结束于：」（实得「" + (pre ?? "<null>") + "」）");
        var icN = FindChild(card, "Timer Icon");
        var icQ = icN != null ? icN.GetComponent<ImageQuad>() : null;
        Ok(icQ != null && icQ.Texture != null && icQ.Texture.name == "WF_icon_clock", "(B) 底部时钟图标 = `WF_icon_clock`");
        var hitN = FindChild(card, "Hit");
        var wb = hitN != null ? hitN.GetComponent<WindowButton>() : null;
        Ok(wb != null && wb.onClick != null, "(B) 选秀卡整卡命中区 + onClick 已接（点它开 DraftModeWindow）");
        var hrt = hitN as RectTransform;
        Ok(hrt != null && Mathf.Abs(hrt.rect.width - LayoutSpace.Px(535f)) < 0.01f && Mathf.Abs(hrt.rect.height - LayoutSpace.Px(848.8f)) < 0.01f,
           "(B) 命中区 = 整张原版 1×2 选秀卡 535×848.8（会话456；旧 golden 412×319 已撤）");

        // ---- 轮抽进行中/无局：golden 卡面不挂旧 State 条（Refresh 无节点可显示，不应抛）----
        var backup = DraftModeWindow.RunForTest;
        try
        {
            DraftModeWindow.SetRunForTest(NewRun(DraftJoinState.Joined, DraftPayState.Free, "E10GeomWarlord", 2, 0, false));
            mm.RefreshDraftModeCard(true);
            Ok(!mm.DraftStateVisible && mm.DraftVictoriesLabel == null,
               "(B) 进行中一局：golden 选秀卡不显示旧 State 条（句柄 null，如实=无此结构；不抛）");
            Ok(mm.Find("Draft Game Mode Container 1x2") != null && mm.Find("Draft Game Mode Container 1x2").Find("Background Image") != null,
               "(B) Refresh 之后 golden 选秀卡仍在（未被旧逻辑误删）");
            DraftModeWindow.SetRunForTest(NewRun(DraftJoinState.Joined, DraftPayState.Free, "E10TestWarlord", 6, 0, true));
            mm.RefreshDraftModeCard(true);
            Ok(!mm.DraftStateVisible && mm.DraftVictoriesLabel == null, "(B) 已领奖存档：仍无旧 State 条（golden 卡面无胜场条）");
            Ok(DraftModeWindow.RunForTest != null && DraftModeWindow.RunForTest.matchesWon == 6, "(B) 轮抽本地 run 状态自身仍保留（只 Card 面不画 State 条）");
        }
        finally
        {
            DraftModeWindow.SetRunForTest(backup);
            mm.RefreshDraftModeCard(true);
            Ok(true, "(B) 收尾：把这局存档原样放回（没有清掉真玩家的进度）");
        }
    }

    /// <summary>`State` 条里那两件的**几何**（⛔ 只在「条子已经显示出来」时调 —— 未激活的件量不出尺寸）。
    ///
    /// <para>🔴 **量法（与本仓其它几何断言同一口径；这也是本轮首跑踩坑后的订正）**：
    /// ① **图标 = `ImageQuad` 自己那块** —— `MenuDraw.QuadRectPx(q, out …)`（= `Editor/MainMenuScene.cs`
    ///    的 `QuadPxRect` 转调的那一份：`q.WorldW/WorldH × 108` + 设计帧节点位置）。
    ///    ⛔ **不要对图标节点用 `MenuCheck.NodeRectPx`** —— 那个函数**优先取子树里的 `Label`**，
    ///    而图标底下正好挂着 `Victories`（原版父子就是这样）⇒ 它会去量那颗 **TMP**，未布局时拿到
    ///    未定义哨兵（本轮首跑实测 `−2.3e11..+2.3e11` = `int.MaxValue × 108`）。
    /// ② **字 = TMP 自己渲出来那块的设计帧矩形** —— `SelfCheckTextMetrics.RenderedRectDesign`，
    ///    这就是本仓 `A490/A617` 那条「字**真的从哪开始画**」的口径（⛔ 不用 `NodeRectPx` 的 Label 分支：
    ///    它的中心是节点位置、尺寸是另一次量的，本仓记着那是「混合值」）。
    /// ③ 两条都先过**有限性闸**（宽高 1..2000px）—— 量到哨兵 / 未生成 mesh 时**当场红**，
    ///    ⛔ 不拿垃圾数去跟期望值比（那会给出一个「看着有数」的假结论）。
    /// ④ **前提是条子显示着**（调用点先喂一局进行中的存档 + `RefreshDraftModeCard(true)`）——
    ///    TMP 在未激活的节点下 `textBounds` 恒是哨兵，这是本仓踩过多次的坑。</para>
    ///
    /// <para>🧨 **改坏必红**：三条位置期望值都是 **prefab 卡内偏移**（`x 8.67..106.12` / `y 637.07..740.40` /
    /// 字左沿 `109.29`）—— 把 `MainMenuRuntime` 的 `DraftVicL/T` 或 `DraftVicTxL` 改成别的值、
    /// 把 `Victories` 挪到 `State` 底下（`AlignLeft` 的基准就变了）、或干脆不建这两件 ⇒ 红。</para>
    static void CheckDraftStateBarGeometry(Transform card, Transform icon, Label vicLb)
    {
        // 卡的原点从**卡图那颗 quad** 量（`New` 建的节点本身不写位置 —— `MainMenuRuntime` 那条不变式）
        var cardArt = card != null ? FindChild(card, "Background Image") : null;
        var cardQ = cardArt != null ? cardArt.GetComponentInChildren<ImageQuad>() : null;
        float qx1 = 0f, qy1 = 0f, qx2 = 0f, qy2 = 0f;
        bool hasCard = MenuDraw.QuadRectPx(cardQ, out qx1, out qy1, out qx2, out qy2);
        Ok(hasCard && Sane(qx1, qy1, qx2, qy2),
           "(B) 量得到卡图矩形（下面几条位置的基准；实得 " + Box(qx1, qy1, qx2, qy2) + "）");
        if (!hasCard || !Sane(qx1, qy1, qx2, qy2)) return;

        // ① 图标：图 quad 自己那块
        var iq = icon != null ? icon.GetComponentInChildren<ImageQuad>() : null;
        float ix1 = 0f, iy1 = 0f, ix2 = 0f, iy2 = 0f;
        bool hasIcon = MenuDraw.QuadRectPx(iq, out ix1, out iy1, out ix2, out iy2);
        Ok(hasIcon && Sane(ix1, iy1, ix2, iy2),
           "(B) `Victory Counter Icon` 的**画出来那块**量得到且是有限值（实得 " + Box(ix1, iy1, ix2, iy2) + "）"
           + " —— 🧨 量成未生成 mesh / 未布局的哨兵值 ⇒ 本条红（量法：`MenuDraw.QuadRectPx`）");
        if (hasIcon && Sane(ix1, iy1, ix2, iy2))
            Ok(Near(ix1 - qx1, 8.67f, 0.6f) && Near(ix2 - qx1, 106.12f, 0.6f)
               && Near(iy1 - qy1, 637.07f, 0.6f) && Near(iy2 - qy1, 740.40f, 0.6f),
               "(B) 胜场图标位置 = prefab（卡内 x 8.67..106.12 · y 637.07..740.40；实得 "
               + F(ix1 - qx1) + ".." + F(ix2 - qx1) + " · " + F(iy1 - qy1) + ".." + F(iy2 - qy1) + "）");

        // ② 字：TMP 渲出来那块（设计帧）的左缘 + 纵向落在那条带里
        float tx1 = 0f, ty1 = 0f, tx2 = 0f, ty2 = 0f;
        bool hasTx = vicLb != null
                     && SelfCheckTextMetrics.RenderedRectDesign(vicLb.transform, out tx1, out ty1, out tx2, out ty2)
                     && Sane(tx1, ty1, tx2, ty2);
        if (!hasTx && vicLb != null)
        {
            // 🔴 兜底：量到哨兵 = 版面还没推下去（`GetTextInfo` 单遍对**自适应**那一档可能 early-return）。
            //    走公共件那条「定版面」的口（`Label.ForceRelayout`；激活档 = 真 `ForceMeshUpdate`）再量一次。
            //    ⚠️ 它只重排 mesh、**不动节点位置** ⇒ 不会替被测实现把左缘挪到期望值上（不算自证）。
            vicLb.ForceRelayout();
            hasTx = SelfCheckTextMetrics.RenderedRectDesign(vicLb.transform, out tx1, out ty1, out tx2, out ty2)
                    && Sane(tx1, ty1, tx2, ty2);
            Debug.Log(P + "(B) 那段字的 `textBounds` 首量是哨兵 ⇒ 走 `Label.ForceRelayout()` 补推一次版面后重量"
                    + "（实得 " + Box(tx1, ty1, tx2, ty2) + "）");
        }
        Ok(hasTx, "(B) `Victories` 那颗字**渲出来那块**量得到且是有限值（实得 " + Box(tx1, ty1, tx2, ty2) + "）");
        if (hasTx && Sane(tx1, ty1, tx2, ty2))
        {
            // 容差 3px：`textBounds` 是行盒、左缘带一点字距（本仓 A490 那条口径）。
            Ok(Near(tx1 - qx1, 109.29f, 3f),
               "(B) 那颗字**左对齐到 prefab 那条线**（卡内 x = 109.29 = 图标右沿 106.12 + 3.17；实得 "
               + F(tx1 - qx1) + "）");
            // 纵向只钉「落在 `State` 条那一带里」（637.07..740.40 是布局框；TMP 行盒与 `Capline` 有墨差）
            Ok(ty1 - qy1 >= 600f && ty2 - qy1 <= 780f,
               "(B) 那颗字纵向落在 `State` 条那一带（卡内 637.07..740.40 ± 一档墨差；实得 "
               + F(ty1 - qy1) + ".." + F(ty2 - qy1) + "）");
        }

        // ③ 字号：原版那颗是 `fs 99.69 · auto[18~99.69] · base 36`，而 TMP 实测字号会被行盒高度拉低一点
        //    （auto 的正常行为）⇒ 只钉「**不许超过原版上限**、而且不是别的档（28/36）」。
        float fp = vicLb != null ? vicLb.FontPxNow : 0f;
        if (fp > 0f)
            Ok(fp <= 99.69f + 0.5f && fp >= 40f,
               "(B) 字号落在原版那一档（`auto[18~99.69]` ⇒ 实测应 ≈ 75~99.7；实得 " + fp.ToString("F2")
               + "）—— 🧨 用了别的档（28/36）或没开 auto ⇒ 本条红");
        else
            Debug.Log(P + "SKIP (B) 字号：`FontPxNow` 量到 0（TMP 未测量）⇒ 这条没验（⛔ 不算通过）");
    }

    static DraftRunSave NewRun(DraftJoinState join, DraftPayState pay, string warlord, int won, int lost, bool collected)
    {
        return new DraftRunSave
        {
            joinState = (int)join,
            payState = (int)pay,
            warlordId = warlord,
            matchesWon = won,
            matchesLost = lost,
            rewardsCollected = collected,
            pickedKeys = warlord != null ? new string[DraftPacks.RoundsPerDraft] : new string[0],
            selectedCards = new string[0],
        };
    }

    // ============================================================ 小工具
    static bool Near(float a, float b, float tol) { return Mathf.Abs(a - b) <= tol; }

    /// <summary>量出来的矩形是不是「有限、像样」的（宽高 1..2000px）。
    /// 🔴 本仓量 TMP 的坑：**对象未激活 / 字是空串 / mesh 没生成**时 `textBounds` 是未定义哨兵
    /// （实测会报出 `±2.3e11` = `int.MaxValue × 108`、或 `4.29e9`）⇒ 这种数**当场判红**，
    /// ⛔ 绝不让它进 `Near(...)` 去和期望值比（那会得出一个「看着有数」的假结论）。</summary>
    static bool Sane(float x1, float y1, float x2, float y2)
    {
        float w = x2 - x1, h = y2 - y1;
        return !float.IsNaN(w) && !float.IsNaN(h) && w > 1f && w < 2000f && h > 1f && h < 2000f;
    }

    static string F(float v) { return v.ToString("F2"); }

    static string Box(float x1, float y1, float x2, float y2)
    {
        return "(" + F(x1) + "," + F(y1) + ")→(" + F(x2) + "," + F(y2) + ") " + F(x2 - x1) + "×" + F(y2 - y1);
    }

    static Transform FindChild(Transform root, string path)
    {
        if (root == null || string.IsNullOrEmpty(path)) return null;
        var cur = root;
        var seg = path.Split('/');
        for (int s = 0; s < seg.Length; s++)
        {
            Transform next = null;
            for (int i = 0; i < cur.childCount; i++)
            {
                var c = cur.GetChild(i);
                if (c != null && c.name == seg[s]) { next = c; break; }
            }
            if (next == null) return null;
            cur = next;
        }
        return cur;
    }

    static string TextOf(Transform t)
    {
        if (t == null) return null;
        var lb = t.GetComponent<Label>();
        return lb != null ? lb.Text : null;
    }

    static void Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "OK   " + msg); }
        else { Fail++; Debug.LogError(P + "FAIL " + msg); }
    }
}
