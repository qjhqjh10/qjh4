# 会话494（2026-12-31）· 原子引擎 v3：第三个原子 AddStats + 第二种组合形状（部队关键词路 truth 行序 AddStats→Stun）· AM25/EC25/GSC9 单原子 + GSC28 组合，共 5 行 Editor 绿

> 用户「继续」。承接会话493（v2：FixedDamage + Stun 两原子，战术 `FixedDamage→Stun` 两行组合）；本轮加第三个原子 **AddStats**（ca40 buffSelf 永久属性增益），并把它组合进第二种形状：部队关键词路两行 `[AddStats 自己, Stun 敌方 ta10 随机1]`（GSC28 Hulking Aberrant · ambush）。
> 真相源：本报告 → `_tmp_view/s494_atoms/`（落账脚本、ownerprobe 输出、Unity 日志）；v1/v2 证据在 `_tmp_view/s492_atoms/`、`_tmp_view/s493_atoms/`。**未 commit/push。**

## 一、结果

| 指标 | 本轮后 | 说明 |
| --- | --- | --- |
| 已实现(Editor绿) | **444 / 1814 = 24.48%** | 会话493末 439；本轮 +5 行 = AM25(1) + EC25(1) + GSC9(1) + GSC28(2 行) |
| 未开工(待批) | 1360 | 74.97% |
| 官方1129卡口径 | 全行绿 **273** 张（+4：AM25/EC25/GSC9/GSC28）/ 部分 127 / 全未开工 635 / 免测 85 / GAP 0 | 仅实现级 |
| 批验收 / 用户核销 | **0 行/0 卡 · 0 条** | 仅 Editor L1 + ownerprobe；未构建 Player、无动态对拍 |
| 新断言 `B494_AtomAddStats_Assert` | **87 / 0 / 0**（Unity 权威一次绿；ownerprobe MATCH） | 首跑 86/1 唯一红为断言找错日志行（CtlStunOne 的逐目标日志先于原子汇总行），改断言后绿，产品零返工 |
| 回归断言 | `B492_AtomEngine_Assert` **125 / 0 / 0**、`B493_AtomCompose_Assert` **43 / 0 / 0** 仍绿 | B492 仅收窄测试范围适配新原子（§四·3），计数不变 |
| ownerprobe 全量 | `--brief all` rc=0 green=**20** red=0 err=0 total=20；stderr 0 B | `_tmp_view/s494_atoms/ownerprobe_all.out` 5,483 B |
| 全量回归 | `RuleEngineTest.Run` **17368 / 17368 全过** | `_tmp_view/s494_atoms/unity/RuleEngineTest_final.log` 220,216,729 B |
| 台账 | `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=14 passed=29（旧基线漂移预期；新增可见漂移为 v1/v2 源文件快照 EV-492-SRC-ATOM、EV-492-SRC-ASSERT、EV-493-SRC-ATOM 已被演进，最终树见 EV-494-SRC-ATOM / EV-494-B492-SCOPE-UPDATE） | — |

本轮 +5 行：

（表内简写；台账 row_uid 原文：`AM25|normal|0|0`、`EC25|normal|0|0`、`GSC9|normal|0|0`、`GSC28|normal|0|0`、`GSC28|normal|0|1`。）

| row_uid | 卡 | 批次 | owner | 内容 |
| --- | --- | --- | --- | --- |
| AM25 · logic0 | Armoured Sentinel | B03_stat_cost_buff | `atom_addstats` | regiment(301) ca40 buffSelf ta20：远程攻击 +1（永久） |
| EC25 · logic0 | Terminator（Emperor's Children） | B03_stat_cost_buff | `atom_addstats` | ecstasy(715) ca40 buffSelf ta20：近战攻击 +2（永久） |
| GSC9 · logic0 | Acolyte Hybrid | B03_stat_cost_buff | `atom_addstats` | ambush(670) ca40 buffSelf ta20：近战 +2、远程 +2（永久） |
| GSC28 · logic0 | Hulking Aberrant | B03_stat_cost_buff | `atom_combo_addstats_stun` | ambush(670) logic[0] ca40 buffSelf ta20：近战 +2（步骤 0） |
| GSC28 · logic1 | Hulking Aberrant | B05_control_leave | `atom_combo_addstats_stun` | ambush(670) logic[1] ca130 Stun：敌方督军/随从，排除已带 stun(100)、排除将死、随机 1（步骤 1） |

## 二、v3 原子与组合形状（仍形状驱动、无卡号白名单）

**第三原子 AddStats（ca40 buffSelf · ta20 self · 永久 addStats）**
- truth 封闭形状：`cardType0` 部队；ability 走既有绑定表 ctx40 触发；该 logic `chosenAbility=40`、`targetCriteria` 恰 `{targetsAffected=20}` 其余全 0/空；核心 `pa/fm/chance/caster=0`、`multiplier` 缺省、`heal/handBuff/manaBuff/summon/damage` 全中性；`buff` 恰为永久 addStats：`buffType=1`，`meleeAttackChange/rangeAttackChange/armourChange/healthChange` 四项非负且至少一项 >0，所有 `*ValueOptions=0`；`costChange/costValueOptions/randomValueChange/trait/traitValue/newRace/triggerEnchantAnim/extrinsic/extrinsicVariable/until*×5/permanentBuff/doNotStack/markOfChaosType/daemonHostType/mutationType/effectName/effectText/enchantment引用` 全为 0/空（`AtomPermanentAddStatsWhy`）。
- 运行期投影闸：`CardDef` 部队、`TriggerAbilityRowsOf(trigger)` 恰 1 行 `{Ab0,Lg0,TriggerValue0,Ca40,Pa0}`、`CardDatabase.AbilityBuffsOf(card)` 恰 1 行且 `Ab0,Lg0,!IsHandBuff,BuffType1`、四项增量与 truth 一致、其余增量/valueOptions/trait/时限/extrinsic/doNotStack/附魔全 0（`AtomRuntimeAddStatsRowOk`）；不符 `Drift` 回落旧路。
- 执行：**直接复用 B03 唯一原语 `ScbApplyAddStats(ctx, carrier, row, fold:1, by)`**（ca40 buffSelf 作用在载体自己：永久 `AddStatMod("attack"/"ranged")` + `RecomputeCurrentAttackTypeOf`；护甲走 `AddKeyword(armour)`；生命上限/当前值按原语既有规则）。不改 B03 的表/计数/断言，不新造数值公式。日志 `原子引擎[AddStats]·<卡>·<关键字>` 带四项增量与施加后的 Attack/RangedAttack/Armor/Health 读数。
- 计数：`B492ATOM` 新增 `buffed`（成功施加到载体的次数）；`applied` 仍专指伤害命中、`stunned` 指眩晕成功、`steps` 原子步数。

**第二个组合形状（部队关键词路）**：整卡 truth 部队、恰 1 条已绑定关键词 ability（ctx40）、恰 **2 条 logic**：
- `logic[0]` AddStats（上形）；
- `logic[1]` ca130 Stun · 目标 criteria 新形态 `ta10 onlyEnemy`：`targetsAffected=10, enemyUnits=1, friendlyUnits=0, includeHero/includeMinions/includeRemnants∈{0,1}` 至少一种、`traitsFilter≥0`、`excludeTrait∈{0,1}`、`conditionsFilter/excludeCondition` 缺省或 `(220,1)`、**`maxTargets` 必须 1** 且 `targetSelectMethod=0`、其余维度全 0/空（`AtomUnitStunTa10Why`）；`damage` 必须中性（⛔ 不施放）；其余核心载荷中性。
- 运行期投影闸：`TriggerAbilityRowsOf(trigger)` 恰 2 行 `{Ab0,Lg0,Ca40,Pa0}` + `{Ab0,Lg1,Ca130,Pa0}`；`AbilityBuffsOf(card)` 恰 1 行属于 logic0 且与 AddStats truth 一致（GSC28 的 logic1 Stun 不带 buff 行）；不符 `Drift`。
- 执行（`TryExecuteStructuredAtomKeyword` 改为按 `Steps` 逐原子通用循环）：步骤 0 `AddStats` → `ScbApplyAddStats` 给载体自己；步骤 1 `Stun` → 统一 `AtomStunByStep`：若步骤带 `Wave3` 选靶视图（本形态 ta10）则复用波3 唯一目标解算器 `ResolveStructuredDamageHealWave3Targets`（`TargetCriteriaEval.Matches` 36 格含 traitsFilter/excludeTrait + cond220 + unitsInPlay 顺序 + maxTargets 随机取 1），若为 null（v2 战术 ta30）则直接用 `chosen`；对每个目标 `CtlStunOne`。顺序=truth 行序：先增益自己、后眩晕敌人。
- 日志：`原子引擎[AddStats]·GSC28·ambush·step0` → `原子引擎[Stun]·GSC28·ambush·step1`（含每目标 CtlStunOne 行 + 原子汇总 `x/y 个目标结算`）→ `原子引擎[AddStats+Stun]·GSC28·ambush` 最终汇总。v1 单原子关键词日志前缀保持原样（无 step 后缀）。

**明确不收（全真卡池扫描，v3 含 AddStats 的关键词部队计划恰 4 张 = AM25/EC25/GSC28/GSC9）**：AM14 Autocannon Squad（truth ctx50，不在 ctx40 白名单）；GSC32 Abominant（logic playersAffected=10 非纯自施）；EC30 Maulerfiend（`meleeAttackValueOptions=40/rangeAttackValueOptions=41` 动态取值）；GSC16 Acolyte Heavy（多 ability）；EC7（ca30 buffOthers）；GSC69（限时 trait buff）；SOR23（UseFaith + 多 ability）；BL12（trigger510 未绑定）；DA70/SAU4 等其它未绑定触发或非 ctx40。均保持 pending/原 owner。

## 三、证据（全部落盘）

| 证据 | 结果 | 位置 |
| --- | --- | --- |
| ownerprobe 新断言 | `B494_AtomAddStats_Assert` **87 / 0 / 0** rc=0 | `_tmp_view/s494_atoms/ownerprobe_all.out` |
| ownerprobe 全量 | rc=0 green=**20** total=20；B492 125、B493 43、B494 87 均 baseline MATCH；旧 17 张全绿 | 同上（stderr 0 B） |
| **Unity Editor 权威 L1** | `B494_AtomAddStats_Assert.Run` rc=0，`[B494ATOMSTATS] PASS=87 FAIL=0 GAP=0 TOTAL=87`，FAIL 行 0 | `_tmp_view/s494_atoms/unity/B494_AtomAddStats_Assert_run1.log`（52,007,587 B） |
| **全量回归** | `RuleEngineTest.Run` rc=0，`RE === 结束：17368/17368 全过 ✅ ===` | `_tmp_view/s494_atoms/unity/RuleEngineTest_final.log`（220,216,729 B） |
| 台账校验 | `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=14 passed=29 | `_tmp_view/s494_atoms/check_ledger.out`、`verify_hashes.out` |

`B494_AtomAddStats_Assert`（17,949 B，md5 `0f607fc522b24b0cd52992d05378aae6`）覆盖：

- **DATA**：全池扫描含 AddStats 的关键词部队计划恰 `AM25,EC25,GSC28,GSC9`；快照 Lane=`keyword_unit`、Atom/Keyword/Trigger 正确；AM25/EC25/GSC9 单步 `[AddStats]`，GSC28 两步 `[AddStats, Stun]` 且 StepAmounts `[0,0]`；16 张邻形卡（AM14/GSC32/EC30/GSC16/EC7/EC19/GSC69/SOR27/SOR23/BL12/BL21/DA70/SAU4/SW5/GOF66/SOR15）不认领。
- **POS 单原子（真卡 + 真 `FireTriggerAtForTest` 关键词入口）**：
  - AM25 `regiment`：近战 Attack **4 不变**、远程 RangedAttack **5→6**、护甲/生命/上限不变；计数 `exec=1 steps=1 buffed=1 applied=0 stunned=0 declined=0 drift=0`；随机游标不动；日志含 `melee+0 ranged+1` 与「已施加到」。
  - EC25 `ecstasy`：近战 **5→7**、远程 **0 不变**、其它不变；计数同上；日志含 `melee+2 ranged+0`。
  - GSC9 `ambush`：近战 **4→6**、远程 **1→3**、其它不变；计数同上；日志含 `melee+2 ranged+2`。
- **POS 组合 GSC28（`FireTriggerAtForTest(...,"ambush")`）**：近战 **7→9**、远程 0 不变、Armour 保持 1、Health 7/7 与 MaxHealth 不变；敌方（督军 + 5 血假随从两候选）**恰 1 个**获得 `stun` 且 `IsStunned=true`；两者血量均不变（Stun 缓冲 damage 未施放、AddStats 无伤害）；计数 `exec=1 steps=2 buffed=1 stunned=1 applied=0 declined=0 drift=0`；日志顺序 step0 → step1（含 `1/1 个目标结算`）→ 汇总含 `damageHits=0 buffHits=1 stunHits=1`。
- **EDGE**：GSC28 敌方唯一候选（督军）预先带 `stun(100)` ⇒ 目标筛 `traitsFilter=100 excludeTrait=1` 排除，Stun 步 `0/0 个目标结算` 不施加、不错误重施；AddStats 仍生效 Attack +2；计数 `exec=1 steps=2 buffed=1 stunned=0 applied=0 declined=0 drift=0`；督军仍保持原眩晕。证明步骤部分无目标不会回滚已生效的 AddStats、也不整体 declined。
- **NEG**：GSC28 错关键字 regiment 直接入口 false / fired0 / 零计数 / Attack 不变 / 随机不动；AM14、GSC32、EC30、GSC16、EC7、SOR27、BL12 直接入口全部 false、零计数零随机、四项属性/血量全不变。

## 四、改动清单 / 哈希

| 文件 | 本轮改动 | 最终 md5 / 大小 |
| --- | --- | --- |
| `Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_AtomEngine.cs` | v2→v3：常量 AtomAddStatsName；`Step.AddStats`；计数 `buffed`；`AtomLogicCoreNonBuffNeutral` 拆分；`AtomPermanentAddStatsWhy`/`AtomRuntimeAddStatsRowOk`/`AtomAddStatsSelfRow`/`TryCompileUnitAddStatsSelfPlan`/`TryCompileUnitAddStatsThenStunPlan`/`AtomUnitStunTa10Why`；`AtomStunByStep`；关键词执行器改为 Steps 通用循环（v1 日志/行为保持）；`AtomOnlyTaWhy(c,expected)` 泛化。**无新增产品文件、无新增产品接线**（RuleCore/Pilot/DamageHeal 接线沿用会话492/493未动） | `07e4807751bd9de691e534cdedc70b0e` · 58,142 B |
| `Unity/MyGame/Assets/RuleEngine/Editor/B494_AtomAddStats_Assert.cs`（新 + `.meta`） | 87 条 v3 断言 | `0f607fc522b24b0cd52992d05378aae6` · 17,949 B |
| `Unity/MyGame/Assets/RuleEngine/Editor/B492_AtomEngine_Assert.cs` | **仅测试范围适配**：v1 全池扫描限定 `Lane=keyword_unit ∧ Atom=FixedDamage`（仍恰 7 张）；notOurs 把已收编 AM25/EC25/GSC9/GSC28 换成 AM14/EC30/GSC32/GSC16。125 断言仍绿，v1 行为断言未改 | `1ae7c80963288bfac01771190698b7df` |
| `Unity/工具/ownerprobe/ownerprobe.csproj` / `Program.cs` / `README.md` | 纳入 B494；登记基线 87/0/0；README §2 +一行 | Program.cs `2fd56007423f707e39e5536cdadd0941` |
| 台账 `ability_rows_v50.tsv` / `evidence_index.tsv` / `progress_summary.md` | 5 行→已实现(Editor绿)；新增 EV-494-ADDSTATS-ASSERT/ADDSTATS-OWNERPROBE/RULEENGINE-FULL/SRC-ATOM/SRC-ASSERT-B494/B492-SCOPE-UPDATE 六条；EV-484-OWNERPROBE-PROGRAM 刷新并注明【494更新】；progress 重生成 | ability_rows `3f2245d2cba735626ba894f20887b3cc`；evidence `f3d241ac57b47e5f8e0410e518fc805b`；progress `eb675766c295b5d9aa69aa9476e1cd71`（收尾修正 check_ledger 摘要口径后的最终生成） |
| 会话491/492/493 未提交改动 | 保留在工作区；v2 文件（DamageHeal hook、B493、RuleCore/Pilot hook）本轮未改 | — |

落账脚本：`_tmp_view/s494_atoms/update_ledger_s494.py`（幂等）。未 commit/push（未下达收尾口令）。`_tmp_view/player` DLL 仍会话491 `0b4d3f70…`，不含原子引擎；本轮未重建。

## 五、未完成 / 风险

1. **仅 Editor L1**：5 行无 Player 定向/自然命中、无原版动态对拍；批验收/用户核销仍 0。真实 ambush 揭示/部署流程、UI 表现（属性数字刷新、眩晕状态框/动画）、联机回放未验；本轮 POS 走引擎 `FireTriggerAtForTest`（与真实 ambush 触发点同一关键词队列体），AddStats 是同步属性修改无动画。
2. **AddStats 只覆盖 ca40 buffSelf ta20 的纯永久四项属性加法**：不含 buffOthers/ca30、ta10/ta30 指定友方、buffType2 费用/3 trait/8 markOfChaos/16 等、限时 until*、动态 valueOptions、doNotStack/permanentBuff、extrinsic、附带 enchantment、负增量（减益）。样例只见证了近战/远程两类增量；护甲/生命正增量虽在闸内且由同一 `ScbApplyAddStats` 原语承担（该原语已被 B03 旧断言覆盖），本批 5 行没有实际护甲/生命增量样本，不单独宣称已动态验。
3. **GSC28 组合是第二种封闭形状但仍是定点扩展**：只支持 [AddStats自施, Stun ta10敌方随机1]；Stun 的 ta10 选靶依赖波3 解算器（已审 ta10 语义），未新审原版 ca130 目标序/广播细节（沿用 Control owner）；`excludeTrait` 只允许 0/1、traitsFilter 仅作 include/exclude 单属性；多目标 Stun（如不设 maxTargets 或 max>1）未开放。
4. **测试适配**：B492 旧断言的全池扫描/邻卡名单做了范围更新以反映引擎已扩到第三原子；其断言总数与 v1 行为读数不变，但 EV-492-SRC-ASSERT 记录的是会话492快照，本轮最终文件见 EV-494-B492-SCOPE-UPDATE。
5. **会话491 两件仍挂账**：GOF79 负向真 Player 未被 owner 认领（结果仍对）；AI 先手时新上场单位下一回合仍 Exhausted（疑似既有引擎就绪问题）。未处理。
6. **旧任务线未动**：复刻外壳、离线版 `E:\warpforge` 暂停、OFF/LONG 永不核销、`OFF-235` 已取消、B00-I001 open、B09-I001 pending。`LONG-01` 下次 PC 打包按原规则重打。

## 六、下一步建议

1. 原子引擎现已有三原子（FixedDamage / Stun / AddStats）与两个产品组合形状；下一步可把 AddStats 扩到 `buffOthers`（ca30 友方 ta10/ta50 目标）从而覆盖大量 2×buffOthers 战术，或把 Stun 选靶扩到 ta90（BL73）——两者都需先逐格读原版证据再开放封闭形状，并继续用 Editor 正/负/边界断言与 17368 全量回归护航。
2. 动态证据：重建 Player 后在会话491 `BattleDirectedFixture` 增加原子场景（真打 ASH45/AM42、真触发 ambush 的 GSC28 等）；别用自然局冒充定向。
3. 需要时回钉会话491 的 GOF79 负向归属与 AI 先手就绪问题；用户说收尾才 commit/push（失败只试一次）。
