// LeaderboardRow.cs — 排行榜的**行**（两款行族的**唯一一份** builder）
//
// ============================ 出处（唯一正本） ============================
// `资料/普查产出_0927/排行榜_嵌入版与行族.md` —— §B（`PlayerRankingRow` 全表）· §C（`For Army` 的差别）·
// §D/§E（两款联盟行）· §F 重名 · §G 哪些值算不准 · §H 查不到的。
//
// ---- 🔴 五条判据（读原始 JSON 定的）----
// ① **行的两支**：**玩家行** `PlayerRankingRow`（有 `border`+`Icon` 头像格、`Guild Name` 出厂 **active**）
//    与**联盟行** `AllianceRankingRow Variant` / `Skulls Variant`（`border` 那格换成 `BadgeDrawer`→
//    `Frame`+`Badge`、**没有头像**、`Guild Name` 出厂 **inactive**）。两款联盟行**逐字段 diff 只差一件事**：
//    `RankingIcon` 的图（`40k_battle_Win Skull` 60.016×91.807 vs `40k_UI_icon_ranked_Skirmish` 108.3×165.667）。
// ② 🔴 **只有玩家行有 Button** —— 挂在 **`border`** 那一层，`m_TargetGraphic` = **`Icon` 的 Image**
//    （不是 `border` 自己的图）。联盟行**全族一个 Button 都没有**（点击靠 `AllianceBadgeDrawer.showItemInfoOnClick`，
//    本处 = 0）。⇒ 我们**照它建**：玩家行整格可点，联盟行不可点。
// ③ 🔴 **高亮不是「出厂关着、用时打开」** —— 出厂 `Background` 与 `BackgroundHighlight` **两个都 active**，
//    运行期靠 `Image.enabled = OwnPlayer / !OwnPlayer` 二选一（`UIRankingRow.Config`）。⇒ 我们按 `IsSelf` 画其中一张。
// ④ 🔴 **`Guild Name` 空串 ⇒ 原版把整个 GameObject 关掉**（`AllianceUIRankingRow.Config`）⇒ 我们照做（不画）。
// ⑤ 🔴 **`Name Holder` 的两行 = 原版 `VerticalLayoutGroup` 的产物**（`ctrlH 1` · `forceExpandH 0` · `align 3 MiddleLeft` ·
//    `spacing 0`）：高 `0.00` 是**布局跑之前的序列化值**，运行时由 VLG 按 TMP **首选高**写进去。宽 `710.788`、起点 `290`、
//    `Name Holder` 的 `733.95×100` 是序列化值（可信）⇒ 我们照 VLG 那条算式复刻（类尾 `VlgStack`），⛔ 不再自己推切分。
//    🔴 **上面「可信」的独立出处 = 原版 prefab 自己的序列化字段**（2026-10-06 重出：此前**只有** `menu_dump`
//      的读数背书，而它正是当天查出「TMP 首选尺寸被当 0、还标成确定值」那处旧口径的**当事工具**）：
//      `bundle_menus_assets_all` 里**全部 8 个** `Name Holder`（两款行族 × 独立 prefab / 内嵌副本各若干：
//      `PlayerRankingRow`(`RectTransform_2593917104962726882.json`) · `… For Army`(`_888457738768082983.json`) ·
//      `AllianceRankingRow Variant`(`_3609084321486446954.json`) · `… Skulls Variant`(`_5184539827280079228.json`) …）
//      字段**逐一相同**：`m_SizeDelta = (733.9500122070312, 100)` · `m_AnchorMin = m_AnchorMax = (0, 0.5)` ·
//      `m_AnchoredPosition = (290, 0)` · `m_Pivot = (0, 0.5)`。
//      🔑 **点锚点（`m_AnchorMin == m_AnchorMax`）⇒ uGUI 里尺寸恒等于 `m_SizeDelta`** —— 不经父框、
//      不经布局组、**不经字体度量** ⇒ 这个数**结构上就与工具那套布局模拟无关**（`Name` / `Guild Name` 的
//      宽 `710.78800` 同样是序列化值；**只有它们的高 0** 才是 `ctrlH=1` 运行时按 TMP 首选高写进去的
//      ⇒ 高度那一格仍属「查不到」）。
//      ⚠️ 没有第二处会改它：`Name Holder` 上**只有一个非 RT 组件**（`VerticalLayoutGroup`，`ctrlH=1`，
//      **没有 CSF**）；父节点（行根）也只有 `CanvasRenderer` + `PlayerUIRankingRow`，**不是布局组**。
//
// ⚠️ **坐标一律「绝对画布像素」** —— `MenuDraw.Node/Text/Rect/Hit` 收的都是**绝对矩形**（它们自己减父节点位置），
//    ⇒ 本文件里的行内常量是**行内坐标**，画之前一律过 `Abs(rowRect, …)`（别把行内坐标直接喂进去）。
// ============================ 与 `MatchLogRow` 的分工 ============================
// 两者共用同一个 `RowCtx`（取图 / 队列档 / 裁切边界），**不各写一份上下文**。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>一行要显示的东西（原版 `PlayerRankingRowData` / `AllianceRankingRowData` 的本地最小集）。
    /// 🔴 本地**一条都没有**（原版读服务器）—— 这张结构只为「自检能证明行画得对」而存在，见 `LeaderboardData`。</summary>
    public struct LeaderboardRowData
    {
        /// <summary>`Ranking`（名次）。</summary>
        public int Rank;
        /// <summary>`Name`（玩家名）。</summary>
        public string Name;
        /// <summary>`Guild Name`（联盟名 / 玩家所属公会）。**空串 ⇒ 原版整格关掉**（判据 ④）。</summary>
        public string Guild;
        /// <summary>`Points`。</summary>
        public string Points;
        /// <summary>`Icon` 的立绘名（`Avatar_&lt;阵营>_&lt;单位>`，走 `CardArt.Cosmetics`）。</summary>
        public string Avatar;
        /// <summary>是不是自己 —— 原版等于 `OwnPlayer`，决定画 `Background` 还是 `BackgroundHighlight`（判据 ③）。</summary>
        public bool IsSelf;  public string Badge; public int BadgeTier;   // 原版 `AllianceRankingRowData.Badge`（`GroupBadge`：`featuredTrophy.reward` 的 id · `tierLevel`）—— 我们拆平；空 ⇒ `Default_Badge`（同原版 `Draw(null)` 那一支），判据见 `AllianceBadgeArt`（与 `IsSelf` 同写一行 = 零行数变化，⛔ 别拆开：下面的账落点按行号钉着）
    }

    /// <summary>行族。**四款 = 两个家族 × 各自的两个变体**（判据 ①）。</summary>
    public enum LeaderboardRowFamily
    {
        /// <summary>`PlayerRankingRow`（`useZeroBasedRank = 1`）。</summary>
        Player,
        /// <summary>`PlayerRankingRow For Army` —— 与 `Player` **逐值相同**，只差 `useZeroBasedRank` 与字体特性。</summary>
        PlayerForArmy,
        /// <summary>`AllianceRankingRow Variant`（`RankingIcon` = `40k_UI_icon_ranked_Skirmish`）。</summary>
        Alliance,
        /// <summary>`AllianceRankingRow Skulls Variant`（`RankingIcon` = `40k_battle_Win Skull`）。</summary>
        AllianceSkulls,
    }

    /// <summary>排行榜行的**唯一一份**几何（两款行族共用；逐值来自正本 §B/§D）。</summary>
    public static class LeaderboardRow
    {
        /// <summary>行高 **100**、行距 **15**（`Content` 的 `VerticalLayoutGroup`：spacing 15 / align 1 UpperCenter；
        /// 三扇全屏榜与嵌入版**逐值相同**）。</summary>
        public const float RowH = 100f, RowGap = 15f;
        /// <summary>行宽 **1200**（内层 `Content` 实测 `360→1560`，左右各留 111）。</summary>
        public const float RowW = 1200f;

        // ---- 行内各件（**行内坐标**：x 从行左边起、y 从行顶边起；值 = 正本 §B 的绝对 rect − 行左上角）----
        //  `Background`/`BackgroundHighlight`（两族同）：1200×106.44，上下各溢出 3.22
        static readonly PxRect BgR = new PxRect(0f, -3.22f, 1200f, 103.22f);
        /// <summary>`Ranking`（名次）：`apos=(12,0)` 宽 100 高 71.915 · **hAlign = Center**。</summary>
        static readonly PxRect RankR = new PxRect(12f, 14.04f, 112f, 85.96f);
        /// <summary>玩家行的头像格（**这一层才是 Button**，判据 ②）。</summary>
        static readonly PxRect BorderR = new PxRect(135f, 0.98f, 255f, 107.42f);
        /// <summary>头像立绘（挂在 `border` 下，比 `border` 大一圈；`apos=(-11.5,11)` 204.635×167.11）。</summary>
        static readonly PxRect IconR = new PxRect(81.18f, -40.36f, 285.82f, 126.75f);
        /// <summary>联盟行的徽章格（`BadgeDrawer`；`Frame`/`Badge` 两张的图**运行期由 `AllianceBadgeDrawer.Draw` 灌**，判据与回落见 `AllianceBadgeArt`）。</summary>
        static readonly PxRect BadgeDrawerR = new PxRect(125.91f, 0f, 236.69f, 103.96f);
        static readonly PxRect NameHolderR = new PxRect(290f, 0f, 1023.95f, 100f);
        /// <summary>⚠️ `Name` / `Guild Name` 的**上下切分不再自己推**（铁律 18·0）：原版 `Name Holder` 是 `VerticalLayoutGroup`
        /// （`ctrlH 1` · `forceExpandH 0` · `align 3 MiddleLeft` · `spacing 0` · `padding 0`）⇒ 两行各取 TMP **首选高**、
        /// 整块垂直居中（算法只在类尾 `VlgStack` 一份）。**下面这两格只取 x 跨度**（`290..1000.79` · 序列化值）。</summary>
        static readonly PxRect NameR = new PxRect(290f, 6f, 1000.79f, 52f);   // ⚠️ 只有 x 跨度是判据；y 已改由类尾 `VlgStack` 按自然高算
        /// <summary>同上（只有 x 跨度有意义）。</summary>
        static readonly PxRect GuildR = new PxRect(290f, 50f, 1000.79f, 96f);
        /// <summary>`RankingIcon`：**右对齐族**（`a=(1,.5) p=(1,.5) apos=(-150,-1.7)`）⇒ 右缘 = 行宽 − 150。</summary>
        static readonly PxRect IconRankR = new PxRect(941.70f, -31.14f, 1050f, 134.53f);
        /// <summary>同上，`Skulls Variant` 那份（宽 60.016 高 91.807）。</summary>
        static readonly PxRect SkullRankR = new PxRect(989.98f, 3.10f, 1050f, 94.91f);
        /// <summary>`Points`：`a=(1,.5) p=(1,.5)` 140×77.974 ⇒ 右缘贴行右缘。</summary>
        static readonly PxRect PointsR = new PxRect(1060f, 11.27f, 1200f, 89.24f);

        // ---- 图 / 颜色 / 字号 ----
        /// <summary>行底 = Unity **内置** `Background`（32×32 · 九宫 10,10,10,10 · ppu 200）。
        /// 🔴 两行用的是**同一张图**，只靠 `m_Color` 区分（判据 ③）。取自
        /// `bundle_Warpforge_unitybuiltinassets/Texture2D/Background.png`（`工具/import_original_art.py` 的 `BUILTIN_IMAGES`）。</summary>
        const string ArtRowBg = "Background";
        static readonly Vector4 BgBorder = new Vector4(10f, 10f, 10f, 10f);
        /// <summary>`Background` 色（正本 §B：`(0.83,0.192,0.428,0.165)`）。</summary>
        public static readonly Color BgNormalTint = new Color(0.83f, 0.192f, 0.428f, 0.165f);
        /// <summary>`BackgroundHighlight` 色（正本 §B：`(0.978,1,0,0.165)`）。</summary>
        public static readonly Color BgHighlightTint = new Color(0.978f, 1f, 0f, 0.165f);
        static readonly Color GuildColor = new Color(1f, 0.643f, 0.373f, 1f);

        const string ArtAvatarBorder = "Player_Profile_Border";
        const string ArtRankIcon = "40k_UI_icon_ranked_Skirmish";     // `RankingIcon`（玩家行 / 联盟 Variant）
        const string ArtSkullIcon = "40k_battle_Win_Skull";           // `RankingIcon`（联盟 Skulls Variant）

        const float RankPx = 50.3f, NamePx = 40f, GuildPx = 30f, PointsPx = 43.2f;
        const float RankMin = 18f, NameMin = 18f, GuildMin = 18f, PointsMin = 18f;

        // ---- 行内队列档（相对 `RowCtx.Q`）----
        const int L_Bg = 0, L_Art = 2, L_Text = 4, L_Text2 = 5, L_Hit = 8;

        /// <summary>行内坐标 → **绝对画布坐标**（`MenuDraw.*` 收的是绝对矩形）。</summary>
        static PxRect Abs(PxRect row, PxRect local)
        {
            return new PxRect(row.x1 + local.x1, row.y1 + local.y1, row.x1 + local.x2, row.y1 + local.y2);
        }

        /// <summary>画一行。`r` = 行在**画布绝对坐标**里的矩形（左上原点，宽 `RowW`、高 `RowH`）。</summary>
        public static void Build(RowCtx c, Transform parent, PxRect r, LeaderboardRowData d,
                                 LeaderboardRowFamily fam)
        {
            if (c == null || parent == null) return;
            bool alliance = fam == LeaderboardRowFamily.Alliance || fam == LeaderboardRowFamily.AllianceSkulls;

            var row = MenuDraw.Node(parent, alliance ? "AllianceRankingRow" : "PlayerRankingRow", r);

            // ---- 底 + 高亮（判据 ③：**二选一**，不是「加一层」）----
            // 🆕 2026-10-03：**行底九宫格也吃 `c.Clip` 了**（此前这一处漏了 —— 滚动区里行底一直画到视口外，
            //    因为 `Nine` 那时根本没有 `clip` 参数）。判据 / 求交那一份 = `MenuDraw.Visible`（**唯一一份**求交；
            //    `ClipRect` 是它「顺带夹出可见矩形」的那版）。⚠️ 2026-10-07 更正（铁律 5 / A12①）：原文写的是
            //    「`MenuDraw.ClipRect`（唯一一份）」—— 收口后那两句是**同一份**。
            //    ⚠️ `BgR` **上下各溢出 3.22**（1200×106.44），压在视口边上的那一行正是靠这条截住的
            //    —— 整块在框外时 `Nine` 返回 null ⇒ **连节点一起不建**。
            MenuDraw.Nine(row, c.Art(ArtRowBg), Abs(r, BgR), BgBorder, 32f, 32f, c.Q + L_Bg,
                          d.IsSelf ? BgHighlightTint : BgNormalTint, true,
                          d.IsSelf ? "BackgroundHighlight" : "Background", clip: c.Clip);

            // ---- 名次（hAlign = **Center** ⇒ 不调 `AlignLeft`，`Label` 默认就是居中）----
            // 🆕 **2026-10-12（A333 + A336③）**：`Ranking`/`Name`/`Guild Name`/`Points` **四颗的原版读数
            //   逐值相同的一半**（两个行族 `PlayerRankingRow` 与 `AllianceRankingRow Variant` 各一份、四颗全同）：
            //   `m_fontSizeMax` **恰好等于各自的 `m_fontSize`**（50.3 / 40 / 30 / 43.2 ⇒ A333 上本来就对）·
            //   **`m_fontSizeBase` 四颗一律 `36.0`**（画布 px；判据 = `menu_dump.py` 不印 base ⇒ 另扫
            //   `bundle_menus_assets_all/MonoBehaviour/*.json`，本件实读；两个行族各 4 颗）。
            //   ⚠️ 于是这里**只补 base（36）、上限照旧传 `RankPx` 那一档**（两者在本题上等价，写死基数更贴近原版字段）。
            // 🔴 **2026-10-16（A799 · 生产 4/9）：这一格【会新裁】= 目的，⛔ 别「修」。**
            //   父链：`row` ← `parent` = `LeaderboardWindow._listContent`（该文件 `CardPresentation/Shell/LeaderboardWindow.cs` / `CardPresentation/Shell/LeaderboardWindow.cs` 的
            //   `Node(vp, "Content", …)`）← 两棵 `Scroll View` **各自的**那颗 `ViewportClip`
            //   （`CardPresentation/Shell/LeaderboardWindow.cs` 弹出棵 / `CardPresentation/Shell/LeaderboardWindow.cs` 嵌入棵）；`Build` 的唯一调用点 = `LeaderboardWindow.cs`。
            //   ⇒ 本处 `clip` 恒 `null`（`RowCtx.Clip` 那一对 2026-10-13 已删）⇒ A781 起由那颗节点接管
            //   ⇒ 压在视口边上的名次「Ranking」**第一次**被夹到视口沿（整行在外那一档早在 `CardPresentation/Shell/LeaderboardWindow.cs`
            //   `_scroll.Intersects` 挡掉、连节点都不建）。
            //   ✅ 为什么可以：判据 = 原版 `RectMask2D` 对文字与图片一视同仁（本行行底 `Nine` 早在裁）⇒ 更贴原版；
            //   本句**丢弃返回值**（居中档不接 `Label`）⇒ A798 的「整块在外 ⇒ `null`」在这句上无副作用。
            //   判据全文 → `资料/普查产出_1015/R2_A799全量表.md` §一① #4（同族 #5/#6/#7 = 本文件另外三处）。
            // 🔴 **2026-10-27（E9 · 账 90②）**：原版 `UIRankingRow.Config` 的三颗字是**无条件写**、
            //   写完再 `ToggleComponents(true)`（`out_cpp2il_dev_ilspy/UIRankingRow.cs:21-49`：
            //   `positionText.text = $"{rank}"; pointsText.text = …; nameText.text = …; ToggleComponents(true);`）
            //   ⇒ **空串 / 0 也照样把节点建出来并点亮**，⛔ 不是「没有就不建」。
            //   本处原来 `d.Rank > 0 ? … : ""` **连节点都不建**（`MenuDraw.Text` 返回 null 时下面那句丢弃返回值也无妨）
            //   ⇒ 与 `Name` 那句同族偏离，一并改掉。
            MenuDraw.Text(row, Abs(r, RankR), d.Rank.ToString(), Color.white,
                          "Ranking", RankPx, c.Q + L_Text, RankR.W, RankMin, RankPx, 36f, face: TmpFont.Face.LatinCardBody);

            // ---- 头像格（玩家族）/ 徽章格（联盟族）----
            if (!alliance)
            {
                var borderAbs = Abs(r, BorderR);
                var border = MenuDraw.Node(row, "border", borderAbs);
                MenuDraw.Rect(border, c.Art(ArtAvatarBorder), borderAbs, "Image", c.Q + L_Art, null, true, c.Clip);
                // `Icon` 挂在 `border` 下（**原版层级如此**，不是挂在行上）
                var iconAbs = Abs(r, IconR);
                Texture2D iconTex = null;
                if (!string.IsNullOrEmpty(d.Avatar))
                {
                    iconTex = CardArt.Cosmetics(d.Avatar);
                    if (iconTex == null) c.Art(d.Avatar);      // 记进宿主的 `MissingArt`
                }
                if (iconTex != null)
                    // 🔴 队列**必须比 `border` 高一档** —— `Player_Profile_Border` 那张图的**中心是不透明黑**
                    //    （实测 RGBA=(0,0,0,255)），两张同队列时谁盖谁由「到相机的距离」定 ⇒ 立绘会被压成黑块。
                    //    原版层级是 `border` → `Icon`（子件后画）⇒ 我们照它：边框在后、立绘在前。
                    MenuDraw.Rect(border, iconTex, iconAbs, "Icon", c.Q + L_Art + 1, null, true, c.Clip);
                // 判据 ②：**整格可点**（原版 Button 在 `border` 上、`target` = `Icon` 的 Image）
                // 🆕 2026-10-03：命中区也吃 `c.Clip` —— 判据 = 原版 `RectMask2D` 的**射线那一面**
                //    （`IsRaycastLocationValid` = `RectTransformUtility.RectangleContainsScreenPoint`）
                //    ⇒ 滚出视口的行**点不到**、压在视口边上的那行命中区**截到视口内**（`MenuDraw.Hit` 转调 `ClipRect`）。
                // 🆕 **2026-10-18（A1053）**：**命中区 = 可射线件的并集** —— 那颗 `Button` 的子树里
                //    `border`（120×106.44）与 **`border/Icon`（204.64×167.11）两颗都 `RT=1`**，
                //    而立绘**在四边都溢出边框**（上 41.33 / 下 19.33 / 左 53.82 / 右 30.82）
                //    ⇒ 并集 = **`Icon` 那个矩形**（⛔ 不是 `borderAbs` 的 120×106.44）。
                //    判据 = `python -I d:/tmp/wf_hit/rcpad.py bundle_menus_assets_all "PlayerRankingRow" --depth 6`
                //    （实读 `/PlayerRankingRow/border` = 120.00×106.44 · `/PlayerRankingRow/border/Icon` = **204.64×167.11**，
                //     且 `Icon` 的矩形**完整包含** `border` 的矩形 ⇒ 并集就是它）。
                //    ⚠️ **我们画的 `IconR`（`81.18,-40.36 → 285.82,126.75`）与它逐位同尺寸、同相对偏移**
                //    ⇒ 直接拿 `iconAbs` 当命中区（⛔ 不是另算一个数）。
                MenuDraw.Hit(border, "Hit", iconAbs, c.Q + L_Hit, () => OnRowClicked(d), clip: c.Clip);
            }
            else
            {
                // `BadgeDrawer` → `Frame` + `Badge`：原版这一支最后一跳是
                // `badgeDrawer.Draw(rowData.Badge)`（`out_cpp2il_dev_ilspy/AllianceUIRankingRow.cs:11-45`）。
                // 🔴 **2026-10-27（E9 · 账 90①）原来写「本地一份 `AllianceBadge` SO 都没有 ⇒ 判据空」——**
                //   **2026-10-28（B88-B7 + B89-E22）已作废**：16 份 SO 早在
                //   `assets_full/bundle_cosmeticsso_assets_all/MonoBehaviour/`，id→图 16/16 解出，
                //   落成 `Shell/AllianceBadgeArt.cs`（判据 → `B88_R8_安卓包徽章挖掘.md` §二）。
                //   本处两层的画法与档位回落**只走那一份**（⛔ 别在这儿另写一道）。
                var drawerAbs = Abs(r, BadgeDrawerR);
                var drawer = MenuDraw.Node(row, "BadgeDrawer", drawerAbs);
                if (AllianceBadgeArt.DrawTierFrame(drawer, drawerAbs, d.BadgeTier, "Frame", c.Q + L_Art) == null)
                    MenuDraw.Node(drawer, "Frame", drawerAbs);
                if (AllianceBadgeArt.Draw(drawer, drawerAbs, d.Badge, "Badge", c.Q + L_Art + 1) == null)
                    MenuDraw.Node(drawer, "Badge", drawerAbs);
            }

            // ---- 名字 + 公会名（判据 ④：`Guild` 空串 ⇒ 原版整格关掉 ⇒ 我们连节点都不建）----
            var holder = MenuDraw.Node(row, "Name Holder", Abs(r, NameHolderR));
            // 🔴 **2026-10-31（B106_W13 · 铁律 18·0）**：这里原来是 🔶 自己设计的「40px / 30px 各占一半」切分，现按原版字段复刻：
            //   `bundle_menus_assets_all` 的 8 个 `Name Holder` 实例逐值相同 —— `VerticalLayoutGroup` = `childControlHeight 1` ·
            //   `childForceExpandHeight 0` · `childAlignment 3 (MiddleLeft)` · `spacing 0` · `padding 0` · `childControlWidth 0`
            //   ⇒ **两行各取 TMP 首选高、上下相接、整块在 100 高的 holder 里垂直居中**。holder 内 y（顶 0 底 100）：
            //   `Name` 中心 = `50 − hG/2` · `Guild` 中心 = `50 + hN/2`；`Guild` 缺席 ⇒ `hG = 0` ⇒ `Name` 单独居中。
            {
                // 框高一律给 holder 的 100（= 原版 `m_SizeDelta.y`）：`Text` 内部按框高 autofit，给 100 才不会把 40px 的单行挤小。🔴 **2026-10-31（B106_W70）：这 100 只服务 autofit** —— 「整块在视口外 ⇒ 连节点都不建」那道粗筛（`MenuDraw.Text` 开头 `if (!Visible(r, _st.RenderClip)) return null;`）**另用设计帧的真实框** `MenuDraw.VisibleAbove(holder, Abs(r, NameR / GuildR), null)`；否则整高 100 会跨过视口底，压边行里本该不建的 `Guild Name` 会被建出来（A833 红）。两者走**同一条父链、同一个 `RenderClip`**（`MenuDraw.cs:356 Visible` / `:375 VisibleAbove` ⇒ `:2029`）。
                var nameBox = Abs(r, new PxRect(NameR.x1, NameHolderR.y1, NameR.x2, NameHolderR.y2));
                var nm = MenuDraw.VisibleAbove(holder, Abs(r, NameR), null) ? MenuDraw.Text(holder, nameBox, EffectiveName(d) ?? "", Color.white, "Name", NamePx, c.Q + L_Text,
                                       NameR.W, NameMin, NamePx, 36f, face: TmpFont.Face.LatinCardBody) : null;
                Label gn = null; PxRect guildBox = default;
                if (!string.IsNullOrEmpty(d.Guild))
                {
                    // 🔴 **A799：这一格【会新裁】= 目的，⛔ 别「修」**（`holder` ← `row` ← `_listContent` ← 那颗 `ViewportClip`；
                    //   `clip` 恒 `null` ⇒ A781 起压在视口边上的 `Name` / `Guild Name` 第一次被夹到视口沿）。判据 → `R2_A799全量表` §一① #5/#6。
                    guildBox = Abs(r, new PxRect(GuildR.x1, NameHolderR.y1, GuildR.x2, NameHolderR.y2));
                    if (MenuDraw.VisibleAbove(holder, Abs(r, GuildR), null)) gn = MenuDraw.Text(holder, guildBox, d.Guild, GuildColor, "Guild Name", GuildPx, c.Q + L_Text2,
                                       GuildR.W, GuildMin, GuildPx, 36f, face: TmpFont.Face.LatinCardBody);
                }
                // 🔵 自然高 + 整块垂直居中（算式 = 上面第 7 行；量高/摆位只有一份，在类尾 `VlgStack`）—— ⛔ 别在这儿再写一遍。
                VlgStack(holder, Abs(r, NameHolderR), nameBox, guildBox, nm, gn);
                // ② 原版 `Name` / `Guild Name` 的 `m_characterSpacing = 1.2` —— 🔴 必须排在 `AlignLeft` **之前**（见类尾 doc）。
                if (nm != null) nm.SetCharSpacing(NameGuildCharSpacing);
                if (gn != null) gn.SetCharSpacing(NameGuildCharSpacing);
                if (nm != null) MenuDraw.AlignLeft(nm, nameBox);
                if (gn != null) MenuDraw.AlignLeft(gn, guildBox);
            }

            // ---- 右端两件：`RankingIcon`（族徽 / 骷髅）+ `Points` ----
            bool skulls = fam == LeaderboardRowFamily.AllianceSkulls;
            MenuDraw.Rect(row, c.Art(skulls ? ArtSkullIcon : ArtRankIcon), Abs(r, skulls ? SkullRankR : IconRankR),
                          "RankingIcon", c.Q + L_Art, null, true, c.Clip);
            var pointsAbs = Abs(r, PointsR);
            // 🔴 **2026-10-16（A799 · 生产 7/9）：这一格【会新裁】= 目的，⛔ 别「修」。**
            //   同 #5/#6（`row` 直接作父件）⇒ 父链落到那颗 `ViewportClip`；`clip` 恒 `null`
            //   ⇒ A781 起压在视口边上的「Points」第一次被夹到视口沿。
            //   ✅ 返回值有守卫（下一句 `if (pts != null) MenuDraw.AlignLeft(...)`）。
            //   判据全文 → `资料/普查产出_1015/R2_A799全量表.md` §一① #7。
            var pts = MenuDraw.Text(row, pointsAbs, d.Points ?? "", Color.white, "Points", PointsPx,
                                    c.Q + L_Text, PointsR.W, PointsMin, PointsPx, 36f, face: TmpFont.Face.LatinCardBody);   // 🆕 A333/A336③：max 43.2 · base 36
            if (pts != null) MenuDraw.AlignLeft(pts, pointsAbs);
        }

        /// <summary>🆕 **2026-10-19（`A1385` `#70` · 铁律 11）**：自检两态夹具入口 —— **只重建本行那块行底
        /// 九宫格**（`Background` / `BackgroundHighlight`），行里别的子件一个都不碰。
        ///
        /// <para>🔴 **为什么需要它 / 为什么态二必须重建** → `MatchLogRow.RebuildBackgroundForTest` 的 doc
        /// （同一笔账、同一条判据）：`#70` 要「父链真带缩放时读出来的仍是设计矩形」，而态二**必须重建**
        /// 那棵树，否则局部位置还是态一冻结下来的值 ⇒ 两式逐位相同 = 假绿。</para>
        ///
        /// <para>⚠️ 重建用料**全部从旧块读回**（纹理 / 染色 / 队列 / 节点名）—— ⛔ 不要求调用方复刻宿主的
        /// `RowCtx`。`r` = 旧块的**设计矩形**（调用点用 `Editor/MainMenuScene.cs` 的 `DesignRectOf` 反解）。
        /// ⚠️ 名字要**原样保留**：`IsSelf` 那一档叫 `BackgroundHighlight`（自检按名字找它）。
        /// 返回新根；旧块不在 / 读不到纹理 ⇒ 返回 `null`（调用点**显式红**）。</para></summary>
        public static Transform RebuildBackgroundForTest(Transform row, PxRect r)
        {
            if (row == null) return null;
            var old = row.Find("Background") ?? row.Find("BackgroundHighlight");
            if (old == null) return null;
            var q0 = old.GetComponentInChildren<ImageQuad>(true);
            if (q0 == null || q0.Texture == null) return null;
            var tex = q0.Texture as Texture2D;     // ⚠️ 先取出来再 `DestroyImmediate`（`MenuDraw.Nine` 吃 `Texture2D`）
            if (tex == null) return null;
            Color tint = q0.Tint;
            int q = q0.RenderQueue - L_Bg;
            int sib = old.GetSiblingIndex();
            string nm = old.name;
            Object.DestroyImmediate(old.gameObject);
            var go = MenuDraw.Nine(row, tex, r, BgBorder, 32f, 32f, q, tint, true, nm);
            var root = go != null ? go.transform : null;
            if (root != null) root.SetSiblingIndex(sib);
            return root;
        }

        /// <summary>行被点（玩家族）。**原版是开那个玩家的档案窗**（`profileButton`）——
        /// 🆕 2026-10-03（§三第 29 条 A3②）：我们**照做**（开**同一扇** `PlayerProfileWindow`），
        /// 但走 `CreateFor(mgr, 名字)` 那一支 ⇒ 六页画的是「服务器数据、本地没有」的**如实说明**，
        /// 🔴 **不拿本地自己那一份冒充他**（那会是假信息）。
        /// 🆕 会话453（N-07a）：改走 `SocialProfile.OpenReusing(EffectiveName(d))` —— 仍保留下面这条 A177 的 `OpenByRef` 复用口径，
        /// 并在开好之后与好友/聊天/成员入口走同一套 `SocialProfile.Augment` 离线资料卡：本机确实保存的好友/同盟成员资料显示同一张
        /// 🔶 离线快照卡；本机不认识的（含本地模拟行）保留 `SocialProfile.OfflineBoundaryNote` 如实边界，⛔ 不伪造在线档案数据。
        /// 🆕 **2026-10-11（A177）**：改走 `WindowsManager.OpenByRef`（= 原版 `automaticallyLoadedWindows`
        /// 命中就复用）—— 原来直调 `CreateFor` ⇒ **连点两次叠出两扇**档案窗。
        /// 🔴 **键为什么带上玩家的名字**（这条是**我们挑的**、如实标注）：纯 prefab 引用的复用**不会**把新的
        /// `ViewedPlayer` 写回复用到的那个实例，而 `PlayerProfileWindow.Open()` 是照 `ViewedPlayer` 重建的
        /// ⇒ 只按 prefab 引用复用会让「先点 A、再点 B」显示 **A 的资料** —— 那是**静默错**（本工程红线）。
        /// 这个键的行为：**同一个人点两次 ⇒ 复用同一扇**；**换一个人 ⇒ 开另一扇**（内容永远对得上）。
        /// ⚠️ 判据缺口 = A217② 那条（「原版不重建时那 9 条入口靠什么刷新内容」**还没人查过**）——
        /// 查清之后若原版会刷新，本行应改回**纯 `PrefabRefProfile`** 并在复用那一支把新数据写进去。</summary>
        static void OnRowClicked(LeaderboardRowData d)
        {
            // 🔴 2026-10-28（B89-E22 · 账 90）：键与 `ViewedPlayer` 都走 `EffectiveName` —— 与`Name`那一格**同一份口径**，
            //   否则「自己那一行」会出现「显示我的名字、点开却是 `data.Name` 的档案」。原版按 **playerId** 取
            //   （`PlayerUIRankingRow.CheckProfile` 用 `playerId`、与名字无关），我们本地没有 id 这一格 ⇒ 名字是唯一可用的键。
            // 🆕 会话453（N-07a）：不再直调 `OpenByRef` + 裸 `CreateFor` —— 改走 `SocialProfile.OpenReusing`（同一个 SocialProfile
            //   共用口：内部仍是上面那把 `PrefabRefProfile + "|" + 名字` 的 `OpenByRef`，同一人复用/换人另开不变），开好后与
            //   好友/聊天/成员入口走同一套 `BuildSnapshot` + `Augment`：本机好友/同盟成员显示同一张 🔶 离线资料卡，
            //   未知的本地模拟行保留如实边界说明；不造任何对方数据（id 本地没有 ⇒ 不传）。
            string who = EffectiveName(d);
            SocialProfile.OpenReusing(who);
            Debug.Log("[Leaderboard] 点了第 " + d.Rank + " 名「" + (who ?? "") + "」⇒ **开他的档案窗**"
                      + "（原版 `profileButton` 的语义；经 SocialProfile.OpenReusing：OpenByRef 复用口径 + 离线资料快照/如实边界）");
        }

        /// <summary>🆕 **2026-10-28（B89-E22 · 账 90）**：这一行「这个人叫什么」——原版
        /// `UIRankingRow.Config` 那句 `nameText.text = data.OwnPlayer ? PlayerDataManager.playerName : data.Name`
        /// （`out_cpp2il_dev_ilspy/UIRankingRow.cs:21-49`）的等价物。
        /// <para>⚠️ **左支**（自己那一行）印的是**本机玩家的名字** <see cref="ProfileData.PlayerName"/>
        /// —— 全工程唯一一份（`Shell/ProfileData.cs:239`，档案窗改名窗写的就是它；原版是 `PlayerDataManager.playerName`）。
        /// ⛔ **别用 `d.Name` 顶**：夹具里 `IsSelf = true` 那行的 `Name` 是**数据侧**的串，两格不是同一个来源。</para>
        /// <para>⚠️ 原版这一格**不影响**点击目标（`PlayerUIRankingRow.CheckProfile` 按 `playerId` 取，与名字无关）；
        /// 我们本地没有 id 这一格 ⇒ 点击也用这个名字（见 `OnRowClicked`，两处**必须同源**，否则「显示我、点开他」）。</para></summary>
        public static string EffectiveName(LeaderboardRowData d)
        {
            if (!d.IsSelf) return d.Name;
            string mine = ProfileData.PlayerName;
            return string.IsNullOrEmpty(mine) ? d.Name : mine;
        }

        /// <summary>`Name Holder/{Name, Guild Name}` 两颗的**字距** —— 原版 TMP 的 `m_characterSpacing = 1.2`
        /// （**原样传、不换算**；`Label.SetCharSpacing` 的形参就是 TMP 那个字段本身）。
        ///
        /// <para>**判据**（2026-10-30 现读）：`python -I -X utf8 工具/menu_dump.py bundle_menus_assets_all
        /// "AllianceRankingRow Variant" --depth 6 --no-sprite` ⇒ `Name` 与 `Guild Name` 两颗都印 `字距=1.2`；
        /// **四款行族逐值相同**（`PlayerRankingRow` / `PlayerRankingRow For Army` / `AllianceRankingRow Variant` /
        /// `AllianceRankingRow Skulls Variant` 的这两颗**全是 1.2**）—— 所以本 builder（全项目**唯一一份**）里
        /// **无条件**加，⛔ 别按行族分支。同一次 dump 里 `Ranking` / `Points` **没有**这一列（= 0）⇒ ⛔ 别顺手给它们加。</para>
        ///
        /// <para>🔴 **次序：必须排在 `MenuDraw.AlignLeft` 之前**（本类里就是 `Text(...)` 之后、`AlignLeft(...)` 之前）。
        /// 机理 = `Label.AlignLeftOn` 头一句 `RefreshBounds()` 量的是**当时的** `WorldW`，再按 `WorldW×0.5` 反推节点 x；
        /// 而 `SetCharSpacing` **会改渲染宽度**、却**不刷 `_tmpW`** ⇒ 排在 `AlignLeft` **之后** = 那一行仍按**旧宽**摆、
        /// 字整体偏 `Δ字距宽/2`，**且不出声**。先例三笔：A471（`Shell/InboxWindow.cs`）· A475 / A490
        /// （`Shell/LiveOpsEventWindow.cs` 的 `SetCharSpacing(5f)`；断言 `Editor/MainMenuScene.cs:9326-9327` 明写
        /// 「若被挪回 `MenuDraw.AlignLeft` 之后 ⇒ 红」）⇒ 共件 `Shell/MenuWindowBase.cs:231-252` 的注释也写着
        /// 「🔴 次序不能反：改渲染宽度的两句必须排在 `AlignLeft` 之前」。
        /// ⚠️ `资料/完全复刻/报告/B101_P2_AUD02序列化非视觉参数.md:216` 那句「必须排在 `MenuDraw.AlignLeft` 之后」
        /// 与它自己引用的 `Editor/MainMenuScene.cs:9326` **相反** —— 以 `:9326` 为准（本处按「之前」实现）。</para>
        ///
        /// <para>⚠️ 为什么**不**走 `MenuDraw.Text` 的形参：那十个形参里**没有 `charSpacing`**
        /// （见 `Shell/MenuWindowBase.cs` 的 A1191 裁定）⇒ 只能在调用点补一次。
        /// ⚠️ 点阵后端（`_tmp == null`）没有「字距」这回事 —— `SetCharSpacing` 自己会**出声**（红线：不许静默失败）。</para></summary>
        public const float NameGuildCharSpacing = 1.2f;

        /// <summary>🆕 **2026-10-31（B106_W13）**：原版 `Name Holder` 那套 `VerticalLayoutGroup` 的等价实现
        /// （判据 = `bundle_menus_assets_all` 里 `Name Holder` 的序列化字段，8 个实例逐值相同）。
        /// <para>原版字段：`m_ChildControlHeight 1` · `m_ChildForceExpandHeight 0` · `m_ChildAlignment 3 (MiddleLeft)` ·
        /// `m_Spacing 0` · `m_Padding 0` · `m_ChildControlWidth 0` ⇒ **每个子件高 = 自己的 TMP 首选高**、上下相接、
        /// 整块在 holder 里**垂直居中**；**宽不动**（`ctrlW 0` ⇒ 宽保持 `m_SizeDelta.x` = 710.788）。</para>
        /// <para>算式（holder 内 y，top 0 / bottom = `holderAbs.H`）：`Name 中心 = H/2 − hG/2` · `Guild 中心 = H/2 + hN/2`；
        /// `Guild` 缺席 ⇒ `hG = 0` ⇒ `Name` 单独居中。**这就是原版 VLG `SetChildrenAlongAxis` 在本构型下的闭合形式**，
        /// ⛔ 不是我们挑的近似（对照：旧写法「40px / 30px 各占一半」才是 🔶 自己设计，已删）。</para>
        /// <para>⚠️ 本函数只管**框心与框高**；**左对齐仍由调用点的 `MenuDraw.AlignLeft` 做**（它同时负责重裁那一刀）。</para></summary>
        /// <param name="nameX">`Name` 的**绝对画布** x 跨度（只取 `x1/x2`；y 由本函数算）。</param>
        /// <param name="guildX">同上（`Guild`）。`guild == null` 时不用。</param>
        static void VlgStack(Transform holder, PxRect holderAbs, PxRect nameX, PxRect guildX,
                             Label name, Label guild)
        {
            if (holder == null) return;
            float half = holderAbs.H * 0.5f;
            float hN = PrefH(name, holderAbs.H, NamePx);
            float hG = PrefH(guild, holderAbs.H, GuildPx);
            if (name != null) PlaceAt(name, holder, nameX.x1, nameX.x2, holderAbs.y1 + half - hG * 0.5f, hN);
            if (guild != null) PlaceAt(guild, holder, guildX.x1, guildX.x2, holderAbs.y1 + half + hN * 0.5f, hG);
        }

        /// <summary>`VlgStack` 的量高那半步：`Label.WorldH`（TMP `textBounds` 的真测量 · 世界单位）→ 画布 px。
        /// <para>⚠️ 量不出 / 天文数字（未激活的 `textBounds` 哨兵）时**退回字面量并出声** —— 本工程红线「不许静默失败」。</para></summary>
        static float PrefH(Label lb, float capPx, float fallbackPx)
        {
            if (lb == null) return 0f;
            float h = lb.WorldH / LayoutSpace.Px(1f);
            if (h > 0.01f && h <= capPx) return h;
            Debug.LogWarning("[Leaderboard] `" + lb.name + "` 的 TMP 首选高量不可信（" + h.ToString("F1") + "px，holder "
                             + capPx.ToString("F0") + "px）⇒ 退回字面量 " + fallbackPx.ToString("F1") + "px 摆位（⛔ 不静默）");
            return fallbackPx;
        }

        /// <summary>`VlgStack` 的摆位那半步：框心落在**绝对画布** y = `cy`、框高 = `h`（x 用传入的绝对跨度）。</summary>
        static void PlaceAt(Label lb, Transform holder, float x1, float x2, float cy, float h)
        {
            lb.transform.localPosition = MenuDraw.Local(holder, x1, cy - h * 0.5f, x2, cy + h * 0.5f);
        }
    }
}
