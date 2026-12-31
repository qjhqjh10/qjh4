# 会话496 报告（2026-12-31）· 原子引擎 v8 部队关键词 AddTrait（SOR27／GSC69 五行）＋ GOF72 真实 UI 选靶修复 ＋ v6/v7 十三场景真 Player L2 ＋ 方法优化 atomkit

> 真相源：本报告 + `交接_第四百九十六会话.md`。台账正本已落盘；**全部改动在工作区未提交**（用户本会话未说收尾）。§十三 为关键风险表，先读。

## 一、最终读数一页

| 项目 | 最终值 |
| --- | --- |
| 战斗引擎进度 | 已实现(Editor绿) **482 / 1814 = 26.57%**（会话495末 477；v8 +5＝SOR27 2 行＋GSC69 3 行；owner `atom_unit_keyword_addtrait`，lane `keyword_unit_addtrait`）；未开工 1322（72.88%）；免测 10；GAP 0 |
| 官方1129卡口径 | 全行绿 **292**（+2）／部分 127／全未开工 616／免测 85／GAP 0 |
| 验收／核销 | 批验收（代理）**0 行／0 卡**；用户核销 **0 条**（累计仍仅历史 21 行）；v8 新 5 行仅 Editor L1；L2 十三场景不改进度分子、非验收 |
| Unity 权威 | B499_AtomUnitAddTrait_Assert rc=0 **625／0／0**（run2）；B500_AtomTruthPick_Assert rc=0 **62／0／0**；旧原子断言 B492 125／B493 43／B494 87／B495 191／B496 253／B497 464／B498 731 全同值 rc=0；全量 RuleEngineTest **17368／17368** 全过（最终树）；`GraphicsSettings.asset` 构建副作用已还原 |
| ownerprobe | 主对话登记 Baselines 后 `--brief all` rc=0 **green=26 red=0 err=0 total=26**，stderr 0 B；B499 625 MATCH unity、B500 62 MATCH unity，旧 24 项全 MATCH |
| 台账 | `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=28 passed=29（28 条全为基线后旧快照漂移预期）；ability_rows md5 `f6d088b6ac1f2e4d1e327f024d3df64f`、evidence `bffae1ba154c4cc32cc7188dcb8efa0c`（**280** 数据行＝255+25）、progress `26de2026d43ad99e3db591f1692bdba5`（17,122 B） |
| Player | `PlayerBuild_run10_s496.log` Succeeded → 最终 `_tmp_view/player/WarpforgePlayer_Data/Managed/Assembly-CSharp.dll` md5 **`5ab31223f96e10e322cee3ad9829bd06`**（9,451,520 B；含 v1–v8＋GOF72 选靶修复＋夹具 3206 行），**已真跑 13 场景** |
| git | 15 个已跟踪文件修改＋新增未跟踪（产品 partial/B499/B500 及三份 Unity 生成 .meta、atomkit、报告、交接）；`?? .claude/worktrees/` 历史不动。**未 commit、未 push**；本地仍领先 origin 2 提交（会话495），本会话重试 push 被 auto 权限规则拦（未到收尾），新会话收尾时一并提交推送 |

## 二、v8 产品：lane `keyword_unit_addtrait`（SOR27 2 行＋GSC69 3 行，全闭合未掉卡）

- 产品改动仅 `RuleEngine/Core/StructuredAbility_AtomEngine.cs` 2783→**3184** 行 CRLF（对 v7 备份 +403/−2；md5 `34a920ccc1f5aacfb4a147bb7a00b796`）。`StructuredAbility_TraitBuff.cs`、`StructuredAbility_TimedStatBuff.cs` **零改动**。
- 不认卡号：规则卡机读 canon 两条整卡形状（SOR27 `abilityContext=40;trigger=130` 两行；GSC69 `trigger=670` 三行）＋ live truth 逐格闸＋运行期投影封闭认领。全池扫描 v8 恰 `GSC69, SOR27`；generic 18 卡、v6 六卡、v7 六卡快照面原值不变。
- 原版依据（v8 子代理亲读）：`d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/AbilityLogic.cs:649-707`（Ghidra `AbilityLogic__PlayAbility.c:1310-1375` case 0x28）：ca40 buffSelf 新建 AbilityData，`targetCard=thisCard`、`enchantingCard=thisCard`、`originalIsPlayer=thisCard.isPlayer`，`AdjustCardEffect`→`AddEffect(thisCard,…)`，**整支不读 playersAffected**。GSC69 truth/runtime `playersAffected=10`（Self=10，文档仅 DrawCard/DiscardWholeHand 用）是休眠镜像，只容 pa∈{0,10} 且 runtime 逐行等于 truth。GSC69 abilityContext=0，不适用旧 ctx40 早闸，新 lane 自审 trigger/abilityContext/canon。
- 机制：两卡每行均 ca40 buffSelf ta20 self，目标恒为载体自己（忽略 chosen/targetCriteria/playersAffected）。逐行复用既有 `TbApplyTrait`：SOR27 Rage130 永久 `Expiry=TbPerm`（timingBits0 无 TempBuff）：row0 flank(460) traitValue0→写入层数1；row1 blast(350) traitValue2→写入层数2。GSC69 Ambush670 `Expiry=TbUntilEndOfTurn`（timingBits1＋既有 IsKeyword TempBuff，回合末同一 `ApplyTempBuffRemoval` 撤）：row0 flank460、row1 blast350 值2、row2 concussive930 纯存在词值0→层1。0 新到期器／0 新 Trait 存储／0 RNG。bt3 行四增量必须全0（比 v6 更严，不收休眠属性例外）。
- 触发点复用既有：SOR27＝`Hurt` 真掉血且存活→`FireTriggerOnBoard(Penitence)`（doubleRage 同拍第二次同口）；GSC69＝卡主自己回合面朝下 `DeclareAttack` 先翻开→`FireTriggerAt(Ambush)`，或自己回合面朝下挨伤害；对手回合只翻开不触发。未新增触发器。
- 计数沿用 `_atomKit=B492ATOM`：executions 每卡1；steps 每行1；buffed 每次 `TbApplyTrait` 成功 +1（SOR27 每次2、GSC69 每次3）；declined 仅合计0；applied/stunned 恒0；drift 仅运行期投影不符（整卡回落零计数零状态零日志零 RNG）。只读审计 API 版本化：新 `StructuredAtomOwnsUnitAddTraitKeywordForTest`／`StructuredAtomUnitAddTraitSnapshotForTest`；通用 v1–v5 快照仍排除新 lane。
- 新断言 `Editor/B499_AtomUnitAddTrait_Assert.cs` 1090 行 LF md5 `902bd18bbbee2750622d689024a7b655`，Tag `[B499ATOMUT]`，**625** 条（host2/DATA66/POS_SOR27 20/POS_GSC69 24/EDGE_SOR27 23/EDGE_GSC69 34/NEG_DIRECT48/NEG_RUNTIME186/NEG_TRUTH222）。POS 真手牌 PlayCard 部署后真受击／真 DeclareAttack；EDGE 重复 Rage 叠加、doubleRage、致死、Shield 吸收、已死/残骸直接入口、GSC69 连施两次叠加与预存词不误摘；NEG 运行期漂移93例×2＋truth漂移111例×2。子代理首跑 453/59 全为断言/恢复夹具笔误，只改断言，产品未因红改。
- 旧负向名单授权最小适配（用户本会话批准；只换卡号/名字，计数与正向断言不动）：`B492_AtomEngine_Assert.cs:160` notOurs `SOR27→SOR10`；`:322-324` edge `sor27→sor8`（key `edge.nonAtomShape.SOR8.falseNoCount`）；`B494_AtomAddStats_Assert.cs:119` notOurs `GSC69→GSC20`、`SOR27→SOR8`；`:210` NegDirect ids `SOR27→SOR8`（kws 仍 penitence）。替补 SOR10/SOR8/GSC20 probe 均 v8 不认领、直接入口 false 零计数零状态零 RNG。md5：B492 `8a863aa0…`、B494 `a71abbba…`；B493/B495/B496/B497/B498 逐字节未改。

## 三、🔴 关键发现：trait930 规范键 `concussive` 与消费点遗留键 `concussion` 别名缺口

- `TbApplyTrait(930)` 经 `TbTraitKeyOfNumber` 写规范键 `concussive`（TraitEffects 记录亦同；v6 断言旧错键 `concussion` 不出现），但攻击眩晕消费点 `RuleCore.cs:7459` 与 `:17614` 只读遗留键 `Has("concussion")`（静态卡面经 CardDef 别名 `:8335` 归一后是 `concussion`）。
- v8 为让 GSC69 真生效，**仅在 AtomEngine 内桥接**：930 成功后镜像 `AddKeyword("concussion", 写入层数)`；限时另建一条无 TraitRec 的 `TempBuff{IsKeyword=true,Name="concussion",Value=层数,Owner=TargetOwner=owner,UntilMyNextTurn=false}` 走同一回合末撤除。旧 v1–v7 代码未改。
- 实测后果：GSC69 触发态 `TempBuffs=4`（规范3＋镜像1）、运行期 `concussive=1` 与 `concussion=1` 并存、TraitEffects 仍3条规范记录、buffed=3；真续攻把敌方督军打晕 `Has("stun")=true`；EndTurn 全撤含镜像、静态 `ambush=1` 保留；预存 legacy 或规范词均不被误摘。
- **未证／风险**：v6/v7 授予的 concussive（如 AM45）走旧路只写规范键，其攻击眩晕消费可能不生效（本会话 L2 只验到 AM45 授予 `concussive=1`，未验后续攻击眩晕）。这属既有引擎别名缺口，不宣称旧 lane 动态正确。建议另立小项：在消费端统一读规范键+遗留键后移除镜像桥（跨 RuleCore 消费点，须全量回归）；本轮未擅改。
- Synapse 口径：v8 是关键词部队路 ca40 buffSelf 只增益载体，沿 v1–v5/W2 关键词部队路口径**不设让路守卫**；B499 已断言载体带 Synapse 仍正常得自身 Trait、到期后 Synapse 保留。若裁定改为 yield 会改正向断言，未改。

## 四、GOF72 真实 UI 选靶缺陷（只读分诊确认，比交接495更广）与修复

- **缺陷**（`_tmp_view/s496_agents/gof72_ui/REPORT.md` 99 行）：旧 `EffectText` 把 GOF72 解析成 `chooseone` RandomPick，`PickTarget=null`、`PickSide=""`。真实拖拽 `CardInteraction.DropReject` 走 `want==""` 先试敌盘几何得格号 s；`CanPlayTactic` spec=null 跳过选靶校验；`TryBeginPlayTargetPick` 因 `SpellTargetSide(def)==""` 记「带 targeted 位但卡面没有目标规格 ⇒ 照常直接打出去」并 return false；`PlayTacticCore` 用 s 回查 `own.Board[s]` 作 chosen。结果：**不进选靶态**；该格有己方部队→静默把增益加给它（不一定玩家想选的人；外侧格永远选不到）；该格空/残骸→chosen=null 或拒→declined=1 空过；两种都扣3费进墓地。正常对局可遇：`prebuilt_decks.json` decks[54] ORK_SK_4、decks[60] OrksDeck7「Uge Choppa」均带 GOF72；SimpleAI 同根。
- **修复**（不认卡号、不改原子闸/施加/计数/旧正文解析器/truth）：
  1. 新增 `RuleEngine/Core/StructuredAbility_AtomTruthPick.cs`（212 行 LF，md5 `0831ddadb428570f05e19c7f8085d572`，partial RuleCore，未改 AtomEngine）：`TryGetAtomTacticTruthPick／TacticPickTarget／TacticPickSide／IsAtomTruthPickSpec／ResetAtomTruthPickCacheForTest`。旧 `EffectText.PickTarget/PickSide` 非空一律原引用/原值返回；仅旧 null 且 `card.Targeted==1`、truth targeted=1/cardType=20、两行 ca30 ta90 friendlyUnits=1 includeMinions=1 includeHero/Rennants/Self=0 keywordFilter=10 excludeRace 恰一行0一行1、plan Lane=tactic_body_buffonly 且 Steps=2、两步 TargetShape 各一次 `ta90_friendly_minions_kw10` 与 `…_exclude` → 合成 `EffectTargetSpec{Side="own",Kind="troop",Count=1,Random=false,Auto=false}`；CardDef 引用缓存正负结果。⛔ 不用 `unit`（会放行督军而原子两行拒）。
  2. 只读消费者改调有效规格：`EffectResolver.CanPlayTactic:2058`、`PlayTacticCore:2627/:2713`、`PlayTargetPool:2169`；`BattleDriver.SpellTargetSide:8226`；`CardInteraction.TacticTargetSide:1218-1219`；可选 `SimpleAI.TargetSideOf:487`（仅 typecheck + RuleEngineTest，未动态跑 AI 评分）。仅对合成投影在 `IsLegalPick:2116/:2118-2119`、`PlayTargetPool:2181/:2183-2184`、预览 `:2192` 剔残骸（truth includeRemnants=0）；旧卡 `includeRemnants:true` 逐字不变。`:8114` 旧诊断日志原文保留。md5：EffectResolver `19404db7c9a1a8907e032bf7bec1c298`（22811 行 CRLF）、BattleDriver `ff91495405cd27f22f9e66e8640df1de`（仅 1 行）、CardInteraction `18f87b3afb97fe1cc9635304fe0b444d`（1 行逻辑）、SimpleAI `4600aaa0a52aaf31be999fee1574528a`（1 行）。
  3. 新断言 `Editor/B500_AtomTruthPick_Assert.cs` 460 行 LF md5 `3e1678e9a046750a7c172e1a16dddf0d`，Tag `[B500ATOMTP]`，**62** 条（HOST2/SPEC18/POOL7/CANPLAY13/PLAY17/REG5）。全池 500 张非单位卡仅 GOF72 从旧 null 得投影；旧非空规格 mismatch=0；11 张同行 old==new 且 TryGet=false；Pool 只己方存活非残骸部队（不含督军/敌方/残骸）；CanPlay 无目标/督军格/己方空位（敌方同号有人）/chosen=敌方·督军·残骸→ErrNoTargetAvailable(18)，合法→OK 零变化；PlayCard 非法零扣费零变化，合法 Veh→只 bloodthirst1 永久 Atk 不变 exec1 steps2 buffed1，Inf→只近战+2 无 bloodthirst，chosen 优先于 slot。首跑 59/3 为断言夹具笔误，修断言后 62/0，产品未因红改。
- **风险/未证**：真实鼠标拖拽、高亮渲染像素、DragToTarget 提示视觉未实机截图验；Synapse 让路旧近似与 `RepeatTacticOnAdjacent` 保持未改；仅 GOF72 形漂移时 UI 预检原子编译会记 1 次 Drift、执行入口再记一次（旧 B497 漂移用例全绿）。

## 五、v6/v7 真 Player 定向 L2：13 场景全部命中（DLL `5ab31223…`）

- 夹具 `CardPresentation/Core/BattleDirectedFixture.cs` 1217→**3206** 行 LF UTF-8 无 BOM，md5 `7b45469a45ff138833365c8427382b7d`；相对 HEAD +1989 行，旧 1217 行零改动。新增 v7 六场景（DA50/TAU43/E01/GOF101/TAU74/SAU44）、v6 六场景（AM45/UM33/SOR40/TAU73/AM50/GOF72）、`ATOM_GOF72_UI` 真两段式链。全部只测试默认关、真手牌注入真 CardDef、只读观测，未调 TryExecute*ForTest。
- 运行：`Unity/工具/atomkit/atom_l2_batch.py` manifest `_tmp_view/s496_atoms/v7_l2.tsv`（输出根 `_tmp_view/s496_atoms/player/`）与 `v6_l2.tsv`（输出根 `_tmp_view/s496_atoms/player_v6/`）；每场景新进程、全新隔离存档根。最终 DLL md5 `5ab31223f96e10e322cee3ad9829bd06`。

| # | 场景 run 名 | 首跑 rc | 关键实读（全部命中期望） |
| --- | --- | --- | --- |
| 1 | S496a_ATOM_DA50 | 3221225477（读数完整，复跑 rc=0 一致） | playCode=0 energy9→6；己方督军 ASH1＋兽 SW5＋步兵 AM12＋载具 ASH68 各 Attack2→3、blast 0→1／0→1／1→2／3→4，各 tempBuffs2（attack=1 stat myNext0＋blast=1 kw myNext0 rec(blast,t1,v1)）traitRecs1 条 t1；exec1 steps2 buffed8；EndTurn 四目标全回基线（攻2、blast 0/0/1/3、temp0 rec0）计数不变；敌方督军不变 |
| 2 | S496b_ATOM_TAU43 | 0 | 先真出 AM13 Ogryn（静态 vanguard1，攻4/远3/甲0）；真战术 energy17→15 target AM13：Armour0→3、vanguard1→2、tempBuffs2（vanguard kw myNext1 rec(vanguard,t2,v1)＋armour=3 stat myNext1）rec1[vanguard:v1 bt3 t2]；exec1 steps2 buffed2；进敌方回合仍 Armour3/vanguard2/记录1/temp2；过真 AI 回合到自己下回合开始才回 Armour0/vanguard1/temp0/rec0 |
| 3 | S496c_ATOM_E01 | 0 | 真出 ASH68 Night Spinner（攻2/远6/血8）；战术 energy13→11：Attack2→5、Ranged6→9、invulnerable0→1、甲0血8/8 不变；tempBuffs3（attack=3 stat myNext1；ranged=3 stat myNext1；invulnerable=1 kw myNext1 rec(invulnerable,t2,v1)）rec1；exec1 steps2 buffed2；敌方回合仍全在，自己下回合 Begin 才回攻2/远6/invuln0/temp0/rec0 |
| 4 | S496d_ATOM_GOF101 | 0 | 同回合两张各点定。cast1 点 GOF82（静态 stomp1，基线攻4）：Attack4→6、stomp仍1、rec0、temp attack=2 myNext0；TAU23 不动；累计 exec1 steps2 buffed1。cast2 点 TAU23（无 stomp，基线攻5）：攻击不变5、stomp0→1、rec1[stomp:v1 bt3 t0 extr0 perm0 W2=1]、temp0；累计 exec2 steps4 buffed2。EndTurn：GOF82 攻6→4 temp0 stomp仍1；TAU23 攻5 stomp1 rec1 条 t0；过敌方回合仍保持 |
| 5 | S496e_ATOM_TAU74 | 0 | cast1 点 ASH68 Vehicle：只 row0 Attack2→5、flank0 rec0 temp attack=3 myNext0；exec1 steps2 buffed1（step1 0/0）。cast2 点 TAU23 Infantry：Attack5→8、flank0→1 rec1[flank:v1 bt3 t0 extr0 perm0 W2=1] temp attack=3 myNext0；旁观 AM12 Infantry 攻2/flank0/rec0/temp0 不变；累计 exec2 steps4 buffed3。EndTurn：ASH68 攻回2/temp0/flank0；TAU23 攻回5/temp0 但 flank1 rec1 条 t0 保留；下回合仍保持 |
| 6 | S496f_ATOM_SAU44 | 0 | destroyerProbe friendlyTargets(row0池)=N5 friendlyDestroyers(row1池)=D1 expectedBuffed=6 foeDestroyers=0 SAU18_hasDestroyer=True；战术 energy5→2：SAU18 Destroyer Attack5→8（temp attack=1＋attack=2），己方督军 ASH1 2→3、AM12 2→3、SW5 2→3、ASH68 2→3 各＋1（各 temp attack=1 一条）；四属性其它不变无新记录；exec1 steps2 buffed6 declined0 drift0；EndTurn 五目标全回基线（SAU18→5 等）temp0 rec0；敌方不变（敌方无 Destroyer 见证仅 Editor 覆） |
| 7 | S496g_ATOM_AM45 | 0 | 真出 ASH62 Dire Avenger（攻2/远4/血4）＋旁观 SW5；战术 energy15→13 target ASH62：Attack2→4、Ranged4→6（各只＋2，休眠＋2 不施加）、甲0血4/4 不变；concussive0→1 rec1[concussive:v1 bt3 t0 extr0 perm0 W2=1] temp0；SW5/双方督军不变；exec1 steps2 buffed2；事件 AddStats step0→AddTrait step1→汇总 buffHits2 |
| 8 | S496h_ATOM_UM33 | 3221225477（读数完整，复跑 rc=0 一致） | 真出 BL2 Black Legionary（攻3/远3）；战术 energy17→16：Attack3→5、Ranged仍3（休眠不施加）、vanguard0→1 rec1[vanguard:v1 bt3 t0 …] temp0；SW5/督军不变；exec1 steps2 buffed2；事件 buffHits2 |
| 9 | S496i_ATOM_SOR40 | 0 | 真出 AM12（攻2/远3/甲0/血3，静态 blast1）；战术 energy16→14：四属性全不变、blast仍1；shield0→1、vanguard0→1、hasShield0→1、rec2[shield:v1 bt3 t0…; vanguard:v1 bt3 t0…] temp0；exec1 steps2 buffed2；事件 [AddTrait] shield80→vanguard980→[AddTrait+AddTrait] buffHits2 |
| 10 | S496j_ATOM_TAU73 | 3221225477（读数完整；未复跑） | 真上场 ASH62/AM12/BL2 三名步兵＋旁观 ASH81 Vehicle/SW5 Beast；expectedTargetsProbe friendlyInfantryTargets=3 expectedBuffed=6；战术 energy6→4 targetSlot=-1：ASH62 攻2→3、AM12 攻2→3 静态blast1保留、BL2 攻3→4，三名各 stealth1 rec1[stealth:v1 bt3 t0…] temp0；ASH81/SW5/督军/敌方不变；exec1 steps2 buffed6；事件 melee+1 生效3/3→stealth(70) 生效3/3→buffHits6 |
| 11 | S496k_ATOM_AM50 | 0 | 真上场 ASH81 Vehicle＋ASH61 旁观 Vehicle＋ASH62 Infantry，同回合两张。cast1 点 ASH81：blast0→3 rec blast:v3 bt3 t0 temp0＋Armour0→1，攻2/远4/血5 不变，ASH61/ASH62 不动，energy10→7，exec1 steps2 buffed2。cast2 点 ASH62：只 blast0→3 rec 同、Armour仍0、攻2/远4 不变、step1 ta90 Vehicle 生效0/0、buffed＋1（累计3），ASH81 保持、ASH61 仍0，energy7→4，累计 exec2 steps4 buffed3 declined0 |
| 12 | S496l_ATOM_GOF72 | 0 | **engine_layer_only=1**（SimulatePlay 直达 PlayCard，绕过 UI，仅引擎回归）。cast1 targetSlot=3 ASH81 Vehicle→只 bloodthirst0→1 rec1[bloodthirst:v1 bt3 t0…] temp0、攻2/远4 不变、buffed1；ASH62/SW5 不动。cast2 targetSlot=2 ASH62 非 Vehicle→只 Attack2→4、远4/甲0/血4 不变、bloodthirst仍0 rec0；ASH81 保持 bloodthirst1 攻2、SW5/督军不变；累计 exec2 steps4 buffed2。每 cast step0/step1 一空一命中 buffHits1 |
| 13 | S496m_ATOM_GOF72_UI | 3221225477（读数完整，复跑 rc=0 一致） | **ui_chain_two_stage=1 engine_layer_only=0 via_simulate_play_for_gof72=0**。pickMeta truthPick=True oldPickTarget=null oldPickSide="" effective own/troop/Count1 sameRef=True；TacticTargetSideForTest="own"。前置真出 ASH81/ASH62/SW5 后 energy11 awaiting=False 计数0 poolBaseline count3=己方三部队。**A** drop 到 slot4→dropReturn=True awaiting=True energy11→11 牌仍在手 计数全0；pool count3 高亮池=己方部队；日志「死亡砍刀」要选目标：点棋盘上的合法目标（namedDeadChoppy=False 因中文卡名，generic prompt True）oldNoSpecLog=False；SimulatePlayTargetPickForTest(MySeat,3)→True awaiting=False energy11→8 牌离手进墓地 lastPlayTarget=null；ASH81 bloodthirst0→1 rec1 t0 temp0 攻2不变，ASH62/SW5/督军不变；增量 exec+1 steps+2 buffed+1 declined0 drift0；日志 点定目标：Bright Lance Vyper（3 号格）；原子 step0 命中 ASH81 step1 0/0 buffHits1。**B** 第二张直落 ASH62 合法槽 slot2→awaitingRightAfterDrop=False 直打 energy8→5 牌离手 lastPlayTarget=ASH62；ASH62 只 Attack2→4 无 bloodthirst；ASH81 保持；累计 exec2 steps4 buffed2；日志 直接打向松手时指针下的「Dire Avenger」。**C** 第三张 drop slot4→awaiting=True energy5→5；非法点己方督军(MySeat,4)→cancelReturn=True awaiting=False energy5→5 牌仍在手视图恢复 lastPlayTarget=null、五单位指纹与 B 后逐字相等、计数 delta 全0、无原子事件；日志 没点中合法目标 ⇒ 取消「死亡砍刀」的选目标，这张牌留在手里。全日志旧缺陷串「没有目标规格」0 次 |

- 首跑 13 场景：9 个 rc=0；4 个（DA50／UM33／TAU73／GOF72_UI）rc=3221225477（0xC0000005）但日志完整含 RESULT/END。独立输出根 `_tmp_view/s496_atoms/player_rerun/` 复跑 DA50／UM33／GOF72_UI 均 **rc=0**、读数一致 ⇒ 判为**间歇性收工后退出阶段异常**，归既有 B00-I001 类（`issues.tsv` 未增未关），不是场景失败，也未修根因。runner 对 rc≠0 一律标 verdict=FAIL 仅提醒，读数照录。
- 覆盖口径：v7 六卡（12 行）与 v6 六卡（12 行）首次有真 Player 动态读数，原子引擎累计 54 行 Editor 实现级中，有 L2 定向读数的为 **19 卡 37 行**（原 7 卡 13 行＋v6 六卡 12 行＋v7 六卡 12 行；GOF72 引擎层＋UI 链同卡）。仍非批验收/核销，不改进度分子。未取 L2：v1 其余、v3 AM25/EC25/GSC9、v1 GSC11，及 v5 场景用最终 DLL 重跑（旧读数来自 v5 DLL 同产品代码）。

## 六、方法优化：`Unity/工具/atomkit/`（新目录，未提交）

- `atom_l2_batch.py`（1444 行）＋`README.md`（193 行，完整用法）：manifest TSV/JSON 驱动逐场景新进程、全新 iso_/rt_/shots 隔离、超时杀进程；抽 `<P>_RESULT` 字段、countersBefore/After/Δ、`原子引擎[` 事件原文、NOT_HIT/_AFTER_PLAY/END、planReadOnly 快照等，输出 `summary.json + summary.md`；支持 `--only`、`--root`、`--dry-run`、`--replay-log` 离线解析；容错 UTF-8 BOM/UTF-16/GB18030/CR 混排。自测 `selftest/test_atom_l2_batch.py` **PASS=261 FAIL=0**（11 份 s495 真日志逐项回归＋合成编码＋假 Player 桩环境隔离/超时/退出码）。本会话已真实用于上面 13 场景首跑＋3 复跑。
- `landing/`（wave_landing.py 408／make_wave_scripts.py 78／legacy_to_spec.py 131）：声明式 wave 规格 JSON→证据追加/刷新/行落账，dry-run 可预测 md5、预检失败 rc2 零写盘。自测 `selftest/test_landing.py` **PASS=106 FAIL=0**：沙盒用规格重建 v7 与真实脚本 stdout/目标 md5 逐字节等价，正本零改。本会话 v8 落账为主对话按同构脚本 `_tmp_view/s496_atoms/update_ledger_s496.py` 手写；后续波次可直接用 atomkit。
- `tax/measure_tax.py`（178 行）量化脚手架税：v4/v5/v6/v7 产品新增 +367/+435/+577/+698 行，新断言 687/823/1161/1349 行（断言行≈产品新增 1.87–2.01 倍；条数 191/253/464/731）；v7 新增 698 行启发式归桶：canon 31（4.4%）、truth 逐格闸+计划编译 216（30.9%）、运行期投影闸 131（18.8%）、执行核心 163（23.4%）、日志/计数 55（7.9%）、ForTest/接线/字段 47（6.7%）、头部注释空行 55。**76.6% 不是执行核心，54.2% 是 canon+两类闸**。
- `lanespec/gen_lane_facts.py`（159 行）原型：由 truth+canon 自动生成 v7 canon 表与逐行事实（原子类型/增量/trait/until→到期码/criteria），`selftest/test_lanespec.py` **PASS=26 FAIL=0**；canon 12/12、targeted 6/6、整块去注释与提交版 v7（md5 b356511b…）逐行一致。但纯数据仅占 ~4%，单独 ROI 低，未生成闸/执行体/断言、未进产品。
- **下一步方法建议（待立项）**：① 首选把 truth/运行期投影闸改为数据驱动（facts 表＋共享校验器、逐 lane 只写执行体与少量专属断言），粗估下一波产品新增从 ~700 降到 ~250–300 行（估算未实测 token，需全量回归护航）；② 次选断言漂移矩阵自动派生（v7 731 条中 312 条为机械突变）；③ 持续用 atom_l2_batch 把每波 L2 压成一条命令，减少主对话手工读日志成本。

## 七、证据与落账（evidence_index 255→280，数据行）

- v8 挂行证据：EV-496-V8-ASSERT（Unity B499 run2 625）、EV-496-V8-OWNERPROBE（ownerprobe all 26）、EV-496-V8-RERUN-AFFECTED（Unity B492/B494 等 7 张同值）、EV-496-RULEENGINE-FULL（17368/17368）、EV-496-SRC-ATOMV8、EV-496-SRC-B499。
- GOF72 修复：EV-496-GOF72-B500-ASSERT（Unity 62）、EV-496-GOF72-SRC-TRUTHPICK、EV-496-GOF72-SRC-B500、EV-496-GOF72-FIX-CONSUMERS。
- L2（player_injected L2，不挂任何行 evidence_ids）：EV-496-L2-V7-DA50／TAU43／E01／GOF101／TAU74／SAU44；EV-496-L2-V6-AM45／UM33／SOR40／TAU73／AM50／GOF72-ENGINE；EV-496-L2-GOF72-UI。
- 方法工具：EV-496-ATOMKIT-L2-SELFTEST、EV-496-ATOMKIT-LANDING-SELFTEST。
- EV-484-OWNERPROBE-PROGRAM 刷新哈希（Program.cs md5 `5bbbcd0e18713e73b239471956c8342c`）并注【496更新】。
- 台账：5 行 → `已实现(Editor绿)`／`current_owner=atom_unit_keyword_addtrait`／owner=主对话会话496（原子引擎v8 部队关键词路 AddTrait／Editor L1）／evidence_ids=EV-496-V8-*。progress 重生成 482/1814=26.57%，官方全行绿卡 292，部分 127，全未开工 616，未开工行 1322，免测 85/10，GAP0。issues.tsv md5 仍 `0edd8ade047777d60b67e1442089c375`（11 条未增未关）；user_acceptance_log.md md5 仍 `a9f66188f79ae9bf4eb8ab010e5fddd8`（14 行，本会话用户未点名核销任何新行）。

## 八、工作区最终清单（全部未提交、未推送）

- 已跟踪修改（15）：`RuleEngine/Core/StructuredAbility_AtomEngine.cs`；`RuleEngine/Core/EffectResolver.cs`；`RuleEngine/Data/SimpleAI.cs`；`CardPresentation/Battle/BattleDriver.cs`；`CardPresentation/Hand/CardInteraction.cs`；`CardPresentation/Core/BattleDirectedFixture.cs`；`RuleEngine/Editor/B492_AtomEngine_Assert.cs`；`RuleEngine/Editor/B494_AtomAddStats_Assert.cs`；`Unity/工具/ownerprobe/Program.cs`、`README.md`、`ownerprobe.csproj`；台账 `ability_rows_v50.tsv`／`evidence_index.tsv`／`progress_summary.md`；手册 `战斗引擎子代理施工手册_v0.5.md`（§十 r21）。
- 新增未跟踪：`RuleEngine/Core/StructuredAbility_AtomTruthPick.cs(+.meta)`；`Editor/B499_AtomUnitAddTrait_Assert.cs(+.meta)`；`Editor/B500_AtomTruthPick_Assert.cs(+.meta)`（.meta 由 Unity 生成）；`Unity/工具/atomkit/`（README＋atom_l2_batch.py＋landing/3＋selftest/3＋tax/＋lanespec/2）；本报告；`交接_第四百九十六会话.md`。历史 `?? .claude/worktrees/` 不动；`_tmp_view/*` 不入库。
- 收尾提交建议（等用户说收尾/交接/收工）：主提交＝产品（AtomEngine、AtomTruthPick、EffectResolver、SimpleAI、BattleDriver、CardInteraction、Fixture）＋新断言与 .meta＋改名单旧断言＋ownerprobe（Program/README/csproj）＋台账＋手册＋atomkit；docs 提交＝报告/交接；推送失败只试一次。注意本地需一并推会话495遗留两提交。

## 九、下一步建议（交接 §五同步）

1. **别名统一（建议优先）**：评估在攻击眩晕消费端统一识别规范 `concussive` 与遗留 `concussion`，回归 v6 AM45 真手牌授予→攻击→敌方眩晕的 L2，再移除 GSC69 镜像桥（或决定保留桥并记录）。跨 RuleCore 消费点，须单独立项全量回归。
2. **GOF72 真鼠标/渲染验收**：两段式链已过；仍欠真实窗口鼠标拖到己方 Vehicle/非 Vehicle/督军/敌方半场与高亮截图（可考虑后续用 wf_click 或适配器）。
3. **方法优化立项**：把闸数据驱动落成下一波试点（可先在下一干净簇或重构 v7/v8 闸做等价回归）；用 atomkit landing 生成后续落账脚本。
4. **继续扩行或搭批验收层**：批验收/核销仍 0；v1/v3 剩余关键词路（AM25/EC25/GSC9/AM11/GSC28 伏击环境）可补 L2；扩量簇需新分诊。
5. 退出码 0xC0000005 间歇异常仍挂 B00-I001（本会话仅观测未修）；`BattleAutoDrive -wfdrive` ResetClock 测试路径缺口仍留。

---

## 十、续段（用户「继续」后 · 最终状态以此节为准）：trait930 别名统一＋原子引擎 v9 纯固定伤害多行战术＋方法 gatekit 原型

> 本节把进度从 482 推到 **490／1814＝27.01%**，并关闭 §三 的 trait930 风险（消费端统一、镜像桥已删）。§一–§九 为第一段快照，仍有效的证据保留。

### 10.1 最终读数

| 项目 | 最终值 |
| --- | --- |
| 进度 | 已实现(Editor绿) **490 / 1814 = 27.01%**（+8＝v9 SOR43／DA47／TAU55／SW54 各 2 行；owner `atom_tactic_body_damage_rows`，lane `tactic_body_damage_rows`）；未开工 1314（72.44%）；免测 10；GAP 0 |
| 官方1129卡口径 | 全行绿 **296**（+4）／部分 127／全未开工 612／免测 85／GAP 0 |
| 验收／核销 | 批验收（代理）0 行／0 卡；用户核销 0 条；全部仅 Editor L1＋定向 L2，非验收 |
| Unity 权威（最终树） | B502_AtomTacticDamageRows_Assert rc=0 **1233/0/0** 首跑即绿；B501_ConcussiveAlias_Assert **119/0/0**；B499_AtomUnitAddTrait_Assert（规范-only 改写后）**625/0/0**；B500 62／B497 464／B498 731 最终树复跑同值；全量 RuleEngineTest **17368/17368** 全过（`RuleEngineTest_final_s496_v9.log`，rc=0，error CS 行 0）；`GraphicsSettings.asset` 已还原 |
| ownerprobe | Baselines 已登记 B501=119、B502=1233；主对话 `--brief all` rc=0 **green=28 red=0 err=0 total=28**，B501/B502 MATCH unity，旧 26 张同值；stderr 0 B |
| 台账 | `check_ledger.py` PASS errors=0 warnings=0 passed=28；`--verify-hashes` PASS errors=0 warnings=31 passed=29（全为基线后旧快照漂移；新条目无漂移，EV-496-SRC-ATOMV8／EV-496-SRC-B499 为已被别名统一/改写取代的历史快照）；ability_rows md5 `74edb41595c0dace52b2bdc3e59d682f`、evidence `b9f1d60452686aaf0b68ba758fcbac84`（**295** 数据行＝280+15）、progress `9f43860bd6ba506db0e3a7ca9c95b73d`（17,152 B）；issues.tsv 仍 `0edd8ade…` 11 条未增未关；acceptance log 仍 `a9f66188…` |
| Player | `PlayerBuild_run11_s496final.log` Succeeded → 最终 DLL md5 **`c753b86ec56b3b8ad36a74049651f758`**（9,502,720 B；含 v1–v9＋GOF72 选靶修复＋trait930 统一＋夹具 3642 行）；已实跑 ATOM_CONCUSSIVE_AM45 rc=0 命中；GSC69 场景 4 局环境未命中 |

### 10.2 trait930 别名统一（风险关闭，镜像桥已删）

- **消费端唯一判定口**：新增 `RuleEngine/Core/RuleCore.ConcussiveTrait.cs`（36 行 LF，md5 `cd1e2228c3f0af2c8cc225739da08147`，partial RuleCore）：`public static bool HasConcussiveTrait(UnitState u) { if (u == null) return false; return u.Has("concussion") || u.Has("concussive"); }`。字面量实参是有意留给既有静态检查 A1337 的判据落点，⛔ 不要改回自定义名常量。
- `RuleCore.cs` 19121 行不变、md5 `7c26012059c121cf2362f8610316986f`，仅两处行为消费点原地替换：`:7459` 主攻击 `attacker`、`:17614` 反击口 `ApplyConcussionOnAttackDamage` 的 `dealer`。全仓审计行为消费点只有这两处；其余是 CardDef 静态别名/GivePayload 写遗留键/Badges 等纯显示映射/测试/词表元数据，未改。
- **移除镜像桥**：`StructuredAbility_AtomEngine.cs` 删 `AtomUnitAddTraitMirrorLegacyConcussion`、调用与日志镜像片段（3162 行时的 −22 行；随后 v9 再增到 3578 行）。TbApplyTrait 仍只写规范键 `concussive`。GSC69 触发态：仅 `concussive=1`、`concussion` 键=0、TraitEffects 3 条规范记录、**TempBuffs=3**（原 4）、buffed=3、日志 `2→3 ✓` 无镜像字样；连施两次规范2/legacy0/Temp6；预存 legacy 或规范词均不被误摘；EndTurn 只撤规范词、静态 ambush 留。计数/记录/RNG 规则不变。
- **A1337 复盘**：B499 按规范-only 改写后 alias 树首跑全量 RuleEngineTest 为 17366/17368，2 条失败均为既有静态检查 A1337 缺 `concussion` 落点——初版把字面量藏在自定义名常量 `ConcussiveLegacyKey` 后，KeywordSiteScan（只认字面量实参或与词同名常量）不认。按正确口径把判定口改成字面量实参即可，未改检查、未加白名单；重跑 **17368/17368** 全过。旧 `AtomEngine` 的 `Has("concussion")` 字面量消失后需由新落点顶上，这是引擎生产源码措辞约束，不是行为回归。
- **断言**：B501_ConcussiveAlias_Assert.cs（517 行 LF，md5 `f39fe6aeb8e7dec76777e07501782333`，Tag `[B501CONCUSS]`，119 条：host1/API9/STATIC_LEGACY10/RUNTIME_KEYS22/COUNTER33/ATOM_GSC69 21/ATOM_DIRECT_EXPIRY8/AM45_GRANT15）——真实静态旧键卡 GOF63 真 DeclareAttack 打 AM28 致晕；运行时仅规范键 AM12 真攻击 AM10 致晕（修复前必红）；两键并存不双发；无键/致死/已死/unstunnable 守卫零事件；反击直接入口六例×4＋自然反击（GSC69 仅规范键被 AM10 攻击→反击致晕 AM10）；GSC69 真触发→续攻敌方督军 30→28 且 stun=1→EOT 3条全撤；AM45 真手牌给 ASH62→当回合真攻击 AM28 hp7→1 且 stun=1。B499 期望全部改为规范-only：仍 **625** 条（改写中旧镜像期望曾 610/15 红，只改断言不改产品语义）。
- **真 Player L2（最终 DLL c753b86e…）**：
  - `S496n_ATOM_CONCUSSIVE_AM45` **命中**（rc=0，42.8s，日志 `_tmp_view/s496_atoms/player_alias/logs/S496n_ATOM_CONCUSSIVE_AM45.log`）：真手牌 ASH62＋SW5；AM45 playCode=0 能量15→13 → ASH62 Attack2→4、Ranged4→6、`keywords=3{concussive=1,shuriken=2,waystone=1}`、legacyConcussion kw0 has0、hasConcussiveTrait=1、tempBuffs0、traitRecs1[concussive:v1 bt3 t0…]，计数 exec1 steps2 buffed2，施放本身不晕任何人。过真 AI 回合到 turn3：ASH62 存活、Exhausted=False、规范词/记录保持。真近战 `SimulateOpenCommand→SimulateCommand(Melee)→SimulateResolve(敌方督军槽4)` simCode=0：敌方 GOF75 Warboss Gordrang **hp35/35→29/35**（静态 Shuriken 2 先追加 2 伤＋近战 4＝6）、存活、**stun kw=1 has=1 IsStunned=1**；日志 E44 Shuriken→E45 近战4→E46 敌反击2→E47「Warboss Gordrang 被 Dire Avenger 打晕了（Concussion）」恰 1 条；ASH62 吃反击 hp4→2 存活，仍仅规范 concussive=1/legacy=0/temp0/记录1条，攻击前后原子计数不变。⇒ **旧 v6 lane AM45 授予的 concussive 真能被攻击消费**，此前「未证」关闭。
  - `S496o_ATOM_CONCUSSIVE_GSC69` **环境未命中，不构成通过证据**：首局及 `player_alias_r2/r3/r4` 共 4 局，对手 AI 回合均攻击面朝下 GSC69 使其提前翻开/耗 ambush（HP 4→2/3）；到我方回合 faceDown=False hasAmbush=False、计数全0 → 夹具打 `NOT_HIT_REVEALED`（原版对手回合只翻面不触发）。按不盲目重跑原则停止。GSC69 规范-only 真 DeclareAttack 触发→同次攻击眩晕敌方督军→回合末 3 条到期全撤已由 Editor B501 Unity 119/0/0 权威覆盖；Player 版留待更可控的夹具环境。
  - 另：先前 13 场景 L2 仍为 DLL `5ab31223…` 的证据（mapping语义对已证目标仍有效）；新 L2 属最终 DLL `c753b86e…`。L2 不改进度分子、非验收。

### 10.3 原子引擎 v9：lane `tactic_body_damage_rows`（纯固定伤害多行战术，4 卡 8 行全闭合未掉卡）

- 产品：唯一改动 `StructuredAbility_AtomEngine.cs` 3162→**3578** 行 CRLF，md5 `b8cb784e466fc96f31e8c59f4e3868ee`（对 v9 前备份 +417/−1；其中 5 处：常量 :90-93、编译入口 :676-678、执行分派 :1245-1247、通用快照排除 :2778、新 region :3171-3576）。旧 v1–v8 行为/谓词/日志/快照逐字未动；零其它 Core 改动；TraitBuff/TimedStatBuff 仍零改动。
- 形状闸：不认卡号，四对规则卡机读 canon 固定快照（整卡 ability 头＋逐行 logic canon）＋live truth 逐格封闭（恰 1 条 normal ability trigger0 等中性、恰 2 条 logic、每行 ca10 定值 min==max>0 type0 vo0、buff/heal/mana/handBuff/summon 等按既有闸口径中性）＋运行期投影（`TriggerAbilityRowsOf(0)` 两行 `{Ab0,Lg=i,Ca10,…}`、`AbilityDamageAt` 两行值/type/vo、Buffs 空）。漂移/判不了整卡 false 零计数零状态零日志零 RNG 回落旧路。
- 执行：0 RNG、fold1。按 truth 行序、**伤害前先解齐两行目标表**：ta30 点定 chosen；ta10 复用波3唯一解算器 `ResolveStructuredDamageHealWave3Targets`／`RunStructuredDamageHealWave3Row`；**ta110 由新 lane 自解** `MobEvent300Rules.AdjacentUnits` 原序（外侧→内侧）＋`TargetCriteriaEval.Matches`（不改共享 Wave3）。随后逐行逐存活目标走唯一 `Hurt`，已死/离场跳过。计数：executions 每卡1；steps 每行1（恒2）；applied=存活目标 Hurt 命中次数；declined 仅合计0；stunned/buffed 恒0；fired=damageHits。日志每卡 3 条：`[FixedDamage]·CARD·step0/1`＋`[FixedDamage+FixedDamage]·CARD·tactic…damageHits=…`。新只读版本化 API `StructuredAtomOwnsTacticDamageRowsForTest`／`StructuredAtomTacticDamageRowsSnapshotForTest`；通用快照仍只 v1–v5，v6/v7/v8 专属面不变。
- **truth 亲核（含对分诊摘要的订正）**：

| 卡 | 行 | truth 形状与定值 | 关键实测（B502/报告） |
| --- | --- | --- | --- |
| SOR43 Cleansing Flames | /0/0 | targeted=1；ta30 chosen 定值 3 | 敌锚点 20→17；隔格/己方同号格/双方督军不动；与 row1 合计 Applied3 |
| SOR43 | /0/1 | ta110 enemyUnits=1 includeHero/Minions/Remnants=1 定值 3 | 点定＋相邻敌人各3不含自己；外侧残骸10→7＋敌督军30→27；两翼最内各10→7；锚点hp3被row0打死后row1仍打外侧邻与督军；已死邻居跳过；直调null/已死 Declined1 |
| DA47 Blacksword Missiles | /0/0 | ta10 敌方 H/M/R traitsFilter=390(flying) 无 exclude 定值 3 | 飞督军30→27、飞兵/飞残骸10→7 |
| DA47 | /0/1 | 同池 excludeTrait=1 定值 1 | 非飞兵/普通残骸/右翼兵10→9；两行互斥；混合 Applied6 |
| TAU55 Relentless Fusillade | /0/0 | ta10 敌方 H/M/R traitsFilter=1170 excludeTrait=1（不带 markerlight）定值 2 | 不带词兵/右翼−2；带词者不吃本行 |
| TAU55 | /0/1 | 同池 traitsFilter=1170 无 exclude（带 markerlight）定值 4 | 带词督军30→26、带词兵/残骸/叠层kw2 均−4。⚠订正：两行互斥，带 markerlight **只吃 4**（不是分诊摘要的累计 6），不带只吃 2；Applied6（2+4 命中次数） |
| SW54 Fenrisian Monstrosities | /0/0 | ta10 friendly+enemy H/M/R 定值 3 | 双方督军/全部部队/残骸全体各−3；带词友方兵也只吃3 |
| SW54 | /0/1 | ta10 敌方 includeHero=1 includeMinions=1 includeRemnants=0 traitsFilter=1260(huntMark) 定值 2 | 仅带 huntMark 敌督军/存活部队再−2 累计−5；带词残骸/友方带词/无词只吃3；混合 Applied11（9+2）；row0 致死带词兵 hp3→0 时 row1 命中1/2、已死略过，Applied6；双督军已死直调 Declined1 |

- 新断言 `Editor/B502_AtomTacticDamageRows_Assert.cs` 1123 行 LF，md5 `a2377f4c8bd4cf67c03f04d7cee0a177`，Tag `[B502ATOMDMG]`，**1233** 条（host3/DATA125/POS107/EDGE41/NEG957＝错入口37＋运行期漂移191例×2＋truth漂移269例×2）。首跑即绿零红轮。旧断言零改动、无新增 notOurs 冲突（四卡全无旧名单命中）。
- 旧用例对照：`RuleEngineTest.cs:19150-19195` 真卡 SOR43 旧路正向用例 TestAdjacent 被 v9 接管后，全量 RuleEngineTest 最终树 **17368/17368** 全过（锚点/左右邻 20→17、隔格/己方不动原期望保持）。
- 风险：同步 Hurt 沿用 v1–v8 口径，不宣称与原版整表入队逐拍等价；SW54 row0 致死翻残骸后 row1 是否仍命中同对象、死亡反应改变 traits/站位的中间态未动态对拍；Hunt Mark 阵亡反应在自然 ActionScope 于原子日志后泵出不计原子计数。ta110 仅按本 lane 自解口径，未改共享 Wave3。

### 10.4 方法优化：gatekit 闸数据驱动原型（诚实收益修正）＋下一波分诊

- 新增 `Unity/工具/atomkit/gatekit/`（13 文件，未改已有 atomkit/ownerprobe/产品）：`cs/GateCore.cs` 345 行共享校验器候选、`lanes/v7_timed.lane` 19 行、`lanes/v8_unit.lane` 12 行、`gatelib.py` 213／`gategen.py` 149／`negmatrix.py` 281／selftest 6 文件／README 96 行。报告 `_tmp_view/s496_agents/method_gate/REPORT.md`（87 行）。
- 自测 `test_gatekit.py` rc0 **SELFTEST PASS=10586 FAIL=0**：v7 生成 canon 12/12 与手写逐字等价、v8 两形状一致；B498/B499 手写 360 条漂移用例判定 360/360 一致（truth 189/189 静默拒、runtime 171/171 拒且 Drift=true）；自动矩阵 truth 8378/8378 拒绝零 Drift＋runtime 1782/1782 拒绝 Drift=true，手写实改字段全部包含 missing=0（矩阵覆盖 v7 7296 例、v8 2864 例＝46.8×/14×），但通用 C# NEG runner 未实现，自动矩阵超出手写的格只证规格自洽，未逐条跑产品。
- **收益实测修正上一轮乐观估算**：v7 手写新增 698 行中闸区 403、非闸留存 295；重写后估 ~445–460 行（降 34–36%，到不了 250–300）。v8 手写 +403/−2 中闸区 251、留存 152；重写后 ~220–235 行（降 42–45%，达到区间）。共享核心 345 行一次性：前两条 lane 合计 ≈1028 vs 原 1101 仅 −7%，若加真实 DTO/CardDef 适配层 50–100 行基本打平，第三条 lane 起才有明显边际红利。结论：旧 v4–v8 冻结作 oracle；下一波紧凑封闭 lane（如 v9 这种四卡固定行）可先用 `.lane`→facts，条件分支/执行体/RNG/日志仍手写；断言自动 NEG runner 是待兑现项。
- 下一波只读分诊 `_tmp_view/s496_agents/triage_next/REPORT.md`（103 行＋`candidates_v9.tsv`）：No.1＝本段已落地的 `tactic_body_damage_rows`；No.2（条件推荐，未开工）Rally 固定伤害单位 4 卡 7 行：GSC72 Atalan Wolfquad（ta30 2→ta110 敌方1）、ASH21 Crimson Hunter（ta90 敌方 flying 非飞3/飞6）、SW33 Vindicator（ta90 敌方 huntMark 非标3/标6）、EC29 Heldrake（rally ta10 全体敌方单位+残骸 3，Pa20 休眠口径需举证；不收则掉1行仍+3卡6行）——需把 rally→trigger0 加入绑定，预期翻 `B492:109 TriggerBindingCount==4` 需裁定 4→5 或单列入口表，`RuleEngineTest` 有真卡 SW33 正向用例须守住；预计 490→497/27.40%（全 7 行）。No.3 四个单行可选（BL39/GSC32/AM14/AM37）各改不同闸/语义，不推荐单独开波。Heal/Draw/Mana/Summon/Destroy 等看过无干净大簇（详见分诊报告）。

### 10.5 证据与落账（续段 evidence 280→295，数据行 +15）

- trait930：EV-496-ALIAS-B501-ASSERT、EV-496-ALIAS-B499-REWRITE、EV-496-ALIAS-SRC-PARTIAL、EV-496-ALIAS-SRC-RULECORE、EV-496-ALIAS-SRC-B501、EV-496-ALIAS-RULEENGINE-FULL（alias2 17368）。
- v9：EV-496-V9-ASSERT、EV-496-V9-OWNERPROBE、EV-496-V9-RERUN-AFFECTED、EV-496-V9-RULEENGINE-FULL、EV-496-V9-SRC-ATOM、EV-496-V9-SRC-B502。
- L2：EV-496-L2-CONCUSSIVE-AM45（命中）；EV-496-L2-CONCUSSIVE-GSC69-NOTHIT（诚实记录环境未命中、非通过）。方法：EV-496-GATEKIT-SELFTEST。EV-484-OWNERPROBE-PROGRAM 刷新哈希（Program.cs md5 `94eff3057e1bf0ac37d2c5f63a16b1d1`）并注【496续更新】。
- 台阶账脚本 `_tmp_view/s496_atoms/update_ledger_s496_v9.py`：8 行（SOR43×2／DA47×2／TAU55×2／SW54×2）B02_damage_heal → `已实现(Editor绿)`／`current_owner=atom_tactic_body_damage_rows`／owner=主对话会话496续（原子引擎v9 纯固定伤害多行战术 tactic_body_damage_rows／Editor L1）／evidence_ids=EV-496-V9-*；v8 五行 run_notes 追加 trait930 追记并追加 EV-496-ALIAS-* 引用。progress 重生成 490/1814=27.01%，官方全行绿卡 296，部分 127，全未开工 612，未开工行 1314，免测 85/10，GAP0。issues/acceptance 未动。

### 10.6 续段后最终工作区（仍未提交、未推送）

- 续段修改/新增（叠加在 §八 之上）：修改 `RuleEngine/Core/RuleCore.cs`、`StructuredAbility_AtomEngine.cs`（最终 b8cb784e…）、`Editor/B499_AtomUnitAddTrait_Assert.cs`、`CardPresentation/Core/BattleDirectedFixture.cs`（最终 63cf68ad… 3642 行）、`Unity/工具/ownerprobe/Program.cs`／`README.md`／`ownerprobe.csproj`（100 行）、台账三件、手册待追记；新增 `RuleEngine/Core/RuleCore.ConcussiveTrait.cs(+.meta)`、`Editor/B501_ConcussiveAlias_Assert.cs(+.meta)`、`Editor/B502_AtomTacticDamageRows_Assert.cs(+.meta)`、`Unity/工具/atomkit/gatekit/`（13 文件）、两份续段记录（本报告续段/交接续段）。首段新增的 B499/B500/AtomTruthPick 等仍在。`?? .claude/worktrees/` 历史不动；`_tmp_view/*` 不入库；GraphicsSettings 干净。
- 收尾提交建议（等用户说收尾/交接/收工）：主提交＝产品（AtomEngine、AtomTruthPick、RuleCore.ConcussiveTrait、RuleCore、EffectResolver、SimpleAI、BattleDriver、CardInteraction、Fixture）＋新断言（B499/B500/B501/B502及 .meta）＋改名单旧断言（B492/B494）＋ownerprobe（Program/README/csproj）＋台账＋手册＋atomkit（含 gatekit）；docs 提交＝报告＋交接；推送失败只试一次；本地需一并推会话495遗留两提交。**本会话两次 push 尝试均被 auto 权限/网络边界拦下，未重试。**

### 10.7 续段后下一步

1. **收尾与推送**：等用户口令；本轮所有工作区改动值得提交（进度 490/1814、trait930 关闭、v9 8 行、方法工具与原型）。
2. **Player 复核（可选）**：GSC69 眩晕 Player 场景换可控环境再取（Editor B501 已权威覆）；如需要可在最终 DLL `c753b86e…` 上抽跑旧 13 场景做同 DLL 复现（旧读数来自 `5ab31223…`，产品代码对已证目标未变）。
3. **下一波扩行**：优先评估 Rally 固定伤害 4 卡 7 行（需用户裁定 B492 TriggerBindingCount 4→5 最小适配）；或四个单行可选按价值挑；分诊无其它大簇。
4. **方法优化**：gatekit 下一步若继续：真实 DTO/CardDef 适配层＋通用 C# NEG runner 落地（本轮未做），在下一新 lane 试点 `.lane` 生成 facts；旧 v4–v8 冻结作 oracle。
5. **验收层**：批验收/核销仍 0；B15 静态层未建；Editor L1 不等于正确率。退出码间歇 0xC0000005（B00-I001 类）与 `BattleAutoDrive -wfdrive` ResetClock 缺口仍留未修。
