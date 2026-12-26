// PerfRuntimeProbe.cs — 会话446/447 · D4 复刻玩法域（E）性能/GC/内存只读遥测（默认休眠）
//
// 目的：补 E8 空白（帧率/帧时间/卡顿/GC/内存/探针自身开销）。只读采样 UnityEngine.Time / GC / UnityEngine.Profiling.Profiler /
//       Environment.WorkingSet，不触发任何游戏逻辑；每帧样本进固定容量 ring buffer，按窗口（默认 5000 ms，与离线 perf.tsv 的 5 s 周期同量级）
//       聚合落 <dir>/perf_trace.jsonl（schema = wf-perf-trace/1，side = replica）。设计见：
//       资料/完全复刻/方案/运行时探针分域/Gameplay_Battle_Audio_VFX_探针设计.md §7
//
// 启用（只认专用环境变量；未设置 ⇒ 零对象、零文件、零数组）：
//   · WF_PERF_TRACE_DIR=<目录>            必需
//   · WF_PERF_TRACE_WINDOW_MS（默认 5000） 聚合窗口；0 不合法（最小 100）
//   · WF_PERF_TRACE_RING（默认 4096）      ring 容量（帧样本数）；窗口内帧数超过容量 ⇒ ring_overflow=true（只统计仍在 ring 的最近样本）
//   · WF_PERF_TRACE_HITCH_MS（默认 50）    单帧 unscaledDeltaTime*1000 ≥ 阈值 ⇒ 立即写 kind:"hitch"（0=关）
//   · WF_PERF_TRACE_HITCH_MAX（默认 200）  每窗口最多写多少条 hitch（0=不写 hitch 明细，只在窗口汇总里计数）
//   · WF_PERF_TRACE_MAX_MB（默认 64；0=不限）
//
// 记录 kind：
//   meta          构建/设备摘要、窗口/ring/阈值
//   scene         活动场景变化（from → to）
//   hitch         长帧：frame/t_ms/scene/unscaled_dt_ms/scaled_dt_ms/time_scale + 相对上一帧的 GC 次数与内存变化 + 绝对值
//   perf_window   每窗口聚合：frames、wall_ms、fps_avg、unscaled_dt_ms{avg,p95,max,min}、scaled_dt_ms{avg,p95,max,min}、
//                 gc{gen0,gen1,gen2 的增量与累计}、memory{...last/min/max}、probe_cost_us{avg,max}、hitch_count/suppressed、
//                 ring_overflow、partial（退出时冲刷的半窗）
//   trace_end / error
//
// 口径：t_ms = Time.realtimeSinceStartup*1000；dt_ms = Time.unscaledDeltaTime*1000（受暂停/切窗/加载 hitch 影响是真实观测的一部分，
//   报告须同时给出场景与是否含加载/暂停）；fps_avg = (measured_frames-1) / ((t_last - t_first)/1000)；p95 用最近秩法（排序后下标 ceil(0.95*n)-1）。
//   内存数值全部是原始读数：GC.GetTotalMemory(false) 托管堆；Profiler.GetMonoUsedSizeLong/GetMonoHeapSizeLong/Mono 内存；
//   Profiler.GetTotalAllocatedMemoryLong/Reserved/UnusedReserved/TempAllocator；Environment.WorkingSet 进程工作集（字节，平台语义由 .NET 定）。
//   release Player 里 Profiler.* 可能返回 0 或不可用 → 原样记 0，读抛异常记 -1 并写一次 error；不伪造。原版侧目前无同口径内存采集，
//   本探针先给 D4 自身 L2 基线；跨端只宜对比各自同机同场景趋势（帧率）/ 绝对值仅作观测。
using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace CardPresentation
{
    public static class PerfRuntimeProbe
    {
        public const string Schema = "wf-perf-trace/1";
        public const string ProbeName = "PerfRuntimeProbe";
        public const int ProbeVersion = 1;
        public const string TraceFileName = "perf_trace.jsonl";

        static readonly string Dir = GameplayProbeIo.CleanDir(GameplayProbeIo.Env("WF_PERF_TRACE_DIR"));
        /// <summary>只有 WF_PERF_TRACE_DIR 非空才启用（专用门控；不跟随 WF_RUNTIME_DIR，避免给外壳时序采样加负担）。</summary>
        public static bool Enabled { get { return Dir != null; } }

        struct Sample
        {
            public int Frame;
            public double TMs;
            public float UnscaledDt, ScaledDt, TimeScale;
            public int Gc0, Gc1, Gc2;
            public long GcTotalMem, MonoUsed, MonoHeap, TotalAlloc, TotalReserved, UnusedReserved, TempAlloc, WorkingSet;
            public double ProbeUs;
        }

        static GameplayTraceFile _file;
        static GameObject _pumpGo;
        static bool _installFailed, _shutdown, _dirty, _started;
        static int _windowMs, _hitchMs, _hitchMax, _ringCap, _seq;
        static Sample[] _ring;
        static float[] _uBuf, _sBuf, _sortBuf;
        static int _ringHead, _ringCount, _framesInWindow, _hitchInWindow, _hitchSuppressedInWindow;
        static double _windowStartMs;
        static int _windowStartFrame;
        static int _baseGc0, _baseGc1, _baseGc2;
        static int _prevGc0, _prevGc1, _prevGc2;
        static long _prevMonoUsed, _prevWorkingSet;
        static string _lastScene;
        static double _lastHitchTMs;
        static readonly ProbeErrorOnce _err = new ProbeErrorOnce();
        static readonly StringBuilder _lineSb = new StringBuilder(2048);

        // ------------------------------------------------------------------ 安装 / 生命周期
        public static bool Install()
        {
            if (!Enabled) return false;
            if (_pumpGo != null) return true;
            if (_installFailed) return false;
            try
            {
                Directory.CreateDirectory(Dir);
                _windowMs = GameplayProbeIo.EnvInt("WF_PERF_TRACE_WINDOW_MS", 5000, 100, 3600000);
                _ringCap = GameplayProbeIo.EnvInt("WF_PERF_TRACE_RING", 4096, 64, 65536);
                _hitchMs = GameplayProbeIo.EnvInt("WF_PERF_TRACE_HITCH_MS", 50, 0, 60000);
                _hitchMax = GameplayProbeIo.EnvInt("WF_PERF_TRACE_HITCH_MAX", 200, 0, 100000);
                int maxMb = GameplayProbeIo.EnvInt("WF_PERF_TRACE_MAX_MB", 64, 0, 4096);
                _ring = new Sample[_ringCap];
                _uBuf = new float[_ringCap];
                _sBuf = new float[_ringCap];
                _sortBuf = new float[_ringCap];
                _file = new GameplayTraceFile(Path.Combine(Dir, TraceFileName), (long)maxMb * 1024L * 1024L);
                if (!_file.Ok)
                {
                    _installFailed = true;
                    try { Debug.LogWarning("[PerfRuntimeProbe] 打开 trace 失败（探针关闭，不影响游戏）：" + _file.LastError); } catch { }
                    return false;
                }
                WriteMeta();
                _pumpGo = new GameObject("~PerfRuntimePump");
                UnityEngine.Object.DontDestroyOnLoad(_pumpGo);
                _pumpGo.AddComponent<PerfRuntimePump>();
                return true;
            }
            catch (Exception e)
            {
                _installFailed = true;
                try { Debug.LogWarning("[PerfRuntimeProbe] 初始化失败（探针关闭，不影响游戏）：" + GameplayProbeIo.ShortEx(e)); } catch { }
                try { if (_file != null) _file.Dispose(); } catch { }
                _file = null; _pumpGo = null; _ring = null;
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot() { try { Install(); } catch { /* 探针绝不影响启动 */ } }

        public sealed class PerfRuntimePump : MonoBehaviour
        {
            void LateUpdate() { PerfRuntimeProbe.Tick(); }
            void OnApplicationQuit() { PerfRuntimeProbe.Shutdown(); }
            void OnDestroy() { PerfRuntimeProbe.Shutdown(); }
        }

        internal static void Shutdown()
        {
            if (_shutdown || _file == null) return;
            _shutdown = true;
            try { if (_framesInWindow > 0) FlushWindow(true); } catch { }
            try
            {
                Emit(new JObj().Add("kind", "trace_end").Add("schema", Schema).Add("capped", _file.Capped)
                    .Add("bytes_written", _file.BytesWritten).Add("t_ms", GameplayProbeIo.NowMs()).Add("frame", Time.frameCount));
            }
            catch { }
            try { _file.Flush(); _file.Dispose(); } catch { }
        }

        static void Emit(JObj o)
        {
            if (_file == null || o == null) return;
            o.Add("seq", ++_seq);
            if (_file.WriteLine(GameplayProbeJson.Serialize(o))) _dirty = true;
        }

        static void FlushIfDirty()
        {
            if (!_dirty || _file == null) return;
            _file.Flush();
            _dirty = false;
        }

        static void ReportErrorOnce(string code, Exception e)
        {
            if (!_err.First(code)) return;
            try { Debug.LogWarning("[PerfRuntimeProbe] " + code + ": " + GameplayProbeIo.ShortEx(e)); } catch { }
            try
            {
                Emit(new JObj().Add("kind", "error").Add("schema", Schema).Add("code", code)
                    .Add("msg", GameplayProbeIo.ShortEx(e)).Add("t_ms", GameplayProbeIo.NowMs()).Add("frame", Time.frameCount));
            }
            catch { }
        }

        static void WriteMeta()
        {
            var o = new JObj()
                .Add("kind", "meta").Add("schema", Schema).Add("side", "replica")
                .Add("probe", ProbeName).Add("probeVersion", ProbeVersion).Add("domain", "E.perf")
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
                .Add("processor_count", SafeInt(delegate { return SystemInfo.processorCount; }))
                .Add("processor_type", SafeStr(delegate { return SystemInfo.processorType; }))
                .Add("system_memory_mb", SafeInt(delegate { return SystemInfo.systemMemorySize; }))
                .Add("graphics_device", SafeStr(delegate { return SystemInfo.graphicsDeviceName; }))
                .Add("graphics_version", SafeStr(delegate { return SystemInfo.graphicsDeviceVersion; }))
                .Add("env_gate", "WF_PERF_TRACE_DIR").Add("trace_file", TraceFileName)
                .Add("window_ms", _windowMs).Add("ring_capacity", _ringCap).Add("hitch_ms_threshold", _hitchMs).Add("hitch_max_per_window", _hitchMax)
                .Add("fps_formula", "(measured_frames-1)/((t_last-t_first)/1000)")
                .Add("p95_method", "nearest-rank: sorted[ceil(0.95*n)-1]")
                .Add("units", "dt_ms=milliseconds; memory=bytes; probe_cost_us=microseconds; t_ms=Time.realtimeSinceStartup*1000")
                .Add("notes", "只读采样；每帧样本进 ring buffer，窗口边界聚合。Profiler.* 在 release 可能为 0/不可用（原样记录，异常记 -1 + error）。未测对象池计数/GPU alloc/allocated-bytes 累计。")
                .Add("limitations", new JArr().Add("pool_counts_not_measured").Add("allocated_bytes_cumulative_not_measured").Add("profiler_long_values_may_be_zero_in_release").Add("unscaled_dt_includes_pause_and_scene_load").Add("oracle_has_no_same_schema_memory_probe"));
            _file.WriteLine(GameplayProbeJson.Serialize(o));
            _dirty = true;
        }

        // ------------------------------------------------------------------ 采样
        static long ProfilerLong(Func<long> get, string code)
        {
            try { return get(); }
            catch (Exception e) { ReportErrorOnce("profiler_" + code, e); return -1; }
        }

        static string CurrentScene()
        {
            try { return SceneManager.GetActiveScene().name; } catch { return null; }
        }

        internal static void Tick()
        {
            if (_file == null || _shutdown) return;
            try
            {
                long ts0 = System.Diagnostics.Stopwatch.GetTimestamp();
                double now = GameplayProbeIo.NowMs();
                int frame = Time.frameCount;
                string scene = CurrentScene();
                if (!string.Equals(scene, _lastScene, StringComparison.Ordinal))
                {
                    Emit(new JObj().Add("kind", "scene").Add("schema", Schema).Add("from", _lastScene).Add("to", scene)
                        .Add("t_ms", now).Add("frame", frame).Add("utc_ms", GameplayProbeIo.UtcMs()));
                    _lastScene = scene;
                }

                Sample s = new Sample();
                s.Frame = frame; s.TMs = now;
                s.UnscaledDt = Time.unscaledDeltaTime;
                s.ScaledDt = Time.deltaTime;
                s.TimeScale = Time.timeScale;
                s.Gc0 = SafeInt(delegate { return GC.CollectionCount(0); });
                s.Gc1 = SafeInt(delegate { return GC.CollectionCount(1); });
                s.Gc2 = SafeInt(delegate { return GC.CollectionCount(2); });
                s.GcTotalMem = SafeLong(delegate { return GC.GetTotalMemory(false); });
                s.WorkingSet = SafeLong(delegate { return Environment.WorkingSet; });
                s.MonoUsed = ProfilerLong(delegate { return Profiler.GetMonoUsedSizeLong(); }, "mono_used");
                s.MonoHeap = ProfilerLong(delegate { return Profiler.GetMonoHeapSizeLong(); }, "mono_heap");
                s.TotalAlloc = ProfilerLong(delegate { return Profiler.GetTotalAllocatedMemoryLong(); }, "total_allocated");
                s.TotalReserved = ProfilerLong(delegate { return Profiler.GetTotalReservedMemoryLong(); }, "total_reserved");
                s.UnusedReserved = ProfilerLong(delegate { return Profiler.GetTotalUnusedReservedMemoryLong(); }, "unused_reserved");
                s.TempAlloc = ProfilerLong(delegate { return (long)Profiler.GetTempAllocatorSize(); }, "temp_allocator");
                s.ProbeUs = (System.Diagnostics.Stopwatch.GetTimestamp() - ts0) * 1000000.0 / System.Diagnostics.Stopwatch.Frequency;

                // push ring
                _ring[_ringHead] = s;
                _ringHead++;
                if (_ringHead >= _ringCap) _ringHead = 0;
                if (_ringCount < _ringCap) _ringCount++;

                if (!_started)
                {
                    _started = true;
                    _windowStartMs = now;
                    _windowStartFrame = frame;
                    _framesInWindow = 0; _hitchInWindow = 0; _hitchSuppressedInWindow = 0;
                    _baseGc0 = s.Gc0; _baseGc1 = s.Gc1; _baseGc2 = s.Gc2;
                    _prevGc0 = s.Gc0; _prevGc1 = s.Gc1; _prevGc2 = s.Gc2;
                    _prevMonoUsed = s.MonoUsed; _prevWorkingSet = s.WorkingSet;
                }
                _framesInWindow++;

                // hitch（长帧）
                double udtMs = (double)s.UnscaledDt * 1000.0;
                if (_hitchMs > 0 && udtMs >= _hitchMs)
                {
                    if (_hitchMax > 0 && _hitchInWindow < _hitchMax)
                    {
                        _hitchInWindow++;
                        _lastHitchTMs = now;
                        Emit(new JObj().Add("kind", "hitch").Add("schema", Schema).Add("scene", scene)
                            .Add("frame", frame).Add("t_ms", now).Add("app_time_s", (double)Time.time).Add("utc_ms", GameplayProbeIo.UtcMs())
                            .Add("unscaled_dt_ms", (double)s.UnscaledDt * 1000.0).Add("scaled_dt_ms", (double)s.ScaledDt * 1000.0)
                            .Add("time_scale", s.TimeScale).Add("threshold_ms", _hitchMs)
                            .Add("gc_gen0", s.Gc0).Add("gc_gen1", s.Gc1).Add("gc_gen2", s.Gc2)
                            .Add("d_gc_gen0", s.Gc0 - _prevGc0).Add("d_gc_gen1", s.Gc1 - _prevGc1).Add("d_gc_gen2", s.Gc2 - _prevGc2)
                            .Add("gc_total_memory", s.GcTotalMem).Add("mono_used", s.MonoUsed).Add("mono_heap", s.MonoHeap)
                            .Add("d_mono_used", s.MonoUsed - _prevMonoUsed).Add("working_set", s.WorkingSet).Add("d_working_set", s.WorkingSet - _prevWorkingSet)
                            .Add("total_allocated", s.TotalAlloc).Add("total_reserved", s.TotalReserved)
                            .Add("hitch_index_in_window", _hitchInWindow));
                    }
                    else
                    {
                        _hitchSuppressedInWindow++;
                    }
                }
                _prevGc0 = s.Gc0; _prevGc1 = s.Gc1; _prevGc2 = s.Gc2;
                _prevMonoUsed = s.MonoUsed; _prevWorkingSet = s.WorkingSet;

                if (now - _windowStartMs >= _windowMs) FlushWindow(false);
                FlushIfDirty();
            }
            catch (Exception e)
            {
                ReportErrorOnce("tick", e);
                FlushIfDirty();
            }
        }

        static double NearestRank(float[] sorted, int n, double q)
        {
            if (n <= 0) return double.NaN;
            int idx = (int)Math.Ceiling(q * n) - 1;
            if (idx < 0) idx = 0;
            if (idx >= n) idx = n - 1;
            return sorted[idx];
        }

        static void FlushWindow(bool partial)
        {
            int total = _framesInWindow;
            if (total <= 0) return;
            int take = Math.Min(total, _ringCount);
            if (take <= 0) return;
            bool overflow = total > _ringCount;

            double sumU = 0, sumS = 0, maxU = double.MinValue, minU = double.MaxValue, maxS = double.MinValue, minS = double.MaxValue;
            double sumProbe = 0, maxProbe = 0;
            double monoUsedMin = double.MaxValue, monoUsedMax = double.MinValue;
            double wsMin = double.MaxValue, wsMax = double.MinValue;
            double totalAllocMax = double.MinValue;
            Sample first = default(Sample), last = default(Sample);
            int start = _ringHead - take; while (start < 0) start += _ringCap;
            for (int j = 0; j < take; j++)
            {
                Sample s = _ring[(start + j) % _ringCap];
                if (j == 0) first = s;
                last = s;
                double u = (double)s.UnscaledDt * 1000.0, sc = (double)s.ScaledDt * 1000.0;
                _uBuf[j] = (float)u; _sBuf[j] = (float)sc;
                sumU += u; sumS += sc;
                if (u > maxU) maxU = u; if (u < minU) minU = u;
                if (sc > maxS) maxS = sc; if (sc < minS) minS = sc;
                sumProbe += s.ProbeUs; if (s.ProbeUs > maxProbe) maxProbe = s.ProbeUs;
                if (s.MonoUsed >= 0) { if (s.MonoUsed < monoUsedMin) monoUsedMin = s.MonoUsed; if (s.MonoUsed > monoUsedMax) monoUsedMax = s.MonoUsed; }
                if (s.WorkingSet < wsMin) wsMin = s.WorkingSet; if (s.WorkingSet > wsMax) wsMax = s.WorkingSet;
                if (s.TotalAlloc > totalAllocMax) totalAllocMax = s.TotalAlloc;
            }
            double wallMs = last.TMs - first.TMs;
            double fps = wallMs > 0 ? (take - 1) * 1000.0 / wallMs : double.NaN;

            Array.Copy(_uBuf, _sortBuf, take);
            Array.Sort(_sortBuf, 0, take);
            double uP95 = NearestRank(_sortBuf, take, 0.95);
            Array.Copy(_sBuf, _sortBuf, take);
            Array.Sort(_sortBuf, 0, take);
            double sP95 = NearestRank(_sortBuf, take, 0.95);

            var dtU = new JObj().Add("avg", sumU / take).Add("p95", uP95).Add("max", maxU).Add("min", minU);
            var dtS = new JObj().Add("avg", sumS / take).Add("p95", sP95).Add("max", maxS).Add("min", minS);
            var gc = new JObj().Add("gen0", last.Gc0 - _baseGc0).Add("gen1", last.Gc1 - _baseGc1).Add("gen2", last.Gc2 - _baseGc2)
                .Add("gen0_total", last.Gc0).Add("gen1_total", last.Gc1).Add("gen2_total", last.Gc2);
            var mem = new JObj()
                .Add("gc_total_memory_last", last.GcTotalMem)
                .Add("mono_used_min", monoUsedMin == double.MaxValue ? (object)null : monoUsedMin)
                .Add("mono_used_max", monoUsedMax == double.MinValue ? (object)null : monoUsedMax)
                .Add("mono_used_last", last.MonoUsed).Add("mono_heap_last", last.MonoHeap)
                .Add("total_allocated_last", last.TotalAlloc).Add("total_allocated_max", totalAllocMax == double.MinValue ? (object)null : totalAllocMax)
                .Add("total_reserved_last", last.TotalReserved).Add("unused_reserved_last", last.UnusedReserved)
                .Add("temp_allocator_last", last.TempAlloc)
                .Add("working_set_min", wsMin == double.MaxValue ? (object)null : wsMin)
                .Add("working_set_max", wsMax == double.MinValue ? (object)null : wsMax).Add("working_set_last", last.WorkingSet);
            var cost = new JObj().Add("avg", sumProbe / take).Add("max", maxProbe);

            double now = GameplayProbeIo.NowMs();
            var o = new JObj().Add("kind", "perf_window").Add("schema", Schema)
                .Add("t_ms", now).Add("frame", last.Frame).Add("utc_ms", GameplayProbeIo.UtcMs())
                .Add("partial", partial).Add("scene_last", _lastScene)
                .Add("window_start_ms", _windowStartMs).Add("window_start_frame", _windowStartFrame)
                .Add("window_target_ms", _windowMs).Add("wall_ms", wallMs)
                .Add("frames", total).Add("frames_measured", take).Add("ring_overflow", overflow).Add("ring_capacity", _ringCap)
                .Add("fps_avg", fps)
                .Add("unscaled_dt_ms", dtU).Add("scaled_dt_ms", dtS)
                .Add("time_scale_first", first.TimeScale).Add("time_scale_last", last.TimeScale)
                .Add("gc", gc).Add("memory", mem).Add("probe_cost_us", cost)
                .Add("hitch_threshold_ms", _hitchMs).Add("hitch_emitted", _hitchInWindow).Add("hitch_suppressed", _hitchSuppressedInWindow)
                .Add("hitch_last_t_ms", _lastHitchTMs > 0 ? (object)_lastHitchTMs : null);
            Emit(o);

            // 重置窗口（以 last 的 GC 计数为新基线）
            _windowStartMs = now;
            _windowStartFrame = last.Frame + 1;
            _framesInWindow = 0; _hitchInWindow = 0; _hitchSuppressedInWindow = 0;
            _lastHitchTMs = 0;
            _baseGc0 = last.Gc0; _baseGc1 = last.Gc1; _baseGc2 = last.Gc2;
        }

        // ------------------------------------------------------------------ 小工具
        static string SafeStr(Func<string> get) { try { return get(); } catch { return null; } }
        static bool SafeBool(Func<bool> get) { try { return get(); } catch { return false; } }
        static int SafeInt(Func<int> get) { try { return get(); } catch { return -1; } }
        static long SafeLong(Func<long> get) { try { return get(); } catch { return -1; } }
        static double SafeDouble(Func<double> get) { try { return get(); } catch { return double.NaN; } }
    }
}
