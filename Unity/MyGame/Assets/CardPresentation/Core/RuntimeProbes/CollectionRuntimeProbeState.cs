// CollectionRuntimeProbeState.cs — 会话446 · B 域专用「只读领域状态 / 持久化」探针（DeckPersistenceStateProbe 的复刻实现）
//
// 解决什么：通用 ShellRuntimeProbe 只看 UI 节点；「当前打开哪扇窗/哪页签、卡组名/卡牌列表/张数/脏标记/最近保存结果、
//           CardProgress 等级、金币/每日/锻造/战役进度、哪些落了盘」都不是节点属性。本探针只读采集到独立文件
//           <WF_RUNTIME_DIR>/domain_state_collection.jsonl（schema = wf-domain-state/1，UTF-8 无 BOM、LF、invariant 数字）。
// 门控：WF_RUNTIME_DIR 非空（与 ShellRuntimeProbe 同一把闸）；未设 ⇒ 不建对象、不建文件、不读任何产品状态。
//   WF_RUNTIME_SCENARIO 可选只记 meta；WF_RUNTIME_STATE_MS 全量快照周期（默认 500ms，>=50）；WF_RUNTIME_STATE_LOGS=0 可关日志旁听。
// 输出行：
//   meta（首行）：schema/side=replica/probe/domain/origins[]/read_only_sources[]/notes
//   state：周期 periodic / 状态跳变 transition / 旁路控制 collection_control.jsonl 的 {"cmd":"state","name":"..."}；
//          含 windows / collection / card_detail / deck_editor / card_progress / wallet / daily / forge / campaign / storage / probe
//   deck_event：轻量状态跳变（notice_changed / dirty_changed / tab_changed / editor_attached / editor_detached）
//   log：旁听到的 B 域产品日志（允许前缀；[Deck] 保存结果也在这里；只读，不拦不改）
//   ack/error：旁路控制回执/坏行
// 只读边界（🔴 重要）：
//   · 不调任何 setter / 保存 / 领取 / 购买 / 写法。只调公开 getter/字段；CardProgress 私有字典、Wallet._loaded、CardProgress.SavePath 用反射读原值，
//     不触发它们的懒加载；Wallet.Of 只在已加载时对顶栏已知键取值（与 UI 同源的只读读取）。
//   · DeckEditorState.Validate()/VisibleCards()/CostCurve() 是纯计算读取（不改状态）；如产品日后改成有副作用由设计评审拦。
//   · 读文件只做 FileInfo/只读 FileStream 算 FNV 指纹，不写/不创建/不删除任何存档。
//   · 日志旁听 Application.logMessageReceived 只存 B 域前缀（[Deck] 等），最多 600 字/行；不改日志、不拦异常。
// 数据来源边界（哪些是原版真值、哪些是复刻自建/纯内存 —— 逐域写进每条 state 的 origin 字段）：
//   collection UI / 卡牌详情 UI：原版结构 + 复刻本地数据；CardProgress（卡牌拥有/等级/万能卡/异画）是复刻对原版服务端 Inventory/CardTier 的本地适配（数值表多为自定）；
//   DeckLibrary/PlayerDeck：本地卡组存档（WarpforgeDecks.json）；保存成功/失败结果：UiLastSay / [Deck] 日志 / 库 LastError / 窗口关闭；
//   Wallet：🔶 自建本地账本（SaveCenter key "_ours_Wallet"，起始 2000）；Daily：🔶 自建数据（部分落 DailyData.StorePath，部分纯内存）；
//   Forge：🔶 自建 + 纯内存（ForgeData 无落盘，重启归零）；Campaign：UM 47 节点表为原版真表+本地进度，其余 12 阵营节点/点数规则🔶自选；
//   CardProgress 初值/升级费用/万能卡 99 等为复刻口径，不是原版线上真值 ⇒ 只能复刻 L2，不与原版运行数值对拍。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using RuleEngine;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>B 域只读领域状态/持久化探针（DeckPersistenceStateProbe 的复刻侧；默认休眠）。</summary>
    [DefaultExecutionOrder(32100)]
    public sealed class CollectionDeckPersistenceStateProbe : MonoBehaviour
    {
        public const string Schema = "wf-domain-state/1";
        public const string Domain = "collection_deck_reward";
        public const string ProbeName = "CollectionDeckPersistenceStateProbe/1";
        public const string FileName = "domain_state_collection.jsonl";
        public const string ControlName = "collection_control.jsonl";

        static readonly string[] LogPrefixes = { "[Deck]", "[DeckLibrary]", "[DeckStore]", "[Collection]", "[CardDetail]", "[CardProgress]", "[Rewards]", "[Forge]", "[Campaign]", "[Daily", "[Wallet]", "[SaveCenter]" };

        static CollectionDeckPersistenceStateProbe _instance;
        StreamWriter _w;
        bool _enabled; bool _closed;
        string _dir, _scenario;
        string _ctlPath; long _ctlOffset; readonly List<byte> _ctlPending = new List<byte>();
        double _intervalMs = 500.0;
        double _nextFullAt;
        int _seq; int _stateCount;
        string _controlName = "";
        bool _forceSnapshot;
        bool _logHooked;

        readonly object _logGate = new object();
        readonly List<Dictionary<string, object>> _pendingLogs = new List<Dictionary<string, object>>();

        // 轻状态（逐帧读，跳变时写事件）
        bool _hadInst;
        string _lastNotice;
        bool _lastDirty;
        int _lastTab = -1;
        string _fastSig = "";
        string _lastDeckLog;
        double _lastDeckLogMs;
        string _lastDeckNoticeFromLog;
        string _lastNoticeObserved;
        double _lastNoticeObservedMs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            try
            {
                if (_instance != null) return;
                if (string.IsNullOrEmpty(CollectionProbeIo.Env("WF_RUNTIME_DIR"))) return;
                var go = new GameObject("~CollectionDeckPersistenceStateProbe");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<CollectionDeckPersistenceStateProbe>();
            }
            catch { }
        }

        void Awake()
        {
            if (_instance != null && _instance != this) { try { Destroy(this); } catch { } return; }
            _instance = this;
            try
            {
                _dir = CollectionProbeIo.Env("WF_RUNTIME_DIR");
                if (string.IsNullOrEmpty(_dir)) return;
                _scenario = CollectionProbeIo.Env("WF_RUNTIME_SCENARIO") ?? "";
                double ms; if (double.TryParse(CollectionProbeIo.Env("WF_RUNTIME_STATE_MS") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out ms) && ms >= 50.0) _intervalMs = ms;
                Directory.CreateDirectory(_dir);
                _ctlPath = Path.Combine(_dir, ControlName);
                _w = new StreamWriter(Path.Combine(_dir, FileName), false, new UTF8Encoding(false));
                _w.NewLine = "\n"; _w.AutoFlush = true;
                _enabled = true;
                if (CollectionProbeIo.Env("WF_RUNTIME_STATE_LOGS") != "0")
                {
                    try { Application.logMessageReceived += OnLog; _logHooked = true; } catch { }
                }
                WriteMeta();
                _nextFullAt = 0.0; // 首帧 Update 立即写一条 startup 全量
            }
            catch (Exception e)
            {
                _enabled = false;
                try { Debug.LogWarning("[CollectionDeckPersistenceStateProbe] 初始化失败（探针关闭，不影响游戏）：" + e.Message); } catch { }
                CloseQuiet();
            }
        }

        void OnApplicationQuit() { FlushLogs(); CloseQuiet(); }
        void OnDestroy()
        {
            FlushLogs(); CloseQuiet();
            if (_instance == this) _instance = null;
        }

        void CloseQuiet()
        {
            if (_closed) return;
            _closed = true; _enabled = false;
            if (_logHooked) { try { Application.logMessageReceived -= OnLog; } catch { } _logHooked = false; }
            try { if (_w != null) { _w.Flush(); _w.Dispose(); } } catch { }
            _w = null;
        }

        void WriteLine(string line)
        {
            if (_w == null) return;
            try { _w.WriteLine(line); } catch { }
        }

        static T G<T>(Func<T> f, T fallback) { try { return f(); } catch { return fallback; } }

        void WriteMeta()
        {
            var meta = CollectionProbeIo.Obj(
                "schema", Schema, "kind", "meta", "side", "replica", "probe", ProbeName, "probeVersion", 1,
                "domain", Domain, "scenario", _scenario, "utc", CollectionProbeIo.IsoNow(), "utc_ms", CollectionProbeIo.UtcMs(),
                "t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()), "app_time_s", CollectionProbeIo.Dbl(Time.time), "frame", Time.frameCount,
                "unity", Application.unityVersion, "platform", Application.platform.ToString(),
                "state_interval_ms", _intervalMs, "logs_listened", _logHooked,
                "output", CollectionProbeIo.Obj("state_file", FileName, "control_file", ControlName, "separate_from", "runtime_trace.jsonl / interaction_trace.jsonl"),
                "control", "append {\"seq\":N,\"cmd\":\"state|ping|stop\",\"name\":\"checkpoint\"} to collection_control.jsonl (optional; not written by wf_runtime_run.py yet)",
                "origins", new List<object> {
                    CollectionProbeIo.Obj("area", "collection / card_detail UI", "origin", "original_structure", "persistence", "复刻本地数据（CardProgress 本地适配原版服务端库存）"),
                    CollectionProbeIo.Obj("area", "card_progress", "origin", "replica_adaptation_of_server_inventory", "persistence", "WarpforgeCardLevels.json / SaveCenter；初值/费用/万能卡数量为复刻口径"),
                    CollectionProbeIo.Obj("area", "deck_editor / deck_library", "origin", "replica_local_save", "persistence", "WarpforgeDecks.json（DeckStore.Path）；未保存改动只活在 DeckEditorState 副本"),
                    CollectionProbeIo.Obj("area", "wallet", "origin", "self_designed_local_ledger", "persistence", "SaveCenter key _ours_Wallet；起始 2000；🔶 自己设计（非原版）"),
                    CollectionProbeIo.Obj("area", "daily", "origin", "self_designed_local_data", "persistence", "部分落 DailyData.StorePath，部分纯内存（周常/连登等）；🔶 自己设计（非原版）"),
                    CollectionProbeIo.Obj("area", "forge", "origin", "self_designed_memory_only", "persistence", "ForgeData 纯内存，无落盘；重启归零；🔶 自己设计（非原版）"),
                    CollectionProbeIo.Obj("area", "campaign", "origin", "mixed_original_table_and_self_designed", "persistence", "Ultramarines 47 节点为原版真表；其余 12 阵营/点数规则🔶自选；进度本地 SaveCenter"),
                    CollectionProbeIo.Obj("area", "rewards UI (Missions/Forge/Campaign)", "origin", "original_structure_partly_self_designed", "persistence", "前三页结构照原版；DailyStreak 页/弹窗为🔶自建")
                },
                "read_only_sources", new List<object> {
                    "WindowsManager.Instance.openWindows/currentWindow/popUpWindow/BaseMenu + GameWindow.CurrentState/IsOpen + GameWindowWithTabs.CurrentTab/tabButtons.CurrentVisualIndex",
                    "CollectionWindow public fields/getters (CardsCells, CosmoCells, StyleCells, DeckCells, CardsScroll/DeckScroll/CosmoScroll/StyleScroll/FilterScroll, DrawerSlide/DrawerSettled, filters...); read-only reflection of private static _cardsState/_cosmoState/_stylesState (NOT the lazy-creating CardsState/CosmoState/StylesState getters)",
                    "CardDetailPopup.LastOpened/GetOpenWindow public fields (Card/SlotCount/SlotDef/IsSwapping/AltStyleIndex/CraftConfirmPopup/LevelUpEffect/...)",
                    "DeckRuntime.Instance public getters (State/Library/DeckDirty/ActiveTab/UiLastSay/UiEditKind/NameEditing/NameBuffer/scroll px/drag flags/...); reflection read-only _newDeck",
                    "CardProgress public PersistOn/OverridePath/Owned/Level/CanUpgrade; reflection read-only private _owned/_lvl/_wild/_loaded/SavePath (不触发懒加载)",
                    "TopBar.LastBuilt.Counters (public CounterRef list) + Wallet.Of/Gold (仅已加载)",
                    "DailyData / ForgeData / CampaignData public static read-only getters",
                    "SaveCenter public StoreOn/RootDir/OverrideRoot/LastWriteOk/LastWriteError/PathOf/CurrentVersion/Exists; DeckStore.Path; readonly file digest (FNV-1a 64)",
                    "Application.logMessageReceived (B 域日志前缀旁听，只读)"
                },
                "notes", "只读；不改状态、不保存/领取；周期+跳变全量 state；独立于 wf-runtime-trace/1；只做复刻运行时证据（原版侧对应状态多在服务器/离线 mod 不可作 vanilla）"
            );
            WriteLine(CollectionProbeJson.Serialize(meta));
        }

        // ============================================================ 日志旁听
        void OnLog(string condition, string stackTrace, LogType type)
        {
            try
            {
                if (string.IsNullOrEmpty(condition)) return;
                bool keep = false;
                for (int i = 0; i < LogPrefixes.Length; i++) { if (condition.StartsWith(LogPrefixes[i], StringComparison.Ordinal)) { keep = true; break; } }
                if (!keep) return;
                string msg = condition.Replace("\r", " ").Replace("\n", " ");
                if (msg.Length > 600) msg = msg.Substring(0, 600) + "…";
                lock (_logGate)
                {
                    if (_pendingLogs.Count < 4000)
                    {
                        _pendingLogs.Add(CollectionProbeIo.Obj("t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()), "app_time_s", CollectionProbeIo.Dbl(Time.time),
                            "frame", Time.frameCount, "utc_ms", CollectionProbeIo.UtcMs(), "log_type", type.ToString(), "msg", msg));
                    }
                }
            }
            catch { }
        }

        void FlushLogs()
        {
            if (!_logHooked) return;
            List<Dictionary<string, object>> batch = null;
            lock (_logGate)
            {
                if (_pendingLogs.Count == 0) return;
                batch = new List<Dictionary<string, object>>(_pendingLogs);
                _pendingLogs.Clear();
            }
            for (int i = 0; i < batch.Count; i++)
            {
                var e = batch[i];
                _seq++;
                var d = new Dictionary<string, object>();
                d["schema"] = Schema; d["kind"] = "log"; d["domain"] = Domain; d["probe"] = ProbeName; d["seq"] = _seq;
                foreach (var kv in e) d[kv.Key] = kv.Value;
                string msg = e["msg"] as string ?? "";
                if (msg.StartsWith("[Deck] ", StringComparison.Ordinal))
                {
                    string notice = msg.Substring(7).Trim();
                    _lastDeckLog = msg;
                    _lastDeckLogMs = e["t_ms"] as double? ?? 0.0;
                    if (notice.Length > 0) _lastDeckNoticeFromLog = notice;
                }
                WriteLine(CollectionProbeJson.Serialize(d));
            }
        }

        // ============================================================ 旁路控制（可选）
        void PollControl()
        {
            if (string.IsNullOrEmpty(_ctlPath)) return;
            long len;
            try { var fi = new FileInfo(_ctlPath); if (!fi.Exists) return; len = fi.Length; } catch { return; }
            if (len < _ctlOffset) { _ctlOffset = 0; _ctlPending.Clear(); }
            if (len == _ctlOffset) return;
            try
            {
                using (var fs = new FileStream(_ctlPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    fs.Seek(_ctlOffset, SeekOrigin.Begin);
                    var buf = new byte[4096]; int n;
                    while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                    {
                        for (int i = 0; i < n; i++)
                        {
                            byte b = buf[i];
                            if (b == (byte)'\n')
                            {
                                if (_ctlPending.Count > 0)
                                {
                                    string line = Encoding.UTF8.GetString(_ctlPending.ToArray()).Trim();
                                    _ctlPending.Clear();
                                    HandleControl(line);
                                    if (_closed) return;
                                }
                            }
                            else if (b != (byte)'\r')
                            {
                                _ctlPending.Add(b);
                                if (_ctlPending.Count > 65536) _ctlPending.Clear();
                            }
                        }
                    }
                    _ctlOffset = fs.Position;
                }
            }
            catch (IOException) { }
            catch { }
        }

        static string ExtractJsonString(string line, string key)
        {
            if (string.IsNullOrEmpty(line)) return null;
            string pat = "\"" + key + "\"";
            int i = line.IndexOf(pat, StringComparison.Ordinal);
            if (i < 0) return null;
            int c = line.IndexOf(':', i + pat.Length);
            if (c < 0) return null;
            int q = line.IndexOf('"', c + 1);
            if (q < 0) return null;
            var sb = new StringBuilder();
            for (int k = q + 1; k < line.Length; k++)
            {
                char ch = line[k];
                if (ch == '"') return sb.ToString();
                if (ch == '\\' && k + 1 < line.Length) { k++; sb.Append(line[k]); continue; }
                sb.Append(ch);
            }
            return sb.ToString();
        }

        void HandleControl(string line)
        {
            string cmd = (ExtractJsonString(line, "cmd") ?? "").Trim().ToLowerInvariant();
            if (cmd == "state")
            {
                _controlName = ExtractJsonString(line, "name") ?? "state";
                _forceSnapshot = true;
            }
            else if (cmd == "ping")
            {
                _seq++;
                WriteLine(CollectionProbeJson.Serialize(CollectionProbeIo.Obj("schema", Schema, "kind", "ack", "domain", Domain, "probe", ProbeName, "seq", _seq, "cmd", "ping", "ok", true, "t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()))));
            }
            else if (cmd == "stop")
            {
                _seq++;
                WriteLine(CollectionProbeJson.Serialize(CollectionProbeIo.Obj("schema", Schema, "kind", "ack", "domain", Domain, "probe", ProbeName, "seq", _seq, "cmd", "stop", "ok", true, "t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()))));
                CloseQuiet();
            }
            else
            {
                _seq++;
                WriteLine(CollectionProbeJson.Serialize(CollectionProbeIo.Obj("schema", Schema, "kind", "error", "domain", Domain, "probe", ProbeName, "seq", _seq, "code", "unknown_cmd", "msg", cmd, "t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()))));
            }
        }

        // ============================================================ 主循环
        void Update()
        {
            if (!_enabled || _closed) return;
            try
            {
                PollControl();
                if (_closed) return;
                FlushLogs();
                FastWatch();
                double nowS = Time.realtimeSinceStartup;
                if (_forceSnapshot || nowS >= _nextFullAt)
                {
                    string reason = _forceSnapshot ? "transition" : (_stateCount == 0 ? "startup" : "periodic");
                    WriteState(reason);
                    _forceSnapshot = false;
                    _nextFullAt = nowS + _intervalMs / 1000.0;
                }
            }
            catch (Exception e)
            {
                _seq++;
                WriteLine(CollectionProbeJson.Serialize(CollectionProbeIo.Obj("schema", Schema, "kind", "error", "domain", Domain, "probe", ProbeName, "seq", _seq, "code", "exception", "msg", e.GetType().Name + ": " + e.Message, "t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()))));
            }
        }

        void EmitDeckEvent(string type, params object[] kv)
        {
            _seq++;
            var d = CollectionProbeIo.Obj("schema", Schema, "kind", "deck_event", "type", type, "domain", Domain, "probe", ProbeName, "seq", _seq,
                "t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()), "app_time_s", CollectionProbeIo.Dbl(Time.time), "frame", Time.frameCount, "utc_ms", CollectionProbeIo.UtcMs());
            if (kv != null) for (int i = 0; i + 1 < kv.Length; i += 2) { string k = kv[i] as string; if (k != null) d[k] = kv[i + 1]; }
            WriteLine(CollectionProbeJson.Serialize(d));
            _forceSnapshot = true;
        }

        /// <summary>逐帧轻量观察（只读几个公开 getter）：编辑窗附加/拆离、脏标记、页签、提示语（含保存结果）以及窗口栈签名。</summary>
        void FastWatch()
        {
            DeckRuntime dr = null; try { dr = DeckRuntime.Instance; } catch { }
            bool present = dr != null && dr.Root != null;
            if (present != _hadInst)
            {
                EmitDeckEvent(present ? "editor_attached" : "editor_detached");
                _hadInst = present;
                if (!present) { _lastTab = -1; }
            }
            if (present)
            {
                bool dirty = G(() => dr.DeckDirty, false);
                int tab = G(() => dr.ActiveTab, -1);
                string notice = G(() => dr.UiLastSay, null);
                if (dirty != _lastDirty) { EmitDeckEvent("dirty_changed", "from", _lastDirty, "to", dirty, "notice", notice); _lastDirty = dirty; }
                if (tab != _lastTab) { EmitDeckEvent("tab_changed", "from", _lastTab, "to", tab); _lastTab = tab; }
                if (!string.Equals(notice ?? "", _lastNotice ?? "", StringComparison.Ordinal))
                {
                    if (!string.IsNullOrEmpty(notice) || !string.IsNullOrEmpty(_lastNotice))
                    {
                        EmitDeckEvent("notice_changed", "from", _lastNotice, "to", notice);
                        if (!string.IsNullOrEmpty(notice)) { _lastNoticeObserved = notice; _lastNoticeObservedMs = CollectionProbeIo.NowMs(); }
                    }
                    _lastNotice = notice;
                }
            }

            // 窗口栈 + 集合页签 + 详情卡（变化才快照）
            string sig;
            try
            {
                var sb = new StringBuilder(96);
                var wm = WindowsManager.Instance;
                if (wm != null)
                {
                    var list = wm.openWindows;
                    int n = list != null ? list.Count : 0;
                    sb.Append("n=").Append(n);
                    for (int i = 0; i < n; i++)
                    {
                        var w = list[i]; if (w == null) { sb.Append("|null"); continue; }
                        sb.Append('|').Append(w.GetType().Name).Append(':').Append(G(() => w.CurrentState.ToString(), "?"));
                        var g = w as GameWindowWithTabs; if (g != null) sb.Append(':').Append(G(() => g.CurrentTab.ToString(), "?")).Append(':').Append(G(() => g.tabButtons != null ? g.tabButtons.CurrentVisualIndex : -1, -1));
                    }
                    var cur = wm.currentWindow; sb.Append("|cur=").Append(cur != null ? cur.GetType().Name + ":" + G(() => cur.CurrentState.ToString(), "?") : "null");
                    var pop = wm.popUpWindow; sb.Append("|pop=").Append(pop != null ? pop.GetType().Name + ":" + G(() => pop.CurrentState.ToString(), "?") : "null");
                }
                var last = CardDetailPopup.LastOpened;
                sb.Append("|cd=").Append(last != null ? (G(() => last.Card != null ? last.Card.Id : null, null) ?? "?") + ":" + G(() => last.CurrentState.ToString(), "?") + ":" + G(() => last.SlotCount, -1) + ":" + G(() => last.IsSwapping, false) : "null");
                string s = sb.ToString();
                if (!string.Equals(s, _fastSig, StringComparison.Ordinal)) { _fastSig = s; if (_stateCount > 0) _forceSnapshot = true; }
            }
            catch { }
        }

        // ============================================================ 全量 state
        void WriteState(string reason)
        {
            _seq++; _stateCount++;
            var root = CollectionProbeIo.Obj(
                "schema", Schema, "kind", "state", "domain", Domain, "probe", ProbeName, "seq", _seq, "state_seq", _stateCount,
                "reason", reason, "name", _controlName, "scenario", _scenario,
                "t_ms", CollectionProbeIo.Dbl(CollectionProbeIo.NowMs()), "app_time_s", CollectionProbeIo.Dbl(Time.time), "frame", Time.frameCount, "utc_ms", CollectionProbeIo.UtcMs(),
                "scaled_dt_ms", CollectionProbeIo.Dbl(Time.deltaTime * 1000f), "unscaled_dt_ms", CollectionProbeIo.Dbl(Time.unscaledDeltaTime * 1000f), "time_scale", CollectionProbeIo.Dbl(Time.timeScale));
            root["windows"] = CaptureWindows();
            root["collection"] = CaptureCollection();
            root["card_detail"] = CaptureCardDetail();
            root["deck_editor"] = CaptureDeckEditor();
            root["card_progress"] = CaptureCardProgress();
            root["wallet"] = CaptureWallet();
            root["daily"] = CaptureDaily();
            root["forge"] = CaptureForge();
            root["campaign"] = CaptureCampaign();
            root["storage"] = CaptureStorage();
            root["probe"] = CollectionProbeIo.Obj(
                "state_interval_ms", _intervalMs, "state_count", _stateCount,
                "last_notice_polled", _lastNotice, "last_notice_observed", _lastNoticeObserved, "last_notice_observed_ms", _lastNoticeObservedMs > 0 ? (object)_lastNoticeObservedMs : null,
                "last_deck_log", _lastDeckLog, "last_deck_log_ms", _lastDeckLogMs > 0 ? (object)_lastDeckLogMs : null, "last_deck_notice_from_log", _lastDeckNoticeFromLog,
                "logs_hooked", _logHooked);
            WriteLine(CollectionProbeJson.Serialize(root));
            _controlName = "";
        }

        // ---------- windows
        Dictionary<string, object> WindowSummary(GameWindow w)
        {
            if (w == null) return null;
            Dictionary<string, object> d;
            try
            {
                d = CollectionProbeIo.Obj("class", w.GetType().Name, "name", w.gameObject != null ? w.gameObject.name : null,
                    "state", G(() => w.CurrentState.ToString(), null), "open", G(() => w.IsOpen(), false),
                    "active_in_hierarchy", w.gameObject != null && w.gameObject.activeInHierarchy);
                var g = w as GameWindowWithTabs;
                if (g != null)
                {
                    d["tab"] = G(() => g.CurrentTab.ToString(), null);
                    d["visual_tab_index"] = G(() => g.tabButtons != null ? g.tabButtons.CurrentVisualIndex : -1, -1);
                    d["tab_count"] = G(() => g.tabs != null ? g.tabs.Count : 0, 0);
                }
            }
            catch { d = CollectionProbeIo.Obj("class", w.GetType().Name, "error", "summary_failed"); }
            return d;
        }

        Dictionary<string, object> CaptureWindows()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm == null) return CollectionProbeIo.Obj("available", false);
                var open = new List<object>();
                var list = wm.openWindows;
                if (list != null) for (int i = 0; i < list.Count; i++) { var s = WindowSummary(list[i]); if (s != null) open.Add(s); }
                return CollectionProbeIo.Obj("available", true, "open_count", open.Count, "open", open,
                    "current", WindowSummary(wm.currentWindow), "popUp", WindowSummary(wm.popUpWindow), "baseMenu", WindowSummary(wm.BaseMenu));
            }
            catch (Exception e) { return CollectionProbeIo.Obj("available", true, "error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- 过滤/可见集合只读摘要
        static List<object> SortedStrings(HashSet<string> s)
        {
            var l = new List<string>();
            if (s != null) foreach (var x in s) l.Add(x);
            l.Sort(StringComparer.Ordinal);
            return CollectionProbeIo.Arr(l);
        }

        static List<object> SortedInts(HashSet<int> s)
        {
            var l = new List<int>();
            if (s != null) foreach (var x in s) l.Add(x);
            l.Sort();
            return CollectionProbeIo.Arr(l);
        }

        static Dictionary<string, object> FilterInfo(DeckEditorState st)
        {
            if (st == null) return null;
            try
            {
                DeckFilter f = st.Filter;
                return CollectionProbeIo.Obj("name", f.Name ?? "", "faction", f.Faction ?? "", "rarity", f.Rarity ?? "", "type", f.Type ?? "",
                    "cost", f.Cost, "cost_max", f.CostMax, "owned", f.Owned, "upgradable", f.Upgradable,
                    "factions", SortedStrings(f.Factions), "rarities", SortedStrings(f.Rarities), "types", SortedStrings(f.Types), "costs", SortedInts(f.Costs));
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        static Dictionary<string, object> VisibleInfo(DeckEditorState st, int headCount = 12)
        {
            if (st == null) return null;
            try
            {
                var list = st.VisibleCards();
                int n = list != null ? list.Count : 0;
                var head = new List<object>();
                var sb = new StringBuilder(n * 6 + 8);
                for (int i = 0; i < n; i++)
                {
                    string id = list[i] != null ? list[i].Id : "";
                    sb.Append(id).Append(',');
                    if (i < headCount) head.Add(id);
                }
                return CollectionProbeIo.Obj("count", n, "head_ids", head, "ids_fnv1a64", CollectionProbeIo.Fnv64Text(sb.ToString()));
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        static double? Num(float? v) { return v.HasValue ? CollectionProbeIo.Dbl(v.Value) : null; }

        // ---------- collection
        Dictionary<string, object> CaptureCollection()
        {
            CollectionWindow w = null;
            try { var wm = WindowsManager.Instance; if (wm != null) w = wm.GetOpenWindow<CollectionWindow>(); } catch { w = null; }
            if (w == null) return null;
            try
            {
                var d = CollectionProbeIo.Obj("origin", "original_structure_replica_local_data",
                    "window_state", G(() => w.CurrentState.ToString(), null), "open", G(() => w.IsOpen(), false), "active_in_hierarchy", w.gameObject.activeInHierarchy,
                    "current_tab", G(() => w.CurrentTab.ToString(), null),
                    "visual_tab_index", G(() => w.tabButtons != null ? w.tabButtons.CurrentVisualIndex : -1, -1));
                var pages = new Dictionary<string, object>();
                string[] pn = { "Select Deck Tab", "CardsTab", "Cardback Tab", "Alternate Art Tab" };
                for (int i = 0; i < pn.Length; i++)
                {
                    Transform pt = null; try { pt = w.tabHolder != null ? w.tabHolder.Find(pn[i]) : null; } catch { }
                    pages[pn[i]] = pt != null ? (object)CollectionProbeIo.Obj("exists", true, "active_self", pt.gameObject.activeSelf, "active_in_hierarchy", pt.gameObject.activeInHierarchy) : (object)CollectionProbeIo.Obj("exists", false);
                }
                d["pages"] = pages;

                // ⚠️ 只读私有静态字段，不调公开 CardsState/CosmoState/StylesState getter：那几个 getter 会懒建 DeckEditorState
                //    甚至 SeedCardsAllUnlocked/Load inventory（会提前改动产品态）。未建就如实 state_loaded=false、filter/visible=null。
                DeckEditorState cs = null; try { cs = CollectionProbeReflect.GetStatic(typeof(CollectionWindow), "_cardsState") as DeckEditorState; } catch { }
                var cards = CollectionProbeIo.Obj("built", G(() => w.CardsScroll != null, false),
                    "state_loaded", cs != null,
                    "visible", VisibleInfo(cs, 24), "filter", FilterInfo(cs),
                    "cell_count", G(() => w.CardsCells != null ? w.CardsCells.Count : -1, -1),
                    "cell_created_last_refresh", G(() => w.CardsCellCreatedLastRefresh, -1),
                    "created_last_refresh_for_style", G(() => w.StyleCellCreatedLastRefresh, -1),
                    "scroll_offset", Num(G<float?>(() => w.CardsScroll != null ? (float?)w.CardsScroll.Offset : null, null)),
                    "scroll_velocity", Num(G<float?>(() => w.CardsScroll != null ? (float?)w.CardsScroll.Velocity : null, null)),
                    "scroll_dragging", G(() => w.CardsScroll != null && w.CardsScroll.Dragging, false),
                    "scroll_max_offset", Num(G<float?>(() => w.CardsScroll != null ? (float?)w.CardsScroll.MaxOffset : null, null)),
                    "scroll_view_h", Num(G<float?>(() => w.CardsScroll != null ? (float?)w.CardsScroll.Viewport.H : null, null)),
                    "filters_open", G(() => w.FiltersOpen, false),
                    "filter_cell_count", G(() => w.FilterCellCount, -1),
                    "filter_scroll_offset", Num(G<float?>(() => w.FilterScroll != null ? (float?)w.FilterScroll.Offset : null, null)),
                    "drawer_slide", Num(G<float?>(() => (float?)w.DrawerSlide(1), null)), "drawer_settled", G(() => w.DrawerSettled(1), false),
                    "wildcard_counters", new List<object> { G(() => w.WildcardCounterTextForTest(0), null), G(() => w.WildcardCounterTextForTest(1), null), G(() => w.WildcardCounterTextForTest(2), null), G(() => w.WildcardCounterTextForTest(3), null) });
                d["cards"] = cards;

                DeckEditorState cos = null; try { cos = CollectionProbeReflect.GetStatic(typeof(CollectionWindow), "_cosmoState") as DeckEditorState; } catch { }
                d["cosmetics"] = CollectionProbeIo.Obj("cell_count", G(() => w.CosmoCells != null ? w.CosmoCells.Count : -1, -1),
                    "state_loaded", cos != null,
                    "scroll_offset", Num(G<float?>(() => w.CosmoScroll != null ? (float?)w.CosmoScroll.Offset : null, null)),
                    "scroll_velocity", Num(G<float?>(() => w.CosmoScroll != null ? (float?)w.CosmoScroll.Velocity : null, null)),
                    "filters_open", G(() => w.CosmoFiltersOpen, false), "filter_cell_count", G(() => w.CosmoFilterCellCount, -1),
                    "filter", FilterInfo(cos), "visible", VisibleInfo(cos, 12));

                DeckEditorState sty = null; try { sty = CollectionProbeReflect.GetStatic(typeof(CollectionWindow), "_stylesState") as DeckEditorState; } catch { }
                // ⚠️ 不调 w.ShownAltArts()/w.StyleVisibleCount：二者会触发 StylesState 懒建（并读异画表）；未建就 state_loaded=false。
                d["styles"] = CollectionProbeIo.Obj("cell_count", G(() => w.StyleCells != null ? w.StyleCells.Count : -1, -1),
                    "state_loaded", sty != null,
                    "style_index", G(() => w.StyleIndex, -1),
                    "scroll_offset", Num(G<float?>(() => w.StyleScroll != null ? (float?)w.StyleScroll.Offset : null, null)),
                    "scroll_velocity", Num(G<float?>(() => w.StyleScroll != null ? (float?)w.StyleScroll.Velocity : null, null)),
                    "filters_open", G(() => w.StyleFiltersOpen, false),
                    "drawer_slide", Num(G<float?>(() => (float?)w.DrawerSlide(3), null)), "drawer_settled", G(() => w.DrawerSettled(3), false),
                    "filter", FilterInfo(sty), "visible", VisibleInfo(sty, 12));

                d["decks"] = CollectionProbeIo.Obj("mode_page_shown", G(() => w.DeckModePageShown, false), "mode_filter", G(() => w.DeckModeFilter, -1),
                    "cell_count", G(() => w.DeckCellCount, -1),
                    "scroll_offset", Num(G<float?>(() => w.DeckScroll != null ? (float?)w.DeckScroll.Offset : null, null)),
                    "scroll_velocity", Num(G<float?>(() => w.DeckScroll != null ? (float?)w.DeckScroll.Velocity : null, null)),
                    "filters_open", G(() => w.DeckFiltersOpen, false), "fac_filter", G(() => w.DeckFacFilter, null), "name_filter", G(() => w.DeckNameFilter, null),
                    "drag_active", G(() => w.DeckDragActive, false), "drag_from_pos", G(() => w.DeckDragFromPos, -1),
                    "drawer_slide", Num(G<float?>(() => (float?)w.DrawerSlide(0), null)), "drawer_settled", G(() => w.DrawerSettled(0), false));
                return d;
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- card detail
        CardDetailPopup OpenDetail()
        {
            try
            {
                var wm = WindowsManager.Instance;
                var d = wm != null ? wm.GetOpenWindow<CardDetailPopup>() : null;
                if (d != null && d.gameObject.activeInHierarchy) return d;
                var last = CardDetailPopup.LastOpened;
                if (last != null && last.gameObject.activeInHierarchy && last.IsOpen()) return last;
            }
            catch { }
            return null;
        }

        Dictionary<string, object> CaptureCardDetail()
        {
            CardDetailPopup d = OpenDetail();
            if (d == null) return null;
            try
            {
                CardDef card = null; try { card = d.Card; } catch { }
                string id = card != null ? card.Id : null; string rarity = card != null ? card.Rarity : null; string cardType = card != null ? card.Type : null;
                var slots = new List<object>();
                int sc = G(() => d.SlotCount, 0);
                for (int i = 0; i < sc; i++)
                {
                    int si = i; CardDef def = null; try { def = d.SlotDef(si); } catch { }
                    slots.Add(CollectionProbeIo.Obj("slot", si, "id", def != null ? def.Id : null, "name", def != null ? def.Name : null, "rarity", def != null ? def.Rarity : null));
                }
                return CollectionProbeIo.Obj("origin", "original_structure_replica_local_progress", "state", G(() => d.CurrentState.ToString(), null), "open", G(() => d.IsOpen(), false),
                    "has_card", G(() => d.HasCard, false), "card_id", id, "card_name", card != null ? card.Name : null, "rarity", rarity,
                    "faction", card != null ? card.Faction : null, "card_type", card != null ? card.Type : null, "cost", card != null ? (object)card.Cost : null,
                    "slot_count", sc, "slots", slots, "front_id", G(() => d.FrontDef != null ? d.FrontDef.Id : null, null),
                    "is_swapping", G(() => d.IsSwapping, false), "lore_visible", G(() => d.LoreVisible, false), "shown_lore_len", G(() => d.ShownLore != null ? d.ShownLore.Length : 0, 0),
                    "alt_style_index", G(() => d.AltStyleIndex, -1), "alt_style_count", G(() => d.AltStyleCount, -1),
                    "owned", id != null && rarity != null ? G(() => CardProgress.Owned(id, rarity), -1) : -1,
                    "level", id != null ? G(() => CardProgress.Level(id), -1) : -1,
                    "can_upgrade", id != null && rarity != null ? G(() => CardProgress.CanUpgrade(id, rarity, cardType), false) : false,
                    "craft_confirm_open", G(() => d.CraftConfirmPopup != null, false), "upgrade_anim_locked", G(() => d.UpgradeAnimLocked, false),
                    "level_up_effect_present", G(() => d.LevelUpEffect != null, false),
                    "voice_last_file", G(() => d.LastVoiceFile, null));
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- deck editor
        static List<object> CopyStrings(IList<string> src)
        {
            var l = new List<object>();
            if (src != null) for (int i = 0; i < src.Count; i++) l.Add(src[i]);
            return l;
        }

        static List<object> CardCounts(IList<string> ids)
        {
            var order = new List<string>(); var map = new Dictionary<string, int>(StringComparer.Ordinal);
            if (ids != null) for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i] ?? ""; int c; if (!map.TryGetValue(id, out c)) { order.Add(id); c = 0; }
                map[id] = c + 1;
            }
            var l = new List<object>();
            for (int i = 0; i < order.Count; i++) l.Add(CollectionProbeIo.Obj("id", order[i], "count", map[order[i]]));
            return l;
        }

        static Dictionary<string, object> DeckSummary(PlayerDeck d)
        {
            if (d == null) return null;
            try
            {
                return CollectionProbeIo.Obj("name", d.Name, "deck_id", d.DeckId, "warlord_id", d.WarlordId, "defensive_id", d.DefensiveId,
                    "cardback_id", d.CardbackId, "game_mode", d.GameMode, "count", d.CardIds != null ? d.CardIds.Count : 0);
            }
            catch { return null; }
        }

        Dictionary<string, object> CaptureDeckEditor()
        {
            DeckRuntime dr = null; try { dr = DeckRuntime.Instance; } catch { }
            if (dr == null || dr.Root == null) return null;
            try
            {
                DeckEditorState st = null; try { st = dr.State; } catch { }
                DeckLibrary lib = null; try { lib = dr.Library; } catch { }
                PlayerDeck deck = null; try { deck = st != null ? st.Deck : null; } catch { }

                Dictionary<string, object> deckInfo = null;
                int deckCards = -1, deckWithHero = -1, maxDeck = -1, slotsLeft = -1;
                string validation = null;
                if (deck != null)
                {
                    var dd = CollectionProbeIo.Obj("name", deck.Name, "deck_id", deck.DeckId, "warlord_id", deck.WarlordId, "defensive_id", deck.DefensiveId,
                        "cardback_id", deck.CardbackId, "game_mode", deck.GameMode, "is_skirmish", G(() => deck.IsSkirmish, false),
                        "card_ids", CopyStrings(deck.CardIds), "card_entries", CardCounts(deck.CardIds));
                    deckInfo = dd;
                }
                if (st != null)
                {
                    deckCards = G(() => st.DeckCount, -1); maxDeck = G(() => st.MaxDeckCount, -1); slotsLeft = G(() => st.SlotsLeft, -1);
                    deckWithHero = G(() => st.DeckCardCount(true), -1);
                    validation = G(() => st.Validate().ToString(), null);
                }

                Dictionary<string, object> libInfo = null;
                var libDecks = new List<object>();
                if (lib != null)
                {
                    libInfo = CollectionProbeIo.Obj("count", G(() => lib.Count, -1), "current_index", G(() => lib.CurrentIndex, -1),
                        "last_error", G(() => lib.LastError, null), "last_load_issue", G(() => lib.LastLoadIssue.ToString(), null), "last_load_code", G(() => lib.LastLoadCode.ToString(), null));
                    try { var ds = lib.Decks; if (ds != null) for (int i = 0; i < ds.Count; i++) { var s = DeckSummary(ds[i]); if (s != null) { s["index"] = i; libDecks.Add(s); } } } catch { }
                }

                List<object> curve = null;
                try { int[] cc = st != null ? st.CostCurve() : null; if (cc != null) { curve = new List<object>(); for (int i = 0; i < cc.Length; i++) curve.Add(cc[i]); } } catch { }

                bool isNew = false; try { isNew = CollectionProbeReflect.GetField(dr, "_newDeck") != null; } catch { }

                var d = CollectionProbeIo.Obj("origin", "replica_local_save", "active_in_hierarchy", dr.Root.gameObject.activeInHierarchy,
                    "host_window_state", G(() => dr.HostWindow != null ? dr.HostWindow.CurrentState.ToString() : null, null),
                    "active_tab", G(() => dr.ActiveTab, -1), "deck", deckInfo,
                    "deck_count", deckCards, "deck_count_with_hero", deckWithHero, "max_deck_count", maxDeck, "slots_left", slotsLeft, "validation", validation,
                    "dirty", G(() => dr.DeckDirty, false), "new_deck_unsaved", isNew,
                    "edit_kind", G(() => dr.UiEditKind, -1), "name_editing", G(() => dr.NameEditing, false), "name_buffer", G(() => dr.NameBuffer, null),
                    "pool_count", G(() => st != null ? st.PoolCount : -1, -1), "pool_visible", VisibleInfo(st, 12), "filter", FilterInfo(st),
                    "cost_curve", curve, "cost_curve_visible", G(() => dr.UiCurveVisible, false),
                    "filters_open", G(() => dr.FiltersOpen, false), "filter_drawer_slide", Num(G<float?>(() => (float?)dr.FilterDrawerSlide, null)), "filter_drawer_interactive", G(() => dr.FilterDrawerInteractive, false),
                    "cosmo_filters_open", G(() => dr.CosmoFiltersOpen, false), "cosmo_filter_drawer_slide", Num(G<float?>(() => (float?)dr.CosmoFilterDrawerSlide, null)),
                    "scroll_pool_px", Num(G<float?>(() => (float?)dr.PoolScrollPx, null)), "scroll_pool_max_px", Num(G<float?>(() => (float?)dr.MaxPoolScrollPx, null)),
                    "scroll_deck_px", Num(G<float?>(() => (float?)dr.DeckScrollPx, null)), "scroll_deck_max_px", Num(G<float?>(() => (float?)dr.MaxDeckScrollPx, null)),
                    "scroll_filter_px", Num(G<float?>(() => (float?)dr.UiFilterScrollPx, null)),
                    "scroll_cosmo_px", Num(G<float?>(() => (float?)dr.UiCosmScrollPx, null)), "scroll_cosmo_max_px", Num(G<float?>(() => (float?)dr.MaxCosmoScrollPx, null)),
                    "row_visible", G(() => dr.DeckRowVisible, -1), "pool_slot_count", G(() => dr.UiPoolSlotCount, -1), "pool_created_last_refresh", G(() => dr.UiPoolCreatedLastRefresh, -1),
                    "equipped_cardback", G(() => dr.EquippedCardback, null),
                    "row_drag_active", G(() => dr.UiDraggingForTest, false), "card_ghost_active", G(() => dr.UiCardGhostActive, false), "cosmetic_dragging", G(() => dr.UiCosmeticDragging, false),
                    "notice", G(() => dr.UiLastSay, null), "modal_popup_open", G(() => dr.ModalPopupOpen, false), "leave_count", G(() => dr.LeaveCount, -1),
                    "library", libInfo, "library_decks", libDecks);
                return d;
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- card progress
        static SortedDictionary<string, object> SortedIntMap(IDictionary src, out int count)
        {
            var dst = new SortedDictionary<string, object>(StringComparer.Ordinal);
            count = 0;
            if (src == null) return dst;
            foreach (DictionaryEntry e in src) { dst[Convert.ToString(e.Key, CultureInfo.InvariantCulture)] = e.Value; count++; }
            return dst;
        }

        Dictionary<string, object> CaptureCardProgress()
        {
            try
            {
                var d = CollectionProbeIo.Obj("origin", "replica_adaptation_of_server_inventory", "persist_on", G(() => CardProgress.PersistOn, false), "override_path", G(() => CardProgress.OverridePath, null));
                string savePath = null; try { savePath = CollectionProbeReflect.GetStaticProp(typeof(CardProgress), "SavePath") as string; } catch { }
                d["save_path"] = savePath;
                object loadedObj = null; try { loadedObj = CollectionProbeReflect.GetStatic(typeof(CardProgress), "_loaded"); } catch { }
                d["loaded"] = loadedObj is bool ? (object)(bool)loadedObj : null;
                object ownedObj = null, lvlObj = null, wildObj = null;
                try { ownedObj = CollectionProbeReflect.GetStatic(typeof(CardProgress), "_owned"); } catch { }
                try { lvlObj = CollectionProbeReflect.GetStatic(typeof(CardProgress), "_lvl"); } catch { }
                try { wildObj = CollectionProbeReflect.GetStatic(typeof(CardProgress), "_wild"); } catch { }

                int ownedCount = 0;
                var ownedMap = SortedIntMap(ownedObj as IDictionary, out ownedCount);
                var hashSb = new StringBuilder(ownedCount * 12);
                foreach (var kv in ownedMap) hashSb.Append(kv.Key).Append('=').Append(Convert.ToString(kv.Value, CultureInfo.InvariantCulture)).Append(';');
                var ownedOut = CollectionProbeIo.Obj("count", ownedCount, "fnv1a64", CollectionProbeIo.Fnv64Text(hashSb.ToString()), "omitted", ownedCount > 256);
                if (ownedCount <= 256) ownedOut["entries"] = ownedMap;
                d["owned"] = ownedOut;
                int lvlCount = 0; d["levels"] = SortedIntMap(lvlObj as IDictionary, out lvlCount); d["level_count"] = lvlCount;
                int wildCount = 0; d["wildcards"] = SortedIntMap(wildObj as IDictionary, out wildCount); d["wildcard_count"] = wildCount;
                d["save_file"] = CollectionProbeIo.FileDigest(savePath);
                return d;
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- wallet（复刻自建本地账本 + 顶栏显示真值）
        Dictionary<string, object> CaptureWallet()
        {
            try
            {
                var raw = new SortedDictionary<string, object>(StringComparer.Ordinal);
                try { foreach (var kv in Wallet.Gold) raw[kv.Key] = kv.Value; } catch { }
                object loadedObj = null; try { loadedObj = CollectionProbeReflect.GetStatic(typeof(Wallet), "_loaded"); } catch { }
                bool loaded = loadedObj is bool && (bool)loadedObj;

                object topbar = null;
                var countersOut = new List<object>();
                try
                {
                    var parts = TopBar.LastBuilt;
                    if (parts != null)
                    {
                        topbar = CollectionProbeIo.Obj("available", true, "overlay_on", G(() => parts.OverlayOn, false));
                        var cs = parts.Counters;
                        if (cs != null) for (int i = 0; i < cs.Count; i++)
                        {
                            var c = cs[i]; if (c == null) continue;
                            int idx = i;
                            countersOut.Add(CollectionProbeIo.Obj("index", idx, "currency", G(() => c.Spec != null ? (object)c.Spec.Currency : null, null),
                                "wallet_key", G(() => c.Spec != null ? c.Spec.WalletKey : null, null), "icon", G(() => c.Spec != null ? c.Spec.Icon : null, null),
                                "max_amount", G(() => c.Spec != null ? c.Spec.MaxAmount : 0, 0),
                                "shown", c.Shown, "value", c.Value, "target", c.Target, "from", c.From, "animating", c.Animating));
                        }
                    }
                    else topbar = CollectionProbeIo.Obj("available", false);
                }
                catch { topbar = CollectionProbeIo.Obj("available", true, "error", "topbar_read_failed"); }

                var resolved = new SortedDictionary<string, object>(StringComparer.Ordinal);
                if (loaded)
                {
                    var keys = new HashSet<string>(StringComparer.Ordinal) { "gold" };
                    try
                    {
                        var specs = MainMenuRuntime.CounterSpecs;
                        if (specs != null) for (int i = 0; i < specs.Length; i++) if (specs[i] != null && !string.IsNullOrEmpty(specs[i].WalletKey)) keys.Add(specs[i].WalletKey);
                    }
                    catch { }
                    foreach (var k in keys) resolved[k] = G(() => Wallet.Of(k), -1);
                }

                return CollectionProbeIo.Obj("origin", "self_designed_local_ledger", "persistence", "SaveCenter key _ours_Wallet (起始 2000)", "ledger_loaded", loaded,
                    "ledger_entries", raw, "resolved_known_keys", resolved, "topbar", topbar, "topbar_counters", countersOut);
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- daily（🔶 自建数据）
        static List<object> Steps(Func<int, int> target, Func<int, bool> done)
        {
            var l = new List<object>();
            for (int i = 0; i < 16; i++)
            {
                int idx = i; int t;
                try { t = target(idx); } catch { break; }
                if (i > 0 && t <= 0) break;
                l.Add(CollectionProbeIo.Obj("index", idx, "target", t, "done", G(() => done(idx), false)));
            }
            return l;
        }

        Dictionary<string, object> CaptureDaily()
        {
            try
            {
                int tasks = G(() => DailyData.DailyTaskCount, 0);
                var rows = new List<object>();
                for (int i = 0; i < tasks; i++)
                {
                    int idx = i;
                    rows.Add(CollectionProbeIo.Obj("index", idx,
                        "state", G(() => DailyData.DailyState(idx).ToString(), null),
                        "claimed", G(() => DailyData.DailyClaimed(idx), false),
                        "can_collect", G(() => DailyData.CanCollectDaily(idx), false),
                        "progress_value", G(() => DailyData.DailyProgressValue(idx), -1),
                        "progress01", CollectionProbeIo.Dbl(G(() => DailyData.DailyProgress01(idx), 0f)),
                        "counter", G(() => DailyData.DailyCounter(idx), null),
                        "counter_text", G(() => DailyData.DailyCounterText(idx), null),
                        "reward_text", G(() => DailyData.DailyRewardText(idx), null),
                        "desc", G(() => DailyData.DailyDesc(idx), null)));
                }
                var login = CollectionProbeIo.Obj("claimed", G(() => DailyData.LoginClaimed(), false), "can_collect", G(() => DailyData.CanCollectLogin(), false), "reward_cells", G(() => DailyData.LoginRewardCells, -1));
                var skulls = CollectionProbeIo.Obj("claimed", G(() => DailyData.SkullsClaimed(), false), "can_collect", G(() => DailyData.CanCollectSkulls(), false),
                    "count", G(() => DailyData.SkullsCountValue(), -1), "counter", G(() => DailyData.SkullsCounter(), null),
                    "steps", Steps(i => DailyData.SkullsStepTarget(i), i => DailyData.SkullsStepDone(i)));
                var weekly = CollectionProbeIo.Obj("claimed", G(() => DailyData.WeeklyClaimed(), false), "can_collect", G(() => DailyData.CanCollectWeekly(), false),
                    "progress", G(() => DailyData.WeeklyProgressValue(), -1), "counter", G(() => DailyData.WeeklyCounter(), null),
                    "progress01", CollectionProbeIo.Dbl(G(() => DailyData.WeeklyProgress01(), 0f)),
                    "steps", Steps(i => DailyData.WeeklyStepTarget(i), i => DailyData.WeeklyStepDone(i)));
                var streak = CollectionProbeIo.Obj("logged_days", G(() => DailyData.StreakLoggedDays, -1), "total_login_days", G(() => DailyData.TotalLoginDays, -1),
                    "streak_days", G(() => DailyData.StreakDays, -1), "claimable_day", G(() => DailyData.StreakClaimableDay, -1),
                    "current_label", G(() => DailyData.StreakCurrentValue(), null), "has_collectable", G(() => DailyData.HasCollectableStreak, false),
                    "failed", G(() => DailyData.StreakFailed(), false), "last_reward_clickable", G(() => DailyData.StreakRewardClickable(DailyData.StreakClaimableDay), false));
                var popup = CollectionProbeIo.Obj("schedule_count", G(() => DailyData.PopupScheduleCount, -1), "open_count", G(() => DailyData.PopupOpenCount, -1));
                string storePath = G(() => DailyData.StorePath, null);
                return CollectionProbeIo.Obj("origin", "self_designed_local_data", "persistence", "partial_local_store_plus_memory", "daily_tasks", rows, "login", login, "skulls", skulls, "weekly", weekly, "streak", streak,
                    "popup", popup, "next_reset_at", G(() => DailyData.NextResetAt.ToString("o", CultureInfo.InvariantCulture), null),
                    "last_reset_message", G(() => DailyData.LastResetMessage, null), "daily_reset_count", G(() => DailyData.DailyResetCount, -1), "daily_reset_checks", G(() => DailyData.DailyResetChecks, -1),
                    "streak_logged_days_prop", G(() => DailyData.StreakLoggedDays, -1),
                    "store_path", storePath, "last_store_path", G(() => DailyData.LastStorePath, null), "last_store_bytes", G(() => DailyData.LastStoreBytes, -1), "override_dir", G(() => DailyData.OverrideDir, null),
                    "store_file", CollectionProbeIo.FileDigest(storePath));
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- forge（🔶 自建、纯内存）
        Dictionary<string, object> CaptureForge()
        {
            try
            {
                string sel = G(() => ForgeData.Selected, null);
                var armies = new List<object>();
                string[] list = null; try { list = ForgeData.Armies; } catch { }
                if (list != null) for (int i = 0; i < list.Length; i++)
                {
                    string a = list[i]; int idx = i;
                    armies.Add(CollectionProbeIo.Obj("index", idx, "army", a, "level", G(() => ForgeData.LevelOf(a), -1), "points", G(() => ForgeData.PointsOf(a), -1),
                        "has_to_collect", G(() => ForgeData.HasToCollect(a), false), "level_text", G(() => ForgeData.LevelText(a), null)));
                }
                return CollectionProbeIo.Obj("origin", "self_designed_memory_only", "persistence", "none_pure_memory_resets_on_restart", "persist_supported", false,
                    "selected", sel, "level", G(() => ForgeData.LevelOf(sel), -1), "points", G(() => ForgeData.PointsOf(sel), -1),
                    "has_to_collect", G(() => ForgeData.HasToCollect(sel), false), "max_level", ForgeData.MaxLevel,
                    "level_text", G(() => ForgeData.LevelText(sel), null), "armies", armies);
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- campaign（UM 原版真表 + 12 自选）
        Dictionary<string, object> CaptureCampaign()
        {
            try
            {
                string sel = G(() => CampaignData.Selected, null);
                // 🆕 2026-12-27（N-07）：`HasContent` 现在 13 阵营全为真（12 套本地自设计轨道）⇒「是不是官方原表」只能看是不是 Ultramarines；
                //   「所选阵营有没有内容」另报 `selected_has_content`（下面），两件事别再混成一个 bool。
                bool official = string.Equals(sel, CampaignData.ArmiesWithContent, StringComparison.Ordinal);
                bool selectedHasContent = G(() => CampaignData.HasContent(sel), false);
                int n = G(() => CampaignData.NodeCount, 0);
                var nodes = new List<object>();
                for (int i = 0; i < n; i++)
                {
                    int idx = i;
                    CampaignData.NodeSpec spec = default(CampaignData.NodeSpec);
                    bool hasSpec = false; try { spec = CampaignData.At(idx); hasSpec = true; } catch { }
                    var nd = CollectionProbeIo.Obj("index", idx, "id", hasSpec ? spec.Id : null, "x", hasSpec ? (object)spec.X : null, "y", hasSpec ? (object)spec.Y : null,
                        "cost", hasSpec ? (object)spec.Cost : null, "repeatable", hasSpec && spec.Repeatable, "has_premium", hasSpec && spec.HasPremium,
                        "next", hasSpec && spec.Next != null ? CollectionProbeIo.Arr(spec.Next) : new List<object>(),
                        "state", G(() => CampaignData.StateOf(idx), 0), "claimable", G(() => CampaignData.Claimable(idx), false),
                        "base_claimed", G(() => CampaignData.BaseClaimed(idx), false), "premium_claimed", G(() => CampaignData.PremiumClaimed(idx), false));
                    nodes.Add(nd);
                }
                return CollectionProbeIo.Obj("origin", official ? "original_ultramarines_table_progress_adapted" : "self_designed_nodes_progress_adapted",
                    "selected", sel, "is_official_original_table", official, "origines_note", "Ultramarines 47 节点为原版真表；其余 12 阵营节点/奖励分布/点数与高级档规则🔶自选（CampaignLocalTracks 懒生成）", "selected_has_content", selectedHasContent,
                    "local_designed_track", G(() => CampaignLocalTracks.IsLocalArmy(sel), false),
                    "local_premium_owned", G(() => CampaignData.LocalPremiumOwned, false), "local_premium_claimed_today", G(() => CampaignData.LocalPremiumClaimedToday, false),
                    "available_points", G(() => CampaignData.AvailablePoints, -1), "claimed_count", G(() => CampaignData.ClaimedCount, -1),
                    "node_count", n, "all_nodes_claimed", G(() => CampaignData.AllNodesClaimed(), false), "nodes", nodes);
            }
            catch (Exception e) { return CollectionProbeIo.Obj("error", e.GetType().Name + ": " + e.Message); }
        }

        // ---------- storage（只读路径/指纹）
        Dictionary<string, object> CaptureStorage()
        {
            var d = new Dictionary<string, object>();
            try
            {
                d["save_center_store_on"] = G(() => SaveCenter.StoreOn, false);
                d["save_center_root"] = G(() => SaveCenter.RootDir, null);
                d["save_center_override_root"] = G(() => SaveCenter.OverrideRoot, null);
                d["save_center_last_write_ok"] = G(() => SaveCenter.LastWriteOk, false);
                d["save_center_last_write_error"] = G(() => SaveCenter.LastWriteError, null);
                d["wallet_key_exists"] = G(() => SaveCenter.Exists("_ours_Wallet"), false);
                d["wallet_key_version"] = G(() => SaveCenter.CurrentVersion("_ours_Wallet"), -1);
            }
            catch { }
            try
            {
                string dpath = G(() => RuleEngine.DeckStore.Path, null);
                d["deck_store_override_path"] = G(() => RuleEngine.DeckStore.OverridePath, null);
                d["deck_store_path"] = dpath;
                d["deck_file"] = CollectionProbeIo.FileDigest(dpath);
            }
            catch { }
            try { d["daily_store_file"] = CollectionProbeIo.FileDigest(G(() => DailyData.StorePath, null)); } catch { }
            try
            {
                string cpPath = G(() => CollectionProbeReflect.GetStaticProp(typeof(CardProgress), "SavePath") as string, null);
                d["card_progress_file"] = CollectionProbeIo.FileDigest(cpPath);
            }
            catch { }
            return d;
        }
    }
}
