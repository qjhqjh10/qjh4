# 战斗引擎分批台账 · 用户验收核销记录

> 本文件是人工维护的验收记录，不是 `progress_summary.md` 的生成输入。行级 `row_status` 继续表达实现/证据级别（如 `已实现(Editor绿)`、`免测（证据）`）；用户验收在此登记并同步写入对应行的 `run_notes`（前缀 `【474用户核销】`）。用户验收 ≠ 代理批验收，也不改变未关闭的证据缺口或残余项。

## 2026-12-29 会话474 · 用户核销交接473 A组第9项（战斗引擎多子代理并行合并交付）

- 用户口令（会话474）：「A. 已完成、待你验收，可以核销。」
- 核销范围：交接 `交接_第四百七十三会话.md` §四「战斗引擎并行子代理与合并结果」交付的三线，共 **21 行**，均已有 Editor 实跑与最终全量 `RuleEngineTest 17349/17349`（`EV-473-*`）：
  - **B14 doOnlyVfx**：10 行 `免测（证据）`（规则层：ca3 仅表现/空效果不改状态；Editor `B473_DoOnlyVfx_Assert` 81/0/0）。证据 `EV-473-B14-VFX-EDITOR`。
  - **B06 抽牌波1**：1 行 `UM36|normal|0|0` 英雄的休息 `已实现(Editor绿)`（Editor `B473_DrawDeck_Assert` 50/0/0）。证据 `EV-473-B06-DRAW-EDITOR`。
  - **B02 伤害/治疗波3**：10 行 `已实现(Editor绿)`：`BL42`、`AM53`、`DA24`、`GOF60`、`SAU73`、`UM72`、`UM79`、`SW30`、`BL31`、`SOR14`（Editor `B473_DamageHeal_Wave3_Assert` 87/0/0，含 BL31 产品修正）。证据 `EV-473-B02W3-EDITOR`。
- 登记：21 行 `run_notes` 追加 `【474用户核销】`；`row_status` / `current_owner` / `evidence_ids` 等不动。`check_ledger.py --no-write` 仍 PASS（errors=0 warnings=0 passed=28）。
- **不改变**：B00 台账的 `批验收通过（代理验收）` 计数仍为 0（本次是用户对已交付范围验收，不是代理批验收）；三线交付时如实列出的残余（B14：GOF90/Master Chronomancer 原版 GetTargets 可能耗 RNG 未模拟、纯表现/VFX 未做、B116 手牌上下文未改；B06：仅 UM36 一行、ASH53/Master Tactician 留旧路、同步抽牌时序差未对拍；B02：AM67 与 257 行架构阻断未做、旧波目标池扫描序差异）继续作为后续波/残余另办，不因核销视为已修或已验。
- 备份：`_tmp_view/s474_main/ledger_backup/ability_rows_v50_before_s474.tsv`（改前 md5 `cb3eb14f04d9d46d0f2edb92223d6014`）；改后 md5 见当次提交/报告。
