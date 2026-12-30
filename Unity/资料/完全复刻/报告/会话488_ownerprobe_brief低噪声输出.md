# 会话488（2026-12-31）· 第二项可靠优化：ownerprobe `--brief` 低噪声输出（全量输出 214,351 B → 4,647 B，−97.8%）

> 延续会话487 `ownerprobe` 多目标并行优化。本轮只优化**工具输出体积/进入模型上下文的噪声**，不改宿主、断言、产品、判定或退出码。
> 结论：**已完成并回归**。17张全绿 `all` 的 stdout+stderr 214,351 B → stdout 4,647 B、stderr 0 B，**体积约 −97.8%（约46×更小）**；红/异常诊断行完整保留，rc 不变。可与默认并行叠加，墙钟仍约20.2 s。

## 一、改动

- 文件 `Unity/工具/ownerprobe/ownerprobe.sh`：md5 `61f7fadc5b36788997837af0f4b7c539`，9,998 B（纯并行版 `7edba0eb…`/9,145 B 见会话487报告；之前备份 `_tmp_view/s487_ownerprobe.sh.before_brief`）。
- 新增脚本自身选项 `--brief`：不传给宿主。脚本捕获每个目标原始 stdout/stderr 到临时文件后，只重放：
  - stdout：`[ownerprobe] SUMMARY|baseline|GREEN|RED|EXCEPTION` 行；
  - stdout：断言 `[TAG] FAIL …` / `[TAG] GAP …` 行；
  - stderr：仅 `[ownerprobe] EXCEPTION|RED` 行；
  - 其余产品 Log/Warning/Error、逐条 PASS/METRICS/RUN 行不进输出。rc 仍取原始进程退出码；判定不受影响。
- `--brief` 与 `-j N` / `--jobs N` / `OWNERPROBE_JOBS` 可同时使用；未给 `--brief` 时行为与之前完全相同（默认全量/详细日志照旧）。
- 文档：`ownerprobe/README.md` 用法+§3.2、施工手册 r14、`.claude/skills/rule-engine-wave/SKILL.md` 建议子代理交回前改跑 `--brief <AssertClass>` / `--brief all`；台账 evidence_index 刷新 EV-487-OWNERPROBE-PARALLEL 哈希并新增 EV-488-OWNERPROBE-BRIEF。

## 二、实测

| 命令（最终树17张） | rc / 结果 | stdout | stderr | 合计 | 墙钟 |
| --- | --- | ---: | ---: | ---: | ---: |
| 默认全量（会话487并行，无brief） | rc0 green17 red0 err0 | 60,920 B | 153,431 B | **214,351 B** | ~20.5 s |
| `--no-build --brief all` | rc0 green17 red0 err0 total17 | **4,647 B / 52行** | **0 B** | **4,647 B（−97.8%）** | 20.2 s |

- brief green 输出每条断言3行：SUMMARY（含断言自身 TOTAL）、baseline MATCH、GREEN；末尾 `[ownerprobe.sh] BATCH done: green=17 red=0 err=0 total=17 rc=0`。证据 `_tmp_view/s488_brief_all.out` / `.err`。
- **红/诊断不丢**（scratch `_tmp_view/s488_brief_test/S488_BriefProbe_Assert.cs`：1 PASS + 1 FAIL + 1 GAP + 一条产品噪声 Log，`--brief --extra`）→ rc=1；实际输出仅：
  - `[ownerprobe] SUMMARY S488_BriefProbe_Assert pass=1 fail=1 gap=1 | [S488BRIEF] PASS=1 FAIL=1 GAP=1 TOTAL=3`
  - `[ownerprobe] baseline … = none`
  - `[ownerprobe] RED … rc=1 reason=assertion-fail(fail=1 gap=1)`
  - `[S488BRIEF] FAIL fail.line.kept | expected=1 actual=2`
  - `[S488BRIEF] GAP gap.line.kept | pending`
  - PASS 行与噪声 Log 被压掉，stderr 0 B。证据 `_tmp_view/s488_brief_red.out/.err`。
- `--no-build -q --brief --expect pass=1,fail=0,gap=0 B485_Gof79_Assert` → rc=1；输出 SUMMARY、`RED … reason=expect-mismatch`（保留）。证据 `_tmp_view/s488_expect_brief.out`。
- `bash -n` 语法通过；`check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=10 passed=29。台账 progress md5 `f30820d7cd5086473d651aa7c9ed8e2d`、evidence md5 `5c44183fd585bf70ffc657e15962c731`。

## 三、边界与意义

- 只减小工具输出字节/上下文噪声，**不改变任何断言、产品逻辑、判定、退出码**；不把它直接等同实测 LLM tokens 降幅（实际节省取决于调用方是否把工具输出放进上下文）。
- 建议子代理标准交回自测：`ownerprobe.sh --brief <AssertClass>`；全量：`ownerprobe.sh --brief all`（默认并行）。需要完整产品诊断时去掉 `--brief`，用 `-q/-v/--diag`。
- 与会话487并行优化叠加：全量回归从旧顺序约65.0 s/214 KB 输出 → 默认 `--brief all` 约20.2 s/4.6 KB；引擎台账状态仍 428/1814=23.59%，无产品/行改动，未 commit/push。
