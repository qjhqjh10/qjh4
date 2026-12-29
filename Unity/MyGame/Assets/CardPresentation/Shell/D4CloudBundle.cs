// D4CloudBundle.cs — 会话 462 · D4 账号云存档：版本化 bundle（打包 / 解包 / 校验）· 🔶 自己设计（服务器相关）
//
// 设计依据：_tmp_view/s462_agents/cloud_save_sync_spec.md §4.2-4.4。原版离线 PC（CloudSaveProbe）只寄存自己的两文件；
// D4 的存档面是 20+ 个文件/目录（中央 WarpforgeSave/<key>.json + 旧式独立文件双写），所以这里做 D4 自有的单个不透明包：
//   zip(deflate) 内含 `manifest.json` + 白名单内的原始文件（相对 profile 根，正斜杠 UTF-8 路径）→ 外层 base64 文本。
// 实际服务端 `d4_save.py`/`/__saved4` 只按 pid 寄存、按 baseRev 乐观并发，不解包不合并；校验/排除/防穿越都在本类（下载时同样重新校验，绝不信任云端）。
//
// 红线：
//   · 排除：身份/令牌/云备份工作区（本就在 profile 外）、设备级设置 `_ours_LocalPlayerData`（含 loginName/loginPassword/deviceId 等字段）、
//     `_ours_LocalPlayerId`、`WarpforgeNet.json`（含 LAN password）、本地离线社交镜像、反馈问卷、单局瞬态、对账记账、临时/备份/损坏文件。
//   · 回放 `WarpforgeReplays/*.json` 不进核心包；由 AccountCloudSave 作为可选第二包按剩余预算选最新，绝不挤掉核心进度。
//   · 本类不发网络、不写盘、不碰令牌、不读环境变量；纯逻辑可被 Editor 断言与运行时共用。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    [Serializable]
    public sealed class D4BundleEntry
    {
        public string path;
        public long size;
        public string sha256;
    }

    [Serializable]
    public sealed class D4BundleManifest
    {
        public string format;        // "d4save"
        public int schema;           // 1
        public string bundle;        // "core" / "replays"
        public string pid;           // 服务端账号 pid（OFFLINE##########）；下载时必须等于目标账号 pid
        public long savedAtUtcMs;    // 打包时刻（不参与 contentHash）
        public int fileCount;        // = entries.Count
        public string hashAlg;       // "sha256"
        public string contentHash;   // 见 ComputeContentHash
        public List<D4BundleEntry> entries;
    }

    /// <summary>一次打包的结果。ErrorCode 非空 = 失败（绝不把半成品交给上传）。</summary>
    public sealed class D4BundleCapture
    {
        public bool Ok;
        public string ErrorCode = "";
        public string ErrorDetail = "";
        public string Bundle = "";
        public int FileCount;
        public long RawBytes;
        public string ContentHash = "";
        public byte[] ZipBytes;
        public string Base64 = "";
        public readonly List<string> IncludedPaths = new List<string>();
        public readonly List<string> Warnings = new List<string>();
    }

    public sealed class D4BundleVerifyResult
    {
        public bool Ok;
        public string ErrorCode = "";
        public string ErrorDetail = "";
        public D4BundleManifest Manifest;
        public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        public int EntryCount;
        public long RawBytes;
    }

    /// <summary>云包白名单 / 排除规则（单一真源；打包与解包校验共用同一套）。</summary>
    public static class D4CloudPolicy
    {
        public const string Format = "d4save";
        public const int Schema = 1;
        public const string BundleCore = "core";
        public const string BundleReplays = "replays";

        /// <summary>单个 bundle 压缩 zip 的字节硬顶（base64 后约 1.90.0 万字符内；服务端上限 2,000,000 字符/字节量级，留余量）。</summary>
        public const int MaxZipBytes = 1_400_000;
        /// <summary>外层 base64 文本的字符硬顶（与服务端 2,000,000 字符上限留余量）。</summary>
        public const int MaxWireChars = 1_900_000;
        /// <summary>核心包解压后总字节上限（防炸弹；正常样本原始全量 &lt; 0.3 MB）。</summary>
        public const int MaxCoreRawBytes = 32 * 1024 * 1024;
        public const int MaxReplayRawBytes = 128 * 1024 * 1024;
        public const int MaxCoreEntries = 512;
        public const int MaxReplayEntries = 50;
        /// <summary>🆕 会话469：单个 bundle 打包时读入内存的原始字节硬顶（读文件前先看 FileInfo.Length，超限不分配、不读入）。</summary>
        public const long MaxBundleRawBytes = 64L * 1024 * 1024;

        // ---- 核心：明确纳入的顶层文件 ----
        static readonly string[] CoreExactFiles =
        {
            "WarpforgeProfile/profile.json",
            "WarpforgeDecks.json",
            "WarpforgeCardLevels.json",
            // 旧式独立文件（与中央 WarpforgeSave/_ours_* 双写；存在才带，双份一起还原最忠实）
            "WarpforgeRanked/ranked.json",
            "WarpforgeDaily/daily.json",
            "WarpforgeBattleLog/battlelog.json",
            "WarpforgeDraft/run.json",
            "WarpforgeExpansionPass/pass.json",
            "WarpforgeInbox/inbox.json",
            "WarpforgeSkirmishEvent/skirmish_event.json",
        };

        // ---- 核心：`WarpforgeSave/<key>.json` 中整份排除的 key（不区分大小写按 Windows 文件名口径）----
        static readonly HashSet<string> ExcludedCentralKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // 设备级/敏感：本地设置总档（含 loginName/loginPassword/deviceId/playFabId 格子）、本机占位玩家 ID
            "_ours_LocalPlayerData",
            "_ours_LocalPlayerId",
            // 单局瞬态 / 一次性对账记账
            "_ours_PracticeMatch",
            "_ours_Reconcile",      // 另加前缀 `_ours_Reconcile.` 整体排除
            // 本地离线社交模拟状态（登录账号态的社交以自有云为权威；这些缓存不该跨机复活）
            "_ours_AllianceState",
            "_ours_SocialChat",
            "_ours_SocialLocalState",
            "FriendsData",
            "GuildData",
            "GuildInvites",
            "LastOpponentInfo",
            // 🔶 本地问卷历史：源码注明只写本机、绝不上报
            "_ours_FeedbackSubmissions",
        };

        static readonly string[] ExcludedCentralPrefixes =
        {
            "_ours_Reconcile.",
            "_ours_SocialChat.",
            "_ours_AllianceState.",
        };

        static readonly string[] BadMarkers = { ".tmp", ".bak", ".del-", ".corrupt-", ".part", ".partial", ".swp" };

        /// <summary>基本路径卫生：相对、正斜杠、无空段/点段/上跳、无盘符/冒号/控制字符、长度受限。</summary>
        public static bool IsSafeRelativePath(string rel)
        {
            if (string.IsNullOrEmpty(rel) || rel.Length > 240) return false;
            if (rel[0] == '/' || rel[rel.Length - 1] == '/') return false;
            if (rel.IndexOf('\\') >= 0 || rel.IndexOf(':') >= 0) return false;
            for (int i = 0; i < rel.Length; i++)
            {
                char c = rel[i];
                if (c < 0x20 || c == 0x7f) return false;
            }
            string[] segs = rel.Split('/');
            for (int i = 0; i < segs.Length; i++)
            {
                string s = segs[i];
                if (s.Length == 0 || s == "." || s == "..") return false;
                if (s[s.Length - 1] == ' ' || s[s.Length - 1] == '.') return false;   // Windows 会静默去尾点/空格 ⇒ 拒绝
            }
            return true;
        }

        static bool HasBadMarker(string fileName)
        {
            string low = (fileName ?? "").ToLowerInvariant();
            for (int i = 0; i < BadMarkers.Length; i++)
                if (low.IndexOf(BadMarkers[i], StringComparison.Ordinal) >= 0) return true;
            return low.EndsWith("~", StringComparison.Ordinal);
        }

        static bool IsPlainJsonFileName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length <= 5) return false;
            if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return false;
            if (name[0] == '.') return false;
            if (HasBadMarker(name)) return false;
            // 只允许一个普通文件段（无路径）；控制字符/盘符已在 IsSafeRelativePath 拦
            return name.IndexOf('/') < 0 && name.IndexOf('\\') < 0 && name.IndexOf(':') < 0;
        }

        /// <summary>核心包里是否允许出现这个相对路径（白名单 + 敏感排除）。</summary>
        public static bool IsManagedCoreRelative(string rel)
        {
            if (!IsSafeRelativePath(rel)) return false;
            for (int i = 0; i < CoreExactFiles.Length; i++)
                if (string.Equals(rel, CoreExactFiles[i], StringComparison.Ordinal)) return true;

            // 中央存档：WarpforgeSave/<key>.json（整目录受管，按 key 排除敏感/社交/瞬态）
            const string central = "WarpforgeSave/";
            if (rel.StartsWith(central, StringComparison.Ordinal))
            {
                string name = rel.Substring(central.Length);
                if (name.IndexOf('/') >= 0) return false;
                if (!IsPlainJsonFileName(name)) return false;
                string key = name.Substring(0, name.Length - 5); // 去掉 .json
                if (ExcludedCentralKeys.Contains(key)) return false;
                for (int i = 0; i < ExcludedCentralPrefixes.Length; i++)
                    if (key.StartsWith(ExcludedCentralPrefixes[i], StringComparison.OrdinalIgnoreCase)) return false;
                return true;
            }

            // 旧式背包目录：WarpforgeInventory/<name>.json（动态名）
            const string inv = "WarpforgeInventory/";
            if (rel.StartsWith(inv, StringComparison.Ordinal))
            {
                string name = rel.Substring(inv.Length);
                return name.IndexOf('/') < 0 && IsPlainJsonFileName(name);
            }
            return false;
        }

        /// <summary>回放包是否允许这个相对路径（`WarpforgeReplays/<时间>_<我>_vs_<敌>.json`）。</summary>
        public static bool IsManagedReplayRelative(string rel)
        {
            if (!IsSafeRelativePath(rel)) return false;
            const string dir = "WarpforgeReplays/";
            if (!rel.StartsWith(dir, StringComparison.Ordinal)) return false;
            string name = rel.Substring(dir.Length);
            if (name.IndexOf('/') >= 0) return false;
            if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return false;
            if (name.Length <= 5 || name[0] == '.') return false;
            return !HasBadMarker(name);
        }

        public static bool IsExcludedCentralKeyForTest(string key)
        {
            if (string.IsNullOrEmpty(key)) return true;
            if (ExcludedCentralKeys.Contains(key)) return true;
            for (int i = 0; i < ExcludedCentralPrefixes.Length; i++)
                if (key.StartsWith(ExcludedCentralPrefixes[i], StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>列出应进核心包的文件（相对 profile 根的 `/` 路径，按 Ordinal 排序；只含实际存在的普通文件）。</summary>
        public static List<string> EnumerateCoreFiles(string profileDir)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(profileDir) || !Directory.Exists(profileDir)) return list;
            for (int i = 0; i < CoreExactFiles.Length; i++)
            {
                if (File.Exists(Path.Combine(profileDir, CoreExactFiles[i].Replace('/', Path.DirectorySeparatorChar))))
                    list.Add(CoreExactFiles[i]);
            }
            try
            {
                string saveDir = Path.Combine(profileDir, "WarpforgeSave");
                if (Directory.Exists(saveDir))
                {
                    foreach (string f in Directory.GetFiles(saveDir))
                    {
                        string rel = "WarpforgeSave/" + Path.GetFileName(f);
                        if (IsManagedCoreRelative(rel)) list.Add(rel);
                    }
                }
                string invDir = Path.Combine(profileDir, "WarpforgeInventory");
                if (Directory.Exists(invDir))
                {
                    foreach (string f in Directory.GetFiles(invDir))
                    {
                        string rel = "WarpforgeInventory/" + Path.GetFileName(f);
                        if (IsManagedCoreRelative(rel)) list.Add(rel);
                    }
                }
            }
            catch (Exception)
            {
                // 列目录失败：向上抛给 CaptureCore 统一成 error（不在这里吞成空清单，避免把空/半份当「全量」上传）
                throw;
            }
            list.Sort(StringComparer.Ordinal);
            // 去重（防大小写/重复枚举）
            for (int i = list.Count - 1; i > 0; i--)
                if (string.Equals(list[i], list[i - 1], StringComparison.Ordinal)) list.RemoveAt(i);
            return list;
        }

        /// <summary>列出回放文件（相对路径，按文件名新→旧；只含实际存在的普通文件）。</summary>
        public static List<string> EnumerateReplayFiles(string profileDir)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(profileDir)) return list;
            string dir = Path.Combine(profileDir, "WarpforgeReplays");
            if (!Directory.Exists(dir)) return list;
            foreach (string f in Directory.GetFiles(dir))
            {
                string rel = "WarpforgeReplays/" + Path.GetFileName(f);
                if (IsManagedReplayRelative(rel)) list.Add(rel);
            }
            list.Sort(delegate(string a, string b)
            {
                string na = a.Substring("WarpforgeReplays/".Length), nb = b.Substring("WarpforgeReplays/".Length);
                int c = string.CompareOrdinal(nb, na);   // 新→旧：文件名以时间戳开头
                if (c != 0) return c;
                return string.CompareOrdinal(a, b);
            });
            return list;
        }
    }

    /// <summary>打包 / 校验（纯逻辑；不联网、不写盘）。</summary>
    public static class D4CloudBundle
    {
        public const string ManifestEntryName = "manifest.json";
        const int CurrentSchema = D4CloudPolicy.Schema;
        static readonly DateTimeOffset FixedEntryTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
        static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        // ---------------------------------------------------------------- 哈希

        public static string Sha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] d = sha.ComputeHash(data ?? new byte[0]);
                var sb = new StringBuilder(d.Length * 2);
                for (int i = 0; i < d.Length; i++) sb.Append(d[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        /// <summary>内容哈希（与 zip 压缩字节/时间戳无关）：sha256("d4save-v1\0" + bundle + "\n" + 逐项 path\0size\0sha256hex\n)。</summary>
        public static string ComputeContentHash(string bundle, IEnumerable<D4BundleEntry> entries)
        {
            var sorted = new List<D4BundleEntry>(entries ?? new D4BundleEntry[0]);
            sorted.Sort(delegate(D4BundleEntry a, D4BundleEntry b) { return string.CompareOrdinal(a.path ?? "", b.path ?? ""); });
            var sb = new StringBuilder();
            sb.Append("d4save-v1\0").Append(bundle ?? "").Append('\n');
            for (int i = 0; i < sorted.Count; i++)
            {
                D4BundleEntry e = sorted[i];
                sb.Append(e.path ?? "").Append('\0').Append(e.size.ToString(CultureInfo.InvariantCulture)).Append('\0')
                  .Append(e.sha256 ?? "").Append('\n');
            }
            return Sha256Hex(Utf8NoBom.GetBytes(sb.ToString()));
        }

        // ---------------------------------------------------------------- 打包

        /// <summary>核心包：账号 profile 目录内全部受管核心文件（空目录也返回 Ok=true、FileCount=0——由上层决定不上传空包）。</summary>
        public static D4BundleCapture CaptureCore(string profileDir, string accountPid, long savedAtUtcMs)
        {
            return Capture(profileDir, accountPid, savedAtUtcMs, D4CloudPolicy.BundleCore, null, D4CloudPolicy.MaxZipBytes);
        }

        /// <summary>回放包：按预算从新到旧选能放下的最新若干局；一局都放不下返回 FileCount=0 的空结果（不算错误）。</summary>
        public static D4BundleCapture CaptureReplays(string profileDir, string accountPid, long savedAtUtcMs, int maxWireChars)
        {
            var cap = new D4BundleCapture { Bundle = D4CloudPolicy.BundleReplays, Ok = true };
            if (maxWireChars <= 0) return cap;
            var all = new List<string>();
            try { all = D4CloudPolicy.EnumerateReplayFiles(profileDir); }
            catch (Exception e) { return Fail(cap, "enumerate_failed", e.GetType().Name); }
            if (all.Count == 0) return cap;
            // 🆕 会话469：单局文件本身超过原始字节硬顶 ⇒ 永远装不下，先从候选里剔除（不读入内存、也不拖累其它较旧回放）。
            for (int i = all.Count - 1; i >= 0; i--)
            {
                try
                {
                    string rf = Path.Combine(profileDir, all[i].Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(rf) || new FileInfo(rf).Length > D4CloudPolicy.MaxBundleRawBytes) all.RemoveAt(i);
                }
                catch (Exception) { all.RemoveAt(i); }
            }
            if (all.Count == 0) return cap;
            int keep = Math.Min(all.Count, D4CloudPolicy.MaxReplayEntries);
            if (all.Count > keep) all.RemoveRange(keep, all.Count - keep);
            // 从全部能装的候选开始，超预算就丢最旧再重试（≤50，量小；确保永远优先保留最新）
            while (all.Count > 0)
            {
                D4BundleCapture one = Capture(profileDir, accountPid, savedAtUtcMs, D4CloudPolicy.BundleReplays, all, D4CloudPolicy.MaxZipBytes);
                if (!one.Ok)
                {
                    // 🆕 会话469：压缩后超 MaxZipBytes / 原始字节超顶 = 体积超预算（不是损坏）⇒ 丢最旧的一局再试，
                    //   旧码在这里直接返回失败 ⇒ 只要最新的若干局合起来超过 1.4 MB，整个回放包就永远不上传（核心仍传）。
                    if (string.Equals(one.ErrorCode, "too_large", StringComparison.Ordinal) || string.Equals(one.ErrorCode, "too_large_raw", StringComparison.Ordinal))
                    {
                        all.RemoveAt(all.Count - 1);
                        continue;
                    }
                    return one;
                }
                int wire = one.Base64 != null ? one.Base64.Length : 0;
                if (wire <= maxWireChars) return one;
                all.RemoveAt(all.Count - 1);
            }
            return cap;
        }

        static D4BundleCapture Fail(D4BundleCapture cap, string code, string detail)
        {
            cap.Ok = false;
            cap.ErrorCode = code ?? "error";
            cap.ErrorDetail = detail ?? "";
            cap.ZipBytes = null;
            cap.Base64 = "";
            return cap;
        }

        static D4BundleCapture Capture(string profileDir, string accountPid, long savedAtUtcMs, string bundle, List<string> explicitPaths, int maxZipBytes)
        {
            var cap = new D4BundleCapture { Bundle = bundle };
            if (string.IsNullOrEmpty(profileDir)) return Fail(cap, "no_profile_dir", "");
            if (!AccountIdentityStore.ValidPid(accountPid)) return Fail(cap, "bad_pid", "");
            List<string> paths;
            if (explicitPaths != null) paths = new List<string>(explicitPaths);
            else
            {
                try { paths = bundle == D4CloudPolicy.BundleCore ? D4CloudPolicy.EnumerateCoreFiles(profileDir) : D4CloudPolicy.EnumerateReplayFiles(profileDir); }
                catch (Exception e) { return Fail(cap, "enumerate_failed", e.GetType().Name); }
            }
            paths.Sort(StringComparer.Ordinal);
            for (int i = paths.Count - 1; i > 0; i--)
                if (string.Equals(paths[i], paths[i - 1], StringComparison.Ordinal)) paths.RemoveAt(i);

            var entries = new List<D4BundleEntry>();
            var blobs = new List<byte[]>();
            long raw = 0;
            for (int i = 0; i < paths.Count; i++)
            {
                string rel = paths[i];
                bool allowed = bundle == D4CloudPolicy.BundleCore ? D4CloudPolicy.IsManagedCoreRelative(rel) : D4CloudPolicy.IsManagedReplayRelative(rel);
                if (!allowed) { cap.Warnings.Add("skip_not_allowed:" + rel); continue; }
                string full = Path.Combine(profileDir, rel.Replace('/', Path.DirectorySeparatorChar));
                byte[] data;
                try
                {
                    if (!File.Exists(full)) continue;
                    // 🆕 会话469：先看文件长度再决定读不读 —— 单局回放异常大（或总量超顶）时不 File.ReadAllBytes 整份进内存。
                    long flen = new FileInfo(full).Length;
                    if (flen < 0 || raw + flen > D4CloudPolicy.MaxBundleRawBytes)
                        return Fail(cap, "too_large_raw", (raw + Math.Max(0L, flen)).ToString(CultureInfo.InvariantCulture));
                    data = File.ReadAllBytes(full);
                }
                catch (Exception e)
                {
                    // 读盘失败/正被写：整包作废（绝不把漏了关键文件的半份快照当「全量本地」上传/比较）
                    return Fail(cap, "read_failed", Path.GetFileName(rel) + ":" + e.GetType().Name);
                }
                raw += data.Length;
                if (raw > D4CloudPolicy.MaxBundleRawBytes) return Fail(cap, "too_large_raw", raw.ToString(CultureInfo.InvariantCulture));
                entries.Add(new D4BundleEntry { path = rel, size = data.Length, sha256 = Sha256Hex(data) });
                blobs.Add(data);
            }
            int maxEntries = bundle == D4CloudPolicy.BundleCore ? D4CloudPolicy.MaxCoreEntries : D4CloudPolicy.MaxReplayEntries;
            if (entries.Count > maxEntries) return Fail(cap, "too_many_entries", entries.Count.ToString(CultureInfo.InvariantCulture));

            string contentHash = ComputeContentHash(bundle, entries);
            var manifest = new D4BundleManifest
            {
                format = D4CloudPolicy.Format,
                schema = CurrentSchema,
                bundle = bundle,
                pid = accountPid,
                savedAtUtcMs = savedAtUtcMs,
                fileCount = entries.Count,
                hashAlg = "sha256",
                contentHash = contentHash,
                entries = entries,
            };

            byte[] zipBytes;
            try
            {
                using (var ms = new MemoryStream())
                {
                    using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true, Utf8NoBom))
                    {
                        WriteZipEntry(zip, ManifestEntryName, Utf8NoBom.GetBytes(JsonUtility.ToJson(manifest, false)));
                        for (int i = 0; i < entries.Count; i++)
                            WriteZipEntry(zip, entries[i].path, blobs[i]);
                    }
                    zipBytes = ms.ToArray();
                }
            }
            catch (Exception e) { return Fail(cap, "zip_failed", e.GetType().Name); }
            if (zipBytes.Length > maxZipBytes)
            {
                cap.FileCount = entries.Count;
                cap.RawBytes = raw;
                cap.ContentHash = contentHash;
                return Fail(cap, "too_large", zipBytes.Length.ToString(CultureInfo.InvariantCulture));
            }
            cap.Ok = true;
            cap.FileCount = entries.Count;
            cap.RawBytes = raw;
            cap.ContentHash = contentHash;
            cap.ZipBytes = zipBytes;
            cap.Base64 = Convert.ToBase64String(zipBytes);
            cap.IncludedPaths.AddRange(paths.Count == entries.Count ? paths : entries.ConvertAll(delegate(D4BundleEntry e) { return e.path; }));
            cap.Warnings.RemoveAll(delegate(string w) { return w.StartsWith("skip_not_allowed:", StringComparison.Ordinal); });
            return cap;
        }

        static void WriteZipEntry(ZipArchive zip, string name, byte[] data)
        {
            ZipArchiveEntry e = zip.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal);
            try { e.LastWriteTime = FixedEntryTime; } catch (Exception) { }
            using (Stream s = e.Open())
            {
                if (data != null && data.Length > 0) s.Write(data, 0, data.Length);
            }
        }

        // ---------------------------------------------------------------- 校验 / 解包

        static bool IsLowerHex64(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length != 64) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            }
            return true;
        }

        static D4BundleVerifyResult Bad(D4BundleVerifyResult r, string code, string detail)
        {
            r.Ok = false;
            r.ErrorCode = code ?? "bad_bundle";
            r.ErrorDetail = detail ?? "";
            r.Files.Clear();
            return r;
        }

        /// <summary>
        /// 解包并全量校验。expectedBundle = "core"/"replays"；expectedPid = 本次会话/目标账号 pid（⛔ 不用包内 pid 决定落点）。
        /// 任何不符 → Ok=false + ErrorCode，Files 为空；调用方据此保持本地原样。
        /// </summary>
        public static D4BundleVerifyResult UnpackAndVerify(string base64, string expectedBundle, string expectedPid)
        {
            var r = new D4BundleVerifyResult();
            bool core = expectedBundle == D4CloudPolicy.BundleCore;
            if (expectedBundle != D4CloudPolicy.BundleCore && expectedBundle != D4CloudPolicy.BundleReplays)
                return Bad(r, "bad_expected_bundle", expectedBundle ?? "");
            if (!AccountIdentityStore.ValidPid(expectedPid)) return Bad(r, "bad_expected_pid", "");
            if (string.IsNullOrEmpty(base64)) return Bad(r, "empty_payload", "");
            if (base64.Length > D4CloudPolicy.MaxWireChars) return Bad(r, "payload_too_large_chars", base64.Length.ToString(CultureInfo.InvariantCulture));
            byte[] zipBytes;
            try { zipBytes = Convert.FromBase64String(base64); }
            catch (FormatException) { return Bad(r, "bad_base64", ""); }
            if (zipBytes.Length == 0 || zipBytes.Length > D4CloudPolicy.MaxZipBytes + 1024)
                return Bad(r, "zip_size_invalid", zipBytes.Length.ToString(CultureInfo.InvariantCulture));

            int maxRaw = core ? D4CloudPolicy.MaxCoreRawBytes : D4CloudPolicy.MaxReplayRawBytes;
            int maxEntries = core ? D4CloudPolicy.MaxCoreEntries : D4CloudPolicy.MaxReplayEntries;
            D4BundleManifest manifest = null;
            var seenZip = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var rawBlobs = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            long total = 0;
            try
            {
                using (var ms = new MemoryStream(zipBytes, false))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read, false, Utf8NoBom))
                {
                    if (zip.Entries.Count > maxEntries + 1) return Bad(r, "too_many_zip_entries", zip.Entries.Count.ToString(CultureInfo.InvariantCulture));
                    foreach (ZipArchiveEntry ze in zip.Entries)
                    {
                        string name = ze.FullName ?? "";
                        if (name.EndsWith("/", StringComparison.Ordinal) && ze.Length == 0) continue; // 目录条目忽略
                        if (!seenZip.Add(name)) return Bad(r, "duplicate_zip_entry", name);
                        if (name == ManifestEntryName)
                        {
                            if (ze.Length > 256 * 1024) return Bad(r, "manifest_too_large", "");
                            byte[] mb = ReadZipEntryLimited(ze, 256 * 1024);
                            if (mb == null) return Bad(r, "manifest_read_failed", "");
                            try { manifest = JsonUtility.FromJson<D4BundleManifest>(Utf8NoBom.GetString(mb)); }
                            catch (Exception) { return Bad(r, "manifest_json_invalid", ""); }
                            continue;
                        }
                        // 非 manifest：先按命名规则粗筛（不信任包内任何路径）
                        bool allowed = core ? D4CloudPolicy.IsManagedCoreRelative(name) : D4CloudPolicy.IsManagedReplayRelative(name);
                        if (!allowed) return Bad(r, "entry_not_allowed", name.Length > 120 ? name.Substring(0, 120) : name);
                        if (ze.Length < 0 || ze.Length > maxRaw || total + ze.Length > maxRaw) return Bad(r, "entry_too_large", name);
                        byte[] data = ReadZipEntryLimited(ze, (int)Math.Min((long)maxRaw - total, (long)int.MaxValue));
                        if (data == null) return Bad(r, "entry_read_failed", name);
                        if (data.LongLength != ze.Length) return Bad(r, "entry_size_mismatch", name);
                        total += data.Length;
                        rawBlobs[name] = data;
                    }
                }
            }
            catch (InvalidDataException) { return Bad(r, "zip_corrupt", ""); }
            catch (Exception e) { return Bad(r, "zip_read_failed", e.GetType().Name); }

            if (manifest == null) return Bad(r, "manifest_missing", "");
            if (manifest.format != D4CloudPolicy.Format) return Bad(r, "format_mismatch", manifest.format ?? "");
            if (manifest.schema != CurrentSchema) return Bad(r, "schema_unsupported", manifest.schema.ToString(CultureInfo.InvariantCulture));
            if (manifest.bundle != expectedBundle) return Bad(r, "bundle_mismatch", manifest.bundle ?? "");
            if (manifest.pid != expectedPid) return Bad(r, "pid_mismatch", "");   // 不把云端 pid 值原样带进错误细节
            if (manifest.hashAlg != "sha256") return Bad(r, "hash_alg_unsupported", manifest.hashAlg ?? "");
            if (manifest.entries == null) return Bad(r, "entries_missing", "");
            if (manifest.fileCount != manifest.entries.Count) return Bad(r, "file_count_mismatch", "");
            if (manifest.entries.Count == 0) return Bad(r, "empty_bundle", "");
            if (manifest.entries.Count > maxEntries) return Bad(r, "too_many_entries", "");
            if (manifest.savedAtUtcMs < 0) return Bad(r, "bad_saved_at", "");
            if (!IsLowerHex64(manifest.contentHash)) return Bad(r, "bad_content_hash", "");

            var seenManifest = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sorted = new List<D4BundleEntry>(manifest.entries);
            for (int i = 0; i < sorted.Count; i++)
            {
                D4BundleEntry e = sorted[i];
                if (e == null || e.path == null) return Bad(r, "entry_null", "");
                if (!seenManifest.Add(e.path)) return Bad(r, "duplicate_manifest_entry", e.path);
                bool allowed = core ? D4CloudPolicy.IsManagedCoreRelative(e.path) : D4CloudPolicy.IsManagedReplayRelative(e.path);
                if (!allowed) return Bad(r, "entry_not_allowed", e.path);
                if (e.size < 0 || e.size > maxRaw) return Bad(r, "entry_size_invalid", e.path);
                if (!IsLowerHex64(e.sha256)) return Bad(r, "entry_hash_invalid", e.path);
                byte[] data;
                if (!rawBlobs.TryGetValue(e.path, out data)) return Bad(r, "entry_missing_in_zip", e.path);
                if (data.LongLength != e.size) return Bad(r, "entry_size_mismatch", e.path);
                if (!string.Equals(Sha256Hex(data), e.sha256, StringComparison.Ordinal)) return Bad(r, "entry_hash_mismatch", e.path);
            }
            if (rawBlobs.Count != sorted.Count) return Bad(r, "zip_extra_entries", rawBlobs.Count.ToString(CultureInfo.InvariantCulture));
            string computed = ComputeContentHash(expectedBundle, sorted);
            if (!string.Equals(computed, manifest.contentHash, StringComparison.Ordinal)) return Bad(r, "content_hash_mismatch", "");

            // 规范归档完整性（覆盖「解压内容/条目哈希都没变，但 zip 原始字节被改」的字段，例如 local header 的 extra/时间戳/
            // 未用标志、central directory 属性、manifest 的时间戳/元数据等）。v1 包只由本类 Capture 产出：固定条目顺序
            // （manifest 在前，随后按 entries 顺序）、固定条目时间、确定性 JsonUtility 序列化、固定 deflate 设置。
            // 因此按已校验的 manifest + 解压出的原字节**重建规范 zip**，与收到的原始 zip 逐字节相等才算通过。
            // 这不会取代任何内容哈希校验（上面已逐文件 sha256/size + contentHash 全验），而是补上归档容器自身的防篡改。
            byte[] canonical;
            try
            {
                using (var cms = new MemoryStream())
                {
                    using (var czip = new ZipArchive(cms, ZipArchiveMode.Create, true, Utf8NoBom))
                    {
                        WriteZipEntry(czip, ManifestEntryName, Utf8NoBom.GetBytes(JsonUtility.ToJson(manifest, false)));
                        for (int i = 0; i < sorted.Count; i++)
                            WriteZipEntry(czip, sorted[i].path, rawBlobs[sorted[i].path]);
                    }
                    canonical = cms.ToArray();
                }
            }
            catch (Exception e) { return Bad(r, "canonical_rebuild_failed", e.GetType().Name); }
            if (!BytesEqual(zipBytes, canonical)) return Bad(r, "archive_not_canonical", "raw zip bytes differ from canonical v1 archive");

            // 全部通过才填结果（Files 同一引用；调用方只读）
            r.Ok = true;
            r.ErrorCode = "";
            r.ErrorDetail = "";
            r.Manifest = manifest;
            r.EntryCount = sorted.Count;
            r.RawBytes = total;
            foreach (D4BundleEntry e in sorted) r.Files[e.path] = rawBlobs[e.path];
            return r;
        }

        static bool BytesEqual(byte[] a, byte[] b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        static byte[] ReadZipEntryLimited(ZipArchiveEntry ze, int limit)
        {
            try
            {
                using (Stream s = ze.Open())
                using (var ms = new MemoryStream())
                {
                    byte[] buf = new byte[16384];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0)
                    {
                        if (ms.Length + n > limit) return null;
                        ms.Write(buf, 0, n);
                    }
                    return ms.ToArray();
                }
            }
            catch (Exception) { return null; }
        }
    }
}
