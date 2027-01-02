# -*- coding: utf-8 -*-
"""wf_oracle_run.py — 原版 L0a 受控出牌场景驱动（固化 s481 oracle.py/orib481.py/trial_*.py 的已验证做法）。

一个场景 = 一个全新原版进程（E:/warpforge/WarpforgeOffline.exe）
    WF_ENV_ORACLE_DIR=<out>  → EnvOracleProbe（orig_cmd.jsonl / orig_out.jsonl；ping/state）
    AgentBridge HTTP 127.0.0.1:8767 → battle.*（battle.state / add_hand / add_unit / add_mana / act / trait_dump …）
步骤（--scenario JSON，亦支持极简 TSV）：
    ensure_battle → add_unit / add_hand / ensure_mana / call(任意 battle.* 或 env.*) →
    capture(等停帧→全量原始读数→canonical) → play_card(battle.act 合法动作表) / use_skill → capture …
    （可选 end_turn_wait：换回合轮询到期；sleep）
输出到 --out：orig_cmd.jsonl / orig_out.jsonl（探针原生）、raw_events.jsonl（全部桥调用原文）、
    snapshots/<label>.raw.json + snapshots/<label>.canonical.json、canonical_baseline.json、canonical_final.json、summary.json。

⛔ 本脚本本身只由主对话实跑；子代理只用 --dry-run / 离线自测。
已知坑（R_oracle/对拍合同.md §一 7）已内置防护：
  · play_card 默认走 battle.act（原版 AI.ExecuteAction 的合法动作表）；play_card_ui 对 UM82 只回 queued 不执行（仅显式 via=ui）。
  · 主动技能闸门用 use_skill（TryUsingActiveAbilityOfCard）；battle.act type=5 绕过闸门，不用于证可用性。
  · add_unit 是真实入场（AddSummonUnit），可能吃在场「部署时」效果；基线 B 是加完之后的实测态。
  · battle.trait_dump 末尾会调 CardUI.UpdateTraitIcons（刷 UI）；只在停帧轮询与 capture 用，不是纯被动读。
  · 起手随机、原版练习局起点会变（turn1 35/30 或 turn2 33/29 带敌方部队）：每次原样记实测基线 B，不假设固定起点。
  · 原版无 seed/游标读写 op：不控种子，随机场景请 --repeat N 后交给 wf_battle_diff.py --mode random 只比支持集/频数。
"""
import argparse
import copy
import datetime
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request

TOOLS_DIR = os.path.dirname(os.path.abspath(__file__))
if TOOLS_DIR not in sys.path:
    sys.path.insert(0, TOOLS_DIR)
import canonical_snapshot as cs  # noqa: E402

# ───────────────────────────── 常量区（可移植：全部集中在这里；可用环境变量/CLI 覆盖） ─────────────────────────────
DEFAULT_EXE = os.environ.get("WF_ORACLE_EXE", r"E:\warpforge\WarpforgeOffline.exe")
DEFAULT_HOST = os.environ.get("WF_ORACLE_HOST", "127.0.0.1")
DEFAULT_PORT = int(os.environ.get("WF_ORACLE_PORT", "8767"))
DEFAULT_TIMEOUT_S = 260            # 单次试次总预算（s481 实测含启停约 2 分钟/试次）
LAUNCH_PING_MAX_S = 150
STAGE40_MAX_S = 150
MULLIGAN_UI_MAX_S = 40
STAGE50_MAX_S = 90
DEFAULT_STABLE_MS = 2000           # 停帧：连续不变 ≥ 此值（合同要求 ≥1s；校准默认更保守）
DEFAULT_POLL_MS = 350
DEFAULT_MAX_WAIT_MS = 30000
DEFAULT_MIN_READS = 2
DEFAULT_SETTLE_MS = 600            # 动作返回后先静置，再进入停帧轮询
DEFAULT_WAIT_CHANGE_MS = 12000     # 出牌后等状态可见变化（防「动画还没开始就判稳定」）
KILL_IMAGES = ("Warpforge.exe", "WarpforgeOffline.exe", "UnityCrashHandler64.exe")
WARPFORGE_DIR = os.path.dirname(DEFAULT_EXE)
# ────────────────────────────────────────────────────────────────────────────────────────────────────────────


def now_iso():
    return datetime.datetime.now().strftime("%Y-%m-%dT%H:%M:%S.") + ("%03d" % (int(time.time() * 1000) % 1000))


def sha1_text(s):
    return hashlib.sha1(s.encode("utf-8", "replace")).hexdigest()


def _write_json(path, obj):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    tmp = path + ".tmp"
    with open(tmp, "w", encoding="utf-8", newline="\n") as f:
        json.dump(obj, f, ensure_ascii=False, indent=1)
        f.write("\n")
    os.replace(tmp, path)


def _append_jsonl(path, obj):
    with open(path, "a", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(obj, ensure_ascii=False) + "\n")
        f.flush()


class RunAbort(Exception):
    pass


# ───────────────────────────── Windows 进程（沿用 s481 orib481.py） ─────────────────────────────

def list_pids(image):
    try:
        out = subprocess.run(["tasklist", "/FI", "IMAGENAME eq " + image, "/FO", "CSV", "/NH"],
                             capture_output=True, text=True, encoding="gbk", errors="replace").stdout
    except Exception:
        return []
    pids = []
    for ln in out.splitlines():
        parts = [p.strip('"') for p in ln.split('","')]
        if len(parts) >= 2 and parts[0].lower() == image.lower():
            try:
                pids.append(int(parts[1]))
            except Exception:
                pass
    return pids


def kill_orig(log):
    if os.name != "nt":
        raise RunAbort("wf_oracle_run.py 只能在 Windows 上驱动原版离线客户端")
    for name in KILL_IMAGES:
        for pid in list_pids(name):
            log("taskkill", name, pid)
            subprocess.run(["taskkill", "/F", "/PID", str(pid)], capture_output=True)
    for _ in range(20):
        if not list_pids("Warpforge.exe") and not list_pids("WarpforgeOffline.exe"):
            break
        time.sleep(0.5)
    time.sleep(0.5)


# ───────────────────────────── 场景加载（JSON / 极简 TSV） ─────────────────────────────

STEP_VERBS = {"ensure_battle", "ensure_mana", "add_hand", "add_unit", "play_card", "use_skill", "call", "env",
              "capture", "end_turn_wait", "sleep"}
_REF_RE = re.compile(r"^\$\{([A-Za-z_][A-Za-z0-9_]*)(?:\[(\d+)\])?\}$")


def load_scenario(path):
    with open(path, "r", encoding="utf-8-sig") as f:
        text = f.read()
    if path.lower().endswith(".json"):
        sc = json.loads(text)
    else:
        meta, steps, header = {}, [], None
        for raw in text.splitlines():
            ln = raw.rstrip("\r\n")
            if not ln.strip():
                continue
            if ln.lstrip().startswith("#"):
                m = re.match(r"^\s*#\s*([A-Za-z_][\w]*)\s*[:=]\s*(.*)$", ln)
                if m:
                    meta[m.group(1)] = m.group(2).strip()
                continue
            cells = ln.split("\t")
            if header is None:
                header = [c.strip() for c in cells]
                continue
            row = dict(zip(header, cells))
            step = {}
            for k, v in row.items():
                if k in ("seq", "args_json", "") or v == "":
                    continue
                step[k] = v
            if row.get("role") == "":
                step.pop("role", None)
            if row.get("args_json"):
                extra = json.loads(row["args_json"])
                if not isinstance(extra, dict):
                    raise ValueError("TSV args_json must be a JSON object")
                step.update(extra)
            if "wait_ms" in step:
                try:
                    step["wait_ms"] = int(step["wait_ms"])
                except Exception:
                    pass
            steps.append(step)
        sc = dict(meta)
        sc["steps"] = steps
        sc.setdefault("id", os.path.splitext(os.path.basename(path))[0])
    if not isinstance(sc, dict) or not isinstance(sc.get("steps"), list):
        raise ValueError("scenario must be a JSON object with a steps[] array")
    if "id" not in sc:
        raise ValueError("scenario missing id")
    for i, st in enumerate(sc["steps"]):
        if not isinstance(st, dict) or st.get("do") not in STEP_VERBS:
            raise ValueError("step #%d has unknown verb %r (allowed: %s)" % (i + 1, (st or {}).get("do") if isinstance(st, dict) else st, sorted(STEP_VERBS)))
    return sc


def _resolve_refs(obj, vars_, where=""):
    if isinstance(obj, dict):
        return {k: _resolve_refs(v, vars_, where) for k, v in obj.items()}
    if isinstance(obj, list):
        return [_resolve_refs(v, vars_, where) for v in obj]
    if isinstance(obj, str):
        m = _REF_RE.match(obj)
        if m:
            name, idx = m.group(1), m.group(2)
            if name not in vars_:
                raise RunAbort("undefined variable ${%s} at %s" % (name, where))
            val = vars_[name]
            if idx is not None:
                i = int(idx)
                if not isinstance(val, list) or i >= len(val):
                    raise RunAbort("variable ${%s[%s]} out of range (%d) at %s" % (name, idx, len(val) if isinstance(val, list) else -1, where))
                return val[i]
            return val
        return obj
    return obj


# ───────────────────────────── 运行器 ─────────────────────────────

class Runner:
    def __init__(self, scenario, out_dir, tag, args):
        self.sc = scenario
        self.out = os.path.abspath(out_dir)
        self.tag = tag
        self.args = args
        self.port = args.port
        self.url = "http://%s:%d/" % (args.host, args.port)
        self.exe = args.exe
        self.timeout = float(args.timeout if args.timeout is not None else (scenario.get("defaults") or {}).get("timeout_s", DEFAULT_TIMEOUT_S))
        self.started_at = now_iso()
        self.t0 = time.time()
        self.deadline = self.t0 + self.timeout
        self.seq = int(time.time() * 1000) % 1000000
        self.vars_ = {"units_added": [], "hand_added": []}
        self.snapshots = {}
        self.warnings = []
        self.step_log = []
        self.last_digest = None
        self.proc = None
        self.pid = None
        os.makedirs(self.out, exist_ok=True)
        self.cmd_path = os.path.join(self.out, "orig_cmd.jsonl")
        self.out_path = os.path.join(self.out, "orig_out.jsonl")
        self.events_path = os.path.join(self.out, "raw_events.jsonl")
        self.log_path = os.path.join(self.out, "run.log")
        open(self.events_path, "a", encoding="utf-8").close()
        self.run_meta = {}

    # ── 日志/记录
    def log(self, *a):
        s = " ".join(str(x) for x in a)
        line = time.strftime("%H:%M:%S ") + s
        print(line, flush=True)
        try:
            with open(self.log_path, "a", encoding="utf-8", newline="\n") as f:
                f.write(line + "\n")
        except Exception:
            pass

    def record(self, kind, **kw):
        ent = {"t": now_iso(), "elapsed_s": round(time.time() - self.t0, 3), "kind": kind}
        ent.update(kw)
        _append_jsonl(self.events_path, ent)

    def warn(self, msg):
        self.warnings.append(msg)
        self.log("WARN", msg)

    def remaining(self):
        return self.deadline - time.time()

    # ── EnvOracleProbe 文件通道（s481 oracle.py ocmd 的等价实现，目录参数化）
    def ocmd(self, cmd, timeout=15, **kw):
        self.seq += 1
        seq = self.seq
        req = {"seq": seq, "cmd": cmd}
        req.update(kw)
        line = json.dumps(req, ensure_ascii=False) + "\n"
        with open(self.cmd_path, "a", encoding="utf-8", newline="\n") as f:
            f.write(line)
            f.flush()
            os.fsync(f.fileno())
        t0 = time.time()
        while time.time() - t0 < timeout:
            try:
                with open(self.out_path, "r", encoding="utf-8", errors="replace") as f:
                    for ln in f:
                        ln = ln.strip()
                        if not ln:
                            continue
                        try:
                            o = json.loads(ln)
                        except Exception:
                            continue
                        if o.get("seq") == seq and o.get("kind") == "reply":
                            return o
            except FileNotFoundError:
                pass
            time.sleep(0.03)
        raise TimeoutError("EnvOracle cmd timeout: %s %s" % (cmd, kw))

    def env_try(self, cmd, timeout=5, **kw):
        try:
            return self.ocmd(cmd, timeout=timeout, **kw)
        except Exception as e:
            return {"ok": False, "error": "ocmd_exc:%s" % e}

    # ── AgentBridge HTTP（s481 oracle.agent 等价）
    def agent(self, op, args=None, timeout=40):
        data = json.dumps({"op": op, "args": args or {}}, ensure_ascii=False).encode("utf-8")
        req = urllib.request.Request(self.url, data=data, headers={"Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=timeout) as r:
                body = r.read().decode("utf-8", "replace")
        except Exception as e:
            return {"ok": False, "error": "http:%s:%s" % (type(e).__name__, e)}
        try:
            return json.loads(body)
        except Exception:
            return {"ok": False, "error": "bad_reply", "raw": body[:400]}

    def call(self, op, args=None, timeout=40, label=None):
        t = time.time()
        r = self.agent(op, args or {}, timeout=timeout)
        self.record("agent", label=label, op=op, args=args or {}, reply=r, dt_ms=round((time.time() - t) * 1000))
        return r

    # ── 启动 / 清理
    def launch(self):
        if self.args.keep_existing:
            stale = [n for n in KILL_IMAGES if list_pids(n)]
            if stale:
                raise RunAbort("已有原版进程在跑且指定 --keep-existing: %s" % stale)
        else:
            kill_orig(self.log)
        env = dict(os.environ)
        env["WF_ENV_ORACLE_DIR"] = self.out
        env["WF_AGENT_PORT"] = str(self.port)
        self.log("launch", self.exe, "WF_ENV_ORACLE_DIR=" + self.out, "port=%d" % self.port)
        t0 = time.time()
        self.proc = subprocess.Popen([self.exe], env=env, close_fds=True)
        pid = None
        while time.time() - t0 < min(LAUNCH_PING_MAX_S, max(10, self.remaining())):
            time.sleep(1.5)
            try:
                r = self.ocmd("ping", timeout=2)
                if r.get("ok"):
                    pid = r.get("pid")
                    break
            except Exception:
                pass
            if self.proc.poll() is not None and time.time() - t0 > 8:
                # launcher 可能自己退出（转交子进程）；继续等 ping 即可
                pass
        if pid is None:
            raise RunAbort("oracle ping timeout (EnvOracleProbe 未就绪；看 %s)" % self.out)
        self.pid = pid
        self.log("oracle up pid", pid, "after", round(time.time() - t0, 1), "s")
        self.record("oracle_up", pid=pid, after_s=round(time.time() - t0, 1))
        # AgentBridge 就绪（可能比 EnvOracle 略晚）
        for _ in range(30):
            r = self.agent("sys.ping", {}, timeout=5)
            if r.get("ok"):
                break
            time.sleep(0.5)
        else:
            raise RunAbort("AgentBridge %s 未就绪" % self.url)

    def cleanup(self):
        if self.args.keep_open:
            self.log("keep-open: 保留原版进程（pid=%s）" % self.pid)
            return
        try:
            kill_orig(self.log)
        except Exception as e:
            self.log("cleanup error", e)

    # ── 轻量签名（停帧判据；s481 trial_gof31 的 key 扩展为 state+双方mana+词条）
    def light_signature(self):
        s = self.agent("battle.state", {}, timeout=15)
        if not isinstance(s, dict) or not s.get("ok"):
            return None, None
        sig = {
            "turn": s.get("turn"), "pturn": s.get("player_turn"), "allow": s.get("allow_player_actions"),
            "stage": s.get("stage"), "ui": s.get("ui_state"),
            "mana": [s.get("mana_unused"), s.get("mana_total")], "faith": s.get("faith"), "spirit": s.get("spirit"),
            "hhp": [s.get("hero_hp_player"), s.get("hero_hp_enemy")],
            "hand": sorted([[h.get("id"), h.get("raw_id"), h.get("cost"), h.get("hp"), h.get("atk_melee"), h.get("atk_ranged"), h.get("used_active")] for h in (s.get("hand") or [])], key=lambda x: str(x[0])),
            "up": sorted([[u.get("id"), u.get("raw_id"), u.get("hp"), u.get("atk_melee"), u.get("atk_ranged"), u.get("cost")] for u in (s.get("units_player") or [])], key=lambda x: str(x[0])),
            "ue": sorted([[u.get("id"), u.get("raw_id"), u.get("hp"), u.get("atk_melee"), u.get("atk_ranged"), u.get("cost")] for u in (s.get("units_enemy") or [])], key=lambda x: str(x[0])),
            "actions": [[a.get("type_name"), a.get("acting_id"), a.get("target_id"), a.get("mana_cost")] for a in (s.get("actions") or [])],
            "choosing": s.get("choosing"), "choices": [[c.get("index"), c.get("id")] for c in (s.get("choices") or [])],
        }
        ev = self.env_try("state", timeout=4)
        if isinstance(ev, dict) and ev.get("ok") and isinstance(ev.get("state"), dict):
            es = ev["state"]
            pl = es.get("player") or {}
            en = es.get("enemy") or {}
            sig["env"] = {"pt": pl.get("totalMana"), "pu": pl.get("unusedMana"), "et": en.get("totalMana"), "eu": en.get("unusedMana"), "eh": en.get("heroHp"), "ph": pl.get("heroHp")}
        else:
            sig["env"] = "ERR"
        ids = []
        for k in ("hero_player", "hero_enemy"):
            v = s.get(k)
            if isinstance(v, int) and v not in ids:
                ids.append(v)
        for key in ("units_player", "units_enemy"):
            for u in s.get(key) or []:
                v = u.get("id")
                if isinstance(v, int) and v not in ids:
                    ids.append(v)
        tr = {}
        for uid in ids:
            r = self.agent("battle.trait_dump", {"id": uid}, timeout=15)
            if isinstance(r, dict) and r.get("ok") and isinstance(r.get("currentTraits"), list):
                tr[str(uid)] = sorted([[t.get("trait"), t.get("value"), t.get("hide")] for t in r["currentTraits"]], key=lambda x: str(x[0]))
            else:
                tr[str(uid)] = "ERR"
        sig["traits"] = tr
        digest = sha1_text(json.dumps(sig, ensure_ascii=False, sort_keys=True))
        return digest, s

    # ── 等停帧：连续 stable_ms 签名不变
    def wait_stable(self, label, stable_ms=None, poll_ms=None, max_ms=None, min_reads=None, min_elapsed_ms=0):
        stable_ms = int(stable_ms if stable_ms is not None else DEFAULT_STABLE_MS)
        poll_ms = int(poll_ms if poll_ms is not None else DEFAULT_POLL_MS)
        max_ms = int(max_ms if max_ms is not None else max(DEFAULT_MAX_WAIT_MS, stable_ms * 6))
        min_reads = int(min_reads if min_reads is not None else DEFAULT_MIN_READS)
        t0 = time.time()
        last = None
        since = t0
        polls = []
        reads = 0
        changes = 0
        stable = False
        last_state = None
        while True:
            now = time.time()
            if now - t0 > max_ms / 1000.0 or self.remaining() <= 0:
                break
            digest, state = self.light_signature()
            now = time.time()
            reads += 1
            if digest is not None:
                last_state = state
                if digest != last:
                    if last is not None:
                        changes += 1
                    last = digest
                    since = now
                polls.append({"t_ms": int((now - t0) * 1000), "stable_for_ms": int((now - since) * 1000), "digest": digest[:12]})
                if (now - since) * 1000 >= stable_ms and reads >= min_reads and (now - t0) * 1000 >= min_elapsed_ms:
                    stable = True
                    break
            time.sleep(poll_ms / 1000.0)
        waited = int((time.time() - t0) * 1000)
        self.last_digest = last
        self.log("stable[%s]=%s reads=%d changes=%d waited=%dms sig=%s" % (label, stable, reads, changes, waited, (last or "")[:12]))
        self.record("wait_stable", label=label, stable=stable, reads=reads, changes=changes, waited_ms=waited, stable_ms=stable_ms, polls=polls[-40:])
        if not stable:
            self.warn("停帧超时/未稳定: %s (reads=%d waited=%dms)" % (label, reads, waited))
        return stable, polls, waited

    # ── 全量 capture
    def capture(self, label, role=None, stable_ms=None, poll_ms=None, max_ms=None, min_reads=None, min_elapsed_ms=0):
        t0 = time.time()
        stable, polls, waited = self.wait_stable(label, stable_ms, poll_ms, max_ms, min_reads, min_elapsed_ms)
        state = self.call("battle.state", {}, timeout=20, label=label)
        if not (isinstance(state, dict) and state.get("ok")):
            raise RunAbort("capture[%s]: battle.state failed: %r" % (label, state))
        env_state = self.env_try("state", timeout=6)
        result = self.call("battle.result", {}, timeout=15, label=label)
        lists = self.call("battle.lists", {}, timeout=20, label=label)
        ids = []
        for k in ("hero_player", "hero_enemy"):
            v = state.get(k)
            if isinstance(v, int) and v not in ids:
                ids.append(v)
        for key in ("units_player", "units_enemy"):
            for u in state.get(key) or []:
                v = u.get("id")
                if isinstance(v, int) and v not in ids:
                    ids.append(v)
        cards, traits, traitvals = {}, {}, {}
        for uid in ids:
            cards[str(uid)] = self.call("battle.card", {"id": uid}, timeout=15, label=label)
            td = self.call("battle.trait_dump", {"id": uid}, timeout=20, label=label)
            traits[str(uid)] = td
            tv = {}
            if isinstance(td, dict) and td.get("ok") and isinstance(td.get("currentTraits"), list):
                for t in td["currentTraits"]:
                    tid = cs._int((t or {}).get("trait"))
                    if tid is None:
                        continue
                    name = cs.TRAIT_ID_TO_NAME.get(tid)
                    if not name or name in tv:
                        continue
                    tv[name] = self.call("battle.traitval", {"id": uid, "trait": name}, timeout=15, label=label)
            traitvals[str(uid)] = tv
        avail = {}
        for h in state.get("hand") or []:
            hid = h.get("id")
            if isinstance(hid, int):
                avail[str(hid)] = self.call("battle.avail", {"id": hid}, timeout=15, label=label)
        raw = {
            "schema": "wf-oracle-raw-snapshot/1", "label": label, "role": role,
            "captured_at": now_iso(), "stable": stable, "waited_ms": waited,
            "stable_ms": int(stable_ms if stable_ms is not None else DEFAULT_STABLE_MS),
            "polls": polls, "bridge": {"state": state, "env_state": env_state, "result": result, "lists": lists,
                                       "cards": {k: v for k, v in cards.items()}, "traits": traits, "traitvals": traitvals, "avail": avail},
        }
        snapdir = os.path.join(self.out, "snapshots")
        raw_path = os.path.join(snapdir, label + ".raw.json")
        _write_json(raw_path, raw)
        meta = {"checkpoint": label, "scenario": self.sc.get("id"), "question": self.sc.get("question"), "role": role,
                "tag": self.tag, "raw_path": "snapshots/%s.raw.json" % label}
        canon = cs.canonical_from_oracle_raw(raw, meta=meta)
        cpath = os.path.join(snapdir, label + ".canonical.json")
        _write_json(cpath, canon)
        self.snapshots[label] = {"role": role, "stable": stable, "waited_ms": waited, "captured_at": raw["captured_at"],
                                 "raw": "snapshots/%s.raw.json" % label, "canonical": "snapshots/%s.canonical.json" % label,
                                 "total_ms": int((time.time() - t0) * 1000)}
        self.record("capture", label=label, role=role, stable=stable, waited_ms=waited)
        self._write_summary("running")
        return canon

    # ── 高级步骤
    def _state(self, timeout=15):
        s = self.agent("battle.state", {}, timeout=timeout)
        if not isinstance(s, dict) or not s.get("ok"):
            raise RunAbort("battle.state failed: %r" % (str(s)[:200],))
        return s

    def do_ensure_battle(self, step):
        args = step.get("args") or {}
        started = False
        last = None
        for attempt in range(12):
            r = self.call("battle.start", args, timeout=40, label="ensure_battle")
            last = r
            self.log("battle.start", json.dumps(r, ensure_ascii=False)[:200])
            if r.get("ok") or "already_in_battle" in str(r.get("error")):
                started = True
                break
            time.sleep(4)
        if not started:
            raise RunAbort("battle.start 连续失败: %r" % (last,))
        stage = None
        t0 = time.time()
        while time.time() - t0 < STAGE40_MAX_S and self.remaining() > 0:
            time.sleep(1.5)
            s = self.agent("battle.state", {}, timeout=15)
            if isinstance(s, dict) and s.get("ok"):
                stage = s.get("stage")
                if stage == 40:
                    break
        self.log("stage", stage, "after", round(time.time() - t0, 1), "s")
        if stage != 40:
            raise RunAbort("未到换牌阶段 stage40（实际 %r）" % (stage,))
        t1 = time.time()
        ready = False
        while time.time() - t1 < MULLIGAN_UI_MAX_S and self.remaining() > 0:
            s = self.agent("battle.state", {}, timeout=15)
            if isinstance(s, dict) and s.get("ok") and (s.get("ui_state") == 11 or s.get("mulligan_hand")):
                ready = True
                break
            time.sleep(1.5)
        self.log("mulligan ui ready", ready)
        if not ready:
            self.warn("换牌 UI 就绪判据未命中（继续尝试 battle.mulligan）")
        for _ in range(6):
            r = self.call("battle.mulligan", {}, timeout=30, label="ensure_battle")
            self.log("mulligan", json.dumps(r, ensure_ascii=False)[:160])
            if r.get("ok") or r.get("done"):
                break
            time.sleep(3)
        t0 = time.time()
        while time.time() - t0 < STAGE50_MAX_S and self.remaining() > 0:
            time.sleep(1.5)
            s = self.agent("battle.state", {}, timeout=15)
            if isinstance(s, dict) and s.get("ok") and s.get("stage") == 50 and s.get("player_turn"):
                self.log("stage50 turn", s.get("turn"), "mana", s.get("mana_unused"), s.get("mana_total"), "hhp", s.get("hero_hp_player"), s.get("hero_hp_enemy"))
                self.record("stage50", turn=s.get("turn"), mana=[s.get("mana_unused"), s.get("mana_total")], hhp=[s.get("hero_hp_player"), s.get("hero_hp_enemy")])
                return
        raise RunAbort("未到 stage50 且轮到我方")

    def do_ensure_mana(self, step):
        need = int(_resolve_refs(step.get("need"), self.vars_, "ensure_mana"))
        waited = 0
        for _ in range(4):
            s = self._state()
            total = s.get("mana_total") or 0
            unused = s.get("mana_unused") or 0
            if total >= need and unused >= need:
                break
            n = max(1, min(20, need - unused))
            r = self.call("battle.add_mana", {"n": n}, timeout=25, label="ensure_mana")
            if not r.get("ok"):
                raise RunAbort("battle.add_mana 失败: %r" % (r,))
            self.log("add_mana", n, "→ need", need)
            time.sleep(int(step.get("wait_ms", 700)) / 1000.0)
            waited += 1
        s = self._state()
        if (s.get("mana_total") or 0) < need or (s.get("mana_unused") or 0) < need:
            raise RunAbort("ensure_mana 后法力仍不足 need=%d got total=%s unused=%s" % (need, s.get("mana_total"), s.get("mana_unused")))
        self.record("ensure_mana", need=need, mana=[s.get("mana_unused"), s.get("mana_total")], calls=waited)

    def do_add_hand(self, step):
        ids = _resolve_refs(step.get("ids"), self.vars_, "add_hand")
        before = self._state()
        before_ids = set(h.get("id") for h in before.get("hand") or [])
        r = self.call("battle.add_hand", {"ids": ids}, timeout=25, label="add_hand")
        self.log("add_hand", ids, json.dumps(r, ensure_ascii=False)[:200])
        if not r.get("ok") or r.get("added") != len(ids) or r.get("errors"):
            raise RunAbort("battle.add_hand 失败/部分失败: %r" % (r,))
        time.sleep(int(step.get("wait_ms", 800)) / 1000.0)
        after = self._state()
        new = [h.get("id") for h in after.get("hand") or [] if h.get("id") not in before_ids]
        self.vars_["hand_added"].extend(new)
        self.record("add_hand", ids=ids, new_hand_ids=new)
        if len(new) < len(ids):
            self.warn("add_hand 后新手牌实例数(%d)少于加入数(%d)（可能满手被吞/即时效果）" % (len(new), len(ids)))

    def do_add_unit(self, step):
        cid = _resolve_refs(step.get("id"), self.vars_, "add_unit")
        player = bool(step.get("player", False))
        n = int(step.get("n", 1))
        pos = step.get("pos")
        wait_ms = int(step.get("wait_ms", 900))
        key = "units_player" if player else "units_enemy"
        for k in range(n):
            before = self._state()
            before_ids = set(u.get("id") for u in before.get(key) or [])
            kw = {"id": cid, "player": player}
            if pos is not None:
                kw["pos"] = pos
            r = self.call("battle.add_unit", kw, timeout=25, label="add_unit")
            self.log("add_unit", cid, "player=%s" % player, json.dumps(r, ensure_ascii=False)[:160])
            if not r.get("ok") or r.get("errors") or not r.get("added"):
                raise RunAbort("battle.add_unit 失败: %r" % (r,))
            time.sleep(wait_ms / 1000.0)
            new = []
            for _try in range(6):
                after = self._state()
                new = [u.get("id") for u in after.get(key) or [] if u.get("id") not in before_ids]
                if len(new) >= int(r.get("added") or 1):
                    break
                time.sleep(0.4)
            for nid in new:
                self.vars_["units_added"].append(nid)
            self.record("add_unit", id=cid, player=player, new_instance_ids=new, units_added=list(self.vars_["units_added"]))
            if len(new) < int(r.get("added") or 1):
                self.warn("add_unit %s 报 added=%s 但状态只见新实例 %s（可能入场即被替换/合并）" % (cid, r.get("added"), new))

    def do_play_card(self, step):
        raw = _resolve_refs(step.get("raw"), self.vars_, "play_card")
        via = step.get("via", "act")
        s = self._state()
        cand = [h for h in s.get("hand") or [] if h.get("raw_id") == raw]
        if not cand:
            raise RunAbort("play_card: 手牌里找不到 raw=%s；当前手牌 raw=%s" % (raw, [h.get("raw_id") for h in s.get("hand") or []]))
        occ = int(step.get("occurrence", 0))
        if occ >= len(cand):
            raise RunAbort("play_card: raw=%s 手牌只有 %d 张，occurrence=%d 越界" % (raw, len(cand), occ))
        h = cand[occ]
        hid = h.get("id")
        target = step.get("target")
        target = _resolve_refs(target, self.vars_, "play_card.target") if target is not None else None
        if target is not None and not isinstance(target, int):
            raise RunAbort("play_card.target 需解析为 int 实例号，得到 %r" % (target,))
        pre = self.last_digest
        if pre is None:
            pre, _ = self.light_signature()
        self.record("play_card_begin", raw=raw, hand_id=hid, cost=h.get("cost"), target=target, via=via, pre_digest=pre)
        if via == "ui":
            kw = {"id": hid}
            if target is not None:
                kw["target"] = target
            r = self.call("battle.play_card_ui", kw, timeout=30, label="play_card")
            self.log("play_card_ui", raw, json.dumps(r, ensure_ascii=False)[:260])
            if not r.get("ok"):
                raise RunAbort("battle.play_card_ui 失败: %r" % (r,))
            wait_change_ms = int(step.get("wait_change_ms", 9000))
            settle_ms = int(step.get("settle_ms", 1200))
        else:
            # 用原版合法动作表：type_name=playCard 且 acting_id==该手牌实例；有目标时 target_id 必须等于所选目标
            wait_action_ms = int(step.get("wait_action_ms", 15000))
            act = None
            acts = []
            t0 = time.time()
            while time.time() - t0 < wait_action_ms / 1000.0 and self.remaining() > 0:
                s = self._state()
                acts = s.get("actions") or []
                m = []
                for a in acts:
                    if a.get("type_name") != "playCard" or a.get("acting_id") != hid:
                        continue
                    if target is not None and a.get("target_id") != target:
                        continue
                    m.append(a)
                if m:
                    # 目标型：若多个同 target_id 副本，取第一个；无目标型 target 可能为 0（哨兵）
                    act = m[0]
                    break
                time.sleep(0.5)
            if act is None:
                self.record("play_card_no_action", raw=raw, hand_id=hid, target=target,
                            actions=[[a.get("id"), a.get("type_name"), a.get("acting_id"), a.get("target_id"), a.get("mana_cost")] for a in acts][:30])
                raise RunAbort("play_card: %.1fs 内合法动作表没有 raw=%s hand_id=%s target=%s 的 playCard（actions=%s）" % (
                    wait_action_ms / 1000.0, raw, hid, target, [(a.get("type_name"), a.get("acting_id"), a.get("target_id")) for a in acts][:12]))
            r = self.call("battle.act", {"id": act.get("id")}, timeout=30, label="play_card")
            self.log("play_card", raw, "act", act.get("id"), "target", target, json.dumps(r, ensure_ascii=False)[:200])
            if not r.get("ok"):
                raise RunAbort("battle.act 执行 %s 失败: %r" % (act.get("id"), r))
            self.record("play_card_action", raw=raw, hand_id=hid, target=target, action=act, reply=r)
            wait_change_ms = int(step.get("wait_change_ms", DEFAULT_WAIT_CHANGE_MS))
            settle_ms = int(step.get("settle_ms", DEFAULT_SETTLE_MS))
        # 等「可见变化」：出牌至少应使手牌/法力/盘面签名区别于出牌前
        changed = False
        t0 = time.time()
        d = None
        while time.time() - t0 < wait_change_ms / 1000.0 and self.remaining() > 0:
            d, _st = self.light_signature()
            if d is not None and d != pre:
                changed = True
                break
            time.sleep(0.25)
        dt = int((time.time() - t0) * 1000)
        self.log("play_card[%s] visible_change=%s after %dms" % (raw, changed, dt))
        self.record("play_card_changed", raw=raw, changed=changed, dt_ms=dt, digest=(d or "")[:12])
        if not changed:
            self.warn("出牌后 %dms 内签名未变化（可能未执行/只入队/纯被动）：raw=%s via=%s" % (wait_change_ms, raw, via))
        self.last_digest = d or pre
        time.sleep(settle_ms / 1000.0)

    def do_use_skill(self, step):
        s = self._state()
        act = step.get("act")
        if act is None and step.get("raw"):
            raw = _resolve_refs(step.get("raw"), self.vars_, "use_skill")
            us = [u for u in s.get("units_player") or [] if u.get("raw_id") == raw]
            if not us:
                raise RunAbort("use_skill: 我方场上找不到 raw=%s" % raw)
            act = us[0].get("id")
        act = _resolve_refs(act, self.vars_, "use_skill.act")
        kw = {"act": int(act)}
        if step.get("tgt") is not None:
            kw["tgt"] = int(_resolve_refs(step.get("tgt"), self.vars_, "use_skill.tgt"))
        r = self.call("battle.use_skill", kw, timeout=30, label="use_skill")
        self.log("use_skill", kw, json.dumps(r, ensure_ascii=False)[:240])
        if not r.get("ok"):
            self.warn("battle.use_skill 返回非 ok（主动闸未过/不可用）: %r" % (r,))
        time.sleep(int(step.get("wait_ms", 800)) / 1000.0)
        self.last_digest = None

    def do_call(self, step):
        op = step.get("op")
        if not isinstance(op, str) or not op:
            raise RunAbort("call 步骤缺 op")
        args = _resolve_refs(step.get("args") or {}, self.vars_, "call:" + op)
        r = self.call(op, args, timeout=step.get("timeout", 30), label=step.get("label"))
        if step.get("required", False) and not (isinstance(r, dict) and r.get("ok")):
            raise RunAbort("%s 失败（required）: %r" % (op, r))
        time.sleep(int(step.get("wait_ms", 0)) / 1000.0)

    def do_env(self, step):
        cmd = step.get("cmd")
        kw = {k: _resolve_refs(v, self.vars_, "env") for k, v in step.items() if k not in ("do", "cmd", "label", "wait_ms", "timeout")}
        r = self.env_try(cmd, timeout=step.get("timeout", 15), **kw)
        self.record("env", cmd=cmd, args=kw, reply=r)
        self.log("env", cmd, json.dumps(r, ensure_ascii=False)[:200])

    def do_end_turn_wait(self, step):
        s0 = self._state()
        before_turn = s0.get("turn") or 0
        r = self.call("battle.end_turn", {}, timeout=30, label=step.get("label"))
        self.log("end_turn", json.dumps(r, ensure_ascii=False)[:200])
        if not r.get("ok"):
            raise RunAbort("battle.end_turn 被拒: %r" % (r,))
        max_ms = int(step.get("max_ms", 90000))
        poll_ms = int(step.get("poll_ms", 1200))
        t0 = time.time()
        last = None
        reached = False
        while (time.time() - t0) * 1000 < max_ms and self.remaining() > 0:
            time.sleep(poll_ms / 1000.0)
            s = self.agent("battle.state", {}, timeout=15)
            if not (isinstance(s, dict) and s.get("ok")):
                continue
            b = {"t_ms": int((time.time() - t0) * 1000), "turn": s.get("turn"), "pturn": s.get("player_turn"),
                 "hhp": [s.get("hero_hp_player"), s.get("hero_hp_enemy")],
                 "UP": [[u.get("id"), u.get("raw_id"), u.get("hp")] for u in s.get("units_player") or []],
                 "UE": [[u.get("id"), u.get("raw_id"), u.get("hp")] for u in s.get("units_enemy") or []]}
            key = json.dumps([b["turn"], b["pturn"], b["hhp"], b["UP"], b["UE"]], sort_keys=True)
            if key != last:
                self.record("end_turn_poll", label=step.get("label"), **b)
                self.log("poll", b["t_ms"], "ms turn=%s pturn=%s hhp=%s" % (b["turn"], b["pturn"], b["hhp"]))
                last = key
            if s.get("player_turn") and (s.get("turn") or 0) > before_turn:
                reached = True
                break
        if not reached:
            self.warn("end_turn_wait 未在 %dms 内回到我方新回合" % max_ms)
        self.record("end_turn_done", label=step.get("label"), reached=reached, dt_ms=int((time.time() - t0) * 1000))
        self.last_digest = None
        if reached and (step.get("label") or step.get("role")):
            self.capture(step.get("label") or "after_end_turn", role=step.get("role"), stable_ms=step.get("stable_ms"),
                         poll_ms=step.get("poll_ms"), max_ms=step.get("max_capture_ms"))

    def do_sleep(self, step):
        ms = int(_resolve_refs(step.get("ms", 0), self.vars_, "sleep"))
        time.sleep(ms / 1000.0)

    # ── 汇总
    def _write_summary(self, status, error=None):
        base = next((k for k, v in self.snapshots.items() if v.get("role") == "baseline"), None)
        end = next((k for k in reversed(list(self.snapshots.keys())) if self.snapshots[k].get("role") == "end"), None)
        if end is None and self.snapshots:
            end = list(self.snapshots.keys())[-1]
        summary = {
            "schema": "wf-oracle-run/1", "scenario": self.sc.get("id"), "question": self.sc.get("question"),
            "title": self.sc.get("title"), "tag": self.tag, "status": status, "error": error,
            "started_at": self.started_at, "updated_at": now_iso(), "elapsed_s": round(time.time() - self.t0, 1),
            "exe": self.exe, "port": self.port, "oracle_pid": self.pid, "out_dir": self.out,
            "repeat_index": getattr(self.args, "repeat_index", None),
            "snapshots": copy.deepcopy(self.snapshots), "baseline": base, "final": end,
            "vars": copy.deepcopy(self.vars_), "warnings": self.warnings, "steps": self.step_log,
        }
        self.summary = summary
        _write_json(os.path.join(self.out, "summary.json"), summary)
        return summary

    def run(self):
        steps = self.sc["steps"]
        status, error = "completed", None
        idx = 0
        try:
            self.launch()
            self._write_summary("running")
            for idx, step in enumerate(steps):
                verb = step.get("do")
                desc = {k: v for k, v in step.items() if k not in ("do",)}
                self.log("[%d/%d] %s %s" % (idx + 1, len(steps), verb, json.dumps(desc, ensure_ascii=False)[:180]))
                t = time.time()
                if verb == "ensure_battle":
                    self.do_ensure_battle(step)
                elif verb == "ensure_mana":
                    self.do_ensure_mana(step)
                elif verb == "add_hand":
                    self.do_add_hand(step)
                elif verb == "add_unit":
                    self.do_add_unit(step)
                elif verb == "play_card":
                    self.do_play_card(step)
                elif verb == "use_skill":
                    self.do_use_skill(step)
                elif verb == "call":
                    self.do_call(step)
                elif verb == "env":
                    self.do_env(step)
                elif verb == "capture":
                    self.last_digest = None
                    self.capture(step.get("label") or ("snap%d" % idx), role=step.get("role"), stable_ms=step.get("stable_ms"),
                                 poll_ms=step.get("poll_ms"), max_ms=step.get("max_ms"), min_reads=step.get("min_reads"),
                                 min_elapsed_ms=step.get("min_elapsed_ms", int(step.get("min_wait_ms", 0))))
                elif verb == "end_turn_wait":
                    self.do_end_turn_wait(step)
                elif verb == "sleep":
                    self.do_sleep(step)
                self.step_log.append({"index": idx, "do": verb, "ok": True, "ms": int((time.time() - t) * 1000)})
                self._write_summary("running")
            if not self.snapshots:
                self.warn("场景结束但没有任何 capture 快照")
        except RunAbort as e:
            status, error = "aborted", str(e)
            self.log("ABORT:", error)
            self.step_log.append({"index": idx, "do": steps[idx].get("do") if idx < len(steps) else "?", "ok": False, "error": error})
        except Exception as e:  # noqa: BLE001
            status, error = "error", "%s: %s" % (type(e).__name__, e)
            self.log("ERROR:", error)
            self.step_log.append({"index": idx, "do": steps[idx].get("do") if idx < len(steps) else "?", "ok": False, "error": error})
        finally:
            try:
                self.cleanup()
            except Exception:
                pass
        base = next((k for k, v in self.snapshots.items() if v.get("role") == "baseline"), None)
        end = next((k for k in reversed(list(self.snapshots.keys())) if self.snapshots[k].get("role") == "end"), None)
        if end is None and self.snapshots:
            end = list(self.snapshots.keys())[-1]
        if base is not None:
            shutil.copyfile(os.path.join(self.out, self.snapshots[base]["canonical"]), os.path.join(self.out, "canonical_baseline.json"))
        if end is not None:
            shutil.copyfile(os.path.join(self.out, self.snapshots[end]["canonical"]), os.path.join(self.out, "canonical_final.json"))
        s = self._write_summary(status, error)
        return 0 if status == "completed" else 1, s


# ───────────────────────────── dry-run ─────────────────────────────

def _describe_step(i, step, vars_):
    verb = step.get("do")
    extra = {k: v for k, v in step.items() if k != "do"}
    try:
        resolved = _resolve_refs(extra, vars_)
    except RunAbort as e:
        return "  %2d. %-14s %-70s  !! %s" % (i + 1, verb, json.dumps(extra, ensure_ascii=False)[:70], e)
    if verb == "ensure_battle":
        return "  %2d. %-14s battle.start %s → 等 ping → 等 stage40 → battle.mulligan → 等 stage50 && player_turn" % (i + 1, verb, json.dumps(resolved.get("args") or {}, ensure_ascii=False))
    if verb == "ensure_mana":
        return "  %2d. %-14s 轮询 battle.state 直到 mana_total≥%s 且 mana_unused≥%s，不足则 battle.add_mana(n=差额)" % (i + 1, verb, resolved["need"], resolved["need"])
    if verb == "add_hand":
        return "  %2d. %-14s battle.add_hand ids=%s（记录新增手牌实例→vars.hand_added）" % (i + 1, verb, resolved["ids"])
    if verb == "add_unit":
        return "  %2d. %-14s battle.add_unit id=%s player=%s n=%s pos=%s（真实入场；新实例→vars.units_added）" % (i + 1, verb, resolved["id"], resolved.get("player", False), resolved.get("n", 1), resolved.get("pos"))
    if verb == "play_card":
        return "  %2d. %-14s %s raw=%s target=%s via=%s：轮询 battle.state.actions 找 type_name=playCard&acting_id=手牌实例%s → battle.act{id=动作id} → 等签名变化 → 静置" % (
            i + 1, verb, "battle.act" if resolved.get("via", "act") == "act" else "battle.play_card_ui", resolved.get("raw"), resolved.get("target"), resolved.get("via", "act"),
            ("&target_id=%s" % resolved.get("target")) if resolved.get("target") is not None else "")
    if verb == "use_skill":
        return "  %2d. %-14s battle.use_skill %s（走 TryUsingActiveAbilityOfCard 主动闸；不用 act type=5）" % (i + 1, verb, json.dumps({k: resolved.get(k) for k in ("act", "raw", "tgt") if resolved.get(k) is not None}, ensure_ascii=False))
    if verb == "call":
        return "  %2d. %-14s AgentBridge %s %s%s" % (i + 1, verb, resolved.get("op"), json.dumps(resolved.get("args") or {}, ensure_ascii=False), " [required]" if resolved.get("required") else "")
    if verb == "env":
        return "  %2d. %-14s EnvOracleProbe %s %s" % (i + 1, verb, resolved.get("cmd"), json.dumps({k: v for k, v in resolved.items() if k not in ("cmd", "timeout")}, ensure_ascii=False))
    if verb == "capture":
        return "  %2d. %-14s label=%s role=%s：停帧轮询(state+env.state+各方trait_dump) 连续≥%sms不变 → 全量 battle.state/env state/result/lists/card/trait_dump/traitval/avail → raw+canonical" % (
            i + 1, verb, resolved.get("label"), resolved.get("role"), resolved.get("stable_ms", DEFAULT_STABLE_MS))
    if verb == "end_turn_wait":
        return "  %2d. %-14s battle.end_turn → 每 %sms 轮询 state 记录变化直到 player_turn 且 turn 增大%s" % (i + 1, verb, resolved.get("poll_ms", 1200), " → capture %s" % resolved.get("label") if resolved.get("label") else "")
    if verb == "sleep":
        return "  %2d. %-14s sleep %s ms" % (i + 1, verb, resolved.get("ms"))
    return "  %2d. %s %s" % (i + 1, verb, json.dumps(resolved, ensure_ascii=False))


def _dry_run(scenario, args, tag, repeat, out_base, plan_index=None, plan_total=None):
    steps = scenario.get("steps") or []
    # 静态变量模拟：add_unit n / add_hand
    vars_ = {"units_added": [], "hand_added": []}
    next_unit, next_hand = 1000, 5000
    lines = []
    ok_refs = True
    for i, st in enumerate(steps):
        try:
            lines.append(_describe_step(i, st, vars_))
        except Exception as e:
            ok_refs = False
            lines.append("  %2d. %-14s !! %s" % (i + 1, st.get("do"), e))
        # 更新模拟变量（描述用的是调用前的值）
        if st.get("do") == "add_unit":
            for _ in range(int(st.get("n", 1))):
                vars_["units_added"].append(next_unit)
                next_unit += 1
        if st.get("do") == "add_hand":
            for _ in (st.get("ids") or []):
                vars_["hand_added"].append(next_hand)
                next_hand += 1
    # 再跑一遍 resolve 校验（_describe 不会更新 vars，上面用错序；这里单独校验）
    vars_ = {"units_added": [], "hand_added": []}
    next_unit, next_hand = 1000, 5000
    for i, st in enumerate(steps):
        if st.get("do") == "add_unit":
            for _ in range(int(st.get("n", 1))):
                vars_["units_added"].append(next_unit)
                next_unit += 1
            continue
        if st.get("do") == "add_hand":
            for _ in (st.get("ids") or []):
                vars_["hand_added"].append(next_hand)
                next_hand += 1
            continue
        try:
            _resolve_refs({k: v for k, v in st.items() if k != "do"}, vars_, "step %d" % (i + 1))
        except RunAbort as e:
            ok_refs = False
            lines[i] += "  !! " + str(e)
    head = [
        "=== DRY-RUN（只打印，不启动任何进程、不建目录）%s ===" % (("[%d/%d]" % (plan_index, plan_total)) if plan_index else ""),
        "scenario : %s  [%s]" % (scenario.get("id"), scenario.get("question", "?")),
        "title    : %s" % scenario.get("title", ""),
        "exe      : %s" % args.exe,
        "bridge   : %s" % ("http://%s:%d/" % (args.host, args.port)),
        "env      : WF_ENV_ORACLE_DIR=<run_out_dir>  WF_AGENT_PORT=%d" % args.port,
        "out      : %s%s" % (out_base, (" (repeat=%d → <out>/%s_rNN/)" % (repeat, tag)) if repeat > 1 else " (repeat=1 → <out> 直接作为 run 目录)"),
        "timeout  : %ss / trial (总预算)" % args.timeout,
        "idle_stop: 默认 cleanup 会 taskkill 残留 Warpforge*.exe（--keep-existing 拒绝；--keep-open 保留本进程）",
        "steps    : %d" % len(steps),
    ]
    return "\n".join(head + lines + ["dry-run refs: %s" % ("OK" if ok_refs else "ERROR")]), ok_refs


def _prepare_out_dir(out_dir, force, log):
    os.makedirs(out_dir, exist_ok=True)
    dirty = [n for n in ("orig_cmd.jsonl", "orig_out.jsonl", "summary.json", "raw_events.jsonl") if os.path.exists(os.path.join(out_dir, n))]
    if dirty and not force:
        raise RunAbort("输出目录已有旧文件 %s：%s（换新目录，或 --force 把旧文件改名备份）" % (out_dir, dirty))
    if dirty and force:
        stamp = time.strftime("%Y%m%d_%H%M%S")
        for n in dirty:
            try:
                os.replace(os.path.join(out_dir, n), os.path.join(out_dir, n + ".bak_" + stamp))
            except Exception:
                pass
        sn = os.path.join(out_dir, "snapshots")
        if os.path.isdir(sn):
            try:
                os.replace(sn, sn + ".bak_" + stamp)
            except Exception:
                pass


def main(argv=None):
    ap = argparse.ArgumentParser(
        description="wf_oracle_run.py — 原版 L0a 受控出牌驱动：一键起原版→构场→出牌→停帧→canonical 快照（主对话实跑；支持 --dry-run 零副作用自检）",
        epilog="示例: python -I -X utf8 wf_oracle_run.py --scenario ../scenarios/r1_greatest_warboss.json --out ../runs/r1 --dry-run")
    ap.add_argument("--scenario", required=True, help="场景 JSON（或极简 TSV：do/label/role/op/args_json/wait_ms 列）")
    ap.add_argument("--out", default=None, help="输出目录（单次试次=run 目录；repeat>1 时为其下 <tag>_rNN/ 子目录）")
    ap.add_argument("--timeout", type=float, default=None, help="单次试次总预算秒（默认场景 defaults.timeout_s 或 %d）" % DEFAULT_TIMEOUT_S)
    ap.add_argument("--repeat", type=int, default=None, help="重复次数（新进程/次；默认场景 defaults.repeat 或 1）")
    ap.add_argument("--tag", default=None, help="本次 tag（默认场景 id）")
    ap.add_argument("--dry-run", action="store_true", help="只打印将执行的步骤/参数，不启动进程、不建目录")
    ap.add_argument("--force", action="store_true", help="允许复用非空输出目录（旧文件改名 .bak_时间）")
    ap.add_argument("--resume", action="store_true", help="repeat 时跳过 summary.status=completed 的已有子目录")
    ap.add_argument("--exe", default=DEFAULT_EXE)
    ap.add_argument("--host", default=DEFAULT_HOST)
    ap.add_argument("--port", type=int, default=DEFAULT_PORT)
    ap.add_argument("--keep-existing", action="store_true", help="不杀已有 Warpforge 进程；若已有则报错退出")
    ap.add_argument("--keep-open", action="store_true", help="结束不关原版（仅 repeat==1 有意义）")
    ap.add_argument("--quiet-dry", action="store_true", help=argparse.SUPPRESS)
    args = ap.parse_args(argv)

    try:
        scenario = load_scenario(args.scenario)
    except Exception as e:
        print("scenario load error:", e, file=sys.stderr)
        return 2
    d = scenario.get("defaults") or {}
    repeat = args.repeat if args.repeat is not None else int(d.get("repeat", 1))
    if repeat < 1:
        print("--repeat must >=1", file=sys.stderr)
        return 2
    tag = args.tag or scenario.get("id")
    if args.timeout is None:
        args.timeout = float(d.get("timeout_s", DEFAULT_TIMEOUT_S))

    if args.dry_run:
        out_base = args.out or ("<OUT>/" + tag if repeat > 1 else "<OUT>")
        text, ok = _dry_run(scenario, args, tag, repeat, out_base)
        print(text)
        if repeat > 1:
            print("  (以上步骤对 %d 个新进程试次重复，每次输出 <out>/%s_rNN/)" % (repeat, tag))
        return 0 if ok else 2

    if not args.out:
        print("--out is required unless --dry-run", file=sys.stderr)
        return 2
    if repeat > 1 and args.keep_open:
        args.keep_open = False

    def log(*a):
        print(time.strftime("%H:%M:%S"), *a, flush=True)

    results = []
    overall_rc = 0
    for i in range(1, repeat + 1):
        if repeat > 1:
            run_out = os.path.join(args.out, "%s_r%02d" % (tag, i))
        else:
            run_out = args.out
        if args.resume and os.path.exists(os.path.join(run_out, "summary.json")):
            try:
                sm = json.load(open(os.path.join(run_out, "summary.json"), "r", encoding="utf-8"))
                if sm.get("status") == "completed":
                    log("[%d/%d] skip existing completed %s" % (i, repeat, run_out))
                    results.append({"index": i, "out": run_out, "status": "completed", "skipped": True})
                    continue
            except Exception:
                pass
        try:
            _prepare_out_dir(run_out, args.force, log)
        except RunAbort as e:
            print("out dir error:", e, file=sys.stderr)
            return 2
        args.repeat_index = i if repeat > 1 else None
        r = Runner(scenario, run_out, tag, args)
        rc, sm = r.run()
        results.append({"index": i, "out": run_out, "status": sm.get("status"), "error": sm.get("error"),
                        "baseline": sm.get("baseline"), "final": sm.get("final"), "warnings": len(sm.get("warnings") or [])})
        overall_rc = overall_rc or rc

    if repeat > 1:
        agg = {"schema": "wf-oracle-repeat/1", "scenario": scenario.get("id"), "question": scenario.get("question"),
               "tag": tag, "repeat": repeat, "finished_at": now_iso(), "runs": results}
        _write_json(os.path.join(args.out, "_repeat_summary.json"), agg)
    log("DONE rc=%d runs=%d %s" % (overall_rc, len(results), [(x["index"], x["status"]) for x in results]))
    return overall_rc


if __name__ == "__main__":
    sys.exit(main())
