# 会话493（2026-12-31）· 原子引擎 v2：第二个原子 Stun + 首个真·多原子组合（truth logic 行序 FixedDamage→Stun）· ASH45/AM42 4 行 Editor 绿

> 用户「继续」。承接会话492 的长期方向试点（通用原子引擎 v1 只有 FixedDamage 单原子，尚无组合实证）；本轮加第二个原子、把计划改成按 truth `ability.logic[]` 行序的原子步骤列表，并在两张真卡上首次跑通「伤害 → 眩晕」组合。
> 真相源：本报告 → `_tmp_view/s493_atoms/`（落账脚本、ownerprobe 输出、Unity 日志）；v1 证据仍在 `_tmp_view/s492_atoms/`。**未 commit/push。**

## 一、结果

| 指标 | 本轮后 | 说明 |
| --- | --- | --- |
| 已实现(Editor绿) | **439 / 1814 = 24.20%** | 会话492末 435；本轮 +4 行 = ASH45/AM42 各 2 条 logic 行（B02 伤害行 + B05 控制行） |
| 未开工(待批) | 1365 | 75.26% |
| 官方1129卡口径 | 全行绿 **269** 张（+2）/ 部分 127 / 全未开工 639 / 免测 85 / GAP 0 | 仍只算实现级 |
| 批验收 / 用户核销 | **0 行/0 卡 · 0 条** | 仅 Editor L1 + ownerprobe；未构建 Player、无动态对拍 |
| 新断言 | `B493_AtomCompose_Assert` **43 / 0 / 0**（Unity 权威一次绿；ownerprobe MATCH）；v1 `B492_AtomEngine_Assert` **125 / 0 / 0** 仍绿 | — |
| ownerprobe | `--brief all` rc=0 green=**19** red=0 err=0 total=19；stderr 0 B | `_tmp_view/s493_atoms/ownerprobe_all.out` 5,202 B |
| 全量回归 | `RuleEngineTest.Run` **17368 / 17368 全过** | `_tmp_view/s493_atoms/unity/RuleEngineTest_final.log` 220,216,696 B |
| 台账 | `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=12 passed=29（旧基线漂移预期，含会话492的 v1 源文件快照 EV-492-SRC-ATOM 已被本轮演进；最终树见 EV-493-SRC-ATOM） | — |

本轮 +4 行（`current_owner=atom_combo_damage_stun`）：

（表内简写；台账 row_uid 原文：`ASH45|normal|0|0`、`ASH45|normal|0|1`、`AM42|normal|0|0`、`AM42|normal|0|1`。）

| row_uid | 卡 | 批次 | 在组合里的角色 |
| --- | --- | --- | --- |
| ASH45 · logic0 | Banshee Mask（战术，3 费，targeted） | B02_damage_heal | logic[0] ca10 FixedDamage：对点定敌人固定 3 伤 |
| ASH45 · logic1 | Banshee Mask | B05_control_leave | logic[1] ca130 Stun：对同一目标施加眩晕 |
| AM42 · logic0 | Pinning Fire（战术，2 费，targeted） | B02_damage_heal | logic[0] ca10 FixedDamage：固定 2 伤 |
| AM42 · logic1 | Pinning Fire | B05_control_leave | logic[1] ca130 Stun：对同一目标施加眩晕 |

卡面原文（规则卡读取）：ASH45「Deal 3 damage to an enemy and Stun it」；AM42「Deal 2 damage to an enemy and Stun it」。truth 的 stun 行带 `damage{min,max}` 同值字段——ca130 不读它，是休眠缓冲，只入形状闸/运行期投影核对，⛔ 不施放。

## 二、v2 架构变化（仍是通用引擎，不是 per-card）

| 项 | v1（会话492） | v2（会话493） |
| --- | --- | --- |
| 原子种类 | FixedDamage 1 个 | **FixedDamage + Stun 2 个** |
| 计划形态 | 单原子 + 单一 Wave3 视图 | `List<StructuredAtomStep> Steps`，**严格按 truth `ability.logic[]` 行序**；每步带 Kind/LogicIndex/Ca/Amount/Logic/Wave3 视图 |
| 卡道 | 部队关键词路（FireTriggerAt） | + **战术正文路**（PlayCard→PlayTacticCore→PlayTacticBodyDeferred→…→RunTacticBodyOpsWithDamageHealOwner 顶部） |
| 执行原语 | FixedDamage 复用波3 `RunStructuredDamageHealWave3Row` | FixedDamage 同一复用（ta30→chosen）；**Stun 复用 Control 族 `CtlStunOne`**（同一 `CardScript.Stun`/`AddTraitSilently(100)`/重施加广播语义） |
| 计数（`B492ATOM`） | executions/applied/declined/drift | + `stunned`（成功施加次数）、`steps`（实际执行的原子步数）；单原子关键词路语义不变 |

**v2 只开放一个封闭组合形状**（`TryCompileTacticAtomPlan`）：战术卡 `cardType=20`、`targeted=1`、hasActive/Alt=0；truth 恰 1 条 normal ability：trigger0 ThisCardPlayed、tv0/priority0/abilityContext0/rac0、acting/target/board/multiCount criteria 全缺省；恰 **2 条 logic**：
- `logic[0]` ca10 FixedDamage：`targetCriteria` 恰 `{targetsAffected=30}`（点定目标）、其余维度全 0/空；damage `{min==max>0, damageType0, valueOptions0}`；pa/fm/chance/caster=0、multiplier 缺省、heal/buff/handBuff/manaBuff/summon 全中性。
- `logic[1]` ca130 Stun：`targetCriteria` 恰 `{targetsAffected=30}`；damage 缺省或同型正固定值（休眠缓冲，仅入闸）；其余载荷全中性。

运行期投影闸 `AtomTacticRuntimeProjectionWhy`：`CardDef` 非部队且 `CardType==20`；`TriggerAbilityRowsOf(0)` 恰 2 行 `{Ab0,Lg0,Ca10,Pa0}` + `{Ab0,Lg1,Ca130,Pa0}`；`AbilityDamageAt(0,0)` 与 FixedDamage 行一致；若 truth stun 行带正缓冲值则 `AbilityDamageAt(0,1)` 也须一致；`AbilityBuffsOf(card)` 为空。不符 ⇒ `OwnerAuditKit.Drift` 并整条回落既有链/旧路。

执行 `TryExecuteStructuredAtomTactic`：`executions+1` → 逐步骤 `steps+1`：
1. FixedDamage：`RunStructuredDamageHealWave3Row(ctx, owner, carrier:null, step.Wave3, chosen, actingCard:null, by:"原子引擎[FixedDamage]·<卡>·step0")` → 唯一 `RuleCore.Hurt`；命中 `applied+=hits`。
2. Stun：`CtlStunOne(ctx, chosen, by:"原子引擎[Stun]·<卡>·step1", source=卡名)`；成功 `stunned+=1`。目标已被步骤0打死/不在场/免疫等 ⇒ 不施加。
- 全部步骤结算完 `fired=damageHits+stunHits`；`fired==0` 才 `declined+1`；日志含每步一行 + 最终汇总行 `原子引擎[FixedDamage+Stun]·<卡>·tactic`。
- **顺序照 truth 行序**：先伤害、后眩晕。因此致命伤害先打死目标，随后 Stun 对已不在场目标自然不施加（ASSERT EDGE 实测）。

接线（唯一新追加）：`StructuredAbility_DamageHeal.cs` 的 `RunTacticBodyOpsWithDamageHealOwner` 函数体首加
`int atomTacticFired; if (TryExecuteStructuredAtomTactic(ctx, p, card, chosen, out atomTacticFired)) return;`
（+注释共 3 行）。该函数位于战术正文既有结构化链末端、旧 `ResolveOps` 之前；不归原子引擎管的卡返回 false，原链逐字继续。既有 DamageHeal/波3/Wave4/Control 的表、执行体、计数、断言未改。v1 的 RuleCore/Pilot 接线未动。

**明确不收**：BL73 Malicious Volleys（stun 行 truth 目标 ta90 enemyUnits/minions，不是同一 ta30 点定目标）；GOF30 Attack Squig、GOF52 Toxic Bonfire（logic 带 buff/summon 兄弟载荷）；其余单行/多行战术（BL50/BL42/AM53/GOF60/DA24/AM67/UM72 等）仍归各自既有 owner/旧路。全真卡池扫描，战术原子形状命中恰 **2** 张（AM42、ASH45）。

## 三、证据（全部落盘）

| 证据 | 结果 | 位置 |
| --- | --- | --- |
| ownerprobe 新断言 | `B493_AtomCompose_Assert` **43/0/0** rc=0；首跑 42/1 唯一红为断言期望文案（执行体打「获得 trait stun(100)」，断言找「已眩晕」），改断言期望后一次绿，产品零返工 | `_tmp_view/s493_atoms/ownerprobe_all.out` |
| ownerprobe 全量 | rc=0 green=**19** total=19；B493、B492 baseline MATCH；旧 18 张全绿 | 同上（stderr 0 B） |
| **Unity Editor 权威 L1** | `B493_AtomCompose_Assert.Run` rc=0，`[B493ATOMCOMPOSE] PASS=43 FAIL=0 GAP=0 TOTAL=43` | `_tmp_view/s493_atoms/unity/B493_AtomCompose_Assert_run1.log`（51,906,173 B） |
| **全量回归** | `RuleEngineTest.Run` rc=0，`RE === 结束：17368/17368 全过 ✅ ===` | `_tmp_view/s493_atoms/unity/RuleEngineTest_final.log`（220,216,696 B） |
| 台账校验 | `check_ledger.py` PASS 28；`--verify-hashes` PASS errors=0 warnings=12 passed=29 | `_tmp_view/s493_atoms/check_ledger.out`、`verify_hashes.out` |

`B493_AtomCompose_Assert`（15,393 B，md5 `f7b996848e78f6649e45017d807516fb`）覆盖：

- **DATA**：扫描全真卡池，战术原子形状命中恰 `AM42,ASH45`；两卡计划 `Lane=tactic_body`、`Atom=FixedDamage+Stun`、`TriggerNumber=0`、`Keyword=null`，`StepKinds=[FixedDamage, Stun]`，`StepAmounts` ASH45=`[3,0]`、AM42=`[2,0]`；战术卡不走关键词入口、部队卡 AM32 不走战术入口；drift=0。
- **POS（真 `RuleCore.PlayCard` 从手牌打出真战术卡）**：
  - ASH45 对 5 血敌方假随从槽 0：`PlayCard` 码 OK；目标 hp **5→2** 存活；`Has("stun")=true ∧ IsStunned=true`；能量 20→17（付 3 费）；计数 `exec=1 steps=2 applied=1 stunned=1 declined=0 drift=0`；日志顺序 step0 固定值 3 → step1 `获得 trait stun(100)` → 汇总行。
  - AM42 对敌方督军槽 4：码 OK；敌督军 hp **30→28** 存活；督军被施加 stun 且 `IsStunned=true`；计数 `exec=1 steps=2 applied=1 stunned=1 declined=0 drift=0`；三步日志齐全。
- **EDGE**：
  - ASH45 对 3 血假随从（致命）：先 FixedDamage 3 点打死（hp≤0、非存活）；随后 Stun 步骤对已不在场目标不施加（`Has("stun")=false`）；计数 `exec=1 steps=2 applied=1 stunned=0 declined=0 drift=0`；step1 尝试日志存在。
  - `StructuredAtomTryExecuteTacticForTest(ASH45, chosen=null)`：认领但 `fired=0`；`exec=1 steps=2 applied=0 stunned=0 declined=1`；目标 hp 不变、无 stun、随机游标不动。
- **NEG**：BL73、GOF30、GOF52、BL50、BL42、AM53、GOF60、DA24、AM67、UM72 均不被战术原子认领且非关键词计划；直接入口传 BL73 / GOF30 → false、零计数、零随机、目标 hp 不变且无 stun。

## 四、改动清单 / 哈希

| 文件 | 本轮改动 | 最终 md5 / 大小 |
| --- | --- | --- |
| `Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_AtomEngine.cs` | v1→v2：`StructuredAtomStep` + `Steps` 列表；计数加 stunned/steps；`TryCompileTacticAtomPlan` / `AtomChosenTa30Why` / `AtomLogicCoreNeutral` / `AtomTacticRuntimeProjectionWhy`；`TryExecuteStructuredAtomTactic` + ForTest 门；v1 关键词路保持 | `8456b297ae0b364d60f20f299a676509` · 37,812 B |
| `Unity/MyGame/Assets/RuleEngine/Editor/B493_AtomCompose_Assert.cs`（新 + `.meta`） | 43 条组合断言 | `f7b996848e78f6649e45017d807516fb` · 15,393 B |
| `Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_DamageHeal.cs` | 仅 `RunTacticBodyOpsWithDamageHealOwner` 顶部追加原子战术入口调用 | `9a3837c0c83d56b1ae32cd70ab35816d` |
| `Unity/工具/ownerprobe/ownerprobe.csproj` / `Program.cs` / `README.md` | 纳入 B493；登记基线 43/0/0；README §2 加一行 | Program.cs `bdd7b696acfc9df729cc71a9cddeb671` |
| 台账 `ability_rows_v50.tsv` / `evidence_index.tsv` / `progress_summary.md` | 4 行→已实现(Editor绿)、owner=atom_combo_damage_stun；新增 EV-493-COMPOSE-ASSERT/COMPOSE-OWNERPROBE/RULEENGINE-FULL/SRC-ATOM/SRC-COMPOSE-ASSERT/COMPOSE-HOOK 六条；EV-484-OWNERPROBE-PROGRAM 刷新并注明【493更新】；progress 重生成 | ability_rows `ac739581cfdad0c2d42190940c39f901`；evidence `01025575182c922fa320bb9b186a498d`；progress `421eba023f3bd4d684956b68b392174c` |
| 会话491/492 未提交改动 | 全部保留在工作区，未动其内容（仅本轮对 AtomEngine/DamageHeal 演进） | — |

落账脚本：`_tmp_view/s493_atoms/update_ledger_s493.py`（幂等）。未 commit/push（未下达收尾口令）。`_tmp_view/player` 验证 Player DLL 仍会话491 的 `0b4d3f70…`，不含原子引擎 v1/v2；本轮未重建。

## 五、未完成 / 风险

1. **仅 Editor L1**：ASH45/AM42 的 4 行没有 Player 定向/自然命中、没有原版动态对拍；批验收/用户核销仍 0。新组合的真实 UI 点选、手续费/目标合法性、表现层眩晕动画/状态框均未验（Editor 断言只走引擎 PlayCard 入口）。
2. **组合仅一个封闭形状**：只有「targeted 战术 · 恰 2 logic · ta30 点定同一目标 · FixedDamage 固定点伤 → Stun」这一种。多目标 Stun（BL73 ta90）、带 buff/summon 兄弟载荷的 GOF30/GOF52、3 条以上 logic、条件/随机/多段伤害、其它第二个原子（AddStats/Heal/Draw…）都未入引擎；仍是「骨架 + 两原子 + 单组合范式」，不是通用组合语言已完工。
3. **Stun 语义复用边界**：本原子 Stun 只对 `chosen` 单目标调用既有 `CtlStunOne`（含 unstunnable 免疫、已眩晕重施加、IsUnitInPlay 闸）；它的行为受既有 Control 族实现约束，未新读原版 ca130 反编译做二次审计（沿用 Control owner 已落账证据）。truth stun 行缓冲 damage 只入形状闸与投影核对，未施放伤害（断言 3 血目标只掉 3 点不是 6 点，5 血目标只掉 3 点）。
4. **会话491 两件仍挂账**：GOF79 负向真 Player 未被 owner 认领（结果仍对）；AI 先手时新上场单位下一回合仍 Exhausted（疑似既有引擎就绪问题）。未在本轮处理。
5. **旧任务线未动**：复刻外壳、离线版 `E:\warpforge` 暂停、OFF/LONG 永不核销、`OFF-235` 已取消、B00-I001 open、B09-I001 pending。`LONG-01` 下次 PC 打包按原规则重打。

## 六、下一步建议

1. 想验证「可组合」的扩展性：在不改原子代码的前提下，给 `StructuredAtomStep` 增加第三种原子（例如 AddStats 复用 `ScbApplyAddStats`），让同一战术模板出现三行组合；或把 Stun 目标解析扩到 ta90（BL73）——每扩一种都先写封闭形状 + Editor 正/负/边界断言。
2. 动态证据：重建 Player 后给会话491 的 `BattleDirectedFixture` 加「真打 ASH45/AM42 → 观察 hp/眩晕」场景，别用自然局冒充定向。
3. 账务：新组合仍只记已实现(Editor绿)；用户说收尾才 commit/push（失败只试一次）。
