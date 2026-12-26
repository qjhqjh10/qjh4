// SaveIsolation_Assert.cs — 会话447 · 显式存档隔离的静态断言（Editor 批处理由主对话跑；本人不跑 Unity）
//
// 被测：`Core/ReplicaSaveIsolation.cs`（env 入口）· `Shell/SaveRoot.cs`（隔离根解析）· `Core/SaveSandbox.cs`（Dir 隔离优先）
//       · `Core/PlayerBoot.cs`（AfterSceneLoad 幂等补调 —— 本断言不触发它，实跑由主对话验）
//
// 直接跑（类在全局命名空间、类名 == 文件名、不依赖任何宿主场景）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod SaveIsolation_Assert.Run -logFile -
//
// 判绿红：按**行首** `SAVEISO ✓` / `SAVEISO ✗` 数（Debug.LogError 只用于 ✗）。
// 说明：本断言全程**不调用**「env 未设且无 Override」的 `SaveRoot.Path/Ensure` —— 那条路会去解析真实根
//       `C:\warpforgesave`（建目录 + 写探针）。要量「env 未设 ⇒ 旧行为」时一律先把 `SaveRoot.Override` 指到临时哨兵。
//       temp 目录在 finally 整个删除；所有静态字段与 env 原值在 finally 还原。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using CardPresentation;
using CardPresentation.Net;

public static class SaveIsolation_Assert
{
    const string Tag = "SAVEISO";

    static int _pass, _fail;
    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log(Tag + " ✓ " + msg); }
        else { _fail++; Debug.LogError(Tag + " ✗ " + msg); }
    }

    static void Section(string t) { Debug.Log("--- " + Tag + " · " + t + " ---"); }

    // ------------------------------------------------------------ 日志捕获（只给 C7/C10 两条取证）
    static List<string> _logs;
    static void StartCapture()
    {
        _logs = new List<string>();
        Application.logMessageReceived += OnLog;
    }
    static void StopCapture()
    {
        try { Application.logMessageReceived -= OnLog; } catch { }
    }
    static void OnLog(string msg, string stack, LogType type)
    {
        var l = _logs;
        if (l == null || msg == null) return;
        lock (l) { l.Add(msg); }
    }
    static bool Logged(Predicate<string> pred)
    {
        var l = _logs;
        if (l == null) return false;
        lock (l) { return l.Exists(pred); }
    }

    // ------------------------------------------------------------ 路径工具
    static string Full(string p)
    {
        if (string.IsNullOrEmpty(p)) return null;
        try { return System.IO.Path.GetFullPath(p); } catch { return p; }
    }
    static bool SamePath(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
        return string.Equals(Full(a), Full(b), StringComparison.OrdinalIgnoreCase);
    }
    static bool Under(string path, string root)
    {
        if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(root)) return false;
        string p = Full(path), r = Full(root);
        if (p == null || r == null) return false;
        if (!r.EndsWith(System.IO.Path.DirectorySeparatorChar.ToString())) r += System.IO.Path.DirectorySeparatorChar;
        return p.StartsWith(r, StringComparison.OrdinalIgnoreCase);
    }
    static string At(string iso, string rel)
    {
        return string.IsNullOrEmpty(rel) ? iso : System.IO.Path.Combine(iso, rel);
    }

    /// <summary>一个写口的路径必须**正好等于** `&lt;隔离根&gt;/&lt;rel&gt;`。</summary>
    static void Sink(string id, string name, Func<string> get, string iso, string rel)
    {
        string expect = At(iso, rel);
        string got = null, err = null;
        try { got = get(); } catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        if (err != null) { Check(false, id + " " + name + " 取路径抛异常：" + err); return; }
        bool ok = got != null && SamePath(got, expect);
        Check(ok, id + " " + name + " → <隔离根>/" + rel + (ok ? "" : "（期望 " + expect + "，实得 " + (got ?? "<null>") + "）"));
    }

    /// <summary>`CardProgress.SavePath` 是 `private static`（照 `B140_V4b_Assert` 的只读反射法，不改产品类结构）。</summary>
    static readonly PropertyInfo _cardPathProp =
        typeof(CardProgress).GetProperty("SavePath", BindingFlags.NonPublic | BindingFlags.Static);
    static string CardPath()
    {
        if (_cardPathProp == null) return null;
        try { return (string)_cardPathProp.GetValue(null); } catch { return null; }
    }

    const string Env = ReplicaSaveIsolation.EnvVar;

    public static void Run()
    {
        // ---- 保存宿主原状态（finally 一律还原）----
        string prevEnv = null;
        try { prevEnv = Environment.GetEnvironmentVariable(Env); } catch { }

        string oSaveRoot = SaveRoot.Override;
        string oSandboxOverride = SaveSandbox.OverridePath;
        bool oSandboxDisable = SaveSandbox.DisableForTest;
        Func<bool> oSandboxProbe = SaveSandbox.BatchModeProbe;
        string oCenterRoot = SaveCenter.OverrideRoot;
        string oNet = NetConfig.OverridePath;
        string oProfile = ProfileData.SavePathOverrideForTest;
        string oReplayDir = ReplayStore.OverrideDir;
        string oReplayPlayerRoot = ReplayStore.PlayerRootForTest;
        string oCard = CardProgress.OverridePath;
        string oDaily = DailyData.OverrideDir;
        string oBlog = BattleLogData.OverrideDir;
        string oDraft = DraftModeWindow.OverrideDir;
        string oExp = ExpansionPassSave.OverrideDir;
        string oInbox = InboxData.OverrideDir;
        string oInv = InventoryStore.OverrideDir;
        string oRanked = RankedData.OverrideDir;
        string oLegacy = LegacySaveReader.LegacyRootOverride;
        string oDeck = RuleEngine.DeckStore.OverridePath;
        Func<bool> oDeckProbe = RuleEngine.DeckStore.BatchModeProbe;

        string baseDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wf_saveiso_assert_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(baseDir);
        string isoDir = System.IO.Path.Combine(baseDir, "iso root");                 // 带空格（测引号/空白归一化）
        string iso2Dir = System.IO.Path.Combine(baseDir, "iso root two");
        string expectIso = Full(isoDir);
        string expectIso2 = Full(iso2Dir);

        StartCapture();
        try
        {
            Debug.Log("=== " + Tag + " 开始（会话447 显式存档隔离 · 只用临时目录 " + baseDir + "；不解析真实根）===");

            // ---- 归零到「生产默认」：所有自检注入口为 null / false ----
            SaveRoot.Override = null;
            SaveSandbox.OverridePath = null;
            SaveSandbox.DisableForTest = false;
            SaveSandbox.BatchModeProbe = null;
            SaveCenter.OverrideRoot = null;
            NetConfig.OverridePath = null;
            ProfileData.SavePathOverrideForTest = null;
            ReplayStore.OverrideDir = null;
            ReplayStore.PlayerRootForTest = null;
            CardProgress.OverridePath = null;
            DailyData.OverrideDir = null;
            BattleLogData.OverrideDir = null;
            DraftModeWindow.OverrideDir = null;
            ExpansionPassSave.OverrideDir = null;
            InboxData.OverrideDir = null;
            InventoryStore.OverrideDir = null;
            RankedData.OverrideDir = null;
            LegacySaveReader.LegacyRootOverride = null;
            RuleEngine.DeckStore.OverridePath = null;
            RuleEngine.DeckStore.BatchModeProbe = null;

            // ════════════════════════════════════════════════════════════════════
            Section("A env 未设 ⇒ 默认关（生产旧行为，逐字同旧）");
            Environment.SetEnvironmentVariable(Env, null);
            bool appliedOff = ReplicaSaveIsolation.ApplyFromEnvironment();
            Check(!appliedOff, "A1 env 未设 ⇒ ApplyFromEnvironment() == false");
            Check(!ReplicaSaveIsolation.Active && !SaveRoot.IsIsolationActive, "A2 Active / IsIsolationActive == false");
            Check(ReplicaSaveIsolation.Root == null && SaveRoot.IsolationRoot == null, "A3 IsolationRoot == null（没有残留）");
            Check(!Logged(l => l.StartsWith("[SaveIsolation]", StringComparison.Ordinal)),
                  "A4 env 未设 ⇒ 一行 [SaveIsolation] 日志都没打");
            string sentinelA = System.IO.Path.Combine(baseDir, "selftest_override_a");
            SaveRoot.Override = sentinelA;
            Check(SamePath(SaveRoot.Path, sentinelA), "A5 env 未设 + 自检 Override ⇒ SaveRoot.Path 仍走 Override（旧第一档）");
            Check(SamePath(SaveCenter.RootDir, System.IO.Path.Combine(sentinelA, SaveCenter.RootDirName)),
                  "A6 env 未设 + Override ⇒ SaveCenter.RootDir = <Override>/WarpforgeSave（旧行为）");
            SaveRoot.Override = null;
            Check(!Under(expectIso, SaveRoot.PrimaryRoot) && !Under(SaveRoot.PrimaryRoot, expectIso),
                  "A0（前提）临时隔离根与真实根 " + SaveRoot.PrimaryRoot + " 互不包含");

            // ════════════════════════════════════════════════════════════════════
            Section("B env 原值 → 隔离根（归一化）");
            Check(ReplicaSaveIsolation.NormalizeRoot(null) == null, "B1 null ⇒ 未启用（null）");
            Check(ReplicaSaveIsolation.NormalizeRoot("") == null, "B2 空串 ⇒ 未启用（null）");
            Check(ReplicaSaveIsolation.NormalizeRoot("   \t ") == null, "B3 纯空白 ⇒ 未启用（null）");
            Check(SamePath(ReplicaSaveIsolation.NormalizeRoot(isoDir), expectIso), "B4 普通绝对路径 ⇒ 归一化 = " + expectIso);
            Check(SamePath(ReplicaSaveIsolation.NormalizeRoot("  " + isoDir + System.IO.Path.DirectorySeparatorChar + "  "), expectIso),
                  "B5 首尾空白 + 末尾分隔符 ⇒ 去掉后 = " + expectIso);
            Check(SamePath(ReplicaSaveIsolation.NormalizeRoot("\"" + isoDir + "\""), expectIso),
                  "B6 成对外层双引号（cmd `set VAR=\"C:\\a b\"`）⇒ 去掉后 = " + expectIso);
            Check(ReplicaSaveIsolation.NormalizeRoot("\"\"") != null,
                  "B7 引号里是空的（`set VAR=\"\"` 的误写法）⇒ 不当成未设（返回非 null ⇒ 会大声失败、⛔ 不回落真实根）");

            // ════════════════════════════════════════════════════════════════════
            Section("C env 非空 ⇒ 启用隔离根（自动建目录 + 日志取证）");
            lock (_logs) { _logs.Clear(); }
            Environment.SetEnvironmentVariable(Env, "  \"" + isoDir + "\"  ");       // 故意带空白 + 引号
            bool on = ReplicaSaveIsolation.ApplyFromEnvironment();
            Check(on, "C1 ApplyFromEnvironment() == true");
            Check(ReplicaSaveIsolation.Active && SaveRoot.IsIsolationActive, "C2 Active / IsIsolationActive == true");
            Check(SamePath(ReplicaSaveIsolation.Root, expectIso) && SamePath(SaveRoot.IsolationRoot, expectIso),
                  "C3 解析出的隔离根 == 期望（" + expectIso + "）");
            Check(SamePath(SaveRoot.Path, expectIso), "C4 SaveRoot.Path == 隔离根");
            Check(Directory.Exists(expectIso), "C5 隔离根目录已自动创建");
            Check(!File.Exists(System.IO.Path.Combine(expectIso, ".wf_saveroot_probe")), "C6 可写探针文件写完即删（不残留）");
            Check(Logged(l => l.StartsWith("[SaveIsolation]", StringComparison.Ordinal)
                           && l.IndexOf(expectIso, StringComparison.OrdinalIgnoreCase) >= 0
                           && l.IndexOf(Env, StringComparison.Ordinal) >= 0),
                  "C7 日志明确打印 [SaveIsolation] + env 名 + 隔离根（可作 run_meta/log 取证）");
            bool ensured = SaveRoot.Ensure();
            Check(ensured, "C8 SaveRoot.Ensure() 在隔离根上成功");
            Check(SamePath(SaveRoot.Path, expectIso), "C9 Ensure 后 SaveRoot.Path 仍是隔离根");
            Check(Logged(l => l.StartsWith("[SaveRoot]", StringComparison.Ordinal)
                           && l.IndexOf("隔离根", StringComparison.Ordinal) >= 0
                           && l.IndexOf(expectIso, StringComparison.OrdinalIgnoreCase) >= 0),
                  "C10 SaveRoot 的「存档根 = …」日志注明是隔离根而非自检 Override");

            // 第二次用另一条路径（无引号）⇒ 根随之更新（自检改 env 的路径可用）
            Environment.SetEnvironmentVariable(Env, iso2Dir);
            bool on2 = ReplicaSaveIsolation.ApplyFromEnvironment();
            Check(on2 && SamePath(ReplicaSaveIsolation.Root, expectIso2) && Directory.Exists(expectIso2),
                  "C11 再设成另一目录 ⇒ 根改为新目录并自动创建（" + expectIso2 + "）");
            // 切回第一条（后面 D/E 用它）
            Environment.SetEnvironmentVariable(Env, isoDir);
            bool onAgain = ReplicaSaveIsolation.ApplyFromEnvironment();
            Check(onAgain && SamePath(SaveRoot.Path, expectIso), "C12 切回原隔离根 ⇒ Path == " + expectIso);

            // ════════════════════════════════════════════════════════════════════
            Section("D 全部文件型存储的目标路径都落进隔离根（Player 非批处理走的口径）");
            string iso = expectIso;
            Check(SamePath(SaveCenter.RootDir, System.IO.Path.Combine(iso, SaveCenter.RootDirName)),
                  "D01 SaveCenter.RootDir = <隔离根>/WarpforgeSave（实得 " + SaveCenter.RootDir + "）");
            Sink("D02", "SaveCenter.PathOf(\"DemoData\")", () => SaveCenter.PathOf("DemoData"), iso, "WarpforgeSave\\DemoData.json");
            Sink("D03", "SaveSandbox.Dir()", () => SaveSandbox.Dir(), iso, "");
            Sink("D04", "SaveSandbox.Dir(\"WarpforgeRanked\")", () => SaveSandbox.Dir("WarpforgeRanked"), iso, "WarpforgeRanked");
            // RuleEngine.DeckStore：批处理下它自带临时沙箱（旧行为不动）；Player = 非批处理 ⇒ 用 BatchModeProbe 模拟非批处理
            RuleEngine.DeckStore.BatchModeProbe = () => false;
            Sink("D05", "RuleEngine.DeckStore.Path（非批处理）", () => RuleEngine.DeckStore.Path, iso, "WarpforgeDecks.json");
            RuleEngine.DeckStore.BatchModeProbe = null;
            Sink("D06", "NetConfig.Path", () => NetConfig.Path, iso, "WarpforgeNet.json");
            Check(_cardPathProp != null, "D07a（前提）反射拿得到 CardProgress.SavePath");
            Sink("D07", "CardProgress.SavePath", () => CardPath(), iso, "WarpforgeCardLevels.json");
            Sink("D08", "ProfileData.SavePath", () => ProfileData.SavePath, iso, "WarpforgeProfile\\profile.json");
            Sink("D09", "RankedData.StorePath", () => RankedData.StorePath, iso, "WarpforgeRanked\\ranked.json");
            Sink("D10", "ReplayStore.Dir", () => ReplayStore.Dir, iso, "WarpforgeReplays");
            Sink("D11", "DailyData.StorePath", () => DailyData.StorePath, iso, "WarpforgeDaily\\daily.json");
            Sink("D12", "BattleLogData.StorePath", () => BattleLogData.StorePath, iso, "WarpforgeBattleLog\\battlelog.json");
            Sink("D13", "DraftModeWindow.StorePath", () => DraftModeWindow.StorePath, iso, "WarpforgeDraft\\run.json");
            Sink("D14", "ExpansionPassSave.StorePath", () => ExpansionPassSave.StorePath, iso, "WarpforgeExpansionPass\\pass.json");
            Sink("D15", "InboxData.StorePath", () => InboxData.StorePath, iso, "WarpforgeInbox\\inbox.json");
            Sink("D16", "InventoryStore.StorePath(\"cards\")", () => InventoryStore.StorePath("cards"), iso, "WarpforgeInventory\\cards.json");
            Sink("D17", "LegacySaveReader.LegacyRoot", () => LegacySaveReader.LegacyRoot, iso, "");
            Sink("D18", "SaveCenter.PathOf(\"_ours_LocalPlayerData\")", () => SaveCenter.PathOf("_ours_LocalPlayerData"), iso, "WarpforgeSave\\_ours_LocalPlayerData.json");
            Sink("D19", "SaveCenter.PathOf(\"_ours_SocialChat\")", () => SaveCenter.PathOf("_ours_SocialChat"), iso, "WarpforgeSave\\_ours_SocialChat.json");

            // ════════════════════════════════════════════════════════════════════
            Section("E 隔离启用时是硬边界：自检 Override / SaveSandbox.OverridePath / SaveCenter.OverrideRoot 都不能把根改走");
            string sentinelB = System.IO.Path.Combine(baseDir, "selftest_override_b");
            string sandboxB = System.IO.Path.Combine(baseDir, "selftest_sandbox_b");
            string centerB = System.IO.Path.Combine(baseDir, "selftest_center_b");
            SaveRoot.Override = sentinelB;
            SaveSandbox.OverridePath = sandboxB;
            SaveCenter.OverrideRoot = centerB;
            Check(SamePath(SaveRoot.Path, iso), "E1 env 隔离时 SaveRoot.Override 不能把 Path 改走（仍 = 隔离根）");
            Check(SamePath(SaveCenter.RootDir, System.IO.Path.Combine(iso, SaveCenter.RootDirName)), "E2 env 隔离时 SaveCenter.OverrideRoot 不能把 RootDir 改走（仍 = <隔离根>/WarpforgeSave）");
            Sink("E3", "SaveSandbox.Dir(\"probe\")（OverridePath 已设）", () => SaveSandbox.Dir("probe"), iso, "probe");
            SaveRoot.Override = null;
            SaveSandbox.OverridePath = null;
            SaveCenter.OverrideRoot = null;

            // ════════════════════════════════════════════════════════════════════
            Section("F 清 env ⇒ 恢复默认解析，不残留隔离状态");
            Environment.SetEnvironmentVariable(Env, null);
            bool still = ReplicaSaveIsolation.ApplyFromEnvironment();
            Check(!still, "F1 清 env 后 ApplyFromEnvironment() == false");
            Check(!ReplicaSaveIsolation.Active && !SaveRoot.IsIsolationActive, "F2 Active / IsIsolationActive == false");
            Check(ReplicaSaveIsolation.Root == null && SaveRoot.IsolationRoot == null, "F3 IsolationRoot == null（不残留上一轮隔离根）");
            string sentinelC = System.IO.Path.Combine(baseDir, "selftest_override_c");
            SaveRoot.Override = sentinelC;
            Check(SamePath(SaveRoot.Path, sentinelC), "F4 清 env 后 SaveRoot.Path 回到既有第一档 Override（旧行为）");
            Check(SamePath(SaveCenter.RootDir, System.IO.Path.Combine(sentinelC, SaveCenter.RootDirName)),
                  "F5 SaveCenter.RootDir = <Override>/WarpforgeSave（旧行为）");
            string sbAfter = SaveSandbox.Dir("probe");
            Check(sbAfter != null && !Under(sbAfter, iso) && Under(sbAfter, Application.temporaryCachePath),
                  "F6 SaveSandbox.Dir 清 env 后回到批处理旧路（temporaryCachePath 沙箱，不再是隔离根）：" + sbAfter);
            Check(SaveRoot.Ensure() && Directory.Exists(sentinelC), "F7 清 env 后 SaveRoot.Ensure() 走 Override 并成功（不写隔离根）");
            Check(SamePath(SaveCenter.RootDir, System.IO.Path.Combine(sentinelC, SaveCenter.RootDirName)), "F8 Ensure 后 SaveCenter.RootDir 仍跟 Override");
            SaveRoot.Override = null;
        }
        finally
        {
            // ---- 还原宿主原状态 ----
            try { Environment.SetEnvironmentVariable(Env, prevEnv); } catch { }
            SaveRoot.Override = oSaveRoot;
            SaveSandbox.OverridePath = oSandboxOverride;
            SaveSandbox.DisableForTest = oSandboxDisable;
            SaveSandbox.BatchModeProbe = oSandboxProbe;
            SaveCenter.OverrideRoot = oCenterRoot;
            NetConfig.OverridePath = oNet;
            ProfileData.SavePathOverrideForTest = oProfile;
            ReplayStore.OverrideDir = oReplayDir;
            ReplayStore.PlayerRootForTest = oReplayPlayerRoot;
            CardProgress.OverridePath = oCard;
            DailyData.OverrideDir = oDaily;
            BattleLogData.OverrideDir = oBlog;
            DraftModeWindow.OverrideDir = oDraft;
            ExpansionPassSave.OverrideDir = oExp;
            InboxData.OverrideDir = oInbox;
            InventoryStore.OverrideDir = oInv;
            RankedData.OverrideDir = oRanked;
            LegacySaveReader.LegacyRootOverride = oLegacy;
            RuleEngine.DeckStore.OverridePath = oDeck;
            RuleEngine.DeckStore.BatchModeProbe = oDeckProbe;
            try { ReplicaSaveIsolation.ApplyFromEnvironment(); } catch { }   // 让隔离静态状态与还原后的 env 一致
            StopCapture();
            try { if (Directory.Exists(baseDir)) Directory.Delete(baseDir, true); } catch { }
            Debug.Log("=== " + Tag + " 结束：通过 " + _pass + " · 失败 " + _fail + " ===");
        }
    }
}
