# -*- coding: utf-8 -*-
"""wf_battle_diff.py — canonical 快照逐字段对拍（SAME/DIFF/GAP/CONFOUNDED）+ 随机场景支持集/频数汇总。

确定性模式（默认）：
    wf_battle_diff.py --a <canonical.json | oracle_run_dir | battle_trace.jsonl> --b <同> [--json] [--show-same] [--show-gap] [--confound-attack]
  · 每个字段一行：SAME 精确相等 / DIFF 两侧都有值且不等 / GAP 至少一侧 unavailable（读不到） /
    CONFOUNDED 两侧都有值但口径未校准或已知混杂（默认只有词条层数编码；--confound-attack 可把攻击差降为 CONFOUNDED）。
  · 退出码：0 = 无 DIFF；1 = 存在 DIFF；2 = 输入错误。
随机模式：
    wf_battle_diff.py --mode random --runs-a <base_dir> [--runs-b <base_dir>] [--json]
  · 每个 run = 含 canonical_baseline.json + canonical_final.json 的目录（或 base_dir 下 <tag>_rNN 子目录）。
  · 只汇总支持集与频数（按基线候选池分组），注明样本数；不比较单次落点，不做显著性宣称；
    原版/复刻均无可用 seed op（rng.seed 不可控）⇒ 不是「同种子逐次相等」检验。
"""
import argparse
import glob
import json
import os
import sys

TOOLS_DIR = os.path.dirname(os.path.abspath(__file__))
if TOOLS_DIR not in sys.path:
    sys.path.insert(0, TOOLS_DIR)
import canonical_snapshot as cs  # noqa: E402

U = cs.UNAVAIL
STATUSES = ("SAME", "DIFF", "GAP", "CONFOUNDED")

WARLORD_FIELDS = [
    "raw", "hp", "max_hp", "armour", "attack_melee", "attack_ranged", "attack_melee_base", "attack_ranged_base",
    "exhausted", "summon_sickness", "cannot_attack", "attacks_this_turn", "used_active", "duty_used", "prayed",
    "current_attack_type", "last_attack_type", "slot", "position", "alive", "leaving_remnant", "face_down", "remnant",
]
UNIT_FIELDS = [
    "hp", "max_hp", "armour", "attack_melee", "attack_ranged", "attack_melee_base", "attack_ranged_base",
    "remnant", "exhausted", "summon_sickness", "cannot_attack", "attacks_this_turn", "used_active", "duty_used",
    "prayed", "current_attack_type", "last_attack_type", "slot", "position", "alive", "leaving_remnant", "face_down",
]
RES_FIELDS = ["mana_total", "mana_unused", "faith", "spirit_stones", "quest_points", "quest_milestone"]
ATTACK_FIELDS = {"attack_melee", "attack_ranged"}


def _un(v):
    return v is None or v == U


def _jeq(a, b):
    return json.dumps(a, ensure_ascii=False, sort_keys=True) == json.dumps(b, ensure_ascii=False, sort_keys=True)


def _jkey(v):
    return json.dumps(v, ensure_ascii=False, sort_keys=True)


class Report:
    def __init__(self, confound_attack=False):
        self.rows = []
        self.confound_attack = confound_attack

    def add(self, group, field, a, b, status=None, note="", confound=False):
        if status is None:
            if _un(a) or _un(b):
                status = "GAP"
                who = []
                if _un(a):
                    who.append("a")
                if _un(b):
                    who.append("b")
                note = (note + " " if note else "") + ("unavailable on %s" % "+".join(who))
            elif _jeq(a, b):
                status = "SAME"
            elif confound:
                status = "CONFOUNDED"
            else:
                status = "DIFF"
        self.rows.append({"group": group, "field": field, "status": status, "a": a, "b": b, "note": note})

    def counts(self):
        c = {s: 0 for s in STATUSES}
        for r in self.rows:
            c[r["status"]] += 1
        return c


def _cmp_keywords(rep, group, field, a, b, layers_confound_note):
    """a,b = {name: layers|unavailable} 或 'unavailable'。"""
    if _un(a) or _un(b):
        rep.add(group, field + ".keys", a, b, status="GAP")
        return
    ka, kb = sorted(a.keys()), sorted(b.keys())
    rep.add(group, field + ".keys", ka, kb)
    names = sorted(set(ka) | set(kb))
    for n in names:
        if n not in a or n not in b:
            continue
        la, lb = a.get(n), b.get(n)
        if _un(la) or _un(lb):
            rep.add(group, "%s.layers[%s]" % (field, n), la, lb, status="GAP")
        elif _jeq(la, lb):
            rep.add(group, "%s.layers[%s]" % (field, n), la, lb, status="SAME")
        else:
            rep.add(group, "%s.layers[%s]" % (field, n), la, lb, status="CONFOUNDED", note=layers_confound_note)


def compare_deterministic(a, b, confound_attack=False):
    rep = Report(confound_attack)
    fa, fb = a.get("flow") or {}, b.get("flow") or {}
    for f in ("turn", "active_side", "is_over", "outcome", "mulligan_open", "stage", "ui_state"):
        rep.add("flow", f, fa.get(f, U), fb.get(f, U))

    for side in ("own", "foe"):
        pa = (a.get("players") or {}).get(side) or {}
        pb = (b.get("players") or {}).get(side) or {}
        wa, wb = pa.get("warlord") or {}, pb.get("warlord") or {}
        for f in WARLORD_FIELDS:
            note = "oracle=CurrentMeleeAttack回包 / 复刻=ProjectMeleeAttack 投影；限时/光环敏感性见 R 合同 §二.5" if f in ATTACK_FIELDS else ""
            cf = confound_attack and f in ATTACK_FIELDS
            rep.add("players.%s.warlord" % side, f, wa.get(f, U), wb.get(f, U), note=note, confound=cf)
        _cmp_keywords(rep, "players.%s.warlord" % side, "keywords", wa.get("keywords", U), wb.get("keywords", U),
                      "层数编码未校准：原版 traitval.withModifiers vs 复刻 keywords 计数字典（s481 trait_dump.value 对授予词条恒 0）")
        ra, rb = pa.get("resources") or {}, pb.get("resources") or {}
        for f in RES_FIELDS:
            rep.add("players.%s.resources" % side, f, ra.get(f, U), rb.get(f, U))
        ha, hb = pa.get("hand") or {}, pb.get("hand") or {}
        rep.add("players.%s.hand" % side, "count", ha.get("count", U), hb.get("count", U))
        ca, cb = ha.get("cards", U), hb.get("cards", U)
        if _un(ca) or _un(cb):
            rep.add("players.%s.hand" % side, "cards.raw_multiset", ca, cb, status="GAP")
            rep.add("players.%s.hand" % side, "cards.effective_costs", U, U, status="GAP")
        else:
            raws_a = sorted([str(c.get("raw")) for c in ca])
            raws_b = sorted([str(c.get("raw")) for c in cb])
            rep.add("players.%s.hand" % side, "cards.raw_multiset", raws_a, raws_b)
            cost_a = sorted([[str(c.get("raw")), c.get("cost", U)] for c in ca], key=_jkey)
            cost_b = sorted([[str(c.get("raw")), c.get("cost", U)] for c in cb], key=_jkey)
            if any(_un(x[1]) for x in cost_a) or any(_un(x[1]) for x in cost_b):
                rep.add("players.%s.hand" % side, "cards.effective_costs", cost_a, cost_b, status="GAP",
                        note="复刻 trace 无已校准有效费用投影（只有 printed_cost+cost_delta）；原版读 CurrentCost")
            else:
                rep.add("players.%s.hand" % side, "cards.effective_costs", cost_a, cost_b)
            # printed_cost：原版动态无印刷费（复刻有）→ 按 GAP 列出，不拿复刻单边值充对拍
            pc_a = [c.get("printed_cost", U) for c in ca]
            pc_b = [c.get("printed_cost", U) for c in cb]
            if any(_un(x) for x in pc_a + pc_b):
                rep.add("players.%s.hand" % side, "cards.printed_costs", pc_a if not any(_un(x) for x in pc_a) else U, pc_b if not any(_un(x) for x in pc_b) else U, status="GAP",
                        note="原版动态仅 CurrentCost(有效)；印刷费只复刻侧有")
        for zone in ("deck", "cemetery"):
            za, zb = pa.get(zone) or {}, pb.get(zone) or {}
            rep.add("players.%s.%s" % (side, zone), "count", za.get("count", U), zb.get("count", U))
            rep.add("players.%s.%s" % (side, zone), "ids_multiset", za.get("ids_multiset", U), zb.get("ids_multiset", U))

    # ── 在场单位：按 raw 分组，组内按字段取多重集（同 raw 多只不靠顺序/实例号配对）
    for side in ("own", "foe"):
        la = (a.get("board") or {}).get(side)
        lb = (b.get("board") or {}).get(side)
        g = "board.%s" % side
        if not isinstance(la, list) or not isinstance(lb, list):
            rep.add(g, "units", la if isinstance(la, list) else U, lb if isinstance(lb, list) else U, status="GAP")
            continue
        raws_a = sorted([str(u.get("raw")) for u in la])
        raws_b = sorted([str(u.get("raw")) for u in lb])
        rep.add(g, "raw_multiset", raws_a, raws_b)
        for raw in sorted(set(raws_a) | set(raws_b)):
            ua = [u for u in la if str(u.get("raw")) == raw]
            ub = [u for u in lb if str(u.get("raw")) == raw]
            if not ua or not ub:
                # 单边存在（B→S 的新增/离场）：给可读描述符，便于直接读新单位的面板值
                def _desc(us):
                    return [{"hp": u.get("hp", U), "max_hp": u.get("max_hp", U), "armour": u.get("armour", U),
                             "attack_melee": u.get("attack_melee", U), "attack_ranged": u.get("attack_ranged", U),
                             "attack_melee_base": u.get("attack_melee_base", U), "keywords": u.get("keywords", U)}
                            for u in us]
                rep.add("%s[%s]" % (g, raw), "presence_change (a=absent⇒new in B; b=absent⇒removed from A; / 新增或离场：读此行的面板值)",
                        _desc(ua) if ua else "absent", _desc(ub) if ub else "absent", status="DIFF")
                continue
            rep.add("%s[%s]" % (g, raw), "count", len(ua), len(ub), status="SAME" if len(ua) == len(ub) else "DIFF")
            for f in UNIT_FIELDS:
                va = [u.get(f, U) for u in ua]
                vb = [u.get(f, U) for u in ub]
                note = "oracle=CurrentMeleeAttack回包 / 复刻=ProjectMeleeAttack 投影；限时/光环敏感性见 R 合同 §二.5" if f in ATTACK_FIELDS else ""
                if any(_un(x) for x in va) or any(_un(x) for x in vb):
                    side_u = []
                    if any(_un(x) for x in va):
                        side_u.append("a")
                    if any(_un(x) for x in vb):
                        side_u.append("b")
                    rep.add("%s[%s]" % (g, raw), f, va if not any(_un(x) for x in va) else U, vb if not any(_un(x) for x in vb) else U, status="GAP", note="unavailable on " + "+".join(side_u))
                    continue
                sa = sorted(va, key=_jkey)
                sb = sorted(vb, key=_jkey)
                cf = confound_attack and f in ATTACK_FIELDS
                rep.add("%s[%s]" % (g, raw), f, sa, sb, note=note, confound=cf)
            ka = [u.get("keywords", U) for u in ua]
            kb = [u.get("keywords", U) for u in ub]
            if any(_un(x) for x in ka) or any(_un(x) for x in kb):
                rep.add("%s[%s]" % (g, raw), "keywords.keys", ka if not any(_un(x) for x in ka) else U, kb if not any(_un(x) for x in kb) else U, status="GAP")
            else:
                keys_a = sorted([sorted(x.keys()) for x in ka], key=_jkey)
                keys_b = sorted([sorted(x.keys()) for x in kb], key=_jkey)
                rep.add("%s[%s]" % (g, raw), "keywords.keys", keys_a, keys_b)
                names = sorted(set().union(*[set(x.keys()) for x in ka]) | set().union(*[set(x.keys()) for x in kb]))
                for n in names:
                    if not any(n in x for x in ka) or not any(n in x for x in kb):
                        continue
                    la2 = sorted([x.get(n, U) for x in ka if n in x], key=_jkey)
                    lb2 = sorted([x.get(n, U) for x in kb if n in x], key=_jkey)
                    if any(_un(x) for x in la2) or any(_un(x) for x in lb2):
                        rep.add("%s[%s]" % (g, raw), "keywords.layers[%s]" % n, la2 if not any(_un(x) for x in la2) else U, lb2 if not any(_un(x) for x in lb2) else U, status="GAP")
                    elif _jeq(la2, lb2):
                        rep.add("%s[%s]" % (g, raw), "keywords.layers[%s]" % n, la2, lb2, status="SAME")
                    else:
                        rep.add("%s[%s]" % (g, raw), "keywords.layers[%s]" % n, la2, lb2, status="CONFOUNDED",
                                note="层数编码未校准：原版 traitval.withModifiers vs 复刻 keywords 计数字典（s481 trait_dump.value 对授予词条恒 0）")

    # ── 动作 / 目标 / 选择窗 / 到期
    aa, ab = (a.get("actions") or {}).get("legal", U), (b.get("actions") or {}).get("legal", U)
    if _un(aa) or _un(ab):
        rep.add("actions", "legal", aa, ab, status="GAP", note="复刻 trace 无合法动作表投影（R §二.5 缺口）")
    else:
        rep.add("actions", "legal", sorted([_jkey(x) for x in aa]), sorted([_jkey(x) for x in ab]))
    ta, tb = (a.get("targets") or {}).get("available", U), (b.get("targets") or {}).get("available", U)
    if _un(ta) or _un(tb):
        rep.add("targets", "available", ta, tb, status="GAP")
    else:
        rep.add("targets", "available", [_jkey(x) for x in ta], [_jkey(x) for x in tb])
    ca, cb = a.get("choice") or {}, b.get("choice") or {}
    rep.add("choice", "open", ca.get("open", U), cb.get("open", U))
    if ca.get("open") is True and cb.get("open") is True:
        ca2, cb2 = ca.get("candidates", U), cb.get("candidates", U)
        if isinstance(ca2, list) and isinstance(cb2, list):
            rep.add("choice", "candidates", sorted(map(str, ca2)), sorted(map(str, cb2)))
        else:
            rep.add("choice", "candidates", ca2, cb2, status="GAP")
    rep.add("clock", "expiry", (a.get("clock") or {}).get("expiry", U), (b.get("clock") or {}).get("expiry", U))
    return rep


# ───────────────────────────── 随机模式：支持集/频数 ─────────────────────────────

def _hp_int(v):
    n = cs._int(v)
    return n


def _unit_hps(canon, side):
    out = {}
    for u in (canon.get("board") or {}).get(side) or []:
        raw = str(u.get("raw"))
        hp = _hp_int(u.get("hp"))
        out.setdefault(raw, []).append(hp if hp is not None else U)
    for k in out:
        out[k] = sorted(out[k], key=str)
    return out


def _pool_key(base):
    """基线候选池：双方督军身份 + 双方在场单位 (raw,hp)（原版起手/敌方自然盘面会变，按池分组统计）。"""
    k = {}
    for side in ("own", "foe"):
        w = (base.get("players") or {}).get(side, {}).get("warlord") or {}
        uh = _unit_hps(base, side)
        k[side] = {"warlord_raw": w.get("raw", U), "units": [[raw, uh[raw]] for raw in sorted(uh)]}
    return k


def _outcome(base, final):
    """B→S 的可观察变化：督军 hp 变化 + 各 raw 单位 hp 多重集 from→to + 法力变化。"""
    out = {}
    for side in ("own", "foe"):
        wb = (base.get("players") or {}).get(side, {}).get("warlord") or {}
        wf = (final.get("players") or {}).get(side, {}).get("warlord") or {}
        hb, hf = _hp_int(wb.get("hp")), _hp_int(wf.get("hp"))
        rb = (base.get("players") or {}).get(side, {}).get("resources") or {}
        rf = (final.get("players") or {}).get(side, {}).get("resources") or {}
        hps_b = _unit_hps(base, side)
        hps_f = _unit_hps(final, side)
        units = {}
        changed = False
        for raw in sorted(set(hps_b) | set(hps_f)):
            b, f = hps_b.get(raw, []), hps_f.get(raw, [])
            if b != f:
                units[raw] = {"from": b if b else "absent", "to": f if f else "absent"}
                changed = True
        d = {}
        if hb is not None and hf is not None and hb != hf:
            d["hero_hp"] = {"from": hb, "to": hf, "delta": hf - hb}
            changed = True
        if units:
            d["units"] = units
        for rfld in ("mana_total", "mana_unused"):
            if rb.get(rfld) != rf.get(rfld):
                d[rfld] = {"from": rb.get(rfld), "to": rf.get(rfld)}
                changed = True
        if changed:
            out[side] = d
    return out


def _outcome_str(outcome):
    if not outcome:
        return "NO_OBSERVABLE_CHANGE"
    parts = []
    for side in ("own", "foe"):
        if side not in outcome:
            continue
        d = outcome[side]
        seg = []
        if "hero_hp" in d:
            h = d["hero_hp"]
            seg.append("hero_hp %s→%s(%+d)" % (h["from"], h["to"], h["delta"]))
        for raw in sorted((d.get("units") or {}).keys()):
            u = d["units"][raw]
            fb = u["from"] if isinstance(u["from"], str) else ",".join("%d" % x if isinstance(x, int) else str(x) for x in u["from"])
            tb = u["to"] if isinstance(u["to"], str) else ",".join("%d" % x if isinstance(x, int) else str(x) for x in u["to"])
            seg.append("%s [%s]→[%s]" % (raw, fb, tb))
        for fld in ("mana_total", "mana_unused"):
            if fld in d:
                seg.append("%s %s→%s" % (fld, d[fld]["from"], d[fld]["to"]))
        parts.append("%s: %s" % (side, "; ".join(seg)))
    return " | ".join(parts)


def _collect_pairs(spec):
    pairs = []
    for p in [x.strip() for x in spec.split(",") if x.strip()]:
        p = os.path.abspath(p)
        if os.path.isfile(os.path.join(p, "canonical_baseline.json")) and os.path.isfile(os.path.join(p, "canonical_final.json")):
            pairs.append((os.path.basename(p), p))
            continue
        if not os.path.isdir(p):
            raise SystemExit("runs dir not found: %s" % p)
        subs = sorted(d for d in glob.glob(os.path.join(p, "*")) if os.path.isdir(d))
        # 也接受 base 目录下直接是单 run
        for d in subs:
            if os.path.isfile(os.path.join(d, "canonical_baseline.json")) and os.path.isfile(os.path.join(d, "canonical_final.json")):
                pairs.append((os.path.relpath(d, p), d))
    return pairs


def _load_pair(d):
    b = json.load(open(os.path.join(d, "canonical_baseline.json"), "r", encoding="utf-8"))
    f = json.load(open(os.path.join(d, "canonical_final.json"), "r", encoding="utf-8"))
    return b, f


def _tally(pairs, label):
    groups = {}
    overall = {}
    records = []
    for rid, d in pairs:
        b, f = _load_pair(d)
        pk = _pool_key(b)
        pk_s = _jkey(pk)
        oc = _outcome(b, f)
        oc_s = _jkey(oc)
        oc_h = _outcome_str(oc)
        g = groups.setdefault(pk_s, {"pool": pk, "outcomes": {}, "n": 0})
        g["outcomes"][oc_s] = g["outcomes"].get(oc_s, 0) + 1
        g["n"] += 1
        overall[oc_s] = overall.get(oc_s, 0) + 1
        records.append({"run": rid, "pool": pk_s, "outcome": oc, "outcome_human": oc_h})
    return {"label": label, "n": len(pairs), "groups": groups, "overall": overall, "records": records}


def _pool_human(pk):
    seg = []
    for side in ("own", "foe"):
        us = pk[side]["units"]
        if us:
            seg.append("%s warlord=%s units=%s" % (side, pk[side]["warlord_raw"], ",".join("%s×%d(hp%s)" % (r, len(h), "/".join(str(x) for x in h)) for r, h in us)))
        else:
            seg.append("%s warlord=%s units=∅" % (side, pk[side]["warlord_raw"]))
    return " ; ".join(seg)


def random_report(spec_a, spec_b, json_out=False):
    pa = _collect_pairs(spec_a)
    if not pa:
        raise SystemExit("no run pairs (canonical_baseline.json + canonical_final.json) under --runs-a %s" % spec_a)
    ta = _tally(pa, "A")
    tb = _tally(_collect_pairs(spec_b), "B") if spec_b else None
    out = {"schema": "wf-battle-diff/1", "mode": "random", "a": {"n": ta["n"]}, "b": {"n": tb["n"] if tb else None},
           "notes": ["原版无 seed 读写 op、复刻 Player 自然种子为时钟 ⇒ 本工具不控种子；只比支持集/频数，不是同种子逐次相等检验",
                     "频数只作描述统计，不做显著性宣称；二项 p≈0.5 要以 95% 区间半宽≈0.1 估比例每端约需 96 次；20–30 次仅够探支持集/发现重复分支",
                     "按基线候选池分组：原版练习局起手/敌方自然盘面每次可能不同，不同池的频数不合并。"],
           "groups": [], "verdict": None}
    if tb is None:
        out["verdict"] = "DISTRIBUTION_ONLY"
        for pks, g in sorted(ta["groups"].items(), key=lambda kv: -kv[1]["n"]):
            outs = [{"outcome": json.loads(k), "human": _outcome_str(json.loads(k)), "count": v, "frac": round(v / g["n"], 4)} for k, v in sorted(g["outcomes"].items(), key=lambda kv: -kv[1])]
            out["groups"].append({"pool": g["pool"], "label": "a", "n": g["n"], "outcomes": outs})
        out["overall"] = [{"outcome": json.loads(k), "human": _outcome_str(json.loads(k)), "count": v, "frac": round(v / ta["n"], 4)} for k, v in sorted(ta["overall"].items(), key=lambda kv: -kv[1])]
        out["records"] = ta["records"]
    else:
        keys = sorted(set(ta["groups"]) | set(tb["groups"]))
        mismatch = False
        for pks in keys:
            ga = ta["groups"].get(pks)
            gb = tb["groups"].get(pks)
            entry = {"pool": json.loads(pks), "n_a": ga["n"] if ga else 0, "n_b": gb["n"] if gb else 0}
            oa = ga["outcomes"] if ga else {}
            ob = gb["outcomes"] if gb else {}
            only_a = sorted(set(oa) - set(ob))
            only_b = sorted(set(ob) - set(oa))
            if only_a or only_b:
                mismatch = True
            outs = []
            for k in sorted(set(oa) | set(ob)):
                ca_, cb_ = oa.get(k, 0), ob.get(k, 0)
                outs.append({"outcome": json.loads(k), "human": _outcome_str(json.loads(k)), "a_count": ca_, "a_frac": round(ca_ / ga["n"], 4) if ga else None,
                             "b_count": cb_, "b_frac": round(cb_ / gb["n"], 4) if gb else None, "support_in_a": k in oa, "support_in_b": k in ob})
            entry.update({"outcomes": outs, "a_only": [{"outcome": json.loads(k), "human": _outcome_str(json.loads(k))} for k in only_a],
                          "b_only": [{"outcome": json.loads(k), "human": _outcome_str(json.loads(k))} for k in only_b]})
            out["groups"].append(entry)
        oa, ob = ta["overall"], tb["overall"]
        out["overall"] = {"a_support": len(oa), "b_support": len(ob), "a_only": [_outcome_str(json.loads(k)) for k in sorted(set(oa) - set(ob))],
                          "b_only": [_outcome_str(json.loads(k)) for k in sorted(set(ob) - set(oa))]}
        out["verdict"] = "SUPPORT_MISMATCH" if mismatch else "SUPPORT_EQUAL_DESCRIPTIVE_ONLY"
    if json_out:
        return out

    print("== wf_battle_diff RANDOM MODE（支持集/频数；不判单次落点；未控种子） ==")
    print("A: n=%d" % ta["n"] + ("   B: n=%d" % tb["n"] if tb else "   (仅单侧分布汇总)"))
    for note in out["notes"]:
        print("  note:", note)
    if tb is None:
        for gi, g in enumerate(out["groups"], 1):
            print("-- pool#%d n=%d : %s" % (gi, g["n"], _pool_human(g["pool"])))
            for o in g["outcomes"]:
                print("     %3d  (%5.1f%%)  %s" % (o["count"], 100 * o["frac"], o["human"]))
        print("-- overall support=%d (N=%d)" % (len(out["overall"]), ta["n"]))
        for o in out["overall"]:
            print("     %3d  (%5.1f%%)  %s" % (o["count"], 100 * o["frac"], o["human"]))
        print("verdict:", out["verdict"])
    else:
        for gi, g in enumerate(out["groups"], 1):
            print("-- pool#%d  n_a=%d n_b=%d : %s" % (gi, g["n_a"], g["n_b"], _pool_human(g["pool"])))
            for o in g["outcomes"]:
                print("     A %3d (%5.1f%%)  B %3d (%5.1f%%)  %s%s%s" % (
                    o["a_count"], 100 * (o["a_frac"] or 0), o["b_count"], 100 * (o["b_frac"] or 0), o["human"],
                    "" if o["support_in_a"] else "   [A未见]", "" if o["support_in_b"] else "   [B未见]"))
            for x in g["a_only"]:
                print("     [仅A支持]", x["human"])
            for x in g["b_only"]:
                print("     [仅B支持]", x["human"])
        print("overall support: A=%d B=%d" % (out["overall"]["a_support"], out["overall"]["b_support"]))
        for x in out["overall"]["a_only"]:
            print("   [仅A支持]", x)
        for x in out["overall"]["b_only"]:
            print("   [仅B支持]", x)
        print("verdict:", out["verdict"], "（仅描述：支持集一致≠分布相等；样本数见上）")
    return out


# ───────────────────────────── 确定性输出 ─────────────────────────────

def _fmt(v, maxlen=110):
    s = v if isinstance(v, str) else json.dumps(v, ensure_ascii=False)
    if len(s) > maxlen:
        s = s[:maxlen - 1] + "…"
    return s


def print_deterministic(rep, a, b, show_same=False, show_gap=False):
    sa, sb = a.get("source") or {}, b.get("source") or {}
    print("== wf_battle_diff DETERMINISTIC ==")
    print("A: kind=%s checkpoint=%s %s" % (sa.get("kind"), a.get("checkpoint"), ("tag=%s" % sa.get("tag")) if sa.get("tag") else ("seq=%s" % sa.get("seq") if sa.get("seq") is not None else "")))
    print("B: kind=%s checkpoint=%s %s" % (sb.get("kind"), b.get("checkpoint"), ("tag=%s" % sb.get("tag")) if sb.get("tag") else ("seq=%s" % sb.get("seq") if sb.get("seq") is not None else "")))
    c = rep.counts()
    total = len(rep.rows)
    print("SUMMARY total=%d SAME=%d DIFF=%d GAP=%d CONFOUNDED=%d" % (total, c["SAME"], c["DIFF"], c["GAP"], c["CONFOUNDED"]))
    for st in ("DIFF", "CONFOUNDED"):
        rows = [r for r in rep.rows if r["status"] == st]
        if rows:
            print("%s (%d):" % (st, len(rows)))
            for r in rows:
                if "presence_change" in r["field"]:
                    print("  %s ::" % r["field"])
                    print("      a = %s" % _fmt(r["a"], 500))
                    print("      b = %s" % _fmt(r["b"], 500))
                else:
                    full = r["field"] if r["field"].startswith(r["group"]) else (r["group"] + "." + r["field"])
                    print("  %-56s a=%-32s b=%-32s%s" % (full, _fmt(r["a"], 32), _fmt(r["b"], 32), ("  # " + r["note"]) if r["note"] else ""))
    if show_gap:
        rows = [r for r in rep.rows if r["status"] == "GAP"]
        if rows:
            print("GAP (%d):" % len(rows))
            for r in rows:
                full = r["field"] if r["field"].startswith(r["group"]) else (r["group"] + "." + r["field"])
                print("  %-56s a=%-24s b=%-24s %s" % (full, _fmt(r["a"], 24), _fmt(r["b"], 24), r["note"]))
    else:
        gaps = [r for r in rep.rows if r["status"] == "GAP"]
        if gaps:
            tops = {}
            for r in gaps:
                base = r["field"].split("[")[0]
                tops[base] = tops.get(base, 0) + 1
            print("GAP (%d) 汇总（--show-gap 看逐行）: %s" % (len(gaps), ", ".join("%s×%d" % (k, v) for k, v in sorted(tops.items(), key=lambda kv: -kv[1])[:18])))
    if show_same:
        rows = [r for r in rep.rows if r["status"] == "SAME"]
        print("SAME (%d):" % len(rows))
        for r in rows:
            full = r["field"] if r["field"].startswith(r["group"]) else (r["group"] + "." + r["field"])
            print("  %-56s = %s" % (full, _fmt(r["a"], 90)))
    verdict = "DIFF_FOUND" if c["DIFF"] else "NO_DIFF"
    print("verdict:", verdict)


def resolve_input(path, at="end"):
    p = os.path.abspath(path)
    if os.path.isdir(p):
        for n in ("canonical_final.json", "canonical.json"):
            q = os.path.join(p, n)
            if os.path.isfile(q):
                with open(q, "r", encoding="utf-8") as f:
                    return json.load(f)
        raise SystemExit("no canonical_final.json in dir %s" % p)
    if p.lower().endswith(".jsonl"):
        return cs.canonical_from_replica_trace(p, at=at)
    with open(p, "r", encoding="utf-8") as f:
        return json.load(f)


def main(argv=None):
    ap = argparse.ArgumentParser(description="wf_battle_diff.py — canonical 快照逐字段 diff（SAME/DIFF/GAP/CONFOUNDED）+ 随机支持集/频数汇总")
    ap.add_argument("--mode", choices=["auto", "deterministic", "random"], default="auto")
    ap.add_argument("--a", "--oracle", dest="a", default=None, help="A 侧：canonical.json / oracle run 目录 / battle_trace.jsonl")
    ap.add_argument("--b", "--replica", dest="b", default=None, help="B 侧：同上")
    ap.add_argument("--trace-at", default="end", help="当输入是 .jsonl 时取哪条 state：end|first|seq:N|at_or_after_seq:N")
    ap.add_argument("--runs-a", default=None, help="随机模式：A 侧 run 目录（可逗号分隔多个；内部找 canonical_baseline/final）")
    ap.add_argument("--runs-b", default=None, help="随机模式：B 侧 run 目录（可选；缺省只汇总 A）")
    ap.add_argument("--json", action="store_true", help="输出机器可读 JSON")
    ap.add_argument("--out", default=None, help="另存输出到文件")
    ap.add_argument("--show-same", action="store_true")
    ap.add_argument("--show-gap", action="store_true")
    ap.add_argument("--confound-attack", action="store_true", help="把 attack_melee/ranged 的差降级为 CONFOUNDED（限时/光环攻击读数敏感性未证时用）")
    args = ap.parse_args(argv)
    mode = args.mode
    if mode == "auto":
        mode = "random" if (args.runs_a or args.runs_b) else "deterministic"

    if mode == "random":
        if not args.runs_a:
            ap.error("--mode random 需要 --runs-a <base_dir>")
        if args.json:
            res = random_report(args.runs_a, args.runs_b, json_out=True)
            txt = json.dumps(res, ensure_ascii=False, indent=1)
            print(txt)
            if args.out:
                with open(args.out, "w", encoding="utf-8", newline="\n") as f:
                    f.write(txt + "\n")
        else:
            import io
            buf = io.StringIO()
            old = sys.stdout
            try:
                sys.stdout = buf
                res = random_report(args.runs_a, args.runs_b, json_out=False)
            finally:
                sys.stdout = old
            txt = buf.getvalue()
            sys.stdout.write(txt)
            sys.stdout.flush()
            if args.out:
                with open(args.out, "w", encoding="utf-8", newline="\n") as f:
                    f.write(txt)
        return 1 if res.get("verdict") == "SUPPORT_MISMATCH" else 0

    if not args.a or not args.b:
        ap.error("deterministic 模式需要 --a 与 --b")
    a = resolve_input(args.a, args.trace_at)
    b = resolve_input(args.b, args.trace_at)
    rep = compare_deterministic(a, b, confound_attack=args.confound_attack)
    c = rep.counts()
    verdict = "DIFF_FOUND" if c["DIFF"] else "NO_DIFF"
    if args.json:
        out = {"schema": "wf-battle-diff/1", "mode": "deterministic", "verdict": verdict,
               "a": {"source": a.get("source"), "checkpoint": a.get("checkpoint")},
               "b": {"source": b.get("source"), "checkpoint": b.get("checkpoint")},
               "summary": {"total": len(rep.rows), "SAME": c["SAME"], "DIFF": c["DIFF"], "GAP": c["GAP"], "CONFOUNDED": c["CONFOUNDED"]},
               "rows": rep.rows}
        txt = json.dumps(out, ensure_ascii=False, indent=1)
        print(txt)
        if args.out:
            with open(args.out, "w", encoding="utf-8", newline="\n") as f:
                f.write(txt + "\n")
    else:
        # 同时落盘文本（--out）时重定向 stdout 到文件
        import io
        buf = io.StringIO()
        old = sys.stdout
        try:
            sys.stdout = buf
            print_deterministic(rep, a, b, show_same=args.show_same, show_gap=args.show_gap)
        finally:
            sys.stdout = old
        txt = buf.getvalue()
        sys.stdout.write(txt)
        sys.stdout.flush()
        if args.out:
            with open(args.out, "w", encoding="utf-8", newline="\n") as f:
                f.write(txt)
    return 1 if c["DIFF"] else 0


if __name__ == "__main__":
    sys.exit(main())
