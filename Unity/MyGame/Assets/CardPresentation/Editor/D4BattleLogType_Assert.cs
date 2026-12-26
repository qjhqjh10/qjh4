// D4BattleLogType_Assert.cs — 会话446 施工子代理：SHELL-D4-010（战斗记录行逐材质字效）+ SHELL-D4-013（记录行余项）
// 的 Editor 宿主自检。挂法：`D4ProfileFixes_Assert.Run()` 末尾调用 `D4BattleLogType_Assert.Run()`（同一宿主，
// 结果计入 `[D4-FIX445]` 与 `[Menu]` 合计）。不改玩家真档：只读 `PlayerProfileWindow.LastOpened`、临时
// `BattleLogData.ResetForTest()` 喂合成夹具，finally 清掉夹具并把进来前的表原样放回、切回原页签。
//
// 期望值来源（⛔ 不读产品自己的常量当期望）：
//   · `取证/会话440/D4_p2/原版P2静态取证.md` §C.3.1（TMP 字体/字号/样式/对齐/margin）× §C.3.2（原版材质逐字段）
//     × §C.4 C4–C11；材质原值另由 `d:/2/新解包资源/assets_full/bundle_fonts_assets_all/Material/*.json` 复核。
//   · 原版 `BattleLogPlayerDisplay.Initialize` Ghidra `d:/2/tools/decomp_full/BattleLogPlayerDisplay__Initialize.c`
//     :71-78（currentRating）/ :121-186（flag2 → armyImage）。`BattleLogItem.Initialize`（Result fontMaterial）见取证 §C.3.3。
//
// 覆盖：
//   D0 纯规则：原版 `flag2`（`BattleLogData.ArmyGlyphEligible`）真值表 —— 含边界 2499/2500、传奇、V3、卡未解析。
//   D1 Result 三态：字体面 Asar、材质名 Green/Red/Cream、面色（含 HDR 红原值）/膨胀/描边/描边色/SDF 比例、顶点色白、字号 max75。
//      汉字档（若当前语言把 Result 本地化成中文）：同一批材质参数写在 Noto 克隆上，名字带 `[CJK-fallback approx]`（如实标近似）。
//   D2 其余逐材质：Hero Name / skullCounter = Pragati Light Cream（真实原版资产 .mat）；Player Name = Asar Cream light outline
//      + 字体样式含 Underline（两方）；Alliance Name = 同材质无下划线 + VAlign Midline(Geometry) + 我方 margin.x≈−89.21039 /
//      敌方 margin=0 + 实际渲出右缘贴框右沿、长名可用宽>250；Mode = Pragati 默认 Atlas 材质白 + 左对齐 + VAlign Top；
//      Score = Pragati 白 + 两侧 auto max 50px（旧码钳在 46.25/35.85）。
//   D3 Score Icon：普通记录（真实记录形状：无现代排位快照）两边都不画 `Score Icon (1)`；`Score Icon` 始终在且为出厂 rank 图。
//      正控：快照置 true + 可解析督军 ⇒ 画真实 UM/Orks 徽（不是出厂 Sororitas）；快照 true 但卡不可解析 ⇒ 仍隐藏。
//   D4 缺口反例：OwnScore/EnemyScore 为空串（= BattleDriver.RecordBattleLog 真实写法）时 Score 文本为空，⛔ 不自造 "1 (+0)" 数字。
//   （PinButton 底图染色已有 `MainMenuScene` 会话440 断言；本文件不重复点它。）
using System.Collections.Generic;
using CardPresentation;
using TMPro;
using UnityEngine;

public static class D4BattleLogType_Assert
{
    const string P = "[D4-BL446] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    // 原版根模板 `GameObject/Match Log.prefab`（取证 §C.2/C.3）。
    const float RowW = 1445.9355f, RowLeft = 326.03f;          // 行绝对左缘来自 MainMenuScene 既有实跑 CheckAtWorld(row,326.03..1771.97)
    const float PlayerInfoW = 722.96775f;
    const float OwnClanRightInRow = PlayerInfoW - 163f;        // 959.96775? 实为 559.96775（下：PlayerInfoW=722.96775; −163）
    const float FoeClanLeftInRow = PlayerInfoW + 165f;

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "--- D0 · 原版 flag2（Score Icon (1)/armyImage）纯规则真值表 ---");
        SectionRule();

        PlayerProfileWindow pp = PlayerProfileWindow.LastOpened;
        if (pp == null) pp = MainMenuRuntime.OpenProfile();
        if (pp == null) { Ok(false, "前提：PlayerProfileWindow 拿不到 ⇒ D1–D4 验不了（⛔ 不静默跳过）"); return; }

        var prevTab = pp.CurrentTab;
        var saved = new List<BattleLogData.Match>(BattleLogData.All);
        try
        {
            if (pp.CurrentTab != WindowTabType.ProfileBattleLog) pp.ChangeTab(WindowTabType.ProfileBattleLog);
            Ok(pp.CurrentTab == WindowTabType.ProfileBattleLog, "前提：档案窗已切到 Battle Log 页（实得 " + pp.CurrentTab + "）");
            var tab = pp.Page(WindowTabType.ProfileBattleLog) as BattleLogTab;
            Ok(tab != null, "前提：BattleLogTab 页组件在");
            if (tab == null) return;
            try { BattleLogData.ResetForTest(); if (tab.RowsScroll != null) tab.RowsScroll.SetOffset(0f); tab.RefreshRows(); }
            catch (System.Exception e) { Ok(false, "清场抛异常：" + e.GetType().Name + " " + e.Message); }

            SectionResult(tab);
            SectionOtherInks(tab);
            SectionBadge(tab);
            SectionScoreGap(tab);
        }
        catch (System.Exception e)
        {
            Ok(false, "D1–D4 主段抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            try
            {
                BattleLogData.ResetForTest();
                for (int i = 0; i < saved.Count; i++) BattleLogData.All.Add(saved[i]);
                var t = pp.Page(WindowTabType.ProfileBattleLog) as BattleLogTab;
                if (t != null) t.RefreshRows();
                if (pp.CurrentTab != prevTab) pp.ChangeTab(prevTab);
            }
            catch (System.Exception e) { Debug.LogWarning(P + "还原夹具/页签时出声：" + e.Message); }
        }

        Debug.Log(P + "=== D4BattleLogType 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    // ============================================================ D0 纯规则
    static void SectionRule()
    {
        var V2 = BattleLogData.RankDivisionShape.V2Only;
        // 正控：现代 V2（非 V3）+ 传奇（rating<2500 也走传奇支）+ 卡可解析 ⇒ true
        Ok(BattleLogData.ArmyGlyphEligible(V2, true, 2000, true), "D0-1 正控 V2Only + IsLegendary + rating2000 + 卡可解析 ⇒ flag2=true");
        // 正控：≥2500 短路径（不要求传奇）+ 卡可解析 ⇒ true
        Ok(BattleLogData.ArmyGlyphEligible(V2, false, 2500, true), "D0-2 正控 V2Only + rating==2500（边界）+ 卡可解析 ⇒ flag2=true（≥2500 短路径）");
        // 反例：同条件 −1 分 ⇒ false（原版 Iron I 等非传奇低分隐藏）
        Ok(!BattleLogData.ArmyGlyphEligible(V2, false, 2499, true), "D0-3 反例 V2Only 非传奇 rating2499（边界−1）⇒ flag2=false");
        Ok(!BattleLogData.ArmyGlyphEligible(V2, true, 2000, false), "D0-4 反例 传奇但 heroCard 解析不到（op_Implicit 假）⇒ flag2=false");
        Ok(!BattleLogData.ArmyGlyphEligible(BattleLogData.RankDivisionShape.V3, true, 2000, true), "D0-5 反例 命中 RankedDivisionV3 类型检查（Ghidra :137-147 挡下）⇒ false，哪怕传奇/卡可解析");
        Ok(!BattleLogData.ArmyGlyphEligible(BattleLogData.RankDivisionShape.V3, false, 3000, true), "D0-6 反例 V3 + rating3000 ⇒ flag2=false（原版仍被 V3 检查挡下）");
        Ok(!BattleLogData.ArmyGlyphEligible(BattleLogData.RankDivisionShape.Legacy, true, 2800, true), "D0-7 反例 旧制 Legacy（非 V2）⇒ false");
        Ok(!BattleLogData.ArmyGlyphEligible(BattleLogData.RankDivisionShape.None, true, 3000, true), "D0-8 反例 无排位事件/段位对象 null ⇒ false（练习/单机本地记录落这一支）");
        var plain = new BattleLogData.Match();
        Ok(!plain.OwnModernRankArmyGlyph && !plain.EnemyModernRankArmyGlyph, "D0-9 记录默认快照（含旧档/录像兜底反序列化缺字段）= 两边 false ⇒ 隐藏");
    }

    // ============================================================ D1 Result 三态逐材质
    static void SectionResult(BattleLogTab tab)
    {
        Debug.Log(P + "--- D1 · Result 三态运行期 fontMaterial（Asar Green / Red HDR / Cream）---");
        CheckResult(tab, BattleLogData.Outcome.Victory, "Asar-Regular Green", new Color(0f, 1f, 0f, 1f), 0.18000000715255737f, 0.15000000596046448f, 0.6208333373069763f);
        CheckResult(tab, BattleLogData.Outcome.Defeat, "Asar-Regular Red", new Color(2.9960784912109375f, 0.062745101749897f, 0f, 1f), 0.18000000715255737f, 0.11999999731779099f, 0.6208333373069763f);
        CheckResult(tab, BattleLogData.Outcome.Draw, "Asar-Regular Cream", new Color(1f, 0.8078431487083435f, 0.5137255191802979f, 1f), 0f, 0f, 0.7708333134651184f);
    }

    static void CheckResult(BattleLogTab tab, BattleLogData.Outcome oc, string origName, Color face, float dilate, float outline, float ratioB)
    {
        string tag = "D1[" + oc + "] ";
        var row = Feed(tab, Fixture(oc), tag);
        if (row == null) return;
        var t = Child(row, "Result");
        var lb = t != null ? t.GetComponent<Label>() : null;
        if (!Need(lb, t, tag + "`Result` Label")) return;
        Ok(lb.Text == BattleLogData.ResultText(oc), tag + "文案 = ResultText(" + oc + ") 实得「" + lb.Text + "」");
        Ok(lb.Face == TmpFont.Face.LatinUi, tag + "指定字体面 = Asar（原版 b80ad157；实得 " + lb.Face + "）");
        var actual = lb.ActualFace;
        Ok(actual == TmpFont.Face.LatinUi || actual == TmpFont.Face.Cjk, tag + "实际面 = Asar（拉丁 Result 串）或 CJK 回退（中文本地化）实得 " + actual);
        bool approx = actual == TmpFont.Face.Cjk;
        string gotName = lb.FontMaterialName ?? "";
        string wantName = origName + (approx ? " [CJK-fallback approx]" : "");
        Ok(gotName == wantName, tag + "fontMaterial 名 = `" + wantName + "`（实得 `" + gotName + "`）");
        var mat = lb.FontMaterialNow;
        if (mat == null) { Ok(false, tag + "FontMaterialNow = null"); return; }
        var fc = mat.GetColor("_FaceColor");
        Ok(ColorNear(fc, face, 1e-3f), tag + "_FaceColor = (" + C(face) + ") 实得 (" + C(fc) + ")" + (oc == BattleLogData.Outcome.Defeat ? "（HDR 原值 2.9960785… 不夹 1）" : ""));
        Ok(Near(mat.GetFloat("_FaceDilate"), dilate, 1e-4f), tag + "_FaceDilate = " + dilate.ToString("F3") + " 实得 " + mat.GetFloat("_FaceDilate").ToString("F4"));
        Ok(Near(mat.GetFloat("_OutlineWidth"), outline, 1e-4f), tag + "_OutlineWidth = " + outline.ToString("F3") + " 实得 " + mat.GetFloat("_OutlineWidth").ToString("F4"));
        Ok(ColorNear(mat.GetColor("_OutlineColor"), Color.black, 1e-3f), tag + "_OutlineColor = 黑（原版材质）实得 (" + C(mat.GetColor("_OutlineColor")) + ")");
        Ok(Near(mat.GetFloat("_OutlineSoftness"), 0f, 1e-4f), tag + "_OutlineSoftness = 0（原版材质）实得 " + mat.GetFloat("_OutlineSoftness"));
        if (!approx)
        {
            Ok(Near(mat.GetFloat("_GradientScale"), 6f, 1e-4f), tag + "拉丁面 _GradientScale = 6（原版 Asar 材质）实得 " + mat.GetFloat("_GradientScale"));
            Ok(Near(mat.GetFloat("_ScaleRatioA"), 0.8333333134651184f, 1e-4f), tag + "拉丁面 _ScaleRatioA = 0.8333333 实得 " + mat.GetFloat("_ScaleRatioA"));
            Ok(Near(mat.GetFloat("_ScaleRatioB"), ratioB, 1e-4f) && Near(mat.GetFloat("_ScaleRatioC"), ratioB, 1e-4f),
                tag + "拉丁面 _ScaleRatioB/C = " + ratioB.ToString("F7") + "（= 默认 − FaceDilate×RatioA）实得 " + mat.GetFloat("_ScaleRatioB") + " / " + mat.GetFloat("_ScaleRatioC"));
        }
        else
        {
            Ok(mat.GetFloat("_GradientScale") > 0f, tag + "汉字回退近似：保留 Noto 自己的 _GradientScale=" + mat.GetFloat("_GradientScale") + "（⛔ 未冒充原版拉丁材质逐位一致，仅面色/膨胀/描边参数同值）");
        }
        Ok(ColorNear(lb.color, Color.white, 1e-4f), tag + "顶点色归白（原版 m_fontColor=(1,1,1,1)，面色由材质出）实得 (" + C(lb.color) + ")");
        var tmp = t.GetComponentInChildren<TMP_Text>(true);
        Ok(tmp != null && ColorNear(tmp.color, Color.white, 1e-4f), tag + "TMP.color 也是白（材质 _FaceColor × 白 = 原版面色）");
        Ok((lb.FontStyleNow & FontStyles.Bold) == 0 && (lb.FontStyleNow & FontStyles.Underline) == 0, tag + "fontStyle 仍 Normal（原版 400/0；粗厚来自材质膨胀，不是 Bold）实得 " + lb.FontStyleNow);
        float maxPx = lb.FontSizeToPxNow(lb.FontSizeMax, lb.ActualFace);
        Ok(Near(maxPx, 75f, 0.08f), tag + "auto max = 75px（原版 [40..75]）实得 " + maxPx.ToString("F2") + "px");
    }

    // ============================================================ D2 其余逐材质 + 下划线/margin/对齐/字号上限
    static void SectionOtherInks(BattleLogTab tab)
    {
        Debug.Log(P + "--- D2 · Hero/skullCounter · Player/Alliance（下划线/margin/VAlign）· Mode（Left/Top）· Score（max50）---");
        var m = Fixture(BattleLogData.Outcome.Victory);
        m.Mode = "Skirmish mode";
        m.PlayerClan = "Astra Militarum Veteran Cohort of Cadia";      // 长名：原版负左 margin 允许超过 250 宽（自然宽远超 339 ⇒ 自适应后铺到扩展可用宽）
        m.EnemyClan = "Adeptus Astartes";
        var row = Feed(tab, m, "D2 ");
        if (row == null) return;
        var pInfo = Child(row, "Player Info");
        var eInfo = Child(row, "Enemy Info");
        Ok(pInfo != null && eInfo != null, "D2 前提：Player Info / Enemy Info 在");
        if (pInfo == null || eInfo == null) return;

        // ---- Hero Name：Pragati Light Cream（原版真实 .mat 资产）----
        var heroLb = Lb(pInfo, "Hero Name");
        if (Need(heroLb, null, "D2 我方 Hero Name"))
        {
            Ok(heroLb.Text == "Uriel Ventris", "D2 Hero Name 文案 = Uriel Ventris 实得「" + heroLb.Text + "」");
            Ok(heroLb.Face == TmpFont.Face.LatinCardBody && heroLb.ActualFace == TmpFont.Face.LatinCardBody, "D2 Hero Name 字体面 = Pragati（原版 2548b731）实得 Face=" + heroLb.Face + " Actual=" + heroLb.ActualFace);
            Ok(heroLb.FontMaterialName == "Pragati-Regular Light Cream", "D2 Hero Name fontMaterial = 原版 `Pragati-Regular Light Cream` 实得 `" + heroLb.FontMaterialName + "`");
            var mat = heroLb.FontMaterialNow;
            if (mat != null)
            {
                Ok(ColorNear(mat.GetColor("_FaceColor"), new Color(0.9921568632125854f, 0.8675870895385742f, 0.7333333492279053f, 1f), 1e-3f), "D2 Hero _FaceColor = (.99216,.86759,.73333,1) 实得 (" + C(mat.GetColor("_FaceColor")) + ")");
                Ok(Near(mat.GetFloat("_FaceDilate"), 0.05f, 1e-4f) && Near(mat.GetFloat("_OutlineWidth"), 0.05f, 1e-4f), "D2 Hero _FaceDilate/.05 · _OutlineWidth/.05 实得 " + mat.GetFloat("_FaceDilate") + " / " + mat.GetFloat("_OutlineWidth"));
                Ok(Near(mat.GetFloat("_GradientScale"), 21f, 1e-3f) && Near(mat.GetFloat("_ScaleRatioB"), 0.8452380895614624f, 1e-4f) && Near(mat.GetFloat("_ScaleRatioC"), 0.8452380895614624f, 1e-4f),
                    "D2 Hero _GradientScale=21 · _ScaleRatioB/C=.8452381 实得 " + mat.GetFloat("_GradientScale") + " / " + mat.GetFloat("_ScaleRatioB") + " / " + mat.GetFloat("_ScaleRatioC"));
                Ok(ColorNear(mat.GetColor("_OutlineColor"), Color.black, 1e-3f), "D2 Hero _OutlineColor=黑");
            }
            Ok(ColorNear(heroLb.color, Color.white, 1e-4f), "D2 Hero 顶点色白（面色由材质）");
            Ok((heroLb.FontStyleNow & FontStyles.Underline) == 0, "D2 Hero Name 无下划线（原版 style0）");
        }
        // 敌方 Hero 同材质
        var foeHeroLb = Lb(eInfo, "Hero Name");
        if (Need(foeHeroLb, null, "D2 敌方 Hero Name"))
        {
            Ok(foeHeroLb.FontMaterialName == "Pragati-Regular Light Cream", "D2 敌方 Hero Name 同 `Pragati-Regular Light Cream` 实得 `" + foeHeroLb.FontMaterialName + "`");
            Ok(ColorNear(foeHeroLb.color, Color.white, 1e-4f), "D2 敌方 Hero 顶点色白");
            var fm = foeHeroLb.FontMaterialNow;
            Ok(fm != null && ReferenceEquals(fm, heroLb != null ? heroLb.FontMaterialNow : null) == false, "D2 两方 Hero 各持私有材质实例（不共享同一份可变实例）");
        }

        // ---- skullCounter：同 Pragati Light Cream，auto max 45 ----
        var skullLb = Lb(pInfo, "skullCounter");
        if (Need(skullLb, null, "D2 我方 skullCounter（OwnSkulls=3）"))
        {
            Ok(skullLb.Text == "x3", "D2 skullCounter 文案 x3 实得「" + skullLb.Text + "」");
            Ok(skullLb.FontMaterialName == "Pragati-Regular Light Cream", "D2 skullCounter fontMaterial = `Pragati-Regular Light Cream` 实得 `" + skullLb.FontMaterialName + "`");
            var mat = skullLb.FontMaterialNow;
            Ok(mat != null && ColorNear(mat.GetColor("_FaceColor"), new Color(0.9921568632125854f, 0.8675870895385742f, 0.7333333492279053f, 1f), 1e-3f)
                  && Near(mat.GetFloat("_FaceDilate"), 0.05f, 1e-4f) && Near(mat.GetFloat("_OutlineWidth"), 0.05f, 1e-4f),
                "D2 skullCounter 面色/膨胀.05/描边.05 同原版 Light Cream");
            Ok(ColorNear(skullLb.color, Color.white, 1e-4f), "D2 skullCounter 顶点色白");
            float maxPx = skullLb.FontSizeToPxNow(skullLb.FontSizeMax, skullLb.ActualFace);
            Ok(Near(maxPx, 45f, 0.08f), "D2 skullCounter auto max = 45px（原版 [18..45]；旧码钳在 30.2）实得 " + maxPx.ToString("F2") + "px");
            float minPx = skullLb.FontSizeToPxNow(skullLb.FontSizeMin, skullLb.ActualFace);
            Ok(Near(minPx, 18f, 0.08f), "D2 skullCounter auto min = 18px 实得 " + minPx.ToString("F2") + "px");
        }

        // ---- Player Name：两方 Asar Cream light outline + Underline ----
        foreach (var side in new[] { new { Info = pInfo, Name = "Player Name", Want = "Test Commander", Tag = "我方" }, new { Info = eInfo, Name = "Player Name", Want = "Bot", Tag = "敌方" } })
        {
            var lb = Lb(side.Info, side.Name);
            if (!Need(lb, null, "D2 " + side.Tag + " Player Name")) continue;
            string tag = "D2 " + side.Tag + " Player Name ";
            Ok(lb.Text == side.Want, tag + "文案 = " + side.Want + " 实得「" + lb.Text + "」");
            Ok(lb.Face == TmpFont.Face.LatinUi && lb.ActualFace == TmpFont.Face.LatinUi, tag + "字体面 = Asar（原版 b80ad157）实得 Face=" + lb.Face + " Actual=" + lb.ActualFace);
            Ok(lb.FontMaterialName == "Asar-Regular Cream light outline", tag + "fontMaterial = `Asar-Regular Cream light outline` 实得 `" + lb.FontMaterialName + "`");
            CheckCreamOutlineMat(lb, tag);
            Ok((lb.FontStyleNow & FontStyles.Underline) != 0, tag + "fontStyle 含 Underline（原版 m_fontStyle=4）实得 " + lb.FontStyleNow);
            Ok(ColorNear(lb.color, Color.white, 1e-4f), tag + "顶点色白");
        }
        Ok(AsarDefaultMaterialClean(), "D2 材质隔离：写 Player/Alliance 的 outline 材质后，共享的 Asar 默认 Atlas 材质仍白/描边0（未被写脏）");

        // ---- Alliance Name：同材质（无下划线）+ VAlign Midline + margin/VAlign/对齐 ----
        foreach (var side in new[] { new { Info = pInfo, Want = m.PlayerClan, Tag = "我方", Mine = true }, new { Info = eInfo, Want = m.EnemyClan, Tag = "敌方", Mine = false } })
        {
            var lb = Lb(side.Info, "Alliance Name");
            if (!Need(lb, null, "D2 " + side.Tag + " Alliance Name")) continue;
            string tag = "D2 " + side.Tag + " Alliance Name ";
            Ok(lb.Text == side.Want, tag + "文案 = " + side.Want + " 实得「" + lb.Text + "」");
            Ok(lb.Face == TmpFont.Face.LatinUi && lb.ActualFace == TmpFont.Face.LatinUi, tag + "字体面 = Asar 实得 Face=" + lb.Face + " Actual=" + lb.ActualFace);
            Ok(lb.FontMaterialName == "Asar-Regular Cream light outline", tag + "fontMaterial = `Asar-Regular Cream light outline` 实得 `" + lb.FontMaterialName + "`");
            CheckCreamOutlineMat(lb, tag);
            Ok((lb.FontStyleNow & FontStyles.Underline) == 0, tag + "无下划线（原版 Alliance style0）实得 " + lb.FontStyleNow);
            Ok(ColorNear(lb.color, Color.white, 1e-4f), tag + "顶点色白");
            Ok(lb.VAlignTier == Label.VAlign.Midline, tag + "VAlign = Midline（原版 m_VerticalAlignment=4096 Geometry 的枚举别名）实得 " + lb.VAlignTier);
            var mg = lb.MarginPx;
            if (side.Mine)
            {
                Ok(Near(mg.x, -89.21039f, 0.01f) && Near(mg.y, 0f, 1e-3f) && Near(mg.z, 0f, 1e-3f) && Near(mg.w, 0f, 1e-3f),
                    "D2 我方 Alliance margin=(x " + mg.x.ToString("F5") + ", y " + mg.y.ToString("F3") + ", z " + mg.z.ToString("F3") + ", w " + mg.w.ToString("F3") + ") · 原版 x=−89.21039");
                float x1, y1, x2, y2;
                bool okRect = SelfCheckTextMetrics.RenderedRect(lb.transform, out x1, out y1, out x2, out y2);
                float wantRight = RowLeft + OwnClanRightInRow;
                Ok(okRect && x2 > 0f && x2 < 3000f, "D2 我方 Alliance 渲出矩形量得到 " + (okRect ? "(" + x1.ToString("F2") + "→" + x2.ToString("F2") + ")" : "失败"));
                if (okRect)
                {
                    Ok(Mathf.Abs(x2 - wantRight) <= 1.2f, "D2 我方 Alliance 实际右缘 x=" + x2.ToString("F2") + " ≈ 框右沿 " + wantRight.ToString("F2") + "（容差1.2；旧无补偿会因 Label margin 位移落到 ≈" + (wantRight - 44.6052f).ToString("F2") + "）");
                    Ok((x2 - x1) > 250.5f, "D2 我方 Alliance 长名渲出宽 " + (x2 - x1).ToString("F2") + "px > 250（负左 margin.x 把可用宽扩到 339.21039；旧码限在 250）");
                }
            }
            else
            {
                Ok(Near(mg.x, 0f, 1e-4f) && Near(mg.y, 0f, 1e-4f) && Near(mg.z, 0f, 1e-4f) && Near(mg.w, 0f, 1e-4f), "D2 敌方 Alliance margin 全 0（原版 prefab margin0）实得 (" + C4(mg) + ")");
                float x1, y1, x2, y2;
                bool okRect = SelfCheckTextMetrics.RenderedRect(lb.transform, out x1, out y1, out x2, out y2);
                float wantLeft = RowLeft + FoeClanLeftInRow;
                Ok(okRect && Mathf.Abs(x1 - wantLeft) <= 1.2f, "D2 敌方 Alliance 左对齐实际左缘 x=" + (okRect ? x1.ToString("F2") : "量不到") + " ≈ 框左沿 " + wantLeft.ToString("F2"));
            }
        }

        // ---- Mode：Pragati 默认 Atlas 白 + 左对齐 + VAlign Top + wrap ----
        var modeLb = Lb(row, "Mode");
        if (Need(modeLb, null, "D2 Mode"))
        {
            Ok(modeLb.Text == "Skirmish mode", "D2 Mode 文案保留「" + modeLb.Text + "」");
            Ok(modeLb.Face == TmpFont.Face.LatinCardBody && modeLb.ActualFace == TmpFont.Face.LatinCardBody, "D2 Mode 字体面 = Pragati 实得 Face=" + modeLb.Face + " Actual=" + modeLb.ActualFace);
            Ok(modeLb.FontMaterialName == "Pragati-Regular Atlas Material", "D2 Mode fontMaterial = 原版 `Pragati-Regular Atlas Material`（白）实得 `" + modeLb.FontMaterialName + "`");
            var mat = modeLb.FontMaterialNow;
            Ok(mat != null && ColorNear(mat.GetColor("_FaceColor"), Color.white, 1e-4f) && Near(mat.GetFloat("_FaceDilate"), 0f, 1e-4f) && Near(mat.GetFloat("_OutlineWidth"), 0f, 1e-4f),
                "D2 Mode 面色白/膨胀0/描边0（原版 Atlas 材质）");
            Ok(modeLb.VAlignTier == Label.VAlign.Top, "D2 Mode VAlignTier = Top（原版 m_VerticalAlignment=256；旧码 Middle）实得 " + modeLb.VAlignTier);
            Ok(modeLb.Wrapping && modeLb.WrappingMode == 1, "D2 Mode 折行模式 = Normal(1)（原版 m_TextWrappingMode=1）实得 mode " + modeLb.WrappingMode);
            Ok(modeLb.AlignmentForTest == (int)TextAlignmentOptions.Left, "D2 Mode 水平对齐 = Left（原版 H=1）实得 " + modeLb.AlignmentForTest + "（TextAlignmentOptions.Left=" + (int)TextAlignmentOptions.Left + "）");
            float maxPx = modeLb.FontSizeToPxNow(modeLb.FontSizeMax, modeLb.ActualFace);
            float minPx = modeLb.FontSizeToPxNow(modeLb.FontSizeMin, modeLb.ActualFace);
            Ok(Near(maxPx, 40f, 0.08f) && Near(minPx, 20f, 0.08f), "D2 Mode auto [20..40]px 实得 [" + minPx.ToString("F2") + ".." + maxPx.ToString("F2") + "]");
        }

        // ---- Score：Pragati 白 + auto max 50 两侧 ----
        foreach (var side in new[] { new { Info = pInfo, Want = m.OwnScore, Tag = "我方", Px = 46.25f }, new { Info = eInfo, Want = m.EnemyScore, Tag = "敌方", Px = 35.85f } })
        {
            var lb = Lb(side.Info, "Score");
            if (!Need(lb, null, "D2 " + side.Tag + " Score")) continue;
            string tag = "D2 " + side.Tag + " Score ";
            Ok(lb.Text == side.Want, tag + "文本仍为记录值「" + side.Want + "」实得「" + lb.Text + "」（合成夹具的显示串，不是自造分数）");
            Ok(lb.FontMaterialName == "Pragati-Regular Atlas Material", tag + "fontMaterial = `Pragati-Regular Atlas Material` 白 实得 `" + lb.FontMaterialName + "`");
            var mat = lb.FontMaterialNow;
            Ok(mat != null && ColorNear(mat.GetColor("_FaceColor"), Color.white, 1e-4f), tag + "面色白（原版材质）");
            float maxPx = lb.FontSizeToPxNow(lb.FontSizeMax, lb.ActualFace);
            float minPx = lb.FontSizeToPxNow(lb.FontSizeMin, lb.ActualFace);
            Ok(Near(maxPx, 50f, 0.08f), tag + "auto max = 50px（原版 [12..50]；我方当前46.25/敌方当前35.85 只是初始字号）实得 " + maxPx.ToString("F2") + "px");
            Ok(Near(minPx, 12f, 0.08f), tag + "auto min = 12px 实得 " + minPx.ToString("F2") + "px");
        }
        Ok(Near(OwnClanRightInRow, 559.96775f, 0.01f) && Near(FoeClanLeftInRow, 887.96775f, 0.01f), "D2 公式自查：行内我方框 309.97..559.97 / 敌方框 887.97..1225.97（取证 §C.2）");
    }

    static bool AsarDefaultMaterialClean()
    {
        // 仅作共享资产未被写脏的轻量探针：Asar 默认 Atlas 仍白、无描边（若某处误写共享材质会红）。
        var a = TmpFont.FaceAsset(TmpFont.Face.LatinUi);
        if (a == null || a.material == null) return false;
        var w = a.material.GetColor("_FaceColor");
        return ColorNear(w, Color.white, 1e-4f) && Mathf.Abs(a.material.GetFloat("_OutlineWidth")) < 1e-5f;
    }

    static void CheckCreamOutlineMat(Label lb, string tag)
    {
        var mat = lb.FontMaterialNow;
        if (mat == null) { Ok(false, tag + "FontMaterialNow=null"); return; }
        var fc = mat.GetColor("_FaceColor");
        Ok(ColorNear(fc, new Color(1f, 0.8472398519515991f, 0.7405660152435303f, 1f), 1e-3f), tag + "_FaceColor=(1,.84724,.74057,1) 实得 (" + C(fc) + ")");
        Ok(Near(mat.GetFloat("_FaceDilate"), 0.15000000596046448f, 1e-4f), tag + "_FaceDilate=.15 实得 " + mat.GetFloat("_FaceDilate").ToString("F4"));
        Ok(Near(mat.GetFloat("_OutlineWidth"), 0.20000000298023224f, 1e-4f), tag + "_OutlineWidth=.20 实得 " + mat.GetFloat("_OutlineWidth").ToString("F4"));
        Ok(ColorNear(mat.GetColor("_OutlineColor"), Color.black, 1e-3f), tag + "_OutlineColor=黑");
        Ok(Near(mat.GetFloat("_GradientScale"), 6f, 1e-4f), tag + "_GradientScale=6 实得 " + mat.GetFloat("_GradientScale"));
        Ok(Near(mat.GetFloat("_ScaleRatioB"), 0.6458333134651184f, 1e-4f) && Near(mat.GetFloat("_ScaleRatioC"), 0.6458333134651184f, 1e-4f),
            tag + "_ScaleRatioB/C=.6458333（原版 cream light outline）实得 " + mat.GetFloat("_ScaleRatioB") + " / " + mat.GetFloat("_ScaleRatioC"));
    }

    // ============================================================ D3 Score Icon 显隐正反例
    static void SectionBadge(BattleLogTab tab)
    {
        Debug.Log(P + "--- D3 · Score Icon (1)（原版 armyImage）显隐：普通记录隐藏 / 现代排位快照正控 / 卡不可解析仍隐藏 ---");
        // 反例（真实记录形状）：默认快照 false —— 即使 Army 已按督军名解析出来（10/20），也不画。
        var row0 = Feed(tab, Fixture(BattleLogData.Outcome.Victory), "D3 ");
        if (row0 != null)
        {
            var p0 = Child(row0, "Player Info"); var e0 = Child(row0, "Enemy Info");
            Ok(Child(p0, "Score Icon (1)") == null, "D3-1 普通记录（快照 false）我方不建 `Score Icon (1)`（旧码每边无条件画 UM 徽）");
            Ok(Child(e0, "Score Icon (1)") == null, "D3-2 普通记录（快照 false）敌方不建 `Score Icon (1)`（旧码画 Orks 徽）");
            Ok(Child(p0, "Score Icon") != null && Child(e0, "Score Icon") != null, "D3-3 `Score Icon`（rank 图标 ratingImage）两边仍在——原版从不 SetActive(false)");
            var rq = Quad(Child(p0, "Score Icon"));
            Ok(rq != null && rq.Texture != null && rq.Texture.name == "40k_UI_icon_ranked_Skirmish", "D3-4 `Score Icon` 仍是出厂 `40k_UI_icon_ranked_Skirmish`（无 LiveOps RankingIcon 资产时不换图）实得 " + (rq != null && rq.Texture != null ? rq.Texture.name : "null"));
            Ok(BattleLogData.ResolveArmy("Uriel Ventris") == 10 && BattleLogData.ResolveArmy("Ghazghkull Thraka") == 20, "D3-5 前提：卡可解析（Uriel=Ultramarines 10 / Ghazghkull=Goff 20）——隐藏不是因卡认不出");
        }
        // 正控：写记录时按原版规则确认成立 → 快照 true（夹具强制），卡可解析 → 画真实阵营图。
        var pos = Fixture(BattleLogData.Outcome.Victory);
        pos.OwnModernRankArmyGlyph = true; pos.EnemyModernRankArmyGlyph = true;
        var row1 = Feed(tab, pos, "D3 ");
        if (row1 != null)
        {
            var p1 = Child(row1, "Player Info"); var e1 = Child(row1, "Enemy Info");
            var ownQ = Quad(Child(p1, "Score Icon (1)"));
            var foeQ = Quad(Child(e1, "Score Icon (1)"));
            Ok(ownQ != null && ownQ.Texture != null && ownQ.Texture.name == "40k_DeckSelection_icon_FactionUM",
                "D3-6 正控（快照 true）我方 `Score Icon (1)` = Ultramarines 徽（期望原版 sprite 名 `40k_DeckSelection_icon_FactionUM`）实得 " + (ownQ != null && ownQ.Texture != null ? ownQ.Texture.name : "null"));
            Ok(foeQ != null && foeQ.Texture != null && foeQ.Texture.name == "40k_DeckSelection_icon_FactionOrks",
                "D3-7 正控（快照 true）敌方 `Score Icon (1)` = Goff(Orks) 徽（期望 `40k_DeckSelection_icon_FactionOrks`，两侧不同图）实得 " + (foeQ != null && foeQ.Texture != null ? foeQ.Texture.name : "null"));
        }
        // 反例：快照 true 但该边督军卡解析不到（Army=0）⇒ 原版 flag2 不置 true ⇒ 隐藏，⛔ 不出厂图顶。
        var bad = Fixture(BattleLogData.Outcome.Victory);
        bad.OwnHeroName = "Nonexistent Warlord Zed";
        bad.OwnModernRankArmyGlyph = true; bad.EnemyModernRankArmyGlyph = true;
        var row2 = Feed(tab, bad, "D3 ");
        if (row2 != null)
        {
            var p2 = Child(row2, "Player Info"); var e2 = Child(row2, "Enemy Info");
            Ok(BattleLogData.ResolveArmy("Nonexistent Warlord Zed") == 0, "D3-8 前提：夹具督军名反解为 0（卡不可解析）");
            Ok(Child(p2, "Score Icon (1)") == null, "D3-9 快照 true 但卡不可解析 ⇒ 我方仍隐藏（原版 op_Implicit(heroCard)==false 不置 flag2；旧码兜底画 Sororitas ⇒ 红）");
            Ok(Quad(Child(e2, "Score Icon (1)")) != null && Quad(Child(e2, "Score Icon (1)")).Texture.name == "40k_DeckSelection_icon_FactionOrks", "D3-10 同一条记录敌方卡可解析 ⇒ 敌方照常显示（逐边独立）");
        }
    }

    // ============================================================ D4 Score 真实数据缺口反例
    static void SectionScoreGap(BattleLogTab tab)
    {
        Debug.Log(P + "--- D4 · Score 文本缺口：真实记录 OwnScore/EnemyScore=\"\" ⇒ 空，不伪造数字 ---");
        var m = Fixture(BattleLogData.Outcome.Defeat);
        m.OwnScore = ""; m.EnemyScore = "";                      // = BattleDriver.RecordBattleLog 的写法（:32809）
        var row = Feed(tab, m, "D4 ");
        if (row == null) return;
        var own = Lb(Child(row, "Player Info"), "Score");
        var foe = Lb(Child(row, "Enemy Info"), "Score");
        Ok(own != null && own.Text == "", "D4-1 OwnScore=\"\" ⇒ 我方 Score 文本为空（实得「" + (own != null ? own.Text : "<null>") + "」；⛔ 未自造 \"1 (+0)\"/\"1 (+0)\" 之类假分）");
        Ok(foe != null && foe.Text == "", "D4-2 EnemyScore=\"\" ⇒ 敌方 Score 文本为空（实得「" + (foe != null ? foe.Text : "<null>") + "」）");
        Ok(own != null && own.FontMaterialNow != null, "D4-3 空串标签仍拿到 Pragati 白材质（缺的是数据，不是样式挂了）");
    }

    // ============================================================ 夹具
    static BattleLogData.Match Fixture(BattleLogData.Outcome oc)
    {
        return new BattleLogData.Match
        {
            Result = oc,
            OwnHeroName = "Uriel Ventris", EnemyHeroName = "Ghazghkull Thraka",
            OwnName = "Test Commander", EnemyName = "Bot",
            PlayerClan = "VN No 1!!", EnemyClan = "Adeptus Astartes",
            OwnSkulls = 3, EnemySkulls = 0,
            OwnScore = "987 (+12)", EnemyScore = "Gold IV",
            Mode = "Skirmish mode",
            ReplayFile = "__d4_bl446_probe__.json",
            Pinned = false,
        };
    }

    static Transform Feed(BattleLogTab tab, BattleLogData.Match m, string tag)
    {
        BattleLogData.ResetForTest();
        BattleLogData.Add(m);
        if (tab.RowsScroll != null) tab.RowsScroll.SetOffset(0f);
        tab.RefreshRows();
        if (tab.BuiltRows != 1) { Ok(false, tag + "夹具应建出 1 行，实得 " + tab.BuiltRows); return null; }
        var row = FindDeep(tab.transform, "Match Log");
        if (row == null) Ok(false, tag + "找不到 `Match Log` 行节点");
        return row;
    }

    // ============================================================ 小工具
    static Transform Child(Transform p, string name)
    {
        if (p == null) return null;
        for (int i = 0; i < p.childCount; i++) { var c = p.GetChild(i); if (c != null && c.name == name) return c; }
        return null;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindDeep(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static Label Lb(Transform parent, string childName)
    {
        var t = Child(parent, childName);
        return t != null ? t.GetComponent<Label>() : null;
    }

    static ImageQuad Quad(Transform t)
    {
        if (t == null) return null;
        var qs = t.GetComponentsInChildren<ImageQuad>(true);
        return qs != null && qs.Length > 0 ? qs[0] : null;
    }

    static bool Need(Label lb, Transform _, string what)
    {
        if (lb != null) return true;
        Ok(false, what + "：Label 不在/取不到");
        return false;
    }

    static bool Near(float a, float b, float tol) { return Mathf.Abs(a - b) <= tol; }

    static bool ColorNear(Color a, Color b, float tol)
    {
        return Mathf.Abs(a.r - b.r) <= tol && Mathf.Abs(a.g - b.g) <= tol && Mathf.Abs(a.b - b.b) <= tol && Mathf.Abs(a.a - b.a) <= tol;
    }

    static string C(Color c) { return c.r.ToString("F5") + "," + c.g.ToString("F5") + "," + c.b.ToString("F5") + "," + c.a.ToString("F3"); }
    static string C4(Vector4 v) { return v.x.ToString("F4") + "," + v.y.ToString("F4") + "," + v.z.ToString("F4") + "," + v.w.ToString("F4"); }

    static void Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "OK   " + msg); }
        else { Fail++; Debug.LogError(P + "FAIL " + msg); }
    }
}
