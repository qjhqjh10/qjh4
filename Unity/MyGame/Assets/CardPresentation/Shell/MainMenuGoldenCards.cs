// MainMenuGoldenCards.cs — 会话456：主菜单「玩」页模式卡恢复**原版容器原始尺寸 / 混合形状 / 原版 rows=2 first-fit 网格 / 可横向滚动**
//
// ============================ 口径（2026-12-27 用户 + 原版 prefab 实读） ============================
//   · 原版 `Base Game Mode Container 1x1` = 535×414.4 · `… 1x2` = 535×848.8（d:/2/tools/assetripper_out/ExportedProject/Assets/
//     Base Game Mode Container 1x1.prefab:220 / …1x2.prefab:220：m_SizeDelta (535,414) / (535,848.8)）。
//   · 原版 `GameModes/Content` 的 `FlexibleGridLayout`：rows=2 · columns=20 · itemSize 535×414.4 · spacing (20,20)
//     ⇒ 列步 555 · 行步 434.4 · row0 顶 182.8（本类 `CardColStep/CardW/CardH/CardHTall/CardRow0Top`，AUD05/§二·4 已核）。
//   · 会话452 曾按「离线原版 mod 在 1600×900 下把 7 卡统一压成 412×319、spacing14、全部同屏」写死 golden 几何 ——
//     🔴 那是 mod 的临时适配、不是原版。现全部撤掉：七张卡仍沿用 golden 的**内容**（节点名/标题/日期/边界提示/整卡命中/色偏），
//     但尺寸、形状、排布、裁切、滚动一律回原版 prefab 档。
//
// 七张卡（数组顺序 = 优先级降序 = first-fit 的填入顺序；列主序 rows=2：1×2 独占整列，1×1 同列先上后下、当前列满了才开新列）：
//   idx 0 Skirmish  小冲突   1×2 tall  prio50  → col0 rows0-1
//   idx 1 Ranked=经典        1×2 tall  prio40  → col1 rows0-1
//   idx 2 Team2v2   2v2      1×1       prio39  → col2 row0（col0/col1 已被两张 tall 占满 ⇒ 第一个可用格 = col2 row0）
//   idx 3 Draft     选秀     1×2 tall  prio30  → col3 rows0-1（col2 row0 已占 ⇒ 整列空的第一列 = col3）
//   idx 4 Online    在线对战 1×1       「克隆 Tutorial、插在 Draft 后 Practice 前」→ first-fit 回到 col2 row1（补满 col2）
//   idx 5 Practice  练习     1×1       prio20  → col4 row0（col0..col3 全满 ⇒ 新列 col4 上半格）
//   idx 6 Tutorial  播放教程 1×1       prio10  → col4 row1（同列下半格）
//   ⇒ 5 列：col0 tall · col1 tall · col2 上 2v2/下 在线对战 · col3 tall · col4 上 练习/下 播放教程。
//   ⇒ 内容右缘（16:9）= CardCol0 205 + 4×555 + 535 = **2960** > 视口右缘 1920 ⇒ 可横滚，MaxOffset = 2960−1920 = **1040**。
//
// 内容来源（golden 既有，保留不动）：
//   标题/日期来自假服务器 `responses/ExecuteCloudScript.InitializeLiveOps.json` GameModes.RawEvents：
//     Skirmish50 endDate1803859200000 → 显示 2027年2月28日；Classic40 同；Offline2v2 39 同（drawData 复用经典 prefab/图/endDate）；
//     在线对战 = OnlineGameProbe 克隆 Tutorial 卡并改标题（继承 Tutorial endDate4102444800000 → 2099年12月31日）；
//     Draft30/Practice20/Tutorial10 endDate4102444800000 → 2099年12月31日。
//   显示日期 = 原版 TimerDisplay 在「endDate恰为 UTC 零点」时截断得到的**前一天**（实拍 2027-02-28 / 2099-12-31）。
//   2v2/在线对战入口：本复刻没有四人 2v2 本地引擎与联机大厅 ⇒ 接本地边界提示（不装死卡；2v2 明示使用经典模式卡组）。
//
// 版式（原版 prefab 实读值，见 MainMenuRuntime.BuildModeCard 的 ①–⑥ 判据；本文件只取「静态 golden 七卡」所需的子集）：
//   · 卡图 `Background Image`：满卡 + 按原版 AspectRatioFitter 档取景（虚拟正方形边长 = h + 334.3256，方形贴图居中取窗不拉伸；
//     非方形贴图按同一虚拟宽度保持自身比例，避免 golden 在线对战卡 1024×792 插图变形）+ 原版常驻视差 `_Parallax.x 0.2`。
//   · `TextDarkening`：贴底纯黑带高 105.8657 · 底缩 2.6 · 左右缩 2.0 · alpha 0.6117647（队列 QContent 2920）。
//   · `Event Title`：TMP 58.8 · auto[18~72] · base36 · 框 513.6959×55.708 · 左对齐 · 顶 = 暗带顶 + 3.41（原版 VLG + childForceExpand）。
//   · 倒计时行：行顶 = 暗带顶 + 61.73 · 前缀 fs42.95 auto[18~44] base45 白 · 时钟 40.7607² · 日期 `Timer Text` fs40 auto[10~40] base30 灰0.737
//     （三段首尾相接；位置/字号全部来自 `Base Game Mode Container 1x1` / `Ranked/Skirmish 1x2` prefab 实读）。
//     ⚠️ 本机没有 liveop 到期时刻数据源，golden 的日期是演示数据（2027/2099 两组，见上）⇒ 这里直接把 `GoldenDateText` 写进
//     `Timer Text`（**不挂** `TimerDisplay` 相对倒计时组件：那会把日期改写成「x天x小时」，golden 口径要求日期原样显示）。
//   · `Border`：`40k_square_border` 九宫（13px 边框 ÷ ppuMul 5 = 2.6px · 灰 0.33962 · UI Additive · fillCenter=false · QOverlay 2930）。
//   · `Hit`：整卡透明命中区 + WindowButton（色偏 TintOn 卡图）；节点名保持 `Base Game Mode Container …` / `Draft Game Mode Container 1x2` /
//     `OnlineGameCard` 不变（教程流/既有断言按名字找）。
//
// 滚动/裁切（MenuScroll 本身已完整支持横向滚轮+拖动+Clamp，不改它）：
//   · `_placeAllCards` 每次按 `_modeOffsetPx` 重新摆七卡；`GoldenCardRect(i)` 恒返回**未滚动（offset=0）的版式矩形**。
//   · 视口 `ModeViewport` x1=0.087×画布宽（16:9 ⇒ 167.04）→ 右缘画布右缘（1920）。右侧超出画布的部分由屏幕自然裁掉；
//     当一张卡向左滑到 `r.x1 < ModeViewport.x1`（压到左竖导航）时，才把整张卡的子件交给 `MenuDraw` 的 `clip=ModeViewport`
//     （等价原版 Viewport 上 RectMask2D：整块在框外 ⇒ 不建/不画/不命中，部分越界 ⇒ 截矩形 + 截 UV，文字逐字裁）。
//     ⇒ offset=0 时七卡子件全部在位（初始七卡仍可从树里读到），只有滚动后压到导航的列才被裁/剔除。
using System;
using System.Globalization;
using UnityEngine;

namespace CardPresentation
{
    public partial class MainMenuRuntime
    {
        // 原版容器原始尺寸（设计 px；设计 1920×1080）。⛔ 不再是 mod 适配的 412×319。
        public const float GoldenCardW = 535f;            // itemSize.x（1×1 / 1×2 同宽）
        public const float GoldenCardH = 414.4f;          // itemSize.y（1×1 = Base Game Mode Container 1x1）
        public const float GoldenCardHTall = 848.8f;      // 1×2 = 2×414.4 + 20（Base Game Mode Container 1x2 / Draft 1x2）
        public const float GoldenColStep = 555f;          // 535 + spacing.x 20
        public const float GoldenRowStep = 434.4f;        // 414.4 + spacing.y 20
        public const float GoldenRow0 = 182.8f;           // = CardRow0Top（原版 Content 垂直居中 MiddleLeft 推出）
        /// <summary>第 0 列左沿 = `CardCol0`（16:9 ⇒ 205 = 视口左缘 167.04 + 左内缩 37.96；随可见宽按 LayoutSpace.Scale 缩）。</summary>
        public static float GoldenCol0 { get { return CardCol0; } }
        public const long GoldenEnd2027Ms = 1803859200000L;   // 2027-03-01T00:00:00Z → 显示 2027年2月28日
        public const long GoldenEnd2099Ms = 4102444800000L;   // 2100-01-01T00:00:00Z → 显示 2099年12月31日
        public const int GoldenCardCount = 7;

        // 底部「结束于：🕐 日期」行 / 暗带 —— 原版 `Base Game Mode Container 1x1` prefab 实读的静态几何与 TMP 档（会话469 f5）。
        //   判据/负例 → `Editor/B469_MainMenuGoldenFooter_Assert.cs`；运行时实读 → `Editor/MainMenuScene.cs` 的 f5。
        public const float GoldenFooterBandH = 105.8657f;          // TextDarkening 高（m_SizeDelta.y 105.8657）
        public const float GoldenFooterBandBottomInset = 2.6f;     // 暗带底距卡底（贴底）
        public const float GoldenFooterRowTopOffset = 61.73f;      // Timer With Time Description 顶 − TextDarkening 顶
        public const float GoldenFooterRowH = 40.729f;             // 行框高（= Timer Description m_SizeDelta.y）
        public const float GoldenFooterDescWMax = 184.9563f;       // 行宽 424.7056 − 时钟 40.7607 − 日期框 198.9886
        public const float GoldenFooterClockW = 40.7607f;          // Clock Icon 框宽（高 40.7604）
        public const float GoldenFooterDateW = 198.9886f;          // Timer Text 框宽
        public const float GoldenFooterDateTopDy = -2.40f;         // Timer Text 顶 = 行顶 − 2.40（prefab 实读 741.83 − 744.22）
        public const float GoldenFooterDateH = 45.5207f;           // Timer Text 框高（底 = 顶 + 45.5207）
        // TMP autosize 档（m_fontSize / m_fontSizeMin / m_fontSizeMax / m_fontSizeBase）：前缀与日期都开 autosize。
        public const float GoldenFooterDescFs = 42.95f, GoldenFooterDescMinPx = 18f, GoldenFooterDescMaxPx = 44f, GoldenFooterDescBasePx = 45f;
        public const float GoldenFooterDateFs = 40f, GoldenFooterDateMinPx = 10f, GoldenFooterDateMaxPx = 40f, GoldenFooterDateBasePx = 30f;

        struct GoldenCardSpec
        {
            public string Name, Kind, Art, FixedTitle;
            public long EndUtcMs;
            public bool Tall;          // true = 1×2（535×848.8，独占整列）· false = 1×1（535×414.4，同列可上下叠两张）
            public GoldenCardSpec(string name, string kind, string art, string fixedTitle, long endUtcMs, bool tall)
            { Name = name; Kind = kind; Art = art; FixedTitle = fixedTitle; EndUtcMs = endUtcMs; Tall = tall; }
        }

        // 顺序 = 原版 priorities 降序（列主序填入 rows=2）：Skirmish50(tall), Classic40(tall), 2v2(39,1×1), Draft30(tall),
        // 在线对战(克隆 Tutorial,1×1, 插在 Draft 后 Practice 前), Practice20(1×1), Tutorial10(1×1)。
        static readonly GoldenCardSpec[] GoldenCards =
        {
            new GoldenCardSpec("Base Game Mode Container 1x2 - Skirmish", "skirmish", "40k_main_GameMode_Skirmish",  null,          GoldenEnd2027Ms, true),
            new GoldenCardSpec("Base Game Mode Container 1x2 - Ranked",   "ranked",   "Container_Image_Ranked",        null,          GoldenEnd2027Ms, true),
            new GoldenCardSpec("Base Game Mode Container 1x1 - Team2v2",  "2v2",      "Container_Image_Ranked",        "2v2",         GoldenEnd2027Ms, false),
            new GoldenCardSpec("Draft Game Mode Container 1x2",           "draft",    "Container_Image_Draft",         null,          GoldenEnd2099Ms, true),
            new GoldenCardSpec("OnlineGameCard",                          "online",   "card_um_guilliman",             "在线对战",    GoldenEnd2099Ms, false),
            new GoldenCardSpec("Base Game Mode Container 1x1 - Practice", "practice", "Container_Image_Practice_1x1",  null,          GoldenEnd2099Ms, false),
            new GoldenCardSpec("Base Game Mode Container 1x1 - Tutorial", "tutorial", "Container_Image_Tutorial",      null,          GoldenEnd2099Ms, false),
        };

        /// <summary>golden 标题：现有官方词条（Skirmish/Classic/Practice/PlayTutorial 官方中英；Draft 沿用现有表；2v2/在线对战为 mod 固定字）。</summary>
        public static string GoldenCardTitle(int i)
        {
            if (i < 0 || i >= GoldenCards.Length) return "";
            var s = GoldenCards[i];
            if (!string.IsNullOrEmpty(s.FixedTitle))
            {
                if (s.Kind == "online" && Loc.Current != AvailableLanguages.Chinese) return "Online Battle";
                return s.FixedTitle;
            }
            switch (s.Kind)
            {
                case "skirmish": return Loc.T("MainMenu/GameMode/Skirmish");
                case "ranked":   return Loc.T("MainMenu/GameMode/Classic");
                case "draft":    return Loc.T("MainMenu/GameModes/Draft");
                case "practice": return Loc.T("MainMenu/GameMode/Practice");
                case "tutorial": return Loc.T("MainMenu/Tutorial/PlayTutorial");
            }
            return "";
        }

        /// <summary>golden 底部日期文本。源时间戳恰为 UTC 零点；原版屏幕显示前一天（实拍 2027年2月28日 / 2099年12月31日）。</summary>
        public static string GoldenDateText(long endUtcMs)
        {
            var d = DateTimeOffset.FromUnixTimeMilliseconds(endUtcMs).UtcDateTime.AddDays(-1);
            if (Loc.Current == AvailableLanguages.Chinese) return d.Year + "年" + d.Month + "月" + d.Day + "日";
            return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>该卡底部 `结束于：` 行（官方 EndsIn 词条 + 时钟图标 + 日期）。</summary>
        public static string GoldenSubtitle(int i)
        {
            if (i < 0 || i >= GoldenCards.Length) return "";
            return Loc.T("Event_Description/General/EndsIn") + " " + GoldenDateText(GoldenCards[i].EndUtcMs);
        }

        /// <summary>原版 `FlexibleGridLayout`（rows=2 · columns=20）first-fit：按 GoldenCards 顺序逐张填格。
        /// 1×2 找**整列上下都空**的第一列（占满两格并吃掉该列）；1×1 找**第一个还有空格**的列（同列先 row0 后 row1）。
        /// 已有列全满才开新列（不留洞）。返回 false = 20 列都排不下（出声，不静默）。</summary>
        static bool GoldenSlotOf(int index, out int col, out int row, out bool tall)
        {
            var used = new bool[ModeGridMaxCols, 2];   // [列, 行]
            col = 0; row = 0; tall = false;
            if (index < 0 || index >= GoldenCards.Length) return false;
            for (int i = 0; i <= index; i++)
            {
                bool t = GoldenCards[i].Tall;
                int c = -1, r = 0;
                for (int k = 0; k < ModeGridMaxCols && c < 0; k++)
                {
                    if (t) { if (!used[k, 0] && !used[k, 1]) { c = k; r = 0; } }
                    else if (!used[k, 0]) { c = k; r = 0; }
                    else if (!used[k, 1]) { c = k; r = 1; }
                }
                if (c < 0)
                {
                    Debug.LogWarning("[Menu] golden 模式卡 `" + GoldenCards[i].Name + "` 在这张网格里排不下（最多 " + ModeGridMaxCols + " 列）");
                    return false;
                }
                used[c, r] = true;
                if (t) used[c, 1] = true;      // 1×2 吃掉整列
                if (i == index) { col = c; row = r; tall = t; }
            }
            return true;
        }

        /// <summary>内容右缘 = 最右使用列右沿 = `CardCol0 + maxCol×555 + 535`（16:9 七卡 maxCol=4 ⇒ **2960**）。
        /// `ModeScroll.ContentX2` 取它 ⇒ MaxOffset = 2960 − 1920 = 1040，可滚到底看到最右列。</summary>
        public static float GoldenContentRight
        {
            get
            {
                int maxCol = 0;
                for (int i = 0; i < GoldenCards.Length; i++)
                {
                    int c, r; bool t;
                    if (GoldenSlotOf(i, out c, out r, out t) && c > maxCol) maxCol = c;
                }
                return CardCol0 + maxCol * GoldenColStep + GoldenCardW;
            }
        }

        /// <summary>golden 7 卡**版式矩形**（输入卡序号，返回设计 px 左上原点矩形，**offset=0 未滚动**时屏上位置）。</summary>
        public static PxRect GoldenCardRect(int i)
        {
            int col, row; bool tall;
            if (!GoldenSlotOf(i, out col, out row, out tall)) return new PxRect(0f, 0f, 0f, 0f);
            float h = tall ? GoldenCardHTall : GoldenCardH;
            float x = CardCol0 + col * GoldenColStep;
            float y = GoldenRow0 + row * GoldenRowStep;
            return new PxRect(x, y, x + GoldenCardW, y + h);
        }

        // 供自检/其它部分读取
        public static int GoldenCardCountForTest { get { return GoldenCards.Length; } }
        public static string GoldenCardNodeNameForTest(int i) { return i >= 0 && i < GoldenCards.Length ? GoldenCards[i].Name : null; }
        public static string GoldenCardKindForTest(int i) { return i >= 0 && i < GoldenCards.Length ? GoldenCards[i].Kind : null; }
        public static string GoldenCardArtForTest(int i) { return i >= 0 && i < GoldenCards.Length ? GoldenCards[i].Art : null; }
        public static long GoldenCardEndMsForTest(int i) { return i >= 0 && i < GoldenCards.Length ? GoldenCards[i].EndUtcMs : 0L; }
        public static bool GoldenCardTallForTest(int i) { int c, r; bool t; GoldenSlotOf(i, out c, out r, out t); return t; }
        public static int GoldenCardColForTest(int i) { int c, r; bool t; GoldenSlotOf(i, out c, out r, out t); return c; }
        public static int GoldenCardRowForTest(int i) { int c, r; bool t; GoldenSlotOf(i, out c, out r, out t); return r; }

        /// <summary>在 `_placeAllCards` 里一次性建 7 张 golden 卡（每次按当前 `_modeOffsetPx` 摆；offset=0 ⇒ 版式原位）。</summary>
        void PlaceGoldenModeCards(Transform content)
        {
            if (content == null) return;
            for (int i = 0; i < GoldenCards.Length; i++) BuildGoldenModeCard(content, i);
        }

        void BuildGoldenModeCard(Transform content, int index)
        {
            var spec = GoldenCards[index];
            var r = GoldenCardRect(index);
            if (!Mathf.Approximately(_modeOffsetPx, 0f)) r = new PxRect(r.x1 - _modeOffsetPx, r.y1, r.x2 - _modeOffsetPx, r.y2);
            float w = r.W, h = r.H;

            // 裁切：只有向左滑到视口左缘（左竖导航）之下的卡才启用视口裁切；右侧超出画布由屏幕自然截断。
            float cx1 = r.x1, cx2 = r.x2;
            bool clipped = r.x1 < ModeViewport.x1;
            PxRect? clip = null;
            if (clipped)
            {
                cx1 = Mathf.Max(cx1, ModeViewport.x1);
                cx2 = Mathf.Min(cx2, ModeViewport.x2);
                if (cx2 - cx1 <= 0.01f) return;            // 整张卡已在视口左侧之外 ⇒ 同 MenuDraw 四条：连节点都不建
                clip = ModeViewport;
            }

            var root = MenuDraw.Node(content, spec.Name, r);   // 根 = 整卡矩形（居中摆放；未裁时与版式矩形逐位相同）
            if (root == null) return;

            // ---- ① Background Image：原版取景档（虚拟正方形 side = h + 334.3256；方形图居中取窗不拉伸）+ 常驻视差 ----
            Texture2D art = CardArt.MenuUi(spec.Art);
            int q = QCardArtAboveNav;   // 2912：高于左竖导航投影 QPanel(2910)（旧 CheckCard 判据）
            ImageQuad artQ = null;
            if (art != null)
            {
                artQ = MenuDraw.Rect(root, art, r, "Background Image", q, null, false, clip);
                if (artQ != null)
                {
                    // 方形贴图（本组 6 张 1024²）⇒ sideW=sideH=side，与原版 1×1/1×2 prefab 的取景逐值一致。
                    // 非方形（在线对战 mod 图 1024×792）⇒ 虚拟宽仍 = side，高按贴图自身比例走，采样窗保持贴图纵横比不变形。
                    float sideW = h + 334.3256f, sideH = sideW;
                    if (art.width > 0 && art.height > 0)
                    {
                        sideH = sideW * art.height / (float)art.width;
                        if (sideH < h) { float k = h / sideH; sideW *= k; sideH *= k; }   // 极宽图兜底：至少盖满卡高
                    }
                    float u0 = (sideW - w) * 0.5f / sideW, v0 = (sideH - h) * 0.5f / sideH;
                    float uvW = 1f - 2f * u0, uvH = 1f - 2f * v0;
                    float fL = (cx1 - r.x1) / w, fR = (r.x2 - cx2) / w;
                    // 原版 `UIParallaxImage`：uv' = uv + _Parallax.x(0.2) × (_ScreenPosition.x − 0.5)。只挪采样窗、不改窗宽。
                    float du = ModeCardParallaxDu(r.x1 + w * 0.5f);
                    // 整卡在画布右外侧时 _ScreenPosition.x > 1，视差会外推出贴图；夹到基础窗可移动范围 [−u0, +u0]（可见区内永不触发）。
                    du = Mathf.Clamp(du, -u0, u0);
                    artQ.SetUvRect(new Rect(u0 + du + fL * uvW, v0, uvW * (1f - fL - fR), uvH));
                    artQ.SetRenderQueue(q);
                }
            }
            else
            {
                Debug.LogWarning("[Menu] golden 模式卡 `" + spec.Name + "` 的卡图 `" + spec.Art + "` 取不到（缺图，出声）");
                artQ = MenuDraw.Rect(root, CardArt.Solid(), r, "Background Image", q, new Color(0.12f, 0.05f, 0.07f, 1f), false, clip);
            }

            // ---- ② TextDarkening：贴底纯黑带（原版 m_Color a=0.6117647 · 高 105.8657 · 底缩 2.6 · 左右缩 2.0）----
            const float bandH = GoldenFooterBandH, bandBottom = GoldenFooterBandBottomInset;
            float by2 = r.y2 - bandBottom, by1 = by2 - bandH;
            float bx1 = Mathf.Max(r.x1 + 2.0f, cx1), bx2 = Mathf.Min(r.x2 - 2.0f, cx2);
            if (bx2 - bx1 > 0.01f)
                MenuDraw.Rect(root, CardArt.Solid(), new PxRect(bx1, by1, bx2, by2), "TextDarkening", QContent, new Color(0f, 0f, 0f, 0.6117647f), false);

            // ---- ③ Event Title：原版 prefab TMP 58.8 · auto[18~72] · base36 · 框 513.6959×55.708 · 左对齐 · 顶 = 暗带顶 + 3.41 ----
            string title = GoldenCardTitle(index);
            float titleTop = by1 + 3.41f;
            var titleR = new PxRect(r.x1 + 13f, titleTop, r.x1 + 13f + 513.6959f, titleTop + 55.708f);
            var titleLb = MenuDraw.Text(root, titleR, title, Color.white, "Event Title", 58.8f, QText, 513.6959f, 18f, 72f, 36f,
                                        clip: clip, face: TmpFont.Face.LatinCardBody);
            if (titleLb != null) MenuDraw.AlignLeft(titleLb, titleR);

            // ---- ④ 底部「结束于：🕐 日期」行（原版 Timer With Time Description 几何：行顶 = 暗带顶 + 61.73）----
            // 🔴 会话469 f5（原版依据 → `d:/2/新解包资源/assets_full/bundle_menus_assets_all` 的 `Base Game Mode Container 1x1` 原封 JSON）：
            //   ① 两颗 TMP 都序列化了 **autosize**：`Timer Description`（前缀，`EverguildTextMeshPro`）fs42.95 · auto[18~44] · base45 ·
            //      白 · Left/Midline · 折行=1 · 框高 40.729 · 挂 `ContentSizeFitterMinMax`(HorizontalFit=PreferredSize · clampWidth · widthMin0 · widthMax291.22)；
            //      `Timer Text`（日期）fs40 · auto[10~40] · base30 · 灰0.737 · Left/Midline · 折行=1 · 框 198.9886×45.5207。
            //   ② 🔴 旧码给 `MenuDraw.Text` 的 `wrapPx` 传 0 ⇒ `TextCore` 的 `SetWrapWidth/SetAutoFitBox` 分支根本没走
            //      ⇒ 两颗字都按 max 字号硬画。中文走 Noto 回退：行盒 ≈1.2933×字号（`TmpFont.EmPerFontSize`/`SetGlyphHeight` 口径）
            //      ⇒ 前缀行盒 55.54 > 行框高 40.729、日期行盒 51.73 > 框高 45.5207 且字宽 263.25 > 框宽 198.9886。
            //      原版实拍（`_tmp_view/s456_orig/orig_home_final_initial.png` vs `_tmp_view/s462_run/shots/m1_home.png`，同为 1600×900）：
            //        前缀汉字墨高 22px对30px（≈0.733 = 40.729/55.54 高度受限），日期整行宽 160px对197px（≈0.81 宽度受限）
            //      ⇒ 原版确实被 TMP autosize 缩小后才放进框/暗带。D4 在标称字号下量到的 `textBounds` 墨迹没越出卡，但那是「没缩」放大的字。
            //   ③ 另：旧码 `dateR` 下边写成 `rowTop + 45.5207`（把框高又加在行顶上）⇒ 框高 47.9207、中心比 prefab 低 1.196px。
            //      prefab 实读 Timer Text 命中 `Timer With Time Description` 的相对几何：顶 = 行顶 − 2.39（dump 741.83 − 744.22），
            //      高 45.5207 ⇒ **底 = 顶 + 45.5207 = rowTop + 43.1207**（在整行框底 1025.59 下方 3.93、暗带底 1029 上方 1.01）。
            float rowTop = by1 + GoldenFooterRowTopOffset;
            const float timerRowH = GoldenFooterRowH, descWMax = GoldenFooterDescWMax, clockW = GoldenFooterClockW, timerW = GoldenFooterDateW;
            const float descFs = GoldenFooterDescFs, descMinPx = GoldenFooterDescMinPx, descMaxPx = GoldenFooterDescMaxPx, descBasePx = GoldenFooterDescBasePx;
            const float dateFs = GoldenFooterDateFs, dateMinPx = GoldenFooterDateMinPx, dateMaxPx = GoldenFooterDateMaxPx, dateBasePx = GoldenFooterDateBasePx;
            const float dateTopDy = GoldenFooterDateTopDy, dateH = GoldenFooterDateH;
            float tx0 = r.x1 + 13f;
            var subInk = new Color(0.737f, 0.737f, 0.737f, 1f);
            var descR = new PxRect(tx0, rowTop, tx0 + descWMax, rowTop + timerRowH);
            var endsLb = MenuDraw.Text(root, descR, Loc.T("Event_Description/General/EndsIn"), Color.white, "Timer Prefix", descFs, QText,
                                      0f, descMinPx, descMaxPx, descBasePx, clip: clip, face: TmpFont.Face.LatinCardBody);
            float descW = descWMax;
            if (endsLb != null)
            {
                // 先量**标称字号**下的自然宽（不 shrink），供 Clock Icon 的排位用；随后立刻按 prefab 开 autosize。
                endsLb.SetWrapping(false);
                endsLb.ForceRelayout();
                float natW = endsLb.WorldW * 108f;
                // 原版 `Timer Description` 的宽 = `ContentSizeFitter(PreferredSize)` 记下的 preferred width。TMP autosize 起点 =
                // Clamp(base45, min18, max44) = **44**；D4 在标称 42.95 量得 natW，按字号线性折算到 44 即该 preferred width
                // （它比 shrink 后墨宽大：原版实拍中文时钟相对卡左 ≈142.9px@1600、旧码算得 139.7px ⇒ 原版 descW≈158 design，旧 154.62）。
                // Clock Icon 锚在 `Timer Description` 右缘（anchor(1,.5) pivot(0,.5) ap0）、Timer Text 再锚在 Clock 右缘 ⇒ 用这条宽排。
                if (natW > 1f) descW = Mathf.Clamp(natW * (descMaxPx / descFs), 0f, descWMax);
                // 原版 autosize：宽给足 descWMax（≥preferred ⇒ 不触发折行/不夹宽），高 = 原版框高 40.729 ⇒ 只受框高约束。
                endsLb.SetAutoFitBox(LayoutSpace.Px(descWMax), LayoutSpace.Px(timerRowH), descMinPx, descMaxPx, descBasePx);
                // ⚠️ 对齐必须排在 autosize 之后（重排后宽度才定）；⛔ 不要在这里再 SetWrapping(false)：原版 m_TextWrappingMode = 1(Normal)。
                MenuDraw.AlignLeft(endsLb, descR);
            }
            float clockX1 = tx0 + descW;
            var clockR = new PxRect(clockX1, rowTop - 0.02f, clockX1 + clockW, rowTop + 40.7404f);
            Texture2D clockTex = CardArt.MenuUi("WF_icon_clock");
            if (clockTex != null) MenuDraw.Rect(root, clockTex, clockR, "Timer Icon", QText, new Color(0.7372f, 0.7372f, 0.7372f, 1f), false, clip);
            float timerX1 = clockX1 + clockW;
            var dateR = new PxRect(timerX1, rowTop + dateTopDy, timerX1 + timerW, rowTop + dateTopDy + dateH);
            // wrapPx = 原版框宽 timerW、auto[10~40] base30 ⇒ MenuDraw.TextCore 走 SetWrapWidth + SetAutoFitBox（TMP 原生二分缩字号到放进框）。
            var dateLb = MenuDraw.Text(root, dateR, GoldenDateText(spec.EndUtcMs), subInk, "Timer Text", dateFs, QText,
                                       timerW, dateMinPx, dateMaxPx, dateBasePx, clip: clip, face: TmpFont.Face.LatinCardBody);
            if (dateLb != null) MenuDraw.AlignLeft(dateLb, dateR);

            // ---- ⑤ Border：原版 40k_square_border 九宫（13px ÷ ppuMul5 = 2.6px · 灰 0.33962 · UI Additive · 不填心）----
            var borderTex = CardArt.MenuUi("40k_square_border");
            if (borderTex != null)
            {
                var borderNine = MenuDraw.Nine(root, borderTex, r, new Vector4(13, 13, 13, 13), 64f, 64f, QOverlay,
                                               new Color(0.33962f, 0.33962f, 0.33962f, 1f), false, "Border",
                                               new Vector4(13f / 5f, 13f / 5f, 13f / 5f, 13f / 5f), clip);
                MenuFxMaterials.ApplyAll(borderNine, "Art/vfx/WFUI_Additive");
            }

            // ---- ⑥ 整卡命中区（透明 quad + WindowButton；色偏 TintOn 打在卡图 Background Image 上）----
            string kind = spec.Kind;
            var hit = MenuDraw.Hit(root, "Hit", r, QOverlay, () => OpenMode(kind), clickCue: WindowSounds.PositiveCue, clip: clip);
            if (hit != null && artQ != null) { var wb = hit.GetComponent<WindowButton>(); if (wb != null) wb.TintOn(artQ); }   // 原版模式卡 = ColorTint 色偏打在卡图 Background Image（非换图）；⛔ 不用 Bind（那会去找 *_hover 换图）
            if (hit == null) Debug.LogWarning("[Menu] golden 模式卡 `" + spec.Name + "` 的命中区没建出来（出声）");
            if (spec.Name == "Base Game Mode Container 1x2 - Ranked") MenuTutorialFlow.RegisterUnique("RankedModeMenuButton", root);
        }

        /// <summary>本机没有四人 2v2 引擎 / 联机大厅时的本地边界提示（🔶 自设计；不装死卡、不冒称已接通）。</summary>
        static void ShowLocalModeBoundary(WindowsManager wm, string kind)
        {
            string title, body;
            if (kind == "2v2")
            {
                title = "2v2";
                body = Loc.Current == AvailableLanguages.Chinese
                    ? "2v2 模式使用经典模式卡组。\n本复刻版尚未接通四人 2v2 对局（离线原版由 mod 提供），此处为本地入口边界。"
                    : "2v2 uses Classic decks.\nFour-player 2v2 is not wired in this replica yet (the offline original adds it via a mod); this is the local entry boundary.";
            }
            else
            {
                title = Loc.Current == AvailableLanguages.Chinese ? "在线对战" : "Online Battle";
                body = Loc.Current == AvailableLanguages.Chinese
                    ? "在线对战需要联机服务器。\n本复刻版尚未接通在线大厅（离线原版由 mod 提供面板），此处为本地入口边界。"
                    : "Online Battle needs the multiplayer server.\nThe online lobby is not wired in this replica yet (the offline original adds its panel via a mod); this is the local entry boundary.";
            }
            if (wm != null) wm.ShowPopUp(title + "\n" + body, Loc.T("MainMenu/General/OK"), null);
            else Debug.LogWarning("[Menu] golden 模式卡 `" + kind + "`：没有 WindowsManager，边界提示弹不出（出声）");
        }
    }
}
