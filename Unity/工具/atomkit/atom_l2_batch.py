# -*- coding: utf-8 -*-
"""atomkit · atom_l2_batch.py — 原子引擎 Player L2 定向证据批处理（运行 + 日志抽取 + 汇总）。

用途（会话496 起）：把「一个 manifest = 一批 WarpforgePlayer 定向夹具场景」一次跑完，
逐场景打印状态行，并把每个场景日志里的结构化读数（<PREFIX>_RESULT / countersBefore/After /
原子引擎[ 事件 / NOT_HIT / _AFTER_PLAY / END / planReadOnly snapshot / 盘面单位 …）抽成
summary.json + summary.md。只读日志与运行测试夹具，不改产品/断言/台账。🔶 工具（非原版）。

三种用法
--------
1) 实跑一批（每个场景一个全新进程、全新隔离存档根，顺序执行）::

    python -I -X utf8 d:/4/Unity/工具/atomkit/atom_l2_batch.py run \
        --manifest d:/4/_tmp_view/s496_atoms/v7_l2.tsv \
        [--only NAME1,NAME2] [--root OUT_ROOT] [--player EXE] [--env K=V ...]

2) 只离线解析一份已有日志（不跑游戏；单测/复算/复用旧证据）::

    python -I -X utf8 d:/4/Unity/工具/atomkit/atom_l2_batch.py run \
        --replay-log d:/4/_tmp_view/s495_atoms/player/logs/S495d_ATOM_ASH45.log \
        --prefix ATOM_ASH45 --out d:/4/_tmp_view/s496_agents/method/replay_ash45

3) 只看计划（不启动进程、不写文件）::

    python -I -X utf8 ... run --manifest M.tsv --dry-run

默认环境约定 = 沿用 `_tmp_view/s495_atoms/run_fixture.py`：
  WF_REPLICA_SAVE_ROOT=<root>/iso_<name>（每次运行前清空重建）
  WF_BATTLE_TRACE_DIR=<root>/rt_<name>（每次运行前清空重建，battle_trace.jsonl 写到其中）
  WF_AUTODRIVE_TEST_FIXTURE=<fixture>（fixture='-' 时不设，即自然局对照）
  argv = <player> -wfscene Battle -wfdrive -wfshot <root>/shots/<name>/x.png -wfquit <wfquit默认240> -logFile <root>/logs/<name>.log
  并先移除继承环境里的 WF_AUTODRIVE_TEST_ENV / _SEAT / _FIXTURE。
日志/标准输出：<root>/logs/<name>.log、<root>/logs/<name>.stdout.log；汇总：<root>/summary.json、<root>/summary.md。

Manifest（TSV 带表头，或 JSON 列表 / {"defaults":{},"scenarios":[]}）
------------------------------------------------------------------------
必填列：name（唯一，输出文件名用）、fixture（如 ATOM_DA50；'-' = 自然局对照）。
可选列：
  prefix           夹具日志标签前缀；默认 = fixture（fixture='-' 时无前缀，仅抽自然局通用读数）
  card             过滤 原子引擎[...]·<card>· 事件的卡 id（逗号分隔多个）；'*' = 不过滤；
                   缺省 = prefix 去掉开头 'ATOM_'（如 ATOM_DA50→DA50）；过滤后 0 条但有原子事件时
                   自动保留全部并记 warning（如 e01e8e… 长 id 卡），绝不因名字口径丢读数。
  expect_result    yes/no；给了就参与 PASS/FAIL 判定（yes = 必须见 <prefix>_RESULT）
  expect_counters  形如 executions=1,buffed=8,steps=2,declined=0,drift=0；逐项比对 countersAfter
  wfquit           透传 -wfquit，默认 240（秒数值或任意串）
  timeout_s        本场景墙钟上限，默认 300（超时杀进程记 TIMEOUT，继续下一场景）
  env              该场景额外环境变量 'K=V;K2=V2'（JSON 可为对象）；命令行 --env 追加且优先
  extra_args       追加到 argv 末尾的额外参数（空格分隔）
  notes            备注（原样进 summary）
其它未知列放进 rec["extras"] 不报错。以 # 开头的行与空行忽略。

读数口径
--------
* 只信 WarpforgePlayer 自己写的 <logFile> 日志；std.stdout.log 另存不混入。
* 夹具行 = 含 '[TEST-FIXTURE]' 的行，正文取标记之后；标签形如 `<P> <label>: <content>` 或
  `<P>_<LABEL>: <content>`；`BEGIN ...` / `END ...` / `ensureMyTurn:` / `settleTurnStart:` / `energy ` 为公共行。
* 编码容错：utf-8(-sig) 严格优先；失败退 utf-16（有 BOM）→ gb18030 → utf-8 replace；CRLF/CR/LF 混排用 splitlines()。
* RESULT / AFTER_PLAY 行用括号感知的 k=v 解析：`[ ... ]` 内为嵌套 k=v（值可含空格，如 name=Boss Zagstruk），
  `[ #0 ... #1 ... ]` 为列表；`countersAfter[executions=1 ...]` → 整数字典。
* 计数增量 Δ = countersAfter − countersBefore（同名字段逐项相减）；主计数取 RESULT 行（否则取 play: 行的
  countersBefore 与 countersText=）；全部 counters* 快照另存 rec["counter_snapshots"]。
* 原子事件 = 任何夹具行里 <E##> 分条后以 `原子引擎[` 开头的原文整条（去重、保序），解析 engine/card/phase
  与条目尾 `计数[...]`；原文逐字保留在 text，summary.md 逐条列出供直接引用。
* "是否见 RESULT" = RESULT_SEEN；状态 STATUS ∈ RESULT / NOT_HIT / AFTER_PLAY_ONLY / NO_RESULT / NO_FIXTURE_LINES / NO_LOG。

退出码（run 批模式）：0 = 选中场景全部 rc=0 且无期望不符；1 = 有期望不符（PASS/FAIL 判定 FAIL）；
3 = 有场景 rc≠0/超时/缺日志；2 = 用法/manifest 错；130 = 被中断。
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import io
import json
import os
import re
import shutil
import subprocess
import sys
import time
from datetime import datetime
from pathlib import Path

VERSION = "1.0.0"
TOOL_TAG = "atomkit.atom_l2_batch"
MARKER = "[TEST-FIXTURE]"
DEFAULT_ROOT_REL = "_tmp_view/s496_atoms/player"
DEFAULT_PLAYER_REL = "_tmp_view/player/WarpforgePlayer.exe"

# ----------------------------------------------------------------------------- 基础工具


def repo_root_default() -> Path:
    """脚本位于 <repo>/Unity/工具/atomkit/atom_l2_batch.py → parents[3] = <repo>。"""
    return Path(__file__).resolve().parents[3]


def now_iso() -> str:
    return datetime.now().astimezone().isoformat(timespec="seconds")


def sha_md5_file(path) -> dict:
    """流式算 sha256/md5/size；文件不存在返回 None 字段。"""
    p = Path(path)
    out = {"bytes": None, "sha256": None, "md5": None}
    if not p.is_file():
        return out
    h1 = hashlib.sha256()
    h2 = hashlib.md5()
    n = 0
    with open(p, "rb") as f:
        while True:
            b = f.read(4 * 1024 * 1024)
            if not b:
                break
            h1.update(b)
            h2.update(b)
            n += len(b)
    out.update(bytes=n, sha256=h1.hexdigest(), md5=h2.hexdigest())
    return out


def decode_bytes(raw: bytes):
    """返回 (text, encoding_used, replacement_chars)。容错 BOM/UTF-16/GB18030/坏字节。"""
    if raw.startswith(b"\xff\xfe") or raw.startswith(b"\xfe\xff"):
        try:
            return raw.decode("utf-16"), "utf-16", 0
        except UnicodeDecodeError:
            pass
    try:
        return raw.decode("utf-8-sig"), "utf-8", 0
    except UnicodeDecodeError:
        pass
    try:
        return raw.decode("gb18030"), "gb18030", 0
    except UnicodeDecodeError:
        pass
    t = raw.decode("utf-8", errors="replace")
    return t, "utf-8-replace", t.count("\ufffd")


# ----------------------------------------------------------------------------- k=v 解析

_KEY_RE = re.compile(r"[A-Za-z_][A-Za-z0-9_#()\-]*=")
# 裸值终止前瞻：空白后紧跟 `key=` 或 `key[`（带括号组的无等号字段，如 targetBefore[...]）
_KEY_OR_GROUP_RE = re.compile(r"[A-Za-z_][A-Za-z0-9_#()\-]*[=\[]")
_KEY_BR_RE = re.compile(r"[A-Za-z_][A-Za-z0-9_#()\-]*(?=\[)")
_INT_RE = re.compile(r"^-?\d+$")


def _num(v: str):
    s = v.strip()
    if _INT_RE.match(s):
        try:
            return int(s)
        except ValueError:
            return s
    if s == "True":
        return True
    if s == "False":
        return False
    return s


def _read_bracket(s: str, i: int):
    """s[i]=='['；返回 (内部原文, 右括号之后的下标)。"""
    depth = 0
    j = i
    n = len(s)
    while j < n:
        c = s[j]
        if c == "[":
            depth += 1
        elif c == "]":
            depth -= 1
            if depth == 0:
                return s[i + 1 : j], j + 1
        j += 1
    return s[i + 1 :], n  # 未闭合：容错取到行尾


_LIST_MARK_RE = re.compile(r"(?:^|\s)#\d+(?=\s|$)")


def _parse_list(inner: str):
    """' #0 slot=0 #1 slot=2' / ' #0 slot=1[id=EC7 ...] #1 slot=2[...]' → list[dict]。"""
    marks = list(re.finditer(r"(?:^|\s)#(\d+)\s?", inner))
    items = []
    for k, m in enumerate(marks):
        end = marks[k + 1].start() if k + 1 < len(marks) else len(inner)
        chunk = inner[m.end() : end].strip()
        d = parse_kv(chunk) if chunk else {}
        d = {kk: vv for kk, vv in d.items() if kk != "_junk"}
        if len(d) == 1 and isinstance(d.get("slot"), dict):
            d = d["slot"]  # 'slot=1[id=… …]' → {'slot':1,'id':…}
        items.append(d)
    return items


def _parse_bracket_inner(inner: str):
    t = inner.strip()
    if not t:
        return ""
    if _LIST_MARK_RE.search(t):
        return _parse_list(t)
    if _KEY_RE.match(t) or _KEY_BR_RE.match(t):
        d = parse_kv(t)
        if d and "_junk" not in d:
            return d
        if len(d) > 1:
            return {k: v for k, v in d.items() if k != "_junk"}
    return t


def parse_kv(s: str) -> dict:
    """括号感知的 k=v 解析（保序）。容错：未识别片段收进 _junk（调用方通常丢弃）。"""
    out = {}
    n = len(s)
    i = 0
    while i < n:
        while i < n and s[i].isspace():
            i += 1
        if i >= n:
            break
        m = _KEY_RE.match(s, i)
        if not m:
            mb = _KEY_BR_RE.match(s, i)
            if mb and mb.end() > i and mb.end() < n and s[mb.end()] == "[":
                # 无等号、紧跟括号组的字段：targetBefore[...] / countersAfter[...] / list[...]
                key = mb.group(0)
                inner, i = _read_bracket(s, mb.end())
                out[key] = _parse_bracket_inner(inner)
                continue
            j = i
            while j < n and not s[j].isspace():
                j += 1
            out.setdefault("_junk", []).append(s[i:j])
            i = j
            continue
        key = m.group(0)[:-1]
        i = m.end()
        if i < n and s[i] == "[":
            inner, i = _read_bracket(s, i)
            out[key] = _parse_bracket_inner(inner)
            continue
        # 裸值：读到「空白后紧跟 key=」或行尾；空白后不是 key= 视为值的一部分（name=Boss Zagstruk）
        j = i
        while j < n:
            if s[j].isspace():
                k = j
                while k < n and s[k].isspace():
                    k += 1
                if k >= n or _KEY_OR_GROUP_RE.match(s, k):
                    break
                j = k
                continue
            if s[j] == "[" and j > i:
                break  # 形如 slot=1[id=...]：标量后紧跟括号组
            j += 1
        val = s[i:j].strip()
        i = j
        if i < n and s[i] == "[":
            inner, i2 = _read_bracket(s, i)
            i = i2
            b = _parse_bracket_inner(inner)
            if isinstance(b, dict) and key == "slot":
                merged = {"slot": _num(val)}
                merged.update(b)
                out[key] = merged
            elif isinstance(b, dict):
                merged = {"_prefix": _num(val)}
                merged.update(b)
                out[key] = merged
            else:
                out[key] = [val, b]
        else:
            out[key] = _num(val)
    return out


_COUNTER_RE = re.compile(r"\b(counters[A-Za-z]*)\[([^\]]*)\]")
_COUNTERS_TEXT_RE = re.compile(r"\bcountersText=([0-9A-Za-z_=,\-]+)")
_TRAIL_COUNT_RE = re.compile(r"计数\[([^\]]*)\]")


def parse_counter_values(inner: str) -> dict:
    d = {}
    for m in re.finditer(r"([A-Za-z_][A-Za-z0-9_]*)=(-?\d+)", inner):
        d[m.group(1)] = int(m.group(2))
    return d


def counter_delta(before, after) -> dict:
    if not isinstance(after, dict) or not after:
        return {}
    out = {}
    for k, v in after.items():
        if not isinstance(v, (int, float)) or isinstance(v, bool):
            continue
        b = before.get(k, 0) if isinstance(before, dict) else 0
        out[k] = v - (b if isinstance(b, (int, float)) and not isinstance(b, bool) else 0)
    return out


# ----------------------------------------------------------------------------- 事件与夹具行

_EVENT_RE = re.compile(r"<E(\d+)>")
_ATOM_HEAD_RE = re.compile(r"^原子引擎\[(?P<engine>[^\]]+)\]·(?P<card>[^·]+)·(?P<phase>[^：:]+)[：:]\s*(?P<body>.*)$", re.S)


def split_events(text: str):
    """'<E25>… <E26>…' → [(eid, text), …]；无 <E#> 标记返回 []。"""
    parts = _EVENT_RE.split(text)
    out = []
    for k in range(1, len(parts) - 1, 2):
        out.append(("E" + parts[k], parts[k + 1].strip()))
    return out


def parse_atom_entry(eid: str, text: str):
    """一条 <E##> 事件；若是原子引擎条返回结构化 dict，否则 None。"""
    if not text.startswith("原子引擎["):
        return None
    m = _ATOM_HEAD_RE.match(text)
    rec = {"event_id": eid, "engine": None, "card": None, "phase": None, "text": text, "counters": {}}
    if m:
        rec["engine"] = m.group("engine").strip()
        rec["card"] = m.group("card").strip()
        rec["phase"] = m.group("phase").strip()
        body = m.group("body")
        kind = None
        if "组合步骤" in body or "组合结算完成" in body:
            kind = "combo_step" if "组合步骤" in body else "combo_summary"
        else:
            kind = "engine_step"
        rec["kind"] = kind
    cm = None
    for cm in _TRAIL_COUNT_RE.finditer(text):
        pass
    if cm:
        rec["counters"] = parse_counter_values(cm.group(1))
    return rec


def parse_units(text: str):
    """盘面 dump `[p0s4 id=ASH1 name=… hp=33/35 …]` → list[dict]。"""
    units = []
    for m in re.finditer(r"\[(p(\d+)s(\d+))\s+(id=[^\]]*?)(?=\]|\[)", text):
        kv = parse_kv(m.group(4))
        kv = {k: v for k, v in kv.items() if k != "_junk"}
        u = {"seat": int(m.group(2)), "slot": int(m.group(3))}
        u.update(kv)
        units.append(u)
    return units


def _clean_junk(d: dict) -> dict:
    if not isinstance(d, dict):
        return d
    out = {}
    for k, v in d.items():
        if k == "_junk":
            continue
        if isinstance(v, dict):
            v = _clean_junk(v)
        out[k] = v
    return out


HEAD_SCALARS = (
    "card", "playCode", "code", "energy", "energyBefore", "energyAfter", "handIdx", "handCount",
    "targetSlot", "chosenSlot", "landedSlot", "onBoard", "alive", "faceDown", "hasAmbush",
    "hurtRequested", "hurtReturnedDealt", "ecstasyX", "ec7Slot", "ec7Alive", "painAmount",
    "aiRoundsWaited", "roundsWaited", "targetPick", "path", "okPlays", "wolvesOnBoard",
    "qualifiedAdjacentCount", "expectedBuffed", "targetStillAtSlot", "plays", "selfSlot",
)
HEAD_ENTITIES = (
    "targetBefore", "targetAfter", "chosenBefore", "chosenAfter", "self", "myWarlordBefore",
    "myWarlordAfter", "foeWarlordBefore", "foeWarlordAfter", "myWarlord", "foeWarlord",
    "target", "ec7",
)
ENTITY_KEYS_SHOWN = ("id", "name", "slot", "hp", "atk", "rng", "armour", "alive", "stun", "isStunned", "exhausted", "remnant")


def _entity_brief(d: dict) -> str:
    parts = []
    for k in ENTITY_KEYS_SHOWN:
        if k in d:
            v = d[k]
            if k == "name" and isinstance(v, str) and " " in v:
                v = '"%s"' % v
            parts.append("%s=%s" % (k, v))
    return " ".join(parts) if parts else fmt_compact(d)


def fmt_compact(v, _depth=0) -> str:
    """单行紧凑显示（嵌套括号）。"""
    if isinstance(v, dict):
        parts = []
        for k, x in v.items():
            if k == "_prefix":
                continue
            if isinstance(x, dict):
                parts.append("%s[%s]" % (k, fmt_compact(x, _depth + 1)))
            elif isinstance(x, list):
                parts.append("%s[%s]" % (k, fmt_compact(x, _depth + 1)))
            else:
                sx = str(x)
                if k == "name" and isinstance(x, str) and (" " in x):
                    sx = '"%s"' % x
                parts.append("%s=%s" % (k, sx))
        if isinstance(v.get("_prefix"), (int, float, str)) and "_prefix" in v:
            return "%s[%s]" % (v["_prefix"], " ".join(parts))
        return " ".join(parts)
    if isinstance(v, list):
        items = []
        for i, x in enumerate(v):
            if isinstance(x, dict):
                slot = x.get("slot")
                inner = fmt_compact({k: y for k, y in x.items() if k != "slot"})
                if slot is not None and len(x) > 1:
                    items.append("#%s slot=%s[%s]" % (i, slot, inner))
                elif slot is not None:
                    items.append("#%s slot=%s" % (i, slot))
                else:
                    items.append("#%s %s" % (i, inner))
            else:
                items.append("#%s %s" % (i, fmt_compact(x)))
        return " ".join(items)
    return str(v)


def headline(fields: dict) -> str:
    """一行关键值：标量 + 实体摘要。"""
    parts = []
    for k, v in fields.items():
        if k.startswith("counters"):
            continue
        if isinstance(v, (str, int, float, bool)):
            if isinstance(v, str) and len(v) > 60:
                continue
            if k == "card" or k in HEAD_SCALARS:
                parts.append("%s=%s" % (k, v))
    seen = set()
    for k in HEAD_ENTITIES:
        if k in fields and isinstance(fields[k], dict) and k not in seen:
            seen.add(k)
            parts.append("%s{%s}" % (k, _entity_brief(fields[k])))
    return " ".join(parts)


# ----------------------------------------------------------------------------- 日志抽取


_AUTO_PFX_RE = re.compile(r"\[TEST-FIXTURE\]\s+([A-Za-z0-9_]+?)(?:_RESULT|_AFTER_PLAY|_NOT_HIT[A-Za-z_]*)(?=[\s:]|$)")


_ANY_TOK_RE = re.compile(r"\[TEST-FIXTURE\]\s+([A-Za-z][A-Za-z0-9_]*?)(?=[\s:])")
_GENERIC_TOKENS = {"BEGIN", "END", "ensureMyTurn", "settleTurnStart", "energy", "TRACE"}


def auto_prefix(text: str):
    """从日志正文猜夹具前缀：优先 `<P>_RESULT` / `<P>_AFTER_PLAY` / `<P>_NOT_HIT…`；
    否则取夹具行里出现最多、非公共的首个 token（如 `PRAY655_SOR15: …` / `GOF79 def: …`）。查不到返回 ''。"""
    m = _AUTO_PFX_RE.search(text)
    if m:
        return m.group(1)
    counts = {}
    for tm in _ANY_TOK_RE.finditer(text):
        t = tm.group(1)
        if t in _GENERIC_TOKENS:
            continue
        counts[t] = counts.get(t, 0) + 1
    if counts:
        # 出现次数最多者；并列取更长的（前缀而不是它截断的子串）
        return max(counts.items(), key=lambda kv: (kv[1], len(kv[0])))[0]
    return ""


def parse_log_text(text: str, prefix: str = None, cards=None):
    """从已解码日志文本抽读数。返回 readings dict（不含 rc/耗时等运行元数据）。
    prefix=None → 自动猜（auto_prefix）；prefix='' → 不按前缀过滤，只收公共行（自然局对照）。"""
    if prefix is None:
        prefix = auto_prefix(text)
    result = {
        "prefix": prefix, "cards": list(cards or []),
        "encoding": "utf-8", "replacement_chars": 0,
        "fixture_lines": 0, "lifecycle": [], "begin": None, "end": None,
        "def": None, "plan": None, "result_seen": False, "result_raw": None, "result": None,
        "after_play": None, "not_hit": None, "counters_before": {}, "counters_after": {},
        "counters_delta": {}, "counters_text": None, "counter_snapshots": [],
        "atom_events": [], "atom_event_sets": [], "events_count": {}, "raw_atom_lines": [],
        "boards": {}, "groups": {}, "labelled_keys": {}, "status": "NO_FIXTURE_LINES", "diag": [], "warnings": [],
    }
    lines = text.splitlines()
    pfx = prefix or ""
    labelled = {}       # key → list[(content, raw_body)]
    generic = []        # lifecycle raw bodies
    raw_atom_lines = []
    events_count = {}

    def is_ours_token(tok: str) -> bool:
        if not pfx:
            return False
        return tok == pfx or tok.startswith(pfx + "_")

    for line in lines:
        pos = line.find(MARKER)
        if pos < 0:
            if "原子引擎[" in line:
                raw_atom_lines.append(line.strip())
            continue
        body = line[pos + len(MARKER):].strip()
        if not body:
            continue
        if body.startswith("BEGIN "):
            generic.append(("BEGIN", body))
            continue
        if body.startswith("END "):
            generic.append(("END", body))
            continue
        tok, _, remainder = body.partition(" ")
        remainder = remainder.strip()
        if not pfx:
            # 无前缀（自然局对照 / 猜不到前缀）：只收公共生命周期行
            generic.append(("common", body))
            continue
        if is_ours_token(tok) or tok.rstrip(":") == pfx:
            result["fixture_lines"] += 1
            if tok.rstrip(":") == pfx:
                # <P> label: content | <P> countersText=... | <P>: message（无标签消息）
                if tok != pfx:
                    label, content = "", remainder  # `<P>: message`（无标签消息）
                else:
                    mm = re.match(r"([^\s:=\[]+)([:=]?)\s*(.*)$", remainder, re.S)
                    if mm:
                        label = mm.group(1)
                        content = mm.group(3)
                    else:
                        label, content = "", remainder
                labelled.setdefault(label, []).append((content, body))
            else:
                label = tok[len(pfx) + 1:].rstrip(":").lstrip("_")
                labelled.setdefault(label, []).append((remainder, body))
        else:
            # 公共行（无前缀）：BEGIN/END/ensureMyTurn / settleTurnStart / energy / …
            generic.append(("common", body))
    result["labelled_keys"] = {k: len(v) for k, v in labelled.items()}
    result["raw_atom_lines"] = raw_atom_lines

    # ---- 公共生命周期
    lifecycle = []
    for kind, body in generic:
        if body.startswith("BEGIN "):
            result["begin"] = parse_kv(body[len("BEGIN "):])
            lifecycle.append(body)
            if pfx and result["begin"].get("fixture") == pfx:
                result["fixture_lines"] += 1
        elif body.startswith("END "):
            result["end"] = parse_kv(body[len("END "):])
            lifecycle.append(body)
            if pfx and result["end"].get("fixture") == pfx:
                result["fixture_lines"] += 1
        else:
            lifecycle.append(body)
    result["lifecycle"] = lifecycle

    # ---- def / planReadOnly
    if "def" in labelled:
        result["def"] = _clean_junk(parse_kv(labelled["def"][0][0]))
    if "planReadOnly" in labelled:
        raw = labelled["planReadOnly"][-1][0]
        snap = re.search(r"snapshot=\[([^\]]*)\]", raw)
        owns = {}
        for m in re.finditer(r"([A-Za-z_][A-Za-z0-9_]*)\(([^)]*)\)=([A-Za-z]+)", raw):
            owns[m.group(1) + "(" + m.group(2) + ")"] = (m.group(3) == "True")
        for m in re.finditer(r"\b(keywordForCard|owns[A-Za-z0-9_]*|[A-Za-z]+ForCard)=([^\s\[]+)", raw):
            if m.group(1) not in owns:
                val = m.group(2)
                owns[m.group(1)] = True if val == "True" else (False if val == "False" else val)
        result["plan"] = {"raw": raw, "owns": owns, "snapshot": snap.group(1) if snap else None}

    # ---- 计数快照（所有夹具行）
    for label, vals in labelled.items():
        for content, body in vals:
            for m in _COUNTER_RE.finditer(content):
                result["counter_snapshots"].append({"key": m.group(1), "label": label, "values": parse_counter_values(m.group(2))})
            mt = _COUNTERS_TEXT_RE.search(content)
            if label == "countersText" or (mt and label != "countersText"):
                if mt is None and label == "countersText":
                    mt = _COUNTERS_TEXT_RE.search("countersText=" + content)
                if mt and result["counters_text"] is None:
                    result["counters_text"] = parse_counter_values(mt.group(1))

    # ---- RESULT
    if "RESULT" in labelled:
        content, body = labelled["RESULT"][-1]
        fields = _clean_junk(parse_kv(content))
        result["result_seen"] = True
        result["result_raw"] = body
        result["result"] = fields
        before = after = None
        for k, v in fields.items():
            if isinstance(v, dict) and k.startswith("countersBefore") and before is None:
                before = (k, v)
            if isinstance(v, dict) and k.startswith("countersAfter") and after is None:
                after = (k, v)
        if before:
            result["counters_before"] = before[1]
            result["counters_before_key"] = before[0]
        if after:
            result["counters_after"] = after[1]
            result["counters_after_key"] = after[0]
        if "_junk" in parse_kv(content):
            result["warnings"].append("RESULT 行有未识别片段: " + " ".join(parse_kv(content)["_junk"][:8]))
    # NOT_HIT 诊断先解析（主计数回退要用其 countersNow）
    for label, vals in labelled.items():
        if "NOT_HIT" in label:
            content, body = vals[-1]
            snaps = {m.group(1): parse_counter_values(m.group(2)) for m in _COUNTER_RE.finditer(content)}
            result["not_hit"] = {"label": label, "raw": body, "text": content, "counters": snaps}
            break
    # 主计数回退：play: 行 countersBefore + countersText / play 行 countersAfter
    if not result["counters_before"]:
        cands = [s for s in result["counter_snapshots"] if s["key"].startswith("countersBefore") and s["label"] not in ("RESULT",)]
        # 取「出牌前」最近一条：优先 label 无 After/Base（play: 行）
        pref = [s for s in cands if s["label"] in ("play", "playCard") or s["label"].startswith("before")]
        if pref:
            result["counters_before"] = pref[-1]["values"]
            result["counters_before_key"] = pref[-1]["key"] + "@" + pref[-1]["label"]
        elif cands:
            result["counters_before"] = cands[0]["values"]
            result["counters_before_key"] = cands[0]["key"] + "@" + cands[0]["label"]
    if not result["counters_after"]:
        nh_now = None
        if result.get("not_hit"):
            nh_now = (result["not_hit"].get("counters") or {}).get("countersNow")
        if nh_now:
            # NOT_HIT 场景以 NOT_HIT 行里的 countersNow 为准（比 countersText / play 期快照更晚）
            result["counters_after"] = dict(nh_now)
            result["counters_after_key"] = "countersNow@NOT_HIT"
        elif result["counters_text"]:
            result["counters_after"] = dict(result["counters_text"])
            result["counters_after_key"] = "countersText"
        else:
            cands = [s for s in result["counter_snapshots"] if s["key"] == "countersAfter" and s["label"] != "RESULT"]
            if not cands:
                cands = [s for s in result["counter_snapshots"] if s["key"] in ("countersAfterPlay", "countersNow")]
            if cands:
                result["counters_after"] = cands[-1]["values"]
                result["counters_after_key"] = cands[-1]["key"] + ("@" + cands[-1]["label"] if cands[-1]["label"] else "")
    result["counters_delta"] = counter_delta(result["counters_before"], result["counters_after"])

    # ---- AFTER_PLAY / NOT_HIT
    if "AFTER_PLAY" in labelled:
        content, body = labelled["AFTER_PLAY"][-1]
        result["after_play"] = {"raw": body, "fields": _clean_junk(parse_kv(content))}
    hits = [l for l in labelled if l.endswith("_HIT") or l == "HIT"]
    if hits:
        result["hit_labels"] = hits

    # ---- 盘面 / 其他标签
    skip_exact = {"atomEvents", "events", "countersText", "def", "planReadOnly", "RESULT"}
    for label, vals in labelled.items():
        content, body = vals[-1]
        low = label.lower()
        if low.startswith("board") or label == "afterEndTurn":
            blob = content
            if label == "afterEndTurn" and "board:" in blob:
                blob = blob.split("board:", 1)[1]
            units = parse_units(blob)
            if units:
                result["boards"][label] = units
            continue
        if label.startswith("friendly") or label.startswith("enemies"):
            if content.lstrip().startswith("["):
                g = parse_kv("list" + content)
                if isinstance(g.get("list"), list):
                    result["groups"][label] = g["list"]
            continue
        if label.startswith("events") or label.startswith("adjacencyProbe") or label.startswith("basePlay") or label.startswith("atomEvents"):
            if label.startswith("events"):
                ev = split_events(content)
                if ev:
                    events_count[label] = len(ev)
            continue
        if label in skip_exact or label == "AFTER_PLAY" or "NOT_HIT" in label:
            continue
        result["diag"].append({"tag": label, "text": content if len(content) <= 1600 else content[:1600] + "…"})
    result["events_count"] = events_count

    # ---- 原子事件集合
    all_atom = {}
    order = []
    labels_atom_first = [l for l in labelled if "atomEvents" in l or l.lower().startswith("atomevents")]
    labels_events = [l for l in labelled if l.startswith("events")]
    any_set = False
    for label in labels_atom_first + labels_events:
        content, body = labelled[label][-1]
        entries = split_events(content)
        s = {"label": label, "raw": content, "entries": [{"event_id": eid, "text": t} for eid, t in entries],
             "atom_count": 0, "none_text": None}
        if not entries:
            s["none_text"] = content.strip()
        for eid, t in entries:
            a = parse_atom_entry(eid, t)
            if a is not None:
                s["atom_count"] += 1
                key = (eid, t[:120])
                if key not in all_atom:
                    all_atom[key] = a
                    order.append(key)
        if label in labels_atom_first:
            any_set = True
        result["atom_event_sets"].append(s)
    atom = [all_atom[k] for k in order]
    # 事件只在 events: 行出现（无专用 atomEvents 行）也收；但 events: 行是整段事件流，可能含别的卡原子事件。
    # 这里保持「本夹具日志里的全部原子事件」，再由 card 过滤。
    if cards:
        f = [a for a in atom if a.get("card") in cards]
        if f:
            atom = f
        elif atom:
            result["warnings"].append("card 过滤 %s 未命中任何原子事件（实际 card=%s），已保留全部；请核对 manifest card/prefix" % (
                ",".join(cards), ",".join(sorted({str(a.get("card")) for a in atom}))))
    result["atom_events"] = atom
    result["atom_events_total_before_filter"] = len(order)

    # ---- 状态
    if result["result_seen"]:
        result["status"] = "RESULT"
    elif result["not_hit"] is not None:
        result["status"] = "NOT_HIT"
    elif result["after_play"] is not None:
        result["status"] = "AFTER_PLAY_ONLY"
    elif result["fixture_lines"] == 0:
        result["status"] = "NO_FIXTURE_LINES"
    else:
        result["status"] = "NO_RESULT"
    if result["fixture_lines"] == 0 and pfx:
        result["warnings"].append("日志中未找到任何以 %r 开头的 [TEST-FIXTURE] 行（prefix 写错？夹具未运行到？）" % pfx)
    return result


def parse_log_file(path, prefix=None, cards=None) -> dict:
    p = Path(path)
    if not p.is_file():
        r = parse_log_text("", prefix, cards)
        r["status"] = "NO_LOG"
        r["encoding"] = None
        r["log_bytes"] = None
        r["warnings"].append("日志不存在: %s" % p)
        return r
    raw = p.read_bytes()
    text, enc, repl = decode_bytes(raw)
    r = parse_log_text(text, prefix, cards)
    r["encoding"] = enc
    r["replacement_chars"] = repl
    r["log_bytes"] = len(raw)
    r["log_lines"] = text.count("\n") + text.count("\r") - text.count("\r\n") + 1
    if repl:
        r["warnings"].append("解码替换字符数=%d（编码 %s）" % (repl, enc))
    return r


# ----------------------------------------------------------------------------- 期望判定


def parse_expect_counters(s):
    if not s:
        return {}
    if isinstance(s, dict):
        return {k: int(v) for k, v in s.items()}
    out = {}
    for part in re.split(r"[,;\s]+", str(s).strip()):
        if not part:
            continue
        if "=" not in part:
            raise ValueError("expect_counters 片段须为 k=v: %r" % part)
        k, v = part.split("=", 1)
        out[k.strip()] = int(v)
    return out


def parse_expect_result(s):
    if s is None:
        return None
    t = str(s).strip().lower()
    if t in ("", "auto", "any", "*", "none", "null"):
        return None
    if t in ("yes", "y", "true", "1", "required"):
        return True
    if t in ("no", "n", "false", "0", "absent"):
        return False
    raise ValueError("expect_result 无法识别: %r（用 yes/no）" % s)


def evaluate(rec: dict):
    """按期望与 rc 给 verdict（PASS/FAIL/INFO）并列出 failures。"""
    failures = []
    if rec.get("timed_out"):
        failures.append("TIMEOUT")
    rc = rec.get("rc")
    if rc is not None and rc != 0:
        failures.append("rc=%s≠0" % rc)
    if rec.get("status") == "NO_LOG":
        failures.append("NO_LOG")
    exp_res = rec.get("expected", {}).get("result")
    exp_cnt = rec.get("expected", {}).get("counters") or {}
    has_expect = (exp_res is not None) or bool(exp_cnt)
    if exp_res is not None:
        if bool(rec.get("result_seen")) != bool(exp_res):
            failures.append("RESULT=%s（期望 %s）" % ("yes" if rec.get("result_seen") else "no", "yes" if exp_res else "no"))
    if exp_cnt:
        after = rec.get("counters_after") or {}
        for k, v in exp_cnt.items():
            if k not in after:
                failures.append("countersAfter 缺 %s（期望 %s）" % (k, v))
            elif after[k] != v:
                failures.append("%s=%s（期望 %s）" % (k, after[k], v))
    rec["failures"] = failures
    if failures:
        rec["verdict"] = "FAIL"
    elif has_expect:
        rec["verdict"] = "PASS"
    else:
        rec["verdict"] = "INFO"
    return rec


# ----------------------------------------------------------------------------- manifest


def _split_env(s):
    out = {}
    if not s:
        return out
    if isinstance(s, dict):
        return {str(k): str(v) for k, v in s.items()}
    for part in str(s).split(";"):
        part = part.strip()
        if not part:
            continue
        if "=" not in part:
            raise ValueError("env 片段须为 K=V: %r" % part)
        k, v = part.split("=", 1)
        out[k.strip()] = v
    return out


def _norm_scenario(raw: dict, defaults=None) -> dict:
    d = dict(defaults or {})
    # 空串/None 视同「该场景未给」→ 回落 defaults 或内建默认（TSV 空格子很常见）
    d.update({k: v for k, v in raw.items() if v not in (None, "")})
    low = {}
    for k, v in d.items():
        key = str(k).strip()
        kl = key.lower()
        if kl in ("name", "id", "run_name"):
            low["name"] = str(v).strip()
        elif kl in ("fixture", "fxt", "scenario"):
            low["fixture"] = str(v).strip()
        elif kl in ("prefix", "tag"):
            low["prefix"] = str(v).strip()
        elif kl in ("card", "cards", "card_id"):
            low["card"] = ",".join(v) if isinstance(v, (list, tuple)) else str(v).strip()
        elif kl in ("expect_result", "expectresult"):
            low["expect_result"] = v
        elif kl in ("expect_counters", "expectcounters"):
            low["expect_counters"] = v
        elif kl in ("wfquit", "wfquit_s"):
            low["wfquit"] = str(v).strip()
        elif kl in ("timeout_s", "timeout", "timeout_sec"):
            low["timeout_s"] = float(v)
        elif kl == "env":
            low["env"] = v
        elif kl in ("extra_args", "args"):
            low["extra_args"] = v
        elif kl in ("notes", "note", "desc", "description"):
            low["notes"] = str(v)
        elif kl in ("",):
            continue
        else:
            low.setdefault("extras", {})[key] = v
    if not low.get("name"):
        raise ValueError("manifest 场景缺 name: %r" % (raw,))
    if "fixture" not in low or low["fixture"] == "":
        raise ValueError("manifest 场景缺 fixture（自然局对照写 '-'）: %s" % low["name"])
    name = low["name"]
    if not re.match(r"^[A-Za-z0-9_.\-]+$", name) or ".." in name:
        raise ValueError("场景 name 只允许字母数字 _ . -（用于输出文件/目录名）: %r" % name)
    fx = low["fixture"]
    low["fixture"] = fx
    prefix = low.get("prefix")
    if not prefix:
        prefix = "" if fx == "-" else fx
    low["prefix"] = prefix
    card = low.get("card", "")
    if card.strip() == "*":
        cards = []
    elif card.strip():
        cards = [c.strip() for c in card.split(",") if c.strip()]
    else:
        derived = prefix[len("ATOM_"):] if prefix.startswith("ATOM_") else ""
        cards = [derived] if derived else []
    low["cards"] = cards
    low["expected"] = {
        "result": parse_expect_result(low.get("expect_result")),
        "counters": parse_expect_counters(low.get("expect_counters")),
    }
    low["env"] = _split_env(low.get("env"))
    if isinstance(low.get("extra_args"), str):
        low["extra_args"] = low["extra_args"].split()
    elif low.get("extra_args") is None:
        low["extra_args"] = []
    low["_timeout_explicit"] = "timeout_s" in low
    low["timeout_s"] = float(low.get("timeout_s", 300))
    low["wfquit"] = str(low.get("wfquit", "240"))
    low.setdefault("notes", "")
    low.setdefault("extras", {})
    return low


def load_manifest(path) -> list:
    p = Path(path)
    if not p.is_file():
        raise ValueError("manifest 不存在: %s" % p)
    raw = p.read_bytes()
    text, enc, _ = decode_bytes(raw)
    stripped = text.lstrip("\ufeff \t\r\n")
    if p.suffix.lower() == ".json" or stripped.startswith("{") or stripped.startswith("["):
        data = json.loads(stripped)
        defaults = {}
        if isinstance(data, dict):
            defaults = data.get("defaults") or {}
            items = data.get("scenarios")
            if items is None:
                raise ValueError("JSON manifest 需为列表或含 scenarios 键的对象")
        else:
            items = data
        out = []
        for it in items:
            if not isinstance(it, dict):
                raise ValueError("JSON 场景须为对象: %r" % (it,))
            out.append(_norm_scenario(it, defaults))
    else:
        rdr = csv.reader(io.StringIO(text), delimiter="\t")
        header = None
        out = []
        for ln, row in enumerate(rdr, 1):
            if not row or all(not c.strip() for c in row):
                continue
            if header is None:
                if row[0].lstrip("\ufeff").strip().startswith("#"):
                    continue
                header = [c.strip() for c in row]
                for req in ("name", "fixture"):
                    if req not in [h.lower() for h in header]:
                        raise ValueError("TSV manifest 表头缺 %s 列（实际：%s）" % (req, header))
                continue
            if row[0].lstrip().startswith("#"):
                continue
            if len(row) > len(header):
                raise ValueError("manifest 第 %d 行列数(%d)多于表头(%d)" % (ln, len(row), len(header)))
            rec = {}
            for i, h in enumerate(header):
                rec[h] = row[i] if i < len(row) else ""
            out.append(_norm_scenario(rec))
        if header is None:
            raise ValueError("manifest 为空或无表头: %s" % p)
    seen = set()
    for s in out:
        if s["name"] in seen:
            raise ValueError("manifest 场景 name 重复: %s" % s["name"])
        seen.add(s["name"])
    if not out:
        raise ValueError("manifest 无场景: %s" % p)
    return out


# ----------------------------------------------------------------------------- 运行器


def _fresh_dir(p: Path):
    if p.exists():
        shutil.rmtree(p)
    p.mkdir(parents=True, exist_ok=True)


def run_one(sc: dict, root: Path, player: Path, cli_env=None, player_info=None):
    """单场景：全新隔离目录 → 启动 → 等结束 → 解析日志 → 返回记录。"""
    name = sc["name"]
    logs_dir = root / "logs"
    logs_dir.mkdir(parents=True, exist_ok=True)
    iso = root / ("iso_" + name)
    rt = root / ("rt_" + name)
    shots = root / "shots" / name
    _fresh_dir(iso)
    _fresh_dir(rt)
    _fresh_dir(shots)
    logf = logs_dir / (name + ".log")
    outf = logs_dir / (name + ".stdout.log")
    for old in (logf, outf):
        if old.exists():
            old.unlink()
    env = os.environ.copy()
    for k in ("WF_AUTODRIVE_TEST_ENV", "WF_AUTODRIVE_TEST_ENV_SEAT", "WF_AUTODRIVE_TEST_FIXTURE"):
        env.pop(k, None)
    env["WF_REPLICA_SAVE_ROOT"] = str(iso)
    env["WF_BATTLE_TRACE_DIR"] = str(rt)
    if sc["fixture"] != "-":
        env["WF_AUTODRIVE_TEST_FIXTURE"] = sc["fixture"]
    env.update(sc.get("env") or {})
    env.update(cli_env or {})
    shot = shots / "x.png"
    args = [str(player), "-wfscene", "Battle", "-wfdrive", "-wfshot", str(shot),
            "-wfquit", str(sc["wfquit"]), "-logFile", str(logf)] + list(sc.get("extra_args") or [])
    t0 = time.time()
    timed_out = False
    rc = None
    err = None
    with open(outf, "wb") as fo:
        try:
            p = subprocess.run(args, cwd=str(player.parent), env=env, stdout=fo, stderr=subprocess.STDOUT,
                               timeout=sc["timeout_s"])
            rc = p.returncode
        except subprocess.TimeoutExpired:
            timed_out = True
            rc = None
            err = "TIMEOUT after %.1fs" % sc["timeout_s"]
        except OSError as e:
            err = "OSError: %s" % e
    elapsed = time.time() - t0
    rec = parse_log_file(logf, sc["prefix"], sc["cards"])
    tp = rt / "battle_trace.jsonl"
    trace_bytes = tp.stat().st_size if tp.exists() else None
    trace_lines = None
    if tp.exists():
        with open(tp, "rb") as f:
            trace_lines = sum(1 for _ in f)
    rec.update({
        "name": name, "fixture": sc["fixture"], "prefix": sc["prefix"], "card_arg": ",".join(sc["cards"]),
        "expected": {"result": sc["expected"]["result"], "counters": sc["expected"]["counters"]},
        "notes": sc.get("notes", ""), "extras": sc.get("extras", {}),
        "mode": "run", "rc": rc, "timed_out": timed_out, "error": err, "elapsed_s": round(elapsed, 2),
        "log": logf.as_posix(), "stdout_log": outf.as_posix(), "trace": tp.as_posix(),
        "trace_bytes": trace_bytes, "trace_lines": trace_lines,
        "iso": iso.as_posix(), "shot": shot.as_posix(),
        "wfquit": sc["wfquit"], "timeout_s": sc["timeout_s"], "argv": args,
        "env_extra": {**{k: str(v) for k, v in (sc.get("env") or {}).items()}, **{k: str(v) for k, v in (cli_env or {}).items()}},
        "player": player.as_posix(), "player_info": player_info or {},
    })
    if sc["fixture"] == "-" and rec.get("status") == "NO_FIXTURE_LINES":
        rec["status"] = "NATURAL"
    evaluate(rec)
    rec["status_line"] = status_line(rec)
    return rec


def status_line(rec: dict) -> str:
    rc = rec.get("rc")
    if rec.get("mode") == "replay-log":
        rc_s = "n/a"
    else:
        rc_s = "TIMEOUT" if rec.get("timed_out") else ("missing" if rc is None else str(rc))
    size = "missing" if rec.get("trace_bytes") is None else str(rec["trace_bytes"])
    el = rec.get("elapsed_s")
    if rec.get("mode") == "replay-log":
        el_s = "n/a"
        rc_s = "n/a"
        size = "n/a"
        trace = "n/a"
    else:
        el_s = "missing" if el is None else "%.1f" % el
        trace = rec.get("trace") or "missing"
    log = rec.get("log") or "missing"
    return "RUN %s fx=%s rc=%s elapsed=%ss log=%s trace=%s size=%s result=%s status=%s verdict=%s" % (
        rec.get("name", "?"), rec.get("fixture", "?"), rc_s, el_s, _posix(log), _posix(trace), size,
        "yes" if rec.get("result_seen") else "no", rec.get("status", "?"), rec.get("verdict", "?"))


def _posix(p) -> str:
    return str(p).replace("\\", "/") if p else p


# ----------------------------------------------------------------------------- 汇总输出


def _md_cell(s) -> str:
    return str(s).replace("|", "\\|").replace("\r", " ").replace("\n", " ")


DELTA_ORDER = ("executions", "applied", "stunned", "buffed", "steps", "declined", "drift",
               "attachments", "already", "emptyPool", "targetPickRolls", "damageRolls")


def _delta_str(rec):
    d = rec.get("counters_delta") or {}
    if not d:
        return "—"
    keys = [k for k in DELTA_ORDER if k in d] + [k for k in d if k not in DELTA_ORDER]
    return " ".join("%s %+d" % (k, d[k]) for k in keys)


def _counters_str(d):
    if not isinstance(d, dict) or not d:
        return "—"
    keys = [k for k in DELTA_ORDER if k in d] + [k for k in d if k not in DELTA_ORDER]
    return ", ".join("%s=%s" % (k, d[k]) for k in keys)


def render_md(results, meta) -> str:
    out = []
    out.append("# atom_l2_batch summary")
    out.append("")
    out.append("- tool: `%s` v%s · mode=`%s` · generated_at=%s" % (TOOL_TAG, VERSION, meta.get("mode"), meta.get("generated_at")))
    if meta.get("manifest"):
        out.append("- manifest: `%s`" % meta["manifest"])
    if meta.get("root"):
        out.append("- root: `%s`" % meta["root"])
    if meta.get("player"):
        pi = meta.get("player_info") or {}
        dll = pi.get("dll") or {}
        out.append("- player: `%s`%s%s" % (
            meta["player"],
            (" · exe md5=%s" % pi["md5"]) if pi.get("md5") else "",
            (" · Assembly-CSharp.dll md5=%s (%s B)" % (dll["md5"], dll["bytes"])) if dll.get("md5") else ""))
    if meta.get("note"):
        out.append("- note: %s" % meta["note"])
    out.append("")
    out.append("## 状态总表")
    out.append("")
    out.append("| 场景 | fixture | card | rc | 耗时s | RESULT | 计数增量 Δ(after−before) | 原子事件 | trace B | 判定 |")
    out.append("|---|---|---|---:|---:|---|---|---:|---:|---|")
    for r in results:
        rc_s = "TIMEOUT" if r.get("timed_out") else ("—" if r.get("rc") is None else str(r.get("rc")))
        el = "—" if r.get("elapsed_s") is None else "%.1f" % r["elapsed_s"]
        tb = "—" if r.get("trace_bytes") is None else str(r["trace_bytes"])
        card = r.get("card_arg") or "*"
        out.append("| %s | %s | %s | %s | %s | %s | %s | %d | %s | %s |" % (
            _md_cell(r["name"]), _md_cell(r.get("fixture", "")), _md_cell(card), rc_s, el,
            "yes" if r.get("result_seen") else "no", _md_cell(_delta_str(r)), len(r.get("atom_events") or []), tb,
            _md_cell(r.get("verdict", ""))))
    out.append("")
    out.append("## 关键值")
    out.append("")
    out.append("| 场景 | 状态 | 关键值（RESULT / AFTER_PLAY 顶层字段 + 实体摘要） |")
    out.append("|---|---|---|")
    for r in results:
        kv = ""
        if r.get("result"):
            kv = headline(r["result"])
        elif r.get("after_play"):
            kv = headline(r["after_play"].get("fields") or {})
        elif r.get("not_hit"):
            kv = "(NOT_HIT) " + (r["not_hit"].get("text") or "")[:160]
        out.append("| %s | %s | %s |" % (_md_cell(r["name"]), _md_cell(r.get("status", "")), _md_cell(kv or "—")))
    out.append("")
    out.append("## 逐场景读数")
    for r in results:
        out.append("")
        out.append("### %s — %s（%s）" % (r["name"], r.get("status"), r.get("verdict")))
        rc_s = "TIMEOUT" if r.get("timed_out") else ("n/a" if r.get("mode") == "replay-log" else str(r.get("rc")))
        el_s = "—" if r.get("elapsed_s") is None else ("%s" % r.get("elapsed_s"))
        tb_s = "—" if r.get("trace_bytes") is None else ("%s B" % r.get("trace_bytes"))
        out.append("- run: fixture=`%s` prefix=`%s` card=`%s` rc=%s elapsed=%ss encoding=%s%s trace=%s%s" % (
            r.get("fixture"), r.get("prefix"), r.get("card_arg") or "*", rc_s, el_s, r.get("encoding"),
            (" replacement_chars=%s" % r.get("replacement_chars")) if r.get("replacement_chars") else "",
            tb_s, (" (%s 行)" % r.get("trace_lines")) if r.get("trace_lines") is not None else ""))
        if r.get("log"):
            out.append("- log: `%s`%s" % (r["log"], (" (md5 %s)" % r["log_md5"]) if r.get("log_md5") else ""))
        if r.get("notes"):
            out.append("- notes: %s" % _md_cell(r["notes"]).replace("\n", " "))
        if r.get("expected", {}).get("result") is not None or r.get("expected", {}).get("counters"):
            out.append("- expect: result=%s counters=%s" % (r["expected"].get("result"), _counters_str(r["expected"].get("counters"))))
        if r.get("failures"):
            out.append("- **FAILURES**: %s" % "; ".join(r["failures"]))
        for w in r.get("warnings") or []:
            out.append("- warning: %s" % w)
        if r.get("def"):
            out.append("- def: %s" % fmt_compact(r["def"]))
        if r.get("plan"):
            pl = r["plan"]
            owns = " ".join("%s=%s" % (k, v) for k, v in pl.get("owns", {}).items())
            out.append("- planReadOnly: owns %s" % owns)
            if pl.get("snapshot"):
                out.append("- snapshot: `[%s]`" % pl["snapshot"])
        if r.get("begin"):
            out.append("- BEGIN: %s" % fmt_compact(r["begin"]))
        if r.get("result_seen"):
            out.append("- RESULT: **yes**")
            for k, v in r["result"].items():
                if k.startswith("counters"):
                    continue
                out.append("  - %s = %s" % (k, fmt_compact(v)))
            out.append("- RESULT 原文: `%s`" % r.get("result_raw", "").replace("`", "'"))
        else:
            out.append("- RESULT: **no**")
            if r.get("after_play"):
                out.append("- AFTER_PLAY: %s" % r["after_play"]["raw"])
            if r.get("not_hit"):
                out.append("- NOT_HIT: %s" % r["not_hit"]["raw"])
        if r.get("counters_after"):
            out.append("- 计数 before[%s]=%s" % (r.get("counters_before_key", "countersBefore"), _counters_str(r.get("counters_before"))))
            out.append("- 计数 after[%s]=%s" % (r.get("counters_after_key", "countersAfter"), _counters_str(r.get("counters_after"))))
            out.append("- 计数 Δ = %s" % _delta_str(r))
        elif r.get("counters_text"):
            out.append("- countersText = %s" % _counters_str(r.get("counters_text")))
        ae = r.get("atom_events") or []
        out.append("- 原子事件 %d 条:%s" % (len(ae), "" if ae else " （无）"))
        for a in ae:
            tail = ("  · 计数[%s]" % _counters_str(a.get("counters"))) if a.get("counters") else ""
            out.append("  - `<%s>` [%s · %s · %s]%s" % (a.get("event_id"), a.get("engine"), a.get("card"), a.get("phase"), tail))
            out.append("    - %s" % a.get("text"))
        for s in r.get("atom_event_sets") or []:
            if s.get("none_text") and not s.get("entries"):
                out.append("- %s: %s" % (s["label"], s["none_text"]))
        for lab, units in (r.get("groups") or {}).items():
            out.append("- %s (%d): %s" % (lab, len(units), fmt_compact(units)))
        for d in r.get("diag") or []:
            if d["tag"] in ("play", "targetProbe", "targetPick", "enemyTroopScan", "scan", "beforeTrigger",
                            "friendlyBefore", "friendlyAfter", "atomEventsAfterPlay"):
                continue
            tx = d["text"]
            out.append("- %s: %s" % (d["tag"], tx if len(tx) <= 700 else tx[:700] + " …(全文见 summary.json)"))
        if r.get("end"):
            out.append("- END: %s" % fmt_compact(r["end"]))
        lc = [x for x in (r.get("lifecycle") or []) if not x.startswith("BEGIN ") and not x.startswith("END ")]
        if lc:
            out.append("- 生命周期(%d): %s" % (len(lc), " ┃ ".join(lc[:14]) + (" …" if len(lc) > 14 else "")))
        for lab in ("def", "plan", "result", "after_play"):
            pass
    if meta.get("mode") == "replay-log":
        out.append("")
        out.append("> replay-log 离线解析：rc / 耗时 / trace 不在本模式范围（记 —）；读数仅来自给定日志。")
    out.append("")
    return "\n".join(out)


def write_summary(results, meta, outdir: Path):
    outdir.mkdir(parents=True, exist_ok=True)
    jp = outdir / "summary.json"
    mp = outdir / "summary.md"
    payload = {"tool": TOOL_TAG, "version": VERSION, "meta": meta, "scenarios": results}
    jp.write_text(json.dumps(payload, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    mp.write_text(render_md(results, meta), encoding="utf-8", newline="\n")
    return jp, mp


# ----------------------------------------------------------------------------- CLI 子流程


def _parse_cli_env(items):
    out = {}
    for it in items or []:
        if "=" not in it:
            raise ValueError("--env 须为 K=V: %r" % it)
        k, v = it.split("=", 1)
        out[k.strip()] = v
    return out


def cmd_run(ns) -> int:
    # ---- replay-log 离线模式
    if ns.replay_log:
        log = Path(ns.replay_log)
        prefix = ns.prefix
        if not prefix:
            # 依次：文件名里的 ATOM_xxx → 日志正文 auto_prefix（<P>_RESULT / _AFTER_PLAY / _NOT_HIT）
            prefix = ""
            m = re.search(r"(ATOM_[A-Za-z0-9]+)", log.name)
            if m:
                prefix = m.group(1)
                if log.is_file() and parse_log_file(log, prefix, []).get("fixture_lines", 0) == 0:
                    auto = auto_prefix(decode_bytes(log.read_bytes())[0])
                    if auto:
                        prefix = auto
            if not prefix and log.is_file():
                prefix = auto_prefix(decode_bytes(log.read_bytes())[0])
            if not prefix:
                print("[atom_l2] replay-log 需 --prefix（文件名与正文都猜不到夹具前缀）", file=sys.stderr)
                return 2
        card_arg = ns.card
        if card_arg is None:
            derived = prefix[len("ATOM_"):] if prefix.startswith("ATOM_") else ""
            cards = [derived] if derived else []
        elif card_arg.strip() == "*":
            cards = []
        else:
            cards = [c.strip() for c in card_arg.split(",") if c.strip()]
        rec = parse_log_file(log, prefix, cards)
        rec.update({"name": ns.name or log.stem, "fixture": prefix, "prefix": prefix, "card_arg": ",".join(cards),
                    "mode": "replay-log", "rc": None, "timed_out": False, "elapsed_s": None,
                    "log": log.as_posix(), "trace": None, "trace_bytes": None,
                    "expected": {"result": parse_expect_result(ns.expect_result), "counters": parse_expect_counters(ns.expect_counters)},
                    "notes": ns.notes or ""})
        info = sha_md5_file(log)
        rec["log_md5"] = info.get("md5")
        rec["log_bytes"] = info.get("bytes")
        evaluate(rec)
        rec["status_line"] = status_line(rec)
        outdir = (Path(ns.out) if ns.out else Path(ns.root or (repo_root_default() / DEFAULT_ROOT_REL))).resolve()
        meta = {"tool": TOOL_TAG, "version": VERSION, "mode": "replay-log", "generated_at": now_iso(),
                "manifest": None, "root": outdir.as_posix(), "player": None, "note": "replay-log %s" % log.as_posix()}
        jp, mp = write_summary([rec], meta, outdir)
        print(rec["status_line"])
        print("[atom_l2] summary: %s , %s" % (jp.as_posix(), mp.as_posix()))
        return 0 if rec["verdict"] != "FAIL" else 1

    # ---- 批运行
    try:
        scenarios = load_manifest(ns.manifest)
    except Exception as e:
        print("[atom_l2] manifest 错误: %s" % e, file=sys.stderr)
        return 2
    if ns.only:
        want = []
        for chunk in ns.only:
            want += [x.strip() for x in re.split(r"[,\s]+", chunk) if x.strip()]
        names = {s["name"] for s in scenarios}
        unknown = [w for w in want if w not in names]
        if unknown:
            print("[atom_l2] --only 未在 manifest 中找到: %s（可选：%s）" % (", ".join(unknown), ", ".join(s["name"] for s in scenarios)), file=sys.stderr)
            return 2
        scenarios = [s for s in scenarios if s["name"] in set(want)]
    try:
        cli_env = _parse_cli_env(ns.env)
    except ValueError as e:
        print("[atom_l2] %s" % e, file=sys.stderr)
        return 2
    root = Path(ns.root) if ns.root else (repo_root_default() / DEFAULT_ROOT_REL)
    root = root.resolve()  # 子进程 cwd=player 目录；输出根一律绝对路径，避免相对路径落错地方
    player = Path(ns.player) if ns.player else (repo_root_default() / DEFAULT_PLAYER_REL)
    if ns.timeout_s is not None:
        for s in scenarios:
            if not s.get("_timeout_explicit"):
                s["timeout_s"] = float(ns.timeout_s)
    if ns.wfquit is not None:
        for s in scenarios:
            s["wfquit"] = str(ns.wfquit)
    if ns.dry_run:
        print("[atom_l2] DRY-RUN 不启动进程、不写文件；root=%s player=%s（存在=%s）" % (root.as_posix(), player.as_posix(), player.is_file()))
        for i, s in enumerate(scenarios, 1):
            logf = root / "logs" / (s["name"] + ".log")
            print("[dry-run %d/%d] name=%s fixture=%s prefix=%s cards=%s wfquit=%s timeout_s=%s env=%s extra_args=%s log=%s" % (
                i, len(scenarios), s["name"], s["fixture"], s["prefix"] or "-", ",".join(s["cards"]) or "*",
                s["wfquit"], s["timeout_s"], s["env"], s["extra_args"], logf.as_posix()))
        return 0
    if not player.is_file():
        print("[atom_l2] player 不存在: %s（--player 指定 WarpforgePlayer.exe）" % player.as_posix(), file=sys.stderr)
        return 2
    player = player.resolve()
    dll = player.parent / (player.stem + "_Data") / "Managed" / "Assembly-CSharp.dll"
    pi = sha_md5_file(player)
    player_info = {"exe": player.as_posix(), "md5": pi["md5"], "bytes": pi["bytes"]}
    if dll.is_file():
        di = sha_md5_file(dll)
        player_info["dll"] = {"path": dll.as_posix(), "md5": di["md5"], "bytes": di["bytes"]}
    root.mkdir(parents=True, exist_ok=True)
    meta = {"tool": TOOL_TAG, "version": VERSION, "mode": "run", "generated_at": now_iso(),
            "manifest": Path(ns.manifest).resolve().as_posix(), "root": root.resolve().as_posix(),
            "player": player.as_posix(), "player_info": player_info,
            "argv0": sys.argv, "python": sys.version.split()[0]}
    results = []
    t_all = time.time()
    rc_exit = 0
    try:
        for i, s in enumerate(scenarios, 1):
            print("[atom_l2] BEGIN %d/%d name=%s fixture=%s prefix=%s cards=%s" % (
                i, len(scenarios), s["name"], s["fixture"], s["prefix"] or "-", ",".join(s["cards"]) or "*"), flush=True)
            rec = run_one(s, root, player, cli_env, player_info)
            info = sha_md5_file(rec["log"]) if rec.get("log") and os.path.isfile(rec["log"]) else {}
            rec["log_md5"] = info.get("md5")
            rec["log_sha256"] = info.get("sha256")
            if info.get("bytes") is not None:
                rec["log_bytes"] = info["bytes"]
            results.append(rec)
            print(rec["status_line"], flush=True)
            # 增量落盘：中途被打断也有已完场景的 summary
            write_summary(results, meta, root)
    except KeyboardInterrupt:
        print("[atom_l2] INTERRUPTED after %d/%d" % (len(results), len(scenarios)), file=sys.stderr)
        rc_exit = 130
    meta["batch_elapsed_s"] = round(time.time() - t_all, 2)
    meta["generated_at"] = now_iso()
    jp, mp = write_summary(results, meta, root)
    # 重算退出码
    bad_io = [r for r in results if r.get("timed_out") or r.get("rc") != 0 or r.get("status") == "NO_LOG"]
    bad_exp = [r for r in results if r.get("verdict") == "FAIL" and r not in bad_io]
    if rc_exit != 130:
        rc_exit = 3 if bad_io else (1 if bad_exp else 0)
    n_pass = sum(1 for r in results if r.get("verdict") == "PASS")
    n_fail = sum(1 for r in results if r.get("verdict") == "FAIL")
    n_info = sum(1 for r in results if r.get("verdict") == "INFO")
    n_res = sum(1 for r in results if r.get("result_seen"))
    print("[atom_l2] BATCH done: ran=%d/%d result_seen=%d pass=%d fail=%d info=%d rc=%d elapsed=%.1fs summary=%s , %s" % (
        len(results), len(scenarios), n_res, n_pass, n_fail, n_info, rc_exit, meta["batch_elapsed_s"],
        jp.as_posix(), mp.as_posix()), flush=True)
    return rc_exit


def build_parser():
    ap = argparse.ArgumentParser(prog="atom_l2_batch.py", description="atomkit Player L2 定向证据批处理（运行+抽取+汇总）")
    sub = ap.add_subparsers(dest="cmd")
    r = sub.add_parser("run", help="跑 manifest 或离线解析单份日志（--replay-log）")
    r.add_argument("--manifest", help="TSV/JSON manifest 路径")
    r.add_argument("--only", action="append", help="只跑这些场景名（逗号/空格分隔，可重复）")
    r.add_argument("--root", help="输出根（默认 <repo>/%s）" % DEFAULT_ROOT_REL)
    r.add_argument("--player", help="WarpforgePlayer.exe 路径（默认 <repo>/%s）" % DEFAULT_PLAYER_REL)
    r.add_argument("--env", action="append", help="追加环境变量 K=V（对所有场景生效，优先于 manifest env）")
    r.add_argument("--wfquit", help="覆盖所有场景 -wfquit（默认用 manifest 或 240）")
    r.add_argument("--timeout-s", type=float, default=None, help="覆盖所有场景墙钟上限秒（默认 300）")
    r.add_argument("--dry-run", action="store_true", help="只打印将执行的场景/参数，不启动不写文件")
    r.add_argument("--replay-log", help="离线解析模式：只解析这份已有日志，不启动游戏")
    r.add_argument("--prefix", help="replay-log 模式夹具前缀（如 ATOM_ASH45）")
    r.add_argument("--card", help="replay-log 模式 card 过滤（'*' 不过滤）")
    r.add_argument("--name", help="replay-log 模式场景名（默认=日志文件名）")
    r.add_argument("--out", help="replay-log 模式 summary 输出目录")
    r.add_argument("--expect-result", help="replay-log 模式期望 RESULT（yes/no）")
    r.add_argument("--expect-counters", help="replay-log 模式期望 countsAfter（k=v,...）")
    r.add_argument("--notes", help="replay-log 模式备注")
    # 兼容：允许省略 run 子命令（首个参数即 --manifest 等）
    if len(sys.argv) > 1 and sys.argv[1] not in ("run", "-h", "--help"):
        sys.argv.insert(1, "run")
    return ap


def main(argv=None) -> int:
    ap = build_parser()
    ns = ap.parse_args(argv)
    if ns.cmd != "run":
        ap.print_help()
        return 0
    if ns.replay_log:
        return cmd_run(ns)
    if not ns.manifest:
        print("[atom_l2] 需要 --manifest（或 --replay-log）", file=sys.stderr)
        return 2
    return cmd_run(ns)


if __name__ == "__main__":
    sys.exit(main())
