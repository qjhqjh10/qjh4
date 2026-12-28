// AccountIdentityStore.cs — 会话462 · D4 产品身份（离线游客 / 已登录账号）落盘真源
//
// 口径来源：E:/warpforge/05_工具/mod/WfOfflineProbe/Probes/StateProfiles.cs（原版离线自设计）。
//   · 身份键只有两种：`guest` / `acct-<pid>`（pid = D4 自有云 /__social account.login 返回的 OFFLINE+10 位数字）。
//   · 这份身份文件放「存档基根」的 WarpforgeAccount/ 下，永不放进任何 profile 目录（否则鸡生蛋）。
//   · 存档本体分工见 SaveRoot.cs：生产运行时 SaveRoot.Path = <BaseRoot>/profiles/<activeKey>。
//   · 本类只做纯文件读写（不碰 Unity 场景对象、不发网络、不存令牌）；令牌在 SocialCloudTokenStore（DPAPI）。
//
// 🔶 自己设计（非原版）：目录从原版 %LOCALAPPDATA%\WarpforgeOffline 改为 D4 的 C:\warpforgesave\WarpforgeAccount，
//    因为 D4 的存档根与存储面不同；「两键 / 两档 / 不继承 / 新号全新 / 登出回游客」的产品规则照原版离线。
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 D4 产品身份快照（JsonUtility 可序列化）。</summary>
    [Serializable]
    public sealed class AccountIdentity
    {
        public int schema = 1;
        public int generation;
        public string activeKey = AccountIdentityStore.GuestKey;
        public string accountPid = "";
        public string accountName = "";
        public bool loggedIn;
        public long updatedUtcMs;

        public AccountIdentity Clone()
        {
            return new AccountIdentity
            {
                schema = schema, generation = generation, activeKey = activeKey, accountPid = accountPid,
                accountName = accountName, loggedIn = loggedIn, updatedUtcMs = updatedUtcMs
            };
        }
    }

    /// <summary>🔶 D4 产品身份唯一读写口（单一写者）。Editor/批处理自检通过 RootOverrideForTest 指到临时根，绝不碰真实档。</summary>
    public static class AccountIdentityStore
    {
        public const string GuestKey = "guest";
        public const string DirName = "WarpforgeAccount";
        public const string IdentityFileName = "identity.json";
        public const string ProfilesDirName = "profiles";
        public const string PidPrefix = "OFFLINE";
        public const int PidLength = 17;

        /// <summary>仅自检：把「存档基根」改到临时目录（不是 profile 目录）。用完必须还原 null。</summary>
        public static string RootOverrideForTest;

        static AccountIdentity _cached;
        static string _cachedRoot;

        /// <summary>存档基根（未套 profiles/&lt;key&gt;）。生产 = SaveRoot.BaseRoot；自检 = RootOverrideForTest。</summary>
        public static string RootDir
        {
            get
            {
                if (!string.IsNullOrEmpty(RootOverrideForTest)) return RootOverrideForTest;
                return SaveRoot.BaseRoot;
            }
        }

        public static string AccountDir(string baseRoot) { return Path.Combine(baseRoot, DirName); }
        public static string IdentityPath(string baseRoot) { return Path.Combine(AccountDir(baseRoot), IdentityFileName); }
        public static string BackPath(string baseRoot) { return IdentityPath(baseRoot) + ".bak"; }
        public static string ProfilesDir(string baseRoot) { return Path.Combine(baseRoot, ProfilesDirName); }

        /// <summary>原版离线 ValidPid 的 D4 版：D4 服务端账号 pid 恒为 OFFLINE + 10 位十进制；不接受其它字符（键会进路径）。</summary>
        public static bool ValidPid(string pid)
        {
            if (string.IsNullOrEmpty(pid) || pid.Length != PidLength) return false;
            if (!pid.StartsWith(PidPrefix, StringComparison.Ordinal)) return false;
            for (int i = PidPrefix.Length; i < pid.Length; i++)
            {
                char c = pid[i];
                if (c < '0' || c > '9') return false;
            }
            return true;
        }

        public static string KeyOfAccount(string pid) { return ValidPid(pid) ? ("acct-" + pid) : ""; }

        /// <summary>某个身份键对应的存档目录（只做字符串拼接；不建目录）。非法键返回空串。</summary>
        public static string ProfileDirForKey(string baseRoot, string key)
        {
            if (string.IsNullOrEmpty(baseRoot) || string.IsNullOrEmpty(key)) return "";
            if (key != GuestKey)
            {
                if (!key.StartsWith("acct-", StringComparison.Ordinal)) return "";
                if (!ValidPid(key.Substring(5))) return "";
            }
            return Path.Combine(ProfilesDir(baseRoot), key);
        }

        public static AccountIdentity DefaultGuest()
        {
            return new AccountIdentity
            {
                schema = 1, generation = 0, activeKey = GuestKey, accountPid = "", accountName = "", loggedIn = false, updatedUtcMs = 0
            };
        }

        // ============================================================ 读 / 校验

        static AccountIdentity ParseAndValidate(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            AccountIdentity id = null;
            try { id = JsonUtility.FromJson<AccountIdentity>(json); } catch { return null; }
            if (id == null || id.schema != 1) return null;
            if (id.activeKey == GuestKey)
            {
                if (id.loggedIn) return null;
                id.accountPid = ""; id.accountName = "";
                return id;
            }
            if (!id.loggedIn) return null;
            if (!ValidPid(id.accountPid)) return null;
            if (!string.Equals(id.activeKey, "acct-" + id.accountPid, StringComparison.Ordinal)) return null;
            if (id.accountName == null) id.accountName = "";
            return id;
        }

        static bool TryReadFile(string path, out AccountIdentity id)
        {
            id = null;
            try
            {
                if (!File.Exists(path)) return false;
                string s = File.ReadAllText(path, Encoding.UTF8);
                id = ParseAndValidate(s);
                return id != null;
            }
            catch { id = null; return false; }
        }

        /// <summary>只读身份文件（primary，失败退 .bak）；都不存在/都坏 ⇒ null。</summary>
        static AccountIdentity ReadFromDisk(string baseRoot)
        {
            AccountIdentity id;
            if (TryReadFile(IdentityPath(baseRoot), out id)) return id;
            if (TryReadFile(BackPath(baseRoot), out id))
            {
                Debug.LogWarning("[AccountProfile] identity.json 缺失或无效 ⇒ 已从 identity.json.bak 恢复（不静默降级游客）");
                return id;
            }
            return null;
        }

        static void WriteAtomic(string baseRoot, AccountIdentity id)
        {
            string dir = AccountDir(baseRoot);
            Directory.CreateDirectory(dir);
            string path = IdentityPath(baseRoot), bak = BackPath(baseRoot), tmp = path + ".tmp";
            string json = JsonUtility.ToJson(id, true);
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, bak); }
                catch
                {
                    try { File.Copy(path, bak, true); } catch { }
                    try { File.Delete(path); } catch { }
                    File.Move(tmp, path);
                }
            }
            else File.Move(tmp, path);
        }

        // ============================================================ 旧单档 → profiles/guest（仅第一次）

        static readonly string[] LegacyTopNames =
        {
            "WarpforgeSave", "WarpforgeDecks.json", "WarpforgeNet.json", "WarpforgeCardLevels.json",
            "WarpforgeProfile", "WarpforgeRanked", "WarpforgeDaily", "WarpforgeBattleLog", "WarpforgeDraft",
            "WarpforgeExpansionPass", "WarpforgeInbox", "WarpforgeInventory", "WarpforgeReplays", "WarpforgeSkirmishEvent"
        };

        static bool HasLegacyArtifacts(string baseRoot)
        {
            try
            {
                if (string.IsNullOrEmpty(baseRoot) || !Directory.Exists(baseRoot)) return false;
                for (int i = 0; i < LegacyTopNames.Length; i++)
                {
                    string p = Path.Combine(baseRoot, LegacyTopNames[i]);
                    if (Directory.Exists(p) || File.Exists(p)) return true;
                }
            }
            catch { }
            return false;
        }

        static int CopyDirTree(string src, string dst)
        {
            int n = 0;
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src))
            {
                string to = Path.Combine(dst, Path.GetFileName(f));
                File.Copy(f, to, true);
                n++;
            }
            foreach (string d in Directory.GetDirectories(src))
            {
                n += CopyDirTree(d, Path.Combine(dst, Path.GetFileName(d)));
            }
            return n;
        }

        /// <summary>把旧 D4 单档（基根下顶层工件）**复制**到 profiles/guest。原文件保留作只读备份，不删不搬。</summary>
        static int MigrateLegacyToGuest(string baseRoot)
        {
            string guestDir = Path.Combine(ProfilesDir(baseRoot), GuestKey);
            int n = 0;
            Directory.CreateDirectory(guestDir);
            foreach (string name in LegacyTopNames)
            {
                string src = Path.Combine(baseRoot, name);
                string dst = Path.Combine(guestDir, name);
                try
                {
                    if (File.Exists(src)) { File.Copy(src, dst, true); n++; }
                    else if (Directory.Exists(src)) n += CopyDirTree(src, dst);
                }
                catch (Exception e) { Debug.LogError("[AccountProfile] 迁移旧档失败 " + name + "：" + e.GetType().Name + " " + e.Message); throw; }
            }
            Debug.Log("[AccountProfile] 旧单档 → profiles/guest 已复制 " + n + " 个文件（原文件保留作备份，不删）");
            return n;
        }

        // ============================================================ 启动解析（SaveRoot 第一次要路径时调）

        /// <summary>确保身份存在并按它返回本进程的存档根目录（&lt;BaseRoot&gt;/profiles/&lt;activeKey&gt;）。只会在本进程第一次要路径时写盘。</summary>
        public static string EnsureBoot(string baseRoot)
        {
            try
            {
                if (string.IsNullOrEmpty(baseRoot)) return baseRoot;
                Directory.CreateDirectory(AccountDir(baseRoot));
                AccountIdentity id = ReadFromDisk(baseRoot);
                if (id == null)
                {
                    bool hasPrimary = File.Exists(IdentityPath(baseRoot));
                    if (hasPrimary)
                    {
                        // 主档与 .bak 都坏：绝不静默当游客覆盖；改名隔离后报错，按游客起（玩家可人工恢复备份）。
                        string bad = IdentityPath(baseRoot) + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                        try { File.Move(IdentityPath(baseRoot), bad); } catch { }
                        Debug.LogError("[AccountProfile] identity.json 与 .bak 均不可读 ⇒ 已隔离为 " + bad + "，本次按游客启动；账号档仍在 profiles/acct-* 内未被删除");
                    }
                    bool legacy = HasLegacyArtifacts(baseRoot);
                    // 🔴 会话462 修复（P0 真跑暴露）：先真正复制旧单档到 profiles/guest，复制成功后才写 identity。
                    //   此前漏了这一步调用，日志却写「已迁移」⇒ 旧档留在根、guest 空（假迁移）。复制抛错 ⇒ 外层 catch：本次不写 identity，下次重试。
                    if (legacy) MigrateLegacyToGuest(baseRoot);
                    id = DefaultGuest();
                    id.generation = 1;
                    id.updatedUtcMs = NowMs();
                    WriteAtomic(baseRoot, id);
                    Debug.Log("[AccountProfile] 首次建立产品身份：guest" + (legacy ? "（旧单档已复制到 profiles/guest，旧根原件保留）" : "（空档）"));
                }
                _cached = id.Clone(); _cachedRoot = baseRoot;
                string dir = ProfileDirForKey(baseRoot, id.activeKey);
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(ProfilesDir(baseRoot), GuestKey);
                // 🔴 会话462 修复（P0 真跑暴露）：Path 的契约 = 返回可直接读写的目录。旧根在 Resolve 里已建好；profiles/<key> 也必须在此建好，
                //   否则新账号第一次写入（Decks/Profile/SaveCenter）会遇到 DirectoryNotFoundException。建不出 ⇒ 抛给外层 catch（出声，不静默）。
                Directory.CreateDirectory(dir);
                return dir;
            }
            catch (Exception e)
            {
                Debug.LogError("[AccountProfile] EnsureBoot 异常：" + e.GetType().Name + " " + e.Message + " ⇒ 本次仅在 profiles/guest 上空跑，不改写任何身份文件");
                return Path.Combine(ProfilesDir(baseRoot), GuestKey);
            }
        }

        // ============================================================ 只读当前身份

        static long NowMs() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

        public static AccountIdentity Current
        {
            get
            {
                string root = RootDir;
                if (_cached != null && string.Equals(_cachedRoot, root, StringComparison.OrdinalIgnoreCase)) return _cached.Clone();
                AccountIdentity disk = ReadFromDisk(root) ?? DefaultGuest();
                _cached = disk.Clone(); _cachedRoot = root;
                return disk;
            }
        }

        public static bool IsLoggedIn { get { AccountIdentity c = Current; return c.loggedIn && ValidPid(c.accountPid); } }
        public static bool IsGuest { get { return !IsLoggedIn; } }
        public static string ActiveKey { get { return Current.activeKey; } }
        public static string AccountPid { get { AccountIdentity c = Current; return c.loggedIn ? (c.accountPid ?? "") : ""; } }
        public static string AccountName { get { AccountIdentity c = Current; return c.loggedIn ? (c.accountName ?? "") : ""; } }

        // ============================================================ 写（只由 AccountSessionController 调）

        public static bool SwitchToAccount(string pid, string accountName)
        {
            if (!ValidPid(pid)) { Debug.LogError("[AccountProfile] SwitchToAccount 拒绝：pid 非法"); return false; }
            string root = RootDir;
            AccountIdentity prev = Current;
            var next = new AccountIdentity
            {
                schema = 1, generation = prev.generation + 1, activeKey = "acct-" + pid, accountPid = pid,
                accountName = accountName ?? "", loggedIn = true, updatedUtcMs = NowMs()
            };
            try
            {
                WriteAtomic(root, next);
                _cached = next.Clone(); _cachedRoot = root;
                Debug.Log("[AccountProfile] 身份切换：" + (prev.activeKey ?? "") + " → acct-" + pid + "（gen=" + next.generation + "，新进程生效）");
                return true;
            }
            catch (Exception e) { Debug.LogError("[AccountProfile] 写账号身份失败：" + e.GetType().Name + " " + e.Message); return false; }
        }

        public static bool SwitchToGuest()
        {
            string root = RootDir;
            AccountIdentity prev = Current;
            if (!prev.loggedIn && prev.activeKey == GuestKey) return true;
            var next = new AccountIdentity
            {
                schema = 1, generation = prev.generation + 1, activeKey = GuestKey, accountPid = "", accountName = "", loggedIn = false, updatedUtcMs = NowMs()
            };
            try
            {
                WriteAtomic(root, next);
                _cached = next.Clone(); _cachedRoot = root;
                Debug.Log("[AccountProfile] 身份切换：" + (prev.activeKey ?? "") + " → guest（gen=" + next.generation + "，新进程生效）");
                return true;
            }
            catch (Exception e) { Debug.LogError("[AccountProfile] 写游客身份失败：" + e.GetType().Name + " " + e.Message); return false; }
        }

        /// <summary>只清内存缓存（自检改盘/改 RootOverride 后调）。不删盘。</summary>
        public static void ResetCacheForTest() { _cached = null; _cachedRoot = null; }

        /// <summary>自检夹具：在指定临时基根写一份身份（仅 Editor/测试调，生产路径不调）。</summary>
        public static bool WriteForTest(string baseRoot, bool loggedIn, string pid, string name)
        {
            if (string.IsNullOrEmpty(baseRoot)) return false;
            AccountIdentity prev = DefaultGuest();
            AccountIdentity tmp; if (TryReadFile(IdentityPath(baseRoot), out tmp)) prev = tmp;
            AccountIdentity id = loggedIn
                ? new AccountIdentity { schema = 1, generation = prev.generation + 1, activeKey = loggedIn ? ("acct-" + pid) : GuestKey, accountPid = pid ?? "", accountName = name ?? "", loggedIn = true, updatedUtcMs = NowMs() }
                : new AccountIdentity { schema = 1, generation = prev.generation + 1, activeKey = GuestKey, accountPid = "", accountName = "", loggedIn = false, updatedUtcMs = NowMs() };
            if (loggedIn && !ValidPid(pid)) return false;
            try { WriteAtomic(baseRoot, id); ResetCacheForTest(); return true; } catch { return false; }
        }
    }
}
