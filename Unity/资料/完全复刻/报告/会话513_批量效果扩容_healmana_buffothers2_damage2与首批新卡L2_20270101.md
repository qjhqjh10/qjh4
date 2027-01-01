# 会话513 · 三条批量效果线（utility/buffOthers/damage）＋首批新认领卡 Player L2 · v23 自然认领 23→50 卡 · 收尾落账 596→646/1814（Editor L1实现级，未验收）

> 用户令「继续」。承 s511+s512 工作区（未提交）。本会话新增 B558/B559/B560 三个断言类（ownerprobe 84类全绿）；自然认领 **23→50 卡**（未落账）；会话内阶段台账未动仍 596/1814；**收尾已按整卡闭合落账 50 行/28 卡 → 646/1814＝35.61%**（仅 Editor L1 实现级；新增核销0、批验收0）。**未 commit/push**。

## 一、状态一页

| 项 | 值 |
| --- | --- |
| ownerprobe | `--brief all` **rc=0 green=84 red=0 err=0 total=84**；83 类 MATCH unity，B543 仍 none（双宿主条数不同）；新登记 B558 126、B559 113、B560 73（Unity 权威实跑见 §四） |
| v23 结构化自然认领（全部未落账） | **23→50 卡**：+healmana 3卡、+buffothers2 7卡、+damage2 16卡、+跨 owner 协同1卡（cc118… Lead by Example）；LineA-carrying 15→20；原23卡 kinds 逐字不变；AddStats 仍6行、BuffMana携带仍4卡 |
| Player | 本会话两次重编 Player 加入新夹具：首建 DLL md5 `02688ffb…`，修正 SOR60 夹具文案后 `66cdb6f06597db6837999bfa37ea0d9f`（含 s512 引擎全部改动＋四新夹具；**不含 s513 三条新 RuleEngine 线**）；每次 GraphicsSettings.asset 已还原 |
| Player L2（s513 四夹具） | **SAU46 PASS rc0、DA37 PASS rc0、DA65 PASS rc0**；SOR60 内部断言 `afterPlayOk=True`（addStatsLogs5/buffManaLogs3/atomTextOk True/v23/lineage读数全对）但 rc=3221225477 收工崩溃 → 按工具口径 **FAIL(rc)**，不称PASS不落账 |
| 未做 | s513 新认领卡无 Player L2；台账未落账；未 commit/push |

## 二、s513 三条产品线

| 线 | 能力（全部 L1，新文件+AtomComposer 最小接线） | 断言 | 自然认领（单线读数；组合后见 §三） |
| --- | --- | --- | --- |
| healmana（B560） | 新 `Core/..._TacticUtilityBulk.cs` 677行：帧 `trigger0_tactic_utility_bulk`(Order100)＋原子 `TacticUtility.ResetDuty`(ca475→既有 RuleCore.AddResetDuty Instant)＋`TacticUtility.HandBuffCost`(ca50→既有 RunHandBuffRowOfEnchantment B115_W20；永久手牌减费 bt2 fixed costChange<0、uses∈{0,1}、ta50 己方手牌部队 kw∈{0,5,10})；另接 `LineA.DrawExpanded` 兄弟行。0新存储0RNG | **B560 73**；AM47 真 PlayCard 能量20→17、己方督军+2与部队 ActiveAbilityUsed→false、敌方不动、抽到唯一部队0RNG（2候选择1 RNGΔ1）；GOF53 真 PlayCard ASH81载具4→2、步兵4→4、后进手牌同样减费、休眠 summon 不召；SOR61 直驱 ASH62 4→2/AM12 3→1 | 单线 **+3卡/4行**：AM47、GOF53、SOR61；与 buffothers2 组合后 AM47 实际为 `cc118386…` Lead by Example（见§三）。其余 ca20/60/110/130/420 全分诊（兄弟行未建模 ca/多 ability/动态 multiplier/缺原语）；GOF38 形状可解但运行期 unitConditions role nontarget 投影漂移 → Drift1 零执行不认领。未证：AddResetDuty 只清 ActiveAbilityUsed 不清 DutyUsed（旧近似位）；GOF53/SOR61 runtime defence 入口与 SOR61 自然 PlayCard 待 Player L2；AM47 卡级 maxTargets=1/role nontarget 放行待审 |
| buffothers2（B558） | 新 `Core/..._TacticBuffOthers2.cs` 678行：帧 `trigger0_tactic_buffothers_bulk`(Order5，内置后)＋自有原子 `BuffOthers2.AddStats`/`BuffOthers2.AddTrait`；只调 ScbApplyAddStats(fold1)/TsbApplyAddStats/TbApplyTrait，非ca30兄弟行由既有 LineA.FixedDamage/CreateFixed执行；封闭扩面仅：cardTraits 全惰性 ephemeral、单行正文、bt3 furtherMultiplier∈{0,1}恒等、bt1 fm∈{0,1}；旧结构化 owner 35/35 让路；0新存储0RNG | **B558 126**（DATA28/POS_LIVE16/POS_SYNTH11/NEG54/EDGE7/DRIFT10）。真池真 truth 正例含 EOT/PTS/dns1/休眠不施加/ta90 chosen/空表；负例半合法整卡拒认零状态、Synapse让路、变异恢复 | 单线 **+7卡**：隐藏 `9e0eecf8…` Master of the Deathwing、隐藏 `e3d67d86…` Waaagh! Energy、GOF35 Ork Encampment、隐藏 `e3b5735d…` War Howl、隐藏 `f8260229…` Ethereal Supreme、隐藏 `9f75a6fe…` Hero of the Empire、隐藏 `760bd3af…` Spirit Leech；覆盖未开工 ca30 共11/202行。余183行/136卡受阻于第二行附魔/手牌改费/D1 bt16等；GOF38 不记；ASH56/TL55 是 defence(SpellType210) 被普通战术闸排除 |
| damage2（B559） | 新 `Core/..._TacticDamageBulk.cs` 690行：帧 `trigger0_tactic_damage_bulk`(Order5)＋私有行原子 `TacticDamageBulk.Damage`＋私有适配器 `ta10_enemy_all_random_crop`（不进全局表）；固定Normal(vo0/type0/min==max>0)＋随机区间(vo90/type5/0<min<max，每存活目标既有 ctx.GetRandomInt(min,max+1))；只走唯一原语 `Hurt`；fm∈{0,1}、休眠 buff/summon/heal只入闸不施加、cardTraits 仅 ephemeral(5,0)、卡级 maxTargets∈[0,16] 视展示元数据；只拥有唯一 ThisCardPlayed 正文 ability[0]（其行全 ca10），额外 trigger0 ability 整卡 NotMine；旧 owner 让路 | **B559 113**。POS 真卡真 Hurt：ta30/ta10 clean/crop/随机区间；护盾整吸、invulnerable不伤、致死/过量/残骸/敌督军；crop1 游标+1 rolls0、GOF44池5>3游标+6 rolls3；ASH49三目标各1掷；chosen=null Empty declined1；本帧独立计数正确，v23九计数/旧计数不变。NEG 45合成+31真卡全NotMine零半执行零RNG；DRIFT 真卡伤害/休眠/目标形三向不符 ownDrift1零执行 | 单线 **+16卡/+16行**（每卡恰1行 TacticDamageBulk.Damage；drift0）：AM39、UM34、UM37、GSC40、隐藏 `468db99b…`、隐藏 `f45dd537…`、隐藏 `a84a5b49…`(区间)、隐藏 `d3e99cb1…`(区间)、隐藏 `708c0306…`、SOR52、TL46、ASH49(区间)、BL52、GOF32、隐藏 `453b0e8f…`(区间)、GOF44(区间)。**整卡全 abilities 闭合仅3卡**：453b0e8f… Infernal Gaze、GOF32 Grot Bomb、GOF44 Skorcha Assault；另13卡仅 trigger0正文闭合，后续 trigger90/145/240/600/605 等不执行不宣称，落账口径待裁定。只读解码行级 Accepted48/58（ta30 27/clean8/crop9/ta110 3/ta90 1），Rejected10；余37卡首阻断见 damage2 报告。未证：fm1/休眠/ephemeral/卡级maxTargets 四维放宽、v9四卡让路排除待审；无原版 L0a 逐掷对拍 |

## 三、组合后自然认领 23→50（adapt4 实测，全部未落账）

- 组合世界全池 `StructuredAtomOwnsRowComposerTacticForTest` owned=**50**：原 s512 的23卡 kinds 逐字不变；新增 **27** = healmana3 + buffothers2 7 + damage2 16 + 跨 owner 协同1（`cc11838649ff68a40b7d5d2b9fccd2bc` Lead by Example：两行 ca30 ta30 + ca475 ta30，仅当 BuffOthers2 与 TacticUtility.ResetDuty 同时存在才整卡闭合，kinds=`BuffOthers2.AddStats,TacticUtility.ResetDuty`）。healmana 报告单线称 AM47，实为组合后由更好的帧归类；以组合实测 kinds 为准。
- LineA-carrying 15→20；AddStats 行仍6；BuffMana 携带仍4。
- **已知边界 Drift=2**：全池扫描仅 `3a52026b…` Cadian Honour(+1) 与 `GOF38` Proper Killy(+1) 产生内核 Drift；二者 owns=false、零执行零原语零状态（运行期投影不符的边界记录，buffothers2/healmana 报告均记；不是半执行）。adapt4 将旧「全池扫描零 Drift/零计数」期望改为允许这2个已知边界，其余仍零；若主对话不认可该 Drift 记账口径需后续收窄帧。

## 四、验证与适配

- **旧断言适配（adapt4，27 个 Editor 文件，0删除/0新增、每类总数保持；备份 `_tmp_view/s513_agents/adapt4/backup/`，报告 `adapt4/报告.md`）**：自然认领集/ kinds / LineA 名单 23→50；B503/B505 的72条红为 UM37 单点级联（UM37 现由 damage2 正当执行 fired1固定4伤；原位换仍未认领真卡 SOR31，其余邻例/非法owner/nullCard 独立PASS）；B520 矩阵仅 TL45/UM42 `abilities[0].logic[0].furtherMultiplier` 0→1 两叶被 BuffOthers2 认领，TL43.cardTraits 注入与 B522 BL44.logicRowRemoved 实际 Drift1仍不认领零执行改 expectDrift=true 更名；B526 GOF35→SOR31 负例换卡；B530 顺序加 `/tacticutility_ca50_handbuff`、邻表移 War Howl；B539 影响面改正向新认领；B538 CreateFixed 携带卡 0→1(f826)；B557 pending 移除 AM47；B560 非成员移除 cc118；B535 ISO 对 ASH49/d3e99 两卡允许付费帧诊断前缀（仍 NotMine 非 Drift）；B558 自测 claims=50/oldStill=42/newIds=8/combo=1；B559 owned=50、内核已知边界 Drift=2、本帧 myDrift=0。
- **ownerprobe**：主仓合并后 `green=84 red=0 err=0 total=84 rc=0`（`_tmp_view/s513_main/op_final_registered.out`，83类 MATCH unity，B543 none）。Program.cs 新登记 B558 126、B559 113、B560 73。
- **Unity Editor 权威（全部 rc=0、FAIL=0）**：B558 126 PASS（56s）、B559 113 PASS（17s）、B560 73 PASS（16s）（汇总 `_tmp_view/s513_main/unity_authority_final.txt`，日志 `unity_B55x_*_s513.log`）。
- **全量 RuleEngineTest（s513 最终树）**：`rc=0 secs=82`，**17368/17368 全过**（`_tmp_view/s513_main/unity_authority_final.txt`，日志 `unity_RuleEngineTest_s513.log`）。

## 五、Player 重建与 L2

- 重建：`PlayerBuild.Run` rc0 147s Succeeded（DLL md5 `02688ffb…`，含 s512 引擎＋新四夹具）；SOR60 首跑内部唯一 False 是夹具 atomText 误写 `[AddStats]/[BuffMana]`；主对话修 `BattleDirectedFixture.cs` 两处为实际 RowComposer 日志小写 `addStats`/`buffMana`（+450行夹具块内2行，fixture-only），重编 rc0 103s Succeeded，DLL md5 **66cdb6f06597db6837999bfa37ea0d9f**；每次 `git checkout -- ProjectSettings/GraphicsSettings.asset` 还原。
- 新夹具 manifest `_tmp_view/s513_agents/l2fix/new_l2_manifest.tsv`；首跑 root `_tmp_view/s513_main/player_new`：

| 场景 | rc | verdict | 读数 |
| --- | --- | --- | --- |
| S513b ATOM_S513_SAU46 | 0 | **PASS** | 真手牌真打扣3（20→17）；召出2只不同新实例 SAU1（槽3,5；施放序5→3）；v23 runs+1 steps+3 hits+2；sumRows+2 rounds+2 summoned+2 sumVfx+1；旧计数/RNG/frame0 |
| S513c ATOM_S513_DA37 | 0 | **PASS** | 真卡 SW5+DA5 场景，DA37 `DrawnThisTurn=true`（明示夹具预备非自然抽牌）后真手牌打出扣9（20→11）；载具9/0/2/9→Attack11；SW5与己方督军各Attack+2；DA5 4→1、敌方督军−3攻击不变；v23 runs+1 steps+2 hits+5 statHits3；frames att+1 runs+1 steps+2 hits+5；EndTurn后+2永久保留不重触发 |
| S513d ATOM_S513_DA65 | 0 | **PASS** | 同上入口扣7（20→13）；载具 Attack5→8、Ranged5/Armour2/HP7不变；SW5与己方督军各Attack+3；载具/SW5/督军均获 invulnerable KwValue=1；敌方逐字不动；v23 runs+1 steps+2 hits+6 statHits3 traitHits3；frames att+1 runs+1 steps+2 hits+6；EndTurn后回基线、invulnerable摘除、敌方不动、不重触发 |
| S513a ATOM_S513_SOR60 首跑 | 3221225477 | FAIL(rc) | RESULT完整；内部除夹具 atomTextOk 外全 True（hero/邻兵+2/+1、远兵/敌方不动、信仰+1、v23 runs+1 steps+3 hits+4 statHits3、manaRows1/manaApplied1/manaFaith1、RNG不动、旧计数0） |
| S513a SOR60 复跑（修正夹具后 root `player_new2`） | 3221225477 | FAIL(rc) | `afterPlayOk=True addStatsLogs=5 buffManaLogs=3 atomTextOk=True` 全内部断言通过；仍收工 0xC0000005 → 按口径 FAIL(rc)，不称PASS、不落账。与 s512 TL43 同类收工退出异常，根因未查 |

## 六、未证／风险／下一步

- 全部新认领（含 damage2 中仅正文闭合的13卡）未落账；s513 产品未进 Player，新认领卡无 L2；SAU46/DA37/DA65 的 L2 PASS 可与后续落账裁定一并考虑，但落账口径与逐卡整卡范围（damage2 仅3卡整卡闭合）待用户/主对话裁定。
- 风险：Cadian Honour/GOF38 内核 Drift=2 边界是否接受；TL45/UM42 突变负例 owner 切到 BuffOthers2 仅测试注入；AM47 卡级 maxTargets 元数据/GOF53·SOR61 defence runtime 入口待 L2；damage2 四维放宽、v9让路写法、随机区间无原版逐掷对拍；AddResetDuty 不清 DutyUsed；SOR60/TL43 收工退出崩溃。
- 下一步：为新自然认领卡写夹具→重编含 s513 的 Player→L2；继续原子族（附魔/手牌改费/D1 bt16/ca75 等）；D1 S2/S3；enchant 下游派发；D2b 域序探针；gate2 ta160/162。
- 未 commit/push。


## 八、收尾落账（2027-01-01 用户令）

- 实写 `wave_landing.py --spec _tmp_view/s513_main/wave_s513_spec.json`（dry-run rc0 → 实跑 `evidence appended 18 total 634；rows changed 50`）；evidence_index 另刷新 ownerprobe 工具指纹9条。明细/范围/未落项见 `交接_第五百一十三会话.md` §八。
- `check_ledger.py`：**已实现(Editor绿) 646/1814＝35.61%**（+50行）、未开工1158、免测10、GAP0；官方卡全行绿391/部分121/全未开工525/免测85。`--verify-hashes` PASS errors=0 warnings=113 passed=29。
- 仅整卡全行闭合的实现级落账；批验收0、新增用户核销0；不等于原版动态一致或验收。
