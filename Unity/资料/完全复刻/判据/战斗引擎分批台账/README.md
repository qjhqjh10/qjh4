# 战斗引擎分批台账（运行台账 · B00 初始化）

- 位置：`d:/4/Unity/资料/完全复刻/判据/战斗引擎分批台账/`（正式运行台账目录）。
- 初始化：2026-12-29，会话469 方案 B00「基线冻结·台账·对拍工具」文档/数据子代理。
- 性质：**运行台账骨架 + 只读校验/摘要工具 + 基线证据索引**。本次只做静态盘点结果的升格与初始化，**没有改任何产品源码、Editor断言、卡表、账本正本、交接、报告、方案正本、Unity工具；没有跑 Unity/游戏/Player/git；不是新验收，不写任何“已通过/已完成”结论**。
- 一句话口径：**方案正本是指南，本目录是运行台账；所有百分比/状态计数由脚本从台账现算，不手抄。**

---

## 一、与方案正本的关系

| 文件 | 角色 | 说明 |
|---|---|---|
| `Unity/资料/完全复刻/方案/战斗引擎_分批解决实施方案_1229.md` | 指南/设计正本 | 定义口径（§一/§二）、批次划分（§三）、每批循环与问题格式（§四）、判据层级（§五）、台账设计（§六）、门禁与总退出（§七）、首批安排（§九）。本目录不修改它。 |
| 本目录（`判据/战斗引擎分批台账/`） | 运行台账/现状真相 | 存盘点升格表+运行列、issues、evidence_index、progress_summary 与校验脚本。进度汇报以这里脚本读数为准。 |
| `d:/4/_tmp_view/s469_plan/` | 盘点种子/证据（只读） | 会话469只读盘点的原始 TSV/JSON/MD/脚本。**原件不修改、不挪走**；本目录的升格件与它的关系见 §二/§六。 |

- 方案里的数字是 2026-12-29 v50 冻结快照的设计依据；开工后台账现状若与方案数字不同，以能重跑的盘点/台账为准（方案§附：先重跑盘点更新台账再谈进度），不得拿旧稿数字硬压新读数。
- 本目录只落实 B00 所需的一个子集（见 §九），不宣称方案§6.1列的建议文件已全部建立。

---

## 二、文件清单与编码

| 文件 | 性质 | 数据行 × 列 | 编码/说明 |
|---|---|---|---|
| `README.md` | 人工维护的口径与操作手册 | — | UTF-8 无BOM、LF、末尾换行 |
| `card_landing_v50.tsv` | 盘点表升格（逐卡，1142张） | 1142 × 24 | UTF-8 **BOM**、LF、末尾换行；与 `_tmp_view/s469_plan/card_landing_v50.tsv` 逐字节一致；未加运行列 |
| `ability_rows_v50.tsv` | **主运行台账**（逐truth行，1814行） | 1814 × 23 | 前16列为盘点原列（逐格未改），后7列为追加运行列；UTF-8 BOM、LF、末尾换行 |
| `env_cards_39.tsv` | 环境卡运行台账（独立39张） | 39 × 18 | 前12列为盘点原列（逐格未改），后6列为追加运行列；UTF-8 BOM、LF、末尾换行 |
| `batch_matrix.tsv` | 13个互斥行批矩阵 | 13 × 10 | 与种子逐字节一致；未加运行列；UTF-8 BOM、LF、末尾换行 |
| `issues.tsv` | 问题/证据缺口登记 | 10 × 24 | 初始化时登记方案已写明的事实；UTF-8 BOM、LF、末尾换行 |
| `evidence_index.tsv` | 基线证据索引（路径+读数+哈希） | 49 × 14 | UTF-8 BOM、LF、末尾换行；哈希为B00时点实际计算值 |
| `progress_summary.md` | **生成物**（行/卡/批/环境/issues/证据计数） | — | 由 `tools/check_ledger.py` 生成，UTF-8 无BOM、LF；**请勿手改** |
| `tools/check_ledger.py` | 只读校验+摘要生成脚本 | — | 仅写 `progress_summary.md`（或加 `--no-write` 则完全不写）；不修改任何TSV/产品 |

**TSV 统一规范**：UTF-8 with BOM（首字节 `EF BB BF`）、Tab 分隔、仅 LF（无 CR/CRLF）、末尾有换行、每行列数等于表头。原盘点四表已是该格式，升格时保持；新增的 issues/evidence 同规范。Markdown 为 UTF-8 无BOM、LF、末尾换行。

**升格规则**：只允许在原盘点列之后**追加**运行列，既有列的顺序、名称、含义、取值一律不动（脚本将前16/前12列与 `_tmp_view/s469_plan` 原件逐格对比，并在种子存在时对照两复制表逐字节一致）。如日后需要新运行列，只能继续往后加，并同步更新 `tools/check_ledger.py` 的 schema 常量与 README。

---

## 三、口径与不变量（照方案§一/§二/§三）

### 3.1 分母

- **主台账的一行 = 一个 truth 逻辑行**：`row_uid = cardId|ctx|abilityIndex|logicIndex`（证据TSV实际使用竖线分隔）；`ctx ∈ normal / active / alt`。一行不等于一个正文op：同一行可展开多个正文op，一个正文op也可能覆盖多行。
- `cards_engine.json` v50 实长 **1142** = 官方原版池 **1129**（收藏可见 **1005** + 官方隐藏但可被生成/打出/挂载 **124**）+ 🔶自设计 `TRANSFORM_*` **13**（单列，不计官方完成度）。
- `cards_truth.json` 中官方1129张的 truth 行：normal **1621** + active **192** + alt **1** = **1814**，全部进 `ability_rows_v50.tsv`，13个互斥行批 B02–B14 每行恰属一批，合计1814。
- **有行卡1044张**（卡可跨批）；无行卡98张 = 官方 `exempt_no_effect_tree` **85**（全部unit白板数值+关键词）+ 自设计 **13**。
- **环境卡39张**（`offensive_env_cards.json` / spellType200模板）是独立表 `env_cards_39.tsv`，**不进** 1142，也**不进** 1814 行分母；`cards_engine` 卡种计数里的 `defence 39` 是防御卡，不是环境卡。
- truth 非主池222个id（附魔模板/选项卡模板/其它隐藏变体等）不在主计数；本初始化**未建** 86附魔模板/57选项卡模板/静态层独立台账（见§九）。

### 3.2 证据级别与不越界

| 级别 | 含义 | 能说明什么 | 不能说明什么 |
|---|---|---|---|
| L0a 原版动态oracle | 原版客户端实跑只读读数 | 该场景原版何时/对谁/数值/顺序 | 不外推其他场景或随机分支；探针有盲区时记未定 |
| L0b 原版静态第一权威 | 反编译、truth原始SO、原版模板 | 分支/字段/资格/公式等确定事实 | truth是SO快照不是运行结果 |
| L1 Editor宿主断言 | `RuleEngineTest.Run`、`B47x_*_Assert`等 | 代码路径被走到、读数符合断言、回归不破、单owner | 不是原版对拍；不等于语义正确；不能代替动态验收或真Player |
| L2 真Player实跑 | 最终Player DLL隔离根运行 | 生产装配/真实场景/自然路径真的发生 | 注入局不是自然发牌、不算验收主证；中间DLL绿不能记最终账；单局不代表全卡 |
| L3 整块同剧本逐拍对账 | 原版↔复刻最终Player同剧本逐拍diff | 整块规则时序/数值/事件顺序一致 | B16尚未开展 |
| BASE 基线指纹/盘点 | 构建产物、数据/源码/盘点种子的身份记录 | 记录的是哪个版本 | 本身不是正确性/验收证据 |

- 台账里“已实现(Editor绿)”**只到实现级**（代码落点/owner确认 + 当时Editor断言/回归绿），不写“通过/验收”。
- 只有同时满足方案§7.3口径、且有证据与关闭issues，才可写“批验收通过（代理验收）”；用户保留最终反馈与验收权。初始化时该状态 **0行、0批**。
- 旧全卡审计（2026-11-02，1128张，716对/327未验到/85免测）只作历史参考：GSC45旧判“对”已证为假阳；旧716/1128不得当进度分子。
- 未开工/legacy只表示“尚无确认的结构化/直派owner”，不等于已确认功能缺陷；`insufficient_evidence`类issues也不等于bug。

---

## 四、运行列与状态口径

### 4.1 `ability_rows_v50.tsv`（前16列盘点原样，后7列运行）

| 追加列 | 含义 |
|---|---|
| `row_status` | 行级运行状态（取值见下）；进度摘要按此计数 |
| `current_owner` | 当前执行owner的机器标签；初始取自盘点落点/方案§6.2；实现后改为新结构化handler/族名（ASCII标识） |
| `owner` | 责任人；初始为空=未指派。主对话派活后写人名/角色 |
| `evidence_ids` | 该行当前状态所依据的 `evidence_index.tsv` 的 evidence_id；多个用半角分号 `;` 分隔 |
| `issue_ids` | 该行关联的 `issues.tsv` 的 issue_id；多个用 `;` 分隔 |
| `updated_at` | 本行运行列最后更新日期 `YYYY-MM-DD`；初始化全部 `2026-12-29` |
| `run_notes` | 运行说明/口径备注；盘点证据仍在原 `row_evidence` 列，不改写 |

**初始状态映射（2026-12-29 静态盘点 → 运行状态；`--strict-initial` 会逐行断言）**

| 盘点落点 `row_landing` | 行数 | 初始 `row_status` | 初始 `current_owner` | 口径 |
|---|---:|---|---|---|
| `structured_data_driven_whitelist` | 15 | 已实现(Editor绿) | `structured_whitelist` | 结构化白名单15行/15卡（B06 2、B08 8、B09 5）；仅实现级 |
| `dedicated_direct_active_ca462` | 31 | 已实现(Editor绿) | `direct_active_ca462` | 主动ca462 triggerPray直派31行/31卡（全在B11）；仅实现级 |
| `dedicated_direct_active_ca320` | 1 | 已实现(Editor绿) | `direct_active_ca320` | SW9主动ca320直派1行（B11）；仅实现级 |
| `unknown_generic_text_main` | 1594 | 未开工(待批) | `generic_text_unknown` | 通用normal旧正文主路，行级op归属unknown；待所属批 |
| `unknown_legacy_active_ops` | 161 | 未开工(待批) | `active_ops_unknown` | active160+alt1旧`RunActiveRowOps`正文主路；待B11 |
| `unknown_pending_vfx_only_check` | 10 | 未开工(待批) | `pending_vfx_check` | ca3 doOnlyVfx仅表现待核（B14）；**不先当免测**，核后可能迁免测或回效果批 |
| `fallback_dedicated_ca50_text_empty` | 1 | 未开工(待批) | `fallback_ca50` | GSC45 ab0/lg1 ca50：仅正文op空时条件兜底；Editor B123_E1 35/0只证该路；主路未以truth为唯一owner，**不计入47行** |
| `confirmed_gap` | 1 | GAP登记 | `gap_none` | GSC45 ab0/lg0 ca100不结算，已确认缺口，issue B09-I001；未修 |
| **合计** | **1814** | — | — | — |

- **为什么ca50兜底不计入47**：方案§2.3.2头条口径“有确认非正文owner = 15+31+1 = 47行”；同节把条件性ca50兜底1行与仅表现待核10行、通用旧路1755、缺口1行一起列在其余1767行。为与方案/汇报口径一致，初始把它记`未开工(待批)`并在 `current_owner=fallback_ca50`、`run_notes`、issues备注里保留“该条件路已由B123_E1验证”的事实。若主对话日后认定其实现关闭，须按正常升级流程补证据并同步更新口径说明，不能静默改数。
- **主动直派32行的Editor绿依据**：方案§2.3/§2.7确认ca462/320直派非正文owner；其 `evidence_ids` 指向 `EV-AUDIT-S462-ABILITY`（会话462静态审计）+ 源码指纹 + `EV-B00-RULEENGINE-R3`（最终全量宿主回归17349/17349）。B00没有找到单独的R462/R320历史断言日志归档，因此没把它们伪造成独立Editor日志条目；若主对话要求更细证据，可另补。

**`row_status` 允许取值**（方案§6.2 impl/final状态合并为台账一行级状态；脚本按白名单校验）：

- 初始实际出现：`已实现(Editor绿)`、`未开工(待批)`、`GAP登记`。
- 后续可用：`实现中`、`已实现(typecheck绿)`、`有问题`、`修复中`、`待复验`、`待验收`、`验收中`、`实现关闭`、`批验收通过（代理验收）`、`免测（证据）`。
- 升级守卫（脚本强制）：凡 `已实现(typecheck绿)`、`已实现(Editor绿)`、`待验收`、`验收中`、`待复验`、`实现关闭`、`批验收通过（代理验收）`、`免测（证据）` 必须有非空 `evidence_ids`；`GAP登记` 必须有非空 `issue_ids`；`批验收通过（代理验收）` 除证据外，其引用的所有issue必须已 `closed` 或 `archived_not_a_bug`。
- 状态推进建议（从现状到关闭）：`未开工(待批)` → `实现中` → `已实现(typecheck绿)` → `已实现(Editor绿)` → `待验收` → `验收中` → （红项 `有问题` → `修复中` → `待复验` → 再验收）→ `批验收通过（代理验收）`；`实现关闭` 只表示实现级关闭，仍可继续验收。

### 4.2 `env_cards_39.tsv`（前12列盘点原样，后6列运行）

追加列：`row_status`、`owner`、`evidence_ids`、`issue_ids`、`updated_at`、`run_notes`。含义同行级；原 `editor_status` / `oracle_status` / `oracle_evidence` / `player_evidence` / `notes` 是冻结盘点原文，**不改写**。环境卡的 `row_uid` 约定为 `ENV-<env_id>`（如 `ENV-SW64`），仅用于 issues 关联；主键仍是 `env_id`。

| 盘点 `oracle_status`（原版动态） | 张数 | 初始 `row_status` | 口径 |
|---|---:|---|---|
| `conclusive(有结论性原版动态读数)` | 18 | 已实现(Editor绿)·动态结论明确 | 已有结论性原版动态读数（仅指已采场景），仍非批验收 |
| `partial(部分结论；641未定)` | 1 | 已实现(Editor绿)·动态部分结论 | AM65：开局ca60双方+1 MaxEnergy有Trial C结论；641反噬未取得结论性读数（B01-I002） |
| `undetermined(读数未定)` | 1 | 已实现(Editor绿)·动态读数未定 | SW64 Everstorm：原版atk_ranged读回基础值，不记通过不记证伪（B01-I001） |
| `not_sampled(未采)` | 19 | 已实现(Editor绿)·动态未采 | 实现落点存在（Editor实现级），原版动态未采（B01-I008） |
| **合计** | **39** | — | 实现39/39落点（Editor B466 r5 81/0/0，实现级）；批验收通过0张 |

- 39张全部有实现落点只是实现级；**不等于39张动态通过**。初始 `evidence_ids` 统一指向 `EV-ED-B466-ENV-R5`；原版动态/Player原始记录见证据索引的oracle/injected条目及盘点列原文。
- 真Player盘点：自然局记录6张、注入记录14张、两者都有1张（AM65）、并集19张、无记录20张；多为中间DLL（3b7428f3/3caf22fe/2e426434/c0694266等）。最终DLL `c5709d84…` 只复跑默认自然局R468e_DEFAULT，未逐张复跑39张。这些是证据缺口，不是“已验收”。

### 4.3 卡级派生（只在摘要里算，不存储、不手改）

`progress_summary.md` §二由逐行/环境现状聚合：有行卡全行`已实现(Editor绿)` → `已实现(Editor绿)`；有至少有已实现且另有未开工 → `部分已实现`；全未开工 → `未开工(待批)`；含`GAP登记` → `GAP登记`；无行官方卡 → `免测`；无行自设计 → `自设计扩展(单列)`。这仍是**实现级派生**；整卡验收还需全部行、B15静态层、适用模板/环境与批验收证据（方案§6.2），当前无任何卡可记验收通过。

---

## 五、`issues.tsv`（问题/证据缺口台账）

表头综合方案§4.2与B00要求：`issue_id,batch_id,card_id,row_uid,ca,trigger,context,shape,symptom,discovered_by,severity,status,classification,owner,found_at,fixed_at,closed_at,original_truth_ref,replica_actual,diff_summary,evidence,fix_commit_or_diff_ref,evidence_after,notes`。

| 字段 | 说明 |
|---|---|
| `issue_id` | `B<批两位>-I<三位序号>`，全生命周期不变；脚本校验批前缀与 `batch_id` 一致 |
| `batch_id` | 归属批；行批用矩阵id（如 `B09_create_autoplay`），横切/独立用台账约定id：`B00_baseline_ledger`、`B01_env39`、`B15_static_passive`、`B16_full_reconcile` |
| `card_id` / `row_uid` | 精确定位；环境卡 `row_uid=ENV-<env_id>`；批次级证据缺口（无单卡/单行）两者留空并在 `shape` 写“批次级” |
| `ca` / `trigger` / `context` / `shape` | 机制标签；`context ∈ normal/active/alt/env`；`ca`/`trigger` 可多码用 `;` 分隔；shape写载荷/范围摘要 |
| `symptom` | 一句话现象（对应方案§4.2的 `title`） |
| `discovered_by` | `oracle / editor / player_natural / player_injected / static_review` |
| `severity` | `P0` 规则错值/漏结算/卡死；`P1` 边界/时序/数值偏差或阻塞结论的规则证据缺口；`P2` 观测/证据粒度/文档；`P3` 仅记录无规则影响。证据缺口定级是初始化整理判断，主对话可在分诊时调整 |
| `status` | `open → triaged → batch_fixing → fixed_pending_reverify → closed`，或 `archived_not_a_bug / deferred_need_user`；`open`/`triaged`等未关闭均计入未决 |
| `classification` | `replica_bug`（已确认复刻缺陷）/ `original_behavior_copy`（原版如此非bug）/ `fixture_or_expectation_error`（只改测试并留证据）/ `doc_stale` / `insufficient_evidence`（读数未定/证据缺口，不先定性为bug） |
| `owner` | 责任人；初始化一律 `unassigned`（未指派） |
| `found_at` / `fixed_at` / `closed_at` | 登记/修复/关闭日期 `YYYY-MM-DD`；未发生留空 |
| `original_truth_ref` / `replica_actual` / `diff_summary` | 原版第一权威期望出处、复刻实际读数、结构化差异 |
| `evidence` | 证据路径/行号/方案出处/evidence_id，供定位 |
| `fix_commit_or_diff_ref` / `evidence_after` | 修复引用与复验证据；`closed`必须有`closed_at`与非空`evidence_after`（脚本校验），`fixed_pending_reverify`须有`fixed_at` |
| `notes` | 影响面、口径限制、后续动作 |

**规则**：验收窗口只记录问题不改代码、不静默吞红；同一批问题在集中修复窗口一次处理；关闭必须“修复后证据+复跑通过”。`issue_id`永不复用/不改；状态变化只改该行相应列。`original_behavior_copy`也需证据并写进验收报告。

**B00 初始登记（均为方案已写明的事实，不是本轮新发现/新验收）**

| issue_id | 归属批 | 卡/范围 | 级别 | 状态 | 分类 | 摘要 |
|---|---|---|---|---|---|---|
| B09-I001 | B09_create_autoplay | GSC45 ab0/lg0 ca100 | P0 | triaged | replica_bug | 已确认缺口gap_confirmed：本行不结算；生成1张随机Sabotage token给敌方手牌缺失；整卡未闭环；旧审计假阳 |
| B01-I001 | B01_env39 | SW64 Everstorm | P1 | open | insufficient_evidence | 原版动态读数未定：atk_ranged读回基础值，floor1口径待证 |
| B01-I002 | B01_env39 | AM65 Manufactorum Overdrive | P1 | open | insufficient_evidence | 641 SpentAllMana反噬未取得结论性原版读数（Trial C未触发）；开局ca60有结论不覆盖641 |
| B01-I003 | B01_env39 | EC64 Empyric Rift | P1 | open | insufficient_evidence | 注入局挂附魔成功但整局未见第三张牌事件（B466事件0条）；Round4重试仍未遇到；效果仅Editor |
| B01-I004 | B01_env39 | GOF54 Spore Cloud | P1 | open | insufficient_evidence | R466注入局（中间DLL 2e426434）settled=true后退出码3221225477，待定位产品/夹具退出阶段 |
| B01-I005 | B01_env39 | TL57 Acid Rain | P1 | open | insufficient_evidence | 同批注入局同现象：settled=true后rc=3221225477待定位 |
| B01-I006 | B01_env39 | SW62 First Light | P1 | open | insufficient_evidence | 同批注入局同现象：settled=true后rc=3221225477待定位 |
| B01-I007 | B01_env39 | GOF50 Dust Storm | P2 | open | insufficient_evidence | 25%取消/重定向原版仅统计+日志代表，非逐拍；随机/forced覆盖不足 |
| B01-I008 | B01_env39 | 19张未采+最终DLL未逐张复跑 | P2 | open | insufficient_evidence | 原版动态19张未采；最终DLL c5709d84只默认自然局；实现级不等于动态通过（缺口汇总，不表示19张有bug） |
| B16-I001 | B16_full_reconcile | 整块同剧本逐拍对账 | P2 | open | insufficient_evidence | 尚未开展；旧全卡审计过期，B16需新全卡逐行审计替代 |

- 初始化共10条：`triaged=1`、`open=9`；`replica_bug=1`（只有GSC45已确认缺口），其余9条是证据缺口/读数未定。**不要把9条证据缺口读成9个功能bug。**
- 方案§2.9/§8.1的 🔶X18 `Ach_16` 本地战役点经济不可达属服务器/经济自设计、不在本战斗规则台账范围，未在此开issue（见方案D-01待用户拍板）；B15静态层等尚未盘点的项也不预开issue。

---

## 六、`evidence_index.tsv`（基线证据索引）

列：`evidence_id,batch_id,kind,level,path,locator,key_reading,sha256,md5,size_bytes,source_run,collector,collected_at,notes`。

- `evidence_id`：`EV-` 开头大写字母/数字/连字符，唯一。既有：基线 `EV-B00-*`、Editor断言 `EV-ED-*`、数据 `EV-DATA-*`、源码 `EV-SRC-*`、原版oracle `EV-ORACLE-*`、真Player `EV-PLY-*`、取证笔记 `EV-NOTE-*`、盘点种子 `EV-SEED-*`。新证据建议 `EV-<批>-<KIND>-<短名>`，由主对话分配。
- `batch_id`：证据归属；全局基线回归归 `B00_baseline_ledger`，环境卡相关归 `B01_env39`。
- `kind`：`editor / build / player_natural / player_injected / oracle / static / inventory / diff`（`diff`留给B16逐拍对账）。
- `level`：`L0a / L0b / L1 / L2 / L3 / BASE`（见§3.2）。
- `path`：相对 `d:/4` 的正斜杠路径；`locator` 行号/字段/范围；`key_reading` 关键读数原文或字段值。
- `sha256`（64位小写hex）、`md5`（32位hex）、`size_bytes`：**B00 初始化时逐文件实际读盘计算**，不是猜值/引用值；大日志整文件实算。
- `source_run`：对应运行/构建/快照标识；`collector`：产生或归档方（会话/子代理/工具）；`collected_at`：取证文件mtime日期 `YYYY-MM-DD`（数据/源码是源文件日期，日志/DLL是产物日期）；`notes`：口径与限制。

**初始49条分布**：editor 11 · build 2 · player_natural 2 · player_injected 6 · oracle 5 · static 15 · inventory 8（含 `EV-NOTE-GSC45` 归static）。其中关键基线已只读核对：

| 基线项 | 证据ID | 路径/定位 | 实测/登记读数 |
|---|---|---|---|
| 全量Editor聚合 | EV-B00-RULEENGINE-R3 | `_tmp_view/s466_runs/unitylogs/RuleEngineTest_s467_r3.log` 行2407761 | `RE === 结束：17349/17349 全过 ===`；size 213,586,455 B；sha256 `aee63c662fcdfe67…`；rc=0据方案§1.2/交接466（本轮未重跑Unity） |
| 最终Player DLL | EV-B00-PLAYER-DLL-FINAL | `_tmp_view/player/WarpforgePlayer_Data/Managed/Assembly-CSharp.dll` | md5 `c5709d84dadd58ed54a759fe256caa25`；8,651,264 B；sha256 `f374c5855a8e1d29…`；与方案§1.2一致 |
| PlayerBuild成功 | EV-B00-BUILD-S468E | `_tmp_view/s466_runs/unitylogs/PlayerBuild_s468e.log` 行25736 | `Build Finished, Result: Success.` |
| 最终DLL默认自然局 | EV-B00-PLAYER-R468E-TRACE / EV-B00-PLAYER-R468E-LOG | `rt_R468e_DEFAULT/battle_trace.jsonl` 行2166/3316；`logs/R468e_DEFAULT.log` 行37645 | turn=10 winner=1 settled=true settle_count=1 events_count=302；trace_end battles_seen=1 capped=false；日志Winner=1共10步；TEST-ENV/Exception/NullReference/SocketException计数0；rc=0据方案/交接；只是默认回归代表 |
| cards_engine.json v50 | EV-DATA-CARDS-ENGINE | `Unity/MyGame/Assets/RuleEngine/Resources/cards_engine.json` | version=50 count=1142 实长1142；md5 `469a6870c14fb3cbce5c7af7d8dd7298`；sha256 `2404f755fc6505d6…`；与方案§1.1一致 |
| cards_truth.json | EV-DATA-CARDS-TRUTH | `.../Resources/cards_truth.json` | count=1351 实长1351；sha256 `72f91c6f194d8662…`；SO静态快照非运行结果 |
| enchantment_templates.json | EV-DATA-ENCHANT-TEMPLATES | `.../Resources/enchantment_templates.json` | count=86 实长86；模板正文；39环境模板另见offensive_env_cards |
| choice_option_cards / offensive_env_cards | EV-DATA-CHOICE-OPTIONS / EV-DATA-OFFENSIVE-ENV | `.../Resources/` | count实长各57 / 各39 |
| 源码指纹 | EV-SRC-* | `StructuredAbilityPilot.cs`、`EffectText.cs`、`EffectResolver.cs`、`EnchantmentExecutor_B115.cs`、`EnchantmentExecutor_B466.cs`、`CardAbilityDispatch_B116.cs`、`CardDatabase.cs`、`RuleCore.cs` | B00现算全sha256+md5；其中方案§1.1列出的前16与方案逐一吻合；RuleCore.cs为B00自算前16 `1034d675f47f8149`（方案未列） |
| 环境卡Editor断言 | EV-ED-B466-ENV-R5 等 | `_tmp_view/s466_runs/unitylogs/` | B466 r5 `pass=81 fail=0 gap=0`；另登记B465 r6 39/0/0、R02 r6 41/0/0、B109_E6 r6 24/0、EnchantmentTemplateCheck r7 129/0；全部Editor实现级 |
| 结构化断言 | EV-ED-STRUCT-B462-B463、EV-ED-B466-SRE-R2 | `_tmp_view/s463_runs/unitylogs/StructuredBatch2.log`、`.../B466_StructuredRealEvents_r2.log` | B463 57/0、B462 82/0（含B463）；B466真实事件链165/0/0；只Editor |
| GSC45 ca50条件路 | EV-ED-B123-E1、EV-NOTE-GSC45 | `_tmp_view/s467_runs_B123.log` 行616684；`_tmp_view/s467_agents/gsc45_notes.md` | B123_E1 35/0只证ca50 handBuff；不证ca100 |
| 原版动态/oracle与中间Player注入 | EV-ORACLE-*、EV-PLY-R466-INJ-* | `_tmp_view/s464_oracle/`、`_tmp_view/s466_oracle/`、`_tmp_view/s465_runs/`、`_tmp_view/s466_runs/logs/R466_INJ_*.log` | 登记路径/哈希；读数口径来自方案§2.8/§2.9与盘点列；B00未重跑原版或重析原始回包 |
| 盘点种子 | EV-SEED-* | `_tmp_view/s469_plan/` 四TSV+stats/detail_stats/summary/build_inventory | 原件只读；大小/哈希已登记 |

**哈希漂移口径**：登记值是B00时点快照。`--verify-hashes` 复算时：

- 冻结证据（`_tmp_view/s466_runs/` 日志、`_tmp_view/s469_plan/` 种子等）不一致=**错误**（被意外改动/损坏）。
- 产品工作树 `Unity/MyGame/Assets/` 下的源码/数据以及 `_tmp_view/player/` 构建产物会被后续批次合法修改/重建；它们相对基线的差异报 **WARN「基线后工作树漂移」**，不抹掉旧指纹：旧证据仍只证明旧快照，新状态须由对应批另登记新证据。B00初始化期间确有并发施工在哈希登记后修改了4个源码文件（`StructuredAbilityPilot.cs`、`EffectResolver.cs`、`EnchantmentExecutor_B115.cs`、`RuleCore.cs`），所以带 `--verify-hashes` 会看到这些漂移WARN（数量随施工进展可能变化）；这不是B00改的，也不影响冻结证据/盘点表一致性。主对话在批收口时应把新构建/新断言作为新证据追加，不修改旧行指纹。

---

## 七、批次循环与门禁摘要（照方案§四/§七）

**用户口径**：先方案不盲改；每批先在代码层面照原版反编译/模板/truth解决缺口，不猜；代码完成后再验收/对拍；验收发现的问题先记录在案、不零敲碎打立刻改；一批问题集中后一口气解决，再验收；循环到确认战斗引擎彻底完成；不一次重写整个引擎；未经用户同意不新增自设计规则（服务器侧除外并标🔶）。

| 阶段 | 名称 | 要点/退出 |
|---|---|---|
| P0 | 开工冻结 | 确认该批行范围/依赖已关；冻结源码+数据指纹；写批施工单（行清单、允许改文件、断言入口、证据路径） |
| P1 | 代码实现 | 按原版实现handler/单owner切换；只改白名单文件；typecheck 0/0；新批断言初版；构建指纹；禁双跑/半路回落 |
| P2 | 批验收/对拍（冻结代码） | 停止改产品代码；按场景矩阵：原版静态/动态→Editor→最终Player自然局→注入补边界；新证据入 `evidence_index`；验收窗口只许修夹具取证缺陷并记录 |
| P3 | 问题清单与分诊 | 全部差异写 `issues.tsv`、去重定级归属；期望修正须引原版第一权威；发现先记录不零敲碎打 |
| P4 | 集中修（一口气） | 集中修复本批问题；共享影响面评估；原版bug照搬并记录；状态到 `fixed_pending_reverify`；跨批/新规则需求停下报用户 |
| P5 | 复验与关闭 | 复跑本批全部验收场景+G1–G6；脚本重算；零未解释差异且问题全closed/有据归档才可标“批验收通过（代理验收）” |

**每批必过门禁（任一红不得关闭）**

| 门禁 | 判据/入口 |
|---|---|
| G1 全量聚合 | `RuleEngineTest.Run` 全绿失败0、rc0；基线17349/17349，新增并入后通过数只增不减；归档日志 |
| G2 类型检查 | Roslyn typecheck 运行时错误0/编辑器错误0（`Unity/工具/typecheck.sh` 或现行等价入口） |
| G3 批断言+相关回归 | 新 `B47x_<Batch>_Assert.Run` pass>0 fail=0 gap=0；相关专项（B466/B465/R02/B109_E6/EnchantmentTemplateCheck/B123_E1/B467及B462/B463等按影响面）全绿 |
| G4 构建与指纹 | PlayerBuild Success；记录最终DLL md5/大小/时间/改动清单；Core纯度 |
| G5 最终Player默认回归 | 新DLL无注入自然局：rc=0、无异常、TEST-ENV 0、settled=true、trace_end capped=false |
| G6 批验收证据齐全 | 场景矩阵全执行；原版动态/静态权威齐全；自然局覆盖代表；注入仅补边界；issues全closed/有据；台账脚本校验通过 |

- 断言命名：每批新增自包含的 `RuleEngine/Editor/B47x_<Batch>_Assert.cs`（`B47x`的x随实际会话号），`public static void Run()`；必须包含正例、严格形状拒绝负例、单一owner灭自证、值/随机/边界、原版bug钉桩、相关回归（方案§5.3）。命中实际类名/方法名写进该行 `evidence_ids` 对应证据条目的 `notes`。
- 真Player：每批代码完成后重新PlayerBuild，旧DLL证据只归旧构建；自然发牌局为主证；测试注入（`WF_AUTODRIVE_TEST_ENV`/`TEST-*`/`ForTest`，默认关）只补边界并标TEST-ENV/注入卡，不算验收。rc非0即使settled也必须定位。
- 详细依赖顺序/退出条件见方案§3.4、§7.3、§9.4；本处只摘要。

---

## 八、谁维护、如何更新

**单一写手**：本目录中央台账（四表运行列、`issues.tsv`、`evidence_index.tsv`）只由**主对话或其指定的台账管理员**写。各批施工/验收子代理**只读**，在批交付里给“更新行集合/旧值→新值 + evidence_id/路径/读数 + 新issue字段”，由主对话落盘，避免并行写冲突与自证。`progress_summary.md`只由脚本生成，任何人都不要手改。

**一次状态推进的标准顺序**

1. **先入证据**：把新日志/断言/trace/DLL指纹归档到稳定路径，在 `evidence_index.tsv` 末尾追加新行（新 `evidence_id`，实际算填 sha256/md5/size/key_reading），不覆盖旧证据行。中间DLL/注入局要在 `kind`/`notes` 写明中间构建、注入，不得记成最终验收。
2. **更新行/环境运行列**：只改受影响行的 `row_status`、`current_owner`（如需）、`owner`、`evidence_ids`、`issue_ids`、`updated_at`、`run_notes`；不动前16/前12个盘点列。状态升级必须带 evidence_id。
3. **更新 issues**：新问题分配同批下一个 `Ixxx`；已有issue只按生命周期改状态/修复/关闭列；关闭写 `fixed_at`/`closed_at`/`fix_commit_or_diff_ref`/`evidence_after`。不要把 `replica_bug` 降级来保绿；原版行为照搬需原版证据并记 `original_behavior_copy`。
4. **跑校验+重算摘要**：
   - `python -I -X utf8 D:/4/Unity/资料/完全复刻/判据/战斗引擎分批台账/tools/check_ledger.py`
   - 初始基线核对（仅初始化时）：加 `--strict-initial`；更新状态后不要再用该开关。
   - 需要复算证据哈希时加 `--verify-hashes`（见§六漂移口径）。
   - 退出码必须0；修完错误再落账。脚本会重写 `progress_summary.md`，重复运行字节一致。
5. **门禁与报告**：按§七取全量/专项/typecheck/构建/Player日志；批收口出报告并回填账本/交接（项目规则）。G6要求本脚本校验通过。
6. **数据版本变更**：若 `cards_engine/cards_truth/模板` 再生成导致行数或指纹变化，先重跑盘点（方案配套脚本）得出新快照，由主对话决定升版台账文件名/schema/脚本常量并记录diff，不静默改旧基线数字。

**禁止事项**：不改 `_tmp_view/s469_plan/` 原件；不用 `sed -i`之类改TSV；不手工拼百分比；不把 `已实现(Editor绿)` 写成通过；不在验收窗口见红就改规则；不并行让多人写同一TSV；不借台账初始化动任何产品/账本正本/交接/报告/方案。

---

## 九、B00 初始化结果与尚未覆盖（边界）

**本次实际完成（只读盘点→落盘+实跑脚本）**

- 新建本目录；四份盘点表升格：两表逐字节复制、两表只追加运行列（既有盘点列与种子逐格一致）。
- 初始化 `ability_rows_v50.tsv` 运行状态：已实现(Editor绿) **47**（normal 15 + active 32；B06 2/B08 8/B09 5/B11 32）· 未开工(待批) **1766** · GAP登记 **1**；合计 **1814**。批验收通过0行。
- 初始化 `env_cards_39.tsv`：实现落点39/39（Editor实现级）；动态结论明确18 · 部分结论1 · 读数未定1 · 未采19；批验收通过0张。
- 建 `issues.tsv`（10条已知项）、`evidence_index.tsv`（49条，全量实际哈希）；`tools/check_ledger.py`；实跑生成 `progress_summary.md`。
- 校验输出见交接回报；默认运行 `PASS errors=0 warnings=0`；`--strict-initial` 通过；Markdown 表格已用 `Unity/工具/check_md_tables.py` 对 README 与 progress_summary 的每个连续表块自检。

**本次未做/留给主对话（不越界）**

- 方案§6.1建议的独立 `row_status.tsv`、`env_status.tsv`、`static_rule_status.tsv` / `static_rule_landing.tsv`、`template_status.tsv`（86附魔/57选项模板）、`batch_status.tsv`、`card_status.tsv`、单独 `summary.md` **尚未建立**；本初始化用四份升格表追加运行列作为台账骨架，进度摘要由只读脚本现算。是否拆独立表由主对话后续决定；在拆分前以本目录现状为准。
- B15被动/静态关键词/光环/费用层未盘点建表（85张无行“免测”只免truth效果行，不等于整卡免验）；B16整块同剧本逐拍对账未开展；模板/隐藏变体/选项卡模板最终落点未建账（方案§3.2/§7.3后续）。
- 未重跑任何Editor/Player/原版oracle/游戏；基线读数全部是既有产物只读核对，非新验收。未修改git。
- 所有 `owner` 未指派；issues级别/分类是初始化按方案事实整理，主对话分诊可依证据调整。
