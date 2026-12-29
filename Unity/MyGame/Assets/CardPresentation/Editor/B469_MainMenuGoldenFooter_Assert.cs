// B469_MainMenuGoldenFooter_Assert.cs — 会话469 f5「主菜单 golden 卡底部日期行排版」的**静态算术断言**（只读常量，不建场景/不跑 TMP）。
//
// 入口（主对话可选实跑）：Unity.exe -batchmode -quit -projectPath d:/4/Unity/MyGame
//        -executeMethod B469_MainMenuGoldenFooter_Assert.Run -logFile <日志>   → 日志筛 `[B469-FOOTER]`。
//   本子代理只做过 Roslyn typecheck；运行期实读（RenderedRect / FontPxNow）仍以 `MainMenuScene.Run` 的 `[Menu][f5diag]` 为准。
//
// 被测：
//   A `MainMenuRuntime.GoldenFooter*` 常量 = 原版 `Base Game Mode Container 1x1` prefab 实读
//     （d:/2/新解包资源/assets_full/bundle_menus_assets_all：
//       RectTransform_-3927861125241814979 = TextDarkening；-233030006074228675 = Timer With Time Description；
//       -7078062453579104195 = Timer Description（EverguildTextMeshPro）；4971252344032673853 = Timer Text（TextMeshProUGUI））。
//   B 七张 golden 卡的版式矩形套上这些常量后：前缀/日期与标题、暗带的关系；以及**旧码日期框底**的真越界负例。
//   C 为什么必须开 autosize：`[Menu][f5diag]` 修复前实测的 TMP 行盒（Prefix 55.54 高 / Date 51.73 高 · 263.25 宽）对原版框/暗带的算术。
//
// 改坏法（应当红）：
//   · 把 GoldenFooterDateH 改成 0，或把日期框底写回 `rowTop + dateH` ⇒ B 组「日期框底 ≤ 暗带底」红（旧码实测越界 1.385px）。
//   · 把 GoldenFooterDateTopDy 改成 −3.0（把日期框顶压进标题）⇒ B 组「日期框顶 > 标题框底」红。
//   · 把 descFs/dateFs 或 auto 区间改回「不缩」的假值（如 dateMinPx=40）⇒ A 组范围/ C 组「标称行盒必须被夹进框」的推导失配（C 用记录值不读产品常量，A 钉产品常量=原版）。
//   · 本文件只证明静态几何/算术；「产品真的调用了 autosize」由 MainMenuScene f5 的运行期 `fit: prefixFontPx≈31.5` 证明。

using System;
using CardPresentation;
using UnityEngine;

public static class B469_MainMenuGoldenFooter_Assert
{
    const string P = "[B469-FOOTER] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    static void Check(bool ok, string what)
    {
        if (ok) { Pass++; Debug.Log(P + "PASS " + what); }
        else { Fail++; Debug.LogError(P + "FAIL " + what); }
    }

    static bool Near(float a, float b, float tol = 0.011f) { return Mathf.Abs(a - b) <= tol; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话469 f5 · 主菜单 golden 卡底部日期行：原版 prefab 常量 + 七卡静态几何 + 旧码越界负例 ===");
        try
        {
            SectionA();
            SectionB();
            SectionC();
        }
        catch (Exception e)
        {
            Fail++;
            Debug.LogError(P + "FAIL 异常：" + e);
        }
        Debug.Log(P + "=== B469_FOOTER 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    // ---------------- A：产品常量 = 原版 prefab 实读 ----------------
    static void SectionA()
    {
        const float H = MainMenuRuntime.GoldenFooterBandH;
        const float BI = MainMenuRuntime.GoldenFooterBandBottomInset;
        const float RO = MainMenuRuntime.GoldenFooterRowTopOffset;
        const float RH = MainMenuRuntime.GoldenFooterRowH;
        const float DW = MainMenuRuntime.GoldenFooterDescWMax;
        const float CW = MainMenuRuntime.GoldenFooterClockW;
        const float TW = MainMenuRuntime.GoldenFooterDateW;
        const float DY = MainMenuRuntime.GoldenFooterDateTopDy;
        const float DH = MainMenuRuntime.GoldenFooterDateH;
        const float dfs = MainMenuRuntime.GoldenFooterDescFs, dmin = MainMenuRuntime.GoldenFooterDescMinPx, dmax = MainMenuRuntime.GoldenFooterDescMaxPx, dbase = MainMenuRuntime.GoldenFooterDescBasePx;
        const float tfs = MainMenuRuntime.GoldenFooterDateFs, tmin = MainMenuRuntime.GoldenFooterDateMinPx, tmax = MainMenuRuntime.GoldenFooterDateMaxPx, tbase = MainMenuRuntime.GoldenFooterDateBasePx;

        Check(Near(H, 105.8657f), "A1 暗带高 = 原版 TextDarkening m_SizeDelta.y 105.8657（实值 " + H + "）");
        Check(Near(BI, 2.6f), "A2 暗带底距卡底 = 2.6（原版贴底；实值 " + BI + "）");
        Check(Near(RO, 61.73f), "A3 倒计时行顶 = 暗带顶 + 61.73（原版 Timer With Time Description：dump 367.33 − 305.60；实值 " + RO + "）");
        Check(Near(RH, 40.729f), "A4 行框高 = 原版 Timer Description m_SizeDelta.y 40.729（实值 " + RH + "）");
        Check(Near(CW, 40.7607f), "A5 时钟框宽 = 原版 Clock Icon m_SizeDelta.x 40.7607（实值 " + CW + "）");
        Check(Near(TW, 198.9886f), "A6 日期框宽 = 原版 Timer Text m_SizeDelta.x 198.9886（实值 " + TW + "）");
        Check(Near(DY, -2.40f, 0.011f), "A7 日期框顶 = 行顶 − 2.40（原版 Timer Text 741.83 − 行顶 744.22 = −2.39，取 0.01 精度；实值 " + DY + "）");
        Check(Near(DH, 45.5207f), "A8 日期框高 = 原版 Timer Text m_SizeDelta.y 45.5207（实值 " + DH + "）");
        Check(Near(DW + CW + TW, 424.7056f, 0.02f), "A9 三段宽首尾相接 = 原版 Timer With Time Description 行宽 424.7056（" + (DW + CW + TW).ToString("F4") + "）");
        Check(DW < 291.22f, "A10 前缀宽上限 184.9563 在原版 ContentSizeFitterMinMax.widthMax 291.22 之内");

        Check(Near(dfs, 42.95f) && Near(dmin, 18f) && Near(dmax, 44f) && Near(dbase, 45f),
              "A11 前缀 TMP 档 = 原版 EverguildTextMeshPro：m_fontSize 42.95 · auto[18~44] · base45（实值 " + dfs + " [" + dmin + "~" + dmax + "] base" + dbase + "）");
        Check(Near(tfs, 40f) && Near(tmin, 10f) && Near(tmax, 40f) && Near(tbase, 30f),
              "A12 日期 TMP 档 = 原版 TextMeshProUGUI：m_fontSize 40 · auto[10~40] · base30（实值 " + tfs + " [" + tmin + "~" + tmax + "] base" + tbase + "）");
        Check(dmin < dmax && dfs > dmin && dfs <= dmax && dbase > dmax && Mathf.Abs(dbase - dmax) < 1.01f,
              "A13 前缀 autosize 有真实收缩区间（min<max · 标称在区间内 · base45 被钳到上限44 ⇒ 二分起点=44）");
        Check(tmin < tmax && tfs > tmin && tfs <= tmax && tbase > tmin && tbase < tmax,
              "A14 日期 autosize 有真实收缩区间（min<max · 标称=上限40 · base30 在区间内）");
    }

    // ---------------- B：七卡静态几何（原版标题 3.41 / 55.708 也按 prefab 字面量硬写，不读产品常量）----------------
    static void SectionB()
    {
        const float RO = MainMenuRuntime.GoldenFooterRowTopOffset;
        const float RH = MainMenuRuntime.GoldenFooterRowH;
        const float DW = MainMenuRuntime.GoldenFooterDescWMax;
        const float CW = MainMenuRuntime.GoldenFooterClockW;
        const float TW = MainMenuRuntime.GoldenFooterDateW;
        const float DY = MainMenuRuntime.GoldenFooterDateTopDy;
        const float DH = MainMenuRuntime.GoldenFooterDateH;
        const float BI = MainMenuRuntime.GoldenFooterBandBottomInset;
        const float H = MainMenuRuntime.GoldenFooterBandH;
        const float titleTopDy = 3.41f, titleH = 55.708f;      // 原版 VLG 实读：Event Title 顶 = 暗带顶+3.41 · 高 55.708

        Check(MainMenuRuntime.GoldenCardCountForTest == MainMenuRuntime.GoldenCardCount && MainMenuRuntime.GoldenCardCount == 7,
              "B0 七张 golden 卡在册（" + MainMenuRuntime.GoldenCardCountForTest + "）");
        for (int i = 0; i < MainMenuRuntime.GoldenCardCount; i++)
        {
            var r = MainMenuRuntime.GoldenCardRect(i);
            string who = "B[" + i + "]" + MainMenuRuntime.GoldenCardKindForTest(i) + " ";
            Check(r.W > 1f && r.H > 1f, who + "版式矩形有效（" + r.x1.ToString("F1") + "," + r.y1.ToString("F1") + " → " + r.x2.ToString("F1") + "," + r.y2.ToString("F1") + "）");
            float by2 = r.y2 - BI;
            float by1 = by2 - H;
            float titleTop = by1 + titleTopDy, titleBottom = titleTop + titleH;
            float rowTop = by1 + RO;
            float prefixBottom = rowTop + RH;
            float dateTop = rowTop + DY, dateBottom = dateTop + DH;
            float oldDateBottom = rowTop + DH;                  // 🔴 旧码 dateR.y2 = rowTop + 45.5207（把框高又加在行顶上）= 该式

            Check(rowTop > titleBottom + 1.5f, who + "前缀框顶 = rowTop=" + rowTop.ToString("F2") + " 在标题框底 " + titleBottom.ToString("F2") + " 下方 >1.5px（暗带 VLG 原版间距 2.61）");
            Check(prefixBottom < by2, who + "前缀框底 " + prefixBottom.ToString("F2") + " < 暗带底 " + by2.ToString("F2") + "（余 " + (by2 - prefixBottom).ToString("F2") + "px）");
            Check(dateTop > titleBottom, who + "日期框顶 " + dateTop.ToString("F2") + " > 标题框底 " + titleBottom.ToString("F2") + "（原版两框间距 0.212px ⇒ 不压标题）");
            Check(dateTop < by2 && dateBottom < by2, who + "日期框 [top " + dateTop.ToString("F2") + " .. bottom " + dateBottom.ToString("F2") + "] 整框在暗带底 " + by2.ToString("F2") + " 之内（余 " + (by2 - dateBottom).ToString("F2") + "px）");
            Check(dateBottom > prefixBottom - 0.01f && dateTop <= rowTop - 2.0f, who + "日期框比行框上下各外扩（原版 Timer Text 高 45.5207 > 行高 40.729 · 顶在行顶上方 2.4）");
            Check(oldDateBottom > by2 + 1.0f, who + "★负例：旧码日期框底 rowTop+45.5207 = " + oldDateBottom.ToString("F2") + " 越出暗带底 " + by2.ToString("F2") + " 共 " + (oldDateBottom - by2).ToString("F2") + "px（>1.0 ⇒ 旧式必被本条拦红）");

            // 横向最坏情形：descW 取上限 DW（实测中文≈158.4 / 英文 clamped ≤DW）⇒ 日期整框仍应在暗带右缘之内。
            float tx0 = r.x1 + 13f;
            float dateRightWorst = tx0 + DW + CW + TW;
            float bandRight = r.x2 - 2.0f;
            float bandLeft = r.x1 + 2.0f;
            Check(tx0 > bandLeft, who + "前缀框左 tx0=" + tx0.ToString("F2") + " > 暗带左 " + bandLeft.ToString("F2"));
            Check(dateRightWorst < bandRight, who + "★最坏宽度：descW=上限 " + DW.ToString("F2") + " ⇒ 日期框右 " + dateRightWorst.ToString("F2") + " < 暗带右 " + bandRight.ToString("F2") + "（余 " + (bandRight - dateRightWorst).ToString("F1") + "px）");
            float expDescW = 158.40f;                            // 见报告：中文 natW154.62 × 44/42.95（标称→autosize 起点）；只做预告读数，非产品自证
            float timerX1 = tx0 + expDescW + CW;
            Check(timerX1 + TW < bandRight, who + "中文实测推演：descW≈" + expDescW.ToString("F2") + " ⇒ 日期框右上限 " + (timerX1 + TW).ToString("F2") + " < 暗带右 " + bandRight.ToString("F2"));
        }
    }

    // ---------------- C：为什么必须接回原版 autosize（数字 = 修复前 Player/Editor 实测 `[Menu][f5diag]`）----------------
    static void SectionC()
    {
        // 实测（会话469 r2 日志，Tutorial 1×1 col4 row1；设计 px）
        const float bandTop = 923.13f, bandBottom = 1029.00f, bandRight = 2958.00f;
        const float titleBottom = 981.98f, titleTop = 926.81f;
        const float prefixTop = 977.46f, prefixBottom = 1033.00f;
        const float dateTop = 980.56f, dateBottom = 1032.29f, dateRight = 2896.63f;
        const float rowTop = 984.8643f, rowH = 40.729f, dateH = 45.5207f, dateW = 198.9886f;
        // 行/日期节点中心（Label.Create 放在框心；AlignLeft 只改 x）——实测 (top+bottom)/2 与算出的框心逐位吻合：
        float prefixCenter = (977.46f + 1033.00f) * 0.5f;      // 1005.23
        float dateCenterOld = (980.56f + 1032.29f) * 0.5f;     // 1006.425 = 旧框心 rowTop+45.5207/2
        float rowCenter = rowTop + rowH * 0.5f;                // 1005.2288
        float dateCenterNew = (rowTop + MainMenuRuntime.GoldenFooterDateTopDy) + MainMenuRuntime.GoldenFooterDateH * 0.5f;

        Check(Mathf.Abs(prefixCenter - rowCenter) < 0.01f, "C1 前缀节点中心 " + prefixCenter.ToString("F3") + " = 原版行框心 " + rowCenter.ToString("F3") + "（AlignLeft 只改 x；纵向没放低）");
        Check(Mathf.Abs(dateCenterOld - (rowTop + (45.5207f - 2.40f) * 0.5f)) < 0.01f, "C2 旧日期节点中心 " + dateCenterOld.ToString("F3") + " = rowTop+(45.5207−2.40)/2 = rowTop+21.56035（旧框 [rowTop−2.40 .. rowTop+45.5207] 的框心；比 prefab 框心低 1.196px）");
        Check(Mathf.Abs(dateCenterNew - (dateCenterOld - 1.2f)) < 0.011f, "C3 新日期节点中心 " + dateCenterNew.ToString("F4") + " 比旧值上移 1.2px（rowTop−2.40+45.5207/2 = rowTop+20.36035）");

        float nomPrefixH = prefixBottom - prefixTop;           // 55.54
        float nomDateH = dateBottom - dateTop;                 // 51.73
        float nomDateW = dateRight - 2633.38f;                 // 263.25（旧布局 timerX1=tx0+154.62+40.7607=2633.3807）
        Check(Near(nomPrefixH, 55.54f, 0.02f) && Near(nomDateH, 51.73f, 0.02f) && Near(nomDateW, 263.25f, 0.02f),
              "C4 修复前 TMP 行盒实读：前缀高 " + nomPrefixH.ToString("F2") + " · 日期高 " + nomDateH.ToString("F2") + " · 宽 " + nomDateW.ToString("F2") + "（Noto 中日韩行盒 ≈1.2933×字号：55.54/42.95=1.2931 · 51.73/40=1.2933）");
        Check(nomPrefixH > rowH + 10f, "C5 前缀在标称 fs42.95 下行盒 " + nomPrefixH.ToString("F2") + " 比原版行框高 " + rowH.ToString("F2") + " 多 " + (nomPrefixH - rowH).ToString("F2") + "px ⇒ 原版 TMP autosize 必缩（高度受限）");
        Check(nomDateH > dateH && nomDateW > dateW, "C6 日期在标称 fs40 下行盒高 " + nomDateH.ToString("F2") + ">" + dateH.ToString("F2") + " 且宽 " + nomDateW.ToString("F2") + ">" + dateW.ToString("F2") + " ⇒ 原版 TMP autosize 必缩（宽/高双超）");

        // 修复前为何红（真实越界负例；门槛取自 f5：prefixTop > titleBottom−0.5 且 > bandTop+52 · dateBottom ≤ bandBottom+1.5）
        Check(!(prefixTop > titleBottom - 0.5f), "C7 ★修复前红①：前缀行盒顶 " + prefixTop.ToString("F2") + " 未超过门槛 " + (titleBottom - 0.5f).ToString("F2") + "（差 " + ((titleBottom - 0.5f) - prefixTop).ToString("F2") + "px）");
        Check(!(prefixBottom <= bandBottom + 1.5f), "C8 ★修复前红②：前缀行盒底 " + prefixBottom.ToString("F2") + " 超过暗带底+1.5=" + (bandBottom + 1.5f).ToString("F2") + "（差 " + (prefixBottom - bandBottom - 1.5f).ToString("F2") + "px）");
        Check(!(dateBottom <= bandBottom + 1.5f), "C9 ★修复前红③：日期行盒底 " + dateBottom.ToString("F2") + " 超过暗带底+1.5=" + (bandBottom + 1.5f).ToString("F2") + "（差 " + (dateBottom - bandBottom - 1.5f).ToString("F2") + "px）");

        // 只把框底上移 1.2 不够：日期行盒仍会比门槛低 0.59px ⇒ 证明两条都要做（几何 + autosize）。
        float dateBottomShiftOnly = (dateBottom - dateTop) + (dateCenterNew - nomDateH * 0.5f);
        Check(dateBottomShiftOnly > bandBottom + 1.5f, "C10 ★负例：只改框底不缩字号 ⇒ 日期行盒底 " + dateBottomShiftOnly.ToString("F2") + " 仍 > 门槛 " + (bandBottom + 1.5f).ToString("F2") + "（差 " + (dateBottomShiftOnly - bandBottom - 1.5f).ToString("F2") + "px）⇒ 必须接 autosize");

        // autosize 生效上界（TMP 收敛后行盒 ≤ 自身框）：
        float prefixTopFit = rowCenter - rowH * 0.5f;          // = rowTop
        float prefixBottomFit = rowCenter + rowH * 0.5f;       // = rowTop+rowH
        float dateTopFit = dateCenterNew - dateH * 0.5f;       // = rowTop−2.4
        float dateBottomFit = dateCenterNew + dateH * 0.5f;    // = rowTop+43.1207
        float dateRightFit = 2637.1607f + dateW;               // 新 timerX1（tx0+158.40+40.7607=2637.1607）+ 框宽上限
        Check(prefixTopFit > titleBottom - 0.5f && prefixTopFit > bandTop + 52f && prefixBottomFit <= bandBottom + 1.5f,
              "C11 前缀 autosize 后（行盒 ≤ 框 40.729）：顶 " + prefixTopFit.ToString("F2") + " / 底 " + prefixBottomFit.ToString("F2") + " ⇒ 满足 f5 门槛（顶 >" + Mathf.Max(titleBottom - 0.5f, bandTop + 52f).ToString("F2") + "，底 ≤" + (bandBottom + 1.5f).ToString("F2") + "）");
        Check(dateTopFit > bandTop && dateBottomFit <= bandBottom + 1.5f && dateRightFit <= bandRight + 0.5f,
              "C12 日期 autosize 后（行盒 ≤ 框 198.9886×45.5207）：top " + dateTopFit.ToString("F2") + " · bottom " + dateBottomFit.ToString("F2") + " ≤" + (bandBottom + 1.5f).ToString("F2") + " · right≤" + dateRightFit.ToString("F2") + " ≤" + (bandRight + 0.5f).ToString("F2") + " ⇒ 满足 f5 门槛");
        Check(prefixTopFit > bandTop && dateTopFit >= titleBottom - 0.5f, "C13 autosize 后两框顶都在标题渲染底 " + titleBottom.ToString("F2") + " 之下（前缀 " + prefixTopFit.ToString("F2") + " · 日期 " + dateTopFit.ToString("F2") + "），不压标题");
    }
}
