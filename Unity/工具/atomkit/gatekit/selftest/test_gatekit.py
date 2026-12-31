# -*- coding: utf-8 -*-
"""gatekit 自测（纯工具；net8 离屏编译 GateCore + 生成 facts；不跑 Unity/Player/游戏，不改产品/断言/truth/台账）。

用法: python -I -X utf8 d:/4/Unity/工具/atomkit/gatekit/selftest/test_gatekit.py [--out DIR]
做四件事：
  A. gategen --neg：两 lane 政策 + live truth → facts C# + canon 表 + NEG 矩阵；编译 net8 harness。
  B. 正例：真实 truth 8 卡 + 真实运行期投影（v7 rt/*.json 6 卡 + v8 探针落盘 SOR27/GSC69）→ 16/16 认领。
  C. 手写等价：解析产品源码手写 canon 常量（v7 12 串/targeted；v8 两形状 ability+逐行）逐字比；逐行事实比报告真值。
  D. NEG 对拍：把 B498/B499 手写 360 条漂移用例的变更表达式作用到同一真值上 → 原型结论 vs 产品真实 ownerprobe 日志 PASS 计数；
     再把 gatekit 自动生成的 NEG 矩阵（truth+runtime 每格一例）全部喂 harness，期望一律整卡拒绝（truth 零 Drift / runtime Drift）。
🔶 工具/原型（非原版）。
"""
from __future__ import annotations

import argparse
import copy
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
KIT = HERE.parent
REPO = HERE.parents[4]  # selftest → gatekit → atomkit → 工具 → Unity → repo
sys.path.insert(0, str(KIT)); sys.path.insert(0, str(HERE))
import gatelib as G  # noqa: E402
import negmatrix as NM  # noqa: E402
import product_negs as PN  # noqa: E402
import rtnorm  # noqa: E402

ST = {"pass": 0, "fail": 0}
FAILS = []
SNAP = REPO / "_tmp_view/s496_agents/method_gate/snap"
LOG = {"v7": REPO / "_tmp_view/s495_agents/atom_v7/b498_final_verbose.txt", "v8": REPO / "_tmp_view/s496_agents/atom_v8/b499_final_verbose.txt"}


def check(name, cond, detail=""):
    if cond:
        ST["pass"] += 1
        print("PASS  %s" % name)
    else:
        ST["fail"] += 1
        FAILS.append(name)
        print("FAIL  %s  %s" % (name, str(detail)[:300]))
    return cond


def bulk(name, results, detail=""):
    """results: list[(ok:bool, item)]；逐条计数 PASS/FAIL，输出一行摘要 + 失败样例。"""
    ok = [x for x in results if x[0]]
    bad = [x for x in results if not x[0]]
    ST["pass"] += len(ok); ST["fail"] += len(bad)
    for x in bad[:8]:
        FAILS.append("%s:%s" % (name, x[1]))
    print("%s  [bulk %d/%d] %s%s" % ("PASS" if not bad else "FAIL", len(ok), len(results), name, ("  " + detail if detail else "")))
    if bad:
        print("      first failures: %s" % [(str(x[1]), str(x[0])[:160]) for x in bad[:5]])
    return len(bad) == 0


def run(cmd, cwd=None):
    return subprocess.run(cmd, cwd=str(cwd) if cwd else None, capture_output=True, text=True, encoding="utf-8", errors="replace")


def md5(p):
    return hashlib.md5(Path(p).read_bytes()).hexdigest()


def load_results(path):
    d = json.loads(Path(path).read_text(encoding="utf-8"))
    return {x["id"]: x for x in d["truth"]}, {x["id"]: x for x in d["runtime"]}


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=str(REPO / "_tmp_view/s496_agents/method_gate/selftest_out"))
    ns = ap.parse_args(argv)
    out = Path(ns.out).resolve()
    if out.exists():
        shutil.rmtree(out)
    out.mkdir(parents=True)
    T0 = time.time()
    print("gatekit selftest v%s · repo=%s · out=%s" % (G.VERSION, REPO.as_posix(), out.as_posix()))
    gen = out / "gen"
    env = dict(os.environ, PYTHONIOENCODING="utf-8")

    # ── A. 生成 facts + NEG 矩阵 + 编译 harness ──────────────────────────────────────────────
    p = run([sys.executable, "-I", "-X", "utf8", str(KIT / "gategen.py"), "--out", str(gen), "--neg"])
    print("---- gategen ----\n" + p.stdout.strip() + (("\n" + p.stderr) if p.stderr else ""))
    check("gategen rc0", p.returncode == 0, p.stderr)
    gsum = json.loads((gen / "gen_summary.json").read_text(encoding="utf-8"))
    by_cls = {x["class"]: x for x in gsum["lanes"]}
    lanes, facts = {}, {}
    for cls in ("v7", "v8"):
        lp = [x for x in sorted((KIT / "lanes").glob("*.lane")) if G.parse_lane(x)["cls"] == cls][0]
        lanes[cls] = G.parse_lane(lp)
        facts[cls] = json.loads((gen / ("lane_facts_%s.json" % cls)).read_text(encoding="utf-8"))
    check("generated v7 facts 64 lines / v8 35 lines", (by_cls["v7"]["facts_cs_lines"], by_cls["v8"]["facts_cs_lines"]) == (64, 35), by_cls)
    check("generated NEG counts v7 truth6030 runtime1266 · v8 truth2348 runtime516", [(x["neg_counts"]["truth"], x["neg_counts"]["runtime"]) for x in gsum["lanes"]] == [(6030, 1266), (2348, 516)], gsum)
    build = out / "harness_build"
    build.mkdir()
    for src, dst in [(HERE / "harness/Inputs.cs", "Inputs.cs"), (HERE / "harness/Program.cs", "Program.cs"), (HERE / "harness/GateHarness.csproj", "GateHarness.csproj"), (KIT / "cs/GateCore.cs", "GateCore.cs"),
                     (gen / "gate_facts_v7.g.cs", "gate_facts_v7.g.cs"), (gen / "gate_facts_v8.g.cs", "gate_facts_v8.g.cs"), (gen / "gate_registry.g.cs", "gate_registry.g.cs")]:
        shutil.copyfile(src, build / dst)
    b = run(["dotnet", "build", "-v", "q", "--nologo"], cwd=build)
    print("---- dotnet build GateHarness (net8, 0 deps) ----\n" + "\n".join(x for x in (b.stdout + b.stderr).splitlines() if x.strip())[-400:])
    check("net8 harness build rc0", b.returncode == 0, b.stdout + b.stderr)
    dll = build / "bin/Debug/net8.0/GateHarness.dll"
    check("harness dll exists", dll.exists(), dll)

    def run_jobs(name, jobs):
        jp = out / (name + "_jobs.json"); rp = out / (name + "_results.json")
        jp.write_text(json.dumps(jobs, ensure_ascii=False), encoding="utf-8")
        r = run(["dotnet", str(dll), str(jp), str(rp)])
        if r.returncode != 0:
            raise RuntimeError("harness failed %s: %s %s" % (name, r.stdout, r.stderr[:800]))
        print("   harness[%s] %s" % (name, r.stdout.strip()))
        return load_results(rp), rp, jp

    gt = G.load_gt(REPO); truth = G.load_truth(REPO); tidx = G.truth_index(truth)
    entry_of = {(cls, c["card"]): c["ordinal"] for cls in facts for c in facts[cls]["entries"]}

    # ── B. 正例：真实 truth + 真实运行期投影 ────────────────────────────────────────────────
    tv, rv = [], []
    for cls in ("v7", "v8"):
        lane = lanes[cls]
        models = rtnorm.load_v7_models(REPO, facts[cls]) if cls == "v7" else rtnorm.load_v8_models(REPO)
        for c in facts[cls]["entries"]:
            tc = copy.deepcopy(tidx[c["card"]])
            kw = G.TRIGGER_KEYWORDS.get(c["trigger"], "") if lane["keywordBound"] else ""
            tv.append({"id": "pos.truth.%s.%s" % (cls, c["card"]), "lane": lane["name"], "truth": tc, "canonAbility": c["abilityCanon"], "canonLogic": c["logicCanons"], "kw": kw})
            if c["card"] in models:
                rv.append({"id": "pos.rt.%s.%s" % (cls, c["card"]), "lane": lane["name"], "entry": c["ordinal"], "runtime": models[c["card"]]})
            else:
                rv.append({"id": "pos.rt.%s.%s.MISSING" % (cls, c["card"]), "lane": lane["name"], "entry": -1, "runtime": {}})
    (Tres, Rres), rp, jp = run_jobs("positive", {"truth": tv, "runtime": rv})
    bulk("positive truth real DTO accepted (v7 6 + v8 2)", [(Tres[j["id"]]["ok"] and not Tres[j["id"]]["drift"], j["id"]) for j in tv])
    bulk("positive runtime real projection accepted (v7 rt/*.json 6 + v8 probe 2)", [(Rres[j["id"]]["ok"], j["id"] + ":" + Rres[j["id"]]["reason"]) for j in rv])

    # 逐行事实 vs 报告真值（v7 REPORT §4 DATA；v8 REPORT §1/§6）
    def rowfacts(cls, cid):
        x = Tres["pos.truth.%s.%s" % (cls, cid)]
        return x["kinds"], x["expiries"], x["traits"], x["traitValues"], x["shapes"]
    exp_v7 = {"DA50": ([1, 3], [1, 1], [0, 350], [0, 1], [1, 1]), "GOF101": ([1, 3], [1, 0], [0, 1240], [0, 0], [3, 4]), "SAU44": ([1, 1], [1, 1], [0, 0], [0, 0], [1, 2]),
              "TAU43": ([3, 1], [2, 2], [980, 0], [0, 0], [0, 0]), "TAU74": ([1, 3], [1, 0], [0, 460], [0, 0], [0, 5]), "e01e8e933ad574b44bce5473ae486667": ([1, 3], [2, 2], [0, 310], [0, 0], [0, 0])}
    exp_v8 = {"SOR27": ([3, 3], [0, 0], [460, 350], [0, 2], [0, 0]), "GSC69": ([3, 3, 3], [1, 1, 1], [460, 350, 930], [0, 2, 0], [0, 0, 0])}
    for cls, ex in (("v7", exp_v7), ("v8", exp_v8)):
        bulk("%s generated row facts == report truth (kinds/expiries/traits/traitValues/shapes)" % cls, [(rowfacts(cls, cid) == tuple(v), "%s got=%s want=%s" % (cid, rowfacts(cls, cid), v)) for cid, v in ex.items()])
    # 形状名 = 产品手写常量名（v7 六形状 / v8 ta20_self_ca40_buffSelf）
    shape_names = [r["shape_name"] for cls in ("v7", "v8") for c in facts[cls]["cards"] for r in c["rows"]]
    want_shapes_v7 = ["ta10_friendly_hero_minions"] * 2 + ["ta90_friendly_hero_minions_trait1240", "ta90_friendly_hero_minions_trait1240_exclude"] + ["ta10_friendly_hero_minions", "ta10_friendly_hero_minions_trait680"] + ["ta30_chosen"] * 2 + ["ta30_chosen", "ta90_friendly_minions_kw5"] + ["ta30_chosen"] * 2
    check("generated shape names == product handwritten shape constants", shape_names == want_shapes_v7 + ["ta20_self_ca40_buffSelf"] * 5, shape_names)

    # ── C. 手写 canon 常量逐字等价 ─────────────────────────────────────────────────────────
    src = (SNAP / "AtomEngine_live.cs").read_text(encoding="utf-8-sig").replace("\r\n", "\n")
    check("frozen AtomEngine snapshot md5 34a920cc… (v7 region untouched by v8)", md5(SNAP / "AtomEngine_live.cs") == "34a920ccc1f5aacfb4a147bb7a00b796", md5(SNAP / "AtomEngine_live.cs"))
    lines = src.split("\n")
    st = next(i for i, l in enumerate(lines) if "_atomBuffOnlyTimedCanonPairs =" in l)
    en = next(i for i in range(st, st + 80) if lines[i].strip() == "};")
    hw_v7_pairs = []
    for l in lines[st:en + 1]:
        m = re.match(r'^\s+"(.*)",\s*$', l)
        if m:
            hw_v7_pairs.append(m.group(1).replace('\\"', '"').replace("\\\\", "\\"))
    mrow = next(l for l in lines[st:en + 4] if "_atomBuffOnlyTimedPairTargeted" in l)
    hw_targeted = [int(x) for x in re.search(r"\{\s*([0-9,\s]+)\s*\}", mrow).group(1).split(",")]
    gen_pairs = [s for e in facts["v7"]["entries"] for s in e["logicCanons"]]
    gen_targeted = [e["targeted"] for e in facts["v7"]["entries"]]
    check("v7 handwritten canon strings parsed = 12", len(hw_v7_pairs) == 12, len(hw_v7_pairs))
    bulk("v7 canon fixed snapshot string-for-string == handwritten _atomBuffOnlyTimedCanonPairs (12/12)", [(a == b, "%d gen=%r hw=%r" % (i, a, b)) for i, (a, b) in enumerate(zip(gen_pairs, hw_v7_pairs))])
    check("v7 generated targeted vector == handwritten _atomBuffOnlyTimedPairTargeted {0,1,0,1,1,1}", gen_targeted == hw_targeted == [0, 1, 0, 1, 1, 1], (gen_targeted, hw_targeted))
    check("v7 generated row-count/ordinal order == handwritten pairs", [len(e["logicCanons"]) for e in facts["v7"]["entries"]] == [2] * 6)
    # v8：手写 AtomUnitAddTraitCanonShape[]（Trigger/AbilityContext/AbilityCanon/LogicCanons）
    st8 = next(i for i, l in enumerate(lines) if "_atomUnitAddTraitCanonShapes =" in l)
    en8 = next(i for i in range(st8, st8 + 60) if lines[i].strip() == "};")
    block8 = "\n".join(lines[st8:en8 + 1])
    hw_shapes = []
    for m in re.finditer(r'new AtomUnitAddTraitCanonShape\s*\{\s*Trigger = (\d+), AbilityContext = (\d+), AbilityCanon = "([^"]*)",\s*LogicCanons = new\[\]\s*\{(.*?)\},\s*\},', block8, re.DOTALL):
        hw_shapes.append((int(m.group(1)), int(m.group(2)), m.group(3), re.findall(r'"([^"]*)"', m.group(4))))
    gen_shapes = [(e["trigger"], e["abilityContext"], e["abilityCanon"], e["logicCanons"]) for e in facts["v8"]["entries"]]
    check("v8 handwritten canon shapes parsed = 2 (2 rows + 3 rows)", len(hw_shapes) == 2 and [len(x[3]) for x in hw_shapes] == [2, 3], hw_shapes)
    bulk("v8 canon fixed snapshot == handwritten _atomUnitAddTraitCanonShapes (ability canon + all 5 logic canons + trigger/ctx)", [(a == b, "%d gen=%r hw=%r" % (i, a, b)) for i, (a, b) in enumerate(zip(gen_shapes, hw_shapes))])

    # ── D1. 手写 NEG 漂移用例 × 真实产品日志 对拍 ─────────────────────────────────────────
    models = {"v7": rtnorm.load_v7_models(REPO, facts["v7"]), "v8": rtnorm.load_v8_models(REPO)}
    jobs_t, jobs_r, manual = [], [], []
    for cls, snap in (("v7", "B498_snap.cs"), ("v8", "B499_snap.cs")):
        lsrc = (SNAP / snap).read_text(encoding="utf-8-sig")
        for c in PN.parse_runtime_cases(lsrc, lanes[cls]):
            mut, touched = PN.apply_runtime(models[cls][c["card"]], c["mutate"])
            jobs_r.append({"id": "manual.rt.%s.%s" % (cls, c["name"]), "lane": lanes[cls]["name"], "entry": entry_of[(cls, c["card"])], "runtime": mut})
            manual.append((cls, "runtime", c["name"], c["card"], touched))
        for c in PN.parse_truth_cases(lsrc, lanes[cls]):
            mut, touched = PN.apply_truth(tidx[c["card"]], c["mutate"])
            ab = mut["abilities"][0]
            jobs_t.append({"id": "manual.td.%s.%s" % (cls, c["name"]), "lane": lanes[cls]["name"], "truth": mut, "canonAbility": gt.canon_ability(ab), "canonLogic": [gt.canon_logic(x) for x in ab["logic"]], "kw": c["kw"]})
            manual.append((cls, "truth", c["name"], c["card"], touched))
        # 快照 md5 固定
    check("B498 snapshot md5 e361be15… (committed v7 assert)", md5(SNAP / "B498_snap.cs") == "e361be15e81fc21b0bc3213af3fcf9d5")
    check("B499 snapshot md5 902bd18b… (v8 delivery assert; frozen before alias_fix edits)", md5(SNAP / "B499_snap.cs") == "902bd18bbbee2750622d689024a7b655")
    check("parsed handwritten drift cases: v7 rt78+td78 · v8 rt93+td111 = 360", Counter((x[0], x[1]) for x in manual) == Counter({("v7", "runtime"): 78, ("v7", "truth"): 78, ("v8", "runtime"): 93, ("v8", "truth"): 111}), Counter((x[0], x[1]) for x in manual))
    (MT, MR), mrp, mjp = run_jobs("manual_negs", {"truth": jobs_t, "runtime": jobs_r})
    bulk("manual truth drift: prototype rejects silently (ok=False drift=False) like product", [(MT["manual.td.%s.%s" % (cls, n)]["ok"] is False and MT["manual.td.%s.%s" % (cls, n)]["drift"] is False, "%s/%s:%s" % (cls, n, MT["manual.td.%s.%s" % (cls, n)]["reason"])) for cls in ("v7", "v8") for n in [m[2] for m in manual if m[0] == cls and m[1] == "truth"]])
    bulk("manual runtime drift: prototype rejects with Drift=True like product", [(MR["manual.rt.%s.%s" % (cls, n)]["ok"] is False and MR["manual.rt.%s.%s" % (cls, n)]["drift"] is True, "%s/%s:%s" % (cls, n, MR["manual.rt.%s.%s" % (cls, n)]["reason"])) for cls in ("v7", "v8") for n in [m[2] for m in manual if m[0] == cls and m[1] == "runtime"]])
    # 产品真实日志：断言 PASS 计数 + drift 位 + 名称集合
    logstat = {}
    for cls, tag, exp in (("v7", "B498ATOMT", {"runtime": 78, "truth": 78}), ("v8", "B499ATOMUT", {"runtime": 93, "truth": 111})):
        ltext = LOG[cls].read_text(encoding="utf-8", errors="replace")
        lt = PN.parse_verbose_log(ltext, tag)
        main_r = [k for k in lt if k.startswith("neg.runtimeDrift.") and ".restored" not in k]
        main_t = [k for k in lt if k.startswith("neg.truthDrift.") and ".restored" not in k]
        rest_r = [k for k in lt if k.startswith("neg.runtimeDrift.") and ".restored" in k]
        rest_t = [k for k in lt if k.startswith("neg.truthDrift.") and ".restored" in k]
        logstat[cls] = {"log_lines": len(lt), "runtime_main": len(main_r), "truth_main": len(main_t), "runtime_restored": len(rest_r), "truth_restored": len(rest_t), "all_pass": all(v["pass"] for v in lt.values()), "drift_ok": all("claimed=False" in lt[k]["detail"] and "drift=1" in lt[k]["detail"] for k in main_r) and all("claimed=False" in lt[k]["detail"] and "drift=0" in lt[k]["detail"] for k in main_t)}
        check("product log %s: main rt%d+td%d, restored %d+%d, all PASS, drift bits as asserted" % (cls, exp["runtime"], exp["truth"], exp["runtime"], exp["truth"]), len(main_r) == exp["runtime"] and len(main_t) == exp["truth"] and len(rest_r) == exp["runtime"] and len(rest_t) == exp["truth"] and logstat[cls]["all_pass"] and logstat[cls]["drift_ok"], logstat[cls])
        snap_names_r = set(m[2] for m in manual if m[0] == cls and m[1] == "runtime"); snap_names_t = set(m[2] for m in manual if m[0] == cls and m[1] == "truth")
        check("product log %s names == snapshot parsed names (rt & truth)" % cls, snap_names_r == set(k[len("neg.runtimeDrift."):] for k in main_r) and snap_names_t == set(k[len("neg.truthDrift."):] for k in main_t))
    # 恢复后：产品 restored 行 360/360 PASS；原型正例重认领 16/16 即恢复态
    check("product restored lines PASS = 360/360", sum(v["runtime_restored"] + v["truth_restored"] for v in logstat.values()) == 360)
    print("   reasons truth(%s): %s" % ("v7", dict(Counter(MT[k]["reason"] for k in MT if k.startswith("manual.td.v7.")))))
    print("   reasons truth(%s): %s" % ("v8", dict(Counter(MT[k]["reason"] for k in MT if k.startswith("manual.td.v8.")))))

    # ── D2. gatekit 自动生成 NEG 矩阵：每格一突变 → 全部期望整卡拒绝 ──────────────────────
    g_t, g_r, gmeta = [], [], []
    for cls in ("v7", "v8"):
        lane = lanes[cls]
        exp_by_name = {("truth", x["name"]): x for x in NM.truth_cases(lane, facts[cls], truth, gt)}
        trig_by_card = {c["card"]: c["trigger"] for c in facts[cls]["cards"]}
        # truth：逐卡逐字段突变，重新用 gt_canon 计算 canon 串（产品 GtCanonLogic 的只读对等实现）
        for nmx, x in exp_by_name.items():
            base = copy.deepcopy(tidx[x["card"]]); t, cur = NM.apply_truth(base, x["path"]); cur[x["path"][-1]] = x["new"]
            ab = t["abilities"][0]
            kw = G.TRIGGER_KEYWORDS.get(trig_by_card[x["card"]], "") if lane["keywordBound"] else ""
            g_t.append({"id": "gen.td.%s.%s" % (cls, x["name"]), "lane": lane["name"], "truth": t, "canonAbility": gt.canon_ability(ab), "canonLogic": [gt.canon_logic(z) for z in ab["logic"]], "kw": kw})
        # runtime
        rc_all = NM.runtime_cases(lane, facts[cls])
        rc_by_card = {}
        for x in rc_all:
            rc_by_card.setdefault(x["card"], []).append(x)
        for c in facts[cls]["cards"]:
            cid = c["card"]; base = NM.runtime_from_entry(lane, c)
            # 合成期望投影自检：未突变必须被接受
            g_r.append({"id": "gen.rt.%s.%s.__base_accept" % (cls, cid), "lane": lane["name"], "entry": c["ordinal"], "runtime": base})
            for x in rc_by_card[cid]:
                g_r.append({"id": "gen.rt.%s.%s" % (cls, x["name"]), "lane": lane["name"], "entry": c["ordinal"], "runtime": NM.apply_runtime_case(base, x)})
    (GT, GR), grp, gjp = run_jobs("generated_matrix", {"truth": g_t, "runtime": g_r})
    gen_td = [j for j in g_t]
    bulk("AUTO truth drift matrix: every DTO field mutation rejected silently (zero Drift)", [(GT[j["id"]]["ok"] is False and GT[j["id"]]["drift"] is False, "%s:%s" % (j["id"], GT[j["id"]]["reason"])) for j in gen_td])
    bulk("AUTO runtime drift matrix: every checked projection cell mutation rejected with Drift=True", [(GR[j["id"]]["ok"] is False and GR[j["id"]]["drift"] is True, "%s:%s" % (j["id"], GR[j["id"]]["reason"])) for j in g_r if not j["id"].endswith(".__base_accept")])
    bulk("AUTO runtime synthetic base (spec-built projection) accepted before mutation", [(GR[j["id"]]["ok"] is True, "%s:%s" % (j["id"], GR[j["id"]]["reason"])) for j in g_r if j["id"].endswith(".__base_accept")])
    print("   auto truth reject reasons top5: %s" % dict(Counter(GT[j["id"]]["reason"] for j in g_t).most_common(5)))
    print("   auto runtime reject reasons top8: %s" % dict(Counter(GR[j["id"]]["reason"] for j in g_r if not j["id"].endswith(".__base_accept")).most_common(8)))

    # ── D3. 覆盖度：手写 NEG 实际改到的字段/格 ⊆ 自动矩阵 ─────────────────────────────────
    coverage = {}
    for cls in ("v7", "v8"):
        lane = lanes[cls]
        auto_t = set((x["card"], x["path_str"]) for x in NM.truth_cases(lane, facts[cls], truth, gt))
        auto_r = set()
        for x in NM.runtime_cases(lane, facts[cls]):
            if x["op"] != "set":
                auto_r.add((x["card"], "structural", x["field"]))
            elif x["scope"] == "card": auto_r.add((x["card"], "card", x["field"]))
            elif x["scope"] == "target-condition": auto_r.add((x["card"], "targetConditions", x["row"]))
            elif x["scope"] in ("triggerRow", "criteria", "buff", "damage", "summon"): auto_r.add((x["card"], x["scope"], x["row"], x["field"]))
            elif x["scope"] in ("heal", "mana"): auto_r.add((x["card"], x["scope"], x["row"]))
        lsrc = (SNAP / ("B498_snap.cs" if cls == "v7" else "B499_snap.cs")).read_text(encoding="utf-8-sig")
        m_t, miss_t = set(), []
        for c in PN.parse_truth_cases(lsrc, lane):
            _, touched = PN.apply_truth(tidx[c["card"]], c["mutate"])
            pth = re.sub(r"\.(\d+)", lambda m: "[%s]" % m.group(1), re.sub(r"^logic\[(\d+)\]", lambda m: "abilities[0].logic[%s]" % m.group(1), touched.split("=")[0]))
            m_t.add((c["card"], pth))
            if (c["card"], pth) not in auto_t: miss_t.append(c["name"] + ":" + pth)
        m_r, miss_r = set(), []
        for c in PN.parse_runtime_cases(lsrc, lane):
            e = c["mutate"]; key = None
            m = re.match(r'^c => \{ BuffOf\(c, (\d+)\)\.(\w+) =', e)
            if m: key = (c["card"], "buff", int(m.group(1)), m.group(2))
            m = re.match(r'^c => \{ (?:var rows = c\.TriggerAbilityRowsOf\(\d+\); rows|c\.TriggerAbilityRowsOf\(\d+\))\[(\d+)\]\.(\w+) =', e)
            if m: key = (c["card"], "triggerRow", int(m.group(1)), m.group(2))
            m = re.match(r'^c => \{ CritOf\(c, (\d+)\)\.(\w+) =', e)
            if m: key = (c["card"], "criteria", int(m.group(1)), m.group(2))
            m = re.match(r'^c => \{ (?:var d = c\.AbilityDamageAt\(\d+, (\d+)\); d|c\.AbilityDamageAt\(\d+, (\d+)\))\.(\w+) =', e)
            if m: key = (c["card"], "damage", int(m.group(1) or m.group(2)), m.group(3))
            if "AttachAbilityHeal" in e: key = (c["card"], "heal", 0)
            if "AttachAbilityManaBuff" in e: key = (c["card"], "mana", 0)
            m_r.add(key)
            if key not in auto_r: miss_r.append(c["name"] + ":" + str(key))
        coverage[cls] = {"handwritten_truth_fields": len(m_t), "handwritten_runtime_cells": len(m_r), "missing_truth": miss_t, "missing_runtime": miss_r}
    check("coverage: every handwritten NEG drift field/cell is contained in AUTO matrices (v7 77+78, v8 111+93; missing 0)", not coverage["v7"]["missing_truth"] and not coverage["v7"]["missing_runtime"] and not coverage["v8"]["missing_truth"] and not coverage["v8"]["missing_runtime"], coverage)
    print("   coverage: v7 handwritten distinct truth fields %d / runtime cells %d ⊂ auto; v8 %d / %d ⊂ auto; missing=0" % (coverage["v7"]["handwritten_truth_fields"], coverage["v7"]["handwritten_runtime_cells"], coverage["v8"]["handwritten_truth_fields"], coverage["v8"]["handwritten_runtime_cells"]))

    # ── E. 摘要 ───────────────────────────────────────────────────────────────────────────
    elapsed = round(time.time() - T0, 1)
    summary = {"version": G.VERSION, "pass": ST["pass"], "fail": ST["fail"], "elapsed_s": elapsed, "gen_summary": gsum, "logstat": logstat,
               "positive": {"truth": len(tv), "runtime": len(rv), "accepted": sum(1 for x in tv if Tres[x["id"]]["ok"]) + sum(1 for x in rv if Rres[x["id"]]["ok"])},
               "manual": {"count": len(manual), "matched": ST["pass"]}, "auto_generated": {"truth": len(g_t), "runtime_mutants": len([j for j in g_r if not j["id"].endswith(".__base_accept")]), "runtime_bases": len([j for j in g_r if j["id"].endswith(".__base_accept")])},
               "coverage": coverage, "artifacts_md5": {x.name: md5(x) for x in [gen / "gate_facts_v7.g.cs", gen / "gate_facts_v8.g.cs", gen / "canon_table.cs", gen / "neg_truth_v7.tsv", gen / "neg_runtime_v7.tsv", gen / "neg_truth_v8.tsv", gen / "neg_runtime_v8.tsv"]}}
    (out / "selftest_summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    print("\nSELFTEST PASS=%d FAIL=%d elapsed=%ss out=%s" % (ST["pass"], ST["fail"], elapsed, out.as_posix()))
    if FAILS:
        print("FAILED: " + "; ".join(FAILS[:20]))
    return 0 if ST["fail"] == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
