// SocialCloudTransport.cs — 会话453 · 自建云社交增强 Stage 0：异步 JSON POST 传输层
//
// 🔶 自己设计（非原版 · 服务器相关）：原版走官方 PlayFab / Photon；本层只服务自建 `/__social`。不是官方协议。
//
// 设计要点：
//   · `ISocialCloudTransport` 可注入（自检用假传输）；生产实现 `HttpSocialCloudTransport` 用 `HttpWebRequest`（先例：Net/NetConfig.cs），
//     请求跑在 **ThreadPool 后台线程**，Unity 主线程只做 `DrainMainThread()` —— 后台绝不碰任何 Unity API（连 Debug.Log 都不碰）。
//   · 完成回调（`onMainThread`）被包进 `ConcurrentQueue`，由主线程泵每帧 `DrainMainThread()` 逐个执行 ⇒ 回调永远在主线程。
//   · 超时：HttpWebRequest.Timeout/ReadWriteTimeout + 一个主控计时器到点 `Abort()`；超时分类为 "timeout"，其余网络/IO/TLS 异常分类为 "network"。
//   · HTTP 状态码原样带回（`Status`）；401/403/400/409/5xx 的语义分类在 `SocialCloudRuntime` 做，本层不解释业务。
//   · ⛔ 令牌脱敏：`X-WF-Session` 只写进请求头；本层**从不记录**请求头、URL（含路径令牌）或请求体；`Error` 只放错误类别 + 异常类型名。
//   · 请求体是主线程已序列化好的字符串（不可变）；后台只读副本。
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace CardPresentation
{
    /// <summary>一次 POST 的输入（全部在主线程构造，交给后台后只读）。</summary>
    public sealed class SocialCloudHttpRequest
    {
        /// <summary>完整地址（含 `?op=`；可能含基址路径令牌 ⇒ 不进日志）。</summary>
        public string Url;
        /// <summary>会话令牌；空/null ⇒ 不带 `X-WF-Session` 头（未登录的 account.register/login/guest）。⛔ 不进日志。</summary>
        public string Session;
        /// <summary>UTF-8 JSON 请求体（可含密码/文本 ⇒ ⛔ 不进日志）。</summary>
        public string JsonBody;
        /// <summary>本次请求超时毫秒（已由配置夹取）。</summary>
        public int TimeoutMs;
    }

    /// <summary>一次 POST 的原始结果（主线程交给完成回调）。</summary>
    public sealed class SocialCloudHttpResponse
    {
        /// <summary>HTTP 状态码；0 = 没拿到 HTTP 响应（传输层失败/超时）。</summary>
        public int Status;
        /// <summary>响应体原文（含 4xx/5xx 的错误信封，便于取服务端 code/error）。</summary>
        public string Body;
        /// <summary>传输层错误码："" = 有 HTTP 响应；"timeout" / "network" / "invalid_request"。</summary>
        public string ErrorCode;
        /// <summary>传输层错误说明（只有类别与异常类型名，不含 URL/令牌/请求体）。</summary>
        public string Error;
        /// <summary>从发出到完成的墙钟毫秒（诊断用）。</summary>
        public long ElapsedMs;

        public bool HasHttpStatus { get { return Status > 0; } }
    }

    /// <summary>传输接口：`Post` 可立即返回（生产 = 丢后台线程）；完成回调必须回到主线程后执行（生产由泵调 <see cref="DrainMainThread"/>；假传输可直接同步或排队）。</summary>
    public interface ISocialCloudTransport
    {
        void Post(SocialCloudHttpRequest request, Action<SocialCloudHttpResponse> onMainThread);
        /// <summary>在主线程调用：把后台线程排进来的完成回调逐个执行掉。假传输可以是空操作。</summary>
        void DrainMainThread();
    }

    /// <summary>生产传输：HttpWebRequest on ThreadPool + 主线程完成队列。无线程在构造时创建；收到 Post 才排一次后台工作项。</summary>
    public sealed class HttpSocialCloudTransport : ISocialCloudTransport
    {
        /// <summary>响应体最多读这么多字符（防御异常大包；自建服务端回包远小于此）。</summary>
        public const int MaxBodyChars = 4 * 1024 * 1024;
        const int TimerGraceMs = 100;

        readonly ConcurrentQueue<Action> _main = new ConcurrentQueue<Action>();
        static int _tlsReady;

        /// <summary>诊断计数（只读）。</summary>
        public int PendingCompletions { get { return _main.Count; } }

        public void Post(SocialCloudHttpRequest request, Action<SocialCloudHttpResponse> onMainThread)
        {
            if (request == null || string.IsNullOrEmpty(request.Url))
            {
                Enqueue(onMainThread, new SocialCloudHttpResponse { ErrorCode = "invalid_request", Error = "invalid_request" });
                return;
            }
            // 拷贝一份不可变输入，避免调用方之后改字段影响后台线程。
            var url = request.Url;
            var session = request.Session ?? "";
            var body = request.JsonBody ?? "{}";
            int timeoutMs = request.TimeoutMs;
            if (timeoutMs < 1) timeoutMs = SocialCloudConfig.DefaultTimeoutMs;
            try
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    SocialCloudHttpResponse resp = Execute(url, session, body, timeoutMs);
                    Enqueue(onMainThread, resp);
                });
            }
            catch (Exception e)
            {
                Enqueue(onMainThread, new SocialCloudHttpResponse { ErrorCode = "network", Error = "dispatch_failed:" + e.GetType().Name });
            }
        }

        void Enqueue(Action<SocialCloudHttpResponse> cb, SocialCloudHttpResponse resp)
        {
            if (cb == null) return;
            _main.Enqueue(delegate
            {
                try { cb(resp); }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialCloud] transport completion handler threw " + e.GetType().Name); }
            });
        }

        /// <summary>主线程调用：执行所有已完成请求的回调（完成后才排下一个）。</summary>
        public void DrainMainThread()
        {
            Action a;
            while (_main.TryDequeue(out a))
            {
                try { a(); }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialCloud] transport drain threw " + e.GetType().Name); }
            }
        }

        static void EnableTlsOnce()
        {
            if (Interlocked.CompareExchange(ref _tlsReady, 1, 0) != 0) return;
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
            catch (Exception) { /* 老运行时/平台不支持枚举时忽略；https 成败由实际请求给出 */ }
        }

        // ⚠️ 以下全部在后台线程运行：只许用 .NET 库，⛔ 不许碰 UnityEngine.*。
        static SocialCloudHttpResponse Execute(string url, string session, string body, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            int timedOut = 0;
            Timer guard = null;
            HttpWebRequest rq = null;
            try
            {
                EnableTlsOnce();
                rq = (HttpWebRequest)WebRequest.Create(url);
                rq.Method = "POST";
                rq.Timeout = timeoutMs;
                rq.ReadWriteTimeout = timeoutMs;
                rq.ContentType = "application/json; charset=utf-8";
                rq.Accept = "application/json";
                rq.UserAgent = "WarpforgeReplica/1.0";
                rq.AllowAutoRedirect = false;
                rq.KeepAlive = false;
                if (!string.IsNullOrEmpty(session)) rq.Headers["X-WF-Session"] = session;

                // 主控计时器：到点 Abort（DNS 卡住等 Timeout 覆盖不到的情况也能收口）。
                var captured = rq;
                guard = new Timer(delegate
                {
                    if (Interlocked.Exchange(ref timedOut, 1) == 0)
                    {
                        try { captured.Abort(); } catch (Exception) { }
                    }
                }, null, timeoutMs + TimerGraceMs, Timeout.Infinite);

                byte[] payload = Encoding.UTF8.GetBytes(body ?? "{}");
                rq.ContentLength = payload.Length;
                using (Stream rs = rq.GetRequestStream())
                {
                    rs.Write(payload, 0, payload.Length);
                    rs.Flush();
                }

                HttpWebResponse resp = null;
                try
                {
                    resp = (HttpWebResponse)rq.GetResponse();
                }
                catch (WebException we)
                {
                    resp = we.Response as HttpWebResponse;   // 4xx/5xx 也带响应体（错误信封）
                    if (resp == null) return TransportFailure(we, timeoutMs, sw, ref timedOut);
                    // 落到下面统一读状态与响应体
                }

                using (resp)
                {
                    int status = (int)resp.StatusCode;
                    string text = "";
                    try
                    {
                        using (Stream s = resp.GetResponseStream())
                        {
                            if (s != null) text = ReadLimited(s);
                        }
                    }
                    catch (Exception)
                    {
                        // 已拿到状态码但读体失败：仍返回状态（分类只看状态），响应体留空。
                    }
                    sw.Stop();
                    return new SocialCloudHttpResponse { Status = status, Body = text, ErrorCode = "", Error = "", ElapsedMs = sw.ElapsedMilliseconds };
                }
            }
            catch (Exception e)
            {
                sw.Stop();
                return TransportFailure(e, timeoutMs, sw, ref timedOut);
            }
            finally
            {
                if (guard != null) { try { guard.Dispose(); } catch (Exception) { } }
            }
        }

        static SocialCloudHttpResponse TransportFailure(Exception e, int timeoutMs, Stopwatch sw, ref int timedOut)
        {
            long elapsed = sw.ElapsedMilliseconds;
            bool timeout = Volatile.Read(ref timedOut) == 1 || elapsed >= timeoutMs;
            string kind = "";
            if (e is WebException)
            {
                var we = (WebException)e;
                if (we.Status == WebExceptionStatus.Timeout || we.Status == WebExceptionStatus.RequestCanceled) timeout = true;
                kind = "web:" + we.Status;
            }
            else if (e is IOException) kind = "io:" + e.GetType().Name;
            else kind = "ex:" + e.GetType().Name;

            if (timeout)
                return new SocialCloudHttpResponse { Status = 0, Body = "", ErrorCode = "timeout", Error = "timeout", ElapsedMs = elapsed };
            // 只保留类别 + 异常类型/状态名；不带 URL、令牌、请求体。
            return new SocialCloudHttpResponse { Status = 0, Body = "", ErrorCode = "network", Error = "network:" + kind, ElapsedMs = elapsed };
        }

        static string ReadLimited(Stream s)
        {
            // 用 StreamReader 按字符解码（不在字节块边界上截断多字节 UTF-8）；最多保留 MaxBodyChars 字符。
            var sb = new StringBuilder();
            using (var rd = new StreamReader(s, new UTF8Encoding(false), true, 4096, true))
            {
                var buf = new char[8192];
                int n;
                while ((n = rd.Read(buf, 0, buf.Length)) > 0)
                {
                    sb.Append(buf, 0, n);
                    if (sb.Length > MaxBodyChars) break;
                }
            }
            return sb.ToString();
        }
    }
}
