// ShopLegacyBoosterMigration.cs — 会话451续（SHELL-SHOP-003 兼容 · 🔶 自己设计决策）：**旧版官方容器库存 → 新生产离线自设店容器的幂等迁移**。
//
// 背景：会话447–450 的商店把 d:/2 解包的官方 11 个 ShopContainer 摆在货架（`BoosterOfferShelf`，id 如 `Booster Pack Ultramarines`）；
//   会话451 新口径生产货架改 `ShopOfflineModShelf` 13 件，容器 id 带 `offline_mod::` 命名空间（offline_mod::Booster Pack Ultramarines …）。
//   老玩家若已通过旧版奖励/旧账本持有旧 id 的已购未开卡包，新货架不显示旧 id ⇒ 观感上「已购包消失」。
//
// 决策（🔶 自己设计，非原版；本地离线模拟，不联网）：
//   · 只迁移**确为同一卡包**的普通容器；迁移＝把 `Inventories.Containers` 里旧 id 的数量整笔转到对应 overlay 容器（旧减 n、新加 n，一次落盘）；幂等、旧数量为0不动。
//   · 已核对的等价（逐槽对照官方 `booster_tables.json` 与离线 mod `shop_offers.json`）：
//       官方 `Booster Pack Ultramarines`          → overlay `offline_mod::Booster Pack Ultramarines`          （5 槽同名同序，legendary 链同名）
//       官方 `Booster Pack Emperors Children`     → overlay `offline_mod::Booster Pack EmperorsChildren`      （5 槽同名同序）
//       官方 `Booster Pack Space Wolves`          → overlay `offline_mod::Booster Pack SpaceWolves`           （5 槽同名同序）
//       官方 `Booster Pack Goff Expansion`        → overlay `offline_mod::Booster Pack Goff`                 （旧货架唯一的普通 Ork 容器；两行 5 槽逐个同名同序：
//            DT Goff All R2+, DT Goff All ×3, DT Goff All Expansion Only —— 即第 5 槽仍保扩展，语义未丢；离线 mod 把这份表用于其普通 Goff 包）
//   · **不迁移/不删除**其余旧官方容器：`Booster Pack Ultramarines Expansion`、`Booster Pack Legendary *`（共 7 个扩展/传奇变体）在新 13 件生产货架里没有同款可售商品
//     （原版假服务器驱动下这些本就不露出），把传奇当普通或把扩展包混入普通包都会改内容 ⇒ 原样留在 `Inventories.Containers` 旧 id 下永久保留，不消耗、不丢；
//     需要时仍可由旧夹具 API/后续专门入口打开。迁移日志 `[ShopMigration]` 出声记数量。
//   · 仅当持久化开着（真实 Player：`InventoryStore.StoreOn`）才动手；Editor 批处理默认无注入目录时不读写玩家真档，`ResetForTest` 后可在隔离目录自检。
using System;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）：旧官方容器库存 → overlay 容器库存的幂等迁移（本地离线，不联网）。</summary>
    public static class ShopLegacyBoosterMigration
    {
        public struct Mapping { public string LegacyId, TargetOriginalId; }
        /// <summary>已核对的等价映射（固定 4 条；其余旧容器保留不删）。</summary>
        public static readonly Mapping[] Mappings =
        {
            new Mapping { LegacyId = "Booster Pack Ultramarines",      TargetOriginalId = "Booster Pack Ultramarines" },
            new Mapping { LegacyId = "Booster Pack Emperors Children", TargetOriginalId = "Booster Pack EmperorsChildren" },
            new Mapping { LegacyId = "Booster Pack Space Wolves",      TargetOriginalId = "Booster Pack SpaceWolves" },
            new Mapping { LegacyId = "Booster Pack Goff Expansion",    TargetOriginalId = "Booster Pack Goff" },
        };

        static bool _done;
        public static bool Ran { get { return _done; } }
        public static int LastMovedCount { get; private set; }
        public static int TotalMoved { get; private set; }
        public static int LastSaveFailed { get; private set; }
        public static void ResetForTest() { _done = false; LastMovedCount = 0; TotalMoved = 0; LastSaveFailed = 0; }

        /// <summary>目标 overlay 容器 id（带命名空间）。</summary>
        public static string TargetId(int mappingIndex)
        {
            return mappingIndex >= 0 && mappingIndex < Mappings.Length ? BoosterTables.OfflineModId(Mappings[mappingIndex].TargetOriginalId) : null;
        }

        /// <summary>幂等执行一次；返回本次迁移的包数（未到时机/无可迁移为0）。失败回滚内存并出声，不丢旧库存。</summary>
        public static int EnsureMigrated()
        {
            if (_done) return 0;
            if (!InventoryStore.StoreOn) return 0;          // Editor 批处理/无持久目录：不碰任何档案，也不置 _done（真实 Player 首进店时再跑）
            BoosterInventoryStore.EnsureLoaded();
            int moved = 0;
            bool touched = false;
            var movedOld = new int[Mappings.Length];
            for (int i = 0; i < Mappings.Length; i++)
            {
                string oldId = Mappings[i].LegacyId, newId = BoosterTables.OfflineModId(Mappings[i].TargetOriginalId);
                int n = BoosterOpenOwned.OwnedCount(oldId);
                if (n <= 0) continue;
                if (BoosterOpenOwned.OwnedCount(newId) == int.MaxValue) { Debug.LogWarning("[ShopMigration] 目标 `" + newId + "` 库存已满，跳过旧 `" + oldId + "`（旧库存保留）"); continue; }
                movedOld[i] = n;
                Inventories.Containers.Add(new ContainerItem(oldId, oldId), -n);
                Inventories.Containers.Add(new ContainerItem(newId, newId), n);
                moved += n; touched = true;
            }
            if (!touched) { _done = true; LastMovedCount = 0; return 0; }
            bool ok = BoosterInventoryStore.SaveContainers();
            if (!ok)
            {
                // 回滚内存到迁移前（目标减 n、旧加回 n），不丢旧库存、不留新库存；尽力再落盘回原状态。
                for (int i = 0; i < Mappings.Length; i++)
                {
                    if (movedOld[i] <= 0) continue;
                    string oldId = Mappings[i].LegacyId, newId = BoosterTables.OfflineModId(Mappings[i].TargetOriginalId);
                    Inventories.Containers.Add(new ContainerItem(newId, newId), -movedOld[i]);
                    Inventories.Containers.Add(new ContainerItem(oldId, oldId), movedOld[i]);
                }
                bool resave = BoosterInventoryStore.SaveContainers();
                LastSaveFailed++; LastMovedCount = 0;
                Debug.LogWarning("[ShopMigration] 旧官方容器→overlay 迁移落盘失败 ⇒ 已回滚内存（旧库存原样保留，新库存不增）；重存=" + resave + "；下次进店再试");
                return 0;   // 不置 _done：下次进店重试
            }
            _done = true; LastMovedCount = moved; TotalMoved += moved;
            for (int i = 0; i < Mappings.Length; i++)
                if (movedOld[i] > 0) Debug.Log("[ShopMigration] 🔶 离线自设计兼容迁移：旧官方容器 `" + Mappings[i].LegacyId + "` ×" + movedOld[i] + " → `" + BoosterTables.OfflineModId(Mappings[i].TargetOriginalId) + "`（同卡包等价，已落盘；本地离线，不联网）");
            return moved;
        }
    }
}
