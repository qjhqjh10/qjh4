#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""wf_pair_diff.py — 原版离线(8767) 与 D4 复刻(8770) 同时活着时的「即停即比」只读对拍 CLI（会话462）。

只发只读 HTTP op：原版 `sys.ping` / `ui.tree`；复刻 `ping` / `ui.tree`。
不点击、不注入、不写存档、不跑游戏、不依赖 wf_runtime_diff.py / wf_runtime_run.py。

v1.1（会话462 第二阶段）：D4 新 ui.tree 键已接入比较 —— screenRect(屏幕px 对原版 rect)、interactable、
raycastTarget、blocksRaycasts、fontSize/fontSizeMin/fontSizeMax/fontStyle/fontAlignment、textColor(字体色优先)、
有效 alpha、规范化 material/shader（只比两端都提供的键）。旧 D4 raw 仍兼容（无新键 → 仍按旧口径 unavailable/representation）；
原版当前 ui.tree 不发的字段仍 unavailable，不制造 diff；原版 raw 若未来/自定义带可选 font/material/color/alpha/raycastTarget/
blocksRaycasts/cg，适配器会容错读取并在两端都有值时直接比较。

v1.1.1（会话469 · SHELL-TEST-006 审计加固，CLI/raw 形状/schema 不变）：
  · --oracle-port/--replica-port 真正读取 help 里写明的 env WF_AGENT_PORT / WF_D4_AGENT_PORT（CLI 参数仍优先；非法 env 回落默认）。
  · fontAlignment：TMPro TextAlignmentOptions 的 alignmentInt/数字串按官方枚举名归一（514→"Center"），不再与复刻的枚举名假 diff。
  · 标量数值比较：布尔不再与 0/1 等同（严格只有 bool==bool 才 equal）。
  · text：复刻 text 达到探针 120 字符截断上限时，即使两端当前串相等也只记 unavailable（无法证明被截掉的尾部一致），不再给假 EQUAL。
  · tail8 后缀兜底歧义：涉及歧义的节点改记 ambiguous（PARTIAL rc3，不再误报成 missing → 假 DIFF）；唯一命中仍正常配对。
  · spec ignore 的 path 选择器：显式写了 "(Clone)" 后缀时按保留 Clone 的路径精确匹配（只命中克隆节点，不再连带吞掉同名模板节点）。
  · material.props：非有限浮点（NaN/Infinity，Python json 会放行）一律不当有效参数；Markdown 数字格式对非有限值不再崩。

用法（python -I -X utf8 D:/4/Unity/工具/wf_pair_diff.py <子命令> ...）：
  ping  同时问两端进程/场景，报告端口可达性；任一端不可达 -> 退出码 2
  pull  --out DIR         从两端各拉 ui.tree 存 oracle_raw.json / replica_raw.json / meta.json
  diff  [--dir DIR | --oracle-raw F --replica-raw G | 不带 = 现拉]
        [--md report.md] [--json report.json] [--spec spec.json] [--alias O=R ...]
        [--filter S] [--targets A,B] [--active-only] [--trim] [--tol-float X]
        [--no-tail-fallback] [--compare-aggregate-text] [--max-rows N]

退出码：0 成功/EQUAL · 1 DIFF · 2 用法/传输/坏 JSON/IO 错误 · 3 PARTIAL 或 UNRESOLVED。
EQUAL 只表示本次捕获里两端探头都报告且可比的字段一致，不代表实机观感/像素验收 PASS。
"""
from __future__ import annotations

import argparse
import concurrent.futures
import datetime
import errno
import fnmatch
import hashlib
import http.client
import json
import math
import os
import re
import socket
import sys
import time
import urllib.error
import urllib.request
from collections import OrderedDict, defaultdict

TOOL_NAME = "wf_pair_diff.py"
TOOL_VERSION = "1.1.1"
META_SCHEMA = "wf-pair-diff/meta/1"
REPORT_SCHEMA = "wf-pair-diff/report/1"
PING_SCHEMA = "wf-pair-diff/ping/1"

EXIT_OK = 0
EXIT_DIFF = 1
EXIT_ERROR = 2
EXIT_PARTIAL = 3

DEFAULT_ORACLE_PORT = 8767
DEFAULT_REPLICA_PORT = 8770
DEFAULT_TIMEOUT = 35.0          # 原版 AgentBridgeProbe.Enqueue 等主线程上限 30 s（HttpTimeoutMs）
DEFAULT_MAX_NODES = 20000       # 原版 UiTree max_nodes 上限 20000
DEFAULT_MAX_DEPTH = 24          # 原版 UiTree max_depth 上限 24
ORACLE_PATH_ANCESTOR_CAP = 8    # 原版 UiNavProbe.PathOfGo：for (i = 0; i < 8 && tr != null; i++)
ORACLE_MAX_NODES = 20000
ORACLE_MAX_DEPTH = 24
DEFAULT_MAX_ROWS = 200
ORACLE_PORT_ENV = "WF_AGENT_PORT"        # 与 E:/warpforge AgentBridgeProbe.cs 的 EnvPort 同名
REPLICA_PORT_ENV = "WF_D4_AGENT_PORT"    # 与 D4 WfReplicaAgent.cs / wf_d4_agent.py 的 EnvPort 同名
REPLICA_TEXT_CAP = 120                   # WfReplicaAgent.Node：text.Length > 120 ? Substring(0,120) : text

SIDES = ("oracle", "replica")


def _env_port(name, default):
    """读端口 env（help 承诺的口径）；未设/空/非整数/越界 → 回落默认端口。CLI --*-port 仍最优先。"""
    raw = os.environ.get(name)
    if raw is None or not raw.strip():
        return default
    try:
        n = int(raw.strip())
    except ValueError:
        return default
    return n if 1 <= n <= 65535 else default
PING_OP = {"oracle": "sys.ping", "replica": "ping"}
PING_FIELDS = {
    "oracle": ("pid", "port", "scene", "fps"),
    "replica": ("pid", "port", "scene", "fps", "frame", "uptime", "recording", "samples"),
}
PROBE_LABEL = {
    "oracle": "AgentBridgeProbe (原版离线 mod, E:/warpforge/05_工具/mod/WfOfflineProbe/Probes/AgentBridgeProbe.cs)",
    "replica": "WfReplicaAgent (D4 Player 原生探针, Unity/MyGame/Assets/CardPresentation/Core/WfReplicaAgent.cs)",
}

# 比较字段（顺序即报告顺序）。名称与 --json 的 counts.by_field / diffs[].field 一致。
# 会话462 第二阶段：D4 探针增量发 screenRect/interactable/raycastTarget/hittable/font/cg.blocksRaycasts/node alpha/
# 规范化 matBase+shader 后，工具直接比两端都报到的值；原版当前 ui.tree 不发的仍是 unavailable（不伪造 diff）。
FIELDS = (
    "active", "visible", "text",
    "fontSize", "fontSizeMin", "fontSizeMax", "fontStyle", "fontAlignment",
    "textColor", "alpha", "interactable", "raycastTarget", "blocksRaycasts",
    "sprite", "rect", "material",
)
STATUSES = ("equal", "diff", "missing_oracle", "missing_replica", "unavailable", "ignored")

# 默认容差（浮点/数组）。整数标量永不套容差。
DEFAULT_TOLERANCES = OrderedDict([
    ("float", 0.0001),                    # 通用浮点标量（未单列类别时的回退）
    ("fontSize", 0.05),                   # fontSize / fontSizeMin / fontSizeMax（TMP 字号单位）
    ("color", 0.00392156862745098),       # 1/255，逐通道 RGBA
    ("alpha", 0.002),
    ("rect", 0.5),                        # 屏幕像素；原版 rect(screen) vs D4 screenRect 才用
    ("material", 0.0005),                 # 材质浮点参数（名称/shader/队列仍严格）
])

# 字段来源/可比性说明：按两端探针源码（会话462：WfReplicaAgent.cs 旧+新键 ; 原版 AgentBridgeProbe.cs / UiNavProbe.cs 现状）。
# 原版侧标“可选/未来”的键当前 AgentBridgeProbe.UiTree 并不发；本工具适配器会容错读取，仅当 raw 真带该键才参与比较。
FIELD_SUPPORT = OrderedDict([
    ("active", {
        "oracle": "ui.tree.active = GameObject.activeInHierarchy",
        "replica": "ui.tree.active = GameObject.activeInHierarchy（D4 activeOnly=false 时也含非激活节点）",
        "comparable": "both",
    }),
    ("visible", {
        "oracle": "ui.tree 不报告 enabled/可见位",
        "replica": "ui.tree.gr.enabled(旧 en) / sr.en / mr.en（组件 enabled；仅对应节点有）",
        "comparable": "oracle_missing",
    }),
    ("text", {
        "oracle": "ui.tree.text：非可点节点=自身 TMP/UI.Text（trim）；可点节点(kind)=子树聚合 AgentTextsOf(go,2)（去重→trim→标题优先重排→' | ' 连接）",
        "replica": "ui.tree.text：节点自身组件里最长的 string text 属性（TMP/Text 等），不 trim，截断上限 120 字符",
        "comparable": "self_only（原版可点节点的聚合文本默认 unavailable/representation；--compare-aggregate-text 可强制比）",
    }),
    ("fontSize", {
        "oracle": "ui.tree 无字号；原版另有只读 ui.tmp 逐节点可取字号（本工具未调用）；可选 raw.font.fontSize 会容错读取",
        "replica": "会话462：ui.tree.font.fontSize（TMP_Text 读 tmp.fontSize；Label 的 TMP 后端读 Label.FontSize；点阵 Label 无字号不发键）",
        "comparable": "replica_reported_then_both_numeric_tol_fontSize",
    }),
    ("fontSizeMin", {
        "oracle": "ui.tree 无；可选 raw.font.fontSizeMin（未来增量探针可补）",
        "replica": "ui.tree.font.fontSizeMin（TMP_Text.fontSizeMin / Label.FontSizeMin）",
        "comparable": "replica_reported_then_both_numeric_tol_fontSize",
    }),
    ("fontSizeMax", {
        "oracle": "ui.tree 无；可选 raw.font.fontSizeMax（未来增量探针可补）",
        "replica": "ui.tree.font.fontSizeMax（TMP_Text.fontSizeMax / Label.FontSizeMax）",
        "comparable": "replica_reported_then_both_numeric_tol_fontSize",
    }),
    ("fontStyle", {
        "oracle": "ui.tree 无；可选 raw.font.fontStyle / fontStyleInt（未来增量探针可补）",
        "replica": "ui.tree.font.fontStyle(+fontStyleInt)（TMPro FontStyles 枚举旗标，规范成 'Bold, UpperCase' 这类字符串）",
        "comparable": "replica_reported_then_both_string_strict",
    }),
    ("fontAlignment", {
        "oracle": "ui.tree 无对齐名；可选 raw.font.alignment（原版 ui.tmp 的 alignment 也是字符串）",
        "replica": "ui.tree.font.alignment(+alignmentInt)（TMPro TextAlignmentOptions 名字，如 Center/TopLeft）",
        "comparable": "replica_reported_then_both_string_strict",
    }),
    ("textColor", {
        "oracle": "ui.tree 不报告颜色；可选 raw.font.color 或 raw.color（未来增量探针可补）",
        "replica": "优先 ui.tree.font.color（TMP_Text.color / Label.color）；无字体明细时退回 gr.color(Graphic.color) 或 sr.color(SpriteRenderer.color)，RGBA r,g,b,a",
        "comparable": "oracle_missing_until_oracle_provides",
    }),
    ("alpha", {
        "oracle": "ui.tree 不报告 alpha；可选 raw.alpha（未来增量探针可补）",
        "replica": "节点级 ui.tree.alpha = 有效 alpha（派生）：CanvasRenderer.GetAlpha()×GetInheritedAlpha()；仅 CanvasGroup 节点退回 cg.alpha。原始 cr.a/cr.ia/cg.a/gr.alpha 仍在 raw",
        "comparable": "oracle_missing_until_oracle_provides",
    }),
    ("interactable", {
        "oracle": "ui.tree.interactable（仅 kind 可点组件节点；UiNavProbe.AgentInteractable 读组件 interactable 原始成员，无则 true）",
        "replica": "会话462：节点级 interactable = 真实可交互态。WindowButton：isActiveAndEnabled&&Interactable&&!absorbOnly&&有 active ImageQuad&&外围 GameWindow 非 Background&&PointerLayer 未被 InputBlocked/InputEnabled 拦截；Selectable(Button/Toggle/Slider/…)：IsActive()&&IsInteractable()（含 CanvasGroup.interactable 传播）。明细 interactableInfo",
        "comparable": "both_report（原版为原始成员，D4 为生效态；非激活/背景窗等的语义差见 interactableInfo）",
    }),
    ("raycastTarget", {
        "oracle": "ui.tree 不报告；可选 raw.raycastTarget 或 raw.gr.raycastTarget（未来增量探针可补）",
        "replica": "会话462：UGUI Graphic 节点原始 Graphic.raycastTarget（节点级同值且 gr.raycastTarget 亦有）；D4 自绘 WindowButton（无 Graphic）节点级 raycastTarget=PointerLayer 真实可命中（active/enabled、有 active ImageQuad、窗非 Background、输入未被全局拦，不看 Interactable）",
        "comparable": "replica_reported_then_both_bool（UGUI=原始位；WindowButton=可命中派生）",
    }),
    ("blocksRaycasts", {
        "oracle": "ui.tree 不报告；可选 raw.blocksRaycasts 或 raw.cg.blocksRaycasts（未来增量探针可补）",
        "replica": "会话462：ui.tree.cg.blocksRaycasts（CanvasGroup.blocksRaycasts 原始位；另有 cg.interactable/enabled/ignoreParentGroups）",
        "comparable": "oracle_missing_until_oracle_provides",
    }),
    ("sprite", {
        "oracle": "ui.tree.sprite = Image.sprite.name 或 SpriteRenderer.sprite.name（仅非 null 才发该键）",
        "replica": "ui.tree.gr.sprite（Image，null 时写 '<null>'）或 sr.sprite（SpriteRenderer）",
        "comparable": "both_reported",
    }),
    ("rect", {
        "oracle": "ui.tree.rect = [x,y,w,h] 屏幕像素、左上原点（RectTransform 四角 TransformPoint→WorldToScreenPoint→Screen.height-maxY，Math.Round）",
        "replica": "会话462：节点级 screenRect = [x,y,w,h] 屏幕像素、左上原点（新增；RectTransform 才发，Overlay/Camera 用最近 Canvas.worldCamera，无 Canvas 回退 Camera.main；非 RectTransform 不发）。旧 rect=[w,h] 等局部量仍在 raw 仅作附带信息，绝不拿来硬比",
        "comparable": "both_reported→tol rect；旧 D4 raw 无 screenRect → unavailable/representation",
    }),
    ("material", {
        "oracle": "ui.tree 不报告材质/着色器/参数（原版另有 booster.bgprobe，仅 'Booster pack Background' Image，不在通用 ui.tree）；可选 raw.material{name,shader,renderQueue,…} 未来可补",
        "replica": "会话462：gr.matBase/shader/queue/kw（原始 gr.mat 仍在）、mr.matBase/shader/queue/inst{baseName,shader,queue,kw,props}、ps.renderer 同类；工具归一成 {name,shader,renderQueue,keywords,props} 并去 ' (Instance)' 后缀，两端都有的键才比",
        "comparable": "oracle_missing_until_oracle_provides；两端都有→只比交集键，名称严格/浮点参数按 material 容差",
    }),
])

CLONE_SUFFIX_RE = re.compile(r"\s*\(\s*clone\s*\)\s*$", re.IGNORECASE)
WS_RUN_RE = re.compile(r"\s+")


# ════════════════════════════════════════════════════════════════════════
# 错误类型
# ════════════════════════════════════════════════════════════════════════
class ToolError(Exception):
    """预期内的失败：带 kind（供退出码/报告），main 打印一行清晰消息并返回 2。"""

    def __init__(self, kind, detail, **extra):
        super().__init__(detail)
        self.kind = kind
        self.detail = detail
        self.extra = extra


class ProbeError(ToolError):
    def __init__(self, kind, detail, port=None, op=None, reachable=False, side=None):
        super().__init__(kind, detail)
        self.port = port
        self.op = op
        self.reachable = reachable
        self.side = side

    def to_dict(self):
        d = {"kind": self.kind, "detail": self.detail, "reachable": self.reachable}
        if self.side is not None:
            d["side"] = self.side
        if self.port is not None:
            d["port"] = self.port
        if self.op is not None:
            d["op"] = self.op
        return d


class RawError(ToolError):
    pass


class SpecError(ToolError):
    pass


# ════════════════════════════════════════════════════════════════════════
# 传输层：两端都是裸 HTTP POST {"op":..., "args":{...}} → 顶层 JSON 对象 {ok:true,...}
# ════════════════════════════════════════════════════════════════════════
_OPENER = urllib.request.build_opener(urllib.request.ProxyHandler({}))   # 直连回环，绕开系统代理


def url_for(port):
    return "http://127.0.0.1:%d/" % int(port)


def _utc_now():
    return datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def _sha256(b):
    return hashlib.sha256(b).hexdigest()


def _is_refused(exc):
    code = getattr(exc, "winerror", None) or getattr(exc, "errno", None)
    if code in (10061, 111, getattr(errno, "ECONNREFUSED", -1)):
        return True
    txt = str(exc).lower()
    return ("refused" in txt) or ("10061" in txt) or ("1225" in txt)


def _is_timeout(exc):
    if isinstance(exc, (socket.timeout, TimeoutError)):
        return True
    txt = str(exc).lower()
    return "timed out" in txt or "timeout" in txt


def post_op(port, op, args=None, timeout=DEFAULT_TIMEOUT):
    """POST 一个 op，返回 (parsed_obj, raw_bytes)。不检查业务 ok；传输/坏 JSON 抛 ProbeError。"""
    data = json.dumps({"op": op, "args": args or {}}, ensure_ascii=False).encode("utf-8")
    req = urllib.request.Request(url_for(port), data=data, headers={"Content-Type": "application/json"}, method="POST")
    try:
        with _OPENER.open(req, timeout=timeout) as resp:
            status = getattr(resp, "status", None) or resp.getcode()
            raw = resp.read()
    except urllib.error.HTTPError as e:
        raise ProbeError("http_status", "HTTP %s %s" % (e.code, e.reason), port=port, op=op, reachable=True)
    except urllib.error.URLError as e:
        reason = e.reason
        if _is_refused(reason) or _is_refused(e):
            raise ProbeError("unreachable", "connection refused (端口无监听：进程未启动 / 探针未监听 / 端口不对): %s" % (reason,),
                             port=port, op=op, reachable=False)
        if _is_timeout(reason) or _is_timeout(e):
            raise ProbeError("timeout", "no response within %.1fs: %s" % (timeout, reason), port=port, op=op, reachable=False)
        raise ProbeError("transport", "network error: %s" % (reason,), port=port, op=op, reachable=False)
    except (socket.timeout, TimeoutError) as e:
        raise ProbeError("timeout", "no response within %.1fs: %s" % (timeout, e), port=port, op=op, reachable=False)
    except http.client.HTTPException as e:
        raise ProbeError("bad_http", "HTTP protocol error: %s: %s" % (type(e).__name__, e), port=port, op=op, reachable=True)
    except (ConnectionError, OSError) as e:
        if _is_refused(e):
            raise ProbeError("unreachable", "connection refused: %s" % (e,), port=port, op=op, reachable=False)
        if _is_timeout(e):
            raise ProbeError("timeout", "no response within %.1fs: %s" % (timeout, e), port=port, op=op, reachable=False)
        raise ProbeError("transport", "network error: %s: %s" % (type(e).__name__, e), port=port, op=op, reachable=False)
    if status != 200:
        raise ProbeError("http_status", "unexpected HTTP status %s" % (status,), port=port, op=op, reachable=True)
    try:
        text = raw.decode("utf-8-sig")
    except UnicodeDecodeError as e:
        raise ProbeError("bad_json", "response is not UTF-8: %s" % (e,), port=port, op=op, reachable=True)
    try:
        obj = json.loads(text)
    except (ValueError, json.JSONDecodeError) as e:
        raise ProbeError("bad_json", "response is not valid JSON: %s; body[:120]=%r" % (e, text[:120]), port=port, op=op, reachable=True)
    if not isinstance(obj, dict):
        raise ProbeError("bad_response", "expected a JSON object at top level, got %s" % type(obj).__name__, port=port, op=op, reachable=True)
    return obj, raw


def ping_side(side, port, timeout):
    """只读 ping。返回记录：reachable=收到 HTTP 200 JSON 对象；ok=该对象 ok:true。"""
    op = PING_OP[side]
    rec = {"side": side, "port": port, "url": url_for(port), "op": op, "reachable": False, "ok": False,
           "elapsed_ms": None, "fields": {}, "raw": None, "error": None}
    t0 = time.perf_counter()
    try:
        obj, _raw = post_op(port, op, {}, timeout)
        rec["elapsed_ms"] = round((time.perf_counter() - t0) * 1000.0, 1)
        rec["reachable"] = True
        rec["raw"] = obj
        if obj.get("ok") is True:
            rec["ok"] = True
            rec["fields"] = OrderedDict((k, obj[k]) for k in PING_FIELDS[side] if k in obj)
        else:
            rec["error"] = {"kind": "probe_error", "detail": "ok=%r error=%r" % (obj.get("ok"), obj.get("error")),
                            "reachable": True, "port": port, "op": op}
    except ProbeError as e:
        rec["elapsed_ms"] = round((time.perf_counter() - t0) * 1000.0, 1)
        rec["reachable"] = e.reachable
        e.side = side
        rec["error"] = e.to_dict()
    return rec


def ping_both(oracle_port, replica_port, timeout):
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as ex:
        fo = ex.submit(ping_side, "oracle", oracle_port, timeout)
        fr = ex.submit(ping_side, "replica", replica_port, timeout)
        return {"oracle": fo.result(), "replica": fr.result()}


def tree_request(side, max_nodes, max_depth):
    """两端 ui.tree 参数名不同（源码确认）：原版 snake_case，复刻 camelCase。"""
    if side == "oracle":
        return "ui.tree", {"max_depth": int(max_depth), "max_nodes": int(max_nodes), "clickable_only": False}
    return "ui.tree", {"filter": "", "activeOnly": False, "max": int(max_nodes), "depth": int(max_depth)}


def fetch_tree(side, port, max_nodes, max_depth, timeout):
    op, args = tree_request(side, max_nodes, max_depth)
    t0 = time.perf_counter()
    obj, raw = post_op(port, op, args, timeout)
    recv = _utc_now()
    elapsed = round((time.perf_counter() - t0) * 1000.0, 1)
    if obj.get("ok") is not True:
        raise ProbeError("probe_error", "probe replied ok=%r error=%r" % (obj.get("ok"), obj.get("error")),
                         port=port, op=op, reachable=True, side=side)
    if not isinstance(obj.get("nodes"), list):
        raise ProbeError("bad_response", "ui.tree reply has no nodes[] array (keys=%s)" % (sorted(obj.keys()),),
                         port=port, op=op, reachable=True, side=side)
    return {"side": side, "port": port, "op": op, "args": args, "obj": obj, "raw_bytes": raw,
            "elapsed_ms": elapsed, "received_utc": recv}


# ════════════════════════════════════════════════════════════════════════
# 小工具
# ════════════════════════════════════════════════════════════════════════
def _as_bool(v):
    return v if isinstance(v, bool) else None


def _as_number(v):
    if isinstance(v, bool) or v is None:
        return None
    if isinstance(v, int):
        return v
    if isinstance(v, float):
        return v if math.isfinite(v) else None
    if isinstance(v, str):
        try:
            s = v.strip()
            if s == "":
                return None
            f = float(s)
            return f if math.isfinite(f) else None
        except ValueError:
            return None
    return None


def _num_list(v):
    if not isinstance(v, (list, tuple)):
        return None
    out = []
    for x in v:
        if isinstance(x, bool) or not isinstance(x, (int, float)):
            return None
        if isinstance(x, float) and not math.isfinite(x):
            return None
        out.append(x)
    return out


def _parse_color(v):
    """接受 [r,g,b,a] 数组或 'r,g,b,a' 字符串 → [float,...]（3 或 4 通道）。"""
    if isinstance(v, (list, tuple)):
        nums = _num_list(v)
        if nums is None or len(nums) not in (3, 4):
            return None
        return [float(x) for x in nums]
    if isinstance(v, str):
        parts = [p for p in re.split(r"[,\s]+", v.strip()) if p != ""]
        if len(parts) not in (3, 4):
            return None
        try:
            out = [float(p) for p in parts]
        except ValueError:
            return None
        return out if all(math.isfinite(x) for x in out) else None
    return None


# ════════════════════════════════════════════════════════════════════════
# 路径规范化（保守）
#   L1「full」           : 分隔符统一 /、每段 trim、连续空白折叠为单空格、去掉段尾 "(Clone)"
#   L2「keep_clone_ws」  : 同上但不删 (Clone)，把后缀规范成 " (Clone)"（用于 L1 撞名时保留模板/克隆体区分）
#   L3「raw」            : 只统一分隔符、去空段，其余原样（最后兜底）
# 同一侧同一 key 命中多个节点 → ambiguous，不按出现顺序猜配。
# ════════════════════════════════════════════════════════════════════════
def _norm_opts(strip_clone=True, collapse_whitespace=True):
    return {"strip_clone": bool(strip_clone), "collapse_whitespace": bool(collapse_whitespace)}


def _ws(s, collapse):
    return WS_RUN_RE.sub(" ", s) if collapse else s


def _path_segments_unified(path):
    p = (path or "").replace("\\", "/").strip()
    return [seg for seg in p.split("/") if seg.strip() != ""]


def norm_level_full(path, nopts):
    segs = []
    for seg in _path_segments_unified(path):
        s = _ws(seg.strip(), nopts["collapse_whitespace"])
        if nopts["strip_clone"]:
            s2 = CLONE_SUFFIX_RE.sub("", s).strip()
            if s2 != "":
                s = s2
        segs.append(s)
    return "/".join(segs)


def norm_level_keepclone_ws(path, nopts):
    segs = []
    for seg in _path_segments_unified(path):
        s = _ws(seg.strip(), nopts["collapse_whitespace"])
        s = CLONE_SUFFIX_RE.sub(" (Clone)", s)
        segs.append(s)
    return "/".join(segs)


def norm_level_raw(path, _nopts):
    return "/".join(_path_segments_unified(path))


def full_norm(path, nopts):
    return norm_level_full(path, nopts)


def _had_clone_suffix(name):
    return bool(CLONE_SUFFIX_RE.search(name or ""))


def _assign_keys(nodes, levels, nopts):
    """levels: [(name, fn)]；结果写回 node: key/key_level 或 ambiguous_key/ambiguous_group。"""
    good, bad = [], []
    for n in nodes:
        if not (n.get("path") or "").strip():
            n["key"] = None
            n["key_level"] = None
            n["ambiguous_key"] = "<no_path>"
            n["ambiguous_group"] = 1
            bad.append(n)
        else:
            good.append(n)
    out = []

    def rec(group, li):
        buckets = OrderedDict()
        lname, lfn = levels[li]
        for n in group:
            buckets.setdefault(lfn(n["path"], nopts), []).append(n)
        for k, g in buckets.items():
            if len(g) == 1:
                n = g[0]
                n["key"] = k
                n["key_level"] = lname
                n["ambiguous_key"] = None
                n["ambiguous_group"] = 0
                out.append(n)
            elif li + 1 < len(levels):
                rec(g, li + 1)
            else:
                for n in g:
                    n["key"] = None
                    n["key_level"] = None
                    n["ambiguous_key"] = k
                    n["ambiguous_group"] = len(g)
                    out.append(n)

    if good:
        rec(good, 0)
    return out + bad


def _make_levels(nopts):
    if nopts["strip_clone"]:
        return [("full_normalized", norm_level_full), ("keep_clone_ws", norm_level_keepclone_ws), ("raw", norm_level_raw)]
    return [("keep_clone_ws", norm_level_keepclone_ws), ("raw", norm_level_raw)]


# ════════════════════════════════════════════════════════════════════════
# 适配器：两端 ui.tree 原始节点 → 公共节点模型（字段名按各自源码；读不到的保持 None）
# ════════════════════════════════════════════════════════════════════════
# ──────────────────────── 会话462 新字段的归一化小工具 ────────────────────────
_FONT_STYLE_NAMES = [(1, "Bold"), (2, "Italic"), (4, "Underline"), (8, "LowerCase"), (16, "UpperCase"),
                     (32, "SmallCaps"), (64, "Strikethrough"), (128, "Superscript"), (256, "Subscript"), (512, "Highlight")]
_FONT_STYLE_CANON = {"normal": "Normal"}
for _bit, _nm in _FONT_STYLE_NAMES:
    _FONT_STYLE_CANON[_nm.casefold()] = _nm

# TMPro TextAlignmentOptions 官方枚举值（本仓库 PackageCache com.unity.ugui TMP_Text.cs / 反编译 TextAlignmentOptions.cs 均核对）。
# D4 探针对同一枚举同时发 alignment(名字) 与 alignmentInt(整数)；可选原版 raw 若只给 alignmentInt，必须按同一张表归一成枚举名，
# 否则 "514" 与 "Center" 会被逐字比成假 diff。
_ALIGNMENT_NAMES = {
    257: "TopLeft", 258: "Top", 260: "TopRight", 264: "TopJustified", 272: "TopFlush", 288: "TopGeoAligned",
    513: "Left", 514: "Center", 516: "Right", 520: "Justified", 528: "Flush", 544: "CenterGeoAligned",
    1025: "BottomLeft", 1026: "Bottom", 1028: "BottomRight", 1032: "BottomJustified", 1040: "BottomFlush", 1056: "BottomGeoAligned",
    2049: "BaselineLeft", 2050: "Baseline", 2052: "BaselineRight", 2056: "BaselineJustified", 2064: "BaselineFlush", 2080: "BaselineGeoAligned",
    4097: "MidlineLeft", 4098: "Midline", 4100: "MidlineRight", 4104: "MidlineJustified", 4112: "MidlineFlush", 4128: "MidlineGeoAligned",
    8193: "CaplineLeft", 8194: "Capline", 8196: "CaplineRight", 8200: "CaplineJustified", 8208: "CaplineFlush", 8224: "CaplineGeoAligned",
    65535: "Converted",
}


def _norm_font_style(v):
    """TMPro FontStyles（[Flags]）→ 规范字符串 'Normal' / 'Bold, UpperCase' …；int 位掩码或枚举名串都收。"""
    if v is None or isinstance(v, bool):
        return None
    if isinstance(v, float) and v.is_integer():
        v = int(v)
    if isinstance(v, int):
        if v == 0:
            return "Normal"
        names = [nm for bit, nm in _FONT_STYLE_NAMES if v & bit]
        return ", ".join(names) if names else str(v)
    if isinstance(v, str):
        sv = v.strip()
        if not sv:
            return None
        if re.fullmatch(r"-?\d+", sv):
            return _norm_font_style(int(sv))
        parts = [p.strip() for p in re.split(r"[,|]", sv) if p.strip()]
        mapped = []
        unknown = False
        for p in parts:
            c = _FONT_STYLE_CANON.get(p.casefold())
            if c is None:
                unknown = True
                mapped.append(p)
            else:
                mapped.append(c)
        if unknown:
            return ", ".join(mapped)
        if mapped == ["Normal"]:
            return "Normal"
        present = set(m for m in mapped if m != "Normal")
        ordered = [nm for _bit, nm in _FONT_STYLE_NAMES if nm in present]
        return ", ".join(ordered) if ordered else "Normal"
    return None


def _norm_alignment(v):
    """TextAlignmentOptions → 官方枚举名。接受枚举名字符串（原样去空白）、整数/整值浮点/数字串（查 _ALIGNMENT_NAMES）。
    未知数值保留十进制串（两端都未知数值仍可相等；与名字无法互证时按 diff 暴露，不猜）。"""
    if isinstance(v, bool) or v is None:
        return None
    if isinstance(v, str):
        s = v.strip()
        if not s:
            return None
        if re.fullmatch(r"-?\d+", s):
            return _ALIGNMENT_NAMES.get(int(s), s)
        return s
    if isinstance(v, (int, float)):
        if isinstance(v, float):
            if not math.isfinite(v) or not v.is_integer():
                return None
            v = int(v)
        return _ALIGNMENT_NAMES.get(v, str(v))
    return None


def _norm_mat_name(v):
    """材质实例名归一：去掉 Unity 的 ' (Instance)' 后缀（与 D4 ShellRuntimeProbe.StripInstance / 探针 matBase 同口径）。"""
    if not isinstance(v, str):
        return None
    s = v.strip()
    if s in ("", "<null>"):
        return None
    tag = " (Instance)"
    while len(s) > len(tag) and s.endswith(tag):
        s = s[:-len(tag)]
    return s or None


def _norm_keywords(v):
    if v is None:
        return None
    if isinstance(v, str):
        parts = [p.strip() for p in v.split(",") if p.strip()]
    elif isinstance(v, (list, tuple)):
        parts = [str(p).strip() for p in v if str(p).strip()]
    else:
        return None
    return sorted(set(parts))


def _prop_list_ok(x):
    """材质参数数组值：只收 数值(有限)/字符串 的平铺列表；NaN/±Infinity（Python json 默认放行的非标准字面量）不是有效参数值。"""
    for y in x:
        if isinstance(y, bool):
            return False
        if isinstance(y, (int, float)):
            if isinstance(y, float) and not math.isfinite(y):
                return False
        elif not isinstance(y, str):
            return False
    return True


def _norm_props(v):
    if not isinstance(v, dict):
        return None
    out = {}
    for k in sorted(v.keys(), key=lambda x: str(x)):
        x = v[k]
        if isinstance(x, bool):
            out[str(k)] = x
        elif isinstance(x, int):
            out[str(k)] = x
        elif isinstance(x, float):
            if math.isfinite(x):
                out[str(k)] = x
        elif isinstance(x, str):
            out[str(k)] = x.strip()
        elif isinstance(x, list) and _prop_list_ok(x):
            out[str(k)] = list(x)
    return out or None


def _canon_material_from_gr(gr):
    if not isinstance(gr, dict):
        return None
    out = OrderedDict()
    name = _norm_mat_name(gr.get("matBase")) or _norm_mat_name(gr.get("mat")) or _norm_mat_name(gr.get("materialName")) or _norm_mat_name(gr.get("name"))
    if name:
        out["name"] = name
    sh = _clean_name(gr.get("shader")) or _clean_name(gr.get("shaderName"))
    if sh:
        out["shader"] = sh
    q = gr.get("renderQueue") if "renderQueue" in gr else gr.get("queue")
    if q is not None and not isinstance(q, bool):
        qn = _as_number(q)
        if qn is not None:
            out["renderQueue"] = int(qn)
    kw = _norm_keywords(gr.get("keywords") if "keywords" in gr else gr.get("kw"))
    if kw is not None:
        out["keywords"] = kw
    props = _norm_props(gr.get("props"))
    if props is not None:
        out["props"] = props
    return out or None


def _canon_material_from_renderer(mr):
    if not isinstance(mr, dict):
        return None
    inst = mr.get("inst") if isinstance(mr.get("inst"), dict) else {}
    out = OrderedDict()
    name = (_norm_mat_name(mr.get("matBase")) or _norm_mat_name(mr.get("mat")) or _norm_mat_name(mr.get("name"))
            or _norm_mat_name(inst.get("baseName")) or _norm_mat_name(inst.get("name")))
    if name:
        out["name"] = name
    sh = _clean_name(mr.get("shader")) or _clean_name(inst.get("shader"))
    if sh:
        out["shader"] = sh
    q = None
    for src in (mr, inst):
        for k in ("renderQueue", "queue"):
            if k in src and src.get(k) is not None and not isinstance(src.get(k), bool):
                qn = _as_number(src.get(k))
                if qn is not None:
                    q = int(qn)
                    break
        if q is not None:
            break
    if q is not None:
        out["renderQueue"] = q
    kw = _norm_keywords(inst.get("kw") if "kw" in inst else mr.get("kw"))
    if kw is not None:
        out["keywords"] = kw
    props = _norm_props(inst.get("props") if "props" in inst else mr.get("props"))
    if props is not None:
        out["props"] = props
    return out or None


def _canon_material_dict(m):
    """把可选 raw.material（字符串或 dict）规范成与 D4 探针 matBase/shader/queue 同一套键：name/shader/renderQueue/keywords/props。"""
    if isinstance(m, str):
        nm = _norm_mat_name(m)
        return {"name": nm} if nm else None
    if not isinstance(m, dict):
        return None
    out = OrderedDict()
    name = None
    for k in ("baseName", "matBase", "materialName", "graphic_material", "name", "mat"):
        if k in m:
            name = _norm_mat_name(m.get(k))
            if name:
                break
    if name:
        out["name"] = name
    sh = _clean_name(m.get("shader")) or _clean_name(m.get("shaderName"))
    if sh:
        out["shader"] = sh
    q = m.get("renderQueue") if "renderQueue" in m else m.get("queue")
    if q is not None and not isinstance(q, bool):
        qn = _as_number(q)
        if qn is not None:
            out["renderQueue"] = int(qn)
    kw = _norm_keywords(m.get("keywords") if "keywords" in m else m.get("kw"))
    if kw is not None:
        out["keywords"] = kw
    props = _norm_props(m.get("props"))
    if props is not None:
        out["props"] = props
    return out or None


def _font_dict(raw):
    f = raw.get("font") if isinstance(raw, dict) else None
    return f if isinstance(f, dict) else {}


def _font_num(fd, raw, allow_flat, names):
    for src in ((fd, raw) if allow_flat else (fd,)):
        for k in names:
            if isinstance(src, dict) and k in src:
                v = _as_number(src.get(k))
                if v is not None:
                    return v
    return None


def _extract_font(raw, replica):
    """读 raw.font（D4 新探针/可选未来原版）＋可选的扁平 fontSize 旧扩展键（仅通用浮点自测/向后兼容）。
    读不到的键返回 None（不发不猜）。字体颜色只认 font.color/fontColor，不把 Graphic.color 混进来（那是文本节点退化色）。"""
    fd = _font_dict(raw)
    allow_flat = True
    out = {}
    out["font_size"] = _font_num(fd, raw, allow_flat, ("fontSize",))
    out["font_size_min"] = _font_num(fd, raw, allow_flat, ("fontSizeMin",))
    out["font_size_max"] = _font_num(fd, raw, allow_flat, ("fontSizeMax",))
    fs = None
    for src in (fd, raw):
        if "fontStyleInt" in src and src.get("fontStyleInt") is not None:
            fs = _norm_font_style(src.get("fontStyleInt"))
            if fs is not None:
                break
        if "fontStyle" in src and src.get("fontStyle") is not None:
            fs = _norm_font_style(src.get("fontStyle"))
            if fs is not None:
                break
    out["font_style"] = fs
    al = None
    for src in (fd, raw):
        if "alignment" in src and src.get("alignment") is not None:
            al = _norm_alignment(src.get("alignment"))
            if al is not None:
                break
        if "fontAlignment" in src and src.get("fontAlignment") is not None:
            al = _norm_alignment(src.get("fontAlignment"))
            if al is not None:
                break
    if al is None:
        for src in (fd, raw):
            if "alignmentInt" in src and src.get("alignmentInt") is not None:
                al = _norm_alignment(src.get("alignmentInt"))
                if al is not None:
                    break
    out["font_alignment"] = al
    fc = None
    if "color" in fd and fd.get("color") is not None:
        fc = _parse_color(fd.get("color"))
    if fc is None and "fontColor" in raw and raw.get("fontColor") is not None:
        fc = _parse_color(raw.get("fontColor"))
    out["font_color"] = fc
    out["font_backend"] = fd.get("backend") if isinstance(fd.get("backend"), str) else None
    out["font_asset"] = fd.get("fontAsset") if isinstance(fd.get("fontAsset"), str) else (fd.get("asset") if isinstance(fd.get("asset"), str) else None)
    out["font_present"] = bool(fd)
    return out


def adapt_oracle_node(raw, idx):
    """原版 AgentBridgeProbe.UiTree 节点（当前真实只发 id,path,name,depth,active,[kind,interactable],text?,sprite?,rect?）：
    font/color/alpha/visible/material/raycastTarget/blocksRaycasts 当前不发；适配器容错读取未来增量探针的可选 raw.font / raw.material /
    raw.raycastTarget / raw.cg.blocksRaycasts / raw.alpha / raw.color（或对称的 raw.gr），仅真带键才参与比较，绝不猜。"""
    if not isinstance(raw, dict):
        return None
    name = raw.get("name") if isinstance(raw.get("name"), str) else ""
    path = raw.get("path") if isinstance(raw.get("path"), str) else ""
    depth = raw.get("depth") if isinstance(raw.get("depth"), int) and not isinstance(raw.get("depth"), bool) else None
    kind = raw.get("kind") if isinstance(raw.get("kind"), str) and raw.get("kind") else None
    text = raw.get("text") if isinstance(raw.get("text"), str) else None
    sprite_reported = isinstance(raw.get("sprite"), str)
    rect = _num_list(raw.get("rect"))
    if rect is None or len(rect) != 4:
        rect = _num_list(raw.get("screenRect"))
        if rect is not None and len(rect) != 4:
            rect = None
    gr_raw = raw.get("gr") if isinstance(raw.get("gr"), dict) else None
    cg_raw = raw.get("cg") if isinstance(raw.get("cg"), dict) else None
    cr_raw = raw.get("cr") if isinstance(raw.get("cr"), dict) else None
    fi = _extract_font(raw, replica=False)
    color, color_src = fi["font_color"], ("font.color" if fi["font_color"] is not None else None)
    if color is None:
        color = _parse_color(raw.get("color"))
        if color is not None:
            color_src = "color"
    if color is None and gr_raw is not None:
        color = _parse_color(gr_raw.get("color"))
        if color is not None:
            color_src = "gr.color"
    alpha = _as_number(raw.get("alpha"))
    if alpha is None and cr_raw is not None:
        a = _as_number(cr_raw.get("a")); ia = _as_number(cr_raw.get("ia"))
        if a is not None and ia is not None:
            alpha = a * ia
        elif a is not None:
            alpha = a
    ray = _as_bool(raw.get("raycastTarget"))
    if ray is None and gr_raw is not None:
        ray = _as_bool(gr_raw.get("raycastTarget"))
    blocks = _as_bool(raw.get("blocksRaycasts"))
    if blocks is None and cg_raw is not None:
        blocks = _as_bool(cg_raw.get("blocksRaycasts"))
    mat = _oracle_material(raw)
    return {
        "side": "oracle", "index": idx, "name": name, "path": path, "depth": depth,
        "active": _as_bool(raw.get("active")),
        "visible": _as_bool(raw.get("visible")) if _as_bool(raw.get("visible")) is not None else _as_bool(raw.get("enabled")),
        "text": text,
        "text_mode": "aggregate_subtree" if kind else "self",
        "kind": kind,
        "font_size": fi["font_size"], "font_size_min": fi["font_size_min"], "font_size_max": fi["font_size_max"],
        "font_style": fi["font_style"], "font_alignment": fi["font_alignment"],
        "font_backend": fi["font_backend"], "font_asset": fi["font_asset"],
        "color": color,
        "color_source": color_src,
        "alpha": alpha,
        "alpha_detail": None,
        "interactable": _as_bool(raw.get("interactable")),
        "raycast_target": ray,
        "blocks_raycasts": blocks,
        "hittable": _as_bool(raw.get("hittable")),
        "sprite": raw.get("sprite") if sprite_reported else None,
        "sprite_reported": sprite_reported,
        "rect_screen": rect,
        "rect_local": None,
        "rect_repr": "screen_px_top_left" if rect is not None else "none",
        "material": mat,
        "id": raw.get("id") if isinstance(raw.get("id"), str) else None,
        "key": None, "key_level": None, "ambiguous_key": None, "ambiguous_group": 0,
    }


def _clean_name(v):
    return v if isinstance(v, str) and v not in ("", "<null>") else None


def _oracle_material(raw):
    if "material" in raw and raw.get("material") is not None:
        c = _canon_material_dict(raw.get("material"))
        if c:
            return c
    gr = raw.get("gr") if isinstance(raw.get("gr"), dict) else None
    if gr is not None:
        c = _canon_material_from_gr(gr)
        if c:
            return c
    mr = raw.get("mr") if isinstance(raw.get("mr"), dict) else None
    if mr is not None:
        c = _canon_material_from_renderer(mr)
        if c:
            return c
    return None


def _replica_material(raw, gr, mr, ps):
    """D4 新/旧 raw → 规范材质值（只含 {name,shader,renderQueue,keywords,props} 中真实可读到的键）。
    Graphic 优先（gr.matBase/shader/queue/kw）；其次显式 material dict/str（可选扩展）；再 MeshRenderer / ParticleSystemRenderer（mr/ps.renderer）。
    名称去 ' (Instance)'：旧 raw 的 gr.mat='UI' 仍归一为 {'name':'UI'}。"""
    if isinstance(gr, dict):
        c = _canon_material_from_gr(gr)
        if c:
            return c
    if raw.get("material") is not None:
        c = _canon_material_dict(raw.get("material"))
        if c:
            return c
    if isinstance(mr, dict):
        c = _canon_material_from_renderer(mr)
        if c:
            return c
    if isinstance(ps, dict) and isinstance(ps.get("renderer"), dict):
        c = _canon_material_from_renderer(ps.get("renderer"))
        if c:
            return c
    return None


def adapt_replica_node(raw, idx):
    """D4 WfReplicaAgent.Node（会话461 旧键 + 会话462 新键，向后兼容）：
    旧：name,path,active,lp/le/ls,[ap/sd/rect],c[],text?,gr{en,color,sprite?,mat},cr{a,ia,color},cg{a},mr{...},sr{...},ps,anim,src。
    新：screenRect?（RectTransform 屏幕 px 左上）、gr.{enabled,alpha,raycastTarget,matBase,shader,queue,kw}、cr.effectiveAlpha、
        cg.{enabled,interactable,blocksRaycasts,ignoreParentGroups}、节点 alpha、interactable(+interactableInfo)、raycastTarget/hittable/raycastSource、
        font{...}（TMP_Text/Label）。
    只把真实存在的键读进来；没有的一律 None（不说成 0/false）。"""
    if not isinstance(raw, dict):
        return None
    name = raw.get("name") if isinstance(raw.get("name"), str) else ""
    path = raw.get("path") if isinstance(raw.get("path"), str) else ""
    depth = raw.get("depth") if isinstance(raw.get("depth"), int) and not isinstance(raw.get("depth"), bool) else None
    if depth is None and path:
        depth = len([s for s in path.replace("\\", "/").split("/") if s != ""]) - 1
    comps = raw.get("c") if isinstance(raw.get("c"), list) else []
    comps = [c for c in comps if isinstance(c, str)]
    text = raw.get("text") if isinstance(raw.get("text"), str) else None
    gr = raw.get("gr") if isinstance(raw.get("gr"), dict) else None
    cr = raw.get("cr") if isinstance(raw.get("cr"), dict) else None
    cg = raw.get("cg") if isinstance(raw.get("cg"), dict) else None
    mr = raw.get("mr") if isinstance(raw.get("mr"), dict) else None
    sr = raw.get("sr") if isinstance(raw.get("sr"), dict) else None
    ps = raw.get("ps") if isinstance(raw.get("ps"), dict) else None

    fi = _extract_font(raw, replica=True)
    color, color_src = None, None
    if fi["font_color"] is not None:
        color, color_src = fi["font_color"], "font.color"
    elif gr is not None and "color" in gr:
        color = _parse_color(gr.get("color"))
        color_src = "gr.color" if color is not None else None
    elif sr is not None and "color" in sr:
        color = _parse_color(sr.get("color"))
        color_src = "sr.color" if color is not None else None

    sprite_reported, sprite = False, None
    if gr is not None and "sprite" in gr:
        sprite_reported = True
        s = gr.get("sprite")
        sprite = None if s in (None, "<null>") else str(s)
    elif sr is not None and "sprite" in sr:
        sprite_reported = True
        s = sr.get("sprite")
        sprite = None if s in (None, "<null>") else str(s)

    cr_a = _as_number(cr.get("a")) if cr is not None else None
    cr_ia = _as_number(cr.get("ia")) if cr is not None else None
    cg_a = _as_number(cg.get("a")) if cg is not None else None
    raw_alpha = _as_number(raw.get("alpha"))
    if raw_alpha is not None:
        alpha = raw_alpha
    elif cr_a is not None and cr_ia is not None:
        alpha = cr_a * cr_ia          # 旧 raw 无节点 alpha 时按同一有效 alpha 口径合成（cr.a×cr.ia）；仅 cr.a 时仍同旧行为
    elif cr_a is not None:
        alpha = cr_a
    elif cg_a is not None:
        alpha = cg_a
    else:
        alpha = None
    alpha_detail = None
    if cr_a is not None or cr_ia is not None or cg_a is not None or raw_alpha is not None:
        alpha_detail = {k: v for k, v in (("node_alpha_effective", raw_alpha), ("cr_a", cr_a), ("cr_ia", cr_ia), ("cg_a", cg_a)) if v is not None}

    visible, visible_src = None, None
    for src_name, dct, keys in (("gr.en", gr, ("en", "enabled")), ("sr.en", sr, ("en",)), ("mr.en", mr, ("en",))):
        if dct is not None:
            b = None
            for k in keys:
                b = _as_bool(dct.get(k))
                if b is not None:
                    break
            if b is not None:
                visible, visible_src = b, src_name
                break

    rect_local = {}
    for rk, ok in (("rect", "size_wh"), ("ap", "anchoredPosition"), ("sd", "sizeDelta"),
                   ("ls", "localScale"), ("lp", "localPosition"), ("le", "localEulerAngles")):
        if rk in raw and raw[rk] is not None:
            rect_local[ok] = raw[rk]
    rect_screen = _num_list(raw.get("screenRect"))
    if rect_screen is None or len(rect_screen) != 4:
        rect_screen = _num_list(raw.get("rectScreen"))
        if rect_screen is not None and len(rect_screen) != 4:
            rect_screen = None

    material = _replica_material(raw, gr, mr, ps)
    ray = _as_bool(raw.get("raycastTarget"))
    if ray is None and gr is not None:
        ray = _as_bool(gr.get("raycastTarget"))
    blocks = _as_bool(raw.get("blocksRaycasts"))
    if blocks is None and cg is not None:
        blocks = _as_bool(cg.get("blocksRaycasts"))

    return {
        "side": "replica", "index": idx, "name": name, "path": path, "depth": depth,
        "active": _as_bool(raw.get("active")),
        "visible": visible,
        "visible_source": visible_src,
        "text": text,
        "text_mode": "self",
        "kind": None,
        "font_size": fi["font_size"], "font_size_min": fi["font_size_min"], "font_size_max": fi["font_size_max"],
        "font_style": fi["font_style"], "font_alignment": fi["font_alignment"],
        "font_backend": fi["font_backend"], "font_asset": fi["font_asset"],
        "color": color,
        "color_source": color_src,
        "alpha": alpha,
        "alpha_detail": alpha_detail,
        "interactable": _as_bool(raw.get("interactable")),
        "interactable_info": raw.get("interactableInfo") if isinstance(raw.get("interactableInfo"), dict) else None,
        "raycast_target": ray,
        "raycast_source": raw.get("raycastSource") if isinstance(raw.get("raycastSource"), str) else None,
        "hittable": _as_bool(raw.get("hittable")),
        "blocks_raycasts": blocks,
        "sprite": sprite,
        "sprite_reported": sprite_reported,
        "rect_screen": rect_screen,
        "rect_local": rect_local or None,
        "rect_repr": "screen_px" if rect_screen is not None else ("local_units_only" if rect_local else "none"),
        "material": material,
        "components": comps,
        "id": raw.get("id") if isinstance(raw.get("id"), str) else None,
        "key": None, "key_level": None, "ambiguous_key": None, "ambiguous_group": 0,
    }


def adapt_nodes(side, obj, warnings):
    raw_nodes = obj.get("nodes") if isinstance(obj, dict) else None
    if not isinstance(raw_nodes, list):
        raise RawError("bad_raw", "%s raw: nodes[] missing or not a list" % side)
    adapter = adapt_oracle_node if side == "oracle" else adapt_replica_node
    out, skipped = [], 0
    for i, raw in enumerate(raw_nodes):
        n = adapter(raw, i)
        if n is None:
            skipped += 1
            continue
        out.append(n)
    if skipped:
        warnings.append("%s raw nodes 中有 %d 个不是 JSON 对象，已跳过" % (side, skipped))
    return out


# ════════════════════════════════════════════════════════════════════════
# Spec / 配置
# ════════════════════════════════════════════════════════════════════════
def _truthy_bool(v, what):
    if not isinstance(v, bool):
        raise SpecError("bad_spec", "%s must be true/false, got %r" % (what, v))
    return v


def _load_json_file(path, kind, what):
    try:
        with open(path, "rb") as f:
            data = f.read()
    except OSError as e:
        raise kind("io_error", "cannot read %s %s: %s" % (what, path, e))
    try:
        return json.loads(data.decode("utf-8-sig"))
    except (UnicodeDecodeError, ValueError, json.JSONDecodeError) as e:
        raise kind("bad_json", "%s %s is not valid JSON: %s" % (what, path, e))


def load_spec(path):
    if not path:
        return {}, []
    spec = _load_json_file(path, SpecError, "spec")
    if not isinstance(spec, dict):
        raise SpecError("bad_spec", "spec top level must be a JSON object")
    return spec, []


def _compile_ignore_rules(raw_rules, nopts):
    if raw_rules is None:
        return []
    if not isinstance(raw_rules, list):
        raise SpecError("bad_spec", "spec.ignore must be a list")
    rules = []
    for i, r in enumerate(raw_rules):
        if not isinstance(r, dict):
            raise SpecError("bad_spec", "spec.ignore[%d] must be an object" % i)
        rid = r.get("id") if isinstance(r.get("id"), str) and r.get("id") else "ignore[%d]" % i
        sels = [k for k in ("path", "path_glob", "path_contains") if k in r]
        if len(sels) != 1:
            raise SpecError("bad_spec", "spec.ignore[%d] needs exactly one of path / path_glob / path_contains" % i)
        sel = sels[0]
        pat_raw = r.get(sel)
        if not isinstance(pat_raw, str) or pat_raw == "":
            raise SpecError("bad_spec", "spec.ignore[%d].%s must be a non-empty string" % (i, sel))
        clone_specific = False
        if sel == "path":
            # 显式写了 "(Clone)" 后缀（任一段）的 path 规则按「保留 Clone」的 L2 形态精确匹配：
            # 否则 full_norm 会把规则里的 (Clone) 抹掉，连带命中同名模板节点 → 吞掉模板的真差异。
            clone_specific = _pattern_explicit_clone(pat_raw)
            pat = norm_level_keepclone_ws(pat_raw, nopts) if clone_specific else full_norm(pat_raw, nopts)
        elif sel == "path_glob":
            pat = pat_raw.replace("\\", "/").strip()
        else:
            pat = pat_raw.replace("\\", "/")
        fraw = r.get("field", "*")
        if isinstance(fraw, str):
            fields = [fraw]
        elif isinstance(fraw, list) and fraw and all(isinstance(x, str) for x in fraw):
            fields = list(fraw)
        else:
            raise SpecError("bad_spec", "spec.ignore[%d].field must be '*' or a field name or a list of names" % i)
        for f in fields:
            if f != "*" and f not in FIELDS:
                raise SpecError("bad_spec", "spec.ignore[%d].field unknown %r; allowed: * or %s" % (i, f, ", ".join(FIELDS)))
        if "*" in fields:
            fields = ["*"]
        side = r.get("side", "both")
        if side not in ("oracle", "replica", "both"):
            raise SpecError("bad_spec", "spec.ignore[%d].side must be oracle/replica/both" % i)
        reason = r.get("reason") if isinstance(r.get("reason"), str) and r.get("reason") else "(spec 未写 reason)"
        rules.append({"id": rid, "selector": sel, "pattern": pat, "raw_pattern": pat_raw, "fields": fields,
                      "side": side, "reason": reason, "clone_specific": clone_specific,
                      "_hits_nodes": 0, "_hits_fields": 0, "_hits_by_field": {}})
    return rules


def build_config(args):
    """读 spec + CLI 覆盖 → cfg（含规范、容差、别名、忽略规则、文本策略、筛选）。"""
    spec, warnings = load_spec(getattr(args, "spec", None))
    allowed_top = {"tolerances", "normalize", "alias", "ignore", "text", "tail_fallback", "description", "$schema", "comment"}
    for k in spec:
        if k not in allowed_top:
            warnings.append("spec 未识别键 %r 已忽略" % k)

    # tolerances
    tolerances = OrderedDict(DEFAULT_TOLERANCES)
    explicit_tol = set()
    if "tolerances" in spec:
        if not isinstance(spec["tolerances"], dict):
            raise SpecError("bad_spec", "spec.tolerances must be an object")
        for k, v in spec["tolerances"].items():
            if k not in tolerances:
                warnings.append("spec.tolerances 未识别键 %r 已忽略（可用：%s）" % (k, ", ".join(tolerances.keys())))
                continue
            if isinstance(v, bool) or not isinstance(v, (int, float)) or not math.isfinite(float(v)) or float(v) < 0:
                raise SpecError("bad_spec", "spec.tolerances.%s must be a non-negative number" % k)
            tolerances[k] = float(v)
            explicit_tol.add(k)
    if getattr(args, "tol_float", None) is not None:
        x = float(args.tol_float)
        tolerances["float"] = x
        # 通用浮点旋钮：未在 spec.tolerances 单独指定的标量浮点类别跟随 --tol-float
        for k in ("fontSize", "alpha", "material"):
            if k not in explicit_tol:
                tolerances[k] = x

    # normalize
    nopts = _norm_opts(True, True)
    if "normalize" in spec:
        nz = spec["normalize"]
        if not isinstance(nz, dict):
            raise SpecError("bad_spec", "spec.normalize must be an object")
        for k in nz:
            if k not in ("strip_clone", "collapse_whitespace"):
                warnings.append("spec.normalize 未识别键 %r 已忽略" % k)
        if "strip_clone" in nz:
            nopts["strip_clone"] = _truthy_bool(nz["strip_clone"], "spec.normalize.strip_clone")
        if "collapse_whitespace" in nz:
            nopts["collapse_whitespace"] = _truthy_bool(nz["collapse_whitespace"], "spec.normalize.collapse_whitespace")
    if getattr(args, "no_strip_clone", False):
        nopts["strip_clone"] = False

    # text policy
    trim = False
    compare_aggregate = False
    if "text" in spec:
        tx = spec["text"]
        if not isinstance(tx, dict):
            raise SpecError("bad_spec", "spec.text must be an object")
        for k in tx:
            if k not in ("trim", "compare_aggregate"):
                warnings.append("spec.text 未识别键 %r 已忽略" % k)
        if "trim" in tx:
            trim = _truthy_bool(tx["trim"], "spec.text.trim")
        if "compare_aggregate" in tx:
            compare_aggregate = _truthy_bool(tx["compare_aggregate"], "spec.text.compare_aggregate")
    if getattr(args, "trim", False):
        trim = True
    if getattr(args, "compare_aggregate_text", False):
        compare_aggregate = True

    tail_fallback = True
    if "tail_fallback" in spec:
        tail_fallback = _truthy_bool(spec["tail_fallback"], "spec.tail_fallback")
    if getattr(args, "no_tail_fallback", False):
        tail_fallback = False

    # aliases: oracle normalized key -> replica normalized key
    #   exact : "A/B=C/D"（或 spec alias {"A/B":"C/D"}）
    #   prefix: "A/*=C/*"（或 spec alias {"A/*":"C/*"}）→ oracle 键为 A 或以 "A/" 开头时把前缀 A 换成 C（最长前缀优先）
    aliases = OrderedDict()
    prefix_aliases = OrderedDict()

    def add_alias(src_raw, dst_raw, origin, reason=""):
        if not isinstance(src_raw, str) or not isinstance(dst_raw, str) or not src_raw.strip() or not dst_raw.strip():
            raise SpecError("bad_spec", "alias entries need non-empty oracle/replica path strings")
        s_raw, d_raw = src_raw.strip(), dst_raw.strip()
        s_pre = s_raw.endswith("/*") or s_raw.endswith("\\*")
        d_pre = d_raw.endswith("/*") or d_raw.endswith("\\*")
        if s_pre != d_pre:
            raise SpecError("bad_spec", "prefix alias needs '/*' on BOTH sides: %r -> %r" % (src_raw, dst_raw))
        store = prefix_aliases if s_pre else aliases
        if s_pre:
            s_raw, d_raw = s_raw[:-2].rstrip("/\\"), d_raw[:-2].rstrip("/\\")
            if not s_raw.strip() or not d_raw.strip():
                raise SpecError("bad_spec", "prefix alias prefix must be non-empty: %r -> %r" % (src_raw, dst_raw))
        src = full_norm(s_raw, nopts)
        dst = full_norm(d_raw, nopts)
        if not src or not dst:
            raise SpecError("bad_spec", "alias path normalized to empty: %r -> %r" % (src_raw, dst_raw))
        if src in store:
            if store[src]["target"] != dst:
                warnings.append("alias 覆盖：oracle=%r 先前映射到 %r，被 %s 改为 %r" % (src, store[src]["target"], origin, dst))
            store[src].update({"target": dst, "origin": origin, "reason": reason or store[src].get("reason", "")})
            store[src]["origins"].append(origin)
        else:
            store[src] = {"kind": "prefix" if s_pre else "exact", "oracle": src_raw, "replica": dst_raw, "source_key": src,
                          "target": dst, "origin": origin, "origins": [origin], "reason": reason or ""}

    if "alias" in spec:
        al = spec["alias"]
        items = []
        if isinstance(al, dict):
            for k, v in al.items():
                if isinstance(v, str):
                    items.append((k, v, ""))
                elif isinstance(v, dict) and isinstance(v.get("replica"), str):
                    items.append((k, v.get("replica"), v.get("reason", "") if isinstance(v.get("reason"), str) else ""))
                else:
                    raise SpecError("bad_spec", "spec.alias[%r] must be a replica path string or {replica, reason}" % k)
        elif isinstance(al, list):
            for i, it in enumerate(al):
                if not isinstance(it, dict) or not isinstance(it.get("oracle"), str) or not isinstance(it.get("replica"), str):
                    raise SpecError("bad_spec", "spec.alias[%d] must be {oracle, replica, reason?}" % i)
                items.append((it["oracle"], it["replica"], it.get("reason", "") if isinstance(it.get("reason"), str) else ""))
        else:
            raise SpecError("bad_spec", "spec.alias must be an object or a list")
        for s, d, rs in items:
            add_alias(s, d, "spec", rs)
    for i, a in enumerate(getattr(args, "alias", None) or []):
        if "=" not in a:
            raise SpecError("bad_spec", "--alias expects ORACLE_PATH=REPLICA_PATH, got %r" % a)
        s, d = a.split("=", 1)
        add_alias(s, d, "cli", "")

    raw_rules = spec.get("ignore", [])
    ignore_rules = _compile_ignore_rules(raw_rules, nopts)

    targets = []
    for chunk in (getattr(args, "targets", None) or []):
        for part in str(chunk).split(","):
            if part.strip():
                targets.append(part.strip())
    filt = getattr(args, "filter", None)
    if filt is None and getattr(args, "inherit_filter", None):
        filt = getattr(args, "inherit_filter", None)
    active_only = getattr(args, "active_only", None)
    if active_only is None:
        active_only = bool(getattr(args, "inherit_active_only", False))

    return {
        "spec_path": getattr(args, "spec", None),
        "tolerances": tolerances,
        "nopts": nopts,
        "text_trim": trim,
        "compare_aggregate": compare_aggregate,
        "tail_fallback": tail_fallback,
        "aliases": aliases,
        "prefix_aliases": prefix_aliases,
        "ignore_rules": ignore_rules,
        "filter": filt or "",
        "targets": targets,
        "active_only": bool(active_only),
        "spec_warnings": warnings,
        "spec_description": spec.get("description") if isinstance(spec.get("description"), str) else None,
    }


# ════════════════════════════════════════════════════════════════════════
# 选择（filter/targets/active-only）与忽略规则匹配
# ════════════════════════════════════════════════════════════════════════
def _selected(n, cfg):
    if cfg["active_only"] and n.get("active") is not True:
        return False
    hay_path = (n.get("path") or "").casefold()
    hay_name = (n.get("name") or "").casefold()
    f = (cfg.get("filter") or "").casefold()
    if f and f not in hay_path and f not in hay_name:
        return False
    targets = [t.casefold() for t in (cfg.get("targets") or [])]
    if targets and not any(t in hay_path or t in hay_name for t in targets):
        return False
    return True


def _rule_candidates(node, nopts):
    vals = set()
    if node.get("key"):
        vals.add(node["key"])
    if node.get("effective_key"):
        vals.add(node["effective_key"])
    rawp = node.get("path") or ""
    vals.add(rawp.replace("\\", "/"))
    vals.add(norm_level_full(rawp, nopts))
    vals.add(norm_level_keepclone_ws(rawp, nopts))
    return vals


def _pattern_explicit_clone(pat_raw):
    """path 规则原文是否显式写了段尾 (Clone)（大小写/空格容忍，同 CLONE_SUFFIX_RE）。"""
    for seg in (pat_raw or "").replace("\\", "/").split("/"):
        s = seg.strip()
        if s and CLONE_SUFFIX_RE.search(s):
            return True
    return False


def _rule_matches_node(rule, node, nopts):
    if rule["side"] != "both" and rule["side"] != node["side"]:
        return False
    cands = _rule_candidates(node, nopts)
    sel, pat = rule["selector"], rule["pattern"]
    if sel == "path":
        if rule.get("clone_specific"):
            # 规则点名了克隆节点：只和保留 Clone 标记的形态比（原始 path / L2 keep-clone），不碰 L1 剥掉 Clone 的候选
            rawp = node.get("path") or ""
            clone_cands = {rawp.replace("\\", "/"), norm_level_keepclone_ws(rawp, nopts)}
            for k in (node.get("key"), node.get("effective_key")):
                if k and CLONE_SUFFIX_RE.search(k.split("/")[-1] or ""):
                    clone_cands.add(k)
            return pat in clone_cands
        return pat in cands
    if sel == "path_glob":
        return any(fnmatch.fnmatchcase(c, pat) for c in cands if c)
    return any(pat in c for c in cands if c)


def _hit_node(rule):
    rule["_hits_nodes"] += 1


def _hit_field(rule, field):
    rule["_hits_fields"] += 1
    rule["_hits_by_field"][field] = rule["_hits_by_field"].get(field, 0) + 1


# ════════════════════════════════════════════════════════════════════════
# 字段比较
# ════════════════════════════════════════════════════════════════════════
def _entry(status, o_val, r_val, delta=None, tolerance=None, reason="", **extra):
    d = OrderedDict([("status", status), ("oracle", o_val), ("replica", r_val), ("delta", delta),
                     ("tolerance", tolerance), ("reason", reason)])
    d.update(extra)
    return d


def _cmp_scalar_number(name, ov, rv, tol, tol_name):
    if isinstance(ov, bool) or isinstance(rv, bool):
        # 布尔严格：只有两端都是 bool 且同值才 equal；True 与 1 / False 与 0 是不同类型（Python 里 == 会误判相等）。
        if isinstance(ov, bool) and isinstance(rv, bool) and ov is rv:
            return _entry("equal", ov, rv, 0, 0.0, "")
        return _entry("diff", ov, rv, None, None, "%s 类型/值不一致（布尔严格，不与 0/1 数值等同）" % name)
    if isinstance(ov, int) and isinstance(rv, int):
        delta = abs(ov - rv)
        if ov == rv:
            return _entry("equal", ov, rv, 0, 0.0, "")
        return _entry("diff", ov, rv, delta, 0.0, "整数严格不等（不套浮点容差）")
    if isinstance(ov, (int, float)) and isinstance(rv, (int, float)):
        delta = abs(float(ov) - float(rv))
        if delta <= tol:
            return _entry("equal", ov, rv, delta, tol, "")
        return _entry("diff", ov, rv, delta, tol, "浮点差超出容差（|Δ|=%.9g > tol=%s=%.9g）" % (delta, tol_name, tol))
    return _entry("diff", ov, rv, None, None, "%s 值类型不一致（原版 %s / 复刻 %s）" % (name, type(ov).__name__, type(rv).__name__))


def _cmp_numeric_list(name, ov, rv, tol, tol_name, channel_names=None):
    if not isinstance(ov, list) or not isinstance(rv, list):
        return _entry("diff", ov, rv, None, None, "%s 值类型不一致" % name)
    if len(ov) != len(rv):
        return _entry("diff", ov, rv, None, None, "%s 分量个数不同（原版 %d / 复刻 %d）" % (name, len(ov), len(rv)))
    delta, worst, worst_name, ok = 0.0, 0, "", True
    for i, (a, b) in enumerate(zip(ov, rv)):
        d = abs(float(a) - float(b))
        if d > delta:
            delta, worst = d, i
        if d > tol:
            ok = False
    if ok:
        return _entry("equal", ov, rv, delta, tol, "")
    ch = channel_names[worst] if channel_names and worst < len(channel_names) else str(worst)
    return _entry("diff", ov, rv, delta, tol, "%s 超出容差（最大差在分量 %s：|Δ|=%.9g > tol=%s=%.9g）" % (name, ch, delta, tol_name, tol))


def _deep_compare(a, b, tol, path="$"):
    """材质等嵌套结构的容差比较 → (equal, delta_or_None, reason)。"""
    if isinstance(a, bool) or isinstance(b, bool):
        eq = type(a) is type(b) and a == b
        return eq, None, "" if eq else "%s 布尔值不同" % path
    if isinstance(a, (int, float)) and isinstance(b, (int, float)):
        d = abs(float(a) - float(b))
        return (d <= tol), d, "" if d <= tol else "%s 数值差 %.9g 超出容差 %.9g" % (path, d, tol)
    if isinstance(a, str) and isinstance(b, str):
        return (a == b), None, "" if a == b else "%s 字符串不同" % path
    if isinstance(a, list) and isinstance(b, list):
        if len(a) != len(b):
            return False, None, "%s 列表长度不同（%d vs %d）" % (path, len(a), len(b))
        ok, maxd, why = True, None, ""
        for i, (x, y) in enumerate(zip(a, b)):
            eq, d, rs = _deep_compare(x, y, tol, "%s[%d]" % (path, i))
            if not eq and ok:
                ok, why = False, rs
            if d is not None:
                maxd = d if maxd is None else max(maxd, d)
        return ok, maxd, why
    if isinstance(a, dict) and isinstance(b, dict):
        keys = list(a.keys()) + [k for k in b.keys() if k not in a]
        missing = [k for k in keys if k not in a or k not in b]
        if missing:
            return False, None, "%s 键缺失: %s" % (path, ", ".join(missing[:6]))
        ok, maxd, why = True, None, ""
        for k in keys:
            eq, d, rs = _deep_compare(a[k], b[k], tol, "%s.%s" % (path, k))
            if not eq and ok:
                ok, why = False, rs
            if d is not None:
                maxd = d if maxd is None else max(maxd, d)
        return ok, maxd, why
    eq = (type(a) is type(b) and a == b)
    return eq, None, "" if eq else "%s 类型/值不同（%s vs %s）" % (path, type(a).__name__, type(b).__name__)


def _text_diff_reason(a, b):
    n = min(len(a), len(b))
    idx = n
    for i in range(n):
        if a[i] != b[i]:
            idx = i
            break
    return "文本逐字不等（第 %d 个字符起不同；长度 原版=%d 复刻=%d）" % (idx, len(a), len(b))


def _font_unavailable_reason(label, ov, rv):
    """字体明细字段一方有值一方没有时的说明（不判 diff）。"""
    if rv is None and ov is not None:
        return "复刻 ui.tree 未报告 font.%s（该节点无 TMP_Text/Label 字体明细，或点阵 Label 没有该属性）→ 缺复刻值，不判 diff" % label
    return ("原版 ui.tree 不报告 font.%s（原版另有只读 ui.tmp 可逐节点取字号/对齐；未来增量探针可把 font 明细并入 raw）；"
            "复刻给出了 %r（font.%s）→ 缺原版值，不判 diff" % (label, rv, label))


def evaluate_field(field, o, r, cfg):
    """返回字段条目；若该字段在该节点对两端都不适用/都不报告 → None（不计数）。
    状态：equal/diff/missing_oracle/missing_replica/unavailable/ignored(ignored 在 build_report 包装)。"""
    tol = cfg["tolerances"]
    if field == "active":
        ov, rv = o["active"], r["active"]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            side = "oracle(原版)" if ov is None else "replica(复刻)"
            return _entry("unavailable", ov, rv, reason="%s 的 ui.tree 未报告 active 布尔值" % side)
        if ov == rv:
            return _entry("equal", ov, rv, 0, 0.0, "")
        return _entry("diff", ov, rv, None, None, "activeInHierarchy 不一致（显隐/激活差异）")

    if field == "visible":
        ov, rv = o["visible"], r["visible"]
        if ov is None and rv is None:
            return None
        if ov is None:
            return _entry("unavailable", ov, rv, reason="原版 ui.tree 不报告 enabled/可见位；复刻值来自 %s" % (r.get("visible_source") or "组件 enabled"))
        if rv is None:
            return _entry("unavailable", ov, rv, reason="复刻 ui.tree 未报告 gr.enabled(旧 en)/sr.en/mr.en（该节点无相关图形组件）；原版值是可选增量字段")
        if ov == rv:
            return _entry("equal", ov, rv, 0, 0.0, "")
        return _entry("diff", ov, rv, None, None, "可见/enabled 位不一致")

    if field == "text":
        ot, rt = o["text"], r["text"]
        if o["text_mode"] == "aggregate_subtree" and not cfg["compare_aggregate"]:
            if ot is None and rt is None:
                return None
            return _entry("unavailable", ot, rt,
                          reason="representation: 原版可点节点(kind=%s)的 text 是子树聚合 AgentTextsOf(go,2)（去重/trim/标题优先重排/' | '连接）；"
                                 "复刻 text 是节点自身最长字符串属性(≤120字符)。语义不同不硬比（spec text.compare_aggregate=true 可强制逐字比）" % o.get("kind"))
        if ot is None and rt is None:
            return None
        if ot is None or rt is None:
            status = "missing_oracle" if ot is None else "missing_replica"
            who = "原版" if ot is None else "复刻"
            return _entry(status, ot, rt, reason="%s的 ui.tree 在该节点未给 text，另一端有值" % who)
        a, b = ot, rt
        extra = OrderedDict()
        if cfg["text_trim"]:
            a, b = a.strip(), b.strip()
            extra["trim_applied"] = True
        # WfReplicaAgent.Node：text.Length > 120 ? Substring(0,120) : text ⇒ 探针给出的复刻串长度 >=120 时无法区分
        # 「原文正好 120 字」与「原文更长、尾部被截掉」。此时两端当前串相等也不能判 equal（尾部可能不同）→ representation unavailable。
        at_cap = isinstance(rt, str) and len(rt) >= REPLICA_TEXT_CAP
        if at_cap:
            extra["note"] = "复刻 text 长度=%d，达到 WfReplicaAgent 的 %d 字符截断上限（尾部可能已被截掉）" % (len(rt), REPLICA_TEXT_CAP)
        if a == b and not at_cap:
            return _entry("equal", a, b, None, None, "", **extra)
        if a == b:
            return _entry("unavailable", a, b, None, None,
                          "representation: 两端当前 text 相同，但复刻 text 长度=%d 已达 %d 字符截断上限；被截掉的尾部是否一致无法证明 → 不判 equal/diff" % (len(rt), REPLICA_TEXT_CAP),
                          **extra)
        why = _text_diff_reason(a, b)
        if extra.get("note"):
            why += "；注意：" + extra["note"]
        return _entry("diff", a, b, None, None, why, **extra)

    # ── 字体明细（会话462：D4 探针读 TMP_Text/Label；原版目前只有可选 raw.font 才会出现）──
    if field in ("fontSize", "fontSizeMin", "fontSizeMax"):
        nk = {"fontSize": "font_size", "fontSizeMin": "font_size_min", "fontSizeMax": "font_size_max"}[field]
        ov, rv = o[nk], r[nk]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            extra = {}
            if r.get("font_backend"):
                extra["replica_font_backend"] = r.get("font_backend")
            return _entry("unavailable", ov, rv, reason=_font_unavailable_reason(field, ov, rv), **extra)
        return _cmp_scalar_number(field, ov, rv, tol["fontSize"], "fontSize")

    if field in ("fontStyle", "fontAlignment"):
        nk = "font_style" if field == "fontStyle" else "font_alignment"
        ov, rv = o[nk], r[nk]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            return _entry("unavailable", ov, rv, reason=_font_unavailable_reason(field, ov, rv))
        if ov == rv:
            return _entry("equal", ov, rv, None, None, "")
        return _entry("diff", ov, rv, None, None, "%s 不一致（原版 %r vs 复刻 %r）" % (field, ov, rv))

    if field == "textColor":
        ov, rv = o["color"], r["color"]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            if ov is None:
                reason = ("原版 ui.tree 不报告字体/图形颜色（当前节点只有 id/path/name/depth/active/kind/interactable/text/sprite/rect；font.color 需原版增量探针/可选 raw.color）；"
                          "复刻值来自 %s RGBA" % (r.get("color_source") or "color"))
            else:
                reason = "复刻 ui.tree 未报告 font.color / Graphic.color / SpriteRenderer.color；原版值是可选增量字段（来源 %s）" % (o.get("color_source") or "color")
            return _entry("unavailable", ov, rv, reason=reason)
        return _cmp_numeric_list("textColor", ov, rv, tol["color"], "color", ["r", "g", "b", "a"])

    if field == "alpha":
        ov, rv = o["alpha"], r["alpha"]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            extra = {}
            if ov is None:
                det = r.get("alpha_detail") or {}
                if det:
                    extra["replica_alpha_detail"] = det
                reason = ("原版 ui.tree 不报告 alpha（可选 raw.alpha 未来增量）；复刻节点级有效 alpha=%r"
                          "（CanvasRenderer.GetAlpha()×GetInheritedAlpha() 或 CanvasGroup.alpha；原始 cr.a/cr.ia/cg.a 在 raw）没有可比原版值" % (rv,))
            else:
                reason = "复刻 ui.tree 未报告节点级有效 alpha（该节点无 CanvasRenderer/CanvasGroup）；原版给了可选 alpha"
            return _entry("unavailable", ov, rv, reason=reason, **extra)
        return _cmp_scalar_number("alpha", ov, rv, tol["alpha"], "alpha")

    if field == "interactable":
        ov, rv = o["interactable"], r["interactable"]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            extra = {}
            if rv is not None:
                info = r.get("interactable_info") or {}
                extra["replica_interactable_detail"] = {k: info.get(k) for k in ("kind", "component", "effective", "reason") if k in info}
                reason = ("原版 ui.tree 只对可点 kind 节点发 interactable（当前原版 raw 该节点无可比值/未来增量可补）；"
                          "复刻给出真实可交互态 %r（%s）→ 缺原版值，不判 diff" % (rv, info.get("reason", "detail n/a")))
            else:
                reason = "复刻 ui.tree 未报告 interactable（该节点既非 Selectable 也非 WindowButton）；原版原始成员=%r" % (ov,)
            return _entry("unavailable", ov, rv, reason=reason, **extra)
        if ov == rv:
            return _entry("equal", ov, rv, 0, 0.0, "")
        info = r.get("interactable_info") or {}
        return _entry("diff", ov, rv, None, None,
                      "interactable 不一致（原版原始成员=%r；复刻为真实可交互态=%r，kind=%s reason=%s）" % (ov, rv, info.get("kind", "?"), info.get("reason", "?")))

    if field == "raycastTarget":
        ov, rv = o["raycast_target"], r["raycast_target"]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            if ov is None:
                reason = ("原版 ui.tree 不报告 raycastTarget（可选 raw.raycastTarget / raw.gr.raycastTarget 未来增量）；复刻值来源=%s（UGUI=Graphic.raycastTarget 原始位；自绘 WindowButton=PointerLayer 可命中派生）"
                          % (r.get("raycast_source") or "raycastTarget"))
            else:
                reason = "复刻 ui.tree 未报告 raycastTarget（该节点既无 Graphic 也无 WindowButton 可命中路径）；原版值是可选增量字段"
            return _entry("unavailable", ov, rv, reason=reason)
        if ov == rv:
            extra = {"replica_raycast_source": r.get("raycast_source")} if r.get("raycast_source") else {}
            return _entry("equal", ov, rv, 0, 0.0, "", **extra)
        return _entry("diff", ov, rv, None, None, "raycastTarget/可命中不一致（原版原始位=%r；复刻=%r，来源=%s）" % (ov, rv, r.get("raycast_source") or "raycastTarget"))

    if field == "blocksRaycasts":
        ov, rv = o["blocks_raycasts"], r["blocks_raycasts"]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            if ov is None:
                reason = "原版 ui.tree 不报告 blocksRaycasts（可选 raw.blocksRaycasts / raw.cg.blocksRaycasts 未来增量）；复刻 CanvasGroup.blocksRaycasts=%r" % (rv,)
            else:
                reason = "复刻 ui.tree 未在该节点报告 cg.blocksRaycasts（该节点无 CanvasGroup）；原版给了可选值 %r" % (ov,)
            return _entry("unavailable", ov, rv, reason=reason)
        if ov == rv:
            return _entry("equal", ov, rv, 0, 0.0, "")
        return _entry("diff", ov, rv, None, None, "blocksRaycasts 不一致（CanvasGroup 射线阻挡）")

    if field == "sprite":
        orep, rrep = o["sprite_reported"], r["sprite_reported"]
        if not orep and not rrep:
            return None
        if orep and rrep:
            ov, rv = o["sprite"], r["sprite"]
            if ov == rv:
                return _entry("equal", ov, rv, None, None, "")
            if rv is None:
                reason = "sprite 名不一致：原版=%r，复刻 Image.sprite=null" % (ov,)
            elif ov is None:
                reason = "sprite 名不一致：原版 sprite=null，复刻=%r" % (rv,)
            else:
                reason = "sprite 名不一致（原版 %r vs 复刻 %r）" % (ov, rv)
            return _entry("diff", ov, rv, None, None, reason)
        if orep and not rrep:
            return _entry("unavailable", o["sprite"], None,
                          reason="复刻该节点 ui.tree 未报告 gr.sprite / sr.sprite（无 Graphic/SpriteRenderer；图标可能画在别的节点）")
        return _entry("unavailable", None, r["sprite"],
                      reason="原版 ui.tree 仅在 Image/SpriteRenderer.sprite 非 null 时发 sprite 键；缺键无法区分 sprite=null 与无渲染组件")

    if field == "rect":
        ov, rv, olocal = o["rect_screen"], r["rect_screen"], r["rect_local"]
        if ov is None and rv is None:
            if olocal is None:
                return None
            return _entry("unavailable", None, None,
                          reason="复刻 raw 只有 RectTransform 局部量（rect=rect.size(w,h)/ap/sd/ls/lp/le），未给 screenRect；原版该节点无屏幕量 → 不可比",
                          replica_local_units=olocal)
        if rv is None:
            if ov is None:
                return _entry("unavailable", None, None,
                              reason="原版该节点无屏幕 rect；复刻 raw 只有局部量（无 screenRect）→ 不可比",
                              replica_local_units=olocal)
            return _entry("unavailable", ov, None,
                          reason="representation: 原版 rect=[x,y,w,h] 是屏幕像素（左上原点；RectOf=TransformPoint 四角→WorldToScreenPoint→Screen.height-maxY）；"
                                 "复刻这份 raw 未给 screenRect（旧版 D4 raw 只有 RectTransform 局部量 rect=rect.size(w,h)/anchoredPosition/sizeDelta/localScale，"
                                 "或该节点非 RectTransform）。局部单位不可可靠推导为屏幕像素 ⇒ 不硬比",
                          replica_local_units=olocal)
        if ov is None:
            return _entry("unavailable", None, rv, reason="原版该节点无屏幕 rect（非 RectTransform 或探针未取到）；复刻给出了 screenRect → 仅一侧有屏幕量")
        return _cmp_numeric_list("rect", ov, rv, tol["rect"], "rect", ["x", "y", "w", "h"])

    if field == "material":
        ov, rv = o["material"], r["material"]
        if ov is None and rv is None:
            return None
        if ov is None or rv is None:
            if ov is None:
                reason = ("原版 ui.tree 不报告材质/着色器/参数（原版仅 booster.bgprobe 对 'Booster pack Background' Image 给材质，不是通用树 op；未来增量探针可把 material 并入 raw）；"
                          "复刻给出了规范化材质 %s → 没有可比原版值" % json.dumps(rv, ensure_ascii=False, separators=(",", ":")))
            else:
                reason = "复刻 ui.tree 未报告规范化材质（该节点无 Graphic/MeshRenderer/ParticleSystemRenderer 材质可读）；原版给了可选 material"
            return _entry("unavailable", ov, rv, reason=reason)
        # 两端都有：只比两端都提供的键（“关键材质参数两端都有才比”）；单侧多出的键记在 one_sided_keys，不单独判 diff。
        if isinstance(ov, dict) and isinstance(rv, dict):
            common = [k for k in ov.keys() if k in rv]
            one_o = [k for k in ov.keys() if k not in rv]
            one_r = [k for k in rv.keys() if k not in ov]
            if not common:
                return _entry("unavailable", ov, rv, reason="material 两端键无交集（原版 keys=%s，复刻 keys=%s）→ 没有共同可比的材质属性" % (list(ov.keys()), list(rv.keys())),
                              one_sided_keys={"oracle": one_o, "replica": one_r})
            eq, delta, why, compared_any = True, None, "", False
            extra = {"compared_keys": common, "one_sided_keys": {"oracle": one_o, "replica": one_r}}
            for k in common:
                # props 是“键=值”材质参数袋：只在两端同名的参数上比（不同探针白名单可不同，单侧参数不判 diff）
                if k == "props" and isinstance(ov[k], dict) and isinstance(rv[k], dict):
                    pcommon = [pk for pk in ov[k].keys() if pk in rv[k]]
                    extra["props_compared_keys"] = pcommon
                    extra["props_one_sided_keys"] = {"oracle": [pk for pk in ov[k].keys() if pk not in rv[k]],
                                                    "replica": [pk for pk in rv[k].keys() if pk not in ov[k]]}
                    for pk in pcommon:
                        compared_any = True
                        e, d, rs = _deep_compare(ov[k][pk], rv[k][pk], tol["material"], "$.props." + pk)
                        if d is not None and (delta is None or d > delta):
                            delta = d
                        if not e and eq:
                            eq, why = False, rs
                    continue
                compared_any = True
                e, d, rs = _deep_compare(ov[k], rv[k], tol["material"], "$." + k)
                if d is not None and (delta is None or d > delta):
                    delta = d
                if not e and eq:
                    eq, why = False, rs
            if not compared_any:
                return _entry("unavailable", ov, rv, reason="material 两端虽都有 props 键但具体参数名无交集 → 没有共同可比的关键材质参数", **extra)
            if eq:
                return _entry("equal", ov, rv, delta, tol["material"], "", **extra)
            return _entry("diff", ov, rv, delta, tol["material"], "material 关键参数不一致: " + why, **extra)
        eq, delta, why = _deep_compare(ov, rv, tol["material"], "$")
        if eq:
            return _entry("equal", ov, rv, delta, tol["material"], "")
        return _entry("diff", ov, rv, delta, tol["material"], "material 关键参数不一致: " + why)

    return None


# ════════════════════════════════════════════════════════════════════════
# 对齐 + 逐节点比较
# ════════════════════════════════════════════════════════════════════════
def _root_of(path, fallback_key=""):
    p = (path or "").replace("\\", "/")
    parts = [s for s in p.split("/") if s != ""]
    if parts:
        return parts[0].strip() or parts[0]
    k = (fallback_key or "").split("/")
    return k[0] if k and k[0] else "<root>"


def _possibly_truncated_oracle(n):
    """原版 PathOfGo 只向上走 8 层：depth>=8 的节点 path 只剩末 8 段。"""
    if n["side"] != "oracle":
        return False
    d = n.get("depth")
    if d is not None:
        return d >= ORACLE_PATH_ANCESTOR_CAP
    return len([s for s in (n.get("path") or "").replace("\\", "/").split("/") if s != ""]) >= ORACLE_PATH_ANCESTOR_CAP


def build_report(oracle_obj, replica_obj, cfg, source_info, capture_params):
    warnings = []
    if oracle_obj.get("ok") is not True:
        raise RawError("bad_raw", "oracle raw: ok is not true (%r)" % (oracle_obj.get("error"),))
    if replica_obj.get("ok") is not True:
        raise RawError("bad_raw", "replica raw: ok is not true (%r)" % (replica_obj.get("error"),))
    warnings.extend(cfg.get("spec_warnings") or [])
    warnings.extend(capture_params.get("upstream_warnings") or [])
    nopts = cfg["nopts"]
    levels = _make_levels(nopts)

    oracle_all = adapt_nodes("oracle", oracle_obj, warnings)
    replica_all = adapt_nodes("replica", replica_obj, warnings)

    # raw integrity hints
    oraw_count = oracle_obj.get("count")
    if isinstance(oraw_count, int) and oraw_count != len(oracle_obj["nodes"]):
        warnings.append("oracle raw: count=%s 与 len(nodes)=%d 不一致（以上游原始字段为准，按 nodes 实际内容比）" % (oraw_count, len(oracle_obj["nodes"])))
    rraw_count = replica_obj.get("count")
    if isinstance(rraw_count, int) and rraw_count != len(replica_obj["nodes"]):
        warnings.append("replica raw: count=%s 与 len(nodes)=%d 不一致（按 nodes 实际内容比）" % (rraw_count, len(replica_obj["nodes"])))

    oracle_sel = [n for n in oracle_all if _selected(n, cfg)]
    replica_sel = [n for n in replica_all if _selected(n, cfg)]
    oracle_nodes = _assign_keys(oracle_sel, levels, nopts)
    replica_nodes = _assign_keys(replica_sel, levels, nopts)

    clone_norm_count = {"oracle": 0, "replica": 0}
    for side_nodes, side in ((oracle_nodes, "oracle"), (replica_nodes, "replica")):
        for n in side_nodes:
            if n["key"] is None:
                continue
            last = (n.get("name") or "")
            if not last:
                segs = [s for s in (n.get("path") or "").replace("\\", "/").split("/") if s.strip() != ""]
                last = segs[-1] if segs else ""
            n["clone_stripped"] = bool(nopts["strip_clone"] and n["key_level"] == "full_normalized" and _had_clone_suffix(last))
            if n["clone_stripped"]:
                clone_norm_count[side] += 1
    for n in oracle_nodes + replica_nodes:
        n["effective_key"] = n["key"]
        n["alias_used"] = False

    # ---- aliases (oracle key -> replica key; exact first, then longest prefix alias) ----
    aliases = cfg["aliases"]
    prefix_aliases = cfg.get("prefix_aliases") or {}
    alias_records = []
    for a in list(aliases.values()) + list(prefix_aliases.values()):
        a["_hits"] = 0
    prefix_sorted = sorted(prefix_aliases.values(), key=lambda a: len(a["source_key"]), reverse=True)
    for n in oracle_nodes:
        if n["key"] is None:
            continue
        a = aliases.get(n["key"])
        if a is not None:
            n["effective_key"] = a["target"]
            n["alias_used"] = True
            a["_hits"] += 1
            continue
        for pa in prefix_sorted:
            p = pa["source_key"]
            if n["key"] == p or n["key"].startswith(p + "/"):
                n["effective_key"] = pa["target"] + n["key"][len(p):]
                n["alias_used"] = True
                pa["_hits"] += 1
                break
    alias_conflict_keys = set()
    by_eff = defaultdict(list)
    for n in oracle_nodes:
        if n["key"] is not None:
            by_eff[n["effective_key"]].append(n)
    for eff, g in by_eff.items():
        if len(g) > 1:
            alias_conflict_keys.add(eff)
            for n in g:
                n["ambiguous_key"] = eff
                n["ambiguous_group"] = len(g)
                n["ambiguous_reason"] = "alias/collision: multiple oracle nodes map to effective key %r" % eff
                n["key"] = None
            warnings.append("oracle 侧有效键冲突（别名或规范化撞车）：%r 有 %d 个候选，全部标 ambiguous 不配对" % (eff, len(g)))
    for a in list(aliases.values()) + list(prefix_aliases.values()):
        alias_records.append({"kind": a.get("kind", "exact"), "oracle": a["oracle"], "replica": a["replica"], "source_key": a["source_key"],
                              "target": a["target"], "origin": a["origin"], "origins": a["origins"],
                              "reason": a["reason"], "hits": a["_hits"],
                              "note": "no matching oracle node" if a["_hits"] == 0 else ""})

    oracle_idx = {n["effective_key"]: n for n in oracle_nodes if n["key"] is not None and n["effective_key"] not in alias_conflict_keys}
    replica_idx = {n["key"]: n for n in replica_nodes if n["key"] is not None}

    pairs = []             # (oracle_node, replica_node, rule, matched_key, alias_used)
    matched_o, matched_r = set(), set()
    for rk, rn in replica_idx.items():
        on = oracle_idx.get(rk)
        if on is not None:
            if on["alias_used"]:
                rule = "alias"
            elif on["path"] == rn["path"]:
                rule = "path_exact"
            elif on["path"].replace("\\", "/") == rn["path"].replace("\\", "/"):
                rule = "path_separator_normalized"
            else:
                rule = "path_normalized"
            pairs.append((on, rn, rule, rk, bool(on["alias_used"])))
            matched_o.add(id(on))
            matched_r.add(id(rn))

    # ---- tail-8 fallback for oracle paths truncated by PathOfGo (depth>=8) ----
    tail_matched = 0
    tail_ambiguous = 0
    tail_amb_o_nodes = []      # 参与 tail8 歧义的 oracle 候选节点（未配对 → 记 ambiguous，不是 missing）
    tail_amb_r_nodes = []
    cand_o = {}
    deg_o = defaultdict(list)   # oracle eff key -> replica nodes
    deg_r = defaultdict(list)   # replica id -> oracle keys
    if cfg["tail_fallback"]:
        unmatched_o = [n for n in oracle_nodes if n["key"] is not None and id(n) not in matched_o and n["effective_key"] not in alias_conflict_keys]
        unmatched_r = [n for n in replica_nodes if n["key"] is not None and id(n) not in matched_r]
        for n in unmatched_o:
            if _possibly_truncated_oracle(n):
                cand_o[n["effective_key"]] = n
        if cand_o:
            for rn in unmatched_r:
                segs = rn["key"].split("/")
                seen = set()
                for i in range(len(segs)):
                    suf = "/".join(segs[i:])
                    if suf in cand_o and suf not in seen:
                        seen.add(suf)
                        deg_o[suf].append(rn)
                        deg_r[id(rn)].append(suf)
        for suf, rlist in deg_o.items():
            on = cand_o[suf]
            if len(rlist) == 1 and len(deg_r[id(rlist[0])]) == 1:
                rn = rlist[0]
                pairs.append((on, rn, "tail8_suffix", suf, False))
                matched_o.add(id(on))
                matched_r.add(id(rn))
                tail_matched += 1
            else:
                tail_ambiguous += 1
                tail_amb_o_nodes.append(on)
                tail_amb_r_nodes.extend(rlist)
        if tail_ambiguous:
            warnings.append("tail8 后缀兜底有 %d 个原版截断候选在复刻侧命中多个/被多个候选共用：涉及节点记 ambiguous、不配对（不按顺序猜）" % tail_ambiguous)

    tail_amb_o_ids = set(id(n) for n in tail_amb_o_nodes)
    tail_amb_r_ids = set(id(n) for n in tail_amb_r_nodes)
    tail_group_sizes = {}
    if tail_amb_o_ids or tail_amb_r_ids:
        # 歧义是「未决对齐」，不是缺失：把相互牵连的 oracle 截断候选 / 复刻节点并成一组，组大小 = 连通分量节点数
        seen_comp = set()
        for start in tail_amb_o_nodes + tail_amb_r_nodes:
            if id(start) in seen_comp:
                continue
            stack = [start]
            local = set()
            comp = []
            while stack:
                cur = stack.pop()
                if id(cur) in local:
                    continue
                local.add(id(cur))
                comp.append(cur)
                if cur.get("side") == "oracle":
                    for nb in deg_o.get(cur.get("effective_key"), []):
                        if id(nb) not in local:
                            stack.append(nb)
                else:
                    for s in deg_r.get(id(cur), []):
                        nb = cand_o.get(s)
                        if nb is not None and id(nb) not in local:
                            stack.append(nb)
            seen_comp |= local
            for cur in comp:
                tail_group_sizes[id(cur)] = len(comp)

    # ---- ignore rule pre-check for missing nodes & pairs ----
    rules = cfg["ignore_rules"]

    def whole_rule_for_pair(o, r):
        for rule in rules:
            if rule["fields"] != ["*"]:
                continue
            if (o is not None and _rule_matches_node(rule, o, nopts)) or (r is not None and _rule_matches_node(rule, r, nopts)):
                return rule
        return None

    pairs.sort(key=lambda p: (_root_of(p[1]["path"] or p[0]["path"], p[3]).casefold(), p[3]))
    node_reports, diffs, ignored_nodes = [], [], []
    by_field = OrderedDict((f, OrderedDict((s, 0) for s in STATUSES)) for f in FIELDS)
    nodes_out = {"aligned": 0, "ignored": 0, "missing_oracle": 0, "missing_replica": 0,
                 "ambiguous_oracle": 0, "ambiguous_replica": 0}
    rules_matched = OrderedDict((k, 0) for k in ("path_exact", "path_separator_normalized", "path_normalized", "alias", "tail8_suffix"))

    for on, rn, rule, mkey, alias_used in pairs:
        nodes_out["aligned"] += 1
        rules_matched[rule] = rules_matched.get(rule, 0) + 1
        root = _root_of(rn["path"] or on["path"], rn["key"])
        nrec = OrderedDict([("key", rn["key"]), ("root", root), ("align_rule", rule),
                            ("oracle_key", on["key"]), ("oracle_effective_key", on["effective_key"]), ("replica_key", rn["key"]),
                            ("alias_used", alias_used),
                            ("clone_stripped", {"oracle": bool(on.get("clone_stripped")), "replica": bool(rn.get("clone_stripped"))}),
                            ("oracle_path", on["path"]), ("replica_path", rn["path"]),
                            ("oracle_name", on["name"]), ("replica_name", rn["name"]),
                            ("oracle_kind", on.get("kind")), ("replica_components", rn.get("components") or []),
                            ("fields", OrderedDict())])
        whole = whole_rule_for_pair(on, rn)
        if whole is not None:
            _hit_node(whole)
            nodes_out["ignored"] += 1
            nrec["node_status"] = "ignored"
            nrec["node_ignore"] = {"rule_id": whole["id"], "reason": whole["reason"]}
            ignored_nodes.append({"side": "pair", "key": rn["key"], "root": root, "oracle_path": on["path"],
                                  "replica_path": rn["path"], "rule_id": whole["id"], "reason": whole["reason"]})
            node_reports.append(nrec)
            continue
        nrec["node_status"] = "aligned"
        # field-specific ignore rules (first matching rule per field)
        field_ignore = {}
        for rule in rules:
            if rule["fields"] == ["*"]:
                continue
            if (rule["side"] in ("oracle", "both") and _rule_matches_node(rule, on, nopts)) or \
               (rule["side"] in ("replica", "both") and _rule_matches_node(rule, rn, nopts)):
                for f in rule["fields"]:
                    field_ignore.setdefault(f, rule)
        for field in FIELDS:
            entry = evaluate_field(field, on, rn, cfg)
            if entry is None:
                continue
            ir = field_ignore.get(field)
            if ir is not None:
                _hit_field(ir, field)
                entry = _entry("ignored", entry["oracle"], entry["replica"], None, None,
                               "ignored by %s: %s" % (ir["id"], ir["reason"]), rule_id=ir["id"])
            status = entry["status"]
            by_field[field][status] += 1
            nrec["fields"][field] = entry
            if status in ("diff", "missing_oracle", "missing_replica"):
                d_flat = OrderedDict([("status", status), ("key", rn["key"]), ("root", root), ("field", field),
                                      ("oracle_path", on["path"]), ("replica_path", rn["path"]),
                                      ("oracle", entry["oracle"]), ("replica", entry["replica"]),
                                      ("delta", entry["delta"]), ("tolerance", entry["tolerance"]),
                                      ("reason", entry["reason"])])
                for _ek, _ev in entry.items():   # 保留字段级附加证据（material 的 compared_keys/one_sided_keys 等）
                    if _ek not in ("status", "oracle", "replica", "delta", "tolerance", "reason"):
                        d_flat[_ek] = _ev
                d_flat["align_rule"] = rule
                diffs.append(d_flat)
        node_reports.append(nrec)

    def missing_report(node, status, rule_hit=None):
        side = node["side"]
        if side == "oracle":
            rec = OrderedDict([("key", node["key"]), ("root", _root_of(node["path"], node.get("key") or "")),
                               ("status", status), ("oracle_path", node["path"]), ("oracle_name", node["name"]),
                               ("oracle_depth", node.get("depth")), ("active", node.get("active")),
                               ("kind", node.get("kind")), ("text", node.get("text")), ("sprite", node.get("sprite")),
                               ("interactable", node.get("interactable"))])
        else:
            rec = OrderedDict([("key", node["key"]), ("root", _root_of(node["path"], node.get("key") or "")),
                               ("status", status), ("replica_path", node["path"]), ("replica_name", node["name"]),
                               ("replica_depth", node.get("depth")), ("active", node.get("active")),
                               ("components", node.get("components") or []), ("text", node.get("text"))])
        return rec

    missing_oracle, missing_replica = [], []
    for n in oracle_nodes:
        if n["key"] is None or id(n) in matched_o:
            continue
        if id(n) in tail_amb_o_ids:
            continue      # tail8 歧义未决：记 ambiguous，不算「仅原版有」
        if n["effective_key"] in alias_conflict_keys:
            continue
        rule = whole_rule_for_pair(n, None)
        if rule is not None:
            _hit_node(rule)
            nodes_out["ignored"] += 1
            ignored_nodes.append({"side": "oracle", "key": n["key"], "oracle_path": n["path"], "rule_id": rule["id"], "reason": rule["reason"]})
            continue
        nodes_out["missing_replica"] += 1
        rec = missing_report(n, "missing_replica")
        rec["hint"] = "仅原版有：复刻缺此节点（或路径/结构不同；原版 path 深度≥8 时只剩末 8 段）" if _possibly_truncated_oracle(n) else "仅原版有：复刻缺此节点（或两侧路径/命名不同）"
        missing_replica.append(rec)
    for n in replica_nodes:
        if n["key"] is None or id(n) in matched_r:
            continue
        if id(n) in tail_amb_r_ids:
            continue      # tail8 歧义未决：记 ambiguous，不算「仅复刻有」
        rule = whole_rule_for_pair(None, n)
        if rule is not None:
            _hit_node(rule)
            nodes_out["ignored"] += 1
            ignored_nodes.append({"side": "replica", "key": n["key"], "replica_path": n["path"], "rule_id": rule["id"], "reason": rule["reason"]})
            continue
        nodes_out["missing_oracle"] += 1
        rec = missing_report(n, "missing_oracle")
        rec["hint"] = "仅复刻有：原版树里没有对齐到此键的节点（或路径/结构不同）"
        missing_oracle.append(rec)

    def amb_list(side_nodes, side):
        out = []
        for n in side_nodes:
            if n["key"] is None:
                out.append({"side": side, "ambiguous_key": n.get("ambiguous_key"), "group_size": n.get("ambiguous_group"),
                            "path": n["path"], "name": n["name"], "reason": n.get("ambiguous_reason") or "multiple nodes normalize to same key"})
        return out

    ambiguous_oracle = amb_list(oracle_nodes, "oracle")
    ambiguous_replica = amb_list(replica_nodes, "replica")
    # tail8 后缀兜底的歧义：原版截断候选 / 复刻节点未配对但并非缺失 → 并入 ambiguous（不计 hard，verdict 至少 PARTIAL）
    for n in tail_amb_o_nodes:
        ambiguous_oracle.append({"side": "oracle", "ambiguous_key": n["effective_key"], "group_size": tail_group_sizes.get(id(n), 2),
                                 "path": n["path"], "name": n["name"],
                                 "reason": "tail8_suffix: 原版 depth>=8 截断路径的末 8 段后缀在复刻侧命中多个节点/被多个节点共用，未配对（不按顺序猜）",
                                 "stage": "tail8_suffix"})
    seen_tail_r = set()
    for n in tail_amb_r_nodes:
        if id(n) in seen_tail_r:
            continue
        seen_tail_r.add(id(n))
        ambiguous_replica.append({"side": "replica", "ambiguous_key": n["key"], "group_size": tail_group_sizes.get(id(n), 2),
                                  "path": n["path"], "name": n["name"],
                                  "reason": "tail8_suffix: 复刻节点键的后缀命中多个原版截断候选/被多个候选共用，未配对（不按顺序猜）",
                                  "stage": "tail8_suffix"})
    nodes_out["ambiguous_oracle"] = len(ambiguous_oracle)
    nodes_out["ambiguous_replica"] = len(ambiguous_replica)
    missing_oracle.sort(key=lambda r: (r["root"].casefold(), r["key"]))
    missing_replica.sort(key=lambda r: (r["root"].casefold(), r["key"]))

    # ---- counts ----
    field_totals = OrderedDict((s, 0) for s in STATUSES)
    for f in FIELDS:
        for s in STATUSES:
            field_totals[s] += by_field[f][s]
    counts = OrderedDict()
    counts["equal"] = field_totals["equal"]
    counts["diff"] = field_totals["diff"]
    counts["missing_oracle"] = field_totals["missing_oracle"] + nodes_out["missing_oracle"]
    counts["missing_replica"] = field_totals["missing_replica"] + nodes_out["missing_replica"]
    counts["unavailable"] = field_totals["unavailable"]
    counts["ignored"] = field_totals["ignored"] + nodes_out["ignored"]
    counts["ambiguous"] = nodes_out["ambiguous_oracle"] + nodes_out["ambiguous_replica"]
    counts["hard_mismatches"] = counts["diff"] + counts["missing_oracle"] + counts["missing_replica"]
    counts["by_field"] = by_field
    counts["nodes"] = nodes_out
    counts["note"] = ("顶层 equal/diff/unavailable 只统计对齐节点的字段；missing_oracle/missing_replica 含字段级缺失 + 节点级缺失；"
                      "ignored 含字段级忽略 + 整节点忽略；ambiguous 为规范化撞名/别名冲突/tail8 后缀歧义未能对齐的节点数（不计入 hard；使其至少 PARTIAL）。")

    truncated = bool(capture_params.get("oracle_truncated")) or bool(capture_params.get("replica_truncated"))
    if capture_params.get("oracle_truncated"):
        warnings.append("原版 ui.tree 报告 truncated=true（达到 max_nodes 上限），快照可能不完整")
    if capture_params.get("replica_truncated"):
        warnings.append("复刻 ui.tree 达到 max_nodes 上限（D4 无 truncated 字段；count>=max_nodes 推断），快照可能不完整")
    if tail_ambiguous:
        warnings.append("tail8 后缀兜底歧义候选 %d 个：涉及 oracle=%d / replica=%d 个节点记 ambiguous（未配对，不计 missing）"
                        % (tail_ambiguous, len(tail_amb_o_nodes), len(set(id(n) for n in tail_amb_r_nodes))))

    hard = counts["hard_mismatches"]
    if hard > 0:
        verdict, exit_code = "DIFF", EXIT_DIFF
    elif counts["equal"] == 0:
        verdict, exit_code = "UNRESOLVED", EXIT_PARTIAL
    elif counts["unavailable"] > 0 or counts["ambiguous"] > 0 or truncated:
        verdict, exit_code = "PARTIAL", EXIT_PARTIAL
    else:
        verdict, exit_code = "EQUAL", EXIT_OK

    # ---- unavailable / ignored summaries ----
    unavail = OrderedDict()
    for nrec in node_reports:
        for f, e in nrec["fields"].items():
            if e["status"] != "unavailable":
                continue
            key = (f, e["reason"])
            if key not in unavail:
                unavail[key] = {"field": f, "reason": e["reason"], "count": 0, "examples": []}
            unavail[key]["count"] += 1
            if len(unavail[key]["examples"]) < 4:
                unavail[key]["examples"].append(nrec["key"])
    unavailable_summary = sorted(unavail.values(), key=lambda x: (FIELDS.index(x["field"]), -x["count"]))
    # 两端该节点都没值的字段 evaluate_field 返回 None → 不计数；来源/可比性在 §4 field_support 里明确列出。
    ignored_rules_out = []
    for rule in rules:
        ignored_rules_out.append(OrderedDict([("id", rule["id"]), ("selector", rule["selector"]), ("pattern", rule["raw_pattern"]),
                                              ("fields", rule["fields"]), ("side", rule["side"]), ("reason", rule["reason"]),
                                              ("clone_specific", bool(rule.get("clone_specific"))),
                                              ("hits_nodes", rule["_hits_nodes"]), ("hits_fields", rule["_hits_fields"]),
                                              ("hits_by_field", rule["_hits_by_field"])]))
    ignored_fields_flat = []
    for nrec in node_reports:
        for f, e in nrec["fields"].items():
            if e["status"] == "ignored":
                ignored_fields_flat.append({"key": nrec["key"], "field": f, "oracle": e["oracle"], "replica": e["replica"],
                                            "rule_id": e.get("rule_id"), "reason": e["reason"]})

    normalization = OrderedDict([("strip_clone_suffix", nopts["strip_clone"]), ("collapse_whitespace", nopts["collapse_whitespace"]),
                                 ("levels", [" + ".join(nm for nm, _ in levels)]),
                                 ("description", "L1 统一分隔符/每段 trim/折叠空白/去掉段尾 (Clone)；L1 撞名时退到保留 (Clone) 的 L2，再退到原样 L3；仍同名 → ambiguous 不配对"),
                                 ("clone_stripped_nodes", clone_norm_count)])
    alignment = OrderedDict([("key_priority", "oracle 规范化路径（去 Clone/折叠空白）→ 可选 alias → replica 规范化路径；精确键唯一才配"),
                             ("rules_matched", rules_matched),
                             ("tail_fallback_enabled", cfg["tail_fallback"]),
                             ("tail_fallback_matched", tail_matched),
                             ("tail_fallback_ambiguous", tail_ambiguous),
                             ("tail_fallback_rule", "原版 PathOfGo 只向上取 8 层名：depth>=8 的原版未配对节点用其有效键作为后缀，与复刻未配对键做段对齐后缀匹配；两侧都唯一才配"),
                             ("normalization", normalization),
                             ("oracle_path_ancestor_cap", ORACLE_PATH_ANCESTOR_CAP)])
    spec_applied = OrderedDict([("spec_path", cfg.get("spec_path")), ("spec_description", cfg.get("spec_description")),
                                ("tolerances", cfg["tolerances"]),
                                ("text", {"trim": cfg["text_trim"], "compare_aggregate": cfg["compare_aggregate"]}),
                                ("aliases", alias_records),
                                ("ignore_rules", ignored_rules_out)])

    field_support_runtime = OrderedDict()
    for f in FIELDS:
        raw_sup = FIELD_SUPPORT[f]
        obs_o = obs_r = 0
        for nrec in node_reports:
            e = nrec["fields"].get(f)
            if e is None:
                continue
            if e["oracle"] is not None:
                obs_o += 1
            if e["replica"] is not None:
                obs_r += 1
        field_support_runtime[f] = OrderedDict([("oracle_source", raw_sup["oracle"]), ("replica_source", raw_sup["replica"]),
                                                ("comparable", raw_sup["comparable"]), ("observed_oracle_values", obs_o),
                                                ("observed_replica_values", obs_r), ("counts", by_field[f])])

    report = OrderedDict()
    report["schema"] = REPORT_SCHEMA
    report["tool"] = TOOL_NAME
    report["version"] = TOOL_VERSION
    report["created_utc"] = _utc_now()
    report["mode"] = source_info.get("mode")
    report["verdict"] = verdict
    report["exit_code"] = exit_code
    report["verdict_note"] = ("EQUAL 仅表示本次捕获中两端探头都报告的、可比的字段逐项一致；unavailable/ambiguous/截断未决时降为 PARTIAL，"
                              "不代表实机观感/像素验收 PASS。")
    report["hard_mismatches"] = hard
    report["counts"] = counts
    report["sources"] = source_info
    report["capture_params"] = capture_params
    report["selection"] = {"filter": cfg["filter"], "targets": cfg["targets"], "active_only": cfg["active_only"],
                           "total_oracle_nodes": len(oracle_all), "selected_oracle_nodes": len(oracle_sel),
                           "total_replica_nodes": len(replica_all), "selected_replica_nodes": len(replica_sel)}
    report["alignment"] = alignment
    report["spec_applied"] = spec_applied
    report["field_support"] = field_support_runtime
    report["diffs"] = diffs
    report["missing_oracle"] = missing_oracle
    report["missing_replica"] = missing_replica
    report["ambiguous_oracle"] = ambiguous_oracle
    report["ambiguous_replica"] = ambiguous_replica
    report["ignored_nodes"] = ignored_nodes
    report["ignored_fields"] = ignored_fields_flat
    report["unavailable_summary"] = unavailable_summary
    report["warnings"] = list(dict.fromkeys(warnings))
    report["nodes"] = node_reports
    return report


# ════════════════════════════════════════════════════════════════════════
# Markdown 渲染
# ════════════════════════════════════════════════════════════════════════
def _md(s):
    return str(s).replace("\r", " ").replace("\n", " ").replace("|", "\\|")


def _fmt_value(v, maxlen=90):
    if v is None:
        return "null"
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, str):
        s = json.dumps(v, ensure_ascii=False)
        if len(s) > maxlen:
            return s[: max(1, maxlen - 1)] + '…"(len=%d)' % len(v)
        return s
    if isinstance(v, (int, float)):
        return repr(v)
    s = json.dumps(v, ensure_ascii=False, separators=(",", ":"))
    if len(s) > maxlen:
        return s[: max(1, maxlen - 1)] + "…"
    return s


def _fmt_small(x):
    if x is None:
        return "—"
    if isinstance(x, bool):
        return "true" if x else "false"
    if isinstance(x, int):
        return str(x)
    if isinstance(x, float):
        if not math.isfinite(x):      # NaN/Infinity：不能 int(x)（ValueError/OverflowError），照实写出
            return repr(x)
        if x == int(x) and abs(x) < 1e15:
            return str(int(x)) if abs(x) >= 1 else ("%.1f" % x if x != 0 else "0")
        return "%.6g" % x
    return str(x)


def _md_table(headers, rows):
    out = ["| " + " | ".join(_md(h) for h in headers) + " |", "| " + " | ".join("---" for _ in headers) + " |"]
    for row in rows:
        out.append("| " + " | ".join(_md(c) for c in row) + " |")
    return out


def render_markdown(report, max_rows=DEFAULT_MAX_ROWS):
    c = report["counts"]
    L = []
    L.append("# wf_pair_diff 双端即时对拍报告（原版 8767 ↔ D4 复刻 8770）")
    L.append("")
    L.append("- 生成时间（UTC）：%s · 工具：%s v%s · 模式：%s" % (report["created_utc"], report["tool"], report["version"], report["mode"]))
    L.append("- **verdict：`%s`** · exit_code=%s · hard_mismatches=%s" % (report["verdict"], report["exit_code"], report["hard_mismatches"]))
    L.append("- 说明：%s" % report["verdict_note"])
    L.append("- 判定顺序：`diff + missing_oracle + missing_replica > 0` → **DIFF**；否则 `equal == 0` → **UNRESOLVED**；"
             "否则有 `unavailable` / `ambiguous` / 快照截断 → **PARTIAL**；否则 **EQUAL**。")
    L.append("")
    L.append("## 1. 结论计数")
    L.append("")
    rows = [
        ("equal（可比且一致）", c["equal"]),
        ("diff（可比且不一致）", c["diff"]),
        ("missing_oracle（原版缺：仅复刻有/复刻有值）", c["missing_oracle"]),
        ("missing_replica（复刻缺：仅原版有/原版有值）", c["missing_replica"]),
        ("unavailable（有值但端间不可比/不可推导）", c["unavailable"]),
        ("ignored（spec 显式忽略，已记录）", c["ignored"]),
        ("ambiguous（规范化撞名/别名冲突，不配对）", c["ambiguous"]),
        ("hard_mismatches（diff + 两类 missing）", c["hard_mismatches"]),
    ]
    L += _md_table(("指标", "数量"), rows)
    L.append("")
    n = c["nodes"]
    L.append("节点级：aligned=%d · ignored=%d · missing_oracle(仅复刻)=%d · missing_replica(仅原版)=%d · ambiguous_oracle=%d · ambiguous_replica=%d"
             % (n["aligned"], n["ignored"], n["missing_oracle"], n["missing_replica"], n["ambiguous_oracle"], n["ambiguous_replica"]))
    sel = report["selection"]
    L.append("")
    L.append("选区：filter=%r · targets=%s · active_only=%s · 原版节点 %d/%d（选中/总） · 复刻节点 %d/%d（选中/总）"
             % (sel["filter"], sel["targets"] or [], sel["active_only"], sel["selected_oracle_nodes"], sel["total_oracle_nodes"],
                sel["selected_replica_nodes"], sel["total_replica_nodes"]))
    cp = report["capture_params"]
    L.append("捕获参数：max_nodes=%s · max_depth=%s（原版上限 20000/24）· oracle_truncated=%s · replica_truncated(推断)=%s"
             % (cp.get("max_nodes"), cp.get("max_depth"), cp.get("oracle_truncated"), cp.get("replica_truncated")))
    L.append("")

    # ---- sources ----
    L.append("## 2. 数据来源（只读）")
    L.append("")
    for side in SIDES:
        s = report["sources"].get(side) or {}
        L.append("### %s — %s" % (side, s.get("label") or PROBE_LABEL[side]))
        L.append("")
        if s.get("error"):
            e = s["error"]
            L.append("- **FAILED**：%s · kind=%s · detail=%s" % (s.get("url"), e.get("kind"), e.get("detail")))
            L.append("")
            continue
        targs = json.dumps(s.get("tree_args"), ensure_ascii=False) if s.get("tree_args") is not None else "（raw 文件未记录）"
        if s.get("ping_performed"):
            bits = ["url=%s" % s.get("url"), "ping_op=%s" % s.get("op"), "tree_op=%s args=%s" % (s.get("tree_op"), targs)]
            L.append("- " + " · ".join(bits))
            pinfo = ["pid=%s" % s.get("pid"), "port=%s" % s.get("port"), "scene=%s" % s.get("scene"), "fps=%s" % s.get("fps")]
            for k in ("frame", "uptime", "recording", "samples"):
                if k in (s.get("ping_fields") or {}):
                    pinfo.append("%s=%s" % (k, s["ping_fields"][k]))
            L.append("- ping：" + " · ".join(pinfo))
        else:
            L.append("- 离线 raw / 无 ping 元信息（本次未询问该端进程；op 名仅作标注：ping_op=%s · tree_op=%s args=%s）" % (s.get("op"), s.get("tree_op"), targs))
        tag = "tree" if s.get("ping_performed") else "raw"
        extra = ""
        if s.get("pull_created_utc"):
            extra = " · pull_created_utc=%s" % s["pull_created_utc"]
        L.append("- %s：nodes=%s · raw_count=%s · truncated=%s · elapsed_ms=%s · bytes=%s · sha256=%s%s"
                 % (tag, s.get("node_count"), s.get("raw_count"), s.get("truncated"), s.get("elapsed_ms"), s.get("bytes"), s.get("sha256"), extra))
        if s.get("file"):
            L.append("- 原始文件：%s" % s.get("file"))
        L.append("")

    # ---- alignment ----
    al = report["alignment"]
    L.append("## 3. 对齐键与规范化")
    L.append("")
    L.append("- 键优先级：%s" % al["key_priority"])
    L.append("- 规范化：%s" % al["normalization"]["description"])
    L.append("- 去 `(Clone)` 改了键的节点数：oracle=%d · replica=%d" % (al["normalization"]["clone_stripped_nodes"]["oracle"], al["normalization"]["clone_stripped_nodes"]["replica"]))
    L.append("- 命中规则计数：`%s`" % json.dumps(al["rules_matched"], ensure_ascii=False))
    L.append("- tail8 后缀兜底：enabled=%s · matched=%d · ambiguous=%d。%s" % (al["tail_fallback_enabled"], al["tail_fallback_matched"], al["tail_fallback_ambiguous"], al["tail_fallback_rule"]))
    L.append("- ⚠ 原版 `UiNavProbe.PathOfGo` 只向上取 **8 层**名字（`for i < 8 && tr != null`）；D4 `FullPath` 取全路径（≤96 层）。所以原版 depth≥8 的 path 天然只是末 8 段，不是复刻缺父节点。")
    sa = report["spec_applied"]
    if sa.get("spec_path"):
        L.append("- spec：`%s`%s" % (sa["spec_path"], ("（" + sa["spec_description"] + "）") if sa.get("spec_description") else ""))
    else:
        L.append("- spec：未使用")
    L.append("- 有效容差：`%s`" % json.dumps(sa["tolerances"], ensure_ascii=False))
    L.append("- 文本策略：trim=%s · compare_aggregate=%s" % (sa["text"]["trim"], sa["text"]["compare_aggregate"]))
    L.append("")
    L.append("### 3.1 显式别名 alias（oracle 键 → replica 键，均先规范化）")
    L.append("")
    if sa["aliases"]:
        rows = [(a.get("kind", "exact"), a["oracle"], a["replica"], a["origin"], a["hits"], a["reason"] or "—") for a in sa["aliases"]]
        L += _md_table(("类型", "oracle", "replica", "来源", "命中节点", "原因"), rows)
    else:
        L.append("（无）")
    L.append("")
    L.append("### 3.2 显式忽略 ignore")
    L.append("")
    if sa["ignore_rules"]:
        rows = []
        for r in sa["ignore_rules"]:
            hit = "nodes=%d fields=%d" % (r["hits_nodes"], r["hits_fields"])
            rows.append((r["id"], "%s %s" % (r["selector"], r["pattern"]), ",".join(r["fields"]), r["side"], r["reason"], hit))
        L += _md_table(("id", "选择器/模式", "字段", "side", "原因", "命中"), rows)
    else:
        L.append("（无）")
    L.append("")

    # ---- field matrix ----
    L.append("## 4. 字段支持矩阵（来源按探针源码；observed 为本次实际读数）")
    L.append("")
    rows = []
    for f in FIELDS:
        fs = report["field_support"][f]
        rows.append((f, fs["oracle_source"], fs["replica_source"], str(fs["observed_oracle_values"]), str(fs["observed_replica_values"]), fs["comparable"]))
    L += _md_table(("字段", "原版 ui.tree 来源", "复刻 ui.tree 来源", "本次原版有值", "本次复刻有值", "可比性"), rows)
    L.append("")

    # ---- per-field counts ----
    L.append("## 5. 逐字段计数（仅对齐节点对）")
    L.append("")
    rows = []
    for f in FIELDS:
        bf = c["by_field"][f]
        total = sum(bf.values())
        rows.append((f, bf["equal"], bf["diff"], bf["missing_oracle"], bf["missing_replica"], bf["unavailable"], bf["ignored"], total))
    L += _md_table(("字段", "equal", "diff", "missing_oracle", "missing_replica", "unavailable", "ignored", "合计"), rows)
    L.append("")
    L.append("> 注：某字段在某节点对两端都没值时（如非文字节点的 fontSize、无 CanvasGroup 节点的 blocksRaycasts）该字段不适用、不计数；一方有值另一方没有 → 计入 unavailable（缺端值不判 diff）；只有两端都报到才进 equal/diff/ignored。来源与可比性见 §4。")
    L.append("")

    # ---- diffs grouped by root ----
    L.append("## 6. 差异明细（diff / 字段级缺失）")
    L.append("")
    diffs = report["diffs"]
    if not diffs:
        L.append("（无硬差异字段）")
        L.append("")
    else:
        groups = OrderedDict()
        for d in diffs:
            groups.setdefault(d["root"], []).append(d)
        shown = 0
        for root in sorted(groups, key=lambda s: s.casefold()):
            g = groups[root]
            L.append("### 根：`%s`（%d 条）" % (root, len(g)))
            L.append("")
            rows = []
            for d in g:
                if shown >= max_rows:
                    break
                rows.append((d["key"], d["field"], d["status"], _fmt_value(d["oracle"]), _fmt_value(d["replica"]),
                             _fmt_small(d["delta"]), _fmt_small(d["tolerance"]), d["reason"]))
                shown += 1
            if rows:
                L += _md_table(("对齐键", "字段", "状态", "原版值", "复刻值", "差", "容差", "原因"), rows)
            L.append("")
        if len(diffs) > shown:
            L.append("> ⚠ Markdown 仅列前 %d 条（--max-rows 可调），其余 %d 条见 --json 的 `diffs`。" % (shown, len(diffs) - shown))
            L.append("")

    # ---- missing ----
    def render_missing(title, items, kind):
        L.append(title)
        L.append("")
        if not items:
            L.append("（无）")
            L.append("")
            return
        groups = OrderedDict()
        for it in items:
            groups.setdefault(it["root"], []).append(it)
        shown = 0
        for root in sorted(groups, key=lambda s: s.casefold()):
            g = groups[root]
            L.append("### 根：`%s`（%d 个节点）" % (root, len(g)))
            L.append("")
            rows = []
            for it in g:
                if shown >= max_rows:
                    break
                if kind == "oracle_only":
                    detail = []
                    if it.get("kind"):
                        detail.append("kind=%s" % it["kind"])
                    if it.get("interactable") is not None:
                        detail.append("interactable=%s" % _fmt_value(it["interactable"]))
                    if it.get("text") is not None:
                        detail.append("text=%s" % _fmt_value(it["text"], 48))
                    if it.get("sprite") is not None:
                        detail.append("sprite=%s" % _fmt_value(it["sprite"], 32))
                    rows.append((it["key"], it.get("oracle_path"), _fmt_value(it.get("oracle_name")), _fmt_value(it.get("active")),
                                 str(it.get("oracle_depth")), " ".join(detail) or "—"))
                else:
                    detail = []
                    if it.get("components"):
                        detail.append("c=[%s]" % ",".join(it["components"][:6]))
                    if it.get("text") is not None:
                        detail.append("text=%s" % _fmt_value(it["text"], 48))
                    rows.append((it["key"], it.get("replica_path"), _fmt_value(it.get("replica_name")), _fmt_value(it.get("active")),
                                 str(it.get("replica_depth")), " ".join(detail) or "—"))
                shown += 1
            if rows:
                if kind == "oracle_only":
                    L.extend(_md_table(("对齐键", "原版 path", "name", "active", "depth", "原版摘要"), rows))
                else:
                    L.extend(_md_table(("对齐键", "复刻 path", "name", "active", "depth", "复刻摘要"), rows))
            L.append("")
        if len(items) > shown:
            L.append("> ⚠ Markdown 仅列前 %d 个（--max-rows 可调），其余见 --json。" % shown)
            L.append("")

    render_missing("## 7. 仅原版有 → `missing_replica`（复刻缺，共 %d 个节点）" % len(report["missing_replica"]), report["missing_replica"], "oracle_only")
    render_missing("## 8. 仅复刻有 → `missing_oracle`（原版缺，共 %d 个节点）" % len(report["missing_oracle"]), report["missing_oracle"], "replica_only")

    # ---- unavailable summary ----
    L.append("## 9. 不可比摘要（unavailable，不计入 diff；导致 PARTIAL）")
    L.append("")
    us = report["unavailable_summary"]
    if not us:
        L.append("（无）")
        L.append("")
    else:
        rows = []
        for u in us[:max_rows]:
            ex = " · ".join(u["examples"][:3]) + (" …" if u["count"] > 3 else "")
            rows.append((u["field"], u["count"], u["reason"], ex))
        L += _md_table(("字段", "数量", "原因", "示例键（≤3）"), rows)
        L.append("")
        if len(us) > max_rows:
            L.append("> ⚠ 仅列前 %d 组（--max-rows 可调），其余见 --json 的 `unavailable_summary`。" % max_rows)
            L.append("")

    # ---- ignored detail ----
    L.append("## 10. 已忽略明细（ignored，显式记录不静默吞）")
    L.append("")
    if not report["ignored_fields"] and not report["ignored_nodes"]:
        L.append("（无命中）")
        L.append("")
    else:
        if report["ignored_fields"]:
            L.append("### 字段级 ignored（%d 条）" % len(report["ignored_fields"]))
            L.append("")
            rows = []
            for it in report["ignored_fields"][:max_rows]:
                rows.append((it["key"], it["field"], _fmt_value(it["oracle"]), _fmt_value(it["replica"]), it.get("rule_id"), it["reason"]))
            L += _md_table(("对齐键", "字段", "原版值", "复刻值", "规则", "原因"), rows)
            L.append("")
            if len(report["ignored_fields"]) > max_rows:
                L.append("> ⚠ 仅列前 %d 条，其余见 --json。" % max_rows)
                L.append("")
        if report["ignored_nodes"]:
            L.append("### 整节点 ignored（%d 个）" % len(report["ignored_nodes"]))
            L.append("")
            rows = []
            for it in report["ignored_nodes"][:max_rows]:
                rows.append((it.get("side"), it.get("key"), it.get("oracle_path", "—"), it.get("replica_path", "—"), it.get("rule_id"), it.get("reason")))
            L += _md_table(("侧", "键", "oracle path", "replica path", "规则", "原因"), rows)
            L.append("")
            if len(report["ignored_nodes"]) > max_rows:
                L.append("> ⚠ 仅列前 %d 个，其余见 --json。" % max_rows)
                L.append("")

    # ---- ambiguous & warnings ----
    L.append("## 11. 歧义 / 截断 / 警告")
    L.append("")
    amb = report["ambiguous_oracle"] + report["ambiguous_replica"]
    if amb:
        L.append("### 未能对齐的歧义节点（规范化撞名 / 别名冲突 / tail8 后缀歧义；不按出现顺序配对，不计入 missing）")
        L.append("")
        rows = [(a["side"], _fmt_value(a.get("ambiguous_key")), a.get("group_size"), a.get("path"), a.get("reason")) for a in amb[:max_rows]]
        L += _md_table(("side", "撞名键", "同组节点数", "原始 path", "原因"), rows)
        L.append("")
        if len(amb) > max_rows:
            L.append("> ⚠ 仅列前 %d 条，其余见 --json。" % max_rows)
            L.append("")
    if report["warnings"]:
        L.append("### 警告")
        L.append("")
        for wi in report["warnings"]:
            L.append("- " + wi)
        L.append("")
    if not amb and not report["warnings"]:
        L.append("（无）")
        L.append("")
    return "\n".join(L).rstrip() + "\n"


# ════════════════════════════════════════════════════════════════════════
# 子命令
# ════════════════════════════════════════════════════════════════════════
def _summary_line(report):
    c = report["counts"]
    return ("verdict=%s equal=%d diff=%d missing_oracle=%d missing_replica=%d unavailable=%d ignored=%d ambiguous=%d exit=%d"
            % (report["verdict"], c["equal"], c["diff"], c["missing_oracle"], c["missing_replica"], c["unavailable"], c["ignored"], c["ambiguous"], report["exit_code"]))


def cmd_ping(args):
    res = ping_both(args.oracle_port, args.replica_port, args.timeout)
    all_ok = all(res[s]["ok"] for s in SIDES)
    if getattr(args, "json", False):
        print(json.dumps({"schema": PING_SCHEMA, "tool": TOOL_NAME, "version": TOOL_VERSION, "created_utc": _utc_now(),
                          "all_ok": all_ok, "sides": res}, ensure_ascii=False, indent=1))
        return EXIT_OK if all_ok else EXIT_ERROR
    print("%s ping  (oracle -> %s op=%s ; replica -> %s op=%s)" % (TOOL_NAME, url_for(args.oracle_port), PING_OP["oracle"], url_for(args.replica_port), PING_OP["replica"]))
    for side in SIDES:
        r = res[side]
        tag = "[%-7s]" % side
        if r["ok"]:
            f = r["fields"]
            bits = ["REACHABLE", "ok=true"]
            for k in PING_FIELDS[side]:
                if k in f:
                    bits.append("%s=%s" % (k, f[k]))
                else:
                    bits.append("%s=<absent>" % k)
            bits.append("elapsed_ms=%s" % r["elapsed_ms"])
            print("%s %s" % (tag, " ".join(bits)))
        else:
            e = r["error"] or {}
            state = "UNREACHABLE" if not r["reachable"] else "REACHABLE_BUT_FAILED"
            print("%s %s port=%d op=%s elapsed_ms=%s kind=%s detail=%s" % (tag, state, r["port"], r["op"], r["elapsed_ms"], e.get("kind"), e.get("detail")))
    print("verdict: %s" % ("BOTH_OK" if all_ok else "ONE_OR_MORE_FAILED"))
    return EXIT_OK if all_ok else EXIT_ERROR


def _write_bytes(path, data):
    try:
        d = os.path.dirname(os.path.abspath(path))
        if d and not os.path.isdir(d):
            os.makedirs(d, exist_ok=True)
        with open(path, "wb") as f:
            f.write(data)
    except OSError as e:
        raise ToolError("io_error", "cannot write %s: %s" % (path, e))


def _write_text(path, text):
    _write_bytes(path, text.encode("utf-8"))


def cmd_pull(args):
    out_dir = args.out
    try:
        os.makedirs(out_dir, exist_ok=True)
    except OSError as e:
        raise ToolError("io_error", "cannot create output dir %s: %s" % (out_dir, e))
    if not os.path.isdir(out_dir):
        raise ToolError("io_error", "output path is not a directory: %s" % out_dir)
    ports = {"oracle": args.oracle_port, "replica": args.replica_port}
    params = OrderedDict([("max_nodes", int(args.max_nodes)), ("max_depth", int(args.max_depth)),
                          ("active_only", bool(args.active_only)), ("filter", args.filter or ""),
                          ("note", "active_only/filter 是 diff 时的客户端选区；pull 总是尽量拉全量（含非激活节点），raw 文件为服务端原样响应字节")])
    meta = OrderedDict([("schema", META_SCHEMA), ("tool", TOOL_NAME), ("version", TOOL_VERSION), ("created_utc", _utc_now()),
                        ("params", params), ("sides", OrderedDict()), ("warnings", [])])
    any_fail = False
    for side in SIDES:
        port = ports[side]
        rec = OrderedDict([("side", side), ("label", PROBE_LABEL[side]), ("port", port), ("url", url_for(port)),
                           ("ping_op", PING_OP[side]), ("tree_op", "ui.tree")])
        p = ping_side(side, port, args.timeout)
        rec["ping"] = OrderedDict([("reachable", p["reachable"]), ("ok", p["ok"]), ("elapsed_ms", p["elapsed_ms"]),
                                   ("fields", p["fields"]), ("error", p["error"])])
        if not p["ok"]:
            any_fail = True
            rec["ok"] = False
            rec["error"] = p["error"]
            meta["sides"][side] = rec
            print("[pull] %-7s FAILED port=%d ping op=%s kind=%s detail=%s" % (side, port, PING_OP[side], (p["error"] or {}).get("kind"), (p["error"] or {}).get("detail")), file=sys.stderr)
            continue
        try:
            tree = fetch_tree(side, port, args.max_nodes, args.max_depth, args.timeout)
        except ProbeError as e:
            any_fail = True
            rec["ok"] = False
            rec["error"] = e.to_dict()
            meta["sides"][side] = rec
            print("[pull] %-7s FAILED port=%d ui.tree kind=%s detail=%s" % (side, port, e.kind, e.detail), file=sys.stderr)
            continue
        obj, raw, filename = tree["obj"], tree["raw_bytes"], "%s_raw.json" % side
        path = os.path.join(out_dir, filename)
        tmp = path + ".tmp%d" % os.getpid()
        _write_bytes(tmp, raw)
        try:
            os.replace(tmp, path)
        except OSError as e:
            try:
                os.remove(tmp)
            except OSError:
                pass
            raise ToolError("io_error", "cannot finalize %s: %s" % (path, e))
        nodes = obj["nodes"]
        count = obj.get("count")
        if side == "oracle":
            truncated = bool(obj.get("truncated"))
            trunc_note = "reported by probe (truncated)"
        else:
            truncated = (len(nodes) >= int(args.max_nodes))
            trunc_note = "inferred: count>=max_nodes; WfReplicaAgent.ui.tree has no truncated field"
        rec.update(OrderedDict([
            ("ok", True), ("tree_args", tree["args"]), ("elapsed_ms", tree["elapsed_ms"]), ("received_utc", tree["received_utc"]),
            ("pid", p["fields"].get("pid")), ("scene", p["fields"].get("scene")), ("fps", p["fields"].get("fps")),
            ("node_count", len(nodes)), ("raw_count", count if isinstance(count, int) else None),
            ("truncated", truncated), ("truncated_note", trunc_note),
            ("raw_file", filename), ("bytes", len(raw)), ("sha256", _sha256(raw)),
            ("raw_scene", obj.get("scene") if isinstance(obj.get("scene"), str) else None),
        ]))
        if side == "oracle" and isinstance(obj.get("truncated"), bool) and obj.get("truncated"):
            meta["warnings"].append("oracle ui.tree truncated=true：达到 max_nodes=%d" % args.max_nodes)
        if side == "replica" and truncated:
            meta["warnings"].append("replica ui.tree 节点数 %d >= max_nodes=%d，可能被截断（D4 无 truncated 字段）" % (len(nodes), args.max_nodes))
        if isinstance(count, int) and count != len(nodes):
            meta["warnings"].append("%s raw count=%d 与 len(nodes)=%d 不一致" % (side, count, len(nodes)))
        meta["sides"][side] = rec
        print("[pull] %-7s ok pid=%s scene=%s port=%d ui.tree nodes=%d raw_count=%s truncated=%s -> %s (%d bytes sha256=%s)"
              % (side, rec["pid"], rec["scene"], port, len(nodes), count, truncated, path, len(raw), rec["sha256"]))
    meta["ok"] = not any_fail
    meta_path = os.path.join(out_dir, "meta.json")
    _write_text(meta_path, json.dumps(meta, ensure_ascii=False, indent=1) + "\n")
    print("[pull] meta -> %s%s" % (meta_path, "" if not any_fail else "  (PARTIAL: one side failed; meta.ok=false)"))
    return EXIT_OK if not any_fail else EXIT_ERROR


def _source_from_ping(side, port, p, op_args, node_count, raw_count, raw_bytes, obj, elapsed_ms, file_path=None, truncated=None, extra_trunc_note=None):
    s = OrderedDict()
    s["label"] = PROBE_LABEL[side]
    s["port"] = port
    s["url"] = url_for(port)
    s["op"] = PING_OP[side]
    s["tree_op"] = "ui.tree"
    s["tree_args"] = op_args
    s["ping_performed"] = p is not None
    s["ping_fields"] = OrderedDict((k, p["fields"][k]) for k in p["fields"]) if p else OrderedDict()
    s["pid"] = s["ping_fields"].get("pid")
    s["scene"] = s["ping_fields"].get("scene") if s["ping_fields"].get("scene") is not None else (obj.get("scene") if isinstance(obj, dict) and isinstance(obj.get("scene"), str) else None)
    s["fps"] = s["ping_fields"].get("fps")
    s["node_count"] = node_count
    s["raw_count"] = raw_count
    s["truncated"] = truncated
    if extra_trunc_note:
        s["truncated_note"] = extra_trunc_note
    s["elapsed_ms"] = elapsed_ms
    s["bytes"] = len(raw_bytes) if raw_bytes is not None else None
    s["sha256"] = _sha256(raw_bytes) if raw_bytes is not None else None
    if file_path:
        s["file"] = file_path
    s["error"] = None
    return s


def cmd_diff(args):
    # ---------- acquire raw (offline or live) ----------
    live = not (args.dir or args.oracle_raw or args.replica_raw)
    source_info = {"mode": None}
    meta = None
    capture_params = OrderedDict()
    warnings_up = []
    raw_bytes_by_side = {}
    if args.oracle_raw or args.replica_raw:
        if not (args.oracle_raw and args.replica_raw):
            raise ToolError("usage", "--oracle-raw and --replica-raw must be given together (or use --dir DIR, or no raw args to pull live)")
        objs = {}
        for side, path in (("oracle", args.oracle_raw), ("replica", args.replica_raw)):
            obj, raw = _read_raw_file(path, side)
            objs[side] = obj
            raw_bytes_by_side[side] = raw
        source_info["mode"] = "offline_raw"
        for side in SIDES:
            obj, raw = objs[side], raw_bytes_by_side[side]
            source_info[side] = _source_from_ping(side, args.oracle_port if side == "oracle" else args.replica_port, None, None,
                                                  len(obj["nodes"]), obj.get("count") if isinstance(obj.get("count"), int) else None,
                                                  raw, obj, None, file_path=args.oracle_raw if side == "oracle" else args.replica_raw,
                                                  truncated=(bool(obj.get("truncated")) if isinstance(obj.get("truncated"), bool) else None))
        capture_params.update({"max_nodes": None, "max_depth": None, "oracle_truncated": bool(objs["oracle"].get("truncated")) if isinstance(objs["oracle"].get("truncated"), bool) else False,
                               "replica_truncated": bool(objs["replica"].get("truncated")) if isinstance(objs["replica"].get("truncated"), bool) else False})
    elif args.dir:
        d = args.dir
        if not os.path.isdir(d):
            raise ToolError("io_error", "--dir is not a directory: %s" % d)
        meta_path = os.path.join(d, "meta.json")
        if os.path.isfile(meta_path):
            meta = _load_json_file(meta_path, RawError, "meta.json")
            if not isinstance(meta, dict) or meta.get("schema") != META_SCHEMA:
                raise RawError("bad_meta", "%s is not a %s meta file" % (meta_path, META_SCHEMA))
        else:
            warnings_up.append("--dir 下没有 meta.json：只按 raw 文件本身比较（无 pull 时间/参数/哈希可核对）")
        objs = {}
        for side in SIDES:
            p = os.path.join(d, "%s_raw.json" % side)
            mrec = (meta.get("sides") or {}).get(side) if meta else None
            if isinstance(mrec, dict) and mrec.get("ok") is False:
                raise RawError("bad_raw", "meta.json 显示该目录上次 pull 的 %s 失败（%s）；请重新 pull，不读旧 raw" % (side, (mrec.get("error") or {}).get("detail")))
            obj, raw = _read_raw_file(p, side)
            objs[side] = obj
            raw_bytes_by_side[side] = raw
            if isinstance(mrec, dict) and isinstance(mrec.get("sha256"), str) and mrec["sha256"] != _sha256(raw):
                warnings_up.append("%s_raw.json sha256 与 meta.json 不一致（pull 之后被改动过？）" % side)
        source_info["mode"] = "offline_dir"
        for side in SIDES:
            obj, raw = objs[side], raw_bytes_by_side[side]
            mrec = ((meta or {}).get("sides") or {}).get(side) or {}
            pfields = OrderedDict((k, v) for k, v in (mrec.get("ping") or {}).get("fields", {}).items()) if isinstance(mrec.get("ping"), dict) else OrderedDict()
            p = {"fields": pfields} if pfields else None
            src = _source_from_ping(side, args.oracle_port if side == "oracle" else args.replica_port, p, mrec.get("tree_args"),
                                    len(obj["nodes"]), obj.get("count") if isinstance(obj.get("count"), int) else None,
                                    raw, obj, mrec.get("elapsed_ms"), file_path=os.path.join(d, "%s_raw.json" % side),
                                    truncated=(mrec.get("truncated") if isinstance(mrec.get("truncated"), bool) else (bool(obj.get("truncated")) if isinstance(obj.get("truncated"), bool) else None)),
                                    extra_trunc_note=mrec.get("truncated_note"))
            if meta:
                src["pull_created_utc"] = meta.get("created_utc")
                src["pull_node_count"] = mrec.get("node_count")
                src["pull_params"] = meta.get("params")
            source_info[side] = src
        mparams = (meta or {}).get("params") or {}
        capture_params.update({"max_nodes": mparams.get("max_nodes"), "max_depth": mparams.get("max_depth"),
                               "oracle_truncated": bool(objs["oracle"].get("truncated")) if isinstance(objs["oracle"].get("truncated"), bool) else False,
                               "replica_truncated": bool(source_info["replica"].get("truncated"))})
        if isinstance(meta, dict) and isinstance(meta.get("warnings"), list):
            for wi in meta["warnings"]:
                if isinstance(wi, str):
                    warnings_up.append("meta: " + wi)
    else:
        # live
        if args.offline:
            raise ToolError("usage", "--offline needs --dir DIR or both --oracle-raw F --replica-raw F; refusing to touch network")
        p = ping_both(args.oracle_port, args.replica_port, args.timeout)
        for side in SIDES:
            if not p[side]["ok"]:
                e = p[side]["error"] or {}
                raise ProbeError("side_failed", "%s 端 ping 失败（op=%s port=%d）：kind=%s detail=%s" % (side, PING_OP[side], p[side]["port"], e.get("kind"), e.get("detail")),
                                 port=p[side]["port"], op=PING_OP[side], reachable=p[side]["reachable"], side=side)
        trees = {}
        for side in SIDES:
            try:
                trees[side] = fetch_tree(side, args.oracle_port if side == "oracle" else args.replica_port, args.max_nodes, args.max_depth, args.timeout)
            except ProbeError as e:
                e.side = side
                raise
        source_info["mode"] = "live"
        for side in SIDES:
            t = trees[side]
            obj, raw = t["obj"], t["raw_bytes"]
            objs_side = obj
            if side == "oracle":
                truncated = bool(obj.get("truncated"))
                note = "reported by probe (truncated)"
            else:
                truncated = (len(obj["nodes"]) >= int(args.max_nodes))
                note = "inferred: count>=max_nodes; WfReplicaAgent.ui.tree has no truncated field"
            source_info[side] = _source_from_ping(side, t["port"], p[side], t["args"], len(obj["nodes"]),
                                                  obj.get("count") if isinstance(obj.get("count"), int) else None, raw, obj,
                                                  t["elapsed_ms"], file_path=None, truncated=truncated, extra_trunc_note=note)
            source_info[side]["received_utc"] = t["received_utc"]
        objs = {"oracle": trees["oracle"]["obj"], "replica": trees["replica"]["obj"]}
        capture_params.update({"max_nodes": int(args.max_nodes), "max_depth": int(args.max_depth),
                               "oracle_truncated": bool(objs["oracle"].get("truncated")),
                               "replica_truncated": bool(source_info["replica"].get("truncated"))})

    # inherit pull selection when --dir meta exists and CLI didn't specify
    if meta is not None:
        mp = meta.get("params") or {}
        if getattr(args, "filter", None) is None and isinstance(mp.get("filter"), str) and mp.get("filter"):
            args.inherit_filter = mp.get("filter")
        if getattr(args, "active_only", None) is None and mp.get("active_only") is True:
            args.inherit_active_only = True
    cfg = build_config(args)
    capture_params["oracle_truncated"] = bool(capture_params.get("oracle_truncated"))
    capture_params["replica_truncated"] = bool(capture_params.get("replica_truncated"))
    capture_params["upstream_warnings"] = warnings_up

    report = build_report(objs["oracle"], objs["replica"], cfg, source_info, capture_params)

    md = render_markdown(report, max_rows=args.max_rows)
    wrote_any = False
    if args.json:
        _write_text(args.json, json.dumps(report, ensure_ascii=False, indent=1) + "\n")
        wrote_any = True
    if args.md:
        _write_text(args.md, md)
        wrote_any = True
    if args.json:
        print("[diff] json -> %s" % args.json)
    if args.md:
        print("[diff] md   -> %s" % args.md)
    if wrote_any:
        print(_summary_line(report))
    else:
        sys.stdout.write(md)
        sys.stdout.flush()
    return report["exit_code"]


def _read_raw_file(path, side):
    try:
        with open(path, "rb") as f:
            raw = f.read()
    except OSError as e:
        raise RawError("io_error", "cannot read %s raw file %s: %s" % (side, path, e))
    try:
        obj = json.loads(raw.decode("utf-8-sig"))
    except (UnicodeDecodeError, ValueError, json.JSONDecodeError) as e:
        raise RawError("bad_json", "%s raw file %s is not valid JSON: %s" % (side, path, e))
    if not isinstance(obj, dict):
        raise RawError("bad_raw", "%s raw file %s: top level must be a JSON object, got %s" % (side, path, type(obj).__name__))
    if obj.get("ok") is not True:
        raise RawError("bad_raw", "%s raw file %s: ok is not true (error=%r)" % (side, path, obj.get("error")))
    if not isinstance(obj.get("nodes"), list):
        raise RawError("bad_raw", "%s raw file %s: nodes[] missing or not a list (keys=%s)" % (side, path, sorted(obj.keys())))
    return obj, raw


# ════════════════════════════════════════════════════════════════════════
# argparse
# ════════════════════════════════════════════════════════════════════════
def _port(v):
    try:
        n = int(v)
    except ValueError:
        raise argparse.ArgumentTypeError("port must be an integer 1..65535")
    if not (1 <= n <= 65535):
        raise argparse.ArgumentTypeError("port must be 1..65535")
    return n


def _pos_float(v):
    try:
        f = float(v)
    except ValueError:
        raise argparse.ArgumentTypeError("must be a number")
    if not math.isfinite(f) or f <= 0:
        raise argparse.ArgumentTypeError("must be a positive finite number")
    return f


def _nonneg_float(v):
    try:
        f = float(v)
    except ValueError:
        raise argparse.ArgumentTypeError("must be a number")
    if not math.isfinite(f) or f < 0:
        raise argparse.ArgumentTypeError("must be a finite number >= 0")
    return f


def _max_nodes(v):
    try:
        n = int(v)
    except ValueError:
        raise argparse.ArgumentTypeError("must be an integer")
    if not (1 <= n <= ORACLE_MAX_NODES):
        raise argparse.ArgumentTypeError("must be 1..%d (原版 UiTree max_nodes 上限)" % ORACLE_MAX_NODES)
    return n


def _max_depth(v):
    try:
        n = int(v)
    except ValueError:
        raise argparse.ArgumentTypeError("must be an integer")
    if not (1 <= n <= ORACLE_MAX_DEPTH):
        raise argparse.ArgumentTypeError("must be 1..%d (原版 UiTree max_depth 上限)" % ORACLE_MAX_DEPTH)
    return n


def _max_rows(v):
    try:
        n = int(v)
    except ValueError:
        raise argparse.ArgumentTypeError("must be an integer")
    if n < 0:
        raise argparse.ArgumentTypeError("must be >= 0")
    return n


def build_parser():
    common = argparse.ArgumentParser(add_help=False)
    oracle_default = _env_port(ORACLE_PORT_ENV, DEFAULT_ORACLE_PORT)
    replica_default = _env_port(REPLICA_PORT_ENV, DEFAULT_REPLICA_PORT)
    common.add_argument("--oracle-port", type=_port, default=oracle_default, help="原版离线 mod AgentBridgeProbe 端口（默认 8767；env WF_AGENT_PORT 可改，非法值回落 8767；本参数优先于 env）")
    common.add_argument("--replica-port", type=_port, default=replica_default, help="D4 WfReplicaAgent 端口（默认 8770；env WF_D4_AGENT_PORT 可改，非法值回落 8770；本参数优先于 env）")
    common.add_argument("--timeout", type=_pos_float, default=DEFAULT_TIMEOUT, help="单次 HTTP 超时秒（默认 35；原版主线程排队上限 30 s）")

    p = argparse.ArgumentParser(prog="wf_pair_diff.py", description="原版(8767) ↔ D4 复刻(8770) 双端即停即比只读 CLI（wf-pair-diff）",
                                formatter_class=argparse.RawDescriptionHelpFormatter, epilog=__doc__)
    sub = p.add_subparsers(dest="cmd", metavar="{ping,pull,diff}")

    sp = sub.add_parser("ping", parents=[common], help="同时 ping 两端进程/场景（只读）")
    sp.add_argument("--json", action="store_true", help="输出机器可读 JSON")

    sp = sub.add_parser("pull", parents=[common], help="从两端各拉一份 ui.tree 原样响应到 DIR")
    sp.add_argument("--out", required=True, metavar="DIR", help="输出目录：写 oracle_raw.json / replica_raw.json / meta.json")
    sp.add_argument("--max-nodes", type=_max_nodes, default=DEFAULT_MAX_NODES, help="ui.tree 节点上限（默认/最大 20000；原版上限）")
    sp.add_argument("--max-depth", type=_max_depth, default=DEFAULT_MAX_DEPTH, help="ui.tree 深度上限（默认/最大 24；原版上限）")
    sp.add_argument("--active-only", action="store_true", default=False, help="选区：只比 active=true 的节点（pull 仍拉全量原样响应，写入 meta.params 供 diff --dir 继承）")
    sp.add_argument("--filter", default=None, metavar="SUBSTR", help="选区：路径/名字包含 SUBSTR（不区分大小写）；写入 meta.params 供 diff --dir 继承")

    sp = sub.add_parser("diff", parents=[common], help="归一化比较并出 Markdown/JSON；离线吃 raw 文件或 --dir，否则现拉")
    sp.add_argument("--dir", metavar="DIR", help="读 pull 输出目录（oracle_raw.json / replica_raw.json / 可选 meta.json）")
    sp.add_argument("--oracle-raw", metavar="FILE", help="原版 ui.tree 原始响应 JSON（与 --replica-raw 成对；离线）")
    sp.add_argument("--replica-raw", metavar="FILE", help="复刻 ui.tree 原始响应 JSON（与 --oracle-raw 成对；离线）")
    sp.add_argument("--offline", action="store_true", help="禁止联网：要求 --dir 或成对 raw 文件")
    sp.add_argument("--spec", metavar="FILE", help="spec JSON：tolerances / normalize / text / alias / ignore / tail_fallback")
    sp.add_argument("--alias", action="append", default=[], metavar="ORACLE_PATH=REPLICA_PATH", help="显式别名（可多次）：精确 ORACLE_PATH=REPLICA_PATH，或前缀子树 ORACLE_ROOT/*=REPLICA_ROOT/*（最长前缀优先；键值按当前规范化规则归一）")
    sp.add_argument("--tol-float", type=_nonneg_float, default=None, metavar="X", help="通用浮点容差（默认 0.0001）：覆盖 tolerances.float；未在 spec.tolerances 单独指定的 fontSize/alpha/material 也跟随。整数标量始终严格")
    sp.add_argument("--trim", action="store_true", default=False, help="文本比较前两端 trim（默认不 trim，逐字比）")
    sp.add_argument("--compare-aggregate-text", action="store_true", default=False, help="强制逐字比较原版可点节点的子树聚合 text（默认 unavailable/representation）")
    sp.add_argument("--no-strip-clone", action="store_true", default=False, help="规范化时不去段尾 (Clone)")
    sp.add_argument("--no-tail-fallback", action="store_true", default=False, help="关闭原版 depth>=8 截断路径的 tail8 后缀兜底配对")
    sp.add_argument("--active-only", dest="active_only", action="store_const", const=True, default=None, help="只比 active=true 的节点（离线 --dir 且 meta.params.active_only=true 时默认继承）")
    sp.add_argument("--include-inactive", dest="active_only", action="store_const", const=False, help="显式包含非激活节点（覆盖继承）")
    sp.add_argument("--filter", default=None, metavar="SUBSTR", help="选区：原始 path/name 包含 SUBSTR（不区分大小写）；--dir 时默认继承 meta.params.filter")
    sp.add_argument("--targets", action="append", default=[], metavar="A,B", help="选区：逗号分隔多个子串，任一命中原始 path/name 即可（OR；可与 --filter 叠加）")
    sp.add_argument("--max-rows", type=_max_rows, default=DEFAULT_MAX_ROWS, help="Markdown 每类明细最多列多少行（默认 200；JSON 不截）")
    sp.add_argument("--max-nodes", type=_max_nodes, default=DEFAULT_MAX_NODES, help="现拉时 ui.tree 节点上限（默认/最大 20000）")
    sp.add_argument("--max-depth", type=_max_depth, default=DEFAULT_MAX_DEPTH, help="现拉时 ui.tree 深度上限（默认/最大 24）")
    sp.add_argument("--md", metavar="FILE", help="Markdown 报告输出路径（不给 --md/--json 时打印到 stdout）")
    sp.add_argument("--json", metavar="FILE", help="JSON 报告输出路径（全量，不受 --max-rows 截断）")
    return p


def main(argv=None):
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(errors="replace")
        except Exception:
            pass
    parser = build_parser()
    args = parser.parse_args(argv)
    if not getattr(args, "cmd", None):
        parser.print_help()
        return EXIT_OK
    try:
        if args.cmd == "ping":
            return cmd_ping(args)
        if args.cmd == "pull":
            return cmd_pull(args)
        if args.cmd == "diff":
            return cmd_diff(args)
        parser.error("unknown command")
    except ToolError as e:
        side = getattr(e, "side", None)
        prefix = "[%s] " % side if side else ""
        print("wf_pair_diff: error (%s): %s%s" % (e.kind, prefix, e.detail), file=sys.stderr)
        return EXIT_ERROR
    except BrokenPipeError:
        return EXIT_ERROR


if __name__ == "__main__":
    sys.exit(main())
