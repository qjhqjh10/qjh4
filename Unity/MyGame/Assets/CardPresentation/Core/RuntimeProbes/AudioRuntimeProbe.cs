// AudioRuntimeProbe.cs — 会话446/447 · D4 复刻玩法域（E）音频运行时只读探针（默认休眠）
//
// 目的：给「原版离线 SfxProbe(sfx.tsv/sfxsrc.tsv) / AudioDiagProbe(audiodiag.tsv) ↔ D4 PlayerBuild 真实运行」提供
//       音频侧动态数据。设计/映射/未实现边界见：资料/完全复刻/方案/运行时探针分域/Gameplay_Battle_Audio_VFX_探针设计.md
//
// 启用（只认专用环境变量；未设置 ⇒ 零对象、零文件）：
//   · WF_AUDIO_TRACE_DIR=<目录>           必需；输出 <dir>/audio_trace.jsonl（wf-audio-trace/1，side=replica）
//   · WF_AUDIO_TRACE_INTERVAL_MS（默认 100） mixer / AudioSource / 冷却表 的采样间隔
//   · WF_AUDIO_TRACE_HEARTBEAT_MS（默认 2000；0=不写静默心跳）    audio_state 无变化时的心跳
//   · WF_AUDIO_TRACE_SOURCES（默认 1；0=不扫场景 AudioSource，只看 WFSoundPlayer 池）
//   · WF_AUDIO_TRACE_MAX_MB（默认 64；0=不限）
//
// 记录 kind：
//   meta        首行：schema / 构建信息 / 各观测点在本次构建里是否成功反射到（observers）
//   sfx_battle  逐条出队日志：D4 BattleSfx.Log（public static readonly List<PlayRecord>，上限 MaxLog=512）的**增量**
//               {field, clip, at, length, audible(=clip!=null), clock, queue_len, played_total, drained_total, throttled_total,
//                last_legacy_volume, wfs_played_total}
//               · field = BattleSfx 的原版字段名（drawCardFromDeck/…）；clip = 实际交给 PlayOneShot 的 AudioClip.name；
//                 clip==null = 被冷却挡掉 / 池外原因没响（出队日志，不是播放次数）
//               · at = BattleSfx.Clock（该类自己的时钟，秒）；t_ms = 探针观察时刻
//   sfx_counters 公开计数器变化：BattleSfx.{Played,Throttled,Drained,QueueLength,LastField,LastClip,Clock,LastLegacyPlayVolume}
//               WFSoundPlayer.{Played,Throttled,Dropped,Enabled,LastCueThrottled}；RemnantSfx.{Played,Throttled,CueMisses,Last*}；
//               WindowSounds.{Played,Throttled,LastCue,LastClip}（只有变化才写）
//   cue_stamps  WFSoundPlayer 私有冷却表 _lastAt（Dictionary<WFSoundCue,float>，只读遍历）的变化：
//               {cue,last_at,cooldown,min_pitch,max_pitch,min_volume,max_volume}。**这是产品自己的时间戳缓存**：
//               CanPlayByCooldown 通过即写戳（在挑 clip/租源之前）⇒ 只能说明「该 cue 被请求且过了冷却」，不等于一定出声；
//               采样间隔内同一 cue 多次只看到最后一个戳；真实出声以 sfx_battle（clip≠null）与 AudioSource.isPlaying 为准。
//   audio_state 间隔/变化采样：AudioListener.volume/pause；三滑条（反射 WarpforgeAudio 私有静态字段，不触发 Ensure）；
//               主 mixer（VolumeMaster/VolumeFX/VolumeJingles/VolumeMusic/VolumeVoices 的 GetFloat 原始 dB 与 ok）、
//               Music 子 mixer（TrackLowVolume/TrackMediumVolume/TrackHighVolume）、FX 子 mixer；
//               WFSoundPlayer 池（反射 _pool 的 20 颗 AudioSource 原始 isPlaying/pitch/spatial_blend/group/time/timeSamples…）；
//               场景内全部 AudioSource（FindObjectsByType Include inactive）：playing[]=isPlaying==true 的逐项原始值，
//               configured[]=未在播但 clip≠null 的（已配置/暂停的 BGM 三轨等）。
//   trace_end / error
//
// 声明（不伪造）：本探针**不拦截任何播放调用**、不改产品一行。因此：
//   · 没有统一的「cue 名 + 实际 clip + 调用者栈」逐次拦截；sfx_battle 只覆盖走 BattleSfx 队列的出队记录；
//     cue_stamps 是 WFSoundPlayer 冷却表增量；VoiceLines/UnitChatPanel 等直接 AudioSource.Play 的语音只体现在
//     audio_state 的 scene AudioSource（clip 名、音量、进度）里，没有卡 id/事件名关联 —— 需要正式事件 hook 见设计文档 §6。
//   · AudioMixer 当前快照名无公开 getter；只记录暴露参数（dB）原始读数，不推断当前快照。
// 只读边界：只读公开 static 字段/getter、AudioMixer.GetFloat、AudioSource 只读属性与 WFSoundPlayer._pool/_lastAt 的反射读取；
//   不调用任何 Set*/Play*/Ensure*/Reset*/Tick 方法（BattleSfx.Log 的读取也不会触发 Tick）。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using WarpforgeVFX;

namespace CardPresentation
{
    public static class AudioRuntimeProbe
    {
        public const string Schema = "wf-audio-trace/1";
        public const string ProbeName = "AudioRuntimeProbe";
        public const int ProbeVersion = 1;
        public const string TraceFileName = "audio_trace.jsonl";
        const int TailKeep = 16;

        static readonly string Dir = GameplayProbeIo.CleanDir(GameplayProbeIo.Env("WF_AUDIO_TRACE_DIR"));
        /// <summary>只有 WF_AUDIO_TRACE_DIR 非空才启用（专用门控；不跟随 WF_RUNTIME_DIR，避免外壳采样被音频扫描干扰）。</summary>
        public static bool Enabled { get { return Dir != null; } }

        static GameplayTraceFile _file;
        static GameObject _pumpGo;
        static bool _installFailed, _shutdown, _dirty;
        static int _intervalMs, _heartbeatMs, _seq;
        static bool _scanSources;
        static double _lastSampleMs, _lastStateEmitMs;
        static string _lastStatePayload;
        static readonly ProbeErrorOnce _err = new ProbeErrorOnce();
        static readonly StringBuilder _lineSb = new StringBuilder(16384);

        // ---- 公开计数器缓存（上一帧）
        static int _bPlayed, _bThrottled, _bDrained, _bQueue;
        static string _bLastField, _bLastClip;
        static float _bClock, _bLegacyVol = -1f;
        static int _wPlayed, _wThrottled, _wDropped;
        static bool _wEnabled = true, _wLastThrottled;
        static int _rPlayed, _rThrottled, _rMisses;
        static int _uPlayed, _uThrottled;
        static string _uLastCue, _uLastClip;

        // ---- BattleSfx.Log 增量水位 + 尾锚（PlayRecord 是值类型，用字段值比对）
        static int _sxCursor, _sxEmitted;
        static BattleSfx.PlayRecord _sxLast;
        static bool _sxHasLast;
        static readonly List<BattleSfx.PlayRecord> _sxTail = new List<BattleSfx.PlayRecord>(TailKeep + 1);

        // ---- WFSoundPlayer._lastAt 快照
        static Dictionary<string, float> _stamps = new Dictionary<string, float>(StringComparer.Ordinal);

        // ---- 反射（只找字段，不写；找不到记 null → meta.observers=false，运行静默跳过）
        static FieldInfo F(Type t, string name, bool isStatic = true)
        {
            try
            {
                if (t == null) return null;
                var flags = BindingFlags.NonPublic | (isStatic ? BindingFlags.Static : BindingFlags.Instance);
                return t.GetField(name, flags);
            }
            catch { return null; }
        }

        static readonly FieldInfo FaMixer = F(typeof(WarpforgeAudio), "_mixer");
        static readonly FieldInfo FaMusicMixer = F(typeof(WarpforgeAudio), "_musicMixer");
        static readonly FieldInfo FaFxMixer = F(typeof(WarpforgeAudio), "_fxMixer");
        static readonly FieldInfo FaMusic = F(typeof(WarpforgeAudio), "_music");
        static readonly FieldInfo FaFx = F(typeof(WarpforgeAudio), "_fx");
        static readonly FieldInfo FaVo = F(typeof(WarpforgeAudio), "_vo");
        static readonly FieldInfo FaJingle = F(typeof(WarpforgeAudio), "_jingle");
        static readonly FieldInfo WfPool = F(typeof(WFSoundPlayer), "_pool");
        static readonly FieldInfo WfRoot = F(typeof(WFSoundPlayer), "_root");
        static readonly FieldInfo WfLastAt = F(typeof(WFSoundPlayer), "_lastAt");

        static readonly string[] MainParams = { "VolumeMaster", "VolumeFX", "VolumeJingles", "VolumeMusic", "VolumeVoices" };
        static readonly string[] MusicParams = { "TrackLowVolume", "TrackMediumVolume", "TrackHighVolume" };
        static readonly string[] FxParams = new string[0];

        // ------------------------------------------------------------------ 安装 / 生命周期
        public static bool Install()
        {
            if (!Enabled) return false;
            if (_pumpGo != null) return true;
            if (_installFailed) return false;
            try
            {
                Directory.CreateDirectory(Dir);
                _intervalMs = GameplayProbeIo.EnvInt("WF_AUDIO_TRACE_INTERVAL_MS", 100, 16, 10000);
                _heartbeatMs = GameplayProbeIo.EnvInt("WF_AUDIO_TRACE_HEARTBEAT_MS", 2000, 0, 3600000);
                _scanSources = GameplayProbeIo.EnvInt("WF_AUDIO_TRACE_SOURCES", 1, 0, 1) != 0;
                int maxMb = GameplayProbeIo.EnvInt("WF_AUDIO_TRACE_MAX_MB", 64, 0, 4096);
                _file = new GameplayTraceFile(Path.Combine(Dir, TraceFileName), (long)maxMb * 1024L * 1024L);
                if (!_file.Ok)
                {
                    _installFailed = true;
                    try { Debug.LogWarning("[AudioRuntimeProbe] 打开 trace 失败（探针关闭，不影响游戏）：" + _file.LastError); } catch { }
                    return false;
                }
                WriteMeta();
                _pumpGo = new GameObject("~AudioRuntimePump");
                UnityEngine.Object.DontDestroyOnLoad(_pumpGo);
                _pumpGo.AddComponent<AudioRuntimePump>();
                return true;
            }
            catch (Exception e)
            {
                _installFailed = true;
                try { Debug.LogWarning("[AudioRuntimeProbe] 初始化失败（探针关闭，不影响游戏）：" + GameplayProbeIo.ShortEx(e)); } catch { }
                try { if (_file != null) _file.Dispose(); } catch { }
                _file = null; _pumpGo = null;
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot() { try { Install(); } catch { /* 探针绝不影响启动 */ } }

        public sealed class AudioRuntimePump : MonoBehaviour
        {
            void LateUpdate() { AudioRuntimeProbe.Tick(); }
            void OnApplicationQuit() { AudioRuntimeProbe.Shutdown(); }
            void OnDestroy() { AudioRuntimeProbe.Shutdown(); }
        }

        public static void Flush() { try { if (_file != null) _file.Flush(); } catch { } }

        internal static void Shutdown()
        {
            if (_shutdown || _file == null) return;
            _shutdown = true;
            try
            {
                Emit(new JObj().Add("kind", "trace_end").Add("schema", Schema).Add("capped", _file.Capped)
                    .Add("bytes_written", _file.BytesWritten).Add("t_ms", GameplayProbeIo.NowMs()).Add("frame", Time.frameCount));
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

        static void ReportErrorOnce(string code, Exception e)
        {
            if (!_err.First(code)) return;
            try { Debug.LogWarning("[AudioRuntimeProbe] " + code + ": " + GameplayProbeIo.ShortEx(e)); } catch { }
            try
            {
                Emit(new JObj().Add("kind", "error").Add("schema", Schema).Add("code", code)
                    .Add("msg", GameplayProbeIo.ShortEx(e)).Add("t_ms", GameplayProbeIo.NowMs()).Add("frame", Time.frameCount));
            }
            catch { }
        }

        static void WriteMeta()
        {
            var obs = new JObj()
                .Add("BattleSfx.Log", typeof(BattleSfx).GetField("Log") != null)
                .Add("WFSoundPlayer.Played", true).Add("RemnantSfx.Played", true).Add("WindowSounds.Played", true)
                .Add("WarpforgeAudio._mixer", FaMixer != null).Add("WarpforgeAudio._musicMixer", FaMusicMixer != null)
                .Add("WarpforgeAudio._fxMixer", FaFxMixer != null)
                .Add("WarpforgeAudio._music", FaMusic != null).Add("WarpforgeAudio._fx", FaFx != null).Add("WarpforgeAudio._vo", FaVo != null)
                .Add("WarpforgeAudio._jingle", FaJingle != null)
                .Add("WFSoundPlayer._pool", WfPool != null).Add("WFSoundPlayer._root", WfRoot != null).Add("WFSoundPlayer._lastAt", WfLastAt != null);
            var o = new JObj()
                .Add("kind", "meta").Add("schema", Schema).Add("side", "replica")
                .Add("probe", ProbeName).Add("probeVersion", ProbeVersion).Add("domain", "E.audio")
                .Add("unity", SafeStr(delegate { return Application.unityVersion; }))
                .Add("platform", SafeStr(delegate { return Application.platform.ToString(); }))
                .Add("isEditor", SafeBool(delegate { return Application.isEditor; }))
                .Add("screen", SafeStr(delegate { return Screen.width + "x" + Screen.height; }))
                .Add("utc", GameplayProbeIo.UtcIso()).Add("utc_ms", GameplayProbeIo.UtcMs())
                .Add("started_t_ms", GameplayProbeIo.NowMs())
                .Add("app_time_s", SafeDouble(delegate { return (double)Time.time; }))
                .Add("frame", SafeInt(delegate { return Time.frameCount; }))
                .Add("output_sample_rate", SafeInt(delegate { return AudioSettings.outputSampleRate; }))
                .Add("env_gate", "WF_AUDIO_TRACE_DIR")
                .Add("trace_file", TraceFileName)
                .Add("interval_ms", _intervalMs).Add("heartbeat_ms", _heartbeatMs).Add("scan_scene_sources", _scanSources)
                .Add("observers", obs)
                .Add("notes", "只读无侵入：不 Hook 播放调用、不调 Ensure/Play/Set。sfx_battle=BattleSfx.Log 出队日志增量（clip==null 表示没响）；cue_stamps=WFSoundPlayer._lastAt 冷却戳增量（不等于出声）；audio_state=mixer 暴露参数 dB + WFSoundPlayer 池/场景 AudioSource 原始状态采样。语音无卡id/事件关联。")
                .Add("limitations", new JArr().Add("no_call_interception").Add("mixer_current_snapshot_name_not_exposed").Add("mixer_sub_names_not_exposed").Add("voice_lines_not_linked_to_card_or_event").Add("cue_stamps_may_coalesce_within_interval").Add("last_legacy_volume_is_latest_value_at_observation"));
            _file.WriteLine(GameplayProbeJson.Serialize(o));
            _dirty = true;
        }

        // ------------------------------------------------------------------ 每帧入口
        internal static void Tick()
        {
            if (_file == null || _shutdown) return;
            try
            {
                double now = GameplayProbeIo.NowMs();
                string scene = CurrentScene();
                ScanBattleSfxLog(now, scene);
                ScanFastCounters(now, scene);
                if (now - _lastSampleMs >= _intervalMs || _lastSampleMs <= 0)
                {
                    _lastSampleMs = now;
                    SampleSlow(now, scene);
                }
                FlushIfDirty();
            }
            catch (Exception e)
            {
                ReportErrorOnce("tick", e);
                FlushIfDirty();
            }
        }

        static string CurrentScene()
        {
            try { return SceneManager.GetActiveScene().name; } catch { return null; }
        }

        static JObj Times(double now)
        {
            return new JObj().Add("t_ms", now).Add("app_time_s", SafeDouble(delegate { return (double)Time.time; }))
                .Add("frame", SafeInt(delegate { return Time.frameCount; })).Add("utc_ms", GameplayProbeIo.UtcMs());
        }

        // ------------------------------------------------------------------ BattleSfx.Log 增量
        static bool SameSfx(BattleSfx.PlayRecord a, BattleSfx.PlayRecord b)
        {
            return string.Equals(a.field, b.field, StringComparison.Ordinal)
                && string.Equals(a.clip, b.clip, StringComparison.Ordinal)
                && a.at == b.at && a.length == b.length;
        }

        static void RememberSfxTail(List<BattleSfx.PlayRecord> log, int n)
        {
            _sxTail.Clear();
            int from = Math.Max(0, n - TailKeep);
            for (int i = from; i < n; i++) _sxTail.Add(log[i]);
        }

        static void FindOverlapSfx(List<BattleSfx.PlayRecord> log, int n, out int bestL, out int bestPos)
        {
            bestL = 0; bestPos = -1;
            int tc = _sxTail.Count;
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
                        if (!SameSfx(_sxTail[tailStart + j], log[p + j])) { ok = false; break; }
                    }
                    if (ok) { bestL = L; bestPos = p; return; }
                }
            }
        }

        static void EmitSfxEntry(int index, BattleSfx.PlayRecord p, double now, string scene, bool backlog, bool resync)
        {
            var o = new JObj().Add("kind", "sfx_battle").Add("schema", Schema).Add("n", index)
                .Add("field", p.field).Add("clip", p.clip).Add("at", p.at).Add("length", p.length).Add("audible", p.clip != null)
                .Add("clock", BattleSfx.Clock).Add("queue_len", BattleSfx.QueueLength)
                .Add("played_total", BattleSfx.Played).Add("drained_total", BattleSfx.Drained).Add("throttled_total", BattleSfx.Throttled)
                .Add("last_legacy_volume", BattleSfx.LastLegacyPlayVolume).Add("wfs_played_total", WFSoundPlayer.Played)
                .Add("scene", scene);
            foreach (var kv in Times(now).Items) o.Add(kv.Key, kv.Value);
            if (backlog) o.Add("backlog", true);
            if (resync) o.Add("resync", true);
            Emit(o);
        }

        static void EmitSfxResync(int prev, int newCount, int overlap, int pos, double now)
        {
            var o = new JObj().Add("kind", "resync").Add("schema", Schema).Add("stream", "battle_sfx_log")
                .Add("prev_count", prev).Add("new_count", newCount).Add("overlap", overlap).Add("lost_unknown", overlap == 0);
            if (overlap > 0) o.Add("anchor_pos", pos).Add("new_items", newCount - (pos + overlap));
            o.Add("t_ms", now).Add("frame", Time.frameCount);
            Emit(o);
        }

        static void ScanBattleSfxLog(double now, string scene)
        {
            List<BattleSfx.PlayRecord> log;
            try { log = BattleSfx.Log; } catch (Exception e) { ReportErrorOnce("battle_sfx_log_get", e); return; }
            if (log == null) return;
            int n = log.Count;
            if (n == 0)
            {
                if (_sxCursor > 0) { EmitSfxResync(_sxCursor, 0, 0, -1, now); _sxCursor = 0; _sxHasLast = false; _sxTail.Clear(); }
                return;
            }
            int start;
            bool backlog = false, resync = false;
            if (_sxCursor == 0 && _sxEmitted == 0) { start = 0; backlog = true; }
            else if (n > _sxCursor && _sxCursor > 0 && _sxHasLast && SameSfx(log[_sxCursor - 1], _sxLast)) start = _sxCursor;
            else if (n == _sxCursor && _sxCursor > 0 && _sxHasLast && SameSfx(log[_sxCursor - 1], _sxLast)) return;
            else
            {
                int L, pos;
                FindOverlapSfx(log, n, out L, out pos);
                EmitSfxResync(_sxCursor, n, L, pos, now);
                if (L == 0) { start = 0; backlog = true; resync = true; }
                else { start = pos + L; resync = true; }
                for (int i = start; i < n; i++) EmitSfxEntry(i, log[i], now, scene, backlog, resync);
                _sxCursor = n; _sxLast = log[n - 1]; _sxHasLast = true; RememberSfxTail(log, n);
                _sxEmitted += Math.Max(0, n - start);
                return;
            }
            for (int i = start; i < n; i++) EmitSfxEntry(i, log[i], now, scene, backlog, resync);
            _sxCursor = n; _sxLast = log[n - 1]; _sxHasLast = true; RememberSfxTail(log, n);
            _sxEmitted += Math.Max(0, n - start);
        }

        // ------------------------------------------------------------------ 公开计数器增量
        static void ScanFastCounters(double now, string scene)
        {
            JObj b = null, w = null, r = null, u = null;
            try
            {
                int v = BattleSfx.Played; int vt = BattleSfx.Throttled; int vd = BattleSfx.Drained; int vq = BattleSfx.QueueLength;
                string vf = BattleSfx.LastField; string vc = BattleSfx.LastClip; float vk = BattleSfx.Clock; float vv = BattleSfx.LastLegacyPlayVolume;
                if (v != _bPlayed || vt != _bThrottled || vd != _bDrained || vq != _bQueue || !string.Equals(vf, _bLastField, StringComparison.Ordinal)
                    || !string.Equals(vc, _bLastClip, StringComparison.Ordinal) || vk != _bClock || vv != _bLegacyVol)
                {
                    b = new JObj().Add("played", v).Add("d_played", v - _bPlayed).Add("throttled", vt).Add("d_throttled", vt - _bThrottled)
                        .Add("drained", vd).Add("d_drained", vd - _bDrained).Add("queue_len", vq).Add("last_field", vf).Add("last_clip", vc)
                        .Add("clock", vk).Add("last_legacy_volume", vv).Add("log_len", SafeInt(delegate { return BattleSfx.Log.Count; }));
                    _bPlayed = v; _bThrottled = vt; _bDrained = vd; _bQueue = vq; _bLastField = vf; _bLastClip = vc; _bClock = vk; _bLegacyVol = vv;
                }
            }
            catch (Exception e) { ReportErrorOnce("counters_battle", e); }
            try
            {
                int v = WFSoundPlayer.Played; int vt = WFSoundPlayer.Throttled; int vd = WFSoundPlayer.Dropped;
                bool ve = WFSoundPlayer.Enabled; bool vl = WFSoundPlayer.LastCueThrottled;
                if (v != _wPlayed || vt != _wThrottled || vd != _wDropped || ve != _wEnabled || vl != _wLastThrottled)
                {
                    w = new JObj().Add("played", v).Add("d_played", v - _wPlayed).Add("throttled", vt).Add("d_throttled", vt - _wThrottled)
                        .Add("dropped", vd).Add("d_dropped", vd - _wDropped).Add("enabled", ve).Add("last_cue_throttled", vl);
                    _wPlayed = v; _wThrottled = vt; _wDropped = vd; _wEnabled = ve; _wLastThrottled = vl;
                }
            }
            catch (Exception e) { ReportErrorOnce("counters_wfsound", e); }
            try
            {
                int v = RemnantSfx.Played; int vt = RemnantSfx.Throttled; int vm = RemnantSfx.CueMisses;
                if (v != _rPlayed || vt != _rThrottled || vm != _rMisses)
                {
                    r = new JObj().Add("played", v).Add("d_played", v - _rPlayed).Add("throttled", vt).Add("d_throttled", vt - _rThrottled)
                        .Add("cue_misses", vm).Add("d_cue_misses", vm - _rMisses);
                    if (v != _rPlayed)
                    {
                        r.Add("last_moment", SafeStr(delegate { return RemnantSfx.LastMoment.ToString(); }));
                        r.Add("last_clip", SafeStr(delegate { return RemnantSfx.LastClip; }));
                        r.Add("last_pitch", SafeDouble(delegate { return (double)RemnantSfx.LastPitch; }));
                        r.Add("last_volume", SafeDouble(delegate { return (double)RemnantSfx.LastVolume; }));
                        r.Add("last_fields_equal_latest_observation", true);
                    }
                    _rPlayed = v; _rThrottled = vt; _rMisses = vm;
                }
            }
            catch (Exception e) { ReportErrorOnce("counters_remnant", e); }
            try
            {
                int v = WindowSounds.Played; int vt = WindowSounds.Throttled; string vc = WindowSounds.LastCue; string vk = WindowSounds.LastClip;
                if (v != _uPlayed || vt != _uThrottled || !string.Equals(vc, _uLastCue, StringComparison.Ordinal) || !string.Equals(vk, _uLastClip, StringComparison.Ordinal))
                {
                    u = new JObj().Add("played", v).Add("d_played", v - _uPlayed).Add("throttled", vt).Add("d_throttled", vt - _uThrottled)
                        .Add("last_cue", vc).Add("last_clip", vk).Add("last_fields_equal_latest_observation", true);
                    _uPlayed = v; _uThrottled = vt; _uLastCue = vc; _uLastClip = vk;
                }
            }
            catch (Exception e) { ReportErrorOnce("counters_window", e); }

            if (b == null && w == null && r == null && u == null) return;
            var o = new JObj().Add("kind", "sfx_counters").Add("schema", Schema).Add("scene", scene).Add("battle", b).Add("wfsound", w).Add("remnant", r).Add("window", u);
            foreach (var kv in Times(now).Items) o.Add(kv.Key, kv.Value);
            Emit(o);
        }

        // ------------------------------------------------------------------ 慢采样：mixer / 池 / 场景 AudioSource / 冷却戳
        static void SampleSlow(double now, string scene)
        {
            // 1) WFSoundPlayer._lastAt 增量 → cue_stamps（独立成行，时间戳更贴近采样点）
            try { SampleCueStamps(now, scene); } catch (Exception e) { ReportErrorOnce("cue_stamps", e); }

            // 2) 只读环境快照（不含时间字段，供变化检测）
            JObj obs;
            try { obs = BuildObservation(scene); }
            catch (Exception e) { ReportErrorOnce("audio_state_build", e); return; }
            string payload = GameplayProbeJson.Serialize(obs);
            bool initial = _lastStatePayload == null;
            bool changed = !initial && !string.Equals(payload, _lastStatePayload, StringComparison.Ordinal);
            bool hb = _heartbeatMs > 0 && (now - _lastStateEmitMs) >= _heartbeatMs;
            if (!changed && !hb && !initial) return;
            string reason = initial ? "initial" : (changed ? "change" : "heartbeat");

            _lineSb.Length = 0;
            _lineSb.Append("{\"kind\":\"audio_state\",\"schema\":\"").Append(Schema).Append("\",\"seq\":");
            JT.AppendInt(_lineSb, ++_seq);
            _lineSb.Append(",\"reason\":\"").Append(reason).Append("\",\"t_ms\":");
            JT.AppendDouble(_lineSb, now);
            _lineSb.Append(",\"app_time_s\":"); JT.AppendDouble(_lineSb, (double)Time.time);
            _lineSb.Append(",\"frame\":"); JT.AppendInt(_lineSb, Time.frameCount);
            _lineSb.Append(",\"utc_ms\":"); JT.AppendLong(_lineSb, GameplayProbeIo.UtcMs());
            _lineSb.Append(",\"scaled_dt_ms\":"); JT.AppendFloat(_lineSb, Time.deltaTime * 1000f);
            _lineSb.Append(",\"unscaled_dt_ms\":"); JT.AppendFloat(_lineSb, Time.unscaledDeltaTime * 1000f);
            _lineSb.Append(",\"time_scale\":"); JT.AppendFloat(_lineSb, Time.timeScale);
            _lineSb.Append(",\"scene\":"); JT.AppendQuoted(_lineSb, scene);
            _lineSb.Append(",\"obs\":").Append(payload).Append('}');
            if (_file.WriteLine(_lineSb.ToString())) _dirty = true;
            _lastStatePayload = payload;
            _lastStateEmitMs = now;
        }

        static Dictionary<string, float> ReadStamps(out Dictionary<string, WFSoundCue> cues)
        {
            cues = null;
            if (WfLastAt == null) return null;
            object tableObj;
            try { tableObj = WfLastAt.GetValue(null); } catch { return null; }
            var dict = tableObj as IDictionary;
            if (dict == null) return null;
            var res = new Dictionary<string, float>(StringComparer.Ordinal);
            cues = new Dictionary<string, WFSoundCue>(StringComparer.Ordinal);
            try
            {
                foreach (DictionaryEntry kv in dict)
                {
                    var cue = kv.Key as WFSoundCue;
                    if (cue == null) continue;
                    string nm = string.IsNullOrEmpty(cue.name) ? "(unnamed)" : cue.name;
                    float t;
                    try { t = Convert.ToSingle(kv.Value, CultureInfo.InvariantCulture); } catch { t = float.NaN; }
                    res[nm] = t;
                    cues[nm] = cue;
                }
            }
            catch { return res; }
            return res;
        }

        static void SampleCueStamps(double now, string scene)
        {
            Dictionary<string, WFSoundCue> cues;
            var cur = ReadStamps(out cues);
            if (cur == null) return;
            JArr changed = null, removed = null;
            foreach (var kv in cur)
            {
                float prev;
                bool had = _stamps.TryGetValue(kv.Key, out prev);
                if (!had || prev != kv.Value)
                {
                    if (changed == null) changed = new JArr();
                    WFSoundCue cue = null; if (cues != null) cues.TryGetValue(kv.Key, out cue);
                    var e = new JObj().Add("cue", kv.Key).Add("last_at", kv.Value).Add("is_new", !had);
                    if (cue != null)
                    {
                        e.Add("cooldown", cue.timeToPlayAgain).Add("min_pitch", cue.minPitch).Add("max_pitch", cue.maxPitch)
                         .Add("min_volume", cue.minVolume).Add("max_volume", cue.maxVolume).Add("clip_choices", cue.clips != null ? cue.clips.Length : 0);
                    }
                    changed.Add(e);
                }
            }
            foreach (var kv in _stamps)
            {
                if (!cur.ContainsKey(kv.Key)) { if (removed == null) removed = new JArr(); removed.Add(kv.Key); }
            }
            if (changed == null && removed == null) return;
            _stamps = cur;
            var o = new JObj().Add("kind", "cue_stamps").Add("schema", Schema).Add("source", "WFSoundPlayer._lastAt").Add("scene", scene)
                .Add("changed", changed).Add("removed", removed).Add("stamps_count", cur.Count)
                .Add("played_total", WFSoundPlayer.Played).Add("throttled_total", WFSoundPlayer.Throttled).Add("dropped_total", WFSoundPlayer.Dropped);
            foreach (var kv in Times(now).Items) o.Add(kv.Key, kv.Value);
            Emit(o);
        }

        static JObj BuildObservation(string scene)
        {
            var obs = new JObj();
            obs.Add("listener", new JObj().Add("volume", AudioListener.volume).Add("pause", AudioListener.pause));
            obs.Add("sliders", new JObj().Add("music", ReadStaticFloat(FaMusic)).Add("sound_fx", ReadStaticFloat(FaFx)).Add("voice_over", ReadStaticFloat(FaVo)));

            AudioMixer mainM = null, musicM = null, fxM = null;
            try { mainM = FaMixer != null ? FaMixer.GetValue(null) as AudioMixer : null; } catch { }
            try { musicM = FaMusicMixer != null ? FaMusicMixer.GetValue(null) as AudioMixer : null; } catch { }
            try { fxM = FaFxMixer != null ? FaFxMixer.GetValue(null) as AudioMixer : null; } catch { }
            obs.Add("mixer_main", ReadMixer(mainM, MainParams));
            obs.Add("mixer_music", ReadMixer(musicM, MusicParams));
            obs.Add("mixer_fx", ReadMixer(fxM, FxParams));

            obs.Add("wfsound", ReadWfSoundState());
            obs.Add("warpforge_jingle", ReadJingleState());

            int total, playingCount;
            JObj src = ReadSceneSources(out total, out playingCount);
            obs.Add("sources_total", total);
            obs.Add("sources_playing", playingCount);
            obs.Add("sources", src);
            return obs;
        }

        static object ReadStaticFloat(FieldInfo fi)
        {
            if (fi == null) return null;
            try { object v = fi.GetValue(null); return v is float ? (object)(float)v : null; } catch { return null; }
        }

        static JObj ReadMixer(AudioMixer m, string[] paramNames)
        {
            if (m == null) return null;
            var po = new JObj();
            if (paramNames != null)
            {
                for (int i = 0; i < paramNames.Length; i++)
                {
                    string name = paramNames[i];
                    float v = 0f; bool ok = false;
                    try { ok = m.GetFloat(name, out v); } catch { ok = false; }
                    po.Add(name + ".ok", ok).Add(name, ok ? (object)v : null);
                }
            }
            return new JObj().Add("name", SafeStr(delegate { return m.name; })).Add("params", po);
        }

        static JObj ReadWfSoundState()
        {
            var o = new JObj();
            o.Add("enabled", WFSoundPlayer.Enabled);
            o.Add("played", WFSoundPlayer.Played);
            o.Add("throttled", WFSoundPlayer.Throttled);
            o.Add("dropped", WFSoundPlayer.Dropped);
            o.Add("last_cue_throttled", WFSoundPlayer.LastCueThrottled);
            o.Add("pool_capacity", WFSoundPlayer.PoolCapacity);
            o.Add("cooldown_clock", WFSoundPlayer.CooldownClock);
            AudioSource[] pool = null;
            try { pool = WfPool != null ? WfPool.GetValue(null) as AudioSource[] : null; } catch { pool = null; }
            o.Add("pool_present", pool != null);
            var arr = new JArr();
            int playing = 0, nonNull = 0;
            if (pool != null)
            {
                for (int i = 0; i < pool.Length; i++)
                {
                    AudioSource s = pool[i];
                    if (s == null) continue;
                    nonNull++;
                    try
                    {
                        bool isPlaying = s.isPlaying;
                        if (isPlaying) playing++;
                        arr.Add(new JObj().Add("index", i).Add("playing", isPlaying)
                            .Add("clip", s.clip != null ? s.clip.name : null) // PlayOneShot 不写 AudioSource.clip ⇒ 通常 null（原始值）
                            .Add("volume", s.volume).Add("pitch", s.pitch).Add("spatial_blend", s.spatialBlend)
                            .Add("group", s.outputAudioMixerGroup != null ? s.outputAudioMixerGroup.name : null)
                            .Add("mixer", s.outputAudioMixerGroup != null && s.outputAudioMixerGroup.audioMixer != null ? s.outputAudioMixerGroup.audioMixer.name : null)
                            .Add("time", GameplayProbeIo.Round(s.time, 4)).Add("time_samples", s.timeSamples)
                            .Add("is_virtual", s.isVirtual).Add("active", s.gameObject.activeInHierarchy));
                    }
                    catch (Exception e) { ReportErrorOnce("pool_source_read", e); }
                }
            }
            o.Add("pool_non_null", nonNull).Add("pool_playing", playing).Add("pool", arr);
            return o;
        }

        static JObj ReadJingleState()
        {
            if (FaJingle == null) return null;
            AudioSource s = null;
            try { s = FaJingle.GetValue(null) as AudioSource; } catch { s = null; }
            if (s == null) return new JObj().Add("created", false);
            try
            {
                return new JObj().Add("created", true).Add("playing", s.isPlaying).Add("clip", s.clip != null ? s.clip.name : null)
                    .Add("volume", s.volume).Add("pitch", s.pitch).Add("group", s.outputAudioMixerGroup != null ? s.outputAudioMixerGroup.name : null)
                    .Add("time", GameplayProbeIo.Round(s.time, 4));
            }
            catch (Exception e) { ReportErrorOnce("jingle_read", e); return new JObj().Add("created", true); }
        }

        static JObj ReadSceneSources(out int total, out int playingCount)
        {
            total = 0; playingCount = 0;
            if (!_scanSources) return new JObj().Add("playing", new JArr()).Add("configured", new JArr()).Add("scan_disabled", true);
            AudioSource[] arr = null;
            try { arr = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None); }
            catch (Exception e) { ReportErrorOnce("find_sources", e); return new JObj().Add("playing", new JArr()).Add("configured", new JArr()).Add("scan_error", GameplayProbeIo.ShortEx(e)); }
            var list = new List<AudioSource>(arr != null ? arr.Length : 0);
            if (arr != null) for (int i = 0; i < arr.Length; i++) if (arr[i] != null) list.Add(arr[i]);
            try { list.Sort(delegate (AudioSource a, AudioSource b) { return a.GetInstanceID().CompareTo(b.GetInstanceID()); }); } catch { }
            var playing = new JArr();
            var configured = new JArr();
            for (int k = 0; k < list.Count; k++)
            {
                AudioSource s = list[k];
                if (s == null) continue;
                total++;
                try
                {
                    bool isPlaying = s.isPlaying;
                    AudioClip clip = s.clip;
                    string clipName = clip != null ? clip.name : null;
                    AudioMixerGroup g = s.outputAudioMixerGroup;
                    string groupName = g != null ? g.name : null;
                    if (isPlaying)
                    {
                        playingCount++;
                        var e = new JObj().Add("id", s.GetInstanceID()).Add("go", SafeStr(delegate { return s.gameObject.name; }))
                            .Add("clip", clipName).Add("clip_len", clip != null ? clip.length : 0f)
                            .Add("volume", s.volume).Add("pitch", s.pitch).Add("spatial_blend", s.spatialBlend).Add("is_3d", s.spatialBlend > 0f)
                            .Add("group", groupName).Add("mute", s.mute).Add("loop", s.loop).Add("priority", s.priority)
                            .Add("is_virtual", s.isVirtual).Add("time", GameplayProbeIo.Round(s.time, 4)).Add("time_samples", s.timeSamples)
                            .Add("pan_stereo", s.panStereo);
                        if (s.spatialBlend > 0f)
                        {
                            Vector3 pos = s.transform.position;
                            e.Add("pos", new JArr().Add(GameplayProbeIo.Round(pos.x, 4)).Add(GameplayProbeIo.Round(pos.y, 4)).Add(GameplayProbeIo.Round(pos.z, 4)));
                        }
                        playing.Add(e);
                    }
                    else if (clipName != null)
                    {
                        configured.Add(new JObj().Add("id", s.GetInstanceID()).Add("go", SafeStr(delegate { return s.gameObject.name; }))
                            .Add("clip", clipName).Add("volume", s.volume).Add("pitch", s.pitch).Add("spatial_blend", s.spatialBlend)
                            .Add("group", groupName).Add("mute", s.mute).Add("loop", s.loop).Add("priority", s.priority)
                            .Add("time", GameplayProbeIo.Round(s.time, 4)).Add("time_samples", s.timeSamples)
                            .Add("active", SafeBool(delegate { return s.gameObject.activeInHierarchy; })).Add("enabled", s.enabled));
                    }
                }
                catch (Exception e) { ReportErrorOnce("scene_source_read", e); }
            }
            return new JObj().Add("playing", playing).Add("configured", configured);
        }

        // ------------------------------------------------------------------ 小工具
        static string SafeStr(Func<string> get) { try { return get(); } catch { return null; } }
        static bool SafeBool(Func<bool> get) { try { return get(); } catch { return false; } }
        static int SafeInt(Func<int> get) { try { return get(); } catch { return -1; } }
        static double SafeDouble(Func<double> get) { try { return get(); } catch { return double.NaN; } }
    }
}
