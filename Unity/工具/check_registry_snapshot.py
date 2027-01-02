#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""check_registry_snapshot.py — 注册表自省快照（wf-atom-registry-snapshot/1）格式校验 + 两波 delta 契约检查（会话517 · V-VERIFY）。

配套 src/AtomRegistrySnapshot.cs 导出器（capabilities.current.tsv / claims.current.tsv / snapshot.meta.json）。
子命令：
  validate --dir DIR [--json]
      只读校验：meta.schema、各文件 sha256/行数、TSV 表头/列数、能力键唯一、排序稳定、claims owner_class/granularity/必填、
      同一 (card,ability,row) 至多一个主 owner、解释器行 capability_keys 必在能力表；claims.available=false 时不得残留 claims 文件。
  diff --previous DIR --current DIR [--allow FILE] [--json]
      波次闸门（阶段0 提案 §三.3 口径）：
        · 旧 capabilities 行逐字节不变（含 order/owner_class/supported_param_forms），旧 claims 行逐字节不变（owner/owner_class/capability_keys/reason_code）；
        · 不允许删行/改行；只接受在 --allow 文件里**显式声明的新增**：
              cap:<kind>:<key>               例：cap:atom_handler:LineA.Heal()
              claim:<card_id>|<ability>|<row> 例：claim:TL43|0|0
          未声明的任何新增 → 红（防止自动洗绿/顺手扩认领）；无 --allow 时新增一律红。
      更新快照必须人审 diff 后手动替换基线；本工具不改任何文件。
退出码：0 通过；1 校验/契约不通过；2 用法/IO/解析失败。
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import sys

SCHEMA = "wf-atom-registry-snapshot/1"
CAP_FILE = "capabilities.current.tsv"
CLAIM_FILE = "claims.current.tsv"
META_FILE = "snapshot.meta.json"
CAP_HEADER = ["key", "kind", "order", "registration_index", "descriptor_id", "owner_class", "supported_param_forms", "notes"]
CLAIM_HEADER = ["card_id", "ability", "row", "granularity", "owner_class", "owner", "capability_keys", "reason_code"]
KIND_RANK = {"atom_handler": 0, "target_adapter": 1, "entry_frame": 2}
OWNER_CLASSES = {"frozen_legacy", "interpreter_atom", "interpreter_timing", "unclaimed"}
GRANULARITIES = {"row", "ability", "card"}


class Fatal(Exception):
    pass


def sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def read_tsv(path, header):
    try:
        with open(path, "r", encoding="utf-8", newline="") as f:
            raw = f.read()
    except OSError as e:
        raise Fatal("读不到 %s（%s）" % (path, e))
    lines = raw.split("\n")
    if lines and lines[-1] == "":
        lines = lines[:-1]
    if not lines:
        raise Fatal("空 TSV：%s" % path)
    if lines[0] != "\t".join(header):
        raise Fatal("表头不符 %s：%r" % (path, lines[0][:160]))
    rows = []
    for i, ln in enumerate(lines[1:], 2):
        cells = ln.split("\t")
        if len(cells) != len(header):
            raise Fatal("%s:%d 列数 %d ≠ %d" % (path, i, len(cells), len(header)))
        rows.append(cells)
    return raw, rows


def validate_dir(d, need_claims=False):
    errs = []
    meta_path = os.path.join(d, META_FILE)
    try:
        meta = json.load(open(meta_path, "r", encoding="utf-8"))
    except (OSError, ValueError) as e:
        raise Fatal("读不到/解析不了 meta：%s（%s）" % (meta_path, e))
    if meta.get("schema") != SCHEMA:
        errs.append("meta.schema=%r ≠ %s" % (meta.get("schema"), SCHEMA))
    for k in ("binding", "kernel_booted", "build_fingerprint", "baseline_id"):
        if k not in meta:
            errs.append("meta 缺 %s" % k)

    cap_path = os.path.join(d, CAP_FILE)
    if not os.path.isfile(cap_path):
        raise Fatal("缺 %s" % cap_path)
    cap_raw, cap_rows = read_tsv(cap_path, CAP_HEADER)
    caps = {}
    sort_keys = []
    for cells in cap_rows:
        key, kind, order, reg, desc, oc, forms, notes = cells
        if not key:
            errs.append("capability 空 key（kind=%r）" % kind)
        if not kind:
            errs.append("capability %r 空 kind" % key)
        try:
            oi, ri = int(order), int(reg)
        except ValueError:
            errs.append("capability %s order/registration_index 非整数：%r/%r" % (key, order, reg))
            continue
        if ri < 0:
            errs.append("capability %s registration_index<0" % key)
        if not desc:
            errs.append("capability %s 空 descriptor_id" % key)
        if (kind, key) in caps:
            errs.append("duplicate capability key：%s/%s" % (kind, key))
        caps[(kind, key)] = cells
        sort_keys.append((KIND_RANK.get(kind, 9), kind, oi, ri, key))
    if sort_keys != sorted(sort_keys):
        errs.append("capabilities 未按 (kind_rank, kind, order, registration_index, key) 稳定排序")
    mc = meta.get("capabilities") or {}
    if mc.get("rows") != len(cap_rows):
        errs.append("meta.capabilities.rows=%r ≠ 实际 %d" % (mc.get("rows"), len(cap_rows)))
    actual_sha = sha256_file(cap_path)
    if mc.get("sha256") != actual_sha:
        errs.append("capabilities sha256 %s ≠ meta %r" % (actual_sha, mc.get("sha256")))

    mcl = meta.get("claims") or {}
    claims = {}
    claim_rows = []
    claims_available = bool(mcl.get("available"))
    claim_path = os.path.join(d, CLAIM_FILE)
    if need_claims and not claims_available:
        errs.append("claims 不可用（meta.claims.available=false：%s）" % str(mcl.get("reason"))[:120])
    if claims_available:
        if not os.path.isfile(claim_path):
            errs.append("meta 说 claims available 但缺 %s" % CLAIM_FILE)
        else:
            claim_raw, claim_rows = read_tsv(claim_path, CLAIM_HEADER)
            ckeys = []
            for cells in claim_rows:
                card, ab, row, gr, oc, owner, capkeys, reason = cells
                if not card:
                    errs.append("claim 空 card_id")
                try:
                    ai, ri = int(ab), int(row)
                except ValueError:
                    errs.append("claim %s ability/row 非整数：%r/%r" % (card, ab, row))
                    continue
                if gr not in GRANULARITIES:
                    errs.append("claim %s|%d|%d 未知 granularity %r" % (card, ai, ri, gr))
                if oc not in OWNER_CLASSES:
                    errs.append("claim %s|%d|%d 未知 owner_class %r" % (card, ai, ri, oc))
                if oc == "unclaimed":
                    if not reason:
                        errs.append("unclaimed 行 %s|%d|%d 缺 reason_code" % (card, ai, ri))
                    if capkeys:
                        errs.append("unclaimed 行 %s|%d|%d 不得带 capability_keys" % (card, ai, ri))
                else:
                    if not owner:
                        errs.append("claimed 行 %s|%d|%d 缺 owner" % (card, ai, ri))
                    if oc in ("interpreter_atom", "interpreter_timing"):
                        if not capkeys:
                            errs.append("解释器行 %s|%d|%d 缺 capability_keys" % (card, ai, ri))
                        for k in [x for x in capkeys.split("+") if x]:
                            if not any((kk, k) in caps for kk in ("atom_handler", "target_adapter", "entry_frame")):
                                errs.append("解释器行 %s|%d|%d 引用未注册能力键 %r" % (card, ai, ri, k))
                if gr == "row" and (ai < 0 or ri < 0):
                    errs.append("row 粒度行 %s 需要 ability>=0 且 row>=0" % card)
                triple = (card, ai, ri)
                if triple in claims:
                    errs.append("同一行多个主 owner：%s|%d|%d" % triple)
                claims[triple] = cells
                ckeys.append((card, ai, ri, oc, owner, capkeys))
            if ckeys != sorted(ckeys):
                errs.append("claims 未按 (card_id, ability, row, owner_class, owner, capability_keys) 稳定排序")
            if mcl.get("rows") != len(claim_rows):
                errs.append("meta.claims.rows=%r ≠ 实际 %d" % (mcl.get("rows"), len(claim_rows)))
            csha = sha256_file(claim_path)
            if mcl.get("sha256") != csha:
                errs.append("claims sha256 %s ≠ meta %r" % (csha, mcl.get("sha256")))
    else:
        if os.path.exists(claim_path):
            errs.append("meta 说 claims unavailable 但目录里仍有 %s（陈旧文件）" % CLAIM_FILE)
        if mcl.get("rows") is not None or mcl.get("sha256") is not None or mcl.get("file") is not None:
            errs.append("claims unavailable 时 meta.claims.rows/sha256/file 应为 null")
    return {"dir": os.path.abspath(d), "meta": meta, "capabilities": caps, "cap_rows": cap_rows, "claims_available": claims_available,
            "claims": claims, "claim_rows": claim_rows, "errors": errs}


def load_allow(path):
    caps, claims = set(), set()
    if not path:
        return caps, claims
    try:
        lines = open(path, "r", encoding="utf-8-sig").read().splitlines()
    except OSError as e:
        raise Fatal("读不到 allow 文件：%s（%s）" % (path, e))
    for ln in lines:
        t = ln.strip()
        if not t or t.startswith("#"):
            continue
        tok = t.split()[0]
        if tok.startswith("cap:"):
            rest = tok[4:]
            kind, sep, key = rest.partition(":")
            if not sep:
                raise Fatal("allow 行 cap: 需要 cap:<kind>:<key>：%r" % t)
            caps.add((kind, key))
        elif tok.startswith("claim:"):
            parts = tok[6:].split("|")
            if len(parts) != 3:
                raise Fatal("allow 行 claim: 需要 claim:<card>|<ability>|<row>：%r" % t)
            claims.add((parts[0], parts[1], parts[2]))
        else:
            raise Fatal("allow 行不认识（只收 cap:/claim:）：%r" % t)
    return caps, claims


def diff_dirs(prev_dir, cur_dir, allow_path):
    pv = validate_dir(prev_dir)
    cu = validate_dir(cur_dir)
    problems = list("prev: " + e for e in pv["errors"]) + list("cur: " + e for e in cu["errors"])
    allow_caps, allow_claims = load_allow(allow_path)
    result = {"allow_file": os.path.abspath(allow_path) if allow_path else None,
              "allow_capabilities": sorted("%s:%s" % x for x in allow_caps), "allow_claims": sorted("|".join(x) for x in allow_claims),
              "capabilities": {"added": [], "removed": [], "changed": [], "declared_added": [], "undeclared_added": []},
              "claims": {"added": [], "removed": [], "changed": [], "declared_added": [], "undeclared_added": []}, "problems": problems}
    if not pv["claims_available"] or not cu["claims_available"]:
        problems.append("claims 至少一侧不可用（prev=%s cur=%s）→ 不能做认领 delta 判定" % (pv["claims_available"], cu["claims_available"]))
    for key, line in sorted(pv["capabilities"].items()):
        cur = cu["capabilities"].get(key)
        tag = "%s/%s" % key
        if cur is None:
            result["capabilities"]["removed"].append(tag); problems.append("capability 被删除：%s" % tag)
        elif cur != line:
            result["capabilities"]["changed"].append(tag); problems.append("旧 capability 行被改动（owner/order/param_forms 不得漂移）：%s" % tag)
    for key in sorted(set(cu["capabilities"]) - set(pv["capabilities"])):
        tag = "%s/%s" % key
        if key in allow_caps:
            result["capabilities"]["declared_added"].append(tag); result["capabilities"]["added"].append(tag)
        else:
            result["capabilities"]["undeclared_added"].append(tag); result["capabilities"]["added"].append(tag)
            problems.append("未声明的 capability 新增：%s（需在 allow 写 cap:%s:%s）" % (tag, key[0], key[1]))
    for triple, line in sorted(pv["claims"].items()):
        cur = cu["claims"].get(triple)
        tag = "%s|%d|%d" % triple
        if cur is None:
            result["claims"]["removed"].append(tag); problems.append("旧 claim 行消失：%s（原 owner=%s/%s）" % (tag, line[5], line[4]))
        elif cur != line:
            result["claims"]["changed"].append(tag); problems.append("旧 claim 行归属/能力键被改：%s  %s→%s" % (tag, "/".join(line[4:7]), "/".join(cur[4:7])))
    for triple in sorted(set(cu["claims"]) - set(pv["claims"])):
        tag = "%s|%d|%d" % triple
        if (triple[0], str(triple[1]), str(triple[2])) in allow_claims:
            result["claims"]["declared_added"].append(tag); result["claims"]["added"].append(tag)
        else:
            result["claims"]["undeclared_added"].append(tag); result["claims"]["added"].append(tag)
            problems.append("未声明的 claim 新增：%s（需在 allow 写 claim:%s|%d|%d）" % (tag, triple[0], triple[1], triple[2]))
    result["ok"] = len(problems) == 0
    return result


def main(argv=None):
    ap = argparse.ArgumentParser(description="注册表自省快照格式校验 / 两波 delta 契约检查（只读）")
    sub = ap.add_subparsers(dest="cmd")
    v = sub.add_parser("validate"); v.add_argument("--dir", required=True); v.add_argument("--json", action="store_true")
    d = sub.add_parser("diff"); d.add_argument("--previous", required=True); d.add_argument("--current", required=True); d.add_argument("--allow", default=None); d.add_argument("--json", action="store_true")
    ns = ap.parse_args(argv)
    if ns.cmd not in ("validate", "diff"):
        ap.print_help(sys.stderr); return 2
    try:
        if ns.cmd == "validate":
            r = validate_dir(ns.dir)
            if ns.json:
                print(json.dumps(r, ensure_ascii=False, indent=1))
            else:
                print("snapshot validate %s: caps=%d claims=%s errors=%d" % (r["dir"], len(r["cap_rows"]), (len(r["claim_rows"]) if r["claims_available"] else "unavailable"), len(r["errors"])))
                for e in r["errors"]:
                    print("  - " + e)
            return 0 if not r["errors"] else 1
        r = diff_dirs(ns.previous, ns.current, ns.allow)
        if ns.json:
            print(json.dumps(r, ensure_ascii=False, indent=1))
        else:
            print("snapshot diff prev=%s cur=%s allow=%s" % (ns.previous, ns.current, r["allow_file"]))
            for sec in ("capabilities", "claims"):
                s = r[sec]
                print("  %s: added=%d (declared=%d undeclared=%d) removed=%d changed=%d" % (sec, len(s["added"]), len(s["declared_added"]), len(s["undeclared_added"]), len(s["removed"]), len(s["changed"])))
            if r["problems"]:
                print("  PROBLEMS %d:" % len(r["problems"]))
                for p in r["problems"][:40]:
                    print("    - " + p)
            print("DIFF CONTRACT: %s" % ("PASS" if r["ok"] else "FAIL"))
        return 0 if r["ok"] else 1
    except Fatal as e:
        print("FATAL: %s" % e, file=sys.stderr); return 2


if __name__ == "__main__":
    sys.exit(main())
