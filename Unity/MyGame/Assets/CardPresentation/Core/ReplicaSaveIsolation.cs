// ReplicaSaveIsolation.cs — 会话447 · 复刻运行时的**显式存档隔离**入口（默认关）
//
// 目的（给主对话 / runner 用）：
//   · 复刻 Player（`WarpforgePlayer.exe`）带运行期探针跑设置 / 资料 / 改名 / 社交等场景时，会写真实玩家存档
//     （`C:\warpforgesave`）。本入口允许把**整次进程的文件型存档**重定向到一个临时目录，真实根一个字节都不碰。
//   · 默认关闭：**不设环境变量 ⇒ 什么都不做**（不建目录、不打一行日志、不改任何静态状态 ⇒ 生产逐字节等价）。
//
// 环境变量：`WF_REPLICA_SAVE_ROOT=<目录>`
//   · 非空（去掉首尾空白、成对外层引号后仍非空）⇒ 归一化成绝对路径当「隔离根」，目录不存在就建；
//   · 未设 / 空 / 纯空白 ⇒ 未启用；
//   · 设了但不可写 / 非法 ⇒ 仍算启用（不会偷偷回落真实根），报 `[SaveIsolation] 隔离根不可写 …` Error，
//     后续文件写盘各自失败出声（与 `SaveRoot` 对「全都写不进去」的既有口径一致）。
//
// 启用的三个时机（都是为了「早于任何读档」）：
//   ① `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` 的 `AutoBoot()` —— Unity 运行时里最早的托管回调之一
//      （早于 `BeforeSceneLoad` / 场景 `Awake` / `AfterSceneLoad`）。这里读 env、建目录、打 `[SaveIsolation] …` 取证行。
//   ② `SaveRoot.Path` / `SaveRoot.Ensure`（`Shell/SaveRoot.cs`）自己会懒读一次 env —— 就算有谁比 ① 还早，
//      第一次要路径时已经命中隔离根。
//   ③ `PlayerBoot.Boot()`（`AfterSceneLoad`）再幂等补调一次（仅非编辑器；`Application.isEditor` 那道旧闸在其前面）。
//
// 根怎么生效：**只在 `SaveRoot` 一处加了一档**（隔离根优先于自检 `Override` / 批处理沙箱 / `C:\warpforgesave`）；
// 其余存档类一行没改 —— 它们本来就只从 `SaveRoot.Path`（或经 `SaveSandbox.Dir`）拼根。`SaveSandbox.Dir` 另加
// 一条「隔离启用 ⇒ 直接落隔离根」（让 Editor 批处理里设 env 也统一落隔离根；env 未设时逐字同旧）。
//
// 隔离根内的目录布局 = **与真实存档根同形**（不另套 `<root>/save/` 之类）：
//   <隔离根>/WarpforgeSave/<key>.json                中央存档（SaveCenter）
//   <隔离根>/WarpforgeDecks.json                     卡组（RuleEngine.DeckStore）
//   <隔离根>/WarpforgeNet.json                       联机设置（NetConfig）
//   <隔离根>/WarpforgeCardLevels.json                卡牌等级（CardProgress）
//   <隔离根>/WarpforgeProfile/profile.json           玩家档案（ProfileData）
//   <隔离根>/WarpforgeRanked/ranked.json             排位（RankedData）
//   <隔离根>/WarpforgeDaily/daily.json               每日（DailyData）
//   <隔离根>/WarpforgeBattleLog/battlelog.json       对局历史（BattleLogData）
//   <隔离根>/WarpforgeDraft/run.json                 选秀一局存档（DraftModeWindow）
//   <隔离根>/WarpforgeExpansionPass/pass.json        扩展通行证（ExpansionPassEvent）
//   <隔离根>/WarpforgeInbox/inbox.json               收件箱已读/已领（InboxData）
//   <隔离根>/WarpforgeInventory/<name>.json          背包拥有数（InventoryStore / ShopData）
//   <隔离根>/WarpforgeReplays/…                      录像（ReplayStore）
//   ⇒ 运行结束把整个隔离根留下当证据或直接删除都行。
//
// 🔴 不覆盖的东西（如实列，⛔ 不改写盘语义、不碰注册表）：
//   · **Unity `PlayerPrefs`**（Windows 独立版落 `HKCU\Software\<company>\<product>` 注册表）—— Unity 没有
//     env / 路径重定向口，本类**不动**它。产品里仍在读写的键见 `_tmp_view/s447_agents/save_isolation/使用说明.md`；
//     runner 侧请在起 Player 前备份该注册表键、退出后还原（步骤见同一份说明）。
//   · **诊断/日志类**（不是玩家存档）：`ClickLog`（`_tmp_view/click_log.txt` 或 `persistentDataPath`）、
//     `AnimTrace`（`WF_ANIM_TRACE=1` 时写 `persistentDataPath/WarpforgeAnimTrace/`）、`S3Trace`（`WF_S3_TRACE=1`）、
//     `Watch`（`-wfwatch` 的 `watch.log`）、`PlayerBoot` / `BattleAutoDrive` 的截图（由命令行路径指定）、
//     运行期探针的文件（各自的 `WF_RUNTIME_DIR` 等）—— 它们不写 `C:\warpforgesave`，也不在隔离根内。
//   · 各存档类自己的**自检** `Override*` 静态字段（`OverrideDir` / `OverridePath` / `PlayerRootForTest` 等）——
//     生产路径恒为 null；只有自检会设。设了仍优先于隔离根（它们是各存储自己的口，本类不越权改）。
//
// 🔶 自己设计（非原版）：原版存档在服务端（PlayFab / PlayerDataManager），本地只有一份设置/凭据二进制档；
//    「复刻运行时把本地整次运行重定向到临时目录」这条判据在原版里不存在，属测试基建，只能我们定。
using System;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>显式存档隔离入口（见文件头）。真正改根的逻辑在 <see cref="SaveRoot"/> 的类尾追加区。</summary>
    public static class ReplicaSaveIsolation
    {
        /// <summary>唯一的启用开关（环境变量名）。</summary>
        public const string EnvVar = "WF_REPLICA_SAVE_ROOT";

        /// <summary>现在是否处于隔离（只读；未设 env ⇒ false）。</summary>
        public static bool Active { get { return SaveRoot.IsIsolationActive; } }

        /// <summary>当前隔离根（归一化后的绝对路径；未启用 ⇒ `null`）。</summary>
        public static string Root { get { return SaveRoot.IsolationRoot; } }

        /// <summary>最早时机（`SubsystemRegistration`：早于 `BeforeSceneLoad` / 场景 Awake / `AfterSceneLoad`）。
        /// env 未设 ⇒ 空操作。内部已兜异常：隔离入口自己不许把启动打崩。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void AutoBoot()
        {
            try { ApplyFromEnvironment(); }
            catch (Exception e)
            {
                Debug.LogError("[SaveIsolation] 启动读取 env " + EnvVar + " 失败：" + e.GetType().Name + ": " + e.Message
                             + " ⇒ 隔离未生效（不会假装隔离成功）");
            }
        }

        /// <summary>重新读 env 并应用/清除隔离（启动调一次；自检改 env 后也调它）。返回是否处于隔离。
        /// env 未设 ⇒ 返回 false，不打日志、不建目录。</summary>
        public static bool ApplyFromEnvironment()
        {
            try { return SaveRoot.ApplyIsolationFromEnvironment(); }
            catch (Exception e)
            {
                Debug.LogError("[SaveIsolation] 应用 env " + EnvVar + " 失败：" + e.GetType().Name + ": " + e.Message
                             + " ⇒ 隔离未生效（不会假装隔离成功）");
                return false;
            }
        }

        /// <summary>读 env 原值（异常/未设 ⇒ null）。</summary>
        internal static string ReadEnvRaw()
        {
            try { return Environment.GetEnvironmentVariable(EnvVar); }
            catch { return null; }
        }

        /// <summary>env 原值 → 归一化隔离根。未设 / 空 / 纯空白 ⇒ `null`（未启用）。
        /// <para>· 去掉首尾空白；成对的外层双引号（cmd 里 `set VAR="C:\a b"` 会把引号也存进去）去掉后再 trim；</para>
        /// <para>· 交给 `Path.GetFullPath` 归一化（相对路径相对当前工作目录）；非根目录去掉末尾分隔符；</para>
        /// <para>· 归一化抛异常 ⇒ 返回修剪后的原串（**非 null**）⇒ 仍算启用，让建目录/写盘去大声失败，⛔ 不回落真实根。</para></summary>
        public static string NormalizeRoot(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            string v = raw.Trim();
            if (v.Length >= 2 && v[0] == '"' && v[v.Length - 1] == '"')
            {
                string inner = v.Substring(1, v.Length - 2).Trim();
                if (inner.Length > 0) v = inner;     // `""`（引号里空）⇒ 保留成非法路径去大声失败，⛔ 不当成未设
            }
            if (v.Length == 0) return null;
            try
            {
                string full = System.IO.Path.GetFullPath(v);
                string rootPart = null;
                try { rootPart = System.IO.Path.GetPathRoot(full); } catch { }
                if (!string.IsNullOrEmpty(rootPart) && full.Length > rootPart.Length)
                    full = full.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar);
                return full;
            }
            catch
            {
                return v;
            }
        }
    }
}
