# -*- coding: utf-8 -*-
"""wf_d4_agent.py — D4 复刻 Player 原生探针/检测桥 CLI（会话461）。
后端：Assets/CardPresentation/Core/WfReplicaAgent.cs（Player 默认监听 127.0.0.1:8770；WF_D4_AGENT=0 关；WF_D4_AGENT_PORT 改端口）。
用法：python -I -X utf8 D:/4/Unity/工具/wf_d4_agent.py <命令> [参数]
  ping | state
  tree [filter] [--active-only 1|0] [--max N] [--depth N]
  find <substr>                     tree 的别名（路径/名包含）
  roots [filter]                    原版式对象名查找（默认 Booster）
  snap [--root R] [--skip "A|B"] [--out file.json]
  rec start <file> [--root R] [--dt 0.016] [--seconds 30] [--skip "A|B"]
  rec stop | rec status
  quit
  win [pid] | shot <out.png> [--pid PID] [--raw]
  click <screen_x> <screen_y> [--right] [--times N] [--pid PID]
  wheel <screen_x> <screen_y> [notches] [--pid PID]
  tail <logfile> [-n N]             打印日志尾巴（只读）
环境：WF_D4_AGENT_PORT（默认8770）；WF_D4_PID（真鼠标/截图默认窗口PID；不给则取第一个 WarpforgeReplica 窗口）。
"""
import os, sys, json, time, subprocess, urllib.request

PORT = int(os.environ.get("WF_D4_AGENT_PORT", "8770"))
URL = "http://127.0.0.1:%d/" % PORT
WF_CLICK = r"D:/4/Unity/工具/wf_click.py"


def op(name, args=None, timeout=30):
    data = json.dumps({"op": name, "args": args or {}}, ensure_ascii=False).encode("utf-8")
    req = urllib.request.Request(URL, data=data, headers={"Content-Type": "application/json"})
    return json.loads(urllib.request.urlopen(req, timeout=timeout).read().decode("utf-8"))


def wc(*args, timeout=60):
    p = subprocess.run([sys.executable, "-I", "-X", "utf8", WF_CLICK] + [str(a) for a in args],
                       stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=timeout)
    return p.returncode, (p.stdout or b"").decode("utf-8", "replace").strip()


def find_pid():
    if os.environ.get("WF_D4_PID"):
        return os.environ["WF_D4_PID"]
    rc, out = wc("pidlist", "WarpforgeReplica")
    for line in out.splitlines():
        line = line.strip()
        if line.startswith("pid="):
            return line.split()[0].split("=")[1]
    raise SystemExit("找不到 WarpforgeReplica 窗口；设置 WF_D4_PID 或先启动 D4 Player")


def opt(argv, name, default=None):
    if name in argv:
        i = argv.index(name)
        v = argv[i + 1] if i + 1 < len(argv) else default
        del argv[i:i + 2]
        return v
    return default


def flag(argv, name):
    if name in argv:
        argv.remove(name)
        return True
    return False


def main():
    if len(sys.argv) < 2:
        print(__doc__); return 0
    cmd = sys.argv[1]; a = sys.argv[2:]
    if cmd in ("ping", "state"):
        print(json.dumps(op("ping"), ensure_ascii=False)); return 0
    if cmd == "env":
        print(json.dumps(op("env.state"), ensure_ascii=False, indent=1)); return 0
    if cmd == "cam":
        args = {}
        for i in range(0, len(a) - 1, 2): args[a[i].lstrip("-")] = a[i + 1]
        print(json.dumps(op("cam.set", args), ensure_ascii=False)); return 0
    if cmd in ("tree", "find"):
        mode = opt(a, "--active-only", "1"); maxn = int(opt(a, "--max", "4000")); depth = int(opt(a, "--depth", "0"))
        filt = a[0] if a else ""
        r = op("ui.tree", {"filter": filt, "activeOnly": mode not in ("0", "false"), "max": maxn, "depth": depth})
        if not r.get("ok"):
            print(json.dumps(r, ensure_ascii=False)); return 1
        for n in r["nodes"]:
            bits = [("A " if n.get("active") else "i "), n["path"][-110:]]
            if "text" in n: bits.append("text=" + repr(n["text"])[:32])
            if "gr" in n: bits.append("color=" + n["gr"].get("color", "") + " sprite=" + str(n["gr"].get("sprite")))
            if "mr" in n: bits.append("MR en=%s mat=%s mesh=%s visible=%s" % (n["mr"].get("en"), n["mr"].get("mat"), n["mr"].get("mesh"), n["mr"].get("visible")))
            if "ps" in n: bits.append("PS play=%s count=%s time=%s" % (n["ps"].get("playing"), n["ps"].get("count"), n["ps"].get("time")))
            print(" ".join(bits))
        print("-- nodes=%d" % r.get("count", 0)); return 0
    if cmd == "roots":
        filt = a[0] if a else "Booster"
        r = op("booster.roots", {"filter": filt})
        for x in r.get("roots", []): print("%4d  %-46s %s" % (x.get("childCount", 0), x.get("name", ""), x.get("path", "")[-110:]))
        print("-- count=%d" % r.get("count", 0)); return 0
    if cmd == "snap":
        root = opt(a, "--root", "Booster"); skip = opt(a, "--skip", ""); out = opt(a, "--out")
        r = op("booster.snap", {"root": root, "skip": skip}, timeout=60)
        s = r.get("snap")
        if out and s is not None:
            with open(out, "w", encoding="utf-8") as f: json.dump(s, f, ensure_ascii=False)
            print("ok wrote", out, "roots", [(x["name"], len(x["nodes"])) for x in s.get("roots", [])], "fx", len(s.get("fx", [])), "audio", len(s.get("audio", [])))
        elif s is not None:
            print("t=%s rt=%s roots=%s fx=%d audio=%d" % (s.get("t"), s.get("rt"), [(x["name"], len(x["nodes"])) for x in s.get("roots", [])], len(s.get("fx", [])), len(s.get("audio", []))))
        else:
            print(json.dumps(r, ensure_ascii=False)); return 1
        return 0
    if cmd == "rec":
        sub = a[0] if a else "status"; rest = a[1:]
        if sub == "start":
            if not rest: print("rec start <file> ..."); return 2
            file = rest[0]; root = opt(rest, "--root", "Booster"); dt = float(opt(rest, "--dt", "0.016")); sec = float(opt(rest, "--seconds", "30")); skip = opt(rest, "--skip", "")
            print(json.dumps(op("booster.rec.start", {"file": file, "root": root, "dt": dt, "seconds": sec, "skip": skip}), ensure_ascii=False)); return 0
        if sub == "stop": print(json.dumps(op("booster.rec.stop"), ensure_ascii=False)); return 0
        print(json.dumps(op("booster.rec.status"), ensure_ascii=False)); return 0
    if cmd == "quit":
        try: print(json.dumps(op("quit"), timeout=3))
        except Exception as e: print("quit sent (" + type(e).__name__ + ")")
        return 0
    if cmd == "win":
        pid = a[0] if a else find_pid(); rc, out = wc("win", pid); print(out); return rc
    if cmd == "shot":
        if not a: print("shot <out.png> [--pid PID]"); return 2
        out = a[0]; pid = opt(a, "--pid") or find_pid(); raw = flag(a, "--raw")
        if not raw: wc("win", pid); time.sleep(0.15)
        rc, txt = wc("shot", out, pid); print(txt); return rc
    if cmd == "click":
        if len(a) < 2: print("click <screen_x> <screen_y>"); return 2
        x, y = a[0], a[1]; rest = a[2:]; pid = opt(rest, "--pid") or find_pid(); times = opt(rest, "--times", "1"); btn = "right" if flag(rest, "--right") else "left"
        wc("win", pid); time.sleep(0.12); rc, txt = wc("click", x, y, btn, times); print(txt); return rc
    if cmd == "wheel":
        if len(a) < 2: print("wheel <screen_x> <screen_y> [notches]"); return 2
        x, y = a[0], a[1]; notches = a[2] if len(a) > 2 and not a[2].startswith("--") else "3"; rest = a[3:] if len(a) > 2 and not a[2].startswith("--") else a[2:]
        pid = opt(rest, "--pid") or find_pid(); wc("win", pid); time.sleep(0.12); rc, txt = wc("wheel", x, y, notches); print(txt); return rc
    if cmd == "tail":
        if not a: print("tail <logfile> [-n N]"); return 2
        n = int(opt(a, "-n", "30")); lines = open(a[0], "r", encoding="utf-8", errors="replace").read().split("\n")
        print("\n".join(lines[-n - 1:])); return 0
    print("unknown command " + cmd); return 2


if __name__ == "__main__":
    sys.exit(main())
