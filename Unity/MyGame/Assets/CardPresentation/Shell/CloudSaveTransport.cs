// CloudSaveTransport.cs — 会话 462 · D4 账号云存档传输层（GET/POST 标准库 HTTP；对假设只收 PUT 的实现保留 PUT 能力，后台线程 + 主线程回调）· 🔶 自己设计（服务器相关）
//
// 与 SocialCloudTransport（只支持 POST /__social）分开：云存档需要 GET（取 meta/包）与写入（带 baseRev 上传；实际服务端 POST op=put）。
// 口径：
//   · `X-WF-Session` 只进请求头；⛔ 永不进 URL query / 日志 / 请求体记录。日志只记方法类别、状态码、耗时、错误类别。
//   · URL 含路径令牌（SocialCloudConfig.BaseUrl）⇒ 本层从不记录完整 URL，错误只报异常类型/类别。
//   · 请求在 ThreadPool；完成回调回主线程由 DrainMainThread 排空（运行时由 AccountCloudSave 泵驱动；也可直接同步等待用于退出冲刷）。
//   · 自检可注入假实现 ICloudSaveTransport，绝不触网。
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace CardPresentation
{
    /// <summary>一次云存档 HTTP 请求（主线程构造后只读）。Method = "GET" / "PUT" / "POST"。</summary>
    public sealed class CloudSaveHttpRequest
    {
        public string Method = "GET";
        /// <summary>完整地址（含 BaseUrl 路径令牌，绝不打印）。</summary>
        public string Url = "";
        /// <summary>X-WF-Session 原文；空 = 不带。⛔ 不出日志/探针。</summary>
        public string Session = "";
        /// <summary>UTF-8 JSON 请求体；GET 时忽略。</summary>
        public string JsonBody = "";
        public int TimeoutMs = 15000;
    }

    public sealed class CloudSaveHttpResponse
    {
        /// <summary>HTTP 状态码；0 = 传输失败/超时（见 ErrorCode）。</summary>
        public int Status;
        public string Body = "";
        /// <summary>"" = 有 HTTP 响应；"timeout" / "network" / "invalid_request"。</summary>
        public string ErrorCode = "";
        /// <summary>只有类别与异常类型/状态名，不含 URL/令牌/请求体。</summary>
        public string Error = "";
        public long ElapsedMs;
    }

    public interface ICloudSaveTransport
    {
        void Send(CloudSaveHttpRequest request, Action<CloudSaveHttpResponse> onMainThread);
        /// <summary>主线程调用：排空后台完成队列。假传输可为空操作。</summary>
        void DrainMainThread();
    }

    /// <summary>生产传输：HttpWebRequest on ThreadPool + 主线程完成队列。</summary>
    public sealed class HttpCloudSaveTransport : ICloudSaveTransport
    {
        /// <summary>响应体最多读这么多字符（GET 包 base64 ≤ ~1.9M 字符 + meta 包装；4 MiB 足够且防异常大包）。</summary>
        public const int MaxBodyChars = 4 * 1024 * 1024;
        const int TimerGraceMs = 100;
        static int _tlsReady;
        readonly ConcurrentQueue<Action> _main = new ConcurrentQueue<Action>();

        public int PendingCompletions { get { return _main.Count; } }

        public void Send(CloudSaveHttpRequest request, Action<CloudSaveHttpResponse> onMainThread)
        {
            if (request == null || string.IsNullOrEmpty(request.Url) || string.IsNullOrEmpty(request.Method))
            {
                Enqueue(onMainThread, new CloudSaveHttpResponse { ErrorCode = "invalid_request", Error = "invalid_request" });
                return;
            }
            string method = request.Method.Trim().ToUpperInvariant();
            if (method != "GET" && method != "PUT" && method != "POST")
            {
                Enqueue(onMainThread, new CloudSaveHttpResponse { ErrorCode = "invalid_request", Error = "method_not_allowed" });
                return;
            }
            // 不可变拷贝，避免调用方随后改字段影响后台线程。
            string url = request.Url;
            string session = request.Session ?? "";
            string body = method == "GET" ? "" : (request.JsonBody ?? "{}");
            int timeoutMs = request.TimeoutMs > 0 ? request.TimeoutMs : 15000;
            try
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    CloudSaveHttpResponse resp = Execute(method, url, session, body, timeoutMs);
                    Enqueue(onMainThread, resp);
                });
            }
            catch (Exception e)
            {
                Enqueue(onMainThread, new CloudSaveHttpResponse { ErrorCode = "network", Error = "dispatch_failed:" + e.GetType().Name });
            }
        }

        void Enqueue(Action<CloudSaveHttpResponse> cb, CloudSaveHttpResponse resp)
        {
            if (cb == null) return;
            _main.Enqueue(delegate
            {
                try { cb(resp); }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[AccountCloudSave] transport completion handler threw " + e.GetType().Name); }
            });
        }

        public void DrainMainThread()
        {
            Action a;
            while (_main.TryDequeue(out a))
            {
                try { a(); }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[AccountCloudSave] transport drain threw " + e.GetType().Name); }
            }
        }

        static void EnableTlsOnce()
        {
            if (Interlocked.CompareExchange(ref _tlsReady, 1, 0) != 0) return;
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
            catch (Exception) { }
        }

        // ⚠️ 以下在后台线程运行：只许 .NET 标准库，⛔ 不碰 UnityEngine.*。
        static CloudSaveHttpResponse Execute(string method, string url, string session, string body, int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            int timedOut = 0;
            Timer guard = null;
            HttpWebRequest rq = null;
            try
            {
                EnableTlsOnce();
                rq = (HttpWebRequest)WebRequest.Create(url);
                rq.Method = method;
                rq.Timeout = timeoutMs;
                rq.ReadWriteTimeout = timeoutMs;
                rq.Accept = "application/json";
                rq.UserAgent = "WarpforgeReplica-D4/1.0";
                rq.AllowAutoRedirect = false;
                rq.KeepAlive = false;
                if (!string.IsNullOrEmpty(session)) rq.Headers["X-WF-Session"] = session;

                var captured = rq;
                guard = new Timer(delegate
                {
                    if (Interlocked.Exchange(ref timedOut, 1) == 0)
                    {
                        try { captured.Abort(); } catch (Exception) { }
                    }
                }, null, timeoutMs + TimerGraceMs, Timeout.Infinite);

                if (method != "GET")
                {
                    rq.ContentType = "application/json; charset=utf-8";
                    byte[] payload = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(body) ? "{}" : body);
                    rq.ContentLength = payload.Length;
                    using (Stream rs = rq.GetRequestStream())
                    {
                        rs.Write(payload, 0, payload.Length);
                        rs.Flush();
                    }
                }
                else
                {
                    rq.ContentLength = 0;
                }

                HttpWebResponse resp = null;
                try { resp = (HttpWebResponse)rq.GetResponse(); }
                catch (WebException we)
                {
                    resp = we.Response as HttpWebResponse;   // 404/409/401 等也带响应体
                    if (resp == null) return TransportFailure(we, timeoutMs, sw, ref timedOut);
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
                    catch (Exception) { /* 已有状态码但读体失败：保留状态，体为空 */ }
                    sw.Stop();
                    return new CloudSaveHttpResponse { Status = status, Body = text, ErrorCode = "", Error = "", ElapsedMs = sw.ElapsedMilliseconds };
                }
            }
            catch (Exception e)
            {
                return TransportFailure(e, timeoutMs, sw, ref timedOut);
            }
            finally
            {
                if (guard != null) { try { guard.Dispose(); } catch (Exception) { } }
            }
        }

        static CloudSaveHttpResponse TransportFailure(Exception e, int timeoutMs, Stopwatch sw, ref int timedOut)
        {
            sw.Stop();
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
            if (timeout) return new CloudSaveHttpResponse { Status = 0, Body = "", ErrorCode = "timeout", Error = "timeout", ElapsedMs = elapsed };
            return new CloudSaveHttpResponse { Status = 0, Body = "", ErrorCode = "network", Error = "network:" + kind, ElapsedMs = elapsed };
        }

        static string ReadLimited(Stream s)
        {
            var sb = new StringBuilder();
            using (var rd = new StreamReader(s, new UTF8Encoding(false), true, 4096, true))
            {
                char[] buf = new char[8192];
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
