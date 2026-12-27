// D4ProfileFixes_Assert.cs — 会话445 施工子代理：SHELL-D4-011 / SHELL-D4-007 / SHELL-D4-012 的断言宿主。
//
// 挂法：`Editor/MainMenuScene.cs` 的 `RunCore` 里紧跟 `ProfileRankAssertE10.Run()` 两行之后（同一行追加，零行数变化）：
//     D4ProfileFixes_Assert.Run(); _sink.Pass += D4ProfileFixes_Assert.Pass; _sink.Fail += D4ProfileFixes_Assert.Fail;
//
// 覆盖：
//   A  SHELL-D4-011 排名卡运行期 VLG（纯公式两分支 + 不同 ContentH；真实节点：默认传奇支 / 临时改演示段位号4 的非传奇支）。
//      期望值全部来自 `取证/会话440/D4_p2/原版P2静态取证.md` §A.3（原版 prefab + uGUI 公式），⛔ 不读 `ProfileRankLayout` 的字段当期望。
//   B  SHELL-D4-007 部分拥有夹具：头像锁格（非 TMP 全换原版 `Everguild/UI/Greyscale`、_GreyScale=1、TMP不灰、无锁图标、仍可预览/装备被拒、
//      第三态 `PlayerProfile/Unavailable` 禁用；解锁格/大图还原原色）；头衔锁格（`40K_general_icon_lock` 仅未解锁且非当前可见；板/字不灰；
//      第三态禁用；解锁可装备）。夹具只改静态探针与下标，`finally` 必还原并 `Setup()` 重建回离线全解锁默认树。
//   C  SHELL-D4-012 战将精通空表：🔶 克制降级不崩、不出伪造 UM47/胜利：1（原版空表 NRE 无空态 UI；本断言只锁复刻的安全降级口径）。
//   D  🆕 会话446 → `D4BattleLogType_Assert.Run()`：SHELL-D4-010 逐材质字效 / SHELL-D4-013 战斗记录行余项（独立文件，合计并入本宿主）。
// 不改玩家真档：批处理本就不写盘；只临时改内存字段并还原。
using System.Collections.Generic;
using CardPresentation;
using UnityEngine;

public static class D4ProfileFixes_Assert
{
    const string P = "[D4-FIX445] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "--- A · SHELL-D4-011 排名卡运行期 VLG（纯公式 + 真实节点两分支）---");
        SectionRankFormula();

        var pp = PlayerProfileWindow.LastOpened;
        if (pp == null) pp = MainMenuRuntime.OpenProfile();
        var prof = pp != null ? pp.Page(WindowTabType.ProfileInfo) as ProfileTab : null;
        var avatar = pp != null ? pp.Page(WindowTabType.ProfileAvatar) as AvatarTab : null;
        var title = pp != null ? pp.Page(WindowTabType.ProfileTitle) as TitleTab : null;
        if (prof == null || avatar == null || title == null)
        {
            Ok(false, "前提：档案窗/Profile/Avatar/Title 页拿不到（prof=" + (prof != null) + " avatar=" + (avatar != null)
                      + " title=" + (title != null) + "）⇒ 后两段验不了（⛔ 不静默跳过）");
        }
        else
        {
            try { SectionRankActualDefault(prof); }
            catch (System.Exception e) { Ok(false, "A(默认传奇支) 抛出异常：" + e.GetType().Name + " " + e.Message); }
            try { SectionRankActualNonLegendary(prof); }
            catch (System.Exception e) { Ok(false, "A(非传奇支夹具) 抛出异常：" + e.GetType().Name + " " + e.Message); }
            // 🆕 会话450（账号域收口 · 用户口径「排位暂时都定为传奇，留口子以后接真实」）：统一段位来源 hook 断言。
            try { SectionRankProviderHook(pp, prof); }
            catch (System.Exception e) { Ok(false, "A2(PlayerRankDisplay hook) 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }

            Debug.Log(P + "--- B · SHELL-D4-007 头像/头衔 锁态 + 第三态（部分拥有夹具）---");
            try { SectionAvatarPartialOwnership(prof, avatar); }
            catch (System.Exception e) { Ok(false, "B(头像夹具) 抛出异常：" + e.GetType().Name + " " + e.Message); }
            try { SectionTitlePartialOwnership(prof, title); }
            catch (System.Exception e) { Ok(false, "B(头衔夹具) 抛出异常：" + e.GetType().Name + " " + e.Message); }
        }

        Debug.Log(P + "--- C · SHELL-D4-012 战将精通空表 🔶 克制降级 ---");
        SectionWarlordEmpty();

        // 🆕 会话450（账号域收口）：成就里程碑 Toast 写口补齐（AtLeast / Set 与累加口一致；播种不误弹）。
        Debug.Log(P + "--- F · 成就里程碑 Toast：SetAchievementValueAtLeast / SetAchievementValue / AddAchievementValue / 播种静默 ---");
        try { SectionAchievementWriteToast(); }
        catch (System.Exception e) { Ok(false, "F(成就 Toast 写口) 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }

        // 🆕 会话446（施工子代理 · SHELL-D4-010 字效 + SHELL-D4-013 战斗记录余项）：独立断言文件，计入本宿主合计。
        //   它自己会临时切到 Battle Log 页、喂完夹具后清掉并切回原页签/放回原记录表。
        Debug.Log(P + "--- D · SHELL-D4-010/013 战斗记录行：逐材质字效 + 阵营徽显隐 + 下划线/margin/对齐/字号上限 ---");
        try
        {
            D4BattleLogType_Assert.Run();
            Pass += D4BattleLogType_Assert.Pass; Fail += D4BattleLogType_Assert.Fail;
        }
        catch (System.Exception e) { Ok(false, "D(战斗记录行) 宿主抛出异常：" + e.GetType().Name + " " + e.Message); }

        // 🆕 会话447（账户界面域 D4 补全）：改名窗交互→状态→落盘、成就积分条重写、Pin 兜底行落盘往返。独立文件，合计并入本宿主。
        Debug.Log(P + "--- E · 会话447 ProfileDomain：改名窗操作/落盘 + 成就积分条重写 + Pin 兜底行持久化 ---");
        try
        {
            ProfileDomain_Assert.Run();
            Pass += ProfileDomain_Assert.Pass; Fail += ProfileDomain_Assert.Fail;
        }
        catch (System.Exception e) { Ok(false, "E(ProfileDomain) 宿主抛出异常：" + e.GetType().Name + " " + e.Message); }

        Debug.Log(P + "=== D4ProfileFixes 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    // ============================================================ A · 纯公式（原版取值表）
    static void SectionRankFormula()
    {
        // ---- Current：Σmin178.3253 Σpref1322.94 t=.27184 → H278.366；scale1.25 → 347.958 中心(562.041,597.088) ----
        var c = ProfileRankLayout.ComputeCurrent(false);
        Near(c.SumMin, 178.3253f, 0.002f, "A-公式 Current Σmin = 178.3253（48+60+10+0+60.3253）");
        Near(c.SumPref, 1322.94f, 0.002f, "A-公式 Current Σpref = 1322.94（48.94+60+10+1024+180）");
        Near(c.T, 0.27184f, 0.00005f, "A-公式 Current t = (489.4792−178.3253)/(1322.94−178.3253) = .27184");
        Near(c.TitleH, 48.2555f, 0.003f, "A-公式 Current Title 高 Lerp(48,48.94,t) = 48.256（旧作者态 48.0）");
        Near(c.DivTop, 457.9055f, 0.003f, "A-公式 Current DivisionImage 运行顶 = 339.65+48.2555+60+10 = 457.906");
        Near(c.DivH, 278.3658f, 0.003f, "A-公式 Current DivisionImage 运行高 = Lerp(0,1024,t) = 278.366（旧画 306.186）");
        Near(c.DrawnSide, 347.958f, 0.003f, "A-公式 Current 实绘方图 = 278.3658×1.25 = 347.958");
        Near(c.DivCenterX, 562.041f, 0.003f, "A-公式 Current 徽章中心 x = Content 中线 562.041");
        Near(c.DivCenterY, 597.088f, 0.003f, "A-公式 Current 徽章中心 y = 457.906+278.366/2 = 597.088（旧顶457.65 中心偏下）");
        Near(c.DrawnLeft, 388.062f, 0.004f, "A-公式 Current 徽章左缘 = 562.041−173.979 = 388.062");
        Near(c.DrawnRight, 736.020f, 0.004f, "A-公式 Current 徽章右缘 = 736.020");
        Near(c.DrawnTop, 423.109f, 0.004f, "A-公式 Current 徽章上缘 = 597.088−173.979 = 423.109");
        Near(c.DrawnBottom, 771.067f, 0.004f, "A-公式 Current 徽章下缘 = 771.067");
        Near(c.FooterTop, 736.271f, 0.003f, "A-公式 Current footer 运行顶 = 736.271（旧 763.83 低 27.56）");
        Near(c.FooterH, 92.858f, 0.003f, "A-公式 Current footer 运行高 = Lerp(60.3253,180,t) = 92.858（旧180 底越卡底86.61）");
        Near(c.FooterTop + c.FooterH, 829.129f, 0.003f, "A-公式 Current footer 底 = 829.129 = Content 底（不再越卡底）");
        Ok(c.MainRatingOn && c.SealsOn && !c.GlobalRatingOn, "A-分支 非传奇 Current：MainRating ON · 封印 ON · Global Rating OFF");

        // ---- Highest 非传奇：t=.23151 → H237.067 → 284.480 中心(955.831,559.556) ----
        var hn = ProfileRankLayout.ComputeHighest(false);
        Near(hn.SumMin, 186.5908f, 0.002f, "A-公式 Highest非传奇 Σmin = 186.5908");
        Near(hn.SumPref, 1394.4f, 0.002f, "A-公式 Highest Σpref = 1394.4");
        Near(hn.T, 0.23151f, 0.00005f, "A-公式 Highest非传奇 t = .23151");
        Near(hn.DivTop, 441.0227f, 0.003f, "A-公式 Highest非传奇 DivisionImage 顶 = 340.49+48.2176+52.3151 = 441.023");
        Near(hn.DivH, 237.067f, 0.003f, "A-公式 Highest非传奇 DivisionImage 高 = Lerp(0,1024,t) = 237.067");
        Near(hn.DrawnSide, 284.480f, 0.003f, "A-公式 Highest非传奇 实绘方图 = 237.067×1.2 = 284.480");
        Near(hn.DivCenterX, 955.831f, 0.004f, "A-公式 Highest 徽章中心 x = 955.831");
        Near(hn.DivCenterY, 559.556f, 0.004f, "A-公式 Highest非传奇 徽章中心 y = 559.556");
        Near(hn.DrawnTop, 417.316f, 0.004f, "A-公式 Highest非传奇 徽章上缘 = 417.316");
        Near(hn.DrawnBottom, 701.796f, 0.004f, "A-公式 Highest非传奇 徽章下缘 = 701.796");
        Near(hn.FooterTop, 678.090f, 0.003f, "A-公式 Highest非传奇 footer 顶 = 678.090（空内容）");
        Near(hn.FooterH, 32.620f, 0.003f, "A-公式 Highest非传奇 footer 运行高 = 32.620");
        Near(hn.LegendTitleTop, 710.710f, 0.003f, "A-公式 Highest非传奇 legendary title 顶 = 710.710（旧 590.33）");
        Near(hn.LegendTitleH, 30.986f, 0.003f, "A-公式 Highest非传奇 legendary title 高 = 30.986");
        Near(hn.LegendTitleTop + hn.LegendTitleH, 741.696f, 0.003f, "A-公式 Highest非传奇 legendary title 底 = 741.696");
        Near(hn.CounterTop, 741.696f, 0.003f, "A-公式 Highest非传奇 Counter 顶 = 741.696（紧贴 title 底）");
        Near(hn.CounterH, 42.706f, 0.003f, "A-公式 Highest非传奇 Counter 运行高 = Lerp(36.2908,64,t) = 42.706（旧159.812）");
        Near(hn.CounterTop + hn.CounterH, 784.402f, 0.003f, "A-公式 Highest非传奇 Counter 底 = 784.402");
        Near(hn.CounterRatingTop, 744.904f, 0.003f, "A-公式 Highest非传奇 Counter/Rating Text 顶 = 741.696+(42.706−36.2908)/2 = 744.904（受 Counter HLG 居中）");
        Near(hn.CounterRatingTop + hn.CounterRatingH, 781.194f, 0.003f, "A-公式 Highest非传奇 Rating Text 底 = 781.194");
        Ok(!hn.MainRatingOn && !hn.SealsOn && !hn.GlobalRatingOn, "A-分支 非传奇 Highest：MainRating OFF · 封印 OFF · Global Rating OFF（不再多画白破折号）");
        // 实跑订正：原断言用 −9f 边界过紧 —— 701.7967 与 710.7099 的真实间隙是 8.9132px（取证文字「约9px」），满足<但浮点差 0.087。
        // 不放水到「不重叠就算」：仍要求正向间隙 ≥8px（旧实绘底707.26 > 字顶590.33 = 重叠116.93px）。
        Ok(hn.DrawnBottom < hn.LegendTitleTop - 8f && hn.LegendTitleTop - hn.DrawnBottom >= 8f,
            "A-几何 Highest非传奇：徽章实绘底 " + F3(hn.DrawnBottom) + " < 「传奇点数」顶 " + F3(hn.LegendTitleTop) + " − 8px（实测间隙 "
            + F3(hn.LegendTitleTop - hn.DrawnBottom) + "px；旧 707.26 包住 590.33 叠116.93px 已不存在）");

        // ---- Highest 传奇：t=.20307 → H207.947 → 249.536 中心(955.831,544.685) ----
        var hl = ProfileRankLayout.ComputeHighest(true);
        Near(hl.SumMin, 229.6908f, 0.002f, "A-公式 Highest传奇 Σmin = 229.6908（footer min 43.1）");
        Near(hl.T, 0.20307f, 0.00005f, "A-公式 Highest传奇 t = .20307");
        Near(hl.DivH, 207.947f, 0.003f, "A-公式 Highest传奇 DivisionImage 高 = 207.947");
        Near(hl.DrawnSide, 249.536f, 0.003f, "A-公式 Highest传奇 实绘方图 = 207.947×1.2 = 249.536");
        Near(hl.DivCenterY, 544.685f, 0.004f, "A-公式 Highest传奇 徽章中心 y = 544.685");
        Near(hl.DrawnTop, 419.917f, 0.004f, "A-公式 Highest传奇 徽章上缘 = 419.917");
        Near(hl.DrawnBottom, 669.453f, 0.004f, "A-公式 Highest传奇 徽章下缘 = 669.453");
        Near(hl.FooterTop, 648.658f, 0.003f, "A-公式 Highest传奇 footer 顶 = 648.658");
        Near(hl.FooterH, 62.961f, 0.003f, "A-公式 Highest传奇 footer 运行高 = Lerp(43.1,140.9,t) = 62.961");
        Near(hl.FooterTop + hl.FooterH, 711.619f, 0.003f, "A-公式 Highest传奇 footer 底 = 711.619");
        Near(hl.MainRatingTop, 658.589f, 0.003f, "A-公式 Highest传奇 MainRating 顶 = footerMiddleCenter 居中：648.658+(62.961−43.1)/2 = 658.589");
        Near(hl.LegendTitleTop, 711.619f, 0.003f, "A-公式 Highest传奇 legendary title 顶 = 711.619");
        Near(hl.LegendTitleH, 30.865f, 0.003f, "A-公式 Highest传奇 legendary title 高 = 30.865");
        Near(hl.CounterTop, 742.484f, 0.003f, "A-公式 Highest传奇 Counter 顶 = 742.484");
        Near(hl.CounterH, 41.918f, 0.003f, "A-公式 Highest传奇 Counter 高 = 41.918");
        Near(hl.CounterRatingTop, 745.298f, 0.003f, "A-公式 Highest传奇 Rating Text 高内居中 = 742.484+(41.918−36.2908)/2 = 745.298");
        Near(hl.GlobalTop, 662.939f, 0.004f, "A-公式 Highest传奇 Global Rating 顶 = 658.589+4.35 = 662.939");
        Ok(hl.MainRatingOn && !hl.SealsOn && hl.GlobalRatingOn, "A-分支 传奇 Highest：MainRating ON · Global Rating ON · 封印 OFF");
        Ok(hl.DrawnBottom < hl.LegendTitleTop - 40f, "A-几何 Highest传奇：徽章底 669.453 与「传奇点数」顶 711.619 间隙 42.17px（实拍可读间隙）");

        // ---- 不同 ContentH：验证 Lerp 端点 + flexible 余量（原版 Counter flex=1）----
        var cMax = ProfileRankLayout.ComputeCurrent(false, 1322.94f);
        Near(cMax.T, 1f, 1e-5f, "A-公式 Current H=Σpref(1322.94) ⇒ t=1");
        Near(cMax.TitleH, 48.94f, 0.002f, "A-公式 Current t=1 ⇒ Title 取 pref 48.94");
        Near(cMax.DivH, 1024f, 0.002f, "A-公式 Current t=1 ⇒ DivisionImage pref 1024");
        Near(cMax.DrawnSide, 488.652f, 0.004f, "A-公式 Current H=1024>槽宽390.9218 ⇒ 内接方图=槽宽×1.25=488.652（preserveAspect 上限）");
        Near(cMax.FooterH, 180f, 0.002f, "A-公式 Current t=1 ⇒ footer 取 pref 180");
        var hBig = ProfileRankLayout.ComputeHighest(true, 1404.4f);
        Near(hBig.CounterH, 74f, 0.002f, "A-公式 Highest H=Σpref+10 ⇒ Counter(flex=1) 吃满余量：64+10=74");
        Near(hBig.FooterH, 140.9f, 0.002f, "A-公式 Highest H>Σpref ⇒ 无 flex 的 footer 停在 pref 140.9");
        Near(hBig.SpacingTop + hBig.SpacingH, 340.49f + 1404.4f, 0.01f, "A-公式 Highest 末尾 spacing 底 = ContentTop+ContentH（整列被填满）");
        var hMin = ProfileRankLayout.ComputeHighest(false, 186.5908f);
        Near(hMin.T, 0f, 1e-5f, "A-公式 Highest H=Σmin(186.5908) ⇒ t=0");
        Near(hMin.DivH, 0f, 0.002f, "A-公式 Highest t=0 ⇒ DivisionImage 高0（无可画）");
        Near(hMin.TitleH, 48f, 0.002f, "A-公式 Highest t=0 ⇒ Title 取 min 48");
        Near(hMin.FooterH, 0f, 0.002f, "A-公式 Highest非传奇 t=0 ⇒ footer 取 min 0");
    }

    // ============================================================ A · 真实节点（默认 = 传奇支）
    static void SectionRankActualDefault(ProfileTab prof)
    {
        ProfileTab.RankDivisionOverrideForTest = null;
        prof.Setup();   // 默认来源 PlayerRankDisplay（恒传奇 7 / 07-Legend）重建成原版传奇支真实节点
        Ok(PlayerRankDisplay.IsUsingDefault && PlayerRankDisplay.Current == 7
           && prof.RankDivisionUsed == PlayerRankDisplay.Current && prof.CurrentRankLayout.IsLegendary && prof.HighestRankLayout.IsLegendary,
            "A-节点 生产默认 PlayerRankDisplay.Current=" + PlayerRankDisplay.Current + "（IsUsingDefault=" + PlayerRankDisplay.IsUsingDefault
            + "）⇒ Profile BuildRanking 实际用 " + prof.RankDivisionUsed + " = 07-Legend ⇒ 快照走传奇支（IsLegendary=true）");
        Ok(prof.DivisionArtDrawn == 2 && prof.DivisionArtUsed == RankedDivisionInfo.DivisionArtName(RankedDivisionInfo.DemoDivisionNumber),
            "A-节点 两卡各画一张段位大图（Drawn=" + prof.DivisionArtDrawn + " · Used=" + prof.DivisionArtUsed + "）");

        var crCt = F(prof.transform, "Ranking/Current Rank/Content");
        var hrCt = F(prof.transform, "Ranking/Highest Rank/Content");
        // Current
        CenterAt("A-节点 Current Title", F(crCt, "Title"), 381.55f, 339.65f, 742.53f, 387.9055f, 0.06f, "Label 节点中心 = 运行框中心 (562.04,363.778)；VLG Title 顶339.65 高48.2555（原版 §A.3.3；旧作者态高48.0 中心363.65）");
        Box("A-节点 Current RankTitleBG", F(crCt, "RankTitleBG"), 374.42f, 387.9055f, 749.67f, 447.9055f, 0.08f, "Title 下沿387.9055 高60");
        var crQ = Q(F(crCt, "DivisionImage"));
        Ok(crQ != null && crQ.Texture != null && crQ.Texture.name == "07-Legend", "A-节点 Current 徽章 quad 存在且贴 07-Legend");
        Box("A-节点 Current 徽章实绘", crQ, 388.062f, 423.109f, 736.020f, 771.067f, 0.3f, "绘方图347.958 中心(562.041,597.088)（旧306.186 顶457.65）");
        Box("A-节点 Current footer", F(crCt, "footer"), 357.041f, 736.271f, 767.041f, 829.129f, 0.08f, "运行高92.858 底=Content底829.129（旧180高底943.83越卡底）");
        var crMr = F(crCt, "footer/MainRating");
        Ok(crMr != null && crMr.gameObject.activeSelf, "A-节点 Current MainRating ON（传奇支原版 ratingHolder.SetActive(true)）");
        Box("A-节点 Current MainRating", crMr, 368.855f, 736.271f, 755.228f, 796.597f, 0.08f, "footer VLG UpperCenter：top=footer顶，高60.3253");
        var crMs = F(crMr, "Mission Milestones Progress");
        var crGr = F(crMr, "Global Rating");
        Ok(crMs != null && !crMs.gameObject.activeSelf, "A-节点 Current 传奇支封印 OFF（节点仍在，SetActive(false)）");
        Ok(crGr != null && crGr.gameObject.activeSelf && ChainOn(crGr.gameObject, prof.transform), "A-节点 Current 传奇支 Global Rating ON 且有效可见（非传奇才 OFF）");
        Box("A-节点 Current Global Rating", crGr, 368.855f, 737.756f, 755.228f, 795.112f, 0.08f, "MainRating HLG 撑满宽386.3734，高57.356 居中");
        var crGv = crGr != null ? crGr.Find("Individual rating value") : null;
        var crGvLb = crGv != null ? crGv.GetComponent<Label>() : null;
        Ok(crGvLb != null && crGvLb.Text == ProfileTab.Dash6 && crGvLb.color.a > 0.99f,
            "A-节点 Current 传奇支评分数值可见 = 占位 `" + ProfileTab.Dash6 + "`（🔶 无服务器排位分，沿用 prefab 空态串；不编分数）");

        // Highest（传奇支）
        CenterAt("A-节点 Highest Title", F(hrCt, "Title"), 805.84f, 340.49f, 1105.84f, 388.6809f, 0.06f, "Label 节点中心 = 运行框中心；VLG Title 高48.1909（传奇支）");
        Box("A-节点 Highest RankTitleBG", F(hrCt, "RankTitleBG"), 727.24f, 388.6809f, 1184.44f, 440.7116f, 0.08f, "VLG 压到高52.0307（非传奇52.3151）；宽457.2 真值溢出卡");
        var hrQ = Q(F(hrCt, "DivisionImage"));
        Ok(hrQ != null && hrQ.Texture != null && hrQ.Texture.name == "07-Legend", "A-节点 Highest 徽章 quad 存在且贴 07-Legend");
        Box("A-节点 Highest 传奇徽章实绘", hrQ, 831.063f, 419.917f, 1080.600f, 669.453f, 0.3f, "绘方图249.536 中心(955.831,544.685)（旧混合态258.768 顶448.49）");
        Box("A-节点 Highest footer", F(hrCt, "footer"), 750.832f, 648.658f, 1160.832f, 711.619f, 0.08f, "传奇支运行高62.961");
        var hrMr = F(hrCt, "footer/MainRating");
        Ok(hrMr != null && hrMr.gameObject.activeSelf, "A-节点 Highest MainRating ON（传奇支）");
        Box("A-节点 Highest MainRating", hrMr, 762.645f, 658.589f, 1149.018f, 701.689f, 0.08f, "footer MiddleCenter：648.658+(62.961−43.1)/2=658.589 高43.1");
        var hrMs = F(hrMr, "Mission Milestones Progress");
        var hrGr = F(hrMr, "Global Rating");
        Ok(hrMs != null && !hrMs.gameObject.activeSelf, "A-节点 Highest 传奇支封印 OFF（节点仍在，SetActive(false)）");
        Ok(hrGr != null && hrGr.gameObject.activeSelf && ChainOn(hrGr.gameObject, prof.transform), "A-节点 Highest 传奇支 Global Rating ON 且有效可见");
        Box("A-节点 Highest Global Rating", hrGr, 762.645f, 662.939f, 1149.018f, 697.339f, 0.08f, "MainRating HLG 撑满宽386.3734，高34.4 居中");
        var hrGvLb = hrGr != null ? F(hrGr, "Individual rating value")?.GetComponent<Label>() : null;
        Ok(hrGvLb != null && hrGvLb.Text == ProfileTab.Dash6, "A-节点 Highest 传奇支评分数值 = 占位 `" + ProfileTab.Dash6 + "`（与 Current 同口径）");

        var hrLg = F(hrCt, "legendary title");
        CenterAt("A-节点 Highest legendary title", hrLg, 818.74f, 711.619f, 1092.94f, 742.484f, 0.08f, "Label 节点中心 = 运行框中心 (955.84,727.052)；VLG 同轮 pos：y711.619..742.484（旧钉590.33..624.59 低了约120px）");
        var hrCn = F(hrCt, "Legendarey Counter");
        Box("A-节点 Highest Legendarey Counter", hrCn, 789.429f, 742.484f, 1122.234f, 784.402f, 0.08f, "VLG 运行高41.918；底图40K_main_rank_display 拉伸其上");
        var hrCnQ = Q(hrCn);
        Ok(hrCnQ != null && hrCnQ.Texture != null && hrCnQ.Texture.name == "40K_main_rank_display",
            "A-节点 Highest Counter 底图 = 40K_main_rank_display（旧称未解出不画是误判；现已画）");
        Box("A-节点 Highest Counter/Rating Text", F(hrCn, "Rating Text"), 790.497f, 745.298f, 1121.166f, 781.588f, 0.08f, "Counter HLG MiddleCenter 在41.918内上下居中（旧686.35..722.64）");
        var hrIconQ = Q(F(hrCn, "Rating Text/Main Icon"));
        float icx, icy;
        if (hrIconQ != null && Center(hrIconQ, out icx, out icy))
            Ok(Mathf.Abs(icx - 942.416f) <= 0.3f && Mathf.Abs(icy - 763.443f) <= 0.3f,
                "A-节点 Highest Counter Main Icon 中心 = (" + F3(icx) + "," + F3(icy) + ") ≈ (942.416,763.443)（Rating Text HLG 居中：rtLeft+121.919+30，随行下移；旧中心704.5）");
        else Ok(false, "A-节点 Highest Counter Main Icon 量不到（节点不在/无 quad）");
        var hrValLb = hrCn != null ? F(hrCn, "Rating Text/Individual rating value")?.GetComponent<Label>() : null;
        // 🆕 会话453 · N-07b：值不再恒 0 —— 与 `ProfileTab.LegendaryPointsTextForTest()`（🔶 本地排位账本只读映射）对齐：
        //   有正分对局 ⇒ 该账本分（与 Global Rating 同值）；无对局 ⇒ 空态 "0"。几何/标题断言不变。
        string hrWantPoints = ProfileTab.LegendaryPointsTextForTest();
        Ok(hrValLb != null && hrValLb.Text == hrWantPoints, "A-节点 Highest 传奇点数 = `" + hrWantPoints + "`（🔶 自己设计（非原版）：本地排位账本只读映射，有分⇒该分 / 无⇒0；非官方传奇点数）");

        // 结构防线：Highest 徽章实绘底已不与「传奇点数」行重叠；footer 不越 Content/卡底
        float qx1, qy1, qx2, qy2;
        if (hrQ != null && MenuDraw.QuadRectPx(hrQ, out qx1, out qy1, out qx2, out qy2))
        {
            var lgLbT = hrLg != null ? hrLg.GetComponent<Label>() : null;
            Ok(lgLbT != null && ChainOn(hrLg.gameObject, prof.transform) && hrCnQ != null && ChainOn(hrCn.gameObject, prof.transform),
                "A-节点 Highest 「传奇点数」title/Counter 均有效可见（不依赖父链被关）");
            Ok(qy2 < 711.619f && qy2 < 742.484f, "A-防线 Highest 传奇徽章实绘底 " + F3(qy2) + " < title顶711.619 且 < Counter顶742.484 ⇒ 不再压字");
        }
        Ok(prof.HighestRankLayout.FooterTop + prof.HighestRankLayout.FooterH <= prof.HighestRankLayout.ContentBottom + 0.01f,
            "A-防线 Highest footer 底 " + F3(prof.HighestRankLayout.FooterTop + prof.HighestRankLayout.FooterH) + " ≤ Content 底 " + F3(prof.HighestRankLayout.ContentBottom));
        var legTrophy = F(prof.transform, "Ranking/Legendary Display Profile");
        Ok(legTrophy != null && !legTrophy.gameObject.activeSelf, "A-节点 独立奖杯卡 Legendary Display Profile 仍关（它与两卡 RankingDisplay 的传奇支无关，由 SeasonPositions 分支决定）");
    }

    // ============================================================ A · 真实节点（临时演示段位 4 ⇒ 非传奇支）
    static void SectionRankActualNonLegendary(ProfileTab prof)
    {
        int? saved = ProfileTab.RankDivisionOverrideForTest;
        try
        {
            ProfileTab.RankDivisionOverrideForTest = 4;   // 04-Admiral：原版非传奇 V2 支（测试专用真实重建）
            prof.Setup();
            Ok(PlayerRankDisplay.Current == 4 && !PlayerRankDisplay.IsUsingDefault
                && prof.RankDivisionUsed == 4 && !prof.CurrentRankLayout.IsLegendary && !prof.HighestRankLayout.IsLegendary,
                "A-非传奇 兼容夹具 `RankDivisionOverrideForTest=4` 经统一 hook ⇒ PlayerRankDisplay.Current=" + PlayerRankDisplay.Current
                + "（" + RankedDivisionInfo.DivisionName(4) + "）⇒ 快照非传奇支");
            string wantArt = RankedDivisionInfo.DivisionArtName(4);
            Ok(prof.DivisionArtDrawn == 2 && prof.DivisionArtUsed == wantArt,
                "A-非传奇 两卡重建成非传奇段位图（Drawn=" + prof.DivisionArtDrawn + " · Used=" + prof.DivisionArtUsed + " · 期望 " + wantArt + "）");

            var crCt = F(prof.transform, "Ranking/Current Rank/Content");
            var hrCt = F(prof.transform, "Ranking/Highest Rank/Content");
            // Current 非传奇：VLG 外排同传奇；MainRating ON、封印 ON、Global OFF
            Box("A-非传奇 Current 徽章实绘", Q(F(crCt, "DivisionImage")), 388.062f, 423.109f, 736.020f, 771.067f, 0.3f, "Current 外排不随分支变：347.958 中心(562.041,597.088)");
            Box("A-非传奇 Current footer", F(crCt, "footer"), 357.041f, 736.271f, 767.041f, 829.129f, 0.08f, "运行高92.858，底=Content底");
            var crMr = F(crCt, "footer/MainRating");
            var crMs = crMr != null ? F(crMr, "Mission Milestones Progress") : null;
            var crGr = crMr != null ? F(crMr, "Global Rating") : null;
            Ok(crMr != null && crMr.gameObject.activeSelf && crMs != null && crMs.gameObject.activeSelf,
                "A-非传奇 Current MainRating ON + Mission Milestones Progress（封印）ON");
            Ok(crGr != null && !crGr.gameObject.activeSelf && !ChainOn(crGr.gameObject, prof.transform),
                "A-非传奇 Current Global Rating OFF（原版非传奇 cVar10=false）⇒ 不再多画白色破折号行");
            Box("A-非传奇 Current MainRating", crMr, 368.855f, 736.271f, 755.228f, 796.597f, 0.08f, "footer UpperCenter 顶对齐 footer 顶（y736.271..796.597）");
            // Mission Milestones Progress 被 MainRating HLG 撑满宽，高86.5143 居中（可溢上下）
            Box("A-非传奇 Current Mission Milestones Progress", crMs, 368.855f, 723.177f, 755.228f, 809.691f, 0.08f, "MainRating HLG 唯一 active：宽=386.3734，高86.5143 居中溢出上下各13.0945（旧作者态146.42宽/错位）");
            var steps = crMs != null ? crMs.Find("steps") : null;
            int sealN = steps != null ? steps.childCount : -1;
            Ok(sealN == MainMenuRuntime.RankedSealFallbackCount && sealN == 4,
                "A-非传奇 Current steps 颗数 = 复刻演示兜底 " + sealN + "（🔶 非原版远端 TotalSeals 真值；原版 orig/09 铁I 为2颗大纹章）");
            if (steps != null)
            {
                float[] sLeft = { 368.855f, 465.448f, 562.041f, 658.635f };
                float[] sCx = { 417.151f, 513.745f, 610.338f, 706.931f };
                for (int i = 0; i < sealN && i < sLeft.Length; i++)
                {
                    string nm = i == 0 ? "RankedSealStep" : "RankedSealStep (" + (i + 1) + ")";
                    var seal = F(steps, nm);
                    Box("A-非传奇 封印布局框 " + nm, seal, sLeft[i], 736.2715f, sLeft[i] + 96.5934f, 796.5965f, 0.08f,
                        "steps HLG 运行：4×(prefW100) 压进宽386.3734 ⇒ 每颗布局宽96.593(非作者态36.605/旧48.30)");
                    var empty = seal != null ? F(seal, "Empty") : null;
                    var eq = Q(empty);
                    Ok(eq != null && eq.Texture != null && eq.Texture.name == "Rank_Skull_Empty",
                        "A-非传奇 " + nm + "/Empty = Rank_Skull_Empty（未点亮态；Fill 不画）");
                    // 子件 Empty 铺满 step 局部框后 RankedSealStep.m_LocalScale=1.3；贴图128² preserveAspect ⇒ 实绘方图60.325×1.3=78.4225 居中
                    Box("A-非传奇 " + nm + "/Empty 实绘(×1.3)", eq, sCx[i] - 39.2113f, 727.2227f, sCx[i] + 39.2113f, 805.6452f, 0.3f,
                        "局部绘方图60.325 × localScale1.3 = 78.4225；中心 y766.434（旧实现画48.30×60.33，尺寸/位置皆作者态）");
                }
            }

            // Highest 非传奇
            CenterAt("A-非传奇 Highest Title", F(hrCt, "Title"), 805.84f, 340.49f, 1105.84f, 388.7076f, 0.06f, "Label 节点中心 = 运行框中心；VLG Title 高48.2176（非传奇）");
            Box("A-非传奇 Highest RankTitleBG", F(hrCt, "RankTitleBG"), 727.24f, 388.7076f, 1184.44f, 441.0227f, 0.08f, "VLG 压到高52.3151");
            Box("A-非传奇 Highest 徽章实绘", Q(F(hrCt, "DivisionImage")), 813.591f, 417.316f, 1098.072f, 701.797f, 0.3f, "绘方图284.480 中心(955.831,559.556)（原版 §A.3.3；旧258.768顶448.49）");
            Box("A-非传奇 Highest footer", F(hrCt, "footer"), 750.832f, 678.090f, 1160.832f, 710.710f, 0.08f, "空内容运行高32.620（MainRating 整块 OFF）");
            var hrMr = F(hrCt, "footer/MainRating");
            Ok(hrMr != null && !hrMr.gameObject.activeSelf && !ChainOn(hrMr.gameObject, prof.transform),
                "A-非传奇 Highest MainRating OFF（原版 displaySeals=0）");
            var hrMs = hrMr != null ? F(hrMr, "Mission Milestones Progress") : null;
            var hrGr = hrMr != null ? F(hrMr, "Global Rating") : null;
            Ok(hrMs != null && !hrMs.gameObject.activeSelf, "A-非传奇 Highest 封印 OFF（节点在，SetActive(false)）");
            Ok(hrGr != null && !hrGr.gameObject.activeSelf && !ChainOn(hrGr.gameObject, prof.transform), "A-非传奇 Highest Global Rating OFF ⇒ 不再有图标+白色破折号");
            var hrLg = F(hrCt, "legendary title");
            CenterAt("A-非传奇 Highest legendary title", hrLg, 818.74f, 710.710f, 1092.94f, 741.696f, 0.08f, "Label 节点中心 = 运行框中心 (955.84,726.203)；非传奇支 y710.710..741.696（原版约 y592–618 屏 = 设计 710–742）");
            var hrCn = F(hrCt, "Legendarey Counter");
            Box("A-非传奇 Highest Legendarey Counter", hrCn, 789.429f, 741.696f, 1122.234f, 784.402f, 0.08f, "非传奇支 y741.696..784.402 高42.706");
            var hrCnQ = Q(hrCn);
            Ok(hrCnQ != null && hrCnQ.Texture != null && hrCnQ.Texture.name == "40K_main_rank_display", "A-非传奇 Highest Counter 底图 = 40K_main_rank_display");
            Box("A-非传奇 Highest Counter/Rating Text", F(hrCn, "Rating Text"), 790.497f, 744.904f, 1121.166f, 781.194f, 0.08f, "在 Counter 高42.706 内居中：y744.904..781.194");
            var hrIconQ = Q(F(hrCn, "Rating Text/Main Icon"));
            float icx, icy;
            if (hrIconQ != null && Center(hrIconQ, out icx, out icy))
                Ok(Mathf.Abs(icx - 942.416f) <= 0.3f && Mathf.Abs(icy - 763.049f) <= 0.3f,
                    "A-非传奇 Highest Counter Main Icon 中心 = (" + F3(icx) + "," + F3(icy) + ") ≈ (942.416,763.049)（随行下移约58.55；旧中心704.5）");
            else Ok(false, "A-非传奇 Highest Counter Main Icon 量不到");
            var hrValLb = hrCn != null ? F(hrCn, "Rating Text/Individual rating value")?.GetComponent<Label>() : null;
            // 🆕 会话453 · N-07b：同传奇支 —— 期望值走 `LegendaryPointsTextForTest()`（🔶 本地排位账本只读映射，无对局才 "0"）。
            string hrWantPoints2 = ProfileTab.LegendaryPointsTextForTest();
            Ok(hrValLb != null && hrValLb.Text == hrWantPoints2, "A-非传奇 Highest 传奇点数值 = `" + hrWantPoints2 + "`（🔶 自己设计（非原版）：本地排位账本只读映射，有分⇒该分 / 无⇒0）");
            var legTrophy = F(prof.transform, "Ranking/Legendary Display Profile");
            Ok(legTrophy != null && !legTrophy.gameObject.activeSelf, "A-非传奇 独立奖杯卡 Legendary Display Profile 仍关");
        }
        finally
        {
            ProfileTab.RankDivisionOverrideForTest = saved;
            prof.Setup();   // 还原生产默认（演示号7传奇支）
            Ok(profileIsDefault(prof), "A-非传奇 收尾：撤销演示号覆盖并重建回默认传奇支（RankDivisionUsed=" + prof.RankDivisionUsed + "）");
        }
    }

    static bool profileIsDefault(ProfileTab prof)
    {
        return prof != null && PlayerRankDisplay.IsUsingDefault && PlayerRankDisplay.Current == 7
               && prof.RankDivisionUsed == PlayerRankDisplay.Current
               && prof.CurrentRankLayout.IsLegendary && prof.HighestRankLayout.IsLegendary;
    }

    // ============================================================ A2 · 会话450：账号段位显示统一来源 hook（用户口径：暂时都定为传奇，留口子以后接真实）
    static void SectionRankProviderHook(PlayerProfileWindow pp, ProfileTab prof)
    {
        bool wasDefault = PlayerRankDisplay.IsUsingDefault;
        var savedProvider = PlayerRankDisplay.Provider;
        int? savedLegacy = ProfileTab.RankDivisionOverrideForTest;
        var rtab = pp != null ? pp.Page(WindowTabType.ProfileRanking) as RankedTab : null;
        const int Leg = 7;
        string legName = RankedDivisionInfo.DivisionName(Leg);
        string legArt = RankedDivisionInfo.DivisionArtName(Leg);
        try
        {
            // ---- ① 生产默认：Provider 未注入 ⇒ 恒传奇 7 → Profile 两卡实际用 7 + 传奇支；RankedTab 同源 ----
            ProfileTab.RankDivisionOverrideForTest = null;    // 兼容门面清空 ⇒ 还原内置默认
            PlayerRankDisplay.UseDefault();
            Ok(PlayerRankDisplay.IsUsingDefault && PlayerRankDisplay.Current == Leg
               && PlayerRankDisplay.DefaultDivisionNumber == Leg && PlayerRankDisplay.LegendaryDivisionNumber == Leg
               && RankedDivisionInfo.DemoDivisionNumber == PlayerRankDisplay.DefaultDivisionNumber,
               "A2-默认 PlayerRankDisplay：IsUsingDefault=" + PlayerRankDisplay.IsUsingDefault + " · Current=" + PlayerRankDisplay.Current
               + " · DefaultDivisionNumber=" + PlayerRankDisplay.DefaultDivisionNumber + " · LegendaryDivisionNumber=" + PlayerRankDisplay.LegendaryDivisionNumber
               + "（兼容常量 DemoDivisionNumber=" + RankedDivisionInfo.DemoDivisionNumber + " 同值）");

            prof.Setup();
            string crName = LabelText(F(prof.transform, "Ranking/Current Rank/Content/DivisionText"));
            string hrName = LabelText(F(prof.transform, "Ranking/Highest Rank/Content/DivisionText"));
            Ok(prof.RankDivisionUsed == Leg && prof.CurrentRankLayout.IsLegendary && prof.HighestRankLayout.IsLegendary
               && prof.DivisionArtUsed == legArt && prof.DivisionArtDrawn == 2,
               "A2-默认 Profile BuildRanking 实际用 " + prof.RankDivisionUsed + "（" + legName + "）：Current.IsLegendary=" + prof.CurrentRankLayout.IsLegendary
               + " · Highest.IsLegendary=" + prof.HighestRankLayout.IsLegendary + " · 两卡大图 " + (prof.DivisionArtUsed ?? "<null>") + " ×" + prof.DivisionArtDrawn + "（期望 " + legArt + "）");
            Ok(!string.IsNullOrEmpty(legName) && legName != "Ranked/Division/7" && crName == legName && hrName == legName,
               "A2-默认 资料页 Current/Highest 两卡 DivisionText 都印官方传奇名「" + legName + "」（实得「" + crName + "」/「" + hrName + "」）");
            Ok(PlayerRankDisplay.CurrentArtName == "07-Legend" && RankedDivisionInfo.DivisionArtName(PlayerRankDisplay.Current) == legArt,
               "A2-默认 同源映射：PlayerRankDisplay.CurrentArtName=" + PlayerRankDisplay.CurrentArtName
               + " · RankedDivisionInfo.DivisionArtName(PlayerRankDisplay.Current)=" + RankedDivisionInfo.DivisionArtName(PlayerRankDisplay.Current));
            if (rtab != null)
            {
                rtab.Setup();
                Ok(rtab.DivisionArtUsed == legArt, "A2-默认 排名页 RankedTab 同源 → DivisionImage 画 " + (rtab.DivisionArtUsed ?? "<null>") + "（期望 " + legArt + "）");
            }
            else Ok(false, "A2-默认 前提：拿不到 RankedTab ⇒ 排名页同源那条验不了");

            // ---- ② 注入测试 Provider=4（04-Admiral，非传奇支）→ Profile 实际用 4、非传奇支；RankedTab 同源 ----
            int injected = 4;
            PlayerRankDisplay.Provider = () => injected;
            Ok(!PlayerRankDisplay.IsUsingDefault && PlayerRankDisplay.Current == injected,
               "A2-注入 Provider=()=>4 ⇒ PlayerRankDisplay.Current=" + PlayerRankDisplay.Current + " · IsUsingDefault=" + PlayerRankDisplay.IsUsingDefault);
            prof.Setup();
            string admName = RankedDivisionInfo.DivisionName(injected);
            string admArt = RankedDivisionInfo.DivisionArtName(injected);
            crName = LabelText(F(prof.transform, "Ranking/Current Rank/Content/DivisionText"));
            hrName = LabelText(F(prof.transform, "Ranking/Highest Rank/Content/DivisionText"));
            Ok(prof.RankDivisionUsed == injected && !prof.CurrentRankLayout.IsLegendary && !prof.HighestRankLayout.IsLegendary
               && prof.DivisionArtUsed == admArt && prof.DivisionArtDrawn == 2,
               "A2-注入4 Profile 实际用 " + prof.RankDivisionUsed + "（" + admName + "）⇒ 非传奇支（Current.IsLegendary=" + prof.CurrentRankLayout.IsLegendary
               + " · Highest.IsLegendary=" + prof.HighestRankLayout.IsLegendary + "）· 两卡大图 " + (prof.DivisionArtUsed ?? "<null>") + " ×" + prof.DivisionArtDrawn + "（期望 " + admArt + "）");
            Ok(!string.IsNullOrEmpty(admName) && admName != legName && admName != "Ranked/Division/4" && crName == admName && hrName == admName,
               "A2-注入4 两卡 DivisionText 换成官方非传奇段位名「" + admName + "」（实得「" + crName + "」/「" + hrName + "」；≠ 传奇「" + legName + "」）");
            if (rtab != null)
            {
                rtab.Setup();
                Ok(rtab.DivisionArtUsed == admArt, "A2-注入4 排名页 RankedTab 同源 → DivisionImage 画 " + (rtab.DivisionArtUsed ?? "<null>") + "（期望 " + admArt + "；同一 Provider 两处一致）");
            }

            // ---- ③ 模拟真实来源对象：值变了下次重建即反映（证明口子可用、不缓存）----
            int simulatedRealRank = 2;
            PlayerRankDisplay.Provider = () => simulatedRealRank;
            prof.Setup();
            string art2 = RankedDivisionInfo.DivisionArtName(2);
            Ok(prof.RankDivisionUsed == 2 && prof.DivisionArtUsed == art2 && !prof.CurrentRankLayout.IsLegendary && !prof.HighestRankLayout.IsLegendary,
               "A2-真实来源模拟 值=2 ⇒ Profile 实际用 " + prof.RankDivisionUsed + " · 大图 " + (prof.DivisionArtUsed ?? "<null>") + "（期望 " + art2 + "）· 非传奇支");
            simulatedRealRank = 6;
            prof.Setup();
            string art6 = RankedDivisionInfo.DivisionArtName(6);
            Ok(prof.RankDivisionUsed == 6 && prof.DivisionArtUsed == art6 && !prof.CurrentRankLayout.IsLegendary,
               "A2-真实来源模拟 同一 Provider 背后数据 2→6 ⇒ 下次重建 Profile 实际用 " + prof.RankDivisionUsed + " · 大图 " + (prof.DivisionArtUsed ?? "<null>") + "（期望 " + art6 + "）⇒ 不缓存/可接活数据源");
            if (rtab != null)
            {
                rtab.Setup();
                Ok(rtab.DivisionArtUsed == art6, "A2-真实来源模拟 RankedTab 同步反映 2→6：DivisionImage = " + (rtab.DivisionArtUsed ?? "<null>") + "（期望 " + art6 + "）");
            }

            // ---- ④ 以后接真实本地排位的现成入口 UseRankedData() ----
            PlayerRankDisplay.UseRankedData();
            int viaRanked = PlayerRankDisplay.Current;
            int rankedSource = RankedData.DisplayDivisionNumber;
            Ok(!PlayerRankDisplay.IsUsingDefault && viaRanked == (rankedSource < 1 ? 1 : rankedSource),
               "A2-接入点 UseRankedData()：Current=" + viaRanked + " == RankedData.DisplayDivisionNumber 夹取下限=" + rankedSource
               + "（来源 " + PlayerRankDisplay.SourceLabel + "；以后接真实只需这一处，或无阈值表时仍回退 7）");
            PlayerRankDisplay.UseProvider(null);
            Ok(PlayerRankDisplay.IsUsingDefault && PlayerRankDisplay.Current == Leg, "A2-UseProvider(null) 等价回默认：Current=" + PlayerRankDisplay.Current);
        }
        finally
        {
            ProfileTab.RankDivisionOverrideForTest = savedLegacy;                 // 兼容门面还原
            if (wasDefault) PlayerRankDisplay.UseDefault(); else PlayerRankDisplay.Provider = savedProvider;   // 精确还原 Provider
            prof.Setup();
            if (rtab != null) rtab.Setup();
        }
        Ok(profileIsDefault(prof) && rtab != null && rtab.DivisionArtUsed == legArt,
           "A2-收尾 还原后 Profile RankDivisionUsed=" + prof.RankDivisionUsed + "（传奇支=" + prof.CurrentRankLayout.IsLegendary + "）· RankedTab="
           + (rtab != null ? rtab.DivisionArtUsed : "<null>") + " · Provider 来源=" + PlayerRankDisplay.SourceLabel + " · Current=" + PlayerRankDisplay.Current);
    }

    // ============================================================ B · 头像：部分拥有夹具
    static void SectionAvatarPartialOwnership(ProfileTab prof, AvatarTab tab)
    {
        var items = ProfileData.Avatars;
        int defIdx = items.FindIndex(x => x.Id == ProfileData.DefaultAvatarId);
        int chosen = -1;
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it.Id == ProfileData.DefaultAvatarId || it.Show != 5) continue;
            if (string.IsNullOrEmpty(it.Art) || CardArt.Cosmetics(it.Art) == null) continue;
            chosen = i; break;
        }
        Ok(defIdx >= 0, "B-头像 前提：默认头像 d151…（仲裁者）在规范表（idx " + defIdx + "）");
        Ok(chosen >= 0, "B-头像 前提：找到第二张 Show=5 且美术可取的未装备头像作「已解锁另一张」（idx " + chosen + "）");
        if (defIdx < 0 || chosen < 0) return;
        string chosenId = items[chosen].Id;

        int savedIndex = ProfileData.AvatarIndex;
        var savedOverride = ProfileData.UnlockProbeOverrideForTest;
        try
        {
            ProfileData.AvatarIndex = defIdx;   // 已装备 = 默认头像（恒解锁）
            // 夹具：只拥有 默认头像 + 另一张 Show5；其余未解锁（Show=10 的 OnlyIfOwned 未解锁照原版被过滤，不进视图）。
            ProfileData.UnlockProbeOverrideForTest = it => it.Id == chosenId;
            tab.Setup();                         // 真实重建：同一套产品 Build/BuildRows

            var view = ProfileData.AvatarViewIndices(ProfileData.UnlockProbeOverrideForTest, ProfileData.DefaultAvatarId, null);
            int posDef = view.IndexOf(defIdx), posChosen = view.IndexOf(chosen);
            Ok(posDef >= 0 && posChosen >= 0 && posDef < 2 && posChosen < 2,
                "B-头像 部分拥有视图：两张已解锁排最前（默认 pos=" + posDef + " · 另一张 pos=" + posChosen + " · 总可见=" + view.Count + "）");
            int lockedPos = -1, lockedCanonical = -1;
            for (int p = 0; p < view.Count; p++)
            {
                var it = items[view[p]];
                if (ProfileData.IsAvatarUnlocked(it)) continue;
                if (string.IsNullOrEmpty(it.Art) || CardArt.Cosmetics(it.Art) == null) continue;
                if (p < posDef || p < posChosen) continue;
                lockedPos = p; lockedCanonical = view[p]; break;
            }
            Ok(lockedPos >= 0, "B-头像 夹具里确有未解锁可见格（未解锁排后；pos=" + lockedPos + " · canonical=" + lockedCanonical
                + " · art=" + (lockedCanonical >= 0 ? items[lockedCanonical].Art : "-") + "）");
            if (lockedPos < 0) return;
            var lockedItem = items[lockedCanonical];

            var grid = F(tab.transform, "Item Display Panel/Scroll Rect/Item Drawer");
            var cellDef = F(grid, "Avatar Item Small_" + posDef);
            var cellChosen = F(grid, "Avatar Item Small_" + posChosen);
            var cellLocked = F(grid, "Avatar Item Small_" + lockedPos);
            Ok(cellDef != null && cellChosen != null && cellLocked != null, "B-头像 三格节点真实建出（已解锁默认/已解锁另一张/未解锁）");
            if (cellLocked == null || cellDef == null || cellChosen == null) return;

            // ---- 锁定格：所有非 TMP 子图形 = 原版 Greyscale 材质族 ----
            var lockedQuads = cellLocked.GetComponentsInChildren<ImageQuad>(true);
            int greyCount = 0, badMaterial = 0, badColor = 0, badGreyProp = 0, modCount = 0;
            string detail = "";
            for (int i = 0; i < lockedQuads.Length; i++)
            {
                var q = lockedQuads[i];
                var mod = q.GetComponent<ImageQuadMaterialModifier>();
                if (mod == null) { detail += "「" + q.name + "」无 modifier；"; continue; }
                modCount++;
                var m = mod.CurrentMaterial;
                bool isGrey = m != null && m.shader != null && m.shader.name == ImageQuadMaterialModifier.GrayShaderName;
                if (!mod.GreyScale || !isGrey) badMaterial++;
                else
                {
                    greyCount++;
                    if (!m.HasProperty("_GreyScale") || Mathf.Abs(m.GetFloat("_GreyScale") - 1f) > 0.001f) badGreyProp++;
                    Color want = q.Tint;
                    if (Mathf.Abs(m.color.r - want.r) > 0.02f || Mathf.Abs(m.color.g - want.g) > 0.02f
                        || Mathf.Abs(m.color.b - want.b) > 0.02f || Mathf.Abs(m.color.a - want.a) > 0.02f) badColor++;
                }
            }
            Ok(lockedQuads.Length >= 4 && modCount == lockedQuads.Length,
                "B-头像 锁格非 TMP 子图形全挂灰化组件：quad=" + lockedQuads.Length + " · modifier=" + modCount + "（Highlight/Border/Image/透明Hit 及 ViewportClip 软边切出的 *_soft00 可见副本）" + detail);
            Ok(greyCount == lockedQuads.Length && badMaterial == 0,
                "B-头像 锁格**全部**非 TMP 图形材质 = 原版 `Everguild/UI/Greyscale` 且 GreyScale=true（实得灰 " + greyCount + "/" + lockedQuads.Length
                + " · 异常 " + badMaterial + "）｜🧨 换成 SetTint 压暗/自造灰罩/漏 Border ⇒ 红");
            Ok(badGreyProp == 0 && greyCount > 0, "B-头像 锁格灰材质 `_GreyScale` = 1（权重由原版 shader 固定 R.30/G.59/B.11；异常 " + badGreyProp + "）—— 原版默认材质一份 shader，复刻逐 quad 一份材质实例（同 WindowButton 已登记偏离）");
            Ok(badColor == 0 && greyCount > 0, "B-头像 锁格灰材质 _Color 跟随各件 Tint（art/border/highlight 白 · 透明 Hit α0；异常 " + badColor + "）");
            // TMP 不灰：Avatar Name 文字白色保持不变、无灰材质挂到 Label；且无锁图标
            var nameT = cellLocked.Find("Avatar Name");
            var nameLb = nameT != null ? nameT.GetComponent<Label>() : null;
            Ok(nameLb != null && Mathf.Abs(nameLb.color.r - 1f) < 0.01f && Mathf.Abs(nameLb.color.g - 1f) < 0.01f && Mathf.Abs(nameLb.color.b - 1f) < 0.01f
               && nameLb.GetComponent<ImageQuad>() == null,
                "B-头像 锁格 TMP `Avatar Name` **不灰**（色仍白 " + (nameLb != null ? nameLb.color.ToString() : "<无 Label>") + "；灰化只挂非 TMP 图形件）");
            Ok(!nameT.gameObject.activeSelf, "B-头像 锁格 `Avatar Name` 仍出厂关（原版只 set_text 不激活；不因锁态亮名）");
            bool hasLockSprite = false;
            for (int i = 0; i < lockedQuads.Length; i++)
                if (lockedQuads[i].Texture != null && lockedQuads[i].Texture.name.IndexOf("icon_lock", System.StringComparison.OrdinalIgnoreCase) >= 0) hasLockSprite = true;
            Ok(!hasLockSprite && F(cellLocked, "Lock") == null && F(cellLocked, "Image Container/Lock") == null,
                "B-头像 锁格**无锁图标**（原版头像只灰化、不加锁图；本格无 Lock 节点/无 icon_lock 贴图）");

            // 已解锁另一张：不得灰、不得有 modifier 置真
            var openQuads = cellChosen.GetComponentsInChildren<ImageQuad>(true);
            int openGrey = 0;
            for (int i = 0; i < openQuads.Length; i++)
            {
                var mod = openQuads[i].GetComponent<ImageQuadMaterialModifier>();
                var m = mod != null ? mod.CurrentMaterial : null;
                if ((mod != null && mod.GreyScale) || (m != null && m.shader != null && m.shader.name == ImageQuadMaterialModifier.GrayShaderName)) openGrey++;
            }
            Ok(openQuads.Length >= 4 && openGrey == 0, "B-头像 已解锁格保持原色（quad=" + openQuads.Length + " · 仍灰=" + openGrey + "）｜🧨 无差别灰全部格 ⇒ 红");

            // 初始：已装备默认头像 ⇒ InUse、不可点；大图不灰
            var btnLb = F(tab.transform, "Selected Item Panel/Select Avatar Button/Button Text")?.GetComponent<Label>();
            var selHitTr = F(tab.transform, "Selected Item Panel/SelectHit");
            var selHit = selHitTr != null ? selHitTr.GetComponent<WindowButton>() : null;
            string wantInUse = Loc.T(AvatarTab.InUseTerm);
            Ok(tab.Selected == defIdx && btnLb != null && btnLb.Text == wantInUse && selHit != null && !selHit.Interactable,
                "B-头像 解锁原行为：已装备默认头像 ⇒ 按钮「" + (btnLb != null ? btnLb.Text : "<无>") + "」= InUse/正在使用，Interactable=false");
            Ok(BigItemNotGrey(tab, "初始已解锁预览不灰"), "B-头像 解锁原行为：大图预览（Image/Border/Highlight）无 Greyscale 材质");

            // ---- 点击未解锁格：仍可预览（原版 SoftDisable 不改 interactable）----
            var lockHit = F(cellLocked, "Hit")?.GetComponent<WindowButton>();
            Ok(lockHit != null && lockHit.Interactable, "B-头像 锁格命中区 WindowButton 仍 Interactable（软禁用只灰化，不改可点性）");
            if (lockHit != null)
            {
                lockHit.playClickSound = false;
                lockHit.Click();
            }
            Ok(tab.Selected == lockedCanonical, "B-头像 点锁格**仍可预览**：Selected 变为未解锁 canonical " + tab.Selected + "（期望 " + lockedCanonical + "）｜🧨 把锁格整格禁用/不可点 ⇒ 红");
            Ok(tab.BigArtTextureForTest == CardArt.Cosmetics(lockedItem.Art) && tab.BigNameForTest == lockedItem.Name,
                "B-头像 锁定头像预览大图/名字换成「" + lockedItem.Name + "」（仍显示，不空白）");
            Ok(BigItemAllGrey(tab, out string bigDetail), "B-头像 预览锁定头像时**大图也灰化**（原版 AvatarDisplay.Initialize(isLocked)→ToggleLock：Image/Border/Highlight 全 Greyscale）" + bigDetail);
            var bigNameLb = F(tab.transform, "Selected Item Panel/Avatar Menu Item/Avatar Name")?.GetComponent<Label>();
            Ok(bigNameLb != null && Mathf.Abs(bigNameLb.color.r - 1f) < 0.01f && Mathf.Abs(bigNameLb.color.g - 0.693f) < 0.01f
               && Mathf.Abs(bigNameLb.color.b - 0.00784f) < 0.01f,
                "B-头像 大图 `Avatar Name`（TMP）**不灰**：仍橙金 (1,.693,.00784)（实得 " + (bigNameLb != null ? bigNameLb.color.ToString() : "<无>") + "）");
            string wantUnavailable = Loc.T(AvatarTab.UnavailableTerm);
            Ok(!string.IsNullOrEmpty(wantUnavailable) && wantUnavailable != AvatarTab.UnavailableTerm && btnLb != null && btnLb.Text == wantUnavailable,
                "B-头像 第三态：未解锁预览按钮文案 = 官方 `" + AvatarTab.UnavailableTerm + "`「" + (btnLb != null ? btnLb.Text : "<无>") + "」（zh 不可用 / en Unavailable）｜🧨 仍印 Select/选择 ⇒ 红");
            Ok(selHit != null && !selHit.Interactable, "B-头像 第三态按钮 Interactable=false（不可点）」");
            if (selHit != null) { selHit.playClickSound = false; selHit.Click(); }
            tab.ConfirmSelect();   // 直接调也必须被原版 IsUnlocked 闸拒绝
            Ok(ProfileData.AvatarIndex == defIdx, "B-头像 **不可装备**：点禁用按钮 + 直接 ConfirmSelect 后 AvatarIndex 仍 " + ProfileData.AvatarIndex + "（=已装备默认，" + defIdx + "）");

            // ---- 点已解锁另一张：预览恢复原色、按钮 Select 可用，ConfirmSelect 真装备 ----
            var openHit = F(cellChosen, "Hit")?.GetComponent<WindowButton>();
            if (openHit != null) { openHit.playClickSound = false; openHit.Click(); }
            Ok(tab.Selected == chosen, "B-头像 点已解锁另一张 ⇒ Selected=" + tab.Selected + "（期望 " + chosen + "）");
            string wantSelect = Loc.T(AvatarTab.BtnLabelTerm);
            Ok(btnLb != null && btnLb.Text == wantSelect && !string.IsNullOrEmpty(wantSelect) && wantSelect != AvatarTab.BtnLabelTerm,
                "B-头像 解锁可选态按钮 = 原两态 Select（实得「" + (btnLb != null ? btnLb.Text : "<无>") + "」）");
            Ok(selHit != null && selHit.Interactable, "B-头像 解锁另一张 ⇒ Select 按钮恢复可点 Interactable=true");
            Ok(BigItemNotGrey(tab, "切回已解锁预览后材质还原"), "B-头像 预览从锁格切到已解锁 ⇒ 大图三件材质**原样还原**非灰（ImageQuadMaterialModifier 存旧材质再还）");
            tab.ConfirmSelect();
            Ok(ProfileData.AvatarIndex == chosen, "B-头像 解锁原行为：ConfirmSelect 真装备另一张（AvatarIndex=" + ProfileData.AvatarIndex + " 期望 " + chosen + "）");
        }
        finally
        {
            ProfileData.UnlockProbeOverrideForTest = savedOverride;
            ProfileData.AvatarIndex = savedIndex;
            tab.Setup();
            Ok(ProfileData.UnlockProbeOverrideForTest == null && ProfileData.AvatarIndex == savedIndex,
                "B-头像 收尾：解锁探针还原 null（离线全解锁）+ AvatarIndex 还原 " + savedIndex + " + 页重建默认树");
        }
        // 默认全解锁首屏：不出现任何灰格
        var grid0 = F(tab.transform, "Item Display Panel/Scroll Rect/Item Drawer");
        var firstCell = grid0 != null && grid0.childCount > 0 ? grid0.GetChild(0) : null;
        int grey0 = 0, n0 = 0;
        if (firstCell != null)
            foreach (var q in firstCell.GetComponentsInChildren<ImageQuad>(true))
            {
                n0++;
                var mod = q.GetComponent<ImageQuadMaterialModifier>();
                if (mod != null && mod.GreyScale) grey0++;
            }
        Ok(n0 >= 4 && grey0 == 0 && tab.BuiltCells == ProfileData.Avatars.Count,
            "B-头像 默认离线全解锁：BuiltCells=" + tab.BuiltCells + "/469 · 首格 " + n0 + " 个非TMP图仍灰 " + grey0 + " ⇒ 首屏观感/排序不受锁态影响");
    }

    static bool BigItemAllGrey(AvatarTab tab, out string detail)
    {
        detail = "";
        var big = F(tab.transform, "Selected Item Panel/Avatar Menu Item");
        var qs = big != null ? big.GetComponentsInChildren<ImageQuad>(true) : new ImageQuad[0];
        if (qs.Length < 3) { detail = "（大图非 TMP 图件不足：" + qs.Length + "）"; return false; }
        bool ok = true;
        foreach (var q in qs)
        {
            var mod = q.GetComponent<ImageQuadMaterialModifier>();
            var m = mod != null ? mod.CurrentMaterial : null;
            bool grey = mod != null && mod.GreyScale && m != null && m.shader != null && m.shader.name == ImageQuadMaterialModifier.GrayShaderName;
            if (!grey) { ok = false; detail += "「" + q.name + "」未灰；"; }
        }
        return ok;
    }

    static bool BigItemNotGrey(AvatarTab tab, string why)
    {
        var big = F(tab.transform, "Selected Item Panel/Avatar Menu Item");
        var qs = big != null ? big.GetComponentsInChildren<ImageQuad>(true) : new ImageQuad[0];
        if (qs.Length < 3) return false;
        foreach (var q in qs)
        {
            var mod = q.GetComponent<ImageQuadMaterialModifier>();
            var m = mod != null ? mod.CurrentMaterial : null;
            if ((mod != null && mod.GreyScale) || (m != null && m.shader != null && m.shader.name == ImageQuadMaterialModifier.GrayShaderName)) return false;
        }
        return true;
    }

    // ============================================================ B · 头衔：部分拥有夹具
    static void SectionTitlePartialOwnership(ProfileTab prof, TitleTab tab)
    {
        var items = ProfileData.Titles;
        int starter = items.FindIndex(x => x.Id == ProfileData.StarterTitleId);
        int chosen = -1;
        for (int i = 0; i < items.Count; i++)
            if (items[i].Id != ProfileData.StarterTitleId && items[i].Show == 5) { chosen = i; break; }
        Ok(starter >= 0, "B-头衔 前提：初始头衔 370b…（招募）在规范表（idx " + starter + "）");
        Ok(chosen >= 0, "B-头衔 前提：找到另一条 Show=5 头衔作「已解锁另一条」（idx " + chosen + " · " + (chosen >= 0 ? items[chosen].Name : "-") + "）");
        if (starter < 0 || chosen < 0) return;
        string chosenId = items[chosen].Id;

        int savedIndex = ProfileData.TitleIndex;
        var savedOverride = ProfileData.UnlockProbeOverrideForTest;
        try
        {
            ProfileData.TitleIndex = starter;   // 已装备 = 招募（初始头衔恒解锁）
            ProfileData.UnlockProbeOverrideForTest = it => it.Id == chosenId;   // 只额外拥有 chosen；其余 Show5 未解锁可见，Show10 未解锁过滤
            tab.Setup();

            var view = ProfileData.TitleViewIndices(ProfileData.UnlockProbeOverrideForTest, null);
            int posStarter = view.IndexOf(starter), posChosen = view.IndexOf(chosen);
            Ok(posStarter >= 0 && posChosen >= 0 && posStarter < 2 && posChosen < 2,
                "B-头衔 部分拥有视图：两条已解锁排最前（招募 pos=" + posStarter + " · 另一条 pos=" + posChosen + " · 总可见=" + view.Count + "）");
            int lockedPos = -1, lockedCanonical = -1;
            for (int p = 0; p < view.Count; p++)
            {
                if (p == posStarter || p == posChosen) continue;
                var it = items[view[p]];
                if (ProfileData.IsTitleUnlocked(it)) continue;
                lockedPos = p; lockedCanonical = view[p]; break;
            }
            Ok(lockedPos >= 0, "B-头衔 夹具里确有未解锁格（pos=" + lockedPos + " · canonical=" + lockedCanonical + "）");
            if (lockedPos < 0) return;
            var lockedItem = items[lockedCanonical];

            var grid = F(tab.transform, "Item Display Panel/Scroll Rect/Item Drawer");
            var cellStarter = F(grid, "TitleDrawer_" + posStarter);
            var cellChosen = F(grid, "TitleDrawer_" + posChosen);
            var cellLocked = F(grid, "TitleDrawer_" + lockedPos);
            Ok(cellStarter != null && cellChosen != null && cellLocked != null,
                "B-头衔 三格真实建出（已装备招募/已解锁另一条/未锁定格 pos=" + lockedPos + "；视口外裁剪仍照旧）");
            if (cellStarter == null || cellChosen == null || cellLocked == null) return;

            // ---- 解锁格：Lock 节点在但关；石板/字不灰 ----
            var lockOpen = F(cellChosen, "Content/Lock");
            var lockStarter = F(cellStarter, "Content/Lock");
            Ok(lockOpen != null && !lockOpen.gameObject.activeSelf && lockStarter != null && !lockStarter.gameObject.activeSelf,
                "B-头衔 已解锁格（含当前装备）`Lock` 节点建了但**不可见**（原版每格 ToggleLock(false)）");

            // ---- 锁定格：Lock 可见 + 正确原版贴图 + 原色；石板/字颜色与解锁格一致 ----
            var lockTr = F(cellLocked, "Content/Lock");
            var lockQ = Q(lockTr);
            Ok(lockTr != null && lockTr.gameObject.activeSelf && lockQ != null,
                "B-头衔 未解锁且非当前格 `Lock` **可见**（TitleDrawerHorizontal.ToggleLock(true) 只 SetActive(lockImage)）｜🧨 不建/恒关 ⇒ 红");
            Ok(lockQ != null && lockQ.Texture != null && lockQ.Texture.name == TitleTab.ArtLockIcon,
                "B-头衔 锁图贴图 = `" + TitleTab.ArtLockIcon + "`（原版 sprite guid 59a52db5… `40K_general_icon_lock_0`；⛔ 不是 WF_Lock_Icon_Simple/40K_general_icon_lock 无_0 的另一张）实得「"
                + (lockQ != null && lockQ.Texture != null ? lockQ.Texture.name : "<无>") + "」");
            Ok(lockQ != null && Mathf.Abs(lockQ.Tint.r - 1f) < 0.01f && Mathf.Abs(lockQ.Tint.g - 1f) < 0.01f && Mathf.Abs(lockQ.Tint.b - 1f) < 0.01f && lockQ.Tint.a > 0.99f,
                "B-头衔 锁图颜色保持 prefab 白 (1,1,1,1)、不灰（TitleDrawer 自己不 SoftDisable）");
            var lockMat = lockQ != null && lockQ.GetComponent<MeshRenderer>() != null && lockQ.GetComponent<MeshRenderer>().sharedMaterial != null
                          ? lockQ.GetComponent<MeshRenderer>().sharedMaterial : null;
            Ok(lockMat != null && lockMat.shader != null && lockMat.shader.name != ImageQuadMaterialModifier.GrayShaderName,
                "B-头衔 锁图材质非 Greyscale（实得 " + (lockMat != null && lockMat.shader != null ? lockMat.shader.name : "<无>") + "）");

            var bgLocked = F(cellLocked, "Content/Background");
            var bgOpen = F(cellChosen, "Content/Background");
            var bqL = Q(bgLocked); var bqO = Q(bgOpen);
            Ok(bqL != null && bqO != null && SameColor(bqL.Tint, bqO.Tint, 0.01f) && bqL.GetComponent<ImageQuadMaterialModifier>() == null
               && bqL.GetComponent<MeshRenderer>() != null && bqL.GetComponent<MeshRenderer>().sharedMaterial != null
               && bqL.GetComponent<MeshRenderer>().sharedMaterial.shader.name != ImageQuadMaterialModifier.GrayShaderName,
                "B-头衔 锁定格石板 `Background` **不灰**：色 " + (bqL != null ? bqL.Tint.ToString() : "<无>") + " = 解锁格色 " + (bqO != null ? bqO.Tint.ToString() : "<无>")
                + "；材质 " + (bqL != null && bqL.GetComponent<MeshRenderer>() != null && bqL.GetComponent<MeshRenderer>().sharedMaterial != null ? bqL.GetComponent<MeshRenderer>().sharedMaterial.shader.name : "<无>") + " 非 Greyscale");
            var lbLocked = F(cellLocked, "Content/Title")?.GetComponent<Label>();
            var lbOpen = F(cellChosen, "Content/Title")?.GetComponent<Label>();
            Ok(lbLocked != null && lbOpen != null && SameColor(lbLocked.color, lbOpen.color, 0.005f) && SameColor(lbLocked.color, new Color(0f, 0f, 0f, 1f), 0.01f),
                "B-头衔 锁定格 `Title` **不灰**：字色 " + (lbLocked != null ? lbLocked.color.ToString() : "<无>") + " = 解锁格 " + (lbOpen != null ? lbOpen.color.ToString() : "<无>") + "（Title Reward 黑字材质口径，未改成灰）");
            // 锁定格内所有图件（含阵营徽记）都不得被锁态灰化
            int greyInLocked = 0, quadsInLocked = 0;
            foreach (var q in cellLocked.GetComponentsInChildren<ImageQuad>(true))
            {
                quadsInLocked++;
                var mod = q.GetComponent<ImageQuadMaterialModifier>();
                var m = q.GetComponent<MeshRenderer>() != null ? q.GetComponent<MeshRenderer>().sharedMaterial : null;
                if ((mod != null && mod.GreyScale) || (m != null && m.shader != null && m.shader.name == ImageQuadMaterialModifier.GrayShaderName)) greyInLocked++;
            }
            Ok(quadsInLocked >= 2 && greyInLocked == 0, "B-头衔 锁定格全部图件（Background/Lock/可选阵营徽 Image/Top 共 " + quadsInLocked + " 个）无任何 Everguild/UI/Greyscale ⇒ 原版只显隐锁图、不灰整格");
            // 锁图层级：晚于石板/标题/阵营徽（队列号最高）
            Ok(lockQ != null && bqL != null && lbLocked != null && lockQ.RenderQueue > bqL.RenderQueue && lockQ.RenderQueue > lbLocked.RenderQueue,
                "B-头衔 锁图队列 " + (lockQ != null ? lockQ.RenderQueue.ToString() : "-") + " > 石板 " + (bqL != null ? bqL.RenderQueue.ToString() : "-")
                + " / 标题 " + (lbLocked != null ? lbLocked.RenderQueue.ToString() : "-") + " ⇒ 压在石板与文字之上（原版 Lock 是 Content 最后一个子件）");

            // ---- 初始：当前装备招募 → InUse、不可点 ----
            var btnLb = F(tab.transform, "Selected Item Panel/Select Avatar Button/Button Text")?.GetComponent<Label>();
            var selHitTr = F(tab.transform, "Selected Item Panel/SelectHit");
            var selHit = selHitTr != null ? selHitTr.GetComponent<WindowButton>() : null;
            string wantInUse = Loc.T(TitleTab.InUseTerm);
            Ok(tab.Selected == starter && btnLb != null && btnLb.Text == wantInUse && selHit != null && !selHit.Interactable,
                "B-头衔 解锁原行为：当前装备招募 ⇒ 按钮「" + (btnLb != null ? btnLb.Text : "<无>") + "」= InUse/正在使用，不可点");

            // ---- 点锁格：可预览（只显隐高亮/换预览大图字），按钮第三态 ----
            var lockHit = F(cellLocked, "Hit")?.GetComponent<WindowButton>();
            Ok(lockHit != null && lockHit.Interactable, "B-头衔 锁格命中区仍可点（ToggleLock 不碰 button/interactable）");
            if (lockHit != null) { lockHit.playClickSound = false; lockHit.Click(); }
            Ok(tab.Selected == lockedCanonical, "B-头衔 点锁格**仍可预览**：Selected=" + tab.Selected + "（期望 " + lockedCanonical + "）");
            var selName = F(tab.transform, "Selected Item Panel/Avatar Name")?.GetComponent<Label>();
            Ok(selName != null && selName.Text == lockedItem.Name, "B-头衔 预览面板显示锁定头衔名「" + (selName != null ? selName.Text : "<无>") + "」");
            Ok(selName != null && Mathf.Abs(selName.color.r - 1f) < 0.01f && Mathf.Abs(selName.color.g - 0.693f) < 0.01f && Mathf.Abs(selName.color.b - 0.00784f) < 0.01f,
                "B-头衔 预览面板文字仍橙金不灰（ProfileItemDisplay.ToggleButton 不加锁灰）");
            // 锁定格高亮被点亮为当前预览，但石板/字仍不灰（Lock仍可见）
            Ok(lockTr != null && lockTr.gameObject.activeSelf && bqL != null && bqL.GetComponent<ImageQuadMaterialModifier>() == null,
                "B-头衔 预览未解锁格后：锁图仍可见、石板仍无灰化组件");
            string wantUnavailable = Loc.T(TitleTab.UnavailableTerm);
            Ok(!string.IsNullOrEmpty(wantUnavailable) && wantUnavailable != TitleTab.UnavailableTerm && btnLb != null && btnLb.Text == wantUnavailable,
                "B-头衔 第三态：未解锁预览「选择」按钮文案 = 官方 `" + TitleTab.UnavailableTerm + "`「" + (btnLb != null ? btnLb.Text : "<无>") + "」（zh 不可用 / en Unavailable）｜🧨 旧实现印 Select ⇒ 红");
            Ok(selHit != null && !selHit.Interactable, "B-头衔 第三态按钮 Interactable=false（不可点）");
            if (selHit != null) { selHit.playClickSound = false; selHit.Click(); }
            tab.ConfirmSelect();
            Ok(ProfileData.TitleIndex == starter, "B-头衔 **不可装备**：点禁用按钮 + 直接 ConfirmSelect 后 TitleIndex 仍 " + ProfileData.TitleIndex + "（=招募 " + starter + "）");

            // ---- 点已解锁另一条：按钮 Select 可用、ConfirmSelect 真装备 ----
            var openHit = F(cellChosen, "Hit")?.GetComponent<WindowButton>();
            if (openHit != null) { openHit.playClickSound = false; openHit.Click(); }
            Ok(tab.Selected == chosen && selName != null && selName.Text == items[chosen].Name, "B-头衔 点已解锁另一条 ⇒ 预览 " + tab.Selected + "「" + (selName != null ? selName.Text : "<无>") + "」");
            string wantSelect = Loc.T(TitleTab.BtnLabelTerm);
            Ok(btnLb != null && btnLb.Text == wantSelect && !string.IsNullOrEmpty(wantSelect) && wantSelect != TitleTab.BtnLabelTerm && selHit != null && selHit.Interactable,
                "B-头衔 解锁可选态：按钮恢复「" + (btnLb != null ? btnLb.Text : "<无>") + "」可点 Interactable=true（原两态不变）");
            tab.ConfirmSelect();
            Ok(ProfileData.TitleIndex == chosen, "B-头衔 解锁原行为：ConfirmSelect 真装备另一条（TitleIndex=" + ProfileData.TitleIndex + " 期望 " + chosen + "）");
        }
        finally
        {
            ProfileData.UnlockProbeOverrideForTest = savedOverride;
            ProfileData.TitleIndex = savedIndex;
            tab.Setup();
            Ok(ProfileData.UnlockProbeOverrideForTest == null && ProfileData.TitleIndex == savedIndex,
                "B-头衔 收尾：解锁探针还原 null（离线全解锁）+ TitleIndex 还原 " + savedIndex + " + 页重建默认树");
        }
        // 默认全解锁：建出来的格 Lock 全 inactive、无灰
        var grid0 = F(tab.transform, "Item Display Panel/Scroll Rect/Item Drawer");
        int cells = grid0 != null ? grid0.childCount : 0, activeLocks = 0, grey0 = 0;
        if (grid0 != null)
            for (int i = 0; i < grid0.childCount; i++)
            {
                var c = grid0.GetChild(i);
                var lk = F(c, "Content/Lock");
                if (lk != null && lk.gameObject.activeSelf) activeLocks++;
                foreach (var mod in c.GetComponentsInChildren<ImageQuadMaterialModifier>(true)) if (mod.GreyScale) grey0++;
            }
        Ok(cells > 0 && activeLocks == 0 && grey0 == 0,
            "B-头衔 默认离线全解锁：可见格 " + cells + " · 激活锁图 " + activeLocks + " · 灰化图件 " + grey0 + " ⇒ 首屏无锁、观感/排序不受影响");
    }

    // ============================================================ C · 战将精通空表（口径/安全降级）
    static void SectionWarlordEmpty()
    {
        var empty = new Dictionary<string, VictoryCounter>();
        var nullVal = new Dictionary<string, VictoryCounter> { { "UM47", null } };
        var logs = new List<string> { "UM47", "UM82" };
        System.Func<string, bool> all = id => id == "UM47" || id == "UM82";
        bool threw = false; ProfileTab.WarlordMasteryView v1 = default(ProfileTab.WarlordMasteryView);
        try { v1 = ProfileTab.ResolveWarlordMastery(empty, logs, all); } catch (System.Exception) { threw = true; }
        Ok(!threw, "C-D4-012 空字典（Count=0）⇒ 复刻 🔶 安全降级**不抛**（原版此处 GetMax→default(null,null)→后段 NRE；不是原版行为）");
        Ok(!v1.Has && string.IsNullOrEmpty(v1.CardId) && v1.Victories == 0 && !v1.CardResolved,
            "C-D4-012 空表视图 = default（Has=false · CardId=null · Victories=0 · CardResolved=false）⇒ UI 把 Badge/ArmyName/Level 全关，只留官方标题「战将精通」；⛔ 不显示伪造的 UM47 立绘/名或「胜利：1」");
        threw = false; var v2 = default(ProfileTab.WarlordMasteryView);
        try { v2 = ProfileTab.ResolveWarlordMastery(nullVal, logs, all); } catch (System.Exception) { threw = true; }
        Ok(!threw && !v2.Has && v2.CardId == null && v2.Victories == 0 && !v2.CardResolved,
            "C-D4-012 全 null Value（原版 selector 直接 NRE）⇒ 复刻同样安全降级、不出假数据");
        threw = false; var v3 = default(ProfileTab.WarlordMasteryView);
        try { v3 = ProfileTab.ResolveWarlordMastery(empty, logs, id => false); } catch (System.Exception) { threw = true; }
        Ok(!threw && !v3.Has, "C-D4-012 空表且卡池为空 ⇒ 仍只走安全降级（不落 UM47 硬编码兜底；UM47 只服务「有有效组但 id 取不到」原版分支）");
        // 有有效组 total=0：仍按原版 Math.Max(total,1)=1（与空表降级区分开；B93S4 E5 同口径）。
        // 实跑订正：原夹具 victoriesById 为空 ⇒ 原版 HighestCardId 得 null（不是 UM82）⇒ GetAsset(null)失败后落 **UM47 硬编码兜底**。
        // 这才是原版「Value 非空」分支的真实两步，分开两条断：
        var zeroEmptyById = new Dictionary<string, VictoryCounter> { { "UM82", new VictoryCounter { totalVictories = 0, victoriesById = new Dictionary<string, int>() } } };
        var v4a = ProfileTab.ResolveWarlordMastery(zeroEmptyById, null, all);
        Ok(v4a.Has && v4a.CardId == "UM47" && v4a.Victories == 1 && v4a.CardResolved,
            "C-D4-012 对照A：有 Value(total=0) 但 victoriesById 空 ⇒ 进入原版非空分支、HighestCardId=null ⇒ id 取不到落 UM47 硬编码兜底（不是空表默认卡；实得 CardId="
            + (v4a.CardId ?? "<null>") + " · Has=" + v4a.Has + " · Victories=" + v4a.Victories + " · Resolved=" + v4a.CardResolved + "）");
        // 真实累计过的组：VictoryCounter 的 victoriesById 至少含该卡自己的 0 计数 ⇒ HighestCardId=UM82，不应再落兜底。
        var zero = new Dictionary<string, VictoryCounter> { { "UM82", new VictoryCounter { totalVictories = 0, victoriesById = new Dictionary<string, int> { { "UM82", 0 } } } } };
        var v4 = ProfileTab.ResolveWarlordMastery(zero, null, all);
        Ok(v4.Has && v4.CardId == "UM82" && v4.Victories == 1 && v4.CardResolved,
            "C-D4-012 对照B：有 Value(total=0) 且 victoriesById={UM82:0} ⇒ 原版非空展示分支取该组最高卡 UM82 + Math.Max(0,1)=1（不落默认UM47；实得 CardId="
            + (v4.CardId ?? "<null>") + " · Has=" + v4.Has + " · Victories=" + v4.Victories + " · Resolved=" + v4.CardResolved + "）");
    }

    // ============================================================ F · 会话450：成就里程碑 Toast 写口收口（账号域）
    // 被测：ProfileData.SetAchievementValueAtLeast / SetAchievementValue / AddAchievementValue 三个写口 + 播种口 RecordCardPoolCollectedOnce。
    // 期望文案来自官方词条（Loc.T("Achievements/Title/Ach_1") / "Achievements/NewAchievementMessage"），档位阈值来自资产（ProfileData.Achievements）。
    // 线程模型：批处理单线程；先快照 `_achProgress/_achHighest` 两个私有表，finally 原样放回（不污染后续断言/玩家档）。
    static void SectionAchievementWriteToast()
    {
        const string Aid = "Ach_1";          // 5 档（阈值运行期从资产读，不写死）
        const string SeedId = "Ach_24";      // 全解锁播种（卡池收集）
        const string UnknownId = "Ach_S450_NotExist";
        var a = ProfileData.AchievementById(Aid);
        if (!Ok(a != null && a.Thresholds != null && a.Thresholds.Length >= 3,
                "F0 前提：成就 " + Aid + " 存在且至少 3 档阈值（实得 " + (a != null && a.Thresholds != null ? a.Thresholds.Length : 0) + " 档；不足则下面跨档断言会空转）"))
            return;
        int thr1 = a.Thresholds[0], thr2 = a.Thresholds[1], thr3 = a.Thresholds[2];
        string title = Loc.T(AchievementMilestoneToast.TermTitlePrefix + Aid);
        string fmt = Loc.T(AchievementMilestoneToast.TermMessage);
        if (!Ok(!string.IsNullOrEmpty(title) && title != AchievementMilestoneToast.TermTitlePrefix + Aid
                && !string.IsNullOrEmpty(fmt) && fmt != AchievementMilestoneToast.TermMessage,
                "F0 前提：官方词条 称号「" + title + "」/ 格式「" + fmt + "」在（否则文案断言测的是空串档）"))
            return;
        System.Func<int, string> want = tier => string.Format(fmt, title + " " + tier);
        string medal1 = "40k_Achievements_icon_medal1", medal2 = "40k_Achievements_icon_medal2", medal3 = "40k_Achievements_icon_medal3";

        ProfileData.AchievementValue(Aid);          // 确保 EnsureSave 已把 `_achProgress/_achHighest` 两张表建出来（本段单独跑也成立）
        var snapCur = SnapshotAchMap("_achProgress");
        var snapHigh = SnapshotAchMap("_achHighest");
        Ok(snapCur != null && snapHigh != null, "F0 前提：拿到 ProfileData 私有成就表 `_achProgress/_achHighest` 快照（用于 finally 原样还原）");
        int[] outerThr = a.Thresholds;
        string oldPath = ProfileData.SavePathOverrideForTest, oldRoot = SaveCenter.OverrideRoot;
        string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wf_s450_ach_toast_" + System.Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(tmp, "live"));
        string restoreMsg = "";
        try
        {
            // 存档口隔离到临时路径（批处理本来不落盘；非批处理宿主也不碰玩家真档）
            ProfileData.SavePathOverrideForTest = System.IO.Path.Combine(tmp, "profile.json");
            SaveCenter.OverrideRoot = System.IO.Path.Combine(tmp, "live");
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            var tn = ToastNotifications.Instance;

            // ---- 起点：Aid current = 0（下调不弹；随后清零计数）----
            ProfileData.SetAchievementValue(Aid, 0);
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            Ok(ProfileData.AchievementValue(Aid) == 0 && AchievementMilestoneToast.FiredCount == 0,
               "F0b 起点 " + Aid + " current=0 · FiredCount=0（期望阈值 " + thr1 + "/" + thr2 + "/" + thr3 + "…）");

            // ---- F1 SetAchievementValueAtLeast：0 → thr1 跨首档 ⇒ 恰 1 条，文案/勋章正确 ----
            ProfileData.SetAchievementValueAtLeast(Aid, thr1);
            Ok(ProfileData.AchievementValue(Aid) == thr1 && AchievementMilestoneToast.FiredCount == 1
               && AchievementMilestoneToast.LastText == want(1) && AchievementMilestoneToast.LastIconArt == medal1,
               "F1 SetAchievementValueAtLeast 0→" + thr1 + " 跨首档 ⇒ FiredCount=" + AchievementMilestoneToast.FiredCount
               + " · 文案「" + (AchievementMilestoneToast.LastText ?? "<null>") + "」（期望「" + want(1) + "」）· 勋章 " + (AchievementMilestoneToast.LastIconArt ?? "<null>"));

            // ---- F2 同值 / 更小 ⇒ 不写不弹 ----
            ProfileData.SetAchievementValueAtLeast(Aid, thr1);
            ProfileData.SetAchievementValueAtLeast(Aid, thr1 - 1);
            ProfileData.SetAchievementValueAtLeast(Aid, 0);
            Ok(ProfileData.AchievementValue(Aid) == thr1 && AchievementMilestoneToast.FiredCount == 1,
               "F2 AtLeast 同值(" + thr1 + ")/更小(" + (thr1 - 1) + "、0) ⇒ 不写不弹：值仍 " + ProfileData.AchievementValue(Aid)
               + " · FiredCount=" + AchievementMilestoneToast.FiredCount + "（期望 1）");

            // ---- F3 大跳 thr1 → thr3：连跨第 2、3 档 ⇒ 每档一条（+2），末条 = 第 3 档 ----
            int f3Before = AchievementMilestoneToast.FiredCount;
            ProfileData.SetAchievementValueAtLeast(Aid, thr3);
            Ok(ProfileData.AchievementValue(Aid) == thr3 && AchievementMilestoneToast.FiredCount == f3Before + 2
               && AchievementMilestoneToast.LastText == want(3) && AchievementMilestoneToast.LastIconArt == medal3,
               "F3 AtLeast 大跳 " + thr1 + "→" + thr3 + " 连跨第2/3档 ⇒ 每档一条 +2（FiredCount " + f3Before + "→" + AchievementMilestoneToast.FiredCount
               + "）· 末条「" + (AchievementMilestoneToast.LastText ?? "<null>") + "」/ " + (AchievementMilestoneToast.LastIconArt ?? "<null>"));
            if (tn != null)
            {
                tn.Step(0.02f);   // 批处理没有帧循环 ⇒ 自己泵一拍把 Schedule 队列排空（同 E13 D3）
                Ok(tn.ScheduledCount == 0 && tn.LiveCount == 3 && tn.LastShownType == ToastNotifications.ToastNotificationType.Achievement && tn.LastShownText == want(3),
                   "F3b 真实通道：排空后 3 条各自成为独立在飞 Toast（LiveCount=" + tn.LiveCount + " · Scheduled=" + tn.ScheduledCount
                   + "）· 末条类型=" + tn.LastShownType + " · 文本「" + (tn.LastShownText ?? "<null>") + "」⇒ 大跳不是只弹一条/不重复弹");
                ToastNotifications.ClearLive();
            }
            else Debug.LogWarning(P + "F3b 跳过：`ToastNotifications.Instance` 为 null（通道本身已由 E13 D3 断言）");

            // ---- F4 AddAchievementValue 旧行为：下调不弹；每次真实累加只弹一次，不因收口重复 ----
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            ProfileData.SetAchievementValue(Aid, 0);
            Ok(ProfileData.AchievementValue(Aid) == 0 && AchievementMilestoneToast.FiredCount == 0,
               "F4a SetAchievementValue 下调 " + thr3 + "→0：不弹（FiredCount=" + AchievementMilestoneToast.FiredCount + "；只涨不落）");
            ProfileData.AddAchievementValue(Aid, thr1);
            Ok(ProfileData.AchievementValue(Aid) == thr1 && AchievementMilestoneToast.FiredCount == 1
               && AchievementMilestoneToast.LastText == want(1) && AchievementMilestoneToast.LastIconArt == medal1,
               "F4b AddAchievementValue 0→" + thr1 + " 跨首档 ⇒ 恰 1 条（FiredCount=" + AchievementMilestoneToast.FiredCount + " · 文案「"
               + (AchievementMilestoneToast.LastText ?? "<null>") + "」）⇒ 与收口前旧行为一致、无重复触发");
            ProfileData.AddAchievementValue(Aid, thr2 - thr1);
            Ok(ProfileData.AchievementValue(Aid) == thr2 && AchievementMilestoneToast.FiredCount == 2
               && AchievementMilestoneToast.LastText == want(2) && AchievementMilestoneToast.LastIconArt == medal2,
               "F4c AddAchievementValue 再 +" + (thr2 - thr1) + " 跨第2档 ⇒ 累计 2 条（实得 " + AchievementMilestoneToast.FiredCount + "）· 文案「"
               + (AchievementMilestoneToast.LastText ?? "<null>") + "」/ " + (AchievementMilestoneToast.LastIconArt ?? "<null>")
               + " ⇒ 每次只弹一次（RaiseAchievementHighest 不弹 + 写口只调一次）");

            // ---- F5 SetAchievementValue 直写口：同样覆盖跨档/不弹/大跳多档 ----
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            ProfileData.SetAchievementValue(Aid, 0);
            AchievementMilestoneToast.ResetForTest();
            ProfileData.SetAchievementValue(Aid, thr1);
            Ok(ProfileData.AchievementValue(Aid) == thr1 && AchievementMilestoneToast.FiredCount == 1
               && AchievementMilestoneToast.LastText == want(1) && AchievementMilestoneToast.LastIconArt == medal1,
               "F5a SetAchievementValue 0→" + thr1 + " 跨首档 ⇒ FiredCount=" + AchievementMilestoneToast.FiredCount + " · 文案「"
               + (AchievementMilestoneToast.LastText ?? "<null>") + "」· 勋章 " + (AchievementMilestoneToast.LastIconArt ?? "<null>"));
            ProfileData.SetAchievementValue(Aid, thr1);
            ProfileData.SetAchievementValue(Aid, thr1 - 1);
            Ok(ProfileData.AchievementValue(Aid) == thr1 - 1 && AchievementMilestoneToast.FiredCount == 1,
               "F5b SetAchievementValue 同值(" + thr1 + ")/下调(" + (thr1 - 1) + ") ⇒ 不再弹（FiredCount 仍 " + AchievementMilestoneToast.FiredCount + " · 值 " + ProfileData.AchievementValue(Aid) + "）");
            AchievementMilestoneToast.ResetForTest();
            ProfileData.SetAchievementValue(Aid, 0);
            Ok(ProfileData.AchievementValue(Aid) == 0 && AchievementMilestoneToast.FiredCount == 0,
               "F5c SetAchievementValue 再下调 →0 仍不弹（FiredCount=" + AchievementMilestoneToast.FiredCount + "）");
            ProfileData.SetAchievementValue(Aid, thr3);
            Ok(ProfileData.AchievementValue(Aid) == thr3 && AchievementMilestoneToast.FiredCount == 3
               && AchievementMilestoneToast.LastText == want(3) && AchievementMilestoneToast.LastIconArt == medal3,
               "F5d SetAchievementValue 0→" + thr3 + " 大跳连跨 3 档（" + thr1 + "/" + thr2 + "/" + thr3 + "）⇒ 每档一条共 3 条（FiredCount="
               + AchievementMilestoneToast.FiredCount + "）· 末条「" + (AchievementMilestoneToast.LastText ?? "<null>") + "」/ " + (AchievementMilestoneToast.LastIconArt ?? "<null>"));

            // ---- F6 启动/全解锁播种：RecordCardPoolCollectedOnce 走静默口（值照写、不弹）----
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            ProfileData.SetAchievementValue(SeedId, 0);
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            var seedA = ProfileData.AchievementById(SeedId);
            int delta = ProfileData.RecordCardPoolCollectedOnce();
            int seedVal = ProfileData.AchievementValue(SeedId);
            int seedTiers = seedA != null && seedA.Thresholds != null ? seedA.Thresholds.Length : 0;
            int seedTop = seedTiers > 0 ? seedA.Thresholds[seedTiers - 1] : int.MaxValue;
            Ok(seedTiers > 0 && delta > 0 && seedVal >= seedTop && seedVal >= delta,
               "F6a 播种确实发生：RecordCardPoolCollectedOnce 把 " + SeedId + " 由 0 抬到 " + seedVal + "（Δ" + delta + " · 已越过全部 "
               + seedTiers + " 档阈值，最高档 " + seedTop + "）");
            Ok(AchievementMilestoneToast.FiredCount == 0 && AchievementMilestoneToast.LastText == null,
               "F6b 启动/全解锁播种不误弹：跨满 " + seedTiers + " 档但 FiredCount=" + AchievementMilestoneToast.FiredCount
               + " · LastText=" + (AchievementMilestoneToast.LastText ?? "<null>") + "（Seed 路径走 notify=false 静默核心口）");
            int delta2 = ProfileData.RecordCardPoolCollectedOnce();
            Ok(delta2 == 0 && ProfileData.AchievementValue(SeedId) == seedVal && AchievementMilestoneToast.FiredCount == 0,
               "F6c 重复调用幂等：Δ2=0 · 值仍 " + ProfileData.AchievementValue(SeedId) + " · FiredCount 仍 " + AchievementMilestoneToast.FiredCount);

            // ---- F7 无 achievement（未知 id / null）不炸、不弹 ----
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            bool threw = false; string err = null;
            try
            {
                AchievementMilestoneToast.OnValueChanged(null, 0, 10);
                AchievementMilestoneToast.OnValueChanged("", 0, 10);
                AchievementMilestoneToast.OnValueChanged(Aid, 0, 0);
                ProfileData.SetAchievementValueAtLeast(UnknownId, 5000);
                ProfileData.AddAchievementValue(UnknownId, 100);
                ProfileData.SetAchievementValue(UnknownId, 9000);
            }
            catch (System.Exception e) { threw = true; err = e.GetType().Name + " " + e.Message; }
            Ok(!threw && AchievementMilestoneToast.FiredCount == 0 && ProfileData.AchievementValue(UnknownId) == 9000,
               "F7 无 achievement（未知 id「" + UnknownId + "」/ null / 空串）⇒ 三个写口照写不抛、Toast 守卫跳过：threw=" + threw
               + (err != null ? "（" + err + "）" : "") + " · FiredCount=" + AchievementMilestoneToast.FiredCount + " · 未知 id 值=" + ProfileData.AchievementValue(UnknownId));

            // ---- F8 Thresholds == null / 空表 ⇒ 写口照写不抛、不弹 ----
            int[] savedThr = a.Thresholds;
            threw = false; err = null;
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            ProfileData.SetAchievementValue(Aid, 0);
            AchievementMilestoneToast.ResetForTest();
            try
            {
                a.Thresholds = null;
                ProfileData.SetAchievementValueAtLeast(Aid, thr1);
                int mid = ProfileData.AchievementValue(Aid);
                ProfileData.AddAchievementValue(Aid, 10);
                a.Thresholds = new int[0];
                ProfileData.SetAchievementValue(Aid, thr2);
                Ok(mid == thr1, "F8a Thresholds=null 时 AtLeast 仍真实写入（0→" + mid + "），只是不弹");
            }
            catch (System.Exception e) { threw = true; err = e.GetType().Name + " " + e.Message; }
            finally { a.Thresholds = savedThr; }
            Ok(!threw && a.Thresholds == savedThr && ProfileData.AchievementValue(Aid) == thr2 && AchievementMilestoneToast.FiredCount == 0,
               "F8b Thresholds=null / 空表 ⇒ 写口不抛、进度照写（末值 " + ProfileData.AchievementValue(Aid) + "）、不弹：threw=" + threw
               + (err != null ? "（" + err + "）" : "") + " · FiredCount=" + AchievementMilestoneToast.FiredCount + " · 阈值已还原");
            restoreMsg = "快照已还原";
        }
        finally
        {
            RestoreAchMap("_achProgress", snapCur);
            RestoreAchMap("_achHighest", snapHigh);
            if (a != null) a.Thresholds = outerThr;              // 阈值表按原引用还原（含 F8 中途抛异常的兜底）
            AchievementMilestoneToast.ResetForTest();
            ToastNotifications.ClearLive();
            ProfileData.SavePathOverrideForTest = oldPath;
            SaveCenter.OverrideRoot = oldRoot;
            try { if (System.IO.Directory.Exists(tmp)) System.IO.Directory.Delete(tmp, true); } catch { }
        }
        int wantAid = 0; if (snapCur != null) snapCur.TryGetValue(Aid, out wantAid);
        var curNow = AchMapForTest("_achProgress");
        bool restored = snapCur != null && curNow != null && curNow.Count == snapCur.Count;
        if (restored) foreach (var kv in snapCur) { int v; if (!curNow.TryGetValue(kv.Key, out v) || v != kv.Value) { restored = false; break; } }
        Ok(restored && ProfileData.AchievementValue(Aid) == wantAid && ProfileData.AchievementValue(UnknownId) == 0
           && a.Thresholds == outerThr && AchievementMilestoneToast.FiredCount == 0,
           "F9 收尾：" + restoreMsg + "（`_achProgress/_achHighest` 与原快照逐条一致=" + restored + " · " + Aid + "=" + ProfileData.AchievementValue(Aid)
           + " · 未知 id 已清除=" + (ProfileData.AchievementValue(UnknownId) == 0) + " · 阈值表原引用还原=" + (a.Thresholds == outerThr) + " · 计数清零 · 临时档删除）");
    }

    static Dictionary<string, int> AchMapForTest(string field)
    {
        var fi = typeof(ProfileData).GetField(field, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        return fi != null ? fi.GetValue(null) as Dictionary<string, int> : null;
    }

    static Dictionary<string, int> SnapshotAchMap(string field)
    {
        var m = AchMapForTest(field);
        return m != null ? new Dictionary<string, int>(m) : null;
    }

    static void RestoreAchMap(string field, Dictionary<string, int> snap)
    {
        var m = AchMapForTest(field);
        if (m == null || snap == null) return;
        m.Clear();
        foreach (var kv in snap) m[kv.Key] = kv.Value;
    }

    // ============================================================ 小工具
    static string LabelText(Transform t)
    {
        if (t == null) return null;
        var lb = t.GetComponent<Label>();
        return lb != null ? lb.Text : null;
    }

    static bool Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "OK   " + msg); return true; }
        Fail++; Debug.LogError(P + "FAIL " + msg); return false;
    }

    static void Near(float got, float want, float tol, string msg)
    {
        Ok(Mathf.Abs(got - want) <= tol, msg + "（实得 " + got.ToString("F5") + " / 期望 " + want.ToString("F5") + " ±" + tol.ToString("F4") + "）");
    }

    static bool NearF(float a, float b, float tol) { return Mathf.Abs(a - b) <= tol; }
    static string F3(float v) { return v.ToString("F3"); }

    static bool SameColor(Color a, Color b, float tol)
    {
        return Mathf.Abs(a.r - b.r) <= tol && Mathf.Abs(a.g - b.g) <= tol && Mathf.Abs(a.b - b.b) <= tol && Mathf.Abs(a.a - b.a) <= tol;
    }

    static bool ChainOn(GameObject go, Transform top)
    {
        if (go == null || top == null) return false;
        var t = go.transform;
        while (t != null && t != top) { if (!t.gameObject.activeSelf) return false; t = t.parent; }
        return t == top;
    }

    static Transform F(Transform root, string path)
    {
        if (root == null || string.IsNullOrEmpty(path)) return null;
        var cur = root;
        var seg = path.Split('/');
        for (int s = 0; s < seg.Length; s++)
        {
            Transform next = null;
            for (int i = 0; i < cur.childCount; i++)
            {
                var c = cur.GetChild(i);
                if (c != null && c.name == seg[s]) { next = c; break; }
            }
            if (next == null) return null;
            cur = next;
        }
        return cur;
    }

    static ImageQuad Q(Transform t)
    {
        if (t == null) return null;
        var q = t.GetComponent<ImageQuad>();
        return q != null ? q : t.GetComponentInChildren<ImageQuad>(true);
    }

    static bool Center(ImageQuad q, out float cx, out float cy)
    {
        cx = cy = 0f;
        float x1, y1, x2, y2;
        if (!MenuDraw.QuadRectPx(q, out x1, out y1, out x2, out y2)) return false;
        cx = (x1 + x2) * 0.5f; cy = (y1 + y2) * 0.5f; return true;
    }

    /// <summary>量一个已建节点/图件的设计矩形：ImageQuad 走 `MenuDraw.QuadRectPx`（实绘材质宽高×108）；纯容器/Label 走 RectTransform
    /// 的 sizeDelta×108 + `MenuCheck.DesignPx`。返回 false = 节点不在或量不到（⛔ 不当 0 参与比较）。</summary>
    static bool TryRect(Transform t, out float x1, out float y1, out float x2, out float y2)
    {
        x1 = y1 = x2 = y2 = 0f;
        if (t == null) return false;
        var q = t.GetComponent<ImageQuad>();
        if (q != null) return MenuDraw.QuadRectPx(q, out x1, out y1, out x2, out y2);
        var rt = t as RectTransform;
        if (rt == null) return false;
        const float K = LayoutSpace.DesignPxH / LayoutSpace.DesignHeight;   // 108
        float w = rt.rect.width * K, h = rt.rect.height * K;
        if (!(w > 0.0001f) || !(h > 0.0001f)) return false;
        Vector2 c = MenuCheck.DesignPx(t);
        x1 = c.x - w * 0.5f; x2 = c.x + w * 0.5f; y1 = c.y - h * 0.5f; y2 = c.y + h * 0.5f;
        return true;
    }

    /// <summary>Label 在复刻本工程是裸 `Transform`（`Label.Create` 非 uGUI 档，无 RectTransform/无框尺寸可读）⇒ 只量其**实际节点中心**
    /// `MenuCheck.DesignPx` 是否落在原版运行框中心；框的四条边由纯公式/其它有矩形的节点（RankTitleBG/Quad/Node）钉住。</summary>
    static void CenterAt(string label, Transform t, float wx1, float wy1, float wx2, float wy2, float tol, string basis)
    {
        if (t == null) { Ok(false, label + "：Label 节点不在"); return; }
        Vector2 c = MenuCheck.DesignPx(t);
        float ex = (wx1 + wx2) * 0.5f, ey = (wy1 + wy2) * 0.5f;
        Ok(NearF(c.x, ex, tol) && NearF(c.y, ey, tol),
            label + " 节点中心 (" + F3(c.x) + "," + F3(c.y) + ") · 期望 (" + F3(ex) + "," + F3(ey) + ") ±" + tol.ToString("F2") + " · " + basis);
    }

    static void Box(string label, ImageQuad q, float wx1, float wy1, float wx2, float wy2, float tol, string basis)
    {
        if (q == null) { Ok(false, label + "：quad 不在（期望 (" + F3(wx1) + "," + F3(wy1) + ")→(" + F3(wx2) + "," + F3(wy2) + ")）"); return; }
        float x1, y1, x2, y2;
        if (!MenuDraw.QuadRectPx(q, out x1, out y1, out x2, out y2)) { Ok(false, label + "：MenuDraw.QuadRectPx 量不到"); return; }
        bool ok = NearF(x1, wx1, tol) && NearF(y1, wy1, tol) && NearF(x2, wx2, tol) && NearF(y2, wy2, tol);
        Ok(ok, label + " 实绘矩形 (" + F3(x1) + "," + F3(y1) + ")→(" + F3(x2) + "," + F3(y2) + ") ×"
            + F3(x2 - x1) + "×" + F3(y2 - y1) + " · 期望 (" + F3(wx1) + "," + F3(wy1) + ")→(" + F3(wx2) + "," + F3(wy2) + ") ±" + tol.ToString("F2")
            + " · " + basis);
    }

    static void Box(string label, Transform t, float wx1, float wy1, float wx2, float wy2, float tol, string basis)
    {
        if (t == null) { Ok(false, label + "：节点不在（期望 (" + F3(wx1) + "," + F3(wy1) + ")→(" + F3(wx2) + "," + F3(wy2) + ")）"); return; }
        float x1, y1, x2, y2;
        if (!TryRect(t, out x1, out y1, out x2, out y2))
        {
            Ok(false, label + "：量不到矩形（节点在，但不是 ImageQuad/RectTransform 或无尺寸）");
            return;
        }
        bool ok = NearF(x1, wx1, tol) && NearF(y1, wy1, tol) && NearF(x2, wx2, tol) && NearF(y2, wy2, tol);
        Ok(ok, label + " 运行矩形 (" + F3(x1) + "," + F3(y1) + ")→(" + F3(x2) + "," + F3(y2) + ") ×"
            + F3(x2 - x1) + "×" + F3(y2 - y1) + " · 期望 (" + F3(wx1) + "," + F3(wy1) + ")→(" + F3(wx2) + "," + F3(wy2) + ") ±" + tol.ToString("F2")
            + " · " + basis);
    }
}
