// MainMenuGoldenCards.cs — 会话452 验收打回：主菜单「玩」页模式卡按原版动态 golden（1600×900 假服务器驱动原版）重做
//
// 证据（d:/4/_tmp_view/s452_accept/orig/00_mainmenu.png · 主对话 2026-12-27 新采）：
//   两行 7 张横向宽卡全部同屏，列主序（原版 FlexibleGridLayout rows=2）：
//     col0 row0 小冲突 · col0 row1 经典 · col1 row0 2v2 · col1 row1 选秀 · col2 row0 在线对战 · col2 row1 练习 · col3 row0 播放教程
//   卡片屏上矩形（1600×900，设计=屏/0.833333）：x=188.4+426c · y=280.8+333r · 412×319 · 间距14。
//   🔶 来源区分：小冲突/经典/选秀/练习/播放教程 = vanilla 5 卡；2v2 与 在线对战 是离线原版 mod 注入的主菜单卡
//   （E:/warpforge/05_工具/mod/WfOfflineProbe/Probes/OnlineGameProbe.cs / Team2v2Probe.cs），用户 2026-12-27 明确要求
//   主界面按 golden 7 卡照做。412×319 / spacing14 来自 Team2v2Probe.AdaptMainMenu（7 卡时改 FlexibleGridLayout 的 ItemSize/Spacing）。
//   标题/日期来自假服务器 `responses/ExecuteCloudScript.InitializeLiveOps.json` GameModes.RawEvents：
//     Skirmish50 endDate1803859200000 → 显示 2027年2月28日；Classic40 同；Offline2v2 39 同（drawData 复用经典 prefab/图/endDate）；
//     在线对战 = OnlineGameProbe 克隆 Tutorial 卡并改标题（继承 Tutorial endDate4102444800000 → 2099年12月31日）；
//     Draft30/Practice20/Tutorial10 endDate4102444800000 → 2099年12月31日。
//   显示日期 = 原版 TimerDisplay 在「endDate恰为 UTC 零点」时截断得到的**前一天**（golden 实拍 2027-02-28 / 2099-12-31）。
//   2v2/在线对战入口：本复刻没有四人 2v2 本地引擎与联机大厅 ⇒ 接本地边界提示（不装死卡；2v2 明示使用经典模式卡组）。
using System;
using System.Globalization;
using UnityEngine;

namespace CardPresentation
{
    public partial class MainMenuRuntime
    {
        // 原版 7 卡 golden（mod 适配后的 FlexibleGridLayout 几何；设计 px，1600×900→设计 1920×1080 比例5/6）
        public const float GoldenCardW = 412f, GoldenCardH = 319f, GoldenColStep = 426f, GoldenRowStep = 333f;
        public const float GoldenCol0 = 188.4f, GoldenRow0 = 280.8f;
        public const long GoldenEnd2027Ms = 1803859200000L;   // 2027-03-01T00:00:00Z → 显示 2027年2月28日
        public const long GoldenEnd2099Ms = 4102444800000L;   // 2100-01-01T00:00:00Z → 显示 2099年12月31日
        public const int GoldenCardCount = 7;
        public static float GoldenContentRight { get { return GoldenCol0 + 3 * GoldenColStep + GoldenCardW; } }   // 1878.4

        struct GoldenCardSpec
        {
            public string Name, Kind, Art, FixedTitle;
            public long EndUtcMs;
            public GoldenCardSpec(string name, string kind, string art, string fixedTitle, long endUtcMs)
            { Name = name; Kind = kind; Art = art; FixedTitle = fixedTitle; EndUtcMs = endUtcMs; }
        }

        // 顺序 = 原版 priorities 降序（列主序填入 rows=2）：Skirmish50, Classic40, 2v2(39), Draft30, 在线对战(克隆 Tutorial, 插在 Draft 后 Practice 前), Practice20, Tutorial10。
        static readonly GoldenCardSpec[] GoldenCards =
        {
            new GoldenCardSpec("Base Game Mode Container 1x2 - Skirmish", "skirmish", "40k_main_GameMode_Skirmish", null, GoldenEnd2027Ms),
            new GoldenCardSpec("Base Game Mode Container 1x2 - Ranked",   "ranked",   "Container_Image_Ranked",      null, GoldenEnd2027Ms),
            new GoldenCardSpec("Base Game Mode Container 1x1 - Team2v2",  "2v2",      "Container_Image_Ranked",      "2v2", GoldenEnd2027Ms),
            new GoldenCardSpec("Draft Game Mode Container 1x2",           "draft",    "Container_Image_Draft",       null, GoldenEnd2099Ms),
            new GoldenCardSpec("OnlineGameCard",                          "online",   "card_um_guilliman",           "在线对战", GoldenEnd2099Ms),
            new GoldenCardSpec("Base Game Mode Container 1x1 - Practice", "practice", "Container_Image_Practice_1x1", null, GoldenEnd2099Ms),
            new GoldenCardSpec("Base Game Mode Container 1x1 - Tutorial", "tutorial", "Container_Image_Tutorial",    null, GoldenEnd2099Ms),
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

        /// <summary>golden 7 卡矩形（输入卡序号，返回设计 px 左上原点矩形）。</summary>
        public static PxRect GoldenCardRect(int i)
        {
            int col = i / 2, row = i % 2;
            float x = GoldenCol0 + col * GoldenColStep, y = GoldenRow0 + row * GoldenRowStep;
            return new PxRect(x, y, x + GoldenCardW, y + GoldenCardH);
        }

        // 供自检/其它部分读取
        public static int GoldenCardCountForTest { get { return GoldenCards.Length; } }
        public static string GoldenCardNodeNameForTest(int i) { return i >= 0 && i < GoldenCards.Length ? GoldenCards[i].Name : null; }
        public static string GoldenCardKindForTest(int i) { return i >= 0 && i < GoldenCards.Length ? GoldenCards[i].Kind : null; }
        public static string GoldenCardArtForTest(int i) { return i >= 0 && i < GoldenCards.Length ? GoldenCards[i].Art : null; }
        public static long GoldenCardEndMsForTest(int i) { return i >= 0 && i < GoldenCards.Length ? GoldenCards[i].EndUtcMs : 0L; }

        /// <summary>在 `_placeAllCards` 的 evCards==null 兜底里一次性建 7 张 golden 卡（替代旧手挑5+1）。</summary>
        void PlaceGoldenModeCards(Transform content)
        {
            if (content == null) return;
            for (int i = 0; i < GoldenCards.Length; i++) BuildGoldenModeCard(content, i);
        }

        void BuildGoldenModeCard(Transform content, int index)
        {
            var spec = GoldenCards[index];
            var r = GoldenCardRect(index);
            var root = MenuDraw.Node(content, spec.Name, r);
            if (root == null) return;
            Texture2D art = CardArt.MenuUi(spec.Art);
            int q = QPanel + 1;   // 卡图必须高于左竖导航投影 QPanel(2910)（旧 CheckCard 判据）
            ImageQuad artQ;
            if (art != null)
                artQ = MenuDraw.Rect(root, art, r, "Background Image", q, null, false);
            else
            {
                artQ = MenuDraw.Rect(root, CardArt.Solid(), r, "Background Image", q, new Color(0.12f, 0.05f, 0.07f, 1f), false);
                Debug.LogWarning("[Menu] golden 模式卡 `" + spec.Name + "` 的卡图 `" + spec.Art + "` 取不到（缺图，出声）");
            }
            // 底部压暗带 + 标题/日期（按 golden 屏上位置换算设计 px：卡内左侧 18，标题顶 220，底行顶 283）
            float bx1 = r.x1 + 0.1f, by1 = r.y1 + 212f, bx2 = r.x2 - 0.1f, by2 = r.y2 - 0.1f;
            MenuDraw.Rect(root, CardArt.Solid(), new PxRect(bx1, by1, bx2, by2), "TextDarkening", q + 1, new Color(0f, 0f, 0f, 0.62f), false);
            // 金色/白色细边框（golden 每卡外沿 1-2px 亮线）
            var bc = new Color(0.86f, 0.84f, 0.8f, 0.9f);
            MenuDraw.Rect(root, CardArt.Solid(), new PxRect(r.x1, r.y1, r.x2, r.y1 + 1.6f), "Border Top", q + 3, bc, false);
            MenuDraw.Rect(root, CardArt.Solid(), new PxRect(r.x1, r.y2 - 1.6f, r.x2, r.y2), "Border Bottom", q + 3, bc, false);
            MenuDraw.Rect(root, CardArt.Solid(), new PxRect(r.x1, r.y1, r.x1 + 1.6f, r.y2), "Border Left", q + 3, bc, false);
            MenuDraw.Rect(root, CardArt.Solid(), new PxRect(r.x2 - 1.6f, r.y1, r.x2, r.y2), "Border Right", q + 3, bc, false);

            string title = GoldenCardTitle(index);
            var titleR = new PxRect(r.x1 + 18f, r.y1 + 218f, r.x2 - 14f, r.y1 + 264f);
            var titleLb = MenuDraw.Text(root, titleR, title, Color.white, "Event Title", 44f, QText, titleR.W, 20f, 46f, 36f, face: TmpFont.Face.LatinUi);
            if (titleLb != null) MenuDraw.AlignLeft(titleLb, titleR);

            var endsR = new PxRect(r.x1 + 18f, r.y1 + 278f, r.x1 + 186f, r.y1 + 310f);
            var subInk = new Color(0.83f, 0.83f, 0.83f, 1f);
            var endsLb = MenuDraw.Text(root, endsR, Loc.T("Event_Description/General/EndsIn"), subInk, "Timer Prefix", 30f, QText, 0f, 14f, 30f, 24f, face: TmpFont.Face.LatinCardBody);
            if (endsLb != null) { endsLb.SetWrapping(false); MenuDraw.AlignLeft(endsLb, endsR); }
            var clockR = new PxRect(r.x1 + 192f, r.y1 + 280f, r.x1 + 220f, r.y1 + 308f);
            var clockTex = CardArt.MenuUi("WF_icon_clock");
            if (clockTex != null) MenuDraw.Rect(root, clockTex, clockR, "Timer Icon", q + 2, null, true);
            var dateR = new PxRect(r.x1 + 226f, r.y1 + 278f, r.x2 - 8f, r.y1 + 310f);
            var dateLb = MenuDraw.Text(root, dateR, GoldenDateText(spec.EndUtcMs), subInk, "Timer Text", 30f, QText, 0f, 14f, 30f, 24f, face: TmpFont.Face.LatinCardBody);
            if (dateLb != null) { dateLb.SetWrapping(false); MenuDraw.AlignLeft(dateLb, dateR); }

            // 整卡命中区（透明 quad + WindowButton）；关闭其余再打开由 WindowsManager.OpenByRef 复用。
            string kind = spec.Kind;
            var hit = MenuDraw.Hit(root, "Hit", r, QOverlay, () => OpenMode(kind), clickCue: WindowSounds.PositiveCue);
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
