// StructuredAbility_SelfDestruct52.cs — 会话 480 · B13「trigger0 → ca260 triggerEffectInCard → 模板 trigger0(带 boardCriteria 闸) ca15 doDamageAndDestroySelf」结构化 owner（首批 1 行 / 1 卡）
//
// ── 范围（只认下面这一行的整副正文；任何漂移一律整条交回旧路，⛔ 不半执行）──────────────────────────────
//   row_uid SAU52|normal|0|0 · Self-Destruction / 自我毁灭 · Sautekh(40) · Tactic(cardType20) · Rare · cost5 · spellType0 Normal · targeted0
//   卡面 EN：Destroy all friendly Canoptek Scarabs. For each one destroyed, deal 3 damage to a random enemy
//   truth SAU52.abilities[0]：trigger=0 ThisCardPlayed · 无 ability 级闸（actingCardCriteria/targetCriteria/boardCriteria/multiCountCriteria 全缺省、randomAbilityChoice=0）
//     logic[0]（唯一一行）：chosenAbility=260 triggerEffectInCard · playersAffected=0 · furtherMultiplier=0 · multiplier 缺省(any→1 轮) · chanceOfHappening=0 · checkIfCasterInPlay=0
//       targetCriteria：targetsAffected=10 allFiltered · friendlyUnits=1 · includeMinions=1 · filterSpecificCards=["SAU1"]（其余全缺省：不含督军/残骸/敌侧/条件）
//       buff：buffType=0（缺省 none，不是 buffType12/15/16 挂载）· 唯一有效载荷 buff.enchantment.m_PathID=5766222747707384423
//     → 模板 a3f0dda16acf35140add842152477c94「Self-Destruction」(mName T15 Sautekh-Self-Destruction_enchantment)
//       cardType=20 Tactic（⚠️ 与 UM82 模板的 cardType0 不同；与 T9 三张战术模板同为 20，但载荷是 ca15 不是 ca10）· spellType0 · manaCost5 · permanentBuffs [] · abilityBuffs []
//       abilities[0] trigger=0 ThisCardPlayed · triggerValue0 · 无 ability 级 actingCardCriteria/targetCriteria/multiCountCriteria：
//         boardCriteria：countCriteria{ta10 allFiltered · enemyUnits=1 · includeHero=1 · includeMinions=1 · includeRemnants=1 · conditionsFilter=220 · excludeCondition=1 · maxTargets=1 · 其余缺省}
//                        其余 board 字段缺省（playerTurn=0 Both · countOptions=0 AllTargets）· triggerIf=2 (EqualOrHigher) · referenceValue=1
//         logic[0]：ca=15 doDamageAndDestroySelf · pa=0 · ta=10 · fm=0 · mult=0 · 无 multiplier
//           targetCriteria：ta10 allFiltered · enemyUnits=1 · includeHero=1 · includeMinions=1 · includeRemnants=1 · conditionsFilter=220/excludeCondition=1 · maxTargets=1 · 其余缺省
//           damage：minDamage=3 · maxDamage=3 · damageType=0 Normal · valueOptions=0 Normal（固定 3，不掷伤害骰）
//           buff：enchantment.m_PathID=5766222747707384423（模板自指；ca15 原版 PlayAbility 不读 buff，仅入 canon 形状闸）
//
// ── 原版第一权威（会话480 本代理逐段实读；G=d:/2/tools/decomp_full 伪C · I=.../cpp2il/out_il2csharp/Assembly-CSharp 可读C#仅作对照）──────
//   【外层 ①】战术 SAU52 的 ThisCardPlayed(trigger0) ability → CanTriggerAbility（本行 ability 级无闸）→ PlayAbility：
//     · multiplier.targetsAffected(+0x10)==0(any) ⇒ local_178=1；furtherMultiplier(+0x38)==0 不乘 ⇒ 恰 1 轮（PlayAbility.c:185-236）。
//     · possibleTargets = GetTargets(logic.targetCriteria, thisCard=SAU52 itself(owner=p), actingCard, targetCard, checkMaxTargets=1)。
//       GetTargets ta=10 支（GetTargets.c:972-989）：按 thisCard 所在方取 friendlyUnits(+0x14) 一侧、includeHero(+0x16)=0 / includeMinions(+0x17)=1 / includeRemnants(+0x1b)=0；
//       GetUnitsInPlayPooledList.c:30-86 只收 IsInPlay∈{2,15,3,17} 的牌（state5 waitingToDie 不在内；param_9=0 也不收将死）；再逐候选 CheckIfMeetsCriteria（GetTargets.c:1084-1097）：
//         FilterMethods__CheckIfMeetsCriteria.c:216-228 同侧要 friendlyUnits；:273-293 includeRemnants=0 剔残骸、卡种 0 Minion 要 includeMinions、Hero 要 includeHero；
//         :298-303 conditionsFilter 本行 0；:385-394,470-482 filterSpecificCards 非空白名单——逐个比候选 raw+0x38(uniqueId) 与列表项+0x38，命中才留（"SAU1"）。
//       maxTargets(+0x40)=0 ⇒ GetTargets.c:1164 不裁、不掷随机。
//       ⇒ 外层 = **己方在场、非残骸、卡种部队、卡 id 恰为 SAU1（Canoptek Scarab，含同名 token 实例）的全部单位**；不含督军、不含敌方 SAU1、不含残骸/军械/其它近似名卡（SAU27 Scarab Swarm 等）。
//     · PlayAbility.c:2534-2551（跳转 0x104）→ LAB_18081e1c0:2851-2877：模板 raw=logic.buffEffect.enchantment（buffType 缺省 0≠16，不读 cardChosenInSelection）；
//       1 轮 × 外层列表逐个 T 调 `CardScript__TriggerOtherCardAbility(T, raw, 0)`（CardScript__TriggerOtherCardAbility.c:14-22）。
//   【模板立即触发，不是挂附魔】
//     CardScript__TriggerOtherCardAbility.c → RawCardScript__OnTriggerEffectInCard.c:9-16：TriggerAbilities(raw=模板, trigger=0, bm, thisCard=T, actingCard=T, targetCard=0, 匿名(0), 1, 0, ignoreRandom=0, 0)。
//     RawCardScript__TriggerAbilities.c:42-48,199-233：param_4=T 非空；param_8=1；模板 raw.cardAbilities(+0x290) 非空 ⇒ 直扫 raw.cardAbilities；逐条 CardAbility__CanTriggerAbility(ability, trigger0, bm, thisCard=T, actingCard=T, targetCard=0, ignoreRandomTrigger=0, 0)：
//       CardAbility__CanTriggerAbility.c:131-139（clean CardAbility.cs ThisCardPlayed 支对照）：actingCardCriteria/targetCriteria（模板 ability 级均缺省）过后，**第三道闸 BoardAnalysis.MeetsCriteria(bm, boardCriteria, thisCard=T, actingCard=T, targetCard=0, ignoreRandom=0)**。
//       RawCardScript__TriggerAbilities.c:226-233（multiCountCriteria==null）→ RawCardScript__TriggerAbility(raw, ability, bm, thisCard=T, actingCard=T, targetCard=0, …, 0, -1)。
//       RawCardScript__TriggerAbility.c:25-33,73-104：AbilityData.SetNewData(raw+0x308, thisCard=T, actingCard=T, targetCard=0, …)；ability.randomAbilityChoice(+0x48)=0 ⇒ 顺序跑 ability.logic(+0x50) 每一条 → AbilityLogic__PlayAbility(logic0, bm, abilityData, trigger=0, 0)。
//       模板 CardType=20 只决定数据归属；本链不建 ActiveEnchantments、不写目标附魔账（T9/UM82 同形）。
//   【boardCriteria 闸：每只甲虫各自站在自己的 isPlayer 上数一次】
//     BoardAnalysis__MeetsCriteria.c:33-53,94-147（Ghidra 实读；clean BoardAnalysis.cs:9-135 对照）：
//       param_2=boardCriteria 非空、+0x18 countCriteria 非空、playerTurn(+0x10)=0 Both ⇒ 不判回合；
//       （ignoreRandom=0 且 triggerIf(+0x24)==8 RandomChance 且 referenceValue(+0x28)>0 才掷[0,100)；本模板 triggerIf=2，不进）；
//       countCriteria.targetsAffected(+0x10)=10≠0 ⇒ `lVar2 = AbilityLogic__GetTargets(bm, countCriteria, thisCard=T, actingCard=T, targetCard=0, checkMaxTargets=1, 0)`（:101），count = 返回表.Count（:103）；
//         countOptions(+0x20)=0 ⇒ 不折成敌我差；
//       triggerIf(+0x24)==2 ⇒ :125-129 `if (count < referenceValue(+0x28)) return false` ⇒ `count >= referenceValue(1)` 才继续；否则 CanTriggerAbility=false，该 T **完全不触发**（不标记死亡、不扣血、不掷逻辑目标骰）。
//       ⚠️ countCriteria 自带 maxTargets=1，且这里是带 checkMaxTargets=1 的 GetTargets（不是纯计数）：GetTargets.c:1164-1171 在「池数 > maxTargets」时裁剪；
//          targetSelectMethod(+0x44)=0 缺省 ⇒ default 支 :1250-1270：循环 maxTargets=1 次：`idx=GetRandomInt(bm,0,pool.Count)` → 取该项并从暂存表 RemoveAt。
//       ⇒ 闸实际语义：合法敌方单位数 N≥1 才过；**N>1 时这一次「预检」就先消耗 1 个随机数**（选出的那 1 个被丢弃，只用于让 count=1≥1）；N==1 不掷；N==0 不掷且不过闸。
//         countCriteria 与下方 logic.targetCriteria 逐格相同（truth 实读；canon 字面亦同）——但仍是两次独立 GetTargets，各掷各的。
//   【模板 ca15：伤害 3 → 自身(actingCard=T) 自我摧毁】
//     AbilityLogic__PlayAbility.c:185-290：先按 multiplier 算轮数（模板 multiplier 缺省 → 1）；:262 `possibleTargets = GetTargets(logic.targetCriteria, abilityData{T,A,0}, checkMaxTargets=1)`。
//       ta10 enemyUnits=1 includeHero=1 includeMinions=1 includeRemnants=1；逐候选 CheckIfMeetsCriteria → conditionsFilter=220 `MeetsConditionCriteria.c:253-257` = EnoughPendingDamageToDie(candidate)，
//       excludeCondition=1 → `MeetsConditionCriteria.c:384-388` 取反 ⇒ **只留未被判将死的候选**（枚举名 dealtKillDmg 误导，实为「将死」；既不是已受伤也不是曾击杀）。
//       maxTargets=1 → 池数 N>1 时再走 GetTargets.c:1164-1171,1252-1270 default：`GetRandomInt(bm,0,N)` 恰掷 1 次取 1 个；N==1 不掷、直接拿唯一；N==0 空表。
//     PlayAbility.c:1629-1674（case 0xf）：GetValueFromCriteria(opt=0,min=3,max=3) → 3（不掷）；DamageInfo(thisCard=T, 3, DamageType 0 Normal, maxDamage 3)；
//       opt!=90 且 type==5 才 LogError 改类型，本行 type0 不进；:1671-1674 调 `BattleManager__DealMultiDamageAndDestroySelf(bm, dmgInfo, possibleTargets, priority=abilityData+0x44, checkIfCasterInPlay=logic+0x74, actingCard=abilityData+0x18=T, blockPlayerActions)`。
//     BattleManager__DealMultiDamageAndDestroySelf.c:39-108（Ghidra 全文 116 行；clean BattleManager.cs:19480-19519 对照）：
//       BattleAction(type 0x4b=75 doMultiDamageAndDestroySelf, checkIfCasterInPlay, casterCard=actingCard=T, blockPlayerActions)；
//       新表 AddRange(targets=possibleTargets)；**立即 `CardScript__SetAsUnitDestroyed(T)`**（:50；SetAsUnitDestroyed.c:19-30：仅当 T 状态 ∈{2,15,3,17} 时置 +0x228=5 waitingToDie，否则警告返回）；
//       `AddAutoActionToQueue(action, priority, 0)`（:98，只入队，不在此时结算伤害）；随后对 targets 每个 `CardScript__RecordPendingDamage(target, dmgInfo, 0)`（:107，登记将结伤害）。
//     BattleManager._ResolveMultiDamageAndDestroySelf_d__457__MoveNext.c（Ghidra 全文 334 行；clean BattleManager.cs:36242+ 对照）：
//       state0（:44-55）：battleAction.multiTargetCard 为空 ⇒ FinishResolvingAction 直接返回（⚠️ 这条尾路里不会走 state1＝不会触发自我死亡链）；否则 _i=0 逐目标：
//         target.IsInPlay() 为假 ⇒ break 到警告并抛；:145 GetDeathType(action, DamageInfo) → :150 GetAdjustedDamage(target, damageInfo, true) → :155 BroadcastUnitDamaged(target, adjusted, true) →
//         最后一个目标：`ReceiveDamage(target, deathType, adjusted, false)` 协程并 yield（state=1）；非最后目标 fire-and-forget 后继续下一目标。
//       state1（:205-316，最后一个目标的 ReceiveDamage 协程跑完之后）：`casterCard=battleAction.casterCard=T` → :206 SetAsUnitDestroyed(T) → :209 `T.TriggerUnitDeathActions(UnitDeathType.undefined, T, 2)` →
//         :211 AddReassembleMinionsOrder(bm, T.isPlayer) → :266 ResolveDeadCard(T, copy) → :314 BroadcastDeadUnit(bm, copy, 0) → :316 T+0x222=1 → （若 ResolveDeadCard 返回真则 state=2 再 yield）→ 继续/结束。
//       ⇒ **先对目标结算伤害（含其死亡处理），最后一个目标伤害协程结束后，才把 T 离场并广播 T 的死亡**；T 的「将死」标记在入队那一刻已打上。
//       ⇒ GetDeathType.c:259-260,371-372,455：damageInfo.damageType(+0x1c)=0 不进 ==8 支、不命中 0x1088 掩码(位3/7/12⇒20 ability)，落到末尾默认 return 0；
//         :136-147 / :244-255 两处「牌种 IsSpellType⇒30 tactic」检查所读 action 字段未逐偏移坐实属于哪一格（本 action targetCard 为空、casterCard=T 是 SAU1 部队非法术）⇒ 按本 action 形态判为 undefined(0)；
//         自我死亡那条链在 MoveNext.c:209 显式传 UnitDeathType.undefined(0)。（未做原版动态对拍，如实标着。）
//   【随机次数/顺序（一次 SAU52 结算；外层 N_out 只己方 SAU1，各自面对敌方合法池 N_in）】
//     · 外层选甲虫：0 次随机（ta10 全取、maxTargets0）。
//     · 入队/选目标阶段（原版对每只甲虫 T 同步做，中间只打状态标、不结算伤害）：
//         ① boardCriteria 预检：N_in>1 → 1 次 GetRandomInt(0,N_in)（结果丢弃）；N_in≤1 → 0 次。N_in=0 ⇒ 该 T 被闸挡下，以下全不发生。
//         ② 逻辑目标：N_in>1 → 1 次 GetRandomInt(0,N_in) 选 1 个；N_in==1 → 0 次取唯一；N_in==0 不可达（闸已挡）。
//       ⇒ 每只过闸的甲虫 2 次（N_in>1）或 0 次（N_in==1）选目标随机；**没有伤害数值骰**（固定 3）。
//     · 之后按入队顺序（=外层列表顺序）逐 action 结算伤害+自我死亡；伤害固定 3，不再掷随机。
//       原版在入队阶段把已登记给各敌方的 pendingDamage 计入后续甲虫的 cond220「将死」判定 ⇒ 累计待结伤害足以致死的敌方不再进后续池/预检；
//       在无中间响应改血的静态盘面上，这与「前面的甲虫已实打掉血/已死」时的合法池等价（本 owner 逐只过闸→选目标→立刻 Hurt→DestroyUnitSelfCore，正是按此等价实现）。
//
// ── 落到本 owner（复用 B115 唯一 ca15 执行器 + 既有原语，不另造平行系统）─────────────────────────────────────────
//   · 入口 = `RuleCore.RunTacticBodyOpsWithGatedTraitR2Owner`（StructuredAbility_GatedTrait.cs）：R2/R3a/T9 未命中之后、W5 系列之前一行询问本 owner；命中即整副结构化并返回，旧 ResolveOps 不再跑。
//   · 外层目标 = 既有 B115 `ResolveEnchantmentTargets(ctx, owner, carrier:null, chosen:null, ta:10, card:SAU52, runtimeRow, "triggerEffectInCard")`（AllUnitsBothSides 超集 + TargetCriteriaEval 36 格 + filterSpecificCards 按卡 id + maxTargets）。
//   · ⚠️ 普通卡运行时行 `TriggerAbilityRowsOf(0)[0]` 由 `CardDatabase.MapTriggerAbilityIndices` 装载：只写 Ab/Lg/Trigger/TriggerValue/Ca/Pa，**`Ta/Fm/Mult` 留缺省 -1（未知）**（CardDef.cs TriggerAbilityIndexSpec 注释明说「卡表主路还没写这一格」）。
//     外层 ta 只取 truth DTO `lg.targetCriteria.targetsAffected`；运行期用 `card.AbilityTargetCriteriaAt(row.Ab,row.Lg).TargetsAffected==10` 复核（不要读 `row.Ta`）。
//     只有附魔模板行（`MapEnchantmentTriggerAbilityIndices` + `FillEnchantmentIndexPayload`）才带 Ta=10/Fm=0/Pa=0；模板解算用 `tmpl.TriggerAbilityRowsOf(0)[0]`，不拿普通卡行顶替。B115 ca15 执行器内部自取模板行。
//   · 模板本体闸 = truth 模板 ability/logic canonical + 显式 boardCriteria/countCriteria/logic/damage/条件复核；运行期 = ctx.FindEnchantmentTemplate(token) + CardType==20 + TriggerAbilityRowsOf(0) 唯一行 ab0/lg0/trigger0/Ca15/Ta10/Fm0/Pa0 + AbilityDamageAt=={3,3,0,0} + 36 格/cond220/ex=true。
//   · 逐只甲虫（外层列表顺序 T）：
//       ① boardCriteria 预检：调一次 B115 同一目标解算器 `ResolveEnchantmentTargets(ctx, owner, carrier:T, chosen:null, ta:10, tmpl, row, "boardCriteria")`。
//          该解算器 = AllUnitsBothSides + TargetCriteriaEval.Matches（36 格 + cond220/ex）+ maxTargets 随机裁剪（`ctx.GetRandomInt(0,copy.Count)`）。
//          boardCriteria.countCriteria 与模板 logic.targetCriteria 逐格相同（已由 truth 闸分别核过）⇒ 这一次调用即原版 BoardAnalysis.c:101 的 GetTargets(countCriteria,…,checkMaxTargets=1)。
//          返回表长度 = 原版裁剪后的 count（0 或 1）；`count < referenceValue(1)` ⇒ 闸不过，该 T 什么都不发生（不掷逻辑目标骰、不伤害、不标记）。N>1 时这一步已先消耗 1 个随机。
//       ② 过闸 ⇒ 用**临时** ActiveEnchantment{Card=tmpl, Effect=null}（不挂载、不写目标附魔账）调 B115 唯一执行器 `RunEnchantmentLogicRows(ctx, transient, carrier:T, owner, slot, 0, "ThisCardPlayed", actingCard:T, targetCard:null)`：
//          B115 对模板唯一 logic（ca15）走既有 `RunDoDamageRowOfEnchantment(destroySelf:true)`：
//            · 内部再调一次 `ResolveEnchantmentTargets(ctx, owner, carrier:T, chosen:null, row.Ta=10, tmpl, row,"doDamage")` = 原版 PlayAbility ca15 的 possibleTargets GetTargets（N>1 再消耗 1 个随机）；N==1 不掷；maxTargets1 恰得 1 个。
//            · 固定值：TryResolveCriteriaValue(opt0,min3,max3) ⇒ 3（不掷）。rollPerTarget=false（type0/opt0）。
//            · 逐目标：`Hurt(ctx, target, 3, by+"·附魔伤害", actingCard:T, deathType:DeathTypeOfSource(ctx, dmg.Type=0), kind:DamageKind.Spell)`（唯一伤害口；actingCard=甲虫 T ⇒ 击杀记给 T）。
//            · destroySelf：`DestroyUnitSelfCore(ctx, o, T)`（B115 ca15 与主动能力共用的自我摧毁原语：Health=0 → CleanupDeaths；绕过护甲/幸存者，与原版 SetAsUnitDestroyed→死亡链同口径）。
//          ⇒ 本 owner **不复制**任何 ca15 伤害/自毁/选目标/裁骰/条件求值代码，B115 旧表/旧断言零改动。
//       ③ 然后轮到外层下一只 T：此时前一只已实际出伤/（可能）离场/自我摧毁，敌方池是真实的存活/剩余血量状态。
//   · 与「全部先选目标再逐个结算」的差异（如实标）：原版 ca15 是入队动作，所有 T 的 SetAsUnitDestroyed/pendingDamage 登记同步完成，伤害与死亡链在队列阶段才执行；
//     B115 执行器在本引擎是同步的：伤害(Hurt 同步结算死亡) → 自我摧毁 → 下一只 T 的预检。合法池随累计伤害的演化在静态盘面上等价（已损血存活⇒仍合法；累计致死⇒已死不合法；与原版 pending 累计判将死同集）；
//     **可能可观察的差异仅在**「前一只的伤害/死亡同步触发的响应」改变了后续 T 的敌方池/血量或随机流，或响应观察「其它甲虫此刻应已经是 waitingToDie」这类中间态时（本引擎没有 waitingToDie 逐只标状态）。
//   · 死亡归属/死因：B115 `RunDoDamageRowOfEnchantment` 传 deathType = `DeathTypeOfSource(ctx, dmg.Type=0)`。战术体内 ctx.CreationSource=SAU52(tactic) ⇒ 通常为 UnitDeathType.Tactic(30)（若 ctx.ActingUnit 非空则按其卡种，多半 Unknown(0)）；`DestroyUnitSelfCore` 同理用 `DeathTypeOfSource(ctx)`。
//     原版 GetDeathType 对本 action 判为 undefined(0)（见上；未动态证）；按 CleanupDeaths.cs `switch (deathType)` 现读，死因三族只对 {CombatAttacker10, Ability20, Poison40} 发 175/180/170；**0 与 30 同为「一条都不发」** ⇒ 当前引擎无可观察差异，如实记录；若将来有消费 Tactic30 的规则须回改。
//     甲虫对敌伤害的击杀归属：Hurt actingCard=T（原版 DamageInfo 来源 thisCard/actingCard=T）；甲虫自我死亡经 DestroyUnitSelfCore(CleanupDeaths actingCard:null) 不记给任何人击杀。
//
// ── 与既有文件/旧路的边界 ─────────────────────────────────────────────────────────────────────────
//   · 不改 T9 `StructuredAbility_TriggerEffectInCard.cs` 白名单（ASH43/ASH46/GOF41）/断言；不改 UM82 `StructuredAbility_Codex145.cs`；不改 B115 文件与旧断言；本表只此 1 行逐行白名单，不按卡名/前缀通配。
//   · 唯一热文件改动 = StructuredAbility_GatedTrait.cs `RunTacticBodyOpsWithGatedTraitR2Owner` 在 T9 调用之后加一行 `if (TryExecuteStructuredSelfDestruct52Tactic(ctx, p, card, chosen)) return;`。
//   · 旧正文路：SAU52 卡面被 EffectText 解析为「destroy(按卡名筛 Canoptek Scarab 的己方目标)」+「deal 3 damage to a random enemy」带 `CountRef/CountScope=died`；
//     `EffectResolver` 的 for-each 旧路按 `ctx.DiedThisTurn`（本回合累计阵亡，含施放前其它死亡、任何阵营任何死因）决定重复次数，且在 destroy op 全部跑完后才逐次随机出伤；没有 boardCriteria 预检、没有每只甲虫两次掷骰、没有逐只甲虫 actingCard 归属/将死排除。
//     本 owner 命中时 RunTacticBodyOps 直接 return，旧 ResolveOps 不跑；形状/模板/运行期任一漂移 ⇒ TryGet/TryValidate 返回 false ⇒ 整条回落旧路（此时未掷任何随机、未改任何状态，⛔ 不半执行）。
//   · 不改 truth/引擎数据/模板；不伪造 PersistentEffects/旧日志串。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const int SelfDestruct52TriggerNumber = 0;
        internal const int SelfDestruct52CaTriggerEffectInCard = 260;
        internal const int SelfDestruct52CaDamageAndDestroySelf = 15;
        internal const int SelfDestruct52TemplateTa = 10;
        internal const int SelfDestruct52DamageAmount = 3;
        internal const int SelfDestruct52BoardTriggerIfEqualOrHigher = 2;

        sealed class StructuredSelfDestruct52Row
        {
            public string CardId, Name;
            public int Cost, CardType, TriggerNumber, Ca;
            public long TemplatePathId;
            public string TemplateId, TemplateName;
            public string AbilityCanon, LogicCanon, TemplateAbilityCanon, TemplateLogicCanon;
            public int TemplateCardType, TemplateCa, TemplateTa, TemplateMinDamage, TemplateMaxDamage, TemplateDamageType, TemplateValueOptions;
            public int TemplateCondition, TemplateExclude, TemplateMaxTargets, TemplateSelectMethod;
            public int TemplateBoardTriggerIf, TemplateBoardReferenceValue, TemplateBoardCountOptions, TemplateBoardPlayerTurn;
        }

        sealed class StructuredSelfDestruct52Plan
        {
            public StructuredSelfDestruct52Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public CardDef.TriggerAbilityIndexSpec[] RuntimeRows;
            public string CardId;
        }

        /// <summary>Edit-only readout for DATA assertions (never participates in gameplay decisions).</summary>
        public sealed class SelfDestruct52Snapshot
        {
            public string CardId, Name, TemplateId, TemplateName, AbilityCanon, LogicCanon, TemplateAbilityCanon, TemplateLogicCanon;
            public int Cost, CardType, TriggerNumber, Ca, RowCount, TemplateCardType, TemplateCa, TemplateTa, TemplateMaxTargets, TemplateSelectMethod;
            public int TemplateMinDamage, TemplateMaxDamage, TemplateDamageType, TemplateValueOptions, TemplateCondition, TemplateExclude;
            public int TemplateBoardTriggerIf, TemplateBoardReferenceValue, TemplateBoardCountOptions, TemplateBoardPlayerTurn;
            public long TemplatePathId;
        }

        // 真值快照：cards_truth.json（wf_rulecard verify 指纹 md5 2e1f9bb681231077120474fcf98f5ab7）live 实读经 GtCanonAbility/GtCanonLogic 同算法（tools/gt_canon.py）逐字输出。
        // 模板 pathid → uniqueId：cards_raw.json path_id → a3f0dda16acf35140add842152477c94；模板 truth=cards_truth.json[id=a3f0…].abilities[0]；模板表=enchantment_templates.json 同源。
        static readonly StructuredSelfDestruct52Row[] _structuredSelfDestruct52Rows =
        {
            new StructuredSelfDestruct52Row
            {
                CardId = "SAU52", Name = "Self-Destruction", Cost = 5, CardType = 20,
                TriggerNumber = SelfDestruct52TriggerNumber, Ca = SelfDestruct52CaTriggerEffectInCard,
                TemplatePathId = 5766222747707384423L,
                TemplateId = "a3f0dda16acf35140add842152477c94",
                TemplateName = "Self-Destruction",
                AbilityCanon = null,
                LogicCanon = "buff=enchantment=m_PathID=5766222747707384423;chosenAbility=260;targetCriteria=filterSpecificCards=[\"SAU1\"];friendlyUnits=1;includeMinions=1;targetsAffected=10",
                TemplateAbilityCanon = "boardCriteria=countCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10;referenceValue=1;triggerIf=2",
                TemplateLogicCanon = "buff=enchantment=m_PathID=5766222747707384423;chosenAbility=15;damage=maxDamage=3;minDamage=3;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
                TemplateCardType = 20,
                TemplateCa = SelfDestruct52CaDamageAndDestroySelf,
                TemplateTa = SelfDestruct52TemplateTa,
                TemplateMinDamage = SelfDestruct52DamageAmount, TemplateMaxDamage = SelfDestruct52DamageAmount, TemplateDamageType = 0, TemplateValueOptions = 0,
                TemplateCondition = 220, TemplateExclude = 1, TemplateMaxTargets = 1, TemplateSelectMethod = 0,
                TemplateBoardTriggerIf = SelfDestruct52BoardTriggerIfEqualOrHigher, TemplateBoardReferenceValue = 1, TemplateBoardCountOptions = 0, TemplateBoardPlayerTurn = 0,
            },
        };

        internal static int _b480Sd52Executions;
        internal static int _b480Sd52TemplateTriggers;
        internal static int _b480Sd52TemplateFires;
        internal static int _b480Sd52BoardGateRejects;
        /// <summary>诊断读数：本 owner 真正认领并跑完一次 SAU52 战术正文的次数（只增；Reset 仅供断言）。</summary>
        public static int StructuredSelfDestruct52ExecutionsForTest { get { return _b480Sd52Executions; } }
        /// <summary>诊断读数：本 owner 对外层每个己方 SAU1 发起的模板 trigger0 入口调用数（= 原版 ca260 逐个目标 TriggerOtherCardAbility 调用数，含被 boardCriteria 闸挡下的）。</summary>
        public static int StructuredSelfDestruct52TemplateTriggersForTest { get { return _b480Sd52TemplateTriggers; } }
        /// <summary>诊断读数：模板 trigger0 过闸并交给 B115 ca15 执行器跑的次数（每只= 3 点伤 + 自我摧毁）。</summary>
        public static int StructuredSelfDestruct52TemplateFiresForTest { get { return _b480Sd52TemplateFires; } }
        /// <summary>诊断读数：模板 trigger0 被 boardCriteria（合法敌方池数 &lt; 1）挡下、未发生的次数。</summary>
        public static int StructuredSelfDestruct52BoardGateRejectsForTest { get { return _b480Sd52BoardGateRejects; } }
        public static void ResetStructuredSelfDestruct52ForTest()
        {
            _b480Sd52Executions = 0; _b480Sd52TemplateTriggers = 0; _b480Sd52TemplateFires = 0; _b480Sd52BoardGateRejects = 0;
        }

        static readonly HashSet<string> _b480Sd52DriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredSelfDestruct52Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_b480Sd52DriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B480-SAUSELF] 白名单卡「" + cardId + "」的形状与审计快照不符（" + why + "）⇒ 本卡整条回落旧路（⛔ 不半执行）。");
        }

        static StructuredSelfDestruct52Row FindStructuredSelfDestruct52Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredSelfDestruct52Rows.Length; i++)
                if (string.Equals(_structuredSelfDestruct52Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredSelfDestruct52Rows[i];
            return null;
        }

        /// <summary>truth BuffDto 只允许「buffType0 none + 唯一 enchantment PPtr=m_PathID」，其余 30 格全默认。Unity JsonUtility 会把缺省嵌套对象物化为全 0 非 null，所以按字段值判。</summary>
        static bool Sd52BuffIsOnlyEnchantment(CardAbilitiesTruth.BuffDto b, long pathId)
        {
            if (b == null) return false;
            if (b.enchantment == null || b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != pathId) return false;
            return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0
                && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                && b.buffType == 0 && b.trait == 0 && b.traitValue == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 0
                && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0
                && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText);
        }

        /// <summary>truth CountCriteriaDto（boardCriteria.countCriteria）逐格 == 模板 ca15 逻辑目标：ta10 · enemyUnits · hero+minions+remnants · cond220/ex1 · maxTargets1 · 其余全默认。</summary>
        static bool Sd52BoardCountCriteriaIsExactEnemyPool(CardAbilitiesTruth.CountCriteriaDto c)
        {
            if (c == null) return false;
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
            return c.targetsAffected == 10 && c.enemyUnits == 1 && c.friendlyUnits == 0
                && c.includeHero == 1 && c.includeMinions == 1 && c.includeRemnants == 1
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeHeroParts == 0
                && c.conditionsFilter == 220 && c.excludeCondition == 1 && c.maxTargets == 1 && c.targetSelectMethod == 0
                && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 0 && c.excludeTrait == 0
                && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.selectFromChooseResolution == 0
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.spellType == 0;
        }

        /// <summary>truth CriteriaDto（模板 logic[0].targetCriteria）：与 boardCriteria.countCriteria 逐格相同（两处独立对象，各自核）。</summary>
        static bool Sd52TemplateLogicCriteriaIsExactEnemyPool(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return false;
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
            return c.targetsAffected == 10 && c.enemyUnits == 1 && c.friendlyUnits == 0
                && c.includeHero == 1 && c.includeMinions == 1 && c.includeRemnants == 1
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeHeroParts == 0
                && c.conditionsFilter == 220 && c.excludeCondition == 1 && c.maxTargets == 1 && c.targetSelectMethod == 0
                && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 0 && c.excludeTrait == 0
                && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.selectFromChooseResolution == 0
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.spellType == 0;
        }

        /// <summary>严格形状闸：白名单 id + 运行时 CardDef（名/费/卡种 tactic 且非单位） + live truth 整副 ability/logic canonical == 快照 + 显式字段复核 + 运行时 trigger0 行/36 格一致。
        /// 任一不符 ⇒ false ⇒ 整条回落旧正文链。不看 chosen、不读局面、不触计数、不掷随机。</summary>
        static bool TryGetStructuredSelfDestruct52Plan(CardDef card, out StructuredSelfDestruct52Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredSelfDestruct52Row(card.Id);
            if (w == null) return false;
            if (card.CardType != w.CardType || card.IsUnit || card.Cost != w.Cost || !string.Equals(card.Name, w.Name, StringComparison.Ordinal))
            { NoteStructuredSelfDestruct52Drift(card.Id, "运行时卡面字段漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " cost=" + card.Cost + " name=" + (card.Name ?? "null")); return false; }
            var tc = CardAbilitiesTruth.Find(w.CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredSelfDestruct52Drift(card.Id, "truth 缺卡或 abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null || ab.trigger != w.TriggerNumber || ab.logic == null || ab.logic.Length != 1)
            { NoteStructuredSelfDestruct52Drift(card.Id, "truth ability[0] 不是唯一 trigger0 / logic 行数≠1"); return false; }
            string gc = GtCanonAbility(ab);
            if (!string.Equals(gc, w.AbilityCanon, StringComparison.Ordinal))
            { NoteStructuredSelfDestruct52Drift(card.Id, "ability 级规范快照漂移 live=[" + (gc ?? "null") + "]"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredSelfDestruct52Drift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredSelfDestruct52Drift(card.Id, "logic[0].chosenAbility≠" + w.Ca); return false; }
            string lc = GtCanonLogic(lg);
            if (!string.Equals(lc, w.LogicCanon, StringComparison.Ordinal))
            { NoteStructuredSelfDestruct52Drift(card.Id, "logic[0] 规范快照漂移 live=[" + (lc ?? "null") + "]"); return false; }

            // 显式语义复核（即便 canonical 实现将来被改坏，下面也会把非本族形状挡掉）
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) { NoteStructuredSelfDestruct52Drift(card.Id, "ability 级头字段非默认"); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredSelfDestruct52Drift(card.Id, "ability 级 criteria 非空（本行 truth 全缺省）"); return false; }
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) { NoteStructuredSelfDestruct52Drift(card.Id, "pa/fm/chance/checkIfCasterInPlay 非本行默认"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredSelfDestruct52Drift(card.Id, "multiplier 非空（外层轮数不再恒 1）"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredSelfDestruct52Drift(card.Id, "ca260 外层行夹带 damage/heal/handBuff/manaBuff/summon（非本族形状）"); return false; }
            var cr = lg.targetCriteria;
            if (cr == null || cr.targetsAffected != 10 || cr.friendlyUnits != 1 || cr.enemyUnits != 0 || cr.includeMinions != 1 || cr.includeHero != 0 || cr.includeRemnants != 0
                || cr.includeSelf != 0 || cr.includeSpells != 0 || cr.includeWhispers != 0 || cr.includeWeapons != 0 || cr.includeHeroParts != 0
                || cr.maxTargets != 0 || cr.targetSelectMethod != 0 || cr.excludeNotSelf != 0 || cr.excludeSimilarCards != 0 || cr.excludeTargetted != 0
                || cr.excludeFriendlyHero != 0 || cr.excludeEnemyHero != 0 || cr.conditionsFilter != 0 || cr.excludeCondition != 0
                || cr.chosenArmy != 0 || cr.armyFilter != 0 || cr.keywordFilter != 0 || cr.excludeRace != 0 || cr.traitsFilter != 0 || cr.excludeTrait != 0 || cr.spellType != 0
                || cr.attackFilter != 0 || cr.attackFilterOption != 0 || cr.currentHealthFilter != 0 || cr.currentHealthFilterOption != 0
                || cr.manaCostFilter != 0 || cr.manaCostFilterOption != 0 || cr.rarityFilter != 0 || cr.rarityFilterOption != 0
                || cr.selectFromChooseResolution != 0 || (cr.excludeEnchantments != null && cr.excludeEnchantments.Length > 0)
                || cr.filterSpecificCards == null || cr.filterSpecificCards.Length != 1 || !string.Equals(cr.filterSpecificCards[0], "SAU1", StringComparison.Ordinal))
            { NoteStructuredSelfDestruct52Drift(card.Id, "外层 targetCriteria 不是 ta10 friendly{minions} 白名单[SAU1] 全取"); return false; }
            if (!Sd52BuffIsOnlyEnchantment(lg.buff, w.TemplatePathId))
            { NoteStructuredSelfDestruct52Drift(card.Id, "buff 不是纯 buffType0 + enchantment 引用快照 pathid"); return false; }

            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 1) { NoteStructuredSelfDestruct52Drift(card.Id, "运行时 trigger0 行数≠1"); return false; }
            var r = rows[0];
            if (r == null || r.Ab != 0 || r.Lg != 0 || r.Trigger != 0 || r.TriggerValue != 0 || r.Ca != w.Ca) { NoteStructuredSelfDestruct52Drift(card.Id, "运行时 trigger0 行[0] 与快照不符"); return false; }
            var set = card.AbilityTargetCriteriaAt(r.Ab, r.Lg);
            if (set == null) { NoteStructuredSelfDestruct52Drift(card.Id, "运行时缺 trigger0 logic[0] targetCriteria 36 格"); return false; }
            if (set.TargetsAffected != 10 || set.FriendlyUnits != 1 || set.EnemyUnits != 0 || set.IncludeMinions != 1 || set.IncludeHero != 0 || set.IncludeRemnants != 0
                || set.IncludeSelf != 0 || set.ExcludeNotSelf != 0 || set.IncludeSpells != 0 || set.IncludeWhispers != 0 || set.IncludeWeapons != 0 || set.IncludeHeroParts != 0
                || set.MaxTargets != 0 || set.TargetSelectMethod != 0 || set.KeywordFilter != 0 || set.TraitsFilter != 0 || set.ExcludeRace != 0 || set.ExcludeTrait != 0
                || set.ChosenArmy != 0 || set.ArmyFilter != 0 || set.SpellType != 0 || set.SelectFromChooseResolution != 0
                || (set.ExcludeEnchantmentIds != null && set.ExcludeEnchantmentIds.Length > 0)
                || set.FilterSpecificCardIds == null || set.FilterSpecificCardIds.Length != 1 || !string.Equals(set.FilterSpecificCardIds[0], "SAU1", StringComparison.Ordinal))
            { NoteStructuredSelfDestruct52Drift(card.Id, "运行时 trigger0 logic[0] 36 格与 truth 不一致"); return false; }

            plan = new StructuredSelfDestruct52Plan { Row = w, Truth = tc, Ability = ab, Logic = lg, RuntimeRows = rows, CardId = card.Id };
            return true;
        }

        /// <summary>运行期模板本体闸：token 在第二张表查得到 + 模板 truth 的 ability/logic canonical == 快照 + 显式闸/载荷复核 + 运行时模板行/伤害/36 格/条件一致。
        /// 模板卡种必须 = 20（Tactic；⛔ 别照抄 UM82 的 0）。</summary>
        static bool TryValidateStructuredSelfDestruct52Template(BattleContext ctx, StructuredSelfDestruct52Row w, out CardDef tmpl, out string why)
        {
            tmpl = null; why = null;
            if (ctx == null || w == null) { why = "ctx/row null"; return false; }
            var tc = CardAbilitiesTruth.Find(w.TemplateId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { why = "truth 模板缺失或 abilities 不唯一"; return false; }
            var ab = tc.abilities[0];
            if (ab == null || ab.trigger != 0 || ab.logic == null || ab.logic.Length != 1) { why = "truth 模板不是 trigger0 单 logic"; return false; }
            if (!string.Equals(GtCanonAbility(ab), w.TemplateAbilityCanon, StringComparison.Ordinal)) { why = "模板 ability canonical 漂移"; return false; }
            if (!string.Equals(GtCanonLogic(ab.logic[0]), w.TemplateLogicCanon, StringComparison.Ordinal)) { why = "模板 logic canonical 漂移"; return false; }

            // ---- 模板 ability 级：头默认 + acting/target/multiCount 缺省 + boardCriteria 是本族唯一的「敌方合法池 ≥ 1」闸 ----
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) { why = "模板 ability 头字段非默认"; return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) { why = "模板 ability 级 acting/target/multiCount criteria 非空"; return false; }
            var bc = ab.boardCriteria;
            if (bc == null) { why = "模板缺 boardCriteria"; return false; }
            if (!TruthCriteriaAbsent(bc)) { why = "boardCriteria 自带 36 格非零（本模板全缺省，只该有 countCriteria/triggerIf/referenceValue）"; return false; }
            if (bc.playerTurn != w.TemplateBoardPlayerTurn || bc.countOptions != w.TemplateBoardCountOptions || bc.triggerIf != w.TemplateBoardTriggerIf || bc.referenceValue != w.TemplateBoardReferenceValue)
            { why = "boardCriteria 头漂移 playerTurn=" + bc.playerTurn + " countOptions=" + bc.countOptions + " triggerIf=" + bc.triggerIf + " referenceValue=" + bc.referenceValue; return false; }
            var cc = bc.countCriteria;
            if (cc == null) { why = "boardCriteria.countCriteria 缺失（JsonUtility 未装载）"; return false; }
            if (!Sd52BoardCountCriteriaIsExactEnemyPool(cc)) { why = "boardCriteria.countCriteria 不是快照的 ta10 敌方{hero,minions,remnants} cond220/ex1 maxTargets1"; return false; }

            // ---- 模板 logic[0]：ca15 doDamageAndDestroySelf · 固定 3 Normal · 同一敌方池（maxTargets1 cond220/ex1） ----
            var lg = ab.logic[0];
            if (lg == null || lg.chosenAbility != w.TemplateCa) { why = "模板 logic[0].chosenAbility≠15"; return false; }
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) { why = "模板 ca15 pa/fm/chance/checkIfCasterInPlay 非本行默认"; return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { why = "模板 ca15 multiplier 非空（本行无重复轮）"; return false; }
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon)) { why = "模板 ca15 夹带 heal/handBuff/manaBuff/summon"; return false; }
            var d = lg.damage;
            if (d == null || d.minDamage != w.TemplateMinDamage || d.maxDamage != w.TemplateMaxDamage || d.damageType != w.TemplateDamageType || d.valueOptions != w.TemplateValueOptions)
            { why = "模板 ca15 damage 不是固定 {min3,max3,type0 Normal,opt0}"; return false; }
            if (!Sd52TemplateLogicCriteriaIsExactEnemyPool(lg.targetCriteria)) { why = "模板 ca15 targetCriteria 不是快照的 ta10 敌方{hero,minions,remnants} cond220/ex1 maxTargets1"; return false; }
            if (!Sd52BuffIsOnlyEnchantment(lg.buff, w.TemplatePathId)) { why = "模板 ca15 buff 不是纯 enchantment 自指形状"; return false; }

            // ---- 运行时模板（enchantment_templates.json → CardDef）----
            tmpl = ctx.FindEnchantmentTemplate(w.TemplateId);
            if (tmpl == null) { why = "ctx.FindEnchantmentTemplate 查不到 " + w.TemplateId; return false; }
            if (!string.Equals(tmpl.Id, w.TemplateId, StringComparison.Ordinal) || tmpl.CardType != w.TemplateCardType)
            { why = "运行时模板 id/cardType 漂移 id=" + (tmpl.Id ?? "null") + " cardType=" + tmpl.CardType; return false; }
            var rows = tmpl.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 1 || rows[0] == null || rows[0].Ab != 0 || rows[0].Lg != 0 || rows[0].Trigger != 0 || rows[0].TriggerValue != 0 || rows[0].Ca != w.TemplateCa)
            { why = "运行时模板 trigger0 行不是唯一 ab0/lg0/trigger0/ca15"; return false; }
            var row = rows[0];
            if (row.Ta != w.TemplateTa || row.Fm != 0 || row.Pa != 0) { why = "运行时模板行 ta/fm/pa 漂移 ta=" + row.Ta + " fm=" + row.Fm + " pa=" + row.Pa; return false; }
            var rd = tmpl.AbilityDamageAt(0, 0);
            if (rd == null || rd.Min != w.TemplateMinDamage || rd.Max != w.TemplateMaxDamage || rd.Type != w.TemplateDamageType || rd.ValueOptions != w.TemplateValueOptions)
            { why = "运行时模板 damage 载荷与快照不符"; return false; }
            var set = tmpl.AbilityTargetCriteriaAt(0, 0);
            if (set == null) { why = "运行时模板缺 targetCriteria 36 格"; return false; }
            if (set.TargetsAffected != 10 || set.EnemyUnits != 1 || set.FriendlyUnits != 0 || set.IncludeHero != 1 || set.IncludeMinions != 1 || set.IncludeRemnants != 1
                || set.IncludeSelf != 0 || set.ExcludeNotSelf != 0 || set.MaxTargets != w.TemplateMaxTargets || set.TargetSelectMethod != w.TemplateSelectMethod
                || set.KeywordFilter != 0 || set.TraitsFilter != 0 || set.ExcludeRace != 0 || set.ExcludeTrait != 0 || set.ChosenArmy != 0 || set.ArmyFilter != 0 || set.SpellType != 0
                || set.IncludeSpells != 0 || set.IncludeWhispers != 0 || set.IncludeWeapons != 0 || set.IncludeHeroParts != 0 || set.SelectFromChooseResolution != 0
                || set.ExcludeSimilarCards != 0 || set.ExcludeTargetted != 0 || set.ExcludeFriendlyHero != 0 || set.ExcludeEnemyHero != 0
                || (set.FilterSpecificCardIds != null && set.FilterSpecificCardIds.Length > 0) || (set.ExcludeEnchantmentIds != null && set.ExcludeEnchantmentIds.Length > 0))
            { why = "运行时模板 36 格与快照不符（ta/enemy/hero/minions/remnants/self/maxTargets/select/其余滤器）"; return false; }
            var cond = tmpl.AbilityTargetConditionAt(0, 0);
            if (cond == null || cond.Condition != w.TemplateCondition || cond.Exclude != (w.TemplateExclude != 0))
            { why = "运行时模板 conditionsFilter/excludeCondition 与快照不符"; return false; }
            return true;
        }

        /// <summary>战术正文分叉（由 StructuredAbility_GatedTrait.RunTacticBodyOpsWithGatedTraitR2Owner 在 T9 未命中之后询问）。
        /// 命中本表且形状/模板全过 ⇒ 逐只甲虫 [boardCriteria 预检 → B115 ca15 执行器(选目标/Hurt 3/自我摧毁)] 结构化跑完整张 SAU52 正文并返回 true（旧 ResolveOps 不再跑）。否则 false 原样下落（未触随机/状态）。</summary>
        internal static bool TryExecuteStructuredSelfDestruct52Tactic(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;   // 同 T9：突触复读归旧正文链（SAU52 非指定战术，正常 chosen=null）
            StructuredSelfDestruct52Plan plan;
            if (!TryGetStructuredSelfDestruct52Plan(card, out plan)) return false;
            CardDef tmpl; string why;
            if (!TryValidateStructuredSelfDestruct52Template(ctx, plan.Row, out tmpl, out why))
            {
                NoteStructuredSelfDestruct52Drift(card.Id, "template:" + why);
                return false;
            }
            var lg = plan.Logic; var outerRow = plan.RuntimeRows[0]; var w = plan.Row;
            string by = "结构化B13·" + plan.CardId + "·SelfDestruction";
            // 外层 ta 的唯一真值 = truth DTO lg.targetCriteria.targetsAffected（canon/显式闸已钉 10）；运行期 36 格 set.TargetsAffected 独立复核（TryGet 已核，这里再核一次）。
            // 🔴 首跑教训（会话480 run1：65 PASS/24 FAIL，本 owner 全未认领、旧路在跑）：普通卡的运行时行来自 `CardDatabase.MapTriggerAbilityIndices`
            //    （Data/CardDatabase.cs:5061-5090），它只写 Ab/Lg/Trigger/TriggerValue/Ca/Pa；`TriggerAbilityIndexSpec.Ta` 保持缺省 -1（CardDef.cs:9229 注释亦明说「卡表主路还没写这一格」）。
            //    ⛔ 绝不能用 `outerRow.Ta`（或 Fm/Mult）判普通卡外层形状。T9/UM82 同样只从 truth DTO 取外层 ta。只有附魔模板行 `MapEnchantmentTriggerAbilityIndices` 才写 Ta。
            int ta = lg.targetCriteria.targetsAffected;
            var outerSet = card.AbilityTargetCriteriaAt(outerRow.Ab, outerRow.Lg);
            if (ta != 10 || outerSet == null || outerSet.TargetsAffected != 10)
            {
                NoteStructuredSelfDestruct52Drift(card.Id, "outerTa truth=" + ta + " runtimeSet=" + (outerSet == null ? "null" : outerSet.TargetsAffected.ToString()));
                return false;
            }

            // ── 外层 ca260 目标（无随机）：己方在场非残骸 SAU1 部队（引擎既有 AllUnitsBothSides 顺序）──
            //    解算器只用 outerRow 的 (Ab,Lg) 下标去取 card 的已核 36 格与条件行，不读 outerRow.Ta。
            var outer = ResolveEnchantmentTargets(ctx, owner, null, null, ta, card, outerRow, "triggerEffectInCard");
            if (outer == null)
            {
                ctx.Log(by + "：ca260 外层目标解算判不了（ta10 friendly minions [SAU1]）⇒ 本 owner 不认领本次，交回旧路");
                return false;
            }

            // 模板自己的运行时行（由 MapEnchantmentTriggerAbilityIndices 装载：Ab0/Lg0/Trigger0/Ca15/Ta10；TryValidate 已逐字段核过）——只给模板解算用，⛔ 不拿普通卡 outerRow 顶替。
            var tmplRows = tmpl.TriggerAbilityRowsOf(0);
            if (tmplRows == null || tmplRows.Length != 1 || tmplRows[0] == null || tmplRows[0].Ta != ta)
            {
                NoteStructuredSelfDestruct52Drift(w.CardId, "runtime:template rows changed after validation");
                return false;   // 尚未触随机/状态/计数
            }
            var tmplRow = tmplRows[0];

            // 此刻起认定领：即使外层为空/全部被闸挡下也归本 owner（旧正文不跑）。
            _b480Sd52Executions++;
            int calls = 0, fires = 0, rejected = 0, done = 0;
            for (int i = 0; i < outer.Count; i++)
            {
                var t = outer[i];
                if (t == null) continue;
                calls++;   // 原版 ca260 对每个外层目标都调一次 CardScript.TriggerOtherCardAbility(T, raw, 0)；闸在模板内的 CanTriggerAbility

                // ① boardCriteria 预检（CardAbility.CanTriggerAbility → BoardAnalysis.MeetsCriteria → GetTargets(countCriteria,…,checkMaxTargets=1)）：
                //    boardCriteria.countCriteria 与模板 logic.targetCriteria 逐格相同，故复用 B115 同一解算器/同一运行期模板 36 格/条件/裁剪随机（这里传的是**模板自己的** tmplRow，Ta=10）。
                //    N>1 时这一次先消耗 1 个随机（结果丢弃）；N==1 不掷；N==0 返回空表 ⇒ 不过闸。
                var gatePool = ResolveEnchantmentTargets(ctx, owner, t, null, ta, tmpl, tmplRow, "boardCriteria(EqualOrHigher)");
                if (gatePool == null)
                {
                    // 形状/模板闸已钉死 ta10 + 全 36 格 + cond + selectMethod0 ⇒ 该解算器不会返回 null；万一将来改坏则停手并出声（不静默跳过/不跑旧路双发）。
                    NoteStructuredSelfDestruct52Drift(w.CardId, "runtime:boardCriteria resolver returned null at target " + i);
                    ctx.Log(by + "：模板 boardCriteria 计数解算意外判不了（甲虫 " + (t.Name ?? "?") + "）⇒ 停止后续目标、不回退旧路（⛔ 避免半路双发）");
                    break;
                }
                // triggerIf=2 EqualOrHigher：count(=裁剪后返回表长度，最大 1) >= referenceValue(1)
                if (gatePool.Count < w.TemplateBoardReferenceValue) { rejected++; continue; }

                // ② 过闸 ⇒ 模板以 T 为 thisCard/actingCard 立即跑 trigger0 的 ca15（临时 ActiveEnchantment，不挂载、不写目标附魔账、Effect=null 不触发载体正文让路闸）。
                //    B115 RunDoDamageRowOfEnchantment(destroySelf:true) 内部：再次 ResolveEnchantmentTargets（逻辑目标：N>1 再耗 1 个随机；maxTargets1）→ 固定 3 → Hurt(target, actingCard:T, kind:Spell) → DestroyUnitSelfCore(T)。
                int o, slot;
                if (!FindUnit(ctx, t, out o, out slot)) { o = owner; slot = -1; }
                fires++;
                var transient = new ActiveEnchantment
                {
                    Card = tmpl,
                    EnchantmentCardId = 0,
                    SpellType = tmpl.SpellType,
                    Effect = null,
                };
                done += RunEnchantmentLogicRows(ctx, transient, t, owner, slot, 0, "ThisCardPlayed", t, null);
            }
            _b480Sd52TemplateTriggers += calls;
            _b480Sd52TemplateFires += fires;
            _b480Sd52BoardGateRejects += rejected;

            ctx.Log(by + "：SAU52 整副正文按 truth 结构化结算 · trigger0 ca260 ⇒ 外层 ta10 己方在场非残骸 SAU1 minions（本次 " + outer.Count + " 个；逐目标调用模板 trigger0 "
                  + calls + " 次；boardCriteria「合法敌方池 ≥1」挡下 " + rejected + " 只，过闸交 B115 ca15 执行器 " + fires + " 次，B115 返回行命中合计 " + done + "）；模板 " + w.TemplateId + "「" + w.TemplateName + "」cardType20 · trigger0 ca15 doDamageAndDestroySelf{3,3,type0 Normal,opt0} → 随机 1 个未将死敌人（enemyUnits+hero+minions+remnants, cond220 ex1, maxTargets1）；"
                  + "每只：先固定 3 点伤（Hurt, actingCard=该甲虫）→ 再自我摧毁（DestroyUnitSelfCore）；不挂附魔、旧正文 ResolveOps 不跑");
            return true;
        }

        /// <summary>Editor 只读快照（DATA 对账）：白名单行的运行时卡/truth canon/模板 id/闸/载荷期望值。</summary>
        public static SelfDestruct52Snapshot[] StructuredSelfDestruct52SnapshotsForTest()
        {
            var arr = new SelfDestruct52Snapshot[_structuredSelfDestruct52Rows.Length];
            for (int i = 0; i < _structuredSelfDestruct52Rows.Length; i++)
            {
                var w = _structuredSelfDestruct52Rows[i];
                arr[i] = new SelfDestruct52Snapshot
                {
                    CardId = w.CardId, Name = w.Name, TemplateId = w.TemplateId, TemplateName = w.TemplateName,
                    AbilityCanon = w.AbilityCanon, LogicCanon = w.LogicCanon, TemplateAbilityCanon = w.TemplateAbilityCanon, TemplateLogicCanon = w.TemplateLogicCanon,
                    Cost = w.Cost, CardType = w.CardType, TriggerNumber = w.TriggerNumber, Ca = w.Ca, RowCount = 1, TemplatePathId = w.TemplatePathId,
                    TemplateCardType = w.TemplateCardType, TemplateCa = w.TemplateCa, TemplateTa = w.TemplateTa, TemplateMaxTargets = w.TemplateMaxTargets, TemplateSelectMethod = w.TemplateSelectMethod,
                    TemplateMinDamage = w.TemplateMinDamage, TemplateMaxDamage = w.TemplateMaxDamage, TemplateDamageType = w.TemplateDamageType, TemplateValueOptions = w.TemplateValueOptions,
                    TemplateCondition = w.TemplateCondition, TemplateExclude = w.TemplateExclude,
                    TemplateBoardTriggerIf = w.TemplateBoardTriggerIf, TemplateBoardReferenceValue = w.TemplateBoardReferenceValue,
                    TemplateBoardCountOptions = w.TemplateBoardCountOptions, TemplateBoardPlayerTurn = w.TemplateBoardPlayerTurn,
                };
            }
            return arr;
        }

        /// <summary>自检门：静态形状闸（只看运行时卡 + live truth + 自身 36 格；不触计数、不掷随机、不看模板运行期本体）。</summary>
        public static bool StructuredSelfDestruct52OwnsTacticForTest(CardDef card)
        {
            StructuredSelfDestruct52Plan p;
            return TryGetStructuredSelfDestruct52Plan(card, out p);
        }

        /// <summary>自检门：同时验证运行期模板本体（ctx.FindEnchantmentTemplate + 模板行/伤害/36 格/cond + truth boardCriteria）。不触计数、不掷随机。</summary>
        public static bool StructuredSelfDestruct52TemplateReadyForTest(BattleContext ctx, CardDef card)
        {
            if (ctx == null || card == null) return false;
            StructuredSelfDestruct52Plan p; CardDef tmpl; string why;
            return TryGetStructuredSelfDestruct52Plan(card, out p) && TryValidateStructuredSelfDestruct52Template(ctx, p.Row, out tmpl, out why);
        }

        public static string StructuredSelfDestruct52TemplateIdForTest(string cardId)
        {
            var w = FindStructuredSelfDestruct52Row(cardId);
            return w != null ? w.TemplateId : null;
        }

        /// <summary>自检门：直接调同一执行体（与生产 wrapper 同一函数；由调用方负责此时机）。</summary>
        public static bool StructuredSelfDestruct52TacticBodyProbeForTest(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            return TryExecuteStructuredSelfDestruct52Tactic(ctx, owner, card, chosen);
        }
    }
}
