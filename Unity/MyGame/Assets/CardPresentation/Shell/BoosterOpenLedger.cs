// BoosterOpenLedger.cs — 会话447 · SHELL-SHOP-001：**真实容器开包 = 扣包 + 原版五槽摇卡 + 真发卡入库存 + 30 包保底计数持久化**（一个本地事务）
//
// ============================ 一、原版真值（会话447 现读 d:/2，⛔ 不是估的）============================
//  ① 开包调用链（`d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/ShopContainerV2.cs:113-125,152-177` ·
//     `ContainerService.cs` · `decomp_full/ContainerService__OpenContainer.c`）：
//        ShopContainerV2.Open(instanceId) → PlayfabWrapper.UnlockContainerV2(instanceId) → 服务端摇 5 张并回 `UnlockContainerResult`：
//          `{ RewardInfo[] items; Dictionary<string,CrateInfo> crateCounters; Dictionary<string,Dictionary<string,int>> droptableCounters; }`（UnlockContainerResult.cs）
//        回包成功（`_Open_g__OnSuccess_0`）：`PlayerDataManager.crateCounters = result.crateCounters;` · `droptableCounters = result.droptableCounters;`
//          · **`InventoryManager.Remove(instanceId, 1)`**（扣掉那一个容器实例）· `onComplete(result.items)`。
//        `ContainerService._OpenContainer_g__OnComplete_0`（带 VisualPrefab 的真实卡包）：
//          **先 `RewardService.Collect(rewards, showAnimation:false, …)`**（= 真把奖励发进玩家库存/收藏），**再**开 `BoosterPackOpenWindow.Initialize(RawCardScript 列表)` 展示；
//          关窗回调才走 `onComplete`。⇒ **发卡在开包时发生，开包窗只是展示**；展示的卡 = 已入库的卡。
//  ② 发卡落点（`RewardService.cs:204-760` `CollectSingleReward`）：卡（`RawCardScript : PlayerItem : ObtainableItem`）走 `CollectItemReward<ObtainableItem>`
//     ⇒ `InventoryManager.Add<T>(reward.Item, reward.InstanceID, reward.Quantity)`（`InventoryManager.cs` 的 `Add<T>`；`InventoryManager__Add.c` 的 `ItemInstance` 支同样是 `Add<object>`）。
//     本工程等价物 = `Inventories.Cards`（`CardInventory : Inventory<CardDef>`，`CardProgress.Owned(id,rarity)` 的正本；`CardProgress.AddOwned` 同时写 `cards` 背包与 `CardProgress` 存档）。
//  ③ 重复卡规则（`CardCounterDisplay.cs:29-78` `Initialize` · `SetDuplicateCounter`）：
//       `owned = GetOwnedCount<RawCardScript>(card)`；`usable = min(owned, GameplayVariablesData.GetMaxCopiesInDeck(rarity, type))`；`spares = owned − usable`。
//     ⇒ **重复卡 = 拥有数照常 +1**，没有「自动转尘埃」这一步；超过卡组上限的部分是「多余副本 spares」，由玩家 `PlayerDataManager.SellSpareCards → SellBulkCard → 云函数 sellCard`
//     卖掉换资源（完成回调 `ProcessCardsSold`：读回包 `Amount`、记 `SendGemsTransaction`）。资源种类/单价在服务端 CloudScript，本地无判据。
//     本工程已有 `CardProgress.Spares(id,rarity)`（同一算式）与 `CardDetailPopup.CardSell`（🔶 自定单价 5/10/25/50、本地把 spares 折成金币）。
//     ⇒ 本层只负责「拥有数真 +1」（新卡/重复卡一视同仁）；重复卡自然变成 spares，可经既有 CardSell 换成 `Wallet.KeyGold`。
//  ④ 保底（30 包）：
//     · 官方词条（`Resources/official_loc_13lang.json`）`MenuShop/BoosterInfo/LegendaryTooltip`：
//         EN "A legendary card is guaranteed in at most every 30 opened booster packs." ZH "在最多每30个打开的增强包中，都保证有一张传奇张牌。"
//       `MenuShop/BoosterInfo/LegendaryCount` "Boosters opened since last Legendary: {0}"。⇒ **30 包保底传奇是官方机制，不是我们旧文案**。
//     · 原版 `BoosterInfoPopup.ToFocus`（`BoosterInfoPopup.cs:96-153`）：key = 报价 Items 里第一件 `ShopContainerBase` 的 `ItemId`（= 容器 id）；
//         `crateCounters = PlayerDataManager.crateCounters`；`slider.value = CratesSinceLastLegendary / 30.0f`；文本 `CratesSinceLastLegendary + "/30"`（**分母 30 是客户端字面量**）；无记录 ⇒ 0。
//     · `CrateInfo`（CrateInfo.cs）：`{ int CratesOpened; int CratesOpenedLeg; int LastLegCrateIndex; }`，`CratesSinceLastLegendary => CratesOpened − LastLegCrateIndex`。
//     · 计数存哪：`PlayerDataManager.crateCounters`（原版是 PlayFab 玩家数据；`PlayerDataKey.CrateCounters` — 本工程 `SaveKeys.CrateCounters = "CrateCounters"` 一直空缺，本文件落这里）。
//       谁改它：**只有服务端**。`UnlockContainerResult.crateCounters` 每次开包整表覆盖（`ShopContainerV2._Open_g__OnSuccess_0` / `DropTableContainer._Open_g__OnSuccess_0`）；客户端从不自增、不判阈值。
//     · 何时重置：`CratesSinceLastLegendary = CratesOpened − LastLegCrateIndex` ⇒ 只在服务端记到「出了传奇」时把 `LastLegCrateIndex` 推到当前 `CratesOpened`，差值归零。
//     · 保底容器：`ShopContainerBase.LegendaryContainer` / `ShopContainerV2` 序列化字段 `legendaryContainer`（`LoadableReference<ShopContainerBase>`）。
//       原始 SO 实读：`Booster Pack Ultramarines.legendaryContainer.targetId = "Booster Pack Legendary Ultramarines"`（其余基础包同理；6 个基础包有链接，5 个 Legendary 变体自身无链接）。
//       普通基础包槽位 = [`DT X All R2+`, `DT X All` ×4]；Legendary 变体槽位 = [`DT X R4`, `DT X All` ×4] ⇒ 第一槽改从 R4（纯传奇掉落表）摇。
//       实读 `booster_tables.json` + `cards_engine.json`：全部 R4 表里的卡 rarity 都是 `legendary`（逐表核对 0 例外）⇒ 用 Legendary 容器摇 = 该包必含 ≥1 张传奇。
//     · 另一路 `DropTableContainer.requiredOpeningsToSpecialItem`（Gacha）是「特殊物品」计数高亮（`GachaCratePanel.RefreshVisuals`：`CratesSinceLastLegendary >= requiredOpeningsToSpecialItem` 且还有未收集特殊物品才抖），不是卡包 30 包保底，本文件不混用。
//
// ============================ 二、🔶 自己设计（非原版）逐条 ============================
//  🔶 自己设计（非原版）：**离线本地账本 `BoosterOpenLedger.TryOpenRealContainer`** —— 原版由 PlayFab 云函数 `UnlockContainerV2` 在服务端原子完成「扣实例 + 摇卡 + 发卡 + 回计数」；
//     离线没有服务端 ⇒ 这里用本地事务等价：
//        ① 只读校验（容器在表里 / 真实库存 >0 / 摇表能解出卡 / 强制保底时数据自洽）→ 不动任何状态；
//        ② 扣 `Inventories.Containers` 1 并落盘回读；③ 逐张 `CardProgress.AddOwned(id, rarity, +1)`（= 真发进 `Inventories.Cards` + `CardProgress` 两处存档）；
//        ④ 写 `crateCounters` 到 `SaveCenter` 的 `SaveKeys.CrateCounters`；⑤ 三段任一失败 ⇒ 逆序回滚（退卡、退包、退计数）并回读确认，绝不返回成功。
//  🔶 自己设计（非原版）：**离线保底触发点**——原版阈值判定在服务端（客户端只拿回包计数）。本地按官方词义「at most every 30 opened booster packs」：
//        `CratesSinceLastLegendary >= 29` 时**本次**（自上次传奇起第 30 包）必须出传奇 ⇒ 本次卡位改从 `legendaryContainer.targetId` 那个 Legendary 容器的槽位摇（同 seed，可复现），
//        开完若有传奇（自然出或保底出）则 `LastLegCrateIndex = CratesOpened`（差值归 0），否则差值 +1。`CratesOpened` 每成功开一包 +1；`CratesOpenedLeg` 按字段名语义记「出传奇的包数」（客户端不读它，语义为推断）。
//        无 `legendaryContainer` 链接的容器（Legendary 变体本身）不做替换（它们第一槽本就是 R4）；若数据坏了（强制时摇不出传奇）则**开包失败且不扣**并出声，不伪造传奇。
//  🔶 自己设计（非原版）：`SaveKeys.CrateCounters` 的本地 payload 形状 `{"version":1,"counters":[{key,cratesOpened,cratesOpenedLeg,lastLegCrateIndex}]}`（JsonUtility 数组；原版远端 schema 未导出）。
//  🔶 自己设计（非原版）：回滚顺序/确认口径照 `OfflineShopLedger`（`RolledBack` / `RollbackIncomplete` 如实上报）；本地跨多个存档文件没有共同事务。
//  ⛔ 本文件不抽真实卡池：卡 id / 权重 / 槽位全来自只读的 `BoosterTables`（SO 生成）；⛔ 不用 `RollPack` 自拟算法发卡。
using System;
using System.Collections.Generic;
using UnityEngine;
using RuleEngine;

namespace CardPresentation
{
    /// <summary>原版 `CrateInfo` 的持久化条目（字段名不同是为了 JsonUtility 扁平序列化；语义一一对应 CrateInfo.cs）。</summary>
    [Serializable]
    public sealed class BoosterCrateCounter
    {
        /// <summary>= 原版 `ShopContainerBase.CrateCounterKey`（原始 SO 无 `customCrateCounterKey` ⇒ `GetID()` = 容器 uniqueId）。</summary>
        public string key;
        /// <summary>= `CrateInfo.CratesOpened`（累计开包数）。</summary>
        public int cratesOpened;
        /// <summary>= `CrateInfo.CratesOpenedLeg`（🔶 语义按字段名推断：出传奇的包数；客户端从不读它）。</summary>
        public int cratesOpenedLeg;
        /// <summary>= `CrateInfo.LastLegCrateIndex`（最近一次出传奇时的 `CratesOpened`）。</summary>
        public int lastLegCrateIndex;

        public BoosterCrateCounter Clone() { return new BoosterCrateCounter { key = key, cratesOpened = cratesOpened, cratesOpenedLeg = cratesOpenedLeg, lastLegCrateIndex = lastLegCrateIndex }; }
        /// <summary>≡ 原版 `CrateInfo.CratesSinceLastLegendary`（`CratesOpened − LastLegCrateIndex`；坏档负值按 0 计）。</summary>
        public int SinceLastLegendary { get { int d = cratesOpened - lastLegCrateIndex; return d < 0 ? 0 : d; } }
    }

    /// <summary>🔶 自己设计（非原版）：`SaveKeys.CrateCounters` 的本地 payload（原版远端 schema 未导出）。</summary>
    [Serializable]
    public sealed class BoosterCrateCountersSave
    {
        public int version = 1;
        public BoosterCrateCounter[] counters;
    }

    public enum BoosterOpenFailure
    {
        None = 0,
        InvalidContainer = 1,
        NoStock = 2,
        RollFailed = 3,
        LotteryDataInvalid = 4,
        ContainerWriteFailed = 5,
        CardGrantFailed = 6,
        CounterWriteFailed = 7,
    }

    /// <summary>一次真实容器开包的完整读数（日志/断言用；⛔ 别只看布尔把回滚未完成当普通失败）。</summary>
    public struct BoosterOpenOutcome
    {
        public bool Success;
        public BoosterOpenFailure Failure;
        public string Reason;
        public string ContainerId;
        /// <summary>实际用来摇卡的容器 id：普通 = `ContainerId`；保底触发 = `legendaryContainer.targetId`。</summary>
        public string RolledContainerId;
        /// <summary>本次是否走了 30 包保底（用 Legendary 容器槽位）。</summary>
        public bool GuaranteeApplied;
        public bool HasLegendaryLink;
        public int CratesSinceBefore, CratesSinceAfter;
        public int CratesOpenedBefore, CratesOpenedAfter;
        public bool LegendaryHit;
        /// <summary>本次开出的 5 张（顺序 = 卡位顺序 = 展示顺序）。</summary>
        public string[] CardIds;
        /// <summary>与 `CardIds` 对齐：每张卡开包前的拥有数（重复卡 = 已有数）。</summary>
        public int[] OwnedBefore;
        /// <summary>与 `CardIds` 对齐：每张卡本次 +1 之后应有的拥有数。</summary>
        public int[] OwnedAfterExpected;
        /// <summary>成功时 = 卡库存 + 计数都已落盘回读（或按设计不落盘的纯内存自检档）。</summary>
        public bool Persisted;
        /// <summary>失败时 = 走过逆序回滚并已确认恢复（前置拒绝 = false，因为根本没动）。</summary>
        public bool RolledBack;
        /// <summary>回滚也未能确认（⛔ 绝不能当已回滚）。</summary>
        public bool RollbackIncomplete;
    }

    /// <summary>🔶 自己设计（非原版）：真实容器开包发卡 + 保底计数账本。判据/自设计 → 文件头。</summary>
    public static class BoosterOpenLedger
    {
        /// <summary>原版 `BoosterInfoPopup.ToFocus` 的 "/30" 字面量（官方词条 LegendaryTooltip 同义）。</summary>
        public const int GuaranteeThreshold = 30;

        /// <summary>原版 `ConfigManager` 的 `PlayerDataKey.CrateCounters`（`SaveKeys.CrateCounters`）。</summary>
        public const string SaveKey = SaveKeys.CrateCounters;

        static readonly Dictionary<string, BoosterCrateCounter> _counters = new Dictionary<string, BoosterCrateCounter>(StringComparer.Ordinal);
        static bool _loaded;

        public static int SuccessCount { get; private set; }
        public static int FailureCount { get; private set; }
        public static int RollbackIncompleteCount { get; private set; }
        /// <summary>保底触发次数（成功开包里 `GuaranteeApplied=true` 的累计；自检读口）。</summary>
        public static int GuaranteeTriggeredCount { get; private set; }
        public static BoosterOpenOutcome LastOutcome { get; private set; }

        public static void ResetCountersForTest()
        {
            SuccessCount = 0; FailureCount = 0; RollbackIncompleteCount = 0; GuaranteeTriggeredCount = 0; LastOutcome = default(BoosterOpenOutcome);
        }

        /// <summary>自检用：清内存 + 复位懒加载闩（**不删盘**）—— 等价「重开进程」。配合 `SaveCenter.OverrideRoot` 隔离目录。</summary>
        public static void ResetForTest()
        {
            _counters.Clear(); _loaded = false; ResetCountersForTest();
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _counters.Clear();
            if (!SaveCenter.StoreOn) return;
            var dto = SaveCenter.Get<BoosterCrateCountersSave>(SaveKey);
            if (dto == null || dto.counters == null) return;
            for (int i = 0; i < dto.counters.Length; i++)
            {
                var c = dto.counters[i];
                if (c == null || string.IsNullOrEmpty(c.key)) continue;
                _counters[c.key] = c.Clone();
            }
        }

        /// <summary>这一容器现在的保底计数快照（副本；无记录 ⇒ null，原版 `crateCounters.GetValueOrDefault` 的缺省档）。</summary>
        public static BoosterCrateCounter Snapshot(string containerId)
        {
            if (string.IsNullOrEmpty(containerId)) return null;
            EnsureLoaded();
            BoosterCrateCounter c;
            return _counters.TryGetValue(containerId, out c) && c != null ? c.Clone() : null;
        }

        /// <summary>≡ 原版 `BoosterInfoPopup.ToFocus` 的 `crateCounters[key]?.CratesSinceLastLegendary ?? 0`。</summary>
        public static int CratesSinceLastLegendary(string containerId)
        {
            var c = Snapshot(containerId);
            return c != null ? c.SinceLastLegendary : 0;
        }

        /// <summary>内存里现有的计数条目数（自检读口）。</summary>
        public static int RecordCount { get { EnsureLoaded(); return _counters.Count; } }

        static bool SaveCounters()
        {
            if (!SaveCenter.StoreOn) return true;                 // 纯内存自检档（不落盘）
            var keys = new List<string>(_counters.Keys);
            keys.Sort(StringComparer.Ordinal);
            var dto = new BoosterCrateCountersSave();
            var arr = new BoosterCrateCounter[keys.Count];
            for (int i = 0; i < keys.Count; i++) arr[i] = _counters[keys[i]].Clone();
            dto.counters = arr;
            return SaveCenter.Set(SaveKey, dto);
        }

        static bool PersistedCounterEquals(BoosterCrateCounter want)
        {
            if (!SaveCenter.StoreOn) return true;
            var dto = SaveCenter.Get<BoosterCrateCountersSave>(SaveKey);
            if (dto == null || dto.counters == null) return false;
            for (int i = 0; i < dto.counters.Length; i++)
            {
                var c = dto.counters[i];
                if (c == null || !string.Equals(c.key, want.key, StringComparison.Ordinal)) continue;
                return c.cratesOpened == want.cratesOpened && c.cratesOpenedLeg == want.cratesOpenedLeg && c.lastLegCrateIndex == want.lastLegCrateIndex;
            }
            return false;
        }

        static bool PersistedCounterIsAbsentOr(BoosterCrateCounter prev)
        {
            if (!SaveCenter.StoreOn) return true;
            if (prev != null) return PersistedCounterEquals(prev);
            var dto = SaveCenter.Get<BoosterCrateCountersSave>(SaveKey);
            if (dto == null || dto.counters == null) return true;
            for (int i = 0; i < dto.counters.Length; i++)
                if (dto.counters[i] != null && !string.IsNullOrEmpty(dto.counters[i].key)) return false;
            return true;
        }

        /// <summary>读盘上 `containers` 里这一容器的落盘数量（中央档优先、旧档兜底；⛔ 不读内存库存）。</summary>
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

        /// <summary>读盘上卡牌背包 `cards` 的数量（`InventoryStore` 的 payload）。</summary>
        static bool TryPersistedCardAmount(string cardId, out int amount)
        {
            amount = 0;
            string name = CardProgress.InventoryName;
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
                if (r != null && string.Equals(r.k, cardId, StringComparison.Ordinal)) { amount = r.amount; return true; }
            }
            return false;
        }

        static bool AnyLegendary(CardDef[] defs)
        {
            if (defs == null) return false;
            // 🆕 会话466：`RarityInt` 按原版 `CardRarity` 枚举给值（Special = 5）；「传奇」只认 Legendary = 4
            //   （旧写 `>= 4` 在 Special 被正确映射成 5 之后会把 Special 误记成传奇命中）。
            for (int i = 0; i < defs.Length; i++) if (BoosterPackOpenWindow.RarityInt(defs[i]) == 4) return true;
            return false;
        }

        static BoosterOpenOutcome Fail(BoosterOpenOutcome oc, BoosterOpenFailure failure, string reason)
        {
            oc.Success = false; oc.Failure = failure; oc.Reason = reason;
            FailureCount++;
            if (oc.RollbackIncomplete) RollbackIncompleteCount++;
            LastOutcome = oc;
            Debug.LogWarning("[BoosterOpenLedger] 真实容器开包失败（" + failure + "）：" + reason);
            return oc;
        }

        /// <summary>把已加的副本逐张撤回（只对有差额的卡调用 `CardProgress.AddOwned(…, −delta)`）；返回 true = 内存已逐张回读等于开包前。</summary>
        static bool RollbackCards(List<string> distinctIds, Dictionary<string, int> prior, Dictionary<string, string> rarity, out bool allSavesOk)
        {
            bool memOk = true; allSavesOk = true;
            for (int i = distinctIds.Count - 1; i >= 0; i--)
            {
                string id = distinctIds[i]; string r = rarity[id] ?? "";
                int cur = CardProgress.Owned(id, r);
                if (cur == prior[id]) continue;
                bool ok = CardProgress.AddOwned(id, r, prior[id] - cur);
                if (!ok) allSavesOk = false;
                if (CardProgress.Owned(id, r) != prior[id]) memOk = false;
            }
            return memOk;
        }

        /// <summary>🔶 自己设计（非原版）：离线真实容器开包事务（扣包 → 发卡入库存 → 保底计数落盘；任一失败逆序回滚）。
        /// 返回的 <paramref name="cards"/> 只在成功时非空，且**逐张就是已经发进库存的卡**（展示 = 入库）。</summary>
        public static bool TryOpenRealContainer(string containerId, int seed, out CardDef[] cards, out string reason)
        {
            cards = null; reason = null;
            var oc = new BoosterOpenOutcome { ContainerId = containerId };

            // ---------- ① 只读前置校验（不动任何状态） ----------
            BoosterContainerRow row;
            if (string.IsNullOrEmpty(containerId) || !BoosterTables.TryGetContainer(containerId, out row) || row == null)
            {
                reason = "`" + (containerId ?? "<null>") + "` 不在 booster_tables.json 的真实 ShopContainer 表里 ⇒ 不开包、不扣库存、不发卡";
                Fail(oc, BoosterOpenFailure.InvalidContainer, reason); return false;
            }
            int owned = BoosterOpenOwned.OwnedCount(containerId);
            if (owned <= 0)
            {
                reason = "`" + containerId + "` 现在一个都没有（真实库存 = " + owned + "）⇒ 不开包、不发卡";
                Fail(oc, BoosterOpenFailure.NoStock, reason); return false;
            }

            EnsureLoaded();
            BoosterCrateCounter prevRec;
            _counters.TryGetValue(containerId, out prevRec);
            BoosterCrateCounter prevClone = prevRec != null ? prevRec.Clone() : null;
            int openedBefore = prevRec != null ? prevRec.cratesOpened : 0;
            int legBefore = prevRec != null ? prevRec.cratesOpenedLeg : 0;
            int lastLegBefore = prevRec != null ? prevRec.lastLegCrateIndex : 0;
            int sinceBefore = openedBefore - lastLegBefore; if (sinceBefore < 0) sinceBefore = 0;
            oc.CratesOpenedBefore = openedBefore; oc.CratesSinceBefore = sinceBefore;

            // ---------- ② 保底判定 + 摇卡（纯只读；失败不扣） ----------
            bool guaranteeDue = sinceBefore >= GuaranteeThreshold - 1;      // 本次 = 自上次传奇起的第 30 包
            string legendaryId = row.legendary;
            BoosterContainerRow legendaryRow = null;
            bool hasLink = !string.IsNullOrEmpty(legendaryId) && BoosterTables.TryGetContainer(legendaryId, out legendaryRow) && legendaryRow != null;
            oc.HasLegendaryLink = hasLink;
            bool useLegendary = guaranteeDue && hasLink;
            string rolledId = useLegendary ? legendaryId : containerId;
            oc.RolledContainerId = rolledId; oc.GuaranteeApplied = useLegendary;
            if (guaranteeDue && !hasLink)
                Debug.LogWarning("[BoosterOpenLedger] `" + containerId + "` 已到第 " + GuaranteeThreshold + " 包保底位（自上次传奇起 " + sinceBefore
                                 + " 包），但容器行没有 `legendaryContainer` 链接（legendary=`" + (legendaryId ?? "") + "`）⇒ 无法按原版 SO 替换摇表，本次照常槽位摇；如实出声");

            string[] ids = BoosterTables.RollPackIds(rolledId, 0, seed);
            if (ids == null || ids.Length == 0)
            {
                reason = "`" + rolledId + "` 的卡位摇不出任何卡（booster_tables.json 缺它 / 卡位引用坏的掉落表）⇒ 不开包、不扣库存、不发卡";
                Fail(oc, BoosterOpenFailure.RollFailed, reason); return false;
            }
            var defs = new CardDef[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                defs[i] = CollectionData.Card(ids[i]);
                if (defs[i] == null)
                {
                    reason = "容器 `" + rolledId + "` 摇出了卡池里没有的 id `" + ids[i] + "` ⇒ 不开包、不扣库存、不发卡";
                    Fail(oc, BoosterOpenFailure.LotteryDataInvalid, reason); return false;
                }
            }
            bool hit = AnyLegendary(defs);
            if (useLegendary && !hit)
            {
                reason = "保底容器 `" + legendaryId + "` 摇出的 " + defs.Length + " 张里没有传奇（rarity=legendary）⇒ 原版 SO 数据不自洽，拒绝伪造传奇；不开包、不扣库存、不发卡";
                Fail(oc, BoosterOpenFailure.LotteryDataInvalid, reason); return false;
            }
            oc.LegendaryHit = hit;

            int openedAfter = openedBefore + 1;
            int legAfter = legBefore + (hit ? 1 : 0);
            int lastLegAfter = hit ? openedAfter : lastLegBefore;
            var nextRec = new BoosterCrateCounter { key = containerId, cratesOpened = openedAfter, cratesOpenedLeg = legAfter, lastLegCrateIndex = lastLegAfter };
            oc.CratesOpenedAfter = openedAfter; oc.CratesSinceAfter = nextRec.SinceLastLegendary;

            // ---------- ③ 快照（回滚基线） ----------
            Inventories.EnsureCardsSeededForCardAdd();
            var distinct = new List<string>();
            var prior = new Dictionary<string, int>(StringComparer.Ordinal);
            var rar = new Dictionary<string, string>(StringComparer.Ordinal);
            var expAfter = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < defs.Length; i++)
            {
                string id = defs[i].Id; string r = defs[i].Rarity ?? "";
                if (string.IsNullOrEmpty(id)) continue;
                if (!prior.ContainsKey(id)) { distinct.Add(id); prior[id] = CardProgress.Owned(id, r); rar[id] = r; expAfter[id] = prior[id]; }
                expAfter[id] = expAfter[id] + 1;
            }
            oc.CardIds = ids; oc.OwnedBefore = new int[defs.Length]; oc.OwnedAfterExpected = new int[defs.Length];
            for (int i = 0; i < defs.Length; i++) { oc.OwnedBefore[i] = prior[defs[i].Id]; oc.OwnedAfterExpected[i] = expAfter[defs[i].Id]; }

            bool cardsDurable = InventoryStore.StoreOn && CardProgress.PersistOn;
            bool countersDurable = SaveCenter.StoreOn;

            // ---------- ④ 扣真实容器库存（内存 + 落盘 + 回读） ----------
            var item = new ContainerItem(containerId, containerId);
            Inventories.Containers.Add(item, -1);
            bool consumedMem = BoosterOpenOwned.OwnedCount(containerId) == owned - 1;
            bool consumedSaved = consumedMem && BoosterInventoryStore.SaveContainers();
            int persistedOwned; bool consumedDisk = !InventoryStore.StoreOn || (consumedSaved && TryPersistedContainerAmount(containerId, out persistedOwned) && persistedOwned == owned - 1);
            if (!(consumedMem && consumedSaved && consumedDisk))
            {
                // 回滚：内存加回 + 重存（把可能的部分写拉回 owned）+ 回读
                Inventories.Containers.Add(item, 1);
                bool memBack = BoosterOpenOwned.OwnedCount(containerId) == owned;
                bool resave = BoosterInventoryStore.SaveContainers();
                bool diskBack = true;
                if (InventoryStore.StoreOn) { int back; diskBack = TryPersistedContainerAmount(containerId, out back) ? back == owned : owned == 0; }
                bool complete = memBack && diskBack;
                oc.RolledBack = complete; oc.RollbackIncomplete = !complete;
                if (complete) oc.RolledBack = true; else oc.RollbackIncomplete = true;
                reason = "扣减 `" + containerId + "` 没能确认落盘（内存 " + owned + "→" + BoosterOpenOwned.OwnedCount(containerId) + " · save=" + consumedSaved + " · resave=" + resave + "）⇒ "
                       + (complete ? "已退回：" + owned + " 个原封不动，未发卡、未动计数" : "回滚未能确认（⛔ 出声）：库存可能停在扣减后的值");
                Fail(oc, BoosterOpenFailure.ContainerWriteFailed, reason); return false;
            }

            // ---------- ⑤ 真发卡：逐张 `CardProgress.AddOwned(+1)` → `Inventories.Cards` + `CardProgress` 存档 ----------
            bool grantOk = true; string grantWhy = null;
            for (int i = 0; i < defs.Length; i++)
            {
                string id = defs[i].Id; string r = defs[i].Rarity ?? "";
                if (string.IsNullOrEmpty(id)) { grantOk = false; grantWhy = "第 " + i + " 张卡 id 为空"; break; }
                if (!CardProgress.AddOwned(id, r, 1)) { grantOk = false; grantWhy = "第 " + i + " 张 `" + id + "`（" + r + "）写入拥有数失败（CardProgress.AddOwned 回 false：cards 背包或 CardProgress 存档写失败）"; break; }
            }
            if (grantOk && cardsDurable)
            {
                for (int i = 0; i < distinct.Count; i++)
                {
                    int diskAmt; int want = expAfter[distinct[i]]; bool has = TryPersistedCardAmount(distinct[i], out diskAmt);
                    if (!has || diskAmt != want)
                    { grantOk = false; grantWhy = "发卡后读盘回读 `" + distinct[i] + "` = " + (has ? diskAmt.ToString() : "缺行") + "，期望 " + want; break; }
                }
            }
            if (!grantOk)
            {
                // 逆序回滚：先退已加的副本，再退容器
                bool allSavesOk; bool cardsMemBack = RollbackCards(distinct, prior, rar, out allSavesOk);
                bool cardsDiskBack = true;
                if (cardsDurable)
                    for (int i = 0; i < distinct.Count; i++)
                    {
                        int diskAmt; bool has = TryPersistedCardAmount(distinct[i], out diskAmt);
                        if (!has || diskAmt != prior[distinct[i]]) { cardsDiskBack = false; break; }
                    }
                Inventories.Containers.Add(item, 1);
                bool invMemBack = BoosterOpenOwned.OwnedCount(containerId) == owned;
                bool invResave = BoosterInventoryStore.SaveContainers();
                bool invDiskBack = true;
                if (InventoryStore.StoreOn) { int back; invDiskBack = TryPersistedContainerAmount(containerId, out back) && back == owned; }
                // 完整性以「内存逐张回读 == 开包前 ∧ 盘上回读 == 开包前 ∧ 容器回到 owned」为准；回滚调用自身的返回值只作日志（双写镜像失败时 SetRaw 仍可能已把中央档恢复）
                bool complete = cardsMemBack && cardsDiskBack && invMemBack && invDiskBack;
                oc.RolledBack = complete; oc.RollbackIncomplete = !complete;
                oc.CratesOpenedAfter = openedBefore; oc.CratesSinceAfter = sinceBefore;
                reason = "发卡失败（" + (grantWhy ?? "未知") + "）⇒ 退卡内存=" + cardsMemBack + " 退卡落盘=" + cardsDiskBack + " 退包=" + (invMemBack && invDiskBack) + "（resave=" + invResave + "）"
                       + (complete ? " · 已完整回滚：卡拥有数/容器库存回到开包前，计数未动" : " · ⛔ 回滚未能确认，必须出声");
                Fail(oc, BoosterOpenFailure.CardGrantFailed, reason); return false;
            }

            // ---------- ⑥ 保底计数：写内存 + 落盘 + 回读 ----------
            _counters[containerId] = nextRec;
            bool counterSaved = SaveCounters();
            bool counterPersisted = !countersDurable || (counterSaved && PersistedCounterEquals(nextRec));
            if (!counterPersisted)
            {
                if (prevClone != null) _counters[containerId] = prevClone; else _counters.Remove(containerId);
                bool counterResave = SaveCounters();
                bool counterDiskBack = !countersDurable || PersistedCounterIsAbsentOr(prevClone);
                bool allSavesOk; bool cardsMemBack = RollbackCards(distinct, prior, rar, out allSavesOk);
                bool cardsDiskBack = true;
                if (cardsDurable)
                    for (int i = 0; i < distinct.Count; i++)
                    {
                        int diskAmt; bool has = TryPersistedCardAmount(distinct[i], out diskAmt);
                        if (!has || diskAmt != prior[distinct[i]]) { cardsDiskBack = false; break; }
                    }
                Inventories.Containers.Add(item, 1);
                bool invMemBack = BoosterOpenOwned.OwnedCount(containerId) == owned;
                bool invResave = BoosterInventoryStore.SaveContainers();
                bool invDiskBack = true;
                if (InventoryStore.StoreOn) { int back; invDiskBack = TryPersistedContainerAmount(containerId, out back) && back == owned; }
                bool complete = counterDiskBack && cardsMemBack && cardsDiskBack && invMemBack && invDiskBack;
                oc.RolledBack = complete; oc.RollbackIncomplete = !complete;
                oc.CratesOpenedAfter = openedBefore; oc.CratesSinceAfter = sinceBefore;
                reason = "保底计数落盘失败（save=" + counterSaved + " · 回读=" + counterPersisted + " · resave=" + counterResave + "）⇒ 退卡内存=" + cardsMemBack + " 退卡落盘=" + cardsDiskBack
                       + " 退包=" + (invMemBack && invDiskBack) + " 计数盘=" + counterDiskBack + (complete ? " · 已完整回滚" : " · ⛔ 回滚未能确认，必须出声");
                Fail(oc, BoosterOpenFailure.CounterWriteFailed, reason); return false;
            }

            // ---------- ⑦ 成功 ----------
            oc.Success = true; oc.Failure = BoosterOpenFailure.None; oc.Reason = null;
            oc.Persisted = true;   // 每次 AddOwned/SaveCounters 都回 true，且落盘门开着时已回读；落盘门关着 = 纯内存自检档（同 BoosterInventoryStore.SaveContainers 口径）
            SuccessCount++; if (useLegendary) GuaranteeTriggeredCount++;
            LastOutcome = oc; cards = defs; reason = null;
            // 🔶 会话453 · N-07（自设计）：真实发卡入库成功并确认落盘后，按自拟稀有度表记一笔本地收藏 XP（原版由服务器回包 RewardInfo.grantedXp 给，离线没有）。
            //    只在这一处（成功支、回滚/失败支都不经这里）；内部自吞异常，绝不影响已成功的开包事务。规则 / 诊断 → `Shell/LocalCollectionXp.cs`。
            LocalCollectionXp.AwardForGrantedBoosterCards(defs, containerId);
            Debug.Log("[BoosterOpenLedger] 真实容器开包成功：`" + containerId + "` seed=" + seed + (useLegendary ? " · 保底触发→摇表容器 `" + legendaryId + "`" : "")
                    + " · 5 张真发进库存：" + string.Join(",", ids) + "（重复卡照常 +1 成 spares）"
                    + " · 计数 CratesOpened " + openedBefore + "→" + openedAfter + " · 自上次传奇 " + sinceBefore + "→" + nextRec.SinceLastLegendary
                    + (hit ? " · 出传奇" : "") + (cardsDurable ? " · 已回读 cards/CardProgress 盘" : " · 纯内存自检档（落盘门关）"));
            return true;
        }
    }
}
