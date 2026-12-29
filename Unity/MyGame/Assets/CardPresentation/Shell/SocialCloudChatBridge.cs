// SocialCloudChatBridge.cs — 会话453 · 自建云社交增强 · 聊天功能桥（Global / Alliance 发送 / 历史轮询 / 翻译 / 举报；离线自动回退）
// 🆕 会话454：Alliance 频道接入自有云（云在线 ∧ 云联盟叠加态有效且当前在盟）；云接管频道只画云来源行，离线样例不再与云端消息混排。
//
// 🔶 自己设计（非原版 · 服务器相关）：原版 Warpforge 的聊天 / 翻译 / 举报走官方 PlayFab / Photon（已关服）。
//    本文件把**既有的**聊天窗（ChatPanel / ChatSend / ChatMessageRow / SocialOfflineStore）接到我们自己的 `/__social`：
//      · 发送  `chat.send {opId,channel,text}`（channel ∈ Global / Alliance；opId 幂等键；异步受理，成功才入本地表；失败回退既有本地 TryPost 回显）
//      · 历史  `chat.history {channel,after,limit}`（主线程周期轮询**当前页那一个云接管频道**；独立游标、独立 group；按 ServerId / opId / 己方回声对账去重后并入本地表）
//      · 翻译  `chat.translate {messageId?,text?,targetLang}`（服务端当前恒回 HTTP 200 ok:false unavailable；失败回 Normal + 既有离线提示）
//      · 举报  `moderation.report {messageId,reason}`（本地消息有 PlayerId 时退 `{reportedPid,reason}`；成功只记日志、失败沿用 OfflineReportNotice）
//    不是官方协议、不是官方行为；服务端实况以 `E:/warpforge/05_工具/server/social_v2.py` 与 `SOCIAL_V2_API.md` §7 为准。
//
// 口径：
//   · **云未启用 / 离线 / 降级**：`IsCloudOnline == false`。发送 / 翻译 / 举报三个入口都返回 false（调用方走逐字不变的旧本地路径）；
//     `Tick` 只做状态清理（无请求、无线程、无 UI、不碰 PlayerPrefs）。不登录、不自动重连、不改 SocialCloudRuntime 核心。
//   · **云在线（OnlineRegistered / OnlineCloudGuest）**：
//       - **Global** 恒归云；**Alliance** 仅当「云在线 ∧ `SocialData.AllianceCloudOverlayActive` ∧ `SocialCloudAllianceBridge.CurrentGroupId` 非空 ∧ 会话 pid 对得上」
//         （= 玩家在当前联盟，服务器联盟快照有效）才归云。其余情况（未入盟 / 无联盟 / 联盟态未到 / 退盟 / 换号间隙）Alliance **仍走既有本地离线写口**（逐字旧行为）。
//       - 发送被受理（返回 true）只表示「已异步派发」，**不立即** TryPost 假装已发出；收到服务端回执 `message.id` 才作为服务端消息并入本地表。
//         语义失败 / 超时 / 网络 / 401 / 畸形回包 / 看门狗超时 ⇒ 回退既有 `SocialOfflineStore.TryPost` 本机回显 + 离线风格提示（🔶 自拟文案，不声称送达）；
//         回退行标 `Source=SourceCloudFallback`（是本机行，不是服务端消息），云在线期间照常显示在接管频道里。
//       - 轮询只在聊天窗 Open 且云在线时进行（`Tick` 由 ChatPanel.Update 主线程每帧调用；间隔 2.5 s，首轮/追页立即）。
//         **同一时刻只轮询当前页的那一个频道**：切页（OnTabChange → OnChannelChanged）/ 关窗（OnDisable → OnPanelClosed）/ 离线 / 降级 / 退盟 / 换盟即停旧频道轮询并清游标；
//         在途回包按世代号作废。下一拍按新频道自己的游标重新起算。**不新建 GameObject / 不新建线程**。
//       - 历史游标从本地**该频道（Alliance 还要同 allianceId）**消息里已有的最大 `ServerId` 起步（新档 = 0，向最新翻页追平，每页 100 条 = 服务端上限）；
//         Global 与 Alliance 的游标互不共用（服务端消息 id 是全局递增的，拿 Global 游标去问 Alliance 会漏消息）。已落盘的服务端消息重开不重复拉取/不重复追加。
//         收到新消息按 `id` 升序追加（本地离线消息保持原位置）。服务端消息按 `channel`（+ Alliance 的 `allianceId`）严格校验，不符的条目不并。
//       - **显示来源过滤**（`VisibleMessagesForChannel`）：某频道由云接管时，界面（ChatTab 行 / 主菜单 Global 预览 / 联盟页 Alliance 预览）只画
//         `Source=Cloud | SourceCloudFallback`（及旧档 ServerId>0 的云行；Alliance 还要 `AllianceId == 当前云盟`）；本地离线样例 / 离线模拟发送只是**不画**，
//         存档 `_ours_SocialChat.json` 原样保留、不上传。离线 / 降级 / 登出 / 退盟（该频道不再接管）⇒ 返回原表本身，旧行为零变化。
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
        /// <summary>🔶 自己设计（会话469 · 非原版文案）：发送未确认期间登录态已切换（登出/401/换号）⇒ 旧账号的回退行不再回显到共用本地聊天表，如实提示。</summary>
        public const string SessionChangedDropNotice = "登录状态已变化：这条未确认的云端消息不再在本机回显（自有云信令）。";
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
            public string allianceId;   // 仅 Alliance：服务端回显本次查询所属盟（social_v2.py `_chat_history_locked` out["allianceId"]=gid）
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
            public string AllianceId;                      // 仅 Alliance：发送时云盟 overlay 的当前 group id（回执缺 allianceId 时回落；不参与跨盟对账）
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
        // 🔶 会话454：单活动频道轮询态。`_activeChannel` = 当前轮询的频道（"" = 未轮询）；`_cursor` / `_latestKnownId` / `_pollFailures` 只属于它。
        //   换页/离线/退盟/换盟/关窗 ⇒ StopPolling 清空（_cursor 归零），下次进入某频道由 MaxLocalServerId(该频道, 该盟) 重新起算 ⇒ Global / Alliance 游标互不污染。
        static string _activeChannel = "";
        static string _activeGroupId = "";       // 仅 Alliance：本轮轮询绑定的云盟 id（与 overlay CurrentGroupId 不一致 ⇒ 重启轮询）
        static long _cursor;
        static long _nextPollAtMs;
        static bool _pollingActive;
        static bool _historyInFlight;
        static int _pollGeneration;
        static int _pollFailures;
        static long _latestKnownId;
        static string _viewKey;                  // 视图接管态签名（见 RefreshTakeoverView）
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
        /// <summary>会话469（只读诊断）：发送未确认时登录身份已不是发送者（登出/401/换号）⇒ 不再把旧账号的回退行写进共用聊天表（跨账号隔离）。</summary>
        public static int SessionChangedDropCount { get; private set; }
        public static int TranslateRequestCount { get; private set; }
        public static int TranslateFailCount { get; private set; }
        public static int TranslateSuccessCount { get; private set; }
        public static int ReportDispatchCount { get; private set; }
        public static int ReportOkCount { get; private set; }
        public static int ReportFailCount { get; private set; }

        public static bool PollingActive { get { return _pollingActive; } }
        public static bool HistoryInFlight { get { return _historyInFlight; } }
        public static long HistoryCursor { get { return _cursor; } }
        /// <summary>🔶 会话454：当前轮询绑定的频道（"Global" / "Alliance"；"" = 没有在轮询）。诊断/自检读口。</summary>
        public static string ActiveChannel { get { return _activeChannel ?? ""; } }
        /// <summary>🔶 会话454：当前 Alliance 轮询绑定的云盟 id（Global / 未轮询时 ""）。诊断/自检读口。</summary>
        public static string ActiveAllianceId { get { return _activeGroupId ?? ""; } }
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

        // ============================================================ 🔶 会话454：频道归属 / 云联盟 overlay 判据 / 显示来源过滤

        /// <summary>规范频道名（= 服务端 wire 名，大小写敏感）："Global" / "Alliance"；其余 ⇒ null。</summary>
        public static string CanonicalChannel(string channel)
        {
            if (string.Equals(channel, SocialCloudChannels.Global, StringComparison.Ordinal)) return SocialCloudChannels.Global;
            if (string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal)) return SocialCloudChannels.Alliance;
            return null;
        }

        /// <summary>🔶 当前云联盟 id：仅当自有云在线 ∧ 联盟云叠加态生效 ∧ `SocialCloudAllianceBridge.CurrentGroupId` 非空 ∧ 会话 pid 对得上时非空；否则 ""。</summary>
        public static string CloudAllianceGroupId()
        {
            try
            {
                if (!IsCloudOnline) return "";
                if (!SocialData.AllianceCloudOverlayActive) return "";
                if (!SocialCloudAllianceBridge.CloudOnlineNow) return "";
                string gid = SocialCloudAllianceBridge.CurrentGroupId ?? "";
                if (gid.Length == 0) return "";
                string own = OwnPid();
                string sp = SocialCloudAllianceBridge.SessionPid ?? "";
                if (own.Length > 0 && sp.Length > 0 && !string.Equals(own, sp, StringComparison.Ordinal)) return "";
                return gid;
            }
            catch (Exception) { return ""; }
        }

        /// <summary>此刻该频道是否由自有云在线接管。Global = 云在线；Alliance = 云在线 ∧ 玩家在当前云联盟（overlay 有效）。其余/未知 ⇒ false（走本地旧路径）。</summary>
        public static bool IsChannelCloudActive(string channel)
        {
            bool online;
            try { online = IsCloudOnline; } catch (Exception) { online = false; }
            if (!online) return false;
            if (string.Equals(channel, SocialCloudChannels.Global, StringComparison.Ordinal)) return true;
            if (string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal)) return CloudAllianceGroupId().Length > 0;
            return false;
        }

        /// <summary>🔶 消息来源分类：是否「云来源」（自有云回执/历史，或云发送失败时桥落的本机回退回显）。
        /// 旧档没有 Source 字段 ⇒ 云桥落盘过的行（ServerId&gt;0 或带 ClientOpId 的回退行）一律认回云来源；其余为本地来源（离线样例 / 离线模拟发送 / 本地系统事件）。</summary>
        public static bool IsCloudSourcedMessage(SocialData.ChatMessage m)
        {
            if (m == null) return false;
            if (m.Source == SocialData.ChatMessage.SourceCloud || m.Source == SocialData.ChatMessage.SourceCloudFallback) return true;
            if (m.Source != SocialData.ChatMessage.SourceLocal) return false;
            return m.ServerId > 0 || !string.IsNullOrEmpty(m.ClientOpId);
        }

        /// <summary>某条消息在「该频道此刻的视图」里是否可见：不属于该频道 ⇒ false；频道不归云 ⇒ 本频道消息全部照旧可见；
        /// 归云 ⇒ 只留本频道云来源行（Alliance 还要 AllianceId == 当前云盟）。⛔ 只判显示，不删/不改底表。</summary>
        public static bool IsMessageVisible(string channel, SocialData.ChatMessage m)
        {
            if (m == null) return false;
            string ch = CanonicalChannel(channel);
            if (ch == null || !string.Equals(m.Channel, ch, StringComparison.Ordinal)) return false;
            if (!IsChannelCloudActive(ch)) return true;
            if (!IsCloudSourcedMessage(m)) return false;
            if (ch == SocialCloudChannels.Alliance)
            {
                string gid = CloudAllianceGroupId();
                if (gid.Length == 0 || !string.Equals(m.AllianceId ?? "", gid, StringComparison.Ordinal)) return false;
            }
            return true;
        }

        /// <summary>🔶 会话454 · 聊天行/预览的**唯一取数口**：返回该频道当前应显示的列表。
        /// 频道不归云（离线 / 降级 / 登出 / 云未启用 / Alliance 且无当前云盟）⇒ **原样返回 `SocialData.ChatMessages` 本体**（旧行为零变化）；
        /// 归云 ⇒ 新的过滤快照（只含该频道云来源行；本地离线样例 / 离线模拟发送仍留在底表与存档里，只是不画）。</summary>
        public static List<SocialData.ChatMessage> VisibleMessagesForChannel(string channel)
        {
            var all = SocialData.ChatMessages;
            string ch = CanonicalChannel(channel);
            if (ch == null || !IsChannelCloudActive(ch)) return all;
            string gid = ch == SocialCloudChannels.Alliance ? CloudAllianceGroupId() : "";
            var vis = new List<SocialData.ChatMessage>(all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m == null) continue;
                if (!string.Equals(m.Channel, ch, StringComparison.Ordinal)) continue;
                if (!IsCloudSourcedMessage(m)) continue;
                if (ch == SocialCloudChannels.Alliance && !string.Equals(m.AllianceId ?? "", gid, StringComparison.Ordinal)) continue;
                vis.Add(m);
            }
            return vis;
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
            bool open = false;
            string channel = "";
            try
            {
                open = win != null && win.CurrentState == WindowState.Open;
                if (open) channel = win.CurrentChannelName ?? "";
            }
            catch (Exception) { open = false; channel = ""; }
            TickCore(open, channel);
        }

        /// <summary>🔶 会话454 · 自检/诊断入口：不依赖 ChatPanel 实例，按「窗是否打开 + 当前页频道」驱动与 <see cref="Tick"/> 完全同一段主线程泵。生产不调。</summary>
        public static void TickForTest(bool panelOpen, string currentChannel)
        {
            TickCore(panelOpen, currentChannel ?? "");
        }

        static void TickCore(bool open, string currentChannel)
        {
            long now = WallMs();
            bool online = IsCloudOnline;
            RefreshTakeoverView();                 // 在线/降级/登出/入盟/退盟/换盟改变了「哪些频道归云画」⇒ 让已开聊天窗与预览重画
            if (!online)
            {
                if (_pollingActive || _historyInFlight || _activeChannel.Length > 0) StopPolling(now, "cloud_not_online");
                FailCloudTranslations("cloud_not_online");
                TickWatchdogs(now);
                return;
            }

            TickWatchdogs(now);

            string pid = OwnPid();
            if (_sessionPid == null || !string.Equals(_sessionPid, pid, StringComparison.Ordinal))
            {
                StartSession(pid, now);
            }

            if (!open)
            {
                if (_pollingActive || _historyInFlight || _activeChannel.Length > 0) StopPolling(now, "panel_not_open");
                return;
            }

            // 只有「归云」的当前页才轮询：Global 恒归云；Alliance 须云在线 ∧ 当前云盟 overlay 有效。否则停轮询、清游标，界面按旧本地视图。
            string want = IsChannelCloudActive(currentChannel) ? currentChannel : "";
            if (want.Length == 0)
            {
                if (_pollingActive || _historyInFlight || _activeChannel.Length > 0) StopPolling(now, "channel_not_cloud:" + currentChannel);
                return;
            }
            string wantGroup = want == SocialCloudChannels.Alliance ? CloudAllianceGroupId() : "";
            // 未轮询 / 换了频道 / Alliance 换了盟 ⇒ 重绑：作废在途回包、按新频道自己的本地最大 ServerId 重算游标。
            if (!_pollingActive || !string.Equals(_activeChannel, want, StringComparison.Ordinal) || !string.Equals(_activeGroupId ?? "", wantGroup, StringComparison.Ordinal))
            {
                SwitchChannel(want, wantGroup, now);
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
            _activeChannel = "";
            _activeGroupId = "";
            _cursor = 0;
            _latestKnownId = 0;
            _nextPollAtMs = now;
        }

        /// <summary>切到某频道的轮询（已在轮询别的频道 ⇒ 先记停止并作废其在途回包）。游标从本地该频道（Alliance 还要同盟）最大 ServerId 重新起算。</summary>
        static void SwitchChannel(string channel, string groupId, long now)
        {
            if (_pollingActive || _historyInFlight)
                Debug.Log(LogPrefix + "chat.history 轮询停止（channel_or_session_switched，channel=" + (_activeChannel.Length > 0 ? _activeChannel : SocialCloudChannels.Global) + "，cursor=" + _cursor + "）⇒ 游标清零");
            _pollGeneration++;
            _historyInFlight = false;
            _pollFailures = 0;
            _activeChannel = channel;
            _activeGroupId = groupId ?? "";
            _pollingActive = true;
            _cursor = MaxLocalServerId(channel, _activeGroupId);
            _latestKnownId = _cursor;
            _nextPollAtMs = now;
            Debug.Log(LogPrefix + "chat.history 轮询开始（" + channel + "，每 " + PollIntervalMs + "ms，cursor=" + _cursor
                      + (channel == SocialCloudChannels.Alliance ? "，allianceId=" + _activeGroupId : "") + "）");
        }

        static void StopPolling(long now, string reason)
        {
            string oldCh = _activeChannel.Length > 0 ? _activeChannel : SocialCloudChannels.Global;
            if (_pollingActive || _historyInFlight || _activeChannel.Length > 0)
                Debug.Log(LogPrefix + "chat.history 轮询停止（" + reason + "，channel=" + oldCh + "，cursor=" + _cursor + "）⇒ 游标清零");
            _pollingActive = false;
            _historyInFlight = false;
            _pollGeneration++;
            _nextPollAtMs = now;
            _activeChannel = "";
            _activeGroupId = "";
            _cursor = 0;                 // 🔶 会话454：停轮询即清游标（下次进入按该频道本地最大 ServerId 重新起算，避免旧频道游标漏到新频道）
            _latestKnownId = 0;
            _pollFailures = 0;
        }

        /// <summary>聊天窗关闭/销毁（ChatPanel.OnDisable）：停轮询、清当前频道游标、丢弃在途历史回包（按世代号）、忘掉已由 RecoverPendingTranslations 复原的翻译请求。发送在途回执仍会被处理（并入本地表不依赖窗口存活）；重开窗口时 Tick 会从本地已落盘的云消息重新起算游标并拉回历史。</summary>
        public static void OnPanelClosed(ChatPanel win)
        {
            try
            {
                if (win != null && !ReferenceEquals(win, ChatPanel.LastOpened)) return;   // 旧实例的 OnDisable 不影响当前窗
                long now = WallMs();
                if (_pollingActive || _historyInFlight || _activeChannel.Length > 0) StopPolling(now, "panel_closed");
                ForgetPendingTranslations();
                // 🔶 会话454补 / 🔴 会话458 用户口径（「关闭聊天窗后也应该可以点击重新打开」）：
                //   点 ChatPreview 时按原版「读了就收」会 SetChatPreviewVisible(false)；聊天窗关闭后**无论离线还是云在线**都重算主菜单预览，
                //   让可点击的气泡入口按当前消息重新 Show（云消息/离线本地消息 0 条 ⇒ 云在线仅露圆图标；离线无消息不造气泡）。
                //   这是对原版「读完等到下一条新消息才再亮」的用户口径覆盖，只影响 ChatPanel 正常关闭这一拍；不写存档。
                SocialOfflineStore.RefreshChatPreviewViews();
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "OnPanelClosed 异常：" + e.GetType().Name); }
        }

        /// <summary>🔶 会话454 · 切页（ChatPanel.OnTabChange 调用）：当前页换到另一个频道时**立刻**停旧频道轮询并清游标；下一帧 Tick 按新页重新起算（新页不归云 ⇒ 不轮询，走本地旧路径）。</summary>
        public static void OnChannelChanged(ChatPanel win)
        {
            try
            {
                if (win == null || !ReferenceEquals(win, ChatPanel.LastOpened)) return;
                if (!IsCloudOnline) return;
                string cur = "";
                try { cur = win.CurrentChannelName ?? ""; } catch (Exception) { cur = ""; }
                string want = IsChannelCloudActive(cur) ? cur : "";
                if ((_pollingActive || _historyInFlight || _activeChannel.Length > 0) && !string.Equals(want, _activeChannel, StringComparison.Ordinal))
                    StopPolling(WallMs(), "channel_switched:" + (_activeChannel.Length > 0 ? _activeChannel : "none") + "->" + (want.Length > 0 ? want : "local"));
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "OnChannelChanged 异常：" + e.GetType().Name); }
        }

        /// <summary>与 ChatMessageRow.RecoverPendingTranslations / ResetTranslationStateForTest 同步：忘掉云端在途翻译记录（迟到回调因找不到在途条目而静默忽略，不改消息、不弹提示）。</summary>
        public static void ForgetPendingTranslations()
        {
            for (int i = 0; i < _cloudTrans.Count; i++) if (_cloudTrans[i] != null) _cloudTrans[i].Done = true;
            _cloudTrans.Clear();
        }

        // ---- 🔶 会话454：频道接管态 → 视图重画（只重画，不碰存档）----

        static string ComputeViewKey()
        {
            // 先读免分配的 Mode（离线时本函数每帧零分配）；在线才进一步看云盟 overlay。
            SocialCloudMode mode;
            try { mode = SocialCloudRuntime.Mode; } catch (Exception) { mode = SocialCloudMode.OfflineGuest; }
            bool online = mode == SocialCloudMode.OnlineRegistered || mode == SocialCloudMode.OnlineCloudGuest;
            if (!online) return "G:local|A:local";
            string gid = CloudAllianceGroupId();
            return "G:cloud|" + (gid.Length > 0 ? "A:cloud:" + gid : "A:local");
        }

        /// <summary>接管态（云在线？当前云盟？）变了就广播一次视图刷新：聊天窗按 VisibleMessagesForChannel 重画、两处预览重算。
        /// 首次：若已是云在线 ⇒ 也重画一次（把打开前按离线画的预览/行对齐到云接管）；若本来就是离线 ⇒ 旧路径画的就是本地原样，只记基线不重画。</summary>
        static void RefreshTakeoverView()
        {
            string key = ComputeViewKey();
            if (string.Equals(_viewKey, key, StringComparison.Ordinal)) return;
            string old = _viewKey ?? "(init)";
            bool first = _viewKey == null;
            _viewKey = key;
            if (first && key.StartsWith("G:local", StringComparison.Ordinal)) return;   // 初始即离线：零重画（旧行为零变化）
            Debug.Log(LogPrefix + "聊天视图接管态 " + old + " → " + key + "（重画聊天行/预览；本地离线存档与离线样例原样保留、不上传）");
            try { SocialOfflineStore.RefreshChatViews(); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "接管态重画异常：" + e.GetType().Name); }
        }

        /// <summary>🔶 会话454 · 主菜单每帧轻量探针（仅云启用时调用；主菜单没开聊天窗时也能在登录/登出/入退盟后重画预览）。
        /// 接管态没变 ⇒ 一次字符串比较就返回；变了才广播视图重画。</summary>
        public static void RefreshViewIfChanged()
        {
            try
            {
                if (!SocialCloudRuntime.Enabled) return;
                RefreshTakeoverView();
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "RefreshViewIfChanged 异常：" + e.GetType().Name); }
        }

        /// <summary>某频道本地已落盘云消息的最大 ServerId（游标）。Alliance 只算当前云盟的行（服务器按 allianceId 分桶）；本地消息（ServerId=0）不计。</summary>
        static long MaxLocalServerId(string channel, string groupId)
        {
            long max = 0;
            try
            {
                SocialOfflineStore.EnsureLoaded();
                bool alliance = string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal);
                var all = SocialData.ChatMessages;
                for (int i = 0; i < all.Count; i++)
                {
                    var m = all[i];
                    if (m == null || m.ServerId <= max) continue;
                    if (!string.Equals(m.Channel, channel, StringComparison.Ordinal)) continue;
                    if (alliance && !string.Equals(m.AllianceId ?? "", groupId ?? "", StringComparison.Ordinal)) continue;
                    max = m.ServerId;
                }
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "读取本地 " + channel + " 游标失败：" + e.GetType().Name); }
            return max;
        }

        // ============================================================ 历史轮询 chat.history

        static void SendHistoryPage(long now)
        {
            int gen = _pollGeneration;
            string channel = _activeChannel;
            if (channel.Length == 0) return;
            string groupId = channel == SocialCloudChannels.Alliance ? (_activeGroupId ?? "") : "";
            long after = _cursor;
            var req = new ChatHistoryRequest
            {
                channel = channel,     // 🔶 会话454：问的是当前页那一个云接管频道（Global / Alliance），不再写死 Global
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
                SocialCloudRuntime.Post(SocialCloudOps.ChatHistory, json, delegate(SocialCloudResult r) { HandleHistoryResult(gen, channel, groupId, after, r); });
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
            Debug.LogWarning(LogPrefix + "chat.history 未成功（channel=" + _activeChannel + "，" + why + "）⇒ 会话仍在线则 " + delay + "ms 后重试；本地聊天表保持不动");
        }

        static void HandleHistoryResult(int gen, string channel, string groupId, long after, SocialCloudResult r)
        {
            if (gen != _pollGeneration) return;          // 已关窗/停轮询/切频道/换盟/换账号：在途回包作废
            if (!string.Equals(channel, _activeChannel, StringComparison.Ordinal)) return;
            _historyInFlight = false;
            long now = WallMs();
            bool alliance = string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal);

            if (r == null || !r.Success)
            {
                string code = r != null ? (r.Code ?? "") : "null";
                int http = r != null ? r.HttpStatus : 0;
                if (r == null || !IsCloudOnline) { StopPolling(now, "history_failed:" + code + " http=" + http); return; }
                if (code == "not_in_alliance" || http == 403) Debug.LogWarning(LogPrefix + "chat.history 被拒（channel=" + channel + " code=" + code + " http=" + http + "）⇒ 会话仍在线则退避重试；若联盟态已变下一拍会改走本地/停轮询");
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
            // 回包顶层频道/盟必须属于本次请求（防错包/串页把别的频道画进来）⇒ 不符按畸形回包退避，不并任何一条
            if (!string.IsNullOrEmpty(resp.channel) && !string.Equals(resp.channel, channel, StringComparison.Ordinal))
            {
                if (IsCloudOnline) ScheduleHistoryRetry(now, "response channel mismatch（asked=" + channel + " got=" + resp.channel + "）");
                else StopPolling(now, "history_channel_mismatch_offline");
                return;
            }
            if (alliance && !string.IsNullOrEmpty(resp.allianceId) && !string.Equals(resp.allianceId, groupId, StringComparison.Ordinal))
            {
                if (IsCloudOnline) ScheduleHistoryRetry(now, "response allianceId mismatch（asked=" + groupId + " got=" + resp.allianceId + "）");
                else StopPolling(now, "history_alliance_mismatch_offline");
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
                string ch = string.IsNullOrEmpty(wire.channel) ? channel : wire.channel;
                if (!string.Equals(ch, channel, StringComparison.Ordinal)) { invalid++; continue; }            // 别的频道（如 Alliance 页里的 Global 消息）一律不并
                if (alliance && !string.Equals(wire.allianceId ?? "", groupId, StringComparison.Ordinal)) { invalid++; continue; }   // 别的盟的消息一律不并
                if (wire.id > pageMax) pageMax = wire.id;

                // ① 主键去重：服务端 id 已在本地表的本频道行（落盘保留 / 上一页 / 回执已到）⇒ 跳过
                if (FindLocalByServerId(wire.id, channel) != null) { skippedExisting++; continue; }

                long ts = WireTimestamp(wire, now);
                string wireText = wire.text ?? "";
                bool mine = !string.IsNullOrEmpty(ownPid) && string.Equals(wire.senderPid ?? "", ownPid, StringComparison.Ordinal);

                if (mine)
                {
                    // ② 己方回声：先尝试与本地回退回显 / 在途发送对账（就地升级，不重复追加）
                    if (TryReconcileOwnEcho(wire, wireText, ts, ownPid, channel, groupId))
                    {
                        reconciled = true;
                        matchedOwn++;
                        continue;
                    }
                    // ③ 没有本地待对账行：若是本会话在途/已回退但本地未能回显的发送，认领回执并计数；否则是别的设备/上次会话的己方消息
                    var rec = FindOutboxForOwnEcho(wireText, ts, ownPid, channel, groupId);
                    var ownMsg = BuildFromWire(wire, channel, groupId, true, rec != null ? rec.OpId : null, ts, rec);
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

                fresh.Add(BuildFromWire(wire, channel, groupId, false, null, ts, null));
            }

            // 游标：只用本页真实 id / nextCursor（latestId 是「全频道当前最大」——hasMore 时用它会把中间页跳掉，⛔ 不用作 after）
            // 🔶 会话454：_cursor 只属于当前 `_activeChannel`（+ Alliance 的 `groupId`），本回调已由 gen 校验是在途那一轮。
            long next = _cursor;
            long respCursor = resp.nextCursor > 0 ? resp.nextCursor : resp.cursor;
            if (respCursor > next) next = respCursor;
            if (pageMax > next) next = pageMax;
            if (next > _latestKnownId) _latestKnownId = next;
            bool progress = next > _cursor;
            _cursor = next;

            int added = 0;
            try { added = SocialOfflineStore.ImportCloudChat(channel, fresh, reconciled); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "并入本地聊天表异常：" + e.GetType().Name); }
            HistoryPageCount++;
            HistoryImportedCount += added;
            if (reconciled) HistoryReconciledCount++;
            _pollFailures = 0;

            bool more = resp.hasMore && progress && resp.messages.Length > 0;
            _nextPollAtMs = more ? now : now + PollIntervalMs;

            if (fresh.Count > 0 || skippedExisting > 0 || reconciled)
                Debug.Log(LogPrefix + "chat.history channel=" + channel + (alliance ? " allianceId=" + groupId : "") + " after=" + after + " got=" + resp.messages.Length + " added=" + added + " reconciled=" + (reconciled ? 1 : 0)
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

        /// <summary>按服务端消息 id 在本地表里找**本频道**的那一行（🔶 会话454：加频道条件，防别的频道同 id 造成误跳过/串频道升级）。</summary>
        static SocialData.ChatMessage FindLocalByServerId(long serverId, string channel)
        {
            if (serverId <= 0) return null;
            var all = SocialData.ChatMessages;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m != null && m.ServerId == serverId && string.Equals(m.Channel, channel, StringComparison.Ordinal)) return m;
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

        /// <summary>找一条「本地回退回显 / 回执尚未认领」的己方发送记录（用于历史回声先于回执到达时认领）。🔶 会话454：按频道（Alliance 还要同云盟）对账。</summary>
        static OutgoingSend FindOutboxForOwnEcho(string wireText, long serverTs, string ownPid, string channel, string groupId)
        {
            string norm = NormText(wireText);
            bool alliance = string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal);
            for (int i = 0; i < _outbox.Count; i++)
            {
                var rec = _outbox[i];
                if (rec == null || rec.Acked) continue;
                if (!string.Equals(rec.OwnerPid, ownPid, StringComparison.Ordinal)) continue;   // 只认当前账号自己的发送记录
                if (!string.Equals(rec.Channel, channel, StringComparison.Ordinal)) continue;   // 只认同频道（Global 的回执不认领 Alliance 的回声，反之亦然）
                if (alliance && !string.Equals(rec.AllianceId ?? "", groupId ?? "", StringComparison.Ordinal)) continue;   // 不跨盟认领
                if (!string.Equals(rec.NormText, norm, StringComparison.Ordinal)) continue;
                if (rec.LocalMessage != null) continue;            // 有本地回显行的走 TryReconcileOwnEcho（就地升级）
                if (Math.Abs(rec.CreatedAtMs - serverTs) > ReconcileWindowMs) continue;
                return rec;
            }
            return null;
        }

        /// <summary>己方历史回声与本地回退回显对账：命中则把该本地行就地升级成服务端消息（补 ServerId/senderPid/senderName/服务端文本与时间 + 来源=云），返回 true；不追加新行。</summary>
        static bool TryReconcileOwnEcho(ChatWireMessage wire, string wireText, long serverTs, string ownPid, string channel, string groupId)
        {
            string norm = NormText(wireText);
            bool alliance = string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal);

            // (a) 本进程里的发送记录：回退回显行仍 ServerId=0 且在表里
            OutgoingSend hit = null;
            for (int i = 0; i < _outbox.Count; i++)
            {
                var rec = _outbox[i];
                if (rec == null || rec.Acked) continue;
                if (!string.Equals(rec.OwnerPid, ownPid, StringComparison.Ordinal)) continue;   // 只认当前账号自己的发送记录
                if (!string.Equals(rec.Channel, channel, StringComparison.Ordinal)) continue;
                if (alliance && !string.Equals(rec.AllianceId ?? "", groupId ?? "", StringComparison.Ordinal)) continue;
                if (!string.Equals(rec.NormText, norm, StringComparison.Ordinal)) continue;
                var loc = rec.LocalMessage;
                if (loc == null || loc.ServerId != 0 || !loc.Mine) continue;
                if (!string.Equals(loc.Channel, channel, StringComparison.Ordinal)) continue;
                if (Math.Abs(loc.TimestampMs - serverTs) > ReconcileWindowMs) continue;
                if (!IsInLocalTable(loc)) continue;
                hit = rec;
                break;
            }
            if (hit != null)
            {
                var loc = hit.LocalMessage;
                ApplyServerFields(loc, wire, serverTs, hit.OpId, channel, groupId);
                hit.Acked = true;
                hit.LocalMessage = loc;
                if (!hit.Counted) { hit.Counted = true; ChatSend.NoteCloudSendLanded(hit.RawText); }
                Debug.Log(LogPrefix + "己方历史回声对账：本地回退回显升级为服务端消息 channel=" + channel + " id=" + wire.id + " opId=" + hit.OpId + "（不追加新行）");
                return true;
            }

            // (b) 已落盘的回退行（上次进程的不确定失败；ClientOpId 非空、ServerId=0、同频道、在时间窗内且文本一致）
            var all = SocialData.ChatMessages;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m == null || !m.Mine || m.ServerId != 0) continue;
                if (!string.Equals(m.Channel, channel, StringComparison.Ordinal)) continue;
                if (alliance && !string.IsNullOrEmpty(m.AllianceId) && !string.Equals(m.AllianceId, groupId, StringComparison.Ordinal)) continue;
                if (string.IsNullOrEmpty(m.ClientOpId)) continue;
                if (!string.Equals(NormText(m.Text), norm, StringComparison.Ordinal)) continue;
                if (Math.Abs(m.TimestampMs - serverTs) > ReconcileWindowMs) continue;

                string opId = m.ClientOpId;
                ApplyServerFields(m, wire, serverTs, opId, channel, groupId);
                var rec = FindOutboxByOpId(opId);
                if (rec != null)
                {
                    rec.Acked = true;
                    rec.LocalMessage = m;
                    if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
                }
                Debug.Log(LogPrefix + "己方历史回声对账：已落盘的回退回显升级为服务端消息 channel=" + channel + " id=" + wire.id + " opId=" + opId + "（不追加新行）");
                return true;
            }
            return false;
        }

        static SocialData.ChatMessage BuildFromWire(ChatWireMessage wire, string channel, string groupId, bool mine, string opId, long serverTs, OutgoingSend rec)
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
            bool alliance = string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal);
            string aid = "";
            if (alliance) aid = wire != null && !string.IsNullOrEmpty(wire.allianceId) ? wire.allianceId : (rec != null && !string.IsNullOrEmpty(rec.AllianceId) ? rec.AllianceId : (groupId ?? ""));
            return new SocialData.ChatMessage
            {
                Type = SocialData.ChatMessage.TypeMessage,
                Channel = channel,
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
                Source = SocialData.ChatMessage.SourceCloud,      // 🔶 会话454：服务端回执/历史来源（云在线接管时可见）
                AllianceId = alliance ? aid : null,
            };
        }

        static void ApplyServerFields(SocialData.ChatMessage local, ChatWireMessage wire, long serverTs, string opId, string channel, string groupId)
        {
            if (local == null || wire == null) return;
            bool alliance = string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal);
            local.Type = SocialData.ChatMessage.TypeMessage;
            local.Channel = channel;
            local.Sender = string.IsNullOrEmpty(wire.senderName) ? (local.Sender ?? "") : wire.senderName;
            local.PlayerId = string.IsNullOrEmpty(wire.senderPid) ? (string.IsNullOrEmpty(local.PlayerId) ? OwnPid() : local.PlayerId) : wire.senderPid;
            local.Text = wire.text ?? local.Text ?? "";
            local.TimestampMs = serverTs > 0 ? serverTs : local.TimestampMs;
            local.Time = "";
            local.Mine = true;
            local.ServerId = wire.id;
            local.Source = SocialData.ChatMessage.SourceCloud;    // 🔶 会话454：回退回显行就地升级为服务端消息（云来源）
            if (alliance) local.AllianceId = !string.IsNullOrEmpty(wire.allianceId) ? wire.allianceId : (string.IsNullOrEmpty(groupId) ? local.AllianceId : groupId);
            else local.AllianceId = null;
            if (!string.IsNullOrEmpty(opId)) local.ClientOpId = opId;
            if (string.IsNullOrEmpty(local.AvatarArt)) local.AvatarArt = ProfileData.AvatarArt;
        }

        // ============================================================ 发送 chat.send（Global / Alliance）

        /// <summary>ChatSend.Send 的云端分叉：仅云在线 + 该频道此刻归云接管 + 非空模板时受理（异步）。返回 true = 已交给本桥（回执/失败回退由本桥收口）；
        /// false = 不归云端（离线/降级/未启用 / Alliance 但不在当前云联盟 overlay / 参数不全 / 超长）⇒ 调用方继续既有本地 TryPost 路径，逐字不变。</summary>
        public static bool TryBeginSend(ChatPanel win, string channel, string text, SocialData.ChatMessage localTemplate)
        {
            if (win == null) return false;
            return TryBeginSendOnChannel(channel, text, localTemplate);
        }

        /// <summary>🔶 会话454 · 发送派发的核心（同一份逻辑；不依赖窗口实例，自检/诊断可直接调）。</summary>
        public static bool TryBeginSendOnChannel(string channel, string text, SocialData.ChatMessage localTemplate)
        {
            if (!AccountGuestPolicy.ChatAllowed) return false;   // 🆕 会话462：游客不发云消息（ChatSend.Send 外层已拒；自检/直调兜底）
            if (localTemplate == null) return false;
            string ch = CanonicalChannel(channel);
            if (ch == null) return false;                                     // 未知频道 ⇒ 不归云
            // 与既有本地写口同一道长度闸（ChatSend.CharLimit = 200）：超长由 ChatSend 原路径 TryPost 拒收 too_long、返回 false、保留输入，
            // 不在云端「先受理再被服务端 400」⇒ 云在线时超长发送的同步语义与离线一致。
            if (!string.IsNullOrEmpty(text) && text.Length > ChatSend.CharLimit) return false;
            bool online;
            try { online = IsCloudOnline; } catch (Exception) { online = false; }
            if (!online) return false;
            if (!IsChannelCloudActive(ch)) return false;                       // Alliance：无当前云盟 / overlay 无效 ⇒ 走本地旧路径；Global 在线即归云
            string allyGid = ch == SocialCloudChannels.Alliance ? CloudAllianceGroupId() : "";
            if (ch == SocialCloudChannels.Alliance && allyGid.Length == 0) return false;

            long now = WallMs();
            var rec = new OutgoingSend
            {
                OpId = "wfchat-" + Guid.NewGuid().ToString("N"),   // 1..80 可打印字符；每条消息唯一
                OwnerPid = OwnPid(),
                Channel = ch,                                      // 🔶 会话454：按实际频道发（Alliance ⇒ 服务端按发送者当前所在盟入桶）
                AllianceId = allyGid,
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

            Debug.Log(LogPrefix + "chat.send → opId=" + rec.OpId + " channel=" + rec.Channel + " len=" + rec.RawText.Length + "（异步受理；回执前不写本地表）");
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

            string channel = rec.Channel ?? SocialCloudChannels.Global;
            bool alliance = string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal);
            // 🔶 会话454：Alliance 回执的 allianceId 以服务端为准（缺省回落发送时 overlay 的盟）；Global 恒空。
            string groupId = alliance ? (!string.IsNullOrEmpty(wire.allianceId) ? wire.allianceId : (rec.AllianceId ?? "")) : "";
            long ts = WireTimestamp(wire, now);
            if (wire.channel != null && wire.channel.Length > 0 && !string.Equals(wire.channel, channel, StringComparison.Ordinal))
            {
                // 请求的是 channel，服务端却回别的频道：不认（按不确定失败回退；历史只并本频道）
                FallbackSend(rec, "ack_channel_mismatch:" + wire.channel, 0, true);
                return;
            }

            var existing = FindLocalByServerId(wire.id, channel);
            if (existing == null) existing = FindLocalByOpId(rec.OpId);
            if (existing != null)
            {
                // 已被历史回声先行并入 / 之前对账过：只补字段，不追加
                ApplyServerFields(existing, wire, ts, rec.OpId, channel, groupId);
                rec.Acked = true;
                rec.LocalMessage = existing;
                if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
                SendAckCount++;
                try { SocialOfflineStore.ImportCloudChat(channel, null, true); } catch (Exception e) { Debug.LogWarning(LogPrefix + "回执更新落盘异常：" + e.GetType().Name); }
                Debug.Log(LogPrefix + "chat.send 回执命中已有行（不重复追加）opId=" + rec.OpId + " channel=" + channel + " id=" + wire.id + " replay=" + (idempotentReplay ? "1" : "0"));
                return;
            }

            var loc = rec.LocalMessage;
            if (loc != null && IsLocalOwnEchoCandidate(loc, wire, ts, channel))
            {
                // 看门狗先回退、回执迟到（或失败回退后重试成功）：把本机回显就地升级为服务端消息
                ApplyServerFields(loc, wire, ts, rec.OpId, channel, groupId);
                rec.Acked = true;
                if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
                SendAckCount++;
                try { SocialOfflineStore.ImportCloudChat(channel, null, true); } catch (Exception e) { Debug.LogWarning(LogPrefix + "回执升级落盘异常：" + e.GetType().Name); }
                Debug.Log(LogPrefix + "chat.send 迟到/重试回执：本机回显升级为服务端消息 opId=" + rec.OpId + " channel=" + channel + " id=" + wire.id + " replay=" + (idempotentReplay ? "1" : "0"));
                return;
            }

            var msg = BuildFromWire(wire, channel, groupId, true, rec.OpId, ts, rec);
            var fresh = new List<SocialData.ChatMessage>(1) { msg };
            rec.Acked = true;
            rec.LocalMessage = msg;
            int added = 0;
            if (!rec.Counted) { rec.Counted = true; ChatSend.NoteCloudSendLanded(rec.RawText); }
            SendAckCount++;
            try { added = SocialOfflineStore.ImportCloudChat(channel, fresh, false); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "回执并入本地表异常：" + e.GetType().Name); }
            if (added > 0) HistoryImportedCount += added;
            Debug.Log(LogPrefix + "chat.send 回执成功 opId=" + rec.OpId + " channel=" + channel + " id=" + wire.id + " added=" + added + " replay=" + (idempotentReplay ? "1" : "0")
                      + "（按服务端 senderName/senderPid/ts 并入本地表）");
        }

        static bool IsLocalOwnEchoCandidate(SocialData.ChatMessage loc, ChatWireMessage wire, long serverTs, string channel)
        {
            if (loc == null || wire == null) return false;
            if (loc.ServerId != 0 || !loc.Mine) return false;
            if (!string.Equals(loc.Channel, channel, StringComparison.Ordinal)) return false;
            if (!string.Equals(NormText(loc.Text), NormText(wire.text), StringComparison.Ordinal)) return false;
            if (Math.Abs(loc.TimestampMs - serverTs) > ReconcileWindowMs) return false;
            return IsInLocalTable(loc);
        }

        /// <summary>云端发送失败/未确认的统一收口：不声称成功，回退既有本地 TryPost 回显 + 离线风格提示。幂等（同记录只回退一次）。
        /// 🔶 会话454：回退落在 `rec.Channel`（Global / Alliance），标 `Source=SourceCloudFallback`（云在线接管期间仍画出来，是本机回显不是服务端消息）。</summary>
        static void FallbackSend(OutgoingSend rec, string why, int http, bool ambiguous)
        {
            if (rec == null || rec.FallbackDone) return;
            rec.FallbackDone = true;
            rec.FallbacksSeen++;
            // 🔶 会话469：跨账号隔离 —— 发送未确认期间登出/401/换号（运行时会话身份 pid 已不是发送者）⇒ ⛔ 不把旧账号的回退行写进共用聊天表
            //   （否则新账号在线云视图会把 Source=CloudFallback 当本账号消息画出来）；只如实提示并记数。同一账号的降级仍保留 pid ⇒ 正常走下方本机回显。
            string curPid = "";
            try { var stNow = SocialCloudRuntime.Status; curPid = stNow != null ? (stNow.Pid ?? "") : ""; } catch (Exception) { curPid = ""; }
            if (!string.IsNullOrEmpty(rec.OwnerPid) && !string.Equals(curPid, rec.OwnerPid, StringComparison.Ordinal))
            {
                SessionChangedDropCount++;
                SendFallbackCount++;
                string dropNotice = SessionChangedDropNotice;
                ChatPanel.LastOfflineNotice = dropNotice;
                try { MessageToast.Show(dropNotice, false); } catch (Exception) { }
                Debug.LogWarning(LogPrefix + "chat.send 未获云端确认（channel=" + (rec.Channel ?? "") + "，" + why + " http=" + http + "）且登录态已切换（发送者 pid=" + rec.OwnerPid + " 当前 pid=" + (curPid.Length == 0 ? "<无>" : curPid)
                                  + "）⇒ 不回显到共用聊天表、不参与当前账号对账；已提示：" + dropNotice);
                return;
            }
            long now = WallMs();
            string channel = rec.Channel ?? SocialCloudChannels.Global;
            bool alliance = string.Equals(channel, SocialCloudChannels.Alliance, StringComparison.Ordinal);

            var msg = rec.EchoTemplate;
            if (msg == null)
            {
                msg = new SocialData.ChatMessage
                {
                    Type = SocialData.ChatMessage.TypeMessage,
                    Channel = channel,
                    Sender = ProfileData.PlayerName,
                    Mine = true,
                    AvatarArt = ProfileData.AvatarArt,
                    Text = rec.RawText,
                    TimestampMs = now,
                };
            }
            msg.Channel = channel;
            msg.ServerId = 0;
            msg.Source = SocialData.ChatMessage.SourceCloudFallback;      // 🔶 会话454：云发送失败的本机回退回显（不是服务端消息；离线后照旧算本地历史）
            msg.AllianceId = alliance ? (rec.AllianceId ?? "") : null;
            // 🔶 只有「不确定是否已入库」的回退才保留 opId：历史轮询里同文本的己方回声据此就地升级；确定失败（4xx/429/未认证）不参与对账。
            msg.ClientOpId = ambiguous ? rec.OpId : null;
            if (msg.TimestampMs <= 0) msg.TimestampMs = now;

            bool posted = false;
            string reject = "";
            try
            {
                var res = SocialOfflineStore.TryPost(channel, msg);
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
            Debug.LogWarning(LogPrefix + "chat.send 未获云端确认（channel=" + channel + "，" + why + " http=" + http + "）⇒ 回退既有本地 TryPost 回显 posted=" + (posted ? "1" : "0")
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
            _activeChannel = "";
            _activeGroupId = "";
            _viewKey = null;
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
            SendDispatchCount = 0; SendAckCount = 0; SendFallbackCount = 0; SessionChangedDropCount = 0;
            TranslateRequestCount = 0; TranslateFailCount = 0; TranslateSuccessCount = 0;
            ReportDispatchCount = 0; ReportOkCount = 0; ReportFailCount = 0;
        }
    }
}
