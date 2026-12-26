#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""wf_shell_diff.py — 会话438 WP0-C · 复刻外壳 trace 对拍器（wf-shell-trace/1）。

用法：
  python -I -X utf8 D:/4/Unity/工具/wf_shell_diff.py summarize <trace.jsonl> [--md out.md] [--json out.json]
  python -I -X utf8 D:/4/Unity/工具/wf_shell_diff.py compare <oracle.jsonl> <replica.jsonl> [--out report.md]
  python -I -X utf8 D:/4/Unity/工具/wf_shell_diff.py selftest

首批支持 scenario = collection.cards.enter / collection.styles.enter（逐格 alpha + localPosition.y）。
判据只描述观测：首个变化采样、alpha 过半/到 1、位置到位、逐卡错峰、后端一致、帧间隔。
⚠️ 采样是逐帧离散的；首/末变化时刻精度 = 一个采样帧。compare 的阈值是工程暂定值，原版多次采样后再定死。
"""
import sys, os, json, math, argparse, tempfile

DEFAULT_TOL = {"delay_ms": 16.7, "step_ms": 16.7, "duration_ms": 35.0, "alpha_curve": 0.05, "y_curve_px": 2.0}

def load_trace(path):
    rows = []
    with open(path, "r", encoding="utf-8") as f:
        for i, l in enumerate(f, 1):
            l = l.strip()
            if not l:
                continue
            try:
                r = json.loads(l)
            except Exception as e:
                raise SystemExit("bad json line %s:%d %s" % (path, i, e))
            rows.append(r)
    schema = None
    for r in rows:
        if r.get("kind") == "meta":
            schema = r.get("schema")
            break
    if schema != "wf-shell-trace/1":
        raise SystemExit("unsupported schema %r in %s" % (schema, path))
    return rows

def fmt(v, nd=2):
    if v is None:
        return "—"
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, (int,)):
        return str(v)
    return ("%%.%df" % nd) % v

def summarize(rows):
    samples = [r for r in rows if r.get("kind") == "sample"]
    out = {"meta": next((r for r in rows if r.get("kind") == "meta"), {}), "triggers": [], "groups": [], "targets": []}
    by = {}
    for r in samples:
        key = (r.get("scenario", ""), r.get("target", 0))
        by.setdefault(key, []).append(r)
    for (sc, _), a in sorted(by.items(), key=lambda kv: (kv[0][0], kv[0][1])):
        a.sort(key=lambda r: r.get("frame", 0))
        first, last = a[0], a[-1]
        ty = first.get("target_y", first.get("y", 0.0))
        sy = first.get("start_y", first.get("y", 0.0))
        rise = sy - ty
        af = first.get("alpha", 0.0)
        at = last.get("alpha", 0.0)
        den = (at - af) if abs(at - af) > 1e-9 else 1.0
        def prog_alpha(r):
            return (r.get("alpha", af) - af) / den
        def prog_y(r):
            if abs(rise) < 1e-9:
                return prog_alpha(r)
            return (sy - r.get("y", ty)) / rise
        def first_t(pred):
            for r in a:
                if pred(r):
                    return r.get("t_ms")
            return None
        t0 = a[0].get("t_ms", 0.0)
        first_change = first_t(lambda r: (r.get("alpha", af) - af) > 1e-4 or (sy - r.get("y", sy)) > 0.05)
        a50 = first_t(lambda r: prog_alpha(r) >= 0.5)
        a999 = first_t(lambda r: prog_alpha(r) >= 0.999)
        ytot = first_t(lambda r: abs(r.get("y", ty) - ty) <= 0.01)
        # first frame at final on both channels
        done = first_t(lambda r: prog_alpha(r) >= 0.999 and abs(r.get("y", ty) - ty) <= 0.01)
        # last still-moving sample
        moving = [r for r in a if prog_alpha(r) < 0.999 or abs(r.get("y", ty) - ty) > 0.01]
        last_move_t = moving[-1].get("t_ms") if moving else None
        # frame gaps during active window [first_change, done]
        gaps = []
        if first_change is not None and done is not None:
            act = [r for r in a if first_change <= r.get("t_ms", 0) <= done]
            for i in range(1, len(act)):
                gaps.append(act[i].get("t_ms", 0) - act[i - 1].get("t_ms", 0))
        max_gap = max(gaps) if gaps else None
        med_gap = sorted(gaps)[len(gaps) // 2] if gaps else None
        # backend consistency (only fields present)
        def maxdiff(k):
            vals = [abs(r.get(k, 0.0) - r.get("alpha", 0.0)) for r in a if k in r and r.get(k, -1) >= 0]
            return max(vals) if vals else None
        # progress residual between position and alpha (should both follow same eased curve)
        resid = [abs(prog_y(r) - prog_alpha(r)) for r in a if 0.0 <= prog_alpha(r) <= 1.0 and 0.0 <= prog_y(r) <= 1.0]
        # ease fit error against OutQuad over local normalized time estimated from first_change..done wall
        ease_err = None
        if first_change is not None and done is not None and done > first_change:
            errs = []
            for r in a:
                if r.get("t_ms", 0) < first_change or r.get("t_ms", 0) > done:
                    continue
                u = (r["t_ms"] - first_change) / (done - first_change)
                pred = 1.0 - (1.0 - u) ** 2
                errs.append(abs(pred - prog_alpha(r)))
                errs.append(abs(pred - prog_y(r)))
            ease_err = max(errs) if errs else None
        out["targets"].append({
            "scenario": sc, "target": first.get("target", 0), "cell": first.get("cell", ""),
            "samples": len(a), "t_first_sample_ms": t0, "t_first_change_ms": first_change,
            "first_change_rel_ms": (first_change - t0) if first_change is not None else None,
            "alpha50_ms": a50, "alpha999_ms": a999, "y_done_ms": ytot, "fully_done_ms": done,
            "last_moving_ms": last_move_t,
            "rise_px": rise, "y_start": first.get("y"), "y_end": last.get("y"), "y_target": ty,
            "alpha_from": af, "alpha_to": at,
            "max_frame_gap_ms": max_gap, "median_frame_gap_ms": med_gap,
            "backend_max_diff": {k: maxdiff(k) for k in ("cg_alpha", "card_alpha", "bar_alpha", "label_alpha") if any(k in r for r in a)},
            "pos_vs_alpha_max_resid": max(resid) if resid else None,
            "outquad_wallfit_max_err": ease_err,
        })
    for r in rows:
        if r.get("kind") == "trigger":
            out["triggers"].append(r)
        elif r.get("kind") == "group_done":
            out["groups"].append(r)
    return out

def md_summary(path, s):
    L = []
    meta = s["meta"]
    L.append("# wf-shell-trace 摘要 · `%s`" % os.path.basename(path))
    L.append("")
    L.append("- schema `%s` · side `%s` · unity `%s` · screen `%s` · targetFps `%s` · vsync `%s`" % (
        meta.get("schema"), meta.get("side"), meta.get("unity"), meta.get("screen"), meta.get("targetFps"), meta.get("vsync")))
    for g in s["groups"]:
        L.append("- group_done: scenario `%s` targets=%s frames=%s t_ms=%s" % (g.get("scenario"), g.get("targets"), g.get("frames"), fmt(g.get("t_ms"), 1)))
    L.append("")
    L.append("| 序号 | 首个变化 t(ms) | alpha≥0.5 t(ms) | alpha≥0.999 t(ms) | y到位 t(ms) | 全稳 t(ms) | 起始升幅 px | 后端最大差 | 位置vs透明度进度差 | OutQuad拟合误差 | 活跃期最大帧间隔 ms |")
    L.append("| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |")
    for t in s["targets"]:
        bd = t["backend_max_diff"]
        bdv = max([v for v in bd.values() if v is not None], default=None)
        L.append("| %d | %s | %s | %s | %s | %s | %s | %s | %s | %s | %s |" % (
            t["target"], fmt(t["t_first_change_ms"], 1), fmt(t["alpha50_ms"], 1), fmt(t["alpha999_ms"], 1),
            fmt(t["y_done_ms"], 1), fmt(t["fully_done_ms"], 1), fmt(t["rise_px"], 2), fmt(bdv, 5),
            fmt(t["pos_vs_alpha_max_resid"], 4), fmt(t["outquad_wallfit_max_err"], 4), fmt(t["max_frame_gap_ms"], 1)))
    return "\n".join(L) + "\n"

def compare(oracle_rows, replica_rows, tol=None):
    tol = dict(DEFAULT_TOL, **(tol or {}))
    ao, ar = summarize(oracle_rows), summarize(replica_rows)
    ko = {(t["scenario"], t["target"]): t for t in ao["targets"]}
    kr = {(t["scenario"], t["target"]): t for t in ar["targets"]}
    keys = sorted(set(ko) & set(kr))
    rows = []
    for k in keys:
        o, r = ko[k], kr[k]
        def d(field):
            a, b = o.get(field), r.get(field)
            return None if a is None or b is None else b - a
        rows.append({"key": k, "delay_ms_diff": d("first_change_rel_ms"), "alpha50_diff": d("alpha50_ms"),
                     "alpha999_diff": d("alpha999_ms"), "y_done_diff": d("y_done_ms"), "duration_diff": d("fully_done_ms"),
                     "oracle": o, "replica": r})
    # ---- 动画对齐：以各组 target 最小（= 首张）的「首个变化」采样为动画起点 ----
    # 触发 t0 之后到首张开始动之间有一段页面构建/首帧延迟（real runtime responsiveness，单列，不算动画时长差）。
    onsets = {}
    for side, summ in (("oracle", ao), ("replica", ar)):
        for sc in sorted(set(t["scenario"] for t in summ["targets"])):
            ts = [t for t in summ["targets"] if t["scenario"] == sc and t["t_first_sample_ms"] is not None]
            ts = [t for t in ts if t.get("t_first_change_ms") is not None]
            if ts:
                first = min(ts, key=lambda t: t["target"])
                onsets[(side, sc)] = first["t_first_change_ms"]   # 原始相对 trigger 的首张首个变化时刻
    for row in rows:
        sc = row["key"][0]
        o, r = row["oracle"], row["replica"]
        oo, rr = onsets.get(("oracle", sc)), onsets.get(("replica", sc))
        def rel(t, onset, field):
            return None if onset is None or t.get(field) is None else t[field] - onset
        row["oracle_onset_ms"] = oo; row["replica_onset_ms"] = rr
        row["onset_diff_ms"] = None if oo is None or rr is None else rr - oo
        row["aligned_first_ms"] = {"oracle": rel(o, oo, "t_first_change_ms"), "replica": rel(r, rr, "t_first_change_ms")}
        row["aligned_alpha50_ms"] = {"oracle": rel(o, oo, "alpha50_ms"), "replica": rel(r, rr, "alpha50_ms")}
        row["aligned_alpha999_ms"] = {"oracle": rel(o, oo, "alpha999_ms"), "replica": rel(r, rr, "alpha999_ms")}
        row["aligned_done_ms"] = {"oracle": rel(o, oo, "fully_done_ms"), "replica": rel(r, rr, "fully_done_ms")}
        row["aligned_ydone_ms"] = {"oracle": rel(o, oo, "y_done_ms"), "replica": rel(r, rr, "y_done_ms")}
        def dd(key):
            a, b = row[key]["oracle"], row[key]["replica"]
            return None if a is None or b is None else b - a
        row["aligned_first_diff"] = dd("aligned_first_ms")
        row["aligned_alpha50_diff"] = dd("aligned_alpha50_ms")
        row["aligned_alpha999_diff"] = dd("aligned_alpha999_ms")
        row["aligned_done_diff"] = dd("aligned_done_ms")
        row["aligned_ydone_diff"] = dd("aligned_ydone_ms")
        # duration within target: fully done sample - first changed sample
        row["target_duration_diff"] = None if o.get("first_change_rel_ms") is None or r.get("first_change_rel_ms") is None or o.get("fully_done_ms") is None or r.get("fully_done_ms") is None else (r["fully_done_ms"] - r["first_change_rel_ms"]) - (o["fully_done_ms"] - o["first_change_rel_ms"])
    # stagger: successive target aligned start times in each side
    stagger = []
    bysc = {}
    for row in rows:
        bysc.setdefault(row["key"][0], []).append(row)
    for sc, rs in bysc.items():
        rs.sort(key=lambda x: x["key"][1])
        for prev, cur in zip(rs, rs[1:]):
            if cur["key"][1] != prev["key"][1] + 1:
                continue
            so = None if prev["aligned_first_ms"]["oracle"] is None or cur["aligned_first_ms"]["oracle"] is None else cur["aligned_first_ms"]["oracle"] - prev["aligned_first_ms"]["oracle"]
            sr = None if prev["aligned_first_ms"]["replica"] is None or cur["aligned_first_ms"]["replica"] is None else cur["aligned_first_ms"]["replica"] - prev["aligned_first_ms"]["replica"]
            stagger.append({"scenario": sc, "from": prev["key"][1], "to": cur["key"][1], "oracle_step_ms": so, "replica_step_ms": sr, "step_diff_ms": None if so is None or sr is None else sr - so})
    return {"oracle": ao, "replica": ar, "rows": rows, "stagger": stagger, "onsets": {"%s|%s" % k: v for k, v in onsets.items()}, "only_oracle": sorted(set(ko) - set(kr)), "only_replica": sorted(set(kr) - set(ko)), "tol": tol}

def md_compare(path_o, path_r, c):
    L = []
    L.append("# wf-shell-trace 对拍报告")
    L.append("")
    L.append("- oracle `%s` side=`%s` unity=`%s`" % (path_o, c["oracle"]["meta"].get("side"), c["oracle"]["meta"].get("unity")))
    L.append("- replica `%s` side=`%s` unity=`%s`" % (path_r, c["replica"]["meta"].get("side"), c["replica"]["meta"].get("unity")))
    L.append("- 暂定容差 ms：%s" % json.dumps(c["tol"], ensure_ascii=False))
    L.append("- 目标数：oracle=%d replica=%d" % (len(c["oracle"]["targets"]), len(c["replica"]["targets"])))
    L.append("- only_oracle=%s" % ([(k[1]) for k in c["only_oracle"]],))
    L.append("- only_replica=%s" % ([(k[1]) for k in c["only_replica"]],))
    L.append("")
    L.append("## 1. 触发→首张开始动（页面构建/响应，观测值，单列不作动画时长判定）")
    L.append("")
    L.append("| 场景 | oracle 首动 ms | replica 首动 ms | 差(复刻−原版) ms |")
    L.append("| --- | ---: | ---: | ---: |")
    for sc in sorted(set(row["key"][0] for row in c["rows"])):
        oo, rr = c["onsets"].get("oracle|" + sc), c["onsets"].get("replica|" + sc)
        L.append("| %s | %s | %s | %s |" % (sc, fmt(oo, 1), fmt(rr, 1), fmt(None if oo is None or rr is None else rr - oo, 1)))
    L.append("")
    L.append("## 2. 动画对齐后（各自减去本端首张首个变化时刻）")
    L.append("")
    L.append("| 序号 | 首变化差 ms | alpha50差 ms | alpha999差 ms | y到位差 ms | 全稳差 ms | 判读 |")
    L.append("| ---: | ---: | ---: | ---: | ---: | ---: | --- |")
    bad = 0
    for row in c["rows"]:
        flags = []
        if row["aligned_first_diff"] is not None and abs(row["aligned_first_diff"]) > c["tol"]["delay_ms"]:
            flags.append("起始超差")
        if row["aligned_alpha50_diff"] is not None and abs(row["aligned_alpha50_diff"]) > c["tol"]["step_ms"]:
            flags.append("中段超差")
        if row["aligned_done_diff"] is not None and abs(row["aligned_done_diff"]) > c["tol"]["duration_ms"]:
            flags.append("完成超差")
        if flags:
            bad += 1
        L.append("| %d | %s | %s | %s | %s | %s | %s |" % (row["key"][1], fmt(row["aligned_first_diff"], 1), fmt(row["aligned_alpha50_diff"], 1),
                 fmt(row["aligned_alpha999_diff"], 1), fmt(row["aligned_ydone_diff"], 1), fmt(row["aligned_done_diff"], 1), "、".join(flags) if flags else "在暂定容差内"))
    L.append("")
    L.append("对齐后超差目标数：%d / %d（仅统计两端都有的目标；oracle 独有目标见上）。" % (bad, len(c["rows"])))
    L.append("")
    if c["stagger"]:
        L.append("## 3. 逐卡错峰间隔（相邻序号起始差）")
        L.append("")
        L.append("| 从→到 | oracle 间隔 ms | replica 间隔 ms | 差 ms |")
        L.append("| --- | ---: | ---: | ---: |")
        for s in c["stagger"]:
            L.append("| %d→%d | %s | %s | %s |" % (s["from"], s["to"], fmt(s["oracle_step_ms"], 1), fmt(s["replica_step_ms"], 1), fmt(s["step_diff_ms"], 1)))
        L.append("")
    L.append("## 4. 各端原始逐卡指标（相对各自触发，未对齐）")
    L.append("")
    L.append("| 端/序号 | 首变化 ms | alpha≥0.5 ms | alpha≥0.999 ms | y到位 ms | 全稳 ms | 起始升幅 px | 位置vs透明最大进度差 | OutQuad拟合最大误差 | 活跃期最大帧间隔 ms |")
    L.append("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |")
    for side, summ in (("oracle", c["oracle"]), ("replica", c["replica"])):
        for t in summ["targets"]:
            L.append("| %s/%d | %s | %s | %s | %s | %s | %s | %s | %s | %s |" % (side, t["target"], fmt(t["t_first_change_ms"], 1), fmt(t["alpha50_ms"], 1), fmt(t["alpha999_ms"], 1), fmt(t["y_done_ms"], 1), fmt(t["fully_done_ms"], 1), fmt(t["rise_px"], 2), fmt(t["pos_vs_alpha_max_resid"], 4), fmt(t["outquad_wallfit_max_err"], 4), fmt(t["max_frame_gap_ms"], 1)))
    L.append("")
    L.append("> 口径：离散逐帧采样，精度约一帧；两端都观察到页面构建首帧带来的大 delta（DOTween 按 scaled delta 推进），前几张的墙钟拟合因此偏差大，属真实运行现象，单列不改动画设计参数。原版只有 CanvasGroup.alpha；复刻另采 card/bar/label 三后端一致性。暂定容差非最终验收线，需原版多次采样估方差后定。")
    return "\n".join(L) + "\n"

def selftest():
    # synthetic: 4 targets order*100ms delay, 0.7s OutQuad alpha/y rise 200 from start at trigger+50ms, 60fps
    def synth(delay_step=100.0, dur=700.0, rise=200.0, step=1000.0 / 60.0, n=4, noise=0.0):
        rows = [{"kind": "meta", "schema": "wf-shell-trace/1", "side": "synthetic"}]
        for k in range(n):
            t = 0.0
            while t <= delay_step * k + dur + 300:
                lt = t - 50.0 - delay_step * k
                u = min(1.0, max(0.0, lt / dur))
                p = 1.0 - (1.0 - u) ** 2
                rows.append({"kind": "sample", "scenario": "synthetic.enter", "target": k, "cell": "c%d" % k,
                             "t_ms": t, "frame": int(t / step), "alpha": p * (1 + noise), "y": 200.0 + 10.0 - rise * p,
                             "start_y": 210.0, "target_y": 10.0})
                t += step
        return rows
    a = synth(); b = synth(noise=0.0)
    s = summarize(a)
    assert len(s["targets"]) == 4
    c = compare(a, b)
    assert len(c["rows"]) == 4
    for row in c["rows"][1:]:
        assert abs(row["alpha50_diff"]) <= 16.7, row
    bad = synth(delay_step=140.0)
    cb = compare(a, bad)
    # order1 starts 40ms later -> should exceed delay tol 16.7
    assert any(abs(r["delay_ms_diff"] or 0) > 16.7 for r in cb["rows"][1:]), cb["rows"]
    print("selftest PASS: identical synthetic traces -> delay/alpha diffs within 1 frame; 40ms stagger mutation detected")
    return 0

def main():
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest="cmd", required=True)
    ps = sub.add_parser("summarize"); ps.add_argument("trace"); ps.add_argument("--md"); ps.add_argument("--json")
    pc = sub.add_parser("compare"); pc.add_argument("oracle"); pc.add_argument("replica"); pc.add_argument("--out")
    sub.add_parser("selftest")
    a = ap.parse_args()
    if a.cmd == "selftest":
        return selftest()
    if a.cmd == "summarize":
        s = summarize(load_trace(a.trace)); md = md_summary(a.trace, s)
        if a.md:
            open(a.md, "w", encoding="utf-8", newline="\n").write(md)
        if a.json:
            open(a.json, "w", encoding="utf-8", newline="\n").write(json.dumps(s, ensure_ascii=False, indent=1))
        print(md)
        return 0
    if a.cmd == "compare":
        c = compare(load_trace(a.oracle), load_trace(a.replica)); md = md_compare(a.oracle, a.replica, c)
        if a.out:
            open(a.out, "w", encoding="utf-8", newline="\n").write(md)
        print(md)
        return 0
    return 2

if __name__ == "__main__":
    sys.exit(main())
