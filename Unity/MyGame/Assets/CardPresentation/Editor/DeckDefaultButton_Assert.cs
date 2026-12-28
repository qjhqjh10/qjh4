// DeckDefaultButton_Assert.cs — 会话 462 · 🔶 自己设计（非原版）「默认卡组」存取层的自检（纯数据，不开窗）
//
// 盯什么：
//   · `Shell/DeckDefaultStore.cs` 走 `SaveCenter`/`SaveRoot`（`_ours_DeckDefaults.json`），按模式分表；
//   · 同模式覆盖、其它模式保留；`TryGet` 的 id / name / mode / owner / savedAtUtc；
//   · owner 不符 ⇒ 整表不当默认；新 owner 写自己的默认会把旧 owner 的表整张替换掉（离线版 SaveDefaultDeck 行为）；
//   · owner 为空 ⇒ 原版「任一侧为空不比较」⇒ 仍被任何当前 owner 读到；
//   · `ImportLegacyText`：离线版旧旧格式（无 `|`）→ 经典 0；`模式|id|名`（含 CRLF）按模式并入/覆盖；owner 不符拒收且不破坏现表。
// 怎么跑：`CollectionScene.Run` 末尾的辅助 Assert 调用串已登记（`DeckDefaultButton_Assert.Run()`）。
// 不碰玩家真档：写入改道到 `_tmp_view/s462_deckdefault_assert/central`（若 `WF_REPLICA_SAVE_ROOT` 隔离根生效，
//   SaveCenter 的隔离根优先 ⇒ 写的是隔离根里的同名 key）；进测前先备份该 key 文件原始字节，finally 原样还回/删除。
//   只用 `OwnerProvider` 覆写 owner（不调用 `ProfileData.LocalPlayerId` ⇒ 不会生成/改写 `_ours_LocalPlayerId`）。
// ⚠️ 本次交付只通过 Roslyn typecheck，未运行 Unity ⇒ 本文件断言尚未实跑。
using System;
using System.IO;
using UnityEngine;
using CardPresentation;

public static class DeckDefaultButton_Assert
{
    const string Tag = "S462DefDeck";
    static int _pass, _fail;

    /// <summary>通过条数（宿主可读）。</summary>
    public static int Pass { get { return _pass; } }
    /// <summary>失败条数（宿主可读）。</summary>
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log(Tag + " ✓ " + msg); }
        else { _fail++; Debug.LogError(Tag + " ✗ " + msg); }
    }

    public static void Run()
    {
        int pass0 = _pass, fail0 = _fail;
        string prevOverride = SaveCenter.OverrideRoot;
        Func<string> prevOwner = DeckDefaultStore.OwnerProvider;
        const string dir = "d:/4/_tmp_view/s462_deckdefault_assert/central";
        string keyPath = null;
        byte[] backup = null;
        try
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
            Directory.CreateDirectory(dir);
            SaveCenter.OverrideRoot = dir;
            keyPath = DeckDefaultStore.StoragePath;
            // 隔离根生效时 OverrideRoot 只抬 StoreOn、不改 RootDir ⇒ 真正要动的是隔离根里的同名文件：先留原始字节。
            if (File.Exists(keyPath)) backup = File.ReadAllBytes(keyPath);
            if (File.Exists(keyPath)) File.Delete(keyPath);

            Check(string.Equals(Path.GetFileName(keyPath), "_ours_DeckDefaults.json", StringComparison.OrdinalIgnoreCase),
                  "key `_ours_DeckDefaults` 落盘文件名 = `_ours_DeckDefaults.json`（走 SaveCenter，不沿用离线版 `wf_online_default_deck.txt`）");

            // ---- A · 首跑：没存过 = 空表，不是错误 ----
            DeckDefaultStore.OwnerProvider = () => "LOCAL-ASSERTAAA";
            DeckDefaultEntry e0 = null;
            Check(!DeckDefaultStore.HasDefault(0) && !DeckDefaultStore.TryGet(0, out e0) && e0 == null
                  && DeckDefaultStore.DeckIdFor(0) == "" && DeckDefaultStore.DeckNameFor(0) == "",
                  "A1 没存过 ⇒ HasDefault/TryGet/DeckIdFor/DeckNameFor 全是「没有」");
            Check(DeckDefaultStore.LastError == "", "A2 缺档不算错误 ⇒ LastError 为空（区分「没有默认」与「读档坏」）");

            // ---- B · 写入 + 按模式分表 + 同模式覆盖 ----
            string why;
            Check(DeckDefaultStore.SetDefault(0, "deck-classic-A", "经典套A", out why) && why == "",
                  "B1 SetDefault(mode 0) 返回 true（why 空）");
            Check(File.Exists(keyPath), "B2 真的落盘（SaveCenter 在 OverrideRoot / 隔离根下生成了 `_ours_DeckDefaults.json`）");
            DeckDefaultEntry e0b;
            Check(DeckDefaultStore.TryGet(0, out e0b) && e0b != null
                  && e0b.mode == 0 && e0b.deckId == "deck-classic-A" && e0b.deckName == "经典套A"
                  && e0b.owner == "LOCAL-ASSERTAAA" && !string.IsNullOrEmpty(e0b.savedAtUtc),
                  "B3 TryGet(0) 读回 id + name + mode + owner（当前 owner）+ savedAtUtc");
            Check(DeckDefaultStore.SetDefault(13, "deck-skirm-B", "冲突套B", out why) && why == "",
                  "B4 SetDefault(mode 13) 成功（同一张表第二个模式格）");
            Check(DeckDefaultStore.DeckIdFor(0) == "deck-classic-A" && DeckDefaultStore.DeckIdFor(13) == "deck-skirm-B"
                  && DeckDefaultStore.DeckNameFor(0) == "经典套A" && DeckDefaultStore.DeckNameFor(13) == "冲突套B"
                  && DeckDefaultStore.LoadAll().Count == 2,
                  "B5 按模式分开存：mode 0 与 mode 13 各是各的（保留 2 条）");
            Check(DeckDefaultStore.SetDefault(0, "deck-classic-C", "经典套C", out why) && why == "",
                  "B6 再设一次 mode 0 ⇒ 成功");
            DeckDefaultEntry e0c;
            Check(DeckDefaultStore.TryGet(0, out e0c) && e0c != null && e0c.deckId == "deck-classic-C" && e0c.deckName == "经典套C"
                  && DeckDefaultStore.DeckIdFor(13) == "deck-skirm-B" && DeckDefaultStore.LoadAll().Count == 2,
                  "B7 同模式覆盖（mode 0 → deck-classic-C），另一个模式 mode 13 原样保留");
            Check(!DeckDefaultStore.SetDefault(-1, "x", "x", out why) && !string.IsNullOrEmpty(why) && !string.IsNullOrEmpty(DeckDefaultStore.LastError),
                  "B8 显式负模式被拒（false + why/LastError 人话，不写盘）");

            // ---- C · owner 门（离线版：都非空且不等 ⇒ 整表不当默认；换 owner 后保存会整张替换） ----
            DeckDefaultStore.OwnerProvider = () => "LOCAL-ASSERTBBB";
            DeckDefaultEntry eM = null;
            Check(!DeckDefaultStore.HasDefault(0) && !DeckDefaultStore.HasDefault(13) && !DeckDefaultStore.TryGet(13, out eM) && eM == null
                  && DeckDefaultStore.DeckIdFor(0) == "" && DeckDefaultStore.DeckNameFor(13) == "",
                  "C1 换 owner（存档 owner=LOCAL-ASSERTAAA ≠ 当前 LOCAL-ASSERTBBB）⇒ 整张表不当默认（两个模式都取不到）");
            Check(DeckDefaultStore.LastError == "", "C2 owner 不符是正常隔离，不是读档错误（LastError 为空）");
            Check(DeckDefaultStore.SetDefault(13, "b-skirm", "B的冲突套", out why) && why == "",
                  "C3 新 owner 能写自己的默认（整表归当前 owner）");
            Check(DeckDefaultStore.DeckIdFor(13) == "b-skirm" && DeckDefaultStore.DeckIdFor(0) == ""
                  && DeckDefaultStore.LoadAll().Count == 1 && DeckDefaultStore.LoadAll()[13].owner == "LOCAL-ASSERTBBB",
                  "C4 新 owner 只看到自己刚写的 1 条（旧 owner 的两条不被继承/不残留重写）");
            DeckDefaultStore.OwnerProvider = () => "LOCAL-ASSERTAAA";
            Check(!DeckDefaultStore.HasDefault(0) && !DeckDefaultStore.HasDefault(13) && DeckDefaultStore.LoadAll().Count == 0,
                  "C5 换回旧 owner：其旧表已被新 owner 的保存整张替换（与离线版 SaveDefaultDeck 读旧表→整表重写一致）");

            // ---- D · 空 owner：原版条件「任一侧为空则不比较」⇒ 仍被当前 owner 读到 ----
            DeckDefaultStore.OwnerProvider = () => "";
            Check(DeckDefaultStore.SetDefault(0, "anon-classic", "匿名档", out why) && why == "",
                  "D1 owner 为空时仍可写（原版首行写空串）");
            DeckDefaultStore.OwnerProvider = () => "LOCAL-ASSERTCCC";
            Check(DeckDefaultStore.DeckIdFor(0) == "anon-classic" && DeckDefaultStore.DeckNameFor(0) == "匿名档",
                  "D2 存档 owner 为空 ⇒ 当前 owner 非空也接受（原版：只有「两边都非空且不等」才拒）");

            // ---- E · 旧格式迁移（只读传入字符串；D4 不自动扫外部文件） ----
            DeckDefaultStore.OwnerProvider = () => "OWNER-LEGACY";
            if (File.Exists(keyPath)) File.Delete(keyPath);
            int n = 0;
            Check(DeckDefaultStore.ImportLegacyText("OWNER-LEGACY\nlegacy-classic-id\n旧经典名\n", out n, out why)
                  && n == 1 && DeckDefaultStore.DeckIdFor(0) == "legacy-classic-id" && DeckDefaultStore.DeckNameFor(0) == "旧经典名",
                  "E1 旧旧格式（无 `|`：第2行 id / 第3行 name）⇒ 迁为经典模式 0（id/name 读回一致）");
            Check(DeckDefaultStore.ImportLegacyText("OWNER-LEGACY\r\n13|legacy-skirm-id|旧冲突名\r\n0|legacy-classic-2|新经典名\r\n", out n, out why)
                  && n == 2 && DeckDefaultStore.DeckIdFor(0) == "legacy-classic-2" && DeckDefaultStore.DeckNameFor(0) == "新经典名"
                  && DeckDefaultStore.DeckIdFor(13) == "legacy-skirm-id" && DeckDefaultStore.DeckNameFor(13) == "旧冲突名"
                  && DeckDefaultStore.LoadAll().Count == 2,
                  "E2 旧模式表文本（CRLF）⇒ `模式|id|名` 逐行读入：mode 13 新增，mode 0 并入覆盖，共 2 条");
            int nBad = -1;
            Check(!DeckDefaultStore.ImportLegacyText("OTHER-OWNER\n0|evil|x\n", out nBad, out why) && nBad == 0
                  && !string.IsNullOrEmpty(why) && DeckDefaultStore.DeckIdFor(0) == "legacy-classic-2" && DeckDefaultStore.DeckIdFor(13) == "legacy-skirm-id",
                  "E3 旧档 owner 与当前不符 ⇒ 不导入（false · imported 0 · why 出声），现有表一字不动");
        }
        catch (Exception e)
        {
            _fail++;
            Debug.LogError(Tag + " ✗ 未预期异常（已跳过余下断言；finally 会还原存档）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            try
            {
                if (keyPath != null)
                {
                    if (backup != null)
                    {
                        string parent = Path.GetDirectoryName(keyPath);
                        if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                        File.WriteAllBytes(keyPath, backup);
                    }
                    else if (File.Exists(keyPath)) File.Delete(keyPath);
                }
            }
            catch (Exception e) { Debug.LogWarning(Tag + " 还原本 key 文件失败（只影响隔离测试存档，不影响玩家真档）：" + e.Message); }
            DeckDefaultStore.OwnerProvider = prevOwner;
            SaveCenter.OverrideRoot = prevOverride;
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
            Debug.Log(Tag + " === 合计：✓ " + (_pass - pass0) + " · ✗ " + (_fail - fail0)
                    + "（累计 ✓ " + _pass + " · ✗ " + _fail + "） ===");
        }
    }
}
