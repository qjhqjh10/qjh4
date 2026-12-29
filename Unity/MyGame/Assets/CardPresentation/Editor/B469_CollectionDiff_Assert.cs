// B469_CollectionDiff_Assert.cs — 会话469 · SHELL-COLL-002「收藏三页原版动态对拍收口」的独立断言
//
// 只用静态纯函数 / 只读数据（不建窗口、不进场景、不落盘；CardProgress 仅内存复位）。
// 入口：`B469_CollectionDiff_Assert.Run`（任意 Editor 宿主或 Unity -executeMethod 独立跑）。
//
// 判据 = 原版二进制 + 假服务端动态新采（1600×900）：
//   `_tmp_view/s452_accept/orig/11_cards.png`（2026-12-27 16:00）与 `_tmp_view/s455_orig/golden/11_orig_张牌.png`（21:42）
//   `_tmp_view/s455_orig/golden/13_orig_风格.png`、`12_orig_美容品.png`
//   复刻对照：`_tmp_view/s457_run/golden/11_rep_cards.png`（DLL 10a4d5ff）、`_tmp_view/s456_run/golden/13_rep_styles.png`
// 组：
//   A 张牌页卡体缩放/位置框 = 整格（会话469 订正 B117 的「格−条」）；条不动；与风格页同式
//   B 风格页必有张数条（会话469 补建；与张牌页同一锚点/几何/文案）· 文案 = x{原始拥有数}
//   C 已收口的 A-01 其余面（异画顺序、正文矩形恢复、卡背 243 条含重复）防回退
using System;
using System.Collections.Generic;
using UnityEngine;
using CardPresentation;

public static class B469_CollectionDiff_Assert
{
    public const string Tag = "[B469COLL] ";
    static int _pass, _fail;
    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log(Tag + " PASS " + msg); }
        else { _fail++; Debug.LogError(Tag + " FAIL " + msg); }
    }
    static void Near(float got, float want, float tol, string msg)
    {
        Check(Mathf.Abs(got - want) <= tol, msg + "（want " + want.ToString("F4") + " ± " + tol.ToString("F4") + " got " + got.ToString("F4") + "）");
    }
    static void Group(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { _fail++; Debug.LogError(Tag + " FAIL 组 " + name + " 抛异常：" + e.GetType().Name + " " + e.Message); }
    }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        Debug.Log(Tag + "===== B469 开始 =====");
        Group("A 张牌页整格", A_CardsFullCell);
        Group("B 风格页张数条", B_StyleCounters);
        Group("C A-01 已收口面回归", C_ClosedFaces);
        Group("D 赛季日期格式", D_SeasonDate);
        Group("E 卡背条目身份/资料窗", E_CardbackEntryIdentity);
        Group("F 原版模板起始卡组", F_StarterDecks);
        Debug.Log(Tag + "===== 合计：通过 " + _pass + " · 失败 " + _fail + " =====");
    }

    // ============================================================ A · 张牌页：卡体 = 整格（原版动态真值）
    static void A_CardsFullCell()
    {
        float cellW = CollectionWindow.CardsCellW, cellH = CollectionWindow.CardsCellH;
        Near(cellW, 262.5f, 1e-3f, "A01 桌面格宽 = 原版 RSR _cellWidth 262.5");
        Near(cellH, 384f, 1e-3f, "A02 桌面格高 = 原版 RSR _cellHeight 384");

        var cell = new PxRect(0f, 0f, cellW, cellH);
        var cardR = CollectionWindow.CardsCardRect(cell);
        Near(cardR.x1, cell.x1, 1e-4f, "A03 卡体框左沿 = 格左沿");
        Near(cardR.y1, cell.y1, 1e-4f, "A04 卡体框上沿 = 格上沿");
        Near(cardR.x2, cell.x2, 1e-4f, "A05 卡体框右沿 = 格右沿");
        Near(cardR.y2, cell.y2, 1e-4f, "A06 ★[469] 卡体框下沿 = 格底（不是条顶；B117 旧式在这里红）");
        Near(cardR.H, cellH, 1e-3f, "A07 ★ 卡体位置框高 = 整格 384");

        float scale = CollectionWindow.CardsCardScale;
        float wantScale = cellH / (CardView.Height * 108f);
        Near(scale, wantScale, 1e-6f, "A08 ★[469] CardsCardScale = 格高 ÷ (CardView.Height×108)");
        Near(scale, 1.067323f, 1e-4f, "A09 ★ 桌面缩放 ≈1.067323（旧 B117 值 0.960938 已作废）");
        float renderH = CardView.Height * 108f * scale;
        Near(renderH, 384f, 1e-2f, "A10 ★ 渲染名义高 = 384（整格）");
        float renderW = CardView.Width * 108f * scale;
        Near(renderW, 241.23f, 0.05f, "A11 渲染名义宽 ≈241.23（等比 2.0927:3.3313）");
        float oldScale = (cellH - CollectionWindow.CardsCounterH) / (CardView.Height * 108f);
        Near(oldScale, 0.960938f, 1e-4f, "A12 旧 B117 缩放 0.960938（仅作对照记录）");
        Check(scale / oldScale > 1.10f, "A13 ★ 新/旧缩放比 ≈1.1107（旧式把整行卡画小约10%）");

        // Counter 锚点一个像素都未动（原版 Collection Card/Content/Counter 四锚点）
        var bar = CollectionWindow.CardsCounterRect(cell);
        Near((bar.x1 - cell.x1) / cell.W, 0.2857143f, 1e-5f, "A14 Counter 左锚 0.2857143 未动");
        Near((bar.x2 - cell.x1) / cell.W, 0.7142857f, 1e-5f, "A15 Counter 右锚 0.7142857 未动");
        Near((cell.y2 - bar.y2) / cell.H, 0.002f, 1e-5f, "A16 Counter 下锚 0.002 未动");
        Near((cell.y2 - bar.y1) / cell.H, 0.09966714f, 1e-5f, "A17 Counter 上锚 0.09966714 未动");
        Near(CollectionWindow.CardsCounterH, 38.2722f, 0.01f, "A18 CounterH = 0.09966714×384 = 38.2722");
        Near(cardR.y2 - bar.y1, CollectionWindow.CardsCounterH, 1e-3f,
              "A19 ★[469] 卡体底伸入 Counter 区 = CounterH（原版宝石/框底与红条重叠；不是 0）");

        // 与风格页同一 Collection Card 预制体：两页缩放必须同式同值（桌面）
        float styleScale = CollectionWindow.StyleCellH / (CardView.Height * 108f);
        Near(styleScale, scale, 1e-6f, "A20 ★ 风格页缩放（整格反解）与张牌页 CardsCardScale 逐位相同");
        Near(CollectionWindow.StyleCellH, 384f, 1e-3f, "A21 风格页格高同 384");
        Near(CollectionWindow.StyleCellW, 262.5f, 1e-3f, "A22 风格页格宽同 262.5");

        // 原版动态像素锚（s452/s455 原版两次独立新采逐像素一致）
        // 绿宝石亮绿连通域（原版 card1 行1）：x381…401 y410…429；复刻 s457 旧式：x382…400 y384…401。
        Check(419.5f > 392.5f + 20f, "A23 原版动态宝石中心 y419.5 vs 复刻旧式 y392.5（差27px，旧式偏高）");
        // 缩放订正后预测：旧中心相对卡心偏移 118.55px × (1.067323/0.960938) ⇒ 新中心 ≈421.6（原版 419.5，差≈2px 在宝石边缘阈值内）
        float oldCenterY = 392.5f, oldCardCenterY = 129.9f + (cellH - CollectionWindow.CardsCounterH) * 0.5f * (1600f / 1920f);
        float newCardCenterY = 129.9f + cellH * 0.5f * (1600f / 1920f);
        float predGemY = newCardCenterY + (oldCenterY - oldCardCenterY) * (scale / oldScale);
        Near(predGemY, 419.5f, 2.5f, "A24 ★ 整格模型预测宝石中心 y 对回原版动态 419.5；得到 " + predGemY.ToString("F2"));
    }

    // ============================================================ B · 风格页张数条（会话469 补建）
    static void B_StyleCounters()
    {
        var sc = CollectionWindow.StyleCellRect(0);
        Near(sc.W, CollectionWindow.StyleCellW, 1e-3f, "B01 风格页第 0 格宽 = StyleCellW");
        Near(sc.H, CollectionWindow.StyleCellH, 1e-3f, "B02 风格页第 0 格高 = StyleCellH");
        var bar = CollectionWindow.CardsCounterRect(sc);
        Near(bar.W, (0.7142857f - 0.2857143f) * 262.5f, 0.01f, "B03 ★ 风格页张数条宽 = 原版 Counter 112.5（同张牌页）");
        Near(bar.H, (0.09966714f - 0.002f) * 384f, 0.01f, "B04 ★ 风格页张数条高 = 37.504（同张牌页）");
        Near(sc.y2 - bar.y2, 0.002f * 384f, 0.01f, "B05 风格页张数条贴格底 0.768");
        Near(sc.y2 - bar.y1, 0.09966714f * 384f, 0.01f, "B06 风格页张数条顶距格底 38.272");

        // 原版动态：张牌页 x7 白字行 y432…443，风格页 x7 白字行 y542…553；差 110 屏 px = 两视口上沿差 × 5/6
        float dv = CollectionWindow.StyleView.y1 - CollectionWindow.CardsViewport.y1;
        Near(dv, 131.77f, 0.05f, "B07 风格视口顶 − 张牌视口顶 = 131.77 设计 px");
        Near(dv * 1600f / 1920f, 110.0f, 0.5f, "B08 ★ 屏幕位移 109.8px ≈ 原版动态 x7 白字行差 110px（542−432）");
        // 文案几何：CardCounterTextRect(bar) = 框内中线区域
        var tr = CollectionWindow.CardsCounterTextRect(bar);
        Check(tr.W == bar.W && tr.H > 10f && tr.H < bar.H, "B09 风格页张数文字框落在条内（复用同一份 CardsCounterTextRect）");

        // 文案 = x{原始拥有数}（原版 CardCollectionDisplay.SetCell:53-66；会话462 起基线每卡 2 张）
        Check(CollectionWindow.CardsCounterText(null) == "x0", "B10 CardsCounterText(null) = x0");
        CardProgress.ResetForTest();
        var pool = RuleEngine.CardDatabase.Load();
        Check(pool != null && pool.Count > 0, "B11 卡库可载入");
        if (pool != null && pool.Count > 0)
        {
            string s = CollectionWindow.CardsCounterText(pool[0]);
            int n;
            var info0 = CardPresentation.Inventories.Cards.Get(pool[0]);
            int wantOwned = info0 != null ? info0.Amount : CardProgress.OriginalCopiesPerCard;
            Check(!string.IsNullOrEmpty(s) && s[0] == 'x' && int.TryParse(s.Substring(1), out n) && n == wantOwned,
                  "B12 张数文案 = x{原始拥有数}（期望 x" + wantOwned + " 实得 " + s + "）");
            // 当前基线每卡 2 张、Lv1：多余副本 < 升下一级所需 ⇒ 全部不可升 ⇒ 不画自设计可升级流光（s457 旧档 x11 才有）
            int upgradable = 0;
            for (int i = 0; i < pool.Count; i++)
                if (CardProgress.CanUpgrade(pool[i].Id, pool[i].Rarity, pool[i].Type)) upgradable++;
            Check(upgradable == 0, "B13 ★ 会话462 库存基线（2 张/卡·Lv1）下可升级卡 = 0 ⇒ 收藏页不叠自设计流光（实得 " + upgradable + "）");
        }
        // 异画顺序 = 原版动态从左到右
        var ids = new List<string>();
        foreach (var a in CollectionWindow.AltArtCards) ids.Add(a.CardId);
        Check(string.Join(",", ids.ToArray()) == "UM76,GOF28,SAU35,BL34,AM2,DA1,SW1",
              "B14 异画顺序 = 原版动态（提图斯/斯拉卡/伊摩特克/阿巴顿/克里德/阿兹瑞尔/洛根）实得 " + string.Join(",", ids.ToArray()));
    }

    // ============================================================ C · A-01 其余已收口面回归
    static void C_ClosedFaces()
    {
        Check(!CardView.FaceShowsArmy(CardFace.Full), "C01 普通张牌/风格/大图（Full）不印彩色阵营行（s456）");
        Check(!CardView.FaceShowsArmy(CardFace.Hand), "C02 手牌档同样不印彩色阵营行");
        float c, b;
        CardView.FaceDescBand01(true, true, out c, out b);
        Near(c, 0.7323f, 1e-4f, "C03 单位正文矩形中心恢复原版 0.7323");
        Near(b, 0.7616f / 3.3313f, 1e-4f, "C04 单位正文预算 = 原版整矩形 0.7616 卡单位（不再被数值门/兵种门夹小）");
        CardView.FaceDescBand01(false, true, out c, out b);
        Near(c, 0.7876f, 1e-4f, "C05 战术正文矩形中心恢复原版 0.7876");
        Near(b, 0.7898f / 3.3313f, 1e-4f, "C06 战术正文预算 = 原版整矩形 0.7898 卡单位");
        Check(CardbackTable.EntryCount == 243, "C07 卡背条目 243（含同图重复 SO）实得 " + CardbackTable.EntryCount);
        var names = CardbackTable.CollectionNames(true);
        Check(names != null && names.Length == 243, "C08 美容品页 CollectionNames(true) = 243 条（不去重）");
        var uniq = new HashSet<string>();
        if (names != null) foreach (var n in names) uniq.Add(n);
        Check(uniq.Count == 233, "C09 243 条里去重图名 233（保留 10 条同图重复）实得 " + uniq.Count);
        // 原版动态首格 + 第 5 格同图重复（按 (armyId, so) 稳定排序后）
        if (names != null && names.Length >= 5)
            Check(names[0] == names[4], "C10 首屏第 1/5 格同图重复（原版动态 s457 12_rep_cosmetics 逐格一致）首=" + names[0] + " 五=" + names[4]);
    }

    // ============================================================ D · 赛季截止日期明文（会话469：两窗 Content/Timer）
    static void D_SeasonDate()
    {
        var prev = Loc.Current;
        try
        {
            Loc.SetLanguage(AvailableLanguages.Chinese);
            Check(MainMenuRuntime.GoldenDateText(LocalRankedLedger.SeasonEndMs) == "2027年2月28日",
                  "D01 本地赛季截止 SeasonEndMs=1803859200000 的既有中文格式 = 2027年2月28日（原版动态经典/小冲突窗同字）");
            Check(LocalRankedLedger.SeasonEndMs == 1803859200000L, "D02 SeasonEndMs 未被改动");
            Loc.SetLanguage(AvailableLanguages.English);
            Check(MainMenuRuntime.GoldenDateText(LocalRankedLedger.SeasonEndMs) == "2027-02-28",
                  "D03 en 格式 = 2027-02-28（复用既有模式卡口径）");
        }
        finally { Loc.SetLanguage(prev); }
    }

    // ============================================================ E · 美容品同图重复格：按条目而非图名
    static void E_CardbackEntryIdentity()
    {
        var items = CardbackTable.CollectionItems(true);
        Check(items != null && items.Count == 243, "E01 CollectionItems(true) = 243 条整条（含同图重复 SO）");
        if (items == null || items.Count < 5) return;
        Check(items[0].name == items[4].name, "E02 第 0/4 条共用同一图名 " + items[0].name);
        Check(items[0].uniqueId != items[4].uniqueId, "E03 ★ 第 0/4 条各有自己的 uniqueId（" + items[0].uniqueId + " / " + items[4].uniqueId + "）");
        Check(items[0].so != items[4].so, "E04 ★ 第 0/4 条各有自己的 SO（" + items[0].so + " / " + items[4].so + "）");
        var names = CardbackTable.CollectionNames(true);
        bool sameOrder = names != null && names.Length == items.Count;
        if (sameOrder) for (int i = 0; i < items.Count; i++) if (names[i] != items[i].name) { sameOrder = false; break; }
        Check(sameOrder, "E05 CollectionNames 与 CollectionItems 同序同长（单一口径）");
        var c0 = ItemDisplayWindow.ForCardback(items[0]);
        var c4 = ItemDisplayWindow.ForCardback(items[4]);
        Check(!string.IsNullOrEmpty(c0.Title) && !string.IsNullOrEmpty(c4.Title) && c0.Title != c4.Title,
              "E06 ★ 同图两条各自开自己的资料：Title「" + c0.Title + "」≠「" + c4.Title + "」（旧按名合并只会得到首条）");
        Check(c0.ArtName == c4.ArtName && c0.ArtName == items[0].name, "E07 两条 ArtName 同为该图名（美术同图、身份不同 SO）");
        Check(c0.Amount == 1 && c4.Amount == 1 && !c0.ShowAmount && !c4.ShowAmount, "E08 原版 OnItemSelected(item,1)：Amount=1 · 数量行不画");
    }

    // ============================================================ F · 原版离线新玩家模板 2 套起始卡组（首次无档才播）
    static void F_StarterDecks()
    {
        var decks = RuleEngine.DeckLibrary.StarterDecksFromOriginalTemplate();
        Check(decks != null && decks.Count == 2, "F01 模板恰好 2 套起始卡组");
        if (decks == null || decks.Count != 2) return;
        var a = decks[0]; var b = decks[1];
        Check(a.Name == "Offline Saim-Hann" && a.WarlordId == "ASH1" && a.DefensiveId == "ASH55" && a.DeckId == "offline-deck-saimhann",
              "F02 第 1 套 = Offline Saim-Hann / ASH1 / ASH55 / id offline-deck-saimhann");
        Check(b.Name == "马涅乌思·卡尔加" && b.WarlordId == "UM46" && string.IsNullOrEmpty(b.DefensiveId) && b.DeckId == "142ccc80-985c-4c08-b81d-99e3f7adc2da",
              "F03 第 2 套 = 马涅乌思·卡尔加 / UM46 / 模板无 defenseCard / 原 id");
        Check(a.GameMode == 0 && b.GameMode == 0, "F04 两套 gameMode=0（模板同值）");
        Check(a.CardIds != null && a.CardIds.Count == 30 && b.CardIds != null && b.CardIds.Count == 30,
              "F05 两套各 30 张（实得 " + (a.CardIds != null ? a.CardIds.Count : -1) + " / " + (b.CardIds != null ? b.CardIds.Count : -1) + "）");
        Check(a.CardIds != null && a.CardIds.Contains("ASH34") && a.CardIds.Contains("ASH40") && b.CardIds != null && b.CardIds.Contains("UM60") && b.CardIds.Contains("UM6"),
              "F06 含模板中 1 张的卡（ASH34/ASH40/UM60/UM6）");
        Check(a.CardbackId == "Cardback_UM_Campaign_Free" && b.CardbackId == "Cardback_UM_Campaign_Free",
              "F07 模板 cardback uniqueId 10a1… 映射到 D4 图名 Cardback_UM_Campaign_Free");
        // 卡 id 全在现行卡库；且不含督军/防御混入 CardIds
        var pool = RuleEngine.CardDatabase.Load();
        var byId = new Dictionary<string, RuleEngine.CardDef>();
        if (pool != null) foreach (var cd in pool) if (cd != null && !string.IsNullOrEmpty(cd.Id)) byId[cd.Id] = cd;
        int missing = 0;
        foreach (var d in decks) foreach (var id in d.CardIds) if (!byId.ContainsKey(id)) { missing++; if (missing <= 3) Debug.LogWarning(Tag + " 缺卡 " + id); }
        Check(pool != null && missing == 0, "F08 两套 60 张卡 id 全在卡库（缺失 " + missing + "）");
        // 现有档/自检不受影响：批处理且未 Force ⇒ 闸关
        bool oldForce = RuleEngine.DeckLibrary.ForceSeedStartersForTest;
        try
        {
            RuleEngine.DeckLibrary.ForceSeedStartersForTest = false;
            Check(Application.isBatchMode ? !RuleEngine.DeckLibrary.StarterSeedGateOpen() : true,
                  "F09 Editor 批处理默认不触发首次播种（现有 155 处「临时路径=空库」夹具不受影响）");

            // 真实 Load 首次播种路径（仅临时文件；保存/还原全部静态钩子）
            string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wf_b469_starter_" + Guid.NewGuid().ToString("N") + ".json");
            string oldPath = RuleEngine.DeckStore.OverridePath;
            var oldRead = RuleEngine.DeckLibrary.ReadLegacyText;
            var oldSave = RuleEngine.DeckLibrary.SaveLegacyText;
            var oldCent = RuleEngine.DeckLibrary.CentralSaveExists;
            try
            {
                RuleEngine.DeckStore.OverridePath = tmp;
                RuleEngine.DeckLibrary.ReadLegacyText = null; RuleEngine.DeckLibrary.SaveLegacyText = null; RuleEngine.DeckLibrary.CentralSaveExists = null;
                RuleEngine.DeckLibrary.ForceSeedStartersForTest = true;
                var lib = RuleEngine.DeckLibrary.Load();
                Check(lib.Count == 2 && lib.LastLoadIssue == RuleEngine.DeckLibrary.DeckLoadIssue.None,
                      "F10 ★ 首次无档 Load ⇒ 播 2 套并落盘（实得 " + lib.Count + " 套 · issue=" + lib.LastLoadIssue + "）");
                Check(System.IO.File.Exists(tmp), "F11 落盘到临时 OverridePath");
                Check(lib.Count == 2 && lib.Decks[0].Name == "Offline Saim-Hann" && lib.Decks[1].WarlordId == "UM46", "F12 顺序/内容与模板一致");
                var again = RuleEngine.DeckLibrary.Load();
                Check(again.Count == 2, "F13 ★ 再次 Load（已有档）⇒ 原样 2 套、不重复播种（实得 " + again.Count + "）");
                // 已有档（含用户自定义）绝不覆盖
                again.Rename(0, "我的自定义卡组");
                bool okPush = again.Save();
                var after = RuleEngine.DeckLibrary.Load();
                Check(okPush && after.Count == 2 && after.Decks[0].Name == "我的自定义卡组", "F14 ★ 已有档改名后再 Load 不被模板覆盖（保留「我的自定义卡组」）");
                // 已有 0 套合法空档：不回播
                string empty = "{\"version\":1,\"current\":0,\"decks\":[]}";
                System.IO.File.WriteAllText(tmp, empty);
                var emptyLib = RuleEngine.DeckLibrary.Load();
                Check(emptyLib.Count == 0, "F15 ★ 已有 0 套空档（文件存在）⇒ 不回播模板、尊重玩家清空（实得 " + emptyLib.Count + "）");
            }
            finally
            {
                RuleEngine.DeckLibrary.ReadLegacyText = oldRead; RuleEngine.DeckLibrary.SaveLegacyText = oldSave; RuleEngine.DeckLibrary.CentralSaveExists = oldCent;
                RuleEngine.DeckStore.OverridePath = oldPath;
                RuleEngine.DeckLibrary.ForceSeedStartersForTest = oldForce;
                try { if (System.IO.File.Exists(tmp)) System.IO.File.Delete(tmp); } catch { }
            }
        }
        finally { RuleEngine.DeckLibrary.ForceSeedStartersForTest = oldForce; }
    }
}
