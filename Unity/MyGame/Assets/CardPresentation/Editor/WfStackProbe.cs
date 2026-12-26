// WfStackProbe.cs — 只读栈探针（Editor 宿主自检用；SHELL-TEST-002 排障）
//
// 目的：`BattleScene.Run` 在既有 VFX 路径 `WarpforgeEffectPlayer.Play → Object.Instantiate`
// 偶发 `System.InsufficientExecutionStackException`。此前只有「估算 RunCore 栈帧 ≈ 45 KB」的静态推算，
// 没有运行时真值。本探针在指定调用点读【当前线程栈界限 + 实时 RSP】，给出「已用 / 预留总量 / 余量」。
// 会话446 实测：线程栈 reserve=1024 KB、可用约 512 KB；拆分前 Run()=68 KB、RunCore 入口=489 KB
// （RunCore 单帧 ≈421 KB），VFX 调用点 490–512 KB，511 KB 那次在 Play→Instantiate 抛栈异常。
// 拆分 RunCore 顶层裸块后：RunCore 入口 78 KB，全程 VFX 采样最大 206 KB（`_tmp_view/s446_test002/`）。
//
// 性质：只读；不改变任何产品逻辑、不写资产、不改阈值。
// 开关：环境变量 `WF_STACK_PROBE=1` 才输出；默认完全静默（除一次性的 P/Invoke 初始化）。
// 实现：Win64 `GetCurrentThreadStackLimits` + `RtlCaptureContext`（读 CONTEXT.Rsp，偏移 0x98）。
//       非 Win64 / P/Invoke 不可用时只报一次警告，不影响自检。
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

internal static class WfStackProbe
{
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern void GetCurrentThreadStackLimits(out IntPtr lowLimit, out IntPtr highLimit);

    [DllImport("kernel32.dll", EntryPoint = "RtlCaptureContext", SetLastError = true)]
    private static extern void CaptureContext(IntPtr context);

    private static readonly bool _on = Environment.GetEnvironmentVariable("WF_STACK_PROBE") == "1";
    private static IntPtr _ctx = IntPtr.Zero;
    private static bool _failed = false;

    public static bool On { get { return _on; } }

    /// <summary>打一行 `[STACK] tag usedKB=… reserveKB=… leftKB=… enough=…`。只读、无副作用（除一次性 2 KB 缓冲）。</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Log(string tag)
    {
        if (!_on || _failed) return;
        try
        {
            if (IntPtr.Size != 8)
            {
                _failed = true;
                Debug.LogWarning("[STACK] 非 64 位进程，探针不适用");
                return;
            }
            IntPtr low, high;
            GetCurrentThreadStackLimits(out low, out high);
            if (_ctx == IntPtr.Zero) _ctx = Marshal.AllocHGlobal(0x800);   // CONTEXT x64 = 1232 B，留足
            CaptureContext(_ctx);
            long rsp = Marshal.ReadInt64(_ctx, 0x98);
            long hi = (long)high, lo = (long)low;
            long used = hi - rsp;
            long reserve = hi - lo;
            long left = rsp - lo;
            bool enough = RuntimeHelpers.TryEnsureSufficientExecutionStack();
            Debug.Log("[STACK] " + tag
                + " usedKB=" + (used / 1024)
                + " reserveKB=" + (reserve / 1024)
                + " leftKB=" + (left / 1024)
                + " enough=" + (enough ? "1" : "0")
                + " rspLowKB=" + ((rsp & 0xFFFF) / 1024));
        }
        catch (Exception e)
        {
            _failed = true;
            Debug.LogWarning("[STACK] 探针不可用（只报一次，不影响自检）：" + e.GetType().Name + ": " + e.Message);
        }
    }
}
