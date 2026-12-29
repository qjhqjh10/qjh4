#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""wf_pair_diff_selftest.py — wf_pair_diff.py 的纯 Python 自测（会话462）。

运行：python -I -X utf8 D:/4/Unity/工具/wf_pair_diff_selftest.py
不启动游戏/Unity/产品服务器；HTTP 用例只连本进程内 127.0.0.1 临时端口的 mock（按两端源码协议返回合成数据）。
每个用例真实 spawn 一次 wf_pair_diff.py 子进程；只写系统临时目录，结束自动清理。
"""
from __future__ import annotations

import hashlib
import json
import os
import shutil
import socket
import subprocess
import sys
import tempfile
import threading
import time
import traceback
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
TOOL = os.path.join(HERE, "wf_pair_diff.py")
import wf_pair_diff as wf  # noqa: E402  （只读导入；不产生 __pycache__）
import wf_d4_agent as agent  # noqa: E402  （只读导入 fmt_tree_node；不连网）


# ════════════════════════════════════════════════════════════════════════
# 基础
# ════════════════════════════════════════════════════════════════════════
class Fail(AssertionError):
    pass


def expect(cond, msg):
    if not cond:
        raise Fail(msg)


def h(s):
    return hashlib.sha256(s).hexdigest()


def sha_file(path):
    with open(path, "rb") as f:
        return h(f.read())


def jwrite(path, obj, indent=1):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(obj, f, ensure_ascii=False, indent=indent)


def jread(path):
    with open(path, "r", encoding="utf-8") as f:
        return json.load(f)


def run_cli(*args, timeout=90, env=None):
    p = subprocess.run([sys.executable, "-I", "-X", "utf8", TOOL] + [str(a) for a in args],
                       stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=timeout, env=env)
    return p.returncode, p.stdout.decode("utf-8", "replace"), p.stderr.decode("utf-8", "replace")


def free_closed_port():
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.bind(("127.0.0.1", 0))
    p = s.getsockname()[1]
    s.close()
    return p


_ID = [0]


def onode(path, active=True, **kw):
    """原版 AgentBridgeProbe.UiTree 节点形状。"""
    _ID[0] += 1
    segs = [s for s in path.split("/") if s != ""]
    d = {"id": "oid%04d" % _ID[0], "path": path, "name": segs[-1] if segs else "", "depth": max(0, len(segs) - 1), "active": active}
    d.update(kw)
    return d


def rnode(path, active=True, **kw):
    """D4 WfReplicaAgent.Node 形状（最小：c 至少含 RectTransform；其余键按用例加）。"""
    segs = [s for s in path.split("/") if s != ""]
    d = {"name": segs[-1] if segs else "", "path": path, "active": active, "c": ["RectTransform"]}
    d.update(kw)
    return d


def write_pair(root, name, onodes, rnodes, oracle_over=None, replica_over=None):
    d = os.path.join(root, name)
    os.makedirs(d, exist_ok=True)
    o = {"ok": True, "scene": "MainMenu", "nodes": onodes, "truncated": False}
    r = {"ok": True, "nodes": rnodes, "count": len(rnodes)}
    if oracle_over:
        o.update(oracle_over)
    if replica_over:
        r.update(replica_over)
    op, rp = os.path.join(d, "oracle_raw.json"), os.path.join(d, "replica_raw.json")
    jwrite(op, o)
    jwrite(rp, r)
    return op, rp, d


def diff_fixture(root, name, onodes, rnodes, extra=(), oracle_over=None, replica_over=None):
    op, rp, d = write_pair(root, name, onodes, rnodes, oracle_over, replica_over)
    out = os.path.join(d, "out")
    os.makedirs(out, exist_ok=True)
    md, js = os.path.join(out, "report.md"), os.path.join(out, "report.json")
    rc, so, se = run_cli("diff", "--oracle-raw", op, "--replica-raw", rp, "--md", md, "--json", js, *extra)
    rep = None
    if os.path.isfile(js):
        rep = jread(js)
    return {"rc": rc, "stdout": so, "stderr": se, "report": rep, "md": open(md, encoding="utf-8").read() if os.path.isfile(md) else None,
            "md_path": md, "json_path": js, "dir": d, "oracle_raw": op, "replica_raw": rp}


def node_by_key(rep, key):
    for n in rep["nodes"]:
        if n["key"] == key:
            return n
    raise Fail("aligned node key not found: %r (have %r)" % (key, [n["key"] for n in rep["nodes"]]))


def fields_with_status(rep, status):
    out = []
    for n in rep["nodes"]:
        for f, e in n["fields"].items():
            if e["status"] == status:
                out.append((n["key"], f, e))
    return out


# ════════════════════════════════════════════════════════════════════════
# Mock HTTP：严格按两端源码的真实 op / 参数名响应
# ════════════════════════════════════════════════════════════════════════
class MockProbe:
    def __init__(self, kind):
        self.kind = kind
        self.nodes = []
        self.truncated = False
        self.scene = "MainMenu"
        self.mode = "normal"          # normal | bad_json | ok_false
        self.requests = []
        self.last_body = None
        self.delay = 0.0              # >0：模拟主线程卡住/迟到响应（测客户端超时分类）
        self.pid = 41001 if kind == "oracle" else 52002
        me = self

        class Handler(BaseHTTPRequestHandler):
            def log_message(self, *a):
                pass

            def _send(self, body):
                me.last_body = body
                try:
                    self.send_response(200)
                    self.send_header("Content-Type", "application/json; charset=utf-8")
                    self.send_header("Content-Length", str(len(body)))
                    self.send_header("Connection", "close")
                    self.end_headers()
                    self.wfile.write(body)
                except Exception:
                    pass

            def do_POST(self):
                try:
                    n = int(self.headers.get("Content-Length", "0") or 0)
                    raw = self.rfile.read(n)
                    try:
                        req = json.loads(raw.decode("utf-8"))
                    except Exception:
                        req = {}
                    op = req.get("op", "")
                    args = req.get("args") or {}
                    me.requests.append({"op": op, "args": args})
                    if me.delay:
                        time.sleep(me.delay)
                    if me.mode == "bad_json":
                        self._send(b'{"ok": true, "nodes": [ this is not json')
                        return
                    reply = me.dispatch(op, args)
                    self._send(json.dumps(reply, ensure_ascii=False).encode("utf-8"))
                except Exception as e:  # mock 自身出错也要让客户端看到坏响应
                    try:
                        self._send(("MOCKERR %r" % (e,)).encode("utf-8"))
                    except Exception:
                        pass

        self.httpd = ThreadingHTTPServer(("127.0.0.1", 0), Handler)
        self.httpd.daemon_threads = True
        self.port = self.httpd.server_address[1]
        self.thread = threading.Thread(target=self.httpd.serve_forever, kwargs={"poll_interval": 0.02}, daemon=True)
        self.thread.start()

    def __enter__(self):
        return self

    def __exit__(self, *exc):
        self.close()
        return False

    def close(self):
        try:
            self.httpd.shutdown()
            self.httpd.server_close()
            self.thread.join(timeout=3)
        except Exception:
            pass

    def dispatch(self, op, args):
        if self.mode == "ok_false":
            return {"ok": False, "error": "mock_down"}
        if self.kind == "oracle":
            if op == "sys.ping":
                return {"ok": True, "pid": self.pid, "port": self.port, "scene": self.scene, "fps": 59.8}
            if op == "ui.tree":
                allowed = {"max_depth", "max_nodes", "clickable_only"}
                if set(args.keys()) - allowed or not isinstance(args.get("max_depth"), int) or not isinstance(args.get("max_nodes"), int):
                    return {"ok": False, "error": "bad_args_for_oracle_ui.tree"}
                if args.get("clickable_only") is not False:
                    return {"ok": False, "error": "bad_clickable_only"}
                return {"ok": True, "scene": self.scene, "nodes": self.nodes, "truncated": bool(self.truncated)}
            return {"ok": False, "error": "unknown_op:" + op}
        # D4 WfReplicaAgent
        if op == "ping":
            return {"ok": True, "pid": self.pid, "port": self.port, "scene": self.scene, "fps": 60.0,
                    "frame": 1234, "uptime": 56.78, "recording": False, "samples": 0}
        if op == "ui.tree":
            allowed = {"filter", "activeOnly", "max", "depth"}
            if set(args.keys()) - allowed:
                return {"ok": False, "error": "bad_args_for_replica_ui.tree (expects camelCase activeOnly/max/depth)"}
            if args.get("activeOnly") is not False or not isinstance(args.get("max"), int) or not isinstance(args.get("depth"), int):
                return {"ok": False, "error": "bad_args_values_for_replica_ui.tree"}
            return {"ok": True, "nodes": self.nodes, "count": len(self.nodes)}
        return {"ok": False, "error": "unknown_op:" + op}


# ════════════════════════════════════════════════════════════════════════
# 离线用例（合成 raw，按源码形状）
# ════════════════════════════════════════════════════════════════════════
def t01_equal_same_values(tmp):
    on = [onode("Canvas"), onode("Canvas/Title", text="设置")]
    rn = [rnode("Canvas"), rnode("Canvas/Title", text="设置")]
    x = diff_fixture(tmp, "t01", on, rn)
    rep = x["report"]
    expect(x["rc"] == 0, "rc=%s stderr=%s" % (x["rc"], x["stderr"]))
    expect(rep["verdict"] == "EQUAL" and rep["exit_code"] == 0, "verdict=%s" % rep["verdict"])
    expect(rep["counts"]["equal"] == 3 and rep["counts"]["diff"] == 0, "counts=%r" % rep["counts"])
    expect(rep["counts"]["unavailable"] == 0 and rep["counts"]["missing_oracle"] == 0 and rep["counts"]["missing_replica"] == 0, "counts=%r" % rep["counts"])
    n = node_by_key(rep, "Canvas/Title")
    expect(n["fields"]["text"] == {"status": "equal", "oracle": "设置", "replica": "设置", "delta": None, "tolerance": None, "reason": ""}, "text entry=%r" % n["fields"]["text"])
    expect(n["fields"]["active"]["status"] == "equal" and n["fields"]["active"]["oracle"] is True and n["fields"]["active"]["replica"] is True, "active entry=%r" % n["fields"]["active"])
    expect("**verdict：`EQUAL`**" in x["md"], "md missing verdict")
    expect("不代表实机观感" in x["md"], "md missing disclaimer")
    return "equal=3 verdict=EQUAL rc=0"


def t02_text_diff_exact(tmp):
    on = [onode("Canvas"), onode("Canvas/Title", text="设置")]
    rn = [rnode("Canvas"), rnode("Canvas/Title", text="设定")]
    x = diff_fixture(tmp, "t02", on, rn)
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    expect(len(rep["diffs"]) == 1, "diffs=%r" % rep["diffs"])
    d = rep["diffs"][0]
    expect(d["field"] == "text" and d["oracle"] == "设置" and d["replica"] == "设定", "diff=%r" % d)
    expect(d["status"] == "diff" and d["delta"] is None and d["tolerance"] is None, "diff numeric fields=%r" % d)
    expect("文本逐字不等" in d["reason"] and "第 1 个字符" in d["reason"], "reason=%r" % d["reason"])
    expect(rep["counts"]["by_field"]["text"]["diff"] == 1 and rep["counts"]["equal"] == 2, "counts=%r" % rep["counts"])
    expect("设置" in x["md"] and "设定" in x["md"], "md should show both values")
    return "text diff detected, rc=1"


def t03_text_trim_option(tmp):
    on = [onode("Canvas"), onode("Canvas/Title", text=" 设置 ")]
    rn = [rnode("Canvas"), rnode("Canvas/Title", text="设置")]
    a = diff_fixture(tmp, "t03a", on, rn)
    expect(a["rc"] == 1 and a["report"]["diffs"][0]["field"] == "text", "default should be exact/no-trim diff")
    b = diff_fixture(tmp, "t03b", on, rn, extra=["--trim"])
    expect(b["rc"] == 0 and b["report"]["verdict"] == "EQUAL", "with --trim should equal: %s %r" % (b["rc"], b["report"]["diffs"]))
    e = node_by_key(b["report"], "Canvas/Title")["fields"]["text"]
    expect(e["status"] == "equal" and e["trim_applied"] is True and e["oracle"] == "设置", "trim entry=%r" % e)
    return "default diff; --trim equal (recorded trim_applied)"


def t04_visibility_active_diff(tmp):
    on = [onode("Canvas"), onode("Canvas/Hidden", active=True, text="X")]
    rn = [rnode("Canvas"), rnode("Canvas/Hidden", active=False, text="X")]
    x = diff_fixture(tmp, "t04", on, rn)
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    expect(len(rep["diffs"]) == 1, "diffs=%r" % rep["diffs"])
    d = rep["diffs"][0]
    expect(d["field"] == "active" and d["oracle"] is True and d["replica"] is False and d["status"] == "diff", "active diff=%r" % d)
    expect(d["delta"] is None and d["tolerance"] is None and "activeInHierarchy" in d["reason"], "reason=%r" % d["reason"])
    return "active true vs false -> DIFF"


def t05_active_only_selection(tmp):
    on = [onode("Canvas"), onode("Canvas/Hidden", active=False, text="隐藏")]
    rn = [rnode("Canvas"), rnode("Canvas/Hidden", active=False, text="隐藏")]
    a = diff_fixture(tmp, "t05a", on, rn)
    expect(a["rc"] == 0 and a["report"]["selection"]["selected_oracle_nodes"] == 2 and a["report"]["counts"]["equal"] == 3, "default should include inactive: %r" % a["report"]["counts"])
    b = diff_fixture(tmp, "t05b", on, rn, extra=["--active-only"])
    rep = b["report"]
    expect(b["rc"] == 0 and rep["verdict"] == "EQUAL", "active-only rc=%s verdict=%s" % (b["rc"], rep["verdict"]))
    expect(rep["selection"]["active_only"] is True and rep["selection"]["selected_oracle_nodes"] == 1 and rep["selection"]["selected_replica_nodes"] == 1, "selection=%r" % rep["selection"])
    expect(rep["counts"]["nodes"]["aligned"] == 1 and rep["counts"]["equal"] == 1 and rep["counts"]["missing_oracle"] == 0 and rep["counts"]["missing_replica"] == 0, "counts=%r" % rep["counts"])
    return "inactive nodes included by default; --active-only drops both sides symmetrically"


def t06_missing_nodes_both_sides(tmp):
    on = [onode("Canvas"), onode("Canvas/OnlyOracle", text="原版独有")]
    rn = [rnode("Canvas"), rnode("Canvas/OnlyReplica")]
    x = diff_fixture(tmp, "t06", on, rn)
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    expect([m["key"] for m in rep["missing_replica"]] == ["Canvas/OnlyOracle"], "missing_replica=%r" % rep["missing_replica"])
    expect([m["key"] for m in rep["missing_oracle"]] == ["Canvas/OnlyReplica"], "missing_oracle=%r" % rep["missing_oracle"])
    expect(rep["missing_replica"][0]["oracle_path"] == "Canvas/OnlyOracle" and rep["missing_replica"][0]["text"] == "原版独有", "oracle-only rec=%r" % rep["missing_replica"][0])
    expect(rep["missing_oracle"][0]["replica_path"] == "Canvas/OnlyReplica", "replica-only rec=%r" % rep["missing_oracle"][0])
    c = rep["counts"]
    expect(c["missing_replica"] == 1 and c["missing_oracle"] == 1 and c["nodes"]["missing_replica"] == 1 and c["nodes"]["missing_oracle"] == 1, "counts=%r" % c)
    expect(c["nodes"]["aligned"] == 1 and c["equal"] == 1 and c["diff"] == 0, "root only aligned: %r" % c)
    expect("仅原版有" in x["md"] and "仅复刻有" in x["md"], "md sections missing")
    return "missing_replica=1 missing_oracle=1, not mis-paired"


def t07_rect_representation_unavailable_not_diff(tmp):
    on = [onode("Canvas"), onode("Canvas/Panel", rect=[100, 200, 300, 60])]
    rn = [rnode("Canvas"), rnode("Canvas/Panel", rect=[300, 60], ap=[0, 0], sd=[300, 60], ls=[1, 1, 1])]
    x = diff_fixture(tmp, "t07", on, rn)
    rep = x["report"]
    expect(x["rc"] == 3 and rep["verdict"] == "PARTIAL", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    expect(rep["counts"]["diff"] == 0 and len(rep["diffs"]) == 0, "must not be diff: %r" % rep["diffs"])
    expect(rep["counts"]["unavailable"] == 1 and rep["counts"]["by_field"]["rect"]["unavailable"] == 1, "counts=%r" % rep["counts"])
    expect(rep["counts"]["equal"] == 2, "equal=%r" % rep["counts"])
    e = node_by_key(rep, "Canvas/Panel")["fields"]["rect"]
    expect(e["status"] == "unavailable" and e["oracle"] == [100, 200, 300, 60] and e["replica"] is None, "rect entry=%r" % e)
    expect(e["delta"] is None and e["tolerance"] is None and "representation" in e["reason"] and "屏幕像素" in e["reason"], "reason=%r" % e["reason"])
    expect(e.get("replica_local_units", {}).get("size_wh") == [300, 60] and e["replica_local_units"].get("anchoredPosition") == [0, 0], "local units not recorded: %r" % e.get("replica_local_units"))
    expect("## 9. 不可比摘要" in x["md"] and "representation" in x["md"], "md unavailable summary missing")
    return "screen px vs local units -> unavailable (not diff), PARTIAL rc=3"


def t08_clone_normalization_simple(tmp):
    on = [onode("Canvas"), onode("Canvas/Item (Clone)", text="A")]
    rn = [rnode("Canvas"), rnode("Canvas/Item", text="A")]
    x = diff_fixture(tmp, "t08", on, rn)
    rep = x["report"]
    expect(x["rc"] == 0 and rep["verdict"] == "EQUAL", "rc=%s verdict=%s diffs=%r" % (x["rc"], rep["verdict"], rep.get("diffs")))
    expect(rep["alignment"]["rules_matched"]["path_normalized"] == 1, "rules=%r" % rep["alignment"]["rules_matched"])
    expect(rep["alignment"]["normalization"]["clone_stripped_nodes"]["oracle"] == 1 and rep["alignment"]["normalization"]["clone_stripped_nodes"]["replica"] == 0, "clone count=%r" % rep["alignment"]["normalization"])
    n = node_by_key(rep, "Canvas/Item")
    expect(n["align_rule"] == "path_normalized" and n["clone_stripped"] == {"oracle": True, "replica": False}, "node=%r" % {k: n[k] for k in ("key", "align_rule", "clone_stripped")})
    expect(n["fields"]["text"]["status"] == "equal" and n["fields"]["text"]["oracle"] == "A", "text=%r" % n["fields"]["text"])
    return "(Clone) stripped -> aligned Canvas/Item, EQUAL"


def t09_clone_collision_keeps_pairing(tmp):
    on = [onode("Canvas"), onode("Canvas/Item", text="T"), onode("Canvas/Item (Clone)", text="C")]
    rn = [rnode("Canvas"), rnode("Canvas/Item", text="T"), rnode("Canvas/Item (Clone)", text="C")]
    x = diff_fixture(tmp, "t09", on, rn)
    rep = x["report"]
    expect(x["rc"] == 0 and rep["verdict"] == "EQUAL", "rc=%s verdict=%s diffs=%r missing=%r/%r" % (x["rc"], rep["verdict"], rep.get("diffs"), rep.get("missing_oracle"), rep.get("missing_replica")))
    expect(rep["counts"]["nodes"]["aligned"] == 3 and len(rep["nodes"]) == 3, "aligned=%r" % rep["counts"]["nodes"])
    expect(rep["alignment"]["rules_matched"]["path_exact"] == 3, "rules=%r" % rep["alignment"]["rules_matched"])
    plain, clone = node_by_key(rep, "Canvas/Item"), node_by_key(rep, "Canvas/Item (Clone)")
    expect(plain["replica_path"] == "Canvas/Item" and plain["fields"]["text"]["oracle"] == "T" and plain["fields"]["text"]["replica"] == "T", "plain cross-paired? %r" % plain["fields"]["text"])
    expect(clone["replica_path"] == "Canvas/Item (Clone)" and clone["fields"]["text"]["oracle"] == "C" and clone["fields"]["text"]["replica"] == "C", "clone cross-paired? %r" % clone["fields"]["text"])
    expect(rep["counts"]["ambiguous"] == 0, "no ambiguity expected after L2 refinement")
    return "plain<->plain, clone<->clone (no cross pairing), EQUAL"


def t10_clone_collision_asymmetric(tmp):
    on = [onode("Canvas"), onode("Canvas/Item", text="T"), onode("Canvas/Item (Clone)", text="C")]
    rn = [rnode("Canvas"), rnode("Canvas/Item", text="T")]
    x = diff_fixture(tmp, "t10", on, rn)
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    expect(len(rep["diffs"]) == 0, "plain should still equal T: diffs=%r" % rep["diffs"])
    expect([m["key"] for m in rep["missing_replica"]] == ["Canvas/Item (Clone)"], "clone should be missing_replica: %r" % rep["missing_replica"])
    expect(rep["missing_replica"][0]["text"] == "C", "oracle clone info=%r" % rep["missing_replica"][0])
    return "oracle template+clone vs replica plain only -> clone stays missing_replica (no order guessing)"


def t11_duplicate_raw_paths_ambiguous(tmp):
    on = [onode("Canvas"), onode("Canvas/Dup", text="A"), onode("Canvas/Dup", text="B")]
    rn = [rnode("Canvas"), rnode("Canvas/Dup", text="A")]
    x = diff_fixture(tmp, "t11", on, rn)
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    expect(len(rep["ambiguous_oracle"]) == 2 and all(a["ambiguous_key"] == "Canvas/Dup" and a["group_size"] == 2 for a in rep["ambiguous_oracle"]), "ambiguous_oracle=%r" % rep["ambiguous_oracle"])
    expect(rep["counts"]["ambiguous"] == 2 and rep["counts"]["nodes"]["aligned"] == 1, "counts=%r" % rep["counts"])
    expect([m["key"] for m in rep["missing_oracle"]] == ["Canvas/Dup"], "replica Dup cannot pair with ambiguous oracle: %r" % rep["missing_oracle"])
    expect(len(rep["missing_replica"]) == 0 and len(rep["diffs"]) == 0, "no guessed pairing allowed")
    return "two identical oracle paths -> ambiguous (not paired to replica's one node)"


def t12_whitespace_normalization(tmp):
    on = [onode("Canvas"), onode("Canvas/Item  A", text="x")]
    rn = [rnode("Canvas"), rnode("Canvas/Item A", text="x")]
    x = diff_fixture(tmp, "t12", on, rn)
    rep = x["report"]
    expect(x["rc"] == 0 and rep["verdict"] == "EQUAL", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    expect(rep["alignment"]["rules_matched"]["path_normalized"] == 1 and rep["counts"]["equal"] == 3, "rules=%r counts=%r" % (rep["alignment"]["rules_matched"], rep["counts"]))
    return "collapsed whitespace in segment -> EQUAL"


def t13_spec_ignore_field_recorded(tmp):
    on = [onode("Canvas"), onode("Canvas/Panel/Icon", sprite="icon_a")]
    rn = [rnode("Canvas"), rnode("Canvas/Panel/Icon", gr={"en": True, "color": "0.5,0.5,0.5,1", "sprite": "icon_b", "mat": "UI/Icon"},
                                cr={"a": 0.75, "ia": 1, "color": "1,1,1,1"}, cg={"a": 1})]
    plain = diff_fixture(tmp, "t13_plain", on, rn)
    expect(plain["rc"] == 1 and plain["report"]["verdict"] == "DIFF", "without spec should be DIFF")
    ds = fields_with_status(plain["report"], "diff")
    expect(len(ds) == 1 and ds[0][1] == "sprite" and ds[0][2]["oracle"] == "icon_a" and ds[0][2]["replica"] == "icon_b", "expected sprite diff only: %r" % ds)
    expect(plain["report"]["counts"]["by_field"]["textColor"]["unavailable"] >= 1 and plain["report"]["counts"]["by_field"]["alpha"]["unavailable"] >= 1, "replica color/alpha should be unavailable on oracle")
    spec = {"description": "selftest ignore", "ignore": [{"id": "known-sprite", "path": "Canvas/Panel/Icon", "field": "sprite", "reason": "placeholder vs final icon (known implementation diff)"}]}
    sp = os.path.join(tmp, "t13.spec.json")
    jwrite(sp, spec)
    x = diff_fixture(tmp, "t13_spec", on, rn, extra=["--spec", sp])
    rep = x["report"]
    expect(x["rc"] == 3 and rep["verdict"] == "PARTIAL", "after ignore: rc=%s verdict=%s diffs=%r" % (x["rc"], rep["verdict"], rep.get("diffs")))
    expect(rep["counts"]["diff"] == 0 and len(rep["diffs"]) == 0, "diff should be ignored")
    expect(rep["counts"]["ignored"] == 1 and rep["counts"]["by_field"]["sprite"]["ignored"] == 1, "counts=%r" % rep["counts"])
    e = node_by_key(rep, "Canvas/Panel/Icon")["fields"]["sprite"]
    expect(e["status"] == "ignored" and e["oracle"] == "icon_a" and e["replica"] == "icon_b", "ignored entry should retain both values: %r" % e)
    expect("ignored by known-sprite" in e["reason"] and "placeholder vs final icon" in e["reason"] and e.get("rule_id") == "known-sprite", "reason=%r" % e["reason"])
    r0 = rep["spec_applied"]["ignore_rules"][0]
    expect(r0["id"] == "known-sprite" and r0["hits_fields"] == 1 and r0["hits_nodes"] == 0 and r0["hits_by_field"] == {"sprite": 1}, "rule hits=%r" % r0)
    expect(rep["counts"]["unavailable"] >= 3, "other unavailable fields must remain (visible/color/alpha/material)")
    expect("known-sprite" in x["md"] and "placeholder vs final icon" in x["md"], "ignored rule must be visible in md")
    return "sprite diff -> ignored (rule+hits+values kept); PARTIAL rc=3"


def t14_spec_ignore_whole_node(tmp):
    on = [onode("Canvas"), onode("Canvas/Debug", text="dbg")]
    rn = [rnode("Canvas")]
    plain = diff_fixture(tmp, "t14_plain", on, rn)
    expect(plain["rc"] == 1 and len(plain["report"]["missing_replica"]) == 1, "without spec Debug is missing_replica")
    spec = {"ignore": [{"id": "dbg-node", "path": "Canvas/Debug", "reason": "debug-only node present in original tree only"}]}
    sp = os.path.join(tmp, "t14.spec.json")
    jwrite(sp, spec)
    x = diff_fixture(tmp, "t14_spec", on, rn, extra=["--spec", sp])
    rep = x["report"]
    expect(x["rc"] == 0 and rep["verdict"] == "EQUAL", "whole-node ignore -> rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    expect(len(rep["missing_replica"]) == 0 and len(rep["missing_oracle"]) == 0, "missing lists should be empty")
    expect(rep["counts"]["nodes"]["ignored"] == 1 and rep["counts"]["ignored"] == 1 and rep["counts"]["hard_mismatches"] == 0, "counts=%r" % rep["counts"])
    expect(len(rep["ignored_nodes"]) == 1 and rep["ignored_nodes"][0]["rule_id"] == "dbg-node" and rep["ignored_nodes"][0]["side"] == "oracle", "ignored_nodes=%r" % rep["ignored_nodes"])
    r0 = rep["spec_applied"]["ignore_rules"][0]
    expect(r0["hits_nodes"] == 1 and r0["fields"] == ["*"] and "debug-only" in r0["reason"], "rule=%r" % r0)
    expect("整节点 ignored" in x["md"] and "dbg-node" in x["md"], "md must list ignored node")
    return "missing node explicitly ignored -> recorded, EQUAL with ignored=1"


def t15_alias_cli_and_spec(tmp):
    on = [onode("Canvas"), onode("OldRoot/Panel", text="A")]
    rn = [rnode("Canvas"), rnode("NewRoot/Panel", text="A")]
    plain = diff_fixture(tmp, "t15_plain", on, rn)
    expect(plain["rc"] == 1 and len(plain["report"]["missing_replica"]) == 1 and len(plain["report"]["missing_oracle"]) == 1, "without alias both sides missing")
    a = diff_fixture(tmp, "t15_cli", on, rn, extra=["--alias", "OldRoot/Panel=NewRoot/Panel"])
    rep = a["report"]
    expect(a["rc"] == 0 and rep["verdict"] == "EQUAL", "cli alias rc=%s verdict=%s diffs=%r missing=%r" % (a["rc"], rep["verdict"], rep.get("diffs"), rep.get("missing_replica")))
    expect(rep["alignment"]["rules_matched"]["alias"] == 1, "rules=%r" % rep["alignment"]["rules_matched"])
    n = node_by_key(rep, "NewRoot/Panel")
    expect(n["align_rule"] == "alias" and n["alias_used"] is True and n["oracle_path"] == "OldRoot/Panel" and n["replica_path"] == "NewRoot/Panel", "node=%r" % {k: n[k] for k in ("key", "align_rule", "alias_used", "oracle_path", "replica_path")})
    expect(n["root"] == "NewRoot" and n["fields"]["text"]["status"] == "equal", "root/text=%r" % n["fields"].get("text"))
    al = rep["spec_applied"]["aliases"]
    expect(len(al) == 1 and al[0]["hits"] == 1 and al[0]["origin"] == "cli" and al[0]["source_key"] == "OldRoot/Panel" and al[0]["target"] == "NewRoot/Panel", "aliases=%r" % al)
    spec = {"alias": {"OldRoot/Panel": {"replica": "NewRoot/Panel", "reason": "D4 root renamed in replica layout"}}}
    sp = os.path.join(tmp, "t15.spec.json")
    jwrite(sp, spec)
    b = diff_fixture(tmp, "t15_spec", on, rn, extra=["--spec", sp])
    rep2 = b["report"]
    expect(b["rc"] == 0 and rep2["verdict"] == "EQUAL", "spec alias rc=%s verdict=%s" % (b["rc"], rep2["verdict"]))
    al2 = rep2["spec_applied"]["aliases"][0]
    expect(al2["origin"] == "spec" and al2["reason"] == "D4 root renamed in replica layout" and al2["hits"] == 1, "alias spec=%r" % al2)
    expect("D4 root renamed in replica layout" in b["md"], "alias reason should appear in md")
    # prefix alias: rewrite whole subtree root (longest prefix wins)
    on2 = [onode("Canvas"), onode("OldRoot/Panel", text="A"), onode("OldRoot/Panel/Title", text="标题")]
    rn2 = [rnode("Canvas"), rnode("NewRoot/Panel", text="A"), rnode("NewRoot/Panel/Title", text="标题")]
    c = diff_fixture(tmp, "t15_prefix", on2, rn2, extra=["--alias", "OldRoot/*=NewRoot/*"])
    rep3 = c["report"]
    expect(c["rc"] == 0 and rep3["verdict"] == "EQUAL", "prefix alias rc=%s verdict=%s missing=%r/%r" % (c["rc"], rep3["verdict"], rep3.get("missing_oracle"), rep3.get("missing_replica")))
    expect(rep3["alignment"]["rules_matched"]["alias"] == 2 and rep3["counts"]["equal"] == 5, "prefix rules=%r counts=%r" % (rep3["alignment"]["rules_matched"], rep3["counts"]))
    al3 = rep3["spec_applied"]["aliases"][0]
    expect(al3["kind"] == "prefix" and al3["source_key"] == "OldRoot" and al3["target"] == "NewRoot" and al3["hits"] == 2, "prefix alias rec=%r" % al3)
    expect(node_by_key(rep3, "NewRoot/Panel/Title")["fields"]["text"]["status"] == "equal" and node_by_key(rep3, "NewRoot/Panel/Title")["alias_used"] is True, "prefix descendant should align via rewritten key")
    return "exact alias (cli+spec) aligns OldRoot/Panel; prefix OldRoot/*=NewRoot/* rewrites subtree (2 hits), hits/reasons recorded"


def _tol_fixture(tmp, name, ofont, rfont, extra=()):
    on = [onode("Canvas"), onode("Canvas/T", fontSize=ofont)]
    rn = [rnode("Canvas"), rnode("Canvas/T", fontSize=rfont)]
    return diff_fixture(tmp, name, on, rn, extra=list(extra))


def t16_tolerance_default_small_float_diff(tmp):
    x = _tol_fixture(tmp, "t16", 12.0, 12.5)
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    e = node_by_key(rep, "Canvas/T")["fields"]["fontSize"]
    expect(e["status"] == "diff" and e["delta"] == 0.5 and e["tolerance"] == 0.05 and "超出容差" in e["reason"], "entry=%r" % e)
    expect(rep["spec_applied"]["tolerances"]["fontSize"] == 0.05, "default tol")
    return "12.0 vs 12.5 default tol 0.05 -> diff (delta=0.5)"


def t17_tolerance_boundary_equal(tmp):
    x = _tol_fixture(tmp, "t17", 12.0, 12.5, extra=["--tol-float", "0.5"])
    rep = x["report"]
    expect(x["rc"] == 0 and rep["verdict"] == "EQUAL", "rc=%s verdict=%s diffs=%r" % (x["rc"], rep["verdict"], rep.get("diffs")))
    e = node_by_key(rep, "Canvas/T")["fields"]["fontSize"]
    expect(e["status"] == "equal" and e["delta"] == 0.5 and e["tolerance"] == 0.5 and e["reason"] == "", "boundary entry=%r" % e)
    tols = rep["spec_applied"]["tolerances"]
    expect(tols["float"] == 0.5 and tols["fontSize"] == 0.5 and tols["alpha"] == 0.5 and tols["material"] == 0.5 and tols["color"] != 0.5, "effective tolerances=%r" % tols)
    return "--tol-float 0.5: |delta|=0.5 <= tol=0.5 -> equal (boundary inclusive)"


def t18_tolerance_just_over_and_spec_explicit(tmp):
    x = _tol_fixture(tmp, "t18a", 12.0, 12.5001, extra=["--tol-float", "0.5"])
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "just over should diff")
    e = node_by_key(rep, "Canvas/T")["fields"]["fontSize"]
    expect(e["status"] == "diff" and abs(e["delta"] - 0.5001) < 1e-9 and e["tolerance"] == 0.5, "entry=%r" % e)
    # spec 显式指定 fontSize 容差时，--tol-float 不覆盖该类别
    sp = os.path.join(tmp, "t18.spec.json")
    jwrite(sp, {"tolerances": {"fontSize": 0.00001, "float": 0.5}})
    y = _tol_fixture(tmp, "t18b", 12.0, 12.5, extra=["--spec", sp])
    ey = node_by_key(y["report"], "Canvas/T")["fields"]["fontSize"]
    expect(y["rc"] == 1 and ey["status"] == "diff" and ey["tolerance"] == 0.00001, "spec explicit fontSize should win: %r tols=%r" % (ey, y["report"]["spec_applied"]["tolerances"]))
    return "12.5001 vs 12.0 tol 0.5 -> diff; explicit spec fontSize tolerance not overridden"


def t19_integers_strict(tmp):
    x = _tol_fixture(tmp, "t19", 12, 13, extra=["--tol-float", "5"])
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "ints must be strict even with huge tol: rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    e = node_by_key(rep, "Canvas/T")["fields"]["fontSize"]
    expect(e["status"] == "diff" and e["delta"] == 1 and e["tolerance"] == 0.0 and "整数严格不等" in e["reason"], "entry=%r" % e)
    y = _tol_fixture(tmp, "t19b", 12, 12, extra=["--tol-float", "5"])
    ey = node_by_key(y["report"], "Canvas/T")["fields"]["fontSize"]
    expect(y["rc"] == 0 and ey["status"] == "equal" and ey["tolerance"] == 0.0 and ey["delta"] == 0, "equal ints=%r" % ey)
    return "int 12 vs 13 with --tol-float 5 -> strict diff tol=0.0"


# ════════════════════════════════════════════════════════════════════════
# HTTP / 退出码 / 端到端（mock 只连 127.0.0.1 临时端口）
# ════════════════════════════════════════════════════════════════════════
def t20_ping_both_ok_mock(tmp):
    with MockProbe("oracle") as o, MockProbe("replica") as r:
        rc, so, se = run_cli("ping", "--oracle-port", o.port, "--replica-port", r.port)
        expect(rc == 0, "rc=%s stdout=%s stderr=%s" % (rc, so, se))
        expect("[oracle ] REACHABLE ok=true pid=41001 port=%d scene=MainMenu fps=59.8" % o.port in so, "oracle line missing: %s" % so)
        expect("[replica] REACHABLE ok=true pid=52002 port=%d scene=MainMenu fps=60.0 frame=1234 uptime=56.78 recording=False samples=0" % r.port in so, "replica line missing: %s" % so)
        expect("verdict: BOTH_OK" in so and se == "", "tail=%r stderr=%r" % (so, se))
        expect(o.requests == [{"op": "sys.ping", "args": {}}], "oracle requests=%r" % o.requests)
        expect(r.requests == [{"op": "ping", "args": {}}], "replica requests=%r" % r.requests)
        rc2, so2, se2 = run_cli("ping", "--oracle-port", o.port, "--replica-port", r.port, "--json")
        data = json.loads(so2)
        expect(rc2 == 0 and data["schema"] == "wf-pair-diff/ping/1" and data["all_ok"] is True, "json rc=%s" % rc2)
        expect(data["sides"]["oracle"]["ok"] is True and data["sides"]["oracle"]["raw"]["pid"] == 41001 and data["sides"]["oracle"]["reachable"] is True, "oracle json=%r" % data["sides"]["oracle"])
        expect(data["sides"]["replica"]["fields"]["frame"] == 1234 and data["sides"]["replica"]["fields"]["samples"] == 0 and data["sides"]["replica"]["raw"]["recording"] is False, "replica json=%r" % data["sides"]["replica"]["fields"])
        return "sys.ping / ping per real protocol; raw pid/scene/fps/frame/uptime recorded; rc=0"


def t21_ping_one_unreachable_nonzero(tmp):
    closed = free_closed_port()
    with MockProbe("oracle") as o:
        rc, so, se = run_cli("ping", "--oracle-port", o.port, "--replica-port", closed, "--timeout", "3")
        expect(rc == 2, "expected rc=2 got %s stdout=%s stderr=%s" % (rc, so, se))
        expect("[oracle ] REACHABLE ok=true pid=41001" in so, "oracle should still report success: %s" % so)
        expect("[replica] UNREACHABLE port=%d op=ping" % closed in so, "replica unreachable line missing: %s" % so)
        expect("kind=unreachable" in so and "connection refused" in so, "clear reason missing: %s" % so)
        expect("verdict: ONE_OR_MORE_FAILED" in so and "BOTH_OK" not in so, "must not pretend success: %s" % so)
        expect(len(o.requests) == 1, "oracle still pinged once")
        return "one side closed -> rc=2, REACHABLE + UNREACHABLE + kind=unreachable"


def t22_ping_bad_json_reachable_but_failed(tmp):
    with MockProbe("oracle") as o, MockProbe("replica") as r:
        r.mode = "bad_json"
        rc, so, se = run_cli("ping", "--oracle-port", o.port, "--replica-port", r.port)
        expect(rc == 2, "bad JSON must be nonzero, got %s: %s" % (rc, so))
        expect("[oracle ] REACHABLE ok=true" in so, "oracle ok line: %s" % so)
        expect("[replica] REACHABLE_BUT_FAILED" in so and "kind=bad_json" in so, "bad_json classification missing: %s" % so)
        expect("verdict: ONE_OR_MORE_FAILED" in so, "verdict=%s" % so)
        rc2, so2, _ = run_cli("ping", "--oracle-port", o.port, "--replica-port", r.port, "--json")
        data = json.loads(so2)
        expect(rc2 == 2 and data["sides"]["replica"]["reachable"] is True and data["sides"]["replica"]["ok"] is False and data["sides"]["replica"]["error"]["kind"] == "bad_json", "json error=%r" % data["sides"]["replica"])
        return "HTTP 200 + malformed JSON -> REACHABLE_BUT_FAILED kind=bad_json rc=2"


def t23_ping_both_unreachable_nonzero(tmp):
    p1, p2 = free_closed_port(), free_closed_port()
    rc, so, se = run_cli("ping", "--oracle-port", p1, "--replica-port", p2, "--timeout", "10")
    expect(rc == 2, "rc=%s" % rc)
    expect(("[oracle ] UNREACHABLE" in so) and ("[replica] UNREACHABLE" in so), "both should be unreachable: %s" % so)
    expect(so.count("kind=unreachable") == 2 and "verdict: ONE_OR_MORE_FAILED" in so, "details: %s" % so)
    return "both closed -> rc=2, two UNREACHABLE"


def t24_offline_bad_raw_json_nonzero(tmp):
    op, rp, d = write_pair(tmp, "t24", [onode("Canvas")], [rnode("Canvas")])
    with open(rp, "w", encoding="utf-8") as f:
        f.write('{"ok": true, "nodes": [ broken')
    js = os.path.join(d, "out.json")
    rc, so, se = run_cli("diff", "--oracle-raw", op, "--replica-raw", rp, "--json", js)
    expect(rc == 2, "bad raw JSON must exit 2, got %s stdout=%s stderr=%s" % (rc, so, se))
    expect("bad_json" in se and "replica raw file" in se and "not valid JSON" in se, "stderr=%r" % se)
    expect(("Traceback" not in se) and not os.path.exists(js), "no traceback, no report written")
    # 结构合法但 ok!=true / 缺 nodes 也必须是错误而非空树 EQUAL
    with open(rp, "w", encoding="utf-8") as f:
        json.dump({"ok": False, "error": "boom"}, f)
    rc2, so2, se2 = run_cli("diff", "--oracle-raw", op, "--replica-raw", rp, "--json", js)
    expect(rc2 == 2 and "ok is not true" in se2 and not os.path.exists(js), "ok=false raw: rc=%s stderr=%r" % (rc2, se2))
    return "corrupt raw -> rc=2 clear bad_json; ok=false raw -> rc=2 (no fake EQUAL)"


def t25_offline_flag_and_raw_pair_usage(tmp):
    js = os.path.join(tmp, "t25.json")
    rc, so, se = run_cli("diff", "--offline", "--json", js)
    expect(rc == 2 and "--offline needs --dir DIR or both --oracle-raw" in se, "rc=%s stderr=%r" % (rc, se))
    op, rp, d = write_pair(tmp, "t25", [onode("Canvas")], [rnode("Canvas")])
    rc2, so2, se2 = run_cli("diff", "--oracle-raw", op, "--json", js)
    expect(rc2 == 2 and "--oracle-raw and --replica-raw must be given together" in se2, "rc=%s stderr=%r" % (rc2, se2))
    rc3, so3, se3 = run_cli("diff", "--dir", os.path.join(tmp, "no_such_dir"), "--json", js)
    expect(rc3 == 2 and "not a directory" in se3, "rc=%s stderr=%r" % (rc3, se3))
    expect(not os.path.exists(js), "no report on usage errors")
    return "usage errors -> rc=2, no network attempted"


def _big_trees():
    on = [
        {"id": "a1", "path": "Canvas", "name": "Canvas", "depth": 0, "active": True},
        {"id": "a2", "path": "Canvas/Panel", "name": "Panel", "depth": 1, "active": True},
        {"id": "a3", "path": "Canvas/Panel/Title", "name": "Title", "depth": 2, "active": True, "text": "开包奖励"},
        {"id": "a4", "path": "Canvas/Panel/Btn", "name": "Btn", "depth": 2, "active": True, "kind": "UI.Button", "interactable": True, "text": "打开", "sprite": "btn_ok", "rect": [100, 200, 300, 60]},
        {"id": "a5", "path": "Canvas/Panel/Row (Clone)", "name": "Row (Clone)", "depth": 2, "active": True, "text": "行1"},
        {"id": "a6", "path": "Canvas/Panel/Deep", "name": "Deep", "depth": 3, "active": False, "text": "隐藏"},
        {"id": "a7", "path": "Root/A/B/C/D/E/F/Leaf", "name": "Leaf", "depth": 10, "active": True, "text": "深层"},
    ]
    rn = [
        {"name": "Canvas", "path": "Canvas", "active": True, "c": ["RectTransform", "Canvas"]},
        {"name": "Panel", "path": "Canvas/Panel", "active": True, "c": ["RectTransform"]},
        {"name": "Title", "path": "Canvas/Panel/Title", "active": True, "text": "开包奖励", "c": ["RectTransform", "TextMeshProUGUI"],
         "gr": {"en": True, "color": "1,1,1,1", "mat": "TMP Material"}, "cr": {"a": 1, "ia": 1, "color": "1,1,1,1"}},
        {"name": "Btn", "path": "Canvas/Panel/Btn", "active": True, "text": "打开", "c": ["RectTransform", "Button"],
         "gr": {"en": True, "color": "0.2,0.3,0.4,1", "sprite": "btn_ok", "mat": "UI"},
         "cr": {"a": 0.9, "ia": 1, "color": "0.2,0.3,0.4,1"}, "cg": {"a": 0.9},
         "rect": [300, 60], "ap": [0, 0], "sd": [300, 60], "ls": [1, 1, 1]},
        {"name": "Row", "path": "Canvas/Panel/Row", "active": True, "text": "行1"},
        {"name": "Deep", "path": "Canvas/Panel/Deep", "active": False, "text": "隐藏"},
        {"name": "Leaf", "path": "SceneRoot/Root/A/B/C/D/E/F/Leaf", "active": True, "text": "深层"},
    ]
    return on, rn


def t26_pull_and_diff_roundtrip(tmp):
    on, rn = _big_trees()
    with MockProbe("oracle") as o, MockProbe("replica") as r:
        o.nodes, r.nodes = on, rn
        out = os.path.join(tmp, "pull_dir")
        rc, so, se = run_cli("pull", "--out", out, "--oracle-port", o.port, "--replica-port", r.port)
        expect(rc == 0, "pull rc=%s stdout=%s stderr=%s" % (rc, so, se))
        op, rp, mp = (os.path.join(out, x) for x in ("oracle_raw.json", "replica_raw.json", "meta.json"))
        expect(all(os.path.isfile(p) for p in (op, rp, mp)), "pull outputs missing: %s" % os.listdir(out))
        meta = jread(mp)
        expect(meta["schema"] == "wf-pair-diff/meta/1" and meta["ok"] is True, "meta=%r" % {k: meta.get(k) for k in ("schema", "ok")})
        expect(meta["params"]["max_nodes"] == 20000 and meta["params"]["max_depth"] == 24 and meta["params"]["active_only"] is False and meta["params"]["filter"] == "", "params=%r" % meta["params"])
        so_m, sr_m = meta["sides"]["oracle"], meta["sides"]["replica"]
        expect(so_m["ok"] is True and so_m["pid"] == 41001 and so_m["scene"] == "MainMenu" and so_m["node_count"] == 7 and so_m["raw_count"] is None and so_m["truncated"] is False, "oracle meta=%r" % so_m)
        expect(sr_m["ok"] is True and sr_m["pid"] == 52002 and sr_m["scene"] == "MainMenu" and sr_m["node_count"] == 7 and sr_m["raw_count"] == 7 and sr_m["truncated"] is False, "replica meta=%r" % sr_m)
        expect(so_m["sha256"] == sha_file(op) and sr_m["sha256"] == sha_file(rp), "meta sha256 must match raw files")
        expect(so_m["bytes"] == os.path.getsize(op) and sr_m["bytes"] == os.path.getsize(rp), "meta bytes")
        expect(jread(op) == {"ok": True, "scene": "MainMenu", "nodes": on, "truncated": False}, "oracle raw file should be the exact response object (original UiTree reply has no count field)")
        rep_raw = jread(rp)
        expect(rep_raw["ok"] is True and rep_raw["nodes"] == rn and rep_raw["count"] == 7, "replica raw file")
        expect(o.requests == [{"op": "sys.ping", "args": {}}, {"op": "ui.tree", "args": {"max_depth": 24, "max_nodes": 20000, "clickable_only": False}}], "oracle protocol requests=%r" % o.requests)
        expect(r.requests == [{"op": "ping", "args": {}}, {"op": "ui.tree", "args": {"filter": "", "activeOnly": False, "max": 20000, "depth": 24}}], "replica protocol requests=%r" % r.requests)
        expect("ok pid=41001 scene=MainMenu" in so and "nodes=7" in so, "pull stdout=%s" % so)

        # ---- offline diff --dir (inherits meta) ----
        md, js = os.path.join(tmp, "dir_report.md"), os.path.join(tmp, "dir_report.json")
        rc, so, se = run_cli("diff", "--dir", out, "--md", md, "--json", js)
        expect(rc == 3, "diff --dir rc=%s stdout=%s stderr=%s" % (rc, so, se))
        rep = jread(js)
        expect(rep["mode"] == "offline_dir" and rep["verdict"] == "PARTIAL" and rep["exit_code"] == 3, "verdict=%s mode=%s" % (rep["verdict"], rep["mode"]))
        c = rep["counts"]
        expect(c["diff"] == 0 and c["equal"] == 12 and c["missing_oracle"] == 0 and c["missing_replica"] == 0 and c["ignored"] == 0 and c["ambiguous"] == 0, "counts=%r" % {k: c[k] for k in ("equal", "diff", "missing_oracle", "missing_replica", "unavailable", "ignored", "ambiguous")})
        expect(c["unavailable"] > 0, "representation-limited fields should be unavailable")
        expect(len(rep["diffs"]) == 0 and rep["missing_oracle"] == [] and rep["missing_replica"] == [] and rep["ambiguous_oracle"] == [] and rep["ambiguous_replica"] == [], "no hard mismatches expected")
        nn = c["nodes"]
        expect(nn["aligned"] == 7 and nn["missing_oracle"] == 0 and nn["missing_replica"] == 0 and nn["ambiguous_oracle"] == 0 and nn["ambiguous_replica"] == 0, "nodes=%r" % nn)
        rm = rep["alignment"]["rules_matched"]
        expect(rm == {"path_exact": 5, "path_separator_normalized": 0, "path_normalized": 1, "alias": 0, "tail8_suffix": 1}, "rules=%r" % rm)
        row = node_by_key(rep, "Canvas/Panel/Row")
        expect(row["align_rule"] == "path_normalized" and row["clone_stripped"] == {"oracle": True, "replica": False} and row["oracle_path"] == "Canvas/Panel/Row (Clone)", "row=%r" % {k: row[k] for k in ("align_rule", "clone_stripped", "oracle_path")})
        leaf = node_by_key(rep, "SceneRoot/Root/A/B/C/D/E/F/Leaf")
        expect(leaf["align_rule"] == "tail8_suffix" and leaf["oracle_path"] == "Root/A/B/C/D/E/F/Leaf" and leaf["replica_path"] == "SceneRoot/Root/A/B/C/D/E/F/Leaf" and leaf["oracle_effective_key"] == "Root/A/B/C/D/E/F/Leaf", "leaf=%r" % {k: leaf[k] for k in ("align_rule", "oracle_path", "replica_path", "oracle_effective_key")})
        expect(leaf["fields"]["text"]["status"] == "equal" and leaf["fields"]["text"]["oracle"] == "深层", "tail-paired leaf text should compare")
        btn = node_by_key(rep, "Canvas/Panel/Btn")
        expect(btn["fields"]["sprite"] == {"status": "equal", "oracle": "btn_ok", "replica": "btn_ok", "delta": None, "tolerance": None, "reason": ""}, "btn sprite=%r" % btn["fields"]["sprite"])
        expect(btn["fields"]["active"]["status"] == "equal" and btn["fields"]["text"]["status"] == "unavailable" and "representation" in btn["fields"]["text"]["reason"], "btn text(aggregate oracle)=%r" % btn["fields"]["text"])
        expect(btn["fields"]["interactable"]["status"] == "unavailable" and btn["fields"]["rect"]["status"] == "unavailable" and btn["fields"]["rect"]["oracle"] == [100, 200, 300, 60], "btn interactable/rect=%r / %r" % (btn["fields"]["interactable"], btn["fields"]["rect"]))
        expect(btn["fields"]["textColor"]["status"] == "unavailable" and btn["fields"]["textColor"]["replica"] == [0.2, 0.3, 0.4, 1.0], "btn color=%r" % btn["fields"]["textColor"])
        expect(btn["fields"]["alpha"]["status"] == "unavailable" and btn["fields"]["alpha"]["replica"] == 0.9, "btn alpha=%r" % btn["fields"]["alpha"])
        expect(btn["fields"]["material"]["status"] == "unavailable" and btn["fields"]["material"]["replica"] == {"name": "UI"}, "btn material=%r" % btn["fields"]["material"])
        title = node_by_key(rep, "Canvas/Panel/Title")
        expect(title["fields"]["text"]["status"] == "equal" and title["fields"]["text"]["oracle"] == "开包奖励" and title["fields"]["visible"]["status"] == "unavailable", "title fields=%r" % title["fields"])
        deep = node_by_key(rep, "Canvas/Panel/Deep")
        expect(deep["fields"]["active"]["status"] == "equal" and deep["fields"]["active"]["oracle"] is False and deep["fields"]["text"]["status"] == "equal", "inactive node should be compared: %r" % deep["fields"])
        # sources from meta
        expect(rep["sources"]["oracle"]["scene"] == "MainMenu" and rep["sources"]["oracle"]["pid"] == 41001 and rep["sources"]["oracle"]["sha256"] == so_m["sha256"], "offline oracle source=%r" % {k: rep["sources"]["oracle"].get(k) for k in ("scene", "pid", "sha256")})
        expect(rep["sources"]["replica"]["scene"] == "MainMenu" and rep["sources"]["replica"]["pid"] == 52002 and rep["sources"]["replica"]["sha256"] == sr_m["sha256"], "offline replica source")
        expect(rep["sources"]["oracle"]["tree_args"] == {"max_depth": 24, "max_nodes": 20000, "clickable_only": False}, "offline tree_args")
        mdt = open(md, encoding="utf-8").read()
        expect("**verdict：`PARTIAL`**" in mdt and "（无硬差异字段）" in mdt and "tail8" in mdt and "field_support" not in mdt, "md content check")
        expect("Canvas/Panel/Btn" in mdt and "不可比摘要" in mdt, "md should show observed evidence")
        expect("verdict=PARTIAL" in so and "unavailable=" in so, "summary stdout=%s" % so)

        # ---- live diff (no raw args) against same mock ----
        lmd, ljs = os.path.join(tmp, "live_report.md"), os.path.join(tmp, "live_report.json")
        rc, so, se = run_cli("diff", "--oracle-port", o.port, "--replica-port", r.port, "--md", lmd, "--json", ljs)
        expect(rc == 3, "live diff rc=%s stdout=%s stderr=%s" % (rc, so, se))
        lrep = jread(ljs)
        expect(lrep["mode"] == "live" and lrep["verdict"] == "PARTIAL", "live verdict=%s mode=%s" % (lrep["verdict"], lrep["mode"]))
        lc = lrep["counts"]
        expect(lc["equal"] == 12 and lc["diff"] == 0 and lc["unavailable"] == c["unavailable"] and lc["nodes"]["aligned"] == 7, "live counts=%r" % {k: lc[k] for k in ("equal", "diff", "unavailable")})
        expect(lrep["sources"]["oracle"]["pid"] == 41001 and lrep["sources"]["oracle"]["scene"] == "MainMenu" and lrep["sources"]["oracle"]["sha256"] == so_m["sha256"], "live oracle source=%r" % {k: lrep["sources"]["oracle"].get(k) for k in ("pid", "scene", "sha256")})
        expect(lrep["sources"]["replica"]["pid"] == 52002 and lrep["sources"]["replica"]["scene"] == "MainMenu" and lrep["sources"]["replica"]["sha256"] == sr_m["sha256"], "live replica source")
        expect(lrep["sources"]["oracle"]["tree_args"] == {"max_depth": 24, "max_nodes": 20000, "clickable_only": False} and lrep["sources"]["replica"]["tree_args"] == {"filter": "", "activeOnly": False, "max": 20000, "depth": 24}, "live tree args")
        expect(o.requests[-1] == {"op": "ui.tree", "args": {"max_depth": 24, "max_nodes": 20000, "clickable_only": False}} and r.requests[-1] == {"op": "ui.tree", "args": {"filter": "", "activeOnly": False, "max": 20000, "depth": 24}}, "live requests")
        expect(os.path.isfile(lmd) and "PARTIAL" in open(lmd, encoding="utf-8").read(), "live md written")
        return "pull raw/meta + offline --dir + live diff: aligned=7 equal=12 diff=0 tail8=1 clone=1, PARTIAL(rc=3); real arg names verified"


def t27_selection_filter_targets_active(tmp):
    on, rn = _big_trees()
    op, rp, d = write_pair(tmp, "t27", on, rn)
    out = os.path.join(d, "out")
    os.makedirs(out)

    def go(tag, extra):
        js = os.path.join(out, tag + ".json")
        rc, so, se = run_cli("diff", "--oracle-raw", op, "--replica-raw", rp, "--json", js, *extra)
        return rc, jread(js), so, se

    rc, rep, so, se = go("filter", ["--filter", "Btn"])
    expect(rc == 3 and rep["verdict"] == "PARTIAL", "filter rc=%s so=%s se=%s" % (rc, so, se))
    expect(rep["selection"]["filter"] == "Btn" and rep["selection"]["selected_oracle_nodes"] == 1 and rep["selection"]["selected_replica_nodes"] == 1, "selection=%r" % rep["selection"])
    expect([n["key"] for n in rep["nodes"]] == ["Canvas/Panel/Btn"], "filtered nodes=%r" % [n["key"] for n in rep["nodes"]])
    expect(rep["counts"]["equal"] == 2 and rep["counts"]["diff"] == 0 and rep["counts"]["missing_oracle"] == 0 and rep["counts"]["missing_replica"] == 0, "filter counts=%r" % rep["counts"])
    rc, rep, so, se = go("targets", ["--targets", "Title,Leaf"])
    expect(rc == 3 and rep["selection"]["targets"] == ["Title", "Leaf"], "targets rc=%s sel=%r" % (rc, rep["selection"]))
    expect(sorted(n["key"] for n in rep["nodes"]) == ["Canvas/Panel/Title", "SceneRoot/Root/A/B/C/D/E/F/Leaf"], "target nodes=%r" % [n["key"] for n in rep["nodes"]])
    expect(rep["selection"]["selected_oracle_nodes"] == 2 and rep["selection"]["selected_replica_nodes"] == 2 and rep["counts"]["equal"] == 4 and rep["counts"]["diff"] == 0, "target counts=%r" % rep["counts"])
    expect(rep["counts"]["missing_oracle"] == 0 and rep["counts"]["missing_replica"] == 0, "targets should still align both")
    rc, rep, so, se = go("active", ["--active-only"])
    expect(rc == 3 and rep["selection"]["active_only"] is True, "active rc=%s" % rc)
    expect(rep["selection"]["selected_oracle_nodes"] == 6 and rep["selection"]["selected_replica_nodes"] == 6, "active selection=%r" % rep["selection"])
    expect(rep["counts"]["nodes"]["aligned"] == 6 and rep["counts"]["equal"] == 10 and rep["counts"]["diff"] == 0 and rep["counts"]["missing_oracle"] == 0 and rep["counts"]["missing_replica"] == 0, "active counts=%r" % rep["counts"])
    rc, rep, so, se = go("empty", ["--filter", "NoSuchNode_xyz"])
    expect(rc == 3 and rep["verdict"] == "UNRESOLVED" and rep["counts"]["equal"] == 0 and rep["selection"]["selected_oracle_nodes"] == 0, "empty selection must be UNRESOLVED rc=3: rc=%s verdict=%s" % (rc, rep["verdict"]))
    return "filter=1 node; targets=2 nodes; --active-only=6/7 sym; empty selection -> UNRESOLVED rc=3"


def t28_pull_flags_and_meta_inheritance(tmp):
    on, rn = _big_trees()
    with MockProbe("oracle") as o, MockProbe("replica") as r:
        o.nodes, r.nodes = on, rn
        out = os.path.join(tmp, "pull_sel")
        rc, so, se = run_cli("pull", "--out", out, "--oracle-port", o.port, "--replica-port", r.port,
                             "--max-nodes", "1234", "--max-depth", "20", "--active-only", "--filter", "Btn")
        expect(rc == 0, "pull rc=%s so=%s se=%s" % (rc, so, se))
        meta = jread(os.path.join(out, "meta.json"))
        expect(meta["params"]["max_nodes"] == 1234 and meta["params"]["max_depth"] == 20 and meta["params"]["active_only"] is True and meta["params"]["filter"] == "Btn", "meta params=%r" % meta["params"])
        expect(o.requests == [{"op": "sys.ping", "args": {}}, {"op": "ui.tree", "args": {"max_depth": 20, "max_nodes": 1234, "clickable_only": False}}], "oracle args=%r" % o.requests)
        expect(r.requests == [{"op": "ping", "args": {}}, {"op": "ui.tree", "args": {"filter": "", "activeOnly": False, "max": 1234, "depth": 20}}], "replica args=%r" % r.requests)
        expect(meta["sides"]["oracle"]["node_count"] == 7 and meta["sides"]["replica"]["node_count"] == 7, "raw must stay full/unfiltered: %r/%r" % (meta["sides"]["oracle"]["node_count"], meta["sides"]["replica"]["node_count"]))
        expect(meta["sides"]["oracle"]["tree_args"]["max_depth"] == 20 and meta["sides"]["replica"]["tree_args"]["max"] == 1234, "tree_args recorded")
        js = os.path.join(tmp, "pull_sel_report.json")
        rc2, so2, se2 = run_cli("diff", "--dir", out, "--json", js)
        rep = jread(js)
        expect(rc2 == 3 and rep["verdict"] == "PARTIAL", "diff rc=%s so=%s se=%s" % (rc2, so2, se2))
        sel = rep["selection"]
        expect(sel["filter"] == "Btn" and sel["active_only"] is True and sel["selected_oracle_nodes"] == 1 and sel["selected_replica_nodes"] == 1 and sel["total_oracle_nodes"] == 7, "inherited selection=%r" % sel)
        expect(rep["counts"]["equal"] == 2 and rep["counts"]["diff"] == 0 and rep["counts"]["missing_oracle"] == 0 and rep["counts"]["missing_replica"] == 0 and rep["counts"]["nodes"]["aligned"] == 1, "inherited counts=%r" % rep["counts"])
        expect(rep["sources"]["oracle"]["tree_args"]["max_depth"] == 20 and rep["sources"]["replica"]["tree_args"]["depth"] == 20, "sources tree_args inherited from meta")
        # CLI --include-inactive overrides inherited active-only (filter Btn is active anyway; only check flag)
        js2 = os.path.join(tmp, "pull_sel_report2.json")
        rc3, so3, se3 = run_cli("diff", "--dir", out, "--include-inactive", "--json", js2)
        rep2 = jread(js2)
        expect(rep2["selection"]["active_only"] is False and rep2["selection"]["filter"] == "Btn" and rc3 == 3, "override active_only=%r rc=%s" % (rep2["selection"], rc3))
        return "pull flags -> exact wire args (snake vs camel); raw stays full; diff --dir inherits filter/active_only; override works"


# ════════════════════════════════════════════════════════════════════════
# 会话462 第二阶段：D4 新原生字段（新 raw 形状）与工具直接比较
# ════════════════════════════════════════════════════════════════════════
def _new_d4_tmp_title(path="Canvas/Panel/Title", text="标题", **over):
    """按 WfReplicaAgent.Node 会话462 新输出形状造的 TMP_UGUI 节点（gr+cr+font+screenRect+raycast/alpha）。kw='' 对应真实探针 string.Join 空。"""
    d = {"name": path.split("/")[-1], "path": path, "active": True, "c": ["RectTransform", "CanvasRenderer", "TextMeshProUGUI"], "text": text,
         "rect": [200, 40], "ap": [0, 0], "sd": [200, 40], "ls": [1, 1, 1], "screenRect": [500.0, 100.0, 200.0, 40.0],
         "gr": {"en": True, "enabled": True, "color": "1,0.9,0.8,1", "alpha": 1.0, "raycastTarget": False,
                "mat": "LiberationSans SDF Material (Instance)", "matBase": "LiberationSans SDF Material", "shader": "TextMeshPro/Distance Field", "queue": 3000, "kw": ""},
         "cr": {"a": 1.0, "ia": 1.0, "effectiveAlpha": 1.0, "color": "1,0.9,0.8,1"},
         "alpha": 1.0, "raycastTarget": False, "raycastSource": "Graphic", "hittable": False,
         "font": {"backend": "TMP_UGUI", "component": "TextMeshProUGUI", "enabled": True, "fontAsset": "LiberationSans SDF",
                  "fontSize": 28.0, "fontSizeMin": 24.0, "fontSizeMax": 32.0, "enableAutoSizing": False, "color": "1,0.9,0.8,1",
                  "alignment": "Center", "alignmentInt": 514, "fontStyle": "Normal", "fontStyleInt": 0}}
    for k, v in over.items():
        d[k] = v
    return d


def _new_d4_windowbutton(path="Canvas/Panel/Btn", active=True, eff=True, raw=True, hit=True, reason="ok"):
    return {"name": path.split("/")[-1], "path": path, "active": active, "c": ["RectTransform", "WindowButton"],
            "rect": [300, 60], "ap": [0, 0], "sd": [300, 60], "ls": [1, 1, 1], "screenRect": [100.2, 199.9, 300.1, 60.0],
            "interactable": eff,
            "interactableInfo": {"kind": "WindowButton", "rawInteractable": raw, "activeEnabled": active, "softDisabled": False, "absorbOnly": False,
                                 "hasHitQuad": True, "windowBlocked": False, "windowState": "Open", "inputBlocked": False, "inputEnabled": True,
                                 "hitCandidate": hit, "effective": eff, "reason": reason},
            "raycastTarget": hit, "raycastSource": "WindowButton.ImageQuad", "hittable": hit}


def t29_new_replica_fields_against_legacy_oracle(tmp):
    # 原版 raw 形状=当前真实 AgentBridgeProbe.UiTree（只有旧键）；复刻 raw 形状=会话462 第二阶段 WfReplicaAgent.Node 新键。
    on = [onode("Canvas"),
          onode("Canvas/Panel/Btn", kind="UI.Button", interactable=True, text="打开", sprite="btn_ok", rect=[100, 200, 300, 60]),
          onode("Canvas/Panel/Title", text="标题", rect=[500, 100, 200, 40])]
    rn = [rnode("Canvas", c=["RectTransform", "Canvas"]), _new_d4_windowbutton(), _new_d4_tmp_title()]
    x = diff_fixture(tmp, "t29", on, rn)
    rep = x["report"]
    expect(x["rc"] == 3 and rep["verdict"] == "PARTIAL", "rc=%s verdict=%s diffs=%r" % (x["rc"], rep["verdict"], rep.get("diffs")))
    expect(len(rep["diffs"]) == 0 and rep["counts"]["diff"] == 0, "新字段对原版缺项不得制造 diff: %r" % rep.get("diffs"))
    expect(rep["counts"]["missing_oracle"] == 0 and rep["counts"]["missing_replica"] == 0 and rep["counts"]["nodes"]["aligned"] == 3, "nodes=%r" % rep["counts"])
    expect(rep["counts"]["equal"] == 7, "equal expected7 got %r" % rep["counts"]["equal"])
    btn = node_by_key(rep, "Canvas/Panel/Btn")["fields"]
    expect(btn["active"]["status"] == "equal", "btn active=%r" % btn["active"])
    expect(btn["interactable"]["status"] == "equal" and btn["interactable"]["oracle"] is True and btn["interactable"]["replica"] is True, "btn interactable=%r" % btn["interactable"])
    expect(btn["rect"]["status"] == "equal" and abs(btn["rect"]["delta"] - 0.2) < 1e-9 and btn["rect"]["tolerance"] == 0.5, "btn rect screenRect vs rect=%r" % btn["rect"])
    expect(btn["text"]["status"] == "unavailable" and "representation" in btn["text"]["reason"], "btn text aggregate must stay unavailable: %r" % btn["text"])
    expect(btn["sprite"]["status"] == "unavailable" and btn["sprite"]["oracle"] == "btn_ok" and btn["sprite"]["replica"] is None, "btn sprite oracle-only -> unavailable: %r" % btn["sprite"])
    expect(btn["raycastTarget"]["status"] == "unavailable" and btn["raycastTarget"]["oracle"] is None and btn["raycastTarget"]["replica"] is True and "WindowButton" in btn["raycastTarget"]["reason"], "btn raycast=%r" % btn["raycastTarget"])
    expect("hittable" not in btn and "fontSize" not in btn and "visible" not in btn and "alpha" not in btn, "WindowButton hit node has no gr/cr/font -> those fields skip: %r" % list(btn.keys()))
    title = node_by_key(rep, "Canvas/Panel/Title")["fields"]
    for f in ("active", "text", "rect"):
        expect(title[f]["status"] == "equal", "title %s should equal: %r" % (f, title[f]))
    expect(title["rect"]["oracle"] == [500, 100, 200, 40] and title["rect"]["replica"] == [500.0, 100.0, 200.0, 40.0], "title rect=%r" % title["rect"])
    for f in ("visible", "fontSize", "fontSizeMin", "fontSizeMax", "fontStyle", "fontAlignment", "textColor", "alpha", "raycastTarget", "material"):
        expect(title[f]["status"] == "unavailable", "title %s should be unavailable vs legacy oracle: %r" % (f, title[f]))
    expect(title["fontSize"]["oracle"] is None and title["fontSize"]["replica"] == 28.0 and "ui.tmp" in title["fontSize"]["reason"], "fontSize entry=%r" % title["fontSize"])
    expect(title["fontSizeMin"]["replica"] == 24.0 and title["fontSizeMax"]["replica"] == 32.0, "min/max=%r/%r" % (title["fontSizeMin"], title["fontSizeMax"]))
    expect(title["fontStyle"]["replica"] == "Normal" and title["fontAlignment"]["replica"] == "Center", "style/alignment=%r/%r" % (title["fontStyle"], title["fontAlignment"]))
    expect(title["textColor"]["replica"] == [1.0, 0.9, 0.8, 1.0] and title["textColor"]["oracle"] is None and "font.color" in title["textColor"]["reason"], "textColor entry=%r" % title["textColor"])
    expect(title["alpha"]["status"] == "unavailable" and title["alpha"]["replica"] == 1.0 and title["alpha"]["oracle"] is None, "alpha entry=%r" % title["alpha"])
    expect(title["visible"]["replica"] is True and title["raycastTarget"]["replica"] is False, "visible/raycast=%r/%r" % (title["visible"], title["raycastTarget"]))
    mat = title["material"]["replica"]
    expect(mat == {"name": "LiberationSans SDF Material", "shader": "TextMeshPro/Distance Field", "renderQueue": 3000, "keywords": []}, "canonical D4 material=%r" % mat)
    expect("binary" not in title and "hittable" not in title, "hittable is informational not a diff field")
    expect("fontSize" in json.loads(json.dumps(rep, ensure_ascii=False))["counts"]["by_field"], "by_field must include new font categories")
    return "new D4 raw vs legacy oracle: diff=0, interactable+sprite+rect(equal) hit, font/color/alpha/material/raycast unavailable; PARTIAL rc=3"


def t30_new_fields_both_sides_compare(tmp):
    # 合成「两端都有新字段」的对称 raw（原版侧为可选增量形状，当前真实探针尚未发）→ 工具必须直接比。
    on = [onode("Canvas"),
          onode("Canvas/Panel/Title", text="标题", visible=True, rect=[500, 100, 200, 40], alpha=1.0, raycastTarget=False, blocksRaycasts=True,
                material={"name": "LiberationSans SDF Material (Instance)", "shader": "TextMeshPro/Distance Field", "renderQueue": 3000,
                          "keywords": [], "props": {"_FaceDilate": 0.0}},
                font={"backend": "TMP_UGUI", "fontAsset": "LiberationSans SDF", "fontSize": 28.0, "fontSizeMin": 24.0, "fontSizeMax": 32.0,
                      "enableAutoSizing": False, "color": [1.0, 0.9, 0.8, 1.0], "alignment": "Center", "fontStyle": "Bold, Italic"})]
    rt = _new_d4_tmp_title()
    rt["screenRect"] = [500.2, 100.1, 200.0, 39.9]
    rt["cg"] = {"a": 1.0, "enabled": True, "interactable": True, "blocksRaycasts": True, "ignoreParentGroups": False}
    rt["font"].update({"fontSize": 28.04, "fontStyle": "Bold, Italic", "fontStyleInt": 3})
    rn = [rnode("Canvas", c=["RectTransform", "Canvas"]), rt]
    x = diff_fixture(tmp, "t30", on, rn)
    rep = x["report"]
    expect(x["rc"] == 0 and rep["verdict"] == "EQUAL", "rc=%s verdict=%s diffs=%r warnings=%r" % (x["rc"], rep["verdict"], rep.get("diffs"), rep.get("warnings")))
    c = rep["counts"]
    expect(c["equal"] == 15 and c["diff"] == 0 and c["unavailable"] == 0 and c["missing_oracle"] == 0 and c["missing_replica"] == 0, "counts=%r" % {k: c[k] for k in ("equal", "diff", "unavailable", "missing_oracle", "missing_replica")})
    f = node_by_key(rep, "Canvas/Panel/Title")["fields"]
    expect(sorted(f.keys()) == sorted(["active", "visible", "text", "fontSize", "fontSizeMin", "fontSizeMax", "fontStyle", "fontAlignment", "textColor", "alpha", "raycastTarget", "blocksRaycasts", "rect", "material"]), "evaluated fields=%r" % sorted(f.keys()))
    e = f["fontSize"]
    expect(e["status"] == "equal" and abs(e["delta"] - 0.04) < 1e-9 and e["tolerance"] == 0.05 and e["oracle"] == 28.0 and e["replica"] == 28.04, "fontSize boundary-within=%r" % e)
    expect(f["fontSizeMin"]["status"] == "equal" and f["fontSizeMax"]["status"] == "equal", "min/max equal: %r/%r" % (f["fontSizeMin"], f["fontSizeMax"]))
    expect(f["fontStyle"]["status"] == "equal" and f["fontStyle"]["oracle"] == "Bold, Italic" and f["fontStyle"]["replica"] == "Bold, Italic", "style canonical=%r" % f["fontStyle"])
    expect(f["fontAlignment"]["status"] == "equal" and f["fontAlignment"]["oracle"] == "Center", "alignment=%r" % f["fontAlignment"])
    tc = f["textColor"]
    expect(tc["status"] == "equal" and tc["oracle"] == [1.0, 0.9, 0.8, 1.0] and tc["replica"] == [1.0, 0.9, 0.8, 1.0] and tc["tolerance"] == wf.DEFAULT_TOLERANCES["color"], "font color=%r" % tc)
    expect(f["alpha"]["status"] == "equal" and f["alpha"]["oracle"] == 1.0 and f["alpha"]["replica"] == 1.0, "alpha=%r" % f["alpha"])
    expect(f["visible"]["status"] == "equal" and f["raycastTarget"]["status"] == "equal" and f["raycastTarget"]["oracle"] is False, "visible/raycast=%r/%r" % (f["visible"], f["raycastTarget"]))
    expect(f["blocksRaycasts"]["status"] == "equal" and f["blocksRaycasts"]["oracle"] is True and f["blocksRaycasts"]["replica"] is True, "blocks=%r" % f["blocksRaycasts"])
    rc = f["rect"]
    expect(rc["status"] == "equal" and abs(rc["delta"] - 0.2) < 1e-9 and rc["tolerance"] == 0.5, "screenRect tolerance=%r" % rc)
    m = f["material"]
    expect(m["status"] == "equal" and m["delta"] == 0.0 and m["tolerance"] == wf.DEFAULT_TOLERANCES["material"], "material equal=%r" % m)
    expect(m["compared_keys"] == ["name", "shader", "renderQueue", "keywords"] and m["one_sided_keys"] == {"oracle": ["props"], "replica": []}, "material compared/one-sided=%r" % m)
    expect(m["replica"] == {"name": "LiberationSans SDF Material", "shader": "TextMeshPro/Distance Field", "renderQueue": 3000, "keywords": []}, "material replica canonical=%r" % m["replica"])
    expect("TMP_UGUI" in x["md"] or "fontSize" in x["md"], "md matrix should list new fields")
    # 旧 raw 无节点 alpha 时：cr.a × cr.ia 合成有效 alpha（与未来新探针 node alpha 同口径）
    on2 = [onode("Canvas"), onode("Canvas/Panel/Fade", alpha=0.45)]
    rn2 = [rnode("Canvas"), {"name": "Fade", "path": "Canvas/Panel/Fade", "active": True, "c": ["RectTransform", "Image", "CanvasRenderer"], "cr": {"a": 0.9, "ia": 0.5, "color": "1,1,1,0.9"}}]
    y = diff_fixture(tmp, "t30_fade", on2, rn2)
    ey = node_by_key(y["report"], "Canvas/Panel/Fade")["fields"]["alpha"]
    expect(y["rc"] == 0 and ey["status"] == "equal" and abs(ey["delta"]) < 1e-9 and ey["replica"] == 0.45, "derived effective alpha=%r rc=%s" % (ey, y["rc"]))
    # 材质关键参数袋 props：只在两端同名参数上比；单侧多出的探针白名单参数不判 diff
    on3 = [onode("Canvas"), onode("Canvas/Panel/M", material={"name": "M (Instance)", "props": {"_FaceDilate": 0.0, "_OnlyOracle": 1.0}})]
    rn3 = [rnode("Canvas"), {"name": "M", "path": "Canvas/Panel/M", "active": True, "c": ["RectTransform", "MeshRenderer"],
                               "mr": {"mat": "M", "matBase": "M", "shader": "Shader/M", "queue": 3000,
                                      "inst": {"name": "M (Instance)", "baseName": "M", "shader": "Shader/M", "queue": 3000, "kw": "", "props": {"_FaceDilate": 0.0001, "_OnlyD4": 2}}}}]
    z = diff_fixture(tmp, "t30_matprops", on3, rn3)
    zm = node_by_key(z["report"], "Canvas/Panel/M")["fields"]["material"]
    expect(zm["status"] == "equal" and abs(zm["delta"] - 0.0001) < 1e-12 and zm["tolerance"] == 0.0005, "material props intersection=%r" % zm)
    expect(zm["compared_keys"] == ["name", "props"] and zm["props_compared_keys"] == ["_FaceDilate"], "material compared=%r" % zm)
    expect(zm["one_sided_keys"] == {"oracle": [], "replica": ["shader", "renderQueue", "keywords"]} and zm["props_one_sided_keys"] == {"oracle": ["_OnlyOracle"], "replica": ["_OnlyD4"]}, "material one-sided=%r" % zm)
    expect(zm["oracle"] == {"name": "M", "props": {"_FaceDilate": 0.0, "_OnlyOracle": 1.0}} and zm["replica"]["name"] == "M" and zm["replica"]["props"]["_FaceDilate"] == 0.0001, "material canonical values=%r/%r" % (zm["oracle"], zm["replica"]))
    expect(z["rc"] == 0 and z["report"]["verdict"] == "EQUAL" and z["report"]["counts"]["equal"] == 3, "matprops rc=%s verdict=%s counts=%r" % (z["rc"], z["report"]["verdict"], z["report"]["counts"]))
    return "both-sides new fields: equal=15 (Canvas active + 14 Title fields) diff=0 EQUAL rc=0 (fontSize within tol, font color, style/alignment, alpha, raycast, blocks, material normalized, screenRect tol); cr.a*cr.ia fallback=0.45; props intersect only common params"


def t31_new_fields_mismatches_detected(tmp):
    on = [onode("Canvas"),
          onode("Canvas/Panel/Title", text="标题", visible=True, rect=[500, 100, 200, 40], alpha=1.0, raycastTarget=False, blocksRaycasts=True,
                material={"name": "LiberationSans SDF Material (Instance)", "shader": "TextMeshPro/Distance Field", "renderQueue": 3000, "keywords": []},
                font={"fontSize": 28.0, "fontSizeMin": 24.0, "fontSizeMax": 32.0, "color": [1.0, 0.9, 0.8, 1.0], "alignment": "Center", "fontStyle": "Bold, Italic"}),
          onode("Canvas/Panel/Btn", kind="UI.Button", interactable=True, text="打开", sprite="btn_ok", rect=[100, 200, 300, 60])]
    rt = _new_d4_tmp_title()
    rt["screenRect"] = [520.0, 100.0, 200.0, 40.0]
    rt["cg"] = {"a": 1.0, "enabled": True, "interactable": True, "blocksRaycasts": False, "ignoreParentGroups": False}
    rt["gr"].update({"color": "1,0.9,0.8,0.8", "alpha": 0.8, "raycastTarget": True, "shader": "TextMeshPro/Mobile/Distance Field", "queue": 3001})
    rt["hittable"] = True
    rt["raycastTarget"] = True
    rt["cr"] = {"a": 0.8, "ia": 1.0, "effectiveAlpha": 0.8, "color": "1,0.9,0.8,0.8"}
    rt["alpha"] = 0.8
    rt["font"].update({"fontSize": 28.2, "fontSizeMin": 23.0, "fontSizeMax": 33.0, "color": "1,0.9,0.8,0.8", "fontStyle": "Bold", "fontStyleInt": 1, "alignment": "Left", "alignmentInt": 257})
    rn = [rnode("Canvas", c=["RectTransform", "Canvas"]), rt, _new_d4_windowbutton(eff=False, raw=False, hit=True, reason="interactable_false")]
    x = diff_fixture(tmp, "t31", on, rn)
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    got = {d["field"]: d for d in rep["diffs"]}
    want = {"rect", "fontSize", "fontSizeMin", "fontSizeMax", "fontStyle", "fontAlignment", "textColor", "alpha", "interactable", "raycastTarget", "blocksRaycasts", "material"}
    expect(set(got.keys()) == want, "diff fields=%r want=%r" % (sorted(got.keys()), sorted(want)))
    expect(rep["counts"]["diff"] == len(want) and rep["counts"]["missing_oracle"] == 0 and rep["counts"]["missing_replica"] == 0, "counts=%r" % rep["counts"])
    expect(got["rect"]["status"] == "diff" and abs(got["rect"]["delta"] - 20.0) < 1e-9 and got["rect"]["tolerance"] == 0.5 and got["rect"]["oracle"] == [500, 100, 200, 40], "rect diff=%r" % got["rect"])
    expect(got["fontSize"]["oracle"] == 28.0 and got["fontSize"]["replica"] == 28.2 and abs(got["fontSize"]["delta"] - 0.2) < 1e-9 and got["fontSize"]["tolerance"] == 0.05 and "超出容差" in got["fontSize"]["reason"], "fontSize diff=%r" % got["fontSize"])
    expect(got["fontSizeMin"]["delta"] == 1.0 and got["fontSizeMax"]["delta"] == 1.0, "min/max diffs")
    expect(got["fontStyle"]["oracle"] == "Bold, Italic" and got["fontStyle"]["replica"] == "Bold" and "不一致" in got["fontStyle"]["reason"], "style diff=%r" % got["fontStyle"])
    expect(got["fontAlignment"]["oracle"] == "Center" and got["fontAlignment"]["replica"] == "Left", "alignment diff=%r" % got["fontAlignment"])
    expect(got["textColor"]["status"] == "diff" and abs(got["textColor"]["delta"] - 0.2) < 1e-9 and got["textColor"]["tolerance"] == wf.DEFAULT_TOLERANCES["color"], "color diff=%r" % got["textColor"])
    expect(got["alpha"]["oracle"] == 1.0 and got["alpha"]["replica"] == 0.8 and abs(got["alpha"]["delta"] - 0.2) < 1e-9 and got["alpha"]["tolerance"] == 0.002, "alpha diff=%r" % got["alpha"])
    expect(got["raycastTarget"]["oracle"] is False and got["raycastTarget"]["replica"] is True and "Graphic" in got["raycastTarget"]["reason"] and "raycastTarget/可命中不一致" in got["raycastTarget"]["reason"], "raycast diff=%r" % got["raycastTarget"])
    expect(got["blocksRaycasts"]["oracle"] is True and got["blocksRaycasts"]["replica"] is False and "CanvasGroup" in got["blocksRaycasts"]["reason"], "blocks diff=%r" % got["blocksRaycasts"])
    expect(got["material"]["delta"] == 1.0 and got["material"]["tolerance"] == wf.DEFAULT_TOLERANCES["material"] and "$.shader" in got["material"]["reason"] and got["material"]["compared_keys"] == ["name", "shader", "renderQueue", "keywords"], "material diff=%r" % got["material"])
    expect(got["interactable"]["oracle"] is True and got["interactable"]["replica"] is False and "interactable_false" in got["interactable"]["reason"] and "原始成员" in got["interactable"]["reason"], "interactable diff=%r" % got["interactable"])
    # 未改动的可比项仍 equal：active/visible/text，且 WindowButton 的 raycast/hittable 真实（仍可命中但不可交互）
    f = node_by_key(rep, "Canvas/Panel/Title")["fields"]
    expect(f["active"]["status"] == "equal" and f["visible"]["status"] == "equal" and f["text"]["status"] == "equal", "unchanged fields should equal")
    bf = node_by_key(rep, "Canvas/Panel/Btn")["fields"]
    expect(bf["active"]["status"] == "equal" and bf["interactable"]["status"] == "diff" and bf["rect"]["status"] == "equal" and bf["raycastTarget"]["status"] == "unavailable", "btn=%r" % bf)
    expect("rect" in x["md"] and "fontStyle" in x["md"] and "interactable" in x["md"], "md diff table should mention new fields")
    return "12 hard fields detected (rect/font min-max-size-style-align/color/alpha/interactable/raycast/blocks/material), rc=1 DIFF"


def t32_agent_tree_display_new_and_old(tmp):
    tn = _new_d4_tmp_title()
    tn["cg"] = {"a": 1.0, "enabled": True, "interactable": True, "blocksRaycasts": False, "ignoreParentGroups": False}
    line = agent.fmt_tree_node(tn)
    for token in ("screenRect=[500.0,100.0,200.0,40.0]", "alpha=1.0", "color=1,0.9,0.8,1", "gr.raycast=false", "shader=TextMeshPro/Distance Field",
                  "raycast=false hit=false", "cg a=1.0 cg.interactable=true cg.blocks=false",
                  "font=TextMeshProUGUI/TMP_UGUI fontSize=28.0[24.0..32.0] auto=false", "style=Normal", "align=Center", "text='标题'"):
        expect(token in line, "fmt_tree_node missing %r in: %s" % (token, line))
    wb = _new_d4_windowbutton()
    wline = agent.fmt_tree_node(wb)
    for token in ("interactable=true(WindowButton)", "raycast=true hit=true", "screenRect=[100.2,199.9,300.1,60.0]"):
        expect(token in wline, "fmt_windowbutton missing %r in: %s" % (token, wline))
    bad = _new_d4_windowbutton(eff=False, raw=False, hit=True, reason="interactable_false")
    bline = agent.fmt_tree_node(bad)
    expect("interactable=false(WindowButton reason=interactable_false)" in bline and "raycast=true hit=true" in bline, "disabled but hit-candidate button line=%s" % bline)
    dot = agent.fmt_tree_node({"active": True, "path": "Canvas/DotLabel", "font": {"component": "Label", "backend": "Dot", "enabled": True, "color": "1,1,1,1", "scale": 3}})
    expect("font=Label/Dot scale=3 color=1,1,1,1" in dot and "fontSize" not in dot, "dot label font display=%s" % dot)
    old = agent.fmt_tree_node({"active": True, "path": "Canvas/Old", "gr": {"color": "1,1,1,1", "mat": "UI"}})
    expect(old.startswith("A  Canvas/Old color=1,1,1,1 sprite=None"), "old raw line should keep legacy shape: %r" % old)
    return "wf_d4_agent.fmt_tree_node shows new screenRect/interactable/raycast/font/cg/alpha and keeps old output tokens"


# ════════════════════════════════════════════════════════════════════════
# 会话469 · SHELL-TEST-006 审计加固（v1.1.1）的正/负例；全部合成/mock，不连真实进程
# ════════════════════════════════════════════════════════════════════════
def t33_port_env_defaults_and_cli_override(tmp):
    with MockProbe("oracle") as o, MockProbe("replica") as r:
        env = dict(os.environ)
        env[wf.ORACLE_PORT_ENV] = str(o.port)
        env[wf.REPLICA_PORT_ENV] = str(r.port)
        rc, so, se = run_cli("ping", env=env)
        expect(rc == 0, "env-only ping should reach both mocks: rc=%s stdout=%s stderr=%s" % (rc, so, se))
        expect("[oracle ] REACHABLE ok=true pid=41001 port=%d" % o.port in so, "oracle line should carry env port %d: %s" % (o.port, so))
        expect("[replica] REACHABLE ok=true pid=52002 port=%d" % r.port in so, "replica line should carry env port %d: %s" % (r.port, so))
        expect("verdict: BOTH_OK" in so and se == "", "env ping verdict=%r stderr=%r" % (so, se))
        expect(o.requests == [{"op": "sys.ping", "args": {}}] and r.requests == [{"op": "ping", "args": {}}], "env ping requests=%r/%r" % (o.requests, r.requests))
        # CLI 参数优先于 env：env 故意指向两个已关闭端口（连接会被立即拒绝），显式参数仍须连上 mock
        c1, c2 = free_closed_port(), free_closed_port()
        env2 = dict(os.environ)
        env2[wf.ORACLE_PORT_ENV] = str(c1)
        env2[wf.REPLICA_PORT_ENV] = str(c2)
        rc2, so2, se2 = run_cli("ping", "--oracle-port", o.port, "--replica-port", r.port, "--timeout", "3", env=env2)
        expect(rc2 == 0 and "verdict: BOTH_OK" in so2, "CLI --*-port must override env: rc=%s stdout=%s stderr=%s" % (rc2, so2, se2))
        expect(len(o.requests) == 2 and len(r.requests) == 2, "CLI override should hit mocks again: %r/%r" % (o.requests, r.requests))
    saved = {k: os.environ.get(k) for k in (wf.ORACLE_PORT_ENV, wf.REPLICA_PORT_ENV)}
    try:
        os.environ[wf.ORACLE_PORT_ENV] = " 9123 "
        os.environ[wf.REPLICA_PORT_ENV] = "9124"
        a = wf.build_parser().parse_args(["ping"])
        expect(a.oracle_port == 9123 and a.replica_port == 9124, "parser defaults should read env (stripped): %r/%r" % (a.oracle_port, a.replica_port))
        a2 = wf.build_parser().parse_args(["ping", "--oracle-port", "9999"])
        expect(a2.oracle_port == 9999 and a2.replica_port == 9124, "explicit --oracle-port should beat env: %r/%r" % (a2.oracle_port, a2.replica_port))
        for bad in ("abc", "0", "-1", "65536", "12.5", "", "   "):
            os.environ[wf.ORACLE_PORT_ENV] = bad
            a3 = wf.build_parser().parse_args(["ping"])
            expect(a3.oracle_port == wf.DEFAULT_ORACLE_PORT, "invalid env %r must fall back to default, got %r" % (bad, a3.oracle_port))
        os.environ[wf.REPLICA_PORT_ENV] = "not-a-port"
        expect(wf.build_parser().parse_args(["ping"]).replica_port == wf.DEFAULT_REPLICA_PORT, "invalid replica env must fall back to default")
    finally:
        for k, v in saved.items():
            if v is None:
                os.environ.pop(k, None)
            else:
                os.environ[k] = v
    return "env WF_AGENT_PORT/WF_D4_AGENT_PORT drive defaults; CLI --oracle-port/--replica-port override env; invalid env falls back"


def t34_scalar_bool_vs_number_strict(tmp):
    def c(ov, rv):
        return wf._cmp_scalar_number("fontSize", ov, rv, 0.05, "fontSize")
    for v in (True, False):
        e = c(v, v)
        expect(e["status"] == "equal" and e["oracle"] is v and e["replica"] is v and e["tolerance"] == 0.0, "bool==bool must stay equal: %r" % e)
    for ov, rv in ((True, 1), (False, 0), (True, 1.0), (False, 0.0), (True, False)):
        e = c(ov, rv)
        expect(e["status"] == "diff", "bool %r vs %r must NOT be equal (Python == would conflate): %r" % (ov, rv, e))
        expect(e["delta"] is None and e["tolerance"] is None and "布尔严格" in e["reason"] and "不与 0/1" in e["reason"], "bool diff entry=%r" % e)
    # raw 入口防线一致：_as_number 不把 JSON bool 当数值（故正常 raw 路径里标量数值字段根本不会收到 bool）
    expect(wf._as_number(True) is None and wf._as_number(False) is None, "_as_number must reject bool")
    # 数值规则未被波及
    e = c(12, 13)
    expect(e["status"] == "diff" and e["tolerance"] == 0.0 and e["delta"] == 1, "int strict unchanged: %r" % e)
    e = c(12.0, 12.04)
    expect(e["status"] == "equal" and abs(e["delta"] - 0.04) < 1e-9 and e["tolerance"] == 0.05, "float tolerance unchanged: %r" % e)
    return "scalar compare: bool only equals bool; True vs 1 / False vs 0 / True vs 1.0 -> diff; int strict & float tol unchanged"


def t35_alignment_enum_int_and_name(tmp):
    table = {257: "TopLeft", 258: "Top", 260: "TopRight", 513: "Left", 514: "Center", 516: "Right", 1025: "BottomLeft",
             1032: "BottomJustified", 2049: "BaselineLeft", 2050: "Baseline", 4098: "Midline", 8194: "Capline",
             8224: "CaplineGeoAligned", 65535: "Converted", 514.0: "Center", "514": "Center", " Center ": "Center"}
    for k, v in table.items():
        expect(wf._norm_alignment(k) == v, "_norm_alignment(%r) -> %r, want %r" % (k, wf._norm_alignment(k), v))
    expect(wf._norm_alignment(True) is None and wf._norm_alignment(None) is None and wf._norm_alignment(514.5) is None and wf._norm_alignment("") is None, "bad alignment inputs must normalize to None")
    expect(wf._norm_alignment(99999) == "99999" and wf._norm_alignment("99999") == "99999", "unknown numeric enum kept as decimal string")
    # 正例：原版可选 raw 只给整型枚举（alignmentInt/fontStyleInt），复刻给名字+整型 → 同一枚举归一后 equal，rc0
    on = [onode("Canvas"), onode("Canvas/T", text="字", font={"alignmentInt": 514, "fontStyleInt": 3})]
    rn = [rnode("Canvas"), rnode("Canvas/T", text="字", font={"alignment": "Center", "alignmentInt": 514, "fontStyle": "Bold, Italic", "fontStyleInt": 3})]
    x = diff_fixture(tmp, "t35_int_vs_name", on, rn)
    rep = x["report"]
    expect(x["rc"] == 0 and rep["verdict"] == "EQUAL", "int enum vs name should be EQUAL: rc=%s verdict=%s diffs=%r" % (x["rc"], rep["verdict"], rep.get("diffs")))
    f = node_by_key(rep, "Canvas/T")["fields"]
    expect(f["fontAlignment"]["status"] == "equal" and f["fontAlignment"]["oracle"] == "Center" and f["fontAlignment"]["replica"] == "Center", "alignment=%r" % f["fontAlignment"])
    expect(f["fontStyle"]["status"] == "equal" and f["fontStyle"]["oracle"] == "Bold, Italic" and f["fontStyle"]["replica"] == "Bold, Italic", "style=%r" % f["fontStyle"])
    expect(rep["counts"]["equal"] == 5 and rep["counts"]["diff"] == 0 and rep["counts"]["unavailable"] == 0, "counts=%r" % rep["counts"])
    # 负例：原版整型 TopLeft + Bold，复刻 Center + Bold, Italic → 必须仍是两个硬 diff（不是被归一吞掉）
    on2 = [onode("Canvas"), onode("Canvas/T", text="字", font={"alignmentInt": 257, "fontStyleInt": 1})]
    rn2 = [rnode("Canvas"), rnode("Canvas/T", text="字", font={"alignment": "Center", "alignmentInt": 514, "fontStyle": "Bold, Italic", "fontStyleInt": 3})]
    y = diff_fixture(tmp, "t35_int_mismatch", on2, rn2)
    rep2 = y["report"]
    got = {d["field"]: d for d in rep2["diffs"]}
    expect(y["rc"] == 1 and rep2["verdict"] == "DIFF" and set(got) == {"fontStyle", "fontAlignment"}, "mismatch rc=%s diffs=%r" % (y["rc"], sorted(got)))
    expect(got["fontAlignment"]["oracle"] == "TopLeft" and got["fontAlignment"]["replica"] == "Center" and "不一致" in got["fontAlignment"]["reason"], "alignment diff=%r" % got["fontAlignment"])
    expect(got["fontStyle"]["oracle"] == "Bold" and got["fontStyle"]["replica"] == "Bold, Italic", "style diff=%r" % got["fontStyle"])
    return "alignmentInt/fontStyleInt normalize to TMPro enum names (514->Center, 3->'Bold, Italic'); real mismatch TopLeft/Bold vs Center/'Bold, Italic' still DIFF"


def t36_text_cap_truncation_not_equal(tmp):
    t120 = "x" * 120
    t119 = "x" * 119
    # 真实形状：D4 探针 text.Length > 120 ? Substring(0,120) : text ⇒ raw 里最多 120 字符，120 可能是「正好」也可能是「被截断」
    on = [onode("Canvas"), onode("Canvas/T", text=t120)]
    rn = [rnode("Canvas"), rnode("Canvas/T", text=t120)]
    a = diff_fixture(tmp, "t36_at_cap", on, rn)
    rep = a["report"]
    expect(a["rc"] == 3 and rep["verdict"] == "PARTIAL", "at-cap equal-looking text must not yield EQUAL/rc0: rc=%s verdict=%s" % (a["rc"], rep["verdict"]))
    e = node_by_key(rep, "Canvas/T")["fields"]["text"]
    expect(e["status"] == "unavailable" and e["oracle"] == t120 and e["replica"] == t120 and e["delta"] is None and e["tolerance"] is None, "at-cap entry=%r" % {k: e[k] for k in ("status", "delta", "tolerance")})
    expect("representation" in e["reason"] and "截断上限" in e["reason"] and "无法证明" in e["reason"] and "120" in e.get("note", ""), "at-cap reason/note=%r / %r" % (e["reason"], e.get("note")))
    expect(rep["counts"]["unavailable"] == 1 and rep["counts"]["by_field"]["text"]["unavailable"] == 1 and rep["counts"]["by_field"]["text"]["equal"] == 0 and rep["counts"]["equal"] == 2 and rep["counts"]["diff"] == 0, "at-cap counts=%r" % rep["counts"])
    expect("截断上限" in a["md"] and "不可比摘要" in a["md"], "md should list truncation-cap unavailable")
    # 负例/边界：119 字符未被截断 → 仍正常 equal，rc0
    on1 = [onode("Canvas"), onode("Canvas/T", text=t119)]
    rn1 = [rnode("Canvas"), rnode("Canvas/T", text=t119)]
    b = diff_fixture(tmp, "t36_below_cap", on1, rn1)
    eb = node_by_key(b["report"], "Canvas/T")["fields"]["text"]
    expect(b["rc"] == 0 and b["report"]["verdict"] == "EQUAL" and eb["status"] == "equal" and b["report"]["counts"]["equal"] == 3, "below-cap equal rc=%s entry=%r counts=%r" % (b["rc"], eb, b["report"]["counts"]))
    # 原版更长（123 字）而复刻 raw 只有前 120 → 仍按逐字 diff 报告并带截断提示，rc1
    on2 = [onode("Canvas"), onode("Canvas/T", text=t120 + "ZZZ")]
    c = diff_fixture(tmp, "t36_diff_at_cap", on2, rn)
    repc = c["report"]
    ec = node_by_key(repc, "Canvas/T")["fields"]["text"]
    expect(c["rc"] == 1 and repc["verdict"] == "DIFF" and ec["status"] == "diff" and ec["oracle"] == t120 + "ZZZ" and ec["replica"] == t120, "diff-at-cap rc=%s entry=%r" % (c["rc"], {k: ec.get(k) for k in ("status", "oracle", "replica")}))
    expect("文本逐字不等" in ec["reason"] and "长度 原版=123 复刻=120" in ec["reason"] and "截断上限" in ec.get("note", ""), "diff-at-cap reason/note=%r / %r" % (ec["reason"], ec.get("note")))
    # --trim：原版 120 字+尾随空格、复刻 raw 120 字 → trim 后当前串相同，但复刻仍在截断上限 → unavailable（不得借 trim 判 equal）
    on3 = [onode("Canvas"), onode("Canvas/T", text=t120 + "   ")]
    d = diff_fixture(tmp, "t36_trim_at_cap", on3, rn, extra=["--trim"])
    ed = node_by_key(d["report"], "Canvas/T")["fields"]["text"]
    expect(d["rc"] == 3 and ed["status"] == "unavailable" and ed.get("trim_applied") is True and ed["oracle"] == t120 and ed["replica"] == t120, "trim-at-cap rc=%s entry=%r" % (d["rc"], {k: ed.get(k) for k in ("status", "oracle", "replica", "trim_applied")}))
    return "text at 120-char replica cap -> unavailable/PARTIAL rc3 (not false EQUAL); 119 chars EQUAL rc0; longer-oracle still DIFF rc1; --trim at cap stays unavailable"


def t37_tail8_ambiguity_is_partial_not_missing(tmp):
    DEEP = "A/B/C/D/E/F/G/Leaf"
    # 原版 PathOfGo 只取末 8 段；depth=10 的 raw.path 就是这 8 段（PathOfGo 截断后的形态）
    on = [onode("Canvas"), onode(DEEP, depth=10, id="odeep", text="深层标题")]
    rn = [rnode("Canvas"), rnode("P/" + DEEP, text="深层标题"), rnode("Q/" + DEEP, text="深层标题")]
    x = diff_fixture(tmp, "t37_amb_two_replicas", on, rn)
    rep = x["report"]
    c = rep["counts"]
    expect(x["rc"] == 3 and rep["verdict"] == "PARTIAL", "tail8 ambiguity is unresolved alignment -> PARTIAL rc3, got rc=%s verdict=%s counts=%r" % (x["rc"], rep["verdict"], {k: c[k] for k in ("diff", "missing_oracle", "missing_replica", "ambiguous", "equal")}))
    expect(c["diff"] == 0 and c["missing_oracle"] == 0 and c["missing_replica"] == 0 and c["hard_mismatches"] == 0, "tail8 ambiguity must not be reported as hard missing: %r" % {k: c[k] for k in ("diff", "missing_oracle", "missing_replica", "hard_mismatches")})
    expect(c["ambiguous"] == 3 and c["equal"] == 1 and c["unavailable"] == 0 and len(rep["diffs"]) == 0, "counts=%r" % {k: c[k] for k in ("ambiguous", "equal", "unavailable")})
    expect(rep["missing_oracle"] == [] and rep["missing_replica"] == [], "ambiguous nodes must not appear in missing lists: %r / %r" % (rep["missing_oracle"], rep["missing_replica"]))
    nn = c["nodes"]
    expect(nn["aligned"] == 1 and nn["missing_oracle"] == 0 and nn["missing_replica"] == 0 and nn["ambiguous_oracle"] == 1 and nn["ambiguous_replica"] == 2, "nodes=%r" % nn)
    expect(len(rep["ambiguous_oracle"]) == 1 and len(rep["ambiguous_replica"]) == 2, "ambiguous lists sizes=%d/%d" % (len(rep["ambiguous_oracle"]), len(rep["ambiguous_replica"])))
    ao = rep["ambiguous_oracle"][0]
    expect(ao["side"] == "oracle" and ao["ambiguous_key"] == DEEP and ao["group_size"] == 3 and ao["path"] == DEEP and ao.get("stage") == "tail8_suffix" and "tail8_suffix" in ao["reason"], "ambiguous_oracle rec=%r" % ao)
    ar = sorted(rep["ambiguous_replica"], key=lambda r: r["path"])
    expect([r["path"] for r in ar] == ["P/" + DEEP, "Q/" + DEEP] and all(r["side"] == "replica" and r["ambiguous_key"] == r["path"] and r["group_size"] == 3 and r.get("stage") == "tail8_suffix" for r in ar), "ambiguous_replica recs=%r" % ar)
    al = rep["alignment"]
    expect(al["tail_fallback_enabled"] is True and al["tail_fallback_matched"] == 0 and al["tail_fallback_ambiguous"] == 1 and al["rules_matched"]["tail8_suffix"] == 0, "alignment=%r" % {k: al[k] for k in ("tail_fallback_enabled", "tail_fallback_matched", "tail_fallback_ambiguous", "rules_matched")})
    expect(any("记 ambiguous" in w for w in rep["warnings"]), "warnings should say ambiguous/no pairing: %r" % rep["warnings"])
    expect("PARTIAL" in x["md"] and "未能对齐的歧义节点" in x["md"] and "tail8_suffix" in x["md"] and DEEP in x["md"], "md should list tail8 ambiguous detail")
    # 负例：复刻侧没有该后缀的节点 → 真缺失仍是 missing_replica → DIFF rc1
    y = diff_fixture(tmp, "t37_real_missing", [onode("Canvas"), onode(DEEP, depth=10, id="odeep", text="深层标题")], [rnode("Canvas")])
    repy = y["report"]
    expect(y["rc"] == 1 and repy["verdict"] == "DIFF" and [m["key"] for m in repy["missing_replica"]] == [DEEP] and repy["ambiguous_oracle"] == [] and repy["ambiguous_replica"] == [] and repy["counts"]["ambiguous"] == 0 and repy["counts"]["hard_mismatches"] == 1, "real absence must stay DIFF/missing_replica: rc=%s missing=%r amb=%r" % (y["rc"], [m["key"] for m in repy["missing_replica"]], repy["ambiguous_oracle"] + repy["ambiguous_replica"]))
    # 负例：--no-tail-fallback 显式关闭兜底 → 不进入歧义判定，按原口径 missing（DIFF rc1）
    z = diff_fixture(tmp, "t37_no_fallback", on, rn, extra=["--no-tail-fallback"])
    repz = z["report"]
    expect(z["rc"] == 1 and repz["verdict"] == "DIFF" and repz["alignment"]["tail_fallback_enabled"] is False and repz["counts"]["ambiguous"] == 0 and repz["counts"]["missing_replica"] == 1 and repz["counts"]["missing_oracle"] == 2, "no-tail-fallback should keep raw missing semantics: rc=%s counts=%r" % (z["rc"], {k: repz["counts"][k] for k in ("ambiguous", "missing_replica", "missing_oracle")}))
    # 共用同一个复刻节点的两个原版截断候选（7 段可能的截断名 + 8 段）：双方都不配对、同属一组 ambiguous（不是 missing）
    SHORT = "B/C/D/E/F/G/Leaf"
    on2 = [onode("Canvas"), onode(DEEP, depth=10, id="odeep1", text="深层一"), onode(SHORT, depth=11, id="odeep2", text="深层二")]
    rn2 = [rnode("Canvas"), rnode("P/" + DEEP, text="深层一")]
    w = diff_fixture(tmp, "t37_amb_shared_replica", on2, rn2)
    repw = w["report"]
    cw = repw["counts"]
    expect(w["rc"] == 3 and repw["verdict"] == "PARTIAL" and cw["ambiguous"] == 3 and cw["hard_mismatches"] == 0 and cw["missing_oracle"] == 0 and cw["missing_replica"] == 0, "shared-replica ambiguity rc=%s verdict=%s counts=%r" % (w["rc"], repw["verdict"], {k: cw[k] for k in ("ambiguous", "missing_oracle", "missing_replica", "hard_mismatches")}))
    expect(sorted(a["ambiguous_key"] for a in repw["ambiguous_oracle"]) == sorted([DEEP, SHORT]) and all(a["group_size"] == 3 for a in repw["ambiguous_oracle"]), "oracle side ambiguous=%r" % repw["ambiguous_oracle"])
    expect(len(repw["ambiguous_replica"]) == 1 and repw["ambiguous_replica"][0]["path"] == "P/" + DEEP and repw["ambiguous_replica"][0]["group_size"] == 3, "replica side ambiguous=%r" % repw["ambiguous_replica"])
    expect(repw["alignment"]["tail_fallback_ambiguous"] == 2 and repw["alignment"]["tail_fallback_matched"] == 0, "two ambiguous suffix candidates expected: %r" % repw["alignment"])
    return "tail8 ambiguous candidates -> ambiguous (PARTIAL rc3, hard=0, missing=0, group_size=3) for 1-vs-2 and shared-replica 2-vs-1; real absence & --no-tail-fallback stay DIFF rc1"


def t38_ignore_clone_path_is_clone_specific(tmp):
    on = [onode("Canvas"), onode("Canvas/Item", sprite="plain-oracle"), onode("Canvas/Item (Clone)", sprite="clone-oracle")]
    gr_plain = {"en": True, "color": "1,1,1,1", "sprite": "plain-D4", "mat": "UI"}
    gr_clone = {"en": True, "color": "1,1,1,1", "sprite": "clone-D4", "mat": "UI"}
    rn = [rnode("Canvas"), rnode("Canvas/Item", gr=dict(gr_plain)), rnode("Canvas/Item (Clone)", gr=dict(gr_clone))]
    plain = diff_fixture(tmp, "t38_plain", on, rn)
    expect(plain["rc"] == 1 and sorted(d["key"] for d in plain["report"]["diffs"]) == ["Canvas/Item", "Canvas/Item (Clone)"] and all(d["field"] == "sprite" for d in plain["report"]["diffs"]), "without spec both plain+clone sprite diffs expected: %r" % plain["report"]["diffs"])
    # 正例：规则显式点名 Canvas/Item (Clone) → 只忽略克隆节点；模板 Canvas/Item 的真 sprite 差异必须保留 → DIFF rc1
    spec = {"ignore": [{"id": "clone-only", "path": "Canvas/Item (Clone)", "field": "sprite", "reason": "clone placeholder only"}]}
    sp = os.path.join(tmp, "t38_clone.spec.json")
    jwrite(sp, spec)
    x = diff_fixture(tmp, "t38_clone_specific", on, rn, extra=["--spec", sp])
    rep = x["report"]
    rule = rep["spec_applied"]["ignore_rules"][0]
    expect(rule.get("clone_specific") is True and rule["pattern"] == "Canvas/Item (Clone)" and rule["hits_fields"] == 1 and rule["hits_by_field"] == {"sprite": 1} and rule["hits_nodes"] == 0, "clone-specific rule rec/hits=%r" % rule)
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "plain template diff must survive: rc=%s verdict=%s diffs=%r" % (x["rc"], rep["verdict"], rep.get("diffs")))
    expect(len(rep["diffs"]) == 1 and rep["diffs"][0]["key"] == "Canvas/Item" and rep["diffs"][0]["field"] == "sprite" and rep["diffs"][0]["oracle"] == "plain-oracle" and rep["diffs"][0]["replica"] == "plain-D4", "surviving diff=%r" % rep["diffs"])
    expect(len(rep["ignored_fields"]) == 1 and rep["ignored_fields"][0]["key"] == "Canvas/Item (Clone)" and rep["ignored_fields"][0]["oracle"] == "clone-oracle" and rep["ignored_fields"][0]["replica"] == "clone-D4", "ignored_fields=%r" % rep["ignored_fields"])
    bf = rep["counts"]["by_field"]["sprite"]
    expect(bf["diff"] == 1 and bf["ignored"] == 1 and bf["equal"] == 0 and rep["counts"]["diff"] == 1 and rep["counts"]["ignored"] == 1, "sprite counts=%r" % bf)
    clone_f = node_by_key(rep, "Canvas/Item (Clone)")["fields"]["sprite"]
    plain_f = node_by_key(rep, "Canvas/Item")["fields"]["sprite"]
    expect(clone_f["status"] == "ignored" and clone_f["rule_id"] == "clone-only" and plain_f["status"] == "diff", "clone=%r plain=%r" % (clone_f["status"], plain_f["status"]))
    # 负向边界/向后兼容：不带 (Clone) 的规则仍按 L1 规范化（剥 Clone）匹配模板+克隆两节点 → spec 显式要求，两条都被忽略
    sp2 = os.path.join(tmp, "t38_normalized.spec.json")
    jwrite(sp2, {"ignore": [{"id": "normalized-both", "path": "Canvas/Item", "field": "sprite", "reason": "explicit normalized path covers both"}]})
    y = diff_fixture(tmp, "t38_normalized_both", on, rn, extra=["--spec", sp2])
    rep2 = y["report"]
    rule2 = rep2["spec_applied"]["ignore_rules"][0]
    expect(rule2.get("clone_specific") is False and rule2["pattern"] == "Canvas/Item" and rule2["hits_by_field"] == {"sprite": 2} and rule2["hits_fields"] == 2, "normalized rule hits=%r" % rule2)
    expect(y["rc"] == 3 and rep2["verdict"] == "PARTIAL" and rep2["counts"]["diff"] == 0 and rep2["counts"]["ignored"] == 2 and sorted(i["key"] for i in rep2["ignored_fields"]) == ["Canvas/Item", "Canvas/Item (Clone)"], "normalized rule rc=%s verdict=%s counts=%r ignored=%r" % (y["rc"], rep2["verdict"], {k: rep2["counts"][k] for k in ("diff", "ignored", "ambiguous")}, [(i["key"], i["field"]) for i in rep2["ignored_fields"]]))
    expect(rep2["ignored_fields"][0]["field"] == "sprite" and rep2["ignored_fields"][1]["field"] == "sprite" and rep2["counts"]["by_field"]["sprite"]["ignored"] == 2 and rep2["counts"]["by_field"]["sprite"]["equal"] == 0, "only the two sprite diffs are ignored; color/alpha/material oracle-missing stay unavailable -> PARTIAL: %r" % rep2["counts"]["by_field"]["sprite"])
    # Clone 写法大小写/空格/反斜杠都算显式点名；普通路径不算
    for pat in ("Canvas/Item(Clone)", "Canvas\\Item (clone)", "Root/a (CLONE)/b"):
        expect(wf._pattern_explicit_clone(pat) is True, "pattern %r should be clone-specific" % pat)
    for pat in ("Canvas/Item", "Canvas/ItemClone", "Canvas/Item (Clone) extra"):
        expect(wf._pattern_explicit_clone(pat) is False, "pattern %r should stay normalized" % pat)
    return "ignore path with explicit (Clone) hits only clone node (template sprite diff survives -> DIFF rc1, hits=1); path without (Clone) stays L1-normalized both (2 sprite diffs ignored -> PARTIAL rc3, other unavailable fields untouched)"


def t39_material_props_nonfinite_safe(tmp):
    def reject_const(c):
        raise ValueError("report JSON contains non-standard constant: %s" % c)
    # 负例：原版 material.props._A 含 NaN（Python json 默认接受该非标准字面量）→ 非有限数组值被丢弃，不再产出 delta=nan / 崩 Markdown；
    # 同参数袋里有限参数 _B 的真差异仍必须被抓到 → DIFF rc1、delta=1、reason 指 $.props._B。
    on = [onode("Canvas"), onode("Canvas/M", material={"name": "M", "props": {"_A": [0.0, float("nan")], "_B": 1.0}})]
    rn = [rnode("Canvas"), {"name": "M", "path": "Canvas/M", "active": True, "c": ["RectTransform", "MeshRenderer"],
                               "mr": {"mat": "M (Instance)", "matBase": "M", "shader": "S", "queue": 3000,
                                      "inst": {"name": "M (Instance)", "baseName": "M", "shader": "S", "queue": 3000, "kw": "",
                                               "props": {"_A": [0.0, 1.0], "_B": 2.0}}}}]
    x = diff_fixture(tmp, "t39_drop_nonfinite", on, rn)
    rep = x["report"]
    expect(x["rc"] == 1 and rep["verdict"] == "DIFF", "finite prop mismatch must still DIFF: rc=%s verdict=%s" % (x["rc"], rep["verdict"]))
    e = node_by_key(rep, "Canvas/M")["fields"]["material"]
    expect(e["status"] == "diff" and e["delta"] == 1.0 and e["tolerance"] == wf.DEFAULT_TOLERANCES["material"] and "$.props._B" in e["reason"], "material entry=%r" % {k: e.get(k) for k in ("status", "delta", "tolerance", "reason")})
    expect(e["oracle"]["props"] == {"_B": 1.0} and "_A" not in e["oracle"]["props"], "non-finite prop _A must be dropped from oracle canonical value: %r" % e["oracle"])
    expect(e["replica"]["props"] == {"_A": [0.0, 1.0], "_B": 2.0}, "replica finite props kept: %r" % e["replica"])
    expect(e["compared_keys"] == ["name", "props"] and e["props_compared_keys"] == ["_B"] and e["props_one_sided_keys"] == {"oracle": [], "replica": ["_A"]}, "compared/one-sided=%r / %r / %r" % (e["compared_keys"], e.get("props_compared_keys"), e.get("props_one_sided_keys")))
    js_text = open(x["json_path"], encoding="utf-8").read()
    expect("NaN" not in js_text and "Infinity" not in js_text, "report JSON must not contain NaN/Infinity literals")
    rep_strict = json.loads(js_text, parse_constant=reject_const)
    expect(rep_strict["counts"]["diff"] == 1 and rep_strict["verdict"] == "DIFF", "strict reparse counts=%r" % rep_strict["counts"]["diff"])
    expect("$.props._B" in x["md"] and "material" in x["md"] and '"props":{"_B":1.0}' in x["md"], "md should render material diff row: %s" % x["md"][-1200:])
    # 正例：唯一含 NaN 的参数被剔除后，原版规范化材质只剩可比的 name → 与复刻同名 equal（不再 nan 崩/不再写 NaN）；报告仍为严格 JSON
    on2 = [onode("Canvas"), onode("Canvas/M", material={"name": "M", "props": {"_A": [float("nan"), 0.0]}})]
    rn2 = [rnode("Canvas"), {"name": "M", "path": "Canvas/M", "active": True, "c": ["RectTransform", "MeshRenderer"],
                                "mr": {"matBase": "M", "shader": "S", "queue": 3000,
                                       "inst": {"baseName": "M", "shader": "S", "queue": 3000, "kw": "", "props": {"_A": [1.0, 0.0]}}}}]
    y = diff_fixture(tmp, "t39_only_nonfinite", on2, rn2)
    rep2 = y["report"]
    ey = node_by_key(rep2, "Canvas/M")["fields"]["material"]
    expect(y["rc"] == 0 and rep2["verdict"] == "EQUAL" and ey["status"] == "equal" and ey["oracle"] == {"name": "M"} and ey["compared_keys"] == ["name"] and ey["one_sided_keys"] == {"oracle": [], "replica": ["shader", "renderQueue", "keywords", "props"]}, "only-nonfinite rc=%s verdict=%s entry=%r" % (y["rc"], rep2["verdict"], {k: ey.get(k) for k in ("status", "oracle", "compared_keys", "one_sided_keys")}))
    js2 = open(y["json_path"], encoding="utf-8").read()
    expect("NaN" not in js2 and "Infinity" not in js2, "report JSON must stay strict when raw had NaN")
    json.loads(js2, parse_constant=reject_const)
    # 直接单测：_fmt_small 非有限值不抛（以前 NaN: ValueError cannot convert float NaN to integer）；_norm_props 逐参数过滤
    expect(wf._fmt_small(float("nan")) == "nan" and wf._fmt_small(float("inf")) == "inf" and wf._fmt_small(float("-inf")) == "-inf", "_fmt_small non-finite")
    expect(wf._fmt_small(1.5) == "1.5" and wf._fmt_small(2.0) == "2" and wf._fmt_small(0.0) == "0", "_fmt_small finite formatting unchanged")
    expect(wf._norm_props({"a": [1.0, float("inf")], "b": float("nan"), "c": [1, 2], "d": True, "e": "x"}) == {"c": [1, 2], "d": True, "e": "x"}, "per-key non-finite filtering: %r" % wf._norm_props({"a": [1.0, float("inf")], "b": float("nan"), "c": [1, 2], "d": True, "e": "x"}))
    return "NaN/Infinity in material.props dropped per-key; finite _B diff still detected (delta=1, $.props._B), markdown ok, report JSON strict (no NaN tokens); _fmt_small(nan) safe"


def t40_ping_timeout_classified(tmp):
    with MockProbe("oracle") as o, MockProbe("replica") as r:
        r.delay = 1.5
        t0 = time.time()
        rc, so, se = run_cli("ping", "--oracle-port", o.port, "--replica-port", r.port, "--timeout", "0.3")
        dt = time.time() - t0
        expect(rc == 2, "slow replica must be nonzero rc, got %s stdout=%s stderr=%s" % (rc, so, se))
        expect("[oracle ] REACHABLE ok=true pid=41001" in so, "oracle still ok: %s" % so)
        expect(("[replica] UNREACHABLE port=%d op=ping" % r.port) in so and "kind=timeout" in so and "no response within" in so, "timeout classification missing: %s" % so)
        expect("verdict: ONE_OR_MORE_FAILED" in so and "BOTH_OK" not in so, "verdict must not claim both ok: %s" % so)
        expect(dt < 1.3, "client should give up near --timeout 0.3s, not wait for the 1.5s mock (took %.2fs)" % dt)
        expect(len(r.requests) == 1, "request should still have reached mock once: %r" % r.requests)
        return "slow side -> kind=timeout rc=2 in %.2fs (not waiting for 1.5s mock); other side still REACHABLE; verdict ONE_OR_MORE_FAILED" % dt


# ════════════════════════════════════════════════════════════════════════
# main
# ════════════════════════════════════════════════════════════════════════
TESTS = [
    t01_equal_same_values,
    t02_text_diff_exact,
    t03_text_trim_option,
    t04_visibility_active_diff,
    t05_active_only_selection,
    t06_missing_nodes_both_sides,
    t07_rect_representation_unavailable_not_diff,
    t08_clone_normalization_simple,
    t09_clone_collision_keeps_pairing,
    t10_clone_collision_asymmetric,
    t11_duplicate_raw_paths_ambiguous,
    t12_whitespace_normalization,
    t13_spec_ignore_field_recorded,
    t14_spec_ignore_whole_node,
    t15_alias_cli_and_spec,
    t16_tolerance_default_small_float_diff,
    t17_tolerance_boundary_equal,
    t18_tolerance_just_over_and_spec_explicit,
    t19_integers_strict,
    t20_ping_both_ok_mock,
    t21_ping_one_unreachable_nonzero,
    t22_ping_bad_json_reachable_but_failed,
    t23_ping_both_unreachable_nonzero,
    t24_offline_bad_raw_json_nonzero,
    t25_offline_flag_and_raw_pair_usage,
    t26_pull_and_diff_roundtrip,
    t27_selection_filter_targets_active,
    t28_pull_flags_and_meta_inheritance,
    t29_new_replica_fields_against_legacy_oracle,
    t30_new_fields_both_sides_compare,
    t31_new_fields_mismatches_detected,
    t32_agent_tree_display_new_and_old,
    # 会话469 · SHELL-TEST-006 审计加固（v1.1.1）
    t33_port_env_defaults_and_cli_override,
    t34_scalar_bool_vs_number_strict,
    t35_alignment_enum_int_and_name,
    t36_text_cap_truncation_not_equal,
    t37_tail8_ambiguity_is_partial_not_missing,
    t38_ignore_clone_path_is_clone_specific,
    t39_material_props_nonfinite_safe,
    t40_ping_timeout_classified,
]


def main():
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(errors="replace")
        except Exception:
            pass
    only = set(sys.argv[1:])
    passed, failed = 0, []
    root = tempfile.mkdtemp(prefix="wf_pair_diff_selftest_")
    try:
        for fn in TESTS:
            name = fn.__name__
            if only and not any(o in name for o in only):
                continue
            work = os.path.join(root, name)
            os.makedirs(work, exist_ok=True)
            try:
                detail = fn(work)
                passed += 1
                print("[PASS] %-46s %s" % (name, detail))
            except Exception as e:
                failed.append(name)
                print("[FAIL] %-46s %s: %s" % (name, type(e).__name__, e))
                if not isinstance(e, AssertionError):
                    traceback.print_exc()
    finally:
        shutil.rmtree(root, ignore_errors=True)
    total = passed + len(failed)
    print("----")
    print("SELFTEST %d/%d PASS%s" % (passed, total, (" ; FAILED: " + ", ".join(failed)) if failed else ""))
    return 0 if not failed else 1


if __name__ == "__main__":
    sys.exit(main())
