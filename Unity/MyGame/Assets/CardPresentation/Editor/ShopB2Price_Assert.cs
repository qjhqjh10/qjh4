// ShopB2Price_Assert.cs — 会话443 · B2「A4 真钱未知 + 价格/币种数值模型 + 显式离线 fixture 清单」硬断言
//
// 宿主 = `Editor/ShopScene.cs` 的 `RunCore()`（在合计行之前调 `ShopB2Price_Assert.Run()`，Pass/Fail 计入同一个 sink；见该处接线）。
// 被测 = `Shell/ShopPrice.cs`（新：GameCurrency 数值 + 原版格式/图标/可付规则）· `Shell/OfflineShopManifest.cs`（新：12 件 OfflineFixture 清单）·
//        `Shell/ShopData.cs`（Buy 数据层拒绝 + 字段/Kind）· `Shell/ShopTabPage.cs`（BuildCell 价签/图标、Buy/DoBuy 闸、CanAfford）·
//        `Shell/BoosterInfoPopup.cs`（弹窗价签 `--` + 硬禁 + 直调拒绝）。
//
// ============================ 期望从哪来（⛔ 不从被测实现回读）============================
//  · GameCurrency 数值 = 原版 `GameCurrency` 枚举（d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/GameCurrency.cs:1-13；本工程既有副本 Shell/Inventory.cs:1653）。
//  · N0 文本 = 原版 `CurrencyValue.ToString()`（CurrencyValue.cs:22-33）：`Amount.ToString("N0", 当前文化)`；本文件用**字面量 amount + 独立 CultureInfo**算期望（"1,800"/"1.800"…）。
//  · Free = 官方词条 `MainMenu/Free`（Resources/official_loc_13lang.json：EN `Free` / ZH `免费`）+ `PriceDisplay.SetupFree`（icon null）。
//  · StrikeThrough = 原版 `PriceDisplay.Setup(string)` 的 `text.Insert(0, "<s>")`（只插开头、不闭合）。
//  · 真钱未知 = 原版 `PriceDisplayButton.Setup(IShopOffer)`：`iapData` 无 Price ⇒ 字面 `--`、`Interactable=false`；`PriceDisplay.Setup(string)` icon null。
//  · 图标名 = 三份本地 Currency SO 的 `smallIcon` 实读 + `Price Display > icon` 出厂图 + 既有 CounterSpecs 同款（证据档位见 Shell/ShopPrice.cs 文件头）。
//  · 清单 = 12 条自编 fixture 的旧展示串→数值映射/币种（Shell/OfflineShopManifest.cs 文件头表；金额/币种是**搬过来的值**，期望在下面独立写死）。
//
// ============================ 鉴别力（怎么改坏会红）============================
//  · B2P-01 枚举数值：把 gold/crystals… 改成连号 0..9 ⇒ 立即红（10 条逐值）。
//  · B2P-02 N0/文化：把格式器改成 `ToString()`（无千分位）或写死 en 格式 ⇒ en-US "1,800" 或 de-DE "1.800" 至少一条红；把当前文化缓存成第一次的结果 ⇒ de-DE 红。
//  · B2P-03 Free/Strike：把 Free 仍当普通数字印 "0"、或只印英文/只印中文、或给 Free 画金图标 ⇒ 对应条红；把 `<s>` 做成闭合/不插/只对普通币种插 ⇒ `<s>Free`/`<s>1,800`/`不闭合`/`<s>--` 红。
//  · B2P-04 真钱未知：若像旧实现那样把 realMoney 当金币印 "1,999" 或显示 `Amount/100` 的 "19.99" ⇒ 文本红；若未知 IAP 仍可购/不灰 ⇒ `IsPurchasable/CanAfford/PriceButtonBlocked/GrayedForTest/Interactable` 红。
//  · B2P-05 清单：删任一条目的 Source/ItemIdReason、把某 fixture 标成 OriginalStore/realMoney、恢复 Unspecified、或改掉某条金额/币种 ⇒ 全量遍历/对照表条红。
//  · B2P-06 旧反解：把 `ParsePriceAmount/CurrencyKeyFor/PriceAmountOf` 加回来或 `ShopOffer.Price` 改回 string/加回 bool Free ⇒ 反射条红。
//  · B2P-UI-07 图标：把 `BuildCell` 改回恒画 `40k_topmarquee_currency_gold` ⇒ crystals/blackStones/gachaTickets/energy/campaignPoints 的 Texture.name 条红；
//               raidMedals 缺图若仍画金图标 ⇒ `Price Icon` 节点存在/无 MissingIconNoted/无出声 ⇒ 红；若缺图时把整格拦掉 ⇒ 它的 `Interactable=true` 红。
//  · B2P-UI-08 真钱交互：去掉 `wb.Interactable = !priceBlocked` 或把 realMoney 排除在 blocked 外 ⇒ `!Interactable`/灰材质/点击后计数条红；
//               去掉 `ShopTabPage.Buy`/`DoBuy` 或 `ShopData.Buy` 的数据层闸 ⇒ 直调返回/拥有数/限购/PriceRefusals/等待窗条红。
//  · B2P-UI-09 钱包取币种：把 CanAfford 改回按 Type/Name 猜（Sautekh Booster 会被猜成 gold）⇒ 金币键 5000/票券键 500 时它仍可买 ⇒ 第一条红；反向改回恒金 ⇒ 第二条红。
//  · B2P-UI-10 弹窗：去掉 BoosterInfoPopup 的 ShopPriceRules 文本/硬禁/直调闸 ⇒ `ShownPrice=="--"`/按钮灰且硬禁/Click 不进/直调不记账条红。
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Threading;
using CardPresentation;
using UnityEngine;

/// <summary>会话443 · B2 A4 + 数据模型最小步的硬断言（期望来源 / 鉴别力 → 文件头）。</summary>
public static class ShopB2Price_Assert
{
    static readonly CheckSink _sink = new CheckSink("[B2P] ") { Near = MenuNearStyle.Compact2 };
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }

    const string CellPath = "Packs Scroll View/Viewport/Content/CatalogItemShopContainer_";

    // ============================================================ 清单期望（独立字面量；顺序 = Cards/Daily/Items/Vip）
    sealed class Row
    {
        public string Name; public ShopOfferKind Kind; public GameCurrency Cur; public int Amount, Owned, Avail, AvailMax;
        public Row(string n, ShopOfferKind k, GameCurrency c, int a, int owned, int avail, int availMax)
        { Name = n; Kind = k; Cur = c; Amount = a; Owned = owned; Avail = avail; AvailMax = availMax; }
    }
    static readonly Row[] Expected =
    {
        new Row("Ultramarines Booster",  ShopOfferKind.BoosterOffer, GameCurrency.gold,        1800, 3, 1, 5),
        new Row("Sautekh Booster",       ShopOfferKind.BoosterOffer, GameCurrency.gold,        2000, 0, 2, 5),
        new Row("Space Wolves Booster",  ShopOfferKind.BoosterOffer, GameCurrency.gold,        2000, 1, 0, 0),
        new Row("Leviathan Booster",     ShopOfferKind.BoosterOffer, GameCurrency.gold,        2200, 0, 0, 0),
        new Row("Daily Gold Cache",      ShopOfferKind.Currency,     GameCurrency.gold,        1200, 0, 1, 1),
        new Row("Daily Wildcard",        ShopOfferKind.Wildcard,     GameCurrency.gold,         800, 2, 1, 3),
        new Row("Daily Skulls",          ShopOfferKind.Currency,     GameCurrency.gold,         600, 0, 0, 0),
        new Row("Blackstone Bundle",     ShopOfferKind.Currency,     GameCurrency.blackStones,  300, 1, 0, 0),
        new Row("War Chest Ticket",      ShopOfferKind.Ticket,       GameCurrency.gachaTickets,1000, 0, 0, 0),
        new Row("Avatar Border: Servo",  ShopOfferKind.Cosmetic,     GameCurrency.gold,         600, 0, 0, 0),
        new Row("VIP Booster Cache",     ShopOfferKind.BoosterOffer, GameCurrency.gold,        2400, 0, 1, 3),
        new Row("VIP Wildcard Bundle",   ShopOfferKind.Wildcard,     GameCurrency.gold,        1600, 0, 0, 0),
    };

    // ============================================================ 节点小工具
    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++) { var r = FindDeep(root.GetChild(i), name); if (r != null) return r; }
        return null;
    }
    static string TextOf(Transform cell, string child)
    {
        var t = FindDeep(cell, child);
        var lb = t != null ? t.GetComponentInChildren<Label>() : null;
        return lb != null ? lb.Text : null;
    }
    static Transform Cell(ShopTabPage page, int idx) { return page != null ? page.transform.Find(CellPath + idx) : null; }
    static WindowButton PriceButton(Transform cell)
    {
        if (cell == null) return null;
        var hit = cell.Find("Hit");
        return hit != null ? hit.GetComponent<WindowButton>() : null;
    }
    /// <summary>价签图标画出来的贴图名（`ImageQuad.Texture.name`；节点不存在 / 无图 → null）。</summary>
    static string PriceIconArt(Transform cell)
    {
        if (cell == null) return null;
        var t = cell.Find("Price Icon");
        var q = t != null ? t.GetComponentInChildren<ImageQuad>() : null;
        return q != null && q.Texture != null ? q.Texture.name : null;
    }

    // ============================================================ 入口
    public static void Run()
    {
        MenuCheck.Section(_sink, "B2 A4 + 数据模型最小步（会话443）：数值价格 / 币种枚举 / 原版格式 / 真钱未知 `--`+硬禁 / OfflineFixture 清单");

        var prevCulture = Thread.CurrentThread.CurrentCulture;
        var prevLang = Loc.Current; bool prevPersist = Loc.PersistOverride;
        string prevDir = ShopData.OverrideDir;
        Wallet.Of("__b2price_warm__");                              // 先让 Wallet 懒加载定态，再快照（下面只改内存字典，判完原样放回；⛔ 不 Grant/不落盘）
        var savedWallet = new Dictionary<string, int>(Wallet.Gold);
        // 本段判「固定 2000 钱包」的边界/图标/可交互：先把相关键**显式钉成 2000**（前面几十节可能发过奖，⛔ 不拿现场余额当期望）；外层 finally 原样还原。
        // 🆕 会话447：权威键改为「发奖小图 / 顶栏 / 商店」同一朵桶（`Wallet.Key*`）；旧大图键仍作别名，这里用**字面量权威键**钉余额。
        Wallet.Gold["40k_topmarquee_currency_gold"] = 2000;
        Wallet.Gold["40k_topmarquee_currency_crystal"] = 2000;
        Wallet.Gold["40k_topmarquee_currency_blackstone"] = 2000;
        Wallet.Gold["40K_icon_ticket_bundle"] = 2000;
        Wallet.Gold["40K_genearl_icon_Campaign_points_big"] = 2000;
        ShopWindow host = null;
        Loc.PersistOverride = true;                                 // 自检切语言不写玩家 PlayerPrefs
        ShopData.OverrideDir = "d:/4/_tmp_view/shop_selftest_b2price";

        try
        {
            // ======================================================== 一、纯规则（不建窗）
            // B2P-01 原版 GameCurrency 枚举数值（不是连号）
            C((int)GameCurrency.gold, 0, "B2P-01 `GameCurrency.gold` = **0**（原版枚举）");
            C((int)GameCurrency.crystals, 10, "B2P-01 `GameCurrency.crystals` = **10**");
            C((int)GameCurrency.blackStones, 20, "B2P-01 `GameCurrency.blackStones` = **20**");
            C((int)GameCurrency.realMoney, 30, "B2P-01 `GameCurrency.realMoney` = **30**");
            C((int)GameCurrency.free, 40, "B2P-01 `GameCurrency.free` = **40**");
            C((int)GameCurrency.unavailable, 50, "B2P-01 `GameCurrency.unavailable` = **50**");
            C((int)GameCurrency.raidMedals, 60, "B2P-01 `GameCurrency.raidMedals` = **60**");
            C((int)GameCurrency.gachaTickets, 70, "B2P-01 `GameCurrency.gachaTickets` = **70**");
            C((int)GameCurrency.campaignPoints, 71, "B2P-01 `GameCurrency.campaignPoints` = **71**");
            C((int)GameCurrency.energy, 72, "B2P-01 `GameCurrency.energy` = **72**");

            // B2P-02 普通币种：N0 + 当前文化（原版 CurrencyValue.ToString → Amount.ToString("N0", mCurrentCulture)）
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US", false);
            C(ShopPriceRules.PlainText(ShopPrice.Of(GameCurrency.gold, 1800)), "1,800", "B2P-02 en-US：gold 1800 → `1,800`（N0 千分位，旧硬编码 `1 800` 已废）");
            C(ShopPriceRules.PlainText(ShopPrice.Of(GameCurrency.gold, 2200)), "2,200", "B2P-02 en-US：gold 2200 → `2,200`");
            C(ShopPriceRules.PlainText(ShopPrice.Of(GameCurrency.blackStones, 300)), "300", "B2P-02 en-US：blackStones 300 → `300`（旧 `300,00` 只保留数值 300）");
            C(ShopPriceRules.PlainText(ShopPrice.Of(GameCurrency.gachaTickets, 1000)), "1,000", "B2P-02 en-US：gachaTickets 1000 → `1,000`");
            C(ShopPriceRules.PlainText(ShopPrice.Of(GameCurrency.gold, 0)), "0", "B2P-02 en-US：gold 0 → `0`");
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE", false);
            C(ShopPriceRules.PlainText(ShopPrice.Of(GameCurrency.gold, 1800)), "1.800", "B2P-02 de-DE：gold 1800 → `1.800`（跟随当前文化，不是写死逗号）");
            C(ShopPriceRules.PlainText(ShopPrice.Of(GameCurrency.gold, 2200)), "2.200", "B2P-02 de-DE：gold 2200 → `2.200`");
            C(ShopPriceRules.PlainText(ShopPrice.Of(GameCurrency.gachaTickets, 1000)), "1.000", "B2P-02 de-DE：gachaTickets 1000 → `1.000`");
            Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US", false);   // 下面整段 UI 期望都以 en-US 为当前文化

            // B2P-03 Free 官方词条（中/英）+ 无图标 + 可付/够钱；删除线 <s> 语义
            var free = ShopPrice.Free(ShopPriceSource.OfflineFixtureSimulated);
            C((int)free.Currency, 40, "B2P-03 `ShopPrice.Free()` 的币种 = 原版 `GameCurrency.free`（40）");
            C(free.Status, ShopPriceStatus.Free, "B2P-03 状态派生 = `Free`");
            Loc.SetLanguage(AvailableLanguages.English);
            C(ShopPriceRules.Text(free), "Free", "B2P-03 Free 英文档 = 官方 `MainMenu/Free` EN `Free`");
            Loc.SetLanguage(AvailableLanguages.Chinese);
            C(ShopPriceRules.Text(free), "免费", "B2P-03 Free 中文档 = 官方 `MainMenu/Free` ZH `免费`（⛔ 不是数字 0）");
            C(ShopPriceRules.IconArtForDisplay(free), null, "B2P-03 Free 不画货币图标（原版 SetupFree → Setup(translation, icon null)）");
            C(ShopPriceRules.IsPurchasable(free), true, "B2P-03 Free 可付（免费单）");
            C(ShopPriceRules.CanAfford(free), true, "B2P-03 Free 恒够钱（原版 CurrencyValue.HasEnoughCurrency 对 free 返回 true）");
            var strikeBase = ShopPrice.Of(GameCurrency.gold, 1800, ShopPriceSource.OriginalStore);
            C(ShopPriceRules.Text(strikeBase, false), "1,800", "B2P-03 不开删除线：gold 1800 → `1,800`");
            C(ShopPriceRules.Text(strikeBase, true), "<s>1,800", "B2P-03 `useStrikeThrough` ⇒ 开头插原版 `<s>`：`<s>1,800`");
            Tr(ShopPriceRules.Text(strikeBase, true).IndexOf("</s>", System.StringComparison.Ordinal) < 0, "B2P-03 原版只插开头 `<s>`、**不闭合**（⛔ 不是成对 rich-text 标签）");
            Loc.SetLanguage(AvailableLanguages.English);
            C(ShopPriceRules.Text(free, true), "<s>Free", "B2P-03 删除线同样作用于 Free 文本（原版 Setup(string) 无条件插）");
            C(ShopPriceRules.Text(ShopPrice.RealMoney(1999, null, ShopPriceSource.OriginalStore), true), "<s>--", "B2P-03 删除线同样作用于 `--`（原版 Setup(string) 先规范成 `--` 再插）");

            // B2P-04 真钱未知 / 已知 IAP 本地化串 / unavailable / 未定义币种
            var rmUnknown = ShopPrice.RealMoney(1999, null, ShopPriceSource.OriginalStore);
            C((int)rmUnknown.Currency, 30, "B2P-04 真钱报价币种 = 原版 `GameCurrency.realMoney`（30）");
            C(rmUnknown.Status, ShopPriceStatus.RealMoneyUnknown, "B2P-04 无 IAP 本地化串 ⇒ 状态 `RealMoneyUnknown`");
            C(ShopPriceRules.PlainText(rmUnknown), "--", "B2P-04 真钱未知 IAP ⇒ 原版字面 `--`（⛔ 不是 `1,999`，也⛔ 不是 Amount/100 的 `19.99`）");
            C(rmUnknown.HasIapPrice, false, "B2P-04 `HasIapPrice` = false");
            C(ShopPriceRules.IconArtForDisplay(rmUnknown), null, "B2P-04 真钱档不画货币图标（原版 PriceDisplayButton 走 Setup(buttonText) 文本重载 icon null）");
            C(ShopPriceRules.IsPurchasable(rmUnknown), false, "B2P-04 真钱未知 **离线不可购**（硬禁）");
            C(ShopPriceRules.CanAfford(rmUnknown), false, "B2P-04 真钱未知 `CanAfford` = false（⛔ 不拿固定钱包金币抵真钱）");
            var rmBlank = ShopPrice.RealMoney(1999, "   ", ShopPriceSource.OriginalStore);
            C(rmBlank.Status, ShopPriceStatus.RealMoneyUnknown, "B2P-04 IAP 串是空白 ⇒ 不算可用本地化价格 ⇒ 仍 `RealMoneyUnknown`");
            C(ShopPriceRules.PlainText(rmBlank), "--", "B2P-04 空白 IAP 串 ⇒ `--`");
            var rmEmpty = ShopPrice.RealMoney(1999, "", ShopPriceSource.OriginalStore);
            C(ShopPriceRules.PlainText(rmEmpty), "--", "B2P-04 空串 IAP ⇒ `--`");
            var rmKnown = ShopPrice.RealMoney(1999, "$29.99", ShopPriceSource.OriginalStore);
            C(rmKnown.Status, ShopPriceStatus.RealMoneyPriced, "B2P-04 有本地化 IAP 串 ⇒ 状态 `RealMoneyPriced`");
            C(ShopPriceRules.PlainText(rmKnown), "$29.99", "B2P-04 有 IAP 串 ⇒ 原样印该本地化串 `$29.99`（⛔ 不印 Amount/100 的 19.99 或 N0 的 1,999）");
            C(ShopPriceRules.IconArtForDisplay(rmKnown), null, "B2P-04 真钱（即使有 IAP 串）不画货币图标");
            C(ShopPriceRules.IsPurchasable(rmKnown), false, "B2P-04 离线边界：有 IAP 串只按原版**可显示**；离线没有真实支付通道 ⇒ 仍不可购（⛔ 不调用真实支付）");
            var unavail = ShopPrice.Unavailable(ShopPriceSource.OfflineFixtureSimulated);
            C((int)unavail.Currency, 50, "B2P-04 `ShopPrice.Unavailable()` 币种 = 原版 `GameCurrency.unavailable`（50）");
            C(unavail.Status, ShopPriceStatus.Unavailable, "B2P-04 unavailable ⇒ 状态 `Unavailable`");
            C(ShopPriceRules.PlainText(unavail), "--", "B2P-04 unavailable ⇒ `--`");
            C(ShopPriceRules.IconArtForDisplay(unavail), null, "B2P-04 unavailable 不画图标");
            C(ShopPriceRules.IsPurchasable(unavail), false, "B2P-04 unavailable 不可购");
            C(ShopPriceRules.CanAfford(unavail), false, "B2P-04 unavailable `CanAfford` = false");
            var bogus = ShopPrice.Of((GameCurrency)999, 100, ShopPriceSource.OfflineFixtureSimulated);
            C(bogus.Status, ShopPriceStatus.Unavailable, "B2P-04 未定义币种数值 999 ⇒ 不猜、归 `Unavailable`");
            C(ShopPriceRules.PlainText(bogus), "--", "B2P-04 未定义币种 ⇒ `--`");
            C(ShopPriceRules.IsPurchasable(bogus), false, "B2P-04 未定义币种不可购");

            // B2P-05 图标：币种枚举 → 小图标（= Currency.GetIcon(IconSize.Small)；bigIcon 族名 ⛔ 不得出现在这里）
            C(ShopPriceRules.IconArtFor(GameCurrency.gold), "40k_topmarquee_currency_gold", "B2P-05 gold → `40k_topmarquee_currency_gold`（原版 Price Display > icon 出厂图 / 同族小图）");
            C(ShopPriceRules.IconArtFor(GameCurrency.crystals), "40k_topmarquee_currency_crystal", "B2P-05 crystals → `40k_topmarquee_currency_crystal`（Crystals SO smallIcon 实读）");
            C(ShopPriceRules.IconArtFor(GameCurrency.blackStones), "40k_topmarquee_currency_blackstone", "B2P-05 blackStones → `40k_topmarquee_currency_blackstone`（Blackstone SO smallIcon 实读；⛔ 不是 big 族 `40K_general_icon_currency_blackstone`）");
            C(ShopPriceRules.IconArtFor(GameCurrency.gachaTickets), "40k_topmarquee_currency_ticket", "B2P-05 gachaTickets → `40k_topmarquee_currency_ticket`（Gacha tickets SO smallIcon 实读；⛔ 不是 `40K_icon_ticket_bundle` bigIcon）");
            C(ShopPriceRules.IconArtFor(GameCurrency.energy), "40k_topmarquee_currency_energy", "B2P-05 energy → `40k_topmarquee_currency_energy`（同族资产；SO 本地缺，证据档位见 ShopPrice.cs 头）");
            C(ShopPriceRules.IconArtFor(GameCurrency.campaignPoints), "40K_genearl_icon_Campaign_points", "B2P-05 campaignPoints → `40K_genearl_icon_Campaign_points`（既有 CounterSpecs 顶栏同款；非 SO 直读）");
            C(ShopPriceRules.IconArtFor(GameCurrency.raidMedals), null, "B2P-05 raidMedals → 本地查不到小图标 ⇒ null（显式兜底，⛔ 不猜名字）");
            C(ShopPriceRules.IconArtFor(GameCurrency.realMoney), null, "B2P-05 realMoney 无价格图标（原版文本重载）");
            C(ShopPriceRules.IconArtFor(GameCurrency.free), null, "B2P-05 free 无价格图标（SetupFree → Setup(translation)）");
            C(ShopPriceRules.IconArtFor(GameCurrency.unavailable), null, "B2P-05 unavailable 无价格图标");
            foreach (var ic in new[] { ShopPrice.Of(GameCurrency.gold, 1), ShopPrice.Of(GameCurrency.crystals, 1), ShopPrice.Of(GameCurrency.blackStones, 1) })
                Tr(CardArt.MenuUi(ShopPriceRules.IconArtFor(ic.Currency)) != null, "B2P-05 前提：`" + ShopPriceRules.IconArtFor(ic.Currency) + "` 在 Resources/Art/ui_menu 真取得到（否则 UI 条会误报缺图）");

            // B2P-06 离线钱包键（🔶 自设计，按枚举；保旧行为）
            C(ShopPriceRules.WalletKeyOf(GameCurrency.gold), "40k_topmarquee_currency_gold", "B2P-06 gold 钱包键 = `40k_topmarquee_currency_gold`（= CounterSpecs，旧行为）");
            // 🆕 会话447（钱包键统一）：权威键 = 发奖时画的小图名（= 顶栏 `CounterSpecs.WalletKey`）；旧大图键由 `Wallet.CanonicalKey` 归一到同一桶。
            C(ShopPriceRules.WalletKeyOf(GameCurrency.crystals), "40k_topmarquee_currency_crystal", "B2P-06 crystals 钱包键 = `40k_topmarquee_currency_crystal`（= Crystals SO smallIcon = CounterSpecs；旧大图键 `40k_general_icon_currency_crystal` 是别名）");
            C(ShopPriceRules.WalletKeyOf(GameCurrency.blackStones), "40k_topmarquee_currency_blackstone", "B2P-06 blackStones 钱包键 = `40k_topmarquee_currency_blackstone`（= Blackstone SO smallIcon = CounterSpecs；旧大图键是别名）");
            C(ShopPriceRules.WalletKeyOf(GameCurrency.gachaTickets), "40K_icon_ticket_bundle", "B2P-06 gachaTickets 钱包键 = `40K_icon_ticket_bundle`（旧键 ⇒ 余额不变）");
            C(ShopPriceRules.WalletKeyOf(GameCurrency.campaignPoints), "40K_genearl_icon_Campaign_points_big", "B2P-06 campaignPoints 钱包键 = CounterSpecs 的 `40K_genearl_icon_Campaign_points_big`");
            C(ShopPriceRules.WalletKeyOf(GameCurrency.energy), "shop_currency_sim_energy", "B2P-06 energy 🔶 离线权威键 `shop_currency_sim_energy`（= CounterSpecs.EnergySpec.WalletKey；会话473 起未记账缺省 100 = 原版 EnergyContext 缺省；小图名是别名）");
            C(ShopPriceRules.WalletKeyOf(GameCurrency.raidMedals), "shop_currency_sim_raidMedals", "B2P-06 raidMedals 🔶 离线权威键 `shop_currency_sim_raidMedals`（= CounterSpecs；会话473 起未记账缺省 0 = 原版未持有，有余额照显）");
            C(ShopPriceRules.WalletKeyOf(GameCurrency.realMoney), null, "B2P-06 realMoney ⛔ 没有钱包键（不拿游戏币抵真钱）");
            C(ShopPriceRules.WalletKeyOf(GameCurrency.free), null, "B2P-06 free 不需要钱包键");
            C(ShopPriceRules.WalletKeyOf(GameCurrency.unavailable), null, "B2P-06 unavailable 无钱包键");
            C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.gold, 2000)), true, "B2P-06 边界：gold 2000 ≤ 固定钱包 2000 ⇒ 买得起");
            C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.gold, 2200)), false, "B2P-06 边界：gold 2200 > 固定钱包 2000 ⇒ 买不起（与旧行为一致）");
            C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.blackStones, 300)), true, "B2P-06 blackStones 300 ≤ 该键默认 2000 ⇒ 买得起（旧行为不变）");
            C(ShopPriceRules.CanAfford(ShopPrice.Of(GameCurrency.gachaTickets, 1000)), true, "B2P-06 gachaTickets 1000 ≤ 本段显式钉住的 2000 ⇒ 买得起（⚠️ 会话473 起新档未记账缺省是 0；这里钉 2000 是为隔离测格式/图标/可交互边界）");

            // B2P-07 显式 OfflineFixture 清单全量校验（可回答 kind / 来源 / itemId(+原因) / 价格来源）
            var all = OfflineShopManifest.All();
            C(all.Length, 12, "B2P-07 `OfflineShopManifest.All()` = **12 件**（4+3+3+2）");
            C(ReferenceEquals(all, OfflineShopManifest.All()), false, "B2P-07 `All()` 每次返回新副本（夹具改表污染不到清单正本）");
            C(all.Length, Expected.Length, "B2P-07 （前提）期望表白写 12 行");
            int nAll = Mathf.Min(all.Length, Expected.Length);
            for (int i = 0; i < nAll; i++)
            {
                var o = all[i]; var e = Expected[i]; string tag = "B2P-07 [" + (i + 1) + "] " + e.Name + "：";
                C(o.Name, e.Name, tag + "名字不变（清单顺序 Cards→Daily→Items→Vip）");
                Tr(o.Kind == e.Kind, tag + "Kind = `" + e.Kind + "`（实得 " + o.Kind + "；自编清单无一 Unspecified）");
                Tr(o.Source == ShopOfferSource.OfflineFixture, tag + "来源 = `OfflineFixture`（⛔ 不冒充原版）");
                Tr(o.Price.Source == ShopPriceSource.OfflineFixtureSimulated, tag + "价格来源 = `OfflineFixtureSimulated`");
                Tr(o.Price.Currency == e.Cur, tag + "币种 = `" + e.Cur + "`（" + (int)e.Cur + "；实得 " + o.Price.Currency + "）");
                C(o.Price.Amount, e.Amount, tag + "数值金额 = " + e.Amount + "（旧展示串的数值含义不变）");
                Tr(o.Price.Currency != GameCurrency.realMoney, tag + "⛔ 自编软币 fixture 不得瞎标真钱（Currency != realMoney）");
                C(o.Price.Status, ShopPriceStatus.CurrencyPriced, tag + "价格状态 = `CurrencyPriced`（普通软币）");
                Tr(o.ItemId != null && o.ItemId.Length == 0, tag + "`ItemId` = 显式空串（无原版 item.targetId，不编造）");
                Tr(!string.IsNullOrWhiteSpace(o.ItemIdReason), tag + "`ItemIdReason` 非空（说明为什么空）");
                Tr(o.Rarity == 0, tag + "Rarity = 0（卡包/自编货不得伪造传奇稀有度）");
                C(o.Owned, e.Owned, tag + "出厂 Owned = " + e.Owned);
                C(o.Available, e.Avail, tag + "出厂 Available = " + e.Avail);
                C(o.AvailableMax, e.AvailMax, tag + "AvailableMax = " + e.AvailMax);
            }
            // ContainerId：只有 UM / SW 两格映射到本地真实容器 uniqueId；其余显式为 null + ItemIdReason 有说明
            C(all.Length > 2 ? all[0].ContainerId : null, "Booster Pack Ultramarines", "B2P-07 UM Booster 的 ContainerId = 本地真实容器 `Booster Pack Ultramarines`");
            C(all.Length > 2 ? all[2].ContainerId : null, "Booster Pack Space Wolves", "B2P-07 SW Booster 的 ContainerId = 本地真实容器 `Booster Pack Space Wolves`");
            Tr(all.Length > 2 && all[1].ContainerId == null && all[3].ContainerId == null, "B2P-07 Sautekh / Leviathan Booster 的 ContainerId 显式 null（本地无该族容器 SO）");
            Tr(all.Length > 2 && all[0].ItemId.Length == 0 && all[0].ContainerId != all[0].ItemId, "B2P-07 ContainerId（本地容器 id）≠ ItemId（原版 store item id；显式空）—— 两者不混");
            // 清单正本不受运行期表被改影响
            var mut = OfflineShopManifest.Cards(); mut[0].Price = ShopPrice.RealMoney(1, null, ShopPriceSource.OriginalStore);
            C(OfflineShopManifest.Cards()[0].Price.Currency, GameCurrency.gold, "B2P-07 改一份 `Cards()` 副本不影响下一次 `Cards()`（清单正本只读）");

            // B2P-08 🆕 会话444（Phase B 第一片）改判：生产页 = 真实 Packs(0, 11 原版容器) + 三页显式 OfflineFixture 样例；
            //   旧「页0/页4 共用 _cards、五页全自编」的结构已撤（旧断言随真实结构重写，A4 规则/清单断言不变）。
            Tr(!ReferenceEquals(ShopData.Offers(0), ShopData.Offers(3)) && ShopData.Offers(0).Length == 11, "B2P-08 页 0 = 真实货架 11 件（不再与其它页共用 `_cards`）");
            var seen = new HashSet<string>();
            int fixtureN = 0;
            for (int p = 0; p < ShopData.Pages.Length; p++)
            {
                var offs = ShopData.Offers(p);
                for (int i = 0; i < offs.Length; i++)
                {
                    var o = offs[i]; string tag = "B2P-08 页 " + p + " 第 " + (i + 1) + " 件 `" + o.Name + "`：";
                    Tr(o.Kind != ShopOfferKind.Unspecified, tag + "Kind 已显式归类（" + o.Kind + "）");
                    if (o.Source == ShopOfferSource.OriginalContainerDerived)
                    {
                        Tr(p == 0 && o.IsRealContainerOffer, tag + "真实容器条只在页 0（来源 OriginalContainerDerived）");
                    }
                    else
                    {
                        fixtureN++;
                        Tr(o.Source == ShopOfferSource.OfflineFixture, tag + "显式离线样例 Source = OfflineFixture");
                        Tr(o.Price.Source == ShopPriceSource.OfflineFixtureSimulated, tag + "Price.Source = OfflineFixtureSimulated");
                        Tr(o.ItemId != null && o.ItemId.Length == 0 && !string.IsNullOrWhiteSpace(o.ItemIdReason), tag + "ItemId 显式空 + 原因非空");
                        Tr(o.Price.Currency != GameCurrency.realMoney, tag + "离线样例无真钱报价（⛔ 不凑 `--`）");
                        Tr(o.Kind != ShopOfferKind.BoosterOffer && o.Type != "Booster Pack", tag + "生产 fixture 页不再挂自编卡包（旧 4 假包与 VIP Booster Cache 已下线）");
                    }
                    seen.Add(o.Name);
                }
            }
            C(fixtureN, 7, "B2P-08 生产页上仍挂载的离线样例 = 3 Daily + 3 Items + 1 VIP Wildcard = **7 件**（其余 5 件假卡包降为未挂载样例）");
            C(seen.Count, 18, "B2P-08 生产四页去重后共 18 个商品名（11 真实容器 + 7 离线样例）");

            // B2P-09 旧反解/旧展示串字段已撤（结构硬闸）
            const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            Tr(typeof(ShopTabPage).GetMethod("ParsePriceAmount", Any) == null, "B2P-09 `ShopTabPage.ParsePriceAmount` 已撤（⛔ 不再从展示串解析金额）");
            Tr(typeof(ShopTabPage).GetMethod("CurrencyKeyFor", Any) == null, "B2P-09 `ShopTabPage.CurrencyKeyFor` 已撤（⛔ 不再按 Type/Name 猜币种）");
            Tr(typeof(ShopTabPage).GetMethod("PriceAmountOf", Any) == null, "B2P-09 `ShopTabPage.PriceAmountOf` 已撤");
            var priceField = typeof(ShopOffer).GetField("Price", Any);
            Tr(priceField != null && priceField.FieldType == typeof(ShopPrice), "B2P-09 `ShopOffer.Price` 字段类型 = `ShopPrice`（数值模型；⛔ 不是 string）");
            Tr(typeof(ShopOffer).GetField("Free", Any) == null, "B2P-09 `ShopOffer.Free` 旧独立布尔已删（免费由 `Price.Currency == free` 唯一决定）");

            // ======================================================== 二、UI 实显（自建一扇干净商店窗）
            ShopData.ResetForTest();
            host = ShopWindow.Create(WindowsManager.EnsureHost());
            host.Manager.OpenWindow(host);
            const int Pg = 1;   // 会话444：审计口径的 Catalog 格现只服务 fixture 页（Daily = index 1）
            var page = host.PageOf(Pg);
            Tr(page != null, "B2P-UI-00 前提：自建商店窗的 fixture Daily 页 `PageOf(1)` 拿得到（会话444 起 A4 规则在仍挂载的 Catalog fixture 页上继续验）");
            if (page == null) return;

            var offs0 = ShopData.Offers(Pg);
            const int slot = 0;                                        // 🔶 fixture `Daily Gold Cache`（index 1）：Owned 0 · 限购 1/1 · 出厂 gold 1200；只做夹具槽位，finally 原样放回
            var saved = offs0[slot];
            var prevWaitRef = ShopTabPage.LastWaitingPopup; bool prevWaitHad = ShopTabPage.LastWaitingPopupHadNoButton;
            try
            {
                Loc.SetLanguage(AvailableLanguages.English);
                ShopTabPage.ResetOwnedAffordForTest();

                // ---- 基线：生产 Sautekh（旧串 "2 000" ⇒ gold 2000）----
                page.Setup();
                var c0 = Cell(page, slot);
                Tr(c0 != null, "B2P-UI-01 前提：第 2 格 `CatalogItemShopContainer_1` 建出来了");
                C(TextOf(c0, "Button Text"), (1200).ToString("N0", CultureInfo.CurrentCulture), "B2P-UI-01 生产 fixture `Daily Gold Cache` 价签 = 原版 N0 的 `1,200`（数值 gold 1200；旧硬编码 `1 200` 已废）");
                C(PriceIconArt(c0), "40k_topmarquee_currency_gold", "B2P-UI-01 生产 fixture 的价格图标实际贴图 = `40k_topmarquee_currency_gold`（gold 小图标）");
                var wbBase = PriceButton(c0);
                Tr(wbBase != null && wbBase.Interactable && !wbBase.GrayedForTest, "B2P-UI-01 生产 fixture（gold 1200 ≤ 2000、未售罄）⇒ 价钮可交互、不灰");

                // ---- 图标随币种（同一格夹具依次换成 6 个有图的币种；期望贴图名/文本全用字面量）----
                var iconCases = new[]
                {
                    new { Cur = GameCurrency.gold,         Amount = 1800, Text = "1,800", Icon = "40k_topmarquee_currency_gold" },
                    new { Cur = GameCurrency.crystals,     Amount = 250,  Text = "250",   Icon = "40k_topmarquee_currency_crystal" },
                    new { Cur = GameCurrency.blackStones,  Amount = 300,  Text = "300",   Icon = "40k_topmarquee_currency_blackstone" },
                    new { Cur = GameCurrency.gachaTickets, Amount = 1000, Text = "1,000", Icon = "40k_topmarquee_currency_ticket" },
                    new { Cur = GameCurrency.energy,       Amount = 45,   Text = "45",    Icon = "40k_topmarquee_currency_energy" },
                    new { Cur = GameCurrency.campaignPoints, Amount = 777, Text = "777",   Icon = "40K_genearl_icon_Campaign_points" },
                };
                foreach (var ic in iconCases)
                {
                    var patch = offs0[slot]; patch.Price = ShopPrice.Of(ic.Cur, ic.Amount, ShopPriceSource.OfflineFixtureSimulated); offs0[slot] = patch; page.Setup();
                    var c = Cell(page, slot); var wb = PriceButton(c);
                    C(TextOf(c, "Button Text"), ic.Text, "B2P-UI-02 夹具 " + ic.Cur + " " + ic.Amount + " ⇒ 价签文本 `" + ic.Text + "`（N0 当前文化 en-US）");
                    C(PriceIconArt(c), ic.Icon, "B2P-UI-02 ★ 夹具 " + ic.Cur + " ⇒ 价格图标实际贴图 `" + ic.Icon + "`（随币种枚举，⛔ 不再一律金图标）");
                    Tr(wb != null && wb.Interactable && !wb.GrayedForTest, "B2P-UI-02 夹具 " + ic.Cur + " " + ic.Amount + " ≤ 固定钱包 2000 ⇒ 价钮可交互、不灰（买得起判据同样按该币种键）");
                }

                // ---- raidMedals：本地无小图标 ⇒ 显式兜底（不画、不拿金图标顶替）+ 出声一次 + 记录 ----
                ShopPriceRules.ResetMissingIconNoticesForTest();
                int rmWarns = 0; string rmWarnText = null;
                Application.LogCallback hRm = (cond, stack, type) =>
                { if (type == LogType.Warning && cond != null && cond.Contains("[Shop]") && cond.Contains("raidMedals")) { rmWarns++; rmWarnText = cond; } };
                Application.logMessageReceived += hRm;
                try
                {
                    var patch = offs0[slot]; patch.Price = ShopPrice.Of(GameCurrency.raidMedals, 120, ShopPriceSource.OfflineFixtureSimulated); offs0[slot] = patch; page.Setup();
                }
                finally { Application.logMessageReceived -= hRm; }
                var cRm = Cell(page, slot); var wbRmIcon = PriceButton(cRm);
                C(TextOf(cRm, "Button Text"), "120", "B2P-UI-03 raidMedals 120：金额照 N0 显示 `120`（缺图不改价、不印 `--`）");
                Tr(cRm.Find("Price Icon") == null && PriceIconArt(cRm) == null, "B2P-UI-03 ★ raidMedals 缺小图标 ⇒ **不建 Price Icon / 不画金图标顶替**（显式兜底）");
                Tr(ShopPriceRules.MissingIconNoted(GameCurrency.raidMedals), "B2P-UI-03 ★ 缺图已记录 `MissingIconNoted(raidMedals)`（可观测，不是静默）");
                Tr(rmWarns >= 1 && rmWarnText != null && rmWarnText.Contains("不画货币图标"), "B2P-UI-03 ★ 缺图**出声**一次（[Shop] 警告点名 raidMedals 并说明不画货币图标）" + (rmWarnText != null ? "：" + rmWarnText : ""));
                Tr(wbRmIcon != null && wbRmIcon.Interactable && !wbRmIcon.GrayedForTest, "B2P-UI-03 raidMedals 120（离线模拟键默认 2000）仍可交互 —— 缺的只是图标，不是整格作废");

                // ---- Free：EN `Free` / ZH `免费`，不画图标，可点 ----
                {
                    var patch = offs0[slot]; patch.Price = ShopPrice.Free(ShopPriceSource.OfflineFixtureSimulated); offs0[slot] = patch;
                    Loc.SetLanguage(AvailableLanguages.English); page.Setup();
                    var cEn = Cell(page, slot); var wbEn = PriceButton(cEn);
                    C(TextOf(cEn, "Button Text"), "Free", "B2P-UI-04 Free 英文档实显官方 `MainMenu/Free` EN ⇒ `Free`");
                    Tr(cEn.Find("Price Icon") == null, "B2P-UI-04 Free 英文档不建价格图标节点（原版 SetupFree → Setup(translation) icon null）");
                    Tr(wbEn != null && wbEn.Interactable && !wbEn.GrayedForTest, "B2P-UI-04 Free 可交互、不灰（免费单不拦）");
                    Loc.SetLanguage(AvailableLanguages.Chinese); page.Setup();
                    var cZh = Cell(page, slot); var wbZh = PriceButton(cZh);
                    C(TextOf(cZh, "Button Text"), "免费", "B2P-UI-04 ★ Free 中文档实显官方 `MainMenu/Free` ZH `免费`（不是 `Free`/`0`）");
                    Tr(cZh.Find("Price Icon") == null, "B2P-UI-04 Free 中文档同样不建价格图标节点");
                    Tr(wbZh != null && wbZh.Interactable && !wbZh.GrayedForTest, "B2P-UI-04 Free 中文档可交互、不灰");
                    Loc.SetLanguage(AvailableLanguages.English); page.Setup();
                }

                // ---- StrikeThrough：屏上文本真带前缀 `<s>` 且不闭合 ----
                {
                    var patch = offs0[slot]; patch.Price = ShopPrice.Of(GameCurrency.gold, 1800, ShopPriceSource.OfflineFixtureSimulated); patch.StrikeThrough = true; offs0[slot] = patch; page.Setup();
                    var cSt = Cell(page, slot); string stText = TextOf(cSt, "Button Text");
                    C(stText, "<s>1,800", "B2P-UI-05 `StrikeThrough=true` 屏上文本 = 原版 `<s>` 前缀 + N0 数值 ⇒ `<s>1,800`");
                    Tr(stText != null && stText.IndexOf("</s>", System.StringComparison.Ordinal) < 0, "B2P-UI-05 …且不闭合（原版只 Insert 开头）");
                    C(PriceIconArt(cSt), "40k_topmarquee_currency_gold", "B2P-UI-05 删除线不改变币种图标（gold ⇒ `40k_topmarquee_currency_gold`）");
                }
                { var unStrike = offs0[slot]; unStrike.StrikeThrough = false; offs0[slot] = unStrike; }   // 夹具卫生：删除线只属于上一格，后续夹具从 false 起

                // ---- 真钱未知 IAP：夹具注入（finally 还原）⇒ `--` + 无图标 + 灰材质 + 硬禁；点击不派发；直调 Buy/DoBuy/ShopData.Buy 全拒绝 ----
                var rmU = ShopPrice.RealMoney(1999, null, ShopPriceSource.OriginalStore);
                {
                    var patch = offs0[slot]; patch.Price = rmU; patch.StrikeThrough = false; offs0[slot] = patch; page.Setup();
                    var cR = Cell(page, slot); var wbR = PriceButton(cR);
                    C(TextOf(cR, "Button Text"), "--", "B2P-UI-06 ★ 夹具真钱未知 IAP（原版 Store 源、无本地化串）⇒ 屏上实显原版字面 `--`");
                    Tr(cR.Find("Price Icon") == null && PriceIconArt(cR) == null, "B2P-UI-06 ★ …不画货币图标（⛔ 金/水晶等都不画）");
                    Tr(wbR != null && wbR.GrayedForTest, "B2P-UI-06 ★ …价钮套原版灰材质（GrayedForTest=true，沿用 A3 口径）");
                    Tr(wbR != null && !wbR.Interactable, "B2P-UI-06 ★★ …且**硬禁用** `Interactable=false`（弹出/点击路径被 WindowButton 早退）");
                    C(ShopTabPage.CanAfford(Pg, slot), false, "B2P-UI-06 `CanAfford` = false（真钱不拿固定游戏币钱包抵）");
                    Tr(page.PriceButtonBlocked(slot), "B2P-UI-06 `PriceButtonBlocked` = true");

                    int aff0 = ShopTabPage.AffordRefusals, pr0 = ShopTabPage.PriceRefusals, own0 = ShopData.OwnedOf(Pg, slot), av0 = ShopData.AvailableOf(Pg, slot);
                    ShopTabPage.LastWaitingPopup = null; ShopTabPage.LastWaitingPopupHadNoButton = false;
                    if (wbR != null) wbR.ClickForTest();
                    C(ShopData.OwnedOf(Pg, slot), own0, "B2P-UI-06 点硬禁的价钮 ⇒ 拥有数不变");
                    C(ShopData.AvailableOf(Pg, slot), av0, "B2P-UI-06 …限购剩余不变");
                    C(ShopTabPage.AffordRefusals, aff0, "B2P-UI-06 …未进买不起拒绝支（根本没派发 onClick）");
                    C(ShopTabPage.PriceRefusals, pr0, "B2P-UI-06 …未进 `RefusePriceNotPayable`（`WindowButton.Click` 在 `!_interactable` 早退 ⇒ 不派发）");
                    Tr(ReferenceEquals(ShopTabPage.LastWaitingPopup, null), "B2P-UI-06 …不弹等待窗、不弹任何窗");

                    string gotPage = page.Buy(slot);
                    C(gotPage, ShopData.BuyRealMoney, "B2P-UI-06 ★★ 直调 `ShopTabPage.Buy`（绕过按钮）⇒ 数据层拒绝，回 `ShopData.BuyRealMoney`");
                    C(ShopData.PurchaseSucceeded(gotPage), false, "B2P-UI-06 …该哨兵算失败（`PurchaseSucceeded=false`）");
                    C(ShopTabPage.PriceRefusals, pr0 + 1, "B2P-UI-06 …走 `RefusePriceNotPayable` 记一次（出声兜底）");
                    C(ShopTabPage.LastPriceRefusedPage, Pg, "B2P-UI-06 …记的页 = Pg(1)");
                    C(ShopTabPage.LastPriceRefusedIndex, slot, "B2P-UI-06 …记的件 = " + slot);
                    C(ShopTabPage.AffordRefusals, aff0, "B2P-UI-06 …没被误记成「买不起」");
                    Tr(ReferenceEquals(ShopTabPage.LastWaitingPopup, null), "B2P-UI-06 …`Buy` 拒绝早于等待窗（不闪 `正在处理您的购买…`）");
                    C(ShopData.OwnedOf(Pg, slot), own0, "B2P-UI-06 …拥有数仍不变");
                    C(ShopData.AvailableOf(Pg, slot), av0, "B2P-UI-06 …限购仍不变");

                    string gotData = ShopData.Buy(Pg, slot);
                    C(gotData, ShopData.BuyRealMoney, "B2P-UI-06 ★★ 直调 `ShopData.Buy` ⇒ 同样拒绝 `BuyRealMoney`");
                    C(ShopData.PurchaseSucceeded(gotData), false, "B2P-UI-06 …`PurchaseSucceeded=false`");
                    C(ShopData.OwnedOf(Pg, slot), own0, "B2P-UI-06 …`ShopData.Buy` 拒绝后拥有数不变");
                    C(ShopData.AvailableOf(Pg, slot), av0, "B2P-UI-06 …限购不变");
                }

                // ---- 真钱但有本地化 IAP 串：按原版只显示该串；离线仍硬禁 + 数据层拒绝（明确边界）----
                {
                    var patch = offs0[slot]; patch.Price = ShopPrice.RealMoney(1999, "$29.99", ShopPriceSource.OriginalStore); offs0[slot] = patch; page.Setup();
                    var cK = Cell(page, slot); var wbK = PriceButton(cK);
                    C(TextOf(cK, "Button Text"), "$29.99", "B2P-UI-07 ★ 真钱 + 本地化 IAP 串 `$29.99` ⇒ 屏上原样印该串（⛔ 不是 Amount 的 1,999，也不是 Amount/100 的 19.99）");
                    Tr(cK.Find("Price Icon") == null, "B2P-UI-07 …不画货币图标");
                    Tr(wbK != null && !wbK.Interactable && wbK.GrayedForTest, "B2P-UI-07 离线边界：有 IAP 串只解决**显示**；无真实支付通道 ⇒ 仍硬禁 + 灰");
                    int prK = ShopTabPage.PriceRefusals, ownK = ShopData.OwnedOf(Pg, slot), avK = ShopData.AvailableOf(Pg, slot);
                    ShopTabPage.LastWaitingPopup = null;
                    string gotK = page.Buy(slot);
                    C(gotK, ShopData.BuyRealMoney, "B2P-UI-07 直调 `Buy` ⇒ 仍拒绝 `BuyRealMoney`（⛔ 绝不调用任何真实支付）");
                    C(ShopTabPage.PriceRefusals, prK + 1, "B2P-UI-07 …`RefusePriceNotPayable` +1");
                    Tr(ReferenceEquals(ShopTabPage.LastWaitingPopup, null), "B2P-UI-07 …不开等待窗");
                    C(ShopData.OwnedOf(Pg, slot), ownK, "B2P-UI-07 …拥有数不变");
                    C(ShopData.AvailableOf(Pg, slot), avK, "B2P-UI-07 …限购不变");
                    C(ShopData.Buy(Pg, slot), ShopData.BuyRealMoney, "B2P-UI-07 `ShopData.Buy` 对已知 IAP 串的真钱报价也拒绝（离线无支付）");
                }

                // ---- unavailable / 未定义币种：`--` + 无图标 + 硬禁 + 数据层拒绝 ----
                {
                    var patch = offs0[slot]; patch.Price = ShopPrice.Unavailable(ShopPriceSource.OfflineFixtureSimulated); offs0[slot] = patch; page.Setup();
                    var cU = Cell(page, slot); var wbU = PriceButton(cU);
                    C(TextOf(cU, "Button Text"), "--", "B2P-UI-08 `GameCurrency.unavailable` ⇒ 屏上 `--`");
                    Tr(cU.Find("Price Icon") == null, "B2P-UI-08 …不画图标");
                    Tr(wbU != null && !wbU.Interactable && wbU.GrayedForTest, "B2P-UI-08 …硬禁 + 灰");
                    int prU = ShopTabPage.PriceRefusals, ownU = ShopData.OwnedOf(Pg, slot);
                    string gotU = page.Buy(slot);
                    C(gotU, ShopData.BuyPriceUnavailable, "B2P-UI-08 直调 `Buy` ⇒ `BuyPriceUnavailable`");
                    C(ShopData.PurchaseSucceeded(gotU), false, "B2P-UI-08 …算失败");
                    C(ShopTabPage.PriceRefusals, prU + 1, "B2P-UI-08 …拒绝出声计数 +1");
                    C(ShopData.OwnedOf(Pg, slot), ownU, "B2P-UI-08 …拥有数不变");
                    C(ShopData.Buy(Pg, slot), ShopData.BuyPriceUnavailable, "B2P-UI-08 `ShopData.Buy` 同样拒绝 `BuyPriceUnavailable`");

                    var patch2 = offs0[slot]; patch2.Price = ShopPrice.Of((GameCurrency)999, 10, ShopPriceSource.OfflineFixtureSimulated); offs0[slot] = patch2; page.Setup();
                    var cB = Cell(page, slot); var wbB = PriceButton(cB);
                    C(TextOf(cB, "Button Text"), "--", "B2P-UI-08 未定义币种 999 ⇒ `--`");
                    Tr(wbB != null && !wbB.Interactable && wbB.GrayedForTest, "B2P-UI-08 未定义币种 ⇒ 硬禁 + 灰");
                    C(ShopData.Buy(Pg, slot), ShopData.BuyPriceUnavailable, "B2P-UI-08 `ShopData.Buy` 拒绝未定义币种");
                    C(page.Buy(slot), ShopData.BuyPriceUnavailable, "B2P-UI-08 `ShopTabPage.Buy` 拒绝未定义币种");
                }

                // ---- 弹窗 BoosterInfoPopup：同一笔真钱未知报价 ⇒ ShownPrice `--` + 价签硬禁 + 点击不进 Buy + 直调 Buy 不记账 ----
                {
                    var patch = offs0[slot]; patch.Price = rmU; patch.StrikeThrough = false; offs0[slot] = patch; page.Setup();
                    int ownP = ShopData.OwnedOf(Pg, slot), prP = ShopTabPage.PriceRefusals;
                    BoosterInfoPopup pop = null;
                    try
                    {
                        pop = page.OpenBoosterInfo(slot);
                        Tr(pop != null, "B2P-UI-09 前提：`OpenBoosterInfo` 真开出 `BoosterInfoPopup`（否则下面几条等于没验）");
                        if (pop != null)
                        {
                            C(pop.ShownPrice, "--", "B2P-UI-09 ★ 弹窗价签文本 = 原版 `--`（真钱未知 IAP）");
                            var pb = pop.BuyButtonForTest;
                            Tr(pb != null, "B2P-UI-09 前提：弹窗价签 `BuyButtonForTest` 在");
                            Tr(pb != null && pb.GrayedForTest, "B2P-UI-09 ★ 弹窗价签套灰材质（GrayedForTest）");
                            Tr(pb != null && !pb.Interactable, "B2P-UI-09 ★ 弹窗价签硬禁用 `Interactable=false`");
                            int calls0 = pop.BuyCallsForTest;
                            if (pb != null) pb.ClickForTest();
                            C(pop.BuyCallsForTest, calls0, "B2P-UI-09 ★ 点硬禁的弹窗价签 ⇒ 不派发 onClick，不进 `BoosterInfoPopup.Buy`（BuyCallsForTest 不增）");
                            ShopTabPage.LastWaitingPopup = null;
                            pop.Buy();
                            C(pop.BuyCallsForTest, calls0 + 1, "B2P-UI-09 直调 `pop.Buy()` ⇒ 进了入口计数 +1（随后被数据层闸挡）");
                            C(ShopData.OwnedOf(Pg, slot), ownP, "B2P-UI-09 ★ …拥有数不变（不记账、不发货）");
                            C(ShopTabPage.PriceRefusals, prP, "B2P-UI-09 …弹窗自带闸先返回（不算页层拒绝）；⛔ 不触碰真实支付");
                            Tr(ReferenceEquals(ShopTabPage.LastWaitingPopup, null), "B2P-UI-09 …不开等待窗/不弹任何窗");
                            Tr(pb != null && !pb.Interactable && pb.GrayedForTest, "B2P-UI-09 …直调之后价签仍灰且硬禁（不被失败回调洗白成可点）");
                        }
                    }
                    finally
                    {
                        if (pop != null) { try { pop.Close(); } catch (System.Exception) { } }
                    }
                }

                // ---- 币种决定钱包键（判别力）：Sautekh Booster 的 Type/Name 在旧猜法下是 gold；夹具给它 gachaTickets 1000 ----
                {
                    var patch = offs0[slot]; patch.Price = ShopPrice.Of(GameCurrency.gachaTickets, 1000, ShopPriceSource.OfflineFixtureSimulated); offs0[slot] = patch;
                    try
                    {
                        Wallet.Gold["40k_topmarquee_currency_gold"] = 5000;            // 金：够（字面量键，⛔ 不读被测常量）
                        Wallet.Gold["40K_icon_ticket_bundle"] = 500;                   // 票券：不够（1000 > 500）
                        page.Setup();
                        var cW1 = Cell(page, slot); var wbW1 = PriceButton(cW1);
                        C(TextOf(cW1, "Button Text"), "1,000", "B2P-UI-10 夹具 gachaTickets 1000 ⇒ 文本 `1,000`");
                        C(PriceIconArt(cW1), "40k_topmarquee_currency_ticket", "B2P-UI-10 …图标 = 票券小图 `40k_topmarquee_currency_ticket`");
                        C(ShopTabPage.CanAfford(Pg, slot), false, "B2P-UI-10 ★★ 票券钱包 500 < 1000 ⇒ 买不起（金币钱包 5000 无关）｜🧨 改回按 Type/Name 猜 gold ⇒ 本条红");
                        Tr(wbW1 != null && !wbW1.Interactable && wbW1.GrayedForTest, "B2P-UI-10 ★★ …价钮硬禁 + 灰（买不起档）");
                        Wallet.Gold["40k_topmarquee_currency_gold"] = 500;             // 金：不够
                        Wallet.Gold["40K_icon_ticket_bundle"] = 5000;                  // 票券：够
                        page.Setup();
                        var cW2 = Cell(page, slot); var wbW2 = PriceButton(cW2);
                        Tr(wbW2 != null && wbW2.Interactable && !wbW2.GrayedForTest, "B2P-UI-10 ★★ 票券钱包 5000 ≥ 1000 ⇒ 买得起、可交互（金币钱包 500 无关）｜🧨 把币种写死 gold ⇒ 本条红");
                        C(PriceIconArt(cW2), "40k_topmarquee_currency_ticket", "B2P-UI-10 …图标仍随币种 = 票券");
                    }
                    finally
                    {
                        Wallet.Gold.Clear();
                        foreach (var kv in savedWallet) Wallet.Gold[kv.Key] = kv.Value;
                    }
                }
            }
            finally
            {
                offs0[slot] = saved;                                       // 🔴 夹具原样放回（生产表零污染）
                ShopTabPage.LastWaitingPopup = prevWaitRef; ShopTabPage.LastWaitingPopupHadNoButton = prevWaitHad;
                ShopData.ResetForTest();
                if (page != null) page.Setup();
            }
        }
        finally
        {
            try { if (host != null) Object.DestroyImmediate(host.gameObject); } catch (System.Exception) { }
            Wallet.Gold.Clear();
            foreach (var kv in savedWallet) Wallet.Gold[kv.Key] = kv.Value;
            ShopData.DeleteStoreForTest();
            ShopData.ResetForTest();
            ShopData.DeleteStoreForTest();
            ShopData.OverrideDir = prevDir;
            Thread.CurrentThread.CurrentCulture = prevCulture;
            Loc.SetLanguage(prevLang);
            Loc.PersistOverride = prevPersist;
        }
    }
}
