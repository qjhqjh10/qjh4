// BattleRuntimeProbe.cs — 会话446/447 · D4 复刻玩法域（E）战斗运行时只读探针（默认休眠）
//
// 目的：给「原版离线 BattleProbe / AgentBridge battle.state ↔ D4 PlayerBuild 实际对局」提供同口径动态数据。
//       输出 schema = wf-battle-trace/1，side = replica。设计/字段映射/未实现边界见：
//       资料/完全复刻/方案/运行时探针分域/Gameplay_Battle_Audio_VFX_探针设计.md
//
// 启用（只认进程环境变量；未设置 ⇒ 零对象、零文件、零钩子）：
//   · 专用 WF_BATTLE_TRACE_DIR=<目录> 优先；未设时回落到 WF_RUNTIME_DIR（与外壳探针共用 run 目录时写独立文件，
//     控制文件也独立：battle_control.jsonl，不抢外壳的 control.jsonl）。
//   · 输出：<dir>/battle_trace.jsonl（UTF-8 无 BOM、LF、invariant 数字）
//     行 kind：meta / battle_begin / log / evt / resync / state / marker / control_ack / battle_end / battle_detached / trace_end / error
//   · 可选控制文件：<dir>/battle_control.jsonl（追加 JSON 行；见 HandleControlLine）
//       {"cmd":"marker","name":"m1","detail":"..."}   {"cmd":"snapshot","name":"forced1"}   {"cmd":"ping"}
//       {"cmd":"stop"}   停采样（仍轮询控制文件）      {"cmd":"start"}   恢复采样（并强制补一条 state）
//       {"cmd":"flush"}  立即刷盘                     未知 cmd / 坏行 ⇒ error 记录，不抛给游戏
//   · 可选调参：WF_BATTLE_TRACE_HEARTBEAT_MS（默认 1000；0=只在变化时写 state）
//               WF_BATTLE_TRACE_POLL_MS（无驱动时 FindFirstObjectByType 轮询间隔，默认 250；0=每帧）
//               WF_BATTLE_TRACE_MAX_MB（默认 64；0=不限；超限写一条 max_bytes_reached 后不再写）
//
// 怎么观察：不 Hook、不反射改产品；[RuntimeInitializeOnLoadMethod(AfterSceneLoad)] 建隐藏 pump（DontDestroyOnLoad）
//   → LateUpdate 末段用 FindFirstObjectByType<BattleDriver>() 找到真实战斗驱动 → 读 BattleDriver.Ctx（BattleContext）
//   的公开字段/纯投影 getter、driver 的公开只读状态、ctx.Events / ctx.ActionLog 的增量。**不调用任何会改状态、
//   烧随机数、写日志列表、刷新 UI 的方法**；不碰 ctx.Signals（它被表现层 DrainSignals 搬走，读它既不准也会抢队列）。
//
// 只读边界（逐项核过才读）：
//   · 纯字段：BattleContext.Turn/Active/FirstSeat/Winner/IsOver/...；PlayerState.Energy/MaxEnergy/Faith/SpiritStones/QuestPoints/
//     Hand/Deck/Discard/Board/Warlord；UnitState.Health/Armor/AttackBase/...；CardInstance.Id/CostDelta；CardDef.Id/Name/Cost。
//   · 纯投影 getter（只遍历只读表，无写回）：UnitState.Attack / RangedAttack / MaxHealth / IsAlive / Keywords。
//   · 日志：ctx.Events 是 List<string>（> EventCapacity=2000 从头部 RemoveRange）；ctx.ActionLog 是 List<BattleEvent>
//     （> LogCapacity=400 从头部 RemoveRange；紧跟同一 Play 的 Deploy 不重复入档）。两者都是「只追加 + 头部裁剪」，
//     本探针用「尾部锚点重叠」增量读取，裁剪后能对齐到锚点继续；对不上才写 resync(lost_unknown=true) 并把当前列表当重同步。
//   · BattleDriver 的 Show* / Settle / Mulligan / PlayCard 等方法一律**不调用**；只读 getter / 字段。个别 UI 面板的
//     Visible/CardCount/Text 是只读属性，异常时整段记 error 并写 null，不影响游戏。
//
// 时间口径：t_ms = Time.realtimeSinceStartup*1000（观察时刻，不是原版方法调用时刻）；state 另带 app_time_s / frame /
//   scaled_dt_ms / unscaled_dt_ms / time_scale / utc_ms。log/evt 同帧多条时它们按列表顺序写出，但共享同一观察 t_ms。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RuleEngine;
using UnityEngine;

namespace CardPresentation
{
    public static class BattleRuntimeProbe
    {
        public const string Schema = "wf-battle-trace/1";
        public const string ProbeName = "BattleRuntimeProbe";
        public const int ProbeVersion = 1;
        public const string TraceFileName = "battle_trace.jsonl";
        public const string ControlFileName = "battle_control.jsonl";

        // ------------------------------------------------------------------ 环境门控（类加载时只读一次）
        static readonly string DirDedicated = GameplayProbeIo.CleanDir(GameplayProbeIo.Env("WF_BATTLE_TRACE_DIR"));
        static readonly string DirFallback = GameplayProbeIo.CleanDir(GameplayProbeIo.Env("WF_RUNTIME_DIR"));
        static readonly string Dir = DirDedicated ?? DirFallback;
        static readonly string DirSource = DirDedicated != null ? "WF_BATTLE_TRACE_DIR" : (DirFallback != null ? "WF_RUNTIME_DIR" : null);

        /// <summary>只有 WF_BATTLE_TRACE_DIR 或 WF_RUNTIME_DIR 非空才启用。</summary>
        public static bool Enabled { get { return Dir != null; } }

        const int TailKeep = 16;   // 日志头部裁剪后的重同步锚点长度（最近 N 条）

        // ------------------------------------------------------------------ 运行状态
        static GameplayTraceFile _file;
        static GameObject _pumpGo;
        static bool _installFailed, _shutdown, _stopped, _forceSample, _dirty, _ctlWarned;
        static string _forceName;
        static string _tracePath, _controlPath;
        static int _heartbeatMs, _pollMs, _seq, _battleSeq, _battleId;
        static BattleDriver _driver;
        static BattleContext _ctx;
        static double _nextDriverPollMs, _lastStateEmitMs;
        static readonly ProbeErrorOnce _err = new ProbeErrorOnce();

        // 复用缓冲（零热路径分配；只在真正写记录时 ToString）
        static readonly StringBuilder _payloadSb = new StringBuilder(8192);
        static readonly StringBuilder _playerSb = new StringBuilder(2048);
        static readonly StringBuilder _secSb = new StringBuilder(1536);
        static readonly StringBuilder _lineSb = new StringBuilder(10240);
        static string _lastStatePayload;

        // ctx.Events 增量水位 + 尾部锚点
        static int _evCursor, _evEmittedTotal;
        static string _evLast;
        static readonly List<string> _evTail = new List<string>(TailKeep + 1);

        // ctx.ActionLog 增量水位 + 尾部对象引用锚点
        static int _alCursor, _alEmittedTotal;
        static BattleEvent _alLast;
        static readonly List<BattleEvent> _alTail = new List<BattleEvent>(TailKeep + 1);

        static bool _endEmitted;

        // 控制文件增量读
        static long _ctlOffset;
        static readonly List<byte> _ctlPending = new List<byte>(256);
        static double _nextCtlPollMs;

        // ------------------------------------------------------------------ 安装 / 生命周期
        /// <summary>只读安装入口：未设门控环境变量时立即返回 false（零对象、零文件、零钩子）。</summary>
        public static bool Install()
        {
            if (!Enabled) return false;
            if (_pumpGo != null) return true;
            if (_installFailed) return false;
            try
            {
                Directory.CreateDirectory(Dir);
                _tracePath = Path.Combine(Dir, TraceFileName);
                _controlPath = Path.Combine(Dir, ControlFileName);
                _heartbeatMs = GameplayProbeIo.EnvInt("WF_BATTLE_TRACE_HEARTBEAT_MS", 1000, 0, 3600000);
                _pollMs = GameplayProbeIo.EnvInt("WF_BATTLE_TRACE_POLL_MS", 250, 0, 5000);
                int maxMb = GameplayProbeIo.EnvInt("WF_BATTLE_TRACE_MAX_MB", 64, 0, 4096);
                _file = new GameplayTraceFile(_tracePath, (long)maxMb * 1024L * 1024L);
                if (!_file.Ok)
                {
                    _installFailed = true;
                    try { Debug.LogWarning("[BattleRuntimeProbe] 打开 trace 失败（探针关闭，不影响游戏）：" + _file.LastError); } catch { }
                    return false;
                }
                WriteMeta();
                _pumpGo = new GameObject("~BattleRuntimePump");
                UnityEngine.Object.DontDestroyOnLoad(_pumpGo);
                _pumpGo.AddComponent<BattleRuntimePump>();
                return true;
            }
            catch (Exception e)
            {
                _installFailed = true;
                try { Debug.LogWarning("[BattleRuntimeProbe] 初始化失败（探针关闭，不影响游戏）：" + GameplayProbeIo.ShortEx(e)); } catch { }
                try { if (_file != null) _file.Dispose(); } catch { }
                _file = null; _pumpGo = null;
                return false;
            }
        }

        /// <summary>运行期自动安装（PlayerBuild / Editor Play 启动后一次；编辑模式批处理不触发）。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot() { try { Install(); } catch { /* 探针绝不影响启动 */ } }

        /// <summary>隐藏采样泵：只有 Install 成功才创建。</summary>
        public sealed class BattleRuntimePump : MonoBehaviour
        {
            void LateUpdate() { BattleRuntimeProbe.Tick(); }
            void OnApplicationQuit() { BattleRuntimeProbe.Shutdown(); }
            void OnDestroy() { BattleRuntimeProbe.Shutdown(); }
        }

        /// <summary>立即刷盘（可选外部 API；控制文件 flush 等价）。</summary>
        public static void Flush() { try { if (_file != null) _file.Flush(); } catch { } }

        /// <summary>可选外部打点 API（不依赖控制文件时由以后 runner/宿主调用；当前产品零调用）。</summary>
        public static void Marker(string name, string detail = null)
        {
            if (_file == null || _shutdown) return;
            try
            {
                double now = GameplayProbeIo.NowMs();
                Emit(new JObj().Add("kind", "marker").Add("schema", Schema).Add("battle_id", _battleId)
                    .Add("name", name ?? "").Add("detail", detail ?? "")
                    .Add("t_ms", now).Add("app_time_s", (double)Time.time).Add("frame", Time.frameCount)
                    .Add("utc_ms", GameplayProbeIo.UtcMs()));
                _file.Flush();
            }
            catch (Exception e) { ReportErrorOnce("marker", e); }
        }

        internal static void Shutdown()
        {
            if (_shutdown || _file == null) return;
            _shutdown = true;
            try { if (_ctx != null) DetachCtx("shutdown", GameplayProbeIo.NowMs()); } catch { }
            try
            {
                Emit(new JObj().Add("kind", "trace_end").Add("schema", Schema).Add("battles_seen", _battleSeq)
                    .Add("capped", _file.Capped).Add("bytes_written", _file.BytesWritten)
                    .Add("t_ms", GameplayProbeIo.NowMs()).Add("frame", Time.frameCount).Add("utc_ms", GameplayProbeIo.UtcMs()));
            }
            catch { }
            try { _file.Flush(); _file.Dispose(); } catch { }
        }

        static void FlushIfDirty()
        {
            if (!_dirty || _file == null) return;
            _file.Flush();
            _dirty = false;
        }

        static void Emit(JObj o)
        {
            if (_file == null || o == null) return;
            o.Add("seq", ++_seq);
            if (_file.WriteLine(GameplayProbeJson.Serialize(o))) _dirty = true;
        }

        static void EmitRawLine(StringBuilder line)
        {
            if (_file == null) return;
            if (_file.WriteLine(line.ToString())) _dirty = true;
        }

        static void ReportErrorOnce(string code, Exception e)
        {
            if (!_err.First(code)) return;
            try { Debug.LogWarning("[BattleRuntimeProbe] " + code + ": " + GameplayProbeIo.ShortEx(e)); } catch { }
            try
            {
                Emit(new JObj().Add("kind", "error").Add("schema", Schema).Add("code", code)
                    .Add("msg", GameplayProbeIo.ShortEx(e)).Add("battle_id", _battleId)
                    .Add("t_ms", GameplayProbeIo.NowMs()).Add("frame", Time.frameCount));
            }
            catch { }
        }

        // ------------------------------------------------------------------ 元数据
        static void WriteMeta()
        {
            var o = new JObj()
                .Add("kind", "meta").Add("schema", Schema).Add("side", "replica")
                .Add("probe", ProbeName).Add("probeVersion", ProbeVersion).Add("domain", "E.gameplay.battle")
                .Add("unity", SafeStr(delegate { return Application.unityVersion; }))
                .Add("platform", SafeStr(delegate { return Application.platform.ToString(); }))
                .Add("isEditor", SafeBool(delegate { return Application.isEditor; }))
                .Add("screen", SafeStr(delegate { return Screen.width + "x" + Screen.height; }))
                .Add("utc", GameplayProbeIo.UtcIso()).Add("utc_ms", GameplayProbeIo.UtcMs())
                .Add("started_t_ms", GameplayProbeIo.NowMs())
                .Add("app_time_s", SafeDouble(delegate { return (double)Time.time; }))
                .Add("frame", SafeInt(delegate { return Time.frameCount; }))
                .Add("time_scale", SafeDouble(delegate { return (double)Time.timeScale; }))
                .Add("target_fps", SafeInt(delegate { return Application.targetFrameRate; }))
                .Add("vsync", SafeBool(delegate { return QualitySettings.vSyncCount > 0; }))
                .Add("env_gate", DirSource)
                .Add("trace_file", TraceFileName).Add("control_file", ControlFileName)
                .Add("heartbeat_ms", _heartbeatMs).Add("driver_poll_ms", _pollMs)
                .Add("log_tail_keep", TailKeep)
                .Add("winner_encoding", "ctx.Winner: 0=none/ongoing, 1=seat0 win, 2=seat1 win, 3=draw (RuleCore DeadHero/CheckWinner)")
                .Add("notes", "只读；不调任何会改状态/烧随机/写日志/刷 UI 的方法；不读 ctx.Signals（被表现层 DrainSignals 搬走）。log/evt 的 t_ms 是 LateUpdate 观察到增量的时刻，同帧多条共享同一观察时刻、按列表顺序。")
                .Add("state_payload", "turn/active/first_seat/is_over/winner/outcome/forfeited_by/mulligan_open/is_overtime/cards_played_in_turn/effect_chain/players[2]{seat,name,energy,max_energy,faith,spirit_stones,quest_points,quest_milestone,secrets_played,turn_count,mana_carry,fatigue,psychic_mana,plasma_mana,deck_count,hand_count,cemetery_count,is_defeated,warlord,hand[],board[],cemetery_ids[]}/pending{...}/windows{...}/clock{...}/flags{...}/tutorial{...}/hud{...}/recording_live{...|null}")
                .Add("evt_fields", "kind,player,slot,card,instance,target_player,target_slot,target_card,target_instance,amount,turn,ranged,keyword,effect,ability_index,ambush,deploy_from,vulnerable_second_hit,popup_amount,damage_kind,counter_exempt,fully_blocked,heal_syphon,priority,create_at_pos,move_to_pos,quest_after,card_names,ability_targets,ability_row_targets,ability_row_targets_object")
                .Add("keywords_order", "unit.keywords 是 JSON 对象，键序=运行时 Dictionary 枚举序（不保证稳定）；对拍按 key 对齐，不比键序");
            _file.WriteLine(GameplayProbeJson.Serialize(o));
            _dirty = true;
        }

        // ------------------------------------------------------------------ 每帧入口
        internal static void Tick()
        {
            if (_file == null || _shutdown) return;
            try
            {
                PollControl();
                if (_stopped) { FlushIfDirty(); return; }
                double now = GameplayProbeIo.NowMs();
                ResolveDriver(now);
                if (_driver == null)
                {
                    if (_ctx != null) DetachCtx("driver_lost", now);
                    FlushIfDirty();
                    return;
                }
                BattleContext ctx;
                try { ctx = _driver.Ctx; }
                catch (Exception e) { ReportErrorOnce("ctx_get", e); FlushIfDirty(); return; }
                if (ctx == null)
                {
                    if (_ctx != null) DetachCtx("ctx_null", now);
                    FlushIfDirty();
                    return;
                }
                if (!ReferenceEquals(ctx, _ctx)) AttachCtx(ctx, now);
                if (!ReferenceEquals(ctx, _ctx)) { FlushIfDirty(); return; }
                EmitEventDeltas(ctx, now);
                TickState(ctx, now);
                CheckBattleEnd(ctx, now);
                FlushIfDirty();
            }
            catch (Exception e)
            {
                ReportErrorOnce("tick", e);
                FlushIfDirty();
            }
        }

        static void ResolveDriver(double now)
        {
            if (_driver != null) return;
            if (now < _nextDriverPollMs) return;
            _nextDriverPollMs = _pollMs <= 0 ? now : now + _pollMs;
            try
            {
                _driver = UnityEngine.Object.FindFirstObjectByType<BattleDriver>();
            }
            catch (Exception e)
            {
                _nextDriverPollMs = now + 1000.0;
                ReportErrorOnce("find_driver", e);
            }
        }

        static void ResetCursors()
        {
            _evCursor = 0; _evEmittedTotal = 0; _evLast = null; _evTail.Clear();
            _alCursor = 0; _alEmittedTotal = 0; _alLast = null; _alTail.Clear();
            _endEmitted = false;
            _lastStatePayload = null;
        }

        static void AttachCtx(BattleContext ctx, double now)
        {
            if (_ctx != null) DetachCtx("ctx_replaced", now);
            _ctx = ctx;
            _battleId = ++_battleSeq;
            ResetCursors();
            _forceSample = false;
            try { EmitBattleBegin(ctx, now); } catch (Exception e) { ReportErrorOnce("battle_begin_build", e); }
        }

        static void DetachCtx(string reason, double now)
        {
            BattleContext ctx = _ctx;
            if (ctx == null) return;
            try
            {
                int evc = -1, alc = -1;
                try { if (ctx.Events != null) evc = ctx.Events.Count; } catch { }
                try { if (ctx.ActionLog != null) alc = ctx.ActionLog.Count; } catch { }
                Emit(new JObj().Add("kind", "battle_detached").Add("schema", Schema).Add("battle_id", _battleId)
                    .Add("reason", reason)
                    .Add("events_count", evc).Add("events_emitted", _evEmittedTotal)
                    .Add("action_log_count", alc).Add("evt_emitted", _alEmittedTotal)
                    .Add("t_ms", now).Add("app_time_s", (double)Time.time).Add("frame", Time.frameCount).Add("utc_ms", GameplayProbeIo.UtcMs()));
            }
            catch (Exception e) { ReportErrorOnce("detach_emit", e); }
            _ctx = null;
            ResetCursors();
            _forceSample = false;
            if (reason == "driver_lost")
            {
                // 驱动已销毁：清掉缓存引用并立即允许重新 FindFirstObjectByType（Unity 的假 null 不能当缓存用）
                _driver = null;
                _nextDriverPollMs = 0;
            }
        }

        // ------------------------------------------------------------------ battle_begin / battle_end
        static int? TryReadSeedField(BattleDriver d)
        {
            try
            {
                var fi = typeof(BattleDriver).GetField("_seed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (fi == null) return null;
                object v = fi.GetValue(d);
                return v is int ? (int?)v : null;
            }
            catch { return null; }
        }

        static JObj BuildVarsObj(GameplayVariables v)
        {
            if (v == null) return null;
            return new JObj()
                .Add("deckSize", v.deckSize).Add("startingHand", v.startingHand).Add("handLimit", v.handLimit)
                .Add("startingMana", v.startingMana).Add("startingManaSecond", v.startingManaSecond)
                .Add("addedManaSecond", v.addedManaSecond).Add("manaPerTurn", v.manaPerTurn)
                .Add("drawCardsPerTurn", v.drawCardsPerTurn).Add("manaAccumulation", v.manaAccumulation)
                .Add("manaBonusSeat0", v.manaBonusSeat0).Add("manaBonusSeat1", v.manaBonusSeat1)
                .Add("warlordLifeChange", v.warlordLifeChange).Add("slotsPerSide", v.slotsPerSide)
                .Add("secondExtraCards", v.secondExtraCards).Add("showMulligan", v.showMulligan)
                .Add("shouldReshuffle", v.shouldReshuffle)
                .Add("assignDefensiveCardsInEditMode", v.assignDefensiveCardsInEditMode)
                .Add("alternativeTraitLogic", v.alternativeTraitLogic)
                .Add("maxLegendaries", v.maxLegendaries)
                .Add("numberOfCopiesOtherRarities", v.numberOfCopiesOtherRarities)
                .Add("numberOfCopiesLegendary", v.numberOfCopiesLegendary)
                .Add("overtimeTurn", v.overtimeTurn.HasValue ? (object)v.overtimeTurn.Value : null);
        }

        static JArr IdListToArr(List<string> ids)
        {
            if (ids == null) return null;
            var a = new JArr();
            for (int i = 0; i < ids.Count; i++) a.Add(ids[i]);
            return a;
        }

        /// <summary>ReplayRecord（driver.Recording）的只读摘要；null ⇒ null。只读字段，不调保存/校验方法。</summary>
        static JObj RecordingSummary(ReplayRecord rec)
        {
            if (rec == null) return null;
            var o = new JObj()
                .Add("version", rec.version).Add("saved_at", rec.savedAt).Add("my_seat", rec.mySeat)
                .Add("result", rec.result).Add("final_hash", rec.finalHash).Add("start_full_hash", rec.startFullHash)
                .Add("trace_full_len", rec.traceFull != null ? rec.traceFull.Length : 0)
                .Add("actions_len", rec.actions != null ? rec.actions.Count : 0)
                .Add("trace_len", rec.trace != null ? rec.trace.Count : 0)
                .Add("my_hero", rec.myHero).Add("foe_hero", rec.foeHero)
                .Add("tutorial_stage", rec.tutorialStage).Add("bot_seat_plus2", rec.botSeatPlus2)
                .Add("mulligan_plus1", rec.mulliganPlus1)
                .Add("host_card_ids", IdListToArr(rec.hostCardIds)).Add("client_card_ids", IdListToArr(rec.clientCardIds));
            var st = rec.start;
            if (st != null)
            {
                o.Add("start", new JObj()
                    .Add("seed", st.seed).Add("mode", st.mode).Add("arena", st.arena)
                    .Add("host_first", st.hostFirst).Add("host_faction", st.hostFaction).Add("client_faction", st.clientFaction)
                    .Add("my_name", st.myName).Add("foe_name", st.foeName)
                    .Add("host_deck_json_len", st.hostDeckJson != null ? st.hostDeckJson.Length : 0)
                    .Add("client_deck_json_len", st.clientDeckJson != null ? st.clientDeckJson.Length : 0));
            }
            else o.Add("start", null);
            return o;
        }

        static void EmitBattleBegin(BattleContext ctx, double now)
        {
            BattleDriver d = _driver;
            ReplayRecord rec = null;
            try { rec = d.Recording; } catch (Exception e) { ReportErrorOnce("recording_get", e); }

            object seed = null; string seedSource = null;
            if (rec != null && rec.start != null) { seed = rec.start.seed; seedSource = "recording.start.seed"; }
            if (seed == null)
            {
                int? s = TryReadSeedField(d);
                if (s.HasValue) { seed = s.Value; seedSource = "reflection:BattleDriver._seed"; }
            }

            string playModeCtx = null; try { playModeCtx = ctx.PlayMode.ToString(); } catch { }
            string matchType = null; try { matchType = ctx.MatchType.ToString(); } catch { }

            var driverObj = new JObj()
                .Add("my_seat", SafeInt(delegate { return d.MyIndex; }))
                .Add("play_mode", SafeStr(delegate { return d.PlayMode.ToString(); }))
                .Add("replay_session", SafeBool(delegate { return d.ReplaySession; }))
                .Add("force_seed", d.ForceSeed.HasValue ? (object)d.ForceSeed.Value : null)
                .Add("has_recording", rec != null);

            var playersMeta = new JArr();
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    var p = ctx.Players != null ? ctx.Players[i] : null;
                    playersMeta.Add(new JObj().Add("seat", i).Add("name", p != null ? p.Name : null));
                }
            }
            catch { }

            var o = new JObj()
                .Add("kind", "battle_begin").Add("schema", Schema).Add("battle_id", _battleId)
                .Add("t_ms", now).Add("app_time_s", (double)Time.time).Add("frame", Time.frameCount).Add("utc_ms", GameplayProbeIo.UtcMs())
                .Add("seed", seed).Add("seed_source", seedSource)
                .Add("play_mode", playModeCtx).Add("match_type", matchType)
                .Add("turn", SafeInt(delegate { return ctx.Turn; }))
                .Add("active", SafeInt(delegate { return ctx.Active; }))
                .Add("first_seat", SafeInt(delegate { return ctx.FirstSeat; }))
                .Add("is_over", SafeBool(delegate { return ctx.IsOver; }))
                .Add("winner", SafeInt(delegate { return ctx.Winner; }))
                .Add("driver", driverObj)
                .Add("players", playersMeta)
                .Add("rule_vars", SafeObj(delegate { return BuildVarsObj(ctx.Vars); }))
                .Add("recording", SafeObj(delegate { return RecordingSummary(rec); }))
                .Add("events_count_at_first_sight", SafeInt(delegate { return ctx.Events.Count; }))
                .Add("action_log_count_at_first_sight", SafeInt(delegate { return ctx.ActionLog.Count; }))
                .Add("signals_count_not_read", true);
            Emit(o);
        }

        static string OutcomeOf(int winner)
        {
            switch (winner)
            {
                case 1: return "seat0_win";
                case 2: return "seat1_win";
                case 3: return "draw";
                default: return "ongoing";
            }
        }

        static void CheckBattleEnd(BattleContext ctx, double now)
        {
            if (_endEmitted) return;
            bool over = false, settled = false;
            try { over = ctx.IsOver; } catch { }
            try { settled = _driver != null && _driver.Settled; } catch { }
            if (!over && !settled) return;
            _endEmitted = true;
            try
            {
                int winner = SafeInt(delegate { return ctx.Winner; });
                var arr = new JArr();
                try
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var p = ctx.Players != null ? ctx.Players[i] : null;
                        if (p == null) { arr.Add(null); continue; }
                        arr.Add(new JObj().Add("seat", i).Add("name", p.Name)
                            .Add("warlord_hp", p.Warlord != null ? (object)p.Warlord.Health : null)
                            .Add("energy", p.Energy).Add("max_energy", p.MaxEnergy)
                            .Add("deck_count", p.Deck != null ? p.Deck.Count : 0)
                            .Add("hand_count", p.Hand != null ? p.Hand.Count : 0)
                            .Add("cemetery_count", p.Discard != null ? p.Discard.Count : 0)
                            .Add("is_defeated", SafeBool(delegate { return p.IsDefeated; })));
                    }
                }
                catch { }
                ReplayRecord rec = null; try { rec = _driver.Recording; } catch { }
                var o = new JObj()
                    .Add("kind", "battle_end").Add("schema", Schema).Add("battle_id", _battleId)
                    .Add("t_ms", now).Add("app_time_s", (double)Time.time).Add("frame", Time.frameCount).Add("utc_ms", GameplayProbeIo.UtcMs())
                    .Add("end_trigger", over ? "ctx.IsOver" : "driver.Settled")
                    .Add("turn", SafeInt(delegate { return ctx.Turn; })).Add("active", SafeInt(delegate { return ctx.Active; }))
                    .Add("winner", winner).Add("outcome", OutcomeOf(winner))
                    .Add("forfeited_by", SafeInt(delegate { return ctx.ForfeitedBy; }))
                    .Add("is_over", over).Add("settled", settled)
                    .Add("settle_count", SafeInt(delegate { return _driver != null ? _driver.SettleCount : -1; }))
                    .Add("leave_requested", SafeBool(delegate { return _driver != null && _driver.LeaveRequested; }))
                    .Add("leave_count", SafeInt(delegate { return _driver != null ? _driver.LeaveCount : -1; }))
                    .Add("replay_session", SafeBool(delegate { return _driver != null && _driver.ReplaySession; }))
                    .Add("events_count", SafeInt(delegate { return ctx.Events.Count; })).Add("events_emitted", _evEmittedTotal)
                    .Add("action_log_count", SafeInt(delegate { return ctx.ActionLog.Count; })).Add("evt_emitted", _alEmittedTotal)
                    .Add("players", arr)
                    .Add("recording", SafeObj(delegate { return RecordingSummary(rec); }));
                Emit(o);
            }
            catch (Exception e) { ReportErrorOnce("battle_end_build", e); }
        }

        // ------------------------------------------------------------------ 事件流增量（ctx.Events / ctx.ActionLog）
        static void EmitEventDeltas(BattleContext ctx, double now)
        {
            ScanEvents(ctx, now);
            ScanActionLog(ctx, now);
        }

        static void EmitLogEntry(int index, string text, BattleContext ctx, double now, bool backlog, bool resync)
        {
            var o = new JObj().Add("kind", "log").Add("schema", Schema).Add("battle_id", _battleId).Add("n", index)
                .Add("text", text ?? "")
                .Add("turn", SafeInt(delegate { return ctx.Turn; })).Add("active", SafeInt(delegate { return ctx.Active; }))
                .Add("t_ms", now).Add("frame", Time.frameCount).Add("app_time_s", (double)Time.time).Add("utc_ms", GameplayProbeIo.UtcMs());
            if (backlog) o.Add("backlog", true);
            if (resync) o.Add("resync", true);
            Emit(o);
        }

        static void RememberEventsTail(List<string> ev, int n)
        {
            _evTail.Clear();
            int from = Math.Max(0, n - TailKeep);
            for (int i = from; i < n; i++) _evTail.Add(ev[i]);
        }

        static void FindOverlapEvents(List<string> ev, int n, out int bestL, out int bestPos)
        {
            bestL = 0; bestPos = -1;
            int tc = _evTail.Count;
            if (tc == 0) return;
            int maxL = Math.Min(tc, n);
            for (int L = maxL; L >= 1; L--)
            {
                int tailStart = tc - L;
                for (int p = 0; p + L <= n; p++)
                {
                    bool ok = true;
                    for (int j = 0; j < L; j++)
                    {
                        if (!string.Equals(_evTail[tailStart + j], ev[p + j], StringComparison.Ordinal)) { ok = false; break; }
                    }
                    if (ok) { bestL = L; bestPos = p; return; }
                }
            }
        }

        static void EmitResync(string stream, int prevCount, int newCount, int overlap, int anchorPos, double now)
        {
            var o = new JObj().Add("kind", "resync").Add("schema", Schema).Add("battle_id", _battleId).Add("stream", stream)
                .Add("prev_count", prevCount).Add("new_count", newCount).Add("overlap", overlap)
                .Add("lost_unknown", overlap == 0);
            if (overlap > 0) o.Add("anchor_pos", anchorPos).Add("new_items", newCount - (anchorPos + overlap));
            o.Add("t_ms", now).Add("frame", Time.frameCount);
            Emit(o);
        }

        /// <summary>正常追加的锚点校验：上次水位之前仍在原位的最后至多 4 条必须与当时记下的尾部一致。
        /// 只比最后 1 条在「日志文本恰好重复」时可能误判为未裁剪，多比几条降低概率。</summary>
        static bool EventsAnchorOk(List<string> ev, int cursor)
        {
            if (cursor <= 0 || cursor > ev.Count) return false;
            int m = Math.Min(4, _evTail.Count);
            if (m == 0) return string.Equals(ev[cursor - 1], _evLast, StringComparison.Ordinal);
            if (cursor < m) m = cursor;
            int tStart = _evTail.Count - m;
            for (int j = 0; j < m; j++)
            {
                if (!string.Equals(ev[cursor - m + j], _evTail[tStart + j], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        static void ScanEvents(BattleContext ctx, double now)
        {
            List<string> ev;
            try { ev = ctx.Events; } catch (Exception e) { ReportErrorOnce("events_get", e); return; }
            if (ev == null) return;
            int n = ev.Count;
            if (n == 0)
            {
                if (_evCursor > 0)
                {
                    EmitResync("events", _evCursor, 0, 0, -1, now);
                    _evCursor = 0; _evLast = null; _evTail.Clear();
                }
                return;
            }
            int start;
            bool backlog = false, resync = false;
            if (_evCursor == 0 && _evEmittedTotal == 0) { start = 0; backlog = true; }
            else if (n > _evCursor && _evCursor > 0 && EventsAnchorOk(ev, _evCursor)) start = _evCursor;
            else if (n == _evCursor && _evCursor > 0 && EventsAnchorOk(ev, _evCursor)) return;
            else
            {
                int L, pos;
                FindOverlapEvents(ev, n, out L, out pos);
                EmitResync("events", _evCursor, n, L, pos, now);
                if (L == 0) { start = 0; backlog = true; resync = true; }
                else { start = pos + L; resync = true; }
                for (int i = start; i < n; i++) EmitLogEntry(i, ev[i], ctx, now, backlog, resync);
                _evCursor = n; _evLast = ev[n - 1]; RememberEventsTail(ev, n);
                _evEmittedTotal += Math.Max(0, n - start);
                return;
            }
            for (int i = start; i < n; i++) EmitLogEntry(i, ev[i], ctx, now, backlog, resync);
            _evCursor = n; _evLast = ev[n - 1]; RememberEventsTail(ev, n);
            _evEmittedTotal += Math.Max(0, n - start);
        }

        static void RememberActionTail(List<BattleEvent> al, int n)
        {
            _alTail.Clear();
            int from = Math.Max(0, n - TailKeep);
            for (int i = from; i < n; i++) _alTail.Add(al[i]);
        }

        static void FindOverlapAction(List<BattleEvent> al, int n, out int bestL, out int bestPos)
        {
            bestL = 0; bestPos = -1;
            int tc = _alTail.Count;
            if (tc == 0) return;
            int maxL = Math.Min(tc, n);
            for (int L = maxL; L >= 1; L--)
            {
                int tailStart = tc - L;
                for (int p = 0; p + L <= n; p++)
                {
                    bool ok = true;
                    for (int j = 0; j < L; j++)
                    {
                        if (!ReferenceEquals(_alTail[tailStart + j], al[p + j])) { ok = false; break; }
                    }
                    if (ok) { bestL = L; bestPos = p; return; }
                }
            }
        }

        static JObj BuildEvtObj(BattleEvent e)
        {
            if (e == null) return null;
            var o = new JObj();
            try
            {
                o.Add("kind", e.Kind.ToString());
                o.Add("player", e.Player); o.Add("slot", e.Slot); o.Add("card", e.CardId); o.Add("instance", e.InstanceId);
                o.Add("target_player", e.TargetPlayer); o.Add("target_slot", e.TargetSlot);
                o.Add("target_card", e.TargetCardId); o.Add("target_instance", e.TargetInstanceId);
                o.Add("amount", e.Amount); o.Add("turn", e.Turn); o.Add("ranged", e.Ranged);
                o.Add("keyword", e.Keyword); o.Add("effect", e.Effect); o.Add("ability_index", e.AbilityIndex);
                o.Add("ambush", e.PlayAmbush); o.Add("deploy_from", e.DeployFrom.ToString());
                o.Add("vulnerable_second_hit", e.IsVulnerableSecondHit); o.Add("popup_amount", e.PopupAmount);
                o.Add("damage_kind", e.DamageKind.ToString()); o.Add("counter_exempt", e.CounterExempt.ToString());
                o.Add("fully_blocked", e.DamageFullyBlocked); o.Add("heal_syphon", e.HealSyphon);
                o.Add("priority", e.Priority);
                o.Add("create_at_pos", e.CreateAtPos); o.Add("move_to_pos", e.MoveToPos); o.Add("quest_after", e.QuestPointsAfterAdd);
                JArr names = null;
                if (e.CardNames != null)
                {
                    names = new JArr();
                    for (int i = 0; i < e.CardNames.Count; i++) names.Add(e.CardNames[i]);
                }
                o.Add("card_names", names);
                JArr targets = null;
                if (e.AbilityTargetList != null)
                {
                    targets = new JArr();
                    for (int i = 0; i < e.AbilityTargetList.Count; i++)
                    {
                        BattleEventTarget t = e.AbilityTargetList[i];
                        targets.Add(new JObj().Add("player", t.Player).Add("slot", t.Slot).Add("card", t.CardId).Add("instance", t.InstanceId));
                    }
                }
                o.Add("ability_targets", targets);
                JArr rows = null;
                if (e.AbilityRowTargets != null)
                {
                    rows = new JArr();
                    for (int r = 0; r < e.AbilityRowTargets.Count; r++)
                    {
                        var row = e.AbilityRowTargets[r];
                        var ra = new JArr();
                        if (row != null)
                        {
                            for (int i = 0; i < row.Count; i++)
                            {
                                BattleEventTarget t = row[i];
                                ra.Add(new JObj().Add("player", t.Player).Add("slot", t.Slot).Add("card", t.CardId).Add("instance", t.InstanceId));
                            }
                        }
                        rows.Add(ra);
                    }
                }
                o.Add("ability_row_targets", rows);
                o.Add("ability_row_targets_object", e.AbilityRowTargetsObject);
            }
            catch (Exception ex)
            {
                return new JObj().Add("error", GameplayProbeIo.ShortEx(ex));
            }
            return o;
        }

        static void EmitEvtEntry(int index, BattleEvent e, BattleContext ctx, double now, bool backlog, bool resync)
        {
            var o = new JObj().Add("kind", "evt").Add("schema", Schema).Add("battle_id", _battleId).Add("n", index)
                .Add("event", BuildEvtObj(e))
                .Add("obs_turn", SafeInt(delegate { return ctx.Turn; })).Add("obs_active", SafeInt(delegate { return ctx.Active; }))
                .Add("t_ms", now).Add("frame", Time.frameCount).Add("app_time_s", (double)Time.time).Add("utc_ms", GameplayProbeIo.UtcMs());
            if (backlog) o.Add("backlog", true);
            if (resync) o.Add("resync", true);
            Emit(o);
        }

        static void ScanActionLog(BattleContext ctx, double now)
        {
            List<BattleEvent> al;
            try { al = ctx.ActionLog; } catch (Exception e) { ReportErrorOnce("action_log_get", e); return; }
            if (al == null) return;
            int n = al.Count;
            if (n == 0)
            {
                if (_alCursor > 0)
                {
                    EmitResync("evt", _alCursor, 0, 0, -1, now);
                    _alCursor = 0; _alLast = null; _alTail.Clear();
                }
                return;
            }
            int start;
            bool backlog = false, resync = false;
            if (_alCursor == 0 && _alEmittedTotal == 0) { start = 0; backlog = true; }
            else if (n > _alCursor && _alCursor > 0 && ReferenceEquals(al[_alCursor - 1], _alLast)) start = _alCursor;
            else if (n == _alCursor && _alCursor > 0 && ReferenceEquals(al[_alCursor - 1], _alLast)) return;
            else
            {
                int L, pos;
                FindOverlapAction(al, n, out L, out pos);
                EmitResync("evt", _alCursor, n, L, pos, now);
                if (L == 0) { start = 0; backlog = true; resync = true; }
                else { start = pos + L; resync = true; }
                for (int i = start; i < n; i++) EmitEvtEntry(i, al[i], ctx, now, backlog, resync);
                _alCursor = n; _alLast = al[n - 1]; RememberActionTail(al, n);
                _alEmittedTotal += Math.Max(0, n - start);
                return;
            }
            for (int i = start; i < n; i++) EmitEvtEntry(i, al[i], ctx, now, backlog, resync);
            _alCursor = n; _alLast = al[n - 1]; RememberActionTail(al, n);
            _alEmittedTotal += Math.Max(0, n - start);
        }

        // ------------------------------------------------------------------ state：只读载荷 + 变化/心跳落盘
        static void TickState(BattleContext ctx, double now)
        {
            string payload;
            try
            {
                _payloadSb.Length = 0;
                BuildPayload(ctx, _payloadSb);
                payload = _payloadSb.ToString();
            }
            catch (Exception e) { ReportErrorOnce("state_build", e); return; }

            bool forced = _forceSample;
            bool initial = _lastStatePayload == null;
            bool changed = !initial && !string.Equals(payload, _lastStatePayload, StringComparison.Ordinal);
            bool hb = _heartbeatMs > 0 && (now - _lastStateEmitMs) >= _heartbeatMs;
            if (!changed && !hb && !forced) return;

            string reason = forced ? "forced" : (initial ? "initial" : (changed ? "change" : "heartbeat"));
            EmitStateLine(payload, now, reason, forced ? _forceName : null);
            _lastStatePayload = payload;
            _lastStateEmitMs = now;
            _forceSample = false;
            _forceName = null;
        }

        static void EmitStateLine(string payload, double now, string reason, string name)
        {
            _lineSb.Length = 0;
            _lineSb.Append("{\"kind\":\"state\",\"schema\":\"").Append(Schema).Append("\",\"battle_id\":");
            JT.AppendInt(_lineSb, _battleId);
            _lineSb.Append(",\"seq\":");
            JT.AppendInt(_lineSb, ++_seq);
            _lineSb.Append(",\"reason\":\"").Append(reason).Append('"');
            if (!string.IsNullOrEmpty(name)) { _lineSb.Append(",\"name\":"); JT.AppendQuoted(_lineSb, name); }
            _lineSb.Append(",\"t_ms\":"); JT.AppendDouble(_lineSb, now);
            _lineSb.Append(",\"app_time_s\":"); JT.AppendDouble(_lineSb, (double)Time.time);
            _lineSb.Append(",\"frame\":"); JT.AppendInt(_lineSb, Time.frameCount);
            _lineSb.Append(",\"utc_ms\":"); JT.AppendLong(_lineSb, GameplayProbeIo.UtcMs());
            _lineSb.Append(",\"scaled_dt_ms\":"); JT.AppendFloat(_lineSb, Time.deltaTime * 1000f);
            _lineSb.Append(",\"unscaled_dt_ms\":"); JT.AppendFloat(_lineSb, Time.unscaledDeltaTime * 1000f);
            _lineSb.Append(",\"time_scale\":"); JT.AppendFloat(_lineSb, Time.timeScale);
            if (payload.Length > 0) { _lineSb.Append(','); _lineSb.Append(payload); }
            _lineSb.Append('}');
            EmitRawLine(_lineSb);
        }

        static void BuildPayload(BattleContext ctx, StringBuilder sb)
        {
            bool f = true;
            JT.Int(sb, ref f, "turn", ctx.Turn);
            JT.Int(sb, ref f, "active", ctx.Active);
            JT.Int(sb, ref f, "first_seat", ctx.FirstSeat);
            JT.Bool(sb, ref f, "is_over", ctx.IsOver);
            JT.Int(sb, ref f, "winner", ctx.Winner);
            JT.Str(sb, ref f, "outcome", OutcomeOf(ctx.Winner));
            JT.Int(sb, ref f, "forfeited_by", ctx.ForfeitedBy);
            JT.Bool(sb, ref f, "mulligan_open", ctx.MulliganOpen);
            JT.Bool(sb, ref f, "is_overtime", ctx.IsOvertime);
            JT.Int(sb, ref f, "cards_played_in_turn", ctx.CardsPlayedInTurn);
            JT.Int(sb, ref f, "effect_chain", ctx.EffectChain);

            // ---- players[2]
            JT.Key(sb, ref f, "players");
            sb.Append('[');
            for (int i = 0; i < 2; i++)
            {
                if (i > 0) sb.Append(',');
                PlayerState p = null;
                try { p = ctx.Players != null ? ctx.Players[i] : null; } catch { }
                _playerSb.Length = 0;
                bool ok = false;
                try { ok = AppendPlayer(_playerSb, p, i); }
                catch (Exception e) { ReportErrorOnce("state_player" + i, e); ok = false; }
                if (ok) sb.Append(_playerSb); else sb.Append("null");
            }
            sb.Append(']');

            BattleDriver d = _driver;

            // ---- pending（引擎侧待选/资源状态）
            bool okSec;
            _secSb.Length = 0;
            try { BuildPending(ctx, _secSb); okSec = true; } catch (Exception e) { ReportErrorOnce("state_pending", e); okSec = false; }
            if (okSec) { JT.Key(sb, ref f, "pending"); sb.Append(_secSb); } else JT.Null(sb, ref f, "pending");

            // ---- windows（driver 上的只读面板状态）
            _secSb.Length = 0;
            try { BuildWindows(d, ctx, _secSb); okSec = true; } catch (Exception e) { ReportErrorOnce("state_windows", e); okSec = false; }
            if (okSec) { JT.Key(sb, ref f, "windows"); sb.Append(_secSb); } else JT.Null(sb, ref f, "windows");

            // ---- clock / 回合计时（driver 只读 getter）
            _secSb.Length = 0;
            try { BuildClock(d, _secSb); okSec = true; } catch (Exception e) { ReportErrorOnce("state_clock", e); okSec = false; }
            if (okSec) { JT.Key(sb, ref f, "clock"); sb.Append(_secSb); } else JT.Null(sb, ref f, "clock");

            // ---- flags（结算/离开/回放/禁操作）
            _secSb.Length = 0;
            try { BuildFlags(d, _secSb); okSec = true; } catch (Exception e) { ReportErrorOnce("state_flags", e); okSec = false; }
            if (okSec) { JT.Key(sb, ref f, "flags"); sb.Append(_secSb); } else JT.Null(sb, ref f, "flags");

            // ---- tutorial / post-battle script（driver 只读 getter）
            _secSb.Length = 0;
            try { BuildTutorial(d, _secSb); okSec = true; } catch (Exception e) { ReportErrorOnce("state_tutorial", e); okSec = false; }
            if (okSec) { JT.Key(sb, ref f, "tutorial"); sb.Append(_secSb); } else JT.Null(sb, ref f, "tutorial");

            // ---- hud（只读 Label.Text；观感仍以截图为准）
            _secSb.Length = 0;
            try { BuildHud(d, _secSb); okSec = true; } catch (Exception e) { ReportErrorOnce("state_hud", e); okSec = false; }
            if (okSec) { JT.Key(sb, ref f, "hud"); sb.Append(_secSb); } else JT.Null(sb, ref f, "hud");

            // ---- recording_live（录像头/落盘态；回放闭环用）
            _secSb.Length = 0;
            try { BuildRecordingLive(d, _secSb); okSec = true; } catch (Exception e) { ReportErrorOnce("state_recording", e); okSec = false; }
            if (okSec) { JT.Key(sb, ref f, "recording_live"); sb.Append(_secSb); } else JT.Null(sb, ref f, "recording_live");
        }

        static bool AppendPlayer(StringBuilder sb, PlayerState p, int seat)
        {
            if (p == null) { sb.Append("null"); return true; }
            bool f = true;
            sb.Append('{');
            JT.Int(sb, ref f, "seat", seat);
            JT.Str(sb, ref f, "name", p.Name);
            JT.Int(sb, ref f, "energy", p.Energy);
            JT.Int(sb, ref f, "max_energy", p.MaxEnergy);
            JT.Int(sb, ref f, "faith", p.Faith);
            JT.Int(sb, ref f, "spirit_stones", p.SpiritStones);
            JT.Int(sb, ref f, "quest_points", p.QuestPoints);
            JT.Int(sb, ref f, "quest_milestone", p.QuestMilestone);
            JT.Int(sb, ref f, "secrets_played", p.SecretsPlayed);
            JT.Int(sb, ref f, "turn_count", p.TurnCount);
            JT.Int(sb, ref f, "mana_carry", p.ManaCarry);
            JT.Int(sb, ref f, "fatigue", p.Fatigue);
            JT.Int(sb, ref f, "psychic_mana", p.PsychicMana);
            JT.Int(sb, ref f, "plasma_mana", p.PlasmaMana);
            JT.Int(sb, ref f, "deck_count", p.Deck != null ? p.Deck.Count : 0);
            JT.Int(sb, ref f, "hand_count", p.Hand != null ? p.Hand.Count : 0);
            JT.Int(sb, ref f, "cemetery_count", p.Discard != null ? p.Discard.Count : 0);
            JT.Bool(sb, ref f, "is_defeated", p.IsDefeated);

            // warlord（与 Board[WarlordSlot] 同一对象；这里单列方便对英雄血量）
            if (p.Warlord == null) JT.Null(sb, ref f, "warlord");
            else
            {
                JT.Key(sb, ref f, "warlord");
                sb.Append('{');
                bool uf = true;
                AppendUnitFields(sb, ref uf, p.Warlord);
                sb.Append('}');
            }

            // hand
            JT.Key(sb, ref f, "hand");
            sb.Append('[');
            var hand = p.Hand;
            if (hand != null)
            {
                for (int i = 0; i < hand.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    AppendHandCard(sb, hand[i]);
                }
            }
            sb.Append(']');

            // board（按原始 slot 升序；含督军）
            JT.Key(sb, ref f, "board");
            sb.Append('[');
            var board = p.Board;
            bool firstUnit = true;
            if (board != null)
            {
                for (int s = 0; s < board.Length; s++)
                {
                    UnitState u = board[s];
                    if (u == null) continue;
                    if (!firstUnit) sb.Append(',');
                    firstUnit = false;
                    sb.Append('{');
                    bool uf = true;
                    JT.Int(sb, ref uf, "slot", s);
                    AppendUnitFields(sb, ref uf, u);
                    sb.Append('}');
                }
            }
            sb.Append(']');

            // cemetery (= PlayerState.Discard；banished-from-cemetery 的私有集合未拆)
            JT.Key(sb, ref f, "cemetery_ids");
            sb.Append('[');
            var disc = p.Discard;
            if (disc != null)
            {
                for (int k = 0; k < disc.Count; k++)
                {
                    if (k > 0) sb.Append(',');
                    CardInstance ci = disc[k];
                    JT.AppendQuoted(sb, ci != null && ci.Card != null ? ci.Card.Id : null);
                }
            }
            sb.Append(']');
            sb.Append('}');
            return true;
        }

        static void AppendHandCard(StringBuilder sb, CardInstance inst)
        {
            if (inst == null) { sb.Append("null"); return; }
            CardDef c = inst.Card;
            bool f = true;
            sb.Append('{');
            JT.Int(sb, ref f, "instance", inst.Id);
            JT.Str(sb, ref f, "card", c != null ? c.Id : null);
            JT.Str(sb, ref f, "name", c != null ? c.Name : null);
            JT.Int(sb, ref f, "card_cost", c != null ? c.Cost : -1);
            JT.Int(sb, ref f, "cost_delta", inst.CostDelta);
            sb.Append('}');
        }

        static void AppendUnitFields(StringBuilder sb, ref bool f, UnitState u)
        {
            JT.Int(sb, ref f, "instance", u.InstanceId);
            JT.Str(sb, ref f, "card", u.Card != null ? u.Card.Id : null);
            JT.Str(sb, ref f, "name", u.Name);
            JT.Bool(sb, ref f, "warlord", u.IsWarlord);
            JT.Int(sb, ref f, "health", u.Health);
            JT.Int(sb, ref f, "max_health", u.MaxHealth);
            JT.Int(sb, ref f, "attack", u.Attack);
            JT.Int(sb, ref f, "ranged_attack", u.RangedAttack);
            JT.Int(sb, ref f, "armor", u.Armor);
            JT.Bool(sb, ref f, "exhausted", u.Exhausted);
            JT.Bool(sb, ref f, "summon_sickness", u.SummonSickness);
            JT.Bool(sb, ref f, "cannot_attack", u.CannotAttackThisTurn);
            JT.Int(sb, ref f, "attacks_this_turn", u.AttacksThisTurn);
            JT.Int(sb, ref f, "last_attack_type", u.LastAttackType);
            JT.Int(sb, ref f, "current_attack_type", u.CurrentAttackType);
            JT.Bool(sb, ref f, "remnant", u.IsRemnant);
            JT.Bool(sb, ref f, "leaving_remnant", u.IsLeavingRemnant);
            JT.Bool(sb, ref f, "face_down", u.FaceDown);
            JT.Bool(sb, ref f, "alive", u.IsAlive);
            JT.Int(sb, ref f, "play_order", u.PlayOrder);
            JT.Int(sb, ref f, "deployed_turn", u.DeployedTurn);
            JT.Bool(sb, ref f, "used_active", u.UsedActiveAbilityThisTurn);
            JT.Bool(sb, ref f, "duty_used", u.DutyUsed);
            JT.Bool(sb, ref f, "prayed", u.Prayed);
            // keywords：JSON 对象；键序 = Dictionary 枚举序（不稳定，对拍按 key）
            JT.Key(sb, ref f, "keywords");
            sb.Append('{');
            var kw = u.Keywords;
            bool kf = true;
            if (kw != null)
            {
                foreach (var kv in kw)
                {
                    if (!kf) sb.Append(',');
                    kf = false;
                    JT.AppendQuoted(sb, kv.Key);
                    sb.Append(':');
                    JT.AppendInt(sb, kv.Value);
                }
            }
            sb.Append('}');
        }

        static void BuildPending(BattleContext ctx, StringBuilder sb)
        {
            bool f = true;
            sb.Append('{');
            JT.Int(sb, ref f, "choose_sites", ctx.ChooseSites);
            JT.Int(sb, ref f, "choose_answered", ctx.ChooseAnswered);
            JT.Key(sb, ref f, "choose_picks");
            sb.Append('[');
            bool first = true;
            if (ctx.ChoosePicks != null)
            {
                foreach (int v in ctx.ChoosePicks) { if (!first) sb.Append(','); first = false; JT.AppendInt(sb, v); }
            }
            sb.Append(']');
            JT.Key(sb, ref f, "choose_card_ids");
            sb.Append('[');
            first = true;
            if (ctx.ChooseCardIds != null)
            {
                foreach (string s in ctx.ChooseCardIds) { if (!first) sb.Append(','); first = false; JT.AppendQuoted(sb, s); }
            }
            sb.Append(']');
            JT.Key(sb, ref f, "choice_options");
            sb.Append('[');
            var opts = ctx.ChoiceOptions;
            if (opts != null)
            {
                for (int i = 0; i < opts.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    CardDef def = opts[i];
                    JT.AppendQuoted(sb, def != null ? def.Id : null);
                }
            }
            sb.Append(']');
            JT.Str(sb, ref f, "choice_source", ctx.ChoiceOptionsSource != null ? ctx.ChoiceOptionsSource.Id : null);
            JT.Bool(sb, ref f, "offensive_chosen", ctx.OffensiveChosen);
            JT.Int(sb, ref f, "offensive_slot", ctx.OffensiveSlotIdx);
            JT.Int(sb, ref f, "offensive_seat", ctx.OffensiveSeat);
            JT.Str(sb, ref f, "offensive_env", ctx.OffensiveEnvSO);
            JT.Int(sb, ref f, "defensive_slot", ctx.DefensiveSlotIdx);
            JT.Bool(sb, ref f, "has_tutorial", ctx.Tutorial != null);
            JT.Bool(sb, ref f, "has_campaign_stage", ctx.CampaignStage != null);
            sb.Append('}');
        }

        static void BuildWindows(BattleDriver d, BattleContext ctx, StringBuilder sb)
        {
            ChoosePanel choose = d.Choose;
            MulliganPanel mul = d.Mulligan;
            EndPanel end = d.End;
            SettingsPanel set = d.Settings;
            WaitBanner wait = d.Wait;
            CardDisplayWindow cd = d.CardDisplay;
            ReplayBar rb = d.Replay;
            ErrorMessageBanner eb = d.ErrorBanner;

            bool f = true;
            sb.Append('{');
            JT.BoolN(sb, ref f, "choose_open", choose != null ? (bool?)choose.Visible : null);
            JT.Str(sb, ref f, "choose_mode", choose != null ? choose.Mode.ToString() : null);
            JT.IntN(sb, ref f, "choose_cards", choose != null ? (int?)choose.CardCount : null);
            JT.Int(sb, ref f, "choose_ask_index", d.ChooseAskIndex);
            JT.Int(sb, ref f, "choose_option_count", d.ChooseOptionCount);
            JT.Bool(sb, ref f, "awaiting_play_target", d.AwaitingPlayTarget);
            JT.BoolN(sb, ref f, "mulligan_panel", mul != null ? (bool?)mul.Visible : null);
            JT.Bool(sb, ref f, "in_mulligan", d.InMulligan);
            JT.Flt(sb, ref f, "mulligan_seconds_left", d.MulliganSecondsLeft);
            JT.Bool(sb, ref f, "ctx_mulligan_open", ctx.MulliganOpen);
            JT.BoolN(sb, ref f, "settings_open", set != null ? (bool?)set.Visible : null);
            JT.BoolN(sb, ref f, "wait_banner", wait != null ? (bool?)wait.Visible : null);
            JT.BoolN(sb, ref f, "card_display_open", cd != null ? (bool?)cd.Visible : null);
            JT.BoolN(sb, ref f, "end_visible", end != null ? (bool?)end.Visible : null);
            JT.BoolN(sb, ref f, "end_content", end != null ? (bool?)end.ContentVisible : null);
            JT.BoolN(sb, ref f, "end_title", end != null ? (bool?)end.TitleVisible : null);
            JT.BoolN(sb, ref f, "end_exit_ready", end != null ? (bool?)end.ExitReady : null);
            JT.Str(sb, ref f, "end_outcome", end != null ? end.Outcome.ToString() : null);
            JT.IntN(sb, ref f, "end_shown_skulls", end != null ? (int?)end.ShownSkulls : null);
            JT.Str(sb, ref f, "end_sub_text", end != null ? end.SubText : null);
            JT.BoolN(sb, ref f, "replay_bar", rb != null ? (bool?)rb.HolderVisible : null);
            JT.IntN(sb, ref f, "error_visible_count", eb != null ? (int?)eb.VisibleCount : null);
            JT.Str(sb, ref f, "error_last_shown", eb != null ? eb.LastShownText : null);
            sb.Append('}');
        }

        static void BuildClock(BattleDriver d, StringBuilder sb)
        {
            bool f = true;
            sb.Append('{');
            JT.Flt(sb, ref f, "left", d.ClockLeft);
            JT.Bool(sb, ref f, "counting_down", d.ClockCountingDown);
            JT.Bool(sb, ref f, "no_actions_latched", d.NoActionsLatched);
            JT.Bool(sb, ref f, "hurry_said", d.HurrySaidThisTurn);
            JT.Int(sb, ref f, "timeline_pending", d.TimelinePending);
            JT.Flt(sb, ref f, "driver_clock", d.Clock);
            JT.Int(sb, ref f, "turn_heads_up_holds", d.TurnHeadsUpHolds);
            JT.Int(sb, ref f, "cards_played_this_turn", d.CardsPlayedThisTurn);
            sb.Append('}');
        }

        static void BuildFlags(BattleDriver d, StringBuilder sb)
        {
            bool f = true;
            sb.Append('{');
            JT.Int(sb, ref f, "my_seat", d.MyIndex);
            JT.Bool(sb, ref f, "settled", d.Settled);
            JT.Int(sb, ref f, "settle_count", d.SettleCount);
            JT.Bool(sb, ref f, "leave_requested", d.LeaveRequested);
            JT.Int(sb, ref f, "leave_count", d.LeaveCount);
            JT.Bool(sb, ref f, "replay_session", d.ReplaySession);
            JT.Bool(sb, ref f, "replay_paused", d.ReplayPaused);
            JT.Bool(sb, ref f, "replay_playback_finished", d.ReplayPlaybackFinished);
            JT.Bool(sb, ref f, "player_input_frozen", d.PlayerInputFrozen);
            JT.Bool(sb, ref f, "net_clock_paused", d.NetClockPaused);
            JT.Bool(sb, ref f, "ai_drives_opponent", d.AiShouldDriveOpponent);
            JT.Int(sb, ref f, "replay_cursor_divergence", d.ReplayCursorDivergenceForTest);
            // 回放闭环（E5-01/03/04）：全部为 driver 的公开只读 getter（读私有字段）
            JT.Bool(sb, ref f, "replay_same", d.ReplaySameForTest);
            JT.Bool(sb, ref f, "replay_finished_for_test", d.ReplayFinishedForTest);
            JT.Int(sb, ref f, "replay_cursor", d.ReplayCursorForTest);
            JT.Int(sb, ref f, "replay_load_error_count", d.ReplayLoadErrorCountForTest);
            JT.Str(sb, ref f, "replay_last_load_error", d.LastReplayLoadErrorForTest);
            JT.Int(sb, ref f, "replay_divergence_test", d.ReplayDivergenceForTest);
            sb.Append('}');
        }

        static void BuildTutorial(BattleDriver d, StringBuilder sb)
        {
            bool f = true;
            sb.Append('{');
            JT.Bool(sb, ref f, "waiting_tip", d.TutorialWaitingForTip);
            JT.Flt(sb, ref f, "tip_elapsed", d.TutorialTipElapsed);
            JT.Flt(sb, ref f, "tip_limit", d.TutorialTipLimit);
            JT.Bool(sb, ref f, "tip_prevent_skip", d.TutorialTipPreventSkip);
            JT.Bool(sb, ref f, "tip_with_continue", d.TutorialTipWithContinue);
            JT.Bool(sb, ref f, "script_wait_armed", d.TutorialScriptWaitArmed);
            JT.Flt(sb, ref f, "script_wait_left", d.TutorialScriptWaitLeft);
            JT.Bool(sb, ref f, "skip_clicked", d.TutorialSkipClicked);
            JT.Bool(sb, ref f, "skips_normal_end", d.TutorialSkipsNormalEndForTest);
            JT.Bool(sb, ref f, "post_available", d.PostBattleScriptAvailableForTest);
            JT.Bool(sb, ref f, "post_started", d.PostBattleScriptStarted);
            JT.Int(sb, ref f, "post_count", d.PostBattleScriptCount);
            JT.Int(sb, ref f, "post_step", d.PostBattleScriptStep);
            JT.Int(sb, ref f, "post_executed", d.PostBattleScriptExecuted);
            JT.Bool(sb, ref f, "post_done", d.PostBattleScriptDone);
            sb.Append('}');
        }

        static void BuildHud(BattleDriver d, StringBuilder sb)
        {
            bool f = true;
            sb.Append('{');
            JT.Str(sb, ref f, "end_turn_text", d.EndTurnText);
            JT.Str(sb, ref f, "my_energy_text", d.MyEnergyText);
            JT.Str(sb, ref f, "foe_energy_text", d.FoeEnergyText);
            JT.Str(sb, ref f, "my_hand_text", d.MyHandText);
            JT.Str(sb, ref f, "my_pile_text", d.MyPileText);
            JT.Str(sb, ref f, "foe_pile_text", d.FoePileText);
            JT.Str(sb, ref f, "skull_score_text", d.SkullScoreText);
            sb.Append('}');
        }

        static void BuildRecordingLive(BattleDriver d, StringBuilder sb)
        {
            ReplayRecord rec = d.Recording;
            if (rec == null) { sb.Append("null"); return; }
            bool f = true;
            sb.Append('{');
            JT.Str(sb, ref f, "saved_at", rec.savedAt);
            JT.Int(sb, ref f, "version", rec.version);
            JT.Int(sb, ref f, "my_seat", rec.mySeat);
            JT.Int(sb, ref f, "result", rec.result);
            JT.Int(sb, ref f, "final_hash", rec.finalHash);
            JT.Int(sb, ref f, "start_full_hash", rec.startFullHash);
            JT.Int(sb, ref f, "trace_full_len", rec.traceFull != null ? rec.traceFull.Length : 0);
            JT.Int(sb, ref f, "actions_len", rec.actions != null ? rec.actions.Count : 0);
            JT.Int(sb, ref f, "trace_len", rec.trace != null ? rec.trace.Count : 0);
            JT.Str(sb, ref f, "my_hero", rec.myHero);
            JT.Str(sb, ref f, "foe_hero", rec.foeHero);
            JT.Int(sb, ref f, "tutorial_stage", rec.tutorialStage);
            JT.Int(sb, ref f, "bot_seat_plus2", rec.botSeatPlus2);
            JT.Int(sb, ref f, "mulligan_plus1", rec.mulliganPlus1);
            sb.Append('}');
        }

        // ------------------------------------------------------------------ 控制文件（只读外部指令；不改游戏状态）
        static void PollControl()
        {
            double now = GameplayProbeIo.NowMs();
            if (now < _nextCtlPollMs) return;
            _nextCtlPollMs = now + 50.0;
            try
            {
                if (!File.Exists(_controlPath)) return;
                long len = new FileInfo(_controlPath).Length;
                if (len < _ctlOffset) { _ctlOffset = 0; _ctlPending.Clear(); }   // 被截断/重建 → 从头读
                if (len == _ctlOffset) return;
                int want = (int)Math.Min(len - _ctlOffset, 1 << 20);
                byte[] buf = new byte[want];
                using (var fs = new FileStream(_controlPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    fs.Seek(_ctlOffset, SeekOrigin.Begin);
                    int got = 0;
                    while (got < want)
                    {
                        int r = fs.Read(buf, got, want - got);
                        if (r <= 0) break;
                        got += r;
                    }
                    _ctlOffset += got;
                    for (int i = 0; i < got; i++)
                    {
                        byte b = buf[i];
                        if (b == (byte)'\n')
                        {
                            string line = Encoding.UTF8.GetString(_ctlPending.ToArray()).Trim();
                            _ctlPending.Clear();
                            if (line.Length > 0) HandleControlLine(line);
                        }
                        else if (b != (byte)'\r')
                        {
                            if (_ctlPending.Count < 65536) _ctlPending.Add(b);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (!_ctlWarned) { _ctlWarned = true; ReportErrorOnce("control_read", e); }
            }
        }

        /// <summary>从一行扁平 JSON 里取字符串字段（仅够读我们自己的控制行；不做完整 JSON 解析）。</summary>
        static bool TryFieldString(string line, string key, out string val)
        {
            val = null;
            string pat = "\"" + key + "\"";
            int i = line.IndexOf(pat, StringComparison.Ordinal);
            if (i < 0) return false;
            i += pat.Length;
            while (i < line.Length && char.IsWhiteSpace(line[i])) i++;
            if (i >= line.Length || line[i] != ':') return false;
            i++;
            while (i < line.Length && char.IsWhiteSpace(line[i])) i++;
            if (i >= line.Length || line[i] != '"') return false;
            i++;
            var sb = new StringBuilder(32);
            while (i < line.Length)
            {
                char c = line[i++];
                if (c == '"') { val = sb.ToString(); return true; }
                if (c == '\\')
                {
                    if (i >= line.Length) return false;
                    char e = line[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (i + 4 <= line.Length)
                            {
                                int code;
                                if (int.TryParse(line.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out code))
                                    sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            return false;
        }

        static void EmitControlAck(string cmd, string extraKey = null, string extraVal = null)
        {
            double now = GameplayProbeIo.NowMs();
            var o = new JObj().Add("kind", "control_ack").Add("schema", Schema).Add("cmd", cmd)
                .Add("battle_id", _battleId).Add("stopped", _stopped).Add("capped", _file != null && _file.Capped)
                .Add("t_ms", now).Add("frame", Time.frameCount);
            if (extraKey != null) o.Add(extraKey, extraVal);
            Emit(o);
            if (_file != null) _file.Flush();
        }

        static void HandleControlLine(string line)
        {
            string cmd;
            if (!TryFieldString(line, "cmd", out cmd) || string.IsNullOrEmpty(cmd))
            {
                Emit(new JObj().Add("kind", "error").Add("schema", Schema).Add("code", "bad_control_line")
                    .Add("msg", line.Length > 200 ? line.Substring(0, 200) : line).Add("t_ms", GameplayProbeIo.NowMs()).Add("frame", Time.frameCount));
                return;
            }
            string name = null, detail = null;
            switch (cmd)
            {
                case "marker":
                    TryFieldString(line, "name", out name);
                    TryFieldString(line, "detail", out detail);
                    Marker(name ?? "marker", detail);
                    break;
                case "snapshot":
                    TryFieldString(line, "name", out name);
                    _forceSample = true; _forceName = name ?? "forced";
                    break;
                case "stop":
                    _stopped = true;
                    EmitControlAck("stop");
                    break;
                case "start":
                    _stopped = false; _forceSample = true; _forceName = "resume";
                    EmitControlAck("start");
                    break;
                case "ping":
                    EmitControlAck("ping", "pong", "ok");
                    break;
                case "flush":
                    if (_file != null) _file.Flush();
                    EmitControlAck("flush");
                    break;
                default:
                    Emit(new JObj().Add("kind", "error").Add("schema", Schema).Add("code", "unknown_cmd").Add("cmd", cmd)
                        .Add("t_ms", GameplayProbeIo.NowMs()).Add("frame", Time.frameCount));
                    break;
            }
        }

        // ------------------------------------------------------------------ 小工具（失败不抛给游戏）
        static string SafeStr(Func<string> get) { try { return get(); } catch { return null; } }
        static bool SafeBool(Func<bool> get) { try { return get(); } catch { return false; } }
        static int SafeInt(Func<int> get) { try { return get(); } catch { return -1; } }
        static double SafeDouble(Func<double> get) { try { return get(); } catch { return double.NaN; } }
        static JObj SafeObj(Func<JObj> get) { try { return get(); } catch { return null; } }
    }
}
