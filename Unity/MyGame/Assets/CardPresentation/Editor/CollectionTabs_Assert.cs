// CollectionTabs_Assert.cs — 会话452 · 执行代理「收藏界面各标签页」施工断言
//
// ============================ 它盯的是什么 ============================
//  A 组 · `Upgradable only` 筛选（原版 `UpgradableCardFilter.Filter` → `CardServices.CheckForCardUpgrade`）：
//     · 修复前：`DeckEditorState.VisibleCards()` 里 `if (f.Upgradable) continue;` 把结果**恒筛成空**，
//       注释写的理由「单机版没有升级系统」早已过期 —— 升级系统在 `CardDetailPopup.DoUpgrade` + `CardProgress` 里已经落地。
//     · 修复后：`DeckEditorState.UpgradeAwareFilter == true` 的宿主（收藏→张牌 `CardsState`、收藏→风格 `StylesState`）
//       逐张问 `CardProgress.CanUpgrade(id, rarity)`（与详情窗「升级」/ 卡包可升级角标同一份判据）。
//     · 默认 `false` 的宿主（卡组编辑窗 `DeckRuntime.State`，另一条线、本轮白名单之外）保持旧行为 ⇒ `DeckScene` 的既有断言零改动。
//  判据（原版）：
//     `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/UpgradableCardFilter.cs`（`Filter` → `CheckForCardUpgrade`）
//     `d:/2/tools/decomp_full/UpgradableCardFilter.__c___Filter_b__2_0.c`（逐字：`CardServices__CheckForCardUpgrade(param_2,…)`）
//     `d:/2/tools/decomp_full/CardServices__CheckForCardUpgrade.c`（下一档存在 + 拥有数够 + 材料够）
//
//  B 组 · 收藏→风格页点一张异画 → 大图初始立绘：
//     · 修复前：风格页 `OpenCardDetail(card)` 不带风格 ⇒ `CardDetailPopup.ShowCard` 一律 `AltStyleIndex = 0`（原画）
//       ⇒ 在**异画页**点异画，大图先摆**原画**、异画面板也标原画档，与进错页面一样。
//     · 修复后：`OpenCardDetail(card, a.Style)` → `ShowCard(card, initialAltStyle)` → `ResolveInitialAltIndex` ⇒
//       `AltStyleIndex = 1`（`AltStylesOf(card)` 里该风格 1 基下标），前台 `AltArtTexture()` 生效、面板当前档 = 该风格。
//     · 通用入口不传 ⇒ 仍复位 0（原画）—— 其它调用方（卡牌页 / 卡包 / 选秀 / 练习 / 卡组详情）口径不变。
//  判据（原版）：
//     `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/AlternateArtCardCollectionTab.cs` 的 `OnItemSelected`
//       （`ShowCard(rawCardScript, …, showOptions:true, …)` —— 传的就是风格页那张异画 `RawCardScript`）
//     `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/AlternateArtPanel.cs:294-412` 的 `Initialize`
//       （`rawCardData.IsAlternateArt()` ⇒ 在 `alternateArts[]` 里扫出该风格下标并 `SetStyle(altStyle)`；否则 `Default`）
//
// ============================ ⚠️ 副作用 ============================
//  只动内存：`CardProgress.ResetForTest()` 起手/收尾（`_persist=false`，`Save()` 空操作，不碰玩家真存档）；
//  B 组那扇 `CardDetailPopup` 用 `Create(null)` 独立建（不进 `WindowsManager` 窗口栈），验完 `DestroyImmediate`。
//  ⛔ 不启动游戏 / 不跑 Unity —— 本文件只供宿主 `Editor/CollectionScene.cs` 的 `Run()` 调用。
using System;
using System.Collections.Generic;
using UnityEngine;
using CardPresentation;
using RuleEngine;

/// <summary>会话452 · 收藏各标签页：`Upgradable only` 真筛 + 风格页点开大图初始异画档。</summary>
public static class CollectionTabs_Assert
{
    const string Tag = "[COLLTABS] ";

    /// <summary>通过条数（宿主累加用）。</summary>
    public static int Pass { get; private set; }
    /// <summary>失败条数（宿主累加用）。</summary>
    public static int Fail { get; private set; }

    static void Check(bool ok, string msg)
    {
        if (ok) { Pass++; Debug.Log(Tag + " ✓ " + msg); }
        else { Fail++; Debug.LogError(Tag + " ✗ " + msg); }
    }

    static void CheckEq(int got, int want, string msg)
    {
        Check(got == want, msg + "（期望 " + want + "；实得 " + got + "）");
    }

    static void CheckNear(float got, float want, float tol, string msg)
    {
        Check(Mathf.Abs(got - want) <= tol, msg + "（期望 " + want.ToString("F4") + " ± " + tol.ToString("F4") + "；实得 " + got.ToString("F4") + "）");
    }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        GroupUpgradableFilter();
        GroupStylesOpensOnAltArt();
        GroupUpgradeHighlight();
        GroupItemDisplayTexts();
        GroupOwnedOnly();
        Debug.Log(Tag + " ==== 合计：通过 " + Pass + " · 失败 " + Fail + " ====");
    }

    // ============================================================ A · `Upgradable only`
    static void GroupUpgradableFilter()
    {
        CardProgress.ResetForTest();               // 出厂态：等级全部 Lv1、真实库存基线每卡 2 张（不落盘；会话462不再给足 x11/x10）
        var pool = CardDatabase.Load();
        Check(pool != null && pool.Count > 0, "（前提）卡库非空");
        if (pool == null || pool.Count == 0) return;

        var baseline = new DeckEditorState(pool) { ShowInCollectionOnly = true };
        var all = baseline.VisibleCards();
        Check(all.Count > 0, "（前提）收藏可见卡池非空（实得 " + all.Count + "）");
        if (all.Count == 0) return;

        // ---- 夹具（会话462）：新真实库存基线 = 每卡 2 张，初始无多余副本可升；本组专测 Upgradable 真筛，
        //      故显式用生产 AddOwned 给 c0 补到「卡组上限（分卡型）+ 升满所需副本」，不再假设出厂给足恒可真。 ----
        var c0 = all[0];
        int own0 = CardProgress.Owned(c0.Id, c0.Rarity);
        int cap0 = CardProgress.DeckCap(c0.Rarity, c0.Type);
        int enough = cap0 + (CardProgress.NeedCopies[CardProgress.MaxLevel] - CardProgress.NeedCopies[1]);
        if (own0 < enough) CardProgress.AddOwned(c0.Id, c0.Rarity, enough - own0);
        Check(CardProgress.Level(c0.Id) == 1, "（夹具）「" + c0.Id + "」出厂等级 = 1");
        Check(CardProgress.CanUpgrade(c0.Id, c0.Rarity, c0.Type),
              "（夹具）「" + c0.Id + "」Lv1 且多余副本 " + CardProgress.Spares(c0.Id, c0.Rarity, c0.Type) + " ≥ 需要 "
              + CardProgress.NeedCopies[2] + "（显式 AddOwned 补足）⇒ `CardProgress.CanUpgrade` 真（= 详情窗「升级」钮可按）");

        // ---- 独立期望表：对修前那份**完整可见序**逐张问同一个产品判据 `CanUpgrade`（分卡型） ----
        var expect = new List<string>();
        foreach (var c in all) if (CardProgress.CanUpgrade(c.Id, c.Rarity, c.Type)) expect.Add(c.Id);
        Check(expect.Count > 0, "（前提）期望表非空（实得 " + expect.Count + " / " + all.Count + "）");

        var f = DeckFilter.None; f.Upgradable = true;

        // ---- 反证：没开 `UpgradeAwareFilter` 的宿主（卡组编辑窗现行档）仍是旧行为「恒空」⇒ DeckScene 既有断言不受影响 ----
        var legacy = new DeckEditorState(pool) { ShowInCollectionOnly = true };
        legacy.SetFilter(f);
        CheckEq(legacy.VisibleCards().Count, 0,
                "反证：`UpgradeAwareFilter` 缺省 false（卡组编辑窗现行档）⇒ `Upgradable only` 仍 0 张（旧断言零改动、不放宽）");

        // ---- 收藏窗那两份 state 必须显式打开这个口径开关 ----
        Check(CollectionWindow.CardsState.UpgradeAwareFilter,
              "接线：收藏→张牌 `CollectionWindow.CardsState.UpgradeAwareFilter == true`");
        Check(CollectionWindow.StylesState.UpgradeAwareFilter,
              "接线：收藏→风格 `CollectionWindow.StylesState.UpgradeAwareFilter == true`");

        // ---- 开了开关的收藏口径 ----
        var col = new DeckEditorState(pool) { ShowInCollectionOnly = true, UpgradeAwareFilter = true };
        col.SetFilter(f);
        var got = col.VisibleCards();
        CheckEq(got.Count, expect.Count,
                "★ `Upgradable only` 开启 ⇒ 结果张数 = 逐张 `CardProgress.CanUpgrade` 为真的张数（⛔ 不再是恒空）");
        Check(got.Count > 0, "★ 结果不再恒空（实得 " + got.Count + " 张；修前恒 0）");
        bool sameSet = got.Count == expect.Count;
        if (sameSet)
        {
            var expectSet = new HashSet<string>(expect);
            var seen = new HashSet<string>();
            foreach (var c in got)
            {
                if (c == null || !expectSet.Contains(c.Id) || !seen.Add(c.Id)) { sameSet = false; break; }
            }
        }
        Check(sameSet, "★ 结果集合 = 期望表（逐 id 相同、无重复、无夹带不可升级的卡）");
        bool gotC0 = false;
        foreach (var c in got) if (c.Id == c0.Id) { gotC0 = true; break; }
        Check(gotC0, "★ 夹具卡「" + c0.Id + "」在结果里（独立于人数的硬点）");

        // ---- 反证②：把这张升到满级 ⇒ 从结果里消失、总数恰少 1 ----
        CardProgress.SetLevel(c0.Id, CardProgress.MaxLevel);
        Check(!CardProgress.CanUpgrade(c0.Id, c0.Rarity, c0.Type), "（夹具）升到 Lv" + CardProgress.MaxLevel + " 后 `CanUpgrade` 变假");
        var gotMax = col.VisibleCards();
        bool stillC0 = false;
        foreach (var c in gotMax) if (c.Id == c0.Id) { stillC0 = true; break; }
        Check(!stillC0, "★ 满级的「" + c0.Id + "」不再出现在 `Upgradable only` 结果里（修前整表为空、这条与上一条一红一绿可区分）");
        CheckEq(gotMax.Count, expect.Count - 1, "★ 满级后总数 = 期望 − 1（只少了这一张，不是整表塌掉）");

        // ---- 降回 Lv1 ⇒ 重新出现（筛选由数据驱动，不是一次性缓存/假状态）----
        CardProgress.SetLevel(c0.Id, 1);
        var gotBack = col.VisibleCards();
        bool backC0 = false;
        foreach (var c in gotBack) if (c.Id == c0.Id) { backC0 = true; break; }
        Check(backC0, "★ 降回 Lv1 后「" + c0.Id + "」重新出现在结果里（跟着 `CardProgress.Level` 走）");
        CheckEq(gotBack.Count, expect.Count, "★ 复原后总数回到期望值");

        CardProgress.ResetForTest();               // 收尾：清掉本节所有临时等级/拥有数（不落盘）
    }

    // ============================================================ C · 卡面「可升级」高亮（会话452 续；🔶 本地近似）
    static void GroupUpgradeHighlight()
    {
        var tex = CardArt.MenuUi(CollectionWindow.UpgradeReadyMaskArt);
        Check(tex != null, "★ 内嵌可升级高亮蒙版 `" + CollectionWindow.UpgradeReadyMaskArt + "` 能从 Resources/Art/ui_menu 载入");
        if (tex != null)
        {
            CheckEq(tex.width, 256, "蒙版宽 = 原版 sprite 256");
            CheckEq(tex.height, 256, "蒙版高 = 原版 sprite 256");
        }

        // 几何：照原版 prefab 实读（锚/pivot 中心、pos(0,0.0168)、size(1.7831,2.7378)、父 CardUI 名义 2.0927×3.3313）
        var card = new PxRect(340f, 200f, 340f + 262.5f, 200f + 345.728f);
        var rr = CollectionWindow.UpgradeReadyRect(card);
        CheckNear(rr.CX, card.CX, 1e-3f, "高亮中心 x = 卡体中心 x（原版锚/pivot 都是 0.5 居中）");
        CheckNear(rr.CY, card.CY - card.H * (0.0168f / 3.3313f), 1e-3f, "高亮中心 y = 卡体中心上移 0.0168/3.3313·H（画布 y 向下 ⇒ 减）");
        CheckNear(rr.W, card.W * (1.7831f / 2.0927f), 0.02f, "高亮宽 = 卡宽 × 1.7831/2.0927 ≈ 0.8521（原版 prefab 值）");
        CheckNear(rr.H, card.H * (2.7378f / 3.3313f), 0.02f, "高亮高 = 卡高 × 2.7378/3.3313 ≈ 0.8218（原版 prefab 值）");
        Check(rr.x1 > card.x1 && rr.x2 < card.x2 && rr.y1 > card.y1 && rr.y2 < card.y2, "高亮层整块落在卡体内部（略小一圈、不外溢）");
        // 张牌页卡体（去掉底部张数条后 345.728 高）与风格页卡体（满格 384 高）都按同一函数跟随缩放
        var styleCard = new PxRect(338.6f, 287.67f, 338.6f + 262.5f, 287.67f + 384f);
        var sr = CollectionWindow.UpgradeReadyRect(styleCard);
        CheckNear(sr.W / styleCard.W, rr.W / card.W, 1e-4f, "不同卡格高度下横向比例不变（0.8521）");
        CheckNear(sr.H / styleCard.H, rr.H / card.H, 1e-4f, "纵向比例不变（0.8218）⇒ 张牌页/风格页共用一份几何");

        // 流光纯函数（🔶 自设计）：颜色有界、随时间变化、逐格错相、按周期循环
        float minR = 9f, maxR = -9f, minG = 9f, maxG = -9f, minB = 9f, maxB = -9f, minA = 9f, maxA = -9f;
        bool boundsOk = true;
        Color first = CardReadyHighlightPulse.TintAt(0f, 0);
        bool changed = false;
        for (int k = 0; k < 60; k++)
        {
            var c = CardReadyHighlightPulse.TintAt(k * 0.1f, 0);
            if (c.r < -1e-4f || c.r > 1f + 1e-4f || c.g < -1e-4f || c.g > 1f + 1e-4f || c.b < -1e-4f || c.b > 1f + 1e-4f) boundsOk = false;
            if (c.a < CardReadyHighlightPulse.AlphaMin - 1e-4f || c.a > CardReadyHighlightPulse.AlphaMax + 1e-4f) boundsOk = false;
            if (Mathf.Abs(c.r - first.r) + Mathf.Abs(c.g - first.g) + Mathf.Abs(c.b - first.b) > 0.05f) changed = true;
            minR = Mathf.Min(minR, c.r); maxR = Mathf.Max(maxR, c.r);
            minG = Mathf.Min(minG, c.g); maxG = Mathf.Max(maxG, c.g);
            minB = Mathf.Min(minB, c.b); maxB = Mathf.Max(maxB, c.b);
            minA = Mathf.Min(minA, c.a); maxA = Mathf.Max(maxA, c.a);
        }
        Check(boundsOk, "流光 tint：RGB 全程 ∈[0,1]、alpha ∈[AlphaMin,AlphaMax]（不会过曝成白块/全透明）");
        Check(changed, "流光 tint 随时间真的在变（不是静态染色）");
        Check((maxR - minR) > 0.2f && (maxG - minG) > 0.2f && (maxB - minB) > 0.15f, "三通道色都随周期扫过（原版 RGB 分层流动的本地近似；实测跨度 R/G/B = "
              + (maxR - minR).ToString("F2") + "/" + (maxG - minG).ToString("F2") + "/" + (maxB - minB).ToString("F2") + "）");
        Check((maxA - minA) > 0.2f, "alpha 有呼吸幅度（max−min = " + (maxA - minA).ToString("F2") + "）");
        var a0 = CardReadyHighlightPulse.TintAt(0f, 3); var aWrap = CardReadyHighlightPulse.TintAt(CardReadyHighlightPulse.CycleSeconds, 3);
        Check(Mathf.Abs(a0.r - aWrap.r) + Mathf.Abs(a0.g - aWrap.g) + Mathf.Abs(a0.b - aWrap.b) + Mathf.Abs(a0.a - aWrap.a) < 2e-3f, "t=0 与 t=CycleSeconds 回到同色（2.4 s 周期闭合，不跳变）");
        var p0 = CardReadyHighlightPulse.TintAt(0.4f, 0); var p1 = CardReadyHighlightPulse.TintAt(0.4f, 1); var p2 = CardReadyHighlightPulse.TintAt(0.4f, 2);
        float d01 = Mathf.Abs(p0.r - p1.r) + Mathf.Abs(p0.g - p1.g) + Mathf.Abs(p0.b - p1.b);
        float d12 = Mathf.Abs(p1.r - p2.r) + Mathf.Abs(p1.g - p2.g) + Mathf.Abs(p1.b - p2.b);
        Check(d01 > 0.01f && d12 > 0.01f, "相邻卡格错相（同刻 tint 不同 ⇒ 逐格独立时间轴，不是整屏同步闪）");
    }

    // ============================================================ D · 卡背物品窗补文（会话452 续，同轮订正：赛季描述走官方 13 语言表；仅 Type 为 🔶 本地自设计）
    static void GroupItemDisplayTexts()
    {
        const string OfficialZh = "由最优秀的人获得，这张卡背让你作为顶级玩家脱颖而出。请自豪地使用它，直到赛季结束。";
        const string OfficialEn = "Earned by the best, this cardback lets you stand out as a top player. Use it proudly until the season concludes.";
        string descKey = ItemDisplayWindow.DescSeasonTerm;
        Check(Loc.HasAnyTerm(ItemDisplayWindow.DescTerm), "官方 `Item_Description/CardbackGeneric` 仍在词条表");
        Check(Loc.HasAnyTerm(descKey), "官方键 `" + descKey + "` 在词条表可解析");
        Check(!Loc.HasEntry(descKey), "★ `" + descKey + "` **不在手写表**（⛔ 不用自拟值盖官方；原误加的手写条目已删，MainMenuScene C1 回归根因）");
        Check(Loc.HasAnyTerm(ItemDisplayWindow.TypeTerm), "🔶 本地补文 `" + ItemDisplayWindow.TypeTerm + "` 已登记（ItemDrawerConfig 资产缺失的 Type 格；官方 13 语言表无此键）");
        Check(!Loc.HasEntry("Item_Description/CardbackSeasson_MustNotExistForTest"), "（对照）HasEntry 对不存在键返回 false —— 上一条 `!HasEntry(CardbackSeasson)` 是真阴性");
        Check(Loc.Lang13Of(descKey, "zh") == OfficialZh, "★ 官方 13 语言表 zh 列 = 官方原句「由最优秀的人获得…直到赛季结束。」（逐字）");
        Check(Loc.Lang13Of(descKey, "en") == OfficialEn, "★ 官方 13 语言表 en 列 = 官方原句 Earned by the best…（逐字）");
        string[] codes = { "en", "es", "ru", "fr", "de", "pt", "it", "ko", "zh", "ja", "pl", "cs", "tr" };
        int nonEmpty = 0;
        foreach (var code in codes) if (!string.IsNullOrEmpty(Loc.Lang13Of(descKey, code))) nonEmpty++;
        CheckEq(nonEmpty, 13, "★ 官方 13 语言表该键 13/13 列全有官方译文（旧注释「官方表无此键」是只读了 en+zh-CN 老提取的误判）");

        string[] seasons = { "Cardback_Ranked_Generic_Tier1", "Cardback_Ranked_Generic_Tier2", "Cardback_Ranked_Generic_Tier3",
                             "Cardback_Ranked_Skirmish_Tier1", "Cardback_Ranked_Skirmish_Tier2", "Cardback_Ranked_Skirmish_Tier3" };
        bool allSeason = true;
        foreach (var s in seasons) if (!ItemDisplayWindow.IsSeasonRewardCardback(s)) allSeason = false;
        Check(allSeason, "6 张赛季排位奖励卡背（Ranked Generic/Skirmish Tier1–3，SO 名与 Cardbacks.json 一致）全部识别为 `CardbackSeasson` 那一档");
        Check(!ItemDisplayWindow.IsSeasonRewardCardback("Cardback_AM_Cold Blood"), "反证：普通卡背 `Cardback_AM_Cold Blood` 不走赛季描述");
        Check(!ItemDisplayWindow.IsSeasonRewardCardback("Cardback_Season_2_Tier1"), "反证：Season_2 等其他赛季卡背不误判（原版那批用的仍是 Generic）");
        Check(!ItemDisplayWindow.IsSeasonRewardCardback(null) && !ItemDisplayWindow.IsSeasonRewardCardback(""), "反证：null/空串不抛且返回 false");

        // ---- 真窗数据：ForCardback 在中文档/英文档逐字等于官方（只临时切语言、不落盘，finally 还原）----
        var langBack = Loc.Current;
        bool poBack = Loc.PersistOverride;
        try
        {
            Loc.PersistOverride = true;
            Loc.SetLanguage(AvailableLanguages.Chinese);
            var genZh = ItemDisplayWindow.ForCardback("Cardback_AM_Cold Blood");
            Check(genZh.Description == Loc.T(ItemDisplayWindow.DescTerm), "zh：普通卡背（首个卡格 `Cardback_AM_Cold Blood`）描述仍是官方 Generic");
            Check(genZh.Type == "卡背", "zh：普通卡背 Type 格 = 🔶 本地补文「卡背」（修前为空串；实得「" + genZh.Type + "」）");
            var seaZh = ItemDisplayWindow.ForCardback("Cardback_Ranked_Generic_Tier1");
            Check(seaZh.Description == OfficialZh, "★ zh：赛季卡背 `Cardback_Ranked_Generic_Tier1` 描述逐字 = **官方 zh 原文**（修前错显 Generic；上一版错用手写自拟值现已删）");
            Check(seaZh.Description != genZh.Description, "zh：赛季官方描述与普通 Generic 文本确实不同（不是同一句复用）");
            Check(seaZh.Type == "卡背", "zh：赛季卡背 Type 格也补上「卡背」");
            Check(seaZh.Title != null && seaZh.Title.Length > 0 && seaZh.Art != null, "赛季卡背物品窗的标题/大图仍正常（只补文本，不动图/标题）");
            // 其余 5 张赛季卡背同走官方 zh 描述
            int seasonOk = 0;
            for (int i = 0; i < seasons.Length; i++)
                if (ItemDisplayWindow.ForCardback(seasons[i]).Description == OfficialZh) seasonOk++;
            CheckEq(seasonOk, 6, "zh：6/6 张赛季排位卡背窗口 Description 都 = 官方 zh 原文");

            Loc.SetLanguage(AvailableLanguages.English);
            var genEn = ItemDisplayWindow.ForCardback("Cardback_AM_Cold Blood");
            Check(genEn.Description == Loc.T(ItemDisplayWindow.DescTerm), "en：普通卡背描述仍是官方 Generic（英文列）");
            Check(genEn.Type == "Card Back", "en：普通卡背 Type 格 = 🔶 本地补文 `Card Back`（实得「" + genEn.Type + "」）");
            var seaEn = ItemDisplayWindow.ForCardback("Cardback_Ranked_Skirmish_Tier3");
            Check(seaEn.Description == OfficialEn, "★ en：赛季卡背 `Cardback_Ranked_Skirmish_Tier3` 描述逐字 = **官方 en 原文**（不是自拟英文）");
            Check(seaEn.Type == "Card Back", "en：赛季卡背 Type 格也补上 `Card Back`");
            int seasonEnOk = 0;
            for (int i = 0; i < seasons.Length; i++)
                if (ItemDisplayWindow.ForCardback(seasons[i]).Description == OfficialEn) seasonEnOk++;
            CheckEq(seasonEnOk, 6, "en：6/6 张赛季排位卡背窗口 Description 都 = 官方 en 原文");
        }
        finally
        {
            Loc.SetLanguage(langBack);
            Loc.PersistOverride = poBack;
        }
    }

    // ============================================================ E · `Owned only` 接真实库存（会话452 续）
    static void GroupOwnedOnly()
    {
        CardProgress.ResetForTest();
        var pool = CardDatabase.Load();
        var st = new DeckEditorState(pool) { ShowInCollectionOnly = true, UpgradeAwareFilter = true };
        var all = st.VisibleCards();
        Check(all.Count > 0, "（前提）Owned 组：可见卡池非空");
        if (all.Count == 0) return;
        var c0 = all[0];
        int orig = CardProgress.Owned(c0.Id, c0.Rarity);
        Check(orig > 0, "（前提）真实库存播种（2 张/卡）下「" + c0.Id + "」拥有数 > 0（实得 " + orig + "）");
        // 造一张「未拥有」：把背包数量压到 0
        CardProgress.AddOwned(c0.Id, c0.Rarity, -orig);
        Check(CardProgress.Owned(c0.Id, c0.Rarity) == 0, "（夹具）把「" + c0.Id + "」拥有数压到 0");
        var f = DeckFilter.None; f.Owned = true; st.SetFilter(f);
        bool has0 = false; foreach (var c in st.VisibleCards()) if (c.Id == c0.Id) { has0 = true; break; }
        Check(!has0, "★ `Owned only` 打开 ⇒ 拥有数 0 的卡被滤掉（修前 Owned 开关对 Cards 不参与筛选）");
        f.Owned = false; st.SetFilter(f);
        bool has1 = false; foreach (var c in st.VisibleCards()) if (c.Id == c0.Id) { has1 = true; break; }
        Check(has1, "★ `Owned only` 关闭 ⇒ 未拥有的卡重新可见（开/关真的切换集合；全解锁常态下两者才相同）");
        // 还原拥有数（不落盘：_persist=false）
        CardProgress.AddOwned(c0.Id, c0.Rarity, orig);
        f.Owned = true; st.SetFilter(f);
        bool has2 = false; foreach (var c in st.VisibleCards()) if (c.Id == c0.Id) { has2 = true; break; }
        Check(has2 && CardProgress.Owned(c0.Id, c0.Rarity) == orig, "（收尾）还原拥有数 " + orig + " ⇒ 可升级/已拥有集合复原");
        Check(CollectionWindow.StylesState.Filter.Owned == false, "（前提）风格页 `Owned only` 出厂关（原版 showOnlyOwned=false）");
        CardProgress.ResetForTest();
    }

    // ============================================================ B · 风格页 → 大图初始异画档
    static void GroupStylesOpensOnAltArt()
    {
        var table = CollectionWindow.AltArtCards;
        Check(table != null && table.Length > 0, "（前提）本地异画表非空");
        if (table == null || table.Length == 0) return;
        CollectionWindow.AltArtCard? pick = null;
        CardDef card = null;
        for (int i = 0; i < table.Length; i++)
        {
            var c = CollectionData.Card(table[i].CardId);
            if (c != null) { pick = table[i]; card = c; break; }
        }
        Check(card != null, "（前提）异画表里至少有一张卡在卡库里");
        if (card == null || !pick.HasValue) return;
        var alt = pick.Value;

        // ---- 纯函数第一道：风格名 → 1 基下标 ----
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(card, alt.Style), 1,
                "`ResolveInitialAltIndex(" + card.Id + ", " + alt.Style + ")` = 1（`AltStylesOf` 里该风格 1 基下标）");
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(card, null), 0, "风格传 null ⇒ 0（原画档）");
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(card, ""), 0, "风格传空串 ⇒ 0（原画档）");
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(card, "NoSuchStyle_会话452"), 0, "查不到的风格名 ⇒ 0（原画档，且函数内出声）");
        CheckEq(CardDetailPopup.ResolveInitialAltIndex(null, alt.Style), 0, "卡为 null ⇒ 0（不抛）");

        // ---- 真窗：走生产入口 `ShowCard`，读 `AltStyleIndex` ----
        CardDetailPopup cd = null;
        try
        {
            cd = CardDetailPopup.Create(null);
            Check(cd != null, "（前提）`CardDetailPopup.Create(null)` 建出独立详情窗（不进窗口栈）");
            if (cd == null) return;

            cd.ShowCard(card, alt.Style);
            CheckEq(cd.AltStyleIndex, 1,
                    "★ 风格页入口 `ShowCard(card, \"" + alt.Style + "\")` ⇒ `AltStyleIndex == 1` —— 大图第一眼就是**异画**（修前恒 0 = 原画）");
            CheckEq(cd.AltStyleCount, 1, "（前提）该卡本地异画档数 = 1（表里就这一种风格）");

            // 左右箭头仍可回绕：1 --(+1)→ 0（原画）→ (-1)→ 1（异画）
            cd.ChangeAltStyle(+1);
            CheckEq(cd.AltStyleIndex, 0, "从初始异画档右切 ⇒ 0 原画档（回绕 n=2）");
            cd.ChangeAltStyle(-1);
            CheckEq(cd.AltStyleIndex, 1, "再左切 ⇒ 回到 1 异画档（两档互切、不跑飞）");

            // 其它入口不传风格 ⇒ 仍原画档（卡牌页 / 卡包 / 选秀 / 练习 / 卡组详情口径不变）
            cd.ShowCard(card);
            CheckEq(cd.AltStyleIndex, 0, "反证：通用 `ShowCard(card)`（不传风格）仍复位 0 原画档 —— 只有风格页入口起手异画");
            cd.ShowCard(card, null);
            CheckEq(cd.AltStyleIndex, 0, "反证：`ShowCard(card, null)` ⇒ 0 原画档");
            cd.ShowCard(card, "NoSuchStyle_会话452");
            CheckEq(cd.AltStyleIndex, 0, "反证：查不到的风格名 ⇒ 0 原画档（不猜一档顶上）");

            cd.ShowCard(card, alt.Style);
            CheckEq(cd.AltStyleIndex, 1, "（收尾）再传该风格 ⇒ 重新落回 1 异画档（不是只生效一次）");
        }
        finally
        {
            if (cd != null) UnityEngine.Object.DestroyImmediate(cd.gameObject);
        }
    }
}
