# ownerprobe — RuleEngine owner 行为断言 net8 快测场（会话484）

> **是什么**：给战斗引擎执行子代理「交回主对话审合之前自己跑绿」的离屏行为断言宿主。
> 用本机 `dotnet 8` 把**产品同一份** `RuleEngine/Core/*.cs` + `Data/*.cs` + `Editor/B*_Assert.cs` 原样只读编进一个 net8 控制台程序，反射调 `Run()`，真读 `Resources/*.json`，按 Unity `JsonUtility` 的实证语义灌 DTO，收集 `Debug.Log/LogError` 并判红绿。
> **不是什么**：⛔ 不是正式验收。Unity Editor L1 / Player 仍是权威；本工具只把「首跑红 / 夹具错 / 形状闸误杀」这类返工从「等主对话开 Unity（17–50 s、单实例）」压到秒级。正式台账只认 Unity 实跑。

## 1. 怎么运行（Windows Git Bash）

```bash
# 在仓库根 d:/4 下（或任意目录用绝对/相对路径调脚本；脚本自己定位，不依赖 CWD 找工程）
bash Unity/工具/ownerprobe/ownerprobe.sh B483_Ash73_Assert        # 增量构建+跑一张；_Assert 可省（会话489起默认 brief 摘要；旧详细日志用 --full）
bash Unity/工具/ownerprobe/ownerprobe.sh B482_Rally97 B482_Gsc45  # 多张：每张独立进程顺序跑，汇总退出码
bash Unity/工具/ownerprobe/ownerprobe.sh all                      # 跑本构建里编进来的全部断言（多目标默认并行，会话487；17张实测约20.5 s，-j 16可到15.2 s）
bash Unity/工具/ownerprobe/ownerprobe.sh -j 1 all                 # 强制旧顺序行为（17张约65.0 s）；-j N / --jobs N / OWNERPROBE_JOBS 可调并发（默认 min(8,CPU)）
bash Unity/工具/ownerprobe/ownerprobe.sh --brief all              # 显式 brief（会话489起已是默认；只回 SUMMARY/baseline/GREEN|RED/FAIL|GAP）
bash Unity/工具/ownerprobe/ownerprobe.sh --full all               # 会话489：恢复旧详细输出（产品日志全量；实测 stdout+stderr 214,351 B）
bash Unity/工具/ownerprobe/ownerprobe.sh --list                   # 列出已编进来的断言 + 登记的 Unity 基线

bash Unity/工具/ownerprobe/ownerprobe.sh -q B483_Ash73            # 简洁：压掉产品普通 Log，只留 Tag/FAIL/汇总/宿主行
bash Unity/工具/ownerprobe/ownerprobe.sh -v B483_Ash73            # 详细：打出全部 PASS 行（含 detail）与全部产品错误
bash Unity/工具/ownerprobe/ownerprobe.sh --diag B483_Ash73        # 附 JsonUtility 兼容层诊断（物化数/宽松数值/类型不符/Random 调用数/真读到的资源）
bash Unity/工具/ownerprobe/ownerprobe.sh --resources <目录> -q X   # 用另一份 Resources 根（篡改副本对照用；只认该根）
bash Unity/工具/ownerprobe/ownerprobe.sh --rebuild --build-only   # 清本工具 bin/obj 后重建（量首次构建）
bash Unity/工具/ownerprobe/ownerprobe.sh --extra _tmp_view/xxx/My_Assert.cs My_Assert   # 临时带 1 个未入 csproj 的断言文件（scratch 红测用）
```

`ownerprobe.sh` 的脚本级选项：`--no-build`（只用现有 dll）· `--build-only` · `--rebuild` · `--extra <文件>`（一次 1 个）· `--resources <目录>`。其余选项原样转给宿主（`-v --verbose` `-q --quiet` `--diag` `--no-baseline` `--expect pass=N,fail=N,gap=N` `--list` `--help`）。
⚠️ 只编进来的断言可跑；新断言必须先入 csproj（见 §5）。子代理标准命令（建议写进简报）：

```bash
bash Unity/工具/ownerprobe/ownerprobe.sh -q <你的断言类名>
# 红时：bash Unity/工具/ownerprobe/ownerprobe.sh -v <你的断言类名> > /tmp/op.out 2> /tmp/op.err  # rc 非 0 时看 FAIL 行
```

### 退出码约定（宿主 Program.cs；脚本原样透传、不吃 `$?`）

| rc | 含义 |
|---|---|
| 0 | 全绿：汇总 `fail=0 gap=0`，无 FAIL/GAP 行，且**命中已登记的 Unity 基线**（未登记断言只按 fail=0&&gap=0 判绿并标 `baseline=none`） |
| 1 | 断言 FAIL/GAP；或汇总与逐行不一致；或与基线/`--expect` 不符（基线不符即使 fail=0 也红，防断言被悄悄改数） |
| 2 | `dotnet build` 失败（脚本立即停，⛔ 不拿旧 dll 冒充读数）· 宿主异常/断言抛异常 · 找不到断言类 · 没有可识别的汇总行 |
| 64 | 用法错（没有目标、未知选项、`--extra` 多文件等） |

宿主输出行：`[ownerprobe] RUN …` → 断言/产品日志 → `[ownerprobe] METRICS run_wall_ms=… peak_working_set_mb=… managed_heap_mb=…` → `[ownerprobe] DIAG …`（仅 `--diag`）→ `[ownerprobe] SUMMARY <类> pass=.. fail=.. gap=..` → `[ownerprobe] baseline … = MATCH unity(..)` → `[ownerprobe] GREEN|RED … rc=… reason=…`。
汇总行识别：`TOTAL pass=N fail=N gap=N`（含 `(expectedDrift=…)` 尾注）或 `PASS=N FAIL=N GAP=N [TOTAL=N]`，取日志最后一条匹配；`gap` 缺省按 0。脚本批量跑完另打 `[ownerprobe.sh] BATCH done: green=… red=… err=… total=… rc=…`。

## 2. 已验证列表（与 Unity 终值对齐）

「对齐」= 同一份未改动的 `Editor/*_Assert.cs` 在 ownerprobe 与 Unity Editor batchmode 的 PASS/FAIL/GAP 计数一致；★ = 另外逐行比对过两份日志。

| 断言类 | Unity 终值（pass/fail/gap） | ownerprobe 实跑 | 对齐级别 | Unity 依据 |
|---|---|---|---|---|
| **B485_Gof79_Assert**（会话485） | 209 / 0 / 0 | 209 / 0 / 0 | Unity 权威一次 209/0/0 与 ownerprobe run2 终值一致；首跑 Unity 无红 | `_tmp_view/s485_ab/main_unity/B485_Gof79_Assert_run1.log` |
| **B485_Unstable81_Assert**（会话485 家族18行） | 271 / 0 / 0 | 271 / 0 / 0 | Unity 权威一次 271/0/0 与 ownerprobe run3 终值一致；首跑 Unity 无红 | `_tmp_view/s485_ab/main_unity/B485_Unstable81_Assert_run1.log` |
| **B486_Pray655_Assert**（会话486 家族23行·挂载阶段窄口径） | 300 / 0 / 0 | 300 / 0 / 0 | Unity 权威一次 300/0/0 与 ownerprobe run2 终值一致；首跑 Unity 无红 | `_tmp_view/s486_pray/main_unity/B486_Pray655_Assert_run1.log` |
| **B492_AtomEngine_Assert**（会话492 通用原子引擎 v1·FixedDamage 形状驱动 7 行） | 125 / 0 / 0 | 125 / 0 / 0 | Unity 权威一次 125/0/0 与 ownerprobe 终值一致（`--brief all` green=18 total=18 rc=0）；首跑即绿 | `_tmp_view/s492_atoms/unity/B492_AtomEngine_Assert_run1.log` |
| **B493_AtomCompose_Assert**（会话493 原子引擎 v2·首个多原子组合 FixedDamage→Stun·ASH45/AM42 战术） | 43 / 0 / 0 | 43 / 0 / 0 | Unity 权威一次 43/0/0 与 ownerprobe 终值一致（`--brief all` green=19 total=19 rc=0）；首跑仅断言日志文案一红、修断言后绿 | `_tmp_view/s493_atoms/unity/B493_AtomCompose_Assert_run1.log` |
| **B494_AtomAddStats_Assert**（会话494 原子引擎 v3·第三原子 AddStats + 组合形状2 AddStats→Stun·AM25/EC25/GSC9 单原子 + GSC28） | 87 / 0 / 0 | 87 / 0 / 0 | Unity 权威一次 87/0/0 与 ownerprobe 终值一致（`--brief all` green=20 total=20 rc=0）；首跑仅断言找错一行日志、修断言后绿 | `_tmp_view/s494_atoms/unity/B494_AtomAddStats_Assert_run1.log` |
| **B495_AtomBuffOthers_Assert**（会话495 原子引擎 v4·AddStats→ca30 buffOthers 友方增益·TL44/GOF98/AM74 三卡六行） | 191 / 0 / 0 | 191 / 0 / 0 | Unity 权威一次 191/0/0 与 ownerprobe run3 终值一致并登记 Program.cs Baselines；`--brief all` green=21 total=21 rc=0 | `_tmp_view/s495_atoms/unity/B495_AtomBuffOthers_Assert_run1.log` |
| **B496_AtomEc7Bl73_Assert**（会话495续 原子引擎 v5·EC7 关键词路 ca30 ta10 友方含自己 + BL73 战术 [FixedDamage→Stun ta90 敌方非残骸部队]·两卡三行） | 253 / 0 / 0 | 253 / 0 / 0 | Unity 权威一次 253/0/0 与 ownerprobe run2 终值一致并登记 Program.cs Baselines；`--brief all` green=22 total=22 rc=0 | `_tmp_view/s495_atoms/unity/B496_AtomEc7Bl73_Assert_run1.log` |
| **B497_AtomBuffOnly_Assert**（会话495第四段 原子引擎 v6·新原子 AddTrait + 纯增益战术 AddStats/AddTrait 永久组合·AM45/UM33/SOR40/TAU73/AM50/GOF72 六卡十二行） | 464 / 0 / 0 | 464 / 0 / 0 | Unity 权威一次 464/0/0 与 ownerprobe run2 终值一致并登记 Program.cs Baselines；`--brief all` green=23 total=23 rc=0 | `_tmp_view/s495_atoms/unity/B497_AtomBuffOnly_Assert_run1.log` |
| **B498_AtomBuffOnlyTimed_Assert**（会话495第五段 原子引擎 v7·纯增益战术限时/混合到期 AddStats/AddTrait T2·DA50/TAU43/e01e8e93…/GOF101/TAU74/SAU44 六卡十二行） | 731 / 0 / 0 | 731 / 0 / 0 | Unity 权威一次 731/0/0 与 ownerprobe run3 终值一致并登记 Program.cs Baselines；`--brief all` green=24 total=24 rc=0 | `_tmp_view/s495_atoms/unity/B498_AtomBuffOnlyTimed_Assert_run1.log` |
| **B499_AtomUnitAddTrait_Assert**（会话496 原子引擎 v8·部队关键词路 AddTrait：SOR27 Rage tr130 永久 flank+blast2 2 行、GSC69 Ambush tr670 untilEndOfTurn flank+blast2+concussive 3 行，共 +5 行） | 625 / 0 / 0 | 625 / 0 / 0 | Unity 权威一次 625/0/0（run2，全部写手收工后）与 ownerprobe 终值一致并登记 Program.cs Baselines；`--brief all` green=26 total=26 rc=0 | `_tmp_view/s496_atoms/unity/B499_AtomUnitAddTrait_Assert_run2.log` |
| **B500_AtomTruthPick_Assert**（会话496 GOF72 选靶修复·truth 选靶规格投影 own/troop/1 接入 CanPlayTactic/PlayTargetPool/PlayTacticCore/SimpleAI；原子闸/计数/旧卡零改） | 62 / 0 / 0 | 62 / 0 / 0 | Unity 权威一次 62/0/0 与 ownerprobe 终值一致并登记 Program.cs Baselines；`--brief all` green=26 total=26 rc=0 | `_tmp_view/s496_atoms/unity/B500_AtomTruthPick_Assert_run1.log` |
| **B501_ConcussiveAlias_Assert**（会话496续 trait930 别名统一·消费端判定口 HasConcussiveTrait 读 concussive+concussion 两键，移除 v8 镜像桥；规范键真能致晕的端到端回归） | 119 / 0 / 0 | 119 / 0 / 0 | Unity 权威一次 119/0/0 与 ownerprobe 终值一致并登记 Program.cs Baselines；全量 RuleEngineTest 17368/17368 | `_tmp_view/s496_atoms/unity/B501_ConcussiveAlias_Assert_run1.log` |
| **B502_AtomTacticDamageRows_Assert**（会话496续 原子引擎 v9·新原子表 lane `tactic_body_damage_rows` 纯固定伤害多行战术：SOR43／DA47／TAU55／SW54 四卡八行，含 ta110 相邻敌人自解、traitsFilter/excludeTrait 分支、双方全体/致死跳过边界） | 1233 / 0 / 0 | 1233 / 0 / 0 | Unity 权威一次 1233/0/0 与 ownerprobe 终值一致并登记 Program.cs Baselines；全量 RuleEngineTest 17368/17368 | `_tmp_view/s496_atoms/unity/B502_AtomTacticDamageRows_Assert_run1.log` |
| **B503_AtomPositiveStats_Assert**（会话497 原子引擎 v10·首个 L2 能力族参数化试点 lane `tactic_body_positive_stats`：普通打出战术 ca30 buffOthers 正向属性增益，melee/range/health/armour 任意正组合×永久/EOT/PTS×ta30/ta10 已审目标；闭合 11 卡 14 行，其中可见常规 GOF33/GOF45 2 卡，其余 9 张为 engine 内有真实 CardDef 的隐藏卡） | 2231 / 0 / 0 | 2231 / 0 / 0 | Unity 权威一次 2231/0/0 与 ownerprobe 终值一致并登记 Program.cs Baselines；全量 RuleEngineTest 17368/17368；旧 B473SCB1 182／B475COST 76／B475SCB2 110 绿 | `_tmp_view/s497_agents/atom_v10/unity_B503_AtomPositiveStats_Assert_run1.log` |
| **B504_TargetContracts_Assert**（会话498 目标合同 P0·只读投影 `TryGetCardPickGate`/`TryGetActiveAbilityPickGate`/`EvaluatePickGate`/`ResolveUnitTargets`/`ClassifyCaScope`/`ResolveCaCardPool`；手牌门实测 249/257、主动 110/113、GOF72 黄金回归、纯查询零 RNG 零写、产品调用点 0；不含 row 落账） | 253 / 0 / 0 | 253 / 0 / 0 | Unity 权威一次 [B504CONTRACT] PASS=253 FAIL=0 GAP=0 TOTAL=253 与 ownerprobe 终值一致并登记 Program.cs Baselines；`_tmp_view/s498_agents/contracts_p0/main_check/unity_B504_run1.log` | `_tmp_view/s498_agents/contracts_p0/main_check/unity_B504_run1.log` |
| **B505_AtomFixedDamage_Assert**（会话498 原子引擎 v11·`damage_fixed` 定值普通伤害能力族 lane `tactic_body_fixed_damage`：普通战术 tr0 ca10 固定 type0 vo0 1–4 行，ta30/ta10 仅敌 H/M/R/ta110 相邻；休眠 buff/summon 残键入 canon 不施放；整卡闭合 4 卡 6 行＝可见 TL42/SAU38 2 卡 2 行＋隐藏 eb17/9238 2 卡 4 行；未收 UM37/SOR8/GSC72/ASH21/EC29/SW33） | 3156 / 0 / 0 | 3156 / 0 / 0 | Unity 权威一次 [B505ATOMFD] PASS=3156 FAIL=0 GAP=0 TOTAL=3156 与 ownerprobe 终值一致并登记 Program.cs Baselines；`_tmp_view/s498_agents/atom_v11/main_check/unity_B505_run1.log` | `_tmp_view/s498_agents/atom_v11/main_check/unity_B505_run1.log` |
| **B506_AtomKeywordUnitPositiveStats_Assert**（会话498 W2 原子引擎 v12·关键词触发部队 AddStats+ 参数化 lane `keyword_unit_positive_stats`：已绑定触发 Regiment301/Ambush670，ta20 self 或 ta10 friendly 含 hero/minions/includeSelf，bt1 正向固定增量，永久/EOT；整卡闭合 3 卡 3 行全可见 AM14/AM37/GSC32；`playersAffected=10` 休眠入闸；旧 B492/B494 负向名单中已归 v12 的 id 换为同触发仍未认领邻形） | 1699 / 0 / 0 | 1699 / 0 / 0 | Unity 权威一次 [B506ATOMKWPS] PASS=1699 FAIL=0 GAP=0 TOTAL=1699 与 ownerprobe 终值一致并登记 Program.cs Baselines；`_tmp_view/s498_agents/atom_v12/main_check/unity_B506_run1.log` | `_tmp_view/s498_agents/atom_v12/main_check/unity_B506_run1.log` |
| **B507_TargetResolver_Assert**（会话498 W2 目标合同 P1·只读库 `ResolveUnitTargets` 扩到 ta20/30/220/120/240/10/90/110，统一 `TargetCriteriaEval.Matches` 筛选、`MobEvent300Rules.AdjacentUnits` ta110 原序、maxTargets 无放回随机裁剪 CommitRandom 分离、method 0/4 随机与 1/6/7 确定性排序；仍零生产调用、零行为变化；B504 253 同值） | 125 / 0 / 0 | 125 / 0 / 0 | Unity 权威一次 [B507RESOLVER] PASS=125 FAIL=0 GAP=0 TOTAL=125 与 ownerprobe 终值一致并登记 Program.cs Baselines；`_tmp_view/s498_agents/contracts_p1/main_check/unity_B507_run1.log` | `_tmp_view/s498_agents/contracts_p1/main_check/unity_B507_run1.log` |
| **B508_AtomSingleAddTrait_Assert**（会话499 原子引擎 v13·`body_single_addtrait` 普通战术正文/Rally 关键词单步 AddTrait 参数化 lane：6 卡 9 行＝可见 SAU47／GOF64／TAU12／TL27 五 行＋隐藏 Flickerjump 三行／Path of the Warrior 一行；复用 `TbApplyTrait`，`TbTraitKeyOfNumber` 补 `390→flying` 一行；休眠 damage/summon/属性残值只入闸不施放；0 RNG） | 2505 / 0 / 0 | 2505 / 0 / 0 | Unity 权威一次 [B508ATOMSAT] PASS=2505 FAIL=0 GAP=0 TOTAL=2505 与 ownerprobe 终值一致并登记 Program.cs Baselines；旧负向名单零撞车 | `_tmp_view/s499_agents/main_check/unity_B508_run1.log` |
| **B509_AtomEcUnits_Assert**（会话499 W3 原子引擎 v14·`keyword_unit_ec_actions` 关键词部队多步参数化 lane：EC18 Glittering Myriad Infractor（Stimulation710 被己方战术点定触发：row0 永久 +1 近战/+1 远程 → row1 `HealUnit` 自疗 1＝**首个 Heal 原子**，row1 残留 buff 只入闸不施放）＋ EC24 Slaanesh's Spawn（Cruelty720 行动方带词载体打伤未致死敌方时触发：row0 永久 +1 近战 → row1 `TbApplyTrait` 永久 flank460，休眠 melee+1 只入闸/投影不施加）；绑定表末尾追加 710/720 共 6 条（前四不变），`RuleCore.FireTriggerOnSide` 非 Artifice 前置筛放宽为 `HasFx \|\| StructuredAtomHandlesKeyword`；0 RNG／0 新存储；B492/B508 的旧绑定计数期望 4→6 经主对话授权最小适配） | 153 / 0 / 0 | 153 / 0 / 0 | Unity 权威 [B509ATOMEC] PASS=153 FAIL=0 GAP=0 TOTAL=153 与 ownerprobe 一致并登记 Program.cs Baselines；`_tmp_view/s499_agents/main_check/unity_B509_run1.log` | `_tmp_view/s499_agents/main_check/unity_B509_run1.log` |
| **B510_AtomHealFixed_Assert**（会话500 原子引擎 v15·`heal_fixed` 原语参数化 lane：普通战术正文 trigger0 与部队 Rally(trigger0) 的 ca20 doHeal · vo0 且 min==max>0 · ta30 点定 chosen；`GOF18` Painboy Sniklaw 可见部队 Rally 固定治 3（同行休眠 summon 只入闸不召唤；Talent 行仍归 TalentGrant）＋ 隐藏 EC 战术 `6e6d14006d8e9514b83a6c99e572081c` Quail 固定治 2（ctx50；Synapse chosen 让回旧复读路）；唯一治疗口 `RuleCore.HealUnit`，0 RNG／0 新存储；新增独立诊断 `StructuredAtomHealFixedCallsForTest/ActualForTest`，不污染 v14 EC 计数；绑定表仍 6 条／rally 仍未登记；修「v15 拒后落 v13 重复编译致 Drift=2」＝事实快筛 `AtomHealFixedIsRallyCard`＋v15 rally 分支先于 v13） | 215 / 0 / 0 | 215 / 0 / 0 | Unity 权威 [B510ATOMHEAL] PASS=215 FAIL=0 GAP=0 TOTAL=215 与 ownerprobe 一致并登记 Program.cs Baselines；旧 35 张全绿无旧断言适配 | `_tmp_view/s500_agents/main_check/unity_B510_run1.log` |
| **B511_AtomEc21_Assert**（会话500 原子引擎 v16·`keyword_unit_ec_multi_ability` 多 ability 关键词部队参数化 lane：EC21 Malgarash the Adamant（可见 EC 单位费5）整卡两 ability 按 requested keyword 选支——ab0 trigger715 Ecstasy ctx40 ca20 自疗2 ta20 self → `RuleCore.HealUnit(carrier,2,false)`（伤者本人越线即发，与哪方回合无关）；ab1 trigger710 Stimulation ctx0 ca40 永久 Ranged+1（`ScbApplyAddStats`），truth ab1 的 heal{2,2} 为 ca40 不读休眠残键只入闸/投影；714/715/720/710/715 发射与绑定表仍 6 条；新独立诊断 `StructuredAtomEcMultiHealCallsForTest/ActualForTest`，不读写 v14/v15 Heal 计数；漂移整卡拒认只 Drift=1） | 270 / 0 / 0 | 270 / 0 / 0 | Unity 权威 [B511ATOMEC21] PASS=270 FAIL=0 GAP=0 TOTAL=270 与 ownerprobe 一致并登记 Program.cs Baselines；旧 36 张全绿无旧断言适配 | `_tmp_view/s500_agents/main_check/unity_B511_run1.log` |
| **B512_AtomSummonFixed_Assert**（会话500 原子引擎 v17·`keyword_unit_summon_fixed` 首波固定单模板召唤参数化 lane：GOF61 Rukkatrukk Squigbuggy（ab0 Strike580→[GOF3]，兄弟 Unstable81 仍旧 owner）／SAU28 Ghost Ark（ab0 Artifice560→[SAU5]，ab1 Talent 仍 TalentGrant）／SAU34 Monolith（ab1 Artifice560→[SAU5]，ab0 Talent 仍 TalentGrant）／UM17 Primaris Impulsor（唯一 Codex145→[UM6]）；复用 B115 `RunSummonUnitRowOfEnchantment→GetCardsToSummon→MapSummonIds→DeployFree(DeploySource.Summon, req=self贴邻)`；独立事实快筛前缀分支在 `StructuredAtomHandlesKeyword`/`TryExecuteStructuredAtomKeyword` 最前，**旧 `_atomTriggerBindings` 仍 6 条、strike/artifice/codex 仍 -1**；整卡 canon 含兄弟 ability＋运行期投影封闭认领；0 RNG／0 新存储；真手牌真战术/真攻击 POS 四路各召出 SAU5/GOF3/UM6 新实例；满场 declined1、占位回退沿用既有 DeployFree） | 324 / 0 / 0 | 324 / 0 / 0 | Unity 权威 [B512ATOMSUMMON] PASS=324 FAIL=0 GAP=0 TOTAL=324 与 ownerprobe 一致并登记 Program.cs Baselines；旧 37 张全绿零适配 | `_tmp_view/s500_agents/main_check/unity_B512_run1.log` |
| **B513_AtomCostReduce_Assert**（会话501 原子引擎 v18·`cost_change_reduce` 增减费原子首个 lane：普通战术正文 trigger0→单行 ca50 buffHand、handBuff.cardEffect bt2 costChange−1 固定、untilEndOfTurn=1、limitedUses=0；GOF37 Da Green Horde（playersAffected=Both→仅己方手有效；ta50 friendly minions kw0→己方手牌全部部队卡 −1 夹0）＋TL41 Overwhelming Swarm（Self；keywordFilter=5→仅己方手牌 Infantry 部队 −1）；复用既有 CostMods/HandEffectRecords/CostOf/ExpireCostMods/ApplyHandBuffs，按份记录、后进手补挂、连打线性叠加、回合末到期、打出折后牌只清该份且不限次；休眠 buffEffect/logic.criteria/fm 只入闸投影；0 RNG；旧 B07 白名单未改仍拥有其五行 | 520 / 0 / 0 | 520 / 0 / 0 | Unity 权威 [B513ATOMCOST] PASS=520 FAIL=0 GAP=0 TOTAL=520 与 ownerprobe 一致并登记 Program.cs Baselines；旧 38 张全绿零适配 | `_tmp_view/s501_main_check/unity_B513_AtomCostReduce_Assert_final_s501.log` |
| **B514_AtomControl_Assert**（会话501 原子引擎 v19·`control_atoms` family lane `control_stun_targeted`：普通卡 Rally targeted=1 ca130 Stun ta30 点定→唯一原语 `CtlStunOne`；GSC21 Clamavus（ab1 Rally，ab0 Talent 仍 TalentGrant）＋SAU17 Psychomancer（truth 休眠 buff bt3/trait100 只入闸投影）；lane 内复现原版卡级点选资格 RawCardScript.IsValidTarget（A177–A179：敌方督军/非残骸部队可点，残骸/己方/异侧 ward/stealth 不可点；logic 36 格/条件行对 ta30 休眠）；已晕重施加返回真不叠层、unstunnable 拒、invulnerable/shield 照晕、受害者自己回合末到期；独立 5 计数 Runs/Calls/Applied/Declined/Drift 不动旧 `_atomKit`；0 RNG；Destroy/Recall 仅分诊未实现 | 466 / 0 / 0 | 466 / 0 / 0 | Unity 权威 [B514ATOMCTL] PASS=466 FAIL=0 GAP=0 TOTAL=466 与 ownerprobe 一致并登记 Program.cs Baselines；旧 38 张全绿零适配 | `_tmp_view/s501_main_check/unity_B514_AtomControl_Assert_final_s501.log` |
| **B515_AtomV4Resolver_Assert**（会话501 P1 TargetResolver 首个生产消费者：Atom v4 `AtomBuffOthersResolveTargets` 手写 ta30/ta90/ta110 解算改为 `RuleCore.ResolveUnitTargets` 薄适配（TC 未改 md5 983347dc…）；TL44／GOF98／AM74 六行行为/计数/日志同旧、B495 191 仍绿；主对话裁定接受契约对 ta110 已死 chosen 的收紧：直调 AM74 死锚点 fired0/exec1/steps2/buffed0/declined1/邻居零变化/RNG不动，自然出牌对已死格旧新皆 ErrNoTargetAvailable(18)；敏感性反事实：同断言编到未改基线 177 过 6 红全为 deadAnchor | 183 / 0 / 0 | 183 / 0 / 0 | Unity 权威 [B515ATOMV4R] PASS=183 FAIL=0 GAP=0 TOTAL=183 与 ownerprobe 一致并登记 Program.cs Baselines；旧 38 张全绿零适配 | `_tmp_view/s501_main_check/unity_B515_AtomV4Resolver_Assert_final_s501.log` |
| **B516_AtomCodex145_Assert**（会话502 原子引擎 v20·独立 lane `codex145_unit_atoms`：trigger145 Codex 未开工整卡/正常行 6 卡 9 行＝UM3 Firstborn（ca40 永久 melee+1/ranged+1，休眠 damage1 不施放）／UM96 Chapter Champion（ca40 永久 melee+2，只认领 normal trigger145，active 行仍归 B11）／UM29 Captain Sicarius ab1（ca20  healed 5 满血溢疗0＋ca40 限时 untilPlayerTurnStart vanguard980，休眠 summon 不召）／UM26 Epistolary Librarian（ca0 己方抽1 via RuleCore.Draw＋ca30 己方督军 shield80，休眠伤害/数值不施放）／UM68 Primaris Techmarine（row0 ca30 己方 Vehicle 部队 Armour+1 永久 via ScbApplyAddStats；row1 ca20 同表 Vehicle 部队固定治2 via HealUnit，休眠装甲残键不二次施加）／UM87 Roboute Guilliman（英雄作督军 ca20 固定治1，只认领 normal trigger145）；复用 CheckCodex→FireTriggerAt(codex) 既有入口；整卡 canon＋truth 逐格＋ResolveUnitTargets 运行期投影；休眠残键只入闸投影；0 RNG／0 新存储；独立诊断 `StructuredAtomCodex145*ForTest`；旧 v15–v19/旧 Codex145 UM82/绑定表未动 | 390 / 0 / 0 | 390 / 0 / 0 | Unity 权威 [B516ATOMCODEX] PASS=390 FAIL=0 GAP=0 TOTAL=390 与 ownerprobe 一致并登记 Program.cs Baselines；旧 42 张全绿零适配 | `_tmp_view/s502_main_check/unity_B516_AtomCodex145_Assert_final_s502.log` |
| **B517_AtomHealBuffTactics_Assert**（会话503 原子引擎 v21·lane `tactic_body_heal_and_buff`／owner `atom_heal_buff_tactics`：兄弟配对整卡 4 卡 8 行＝可见常规 3 卡 6 行：SOR41 Conviction of Faith（先 ca20 HealUnit 固定治2 ta10 友方督军+非残骸部队，再 ca30 限时 untilPlayerTurnStart Armour+2 TsbApplyAddStats）、SAU54 Conquering Tyrant（先 ca20 固定治5 ta120 再 ca30 永久 melee+2 ScbApplyAddStats；lg1 休眠 heal4 不施放）、GOF42 Da Irongob（先行序 ca30 限时 untilPlayerTurnStart trait930 concussive TbApplyTrait ta120，再 ca20 固定治5 ta120；休眠 bt1 armour+5 不加甲）＋隐藏真 CardDef 1 卡 2 行：Nexus of Devotion `7831725387c8…`（先 ca20 固定治1 ta10，再 ca30 untilEndOfTurn melee+1/ranged+1 Tsb）；原版实读战术正文 actingCard=刚打出的战术牌（A185）⇒ ta120=施放方督军（A184，ActingCard=施放方督军经 ResolveUnitTargets 取同一对象）；ta10 同契约；唯一原语 HealUnit/ScbApplyAddStats/TsbApplyAddStats/TbApplyTrait；独立 10 计数 `StructuredAtomHealBuffRuns/Steps/Hits/Declined/Drift/Heals/HealActual/StatHits/TraitHits`；0 RNG/0 新存储；旧 v6/v7/v15 不抢 | 1678 / 0 / 0 | 1678 / 0 / 0 | Unity 权威 [B517ATOMHBT] PASS=1678 FAIL=0 GAP=0 TOTAL=1678 与 ownerprobe 一致并登记 Program.cs Baselines；旧 43 张同值零适配 | `_tmp_view/s503_main_check/unity_B517_AtomHealBuffTactics_Assert_final_s503.log` |
| **B519_AtomEc19_Assert**（会话503 原子引擎 v22·`keyword_unit_ec19_noise_marine`：EC19 Threnodic Noise Marine 整卡两行——trigger715 Ecstasy 伤者本人向下越线即发、与回合/Active 无关；ca40 buffSelf→`TbApplyTrait` 给自身永久 trait220 bloodthirst（每次越线累加层数，L2 1→2 同记录 TraitValue2），ca20 doHeal ta20 self→`RuleCore.HealUnit` 固定治1（满血声明1实际0）；lg1 同行休眠 buff bt3/trait220 只入闸投影不二次施放；truth 漂移静默 false/运行期投影漂移只记一次 Drift 整卡回落旧路；独立诊断 `StructuredAtomEc19Runs/Steps/TraitApplied/HealCalls/HealActual/Declined/DriftRejectsForTest`；0 RNG/0 新存储；旧 v14/v16 等 EC 卡不抢。授权旧负向断言最小适配：B494 ids、B496 负向邻形、B506 uncollected 的 EC19 原位换未收编真 Ecstasy 邻卡 EC9，条数不变 87/253/1699） | 500 / 0 / 0 | 500 / 0 / 0 | Unity 权威 [B519ATOMEC19] PASS=500 FAIL=0 GAP=0 TOTAL=500 与 ownerprobe 一致并登记 Program.cs Baselines；旧断言适配三张同值 | `_tmp_view/s503_main_check/unity_B519_AtomEc19_Assert_final_s503.log` |
| **B518_AtomV6V7Resolver_Assert**（会话502 P1 TargetResolver 第 2/3 个生产消费者：Atom v6 `AtomBuffOnlyResolveTargets` 与 v7 `AtomTimedBuffOnlyResolveTargets` 手写 ta30/ta10/ta90 目标解算整段换为 `RuleCore.ResolveUnitTargets` 薄适配（仅换两函数 +58 行；TC/W3 未改；调用点/计数/日志未动）。v6 AM45/UM33/SOR40/TAU73/AM50/GOF72 与 v7 DA50/TAU43/e01e8e93…/GOF101/TAU74/SAU44 所有 canon 形状经契约解算：ta30 直档、ta10 同池同序（原 Wave3 与契约 Matches 同参、maxTargets=0 零裁剪零 RNG）、ta90 含/排除同 Matches 与 gap 文案；旧 B497 464/B498 731 等零适配；非 canon 合成输入差异仅限反射判别探针并钉新行为 | 410 / 0 / 0 | 410 / 0 / 0 | Unity 权威 [B518ATOMV67R] PASS=410 FAIL=0 GAP=0 TOTAL=410 与 ownerprobe 一致并登记 Program.cs Baselines；旧 41 张全绿零适配 | `_tmp_view/s502_main_check/unity_B518_run1.log` |
| **B482_Rally97_Assert** ★ | 101 / 0 / 0（expectedDrift=68） | 101 / 0 / 0（expectedDrift=68） | 102 条 Tag 行逐字同序 + 产品诊断 34,552 行多重集完全一致 | `_tmp_view/s483_runs/B482_Rally97_Assert_final.log` |
| **B483_Ash73_Assert** ★ | 67 / 0 / 0 | 67 / 0 / 0 | 69 条 Tag 行逐字同序 + 产品诊断 34,452 行多重集完全一致 | `_tmp_view/s483_runs/B483_Ash73_Assert_run3.log` |
| **B482_Gsc45_Assert** ★ | 94 / 0 / 0 | 94 / 0 / 0 | 97 条 Tag 行逐字同序 + 产品诊断 34,421 行多重集完全一致 | `_tmp_view/s483_runs/B482_Gsc45_Assert_final.log` |
| B481_FollowUp410_Assert ★ | 154 / 0 / 0 | 154 / 0 / 0 | 158 条 Tag 行逐字同序 | `_tmp_view/s483_runs/B481_FollowUp410_Assert_final.log` |
| B480_Mob97_Assert ★ | 107 / 0 / 0（expectedDrift=46） | 107 / 0 / 0（46） | 108 条 Tag 行逐字同序 | `_tmp_view/s483_runs/B480_Mob97_Assert_final.log` |
| B480_SelfDestruct52_Assert ★ | 89 / 0 / 0 | 89 / 0 / 0 | 90 条 Tag 行逐字同序 | `_tmp_view/s480_pilot2_final_logs/B480_SelfDestruct52_Assert_final.log` |
| B480_Codex145_Assert ★ | 49 / 0 / 0 | 49 / 0 / 0 | 50 条 Tag 行逐字同序 | `_tmp_view/s480_pilot2_final_logs/B480_Codex145_Assert_final.log` |
| B479_TriggerEffects_Assert ★ | 73 / 0 / 0 | 73 / 0 / 0 | 74 条 Tag 行逐字同序 | `_tmp_view/s480_pilot2_final_logs/B479_TriggerEffects_Assert_final.log` |
| B479_Mob300_Assert ★ | 81 / 0 / 0（expectedDrift=36） | 81 / 0 / 0（36） | 82 条 Tag 行逐字同序 | `_tmp_view/s480_pilot2_final_logs/B479_Mob300_Assert_final.log` |
| B476_TraitBuff_Assert | 221 / 0 / 0 | 221 / 0 / 0 | 汇总数一致（未逐行 diff） | `报告/会话476_…_1230.md` |
| B477_GatedTrait_Assert | 132 / 0 / 0 | 132 / 0 / 0 | 汇总数一致（未逐行 diff） | `报告/会话477_…_1230.md` |
| B477_Control_Assert | 82 / 0 / 0 | 82 / 0 / 0 | 汇总数一致（未逐行 diff） | `报告/会话477_…_1230.md` |
| B477_TraitAura_Assert | 90 / 0 / 0 | 90 / 0 / 0 | 汇总数一致（未逐行 diff） | `报告/会话477_…_1230.md` |
| B478_AdjacentUnits_Assert | 67 / 0（该断言汇总无 gap 字段） | 67 / 0（gap=0） | 汇总数一致（未逐行 diff） | `_tmp_view/s478_main/logs/B478_AdjacentUnits_Assert_r3.log` |

★ 的「Tag 行逐字同序」= ownerprobe `-v` 输出中该断言 Tag 开头全部行（每条 PASS+detail、INFO DRIFT、TOTAL）与 Unity 日志 `strip()` 后**逐字符相等且顺序相同**；前三张另把非 Tag 的产品 `Debug.Log/LogWarning/LogError` 行做多重集对比：本工具发出的每一行都在 Unity 日志里、Unity 的产品行也一条不缺（Unity 自身 `[UnityMemory] [Physics::Module] [Package Manager] [Licensing]` 等引擎启动噪声不计）。
`--diag` 实测（三张必对齐断言）：`lenientNumbers=0 mismatches=0 nullMaterialized=0 notes=0 unity_random_calls=0`；Resources 真读到 `cards_engine(5,860,200 字符) cards_truth(1,415,327 字符) talent_cards(8,703) offensive_env_cards(37,343)`，Rally97 另读 `related_cards(16,649)`（在 `CardPresentation/Resources/`）。`cards_truth` 长度与 Unity 日志 `host.truth.rawText.loaded | len=1415327` 一致。

### 能抓红（不是摆设；正本产品/断言/Resources 一字未改）

| 对照实验（全部只在 `_tmp_view/s484_ownerprobe/` 副本上动） | 结果 |
|---|---|
| 篡改 `Resources` 副本 `cards_truth.json`：ASH73 `abilities[0].logic[0].damage` 5→6；跑**真** `B483_Ash73_Assert` | `PASS=44 FAIL=23 GAP=0 TOTAL=67`，`rc=1`；FAIL 行如 `DATA.canon.live.ASH73.all5`、`POS1.ownerClaimedWholeCard…`。**44/23 正是会话483 ASH73 首跑红的数字** |
| 同一篡改副本：GOF97 `abilities[1].logic[0].chosenAbility` 130→110；跑**真** `B482_Rally97_Assert` | `pass=82 fail=19 gap=1`，`rc=1`（同时验证 GAP 计数与 rc） |
| 同一篡改副本：跑无关的 `B482_Gsc45_Assert` | 仍 `94/0/0 rc=0` ⇒ 红是数据驱动的、不是见篡改就红 |
| scratch 复制 Ash73 断言改类名 `S484_BrokenAsh73_Assert`，仅把 `host.pool.loaded` 门槛 1142→999999，`--extra` 编译运行 | `PASS=66 FAIL=1 GAP=0`，`rc=1`，FAIL 行点名 `host.pool.loaded`（detail 为 `pool=1142`） |
| scratch 断言 `Run()` 直接 `throw InvalidOperationException` | 宿主捕到 `TargetInvocationException` 内层，打印 `[ownerprobe] EXCEPTION …`，`rc=2` |
| `--expect pass=66…` 对实际 67/0/0；构建期错误 | 前者 `rc=1 reason=expect-mismatch`；编译失败脚本 `rc=2` 并只回显 error 行、不运行旧 dll |

正本 `cards_truth.json` md5 `2e1f9bb6…`，副本 md5 `07d420b3…`（仅副本被改）。`--extra` 临时编译后再不带 `--extra` 构建，`--list` 恢复 14 张，无残留。

## 3. 性能读数（本机 dotnet 8.0.425；Windows bash `date +%s%N` wall；最终版实测）

| 项目 | 读数 |
|---|---|
| 首次/清空重建（14 张断言全编，`--rebuild --build-only`） | **2.65 s**（`dotnet build` 自报已用 2.0 s；dll ≈2.5 MB） |
| 无改动增量构建（`--build-only`） | 1.16 s（再测 1.17 s） |
| 改源后增量重编（touch 工具源迫使整程序集重编） | 2.40–2.59 s（比 ruleprobe 记录的 1.5 s 多，因为现在多编 14 张断言的 Host+100KB 级源码与较大桩；仍远低于 Unity 17–50 s） |
| 端到端一条命令（增量构建 + 运行，`-q`） | Rally97 **6.77 s** · Ash73 **4.49 s** · Gsc45 **3.63 s**（含 ~1.1 s 一般增量构建；`--no-build` 纯跑见下） |

`--no-build -q` 各跑 3 次（`_tmp_view/s484_ownerprobe/perf_runs_final.tsv`）：

| 断言 | 进程 wall（含 dotnet 启动，3 次） | 宿主内 `run_wall_ms` | 峰值工作集（Working Set） | 托管堆末值 | rc |
|---|---|---|---|---|---|
| B482_Rally97_Assert（101 条含 68 漂移，反复重读 truth） | 5.82 / 6.08 / 5.86 s | 5545 / 5788 / 5622 ms | 180.5–182.1 MB | 92.7 MB | 0 |
| B483_Ash73_Assert（67 条含 8 漂移） | 3.51 / 3.86 / 3.68 s | 3267 / 3654 / 3399 ms | 158.8–162.8 MB | 112.9 MB | 0 |
| B482_Gsc45_Assert（94 条） | 2.69 / 2.68 / 2.70 s | 2408 / 2442 / 2445 ms | 131.6–132.3 MB | 94.5 MB | 0 |

性价比：一次 Unity 17–50 s 的时间 ≈ 本工具 3–12 次「改代码 → 重编 → 跑 Rally97/Ash73/Gsc45」，且不受 Unity 单实例锁排队影响。（Rally97 的内存/时间大头 = 68 个漂移用例每个都 `InstallFromJson(原 truth)` 重新解析 1.4 MB/1351 卡并物化 ≈ 320 万对象，与 Unity 跑同一断言做的事同构。）

### 3.1 会话487可靠优化：多目标并行执行（`ownerprobe.sh -j N`）

- **动机**：子代理/主对话每次交回收尾都跑 `all`；17 张断言本来就是各自独立 dotnet 进程（独立静态状态），顺序跑浪费多核。
- **实现**：`ownerprobe.sh` 解析 `-j N` / `--jobs N` / 环境 `OWNERPROBE_JOBS`；多目标默认并发 `min(8, nproc)`，`-j 1` 保留旧顺序行为；单目标路径不变。每批（chunk）最多 N 个后台进程，逐个输出重定向到临时目录并按原顺序整块重放 stdout/stderr，rc 汇总逻辑与旧版一致，最后清理临时目录。
- **实测（本机16逻辑核，最终树17张断言）**：顺序 `--jobs 1 all` **64,960 ms**；默认并发 **20,467 ms（3.17×）**；`--jobs 16 --no-build all` **15,172 ms（4.28×）**。全部 rc=0、green=17 red=0 err=0 total=17。
- **等价证据**：顺序与默认并行的 stdout 归一化掉 `run_wall_ms/peak_working_set_mb/managed_heap_mb` 后逐字相同；stderr（153,431 B 产品诊断）逐字节相同。`--jobs 2` 两目标都 `--expect` 不符 → rc=1 red=2；`--jobs 2` 一真一不存在 → rc=2 green=1 err=1；单目标 `--no-build -q B486_Pray655_Assert` rc=0 约4.7 s。证据 `_tmp_view/s487_ownerprobe_{seq,par}.out/.err`、`_tmp_view/s487_ownerprobe_j16.out`、`_tmp_view/s487_expect.out`、`_tmp_view/s487_bad.out`。
- **边界**：只降低全量/多目标墙钟，不减少 LLM tokens；并发内存约为单进程峰值×N（本机默认8实测正常；低内存机可用 `OWNERPROBE_JOBS=2/1`）。输出顺序保持与顺序模式一致（按目标整块），但同一目标内部计时/内存数值会随运行波动。

### 3.2 会话488可靠优化：`--brief` 低噪声输出（降模型上下文体积）

- **动机**：即使 `-q` 或重定向，`ownerprobe all` 的 stdout+stderr 实测仍有 **214,351 B**（stdout 60,920 B 含产品 Log/Warning 与逐条诊断，stderr 153,431 B）；这些噪声若进入子代理工具结果会白耗上下文。
- **实现**：脚本自身选项 `--brief`（不传宿主、不改宿主/断言/判定）。统一走已捕获的临时 out/err 文件重放时只输出：宿主 `SUMMARY`/`baseline`/`GREEN`/`RED`/`EXCEPTION` 行、断言 `[TAG] FAIL …`/`[TAG] GAP …` 行（stderr 仅宿主 EXCEPTION/RED），其余产品普通日志全部不进输出。可与 `-j N`/`OWNERPROBE_JOBS` 并用；`rc` 仍取原始进程退出码。
- **实测（17张绿）**：`ownerprobe.sh --no-build --brief all` → rc=0 green=17 red=0 err=0 total=17；stdout **4,647 B / 52 行**、stderr **0 B**；对比同树默认全量 stdout 60,920 B + stderr 153,431 B = **214,351 B → 4,647 B（−97.8%，约46×更小）**；墙钟 20.2 s 与默认并行一致。日志 `_tmp_view/s488_brief_all.out/.err`。
- **红/诊断不丢**：scratch `S488_BriefProbe_Assert`（1 PASS+1 FAIL+GAP+一条噪声Log）跑 `--brief --extra` → rc=1；输出只有 SUMMARY/baseline/RED 与 `[S488BRIEF] FAIL fail.line.kept | expected=1 actual=2`、`[S488BRIEF] GAP gap.line.kept | pending`，PASS 行与噪声 Log 被压掉，stderr 0 B。`--brief --expect` 不符 → rc=1、RED reason=expect-mismatch 保留。证据 `_tmp_view/s488_brief_red.out/.err`、`_tmp_view/s488_expect_brief.out`。
- **边界**：只减少工具输出的字节/上下文噪声，不改变任何断言逻辑或判定，不宣称直接等于实测 LLM tokens 降幅；需要完整诊断时去掉 `--brief` 用 `-q/-v/--diag`。建议子代理交回前标准命令：`bash Unity/工具/ownerprobe/ownerprobe.sh --brief <AssertClass>`，全量验收用 `--brief all`。

### 3.3 会话489：优化默认生效（自动 brief + 自动内存感知并发）

- **默认 brief**：不传任何显式模式/宿主诊断选项时（如 `ownerprobe.sh B48x`、`ownerprobe.sh all`、仅 `--no-build/-j/--extra`），自动启用 brief 摘要输出，避免忘记加 `--brief` 时白耗上下文。`--full`/`--no-brief` 恢复旧详细日志；显式 `-q/-v/--diag/--resources/--brief` 等保持各自原有输出语义（`-q` 仍为原宿主简洁模式，不自动叠加 brief）。
- **默认并发调优**：多目标默认并发从 `min(8,nproc)` 提为 `min(16,nproc,MemFree/(512MB))`（读 `/proc/meminfo` 的 MemFree 估算内存上限；不可读则只用CPU上限），低内存机自动降并发；`-j N`/`--jobs N`/`OWNERPROBE_JOBS` 仍可覆盖，`-j 1` 强制顺序。
- **实测（最终树17张，本机16逻辑核/MemFree约20GB）**：默认 `ownerprobe.sh all`（含增量构建）**16,776 ms**，rc0 green17 red0 err0 total17；stdout **4,647 B/52行**、stderr **0 B**。对比会话486旧默认顺序约65.0 s、stdout60,920+stderr153,431=214,351 B：**墙钟约3.9×更快，输出−97.8%**。默认单张 `--no-build B486_Pray655_Assert` rc0，stdout **269 B**/stderr0（旧默认约17 KB）；`--full all` 仍输出 60,920+153,431 B；显式 `-q B486...` 仍17,001 B；默认红例 scratch（1 PASS+1 FAIL+1 GAP+噪声Log）rc=1 只留 SUMMARY/baseline/RED/FAIL/GAP，stderr0；`--list` 正常。
- 证据：`_tmp_view/s489_default_all.out/.err`、`s489_default_single.out/.err`、`s489_full_all.out/.err`、`s489_red_default.out/.err`；回退备份 `_tmp_view/s488_ownerprobe.sh.before_defaults`。
- 边界：只改变工具默认输出体积与并发；不改宿主/断言/产品/判定/rc。`--expect` 未列入显式保持原样的选项（仍默认 brief；要全量加 `--full`）。

## 4. 文件清单（全部在 `Unity/工具/ownerprobe/`，独立于 `Unity/工具/ruleprobe/`，旧工具零改动）

| 文件 | 作用 |
|---|---|
| `ownerprobe.csproj` | net8 控制台；`EnableDefaultCompileItems=false`；显式列宿主 3 文件 + 14 张 Editor 断言 + 产品 Data（与 ruleprobe 产品集合一致，另补 5 个 Data 半页）；`Core/*.cs` 通配（新 owner 自动进）。产物在本目录 `bin/ obj/`（`.gitignore` 已忽略） |
| `ownerprobe.sh` | 入口：UTF-8、增量构建且构建失败即停、rc 透传、多目标各自独立进程、`all`/`--list`/`--extra` |
| `Program.cs` | 宿主：CLI、反射定位断言、Invoke `Run()`、汇总解析、基线表与 `--expect`、退出码、耗时/内存读数、UTF-8 输出 |
| `UnityStub.cs` | `UnityEngine` 最小桩：`Debug`（真输出+分级采集）、`Random`（近似，带调用计数）、`TextAsset`、`Resources`（多根真读盘+缓存+加载清单）、`JsonUtility`（转发兼容层）、`[SerializeField]` 等特性形桩 |
| `UnityJsonShim.cs` | **Unity JsonUtility 兼容反序列化层**（本工具最大技术风险点，见 §6） |
| `README.md` | 本文件 |

编译的产品文件（只读 Include）：`Data/CardDatabase.cs`、`CardAbilitiesTruth.cs`、`CardDatabasePartial_{B110E5,B97W5,B98H7,B116W32,HiddenVariants}.cs`、`TalentCardMap.cs`、`SimpleAI*.cs`、`AiScoring.cs`、`AiTargets.cs`、`AiScoringData.cs`、`AiActionPartial_B110R3.cs`、`EnvB466TruthRaw.cs`；补充的数据装载半页：`OffensiveCardMap.cs`、`RelatedCardMap.cs`、`ForcedAttackRefundMap.cs`、`TutorialDatabase.cs`；`Core/*.cs` 全部。

## 4.1 会话485 新增公共夹具（优化建议①）

- `../../MyGame/Assets/RuleEngine/Editor/OwnerAssertKit.cs` 已加入本 csproj 宿主壳组：
  - `OwnerAssertReporter`：`Ok(cond,name,detail)` / `Gap(name,detail)` / `Section(name,Action)` / `Finish()`，输出 `[TAG] PASS/FAIL/GAP …` 与 `[TAG] PASS=n FAIL=n GAP=n TOTAL=n` 汇总（与旧断言同格式）。
  - `OwnerDriftMatrix.Run(cardId, ownerClaims, beforeEach=null)`：反射遍历 live truth `CardDto.abilities` 树每个数值/字符串叶子逐个内存突变 → 调 owner 所有权探针 → 期望不再认领 → 原值还原；返回仍认领的坏路径列表。实测：B485_Gof79 634 个叶子突变全部拒绝；B485_Unstable81 对 GOF66/GOF95/GOF3 三张分别 634/1593/1268 个叶子突变全部拒绝。
- 会话486（优化 v2）：`OwnerRuntimeDriftKit.RunFields(target, group, skipNames, Action<label,apply,restore>)` / `TryMakeMutant(Type, orig, out mutant)` 追加在同一 `OwnerAssertKit.cs`：对任意 live 运行期对象（CardDef.TriggerAbilityIndexSpec/Criteria/ConditionSpec/CountSetSpec/DamageSpec/AbilityBuffSpec…）的 public 实例字段逐个生成突变/还原闭包；只做枚举与突变，哨兵豁免/计数清零/旧路读数检查由断言回调写。首用 B486_Pray655 Assert：101 例运行期字段突变；scratch S486_RuntimeKitSmoke 3/3（9字段突变+还原、跳3列余6、数组突变）。scaffold 支持 `--family`（一表多卡整卡快照草稿 + `runtime/<Card>.json`）；`wf_rulecard.py runtime <卡> --json` 输出机读投影。
- 产品侧公共件 `Unity/MyGame/Assets/RuleEngine/Core/StructuredOwnerKit.cs`：`OwnerAuditKit`（命名计数/DriftRejects/同类漂移只告警一次/Reset/CountersText）+ `OwnerTruthRowSpec` + `OwnerTruthGate.CanonExact`（整卡逐字）/`RowExact`（单行子集）。新 owner 由 `wf_rulecard.py v0.7.0 scaffold` 起步（GOF79 单卡实际以草稿起步；Unstable81 家族表按同一 Kit 手写扩成 18 卡一表）；基线登记见 `Program.cs Baselines`。
- 口径不变：ownerprobe 只是子代理内环快测，⛔不是验收；最终以主对话 Unity Editor/Player 为准。

## 5. 怎么加一个新断言（以后每个 B48x 子代理）

1. 新断言照既有模板写 `Editor/B484_Xxx_Assert.cs`：`public static class B484_Xxx_Assert { public static void Run() { … } }`（**全局命名空间**、公开静态无参 `Run`；用 `UnityEngine.Debug.Log/LogError` 打 Tag 行；结尾一定打汇总行 `TOTAL pass=… fail=… gap=…` 或 `PASS=… FAIL=… GAP=…`——没有汇总行宿主按 rc=2「no-summary-line」判，不猜绿）。
2. 在 `ownerprobe.csproj` 的 `Label="被测断言（Editor/*.cs…）"` 组加**一行** `<Compile Include="../../MyGame/Assets/RuleEngine/Editor/B484_Xxx_Assert.cs" />`。不需要复制/改写断言，不需要登记基线也能跑（会标 `baseline=none`；主对话在 Unity 实跑对齐后，把终值登记进 `Program.cs` 的 `Baselines` 字典才标 MATCH）。
3. `bash Unity/工具/ownerprobe/ownerprobe.sh -q B484_Xxx_Assert`；红时 `-v` 或看 stderr。若主要断言通过但计数与 `--expect` 不符会 `rc=1`。
4. 临时 scratch 实验（⛔ 不入库的坏副本）：`--extra <文件> <类名>`，只支持单个文件；跑完后再不带 `--extra` 正常构建即恢复。

⚠️ 自动 glob 全部 `Editor/*_Assert.cs` 不可行：大量旧断言依赖 `UnityEngine`/`UnityEditor`/`CardPresentation` 等整套 Unity 运行时（实测 `B478_TargetSide_Assert.cs` 报 CS0246 `CardPresentation`）。所以**显式清单**是稳定做法。新 owner 断言若也引用 Unity-only API（`Mathf`/`Vector*`/`Time`/`Application`/`UnityEditor`/表现层类型），本宿主编不过 → 该断言仍只能到 Unity 跑。
⚠️ 产品侧若新增 `Data/*.cs`（新 DTO/新 partial 装载半页）：Core 通配会自动进；Data 必须在此 csproj「产品 Data」组补一行，否则 `CS0246` 编译失败或 partial 钩子被静默抹掉走兜底（与 ruleprobe 同风险；本工具已补上 ruleprobe 缺的 `EnvB466TruthRaw.cs`）。

## 6. JsonUtility 兼容层：口径、证据、与 Unity 可能差异（残余风险 top）

**为什么需要**：`CardDatabase.Load()` / `CardAbilitiesTruth.WarmUp()` / `InstallFromJson()` 及多数 DTO 装载都走 `JsonUtility.FromJson<T>`；它按 Unity 序列化规则灌对象图，不是 System.Text.Json 的默认映射。照搬 STJ 会：缺嵌套对象给 null、缺字段抹掉字段初值、没 `[Serializable]` 也填 → 与 Unity 结果是两回事。

**已实现（`UnityJsonShim.cs`）**：① 只认 public 实例字段与 `[SerializeField]` 私有字段；跳过 static/const/readonly/`[NonSerialized]`/编译器后台字段/属性；含基类字段（派生优先）。② 字段声明类型的可序列化判定：原始数值/`bool`/`char`/`string`/enum（按底层整数）/一维数组 `T[]`/`List<T>`/带显式 `[Serializable]` 的非抽象类或结构体；其余（含漏 `[Serializable]` 的 DTO、字典、多维/jagged 数组）整字段忽略（不填不物化）。③ 缺键：保留默认构造后的字段初值（如 `whileInPlayAnim=-1`）；缺席的数组/List 保持默认（通常 null）；**缺席的 `[Serializable]` 类字段物化为非 null 默认实例并递归补全其内部缺席类字段**；`{}` 与缺席同语义；未知键忽略、键名大小写敏感。④ 数值不变文化解析；`1.0` 给整数字段仅在整值可表示时宽松接受并计数；类型不符记诊断并保留默认（不抛）。⑤ `Resources.Load<TextAsset>` 搜全工程 Resources 根：`RuleEngine/Resources` 优先，再 `Assets/Resources`、`Assets/*/Resources`（实测据此读到 `CardPresentation/Resources/related_cards.json`；`OWNERPROBE_RESOURCES`/`--resources` 时只认该单根）。⑥ `Debug.Log/LogWarning/LogError` 真输出与分级计数。

**证据**：见 §2——三张必对齐断言 69/102/97 条 Tag 行逐字同序、34k 级产品诊断逐条同多重集（其中 `[RuleEngine] 卡「…」缺 countSet 键` 这类恰好是 DTO 缺键/物化语义的 34,000+ 个探针）；14 张全部与 Unity 终值计数一致且 `--diag` 零 mismatch/零 lenient/零 null 物化。

**未由 Unity 实证覆盖的边界（别把它们当已证；如将来 DTO/数据用到，用 Unity 对照一次再信）**：
- JSON 显式 `null` 给 `[Serializable]` 类字段：本层按「同缺席→物化默认实例」处理（Unity 序列化不支持 null 对象，推断如此）；给数组/List→null；给 string→null。现有 Resources 真数据只会出现 `unitConditions[].name: null`（string），其余场景 `nullMaterialized=0` 未触发。
- `List<T>` 字段、`[SerializeField]` 私有字段、`readonly` 被跳过、结构体里的嵌套类、jagged/多维集合：代码有实现/取舍，但本批已验证断言没有真正踩到与 Unity 逐字段对照。
- `JsonUtility.ToJson`/`FromJsonOverwrite`：ToJson 用 System.Text.Json（含 public 字段）近似，**不保证**与 Unity 序列化输出逐字一致（如 float 格式、私有 `[SerializeField]`）；被测装载路径不使用。`FromJsonOverwrite` 仅基本可用。
- 非法 JSON/类型严重不符时 Unity 可能抛 `ArgumentException` 而本层偏宽容（记诊断保留默认）；合法数据上未出现。
- 嵌套自引用类型未防无限递归（Unity 自身也不支持；产品已拆 `CountCriteriaDto` 规避）。

## 7. 其他桩边界与可能差异

- **UnityEngine.Random**：`System.Random` 近似桩，**不是 Unity 原生 PRNG 序列**。`--diag` 的 `unity_random_calls` 在三张必对齐断言实测 **0**（RuleEngine 随机走自己的 `ctx.RandomNumbersIndex` 游标，细节行 `rngDelta=0` 与 Unity 逐字同）⇒ 这三路不依赖它。将来若某 owner 的断言依赖 `UnityEngine.Random.Range/value` 的**具体数值序列**，本工具可能与之不符，以 Unity 为准。
- **生命周期**：`[RuntimeInitializeOnLoadMethod]` 等特性只是编得过的形桩，**不执行**（与 ruleprobe 同）；本批断言所需静态初始化都经显式 API 触发且读数一致。无 Update/协程/帧循环；断言是同步 `Run()`（现有 Editor 断言皆如此）。
- **未提供的 Unity API**：无 `UnityEditor`、无 `GameObject/MonoBehaviour/协程/渲染/场景/Time/Application/Mathf/Vector/Color` 等；Core 里仍有裸 `UnityEngine.Debug`（被 199 处使用）与 `Random` 桩，靠本桩编过。需要表现层/引擎运行时的断言请留在 Unity。
- **文化/浮点**：`InvariantGlobalization=true`；JSON 数值按 invariant 解析。当前日志数值与 Unity 全同；极端浮点格式/精度（double、-0、超大指数）未对照。
- **Resources 缓存**：每进程内按 path 缓存首个结果（含 null），与 Unity 每次 Load 返回同一资产类似；但若同进程先失败后补文件不会重读。`TextAsset` 只提供 `text/name/bytes`；其它类型资源返回 null。多根扫描只取 `Assets/` 顶层直接子目录与 `Assets/Resources`，更深层嵌套的 Resources 目录（本工程没有）不扫。
- **静态状态**：每张断言由脚本起独立 `dotnet` 进程（避免 `CardDatabase._cache` / `CardAbilitiesTruth._byId` 等跨断言污染）；直接 `dotnet ownerprobe.dll A B` 传多目标会被拒绝（rc=64）。
- **Data 装载半页**：`TutorialDatabase.cs` 只为与 Unity「有实现」对齐而编入，**教程路径未验证**；`offensive_card_abilities.json`/`related_cards.json` 在本批未见改变计数（`--diag` 确认 related_cards 在 Rally97 真被读到）。`ForcedAttackRefundMap`/`OffensiveCardMap` 的新路径未逐条对照。
- **产品 LogError 噪声**：Unity 与 ownerprobe 每次 `CardDatabase.Load()` 都会打 3.4 万条 `[RuleEngine] …缺 … 键` 产品 LogError（两边日志逐条同多重集）。宿主默认只放前 12 条普通产品 LogError（`--verbose` 全放），它们**不计红**；红只看断言汇总 + ` FAIL `/` GAP ` 行 + 基线。

## 8. 常见红怎么读 / 排障

| 现象 | 含义 / 处理 |
|---|---|
| `!! ownerprobe 构建失败（dotnet build rc=1）` | 编译错误，脚本已停（rc=2）。看回显 `error CS…`：可能是你的 owner/断言语法错；若 CS0246 指向 `UnityEditor`/`CardPresentation`/`Vector*` 等，说明该断言需要 Unity 专有能力 → 回 Unity 验 |
| `RED … reason=assertion-fail(fail=N gap=M)`（rc=1） | 真红。stderr 每条形如 `[TAG] FAIL 名称` 后跟空格+detail（与 Unity 断言输出同格式）；`-v` 看前后 PASS/INFO；`--diag` 看 `mismatches/lenientNumbers>0?`（>0 才可能是桩/DTO 形状问题） |
| `RED … reason=baseline-mismatch`（rc=1，fail=0） | 断言跑绿但 pass/gap 数与登记的 Unity 基线不同：断言或产品被改了数？不要用 `--no-baseline` 掩盖；确认后由主对话在 Unity 复跑并更新 `Program.cs Baselines` |
| `RED … reason=no-summary-line` / `summary-vs-lines-mismatch`（rc=2/1） | 断言没打可识别汇总行，或汇总说 fail=0 但日志有 FAIL/GAP 行（宿主不信汇总）；补汇总格式或查断言自身统计 |
| `[ownerprobe] EXCEPTION …`（rc=2） | `Run()` 抛了托管异常（含 `host.pool.loaded` 之类断言前就 NRE）；stderr 有栈，按栈定位，常见是 `CardDatabase.Load()` 用了本宿主不提供的东西或夹具 null |
| `[ownerprobe] NOTE 已隐藏 N 条产品 LogError…` | 正常噪声（与 Unity 日志同款，如卡表缺键逐卡提示），不是失败；要全看用 `-v` |
| `--diag` 里 `mismatches>0` 或 `notes` 提到某字段 | JsonUtility 兼容层有字段没按预期灌进去：看 `DiagnosticsSummary` 后面的类型名，核对是否新 DTO 用了未支持形状；必要时补桩并在 Unity 对照，⛔ 不要改断言/产品来迁就宿主 |

## 9. 边界红线（维护者看）

- 本工具只读产品源码/断言/Resources；⛔ 不放宽断言、不改产品、不把本工具绿当正式验收或台账实现证据。
- 正式验收仍是 Unity Editor L1（`RuleEngineTest.Run` 等）/ Player；真机/画面/表现层问题本工具结构上看不到。
- 已有 `Unity/工具/ruleprobe/` 既有源码与 bin/obj 未触碰；两工具各自独立编译同一批产品源码。
