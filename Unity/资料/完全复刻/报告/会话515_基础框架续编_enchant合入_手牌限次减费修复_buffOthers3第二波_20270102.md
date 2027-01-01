# 会话515 · 基础框架续编：enchant 下游派发合入 · 手牌限次减费原语修复（R1/R1b）· buffOthers3 第二波（认领 55→58）· 事件触发帧二期分诊（2027-01-02）

> 用户令「继续推进，尽快完成基础框架」。承 s514 未提交工作区（HEAD 仍 `81f46fad`）。本轮：① 将 s514 只留镜像的 **enchant 下游派发** 合入主仓并权威验证；② **R1 确认为真 bug 并修复唯一原语**（另追加实锤 R1b 敌方手牌被误折价），Playwright L2 复跑 GOF53/SOR61 通过；③ **buffothers3 第二波** 合入，自然认领 **55→58**（+3 整卡）；④ eventframes2 只读普查后收益 0，只留镜像骨架不合主仓。最终 ownerprobe all（见 §六）、全量 RuleEngineTest 17368/17368、Player `721b43c0…`。**收尾已落账：台账 646→666/1814＝36.71%（+20 行/+12 卡，Editor L1 实现级）；新增核销 0、批验收 0；已本地 commit（主提交 `6cc14715` + docs `8d3ae73d`）；`git push origin HEAD` 尝试一次失败 rc=128 Connection was reset，**远端未同步**（见 §八收尾回填）。**

## 一、结论一页

| 线 | 结果 | 状态 |
| --- | --- | --- |
| enchant（B563） | 下游派发查清，生产总闸只放行 4 个模板封闭形 EC38/EC51/SOR57/UM113；修旧路双发（EC38/UM113）、旧路造牌失败（EC51），SOR57 同行为改走真模板；GOF106/SW46/ASH72 留旧路 NotMine。ownerprobe B563 50 PASS、B548 旧断言最小适配 182 PASS、Unity B563 PASS=50、全量 RuleEngineTest 17368/17368 | **已合主仓并验证**（L1+Unity 权威；未做新卡 Player L2；收尾已按 Editor L1 实现级落账 4 行/4 卡，见 §八） |
| handbufffix（B565）R1/R1b | **R1 真 bug**：限次手牌减费次数核销只摘 HandEffectRecords/牌身条目，untagged `ctx.CostMods` 残留 → 余牌仍折价。修：仅限次记录给 CostMod 打 `B115手牌费用#<RecordId>` Tag，消费/到期/按 index 摘除时同步 `HandBuffCostRemoveModsForRecords`。**R1b**：原语 `MatchesRawCard` 未按施放者侧读 friendlyUnits/enemyUnits，敌方合格手牌也被折价；修记 `CasterSide` 侧别闸。GOF53/SOR61 行为修正：敌方手牌不再折价、hits 旧3→新2；首只折价部队打出后余牌回原价。 | **已合主仓并验证**；B565 PASS=59、Unity 权威 PASS=59、全量 RuleEngineTest 17368/17368；s515 Player L2 GOF53/SOR61 rc0 afterPlayOk=True |
| buffothers3（B566） | 新帧 `trigger0_tactic_buffothers3_bulk` Order=6，私有原子 BuffOthers3.AddStats/AddTrait；三方向：ta30/ta120 附带旗标直接档、ca30 pa 死字段放行、卡级 maxTargets/休眠残块放行＋bt1 真倍率 fold。自然认领 **55→58（+3 整卡）**：隐藏 `461354d9…` Hardwired Destruction、GOF36 Scrag ’Em、隐藏 `55b8e3d2…` Master of Arms；旧 55 卡 owned/kinds 逐字不变、Drift 仍已知 2。 | **已合主仓并验证**；B566 PASS=122、Unity 权威 PASS=122、全量 RuleEngineTest 17368/17368；新卡未 Player L2；收尾已按 Editor L1 实现级落账 6 行/3 卡（见 §八） |
| eventframes2 | 只读普查非零 trigger 未开工 369 行/283 卡：扣旧 owner/旧路后 77 对无主，但逐族（90 OtherUnitDeath/410 FollowUp/190 OtherUnitSummoned 等）皆被上下文/整卡闭合挡住，**可由既有原子整卡闭合者 0 卡**。只交镜像注册骨架（恒 false 拒绝、零计数零状态、未接热路） | **不合主仓**，仅分针报告 |
| 最终自然认领 | v23/结构化组合 **55→58 卡**（旧 50 + damage2b 2 + costchange 3 + buffothers3 3）；另有 enchant 独立 owner 生产 owned 4 卡（EC38/EC51/SOR57/UM113，不在前述组合计数内）；旧 55 kinds/归属不变 | 收尾已按 Editor L1 实现级落账（见 §八） |

## 二、enchant 下游派发合入（s514 镜像候选 → 主仓）

- 改动：`Core/StructuredAbility_AtomComposer_EnchantBuff.cs` 581→782 行（md5 `c85726ff…`）：`EnchBuffProductionTakeoverEnabled=true`；`EnchBuffDownstreamDispatchKind`/`EnchBuffTemplateDispatchProven` 只放行 4 个通用模板封闭形；`RunEnchantBuffTurnStartPlayerPass`/`RunEnchBuffTurnStartCarrier` 只对 `turnstart_elixir_to_hand` 形状调用既有 `RunEnchantmentLogicRows(…,31,"TurnStartPlayer",…)`，补上 turn_start 事件入口；`SnapshotsForTest` 只回生产 owned。`Core/RuleCore.cs` 仅 1 行：`RunGenericB478TurnStartPlayerPass(ctx);` 后追加 `RunEnchantBuffTurnStartPlayerPass(ctx);`。新 `Editor/B563_EnchantDownstream_Assert.cs`（50 条）。备份 `_tmp_view/s514_agents/enchant/backup/`；报告 `_tmp_view/s514_agents/enchant/报告.md`。
- 原版依据（报告 §三）：模板挂在载体 activeEnchantments 等载体事件（FireTriggerAt 关键词路/FireTriggerByNumber 数值路）再扫到；既有 `EnchantmentExecutor_B115.RunEnchantmentLogicRows*` 能正确执行其中 3 种模板形状；第 4 种 TurnStartPlayer 只差 turn_start 入口。
- 4 模板封闭形与行为（ownerprobe B563 真 PlayCard/真事件实测）：`EC38` slay_heal_excess_mark（Slay→只治 2 血一次、+2 近战/+2 远程、Dark Pact of Excess 1 层；旧路同拍双发+4血/2层是病态，新路修正）；`EC51` turnstart_elixir_to_hand（己方下回合开始手牌 +1 且为 6 张 Combat Elixir 之一；旧路造牌失败，新路修正）；`SOR57` rage_followup_damage（督军受伤→随机 2 个敌方部队各 −1；与旧路一致改走真模板）；`UM113` death_codex_all_friendly（死亡→全部友方 Codex 各真触发一次；旧路双发被修正）。
- 未开闸三张：`GOF106` t300 ca40（既有 B115 ApplyAbilityBuff case1 不认 untilPlayerTurnStart，接管会做错到期）、`SW46` t726（引擎无 trigger726 发射点，需另移植 BroadcastUnitFerocity；旧 RuleEngineTest 钉旧近似）、`ASH72` t80 ca140（直接挂模板会真杀载体未结算回手；旧路 backlash FxOps 能回手）。
- B548 适配（adapt548，只改 `Editor/B548_AtomEnchantBuff_Assert.cs`）：6 条旧「总闸恒关 7 卡全回旧路」期望改为：生产 owned 恰 4（EC38/EC51/SOR57/UM113），未证 3 卡仍回旧路 AllZero；4 卡真 PlayCard 本 owner 各 exec1 rows1 targets1 attached1 refused0 drift0，旧 `_atomKit`/v23 RowComposer/W5 计数全 0，旧嵌入关键词不再出现；3 张未证卡原断言一字未动仍 PASS。总条数保持 182（未新增 R.Ok 以免旧基线 mismatch）。
- 验证：ownerprobe B563 PASS=50、B548 PASS=182、all green=87?（含后续 B565/B566 见 §六）；Unity `B563_EnchantDownstream_Assert.Run` rc0 PASS=50 FAIL0；**全量 RuleEngineTest rc0 17368/17368**（`_tmp_view/s515_main/unity_RuleEngineTest_enchant.log`）。已登记 Baseline B563=50。风险：EC51 只做规则/手牌状态未发 Trigger 表现信号；SOR57/UM113/EC38 深层事件由 B563 驱动真实管线，原版 L0a 逐拍对拍未做；新路不再给载体字面关键词 penitence/slay/backlash，UI依赖另接；新卡未 Player L2、未落账。

## 三、handbufffix（B565）：R1/R1b 真 bug 修复

### 3.1 原版实读（结论）
- `PlayerHand__CardPlayedWithEffects.c:28-45`：限次 --，<1 → `RemoveHandEffectAt`；`PlayerHand__RemoveHandEffectAt.c:18-48` 遍历整手牌逐张 `CardScript__RemoveEffect`；`CardScript__RemoveEffect.c:43-48,183-186` 摘 activeEffects 并重算现价；`EntityScript__get_CurrentCost.c:49-51,85-90` 只加仍在 activeEffects 的 buffType2 ⇒ 余牌立刻回原价、记录已摘故新进手牌不再享受。旧实现只摘记录/牌身条目，untagged `ctx.CostMods` 无人撤 → **R1 是真 bug**。
- `FilterMethods__CheckIfMeetsCriteria.c:217-228`：常规 ta 档按被评牌与施放者 `isPlayer(+0x40)` 同/异侧读 `friendlyUnits(+0x14)`/`enemyUnits(+0x15)`；旧 `MatchesRawCard` 不读这两格 ⇒ 敌方手牌也被折价 → **R1b 真 bug**。GOF53/SOR61 truth handBuff.targetCriteria `{targetsAffected:50, friendlyUnits:1, includeMinions:1, keywordFilter:10/5}`；`playersAffected` 缺省 0 只决定两手各登记一条记录，命中仍要过 friendlyUnits=1。s513 报告/交接及 s514 L2 口径「敌方手牌也 −2 是既有原语 pa=0 Both 正确行为」**作废**：那是 R1b bug；s513 L1「敌方不变」用的是 SOR61 非合格载具，不构成反证。

### 3.2 改动（主仓）
- `Core/RuleCorePartial_B115W20.cs` 450→566 行（md5 `1c9d6c7e…`）：传施放者侧并记 `HandEffect.CasterSide`；四参重载补 friendlyUnits/enemyUnits 侧别闸（真原语既有早返档 ta∈{0,20,30,80,200,201,235} 不过闸，SAU55 ta235 不回归）；进手牌补挂带 owner/src.CasterSide 与 RecordId；`ApplyAbilityBuffToHandCard` 增可选 recordId，仅 `recordId!=0 && spec.LimitedUses>0` 写 `Tag="B115手牌费用#"+RecordId`（沿用 B07 同款前缀+记录号），不限次与逐牌直贴仍 Tag=null；新增 `HandBuffCostTagPrefix`、`RunHandBuffRowOfEnchantmentForTest`、`HandBuffCostRemoveModsForRecords`。
- `Core/RuleCore.cs` 净 +2 处行内调用：`RemoveHandEffectFromHand` 收集记录号后 `HandBuffCostRemoveModsForRecords(ctx, ids);`；`ExpireHandBuffs` 内层循环后 `HandBuffCostRemoveModsForRecords(ctx, deadIds);`（次数耗尽、RemoveHandEffectAt 限次档、到期三路径；与 enchant `RunEnchantBuffTurnStartPlayerPass` 行共存）。
- `Core/CardInstance.cs` 568→579：`HandEffect` 新增 `public int CasterSide = -1`（不进 NetProtocol.PlayerHash）。
- 新 `Editor/B565_HandBuffUsesFix_Assert.cs`（445 行，59 条）。

### 3.3 修复前后读数（ownerprobe，Unity B565 全 PASS=59）
- GOF53：修前 cast hits3、敌方 ASH81 4→2、CostMods 3 条 tag=null、打 a 付2 后 b 仍1；修后 hits2（正常手牌 ASH81+ASH65 两张己方载具）、敌方4、mods 2条 pin3/4 tag=`B115手牌费用#1`；打第一只付2后余牌回3、aInstCost4、mods0、新抽牌4；再打第二只付3。
- SOR61 同形修后余牌回原价付原价、敌方4不动。cbc 同形原语：修后打 a 付3后 b回3、c回4、mods0，再打 b付3；EOT 到期/RemoveHandEffectAt 后回原价 mods0。GSC45 不限次修前后逐字相同；外部 untagged 与 B03 同实例 mod 不被误删。
- 影响面：GOF53/SOR61（TacticUtility.HandBuffCost）直接修复；GSC45 不限次保持 untagged；SAU55 不回归；B115 附魔模板限次 EOT 8 行/4 模板若经 ca50 executor 派发同样受益（未 L2）；MHB/v18 自有 B07 Tag 对账无关；ca30 ta50 逐牌直贴未打 Tag 不动。
- 风险：`CostMod.Tag` 进 `NetProtocol.PlayerHash`，含限次 B115 mod 的旧局面 StateHash/录像指纹会变（预期行为修正），两端同构建一致。cbc 真 PlayCard 仍走旧正文 Op 路（untagged Once=true），本修只保证数据行原语正确；是否让 composer 认领 cbc 另裁。未覆盖：live 无 Max>1 部分消耗；不限次 untilPlayerTurnStart 旧漏清（live 0 行）未扩修。

### 3.4 Player L2 复验（s515 最终 DLL `721b43c00aa2c4dafd7e0806bf1eedda`，11,577,344 B，D3D11，root `_tmp_view/s515_main/player_s515`）
夹具 `BattleDirectedFixture_S514_F3.cs` 按 R1b 订正：命中数只数己方手牌、敌方手牌期望不动。实跑：
- S515_R3_GOF53 rc0 afterPlayOk=True：`utilityHitsDelta=1`、`HandBuffHits=1`；己方 ASH81 载具 4→2、ASH62 步兵 4→4、AM47 战术 3→3、**敌方 ASH81 4→4**。
- S515_R4_SOR61 rc0 afterPlayOk=True：`utilityHitsDelta=2`、`HandBuffHits=2`；己方 ASH62 4→2、AM12 3→1、ASH81 载具 4→4、**敌方 ASH81 4→4**。
- 结论：s513 落账两卡 GOF53/SOR61 的 L2 在新原语下继续 PASS，且旧证据中的敌方折价/hits 数字以本轮为准；s514 报告 §三风险条、§七 R1 已由本轮解答（R1 真 bug 已修）。

## 四、buffothers3（B566）：ca30 buffOthers 第二波

- 新 `Core/StructuredAbility_AtomComposer_TacticBuffOthers3.cs` 684 行（md5 `72cf2395…`）：帧 `trigger0_tactic_buffothers3_bulk` **Order=6**（BuffOthers2 Order5 之后）；私有行原子 `BuffOthers3.AddStats`/`BuffOthers3.AddTrait`，只调既有唯一原语 `ScbApplyAddStats(fold=effective)`/`TsbApplyAddStats`（限时走既有 `AtomAddStatsScaledTimedRow` 行副本）/`TbApplyTrait`；两私有适配器不入全局表；显式让路旧结构化 owner/旧 atom lane/BuffOthers2 可解码形状；无新存储 0 新 RNG。共享 `AtomComposer.cs` +2 行注册/Reset。新 `Editor/B566_AtomBuffOthers3_Assert.cs`（729 行，122 条）。
- 三方向（原版实读 `AbilityLogic__GetTargets.c:192-207/204-206/721-737/1375-1388`、`PlayAbility.c` ca30 不读 pa、AdjustCardEffect 不读 pa）：D1 ca30 ta30/ta120 附带旗标直接档（走 ResolveUnitTargets 直接返回分支）；D2 ca30 `playersAffected` 是原版不读死字段，放行合法枚举 {0,10,20} 只入日志；D3 卡级 maxTargets∈[0,16] 展示元数据＋同行休眠残块 damage/heal/summon/handBuff/manaBuff 任意形状只入日志不施加＋bt3 四属性休眠残键只入日志＋bt1 fm 按 s508 `effective=fm>0?fm:1` 真倍率（永久 fold/限时同倍率副本；每目标同倍率；fm≤0 基准1；bt3 fm仍只{0,1}恒等）。
- 自然认领 **55→58**（旧 55 卡 owned/kinds/lane 逐字不变，内核已知 Drift 仍 2，本帧自有 0）：
  - `461354d98aa5e3142afa4eb4922e5456` Hardwired Destruction（隐藏 Sautekh）：`BuffOthers3.AddStats,BuffOthers3.AddStats`；ta30 flagged(maxT=1)+pa10+卡maxT1+休眠 summon SAU5/damage1；row1 ta90 条件命中（带 destroyer/frenzied680 友军）时 armour+1。POS：普通友军 chosen fired1 steps2 stat1（PTS attack+1/ranged+1 两 TempBuff Src `atombob3:461354…#1`，休眠不伤人/不召唤）；带 destroyer 友军 fired2 steps2 stat2 再 armour+1；过回合仍在。
  - `GOF36` Scrag ’Em（Goff 可见）：`BuffOthers3.AddTrait,BuffOthers3.AddTrait`；bt3 fm=1恒等，休眠 attr armour+1/health+3 healthVO17 不再挡；flank(460)+vanguard(980)。POS：步兵友军 fired1 steps2 trait1 永久 flank1；载具友军 fired2 steps2 trait2 flank1+vanguard1；面板/Temp 不变，回合末永久。
  - `55b8e3d2040f86d4190ffb1a91abb5ed` Master of Arms（隐藏 Ultramarines）：`BuffOthers3.AddTrait,BuffOthers3.AddStats`；ta120 flagged(friendly=1/includeSpells=1/maxT=1)+pa10+卡maxT1+休眠 damage 随机；blast350 val2 EOT + melee+1 EOT。POS：chosen 故意传敌方仍 fired2 steps2 stat1 trait1，仅己方督军 atk2→3、blast0→2、Temp2，回合末回基线。
- 旧断言适配：见 §六 adapt515。风险：仅 L1+Unity 权威（未 L2；收尾已按 Editor L1 实现级落账 6 行/3 卡）；D1 按原版直接档不筛不裁；pa 死字段未再审 BattleManager.AddEffect；fm>1/负值仅合成；运行期投影不投影 filterSpecificCards/excludeEnchantments，Wreckin Ball/More Dakka/Worst Temper 因此整卡形状拒（首版曾新增2 Drift已撤回）；bt3 fm≥2/doNotStack=1、untilEnemyTurnStart、未映射 trait1280/990/40、SpellType≠0 均未开。

## 五、eventframes2：收益 0 的诚实分诊（不合主仓）

- 镜像 `StructuredAbility_AtomComposer_EntryFrames_EventTriggers2.cs` 267 行仅 3 个封闭拒绝骨架（trigger90/410/190，TryDecodeTruth 恒 false、IsEventTrigger=false、未接热路），B567 53 PASS 只证明骨架零行为变化；若合入会多注册表项且无任何认领，主对话决定**不合主仓**。报告 `_tmp_view/s515_agents/eventframes2/报告.md`，census `evidence/trigger_gap_census.tsv`（307 对逐条分类）。
- 事实：台账非零 trigger 未开工 369 行/283 卡；旧结构化 owner 48 对、旧 composer 13 对、旧关键词 op94、旧 When62、At-turn12、旧攻击正文1；无旧 owner且旧正文全空 77 对。其中 T600 13+T605 15 属 LineC 付费轨，T500 4 属 enchant 轨，T240 13 非一次性帧；90 OtherUnitDeath 无主仅 4 卡（多段战术 ctx50 依赖刚死单位/持牌手牌减费 ctx10 无离场泵）；410 FollowUp 15 卡全依赖前序存活/死亡/超额伤害/上一跳目标或未落账 ca250/360/380/430/260，单接=半执行；190 仅 AM55 缺口且无部署事件扫手牌泵；UM37 已被 damage2 认领不抢。⇒ 下一步做这些需要先补事件上下文泵/hand tracking/followup 上下文，而非再注册空帧。

## 六、验证与账务（回填）

- 合入主仓文件：enchant：`EnchantBuff.cs`、`RuleCore.cs` +1行、`B563…cs`、csproj；handbufffix：`RuleCorePartial_B115W20.cs`、`RuleCore.cs` +2行内、`CardInstance.cs`、`B565…cs`、csproj；buffothers3：`TacticBuffOthers3.cs`、`AtomComposer.cs` +2行、`B566…cs`、csproj。Program.cs Baselines 新登记 B563=50、B565=59、B566=122。旧断言适配：B548（adapt548，6 条合并入原条件，182 条不变）；世界 55→58 的旧断言/B561/B562/B566 期望由 adapt515 最小适配（报告 `_tmp_view/s515_agents/adapt515/报告.md`）。
- **Unity Editor 权威（最终树复核，adapt515 完成后逐个实跑）**：B561 rc0 PASS=87、B562 rc0 PASS=111、B563 rc0 PASS=50、B565 rc0 PASS=59、B566 rc0 PASS=122（`_tmp_view/s515_main/unity_B56{1,2,3,5,6}_*_FINAL.log`）。
- **全量 RuleEngineTest**：enchant 合入后 rc0 **17368/17368**（`unity_RuleEngineTest_enchant.log`）；handbufffix 合入后 rc0 **17368/17368**（`unity_RuleEngineTest_handfix.log`）；buffothers3 合入后 rc0 **17368/17368**（`unity_RuleEngineTest_buffothers3.log`）。三轮产品增量逐一全量实跑无回归。
- **ownerprobe all**：enchant 后适配完 green=87 red=0 rc0（`op_all_enchant_adapted.out`）；+handbufffix 后 green=88 red=0 rc0（`op_all_enchant_handfix.out`）；+buffothers3 并由 adapt515 完成世界 55→58 的最小期望适配后，最终主对话亲跑 **`[ownerprobe.sh] BATCH done: green=89 red=0 err=0 total=89 rc=0`**（`_tmp_view/s515_main/op_all_final.out`；原 84 类 + B561 87 + B562 111 + B563 50 + B565 59 + B566 122 全绿，五个新基线全部 MATCH unity）。adapt515 第二轮修正仅 B503 自身编辑引入的临时编译/辅助错误后已恢复 2231 PASS；报告 `_tmp_view/s515_agents/adapt515/报告.md`。
- **Player**：`PlayerBuild.Run` rc0 → `Assembly-CSharp.dll` md5 **`721b43c00aa2c4dafd7e0806bf1eedda`**（11,577,344 B；含 enchant + handbufffix + buffothers3 + s514 两线 + 订正 F3 夹具）；GraphicsSettings 已 `git checkout` 还原。L2：S515_R3_GOF53、S515_R4_SOR61 均 rc0 afterPlayOk=True（`player_s515/summary.json`）。
- 收尾落账（用户令检查核销/已完成落账/文档更新）：`wave_landing.py --spec _tmp_view/s515_main/wave_s515_spec.json` dry-run 预测与实跑一致；evidence_index +15 条 EV-515-*（634→649）并刷新 EV-484/504/505/506/507 共 9 条 ownerprobe 工具指纹；ability_rows_v50.tsv **+20 行/12 卡 未开工(待批)→已实现(Editor绿)**。明细见 §八。`check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes --no-write` PASS errors=0 warnings=115 passed=29（新证据/刷新 9 条零告警；115 为预期可变工作树漂移）。台账 **666/1814＝36.71%**（未开工1138、免测10、GAP0；官方1129卡全行Editor绿403/部分121/全未开工513/免测85）。s513 GOF53/SOR61 的 run_notes 旧 hits 数字仍未改（bugfix 已记 EV-515-B565-FIX/L2 证据与报告）。

- adapt515 最终回执补记：适配前 green=58 red=31 total=89（pass 30907 / fail 118），适配后 **green=89 red=0 total=89 rc=0，pass 31025 / fail 0 / gap 0**；仅改 Editor 下 31 个红类断言文件，53 hunks、+222/−134 行（含注释/数组重排），逐类断言总数与适配前完全相等、0 删除/0 新增/0 跳过；B563/B565/B566 文件与备份逐字节相同未改。最终 88 类 baseline MATCH unity，唯一 none 为原有未登记 B543(pass133 未改)。旧负向邻卡 GOF36→SAU58 原位替换；truth 变异被更宽新帧正当接受的 B503/B508/B520/B522 按 s514 先例改为钉新归属/投影 Drift+1 零执行零状态，均非真实回归。


## 八、收尾回填（2027-01-02 用户令：收尾交接 · 检查核销 · 已完成落账 · 文档更新）

### 8.1 落账范围（仅整卡全 truth 行闭合、Editor L1 实现级，非验收）
`wave_landing.py --spec _tmp_view/s515_main/wave_s515_spec.json`：dry-run（`wave_s515_dry.json/.out`）预测 rows md5 `a3372909…→02a994bb…`、evidence md5 `38df542c…→db5a0980…`，实跑（`wave_s515_landed.json/.out`）逐字节一致。备份 `_tmp_view/s515_main/ledger_backup/`。

| 来源线 | 卡 | 落账行数 | row tag | 备注 |
| --- | --- | --- | --- | --- |
| s514 damage2b | SAU56 Methodical Destruction | 2 | trigger0_tactic_atom_mix | 整卡单 ability 两行 Destroy+Damage；B562=111/Unity 权威 |
| s514 damage2b | GOF99 Skrag Every Stash! | 2 | trigger0_tactic_atom_mix | Damage+RemoveTrait 整卡闭合；B562/Unity 权威 |
| s514 costchange | ASH36 Fire and Fade | 2 | trigger0_tactic_costchange_bulk | LineA.Recall+TacticCostChange.BuffEffectCost；B561=87/Unity 权威 |
| s514 costchange | 隐藏 7c45a641… Master of Manoeuvre | 2 | trigger0_tactic_costchange_bulk | 同上（隐藏 Ephemeral）；B561/Unity 权威 |
| s514 costchange | UM62 Battlefield Supremacy | 2 | trigger0_tactic_costchange_bulk | Cost+LineA.DrawExpanded；B561/Unity 权威 |
| s515 buffothers3 | 隐藏 461354d9… Hardwired Destruction | 2 | trigger0_tactic_buffothers3_bulk | BuffOthers3.AddStats×2；B566=122/Unity 权威 |
| s515 buffothers3 | GOF36 Scrag ’Em | 2 | trigger0_tactic_buffothers3_bulk | BuffOthers3.AddTrait×2；B566=122/Unity 权威 |
| s515 buffothers3 | 隐藏 55b8e3d2… Master of Arms | 2 | trigger0_tactic_buffothers3_bulk | BuffOthers3.AddTrait+AddStats；B566=122/Unity 权威 |
| s515 enchant | EC38 Pledge to the Dark Prince | 1 | enchant_buff_downstream | bt12 模板 slay_heal_excess_mark；B563=50/B548=182/Unity 权威 |
| s515 enchant | EC51 Coterie of the Conceited | 1 | enchant_buff_downstream | bt12 模板 turnstart_elixir_to_hand；B563/B548/Unity 权威 |
| s515 enchant | SOR57 Hallowed Martyrs | 1 | enchant_buff_downstream | bt12 模板 rage_followup_damage；B563/B548/Unity 权威 |
| s515 enchant | UM113 Duty's End | 1 | enchant_buff_downstream | bt12 模板 death_codex_all_friendly；B563/B548/Unity 权威 |

- 合计 **20 行 / 12 卡**。故意未落：`8901e35c…`（多 ability，收窄后 NotMine 归旧路）、GOF106/SW46/ASH72（enchant 未证模板仍旧路）、DA65（主动两行未实现）、s514/s515 其它未认领阻断卡。handbufffix R1/R1b 为已落账 GOF53/SOR61 所用唯一原语的 bug 修复，无新行可落；其 B565 + L2 证据入库但不改既有行状态/run_notes。
- evidence：新增 15 条 `EV-515-*`（B561/B562/B563/B565-FIX/B566 五份 Unity FINAL 日志、OWNERPROBE-ALL、RULEENGINE-FULL、L2-GOF53、L2-SOR61、SRC-ATOMIX/COSTCHANGE/BUFFO3/ENCHBUF/HANDBUFF/CARDINSTANCE），`evidence_index.tsv` 634→649 条；刷新 9 条旧 ownerprobe Program.cs/ownerprobe.csproj 证据指纹。`--verify-hashes` 对新证据/刷新项零告警；warnings 113→115 为其它被改断言/可变工作树的预期漂移。
- 台账校验：`check_ledger.py` rc0 **PASS errors=0 warnings=0 passed=28**，重生成 `progress_summary.md`：已实现(Editor绿) **666/1814＝36.71%**、未开工1138、免测10、GAP0；官方1129卡全行Editor绿 **403**、部分121、全未开工513、免测85。`--verify-hashes --no-write` PASS errors=0 warnings=115 passed=29。

### 8.2 核销检查
- `user_acceptance_log.md` 未新增：用户本轮只下「收尾交接/落账」口令，未对任何新任务作验收核销；历史最后用户核销仍为会话474。台账 `批验收通过（代理验收）`=0 行；**新增用户核销 0、批验收 0**。「已实现(Editor绿)」只是实现级落账，不等于原版动态一致或用户验收。
- `issues.tsv` 未关闭/未改：B00-I001（D3D12 关停崩溃）仍 open，已有根因转储证据与 D3D11 稳定取证方案但根因未修；R1/R1b 为代码缺陷已修复并入库证据，非用户任务核销。SAU46 的 L2 证据订正仍待原版对拍/裁定，本轮未回滚其已落账两行（其 run_notes/EV-513 旧陈述仍不实，见 s514 报告 §四）。

### 8.3 文档与入库
- 更新：本报告、`交接_第五百一十五会话.md`、`交接_第五百一十四会话.md`/s514 报告追加订正、台账三文件（ability_rows_v50.tsv / evidence_index.tsv / progress_summary.md）、方案 `原子引擎_实施路线图_20270101.md` §九与 `基础框架_搭建计划_20270101.md` §十三进度回填、memory `d4-replica-s515-final-state.md`/`d4-replica-s514-final-state.md` 与索引；s514 报告/交接新建入库；s511–s513 文档未动（其状态仍历史正确）。
- git：主提交 **`6cc14715`**（feat 复刻：源码/断言/夹具/工具/台账，70 文件）+ docs 回填提交 **`8d3ae73d`**（交接/报告/计划）；收尾回执提交随后（更新 push 结果，本文件所在提交）。`git push origin HEAD` 按用户收尾令执行，**只尝试一次：rc=128 `Recv failure: Connection was reset`，推送失败，远端未同步**（本地领先 origin 2+ 提交，不重试）。工作区除 `.claude/worktrees/` 未跟踪噪声外干净。
