# -*- coding: utf-8 -*-
"""gatekit selftest · product_negs.py — 只读解析「产品手写 NEG 漂移矩阵」的变更表达式 + 真实 ownerprobe 日志判定。

来源（scratch 快照，只读）：
  _tmp_view/s496_agents/method_gate/snap/B498_snap.cs   (= git v7 提交态 B498_AtomBuffOnlyTimed_Assert，md5 e361be15…)
  _tmp_view/s496_agents/method_gate/snap/B499_snap.cs   (= v8 交付态 B499_AtomUnitAddTrait_Assert，md5 902bd18b…)
  _tmp_view/s495_agents/atom_v7/b498_final_verbose.txt  (B498 731/0/0 PASS 日志)
  _tmp_view/s496_agents/atom_v8/b499_final_verbose.txt  (B499 625/0/0 PASS 日志)
只读文本/正则抽取，不执行任何 C#；把每条手写变更翻成「字段路径 + 新值」，作用到同一份 live truth / 真实 rt 投影上。
🔶 工具/原型（非原版）。
"""
from __future__ import annotations

import copy
import re

V7_ID = {"E01": "e01e8e933ad574b44bce5473ae486667"}
V8_ID = {"S27": "SOR27", "G69": "GSC69"}


def _unq(s):
    s = s.strip()
    return s[1:-1] if s.startswith('"') and s.endswith('"') else s


def _val(s):
    s = s.strip()
    if s == "true":
        return True
    if s == "false":
        return False
    return int(s)


def parse_runtime_cases(src, lane):
    """→ [{name, card, mutate}]（restore lambda 忽略：每例都从干净基线 deepcopy）。"""
    out = []
    pat = re.compile(r'RuntimeDriftCase\(R, pool, s\+\+, "([^"]+)", ("[^"]+"|[A-Za-z_][A-Za-z0-9_]*), (?:(?:"[^"]+"), )?(c => \{.*?\}), (c => \{.*?\})\);', re.DOTALL)
    for m in pat.finditer(src):
        name, cid, mut, _rest = m.groups()
        cid = _unq(cid)
        cid = V7_ID.get(cid, V8_ID.get(cid, cid))
        out.append({"name": name, "card": cid, "mutate": mut.strip()})
    return out


def parse_truth_cases(src, lane):
    out = []
    pat = re.compile(r'TruthDriftCase\(R, pool, s\+\+, "([^"]+)", ("[^"]+"|[A-Za-z_][A-Za-z0-9_]*), (?:(?:"([^"]+)"), )?(tc => \{.*?\}), (tc => \{.*?\})\);', re.DOTALL)
    for m in pat.finditer(src):
        name, cid, kw, mut, _rest = m.groups()
        cid = _unq(cid)
        cid = V7_ID.get(cid, V8_ID.get(cid, cid))
        if not kw:
            kw = ""
        out.append({"name": name, "card": cid, "kw": kw, "mutate": mut.strip()})
    return out


def apply_runtime(model, expr):
    """把产品手写 RuntimeMutation lambda 作用到规范 RtCard dict 的 deepcopy；返回 (new_model, touched)。"""
    m = copy.deepcopy(model)
    e = expr.strip()
    r = re.match(r'^c => \{ BuffOf\(c, (\d+)\)\.(\w+) = ([^;]+); \}$', e)
    if r:
        lg, field, val = int(r.group(1)), r.group(2), _val(r.group(3))
        hits = [b for b in m["Buffs"] if b["Lg"] == lg]
        assert hits, "BuffOf lg=%d not found in %s" % (lg, e)
        hits[0][field] = val
        return m, "buffs[lg=%d].%s=%r" % (lg, field, val)
    r = re.match(r'^c => \{ var rows = c\.TriggerAbilityRowsOf\((\d+)\); rows\[(\d+)\]\.(\w+) = ([^;]+); \}$', e)
    if r:
        idx, field, val = int(r.group(2)), r.group(3), _val(r.group(4))
        m["TriggerRows"][idx][field] = val
        return m, "triggerRows[%d].%s=%r" % (idx, field, val)
    r = re.match(r'^c => \{ c\.TriggerAbilityRowsOf\((\d+)\)\[(\d+)\]\.(\w+) = ([^;]+); \}$', e)
    if r:
        idx, field, val = int(r.group(2)), r.group(3), _val(r.group(4))
        m["TriggerRows"][idx][field] = val
        return m, "triggerRows[%d].%s=%r" % (idx, field, val)
    r = re.match(r'^c => \{ CritOf\(c, (\d+)\)\.(\w+) = ([^;]+); \}$', e)
    if r:
        idx, field, val = int(r.group(1)), r.group(2), _val(r.group(3))
        m["Criteria"][idx][field] = val
        return m, "criteria[%d].%s=%r" % (idx, field, val)
    r = re.match(r'^c => \{ (?:var d = c\.AbilityDamageAt\((\d+), (\d+)\); d|c\.AbilityDamageAt\((\d+), (\d+)\))\.(\w+) = ([^;]+); \}$', e)
    if r:
        idx = int(r.group(2) or r.group(4)); field, val = r.group(5), _val(r.group(6))
        m["Damage"][idx][field] = val
        return m, "damage[%d].%s=%r" % (idx, field, val)
    if "AttachAbilityHeal(new[]" in e:
        m["Heal"] = list(m.get("Heal") or []) + [{"Ab": 0, "Lg": 0, "Min": 1, "Max": 1, "ValueOptions": 0}]
        return m, "heal.attach(lg0,min1)"
    if "AttachAbilityManaBuff(new[]" in e:
        m["Mana"] = list(m.get("Mana") or []) + [{"Ab": 0, "Lg": 0, "ManaAmount": 1, "FriendlyPlayer": 1}]
        return m, "mana.attach(lg0,amount1)"
    raise ValueError("未识别的 RuntimeMutation: %r" % e)


def apply_truth(tc, expr):
    """把产品手写 TruthMutation lambda 作用到 truth card dict deepcopy；返回 (new_tc, touched)。"""
    t = copy.deepcopy(tc)
    e = expr.strip()

    def setpath(root, path, val):
        cur = root
        for k in path[:-1]:
            if not isinstance(cur.get(k), dict):
                cur[k] = {}
            cur = cur[k]
        cur[path[-1]] = val

    r = re.match(r'^tc => \{ (TL|TB|TC)\(tc, (\d+)\)\.([\w.]+) = ([^;]+); \}$', e)
    if r:
        kind, idx, path, val = r.group(1), int(r.group(2)), r.group(3).split("."), _val(r.group(4))
        lg = t["abilities"][0]["logic"][idx]
        if kind == "TB":
            path = ["buff"] + path
        elif kind == "TC":
            path = ["targetCriteria"] + path
        setpath(lg, path, val)
        return t, "logic[%d].%s=%r" % (idx, ".".join(path), val)
    r = re.match(r'^tc => \{ tc\.abilities\[(\d+)\]\.(\w+) = ([^;]+); \}$', e)
    if r:
        idx, field, val = int(r.group(1)), r.group(2), _val(r.group(3))
        t["abilities"][idx][field] = val
        return t, "abilities[%d].%s=%r" % (idx, field, val)
    r = re.match(r'^tc => \{ tc\.(\w+) = ([^;]+); \}$', e)
    if r:
        field, val = r.group(1), _val(r.group(2))
        t[field] = val
        return t, "%s=%r" % (field, val)
    raise ValueError("未识别的 TruthMutation: %r" % e)


def parse_verbose_log(text, tag):
    """真实 ownerprobe verbose 日志 → {name: {pass, detail}}（只取 neg.runtimeDrift.* / neg.truthDrift.*）。"""
    out = {}
    pat = re.compile(r"\[" + re.escape(tag) + r"\] (PASS|FAIL) (neg\.(?:runtimeDrift|truthDrift)\.[^ ]+) \| (.*)$")
    for line in text.splitlines():
        m = pat.search(line)
        if m:
            out[m.group(2)] = {"pass": m.group(1) == "PASS", "detail": m.group(3)[:240]}
    return out
