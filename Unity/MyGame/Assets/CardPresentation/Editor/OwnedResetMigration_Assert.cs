// OwnedResetMigration_Assert.cs — 会话462 · 旧库存档一次性重置（用户拍板「重置旧档库存」）断言
//   A. 旧 cards.json（缺 stockBaseline）：先原样备份 → Load 后整池重置为真实库存 2 → 写回 stockBaseline=1；
//      带新标记的 3/1 合法增量再 Load 不重置、不再备份（幂等）。
//   B. 旧 WarpforgeCardLevels.json（缺 stockBaseline）：备份原文件 → 等级/通配符保留、_owned 全回 2 → 写回 stockBaseline=1；
//      再次 Reload 幂等；随后合法 +1/-1 的 3/1 不被重置。
//   ⛔ 不运行真机/Unity；只在隔离临时目录操作，finally 完整还原静态状态，绝不碰 C:\warpforgesave。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using CardPresentation;
using RuleEngine;

/// <summary>会话462：卡牌库存一次性版本化重置的 Editor 断言（由 B112_G_Assert.Run 末尾调用）。</summary>
public static class OwnedResetMigration_Assert
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Static;
    static readonly FieldInfo F_Owned = typeof(CardProgress).GetField("_owned", F);
    static readonly FieldInfo F_Lvl = typeof(CardProgress).GetField("_lvl", F);
    static readonly FieldInfo F_Wild = typeof(CardProgress).GetField("_wild", F);
    static readonly FieldInfo F_Loaded = typeof(CardProgress).GetField("_loaded", F);
    static readonly FieldInfo F_Persist = typeof(CardProgress).GetField("_persist", F);
    static readonly FieldInfo F_BackupFailed = typeof(CardProgress).GetField("_stockResetBackupFailed", F);

    static int _pass, _fail;
    static void Ok(bool cond, string msg)
    {
        if (cond) { _pass++; Debug.Log("[OwnedResetAssert] ✓ " + msg); }
        else { _fail++; Debug.LogError("[OwnedResetAssert] ✗ " + msg); }
    }
    static void Eq(int got, int want, string msg) { Ok(got == want, msg + "（期望 " + want + "，实得 " + got + "）"); }
    static Dictionary<string, int> CopyDict(FieldInfo f)
    {
        var d = f != null ? f.GetValue(null) as Dictionary<string, int> : null;
        return d != null ? new Dictionary<string, int>(d) : new Dictionary<string, int>();
    }
    static void RestoreDict(FieldInfo f, Dictionary<string, int> kept)
    {
        var d = f != null ? f.GetValue(null) as Dictionary<string, int> : null;
        if (d == null || kept == null) return;
        d.Clear(); foreach (var kv in kept) d[kv.Key] = kv.Value;
    }
    static bool SameFile(string path, string originalText)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
        return Encoding.UTF8.GetString(File.ReadAllBytes(path)) == originalText;
    }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        var bag = Inventories.Cards;
        Ok(bag != null && F_Owned != null && F_Lvl != null && F_Wild != null && F_Loaded != null && F_Persist != null && F_BackupFailed != null,
           "A0 前提：卡背包与 CardProgress 静态字段拿得到（实现改名 ⇒ 红）");
        if (bag == null || F_Owned == null || F_Loaded == null || F_Persist == null) return;

        string root = Path.Combine(Path.GetTempPath(), "wf_s462_ownedreset_" + Guid.NewGuid().ToString("N"));
        var keptBag = bag.SnapshotAmounts();
        var keptOwned = CopyDict(F_Owned); var keptLvl = CopyDict(F_Lvl); var keptWild = CopyDict(F_Wild);
        object keptLoaded = F_Loaded.GetValue(null); object keptPersist = F_Persist.GetValue(null); object keptBackupFailed = F_BackupFailed != null ? F_BackupFailed.GetValue(null) : null;
        string prevCardPath = CardProgress.OverridePath, prevInvDir = InventoryStore.OverrideDir, prevRoot = SaveCenter.OverrideRoot;
        try
        {
            Directory.CreateDirectory(root);
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count > 1000, "0 前提：卡池可读（" + (pool != null ? pool.Count : 0) + " 张）");
            if (pool == null || pool.Count == 0) return;

            // ============================================================ A · 旧 cards.json
            string dirA = Path.Combine(root, "a_inventory"); Directory.CreateDirectory(dirA);
            SaveCenter.OverrideRoot = dirA; InventoryStore.OverrideDir = dirA;
            CardProgress.OverridePath = Path.Combine(dirA, "WarpforgeCardLevels.json");
            CardProgress.ResetForTest(); CardProgress.SetPersistForTest(true);
            bag.ClearForTest();
            Inventories.SeedCardsAllUnlocked(pool, c => CardProgress.OriginalCopiesPerCard);
            var baseSnap = bag.SnapshotAmounts();
            int nBase = baseSnap.Count, nNot2 = 0;
            foreach (var kv in baseSnap) if (kv.Value != CardProgress.OriginalCopiesPerCard) nNot2++;
            Ok(nBase > 1000 && nNot2 == 0, "A1 前提：新播种整池为真实库存基线 2（" + nBase + " 条，非 2 的 " + nNot2 + " 条）");

            string oldInv = "{\"version\":1,\"rows\":[{\"k\":\"UM2\",\"amount\":12,\"extra\":0,\"hasExtra\":false},{\"k\":\"UM46\",\"amount\":10,\"extra\":0,\"hasExtra\":false}]}";
            string invPath = InventoryStore.StorePath(CardProgress.InventoryName);
            File.WriteAllText(invPath, oldInv, new UTF8Encoding(false));
            Inventories.ResetCardAmountMigrationForTest();
            InventoryStore.Load(CardProgress.InventoryName, bag);

            string[] invBaks = Directory.GetFiles(dirA, "cards.json" + Inventories.OwnedResetBackupSuffix + "*");
            Eq(invBaks.Length, 1, "A2 旧 cards.json 被原样备份一次");
            Ok(invBaks.Length == 1 && SameFile(invBaks[0], oldInv), "A2b 备份字节 == 原文件（含旧 UM2=12 / UM46=10，回滚用）");
            Eq(bag.Get("UM2") != null ? bag.Get("UM2").Amount : -1, 2, "A3 旧 cards.json 里 UM2=12 的给足值被重置为 2");
            Eq(bag.Get("UM46") != null ? bag.Get("UM46").Amount : -1, 2, "A3b 旧 UM46=10 被重置为 2（传奇原始库存同样2，不按上限误砍）");
            int memBad = 0; foreach (var it in bag.GetItems()) if (it != null && it.Amount != CardProgress.OriginalCopiesPerCard) memBad++;
            Eq(memBad, 0, "A4 重置后内存整池每张 = 2（" + nBase + " 条）");

            string normText = File.ReadAllText(invPath);
            var normDto = JsonUtility.FromJson<InventoryStore.StoreDto>(normText);
            Ok(normDto != null && normDto.stockBaseline == CardProgress.StockBaselineVersion && normDto.version == 1,
               "A5 规范档写回 stockBaseline=1（version 仍=1 additive；实际 " + (normDto != null ? normDto.stockBaseline : -9) + "）");
            int diskBad = 0, rows = normDto != null && normDto.rows != null ? normDto.rows.Length : -1;
            if (normDto != null && normDto.rows != null) foreach (var r in normDto.rows) if (r == null || r.amount != 2) diskBad++;
            Ok(rows == nBase && diskBad == 0, "A6 盘上规范化 rows=" + rows + " 条、全为 2（异常 " + diskBad + "）");

            // 带新标记后的合法 3 / 1：Save → Load → 再 Load，绝不重置、不再多备份
            bag.Get("UM2").SetAmount(3); bag.Get("UM46").SetAmount(1);
            Ok(InventoryStore.Save(CardProgress.InventoryName, bag), "A7 前提：带新标记的合法 3/1 库存写盘成功");
            var afterInc = JsonUtility.FromJson<InventoryStore.StoreDto>(File.ReadAllText(invPath));
            Ok(afterInc != null && afterInc.stockBaseline == CardProgress.StockBaselineVersion, "A7b 后续合法写盘仍带 stockBaseline=1");
            Inventories.ResetCardAmountMigrationForTest(); InventoryStore.Load(CardProgress.InventoryName, bag);
            Eq(bag.Get("UM2").Amount, 3, "A8 新标记档：合法开包/合成 +1 的 UM2=3 再 Load 不被重置");
            Eq(bag.Get("UM46").Amount, 1, "A8b 新标记档：合法出售后的 UM46=1 再 Load 不被重置/不被旧迁移抬回");
            Eq(Directory.GetFiles(dirA, "cards.json" + Inventories.OwnedResetBackupSuffix + "*").Length, 1, "A9 重复 Load 不再生成备份（幂等）");
            Inventories.ResetCardAmountMigrationForTest(); InventoryStore.Load(CardProgress.InventoryName, bag);
            Eq(bag.Get("UM2").Amount, 3, "A10 第三次 Load 仍保持 UM2=3");
            Eq(Directory.GetFiles(dirA, "cards.json" + Inventories.OwnedResetBackupSuffix + "*").Length, 1, "A10b 备份仍只有首次那一份");

            // ============================================================ B · 旧 WarpforgeCardLevels.json（legacy _owned）
            string dirB = Path.Combine(root, "b_levels"); Directory.CreateDirectory(dirB);
            SaveCenter.OverrideRoot = dirB; InventoryStore.OverrideDir = dirB;
            string cardPath = Path.Combine(dirB, "WarpforgeCardLevels.json");
            CardProgress.OverridePath = cardPath;
            CardProgress.ResetForTest(); CardProgress.SetPersistForTest(true); CardProgress.ReloadFromDiskForTest();
            bag.ClearForTest();   // 证明只看 legacy `_owned` 也能独立重置（不靠 cards.json）
            string oldCard = "{\"version\":1,\"levels\":[{\"id\":\"UM82\",\"v\":3}],\"owned\":[{\"id\":\"UM82\",\"v\":11},{\"id\":\"UM46\",\"v\":10}],\"wildcards\":[{\"id\":\"ultramarines|epic\",\"v\":42}]}";
            File.WriteAllText(cardPath, oldCard, new UTF8Encoding(false));
            Ok(CardProgress.Level("UM82") == 3, "B1 旧档等级保留：UM82 Lv3（不是打回 Lv1）");
            string[] cardBaks = Directory.GetFiles(dirB, "WarpforgeCardLevels.json" + Inventories.OwnedResetBackupSuffix + "*");
            Eq(cardBaks.Length, 1, "B2 旧 WarpforgeCardLevels.json 原样备份一次");
            Ok(cardBaks.Length == 1 && SameFile(cardBaks[0], oldCard), "B2b 备份字节 == 原文件（旧 owned 11/10 等原值可回滚）");
            Eq(CardProgress.Owned("UM82", "epic"), 2, "B3 旧 `_owned` UM82=11 被重置为 2（背包为空仍由 _owned 回 2）");
            Eq(CardProgress.Owned("UM46", "legendary"), 2, "B3b 旧 `_owned` UM46=10 被重置为 2");
            Eq(CardProgress.Wildcards("Ultramarines", "epic"), 42, "B4 通配符库存原样保留（42）");
            var cardDto = JsonUtility.FromJson<CardProgressSave>(File.ReadAllText(cardPath));
            Ok(cardDto != null && cardDto.stockBaseline == CardProgress.StockBaselineVersion && cardDto.version == 1,
               "B5 规范卡牌进度档写回 stockBaseline=1（version 仍=1；实际 " + (cardDto != null ? cardDto.stockBaseline : -9) + "）");
            int ownDisk = 0; if (cardDto != null && cardDto.owned != null) foreach (var e in cardDto.owned) if (e != null && e.v != 2) ownDisk++;
            Ok(cardDto != null && cardDto.owned != null && cardDto.owned.Count == 2 && ownDisk == 0, "B6 盘上 owned 两条均=2；等级/通配符条目仍保留");
            Ok(cardDto != null && cardDto.levels != null && cardDto.levels.Count == 1 && cardDto.levels[0].v == 3
               && cardDto.wildcards != null && cardDto.wildcards.Count == 1 && cardDto.wildcards[0].v == 42,
               "B6b 盘上 levels(3)/wildcards(42) 未被重置改动");

            // 第二次启动（Reload）：新标记 ⇒ 不重置、不再多备份
            CardProgress.ReloadFromDiskForTest();
            Eq(CardProgress.Level("UM82"), 3, "B7 重复启动幂等：Lv3 保持");
            Eq(CardProgress.Owned("UM82", "epic"), 2, "B7b 重复启动幂等：2 保持");
            Eq(CardProgress.Owned("UM46", "legendary"), 2, "B7c 重复启动幂等：2 保持");
            Eq(Directory.GetFiles(dirB, "WarpforgeCardLevels.json" + Inventories.OwnedResetBackupSuffix + "*").Length, 1, "B8 重复启动不再备份");

            // 新标记后合法加减：开包/合成 +1 → 3；出售 1 张 → 1；重载保持，不再重置
            Ok(CardProgress.AddOwned("UM82", "epic", 1), "B9 前提：新档合法 +1（合成为例）写盘成功");
            Ok(CardProgress.AddOwned("UM46", "legendary", -1), "B9b 前提：新档合法 -1（出售多余副本为例）写盘成功");
            CardProgress.ReloadFromDiskForTest();
            Eq(CardProgress.Owned("UM82", "epic"), 3, "B10 新标记档重载：合法 +1 后的 3 保留（绝不再重置）");
            Eq(CardProgress.Owned("UM46", "legendary"), 1, "B10b 新标记档重载：合法 -1 后的 1 保留（不被旧迁移抬回）");
            Eq(Directory.GetFiles(dirB, "WarpforgeCardLevels.json" + Inventories.OwnedResetBackupSuffix + "*").Length, 1, "B11 合法加减后重载仍无新备份（一次性）");
            Eq(CardProgress.Level("UM82"), 3, "B12 合法库存变动后等级仍是 3（库存重置不碰等级）");
            Eq(CardProgress.Wildcards("Ultramarines", "epic"), 42, "B12b 合法库存变动后通配符仍 42");
            Debug.Log("[OwnedResetAssert] 合计：" + _pass + " 通过 / " + _fail + " 失败");
        }
        catch (Exception e)
        {
            _fail++; Debug.LogError("[OwnedResetAssert] 夹具异常：" + e.GetType().Name + "：" + e.Message);
        }
        finally
        {
            try
            {
                SaveCenter.OverrideRoot = prevRoot; InventoryStore.OverrideDir = prevInvDir; CardProgress.OverridePath = prevCardPath;
                Inventories.ResetCardAmountMigrationForTest();
                bag.ClearForTest();
                Inventories.SeedCardsAllUnlocked(CardDatabase.Load(), c => CardProgress.Owned(c.Id, c.Rarity));
                bag.RestoreAmounts(keptBag);
                RestoreDict(F_Owned, keptOwned); RestoreDict(F_Lvl, keptLvl); RestoreDict(F_Wild, keptWild);
                if (F_Loaded != null) F_Loaded.SetValue(null, keptLoaded);
                if (F_Persist != null) F_Persist.SetValue(null, keptPersist);
                if (F_BackupFailed != null) F_BackupFailed.SetValue(null, keptBackupFailed);
                Inventories.ResetCardsSeedFlagForTest();
                try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch (Exception ex) { Debug.LogWarning("[OwnedResetAssert] 临时目录清理失败：" + ex.Message); }
            }
            catch (Exception ex) { Debug.LogError("[OwnedResetAssert] 还原失败：" + ex); }
        }
    }
}
