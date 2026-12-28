// SocialCloudConfig.cs — 会话453 · 自建云社交增强 Stage 0：配置（环境变量 → 不可变配置对象）
//
// 🔶 自己设计（非原版 · 服务器相关）：原版 Warpforge 的账号 / 好友 / 聊天 / 邀请 / 联盟都由官方 PlayFab / Photon 后端提供，
//    官方已关服，本地复刻没有任何官方社交服务器。本类属于「可选的自建云社交增强」的客户端配置层，全部是自设计，不是官方行为。
//    🆕 会话462（用户会话461拍板）：**真实 Player 默认启用**（FromEnvironment 未设开关就用 SocialCloudDefaults.ProductionBaseUrl）；
//    显式 WF_REPLICA_SOCIAL_CLOUD=0 才回退旧离线零网络。Parse(Func)/InstallForTest 仍默认关（Editor 单测不意外连生产）。
//    启用只代表配置可用；启动不自动联网，首次点注册/登录或恢复已登录会话才发请求。
//
// 只读进程环境变量（每次 FromEnvironment 现读一次，不写回、不缓存到磁盘、不读硬件号）：
//   WF_REPLICA_SOCIAL_CLOUD        开关（FromEnvironment）：未设=默认开；"1"/"on"/"true"=开；"0"/"off"/"false"/其它=关
//   WF_REPLICA_SOCIAL_URL          基址，如 https://host/t/<token> 或 http://127.0.0.1:port/t/<token>（测试用回环）
//                                  拒绝：空、非 http(s)、明文 http 且主机不是回环（127.0.0.1 / localhost / ::1）、带用户信息、带查询/片段
//                                  （基址里可能含路径令牌 ⇒ 本类不进日志；日志只用 DescribeEndpointForLog() 的 scheme://authority）
//   WF_REPLICA_SOCIAL_TIMEOUT_MS   单次请求超时毫秒，默认 8000，夹到 1000..30000；非数字 ⇒ 默认
//   WF_REPLICA_SOCIAL_HEARTBEAT_MS 在线 presence.beat 间隔毫秒，默认 10000，夹到 2000..25000；非数字 ⇒ 默认
//   WF_REPLICA_SOCIAL_DEV          可选：安装 id 覆盖（只进请求体 dev 字段，不进日志原值）
//
// ⛔ 业务代码/日志不复制生产 IP/令牌；唯一内置真源 = 生成的 Shell/SocialCloudDefaults.g.cs（会话462）。⛔ 不在这里碰 PlayerPrefs / Resources（安装 id 的解析在 SocialCloudRuntime，且只在启用后、主线程上）。
using System;
using System.Globalization;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版 · 服务器相关）：自建云社交增强的配置快照（不可变，由 <see cref="FromEnvironment"/> 现读 env 生成）。</summary>
    public sealed class SocialCloudConfig
    {
        public const string EnvEnabled = "WF_REPLICA_SOCIAL_CLOUD";
        public const string EnvUrl = "WF_REPLICA_SOCIAL_URL";
        public const string EnvTimeoutMs = "WF_REPLICA_SOCIAL_TIMEOUT_MS";
        public const string EnvHeartbeatMs = "WF_REPLICA_SOCIAL_HEARTBEAT_MS";
        public const string EnvDev = "WF_REPLICA_SOCIAL_DEV";

        public const int DefaultTimeoutMs = 8000;
        public const int MinTimeoutMs = 1000;
        public const int MaxTimeoutMs = 30000;
        public const int DefaultHeartbeatMs = 10000;
        public const int MinHeartbeatMs = 2000;
        public const int MaxHeartbeatMs = 25000;

        /// <summary>开关是否打开（env 真值）。即使基址非法也为 true，便于区分「没开」与「开了但配置坏」。</summary>
        public bool FlagOn;
        /// <summary>最终是否可用：= FlagOn 且 <see cref="ConfigError"/> 为空。</summary>
        public bool Enabled;
        /// <summary>归一后的基址（去首尾空白与末尾 '/'）；不可用时为 null。</summary>
        public string BaseUrl;
        /// <summary>配置错误码；"" = 无错。取值：base_url_missing / base_url_invalid / base_url_scheme / base_url_plain_http / base_url_query / base_url_userinfo。</summary>
        public string ConfigError;
        /// <summary>单次 HTTP 超时毫秒（已夹取）。</summary>
        public int TimeoutMs;
        /// <summary>在线心跳间隔毫秒（已夹取）。</summary>
        public int HeartbeatMs;
        /// <summary>env 给的安装 id 覆盖（已 trim；未设 = ""）。原值不进日志。</summary>
        public string DevOverride;

        public SocialCloudConfig()
        {
            FlagOn = false;
            Enabled = false;
            BaseUrl = null;
            ConfigError = "";
            TimeoutMs = DefaultTimeoutMs;
            HeartbeatMs = DefaultHeartbeatMs;
            DevOverride = "";
        }

        /// <summary>从进程环境变量现读配置。任何异常都按「关闭」处理（不抛）。
        /// 🆕 会话462（用户会话461拍板）：生产 Player **默认启用** D4 自有云端点（基址只来自 SocialCloudDefaults.g.cs 一处）。
        ///   · WF_REPLICA_SOCIAL_CLOUD 未设/空白 ⇒ 默认开；显式 0/off/false/no ⇒ 关（回退排障）；1/on/true ⇒ 开。
        ///   · WF_REPLICA_SOCIAL_URL 非空 ⇒ 覆盖内置基址（测试回环/灰度）；空 ⇒ 用内置生产基址。
        ///   · Parse(Func) 纯函数版仍保持「未显式开=关」的旧语义（Editor 单测/InstallForTest 不意外连生产）。</summary>
        public static SocialCloudConfig FromEnvironment()
        {
            // Editor 自检宿主：默认关（除非显式设 env 开关）—— 旧 Editor 断言不因默认启用而走云分支/打生产；
            // 真实 Player（Application.isEditor=false）才默认开 + 内置生产基址。纯逻辑默认开由 ParseCore(..., true, dummy) 自检。
            if (Application.isEditor) return Parse(ReadProcessEnv);
            return ParseCore(ReadProcessEnv, true, SocialCloudDefaults.ProductionBaseUrl);
        }

        static string ReadProcessEnv(string name)
        {
            try { return Environment.GetEnvironmentVariable(name); }
            catch (Exception) { return null; }
        }

        /// <summary>纯函数版解析（自检注入取值的字典，不动进程环境）。默认关（旧语义，保 Editor 断言）。</summary>
        public static SocialCloudConfig Parse(Func<string, string> env)
        {
            return ParseCore(env, false, null);
        }

        /// <summary>🆕 会话462：显式指定「未设开关时默认开/关」与默认基址的纯函数核心。FromEnvironment 传默认开+内置生产基址。</summary>
        public static SocialCloudConfig ParseCore(Func<string, string> env, bool defaultOn, string defaultBaseUrl)
        {
            var c = new SocialCloudConfig();
            if (env == null) return c;

            string flagRaw = SafeGet(env, EnvEnabled);
            c.FlagOn = (defaultOn && string.IsNullOrWhiteSpace(flagRaw)) ? true : IsEnabledFlag(flagRaw);
            if (!c.FlagOn) return c;                       // 显式关：其余 env 一概不看

            string urlRaw = SafeGet(env, EnvUrl);
            if (string.IsNullOrWhiteSpace(urlRaw) && !string.IsNullOrEmpty(defaultBaseUrl)) urlRaw = defaultBaseUrl;
            string normalized, urlErr;
            if (!TryNormalizeBaseUrl(urlRaw, out normalized, out urlErr))
            {
                c.ConfigError = urlErr;
                c.Enabled = false;
                return c;
            }
            c.BaseUrl = normalized;
            c.TimeoutMs = ParseClampedInt(SafeGet(env, EnvTimeoutMs), DefaultTimeoutMs, MinTimeoutMs, MaxTimeoutMs);
            c.HeartbeatMs = ParseClampedInt(SafeGet(env, EnvHeartbeatMs), DefaultHeartbeatMs, MinHeartbeatMs, MaxHeartbeatMs);
            string dev = SafeGet(env, EnvDev);
            c.DevOverride = dev == null ? "" : dev.Trim();
            c.ConfigError = "";
            c.Enabled = true;
            return c;
        }

        static string SafeGet(Func<string, string> env, string name)
        {
            try { return env(name); }
            catch (Exception) { return null; }
        }

        /// <summary>开关判定：只有 "1" / "on" / "true"（忽略大小写、首尾空白）为真；其余（含 null / "" / "0" / "false" / "yes"）为假。</summary>
        public static bool IsEnabledFlag(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return false;
            string v = raw.Trim();
            return string.Equals(v, "1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "on", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>数值 env 解析：非数字 / 空 ⇒ <paramref name="fallback"/>；数字夹到 [min, max]。</summary>
        public static int ParseClampedInt(string raw, int fallback, int min, int max)
        {
            if (string.IsNullOrEmpty(raw)) return fallback;
            int v;
            if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return fallback;
            if (v < min) v = min;
            if (v > max) v = max;
            return v;
        }

        /// <summary>回环主机判定（只认 127.0.0.1 / localhost / ::1，忽略大小写；IPv6 的方括号一并剥掉）。</summary>
        public static bool IsLoopbackHost(string host)
        {
            if (string.IsNullOrEmpty(host)) return false;
            string h = host.Trim();
            if (h.Length >= 2 && h[0] == '[' && h[h.Length - 1] == ']') h = h.Substring(1, h.Length - 2);
            return string.Equals(h, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(h, "localhost", StringComparison.OrdinalIgnoreCase)
                || string.Equals(h, "::1", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>基址归一与校验。成功 ⇒ normalized = 去首尾空白、去掉末尾全部 '/' 的原串；失败 ⇒ error 为错误码。</summary>
        public static bool TryNormalizeBaseUrl(string raw, out string normalized, out string error)
        {
            normalized = null;
            error = "";
            if (raw == null) { error = "base_url_missing"; return false; }
            string s = raw.Trim();
            if (s.Length == 0) { error = "base_url_missing"; return false; }
            s = s.TrimEnd('/');
            if (s.Length == 0) { error = "base_url_invalid"; return false; }
            if (s.IndexOf('?') >= 0 || s.IndexOf('#') >= 0) { error = "base_url_query"; return false; }

            Uri uri;
            if (!Uri.TryCreate(s, UriKind.Absolute, out uri)) { error = "base_url_invalid"; return false; }
            bool https = string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
            bool http = string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
            if (!https && !http) { error = "base_url_scheme"; return false; }
            if (!string.IsNullOrEmpty(uri.UserInfo)) { error = "base_url_userinfo"; return false; }
            if (string.IsNullOrEmpty(uri.Host)) { error = "base_url_invalid"; return false; }
            if (http && !IsLoopbackHost(uri.Host)) { error = "base_url_plain_http"; return false; }

            normalized = s;
            return true;
        }

        /// <summary>某个 op 的完整请求地址：`{BaseUrl}/__social?op={op}`。未启用 / op 为空 ⇒ null。</summary>
        public string EndpointForOp(string op)
        {
            if (!Enabled || string.IsNullOrEmpty(BaseUrl) || string.IsNullOrEmpty(op)) return null;
            return BaseUrl + "/__social?op=" + Uri.EscapeDataString(op);
        }

        /// <summary>可进日志的端点描述：只有 `scheme://authority`（**不含路径令牌、查询**）。非法 ⇒ "(invalid)"。</summary>
        public string DescribeEndpointForLog()
        {
            if (!Enabled || string.IsNullOrEmpty(BaseUrl)) return "(invalid)";
            try
            {
                Uri uri;
                if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out uri)) return "(invalid)";
                return uri.Scheme + "://" + uri.Authority;
            }
            catch (Exception) { return "(invalid)"; }
        }
    }
}
