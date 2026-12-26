// ProfileRankLayout.cs — 个人资料页两张排名卡（`Current Rank` / `Highest Rank`）的**原版 uGUI 运行期布局**等价计算。
//
// 出处（只读静态取证，代码不引用取证文件）：
//   资料/完全复刻/取证/会话440/D4_p2/原版P2静态取证.md §A（A.1.2 RankingDisplay.Initialize · A.1.3 DivisionImageDisplay ·
//   A.2 prefab 字段 · A.3 uGUI 公式与运行值 · A.5 建议改法）；d:/2/tools/decomp_full/RankingDisplay__Initialize.c；
//   d:/2/tools/assetripper_out/ExportedProject/Assets/Player Profile Window.prefab；
//   Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/UI/Core/Layout/{HorizontalOrVerticalLayoutGroup,LayoutGroup}.cs。
//
// 为什么要有这一份：原版 DivisionImageDisplay.Initialize **只 set_sprite**，徽章/文字/footer 的最终几何全部由
//   Content 上的 VerticalLayoutGroup 在运行期压缩出来（childControlWidth=0 / childControlHeight=1 / forceExpand=0 /
//   spacing=0 / UpperCenter）。复刻这套界面没有 uGUI 运行时（MenuDraw 自绘 + RectTransform 只当矩形用），
//   所以这里把同一套公式逐句算成设计像素矩形，再由 ProfileTab 按结果建节点。⛔ 不要再回到「作者态坐标 + 自定比例」。
//
// 原版链条速记：
//   · DivisionImage 的 Image：sprite 512×512、PPU=50 ⇒ preferredHeight = 512/(50/100) = 1024；min=0、flex=0。
//   · 外层 Content：size=Content.rect.height；t=clamp01((size−Σmin)/(Σpref−Σmin))；子件高=Lerp(min,pref,t)。
//     若 size>Σpref 且 Σflex>0，多出的余量按 flexible 分（Highest 的 `Legendarey Counter` flex=1）。
//   · 宽度不被控制：子件保持 prefab 宽，水平居中于 Content（UpperCenter）。
//   · localScale 不进布局：Current 1.25 / Highest 1.2 只在绘制时绕 pivot(.5,.5) 放大；Image preserveAspect
//     ⇒ 局部绘方图 = min(390.9218, H)，再乘 scale。
//   · footer 自己也是 VLG（Current UpperCenter spacing11.2；Highest MiddleCenter spacing−3.4；controlW/H=0）
//     ⇒ 只摆 active 子件，不改它们的高。MainRating 是 footer 里唯一 active 的子件。
//   · MainRating 是 HLG（MiddleCenter / forceExpand W,H / controlW=1 / controlH=0）：
//     非传奇 Current 只有 Mission Milestones Progress active（被拉到 MainRating 全宽），Global Rating OFF；
//     传奇支 Current/Highest 只有 Global Rating active（拉到 MainRating 全宽），封印 OFF。
//   · Mission Milestones Progress 的 `steps` 是 HLG（MiddleCenter / controlW=1 / forceExpand=0）：
//     每颗 RankedSealStep preW=100、min=0、flex=0；size≥Σpref ⇒ 以 pref 宽居中，否则按 t 压窄。
//     ⚠️ 颗数 = 原版远端 TotalSeals（拿不到）⇒ 复刻沿用 `MainMenuRuntime.RankedSealFallbackCount`（🔶 演示颗数）。
//
// 改坏法（自动化断言点，见 Editor/D4ProfileFixes_Assert.cs 与 ProfileRankAssertE10.cs）：
//   · 把 Compute 里的 DivisionImage pref 1024 改回 0 / 把 Lerp 改回 min ⇒ 徽章变回旧 306.186²/258.768² 或高度 0。
//   · 把 DrawnSide 改回 卡宽×0.72 ⇒ Current 306.186（应 347.958）、Highest 传奇 258.768（应 249.536）。
//   · 把 Counter 的 flex 去掉 ⇒ 提高 ContentH 时 Counter 不再吃到余量；把 spacing 22.3 写错 ⇒ Highest 底越界。
//   · 把 Current footer min 60.3253 写回 0 ⇒ footer 底越卡底（旧 180 高）。把 Highest footer min 传奇 43.1 写回 0 ⇒ 徽章/点数字叠。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>两张排名卡运行期布局的纯数据快照（设计像素 · 左上原点 y 向下）。全部字段来自 prefab 序列化值 + uGUI 公式。</summary>
    public struct ProfileRankLayout
    {
        public bool IsCurrent, IsLegendary;
        public float ContentLeft, ContentTop, ContentRight, ContentBottom, ContentW, ContentH, ContentCenterX;
        public float SumMin, SumPref, SumFlex, T, FlexibleShare;

        // ---- Content 直接子件（运行后矩形）----
        public float TitleTop, TitleH;
        public float RankBgTop, RankBgH;
        /// <summary>Current 的占位 spacing 在 DivisionImage **之前**（10 高）；Highest 的在末尾（22.3 高）。</summary>
        public float SpacingTop, SpacingH;
        public float DivTop, DivH;
        public float DivNodeLeft, DivNodeRight;
        public float DivScale, DrawnSide, DrawnLeft, DrawnTop, DrawnRight, DrawnBottom, DivCenterX, DivCenterY;
        public float FooterLeft, FooterTop, FooterRight, FooterH;
        public float LegendTitleTop, LegendTitleH, LegendTitleW;
        public float CounterLeft, CounterTop, CounterRight, CounterH;
        public float CounterRatingLeft, CounterRatingTop, CounterRatingW, CounterRatingH;
        public float CounterIconLeft, CounterIconTop, CounterIconW, CounterIconH;

        // ---- footer / MainRating（两卡是否显示由 RankingDisplay.Initialize 的分支决定）----
        /// <summary>MainRating：Current 两分支都 ON；Highest 只有传奇支 ON。</summary>
        public bool MainRatingOn;
        /// <summary>Mission Milestones Progress：只有「V2 非传奇 + displaySeals≠0」⇒ 仅非传奇 Current。</summary>
        public bool SealsOn;
        /// <summary>Global Rating（在 MainRating 下）：只有传奇支 ON。</summary>
        public bool GlobalRatingOn;
        public float MainRatingLeft, MainRatingTop, MainRatingW, MainRatingH, MainRatingRight;

        // ---- MainRating 内部的 Mission Milestones（Current 模板；Highest 的 MS 永远 OFF，仅建结构）----
        public float MsLeft, MsTop, MsRight, MsBottom;
        public float StepsLeft, StepsTop, StepsRight, StepsBottom;
        /// <summary>复刻演示颗数（🔶 非原版数据；原版 = 远端 TotalSeals）。</summary>
        public int SealCount;
        public float[] SealLeft, SealRight, SealTop, SealBottom;                 // RankedSealStep 布局框（未乘 localScale）
        public float[] SealDrawLeft, SealDrawRight, SealDrawTop, SealDrawBottom; // 子件 Empty/Fill 实绘框（× localScale 1.3）

        // ---- MainRating 内部的 Global Rating（传奇支可见）----
        public float GlobalLeft, GlobalTop, GlobalRight, GlobalBottom, GlobalW, GlobalH;
        public float GlobalIconW, GlobalIconH, GlobalIconLeft, GlobalIconTop, GlobalIconRight, GlobalIconBottom;
        public float GlobalValueLeft, GlobalValueRight;

        /// <summary>`RankedDivisionV2.IsLegendary=true` 的段位号：原版 7 = `07-Legend`（1..6 为非传奇）。</summary>
        public static bool IsLegendaryDivision(int divisionNumber) { return divisionNumber >= 7; }

        /// <summary>Current Rank（Content 高 489.4792 · 本地图 1.25）。<paramref name="contentHeightOverride"/> 只给公式/夹具测试改高用，生产传 null。</summary>
        public static ProfileRankLayout ComputeCurrent(bool legendary, float? contentHeightOverride = null)
        { return Compute(true, legendary, contentHeightOverride); }

        /// <summary>Highest Rank（Content 高 466.2119 · 本地图 1.2）。<paramref name="contentHeightOverride"/> 同上。</summary>
        public static ProfileRankLayout ComputeHighest(bool legendary, float? contentHeightOverride = null)
        { return Compute(false, legendary, contentHeightOverride); }

        // prefab 序列化真值（Player Profile Window.prefab）
        const float CrL = 375.74f, CrT = 339.65f, CrW = 372.6028f, CrH = 489.4792f;
        const float HrL = 798.26f, HrT = 340.49f, HrW = 315.1429f, HrH = 466.2119f;
        const float DivW = 390.9218f, DivPrefH = 1024f;
        const float CrScale = 1.25f, HrScale = 1.2f;
        const float FooterW = 410f;
        const float CrFooterPref = 180f, HrFooterPref = 140.9f;
        const float CrFooterMin = 60.3253f;   // Current footer/MainRating sizeDelta.y（active ⇒ footer VLG min）
        const float HrFooterMin = 43.1f;      // Highest footer/MainRating sizeDelta.y（传奇支 active）
        const float MrW = 386.3734f;
        const float MsH = 86.5143f;           // Current Mission Milestones Progress sizeDelta.y
        const float SealPrefW = 100f, SealH = 60.325f, SealScale = 1.3f;
        const float LegendTitlePref = 34.26f, LegendTitleMin = 30f;
        const float CounterPref = 64f, CounterMin = 36.2908f;   // Counter：Image prefH=64（40K_main_rank_display 64 高/PPU1）、HLG min=Rating Text 36.2908
        const float CounterW = 332.805f, RatingW = 330.6681f, RatingH = 36.2908f;
        const float RatingIconW = 60f, RatingIconH = 45f, RatingValuePrefW = 26.83f;
        const float RatingIconCenterFromTop = 18.1454f;          // Rating Text 内 Main Icon 中心（prefab anchored y）
        const float GlobalCurrentW = 386.3734f, GlobalCurrentH = 57.356f;
        const float GlobalHighestW = 386.3734f, GlobalHighestH = 34.4f;
        const float GlobalIconHCurrent = 57.356f, GlobalIconHHighest = 45f;
        const float GlobalContentW = 60f + 33.53f;               // 两卡作者态：Main Icon 60 + 值 pref 33.53，HLG MiddleCenter

        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

        static ProfileRankLayout Compute(bool isCurrent, bool legendary, float? contentHeightOverride)
        {
            var L = new ProfileRankLayout();
            L.IsCurrent = isCurrent; L.IsLegendary = legendary;
            L.ContentLeft = isCurrent ? CrL : HrL;
            L.ContentTop = isCurrent ? CrT : HrT;
            L.ContentW = isCurrent ? CrW : HrW;
            L.ContentH = contentHeightOverride.HasValue ? contentHeightOverride.Value : (isCurrent ? CrH : HrH);
            L.ContentRight = L.ContentLeft + L.ContentW;
            L.ContentBottom = L.ContentTop + L.ContentH;
            L.ContentCenterX = L.ContentLeft + L.ContentW * 0.5f;

            // ---- RankingDisplay.Initialize 的分支（原版 :76-245，取证 A.1.2 表）----
            // V2 非传奇：MainRating = displaySeals≠0（Current 1 / Highest 0）；Global Rating 恒 OFF；封印=displaySeals≠0。
            // V2 传奇：MainRating 显式 ON；Global Rating ON；封印 OFF。两分支段位图 scale 都是各卡 prefab 值。
            L.MainRatingOn = legendary || isCurrent;       // Current displaySeals=1 两分支皆 ON；Highest 仅传奇 ON
            L.SealsOn = !legendary && isCurrent;           // displaySeals≠0 且非传奇 ⇒ 只有 Current
            L.GlobalRatingOn = legendary;

            // ---- 外层 Content VerticalLayoutGroup：收集 activeInHierarchy 的直接子件（Title/RankTitleBG/Timer(inactive 跳过)/…）----
            // 每项 min / pref / flex（取证 A.3.2 输入表；negative LayoutElement 值被忽略后回落 Image/TMP/LayoutGroup）。
            // 泛型累加：先求 Σmin/Σpref/Σflex 再 Lerp；与 HorizontalOrVerticalLayoutGroup.SetChildrenAlongAxis(1,true) 同形。
            float[] mn, pf, fl;
            if (isCurrent)
            {
                mn = new float[] { 48f, 60f, 10f, 0f, L.MainRatingOn ? CrFooterMin : 0f };
                pf = new float[] { 48.94f, 60f, 10f, DivPrefH, CrFooterPref };
                fl = new float[] { 0f, 0f, 0f, 0f, 0f };
            }
            else
            {
                mn = new float[] { 48f, 50f, 0f, L.MainRatingOn ? HrFooterMin : 0f, LegendTitleMin, CounterMin, 22.3f };
                pf = new float[] { 48.94f, 60f, DivPrefH, HrFooterPref, LegendTitlePref, CounterPref, 22.3f };
                fl = new float[] { 0f, 0f, 0f, 0f, 0f, 1f, 0f };
            }
            float sumMin = 0f, sumPref = 0f, sumFlex = 0f;
            for (int i = 0; i < mn.Length; i++) { sumMin += mn[i]; sumPref += pf[i]; sumFlex += fl[i]; }
            L.SumMin = sumMin; L.SumPref = sumPref; L.SumFlex = sumFlex;
            // UGUI：if (totalMin != totalPref) minMaxLerp = clamp01((size−totalMin)/(totalPref−totalMin)); else 0。
            float denom = sumPref - sumMin;
            L.T = Mathf.Abs(denom) > 1e-6f ? Mathf.Clamp01((L.ContentH - sumMin) / denom) : 0f;
            // 余量：surplus>0 且 Σflex>0 ⇒ 每单位 flexible 分到的像素（否则 0）。本处 flex 只有 Highest 的 Counter=1。
            float surplus = L.ContentH - sumPref;
            L.FlexibleShare = (surplus > 0f && sumFlex > 0f) ? surplus / sumFlex : 0f;

            float pos = L.ContentTop, h;
            // Title
            h = Lerp(mn[0], pf[0], L.T) + fl[0] * L.FlexibleShare; L.TitleTop = pos; L.TitleH = h; pos += h;
            // RankTitleBG
            h = Lerp(mn[1], pf[1], L.T) + fl[1] * L.FlexibleShare; L.RankBgTop = pos; L.RankBgH = h; pos += h;
            if (isCurrent)
            {
                // spacing(10) 在 DivisionImage 之前
                h = Lerp(mn[2], pf[2], L.T); L.SpacingTop = pos; L.SpacingH = h; pos += h;
                // DivisionImage：Image preferredHeight = 1024
                h = Lerp(mn[3], pf[3], L.T); L.DivTop = pos; L.DivH = h; pos += h;
                // footer
                h = Lerp(mn[4], pf[4], L.T); L.FooterTop = pos; L.FooterH = h; pos += h;
                L.DivScale = CrScale;
            }
            else
            {
                // DivisionImage
                h = Lerp(mn[2], pf[2], L.T); L.DivTop = pos; L.DivH = h; pos += h;
                // footer
                h = Lerp(mn[3], pf[3], L.T); L.FooterTop = pos; L.FooterH = h; pos += h;
                // legendary title
                h = Lerp(mn[4], pf[4], L.T); L.LegendTitleTop = pos; L.LegendTitleH = h; pos += h;
                // Legendarey Counter
                h = Lerp(mn[5], pf[5], L.T) + fl[5] * L.FlexibleShare; L.CounterTop = pos; L.CounterH = h; pos += h;
                // 末尾 spacing 22.3
                h = Lerp(mn[6], pf[6], L.T); L.SpacingTop = pos; L.SpacingH = h; pos += h;
                L.DivScale = HrScale;
            }

            // ---- DivisionImage：宽度保持 390.9218，水平居中；高度 = 运行 H；preserveAspect × localScale ----
            L.DivNodeLeft = L.ContentCenterX - DivW * 0.5f;
            L.DivNodeRight = L.ContentCenterX + DivW * 0.5f;
            float localSide = Mathf.Min(DivW, L.DivH);          // 本处 H<W；preserveAspect 内接方图
            L.DrawnSide = localSide * L.DivScale;
            L.DivCenterX = L.ContentCenterX;
            L.DivCenterY = L.DivTop + L.DivH * 0.5f;
            L.DrawnLeft = L.DivCenterX - L.DrawnSide * 0.5f; L.DrawnRight = L.DivCenterX + L.DrawnSide * 0.5f;
            L.DrawnTop = L.DivCenterY - L.DrawnSide * 0.5f; L.DrawnBottom = L.DivCenterY + L.DrawnSide * 0.5f;

            // ---- footer（宽 410，水平居中于 Content）与它的 VLG ----
            L.FooterLeft = L.ContentCenterX - FooterW * 0.5f;
            L.FooterRight = L.ContentCenterX + FooterW * 0.5f;
            L.MainRatingW = MrW;
            L.MainRatingLeft = L.ContentCenterX - MrW * 0.5f;
            L.MainRatingRight = L.MainRatingLeft + MrW;
            L.MainRatingH = isCurrent ? CrFooterMin : HrFooterMin;
            if (isCurrent)
            {
                // Current footer VLG：UpperCenter / spacing11.2 / controlW,H=0。唯一 active 子件 MainRating 顶对齐 footer 顶。
                L.MainRatingTop = L.FooterTop;
            }
            else if (L.MainRatingOn)
            {
                // Highest footer VLG：MiddleCenter / spacing−3.4 / controlW,H=0。surplus>0 且无 flexible ⇒
                // pos = GetStartOffset(1,totalPref)=padding.top+(footerH−totalPref)×0.5；单子件 spacing 不参与。
                L.MainRatingTop = L.FooterTop + (L.FooterH - L.MainRatingH) * 0.5f;
            }
            else
            {
                // 非传奇 Highest：MainRating 整块 OFF（footer 仍 active、被外层压到 32.62 但无可见内容）。占位框只给未激活节点用。
                L.MainRatingTop = L.FooterTop;
            }

            if (isCurrent)
            {
                // ---- Mission Milestones Progress：MainRating 的 HLG（controlW=1 / controlH=0 / forceExpand W,H=1 / MiddleCenter）。
                // 非传奇 Current 只此一件 active ⇒ 横向被撑满 MainRating；高仍取自身 sizeDelta.y=86.5143，纵向居中（可溢上下）。
                L.MsLeft = L.MainRatingLeft; L.MsRight = L.MainRatingRight;
                L.MsTop = L.MainRatingTop + (L.MainRatingH - MsH) * 0.5f; L.MsBottom = L.MsTop + MsH;
                // steps：stretch 锚铺满 Mission Milestones Progress。
                L.StepsLeft = L.MsLeft; L.StepsRight = L.MsRight; L.StepsTop = L.MsTop; L.StepsBottom = L.MsBottom;
                int n = MainMenuRuntime.RankedSealFallbackCount;   // 🔶 演示颗数（非原版 TotalSeals 真值）
                L.SealCount = n;
                L.SealLeft = new float[n]; L.SealRight = new float[n]; L.SealTop = new float[n]; L.SealBottom = new float[n];
                L.SealDrawLeft = new float[n]; L.SealDrawRight = new float[n]; L.SealDrawTop = new float[n]; L.SealDrawBottom = new float[n];
                if (n > 0)
                {
                    // steps HLG：controlW=1 / controlH=0 / forceExpand=0 / MiddleCenter / spacing0。
                    // 每颗：minW=0（LayoutElement.minWidth=−1 忽略→Image 0）、prefW=100、flex=0。
                    float size = L.StepsRight - L.StepsLeft, totalPref = SealPrefW * n;
                    float start, w;
                    if (size >= totalPref) { start = (size - totalPref) * 0.5f; w = SealPrefW; }   // surplus>0、Σflex=0 ⇒ 居中于 pref 宽
                    // t=clamp01(size/Σpref)（UGUI minMaxLerp；min=0、pref=SealPrefW）⇒ 每颗宽 = Lerp(0,100,t) = 100×t，**不是** size×t。
                    // 实例：4×(prefW100) 压进386.3734 ⇒ t=.9659335、每颗96.59335；旧错误写法 size×t=373.211 让4颗排到卡外（会话445 实跑抓获）。
                    else { start = 0f; w = SealPrefW * Mathf.Clamp01(size / totalPref); }
                    float top = L.StepsTop + (L.StepsBottom - L.StepsTop - SealH) * 0.5f;            // 纵轴 MiddleCenter，高不控
                    for (int i = 0; i < n; i++)
                    {
                        float left = L.StepsLeft + start + i * w;
                        L.SealLeft[i] = left; L.SealRight[i] = left + w; L.SealTop[i] = top; L.SealBottom[i] = top + SealH;
                        // 子件 Empty/Fill stretch 铺满 step 局部矩形、preserveAspect；RankedSealStep 自身 m_LocalScale=1.3
                        // ⇒ 实绘 = 布局框绕中心 ×1.3（preserveAspect 的方形内接留到 ImageQuad keepAspect 里做）。
                        float cx = left + w * 0.5f, cy = top + SealH * 0.5f, dw = w * SealScale, dh = SealH * SealScale;
                        L.SealDrawLeft[i] = cx - dw * 0.5f; L.SealDrawRight[i] = cx + dw * 0.5f;
                        L.SealDrawTop[i] = cy - dh * 0.5f; L.SealDrawBottom[i] = cy + dh * 0.5f;
                    }
                }
                // ---- Global Rating（非传奇 Current 被 RankingDisplay 关掉；传奇支 ON 且被 MainRating HLG 撑满宽）----
                L.GlobalW = GlobalCurrentW; L.GlobalH = GlobalCurrentH;
                L.GlobalLeft = L.MainRatingLeft; L.GlobalRight = L.GlobalLeft + L.GlobalW;
                L.GlobalTop = L.MainRatingTop + (L.MainRatingH - L.GlobalH) * 0.5f; L.GlobalBottom = L.GlobalTop + L.GlobalH;
                // 内部 HLG：controlW,H=1 / forceExpand=0 / MiddleCenter / spacing0。作者态已由它排好：
                // Main Icon 60×57.356 贴满高；Individual rating value prefW=33.53、prefH=37.9 垂直居中；内容总宽 93.53 居中。
                L.GlobalIconW = RatingIconW; L.GlobalIconH = GlobalIconHCurrent;
                L.GlobalIconLeft = L.GlobalLeft + (L.GlobalW - GlobalContentW) * 0.5f;
                L.GlobalIconRight = L.GlobalIconLeft + L.GlobalIconW;
                L.GlobalIconTop = L.GlobalTop + (L.GlobalH - L.GlobalIconH) * 0.5f; L.GlobalIconBottom = L.GlobalIconTop + L.GlobalIconH;
                L.GlobalValueLeft = L.GlobalIconRight; L.GlobalValueRight = L.GlobalRight;
            }
            else
            {
                // Highest 的 Mission Milestones Progress 在两分支都 OFF（作者态 actSelf=0；非传奇整块 MainRating 关）。
                // 仍按 MainRating 框给未激活节点一个稳定占位（不参与任何可见布局/断言数值）。
                L.MsLeft = L.MainRatingLeft; L.MsRight = L.MainRatingRight; L.MsTop = L.MainRatingTop; L.MsBottom = L.MainRatingTop + MsH;
                L.StepsLeft = L.MsLeft; L.StepsRight = L.MsRight; L.StepsTop = L.MsTop; L.StepsBottom = L.MsBottom;
                L.SealCount = 0; L.SealLeft = new float[0]; L.SealRight = new float[0]; L.SealTop = new float[0]; L.SealBottom = new float[0];
                L.SealDrawLeft = new float[0]; L.SealDrawRight = new float[0]; L.SealDrawTop = new float[0]; L.SealDrawBottom = new float[0];

                // ---- Global Rating（只有传奇支可见；非传奇 Highest 整块 MainRating OFF，下面为它若 ON 时的同构值）----
                L.GlobalW = GlobalHighestW; L.GlobalH = GlobalHighestH;
                L.GlobalLeft = L.MainRatingLeft; L.GlobalRight = L.GlobalLeft + L.GlobalW;
                L.GlobalTop = L.MainRatingTop + (L.MainRatingH - L.GlobalH) * 0.5f; L.GlobalBottom = L.GlobalTop + L.GlobalH;
                // 作者态（MainRating 在 prefab 里 active）：Main Icon 60×45 比父 34.4 高 ⇒ 居中溢出上下各5.3；值 33.53×34.4 贴满高。
                L.GlobalIconW = RatingIconW; L.GlobalIconH = GlobalIconHHighest;
                L.GlobalIconLeft = L.GlobalLeft + (L.GlobalW - GlobalContentW) * 0.5f;
                L.GlobalIconRight = L.GlobalIconLeft + L.GlobalIconW;
                L.GlobalIconTop = L.GlobalTop + (L.GlobalH - L.GlobalIconH) * 0.5f; L.GlobalIconBottom = L.GlobalIconTop + L.GlobalIconH;
                L.GlobalValueLeft = L.GlobalIconRight; L.GlobalValueRight = L.GlobalRight;
            }

            // ---- Highest：legendary title / Legendarey Counter / Rating Text（同一轮 pos 的下游，⛔ 不再钉作者态）----
            if (!isCurrent)
            {
                L.LegendTitleW = 274.2f;
                L.CounterLeft = L.ContentCenterX - CounterW * 0.5f; L.CounterRight = L.ContentCenterX + CounterW * 0.5f;
                L.CounterRatingW = RatingW; L.CounterRatingH = RatingH;
                L.CounterRatingLeft = L.ContentCenterX - RatingW * 0.5f;
                // Counter 的 HorizontalLayoutGroup：MiddleCenter / spacing0 / forceExpand W,H=1 / controlW,H=0。
                // 唯一可见子件 Rating Text（高36.2908）：纵轴 controlSize=false ⇒ offsetInCell=(required−sizeDelta.y)×0.5；居中。
                L.CounterRatingTop = L.CounterTop + (L.CounterH - RatingH) * 0.5f;
                // Rating Text 内部 HLG（controlW,H=1 / forceExpand=0 / MiddleCenter）：
                // Main Icon 60×45 中心距 Rating Text 顶 18.1454（prefab anchored y）⇒ top = rtTop + 18.1454 − 22.5。
                // 值框左沿 = 图标右沿（原版总内容宽 60+26.83=86.83 居中 ⇒ 图标左沿 = rtLeft+(330.6681−86.83)/2 = rtLeft+121.91904）。
                L.CounterIconW = RatingIconW; L.CounterIconH = RatingIconH;
                L.CounterIconLeft = L.CounterRatingLeft + (RatingW - (RatingIconW + RatingValuePrefW)) * 0.5f;
                L.CounterIconTop = L.CounterRatingTop + RatingIconCenterFromTop - RatingIconH * 0.5f;
            }
            return L;
        }
    }
}
