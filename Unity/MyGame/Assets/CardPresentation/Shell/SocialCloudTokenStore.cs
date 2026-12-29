// SocialCloudTokenStore.cs — 会话462 · 账号会话令牌的本机安全保管（Windows DPAPI · CurrentUser）
//
// 🔶 自己设计（非原版 · 服务器相关 · 安全存储）：原版离线 PC 没有会话令牌（账号态靠本地 marker 恢复）；
//   D4 自有云 /__social 的社交/心跳要 X-WF-Session，所以「重启后仍是已登录账号」需要把 D4 SocialCloudSession 的令牌
//   加密后落盘。用 crypt32!CryptProtectData（DPAPI，CRYPTPROTECT_UI_FORBIDDEN，仅当前 Windows 用户可解），
//   ⛔ 绝不明文写 token、不进日志/探针/异常消息；文件放 <BaseRoot>/WarpforgeAccount/session.dat，只保管当前账号。
//   · 登出 / 401 / 切换游客时删除；登录切号时先写新的再重启。
//   · 不解密成功就返回 null（不抛），由 AccountSessionController 决定只保留账号本地档、云功能待重登。
//   · Editor/批处理自检：不要调真实 Save（会写盘）；需要测恢复用内存 SaveForTest/LoadForTest。
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 DPAPI 加密的会话快照（只在本进程/解密后存在内存）。</summary>
    [Serializable]
    public sealed class SocialCloudTokenSnapshot
    {
        public string pid = "";
        public string token = "";
        public string name = "";
        public string expiresAt = "";
    }

    /// <summary>🆕 会话469：令牌保管箱读取结果（区分「没有」与「有但坏了」；调用方据此给清晰状态，而不是一律当未登录）。</summary>
    public enum TokenLoadStatus
    {
        Ok = 0,
        Missing = 1,
        Unsupported = 2,
        TooLarge = 3,
        CorruptEncoding = 4,
        DecryptFailed = 5,
        MalformedSnapshot = 6,
        PidMismatch = 7,
    }

    /// <summary>🔶 账号令牌安全保管（仅 Windows DPAPI）。</summary>
    public static class SocialCloudTokenStore
    {
        public const string FileName = "session.dat";
        /// <summary>🆕 会话469：密文文件体积上限（正常密文 &lt; 2 KB）。超过即视为损坏/被替换，不把任意大文件送进 DPAPI。</summary>
        public const int MaxTokenFileBytes = 64 * 1024;
        /// <summary>🆕 会话469：损坏密文隔离副本前缀（只移动 DPAPI 密文，永不含明文；不会自动恢复旧令牌）。</summary>
        public const string CorruptPrefix = "session.dat.corrupt-";
        static readonly byte[] Entropy = Encoding.UTF8.GetBytes("WF.Replica.AccountSession.v1");
        const int CRYPTPROTECT_UI_FORBIDDEN = 0x1;

        static SocialCloudTokenSnapshot _memForTest;

        public static string FilePath { get { return Path.Combine(AccountIdentityStore.AccountDir(AccountIdentityStore.RootDir), FileName); } }
        public static bool Exists { get { try { return File.Exists(FilePath); } catch { return false; } } }

        static bool IsWindows { get { try { return Environment.OSVersion.Platform == PlatformID.Win32NT; } catch { return false; } } }

        [StructLayout(LayoutKind.Sequential)]
        struct DATA_BLOB { public int cbData; public IntPtr pbData; }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CryptProtectData(ref DATA_BLOB pDataIn, string szDataDescr, ref DATA_BLOB pOptionalEntropy,
            IntPtr pvReserved, IntPtr pPromptStruct, int dwFlags, out DATA_BLOB pDataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CryptUnprotectData(ref DATA_BLOB pDataIn, IntPtr ppszDataDescr, ref DATA_BLOB pOptionalEntropy,
            IntPtr pvReserved, IntPtr pPromptStruct, int dwFlags, out DATA_BLOB pDataOut);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr LocalFree(IntPtr hMem);

        static bool Protect(byte[] plain, out byte[] cipher)
        {
            cipher = null;
            if (plain == null || plain.Length == 0) return false;
            IntPtr pin = IntPtr.Zero, pout = IntPtr.Zero, pent = IntPtr.Zero;
            DATA_BLOB din = new DATA_BLOB(), dent = new DATA_BLOB(), dout = new DATA_BLOB();
            try
            {
                pin = Marshal.AllocHGlobal(plain.Length);
                Marshal.Copy(plain, 0, pin, plain.Length);
                din.cbData = plain.Length; din.pbData = pin;
                pent = Marshal.AllocHGlobal(Entropy.Length);
                Marshal.Copy(Entropy, 0, pent, Entropy.Length);
                dent.cbData = Entropy.Length; dent.pbData = pent;
                if (!CryptProtectData(ref din, "WfReplicaAccountSession", ref dent, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, out dout))
                    return false;
                pout = dout.pbData;
                cipher = new byte[dout.cbData];
                Marshal.Copy(pout, cipher, 0, dout.cbData);
                return true;
            }
            catch { cipher = null; return false; }
            finally
            {
                if (pout != IntPtr.Zero) { try { LocalFree(pout); } catch { } }
                if (pin != IntPtr.Zero) { try { Marshal.FreeHGlobal(pin); } catch { } }
                if (pent != IntPtr.Zero) { try { Marshal.FreeHGlobal(pent); } catch { } }
            }
        }

        static bool Unprotect(byte[] cipher, out byte[] plain)
        {
            plain = null;
            if (cipher == null || cipher.Length == 0) return false;
            IntPtr pin = IntPtr.Zero, pout = IntPtr.Zero, pent = IntPtr.Zero;
            DATA_BLOB din = new DATA_BLOB(), dent = new DATA_BLOB(), dout = new DATA_BLOB();
            try
            {
                pin = Marshal.AllocHGlobal(cipher.Length);
                Marshal.Copy(cipher, 0, pin, cipher.Length);
                din.cbData = cipher.Length; din.pbData = pin;
                pent = Marshal.AllocHGlobal(Entropy.Length);
                Marshal.Copy(Entropy, 0, pent, Entropy.Length);
                dent.cbData = Entropy.Length; dent.pbData = pent;
                if (!CryptUnprotectData(ref din, IntPtr.Zero, ref dent, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, out dout))
                    return false;
                pout = dout.pbData;
                plain = new byte[dout.cbData];
                Marshal.Copy(pout, plain, 0, dout.cbData);
                return true;
            }
            catch { plain = null; return false; }
            finally
            {
                if (pout != IntPtr.Zero) { try { LocalFree(pout); } catch { } }
                if (pin != IntPtr.Zero) { try { Marshal.FreeHGlobal(pin); } catch { } }
                if (pent != IntPtr.Zero) { try { Marshal.FreeHGlobal(pent); } catch { } }
            }
        }

        static string Serialize(SocialCloudTokenSnapshot s)
        {
            return JsonUtility.ToJson(new SocialCloudTokenSnapshot { pid = s.pid ?? "", token = s.token ?? "", name = s.name ?? "", expiresAt = s.expiresAt ?? "" });
        }

        /// <summary>加密并写盘（tmp → Replace；旧文件保留 .bak 供原子替换，但 .bak 同样是 DPAPI 密文——读路径只认 session.dat）。</summary>
        public static bool Save(string pid, string token, string name, string expiresAt)
        {
            if (!AccountIdentityStore.ValidPid(pid) || string.IsNullOrEmpty(token)) return false;
            if (!IsWindows) { Debug.LogWarning("[AccountToken] 非 Windows：DPAPI 不可用，本次不落盘令牌"); return false; }
            byte[] plain = null, cipher = null;
            try
            {
                plain = Encoding.UTF8.GetBytes(Serialize(new SocialCloudTokenSnapshot { pid = pid, token = token, name = name ?? "", expiresAt = expiresAt ?? "" }));
                if (!Protect(plain, out cipher)) { Debug.LogWarning("[AccountToken] DPAPI 加密失败（Win32=" + Marshal.GetLastWin32Error() + "）⇒ 令牌未落盘"); return false; }
                string path = FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp", bak = path + ".bak";
                File.WriteAllText(tmp, Convert.ToBase64String(cipher), new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, bak); }
                    catch { try { File.Delete(path); } catch { } File.Move(tmp, path); }
                }
                else File.Move(tmp, path);
                // File.Replace 会生成旧密文 .bak；不留历史令牌（轮换后旧令牌仍在有效期内），立即删除。
                try { if (File.Exists(bak)) File.Delete(bak); } catch { }
                Debug.Log("[AccountToken] 会话令牌已用 DPAPI 加密落盘（pid=" + pid + "，密文 " + cipher.Length + " B；不含令牌/密码日志）");
                return true;
            }
            catch (Exception e)
            {
                // ⛔ 不打 e.Message 外的任何载荷；类型足够定位 IO/加密问题
                Debug.LogWarning("[AccountToken] 保存会话令牌失败：" + e.GetType().Name);
                return false;
            }
            finally
            {
                if (plain != null) Array.Clear(plain, 0, plain.Length);
                if (cipher != null) Array.Clear(cipher, 0, cipher.Length);
            }
        }

        /// <summary>读盘并解密；pid 必须等于当前产品身份账号 pid（防串号）。失败返回 null，不抛、不删档（由调用方决定清）。</summary>
        public static SocialCloudTokenSnapshot Load(string expectedPid)
        {
            TokenLoadStatus st;
            return LoadDetailed(expectedPid, out st);
        }

        /// <summary>🆕 会话469：带结果的读盘（Missing / Unsupported / TooLarge / CorruptEncoding / DecryptFailed / MalformedSnapshot / PidMismatch）。
        /// ⛔ 不抛、不删除任何文件、日志不含密文/明文/令牌。调用方：Snap!=null ⇔ Status==Ok。</summary>
        public static SocialCloudTokenSnapshot LoadDetailed(string expectedPid, out TokenLoadStatus status)
        {
            status = TokenLoadStatus.Missing;
            if (!AccountIdentityStore.ValidPid(expectedPid)) { status = TokenLoadStatus.Unsupported; return null; }
            if (!IsWindows) { status = TokenLoadStatus.Unsupported; return null; }
            try
            {
                string path = FilePath;
                if (!File.Exists(path)) { status = TokenLoadStatus.Missing; return null; }
                var fi = new FileInfo(path);
                if (fi.Length <= 0 || fi.Length > MaxTokenFileBytes)
                {
                    status = TokenLoadStatus.TooLarge;
                    Debug.LogWarning("[AccountToken] 会话令牌文件体积异常（" + fi.Length + " B，上限 " + MaxTokenFileBytes + "）⇒ 视为损坏，需重新登录云端");
                    return null;
                }
                byte[] cipher;
                try { cipher = Convert.FromBase64String(File.ReadAllText(path, Encoding.UTF8).Trim()); }
                catch (FormatException) { status = TokenLoadStatus.CorruptEncoding; Debug.LogWarning("[AccountToken] 会话令牌文件已损坏（base64 无效）⇒ 需重新登录云端"); return null; }
                if (cipher == null || cipher.Length == 0) { status = TokenLoadStatus.CorruptEncoding; Debug.LogWarning("[AccountToken] 会话令牌文件为空密文 ⇒ 需重新登录云端"); return null; }
                byte[] plain;
                if (!Unprotect(cipher, out plain) || plain == null)
                {
                    status = TokenLoadStatus.DecryptFailed;
                    Debug.LogWarning("[AccountToken] DPAPI 解密失败（可能换了 Windows 用户/文件被篡改或损坏）⇒ 需重新登录云端");
                    return null;
                }
                try
                {
                    string json = Encoding.UTF8.GetString(plain);
                    SocialCloudTokenSnapshot s = null;
                    try { s = JsonUtility.FromJson<SocialCloudTokenSnapshot>(json); } catch (Exception) { s = null; }
                    if (s == null || string.IsNullOrEmpty(s.token))
                    {
                        status = TokenLoadStatus.MalformedSnapshot;
                        Debug.LogWarning("[AccountToken] 会话快照为空或无令牌 ⇒ 不恢复");
                        return null;
                    }
                    if (!string.Equals(s.pid, expectedPid, StringComparison.Ordinal) || !AccountIdentityStore.ValidPid(s.pid))
                    {
                        status = TokenLoadStatus.PidMismatch;
                        Debug.LogWarning("[AccountToken] 会话快照 pid 与当前账号不一致（密文可能被替换）⇒ 不恢复");
                        return null;
                    }
                    status = TokenLoadStatus.Ok;
                    return s;
                }
                finally { Array.Clear(plain, 0, plain.Length); }
            }
            catch (Exception e)
            {
                status = TokenLoadStatus.DecryptFailed;
                Debug.LogWarning("[AccountToken] 读取会话令牌失败：" + e.GetType().Name);
                return null;
            }
        }

        /// <summary>🆕 会话469：把不可用（损坏/被替换/解密失败）的密文文件改名隔离为 session.dat.corrupt-&lt;utc&gt;，避免每次启动重复撞坏文件。
        /// 只移动密文，不解密、不沿用；返回隔离后的文件名（失败/无文件返回 ""）。</summary>
        public static string QuarantineCorrupt()
        {
            try
            {
                string p = FilePath;
                if (!File.Exists(p)) return "";
                string dst = p + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
                File.Move(p, dst);
                return Path.GetFileName(dst);
            }
            catch (Exception e) { Debug.LogWarning("[AccountToken] 隔离损坏令牌文件失败：" + e.GetType().Name); return ""; }
        }

        public static void Delete()
        {
            _memForTest = null;
            try
            {
                string p = FilePath;
                if (File.Exists(p)) File.Delete(p);
                if (File.Exists(p + ".tmp")) File.Delete(p + ".tmp");
                if (File.Exists(p + ".bak")) File.Delete(p + ".bak");
                // 会话469：损坏隔离副本同样是本账号的旧密文，登出/清理一并删除（只删 WarpforgeAccount 下本保管箱的副本）。
                string dir = Path.GetDirectoryName(p);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    foreach (string old in Directory.GetFiles(dir, CorruptPrefix + "*"))
                    {
                        try { File.Delete(old); } catch (Exception) { }
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[AccountToken] 删除会话令牌文件失败：" + e.GetType().Name); }
        }

        // ---- 自检内存实现（不碰 crypt32/盘）----
        public static void SaveForTest(SocialCloudTokenSnapshot s) { _memForTest = s == null ? null : new SocialCloudTokenSnapshot { pid = s.pid, token = s.token, name = s.name, expiresAt = s.expiresAt }; }
        public static SocialCloudTokenSnapshot LoadForTest(string pid) { return (_memForTest != null && _memForTest.pid == pid) ? _memForTest : null; }
        public static void ClearForTest() { _memForTest = null; }
    }
}
