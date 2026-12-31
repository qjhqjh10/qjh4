# -*- coding: utf-8 -*-
"""atomkit 自测 · atom_l2_batch.py 的解析回归 + 进程管线（假 Player 桩，不跑游戏）。

用法：
    python -I -X utf8 d:/4/Unity/工具/atomkit/selftest/test_atom_l2_batch.py
        [--out DIR] [--fake-player PATH]

两类证据：
  A. 解析回归 —— 对真实 s495 Player 日志（只读）离线抽取，逐项比对人工从原文读出的期望值；
     + 合成日志测 BOM/UTF-16/GB18030/CR 混排/坏字节/卡过滤。
  B. 运行器回归 —— 用 `_tmp_view/s496_agents/method/fakeplayer/fake_player.cmd`（自测桩，不是游戏）
     走真实 subprocess 路径：环境变量隔离/每次新隔离根/超时杀进程/退出码/期望判定/--only/--dry-run/JSON+TSV manifest。
退出码 0 = 全部 PASS（或仅显式 SKIP）；1 = 有 FAIL。
"""
from __future__ import annotations

import argparse
import importlib.util
import json
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
TOOL = HERE.parent / "atom_l2_batch.py"
REPO = HERE.parents[3]  # selftest→atomkit→工具→Unity→仓库根
LOGS = REPO / "_tmp_view/s495_atoms/player/logs"
DEFAULT_OUT = REPO / "_tmp_view/s496_agents/method/selftest_l2"
DEFAULT_FAKE = REPO / "_tmp_view/s496_agents/method/fakeplayer/fake_player.cmd"

spec = importlib.util.spec_from_file_location("atom_l2_batch", str(TOOL))
alb = importlib.util.module_from_spec(spec)
spec.loader.exec_module(alb)

STATE = {"pass": 0, "fail": 0, "skip": 0}
FAILS = []


def check(name, cond, detail=""):
    if cond:
        STATE["pass"] += 1
        print("PASS  %s" % name)
    else:
        STATE["fail"] += 1
        FAILS.append(name)
        print("FAIL  %s  %s" % (name, detail))


def eq(name, actual, expected):
    check(name, actual == expected, "expected=%r actual=%r" % (expected, actual))


def skip(name, why):
    STATE["skip"] += 1
    print("SKIP  %s  (%s)" % (name, why))


ZERO7 = {"executions": 0, "applied": 0, "stunned": 0, "buffed": 0, "steps": 0, "declined": 0, "drift": 0}


def run_cli(args, env_extra=None, timeout=120):
    env = os.environ.copy()
    env["PYTHONIOENCODING"] = "utf-8"
    if env_extra:
        env.update(env_extra)
    p = subprocess.run([sys.executable, "-I", "-X", "utf8", str(TOOL)] + args, capture_output=True, env=env, timeout=timeout)
    out = p.stdout.decode("utf-8", errors="replace")
    err = p.stderr.decode("utf-8", errors="replace")
    return p.returncode, out, err


def md_tables_ok(text):
    """每张 Markdown 表各行（未被反斜杠转义的）竖线数一致 → 没有因裸 | 切列。"""
    tables = []
    cur = []
    for line in text.splitlines():
        if line.startswith("|"):
            cur.append(line)
        else:
            if cur:
                tables.append(cur)
                cur = []
    if cur:
        tables.append(cur)

    def npipes(line):
        n = 0
        for i, ch in enumerate(line):
            if ch == "|" and (i == 0 or line[i - 1] != "\\"):
                n += 1
        return n

    for ti, t in enumerate(tables):
        widths = {npipes(l) for l in t}
        if len(widths) != 1:
            return False, "table %d widths=%s" % (ti, sorted(widths))
    return True, "%d tables" % len(tables)


# ============================================================================ A1 真实日志解析回归

def test_real_logs():
    print("\n=== A1. 真实 s495 日志离线解析回归（只读）===")
    need = ["S495d_ATOM_ASH45.log", "S495d_ATOM_AM42.log", "S495e_ATOM_TL44.log", "S495e_ATOM_GOF98.log",
            "S495e_ATOM_AM74.log", "S495f_ATOM_BL73.log", "S495f_ATOM_EC7.log", "S495d_ATOM_GSC28.log",
            "S495d_ATOM_GSC28_b.log", "S495d_ATOM_GSC9.log", "S495c_FIX_SOR15.log"]
    missing = [n for n in need if not (LOGS / n).is_file()]
    if missing:
        skip("A1 real logs", "缺日志 %s" % missing)
        return None
    R = {}

    # ---- ASH45（v2 战术 FixedDamage→Stun ta30）
    r = alb.parse_log_file(LOGS / "S495d_ATOM_ASH45.log", "ATOM_ASH45", ["ASH45"])
    R["ASH45"] = r
    eq("ASH45.status", r["status"], "RESULT")
    eq("ASH45.encoding", r["encoding"], "utf-8")
    eq("ASH45.result.card/playCode/energy", (r["result"]["card"], r["result"]["playCode"], r["result"]["energy"]), ("ASH45", 0, "20→17"))
    eq("ASH45.targetBefore", (r["result"]["targetBefore"]["id"], r["result"]["targetBefore"]["name"], r["result"]["targetBefore"]["hp"], r["result"]["targetBefore"]["stun"]), ("GOF27", "Boss Zagstruk", "33/35", 0))
    eq("ASH45.targetAfter", (r["result"]["targetAfter"]["hp"], r["result"]["targetAfter"]["stun"], r["result"]["targetAfter"]["isStunned"], r["result"]["targetAfter"]["alive"]), ("30/35", 1, 1, 1))
    eq("ASH45.myWarlordAfter.hp", r["result"]["myWarlordAfter"]["hp"], "33/35")
    eq("ASH45.countersBefore", r["counters_before"], ZERO7)
    eq("ASH45.countersAfter", r["counters_after"], {"executions": 1, "applied": 1, "stunned": 1, "buffed": 0, "steps": 2, "declined": 0, "drift": 0})
    eq("ASH45.delta", r["counters_delta"], {"executions": 1, "applied": 1, "stunned": 1, "buffed": 0, "steps": 2, "declined": 0, "drift": 0})
    eq("ASH45.atom ids", [a["event_id"] for a in r["atom_events"]], ["E25", "E26", "E27", "E28", "E29"])
    eq("ASH45.atom engines", [a["engine"] for a in r["atom_events"]], ["FixedDamage", "FixedDamage", "Stun", "Stun", "FixedDamage+Stun"])
    eq("ASH45.atom phases", [a["phase"] for a in r["atom_events"]], ["step0", "step0", "step1", "step1", "tactic"])
    check("ASH45.atom all card", all(a["card"] == "ASH45" for a in r["atom_events"]))
    check("ASH45.atom text verbatim", r["atom_events"][4]["text"].startswith("原子引擎[FixedDamage+Stun]·ASH45·tactic：") and "damageHits=1 stunned=1" in r["atom_events"][4]["text"])
    eq("ASH45.atom E26 counters", r["atom_events"][1]["counters"], {"executions": 1, "applied": 1, "stunned": 0, "buffed": 0, "steps": 1, "declined": 0})
    eq("ASH45.atom E29 counters", r["atom_events"][4]["counters"], {"executions": 1, "applied": 1, "stunned": 1, "buffed": 0, "steps": 2, "declined": 0})
    eq("ASH45.snapshot", r["plan"]["snapshot"], "tactic_body/FixedDamage+Stun/kw=null/trig=0/amount=3/steps=FixedDamage+Stun/amounts=3,0")
    eq("ASH45.ownsTacticBody", r["plan"]["owns"].get("ownsTacticBody"), True)
    eq("ASH45.BEGIN.fixture/END", (r["begin"]["fixture"], r["end"]["fixture"], r["end"]["turn"], r["end"]["winner"]), ("ATOM_ASH45", "ATOM_ASH45", 2, 0))
    eq("ASH45.boards", (len(r["boards"]["boardBefore"]), len(r["boards"]["boardAfter"])), (3, 3))
    ba = {(u["seat"], u["slot"]): u for u in r["boards"]["boardAfter"]}
    eq("ASH45.boardAfter foe hp/stun", (ba[(1, 4)]["id"], ba[(1, 4)]["hp"], ba[(1, 4)]["stun"], ba[(1, 4)]["isStunned"]), ("GOF27", "30/35", 1, 1))
    eq("ASH45.boardAfter my warlord", (ba[(0, 4)]["id"], ba[(0, 4)]["hp"]), ("ASH1", "33/35"))
    eq("ASH45.def", (r["def"]["id"], r["def"]["name"], r["def"]["cost"]), ("ASH45", "Banshee Mask", 3))
    eq("ASH45.warnings", r["warnings"], [])

    # ---- AM42（同 v2 另一卡：amount=2，打敌方督军）
    r = alb.parse_log_file(LOGS / "S495d_ATOM_AM42.log", "ATOM_AM42", ["AM42"])
    R["AM42"] = r
    eq("AM42.target hp 33/35→31/35 stun", (r["result"]["targetBefore"]["hp"], r["result"]["targetAfter"]["hp"], r["result"]["targetAfter"]["stun"], r["result"]["targetAfter"]["id"]), ("33/35", "31/35", 1, "GOF29"))
    eq("AM42.energy/counters", (r["result"]["energy"], r["counters_after"]), ("20→18", {"executions": 1, "applied": 1, "stunned": 1, "buffed": 0, "steps": 2, "declined": 0, "drift": 0}))
    eq("AM42.atom engines", [a["engine"] for a in r["atom_events"]], ["FixedDamage", "FixedDamage", "Stun", "Stun", "FixedDamage+Stun"])
    eq("AM42.snapshot amount", "amount=2" in r["plan"]["snapshot"], True)

    # ---- TL44（v4 buffOthers：chosen 甲+2、血+1）
    r = alb.parse_log_file(LOGS / "S495e_ATOM_TL44.log", "ATOM_TL44", ["TL44"])
    R["TL44"] = r
    eq("TL44.status", r["status"], "RESULT")
    eq("TL44.energy/hand/targetSlot", (r["result"]["energy"], r["result"]["handCount"], r["result"]["targetSlot"]), ("19→16", 5, 3))
    tb, ta = r["result"]["targetBefore"], r["result"]["targetAfter"]
    eq("TL44.targetBefore", (tb["id"], tb["hp"], tb["atk"], tb["armour"], tb["rng"]), ("SW5", "2/2", 2, 0, 0))
    eq("TL44.targetAfter", (ta["id"], ta["hp"], ta["atk"], ta["armour"], ta["rng"], ta["alive"]), ("SW5", "3/3", 2, 2, 0, 1))
    eq("TL44.warlords unchanged", (r["result"]["myWarlordAfter"]["hp"], r["result"]["foeWarlordAfter"]["id"], r["result"]["foeWarlordAfter"]["hp"]), ("35/35", "GOF28", "40/40"))
    eq("TL44.countersAfter", r["counters_after"], {"executions": 1, "applied": 0, "stunned": 0, "buffed": 2, "steps": 2, "declined": 0, "drift": 0})
    eq("TL44.atom ids/engines", ([a["event_id"] for a in r["atom_events"]], [a["engine"] for a in r["atom_events"]]), (["E13", "E14", "E15"], ["AddStats", "AddStats", "AddStats+AddStats"]))
    eq("TL44.atom per-event counters", [(a["event_id"], a["counters"].get("buffed"), a["counters"].get("steps")) for a in r["atom_events"]], [("E13", 1, 1), ("E14", 2, 2), ("E15", 2, 2)])
    check("TL44.atom step0 text armour+2", "armour+2" in r["atom_events"][0]["text"] and "Armour 0→2" in r["atom_events"][0]["text"], r["atom_events"][0]["text"][:120])
    check("TL44.atom step1 text health+1", "health+1" in r["atom_events"][1]["text"] and "Health 2/2→3/3" in r["atom_events"][1]["text"], r["atom_events"][1]["text"][:120])
    eq("TL44.snapshot", r["plan"]["snapshot"], "tactic_body_buffothers/AddStats+AddStats/kw=null/trig=0/steps=AddStats+AddStats/shapes=ta30_chosen+ta30_chosen/melee=0,0/ranged=0,0/armour=2,0/health=0,1")
    eq("TL44.ownsBuffOthers", r["plan"]["owns"].get("ownsBuffOthers"), True)
    eq("TL44.boardAfter SW5", [(u["slot"], u["id"], u["hp"], u["armour"]) for u in r["boards"]["boardAfter"] if u["id"] == "SW5"], [(3, "SW5", "3/3", 2)])
    eq("TL44.warnings", r["warnings"], [])

    # ---- GOF98（v4：chosen 血+2 → 若友方 Beast 近战+2）
    r = alb.parse_log_file(LOGS / "S495e_ATOM_GOF98.log", "ATOM_GOF98", ["GOF98"])
    R["GOF98"] = r
    eq("GOF98.target", (r["result"]["targetBefore"]["hp"], r["result"]["targetBefore"]["atk"], r["result"]["targetAfter"]["hp"], r["result"]["targetAfter"]["atk"], r["result"]["targetAfter"]["rng"], r["result"]["targetAfter"]["armour"]), ("2/2", 2, "4/4", 4, 0, 0))
    eq("GOF98.energy/counters", (r["result"]["energy"], r["counters_after"]), ("19→18", {"executions": 1, "applied": 0, "stunned": 0, "buffed": 2, "steps": 2, "declined": 0, "drift": 0}))
    eq("GOF98.atom ids", [a["event_id"] for a in r["atom_events"]], ["E16", "E17", "E18"])
    check("GOF98.snapshot v4 shape", "tactic_body_buffothers" in r["plan"]["snapshot"] and "/health=2,0" in r["plan"]["snapshot"] and "/melee=0,2" in r["plan"]["snapshot"], r["plan"]["snapshot"])

    # ---- AM74（v4：chosen 远+2，相邻友军远+2，chosen 不双加）
    r = alb.parse_log_file(LOGS / "S495e_ATOM_AM74.log", "ATOM_AM74", ["AM74"])
    R["AM74"] = r
    f = r["result"]
    eq("AM74.chosenSlot/energy", (f["chosenSlot"], f["energy"]), (1, "16→13"))
    eq("AM74.chosen rng 0→2", (f["chosenBefore"]["rng"], f["chosenAfter"]["rng"], f["chosenAfter"]["hp"], f["chosenAfter"]["armour"]), (0, 2, "2/2", 0))
    eq("AM74.qualifiedAdjacentCount/expectedBuffed", (f["qualifiedAdjacentCount"], f["expectedBuffed"]), (2, 3))
    eq("AM74.adjacent slots", [(u["slot"], u["rng"], u["id"]) for u in f["qualifiedAdjacentAfter"]], [(0, 2, "SW5"), (2, 2, "SW5")])
    eq("AM74.countersAfter", r["counters_after"], {"executions": 1, "applied": 0, "stunned": 0, "buffed": 3, "steps": 2, "declined": 0, "drift": 0})
    eq("AM74.atom ids/engines", ([a["event_id"] for a in r["atom_events"]], [a["engine"] for a in r["atom_events"]]), (["E49", "E50", "E51"], ["AddStats", "AddStats", "AddStats+AddStats"]))
    eq("AM74.atom per-event cumulative buffed", [a["counters"].get("buffed") for a in r["atom_events"]], [1, 3, 3])
    eq("AM74.atom per-event steps", [a["counters"].get("steps") for a in r["atom_events"]], [1, 2, 2])
    check("AM74.atom step1 two targets", "生效 2/2 个目标" in r["atom_events"][1]["text"] and "slot=0" in r["atom_events"][1]["text"] and "slot=2" in r["atom_events"][1]["text"])
    eq("AM74.boards counts", (len(r["boards"]["boardBeforeBasePlays"]), len(r["boards"]["boardAfterBasePlay#4"]), len(r["boards"]["boardAfter"])), (4, 8, 8))
    ba = [u for u in r["boards"]["boardAfter"] if u["seat"] == 0 and u["id"] == "SW5"]
    eq("AM74.boardAfter SW5 rng by slot", {u["slot"]: u["rng"] for u in ba}, {0: 2, 1: 2, 2: 2, 3: 0})
    eq("AM74.snapshot", r["plan"]["snapshot"], "tactic_body_buffothers/AddStats+AddStats/kw=null/trig=0/steps=AddStats+AddStats/shapes=ta30_chosen+ta110_adjacent_friendly_minions/melee=0,0/ranged=2,2/armour=0,0/health=0,0")
    eq("AM74.warnings", r["warnings"], [])

    # ---- BL73（v5 ta90 伤害+晕）
    r = alb.parse_log_file(LOGS / "S495f_ATOM_BL73.log", "ATOM_BL73", ["BL73"])
    R["BL73"] = r
    f = r["result"]
    eq("BL73.status", r["status"], "RESULT")
    eq("BL73.energy/hand/targetSlot", (f["energy"], f["handCount"], f["targetSlot"]), ("20→18", 7, 5))
    eq("BL73.targetPick/path", (f["targetPick"], f["path"]), ("TROOP_HP_GE3_ALIVE_UNSTUNNED_UNIMMUNE", "TROOP_ALIVE_STUNNED"))
    eq("BL73.targetBefore", (f["targetBefore"]["id"], f["targetBefore"]["name"], f["targetBefore"]["hp"], f["targetBefore"]["stun"], f["targetBefore"]["isStunned"], f["targetBefore"]["alive"]), ("GOF5", "Trukk Boy", "3/3", 0, 0, 1))
    eq("BL73.targetAfter", (f["targetAfter"]["id"], f["targetAfter"]["hp"], f["targetAfter"]["stun"], f["targetAfter"]["isStunned"], f["targetAfter"]["alive"], f["targetAfter"]["remnant"], f["targetStillAtSlot"]), ("GOF5", "1/3", 1, 1, 1, 0, True))
    eq("BL73.warlords unchanged", (f["myWarlordBefore"]["hp"], f["myWarlordAfter"]["hp"], f["foeWarlordBefore"]["id"], f["foeWarlordAfter"]["hp"]), ("33/35", "33/35", "GOF29", "33/35"))
    eq("BL73.countersAfter", r["counters_after"], {"executions": 1, "applied": 1, "stunned": 1, "buffed": 0, "steps": 2, "declined": 0, "drift": 0})
    eq("BL73.atom ids/engines", ([a["event_id"] for a in r["atom_events"]], [a["engine"] for a in r["atom_events"]]), (["E27", "E28", "E29", "E30", "E31"], ["FixedDamage", "FixedDamage", "Stun", "Stun", "FixedDamage+Stun"]))
    eq("BL73.atom kinds", [a.get("kind") for a in r["atom_events"]], ["engine_step", "combo_step", "engine_step", "combo_step", "combo_summary"])
    eq("BL73.atom E30 counters", r["atom_events"][3]["counters"], {"executions": 1, "applied": 1, "stunned": 1, "buffed": 0, "steps": 2, "declined": 0})
    check("BL73.atom E28 fixed 2 text", "固定 2 点" in r["atom_events"][1]["text"] and "命中 1" in r["atom_events"][1]["text"], r["atom_events"][1]["text"][:140])
    check("BL73.atom E29 stun text", "获得 trait stun(100)" in r["atom_events"][2]["text"], r["atom_events"][2]["text"][:140])
    check("BL73.atom E31 summary", "damageHits=1 stunned=1" in r["atom_events"][4]["text"], r["atom_events"][4]["text"][:140])
    eq("BL73.snapshot", r["plan"]["snapshot"], "tactic_body_damage_stun_ta90/FixedDamage+Stun/kw=null/trig=0/amount=2/steps=FixedDamage+Stun/amounts=2,0/shapes=ta30_chosen+ta90_enemy_minions/melee=0,0/ranged=0,0/armour=0,0/health=0,0")
    eq("BL73.ownsDamageStunTa90Tactic", r["plan"]["owns"].get("ownsDamageStunTa90Tactic(BL73)"), True)
    eq("BL73.warnings", r["warnings"], [])

    # ---- EC7（v5 关键词狂喜：RESULT 无能量，计数在 countersBeforeHurt/countersAfter；群组 friendlyBefore/After）
    r = alb.parse_log_file(LOGS / "S495f_ATOM_EC7.log", "ATOM_EC7", ["EC7"])
    R["EC7"] = r
    f = r["result"]
    eq("EC7.status", r["status"], "RESULT")
    eq("EC7.ecstasy fields", (f["card"], f["playCode"], f["hurtRequested"], f["hurtReturnedDealt"], f["ecstasyX"], f["ec7Slot"], f["ec7HpBefore"], f["expectedTargets"], f["ec7Alive"], f["ec7Stun"]), ("EC7", 0, 2, 2, 3, 1, "5/5", 3, 1, 0))
    eq("EC7.countersBeforeKey/AfterKey", (r.get("counters_before_key"), r.get("counters_after_key")), ("countersBeforeHurt", "countersAfter"))
    eq("EC7.countersBefore", r["counters_before"], ZERO7)
    eq("EC7.countersAfter", r["counters_after"], {"executions": 1, "applied": 0, "stunned": 0, "buffed": 3, "steps": 1, "declined": 0, "drift": 0})
    eq("EC7.delta", r["counters_delta"], {"executions": 1, "applied": 0, "stunned": 0, "buffed": 3, "steps": 1, "declined": 0, "drift": 0})
    eq("EC7.atom events", [(a["event_id"], a["engine"], a["card"], a["phase"]) for a in r["atom_events"]], [("E33", "AddStats", "EC7", "ecstasy")])
    check("EC7.atom text trigger715 + 3 targets", "trigger 715" in r["atom_events"][0]["text"] and "生效 3/3 个目标" in r["atom_events"][0]["text"] and "RangedAttack 4→6" in r["atom_events"][0]["text"])
    eq("EC7.atom counters", r["atom_events"][0]["counters"], {"executions": 1, "applied": 0, "stunned": 0, "buffed": 3, "steps": 1, "declined": 0})
    ap = r["after_play"]["fields"]
    eq("EC7.after_play scalars", (ap["code"], ap["landedSlot"], ap["onBoard"], ap["energyBefore"], ap["energyAfter"]), (0, 1, True, 18, 14))
    eq("EC7.after_play self", (ap["self"]["id"], ap["self"]["hp"], ap["self"]["atk"], ap["self"]["rng"], ap["self"]["armour"]), ("EC7", "5/5", 3, 4, 0))
    eq("EC7.after_play counters zero", ap["countersAfter"], ZERO7)
    check("EC7.atomEventsAfterPlay none", any(s["label"] == "atomEventsAfterPlay" and "(no 原子引擎" in (s["none_text"] or "") for s in r["atom_event_sets"]))
    eq("EC7.groups friendlyBefore", [(u["slot"], u["id"], u["hp"], u["rng"], u["isStunned"]) for u in r["groups"]["friendlyBefore"]], [(1, "EC7", "5/5", 4, 0), (2, "SW5", "2/2", 0, 0), (3, "SW5", "2/2", 0, 0)])
    eq("EC7.groups friendlyAfter", [(u["slot"], u["id"], u["hp"], u["rng"], u["isStunned"]) for u in r["groups"]["friendlyAfter"]], [(1, "EC7", "3/5", 6, 0), (2, "SW5", "2/2", 2, 0), (3, "SW5", "2/2", 2, 0)])
    eq("EC7.snapshot", r["plan"]["snapshot"], "keyword_unit_addstats_friendly/AddStats/kw=ecstasy/trig=715/amount=0/steps=AddStats/amounts=0/shapes=ta10_friendly_minions_self/melee=0/ranged=2/armour=0/health=0")
    eq("EC7.ownsFriendlyAddStatsKeyword", r["plan"]["owns"].get("ownsFriendlyAddStatsKeyword(EC7)"), True)
    eq("EC7.warnings", r["warnings"], [])

    # ---- GSC28 / GSC9（ambush 环境未命中：NOT_HIT，无 RESULT、零计数增量、零原子事件）
    for key, fname, snap_part, nnext in [("GSC28", "S495d_ATOM_GSC28.log", "keyword_unit/AddStats+Stun/kw=ambush/trig=670", 6), ("GSC9", "S495d_ATOM_GSC9.log", "keyword_unit/AddStats/kw=ambush/trig=670", 5)]:
        r = alb.parse_log_file(LOGS / fname, "ATOM_" + key, [key])
        R[key] = r
        eq(key + ".status", r["status"], "NOT_HIT")
        eq(key + ".result_seen", r["result_seen"], False)
        eq(key + ".atom_events empty", r["atom_events"], [])
        check(key + ".not_hit label/raw", r["not_hit"] is not None and r["not_hit"]["label"] == "NOT_HIT_REVEALED" and "countersNow[" in r["not_hit"]["raw"] and "环境未命中" in r["not_hit"]["raw"])
        eq(key + ".counters zeros", (r["counters_before"], r["counters_after"], r["counters_delta"]), (ZERO7, ZERO7, ZERO7))
        eq(key + ".counters_after_key", r["counters_after_key"], "countersNow@NOT_HIT")
        ap = r["after_play"]["fields"]
        eq(key + ".after_play", (ap["code"], ap["landedSlot"], ap["onBoard"], ap["faceDown"], ap["hasAmbush"], ap["self"]["id"]), (0, 3, True, True, True, key))
        check(key + ".atomEventsAfterPlay none", any(s["label"] == "atomEventsAfterPlay" and "(no 原子引擎" in (s["none_text"] or "") for s in r["atom_event_sets"]))
        check(key + ".snapshot", snap_part in r["plan"]["snapshot"], r["plan"]["snapshot"])
        eq(key + ".ownsKeyword(ambush)", r["plan"]["owns"].get("ownsKeyword(ambush)"), True)
        eq(key + ".boards", (len(r["boards"]["afterEndTurn"]), len(r["boards"]["boardAtNextOwnTurn"])), (3, nnext))
        me = [u for u in r["boards"]["boardAtNextOwnTurn"] if u["id"] == key and u["seat"] == 0]
        eq(key + ".revealed at next own turn", (len(me), me[0]["faceDown"], me[0]["hasAmbush"]) if me else None, (1, 0, 0))
        eq(key + ".warnings", r["warnings"], [])

    # ---- 前缀自动识别（文件名带 _b 后缀 ≠ 日志内标签 ATOM_GSC28）
    r = alb.parse_log_file(LOGS / "S495d_ATOM_GSC28_b.log")
    R["GSC28_b"] = r
    eq("GSC28_b autoprefix", (r["prefix"], r["status"], r["result_seen"], r["counters_delta"]), ("ATOM_GSC28", "NOT_HIT", False, ZERO7))

    # ---- 非原子夹具通用容忍（PRAY 如实失败日志：无 RESULT，有 <P>: 消息）
    r = alb.parse_log_file(LOGS / "S495c_FIX_SOR15.log")
    R["SOR15"] = r
    eq("SOR15 autoprefix/status", (r["prefix"], r["status"], r["result_seen"], r["end"]["fixture"]), ("PRAY655_SOR15", "NO_RESULT", False, "PRAY655_SOR15"))
    check("SOR15 failure message captured", any("如实失败" in d["text"] for d in r["diag"]), str([d["tag"] for d in r["diag"]]))
    return R


# ============================================================================ A2 编码/结构合成日志

def synth_text(prefix="ATOM_SYN"):
    P = prefix
    lines = [
        "[Memory] noise line ascii 1",
        "[AutoDrive][TEST-FIXTURE] BEGIN fixture=%s mySeat=0 turn=0 active=1 over=False (TEST-ONLY)" % P,
        "[AutoDrive][TEST-FIXTURE] ensureMyTurn: opening settled turn=1 active=0 pending=False",
        "[AutoDrive][TEST-FIXTURE] %s def: id=SYN name=合成 战术卡 cost=2 isUnit=False cardType=20 keywordId=0 hasActive=0" % P,
        "[AutoDrive][TEST-FIXTURE] %s planReadOnly: ownsSyn(%s)=True ownsTacticBody=False keywordForCard=null snapshot=[lane_syn/AddStats+AddTrait/kw=null/trig=0/amount=1/steps=AddStats+AddTrait/amounts=1,0]" % (P, P),
        "[AutoDrive][TEST-FIXTURE] %s play: handIdx=7 handCount=8 energy=20 targetSlot=4 countersBefore[executions=0 applied=0 stunned=0 buffed=0 steps=0 declined=0 drift=0]" % P,
        "[AutoDrive][TEST-FIXTURE] %s_RESULT card=SYN playCode=0 energy=20→19 handCount=7 targetSlot=4 targetBefore[id=GOF27 name=Boss Zagstruk hp=33/35 atk=2 rng=2 armour=0 alive=1 stun=0 isStunned=0 faceDown=0 hasAmbush=0 exhausted=1 unstunnable=0] targetAfter[id=GOF27 name=Boss Zagstruk hp=33/35 atk=2 rng=2 armour=0 alive=1 stun=0 isStunned=0 faceDown=0 hasAmbush=0 exhausted=1 unstunnable=0] myWarlordAfter[id=ASH1 name=Anvirr Keltoc hp=33/35 atk=2 rng=2 armour=0 alive=1 stun=0 isStunned=0 faceDown=0 hasAmbush=0 exhausted=0 unstunnable=0] countersBefore[executions=0 applied=0 stunned=0 buffed=0 steps=0 declined=0 drift=0] countersAfter[executions=1 applied=0 stunned=0 buffed=1 steps=2 declined=0 drift=0]" % P,
        "[AutoDrive][TEST-FIXTURE] %s countersText=executions=1,applied=0,stunned=0,buffed=1,steps=2,declined=0" % P,
        "[AutoDrive][TEST-FIXTURE] %s atomEvents: <E1>原子引擎[AddStats]·SYN·step0：组合步骤 0/2 合成伤害测试 固定 1 点 ⇒ 生效 1/1 个目标：#0 Hunting Wolf(slot=3) Attack 2→3 ✓；计数[executions=1,applied=0,stunned=0,buffed=1,steps=1,declined=0] <E2>原子引擎[AddTrait]·OTHER·step1：别的卡的原子事件 ⇒ 生效 1/1 个目标；计数[executions=1,applied=0,stunned=0,buffed=1,steps=2,declined=0]" % P,
        "[AutoDrive][TEST-FIXTURE] END fixture=%s turn=2 active=0 over=False winner=0" % P,
    ]
    return "\r\n".join(lines) + "\r\n"


def test_encoding_and_filters(out):
    print("\n=== A2. 编码容错 / 卡过滤 / 合成结构 ===")
    txt = synth_text("ATOM_SYN")
    base = TEXT = None
    ok = alb.parse_log_text(txt, "ATOM_SYN", [])
    eq("synth(utf8 str) status", ok["status"], "RESULT")
    eq("synth atom events unfiltered", [(a["event_id"], a["engine"], a["card"]) for a in ok["atom_events"]], [("E1", "AddStats", "SYN"), ("E2", "AddTrait", "OTHER")])
    eq("synth playCode int", ok["result"]["playCode"], 0)
    eq("synth energy", ok["result"]["energy"], "20→19")
    eq("synth target name with space", ok["result"]["targetBefore"]["name"], "Boss Zagstruk")
    eq("synth delta", ok["counters_delta"], {"executions": 1, "applied": 0, "stunned": 0, "buffed": 1, "steps": 2, "declined": 0, "drift": 0})
    eq("synth ownsSyn", ok["plan"]["owns"].get("ownsSyn(ATOM_SYN)"), True)
    f = alb.parse_log_text(txt, "ATOM_SYN", ["OTHER"])
    eq("card filter OTHER", [a["card"] for a in f["atom_events"]], ["OTHER"])
    eq("card filter OTHER no warning", f["warnings"], [])
    f = alb.parse_log_text(txt, "ATOM_SYN", ["SYN"])
    eq("card filter SYN", [a["event_id"] for a in f["atom_events"]], ["E1"])
    f = alb.parse_log_text(txt, "ATOM_SYN", ["NOPE"])
    eq("card filter miss keeps all", [a["event_id"] for a in f["atom_events"]], ["E1", "E2"])
    check("card filter miss warns", any("未命中" in w for w in f["warnings"]), str(f["warnings"]))
    f = alb.parse_log_text(txt, "ATOM_SYN", ["*"])
    eq("card filter '*' keeps all", len(f["atom_events"]), 2)
    # 前缀不匹配
    f = alb.parse_log_text(txt, "ATOM_NOPE", ["SYN"])
    eq("wrong prefix -> NO_FIXTURE_LINES + warning", (f["status"], f["result_seen"], len(f["warnings"])), ("NO_FIXTURE_LINES", False, 1))
    # auto prefix from text
    eq("auto_prefix text", alb.auto_prefix(txt), "ATOM_SYN")

    # 文件编码：UTF-8 BOM+CRLF / UTF-16LE+BOM+LF / GB18030+CR-only / 坏字节→replace
    d = out / "enc"
    d.mkdir(parents=True, exist_ok=True)
    cases = []
    p = d / "utf8bom.log"
    p.write_bytes(b"\xef\xbb\xbf" + txt.encode("utf-8"))
    cases.append(("utf8-bom-crlf", p, "utf-8", 0))
    p = d / "utf16.log"
    p.write_bytes(b"\xff\xfe" + txt.replace("\r\n", "\n").encode("utf-16-le"))
    cases.append(("utf16-bom-lf", p, "utf-16", 0))
    p = d / "gbk_cr.log"
    p.write_bytes(txt.replace("\r\n", "\r").encode("gb18030"))
    cases.append(("gb18030-cr-only", p, "gb18030", 0))
    p = d / "badbytes.log"
    raw = txt.encode("utf-8")
    raw = raw.replace(b"[Memory] noise line ascii 1", b"[Memory] noise \xff bad byte")
    p.write_bytes(raw)
    cases.append(("bad-bytes-replace", p, "utf-8-replace", 1))
    for nm, path, exp_enc, exp_repl in cases:
        r = alb.parse_log_file(path)  # prefix=None → auto
        eq(nm + ".encoding", r["encoding"], exp_enc)
        eq(nm + ".replacement_chars", r["replacement_chars"], exp_repl)
        eq(nm + ".prefix/status/result", (r["prefix"], r["status"], r["result_seen"], r["result"]["card"] if r["result"] else None), ("ATOM_SYN", "RESULT", True, "SYN"))
        eq(nm + ".countersAfter", r["counters_after"], {"executions": 1, "applied": 0, "stunned": 0, "buffed": 1, "steps": 2, "declined": 0, "drift": 0})
        eq(nm + ".target name 中文/空格", (r["def"]["name"], r["result"]["targetBefore"]["name"]), ("合成 战术卡", "Boss Zagstruk"))
        eq(nm + ".atom events text kept", [(a["event_id"], a["engine"], a["card"]) for a in r["atom_events"]], [("E1", "AddStats", "SYN"), ("E2", "AddTrait", "OTHER")])
        if exp_repl:
            check(nm + ".warn replacement", any("解码替换字符" in w for w in r["warnings"]), str(r["warnings"]))
        else:
            eq(nm + ".warnings", r["warnings"], [])
        if nm == "gb18030-cr-only":
            eq(nm + ".lines", (r["end"]["fixture"], r["begin"]["fixture"]), ("ATOM_SYN", "ATOM_SYN"))


# ============================================================================ A3 CLI replay-log

def test_cli_replay(out):
    print("\n=== A3. CLI --replay-log 离线模式 ===")
    d = out / "replay"
    rc, so, se = run_cli(["run", "--replay-log", str(LOGS / "S495d_ATOM_ASH45.log"), "--out", str(d / "ash45"),
                          "--expect-result", "yes", "--expect-counters", "executions=1,applied=1,stunned=1,buffed=0,steps=2,declined=0,drift=0"])
    eq("replay ash45 rc", rc, 0)
    eq("replay ash45 stdout RUN verdict", "verdict=PASS" in so and "status=RESULT" in so, True)
    jp, mp = d / "ash45/summary.json", d / "ash45/summary.md"
    check("replay ash45 files", jp.is_file() and mp.is_file())
    j = json.loads(jp.read_text(encoding="utf-8"))
    eq("replay ash45 meta.mode", j["meta"]["mode"], "replay-log")
    eq("replay ash45 rc None verdict PASS", (j["scenarios"][0]["rc"], j["scenarios"][0]["verdict"], j["scenarios"][0]["log_md5"]), (None, "PASS", alb.sha_md5_file(LOGS / "S495d_ATOM_ASH45.log")["md5"]))
    rc, so, se = run_cli(["run", "--replay-log", str(LOGS / "S495f_ATOM_BL73.log"), "--out", str(d / "bl73"),
                          "--expect-result", "yes", "--expect-counters", "executions=1,applied=1,stunned=1,buffed=0,steps=2,declined=0,drift=0"])
    eq("replay bl73 rc", rc, 0)
    j = json.loads((d / "bl73/summary.json").read_text(encoding="utf-8"))
    eq("replay bl73 target/count", (j["scenarios"][0]["result"]["targetAfter"]["hp"], len(j["scenarios"][0]["atom_events"]), j["scenarios"][0]["verdict"]), ("1/3", 5, "PASS"))
    rc, so, se = run_cli(["run", "--replay-log", str(LOGS / "S495f_ATOM_BL73.log"), "--out", str(d / "bl73_bad"),
                          "--expect-counters" if False else "--expect-counters", "executions=2"])
    eq("replay mismatch rc=1", rc, 1)
    eq("replay mismatch stdout FAIL", "verdict=FAIL" in so, True)
    rc, so, se = run_cli(["run", "--replay-log", str(LOGS / "no_such_file.log"), "--prefix", "ATOM_X", "--out", str(d / "nol")])
    eq("replay missing log rc=1 FAIL/NO_LOG", (rc, "status=NO_LOG" in so, "verdict=FAIL" in so), (1, True, True))


# ============================================================================ B manifest

def write_fake_manifests(out):
    d = out / "manifests"
    d.mkdir(parents=True, exist_ok=True)
    header = "name\tfixture\tprefix\tcard\texpect_result\texpect_counters\twfquit\ttimeout_s\tenv\textra_args\tnotes\n"
    rows = [
        "fake_ok\tATOM_FAKE\tATOM_FAKE\tFAKE\tyes\texecutions=1,applied=0,stunned=0,buffed=2,steps=2,declined=0,drift=0\t\t120\tEXTRA_FLAG=from_manifest\t\tUTF-8 正常 RESULT+原子事件\n",
        "fake_gbk\tFAKE_GBK\tFAKE_GBK\t\tyes\texecutions=1,buffed=2,steps=2,declined=0\t\t120\t\t\tGB18030+CR混合行尾\n",
        "fake_nofire\tFAKE_NOFIRE\tFAKE_NOFIRE\t\tno\texecutions=0,buffed=0,steps=0,declined=0,drift=0\t\t120\t\t\tNOT_HIT：无 RESULT 计数全0\n",
        "fake_nat\t-\t\t*\tauto\t\t\t120\t\t\t自然局对照：不设 fixture，INFO\n",
    ]
    b1 = d / "batch1.tsv"
    b1.write_text(header + "".join(rows), encoding="utf-8", newline="\n")
    b2 = {
        "defaults": {"timeout_s": 120, "wfquit": "240"},
        "scenarios": [
            {"name": "fake_badrc", "fixture": "FAKE_BADRC", "expect_result": "yes", "expect_counters": "executions=1,buffed=2,steps=2", "notes": "rc=5：期望读到了但进程非零退出"},
            {"name": "fake_mismatch", "fixture": "ATOM_FAKE", "prefix": "ATOM_FAKE", "card": "FAKE", "expect_counters": "buffed=9", "owner": "extra-col-tolerated", "notes": "rc=0 但期望不符 → FAIL rc1"},
        ],
    }
    p2 = d / "batch2.json"
    p2.write_text(json.dumps(b2, ensure_ascii=False, indent=1), encoding="utf-8", newline="\n")
    b3 = d / "batch3_hang.tsv"
    b3.write_text(header + "fake_hang\tFAKE_HANG\tFAKE_HANG\t\tno\t\t\t1\tFAKE_HANG_SECS=4\t\t超时杀进程\n", encoding="utf-8", newline="\n")
    bad = d / "bad_nofixture.tsv"
    bad.write_text("name\tfixture\nonlyname\t\n", encoding="utf-8", newline="\n")
    return b1, p2, b3, bad


def test_manifest_loading(b1, p2, b3, bad):
    print("\n=== B1. manifest 解析（TSV / JSON / 默认值 / 报错）===")
    s = alb.load_manifest(b1)
    eq("TSV rows", [x["name"] for x in s], ["fake_ok", "fake_gbk", "fake_nofire", "fake_nat"])
    a = s[0]
    eq("TSV fake_ok normalized", (a["fixture"], a["prefix"], a["cards"], a["expected"], a["wfquit"], a["timeout_s"], a["env"], a["extra_args"]), ("ATOM_FAKE", "ATOM_FAKE", ["FAKE"], {"result": True, "counters": {"executions": 1, "applied": 0, "stunned": 0, "buffed": 2, "steps": 2, "declined": 0, "drift": 0}}, "240", 120.0, {"EXTRA_FLAG": "from_manifest"}, []))
    check("TSV notes utf8 kept", "UTF-8" in a["notes"] and "原子事件" in a["notes"], a["notes"])
    eq("TSV empty cells fall back (wfquit 240/prefix)", (s[1]["wfquit"], s[1]["prefix"], s[1]["cards"]), ("240", "FAKE_GBK", []))
    eq("TSV expect_result no", s[2]["expected"]["result"], False)
    eq("TSV natural scenario", (s[3]["fixture"], s[3]["prefix"], s[3]["cards"], s[3]["expected"]["result"], s[3]["notes"]), ("-", "", [], None, "自然局对照：不设 fixture，INFO"))
    j = alb.load_manifest(p2)
    eq("JSON rows/defaults", [(x["name"], x["wfquit"], x["timeout_s"]) for x in j], [("fake_badrc", "240", 120.0), ("fake_mismatch", "240", 120.0)])
    eq("JSON badrc defaults prefix/cards/expect", (j[0]["prefix"], j[0]["cards"], j[0]["expected"]["result"], j[0]["expected"]["counters"]), ("FAKE_BADRC", [], True, {"executions": 1, "buffed": 2, "steps": 2}))
    eq("JSON mismatch extras/expect", (j[1]["extras"].get("owner"), j[1]["expected"]["result"], j[1]["expected"]["counters"], j[1]["cards"]), ("extra-col-tolerated", None, {"buffed": 9}, ["FAKE"]))
    try:
        alb.load_manifest(bad)
        check("bad manifest raises", False, "no exception")
    except ValueError as e:
        check("bad manifest raises (缺 fixture)", "fixture" in str(e), str(e))
    eq("expect_result parse", [alb.parse_expect_result(x) for x in ("yes", "no", "auto", "", "*", None)], [True, False, None, None, None, None])
    eq("expect_counters parse", alb.parse_expect_counters("executions=1, buffed=2;steps=2"), {"executions": 1, "buffed": 2, "steps": 2})


# ============================================================================ B2 进程管线（假 Player 桩）

def test_fake_player_pipeline(out, fake, b1, p2, b3, bad):
    print("\n=== B2. 运行器回归（fake_player 自测桩；不是真实游戏）===")
    if not fake or not Path(fake).is_file():
        skip("fake player pipeline", "缺自测桩 %s" % fake)
        return
    fake = Path(fake).resolve()
    stale_env = {"WF_AUTODRIVE_TEST_ENV": "stale_dummy", "WF_AUTODRIVE_TEST_FIXTURE": "STALE_FIXTURE", "WF_AUTODRIVE_TEST_ENV_SEAT": "1"}

    # -- dry-run：不启动、不建目录
    dry_root = out / "dry_never_created"
    if dry_root.exists():
        shutil.rmtree(dry_root)
    rc, so, se = run_cli(["run", "--manifest", str(b1), "--player", str(fake), "--root", str(dry_root), "--dry-run"])
    eq("dry-run rc0", rc, 0)
    check("dry-run lists 4 scenarios, no process", "[dry-run 1/4] name=fake_ok" in so and "[dry-run 4/4] name=fake_nat" in so and "DRY-RUN" in so, so[:300])
    eq("dry-run created nothing", dry_root.exists(), False)

    # ---- batch1：正常/GBK/NOT_HIT/自然局
    root1 = out / "run1"
    if root1.exists():
        shutil.rmtree(root1)
    t0 = time.time()
    rc, so, se = run_cli(["run", "--manifest", str(b1), "--player", str(fake), "--root", str(root1)], env_extra=stale_env)
    wall = time.time() - t0
    eq("batch1 rc0", rc, 0)
    eq("batch1 stderr empty", se.strip(), "")
    run_lines = [l for l in so.splitlines() if l.startswith("RUN ")]
    eq("batch1 4 RUN status lines", len(run_lines), 4)
    check("batch1 status line fields fake_ok", all(k in run_lines[0] for k in ("RUN fake_ok fx=ATOM_FAKE rc=0 elapsed=", "log=", "trace=", "size=27", "result=yes", "status=RESULT", "verdict=PASS")), run_lines[0])
    eq("batch1 BATCH line", "ran=4/4 result_seen=2 pass=3 fail=0 info=1 rc=0" in so, True)
    check("batch1 BATCH elapsed sane (<60s)", "elapsed=" in so and wall < 60, "wall=%.1fs" % wall)
    jp, mp = root1 / "summary.json", root1 / "summary.md"
    check("batch1 summary files", jp.is_file() and mp.is_file())
    j = json.loads(jp.read_text(encoding="utf-8"))
    meta = j["meta"]
    eq("run meta", (meta["mode"], meta["root"], meta["player"]), ("run", root1.resolve().as_posix(), fake.as_posix()))
    check("run meta player exe md5", isinstance(meta["player_info"]["md5"], str) and len(meta["player_info"]["md5"]) == 32, str(meta["player_info"]))
    S = {r["name"]: r for r in j["scenarios"]}
    eq("run order", list(S.keys()), ["fake_ok", "fake_gbk", "fake_nofire", "fake_nat"])

    r = S["fake_ok"]
    eq("fake_ok rc/elapsed/timed_out", (r["rc"], isinstance(r["elapsed_s"], float) and r["elapsed_s"] >= 0, r["timed_out"]), (0, True, False))
    eq("fake_ok status/verdict/result", (r["status"], r["verdict"], r["result_seen"], r["failures"]), ("RESULT", "PASS", True, []))
    eq("fake_ok result fields", (r["result"]["card"], r["result"]["playCode"], r["result"]["energy"], r["result"]["targetBefore"]["hp"], r["result"]["targetAfter"]["hp"], r["result"]["targetAfter"]["stun"]), ("FC1", 0, "20→17", "33/35", "30/35", 1))
    eq("fake_ok counters", (r["counters_before"], r["counters_after"], r["counters_delta"]["buffed"]), (ZERO7, {"executions": 1, "applied": 0, "stunned": 0, "buffed": 2, "steps": 2, "declined": 0, "drift": 0}, 2))
    eq("fake_ok atom events", [(a["event_id"], a["engine"], a["card"], a["phase"]) for a in r["atom_events"]], [("E1", "AddStats", "FAKE", "step0"), ("E2", "AddStats+AddTrait", "FAKE", "tactic")])
    eq("fake_ok atom E2 counters", r["atom_events"][1]["counters"], {"executions": 1, "applied": 0, "stunned": 0, "buffed": 2, "steps": 2, "declined": 0})
    eq("fake_ok trace size/lines", (r["trace_bytes"], r["trace_lines"], Path(r["trace"]).stat().st_size), (27, 3, 27))
    check("fake_ok log file + md5", Path(r["log"]).is_file() and r["log_bytes"] == Path(r["log"]).stat().st_size and len(r["log_md5"]) == 32, str(r.get("log_bytes")))
    check("fake_ok stdout saved separately", "FAKE-PLAYER stdout noise for ATOM_FAKE" in Path(r["stdout_log"]).read_text(encoding="utf-8", errors="replace") and "中文" in Path(r["stdout_log"]).read_text(encoding="utf-8", errors="replace"))
    check("fake_ok log has no stdout noise", "FAKE-PLAYER stdout noise" not in Path(r["log"]).read_text(encoding="utf-8", errors="replace"))
    eq("fake_ok wfquit default 240 in argv", (r["argv"][r["argv"].index("-wfquit") + 1], r["argv"][r["argv"].index("-wfscene") + 1], "-wfdrive" in r["argv"]), ("240", "Battle", True))
    # 环境隔离证据（桩写进 iso 根）
    se_ = json.loads((root1 / "iso_fake_ok/stub_env.json").read_text(encoding="utf-8"))
    eq("env: fixture set", se_["fixture"], "ATOM_FAKE")
    eq("env: stale WF_AUTODRIVE_TEST_ENV popped", se_["WF_AUTODRIVE_TEST_ENV"], None)
    eq("env: manifest env applied", se_["EXTRA_FLAG"], "from_manifest")
    eq("env: iso root passed", Path(se_["iso"]).resolve(), (root1 / "iso_fake_ok").resolve())
    eq("env: trace dir passed", Path(se_["rt"]).resolve(), (root1 / "rt_fake_ok").resolve())
    eq("env: logFile passed", Path(se_["log"]).resolve(), (root1 / "logs/fake_ok.log").resolve())
    eq("env: shot passed", Path(se_["shot"]).resolve(), (root1 / "shots/fake_ok/x.png").resolve())
    check("env: shot file created by stub", (root1 / "shots/fake_ok/x.png").is_file())
    eq("env: cwd = player dir", Path(se_["cwd"]).resolve(), fake.parent.resolve())
    isos = []
    for nm in ("fake_ok", "fake_gbk", "fake_nofire", "fake_nat"):
        e = json.loads((root1 / ("iso_" + nm) / "stub_env.json").read_text(encoding="utf-8"))
        isos.append(Path(e["iso"]).resolve())
    eq("env: each scenario its own fresh iso root", len(set(isos)), 4)
    eq("env: natural run sets no fixture env", json.loads((root1 / "iso_fake_nat/stub_env.json").read_text(encoding="utf-8"))["fixture"], "")

    r = S["fake_gbk"]
    eq("fake_gbk encoding/result/verdict", (r["encoding"], r["replacement_chars"], r["result_seen"], r["verdict"], r["failures"]), ("gb18030", 0, True, "PASS", []))
    eq("fake_gbk utf8-decoded Chinese fields", (r["def"]["name"], r["result"]["targetBefore"]["name"], r["counters_after"]["buffed"]), ("Fake Card", "Boss Zagstruk", 2))
    eq("fake_gbk atom cards (prefix non-ATOM → no filter)", [a["card"] for a in r["atom_events"]], ["GBK", "GBK"])
    r = S["fake_nofire"]
    eq("fake_nofire NOT_HIT/PASS", (r["status"], r["verdict"], r["result_seen"], r["failures"], r["atom_events"]), ("NOT_HIT", "PASS", False, [], []))
    eq("fake_nofire counters zero from countersNow", (r["counters_after"], r["counters_delta"], r["counters_after_key"]), (ZERO7, ZERO7, "countersNow@NOT_HIT"))
    eq("fake_nofire after_play fields", (r["after_play"]["fields"]["code"], r["after_play"]["fields"]["landedSlot"], r["after_play"]["fields"]["faceDown"], r["after_play"]["fields"]["hasAmbush"]), (0, 3, True, True))
    check("fake_nofire not_hit raw", r["not_hit"] is not None and "环境未命中" in r["not_hit"]["raw"] or "这次伏击不结算" in r["not_hit"]["raw"], str(r["not_hit"]["label"] if r["not_hit"] else None))
    r = S["fake_nat"]
    eq("fake_nat NATURAL/INFO", (r["status"], r["verdict"], r["result_seen"], r["warnings"], r["failures"]), ("NATURAL", "INFO", False, [], []))
    check("fake_nat BEGIN-less END parsed", r["end"] is not None and r["end"]["fixture"] == "NATURAL", str(r["end"]))
    # summary.md 自检
    md = mp.read_text(encoding="utf-8")
    ok, detail = md_tables_ok(md)
    check("summary.md markdown tables consistent (%s)" % detail, ok)
    for needle in ("| fake_ok | ATOM_FAKE | FAKE | 0 |", "### fake_ok — RESULT（PASS）", "### fake_gbk — RESULT（PASS）", "### fake_nofire — NOT_HIT（PASS）", "原子事件 2 条", "计数 Δ = executions +1 applied +0 stunned +0 buffed +2 steps +2 declined +0 drift +0", "RESULT 原文: `ATOM_FAKE_RESULT"):
        check("summary.md contains %r" % needle[:46], needle in md, "")
    check("summary.md CRLF-free/LF", "\r" not in md)

    # ---- 每次新隔离根：预埋陈旧文件必须消失；CLI --env 覆盖 manifest env
    root_f = out / "run_fresh"
    if root_f.exists():
        shutil.rmtree(root_f)
    rc, so, se = run_cli(["run", "--manifest", str(b1), "--only", "fake_ok", "--player", str(fake), "--root", str(root_f)])
    eq("fresh first rc0 ran=1/1", (rc, "ran=1/1" in so), (0, True))
    (root_f / "iso_fake_ok/stale_marker.txt").write_text("old save", encoding="utf-8")
    (root_f / "rt_fake_ok/stale_marker.txt").write_text("old trace", encoding="utf-8")
    rc, so, se = run_cli(["run", "--manifest", str(b1), "--only", "fake_ok", "--player", str(fake), "--root", str(root_f), "--env", "EXTRA_FLAG=from_cli"])
    eq("fresh rerun rc0 ran=1/1", (rc, "ran=1/1 result_seen=1 pass=1 fail=0 info=0 rc=0" in so), (0, True))
    eq("fresh rerun wiped old iso/rt", ((root_f / "iso_fake_ok/stale_marker.txt").exists(), (root_f / "rt_fake_ok/stale_marker.txt").exists()), (False, False))
    eq("fresh rerun stub env re-created", (root_f / "iso_fake_ok/stub_env.json").is_file(), True)
    se2 = json.loads((root_f / "iso_fake_ok/stub_env.json").read_text(encoding="utf-8"))
    eq("CLI --env overrides manifest env", se2["EXTRA_FLAG"], "from_cli")
    j2 = json.loads((root_f / "summary.json").read_text(encoding="utf-8"))
    eq("--only writes only selected", [x["name"] for x in j2["scenarios"]], ["fake_ok"])
    eq("summary meta manifest abs", Path(j2["meta"]["manifest"]).resolve(), b1.resolve())

    # ---- batch2 JSON：rc≠0 / 期望不符 → FAIL；退出码 3 / 1
    root2 = out / "run2"
    if root2.exists():
        shutil.rmtree(root2)
    rc, so, se = run_cli(["run", "--manifest", str(p2), "--player", str(fake), "--root", str(root2)])
    eq("batch2 rc3 (io bad)", rc, 3)
    eq("batch2 BATCH fail=2 rc=3", "ran=2/2 result_seen=2 pass=0 fail=2 info=0 rc=3" in so, True)
    j = json.loads((root2 / "summary.json").read_text(encoding="utf-8"))
    S = {r["name"]: r for r in j["scenarios"]}
    r = S["fake_badrc"]
    eq("badrc: rc=5 recorded, expectations parsed", (r["rc"], r["result_seen"], r["status"], r["counters_after"]["buffed"], r["atom_events"][0]["card"]), (5, True, "RESULT", 2, "BADRC"))
    eq("badrc verdict FAIL reason rc", (r["verdict"], r["failures"]), ("FAIL", ["rc=5≠0"]))
    r = S["fake_mismatch"]
    eq("mismatch: rc0 result seen but expect buffed=9", (r["rc"], r["result_seen"], r["verdict"], r["failures"]), (0, True, "FAIL", ["buffed=2（期望 9）"]))
    root3 = out / "run3"
    if root3.exists():
        shutil.rmtree(root3)
    rc, so, se = run_cli(["run", "--manifest", str(p2), "--only", "fake_mismatch", "--player", str(fake), "--root", str(root3)])
    eq("only mismatch → rc1", (rc, "ran=1/1 result_seen=1 pass=0 fail=1 info=0 rc=1" in so), (1, True))
    root4 = out / "run4"
    if root4.exists():
        shutil.rmtree(root4)
    rc, so, se = run_cli(["run", "--manifest", str(p2), "--only", "fake_badrc", "--player", str(fake), "--root", str(root4)])
    eq("only badrc → rc3", (rc, "rc=3" in so), (3, True))
    rc, so, se = run_cli(["run", "--manifest", str(p2), "--only", "nope", "--player", str(fake), "--root", str(root4)])
    eq("--only unknown → rc2 + stderr lists names", (rc, "nope" in se and "fake_badrc" in se), (2, True))
    rc, so, se = run_cli(["run", "--manifest", str(bad), "--player", str(fake), "--root", str(root4)])
    eq("bad manifest CLI → rc2", rc, 2)

    # ---- 超时：杀进程、TIMEOUT、继续后续（单场景）
    root5 = out / "run5"
    if root5.exists():
        shutil.rmtree(root5)
    t0 = time.time()
    rc, so, se = run_cli(["run", "--manifest", str(b3), "--player", str(fake), "--root", str(root5)])
    el = time.time() - t0
    eq("hang rc3", rc, 3)
    check("hang rc=TIMEOUT on status line", "RUN fake_hang fx=FAKE_HANG rc=TIMEOUT elapsed=" in so and "status=NO_RESULT" in so and "verdict=FAIL" in so, so[:400])
    check("hang killed near timeout (%.1fs)" % el, 0.8 <= el < 12.0, "elapsed %.2fs" % el)
    j = json.loads((root5 / "summary.json").read_text(encoding="utf-8"))
    r = j["scenarios"][0]
    eq("hang record", (r["timed_out"], r["rc"], r["verdict"], r["failures"], r["begin"]["fixture"], r["status"]), (True, None, "FAIL", ["TIMEOUT"], "FAKE_HANG", "NO_RESULT"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=str(DEFAULT_OUT))
    ap.add_argument("--fake-player", default=str(DEFAULT_FAKE))
    ns = ap.parse_args()
    out = Path(ns.out).resolve()
    if out.exists():
        shutil.rmtree(out)
    out.mkdir(parents=True, exist_ok=True)
    print("atomkit selftest · atom_l2_batch.py %s · out=%s · python=%s" % (alb.VERSION, out.as_posix(), sys.version.split()[0]))
    test_real_logs()
    test_encoding_and_filters(out)
    test_cli_replay(out)
    b1, p2, b3, bad = write_fake_manifests(out)
    test_manifest_loading(b1, p2, b3, bad)
    test_fake_player_pipeline(out, ns.fake_player, b1, p2, b3, bad)
    print("\nSELFTEST PASS=%d FAIL=%d SKIP=%d" % (STATE["pass"], STATE["fail"], STATE["skip"]))
    if FAILS:
        print("FAILED: " + "; ".join(FAILS))
    return 0 if STATE["fail"] == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
