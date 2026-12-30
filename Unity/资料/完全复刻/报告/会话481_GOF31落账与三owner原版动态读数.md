# 会话481 · GOF31 整卡3行落账（FollowUp410 新 owner）+ UM82/SAU52/GOF97/GOF31 原版动态 L0a 定向读数（2026-12-30）

> 延续 `交接_第四百八十会话.md`。用户令「按照你的建议执行」：先补动态验收，再做 GOF31 整卡3行瘦身试点并记成本账。
> 用户于本会话末下达收尾口令：已 commit + push；功能/文档主提交 **`b903c22c`**（37文件 +7217/−39，含会话480全部未提交内容+会话481全部改动），已推 origin rc0；本报告/交接的状态回填为随后 docs 提交（最终 HEAD 见 `git log -1`；收尾/核销核对见 `交接_第四百八十一会话.md` §六）。

## 一、结论速览

- **GOF31 Cloud of Smoke 整卡3行已实现并 Editor 实跑绿**：新 owner `StructuredAbility_FollowUp410.cs`（611行）+ `B481_FollowUp410_Assert.cs`（主对话修正夹具后823行）；`B481_FollowUp410_Assert.Run` **run2 154/0/0**（run1 142/5/0，五红全为 Editor 夹具假设，产品 owner 一字未改）。
- **台账推进 +3 行**：已实现(Editor绿) 376→**379 / 1814 = 20.89%**（active36、normal343；B04 80/328、B12 1/63、B13 6/21；官方全行绿卡 249 张）；**批验收仍 0 行/0 卡**，状态只到 Editor L1 实现级。
- **相关回归全绿**：T9 73/0/0、Codex145 49/0/0、SelfDestruct52 89/0/0、Mob300 81/0/0、Mob97 107/0/0、B116W27 69/0、TraitBuff 221/0/0、全量 RuleEngineTest **17368/17368**。
- **原版动态 oracle（L0a）新采 10 试次**：覆盖 UM82、SAU52、GOF97 Mob 三张会话480新 owner，并把新落的 GOF31 也做了原版动态读数（见 `_tmp_view/s481_dyn/oracle/FINDINGS.md`）。全部为**原版侧定向测试剧本**，不是自然发牌，也不是原版↔复刻同剧本逐拍对拍。
- **Player 重建**：`PlayerBuild.Run` Success；新 DLL md5 **`04d24ce7a554fb0952684c066e91f0ad`**（9,042,432 B，含 GOF31 + B480 三 owner 符号）。旧 `c4689859…` 被覆盖（证据仍保留）。
- **复刻真 Player 自然局**：旧 DLL 1 局 rc0；新 DLL 1 局指定复跑 rc0 + 10 局循环中 8 局 rc0、**2 局在结算落盘并收工后引擎 shutdown 阶段退出码 3221225477(0xC0000005)**（同 DLL 多局 rc0；登记 **issue B00-I001**，未定位，不改产品）。自然局里 **UM82/SAU52/GOF97/GOF31 四张卡的 owner 动态触发证据仍为 0**。

## 二、原版动态 L0a 定向读数（详见 `_tmp_view/s481_dyn/oracle/FINDINGS.md`）

对象：`E:/warpforge/WarpforgeOffline.exe`（`WF_ENV_ORACLE_DIR=_tmp_view/s481_dyn/oracle`）；每卡新进程→练习局→stage50；只用原版探针既有测试剧本 op：`battle.add_hand/add_unit/add_mana/act/end_turn/trait_dump`。原始逐步读数 `results/<tag>.json`，回包 `runs/<tag>/`。`battle.play_card_ui` 对 UM82 只回 queued 未执行，实际用 `battle.act` 合法动作表 playCard。

| 卡 | 试次（起点为原版实测，非人为假定） | 动作 → 原版读数 | 支持的结论 |
| --- | --- | --- | --- |
| UM82 | `UM82_A_exact`：turn1 hhp 35/30 空场 | add_hand UM82，mana→7/7，打 UM82(费7)→法力0；UM82 7血入场；敌方督军 30→**27**（−3，两拍）；己方35/UM82不变 | 付费余0触发；外层=督军+UM82 两模板，各对唯一敌掷1–2，合计3 |
| UM82 | `UM82_B_leftover`：turn1 35/30 空场 | mana→8/8，打 UM82→法力**1**；敌方督军≥7s 保持**30** | 未花光法力不触发 |
| UM82 | `UM82_C_inplay`：turn1 35/30 | mana→8/8，打 UM82（余1，敌方仍30）；再打 BL1(Chaos Spawn 费1)→法力**0**；敌方督军 30→**26**（−4）；己方 UM82+BL1 | 已在场 Codex 由**别的牌**花光最后法力触发；外层=督军+UM82+BL1 三模板合计3–6取4 |
| SAU52 | `SAU52_B_none`：turn1 35/30 空场 | 无 SAU1，mana→5/5，打 SAU52(费5)→0；敌方督军保持**30** | 无己方 SAU1 不触发模板 |
| SAU52 | `SAU52_A_one`：turn2 33/29，敌方原有 TAU5(Kroot) hp2 | 加己方 SAU1×1；mana→5，打 SAU52→0；SAU1消失；TAU5 hp2**被击杀消失**；敌方督军保持**29** | 1只甲虫→随机命中合法敌之一，固定3点（打死2血TAU5）；甲虫自毁 |
| SAU52 | `SAU52_C_three`：turn2 33/33，敌方原有 ASH7 hp3 | 加 SAU1×3；打 SAU52→0；三只全消失；敌方督军 33→**27**（−6）；ASH7 hp3→0/离场（waystone 转残骸） | 3只各触发1次×3点=总9；本次2发督军(−6)+1发ASH7(−3致死)；固定3不掷伤害骰 |
| SAU52 | `SAU52_D_mixed`：turn2 33/33，敌方原有 ASH7 hp3 | 加 SAU1×2 + 敌方 UM6×1(hp3)；打 SAU52→0；两只甲虫消失；敌方督军33不动；UM6消失（−3致死）；ASH7 稳定读数 hp **1**（waystone 残骸形态） | 2只→两发各3分别命中UM6与ASH7，两发均未打督军；残骸仍列敌方列表 |
| GOF97 | `GOF97_A_hero_melee`：turn2 33/29 | 加 GOF97(13血)+GOF1(2血)己方；敌方 UM6×2 hp3；我方督军 Anvirr Keltoc **近战**打敌UM6 id67；结果：敌方督军29→**28**；另一UM6 3→**2**；目标UM6先3→1后被击杀离场；GOF97仍13、GOF1仍2；我方督军33→31（被UM6反击2） | 同侧另一单位（督军亦算）近战攻击→在场 GOF97 Mob 对敌督军+全部敌部队各1点（含被宣告目标）；来源GOF97；旁观友军不受伤 |
| GOF97 | `GOF97_B_hero_ranged`：turn2 33/29，开局敌方已有 TAU66 hp3 | 加 GOF97+敌方UM6×2；我方督军**远程**打TAU66 id2；结果 TAU66 3→**1**（只吃远程2点）；敌方督军保持**29**；两UM6均保持**3**；我方督军33→32（反击1）；GOF97仍13 | 远程攻击不触发 Mob（无1点溅射到督军/其它部队） |
| GOF31 | `GOF31_A_twoveh`：turn2 33/33 空场，手牌7 | 加己方 Vehicle ASH32(id64 8血)+AM26(id65 5血)；敌方 UM6×3(id67/68/69各3血)；mana2/2 打 GOF31(费2)→0；trait_dump(blind=975/Atlas_trait_icon_blind)：施放前三敌均无；**t1 先见 id69 带blind**；稳定后(t5)**敌方督军(id0)、id67、id69 带blind，id68无**；敌血全3不变；己方 ASH32/AM26/督军无伤无盲 | 初发4个合法未盲敌（hero+3部队）随机1先落盘；follow于墓地过闸后，2辆己方 Vehicle 部队各触发1次模板，本次两次模板各命中另两敌→共3个不同目标被盲；敌督军可中；无血量变化(opt17非治疗) |
| GOF31同上 | end_turn 后轮询 state+trait_dump | t=1.2s进入turn3(pturn=false)：督军/id67/id69仍带blind；整个敌方回合至t=34.7s一直带blind；**t=37.1s仍turn3、pturn=false时三人blind图标同时消失**；t=38.3s进入turn4我方回合 | blind撑过敌方整个回合；在**敌方自己回合末**由 OnTurnEnd +0x56 支摘除(A097)，早于施放方下回合开始；不提前在敌回合开始撤、非永久 |

- 级别与限制：以上均为 **L0a 原版动态**（原版二进制执行真实规则；测试剧本注入仅用于构场景）。结论只覆盖所采场景，不外推随机分支；SAU52 两骰（闸预检+逻辑选靶）的 RNG 次数原版探针不可见，未动态断言；UM82 敌方部队/残骸被选中、将死边界、死因未采；GOF97 残骸目标/多只Mob/自身攻击未采；GOF31 重复命中分布未动态证（当前只读去重后的 currentTraits）。
- 复刻侧对照目前是**机制/静态模型对照**（owner 按原版反编译+A040–A097 写），不是同剧本逐拍对拍。

## 三、本会话落地：GOF31 整卡3行 FollowUp410

- 认领：`GOF31\|normal\|0\|0`（B04 初发盲 ca30 buffOthers）、`GOF31\|normal\|0\|1`（B12 ca320 只排 follow）、`GOF31\|normal\|1\|0`（B13 trigger410 ctx30 Cemetery ca260→模板 cde6…）。只此一张卡三行，不认 SW56/其它410/ca320/ca325。
- 新增：`Core/StructuredAbility_FollowUp410.cs`（611行，md5 `3796e1c924c08dcfb247cae5f79f5ba7`）+ `.meta`（Unity 导入生成）；`Editor/B481_FollowUp410_Assert.cs`（主对话修正后823行，md5 `e8a77147451712ca7764497064742283`）+ `.meta`。
- 热文件只两处最小钩子：
  - `Core/StructuredAbility_GatedTrait.cs` +2行（md5 `7039f3a2483b560c0b86f996d5a73f49`）：`RunTacticBodyOpsWithGatedTraitR2Owner` 在 SAU52 调用后问 `TryExecuteStructuredFollowUp410Tactic`；命中即整卡返回，旧 `ResolveOps` 不跑；未命中/漂移原样下落。
  - `Core/CardAbilityDispatch_B116.cs` +3行（md5 `8168b0f913861f8a7e23d842320819fb`）：`DispatchCardAbilityRows` 的 trigger0 行循环 `row==null` 后，对 `Ca==320 && trigger==0 && tacticPath` 先问 `TryExecuteStructuredFollowUp410Follow`；命中 `fired++; continue`（旧 `DispatchCardAbility320` 不跑），未命中/漂移旧 B116 逐字不变。
- 机制/实现要点：
  - 初发：己方/敌方按 truth 36格闸；敌方在场 hero+minions 未带 blind 者随机至多1（N>1 恰掷1次 `GetRandomInt(0,N)`，N∈{0,1}不掷）；局部 `Fu410ApplyBlind` = `TbApplyTrait` 同款 `ApplyTraitEffect(timingBits 0x02)`+`TempBuff UntilMyNextTurn`（内部层数1；不改 B115/B97W2/TraitBuff/TimedStatBuff 文件/白名单）；`healthValueOptions=17` 是 SO 残留返回0，不产生治疗；ca320 行 buff/criteria/fm 全休眠不施加。
  - follow：cardax 出队时先过 `ps.IsInCemetery(inst)`（ctx30 墓地真状态；含放逐闩）；不过→Ctx30Rejects++、不发事件、不跑模板、无副作用（仍算本 owner 认领，不让旧 B116 补发表演拍）；过→复用 `EmitFollowUpResolution` 发1拍。
  - ca260：轮数1（multiplier any→1、fm1不乘）、chance100必中不掷、模板 raw=logic.buffEffect.enchantment→`cde6b147d68431341a6408b7720ca460`（truth+运行期 `FindEnchantmentTemplate` cardType20、trigger0单行 ca30 Ta10 Fm1 Pa0、36格、abilityBuffs唯一行 addTrait blind untilPlayerTurnStart 全闸）。外层=己方在场非残骸 Vehicle(10) 部队（includeHero=0/includeRemnants=0，不含督军/残骸/非载具，maxTargets0不裁不掷），按目标表序每辆以 T 为 this/acting 调模板 ca30：**先只解算选中目标收 pending（不落盘；同一未盲池，互不可见，可重复命中）→全部选完后再按序 `Fu410ApplyBlind` 落盘**；重复命中同一目标 ⇒ KwValue/TempBuff/合并记录同增层数；RNG=`[N_init>1]+Σ_载具[N_tmpl>1]`。
  - blind 到期口径（实读细化，已按原版+原版动态采信）：外层/模板 buff 都自带 untilPlayerTurnStart1；原版 `OnTurnStart.c:123-126` 在持有者本方回合开始置 `BlindedAtStartOfTurn(+0x56)=1`（仍盲），`OnTurnEnd.c:130-134` 的 +0x56 支在**敌方自己回合末** RemoveActiveEffect(0x3cf)+RemoveTrait(0x3cf)。故可观察=撑过敌方整回合、敌回合末先摘，施放方下回合开始时已恢复。AddEffect 强制的 +0x35 未单独建模（+0x33/本引擎 UntilMyNextTurn 与 +0x56 更早生效，静态无可观察差，未动态分离证）。`GOF31_A_twoveh` 原版动态直接看到 turn3 敌方回合内 t=37.1s 清除、t=38.3s 才进 turn4。
  - 边界如实：入队时序用「pending后批量落盘」等价建模，非通用动作队列重写；RNG次数/范围/分布/终态/到期已断言，未宣称队列中间态表现事件逐拍等价。形状/模板任一漂移整卡回落旧路，不半执行。
- 新锚点入 atlas：**A096**（`CardScript__OnTurnStart.c:123-126`，token `*(undefined1 *)(param_1 + 0x56) = 1;`）、**A097**（`CardScript__OnTurnEnd.c:130-134`，token `CardScript__RemoveActiveEffect(param_1,0x3cf,0);`）；锚点 95→**97**，`wf_rulecard.py verify` PASS 97/97 ok（md5 `13518b8cf9593cd7f182cac8d0a49c92`）。手册升 r6（§五加本 owner 行 + 尾 r6 记录）、README 计数 97/变更记录、skill 无需改（工具仍 v0.4.0 未动）。

## 四、Unity Editor 实跑

- 子代理交付仅 scratch（`_tmp_view/s481_gof31_agent/`，REPORT 49行）；主对话逐文件审核/合并，未跑 Unity 的子代理仅 Roslyn 类型检查0 error。
- `B481_FollowUp410_Assert.Run` **run1 = 142 pass / 5 fail / 0 gap**（rc0，日志 `_tmp_view/s481_runs/B481_FollowUp410_Assert_run1.log`）。逐条核实五红**全是 Editor 断言夹具假设错误，非产品语义**；主对话只订正断言，产品 owner 文件 md5 未变：

| run1 红项 | 根因（实读） | 只改 Editor 断言的订正 |
| --- | --- | --- |
| ZERO.cardGoesToCemetery.normalCtx30Path（discard=1） | `Ready()` 里 `BeginTurn` 抽了1张 PAD 留在手牌，旧断言要求 `Hand.Count==0` | 改为断言手牌不含 GOF31 且弃牌堆唯一一张是 GOF31，并输出 hand/gof 计数诊断 |
| CONSEC.secondPlay…twoDiscarded（discard=2） | 同上：两张 GOF31 都已正确进 Discard，但手牌仍有1张 PAD | 同上口径：Discard==2 且两张均 GOF31、手牌无 GOF31 |
| THREE.fixture.realVehicles… | 诱饵非载具 BL26 放在 slot 4，而 `BoardSpec.WarlordSlot=4`，`PlaceReady` 拒放返回 null | 诱饵改放 slot 5（1/2/3 为三辆载具、0/4–8 其余合法格），并补各对象非空诊断 |
| DRIFT.template.runtimeWrongCardType0.TemplateReadyFalse（found cardType=-1） | 新 `new CardDef(...)` 的 `CardType` 默认 -1，只有 `CardDatabase.Parse` 才 Attach；旧断言要求假模板卡种==0 | `badDef.AttachCardType(0)` 显式钉成 CardTypeOptions.Minion=0 的假部队模板（仍是错卡种漂移） |
| DRIFT.cost99.oldB116FollowEventStillEmitted（evDelta=0） | 合成 cost99 伪卡旧正文路仍生效（实测 legacyBlindLayers=2、rngDelta=2 m带blind kw2），但它没有 runtime 解析行，旧 B116 不发 FollowUp 表演拍（真实模板漂移路 followEvents=1 通过） | 该条改为断言「旧文本路仍生效」：legacyBlindLayers≥1 且 rngDelta≥1（不要求伪卡产出它本没有的 B116 表演拍）；结构化计数全0/无半执行的断言原样保留 |

- **run2 = 154 pass / 0 fail / 0 gap**（rc0，日志 `_tmp_view/s481_runs/B481_FollowUp410_Assert_run2.log`）。
- 断言覆盖（DATA/行为两程序集实跑）：整副 canon 5 串+模板2串/运行期行/36格/模板abilityBuffs；0/1/2/3辆己方 Vehicle；真 ASH32/BL72/AM26 与真非载具诱饵 BL26/BL2；敌方督军+部队混合；重复命中分布与 RNG Δ次数/范围（含填值0/1/2轮转 double 目标、初发目标不再被模板选）；已盲排除；N=0/N=1不掷；直至敌回合末的限时到期（EXPIRY 段）；ctx30 手牌拒绝 vs 墓地通过；连打两张/多局；cost99 与运行期错模板两类漂移回落；旧 owner 多张真卡不被抢（T9 ASH43/ASH46/GOF41、UM82、SAU52、GOF97、Mob300、TraitBuff、TimedStatBuff）。唯一非 PlayTactic 边界段 CTX30 经 B116 自己的 `DispatchCardAbilityRowsForTest` 派发门；其余正例全走真 `RuleCore.PlayTactic`+真卡池。
- 合并后回归（各独立 Unity batchmode，日志 `_tmp_view/s481_runs/*_final.log`）：

| 套件 | 结果 |
| --- | --- |
| B481_FollowUp410_Assert | run1 142/5/0 → run2 **154/0/0** |
| B479_TriggerEffects_Assert（T9） | **73/0/0** |
| B480_Codex145_Assert（UM82） | **49/0/0** |
| B480_SelfDestruct52_Assert（SAU52） | **89/0/0** |
| B479_Mob300_Assert | **81/0/0**（expectedDrift=36） |
| B480_Mob97_Assert（GOF97 Mob） | **107/0/0**（expectedDrift=46） |
| B116W27_Assert（B116 派发） | **69 通过 / 0 失败** |
| B476_TraitBuff_Assert（TbApplyTrait 原语） | **221/0/0** |
| RuleEngineTest.Run 全量 | **17368/17368 全过**（含 B463 57/0、B462 82/0） |

## 五、Player 重建与真 Player 自然局

- `PlayerBuild.Run -batchmode -quit`：rc0，`PBLD === 构建结束：Succeeded ===`，耗时54s，Compile scripts 报错0（构建报告 errors486/warnings53 为既有 WFMatcap 着色器报错，同会话480）；副作用 `ProjectSettings/GraphicsSettings.asset` 已用构建前备份还原（git status 无此文件）。日志 `_tmp_view/s481_runs/PlayerBuild_s481.log`。
- 新最终 DLL：`_tmp_view/player/WarpforgePlayer_Data/Managed/Assembly-CSharp.dll` md5 **`04d24ce7a554fb0952684c066e91f0ad`**，9,042,432 B；二进制含 `TryExecuteStructuredFollowUp410Tactic`、`Fu410ApplyBlind`、`TryExecuteStructuredCodex145Keyword`、`TryExecuteStructuredSelfDestruct52Tactic`、`TryExecuteStructuredMob97Keyword`。旧 `c4689859…` 被覆盖。
- 真 Player 自然局（完全沿用 `-wfscene Battle -wfdrive -wfshot … -wfquit 240`，`WF_REPLICA_SAVE_ROOT` 各局 fresh 隔离根，`WF_BATTLE_TRACE_DIR`；无 `WF_AUTODRIVE_TEST_ENV`，无任何注入）：

| 运行 | 被测 DLL | 我方预组 vs bot 预组 | 结果 |
| --- | --- | --- | --- |
| `S481_NAT_DEFAULT` | 旧 `c4689859…`（B480三owner，无GOF31） | Offline Saim-Hann(ASH1) vs OrksDeck5「世界杀手」(GOF28，牌库含GOF31×2但旧DLL无GOF31 owner) | rc=0，31.8s，12步 Winner=2，turn=12，settled=1次，Exception行0；无B480/B481 owner日志；两副无UM82/SAU52/GOF97 → 仅默认回归 |
| `S481_NAT_GOF31_BUILD` | 新 `04d24ce7…` | Offline Saim-Hann(ASH1) vs OrksDeck1「绿色潮汐」(GOF29) | rc=0，31.9s，13步 Winner=2，turn=13，settled=1次，Exception行0；无owner日志 → 新DLL默认自然局回归 |
| `S481_NAT_GOF31_01` | 新 DLL | vs Da Red Waaagh（ORK_BOT_FTUE_EASY，无GOF31） | Winner=1 turn=12 settled=true trace_end已写；**退出码 3221225477**（已到「收工，退出 player」+SaveCenter写成功，末行 Input System…Shutdown）；owner日志0 |
| `_02` | 新 DLL | vs OrksDeck4「欧克技师」（含GOF31） | rc=0 28.1s Winner=2 turn=10；GOF31 整局滞留 bot 手牌，从未打出/入场/进弃牌 → owner执行0 |
| `_03` | 新 DLL | vs OrksDeck7「巨型砍刀」 | rc=0 30.2s Winner=1 turn=12 |
| `_04` | 新 DLL | vs Da Red Waaagh | rc=0 30.4s Winner=1 turn=12 |
| `_05` | 新 DLL | vs OrksDeck1「绿色潮汐」 | rc=0 29.9s Winner=1 turn=12 |
| `_06` | 新 DLL | vs OrksDeck3「戈夫是最棒的」 | rc=0 32.2s Winner=1 turn=14 |
| `_07` | 新 DLL | vs OrksDeck6「Gordrang」（牌库含GOF31） | rc=0 28.6s Winner=2 turn=10；GOF31 仅见1条 Draw（t_ms11160 turn2 P2牌库顶置deckDrawing→入手），无打出/other evt → owner执行0 |
| `_08` | 新 DLL | vs OrksDeck8「淬炼引擎」 | rc=0 28.4s Winner=2 turn=10 |
| `_09` | 新 DLL | vs OrksDeck3 | Winner=2 turn=13 settled=true trace_end已写+收工+SaveCenter写；**退出码 3221225477**；owner日志0 |
| `_10` | 新 DLL | vs OrksDeck6 | rc=0 29.1s Winner=2 turn=11；无GOF31打出 → owner执行0 |

- 十局循环全部 `battle_end settled=true`、`trace_end battles_seen=1 capped=false`、日志均到「收工，退出 player」且 SaveCenter 落盘成功；**退出码：rc0 ×8（02–08,10），3221225477(0xC0000005) ×2（01,09）**。两异常局（连同新DLL指定复跑 BUILD 共11局新DLL自然局：rc0×9、异常×2）均在收工后 shutdown 阶段，对局结果已落盘；两局 bot 牌组不含 GOF31，全11局无任何 B480/B481 owner 日志。旧中间DLL环境注入局曾有同型 settled 后退出码 3221225477（issues B01-I004/5/6）。已登记 **B00-I001**（P1/open/insufficient_evidence/owner unassigned）：不阻断 Editor L1 落账，但关闭前不得称该 DLL 退出阶段稳定或 Player 验收通过。未改产品去掩盖。
- 自然局结论（诚实）：**L2 owner 动态触发 0/4 卡**。复刻真 Player 的 UM82/SAU52/GOF97/GOF31 动态验证未取得；原版 L0a 读数已采，但缺复刻侧同场景应证。下一步若要做，需要：①新增默认关的测试专用 Player 剧本注入/驱动夹具（类似既有 WF_AUTODRIVE_TEST_ENV 的 🔶 仅测试口），在最终 Player 里对四卡定向构场取 trace/日志；或②构造含目标卡的合法隔离存档卡组并提高自然抽打覆盖；之后才能谈原版↔复刻同剧本逐拍对拍。

## 六、台账 / 证据 / 文档落账

- `ability_rows_v50.tsv`（md5 **`bd548609e1613ad278a75151589c8b5b`**）：GOF31 三行 → `已实现(Editor绿)`，`current_owner=structured_followup410_gof31`，`owner=子代理施工/主对话实跑落账`，`evidence_ids=EV-481-FU410-ASSERT;EV-481-RULEENGINE-FULL;EV-481-ORACLE-DYNAMIC-FINDINGS`；UM82/SAU52/GOF97 三行只追加 oracle 证据引用与【481补充】备注，状态未动；GOF97 Rally 两行仍 `未开工(待批)` 旧路。
- `evidence_index.tsv`（137行，md5 **`c2b95f7d4695bca9bb65c2cbed1eb810`**）：追加 18 条 — Editor：FU410-ASSERT(run2)、FU410-ASSERT-RUN1(红留档)、RULEENGINE-FULL、T9/CODEX145/SAUSELF/MOB300/MOB97/B116W27/TRAITBUFF 回归；build：PLAYERBUILD-LOG、PLAYERBUILD-DLL；player_natural(L2)：NAT-C4689859-LOG、NAT-04D24CE7-LOG、NAT-LOOP-SUMMARY、NAT-LOOP01-CRASH、NAT-LOOP09-CRASH；oracle(L0a)：ORACLE-DYNAMIC-FINDINGS。哈希均实算（sha256+md5+size）。
- `issues.tsv`（11行，md5 **`f365101aea88755486e4cc20a80cf082`**）：新增 B00-I001 退出阶段原生退出码异常（见 §五）。
- `progress_summary.md`（脚本生成，md5 **`a9358a2fb508333eb6b64e719d33bb68`**）：已实现(Editor绿) **379/1814=20.89%**；active36/normal343；B04 80/328=24.39%、B12 1/63=1.59%、B13 6/21=28.57%、B02 55/311=17.68%；全行绿官方卡249张；部分已实现119、全未开工665、GAP1、免测85（官方1129卡口径）；批验收通过0行/0卡。`check_ledger.py` **PASS errors=0 warnings=0 passed=28**；`--verify-hashes --no-write` **PASS errors=0 warnings=7 passed=29**（冻结证据121/121一致；7条为基线后工作树/Player重建漂移预期，含EV-480-PLAYERBUILD-DLL被新DLL覆盖）。
- 档案：atlas md5 `13518b8cf9593cd7f182cac8d0a49c92`（97条）；手册 v0.5-r6 md5 `5951d2901e5abc084fdd94ee8b3f78b2`（267行）；README md5 `b1bdfe066cf8cc857f164065610b6854`（101行）；`wf_rulecard.py verify` PASS（锚点97 ok=97 bad=0、canon/冒烟全过）。工作树仅预期改动；未动 truth/外壳账/E:/warpforge/云端/APK；`_tmp_view/s481_dyn` 为会话临时证据目录（未跟踪）。

## 七、成本与效率（新方法 vs 旧方法）

- 本批 GOF31 执行子代理：**tokens≈525,495；耗时≈880 s（≈14.7 min）；工具调用153**（harness回传）。产出：新 owner 611行 + Editor断言820行 + 两处热钩子 + 报告49行 + 工具反馈6行。
- 主对话成本（本会话）：审核 diff/合并、两次 Unity Editor 实跑、8套回归+全量、PlayerBuild、原版oracle 10试次、Player自然局12次、落账/报告；未单独计量 token。
- 首跑：**142 pass / 5 fail / 0 gap**；红因分类：断言夹具假设 **5/5**（BeginTurn留垫牌2、WarlordSlot=4一处、新CardDef.CardType=-1一处、合成伪卡无B116表演拍一处）；形状闸误杀 **0**（得益于手册r5坑15–19工具化：canon直出/boardCriteria/full abilities全览）；修正轮数：**1轮且只改 Editor 断言**，产品 owner 0 改。相关回归/全量一次绿。
- 对比：会话480 三路并行 +3 行（UM82/SAU52/GOF97）每执行路约1.05–1.26M tokens（含一轮 owner r2 修正）且并行分诊488k；本批单车 +3 行 525k、无 owner 返工、零形状闸误杀。**每行成本明显低于首试行**，但样本仅第2批（r5后第1个纯瘦身试点），尚不足宣布回本；建议再积累2–3批同口径数据（目标默认仍1–3行/同形簇，暂不放大并发）。工具v0.4反馈（scratch `TOOL_FEEDBACK.md`）：规则卡对ca30 fm=1建议注明「作数值系数不增施放次数」；blind行建议挂A096/A097提示敌回合末先摘；opt17已证无效果可直接标；非阻塞。本会话未改工具代码（v0.4.0保持不变）。

## 八、未完成 / 风险 / 下一步

1. **批验收仍0**：GOF31 仅 Editor L1；无复刻真 Player 触发证据，无原版↔复刻同剧本逐拍对拍。UM82/SAU52/GOF97 原有边界（整表入队 vs Hurt同步逐目标、cond220 pending、死因/归属等）未因本轮原版定向读数全部关闭。
2. **B00-I001**：新DLL自然局2/10退出码3221225477（settled+收工后shutdown阶段）；需另开会话抓原生崩溃栈定位（WER dump/UnityCrashHandler/`-wfwatch`），并在修复前不要宣称 Player 验收通过。
3. **SW56 未动**：仍暂缓（ca238强制攻击队列时序/风险C）；GOF97 Rally两行、其它trigger410/ ca325 均未动。
4. **若继续动态验收**：优先做默认关的仅测试 Player 定向剧本夹具（先审方案再动产品）；原版侧已有可复用的 s481_dyn harness/FINDINGS，可把同场景搬到复刻最终 Player。
5. 收尾已 commit+push（主提交 `b903c22c` rc0）；下次出 PC 包前按 LONG-01 重打（新DLL已是04d24ce7…）。原版客户端/测试进程均已关闭（kill_orig）；无残留 WarpforgePlayer 进程。

## 九、关键文件索引

- 原版动态读数：`_tmp_view/s481_dyn/oracle/FINDINGS.md`（md5 `90468733aa07aea85e4deea085e647b5`，12,158 B）；`results/*.json`；`runs/<tag>/`；工具 `oracle/tools/{oracle.py,orib481.py,trial_um82.py,trial_sau52.py,trial_gof31.py}`。
- 复刻 Player 自然局：`_tmp_view/s481_dyn/logs/S481_NAT_*.log`、`rt_S481_NAT_*/battle_trace.jsonl`、`nat_gof31_loop_summary.txt`、`tools/{run_nat.py,try_nat_gof31.sh}`。
- Editor/回归/构建日志：`_tmp_view/s481_runs/`（B481 run1/run2、各 `*_final.log`、PlayerBuild_s481.log、check_ledger*.out）。
- 子代理 scratch：`_tmp_view/s481_gof31_agent/{REPORT.md,TOOL_FEEDBACK.md,files/,patches/,work/}`（主对话仅改主树 `Editor/B481_FollowUp410_Assert.cs` 五处夹具，scratch原件保留）。
- 落账工具：`_tmp_view/s481_dyn/tools/update_ledger_s481.py`（幂等追加证据/更新行；后续3条循环证据与B00-I001由主对话同口径补录）。
