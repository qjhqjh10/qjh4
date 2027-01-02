#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""check_progress.py — 原子引擎基础框架实施方案 · 进度条/任务板机械重算自查（会话517 · V-VERIFY · M5-05）。

只读解析进度正本 `原子引擎_基础框架实施方案_20270102.md`：
  · §一 进度条：`**当前：X / Y ＝ Z%**`、20 格 ASCII bar、里程碑表的 分值/已完成；
  · §五 任务板：`### M?` 小节头（含声明权重/已完成）与逐任务行 `| ID | … | 分值 | 状态 |`。
重算规则（与正本 §一「进度更新规则」一致）：
  · 只有状态以 ✅ 开头的任务行计满分；🟡/⬜/⛔/↩️ 及任何其它状态均 0 分（↩️ 回退＝扣回）；
  · 里程碑分 ＝ 其下 ✅ 任务分值之和；总分 ＝ 全部 ✅ 任务之和；分母 ＝ 全部任务分值之和；
  · 百分比 ＝ 总分 / 分母 × 100，保留 1 位小数。
任何不一致（头部声明 vs 任务板重算、里程碑表 vs 任务板、小节头权重 vs 任务分值和、合计行、bar 百分数…）→ 退出码 1，并逐条列出。
本工具**永不改写实施方案**；`--write-summary` 只把重算结果按 Markdown 打到 stdout（或 `--out` 指定的旁路文件）。

用法：
  python -I -X utf8 tools/check_progress.py [--plan PATH] [--json] [--write-summary] [--out FILE]
默认 --plan = d:/4/Unity/资料/完全复刻/方案/原子引擎_基础框架实施方案_20270102.md
退出码：0 一致；1 不一致；2 读取/解析失败（结构不符合预期也按 2，避免把解析漏行当一致）。
"""
from __future__ import annotations

import argparse
import json
import os
import re
import sys

DEFAULT_PLAN = "d:/4/Unity/资料/完全复刻/方案/原子引擎_基础框架实施方案_20270102.md"
STATUS_OK = "✅"
STATUS_TODO = "⬜"
STATUS_WIP = "🟡"
STATUS_BLOCK = "⛔"
STATUS_REVERT = "↩"
KNOWN_STATUS = {STATUS_OK: "done", STATUS_TODO: "todo", STATUS_WIP: "wip", STATUS_BLOCK: "blocked", STATUS_REVERT: "reverted"}


class ParseError(Exception):
    pass


def _strip_md(cell: str) -> str:
    s = cell.strip()
    while len(s) >= 2 and s.startswith("**") and s.endswith("**"):
        s = s[2:-2].strip()
    if s.startswith("`") and s.endswith("`") and len(s) >= 2:
        s = s[1:-1].strip()
    return s


def _cells(line: str):
    t = line.strip()
    if not (t.startswith("|") and t.endswith("|")):
        raise ParseError("不是 Markdown 表格行：%r" % line[:80])
    return [c.strip() for c in t[1:-1].split("|")]


def _is_sep(cells) -> bool:
    return all(re.fullmatch(r":?-{2,}:?", c.strip()) for c in cells if c.strip() != "") and any(c.strip() for c in cells)


def _find_section(lines, prefix):
    start = None
    for i, ln in enumerate(lines):
        if ln.startswith(prefix):
            start = i
            break
    if start is None:
        raise ParseError("找不到章节：%s" % prefix)
    end = len(lines)
    for j in range(start + 1, len(lines)):
        if lines[j].startswith("## "):
            end = j
            break
    return start, end


def _status_of(cell: str) -> str:
    s = _strip_md(cell).strip()
    # 去掉可能的尾随变体选择符
    if s.startswith(STATUS_REVERT):
        return "reverted"
    for sym, name in KNOWN_STATUS.items():
        if s.startswith(sym):
            return name
    # 有些编辑器把 emoji 与文字间加空格：取首字符再判
    for sym, name in KNOWN_STATUS.items():
        if sym in s[:2]:
            return name
    raise ParseError("未知任务状态：%r" % cell[:40])


def _to_int(cell: str, what: str) -> int:
    s = _strip_md(cell).replace(" ", "")
    if not re.fullmatch(r"\d+", s):
        raise ParseError("%s 不是非负整数：%r" % (what, cell[:40]))
    return int(s)


def parse_plan(text: str) -> dict:
    lines = text.replace("\r\n", "\n").replace("\r", "\n").split("\n")
    warnings = []

    # ── §一 进度条 ────────────────────────────────────────────────────────────────
    a0, a1 = _find_section(lines, "## 一、进度条")
    sec1 = lines[a0:a1]
    cur = None
    bar = None
    bar_pct = None
    for ln in sec1:
        if cur is None:
            m = re.search(r"当前[：:]\s*(\d+)\s*/\s*(\d+)\s*[＝=]\s*([0-9]+(?:\.[0-9]+)?)\s*%", ln)
            if m:
                cur = {"done": int(m.group(1)), "total": int(m.group(2)), "pct": float(m.group(3)), "raw": ln.strip()}
        if bar is None:
            m = re.search(r"`\[([^\]`]*)\]\s*([0-9]+(?:\.[0-9]+)?)\s*%`", ln)
            if m:
                bar = m.group(1)
                bar_pct = float(m.group(2))
    if cur is None:
        raise ParseError("§一找不到「当前：X / Y ＝ Z%」声明")
    if bar is None:
        warnings.append("§一未找到 ASCII 进度条，仅核对数字")

    table_rows = []
    in_table = False
    for ln in sec1:
        if ln.strip().startswith("|"):
            cells = _cells(ln)
            if _is_sep(cells):
                continue
            if not in_table:
                in_table = True  # 表头
                continue
            table_rows.append(cells)
        elif in_table and not ln.strip().startswith("|"):
            if ln.strip() == "":
                continue
            # 表格结束后不再收
            in_table = False
    mile_table = {}
    total_row = None
    for cells in table_rows:
        first = _strip_md(cells[0])
        if re.fullmatch(r"M\d+", first):
            if len(cells) < 5:
                raise ParseError("§一里程碑表行少于 5 列：%r" % cells[:2])
            mile_table[first] = {
                "weight": _to_int(cells[2], "§一 %s 分值" % first),
                "done": _to_int(cells[3], "§一 %s 已完成" % first),
                "status": _strip_md(cells[4]),
            }
        elif "合计" in first:
            if len(cells) < 5:
                raise ParseError("§一合计行列数不足")
            total_row = {
                "weight": _to_int(cells[2], "§一合计分值"),
                "done": _to_int(cells[3], "§一合计已完成"),
                "pct_text": _strip_md(cells[4]),
            }
    if not mile_table:
        raise ParseError("§一里程碑表为空")

    # ── §五 任务板 ────────────────────────────────────────────────────────────────
    b0, b1 = _find_section(lines, "## 五、任务板")
    sec5 = lines[b0:b1]
    headers = {}
    tasks = []
    cur_m = None
    seen_ids = set()

    head_re = re.compile(r"^###\s+(M\d+)\s*·\s*(.*?)（([^）]*)）\s*$")
    for ln in sec5:
        hm = head_re.match(ln.strip())
        if hm:
            mid, title, info = hm.group(1), hm.group(2).strip(), hm.group(3).strip()
            hw = None
            hdr_done = None
            mfull = re.search(r"(\d+)\s*/\s*(\d+)\s*分", info)
            if mfull:
                hw = int(mfull.group(2))
                hdr_done = int(mfull.group(1))
            else:
                mw = re.search(r"(\d+)\s*分", info)
                if mw:
                    hw = int(mw.group(1))
                mp = re.search(r"(\d+)\s*/\s*(\d+)", info)
                if mp:
                    hdr_done = int(mp.group(1))
                    if hw is None:
                        hw = int(mp.group(2))
            headers[mid] = {"title": title, "info": info, "weight": hw, "done_declared": hdr_done,
                            "has_ok_mark": STATUS_OK in info, "line": ln.strip()}
            cur_m = mid
            continue
        if ln.startswith("### "):
            # 其它三级标题（如未来新增小节）不归属任何里程碑
            cur_m = None
            continue
        if not ln.strip().startswith("|"):
            continue
        cells = _cells(ln)
        if _is_sep(cells):
            continue
        first = _strip_md(cells[0])
        if first == "ID":
            continue
        if not re.fullmatch(r"M\d+-[0-9]+[a-zA-Z]?", first):
            continue
        if len(cells) < 4:
            raise ParseError("任务行 %s 列数不足：%r" % (first, ln[:80]))
        if first in seen_ids:
            raise ParseError("任务 ID 重复：%s" % first)
        seen_ids.add(first)
        mid = first.split("-", 1)[0]
        if cur_m is None:
            raise ParseError("任务行 %s 不在任何 ### M? 小节下" % first)
        if mid != cur_m:
            raise ParseError("任务行 %s 出现在 %s 小节内（编号与前缀不符）" % (first, cur_m))
        pts = _to_int(cells[-2], "%s 分值" % first)
        st = _status_of(cells[-1])
        raw_status = _strip_md(cells[-1]).strip()
        tasks.append({"id": first, "milestone": mid, "points": pts, "status": st, "status_raw": raw_status,
                      "cells": len(cells)})
    if not tasks:
        raise ParseError("§五任务板未解析到任何任务行")

    # ── 重算 ────────────────────────────────────────────────────────────────────
    errors = []
    milestones = []
    total_weight = 0
    total_done = 0
    for mid in sorted(set(list(mile_table.keys()) + [t["milestone"] for t in tasks] + list(headers.keys())),
                      key=lambda x: int(x[1:])):
        ts = [t for t in tasks if t["milestone"] == mid]
        w = sum(t["points"] for t in ts)
        d = sum(t["points"] for t in ts if t["status"] == "done")
        ok_n = sum(1 for t in ts if t["status"] == "done")
        total_weight += w
        total_done += d
        entry = {"id": mid, "weight": w, "done": d, "tasks_done": ok_n, "tasks_total": len(ts),
                 "tasks": [{"id": t["id"], "points": t["points"], "status": t["status"]} for t in ts]}
        milestones.append(entry)
        if not ts and w == 0 and mid not in mile_table:
            continue
        if mid not in mile_table:
            errors.append("%s：任务板有任务但 §一里程碑表缺该行" % mid)
        else:
            mt = mile_table[mid]
            if mt["weight"] != w:
                errors.append("%s：§一里程碑表分值 %d ≠ 任务板分值和 %d" % (mid, mt["weight"], w))
            if mt["done"] != d:
                errors.append("%s：§一里程碑表已完成 %d ≠ 任务板 ✅ 重算 %d" % (mid, mt["done"], d))
            if d == w and w > 0 and STATUS_OK not in mt["status"]:
                errors.append("%s：重算已满分但 §一状态不是 ✅（%r）" % (mid, mt["status"]))
            if d < w and STATUS_OK in mt["status"]:
                errors.append("%s：§一状态标 ✅ 但重算 %d/%d 未满分" % (mid, d, w))
        if mid not in headers:
            errors.append("%s：§五缺 ### %s 小节头" % (mid, mid))
        else:
            hd = headers[mid]
            if hd["weight"] is None:
                errors.append("%s：§五小节头缺声明权重（%r）" % (mid, hd["info"]))
            elif hd["weight"] != w:
                errors.append("%s：§五小节头权重 %d ≠ 任务板分值和 %d" % (mid, hd["weight"], w))
            if hd["done_declared"] is None:
                errors.append("%s：§五小节头缺声明已完成（%r）" % (mid, hd["info"]))
            elif hd["done_declared"] != d:
                errors.append("%s：§五小节头声明已完成 %d ≠ 任务板 ✅ 重算 %d" % (mid, hd["done_declared"], d))
            if (d == w and w > 0) != hd["has_ok_mark"]:
                errors.append("%s：§五小节头 %s 标记与重算 %d/%d 不符" % (mid, "✅" if hd["has_ok_mark"] else "非✅", d, w))
    for mid in mile_table:
        if not any(t["milestone"] == mid for t in tasks) and mid not in headers:
            errors.append("%s：仅见于 §一里程碑表，任务板与小节头均无" % mid)

    if total_weight <= 0:
        raise ParseError("任务分值和为 0")
    computed_pct = total_done * 100.0 / total_weight
    computed_pct_text = "%.1f%%" % computed_pct

    # 声明 vs 重算
    if cur["total"] != total_weight:
        errors.append("头部声明分母 %d ≠ 任务板分值和 %d" % (cur["total"], total_weight))
    if cur["done"] != total_done:
        errors.append("头部声明已完成 %d ≠ 任务板 ✅ 重算 %d" % (cur["done"], total_done))
    if abs(cur["pct"] - computed_pct) > 0.05 + 1e-9:
        errors.append("头部声明百分比 %.1f%% ≠ 重算 %.4f%%（显示 %.1f%%）" % (cur["pct"], computed_pct, computed_pct))
    if total_row is None:
        errors.append("§一里程碑表缺「合计」行")
    else:
        if total_row["weight"] != total_weight:
            errors.append("§一合计行分值 %d ≠ 任务板分值和 %d" % (total_row["weight"], total_weight))
        if total_row["done"] != total_done:
            errors.append("§一合计行已完成 %d ≠ 任务板 ✅ 重算 %d" % (total_row["done"], total_done))
        if total_row["pct_text"] != computed_pct_text:
            errors.append("§一合计行百分比文本 %r ≠ 重算 %r" % (total_row["pct_text"], computed_pct_text))
    if sum(v["done"] for v in mile_table.values()) != total_done:
        errors.append("§一各里程碑「已完成」之和 %d ≠ 任务板 ✅ 重算 %d" % (sum(v["done"] for v in mile_table.values()), total_done))
    if bar_pct is not None:
        # bar 用整数百分比四舍五入显示
        if abs(bar_pct - computed_pct) >= 0.5 + 1e-9:
            errors.append("ASCII 进度条百分比 %g%% ≠ 重算 %.4f%%" % (bar_pct, computed_pct))
        if bar is not None:
            cells_n = len(bar)
            expect_n = 20
            if cells_n != expect_n:
                warnings.append("ASCII 进度条格数 %d（正本注明 20 格，仅提示）" % cells_n)
            full = int(bar.count("█"))
            expect_full = int(total_done * expect_n // total_weight)
            if full != expect_full:
                errors.append("ASCII 进度条满格数 %d ≠ floor(%d/%d×20)=%d" % (full, total_done, total_weight, expect_full))

    return {
        "plan": None,
        "declared": cur,
        "bar": {"cells": bar, "pct": bar_pct},
        "computed": {"done": total_done, "total": total_weight, "pct": round(computed_pct, 4), "pct_text": computed_pct_text,
                     "tasks_done": sum(1 for t in tasks if t["status"] == "done"), "tasks_total": len(tasks)},
        "milestones": milestones,
        "tasks": tasks,
        "total_row": total_row,
        "mile_table": mile_table,
        "headers": {k: {kk: vv for kk, vv in v.items() if kk != "title"} for k, v in headers.items()},
        "errors": errors,
        "warnings": warnings,
        "consistent": len(errors) == 0,
    }


def render_human(res: dict) -> str:
    out = []
    d, c = res["declared"], res["computed"]
    out.append("实施方案进度自查 · %s" % res["plan"])
    out.append("  头部声明: %d / %d ＝ %.1f%%   bar=[%s] %s%%" % (d["done"], d["total"], d["pct"], res["bar"]["cells"] or "", res["bar"]["pct"] if res["bar"]["pct"] is not None else "?"))
    out.append("  任务板重算: %d / %d ＝ %s   任务 ✅ %d/%d" % (c["done"], c["total"], c["pct_text"], c["tasks_done"], c["tasks_total"]))
    out.append("  %-4s %-8s %-8s %-10s %-8s %s" % ("里程碑", "重算", "声明(§一)", "小节头", "任务✅", "状态分布"))
    for m in res["milestones"]:
        mt = res["mile_table"].get(m["id"])
        decl = "—" if mt is None else "%d/%d" % (mt["done"], mt["weight"])
        hdr = res["headers"].get(m["id"])
        htxt = "—" if hdr is None else ("%s/%s%s" % (hdr["done_declared"], hdr["weight"], " ✅" if hdr["has_ok_mark"] else ""))
        # status distribution
        dist = {}
        for t in m["tasks"]:
            dist[t["status"]] = dist.get(t["status"], 0) + 1
        out.append("  %-4s %-8s %-8s %-10s %-8s %s" % (m["id"], "%d/%d" % (m["done"], m["weight"]), decl, htxt, "%d/%d" % (m["tasks_done"], m["tasks_total"]), ",".join("%s=%d" % kv for kv in sorted(dist.items()))))
    for w in res["warnings"]:
        out.append("  WARN: " + w)
    if res["errors"]:
        out.append("  不一致 %d 项：" % len(res["errors"]))
        for e in res["errors"]:
            out.append("    - " + e)
        out.append("RESULT: INCONSISTENT (exit 1)")
    else:
        out.append("RESULT: CONSISTENT · 进度 %d/%d ＝ %s (exit 0)" % (c["done"], c["total"], c["pct_text"]))
    return "\n".join(out)


def render_summary_md(res: dict) -> str:
    c = res["computed"]
    out = ["**进度机械重算（check_progress.py 只读）：%d / %d ＝ %s**" % (c["done"], c["total"], c["pct_text"]), ""]
    out.append("| 里程碑 | 分值 | 已完成(重算) | 声明(§一) | 小节头声明 | 任务 ✅/总 | 结论 |")
    out.append("| --- | ---: | ---: | ---: | --- | --- | --- |")
    # re-attach declared table values is not stored per milestone; derive from headers only and errors
    for m, hdr in zip(res["milestones"], [res["headers"].get(m["id"]) for m in res["milestones"]]):
        htxt = "—" if hdr is None else "%s/%s%s" % (hdr["done_declared"], hdr["weight"], " ✅" if hdr["has_ok_mark"] else "")
        mt = res["mile_table"].get(m["id"])
        decl = "—" if mt is None else "%d/%d" % (mt["done"], mt["weight"])
        ok_mark = "✅" if m["done"] == m["weight"] else "未满"
        if m["done"] == m["weight"] and not (mt is not None and STATUS_OK in mt["status"]):
            ok_mark = "不一致"
        out.append("| %s | %d | %d | %s | %s | %d/%d | %s |" % (m["id"], m["weight"], m["done"], decl, htxt, m["tasks_done"], m["tasks_total"], ok_mark))
    out.append("| **合计** | **%d** | **%d** | **%s** | | **%d/%d** | **%s** |" % (c["total"], c["done"], c["pct_text"], c["tasks_done"], c["tasks_total"], "一致" if res["consistent"] else "不一致"))
    out.append("")
    out.append("- 正本声明：%d / %d ＝ %.1f%%；bar `[%s] %s%%`" % (res["declared"]["done"], res["declared"]["total"], res["declared"]["pct"], res["bar"]["cells"] or "", res["bar"]["pct"]))
    if res["errors"]:
        out.append("- 不一致：")
        for e in res["errors"]:
            out.append("  - " + e)
    else:
        out.append("- 结论：头部声明、§一里程碑表/合计行、§五小节头与任务板逐项一致（不一致 0 项）。")
    for w in res["warnings"]:
        out.append("- 提示：" + w)
    return "\n".join(out)


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description="原子引擎基础框架实施方案 · 进度机械重算自查（只读）")
    ap.add_argument("--plan", default=DEFAULT_PLAN, help="实施方案 md 路径（默认正本）")
    ap.add_argument("--json", action="store_true", help="输出 JSON")
    ap.add_argument("--write-summary", action="store_true", help="按 Markdown 打印重算摘要（不改原文；可配 --out 写旁路文件）")
    ap.add_argument("--out", default=None, help="把 --write-summary 的 Markdown 摘要写到该旁路文件（绝不写回正本）")
    ns = ap.parse_args(argv)
    try:
        with open(ns.plan, "r", encoding="utf-8-sig") as f:
            text = f.read()
    except OSError as e:
        print("FATAL: 读不到实施方案：%s（%s）" % (ns.plan, e), file=sys.stderr)
        return 2
    try:
        res = parse_plan(text)
    except ParseError as e:
        print("FATAL: 解析失败：%s" % e, file=sys.stderr)
        return 2
    res["plan"] = os.path.abspath(ns.plan)
    if ns.out and os.path.abspath(ns.out) == os.path.abspath(ns.plan):
        print("FATAL: --out 不能指向正本", file=sys.stderr)
        return 2
    md = render_summary_md(res)
    if ns.out:
        with open(ns.out, "w", encoding="utf-8", newline="\n") as f:
            f.write(md + "\n")
    if ns.json:
        print(json.dumps(res, ensure_ascii=False, indent=1))
    elif ns.write_summary:
        print(md)
    else:
        print(render_human(res))
    return 0 if res["consistent"] else 1


if __name__ == "__main__":
    sys.exit(main())
