# 会话485（2026-12-30）· 剩余优化建议落地：规则卡 v0.7.0 聚类/脚手架 + StructuredOwnerKit/OwnerAssertKit + A/B 实批 GOF79 + GOF Unstable(81) 18 行表驱动家族试点

> 用户口令「按照你的建议执行」→ 执行交接484 §三/§四 的三项未完成优化（①脚手架/公共层、③同形族表驱动、②ownerprobe A/B 收益兑现）与配套口径。真相源：本报告 → `_tmp_view/s485_cluster/REPORT.md`（聚类）→ `_tmp_view/s485_family/UNSTABLE_TRIAGE.md`（家族分诊）→ `Unity/工具/ownerprobe/README.md` / 施工手册 r11。
> 结论先行：**①工具落地；②A/B 实批跑通（Unity 首跑零红）但 tokens/耗时没有下降，降本目标未达成；③聚类完成并落地第一个家族表驱动 owner，18 行同形族一次收编。** 引擎进度 **386 → 405 / 1814 = 22.33%**（+19 行：GOF79 单卡 1 + Unstable81 家族 18）；均为 **Editor L1 实现级**，批验收 **0**、用户核销 **0**、原版动态对拍仍 0。

## 一、交付总览

| 项 | 结果（实测/产物） |
| --- | --- |
| 基线复核 | 开工前 `ownerprobe.sh all` → 14/14 GREEN rc=0（`_tmp_view/s485_ownerprobe_all.out`） |
| 规则卡工具 | `wf_rulecard.py` **v0.7.0**（112,235 B，md5 `c57ed71e1313055247dcf96c21f62b19`）：`pending --by canon` / `--by family` / `--uids`；新子命令 `scaffold`；`verify` PASS fails=0 |
| 公共层 | 新 `Core/StructuredOwnerKit.cs`（218 行，md5 `17c7e5c832cec9bea3b7f37019361638`）：`OwnerAuditKit` + `OwnerTruthRowSpec` + `OwnerTruthGate.CanonExact/RowExact`；新 `Editor/OwnerAssertKit.cs`（176 行，md5 `19f0355b950dbc9e0dad21ba6d7e7c4a`）：`OwnerAssertReporter` + `OwnerDriftMatrix` |
| A/B 实批（②） | GOF79 单卡 owner + 断言：子代理 525,789 tokens / 152 工具 / 967.4 s；ownerprobe 首跑 206/3 → 209/0/0；**Unity B485_Gof79_Assert 209/0/0 一次绿；全量 RuleEngineTest 17368/17368** |
| 同形族试点（③） | GOF Unstable(81) 18 行一个表驱动家族 owner：子代理 469,766 tokens / 119 工具 / 908.5 s；ownerprobe 268/3 → 271/0/0；**Unity B485_Unstable81_Assert 271/0/0 一次绿；全量 RuleEngineTest 17368/17368（final2）** |
| 台账 | `ability_rows_v50.tsv` 未开工行 1418→1399；已实现 386→**405**；官方卡全行绿 252→**260**、部分已实现 118→**127**、全未开工 664→**648**、免测 85；GAP 0。evidence_index 181→**190**（+9：GOF79 4 + Unstable 4 + TOOL-V070 1）。`check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=9（旧基线漂移预期）passed=29 |
| git | 未 commit/push（用户未说收尾）；改动在工作区，`.meta` 由 Unity batchmode 自动生成 |

## 二、优化①：规则卡 v0.7.0 + StructuredOwnerKit + OwnerAssertKit

### 2.1 `pending --by canon|family`（同时是③选靶工具）
- `canon` = 对每行 truth 切片算 `gt_canon.canon_ability` + `canon_logic`（全部字段，不是粗指纹）+ 台账 trigger 列区分入口：未开工 1418 行 → **1173 种**逐字形状；≥2 行 108 簇/353 行；≥3 行 46 簇/229 行；**≥5 行 10 簇/111 行**。
- `family` = 只把数值幅度字段（minDamage/maxDamage/minValue/maxValue/meleeAttackChange/rangeAttackChange/armourChange/healthChange/costChange/randomValueChange/manaAmount/furtherMultiplier/traitValue/maxTargets）归一 `#`，枚举/选择器/时限/开关保持 → 1130 种骨架，≥5 行 11 簇。
- 与独立脚本 `_tmp_view/s485_cluster/cluster_pending.py` 结果一致；`verify` 仍 PASS。详见 `_tmp_view/s485_cluster/REPORT.md` 与 `pending_canon_v070.txt` / `pending_family_v070.txt`。

### 2.2 `scaffold <卡> --owner <名> --out <目录>`
- 从 live truth 生成两份草稿：owner（`OwnerTruthRowSpec[]` 整卡 canon 快照 + `OwnerTruthGate.CanonExact` 闸 + `OwnerAuditKit` 计数器/ForTest/Reset + 运行期与执行体 TODO）与断言骨架（`OwnerAssertReporter`）。
- 冒烟：`scaffold AM60 --owner DemoSummon` → owner 草稿 103 行 + 断言骨架 17 行；临时编入 ownerprobe 构建 rc=0（已移除临时副本）。
- 等价校验：生成器 canon 串与四份既有手写 owner 源码内嵌快照逐字对照 **GSC45 2/2、GOF31 4/4、GOF97 4/4、ASH73 4/4 = 14/14 命中**。
- 实际使用：GOF79 子代理以 scaffold 草稿起步；**只省约 60–80 行机械件**；运行期投影闸、truth 显式语义复核、入口/三态接线、执行体与全部断言仍手写；草稿函数形参 `(ctx,owner,card,chosen)` 与关键词派发 `(ctx,carrier,keyword,chosen,out fired)` 不一致需改形。Unstable81 家族未跑 scaffold（单卡单文件草稿不适配 18 卡一表），用 `gt_canon.py` 外部生成整卡快照表。

### 2.3 `StructuredOwnerKit` / `OwnerAssertKit`（公共夹具）
- **OwnerAuditKit**：命名计数器 `Inc/Get/CountersText/Reset`、`Drift(reason)` 每次拒绝 +1 且同类原因只告警一次、`DriftRejects/DistinctDriftReasons`。两新 owner 都实际使用；Unstable81 用 8 个计数器（executions/declined/emptyPool/targetPickRolls/damageRolls/damageEvents/totalDealt/…）。
- **OwnerTruthGate**：`CanonExact(cardId, OwnerTruthRowSpec[], out reason)` 整卡严格（多/少/任一 ability/logic canon 漂移都拒；已补 null-logic 守卫）；`RowExact` 子集单行。GOF79/Unstable81 均用 `CanonExact` 整卡闸。
- **OwnerAssertReporter** + **OwnerDriftMatrix.Run**：反射遍历 live truth abilities 树全部数值/字符串叶子逐个内存突变 → 调 owner 探针 → 期望不再认领 → 原值还原。实测 GOF79 634 叶子、Unstable81 对 GOF66/GOF95/GOF3 分别 634/1593/1268 叶子，**全部拒绝 bad=0**。边界：只覆盖 truth `abilities` 普通树，不覆盖 active/alt、数组元素、运行期投影（Unstable 子代理另手写运行期反射矩阵约100行）；`[SerializeField]`私有/只读字段不在反射范围。
- 两新断言都登记进 `ownerprobe.csproj` 与 `Program.cs Baselines`（Unity 对齐终值 209/0/0、271/0/0）；主对话最终复跑 `ownerprobe.sh all` → **16/16 GREEN rc=0，两条 baseline MATCH**（`_tmp_view/s485_ab/main_ownerprobe_all.out`）。

## 三、优化②：A/B 实批验证（GOF79 单卡，兼作①首个消费者）

- **目标与语义**：`GOF79|normal|0|0` Beast Snagga Boy（单行卡，B03）。trigger0 ThisCardPlayed 的 Rally 通道；ability 级 boardCriteria：拥有者自己的回合 ∧ 己方非残骸随从 keyword35 Beast（不含督军）计数≥1 → ca40 buffSelf 自身永久 +1 近战（buffType1 addStats，vo0 固定，extrinsic=false/doNotStack0/时限全0 → 同刻合并累加、跨回合永久、可叠、RNG 0 次）。原版实读锚点见子代理报告（建议 A121–A127，未并入 atlas）。
- **实现**：新 `Core/StructuredAbility_Gof79.cs` 499 行、`Editor/B485_Gof79_Assert.cs` 724 行；热挂接仅 `RuleCore.cs:12882`/`:12981` 两条 OR 链尾追加 `StructuredGof79HandlesKeyword(...)` + `StructuredAbilityPilot.cs:307-309` 在 Rally97 前问并 return；命中旧正文不跑，漂移/非白名单原样回落。旧路基础正例本已近似正确（有 Beast 4/1/3、无 Beast 3/1/3），本批是 truth 驱动收编，**不是修复旧路已观测故障**。
- **实跑**：ownerprobe 正式断言首跑 206/3/0（3 红全为夹具期望常量/督军初值假设，产品零改动修夹具）→ run2 209/0/0 rc=0；`--diag` lenient/mismatch/nullMaterialized/notes/unity_random_calls 全 0。产品有 1 轮返工：草稿冒烟暴露 JsonUtility 物化缺席 `activeAbility/alternativeAbility` 成非 null 全零对象误杀形状闸 → 改全零/空视同缺席。主对话 Unity `B485_Gof79_Assert.Run` **一次 209/0/0**；全量 `RuleEngineTest.Run` **17368/17368**（`_tmp_view/s485_ab/main_unity/`）。
- **A/B 数字（实测 harness 回传）**：

| 指标 | 481–483 基线（单卡新 owner 2–3 行） | 485 GOF79（1 行） | 判定 |
| --- | --- | --- | --- |
| tokens | 458,176–525,495（461–525k） | **525,789** | 落在基线上沿（比最高多 294），**未降**（目标 −15~30% 未达成） |
| 墙钟 | 807.7–880 s | **967.4 s** | 更慢（目标未达成） |
| 工具调用 | 149–153 | **152** | 持平 |
| owner/断言行数 | owner 466–611 + 断言 551–823 | owner 499 + 断言 724 = 1223 | 与 Rally97（516+708）几乎相同；手写量 −50~65% 未达成 |
| 返工 | 首跑 4/6 路红；主对话 Unity 曾裁红 | 产品 1 轮（冒烟期）+夹具 1 轮；**Unity 主对话一次绿** | Unity 阶段零红；返工前移但未消失 |

- **结论**：ownerprobe 兑现了「把产品形状闸误杀挡在交回前」的价值（首跑红不再烧主对话 Unity 轮次，两批 Unity 都一次绿）；但脚手架当前只自动化了少量机械件，没有触及最大成本（运行期反射闸、原版实读后的显式语义/执行体/夹具/大量断言），**本批没有省 tokens/时间**。①要靠扩展生成范围（运行期投影闸/家族表/共享执行体/断言生成）才可能达到目标，不能按已达成记账。

## 四、优化③：同形族聚类结论 + GOF Unstable(81) 18 行家族试点

- **聚类**（`_tmp_view/s485_cluster/REPORT.md`）：10 个 ≥5 行逐字簇中，6 个是「多行卡/多 ability 卡里的一行或同卡多行」（AM42 等战术直伤、UM34、TL30 同卡8行、SAU57 同卡5行、BL51 等抽2、AM49 等摧毁——所在卡都另有兄弟行）；真正多卡整卡同形 ≥3 张的只有 **Unstable 关键词族**（5 张单行卡 + 13 张多行卡的同 keyword 行）与 BL37 三卡 buffType16 族。单行卡 pending 255 张仅 243 种形状、≥3 张族同样只有这两族。→ ③的长期路线必须做「可组合原子」或「关键词家族整行认领」，不能简单按 per-row canon 把多行卡塞进一个表。
- **首试点 = GOF Unstable(81)**：18 行 trigger81 ability 原始 truth 排序后逐字相同；5 张单行卡 GOF66/58/25/10/63 + 13 张多行卡（GOF95/90/96/92/3/24/22/56/17/70/61/26/69）；GOF3/70/61 的 AI=1，其余 15 张 AI=0；GOF69 truth 名无连字符/运行期名有连字符需双名列。兄弟行 12 条仍 pending、不归本 owner、不被执行。
- **语义（原版实读，分诊 A121–A126 + 执行复核）**：死者自身 OnMinionDeath 先 0x50 后 0x51 Unstable（再观察者90）；ctx40 IsInPlayOrDying 含 state5；ta10 收双方督军+部队+残骸（IsInPlay），cond220 ex1 只排除将死；N>1 先 `GetRandomInt(0,N)` 裁 1 个、出队后 type5 每目标 `GetRandomInt(1,4)` 掷 1..3；ca10 只读 damageCriteria；**truth buff `{buffType3,trait40}` 是 ca10 不读的休眠残值（trait40=Fast，不是 Unstable 1010），只入形状闸⛔不施放**。**订正分诊 A125**：本族 priority 缺键不是 0/Player，`cards_truth.json.defaults.exceptions.priority` 与 `CardAbility.ctor` 证明默认 **1=Instant**；旧 `EnqueueAbility(Instant)` 正确，不是偏差（atlas 未改，留主对话审）。
- **实现**：新 `Core/StructuredAbility_Unstable81.cs` 568 行（md5 `5891b1a4c75d0b31023c571b8c6b9e57`，18 项家族表白名单 + 整卡 33 行 truth 快照 + `OwnerTruthGate.CanonExact` + 显式 truth/runtime 闸 + `OwnerAuditKit` + 逐字等价旧 Blast 执行体）；`Editor/B485_Unstable81_Assert.cs` 935 行（md5 `8789721aac4631e39c87d73e3526fd74`）；热挂接仅 `RuleCore.cs:13764` `UnstableBlastDeferred` 守卫后一行 `if (TryExecuteStructuredUnstable81(ctx, u)) return;`。入队闸/Emit/ActionPriority/守卫/旧 Blast 全未动；非白名单/漂移旧路原样。日志保留真实「不稳定：」「随机自爆」字样与先后顺序（D5 依赖）。
- **实跑**：ownerprobe 首版正式断言 268/3/0（3 红全为夹具：GOF92 Shield 吞首次致死需真死才入队；GOF3 兄弟 Backlash 漂移旧路实测打全体 rngDelta3，证明旧路未被本 owner 动）→ run3 **271/0/0 rc=0**；`--diag` 全 0。主对话 Unity `B485_Unstable81_Assert.Run` **一次 271/0/0**；全量 `RuleEngineTest.Run` final2 **17368/17368**（含 D5、旧 Unstable 合成卡回退、EffectChainGuard）。关键断言读数：18 张真卡逐张认领各 1 次；五类目标皆可；20 自然种子 good=20 totalDealt43；N=3 先选靶后掷伤 rngDelta2、N=1 仅掷伤1次、N=0 零随机仍认领 declined；满场18格 N17；连锁 A 炸死预伤 B → 各一次共 dealt 1+3 RNG4；EffectChain=8 抑制/7 执行后回7；truth 全叶子拒绝、运行期反射 94 字段例全拒且旧路接手；非白名单合成 FixtureBomb 旧路恰一次。
- **家族试点的成本读数（单样本，口径不同须谨慎）**：469,766 tokens / 119 工具 / 908.5 s / 产出 568+935=1503 行 → **覆盖 18 行**；即 ~26.1k tokens/行、~83.5 代码行/行 vs GOF79 单卡 525.8k tokens/行、1223 行/行。相对单卡路径每行 tokens 约低一个数量级（~20×）、行数约低 ~14.6×。⚠️ 不可直接外推：该族 18 行逐字同形、机制单一且旧路本已近似覆盖；收益是「18 行可归属 + 家族基建验证 + 每行边际成本大降」，不是修了 18 个行为缺口，也不是全盘降本证明。
- **已知偏差（继承旧模型，非本 owner 新增；本批原则只收编未擅改）**：候选序 Board 槽序 q0..1/s0..8 未动态证与原版 unitsInPlay 列表同序；旧/新同步掷骰与同步 Hurt vs 原版入队/出队时点（单次自爆 RNG 次数次序终态实测同）；`Hurt` 仍旧签名 `"Unstable"` 未传 actingCard=死者/killer/kind，击杀归属（Slay/成就）未对齐；EnoughPendingDamageToDie 沿用既有等价判据。是否单独立项对齐由用户/后续裁定。

## 五、未完成 / 风险 / 下一步

1. **优化①降本目标未达成**：scaffold v0.1 只省 60–80 行；要达到 −50~65% 手写量/−15~30% tokens，下一步应把运行期投影闸生成（从 `wf_rulecard runtime` 投影直出期望常量）、家族表模板（一表多卡/整卡快照）、断言夹具/DRIFT 运行期矩阵模板化；GOF79 的 JsonUtility 全零中性 helper 可直接进 scaffold；断言目前仍 724–935 行。
2. **优化③仅完成首个家族试点**：Unstable81 是「同机制表驱动」可行性的实证；BL37 三卡族、AM42/BL73/ASH45 伤害+晕组合、hero active 直伤 20/14 行等尚未施工；长尾 1000+ 单行形状仍需可组合原子+通用表驱动，不是本会话完成项。分诊建议的 atlas 新锚点（A121–A127 等）与 A125/A092 措辞订正未写入正本。
3. **验收口径不变**：本轮 +19 行全部只是 Editor L1 实现级（Unity Editor 断言 + 全量宿主回归 17368 绿）；未跑 PlayerBuild/自然局/真机/原版动态对拍；批验收 0、用户核销 0、B00-I001 等 issues 未动。ownerprobe 只是内环快测，不是验收。
4. **文档**：`ownerprobe/README.md`（两新断言对齐行 + §4.1 公共夹具）、施工手册 r11、规则档案 README v0.7.0、`check_ledger.py` 摘要口径（最新全量回归=会话485最终树 EV-485-RULEENGINE-FULL）均已更新；`progress_summary.md` md5 `527a6c56be4951667d3931503bd7498f`、`evidence_index.tsv` md5 `09e9eec9ba10ea116540bf98330896d7`、`ability_rows_v50.tsv` md5 `2dab0f5496c0c81a1d7214c0e834a763`。
5. **git**：未收尾；工作区含 11 个已修改跟踪文件 + 新 owner/断言/Kit 及其 `.meta`（由 Unity 导入生成）。下次 PC 打包 `LONG-01` 必重打 Player DLL（本会话未构建 Player，旧 DLL 未更新）。
