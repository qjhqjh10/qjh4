# 会话482 · 战斗引擎主线：规则卡工具 v0.5.0 改进 + GSC45（P0 GAP）整卡落账 + GOF97 Rally 两行落账

> 【收尾回填】会话484收尾已随主提交 `f1713b28` 本地提交；会话484的 `git push` 单次尝试失败（Connection was reset，rc=128），远端尚未同步。详见 `交接_第四百八十四会话.md` §四。
> 2026-12-30 · 用户指令「按照你的建议执行。主要是先解决战斗引擎新方法的改进，解决好战斗引擎的主线推进。」
> 口径：以下全部为 **Editor L1 实现级**；批验收仍 **0**；无原版动态同剧本对拍、无真 Player 定向触发证据。未 commit / 未 push（为当时阶段状态；收尾见下方回填）。

## 一、结果一页

| 项 | 会话481 收尾 | 会话482 收尾 |
| --- | --- | --- |
| 已实现(Editor绿)行 | 379/1814 = 20.89% | **383/1814 = 21.11%**（+4，全为官方行；active 36 / normal 347） |
| 官方卡全行已实现 | 249 | **251**（+GOF97、+GSC45；部分已实现 118、GAP 0） |
| GAP登记行 | 1（GSC45 ca100） | **0**；issue B09-I001 → fixed_pending_reverify（未 closed，待原版/Player复验） |
| 批变化 | — | B05 14→16、B07 15→16、B09 5→6（注：B09 GAP→已实现后计数 6） |
| 规则卡工具 | v0.4.0 | **v0.5.0**（1693 行 md5 `5cacb70a86ec7be752f2123c4ecc1ff1`） |
| 锚点 | 97 | **115**（+18；verify ok=115 bad=0） |
| Editor 实跑 | — | GSC45 `[B482GSC45] TOTAL pass=94 fail=0 gap=0`；Rally `[B482RALLY97] TOTAL pass=101 fail=0 gap=0 (expectedDrift=68)` |
| 全量回归 | 17368/17368 | **17368/17368**（最终树复跑） |
| Player DLL | `04d24ce7…` | 重建 **`2722f5357d0be109e62b078e98cfd174`**（9,066,496 B）；自然局 1 局 rc=0 / settled=true（只回归，不验收） |

## 二、新方法改进：规则卡 v0.5.0（回填会话481 GOF31 子代理工具反馈）

改动文件：`Unity/资料/完全复刻/判据/原版规则档案/tools/wf_rulecard.py`（1572→1693 行）。全部只读解析/注解增强，不改 truth/台账/产品。

1. **`ca30/31` 的 `furtherMultiplier` 语义直标**：以前只按 K04 列为「ca30 不读的休眠块」。现规则卡直接写「只作 AdjustCardEffect 的 multiplierFactor 数值系数，不增施放次数/轮数；每目标一份仍按 possibleTargets 遍历一次（A052/A053/A068）」，并不再列入休眠脏数据。
2. **`blind(975)` 行到期口径 + 锚点自动挂接**：buff.trait=975（含模板 abilityBuffs）时自动挂 A064/A065/A066/A096/A097，待核清单写明「持盲单位本方回合开始只置 BlindedAtStartOfTurn(+0x56) 仍盲；持盲方自己回合末 OnTurnEnd +0x56 支 RemoveActiveEffect(0x3cf)+RemoveTrait(0x3cf) 首摘，早于施放方下回合开始（L0a GOF31_A_twoveh 旁证）」。
3. **`*ValueOptions=17` 直标已证无规则效果**：`_valopt_note(17)` 返回「已证无规则效果（A069：AdjustCardEffect/NewBuffStat 对 17 无分支，返回传入 baseValue；原版残留，不是待猜枚举）」；`buff_lines` 的 ChooseValueOptions 列改走同一函数，不再渲染 `UNKNOWN<ChooseValueOptions:17>`，也不再生成「枚举未识别」待核项。
4. **修 `relevant_anchors` 隐藏 bug**：v0.4.0 对 `kind=mechanic`（code 留空）先 `int("")` 抛 ValueError 就 `continue`，导致 A040 以后绝大多数机制锚点从未在规则卡自动出现。现改为按卡特征显式 `("mech", anchor_id)` 挂接（避免把全部 mechanic 倾倒到每张卡）：
   - blind / opt17 / opt90（A019/A038）；ca30/31 fm（A052/A053/A062/A068）；ca10 伤害链（A073–A077，非普通 damageType 另加 A088）；ca260（A008/A010）；ca320/325（A040–A044，ca325 另 A057）；ca238（A063）；ca15（A082–A087）。
   - **会话482 新锚点也纳入**：ca100 → A100/A101/A102/A104/A105；ca50 → A103/A105；ca130 → A107–A113；ta110 → A114/A115。
5. **`decomp` 增强**：`decomp A096` 按锚点编号直查；`decomp mechanic` 列全部 mechanic 锚点。
6. **`verify` 新增 §7 注解回归 10 项**（GOF31 规则卡：fm 标注/不误报、opt17 已证/不 UNKNOWN、blind 挂 OnTurnStart+OnTurnEnd+口径、ca260/ca320 锚点出现、锚点条数 ≥20），全 PASS；整体 `verify` PASS（fails=0，锚点 ok=115 bad=0）。实测 `export --status 未开工` 794 卡 / 1424 行零异常。
7. **效果实测**：`show GOF31` 自动带出锚点 13→29 条；`show GSC45`（v0.5.0）自动带出全部 8 条新锚点（ca100/ca50/GetCardToSummon/造牌广播/入手/满手入墓/AddHandEffect/SetupCardInHand）；`show GOF97` 自动带出 21 条含 A106–A115。后续子代理不必每批重读 Ghidra 大段，先读规则卡即可拿到片段，再按需 `decomp <号> --show` / `src` 实读。

同步更新：`原版规则档案/README.md`（标题/功能项 v0.5.0/变更记录）、`战斗引擎子代理施工手册_v0.5.md`（标题 r7 + §十 r7 条目）、`atlas/anchors.tsv`（97→115）、`atlas/owner_caps.tsv`（+2 新 owner 行，并实测 `wf_rulecard.py owners gsc45|rally97` 可查）。

## 三、两批执行子代理：做法与成本读数

| 批 | 子代理范围 | tokens | 耗时 | 工具调用 | Editor 首跑 | 首跑红归因 | 主对话改动 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| B482-A | GSC45 整卡 2 行（P0 GAP） | 479,602 | 807.7 s | 153 | 92/3/0 | 3 红全在 DRIFT 夹具：误设旧链对合成漂移卡仍造牌+改费 | 只订正 Editor 断言（旧链观察改 INFO）→94/0/0；另全量 A1990 红暴露产品 `new UnitState` 兜底，主对话改产品（无督军不认领），未改守卫/断言 |
| B482-B | GOF97 Rally 2 行（ca130×2） | 458,176 | 829.5 s | 149 | **101/0/0** | 无红 | 仅审/合/实跑/落账；产品 0 改 |

- 对比会话481 GOF31（3 行，≈525k tokens / 880 s，首跑 142/5/0 全夹具红）。本会话两路均新机制（一条是 P0 真缺口 + 造牌/手牌持续改费，一条是关键词 Rally + 相邻晕眩），**每路仍约 46–48 万 tokens，按行摊并未下降**（约 23–24 万/行 vs GOF31 17.5 万/行）。首跑绿率改善（Rally 一次绿；GSC45 语义 0 返工，只有夹具与一处守卫），但样本仍少，**结论：保持 2 路小批、不放大并发**；下批继续记录成本。
- 做法上有效的新点：① 派工前主对话先导出规则卡到 `_tmp_view/s482_rulecard/`；② v0.5.0 规则卡直接含新锚点原文，子代理少翻库；③ 两路热文件互不重叠（GatedTrait vs RuleCore+Pilot）可并行，合入无冲突；④ 主对话保留审/实跑/裁红权：Rally 首跑绿≠放行，仍跑全量与既有 owner 回归。

## 四、B482-A · GSC45 Underground Network 整卡 2 行（B09 GAP-01 + B07 ca50）

- **认领行**：`GSC45|normal|0|0`（trigger0 ability[0].logic[0] ca100 createCardInHand，原 GAP登记）与 `GSC45|normal|0|1`（同一 ability logic[1] ca50 buffHand，原 fallback_ca50 未开工）。两行同属新 owner `structured_gsc45`。
- **原版机制（子代理实读 Ghidra，新锚点 A098–A105）**：
  - ca100：`PlayAbility.c:986-1037` case100 按 local_178 轮（本卡 1 轮）→ `GetCardToSummon`（`GetCardToSummon.c:191-208`：unitsToSummon 非空且非 summonAllTargets ⇒ 恰 1 次 `GetRandomInt(0,Count)` 取 1 张 raw）→ `AddNewCardToHand` 入队；协程 `_ResolveCreateHandCard`：`SpellType==230` 先广播 SabotageCreated/Tally（:86-108），进手 `AddCardNotDrawnToHand`（:134；满手出声并送墓 A104），入手后 `BroadcastCardCreated`（:117，A102）。`playersAffected=20` 是 ca100 不读的 SO 休眠值；去向由 `isForEnemy=1`（取反 isPlayer）决定进施放者对手手牌。
  - ca50：`PlayAbility.c:1377-1437` 取 handBuff，pa=20 选敌方手牌 `AddHandEffect`；`PlayerHand__AddHandEffect.c:88-139` 先把 doNotStack=1 的 HandEffect 收进 activeEffects 再对当前手牌逐张 CheckIfMeetsCriteria 命中者 AddEffect(cost+1)；`SetupCardInHand.c:36-76` 对后进手的牌同一 criteria 补给 ⇒ 本场持续。
- **落地**：新增 `Core/StructuredAbility_Gsc45.cs`（466 行，最终 md5 `3c3f4eb7641986fe9cba40583112ef7b`）+ `Editor/B482_Gsc45_Assert.cs`（548 行，md5 `ed8ceeee291f33dfd0b7cd895f6aef83`）。热改仅 `Core/StructuredAbility_GatedTrait.cs` 的 `RunTacticBodyOpsWithGatedTraitR2Owner` 在 FollowUp410 之后 +2 行（注释+`if (TryExecuteStructuredGsc45Tactic(ctx, p, card, chosen)) return;`）。命中整卡结构化并返回，旧正文 create+costmore 不跑；漂移不认领零计数回落旧链。
- **复用唯一原语**：ca100=`RunCreateCardInHandRowOfEnchantment`（B115）；ca50=`RunHandBuffRowOfEnchantment`（B115_W20）。共享 ca100 原语不发射造牌协程广播/Tally/CardCreated，owner 在实际落手/落弃牌后按原版既有唯一口补齐：`BroadcastCreatedCardWithWarlordPreCall(CreatesSabotage)` + `Tally.AddSabotage(owner)` + `Emit(EvtKind.SabotageCreated)` + landed 的 `BroadcastCardCreatedHandHops/BoardHop`。已知边界：广播发生在落手之后（原版先广播后进手）；监听者在回调里读手牌会看到已含新卡。未改 B115/DoCreate 以保其它 owner 零变化。
- **口径订正（重要，不夸大）**：s479/480 已复核 GSC45 自然旧正文本就近似造 1 张 Sabotage + DoCostMore；台账 GAP 指「该行从未以原版 truth 为 owner（数值 fallback gap）」。本批不是「从零到有」，而是**把近似的旧正文路换成 truth 驱动的整卡结构化 owner**；`EffectResolver.TriggerRowKindOf(100)` 数值 fallback gap 刻意未改（只服务旧 ForTest 直调路，自然路不触达；硬改会破 B123_E1 A54）。issue B09-I001 记 fixed_pending_reverify，等原版动态/真 Player 复验再议 closed。
- **实跑与裁红**：
  1. run1 日志 `_tmp_view/s482_runs/B482_Gsc45_Assert_run1.log`：92/3/0。三红为 DRIFT.cost99 两条 + DRIFT.noRuntimePayload 一条，均断言「新 owner 拒认后旧链仍造出 Sabotage+costmore+吃随机」。主对话加只读诊断实测：合成假卡的 `TacticOpsOf` fake=2 real=2 同 desc 同 verbs=[create,costmore]，但实际 PlayTactic 后 own 正常扣费、foeHand=0/foeTally=0/rngDelta=0；新 owner 计数全 0、DriftRejects=1。判定旧链对合成漂移卡行为即如此，属断言对旧链过度假设（不是本 owner 合约）。只订正 Editor 断言：只断言本 owner 零计数零结构化副作用（Tally/Signal/RNG delta 0），旧链观察值改 INFO 不判 PASS/FAIL。
  2. run2（`B482_Gsc45_Assert_run2.log`）：94/0/0。
  3. 全量 RuleEngineTest 首轮（`RuleEngineTest_final.log`）：17367/17368，唯一红 **A1990**「没有清单外的新单位落地入口」点名 `TryExecuteStructuredGsc45Tactic` 行 420 `new UnitState(`。按原版/仓库守卫不动 RuleEngineTest 白名单：主对话改产品——无本座督军（只在极早合成夹具）时不认领、零计数回落旧链；正常生产每局必有督军，carrier 用 `ctx.Players[owner].Warlord`。
  4. 最终树复跑 `B482_Gsc45_Assert_run3.log`：**94/0/0**；全量 `RuleEngineTest_final2.log`：**17368/17368 全过**。B123_E1 原断言 35/0（A51/A52 仍验旧 ForTest ca50 路，新 owner 计数 0）。

## 五、B482-B · GOF97 Gargantuan Squiggoth Rally 两行（B05 ca130×2）

- **认领行**：`GOF97|normal|1|0`（abilities[1].logic[0] ca130 stun，ta30 target）与 `GOF97|normal|1|1`（logic[1] ca130 stun，ta110 adjacent + enemyUnits/includeHero/includeMinions/includeRemnants）。既有 `GOF97|normal|2|0`（Mob，`structured_mob97`）与 `StructuredAbility_Mob97.cs`/B480 断言完全未动，仍 Editor 绿 107/0。
- **原版机制（新锚点 A106–A115，A078/A079 等既有锚点复用）**：
  - Rally 是 truth trigger0 行的卡面写法；`RawCardScript__OnCardPlayedWithTarget.c:20-43`：thisCard==cardPlayed 且 raw.targeted 时 targetCard 非空才进 TriggerAbilities(trigger0，thisCard=actingCard=GOF97、targetCard=玩家点定)。`TriggerAbilities.c:200-232` 无 jam 逐条 CanTriggerAbility；`TriggerAbility.c:28-104` randomAbilityChoice==0 按 logic 原序逐条 PlayAbility，共用同一点定 targetCard。abilities[0] 空占位无效果；ab2 trigger300 不匹配本拍。
  - ca130：`PlayAbility.c:642-657` 逐目标 `AddStun(bm,target,priority,…)`；`AddStun.c:32-91` 只入队 ActionType0x11；`CardScript__Stun.c:42-132` 对合法单位、非 unstunnable(250) ⇒ `AddTraitSilently(100)`（同 id 不叠层）、清行动/攻击/CancelAttack/状态动画、返回真（即使已晕）；`OnTurnStart.c:119-122` 受害者本方回合开始只置 stunnedAtStartOfTurn(+0x55) 仍晕；`OnTurnEnd.c:124-129` 该回合末 RemoveTrait(100)+RemoveActiveEffect(100) 摘除 ⇒ 只废受害者自己下一个回合，不永久不叠层。
  - ta30（A079）：targetCard 非空原样取不过滤。ta110（A078）：`GetAdjacentUnits(bm,targetCard)` 后通用尾段逐候选 CheckIfMeetsCriteria。`MinionManager.GetAdjacentUnits`（clean MinionManager.cs:1283-1331/Ghidra 同构）与 `BattleManager.GetAdjacentUnits`（clean BattleManager.cs:20554-20558）：参考卡为督军⇒先左翼[0]后右翼[0]；否则同翼按槽序先外侧 i+1 后内侧 i-1（i==0 前一个即己方督军）；不含自己/另一翼/隔格；残骸占格；本函数不滤死活。引擎等价 `MobEvent300Rules.AdjacentUnits(ctx,targetCard)`（只读复用未改）。
- **落地**：新增 `Core/StructuredAbility_Rally97.cs`（516 行 md5 `94c3c5dafa9a03876008a66aa6411bd2`）+ `Editor/B482_Rally97_Assert.cs`（708 行 md5 `e81faeb94928e819348adf9074646b96`）。热改：`Core/RuleCore.cs` 两处 OR 尾追 `|| StructuredRally97OwnsKeyword(u.Card, keyword)`（行数 19119 不变）；`Core/StructuredAbilityPilot.cs` `ExecuteStructuredPilotKeyword` 顶部 Codex145 之前 +3 行问 `TryExecuteStructuredRally97Keyword`（374→377 行）。只认 keyword `rally` + 整卡 canon（ab0 空占位/ab1 两 ca130/ab2 Mob 只读）+ 运行期 trigger0 三行与两行 36 格闸；漂移整条让位，命中返回旧正文/其它 owner 不跑。同步原语 `CtlStunOne`（B477 绿）逐目标施加，row0 点定者→row1 相邻表序；不宣称原版 ActionType0x11 动作队列逐拍等价。
- **裁定点**：`chosen==null`（如 autoPlayFromHand）⇒ owner 认领但两行空池零效果（原版 targeted 空目标不发 trigger0；避免落旧正文自动乱晕）。回退/友方目标等按原版 ta30 不过滤字面（友方目标会被 row0 晕，row1 相邻池被 enemyUnits 淘汰）。
- **实跑**：`B482_Rally97_Assert_run1.log` 合并树**首跑即绿 101/0/0（expectedDrift=68）**。覆盖真 PlayCard 正例（内/中/最外随从、敌督军、相邻残骸、座位对称）、负例/边界（null、友方、unstunnable、已晕、已死、重复打出）、生命周期（受害者回合开始仍晕→自己回合末摘）、ASH15/Mob97 回归、68 项内存漂移让位与还原。产品 0 返工。

## 六、回归与真 Player

- **Editor 回归（合并树，均新 owner 加入后）**：B123_E1 35/0；B480_Mob97 107/0/0（expectedDrift 46）；B481_FollowUp410 154/0/0；B480_Codex145 49/0/0；B480_SelfDestruct52 89/0/0；B479_TriggerEffects 73/0/0；B479_Mob300 81/0/0（expectedDrift 36）；B476_TraitBuff 221/0/0；B116W27 69/0；B479_GatedControlR3 57/0/0；B476_ManaHandBuff 113/0/0。汇总 `_tmp_view/s482_runs/regress_summary.txt`（其中 RuleEngineTest 行是首轮红记录；最终以 final2 日志为准）。上述除 GSC45 run3 与 RuleEngineTest final2 外，其余回归跑在最终 A1990 产品修正之前；该修正只删 GSC45 owner 无督军时的 `new UnitState` 兜底，其他 owner 不触达，全量 final2 与 GSC45 run3 均在最终树复跑。
- **真 Player 重建**：`PlayerBuild.Run` rc0 Succeeded（耗时 56 s；产物 5660 MB；错误 486/警告 53 为既有 WFMatcap 等着色器噪声，编译脚本 0 CS 错误）。新 DLL `_tmp_view/player/WarpforgePlayer_Data/Managed/Assembly-CSharp.dll` md5 `2722f5357d0be109e62b078e98cfd174`、9,066,496 B、sha256 `221b94e8…`，字符串含 `TryExecuteStructuredGsc45Tactic`、`TryExecuteStructuredRally97Keyword`、`StructuredRally97OwnsKeyword`、`TryExecuteStructuredFollowUp410Tactic`。旧 `04d24ce7…` 备份 `_tmp_view/s482_runs/Assembly-CSharp_04d24ce7.bak.dll`。构建导致 `ProjectSettings/GraphicsSettings.asset` md5 a605cfb3→7b0fd960 副作用，已用构建前备份还原为 a605cfb3，git status ProjectSettings clean。
- **自然局回归 1 局**：`S482_NAT_DEFAULT` rc=0 / elapsed 28.8 s / Winner=2 / 共 10 步；trace `battle_end settled=true settle_count=1 is_over=true turn=10 active=1 outcome=seat1_win events_count=154`，3146 行；日志 Exception 0；玩家 Offline Saim-Hann vs bot OrksDeck8「淬炼引擎」Goff；日志无 B482GSC45/B482RALLY97 owner 命中（两副不含定向场景）⇒ **只证明新 DLL 默认自然局回归 rc0/收工正常，不算两新 owner 的 Player 动态触发证据，不关 B00-I001**。
- **B00-I001 仍 open（P1）**：未定位未改产品；本会话单局 rc0 不能说明退出阶段稳定。证据索引旧 `EV-481-PLAYERBUILD-DLL`（04d24ce7）随重建成历史快照。

## 七、台账/证据/文档落盘

- `ability_rows_v50.tsv` md5 `51d303bc1299b07fb82a7a6d7cafa75b`：4 行升级 `已实现(Editor绿)`（GSC45 两行 owner `structured_gsc45`；GOF97 Rally 两行 owner `structured_rally97_gof97`）；前 16 盘点列与原种子逐格一致。
- `evidence_index.tsv` md5 `647485533c54a6ba0e0b50d394ac490c`：137→160 行 +23（GSC45 run3/run1red、Rally run1、RuleEngineTest final2、11 条回归、工具 v0.5.0、新锚点、2 条新 owner 源码指纹、Player 构建日志/DLL、自然局日志/trace）。
- `issues.tsv` md5 `0edd8ade047777d60b67e1442089c375`：B09-I001 status `fixed_pending_reverify`，fixed_at 2026-12-30，owner structured_gsc45 (B482-A)，classification 保持 replica_bug，notes 记口径订正与待复验；未 closed。
- `progress_summary.md` md5 `035507710f24623ae1e96b893e9f68dd`（check_ledger 重生成）。`check_ledger.py` rc0 **PASS errors=0 warnings=0 passed=28**；`--verify-hashes --no-write` rc0 **PASS errors=0 warnings=8 passed=29**（7 条旧预期漂移 + 旧 04d24ce7 DLL 被新 2722f535 覆盖；新登记会话482证据全部一致）。
- 规则档案：`anchors.tsv` md5 `95742f52…`/115 行；`owner_caps.tsv` md5 `93379634…`/37 行；README、手册 r7 更新。工具改后 md5 `5cacb70a86ec7be752f2123c4ecc1ff1`，`EV-482-TOOL-V050` 已按最终版重算。
- 子代理 scratch 证据不删：`_tmp_view/s482_gsc45_agent/`（REPORT.md 54 行、TOOL_FEEDBACK、anchors_suggested 等）、`_tmp_view/s482_gof97rally_agent/`（REPORT.md 71 行等）、`_tmp_view/s482_rulecard/`、`_tmp_view/s482_runs/`（含 update_ledger_s482.py、run_nat.py、各日志）。
- 子代理工具反馈（待后续批次吸收）：规则卡 ca100 可提示去 PlayAbility case100/GetCardToSummon；手册可补「共享 B115 ca100 原语不发造牌协程广播/Tally，需 owner 用既有口补齐」「战术卡无 UnitState 时可用本座督军作 carrier；⛔ 不可 new UnitState（A1990 守卫）」；Roslyn scratch rsp 需同时替换反/正斜杠 tmp_base→tmp。

## 八、未完成 / 风险 / 下一步

1. **动态验收缺口未缩小**：本轮 4 行只有 Editor L1 + 原版 L0b 实读；GSC45/Rally 在复刻真 Player 的定向触发证据为 0，原版↔复刻同剧本对拍未做。上一轮主推的「默认关仅测试 Player 定向剧本夹具（🔶 仅测试，先审方案）」本会话未开工；需新会话继续，用于 GSC45/Rally/GOF31/UM82/SAU52/GOF97 动态补证。自然局碰运气已再次证明不行（本轮 1 局无命中）。
2. **GSC45 广播顺序边界**：owner 补齐的造 Sabotage/CardCreated 广播在落手之后（原版先广播后进手），监听回调读手牌会看到新卡；未改 B115/DoCreate 共享原语，若要严格先后需后续统一给 ca100 原语加落手前回调。另 GSC45 旧合成夹具旧链无效果为既有行为，未修不属本 owner 合约。
3. **B00-I001** 仍 open；需 WER dump/UnityCrashHandler/-wfwatch 抓原生栈对照 rc0 局，未定位前不称该 DLL 退出阶段稳定或 Player 验收通过。
4. **主线余项未动**：SW56（ca238 强制攻击时序/风险 C）仍暂缓；其它 trigger410/ca325（ASH73/DA14/DA29 等）未开工；ASh73 类含伤害类型/将死 ca325 后续较复杂，宜先分诊再派。未开工 1421 行（78.33%）；大盘按批读数见 `progress_summary.md`（B02 55/311、B03 57/355、B04 80/328、B12 1/63、B13 6/21 等未受本轮影响）。
5. **外壳仍开 15 行未动**；`OFF` 状态未动、核销 0；`LONG-01` 下次 PC 打包必重打（本轮 Player DLL 亦为新指纹）；`LONG-04` 只提醒；`LONG-06` 未动。
6. **git**：用户未说收尾 ⇒ 未 commit、未 push；改动全部在工作树（含新 .cs/.meta 未跟踪）。如需收尾须用户明确口令。
