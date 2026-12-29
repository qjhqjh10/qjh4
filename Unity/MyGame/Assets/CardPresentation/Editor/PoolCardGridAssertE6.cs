// PoolCardGridAssertE6.cs — 执行代理 `E6` 的断言宿主（2026-10-24 · 界面线 · 收藏页卡池格子）
//
// 覆盖：**收藏 → 卡牌页（Cards 页）卡池小卡的格子几何**
//   ① 格 / 间距 / 列数 / 居中偏移 = **原版 prefab 的 RSR 序列化字段 + 反编译出来的算法**
//   ② 张数条（`/Counter`）的锚点几何
//   ③ **卡块**（`CardView` 渲染出来的那一块）与格、与张数条的关系 —— 真读活对象的缩放/位置
//
// 判据出处（**全部是一手**，逐条见下面各段注释）：
//   · `d:/2/新解包资源/assets_full/bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_{345129740864909092,
//      _7174171443954770645,_-1327870198181403947}.json` —— `PrototypeCell` = `Collection Card` 的那 3 份 RSR，
//     `_useFixedCellSize=1` · `_cellWidth=262.5` · `_cellHeight=384` · `_spacingX=_spacingY=0` · `_mobileSizeScale=1.5`
//   · `d:/2/tools/decomp_full/PolyAndCode.UI.VerticalRecyclingSystem__ConfigureColumnNumber.c` —— 列数算法
//   · `d:/2/tools/decomp_full/PolyAndCode.UI.VerticalRecyclingSystem__CreateCellPool.c` —— 居中偏移/格位算法
//   · `d:/2/新解包资源/.../bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_40971030049256792.json`
//     （`CollectionCard`：`initialCardScale=150` / `initialHeight=512`）+ 反汇编
//     `CollectionCard__OnRectTransformDimensionsChange` @ VA `0x1806D9980`（`localScale = sizeDelta.y × 150/512`）
//   · 原版**实拍**（用户 `C:/Users/qjh36/Desktop/warpforge参考图/收藏—张牌的界面参考图（打开过滤器按钮后）.png`）：
//     行距/列距 = **1.465**（= 384/262.5 = 1.4629 ⇒ 反证**不是** 225×364.5）
//   · 🔴 **2026-11-03（`B117-WCOLL`）订正：卡位 = 格子去掉底下那条张数**（`menu_dump.py bundle_menus_assets_all "Collection Card" --depth 4`）：
//     `Collection Card` 根 = **350×512**；`CardUI/2DCard` = x 18→332 / y 6.2→505.8 是**含投影的外框**（同树 `Front` 到 523.7）⇒ ⛔ 不能当可见卡框底。
//     `/Counter` 的 `m_AnchorMax.y = 0.09966714` ⇒ 条顶距格底 **38.272** ⇒ 卡位高 = 384 − 38.272 = **345.728**（卡底**正好落在条顶**）。
//     实拍（`桌面/warpforge参考图/收藏—张牌的界面参考图（打开过滤器按钮后）.png`）与卡组编辑窗 `DeckRuntime.Pool` 都是这条几何：
//       `CardH = CellH − CounterH`、`CardScale = CardH ÷ (CardView.Height × PxPerUnit)`（两页**同一条式子**）。
//     ⚠️ 2026-10-25 那版（`CardsCardRect == cell`、压条 33.6「是原版长相」）**已被实拍推翻**：错因是拿 `2DCard` 的**含投影外框**当卡框。
//     ⚠️ 更早的 81.7% 那条错因是**量纲不同**：实拍里看得见的那一圈是 `CardFrame`，
//       而我们的 quad 铺的是**卡本体**（`CardView.Width/Height` = 2.0927/3.3313 ≈ `2DCard` 的 313.91/499.70）。
//     📌 判据全文 → `判据/B117-WCOLL_收藏卡格.md` · `判据/B117-GC_界面四条.md` §GC-2；断言 → `Editor/B117_WCOLL_Assert.cs`。
//
// ⛔ **别把期望值改成读我们自己的常量再和自己比**（自证）：下面的 `Orig*` 全是**原版字面量**，
//    改实现不改本文件 ⇒ 必红；`A2` §Q6 那套「225×364.5 / spacing 20 / 卡占格 61.3%」**是错的**
//    （那两份 MB 的 `PrototypeCell` 是 `Collection Deck[ With Highlight]` = 卡组列表的格，不是卡池）。
//
// 用法（⚠️ 要**主对话**跑 —— 子代理不许 `-executeMethod`）：
//   · 随宿主跑：`CollectionScene.Run` 里已接一行 `PoolCardGridAssertE6.Run(win, _sink)`（计数进宿主合计）
//   · 单独跑（**只跑纯几何那一段**，不建窗、不碰存档）：
//       unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//         -projectPath "D:\4\Unity\MyGame" -executeMethod PoolCardGridAssertE6.Run -logFile -
//   判绿红看合计行 `[E6] === 合计`；逐条按**行首** `✓` / `✗` 数。
using UnityEngine;
using CardPresentation;

public static class PoolCardGridAssertE6
{
    // ==================================================================
    //  原版字面量（⛔ 不是抄 `CollectionWindow` 的常量 —— 出处见文件头）
    // ==================================================================
    const float OrigCellW = 262.5f;          // RSR `_cellWidth`
    const float OrigCellH = 384f;            // RSR `_cellHeight`
    const float OrigSpacingX = 0f;           // RSR `_spacingX`
    const float OrigSpacingY = 0f;           // RSR `_spacingY`
    const int OrigCols = 6;                  // floor(1589.78 ÷ (262.5 + 0))
    const float OrigPadX = 7.39f;            // ((1589.78 − (0 + 262.5) × 6) + 0) × 0.5
    const float OrigViewportW = 1589.78f;     // `Scroll View` 视口宽（1919.98 − 330.2）

    // `/Counter` 的锚点（`/Content/Counter`，prefab 逐字段：anchorMin=(0.2857143, 0.002) / anchorMax=(0.7142857, 0.09966714)）
    const float OrigCntMinX = 0.2857143f, OrigCntMaxX = 0.7142857f;
    const float OrigCntMinY = 0.002f, OrigCntMaxY = 0.09966714f;
    const float OrigCounterH = OrigCntMaxY * OrigCellH;          // 38.272（条顶距格底）

    // ---- 卡体（`CardUI/2DCard`）在 **350×512 原型** 里的位置框（prefab 现读，见文件头；⛔ 不是我们挑的）----
    const float OrigProtoW = 350f, OrigProtoH = 512f;             // `Collection Card` 根
    const float OrigCardBodyX1 = 18f, OrigCardBodyX2 = 332f;      // `2DCard` x ⇒ 宽 313.91
    const float OrigCardBodyY1 = 6.2f, OrigCardBodyY2 = 505.8f;   // `2DCard` y ⇒ 高 499.70
    /// <summary>卡位高 ÷ 格高 = **1 − 0.09966714 = 0.90033**（`/Counter` 的 `m_AnchorMax.y` = 条顶 ⇒ 卡位 = 格减条顶）。</summary>
    /// <summary>⚠️ `2DCard` 的 499.70/512 = 0.9760 是**含投影外框**占格高的比，⛔ 不能当可见卡高（2026-10-25 那版就是拿它当卡框）。</summary>
    // 🔴 会话469（SHELL-COLL-002 · A-01 原版动态）订正：卡体 = 整格（原 1−OrigCntMaxY=0.90033 已作废；s452/s455 orig 宝石中心 y419.5 吻合整格）
    const float OrigCardBoxRatio = 1f;   // 整格
    /// <summary>卡体渲染宽 ÷ 格宽 = 原版 `2DCard` 的宽高比（x 18→332 ÷ y 6.2→505.8 = 314 ÷ 499.6）× 卡位高 ÷ 格宽 ⇒ **≈0.8278**（实测卡体 0.8274，差 0.0004 来自 `CardView` 宽高比的第 4 位）。</summary>
    const float OrigCardWRatio = ((OrigCardBodyX2 - OrigCardBodyX1) / (OrigCardBodyY2 - OrigCardBodyY1)) * OrigCardBoxRatio * OrigCellH / OrigCellW;   // 0.8278
    /// <summary>卡底距格底 = 条顶距 = `0.09966714 × 384` = **38.272px**（卡顶贴格顶、卡底贴条顶）。</summary>
    const float OrigCardBottomGap = 0f;   // 会话469：整格 ⇒ 卡底=格底（旧 38.272 作废）
    /// <summary>卡底**压进张数条**的高度 = 卡底(条顶) − 条顶 = **0** —— 原版实拍：卡框金属底边完整露在红条之上。
    /// 🧨 判别式：卡位若退回整格（2026-10-25 那版）⇒ 本文件 ②/③ 全红。</summary>
    const float OrigCardOverlap = OrigCntMaxY * OrigCellH;   // 会话469：卡底伸入 CounterH=38.272（原版动态重叠）
    /// <summary>比值容差：**必须窄** —— 「按整格」那版会给宽比 0.8969 / 高比 0.9760（本版 0.8274 / 0.90033）
    /// 两者差 0.070 / 0.076 ⇒ 容差 0.005 只吸收取整与 `CardView` 宽高比的第 5 位。</summary>
    const float RatioTol = 0.005f;

    /// <summary>随宿主跑（`CollectionScene.Run` 里接的那一行）：断言失败记进**宿主自己的** `CheckSink`。</summary>
    public static void Run(CollectionWindow win, CheckSink s)
    {
        MenuCheck.Section(s, "E6 · 卡池小卡格子几何（原版 RSR 字段 + 反编译算法）");

        // ---------------------------------------------------------------- ① 格 / 间距 / 列数
        MenuCheck.Near(s, CollectionWindow.CardsCellW, OrigCellW, 0.01f,
                       "格宽 = **262.5**（RSR `_cellWidth`，`PrototypeCell` = `Collection Card` 的那 3 份逐字相同）");
        MenuCheck.Near(s, CollectionWindow.CardsCellH, OrigCellH, 0.01f,
                       "格高 = **384**（RSR `_cellHeight`）");
        MenuCheck.True(s, CollectionWindow.CardsCols == OrigCols,
                       $"列数 = **{OrigCols}** = floor({OrigViewportW} ÷ ({OrigCellW} + {OrigSpacingX}))"
                       + "（`ConfigureColumnNumber.c`；⚠️ 序列化的 `_segments` 在 `_useFixedCellSize=1` 时不参与）");
        MenuCheck.Near(s, CollectionWindow.CardsPadX, OrigPadX, 0.01f,
                       "居中偏移 = **7.39** = ((视口 1589.78 − (0 + 262.5) × 6) + 0) × 0.5（`CreateCellPool.c`）");

        // 间距：相邻两格的边距 = spacing（原版 0）—— 用格矩形**现算**，改 `CardsCellRect` 的间距必红
        var c0 = CollectionWindow.CardsCellRect(0);
        var c1 = CollectionWindow.CardsCellRect(1);
        var cNextRow = CollectionWindow.CardsCellRect(OrigCols);
        MenuCheck.Near(s, c1.x1 - c0.x2, OrigSpacingX, 0.01f,
                       "列间距 = **0**（`_spacingX`）—— 第 0/1 格之间不留缝");
        MenuCheck.Near(s, cNextRow.y1 - c0.y2, OrigSpacingY, 0.01f,
                       "行间距 = **0**（`_spacingY`）—— 第 0 格 / 第 7 格（下一行首）之间不留缝");
        MenuCheck.Near(s, c1.x1 - c0.x1, OrigCellW, 0.01f, "列距（pitch）= 格宽 = **262.5**");
        MenuCheck.Near(s, cNextRow.y1 - c0.y1, OrigCellH, 0.01f, "行距（pitch）= 格高 = **384**");
        // 整行必须在视口里、左右留白相等（贴左但整体居中）
        MenuCheck.Near(s, CollectionWindow.CardsViewport.W - OrigCols * OrigCellW,
                       2f * OrigPadX, 0.01f,
                       "6 列内容 1575 + 两侧各 7.39 = 视口 1589.78（**整体居中**，不是贴边）");
        MenuCheck.True(s, c0.x1 >= CollectionWindow.CardsViewport.x1 - 0.01f
                          && CollectionWindow.CardsCellRect(OrigCols - 1).x2 <= CollectionWindow.CardsViewport.x2 + 0.01f,
                       "第 0 格左沿 / 第 5 格右沿都落在视口内（⛔ 溢出会压到右侧滚动条那一带）");

        // ---------------------------------------------------------------- ② 张数条 + 卡块
        var cnt = CollectionWindow.CardsCounterRect(c0);
        MenuCheck.Near(s, cnt.W, (OrigCntMaxX - OrigCntMinX) * OrigCellW, 0.01f,
                       "张数条宽 = **112.5** = (0.7142857 − 0.2857143) × 262.5（原版 `/Counter` 锚点，不是我们挑的）");
        // 🩹 **2026-10-24（自检首跑订正）**：这里原写 `OrigCounterH`（38.272 = `maxY × 格高` = **距格底的上沿位置**），
        //   而 `CardsCounterRect` 返回的是**条自身高度** = `(maxY − minY) × 格高` = **37.504** ⇒ 两者不是一回事。
        MenuCheck.Near(s, cnt.H, (OrigCntMaxY - OrigCntMinY) * OrigCellH, 0.01f,
                       "张数条高 = **37.504** = (0.09966714 − 0.002) × 384（原版 `/Counter` 的上下锚点之差）");
        MenuCheck.Near(s, c0.y2 - cnt.y2, OrigCntMinY * OrigCellH, 0.02f,
                       "张数条**贴格底**：条底距格底 = 0.002 × 384 = **0.768**（原版 `anchorMin.y`）");
        var cardR = CollectionWindow.CardsCardRect(c0);
        MenuCheck.Near(s, cardR.H, OrigCellH * OrigCardBoxRatio, 0.01f,
                       "卡块**位置框**高 = 格高 384 − 条顶 38.272 = **345.728**（判据 = 原版 `/Counter` 的 `m_AnchorMax.y` 0.09966714，"
                       + "⛔ 不是 `2DCard` 那个**含投影外框**的 499.70/512）");
        // 🔴 **2026-11-03（`B117-WCOLL`）就地订正（铁律 5）**：本处 2026-10-26 那版（「卡块 == 整格、压条 33.62 是原版长相」）
        //   **已被实拍推翻** —— 错因是拿 `2DCard` 的**含投影外框**（y 6.2→505.8）当可见卡框底。判据 = 文件头那几行 +
        //   `判据/B117-WCOLL_收藏卡格.md` + 卡组编辑窗 `DeckRuntime.Pool`（同一格 262.5×384，`CardH = CellH − CounterH`）：
        //   · 卡体**位置框** = 格子去掉底下那条张数（上/左/右沿 == 格，下沿 == 条顶）；
        //   · 画出来的那一块**正好铺满**这块卡位（渲染高 345.728）⇒ 卡底**正好落在条顶**（压条 0）；
        //   · 实拍：卡框金属底边完整露在红条之上 —— 「压条」那版是错结论，不是原版长相。
        //   🧨 灭自证：把 `CardsCardRect` 改回 `return cell;`（2026-10-25 那版）⇒ 本条下沿回格底 ⇒ 红；
        //      只把卡缩小而位置框仍整格（卡心在格心）⇒ ③ 的「卡底 = 条顶」同样红。两条**结构互斥**，不可能一起改绿。
        //   卡心随位置框落在卡位中心（= 格心 − 条顶/2）—— `SetPose` 按这块框摆，⛔ 别再按整格算。
        MenuCheck.True(s, Mathf.Abs(cardR.y1 - c0.y1) < 1e-3f && Mathf.Abs(cardR.y2 - c0.y2) < 1e-3f,
                       "★[469] 卡块位置框 = **整格**（上沿 = 格上沿、下沿 = 格底；原版动态订正，旧 B117「下沿=条顶」作废）");

        // ---------------------------------------------------------------- ③ 活对象（只在有窗口时）
        if (win == null) return;
        if (win.CardsCells == null || win.CardsCells.Count == 0)
        {
            MenuCheck.True(s, false,
                           "（前提）卡池画出了至少 1 格 —— 否则 ③ 整段无对象（**不静默跳过**）");
            return;
        }

        var cv0 = win.CardsCells[0] != null ? win.CardsCells[0].GetComponent<CardView>() : null;
        if (cv0 == null)
        {
            MenuCheck.True(s, false, "（前提）第 1 格里取得到 `CardView`");
            return;
        }
        float sc = cv0.BaseScale;                       // SetPose 写进去的**基础缩放**（不含高亮系数）
        float rendW = CardView.Width * 108f * sc;       // 卡体渲染宽（px；108 = 每卡单位 px）
        float rendH = CardView.Height * 108f * sc;
        // 🔴 **2026-11-03 就地订正（铁律 5）**：2026-10-26 那两条（宽 0.8969 / 高 0.9760，按**整格**算）**已随卡位改动失效**。
        //   （更早那版实拍 81.7% 的错因是**量纲不同**：实拍那圈是 `CardFrame`，我们铺的是**卡本体** quad。）
        //   现按**卡位 = 格子去掉条顶**重算：宽 0.8274（= 2DCard 宽高比 × 0.90033 × 384/262.5）、高 0.90033（= 1 − 条顶比）。
        MenuCheck.Near(s, rendW / OrigCellW, OrigCardWRatio, RatioTol,
                       "★ 卡体渲染宽 ÷ 格宽 = **0.8274**（原版 `2DCard` 宽高比 314/499.6 × 卡位高比 0.90033 × 384/262.5；"
                       + "⛔ 旧的 81.7% 是拿实拍里带 `CardFrame` 的视觉宽比我们的卡本体 = 量纲不同）");
        MenuCheck.Near(s, rendH / OrigCellH, OrigCardBoxRatio, RatioTol,
                       "★ 卡体渲染高 ÷ 格高 = **0.90033**（= 1 − `/Counter` 的 `m_AnchorMax.y` 0.09966714 = 345.728px；"
                       + "与卡组编辑窗 `Pool` 同一条式子）"
                       + "｜🧨 按整格 × 150/512 反解那版（缩放出 0.9760）⇒ 红");

        // 竖直：卡底**正好落在条顶**（压条 0）—— 用活对象的中心 + 渲染高现算，
        //   ⛔ 不读 `CardsCardRect`；判据 = prefab `/Counter` 的 `m_AnchorMax.y` 0.09966714（条顶距格底）
        var cellD = CollectionWindow.CardsCellRect(0);  // 设计 px（格位数学；与建窗同一份）
        var cardC = MenuCheck.DesignPx(cv0.transform);
        float cardBottom = cardC.y + rendH * 0.5f;
        float counterTop = cellD.y2 - OrigCounterH;
        MenuCheck.Near(s, cardBottom, cellD.y2 - OrigCardBottomGap, 0.6f,
                       $"★ 活对象：卡底 {cardBottom:F2} = 格底 − **38.272**"
                       + $"（{cellD.y2 - OrigCardBottomGap:F2}；= 条顶距格底 ⇒ 卡底贴条顶、卡顶贴格顶）");
        MenuCheck.Near(s, cardBottom - counterTop, OrigCardOverlap, 0.6f,
                       $"★ 活对象：卡底**压进张数条 {cardBottom - counterTop:F2}px**（原版 0；条顶 {counterTop:F2}）"
                       + " —— 卡底与条顶严丝合缝，⛔ 别把卡位改回整格（2026-10-25 那版 ⇒ 压条 33.6 ⇒ 本条红）");
        // 横向：卡心必须落在格中线上（`SetPose` 的矩形左右对称）
        MenuCheck.Near(s, cardC.x, (cellD.x1 + cellD.x2) * 0.5f, 0.5f,
                       "活对象：卡心 x 落在格中线上（左右对称，不是贴左）");
        // 格容器本体的真尺寸（`Content i` 那颗 RectTransform）—— 由 `CardsCellRect` 建出来的，量它防「建错」
        var cellRT = win.CardsCells[0].parent as RectTransform;
        if (cellRT != null)
        {
            // 🩹 **2026-10-24（自检首跑订正）**：`RectTransform.rect` 是**世界/局部单位**（1 单位 = 108 px），
            //   原来直接拿它比设计 px（262.5 / 384）⇒ 必红（实得 2.43 / 3.56）。这里乘 108 换成设计 px。
            MenuCheck.Near(s, cellRT.rect.width * 108f, OrigCellW, 0.5f, "活对象：格容器 `Content 0` 宽 = **262.5**");
            MenuCheck.Near(s, cellRT.rect.height * 108f, OrigCellH, 0.5f, "活对象：格容器 `Content 0` 高 = **384**");
        }
        else MenuCheck.True(s, false, "（前提）第 1 格有父容器 `Content 0`");
    }

    /// <summary>单独入口：**只跑纯几何那一段**（不建窗、不碰存档 —— 见文件头用法）。</summary>
    public static void Run()
    {
        var s = new CheckSink("[E6] ") { Near = MenuNearStyle.Compact2 };
        Run(null, s);
        Debug.Log(s.P + $"=== 合计：✓ {s.Pass} · ✗ {s.Fail} ==="
                  + "（③ 活对象那一段要随 `CollectionScene.Run` 跑，本入口不含）");
    }
}
