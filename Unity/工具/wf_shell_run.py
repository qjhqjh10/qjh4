#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""wf_shell_run.py — 会话438 WP0-D MVP 剧本运行器（复刻端 · collection.cards.enter）。

用法：
  python -I -X utf8 D:/4/Unity/工具/wf_shell_run.py --out D:/4/_tmp_view/shell_probe/collection_cards_enter/replica_runN
说明：
  · 启动一个全新的复刻 player（环境 WF_SHELL_TRACE_DIR=<out>），等主菜单稳定；
  · 真鼠标点 收藏 → 等页面稳定 → 点 张牌 → 等入场动画+采样写盘结束（期间 ⛔ 不截图，截图会插帧污染时间线）；
  · 稳定后补一张终态截图；结束该 player；写 run_meta.json。
原版（oracle）当前由主代理按报告里的手工命令采集（需先起假服务端并用带 WF_SHELL_ORACLE_DIR 的环境启动原版）。
"""
import sys, os, json, time, subprocess, argparse, datetime

HERE = os.path.dirname(os.path.abspath(__file__))
WF_CLICK = os.path.join(HERE, "wf_click.py")
PLAYER_DIR = r"D:/4/_tmp_view/player"
PLAYER_EXE = os.path.join(PLAYER_DIR, "WarpforgePlayer.exe")

def run(cmd, timeout=30):
    p = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=timeout)
    return p.returncode, (p.stdout or b"").decode("utf-8", "replace")

def click(cmd):
    rc, out = run([sys.executable, "-I", "-X", "utf8", WF_CLICK] + cmd)
    if rc != 0:
        raise SystemExit("wf_click failed: %s -> %s" % (cmd, out.strip()))
    return out.strip()

def pidlist():
    rc, out = run([sys.executable, "-I", "-X", "utf8", WF_CLICK, "pidlist", "WarpforgeReplica"])
    pids = []
    for line in out.splitlines():
        line = line.strip()
        if line.startswith("pid="):
            try:
                pids.append(int(line.split()[0].split("=")[1]))
            except Exception:
                pass
    return pids

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--ready-sec", type=float, default=22.0)
    ap.add_argument("--click-settle", type=float, default=2.5)
    ap.add_argument("--anim-wait", type=float, default=6.0)
    a = ap.parse_args()
    out = os.path.abspath(a.out).replace("\\", "/")
    os.makedirs(out, exist_ok=True)
    if pidlist():
        raise SystemExit("已有 WarpforgeReplica 在运行；请先关闭，保证每次测量是新进程（firstShow 只播一次）")
    env = dict(os.environ)
    env.pop("ELECTRON_RUN_AS_NODE", None)
    env["WF_SHELL_TRACE_DIR"] = out
    args = [PLAYER_EXE, "-screen-fullscreen", "0", "-screen-width", "1600", "-screen-height", "900", "-wfscene", "Shell",
            "-wfwatch", "-wfwatchfile", os.path.join(out, "watch.log"), "-logFile", os.path.join(out, "player.log")]
    t_launch = time.time()
    proc = subprocess.Popen(args, cwd=PLAYER_DIR, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0))
    meta = {"side": "replica", "scenario": "collection.cards.enter", "started_local": datetime.datetime.now().isoformat(timespec="seconds"),
            "exe": PLAYER_EXE, "out": out, "ready_sec": a.ready_sec}
    try:
        pid = None
        deadline = time.time() + 40
        while time.time() < deadline:
            ps = pidlist()
            if ps:
                pid = ps[0]; break
            time.sleep(0.5)
        if pid is None:
            raise SystemExit("等不到 WarpforgeReplica 窗口")
        meta["pid"] = pid
        time.sleep(a.ready_sec)                         # 等主菜单稳定（含首启片头/加载），不参与动画 trace
        click(["win", str(pid)])
        click(["click", "71", "351", "left", "1"])     # 收藏（屏幕像素；窗口 rect(-7,0) 客户区起点(1,31)）
        time.sleep(a.click_settle)
        t_trigger = time.time()
        click(["click", "206", "421", "left", "1"])    # 张牌 → 首屏入场
        time.sleep(a.anim_wait)                         # 期间不截图/不移动鼠标
        trace = os.path.join(out, "shell_trace.jsonl")
        if not os.path.exists(trace):
            raise SystemExit("没有生成 shell_trace.jsonl")
        click(["shot", os.path.join(out, "after_settled.png").replace("\\", "/"), str(pid)])
        meta["trigger_local"] = datetime.datetime.fromtimestamp(t_trigger).isoformat(timespec="milliseconds")
        meta["trace_bytes"] = os.path.getsize(trace)
        meta["ok"] = True
    finally:
        try:
            subprocess.run(["taskkill", "/PID", str(proc.pid), "/F"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=10)
        except Exception:
            pass
        meta["elapsed_sec"] = round(time.time() - t_launch, 2)
        with open(os.path.join(out, "run_meta.json"), "w", encoding="utf-8", newline="\n") as f:
            json.dump(meta, f, ensure_ascii=False, indent=1)
    print(json.dumps(meta, ensure_ascii=False))
    return 0 if meta.get("ok") else 1

if __name__ == "__main__":
    sys.exit(main())
