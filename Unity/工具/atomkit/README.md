# atomkit — 原子引擎波次方法优化工具包（会话496 交付）

> 位置 `d:/4/Unity/工具/atomkit/` · 纯 Python 标准库 · `python -I -X utf8` · 不跑 Unity/Player 的产品逻辑、不改产品/断言/truth/台账正本。
> 三件事：**A** 把 Player L2 定向证据「跑批+抽读数+写汇总」从手工逐场景变成一条命令；**B** 把每波 ~110 行手写落账脚本变成「wave 规格 JSON → 预演/落账」；**C** 量化脚手架税 + lanespec 小原型。报告见 `_tmp_view/s496_agents/method/REPORT.md`。

```
atomkit/
  atom_l2_batch.py               A  Player L2 定向证据批处理（运行 / --dry-run / --replay-log 离线解析）
  landing/wave_landing.py        B  参数化落账引擎（证据追加+EV-484刷新+行落账；--dry-run 预判 md5；两文件预检全过才写）
  landing/make_wave_scripts.py   B  wave 规格 → 内嵌 SPEC 的独立草稿脚本
  landing/legacy_to_spec.py      B  v4–v7 旧落账脚本 → wave 规格 JSON（只读抽取；自测对拍用）
  lanespec/gen_lane_facts.py     C  原型：truth → canon 期望表 + 逐行事实 JSON（v7 六卡）
  lanespec/examples/v7_timed_lane.json
  tax/measure_tax.py             C  v4–v7 体量/v7 新增行归桶量化
  selftest/test_atom_l2_batch.py / test_landing.py / test_lanespec.py
```

---

## A. `atom_l2_batch.py` —— Player L2 定向证据批处理

### A.1 一条命令实跑（主对话本会话给 v6/v7 补 L2 用这个）

```bash
python -I -X utf8 d:/4/Unity/工具/atomkit/atom_l2_batch.py run ^
  --manifest d:/4/_tmp_view/s496_atoms/v7_l2.tsv ^
  [--only S496a_ATOM_DA50,S496a_ATOM_GOF101] [--root d:/4/_tmp_view/s496_atoms/player] ^
  [--player d:/4/_tmp_view/player/WarpforgePlayer.exe] [--env KEY=VAL ...] [--dry-run]
```

- **先 `--dry-run`**：打印每场景将用的 fixture/prefix/cards/wfquit/timeout/env/argv 摘要，不启动、不写文件。
- 默认 `--root d:/4/_tmp_view/s496_atoms/player`、`--player d:/4/_tmp_view/player/WarpforgePlayer.exe`（由脚本位置推仓库根）；`--root` 会转绝对路径（子进程 cwd=player 目录）。
- 逐场景顺序启动**新进程**；每场景先清空重建 `iso_<name>/`（`WF_REPLICA_SAVE_ROOT`）、`rt_<name>/`（`WF_BATTLE_TRACE_DIR`）、`shots/<name>/`，并删除旧 `logs/<name>.log`，旧档不复用；与 `run_fixture.py` 同约定，并在继承环境里先移除 `WF_AUTODRIVE_TEST_ENV/_SEAT/_FIXTURE`。**别让两个批次同时用同一 `--root` 跑同名场景。**
- 命令：`<player> -wfscene Battle -wfdrive -wfshot <root>/shots/<name>/x.png -wfquit <wfquit默认240> -logFile <root>/logs/<name>.log`；stdout+stderr → `logs/<name>.stdout.log`（不混入解析）。
- 每场景结束**立刻**打印一行并增量写 summary（中途 Ctrl-C 已跑完的也在）：
  `RUN <name> fx=<fixture> rc=<rc> elapsed=<s>s log=<path> trace=<path|missing> size=<bytes|missing> result=<yes|no> status=<STATUS> verdict=<PASS|FAIL|INFO>`
- 最后：`[atom_l2] BATCH done: ran=N/M result_seen=K pass=.. fail=.. info=.. rc=<0|1|3> elapsed=.. summary=summary.json,summary.md`。
- 退出码：**0** 全部 rc=0 且无期望不符；**1** 有期望不符（期望给了但没满足）；**3** 有场景 rc≠0 / 超时 / 缺日志；**2** 用法或 manifest 错；130 中断。
  ⚠️ `rc≠0` 一律 FAIL（包括 s495 见过的收工后 `0xC0000005`=3221225477 即使日志完整 RESULT 已出）——读数仍完整写进 summary，`verdict` 只是提醒；要单看读数可 `--replay-log` 离线另判。
- 超时：场景 `timeout_s`（默认 300 s，`--timeout-s N` 只覆盖没显式给 timeout_s 的场景）到点杀进程 → 记 `timed_out=true rc=None status=NO_RESULT verdict=FAIL failures=["TIMEOUT"]`，继续下一场景。

### A.2 manifest（TSV 带表头，或 JSON）

TSV 示例（空单元格=用默认；`#` 开头行忽略）：

```
name	fixture	prefix	card	expect_result	expect_counters	wfquit	timeout_s	env	extra_args	notes
S496a_ATOM_DA50	ATOM_DA50	ATOM_DA50	DA50	yes	executions=1,buffed=8,steps=2,declined=0,drift=0		240				DA50 两行限时 untilEndOfTurn
S496a_ATOM_TAU43	ATOM_TAU43	ATOM_TAU43	TAU43	yes	executions=1,buffed=2,steps=2,applied=0,stunned=0,declined=0,drift=0		240				TAU43 chosen armour+3 + vanguard
S496a_ATOM_GOF101	ATOM_GOF101	ATOM_GOF101	GOF101	yes	executions=1,buffed=2,steps=2,declined=0,drift=0		240				GOF101 混合到期
S496a_NAT	-							240			自然局对照（不设 fixture，INFO）
```

JSON 等价形状：`{"defaults": {...}, "scenarios": [{"name": "...", "fixture": "ATOM_DA50", "prefix": "ATOM_DA50", "card": "DA50", "expect_result": "yes", "expect_counters": "executions=1,buffed=8,steps=2", "timeout_s": 180, "wfquit": 240, "env": {"K": "V"}, "extra_args": "", "notes": "..."}]}`。

| 列 | 说明 |
|---|---|
| `name`（必填，唯一） | 只允许字母数字 `_ . -`；用于 `logs/<name>.log`、`iso_<name>`、`rt_<name>`、`shots/<name>` |
| `fixture`（必填） | `WF_AUTODRIVE_TEST_FIXTURE` 的值（**必须与 BattleDirectedFixture 里实际场景名一致**；作者没有新夹具，未实跑核对）；`-` = 自然局对照，不设该环境变量 |
| `prefix` | 夹具日志标签前缀；缺省 = fixture。日志行形如 `[AutoDrive][TEST-FIXTURE] <prefix> …`、`<prefix>_RESULT …`。前缀写错 → `NO_FIXTURE_LINES` + warning，不静默当通过 |
| `card` | 过滤 `原子引擎[...]·<card>·…` 事件的卡 id（逗号可多个）；`*` 全部；缺省 = prefix 去掉开头 `ATOM_`。过滤后 0 条但有原子事件 → **保留全部并记 warning**（e01e8e… 这类长 id 不会丢读数） |
| `expect_result` | `yes` 必须见 `<prefix>_RESULT`；`no` 必须不见；空/`auto` 不判 |
| `expect_counters` | `k=v,k=v…` 逐项比对 `countersAfter`（见下「主计数」） |
| `wfquit` / `timeout_s` | 默认 240 / 300；命令行 `--wfquit` 覆盖全部场景 |
| `env` | `K=V;K2=V2`（JSON 可对象）；命令行 `--env K=V` 追加且**优先**于 manifest env |
| `extra_args` | 追加到 argv 末尾（空格分隔） |
| `notes` | 原样进 summary（列名未知的扩展列收进 `rec["extras"]` 不报错） |

Verdict：有期望（expect_result 非空或 expect_counters 非空）→ 全满足 `PASS`、否则 `FAIL`（`failures` 列原因）；没给期望 → `INFO`（只报读数，不影响退出码，除非 rc≠0/超时）。

### A.3 从每份日志抽什么（summary.json 全部字段；summary.md 表格+逐场景原文）

- **编码容错**：UTF‑8(‑BOM) 严格 → UTF‑16(BOM) → GB18030 → UTF‑8 替换（记 `replacement_chars`+warning）；`splitlines()` 吃 CRLF/单独 CR/LF 混排；`encoding` 入 summary。只读 `<logFile>`。
- `<prefix>_RESULT`（最后一条）：`result_seen`、`result_raw` 原文、`result` = 括号感知 k=v（支持嵌套 `targetBefore[id=… name=Boss Zagstruk …]`、`[ #0 … #1 …]` 列表、`slot=1[id=…]`、`energy=20→17`、整数/bool）。**`是否见 RESULT` = `result_seen`**。
- **计数**：`counter_snapshots` 收全部 `counters*[...]`；主计数 `counters_before`/`counters_after`/`counters_delta`：
  RESULT 行 `countersBefore*`/`countersAfter*` 优先（如 EC7 的 `countersBeforeHurt`）→ 否则 `play:` 行的 `countersBefore` + `countersText=` / `countersAfterPlay` / NOT_HIT 的 `countersNow`（NOT_HIT 以 countersNow 为准）。Δ = after−before 同名字段逐项。
- **原子事件** `atom_events`：任何夹具行里按 `<E##>` 分条后以 `原子引擎[` 开头的条目，按事件号去重保序；每条 `{event_id, engine, card, phase, kind: engine_step|combo_step|combo_summary, text 原文, counters 尾「计数[...]」}`。`atom_event_sets` 另存各 `atomEvents*` / `events*` 行原始集合及 `(no 原子引擎…)` 文本。`raw_atom_lines` 存非夹具行里出现原子引擎的原始行（正常 0）。
- **诊断**：`not_hit`（`_NOT_HIT*` 标签、原文、内含 countersBeforePlay/countersNow 计数）、`after_play`（`_AFTER_PLAY` 原文+解析字段，如 EC7/伏击的 `faceDown=True hasAmbush=True`）、`end`（`END fixture=… turn=… active=… winner=…`）、`begin`、`lifecycle`（ensureMyTurn/settleTurnStart/energy 行）、`def`、`planReadOnly`（`snapshot` 分段串 + `owns*` 布尔/`keywordForCard`）、`diag`（其它标签如 targetPick/enemyTroopScan/beforeTrigger/opening…，每条 ≤1600 字符）、`warnings`。
- **盘面/群组**：`boards`（`boardBefore/boardAfter/boardAfterBasePlay#N/afterEndTurn/boardAtNextOwnTurn…` → 单位列表 `{seat,slot,id,name,hp,atk,rng,armour,alive,stun,isStunned,faceDown,hasAmbush,exhausted,…}`）；`groups`（EC7 的 `friendlyBefore/friendlyAfter`、`enemiesBefore/enemiesAfter` 的 `#N slot=…[id=…]` 列表）。
- **状态** `status`：`RESULT` / `NOT_HIT`（无 RESULT 且有 `_NOT_HIT*`）/ `AFTER_PLAY_ONLY`（有 `_AFTER_PLAY` 无 RESULT 无 NOT_HIT）/ `NO_RESULT` / `NO_FIXTURE_LINES` / `NO_LOG`；自然局（fixture `-`）无夹具行 → `NATURAL`。

### A.4 离线解析已有日志（不跑游戏；单测/复算/复用旧证据）

```bash
python -I -X utf8 d:/4/Unity/工具/atomkit/atom_l2_batch.py run \
  --replay-log d:/4/_tmp_view/s495_atoms/player/logs/S495d_ATOM_ASH45.log \
  --out d:/4/_tmp_view/s496_agents/method/replay_ash45 \
  --expect-result yes --expect-counters executions=1,applied=1,stunned=1,buffed=0,steps=2,declined=0,drift=0
# RUN S495d_ATOM_ASH45 fx=ATOM_ASH45 rc=n/a elapsed=n/a ... result=yes status=RESULT verdict=PASS
```

`--prefix` 省略时：文件名里的 `ATOM_xxx` → 日志正文 `<P>_RESULT` / `_AFTER_PLAY` / `_NOT_HIT*` → 最高频夹具 token（`PRAY655_SOR15:` 这类无 RESULT 日志也能猜）。`--card '*'` 不过滤。`rc/耗时/trace` 记 `None`/`—`/`n/a`。

### A.5 自测（不跑真实游戏）

```bash
python -I -X utf8 d:/4/Unity/工具/atomkit/selftest/test_atom_l2_batch.py
# → SELFTEST PASS=261 FAIL=0 SKIP=0   （输出落盘 _tmp_view/s496_agents/method/selftest_l2.out；工件 selftest_l2/）
```

- **真实 s495 日志解析回归（只读 11 份）**：ASH45/AM42（v2）、TL44/GOF98/AM74（v4）、BL73/EC7（v5）逐项核对 RESULT 字段、目标 before→after、计数 before/after/Δ、原子事件 id/engine/phase/每条计数/原文关键子串、snapshot、盘面单位；GSC28/GSC9/GSC28_b（`NOT_HIT`、零事件、零 Δ、`faceDown=True hasAmbush=True`、revealed 后 board）；PRAY655_SOR15 非原子失败日志（`NO_RESULT` + 如实失败消息）。期望值硬编码在测试里（人工从原文读出），不是用被测解析器回填。
- **合成编码容错**：UTF‑8 BOM+CRLF、UTF‑16LE BOM+LF、GB18030+单独 CR、混入 `0xFF` 坏字节（→ `utf-8-replace` + replacement_chars=1 + warning，中文/事件仍可读）；卡过滤命中/未命中保留并 warning/`*`；错 prefix → `NO_FIXTURE_LINES`。
- **运行器（自测桩 `_tmp_view/s496_agents/method/fakeplayer/fake_player.cmd`，不是游戏）**：真实 subprocess 路径验证 4 场景正常/GBK/NOT_HIT/自然局 rc=0、每场景独立新 iso/rt（预埋陈旧 marker 重跑被清）、继承的陈旧 `WF_AUTODRIVE_TEST_ENV/FIXTURE` 被弹出、manifest env 与 CLI `--env` 优先、`-wfquit` 默认 240、`-wfshot` 文件、trace 27 B/3 行、stdout 单存；JSON manifest rc=5→FAIL rc3、期望不符→FAIL rc1、`--only` 未知→rc2、坏 manifest→rc2；超时 1 s → 1.1 s 内杀进程 `rc=TIMEOUT verdict=FAIL`；summary.md 两张表列数一致（转义 `|`）。
- **局限**：作者没有启动真实 WarpforgePlayer（也不被允许）；真实进程退出码 0xC0000005 等行为按规则记 FAIL，未实跑 v6/v7 新夹具；实测留给主对话。

---

## B. `landing/` —— 波次落账辅助（参数化 + dry-run + 原子预检）

### B.1 wave 规格 JSON（一份声明 = 证据 + 刷新 + 行落账）

```json
{
 "schema": "atomkit.wave_landing.spec/1", "wave": "v8",
 "title": "会话496 第六段 v8 …", "repo": "D:/4",
 "date": "2026-12-31", "collector": "主对话会话496（第六段·v8）", "baseline_batch": "B00_baseline_ledger",
 "hash_key_prefixes": ["EV-496-V8-SRC"],
 "evidence": [
  {"id": "EV-496-V8-ASSERT", "kind": "editor", "level": "L1", "path": "_tmp_view/s496_atoms/unity/B500_xx_run1.log",
   "locator": "TOTAL 行", "key_reading": "[B500…] PASS=… FAIL=0 GAP=0 TOTAL=…", "source_run": "B500….Run (Unity batchmode …)", "notes": "…"},
  {"id": "EV-496-V8-SRC-ATOM", "kind": "static", "level": "L1", "path": "Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_AtomEngine.cs",
   "locator": "文件整体", "key_reading": "StructuredAbility_AtomEngine.cs v8 最终树；md5 ", "source_run": "源码快照", "notes": "…", "hash_in_key": true},
  {"id": "EV-496-V8-ATOM-PLAYER-DA50", "kind": "player_injected", "level": "L2", "path": "_tmp_view/s496_atoms/player/logs/S496a_ATOM_DA50.log",
   "locator": "ATOM_DA50_RESULT / atomEvents", "key_reading": "…", "source_run": "WarpforgePlayer.exe …", "notes": "…"}
 ],
 "evidence_refresh": [
  {"prefix": "EV-484-OWNERPROBE-PROGRAM", "file": "Unity/工具/ownerprobe/Program.cs", "tag": "【496-v8更新】",
   "note": "【496-v8更新】会话496第六段在 Baselines 追加 B500_AtomTruthPick_Assert(…/…/…，与 Unity … 一致)；哈希刷新为最终文件 md5 {md5} size {size} B。"}
 ],
 "rows": {
  "owner": "主对话会话496（第六段·原子引擎v8 …/Editor L1）", "target_status": "已实现(Editor绿)",
  "evidence_ids": ["EV-496-V8-ASSERT", "EV-496-V8-OWNERPROBE", "EV-496-V8-RERUN-AFFECTED", "EV-496-V8-RULEENGINE-FULL", "EV-496-V8-SRC-ATOM", "EV-496-V8-SRC-B500"],
  "common": "【496落账·…】整波说明（自动拼在每行 run_notes 前：COMMON + name + '：' + note）",
  "cards": [{"uid": "DA50|normal|0|0", "name": "Sacred Standard", "batch": "B03_stat_cost_buff", "tag": "atom_…", "note": "逐行说明…"}]
 }
}
```

- `evidence`：字段即 `evidence_index.tsv` 14 列的前身；`sha256/md5/size` **现算**（流式）。`hash_in_key:true`（或 id 命中 `hash_key_prefixes`）时 key 追加 `<md5>；size <N> B`（SRC 快照口径）。已存在 id 幂等跳过。`batch` 可逐条覆盖，缺省 `baseline_batch`。`kind` 以 `player` 开头的条目不自动挂行（L2 不改进度分子）；`attach_to_rows:false` 可排除其它条目。
- `evidence_refresh`：刷新已有证据行的 sha256/md5/size 三列；把 key 里 `md5 <32hex>；size <N> B` 换成新值；若 `tag` 不在 notes 则追加 `；<note>`（`note` 是「；」后的整段原文，含标签，可带 `{md5}` `{size}`）。`tag` 兼作幂等判重。
- `rows`：12 行（或任意行数）逐条核对台账现有 `name`/`batch_id` 相符且 `row_status` 以 `未开工` 开头才改：`row_status=target_status`、`current_owner=tag`、`owner`、`evidence_ids`（分号连接）、`updated_at=date`、`run_notes=common+name+"："+note`。其它列与其它行原样。
- **两文件都先在内存算完并校验，再原子替换写盘**；任何预检失败（文件缺、name/batch 不符、非未开工、列数不对、重复 uid、evidence_ids 未声明…）→ `rc=2` stderr `[wave_landing] ERROR: …`，两个文件都不动（比旧脚本「先写 evidence 再 rows 断言失败留半落账」安全）。**不负责**重生成 `progress_summary.md`：落账后照旧跑 `python -I -X utf8 "Unity/资料/完全复刻/判据/战斗引擎分批台账/tools/check_ledger.py"`（它会重算 progress 并校验）。

### B.2 用法

```bash
# ① 直接按规格预演 / 落账（引擎入口）
python -I -X utf8 d:/4/Unity/工具/atomkit/landing/wave_landing.py --spec d:/4/_tmp_view/s496_atoms/wave_v8_spec.json --dry-run [--report dry.json]
python -I -X utf8 d:/4/Unity/工具/atomkit/landing/wave_landing.py --spec d:/4/_tmp_view/s496_atoms/wave_v8_spec.json [--report landed.json]

# ② 或生成独立草稿脚本（内嵌 SPEC；主对话审阅后跑；stdout 与旧脚本同款两行）
python -I -X utf8 d:/4/Unity/工具/atomkit/landing/make_wave_scripts.py --spec …/wave_v8_spec.json --out d:/4/_tmp_view/s496_atoms/update_ledger_s496_v8.py
python -I -X utf8 d:/4/_tmp_view/s496_atoms/update_ledger_s496_v8.py --dry-run --report …/dry.json
python -I -X utf8 d:/4/_tmp_view/s496_atoms/update_ledger_s496_v8.py            # 真写；打印 "evidence appended N total M" / "rows changed K"
```

`--dry-run` 打印：证据追加条数/总数/逐条 id+新算 sha256/md5/size、EV‑484 旧→新 md5/size/note_added、行数/状态/逐行 uid+name+tag+run_notes 长度、**两文件落账后 md5 预测**；`--report` 出机器可读 JSON（`evidence.before_total/after_total/appended[]/refresh[]/md5_after`、`rows.changed[]/md5_after`、`written`）。`--repo` 可指向沙盒副本（自测用）。真写模式下 stdout 仍只有 legacy 两行，便于日志对拍。

旧脚本迁移：`python -I -X utf8 …/landing/legacy_to_spec.py --legacy _tmp_view/s495_atoms/update_ledger_s495_v7.py --out v7_spec.json` → 抽出 DATE/COLL/BB/CARDS/COMMON/OWNER/EVS、证据 `new` 表、SRC 哈希前缀、EV‑484 刷新语句（只读 ast+exec 常量，不调用旧 update）。抽出的 v7 规格留在 `_tmp_view/s496_agents/method/landing/v7_spec.json` 可当模板。目前实测只覆盖 v7（v4–v6 同构但未跑）。

### B.3 自测（字节级等价对拍，全在沙盒；不碰正本）

```bash
python -I -X utf8 d:/4/Unity/工具/atomkit/selftest/test_landing.py   # → SELFTEST PASS=106 FAIL=0
```

- 基线：`git show 3dc5b843^:<台账文件>` 只读取会话494 末 444 态（evidence 220 行、rows 1814 行其中 v7 12 行 `未开工(待批)`），复制到 `sandbox_A/B/C`；证据素材里 `.cs` 源码复制冻结（防并行写手改动），大日志只读硬链接。
- **A = 旧 `update_ledger_s495_v7.py`（仅把 REPO 常量换成 sandbox_A）**：rc=0，stdout=`evidence appended 7 total 227` / `rows changed 12`。
- **B = legacy_to_spec → make_wave_scripts 生成脚本**：`--dry-run` rc0、不写盘、给出落账后 md5 预测；实跑 rc0 → **B 的 `evidence_index.tsv` 与 `ability_rows_v50.tsv` 与 A 逐字节相同（字节断言 PASS）**，stdout 与 A 完全相同；实际 md5 == dry-run 预测 md5（本轮冻结快照下为 evidence `5ed63db9…` 146263 B、rows `034e35ce…` 1204993 B；evidence 哈希随被冻结的 `.cs` 源码快照而变，以当次 selftest 输出为准）。
- 语义核对：B 追加的 7 条证据行 sha256/md5/size == 冻结源文件实算，SRC key = key_reading+md5+`；size N B`；非哈希列与真实正本同 id 行相同；EV‑484 的 0–12 非哈希列与正本一致、哈希==冻结 `Program.cs`、notes = parent 原文 + `；【495-v7更新】…md5 … size … B。`；落账 12 行与真实正本对应行逐字节相同（`identical 12/12`），其余行/表头未动。
- **原子性**：对已落账沙盒再跑 → rc2 `不是 未开工`，两文件 md5 不变；name 不符 / 证据文件不存在 / 重复 uid / evidence_ids 未声明 → 均 rc2、沙盒 C 不变；真实正本两台账与 `ownerprobe/Program.cs` 前后 md5 不变。
- 观察：live `StructuredAbility_AtomEngine.cs` 在 v7 提交后被其它工作继续改动（b356…/2783 行 → 期间见 34a9…/3184 行），故 `EV-495-V7-SRC-ATOM` 无法与旧正本整行逐字节相同（6/7 仍整行相同）；A/B 用同一冻结副本，等价结论不受影响。这是并行写手现实，也提醒落账时 SRC 哈希以当刻文件为准/或明确钉 git 提交归档件。

---

## C. `lanespec/` 原型 + `tax/` 量化

```bash
python -I -X utf8 d:/4/Unity/工具/atomkit/lanespec/gen_lane_facts.py --spec d:/4/Unity/工具/atomkit/lanespec/examples/v7_timed_lane.json --out d:/4/_tmp_view/s496_agents/method/tax/proto_lanespec
python -I -X utf8 d:/4/Unity/工具/atomkit/selftest/test_lanespec.py   # → SELFTEST PASS=26 FAIL=0
python -I -X utf8 d:/4/Unity/工具/atomkit/tax/measure_tax.py          # → wave_sizes.tsv / v7_composition.tsv / summary.json
```

- `gen_lane_facts.py`：读 live `cards_truth.json` + `gt_canon.py`（只读）→ `lane_facts.json`（逐卡 targeted、每行 canon、buffType→原子类型、stats/trait/traitValue、五 until* 位→expiry_code 0/1/2、criteria 非零字段、criteria_rest_zero）+ `canon_table.cs`（与 v7 手写 `_atomBuffOnlyTimedCanonPairs` / `_atomBuffOnlyTimedPairTargeted` 同形的纯数据片段，29 行）。
- 自测对拍提交版 v7（git `3dc5b843`，md5 `b356511b…`）：**canon 12/12 串逐字相同、targeted 6/6 相同、整块（去注释/空行）逐行相同**；12 行事实全部与 v7 手写闸口径抽查一致（AddStats/AddTrait、到期码、增量、trait 350/1240/980/460/310、criteria traitsFilter 1240/680/excludeTrait/keywordFilter 5）。**只是数据表，不生成闸/执行体/断言，也不改产品**；证明「canon/期望表可从 truth 机读直出」，但仅占 v7 产品新增 ~4%，单独做的 ROI 低。
- `measure_tax.py` 数据与结论见 REPORT §脚手架税。

---

## 交付边界

- 新增仅 `Unity/工具/atomkit/`；`_tmp_view/s496_agents/method/` 为自测/量化 scratch（不入库）。未改 `Unity/工具/ownerprobe/`、产品 Core/断言/truth/台账/交接/手册/夹具，未 commit/push。
- 作者未启动 Unity/Player/游戏；所有「通过」均指工具自测（真实旧日志离线解析 + 假 Player 桩进程管线和沙盒台账对拍 + truth 数据对拍）。
