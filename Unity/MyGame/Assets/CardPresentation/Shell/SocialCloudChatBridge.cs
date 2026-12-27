// SocialCloudChatBridge.cs — 会话453 · 自建云社交增强 · 聊天功能桥（Global 发送 / 历史轮询 / 翻译 / 举报；离线自动回退）
//
// 🔶 自己设计（非原版 · 服务器相关）：原版 Warpforge 的聊天 / 翻译 / 举报走官方 PlayFab / Photon（已关服）。
//    本文件把**既有的**聊天窗（ChatPanel / ChatSend / ChatMessageRow / SocialOfflineStore）接到我们自己的 `/__social`：
//      · Global 发送  `chat.send {opId,channel,text}`（opId 幂等键；异步受理，成功才入本地表；失败回退既有本地 TryPost 回显）
//      · Global 历史  `chat.history {channel,after,limit}`（主线程周期轮询；按 ServerId / opId / 己方回声对账去重后并入本地表）
//      · 翻译        `chat.translate {messageId?,text?,targetLang}`（服务端当前恒回 HTTP 200 ok:false unavailable；失败回 Normal + 既有离线提示）
//      · 举报        `moderation.report {messageId,reason}`（本地消息有 PlayerId 时退 `{reportedPid,reason}`；成功只记日志、失败沿用 OfflineReportNotice）
//    不是官方协议、不是官方行为；服务端实况以 `E:/warpforge/05_工具/server/social_v2.py` 与 `SOCIAL_V2_API.md` §7 为准。
//
// 口径：
//   · **云未启用 / 离线 / 降级**：`IsCloudOnline == false`。发送 / 翻译 / 举报三个入口都返回 false（调用方走逐字不变的旧本地路径）；
//     `Tick` 只做状态清理（无请求、无线程、无 UI、不碰 PlayerPrefs）。不登录、不自动重连、不改 SocialCloudRuntime 核心。
//   · **云在线（OnlineRegistered / OnlineCloudGuest）**：
//       - 只有 **Global** 频道走云；**Alliance 频道仍走既有本地离线写口**（联盟云频道留待后续联盟切片；本文件不订阅/不轮询 Alliance）。
//       - 发送被受理（返回 true）只表示「已异步派发」，**不立即** TryPost 假装已发出；收到服务端回执 `message.id` 才作为服务端消息并入本地表。
//         语义失败 / 超时 / 网络 / 401 / 畸形回包 / 看门狗超时 ⇒ 回退既有 `SocialOfflineStore.TryPost` 本机回显 + 离线风格提示（🔶 自拟文案，不声称送达）。
//       - 轮询只在聊天窗 Open 且云在线时进行（`Tick` 由 ChatPanel.Update 主线程每帧调用；间隔 2.5 s，首轮/追页立即）。
//         关窗（OnDisable → OnPanelClosed）/ 离线 / 降级即停；在途回包按世代号作废。**不新建 GameObject / 不新建线程**。
//       - 历史游标从本地 Global 消息里已有的最大 `ServerId` 起步（新档 = 0，向最新翻页追平，每页 100 条 = 服务端上限）；
//         已落盘的服务端消息重开不重复拉取/不重复追加。收到新消息按 `id` 升序追加（本地离线消息保持原位置）。
//       - 翻译的云端在途条目在 `ChatMessageRow.PendingTranslation` 里标 `Cloud=true`：本地 450 ms 计时器**跳过**它们，
//         由本桥的回包 / 看门狗 / 离线收口；只有服务端明确回 `translatedText` 才进 `Translated`，否则一律回 `Normal` + 既有 OfflineTranslateNotice。
//       - 举报不再「仅离线提示」：云在线时真实发 `moderation.report`；`ok:true` 只记日志（同原版无可见状态变化），失败才用既有 OfflineReportNotice。
//       - Block / Add as a friend / Challenge / Profile 等其它选项不变（Block 仍只落本地）。
//   · 🔶 模糊超时的幂等：每次 `chat.send` 生成唯一 opId（`wfchat-<GUID N>`）并保留在发送记录 / 回退行的 `ClientOpId` 上。
//     SocialCloudRuntime 在传输超时/网络失败后会进入 DegradedOffline 并拒绝后续 Post（核心不许改）⇒ 本桥无法在同一在线态用同 opId 自动重发；
//     改为：不确定失败的回退行保留 `ClientOpId`，后续 `chat.history` 里出现同文本的己方回声（时间窗内）时**就地升级为服务端消息**（补 ServerId/senderPid），
//     迟到回执同理；重复回执（同 id / 同 opId）只更新一次、绝不重复追加。没有「已送达」证据前只显示为本机回退回显 + 明确提示。
//   · 日志只写 op / opId / 消息 id / code / HTTP / 计数；⛔ 不写令牌、不写正文全文。
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版 · 服务器相关）：聊天窗 ⇄ 自建云 `/__social` 的功能桥（全部主线程；静态状态跨窗实例存活，按账号 pid 重置游标）。</summary>
    public static class SocialCloudChatBridge
    {
        public const string LogPrefix = "[Chat][SocialCloud] ";

        // ---- 🔶 自定参数（服务器相关）----
        /// <summary>在线轮询 `chat.history` 间隔（毫秒）。2.5 s，主线程由 ChatPanel.Update 驱动。</summary>
        public const int PollIntervalMs = 2500;
        /// <summary>服务端 `chat.history` 单页上限 = 100（social_v2.py MAX_HISTORY_LIMIT）。</summary>
        public const int HistoryPageLimit = 100;
        /// <summary>语义失败但会话仍在线时的轮询退避上限（毫秒）。</summary>
        public const int MaxPollBackoffMs = 30000;
        /// <summary>三个云端在途动作的看门狗（毫秒）。&gt; SocialCloudRuntime 最大传输超时 30000+100 grace ⇒ 正常超时先由 runtime 回调报 timeout，本看门狗只兜「回调永远不来」。</summary>
        public const int SendWatchdogMs = 32000;
        public const int TranslateWatchdogMs = 32000;
        public const int ReportWatchdogMs = 32000;
        /// <summary>模糊失败的回退回显与历史里的己方回声做对账的时间窗（毫秒）。</summary>
        public const long ReconcileWindowMs = 15L * 60L * 1000L;
        /// <summary>已收口发送记录在内存里的保留时长（毫秒；只为迟到回执/重复回执去重）。</summary>
        public const long OutboxRetentionMs = 30L * 60L * 1000L;

        /// <summary>🔶 自己设计（非原版文案）：云端发送失败/未确认、回退本机回显时的明确边界提示（⛔ 不声称已送达云端）。</summary>
        public const string OfflineSendFallbackNotice = "离线边界：消息未送达云端，仅在本机回显。";
        /// <summary>🔶 自己设计（服务器相关）：`moderation.report.reason` 必填（1..500 字符）；原版聊天 UI 没有原因输入框（只发分析事件），这里给一个固定可读原因。</summary>
        public const string ReportReason = "Reported by user from chat.";

        // ============================================================ 线协议 DTO（JsonUtility；字段名逐字 = social_v2.py 实际回包）
        // 实际回包（social_v2.py `_public_message`）：message = {id,channel,senderPid,senderName,text,ts,tsIso[,allianceId]}（ts = epoch 毫秒）。
        // 额外容忍 tsMs（若未来/文档口径给毫秒别名）与 tsIso 解析；JSON 里不存在的字段 JsonUtility 留默认值。
        [Serializable]
        public class ChatWireMessage
        {
            public long id;
            public string channel;
            public string senderPid;
            public string senderName;
            public string text;
            public long ts;
            public long tsMs;
            public string tsIso;
            public string allianceId;
        }

        [Serializable]
        public class ChatSendResponse
        {
            public bool ok;
            public string code;
            public string error;
            public ChatWireMessage message;
            public long id;
            public long rev;
            public bool idempotentReplay;
        }

        [Serializable]
        public class ChatHistoryResponse
        {
            public bool ok;
            public string code;
            public string error;
            public string channel;
            public ChatWireMessage[] messages;
            public long nextCursor;
            public long cursor;        // 别名容忍：实际 social_v2.py 回 nextCursor；若回包只给 cursor 也认（两者都没有时仍由本页真实消息 id 推游标）
            public long latestId;
            public bool hasMore;
            public int limit;
            public long rev;
            // 文档提到 serverTime?（实际 social_v2.py 的 history 回包没有；留着只为解析时忽略/诊断）
            public long serverTime;
            public long serverTimeMs;
        }

        [Serializable]
        public class ChatTranslateResponse
        {
            public bool ok;
            public string code;
            public string error;
            public string translatedText;
            public string targetLang;
        }

        /// <summary>`chat.translate {text,targetLang}`（本地消息没有服务端 id 时省略 messageId；server 当前不看内容）。</summary>
        [Serializable]
        public class ChatTranslateTextRequest
        {
            public string text;
            public string targetLang;
        }

        [Serializable]
        public class ModerationReportResponse
        {
            public bool ok;
            public string code;
            public string error;
            public string reportId;
            public long rev;
        }

        // ============================================================ 内部状态（主线程）
        /// <summary>一次云端 `chat.send` 的发送记录（opId 幂等键 → 回执/回退/对账）。</summary>
        sealed class OutgoingSend
        {
            public string OpId;
            public string OwnerPid;                        // 发送时的云端账号 pid（切号后旧记录不参与新账号的己方回声对账）
            public string Channel;
            public string RawText;
            public string NormText;
            public long CreatedAtMs;
            public long DeadlineMs;
            public SocialData.ChatMessage EchoTemplate;   // ChatSend 已建好的本机回显模板（失败回退用；未回退前不进表）
            public SocialData.ChatMessage LocalMessage;   // 回退回显行（ServerId=0）或回执并入后的服务端行
            public bool Acked;
            public bool FallbackDone;
            public bool Counted;
            public int AcksSeen;
            public int FallbacksSeen;
        }

        /// <summary>云端在途翻译（与 ChatMessageRow._translating 里 Cloud=true 的条目用 RequestId 一一对应）。</summary>
        sealed class CloudTranslatePending
        {
            public string RequestId;
            public long DeadlineMs;
            public bool Done;
        }

        sealed class PendingReport
        {
            public long Id;
            public long DeadlineMs;
            public string Target;
            public bool Done;
        }

        static readonly List<OutgoingSend> _outbox = new List<OutgoingSend>();
        static readonly List<CloudTranslatePending> _cloudTrans = new List<CloudTranslatePending>();
        static readonly List<PendingReport> _reports = new List<PendingReport>();

        static string _sessionPid;
        static long _cursor;
        static long _nextPollAtMs;
        static bool _pollingActive;
        static bool _historyInFlight;
        static int _pollGeneration;
        static int _pollFailures;
        static long _latestKnownId;
        static long _cloudTransSeq;
        static long _reportSeq;

        // ---- 自检/诊断只读计数（生产不依赖）----
        public static int HistoryRequestCount { get; private set; }
        public static int HistoryPageCount { get; private set; }
        public static int HistoryImportedCount { get; private set; }
        public static int HistoryReconciledCount { get; private set; }
        public static int SendDispatchCount { get; private set; }
        public static int SendAckCount { get; private set; }
        public static int SendFallbackCount { get; private set; }
        public static int TranslateRequestCount { get; private set; }
        public static int TranslateFailCount { get; private set; }
        public static int TranslateSuccessCount { get; private set; }
        public static int ReportDispatchCount { get; private set; }
        public static int ReportOkCount { get; private set; }
        public static int ReportFailCount { get; private set; }

        public static bool PollingActive { get { return _pollingActive; } }
        public static bool HistoryInFlight { get { return _historyInFlight; } }
        public static long HistoryCursor { get { return _cursor; } }
        public static int PendingSendCount { get { int n = 0; for (int i = 0; i < _outbox.Count; i++) if (_outbox[i] != null && !_outbox[i].Acked && !_outbox[i].FallbackDone) n++; return n; } }
        public static int PendingCloudTranslationCount { get { int n = 0; for (int i = 0; i < _cloudTrans.Count; i++) if (_cloudTrans[i] != null && !_cloudTrans[i].Done) n++; return n; } }
        public static int PendingReportCount { get { int n = 0; for (int i = 0; i < _reports.Count; i++) if (_reports[i] != null && !_reports[i].Done) n++; return n; } }
        public static int OutboxCount { get { return _outbox.Count; } }

        // ============================================================ 在线判定 / 时间 / 文本

        /// <summary>此刻是否「自建云在线」（仅 OnlineRegistered / OnlineCloudGuest）。默认关 / 离线 / 降级 / 待审批 / 连接中一律 false。</summary>
        public static bool IsCloudOnline
        {
            get
            {
                try
                {
                    if (!SocialCloudRuntime.Enabled) return false;
                    var m = SocialCloudRuntime.Mode;
                    return m == SocialCloudMode.OnlineRegistered || m == SocialCloudMode.OnlineCloudGuest;
                }
                catch (Exception) { return false; }
            }
        }

        static long WallMs()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        static string OwnPid()
        {
            try
            {
                var st = SocialCloudRuntime.Status;
                return st != null && st.IsCloudOnline ? (st.Pid ?? "") : "";
            }
            catch (Exception) { return ""; }
        }

        static string NormText(string s)
        {
            return (s ?? "").Trim();
        }

        static string TargetLanguageCode()
        {
            // 🔶 自己设计（非原版）：翻译目标语言 = 当前界面语言（Loc.Current）的短码，映射同 Lang13Codes（en/es/fr/de/pt/ru/it/ko/ja/cs/pl/zh）。
            // 服务端目前恒回 unavailable（不看 targetLang）；将来接供应商时按此码请求。
            try
            {
                switch (Loc.Current)
                {
                    case AvailableLanguages.English: return "en";
                    case AvailableLanguages.Spanish: return "es";
                    case AvailableLanguages.French: return "fr";
                    case AvailableLanguages.German: return "de";
                    case AvailableLanguages.Portuguese: return "pt";
                    case AvailableLanguages.Russian: return "ru";
                    case AvailableLanguages.Italian: return "it";
                    case AvailableLanguages.Korean: return "ko";
                    case AvailableLanguages.Japanese: return "ja";
                    case AvailableLanguages.Czech: return "cs";
                    case AvailableLanguages.Polish: return "pl";
                    case AvailableLanguages.Chinese: return "zh";
                    case AvailableLanguages.Turkish: return "tr";
                    default: return "en";
                }
            }
            catch (Exception) { return "en"; }
        }

        static long WireTimestamp(ChatWireMessage w, long fallbackNow)
        {
            long ts = 0;
            if (w != null)
            {
                if (w.ts > 0) ts = w.ts;
                else if (w.tsMs > 0) ts = w.tsMs;
                if (ts <= 0 && !string.IsNullOrEmpty(w.tsIso))
                {
                    DateTimeOffset dto;
                    if (DateTimeOffset.TryParse(w.tsIso, CultureInfo.InvariantCulture,
                            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dto))
                        ts = dto.ToUnixTimeMilliseconds();
                }
            }
            if (ts <= 0) ts = fallbackNow > 0 ? fallbackNow : WallMs();
            return ts;
        }

        // ============================================================ Tick：主线程泵（ChatPanel.Update 每帧调）

        /// <summary>聊天窗开车时每帧调用（主线程）。云不在线 / 窗未开：只做状态清理与看门狗，不发任何请求。</summary>
        public static void Tick(ChatPanel win)
        {
            long now = WallMs();
            bool online = IsCloudOnline;
            if (!online)
            {
                if (_pollingActive || _historyInFlight) StopPolling(now, "cloud_not_online");
                FailCloudTranslations("cloud_not_online");
                TickWatchdogs(now);
                return;
            }

            TickWatchdogs(now);

            string pid = OwnPid();
            if (!string.Equals(_sessionPid, pid, StringComparison.Ordinal) || _sessionPid == null)
            {
                StartSession(pid, now);
            }

            bool open = false;
            try { open = win != null && win.CurrentState == WindowState.Open; } catch (Exception) { open = false; }
            if (!open)
            {
                if (_pollingActive || _historyInFlight) StopPolling(now, "panel_not_open");
                return;
            }

            if (!_pollingActive)
            {
                _pollingActive = true;
                _pollGeneration++;
                _nextPollAtMs = now;
                _pollFailures = 0;
                Debug.Log(LogPrefix + "chat.history 轮询开始（Global，每 " + PollIntervalMs + "ms，cursor=" + _cursor + "）");
            }
            if (_historyInFlight) return;
            if (now < _nextPollAtMs) return;
            SendHistoryPage(now);
        }

        static void StartSession(string pid, long now)
        {
            _pollGeneration++;
            _pollingActive = false;
            _historyInFlight = false;
            _pollFailures = 0;
            _sessionPid = pid ?? "";
            _cursor = MaxLocalGlobalServerId();
            _latestKnownId = _cursor;
            _nextPollAtMs = now;
        }

        static void StopPolling(long now, string reason)
        {
            if (_pollingActive || _historyInFlight)
                Debug.Log(LogPrefix + "chat.history 轮询停止（" + reason + "，cursor=" + _cursor + "）");
            _pollingActive = false;
            _historyInFlight = false;
            _pollGeneration++;
            _nextPollAtMs = now;
        }

        /// <summary>聊天窗关闭/销毁（ChatPanel.OnDisable）：停轮询、丢弃在途历史回包（按世代号）、忘掉已由 RecoverPendingTranslations 复原的翻译请求。发送在途回执仍会被处理（并入本地表不依赖窗口存活）。</summary>
        public static void OnPanelClosed(ChatPanel win)
        {
            try
            {
                if (win != null && !ReferenceEquals(win, ChatPanel.LastOpened)) return;   // 旧实例的 OnDisable 不影响当前窗
                long now = WallMs();
                if (_pollingActive || _historyInFlight) StopPolling(now, "panel_closed");
                ForgetPendingTranslations();
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "OnPanelClosed 异常：" + e.GetType().Name); }
        }

        /// <summary>与 ChatMessageRow.RecoverPendingTranslations / ResetTranslationStateForTest 同步：忘掉云端在途翻译记录（迟到回调因找不到在途条目而静默忽略，不改消息、不弹提示）。</summary>
        public static void ForgetPendingTranslations()
        {
            for (int i = 0; i < _cloudTrans.Count; i++) if (_cloudTrans[i] != null) _cloudTrans[i].Done = true;
            _cloudTrans.Clear();
        }

        static long MaxLocalGlobalServerId()
        {
            long max = 0;
            try
            {
                SocialOfflineStore.EnsureLoaded();
                var all = SocialData.ChatMessages;
                for (int i = 0; i < all.Count; i++)
                {
                    var m = all[i];
                    if (m != null && m.Channel == SocialCloudChannels.Global && m.ServerId > max) max = m.ServerId;
                }
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "读取本地 Global 游标失败：" + e.GetType().Name); }
            return max;
        }

        // ============================================================ 历史轮询 chat.history

        static void SendHistoryPage(long now)
        {
            int gen = _pollGeneration;
            long after = _cursor;
            var req = new ChatHistoryRequest
            {
                channel = SocialCloudChannels.Global,
                after = after,
                limit = HistoryPageLimit,
            };
            string json;
            try { json = JsonUtility.ToJson(req); }
            catch (Exception e) { ScheduleHistoryRetry(WallMs(), "serialize:" + e.GetType().Name); return; }

            _historyInFlight = true;
            HistoryRequestCount++;
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.ChatHistory, json, delegate(SocialCloudResult r) { HandleHistoryResult(gen, after, r); });
            }
            catch (Exception e)
            {
                if (gen == _pollGeneration && _historyInFlight)
                {
                    _historyInFlight = false;
                    if (IsCloudOnline) ScheduleHistoryRetry(WallMs(), "dispatch_exception:" + e.GetType().Name);
                    else StopPolling(WallMs(), "history_dispatch_exception_offline");
                }
            }
        }

        static void ScheduleHistoryRetry(long now, string why)
        {
            _pollFailures++;
            long delay = PollIntervalMs;
            for (int i = 1; i < _pollFailures && delay < MaxPollBackoffMs; i++) delay *= 2;
            if (delay > MaxPollBackoffMs) delay = MaxPollBackoffMs;
            _nextPollAtMs = now + delay;
            Debug.LogWarning(LogPrefix + "chat.history 未成功（" + why + "）⇒ 会话仍在线则 " + delay + "ms 后重试；本地聊天表保持不动");
        }

        static void HandleHistoryResult(int gen, long after, SocialCloudResult r)
        {
            if (gen != _pollGeneration) return;          // 已关窗/停轮询/换账号：在途回包作废
            _historyInFlight = false;
            long now = WallMs();

            if (r == null || !r.Success)
            {
                string code = r != null ? (r.Code ?? "") : "null";
                int http = r != null ? r.HttpStatus : 0;
                if (r == null || !IsCloudOnline) { StopPolling(now, "history_failed:" + code + " http=" + http); return; }
                ScheduleHistoryRetry(now, "code=" + code + " http=" + http);
                return;
            }

            ChatHistoryResponse resp = null;
            try { resp = JsonUtility.FromJson<ChatHistoryResponse>(r.ResponseJson ?? ""); }
            catch (Exception e) { resp = null; Debug.LogWarning(LogPrefix + "chat.history 回包解析异常：" + e.GetType().Name); }
            if (resp == null || !resp.ok || resp.messages == null)
            {
                if (IsCloudOnline) ScheduleHistoryRetry(now, "malformed response（缺 ok/messages）");
                else StopPolling(now, "history_malformed_offline");
                return;
            }

            // 用本次回包所属会话的 pid（Runtime 在心跳失败降级后仍保留 Pid）；极少数情况下 Mode 已降级但这条在途历史回包成功，仍按正确身份判己方回声。
            string ownPid = r.Pid ?? "";
            if (string.IsNullOrEmpty(ownPid)) ownPid = OwnPid();
            var fresh = new List<SocialData.ChatMessage>();
            bool reconciled = false;
            int skippedExisting = 0, matchedOwn = 0, invalid = 0;
            long pageMax = _cursor;

            for (int i = 0; i < resp.messages.Length; i++)
            {
                var wire = resp.messages[i];
                if (wire == null || wire.id <= 0) { invalid++; continue; }
                string ch = string.IsNullOrEmpty(wire.channel) ? SocialCloudChannels.Global : wire.channel;
                if (!string.Equals(ch, SocialCloudChannels.Global, StringComparison.Ordinal)) { invalid++; continue; }
                if (wire.id > pageMax) pageMax = wire.id;

                // ① 主键去重：服务端 id 已在本地表（落盘保留 / 上一页 / 回执已到）⇒ 跳过
                if (FindLocalByServerId(wire.id) != null) { skippedExisting++; continue; }

                long ts = WireTimestamp(wire, now);
                string wireText = wire.text ?? "";
                bool mine = !string.IsNullOrEmpty(ownPid) && string.Equals(wire.senderPid ?? "", ownPid, StringComparison.Ordinal);

                if (mine)
                {
                    // ② 己方回声：先尝试与本地回退回显 / 在途发送对账（就地升级，不重复追加）
                    if (TryReconcileOwnEcho(wire, wireText, ts, ownPid))
                    {
                        reconciled = true;
                        matchedOwn++;
                        continue;
                    }
                    // ③ 没有本地待对账行：若是本会话在途/已回退但本地未能回显的发送，认领回执并计数；否则是别的设备/上次会话的己方消息
                    var rec = FindOutboxForOwnEcho(wireText, ts, ownPid);
                    var ownMsg = BuildFromWire(wire, true, rec != null ? rec.OpId : null, ts, rec);
                    fresh.Add(ownMsg);
                    if (rec != null)
                    {
                        rec.Acked = true;
                        rec.LocalMessage = ownMsg;
                        if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
                        matchedOwn++;
                    }
                    continue;
                }

                fresh.Add(BuildFromWire(wire, false, null, ts, null));
            }

            // 游标：只用本页真实 id / nextCursor（latestId 是「全频道当前最大」——hasMore 时用它会把中间页跳掉，⛔ 不用作 after）
            long next = _cursor;
            long respCursor = resp.nextCursor > 0 ? resp.nextCursor : resp.cursor;
            if (respCursor > next) next = respCursor;
            if (pageMax > next) next = pageMax;
            if (next > _latestKnownId) _latestKnownId = next;
            bool progress = next > _cursor;
            _cursor = next;

            int added = 0;
            try { added = SocialOfflineStore.ImportCloudChat(SocialCloudChannels.Global, fresh, reconciled); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "并入本地聊天表异常：" + e.GetType().Name); }
            HistoryPageCount++;
            HistoryImportedCount += added;
            if (reconciled) HistoryReconciledCount++;
            _pollFailures = 0;

            bool more = resp.hasMore && progress && resp.messages.Length > 0;
            _nextPollAtMs = more ? now : now + PollIntervalMs;

            if (fresh.Count > 0 || skippedExisting > 0 || reconciled)
                Debug.Log(LogPrefix + "chat.history after=" + after + " got=" + resp.messages.Length + " added=" + added + " reconciled=" + (reconciled ? 1 : 0)
                          + " existing=" + skippedExisting + " own=" + matchedOwn + " invalid=" + invalid + " cursor=" + _cursor + " hasMore=" + (resp.hasMore ? "1" : "0") + (more ? "（继续追页）" : ""));

            if (resp.hasMore && !more && IsCloudOnline)
                ScheduleHistoryRetry(now, "hasMore=true 但游标无进展（nextCursor=" + resp.nextCursor + "）");

            // 回包到达时若会话已因心跳失败/401 离线或降级 ⇒ 本轮数据已并入/去重，但立刻停轮询（不再发下一页）。
            if (!IsCloudOnline) StopPolling(now, "history_after_offline");
        }

        static bool IsInLocalTable(SocialData.ChatMessage msg)
        {
            if (msg == null) return false;
            return SocialData.ChatMessages.Contains(msg);
        }

        static SocialData.ChatMessage FindLocalByServerId(long serverId)
        {
            if (serverId <= 0) return null;
            var all = SocialData.ChatMessages;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m != null && m.ServerId == serverId) return m;
            }
            return null;
        }

        static SocialData.ChatMessage FindLocalByOpId(string opId)
        {
            if (string.IsNullOrEmpty(opId)) return null;
            var all = SocialData.ChatMessages;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m != null && string.Equals(m.ClientOpId, opId, StringComparison.Ordinal)) return m;
            }
            return null;
        }

        static OutgoingSend FindOutboxByOpId(string opId)
        {
            if (string.IsNullOrEmpty(opId)) return null;
            for (int i = 0; i < _outbox.Count; i++)
            {
                var rec = _outbox[i];
                if (rec != null && string.Equals(rec.OpId, opId, StringComparison.Ordinal)) return rec;
            }
            return null;
        }

        /// <summary>找一条「本地回退回显 / 回执尚未认领」的己方发送记录（用于历史回声先于回执到达时认领）。</summary>
        static OutgoingSend FindOutboxForOwnEcho(string wireText, long serverTs, string ownPid)
        {
            string norm = NormText(wireText);
            for (int i = 0; i < _outbox.Count; i++)
            {
                var rec = _outbox[i];
                if (rec == null || rec.Acked) continue;
                if (!string.Equals(rec.OwnerPid, ownPid, StringComparison.Ordinal)) continue;   // 只认当前账号自己的发送记录
                if (!string.Equals(rec.Channel, SocialCloudChannels.Global, StringComparison.Ordinal)) continue;
                if (!string.Equals(rec.NormText, norm, StringComparison.Ordinal)) continue;
                if (rec.LocalMessage != null) continue;            // 有本地回显行的走 TryReconcileOwnEcho（就地升级）
                if (Math.Abs(rec.CreatedAtMs - serverTs) > ReconcileWindowMs) continue;
                return rec;
            }
            return null;
        }

        /// <summary>己方历史回声与本地回退回显对账：命中则把该本地行就地升级成服务端消息（补 ServerId/senderPid/senderName/服务端文本与时间），返回 true；不追加新行。</summary>
        static bool TryReconcileOwnEcho(ChatWireMessage wire, string wireText, long serverTs, string ownPid)
        {
            string norm = NormText(wireText);

            // (a) 本进程里的发送记录：回退回显行仍 ServerId=0 且在表里
            OutgoingSend hit = null;
            for (int i = 0; i < _outbox.Count; i++)
            {
                var rec = _outbox[i];
                if (rec == null || rec.Acked) continue;
                if (!string.Equals(rec.OwnerPid, ownPid, StringComparison.Ordinal)) continue;   // 只认当前账号自己的发送记录
                if (!string.Equals(rec.Channel, SocialCloudChannels.Global, StringComparison.Ordinal)) continue;
                if (!string.Equals(rec.NormText, norm, StringComparison.Ordinal)) continue;
                var loc = rec.LocalMessage;
                if (loc == null || loc.ServerId != 0 || !loc.Mine) continue;
                if (Math.Abs(loc.TimestampMs - serverTs) > ReconcileWindowMs) continue;
                if (!IsInLocalTable(loc)) continue;
                hit = rec;
                break;
            }
            if (hit != null)
            {
                var loc = hit.LocalMessage;
                ApplyServerFields(loc, wire, serverTs, hit.OpId);
                hit.Acked = true;
                hit.LocalMessage = loc;
                if (!hit.Counted) { hit.Counted = true; ChatSend.NoteCloudSendLanded(hit.RawText); }
                Debug.Log(LogPrefix + "己方历史回声对账：本地回退回显升级为服务端消息 id=" + wire.id + " opId=" + hit.OpId + "（不追加新行）");
                return true;
            }

            // (b) 已落盘的回退行（上次进程的不确定失败；ClientOpId 非空、ServerId=0、在时间窗内且文本一致）
            var all = SocialData.ChatMessages;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m == null || !m.Mine || m.ServerId != 0) continue;
                if (!string.Equals(m.Channel, SocialCloudChannels.Global, StringComparison.Ordinal)) continue;
                if (string.IsNullOrEmpty(m.ClientOpId)) continue;
                if (!string.Equals(NormText(m.Text), norm, StringComparison.Ordinal)) continue;
                if (Math.Abs(m.TimestampMs - serverTs) > ReconcileWindowMs) continue;

                string opId = m.ClientOpId;
                ApplyServerFields(m, wire, serverTs, opId);
                var rec = FindOutboxByOpId(opId);
                if (rec != null)
                {
                    rec.Acked = true;
                    rec.LocalMessage = m;
                    if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
                }
                Debug.Log(LogPrefix + "己方历史回声对账：已落盘的回退回显升级为服务端消息 id=" + wire.id + " opId=" + opId + "（不追加新行）");
                return true;
            }
            return false;
        }

        static SocialData.ChatMessage BuildFromWire(ChatWireMessage wire, bool mine, string opId, long serverTs, OutgoingSend rec)
        {
            string text = wire != null ? (wire.text ?? "") : "";
            string sender = wire != null ? (wire.senderName ?? "") : "";
            string pid = wire != null ? (wire.senderPid ?? "") : "";
            if (mine)
            {
                if (string.IsNullOrEmpty(text) && rec != null) text = rec.RawText ?? "";
                if (string.IsNullOrEmpty(sender)) sender = rec != null && rec.EchoTemplate != null ? (rec.EchoTemplate.Sender ?? "") : (ProfileData.PlayerName ?? "");
                if (string.IsNullOrEmpty(pid)) pid = OwnPid();
            }
            return new SocialData.ChatMessage
            {
                Type = SocialData.ChatMessage.TypeMessage,
                Channel = SocialCloudChannels.Global,
                Sender = sender,
                PlayerId = pid,
                Text = text,
                TimestampMs = serverTs,
                Time = "",
                LocData = null,
                TargetPlayer = null,
                TranslationStatus = 0,
                Mine = mine,
                AvatarArt = mine ? ProfileData.AvatarArt : null,
                Height = 0f,
                TranslatedText = null,
                ServerId = wire != null ? wire.id : 0,
                ClientOpId = opId,
            };
        }

        static void ApplyServerFields(SocialData.ChatMessage local, ChatWireMessage wire, long serverTs, string opId)
        {
            if (local == null || wire == null) return;
            local.Type = SocialData.ChatMessage.TypeMessage;
            local.Channel = SocialCloudChannels.Global;
            local.Sender = string.IsNullOrEmpty(wire.senderName) ? (local.Sender ?? "") : wire.senderName;
            local.PlayerId = string.IsNullOrEmpty(wire.senderPid) ? (string.IsNullOrEmpty(local.PlayerId) ? OwnPid() : local.PlayerId) : wire.senderPid;
            local.Text = wire.text ?? local.Text ?? "";
            local.TimestampMs = serverTs > 0 ? serverTs : local.TimestampMs;
            local.Time = "";
            local.Mine = true;
            local.ServerId = wire.id;
            if (!string.IsNullOrEmpty(opId)) local.ClientOpId = opId;
            if (string.IsNullOrEmpty(local.AvatarArt)) local.AvatarArt = ProfileData.AvatarArt;
        }

        // ============================================================ Global 发送 chat.send

        /// <summary>ChatSend.Send 的云端分叉：仅云在线 + Global + 非空模板时受理（异步）。返回 true = 已交给本桥（回执/失败回退由本桥收口）；
        /// false = 不归云端（离线/降级/未启用 / Alliance / 参数不全）⇒ 调用方继续既有本地 TryPost 路径，逐字不变。</summary>
        public static bool TryBeginSend(ChatPanel win, string channel, string text, SocialData.ChatMessage localTemplate)
        {
            if (win == null || localTemplate == null) return false;
            if (!string.Equals(channel, SocialCloudChannels.Global, StringComparison.Ordinal)) return false;   // 🔶 Alliance 仍本地
            // 与既有本地写口同一道长度闸（ChatSend.CharLimit = 200）：超长由 ChatSend 原路径 TryPost 拒收 too_long、返回 false、保留输入，
            // 不在云端「先受理再被服务端 400」⇒ 云在线时超长发送的同步语义与离线一致。
            if (!string.IsNullOrEmpty(text) && text.Length > ChatSend.CharLimit) return false;
            bool online;
            try { online = IsCloudOnline; } catch (Exception) { online = false; }
            if (!online) return false;

            long now = WallMs();
            var rec = new OutgoingSend
            {
                OpId = "wfchat-" + Guid.NewGuid().ToString("N"),   // 1..80 可打印字符；每条消息唯一
                OwnerPid = OwnPid(),
                Channel = SocialCloudChannels.Global,
                RawText = text ?? "",
                NormText = NormText(text),
                CreatedAtMs = now,
                DeadlineMs = now + SendWatchdogMs,
                EchoTemplate = localTemplate,
            };
            if (rec.OpId.Length > 80) rec.OpId = rec.OpId.Substring(0, 80);
            _outbox.Add(rec);
            SendDispatchCount++;
            ChatSend.NoteCloudSendAccepted(rec.RawText);

            string json;
            try
            {
                json = JsonUtility.ToJson(new ChatSendRequest { opId = rec.OpId, channel = rec.Channel, text = rec.RawText });
            }
            catch (Exception e)
            {
                FallbackSend(rec, "serialize_exception:" + e.GetType().Name, 0, true);
                return true;
            }

            Debug.Log(LogPrefix + "chat.send → opId=" + rec.OpId + " channel=Global len=" + rec.RawText.Length + "（异步受理；回执前不写本地表）");
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.ChatSend, json, delegate(SocialCloudResult r) { HandleSendResult(rec, r); });
            }
            catch (Exception e)
            {
                // 派发异常：是否已到服务器未知 ⇒ 按不确定失败回退（opId 留在回退行上供历史对账）
                FallbackSend(rec, "dispatch_exception:" + e.GetType().Name, 0, true);
            }
            return true;
        }

        static void HandleSendResult(OutgoingSend rec, SocialCloudResult r)
        {
            if (rec == null) return;
            long now = WallMs();

            if (r != null && r.Success)
            {
                ChatSendResponse resp = null;
                try { resp = JsonUtility.FromJson<ChatSendResponse>(r.ResponseJson ?? ""); }
                catch (Exception) { resp = null; }
                var wire = resp != null ? resp.message : null;
                if (wire != null && wire.id <= 0 && resp.id > 0) wire.id = resp.id;
                if (wire == null || wire.id <= 0)
                {
                    // 2xx ok:true 但载荷畸形：服务器可能已入库 ⇒ 不确定失败回退（保留 opId 供历史对账），绝不声称成功
                    FallbackSend(rec, "malformed_response(ok without message.id)", r.HttpStatus, true);
                    return;
                }
                ApplySendAck(rec, wire, resp != null && resp.idempotentReplay);
                return;
            }

            string code = r != null ? (r.Code ?? "") : "null";
            int http = r != null ? r.HttpStatus : 0;
            if (rec.Acked)
            {
                Debug.LogWarning(LogPrefix + "chat.send 迟到失败（已入库，忽略）opId=" + rec.OpId + " code=" + code + " http=" + http);
                return;
            }
            bool ambiguous = IsAmbiguousFailure(r);
            FallbackSend(rec, "code=" + code + " http=" + http, http, ambiguous);
        }

        static bool IsAmbiguousFailure(SocialCloudResult r)
        {
            if (r == null) return true;
            if (r.HttpStatus >= 500) return true;
            string c = (r.Code ?? "").Trim().ToLowerInvariant();
            switch (c)
            {
                case SocialCloudCodes.Timeout:
                case SocialCloudCodes.Network:
                case SocialCloudCodes.Cancelled:
                case SocialCloudCodes.MalformedResponse:
                case SocialCloudCodes.ServerError:
                case SocialCloudCodes.InternalError:
                case "storage_error":
                    return true;
            }
            return false;   // disabled / not_authenticated / degraded_offline / busy / invalid_argument / 4xx 语义拒绝等：确定未入库
        }

        static void ApplySendAck(OutgoingSend rec, ChatWireMessage wire, bool idempotentReplay)
        {
            long now = WallMs();
            rec.AcksSeen++;
            if (rec.Acked)
            {
                // 重复回执（同 opId 幂等重放 / 传输层重复投递）：绝不重复追加
                Debug.Log(LogPrefix + "chat.send 重复回执已忽略 opId=" + rec.OpId + " id=" + wire.id + " replay=" + (idempotentReplay ? "1" : "0"));
                return;
            }

            long ts = WireTimestamp(wire, now);
            if (wire.channel != null && wire.channel.Length > 0 && !string.Equals(wire.channel, SocialCloudChannels.Global, StringComparison.Ordinal))
            {
                // 请求的是 Global，服务端却回别的频道：不认（按不确定失败回退；历史只并 Global）
                FallbackSend(rec, "ack_channel_mismatch:" + wire.channel, 0, true);
                return;
            }

            var existing = FindLocalByServerId(wire.id);
            if (existing == null) existing = FindLocalByOpId(rec.OpId);
            if (existing != null)
            {
                // 已被历史回声先行并入 / 之前对账过：只补字段，不追加
                ApplyServerFields(existing, wire, ts, rec.OpId);
                rec.Acked = true;
                rec.LocalMessage = existing;
                if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
                SendAckCount++;
                try { SocialOfflineStore.ImportCloudChat(SocialCloudChannels.Global, null, true); } catch (Exception e) { Debug.LogWarning(LogPrefix + "回执更新落盘异常：" + e.GetType().Name); }
                Debug.Log(LogPrefix + "chat.send 回执命中已有行（不重复追加）opId=" + rec.OpId + " id=" + wire.id + " replay=" + (idempotentReplay ? "1" : "0"));
                return;
            }

            var loc = rec.LocalMessage;
            if (loc != null && IsLocalOwnEchoCandidate(loc, wire, ts))
            {
                // 看门狗先回退、回执迟到（或失败回退后重试成功）：把本机回显就地升级为服务端消息
                ApplyServerFields(loc, wire, ts, rec.OpId);
                rec.Acked = true;
                if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
                SendAckCount++;
                try { SocialOfflineStore.ImportCloudChat(SocialCloudChannels.Global, null, true); } catch (Exception e) { Debug.LogWarning(LogPrefix + "回执升级落盘异常：" + e.GetType().Name); }
                Debug.Log(LogPrefix + "chat.send 迟到/重试回执：本机回显升级为服务端消息 opId=" + rec.OpId + " id=" + wire.id + " replay=" + (idempotentReplay ? "1" : "0"));
                return;
            }

            var msg = BuildFromWire(wire, true, rec.OpId, ts, rec);
            var fresh = new List<SocialData.ChatMessage>(1) { msg };
            rec.Acked = true;
            rec.LocalMessage = msg;
            int added = 0;
            if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
            SendAckCount++;
            try { added = SocialOfflineStore.ImportCloudChat(SocialCloudChannels.Global, fresh, false); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "回执并入本地表异常：" + e.GetType().Name); }
            if (added > 0) HistoryImportedCount += added;
            Debug.Log(LogPrefix + "chat.send 回执成功 opId=" + rec.OpId + " id=" + wire.id + " added=" + added + " replay=" + (idempotentReplay ? "1" : "0")
                      + "（按服务端 senderName/senderPid/ts 并入本地表）");
        }

        static bool IsLocalOwnEchoCandidate(SocialData.ChatMessage loc, ChatWireMessage wire, long serverTs)
        {
            if (loc == null || wire == null) return false;
            if (loc.ServerId != 0 || !loc.Mine) return false;
            if (!string.Equals(loc.Channel, SocialCloudChannels.Global, StringComparison.Ordinal)) return false;
            if (!string.Equals(NormText(loc.Text), NormText(wire.text), StringComparison.Ordinal)) return false;
            if (Math.Abs(loc.TimestampMs - serverTs) > ReconcileWindowMs) return false;
            return IsInLocalTable(loc);
        }

        /// <summary>云端发送失败/未确认的统一收口：不声称成功，回退既有本地 TryPost 回显 + 离线风格提示。幂等（同记录只回退一次）。</summary>
        static void FallbackSend(OutgoingSend rec, string why, int http, bool ambiguous)
        {
            if (rec == null || rec.FallbackDone) return;
            rec.FallbackDone = true;
            rec.FallbacksSeen++;
            long now = WallMs();

            var msg = rec.EchoTemplate;
            if (msg == null)
            {
                msg = new SocialData.ChatMessage
                {
                    Type = SocialData.ChatMessage.TypeMessage,
                    Channel = SocialCloudChannels.Global,
                    Sender = ProfileData.PlayerName,
                    Mine = true,
                    AvatarArt = ProfileData.AvatarArt,
                    Text = rec.RawText,
                    TimestampMs = now,
                };
            }
            msg.ServerId = 0;
            // 🔶 只有「不确定是否已入库」的回退才保留 opId：历史轮询里同文本的己方回声据此就地升级；确定失败（4xx/429/未认证）不参与对账。
            msg.ClientOpId = ambiguous ? rec.OpId : null;
            if (msg.TimestampMs <= 0) msg.TimestampMs = now;

            bool posted = false;
            string reject = "";
            try
            {
                var res = SocialOfflineStore.TryPost(SocialCloudChannels.Global, msg);
                posted = res != null && res.Posted;
                if (res != null && !res.Posted) reject = res.Reason ?? "rejected";
            }
            catch (Exception e)
            {
                reject = "exception:" + e.GetType().Name;
                Debug.LogWarning(LogPrefix + "本地回退 TryPost 异常：" + e.GetType().Name);
            }
            if (posted)
            {
                rec.LocalMessage = msg;
                if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
            }
            SendFallbackCount++;

            string notice = OfflineSendFallbackNotice;
            ChatPanel.LastOfflineNotice = notice;
            try { MessageToast.Show(notice, false); } catch (Exception) { }
            Debug.LogWarning(LogPrefix + "chat.send 未获云端确认（" + why + " http=" + http + "）⇒ 回退既有本地 TryPost 回显 posted=" + (posted ? "1" : "0")
                      + (posted ? "" : " reason=" + reject) + " opId=" + rec.OpId + " ambiguous=" + (ambiguous ? "1" : "0") + "；⛔ 未声称已送达云端，已提示：" + notice);
        }

        // ============================================================ 翻译 chat.translate

        /// <summary>ChatMessageRow.BeginTranslate 的云端分叉：云在线 ⇒ 标 Translating（Cloud=true，本地 450ms 计时器不碰）并派发 chat.translate，返回 true；
        /// 云不在线 ⇒ 返回 false，调用方继续既有离线 450ms 流程（逐字不变）。</summary>
        public static bool TryBeginCloudTranslate(ChatPanel win, SocialData.ChatMessage m)
        {
            if (m == null) return false;
            bool online;
            try { online = IsCloudOnline; } catch (Exception) { online = false; }
            if (!online) return false;
            if (m.Type != SocialData.ChatMessage.TypeMessage && m.Type != SocialData.ChatMessage.TypeAnnouncement) return false;
            if (m.TranslationStatus != ChatMessageRow.TransNormal) return false;

            string reqId = "tr-" + (++_cloudTransSeq).ToString(CultureInfo.InvariantCulture);
            if (!ChatMessageRow.BeginCloudTranslatePending(win, m, reqId)) return false;

            long now = WallMs();
            var rec = new CloudTranslatePending { RequestId = reqId, DeadlineMs = now + TranslateWatchdogMs };
            _cloudTrans.Add(rec);
            TranslateRequestCount++;

            string targetLang = TargetLanguageCode();
            string json;
            try
            {
                if (m.ServerId > 0)
                    json = JsonUtility.ToJson(new ChatTranslateRequest { messageId = m.ServerId, text = m.Text ?? "", targetLang = targetLang });
                else
                    json = JsonUtility.ToJson(new ChatTranslateTextRequest { text = m.Text ?? "", targetLang = targetLang });   // 本地消息无服务端 id ⇒ 省略 messageId，只给 text
            }
            catch (Exception e)
            {
                CompleteCloudTranslate(rec, false, null, "serialize_exception:" + e.GetType().Name);
                return true;
            }

            Debug.Log(LogPrefix + "chat.translate → " + (m.ServerId > 0 ? "messageId=" + m.ServerId.ToString(CultureInfo.InvariantCulture) : "messageId=(none,text-only)") + " targetLang=" + targetLang + " req=" + reqId + "（Translating；本地 450ms 计时器不碰）");
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.ChatTranslate, json, delegate(SocialCloudResult r) { HandleTranslateResult(rec, r); });
            }
            catch (Exception e)
            {
                CompleteCloudTranslate(rec, false, null, "dispatch_exception:" + e.GetType().Name);
            }
            return true;
        }

        static void HandleTranslateResult(CloudTranslatePending rec, SocialCloudResult r)
        {
            if (rec == null || rec.Done) return;
            if (r == null || !r.Success)
            {
                string code = r != null ? (r.Code ?? "") : "null";
                int http = r != null ? r.HttpStatus : 0;
                CompleteCloudTranslate(rec, false, null, "失败 code=" + code + " http=" + http + "（服务端未提供翻译，不伪造译文）");
                return;
            }
            ChatTranslateResponse resp = null;
            try { resp = JsonUtility.FromJson<ChatTranslateResponse>(r.ResponseJson ?? ""); }
            catch (Exception) { resp = null; }
            string translated = resp != null ? resp.translatedText : null;
            if (string.IsNullOrEmpty(translated))
            {
                CompleteCloudTranslate(rec, false, null, "回包 ok 但没有 translatedText ⇒ 不伪造译文，按 onError 回 Normal");
                return;
            }
            CompleteCloudTranslate(rec, true, translated, null);
        }

        static void CompleteCloudTranslate(CloudTranslatePending rec, bool success, string translatedText, string why)
        {
            if (rec == null || rec.Done) return;
            rec.Done = true;
            _cloudTrans.Remove(rec);
            bool accepted = success && !string.IsNullOrEmpty(translatedText);
            bool applied = false;
            try { applied = ChatMessageRow.CompleteCloudTranslate(rec.RequestId, accepted, translatedText, true); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "完成翻译异常：" + e.GetType().Name); }
            if (applied)
            {
                if (accepted) TranslateSuccessCount++; else TranslateFailCount++;
            }
            if (!accepted)
            {
                if (!string.IsNullOrEmpty(why)) Debug.LogWarning(LogPrefix + "chat.translate 收口：" + why);
            }
        }

        /// <summary>云掉线/降级/关窗后：所有仍在途的云端翻译一律按失败收口（回 Normal + 既有 OfflineTranslateNotice；关窗由 Recover 静默处理，不走这里）。</summary>
        static void FailCloudTranslations(string why)
        {
            if (_cloudTrans.Count == 0) return;
            var copy = new List<CloudTranslatePending>(_cloudTrans);
            for (int i = 0; i < copy.Count; i++)
                CompleteCloudTranslate(copy[i], false, null, "云在线态不可用(" + why + ") ⇒ onError 回 Normal，保持原文");
        }

        // ============================================================ 举报 moderation.report

        /// <summary>ChatPanel OnOption「Report message」确认后的云端分叉：云在线返回 true（已派发，或本地消息无任何可举报标识 → 直接按失败提示）；
        /// 云不在线返回 false ⇒ 调用方走既有离线 Report 分支（逐字不变）。成功只记日志（无可见状态变化，同原版）；失败/超时/401 ⇒ 既有 OfflineReportNotice。</summary>
        public static bool TryReport(SocialData.ChatMessage m)
        {
            bool online;
            try { online = IsCloudOnline; } catch (Exception) { online = false; }
            if (!online) return false;

            string json;
            string target;
            try
            {
                if (m != null && m.ServerId > 0)
                {
                    // 有服务端消息 id：按消息举报（服务端自动解析频道/被举报人并留 messageSnapshot）
                    json = JsonUtility.ToJson(new ModerationReportRequest { messageId = m.ServerId, reason = ReportReason });
                    target = "messageId=" + m.ServerId.ToString(CultureInfo.InvariantCulture);
                }
                else if (m != null && !string.IsNullOrEmpty(m.PlayerId))
                {
                    // 本地消息没有服务端 id：省略 messageId，用服务端同样接受的 reportedPid 变体（目标不存在时服务端回 404 → 走失败提示）
                    json = JsonUtility.ToJson(new ModerationReportPlayerRequest { reportedPid = m.PlayerId, reason = ReportReason });
                    target = "reportedPid=" + m.PlayerId;
                }
                else
                {
                    // 既无服务端 id 也无 PlayerId（如离线样例/本地回显）：云端无从定位目标 ⇒ 不发请求，直接按离线边界提示（不声称已上报）
                    NotifyReportFailure("no_target", "no server messageId and no PlayerId", 0);
                    return true;
                }
            }
            catch (Exception e)
            {
                NotifyReportFailure("serialize", e.GetType().Name, 0);
                return true;
            }

            long now = WallMs();
            var rec = new PendingReport { Id = ++_reportSeq, DeadlineMs = now + ReportWatchdogMs, Target = target };
            _reports.Add(rec);
            ReportDispatchCount++;
            Debug.Log(LogPrefix + "moderation.report → " + target + " reasonLen=" + ReportReason.Length);
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.ModerationReport, json, delegate(SocialCloudResult r) { HandleReportResult(rec, r); });
            }
            catch (Exception e)
            {
                CompleteReport(rec, false, "dispatch_exception", e.GetType().Name, 0);
            }
            return true;
        }

        static void HandleReportResult(PendingReport rec, SocialCloudResult r)
        {
            if (rec == null) return;
            if (rec.Done)
            {
                Debug.Log(LogPrefix + "moderation.report 迟到回调（已按超时收口，忽略）target=" + rec.Target + " success=" + (r != null && r.Success ? "1" : "0"));
                return;
            }
            if (r != null && r.Success)
            {
                string reportId = "";
                try
                {
                    var resp = JsonUtility.FromJson<ModerationReportResponse>(r.ResponseJson ?? "");
                    if (resp != null && !string.IsNullOrEmpty(resp.reportId)) reportId = resp.reportId;
                }
                catch (Exception) { }
                CompleteReport(rec, true, "", reportId, r.HttpStatus);
                return;
            }
            string code = r != null ? (r.Code ?? "") : "null";
            int http = r != null ? r.HttpStatus : 0;
            CompleteReport(rec, false, code, null, http);
        }

        static void CompleteReport(PendingReport rec, bool success, string code, string reportId, int http)
        {
            if (rec == null || rec.Done) return;
            rec.Done = true;
            _reports.Remove(rec);
            if (success)
            {
                ReportOkCount++;
                Debug.Log(LogPrefix + "moderation.report 成功 target=" + rec.Target + (string.IsNullOrEmpty(reportId) ? "" : " reportId=" + reportId) + " http=" + http
                          + "（同原版：无可见状态变化、不弹离线提示）");
                return;
            }
            NotifyReportFailure(rec.Target, code, http);
        }

        static void NotifyReportFailure(string target, string code, int http)
        {
            ReportFailCount++;
            string notice = ChatPanel.OfflineReportNotice;
            ChatPanel.LastOfflineNotice = notice;
            try { MessageToast.Show(notice, false); } catch (Exception) { }
            Debug.LogWarning(LogPrefix + "moderation.report 未成功 target=" + target + " code=" + code + " http=" + http + " ⇒ 按既有离线边界提示（未声称已上报）：" + notice);
        }

        // ============================================================ 看门狗 / 清理

        static void TickWatchdogs(long now)
        {
            // 发送：过了看门狗仍在途（回调没来）⇒ 按不确定失败回退本机回显（保留 opId 供后续回执/历史对账）
            for (int i = 0; i < _outbox.Count; i++)
            {
                var rec = _outbox[i];
                if (rec == null || rec.Acked || rec.FallbackDone) continue;
                if (now < rec.DeadlineMs) continue;
                FallbackSend(rec, "watchdog_timeout_ms=" + SendWatchdogMs, 0, true);
            }
            PruneOutbox(now);

            // 举报
            for (int i = _reports.Count - 1; i >= 0; i--)
            {
                var rec = _reports[i];
                if (rec == null || rec.Done) { _reports.RemoveAt(i); continue; }
                if (now < rec.DeadlineMs) continue;
                CompleteReport(rec, false, "watchdog_timeout_ms=" + ReportWatchdogMs, null, 0);
            }

            // 翻译（本地 450ms 计时器跳过 Cloud 条目；这里才是云端在途的超时兜底）
            for (int i = _cloudTrans.Count - 1; i >= 0; i--)
            {
                var rec = _cloudTrans[i];
                if (rec == null || rec.Done) continue;
                if (now < rec.DeadlineMs) continue;
                CompleteCloudTranslate(rec, false, null, "看门狗超时 " + TranslateWatchdogMs + "ms 无回包 ⇒ 按 onError 回 Normal，保持原文");
            }
        }

        static void PruneOutbox(long now)
        {
            for (int i = _outbox.Count - 1; i >= 0; i--)
            {
                var rec = _outbox[i];
                if (rec == null) { _outbox.RemoveAt(i); continue; }
                if (!rec.Acked && !rec.FallbackDone) continue;
                if (now - rec.CreatedAtMs > OutboxRetentionMs) _outbox.RemoveAt(i);
            }
        }

        // ============================================================ 自检复位（生产不调）

        /// <summary>自检用：清空桥的全部静态状态与计数（不删存档 / 不改消息字段）。轮询由打开的聊天窗下次 Tick 自动重启。</summary>
        public static void ResetForTest()
        {
            _outbox.Clear();
            _cloudTrans.Clear();
            _reports.Clear();
            _sessionPid = null;
            _cursor = 0;
            _nextPollAtMs = 0;
            _pollingActive = false;
            _historyInFlight = false;
            _pollGeneration = 0;
            _pollFailures = 0;
            _latestKnownId = 0;
            _cloudTransSeq = 0;
            _reportSeq = 0;
            HistoryRequestCount = 0; HistoryPageCount = 0; HistoryImportedCount = 0; HistoryReconciledCount = 0;
            SendDispatchCount = 0; SendAckCount = 0; SendFallbackCount = 0;
            TranslateRequestCount = 0; TranslateFailCount = 0; TranslateSuccessCount = 0;
            ReportDispatchCount = 0; ReportOkCount = 0; ReportFailCount = 0;
        }
    }
}
