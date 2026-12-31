# 会话495（2026-12-31）· 两件挂账收口（GOF79 负向归因 · AI 先手就绪=夹具缺口）+ 原子引擎 v4：AddStats 扩 ca30 buffOthers 友方增益（TL44／GOF98／AM74 三卡 6 行 Editor 绿）+ v2 战术原子真 Player 定向命中

> 🔴 **【续】用户「继续」后的最终状态见 `报告/会话495续_原子引擎v5_EC7与BL73_v4定向动态证据_1231.md`**：原子引擎 v5 落 EC7＋BL73 共 3 行 → 进度 **453／1814＝24.97%**（全行绿卡 278）；v4 三张 TL44／GOF98／AM74 真 Player L2 定向命中；最终 Player DLL `01161f385d3fef22ef44d4eb72cf1825`。本文件为会话495第一段（450 时点）快照，保留有效证据与细节。
>
> 用户「按照你的建议执行」＝ ① 先钉会话491 两挂账（只读探针，不改判据）→ ② 原子引擎继续扩能 → ③ 补原子引擎的 Player 定向动态证据。
> 本报告是会话495第一段结果正本；证据目录 `_tmp_view/s495_atoms/`（主对话日志／落账脚本／ownerprobe）、`_tmp_view/s495_agents/gof79|exhaust|atom_triage|atom_v4|atom_fixture/`（子代理报告与只读分析）。
> 未 commit／push（用户未说收尾）；工作区改动见 §六。

## 一、结果一页

| 项目 | 本轮后 | 说明 |
| --- | --- | --- |
| 战斗引擎进度 | 已实现(Editor绿) **450／1814 = 24.81%** | 会话494末 444；本轮 +6＝TL44 2 行 + GOF98 2 行 + AM74 2 行；单原子/组合 owner 标签 `atom_addstats_buffothers`（lane `tactic_body_buffothers`） |
| 未开工／免测／GAP | 1354（74.64%）／10／0 | 官方全行绿卡 273→**276**；部分实现 127；全未开工 635→632；免测 85 |
| 验收／核销 | 批验收（代理）**0 行／0 卡**；用户核销 **0 条** | 新 6 行仅 Editor L1 实现级；L2 定向读数不改进度分子 |
| Unity 权威 B495 | **191／0／0** 一次绿 | `_tmp_view/s495_atoms/unity/B495_AtomBuffOthers_Assert_run1.log`（52,316,212 B，行 584753 汇总） |
| 回归断言 | B492 125／0／0 · B493 43／0／0 · B494 87／0／0 原断言未改仍绿 | ownerprobe 与 Unity 均同值 |
| ownerprobe 全量 | `--brief all` rc=0，green=**21** red=0 err=0 total=21，stderr 0 B | `_tmp_view/s495_atoms/ownerprobe_all.out`；B495 191 已登记 Program.cs Baselines 并 MATCH unity |
| 全量 RuleEngineTest | **17368／17368 全过** | `_tmp_view/s495_atoms/unity/RuleEngineTest_final.log`（220,217,364 B，行 2425749）＝ EV-495-RULEENGINE-FULL |
| 台账 | `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=15 passed=29 | 15 条警告均为基线后工作树漂移预期（含旧 EV-494-SRC-ATOM 已被 v4 演进；最终树见 EV-495-SRC-ATOM）；冻结证据 191／191 哈希一致 |
| issues | 仍 11 条未增未关 | 会话491 两观察本轮均定性，不分配 issue 号（见 §二／§三） |

## 二、挂账① GOF79 负向「owner 未认领」= 已钉死，非缺陷，不改产品

**结论**：负向场景（场上无己方 Beast）结果正确（攻击力仍 3、没有 +1），且这正是原版语义——能力**未触发**而不是「触发了但不执行」。旧入队前棋盘闸已经先拒绝，结构化 owner 根本没被调用，所以 exec／applied／declined／drift 全 0 是正确记账；**不是 owner 判错、不需要改产品**。

机制链（只读诊断子代理 + 主对话代码复核）：
1. `RuleCore.FireTriggerAt`（`Core/RuleCore.cs:12907-12913` 先发表现信号／日志）→ `:12982-12984` 把 `structuredPilotOwned=true` 封进 `body`，但 `:13029-13034` 调 `EnqueueAbility` 时 `abilityTrigger = AbilityFamilyGateIsActive(...) ? null : _kwTriggerName`；GOF79 的 trigger0 不属 active 家族 ⇒ 传入 `"ThisCardPlayed"`。
2. `ActionPump.cs:508-526 → AbilityLevelCriteriaAllows:901 → BoardLevelCriteriaAllows:1647 → CountEval.MeetsBoardCriteria`：运行期 count 行 `{friendlyUnits=1, includeMinions=1, keywordFilter=35, triggerIf=2, referenceValue=1}`；GOF79 自身 `KeywordId=5`（不是 Beast）且 `includeSelf=0`，候选仅督军也不满足 ⇒ count=0 → `CountEval.cs:378` 的 `0 >= 1` 为 false → 不入队。
3. 真正执行入口 `StructuredAbilityPilot.cs:309 → TryExecuteStructuredGof79Keyword` 从未运行 ⇒ 计数全 0、无 `结构化Gof79` 日志；旧 RALLY 正文近似路也没有加属性，终值 attack=3 正确。
4. 事后 `diagReadOnly handlesKeywordForTestNow=True`：`TruthAbilityGate` 给的是 **Reject**（`Decidable = Verdict != Unsupported` 见 `TruthAbilityGate.cs:100`），不是 Pass；GOF79 不是 Beast，`includeSelf=0` 也排除自身。POS 则因 SW5 Hunting Wolf 已在场（keywordId=35）闸为 Pass、入队、结构化 owner 执行 Attack 3→4、exec=1 applied=1（会话491 S491c_GOF79_POS）。
5. 原版：`d:/2/tools/decomp_full/BoardAnalysis__MeetsCriteria.c:101-128` count=0、ref=1、triggerIf=2 ⇒ 确定 false；`CardAbility__CanTriggerAbility.c:130-141` board 假返回 0；`RawCardScript__TriggerAbilities.c:207-232` 只有非 0 才进 TriggerAbility。**无 Beast＝未触发（不进 PlayAbility）**。我们入队前的 E6「触发 RALLY」是既有表现信号先发，属观感/日志层面，不是规则偏差；本会话不改。

主对话复现（重建 Player 含原子 v1–v3，DLL md5 `e3c851b2dd5430f360c30c02df9c3168`）：
- `_tmp_view/s495_atoms/player/logs/S495a_GOF79_NEG.log`：`GOF79_RESULT playCode=0 landedSlot=3 attack=3 rangedAttack=1 health=3/3 countersAfter[exec=0 applied=0 declined=0 drift=0]`；`diagReadOnly ownsForTest=True handlesKeywordForTestNow=True`；本轮新采日志同现 `[ActionQueue] **不触发**「Beast Snagga Boy·rally」—— ability 级触发条件 **不满足**（trigger=ThisCardPlayed）`（2 次，含后续自然回合同名触发）。与 s491 结论一致。
- 处理：**关闭为已解释，不改 RuleCore／ActionPump／TruthAbilityGate／CountEval，不改 B485 断言**（`B485_Gof79_Assert.cs:428-444` 已写首张 NEG 后 Exec0/Declined0）。可选只读探针 `_tmp_view/s495_agents/gof79/probe_optional.diff` 未应用（静态＋日志已足够）。报告：`_tmp_view/s495_agents/gof79/REPORT.md`。

## 三、挂账② AI 先手时新单位下一回合仍 Exhausted = 夹具／自动驱动人为差异，非引擎就绪缺陷；已修测试夹具

**结论**：生产产品路径（`Update→DriveAiTurn`／`AiEndTurnSoon`）安全；缺口在测试夹具调用的 `BattleDriver.SimulateAiTurn` 少了生产 AI 交回合那一拍的 `ResetClock()`，导致本机座位新回合的回合初延迟相位（抽牌／turn_start／`RefreshForNewTurn` 解疲劳）从未补跑。⛔ 未放宽 Exhausted／SummonSickness 判据，未改 `SimulateAiTurn` 本体，未改任何产品规则。

机制（`_tmp_view/s495_agents/exhaust/REPORT.md`）：
- 部署 `RuleCore.cs:3783` 置 `SummonSickness=true` → `RecomputeActAndAttack:3651-3654` 写 `Exhausted=true`；只有 `UnitState.RefreshForNewTurn:1736-1753` 清它，仅在 `RuleCore.BeginTurnTail:2121-2129` 对行动方单位调用。
- 本机人类回合在 Player 里 `TurnDrawDeferralEnabled=true`；`PrepareTurnDrawDeferral` 置 `DeferTurnDraw=true, DeferSeat=_me`；`RuleCore.cs:1964-1975` 判 `ShouldDeferTurnDraw` 后只置 `PendingTurnDraw=true` 并 return，不跑 BeginTurnTail。唯一补跑＝ `ResolvePendingTurnDraw:2376-2400`，兜底在 `EndTurnCore:2419`（对本机来说晚一拍）。
- 生产 `DriveAiTurn:19149-19151`／`AiEndTurnSoon:35110-35112` 成对 `EndTurnAndAdvance; ResetClock(); RefreshAll();`；`ResetClock:14611-14628 → HoldForTurnHeadsUp` 排 1.5 s 回调 → `ResolvePendingTurnDraw`。
- `SimulateAiTurn:33909-33919` 只 `SimpleAI.PlayTurnStep… + EndTurnAndAdvance(1-_me) + RefreshAll()`，**无 ResetClock**（`:39425-39437` 注释已说明此缺口）。于是第二本机回合 `PendingTurnDraw` 一直挂着；`CanStartActiveAbility:15648-15660` 的 `u.Exhausted → ErrExhausted(6)` 命中。原版 `CardScript__OnTurnStart.c:85,99` 清 +0x58／ActivateMinion；`ActivateMinion.c:39,41`；`ResetSummonSickness.c:8` 入场置 1 ⇒ 下一自己回合开始应就绪，规则本身没写错。
- 会话491 的 SOR15「本机先手正常」是竞态：开局 turn1 的 tail 晚到，在 SOR15 上场后才刷活；本会话同卡改为 AI 先手（S495a_SOR15，BEGIN active=1）同样 canCode=6 → 只随先／后手变，与卡无关。

主对话实测（真 Player 四份构建，同一 `run_fixture.py` 口径）：
- DLL `e3c851b2…`（HEAD 重建，含 v1–v3）：`S495a_PRAY655_SOR26.log`、`S495a_PRAY655_SOR15.log` 均 AI 先手，turn4 `CanUseActiveAbility(slot=3,targetSlot=-1)=6`、`praySelector opened=False hasAbilityCmd=False`、`_RESULT simCode=-1 canCode=6 peId=none exec=0 attachments=0` —— 复现会话491。该两份及 `S495b_TRACE_SOR26` 进程退出码 3221225477（0xC0000005），但 END fixture 已打印、log/trace 完整；S495c 全部 rc=0。退出码异常疑似既有 B00-I001 退出阶段问题，本会话未追。
- 只读探针（`_tmp_view/s495_agents/exhaust/probe_exhaust_trace.diff`，仅给 PRAY655_* 加逐帧 TRACE，验证后已撤销；DLL `bcb2f7f4…`，`S495b_TRACE_SOR26.log`）：SOR26 打出后 `p0s3=SOR26[ex=1 ss=1 cat=1 atkUsed=0 depTurn=2 prayed=0 usedAA=0 hp=6/6]`；turn3 仍 ex=1 ss=1；**turn4 `active=0 pending=1 deferOn=1 deferSeat=0 holds=1 hand0=6 energy0=4`，单位仍 ex=1 ss=1，evTail 最后是「回合 4（P1）：回合初抽牌推迟到抬头 1.5 s 之后」而无「补上」**；开局 turn2 的 pending 是开局 ResetClock 回调在 SOR 上场前清掉的（f277 hand0 5→7）。持有计数 holds 只到 1。之后自然驱动继续到 turn7 见到的是新实例（depTurn=6），非同一单位被刷新。

修复（`_tmp_view/s495_agents/exhaust/fix_fixture.diff`，只改 `Assets/CardPresentation/Core/BattleDirectedFixture.cs`＝🔶仅测试夹具，默认未设环境变量零影响）：
1. 新 `SettleLocalTurnStart(drv)`：`!IsOver && Active==MyIndex && PendingTurnDraw` 时打日志→`drv.SimulateResetClockForTest()`（既有测试窄口，仅 `ResetClock()`）→等 1.8 s（> 1.5 s 抬头）→记 pending→`PumpActionQueues`；pending 已清幂等跳过。
2. `EnsureMyTurn` 开头先等开局 `ctx.Turn>=1`（上限 5 s 实时）消除 turn0 抢跑；每次 `SimulateAiTurn()` 后 `yield SettleLocalTurnStart`。
3. `RunPray` 的 `waitNextOwnTurn`：`SimulateAiTurn` 后若 `Active==me` 则 `SettleLocalTurnStart`；`nextOwnTurn` 日志追加 `pendingTurnDraw=`。新上场同回合仍 Exhausted 的语义保留。

修复后实测（最终 DLL md5 `1a2cd71c…` → 后续加 v4/夹具场景后最终 `a374085f…`；S495c 均 rc=0）：
- `S495c_FIX_SOR26_b.log`（**AI 先手** BEGIN active=1）：`opening settled turn=1 active=1 pending=False` → `ensureMyTurn: active=1 != my=0 → SimulateAiTurn` → `settleTurnStart: turn=2 pending=True → SimulateResetClockForTest` → `after wait turn=2 pending=False` → 真打出 SOR26 turn2 → `afterEndTurn turn=3 active=1` → `settleTurnStart: turn=4 pending=True → … after wait pending=False` → `CanUseActiveAbility(slot=3,targetSlot=-1)=0`、`opened=True hasAbilityCmd=True altKeyword=pray`、`_RESULT simCode=0 canCode=0 peId=9218576fd3e26554db5b4c239a36dbc7 counteredAfter[exec=1 attachments=1 already=0 declined=0 drift=0]`、END turn=4。
- `S495c_FIX_SOR26.log`（本机先手 BEGIN active=0，turn: 1→2→3）：同样 turn3 `pending=False`、canCode=0、opened=True、exec=1 attachments=1、peId 同上、END turn=3。⇒ **SOR26 先／后手 2／2 真祈祷 PASS**。
- `S495c_FIX_SOR6.log`（本机先手）与 `S495c_FIX_SOR15.log`（AI 先手）：turn-start 读数正常（pending 清 0），但单位在对手回合被打死（SOR6 不在场；SOR15 hp1/4→不在场），夹具如实报「过一回合后单位不在场 ⇒ 如实失败（不做祈祷）」，**不计通过也不算产品失败**；本会话未取得这两张修复后的祈祷命中读数。
- 未修范围：`BattleAutoDrive.cs` 的 `-wfdrive` 默认自动驱动同样每回合调 `SimulateAiTurn` 且未补 ResetClock（仅测试驱动风险，不影响生产 `DriveAiTurn`）；本轮未改，留待后续需要自然自动局读数时单独修。

## 四、原子引擎 v4：AddStats → ca30 buffOthers（+6 行，444→450）

**分诊**（`_tmp_view/s495_agents/atom_triage/REPORT.md`）：未开工 ca30 441 行／318 卡，addStats 212 行；整卡闭合＋永久干净＋卡头约束后只剩 **3 张可见战术／6 行**——A-CORE＝TL44／GOF98／AM74（不是一大批）。可选 A-KEY EC7（1 行，ca30 ta10 关键词路）与 B BL73（2 行，Stun ta90）都会翻旧负断言（B492/B494 把 EC7 列 notOurs；B493 把 BL73 列 notOurs），主对话裁定本批不做、旧断言未动。ta90 若后续做可附送 BL73 +2 行，前提先裁定改负断言。隐藏卡 `507f79fa…` Deploy Anchors／`d19e8b68…` Special Dose truth 外层干净但 runtime `unitConditions` 有 cardtarget 条件，本批闸明确拒（unitConditions 必须空）。

**产品改动**（唯一产品文件 `Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_AtomEngine.cs`，722→1085 行，+367／-4；零其它 Core 热改；不动 RuleCore／Pilot／DamageHeal 接线）：
- 新独立 lane `tactic_body_buffothers`（不污染旧 `StructuredAtomOwnsTacticBodyForTest` v2 口径）：不认卡号，live truth 整卡逐格＋三对规则卡机读 canon 固定快照（A `[ta30 armour+2 → ta30 health+1]`、B `[ta30 health+2 → ta90 友方非残骸部队 Beast melee+2]`、C `[ta30 ranged+2 → ta110 相邻友方非残骸部队 ranged+2]`）＋运行期投影逐格闸（`TriggerAbilityRowsOf(0)` 恰 2 行 `{Ab0,Lg=i,Ca30,Pa0}`；`AbilityBuffsOf` 恰 2 行按 (Ab,Lg) 配对 `BuffType1` 四增量与 truth 一致旗标全 0；`AbilityDamageAt(0,i)` 全 0；heal／mana 无行；summon 全零占位中性；unitConditions／acting／level 空）。任一步漂移／判不了整卡 false 零计数零状态回落旧路，⛔不半执行。
- 目标解算（`AtomBuffOthersResolveTargets`）：ta30 只取 chosen（原版 `GetTargets.c:192-207` 不筛不裁）；ta90 复用 `TargetCriteriaEval.Matches`（friendlyUnits=1 includeMinions=1 keywordFilter=35；原版 ta90 先入池落公共 `FilterMethods.CheckIfMeetsCriteria`，`GetTargets.c:747-759,1084-1095`）；ta110 复用 `MobEvent300Rules.AdjacentUnits(ctx,chosen)` 原序再逐候选 Matches（原版 `GetTargets.c:1046-1060` → `BattleManager/MinionManager.GetAdjacentUnits` 先外侧后内侧再英雄两旁；不滤死活由后续筛剔）。maxTargets=0 不裁不掷。
- 执行（`TryExecuteStructuredAtomBuffOthersTactic`）：先把两步目标表全部解齐（任一步 null＝判不了 ⇒ 整卡回落，row0 不半加），再按 truth 行序逐目标调一次既有 B03 唯一原语 `ScbApplyAddStats(ctx, target, row, fold:1, by)`；fold＝1（fm0／multiplier 缺席／0 随机；原版 ca30 每目标一次 `PlayAbility.c:1179-1224`，fm 只折数值 `:186-236`）。TL44 同一 chosen 先甲+2 后血+1；GOF98 先血+2、仅当 chosen 为己方非残骸部队且 keywordId=35 时再近战+2（否则该步 0 目标空过）；AM74 先给 chosen 远程+2、再给其相邻友方非残骸部队各远程+2（chosen 不双加）。落状态语义复用 `CardScript__AddEffect.c:331-457` 已有 B03 原语；⛔不复制公式。
- **Synapse 守卫**：战术入口在计数前若 `chosen.Has(KeywordTable.Synapse)` ⇒ 返回 false 整卡让回旧 `RepeatTacticOnAdjacent`（与 B03／Timed／TraitBuff 同口径）；真手牌 TL44 带突触实测旧日志出现而原子计数全 0。
- 计数沿用 `B492ATOM` kit，未新增计数器名：`executions` 每卡 1；`steps` 每行 1；`buffed`＝成功施加的目标次数（TL44 2／GOF98 Beast 2、非 Beast 1／AM74 两相邻 3）；`declined` 仅两行合计 0；`applied`／`stunned` 专指伤害命中／眩晕（本 lane 恒 0）；`drift` 仅运行期投影不符。日志 `原子引擎[AddStats]·CARD·stepN：组合步骤 i／2 ca30 buffOthers（shape · 永久 addStats 固定值 fold=1）… 生效 x／y 个目标：#j 名(slot) Attack a→b RangedAttack… Armour… Health h/m→h2/m2 ✓/✗未生效；计数[…]`＋末尾 `原子引擎[AddStats+AddStats]·CARD·tactic …（buffHits=N）`。
- v1–v3 行为／日志前缀／ForTest 口径不变；`StructuredAtomOwnsBuffOthersTacticForTest` 新只读门，`SnapshotsForTest` 只增字段。子代理报告 `_tmp_view/s495_agents/atom_v4/REPORT.md`（74 行，含原版逐条行号与新断言覆盖）。

**新断言** `Unity/MyGame/Assets/RuleEngine/Editor/B495_AtomBuffOthers_Assert.cs`（新增 687 行 LF UTF-8；`B495_AtomBuffOthers_Assert.cs.meta` 由 Unity 导入生成）：191 条＝host 2／DATA 61／POS 40／EDGE 48／NEG 40。
- DATA：全池 v4 lane 恰 AM74／GOF98／TL44 三卡六行；旧 v1 七张（AM29/AM32/AM6/EC5/GSC11/SOR21/SOR32）、v2（AM42/ASH45）、v3（AM25/EC25/GSC28/GSC9）认领集不变；27 张邻形不认领；扫池零执行零 drift。
- POS（全是真手牌自然 `RuleCore.PlayCard`，过 `CanPlayTactic`／`EffectText` 完全解析闸，三张 `IsFullyParsed=True`；非直调 ForTest）：TL44 付 3 能，chosen 2 攻/1 远/4 血 0 甲 → Armour 0→2、Health 4/4→5/5，攻远不变，其它友军／敌我督军不变，exec1 steps2 buffed2，RNG index 不变；GOF98 付 1 能，friendly Beast chosen 3 攻 → Health 4/4→6/6、Attack 3→5，其它 Beast／非 Beast／敌方 Beast／督军不变，buffed2；自然非 Beast chosen 仅生命+2 buffed1（旧正文曾把 +2 attack 误成无条件，本 lane 取代）；AM74 付 3 能，右翼 slot6 chosen Ranged 2→4、内 slot5 1→3、外 slot7 0→2，chosen 只 +2 不叠，非相邻 slot0／督军／敌方不变，buffed3，step1 目标日志顺序先外后内。
- EDGE：GOF98 非 Beast 自然出牌 row0 生效 row1 0/0 buffed1 declined0；敌方 Beast chosen 仅 ta30 给其生命+2、友方 Beast 不变；Warlord chosen 仅 +2 生命（及上限）无近战；友方残骸 Beast row0 生命+2 收、row1 被 includeRemnants=0 剔；TL44 友方残骸 row0 甲+2 被 ScbApplyAddStats 原语拒（先一行「是残骸…整条不生效」）row1 生命+1 仍收（Armor 不变、Health 3/3→4/4、buffed1）；GOF98 已死友方 Beast 两行均不施加 declined1；AM74 chosen 无相邻友军（仅内侧督军）只 row0 生效 buffed1；相邻外侧为残骸时仅内侧与 chosen +2（buffed2，督军不算）；Synapse 三张直调全 claimed=false fired0 零计数零状态零 RNG，TL44 自然出牌旧突触行命中。
- NEG：BL73／GOF74／SAU44／EC7／GOF31／TL31／UM41／GSC43／TAU49／ASH39／BL39 等逐张 false 零计数；TL44 当关键词 carrier 传 regiment false；AM25 部队计划走战术入口 false；GOF98 未上盘 chosen ⇒ ta90 阵营判不了 ⇒ 整卡 false（不半加 row0）；运行期投影漂移 5 类（TL44 第二行 Ca 30→10、GOF98 buff lg1 melee 2→3、AM74 第二行 KeywordFilter 0→35、TL44 AbilityDamageAt Min 0→1、AM74 临时挂 heal 行）均 Drift+1 零执行零状态，复原后再可认领；truth 漂移 8 例（TL44 armour 2→3、keywordFilter 0→35、abilityContext 0→40；GOF98 fm 0→1、untilEndOfTurn 0→1、boardCriteria 非零；AM74 friendlyUnits 1→0、range 2→1）全 false 零计数零状态零 drift。
- 首跑红（子代理自测 ownerprobe 189/1/0）：唯一红 `edge.TL44.remnant.step0NotApplied` 是断言日志定位命中 ScbApplyAddStats 先打的残骸拒绝行，改为按「：组合步骤 0/2」定位并断言拒绝行先出现；产品未因红改语义。随后加固「先解齐两步目标表再计数」并补 1 条 gap 回落断言 → 190→191 绿。主对话 Unity 权威一次 191/0/0。

## 五、v2 战术原子真 Player 定向 L2 命中（ASH45／AM42）；v4 与其它原子仍仅 Editor L1

夹具 `Assets/CardPresentation/Core/BattleDirectedFixture.cs` 新增 5 场景（只测试、默认关；本机手牌注入真卡＋能量 20，出牌走 `drv.SimulatePlay` 真 `PlayCard`；未调任何 `StructuredAtomTryExecute*ForTest`）：`ATOM_ASH45`、`ATOM_AM42`、`ATOM_GSC28`、`ATOM_GSC9`、`ATOM_GSC11`。最终 DLL `a374085f0ba7f2496b4198c967db41a2`（PlayerBuild_run4_final，Succeeded；Player 重建共四次见 §七）。

- **ASH45（v2 战术 [FixedDamage→Stun]）PASS 读数** — `_tmp_view/s495_atoms/player/logs/S495d_ATOM_ASH45.log`，rc=0 32.4 s：`planReadOnly ownsTacticBody=True snapshot=[tactic_body/FixedDamage+Stun/kw=null/trig=0/amount=3/steps=FixedDamage+Stun/amounts=3,0]`；真手牌 `playCode=0 energy=20→17 handCount 8→7 targetSlot=4`；目标敌方督军 GOF27 Boss Zagstruk `hp=33/35→30/35 stun=0→1 isStunned=0→1 alive=1`、我方督军不变；`countersBefore[executions=0 applied=0 stunned=0 buffed=0 steps=0 declined=0 drift=0] → countersAfter[executions=1 applied=1 stunned=1 buffed=0 steps=2 declined=0 drift=0]`；事件按 truth 行序：`原子引擎[FixedDamage]·ASH45·step0 … 固定值 3 … 对 1/1 张结算` → `组合步骤 0/2 doDamage 固定 3 点（ta30 点定目标）⇒ 命中 1` → `原子引擎[Stun]·ASH45·step1 … Boss Zagstruk 获得 trait stun(100)` → `组合步骤 1/2 ca130 Stun（ta30 点定目标；truth 缓冲 damage 休眠不施放）⇒ 已眩晕 Boss Zagstruk` → `[FixedDamage+Stun]·ASH45·tactic：按 truth logic 行序组合结算完成 2 步（damageHits=1 stunned=1）`。
- **AM42（同形第二张，泛化）PASS 读数** — `S495d_ATOM_AM42.log`，rc=0 31.7 s：snapshot amount=2；`playCode=0 energy=20→18`；敌方督军 GOF29 Grukk Face-Rippa `hp=33/35→31/35 stun=0→1 isStunned=0→1`；计数同上 exec1 applied1 stunned1 steps2 declined0 drift0；事件 `固定值 2 … 命中 1` → `获得 trait stun(100)` → 汇总 `damageHits=1 stunned=1`。
- **GSC28／GSC9（ambush 伏击，AddStats+Stun／单 AddStats）环境未命中，非产品失败** — `S495d_ATOM_GSC28.log`、`_b`、`S495d_ATOM_GSC9.log`（均 rc=0）：先看只读计划命中 `ownsKeyword(ambush)=True snapshot=[keyword_unit/AddStats+Stun/kw=ambush/trig=670/…]`、`[keyword_unit/AddStats/kw=ambush/…]`；真打出 `playCode=0 landedSlot=3 faceDown=True hasAmbush=True`，`countersAfterPlay` 全 0、无原子事件（PlayCard 只发 Rally，ambush 面朝下不触发，符合产品路径）。夹具按真实 UI 入口过一回合拟用该单位真攻击翻开触发伏击，但三次运行里对手 AI 回合都先攻击了它——在其非卡主回合只翻开不触发伏击（`faceDown=0 hasAmbush=0`）⇒ 夹具按预案报 `NOT_HIT_REVEALED` 且计数仍全 0、如实失败不做攻击。未取得 ambush 正向 L2 读数；不宣称命中。GSC11 单独场景未运行（同 ambush 机制，预期同样环境风险）。
- 其余原子：v1 单原子 FixedDamage 七张／v3 AddStats 关键词路 AM25(regiment)／EC25(ecstasy) 未取定向 L2；**v4 TL44／GOF98／AM74 也没跑 Player 定向**（最终 DLL 已含 v4，但本轮只做了 Editor 断言，未加 v4 场景）。全部仅 Editor L1 的实现级口径不变。
- 子代理报告：`_tmp_view/s495_agents/atom_fixture/REPORT.md`。

## 六、台账落账与工作区

- 落账脚本 `_tmp_view/s495_atoms/update_ledger_s495.py`（幂等，主对话写）：`ability_rows_v50.tsv` 6 行 → `已实现(Editor绿)`／`current_owner=atom_addstats_buffothers`／`owner=主对话会话495（原子引擎v4 AddStats→ca30 buffOthers/Editor L1）`／evidence_ids `EV-495-BUFFOTHERS-ASSERT;EV-495-BUFFOTHERS-OWNERPROBE;EV-495-RULEENGINE-FULL;EV-495-SRC-ATOM;EV-495-SRC-ASSERT-B495`；`evidence_index.tsv` 220→**228** 行（+EV-495-BUFFOTHERS-ASSERT／BUFFOTHERS-OWNERPROBE／RULEENGINE-FULL／SRC-ATOM／SRC-ASSERT-B495／SRC-FIXTURE／ATOM-PLAYER-ASH45／ATOM-PLAYER-AM42；EV-484-OWNERPROBE-PROGRAM 刷新哈希并注【495更新】）；`progress_summary.md` 重生成（450／1814＝24.81%，全行绿卡 276，未开工 1354，GAP 0）。最终 md5：ability_rows `8062deb4dbe3bd40b18d7cd7d372576a`、evidence `80662287e38691798fd8e68181321f7b`、progress `36f6b3ac7cdaafd5f776e1b3e34a48ee`。
- 产品／断言／工具（已跟踪改）：`Core/StructuredAbility_AtomEngine.cs`（md5 `9b3d72f67ebbc870d49971178c7f89a8`，89,127 B）；`CardPresentation/Core/BattleDirectedFixture.cs`（md5 `f85e9ed041d3d9eb4b51c198092e7cc4`，52,198 B＝turn-start 修复＋原子场景）；`Unity/工具/ownerprobe/ownerprobe.csproj`（+1 行 B495）；`Unity/工具/ownerprobe/Program.cs`（+1 行 Baseline B495 191/0/0）；台账三件；手册 `战斗引擎子代理施工手册_v0.5.md` 追加 r17。新增：`Editor/B495_AtomBuffOthers_Assert.cs`（md5 `d61afab2e0263ecd0da8c6de0d054307`，61,848 B）＋ Unity 生成 `.meta`；本报告与 `交接_第四百九十五会话.md`。
- 未改：truth／cards_engine（md5 `2e1f9bb681231077120474fcf98f5ab7` 未变；`wf_rulecard.py verify` PASS）、旧断言 B492/B493/B494/B485、旧 owner 表、`issues.tsv`、`user_acceptance_log.md`（仍只历史一条，md5 未变）、离线版 `E:\warpforge`／OFF／LONG／APK／云端／邮件未动。`ProjectSettings/GraphicsSettings.asset` 构建副作用已按 HEAD 恢复、不在改动内；历史未跟踪 `.claude/worktrees/` 不纳入。`_tmp_view/*` 不入库。**未 commit／push。**

## 七、未证／风险／下一步建议

1. 仅实现级：本轮 +6 行只 Editor L1；v4 同步 `ScbApplyAddStats` 与原版 `AddEffect` 入队的逐拍中间态不作等价宣称（与 B03 同一边界）；AM74 以督军为 chosen 的理论路径、运行期 unitConditions 注入漂移未列断言（闸有，矩阵未构造）。
2. v4 只跑了 Editor：如需 L2，可仿照 ATOM_ASH45 加 TL44／GOF98／AM74 真手牌自然出牌场景（夹具已含 v4 的最终 DLL `a374085f…`，重建一次约 40–60 s，单场景约 32 s）。
3. ambush 关键词路（GSC28／GSC9／GSC11 及更早 AM25／EC25）要拿正向 L2，需让伏击单位在我方回合仍面朝下：可考虑夹具布置第二张面朝下诱饵／先手局面调整或更强单位存活，属夹具环境问题，不是原子语义改动。
4. 退出码异常（S495a 两份 PRAY 与 S495b TRACE rc=3221225477，S495c/S495d rc=0）疑似既有 B00-I001 退出阶段 open，本会话未追；`-wfdrive` 自动驱动 `BattleAutoDrive` 的 ResetClock 缺口仍在（仅测试路径）。
5. 下一批扩能红利：BL73（Stun ta90，+2 行，需先裁定改 B493 负向 notOurs 并给 `AtomStunByStep`/Wave3 增 ta90 窄解析）；EC7（ca30 ta10 关键词路 AddStats，+1 行，需先裁定改 B492/B494 负向断言并处理多目标 Wave3 ta10 视图）。或继续按台账挑下一干净同形簇（分诊称 ca10 未开工 235 行／194 卡、ca40 117 行／89 卡中未见更大低风险同形簇）。
6. 用户说收尾／交接才 commit + push（推送失败只试一次）；目前改动全在工作区，需按主提交＋文档提交处理。
