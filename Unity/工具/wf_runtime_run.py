#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""wf_runtime_run.py - 运行时动态探针剧本运行器（协议 wf-runtime-trace/1）。

把一份场景 JSON（id/version/domain/targets/steps）在同一套流程里跑在原版离线端
（oracle）或复刻 Player（replica）上：真鼠标/键盘走 wf_click.py，采样指令走
<run>/control.jsonl，证据落 <run>/runtime_trace.jsonl + snapshots/ + shots/。

用法：
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side replica \
      --scenario D:/4/Unity/工具/wf_runtime/scenarios/d3/settings.tabs.json \
      --out-root D:/4/_tmp_view/runtime_probe/d3/settings --run-name s001
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side oracle \
      --scenario ... --out-root ... --probe-dll <RuntimeOracle 归档 DLL> --run-name s001
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side both \
      --scenario ... --out-root ... --probe-dll ... --dry-run

安全边界：
  * oracle 只在 --side oracle/both 实际运行时替换 E:/warpforge/game/Mods/WfOfflineProbe.dll；
    替换前备份并核对诊断 DLL md5，finally 无条件从生产归档写回并核对 md5；不碰 game_b。
  * 只杀自己 Popen 出来的进程树（taskkill /PID <own> /T /F），只停自己起的假服务端。
  * runner 不清存档、不改探针、不改游戏数据；状态隔离场景用顶层 env / env_by_side 传覆盖。
  * 会话449：replica 侧默认在启动 Player 前把 HKCU\\Software\\QJHWarpforge\\WarpforgeReplica 整键导出到
    <run>/backup/playerprefs_before.reg（不存在则记 existed=false，不建假键）；finally 杀进程后还原并回读校验，
    失败进 cleanup.errors 并使 run 失败。--no-registry-restore 仅调试用；oracle 不碰注册表；--dry-run 不读写注册表。
  * --dry-run 只做场景校验与命令/env/控制序列规划，不探测/启动任何进程、不写文件。

坐标：场景里的 xy / xy2 均为【目标窗口客户区相对像素】；实际注入前 win 置前并从
wf_click.py box 重取客户区左上，换算屏幕绝对坐标。场景 step 可用 *_by_side 覆盖。
"""
from __future__ import annotations

import argparse
import copy
import csv
import datetime as _dt
import fnmatch
import glob
import hashlib
import io
import json
import os
import re
import shutil
import socket
import subprocess
import sys
import time
import traceback

try:                    # 会话449：replica 的 PlayerPrefs 落真实 HKCU 注册表；仅 Windows 有 winreg
    import winreg
except ImportError:     # pragma: no cover - 非 Windows 只做 pure plan 时给出明确错误
    winreg = None

HERE = os.path.dirname(os.path.abspath(__file__))
WF_CLICK = os.path.join(HERE, "wf_click.py")
WF_AGENT = "E:/warpforge/05_工具/tools/wf_agent.py"
ORACLE_GAME_DIR = "E:/warpforge/game"
ORACLE_EXE_DEFAULT = "E:/warpforge/game/Warpforge.exe"
ORACLE_SERVER_DIR = "E:/warpforge/05_工具/server"
ORACLE_SERVER_PY = os.path.join(ORACLE_SERVER_DIR, "server.py")
ORACLE_LIVE_DLL = "E:/warpforge/game/Mods/WfOfflineProbe.dll"
ORACLE_GAME_B_DLL = "E:/warpforge/game_b/Mods/WfOfflineProbe.dll"
ORACLE_LATEST_LOG = "E:/warpforge/game/MelonLoader/Latest.log"
ARCHIVE_DIR = "D:/4/_tmp_view/shell_probe/tools"
PROD_DLL_DEFAULT = os.path.join(ARCHIVE_DIR, "WfOfflineProbe.bin.production.ba01b6e9.dll")
ORACLE_READY_REGEX = re.escape("[WFP][SHELL-RUNTIME]")
REPLICA_DIR = "D:/4/_tmp_view/player"
REPLICA_EXE_DEFAULT = os.path.join(REPLICA_DIR, "WarpforgePlayer.exe")
GAME_ARGS = ["-screen-fullscreen", "0", "-screen-width", "1600", "-screen-height", "900"]
RUNTIME_SCHEMA = "wf-runtime-trace/1"
SCHEMA = "wf-runtime-run/1"
ORACLE_PORT = 8765
AGENT_PORT = 8767
CONTROL_CMDS = ("marker", "snapshot", "watch_begin", "watch_end", "stop")
INPUT_OPS = ("move", "click", "click_xy", "down", "up", "drag", "wheel", "key")
OPS = ("wait_ms", "wait", "wait_until_trace", "marker", "snapshot", "shot",
       "watch_begin", "watch_end", "send_control", "state_checkpoint", "move", "click", "click_xy",
       "down", "up", "drag", "wheel", "key", "wait_window")
BUTTONS = ("left", "right", "middle")
# ---- 领域状态检查点（只读探针，源码 2026-12-26 会话447 核对）-------------------------------
# 每个探针的实际控制通道/输出文件（以 .cs 源码为准，不改探针）：
#   account    AccountSettingsStateProbe         <run>/account_control.jsonl   {"seq":N,"cmd":"state","name":"..."} → domain_state_account.jsonl
#              kind=state + kind=ack(cmd=state,seq,name)（有回执）
#   collection CollectionDeckPersistenceStateProbe <run>/collection_control.jsonl {"seq":N,"cmd":"state","name":"..."} → domain_state_collection.jsonl
#              state 行 reason=transition,name=<name>；无 ack（seq 字段探针不读）
#   social     SocialRuntimeStateProbe           <run>/state_request.txt（整文件内容变化触发；每个非空行一次 state reason=request:<line>）→ domain_state_social.jsonl
#              不写 control.jsonl、无 ack；runner 每次用单行覆盖，重复同名用尾随空格让原文变化（trim 后同名）
#   shop       ShopEconomyStateProbe             共享 <run>/control.jsonl 的 marker/snapshot（why=marker|snapshot, marker=<name>）→ domain_state_shop.jsonl
#              runner 发 {"seq":N,"cmd":"marker","name":"..."}；副作用：runtime_trace/social 也会看到这个 marker
#   mainmenu   MainMenuRuntimeStateProbe         无控制文件/无手动触发（逐帧变化 + 1000ms 心跳自动写 domain_state_mainmenu.jsonl）→ 不支持 state_checkpoint
STATE_DEFAULT_DOMAIN = "account"
STATE_DEFAULT_WAIT_ACK_MS = 1500
STATE_MAX_WAIT_ACK_MS = 600000
STATE_NAME_MAX_LEN = 120
STATE_CONTROL_MAP = {
    "account": {"channel": "account", "mode": "jsonl_state", "control_file": "account_control.jsonl",
                "state_file": "domain_state_account.jsonl", "acks": True, "holds_state": False,
                "probe": "AccountSettingsStateProbe"},
    "collection": {"channel": "collection", "mode": "jsonl_state", "control_file": "collection_control.jsonl",
                   "state_file": "domain_state_collection.jsonl", "acks": False, "holds_state": False,
                   "probe": "CollectionDeckPersistenceStateProbe"},
    "social": {"channel": "social", "mode": "text_request", "control_file": "state_request.txt",
               "state_file": "domain_state_social.jsonl", "acks": False, "holds_state": False,
               "probe": "SocialRuntimeStateProbe"},
    "shop": {"channel": "shop", "mode": "shared_marker", "control_file": "control.jsonl",
             "state_file": "domain_state_shop.jsonl", "acks": False, "holds_state": False,
             "probe": "ShopEconomyStateProbe"},
}
STATE_DOMAIN_ALIASES = {"collection_deck_reward": "collection"}
# ---- replica PlayerPrefs 注册表保护（会话449；仅 replica；oracle 不碰）-------------------------------
# Unity Windows 独立版 PlayerPrefs 落真实注册表 HKCU\Software\<company>\<product>；复刻的 companyName=QJHWarpforge、productName=WarpforgeReplica。
REG_PLAYERPREFS_HIVE_NAME = "HKCU"
REG_PLAYERPREFS_SUBKEY = r"Software\QJHWarpforge\WarpforgeReplica"
REG_PLAYERPREFS_KEY = REG_PLAYERPREFS_HIVE_NAME + "\\" + REG_PLAYERPREFS_SUBKEY
REG_ALLOWED_SUBKEY_PREFIX = "Software\\QJHWarpforge\\"      # restore 只允许删/导入这个前缀下的键（真键或 _wf_selftest_* 测试键）
REG_BACKUP_REL_REG = "backup/playerprefs_before.reg"
REG_BACKUP_REL_JSON = "backup/playerprefs_before.json"
REG_BACKUP_SCHEMA = "wf-playerprefs-backup/1"
REG_RESTORE_RETRIES = 3
REG_VIEW_LABEL = "64-bit (KEY_WOW64_64KEY / System32 reg.exe)"
REG_VALUE_TYPE_NAMES = {0: "REG_NONE", 1: "REG_SZ", 2: "REG_EXPAND_SZ", 3: "REG_BINARY", 4: "REG_DWORD",
                        5: "REG_DWORD_BIG_ENDIAN", 6: "REG_LINK", 7: "REG_MULTI_SZ", 8: "REG_RESOURCE_LIST",
                        9: "REG_FULL_RESOURCE_DESCRIPTOR", 10: "REG_RESOURCE_REQUIREMENTS_LIST", 11: "REG_QWORD"}
TOKEN_RE = re.compile(r"^[A-Za-z0-9][A-Za-z0-9._-]*$")
RUN_NAME_RE = re.compile(r"[^A-Za-z0-9._-]+")
SIDE_OVERRIDE_RE = re.compile(r"^[A-Za-z0-9_]+_by_side$")


class ScenarioError(ValueError):
    """场景 JSON 不合法（退出码 2）。"""


class RuntimeFailure(RuntimeError):
    """实际运行/预检/清理失败（退出码 1）。"""


# ------------------------------------------------------------------ 纯函数：时间/哈希/文件
def utc_now():
    return _dt.datetime.now(_dt.timezone.utc).isoformat(timespec="milliseconds").replace("+00:00", "Z")


def utc_ms():
    return int(time.time() * 1000)


def md5_file(path):
    h = hashlib.md5()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def safe_run_name(name):
    """把 run-name 收敛为单层目录名（不允许路径分隔/上跳）。"""
    s = RUN_NAME_RE.sub("_", str(name or "")).strip("._")
    if not s:
        raise ScenarioError("run-name 清洗后为空")
    return s[:120]


def reserve_run_dir(out_root, base, side):
    """原子创建 <out_root>/<base>_<side>_runN；N 自增，绝不覆盖旧 run。"""
    parent = os.path.abspath(out_root)
    os.makedirs(parent, exist_ok=True)
    for n in range(1, 100000):
        cand = os.path.join(parent, "%s_%s_run%d" % (base, side, n))
        try:
            os.makedirs(cand, exist_ok=False)
            return cand
        except FileExistsError:
            continue
    raise RuntimeFailure("run 目录序号耗尽: %s/%s_%s_runN" % (parent, base, side))


def next_run_dir(out_root, base, side):
    """只读预测下一个 run 目录（dry-run 用，不创建）。"""
    parent = os.path.abspath(out_root)
    for n in range(1, 100000):
        cand = os.path.join(parent, "%s_%s_run%d" % (base, side, n))
        if not os.path.exists(cand):
            return cand
    return os.path.join(parent, "%s_%s_run99999" % (base, side))


def atomic_write_json(path, obj):
    parent = os.path.dirname(os.path.abspath(path))
    os.makedirs(parent, exist_ok=True)
    tmp = os.path.abspath(path) + ".tmp_%d" % os.getpid()
    with open(tmp, "w", encoding="utf-8", newline="\n") as f:
        json.dump(obj, f, ensure_ascii=False, indent=2)
        f.write("\n")
    os.replace(tmp, path)


def append_jsonl(path, obj):
    line = json.dumps(obj, ensure_ascii=False, separators=(",", ":"))
    with open(path, "a", encoding="utf-8", newline="\n") as f:
        f.write(line + "\n")


# ------------------------------------------------------------------ 纯函数：坐标/协议/场景校验
def is_number(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


def _int_field(step, key, where, default=None, minimum=None, maximum=None, required=False):
    v = step.get(key, default)
    if v is None:
        if required:
            raise ScenarioError("%s 缺少 %s" % (where, key))
        return default
    if isinstance(v, bool) or not isinstance(v, int):
        raise ScenarioError("%s.%s 必须是整数，实为 %r" % (where, key, v))
    if minimum is not None and v < minimum:
        raise ScenarioError("%s.%s=%r < %r" % (where, key, v, minimum))
    if maximum is not None and v > maximum:
        raise ScenarioError("%s.%s=%r > %r" % (where, key, v, maximum))
    return v


def _num_field(step, key, where, default=None, minimum=None, required=False):
    v = step.get(key, default)
    if v is None:
        if required:
            raise ScenarioError("%s 缺少 %s" % (where, key))
        return default
    if not is_number(v):
        raise ScenarioError("%s.%s 必须是数值，实为 %r" % (where, key, v))
    if minimum is not None and v < minimum:
        raise ScenarioError("%s.%s=%r < %r" % (where, key, v, minimum))
    return float(v)


def validate_xy(v, where, key="xy"):
    if not isinstance(v, (list, tuple)) or len(v) != 2 or not all(is_number(x) for x in v):
        raise ScenarioError("%s.%s 必须是 [x,y] 数值对，实为 %r" % (where, key, v))
    out = []
    for x in v:
        if float(x) != int(x):
            raise ScenarioError("%s.%s 必须是整数像素坐标，实为 %r" % (where, key, v))
        out.append(int(x))
    return out


def validate_token(v, where, key):
    if not isinstance(v, str) or not TOKEN_RE.match(v):
        raise ScenarioError("%s.%s 必须是 [A-Za-z0-9][A-Za-z0-9._-]* 的短名，实为 %r" % (where, key, v))
    return v


def apply_side_overrides(obj, side):
    """浅层按 side 覆写：任意 foo_by_side:{oracle:...,replica:...} -> foo。

    基础键 foo 仍可同时存在；命中本 side 时覆写，未命中则保留基础键。
    """
    if not isinstance(obj, dict):
        raise ScenarioError("期望对象，实为 %s" % type(obj).__name__)
    out = {k: copy.deepcopy(v) for k, v in obj.items() if not SIDE_OVERRIDE_RE.match(k)}
    for k, v in obj.items():
        if SIDE_OVERRIDE_RE.match(k):
            if not isinstance(v, dict):
                raise ScenarioError("%s 必须是 {oracle:...,replica:...} 对象" % k)
            base = k[:-len("_by_side")]
            if side in v:
                out[base] = copy.deepcopy(v[side])
    return out


def _raw_control(step, where):
    if isinstance(step.get("raw"), dict):
        raw = copy.deepcopy(step["raw"])
    elif isinstance(step.get("control"), dict):
        raw = copy.deepcopy(step["control"])
    else:
        raw = {k: copy.deepcopy(v) for k, v in step.items() if k not in ("op", "raw", "control")}
    cmd = raw.get("cmd")
    if cmd not in CONTROL_CMDS:
        raise ScenarioError("%s.cmd 必须是 %s 之一，实为 %r" % (where, "/".join(CONTROL_CMDS), cmd))
    if "name" in raw and (not isinstance(raw["name"], str) or not raw["name"]):
        raise ScenarioError("%s.name 必须是非空字符串" % where)
    return raw


def state_control_spec(domain, where="step"):
    """state_checkpoint.domain → 探针控制通道映射（纯函数）。未知域/无控制通道的域直接报 ScenarioError。"""
    raw = STATE_DEFAULT_DOMAIN if domain is None else domain
    if not isinstance(raw, str) or not raw.strip():
        raise ScenarioError("%s.domain 必须是非空字符串（可用：%s）" % (where, "/".join(sorted(STATE_CONTROL_MAP))))
    key = raw.strip().lower()
    key = STATE_DOMAIN_ALIASES.get(key, key)
    if key in ("mainmenu", "main_menu"):
        raise ScenarioError("%s.domain=%r：MainMenuRuntimeStateProbe 没有控制文件/手动触发（逐帧变化+1000ms 心跳自动写 domain_state_mainmenu.jsonl），"
                            "不能发 state_checkpoint；请用 wait_ms 等它自动落盘" % (where, raw))
    if key not in STATE_CONTROL_MAP:
        raise ScenarioError("%s.domain=%r 不支持；state_checkpoint 可用：%s（mainmenu 探针无控制通道）" % (
            where, raw, ", ".join(sorted(STATE_CONTROL_MAP))))
    sp = dict(STATE_CONTROL_MAP[key])
    sp["domain"] = key
    return sp


def validate_state_checkpoint_name(name, where):
    """检查点名：非空单行字符串，strip 后 1..120 字（social state_request 行按 120 截断，trim 后作 name）。"""
    if not isinstance(name, str):
        raise ScenarioError("%s.name 必须是字符串，实为 %r" % (where, name))
    if any(c in name for c in ("\r", "\n", "\x00")):
        raise ScenarioError("%s.name 不能含换行/NUL" % where)
    s = name.strip()
    if not s:
        raise ScenarioError("%s.name 不能为空" % where)
    if len(s) > STATE_NAME_MAX_LEN:
        raise ScenarioError("%s.name 过长（%d > %d 字；social 的 state_request 行会截断）" % (where, len(s), STATE_NAME_MAX_LEN))
    return s


def validate_step(step, where, side):
    """校验已经 apply_side_overrides 的单步（单一 side）。"""
    if not isinstance(step, dict):
        raise ScenarioError("%s 必须是对象" % where)
    raw_op = step.get("op")
    if not isinstance(raw_op, str) or raw_op not in OPS:
        raise ScenarioError("%s.op=%r 不支持；可用：%s" % (where, raw_op, ", ".join(sorted(set(OPS)))))
    op = "wait_ms" if raw_op == "wait" else raw_op
    if op in ("wait_ms", "wait"):
        ms = step.get("ms", step.get("wait_ms"))
        if not is_number(ms) or ms < 0:
            raise ScenarioError("%s.ms 必须是非负数值" % where)
        return
    if op == "wait_until_trace":
        sels = [k for k in ("kind", "marker", "name", "group", "match") if k in step]
        if not sels:
            raise ScenarioError("%s 需要 kind/marker/name/group/match 至少一项" % where)
        for k in ("kind", "marker", "name", "group"):
            if k in step and (not isinstance(step[k], str) or not step[k]):
                raise ScenarioError("%s.%s 必须是非空字符串" % (where, k))
        if "match" in step and not isinstance(step["match"], dict):
            raise ScenarioError("%s.match 必须是对象" % where)
        _num_field(step, "timeout_ms", where, default=15000.0, minimum=0.0)
        _num_field(step, "poll_ms", where, default=50.0, minimum=1.0)
        return
    if op == "marker":
        validate_token(step.get("name"), where, "name")
        return
    if op == "snapshot":
        validate_token(step.get("name"), where, "name")
        if "targets" in step:
            _validate_targets(step["targets"], where + ".targets")
        return
    if op == "shot":
        validate_token(step.get("name"), where, "name")
        return
    if op == "watch_begin":
        validate_token(step.get("name"), where, "name")
        if "targets" in step:
            _validate_targets(step["targets"], where + ".targets")
        if "props" in step:
            _validate_props(step["props"], where + ".props")
        _num_field(step, "max_ms", where, minimum=0.0)
        _num_field(step, "ms", where, minimum=0.0)
        return
    if op == "watch_end":
        if "name" in step:
            validate_token(step["name"], where, "name")
        if "targets" in step:
            _validate_targets(step["targets"], where + ".targets")
        if "props" in step:
            _validate_props(step["props"], where + ".props")
        _num_field(step, "max_ms", where, minimum=0.0)
        return
    if op == "send_control":
        _raw_control(step, where)
        return
    if op == "state_checkpoint":
        validate_state_checkpoint_name(step.get("name"), where)
        state_control_spec(step.get("domain"), where)
        _int_field(step, "wait_ack_ms", where, default=STATE_DEFAULT_WAIT_ACK_MS, minimum=0, maximum=STATE_MAX_WAIT_ACK_MS)
        return
    if op == "move":
        validate_xy(step.get("xy"), where)
        return
    if op in ("click", "click_xy"):
        validate_xy(step.get("xy"), where)
        if step.get("button", "left") not in BUTTONS:
            raise ScenarioError("%s.button 必须是 left/right/middle" % where)
        _int_field(step, "times", where, default=step.get("count", 1), minimum=1, maximum=100)
        if "count" in step:
            _int_field(step, "count", where, minimum=1, maximum=100)
        return
    if op in ("down", "up"):
        if step.get("button", "left") not in BUTTONS:
            raise ScenarioError("%s.button 必须是 left/right/middle" % where)
        if "xy" in step:
            validate_xy(step["xy"], where)
        return
    if op == "drag":
        validate_xy(step.get("xy"), where)
        if "xy2" in step:
            validate_xy(step["xy2"], where, "xy2")
        elif "to" in step:
            validate_xy(step["to"], where, "to")
        else:
            raise ScenarioError("%s 缺少终点 xy2（或 to）" % where)
        _int_field(step, "hold_ms", where, default=0, minimum=0, maximum=600000)
        _int_field(step, "step_ms", where, default=12, minimum=0, maximum=10000)
        return
    if op == "wheel":
        validate_xy(step.get("xy"), where)
        n = _int_field(step, "notches", where, default=1, minimum=-10000, maximum=10000)
        if n == 0:
            raise ScenarioError("%s.notches 不能为 0" % where)
        return
    if op == "key":
        spec = step.get("key", step.get("spec"))
        if not isinstance(spec, str) or not spec.strip() or "\n" in spec or "\r" in spec:
            raise ScenarioError("%s.key 必须是非空单行字符串" % where)
        return
    if op == "wait_window":
        _num_field(step, "timeout_ms", where, minimum=0.0)
        return
    raise ScenarioError("%s.op 未实现: %s" % (where, op))


def _validate_targets(v, where):
    """targets 每项可为语义键字符串，或探针原生选择器对象。

    ShellRuntimeOracleProbe 的 targets[] 要求对象（path/name/textContains/mode...）；
    ShellRuntimeProbe 接受注册键字符串或 {key,path,name,type,match...} 对象。
    两端键名不同 → 场景顶层用 targets_by_side 分别给；runner 只做透传与浅校验。
    """
    if not isinstance(v, list):
        raise ScenarioError("%s 必须是数组" % where)
    for i, x in enumerate(v):
        if isinstance(x, str):
            if not x:
                raise ScenarioError("%s[%d] 不能是空字符串" % (where, i))
        elif isinstance(x, dict):
            if not x:
                raise ScenarioError("%s[%d] 选择器对象不能为空" % (where, i))
            for k, val in x.items():
                if not isinstance(k, str) or not k:
                    raise ScenarioError("%s[%d] 的键必须是非空字符串" % (where, i))
                if val is None or isinstance(val, (str, int, float, bool)):
                    continue
                if isinstance(val, list) and all(isinstance(e, (str, int, float, bool)) for e in val):
                    continue
                raise ScenarioError("%s[%d].%s 只能是标量或标量数组" % (where, i, k))
        else:
            raise ScenarioError("%s[%d] 必须是语义键字符串或选择器对象，实为 %r" % (where, i, x))


def _validate_props(v, where):
    if not isinstance(v, list) or not all(isinstance(x, str) and x for x in v):
        raise ScenarioError("%s 必须是属性名字符串列表" % where)


def _validate_env(v, where):
    if v is None:
        return
    if not isinstance(v, dict):
        raise ScenarioError("%s 必须是对象" % where)
    for k, val in v.items():
        if not isinstance(k, str) or not k or "=" in k or "\x00" in k:
            raise ScenarioError("%s 的变量名非法: %r" % (where, k))
        if isinstance(val, (dict, list)) or val is None:
            raise ScenarioError("%s.%s 只能是标量" % (where, k))
        if isinstance(val, str) and "\x00" in val:
            raise ScenarioError("%s.%s 含 NUL" % (where, k))


def validate_scenario(data):
    """校验场景 JSON（顶层 + 按 oracle/replica 解析后的每一步）。返回原 data。"""
    if not isinstance(data, dict):
        raise ScenarioError("场景 JSON 顶层必须是对象")
    for k in ("id", "version", "domain"):
        if k not in data or data[k] in (None, ""):
            raise ScenarioError("场景缺少必填字段 %s" % k)
    if not isinstance(data["id"], str) or not data["id"].strip() or any(c in data["id"] for c in "\r\n\x00"):
        raise ScenarioError("id 必须是非空单行字符串")
    if isinstance(data["version"], bool) or not isinstance(data["version"], (int, float, str)):
        raise ScenarioError("version 必须是数值或字符串")
    if not isinstance(data["domain"], str) or not data["domain"].strip():
        raise ScenarioError("domain 必须是非空字符串")
    if "description" in data and not isinstance(data["description"], str):
        raise ScenarioError("description 必须是字符串")
    if "calibrated" in data and not isinstance(data["calibrated"], bool):
        raise ScenarioError("calibrated 若存在必须是布尔（false=模板坐标未校准，仅允许 --dry-run）")
    steps = data.get("steps")
    if not isinstance(steps, list):
        raise ScenarioError("steps 必须是数组")
    for side in ("oracle", "replica"):
        res = resolved_scenario(data, side)
        if res.get("targets") is not None:
            _validate_targets(res["targets"], "targets")
        _validate_env(res.get("env"), "env")
        for i, step in enumerate(res["steps"]):
            validate_step(step, "steps[%d](%s)" % (i, side), side)
    return data


def resolved_scenario(data, side):
    """返回某 side 解析 *_by_side 后的浅拷贝（steps 每步已解析）。"""
    top = apply_side_overrides(data, side)
    raw_steps = data.get("steps")
    if not isinstance(raw_steps, list):
        raise ScenarioError("steps 必须是数组")
    top["steps"] = [apply_side_overrides(s, side) if isinstance(s, dict) else s for s in raw_steps]
    return top


def scenario_env_overrides(scenario_res):
    out = {}
    for k, v in (scenario_res.get("env") or {}).items():
        out[str(k)] = str(v)
    return out


def build_control_record(step, scenario_targets, seq):
    """把一步映射为 control.jsonl 行（纯函数）。非控制 op 返回 None。

    marker: 仅 seq/cmd/name。snapshot/watch_begin 默认携带场景顶层 targets；
    watch_begin 另透传 targets/props/max_ms；watch_end 仅透传步骤显式给出的字段。
    send_control 为原始对象，只补/覆盖 seq，不注入默认字段。
    """
    op = "wait_ms" if step.get("op") == "wait" else step.get("op")
    if op == "send_control":
        rec = _raw_control(step, "step")
        rec["seq"] = seq
        return rec
    if op == "marker":
        return {"seq": seq, "cmd": "marker", "name": step["name"]}
    if op == "snapshot":
        rec = {"seq": seq, "cmd": "snapshot", "name": step["name"]}
        targets = step.get("targets", scenario_targets)
        if targets is not None:
            rec["targets"] = copy.deepcopy(list(targets))
        for k in ("max_nodes", "max_depth"):
            if k in step:
                rec[k] = step[k]
        return rec
    if op == "watch_begin":
        rec = {"seq": seq, "cmd": "watch_begin", "name": step["name"]}
        targets = step.get("targets", scenario_targets)
        if targets is not None:
            rec["targets"] = copy.deepcopy(list(targets))
        if "props" in step:
            rec["props"] = list(step["props"])
        max_ms = step.get("max_ms", step.get("ms"))
        if max_ms is not None:
            rec["max_ms"] = max_ms
        for k in ("max_frames", "end_on", "every_frame", "max_nodes", "max_depth", "max_result_nodes"):
            if k in step:
                rec[k] = step[k]
        return rec
    if op == "watch_end":
        rec = {"seq": seq, "cmd": "watch_end"}
        if "name" in step:
            rec["name"] = step["name"]
        for k in ("targets", "props", "max_ms"):
            if k in step:
                rec[k] = list(step[k]) if k in ("targets", "props") else step[k]
        return rec
    if op == "state_checkpoint":
        # 只有 shop 探针没有自己的控制文件，只读共享 control.jsonl 的 marker/snapshot；
        # 对 shop 域把 state_checkpoint 规划成一条共享 marker 控制行（会同时进 runtime_trace）。
        sp = state_control_spec(step.get("domain"), "step")
        if sp["mode"] == "shared_marker":
            return {"seq": seq, "cmd": "marker", "name": step["name"].strip()}
        return None
    return None


def build_control_plan(steps, scenario_targets):
    """纯函数：把已解析 steps 规划成 (共享 control.jsonl 行, 领域状态检查点通道行)。

    共享 control seq 与旧行为一致（只有 marker/snapshot/watch_*/send_control 占号；shop 的 state_checkpoint 占一条 marker）。
    各域自己的 control seq 从 1 单调递增。dry-run 与实际运行共用本函数。
    """
    controls = []
    state_controls = []
    seq = 0
    chan_seq = {}
    for idx, step in enumerate(steps or []):
        rec = build_control_record(step, scenario_targets, seq + 1)
        if rec is not None:
            seq += 1
            controls.append(rec)
        if not isinstance(step, dict) or step.get("op") != "state_checkpoint":
            continue
        sp = state_control_spec(step.get("domain"), "steps[%d]" % idx)
        ch = sp["channel"]
        nm = step["name"].strip()
        wait_ms = step.get("wait_ack_ms", STATE_DEFAULT_WAIT_ACK_MS)
        entry = {"step_index": idx, "domain": sp["domain"], "channel": ch, "mode": sp["mode"],
                 "control_file": sp["control_file"], "state_file": sp["state_file"], "probe": sp["probe"],
                 "wait_ack_ms": int(wait_ms)}
        if sp["mode"] == "shared_marker":
            entry.update({"seq": seq, "shared_control_seq": seq, "line": copy.deepcopy(rec),
                          "side_effect": "共享 control.jsonl 的 marker：runtime_trace 也会记同名 marker（social 亦旁听）"})
        elif sp["mode"] == "jsonl_state":
            n = chan_seq.get(ch, 0) + 1
            chan_seq[ch] = n
            entry.update({"seq": n, "line": {"seq": n, "cmd": "state", "name": nm},
                          "ack_supported": bool(sp["acks"])})
            if sp["acks"]:
                entry["confirm"] = "等 kind=ack(cmd=state,seq=%d,name=%s) 落盘；超时不致命" % (n, nm)
            else:
                entry["confirm"] = "无 ack：等新落盘 kind=state 且 name=%s（超时不致命）" % nm
        elif sp["mode"] == "text_request":
            n = chan_seq.get(ch, 0) + 1
            chan_seq[ch] = n
            content = nm + " " * (n - 1)      # 重复同名靠尾随空格让文件原文变化；探针 trim 后仍是同名
            entry.update({"seq": n, "content": content, "write": "整文件覆盖为 content + \\n",
                          "confirm": "无 ack：等新落盘 kind=state 且 reason=request:%s（超时不致命）" % nm})
        state_controls.append(entry)
    return controls, state_controls


def trace_matches(rec, sel):
    """wait_until_trace 的纯匹配：kind/name/marker/group/match。"""
    if not isinstance(rec, dict):
        return False
    kind = sel.get("kind")
    if kind and rec.get("kind") != kind:
        return False
    if "marker" in sel:
        if kind is None and rec.get("kind") != "marker":
            return False
        if rec.get("name") != sel["marker"]:
            return False
    if "group" in sel:
        if kind is None and rec.get("kind") != "group_done":
            return False
        if rec.get("group") != sel["group"]:
            return False
    if "name" in sel:
        if kind is None and "kind" not in sel and rec.get("name") != sel["name"]:
            return False
        if rec.get("name") != sel["name"]:
            return False
    for k, v in (sel.get("match") or {}).items():
        if rec.get(k) != v:
            return False
    return True


# ------------------------------------------------------------------ 纯函数：启动计划
def default_probe_search():
    """默认归档诊断 DLL 发现规则。旧 ShellOracle.55b85871 是 D2 件，不自动选它。"""
    out = []
    for p in glob.glob(os.path.join(ARCHIVE_DIR, "WfOfflineProbe*.dll")):
        low = os.path.basename(p).lower()
        if "production" in low or low.endswith(".bin.dll"):
            continue
        if low.startswith("wfofflineprobe.shelloracle."):
            continue
        is_runtime = "runtime" in low or "shelltrace" in low
        is_oracle_archive = (".oracle." in low or ".bin.oracle" in low)
        if is_runtime or is_oracle_archive:
            out.append(p)
    out.sort(key=lambda p: (os.path.getmtime(p), os.path.basename(p)), reverse=True)
    return out


def discover_probe_dll():
    cands = default_probe_search()
    return cands[0] if cands else None


def build_plan(side, cfg, scenario_raw, run_dir):
    """构造实际启动/清理所用的计划（纯函数，不访问系统）。"""
    scenario = resolved_scenario(scenario_raw, side)
    targets = scenario.get("targets")
    extra_env = scenario_env_overrides(scenario)
    controls, state_controls = build_control_plan(scenario["steps"], targets)
    for sc in state_controls:
        sc["target_path"] = os.path.join(os.path.abspath(run_dir), sc["control_file"]).replace("\\", "/")
    if side == "oracle":
        exe = cfg.oracle_exe
        cwd = cfg.oracle_game_dir
        ov = dict(extra_env)
        ov.update({
            "WF_OFFLINE_REDIRECT": "http://127.0.0.1:%d" % ORACLE_PORT,
            "WF_OFFLINE_STUBS": "1",
            "WF_OFFLINE_STEPPROBE": "0",
            "WF_OFFLINE_XFORM": "1",
            "WF_OFFLINE_FINISH": "1",
            "WF_OFFLINE_DISCLAIMER_MODE": "ingame",
            "WF_RUNTIME_DIR": os.path.abspath(run_dir),
            "WF_RUNTIME_SCENARIO": scenario["id"],
            "WF_RUNTIME_DOMAIN": str(scenario["domain"]),
        })
        return {
            "side": "oracle", "run_dir": os.path.abspath(run_dir),
            "environment_tags": ["offline_mod", "fake_server"],
            "server": {"argv": [sys.executable, "-I", "-X", "utf8", "server.py", "--strict"],
                       "cwd": ORACLE_SERVER_DIR, "stdout": os.path.join(os.path.abspath(run_dir), "server.log")},
            "launch": {"argv": [exe] + GAME_ARGS, "cwd": cwd, "env_overrides": ov},
            "dll": {"live": ORACLE_LIVE_DLL, "prod_archive": cfg.prod_dll, "probe_archive": cfg.probe_dll,
                    "game_b_readonly": ORACLE_GAME_B_DLL},
            "ready": {"mode": cfg.oracle_ready, "regex": cfg.oracle_ready_regex, "latest_log": cfg.oracle_log},
            "controls": controls, "state_controls": state_controls, "steps": scenario["steps"],
            "registry": {"enabled": False, "key": REG_PLAYERPREFS_KEY, "reason": "oracle 端不碰注册表（仅 replica 启用备份/还原）"},
        }
    exe = cfg.replica_exe
    ov = dict(extra_env)
    ov.update({
        "WF_RUNTIME_DIR": os.path.abspath(run_dir),
        "WF_RUNTIME_SCENARIO": scenario["id"],
        "WF_RUNTIME_DOMAIN": str(scenario["domain"]),
    })
    run_abs = os.path.abspath(run_dir)
    argv = [exe] + GAME_ARGS + [
        "-wfscene", "Shell", "-wfwatch",
        "-wfwatchfile", os.path.join(run_abs, "watch.log"),
        "-logFile", os.path.join(run_abs, "player.log"),
    ]
    reg_enabled = not bool(getattr(cfg, "no_registry_restore", False))
    reg_plan = {
        "enabled": reg_enabled, "key": REG_PLAYERPREFS_KEY, "hive": REG_PLAYERPREFS_HIVE_NAME, "view": REG_VIEW_LABEL,
        "backup_dir": os.path.join(run_abs, "backup"),
        "backup_file": os.path.join(run_abs, "backup", "playerprefs_before.reg"),
        "snapshot_file": os.path.join(run_abs, "backup", "playerprefs_before.json"),
        "backup_before_launch": True, "restore_in_finally_after_game_killed": True,
        "if_present": "reg.exe export 整键 -> playerprefs_before.reg + 只读 snapshot json；还原：递归删整键 -> reg import 备份 -> 回读校验值集合/类型/数据摘要一致",
        "if_absent": "existed=false：不建键、不导出 .reg，只写 snapshot json(exists=false)；还原：递归删整键（含 Unity 新建的 session id/SuperSampling 等）-> 回读校验键不存在",
        "on_backup_failure": "RuntimeFailure：拒绝启动 replica（不假装有备份）",
        "on_restore_failure": "记录 run_meta.registry_backup.restore.ok=false + 追加 cleanup.errors + run 非零失败（stderr 明确 warning，不静默）",
        "reads_redirected": False,
        "note": "仅保护运行结束后的注册表恢复；运行中探针/游戏读到的 PlayerPrefs 仍是真实 HKCU 值。dry-run 只显示计划，不读写注册表。",
    }
    if not reg_enabled:
        reg_plan["planned_backup_file"] = reg_plan["backup_file"]
        reg_plan["planned_snapshot_file"] = reg_plan["snapshot_file"]
        reg_plan["backup_file"] = None
        reg_plan["snapshot_file"] = None
        reg_plan["disabled_by"] = "--no-registry-restore (debug only)"
        reg_plan["disabled_note"] = "显式关闭：不备份、不还原，运行期间对真实 PlayerPrefs 的修改将保留"
    return {
        "side": "replica", "run_dir": run_abs,
        "environment_tags": ["replica_player"] + (["scenario_env_override"] if extra_env else []),
        "launch": {"argv": argv, "cwd": REPLICA_DIR, "env_overrides": ov},
        "controls": controls, "state_controls": state_controls, "steps": scenario["steps"],
        "registry": reg_plan,
    }


def make_dry_plan(cfg, scenario_raw, base):
    plan = {"tool": "wf_runtime_run.py", "schema": SCHEMA, "plan_version": 1, "dry_run": True,
            "generated_utc": utc_now(), "side": cfg.side,
            "scenario": {"path": os.path.abspath(cfg.scenario), "id": scenario_raw["id"],
                         "version": scenario_raw["version"], "domain": scenario_raw["domain"]},
            "runs": []}
    sides = ["oracle", "replica"] if cfg.side == "both" else [cfg.side]
    for s in sides:
        rd = next_run_dir(cfg.out_root, base, s)
        p = build_plan(s, cfg, scenario_raw, rd)
        p["paths_exist"] = {}
        for label, path in [("run_dir", rd), ("exe", p["launch"]["argv"][0]),
                            ("cwd", p["launch"]["cwd"])]:
            p["paths_exist"][label] = os.path.exists(path)
        if s == "oracle":
            p["paths_exist"]["server.py"] = os.path.exists(ORACLE_SERVER_PY)
            p["paths_exist"]["prod_dll"] = os.path.exists(cfg.prod_dll)
            p["paths_exist"]["probe_dll"] = bool(cfg.probe_dll) and os.path.exists(cfg.probe_dll)
            p["probe_dll_search_dir"] = ARCHIVE_DIR
            p["probe_dll_search_note"] = "默认找 RuntimeOracle*/Runtime*/ShellRuntime* 归档，排除旧 ShellOracle 与 production；可用 --probe-dll 指定"
        plan["runs"].append(p)
    return plan


# ------------------------------------------------------------------ 系统探测/子进程（仅实际运行用）
def run_capture(argv, timeout=20.0, cwd=None):
    """统一捕获子进程输出（bytes→utf8 replace），不经过 shell。"""
    try:
        p = subprocess.run(argv, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                           timeout=timeout, stdin=subprocess.DEVNULL)
        return p.returncode, (p.stdout or b"").decode("utf-8", "replace")
    except subprocess.TimeoutExpired as e:
        out = e.stdout or b""
        if isinstance(out, bytes):
            out = out.decode("utf-8", "replace")
        return 124, out + "\n[timeout %.1fs]" % timeout
    except FileNotFoundError as e:
        return 127, str(e)


def wf_click(args, timeout=20.0):
    return run_capture([sys.executable, "-I", "-X", "utf8", WF_CLICK] + [str(x) for x in args],
                       timeout=timeout, cwd=HERE)


def port_open(port, host="127.0.0.1", timeout=0.35):
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.settimeout(timeout)
    try:
        return s.connect_ex((host, int(port))) == 0
    except OSError:
        return False
    finally:
        try:
            s.close()
        except OSError:
            pass


def list_process_names():
    """返回当前进程映像名列表（小写）；Windows tasklist，其它平台 ps 兜底。"""
    if os.name == "nt":
        p = subprocess.run(["tasklist", "/FO", "CSV", "/NH"], stdout=subprocess.PIPE,
                           stderr=subprocess.DEVNULL, timeout=15, stdin=subprocess.DEVNULL)
        text = (p.stdout or b"").decode("mbcs", "replace")
        names = []
        for row in csv.reader(io.StringIO(text)):
            if row:
                names.append(row[0].strip().lower())
        return names
    rc, out = run_capture(["ps", "-eo", "comm="], timeout=10)
    return [os.path.basename(x.strip()).lower() for x in out.splitlines() if x.strip()] if rc == 0 else []


PIDLINE_RE = re.compile(r"^pid=\s*(\d+)\s+hwnd=(0x[0-9A-Fa-f]+)\s+rect=\(\s*(-?\d+),\s*(-?\d+)\s+(\d+)x(\d+)\)\s*(.*)$")


def parse_pidlist_output(text):
    out = []
    for line in (text or "").splitlines():
        m = PIDLINE_RE.match(line.strip())
        if not m:
            continue
        out.append({"pid": int(m.group(1)), "hwnd": int(m.group(2), 16), "hwnd_hex": "0x%X" % int(m.group(2), 16),
                    "rect": [int(m.group(3)), int(m.group(4)), int(m.group(5)), int(m.group(6))],
                    "title": m.group(7).strip()})
    return out


BOX_RE = re.compile(r"^ok box\s+(-?\d+)\s+(-?\d+)\s+(-?\d+)\s+(-?\d+)", re.M)


def parse_box_output(text):
    m = BOX_RE.search(text or "")
    if not m:
        return None
    l, t, r, b = map(int, m.groups())
    if r <= l or b <= t:
        return None
    return [l, t, r, b]


def cursor_from_output(text):
    m = re.search(r"^ok cursor\s+(-?\d+)\s+(-?\d+)", text or "", re.M)
    return [int(m.group(1)), int(m.group(2))] if m else None


def is_console_title(title):
    low = (title or "").lower()
    return "melonloader" in low or "console" in low


def choose_game_window(candidates, side, own_pid=None, explicit_hwnd=None):
    """从 wf_click pidlist 结果里只挑游戏窗：排除 MelonLoader 控制台；优先自有 PID/纯标题/大面积。"""
    if explicit_hwnd is not None:
        for w in candidates:
            if int(w["hwnd"]) == int(explicit_hwnd):
                return w
        return None
    valid = []
    for w in candidates:
        title = w.get("title", "")
        if side == "oracle":
            if is_console_title(title):
                continue
            # 原版游戏窗标题通常就是 Warpforge；带 MelonLoader/版本尾巴的是控制台
            if "warpforge" not in title.lower():
                continue
        else:
            if "warpforgereplica" not in title.lower():
                continue
        valid.append(w)
    if not valid:
        return None

    def rank(w):
        title = w.get("title", "").strip().lower()
        own = 0 if (own_pid is not None and int(w["pid"]) == int(own_pid)) else 1
        exact = 0 if title in ("warpforge", "warpforgereplica") else 1
        area = int(w["rect"][2]) * int(w["rect"][3])
        return (own, exact, -area)

    valid.sort(key=rank)
    return valid[0]


def find_window_live(side, own_pid=None, explicit_hwnd=None):
    token = "Warpforge" if side == "oracle" else "WarpforgeReplica"
    rc, out = wf_click(["pidlist", token], timeout=10)
    cands = parse_pidlist_output(out) if rc == 0 else []
    w = choose_game_window(cands, side, own_pid=own_pid, explicit_hwnd=explicit_hwnd)
    if not w:
        return None, cands
    hx = w["hwnd_hex"]
    rc2, out2 = wf_click(["box", hx], timeout=10)
    box = parse_box_output(out2) if rc2 == 0 else None
    if not box:
        return None, cands
    w = dict(w)
    w["client"] = box
    w["client_w"] = box[2] - box[0]
    w["client_h"] = box[3] - box[1]
    return w, cands


def port_busy_oracle():
    busy = []
    if port_open(ORACLE_PORT):
        busy.append("127.0.0.1:%d" % ORACLE_PORT)
    if port_open(AGENT_PORT):
        busy.append("127.0.0.1:%d(AgentBridge)" % AGENT_PORT)
    return busy


def preflight_oracle(cfg):
    """原版安全预检：文件、md5、并发进程/端口。不改任何文件。"""
    for label, p in (("oracle exe", cfg.oracle_exe), ("server.py", ORACLE_SERVER_PY),
                     ("生产 DLL 归档", cfg.prod_dll), ("诊断 DLL", cfg.probe_dll)):
        if not p or not os.path.isfile(p):
            raise RuntimeFailure("oracle 预检失败：%s 不存在: %s%s" % (
                label, p, "（用 --probe-dll 指定 RuntimeOracle 归档 DLL）" if label == "诊断 DLL" else ""))
    prod_md5 = md5_file(cfg.prod_dll)
    probe_md5 = md5_file(cfg.probe_dll)
    if prod_md5 == probe_md5:
        raise RuntimeFailure("oracle 预检失败：--probe-dll 与生产归档 md5 相同 (%s)，不是诊断 DLL" % prod_md5)
    procs = list_process_names()
    bad = sorted(set(n for n in procs if n.startswith("warpforge") or "melonloader" in n))
    if bad:
        raise RuntimeFailure("oracle 并发预检失败：已有 Warpforge/MelonLoader 进程 %s；请先自行关闭" % bad)
    busy = port_busy_oracle()
    if busy:
        raise RuntimeFailure("oracle 并发预检失败：端口占用 %s；拒绝并发/不确定归属的旧桥" % busy)
    live_before = md5_file(ORACLE_LIVE_DLL) if os.path.isfile(ORACLE_LIVE_DLL) else None
    game_b_before = md5_file(ORACLE_GAME_B_DLL) if os.path.isfile(ORACLE_GAME_B_DLL) else None
    return {"prod_md5_expected": prod_md5, "probe_md5_expected": probe_md5,
            "live_before_md5": live_before, "game_b_before_md5": game_b_before,
            "process_names_checked": True, "ports_checked": [ORACLE_PORT, AGENT_PORT],
            "existing_processes": bad, "busy_ports": busy}


def preflight_replica(cfg):
    procs = list_process_names()
    bad = sorted(set(n for n in procs if n.startswith("warpforgeplayer") or n.startswith("warpforgereplica")))
    _, cands = find_window_live("replica")
    if cands:
        bad.append("window WARPforgereplica/pid=%s" % ",".join(str(w["pid"]) for w in cands))
    if bad:
        raise RuntimeFailure("replica 并发预检失败：已有复刻 Player 进程/窗口 %s" % bad)
    if not os.path.isfile(cfg.replica_exe):
        raise RuntimeFailure("replica exe 不存在: %s" % cfg.replica_exe)
    return {"process_names_checked": True, "existing_processes": bad}


def kill_tree(proc, timeout=15.0):
    """只杀自己 Popen 的进程树；返回记录。"""
    rec = {"pid": getattr(proc, "pid", None), "already_exited": False, "method": None, "rc": None}
    if proc is None:
        rec["already_exited"] = True
        return rec
    if proc.poll() is not None:
        rec["already_exited"] = True
        rec["returncode"] = proc.returncode
        return rec
    if os.name == "nt":
        rc, out = run_capture(["taskkill", "/PID", str(proc.pid), "/T", "/F"], timeout=timeout)
        rec.update({"method": "taskkill /PID /T /F", "rc": rc, "output": out.strip()[:1000]})
    else:
        rec["method"] = "terminate/kill"
        try:
            proc.terminate()
        except OSError:
            pass
    try:
        proc.wait(timeout=5.0)
    except subprocess.TimeoutExpired:
        try:
            if os.name != "nt":
                proc.kill()
            else:
                # taskkill /T 已覆盖子进程；父进程被单独取出时再直接 kill 自己这个句柄
                subprocess.run(["taskkill", "/PID", str(proc.pid), "/F"], stdout=subprocess.DEVNULL,
                               stderr=subprocess.DEVNULL, timeout=10)
        except Exception as e:
            rec["wait_error"] = "%s: %s" % (type(e).__name__, e)
    rec["returncode"] = proc.poll()
    return rec


# ------------------------------------------------------------------ 运行器
class Runner:
    def __init__(self, cfg, side, scenario_res, run_dir, base_meta):
        self.cfg = cfg
        self.side = side
        self.scenario = scenario_res
        self.run_dir = os.path.abspath(run_dir)
        self.meta = base_meta
        self.control_path = os.path.join(self.run_dir, "control.jsonl")
        self.inputs_path = os.path.join(self.run_dir, "inputs.jsonl")
        self.trace_path = os.path.join(self.run_dir, "runtime_trace.jsonl")
        self.targets = scenario_res.get("targets")
        self.seq = 0
        self.current_marker = None
        self.control_records = []
        self.state_seq = {}                 # 各域旁路控制文件自己的 seq（从 1 单调递增）
        self.state_control_records = []     # 每次 state_checkpoint 的落盘/确认记录（也写 run_meta.state_controls）
        self.steps_log = []
        self.inputs_written = 0
        self.window = None
        self.game_proc = None
        self.server_proc = None
        self.server_fp = None
        self.prod_before_signature = None
        self.ready_info = base_meta.setdefault("ready", {})    # 会话447 修：原写未定义的 meta（__init__ NameError，实跑/纯函数构造都会撞）
        self.step_times = []

    def update_meta(self):
        n = 0
        b = 0
        kinds = {}
        if os.path.isfile(self.trace_path):
            b = os.path.getsize(self.trace_path)
            try:
                with open(self.trace_path, "r", encoding="utf-8", errors="replace") as f:
                    for line in f:
                        line = line.strip()
                        if not line:
                            continue
                        n += 1
                        try:
                            kinds[json.loads(line).get("kind", "?")] = kinds.get(json.loads(line).get("kind", "?"), 0) + 1
                        except Exception:
                            kinds["<invalid>"] = kinds.get("<invalid>", 0) + 1
            except OSError:
                pass
        self.meta["trace"] = {"file": self.trace_path, "present": os.path.isfile(self.trace_path),
                              "bytes": b, "lines": n, "kinds": kinds}
        self.meta["inputs_written"] = self.inputs_written
        self.meta["controls_sent"] = len(self.control_records)
        self.meta["state_checkpoints_sent"] = len(self.state_control_records)
        self.meta["state_controls"] = self.state_control_records
        self.meta["current_marker"] = self.current_marker
        self.meta["window"] = self.window
        self.meta["steps"] = self.steps_log
        self.meta["pid"] = self.game_proc.pid if self.game_proc is not None else None
        self.meta["server_pid"] = self.server_proc.pid if self.server_proc is not None else None
        atomic_write_json(os.path.join(self.run_dir, "run_meta.json"), self.meta)

    # ---------------- 进程启动
    def start_server(self):
        plan = build_plan("oracle", self.cfg, self.scenario_raw_original, self.run_dir)
        srv = plan["server"]
        self.server_fp = open(srv["stdout"], "wb")
        flags = getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0)
        self.server_proc = subprocess.Popen(srv["argv"], cwd=srv["cwd"], stdout=self.server_fp,
                                            stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL,
                                            creationflags=flags)
        self.meta["commands"]["server"] = srv
        self.meta["server_started_utc"] = utc_now()
        self.update_meta()
        deadline = time.monotonic() + float(self.cfg.server_ready_sec)
        while time.monotonic() < deadline:
            if self.server_proc.poll() is not None:
                raise RuntimeFailure("假服务端提前退出 rc=%s；见 %s" % (self.server_proc.returncode, srv["stdout"]))
            if port_open(ORACLE_PORT):
                self.meta["server_listening"] = True
                return
            time.sleep(0.15)
        raise RuntimeFailure("等待假服务端 127.0.0.1:%d 就绪超时 %.1fs" % (ORACLE_PORT, self.cfg.server_ready_sec))

    def _launch(self, argv, cwd, env_overrides):
        env = dict(os.environ)
        env.pop("ELECTRON_RUN_AS_NODE", None)
        env.update(env_overrides)
        env.pop("ELECTRON_RUN_AS_NODE", None)       # 场景 env 也不能把它带回来
        flags = getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0)
        return subprocess.Popen(argv, cwd=cwd, env=env, stdout=subprocess.DEVNULL,
                                stderr=subprocess.DEVNULL, stdin=subprocess.DEVNULL, creationflags=flags)

    def launch_replica(self):
        plan = build_plan("replica", self.cfg, self.scenario_raw_original, self.run_dir)
        self.meta["commands"]["launch"] = plan["launch"]
        self.meta["launch_started_utc"] = utc_now()
        self.game_proc = self._launch(plan["launch"]["argv"], plan["launch"]["cwd"], plan["launch"]["env_overrides"])
        self.update_meta()

    def launch_oracle(self):
        plan = build_plan("oracle", self.cfg, self.scenario_raw_original, self.run_dir)
        self.meta["commands"]["launch"] = plan["launch"]
        self.ready_info["log_offset_preexisting_bytes"] = 0
        try:
            if os.path.isfile(self.cfg.oracle_log):
                with open(self.cfg.oracle_log, "rb") as f:
                    self.prod_before_signature = f.read()
        except OSError:
            self.prod_before_signature = None
        self.meta["launch_started_utc"] = utc_now()
        self.game_proc = self._launch(plan["launch"]["argv"], plan["launch"]["cwd"], plan["launch"]["env_overrides"])
        self.update_meta()

    def wait_oracle_ready(self):
        mode = self.cfg.oracle_ready
        try:
            rx = re.compile(self.cfg.oracle_ready_regex)
        except re.error as e:
            raise RuntimeFailure("--oracle-ready-regex 非法: %s" % e)
        deadline = time.monotonic() + float(self.cfg.window_timeout_sec)
        last_ping = 0.0
        while time.monotonic() < deadline:
            if self.game_proc.poll() is not None:
                raise RuntimeFailure("原版游戏提前退出 rc=%s；见 %s" % (self.game_proc.returncode, self.cfg.oracle_log))
            now = time.monotonic()
            if mode in ("any", "log"):
                delta = ""
                try:
                    if os.path.isfile(self.cfg.oracle_log):
                        with open(self.cfg.oracle_log, "rb") as f:
                            cur = f.read()
                        old = self.prod_before_signature
                        if old and cur.startswith(old):
                            delta = cur[len(old):].decode("utf-8", "replace")
                        elif old is None or cur != old:
                            # 日志被轮转/截断：只能读新文件；并要求文件确实是启动后写的
                            delta = cur.decode("utf-8", "replace")
                except OSError:
                    delta = ""
                hits = [ln.strip() for ln in delta.splitlines() if rx.search(ln)]
                if hits:
                    self.ready_info.update({"ready_by": "log", "matched_line": hits[0][:400],
                                            "oracle_log": self.cfg.oracle_log})
                    self.meta["ready"] = self.ready_info
                    return
            if mode in ("any", "ping") and now - last_ping >= 0.8:
                last_ping = now
                rc, out = run_capture([sys.executable, "-I", "-X", "utf8", WF_AGENT, "ping"], timeout=4.0)
                if rc == 0:
                    self.ready_info.update({"ready_by": "ping", "ping_output": out.strip()[:400],
                                            "oracle_log": self.cfg.oracle_log})
                    self.meta["ready"] = self.ready_info
                    return
            time.sleep(0.2)
        raise RuntimeFailure("等待原版 SHELL-RUNTIME 就绪超时 %.1fs（mode=%s regex=%r）" % (
            self.cfg.window_timeout_sec, mode, self.cfg.oracle_ready_regex))

    def _check_alive(self):
        if self.game_proc is not None and self.game_proc.poll() is not None:
            raise RuntimeFailure("游戏进程已退出 rc=%s" % self.game_proc.returncode)

    def wait_window(self, timeout_sec=None):
        timeout = float(self.cfg.window_timeout_sec if timeout_sec is None else timeout_sec)
        own = self.game_proc.pid if self.game_proc is not None else None
        deadline = time.monotonic() + timeout
        while time.monotonic() < deadline:
            self._check_alive()
            w, _ = find_window_live(self.side, own_pid=own, explicit_hwnd=self.cfg.hwnd)
            if w is not None:
                self.window = w
                return w
            time.sleep(0.25)
        raise RuntimeFailure("等待 %s 游戏窗口超时 %.1fs（explicit_hwnd=%r）" % (self.side, timeout, self.cfg.hwnd))

    def warmup(self):
        ms = max(0.0, float(self.cfg.ready_sec) * 1000.0)
        if ms:
            self._sleep_ms(ms)
        self._check_alive()
        self.meta["ready"]["warmup_ms"] = ms
        self.update_meta()

    def _sleep_ms(self, ms):
        end = time.monotonic() + max(0.0, float(ms)) / 1000.0
        while True:
            self._check_alive()
            remain = end - time.monotonic()
            if remain <= 0:
                return
            time.sleep(min(0.1, remain))

    # ---------------- 窗口/输入
    def _focus_current(self):
        own = self.game_proc.pid if self.game_proc is not None else None
        if self.window is None:
            self.window = self.wait_window()
        hx = self.window["hwnd_hex"]
        rc, out = wf_click(["win", hx], timeout=15)
        if rc != 0:
            self.window = None
            self.wait_window()
            hx = self.window["hwnd_hex"]
            rc, out = wf_click(["win", hx], timeout=15)
            if rc != 0:
                raise RuntimeFailure("wf_click win %s 失败: %s" % (hx, out.strip()))
        rc, out = wf_click(["box", hx], timeout=10)
        box = parse_box_output(out) if rc == 0 else None
        if not box:
            # 句柄失效（窗口重建）→ 重新定位同一 side/PID 的游戏窗
            self.window = self.wait_window(timeout_sec=min(10.0, float(self.cfg.window_timeout_sec)))
            hx = self.window["hwnd_hex"]
            wf_click(["win", hx], timeout=15)
            rc, out = wf_click(["box", hx], timeout=10)
            box = parse_box_output(out) if rc == 0 else None
            if not box:
                raise RuntimeFailure("取不到游戏窗口客户区: %s" % out.strip())
        self.window["client"] = box
        self.window["client_w"] = box[2] - box[0]
        self.window["client_h"] = box[3] - box[1]
        return box

    def _abs_xy(self, rel, box):
        return [int(box[0]) + int(rel[0]), int(box[1]) + int(rel[1])]

    def _log_input(self, rec):
        """真实注入前先落盘 inputs.jsonl（逐行 flush/close）。"""
        rec = dict(rec)
        rec.setdefault("utc_ms", utc_ms())
        rec.setdefault("marker", self.current_marker)
        rec.setdefault("hwnd", self.window["hwnd_hex"] if self.window else None)
        rec["side"] = self.side
        append_jsonl(self.inputs_path, rec)
        self.inputs_written += 1

    def _click_ok(self, args, what, timeout=20.0):
        rc, out = wf_click(args, timeout=timeout)
        if rc != 0 or not (out or "").lstrip().startswith("ok"):
            raise RuntimeFailure("wf_click %s 失败 rc=%s: %s" % (what, rc, (out or "").strip()[:600]))
        return out.strip()

    def _do_move(self, rel, parent=None):
        box = self._focus_current()
        sx, sy = self._abs_xy(rel, box)
        rec = {"op": "move", "rel": list(rel), "screen": [sx, sy], "utc_ms": utc_ms(),
               "hwnd": self.window["hwnd_hex"], "marker": self.current_marker, "side": self.side}
        if parent:
            rec["parent_op"] = parent
        self._log_input(rec)
        self._click_ok(["move", sx, sy], "move")

    def _do_click(self, step):
        box = self._focus_current()
        rel = step["xy"]
        sx, sy = self._abs_xy(rel, box)
        button = step.get("button", "left")
        times = int(step.get("times", step.get("count", 1)))
        rec = {"op": "click", "rel": list(rel), "screen": [sx, sy], "button": button, "times": times,
               "utc_ms": utc_ms(), "hwnd": self.window["hwnd_hex"], "marker": self.current_marker, "side": self.side}
        self._log_input(rec)
        self._click_ok(["click", sx, sy, button, times], "click")

    def _do_down_up(self, step, op):
        box = self._focus_current()
        button = step.get("button", "left")
        if "xy" in step:
            rel = list(step["xy"])
            sx, sy = self._abs_xy(rel, box)
            # down/up 自身不带坐标：先注入 move；该 move 也作为真实输入单独落盘
            self._log_input({"op": "move", "rel": rel, "screen": [sx, sy], "utc_ms": utc_ms(),
                             "hwnd": self.window["hwnd_hex"], "marker": self.current_marker,
                             "side": self.side, "parent_op": op})
            self._click_ok(["move", sx, sy], "move")
        else:
            rc, out = wf_click(["cursor"], timeout=10)
            screen = cursor_from_output(out) if rc == 0 else None
            if screen is None:
                raise RuntimeFailure("wf_click cursor 失败: %s" % out.strip())
            sx, sy = screen
            rel = [sx - int(box[0]), sy - int(box[1])]
        self._log_input({"op": op, "button": button, "rel": rel, "screen": [sx, sy], "utc_ms": utc_ms(),
                         "hwnd": self.window["hwnd_hex"], "marker": self.current_marker, "side": self.side})
        self._click_ok([op, button], op)

    def _do_drag(self, step):
        box = self._focus_current()
        rel1 = list(step["xy"])
        rel2 = list(step["xy2"] if "xy2" in step else step["to"])
        s1 = self._abs_xy(rel1, box)
        s2 = self._abs_xy(rel2, box)
        hold = int(step.get("hold_ms", 0))
        step_ms = int(step.get("step_ms", 12))
        self._log_input({"op": "drag", "rel": rel1, "rel2": rel2, "screen": s1, "screen2": s2,
                         "hold_ms": hold, "step_ms": step_ms, "utc_ms": utc_ms(),
                         "hwnd": self.window["hwnd_hex"], "marker": self.current_marker, "side": self.side})
        self._click_ok(["drag", s1[0], s1[1], s2[0], s2[1], hold, step_ms], "drag", timeout=60)

    def _do_wheel(self, step):
        box = self._focus_current()
        rel = list(step["xy"])
        sx, sy = self._abs_xy(rel, box)
        notches = int(step.get("notches", 1))
        self._log_input({"op": "wheel", "rel": rel, "screen": [sx, sy], "notches": notches, "utc_ms": utc_ms(),
                         "hwnd": self.window["hwnd_hex"], "marker": self.current_marker, "side": self.side})
        self._click_ok(["wheel", sx, sy, notches], "wheel")

    def _do_key(self, step):
        box = self._focus_current()
        spec = str(step.get("key", step.get("spec")))
        self._log_input({"op": "key", "key": spec, "rel": None, "screen": None, "utc_ms": utc_ms(),
                         "hwnd": self.window["hwnd_hex"], "marker": self.current_marker, "side": self.side})
        self._click_ok(["key", spec], "key")

    def _do_shot(self, step):
        name = step["name"]
        fname = name if name.lower().endswith(".png") else name + ".png"
        shot_dir = os.path.join(self.run_dir, "shots")
        os.makedirs(shot_dir, exist_ok=True)
        path = os.path.join(shot_dir, fname)
        self._focus_current()
        out = self._click_ok(["shot", path, self.window["hwnd_hex"]], "shot", timeout=40)
        if not os.path.isfile(path):
            raise RuntimeFailure("wf_click shot 返回成功但文件不存在: %s" % path)
        return {"file": path, "message": out[:300]}

    # ---------------- 控制流/轨迹
    def _send_control(self, rec):
        rec = dict(rec)
        self.seq += 1
        rec["seq"] = self.seq
        append_jsonl(self.control_path, rec)
        self.control_records.append(rec)
        if rec.get("cmd") == "marker":
            self.current_marker = rec.get("name")
        return rec

    # ---------------- 领域状态检查点（只写 <run>/ 下的旁路控制文件，不碰真实存档）
    def _state_file_offset(self, path):
        try:
            return os.path.getsize(path) if os.path.isfile(path) else 0
        except OSError:
            return 0

    def _new_state_rows(self, path, offset):
        """只读 offset 之后新追加的完整 JSON 行；半行/坏行跳过（下一轮重读同一起点仍能拿到）。"""
        try:
            if not os.path.isfile(path) or os.path.getsize(path) <= offset:
                return []
            with open(path, "rb") as f:
                f.seek(offset)
                data = f.read()
        except OSError:
            return []
        rows = []
        for line in data.decode("utf-8", "replace").split("\n"):
            line = line.strip()
            if not line:
                continue
            try:
                r = json.loads(line)
            except Exception:
                continue
            if isinstance(r, dict):
                rows.append(r)
        return rows

    def _confirm_state_checkpoint(self, sp, seq, name, offset, wait_ms):
        """等探针确认（只读轮询）；超时不抛错，只如实记录 received=false。"""
        out = {"received": False, "via": sp["acks"] and "ack" or "state_row", "file": sp["state_file"],
               "timeout_ms": int(wait_ms), "waited_ms": 0}
        if wait_ms <= 0:
            out["skipped"] = True
            return out
        path = os.path.join(self.run_dir, sp["state_file"])
        t0 = time.monotonic()
        deadline = t0 + float(wait_ms) / 1000.0
        while True:
            for row in self._new_state_rows(path, offset):
                kind = row.get("kind")
                if sp["acks"]:
                    if (kind == "ack" and row.get("cmd") == "state" and row.get("seq") == seq
                            and row.get("name") in (None, name)):
                        out.update({"received": True, "via": "ack", "ok": bool(row.get("ok", True)),
                                    "ack_seq": row.get("seq"), "ack_name": row.get("name"),
                                    "waited_ms": round((time.monotonic() - t0) * 1000.0, 1)})
                        return out
                elif kind == "state":
                    if sp["mode"] == "jsonl_state" and row.get("name") == name:
                        out.update({"received": True, "via": "state_row", "probe_seq": row.get("seq"),
                                    "waited_ms": round((time.monotonic() - t0) * 1000.0, 1)})
                        return out
                    if sp["mode"] == "text_request" and row.get("reason") == "request:" + name:
                        out.update({"received": True, "via": "state_row", "probe_seq": row.get("seq"),
                                    "reason": row.get("reason"),
                                    "waited_ms": round((time.monotonic() - t0) * 1000.0, 1)})
                        return out
            now = time.monotonic()
            if now >= deadline:
                break
            self._check_alive()
            time.sleep(min(0.05, max(0.005, deadline - now)))
        out["waited_ms"] = round((time.monotonic() - t0) * 1000.0, 1)
        return out

    def _do_state_checkpoint(self, step):
        """追加领域状态检查点请求：按探针源码走各自通道；每次写 inputs.jsonl + run_meta.state_controls。"""
        sp = state_control_spec(step.get("domain"), "step")
        ch = sp["channel"]
        name = step["name"].strip()
        wait_ms = int(step.get("wait_ack_ms", STATE_DEFAULT_WAIT_ACK_MS))
        t0 = time.monotonic()
        if sp["mode"] == "shared_marker":
            rec = build_control_record(step, self.targets, self.seq + 1)
            sent = self._send_control(rec)
            written_ms = utc_ms()
            detail = {"domain": sp["domain"], "channel": ch, "mode": sp["mode"], "control_file": sp["control_file"],
                      "state_file": sp["state_file"], "seq": sent["seq"], "cmd": "marker", "name": name,
                      "line": sent, "confirm": None,
                      "note": "ShopEconomyStateProbe 只读共享 control.jsonl 的 marker；runtime_trace 同时会记同名 marker(name=%s)" % name}
            recin = {"op": "state_checkpoint", "domain": sp["domain"], "channel": ch, "mode": sp["mode"],
                     "control_file": sp["control_file"], "seq": sent["seq"], "cmd": "marker", "name": name,
                     "line": sent, "written": True, "written_utc_ms": written_ms, "utc_ms": written_ms, "confirm": None,
                     "shared_control": True}
            self._log_input(recin)
            self.state_control_records.append(dict(detail, written_utc_ms=written_ms))
            return detail
        n = self.state_seq.get(ch, 0) + 1
        self.state_seq[ch] = n
        state_path = os.path.join(self.run_dir, sp["state_file"])
        offset = self._state_file_offset(state_path)
        ctl_path = os.path.join(self.run_dir, sp["control_file"])
        detail = {"domain": sp["domain"], "channel": ch, "mode": sp["mode"], "control_file": sp["control_file"],
                  "state_file": sp["state_file"], "seq": n, "name": name}
        recin = {"op": "state_checkpoint", "domain": sp["domain"], "channel": ch, "mode": sp["mode"],
                 "control_file": sp["control_file"], "state_file": sp["state_file"], "seq": n, "name": name}
        if sp["mode"] == "jsonl_state":
            line = {"seq": n, "cmd": "state", "name": name}
            append_jsonl(ctl_path, line)
            written_ms = utc_ms()
            detail.update({"cmd": "state", "line": line})
            recin.update({"cmd": "state", "line": line, "written": True, "written_utc_ms": written_ms, "utc_ms": written_ms})
        else:  # text_request（social）：整文件覆盖成单行；第 n 次同名请求带 n-1 个尾随空格让原文变化
            content = name + " " * (n - 1)
            with open(ctl_path, "w", encoding="utf-8", newline="\n") as f:
                f.write(content + "\n")
            written_ms = utc_ms()
            detail.update({"cmd": "request", "content": content, "write": "overwrite state_request.txt = content + LF"})
            recin.update({"cmd": "request", "content": content, "written": True, "written_utc_ms": written_ms, "utc_ms": written_ms})
        confirm = self._confirm_state_checkpoint(sp, n, name, offset, wait_ms)
        elapsed_ms = round((time.monotonic() - t0) * 1000.0, 1)
        detail.update({"confirm": confirm, "wait_ack_ms": wait_ms, "elapsed_ms": elapsed_ms})
        recin.update({"confirm": confirm, "wait_ack_ms": wait_ms, "confirm_utc_ms": utc_ms(), "elapsed_ms": elapsed_ms})
        self._log_input(recin)
        self.state_control_records.append({"domain": sp["domain"], "channel": ch, "mode": sp["mode"],
                                           "control_file": sp["control_file"], "state_file": sp["state_file"],
                                           "seq": n, "name": name, "written_utc_ms": written_ms,
                                           "confirm": confirm, "wait_ack_ms": wait_ms, "elapsed_ms": elapsed_ms})
        return detail

    def _wait_trace(self, step):
        deadline = time.monotonic() + float(step.get("timeout_ms", 15000.0)) / 1000.0
        poll = max(0.005, float(step.get("poll_ms", 50.0)) / 1000.0)
        errors = []
        while True:
            self._check_alive()
            if os.path.isfile(self.trace_path):
                try:
                    with open(self.trace_path, "r", encoding="utf-8", errors="replace") as f:
                        for line in f:
                            line = line.strip()
                            if not line:
                                continue
                            try:
                                rec = json.loads(line)
                            except Exception:
                                continue       # 可能正写到半行，下轮再读
                            if rec.get("kind") == "error":
                                errors.append(rec)
                                errors = errors[-3:]
                            if trace_matches(rec, step):
                                return rec
                except OSError:
                    pass
            if time.monotonic() >= deadline:
                detail = "；最近 error: %s" % json.dumps(errors[-1], ensure_ascii=False)[:300] if errors else ""
                raise RuntimeFailure("wait_until_trace 超时 %.0fms: %s%s" % (
                    step.get("timeout_ms", 15000.0), {k: v for k, v in step.items() if k not in ("op", "timeout_ms", "poll_ms")}, detail))
            time.sleep(poll)

    def execute_steps(self, steps):
        for idx, step in enumerate(steps):
            op = "wait_ms" if step.get("op") == "wait" else step["op"]
            t0 = time.monotonic()
            started = utc_now()
            detail = {}
            try:
                if op == "wait_ms":
                    self._sleep_ms(float(step["ms"]))
                    detail = {"ms": step["ms"]}
                elif op == "wait_until_trace":
                    rec = self._wait_trace(step)
                    detail = {"matched_kind": rec.get("kind"), "matched_name": rec.get("name") or rec.get("group"),
                              "matched_frame": rec.get("frame"), "matched_app_time_s": rec.get("app_time_s")}
                elif op in ("marker", "snapshot", "watch_begin", "watch_end"):
                    rec = build_control_record(step, self.targets, self.seq + 1)
                    sent = self._send_control(rec)
                    detail = {"seq": sent["seq"], "cmd": sent["cmd"], "name": sent.get("name")}
                elif op == "send_control":
                    rec = build_control_record(step, self.targets, self.seq + 1)
                    sent = self._send_control(rec)
                    detail = {"seq": sent["seq"], "cmd": sent["cmd"], "name": sent.get("name")}
                elif op == "state_checkpoint":
                    detail = self._do_state_checkpoint(step)
                elif op == "shot":
                    detail = self._do_shot(step)
                elif op == "move":
                    self._do_move(step["xy"])
                elif op in ("click", "click_xy"):
                    self._do_click(step)
                elif op in ("down", "up"):
                    self._do_down_up(step, op)
                elif op == "drag":
                    self._do_drag(step)
                elif op == "wheel":
                    self._do_wheel(step)
                elif op == "key":
                    self._do_key(step)
                elif op == "wait_window":
                    timeout = step.get("timeout_ms")
                    w = self.wait_window(timeout_sec=(timeout / 1000.0 if timeout is not None else None))
                    detail = {"hwnd": w["hwnd_hex"], "client": w["client"]}
                else:
                    raise RuntimeFailure("未实现的 op: %s" % op)
            except BaseException as e:
                self.steps_log.append({"index": idx, "op": op, "name": step.get("name"), "status": "error",
                                       "started_utc": started, "elapsed_ms": round((time.monotonic() - t0) * 1000.0, 3),
                                       "error": str(e)[:600], "detail": detail})
                self.update_meta()
                raise
            self.steps_log.append({"index": idx, "op": op, "name": step.get("name"), "status": "ok",
                                   "started_utc": started, "elapsed_ms": round((time.monotonic() - t0) * 1000.0, 3),
                                   "detail": detail})
            self.update_meta()

    def cleanup(self):
        cleanup = {"game": None, "server": None, "errors": []}
        if self.game_proc is not None:
            try:
                cleanup["game"] = kill_tree(self.game_proc)
            except Exception as e:
                cleanup["errors"].append("kill game: %s: %s" % (type(e).__name__, e))
        if self.server_proc is not None:
            try:
                cleanup["server"] = kill_tree(self.server_proc)
            except Exception as e:
                cleanup["errors"].append("kill server: %s: %s" % (type(e).__name__, e))
            if cleanup["server"] is not None and cleanup["server"].get("returncode") is None:
                cleanup["errors"].append("server process still alive after kill: pid=%s" % self.server_proc.pid)
        if self.game_proc is not None and cleanup["game"] is not None and cleanup["game"].get("returncode") is None:
            cleanup["errors"].append("game process still alive after kill: pid=%s" % self.game_proc.pid)
        try:
            if self.server_fp is not None:
                self.server_fp.close()
        except Exception:
            pass
        self.server_fp = None
        return cleanup


# ------------------------------------------------------------------ 生产 DLL 恢复
def restore_production_dll(cfg, state, run_dir, backup_path=None):
    """从生产归档写回 game/Mods 并做 md5 校验。不写 game_b。返回核对记录。"""
    live = ORACLE_LIVE_DLL
    archive = cfg.prod_dll
    errors = []
    for attempt in range(24):
        try:
            shutil.copyfile(archive, live)
            break
        except OSError as e:
            errors.append("%s: %s" % (type(e).__name__, e))
            time.sleep(0.25)
    else:
        return {"ok": False, "errors": errors[-3:], "archive": archive, "live": live}
    archive_md5 = md5_file(archive)
    live_md5 = md5_file(live)
    expected = state.get("prod_md5_expected") or archive_md5
    game_b_after = md5_file(ORACLE_GAME_B_DLL) if os.path.isfile(ORACLE_GAME_B_DLL) else None
    game_b_before = state.get("game_b_before_md5")
    ok = (archive_md5 == live_md5 == expected)
    rec = {
        "ok": ok, "archive": archive, "live": live,
        "archive_md5": archive_md5, "live_md5": live_md5, "expected_prod_md5": expected,
        "three_way_md5": {"prod_archive": archive_md5, "game_mods_live": live_md5, "game_b_readonly": game_b_after},
        "three_way_equal": bool(archive_md5 == live_md5 == game_b_after),
        "game_b_before_md5": game_b_before, "game_b_after_md5": game_b_after,
        "game_b_untouched": (game_b_before == game_b_after),
        "original_live_before_md5": state.get("live_before_md5"),
        "original_live_backup": backup_path,
        "attempt_errors": errors[-5:],
    }
    return rec


# ------------------------------------------------------------------ replica PlayerPrefs 注册表备份/还原（会话449）
def reg_exe_path():
    """64 位注册表工具：优先 %SystemRoot%\\System32\\reg.exe（64 位 Python 下不被 WOW64 重定向）。"""
    root = os.environ.get("SystemRoot") or os.environ.get("WINDIR") or r"C:\Windows"
    cand = os.path.join(root, "System32", "reg.exe")
    return cand if os.path.isfile(cand) else "reg.exe"


def _registry_type_name(typ):
    return REG_VALUE_TYPE_NAMES.get(int(typ), "REG_TYPE_%s" % typ)


def _registry_value_canonical(data, typ):
    """把 winreg.EnumValue 的 (data, type) 归一成可 JSON 化、可逐字节比较的规范形。"""
    if isinstance(data, (bytes, bytearray, memoryview)):
        b = bytes(data)
        return {"encoding": "hex", "hex": b.hex(), "size": len(b)}
    if isinstance(data, (list, tuple)):
        return {"encoding": "multi_sz", "items": [str(x) for x in data]}
    if isinstance(data, bool):
        return {"encoding": "bool", "value": data}
    if isinstance(data, int):
        enc = "dword" if int(typ) in (4, 5) else ("qword" if int(typ) == 11 else "int")
        return {"encoding": enc, "value": data}
    if isinstance(data, str):
        return {"encoding": "sz" if int(typ) in (1, 2, 6) else "str", "value": data}
    if data is None:
        return {"encoding": "none", "value": None}
    return {"encoding": "repr", "value": repr(data)}


def _registry_value_record(name, data, typ):
    core = {"name": name, "type": int(typ), "type_name": _registry_type_name(typ), "data": _registry_value_canonical(data, typ)}
    digest_src = json.dumps(core, ensure_ascii=True, sort_keys=True, separators=(",", ":"))
    core["data_md5"] = hashlib.md5(digest_src.encode("ascii")).hexdigest()
    return core


def _read_registry_node(key_handle):
    """递归读一个已打开键（64 位视图）下的全部值/子键；值按 name 排序，确定性输出。"""
    n_sub, n_val, _ = winreg.QueryInfoKey(key_handle)
    vals = []
    for i in range(n_val):
        name, data, typ = winreg.EnumValue(key_handle, i)
        vals.append(_registry_value_record(name, data, typ))
    vals.sort(key=lambda r: r["name"])
    subs = {}
    for i in range(n_sub):
        sub = winreg.EnumKey(key_handle, i)
        with winreg.OpenKey(key_handle, sub, 0, winreg.KEY_READ | winreg.KEY_WOW64_64KEY) as ck:
            subs[sub] = _read_registry_node(ck)
    return {"exists": True, "values": vals, "subkeys": subs}


def read_registry_snapshot(subkey=REG_PLAYERPREFS_SUBKEY):
    """只读快照（winreg 64 位视图）。键不存在返回 exists=false（不创建键）。读权限失败等 OSError 上抛。"""
    if winreg is None:
        raise RuntimeError("winreg 不可用（仅 Windows 支持）")
    try:
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, subkey, 0, winreg.KEY_READ | winreg.KEY_WOW64_64KEY) as k:
            return _read_registry_node(k)
    except FileNotFoundError:
        return {"exists": False, "values": [], "subkeys": {}}


def _count_registry_subkeys(node):
    subs = node.get("subkeys") or {}
    return sum(1 + _count_registry_subkeys(v) for v in subs.values())


def registry_tree_facts(snapshot):
    """值集合/类型/数据的确定性摘要：value_names/value_count/digest_md5/digest_sha256/types/subkey_count。"""
    lines = []
    names = []
    types = {}

    def walk(node, prefix):
        for v in node.get("values") or []:
            core = {"path": prefix, "name": v.get("name"), "type": int(v.get("type")), "data": v.get("data")}
            lines.append(json.dumps(core, ensure_ascii=True, sort_keys=True, separators=(",", ":")))
            nm = v.get("name") or ""
            if nm:
                names.append((prefix + "\\" + nm) if prefix else nm)
            else:
                names.append((prefix + "\\(Default)") if prefix else "(Default)")
            tn = v.get("type_name") or _registry_type_name(int(v.get("type")))
            types[tn] = types.get(tn, 0) + 1
        for sub in sorted(node.get("subkeys") or {}):
            walk(node["subkeys"][sub], (prefix + "\\" + sub) if prefix else sub)

    if snapshot.get("exists"):
        walk(snapshot, "")
    lines.sort()
    blob = "\n".join(lines).encode("ascii")
    return {"value_count": len(lines), "value_names": sorted(names), "types": {k: types[k] for k in sorted(types)},
            "subkey_count": _count_registry_subkeys(snapshot) if snapshot.get("exists") else 0,
            "digest_md5": hashlib.md5(blob).hexdigest(), "digest_sha256": hashlib.sha256(blob).hexdigest()}


def compare_registry_snapshots(expected, actual):
    """逐值比较 expected/actual（exists、值集合、类型、数据、子键递归）。返回 {equal, differences, difference_count}。"""
    diffs = []

    def cmp(exp, act, prefix):
        where = prefix or "$root"
        ee, ae = bool(exp.get("exists")), bool(act.get("exists"))
        if ee != ae:
            diffs.append("%s: exists expected=%s actual=%s" % (where, ee, ae))
            return
        if not ee:
            return
        em = {v["name"]: v for v in (exp.get("values") or [])}
        am = {v["name"]: v for v in (act.get("values") or [])}
        for nm in sorted(set(em) - set(am)):
            diffs.append("%s: value missing after restore: %r" % (where, nm))
        for nm in sorted(set(am) - set(em)):
            diffs.append("%s: unexpected value after restore: %r" % (where, nm))
        for nm in sorted(set(em) & set(am)):
            ev, av = em[nm], am[nm]
            if int(ev.get("type")) != int(av.get("type")):
                diffs.append("%s: value %r type expected=%s(%s) actual=%s(%s)" % (
                    where, nm, ev.get("type"), _registry_type_name(ev.get("type")), av.get("type"), _registry_type_name(av.get("type"))))
            elif ev.get("data") != av.get("data"):
                diffs.append("%s: value %r data differs (expected md5=%s actual md5=%s)" % (where, nm, ev.get("data_md5"), av.get("data_md5")))
        es, as_ = exp.get("subkeys") or {}, act.get("subkeys") or {}
        for sub in sorted(set(es) - set(as_)):
            diffs.append("%s: subkey missing after restore: %r" % (where, sub))
        for sub in sorted(set(as_) - set(es)):
            diffs.append("%s: unexpected subkey after restore: %r" % (where, sub))
        for sub in sorted(set(es) & set(as_)):
            cmp(es[sub], as_[sub], (prefix + "\\" + sub) if prefix else sub)

    cmp(expected, actual, "")
    return {"equal": not diffs, "differences": diffs[:100], "difference_count": len(diffs)}


def _delete_registry_children(key_handle):
    while True:
        try:
            child = winreg.EnumKey(key_handle, 0)
        except OSError:
            break
        try:
            ck = winreg.OpenKey(key_handle, child, 0, winreg.KEY_READ | winreg.KEY_WRITE | winreg.KEY_WOW64_64KEY)
        except FileNotFoundError:
            continue
        try:
            _delete_registry_children(ck)
        finally:
            ck.Close()
        winreg.DeleteKey(key_handle, child)


def delete_registry_key_tree(subkey=REG_PLAYERPREFS_SUBKEY):
    """递归删除 HKCU\\<subkey>（64 位视图）。键不存在返回 existed=false（不视为失败）。只允许 QJHWarpforge 前缀。"""
    if winreg is None:
        raise RuntimeError("winreg 不可用（仅 Windows 支持）")
    if not isinstance(subkey, str) or not subkey.startswith(REG_ALLOWED_SUBKEY_PREFIX) or ".." in subkey:
        raise ValueError("拒绝删除白名单前缀之外的注册表键: %r" % (subkey,))
    try:
        k = winreg.OpenKey(winreg.HKEY_CURRENT_USER, subkey, 0, winreg.KEY_READ | winreg.KEY_WRITE | winreg.KEY_WOW64_64KEY)
    except FileNotFoundError:
        return {"existed": False, "deleted": False}
    try:
        _delete_registry_children(k)
    finally:
        k.Close()
    deleter = getattr(winreg, "DeleteKeyEx", None)
    if deleter is not None:
        deleter(winreg.HKEY_CURRENT_USER, subkey, winreg.KEY_WOW64_64KEY, 0)
    else:  # pragma: no cover
        winreg.DeleteKey(winreg.HKEY_CURRENT_USER, subkey)
    return {"existed": True, "deleted": True}


def registry_backup_paths(run_dir):
    bdir = os.path.join(os.path.abspath(run_dir), "backup")
    return {"backup_dir": bdir, "reg": os.path.join(bdir, "playerprefs_before.reg"),
            "snapshot": os.path.join(bdir, "playerprefs_before.json")}


def _reg_file_header_ok(raw):
    try:
        if raw[:2] == b"\xff\xfe" or raw[:2] == b"\xfe\xff":
            txt = raw.decode("utf-16", errors="replace")
        elif raw[:3] == b"\xef\xbb\xbf":
            txt = raw.decode("utf-8-sig", errors="replace")
        else:
            txt = raw.decode("utf-16-le", errors="replace")
    except Exception:
        return False
    head = txt.lstrip("\ufeff \t\r\n")
    return head.startswith("Windows Registry Editor Version 5.00") or head.startswith("REGEDIT4")


def backup_registry_key(run_dir, subkey=REG_PLAYERPREFS_SUBKEY):
    """启动 Player 前备份：存在→reg.exe export 整键到 <run>/backup/playerprefs_before.reg + 只读 snapshot json；
    不存在→existed=false，只写 snapshot json(exists=false)，不建键、不调用 export。失败返回 backup_ok=false（调用方必须拒绝启动）。"""
    paths = registry_backup_paths(run_dir)
    display_key = REG_PLAYERPREFS_HIVE_NAME + "\\" + subkey
    rec = {"enabled": True, "key": display_key, "hive": REG_PLAYERPREFS_HIVE_NAME, "subkey": subkey, "view": REG_VIEW_LABEL,
           "reg_exe": None, "backup_dir": paths["backup_dir"], "planned_backup_file": paths["reg"],
           "planned_snapshot_file": paths["snapshot"], "backup_file": None, "snapshot_file": None, "snapshot_sha256": None,
           "existed": None, "export_ok": None, "export_skipped": None, "export_skip_reason": None, "export_rc": None,
           "export_output": None, "backup_ok": False, "sha256": None, "bytes": None, "value_count": None,
           "value_names": [], "types": {}, "subkey_count": None, "values_md5": None, "values_sha256": None,
           "started_utc": utc_now(), "done_utc": None, "error": None}
    if winreg is None:
        rec["error"] = "winreg 不可用（仅 Windows 支持）"
        rec["done_utc"] = utc_now()
        return rec
    try:
        os.makedirs(paths["backup_dir"], exist_ok=True)
        snap = read_registry_snapshot(subkey)
    except Exception as e:
        rec["error"] = "读取注册表快照失败: %s: %s" % (type(e).__name__, e)
        rec["done_utc"] = utc_now()
        return rec
    facts = registry_tree_facts(snap)
    rec["existed"] = bool(snap["exists"])
    rec.update({"value_count": facts["value_count"], "value_names": facts["value_names"], "types": facts["types"],
                "subkey_count": facts["subkey_count"], "values_md5": facts["digest_md5"], "values_sha256": facts["digest_sha256"]})
    doc = {"schema": REG_BACKUP_SCHEMA, "key": display_key, "hive": REG_PLAYERPREFS_HIVE_NAME, "subkey": subkey,
           "registry_view": REG_VIEW_LABEL, "captured_utc": rec["started_utc"], "exists": bool(snap["exists"]),
           "value_count": facts["value_count"], "value_names": facts["value_names"], "types": facts["types"],
           "subkey_count": facts["subkey_count"], "digest_md5": facts["digest_md5"], "digest_sha256": facts["digest_sha256"],
           "values": snap["values"], "subkeys": snap["subkeys"]}
    try:
        atomic_write_json(paths["snapshot"], doc)
        rec["snapshot_file"] = paths["snapshot"]
        rec["snapshot_sha256"] = sha256_file(paths["snapshot"])
    except Exception as e:
        rec["error"] = "写 playerprefs_before.json 失败: %s: %s" % (type(e).__name__, e)
        rec["done_utc"] = utc_now()
        return rec
    if not snap["exists"]:
        rec.update({"export_ok": None, "export_skipped": True,
                    "export_skip_reason": "key absent: recorded existed=false in snapshot json; no key created, no .reg exported",
                    "backup_ok": True, "backup_file": None, "bytes": 0, "done_utc": utc_now()})
        return rec
    reg_exe = reg_exe_path()
    rec["reg_exe"] = reg_exe
    argv = [reg_exe, "export", display_key, paths["reg"], "/y"]
    try:
        rc, out = run_capture(argv, timeout=30.0)
    except Exception as e:
        rc, out = -1, "%s: %s" % (type(e).__name__, e)
    rec["export_rc"] = rc
    rec["export_output"] = (out or "").strip()[:500]
    if rc != 0:
        rec["export_ok"] = False
        rec["error"] = "reg.exe export rc=%s: %s" % (rc, (out or "").strip()[:300])
        rec["done_utc"] = utc_now()
        return rec
    if not os.path.isfile(paths["reg"]) or os.path.getsize(paths["reg"]) <= 0:
        rec["export_ok"] = False
        rec["error"] = "reg.exe export rc=0 但备份文件不存在或为空: %s" % paths["reg"]
        rec["done_utc"] = utc_now()
        return rec
    try:
        with open(paths["reg"], "rb") as f:
            raw_head = f.read(4096)
    except OSError as e:
        rec["export_ok"] = False
        rec["error"] = "读取导出文件失败: %s" % e
        rec["done_utc"] = utc_now()
        return rec
    if not _reg_file_header_ok(raw_head):
        rec["export_ok"] = False
        rec["error"] = "导出文件头不是 Windows Registry Editor 5.00/REGEDIT4: %s" % paths["reg"]
        rec["done_utc"] = utc_now()
        return rec
    rec.update({"export_ok": True, "export_skipped": False, "backup_file": paths["reg"],
                "sha256": sha256_file(paths["reg"]), "bytes": os.path.getsize(paths["reg"]),
                "backup_ok": True, "done_utc": utc_now()})
    return rec


def backup_replica_registry(run_dir):
    return backup_registry_key(run_dir, REG_PLAYERPREFS_SUBKEY)


def restore_registry_key(run_dir, rb, retries=REG_RESTORE_RETRIES):
    """还原到运行前原样并回读校验（幂等；失败重试 retries 次）。
    existed=true：校验 .reg 完整性 → 递归删整键 → reg import → 回读比较 exists/值集合/类型/数据/子键/摘要。
    existed=false：递归删整键 → 回读确认不存在。返回 restore 记录（ok/verified/method/attempts/...）。"""
    t0 = time.monotonic()
    rec = {"attempted": True, "ok": False, "verified": False, "method": None, "existed": bool(rb.get("existed")),
           "error": None, "started_utc": utc_now(), "done_utc": None, "elapsed_ms": None, "retries_max": int(retries),
           "attempt": None, "retries_used": None, "after_exists": None, "after_value_count": None,
           "after_values_md5": None, "matches_backup": None, "backup_sha256_checked": False, "snapshot_digest_checked": False,
           "attempts": [], "differences": []}
    subkey = rb.get("subkey") or REG_PLAYERPREFS_SUBKEY
    if winreg is None:
        rec["error"] = "winreg 不可用（仅 Windows 支持）"
        rec["done_utc"] = utc_now()
        return rec
    if not isinstance(subkey, str) or not subkey.startswith(REG_ALLOWED_SUBKEY_PREFIX) or ".." in subkey:
        rec["error"] = "拒绝操作白名单前缀之外的注册表键: %r" % (subkey,)
        rec["done_utc"] = utc_now()
        return rec
    snap_path = rb.get("snapshot_file") or registry_backup_paths(run_dir)["snapshot"]
    try:
        with open(snap_path, "r", encoding="utf-8") as f:
            doc = json.load(f)
        expected = {"exists": bool(doc["exists"]), "values": doc.get("values") or [], "subkeys": doc.get("subkeys") or {}}
    except Exception as e:
        rec["error"] = "读取备份快照失败（不碰当前注册表）: %s: %s" % (type(e).__name__, e)
        rec["done_utc"] = utc_now()
        return rec
    if bool(doc.get("exists")) != bool(rb.get("existed")):
        rec["error"] = "快照 exists=%r 与登记 existed=%r 不一致（不碰当前注册表）" % (doc.get("exists"), rb.get("existed"))
        rec["done_utc"] = utc_now()
        return rec
    efacts = registry_tree_facts(expected)
    if rb.get("values_md5") and efacts["digest_md5"] != rb["values_md5"]:
        rec["error"] = "备份快照摘要与登记不一致（不碰当前注册表）: snapshot=%s meta=%s" % (efacts["digest_md5"], rb.get("values_md5"))
        rec["done_utc"] = utc_now()
        return rec
    if doc.get("digest_md5") and doc["digest_md5"] != efacts["digest_md5"]:
        rec["error"] = "备份快照内部 digest_md5 不一致（不碰当前注册表）"
        rec["done_utc"] = utc_now()
        return rec
    rec["snapshot_digest_checked"] = True
    backup_reg = rb.get("backup_file") or registry_backup_paths(run_dir)["reg"]
    if expected["exists"]:
        if not rb.get("backup_file") or not os.path.isfile(backup_reg):
            rec["error"] = "备份 .reg 不存在（不删当前键）: %s" % backup_reg
            rec["done_utc"] = utc_now()
            return rec
        sha_now = sha256_file(backup_reg)
        if not rb.get("sha256") or sha_now != rb["sha256"]:
            rec["error"] = "备份 .reg sha256 校验失败（不删当前键）: expected=%s actual=%s" % (rb.get("sha256"), sha_now)
            rec["done_utc"] = utc_now()
            return rec
        try:
            with open(backup_reg, "rb") as f:
                if not _reg_file_header_ok(f.read(4096)):
                    rec["error"] = "备份 .reg 文件头无效（不删当前键）: %s" % backup_reg
                    rec["done_utc"] = utc_now()
                    return rec
        except OSError as e:
            rec["error"] = "读取备份 .reg 失败（不删当前键）: %s" % e
            rec["done_utc"] = utc_now()
            return rec
        rec["backup_sha256_checked"] = True
    last_err = None
    for attempt in range(1, max(1, int(retries)) + 1):
        att = {"n": attempt, "started_utc": utc_now()}
        try:
            if expected["exists"]:
                att["delete"] = delete_registry_key_tree(subkey)
                rc, out = run_capture([rb.get("reg_exe") or reg_exe_path(), "import", backup_reg], timeout=45.0)
                att["import_rc"] = rc
                att["import_output"] = (out or "").strip()[:400]
                if rc != 0:
                    att["error"] = "reg.exe import rc=%s: %s" % (rc, (out or "").strip()[:300])
                else:
                    after = read_registry_snapshot(subkey)
                    afacts = registry_tree_facts(after)
                    cmp = compare_registry_snapshots(expected, after)
                    att.update({"after_exists": after["exists"], "after_value_count": afacts["value_count"],
                                "after_values_md5": afacts["digest_md5"], "matches_backup": cmp["equal"],
                                "differences": cmp["differences"][:10]})
                    if cmp["equal"] and afacts["digest_md5"] == efacts["digest_md5"]:
                        att["ok"] = True
                        rec.update({"ok": True, "verified": True, "method": "delete_key_tree+reg_import", "attempt": attempt,
                                    "retries_used": attempt, "after_exists": after["exists"], "after_value_count": afacts["value_count"],
                                    "after_values_md5": afacts["digest_md5"], "matches_backup": True, "differences": []})
                        rec["attempts"].append(att)
                        rec["done_utc"] = utc_now()
                        rec["elapsed_ms"] = round((time.monotonic() - t0) * 1000.0, 1)
                        return rec
                    att["error"] = "回读校验不一致: %s" % ("; ".join(cmp["differences"][:5]) or "digest mismatch")
                    rec["differences"] = cmp["differences"][:20]
            else:
                att["delete"] = delete_registry_key_tree(subkey)
                after = read_registry_snapshot(subkey)
                afacts = registry_tree_facts(after)
                att.update({"after_exists": after["exists"], "after_value_count": afacts["value_count"],
                            "after_values_md5": afacts["digest_md5"], "matches_backup": not after["exists"]})
                if not after["exists"]:
                    att["ok"] = True
                    rec.update({"ok": True, "verified": True, "method": "delete_key_tree", "attempt": attempt,
                                "retries_used": attempt, "after_exists": False, "after_value_count": 0,
                                "after_values_md5": afacts["digest_md5"], "matches_backup": True})
                    rec["attempts"].append(att)
                    rec["done_utc"] = utc_now()
                    rec["elapsed_ms"] = round((time.monotonic() - t0) * 1000.0, 1)
                    return rec
                att["error"] = "还原后键仍存在（或无法确认已删除）"
        except Exception as e:
            att["error"] = "%s: %s" % (type(e).__name__, e)
        att["ok"] = False
        last_err = att.get("error")
        rec["attempts"].append(att)
        if attempt < int(retries):
            time.sleep(0.15 * attempt)
    rec["error"] = last_err or "还原/校验失败"
    rec["retries_used"] = len(rec["attempts"])
    rec["done_utc"] = utc_now()
    rec["elapsed_ms"] = round((time.monotonic() - t0) * 1000.0, 1)
    return rec


def restore_replica_registry(run_dir, rb):
    return restore_registry_key(run_dir, rb, retries=REG_RESTORE_RETRIES)


def format_registry_backup_summary(rb):
    if not rb.get("enabled"):
        return "[wf_runtime_run] WARNING replica PlayerPrefs registry protect DISABLED by --no-registry-restore (debug only); key=%s untouched by runner" % rb.get("key")
    if not rb.get("backup_ok"):
        return "[wf_runtime_run] replica PlayerPrefs registry backup FAILED: key=%s error=%s" % (rb.get("key"), rb.get("error"))
    if rb.get("existed"):
        return "[wf_runtime_run] replica PlayerPrefs registry backup: key=%s existed=True values=%s types=%s backup=%s bytes=%s sha256=%s" % (
            rb.get("key"), rb.get("value_count"), rb.get("types"), rb.get("backup_file"), rb.get("bytes"), rb.get("sha256"))
    return "[wf_runtime_run] replica PlayerPrefs registry backup: key=%s existed=False values=0 export_skipped=True snapshot=%s values_md5=%s" % (
        rb.get("key"), rb.get("snapshot_file"), rb.get("values_md5"))


def format_registry_restore_summary(rb):
    rr = rb.get("restore") or {}
    if not rr.get("attempted"):
        return "[wf_runtime_run] replica PlayerPrefs registry restore: not attempted (%s)" % (rr.get("reason") or "n/a")
    return "[wf_runtime_run] replica PlayerPrefs registry restore: ok=%s verified=%s existed=%s method=%s after_exists=%s values=%s values_md5=%s attempts=%s error=%s" % (
        rr.get("ok"), rr.get("verified"), rb.get("existed"), rr.get("method"), rr.get("after_exists"),
        rr.get("after_value_count"), rr.get("after_values_md5"), rr.get("retries_used"), rr.get("error"))


# ------------------------------------------------------------------ 单 side 执行
def run_side(cfg, side, scenario_raw, base):
    run_dir = reserve_run_dir(cfg.out_root, base, side)
    scenario_res = resolved_scenario(scenario_raw, side)
    t_start = time.monotonic()
    meta = {
        "tool": "wf_runtime_run.py", "schema": SCHEMA, "side": side, "status": "running", "ok": False,
        "scenario": {"id": scenario_raw["id"], "version": scenario_raw["version"], "domain": scenario_raw["domain"],
                     "description": scenario_raw.get("description", "")},
        "scenario_path": os.path.abspath(cfg.scenario), "scenario_sha256": sha256_file(cfg.scenario),
        "run_dir": os.path.abspath(run_dir), "started_utc": utc_now(), "ended_utc": None,
        "elapsed_sec": None, "environment_tags": [], "commands": {}, "cleanup": {}, "error": None,
        "ready_sec_requested": cfg.ready_sec, "trace_schema_expected": RUNTIME_SCHEMA,
        "inputs_file": "inputs.jsonl", "control_file": "control.jsonl",
    }
    runner = Runner(cfg, side, scenario_res, run_dir, meta)
    runner.scenario_raw_original = scenario_raw
    pending = None
    state = {}
    backup_path = None
    try:
        open(os.path.join(run_dir, "control.jsonl"), "w", encoding="utf-8").close()
        if side == "oracle":
            pre = preflight_oracle(cfg)
            state.update(pre)
            meta["preflight"] = pre
            meta["environment_tags"] = ["offline_mod", "fake_server"]
            meta["dll"] = {
                "live_path": ORACLE_LIVE_DLL, "probe_archive": cfg.probe_dll, "prod_archive": cfg.prod_dll,
                "prod_md5_expected": pre["prod_md5_expected"], "probe_md5_expected": pre["probe_md5_expected"],
                "live_md5_before": pre["live_before_md5"], "game_b_md5_before": pre["game_b_before_md5"],
                "game_b_path_readonly": ORACLE_GAME_B_DLL,
            }
            os.makedirs(os.path.join(run_dir, "backup"), exist_ok=True)
            backup_path = os.path.join(run_dir, "backup", "WfOfflineProbe.live_before.dll")
            if os.path.isfile(ORACLE_LIVE_DLL):
                shutil.copyfile(ORACLE_LIVE_DLL, backup_path)
                if md5_file(backup_path) != pre["live_before_md5"]:
                    raise RuntimeFailure("原版现有 DLL 备份 md5 不一致，拒绝替换")
                backup_path = backup_path.replace("\\", "/")
            else:
                backup_path = None
            state["dll_touched"] = True
            shutil.copyfile(cfg.probe_dll, ORACLE_LIVE_DLL)
            installed = md5_file(ORACLE_LIVE_DLL)
            meta["dll"]["installed_md5"] = installed
            if installed != pre["probe_md5_expected"]:
                raise RuntimeFailure("诊断 DLL 拷贝后 md5 不符：期望 %s 实得 %s" % (pre["probe_md5_expected"], installed))
            meta["dll"]["swap_verified"] = True
            runner.update_meta()
            runner.start_server()
            runner.launch_oracle()
            runner.wait_oracle_ready()
            runner.wait_window()
            runner.warmup()
        else:
            meta["environment_tags"] = ["replica_player"] + (["scenario_env_override"] if scenario_env_overrides(scenario_res) else [])
            meta["preflight"] = preflight_replica(cfg)
            meta["exe"] = cfg.replica_exe
            meta["exe_md5"] = md5_file(cfg.replica_exe) if os.path.isfile(cfg.replica_exe) else None
            # ---- 会话449：PlayerPrefs 注册表保护。preflight 之后、launch 之前备份；失败即 fatal，不启动 Player。
            reg_disabled = bool(getattr(cfg, "no_registry_restore", False))
            rb = {"enabled": not reg_disabled, "key": REG_PLAYERPREFS_KEY, "subkey": REG_PLAYERPREFS_SUBKEY,
                  "hive": REG_PLAYERPREFS_HIVE_NAME, "view": REG_VIEW_LABEL, "enabled_for_side": "replica",
                  "oracle_touched": False, "backup_before_launch": True}
            if reg_disabled:
                rb.update({"disabled_by": "--no-registry-restore", "existed": None, "backup_ok": None, "export_ok": None,
                           "backup_file": None, "snapshot_file": None, "sha256": None, "value_count": None, "value_names": [],
                           "error": None, "restore": {"attempted": False, "ok": None, "verified": None, "reason": "disabled_by_--no-registry-restore", "error": None}})
                meta["registry_backup"] = rb
                print(format_registry_backup_summary(rb), file=sys.stderr)
            else:
                try:
                    rb2 = backup_replica_registry(run_dir)
                except BaseException as e:
                    rb2 = {"backup_ok": False, "error": "%s: %s" % (type(e).__name__, e)}
                rb.update(rb2)
                rb["enabled"] = True
                rb["enabled_for_side"] = "replica"
                rb["oracle_touched"] = False
                rb["backup_before_launch"] = True
                meta["registry_backup"] = rb
                if not rb.get("backup_ok"):
                    print(format_registry_backup_summary(rb), file=sys.stderr)
                    raise RuntimeFailure("replica PlayerPrefs 注册表备份失败，拒绝启动 Player：%s（key=%s; run_dir=%s）" % (
                        rb.get("error"), REG_PLAYERPREFS_KEY, os.path.abspath(run_dir)))
                state["registry_backup_ok"] = True
                print(format_registry_backup_summary(rb), file=sys.stderr)
            runner.update_meta()
            runner.launch_replica()
            runner.wait_window()
            runner.warmup()
        runner.execute_steps(scenario_res["steps"])
        meta["ok"] = True
    except BaseException as e:
        pending = e
        meta["error"] = {"type": type(e).__name__, "message": str(e)[:2000],
                         "traceback": traceback.format_exc()[-6000:]}
    finally:
        cleanup = runner.cleanup()
        meta["cleanup"] = cleanup
        if side == "replica":
            # ---- 会话449：先杀完 Player 进程树，再把 PlayerPrefs 注册表还原到运行前原样并回读校验；失败不静默。
            rb = meta.get("registry_backup")
            if isinstance(rb, dict):
                if not rb.get("enabled"):
                    rb["restore"] = {"attempted": False, "ok": None, "verified": None, "method": None,
                                     "reason": "disabled_by_--no-registry-restore", "error": None}
                elif state.get("registry_backup_ok"):
                    try:
                        reg_restore = restore_replica_registry(run_dir, rb)
                    except BaseException as e:
                        reg_restore = {"attempted": True, "ok": False, "verified": False, "method": None,
                                       "error": "%s: %s" % (type(e).__name__, e), "attempts": []}
                    rb["restore"] = reg_restore
                    if reg_restore.get("ok"):
                        print(format_registry_restore_summary(rb), file=sys.stderr)
                    else:
                        msg = "PlayerPrefs registry restore/verify failed: %s" % (reg_restore.get("error") or "unknown")
                        cleanup["errors"].append(msg)
                        print("[wf_runtime_run] WARNING " + msg + " (backup=%s)" % rb.get("backup_file"), file=sys.stderr)
                else:
                    rb["restore"] = {"attempted": False, "ok": None, "verified": None, "method": None,
                                     "reason": "backup_failed_or_player_not_launched", "error": None}
                meta["registry_backup"] = rb
        if side == "oracle" and state.get("dll_touched"):
            try:
                rec = restore_production_dll(cfg, state, run_dir, backup_path)
            except BaseException as e:
                rec = {"ok": False, "errors": ["%s: %s" % (type(e).__name__, e)]}
            meta["dll_restore"] = rec
            if not rec.get("ok"):
                cleanup["errors"].append("production DLL restore/verify failed: %s" % rec)
            # game_b 必须自始至终没被本工具碰过（只读 md5 前后相等）
            if state.get("game_b_before_md5") is not None and not rec.get("game_b_untouched", True):
                cleanup["errors"].append("game_b DLL md5 changed unexpectedly (runner never writes it)")
        meta["ended_utc"] = utc_now()
        meta["elapsed_sec"] = round(time.monotonic() - t_start, 3)
        meta["ok"] = bool(meta.get("ok")) and not cleanup["errors"] and pending is None
        meta["status"] = "ok" if meta["ok"] else "error"
        try:
            runner.update_meta()
        except Exception as e:
            meta["meta_write_error"] = "%s: %s" % (type(e).__name__, e)
    if pending is not None:
        raise pending
    if cleanup["errors"]:
        raise RuntimeFailure("运行收尾失败: %s" % cleanup["errors"])
    return run_dir, meta


# ------------------------------------------------------------------ CLI
def build_arg_parser():
    ap = argparse.ArgumentParser(
        description="wf-runtime-trace/1 运行时探针剧本运行器（oracle 安全包装 / replica Player / both；--dry-run 不执行）",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="示例：\n  python -I -X utf8 wf_runtime_run.py --side replica --scenario x.json --out-root out --run-name s001\n"
               "  python -I -X utf8 wf_runtime_run.py --side both --scenario x.json --out-root out --probe-dll <oracle.dll> --dry-run")
    ap.add_argument("--side", required=True, choices=("replica", "oracle", "both"))
    ap.add_argument("--scenario", required=True, help="场景 JSON 路径")
    ap.add_argument("--out-root", required=True, help="run 根目录；每次新建 <base>_<side>_runN")
    ap.add_argument("--run-name", default=None, help="本次 session 名（默认 UTC 时间戳 yyyymmdd_HHMMSS）")
    ap.add_argument("--probe-dll", default=None, help="oracle 用诊断 DLL（RuntimeOracle/ShellRuntime 归档）；默认自动找归档，找不到必须显式给")
    ap.add_argument("--prod-dll", default=PROD_DLL_DEFAULT, help="生产 DLL 归档（finally 从这里写回 game/Mods，默认 %s）" % PROD_DLL_DEFAULT)
    ap.add_argument("--exe", default=None, help="单侧运行时覆盖 exe；--side both 请改用 --oracle-exe/--replica-exe")
    ap.add_argument("--oracle-exe", default=None)
    ap.add_argument("--replica-exe", default=None)
    ap.add_argument("--hwnd", default=None, help="显式锁定游戏窗 hwnd（可用 0x...）；平时自动排除 MelonLoader 控制台")
    ap.add_argument("--dry-run", action="store_true", help="只校验场景并打印计划 JSON；不探测/启动/写任何文件（也不读写注册表）")
    ap.add_argument("--no-registry-restore", action="store_true",
                    help="仅调试用：关闭 replica 的 PlayerPrefs 注册表自动备份/还原（默认开启保护：启动前导出 HKCU\\Software\\QJHWarpforge\\WarpforgeReplica，finally 清理进程后还原并校验）。关闭后运行期间对真实 PlayerPrefs 的改动会保留；oracle 本就不碰注册表；dry-run 不读写注册表")
    ap.add_argument("--ready-sec", type=float, default=22.0, help="窗口出现后的稳定等待秒数（默认 22）")
    ap.add_argument("--window-timeout-sec", type=float, default=90.0, help="等窗口/等原版就绪的超时（默认 90）")
    ap.add_argument("--server-ready-sec", type=float, default=20.0, help="等假服务端 8765 就绪超时（默认 20）")
    ap.add_argument("--oracle-ready", choices=("any", "log", "ping"), default="any",
                    help="原版就绪判据：log=[WFP][SHELL-RUNTIME]、ping=wf_agent ping、any=任一（默认 any）")
    ap.add_argument("--oracle-ready-regex", default=ORACLE_READY_REGEX, help="Latest.log 就绪正则（默认匹配 [WFP][SHELL-RUNTIME]）")
    ap.add_argument("--oracle-log", default=ORACLE_LATEST_LOG, help="原版 MelonLoader Latest.log 路径")
    ap.add_argument("--oracle-game-dir", default=ORACLE_GAME_DIR, help="原版游戏 cwd（默认 E:/warpforge/game）")
    return ap


def main(argv=None):
    ap = build_arg_parser()
    args = ap.parse_args(argv)
    if args.exe and args.side == "both":
        ap.error("--exe 只适用于单侧；--side both 请用 --oracle-exe/--replica-exe")
    if args.ready_sec < 0 or args.window_timeout_sec <= 0 or args.server_ready_sec <= 0:
        ap.error("--ready-sec 必须 >=0；超时必须 >0")
    try:
        hwnd = None
        if args.hwnd:
            try:
                hwnd = int(str(args.hwnd), 0)
            except ValueError:
                raise ScenarioError("--hwnd 不是整数/0x 十六进制: %r" % args.hwnd)
        with open(args.scenario, "r", encoding="utf-8") as f:
            try:
                scenario_raw = json.load(f)
            except json.JSONDecodeError as e:
                raise ScenarioError("场景 JSON 解析失败 %s: %s" % (args.scenario, e))
        validate_scenario(scenario_raw)
        if not args.dry_run and scenario_raw.get("calibrated") is False:
            raise ScenarioError("场景 calibrated=false：坐标仍是未校准模板，仅允许 --dry-run；按真实 1600x900 客户区校准后把 calibrated 改为 true 或删掉该字段")
        probe = args.probe_dll or discover_probe_dll()
        if probe:
            probe = probe.replace("\\", "/")
        elif args.dry_run or args.side == "replica":
            probe = None
        else:
            raise ScenarioError("找不到 RuntimeOracle/ShellRuntime 归档 DLL；请用 --probe-dll 指定（搜索目录 %s）" % ARCHIVE_DIR)
        oracle_exe = args.oracle_exe or (args.exe if args.side == "oracle" else None) or ORACLE_EXE_DEFAULT
        replica_exe = args.replica_exe or (args.exe if args.side == "replica" else None) or REPLICA_EXE_DEFAULT
        cfg = argparse.Namespace(
            side=args.side, scenario=args.scenario, out_root=os.path.abspath(args.out_root),
            run_name=args.run_name, probe_dll=probe, prod_dll=os.path.abspath(args.prod_dll),
            oracle_exe=oracle_exe, replica_exe=replica_exe, hwnd=hwnd,
            ready_sec=args.ready_sec, window_timeout_sec=args.window_timeout_sec,
            server_ready_sec=args.server_ready_sec, oracle_ready=args.oracle_ready,
            oracle_ready_regex=args.oracle_ready_regex, oracle_log=args.oracle_log,
            oracle_game_dir=args.oracle_game_dir, dry_run=args.dry_run,
            no_registry_restore=bool(args.no_registry_restore),
        )
        base = safe_run_name(args.run_name) if args.run_name else _dt.datetime.now().strftime("%Y%m%d_%H%M%S")
        cfg.session_base = base
        if args.dry_run:
            plan = make_dry_plan(cfg, scenario_raw, base)
            plan["notes"] = ["dry-run: 未做进程/端口预检、未改 DLL、未启动服务端/游戏、未写任何文件、未读写注册表（仅按规划列出 registry 字段）",
                             "首次实跑前需按真实坐标校准场景（客户区 1600x900，本计划不换算屏幕坐标）",
                             "replica run 默认：preflight 后、launch 前备份 HKCU\\Software\\QJHWarpforge\\WarpforgeReplica 到 <run>/backup/playerprefs_before.reg；finally 杀进程后还原并回读校验；--no-registry-restore 仅调试关闭；oracle 不碰注册表"]
            print(json.dumps(plan, ensure_ascii=False, indent=2))
            return 0
        sides = ["oracle", "replica"] if args.side == "both" else [args.side]
        results = []
        for side in sides:
            run_dir, meta = run_side(cfg, side, scenario_raw, base)
            results.append({"side": side, "run_dir": run_dir, "ok": meta["ok"], "status": meta["status"],
                            "trace": meta.get("trace"), "elapsed_sec": meta.get("elapsed_sec")})
            print("[wf_runtime_run] %s %s -> %s" % (side, meta["status"], run_dir), file=sys.stderr)
        summary = {"tool": "wf_runtime_run.py", "schema": SCHEMA, "ok": all(r["ok"] for r in results),
                   "session": base, "scenario": {"id": scenario_raw["id"], "version": scenario_raw["version"],
                                                   "domain": scenario_raw["domain"]}, "runs": results}
        if args.side == "both":
            diff_md = os.path.join(cfg.out_root, "%s_diff.md" % base).replace("\\", "/")
            diff_json = os.path.join(cfg.out_root, "%s_diff.json" % base).replace("\\", "/")
            summary["diff_hint"] = ("python -I -X utf8 \"%s\" compare \"%s\" \"%s\" --out \"%s\" --json \"%s\"" % (
                os.path.join(HERE, "wf_runtime_diff.py"), results[0]["run_dir"], results[1]["run_dir"], diff_md, diff_json))
        print(json.dumps(summary, ensure_ascii=False, indent=2))
        return 0
    except ScenarioError as e:
        print("[wf_runtime_run] 场景/参数错误: %s" % e, file=sys.stderr)
        return 2
    except KeyboardInterrupt:
        print("[wf_runtime_run] 已中断；finally 已尝试清理并恢复", file=sys.stderr)
        return 130
    except Exception as e:
        print("[wf_runtime_run] 失败: %s: %s" % (type(e).__name__, e), file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
