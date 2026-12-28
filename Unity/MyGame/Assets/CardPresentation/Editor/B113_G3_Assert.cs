// B113_G3_Assert.cs — 查判据代理 `B113_G3`（2026-11-01 · 第一百一十一会话 · 判据缺口组）
//
// ============================ 它盯的是哪两件事 ============================
//  `B-143`：`CardbackTable.DefaultFor(army)` 的 **13 条逐条图名** —— 原来只钉了「13 个都在且互不相同」，
//          本件把**判据值（13 条字面量）**钉死（判据表 → `资料/完全复刻/判据/B113_G3_存档owned与卡背图名.md` §二）。
//          这 13 条来自**原版原始字节**（`ArmyUtilities.defaultCardBacks` → `DefaultCarbackByArmySO` 的 13 条
//          `CosmeticItemCardback` PPtr → `imageReference.m_SubObjectName` 去 `_Main`），
//          ⛔ **不是**从我们自己的 `Cardbacks.json` 反推的（那是自证）。
//  `B-140`：`WarpforgeCardLevels.json` 的 `owned` 与真实库存基线（🆕 会话462：按用户裁定改为原版真实库存 2 张/卡）。
//          现写点：`Owned` 兜底 2、`AddOwned(+1)`→3、出售多余副本可降到合法 1（不再当坏行）；确定坏值只有 0。
//          本件同时钉住：外部把 `_owned` 毒成 0 或低于基线的 1 时，迁移必须识别/还原，不把脏值写进盘。
//
// ============================ 🔴 灭自证（每条怎么才能红）============================
//  · **K 组**：13 条期望值是**字面量**（原版字节读出来的），不是 `CardbackTable` 自己的派生。
//      🧨 把 `Resources/Cardbacks.json` 的任一 `defaults[i].name` 改掉 / 改漏一个阵营 ⇒ 对应那条红。
//      🧨 把两个「空格名」写成下划线（`Cardback_SW_Campaign_Free`）⇒ K-3 红（图也取不到）。
//  · **O 组（会话462新口径）**：
//      🧨 把 `CardProgress.Owned` 的兜底改回旧「给足」x11/x10 ⇒ O-1 红（现应恰为 2）。
//      🧨 把 `MigrateBadCardAmounts` 的「一条都没修好 ⇒ 不写盘」那道闸去掉 ⇒ O-4e/f 红（文件被重写）。
//      🧨 把 `stillBad` 判据从 `now >= expected` 放宽成「播种过就算修好」⇒ O-4d/e 红。
//      🧨 **`B-161`**：低于基线 2 的毒值 1 若被当修好 ⇒ **B161-1e** 红；删掉 `RestoreUnfixedAmounts` ⇒ **B161-2g** 红
//         （坏卡会被同一次 Save 写成 1）；把挑坏行改成「`!= 基准量`」⇒ **B161-3c** 红（合法高于基线 3 被误动）。
//
// ============================ 怎么接（⚠️ 本代理不动断言宿主）============================
//  自包含（不建窗、不依赖 UI）。**建议接在 `Editor/CollectionScene.cs:13250` 那条聚合行的最末尾**
//  （`//` 之前、**同一物理行**）：
//      B113_G3_Assert.Run(); _sink.Pass += B113_G3_Assert.Pass; _sink.Fail += B113_G3_Assert.Fail;
//  ⚠️ 也可接在 `RuleEngineTest.cs:1378`（`B112_T2C_Assert` 那一行）末尾 —— 两条都只读 `Resources`。
//
// ============================ 副作用/恢复（O 组）============================
//  · `CardProgress._owned` / `_loaded` / `_persist`、卡背包全量 —— **反射快照 → 临时摆 → finally 逐项还原**；
//    ⛔ 不调 `CardProgress.ResetForTest()`（那会永久关掉落盘、影响后面的断言）。
//  · 迁移夹具全程 `InventoryStore.OverrideDir` = `%TEMP%/wf_b113g3/…` 一次性目录；`SaveCenter.OverrideRoot` 临时置 null。
//  · **真档三重闸**：`Application.isPlaying` / `InventoryStore.StoreOn` / `SaveCenter.StoreOn` 任一为真 ⇒ **O 组整组不跑**。
//    （Play 模式下 `AddOwned` 会经 `InventoryStore.Save` 写玩家真背包 —— 断言绝不许做这件事。）
//  · K 组只读 `Resources`（`CardArt.Cosmetic`），无副作用。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using CardPresentation;

/// <summary>`B-143`（13 条默认卡背图名 · 字面量）+ `B-140`（`WarpforgeCardLevels.json.owned` 不可能被写成 1 · 以及毒化后的兜底行为）。</summary>
public static class B113_G3_Assert
{
    static readonly CheckSink _sink = new CheckSink("[B113G3] ") { Near = MenuNearStyle.Compact3 };

    /// <summary>通过条数（宿主累加用）。</summary>
    public static int Pass { get { return _sink.Pass; } }
    /// <summary>失败条数（宿主累加用）。</summary>
    public static int Fail { get { return _sink.Fail; } }

    static void C<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static void Tr(bool cond, string msg) { MenuCheck.True(_sink, cond, msg); }

    // ════════════════════════════════════════════════════════════════════════════════════════
    //  ① 编排
    // ════════════════════════════════════════════════════════════════════════════════════════
    public static void Run()
    {
        MenuCheck.Section(_sink, "B113_G3 · `B-143` 13 条默认卡背图名（原版字节 · 字面量）+ `B-140` `owned` 不可能被写成 1 / 毒化后的兜底");

        TrySection("K 默认卡背 13 条图名", SectionK_DefaultCardbacks);
        TrySection("O `owned` 的三个写点与迁移兜底", SectionO_OwnedInvariants);

        Debug.Log(_sink.P + "B113_G3 合计：" + _sink.Pass + " 通过 / " + _sink.Fail + " 失败");
    }

    static void TrySection(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Tr(false, "「" + name + "」这一组抛异常：" + e.GetType().Name + "：" + e.Message); }
    }

    // ════════════════════════════════════════════════════════════════════════════════════════
    //  ② K · `B-143`：13 条默认卡背图名（**字面量 = 原版字节读出来的判据值**）
    //     判据链（可复查）：`level0` pid 391（ArmyUtilities，m_Script → globalgamemanagers 3281）
    //       `+0x20` = PPtr{2, 420} → `sharedassets0.assets` pid 420（DefaultCarbackByArmySO，m_Script → 625）
    //       → 13 条 `{army, PPtr{0, p}}` → p 的 m_Name（m_Script → 3315 = CosmeticItemCardback）
    //       → cosmeticsso bundle 里同名 SO 的 `imageReference.m_SubObjectName` 去掉 `_Main`。
    //     ⛔ 上面那 13 条**不是**从 `Cardbacks.json` 抄来的；它来自原版字节（`工具/read_default_cardbacks.py` 同一套切法）。
    // ════════════════════════════════════════════════════════════════════════════════════════
    static readonly string[] KArmies =
    {
        "Ultramarines", "Goff", "SaimHann", "Sautekh", "BlackLegion", "Leviathan", "TauEmpire",
        "Sororitas", "Genestealers", "AstraMilitarum", "DarkAngels", "EmperorsChildren", "SpaceWolves",
    };
    /// <summary>判据值（原版 `DefaultCarbackByArmySO` 13 条；下标与 <see cref="KArmies"/> 一一对应）。
    /// ⚠️ 最后两条**图名里是空格**（SO 名里是下划线/空格混用）—— 别「统一成下划线」。</summary>
    static readonly string[] KNames =
    {
        "Cardback_UM_Campaign_Free",
        "Cardback_GOF_Campaign_Free",
        "Cardback_ASH_Campaign_Free",
        "Cardback_SAU_Campaign_Free",
        "Cardback_BL_Campaign_Free",
        "Cardback_TL_Campaign_Free",
        "Cardback_TAU_Campaign_Free",
        "Cardback_SOR_Campaign_Free",
        "Cardback_GSC_Dawn of Uprising",
        "Cardback_AM_Shield of Humanity",
        "Cardback_DA_The First Legion",
        "Cardback_EC_Emperors Children",
        "Cardback_SW_Campaign Free",
    };

    static void SectionK_DefaultCardbacks()
    {
        MenuCheck.Section(_sink, "K · 默认卡背 13 条：`CardbackTable.DefaultFor(阵营)` == 原版字节读出的**字面量**"
                              + "（原版 `DefaultCarbackByArmySO`，13 条、没有 `Neutral`）");

        C(CardbackTable.DefaultCount, 13, "K-1 表里 13 个阵营（多一个 / 少一个都红）");

        // K-2：逐条字面量
        for (int i = 0; i < KArmies.Length; i++)
        {
            string got = CardbackTable.DefaultFor(KArmies[i]);
            C(got, KNames[i], "K-2." + (i + 1).ToString("00") + " `" + KArmies[i] + "` → **" + KNames[i] + "**"
                            + "（原版 `DefaultCarbackByArmySO` army=" + (10 * (i + 1)) + " 那一格；实得 `" + (got ?? "null") + "`）");
        }

        // K-3：图真的取得到（`CardArt.Cosmetic` = `Resources/Art/cardbacks/<图名>.png`；两个带空格的名字最容易拼错）
        int artMiss = 0;
        for (int i = 0; i < KNames.Length; i++)
        {
            if (CardArt.Cosmetic(KNames[i]) == null)
            {
                artMiss++;
                Tr(false, "K-3 **图取不到**：`Art/cardbacks/" + KNames[i] + "`（跑 `python 工具/import_original_art.py --apply` 补图）");
            }
        }
        C(artMiss, 0, "K-3 灭自证：13 条图**全部**取得到（缺一张就红；含 `Cardback_EC_Emperors Children` / `Cardback_SW_Campaign Free` 这两个带空格的）");

        // K-4：表内自洽（图名 → 阵营 必须回同一个阵营；不然 Army Filter 会把卡背分错阵营）
        int armyMismatch = 0;
        for (int i = 0; i < KNames.Length; i++)
        {
            if (!string.Equals(CardbackTable.ArmyOf(KNames[i]), KArmies[i], StringComparison.OrdinalIgnoreCase))
            {
                armyMismatch++;
                Tr(false, "K-4 `" + KNames[i] + "` 的 `ArmyOf` = `" + (CardbackTable.ArmyOf(KNames[i]) ?? "null")
                        + "`，应为 `" + KArmies[i] + "`");
            }
        }
        C(armyMismatch, 0, "K-4 表内自洽：13 个默认卡背的 `ArmyOf` **全部**等于它那一格阵营");

        // K-5：两两不同 + Neutral 没有默认背
        var set = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < KNames.Length; i++) { string v = CardbackTable.DefaultFor(KArmies[i]); if (v != null) set.Add(v); }
        C(set.Count, 13, "K-5 灭自证：13 个阵营的默认卡背**两两不同**（全返回同一张 ⇒ 这条红）");
        Tr(CardbackTable.DefaultFor("Neutral") == null,
           "K-6 `Neutral` **没有**默认卡背（原版那表就是 13 条、没有 Neutral）｜🧨 表里给 Neutral 也塞一张 ⇒ 红");
    }

    // ════════════════════════════════════════════════════════════════════════════════════════
    //  ③ O · `B-140`（会话462 改口径）：`_owned` 写点 + 真实库存 2 张/卡的迁移兜底
    //       W1 `EnsureLoaded` 从盘读（值 = 上一版 `Save()` 写的；旧脏值不自动改写）
    //       W2 `Owned` 兜底 = `OriginalCopiesPerCard` = **2**（不再 DeckCap+9 的 11/10）
    //       W3 `AddOwned` = `Owned + n`：开包/合成 +1 ⇒ 3；出售多余副本 −n 可到合法 1；正常路径写不出 0
    //     外部把 `_owned` 毒成 0：迁移须识别成没修好 + 还原 + 不写盘（LogError + 报告）；
    //     虽为合法持有但低于基线 2 的毒缓存 1：播种复核不通过，同样还原并不写盘。
    // ════════════════════════════════════════════════════════════════════════════════════════
    const string OId = "UM2";                       // 与 `B112_G_Assert` 同一张（C9 / 收藏线一直在用）
    const string OSynthetic = "__B113G3_NOT_A_CARD__";   // 只用来打 `_owned` 的兜底分支（**不进背包、不落盘**）

    static readonly FieldInfo F_Owned   = typeof(CardProgress).GetField("_owned",   BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo F_Loaded  = typeof(CardProgress).GetField("_loaded",  BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo F_Persist = typeof(CardProgress).GetField("_persist", BindingFlags.NonPublic | BindingFlags.Static);

    static void SectionO_OwnedInvariants()
    {
        MenuCheck.Section(_sink, "O · 会话462 真实库存：`Owned` 兜底 2、`AddOwned(+1)`→3；外部毒成 0/低于基线时迁移识别并还原，不写脏盘");

        var bag = Inventories.Cards;
        Tr(bag != null, "O-0 **前提**：`Inventories.Cards` 在");
        if (bag == null) return;
        var def = CollectionData.Card(OId);
        Tr(def != null, "O-0b **前提**：卡池认得 `" + OId + "`（`CollectionData.Card`）");
        if (def == null) return;
        var pool = RuleEngine.CardDatabase.Load();
        Tr(pool != null && pool.Count > 0, "O-0c **前提**：卡池非空（`CardDatabase.Load()`）");
        if (pool == null || pool.Count == 0) return;

        // 🔴 真档两道闸：任一为真 ⇒ 整组不跑（下面要种整份背包 + 让迁移写盘）
        Tr(!Application.isPlaying, "O-0d **前提**：不在真 Play 里（Play 下 `AddOwned` 会写玩家真背包 ⇒ 断言不许跑）");
        Tr(!SaveCenter.StoreOn, "O-0e **前提**：`SaveCenter.StoreOn` 关着（批处理 / 编辑器非 Play）—— 否则迁移会写进玩家的真中央档");
        if (Application.isPlaying || SaveCenter.StoreOn) return;

        string root = Path.Combine(Path.GetTempPath(), "wf_b113g3", DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"));
        string prevDir = InventoryStore.OverrideDir;
        string prevRoot = SaveCenter.OverrideRoot;
        Dictionary<string, int> keptBag = bag.SnapshotAmounts();
        object ownedObj = F_Owned != null ? F_Owned.GetValue(null) : null;
        var dOwned = ownedObj as Dictionary<string, int>;
        var keptOwned = dOwned != null ? new Dictionary<string, int>(dOwned) : new Dictionary<string, int>();
        object keptLoaded = F_Loaded != null ? F_Loaded.GetValue(null) : null;
        object keptPersist = F_Persist != null ? F_Persist.GetValue(null) : null;

        try
        {
            Directory.CreateDirectory(root);
            SaveCenter.OverrideRoot = null;                 // 中央档那一份不进自检（只验旧档；生产两遍同形）
            if (dOwned != null) dOwned.Clear();
            if (F_Loaded != null) F_Loaded.SetValue(null, true);    // 跳过 `WarpforgeCardLevels.json` 读盘
            if (F_Persist != null) F_Persist.SetValue(null, false); // `CardProgress.Save()` 变空操作（⛔ 不碰玩家真档）

            bag.ClearForTest();
            Inventories.SeedCardsAllUnlocked(pool, c => CardProgress.Owned(c.Id, c.Rarity));

            // ---------------- O-1 / O-2 / O-3：三个写点的新值域（会话462：原版真实库存 2 张/卡） ----------------
            // O-1（W2）：卡不在背包 + 缓存里没有 ⇒ 原版真实库存基线 OriginalCopiesPerCard = 2（不按稀有度/卡组上限虚增）。
            int baseline = CardProgress.OriginalCopiesPerCard;
            int gotEpic = CardProgress.Owned(OSynthetic, "epic");
            C(gotEpic, 2, "O-1 W2（`Owned` 兜底）对 epic ⇒ **2**（原版真实库存；实得 " + gotEpic + "）"
                         + "｜🧨 改回旧「给足」DeckCap+9 ⇒ 11 ⇒ 红");
            int gotLeg = CardProgress.Owned(OSynthetic + "_L", "legendary");
            C(gotLeg, 2, "O-1b W2 对 legendary ⇒ **2**（原始库存同样 2，不按卡组上限 1 截断；实得 " + gotLeg + "）");
            Tr(gotEpic == baseline && gotLeg == baseline,
               "O-1c **不变量**：无缓存兜底恒 == OriginalCopiesPerCard == 2（不再随稀有度变成 11/10）");

            // O-2（W3）：生产调用 AddOwned(+1)（开包/合成）在真实库存上 +1 ⇒ 2→3。
            Tr(CardProgress.AddOwned(OSynthetic, "epic", 1), "O-2 **前提**：`AddOwned(+1)` 在兜底分支上回 true（`_persist=false` ⇒ 落盘算成功）");
            int gotEpic2 = CardProgress.Owned(OSynthetic, "epic");
            C(gotEpic2, 3, "O-2b W3（`AddOwned` 兜底）= `Owned + n` ⇒ 3（实得 " + gotEpic2 + "）"
                          + "｜🧨 改成「写死 n」⇒ 1 ⇒ 红");
            Tr(gotEpic2 == baseline + 1, "O-2c **不变量**：真实库存 +1 后 == 原基准 2 + 1 = 3（不再是 ≥11 的给足）");
            Tr(CardProgress.AddOwned(OSynthetic, "epic", -1) && CardProgress.Owned(OSynthetic, "epic") == baseline,
               "O-2d **对称减 1**：出售多余副本 -1 回到 2；合法持有可低于 2 但正常不会写成 0");
            Tr(CardProgress.AddOwned(OSynthetic, "epic", -1) && CardProgress.Owned(OSynthetic, "epic") == 1,
               "O-2e 合法持有 1 张（如传奇/督军卖 1 张多余副本后）在新库存模型里是合法值");
            Tr(CardProgress.AddOwned(OSynthetic, "epic", 1) && CardProgress.Owned(OSynthetic, "epic") == baseline,
               "O-2f 再开/合 1 张回到 2（加减对称、未截成给足）");

            // O-3：缓存**参与**兜底（这是 `B-140` 的形状：外部坏缓存会压过 2 张基线，迁移要做的是识别并不写脏盘）
            if (dOwned != null) dOwned[OSynthetic] = Inventories.BadCardAmountSentinel;
            C(CardProgress.Owned(OSynthetic, "epic"), Inventories.BadCardAmountSentinel,
              "O-3 **形状**：`_owned` 的外部毒值 0 优先于兜底（回 0）—— 所以迁移要识别它；正常 AddOwned 不会写出这个值");

            // ---------------- O-4：毒化 `_owned` ⇒ 迁移识别成「没修好」+ 不写盘 ----------------
            string dir = Path.Combine(root, "o4");
            Directory.CreateDirectory(dir);
            InventoryStore.OverrideDir = dir;
            InventoryStore.Delete(CardProgress.InventoryName);

            var info = bag.Get(def);
            Tr(info != null, "O-4a **前提**：背包里有 `" + OId + "` 的条目（播种给的）");
            if (info == null) return;
            info.SetAmount(Inventories.BadCardAmountSentinel);
            Tr(InventoryStore.Save(CardProgress.InventoryName, bag), "O-4b **前提**：坏档写下去了");
            string path = InventoryStore.StorePath(CardProgress.InventoryName);
            Tr(File.Exists(path) && File.ReadAllText(path).Contains("{\"k\":\"" + OId + "\",\"amount\":0,"),
               "O-4c **前提**：盘上 `" + OId + "` 的 `amount` **确实是 0**（连两侧 JSON 分隔符一起比）");
            byte[] bytes0 = File.ReadAllBytes(path);

            if (dOwned != null) dOwned[OId] = Inventories.BadCardAmountSentinel;   // ★ 毒化：让它播种出来仍是 0（低于真实库存基线 2）
            Inventories.ResetCardAmountMigrationForTest();
            InventoryStore.Load(CardProgress.InventoryName, bag);                   // 生产入口

            var afterBad = bag.Get(def);
            C(afterBad != null ? afterBad.Amount : -1, Inventories.BadCardAmountSentinel,
              "O-4d 毒化后播种 = 0 ⇒ 迁移**没修好**这一条（实得 " + (afterBad != null ? afterBad.Amount : -1) + "；"
              + "0 不是合法真实库存，迁移识别为没修好并还原）");
            Tr(!string.IsNullOrEmpty(Inventories.LastCardAmountMigrationReport)
               && Inventories.LastCardAmountMigrationReport.Contains("一条都没修好"),
               "O-4e 迁移报告写明 **「一条都没修好」** ⇒ 它**知道**自己没修好（不是静默放过）："
               + (Inventories.LastCardAmountMigrationReport ?? "<null>"));
            byte[] bytes1 = File.ReadAllBytes(path);
            bool same = bytes0.Length == bytes1.Length;
            if (same) for (int i = 0; i < bytes0.Length; i++) if (bytes0[i] != bytes1[i]) { same = false; break; }
            Tr(same, "O-4f **不写盘**：一条都没修好 ⇒ 原档**逐字节不变**（" + bytes0.Length + " → " + bytes1.Length + "）"
                   + "｜🧨 去掉 `repaired == 0 ⇒ 不写` 那道闸 ⇒ 红");

            // ---------------- O-5：灭自证 —— 同夹具、只把毒化去掉 ⇒ 迁移真的会修 ----------------
            if (dOwned != null) dOwned.Remove(OId);
            Inventories.ResetCardAmountMigrationForTest();
            InventoryStore.Load(CardProgress.InventoryName, bag);

            var afterOk = bag.Get(def);
            int want = CardProgress.OriginalCopiesPerCard;
            C(afterOk != null ? afterOk.Amount : -1, want,
              "O-5 灭自证：**只把 `_owned` 的毒去掉**、其余（盘上坏档 / 生产入口 / 用例）完全相同 ⇒ 迁移修成基准量 "
              + want + "（实得 " + (afterOk != null ? afterOk.Amount : -1) + "）⇒ O-4 的红只可能来自「毒」");
            Tr(!string.IsNullOrEmpty(Inventories.LastCardAmountMigrationReport)
               && Inventories.LastCardAmountMigrationReport.Contains("修好 1 条"),
               "O-5b 同一份迁移报告此时写 **「修好 1 条」**：" + (Inventories.LastCardAmountMigrationReport ?? "<null>"));

            // ════════════════════════════════════════════════════════════════════════════════════
            //  🆕 会话462：坏行候选只筛 **<=0**；播种复核基线 = 原版真实库存 **2**（`FormulaAmount`）。
            //    毒值 1 低于基线 2 ⇒ 作为「仍没修好」的样本；高于基线的合法库存（如 3 张）绝不能被拉回 2。
            //      B161-1 复核：毒值 1 ⇒ 仍算没修好 ⇒ 还原/不写盘；
            //      B161-2 落盘前还原：一坏一好同盘 Save ⇒ 坏行不被写成毒值 1；
            //      B161-3 高于基线（3 ≥ 2）不进 bad、不重算、不备份、不重写。
            //    参考值一律走 `FormulaAmount(...)`（= `CardProgress.OriginalCopiesPerCard`）。
            // ════════════════════════════════════════════════════════════════════════════════════
            int oidWant = FormulaAmount(def.Rarity);

            // ---------------- B161-1：`_owned` 毒成 **1**（低于真实库存基线 2）⇒ 播种出来仍只有 1 ⇒ **没修好**、不写盘 ----------------
            {
                string dir1 = Path.Combine(root, "b161_1");
                Directory.CreateDirectory(dir1);
                InventoryStore.OverrideDir = dir1;
                InventoryStore.Delete(CardProgress.InventoryName);

                var info1 = bag.Get(OId);
                Tr(dOwned != null, "B161-1a **前提**：拿得到 `CardProgress._owned`（反射）—— 没有它就毒不出低于基线的 1，本条会空转");
                Tr(info1 != null, "B161-1b **前提**：背包里有 `" + OId + "` 的条目");
                if (dOwned != null && info1 != null)
                {
                    info1.SetAmount(Inventories.BadCardAmountSentinel);
                    Tr(InventoryStore.Save(CardProgress.InventoryName, bag), "B161-1c **前提**：坏档（`" + OId + "` = 0）写下去了");
                    string p1 = InventoryStore.StorePath(CardProgress.InventoryName);
                    Tr(FileHasAmount(File.Exists(p1) ? File.ReadAllText(p1) : null, OId, 0),
                       "B161-1d **前提**：盘上 `" + OId + "` 的 `amount` **确实是 0**");
                    byte[] b1 = File.Exists(p1) ? File.ReadAllBytes(p1) : new byte[0];

                    dOwned[OId] = 1;                        // ★ 毒化：低于真实库存基线 2 ⇒ 播种后复核不通过
                    Inventories.ResetCardAmountMigrationForTest();
                    InventoryStore.Load(CardProgress.InventoryName, bag);

                    Tr(!string.IsNullOrEmpty(Inventories.LastCardAmountMigrationReport)
                       && Inventories.LastCardAmountMigrationReport.Contains("一条都没修好"),
                       "B161-1e ★ 播种给 1（< 基线 2）仍算**「没修好」**：报告 = " + (Inventories.LastCardAmountMigrationReport ?? "<null>")
                       + "｜🧨 复核判据放宽成「播种过就算修好」⇒ 报告写「修好 1 条」⇒ 红");

                    byte[] b1After = File.Exists(p1) ? File.ReadAllBytes(p1) : new byte[0];
                    Tr(SameBytes(b1, b1After), "B161-1f ★ **不写盘**：原档逐字节不变（" + b1.Length + " → " + b1After.Length + " 字节）"
                       + "｜🧨 放开「一条都没修好 ⇒ 不写」那道闸 ⇒ 盘上被写成 1 ⇒ 红");
                    Tr(FileHasAmount(File.Exists(p1) ? File.ReadAllText(p1) : null, OId, 0),
                       "B161-1g 盘上 `" + OId + "` **仍是 0**（不是毒值 1）");
                    C(bag.Get(OId) != null ? bag.Get(OId).Amount : -1, Inventories.BadCardAmountSentinel,
                      "B161-1h 内存也回到迁移前（= 0）｜🧨 去掉「一条都没修好」分支里的还原 ⇒ 内存停在 1、"
                      + "**下一次任何 Save**（`AddOwned` 等）照样把它带走 ⇒ 红");
                }
            }

            // ---------------- B161-2：同一盘上「一条修不好（毒缓存 1 < 基线 2）」+「一条能修好」⇒ 迁移**会** Save ----------------
            //    ★ 这条堵的是第三个洞：`InventoryStore.Save` 写的是**整份** `SnapshotAmounts()`
            //      ⇒ 落盘前不还原的话，那条坏卡（内存里是 1）会**跟着这次 Save 一起写进盘**，
            //        把盘上原来的 0 悄悄换成 1（= 本条要消灭的「静默写进盘」）。
            {
                RuleEngine.CardDef second = null;
                for (int i = 0; i < pool.Count; i++)
                {
                    var c = pool[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Id == OId) continue;
                    if (bag.Get(c.Id) == null) continue;
                    second = c; break;
                }
                Tr(second != null, "B161-2a **前提**：池里另有一张背包里已有的卡（当「能修好的那条」）");
                Tr(dOwned != null, "B161-2a2 **前提**：拿得到 `CardProgress._owned`（反射）");
                if (second != null && dOwned != null)
                {
                    int secondWant = FormulaAmount(second.Rarity);
                    string dir2 = Path.Combine(root, "b161_2");
                    Directory.CreateDirectory(dir2);
                    InventoryStore.OverrideDir = dir2;
                    InventoryStore.Delete(CardProgress.InventoryName);

                    var infoO = bag.Get(OId);
                    var infoS = bag.Get(second.Id);
                    Tr(infoO != null && infoS != null, "B161-2b **前提**：两条都在背包里");
                    if (infoO != null && infoS != null)
                    {
                        infoO.SetAmount(Inventories.BadCardAmountSentinel);
                        infoS.SetAmount(Inventories.BadCardAmountSentinel);
                        Tr(InventoryStore.Save(CardProgress.InventoryName, bag), "B161-2c **前提**：坏档（两条都是 0）写下去了");
                        string p2 = InventoryStore.StorePath(CardProgress.InventoryName);
                        string t2before = File.Exists(p2) ? File.ReadAllText(p2) : null;
                        Tr(FileHasAmount(t2before, OId, 0) && FileHasAmount(t2before, second.Id, 0),
                           "B161-2d **前提**：盘上两条的 `amount` **都是 0**（`" + OId + "` / `" + second.Id + "`）");

                        dOwned[OId] = 1;             // ★ 这条用坏缓存 1 播种（< 真实库存基线 2 ⇒ 修不好）
                        dOwned.Remove(second.Id);    // ★ 另一条不毒 ⇒ 播种给真实库存基线 2（修得好）
                        Inventories.ResetCardAmountMigrationForTest();
                        InventoryStore.Load(CardProgress.InventoryName, bag);

                        Tr(!string.IsNullOrEmpty(Inventories.LastCardAmountMigrationReport)
                           && Inventories.LastCardAmountMigrationReport.Contains("修好 1 条"),
                           "B161-2e **前提（这一轮迁移真的修了一条）**：报告 = " + (Inventories.LastCardAmountMigrationReport ?? "<null>"));
                        string t2 = File.Exists(p2) ? File.ReadAllText(p2) : null;
                        Tr(FileHasAmount(t2, second.Id, secondWant),
                           "B161-2f **前提（盘真被重写了）**：`" + second.Id + "` 在盘上已变成基准量 " + secondWant
                           + "｜🧨 迁移没 Save ⇒ 这条红（否则 B161-2g 会空转）");
                        Tr(FileHasAmount(t2, OId, 0),
                           "B161-2g ★★ **落盘前还原生效**：盘上 `" + OId + "` **仍是 0**（不是播种出来的 1）"
                           + "｜🧨 删掉 `RestoreUnfixedAmounts` 那一次调用 ⇒ 盘上变成 1 ⇒ 红");
                        Tr(!FileHasAmount(t2, OId, 1),
                           "B161-2h 盘上**没有** `" + OId + "` = 1 这一行（B161-2g 的显式否定面）");
                        Tr(!FileHasAmount(t2, OId, secondWant),
                           "B161-2i 盘上也没有 `" + OId + "` = " + secondWant + "（那条坏卡**没有被当成修好**）");
                    }
                }
            }

            // ---------------- B161-3：盘上写 **3**（= 基线 2 + 1，真实开包后合法增量）⇒ 不进 bad、不重算、不备份、不重写 ----------------
            {
                string dir3 = Path.Combine(root, "b161_3");
                Directory.CreateDirectory(dir3);
                InventoryStore.OverrideDir = dir3;
                InventoryStore.Delete(CardProgress.InventoryName);

                // 先把上一段留下的毒清掉、把 `OId` 摆回基准量（否则它自己会进 bad，这条就测不干净）
                if (dOwned != null) dOwned.Remove(OId);
                var infoO3 = bag.Get(OId);
                if (infoO3 != null) infoO3.SetAmount(oidWant);

                RuleEngine.CardDef hi = null;
                for (int i = 0; i < pool.Count; i++)
                {
                    var c = pool[i];
                    if (c == null || string.IsNullOrEmpty(c.Id) || c.Id == OId) continue;
                    if (bag.Get(c.Id) == null) continue;
                    hi = c; break;
                }
                Tr(hi != null, "B161-3a **前提**：找得到另一张背包里已有的卡（当「高于基准量」的那条）");
                if (hi != null)
                {
                    int hiBase = FormulaAmount(hi.Rarity);
                    bag.Get(hi.Id).SetAmount(hiBase + 1);           // 3（= 真实库存基线 2 再 +1，模拟开包/合成后的合法余量）
                    Tr(InventoryStore.Save(CardProgress.InventoryName, bag), "B161-3b **前提**：档写下去了");
                    string p3 = InventoryStore.StorePath(CardProgress.InventoryName);
                    byte[] b3 = File.Exists(p3) ? File.ReadAllBytes(p3) : new byte[0];
                    if (dOwned != null) dOwned.Remove(hi.Id);

                    Inventories.ResetCardAmountMigrationForTest();
                    InventoryStore.Load(CardProgress.InventoryName, bag);

                    Tr(!string.IsNullOrEmpty(Inventories.LastCardAmountMigrationReport)
                       && Inventories.LastCardAmountMigrationReport.Contains("没有可修的"),
                       "B161-3c ★ " + (hiBase + 1) + "（≥ 基准量 " + hiBase + "）**不进 bad**：报告 = "
                       + (Inventories.LastCardAmountMigrationReport ?? "<null>")
                       + "｜🧨 把挑坏行改成「!= 基准量」⇒ 它会进 bad ⇒ 报告不再是「没有可修的」⇒ 红");
                    byte[] b3After = File.Exists(p3) ? File.ReadAllBytes(p3) : new byte[0];
                    Tr(SameBytes(b3, b3After), "B161-3d **不重写**：盘逐字节不变（" + b3.Length + " → " + b3After.Length + " 字节）");
                    C(Directory.GetFiles(dir3, "*" + Inventories.MigrationBackupSuffix + "*").Length, 0,
                      "B161-3e **不备份**（没写盘 ⇒ 没备份）｜🧨 无条件先备份再判 ⇒ 红");
                    C(bag.Get(hi.Id) != null ? bag.Get(hi.Id).Amount : -1, hiBase + 1,
                      "B161-3f " + (hiBase + 1) + " **没被拉回基准量**（高于基准量的一律不动）");
                }
            }
        }
        finally
        {
            try
            {
                if (F_Loaded != null) F_Loaded.SetValue(null, keptLoaded);
                if (F_Persist != null) F_Persist.SetValue(null, keptPersist);
                InventoryStore.OverrideDir = prevDir;
                SaveCenter.OverrideRoot = prevRoot;
                Inventories.ResetCardAmountMigrationForTest();

                // 卡背包还原：`RestoreAmounts` 的契约是「已在的改、不在的跳过」⇒ **先播种、再灌快照**
                bag.ClearForTest();
                Inventories.SeedCardsAllUnlocked(RuleEngine.CardDatabase.Load(), c => CardProgress.Owned(c.Id, c.Rarity));
                bag.RestoreAmounts(keptBag);

                // 🔴 `_owned` 必须放在**背包还原之后**再摆回去：上面那次播种会写缓存，先摆会被弄脏
                if (dOwned != null)
                {
                    dOwned.Clear();
                    foreach (var kv in keptOwned) dOwned[kv.Key] = kv.Value;
                }
                try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch (Exception e) { Debug.LogWarning("[B113G3] 临时目录没删掉（" + root + "）：" + e.Message); }
                Debug.Log("[B113G3] 收尾：卡背包已按快照还原（" + keptBag.Count + " 条）· `_owned` 已还原（" + keptOwned.Count + " 条）· 迁移位已复位");
            }
            catch (Exception e) { Debug.LogError("[B113G3] 收尾失败：" + e); }
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════════════
    //  ④ 小工具（`B-161` 那三条用；⛔ 不改 O-1~O-5）
    // ════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>基准量 = `CardProgress.OriginalCopiesPerCard`（会话462 原版真实库存口径：每张 2 张）。
    /// ⚠️ 这是**断言侧的参考值**（与 O-5 里的 `want` 同一个常量），不是第二套算法。</summary>
    static int FormulaAmount(string rarity)
    {
        return CardProgress.OriginalCopiesPerCard;
    }

    /// <summary>盘上那一行 `{"k":"&lt;id&gt;","amount":&lt;n&gt;,` 在不在。
    /// ⚠️ **连逗号一起比**：`"amount":1` 是 `"amount":10` 的前缀（同 `B112_G_Assert` 的 A1）。</summary>
    static bool FileHasAmount(string text, string id, int amount)
    {
        return text != null && text.Contains("{\"k\":\"" + id + "\",\"amount\":" + amount + ",");
    }

    /// <summary>逐字节相同（`null` / 长度不等 ⇒ false）。</summary>
    static bool SameBytes(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
}
