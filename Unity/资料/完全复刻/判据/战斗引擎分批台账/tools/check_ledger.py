#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""战斗引擎分批台账 · 只读校验 + 进度摘要生成（B00 初始化配套工具）。

默认行为
  * 只读校验同目录（台账根 = 本脚本上一级）的 6 份 TSV：
      card_landing_v50.tsv / ability_rows_v50.tsv / env_cards_39.tsv / batch_matrix.tsv
      issues.tsv / evidence_index.tsv
  * 校验编码（UTF-8 BOM + LF + 末尾换行）、列数、唯一键、行数、批归属互斥与合计、
    批矩阵与逐行现算一致、运行列取值与引用完整、issues/evidence_index 结构。
  * 用台账当前 row_status / env row_status 重新生成 progress_summary.md（稳定输出，无运行时间戳）。
  * 除 progress_summary.md 外不写任何文件；不改产品源码/卡表/证据种子/账本正本/交接/报告/方案。

可选参数
  --verify-hashes   重新计算 evidence_index.tsv 中每个文件的 sha256/md5/size 并与登记值比对
                    （会读取约 GB 级日志，耗时数秒；默认只校验文件存在与哈希格式）。
  --strict-initial  断言台账仍是 2026-12-29 B00 初始静态映射（逐行 row_status/current_owner
                    等于由盘点落点推出的初始值，且分布为 已实现(Editor绿)=47 / 未开工(待批)=1766 /
                    GAP登记=1；env 的 row_status 等于 oracle_status 的初始映射）。
                    主对话日后按证据推进状态后不要再加此开关。
  --no-write        只校验/打印，不重写 progress_summary.md。
  --quiet           精简标准输出（仍打印错误与最终结果）。

退出码：0 = 全部校验通过；1 = 有错误；2 = 参数/致命读取错误。
"""
from __future__ import annotations

import argparse
import codecs
import datetime as _dt
import hashlib
import os
import re
import sys
from collections import Counter, OrderedDict, defaultdict
from pathlib import Path

LEDGER = Path(__file__).resolve().parents[1]
REPO = LEDGER.parents[4]
SEED_DIR = REPO / "_tmp_view" / "s469_plan"
BOM = codecs.BOM_UTF8
BASELINE_DATE = "2026-12-29"

# ---------------------------------------------------------------------------
# 冻结 schema 与基线期望（来自方案 §2/§3/§6/§9 与 s469 盘点）
# ---------------------------------------------------------------------------
CARD_INV_HDR = ["card_id", "name", "army", "card_type", "rarity", "visible", "trigger", "chosenAbility",
                "ability_rows", "impl_path", "evidence_notes", "name_zh", "visibility_tier", "official",
                "normal_rows", "active_rows", "alt_rows", "has_active_flag", "trigger_names", "ca_normal",
                "ca_active_alt", "batch_ids", "row_landing_set", "old_audit_verdict"]
ROW_INV_HDR = ["row_uid", "card_id", "name", "card_type", "faction", "visible", "ctx", "ability_index",
               "logic_index", "trigger", "trigger_name", "ca", "ca_name", "batch_id", "row_landing", "row_evidence"]
ROW_RUN_HDR = ["row_status", "current_owner", "owner", "evidence_ids", "issue_ids", "updated_at", "run_notes"]
ROW_HDR = ROW_INV_HDR + ROW_RUN_HDR
ENV_INV_HDR = ["env_id", "name", "name_zh", "faction", "impl_trigger", "ca_codes", "impl_lane", "editor_status",
               "oracle_status", "oracle_evidence", "player_evidence", "notes"]
ENV_RUN_HDR = ["row_status", "owner", "evidence_ids", "issue_ids", "updated_at", "run_notes"]
ENV_HDR = ENV_INV_HDR + ENV_RUN_HDR
MATRIX_HDR = ["batch_id", "rows", "cards", "visible_rows", "visible_cards", "contexts", "ca_rows", "row_types",
              "triggers_top", "notes"]
ISSUE_HDR = ["issue_id", "batch_id", "card_id", "row_uid", "ca", "trigger", "context", "shape", "symptom",
             "discovered_by", "severity", "status", "classification", "owner", "found_at", "fixed_at", "closed_at",
             "original_truth_ref", "replica_actual", "diff_summary", "evidence", "fix_commit_or_diff_ref",
             "evidence_after", "notes"]
EVIDENCE_HDR = ["evidence_id", "batch_id", "kind", "level", "path", "locator", "key_reading", "sha256", "md5",
                "size_bytes", "source_run", "collector", "collected_at", "notes"]

# 13 个互斥行批：id -> (展示名, 波次, 期望行数, 期望卡数, 期望可见卡数)
ROW_BATCHES = OrderedDict([
    ("B02_damage_heal", ("伤害与治疗族", "第1波", 311, 261, 227)),
    ("B03_stat_cost_buff", ("属性/费用数值增益族", "第2波", 355, 307, 246)),
    ("B04_trait_special_buff", ("特性/关键词/特殊附魔式增益族", "第2波", 328, 283, 252)),
    ("B05_control_leave", ("控制/离场/移动族", "第2波", 67, 62, 57)),
    ("B06_draw_deck", ("抽牌/牌库流转族", "第2波", 100, 81, 71)),
    ("B07_hand_mana", ("手牌增益/资源族", "第2波", 71, 63, 57)),
    ("B08_summon_reanimate", ("战场召唤/复活族", "第3波", 108, 77, 68)),
    ("B09_create_autoplay", ("造牌入手/自动打出族", "第3波", 91, 75, 58)),
    ("B10_talent_grant", ("天赋牌发放族", "第3波", 96, 96, 96)),
    ("B11_active_alt", ("主动能力与替代行动族", "第4波", 193, 132, 132)),
    ("B12_dispatch_script", ("后续结算/脚本化攻击/选择玩牌族", "第4波", 63, 57, 47)),
    ("B13_trigger_effects", ("触发衍生/特殊效果族", "第4波", 21, 21, 21)),
    ("B14_vfx_only", ("仅表现/空效果核销", "第4波尾", 10, 10, 5)),
])
CROSS_BATCHES = OrderedDict([
    ("B00_baseline_ledger", "基线冻结·台账·对拍工具（第0步，无产品改动）"),
    ("B01_env39", "环境卡39全链收口（独立39卡，不占1814行）"),
    ("B15_static_passive", "被动/静态关键词/光环/费用层（横切专项，不独占行；台账尚未建表）"),
    ("B16_full_reconcile", "整块同剧本逐拍对账与全量总验收（横切最终门，不独占行）"),
])
ALL_BATCHES = list(CROSS_BATCHES.keys()) + list(ROW_BATCHES.keys())

EXPECTED = {
    "cards_total": 1142, "cards_official": 1129, "cards_visible": 1005, "cards_hidden_official": 124,
    "cards_self_designed": 13, "cards_with_rows": 1044, "cards_no_rows": 98,
    "rows_total": 1814, "rows_normal": 1621, "rows_active": 192, "rows_alt": 1,
    "env_total": 39, "batches": 13,
}
IMPL_PATH_COUNTS = OrderedDict([
    ("legacy_generic_fallback", 996), ("exempt_no_effect_tree", 85), ("mixed_direct_active", 32),
    ("structured_pilot", 15), ("gap_confirmed", 1), ("self_designed_extension", 13),
])

# 盘点落点 -> (初始 row_status, 初始 current_owner)
INITIAL_ROW = OrderedDict([
    ("structured_data_driven_whitelist", ("已实现(Editor绿)", "structured_whitelist")),
    ("dedicated_direct_active_ca462", ("已实现(Editor绿)", "direct_active_ca462")),
    ("dedicated_direct_active_ca320", ("已实现(Editor绿)", "direct_active_ca320")),
    ("unknown_generic_text_main", ("未开工(待批)", "generic_text_unknown")),
    ("unknown_legacy_active_ops", ("未开工(待批)", "active_ops_unknown")),
    ("unknown_pending_vfx_only_check", ("未开工(待批)", "pending_vfx_check")),
    ("fallback_dedicated_ca50_text_empty", ("未开工(待批)", "fallback_ca50")),
    ("confirmed_gap", ("GAP登记", "gap_none")),
])
INITIAL_ROW_COUNTS = OrderedDict([
    ("已实现(Editor绿)", 47), ("未开工(待批)", 1766), ("GAP登记", 1),
])

ROW_STATUS_ORDER = ["已实现(Editor绿)", "未开工(待批)", "GAP登记", "实现中", "已实现(typecheck绿)", "有问题", "修复中",
                    "待复验", "待验收", "验收中", "实现关闭", "批验收通过（代理验收）", "免测（证据）"]
ROW_STATUS_ALLOWED = set(ROW_STATUS_ORDER)
ROW_STATUS_DESC = {
    "已实现(Editor绿)": "代码落点/owner确认且Editor断言绿（实现级）；不等于原版动态一致，也不等于验收通过",
    "未开工(待批)": "尚无确认的结构化/直派owner，待所属批实现；初始含旧正文/旧主动路、ca3仅表现待核、条件性ca50兜底",
    "GAP登记": "已确认缺口并登记issues，必须修；不等于已修复",
    "实现中": "实现施工进行中（实现级）",
    "已实现(typecheck绿)": "仅类型检查通过（实现级，仍待Editor/验收）",
    "有问题": "批验收/对拍发现问题，待集中修",
    "修复中": "集中修复窗口处理中",
    "待复验": "修复后待复跑本批全部验收场景",
    "待验收": "实现级完成，待批验收/对拍",
    "验收中": "批验收/对拍进行中",
    "实现关闭": "实现级已关闭；仍未必批验收通过",
    "批验收通过（代理验收）": "方案§7.3口径的批验收通过（代理验收，用户保留反馈权）；须有证据且关联issues已关闭/归档",
    "免测（证据）": "有证据归档为免测；须带evidence_id",
}
# 任何“不止于未开工/施工中”的状态都要有 evidence_id（方案§6.3）
EVIDENCE_REQUIRED_STATUS = {"已实现(typecheck绿)", "已实现(Editor绿)", "待验收", "验收中", "实现关闭",
                            "批验收通过（代理验收）", "免测（证据）", "待复验"}
ACCEPTED_STATUS = "批验收通过（代理验收）"
CLOSED_ISSUE_STATUS = {"closed", "archived_not_a_bug"}

ENV_ORACLE_ALLOWED = OrderedDict([
    ("conclusive(有结论性原版动态读数)", "已实现(Editor绿)·动态结论明确"),
    ("partial(部分结论；641未定)", "已实现(Editor绿)·动态部分结论"),
    ("undetermined(读数未定)", "已实现(Editor绿)·动态读数未定"),
    ("not_sampled(未采)", "已实现(Editor绿)·动态未采"),
])
ENV_ORACLE_COUNTS = {"conclusive(有结论性原版动态读数)": 18, "partial(部分结论；641未定)": 1,
                     "undetermined(读数未定)": 1, "not_sampled(未采)": 19}
ENV_STATUS_ALLOWED = set(ENV_ORACLE_ALLOWED.values()) | {"有问题", "修复中", "待复验", "待验收", "验收中", "实现关闭", ACCEPTED_STATUS}

ISSUE_STATUS_ALLOWED = {"open", "triaged", "batch_fixing", "fixed_pending_reverify", "closed", "archived_not_a_bug", "deferred_need_user"}
ISSUE_CLASS_ALLOWED = {"replica_bug", "original_behavior_copy", "fixture_or_expectation_error", "doc_stale", "insufficient_evidence"}
ISSUE_SEVERITY_ALLOWED = {"P0", "P1", "P2", "P3"}
ISSUE_DISCOVERED_ALLOWED = {"oracle", "editor", "player_natural", "player_injected", "static_review"}
EVIDENCE_KIND_ALLOWED = ["editor", "build", "player_natural", "player_injected", "oracle", "static", "inventory", "diff"]
EVIDENCE_LEVEL_ALLOWED = {"L0a", "L0b", "L1", "L2", "L3", "BASE"}

RE_EVID = re.compile(r"^EV-[A-Z0-9][A-Z0-9-]*$")
RE_ISSUE = re.compile(r"^B(\d\d)-I\d{3}$")
RE_DATE = re.compile(r"^\d{4}-\d{2}-\d{2}$")
RE_HEX64 = re.compile(r"^[0-9a-f]{64}$")
RE_HEX32 = re.compile(r"^[0-9a-f]{32}$")
RE_CODE_LIST = re.compile(r"^\d+(;\d+)*$")

# ---------------------------------------------------------------------------
# 结果收集
# ---------------------------------------------------------------------------
PASSED = []
WARNINGS = []
ERRORS = []
INFO = []


def ok(label, detail=""):
    PASSED.append((label, detail))


def warn(label, detail=""):
    WARNINGS.append((label, detail))


def err(label, detail=""):
    ERRORS.append((label, detail))


def check(cond, label, detail=""):
    if cond:
        ok(label, detail)
    else:
        err(label, detail)
    return cond


# ---------------------------------------------------------------------------
# 工具
# ---------------------------------------------------------------------------
def valid_date(s):
    if not RE_DATE.match(s or ""):
        return False
    try:
        _dt.date.fromisoformat(s)
        return True
    except ValueError:
        return False


def split_ids(s):
    return [x for x in (s or "").split(";") if x != ""]


def pct(n, total):
    return "%.2f%%" % (100.0 * n / total) if total else "0.00%"


def md_cell(v):
    """Markdown 表格单元格：不允许裸竖线/换行（本台账内容也应无）。"""
    return str(v).replace("|", "／").replace("\n", " ").replace("\r", " ")


def md_row(cells):
    return "| " + " | ".join(md_cell(c) for c in cells) + " |"


def md_table(headers, rows):
    out = [md_row(headers), "|" + "|".join(["---"] * len(headers)) + "|"]
    out.extend(md_row(r) for r in rows)
    return out


# ---------------------------------------------------------------------------
# TSV 读取与格式校验
# ---------------------------------------------------------------------------
def read_ledger_tsv(filename, expected_header):
    """严格读 TSV：UTF-8 BOM + LF + 末尾换行 + 每行列数一致。返回 (header, rows, meta)。"""
    path = LEDGER / filename
    label = "TSV规范 " + filename
    if not path.is_file():
        err(label, "文件不存在: %s" % path)
        return None, None, None
    raw = path.read_bytes()
    problems = []
    if not raw.startswith(BOM):
        problems.append("缺UTF-8 BOM")
    if b"\r" in raw:
        problems.append("含CR(非纯LF)")
    if not raw.endswith(b"\n"):
        problems.append("末尾无换行")
    try:
        text = raw.decode("utf-8-sig")
    except UnicodeDecodeError as e:
        err(label, "非合法UTF-8: %s" % e)
        return None, None, None
    body = text[len("\ufeff"):] if text.startswith("\ufeff") else text
    if not body.endswith("\n"):
        body_check = body
    else:
        body_check = body[:-1]
    lines = body_check.split("\n") if body_check != "" else []
    rows = [ln.split("\t") for ln in lines]
    if not rows:
        err(label, "空文件")
        return None, None, None
    header = rows[0]
    data = rows[1:]
    colcounts = Counter(len(r) for r in rows)
    if len(colcounts) != 1:
        bad = [(i + 1, len(r)) for i, r in enumerate(rows) if len(r) != len(header)][:10]
        problems.append("列数不一致(header=%d) 前几处行号/列数=%s" % (len(header), bad))
    if len(set(header)) != len(header):
        problems.append("表头有重复列名")
    if header != expected_header:
        missing = [h for h in expected_header if h not in header]
        extra = [h for h in header if h not in expected_header]
        problems.append("表头与冻结schema不一致 missing=%s extra=%s order_equal=%s" % (missing, extra, header == expected_header))
    if problems:
        err(label, "；".join(problems))
    else:
        ok(label, "%d数据行 × %d列；UTF-8 BOM；LF；末尾换行；列数一致" % (len(data), len(header)))
    return header, data, {"bytes": len(raw), "data_rows": len(data), "cols": len(header)}


def read_matrix_row(header, data):
    return [dict(zip(header, r)) for r in data]


# ---------------------------------------------------------------------------
# 主校验
# ---------------------------------------------------------------------------
def main(argv=None):
    ap = argparse.ArgumentParser(description="战斗引擎分批台账只读校验 + progress_summary 生成")
    ap.add_argument("--verify-hashes", action="store_true", help="复算 evidence_index 所有文件的 sha256/md5/size")
    ap.add_argument("--strict-initial", action="store_true", help="断言仍为B00初始静态映射（更新状态后勿用）")
    ap.add_argument("--no-write", action="store_true", help="不重写 progress_summary.md")
    ap.add_argument("--quiet", action="store_true")
    args = ap.parse_args(argv)

    if not (LEDGER / "tools" / "check_ledger.py").is_file():
        print("FATAL: 台账目录定位异常: %s" % LEDGER, file=sys.stderr)
        return 2

    # ---------------- 读取并校验 6 份 TSV 格式 ----------------
    parsed = {}
    for fn, hdr in [("card_landing_v50.tsv", CARD_INV_HDR), ("ability_rows_v50.tsv", ROW_HDR),
                    ("env_cards_39.tsv", ENV_HDR), ("batch_matrix.tsv", MATRIX_HDR),
                    ("issues.tsv", ISSUE_HDR), ("evidence_index.tsv", EVIDENCE_HDR)]:
        parsed[fn] = read_ledger_tsv(fn, hdr)
    if ERRORS:
        return report(args, None)

    cards = [dict(zip(CARD_INV_HDR, r)) for r in parsed["card_landing_v50.tsv"][1]]
    rows = [dict(zip(ROW_HDR, r)) for r in parsed["ability_rows_v50.tsv"][1]]
    env = [dict(zip(ENV_HDR, r)) for r in parsed["env_cards_39.tsv"][1]]
    matrix = [dict(zip(MATRIX_HDR, r)) for r in parsed["batch_matrix.tsv"][1]]
    issues = [dict(zip(ISSUE_HDR, r)) for r in parsed["issues.tsv"][1]]
    evidence = [dict(zip(EVIDENCE_HDR, r)) for r in parsed["evidence_index.tsv"][1]]

    # ---------------- evidence_index.tsv ----------------
    ev_by_id = {}
    bad_ev = []
    for i, e in enumerate(evidence, 2):
        eid = e["evidence_id"]
        if not RE_EVID.match(eid):
            bad_ev.append("行%d evidence_id格式:%r" % (i, eid))
        if eid in ev_by_id:
            bad_ev.append("行%d evidence_id重复:%s" % (i, eid))
        ev_by_id[eid] = e
    check(not bad_ev, "evidence_id 唯一且格式合法", "entries=%d unique=%d" % (len(evidence), len(ev_by_id)) if not bad_ev else "；".join(bad_ev[:8]))

    ev_problems = []
    for i, e in enumerate(evidence, 2):
        for k in ("evidence_id", "batch_id", "kind", "level", "path", "key_reading", "sha256", "md5", "size_bytes",
                  "source_run", "collector", "collected_at"):
            if not str(e[k]).strip():
                ev_problems.append("行%d %s 为空" % (i, k))
        if e["batch_id"] not in ALL_BATCHES:
            ev_problems.append("行%d 未知batch_id=%s" % (i, e["batch_id"]))
        if e["kind"] not in EVIDENCE_KIND_ALLOWED:
            ev_problems.append("行%d 未知kind=%s" % (i, e["kind"]))
        if e["level"] not in EVIDENCE_LEVEL_ALLOWED:
            ev_problems.append("行%d 未知level=%s" % (i, e["level"]))
        if not RE_HEX64.match(e["sha256"]):
            ev_problems.append("行%d sha256非64位小写hex" % i)
        if not RE_HEX32.match(e["md5"]):
            ev_problems.append("行%d md5非32位小写hex" % i)
        if not (str(e["size_bytes"]).isdigit() and int(e["size_bytes"]) > 0):
            ev_problems.append("行%d size_bytes非正整数" % i)
        if not valid_date(e["collected_at"]):
            ev_problems.append("行%d collected_at非YYYY-MM-DD" % i)
        if os.path.isabs(e["path"]) or "\\" in e["path"] or ".." in e["path"].split("/"):
            ev_problems.append("行%d path须为相对d:/4的正斜杠路径: %s" % (i, e["path"]))
        else:
            p = REPO / e["path"]
            if not p.is_file():
                ev_problems.append("行%d 证据文件不存在: %s" % (i, e["path"]))
    check(not ev_problems, "evidence_index.tsv 字段/枚举/路径", "sha256+md5+size 已登记；相对路径文件均存在" if not ev_problems else "；".join(ev_problems[:12]))

    if args.verify_hashes:
        # 证据哈希是 2026-12-29 B00 初始化时点的快照。日志/盘点种子等冻结产物若变了=错误；
        # 产品工作树源码、生成的卡表/资源与 _tmp_view/player 构建产物会被后续批次合法改动，
        # 这类文件相对基线的漂移只报警告（旧证据仍指旧快照，新状态须另登记新证据）。
        MUTABLE_PREFIXES = ("Unity/MyGame/Assets/", "_tmp_view/player/")
        mism = []
        drift = []
        n_mutable = 0
        for e in evidence:
            p = REPO / e["path"]
            if not p.is_file():
                mism.append("%s 文件缺失" % e["evidence_id"])
                continue
            is_mutable = e["path"].startswith(MUTABLE_PREFIXES)
            n_mutable += 1 if is_mutable else 0
            st = os.stat(p)
            sha = hashlib.sha256()
            md5 = hashlib.md5()
            with open(p, "rb") as f:
                for chunk in iter(lambda: f.read(4 * 1024 * 1024), b""):
                    sha.update(chunk)
                    md5.update(chunk)
            diffs = []
            if sha.hexdigest() != e["sha256"]:
                diffs.append("sha256")
            if md5.hexdigest() != e["md5"]:
                diffs.append("md5")
            if st.st_size != int(e["size_bytes"]):
                diffs.append("size")
            if diffs:
                detail = "%s(%s) 基线登记 sha256前16=%s size=%s → 当前 sha256前16=%s size=%d" % (
                    e["evidence_id"], "/".join(diffs), e["sha256"][:16], e["size_bytes"], sha.hexdigest()[:16], st.st_size)
                if is_mutable:
                    drift.append(detail)
                else:
                    mism.append(detail + " path=" + e["path"])
        if mism:
            err("evidence_index.tsv 哈希复算(--verify-hashes)", "冻结证据哈希不一致：" + "；".join(mism[:10]))
        else:
            ok("evidence_index.tsv 哈希复算(--verify-hashes)",
               "冻结证据 %d/%d sha256+md5+size 一致；可变工作树/构建产物 %d 个中 %d 个仍与基线一致%s" % (
                   len(evidence) - n_mutable, len(evidence) - n_mutable, n_mutable, n_mutable - len(drift),
                   ("；%d 个基线后被改动（旧指纹作为B00时点快照保留，见WARN）" % len(drift)) if drift else ""))
        for d in drift:
            warn("基线后工作树漂移（预期：并发批施工/重建）", d + "。旧证据仍只证明B00时点；新状态须由对应批另登记证据，不得改旧指纹。")
    else:
        INFO.append("哈希复算未执行（默认只读结构校验）；需要时加 --verify-hashes。")

    # ---------------- card_landing_v50.tsv ----------------
    cards_by_id = {}
    card_dups = []
    for i, c in enumerate(cards, 2):
        if c["card_id"] in cards_by_id:
            card_dups.append("行%d 重复card_id=%s" % (i, c["card_id"]))
        cards_by_id[c["card_id"]] = c
    check(len(cards) == EXPECTED["cards_total"] and not card_dups, "逐卡表行数与唯一键",
          "行数=%d（期望%d）；唯一card_id=%d" % (len(cards), EXPECTED["cards_total"], len(cards_by_id)))
    impl_counts = Counter(c["impl_path"] for c in cards)
    check(dict(impl_counts) == dict(IMPL_PATH_COUNTS), "逐卡 impl_path 分布与方案§2.3.1一致",
          " / ".join("%s=%d" % (k, impl_counts.get(k, 0)) for k in IMPL_PATH_COUNTS))
    official = sum(1 for c in cards if c["official"] == "yes")
    selfd = sum(1 for c in cards if c["official"] == "no")
    vis = sum(1 for c in cards if c["visible"] == "yes")
    tier = Counter(c["visibility_tier"] for c in cards)
    check(official == EXPECTED["cards_official"] and selfd == EXPECTED["cards_self_designed"] and vis == EXPECTED["cards_visible"]
          and tier.get("hidden_official", 0) == EXPECTED["cards_hidden_official"],
          "逐卡官方/可见/隐藏/自设计口径",
          "official=%d（可见%d+隐藏官方%d）；self_designed=%d；tier=%s" % (official, vis, tier.get("hidden_official", 0), selfd, dict(tier)))
    self_cards = [c for c in cards if c["impl_path"] == "self_designed_extension"]
    check(len(self_cards) == 13 and all(c["card_id"].startswith("TRANSFORM_") for c in self_cards),
          "13张自设计TRANSFORM_*单列不计官方分母", "ids=%s" % ",".join(c["card_id"] for c in sorted(self_cards, key=lambda x: x["card_id"])))

    # ---------------- ability_rows_v50.tsv 主台账 ----------------
    row_by_uid = {}
    uid_problems = []
    for i, r in enumerate(rows, 2):
        uid = r["row_uid"]
        if uid in row_by_uid:
            uid_problems.append("行%d row_uid重复:%s" % (i, uid))
        row_by_uid[uid] = r
        expect_uid = "%s|%s|%s|%s" % (r["card_id"], r["ctx"], r["ability_index"], r["logic_index"])
        if uid != expect_uid:
            uid_problems.append("行%d row_uid与字段不符:%s≠%s" % (i, uid, expect_uid))
        if r["ctx"] not in ("normal", "active", "alt"):
            uid_problems.append("行%d 非法ctx=%s" % (i, r["ctx"]))
        if r["card_id"] not in cards_by_id:
            uid_problems.append("行%d card_id不在逐卡表:%s" % (i, r["card_id"]))
    check(len(rows) == EXPECTED["rows_total"] and not uid_problems, "逐行台账行数与唯一键 row_uid",
          "行数=%d（期望%d）；唯一row_uid=%d；格式=cardId|ctx|abilityIndex|logicIndex" % (len(rows), EXPECTED["rows_total"], len(row_by_uid)) if not uid_problems else "；".join(uid_problems[:8]))

    ctx_counts = Counter(r["ctx"] for r in rows)
    check(ctx_counts.get("normal", 0) == EXPECTED["rows_normal"] and ctx_counts.get("active", 0) == EXPECTED["rows_active"]
          and ctx_counts.get("alt", 0) == EXPECTED["rows_alt"],
          "truth行按上下文计数", "normal=%d / active=%d / alt=%d / 合计=%d" % (ctx_counts.get("normal", 0), ctx_counts.get("active", 0), ctx_counts.get("alt", 0), len(rows)))

    # 批归属互斥与计数
    batch_counts = Counter(r["batch_id"] for r in rows)
    unknown_b = sorted(set(batch_counts) - set(ROW_BATCHES))
    check(not unknown_b and len(batch_counts) == EXPECTED["batches"], "行批归属只落在13个互斥批", "实际出现批数=%d unknown=%s" % (len(batch_counts), unknown_b))
    batch_count_problems = []
    for bid, meta in ROW_BATCHES.items():
        if batch_counts.get(bid, 0) != meta[2]:
            batch_count_problems.append("%s 实际%d≠期望%d" % (bid, batch_counts.get(bid, 0), meta[2]))
    total_rows = sum(batch_counts.get(bid, 0) for bid in ROW_BATCHES)
    check(not batch_count_problems and total_rows == EXPECTED["rows_total"] and all(r["batch_id"] in ROW_BATCHES for r in rows),
          "各批行数与方案§3.3一致且互斥合计1814",
          " + ".join(str(batch_counts.get(bid, 0)) for bid in ROW_BATCHES) + " = %d" % total_rows if not batch_count_problems else "；".join(batch_count_problems))

    # 行落点分布
    landing_counts = Counter(r["row_landing"] for r in rows)
    unknown_l = sorted(set(landing_counts) - set(INITIAL_ROW))
    check(not unknown_l and sum(landing_counts.values()) == EXPECTED["rows_total"], "行落点 row_landing 全部可映射",
          " / ".join("%s=%d" % (k, landing_counts.get(k, 0)) for k in INITIAL_ROW) if not unknown_l else "未知落点=%s" % unknown_l)

    # ---------------- batch_matrix.tsv 与逐行现算一致 ----------------
    mat_by_id = {}
    mat_problems = []
    for i, m in enumerate(matrix, 2):
        if m["batch_id"] in mat_by_id:
            mat_problems.append("重复batch_id=%s" % m["batch_id"])
        mat_by_id[m["batch_id"]] = m
        for col in ("rows", "cards", "visible_rows", "visible_cards"):
            if not m[col].isdigit():
                mat_problems.append("行%d %s非整数=%r" % (i, col, m[col]))
            elif int(m[col]) == 0:
                mat_problems.append("行%d %s为0" % (i, col))
    check(len(matrix) == EXPECTED["batches"] and set(mat_by_id) == set(ROW_BATCHES) and not mat_problems,
          "batch_matrix.tsv 13行批次集合与能力表一致", "唯一batch_id=%d 合计rows=%d" % (len(mat_by_id), sum(int(m["rows"]) for m in matrix if m["rows"].isdigit())))
    computed = {}
    for bid, meta in ROW_BATCHES.items():
        brs = [r for r in rows if r["batch_id"] == bid]
        computed[bid] = {"rows": len(brs), "cards": len(set(r["card_id"] for r in brs)),
                         "visible_rows": sum(1 for r in brs if r["visible"] == "yes"),
                         "visible_cards": len(set(r["card_id"] for r in brs if r["visible"] == "yes"))}
    mm = []
    for bid, meta in ROW_BATCHES.items():
        m = mat_by_id.get(bid)
        if not m:
            mm.append("%s缺矩阵行" % bid)
            continue
        c = computed[bid]
        for col in ("rows", "cards", "visible_rows", "visible_cards"):
            if m[col].isdigit() and int(m[col]) != c[col]:
                mm.append("%s.%s matrix=%s actual=%d" % (bid, col, m[col], c[col]))
        if [int(m["rows"]), int(m["cards"]), int(m["visible_cards"])] != [meta[2], meta[3], meta[4]]:
            mm.append("%s与方案§3.3期望(rows=%d cards=%d visible_cards=%d)不符" % (bid, meta[2], meta[3], meta[4]))
    check(not mm, "batch_matrix.tsv rows/cards/visible_rows/visible_cards 与逐行现算全一致", "13批 × 4项 = 52项一致" if not mm else "；".join(mm[:12]))

    # ---------------- 逐卡表与逐行表交叉 ----------------
    actual_by_card = defaultdict(Counter)
    for r in rows:
        actual_by_card[r["card_id"]][r["ctx"]] += 1
    xp = []
    for c in cards:
        ctr = actual_by_card.get(c["card_id"], Counter())
        total = sum(ctr.values())
        if not c["ability_rows"].isdigit() or int(c["ability_rows"]) != total:
            xp.append("%s ability_rows=%s actual=%d" % (c["card_id"], c["ability_rows"], total))
        for col, ctx in (("normal_rows", "normal"), ("active_rows", "active"), ("alt_rows", "alt")):
            if c[col].isdigit() and int(c[col]) != ctr.get(ctx, 0):
                xp.append("%s %s=%s actual=%d" % (c["card_id"], col, c[col], ctr.get(ctx, 0)))
    cards_no_rows = [c for c in cards if sum(actual_by_card.get(c["card_id"], Counter()).values()) == 0]
    no_rows_exempt = sorted(c["card_id"] for c in cards_no_rows if c["impl_path"] == "exempt_no_effect_tree")
    no_rows_self = sorted(c["card_id"] for c in cards_no_rows if c["impl_path"] == "self_designed_extension")
    check(not xp, "逐卡表 ability_rows/各ctx行数 与逐行表现算一致", "1142张卡逐卡交叉核验" if not xp else "；".join(xp[:10]))
    check(len(actual_by_card) == EXPECTED["cards_with_rows"] and len(cards_no_rows) == EXPECTED["cards_no_rows"]
          and len(no_rows_exempt) == 85 and len(no_rows_self) == 13,
          "有行卡/无行卡分母", "有行卡=%d；无行卡=%d=官方免测(无效果树)%d+自设计%d" % (len(actual_by_card), len(cards_no_rows), len(no_rows_exempt), len(no_rows_self)))
    # 严格初始模式下核对：初始“已实现(Editor绿)”只来自白名单15行 + 主动直派32行（方案§2.3.2的47行口径）
    allowed_impl_landings = {"structured_data_driven_whitelist", "dedicated_direct_active_ca462", "dedicated_direct_active_ca320"}
    bad_impl = [r["row_uid"] for r in rows if r["row_status"].startswith("已实现") and r["row_landing"] not in allowed_impl_landings]
    # 注：日后新结构化 handler 有自己的 evidence/断言，不强制要求其 row_landing 仍是初始白名单；此处仅在严格初始模式报。
    if args.strict_initial:
        check(not bad_impl, "严格初始：已实现(Editor绿)行仅来自白名单与主动直派落点", "47行来源一致" if not bad_impl else str(bad_impl[:6]))

    # ---------------- 运行列：ability_rows ----------------
    issue_by_id = {}
    for i, it in enumerate(issues, 2):
        if it["issue_id"] in issue_by_id:
            err("issues.tsv 唯一键", "重复issue_id=%s" % it["issue_id"])
        issue_by_id[it["issue_id"]] = it

    rp = []
    status_counts = Counter()
    src_landing_by_status = defaultdict(Counter)
    for i, r in enumerate(rows, 2):
        st = r["row_status"]
        status_counts[st] += 1
        src_landing_by_status[st][r["row_landing"]] += 1
        if st not in ROW_STATUS_ALLOWED:
            rp.append("行%d %s 非法row_status=%r" % (i, r["row_uid"], st))
        if not r["current_owner"] or not re.match(r"^[A-Za-z0-9_./:+*-]+$", r["current_owner"]):
            rp.append("行%d %s current_owner缺失或非法=%r" % (i, r["row_uid"], r["current_owner"]))
        if not valid_date(r["updated_at"]):
            rp.append("行%d %s updated_at非YYYY-MM-DD" % (i, r["row_uid"]))
        evs = split_ids(r["evidence_ids"])
        iss = split_ids(r["issue_ids"])
        for x in evs:
            if x not in ev_by_id:
                rp.append("行%d %s evidence_ids引用不存在:%s" % (i, r["row_uid"], x))
        for x in iss:
            if x not in issue_by_id:
                rp.append("行%d %s issue_ids引用不存在:%s" % (i, r["row_uid"], x))
        if st in EVIDENCE_REQUIRED_STATUS and not evs:
            rp.append("行%d %s row_status=%s 但evidence_ids为空（状态升级必须带证据ID）" % (i, r["row_uid"], st))
        if st == "GAP登记" and not iss:
            rp.append("行%d %s GAP登记但issue_ids为空" % (i, r["row_uid"]))
        if st == ACCEPTED_STATUS:
            open_refs = [x for x in iss if issue_by_id.get(x, {}).get("status") not in CLOSED_ISSUE_STATUS]
            if open_refs:
                rp.append("行%d %s 批验收通过但关联issues未closed/archived:%s" % (i, r["row_uid"], open_refs))
            if not evs:
                rp.append("行%d %s 批验收通过但无evidence_ids" % (i, r["row_uid"]))
    check(not rp, "行运行列取值/证据与issue引用/不越界守卫", "1814行 row_status/current_owner/证据ID/issue引用全部合法" if not rp else "；".join(rp[:12]))
    check(sum(status_counts.values()) == len(rows), "行状态计数合计=行数", " / ".join("%s=%d" % (k, status_counts[k]) for k in ROW_STATUS_ORDER if status_counts.get(k, 0)) + " / 合计=%d" % sum(status_counts.values()))

    if args.strict_initial:
        si = []
        for r in rows:
            exp = INITIAL_ROW[r["row_landing"]]
            if (r["row_status"], r["current_owner"]) != exp:
                si.append("%s landing=%s actual=(%s,%s) expected=%s" % (r["row_uid"], r["row_landing"], r["row_status"], r["current_owner"], exp))
        for st, n in INITIAL_ROW_COUNTS.items():
            if status_counts.get(st, 0) != n:
                si.append("初始分布 %s 实际%d≠期望%d" % (st, status_counts.get(st, 0), n))
        check(not si, "--strict-initial：1814行仍为B00静态映射",
              "已实现(Editor绿)=%d（白名单15+主动直派32）；未开工(待批)=%d；GAP登记=%d" % (status_counts.get("已实现(Editor绿)", 0), status_counts.get("未开工(待批)", 0), status_counts.get("GAP登记", 0)) if not si else "；".join(si[:10]))

    # ---------------- 环境卡 env_cards_39.tsv ----------------
    env_ids = [e["env_id"] for e in env]
    check(len(env) == EXPECTED["env_total"] and len(set(env_ids)) == 39, "环境卡表行数与唯一键", "行数=%d（期望39）；唯一env_id=%d；独立于1142/1814，不计入主分母" % (len(env), len(set(env_ids))))
    raw_oracle = Counter(e["oracle_status"] for e in env)
    check(all(k in ENV_ORACLE_ALLOWED for k in raw_oracle) and all(raw_oracle.get(k, 0) == v for k, v in ENV_ORACLE_COUNTS.items()),
          "环境卡原版动态盘点列分布（冻结）", " / ".join("%s=%d" % (k, raw_oracle.get(k, 0)) for k in ENV_ORACLE_ALLOWED))
    ep = []
    env_status_counts = Counter()
    for i, e in enumerate(env, 2):
        st = e["row_status"]
        env_status_counts[st] += 1
        if st not in ENV_STATUS_ALLOWED:
            ep.append("行%d %s 非法row_status=%r" % (i, e["env_id"], st))
        if not valid_date(e["updated_at"]):
            ep.append("行%d %s updated_at非法" % (i, e["env_id"]))
        evs = split_ids(e["evidence_ids"])
        if not evs:
            ep.append("行%d %s evidence_ids为空" % (i, e["env_id"]))
        for x in evs:
            if x not in ev_by_id:
                ep.append("行%d %s evidence_ids引用不存在:%s" % (i, e["env_id"], x))
        for x in split_ids(e["issue_ids"]):
            if x not in issue_by_id:
                ep.append("行%d %s issue_ids引用不存在:%s" % (i, e["env_id"], x))
        if st == ACCEPTED_STATUS:
            open_refs = [x for x in split_ids(e["issue_ids"]) if issue_by_id.get(x, {}).get("status") not in CLOSED_ISSUE_STATUS]
            if open_refs:
                ep.append("行%d %s 批验收通过但关联issues未关闭:%s" % (i, e["env_id"], open_refs))
    check(not ep, "环境卡运行列取值/引用/守卫", "39行 row_status/证据ID/issue引用合法" if not ep else "；".join(ep[:10]))
    if args.strict_initial:
        ei = []
        for e in env:
            if e["row_status"] != ENV_ORACLE_ALLOWED[e["oracle_status"]]:
                ei.append("%s oracle=%s row_status=%s expected=%s" % (e["env_id"], e["oracle_status"], e["row_status"], ENV_ORACLE_ALLOWED[e["oracle_status"]]))
        check(not ei, "--strict-initial：环境卡row_status等于oracle_status初始映射",
              " / ".join("%s=%d" % (k, env_status_counts.get(k, 0)) for k in ENV_ORACLE_ALLOWED.values()) if not ei else "；".join(ei[:8]))

    # ---------------- issues.tsv ----------------
    iss_problems = []
    for i, it in enumerate(issues, 2):
        iid = it["issue_id"]
        m = RE_ISSUE.match(iid)
        if not m:
            iss_problems.append("行%d issue_id格式不符Bxx-Ixxx:%r" % (i, iid))
        if it["batch_id"] not in ALL_BATCHES:
            iss_problems.append("行%d %s batch_id未知=%s" % (i, iid, it["batch_id"]))
        elif m and it["batch_id"].split("_")[0] != "B" + m.group(1):
            iss_problems.append("行%d %s batch_id=%s 与issue_id批前缀不一致" % (i, iid, it["batch_id"]))
        if it["discovered_by"] not in ISSUE_DISCOVERED_ALLOWED:
            iss_problems.append("行%d %s discovered_by未知=%s" % (i, iid, it["discovered_by"]))
        if it["severity"] not in ISSUE_SEVERITY_ALLOWED:
            iss_problems.append("行%d %s severity未知=%s" % (i, iid, it["severity"]))
        if it["status"] not in ISSUE_STATUS_ALLOWED:
            iss_problems.append("行%d %s status未知=%s" % (i, iid, it["status"]))
        if it["classification"] not in ISSUE_CLASS_ALLOWED:
            iss_problems.append("行%d %s classification未知=%s" % (i, iid, it["classification"]))
        if not it["owner"].strip():
            iss_problems.append("行%d %s owner为空" % (i, iid))
        if not it["symptom"].strip() or not it["evidence"].strip():
            iss_problems.append("行%d %s symptom/evidence为空" % (i, iid))
        if not valid_date(it["found_at"]):
            iss_problems.append("行%d %s found_at非法" % (i, iid))
        for k in ("fixed_at", "closed_at"):
            if it[k] and not valid_date(it[k]):
                iss_problems.append("行%d %s %s非法" % (i, iid, k))
        if it["status"] == "fixed_pending_reverify" and not it["fixed_at"]:
            iss_problems.append("行%d %s fixed_pending_reverify缺fixed_at" % (i, iid))
        if it["status"] == "closed" and (not it["closed_at"] or not it["evidence_after"].strip()):
            iss_problems.append("行%d %s closed须有closed_at与evidence_after" % (i, iid))
        if it["status"] == "archived_not_a_bug" and not it["closed_at"]:
            iss_problems.append("行%d %s archived_not_a_bug须有closed_at" % (i, iid))
        if it["ca"] and not RE_CODE_LIST.match(it["ca"]):
            iss_problems.append("行%d %s ca格式=%r" % (i, iid, it["ca"]))
        if it["trigger"] and not RE_CODE_LIST.match(it["trigger"]):
            iss_problems.append("行%d %s trigger格式=%r" % (i, iid, it["trigger"]))
        if it["context"] and it["context"] not in ("normal", "active", "alt", "env"):
            iss_problems.append("行%d %s context未知=%s" % (i, iid, it["context"]))
        cid, uid = it["card_id"], it["row_uid"]
        if cid:
            if cid not in cards_by_id and cid not in env_ids:
                iss_problems.append("行%d %s card_id不存在=%s" % (i, iid, cid))
        if uid:
            if uid.startswith("ENV-"):
                if uid[4:] not in env_ids:
                    iss_problems.append("行%d %s env row_uid不存在=%s" % (i, iid, uid))
                if cid and uid != "ENV-" + cid:
                    iss_problems.append("行%d %s card_id与env row_uid不一致" % (i, iid))
            else:
                if uid not in row_by_uid:
                    iss_problems.append("行%d %s row_uid不存在=%s" % (i, iid, uid))
                elif cid and row_by_uid[uid]["card_id"] != cid:
                    iss_problems.append("行%d %s card_id与row_uid卡不符" % (i, iid))
        else:
            if cid and cid not in env_ids:
                iss_problems.append("行%d %s 无row_uid但给了非环境card_id=%s" % (i, iid, cid))
    check(not iss_problems, "issues.tsv 字段/枚举/键引用", "%d条 issues；issue_id唯一；row_uid/card_id均可在主表或环境表定位" % len(issues) if not iss_problems else "；".join(iss_problems[:12]))
    issue_status_counts = Counter(it["status"] for it in issues)
    issue_open = [it["issue_id"] for it in issues if it["status"] not in CLOSED_ISSUE_STATUS]
    confirmed_bugs = [it["issue_id"] for it in issues if it["classification"] == "replica_bug" and it["status"] not in CLOSED_ISSUE_STATUS]

    # ---------------- 种子原件只读对照（存在时才做；不修改 _tmp_view） ----------------
    seed_info = {}
    if SEED_DIR.is_dir():
        try:
            seed_lines = {}
            for fn in ("card_landing_v50.tsv", "ability_rows_v50.tsv", "env_cards_39.tsv", "batch_matrix.tsv"):
                b = (SEED_DIR / fn).read_bytes()
                t = b.decode("utf-8-sig")
                seed_lines[fn] = [ln.split("\t") for ln in (t[:-1] if t.endswith("\n") else t).split("\n")]
            sp = []
            # 两表逐字节一致（仅盘点列）
            for fn in ("card_landing_v50.tsv", "batch_matrix.tsv"):
                if (LEDGER / fn).read_bytes() != (SEED_DIR / fn).read_bytes():
                    sp.append("%s 与种子原件不是逐字节一致" % fn)
            # 两表前 N 个盘点列逐格一致
            for fn, inv_cols, cur_rows in (("ability_rows_v50.tsv", len(ROW_INV_HDR), rows), ("env_cards_39.tsv", len(ENV_INV_HDR), env)):
                seed_data = seed_lines[fn][1:]
                if len(seed_data) != len(cur_rows):
                    sp.append("%s 数据行数与原种子不同 seed=%d ledger=%d" % (fn, len(seed_data), len(cur_rows)))
                else:
                    for i, (sr, cr) in enumerate(zip(seed_data, cur_rows), 2):
                        if len(sr) != inv_cols or sr != [cr[k] for k in (ROW_INV_HDR if fn.startswith("ability") else ENV_INV_HDR)]:
                            sp.append("%s 行%d 既有盘点列与原种子不一致（只允许追加运行列，不得改既有列）" % (fn, i))
                            break
            check(not sp, "种子原件对照：盘点列未被改动/只追加运行列",
                  "card_landing_v50.tsv、batch_matrix.tsv 与原件逐字节一致；ability_rows_v50.tsv 前16列、env_cards_39.tsv 前12列与原种子逐格一致" if not sp else "；".join(sp[:8]))
            seed_info["compared"] = True
        except Exception as e:  # noqa: BLE001
            warn("种子原件对照", "读取种子失败（不影响台账校验）: %r" % (e,))
    else:
        warn("种子原件对照", "未找到 %s（仅警告；不影响自身一致性校验）" % SEED_DIR)

    # ---------------- 生成 progress_summary.md ----------------
    summary_text = build_summary(rows, cards, env, computed, status_counts, env_status_counts, raw_oracle,
                                 issues, issue_status_counts, evidence, actual_by_card, src_landing_by_status)
    if not args.no_write:
        out = LEDGER / "progress_summary.md"
        out.write_bytes(summary_text.encode("utf-8"))
        INFO.append("已生成 progress_summary.md（%d 字节，UTF-8无BOM，LF，无运行时间戳；内容只由台账决定）" % len(summary_text.encode("utf-8")))
    else:
        INFO.append("--no-write：未重写 progress_summary.md")
    return report(args, summary_text)


# ---------------------------------------------------------------------------
# 进度摘要
# ---------------------------------------------------------------------------
def build_summary(rows, cards, env, computed, status_counts, env_status_counts, raw_oracle,
                  issues, issue_status_counts, evidence, actual_by_card, src_landing_by_status):
    total = len(rows)
    issue_open = [it["issue_id"] for it in issues if it["status"] not in CLOSED_ISSUE_STATUS]
    confirmed_bugs = [it["issue_id"] for it in issues if it["classification"] == "replica_bug" and it["status"] not in CLOSED_ISSUE_STATUS]
    n_impl = status_counts.get("已实现(Editor绿)", 0)
    n_acc = status_counts.get(ACCEPTED_STATUS, 0)
    L = []
    L.append("# 战斗引擎分批台账 · 进度摘要")
    L.append("")
    L.append("> 本文件由 `tools/check_ledger.py` 从同目录台账生成，**请勿手工修改**。内容只依赖台账当前内容，无运行时间戳，重复运行输出一致。")
    L.append("> 台账初始化：%s（会话469 B00，静态盘点映射）。这是**运行台账的现状读数**，不是新验收；任何“已实现”均只到实现级，不等于原版动态一致或批验收通过。" % BASELINE_DATE)
    L.append("")

    # 一、总览
    L.append("## 一、行级总览（主分母：官方 truth 行 1814）")
    L.append("")
    desc_extra = {
        "已实现(Editor绿)": "当前有确认非正文owner且Editor断言绿的基线行（白名单+主动直派）；仅实现级",
        "未开工(待批)": "尚无确认的结构化/直派owner，待所属批实现；不等于已确认bug",
        "GAP登记": "已确认缺口，见issues；未修复",
    }
    trs = []
    for st in ROW_STATUS_ORDER:
        n = status_counts.get(st, 0)
        if n:
            trs.append([st, n, pct(n, total), desc_extra.get(st, ROW_STATUS_DESC.get(st, ""))])
    trs.append(["合计", total, "100.00%", "官方1129张的normal/active/alt truth行；不含13张自设计、不含39环境卡"])
    L.extend(md_table(["row_status（行级现状）", "行数", "占1814", "口径"], trs))
    L.append("")
    L.append("- **已实现(Editor绿) = %d / %d（%s）**，全部为官方行，按上下文：%s。" % (
        n_impl, total, pct(n_impl, total),
        "、".join("%s=%d" % (k, v) for k, v in sorted(Counter(r["ctx"] for r in rows if r["row_status"] == "已实现(Editor绿)").items())) or "无"))
    for st in ("已实现(Editor绿)",):
        if src_landing_by_status.get(st):
            L.append("  - 来源落点：%s。" % "、".join("%s=%d" % (k, v) for k, v in sorted(src_landing_by_status[st].items())))
    L.append("- 其中白名单结构化15行分布在 B06 2 / B08 8 / B09 5；主动直派32行全在 B11（ca462 31 + ca320 1）。**47行是“已确认非正文owner”的窄口径**：条件性ca50兜底1行（B07，GSC45 ab0/lg1，Editor B123_E1 35/0只证该路）初始仍记`未开工(待批)`、计入下方1766，不计入47；“ca3仅表现待核”10行同样仍记`未开工(待批)`，未先当免测。")
    L.append("- GAP登记 = %d 行（%s）；对应issue：%s。" % (status_counts.get("GAP登记", 0),
        "、".join("`" + r["row_uid"] + "`（卡 " + r["card_id"] + "）" for r in sorted(rows, key=lambda x: x["row_uid"]) if r["row_status"] == "GAP登记") or "无",
        "、".join(sorted(set(x for r in rows if r["row_status"] == "GAP登记" for x in split_ids(r["issue_ids"])))) or "无"))
    L.append("- **%s = %d 行；当前没有任何批/行被台账记为批验收通过。** Editor 全量宿主回归最新已复跑 **17368/17368**（会话494最终树，含原子引擎v1–v3 与 GOF79/Unstable81/Pray655，见 EV-494-RULEENGINE-FULL；B00初始基线为17349/17349）——它是宿主回归基线，不是原版动态对拍，也不是全卡正确率。" % (ACCEPTED_STATUS, n_acc))
    L.append("- 未开工行占比 %s 只描述“尚无确认结构化owner”，不表示这些行今天在游戏里全部失效；旧正文路可能部分能跑，但未以原版truth为唯一owner，未计入实现/验收分子。" % pct(status_counts.get("未开工(待批)", 0), total))
    L.append("")

    # 二、卡级派生
    L.append("## 二、卡级派生状态（由逐行现状聚合，不另存、不手工改）")
    L.append("")
    sts_by_card = defaultdict(list)
    for r in rows:
        sts_by_card[r["card_id"]].append(r["row_status"])

    def card_status(c):
        sts = sts_by_card.get(c["card_id"], [])
        if not sts:
            if c["impl_path"] == "exempt_no_effect_tree":
                return "免测"
            if c["impl_path"] == "self_designed_extension":
                return "自设计扩展(单列)"
            return "无行(未分类)"
        u = set(sts)
        if u == {"已实现(Editor绿)"}:
            return "已实现(Editor绿)"
        if u == {"未开工(待批)"}:
            return "未开工(待批)"
        if "GAP登记" in u:
            return "GAP登记"
        if "已实现(Editor绿)" in u:
            return "部分已实现"
        if u == {ACCEPTED_STATUS}:
            return "全行" + ACCEPTED_STATUS
        return "其他（见行台账）"

    cstat = OrderedDict((c["card_id"], card_status(c)) for c in cards)
    cc = Counter(cstat.values())
    card_desc = OrderedDict([
        ("已实现(Editor绿)", "官方卡且其全部truth行均`已实现(Editor绿)`（仅实现级；未批验收，仍需过B15静态层/批验收）"),
        ("部分已实现", "官方卡既有已实现(Editor绿)行又有未开工行；任何一行未闭环，整卡不得为完成"),
        ("未开工(待批)", "官方legacy_generic_fallback卡，全部行未开工（路由级主路判定，不表示卡内没有已实现行以外的贴片）"),
        ("GAP登记", "GSC45：含已确认缺口行，整卡未闭环"),
        ("免测", "官方85张无任何效果树的白板/关键词单位：免的是truth效果行实现；不等于整卡免验，仍待B15静态层与自然局回归"),
        ("自设计扩展(单列)", "🔶TRANSFORM_* 13张自设计，不进官方分子分母、不计原版完成度"),
    ])
    ctrs = []
    order = ["已实现(Editor绿)", "部分已实现", "未开工(待批)", "GAP登记", "免测", "自设计扩展(单列)"]
    for k in order:
        if cc.get(k, 0):
            ctrs.append([k, cc[k], pct(cc[k], len(cards)), card_desc[k]])
    for k in sorted(set(cc) - set(order)):
        ctrs.append([k, cc[k], pct(cc[k], len(cards)), "见行台账"])
    ctrs.append(["合计", len(cards), "100.00%", "1142 = 官方1129（可见1005+隐藏124）+ 自设计13"])
    L.extend(md_table(["卡级派生状态", "卡数", "占1142", "口径"], ctrs))
    L.append("")
    official = [c for c in cards if c["official"] == "yes"]
    off_fully = sorted(c["card_id"] for c in official if cstat[c["card_id"]] == "已实现(Editor绿)")
    off_partial = sorted(c["card_id"] for c in official if cstat[c["card_id"]] == "部分已实现")
    L.append("- 官方1129卡口径（可见1005与隐藏124分开、同权重；对外两套都报）：全行`已实现(Editor绿)` **%d** 张、部分已实现 **%d** 张、全未开工 **%d** 张、GAP登记 **%d** 张、免测 **%d** 张。官方卡的批验收通过/整卡验收通过均为 **0** 张（B15静态层未建、无批验收证据）。" % (
        sum(1 for c in official if cstat[c["card_id"]] == "已实现(Editor绿)"), len(off_partial),
        sum(1 for c in official if cstat[c["card_id"]] == "未开工(待批)"), sum(1 for c in official if cstat[c["card_id"]] == "GAP登记"),
        sum(1 for c in official if cstat[c["card_id"]] == "免测")))
    L.append("- 全行Editor绿%d张：%s（均为可见官方卡；仅实现级）。" % (len(off_fully), "、".join(off_fully)))
    L.append("- 部分已实现%d张：32张`mixed_direct_active`（31张修女会/基因盗贼主动ca462直派卡 + SW9 ca320；其普通/其余主动行仍旧正文）+ AM10（白名单结构化行Editor绿，但同卡另有主动ca30旧路行未开工）。整卡不得因部分行绿而报完成。" % len(off_partial))
    L.append("")

    # 三、逐批
    L.append("## 三、逐批进度（13个互斥行批；B02–B14，合计1814）")
    L.append("")
    bcols = ["批ID", "机制", "波次", "行数", "卡数", "可见卡数", "已实现(Editor绿)行", "未开工(待批)行", "GAP登记行", ACCEPTED_STATUS + "行", "其他状态行", "Editor绿口径行占比"]
    btrs = []
    tot = Counter()
    for bid, meta in ROW_BATCHES.items():
        brs = [r for r in rows if r["batch_id"] == bid]
        sc = Counter(r["row_status"] for r in brs)
        known = ("已实现(Editor绿)", "未开工(待批)", "GAP登记", ACCEPTED_STATUS)
        other = sum(v for k, v in sc.items() if k not in known)
        row = [bid, meta[0], meta[1], len(brs), computed[bid]["cards"], computed[bid]["visible_cards"],
               sc.get("已实现(Editor绿)", 0), sc.get("未开工(待批)", 0), sc.get("GAP登记", 0), sc.get(ACCEPTED_STATUS, 0), other,
               pct(sc.get("已实现(Editor绿)", 0), len(brs))]
        btrs.append(row)
        for k in ("rows", "cards", "visible_cards"):
            tot[k] += computed[bid][k]
        tot["impl"] += sc.get("已实现(Editor绿)", 0)
        tot["todo"] += sc.get("未开工(待批)", 0)
        tot["gap"] += sc.get("GAP登记", 0)
        tot["acc"] += sc.get(ACCEPTED_STATUS, 0)
        tot["other"] += other
    btrs.append(["成员合计（可重复）", "13个互斥行批", "—", tot["rows"], tot["cards"], tot["visible_cards"], tot["impl"], tot["todo"], tot["gap"], tot["acc"], tot["other"], pct(tot["impl"], tot["rows"])])
    L.extend(md_table(bcols, btrs))
    L.append("")
    L.append("注：批内“卡数/可见卡数”是该批行涉及的去重卡数，可跨批重复计（1044张有行卡合计出现1468次卡-批成员：671张属1批、323张属2批、49张属3批、1张属4批，方案§3.3）。表内占比只是实现级口径（已实现(Editor绿)行/该批行），**不是验收率**；B03/B04/B07等当前全为未开工。")
    L.append("")
    L.append("### 3.1 批内卡落点（只看该批自己的行；按批内最完整状态归类）")
    L.append("")
    within_cols = ["批ID", "批内卡数", "批内全行已实现(Editor绿)卡", "批内部分已实现卡", "批内含GAP登记卡", "批内全未开工卡"]
    wtrs = []
    wtot = Counter()
    for bid in ROW_BATCHES:
        brs = [r for r in rows if r["batch_id"] == bid]
        byc = defaultdict(list)
        for r in brs:
            byc[r["card_id"]].append(r["row_status"])
        c_all = c_part = c_gap = c_none = 0
        for cid, sts in byc.items():
            if "GAP登记" in sts:
                c_gap += 1
            elif all(s == "已实现(Editor绿)" for s in sts):
                c_all += 1
            elif any(s == "已实现(Editor绿)" for s in sts):
                c_part += 1
            elif all(s == "未开工(待批)" for s in sts):
                c_none += 1
        wtrs.append([bid, len(byc), c_all, c_part, c_gap, c_none])
        wtot.update({"cards": len(byc), "all": c_all, "part": c_part, "gap": c_gap, "none": c_none})
    wtrs.append(["卡-批成员合计（可重复）", wtot["cards"], wtot["all"], wtot["part"], wtot["gap"], wtot["none"]])
    L.extend(md_table(within_cols, wtrs))
    L.append("")
    b11 = [r for r in rows if r["batch_id"] == "B11_active_alt"]
    b11_impl_cards = sorted(set(r["card_id"] for r in b11 if r["row_status"] == "已实现(Editor绿)"))
    L.append("- B11的32行直派已实现分散在%d张卡：仅SW9一张在B11内全部行已实现（ca320直派1行）；其余31张修女会/基因盗贼卡各有1行ca462直派已实现，但同卡在本批仍有其它主动旧路行未开工，故只算“批内部分已实现卡”。" % len(b11_impl_cards))
    L.append("- B06两张（DA8、UM69 ca0抽牌）、B08八张（AM10/TAU67/SAU1/SAU13/SAU69/TL14/GSC31/GOF83 ca70召唤）、B09五张（SW13/BL62/SAU72/EC34/AM26 ca100造牌）在各自批内全行Editor绿；它们仍不是批验收通过。")
    L.append("")

    # 四、环境卡
    L.append("## 四、B01 环境卡39张（独立表，不计入1814/1142）")
    L.append("")
    etrs = []
    for st in ENV_ORACLE_ALLOWED.values():
        ids = [e["env_id"] for e in env if e["row_status"] == st]
        if ids:
            etrs.append([st, len(ids), "、".join(ids)])
    for st in sorted(set(env_status_counts) - set(ENV_ORACLE_ALLOWED.values())):
        ids = [e["env_id"] for e in env if e["row_status"] == st]
        etrs.append([st, len(ids), "、".join(ids)])
    etrs.append(["合计", len(env), "实现落点39/39（Editor B466 r5 81/0/0，实现级）；批验收通过0张"])
    L.extend(md_table(["env row_status（实现/动态现状）", "张数", "env_id"], etrs))
    L.append("")
    L.append("- 原版动态盘点列（冻结盘点值）：结论明确 **%d** + 部分结论 **%d**（AM65：开局ca60有Trial C结论，641反噬未取得结论性读数）+ 读数未定 **%d**（SW64 Everstorm：原版atk_ranged读回基础值）+ 未采 **%d** = 39。" % (
        raw_oracle.get("conclusive(有结论性原版动态读数)", 0), raw_oracle.get("partial(部分结论；641未定)", 0),
        raw_oracle.get("undetermined(读数未定)", 0), raw_oracle.get("not_sampled(未采)", 0)))
    has_nat = [e["env_id"] for e in env if "natural" in e["player_evidence"]]
    has_inj = [e["env_id"] for e in env if "injected" in e["player_evidence"]]
    both = [e["env_id"] for e in env if "natural" in e["player_evidence"] and "injected" in e["player_evidence"]]
    no_player = [e["env_id"] for e in env if e["player_evidence"] == "none"]
    L.append("- 真Player证据记录（盘点列原文，多为中间DLL）：自然局记录%d张（%s）；注入记录%d张；两者都有%d张（%s）；并集%d张；无记录%d张。**最终DLL c5709d84仅复跑默认自然局R468e_DEFAULT，未逐张复跑39张；这些记录是中间构建/实现级证据，不算最终验收。**" % (
        len(has_nat), "、".join(has_nat), len(has_inj), len(both), "、".join(both), len(set(has_nat) | set(has_inj)), len(no_player)))
    L.append("- 39张全有实现落点不等于动态通过：18张结论明确只代表各自已采场景，AM65/SW64/19张未采均在issues留有未决项。")
    L.append("")

    # 五、issues
    L.append("## 五、问题台账 issues.tsv（已知项登记，不是新发现）")
    L.append("")
    L.append("- 共 **%d** 条：未关闭/未归档 **%d** 条；其中已确认复刻缺陷（classification=replica_bug）**%d** 条：%s。其余为证据缺口/读数未定（insufficient_evidence），登记后由对应批补证/对拍，不先定性成功能bug。" % (
        len(issues), len(issue_open), len(confirmed_bugs), "、".join(confirmed_bugs) or "无"))
    L.append("- 按状态：" + "、".join("%s=%d" % (k, issue_status_counts[k]) for k in sorted(issue_status_counts)) + "；按级别：" + "、".join("%s=%d" % (k, v) for k, v in sorted(Counter(i["severity"] for i in issues).items())) + "；按分类：" + "、".join("%s=%d" % (k, v) for k, v in sorted(Counter(i["classification"] for i in issues).items())) + "。")
    L.append("")
    itrs = []
    for it in issues:
        itrs.append([it["issue_id"], it["batch_id"], it["card_id"] or "（批次级）", it["severity"], it["status"], it["classification"], it["owner"], it["symptom"]])
    if itrs:
        L.extend(md_table(["issue_id", "batch_id", "卡", "级别", "状态", "分类", "owner", "现象（详见issues.tsv）"], itrs))
    else:
        L.append("（暂无登记项）")
    L.append("")

    # 六、证据
    L.append("## 六、基线证据 evidence_index.tsv")
    L.append("")
    kc = Counter(e["kind"] for e in evidence)
    ktrs = [[k, kc.get(k, 0)] for k in EVIDENCE_KIND_ALLOWED if kc.get(k, 0)]
    ktrs.append(["合计", len(evidence)])
    L.extend(md_table(["kind", "条数"], ktrs))
    L.append("")
    L.append("- 每条登记相对 `d:/4` 路径、定位行/字段、关键读数、实际 sha256+md5+文件大小、来源运行、采集人、文件mtime日期与备注；哈希为B00初始化时现算，不是猜值。")
    L.append("- 基线：RuleEngineTest_s467_r3 17349/17349（Editor宿主回归）；最终Player DLL md5 `c5709d84dadd58ed54a759fe256caa25`（8,651,264 B）；R468e_DEFAULT默认无注入自然局 turn=10 Winner=1 settled=true settle_count=1 capped=false，仅默认回归代表。")
    L.append("- 证据层级与不越界口径见README；使用 `--verify-hashes` 可复算全部登记哈希。")
    L.append("")

    # 七、边界
    L.append("## 七、本摘要不宣称什么")
    L.append("")
    L.append("- 不宣称任何批/卡/行“已验收通过”：当前批验收通过0批、0行；卡验收通过0张。")
    L.append("- 不把旧全卡审计（2026-11-02，1128张，716对/327未验到/85免测）当现行进度；GSC45旧判“对”是假阳。旧表只留历史。")
    L.append("- 不把中间DLL/注入局/Editor固定种子/单局自然局代表写成最终验收；原版动态读数仅为已有记录（B00未重跑原版或游戏）。")
    L.append("- 不把环境39实现、结构化白名单15行、旧正文“可能多半能跑”写成完成；未开工行的实际现状是未以原版truth为唯一owner。")
    L.append("")
    return "\n".join(L) + "\n"


def report(args, summary_text):
    quiet = getattr(args, "quiet", False)
    if not quiet:
        print("== 战斗引擎分批台账 · 只读校验（B00） ==")
        print("台账目录: %s" % LEDGER)
        print("工作区根: %s" % REPO)
        print("")
        for label, detail in PASSED:
            print("[PASS] %s%s" % (label, (" — " + detail) if detail else ""))
        for label, detail in WARNINGS:
            print("[WARN] %s%s" % (label, (" — " + detail) if detail else ""))
        for item in INFO:
            print("[INFO] %s" % (item,))
    for label, detail in ERRORS:
        print("[FAIL] %s%s" % (label, (" — " + detail) if detail else ""))
    print("")
    if ERRORS:
        print("结果: FAIL — errors=%d warnings=%d passed=%d" % (len(ERRORS), len(WARNINGS), len(PASSED)))
        return 1
    print("结果: PASS — errors=0 warnings=%d passed=%d" % (len(WARNINGS), len(PASSED)))
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except SystemExit:
        raise
    except Exception as exc:  # noqa: BLE001
        import traceback
        traceback.print_exc()
        print("FATAL: %r" % (exc,), file=sys.stderr)
        sys.exit(2)
