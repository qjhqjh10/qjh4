# -*- coding: utf-8 -*-
"""atomkit · landing/legacy_to_spec.py — 把会话495 风格的旧落账脚本（update_ledger_s495[_v5|v6|v7].py）反向抽成 wave 规格 JSON。

只读旧脚本：ast 解析 + 以非 __main__ 命名空间 exec 其模块级字面量（旧脚本模块级只有 import/常量/函数定义），
不调用它的 update_evidence/update_rows；从 update_evidence 的 `new = [...]` 取证据表，update_rows 的
OWNER/EVS 局部赋值取行 owner 与 evidence_ids，正则取 SRC 哈希前缀与 EV-484 刷新语句。
用途：自测「参数化引擎 vs 旧脚本」字节级等价（v4–v7 同构；已实测 v7）。🔶 工具（非原版）。
"""
from __future__ import annotations

import argparse
import ast
import json
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import wave_landing as wl  # noqa: E402


class ExtractError(RuntimeError):
    pass


def _func(tree, name):
    for n in ast.walk(tree):
        if isinstance(n, ast.FunctionDef) and n.name == name:
            return n
    raise ExtractError("缺函数 %s" % name)


def _eval(node, env, what):
    try:
        return eval(compile(ast.Expression(node), "<legacy>", "eval"), env)
    except Exception as e:
        raise ExtractError("无法求值 %s: %s: %s" % (what, type(e).__name__, e))


def extract(legacy_path):
    p = Path(legacy_path)
    src = p.read_text(encoding="utf-8-sig")
    tree = ast.parse(src)
    env = {"__name__": "atomkit_legacy_extract_ro", "__file__": str(p)}
    exec(compile(tree, str(p), "exec"), env)  # 只定义常量/函数；__main__ 守卫不触发
    for k in ("REPO", "DATE", "COLL", "BB", "CARDS", "COMMON"):
        if k not in env:
            raise ExtractError("旧脚本缺模块级常量 %s" % k)
    evfn = _func(tree, "update_evidence")
    new_node = None
    for n in ast.walk(evfn):
        if isinstance(n, ast.Assign) and len(n.targets) == 1 and isinstance(n.targets[0], ast.Name) and n.targets[0].id == "new":
            new_node = n.value
    if new_node is None:
        raise ExtractError("update_evidence 中找不到 new = [...]")
    evidence_raw = _eval(new_node, env, "update_evidence.new")
    rowsfn = _func(tree, "update_rows")
    locals_ = {}
    for n in ast.walk(rowsfn):
        if isinstance(n, ast.Assign) and len(n.targets) == 1 and isinstance(n.targets[0], ast.Name) and n.targets[0].id in ("OWNER", "EVS"):
            locals_[n.targets[0].id] = _eval(n.value, env, "update_rows." + n.targets[0].id)
    for k in ("OWNER", "EVS"):
        if k not in locals_:
            raise ExtractError("update_rows 缺局部赋值 %s" % k)
    # SRC 哈希前缀
    m = re.search(r'if eid\.startswith\("([^"]+)"\):\s*key = key \+ md5', src)
    src_prefix = m.group(1) if m else None
    # EV-484 刷新语句
    refresh = []
    mrow = re.search(r'if l\.startswith\("([^"]+)"\):', src)
    mfile = re.search(r'fp = "([^"]+)"', src)
    mtag = re.search(r'if "([^"]+)" not in f\[13\]:\s*f\[13\] \+= "；(.*?)" % \(md5, size\)', src, re.S)
    if mrow and mfile and mtag:
        note_tpl = mtag.group(2).replace("%s", "{md5}").replace("%d", "{size}").replace("%%", "%")
        if "%" in note_tpl.replace("{%", "").replace("%}", ""):
            raise ExtractError("刷新备注模板含未知 %% 占位: %r" % mtag.group(2))
        # 正则从源码里读到的是转义前的字面量（如 EV-...\t），用 ast.literal_eval 还原
        pref = ast.literal_eval('"' + mrow.group(1) + '"').rstrip("\t")
        refresh.append({"prefix": pref, "file": mfile.group(1), "tag": mtag.group(1), "note": note_tpl})
    ev = []
    for t in evidence_raw:
        if len(t) != 9:
            raise ExtractError("证据元组长度 %d ≠ 9" % len(t))
        eid, batch, kind, level, rel, loc, key, src_, notes = t
        ev.append({"id": eid, "batch": batch, "kind": kind, "level": level, "path": rel, "locator": loc, "key_reading": key,
                   "source_run": src_, "notes": notes, "hash_in_key": bool(src_prefix and eid.startswith(src_prefix))})
    cards = []
    for t in env["CARDS"]:
        if len(t) != 5:
            raise ExtractError("CARDS 元组长度 %d ≠ 5" % len(t))
        uid, name, batch, tag, note = t
        cards.append({"uid": uid, "name": name, "batch": batch, "tag": tag, "note": note})
    wave = ""
    mw = re.search(r"v\d+", str(env["COLL"]))
    if mw:
        wave = mw.group(0) + "-legacy"
    spec = {
        "schema": wl.SCHEMA, "wave": wave or p.stem, "title": (ast.get_docstring(tree) or "").splitlines()[0] if ast.get_docstring(tree) else "",
        "repo": str(env["REPO"]).replace("\\", "/"), "date": env["DATE"], "collector": env["COLL"], "baseline_batch": env["BB"],
        "ledger_dir": wl.LEDGER_DIR_DEFAULT,
        "hash_key_prefixes": [src_prefix] if src_prefix else [],
        "evidence": ev, "evidence_refresh": refresh,
        "rows": {"owner": locals_["OWNER"], "target_status": "已实现(Editor绿)", "evidence_ids": [x for x in locals_["EVS"].split(";") if x],
                 "common": env["COMMON"], "cards": cards},
        "extracted_from": {"path": p.as_posix(), "evidence_count": len(ev), "cards_count": len(cards), "src_prefix": src_prefix},
    }
    wl.validate_spec(spec)
    return spec


def main(argv=None):
    ap = argparse.ArgumentParser(description="旧落账脚本 → wave 规格 JSON（只读抽取）")
    ap.add_argument("--legacy", required=True)
    ap.add_argument("--out", required=True)
    ns = ap.parse_args(argv)
    try:
        spec = extract(ns.legacy)
    except Exception as e:
        print("[legacy_to_spec] ERROR: %s" % e, file=sys.stderr)
        return 2
    outp = Path(ns.out)
    outp.parent.mkdir(parents=True, exist_ok=True)
    outp.write_text(json.dumps(spec, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    print("[legacy_to_spec] %s → %s evidence=%d refresh=%d cards=%d src_prefix=%s" % (
        ns.legacy, ns.out, len(spec["evidence"]), len(spec["evidence_refresh"]), len(spec["rows"]["cards"]), spec["extracted_from"]["src_prefix"]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
