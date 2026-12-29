// B466_CardFaceStability_Assert.cs — 会话466 · SHELL-SHOP-015（翻牌后数值/图标层序）/ SHELL-COLL-009（卡框边缘 SDF 颜色）的 Editor 断言。
//
// 入口（主对话实跑；本施工代理**只做过 typecheck**，没跑 Unity/Player）：
//     Unity.exe -batchmode -quit -projectPath d:/4/Unity/MyGame -executeMethod B466_CardFaceStability_Assert.Run -logFile <日志>
//   日志筛 `[B466-CARDFACE]`；末行 `=== B466_CARDFACE 合计：N 通过 / M 失败 ===`，M 必须为 0。
//   ⚠️ 本文件**没有**接进 `MainScene` 的聚合（不在本代理白名单内）；直接 `-executeMethod` 即可单独跑。
//   ⚠️ 纯静态值 + 源码接线检查：不建窗口、不建 CardView、不写盘、不启动任何东西。
//
// ============================ 被测（产品） ============================
//   · `Core/CardView.cs::SortingOrderFor`（经只读转发 `CardView.LayerSortingOrderForTest`）——
//     开包窗 `v.EnableLayerSortingOrders()` 后给 Full 形态卡面每层写的确定性 `Renderer.sortingOrder`。
//   · `Shell/BoosterPackOpenWindow.cs::RarityInt` / `BoosterRarityColors` / `BoosterRarityColor` / `BoosterRarityOutlineColor`
//     —— 翻开后正面 `Card Highlight And Shadow` 的 `_Outline` 最终色。
//
// ============================ 真源（期望值不是拿产品常量抄的） ============================
//   1) 层序（SHELL-SHOP-015）：
//      · d:/4/_tmp_view/s461_d4run10/trace_flip3.jsonl（会话461 修后真机 trace）：
//          UI2（带护甲 GSC26）最终帧 `armourIcon.sort = 50` 且 `Armour Text.sort = 50`、同 queue 3130
//          ⇒ 护甲数值与护甲盾底板同号，仍会退回距离排序（和 461 要修的「同队列透明层按距离抢序」同一类缺陷）。
//      · 同 trace 的 UI1（无护甲 GSC34 rare）：shadow1 art10 frame20 textBg30 costBg31 info32 gem33 ephemeral34
//          title35 keywords36 army37 race38 rim39 / Melee60 Range61 Health62 Cost63 —— 其余层号已互不相同。
//      ⇒ 不变量：Full 形态**每个可见逻辑层**各拿一个互不相同的正层号；数值层严格高于任何底板/半透明覆盖层；
//         `armourIcon` 底板与承载护甲数字的 `Armour Container` 必须异号且后者更大；最大层号 < `CardView.EffectSortingOrder`(70)
//        （`Editor/CardBaseDemo.cs:1606` 已断言 70 > 60，这里把上限抬到 64 后继续不过界）。
//   2) SDF 颜色（SHELL-COLL-009）：
//      · 原版材质 `Card Frame SDF`（Material_-3316280387615011577.json）：`_Outline=(0.35849059,0.05918476,0.32679930,0)`；
//        材质 + shader `Everguild/FX/Card Highlight And Shadow` 与 `Core/CardView.cs::SdfMaterial` 的逐值抄写一致，
//        `_MainTex` 用的 `genestealers_tier4.png` 与解包原件 `40k_Cardframe_troop_GSC_SDF_tier4.png` RGBA 逐字节相同。
//      · 原版 `CardRarityColorsSO.json`（pid 764426219195092032）colors[rarity]：
//          0 None (1,1,1,1) · 1 Common (.03671235,.26070666,.31132078, α0) · 2 Rare (.07176104,.56603777,.05606978, α.6666667) ·
//          3 Epic (.56470591,.05490196,.52589482, α.6666667) · 4 Legendary (1.28216338,.47049004,0, α.6666667) ·
//          5 Special (.82352942,.16078432,0, α.6392157)。
//      · 原版 `SupportMethods__GetCardRarityFromInt.c` = `Enum.TryParse<CardRarity>(card.rarity.ToString())`；
//        `dump.cs` `enum CardRarity { None=0, Common=1, Rare=2, Epic=3, Legendary=4, Special=5 }`。
//      · 原版 `CardInBoosterPack__Initialize.c:63`：`GetCardRarityFromInt` → `CardRarityColorsSO.GetColor` →
//        `Card2DController.ChangeHighlightColor(color, isCardback:0, instant:1)`（写正面 SDF `_Outline`）。
//      · 原版 `CardInBoosterPack__ChangeState.c`：`:52/:55`（state 1）正/背面 `ToggleHighlight(on:0, instant:1)` ⇒ α 归 0；
//        `:149` 卡背 `ToggleHighlight(0, cardback:1, instant:0)`；`:152` **正面 `ToggleHighlight(1, isCardback:0, instant:1)`**。
//      · 原版 `Card2DController__ToggleHighlight.c`：新色 = `CONCAT44((float)param_2, (int)puVar3[1])`
//        ⇒ RGB = 材质当前 `_Outline` 的 RGB（= 稀有度 RGB）、**α = (float)on = 1.0**；instant=1 时
//        `UIImageMaterialColorChanger__DoColorChange` 直接 `Material.SetColor`。
//      ⇒ 翻开后正面 SDF 边框终值 = **(稀有度 RGB, α 1.0)**；不是 SO 里的 α .667/.639，也不是 None 的白。
//
// ============================ 覆盖 ============================
//   L  层序纯值：可见逻辑层全部 >0 且两两不同；ascending 组 shadow<art<frame<textBg<…<rim；数值层全部 > frame/info/gem/armourIcon；
//      Armour Container(64) ≠ armourIcon(50) 且更大；Melee/Range/Armour/Health/Cost 五个数值层互异；stat*/badge*/glow_* 既有口径不破；
//      未列名层仍返回 -1；最大层号 64 < EffectSortingOrder 70。
//   R  稀有度枚举：common1 rare2 epic3 legendary4 special5 None0；null/不认识 ⇒ 0；旧码 common/special→0 的两处错不再出现。
//   C  SDF 描边色：BoosterRarityOutlineColor(RarityInt(card)) 对六档逐一等于「SO 的 RGB + α 1.0」；Legendary r 仍 >1 不 clamp；
//      Common 不是白（旧码拿到 None 白）、Special 拿到红橙；BoosterRarityColors 表本身仍逐位等于 SO（含 α 原值，不改表）。
//   S  源码接线：BoosterPackOpenWindow.cs 里 `v.EnableLayerSortingOrders();` 仍在 `CardFan.SetCardQueue(v, q0 + 2);` 之后；
//      开包建卡调用的是 `BoosterRarityOutlineColor(RarityInt(Cards[i]))`（旧 α 表直传不再出现）；
//      BoosterOpenLedger.AnyLegendary 用 `== 4`（Special=5 不冒充传奇）。
//
// ============================ 鉴别力（改坏哪里会红） ============================
//   · 把 `Armour Container` 改回 50（旧值）⇒ L2/L3 红（与 `armourIcon` 同号）。
//   · 把 `EffectSortingOrder` 调到 ≤64 ⇒ L5 红。
//   · `RarityInt` 把 common/special 退回 0 或把 special 并进 4 ⇒ R1/R2 红。
//   · 开包改回 `v.SetOutline(BoosterRarityColor(RarityInt(Cards[i])))` ⇒ C1(Common 非白)/C2(α=1)/S2 红。
//   · 给 `BoosterRarityOutlineColor` 加 Clamp01 或改成直接用表里的 α ⇒ C2/C3 红。
//   · 把 `AnyLegendary` 的 `== 4` 改回 `>= 4` ⇒ S3 红。

using System;
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static class B466_CardFaceStability_Assert
{
    const string P = "[B466-CARDFACE] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话466 · 卡面层序确定性（SHELL-SHOP-015 余项）+ 稀有度 SDF 描边色（SHELL-COLL-009）===");
        RunSafe("L 层序纯值", SectionLayerOrder);
        RunSafe("R 稀有度枚举", SectionRarityEnum);
        RunSafe("C SDF 描边色", SectionOutlineColour);
        RunSafe("S 源码接线", SectionSource);
        Debug.Log(P + "=== B466_CARDFACE 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    static void RunSafe(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Fail++; Debug.LogError(P + name + " 抛异常：" + e.GetType().Name + ": " + e.Message); }
    }

    static void Check(bool ok, string msg)
    {
        if (ok) { Pass++; Debug.Log(P + "✓ " + msg); }
        else { Fail++; Debug.LogError(P + "✗ " + msg); }
    }

    static bool Near(float a, float b, float eps = 1e-6f) { return Mathf.Abs(a - b) < eps; }
    static bool Near(Color a, Color b, float eps = 1e-6f)
    {
        return Near(a.r, b.r, eps) && Near(a.g, b.g, eps) && Near(a.b, b.b, eps) && Near(a.a, b.a, eps);
    }

    // ==================================================================
    //  L · 层序（CardView.SortingOrderFor）
    // ==================================================================
    static void SectionLayerOrder()
    {
        // ---- L1：开包 Full 形态逐层都有确定的正层号，且「不同逻辑层」两两不同号 ----
        // 名单 = run10 trace_flip3 UI1（无护甲 rare）实际出现的可见层 + UI2（带护甲 common）多出的 armourIcon/Armour Container。
        // 注意：同一逻辑层的 TMP 主网格与 `TMP_SubMesh`（节点名 New Game Object）名字相同 ⇒ GetComponentsInChildren 一起盖成同号，
        //       不在此表里当两个逻辑层。
        string[] ascending = { "shadow", "art", "frame", "textBg", "costBg", "info", "gem", "ephemeral", "title", "keywords", "army", "race", "rim" };
        string[] stats = { "Melee Attack Container", "Range Attack Container", "Health Container", "Cost Container", "Armour Container" };
        var seen = new Dictionary<int, string>();
        int prev = int.MinValue; bool ascOk = true; string ascDetail = "";
        foreach (var n in ascending)
        {
            int o = CardView.LayerSortingOrderForTest(n);
            if (o <= 0) { ascOk = false; ascDetail += " " + n + "=" + o; continue; }
            if (o <= prev) { ascOk = false; ascDetail += " " + n + ":" + o + "<=前层" + prev; }
            prev = o;
            string other;
            if (seen.TryGetValue(o, out other)) { ascOk = false; ascDetail += " " + n + "与" + other + "同号" + o; }
            else seen[o] = n;
        }
        Check(ascOk, "L1 非数值层 shadow<art<frame<textBg<costBg<info<gem<ephemeral<title<keywords<army<race<rim 严格递增且无重号" + ascDetail);

        // ---- L2：数值层 > 任何底板/覆盖层；本次修的护甲文字(64) 必须严格高于护甲盾底板 armourIcon(50) ----
        int armourIcon = CardView.LayerSortingOrderForTest("armourIcon");
        int armourText = CardView.LayerSortingOrderForTest("Armour Container");
        Check(armourIcon == 50, "L2a `armourIcon`（护甲盾底板 pedestal_icon_armor）层号 = 50｜实得 " + armourIcon);
        Check(armourText > armourIcon && armourText != armourIcon,
              "L2b ★ `Armour Container`（护甲数值 TMP）层号 > `armourIcon` 且异号（旧值 50=50 与底板同号会退回距离排序）｜实得 文字=" + armourText + " 底板=" + armourIcon);
        Check(armourText == 64, "L2c `Armour Container` 独占 64（与 trace 判据表一致）｜实得 " + armourText);

        bool statsOk = true; string statsDetail = "";
        var statSeen = new Dictionary<int, string>();
        foreach (var n in stats)
        {
            int o = CardView.LayerSortingOrderForTest(n);
            string other = null;
            bool dup = statSeen.TryGetValue(o, out other);
            if (o <= 0 || dup) { statsOk = false; statsDetail += " " + n + "=" + o + (dup ? "(与" + other + "同号)" : ""); }
            else statSeen[o] = n;
            int frameO = CardView.LayerSortingOrderForTest("frame");
            int infoO = CardView.LayerSortingOrderForTest("info");
            int gemO = CardView.LayerSortingOrderForTest("gem");
            int artO = CardView.LayerSortingOrderForTest("art");
            if (o <= frameO || o <= infoO || o <= gemO || o <= artO || o <= armourIcon)
            { statsOk = false; statsDetail += " " + n + "=" + o + "(未高于底板/框/立绘)"; }
        }
        Check(statsOk, "L3 五个数值层 Melee/Range/Armour/Health/Cost 都是正号、互不相同、且全部严格高于 art/frame/info/gem/armourIcon" + statsDetail);

        // ---- L4：既有 Board 档口径不破 ----
        Check(CardView.LayerSortingOrderForTest("stat1") == 60 && CardView.LayerSortingOrderForTest("stat2") == 60
              && CardView.LayerSortingOrderForTest("stat3") == 60 && CardView.LayerSortingOrderForTest("stat4") == 60,
              "L4a Board 数值层 `stat1..4` 仍 = 60（本次未动 Board 口径）");
        Check(CardView.LayerSortingOrderForTest("badgePlate0") == 40 && CardView.LayerSortingOrderForTest("badgeIcon0") == 41
              && CardView.LayerSortingOrderForTest("badgeCounter0") == 42,
              "L4b Board 徽标层 badgePlate40 / badgeIcon41 / badgeCounter42 不变");
        Check(CardView.LayerSortingOrderForTest("glow_melee") == 15 && CardView.LayerSortingOrderForTest("glow_ranged") == 15,
              "L4c 合法目标底光 glow_melee/glow_ranged 仍 = 15（高于 art10、低于 frame20）");
        Check(CardView.LayerSortingOrderForTest("__not_a_layer__") == -1,
              "L4d 未列名层仍返回 -1（不把 VFX、血痕等统一压成 0）");
        // `SortingOrderFor` 首句 `if (string.IsNullOrEmpty(n)) return 0;` ⇒ 空名/null 的既有口径是 0（不是 -1）。
        Check(CardView.LayerSortingOrderForTest("") == 0 && CardView.LayerSortingOrderForTest(null) == 0,
              "L4e 空名 / null 走既有首句守卫返 0（不会抛、也不会被当成未列名层）");

        // ---- L5：卡面最高层号仍低于卡上特效基准 70（CardBaseDemo 的既有前提随之仍是 70>最高层）----
        int max = 0; string maxName = "";
        foreach (var n in ascending) { int o = CardView.LayerSortingOrderForTest(n); if (o > max) { max = o; maxName = n; } }
        foreach (var n in stats) { int o = CardView.LayerSortingOrderForTest(n); if (o > max) { max = o; maxName = n; } }
        if (armourIcon > max) { max = armourIcon; maxName = "armourIcon"; }
        Check(max == 64 && max < CardView.EffectSortingOrder,
              "L5 卡面最高层号 = " + max + "（" + maxName + "）且 < CardView.EffectSortingOrder(" + CardView.EffectSortingOrder + ")｜改坏=把护甲文字或特效基准调到越界");

        // ---- L6：源码头注释与映射行一致（防「只改测试表不改实现」）----
        string cv = ReadAsset("CardPresentation/Core/CardView.cs");
        if (cv == null) { Check(false, "L6 读不到 Core/CardView.cs（源码接线检查前提不成立）"); return; }
        Check(cv.Contains("if (n == \"Armour Container\") return 64;"),
              "L6a Core/CardView.cs 的 SortingOrderFor 里 `Armour Container` 分支 = return 64");
        Check(!cv.Contains("if (n == \"Armour Container\") return 50;"),
              "L6b 旧值 `Armour Container ⇒ return 50` 已不在");
    }

    // ==================================================================
    //  R · 稀有度枚举（BoosterPackOpenWindow.RarityInt）
    // ==================================================================
    static CardDef Card(string rarity)
    {
        // CardDef 公共构造器（RuleEngine/Core/CardDef.cs:839）：前 10 个必填，其余缺省。
        return new CardDef("B466_" + rarity, "B466_" + rarity, "unit", "", rarity, "Test", 1, 1, 1, 0);
    }

    static void SectionRarityEnum()
    {
        // 原版 dump.cs `enum CardRarity { None=0, Common=1, Rare=2, Epic=3, Legendary=4, Special=5 }`
        Check(BoosterPackOpenWindow.RarityInt(Card("common")) == 1, "R1a common ⇒ 1 (Common)｜实得 " + BoosterPackOpenWindow.RarityInt(Card("common")));
        Check(BoosterPackOpenWindow.RarityInt(Card("rare")) == 2, "R1b rare ⇒ 2 (Rare)");
        Check(BoosterPackOpenWindow.RarityInt(Card("epic")) == 3, "R1c epic ⇒ 3 (Epic)");
        Check(BoosterPackOpenWindow.RarityInt(Card("legendary")) == 4, "R1d legendary ⇒ 4 (Legendary)");
        Check(BoosterPackOpenWindow.RarityInt(Card("special")) == 5, "R1e ★ special ⇒ 5 (Special)（旧码落 0）｜实得 " + BoosterPackOpenWindow.RarityInt(Card("special")));
        Check(BoosterPackOpenWindow.RarityInt(Card("None")) == 0, "R1f None ⇒ 0 (None)");
        Check(BoosterPackOpenWindow.RarityInt(null) == 0, "R2a null ⇒ 0（不抛）");
        Check(BoosterPackOpenWindow.RarityInt(Card("banana")) == 0, "R2b 不认识的串 ⇒ 0（不抛、不乱入表项）");
        Check(BoosterPackOpenWindow.RarityInt(Card("common")) != 0 && BoosterPackOpenWindow.RarityInt(Card("special")) != 0,
              "R2c ★ 旧缺陷已除：common、special 都不再落 0(None)——否则拿错 BoosterRarityColors 表项（白/白）");
    }

    // ==================================================================
    //  C · SDF 描边色（BoosterRarityOutlineColor）
    // ==================================================================
    static void SectionOutlineColour()
    {
        var t = BoosterPackOpenWindow.BoosterRarityColors;
        // ---- C0：源表本身仍是原版 SO 逐位值（含两张 alpha；这张表是 Initialize 初写用的，不能因本次改动被改脏）----
        Check(t != null && t.Length == 6
              && Near(t[0], new Color(1f, 1f, 1f, 1f))
              && Near(t[1], new Color(0.03671235218644142f, 0.26070666313171387f, 0.31132078170776367f, 0f))
              && Near(t[2], new Color(0.07176104187965393f, 0.5660377740859985f, 0.05606977641582489f, 0.6666666865348816f))
              && Near(t[3], new Color(0.5647059082984924f, 0.054901957511901855f, 0.525894820690155f, 0.6666666865348816f))
              && Near(t[4], new Color(1.282163381576538f, 0.470490038394928f, 0f, 0.6666666865348816f), 1e-5f)
              && Near(t[5], new Color(0.8235294222831726f, 0.16078431904315948f, 0f, 0.6392157077789307f), 1e-5f),
              "C0 BoosterRarityColors 表仍逐位等于原版 CardRarityColorsSO（α 原值 .667/.639、Common α0、Legendary r1.282 均未改）");

        // ---- C1：翻开后正面 _Outline 终值 = (SO 的 RGB, α 1.0) —— 逐档对原版真值 ----
        Color common = BoosterPackOpenWindow.BoosterRarityOutlineColor(BoosterPackOpenWindow.RarityInt(Card("common")));
        Color rare = BoosterPackOpenWindow.BoosterRarityOutlineColor(BoosterPackOpenWindow.RarityInt(Card("rare")));
        Color epic = BoosterPackOpenWindow.BoosterRarityOutlineColor(BoosterPackOpenWindow.RarityInt(Card("epic")));
        Color legendary = BoosterPackOpenWindow.BoosterRarityOutlineColor(BoosterPackOpenWindow.RarityInt(Card("legendary")));
        Color special = BoosterPackOpenWindow.BoosterRarityOutlineColor(BoosterPackOpenWindow.RarityInt(Card("special")));
        Color none = BoosterPackOpenWindow.BoosterRarityOutlineColor(BoosterPackOpenWindow.RarityInt(Card("None")));

        Check(Near(common, new Color(0.03671235218644142f, 0.26070666313171387f, 0.31132078170776367f, 1f)),
              "C1a ★ Common 翻开描边 = 原版 Common RGB 暗蓝 + α1.0｜实得 " + common + "（旧码拿到 None 白）");
        Check(!Near(common, Color.white), "C1b ★ Common 描边不再是白色（旧码 RarityInt(common)=0 ⇒ BoosterRarityColor(0)=None (1,1,1,1)）");
        Check(Near(rare, new Color(0.07176104187965393f, 0.5660377740859985f, 0.05606977641582489f, 1f)),
              "C1c Rare 翻开描边 = 原版绿 RGB + α1.0｜实得 " + rare);
        Check(Near(epic, new Color(0.5647059082984924f, 0.054901957511901855f, 0.525894820690155f, 1f)),
              "C1d Epic 翻开描边 = 原版洋红 RGB + α1.0｜实得 " + epic);
        Check(Near(legendary, new Color(1.282163381576538f, 0.470490038394928f, 0f, 1f), 1e-5f),
              "C1e Legendary 翻开描边 = 原版橙 RGB（r=1.282163>1 仍不 clamp）+ α1.0｜实得 " + legendary);
        Check(Near(special, new Color(0.8235294222831726f, 0.16078431904315948f, 0f, 1f), 1e-5f),
              "C1f ★ Special 翻开描边 = 原版红橙 RGB + α1.0｜实得 " + special + "（旧码拿到 None 白）");
        Check(Near(none, Color.white), "C1g None 档 = 白 RGB + α1.0（原版 ToggleHighlight(on:1) 对当前白 RGB 取 α1）｜实得 " + none);

        // ---- C2：α 必须是 1.0（原版 ToggleHighlight(on:1)），不是 SO 表的 .667/.639 ----
        Check(Near(common.a, 1f) && Near(rare.a, 1f) && Near(epic.a, 1f) && Near(legendary.a, 1f) && Near(special.a, 1f),
              "C2 ★ 五档可见稀有度翻开终值 α 全 = 1.0（原版 ToggleHighlight(on:1) 直接取 on；旧码用 SO 的 .667/.639 偏暗）｜实得 " + common.a + "/" + rare.a + "/" + epic.a + "/" + legendary.a + "/" + special.a);
        Check(rare.a > 0.6666667f + 1e-4f && epic.a > 0.6666667f + 1e-4f,
              "C2b ★ Rare/Epic α 严格大于 SO 初写值 .6667（灭自证：直接把表项返回 ⇒ 本条红）");

        // ---- C3：HDR / 不 clamp / 表函数本身仍返回原版 α ----
        Check(legendary.r > 1f, "C3a Legendary r = 1.282163 仍 > 1（不 Clamp01）｜实得 " + legendary.r);
        Check(Near(BoosterPackOpenWindow.BoosterRarityColor(1).a, 0f) && Near(BoosterPackOpenWindow.BoosterRarityColor(2).a, 0.6666666865348816f)
              && Near(BoosterPackOpenWindow.BoosterRarityColor(5).a, 0.6392157077789307f),
              "C3b `BoosterRarityColor` 本身仍忠实返回 SO 表（Common α0 / Rare α.6667 / Special α.6392）—— α=1 只在翻牌落点 `BoosterRarityOutlineColor` 覆盖");
        Check(!Near(rare, epic) && !Near(common, none) && !Near(special, none),
              "C3c 各稀有度描边 RGB 互不相同，且 Common/Special 与 None 白可区分");
    }

    // ==================================================================
    //  S · 源码接线（防只加常量不改生产调用点）
    // ==================================================================
    static string ReadAsset(string rel)
    {
        try
        {
            string root = Application.dataPath;
            if (string.IsNullOrEmpty(root)) return null;
            string p = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(p) ? File.ReadAllText(p) : null;
        }
        catch { return null; }
    }

    static void SectionSource()
    {
        string bp = ReadAsset("CardPresentation/Shell/BoosterPackOpenWindow.cs");
        string led = ReadAsset("CardPresentation/Shell/BoosterOpenLedger.cs");
        if (bp == null) { Check(false, "S 读不到 Shell/BoosterPackOpenWindow.cs（源码接线检查前提不成立）"); return; }

        int iQueue = bp.IndexOf("CardFan.SetCardQueue(v, q0 + 2);", StringComparison.Ordinal);
        int iSort = bp.IndexOf("v.EnableLayerSortingOrders();", StringComparison.Ordinal);
        int iOut = bp.IndexOf("v.SetOutline(BoosterRarityOutlineColor(RarityInt(Cards[i])));", StringComparison.Ordinal);
        Check(iSort > 0 && iQueue > 0 && iOut > 0 && iQueue < iSort && iSort < iOut,
              "S1 开包建卡顺序仍是 SetCardQueue(q0+2) → EnableLayerSortingOrders() → SetOutline(BoosterRarityOutlineColor(RarityInt(Cards[i])))（idx " + iQueue + "/" + iSort + "/" + iOut + "）");
        Check(!bp.Contains("v.SetOutline(BoosterRarityColor(RarityInt(Cards[i])))"),
              "S2 ★ 旧调用 `v.SetOutline(BoosterRarityColor(RarityInt(Cards[i])))`（直传 SO α）已不在生产代码里");
        Check(bp.Contains("c.a = 1f;") && bp.Contains("public static Color BoosterRarityOutlineColor(int rarity)"),
              "S2b `BoosterRarityOutlineColor` 存在且把 α 写成 1f");
        Check(led == null || led.Contains("RarityInt(defs[i]) == 4"),
              "S3 `BoosterOpenLedger.AnyLegendary` 用 `RarityInt(...) == 4`（Special=5 不冒充传奇；读不到 BoosterOpenLedger.cs 时按由 typecheck 兜底）");
        string cv = ReadAsset("CardPresentation/Core/CardView.cs");
        Check(cv != null && cv.Contains("public void EnableLayerSortingOrders() { _layerSortingOrdersForced = true; ApplyBoardSortingOrders(); }"),
              "S4 `CardView.EnableLayerSortingOrders` 仍是「强制开关 + 立刻按层名定序」（Board 口径未改）");
    }
}
