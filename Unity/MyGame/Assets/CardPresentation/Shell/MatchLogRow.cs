// MatchLogRow.cs — **对局历史那一行**（原版 `logPrefab` / 节点名 `Match Log`）的**唯一一份** builder
//
// ============================ 为什么要抽出来 ============================
// 🔴 原版 `BattleLogTab.logPrefab` 与 `BattleLogPopup.logPrefab` 是**同一个 prefab**
// （两处 MB 的 `logPrefab` 都指 `m_PathID 8607776031950241599`，判据 →
// `资料/普查产出_0927/对局历史_行模板与弹窗.md` §B·补列 ①）。
// ⇒ 两扇窗的行**必须是同一份几何/同一套判据**，所以这里**只写一份**，
// `BattleLogTab`（档案窗第 4 页）与 `BattleLogPopup`（独立弹窗）都调它。
// 出处：`资料/普查产出_0927/档案窗_BattleLog与页签按钮.md` §A·1/§A·4/§B（行模板那一张表）·
// `对局历史_行模板与弹窗.md` §A（prefab 根 `-5579061773596819649` 的 32 节点）。
//
// ⚠️ **2026-09-27 从 `BattleLogTab` 原样搬出来**（常量与算式一字未改），只多了一层「画图上下文」
//    （取图 / 队列档 / 裁切边界），好让两扇窗共用。
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>行 builder 的**画图上下文**：两扇窗各给自己的一份。</summary>
    public class RowCtx
    {
        /// <summary>取图（取不到会记进宿主自己的 `MissingArt`）。</summary>
        public System.Func<string, Texture2D> Art;
        /// <summary>本行的**队列基档**（行内各层用 `Q + 偏移`）。</summary>
        public int Q;
        /// <summary>裁切边界（画布像素；`null` = 不裁）—— 这是**显式覆盖那一档**。
        /// 🔴 **2026-10-13（A435 阶段 2 · 丙）**：两扇宿主（`BattleLogTab` / `BattleLogPopup`）与
        /// `LeaderboardWindow` **已经不再写它**（原来是「画内容前设一次、画完清掉」那一对）——
        /// 裁切状态迁到了**视口节点**上（那一颗 `ViewportClip`），本 builder 传下去的 `null`
        /// 会由 `MenuDraw.*` 沿父链解析到它（`ViewportClip.Resolve` 第 2 支）。
        /// ⚠️ 字段**留着**（= 「显式形参可覆盖节点」那一档，同 `GameWindow.Clip` / `SocialPage.Clip` 的处置）；
        /// 生产路径上它恒为 `null`。⛔ 别把它删掉又不改四处读点（那会连带 `LeaderboardRow` 一起编不过）。</summary>
        public PxRect? Clip;
    }

    /// <summary>对局历史的一行。**唯一的一份**（见文件头）。</summary>
    public static class MatchLogRow
    {
        // ============================================================ 行本身
        /// <summary>行高 **203.20** · 行距 **25**（`Content` 的 `VerticalLayoutGroup` spacing 25 / UpperLeft）。
        /// ⚠️ 这两个数**两扇窗都一样**（`Battle Log Tab` 与 `Battle Log Popup` 的 `Content` 各一份，
        /// 但参数逐值相同）—— 弹窗那份的 `Matches` 只差 `ScrollRect.m_MovementType`（**Clamped** vs Elastic）。</summary>
        public const float RowH = 203.20f, RowGap = 25f;

        // ---- 行底板 ----
        const string ArtRowBg = "UI_Deck_Information_submenu_Back";
        static readonly Vector4 RowBorder = new Vector4(18f, 18f, 18f, 18f);

        // ---- 行内（锚点/pos/sizeDelta 全照 §A·1 的表；用 `UguiRect.Child` 算，别手抄绝对坐标）----
        static readonly Vector2 ResultA = new Vector2(0.5f, 1f), ResultP = new Vector2(0.5f, 1f);
        static readonly Vector2 ResultPos = new Vector2(0f, -16f), ResultSz = new Vector2(250f, 80f);
        const float ResultPx = 65.35f, ResultAutoMin = 40f;
        /// <summary>🆕 会话440（D4-P2-003 C8）：原版 `Result` auto max = **75**（序列化当前 65.35 只是初始字号）；旧码把上限钳在65.35。</summary>
        const float ResultAutoMax = 75f;
        // 🆕 会话440（D4-P2-003 C3/C4）：原版材质实读的 FaceColor（取证原版P2静态取证 §C.3.2）。
        // 🆕 **会话446（SHELL-D4-010）**：面色不再靠顶点色 —— `MatchLogTypeface.Apply` 把原版材质的面色/膨胀/描边
        //   写进 TMP 私有材质（顶点色归白，与原版 m_fontColor=(1,1,1,1) 同构）。下面四个常量**降级为兜底**：
        //   只有在拿不到 TMP 材质（点阵后端/字体资产缺席）或汉字回退档里 Apply 失败时才当顶点色用（⛔ 不静默变白）。
        static readonly Color ResultVictoryInk = new Color(0f, 1f, 0f, 1f);                 // Asar-Regular Green Face(0,1,0)（兜底顶点色）
        static readonly Color ResultDefeatInk = new Color(1f, 0.063f, 0f, 1f);              // Asar-Regular Red HDR(2.996,.063,0) 的 LDR 兜底（材质档写原值 HDR）
        static readonly Color ResultDrawInk = new Color(1f, 0.808f, 0.514f, 1f);           // Asar-Regular Cream(1,.808,.514)（兜底顶点色）
        static readonly Color HeroCreamInk = new Color(0.9922f, 0.8676f, 0.7333f, 1f);     // Pragati Light Cream Face（Hero Name / skullCounter；兜底）
        static readonly Color AsarCreamInk = new Color(1f, 0.8472f, 0.7406f, 1f);          // Asar Cream light outline Face（Player Name / Alliance Name；兜底）
        static Color ResultInk(BattleLogData.Outcome r)
        {
            switch (r)
            {
                case BattleLogData.Outcome.Victory: return ResultVictoryInk;
                case BattleLogData.Outcome.Defeat: return ResultDefeatInk;
                default: return ResultDrawInk;
            }
        }
        static readonly Vector2 ModeA = UguiRect.A01, ModeP = UguiRect.P01;
        static readonly Vector2 ModePos = new Vector2(20f, -25f), ModeSz = new Vector2(210f, 76.6f);
        const float ModePx = 40f, ModeAutoMin = 20f, ModeAutoMax = 40f;

        /// <summary>🆕 **2026-10-24（`E12` P1-9，调度台落）**：模式串 → **官方词条**。
        /// <para>原来这里直接印 `m.Mode`（= `PlayModeNames.Name` 的**枚举名**），玩家看到的是
        /// `OfflinePractice` 这种内部标识符。官方表里 `Battle/MatchType/*` 只有 7 个键，
        /// ⇒ **只映无歧义的几档**；认不出的**保留枚举名并出声**（⛔ 不编词）。</para>
        /// <para>⚠️ `Skirmish → FastMode`（= `Unranked Skirmish` /「未排名的小冲突」）是**推断**：
        /// 原版「小冲突」就是未排名的 skirmish（`FastModeRanked` 是另一档「小规模战斗」）。
        /// `RankedFriendly` 落在哪一档**判据不足** ⇒ 不映。</para>
        /// <para>🆕 **2026-10-24（真机 F12）补 `OwnDeckTraining`** —— 真机对局记录里它**原样印了枚举名**
        /// （截图 `60_battlelog3.png`）。官方表里**没有** `Battle/MatchType/OwnDeckTraining` 这条键
        /// （现读 `Unity/数据/游戏数据/官方本地化_en+zh-CN.json`：`Battle/MatchType/*` 共 7 条 =
        /// `Ranked / Practice / FastMode / FastModeRanked / Unranked / ClosedDeck / Draft`），
        /// 但**「显示哪一条」的原版判据在反编译里**（第一权威）：
        /// `MatchData__GetMatchType.c` 的 `switch(PlayModes)` —— `case 6`（`OfflinePractice`）与
        /// **`case 0xc`（`OwnDeckTraining`）都 `return 0x32 = 50`**，而 `50 = MatchType.PracticeOffline`
        /// （`il2cpp_out/dump.cs` 的 `enum MatchType`）⇒ **这两种模式在原版走同一个 `MatchType`**
        /// ⇒ 玩家看到的串必然一样 ⇒ 映到已经接好的 `Practice` 那条**不是编词**，是照原版这条等价关系。
        /// ⚠️ 仍属**推断链**（`MatchType → 词条` 那一跳是靠 `OfflinePractice` 已接的那条反推的），如实标着。</para></summary>
        static readonly Dictionary<string, string> ModeLocKeys = new Dictionary<string, string>
        {
            { "Classic",          "Battle/MatchType/Ranked" },
            { "OfflinePractice",  "Battle/MatchType/Practice" },
            { "PracticeLodge",    "Battle/MatchType/Practice" },
            { "OwnDeckTraining",  "Battle/MatchType/Practice" },   // ← 2026-10-24 F12：`GetMatchType(0xc) == GetMatchType(6) == 50`
            { "Skirmish",         "Battle/MatchType/FastMode" },
            { "ClosedDeck",       "Battle/MatchType/ClosedDeck" },
        };
        static readonly HashSet<string> ModeWarned = new HashSet<string>();

        static string ModeText(string mode)
        {
            if (string.IsNullOrEmpty(mode)) return "";
            string key;
            // 闸与取值口必须同一套口径：取值走 `Loc.OfficialCurrent`（官方全表）⇒ 闸用三档宽谓词
            // （原来用 `HasEntry` 只查手写表 —— 典型错配；现读 `Battle/MatchType/*` 7 条三档都有 ⇒ 行为不变）。
            if (ModeLocKeys.TryGetValue(mode, out key) && Loc.HasAnyTerm(key)) return Loc.OfficialCurrent(key);
            if (ModeWarned.Add(mode))
                Debug.LogWarning($"[BattleLog] 模式串「{mode}」没有官方 `Battle/MatchType/*` 词条"
                               + " ⇒ **按枚举名原样显示**（⛔ 不编词；键表见 `Battle/MatchType/*` 那 7 条）");
            return mode;
        }
        /// <summary>两个圆钮：`a=(1,.5) p=(.5,.5)`，`ReplayButton` pos=(−64,43.08)、`PinButton` pos=(−141.87,43.08)，65×65。</summary>
        static readonly Vector2 BtnA = new Vector2(1f, 0.5f), BtnSz = new Vector2(65f, 65f);
        const float ReplayDx = -64f, PinDx = -141.87f, BtnDy = 43.08f;
        const string ArtBtn = "40k_general_bt_yellow", ArtReplay = "40k_general_bt_yellow_replay",
                     ArtPin = "40k_general_bt_yellow_pin_replay";

        /// <summary>`Player Info`：`a=(0,0)-(0.5,1)`（左半边）· `Enemy Info`：`a=(0.5,0)-(1,1)`（右半边）。</summary>
        static readonly Vector2[] SideA = { UguiRect.A00, new Vector2(0.5f, 0f) };
        static readonly Vector2[] SideB = { new Vector2(0.5f, 1f), UguiRect.A11 };
        // 我方（0）与敌方（1）逐个数值 —— **两份不是镜像**（每一条都不同，见 §A·1 的表体）
        static readonly Vector2[] HeroA = { new Vector2(1f, 0.5f), new Vector2(0f, 0.5f) };
        static readonly Vector2[] HeroP = { new Vector2(1f, 0.5f), new Vector2(0f, 0.5f) };
        static readonly Vector2[] HeroPos = { new Vector2(-148f, 45f), new Vector2(148f, 45f) };
        static readonly Vector2[] HeroSz = { new Vector2(340f, 50f), new Vector2(360f, 50f) };
        const float HeroPx = 45f, HeroAutoMin = 18f;
        static readonly Vector2[] NamePos = { new Vector2(-150f, -40f), new Vector2(165f, -40f) };
        static readonly Vector2[] NameSz = { new Vector2(305.036f, 50f), new Vector2(276.45f, 50f) };
        const float NamePx = 38f, NameAutoMin = 12f;
        static readonly Vector2[] ClanPos = { new Vector2(-163f, -77f), new Vector2(165f, -77f) };
        static readonly Vector2[] ClanSz = { new Vector2(250f, 50f), new Vector2(338f, 50f) };
        const float ClanPx = 30f, ClanAutoMin = 10f;
        /// <summary>🆕 会话446（SHELL-D4-013 ③ · 取证 §C.3.1）：原版我方 `Player Info/Alliance Name` 的
        /// `m_margin.x = −89.21039`（其余 y/z/w = 0；敌方 margin 全 0）。负左余量 = 右对齐的长联盟名可向左多占
        /// 89.21039px ⇒ 可用行宽 250+89.21039 = **339.21039**，右缘不动（仍贴我方框右沿）。
        /// 敌方 `Alliance Name` margin 全 0（该侧宽 338 已自带余量）。</summary>
        public const float OwnClanMarginLeftPx = -89.21039f;
        static readonly Vector2[] ScoreA = { new Vector2(0f, 0.5f), new Vector2(1f, 0.5f) };
        static readonly Vector2[] ScoreP = { new Vector2(0f, 0.5f), new Vector2(1f, 0.5f) };
        static readonly Vector2[] ScorePos = { new Vector2(128.51f, -40f), new Vector2(-142.1f, -40f) };
        static readonly Vector2 ScoreSz = new Vector2(116.45f, 50f);
        const float ScorePx = 46.25f, ScorePxEnemy = 35.85f, ScoreAutoMin = 12f;
        /// <summary>🆕 会话446（C9 字号上限 · 取证 §C.3.1）：两侧 Score 的 `m_fontSizeMax` 都是 **50**（当前值才分 46.25/35.85）；
        /// 旧码把上限钳在"当前 px" ⇒ 敌方上限只有 35.85。min12 / base36 不变。</summary>
        const float ScoreAutoMax = 50f;
        /// <summary>Pragati Light Cream（Hero Name / skullCounter）= `Pragati-Regular Light Cream` 的 `m_sharedMaterial`。</summary>
        const float SkullCntAutoMax = 45f;
        static readonly Vector2[] ScIcPos = { new Vector2(63.51f, -40f), new Vector2(-71.1f, -40f) };
        static readonly Vector2 ScIcSz = new Vector2(65f, 65f);
        const string ArtScoreIcon = "40k_UI_icon_ranked_Skirmish";
        /// <summary>`Score Icon (1)`（阵营图标）：🔴 **两份都是 `a=(0,.5) p=(0,.5)`** ——
        /// 敌方那一份与它自己的 `Score`/`Score Icon`（都是 `a=(1,.5)`）**不同**，别当成同一套。</summary>
        static readonly Vector2 FacA = new Vector2(0f, 0.5f), FacP = new Vector2(0f, 0.5f);
        static readonly Vector2[] FacPos = { new Vector2(9.68039f, -40f), new Vector2(651.87f, -40f) };
        static readonly Vector2 FacSz = new Vector2(53.8296f, 53.8295f);
        /// <summary>原版根 prefab 里 `Score Icon (1)` 的出厂 sprite（`40k_DeckSelection_icon_FactionSororitas`）。
        /// 🔴 **会话446（SHELL-D4-013 ①）起它不再被画上屏**：原版该 Image 的显隐由 `armyImage.gameObject.SetActive(flag2)`
        /// 决定，未进现代排位窄分支时**隐藏**（不会露出厂图，见 `BattleLogData.ArmyGlyphEligible` 的原始 C 判据）；
        /// 进分支时 sprite 被换成该督军卡的真实阵营图（`Core/ArmyIcons.cs` 的 13 条，`IconsByArmySO` 逐字节解出）。
        /// 本常量只留作「出厂占位是谁」的对照记录，⛔ 不要再拿它当兜底图。</summary>
        const string ArtFactionIcon = "40k_DeckSelection_icon_FactionSororitas";
        static readonly Vector2 SkullA = UguiRect.P50c, SkullP = UguiRect.P50c;
        static readonly Vector2[] SkullPos = { new Vector2(250f, -40f), new Vector2(-250f, -40f) };
        static readonly Vector2 SkullSz = new Vector2(100f, 100f);
        const string ArtSkull = "40K_missions_icon_Daily_skulls";
        /// <summary>`skullCounter`（`x N`）的位置。🔴 **2026-09-27 订正**：原来写 **-115 / -548**，
        /// 那是**场景里那个实例**的值；而行是 `Instantiate(logPrefab)` 出来的 ⇒ 该用 **prefab 根
        /// `-5579061773596819649`** 上那份 = **-104.9 / -536.7**（普查 §A·1 + §D1，直读原始 JSON）。
        /// 差 10.1px 看着小，但**行为差异是真的**（行来自 prefab、不来自场景）。</summary>
        static readonly Vector2[] SkullCntPos = { new Vector2(-104.9f, -75.677f), new Vector2(-536.7f, -75.677f) };
        static readonly Vector2 SkullCntSz = new Vector2(61.5863f, 28.6458f);
        /// <summary>🆕 2026-12-26（会话440 · D4-P2-003 C1）：`skullCounter` 两边都锚**右中 (1,.5)**。
        /// 旧码复用了 `HeroA/HeroP`（敌方 = 左中 (0,.5)）⇒ 同一 pos.x=−536.7 下我方碰巧对、敌方左缘被推到行内
        /// x≈186（屏上悬空 `x3` 的直接根因）。判据 = 原版根 prefab `GameObject/Match Log.prefab` 的 `Enemy Info/skullCounter`
        /// anchorMin=anchorMax=pivot=(1,.5)；取证 `取证/会话440/D4_p2/原版P2静态取证.md` C1。⛔ 别再用 Hero 的锚。</summary>
        static readonly Vector2[] SkullCntA = { new Vector2(1f, 0.5f), new Vector2(1f, 0.5f) };
        static readonly Vector2[] SkullCntP = { new Vector2(1f, 0.5f), new Vector2(1f, 0.5f) };
        const float SkullCntPx = 30.2f, SkullCntAutoMin = 18f;
        /// <summary>`Details/Sword`（`40k_main_bt_play` 124×109）—— 100×100 居中偏下。</summary>
        static readonly Vector2 SwordPos = new Vector2(0f, -40f), SwordSz = new Vector2(100f, 100f);
        const string ArtSword = "40k_main_bt_play";
        /// <summary>`Enemy Info/GameObject`（`UIGenericEventCatcher` + `NonDrawingGraphic`，**不可见**）
        /// —— 原版那块是「点敌方那块 ⇒ `BattleLogPlayerDisplay.OnPlayerClicked`（开他的档案）」。
        /// 我们照它建一个**透明命中区**（`Hit`），动作见 `OnEnemyClicked`。</summary>
        static readonly Vector2 CatcherA = UguiRect.P50c, CatcherPos = new Vector2(-13.225f, -36.25f);
        static readonly Vector2 CatcherSz = new Vector2(343.55f, 72.5f);

        // ---- 行内队列档（相对 `RowCtx.Q`；HUD/窗口那一档在别处，互不重叠）----
        const int L_Bg = 0, L_Art = 2, L_Text = 3, L_Text2 = 4, L_Btn = 5, L_BtnIcon = 6, L_Hit = 7;

        // ============================================================ 画图转发（只有 `MenuDraw` 那一份实现）

        static Transform Node(Transform p, string n, PxRect r) { return MenuDraw.Node(p, n, r); }

        static ImageQuad Rect(RowCtx c, Transform p, string art, PxRect r, string n, int off,
                              Color? tint = null, bool keepAspect = false)
        {
            var tex = art == null ? CardArt.Solid() : c.Art(art);
            return MenuDraw.Rect(p, tex, r, n, c.Q + off, tint, keepAspect, c.Clip);
        }

        /// <summary>行底九宫格。🆕 2026-10-03：**`c.Clip` 也传下去了**（此前这一处漏了 —— 滚动区里
        /// 日志行底一直画到视口外，因为 `MenuDraw.Nine` 那时根本没有 `clip` 参数）。
        /// 求交那一份 = `MenuDraw.Visible`（**唯一一份**求交；`ClipRect` 是它「顺带夹出可见矩形」的那版）；
        /// ⚠️ 2026-10-07 更正（铁律 5 / A12①）：原文写「`MenuDraw.ClipRect`（唯一一份）」—— 收口后那两句是同一份。
        /// 整块在框外 ⇒ `Nine` 返回 null（连节点一起不建）。
        /// 🔴 **2026-10-13（A435 阶段 2 · 丙）**：这里传的 `c.Clip` 生产上恒 `null` ⇒ `MenuDraw.Nine` 内部
        /// 沿父链解析到**视口节点**（`ViewportClip`）——本文件三处（`Rect` / `Nine` / `Hit`）都走同一个口，
        /// ⛔ 不用改（只有上面那个「纯矩形」的 `ClipRect` 必须换成 `ClipRectAbove`）。</summary>
        static GameObject Nine(RowCtx c, Transform p, string art, PxRect r, Vector4 b, string n, int off)
        {
            var tex = c.Art(art);
            return tex == null ? null : MenuDraw.Nine(p, tex, r, b, tex.width, tex.height, c.Q + off, null, true, n,
                                                      clip: c.Clip);
        }

        /// <summary>🆕 **2026-10-19（`A1385` `#70` · 铁律 11）**：自检两态夹具入口 —— **只重建本行那块行底
        /// 九宫格**（`Background`），行里别的子件一个都不碰。
        ///
        /// <para>🔴 **为什么需要它**：`#70` 那条断言要的是「**父链真带缩放时**，`MenuDraw.UnionQuadRectPx`
        /// 读出来的仍是**设计矩形**」，而态二**必须重建**那棵树（否则块的局部位置还是态一冻结下来的值
        /// ⇒ 两式逐位相同 = 假绿）。整窗重建（`BattleLogTab.RebuildRows` / `BattleLogPopup.RebuildForTest`）
        /// 会把滚动偏移与调用点手里的行句柄一起换掉 ⇒ 这里只换**一块子件**（行句柄仍有效）。</para>
        ///
        /// <para>⚠️ 重建用料**全部从旧块读回**（纹理 / 染色 / 渲染队列）—— ⛔ 不要求调用方复刻宿主的
        /// `RowCtx`（`Art` / `Q` 都是宿主的私有状态）。`r` = 旧块的**设计矩形**（调用点用
        /// `Editor/MainMenuScene.cs` 的 `DesignRectOf` 反解；⛔ 别写死原版常量 —— 那个 rect 是运行时排出来的）。</para>
        /// <para>返回新根；旧块不在 / 读不到纹理 ⇒ 返回 `null`（调用点**显式红**，别当成功）。</para></summary>
        public static Transform RebuildBackgroundForTest(Transform row, PxRect r)
        {
            if (row == null) return null;
            var old = row.Find("Background");
            if (old == null) return null;
            var q0 = old.GetComponentInChildren<ImageQuad>(true);
            if (q0 == null || q0.Texture == null) return null;
            var tex = q0.Texture as Texture2D;     // ⚠️ 先取出来再 `DestroyImmediate`（`MenuDraw.Nine` 吃 `Texture2D`）
            if (tex == null) return null;
            Color tint = q0.Tint;
            int q = q0.RenderQueue - L_Bg;
            int sib = old.GetSiblingIndex();      // 兄弟序照旧（同队列的分层靠它，见 `ImageQuad` 的排序口径）
            Object.DestroyImmediate(old.gameObject);
            var go = MenuDraw.Nine(row, tex, r, RowBorder, tex.width, tex.height, q, tint, true, "Background");
            var root = go != null ? go.transform : null;
            if (root != null) root.SetSiblingIndex(sib);
            return root;
        }

        /// <summary>`ProfilePage.Text` **那条语义一字不改**：限宽换行只在 `wrap` 时给、自适应字号只在 `autoFit` 时给
        /// （**别用 `SetFontSize(px/108)`** —— 那会大 2.7 倍；底层 `MenuDraw.Text` 走的是 `SetGlyphHeight`）。</summary>
        static Label Text(RowCtx c, Transform p, string s, PxRect r, Color col, string n, float px, int off,
                          bool autoFit = false, float autoMinPx = 0f, bool alignLeft = false, bool wrap = false,
                          float autoMaxPx = -1f, TmpFont.Face face = TmpFont.Face.LatinCardBody,
                          MatchLogTypeface.Style ink = MatchLogTypeface.Style.Default, bool alignRight = false)
        {
            // 🔴 2026-10-03：这条守卫原来**只判横轴**、而且是**第二份「整块在框外」**（另一份在
            //   `MenuDraw.ClipRect` 里）⇒ 收口到唯一那一份，顺带把**纵轴**也覆盖上
            //   （压在视口上/下的那几行文字以前照样建出来，靠 `Label` 自己不裁 ⇒ 会画到视口外）。
            //   ⚠️ 它**只管「建不建」**，不真裁 —— 「`Text` 要不要按矩形裁掉一半」是另一条账（本件不做）。
            //   🔴 **2026-10-13（A435 阶段 2 · 丙）**：改走 **`ClipRectAbove`**（节点态那一版）——
            //   本 builder 的调用方**已经不再写 `c.Clip`** ⇒ 不换这一句的话 `c.Clip` 恒 `null`、
            //   这条守卫会**永远放行**（静默：压在视口外的文字照建），而画面「看着没问题」。
            //   ⛔ 别改回裸 `ClipRect`（它手上没有 `Transform` ⇒ 天然到不了节点）。
            if (!MenuDraw.ClipRectAbove(p, r, c.Clip, out _)) return null;
            // 🔴 **2026-10-16（A799 · 生产 8/9）：这一句【会新裁】= 目的，⛔ 别「修」。**
            //   本口是 `Match Log` **每一行所有字段**共用的 builder，两个调用点**都在视口节点之下**：
            //   ① `BattleLogPopup.cs` 的 `_content` 传 `_content`（该文件 `Shell/BattleLogPopup.cs`，VC @`Shell/BattleLogPopup.cs`）
            //   ② `BattleLogTab.cs` 的 `_content` 传 `_content`（该文件 `Shell/BattleLogTab.cs`，VC @`Shell/BattleLogTab.cs` 的 `Build`）。
            //   ⇒ `MenuDraw.Text` 这一句没传 `clip`（恒 `null`）⇒ A781 起由**调用方那一棵**的节点接管
            //   ⇒ 压在视口边上的那一行文字第一次被夹到视口沿。
            //   ⚠️ 与上面那句 `ClipRectAbove`（A435 阶段 2 · 丙）**不是同一件事**：那条只挡「**整块**在框外
            //   ⇒ 不建」，**部分越界的那一刀**正是 A781 新给的（此前本口只建不裁 —— 上面那段注释末句自陈
            //   「『`Text` 要不要按矩形裁掉一半』是另一条账」，本处就是那条账的落点）。
            //   ✅ 为什么可以：判据 = 原版 `RectMask2D` 对文字与图片一视同仁（本行行底 `Nine` 早在裁）⇒ 更贴原版。
            //   判据全文 → `资料/普查产出_1015/R2_A799全量表.md` §一① #8。
            var lb = MenuDraw.Text(p, r, s, col, n, px, c.Q + off, face: face);
            if (lb != null)
            {
                // 🆕 会话446（SHELL-D4-013 ④ · C7/C6）：原版逐颗 TMP 的**水平对齐**是 Left/Right（不是居中）。
                //   单行时 `MenuDraw.AlignLeft/Right` 把整块摆到框沿已看不出差别；**折行后**逐行怎么排由 TMP 的
                //   `alignment` 决定（Mode H=Left；我方三行+敌方 Score=Right；敌方三行+我方 Score=Left）。
                //   必须在 SetWrapWidth/SetAutoFitBox 之前写，让它们随后的 ForceMeshUpdate 按新对齐排版。
                if (alignLeft) lb.SetAlignLeft();
                else if (alignRight)
                {
                    var tmpAlign = lb.GetComponentInChildren<TMPro.TMP_Text>(true);
                    if (tmpAlign != null) tmpAlign.alignment = TMPro.TextAlignmentOptions.Right;
                }
                if (wrap) lb.SetWrapWidth(LayoutSpace.Px(r.W));
                if (autoFit && px > autoMinPx)
                    // 🔴 **2026-10-11（A305①）**：第 5 个实参 = 原版 `m_fontSizeBase` **原文**。
                    //    本函数**一句站 12 颗**（`/Match Log/{Result, Mode, Player Info/*, Enemy Info/*}`），
                    //    原版实读：**12 颗的 base 全是 `36.0`**（= TMP 序列化默认值 ⇒ 原版没显式设过），
                    //    而 `auto[min~max]` 是 **7 个不同档**（`Result [40~75]` · `Score [12~50]` ·
                    //    `skullCounter [18~45]` · `Mode [20~40]` · …）—— 逐站表 §二·3 #24。
                    //    ⇒ **base 这一格是统一的，可以在这一个口上一次传对**；
                    //    🆕 会话440（C8）：`Result` 显式传 autoMaxPx=75（原版 [40~75]）。
                    //    🆕 会话446（SHELL-D4-013 · C9）：`Score` 两侧显式传 autoMaxPx=50（原版 [12~50]）；
                    //      `skullCounter` 传 45（原版 [18~45]）。其余站当前 px 本就等于原版 max。
                    lb.SetAutoFitBox(LayoutSpace.Px(r.W), LayoutSpace.Px(r.H), autoMinPx, autoMaxPx > 0f ? autoMaxPx : px, 36f);
                if (alignLeft) MenuDraw.AlignLeft(lb, r);
                // 🆕 会话446（SHELL-D4-010）：逐材质字效（面色/膨胀/描边）。`ink != Default` 的站 `col` 只是
                //   拿不到材质时的兜底顶点色；成功换材质后 Apply 把顶点色归白（与原版 m_fontColor 白一致）。
                if (ink != MatchLogTypeface.Style.Default) MatchLogTypeface.Apply(lb, ink, col);
            }
            return lb;
        }

        /// <summary>透明命中区 + `WindowButton`。🆕 2026-10-03：`c.Clip` 也传下去 —— 判据 = 原版
        /// `RectMask2D` 的**射线那一面**（框外的点判不中任何东西）⇒ 滚出视口的行**点不到**、
        /// 压在视口边上的命中区**截到视口内**（`MenuDraw.Hit` 转调 `ClipRect` → `MenuDraw.Visible`，
        /// **唯一一份**求交；⚠️ 2026-10-07 更正（铁律 5 / A12①）：原文把「唯一一份」挂在了 `ClipRect` 上）。</summary>
        static Transform Hit(RowCtx c, Transform p, string n, PxRect r, int off, System.Action onClick,
                             ImageQuad target = null, string art = null, string hoverArt = null,
                             string selectedArt = null)
        {
            var hit = MenuDraw.Hit(p, n, r, c.Q + off, onClick, target, art, hoverArt, clip: c.Clip);
            // ✅ 已复刻（2026-11-04 · B141-W44 · 5-07）：`Match Log ▸ {ReplayButton,PinButton}` 的
            //   `m_SpriteState.m_SelectedSprite` 逐颗实读 = **`40k_general_bt_yellow`**（= 它们的常态图；
            //   判据 → `报告/B141_W129_ButtonFx.md` §5-07）。`MenuDraw.Hit` 不收 `selectedArt`
            //   ⇒ 建完后按同一组常态/悬停图再 `Bind` 一次（前四格逐位不变，`Bind` 幂等）。
            if (hit != null && target != null && !string.IsNullOrEmpty(selectedArt))
            {
                var wb = hit.GetComponent<WindowButton>();
                if (wb != null) wb.Bind(target, art, hoverArt, null, selectedArt);
            }
            return hit;
        }

        // ============================================================ 一行

        /// <summary>一行 = 原版 `Instantiate(logPrefab)` 出来的那棵树（普查那张表逐件照抄）。</summary>
        public static Transform Build(RowCtx ctx, Transform parent, PxRect r, BattleLogData.Match m)
        {
            var row = Node(parent, "Match Log", r);
            Nine(ctx, row, ArtRowBg, r, RowBorder, "Background", L_Bg);

            // `Result`（`Victory` / `Defeat` / `Draw`）—— 文案走 `CardText.Phrase`（与结算面板同一个源）。
            // ✅ 会话440（D4-P2-003 C3）：原版按结果运行期切 `result.fontMaterial`（Green / Red HDR / Cream）——
            //   当轮只做了面色（顶点色）。🆕 **会话446（SHELL-D4-010）**：`MatchLogTypeface.Apply` 把原版
            //   `Asar-Regular {Green,Red,Cream}` 的 FaceColor / FaceDilate / OutlineWidth / 描边色 / SDF 比例
            //   写进 TMP 私有材质（Green .18/.15 · Red .18/.12/HDR红 · Cream 0/0），顶点色归白；字形面 = Asar（原版 b80ad157）。
            //   `ResultInk` 仅作无 TMP 时的顶点色兜底。字号 auto[40..75]（C8 已做，保持）。
            var resR = UguiRect.Child(r, ResultA, ResultA, ResultP, ResultPos, ResultSz);
            Text(ctx, row, BattleLogData.ResultText(m.Result), resR, ResultInk(m.Result), "Result", ResultPx, L_Text,
                 true, ResultAutoMin, autoMaxPx: ResultAutoMax, face: TmpFont.Face.LatinUi,
                 ink: MatchLogTypeface.StyleForResult(m.Result));

            var modeR = UguiRect.Child(r, ModeA, ModeA, ModeP, ModePos, ModeSz);
            // 🆕 会话446（SHELL-D4-013 ④ · 取证 §C.3.1/C7）：原版 `Mode` = Pragati、白、**H Left / V Top(256)**、
            //   auto[20..40] 当前40、base36、Normal 换行。旧码只做了 `AlignLeft`（每行贴左），垂直仍 Middle。
            //   现在建完（wrap+autoFit 之后）按原版给 `Label.VAlign.Top`（框高 = Mode 矩形 76.6，用 `r.H`），
            //   多行时 FirstLine 贴顶；字体面默认 `LatinCardBody`=Pragati、默认材质即原版 `Pragati-Regular Atlas Material`（白）。
            var modeLb = Text(ctx, row, ModeText(m.Mode), modeR, Color.white, "Mode", ModePx, L_Text2, true, ModeAutoMin, true, true,
                              autoMaxPx: ModeAutoMax);
            if (modeLb != null) MenuDraw.SetVAlign(modeLb, Label.VAlign.Top, modeR, Label.OrigFace.Pragati);

            // 两个圆钮（**图标挂在钮里面**，照原版树：`ReplayButton > replayicon`）
            var repR = UguiRect.Child(r, BtnA, BtnA, UguiRect.P50c, new Vector2(ReplayDx, BtnDy), BtnSz);
            var rep = Node(row, "ReplayButton", repR);
            var repBg = Rect(ctx, rep, ArtBtn, repR, "Image", L_Btn);
            Rect(ctx, rep, ArtReplay, repR, "replayicon", L_BtnIcon);
            // 🆕 **2026-10-25（`C5 Q5.3` · 铁律 11）**：回放钮的**可用性门槛** —— 原版
            //   `BattleLogItem__Initialize.c:206-208`：
            //     `replayButton.interactable = (replaysVersion != "-1")`（哨兵字面量 `DAT_184288ae8` → RVA
            //     `0x4288AE8` → `il2cpp_out/stringliteral.json` = `"-1"`）。
            //   我们这一侧**没有** `replaysVersion` 那格（原版是服务端下发）⇒ 判据映射 = 本地录像文件名
            //   `BattleLogData.Match.ReplayFile`：「没有」= `null` / 空串；原版哨兵 `"-1"` 也一并认。
            //   判据只写一份 = `ReplayStore.ReplayAvailable`（⛔ 别在这儿另写一遍比较）。
            //   ⚠️ **与 `ReplayRecord.version` 无关** —— 那是**录像文件格式**的版本号（对不上就拒绝播放），
            //      不是这里的「这一局有没有回放」。
            bool canReplay = ReplayStore.ReplayAvailable(m.ReplayFile);
            if (!canReplay)
                // 红线「不许静默」：原版 `interactable = false` 是静默的，我们照仓规出声（每个 `where|值` 一条）。
                ReplayStore.NoteNoReplay(m.ReplayFile, "对局历史行 `ReplayButton`");
            if (canReplay)
            {
                // 🆕 A17：原版 `Battle Log Tab>…>Match Log>{ReplayButton,PinButton}` 是 SpriteSwap（普查 §块 5 第 10 行）
                Hit(ctx, rep, "Hit", repR, L_Hit, () => OnReplay(m), repBg, ArtBtn, selectedArt: ArtBtn);
            }
            else
            {
                // 不可回放 ⇒ **不建命中区**（= 原版 `interactable = false` 的等价物）。
                // 🔴 为什么「不建 `Hit`」就够：`Shell/PointerLayer.cs` 的命中表只收 `ImageQuad`/`WindowButton`
                //    （`MenuDraw.Hit` 那颗 quad 是唯一入口）⇒ 没有 `Hit` 节点就**真鼠标也点不到**，不是「点了没反应」。
                // ⚠️ **不画灰态（如实标）**：原版那颗钮 `m_Transition = 2(SpriteSwap)`，`m_SpriteState.m_DisabledSprite`
                //    确实有值（pid `5693181797853584851`），但**那个 pid 反查不到名字**（`资料/普查产出_0927/回放_界面真值.md:221`
                //    已记「只查到 pid、没查到名」）⇒ 原版禁用态那张图**本地拿不到**，灰只能是我们挑的
                //    ⇒ 按铁律 11 例外①**不做**（⛔ 别自己发明一个灰度值写成「原版灰」）。
            }

            var pinR = UguiRect.Child(r, BtnA, BtnA, UguiRect.P50c, new Vector2(PinDx, BtnDy), BtnSz);
            var pin = Node(row, "PinButton", pinR);
            var pinBg = Rect(ctx, pin, ArtBtn, pinR, "Image", L_Btn);
            var pinIc = Rect(ctx, pin, ArtPin, pinR, "pinicon", L_BtnIcon);
            // 🆕 会话440（D4-P2-003 C11）：原版 `pinButton.image.color = pinned ? green : white` 染的是 **PinButton 自己的底图**
            //   （`40k_general_bt_yellow_0`），`pinicon` 是独立子 Image、从不着色。旧码染到 pinicon 上 ⇒ 改染 pinBg。
            if (pinBg != null) pinBg.SetTint(m.Pinned ? BattleLogData.PinOn : BattleLogData.PinOff);
            Hit(ctx, pin, "Hit", pinR, L_Hit, () => OnPin(m, pinBg), pinBg, ArtBtn, selectedArt: ArtBtn);

            BuildSide(ctx, row, r, m, 0);
            BuildSide(ctx, row, r, m, 1);

            // `Details`（一个透明容器）> `Sword`：中间那把剑
            var det = Node(row, "Details", r);
            var swordR = UguiRect.Child(r, SkullA, SkullA, UguiRect.P50c, SwordPos, SwordSz);
            Rect(ctx, det, ArtSword, swordR, "Sword", L_Art);
            return row;
        }

        /// <summary>半边（0 = `Player Info` 我方 · 1 = `Enemy Info` 敌方）。两份的**每一条数值都不同** —— 照 §A·1。</summary>
        static void BuildSide(RowCtx c, Transform row, PxRect r, BattleLogData.Match m, int side)
        {
            bool mine = side == 0;
            var sideR = UguiRect.Child(r, SideA[side], SideB[side], UguiRect.P50c, Vector2.zero, Vector2.zero);
            var box = Node(row, mine ? "Player Info" : "Enemy Info", sideR);

            // 对齐**逐格不同**（照 §A·1 的「文字」那一列）：我方那三行是 `Right`、我方的 `Score` 是 `Left`、
            // 敌方那三行是 `Left`、敌方的 `Score` 是 `Right` —— 别按「半边」一刀切。
            var heroR = UguiRect.Child(sideR, HeroA[side], HeroA[side], HeroP[side], HeroPos[side], HeroSz[side]);
            // 🆕 会话446（SHELL-D4-010）：Hero Name = 原版 Pragati（2548b731）+ `Pragati-Regular Light Cream`
            //   （面色 .992,.8676,.7333 · FaceDilate .05 · OutlineWidth .05 · 黑描边 · GradientScale 21）。
            //   会话440 只上了近似顶点色；现在走 `MatchLogTypeface.Style.PragatiLightCream`，顶点色归白。
            TextSide(c, box, mine ? m.OwnHeroName : m.EnemyHeroName, heroR, "Hero Name", HeroPx, L_Text,
                     HeroAutoMin, mine, ink: HeroCreamInk, style: MatchLogTypeface.Style.PragatiLightCream);

            var nameR = UguiRect.Child(sideR, HeroA[side], HeroA[side], HeroP[side], NamePos[side], NameSz[side]);
            // 🆕 会话446（SHELL-D4-010）：Player Name = 原版 **Asar**（b80ad157）+ `Asar-Regular Cream light outline`
            //   （面色 1,.84724,.74057 · FaceDilate .15 · OutlineWidth .20 · 黑描边 · GradientScale 6）
            //   + **m_fontStyle = 4 Underline**（两方都是，取证 §C.3.1/C5）。旧码纯白无下划线。
            TextSide(c, box, mine ? m.OwnName : m.EnemyName, nameR, "Player Name", NamePx, L_Text,
                     NameAutoMin, mine, ink: AsarCreamInk, face: TmpFont.Face.LatinUi,
                     style: MatchLogTypeface.Style.AsarCreamOutline, underline: true);

            var clanR = UguiRect.Child(sideR, HeroA[side], HeroA[side], HeroP[side], ClanPos[side], ClanSz[side]);
            // 🆕 会话446（SHELL-D4-010/013 ③）：Alliance Name = 原版 **Asar** + `Asar-Regular Cream light outline`
            //   （同 Player Name 的材质参数，但**无下划线**）、auto[10..30] 当前30/base36、Normal 换行、
            //   **V = Geometry(4096)**（= 本工程 `Label.VAlign.Midline` 那一档；`OrigFace.Asar`）；
            //   我方 `m_margin.x = −89.21039`（负左余量 ⇒ 可用行宽 339.21、右缘不动），敌方 margin 全 0；
            //   对齐：我方 Right、敌方 Left。布局收口在 `LayoutAllianceName`（margin 与实际右缘）。
            var clanLb = Text(c, box, mine ? m.PlayerClan : m.EnemyClan, clanR, AsarCreamInk, "Alliance Name", ClanPx, L_Text2,
                              true, ClanAutoMin, !mine, true, face: TmpFont.Face.LatinUi,
                              ink: MatchLogTypeface.Style.AsarCreamOutline, alignRight: mine);
            LayoutAllianceName(clanLb, clanR, mine);

            var scoreR = UguiRect.Child(sideR, ScoreA[side], ScoreA[side], ScoreP[side], ScorePos[side], ScoreSz);
            // ⚠️ `Score` 那一格**与外层相反**：我方是 `Left/Middle`、敌方是 `Right/Middle`；Pragati 白（默认原版 Atlas 材质）。
            // 🆕 会话446（C9）：auto max 两侧都是原版 50（旧码上限=当前 px：我方46.25/敌方35.85）。
            //   ⚠️ 文本仍是记录里的 `OwnScore/EnemyScore` 快照（只读，不按当前分重算）。🆕 会话451：真实单机新记录由 `BattleLogScore.BuildMatch`
            //   写入原版数值分支串（如 `1 (+1)` / `13 (-1)`；🔶 本地离线排位账本）；联机行 / 旧档 / 录像兜底行仍为空串（旧档不追溯）。
            TextSide(c, box, mine ? m.OwnScore : m.EnemyScore, scoreR, "Score",
                     mine ? ScorePx : ScorePxEnemy, L_Text, ScoreAutoMin, !mine, autoMaxPx: ScoreAutoMax);

            var sciR = UguiRect.Child(sideR, ScoreA[side], ScoreA[side], ScoreP[side], ScIcPos[side], ScIcSz);
            // 原版 `ratingImage`（`Score Icon`，rank/Skirmish 图标）**始终显示**、出厂 sprite `40k_UI_icon_ranked_Skirmish`；
            // 只有现代排位分支 flag2 且 LiveOps 有 RankingIcon 资产才换图（本地无事件资产 ⇒ 保持出厂图，与原版练习/未达条件同）。
            Rect(c, box, ArtScoreIcon, sciR, "Score Icon", L_Art, null, true);

            // 🆕 **会话446（SHELL-D4-013 ① · C10）**：`Score Icon (1)`（原版 `armyImage`）**只在窄分支显示**。
            //   原版 `BattleLogPlayerDisplay.Initialize` 收盘 `armyImage.gameObject.SetActive(flag2)`；flag2 只在
            //   有排位事件 + 段位对象是 RankedDivisionV2 且非 V3 + (currentRating≥2500 或 IsLegendary) +
            //   督军卡可解析时才置 true（Ghidra 原始 C :121-186；规则副本 `BattleLogData.ArmyGlyphEligible`）。
            //   复刻旧码每边无条件画（认不出还拿 prefab 出厂 Sororitas 顶）⇒ 实拍多出蓝/红小徽（rep41 vs orig/12）。
            //   本地单机记录没有排位事件/rating 输入 ⇒ 快照 `OwnModernRankArmyGlyph/EnemyModernRankArmyGlyph` 恒 false ⇒ 不建节点。
            bool modernRankGlyph = mine ? m.OwnModernRankArmyGlyph : m.EnemyModernRankArmyGlyph;
            if (modernRankGlyph)
            {
                int army = mine ? m.Army : m.EnemyArmy;
                string facArt = ArmyIcons.IconName(army);
                if (!string.IsNullOrEmpty(facArt))
                {
                    var facR = UguiRect.Child(sideR, FacA, FacA, FacP, FacPos[side], FacSz);
                    Rect(c, box, facArt, facR, "Score Icon (1)", L_Art, null, true);
                }
                else
                {
                    // 原版：heroCard 解析不到 ⇒ flag2 保持 false（隐藏），不会拿出厂图顶上。
                    NoteArmyUnresolved(mine, army, mine ? m.OwnHeroName : m.EnemyHeroName);
                }
            }

            // 🆕 会话440（D4-P2-003 C2）：原版 `Skulls>0` 才画骷髅图并写 `x{N}`；否则骷髅隐藏、文本空串。
            //   旧码无条件画且总写 `"x"+n` ⇒ 0 骷髅的记录多出一枚金骷髅和 `x0`（rep41 实拍）。
            int skullN = mine ? m.OwnSkulls : m.EnemySkulls;
            if (skullN > 0)
            {
                var skR = UguiRect.Child(sideR, SkullA, SkullA, SkullP, SkullPos[side], SkullSz);
                var skq = Rect(c, box, ArtSkull, skR, "Skulls", L_Art, null, true);
                // 🔴 **2026-09-27 订正**：原来写「`UIFlippable` 的两个值本地读不到 ⇒ 我们不翻」——
                //    值**读得到**（普查 §D2 直读 MB）：我方 `(H0,V0)` · **敌方 `(H1,V0)` ⇒ 敌方那半边水平镜像**。
                //    翻转走 `SetUvRect`（与本工程 `CollectionWindow.BuildStyleArrow` 那条同款，别另造）。
                //    ⚠️ 教训：`menu_dump` 的「字段: …」那一列印的是**字段名清单、不是值** ——
                //    凡照它写「读不到」的格子，先回原始 JSON 看一眼（`资料/已知的坑.md`）。
                if (skq != null && !mine) skq.SetUvRect(new Rect(1f, 0f, -1f, 1f));

                // 🆕 会话440（C1）：锚点改用 `SkullCntA/P`（两边右中）—— 敌方旧码复用 HeroA[1]=(0,.5) 把 x3 拖到左下。
                // 🆕 会话446（D4-010）：原版 Pragati + `Pragati-Regular Light Cream`（同 Hero Name 的材质）；
                //   auto[18..45]：旧码上限钳在 30.2 ⇒ 传 autoMaxPx=45（取证 §C.3.1）。
                var cntR = UguiRect.Child(sideR, SkullCntA[side], SkullCntA[side], SkullCntP[side], SkullCntPos[side], SkullCntSz);
                Text(c, box, "x" + skullN, cntR, HeroCreamInk, "skullCounter",
                     SkullCntPx, L_Text, true, SkullCntAutoMin, autoMaxPx: SkullCntAutoMax,
                     ink: MatchLogTypeface.Style.PragatiLightCream);
            }

            if (!mine)
            {
                // `UIGenericEventCatcher` + `NonDrawingGraphic`（**不可见**）⇒ 我们建一个透明命中区
                var catR = UguiRect.Child(sideR, CatcherA, CatcherA, UguiRect.P50c, CatcherPos, CatcherSz);
                Node(box, "GameObject", catR);
                Hit(c, box, "EnemyClickHit", catR, L_Hit, OnEnemyClicked);
            }
        }

        /// <summary>半边里的一段字。`right` = **右对齐**（原版我方那三行是 `Right/Middle`）。
        /// 右对齐走 `MenuDraw.AlignRight`（同一处实现，别另写一份）。
        /// 🆕 会话446：`face` = 原版该颗的字体面（Pragati/Asar）；`style` = 逐材质字效（见 `MatchLogTypeface`）；
        /// `underline` = 原版 `m_fontStyle=4`（只 Player Name 两方）。</summary>
        static Label TextSide(RowCtx c, Transform parent, string s, PxRect r, string name, float px, int q,
                              float autoMin, bool right, bool wrap = false, Color? ink = null,
                              TmpFont.Face face = TmpFont.Face.LatinCardBody,
                              MatchLogTypeface.Style style = MatchLogTypeface.Style.Default,
                              bool underline = false, float autoMaxPx = -1f)
        {
            var lb = Text(c, parent, s, r, ink ?? Color.white, name, px, q, true, autoMin, !right, wrap,
                          autoMaxPx: autoMaxPx, face: face, ink: style, alignRight: right);
            if (lb != null && underline) lb.SetFontStyle(TMPro.FontStyles.Underline);
            if (lb != null && right) MenuDraw.AlignRight(lb, r);
            return lb;
        }

        /// <summary>🆕 会话446（SHELL-D4-013 ③ · 原版 `Player Info/Alliance Name`）：把材质/垂直档/margin 与对齐收口在一处。
        /// <list type="bullet">
        /// <item>我方：`margin.x = −89.21039px`（其余 0），敌方 margin 全 0（`Label` 出厂）。</item>
        /// <item>两方 `VAlign = Midline`（原版 `m_VerticalAlignment = 4096 Geometry`；本工程枚举别名，字体面 Asar）。</item>
        /// <item>我方右对齐到原版框右沿；敌方左对齐到原版框左沿。</item>
        /// </list>
        /// <para>⚠️ 我方的对齐补偿：`Label.RefreshBounds` 对 margin 的复刻是「可用区中心的位移」
        /// `(_margin.x − _margin.z)/2`（A1538，为居中件设）；负左 margin 会让实际字块相对节点左移 44.6052px。
        /// 原版右对齐时右缘由 `m_margin.z=0` 钉在框右沿、负左 margin 只扩左边可用宽（TMP 自身按 rect 宽减 margin
        /// 得可用宽 250−(−89.21039)=339.21039px；`Label.SetWrapWidth/SetAutoFitBox` 写的 rect 宽仍是 250px）。
        /// ⇒ 这里把右对齐目标右移同一位移 `−shift`（`shift=(margin.x−margin.z)/2` 为负），使**实际渲出的右缘**
        /// 落回框右沿。改坏法：去掉补偿 ⇒ 实测右缘应左移 44.6052px（自检 `D4BattleLogType_Assert` D2 咬住）。</para></summary>
        static void LayoutAllianceName(Label lb, PxRect r, bool mine)
        {
            if (lb == null) return;
            if (mine) lb.SetMarginPx(OwnClanMarginLeftPx, 0f, 0f, 0f);
            MenuDraw.SetVAlign(lb, Label.VAlign.Midline, r, Label.OrigFace.Asar);
            if (!mine)
            {
                MenuDraw.AlignLeft(lb, r);
                return;
            }
            var m = lb.MarginPx;
            float shiftPx = (m.x - m.z) * 0.5f;             // 负值：Label 会把字块左移这么多
            lb.AlignRightOn(LayoutSpace.FromPixel(r.x2 - shiftPx, 0f).x);
        }

        /// <summary>🆕 会话446：现代排位分支成立、但督军卡解析不到阵营时**出声一次**（每个 `(边, army, 督军名)` 一条）。
        /// 原版此时 `flag2` 保持 false ⇒ 隐藏；⛔ 不再用 prefab 出厂 Sororitas 图顶上。</summary>
        static void NoteArmyUnresolved(bool mine, int army, string heroName)
        {
            string k = (mine ? "own" : "foe") + "|" + army + "|" + (heroName ?? "");
            if (!_armyFallbackWarned.Add(k)) return;
            Debug.LogWarning("[BattleLog] 对局行 `Score Icon (1)`（原版 armyImage）：现代排位分支成立但督军卡解析不到阵营"
                           + "（" + (mine ? "我方" : "敌方") + " · army=" + army + " · 督军名=\"" + (heroName ?? "") + "\"）"
                           + " ⇒ 按原版 `flag2=false` **隐藏**（⛔ 不拿出厂图/别的阵营顶）。"
                           + "判据 = `d:/2/tools/decomp_full/BattleLogPlayerDisplay__Initialize.c` :157-172"
                           + "（`heroCard` 的 `op_Implicit` 为假不置 true）；反解口 `Shell/BattleLogData.ResolveArmy`。");
        }
        static readonly HashSet<string> _armyFallbackWarned = new HashSet<string>();

        // ============================================================ 三个动作（原版各自的落点，两扇窗共用）

        /// <summary>自检口：置 true 时 `OnReplay` 的**成功那一支不切场景**（只把要去的场景记进
        /// <see cref="LastReplaySceneForTest"/>）。
        /// <para>🔴 **为什么要这个口**：批量自检跑在**当前那个自检夹具场景**里，`SceneManager.LoadScene`
        /// 会把整个夹具换掉（后面几百条断言随之消失）。同族先例 = `ReplayStore.OverrideDir`（只给自检）。
        /// ⛔ 生产路径**恒 false**（全仓只有自检设它，`grep` 可核）。</para></summary>
        public static bool SuppressSceneLoadForTest;
        /// <summary>自检口：上一次 `OnReplay` 成功时**准备**切的场景名（`null` = 没成功过）。</summary>
        public static string LastReplaySceneForTest;

        /// <summary>`ClickReplayButton` → 原版 `PlayerDataManager.RecoverMatchRecording(recordingIndex, …)`
        /// ⇒ 从**服务器**取回录制并重演。
        /// 🆕 **2026-09-27：我们改走本地录像**（用户当天拍板「做，我们需要录像」）——
        /// 原版那套在 PlayFab 上（判据 → `资料/普查产出_0927/回放_入口与数据链.md`），
        /// **这是加功能、不是复刻**。链路：读文件 → 挂到 `ReplayStore.PendingPlay` → 切战场 →
        /// 战场起来时 `BattleDriver.Start` 看到它就直接 `PlayReplay`。**没有录像就如实出声**。</summary>
        static void OnReplay(BattleLogData.Match m)
        {
            if (string.IsNullOrEmpty(m.ReplayFile))
            {
                Debug.Log("[BattleLog] 点回放：**这一局没有录像**（`Match.ReplayFile` 是空的）。"
                        + "⚠️ 录像只从 2026-09-27 起录 —— 之前打的局没有。**没有静默**，点了就说这一句。");
                return;
            }
            var rec = ReplayStore.Load(m.ReplayFile);
            if (rec == null)
            {
                // 🆕 **2026-10-25（`C5 Q5.1` · 铁律 11）**：读盘失败（缺失 / 解析失败 / 版本不认识）——
                //   **与 `BattleDriver.PlayReplay(string)` 同一口径**：出声 + 弹原版那扇
                //   `CustomErrors/ErrorLoadReplay` 窗，**不进回放**。
                //   判据（第一权威 = 反编译方法体）→ `BattleLogItem.__c___ClickReplayButton_b__15_0.c:20-26`：
                //     `if (param_2 == null) WindowsManager.ShowPopUp(<错误键>, 1, 1, <OK 键>, 0, 0);`
                //     = `localizeTexts: true` · `closeOnEsc: true` · **一颗钮**（形参名见
                //       `d:/2/Warpforge_code/Scripts/Assembly-CSharp/WindowsManager.cs:327` 的签名桩）。
                //   ⚠️ 原来是「只 `LogWarning`」（`ReplayStore.Load` 自己那三条）⇒ **玩家真实这条路上
                //      一扇窗都看不到**；现在补齐（键常量复用 `BattleDriver` 那两颗，⛔ 不另抄字符串）。
                Debug.LogError("[BattleLog] 放录像 `" + m.ReplayFile + "` **读不出来**"
                             + "（缺失 / 解析失败 / 版本不认识 —— `ReplayStore.Load` 已逐条出过声）"
                             + " ⇒ 弹原版那扇 `" + BattleDriver.ReplayErrorKey + "` 窗、**不进回放**。"
                             + "判据 = `BattleLogItem.__c___ClickReplayButton_b__15_0.c:20-26`。");
                WindowsManager.Get().ShowMessagePopUp(BattleDriver.ReplayErrorKey, BattleDriver.ReplayErrorOkKey,
                                                      null, closeOnEsc: true);
                return;
            }
            string scene = rec.start != null && !string.IsNullOrEmpty(rec.start.arena)
                         ? rec.start.arena : "Battle";
            ReplayStore.PendingPlay = rec;
            LastReplaySceneForTest = scene;
            Debug.Log($"[BattleLog] 放录像 `{m.ReplayFile}` ⇒ 切战场 `{scene}`"
                    + $"（{rec.actions.Count} 条动作 · {rec.savedAt}）");
            // ⚠️ 自检口（见 `SuppressSceneLoadForTest` 的 doc）：**只**为批量自检跳过这一跳，生产恒 false。
            if (SuppressSceneLoadForTest)
            {
                Debug.Log("[BattleLog] （自检）`SuppressSceneLoadForTest` 开着 ⇒ **不切场景**，只记下 `" + scene + "`。");
                return;
            }
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
        }

        /// <summary>`ClickPinButton` → 原版先 `pinButton.interactable=false`，再 `PinMatchRecording(…, !pinned, …)`，
        /// 回来 `SetPinState` 把 `pinButton.image.color` 设成 **未钉 (1,1,1,1) / 已钉 (0,1,0,1)**（绿）；失败回包不改色不改态。
        /// ⚠️ 原版那一步要**上传服务器**；我们只有本地那一份 ⇒ 本地直接翻（同步成功替身，🔶 非原版；无等待窗/无失败分支）。
        /// 会话447：落盘走 `BattleLogData.PersistPin(m)` —— 真实记录写 `_all` 的 `Pinned`；录像兜底行（FromDisk，不在 `_all`）
        /// 按 `ReplayFile` 写 `StoreDto.pinnedFallbackFiles`，`FallbackRows` 读回时回灌 ⇒ 两类行重启/重开页都保持绿钮。</summary>
        static void OnPin(BattleLogData.Match m, ImageQuad icon)
        {
            m.Pinned = !m.Pinned;
            if (icon != null) icon.SetTint(m.Pinned ? BattleLogData.PinOn : BattleLogData.PinOff);
            // 🆕 2026-10-24（E13）：钉子状态是记录的一部分 ⇒ **跟着落盘**（原来纯内存，重启就丢）。
            // 会话447：兜底行也持久化（见 PersistPin）。
            BattleLogData.PersistPin(m);
            Debug.Log("[BattleLog] 这一局" + (m.Pinned ? "**已钉住**（钮变绿）" : "**取消钉住**")
                    + " —— ⚠️ 只在本地：原版 `PinMatchRecording(recordingIndex, …)` 是上传服务器 + 回放要不要留档由它管。");
        }

        /// <summary>点敌方那一块 → 原版 `BattleLogPlayerDisplay.OnPlayerClicked` 开他的档案
        /// （`ChatPlayerOptionsPanel.ShowProfile` 那一路）。我们本地对局的对手是 bot ⇒ **出声**。</summary>
        static void OnEnemyClicked()
        {
            Debug.Log("[BattleLog] 点敌方那一块（原版开**他的**玩家档案窗 `PlayerProfileMenu`）——"
                    + " 本地对局的对手是 bot、联机局对面也不在本地 ⇒ 开不了别人的档案。");
        }
    }
}
