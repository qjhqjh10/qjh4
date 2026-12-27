// OfflineShopLedger.cs — 会话446 · SHELL-SHOP-001 Phase C：**真实卡包离线交易引擎 + 真实报价闸**
//
// ============================ 一、先回答「原版真实价格在哪」============================
//  结论（会话446 现读，只读 d:/2 与 E:/warpforge）：**本机没有任何一件真实卡包的原版 store 报价（币种 + 金额）**。
//  查过的地方 / 关键词（⛔ 不是没找就下结论）：
//   · `d:/2/新解包资源/assets_full`（91 个 bundle 目录，AssetRipper 导出）全量 MonoBehaviour JSON 按 `price|Price|priceGold|goldPrice|goldCost|cost|Cost` 扫：
//     只有 `Campaign Node Data`（战役节点 Cost）、`Premium Campaign Store`（13 条 **Premium Campaign** 真钱 1999，`transactionLocation=5`，
//     不是卡包报价）、1 条场景组件。按 `offers|availability|offerLists|sku|"Currency":数字` 扫：唯一带价格/availability 的仍是 `Premium Campaign Store`。
//   · 原始 `Booster Pack *.json`（11 份 `ShopContainer`，`assets_full/bundle_cosmeticsso_assets_all/MonoBehaviour/`）：字段只有
//     `uniqueId/containerType/cardArmy/expansion/dropTableItems/securedItems/containerItems/currencyItems/visualPrefab/containerPreviewImage/legendaryContainer/containerNameKey/...`
//     —— **没有 price / cost / amount 字段**（`currencyItems` 是容器内容奖励，不是售价）。`booster_tables.json` 只转写容器/掉落表，也没有价格。
//   · `Everguild.LiveOps/ShopElement.cs`：`public CurrencyValue price; public int availability; public string sku;` —— 价格是 **store 数据实例**的字段；
//     `FixedStoreData.Items` 由 `ShopOfferList.offers` 展开；`ShopOfferList.cs` 只有 `id/offers`。
//   · 原始 `level0`（UnityPy 清点 147 个 MonoBehaviour）：`Shop Config` GameObject 的组件是 `ShopConfigProvider`（从 PlayFab TitleData 解包）；
//     `ShopConfig.cs` 的 `offerLists` 是远端配置，客户端包里没有实例。`resources.assets` 原始字节搜 `Booster|offerLists|availability|Currency|price|Price|sku` 均 0 命中（`Booster` 0）。
//   · `d:/2/关服前存档`（PC/Android 旧档 + 旧 Unity 缓存 3 个包）、`d:/2/远端缓存_旧profile_1013/Everguild`（RemoteConfigCache/eventcache/Player.log）：
//     RemoteConfig 只有 EnableTroopVOs/EnableWarlordVOs；无 store/TitleData 快照。
//   · 官方本地化 `Resources/official_loc_13lang.json`：`ShopOffers/GoldTier1..5` 只是资源包文案（400/900/2000/5250/11500 Gold）、
//     `ShopOffers/Descriptions/GoldPackage` 只说「Gold … purchase items such as booster packs」；**没有任何卡包的数字价**。
//   · `E:/warpforge/05_工具/server/data/shop_offers.json`（离线 mod 数据）：`tools/gen_shop_data.py:32-42` 写明 `PRICE = 0` 是用户口径「免费」的 🔶 自设计，
//     `priceGold` 由它写入；`GetStoreItems.json` 的 `Store: []`。⇒ **不是原版证据，不能拿来当真实价格**。
//  ⇒ 因此：**官方带出处报价**的 `VerifiedProduction` 仍为空（不编官方价）。旧 `BoosterOfferShelf` 的 11 个官方容器在显式夹具模式仍是 `--` 硬禁。
//  🆕 会话451（用户 2026-12-27 新口径）：「生产」改对齐**假服务器驱动下原版实际露出的离线 mod 自设店** —— OfflineStorePacks 13 件、每件 `price={Currency:0(gold),Amount:0}`；
//     这是原版离线 mod 自己设计的免费占位（`shop_offers.json priceGold:0`，生成脚本注明 PRICE=0 是自设计），不是官方价。
//     ⇒ 第一版（会话451上半）曾用 `OfflineSelfDesignedFree` gold 0 占位；🆕 **会话451续（用户口径：装入游戏内部的缺口补上）已撤出生产**：
//     🆕 **会话452 用户最高优先裁定：「商店开包价格改为0吧，他就是个开包模拟器，用来体验开包的。」**
//     生产价目改由 **内嵌 `Resources/shop_economy.json`**（`ShopEconomyConfig`，🔶 自己设计的离线开包模拟器配置，**非官方价、不是经济系统**）：正本 13 包全部 **0 gold = 合法免费体验价**。
//     `OfflineSelfDesignedProductionRecords()` 懒读该配置生成 13 条（仅 `offline_mod::` 容器，Source=`OfflineSelfDesignedEconomy`，Evidence 明写非官方/0=免费模拟器）；
//     金额0时本账本 `needsDebit=false` **不碰钱包**，仍真实入库/落盘，随后 UI 自动开真五槽。负数/缺行/坏配置 ⇒ 不进报价簿 ⇒ `--` 灰硬禁（⛔ 不当免费）。
//     正价扣款/余额不足/回滚能力仍保留给注入正价（PHC 合成价 / 测试内存改价）；`VerifiedProduction` 依旧 0；`_syntheticForTest != null` 时整体替换。
//
// ============================ 二、🔶 自己设计（非原版）逐条 ============================
//  🔶 自己设计（非原版）：`OfflineBoosterPriceBook` —— 原版报价由服务端 store 下发（`ShopElement.price`）；离线没有服务器，这里用「只接受带证据记录」的本地登记表对位。
//     只认 `booster_tables.json` 里的真实容器、非负金额、官方 `GameCurrency`、必须带 `Evidence`；`realMoney`（要真实 IAP/支付）与 `unavailable`/未定义一律不收。
//  🔶 自己设计（非原版）：`OfflineShopLedger.TryBuyBooster` —— 原版购买是 PlayFab/云函数在服务端原子完成（扣币 + 发容器实例）；离线本地账本等价物：
//     ① 先校验容器/报价/余额（只读）；② 扣真实 `Wallet`（`_ours_Wallet`，`Shell/DailyData.cs` 的持久钱包）并**回读盘**确认；③ 真实 `Inventories.Containers` +1 并落盘 + 回读确认；
//     ④ 任一步写失败：退币（`Wallet.Grant(+amount)`）/ 撤库存（`Containers.Add(-1)`）并再次落盘 + 回读，绝不返回 Success。失败原因逐档进 `ShopTradeOutcome`，调用方不谎报。
//  🔶 自己设计（非原版）：写盘顺序 = 先钱包、后容器（原版一个远端事务，本地跨两份存档文件没有共同事务）。回滚完整性由 `RolledBack / RollbackIncomplete` 如实上报；回滚也写不进去时记 `RollbackIncompleteCount`。
//  🔶 自己设计（非原版）：`InstallSyntheticPricesForTest` 仅 Editor 自检用，内存里临时给隔离断言一个**合成价**（Evidence 必须明写非原版）；不落盘、不进生产表、不改变任何生产报价。
//  ⛔ 本文件不写任何原版价格数字；不伪造限购/倒计时/促销；`realMoney` 离线仍不调用任何支付。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 离线报价登记的一条（对一个真实 `ShopContainer` 的币种+金额+证据来源）。原版形状 = 服务端 `ShopElement.price`。</summary>
    [Serializable]
    public sealed class BoosterPriceRecord
    {
        public string ContainerId;
        public GameCurrency Currency;
        public int Amount;
        /// <summary>价格从哪来（原版导出文件:行 / 取证记录）。空 ⇒ 不收。⛔ 不接受「猜的/差不多」。 </summary>
        public string Evidence;
    }

    /// <summary>🔶 自己设计（非原版）：离线真实卡包报价闸。生产表为空（没有原版价格真源）；来源/自设计 → 文件头。</summary>
    public static class OfflineBoosterPriceBook
    {
        /// <summary>官方带出处报价的登记处：只收原版 store 硬证记录。会话446 查证后为空（⛔ 不编造）。</summary>
        static readonly BoosterPriceRecord[] VerifiedProduction = new BoosterPriceRecord[0];

        /// <summary>🆕 会话452：🔶 自己设计（非原版）· 复刻内嵌离线开包模拟器价（来自 `Resources/shop_economy.json`，仅 offline_mod:: 容器；正本全 0=免费，注入正价时为正整数）。
        /// 懒生成 + 按 `ShopEconomyConfig.Epoch` 失效重建（⛔ 不在静态字段初始化器里调 Unity Resources API）。</summary>
        static BoosterPriceRecord[] _offlineProductionCache;
        static int _offlineProductionEpoch = -1;

        static BoosterPriceRecord[] OfflineSelfDesignedProductionRecords()
        {
            ShopEconomyConfig.EnsureLoaded();
            int ep = ShopEconomyConfig.Epoch;
            if (_offlineProductionCache != null && _offlineProductionEpoch == ep) return _offlineProductionCache;
            string[] ids = ShopOfflineModShelf.ContainerIds();
            var list = new List<BoosterPriceRecord>(ids.Length);
            for (int i = 0; i < ids.Length; i++)
            {
                ShopPrice p; string ev, why;
                if (!ShopEconomyConfig.TryGetBoosterPrice(ids[i], out p, out ev, out why)) continue;   // 缺行/负数/坏配置 ⇒ 不进报价簿 ⇒ `--` 硬禁（⛔ 不当免费）；显式0合法计入
                list.Add(new BoosterPriceRecord { ContainerId = ids[i], Currency = p.Currency, Amount = p.Amount, Evidence = ev });
            }
            _offlineProductionCache = list.ToArray();
            _offlineProductionEpoch = ep;
            return _offlineProductionCache;
        }

        static List<BoosterPriceRecord> _syntheticForTest;

        /// <summary>官方带出处报价条数（仍 = 0；⛔ 不是 13）。</summary>
        public static int ProductionVerifiedCount { get { return VerifiedProduction.Length; } }
        /// <summary>🆕 会话452：🔶 内嵌开包模拟器配置生效的生产报价条数（正本 = 13，全部合法 gold 0 免费；注入正价时为正整数；缺行/负数/坏配置时 < 13）。</summary>
        public static int OfflineSelfDesignedEconomyCount { get { return OfflineSelfDesignedProductionRecords().Length; } }
        /// <summary>自检注入的合成价条数（生产恒 0；非 null 表示自检覆盖生效）。</summary>
        public static int SyntheticCountForTest { get { return _syntheticForTest != null ? _syntheticForTest.Count : 0; } }

        static bool IsAcceptable(BoosterPriceRecord rec, out string why)
        {
            why = null;
            if (rec == null) { why = "记录为 null"; return false; }
            if (string.IsNullOrEmpty(rec.ContainerId)) { why = "ContainerId 为空"; return false; }
            BoosterContainerRow row;
            if (!BoosterTables.TryGetContainer(rec.ContainerId, out row) || row == null)
            { why = "容器 `" + rec.ContainerId + "` 不在 booster_tables.json（只认真实 ShopContainer）"; return false; }
            if (row.slots == null || row.slots.Length != BoosterOfferShelf.ExpectedSlots)
            { why = "容器 `" + rec.ContainerId + "` 的 slots ≠ " + BoosterOfferShelf.ExpectedSlots; return false; }
            if (rec.Currency == GameCurrency.realMoney)
            { why = "realMoney 要真实 IAP 明细与支付通道；离线没有 ⇒ 拒收（⛔ 不伪造已购）"; return false; }
            if (rec.Amount < 0) { why = "金额为负（" + rec.Amount + "）"; return false; }
            if (string.IsNullOrWhiteSpace(rec.Evidence)) { why = "缺 Evidence（无来源的价格不收）"; return false; }
            ShopPrice p = ShopPrice.Of(rec.Currency, rec.Amount, ShopPriceSource.OriginalStore);
            if (!ShopPriceRules.IsPurchasable(p))
            { why = "币种 " + rec.Currency + "(" + (int)rec.Currency + ") 离线不可付（unavailable/未定义）"; return false; }
            return true;
        }

        /// <summary>🔶 仅 Editor 自检：把一组**合成价**装进内存覆盖表（整体替换；没有 Evidence/非真实容器/真钱/负数的记录逐条拒收并出声）。生产⛔ 不调。</summary>
        public static int InstallSyntheticPricesForTest(params BoosterPriceRecord[] records)
        {
            var list = new List<BoosterPriceRecord>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (records != null)
            {
                for (int i = 0; i < records.Length; i++)
                {
                    string why;
                    var r = records[i];
                    if (!IsAcceptable(r, out why))
                    {
                        Debug.LogWarning("[ShopLedger][PriceBook] 自检合成价第 " + i + " 条被拒：" + why);
                        continue;
                    }
                    if (!seen.Add(r.ContainerId))
                    {
                        Debug.LogWarning("[ShopLedger][PriceBook] 自检合成价第 " + i + " 条被拒：容器 `" + r.ContainerId + "` 重复");
                        continue;
                    }
                    list.Add(new BoosterPriceRecord { ContainerId = r.ContainerId, Currency = r.Currency, Amount = r.Amount, Evidence = r.Evidence });
                }
            }
            _syntheticForTest = list;
            return list.Count;
        }

        /// <summary>清掉自检合成价覆盖，回到生产真表（空）。</summary>
        public static void ClearSyntheticPricesForTest() { _syntheticForTest = null; }

        /// <summary>这一容器有没有**带证据、离线可付**的报价。返回的 `ShopPrice` 是本次推导值；`evidence` 逐字带出来源。
        /// 优先序：① 自检合成价（有则整体替换）② 官方带出处 `VerifiedProduction`（空）③ 🆕 会话452 内嵌开包模拟器 `Resources/shop_economy.json`（仅 offline_mod:: 容器，正本 gold 0 免费/注入正价，Source=OfflineSelfDesignedEconomy）。
        /// 🆕 用户口径：购买/扣款/发卡/开包全部是**本地离线模拟，不联网、不调用云/PlayFab/真钱支付**。</summary>
        public static bool TryGetTradablePrice(string containerId, out ShopPrice price, out string evidence)
        {
            price = default(ShopPrice);
            evidence = null;
            if (string.IsNullOrEmpty(containerId)) return false;
            if (_syntheticForTest != null)
                return TryFind(_syntheticForTest, containerId, ShopPriceSource.OriginalStore, out price, out evidence);
            if (TryFind(VerifiedProduction, containerId, ShopPriceSource.OriginalStore, out price, out evidence)) return true;
            return TryFind(OfflineSelfDesignedProductionRecords(), containerId, ShopPriceSource.OfflineSelfDesignedEconomy, out price, out evidence);
        }

        static bool TryFind(IList<BoosterPriceRecord> src, string containerId, ShopPriceSource source, out ShopPrice price, out string evidence)
        {
            price = default(ShopPrice);
            evidence = null;
            if (src == null) return false;
            for (int i = 0; i < src.Count; i++)
            {
                var rec = src[i];
                if (rec == null || !string.Equals(rec.ContainerId, containerId, StringComparison.Ordinal)) continue;
                string why;
                if (!IsAcceptable(rec, out why)) continue;
                price = ShopPrice.Of(rec.Currency, rec.Amount, source);
                evidence = rec.Evidence;
                return true;
            }
            return false;
        }

        public static bool HasTradablePrice(string containerId)
        {
            ShopPrice p; string ev;
            return TryGetTradablePrice(containerId, out p, out ev);
        }
    }

    public enum ShopTradeFailure
    {
        None = 0,
        UnknownContainer = 1,
        PriceUnavailable = 2,
        UnsupportedCurrency = 3,
        PersistenceUnavailable = 4,
        InsufficientFunds = 5,
        WalletWriteFailed = 6,
        ContainerWriteFailed = 7,
    }

    /// <summary>一笔真实卡包离线交易的结果读数（日志/断言/调用方用；⛔ 别只看布尔把回滚未完成当普通失败）。</summary>
    public struct ShopTradeOutcome
    {
        public bool Success;
        public ShopTradeFailure Failure;
        public string Reason;
        public string ContainerId;
        public GameCurrency Currency;
        public int PriceAmount;
        public string PriceEvidence;
        /// <summary>钱包记账键（`ShopPriceRules.WalletKeyOf`）；免费档为 null。</summary>
        public string WalletKey;
        public int WalletBefore, WalletAfter;
        public int OwnedBefore, OwnedAfter;
        /// <summary>成功时 = 确实净扣了款；失败时为 true ⇒ 退款没落回（与 `RollbackIncomplete` 同义）。</summary>
        public bool WalletDebited;
        /// <summary>这次失败走过「改内存/写盘后撤回」并已确认恢复（不足/未知/无价等前置拒绝 = false，因为根本没动）。</summary>
        public bool RolledBack;
        /// <summary>写失败且回滚未能确认（⛔ 绝不能当已回滚；必须出声）。</summary>
        public bool RollbackIncomplete;
        /// <summary>成功时 = 钱包与容器两份盘上都已回读确认。</summary>
        public bool Persisted;
    }

    /// <summary>🔶 自己设计（非原版）：真实卡包离线交易账本（扣真实钱包 → 入真实容器背包 → 原子回滚/回读确认）。判据/自设计 → 文件头。</summary>
    public static class OfflineShopLedger
    {
        public static int SuccessCount { get; private set; }
        public static int FailureCount { get; private set; }
        public static int RollbackIncompleteCount { get; private set; }
        public static ShopTradeOutcome LastOutcome { get; private set; }

        public static void ResetCountersForTest()
        {
            SuccessCount = 0; FailureCount = 0; RollbackIncompleteCount = 0; LastOutcome = default(ShopTradeOutcome);
        }

        static ShopTradeOutcome Fail(ShopTradeOutcome oc, ShopTradeFailure failure, string reason)
        {
            oc.Success = false; oc.Failure = failure; oc.Reason = reason;
            FailureCount++;
            if (oc.RollbackIncomplete) RollbackIncompleteCount++;
            LastOutcome = oc;
            Debug.LogWarning("[ShopLedger] 真实容器交易失败（" + failure + "）：" + reason);
            return oc;
        }

        /// <summary>读盘上 `_ours_Wallet` 里这一键的落盘值（⛔ 不读内存字典）。</summary>
        static bool TryPersistedWallet(string key, out int amount)
        {
            amount = 0;
            var dto = SaveCenter.Get<WalletSave>(Wallet.SaveKey);
            if (dto == null || dto.gold == null) return false;
            for (int i = 0; i < dto.gold.Length; i++)
            {
                var e = dto.gold[i];
                if (e != null && string.Equals(e.key, key, StringComparison.Ordinal)) { amount = e.amount; return true; }
            }
            return false;
        }

        /// <summary>读盘上真实容器背包 `containers` 里这一容器的落盘数量（中央档优先、旧档兜底；⛔ 不读内存库存）。</summary>
        static bool TryPersistedContainerAmount(string containerId, out int amount)
        {
            amount = 0;
            string name = BoosterInventoryStore.ContainersName;
            string key = SaveKeys.OursInventoryPrefix + name;
            string legacy = InventoryStore.StorePath(name);
            string text = SaveCenter.ReadThroughLegacy(key, legacy);
            if (string.IsNullOrEmpty(text)) return false;
            InventoryStore.StoreDto dto;
            try { dto = JsonUtility.FromJson<InventoryStore.StoreDto>(text); }
            catch (Exception) { return false; }
            if (dto == null || dto.rows == null) return false;
            for (int i = 0; i < dto.rows.Length; i++)
            {
                var r = dto.rows[i];
                if (r != null && string.Equals(r.k, containerId, StringComparison.Ordinal)) { amount = r.amount; return true; }
            }
            return false;
        }

        /// <summary>🔶 自己设计（非原版）：离线买一个**真实**卡包容器（唯一入口；价格只从 <see cref="OfflineBoosterPriceBook"/> 取，调用方不能传价）。
        /// 🆕 用户口径（会话451续）：**本地离线模拟，不联网** —— 扣金币（本地持久 `Wallet`）→ 入库（本地 `Inventories.Containers`/盘）→ 发卡/开包（本地 overlay 掉落表）
        /// 全在游戏进程内完成，不调用任何服务器/PlayFab/真钱支付；跨账号联机才需云，本交易不涉及。
        /// 成功 = 钱扣了（正整数价时真实 `Wallet.Grant(-Amount)` + 盘回读）、容器 +1、两份盘都回读确认；其余一律 Success=false 且不改余额/库存（或已回滚并确认）。</summary>
        public static ShopTradeOutcome TryBuyBooster(string containerId)
        {
            var oc = new ShopTradeOutcome { ContainerId = containerId };

            // ① 真实容器？
            BoosterContainerRow row;
            if (string.IsNullOrEmpty(containerId) || !BoosterTables.TryGetContainer(containerId, out row) || row == null || row.slots == null
                || row.slots.Length != BoosterOfferShelf.ExpectedSlots)
                return Fail(oc, ShopTradeFailure.UnknownContainer, "`" + (containerId ?? "<null>") + "` 不是 booster_tables.json 的 5 槽真实容器 ⇒ 不扣款、不入库");

            // ② 有带证据的离线可付报价？
            ShopPrice price; string evidence;
            if (!OfflineBoosterPriceBook.TryGetTradablePrice(containerId, out price, out evidence) || !ShopPriceRules.IsPurchasable(price))
                return Fail(oc, ShopTradeFailure.PriceUnavailable, "`" + containerId + "` 没有可核报价（官方带出处报价表为空；内嵌开包模拟器 shop_economy.json 未给出该容器的合法非负金币价/配置不可用）⇒ 保持 `--` 灰硬禁，不扣款、不入库、不编价、不当免费");
            oc.Currency = price.Currency; oc.PriceAmount = price.Amount; oc.PriceEvidence = evidence;

            bool pricedCurrency = price.Status == ShopPriceStatus.CurrencyPriced;
            string key = pricedCurrency ? ShopPriceRules.WalletKeyOf(price.Currency) : null;
            if (pricedCurrency && string.IsNullOrEmpty(key))
                return Fail(oc, ShopTradeFailure.UnsupportedCurrency, "币种 `" + price.Currency + "` 没有钱包记账键 ⇒ 不交易");
            oc.WalletKey = key;
            bool needsDebit = pricedCurrency && price.Amount > 0;

            // ③ 真的有盘可写？（纯批处理/没注入目录 ⇒ 不能假装买到）
            if (!SaveCenter.StoreOn || !InventoryStore.StoreOn)
                return Fail(oc, ShopTradeFailure.PersistenceUnavailable, "落盘门关着（SaveCenter.StoreOn=" + SaveCenter.StoreOn + " · InventoryStore.StoreOn=" + InventoryStore.StoreOn
                    + "）⇒ 无法持久，不进行内存假买卖");

            BoosterInventoryStore.EnsureLoaded();
            int ownedBefore = BoosterOpenOwned.OwnedCount(containerId);
            if (ownedBefore == int.MaxValue)
                return Fail(oc, ShopTradeFailure.ContainerWriteFailed, "`" + containerId + "` 库存已达 int 上限 ⇒ 不交易");
            oc.OwnedBefore = ownedBefore; oc.OwnedAfter = ownedBefore;

            int walletBefore = pricedCurrency ? Wallet.Of(key) : 0;
            oc.WalletBefore = walletBefore; oc.WalletAfter = walletBefore;
            if (needsDebit && walletBefore < price.Amount)
                return Fail(oc, ShopTradeFailure.InsufficientFunds, "余额不足：要 " + price.Amount + " " + price.Currency + "（钱包[" + key + "]=" + walletBefore + "）⇒ 不扣款、不入库");

            // ④ 扣款（真实 Wallet.Grant → 写 `_ours_Wallet`）→ 回读盘确认
            bool debitPersisted = false;
            if (needsDebit)
            {
                int expected = walletBefore - price.Amount;
                Wallet.Grant(key, -price.Amount);
                bool writeOk = SaveCenter.LastWriteOk;   // `Wallet.Save()` 走 `SaveCenter.Set` ⇒ 这一次写盘的结果（`_ours_Wallet` 不是旧档镜像键）
                int persisted; bool readOk = TryPersistedWallet(key, out persisted);
                if (!(writeOk && readOk && persisted == expected))
                {
                    // 写失败/没回读到：退币回内存（再次尝试把 before 落回盘），并确认结果
                    bool mayHavePersistedNew = writeOk;
                    oc.WalletDebited = true;
                    Wallet.Grant(key, price.Amount);
                    bool memOk = Wallet.Of(key) == walletBefore;
                    bool diskOk = true;
                    if (mayHavePersistedNew)
                    {
                        int back; diskOk = TryPersistedWallet(key, out back) && back == walletBefore;
                    }
                    oc.WalletAfter = Wallet.Of(key);
                    bool complete = memOk && diskOk;
                    oc.WalletDebited = !complete;      // 仍然被扣着 ⇒ 回滚未完成
                    oc.RolledBack = complete;
                    oc.RollbackIncomplete = !complete;
                    return Fail(oc, ShopTradeFailure.WalletWriteFailed,
                        "扣款落盘失败（writeOk=" + writeOk + " readOk=" + readOk + " 盘上=" + persisted + " 期望=" + expected + "）⇒ "
                        + (complete ? "已退币回滚：内存与盘上余额都回到 " + walletBefore + "，容器库存仍 " + ownedBefore
                                    : "退币/回滚未能确认：内存=" + oc.WalletAfter + " 期望=" + walletBefore + " 磁盘确认=" + diskOk + "（⛔ 回滚未完成，必须出声）"));
                }
                debitPersisted = true;
                oc.WalletDebited = true;
                oc.WalletAfter = expected;
            }

            // ⑤ 入真实容器背包 Inventories.Containers（+1）→ 写 `containers` → 回读盘确认
            var item = new ContainerItem(containerId, containerId);
            Inventories.Containers.Add(item, 1);
            int afterAdd = BoosterOpenOwned.OwnedCount(containerId);
            bool addedExactlyOne = afterAdd == ownedBefore + 1;
            bool saved = addedExactlyOne && BoosterInventoryStore.SaveContainers();
            int persistedOwned = 0; bool persistedRead = saved && TryPersistedContainerAmount(containerId, out persistedOwned);
            bool persistedMatches = saved && persistedRead && persistedOwned == ownedBefore + 1;
            if (!persistedMatches)
            {
                // 撤库存（内存）→ 再把 before 写回盘（若第一次是部分写/双写失败，这一下把它拉回）→ 回读
                Inventories.Containers.Add(item, -1);
                bool invMemOk = BoosterOpenOwned.OwnedCount(containerId) == ownedBefore;
                bool resave = BoosterInventoryStore.SaveContainers();
                int invBack; bool invRead = TryPersistedContainerAmount(containerId, out invBack);
                bool invDiskOk = invRead ? invBack == ownedBefore : (ownedBefore == 0);
                bool invComplete = invMemOk && invDiskOk;

                bool walletComplete = true;
                if (debitPersisted)
                {
                    Wallet.Grant(key, price.Amount);
                    bool wMemOk = Wallet.Of(key) == walletBefore;
                    int wBack; bool wRead = TryPersistedWallet(key, out wBack);
                    bool wDiskOk = wRead && wBack == walletBefore;
                    walletComplete = wMemOk && wDiskOk;
                    oc.WalletDebited = !walletComplete ? true : false;
                }
                oc.WalletAfter = pricedCurrency ? Wallet.Of(key) : 0;
                oc.OwnedAfter = BoosterOpenOwned.OwnedCount(containerId);
                bool complete = invComplete && walletComplete;
                oc.RolledBack = complete;
                oc.RollbackIncomplete = !complete;
                return Fail(oc, ShopTradeFailure.ContainerWriteFailed,
                    "入库落盘失败（加库存后=" + afterAdd + " saveOk=" + saved + " 回读=" + (persistedRead ? persistedOwned.ToString() : "失败") + " 期望=" + (ownedBefore + 1)
                    + "; 重存回滚=" + resave + "）⇒ " + (complete
                        ? "已回滚：容器库存回到 " + ownedBefore + "，钱包退回 " + walletBefore + (needsDebit ? "（已回读盘确认）" : "")
                        : "回滚未能确认：库存 mem=" + invMemOk + " disk=" + invDiskOk + " · 钱包 complete=" + walletComplete + "（⛔ 回滚未完成，必须出声）"));
            }

            oc.Success = true; oc.Failure = ShopTradeFailure.None; oc.Reason = null; oc.Persisted = true;
            oc.WalletDebited = needsDebit; oc.OwnedAfter = ownedBefore + 1;
            if (pricedCurrency) oc.WalletAfter = needsDebit ? walletBefore - price.Amount : walletBefore;
            SuccessCount++; LastOutcome = oc;
            Debug.Log("[ShopLedger] 真实容器购买成功：`" + containerId + "` · 价 " + price.Amount + " " + price.Currency + " · 钱包[" + (key ?? "-") + "] "
                    + walletBefore + " → " + oc.WalletAfter + " · 库存 " + ownedBefore + " → " + oc.OwnedAfter + " · 两份盘回读确认"
                    + (string.IsNullOrEmpty(evidence) ? "" : " · 价源：" + evidence));
            return oc;
        }
    }
}
