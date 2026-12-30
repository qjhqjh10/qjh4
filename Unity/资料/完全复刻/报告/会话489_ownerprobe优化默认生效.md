# 会话489（2026-12-31）· ownerprobe 优化默认生效（自动 brief + 内存感知高并发；默认 all 16.78 s / 4.6 KB）

> 会话487/488 把并行与 `--brief` 做成了**选项**；本轮把它们变成**默认行为**，调用方无需记参数即获得收益。不改宿主/断言/产品/判定/rc。

## 最终默认 vs 旧默认（17张断言，本机16逻辑核 MemFree≈20 GB）

| 项 | 会话486旧默认 | 会话489新默认 | 改善 |
| --- | ---: | ---: | --- |
| `ownerprobe.sh all` 墙钟 | ~65 s（顺序，含构建） | **16.78 s（含增量构建）** | **约3.9×** |
| all stdout+stderr | 214,351 B（60,920+153,431） | **4,647 B stdout / 0 B stderr** | **−97.8%** |
| 单张默认（`--no-build B486_Pray655_Assert`）输出 | ~17 KB（-q仍17,001 B） | **269 B stdout / 0 B stderr** | 约−98% |
| 结果 | rc0 green17 | rc0 green17 red0 err0 total17，17条 baseline MATCH | 不变 |

## 改动（`ownerprobe.sh` 211行，10,967 B，md5 `ac6753ba1afedf620d3204674d8e5633`）

1. **自动 brief**：未显式给 `--full/--no-brief`、`--brief` 或宿主诊断选项（`-q/-v/--diag/--resources` 等）时，默认 `BRIEF=1`。`--full`/`--no-brief` 恢复旧详细日志；显式 `-q/-v/--diag/--brief` 保持各自原语语义（`-q` 不自动叠 brief）。`--expect` 未列入显式保持原样的选项（默认仍 brief；要全量加 `--full`）。
2. **默认并发内存感知**：多目标默认 `min(16, nproc, MemFree/(512MB))`；读 `/proc/meminfo` 的 MemFree 估算，低内存自动降并发，不可读则只用CPU上限。`-j N`/`--jobs N`/`OWNERPROBE_JOBS` 仍覆盖，`-j 1` 强制顺序。

## 验证

- `ownerprobe.sh all`（含构建）→ rc=0；stdout 4,647 B/52行、stderr 0 B（`_tmp_view/s489_default_all.out/.err`）。
- 默认单张 → rc=0；SUMMARY/baseline/GREEN三行，269 B（`_tmp_view/s489_default_single.out`）。
- `--no-build --full all` → rc0；stdout 60,920 B、stderr 153,431 B，旧详细输出完整保留（`_tmp_view/s489_full_all.out/.err`）。
- `--no-build -q B486_Pray655_Assert` → rc0；stdout3,471 B + stderr13,530 B =17,001 B，显式 `-q` 原语义保留（`_tmp_view/s489_q_single.out/.err`）。
- 默认红例 scratch（1 PASS+1 FAIL+1 GAP+噪声 Log）→ rc=1，仅 SUMMARY/baseline/RED + `[S488BRIEF] FAIL …` / `GAP …`，stderr 0（`_tmp_view/s489_red_default.out/.err`）。
- `--list` 正常列出17条 baseline；`bash -n` 通过；`check_ledger.py` PASS errors0 warnings0 passed28；`--verify-hashes` PASS errors0 warnings10 passed29（EV-487/488刷新哈希，新增 EV-489-OWNERPROBE-DEFAULTS）。progress md5 `92388a411daa0c46ba081a9cebd37ff6`、evidence md5 `2cad5b30c2e5a4f2d2f3d03cefb77d42`。
- 文档：README §3.3、手册 r15；rule-engine-wave skill 已推荐 `--brief`（默认也生效）。备份 `_tmp_view/s488_ownerprobe.sh.before_defaults`。

## 边界

- 只优化工具默认输出体积与全量并发；不减少 LLM tokens 本身，不减少单张断言内部耗时，不改任何 engine 行为/台账行状态（仍 428/1814=23.59%）。实际上下文节省取决于调用方读取工具输出；现在默认即小输出，无需记忆参数。未 commit/push。
