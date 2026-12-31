# 会话492（2026-12-31）· 长期方向试点：可组合原子执行器 + 通用表驱动 v1（FixedDamage 形状驱动，不认卡号）· 7 行 Editor 绿

> 用户「继续推进，最好达成『长期方向：可组合原子 + 通用表驱动，而不是每卡新 owner』的目标」。
> 真相源：本报告 → `_tmp_view/s492_atoms/`（聚类脚本/产出、Unity 两份日志、ownerprobe 输出、落账脚本）。
> **一句话：没有再写一个「一族/一卡一个类」的 owner，而是新写了一个按 truth 形状认领、由绑定表声明触发器的通用原子引擎 v1（只含 FixedDamage 一个原子）；它一次收编 7 张此前未开工的单行卡（AM6/AM29/AM32/EC5/GSC11/SOR21/SOR32），已实现(Editor绿) 428→435/1814=23.98%。仅 Editor L1 + ownerprobe，未构建 Player、未做 Player 定向/动态对拍；批验收 0、用户核销 0。**

## 一、结果

| 指标 | 本轮后 | 说明 |
| --- | --- | --- |
| 已实现(Editor绿) | **435 / 1814 = 23.98%** | 会话490末 428；本轮 +7 全部官方行；active 36 / normal 399 |
| 未开工(待批) | 1369 | 75.47% |
| 免测(证据) / GAP登记 | 10 / 0 | 未动 |
| 官方1129卡口径 | 全行绿 **267** / 部分 127 / 全未开工 641 / 免测 85 / GAP 0 | 本轮 +7 张由「部分/全未」成为全行绿（各卡本就只此 1 行 truth）；仍只算实现级 |
| 批验收（代理） / 用户核销 | **0 行/0 卡 · 0 条** | 新增 7 行仅 Editor L1 实现级 |
| issues | 仍 11 条 | 未新增/未关闭；会话491 两条观察仍挂账（§六） |

本轮新增 7 行（全部 `B02_damage_heal`，`current_owner=atom_fixed_damage`）：

| row_uid | 卡 | 关键字/触发 | 原子载荷 | 目标（truth） |
| --- | --- | --- | --- | --- |
| `AM6\|normal\|0\|0` | Ratling | regiment / 301 | 固定 1 伤 | 敌方随从（无督军）、cond220 excl、maxTargets1 |
| `AM29\|normal\|0\|0` | Hydra | regiment / 301 | 固定 4 伤 | 敌方督军或随从且 traitsFilter=390 flying、maxTargets1 |
| `AM32\|normal\|0\|0` | Leman Russ Tank | regiment / 301 | 固定 2 伤 | 敌方督军/随从/残骸、cond220 excl、maxTargets1 |
| `EC5\|normal\|0\|0` | Tormentor | ecstasy / 715 | 固定 3 伤 | 敌方督军/随从/残骸、cond220 excl、maxTargets1 |
| `GSC11\|normal\|0\|0` | Neophyte Heavy | ambush / 670 | 固定 2 伤 | 敌方督军/随从/残骸、cond220 excl、maxTargets1 |
| `SOR21\|normal\|0\|0` | Death Cult Assassin | penitence(Rage) / 130 | 固定 2 伤 | 敌方督军/随从/残骸、cond220 excl、maxTargets1 |
| `SOR32\|normal\|0\|0` | Mortifier | penitence(Rage) / 130 | 固定 2 伤 | 仅敌方督军（includeHero=1、includeMinions 缺省 0） |

## 二、为什么这是朝「可组合原子 + 通用表驱动」而不是又一个 per-card owner

| 维度 | 会话469–486 的多数 owner | 本轮 原子引擎 v1 |
| --- | --- | --- |
| 认领依据 | 按 card.Id 白名单入表（一行卡一组常量快照） | **不读卡号**；只读 live truth DTO + CardDef 投影，逐格校验一个封闭形状 |
| 新增一张同形卡 | 改表/加快照/改断言 | **零代码零改表**：数据形状命中即自动归原子处理（真卡池扫描现为恰 7 张，见断言 DATA.scan） |
| 触发器 | 写进每个 owner | 独立的 `_atomTriggerBindings` 表（keyword ↔ trigger 号，4 项），原子不认识触发器 |
| 效果 | 每个 owner 自带执行体 | 原子只描述「谁受伤、几点」；选靶/扣血复用既有唯一实现（波3 解算器 + `RuleCore.Hurt`），不复制第二套公式 |
| 扩展方式 | 新族/新卡 → 新文件 | 加新**原子种类**（AddStats/Heal/Stun/Draw…）或把多个原子按 truth logic 行序组合成 plan；不是加卡类 |

**如实边界**：v1 只有 1 个原子（FixedDamage），目前处理的 7 张都是「整卡单 ability 单 logic」的固定点伤行，**多原子有序组合还没有落第一张卡**。本轮交付的是：原子契约/形状编译器/绑定表/执行与计数/断言范式，以及第一个被验证可用的原子。它是「可组合」的骨架 + 单原子量产，不等于组合引擎已完工。

## 三、v1 架构（实现即规范；`Core/StructuredAbility_AtomEngine.cs`，23,132 B）

1. **绑定表 `_atomTriggerBindings`**（只登记原版中经 `FireTriggerAt` 发关键词、且触发点已在引擎里的四个；按 trigger 升序）：
   - `penitence → 130 Rage`：`Hurt` 真掉血且未死时 `FireTriggerOnBoard(ctx,u,"penitence")`；doubleRage 同拍再发一次。
   - `regiment → 301`：`EffectResolver.FireMobOrRegimentOnSameSide` 在己方单位攻击后对同侧其它 Regiment 单位 `FireTriggerAt(kw="regiment")`。
   - `ambush → 670`：`DeclareAttack`/揭示处 `FireTriggerAt(kw="ambush")`。
   - `ecstasy → 715`：`CheckEcstasyCrossing` 跨狂喜阈值时 `FireTriggerOnBoard(ctx,u,"ecstasy")`。
   - 未登记关键字/触发号（UseFaith605、UnitReceivesMarkOfChaos510、Rally0、Strike580…）本引擎一律不认领。
2. **形状编译 `TryCompileStructuredAtomPlan(card, out plan)`**：只凭 `CardAbilitiesTruth.Find(card.Id)` + `CardDef`，不读台账/不读卡号白名单。
   - 整卡：truth `abilities.Length==1`、`logic.Length==1`；`cardType==0` 部队；`hasActiveAbility==0`、`hasAlternativeAbility==0`、`targeted==0`。
   - ability：`trigger` ∈ 绑定表、`triggerValue==0`、`priority==0`、`abilityContext==40 InPlayOrDying`、`randomAbilityChoice==0`；`actingCardCriteria/targetCriteria/boardCriteria/multiCountCriteria` 全缺省（`TruthCriteriaAbsent`）。
   - logic：`chosenAbility==10`、`playersAffected==0`、`furtherMultiplier==0`、`chanceOfHappening==0`、`checkIfCasterInPlay==0`、`multiplier` 缺省；`heal/buff/handBuff/manaBuff/summon` 全中性（复用 `PilotTruth*Neutral`；⛔ 不施放休眠残值）。
   - damage：`minDamage==maxDamage>0`、`damageType==0`、`valueOptions==0`（固定点伤、无随机）。
   - targetCriteria：`targetsAffected==10`；**仅敌方** `enemyUnits==1 ∧ friendlyUnits==0`；`includeHero/includeMinions/includeRemnants ∈ {0,1}` 且至少一个为 1；`traitsFilter ≥ 0` 可带（include 型；AM29=390 flying）；`conditionsFilter/excludeCondition` 仅 `(0,0)` 或 `(220,1)`；`maxTargets ∈ {0,1}` 且 `targetSelectMethod==0`；其余 36 格维度、两张引用数组、board-only 标量、countCriteria 必须全 0/空。
   - 任一格不符 ⇒ 直接 false（非目标形状不是 drift）。**真卡池当前命中恰 7 张**（断言扫描全池确认；SOR8、SOR27、AM25、AM31、AM37、EC7、EC25、GSC9、GSC20、GSC25、GSC28、GOF66、GOF79、SW5、SOR15、SOR26 等全部不认领）。
3. **运行期投影闸 `AtomRuntimeProjectionWhy`**：`CardDef.IsUnit ∧ CardType==0`；`TriggerAbilityRowsOf(trigger)` 恰 1 行 `{Ab0,Lg0,TriggerValue0,Ca10,Pa0}`；`AbilityDamageAt(0,0)=={Min==max,Max==max,Type0,ValueOptions0}`；`CardDatabase.AbilityBuffsOf(card)` 为空。不符 ⇒ `OwnerAuditKit.Drift(reason)` 记漂移并整条回落旧路。
4. **执行（复用唯一原语）**：`TryExecuteStructuredAtomKeyword` 由 truth 现编一份 `StructuredDamageHealWave3Plan` 只读视图（Row 数值来自 truth，Logic 直接用 truth LogicDto），调用既有 `RunStructuredDamageHealWave3Row(ctx, owner, carrier, plan.Wave3, chosen, actingCard: carrier, by: "原子引擎[FixedDamage]·<卡>·<kw>")`。该执行体内部走既有 `ResolveStructuredDamageHealWave3Targets`（`TargetCriteriaEval.Matches` 全 36 格 + cond220 + unitsInPlay 追加序 + maxTargets 随机裁剪）与唯一 `RuleCore.Hurt`。本原子**不改**波3 的表/计数/断言，也不走波3 owner 入口，因此波3 计数不被挪用。
5. **计数**（`OwnerAuditKit` tag `B492ATOM`，卡 id `"*"` 表示跨卡通用）：`executions`（认领并进入执行体）/`applied`（Hurt 命中目标次数）/`declined`（认领但 0 目标）/`drift`。`by` 日志两次：波3 执行体一行（固定值 N）+ 原子引擎一行（trigger→ca10 固定 N 点）。
6. **接线（只追加）**：
   - `RuleCore.cs` `FireTriggerAt` 两处 OR 链尾各加 `|| StructuredAtomHandlesKeyword(ctx, u, keyword, chosen)`：① `:12883` 早闸；② `:12982` `structuredPilotOwned`。命中 ⇒ `structuredPilotOwned=true`，旧 `ResolveOps` 同拍不跑。
   - `StructuredAbilityPilot.cs` `ExecuteStructuredPilotKeyword` 末尾：既有 owner 全未命中后 `TryExecuteStructuredAtomKeyword`。已被既有 owner 认领的行轮不到本引擎；本引擎只吃旧链返回 0 且形状命中者。
   - 未改任何既有 owner 表/计数/断言/truth/旧正文路径。

## 四、证据（全部已落盘）

| 证据 | 结果 | 位置 |
| --- | --- | --- |
| ownerprobe 快测（新增断言） | **125 pass / 0 fail / 0 gap** rc=0；首跑 120/5 全是断言期望日志文案写错（执行体打「固定值 N」，断言找「固定 N 点」），产品零改动改断言后一次绿 | `_tmp_view/s492_atoms/` 过程；最终见下 |
| ownerprobe 全量（18 张） | `--brief all` rc=0 green=**18** red=0 err=0 total=18；B492 baseline MATCH；旧 17 张全绿（Gof79 209、Unstable81 271、Pray655 300） | `_tmp_view/s492_atoms/ownerprobe_all.out`（4,922 B，stderr 0 B） |
| **Unity Editor 权威 L1** | `B492_AtomEngine_Assert.Run` rc=0，`[B492ATOM] PASS=125 FAIL=0 GAP=0 TOTAL=125`，FAIL 行 0；一次绿 | `_tmp_view/s492_atoms/unity/B492_AtomEngine_Assert_run1.log`（51,931,469 B） |
| **全量回归** | `RuleEngineTest.Run` rc=0，`RE === 结束：17368/17368 全过 ✅ ===`（与 486 基线同数，零回归） | `_tmp_view/s492_atoms/unity/RuleEngineTest_final.log`（220,216,701 B） |
| 台账校验 | `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=11 passed=29（旧基线工作树漂移预期：Player DLL×5、旧源码基线×6；EV-484-OWNERPROBE-PROGRAM 因本轮登记基线已刷新哈希并注明） | `_tmp_view/s492_atoms/check_ledger.out`、`verify_hashes.out` |

断言覆盖（`Editor/B492_AtomEngine_Assert.cs`，24,520 B，125 条）：

- **DATA**：绑定表 4 项/关键字→触发号/未登记返回 -1；扫描全真卡池形状命中恰 7 张且 id 列表精确相等、各卡 关键字/触发号/伤害值快照；各卡错关键字不认领；邻形卡不认领；SOR8 明确不认领；错关键字直接入口 false/零计数/零随机。
- **POS（7 张真卡全过）**：AM6 真 `FireTriggerAtForTest(...,"regiment")` → 敌方两假随从其一 5→4、总血恰减 1、督军 0；AM32 → 总血恰减 2 且仅 1 目标；AM29 → 真卡 AM34 Valkyrie(flying, hp8) 8→4、非 flying 假随从与督军 0 伤；EC5 → **真实受击 2 点**（3→1 越过狂喜阈值）由引擎自动触发 ecstasy → 敌方总血恰减 3；GSC11 真触发 ambush → 恰减 2；SOR21 → **真实受击 1 点**（4→3 存活）自动触发 penitence → 敌方总血恰减 2；SOR32 → 真实受击 1 点（7→6）→ 敌督军 30→28、敌随从 0 伤。每例计数 `exec=1 applied=1 declined=0 drift=0`、日志含 `原子引擎[FixedDamage]·<卡>·<关键字>` 且「固定值 N」。总伤害恰等 truth 值 ⇒ 同时证明旧路没有同拍双跑。
- **EDGE**：AM29 敌方无 flying → `exec=1 applied=0 declined=1`、零伤害；AM6 敌方仅督军 → declined=1、零伤害；AM6 敌方三随从 → 只 1 个掉 1；非形状卡 GOF66 / 同触发非原子形状 SOR27 直接入口 → false、零计数；无归属孤儿载体 → false、零计数、随机游标不动；SOR32 受 0 点伤害（dealt=0）→ 引擎不触发 penitence、原子计数 0。

## 五、改动清单

| 文件 | 改动 |
| --- | --- |
| `Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_AtomEngine.cs`（新 + `.meta`） | 原子引擎 v1 全部实现；md5 `b1d97ac479de528d07129c999f5e4818`，23,132 B |
| `Unity/MyGame/Assets/RuleEngine/Editor/B492_AtomEngine_Assert.cs`（新 + `.meta`） | B492ATOM 断言；md5 `139ebed50b927d130c581a378ff9008a`，24,520 B |
| `Unity/MyGame/Assets/RuleEngine/Core/RuleCore.cs` | 仅两处 OR 链尾追加原子所有权调用；md5 `25e4540fc5a39222de25b032366c8066` |
| `Unity/MyGame/Assets/RuleEngine/Core/StructuredAbilityPilot.cs` | `ExecuteStructuredPilotKeyword` 末尾既有 owner 未命中后调用原子引擎；md5 `695c624ac962f0070f5332071ec96d7d` |
| `Unity/工具/ownerprobe/ownerprobe.csproj` / `Program.cs` / `README.md` | 登记新断言与 Unity 对齐基线 125/0/0；README §2 加一行。Program.cs md5 `f9f78eeca65786843fbe37e0a7e7ff7a` |
| 台账 `ability_rows_v50.tsv` / `evidence_index.tsv` / `progress_summary.md` | 7 行状态→已实现(Editor绿)、owner=atom_fixed_damage、证据 EV-492-ATOM-ASSERT/OWNERPROBE/RULEENGINE-FULL/SRC-ATOM/SRC-ASSERT/HOOKS；EV-484-OWNERPROBE-PROGRAM 刷新至最终文件；progress 重新生成。`check_ledger` PASS |
| 会话491遗留未提交改动 | `BattleAutoDrive.cs` + `BattleDirectedFixture.cs/.meta`、会话491报告/交接、490后续指针仍在工作区未动 |

未 commit/push（未下达收尾口令）。`_tmp_view/player` 的验证 Player DLL 仍是会话491 的 `0b4d3f70…`，**不含本轮原子引擎**（本轮未重建 Player）；`LONG-01` 下次 PC 打包仍按原规则重打。

## 六、未完成 / 风险（不要误读为已解决）

1. **仅 Editor L1**：7 行没有 Player 定向/自然命中证据，没有原版动态对拍；批验收/用户核销仍 0。Player 要跑原子需重建并给 `WF_AUTODRIVE_TEST_FIXTURE` 加对应场景（如真打出/真受伤触发），本轮未做。
2. **可组合尚未实证**：v1 只有单原子 FixedDamage 且只收「整卡 1 ability 1 logic、仅敌方 ta10、无随机固定伤、ctx40 关键词触发」的封闭形状。多原子有序组合（一张卡多行 logic 的原子序列、兄弟行、ability 级 criteria、数值触发通道、非伤害原子）还没有第一张卡落地，也没有对应公共测试；下一步建议优先做第二个原子（如 AddStats/Heal/Stun 之一）并在同一 plan 列表里按 truth 行序组合一张多行卡，而不是回到 per-card 文件。
3. **SOR8 Arco-flagellant（同 trigger130，truth 目标 friendly+enemy 含自身）v1 明确不收**：自伤可能再次触发 Rage，是否递归/如何终止需原版动态证据；它仍 pending 归旧路。
4. **UseFaith605（SOR12/SOR36 等）、UnitReceivesMarkOfChaos510（BL3/BL69）、Strike等其它触发不在 v1 绑定表**；若未来扩展绑定表，须逐触发核对真实触发点与 abilityContext 语义后再登记。
5. **通用形状的风险控制**：没有 per-card canon 快照；安全性来自 DTO 逐格封闭校验 + 运行期投影闸 + 真卡池扫描恰 7 张的断言。若 truth 更新使更多卡命中，它们会自动进入本引擎 —— 断言 `data.scan.exact7` 会先红，提示复核；这是设计取舍（以形状换免改表），不是遗漏。
6. **会话491 两件未钉**：GOF79 负向真 Player 未被 owner 认领（结果仍对，需 owner 内只读探针）；AI 先手时新上场单位下一回合仍 Exhausted（疑似既有引擎就绪问题，需先分辨夹具推进差异还是真实缺陷）。它们不在本轮范围，仍挂交接491。
7. 验收债务、旧任务线（复刻外壳、离线版 `E:\warpforge` 暂停、OFF/LONG 永不核销、`OFF-235` 已取消、`B00-I001` open、`B09-I001` pending）均未动。
