# 会话495第四段（2026-12-31）· 原子引擎 v6：新原子 AddTrait + 纯增益战术 lane `AddStats／AddTrait`（AM45／UM33／SOR40／TAU73／AM50／GOF72 六卡十二行 Editor 绿，453→465）+ v5 EC7／BL73 真 Player L2 定向命中补录

> 用户「继续」。承接 `报告/会话495续_原子引擎v5_EC7与BL73_v4定向动态证据_1231.md`（其 §七＝v5 L2 补录）。本段：① 先把 v5 的 EC7、BL73 补到真 Player L2 定向命中；② 派只读分诊 `_tmp_view/s495_agents/atom_triage2/REPORT.md` 选下一扩展；③ 按分诊执行 v6 **新原子 AddTrait + 纯增益战术永久形状 P1+P2 六卡十二行**（含 GOF72，excludeRace 语义已钉死）。证据 `_tmp_view/s495_atoms/`（`*_v6*`、`S495f_ATOM_*`）与 `_tmp_view/s495_agents/atom_v6|atom_triage2/`。**未 commit／push，全部改动在工作区。**

## 一、最终状态一页（v6 落账后）

| 项目 | 值 |
| --- | --- |
| 战斗引擎进度 | 已实现(Editor绿) **465／1814 = 25.63%**（v5 末 453；v6 +12＝AM45／UM33／SOR40／TAU73／AM50／GOF72 各 2 行；owner `atom_buffonly_addstats_addtrait`，lane `tactic_body_buffonly`）；未开工 1339（73.81%）；免测 10；GAP 0 |
| 官方1129卡口径 | 全行绿 **284**（+6）；部分 127；全未开工 624；免测 85；GAP 0 |
| 验收／核销 | 批验收（代理）**0 行／0 卡**；用户核销 **0 条**；v6 新 12 行仅 Editor L1（无 v6 Player 定向读数）；L2 定向读数不改进度分子 |
| Unity 权威 B497 | `B497_AtomBuffOnly_Assert.Run` rc=0 **464／0／0** 一次绿（Tag `[B497ATOMBO]`；host2/DATA111/POS107/EDGE74/NEG170；`_tmp_view/s495_atoms/unity/B497_AtomBuffOnly_Assert_run1.log` 52,708,975 B，行 589680） |
| 受影响旧断言 Unity 复跑 | B496 **253／0／0**；B476_TraitBuff **221／0／0 gap0**；B477_GatedTrait **132／0／0**；B477_TraitAura **90／0／0**（`_tmp_view/s495_atoms/unity/*_v6_rerun.log`），旧文件一字未改 |
| ownerprobe | 主对话 `--brief all` rc=0 green=**23** red=0 err=0 total=23，stderr 0 B（`_tmp_view/s495_atoms/ownerprobe_all_v6.out` 6,336 B）；B497 464 已登记 Program.cs Baselines 并 MATCH unity；B492–B497 全 MATCH，TraitBuff 家族旧断言全绿 |
| 全量 RuleEngineTest | **17368／17368 全过**（`_tmp_view/s495_atoms/unity/RuleEngineTest_final_v6.log` 220,208,919 B 行 2425709）＝EV-495-V6-RULEENGINE-FULL |
| 台账 | `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=23 passed=29（全为基线后旧快照漂移预期：旧 AtomEngine／夹具／旧断言快照被后续演进；最终见 EV-495-V6-SRC-*、V5-SRC-FIXTURE-V5SCENES）；冻结证据全部一致。ability_rows md5 `3345f54945d40ad48e551ecf32889858`、evidence `6407c7594caee5f16f9a29911ca9859e`（**248** 数据行＝241+v6 7）、progress `49cd32dae2416c0399299142b2e45e44` |
| Player | `PlayerBuild_run8_v6final.log` Succeeded → 最终 DLL md5 **`4b3e345cd07a8c1cb7e97b2e46dd0473`**（含 v1–v6 产品＋fixture turn-start 修复＋v2/v4/v5 原子场景）。⚠ 该 v6 最终 DLL **重建后尚未再跑 Player 场景**（S495e/f 的 L2 读数来自 v5 最终 DLL `6a62f0ac…` 或中间 `01161f38…`，产品 v1–v5 代码未变）；`LONG-01` 下次 PC 打包按原规则重打 |
| issues | 仍 11 条未增未关；truth md5 `2e1f9bb681231077120474fcf98f5ab7` 未变；核销日志未改 |

## 二、v5 L2 补录（详见前份报告 §七；此处只列结论）

- 夹具 `BattleDirectedFixture.cs` 955→**1217 行**（md5 `5c1a9eff34b0b593302d9ed6726bdcaa`，LF，仅测试默认关）新增 `ATOM_EC7`／`ATOM_BL73`；v5 最终 DLL `6a62f0ac72b697c34f297809f8b06c77`；两场景 S495f rc=0 一次命中：
  - **EC7 PASS**（`S495f_ATOM_EC7.log` 41.1 s，AI 先手）：真手牌出 2 张 SW5＋EC7（slot1 hp5/5 atk3 rng4）→ `HurtWithSourceForTest(ctx,ec7,2,"WF_TEST_FIXTURE_ATOM_EC7")` 返回 dealt=2 → 狂喜 3 越阈值（5→3）→ `触发 ECSTASY` → `原子引擎[AddStats]·EC7·ecstasy … ta10_friendly_minions_self fold1 ranged+2 ⇒ 生效 3/3：#0 SW5(slot3) Ranged0→2；#1 SW5(slot2) Ranged0→2；#2 EC7(slot1,自己) Ranged4→6，Health3/5→3/5 ✓`；`countersAfter[executions=1 applied=0 stunned=0 buffed=3 steps=1 declined=0 drift=0]`。⚠ 仅 2 点伤害用既有测试伤害口注入（同 Unstable 口径），非自然发牌。
  - **BL73 PASS**（`S495f_ATOM_BL73.log` 34.6 s，AI 先手）：AI 回合后敌方有 GOF5 Trukk Boy（slot5，hp3/3，0甲，未免疫未晕）；真手牌 `SimulatePlay(handIdx=7,targetSlot=5)` → `playCode=0 energy=20→18`；`targetBefore[hp=3/3 stun=0 isStunned=0 remnant=0] → targetAfter[hp=1/3 alive=1 stun=1 isStunned=1 remnant=0]`；双方督军 ASH1 33/35、GOF29 33/35 不变；`countersBefore全0 → After[executions=1 applied=1 stunned=1 buffed=0 steps=2 declined=0 drift=0]`；事件 `[FixedDamage]·BL73·step0 固定值2 对1/1张结算／组合步骤0/2 命中1` → `[Stun]·BL73·step1 Trukk Boy 获得 trait stun(100)／组合步骤1/2 ca130 Stun（ta90_enemy_minions…）1/1个目标结算` → `[FixedDamage+Stun]·BL73·tactic 2步 damageHits=1 stunned=1`。
- 证据补录 3 条：`EV-495-V5-SRC-FIXTURE-V5SCENES`（1217 行最终夹具）、`EV-495-V5-ATOM-PLAYER-EC7`、`EV-495-V5-ATOM-PLAYER-BL73`（player_injected L2，不挂行 evidence_ids）。
- 原子引擎有真 Player L2 定向读数的卡增至 **7 卡 13 行**：ASH45 2、AM42 2（v2，每卡两行组合逻辑一次出牌均观测到原子事件/计数）；TL44 2、GOF98 2、AM74 2（v4，DLL `01161f38…`）；EC7 1、BL73 2（v5，DLL `6a62f0ac…`）。仍非批验收／用户核销，不改进度分子。

## 三、v6 分诊（只读 `_tmp_view/s495_agents/atom_triage2/REPORT.md`）

- 全池未开工整卡待开工 630 卡／1161 行，精确签名 610 种＝长尾；唯一同时满足整卡闭合、固定值、无随机／选择、复用现成原语、旧负断言触碰少的成片簇＝**纯增益战术 AddStats／AddTrait 组合**。推荐核心永久批 P1+P2 六卡十二行；同原子限时 T2 六卡（DA50／TAU43／e01e…／GOF101／TAU74／SAU44，其中 SAU44 触碰旧负断言）列为后续波未做；可选单位红利 SOR27／GSC69 会翻旧 notOurs 未做。其它 Heal／Draw／Mana／Summon／Create／Destroy 未见更大更干净簇。
- 原版关键证据（执行代理复核）：`CardScript__AddEffect.c:461-697` case3 只读 trait／traitValue／时限／extrinsic／合并键，从不读 melee(+0x48)／range(+0x50)／armour(+0x58)／cost(+0x68)；唯一 +0x60(healthChange) 读取在 `:471-472` 仅 trait==430 守卫，本批 trait 集合不可达 ⇒ **bt3 行携带的固定 melee/range 增量是休眠残值，不施加**（AM45 row1 的 +2/+2、UM33 row1 的 +2；对照 case1 addStats `:331-457` 才是消费属性）。`FilterMethods__CheckIfMeetsCriteria.c:304-312`：`excludeRace` 实为 keywordFilter 取反旗标——`excludeRace=0` 必须有该关键词，`=1` 必须没有；`RawCardScript__IsKeyword.c:5-7` 比 raw keyword(+0x98) 全等。`GetTargets.c:747-760` ta90 只把 chosen 入池再公共筛；`ta10` `:972-989` 建本方池后公共筛，maxTargets0 不裁。`TbApplyTrait`（`StructuredAbility_TraitBuff.cs:534-600`）既有唯一 trait 原语：残骸拒 bt3、同 trait 同刻 add 合并、发 StatusApplied／GetsShield，仅限时记录 TempBuff；本 lane 永久 ⇒ 不建 TempBuff。

## 四、v6 交付（+12 行，已落账）

**产品改动（2 个文件，零其它 Core 热改；旧 v1–v5 行为／日志／计数／ForTest 口径不变）**
- `Core/StructuredAbility_AtomEngine.cs`：1517→**2089 行**（CRLF；对 v5 +577／-5；md5 `d60d76aa3343f6ba3523a69a64310d82`）。新原子名 `AddTrait`；新独立 lane `tactic_body_buffonly`；`TryCompileTacticAtomPlan` 先试 v6 再走旧 v2 `targeted!=1` 拒；执行入口仅本 lane 转 `TryExecuteStructuredAtomBuffOnlyTactic`。
  - 不认卡号：六对规则卡机读 canon 固定快照（`_atomBuffOnlyCanonPairs`＋ targeted 表 `{1,1,1,0,1,1}`）＋ truth 逐格显式复核＋运行期投影逐格闸：`TriggerAbilityRowsOf(0)` 恰两行 `{Ab0,Lg0..1,Ca30,Pa0}`；`AbilityBuffsOf` 恰两行按 `(Ab,Lg)` 配对，`IsHandBuff=false`，buffType／trait／traitValue／四增量／五项时限位／旗标逐格等于 truth（AM45／UM33 row1 的休眠 stats 投影仍在，须等于 truth且执行忽略）；damage 全0；heal／mana 无行；summon 全零占位中性；conditions／acting／level 空；普通卡运行期 `Ta/Fm/Mult=-1` 哨兵不读。任一漂移／判不了整卡 false 零计数零状态回落旧路。
  - `AtomPermanentAddTraitWhy`：buffType3；trait ∈ 封闭集合（本批实际 70 stealth／80 shield／220 bloodThirst／350 blast／930 concussive／980 vanguard；460／1240 预留 map 不放宽到未见卡）；traitValue 纯存在词必须0、数值词仅 trait350 取 1/2/3（本批 AM50=3）；永久（until*全0）；禁止 doNotStack／markOfChaos／daemonHost／mutation／extrinsic／permanentBuff／newRace／costChange／randomValueChange／effectName／effectText／enchantment 等；**休眠属性**仅允许固定非负 melee／range（vo0）且逐格等于 truth、不施加；armour／health／动态 vo 一律拒。AddStats 行沿用永久四格固定增量正数口径。
  - 目标形状：`ta30_chosen` 取 chosen 不筛；`ta10_friendly_minions_kw5`（TAU73 两行，复用波3 `ResolveStructuredDamageHealWave3Targets` carrier=null：友方在场非残骸部队∩keywordId5，不含督军／敌方／非步兵／残骸）；`ta90_friendly_minions_kw10`（AM50 row1 及 GOF72：仅 chosen 入池后 `TargetCriteriaEval.Matches` 友方非残骸部队∧Vehicle）；GOF72 row1 同池 `excludeRace=1` ⇒ 必须非 Vehicle（与 row0 互斥：Vehicle→只 BloodThirst；非 Vehicle→只近战+2）。
  - 执行：逐行独立解算目标表并全部解齐（任一步判不了整卡回落）→ **整表 Synapse 守卫**（chosen 或任一 ta10 目标带 `KeywordTable.Synapse` ⇒ 计数前整卡 false，零计数零状态让回旧复读路；TAU73 目标表普通步兵在前、突触在后亦整卡零施加）→ 按 truth 行序逐目标：Stats 行 `ScbApplyAddStats(ctx,t,row,fold:1,by)`；Trait 行包装瞬时 `StructuredTraitBuffRow{CardId,Name,TraitNumber,TraitValue,Expiry=TbPerm}` 调既有 `TbApplyTrait(ctx,t,w,owner,source,by)`。0 RNG；fold1。
  - 计数沿用 `_atomKit` B492ATOM kit 未新增名：`executions` 每卡1；`steps` 每行1；`buffed` 每次成功施加（Stats／Trait 各按目标次数，TAU73 N 目标两行共 2N）；`declined` 仅两行合计 0；`applied`／`stunned` 本 lane 恒0；`drift` 投影不符。日志 `原子引擎[AddTrait]·CARD·stepN`／`[AddStats]·CARD·stepN` 逐目标 before→after＋末尾 `原子引擎[…+…]·CARD·tactic …（buffHits=N）`。
  - **只读审计快照 API 版本化（主对话接受）**：通用 `StructuredAtomSnapshotForTest` 原体抽为 `AtomSnapshotFromPlan`，通用面对 v6 lane 返回空，仍只报 v1–v5（旧 B496:153 `v5Totals 18卡25行` 原文件未改仍绿）；v6 专报新 `StructuredAtomBuffOnlySnapshotForTest`；新只读门 `StructuredAtomOwnsBuffOnlyTacticForTest`。仅测试审计面，不影响产品行为；若日后要统一总账可两行小改并同步 B496/B497。
- `Core/StructuredAbility_TraitBuff.cs`：1079→**1081 行**（LF；md5 `5f2c1f49a90cbfbe6c2f80ec9409d2fd`）。**唯一共享点扩动**：`TbTraitKeyOfNumber` `:232-233` 新增 `case 930: return "concussive";` 与 `case 980: return "vanguard";`（原表 13 词缺这两号；纯存在词内部值走既有 `TbInternalValue(0)=1`）。未加 460/1240（460 已在表内；1240 本批不用）；`TbApplyTrait`／`ApplyTraitEffect`／TempBuff 语义零改；旧 B476／B477 家族 Unity 复跑与 ownerprobe 全绿。

**新断言 `Editor/B497_AtomBuffOnly_Assert.cs`**（新增 1161 行 LF，md5 `086fd6e03640c480df2b6bdaeed83e07`，Tag `[B497ATOMBO]`；`.meta` Unity 生成）：**464 条**＝host2／DATA111／POS107／EDGE74／NEG170。
- POS（全真手牌自然 `RuleCore.PlayCard`，每例 code OK、离手进弃牌、扣真实费用、RNG index 不变、Applied0／Stunned0／Drift0、仅 3 条原子日志按 step0＜step1＜summary、无旧路第二条）：
  - **AM45**（费2→18）：基础3攻/1远/0甲/4血 → Attack 3→5、Ranged 1→3（各+2非+4）；`concussive` KwValue0→1、记录1条值1永久 TempBuffs0 StructuredW2 true；旧错键 `concussion` 不存在；exec1 steps2 buffed2；两回合后仍 5/3 且 concussive1。
  - **UM33**（费1→19）：Attack 3→5、Ranged 仍2、Armour0、Health4/4（休眠 melee+2 未施加）；`vanguard` KwValue1 记录1条值1永久；exec1 steps2 buffed2。
  - **SOR40**（费2→18）：四属性 2攻/1远/0甲/5血全不变；`shield` 与 `vanguard` 各新挂1层1条记录值1永久（顺序 shield→vanguard）；exec1 steps2 buffed2。
  - **TAU73**（费2→18，targeted=0 自然自动选靶）：友方步兵 INFA Atk2→3、INFB Atk1→2 各得 stealth1 永久；友方 Vehicle／Beast／Infantry 残骸／敌方 Infantry／双方督军全不变；exec1 steps2 buffed4；真实卡 ASH62→Atk2→3+stealth、ASH81 Vyper 不变 buffed2。
  - **AM50 Vehicle chosen**（费3→17）：Armour0→1，`blast` KwValue0→3 记录1条 TraitValue3 永久 TempBuffs0；exec1 steps2 buffed2；非 Vehicle chosen：Armour0 不变只 blast3、row1 0/0、buffed1 declined0，旁观友方 Vehicle 不被选。
  - **GOF72 Vehicle chosen**（费3→17）：Atk 不变无近战，`bloodthirst` KwValue1 记录1条值1永久；row1 0/0；buffed1。**Infantry chosen**：Atk2→4 Rng1 不变无 bloodthirst；row0 0/0；buffed1。真实卡自然出牌：ASH62(Infantry) 得+2 近战无 bloodthirst、ASH81(Vehicle) 得 bloodthirst1 attack3/rng1 不变，两卡互不干扰。
- EDGE：TAU73 全场无友方步兵 → 自然出牌 code OK 扣2、exec1 steps2 buffed0 declined1、两行 `生效 0/0（目标表为空）` 零状态零 RNG。AM50/GOF72 ta30 或直调边界：敌方 Vehicle／双督军 chosen row0 照挂 blast3 但 row1 不加甲；友方残骸／已死／null → 原语拒、declined1 零状态；chosen=null 两行空 declined1 不自动挑旁观者。AM45 残骸被 ScbApplyAddStats（无 healthChange 拒）与 TbApplyTrait（残骸拒 bt3）双拒 declined1；AM45 自然指督军格被既有 CanPlayTactic 拒 code18 不扣费不离手零计数。重复叠加：SOR40 第二次 shield／vanguard 仍各1条记录值 1→2、buffed累计4、跨回合仍在；AM50 同 Vehicle 第二次 blast 记录1条值3→6 KwValue3→6、Armour1→2；已有 blast1 再吃 AM50 → 新记录值3、总 KwValue1→4（沿用 TbApplyTrait add 口径）。Synapse：直接入口六卡全 false 零计数零状态零 RNG（TAU73 普通步兵在前、突触步兵在后也整表零施加）；自然手牌 AM45／AM50／TAU73 带突触 → 原子零计数零施加，旧 `突触（Synapse）` 正文接管（旧路按自己的近似效果改写，非原子施加）。
- NEG：六卡走关键词入口 false；AM25／EC7／SOR27／GSC69／EC19／AM29 走战术入口 false；17 个邻形／限时邻形（GOF100／UM42／TL45／SOR46／GOF38／DA50／TAU43／e01…／GOF101／TAU74／SAU44／ASH39／TAU45／ASH63／SAU43／GOF36／GOF43）战术入口全 false 零计数零状态；旧 v4 TL44 直接入口仍 claimed fired2 buffed2 快照 lane 不变；**运行期投影漂移 33 例**（trigger 行 Ca／Lg、buff row1 TraitValue／Trait 号／休眠 Melee／Range／四增量、criteria ta／FriendlyUnits／IncludeHero／IncludeSelf／ExcludeRace／KeywordFilter、untilEndOfTurn／Extrinsic、damage／heal／mana 注入等）全部 `!claimed fired0 Exec0 Steps0 Buffed0 Declined0 Drift==1` 三单位指纹／RNG不变零原子日志，恢复后再认领；**truth 漂移 37 例**（增量、trait 号、traitValue（含纯存在词0→1与 blast 3→2/4）、休眠 melee／range、时限位、permanentBuff、targetsAffected／friendlyUnits／includeHero／includeMinions／keywordFilter／excludeRace、fm、trigger／ctx、targeted 0→1 等）全 false ZeroCounts Drift0，恢复后再认领仍 ZeroCounts。
- 首跑：B497 首次可跑 457/7，两处均为断言笔误（`neg.keywordEntry.v6TacticNotClaimed.*` 把 noSelf 判写反成 `!noSelf`；`neg.oldLane.v4TL44` fired 误写1，实际旧 v4 fired=buffHits=2）→ 只改 B497 断言后 464/0/0，产品未因红改。开发期 scratch 六卡自然出牌首次即全符合预期。
- 规范键/数值：trait930 `concussive`、980 `vanguard`、70 `stealth`、80 `shield`、220 `bloodthirst`、350 `blast`（值取 traitValue）；本批无 460／1240 新卡。

**台账**（脚本 `_tmp_view/s495_atoms/update_ledger_s495_v6.py` 幂等）：12 行 → `已实现(Editor绿)`／`current_owner=atom_buffonly_addstats_addtrait`／`owner=主对话会话495（第四段·原子引擎v6 AddTrait纯增益战术/Editor L1）`／evidence_ids `EV-495-V6-ASSERT;EV-495-V6-OWNERPROBE;EV-495-V6-RERUN-AFFECTED;EV-495-V6-RULEENGINE-FULL;EV-495-V6-SRC-ATOM;EV-495-V6-SRC-B497;EV-495-V6-SRC-TRAITBUFF`。evidence 241→**248** 数据行（+EV-495-V6-ASSERT／OWNERPROBE／RERUN-AFFECTED／RULEENGINE-FULL／SRC-ATOM／SRC-B497／SRC-TRAITBUFF；EV-484-OWNERPROBE-PROGRAM 刷新哈希并注【495-v6更新】）。progress 重生成：465／1814＝25.63%，官方全行绿卡 284，未开工 1339，部分127，全未开工624，免测85，GAP0。旧负断言冲突：本批六卡无任何旧断言触碰；B492–B496 旧文件一字未改。

## 五、未证／风险／下一步

1. v6 **仅 Editor L1**：无 v6 六卡的 Player 定向/自然局动态读数，无 L0a 原版对拍；最终 DLL `4b3e345c…` 重建成功但尚未实跑。同步 `ScbApplyAddStats`／`TbApplyTrait` 与原版 AddEffect 入队后逐拍中间态不宣称等价（沿用 v4/v5／B03 边界）。
2. **GOF72 UI 层未证**：旧 EffectText 把正文解析为 `chooseone` 且 `PickTarget=null`（truth targeted=1 未反映到旧文本选靶提示）；`RuleCore.PlayCard(ctx,0,idx,targetSlot)` 已实测可给 chosen，但真实 Unity 点击/拖拽若给 chosen=null，本 lane 合法 declined1 空过（不崩不半执行）。需要时按 truth targeted 评估窄修表现层/预检或做 Player 定向验证；本轮按白名单未改 EffectResolver／GUI。
3. **Synapse 让路**后旧正文链会按自己的近似效果改写目标（AM45 旧键 `concussion`、AM50 legacy blast/armour、TAU73 旧路近似 buff 普通+突触两者）——原子侧零计数零施加属实，但整卡最终状态非「无效果」；属既有旧正文覆盖范围，未在本批修。
4. 直接入口边界：ta30 不筛，AM50/GOF72 给敌方或督军 chosen 的施加只出现在直调 ForTest；自然 CanPlayTactic 旧文本 spec=troop/own 限制友方部队（AM45 指督军格 code18）。不代表原版 UI 允许该操作。
5. 数值 trait 叠加（blast3 两次→6；blast1+记录3→4）沿用既有 `ApplyTraitEffect` add 语义，非本批新证的原版动态；若原版另有上限/取最大规则归 UnitState/TraitBuff 线统一复核。
6. 只读审计快照 API 版本化已由主对话接受（测试面，非产品）；通用面继续只报 v1–v5，v6 用专用面。若后续批次要统一总账，小改两行并同步 B496/B497 期望即可。
7. 下一步候选：v6 同原子**限时 T2 第二波**（DA50／TAU43／e01e8e93…／GOF101／TAU74 五卡 10 行无冲突；SAU44 +2 行需主对话裁定改旧负断言）→ 理论 +10/12 行至 475/477；可选单位红利 SOR27（+2 行）／GSC69（+3 行）须裁定改旧 notOurs；或先补 v6 六卡 L2 定向（真手牌 AM45／SOR40／TAU73／AM50 等较易布置；GOF72 可顺带验证真实 UI 选靶）。用户说收尾才 commit+push（失败只试一次）。

## 六、工作区最终清单（v6 落账后，全部未提交、未推送）

- 已跟踪修改：`CardPresentation/Core/BattleDirectedFixture.cs`（1217 行，md5 `5c1a9eff…`）；`RuleEngine/Core/StructuredAbility_AtomEngine.cs`（2089 行，md5 `d60d76aa…`）；`RuleEngine/Core/StructuredAbility_TraitBuff.cs`（1081 行，+2 map，md5 `5f2c1f49…`）；`RuleEngine/Editor/B492_AtomEngine_Assert.cs`、`B493_AtomCompose_Assert.cs`、`B494_AtomAddStats_Assert.cs`（v5 负向范围适配）；`Unity/工具/ownerprobe/Program.cs`、`README.md`、`ownerprobe.csproj`；台账 `ability_rows_v50.tsv`、`evidence_index.tsv`、`progress_summary.md`；施工手册 `战斗引擎子代理施工手册_v0.5.md`（r17、r18、r19）。`B495` 是首段新增未跟踪文件（v5 时授权改 `:525` 一行）。
- 新增未跟踪：`Editor/B495_AtomBuffOthers_Assert.cs(+.meta)`、`Editor/B496_AtomEc7Bl73_Assert.cs(+.meta)`、`Editor/B497_AtomBuffOnly_Assert.cs(+.meta)`、三份报告（首段、续段、本第四段）、`交接_第四百九十五会话.md`。
- 历史 `?? .claude/worktrees/` 未动；`_tmp_view/*` 不入库；`GraphicsSettings.asset` 构建副作用已恢复不在改动内。
- 收尾提交建议：主提交含产品（AtomEngine／TraitBuff／Fixture）＋三张新断言与 meta＋ownerprobe＋台账＋手册；docs 提交含三份报告与交接；推送失败只试一次。
