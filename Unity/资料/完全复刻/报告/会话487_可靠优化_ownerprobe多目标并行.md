# 会话487（2026-12-31）· 可靠优化：ownerprobe 多目标并行执行（all 全量回归 64.96 s → 20.47 s，3.17×）

> 用户「继续，需要完成一个可靠的优化」。本轮不再扩引擎/工具能力，只做一个**封闭、可实测、可回归**的优化：`ownerprobe.sh` 多目标（含 `all`）由顺序执行改为有界并行。
> 结论：**已完成并验证**。本机16逻辑核、最终树17张断言：顺序 `--jobs 1 all` **64,960 ms** → 默认并发 **20,467 ms（3.17×，墙钟−68.5%）**；`--jobs 16 --no-build` **15,172 ms（4.28×，−76.6%）**。全部 rc=0/green=17/red=0/err=0。只降低全量回归墙钟，**不减少 LLM tokens**；语义/断言/产品零改动。

## 一、改动

- 文件：`Unity/工具/ownerprobe/ownerprobe.sh` 130→188 行，9,145 B，md5 `7edba0ebd7a0356ca55e10d13edbeb89`，sha256 `4e553d33d7f3eee1…`（备份 `_tmp_view/s486_pray/ownerprobe.sh.before_parallel` md5 `e8a7c5dfea35bab60f7a8a55ad5a5906`）。
- 新增选项：`-j N` / `--jobs N` / 环境变量 `OWNERPROBE_JOBS=N`；`-j 1` 强制旧顺序行为，单目标路径与旧版相同；多目标未指定时默认并发 `min(8, nproc)`。
- 实现：每张断言仍是独立 `dotnet` 进程（独立静态状态，与原设计一致）。按 chunk 最多 N 个后台进程；每个输出重定向到 `mktemp -d` 临时目录，chunk 全部完成后按原目标顺序整块重放 stdout/stderr，rc 聚合规则与旧版逐分支相同，结束清理临时目录。`--list/--build-only/--extra` 等原路径不变。
- 文档：`ownerprobe/README.md` 用法 + §3.1；施工手册 r13；`evidence_index.tsv` +EV-487-OWNERPROBE-PARALLEL。

## 二、实测（本机 nproc=16；17张已登记断言，最终树 2026-12-31）

| 模式 | 命令 | 墙钟 | 相对顺序 | 结果 |
| --- | --- | ---: | ---: | --- |
| 顺序（旧行为） | `ownerprobe.sh --jobs 1 all` | **64,960 ms** | 1.00× | rc=0 green=17 red=0 err=0 total=17 |
| 默认并行 | `ownerprobe.sh all` | **20,467 ms** | **3.17×** | 同上 rc=0 |
| 高并发上界 | `ownerprobe.sh --no-build --jobs 16 all` | **15,172 ms** | **4.28×** | rc=0 green=17 |
| 单目标 | `ownerprobe.sh --no-build -q B486_Pray655_Assert` | 4,708 ms | —（顺序路径不变） | rc=0 pass=300 |

- 输出等价：顺序 vs 默认并行，stdout 60,921 B；把每个断言的 `run_wall_ms/peak_working_set_mb/managed_heap_mb` 运行期测量值归一化后**逐字相同**（Tag/PASS/FAIL/SUMMARY/baseline/METRICS 其余字段一致）；stderr 153,431 B **逐字节相同**（`cmp` 通过）。
- 退出码回归（最终脚本实测）：
  - `--no-build -q --jobs 2 --expect pass=1,fail=0,gap=0 B485_Gof79_Assert B485_Unstable81_Assert` → 两者 RED reason=expect-mismatch，`BATCH green=0 red=2 err=0 total=2 rc=1`。
  - `--no-build -q --jobs 2 B485_Gof79_Assert NoSuch_Assert` → 前者 GREEN，后者找不到类，`BATCH green=1 red=0 err=1 total=2 rc=2`。
  - `--no-build -q --jobs 2 B485_Gof79_Assert B485_Unstable81_Assert` → rc=0 green=2。
- 脚本 `bash -n` 语法通过；台账 `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=10 passed=29（旧基线漂移预期；新增 EV 哈希匹配）。

## 三、边界与证据

- 只优化**时间**：tokens、LLM 推理成本、单张断言耗时均不变；每张断言内部 `run_wall_ms` 会因并发略波动（属正常计时噪声），PASS/FAIL/GAP 计数与诊断内容逐字不变。
- 内存：并发约等于进程峰值×N。本机默认8（17进程分3 chunk：8+8+1）与 `-j16` 实测均通过；低内存机可 `OWNERPROBE_JOBS=2` 或 `-j 1`。chunk 方式在17张这种数量下负载均衡良好；更多断言时可继续用2–3轮chunk。
- 证据：`_tmp_view/s487_ownerprobe_seq.out` / `.err`、`_tmp_view/s487_ownerprobe_par.out` / `.err`、`_tmp_view/s487_ownerprobe_j16.out`、`_tmp_view/s487_expect.out`、`_tmp_view/s487_bad.out`、`_tmp_view/s487_pair.out`、`_tmp_view/s487_verify_final.out`。evidence/progress 最终哈希：`evidence_index.tsv` md5 `d749783adab3ed4a985a360380777eb5`、`progress_summary.md` md5 `5db6939a7e8b47f7f57db0754bdf6574`。
- 引擎台账状态不变：已实现 Editor绿 428/1814=23.59%，本轮未新增/未改动任何产品/断言/行；未 commit/push。
