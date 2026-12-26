#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""wf_shell_diff.py — 会话438 WP0-C · 复刻外壳 trace 对拍器（wf-shell-trace/1）。

用法：
  python -I -X utf8 D:/4/Unity/工具/wf_shell_diff.py summarize <trace.jsonl> [--md out.md] [--json out.json]
  python -I -X utf8 D:/4/Unity/工具/wf_shell_diff.py compare <oracle.jsonl> <replica.jsonl> [--out report.md]
  python -I -X utf8 D:/4/Unity/工具/wf_shell_diff.py selftest

首批支持 scenario = collection.cards.enter / collection.styles.enter（逐格 alpha + localPosition.y）。

会话439（2026-12-26）补原版重复采样后的口径升级：
  · 墙钟 t_ms（Time.realtimeSinceStartup）受真实 hitch 影响极大——同一端同一份脚本两次运行，
    页面构建完成后的首个大帧（scaled dt≈333ms）实际耗掉的墙钟可以是 33ms 也可以是 338ms；
    DOTween 按 scaled delta 推进，动画本身跑在游戏时钟 Time.time（轨迹里的 app_time_s）上。
  · 因此动画参数的主判据改为「游戏时钟」：每格用 p=1-(1-u)^2 反解 u，线性回归 app_time_s = s + T*u，
    得该格起动时刻 s 与时长 T（不预设 0.7s），再看全轨迹对 OutQuad(s,T) 的最大残差、
    以及相邻格 s 的错峰。compare 默认 auto：两端都带 app_time_s 就用游戏时钟判；否则退回旧墙钟暂定容差。
  · 墙钟表仍保留为「响应/实时观感」观测，不用作动画设计参数判定。
⚠️ 拟合基于逐帧离散采样：游戏时钟下两端实测 T 重复到 ±0.01ms、起动错峰 100ms 精确到 ±0.003ms，
   是因为驱动时钟是累计 scaled delta、与帧落点无关；这不代表墙钟观感时长固定。
"""
import sys, os, json, math, argparse, tempfile

# 旧「墙钟对齐后逐采样点」暂定容差：仅在没有 app_time_s（合成轨迹/老格式）时回退使用。
DEFAULT_TOL = {"delay_ms": 16.7, "step_ms": 16.7, "duration_ms": 35.0, "alpha_curve": 0.05, "y_curve_px": 2.0}
# 会话439：游戏时钟拟合参数容差。依据（oracle_run3..6 / replica_run3..4 共 6 份）：
#   T 实测 699.992–700.003 ms（端间差 <0.01ms）；起动错峰 99.997–100.002 ms（端间差 <0.006ms）；
#   OutQuad 最大残差 oracle ≤0.000019、replica ≤0.000005（6 位小数采样量化）。
#   容差取得比实测噪声宽约 40 倍仍远小于 1 帧，既能鉴别真实参数改动又不误伤。
GAME_TOL = {"start_ms": 0.5, "stagger_ms": 0.5, "duration_ms": 1.0, "curve": 0.001}
# 会话439 追加（SHELL-D2-011）：trace 里的 localPosition Δy 是「各端自己的 local 单位」——
#   原版 oracle：UGUI Collection Card/Content.localPosition = 设计 px（1920×1080 画布）⇒ ×1；
#   复刻 replica：世界空间 LayoutSpace，1 世界单位 = 108 设计 px（LayoutSpace.DesignPxH/DesignHeight）⇒ ×108。
#   旧版把两端原始 Δy 都叫 rise_px 直接比较，得出「200 == 200 一致」的假绿；实际复刻升了 21600 设计 px（108 倍）。
#   不指定时按 meta.side 取默认倍率；其它 side（合成自测）按 1。可用 --oracle-px-per-unit/--replica-px-per-unit 覆盖。
DEFAULT_PX_PER_UNIT = {"oracle": 1.0, "replica": 108.0}
RISE_TOL_PX = 0.05          # 设计 px；实测修后端间差 <0.001px，修前差 21400px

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

def game_fit(samples, af, at, den):
    """会话439 · 游戏时钟拟合（app_time_s = Time.time 累计 scaled delta）。

    模型：OutQuad 进度 p = 1-(1-u)^2，u=clamp((t-s)/T, 0, 1)。
    对每个 0.02≤p≤0.98 的采样反解 u=1-sqrt(1-p)，再以 t = s + T·u 做一元线性回归，
    得到该格独立的起动时刻 s(游戏时钟秒) 与时长 T(秒)——不预设 0.7s/0.1s。
    再对全部采样算 max|p_obs - model(t)|。缺 app_time_s 或内点不足返回 None。
    """
    pts = []
    for r in samples:
        ts = r.get("app_time_s")
        if ts is None:
            return None
        pts.append((float(ts), (r.get("alpha", af) - af) / den))
    xs = []; ys = []
    for ts, p in pts:
        if 0.02 <= p <= 0.98:
            xs.append(1.0 - math.sqrt(max(0.0, 1.0 - p))); ys.append(ts)
    if len(xs) < 3:
        return None
    n = len(xs); mx = sum(xs) / n; my = sum(ys) / n
    var = sum((x - mx) ** 2 for x in xs)
    if var <= 1e-12:
        return None
    T = sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / var
    if T <= 0:
        return None
    s = my - T * mx
    err = 0.0
    for ts, p in pts:
        u = min(1.0, max(0.0, (ts - s) / T))
        pred = 1.0 - (1.0 - u) ** 2
        err = max(err, abs(p - pred))
    return {"T_ms": T * 1000.0, "start_s": s, "curve_max_err": err, "fit_points": len(xs)}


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
        entry = {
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
        }
        gm = game_fit(a, af, at, den)
        if gm is not None:
            entry["game_T_ms"] = gm["T_ms"]
            entry["game_start_s"] = gm["start_s"]
            entry["game_curve_max_err"] = gm["curve_max_err"]
            entry["game_fit_points"] = gm["fit_points"]
        out["targets"].append(entry)
    # ---- 会话439 · 游戏时钟组级汇总：相对首张的起动时刻、相邻错峰 ----
    withg = [t for t in out["targets"] if "game_start_s" in t]
    if withg:
        bysc = {}
        for t in withg:
            bysc.setdefault(t["scenario"], []).append(t)
        stag = []
        for sc, ts in bysc.items():
            ts.sort(key=lambda t: t["target"])
            s0 = ts[0]["game_start_s"]
            for t in ts:
                t["game_start_rel_ms"] = (t["game_start_s"] - s0) * 1000.0
            for prev, cur in zip(ts, ts[1:]):
                stag.append({"scenario": sc, "from": prev["target"], "to": cur["target"],
                             "game_step_ms": (cur["game_start_s"] - prev["game_start_s"]) * 1000.0})
        out["game"] = {
            "available": True, "fit_targets": len(withg), "total_targets": len(out["targets"]),
            "T_ms_min": min(t["game_T_ms"] for t in withg), "T_ms_max": max(t["game_T_ms"] for t in withg),
            "curve_max_err": max(t["game_curve_max_err"] for t in withg),
            "start_rel_first_ms": min(t["game_start_rel_ms"] for t in withg),
            "start_rel_last_ms": max(t["game_start_rel_ms"] for t in withg),
            "stagger": stag,
            "stagger_ms_min": min((s["game_step_ms"] for s in stag), default=None),
            "stagger_ms_max": max((s["game_step_ms"] for s in stag), default=None),
        }
    else:
        out["game"] = {"available": False}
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
    L.append("### 墙钟逐卡指标（t_ms=realtimeSinceStartup；受真实 hitch 影响，作响应/实时观感观测，非动画设计判据）")
    L.append("")
    L.append("> ⚠️ 「起始升幅 raw」= localPosition.y 原始差值，单位随端不同（oracle=设计px；replica=世界单位，1单位=108设计px）。⛔ 不可直接跨端比 raw；compare 会换算成设计px。")
    L.append("")
    L.append("| 序号 | 首个变化 t(ms) | alpha≥0.5 t(ms) | alpha≥0.999 t(ms) | y到位 t(ms) | 全稳 t(ms) | 起始升幅 raw(local单位) | 后端最大差 | 位置vs透明度进度差 | 墙钟OutQuad拟合误差 | 活跃期最大帧间隔 ms |")
    L.append("| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |")
    for t in s["targets"]:
        bd = t["backend_max_diff"]
        bdv = max([v for v in bd.values() if v is not None], default=None)
        L.append("| %d | %s | %s | %s | %s | %s | %s | %s | %s | %s | %s |" % (
            t["target"], fmt(t["t_first_change_ms"], 1), fmt(t["alpha50_ms"], 1), fmt(t["alpha999_ms"], 1),
            fmt(t["y_done_ms"], 1), fmt(t["fully_done_ms"], 1), fmt(t["rise_px"], 2), fmt(bdv, 5),
            fmt(t["pos_vs_alpha_max_resid"], 4), fmt(t["outquad_wallfit_max_err"], 4), fmt(t["max_frame_gap_ms"], 1)))
    g = s.get("game", {})
    if g.get("available"):
        L.append("")
        L.append("### 游戏时钟拟合（app_time_s=Time.time 累计 scaled delta；动画参数主判据）")
        L.append("")
        L.append("- 模型 `p=1-(1-u)^2, u=(t-s)/T`；每格独立回归得起动时刻 s 与时长 T（不预设常量）。")
        L.append("- 覆盖 %d/%d 格；T ∈ [%.3f, %.3f] ms；OutQuad 最大残差 %.6f；相邻起动间隔 ∈ [%.3f, %.3f] ms。" % (
            g["fit_targets"], g["total_targets"], g["T_ms_min"], g["T_ms_max"], g["curve_max_err"],
            g["stagger_ms_min"], g["stagger_ms_max"]))
        L.append("")
        L.append("| 序号 | 起动相对首张 ms | 回归时长 T ms | 拟合内点 | OutQuad最大残差 |")
        L.append("| ---: | ---: | ---: | ---: | ---: |")
        for t in s["targets"]:
            if "game_start_s" not in t:
                continue
            L.append("| %d | %s | %s | %d | %.6f |" % (
                t["target"], fmt(t.get("game_start_rel_ms"), 3), fmt(t["game_T_ms"], 3), t["game_fit_points"], t["game_curve_max_err"]))
    return "\n".join(L) + "\n"

def compare(oracle_rows, replica_rows, tol=None, gtol=None, clock="auto", oracle_px_per_unit=None, replica_px_per_unit=None):
    tol = dict(DEFAULT_TOL, **(tol or {}))
    gtol = dict(GAME_TOL, **(gtol or {}))
    ao, ar = summarize(oracle_rows), summarize(replica_rows)
    # 会话439：位移幅值换算到共同的设计 px 单位后再比（SHELL-D2-011）。
    of = oracle_px_per_unit if oracle_px_per_unit is not None else DEFAULT_PX_PER_UNIT.get(ao["meta"].get("side"), 1.0)
    rf = replica_px_per_unit if replica_px_per_unit is not None else DEFAULT_PX_PER_UNIT.get(ar["meta"].get("side"), 1.0)
    rise_bad = 0
    use_game = bool(ao["game"].get("available")) and bool(ar["game"].get("available")) and clock in ("auto", "game")
    if clock == "game" and not use_game:
        raise SystemExit("--clock game 需要两端 trace 都含 app_time_s 且每格拟合内点≥3")
    ko = {(t["scenario"], t["target"]): t for t in ao["targets"]}
    kr = {(t["scenario"], t["target"]): t for t in ar["targets"]}
    keys = sorted(set(ko) & set(kr))
    rows = []
    game_bad = 0
    for k in keys:
        o, r = ko[k], kr[k]
        def d(field):
            a, b = o.get(field), r.get(field)
            return None if a is None or b is None else b - a
        row = {"key": k, "delay_ms_diff": d("first_change_rel_ms"), "alpha50_diff": d("alpha50_ms"),
               "alpha999_diff": d("alpha999_ms"), "y_done_diff": d("y_done_ms"), "duration_diff": d("fully_done_ms"),
               "oracle": o, "replica": r}
        # ---- 会话439 · 游戏时钟拟合参数对比（主判据）----
        if "game_start_rel_ms" in o and "game_start_rel_ms" in r:
            gsd = r["game_start_rel_ms"] - o["game_start_rel_ms"]
            gtd = r["game_T_ms"] - o["game_T_ms"]
            row["game_start_diff_ms"] = gsd
            row["game_T_diff_ms"] = gtd
            row["game_curve_oracle"] = o["game_curve_max_err"]
            row["game_curve_replica"] = r["game_curve_max_err"]
            gflags = []
            if abs(gsd) > gtol["start_ms"]:
                gflags.append("起动节奏超差")
            if abs(gtd) > gtol["duration_ms"]:
                gflags.append("时长超差")
            if o["game_curve_max_err"] > gtol["curve"]:
                gflags.append("原版曲线残差超限")
            if r["game_curve_max_err"] > gtol["curve"]:
                gflags.append("复刻曲线残差超限")
            row["game_flags"] = gflags
            if gflags:
                game_bad += 1
        # ---- 会话439 · 位移幅值：原始 local Δy 各自换算成设计 px 再比（SHELL-D2-011）----
        if o.get("rise_px") is not None and r.get("rise_px") is not None:
            opx, rpx = o["rise_px"] * of, r["rise_px"] * rf
            row["rise_oracle_raw"] = o["rise_px"]; row["rise_replica_raw"] = r["rise_px"]
            row["rise_oracle_px"] = opx; row["rise_replica_px"] = rpx
            row["rise_diff_px"] = rpx - opx
            ok = abs(rpx - opx) <= RISE_TOL_PX and opx > 0
            row["rise_ok"] = ok
            if not ok:
                rise_bad += 1
        rows.append(row)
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
    # ---- 会话439 · 游戏时钟错峰（相邻序号起动间隔）+ 触发→首帧采样（页面构建响应观测）----
    gstagger = []
    if use_game:
        go = {"%d" % x["from"]: x for x in ao["game"]["stagger"]}
        gr = {"%d" % x["from"]: x for x in ar["game"]["stagger"]}
        for kf in sorted(set(go) & set(gr), key=int):
            so, sr = go[kf]["game_step_ms"], gr[kf]["game_step_ms"]
            gstagger.append({"from": go[kf]["from"], "to": go[kf]["to"], "oracle_step_ms": so, "replica_step_ms": sr, "step_diff_ms": sr - so,
                             "over": abs(sr - so) > gtol["stagger_ms"]})
    first_sample = {}
    for side, summ in (("oracle", ao), ("replica", ar)):
        for sc in sorted(set(t["scenario"] for t in summ["targets"])):
            ts = [t for t in summ["targets"] if t["scenario"] == sc and t.get("t_first_sample_ms") is not None]
            if ts:
                first_sample[(side, sc)] = min(ts, key=lambda t: t["target"])["t_first_sample_ms"]
    return {"oracle": ao, "replica": ar, "rows": rows, "stagger": stagger, "onsets": {"%s|%s" % k: v for k, v in onsets.items()},
            "first_sample_onsets": {"%s|%s" % k: v for k, v in first_sample.items()},
            "only_oracle": sorted(set(ko) - set(kr)), "only_replica": sorted(set(kr) - set(ko)), "tol": tol,
            "game_clock_used": use_game, "gtol": gtol, "game_bad": game_bad, "game_stagger": gstagger,
            "px_per_unit": {"oracle": of, "replica": rf}, "rise_tol_px": RISE_TOL_PX, "rise_bad": rise_bad}

def md_compare(path_o, path_r, c):
    L = []
    L.append("# wf-shell-trace 对拍报告")
    L.append("")
    L.append("- oracle `%s` side=`%s` unity=`%s`" % (path_o, c["oracle"]["meta"].get("side"), c["oracle"]["meta"].get("unity")))
    L.append("- replica `%s` side=`%s` unity=`%s`" % (path_r, c["replica"]["meta"].get("side"), c["replica"]["meta"].get("unity")))
    L.append("- 目标数：oracle=%d replica=%d" % (len(c["oracle"]["targets"]), len(c["replica"]["targets"])))
    L.append("- only_oracle=%s" % ([(k[1]) for k in c["only_oracle"]],))
    L.append("- only_replica=%s" % ([(k[1]) for k in c["only_replica"]],))
    useg = c.get("game_clock_used")
    if useg:
        L.append("")
        L.append("## 1. 动画参数主判据 · 游戏时钟（`app_time_s` = Time.time，DOTween 按 scaled delta 推进）")
        L.append("")
        L.append("- 模型 `p=1-(1-u)^2, u=clamp((t-s)/T,0,1)`；每格用内点反解 u 后回归 `t=s+T·u` 得独立起动时刻 s 与时长 T（不预设 0.7s / 0.1s）。")
        L.append("- 游戏时钟容差（会话439 按 oracle_run3..6 + replica_run3..4 实测噪声定）：%s" % json.dumps(c["gtol"], ensure_ascii=False))
        L.append("")
        L.append("| 序号 | oracle 起动(相对首张) ms | replica 起动(相对首张) ms | 起动差 ms | oracle T ms | replica T ms | 时长差 ms | oracle 最大残差 | replica 最大残差 | 判读 |")
        L.append("| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |")
        ng = 0
        for row in c["rows"]:
            if "game_start_diff_ms" not in row:
                continue
            ng += 1
            o, r = row["oracle"], row["replica"]
            L.append("| %d | %.3f | %.3f | %s | %.3f | %.3f | %s | %.6f | %.6f | %s |" % (
                row["key"][1], o["game_start_rel_ms"], r["game_start_rel_ms"], fmt(row["game_start_diff_ms"], 4),
                o["game_T_ms"], r["game_T_ms"], fmt(row["game_T_diff_ms"], 4),
                row["game_curve_oracle"], row["game_curve_replica"], "、".join(row["game_flags"]) if row["game_flags"] else "在容差内"))
        L.append("")
        L.append("游戏时钟参数超差目标数：**%d / %d**（仅统计两端都有的目标）。" % (c["game_bad"], ng))
        go, gr = c["oracle"]["game"], c["replica"]["game"]
        L.append("")
        L.append("- oracle 组级：T ∈ [%.3f, %.3f] ms；相邻起动间隔 ∈ [%.3f, %.3f] ms；全组最大残差 %.6f。" % (
            go["T_ms_min"], go["T_ms_max"], go["stagger_ms_min"], go["stagger_ms_max"], go["curve_max_err"]))
        L.append("- replica 组级：T ∈ [%.3f, %.3f] ms；相邻起动间隔 ∈ [%.3f, %.3f] ms；全组最大残差 %.6f。" % (
            gr["T_ms_min"], gr["T_ms_max"], gr["stagger_ms_min"], gr["stagger_ms_max"], gr["curve_max_err"]))
        if c.get("game_stagger"):
            L.append("")
            L.append("### 逐卡错峰（游戏时钟相邻起动间隔）")
            L.append("")
            L.append("| 从→到 | oracle 间隔 ms | replica 间隔 ms | 差 ms | 判读 |")
            L.append("| --- | ---: | ---: | ---: | --- |")
            for s in c["game_stagger"]:
                L.append("| %d→%d | %.3f | %.3f | %s | %s |" % (s["from"], s["to"], s["oracle_step_ms"], s["replica_step_ms"], fmt(s["step_diff_ms"], 4), "超差" if s["over"] else "在容差内"))
        L.append("")
        L.append("## 2. 墙钟观测（实时响应/观感；不作动画设计判据）")
        L.append("")
        L.append("> 同一段游戏时钟动画，真实 hitch 耗掉的墙钟各次不同：oracle 首帧大跳（scaled dt=333ms）三次实际耗 338/253/194ms，较早一次仅约 52ms；复刻约 34ms。墙钟时长因此可差数百 ms，不能据此判动画代码不一致，也不能据此称一致。")
    else:
        L.append("")
        L.append("- 未使用游戏时钟（trace 无 `app_time_s` / 拟合内点不足 / 指定 --clock wall）；退回旧墙钟暂定容差：%s" % json.dumps(c["tol"], ensure_ascii=False))
        L.append("")
        L.append("## 1. 动画对齐后（墙钟，各自减去本端首张首个变化时刻）")
    # ---- 会话439 · 位移幅值（设计px规范化；SHELL-D2-011） ----
    ppu = c.get("px_per_unit", {"oracle": 1.0, "replica": 1.0})
    L.append("")
    L.append("### 起始下移幅值 · 换算到设计 px 后比较（SHELL-D2-011；容差 ±%s 设计px）" % fmt(c.get("rise_tol_px", 0.05), 3))
    L.append("")
    L.append("- 换算倍率：oracle 原始 local Δy × %s → 设计px；replica 原始 local Δy × %s → 设计px（1 世界单位 = 108 设计px；1600×900 屏上 1 设计px ≈ 0.8333px）。⛔ 原始值不可直接跨端比较。" % (fmt(ppu["oracle"], 4), fmt(ppu["replica"], 4)))
    L.append("")
    L.append("| 序号 | oracle 原始Δlocal | oracle 设计px | replica 原始Δlocal | replica 设计px | 差(复刻−原版) 设计px | 判读 |")
    L.append("| ---: | ---: | ---: | ---: | ---: | ---: | --- |")
    nr = 0
    for row in c["rows"]:
        if "rise_oracle_px" not in row:
            continue
        nr += 1
        L.append("| %d | %.6f | %.4f | %.6f | %.4f | %+.4f | %s |" % (
            row["key"][1], row["rise_oracle_raw"], row["rise_oracle_px"], row["rise_replica_raw"], row["rise_replica_px"],
            row["rise_diff_px"], "在容差内" if row["rise_ok"] else "**位移幅值/量纲超差**"))
    L.append("")
    L.append("位移幅值超差目标数：**%d / %d**（仅统计两端都有的目标）。" % (c.get("rise_bad", 0), nr))
    # ---- 响应观测：触发→首帧采样 / 首动（墙钟） ----
    L.append("")
    L.append("### 触发→首帧采样 / 首个可见变化（ms，墙钟，相对各自 trigger）")
    L.append("")
    L.append("| 场景 | oracle 首帧采样 | replica 首帧采样 | oracle 首动 | replica 首动 |")
    L.append("| --- | ---: | ---: | ---: | ---: |")
    for sc in sorted(set(row["key"][0] for row in c["rows"])):
        oo, rr = c["onsets"].get("oracle|" + sc), c["onsets"].get("replica|" + sc)
        fo, fr = c.get("first_sample_onsets", {}).get("oracle|" + sc), c.get("first_sample_onsets", {}).get("replica|" + sc)
        L.append("| %s | %s | %s | %s | %s |" % (sc, fmt(fo, 1), fmt(fr, 1), fmt(oo, 1), fmt(rr, 1)))
    if not useg:
        L.append("")
        L.append("| 序号 | 首变化差 ms | alpha50差 ms | alpha999差 ms | y到位差 ms | 全稳差 ms | 判读 |")
        L.append("| ---: | ---: | ---: | ---: | ---: | ---: | --- |")
    else:
        L.append("")
        L.append("墙钟逐采样点对齐差异（旧暂定容差 %s；此处只展示实时观感离散度，**不是**设计参数判读）：" % json.dumps(c["tol"], ensure_ascii=False))
        L.append("")
        L.append("| 序号 | 首变化差 ms | alpha50差 ms | alpha999差 ms | y到位差 ms | 全稳差 ms | 旧墙钟暂定容差下 |")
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
                 fmt(row["aligned_alpha999_diff"], 1), fmt(row["aligned_ydone_diff"], 1), fmt(row["aligned_done_diff"], 1), "、".join(flags) if flags else ("在暂定容差内" if not useg else "在旧暂定容差内")))
    L.append("")
    L.append("对齐后超差目标数（墙钟旧暂定容差）：%d / %d（仅统计两端都有的目标；oracle 独有目标见上）。" % (bad, len(c["rows"])))
    L.append("")
    sec = 3 if useg else 2
    if (not useg) and c["stagger"]:
        L.append("## 3. 逐卡错峰间隔（墙钟，相邻序号首动差）")
        L.append("")
        L.append("| 从→到 | oracle 间隔 ms | replica 间隔 ms | 差 ms |")
        L.append("| --- | ---: | ---: | ---: |")
        for s in c["stagger"]:
            L.append("| %d→%d | %s | %s | %s |" % (s["from"], s["to"], fmt(s["oracle_step_ms"], 1), fmt(s["replica_step_ms"], 1), fmt(s["step_diff_ms"], 1)))
        L.append("")
        sec = 4
    L.append("## %d. 各端原始逐卡指标（墙钟，相对各自触发，未对齐）" % sec)
    L.append("")
    L.append("| 端/序号 | 首变化 ms | alpha≥0.5 ms | alpha≥0.999 ms | y到位 ms | 全稳 ms | 起始升幅 px | 位置vs透明最大进度差 | 墙钟OutQuad拟合最大误差 | 活跃期最大帧间隔 ms |")
    L.append("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |")
    for side, summ in (("oracle", c["oracle"]), ("replica", c["replica"])):
        for t in summ["targets"]:
            L.append("| %s/%d | %s | %s | %s | %s | %s | %s | %s | %s | %s |" % (side, t["target"], fmt(t["t_first_change_ms"], 1), fmt(t["alpha50_ms"], 1), fmt(t["alpha999_ms"], 1), fmt(t["y_done_ms"], 1), fmt(t["fully_done_ms"], 1), fmt(t["rise_px"], 2), fmt(t["pos_vs_alpha_max_resid"], 4), fmt(t["outquad_wallfit_max_err"], 4), fmt(t["max_frame_gap_ms"], 1)))
    L.append("")
    if useg:
        L.append("> 口径（会话439）：墙钟 `t_ms`=realtimeSinceStartup；游戏时钟 `app_time_s`=Time.time（累计 scaled delta，单帧上限 0.333s）。两端动画实际都由 scaled delta 驱动，游戏时钟下所有重叠目标以 OutQuad(s,T) 拟合，起动错峰与时长即设计参数；墙钟仅反映各次运行真实卡顿的分布，逐采样点比较分辨率为一帧且不对称。原版只有 CanvasGroup.alpha；复刻另采 card/bar/label 三后端一致性（逐帧最大差 0）。")
    else:
        L.append("> 口径：离散逐帧采样，精度约一帧；两端都观察到页面构建首帧带来的大 delta（DOTween 按 scaled delta 推进），前几张的墙钟拟合因此偏差大，属真实运行现象，单列不改动画设计参数。原版只有 CanvasGroup.alpha；复刻另采 card/bar/label 三后端一致性。墙钟暂定容差非最终验收线。")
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
    print("selftest[wall] PASS: identical synthetic traces -> delay/alpha diffs within 1 frame; 40ms stagger mutation detected")
    # ---- 会话439 · 游戏时钟自测：同一游戏时钟曲线，不同墙钟 hitch 不应误判；真改 T/错峰必须检出 ----
    def synth_game(T_ms=700.0, stagger_ms=100.0, wall_hitch_ms=0.0, n=4, frame_ms=1000.0 / 170.0):
        rows = [{"kind": "meta", "schema": "wf-shell-trace/1", "side": "synthetic-game"}]
        for k in range(n):
            start = 1000.0 + stagger_ms * k
            i = 0
            while True:
                t = i * frame_ms
                i += 1
                if t > start + T_ms + 300.0:
                    break
                u = min(1.0, max(0.0, (t - start) / T_ms))
                p = 1.0 - (1.0 - u) ** 2
                wall = t + (wall_hitch_ms if t >= start + 10.0 else 0.0)
                rows.append({"kind": "sample", "scenario": "synthetic.game", "target": k, "cell": "c%d" % k,
                             "t_ms": wall, "app_time_s": t / 1000.0, "frame": i, "alpha": round(p, 6),
                             "y": 200.0 * (1.0 - p), "start_y": 200.0, "target_y": 0.0})
        return rows
    ga = synth_game(wall_hitch_ms=333.0); gb = synth_game(wall_hitch_ms=33.0)
    sg = summarize(ga)
    assert sg["game"]["available"] and abs(sg["game"]["T_ms_min"] - 700.0) < 0.05, sg["game"]
    cg = compare(ga, gb)
    assert cg["game_clock_used"] and cg["game_bad"] == 0, cg["rows"]
    assert any(abs(r["aligned_done_diff"] or 0) > 200.0 for r in cg["rows"]), "墙钟观测应体现 300ms hitch 差"
    ct = compare(ga, synth_game(T_ms=760.0))
    assert ct["game_bad"] == len(ct["rows"]), ct["rows"]
    cs = compare(ga, synth_game(stagger_ms=140.0))
    assert cs["game_bad"] > 0 and abs(cs["rows"][1]["game_start_diff_ms"] - 40.0) < 1e-3, cs["rows"][1].get("game_start_diff_ms")
    cw = compare(ga, gb, clock="wall")
    assert not cw["game_clock_used"]
    # 位移量纲自测：同一原始 Δ200，复刻若按世界单位（×108 设计px）而原版按设计px（×1）⇒ 合成4格全超差
    cm = compare(ga, gb, replica_px_per_unit=108.0)
    assert cm["rise_bad"] == len(cm["rows"]), cm["rise_bad"]
    assert abs(cm["rows"][0]["rise_diff_px"] - (200.0 * 108.0 - 200.0)) < 1e-6, cm["rows"][0]["rise_diff_px"]
    cok = compare(ga, gb, oracle_px_per_unit=1.0, replica_px_per_unit=1.0)
    assert cok["rise_bad"] == 0
    print("selftest[game] PASS: 墙钟 hitch 相差 300ms 的同曲线不误判；T 700→760ms 全格检出；错峰 100→140ms 检出 +40ms/格；--clock wall 仍可回退")
    print("selftest[rise] PASS: 原始Δ200在复刻世界单位(×108)对原版设计px(×1) ⇒ 4/4格超差 +21400设计px；单位一致时0超差")
    return 0

def main():
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest="cmd", required=True)
    ps = sub.add_parser("summarize"); ps.add_argument("trace"); ps.add_argument("--md"); ps.add_argument("--json")
    pc = sub.add_parser("compare"); pc.add_argument("oracle"); pc.add_argument("replica"); pc.add_argument("--out")
    pc.add_argument("--clock", choices=["auto", "wall", "game"], default="auto", help="auto=两端有 app_time_s 即用游戏时钟判动画参数；wall=退回旧墙钟暂定容差")
    pc.add_argument("--oracle-px-per-unit", type=float, default=None, help="oracle local Δy → 设计px 的倍率；缺省按 meta.side：oracle=1")
    pc.add_argument("--replica-px-per-unit", type=float, default=None, help="replica local Δy → 设计px 的倍率；缺省按 meta.side：replica=108（世界单位→设计px）")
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
        c = compare(load_trace(a.oracle), load_trace(a.replica), clock=a.clock,
                    oracle_px_per_unit=a.oracle_px_per_unit, replica_px_per_unit=a.replica_px_per_unit); md = md_compare(a.oracle, a.replica, c)
        if a.out:
            open(a.out, "w", encoding="utf-8", newline="\n").write(md)
        print(md)
        return 0
    return 2

if __name__ == "__main__":
    sys.exit(main())
