# 会话486（2026-12-31）· 优化 v2 三件（runtime JSON / 家族 scaffold / OwnerRuntimeDriftKit）+ 第二家族 Pray(655) 23 行窄口径试点 + Player 重建与默认自然局

> 用户「按照你的建议执行」→ 按会话485收尾建议：①先只读分诊下一族（Pray 19 vs hero active 34）②落地优化v2工具并用下一族做A/B ③建Player动态证据。真相源：`_tmp_view/s486_pray/TRIAGE.md`（只读分诊）→ 本报告 → `_tmp_view/s486_pray/` 实跑日志。**结果：hero active 34行实为 gate=0 死数据排除；Pray 23行窄口径试点落地并Unity绿；优化v2工具三件已落地并被实际使用，但本批token/墙钟仍未下降，KPI再次未达成；Player已重建并跑默认自然局rc0，定向动态验收仍0。**

## 一、本批交付与进度

| 项 | 结果（实测） |
| --- | --- |
| 选靶分诊 | 只读子代理 390,436 tokens/127工具/537.9s → `_tmp_view/s486_pray/TRIAGE.md` 161行。hero active 20+14=34行：`StructuredAbility_ActiveDamage.cs` 与truth明示 hasActiveAbility=0 gate=0，原版 ResolveActiveAbilityPlayed 第一句直接 return，真入口是Talent ⇒ 不宜当active伤害claim（未改台账）。Pray：pending trigger655 恰23行=19严格同canon + 4 PosVariant(仅休眠createAtPos/moveToPos=14)，风险中，可做窄口径挂载阶段owner。 |
| 规则卡 v0.7.1 | `wf_rulecard.py` 124,113 B md5 `6888eee7d8b1e2850de20f6d916aafef`：`runtime <卡> --json` 机读投影；`scaffold --family <样本卡>` 按pending完整canon簇生成一表多卡家族草稿+每卡 `runtime/<Card>.json`；`verify` PASS fails=0。 |
| OwnerRuntimeDriftKit | `Editor/OwnerAssertKit.cs` 176→235行 md5 `d8064d7408c41240624595c13ecc604c`：`RunFields(target,group,skipNames,runCase)`/`TryMakeMutant` 运行期字段反射突变→还原公共件。scratch `S486_RuntimeKitSmoke_Assert` 3/3（TriggerAbilityIndexSpec 9字段逐个突变+还原、跳3哨兵列余6、数组突变）；正式首用 Pray 断言 101 例。 |
| Pray655 owner | 新 `Core/StructuredAbility_Pray655.cs` 700行 md5 `970a07ae9a54a74d89bd23c314516b89` + `Editor/B486_Pray655_Assert.cs` 805行 md5 `79ae2584d73eac7067302a0f4f8caed9`。执行子代理 539,225 tokens/144工具/891.9s；ownerprobe 首跑297/3/0→二跑 **300/0/0 rc=0**（产品返工0轮、断言返工1轮）；**Unity B486_Pray655_Assert 一次 300/0/0；全量 RuleEngineTest 17368/17368**。 |
| 主对话复跑 | `ownerprobe.sh all` → 17/17 GREEN rc=0，三条新 baseline(GOF79 209/Unstable81 271/Pray655 300)全 MATCH（`_tmp_view/s486_pray/main_ownerprobe_all.out`）。 |
| Player | `PlayerBuild.Run` rc=0 Succeeded 57s → `_tmp_view/player/WarpforgePlayer_Data/Managed/Assembly-CSharp.dll` 9,149,952 B md5 `4fe274e4a9bc9055ddad96fb52149adc`；默认自然局 `S486_NAT_DEFAULT` rc=0 elapsed31.1s，battle_end settled=true settle_count=1 turn=12 winner=2 outcome=seat1_win events=194，收工退出，日志Exception/NullReference/TEST-ENV/0xC0000005均0。**仅默认稳定性回归，非定向验证**。 |
| 台账 | 已实现 Editor绿 **405→428/1814=23.59%**；未开工1399→**1376**；免测10；GAP0。B04 80→**103**（+23）。官方1129卡口径：全行绿260/部分已实现127/全未开工648/免测85（不变：23行都在已部分实现的SOR卡上）。evidence_index 190→**199**（+6 Pray/工具 +3 Player）。用户核销0、批验收0。 |

## 二、优化 v2 实际内容与 A/B 结论

### 2.1 三件工具
1. **`runtime --json`**：输出 `{card,name,engine_version,engine_md5,projection:{triggerAbilityIndices,abilityTargetCriteria,unitConditions?,abilityDamage,abilityHeal,abilityMana,abilitySummon,abilityBuffs,abilityActingCriteria,abilityLevelCriteria…}}`。子代理对23张循环生成 `_tmp_view/s486_pray/rt23/*.json`。**反馈**：机读拿到投影数组作为闸期望；但投影只有数据列，不含卡级 Cost/Rarity/Faction/EnchantTrait/Targeted/HasActiveAbility 等 live CardDef 值，也不含 AbilityTargetConditionAt/abilityMutations；SOR26等无条件卡 `unitConditions` 键缺省需按空理解；卡级仍靠探针读 live CardDef（`_tmp_view/s486_pray/probe/summary.txt`）。
2. **`scaffold --family`**：Pray 19严格同canon的整卡truth快照(27条logic行)+类壳/计数/ForTest+19份runtime JSON由工具生成；草稿canon与live GtCanon逐行对照19/19一致，编译冒烟rc0。**反馈缺口**：只出19行，4张PosVariant被精确簇拆分须手工并入（最终23行/整卡34条logic行）；草稿仍写 B485 tag/断言名，已手改B486；运行期闸代码/truth显式逐格/模板闸/热挂接/执行体/断言分节仍全手写，草稿TryExecute恒false。**所以"自动生成完整运行期闸代码"尚未实现**，v2只完成机读输入+家族表+运行期反射矩阵三件。
3. **`OwnerRuntimeDriftKit`**：Pray实际用 `RunFields` 覆盖6个对象共101例（SOR26 trigger行6跳Ta/Fm/Mult；criteria37；damage6；abilityBuffs32跳handBuff专用4列；SOR26 summon10；SOR4 summon10），省手写反射枚举/突变。**缺口**：只返回执行数、不报告被跳/不支持字段；跳过只能按字段名，无条件谓词/期望值方向；每例的清零→真入口→旧路回落→读数检查仍需自写 `CheckRuntimeDrift`约50行；heal/mana/mutation正载荷注入与卡面身份/EnchantTrait不覆盖。

### 2.2 第二家族成本 A/B（实测）

| 指标 | 单卡 GOF79（会话485） | Unstable81 家族18行（会话485） | Pray655 家族23行（本会话，仅执行子代理） | Pray含只读分诊 |
| --- | ---: | ---: | ---: | ---: |
| tokens | 525,789 | 469,766 | **539,225** | 390,436+539,225=929,661 |
| 工具调用 | 152 | 119 | 144 | 127+144=271 |
| 墙钟 | 967.4 s | 908.5 s | 891.9 s（子代理自报约13–15分钟） | +537.9 s |
| 产出行数 | 499+724=1223 | 568+935=1503 | 700+805=1505 | 另分诊文档161行+tsv |
| 覆盖行 | 1 | 18 | **23** | 23 |
| tokens/覆盖行 | 525,789 | 26,098 | **23,445** | 40,420 |

- **判定**：优化v2落地了三个真实可复用件并被 Pray 子代理实际调用（family草稿省了19卡快照、runtime JSON机读、RunFields省反射枚举），但执行批次总量 539k 比 Unstable 469k 更高、墙钟只略短；含分诊更贵。相对单卡路径每行仍低一个数量级，相对上一家族每行仅 ~10% 下降，**远未达到"下一族总量≤250k或显著下降"的止损目标**。原因：Pray是附魔挂载+模板闸更复杂（owner 568→700行）、断言仍805行、每个运行期/truth显式闸与 CheckRuntimeDrift 回调仍手写。**结论：不再继续默认加码通用工具；工具只做被下一族复用且能实测省量的改动。**

## 三、Pray(655) 23行窄口径试点内容与口径

- **范围**：Sororitas 23行 trigger655 ability 的 logic[0] ca40 buffSelf：19 Canon19 + 4 PosVariant(SOR4/67/68/69 多休眠 createAtPos/moveToPos=14)；4督军行在 `abilities[1]`（SOR65/1/2/3），其余19部队在 `[0]`；SOR24 truth名Simulacrum Imperialis/runtime名Simulacrum Celestian、SOR37 truth名Triumph of Saint Katherine/runtime名Triumph of St. Katherine 双名分列。
- **原版（子代理复核分诊）**：祈祷 active ca462→AddTriggerPray入队→ResolveTriggerPray IsInPlayOrDying→OnTrigger(655,自身)→set_isPraying→BroadcastUnitPray；ca40只读 buffEffect：buffType15 singleUseEnchantment、trait1185 pray、enchantment m_PathID1528516720421242597→模板921857…「Pray Enchantment」；AddEffect case15→AddEnchantment给自身追加ActiveEnchantment（每次append不去重不置used）；之后 PE trigger60 真受伤 ca340 摘、trigger31己方回合开始 ca60 faithMana+1 后 ca340 摘，由既有手写PE链承担。真伤/吸收/0伤边界实读 ResolveDamageDealt。
- **休眠脏字段只入形状闸⛔不执行**：外层 `summon.unitsToSummon=["f104d4c2…" Righteous Repugnance]` 是 ca40不读的脏值（是SOR3 talent46合法召唤物，但本族绝不召唤）；模板三条 `{buffType3,trait1170 markerlight,traitValue2}` 休眠；SOR29 trigger180 的 buffType15/enchantment 脏值不因此拒整卡、不执行、不多挂。
- **实现**：23项白名单；`OwnerTruthGate.CanonExact` 整卡34条logic行快照；truth显式逐格；运行期投影逐格（卡面身份/655行/criteria/Conditions/damage、heal、mana、summon形状/buff行/grant行）+模板闸(FindPrayCard同引用/Id/IsEnchantment)；任一漂移/模板缺失 `kit.Drift` 零执行零计数回落旧路。执行体只调既有 `Enchantments.AttachPray(ctx,u)`。
- **热挂接仅RuleCore 2处**：`UseAlternativeCore:12356` 原直挂改 `if (!StructuredPray655Owns(ctx, u)) Enchantments.AttachPray(ctx, u);`（命中者让位、由owner唯一挂）；`FireTriggerAt:12840` 函数体首加 `TryExecuteStructuredPray655(...)` **side-hook，不 early-return、不进 structuredPilotOwned OR链**——避免吞掉旧可见 `Pray:` ops/Prays广播/兄弟行；只替旧直挂并补 active ca462 旧缺位。
- **实跑关键读数**：SOR26真 UseAlternative(pray) → exec1/att1/already0/drift0；挂PE自身1条 buffType15/trait pray/未used/流水号used0→1；旧ops自6→7、友3→4仍跑；兄弟t660 Shield仍true；RNG delta0。23/23真卡各挂1；active ca462 SOR26/SOR4/SOR2/SOR67真卡各挂1（修旧缺位）；重复祈祷旧幂等 attach1/already1仍一条；合成非白名单FX13旧路恰一条；truth `OwnerDriftMatrix` SOR26/4/29/67/1 =1268+1268+1268+1902+1268=**6974**叶突变全拒；运行期101例+正载荷注入4+卡面假件8+EnchantTrait1全拒零计数旧路恰一次；真伤摘PE/Shield吸收不摘/敌回合不加不摘/己方回合Faith+1后摘；相邻Unstable81仍正常。
- **口径/已知偏差**：这是**挂载阶段窄口径收编旧近似，不是整条 Pray 语义验收**。继承旧偏差未改：AttachPray 幂等 vs 原版每次append（重复副本只一条）；Prayed/挂载同步时点 vs 原版入队后挂+OnTrigger后置isPraying；PE手写扫描面/重复副本只加一次/疲劳仅督军/摘除排队；旧正文可见 Pray效果仍旧解析近似；旧入口以可解析旧正文为资格(SOR13裸写特例)。active ca462 路现在会给白名单真卡补挂PE（原版对齐，但旧路原本缺挂载；全量 RuleEngineTest 仍全绿）。PE表现层状态框/存档/回放/重连未实测。

## 四、未完成 / 风险 / 下一步

1. **优化①目标连续两家族未达**：family runner与单卡路径相比每行已低一个数量级，但v2三件只省机械活；继续降本要真正写「运行期闸代码生成」或按机制族共享执行器/断言DSL，或干脆承认每族约0.5M tokens是当前下限、按价值筛选而非追求全面覆盖。建议停止无界造工具，下一步把人力放在高价值语义或验收。
2. **动态验收仍0**：本会话只完成 Player重建+默认自然局rc0/正常结算（回归稳定性）；GOF79/Unstable81/Pray655 的定向 Player 夹具与命中证据未做，批验收/用户核销仍0。Pray 新行为(active路补挂PE)与继承偏差都需动态/表现层复核。B00-I001（自然局偶发结算后退出码异常）本次默认局未复现，仍open。
3. **新的引擎线索**：hero active 34行是gate=0死数据，不应做active伤害owner；是否作为「免测(证据)」或其它分类需主对话另审（本轮未动）。Pray后续若要端到端真值化需改AttachPray/模板手写链，会触 X13/B115 旧断言，须立项；或者下个候选先小分诊 AM38 Baneblade Tank/UM14 Honour Guard（2张同形）或 BL37三卡buffType16。
4. **锚点**： Pray分诊建议 A128–A136 未并入 atlas（只记在 TRIAGE 与证据静态条目）；Unstable/GOF79锚点同样未并。索引统一整理留后续。
5. **git**：未收尾 commit/push。跟踪改动12文件+新文件/ .meta（PlayerBuild 临时改写的 `ProjectSettings/GraphicsSettings.asset` 已按 HEAD 原样恢复，不在改动内）；台账摘要 md5 `3838247c6dbfed9ada3aaffe8ed69e37`、evidence md5 `18021bd6bfd7618b6083bcdc61d002cc`、ability_rows md5 `2d3840421a2b090f3889a5c9fb4e9af3`。`check_ledger.py` PASS errors0 warnings0 passed28；`--verify-hashes` PASS errors0 warnings10（旧基线漂移预期）passed29。
