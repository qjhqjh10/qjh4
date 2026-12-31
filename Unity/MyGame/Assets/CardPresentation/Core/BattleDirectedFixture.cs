// BattleDirectedFixture.cs — 🔶 仅测试（非原版/非产品路径）：Player 定向动态证据夹具（会话491）
//
// ── 为什么有它 ───────────────────────────────────────────────────────────────────────────────────────
//   会话485–486 落账的三批结构化 owner（GOF79 / Unstable81 18 行 / Pray655 23 行）只有 Editor L1 断言绿，
//   没有 Player 定向命中证据。自然局（-wfdrive 随机发牌）抽不到指定卡、也摆不出「有/无野兽」「真祈祷」等条件。
//   本文件只在 **自动驱动 `-wfdrive` + 环境变量 `WF_AUTODRIVE_TEST_FIXTURE` 设了已知名字** 时才做动作；
//   未设/空白 ⇒ `RunIfRequested` 第一条就 `yield break`：零注入、零日志、零状态变化、零随机消耗。
//   与 `BattleAutoDrive.InjectTestEnvCards`（WF_AUTODRIVE_TEST_ENV）同一纪律：测试夹具不是产品功能。
//
// ── 做法 ─────────────────────────────────────────────────────────────────────────────────────────────
//   在换牌完成、第一步之前，向**本机座位**的真实 BattleContext 注入真卡（CardDatabase 里的真 CardDef）：
//     · 手牌 + 能量（只为本夹具把 Energy/MaxEnergy 抬到 20，够付真卡费用）→ 走 `BattleDriver.SimulatePlay`
//       （与 `-wfdrive` 自然出牌同一条入口：LocalAct → RuleCore.PlayCard → 真实触发/结算泵）；
//     · 致死/祈祷动作走产品既有公开入口：Unstable 用既有自检伤害口 `RuleCore.HurtWithSourceForTest`
//       （同一 Hurt→CleanupDeaths→Pump 真链），Pray 用 `BattleDriver.SimulateUseAbility`（与真实点击同一条路）。
//   夹具**只读**引擎读数并打日志；不改规则、不伪造日志、不写 PersistentEffects、不改 RNG 表。
//
// ── 场景（WF_AUTODRIVE_TEST_FIXTURE）────────────────────────────────────────────────────────────────
//   GOF79_NEG        无友方野兽：真打出 GOF79 → 近战仍 3；owner exec+1 / declined+1 / applied+0。
//   GOF79_POS        先真打出 SW5 Hunting Wolf（真卡 keyword35 Beast）→ 再真打出 GOF79 → 近战 3→4；applied+1。
//   UNSTABLE66       真打出 GOF66 Rokkit Boy（3/5/5）→ 自检伤害口致死 → 观察随机自爆伤害/目标/计数。
//   UNSTABLE3        真打出 GOF3 Bomb Squig（2/2，abilities[0]=Backlash80 / [1]=Unstable81）→ 致死 →
//                    观察事件顺序（Backlash 先、不稳定后）与计数。
//   UNSTABLE3_CHAIN  真打出 3 张 GOF3 → 致死第 1 张 → 观察随机自爆是否命中并连锁打死另一张（随机，不保证命中）。
//   PRAY655_SOR15    真打出 SOR15 Celestian → `SimulateUseAbility` 真祈祷 → PE 挂载计数 + 旧 ops「Gain Shield」仍在。
//   PRAY655_SOR26    真打出 SOR26 Aestred-Thurga → 真祈祷 → PE 挂载 + 旧 ops（友方 +1 生命）+ 兄弟 t660 Shield 仍在。
//   PRAY655_SOR6     真打出 SOR6 Battle Sister Gunner → 真祈祷（需选敌方目标：试敌方督军槽）→ PE + 旧 ops 2 伤。
//   ── 会话495 追加：原子引擎 v1–v3（StructuredAbility_AtomEngine）定向动态证据；只读 `RuleCore.StructuredAtom*ForTest` 计数/快照。
//   ATOM_ASH45       真战术 ASH45 Banshee Mask（truth trigger0 [FixedDamage 3→Stun]，ta30 点定）→ 目标取敌方督军槽 → 3 伤 + 眩晕。
//   ATOM_AM42        真战术 AM42 Pinning Fire（同形 [FixedDamage 2→Stun]）→ 敌方督军槽 → 2 伤 + 眩晕。
//   ATOM_GSC28       真部队 GSC28 Hulking Aberrant（ambush 670 [AddStats 自身 近战+2 → Stun 敌方随机1 未眩晕者]，7/0/1/7）：
//                    真打出 ⇒ 只面朝下上场（不触发）；过一回合后真攻击敌方督军 ⇒ 翻开 → 原子两步骤 → 续攻。
//   ATOM_GSC9        真部队 GSC9 Acolyte Hybrid（ambush 单原子 AddStats：近战+2、远程+2；4/1/0/4）同上打法。
//   ATOM_GSC11       真部队 GSC11 Neophyte Heavy（ambush 单原子 FixedDamage 2 点随机敌方；1/5/0/4；v1 关键词路代表）同上打法。
//   ── 会话495续 追加：原子引擎 v4（lane tactic_body_buffothers，ca30 buffOthers 两行永久 addStats）定向动态证据。
//   ATOM_TL44        先真打出 SW5 Hunting Wolf（真卡 1 费 2/0/0/2 Beast）→ 真战术 TL44 Hardened Biology（费3，[ta30_chosen 护甲+2 → ta30_chosen 生命+1]）
//                    点定该狼的实际槽位 → Armour 0→2、Health 2/2→3/3，其它不变；buffed=2 steps=2。
//   ATOM_GOF98       先真打出 SW5 Hunting Wolf → 真战术 GOF98 Gnarled and Rugged（费1，[ta30_chosen 生命+2 → ta90_friendly_beast 近战+2]）点定该狼 →
//                    Health 2/2→4/4、Attack 2→4；buffed=2 steps=2（chosen 确为 keyword35 Beast 时才加攻）。
//   ATOM_AM74        先真打出 4 张 SW5 Hunting Wolf（占满左翼或按实际落位）→ 现场用 MobEvent300Rules.AdjacentUnits 选出带最多相邻友方部队的 chosen →
//                    真战术 AM74 Forged Killers（费3，[ta30_chosen 远程+2 → ta110_adjacent_friendly_minions 远程+2]）点定 chosen 槽 →
//                    chosen 与每个相邻友方非残骸部队 RangedAttack 0→2（chosen 只 +2 不双加），不相邻友军/双方督军不变；buffed=1+相邻数。
//   ── 会话495第三段 追加：原子引擎 v5（EC7 关键词路 ca30 buffOthers ta10 友方含自己 · BL73 战术 [FixedDamage→Stun ta90 仅敌方部队]）定向动态证据。
//   ATOM_BL73        真手牌 BL73 Malicious Volleys（2费 targeted，[2 点伤害 → 若为部队则眩晕]）：本机回合先结束回合让对手 AI 走完，
//                    过到下一自己回合扫描敌方场上存活非残骸部队，优先 Health≥3 且未晕/不免疫者中 Health 最大者作 enemySlot → 真 `SimulatePlay(idx, enemySlot)`；
//                    期望正向：该部队 hp−2 仍存活且 stun 0→1；applied+1 stunned+1；多等至多 3 个 AI 回合仍无部队才改打敌方督军（WARLORD_BRANCH：hp−2 不晕）。
//   ATOM_EC7         先真打出 2 张 SW5 Hunting Wolf 作多目标见证 → 真手牌 EC7 Tormentor Obsessionist（4费 3/4/0/5，狂喜3；真 `SimulatePlay(idx,0)` 上场）→
//                    对该 EC7 本单位调既有自检伤害口 `RuleCore.HurtWithSourceForTest(ctx, ec7, 2, "WF_TEST_FIXTURE_ATOM_EC7")`（若其当前血量>5 才改用刚好降到阈值的最小伤害）→
//                    真 Hurt 扣血 5→3 存活 → 狂喜越线 → FireTriggerOnBoard(ecstasy) → 原子 `原子引擎[AddStats]·EC7·ecstasy` → 己方在场非残骸部队含自己各 RangedAttack +2 恰一次（buffed=目标数）。
//   ── 会话496 追加：原子引擎 v7（lane tactic_body_buffonly_timed，纯增益战术限时/混合到期；只读快照 StructuredAtomBuffOnlyTimedSnapshotForTest /
//      谓词 StructuredAtomOwnsTimedBuffTacticForTest；真手牌注入真 CardDef → drv.SimulatePlay 自然出牌 → 真实 SimulateEndTurn/SimulateAiTurn 观察到期）。
//      ⚠️ v7 的 ta90 行（GOF101 两行 / TAU74 row1）按原版只点验 chosen 自身，不是群体光环：一次施放只影响被点定的那一个单位。
//   ATOM_DA50        真战术 DA50 Sacred Standard（3 费，targeted=0；[untilEndOfTurn ta10 己方督军+全部非残骸部队 melee+1 → 同池 untilEndOfTurn blast(350)+1]）：
//                    先真打出 SW5(Beast) / AM12(Infantry,静态 Blast 1) / ASH68(Vehicle,静态 Blast 3) → 真出 DA50 → 己方督军+三个部队 Attack 各 +1、blast KwValue 各 +1；敌方不变；
//                    SimulateEndTurn+Pump 后全部精确回基线（静态 blast 保留原层、无记录/无 TempBuff），计数 exec1 steps2 buffed8（4 目标×2 行）。
//   ATOM_TAU43      真战术 TAU43 For The Greater Good（2 费，targeted=1；[untilPlayerTurnStart ta30 chosen vanguard(980)+1 → untilPlayerTurnStart ta30 chosen armour+3]）：
//                    先真打出 AM13 Ogryn（真卡静态 Vanguard 1、Armour 0）点定它 → vanguard KwValue 1→2（新挂 t2 记录1条+关键词 TempBuff）、Armour 0→3（armour TempBuff）、Attack/Ranged 不变；
//                    自己回合结束+Pump 仍生效；过完对手回合回到自己下回合开始后精确回基线（Armour 0、vanguard 回静态 1、记录/TempBuff 清空），计数 exec1 steps2 buffed2。
//   ATOM_E01         真战术 e01e8e933ad574b44bce5473ae486667 Rites of Penance（2 费，targeted=1；[untilPlayerTurnStart ta30 chosen melee+3/ranged+3 → untilPlayerTurnStart ta30 chosen invulnerable(310)+1]）：
//                    先真打出 ASH68 Night Spinner（真卡 Vehicle）点定它 → Attack +3、RangedAttack +3、invulnerable KwValue 0→1（t2 记录1条+关键词 TempBuff），Armour/Health 不变；
//                    自己回合结束仍生效，过对手回合后自己下回合开始回基线（Attack/Ranged 回原值、invulnerable 摘除、记录/TempBuff 清空），计数 exec1 steps2 buffed2。
//   ATOM_GOF101     真战术 GOF101 Da Old Ways（2 费，targeted=1；混合：[untilEndOfTurn ta90 当前已有 stomp(1240) 的 chosen melee+2 → 永久 ta90 当前没有 stomp 的 chosen 得 stomp(1240)]）：
//                    两次真出牌：① 点定 GOF82 Beast Snagga Nob（静态 Stomp1）→ 只 row0：Attack +2 限时（TempBuff attack2，stomp 仍1、无新记录）；② 点定 TAU23 Breacher Shas'ui（无 stomp Infantry）→ 只 row1：Attack 不变、永久得 stomp KwValue 0→1（t0 记录1条、无 TempBuff）。
//                    EndTurn+Pump：GOF82 Attack 回基线、stomp 仍1；TAU23 Attack 仍基线、stomp/记录仍在；再过对手回合仍永久保留；两次施放合计 exec2 steps4 buffed2。
//   ATOM_TAU74       真战术 TAU74 Thundering Rampage（2 费，targeted=1；混合：[untilEndOfTurn ta30 chosen melee+3 → 永久 ta90 友方非残骸 Infantry chosen(kw5) 得 flank(460)]）：
//                    先真打出 ASH68(Vehicle) / TAU23(Infantry) / AM12(Infantry 旁观) → 两次真出牌：① 点定 ASH68(Vehicle) → 只 row0 +3 限时、row1 0/0、无 flank；② 点定 TAU23(Infantry) → row0 +3 限时 + row1 永久 flank KwValue 0→1（t0 记录1条、无 TempBuff）。
//                    EndTurn+Pump：ASH68/TAU23 Attack 都回基线；TAU23 的 flank/记录仍在、ASH68 仍无 flank、旁观步兵 AM12 从未被加 flank/攻击；再过对手回合 TAU23 的永久 flank 仍在；合计 exec2 steps4 buffed3。
//   ATOM_SAU44       真战术 SAU44 Disruption Blades（3 费，targeted=0；[untilEndOfTurn ta10 己方督军+全部非残骸部队 melee+1 → 同池 untilEndOfTurn 当前带 Destroyer/frenzied(680) 者再 melee+2]）：
//                    先真打出 SAU18 Skorpekh Destroyer（真卡静态 Destroyer）+ AM12 + SW5 + ASH68 → 真出 SAU44 → SAU18 Attack +3（TempBuff attack1+attack2 各一条），己方督军/AM12/SW5/ASH68 各 +1；
//                    EndTurn+Pump 全部精确回基线，计数 exec1 steps2 buffed6（N=5 个己方目标 row0 + D=1 个 Destroyer row1）。
//
//   ── 会话496 第二棒 追加：原子引擎 v6（lane tactic_body_buffonly，纯增益战术永久 AddStats/AddTrait 组合；只读快照 StructuredAtomBuffOnlySnapshotForTest /
//      谓词 StructuredAtomOwnsBuffOnlyTacticForTest；真手牌注入真 CardDef → drv.SimulatePlay 自然出牌；本批一次性永久增益，不结束回合、不推 AI）。
//      ⚠️ ATOM_GOF72 仅引擎层（engine_layer_only=1）：drv.SimulatePlay(idx, targetSlot) 直达 RuleCore.PlayCard 把 targetSlot 当 chosen，
//        绕过真实 UI 的 OnCardDeployed→TryBeginPlayTargetPick→ResolvePlayTargetByUnit ⇒ 只作引擎层回归，⛔ 不当 GOF72 真实选靶/UI 层证据。
//   ATOM_AM45        真战术 AM45 Thunderous Charge（费2，targeted=1；[ta30 chosen 近战+2/远程+2 → ta30 chosen permanent AddTrait 930 concussive（行内休眠 melee+2/ranged+2 ⛔不施加）]）：
//                    先真打出 ASH62 Dire Avenger（Infantry，静态 Waystone/Shuriken 2 无 concussive）作点定目标 + SW5 Hunting Wolf 旁观 →
//                    目标 Attack +2、RangedAttack +2（只 +2 非 +4，休眠 +2 不施加）、concussive KwValue 0→1（t0 一条记录、TempBuffs 0）；旁观/双方督军不变；buffed2。
//   ATOM_UM33        真战术 UM33 Pariah Vanguard（费1，targeted=1；[ta30 chosen 近战+2 → ta30 chosen permanent AddTrait 980 vanguard（行内休眠 melee+2 ⛔不施加）]）：
//                    先真打出 BL2 Black Legionary（Infantry，raw 3/3/0/2 无关键词）作点定目标 + SW5 旁观 → 目标 Attack 3→5、RangedAttack 不变、vanguard 0→1；buffed2。
//   ATOM_SOR40       真战术 SOR40 Inspiring Oratory（费2，targeted=1；[ta30 chosen permanent AddTrait 80 shield → ta30 chosen permanent AddTrait 980 vanguard]）：
//                    先真打出 AM12 Flamer Trooper（Infantry，静态 Blast 1）+ SW5 旁观 → 目标四属性全不变，shield 0→1、vanguard 0→1（各一条 t0 记录、TempBuffs 0）；buffed2。
//   ATOM_TAU73       真战术 TAU73 Hidden Hunters（费2，targeted=0；[ta10 友方非残骸 Infantry(kw5) 部队 melee+1 → 同池 permanent AddTrait 70 stealth]）：
//                    先真打出 3 名真实友方步兵 ASH62 / AM12 / BL2 + 友方非步兵旁观 ASH81 Bright Lance Vyper（Vehicle）/ SW5（Beast）→ 真出 TAU73 →
//                    三名步兵 Attack 各 +1、stealth 各 0→1（各一条 t0 记录、TempBuffs 0）；Vehicle/Beast/己方督军/敌方不在目标表；buffed=2×3=6。
//   ATOM_AM50        真战术 AM50 Thermal Weaponry（费3，targeted=1；[ta30 chosen permanent AddTrait 350 blast traitValue=3 → ta90 仅友方非残骸 Vehicle(kw10) chosen armour+1]）：
//                    先真打出 Vehicle 取证人 ASH81 + 旁观另一辆 Vehicle ASH61 Weapons Platform + 非 Vehicle 部队 ASH62 → 同回合真出两张 AM50：
//                    ① 点定 ASH81(Vehicle) → blast 0→3 + Armour 0→1（buffed2）；② 点定 ASH62(Infantry) → 只 blast 0→3、Armour 仍 0（buffed1，row1 0/0）；旁观 ASH61 始终不变；累计 buffed3。
//   ATOM_GOF72       真战术 GOF72 Dead Choppy（费3，targeted=1；engine_layer_only=1 仅引擎层；[ta90 友方 Vehicle(kw10) chosen permanent AddTrait 220 bloodthirst → ta90 友方非 Vehicle chosen melee+2（excludeRace=1）]）：
//                    先真打出 ASH81(Vehicle) + ASH62(Infantry) + SW5(Beast 旁观) → 同回合真出两张 GOF72（各点当前真实占用槽）：
//                    ① 点定 ASH81(Vehicle) → 只 bloodthirst 0→1、Attack 不变（buffed1）；② 点定 ASH62(non-Vehicle) → 只 Attack +2、无 bloodthirst（buffed1）；累计 exec2 steps4 buffed2 declined0。
//                    ⛔ 本场景经 drv.SimulatePlay 直达 RuleCore.PlayCard，只证明引擎层规则；GOF72 真实 UI 选靶链另案，不得引用本场景作 UI 证据。
//   ── 会话496 第三棒 追加：GOF72 真产品两段式 UI 链定向证据（环境变量 ATOM_GOF72_UI；GOF72 本体绝不经 drv.SimulatePlay 出牌）：
//      ATOM_GOF72_UI    真卡 ASH81(Vehicle)/ASH62(非Vehicle Infantry)/SW5(旁观) 经既有 V6PlayUnit 真手牌上场（仅前置用 SimulatePlay）→ 真 GOF72 注入并 drv.RefreshAll 建手牌视图 →
//                       A 拖到非合法落点(己方督军格4) drv.SimulateCardDroppedForTest → 产品 OnCardDeployed→TryBeginPlayTargetPick 进等点目标态（不扣费/仍在手/计数0）
//                         → drv.SimulatePlayTargetPickForTest(drv.MySeat, ASH81实际槽) 点定 → ASH81 仅得永久 bloodthirst 1 → _AFTER_PICK_VEHICLE；
//                       B 第二张直接 SimulateCardDroppedForTest(其视图下标, ASH62实际槽) → 松手即结算快捷路（不等待/LastPlayTargetForTest=ASH62）→ ASH62 仅 Attack+2 → _AFTER_DROP_DIRECT；
//                       C 第三张拖到督军格进等待 → SimulatePlayTargetPickForTest(drv.MySeat,4) 点己方督军被拒 ⇒ 取消、牌留手视图复位、能量/单位指纹/计数零增量 → _AFTER_CANCEL。
//                      最终 ATOM_GOF72_UI_RESULT 汇总两段式读数、计数增量、拾取池、日志短语布尔与三轮 atomEvents 原文。
//   ── 会话496续 第四棒 追加：trait930 别名统一后的真 Player 定向（运行时规范键 concussive 真能被攻击/反击消费致晕；只读观测，不结束前先读即得）：
//      ATOM_CONCUSSIVE_AM45   真手牌 ASH62 Dire Avenger + 旁观 SW5 → 真 AM45 点定 ASH62（v6 永久规范键：Attack2→4/Ranged4→6、concussive=1、无 legacy concussion、记录 t0、Temp0、exec1 steps2 buffed2，此阶段无眩晕）→
//                             真过一轮（EndTurn→对手 AI→下回合 BeginTurn）→ ASH62 存活未晕未耗尽 → 真 UI 攻击入口 SimulateOpenCommand→HasCommand(Melee优先)→SimulateCommand→SimulateResolve(敌方督军槽4) →
//                             期望敌方督军被真攻击打掉伤害且 Has("stun")/IsStunned/KwValue("stun")≥1；ASH62 仍规范 concussive=1/legacy0/记录在/Temp0；事件含 `打晕了（Concussion）`。注意 ASH62 自带 Shuriken2：AM45 后近战总伤期望 2+4=6（非2），以日志 hp before→after 为准。
//      ATOM_CONCUSSIVE_GSC69  真手牌 GSC69 Jackal Outrider（3 费 Vehicle atk2/rng4/hp4，Ambush）SimulatePlay 面朝下上场（另真出 SW5 当诱饵吸收 AI 攻击；AFTER_PLAY 仅 ambush，无临时三词，计数0）→ 真过一轮仍面朝下未死 → 真攻击（Melee 优先；翻面消耗 ambush + v8 原子 ca40 buffSelf）→
//                             期望同次攻击即带规范 flank=1/blast=2/concussive=1（无 legacy）、TraitEffects 恰3条 t1、TempBuffs 恰3条、计数 exec1 steps3 buffed3；敌方督军 hp−2（近战；若仅 Ranged 可用则回落并按实际）且被晕；随后真结束己方回合+Pump 到期 →
//                             GSC69 规范 flank/blast/concussive 全撤、legacy 从未存在、记录/TempBuffs 0、ambush 已消耗不回、计数不变。
//   ── 会话497 第五棒 追加：原子引擎 v10 lane `tactic_body_positive_stats`（参数化正向属性增益战术：真 CardDef 真手牌 → drv.SimulatePlay → 只读新 API + V6Snap/V7Temps/V7Recs；不跑 AI 的纯增益场景到 EndTurn 即止）：
//      ATOM_V10_GOF33      'Ard as Nails（可见 2 费 targeted0；ta10_friendly_hero_minions health+2 永久）：真出 ASH62+SW5 → 己方督军+全部友方非残骸部队 Health/MaxHealth 各 +2，攻/远/甲与敌方不变，Temp0 无 traitRecs；
//                          truth 的 summon.unitsToSummon=[Follower of Gork] 为休眠残键 ⛔不召唤（棋盘单位数/手牌无新增）；计数 exec1 steps1 buffed=目标数（督军+部队数）；RNG 不变；EndTurn 后 Health 增量永久保留。
//      ATOM_V10_GOF45      Get'em ladz!（可见 4 费 targeted0；ta10 同上 melee+2 untilEndOfTurn）：己方督军+全部友方部队 Attack 各 +2（其余属性不变）、每目标 1 条 TempBuff attack=2 stat myNext0；
//                          truth damage{2,4,type5,vo8}+furtherMultiplier=1 休眠不施放（无人掉血、RNG 不变）；敌方不变；计数 exec1 steps1 buffed=目标数；EndTurn+Pump 后 Attack 全回基线、Temp0。
//      ATOM_V10_XYLOCIL    Xylocil（隐藏真 CardDef id aa45079b714e3ff498549e533c5954a1，0 费 targeted1；ta30_chosen melee+2 永久）：真出 ASH62 点定 + SW5 旁观；仅 ASH62 Attack+2 永久（其余不变/Temp0/无 traitRecs），计数 exec1 steps1 buffed1，RNG 不变。
//      ATOM_V10_RAMSHACKLE Ramshackle（隐藏真 CardDef id 98d3c65702746b04baf7f5ead1a9e507，0 费 targeted1；ta30_chosen_friendly_minions_kw10_max1 health+4 永久）：真出 ASH68(Vehicle) + SW5(Beast) + ASH62(Infantry)，点定 ASH68 → 仅该 Vehicle Health/MaxHealth +4 永久；
//                          非载具/督军/敌方不动；休眠 damage{3,5,type5,vo8} 不施放（无人掉血、RNG 不变）；计数 exec1 steps1 buffed1。ta30 不筛不裁，真选 Vehicle 属自然点定。
//      ATOM_V10_GRISLY     Grisly Feast（隐藏真 CardDef id b3735ef3d1408d544b0947e31f898e20，2 费 targeted0；四行：督军 melee+1 PTS / Infantry 部队 melee+1 PTS / 督军 health+1 永久 / Infantry 部队 health+1 永久）：
//                          真出 ASH62(Infantry) + SW5(Beast) + ASH68(Vehicle) → 己方督军与 ASH62 Attack+1（TempBuff attack=1 stat myNext1）且 Health/MaxHealth+1 永久；SW5/ASH68/敌方全不变；
//                          计数 exec1 steps4 buffed4；EndTurn 后对手回合开始仍 Attack+1/TempBuff 在（PTS），过完真 AI 回合到己方下回合开始 Attack 回基线/Temp0、MaxHealth 永久增量保留；若 AI 打死见证打 `_NOT_HIT_*` 如实记录。
//   ── 会话498 第六棒 追加：原子引擎 v11 lane `tactic_body_fixed_damage`（定值普通伤害 ca10 Normal 固定值 1..4 行；真手牌 → drv.SimulatePlay；敌方见证用测试注入真 CardDef UnitState；只读 StructuredAtomOwnsFixedDamageBodyForTest / StructuredAtomFixedDamageBodySnapshotForTest）：
//      ATOM_V11_TL42   Darkened Skies（可见，真费2，targeted0）：敌督军+普通/残骸/带盾敌兵各按 ta10_enemy_hmr −1（盾吸收整下仍计 applied）；己方旁观不动；休眠 health+3 不施放；exec1 steps1 applied4，RNG不变。
//      ATOM_V11_SAU38  Extermination Protocol（可见，真费1，targeted1 点定带 Armor1 敌兵）：仅锚点 −1（2 经护甲减为1），RangedAttack 未 +2，相邻/督军/己方不动；exec1 steps1 applied1。
//      ATOM_V11_EB17   Particle Whip（隐藏真 id，真费6，targeted1 点定左翼中段 Armor2 敌兵）：锚点 8−2=6；外侧残骸→内侧各 −3；远兵/另一翼/督军/己方不动；无 melee+1、无召唤；exec1 steps2 applied3，RNG不变。
//      ATOM_V11_9238   Master of the Fleet（隐藏真 id，真费2，targeted1 点定左翼中段敌兵）：锚点1仅一次、外侧→内侧各1；远兵/另一翼/督军/己方不动；休眠 range−2 未施放；exec1 steps2 applied3，RNG不变。
//   ── 会话498 第七棒 追加：原子引擎 v12 lane `keyword_unit_positive_stats`（部队关键词路正向属性 AddStats 参数化；真手牌自然上场→真过一轮→真 Player 攻击入口触发；只读 StructuredAtomOwnsKeywordUnitPositiveStatsForTest / StructuredAtomKeywordUnitPositiveStatsSnapshotForTest）：
//      ATOM_V12_AM14   Autocannon Squad（可见，真费3，tr301 Regiment ctx50 ca40 buffSelf）：真手牌 SW5诱饵+AM14+ASH68远射；过一轮后 ASH68 真选 Ranged 攻击敌方督军 → AM14 Ranged 4→5 永久，其它不动/Temp0；EndTurn后仍5；exec1 steps1 buffed1。
//      ATOM_V12_AM37   Rogal Dorn Tank（可见，真费9，tr301 ctx40 ca30 buffOthers ta10 friendly含督军/部队/自己，EOT）：真手牌 ASH68×2+AM37；过一轮后两 ASH68 依次真 Ranged 攻击 → 己方督军+AM37+两 ASH68 共4目标 Ranged +1→再+1（AM37 9→10→11），各1→2条 ranged TempBuff(EOT Src=atomv12:AM37#…)，敌方不buff；exec2 steps2 buffed8；EndTurn 全回基线 Temp0。
//      ATOM_V12_GSC32 Abominant（可见，真费7，tr670 Ambush ctx40 ca40 buffSelf，pa10休眠）：真手牌 SW5诱饵+GSC32面朝下上场 → 同一己方回合仅测试预备清掉新上场耗尽（类比 RaiseEnergy，非自然可达）→ 真 DeclareAttack 主动攻击揭示 → Armour 1→2 永久、攻/远/血上限不变/Temp0；EndTurn后仍2；exec1 steps1 buffed1。原版语义：对手回合被攻击而揭示只露脸不触发（本场景不再过 AI 回合；S498g 两跑 trace 已是该负向行为真 Player 证据）。
//   ── 会话499 第八棒 追加：原子引擎 v13 lane `body_single_addtrait`（普通正文「单步 AddTrait（TbApplyTrait）」参数化：战术正文 trigger0 Flickerjump/Path of the Warrior/SAU47/GOF64 + 部队 Rally trigger0 关键词 TAU12/TL27；只读 StructuredAtomOwnsBodySingleAddTraitForTest / StructuredAtomBodySingleAddTraitSnapshotForTest）：
//      ATOM_V13_FLICKERJUMP  Flickerjump（隐藏，0费 targeted1）真手牌 → 点定友方 TAU12(静态 stealth) → shuriken1(EOT)+flying(EOT,新键390,层1)+flank1(永久 tb0)；EOT 只撤两层、flank 留；exec1 steps3 buffed3，RNG不变。
//      ATOM_V13_PATHWARRIOR  Path of the Warrior（隐藏，2费 targeted0）真手牌 → 己方督军+ASH62(静态2→3)+TAU4 各 shuriken+1 EOT；残骸/敌不动；exec1 steps1 buffed3；EndTurn 全回基线 ASH62 回2。
//      ATOM_V13_SAU47       Curse of the Phaeron（可见，4费 targeted0）真手牌 → 敌方两翼4只存活非残骸部队 vulnerable+2 永久；督军/残骸/友方/属性不动（ca3 休眠 melee+2 不施放）；exec1 steps1 buffed4；EndTurn 仍2。
//      ATOM_V13_GOF64       Pyromaniaks（可见，3费 targeted0）真手牌 → 己方督军+TAU8(静态2→5)+注入真TL27(静态5→8) 各 blast+3 EOT；残骸/敌不动；exec1 steps1 buffed3；EndTurn 全回基线。
//      ATOM_V13_TAU12       Darkstrider（可见，3费 单位 targeted0）真手牌 SimulatePlay(idx,6) 落两预置 Drone(TAU4/TAU8) 之间触发真 Rally → 相邻两 Drone 各 stealth 0→1（timing0 记录、无 TempBuff）；exec1 steps1 buffed2；己方回合末仍在 → 真过 AI 回合到自己下回合开始被原版 OnTurnStart 整摘 Stealth、静态 traits 保留。
//      ATOM_V13_TL27        Exocrine（可见，8费 单位 targeted1）真手牌 RefreshAll→SimulateCardDroppedForTest→AwaitingPlayTarget→SimulatePlayTargetPickForTest(敌方座位,chosen槽 AM12) 真两段式 → 真 Rally：chosen +2、其相邻敌方 ASH62/SW5 各 +2（vulnerable 永久 timing0）；远兵/督军/友方/载体不动；exec1 steps2 buffed3；EndTurn 仍2。
//      （详细线格式/期望读数见文件末 v13 区段头注与 _RESULT；隐藏卡注入同 v10，不代表正常获取途径。）
//   ── 会话499 第九棒 追加：原子引擎 v14 lane `keyword_unit_ec_actions`（W3-EC 第一刀；真手牌自然部署 + 真发射链；只读 StructuredAtomOwnsKeywordUnitEcActionsForTest / StructuredAtomKeywordUnitEcActionsSnapshotForTest / StructuredAtomEcHealCallsForTest / StructuredAtomEcHealActualForTest）
//      ATOM_V14_EC18  EC18 Glittering Myriad Infractor（可见，真费2，tr710 Stimulation）：真手牌部署→夹具仅直设 Health=2/3 预备受伤→真手牌零费战术 ASH56 Inspiring Legacy 点选己方 EC18 真 PlayTacticCore→Atom：+1攻+1远永久、自疗+1回满3/3、MaxHealth仍3；exec1 steps2 buffed1 healCalls+1 healedActual+1；RNG不变；EndTurn仍3/3/3。
//      ATOM_V14_EC24  EC24 Slaanesh's Spawn（可见，真费3，tr720 Cruelty）：真手牌部署→夹具仅清 Exhausted+CannotAttackThisTurn（类比GSC32；保留SummonSickness，只打敌方部队）→真 Melee 攻击测试注入的真敌方 TAU13（攻0/血5）→真 HurtCore/FireTriggerOnSide(cruelty)→Atom：Attack3→4仅+1、flank=1永久无TempBuff、休眠melee+1不施加、目标掉3血存活；exec1 steps2 buffed2；EndTurn仍Attack4/flank1。
//   ── 会话500 第十棒 追加：原子引擎 v15 lane `heal_fixed`（普通卡 ca20 doHeal 固定值 ta30 点定 → 唯一口 RuleCore.HealUnit；只读 StructuredAtomOwnsHealFixedForTest / StructuredAtomHealFixedSnapshotForTest / StructuredAtomHealFixedCallsForTest / StructuredAtomHealFixedActualForTest）
//      ATOM_V15_GOF18  可见 Goff 部队 GOF18 Painboy Sniklaw（5 费 6/3/6/0 Infantry 静态 rally/talent targeted=1）：真手牌前置 V6PlayUnit ASH62(目标)+SW5(旁观) → 夹具预备仅直设 ASH62 当前 Health=1/4 → GOF18 注入真手牌 RefreshAll → 真两段式 SimulateCardDroppedForTest(空槽) 进等目标态 → SimulatePlayTargetPickForTest(me, ASH62槽) 真点定友方触发 Rally → Atom v15 HealUnit：扣5费落场、ASH62 1/4→4/4 实得3（Max/攻/远/甲不变）、休眠 summon=Sawbonez 不召唤、无 Temp/属性残留、旁观/双督军/敌盘不动；delta exec1 steps1 buffed0 applied0 stunned0 declined0 drift0 · healFixedCalls+1 healedActual+3 · EC 两计数 delta0；RNG不变；EvtKind.Heal 恰1条 Amt3 + Tally+3；atomEvents 恰2条 `[Heal]·GOF18·rally…`。
//      ATOM_V15_QUAIL  隐藏 EmperorsChildren 战术 Quail `6e6d14006d8e9514b83a6c99e572081c`（真 CardDef 注入手牌；0 费 CombatElixir ctx50 targeted=1）：同前置真出 ASH62+SW5 → 夹具预备 ASH62 Health=1/4 → AddToHand 取 engineHandIdx → 直接 `drv.SimulatePlay(engineHandIdx, ASH62实际槽)`（与 v13 隐藏点定战术 Flickerjump 同路；⛔非UI两段式，Player 实测旧两段式会走松手快捷路误治督军）→ 真 PlayCard(chosen) → 战术正文 → Atom v15 HealUnit：0费能量不变、手牌−1进弃牌、不占槽、ASH62 1/4→3/4 实得2（Max/攻/远/甲不变）、旁观/双督军/敌盘不动；directSimulatePlay=1 twoStagePick=0。
//      （详细读数见文件末 v15 区段头注与 `_RESULT`；受伤为夹具直设 Health 预备、隐藏卡注入不代表正常获取；GOF18 走产品真实两段式 OnCardDeployed→TryBeginPlayTargetPick→ResolvePlayTargetByUnit 链，Quail 走 drv.SimulatePlay 引擎层点定；若入口/读数不通夹具以 `_NOT_HIT_*` 如实中止。）
//   ── 会话500 第十一棒 追加：原子引擎 v16 lane `keyword_unit_ec_multi_ability`（EC21 多 ability 按 requested keyword 选支；真手牌真发射链定向 L2；只读 StructuredAtomOwnsEcMultiAbilityForTest / StructuredAtomEcMultiAbilitySnapshotForTest / StructuredAtomEcMultiHealCallsForTest / StructuredAtomEcMultiHealActualForTest）：
//      ATOM_V16_EC21_ECSTASY  可见常规部队 EC21 Malgarash the Adamant（真费5 · 攻3/远5/甲1/血5 · 印 ecstasy=2 stimulation）：真手牌部署→夹具仅清 Exhausted+CannotAttackThisTurn（同 v14 EC24；保留 SummonSickness，只打敌方部队）→真近战打测试注入的真 AM17 Commissar（攻4/血4/甲0/无关键词）→AM17 掉3血存活并真反击4，经 EC21 护甲1实伤3令 Health5→2越线（未将死）→真 HurtCore→CheckEcstasyCrossing→Atom v16 HealUnit2→Health2→4。期望 exec1 steps1 buffed0 declined0；EcMultiHealCalls+1/Actual+2；旧 v14/v15 计数+0；RNG围原子不变；Atom日志 Heal.step0实际治疗2+summary healHits1；EvtKind.Heal恰1条Amt2；双方督军不动。
//      ATOM_V16_EC21_STIM     独立新局同真卡 EC21 真手牌部署→真手牌零费战术 ASH56 Inspiring Legacy 经 drv.SimulatePlay(idx,EC21实际槽) 真 PlayTacticCore→Stimulation710→Atom v16 ScbAddStats 只给载体永久 Ranged+1：RangedAttack5→6，Attack3/Armour1/Health5/Max5不变；exec1 steps1 buffed1 declined0；EcMultiHealCalls/Actual不增、旧v14/v15计数+0；RNG不变无Heal事件；Atom日志 AddStats.step0(trigger710/ranged+1/休眠heal{2,2}不治疗/RangedAttack5→6)+summary ability[1] buffHits1 healHits0；EndTurn段先采集afterPlay再做仅存活预备（Health抬到Max+8，类比v14 EC24）→Ranged6永久保留/计数冻结。
//      （详细读数见文件末 v16 区段头注与 `_RESULT`；新卡部署当回合出手/EndTurn存活为明示夹具预备，非自然可达；AM17为真 CardDatabase 测试注入见证；失败 `_NOT_HIT_*` 如实中止；仅定向L2证据不是批验收。）
//   ── 会话500 第十二棒 追加：原子引擎 v17 lane `keyword_unit_summon_fixed`（owner `atom_summon_fixed`；固定单模板 ca70→B115→DeployFree；真手牌真发射链定向 L2；只读 StructuredAtomOwnsSummonFixedForTest / StructuredAtomSummonFixedSnapshotForTest / StructuredAtomSummonFixedRunsForTest / StructuredAtomSummonFixedSummonedForTest）
//      ATOM_V17_SAU28  可见 Sautekh 常规部队 Ghost Ark（真费7，5/5/9/0，ab0 Artifice560→ca70→[SAU5 Necron Warrior 2/2/2/0]；ab1 Talent 归旧 TalentGrant）：真手牌部署20→13不触发 → 真零费战术 ASH56 Inspiring Legacy 点选施法者实际槽 → Artifice560→v17 在施法者相邻格召新实例 SAU5(owner我方)；exec1 steps1 runs1 summoned1 declined0 drift0，RNG不变，日志恰2条；旁观真SW5为测试注入见证、双方督军不变；ASH56给chosen caster的shuriken是旧卡效果非v17。
//      ATOM_V17_SAU34  可见 Sautekh 常规部队 Monolith（真费10，8/10/10/3，**ab1** Artifice560→[SAU5]；ab0 Talent 归旧 TalentGrant）：流程同 SAU28，能量20→10，新 SAU5 相邻格 owner我方 2/2/2/0；exec1 steps1 runs1 summoned1 其它0，旧计数delta0，RNG不变，日志2条；不推进回合故旧Talent不执行。
//      ATOM_V17_GOF61  可见 Goff 常规部队 Rukkatrukk Squigbuggy（真费6，3/5/5/1，Strike；ab0 Strike580→[GOF3 Bomb Squig 2/0/2/0]；ab1 Unstable 归旧 Unstable81）：真手牌部署20→14不召唤 → 夹具预备仅清 Exhausted+CannotAttackThisTurn（保留SummonSickness，同v14EC24/v16EC21）→ 真Player V12DoAttack Melee 打注入真敌 TL6 Biovore(攻1/血4)→ 目标4→1仍存活反击1、GOF61 5→4仍存活 → 新GOF3相邻格 owner我方2/0/2/0；exec1 steps1 runs1 summoned1 其它0，旧Unstable81执行计数delta0，RNG相对记录（预期不变），日志2条。
//      ATOM_V17_UM17   可见 Ultramarines 常规部队 Primaris Impulsor（真费5，3/3/6/0，Codex；唯一 ability Codex145→[UM6 Primaris Intercessor 2/2/3/0]）：夹具能量设5/20 → 真手牌部署真扣5费使5→0、真CheckCodex→v17 相邻格召新实例UM6；部署与Codex触发在同一次SimulatePlay内不可分，_AFTER_DEPLOY为返回后状态、_BEFORE_TRIGGER为预打快照；exec1 steps1 runs1 summoned1 其它0，旧Codex145计数delta0，RNG不变，日志2条。
//      （详细行格式/期望 fields 见文件末 v17 区段头注与 `_RESULT`；新卡部署当回合出手为明示夹具预备、非自然可达；敌方TL6/旁观SW5为真 CardDatabase 测试注入见证，不走敌方出牌/部署事件；失败 `_NOT_HIT_*` 如实中止/记录；仅定向L2证据，不是批验收/核销。）
// ── 红线 ───────────────────────────────────────────────────────────────────────────────────────────
//   ⛔ 不把本夹具的绿当成验收：它只证明「真 Player 真入口走到该 owner 并产生对应读数」这一条定向证据。
//   ⛔ 不改任何 owner/truth/台账；未设环境变量时本文件对产品/默认自然局零影响。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;   // BattleDriver 在这个命名空间（同 BattleAutoDrive.cs 的 using）
using RuleEngine;
using UnityEngine;

public static class BattleDirectedFixture
{
    const string Tag = "[AutoDrive][TEST-FIXTURE]";

    static void L(string s) { Debug.Log(Tag + " " + s); }
    static void E(string s) { Debug.LogError(Tag + " " + s); }

    /// <summary>未设 `WF_AUTODRIVE_TEST_FIXTURE` ⇒ 立刻返回（零日志零动作）。设了未知名字 ⇒ 报错并什么都不做。</summary>
    public static IEnumerator RunIfRequested(BattleDriver drv)
    {
        string raw = null;
        try { raw = Environment.GetEnvironmentVariable("WF_AUTODRIVE_TEST_FIXTURE"); } catch { raw = null; }
        if (string.IsNullOrWhiteSpace(raw)) yield break;
        string fx = raw.Trim().ToUpperInvariant();
        var ctx = drv != null ? drv.Ctx : null;
        if (drv == null || ctx == null) { E("no driver/ctx fx=" + fx + " (TEST-ONLY)"); yield break; }
        L("BEGIN fixture=" + fx + " mySeat=" + drv.MyIndex + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " (TEST-ONLY WF_AUTODRIVE_TEST_FIXTURE; not product path)");
        switch (fx)
        {
            case "GOF79_NEG": yield return RunGof79(drv, false); break;
            case "GOF79_POS": yield return RunGof79(drv, true); break;
            case "UNSTABLE66": yield return RunUnstable66(drv); break;
            case "UNSTABLE3": yield return RunUnstable3(drv, 1, false); break;
            case "UNSTABLE3_CHAIN": yield return RunUnstable3(drv, 3, true); break;
            case "PRAY655_SOR15": yield return RunPray(drv, "SOR15", -1); break;
            case "PRAY655_SOR26": yield return RunPray(drv, "SOR26", -1); break;
            case "PRAY655_SOR6": yield return RunPray(drv, "SOR6", BoardSpec.WarlordSlot); break;
            // 会话495 · 原子引擎 v1–v3 定向动态证据（见文件头；只读计数/状态，不改规则）
            case "ATOM_ASH45": yield return RunAtomTactic(drv, "ASH45"); break;
            case "ATOM_AM42": yield return RunAtomTactic(drv, "AM42"); break;
            case "ATOM_GSC28": yield return RunAtomAmbushUnit(drv, "GSC28"); break;
            case "ATOM_GSC9": yield return RunAtomAmbushUnit(drv, "GSC9"); break;
            case "ATOM_GSC11": yield return RunAtomAmbushUnit(drv, "GSC11"); break;
            // 会话495续 · 原子引擎 v4（战术 [AddStats buffOthers ×2]，真手牌自然出牌；只读计数/状态，不改规则）
            case "ATOM_TL44": yield return RunAtomFriendlyBuffTactic(drv, "TL44"); break;
            case "ATOM_GOF98": yield return RunAtomFriendlyBuffTactic(drv, "GOF98"); break;
            case "ATOM_AM74": yield return RunAtomAm74(drv); break;
            // 会话495第三段 · 原子引擎 v5（EC7 关键词路 ca30 buffOthers ta10 友方含自己；BL73 战术 [FixedDamage→Stun ta90 仅敌方部队]）
            case "ATOM_BL73": yield return RunAtomBl73(drv); break;
            case "ATOM_EC7": yield return RunAtomEc7(drv); break;
            // 会话496 · 原子引擎 v7（lane tactic_body_buffonly_timed：限时/混合到期纯增益战术；真手牌自然出牌 + 真实回合推进；只读观测）
            case "ATOM_DA50": yield return RunAtomV7Da50(drv); break;
            case "ATOM_TAU43": yield return RunAtomV7Tau43(drv); break;
            case "ATOM_E01": yield return RunAtomV7E01(drv); break;
            case "ATOM_GOF101": yield return RunAtomV7Gof101(drv); break;
            case "ATOM_TAU74": yield return RunAtomV7Tau74(drv); break;
            case "ATOM_SAU44": yield return RunAtomV7Sau44(drv); break;
            // 会话496 · 第二棒 · 原子引擎 v6（lane tactic_body_buffonly：纯增益战术永久 AddStats/AddTrait；真手牌自然出牌 + 只读观测；GOF72 仅引擎层 engine_layer_only=1）
            case "ATOM_AM45": yield return RunAtomV6Am45(drv); break;
            case "ATOM_UM33": yield return RunAtomV6Um33(drv); break;
            case "ATOM_SOR40": yield return RunAtomV6Sor40(drv); break;
            case "ATOM_TAU73": yield return RunAtomV6Tau73(drv); break;
            case "ATOM_AM50": yield return RunAtomV6Am50(drv); break;
            case "ATOM_GOF72": yield return RunAtomV6Gof72(drv); break;
            // 会话496 · 第三棒 · GOF72 真产品两段式 UI 链（ATOM_GOF72_UI）：OnCardDeployed→TryBeginPlayTargetPick→ResolvePlayTargetByUnit，⛔ GOF72 本体不走 SimulatePlay
            case "ATOM_GOF72_UI": yield return RunAtomGof72Ui(drv); break;
            // 会话496续 · 第四棒 · trait930 别名统一后真 Player：AM45 永久规范 concussive→真攻击致晕；GSC69 ambush 临时规范三词→同次攻击致晕→EndTurn 精确到期
            case "ATOM_CONCUSSIVE_AM45": yield return RunAtomConcussiveAm45(drv); break;
            case "ATOM_CONCUSSIVE_GSC69": yield return RunAtomConcussiveGsc69(drv); break;
            // 会话497 · 第五棒 · 原子引擎 v10 lane tactic_body_positive_stats（参数化正向属性增益战术；真手牌自然出牌，只读新 API）
            case "ATOM_V10_GOF33": yield return RunAtomV10Gof33(drv); break;
            case "ATOM_V10_GOF45": yield return RunAtomV10Gof45(drv); break;
            case "ATOM_V10_XYLOCIL": yield return RunAtomV10Xylocil(drv); break;
            case "ATOM_V10_RAMSHACKLE": yield return RunAtomV10Ramshackle(drv); break;
            case "ATOM_V10_GRISLY": yield return RunAtomV10Grisly(drv); break;
            // 会话498 · 第六棒 · 原子引擎 v11 lane tactic_body_fixed_damage（定值普通伤害参数化：真手牌自然出牌；敌方见证为测试注入真 CardDef UnitState）
            case "ATOM_V11_TL42": yield return RunAtomV11Tl42(drv); break;
            case "ATOM_V11_SAU38": yield return RunAtomV11Sau38(drv); break;
            case "ATOM_V11_EB17": yield return RunAtomV11Eb17(drv); break;
            case "ATOM_V11_9238": yield return RunAtomV11MasterOfFleet(drv); break;
            // 会话498 · 第七棒 · 原子引擎 v12 lane keyword_unit_positive_stats（部队关键词路正向属性 AddStats；真手牌自然上场→真过一轮→真 Player 攻击入口触发）
            case "ATOM_V12_AM14": yield return RunAtomV12Am14(drv); break;
            case "ATOM_V12_AM37": yield return RunAtomV12Am37(drv); break;
            case "ATOM_V12_GSC32": yield return RunAtomV12Gsc32(drv); break;
            // 会话499 · 第八棒 · 原子引擎 v13 lane `body_single_addtrait`（战术正文 trigger0 + 部队 Rally trigger0 单步 AddTrait；真手牌自然出牌/真部署触发真 Rally；TL27 真两段式选靶）
            case "ATOM_V13_FLICKERJUMP": yield return RunAtomV13Flickerjump(drv); break;
            case "ATOM_V13_PATHWARRIOR": yield return RunAtomV13PathWarrior(drv); break;
            case "ATOM_V13_SAU47": yield return RunAtomV13Sau47(drv); break;
            case "ATOM_V13_GOF64": yield return RunAtomV13Gof64(drv); break;
            case "ATOM_V13_TAU12": yield return RunAtomV13Tau12(drv); break;
            case "ATOM_V13_TL27": yield return RunAtomV13Tl27(drv); break;
            // 会话499 · 第九棒 · 原子引擎 v14 lane keyword_unit_ec_actions（EC18 Stimulation710 / EC24 Cruelty720；真手牌真发射链定向 L2）
            case "ATOM_V14_EC18": yield return RunAtomV14Ec18(drv); break;
            case "ATOM_V14_EC24": yield return RunAtomV14Ec24(drv); break;
            // 会话500 · 第十棒 · 原子引擎 v15 lane heal_fixed（GOF18 部队 Rally 固定治3 / 隐藏 Quail 战术正文固定治2；真手牌真两段式点定受伤友方 → 唯一口 HealUnit；只读新 API）
            case "ATOM_V15_GOF18": yield return RunAtomV15Gof18(drv); break;
            case "ATOM_V15_QUAIL": yield return RunAtomV15Quail(drv); break;
            // 会话500 · 第十一棒 · 原子引擎 v16 lane keyword_unit_ec_multi_ability（EC21 多 ability 按 keyword 选支：真 Hurt＋真反击 715 Ecstasy 自疗2 / 真战术 ASH56 710 Stimulation 永久远程+1；真手牌真发射链定向 L2）
            case "ATOM_V16_EC21_ECSTASY": yield return RunAtomV16Ec21Ecstasy(drv); break;
            case "ATOM_V16_EC21_STIM": yield return RunAtomV16Ec21Stimulation(drv); break;
            // 会话500 · 第十二棒 · 原子引擎 v17 lane keyword_unit_summon_fixed（GOF61 Strike580 / SAU28+SAU34 Artifice560 / UM17 Codex145；真手牌真部署+真触发链定向 L2）
            case "ATOM_V17_SAU28": yield return RunAtomV17SummonArtifice(drv, "ATOM_V17_SAU28", "SAU28", "SAU5", "artifice", 560); break;
            case "ATOM_V17_SAU34": yield return RunAtomV17SummonArtifice(drv, "ATOM_V17_SAU34", "SAU34", "SAU5", "artifice", 560); break;
            case "ATOM_V17_GOF61": yield return RunAtomV17Gof61(drv); break;
            case "ATOM_V17_UM17": yield return RunAtomV17Um17(drv); break;
            default: E("unknown fixture=\"" + raw + "\" ⇒ 什么都不做 (TEST-ONLY)"); yield break;
        }
        L("END fixture=" + fx + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " winner=" + ctx.Winner);
    }

    // ── 公共小工具（只读/注入）──────────────────────────────────────────────────────────────────────
    static CardDef FindCard(string id)
    {
        var pool = CardDatabase.Load();
        return pool != null ? CardDatabase.FindById(pool, id) : null;
    }

    static UnitState FindOnBoard(BattleContext ctx, int seat, string id)
    {
        if (ctx == null || ctx.Players == null || seat < 0 || seat > 1) return null;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[seat].Board[s];
            if (u != null && u.Card != null && u.Card.Id == id) return u;
        }
        return null;
    }

    static int SlotOf(BattleContext ctx, int seat, UnitState u)
    {
        if (ctx == null || u == null) return -1;
        for (int s = 0; s < BoardSpec.Size; s++) if (ReferenceEquals(ctx.Players[seat].Board[s], u)) return s;
        return -1;
    }

    static string BoardSnap(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var u = ctx.Players[p].Board[s];
                if (u == null) continue;
                sb.Append(" [p").Append(p).Append("s").Append(s).Append(' ')
                  .Append(u.Card != null ? u.Card.Id : "?").Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
                  .Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack)
                  .Append(" fast=").Append(u.Has("fast") ? 1 : 0).Append(" shield=").Append(u.HasShield ? 1 : 0)
                  .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(']');
            }
        return sb.ToString();
    }

    static string EventsSince(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i] ?? "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            if (s.Length > 260) s = s.Substring(0, 260) + "…";
            sb.Append(" <E").Append(i).Append('>').Append(s);
        }
        return sb.ToString();
    }

    static string Gof79Counters()
    {
        return "exec=" + RuleCore.StructuredGof79ExecutionsForTest + " applied=" + RuleCore.StructuredGof79AppliedForTest
             + " declined=" + RuleCore.StructuredGof79DeclinedForTest + " drift=" + RuleCore.StructuredGof79DriftRejectsForTest;
    }

    static string UnstableCounters()
    {
        return "exec=" + RuleCore.StructuredUnstable81ExecutionsForTest + " declined=" + RuleCore.StructuredUnstable81DeclinedForTest
             + " emptyPool=" + RuleCore.StructuredUnstable81EmptyPoolForTest + " pickRolls=" + RuleCore.StructuredUnstable81TargetPickRollsForTest
             + " dmgRolls=" + RuleCore.StructuredUnstable81DamageRollsForTest + " dmgEvents=" + RuleCore.StructuredUnstable81DamageEventsForTest
             + " totalDealt=" + RuleCore.StructuredUnstable81TotalDealtForTest + " drift=" + RuleCore.StructuredUnstable81DriftRejectsForTest;
    }

    static string UnstableLast()
    {
        return "pool=" + RuleCore.StructuredUnstable81LastPoolSizeForTest + " pickIdx=" + RuleCore.StructuredUnstable81LastPickedIndexForTest
             + " tgtSeat=" + RuleCore.StructuredUnstable81LastTargetSeatForTest + " tgtSlot=" + RuleCore.StructuredUnstable81LastTargetSlotForTest
             + " tgtName=" + (RuleCore.StructuredUnstable81LastTargetNameForTest ?? "null")
             + " rolled=" + RuleCore.StructuredUnstable81LastDamageRolledForTest + " dealt=" + RuleCore.StructuredUnstable81LastDealtForTest
             + " hpBefore=" + RuleCore.StructuredUnstable81LastTargetHealthBeforeForTest + " hpAfter=" + RuleCore.StructuredUnstable81LastTargetHealthAfterForTest;
    }

    static string PrayCounters()
    {
        return "exec=" + RuleCore.StructuredPray655ExecutionsForTest + " attachments=" + RuleCore.StructuredPray655AttachmentsForTest
             + " already=" + RuleCore.StructuredPray655AlreadyPresentForTest + " declined=" + RuleCore.StructuredPray655DeclinedForTest
             + " drift=" + RuleCore.StructuredPray655DriftRejectsForTest;
    }

    /// <summary>把「刚交回本机的这一拍」收尾到与生产一致（只调既有测试窄口 + 等真实时间，不改规则）。
    /// 生产里 AI 交回合是成对的：`DriveAiTurn` / `AiEndTurnSoon` = `EndTurnAndAdvance(1 - _me); ResetClock(); RefreshAll();`
    /// （BattleDriver.cs:19149-19151 / :35110-35112）。`ResetClock` → `ShowYourTurnHeadsUp` → `HoldForTurnHeadsUp`
    /// 在 1.5 s 后回调 `RuleCore.ResolvePendingTurnDraw`，才跑 `BeginTurnTail`（抽牌 / turn_start / `RefreshForNewTurn` 解疲劳）。
    /// `SimulateAiTurn`（:33909-33919）没有 `ResetClock` 这一拍 ⇒ 本地人类回合的 `PendingTurnDraw` 会一直挂着，
    /// 新上场单位到下一个自己的回合仍 `Exhausted`（会话495 实测）。这里用同一个 ResetClock 的公开测试窄口补排期，
    /// 并等 &gt; 1.5 s 让真 Player 的 Update 把排期回调弹出来；不改引擎/不碰 Exhausted 判据。</summary>
    static IEnumerator SettleLocalTurnStart(BattleDriver drv)
    {
        var ctx = drv.Ctx;
        if (ctx == null || ctx.IsOver || ctx.Active != drv.MyIndex) yield break;
        if (ctx.PendingTurnDraw)
        {
            L("settleTurnStart: turn=" + ctx.Turn + " active=" + ctx.Active + " pending=True → drv.SimulateResetClockForTest()（补生产 AI 交回合的 ResetClock 配对）");
            drv.SimulateResetClockForTest();
            // > BattleDriver.TurnHeadsUpHold（1.5 s）：让 Update 推 _clock 到期执行 ResolvePendingTurnDraw；再多留一点余量。
            yield return new WaitForSeconds(1.8f);
            L("settleTurnStart: after wait turn=" + ctx.Turn + " active=" + ctx.Active + " pending=" + ctx.PendingTurnDraw);
        }
        RuleCore.PumpActionQueues(ctx);
    }

    /// <summary>等到本机回合（对手先手时用 AutoDrive 同一条 SimulateAiTurn 让对手走完这一拍）。</summary>
    static IEnumerator EnsureMyTurn(BattleDriver drv)
    {
        var ctx = drv.Ctx;
        if (ctx == null) yield break;
        // 开局 `RuleCore.BeginTurn` 可能比 AutoDrive 的夹具入口晚一拍（会话495 实测：BEGIN turn=0 active=1）。
        // 先等开局回合真正开始，免得在 turn=0 就抢先 SimulateAiTurn 造成 turn 0→2 的双重开局竞态。
        for (float tOpen = 0f; tOpen < 5f && !ctx.IsOver && ctx.Turn < 1; tOpen += Time.unscaledDeltaTime) yield return null;
        L("ensureMyTurn: opening settled turn=" + ctx.Turn + " active=" + ctx.Active + " pending=" + ctx.PendingTurnDraw);
        int guard = 0;
        while (!ctx.IsOver && ctx.Active != drv.MyIndex && guard++ < 6)
        {
            L("ensureMyTurn: active=" + ctx.Active + " != my=" + drv.MyIndex + " → drv.SimulateAiTurn() 让对手走完 (pass " + guard + ")");
            drv.SimulateAiTurn();
            yield return SettleLocalTurnStart(drv);   // 交回本机 ⇒ 补 ResetClock 配对并等 1.5 s 延迟 tail 真跑完
            yield return new WaitForSeconds(0.6f);
        }
        if (!ctx.IsOver && ctx.Active == drv.MyIndex) yield return SettleLocalTurnStart(drv);   // 自然 AI 驱动已交回本机时同样收尾
        // 回合初抽牌/回合开始队列在原版是「抬头 1.5 s 之后」才补的延迟相位；等它走完再动手，
        // 免得夹具在转场中途做「本回合第一个动作」（会话491 首版 GOF79_NEG 即撞上：同一张卡在 POS 走结构化、在 NEG 没走）。
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.8f);
        RuleCore.PumpActionQueues(ctx);
        L("ensureMyTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + drv.MyIndex + " over=" + ctx.IsOver + " pending=" + ctx.PendingTurnDraw + " settled energy=" + ctx.Players[drv.MyIndex].Energy + "/" + ctx.Players[drv.MyIndex].MaxEnergy);
    }

    static void RaiseEnergy(BattleContext ctx, int seat)
    {
        var ps = ctx.Players[seat];
        int e0 = ps.Energy, m0 = ps.MaxEnergy;
        ps.Energy = 20; ps.MaxEnergy = 20;
        L("energy seat=" + seat + " " + e0 + "/" + m0 + " → " + ps.Energy + "/" + ps.MaxEnergy + " (fixture only)");
    }

    static CardInstance AddToHand(BattleContext ctx, int seat, CardDef def)
    {
        var inst = ctx.NewInstance(def);
        ctx.Players[seat].Hand.Add(inst);
        return inst;
    }

    static int HandIndexOf(BattleContext ctx, int seat, CardInstance inst)
    {
        return ctx.Players[seat].Hand.IndexOf(inst);
    }

    // ── GOF79 ───────────────────────────────────────────────────────────────────────────────────────
    static IEnumerator RunGof79(BattleDriver drv, bool withBeast)
    {
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx.IsOver) { E("GOF79: battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c79 = FindCard("GOF79");
        if (c79 == null) { E("GOF79: CardDatabase 找不到 GOF79"); yield break; }
        L("GOF79 def: id=" + c79.Id + " name=" + c79.Name + " cost=" + c79.Cost + " isUnit=" + c79.IsUnit + " keywordId=" + c79.KeywordId);

        if (withBeast)
        {
            var cWolf = FindCard("SW5");
            if (cWolf == null) { E("GOF79_POS: CardDatabase 找不到 SW5"); yield break; }
            string why; bool? isBeast = cWolf.IsKeyword(35, out why);
            L("GOF79_POS beast def: id=" + cWolf.Id + " name=" + cWolf.Name + " cost=" + cWolf.Cost + " keywordId=" + cWolf.KeywordId + " IsKeyword(35)=" + (isBeast.HasValue ? isBeast.Value.ToString() : "unknown") + " why=" + (why ?? ""));
            var instW = AddToHand(ctx, me, cWolf);
            int evW = ctx.Events.Count;
            int idxW = HandIndexOf(ctx, me, instW);
            string g0W = Gof79Counters();
            int codeW = drv.SimulatePlay(idxW, 0);
            yield return new WaitForSeconds(1.0f);
            var wolf = FindOnBoard(ctx, me, "SW5");
            int wolfSlot = SlotOf(ctx, me, wolf);
            bool wolfBeast = false; string why2;
            if (wolf != null) { bool? k = wolf.Card.IsKeyword(35, out why2); wolfBeast = k.HasValue && k.Value; }
            L("GOF79_POS after Beast play: handIdx=" + idxW + " code=" + codeW + " onBoard=" + (wolf != null) + " slot=" + wolfSlot + " alive=" + (wolf != null && wolf.IsAlive) + " cardKeywordId=" + (wolf != null ? wolf.Card.KeywordId : -999) + " IsKeyword(35)=" + wolfBeast + " atk=" + (wolf != null ? wolf.Attack : -999) + " hp=" + (wolf != null ? wolf.Health : -999));
            L("GOF79_POS board after Beast:" + BoardSnap(ctx));
            L("GOF79_POS events after Beast:" + EventsSince(ctx, evW));
            L("GOF79_POS counters after Beast: " + Gof79Counters() + " (before=" + g0W + ")");
            if (wolf == null || wolfSlot < 0) { E("GOF79_POS: Beast 没落在我方场上 ⇒ 不做后续，如实失败"); yield break; }
        }
        else
        {
            int beastOnMine = 0;
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var t = ctx.Players[me].Board[s];
                if (t == null || s == BoardSpec.WarlordSlot) continue;
                string w; bool? k = t.Card.IsKeyword(35, out w);
                if (k.HasValue && k.Value) beastOnMine++;
            }
            L("GOF79_NEG precondition: friendlyBeastsOnBoard=" + beastOnMine + " (expect 0)");
        }

        var inst = AddToHand(ctx, me, c79);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string before = Gof79Counters();
        string snap0 = BoardSnap(ctx);
        L("GOF79 play: fixture=" + (withBeast ? "GOF79_POS" : "GOF79_NEG") + " handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + ctx.Players[me].Energy + " countersBefore[" + before + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        var u79 = FindOnBoard(ctx, me, "GOF79");
        int slot79 = SlotOf(ctx, me, u79);
        L("GOF79_RESULT fixture=" + (withBeast ? "GOF79_POS" : "GOF79_NEG") + " playCode=" + code + " landedSlot=" + slot79
            + " onBoard=" + (u79 != null) + " attack=" + (u79 != null ? u79.Attack : -999) + " rangedAttack=" + (u79 != null ? u79.RangedAttack : -999)
            + " health=" + (u79 != null ? u79.Health : -999) + "/" + (u79 != null ? u79.MaxHealth : -999)
            + " countersBefore[" + before + "] countersAfter[" + Gof79Counters() + "]");
        L("GOF79 boardBefore:" + snap0);
        L("GOF79 boardAfter:" + BoardSnap(ctx));
        // 只读诊断（不执行、不计数）：同一条运行时所有权谓词在触发**之后**再问一次，用来区分「闸此刻判不了」与「触发时载体/时机不同」。
        bool ownsNow = u79 != null && RuleCore.StructuredGof79OwnsForTest(u79.Card);
        bool handlesNow = u79 != null && RuleCore.StructuredGof79HandlesKeywordForTest(ctx, u79, "rally", null);
        L("GOF79 diagReadOnly: ownsForTest=" + ownsNow + " handlesKeywordForTestNow=" + handlesNow + " unitHasRally=" + (u79 != null && u79.Has("rally")) + " counters[" + Gof79Counters() + "]");
        L("GOF79 events:" + EventsSince(ctx, ev0));
    }

    // ── Unstable81 ─────────────────────────────────────────────────────────────────────────────────
    static IEnumerator RunUnstable66(BattleDriver drv)
    {
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx.IsOver) { E("UNSTABLE66: battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard("GOF66");
        if (c == null) { E("UNSTABLE66: CardDatabase 找不到 GOF66"); yield break; }
        L("UNSTABLE66 def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " keywordId=" + c.KeywordId + " traitsKnown=" + c.CardTraitsKnown);
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        int code = drv.SimulatePlay(idx, 0);
        yield return new WaitForSeconds(1.2f);
        var u = FindOnBoard(ctx, me, "GOF66");
        int slot = SlotOf(ctx, me, u);
        L("UNSTABLE66 after play: code=" + code + " slot=" + slot + " onBoard=" + (u != null) + " hp=" + (u != null ? u.Health : -999) + "/" + (u != null ? u.MaxHealth : -999) + " atk=" + (u != null ? u.Attack : -999) + " hasUnstable=" + (u != null && u.Has("unstable")));
        if (u == null || slot < 0) { E("UNSTABLE66: GOF66 没上场 ⇒ 如实失败"); L("UNSTABLE66 events:" + EventsSince(ctx, ev0)); yield break; }
        RuleCore.PumpActionQueues(ctx);
        string c0 = UnstableCounters();
        L("UNSTABLE66 before kill: counters[" + c0 + "]");
        L("UNSTABLE66 boardBeforeKill:" + BoardSnap(ctx));
        int ev1 = ctx.Events.Count;
        int hurt = RuleCore.HurtWithSourceForTest(ctx, u, 99, "WF_TEST_FIXTURE_UNSTABLE81");
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        bool still = FindOnBoard(ctx, me, "GOF66") != null;
        L("UNSTABLE66_RESULT kill=HurtWithSourceForTest(99) hurtReturned=" + hurt + " victimStillOnBoard=" + still + " victimAlive=" + u.IsAlive + " victimHp=" + u.Health
            + " countersBefore[" + c0 + "] countersAfter[" + UnstableCounters() + "] last[" + UnstableLast() + "]");
        L("UNSTABLE66 boardAfterKill:" + BoardSnap(ctx));
        L("UNSTABLE66 eventsAfterKill:" + EventsSince(ctx, ev1));
    }

    static IEnumerator RunUnstable3(BattleDriver drv, int copies, bool chainMode)
    {
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx.IsOver) { E("UNSTABLE3: battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard("GOF3");
        if (c == null) { E("UNSTABLE3: CardDatabase 找不到 GOF3"); yield break; }
        L("UNSTABLE3 def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " keywordId=" + c.KeywordId + " mode=" + (chainMode ? "CHAIN" : "SINGLE") + " copies=" + copies);
        var played = new List<UnitState>();
        for (int k = 0; k < copies; k++)
        {
            var inst = AddToHand(ctx, me, c);
            int idx = HandIndexOf(ctx, me, inst);
            int code = drv.SimulatePlay(idx, 0);
            yield return new WaitForSeconds(0.9f);
            L("UNSTABLE3 play#" + (k + 1) + ": code=" + code + " board:" + BoardSnap(ctx));
        }
        RuleCore.PumpActionQueues(ctx);
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var t = ctx.Players[me].Board[s];
            if (t != null && t.Card != null && t.Card.Id == "GOF3") played.Add(t);
        }
        if (played.Count == 0) { E("UNSTABLE3: 没有 GOF3 上场 ⇒ 如实失败"); yield break; }
        var victim = played[0];
        string c0 = UnstableCounters();
        int ev1 = ctx.Events.Count;
        L("UNSTABLE3 before kill: victim=played[0] slot=" + SlotOf(ctx, me, victim) + " hp=" + victim.Health + " counters[" + c0 + "]");
        L("UNSTABLE3 boardBeforeKill:" + BoardSnap(ctx));
        int hurt = RuleCore.HurtWithSourceForTest(ctx, victim, 99, "WF_TEST_FIXTURE_UNSTABLE3");
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        int alive3 = 0; for (int i = 0; i < played.Count; i++) if (played[i].IsAlive && SlotOf(ctx, me, played[i]) >= 0) alive3++;
        L("UNSTABLE3_RESULT mode=" + (chainMode ? "CHAIN" : "SINGLE") + " kill=HurtWithSourceForTest(99) hurtReturned=" + hurt + " copiesPlayed=" + played.Count + " stillOnBoardAlive=" + alive3
            + " countersBefore[" + c0 + "] countersAfter[" + UnstableCounters() + "] last[" + UnstableLast() + "]");
        L("UNSTABLE3 boardAfterKill:" + BoardSnap(ctx));
        L("UNSTABLE3 eventsAfterKill:" + EventsSince(ctx, ev1));
    }

    // ── Pray655 ────────────────────────────────────────────────────────────────────────────────────
    static string PraySnap(UnitState u)
    {
        if (u == null) return "unit=null";
        var pe = Enchantments.FindPray(u);
        return "id=" + u.Card.Id + " hp=" + u.Health + "/" + u.MaxHealth + " atk=" + u.Attack + " shield=" + (u.HasShield ? 1 : 0)
             + " pe=" + (pe != null ? "attached" : "none") + " activeEnchantments=" + (u.Instance != null && u.Instance.ActiveEnchantments != null ? u.Instance.ActiveEnchantments.Count : -1)
             + " activeEffects=" + (u.Instance != null && u.Instance.ActiveEffects != null ? u.Instance.ActiveEffects.Count : -1);
    }

    static IEnumerator RunPray(BattleDriver drv, string cardId, int targetSlot)
    {
        string fx = "PRAY655_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " hasActive=" + c.HasActiveAbility + " enchantTrait=" + c.EnchantTrait + " keywordId=" + c.KeywordId);
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int code = drv.SimulatePlay(idx, 0);
        yield return new WaitForSeconds(1.2f);
        var u = FindOnBoard(ctx, me, cardId);
        int slot = SlotOf(ctx, me, u);
        RuleCore.PumpActionQueues(ctx);
        L(fx + " after play: code=" + code + " slot=" + slot + " onBoard=" + (u != null) + " counters[" + PrayCounters() + "]");
        if (u == null || slot < 0) { E(fx + ": " + cardId + " 没上场 ⇒ 如实失败"); L(fx + " board:" + BoardSnap(ctx)); yield break; }
        L(fx + " beforePray: self[" + PraySnap(u) + "] board:" + BoardSnap(ctx));
        // 新上场的单位本回合已耗尽（会话491 实测：SOR15 刚落地 CanUseActiveAbility=6 ErrExhausted；Vanguard 不给主动能力充能）
        // ⇒ 像真人一样过一回合：结束我方回合 → 对手 AI 走完这一拍 → 回到我方下一回合再祈祷。
        L(fx + " waitNextOwnTurn: drv.SimulateEndTurn()");
        drv.SimulateEndTurn();
        yield return new WaitForSeconds(0.8f);
        L(fx + " afterEndTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver);
        if (!ctx.IsOver && ctx.Active != me)
        {
            drv.SimulateAiTurn();
        }
        // 生产 DriveAiTurn 交回本机必成对调 ResetClock（→ 1.5 s 后 ResolvePendingTurnDraw）；SimulateAiTurn 没这一拍。
        // 这里补同一拍并等 ≥1.8 s，让本机新回合的 BeginTurnTail 真跑到（RefreshForNewTurn 解疲劳 + 抽牌 + turn_start）。
        // 若等待期间自然 Update 的 DriveAiTurn 已把回合交回本机并排好补跑，下面这个口同样幂等：pending 已清则直接跳过。
        if (!ctx.IsOver && ctx.Active == me) yield return SettleLocalTurnStart(drv);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        u = ctx.Players[me].Board[slot];
        L(fx + " nextOwnTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " overWinner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " unitStillOnSlot=" + (u != null) + " self[" + PraySnap(u) + "] board:" + BoardSnap(ctx));
        if (ctx.IsOver || u == null || !u.IsAlive) { E(fx + ": 过一回合后单位不在场或对局已结束 ⇒ 如实失败（不做祈祷）"); yield break; }
        int canCode = RuleCore.CanUseActiveAbility(ctx, me, slot, targetSlot);
        string c0 = PrayCounters();
        int ev1 = ctx.Events.Count;
        L(fx + " pray: CanUseActiveAbility(slot=" + slot + ", targetSlot=" + targetSlot + ")=" + canCode + " countersBefore[" + c0 + "]");
        // 与 `-wfhuman` 的 NextUiAction 同一条 UI 入口：点选单位（开选择器）→ 看有没有 Ability 项 → 点它 → 若要目标再点目标。
        // ⚠️ 不用 `SimulateUseAbility` 包装：它内部要求 `u.HasAbility`（旧正文 Ability）或 ④ 档纯主动能力；
        //    带替代行动关键词（`AlternativeActionKeyword` = pray）的卡两者都不满足 ⇒ 包装会直接回 14 ErrNoAbility（会话491 实测），
        //    但选择器里 `Ability` 项是亮的（RuleCore.CanUseActiveAbility=0）。这里逐拍调用同一组 Simulate* 口并记录每一步读数。
        string altKw = u != null ? RuleCore.AlternativeActionKeyword(u) : null;
        bool opened = drv.SimulateOpenCommand(slot);
        bool hasAbilityCmd = drv.HasCommand(AttackKind.Ability);
        L(fx + " praySelector: opened=" + opened + " hasAbilityCmd=" + hasAbilityCmd + " altKeyword=" + (altKw ?? "null") + " unitHasAbility=" + (u != null && u.HasAbility));
        int rcode = -1;
        if (opened && hasAbilityCmd)
        {
            drv.SimulateCommand(AttackKind.Ability);
            if (targetSlot >= 0) rcode = drv.SimulateResolve(targetSlot);
            else rcode = 0;   // 无目标：CommitCommand 内已 Resolve；以计数器/状态为准
        }
        else { drv.SimulateDeselect(); }
        yield return new WaitForSeconds(1.5f);
        var uAfter = ctx.Players[me].Board[slot];
        var pe = uAfter != null ? Enchantments.FindPray(uAfter) : null;
        L(fx + "_RESULT simCode=" + rcode + " canCode=" + canCode + " slotStill=" + (uAfter != null) + " peId=" + (pe != null && pe.Card != null ? pe.Card.Id : "none")
            + " counteredAfter[" + PrayCounters() + "] countersBefore[" + c0 + "]");
        L(fx + " afterPray: self[" + PraySnap(uAfter) + "]");
        L(fx + " boardAfterPray:" + BoardSnap(ctx));
        L(fx + " eventsAfterPray:" + EventsSince(ctx, ev1));
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话495 · 原子引擎 v1–v3 定向动态证据（RuleEngine/Core/StructuredAbility_AtomEngine.cs）
    //  · 只读：RuleCore.StructuredAtom*ForTest 计数/快照、UnitState 公开状态、ctx.Events 原文。
    //  · 不直接调 StructuredAtomTryExecute*ForTest 冒充真打；全部走 BattleDriver 的真实产品入口
    //    （SimulatePlay → LocalAct → RuleCore.PlayCard；攻击 = SimulateOpenCommand/SimulateCommand/SimulateResolve，
    //     与 BattleAutoDrive 的 UI 代打同一组口 → DeclareAttack）。
    //  · 伏击（ambush → trigger 670）真实触发条件（RuleCore.DeclareAttackCore / ApplyDamageCore / FlipAmbushOnAttacked）：
    //    面朝下上场的伏击单位在【卡主自己回合】出手（DeclareAttack 先翻开 → FireTriggerAt(ambush) → 续攻再打）
    //    或在自己回合真挨伤害才触发；打出时 PlayCardCore 只发 Rally，不发 Ambush ⇒ AFTER_PLAY 计数应为 0。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static string AtomCounters()
    {
        // 名字逐个取自 AtomEngine `_atomKit` 的公开 ForTest 属性（executions/applied/stunned/buffed/steps/declined + drift）
        return "executions=" + RuleCore.StructuredAtomExecutionsForTest + " applied=" + RuleCore.StructuredAtomAppliedForTest
             + " stunned=" + RuleCore.StructuredAtomStunnedForTest + " buffed=" + RuleCore.StructuredAtomBuffedForTest
             + " steps=" + RuleCore.StructuredAtomStepsForTest + " declined=" + RuleCore.StructuredAtomDeclinedForTest
             + " drift=" + RuleCore.StructuredAtomDriftRejectsForTest;
    }

    static string AtomSnap(UnitState u)
    {
        if (u == null) return "unit=null";
        return "id=" + (u.Card != null ? u.Card.Id : "?") + " name=" + (u.Name ?? "?") + " hp=" + u.Health + "/" + u.MaxHealth
             + " atk=" + u.Attack + " rng=" + u.RangedAttack + " armour=" + u.Armor + " alive=" + (u.IsAlive ? 1 : 0)
             + " stun=" + (u.Has("stun") ? 1 : 0) + " isStunned=" + (u.IsStunned ? 1 : 0)
             + " faceDown=" + (u.FaceDown ? 1 : 0) + " hasAmbush=" + (u.Has("ambush") ? 1 : 0)
             + " exhausted=" + (u.Exhausted ? 1 : 0) + " unstunnable=" + (RuleCore.StunBlockedByTraits(u) ? 1 : 0);
    }

    static string AtomBoardSnap(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var u = ctx.Players[p].Board[s];
                if (u == null) continue;
                sb.Append(" [p").Append(p).Append("s").Append(s).Append(' ').Append(AtomSnap(u)).Append(']');
            }
        return sb.ToString();
    }

    static string AtomEnemyList(BattleContext ctx, int seat)
    {
        var sb = new StringBuilder();
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[seat].Board[s];
            if (u == null) continue;
            sb.Append(" [p").Append(seat).Append("s").Append(s).Append(' ').Append(AtomSnap(u)).Append(']');
        }
        if (sb.Length == 0) sb.Append(" (none)");
        return sb.ToString();
    }

    /// <summary>只读快照：同一套 StructuredAtomSnapshotForTest（编译计划，不执行、不计数）。</summary>
    static string AtomPlanSnap(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0]);
        return "ownsTacticBody=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c) + " ownsKeyword(ambush)=" + RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush")
             + " keywordForCard=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null") + " snapshot=[" + plan + "]";
    }

    /// <summary>只挑原子引擎自己的事件原文（不截断），便于 grep 数值/计数；其余事件仍由 EventsSince 给出。</summary>
    static string AtomEngineEvents(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.IndexOf("原子引擎", StringComparison.Ordinal) < 0 && s.IndexOf("B492ATOM", StringComparison.Ordinal) < 0) continue;
            s = s.Replace("\r", " ").Replace("\n", " ");
            sb.Append(" <E").Append(i).Append('>').Append(s);
        }
        return sb.Length == 0 ? " (no 原子引擎/B492ATOM event since E" + from + ")" : sb.ToString();
    }

    // ── 原子引擎 v2：战术正文组合 [FixedDamage → Stun]（ASH45 / AM42）─────────────────────────────────
    // truth（B493）：ASH45 = Banshee Mask，费3，trigger0 ThisCardPlayed，logic[0] ca10 FixedDamage 3 点 ta30 点定 + logic[1] ca130 Stun 同 ta30；
    //                AM42  = Pinning Fire，费2，同形 FixedDamage 2 点。targeted=1，由玩家点定一个「enemy」。
    // Player 真入口：SimulatePlay(idx, slot) → LocalAct → RuleCore.PlayCard（战术分流 PlayTactic(ctx,_me,idx,ChosenTargetSlot(null,slot))）
    //   → PlayTacticCore（side=enemy 时 chosen = ctx.Players[1-p].Board[slot]）→ 正文延迟体 → RunTacticBodyOpsWithDamageHealOwner
    //   → TryExecuteStructuredAtomTactic。真实开局敌方督军在 Board[WarlordSlot]=4（ash45/am42 的 Editor POS 分别用敌方随从槽0/敌方督军槽4）。
    // 期望（B493 POS，无护甲无减伤的敌方督军）：playCode=0；督军 HP −3（ASH45）/ −2（AM42）且存活；Has("stun")=1 且 IsStunned=1；
    //   计数 executions=1 steps=2 applied=1 stunned=1 buffed=0 declined=0 drift=0；
    //   事件顺序：原子引擎[FixedDamage]·<id>·step0 → 原子引擎[Stun]·<id>·step1 → 原子引擎[FixedDamage+Stun]·<id>·tactic（damageHits=1 stunned=1）。
    static IEnumerator RunAtomTactic(BattleDriver drv, string cardId)
    {
        string fx = "ATOM_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomPlanSnap(c));
        var hero = ctx.Players[foe].Warlord;
        int heroSlot = SlotOf(ctx, foe, hero);
        bool heroAtTarget = hero != null && heroSlot == BoardSpec.WarlordSlot && ReferenceEquals(ctx.Players[foe].Board[BoardSpec.WarlordSlot], hero);
        string heroBefore = AtomSnap(hero);
        L(fx + " targetProbe: targetSlot=" + BoardSpec.WarlordSlot + " foeWarlordAtSlot=" + heroSlot + " atWarlordSlot=" + heroAtTarget + " [" + heroBefore + "]");
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy;
        int h0 = ctx.Players[me].Hand.Count;
        L(fx + " boardBefore:" + AtomBoardSnap(ctx));
        L(fx + " play: handIdx=" + idx + " handCount=" + h0 + " energy=" + e0 + " targetSlot=" + BoardSpec.WarlordSlot + " countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, BoardSpec.WarlordSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var heroAfter = ctx.Players[foe].Board[BoardSpec.WarlordSlot];
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count
            + " targetSlot=" + BoardSpec.WarlordSlot + " targetBefore[" + heroBefore + "] targetAfter[" + AtomSnap(heroAfter) + "]"
            + " myWarlordAfter[" + AtomSnap(ctx.Players[me].Warlord) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + AtomCounters() + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── 原子引擎 v1/v3：部队关键词路，触发关键字均为 ambush（670）────────────────────────────────────
    // GSC28（B494）：费6，7/0/1/7，[AddStats 自身 近战+2 → Stun 敌方 ta10 随机1（traitsFilter=100 excludeTrait=1 ⇒ 只挑未眩晕；含督军/随从）]。
    //    期望 RESULT：executions=1 steps=2 buffed=1 stunned=1 applied=0 declined=0 drift=0；enemyStunnedNew=1；
    //    事件含 原子引擎[AddStats]·GSC28·ambush·step0（melee+2 … 已施加到 … Attack=9 RangedAttack=0 Armour=1 Health=7/7）
    //    → 原子引擎[Stun]·GSC28·ambush·step1（… 1/1 个目标结算）→ 原子引擎[AddStats+Stun]·GSC28·ambush（… damageHits=0 buffHits=1 stunHits=1）。
    // GSC9（B494）：费3，4/1/0/4，单原子 AddStats：近战+2、远程+2。期望 executions=1 steps=1 buffed=1 stunned=0 applied=0 declined=0 drift=0；
    //    事件 原子引擎[AddStats]·GSC9·ambush（melee+2 ranged+2 … 已施加到 … Attack=6 RangedAttack=3 Armour=0 Health=4/4）。
    // GSC11（B492）：费3，1/5/0/4，单原子 FixedDamage 2 点随机 1 个敌方（含督军/随从/残骸）。期望 executions=1 steps=1 applied=1 stunned=0 buffed=0 declined=0 drift=0；
    //    事件 原子引擎[FixedDamage]·GSC11·ambush（… 固定值 2 … 对 1/1 张结算 … 本次 1 个目标）。
    // 打法：EnsureMyTurn → 真打出（只面朝下上场，AFTER_PLAY 计数必须为 0）→ SimulateEndTurn → SimulateAiTurn → SettleLocalTurnStart
    //   → 下个自己回合 SimulateOpenCommand(slot) → HasCommand → SimulateCommand(kind) → SimulateResolve(敌方督军槽4)；BEFORE_ATTACK 时仍面朝下才有效。
    static IEnumerator RunAtomAmbushUnit(BattleDriver drv, string cardId)
    {
        string fx = "ATOM_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId);
        L(fx + " planReadOnly: " + AtomPlanSnap(c));
        string cBeforePlay = AtomCounters();
        int evPlay = ctx.Events.Count;
        L(fx + " boardBeforePlay:" + AtomBoardSnap(ctx));
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        L(fx + " play: handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + ctx.Players[me].Energy + " countersBeforePlay[" + cBeforePlay + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var u = FindOnBoard(ctx, me, cardId);
        int slot = SlotOf(ctx, me, u);
        string cAfterPlay = AtomCounters();
        // 期望：打出只「面朝下上场」——伏击 670 不在 PlayCard 发；计数必须与打出前逐项相同。
        L(fx + "_AFTER_PLAY code=" + code + " landedSlot=" + slot + " onBoard=" + (u != null) + " faceDown=" + (u != null && u.FaceDown) + " hasAmbush=" + (u != null && u.Has("ambush"))
            + " self[" + AtomSnap(u) + "] countersBeforePlay[" + cBeforePlay + "] countersAfterPlay[" + cAfterPlay + "]");
        L(fx + " atomEventsAfterPlay:" + AtomEngineEvents(ctx, evPlay) + " (expect none: PlayCard does not fire ambush)");
        if (u == null || slot < 0) { E(fx + ": " + cardId + " 没上场 ⇒ 如实失败"); L(fx + " eventsAfterPlay:" + EventsSince(ctx, evPlay)); yield break; }
        if (ctx.IsOver) { E(fx + ": battle over right after play"); yield break; }
        if (ctx.Active != me) { E(fx + ": after play active=" + ctx.Active + " != my=" + me + " ⇒ 无法按真人节奏结束本回合"); yield break; }
        if (!u.FaceDown || !u.Has("ambush"))
        {
            E(fx + ": 打出后不是面朝下伏击态（faceDown=" + u.FaceDown + " hasAmbush=" + u.Has("ambush") + "）⇒ 与 PlaysFaceDown(card) 预判不符，停止");
            yield break;
        }
        L(fx + " waitNextOwnTurn: drv.SimulateEndTurn()（新上场已耗尽，且伏击只在卡主自己回合翻开才触发 ⇒ 必须过一回合再用它真攻击）");
        drv.SimulateEndTurn();
        yield return new WaitForSeconds(0.8f);
        L(fx + " afterEndTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " board:" + AtomBoardSnap(ctx));
        if (!ctx.IsOver && ctx.Active != me)
        {
            L(fx + " aiTurn: drv.SimulateAiTurn()（对手回合：若 AI 攻击了面朝下的我单位，按原版只在卡主回合触发 ⇒ 对手回合只翻开、不触发伏击）");
            drv.SimulateAiTurn();
        }
        if (!ctx.IsOver && ctx.Active == me) yield return SettleLocalTurnStart(drv);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        RuleCore.PumpActionQueues(ctx);
        u = ctx.Players[me].Board[slot];
        if (u == null || u.Card == null || u.Card.Id != cardId) u = FindOnBoard(ctx, me, cardId);
        slot = SlotOf(ctx, me, u);
        string cAtNext = AtomCounters();
        L(fx + " nextOwnTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " overWinner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " slot=" + slot + " self[" + AtomSnap(u) + "] counters[" + cAtNext + "]");
        L(fx + " boardAtNextOwnTurn:" + AtomBoardSnap(ctx));
        if (ctx.IsOver) { E(fx + ": 过一回合后对局已结束 ⇒ 不做攻击（如实记录）"); yield break; }
        if (u == null || slot < 0 || !u.IsAlive)
        {
            E(fx + ": 过对手回合后 " + cardId + " 不在场或已死 ⇒ 无法由其攻击触发伏击（如实记录，非伪造）；countersBeforePlay[" + cBeforePlay + "] countersNow[" + cAtNext + "]");
            L(fx + " eventsSincePlay:" + EventsSince(ctx, evPlay));
            yield break;
        }
        if (!u.FaceDown || !u.Has("ambush"))
        {
            E(fx + "_NOT_HIT_REVEALED: 对手 AI 回合里它已被翻开（faceDown=" + u.FaceDown + " hasAmbush=" + u.Has("ambush") + "）⇒ 原版只在卡主回合触发，这次伏击不结算；countersBeforePlay[" + cBeforePlay + "] countersNow[" + cAtNext + "]（应无新增原子计数）⇒ 环境未命中，不是夹具失败");
            L(fx + " eventsSincePlay:" + EventsSince(ctx, evPlay));
            yield break;
        }
        // 真 UI 攻击入口（与 BattleAutoDrive.NextUiAction 第②支同一条链）：点自己单位 → 选打法 → 点敌方目标 → 结算。
        // 打法取「该单位主攻击型」：GSC28(7/0)/GSC9(4/1) 近战；GSC11(1/5) 远程；选择器没给该档时改用另一档（并如实打印）。
        bool opened = drv.SimulateOpenCommand(slot);
        bool hasMelee = drv.HasCommand(AttackKind.Melee);
        bool hasRanged = drv.HasCommand(AttackKind.Ranged);
        bool preferRanged = u.RangedAttack > u.Attack;
        AttackKind kind;
        if (preferRanged) kind = hasRanged ? AttackKind.Ranged : AttackKind.Melee;
        else kind = hasMelee ? AttackKind.Melee : AttackKind.Ranged;
        bool kindOk = (kind == AttackKind.Ranged && hasRanged) || (kind == AttackKind.Melee && hasMelee);
        int targetSlot = BoardSpec.WarlordSlot;
        L(fx + " attackSelector: opened=" + opened + " hasMelee=" + hasMelee + " hasRanged=" + hasRanged + " preferRanged=" + preferRanged + " pick=" + kind + " kindOk=" + kindOk
            + " targetSlot=" + targetSlot + " targetBefore[" + AtomSnap(ctx.Players[foe].Board[targetSlot]) + "] selfBefore[" + AtomSnap(u) + "]");
        if (!opened || !kindOk) { E(fx + ": 攻击选择器不可用（opened=" + opened + " kindOk=" + kindOk + "）⇒ 不攻击，如实记录"); if (opened) drv.SimulateDeselect(); yield break; }
        bool[] occBefore = new bool[BoardSpec.Size]; bool[] stunBefore = new bool[BoardSpec.Size];
        for (int s2 = 0; s2 < BoardSpec.Size; s2++) { var e2 = ctx.Players[foe].Board[s2]; occBefore[s2] = e2 != null; stunBefore[s2] = e2 != null && e2.Has("stun"); }
        int evAtk = ctx.Events.Count;
        string c1 = AtomCounters();
        L(fx + " attack: slot=" + slot + " kind=" + kind + " targetSlot=" + targetSlot + " energy=" + ctx.Players[me].Energy + " countersBefore[" + c1 + "] enemiesBefore[" + AtomEnemyList(ctx, foe) + "]");
        drv.SimulateCommand(kind);
        int rcode = drv.SimulateResolve(targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var uAfter = ctx.Players[me].Board[slot];
        if (uAfter == null || uAfter.Card == null || uAfter.Card.Id != cardId) uAfter = FindOnBoard(ctx, me, cardId);
        int newlyStunned = 0, totalStunned = 0;
        for (int s2 = 0; s2 < BoardSpec.Size; s2++)
        {
            var e2 = ctx.Players[foe].Board[s2];
            if (e2 == null) continue;
            if (e2.Has("stun")) { totalStunned++; if (!(occBefore[s2] && stunBefore[s2])) newlyStunned++; }
        }
        string c2 = AtomCounters();
        L(fx + "_RESULT card=" + cardId + " simCode=" + rcode + " attackedFromSlot=" + slot + " kind=" + kind + " targetSlot=" + targetSlot
            + " selfBeforeAttack[" + AtomSnap(u) + "] selfAfter[" + AtomSnap(uAfter) + "]"
            + " enemyStunnedNew=" + newlyStunned + " enemyStunnedTotal=" + totalStunned
            + " countersBeforeAttack[" + c1 + "] countersAfter[" + c2 + "] countersBeforePlay[" + cBeforePlay + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, evAtk));
        L(fx + " events:" + EventsSince(ctx, evAtk));
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话495续 · 原子引擎 v4：战术正文 [AddStats buffOthers → AddStats buffOthers]（TL44 / GOF98 / AM74）
    //  · lane = tactic_body_buffothers（StructuredAtomOwnsBuffOthersTacticForTest）；旧 v2 口径 StructuredAtomOwnsTacticBodyForTest 对它们应为 False。
    //  · 真入口：drv.SimulatePlay(idx, targetSlot) → LocalAct → RuleCore.PlayCard（战术分流）→ PlayTactic(ctx,_me,idx,ChosenTargetSlot(null,slot))
    //    → PlayTacticCore：旧正文 PickSide(ops)=="own" ⇒ chosen = ctx.Players[_me].Board[targetSlot]（友方目标：slot = 我方目标单位所在格号）。
    //    → RunTacticBodyOpsWithDamageHealOwner → TryExecuteStructuredAtomTactic → TryExecuteStructuredAtomBuffOthersTactic。
    //  · 只读计数沿用 B492ATOM kit：executions/steps/buffed（=成功施加的目标次数）/applied/stunned/declined/drift；未直接调任何 TryExecute*ForTest。
    //  · 日志格式（AtomEngine :994-1016）：逐步 `原子引擎[AddStats]·CARD·stepN：组合步骤 N/2 ca30 buffOthers（<shape> · 永久 addStats 固定值 fold=1）melee+.. ranged+.. armour+.. health+..
    //    ⇒ 生效 h/M 个目标：#0 名字(slot=..) Attack a→b RangedAttack a→b Armour a→b Health h/m→h2/m2 ✓ …；计数[executions=..,applied=..,stunned=..,buffed=..,steps=..,declined=..]`
    //    汇总 `原子引擎[AddStats+AddStats]·CARD·tactic：按 truth logic 行序组合结算完成 2 步（buffHits=N）；计数[同左]`。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static string AtomBuffOthersPlan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0]);
        return "ownsBuffOthers=" + RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) + " ownsTacticBody(v2)=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c)
             + " ownsKeyword(ambush)=" + RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") + " snapshot=[" + plan + "]";
    }

    /// <summary>AM74 ta110 只读预览：AdjacentUnits(chosen) 原序里哪些是「友方、非残骸、仍在场、非督军、部队」——与 truth ta110 过滤同口径（friendlyUnits=1/includeMinions=1/excludeRemnants）。</summary>
    static List<UnitState> AtomAm74QualifiedNeighbors(BattleContext ctx, int me, UnitState chosen)
    {
        var res = new List<UnitState>();
        if (ctx == null || chosen == null) return res;
        var raw = MobEvent300Rules.AdjacentUnits(ctx, chosen);
        for (int i = 0; i < raw.Count; i++)
        {
            var a = raw[i];
            if (a == null || a.Card == null) continue;
            if (ReferenceEquals(a, chosen)) continue;
            if (ReferenceEquals(a, ctx.Players[me].Warlord)) continue;   // includeMinions 剔督军
            if (a.IsRemnant || !a.IsAlive) continue;                    // excludeRemnants / 只算在场
            if (!a.Card.IsUnit) continue;
            res.Add(a);
        }
        return res;
    }

    static string AtomUnitList(BattleContext ctx, List<UnitState> list)
    {
        if (list == null || list.Count == 0) return "(none)";
        var sb = new StringBuilder();
        int n = 0;
        for (int i = 0; i < list.Count; i++)
        {
            var a = list[i];
            if (a == null) continue;
            sb.Append(" #").Append(n++).Append(" slot=").Append(MobEvent300Rules.SlotOf(ctx, a)).Append('[').Append(AtomSnap(a)).Append(']');
        }
        return n == 0 ? "(none)" : sb.ToString();
    }

    // ── TL44 / GOF98：先真打出 1 张 SW5 Hunting Wolf（真卡，1 费 2/0/0/2，keywordId=35 Beast）作友方目标 ──────────
    // 期望（真实基数以日志 targetBefore 为准；SW5 卡面 2 攻 / 0 远 / 0 甲 / 2 血，已有 Player 日志 GOF79_POS 一致）：
    //  TL44：playCode=0、energy −3；目标 Attack 2→2、RangedAttack 0→0、Armour 0→2、Health 2/2→3/3（Max 2→3）；我方督军/敌方督军不变；
    //        计数增量 executions+1 steps+2 buffed+2 applied+0 stunned+0 declined+0 drift+0；atomEvents：
    //        step0 shape=ta30_chosen 增量 armour+2 health+0：`#0 Hunting Wolf(slot=3) … Armour 0→2 Health 2/2→2/2 ✓`、`生效 1/1`；
    //        step1 shape=ta30_chosen 增量 armour+0 health+1：`#0 Hunting Wolf(slot=3) … Armour 2→2 Health 2/2→3/3 ✓`、`生效 1/1`；
    //        汇总 `原子引擎[AddStats+AddStats]·TL44·tactic：…（buffHits=2）`。
    //  GOF98：playCode=0、energy −1；目标 Attack 2→4、RangedAttack 0→0、Armour 0→0、Health 2/2→4/4；其余单位/双方督军不变；
    //        计数增量 executions+1 steps+2 buffed+2 applied+0 stunned+0 declined+0 drift+0；atomEvents：
    //        step0 shape=ta30_chosen 增量 health+2：`#0 Hunting Wolf(slot=3) Attack 2→2 … Health 2/2→4/4 ✓`、`生效 1/1`；
    //        step1 shape=ta90_friendly_beast 增量 melee+2：`#0 Hunting Wolf(slot=3) Attack 2→4 … Health 4/4→4/4 ✓`、`生效 1/1`（chosen 是 keyword35 Beast 才生效）；
    //        汇总 `原子引擎[AddStats+AddStats]·GOF98·tactic：…（buffHits=2）`。
    static IEnumerator RunAtomFriendlyBuffTactic(BattleDriver drv, string cardId)
    {
        string fx = "ATOM_" + cardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomBuffOthersPlan(c));
        var wolfDef = FindCard("SW5");
        if (wolfDef == null) { E(fx + ": CardDatabase 找不到 SW5（友方部队前置）"); yield break; }
        string whyBeast = null; bool? isBeastDef = wolfDef.IsKeyword(35, out whyBeast);
        L(fx + " baseUnitDef: id=" + wolfDef.Id + " name=" + wolfDef.Name + " cost=" + wolfDef.Cost + " keywordId=" + wolfDef.KeywordId + " IsKeyword(35)=" + (isBeastDef.HasValue ? isBeastDef.Value.ToString() : "unknown") + " why=" + (whyBeast ?? ""));
        // ① 先真打出 SW5（与 GOF79_POS 同一条：AddToHand 真 CardDef → drv.SimulatePlay(idx,0)）
        string cPre = AtomCounters();
        int evW = ctx.Events.Count;
        int ew0 = ctx.Players[me].Energy;
        var instW = AddToHand(ctx, me, wolfDef);
        int idxW = HandIndexOf(ctx, me, instW);
        L(fx + " baseUnitPlay: card=SW5 handIdx=" + idxW + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + ew0 + " countersBefore[" + cPre + "]");
        L(fx + " boardBeforeBaseUnit:" + AtomBoardSnap(ctx));
        int codeW = drv.SimulatePlay(idxW, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var wolf = FindOnBoard(ctx, me, "SW5");
        int wolfSlot = SlotOf(ctx, me, wolf);
        bool wolfIsBeast = false; string why2 = null;
        if (wolf != null && wolf.Card != null) { bool? k = wolf.Card.IsKeyword(35, out why2); wolfIsBeast = k.HasValue && k.Value; }
        string cAfterW = AtomCounters();
        L(fx + "_BASE_UNIT_AFTER_PLAY code=" + codeW + " landedSlot=" + wolfSlot + " onBoard=" + (wolf != null) + " alive=" + (wolf != null && wolf.IsAlive)
            + " cardKeywordId=" + (wolf != null && wolf.Card != null ? wolf.Card.KeywordId : -999) + " IsKeyword(35)=" + wolfIsBeast
            + " self[" + AtomSnap(wolf) + "] energyBefore=" + ew0 + " energyAfter=" + ctx.Players[me].Energy + " countersBefore[" + cPre + "] countersAfter[" + cAfterW + "]");
        L(fx + " boardAfterBaseUnit:" + AtomBoardSnap(ctx));
        L(fx + " atomEventsAfterBaseUnit:" + AtomEngineEvents(ctx, evW) + " (expect none: SW5 is not an atom card)");
        if (wolf == null || wolfSlot < 0 || !wolf.IsAlive) { E(fx + ": SW5 没落在我方场上 ⇒ 前置失败，如实记录"); L(fx + " eventsAfterBaseUnit:" + EventsSince(ctx, evW)); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": 打出 SW5 后 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再继续"); yield break; }
        // ② 真战术：AddToHand 真 CardDef → drv.SimulatePlay(idx, wolfSlot)（slot = 我方目标单位实际槽位）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy;
        string wolfBefore = AtomSnap(wolf);
        string myBl = AtomSnap(ctx.Players[me].Warlord);
        string foeBl = AtomSnap(ctx.Players[foe].Warlord);
        L(fx + " targetProbe: targetSlot=" + wolfSlot + " target[" + wolfBefore + "] isBeast35=" + wolfIsBeast + " myWarlord[" + myBl + "] foeWarlord[" + foeBl + "]");
        L(fx + " play: handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + e0 + " targetSlot=" + wolfSlot + " countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, wolfSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var wolfAfter = ctx.Players[me].Board[wolfSlot];
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count + " targetSlot=" + wolfSlot
            + " targetBefore[" + wolfBefore + "] targetAfter[" + AtomSnap(wolfAfter) + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + AtomSnap(ctx.Players[me].Warlord) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + AtomSnap(ctx.Players[foe].Warlord) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + AtomCounters() + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── AM74：先真打出 4 张 SW5 Hunting Wolf（各 1 费；抬能量 20 够付）→ 现场按 MobEvent300Rules.AdjacentUnits 择优 ──────────────
    // 真实落位由 BoardSlots.Insert 决定（不硬编码）：每次 SimulatePlay(idx,0) 后打印整盘；4 张打完后对我方每个在场的 SW5 调
    //   MobEvent300Rules.AdjacentUnits(ctx,u)（与产品 ta110 同一个相邻表，原序：随从先外侧后内侧），只读挑出「相邻友方非残骸部队」最多的一个作 chosen。
    // 期望形态（若落位为左翼 slot0..3 四张全在）：chosen 取迭代到的第一个最大相邻者 = slot1（相邻原序 slot0 外侧、slot2 内侧；slot3 不相邻）；
    //   生效后：chosen RangedAttack 0→2；相邻的 slot0、slot2 各 0→2；不相邻友军 slot3 仍 0；所有 SW5 Attack 2→2、Armour 0→0、Health 2/2→2/2；
    //   双方督军不变；playCode=0、energy −3；计数增量 executions+1 steps+2 buffed=3 applied+0 stunned+0 declined+0 drift+0。
    // 通用判据（不依赖具体落位）：chosen 与 AtomAm74QualifiedNeighbors 列出的每个相邻友军 RangedAttack 各 +2（chosen 只 +2）；其余友军/双方督军不变；
    //   buffed 增量 = 1 + qualifiedAdjacentCount；steps=2；日志 step0 `ta30_chosen … ranged+2` 生效 1/1 chosen；step1 `ta110_adjacent_friendly_minions … ranged+2`
    //   生效 k/k（k=qualifiedAdjacentCount，顺序按 AdjacentUnits 原序）；汇总 `buffHits=N`（N=1+k）。
    static IEnumerator RunAtomAm74(BattleDriver drv)
    {
        string fx = "ATOM_AM74";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard("AM74");
        if (c == null) { E(fx + ": CardDatabase 找不到 AM74"); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomBuffOthersPlan(c));
        var wolfDef = FindCard("SW5");
        if (wolfDef == null) { E(fx + ": CardDatabase 找不到 SW5（友方部队前置）"); yield break; }
        L(fx + " baseUnitDef: id=" + wolfDef.Id + " name=" + wolfDef.Name + " cost=" + wolfDef.Cost + " keywordId=" + wolfDef.KeywordId);
        string cPre = AtomCounters();
        int evBase = ctx.Events.Count;
        L(fx + " boardBeforeBasePlays:" + AtomBoardSnap(ctx));
        const int BaseCopies = 4;
        int okPlays = 0;
        for (int k = 1; k <= BaseCopies; k++)
        {
            if (ctx.IsOver || ctx.Active != me) { E(fx + ": basePlay#" + k + " 之前 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 停止铺设"); break; }
            var instW = AddToHand(ctx, me, wolfDef);
            int idxW = HandIndexOf(ctx, me, instW);
            int eBefore = ctx.Players[me].Energy;
            int evk = ctx.Events.Count;
            L(fx + " basePlay#" + k + ": card=SW5 handIdx=" + idxW + " handCount=" + ctx.Players[me].Hand.Count + " energyBefore=" + eBefore + " counters[" + AtomCounters() + "]");
            int codeW = drv.SimulatePlay(idxW, 0);
            RuleCore.PumpActionQueues(ctx);
            yield return new WaitForSeconds(1.0f);
            RuleCore.PumpActionQueues(ctx);
            if (codeW == RuleCodes.OK) okPlays++;
            L(fx + " basePlay#" + k + " done: code=" + codeW + " energyAfter=" + ctx.Players[me].Energy + " counters[" + AtomCounters() + "] atomEvents:" + AtomEngineEvents(ctx, evk));
            L(fx + " boardAfterBasePlay#" + k + ":" + AtomBoardSnap(ctx));
        }
        string cAfterBase = AtomCounters();
        int wolvesOnBoard = 0;
        for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[me].Board[s]; if (u != null && u.Card != null && u.Card.Id == "SW5" && u.IsAlive) wolvesOnBoard++; }
        L(fx + "_BASE_UNITS_READY okPlays=" + okPlays + " wolvesOnBoard=" + wolvesOnBoard + " energy=" + ctx.Players[me].Energy + " countersBefore[" + cPre + "] countersAfter[" + cAfterBase + "] atomEventsSinceBase:" + AtomEngineEvents(ctx, evBase));
        if (wolvesOnBoard < 2) { E(fx + ": 我方场上 SW5 不足 2 个（" + wolvesOnBoard + "）⇒ 不可能有相邻友方部队，如实失败"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": 铺完后 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再继续"); yield break; }
        // 只读相邻诊断 + 择优：chosen = 拥有最多「相邻友方非残骸部队」的在场 SW5（平手保留槽号小者）
        UnitState chosen = null; int chosenSlot = -1; List<UnitState> chosenAdj = null;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[me].Board[s];
            if (u == null || u.Card == null || u.Card.Id != "SW5" || !u.IsAlive || s == BoardSpec.WarlordSlot) continue;
            var raw = MobEvent300Rules.AdjacentUnits(ctx, u);
            var q = AtomAm74QualifiedNeighbors(ctx, me, u);
            L(fx + " adjacencyProbe: candidateSlot=" + s + " self[" + AtomSnap(u) + "] raw[" + AtomUnitList(ctx, raw) + "] qualified[" + AtomUnitList(ctx, q) + "] qualifiedCount=" + q.Count);
            if (q.Count > 0 && (chosen == null || q.Count > chosenAdj.Count)) { chosen = u; chosenSlot = s; chosenAdj = q; }
        }
        if (chosen == null || chosenAdj == null || chosenSlot < 0) { E(fx + ": " + wolvesOnBoard + " 张 SW5 落位后没有任何一张带相邻友方部队 ⇒ 无法验证 ta110 正向路径，如实失败；board:" + AtomBoardSnap(ctx)); yield break; }
        // 真战术：AddToHand → drv.SimulatePlay(idx, chosenSlot)（slot = chosen 的实际槽位；友方目标走 PickSide=own → Board[targetSlot]）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy;
        string chosenBefore = AtomSnap(chosen);
        string adjBefore = AtomUnitList(ctx, chosenAdj);
        string myBl = AtomSnap(ctx.Players[me].Warlord);
        string foeBl = AtomSnap(ctx.Players[foe].Warlord);
        int adjCount = chosenAdj.Count;
        L(fx + " targetProbe: chosenSlot=" + chosenSlot + " chosen[" + chosenBefore + "] qualifiedAdjacentCount=" + adjCount + " qualifiedAdjacent[" + adjBefore + "] myWarlord[" + myBl + "] foeWarlord[" + foeBl + "]");
        L(fx + " play: handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + e0 + " targetSlot=" + chosenSlot + " countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, chosenSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var chosenAfter = ctx.Players[me].Board[chosenSlot];
        L(fx + "_RESULT card=AM74 playCode=" + code + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count + " chosenSlot=" + chosenSlot
            + " chosenBefore[" + chosenBefore + "] chosenAfter[" + AtomSnap(chosenAfter) + "]"
            + " qualifiedAdjacentAfter[" + AtomUnitList(ctx, chosenAdj) + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + AtomSnap(ctx.Players[me].Warlord) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + AtomSnap(ctx.Players[foe].Warlord) + "]"
            + " qualifiedAdjacentCount=" + adjCount + " expectedBuffed=" + (1 + adjCount)
            + " countersBefore[" + c0 + "] countersAfter[" + AtomCounters() + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话495第三段 · 原子引擎 v5（StructuredAbility_AtomEngine :63-68 / :1218-1327 执行体；仅测试夹具）
    //   ① EC7：lane keyword_unit_addstats_friendly（trigger715 ecstasy → ca30 buffOthers 永久 ranged+2，ta10_friendly_minions_self
    //      = 己方在场非残骸部队含自己，各 +2 恰一次；不含督军/敌方）。只读门 StructuredAtomOwnsFriendlyAddStatsKeywordForTest；
    //      触发 = 既有自检伤害口 RuleCore.HurtWithSourceForTest（真 Hurt→ApplyDamage→CheckEcstasyCrossing→FireTriggerOnBoard(ecstasy)
    //      → 关键词队列体 → 原子执行体）；不是直接调原子入口、不写日志。
    //   ② BL73：lane tactic_body_damage_stun_ta90（targeted 战术 trigger0 [ca10 FixedDamage 2 点 ta30 点定 → ca130 Stun ta90_enemy_minions
    //      仅敌方非残骸存活部队]）。只读门 StructuredAtomOwnsDamageStunTa90TacticForTest；真手牌 SimulatePlay(idx, enemySlot)。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static string AtomSnapPlus(UnitState u)
    {
        if (u == null) return "unit=null";
        return AtomSnap(u) + " remnant=" + (u.IsRemnant ? 1 : 0);
    }

    /// <summary>v5 只读计划快照（不执行、不计数）：两个 v5 lane 的认领门 + StructuredAtomSnapshotForTest 统一字段。</summary>
    static string AtomV5Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0]);
        return "ownsFriendlyAddStatsKeyword(EC7)=" + RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c)
             + " ownsDamageStunTa90Tactic(BL73)=" + RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c)
             + " ownsBuffOthers(v4)=" + RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c)
             + " ownsTacticBody(v2)=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c)
             + " ownsKeyword(ambush)=" + RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush")
             + " snapshot=[" + plan + "]";
    }

    // ── BL73 Malicious Volleys（2 费，targeted；truth [FixedDamage 固定 2 点 Normal ta30 点定 → Stun ta90 仅敌方非残骸存活部队]）──────────
    // 真手牌自然出牌：drv.SimulatePlay(idx, enemySlot)。旧正文 PickSide=enemy ⇒ chosen=ctx.Players[foe].Board[enemySlot]（敌方单位实际槽位）。
    // 目标取证：人类先手第 1 回合敌方场上通常只有督军 ⇒ 先过对手 AI 回合（最多 3 轮），每轮扫描 ctx.Players[foe].Board 的存活非残骸部队：
    //   优先选 Health≥3（2 点打不死 ⇒ 正向验证「伤害后存活且被眩晕」）、未带 stun、无 unstunnable 免疫者中 Health 最大者（平手槽号小者）；
    //   若有部队但都不足 3 血，则等满 3 轮后取当前 Health 最大者如实跑（可能走致死不晕分支）；若始终没有任何部队 ⇒ 改打敌方督军槽 4。
    // 期望正向（选到敌方部队且 Health≥3）：playCode=0、能量 −2；该部队 hp H→H−2 且仍存活、`stun 0→1 isStunned 0→1`、remnant=0；
    //   双方督军 hp 不变；计数增量 executions+1 steps+2 applied+1 stunned+1 buffed+0 declined+0 drift+0；atomEvents 依次：
    //   `原子引擎[FixedDamage]·BL73·step0：…chosenAbility 10…固定值 2…对 1/1 张结算…`（波3 行）+ `…step0：组合步骤 0/2 doDamage 固定 2 点（ta30 点定目标）⇒ 命中 1；计数[…]`
    //   → `原子引擎[Stun]·BL73·step1：…chosenAbility 130（stun）⇒ <目标名> 获得 trait stun(100)…` + `…step1：组合步骤 1/2 ca130 Stun（ta90_enemy_minions · …）⇒ 1/1 个目标结算（chosen=<目标名>）；计数[…]`
    //   → `原子引擎[FixedDamage+Stun]·BL73·tactic：按 truth logic 行序组合结算完成 2 步（damageHits=1 stunned=1）；计数[…]`。
    // 期望 WARLORD_BRANCH（敌方督军槽 4）：playCode=0、能量 −2；督军 hp H→H−2 存活、stun 0→0；计数增量 executions+1 steps+2 applied+1 stunned+0 buffed+0 declined+0 drift+0；
    //   step0 命中 1；step1 `⇒ 0/0 个目标结算（chosen=<督军名>）`（无「获得 trait stun(100)」）；汇总 `damageHits=1 stunned=0`。标 `ATOM_BL73_WARLORD_BRANCH`。
    // 若选到的部队不足 3 血被打死：hp→0、alive=0、stun=0，applied+1 stunned+0，step1 `0/1 个目标结算（chosen=<名>,已死）`，汇总 damageHits=1 stunned=0（path=TROOP_LETHAL_NO_STUN，如实记录）。
    static IEnumerator RunAtomBl73(BattleDriver drv)
    {
        string fx = "ATOM_BL73";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard("BL73");
        if (c == null) { E(fx + ": CardDatabase 找不到 BL73"); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomV5Plan(c));
        L(fx + " opening: mySeat=" + me + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + AtomSnapPlus(ctx.Players[me].Warlord) + "] foeWarlord[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "] board:" + AtomBoardSnap(ctx));
        const int MaxAiRounds = 3;
        int rounds = 0;
        UnitState target = null; int targetSlot = -1; string pickWhy = null;
        while (true)
        {
            if (ctx.IsOver) { E(fx + ": battle over while scanning (turn=" + ctx.Turn + ")"); yield break; }
            var troops = new List<UnitState>();
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var u = ctx.Players[foe].Board[s];
                if (u == null || u.Card == null) continue;
                if (s == BoardSpec.WarlordSlot || ReferenceEquals(u, ctx.Players[foe].Warlord)) continue;
                if (!u.Card.IsUnit || !u.IsAlive || u.IsRemnant) continue;
                troops.Add(u);
            }
            UnitState bestPos = null; int bestPosSlot = -1; UnitState bestAny = null; int bestAnySlot = -1;
            for (int i = 0; i < troops.Count; i++)
            {
                var u = troops[i]; int s = MobEvent300Rules.SlotOf(ctx, u);
                bool immune = RuleCore.StunBlockedByTraits(u); bool alreadyStunned = u.Has("stun");
                L(fx + " scan: roundsWaited=" + rounds + " turn=" + ctx.Turn + " troopSlot=" + s + " self[" + AtomSnapPlus(u) + "] immune=" + immune + " alreadyStunned=" + alreadyStunned);
                if (u.Health >= 3 && !immune && !alreadyStunned && (bestPos == null || u.Health > bestPos.Health)) { bestPos = u; bestPosSlot = s; }
                if (bestAny == null || u.Health > bestAny.Health || (u.Health == bestAny.Health && u.Armor > bestAny.Armor)) { bestAny = u; bestAnySlot = s; }
            }
            L(fx + " enemyTroopScan: roundsWaited=" + rounds + " turn=" + ctx.Turn + " enemyTroops=" + troops.Count + " list[" + AtomUnitList(ctx, troops) + "] bestHpGe3Slot=" + bestPosSlot + " myWarlord[" + AtomSnapPlus(ctx.Players[me].Warlord) + "] foeWarlord[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "]");
            if (bestPos != null) { target = bestPos; targetSlot = bestPosSlot; pickWhy = "TROOP_HP_GE3_ALIVE_UNSTUNNED_UNIMMUNE"; break; }
            if (rounds >= MaxAiRounds)
            {
                if (bestAny != null) { target = bestAny; targetSlot = bestAnySlot; pickWhy = "TROOP_NO_HP_GE3_BEST_AVAILABLE"; }
                else { target = ctx.Players[foe].Warlord; targetSlot = BoardSpec.WarlordSlot; pickWhy = "WARLORD_FALLBACK_NO_ENEMY_TROOP"; }
                break;
            }
            if (ctx.Active != me) { E(fx + ": 等待下一自己回合前 active=" + ctx.Active + " != my=" + me + " ⇒ 停止"); yield break; }
            L(fx + " waitNextOwnTurn: roundsWaited=" + rounds + " → drv.SimulateEndTurn()（过对手 AI 回合，等敌方部队上场/成长后再真打 BL73）");
            drv.SimulateEndTurn();
            yield return new WaitForSeconds(0.8f);
            L(fx + " afterEndTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " myWarlord[" + AtomSnapPlus(ctx.Players[me].Warlord) + "] foeWarlord[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "] board:" + AtomBoardSnap(ctx));
            if (ctx.IsOver) { E(fx + ": battle over right after SimulateEndTurn ⇒ 如实记录"); yield break; }
            if (ctx.Active != me)
            {
                L(fx + " aiTurn: drv.SimulateAiTurn()");
                drv.SimulateAiTurn();
            }
            if (!ctx.IsOver && ctx.Active == me) yield return SettleLocalTurnStart(drv);
            RuleCore.PumpActionQueues(ctx);
            yield return new WaitForSeconds(0.6f);
            RuleCore.PumpActionQueues(ctx);
            rounds++;
            L(fx + " nextOwnTurn: roundsWaited=" + rounds + " turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " board:" + AtomBoardSnap(ctx));
            if (ctx.IsOver) { E(fx + ": battle over during AI round " + rounds + " ⇒ 如实记录"); yield break; }
            if (ctx.Active != me) { E(fx + ": AI 回合结束后 active=" + ctx.Active + " != my=" + me + " ⇒ 停止"); yield break; }
        }
        if (target == null || targetSlot < 0 || targetSlot >= BoardSpec.Size) { E(fx + ": 目标选择异常 target=" + (target != null) + " slot=" + targetSlot); yield break; }
        RaiseEnergy(ctx, me);
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy;
        string tgtBefore = AtomSnapPlus(target);
        string myBl = AtomSnapPlus(ctx.Players[me].Warlord);
        string foeBl = AtomSnapPlus(ctx.Players[foe].Warlord);
        L(fx + " targetPick: path=" + pickWhy + " aiRoundsWaited=" + rounds + " turn=" + ctx.Turn + " targetSlot=" + targetSlot + " target[" + tgtBefore + "] myWarlord[" + myBl + "] foeWarlord[" + foeBl + "]");
        L(fx + " play: card=BL73 handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + e0 + " targetSlot=" + targetSlot + " countersBefore[" + c0 + "] boardBefore:" + AtomBoardSnap(ctx));
        int code = drv.SimulatePlay(idx, targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string tgtAfter = AtomSnapPlus(target);
        bool stillAtSlot = ReferenceEquals(ctx.Players[foe].Board[targetSlot], target);
        string path;
        if (pickWhy.StartsWith("WARLORD", StringComparison.Ordinal)) path = "WARLORD_FALLBACK";
        else if (!target.IsAlive) path = "TROOP_LETHAL_NO_STUN";
        else if (target.IsStunned || target.Has("stun")) path = "TROOP_ALIVE_STUNNED";
        else path = "TROOP_ALIVE_NOT_STUNNED";
        L(fx + "_RESULT card=BL73 playCode=" + code + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count + " aiRoundsWaited=" + rounds + " targetPick=" + pickWhy + " path=" + path + " targetSlot=" + targetSlot
            + " targetBefore[" + tgtBefore + "] targetAfter[" + tgtAfter + "] targetStillAtSlot=" + stillAtSlot
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + AtomSnapPlus(ctx.Players[me].Warlord) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + AtomCounters() + "]");
        if (pickWhy.StartsWith("WARLORD", StringComparison.Ordinal))
            L(fx + "_WARLORD_BRANCH: 等待 " + rounds + " 个对手回合后敌方场上仍无任何存活非残骸部队 ⇒ 按预案改打敌方督军槽 " + targetSlot + "；期望 hp−2 不晕、applied+1 stunned+0、step1 `0/0 个目标结算`；这是督军排除分支，不是正向 ta90 部队分支");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── EC7 Tormentor Obsessionist（4 费，3/4/0/5，Infantry，ecstasy=3；truth trigger715 → ca30 buffOthers 永久 ranged+2，ta10 友方非残骸部队含自己）──
    // 打法：EnsureMyTurn → RaiseEnergy(20) → 先真打出 2 张 SW5 Hunting Wolf（各1费；多目标见证，SW5 远程 0；已有实测落位 slot3→slot2）→
    //       真手牌 EC7 `SimulatePlay(idx,0)`（4费；第三张落位按实际日志，预期 slot1；上场不触发狂喜，AFTER_PLAY 原子计数应零增量）→
    //       对本单位 EC7 调既有自检伤害口 `RuleCore.HurtWithSourceForTest(ctx, ec7, dmg, "WF_TEST_FIXTURE_ATOM_EC7")`
    //       （正常 hp=5、阈值 X=3 ⇒ dmg=2，5→3：跨线且存活；仅当真实 hp−2 仍 >X 时改用 hp−X 使恰好降到阈值，仍存活；若 hp≤X 则伤害无法造成越线，如实记录）。
    // 期望（正常 5/5）：AFTER_PLAY self[... atk=3 rng=4 armour=0 hp=5/5 ...]；HURT 后 EC7 hp 5→3（Max 仍5）存活、Attack 3→3、Armour0→0；
    //   狂喜越线日志 `**狂喜 3**越过阈值（5 → 3，阈值 3）` → 触发 ECSTASY → 原子日志仅一条：
    //   `原子引擎[AddStats]·EC7·ecstasy：trigger 715 → ca30 buffOthers 永久 addStats（ta10_friendly_minions_self · fold=1）melee+0 ranged+2 armour+0 health+0 ⇒ 生效 3/3 个目标：`
    //   `#0 Hunting Wolf(slot=3) Attack 2→2 RangedAttack 0→2 Armour 0→0 Health 2/2→2/2 ✓；#1 Hunting Wolf(slot=2) … RangedAttack 0→2 … ✓；#2 Tormentor Obsessionist(slot=1,自己) Attack 3→3 RangedAttack 4→6 Armour 0→0 Health 3/5→3/5 ✓；计数[executions=1,applied=0,stunned=0,buffed=3,steps=1,declined=0]`
    //   （目标顺序 = 波3 PlayOrder：先生效的 SW5 在前、最后上场的 EC7 自己在后；逐目标 +2 恰一次；具体 slot 以实际落位日志为准）。
    //   结算后：EC7 RangedAttack 4→6（只 +2 一次）、两张 SW5 RangedAttack 0→2 各 +2；所有 Attack/Armour/Health/Max 除 EC7 被伤害的 hp 5→3 外不变；
    //   我方督军 ASH1、敌方督军、敌方单位均不变；原子计数（伤害前→伤害后） executions+1 steps+1 buffed=3 applied+0 stunned+0 declined+0 drift+0；无旧正文二次加值。
    static IEnumerator RunAtomEc7(BattleDriver drv)
    {
        string fx = "ATOM_EC7";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        RaiseEnergy(ctx, me);
        var c = FindCard("EC7");
        if (c == null) { E(fx + ": CardDatabase 找不到 EC7"); yield break; }
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility);
        L(fx + " planReadOnly: " + AtomV5Plan(c));
        var wolfDef = FindCard("SW5");
        if (wolfDef == null) { E(fx + ": CardDatabase 找不到 SW5（友方部队见证前置）"); yield break; }
        L(fx + " baseUnitDef: id=" + wolfDef.Id + " name=" + wolfDef.Name + " cost=" + wolfDef.Cost + " keywordId=" + wolfDef.KeywordId);
        // ① 先真打出 2 张 SW5（真卡、各 1 费）作多目标见证；落位由引擎 BoardSlots.Insert 决定，只读打印
        string cPre = AtomCounters();
        int evBase = ctx.Events.Count;
        L(fx + " boardBeforeBasePlays:" + AtomBoardSnap(ctx));
        const int BaseCopies = 2;
        int okPlays = 0;
        for (int k = 1; k <= BaseCopies; k++)
        {
            if (ctx.IsOver || ctx.Active != me) { E(fx + ": basePlay#" + k + " 之前 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 停止铺设"); break; }
            var instW = AddToHand(ctx, me, wolfDef);
            int idxW = HandIndexOf(ctx, me, instW);
            int eBefore = ctx.Players[me].Energy;
            int evk = ctx.Events.Count;
            L(fx + " basePlay#" + k + ": card=SW5 handIdx=" + idxW + " handCount=" + ctx.Players[me].Hand.Count + " energyBefore=" + eBefore + " counters[" + AtomCounters() + "]");
            int codeW = drv.SimulatePlay(idxW, 0);
            RuleCore.PumpActionQueues(ctx);
            yield return new WaitForSeconds(1.0f);
            RuleCore.PumpActionQueues(ctx);
            if (codeW == RuleCodes.OK) okPlays++;
            L(fx + " basePlay#" + k + " done: code=" + codeW + " energyAfter=" + ctx.Players[me].Energy + " counters[" + AtomCounters() + "] atomEvents:" + AtomEngineEvents(ctx, evk));
            L(fx + " boardAfterBasePlay#" + k + ":" + AtomBoardSnap(ctx));
        }
        string cAfterBase = AtomCounters();
        L(fx + "_BASE_UNITS_READY okPlays=" + okPlays + " energy=" + ctx.Players[me].Energy + " countersBefore[" + cPre + "] countersAfter[" + cAfterBase + "] atomEventsSinceBase:" + AtomEngineEvents(ctx, evBase));
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": 铺完 SW5 后 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再继续"); yield break; }
        // ② 真手牌 EC7 上场
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        string cPrePlay = AtomCounters();
        int e1 = ctx.Players[me].Energy;
        L(fx + " play: card=EC7 handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energy=" + e1 + " slot=0 countersBefore[" + cPrePlay + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var ec7 = FindOnBoard(ctx, me, "EC7");
        int ec7Slot = SlotOf(ctx, me, ec7);
        string cAfterPlay = AtomCounters();
        L(fx + "_AFTER_PLAY code=" + code + " landedSlot=" + ec7Slot + " onBoard=" + (ec7 != null) + " energyBefore=" + e1 + " energyAfter=" + ctx.Players[me].Energy + " self[" + AtomSnapPlus(ec7) + "] countersBefore[" + cPrePlay + "] countersAfter[" + cAfterPlay + "] (expect no atom event on play)");
        L(fx + " atomEventsAfterPlay:" + AtomEngineEvents(ctx, evPlay));
        L(fx + " boardAfterPlay:" + AtomBoardSnap(ctx));
        if (ec7 == null || ec7Slot < 0 || !ec7.IsAlive) { E(fx + ": EC7 没落到我方场上或已死（code=" + code + "）⇒ 如实失败"); L(fx + " eventsAfterPlay:" + EventsSince(ctx, evPlay)); yield break; }
        // ③ 触发狂喜：对 EC7 本单位走既有自检伤害口（真 Hurt → CheckEcstasyCrossing → FireTriggerOnBoard(ecstasy) → 原子执行体）
        int ex = ec7.Card != null ? ec7.Card.EcstasyX : -1;
        int hpBefore = ec7.Health;
        int dmg = 2;
        if (ex > 0 && hpBefore > ex && hpBefore - 2 > ex) dmg = hpBefore - ex;   // 仅真实血量被加成到 >5 时：把「2 点」换成刚好降到阈值 X 的最小伤害（仍存活）
        var friends = new List<UnitState>();
        int expectedTargets = 0;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[me].Board[s];
            if (u == null || u.Card == null) continue;
            if (s == BoardSpec.WarlordSlot || ReferenceEquals(u, ctx.Players[me].Warlord)) continue;
            friends.Add(u);
            if (u.IsAlive && !u.IsRemnant && u.Card.IsUnit) expectedTargets++;
        }
        int evHurt = ctx.Events.Count;
        string cHurtBefore = AtomCounters();
        string myBl = AtomSnapPlus(ctx.Players[me].Warlord);
        string foeBl = AtomSnapPlus(ctx.Players[foe].Warlord);
        L(fx + " beforeTrigger: ec7Slot=" + ec7Slot + " ecstasyX=" + ex + " hpBefore=" + hpBefore + "/" + ec7.MaxHealth + " plannedDamage=" + dmg + " expectedTargets=" + expectedTargets + " self[" + AtomSnapPlus(ec7) + "] counters[" + cHurtBefore + "]");
        L(fx + " friendlyBefore[" + AtomUnitList(ctx, friends) + "] myWarlordBefore[" + myBl + "] foeWarlordBefore[" + foeBl + "] enemiesBefore[" + AtomEnemyList(ctx, foe) + "]");
        int dealt = RuleCore.HurtWithSourceForTest(ctx, ec7, dmg, "WF_TEST_FIXTURE_ATOM_EC7");
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        string cAfter = AtomCounters();
        L(fx + "_RESULT card=EC7 playCode=" + code + " hurtRequested=" + dmg + " hurtReturnedDealt=" + dealt + " ecstasyX=" + ex + " ec7Slot=" + ec7Slot + " ec7HpBefore=" + hpBefore + "/" + ec7.MaxHealth
            + " expectedTargets=" + expectedTargets + " ec7Alive=" + (ec7.IsAlive ? 1 : 0) + " ec7Stun=" + (ec7.Has("stun") ? 1 : 0)
            + " countersBeforeHurt[" + cHurtBefore + "] countersAfter[" + cAfter + "]");
        L(fx + " friendlyAfter[" + AtomUnitList(ctx, friends) + "] myWarlordAfter[" + AtomSnapPlus(ctx.Players[me].Warlord) + "] (before[" + myBl + "]) foeWarlordAfter[" + AtomSnapPlus(ctx.Players[foe].Warlord) + "] (before[" + foeBl + "]) enemiesAfter[" + AtomEnemyList(ctx, foe) + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, evHurt));
        L(fx + " events:" + EventsSince(ctx, evHurt));
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话496 · 原子引擎 v7（lane `tactic_body_buffonly_timed`，纯增益战术限时/混合到期）定向动态证据
    //  · 只读：RuleCore.StructuredAtom*ForTest 计数/快照、UnitState 公开字段（Attack/RangedAttack/Armor/Health/MaxHealth/IsAlive/IsStunned/Has/KwValue/
    //    TempBuffs/TraitEffects）、ctx.Events 原文。⛔ 不直接调任何 TryExecute*ForTest、不写假状态、不伪造日志。
    //  · 唯一「写」= 与 v1–v5 同口径的夹具测试注入：AddToHand(真 CardDatabase.Load/FindById 的 CardDef) + RaiseEnergy(20)；
    //    出牌 = BattleDriver.SimulatePlay（LocalAct → RuleCore.PlayCard 自然产品入口）；回合 = SimulateEndTurn（真 EndTurn→BeginTurn）+
    //    RuleCore.PumpActionQueues（排空真动作队列，DelayedInstant 到期撤/Instant 回合开始撤都在这里真结算）；对手回合 = SimulateAiTurn 真打。
    //  · 六张 v7 战术均不认卡号以外捷径；def/planReadOnly 里的数值全部是真实 CardDef / 真实快照实读。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static readonly string[] V7Kws = new string[] { "blast", "vanguard", "invulnerable", "stomp", "flank", "destroyer", "frenzied" };

    /// <summary>一个真打上场（或尝试上场）的见证单位：sink 由 V7PlayUnit 回填；U=null 即没落成。</summary>
    sealed class V7Unit
    {
        public string Id;
        public UnitState U;
        public int Slot = -1;
        public int Code = -999;
    }

    /// <summary>只读摘要：该单位 TempBuffs 全量（名字=数值·kw/stat·own·tow·myNext·oppNext·perm·extr[·rec(词,t位,值)]）。</summary>
    static string V7Temps(UnitState u)
    {
        if (u == null) return "tempBuffs=null";
        var tb = u.TempBuffs;
        if (tb == null) return "tempBuffs=null";
        var sb = new StringBuilder();
        sb.Append("tempBuffs=").Append(tb.Count).Append('[');
        for (int i = 0; i < tb.Count; i++)
        {
            if (i > 0) sb.Append(';');
            var b = tb[i];
            if (b == null) { sb.Append("null"); continue; }
            sb.Append(b.Name ?? "?").Append('=').Append(b.Value).Append(b.IsKeyword ? "·kw" : "·stat")
              .Append("·own").Append(b.Owner).Append("·tow").Append(b.TargetOwner)
              .Append("·myNext").Append(b.UntilMyNextTurn ? 1 : 0).Append("·oppNext").Append(b.UntilOpponentNextTurn ? 1 : 0)
              .Append("·perm").Append(b.Permanent ? 1 : 0).Append("·extr").Append(b.Extrinsic ? 1 : 0);
            if (b.TraitRec != null) sb.Append("·rec(").Append(b.TraitRec.Trait ?? "?").Append(",t").Append(b.TraitRec.TimingBits).Append(",v").Append(b.TraitRec.TraitValue).Append(')');
        }
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>只读摘要：该单位 addTrait 记录账 TraitEffects 全量（词:值·bt·timingBits·extr·perm·W2）。静态卡面关键词不在本账里（原版口径）。</summary>
    static string V7Recs(UnitState u)
    {
        if (u == null || u.TraitEffects == null) return "traitRecs=null";
        var list = u.TraitEffects;
        var sb = new StringBuilder();
        sb.Append("traitRecs=").Append(list.Count).Append('[');
        for (int i = 0; i < list.Count; i++)
        {
            if (i > 0) sb.Append(';');
            var r = list[i];
            if (r == null) { sb.Append("null"); continue; }
            sb.Append(r.Trait ?? "?").Append(":v").Append(r.TraitValue).Append("·bt").Append(r.BuffType).Append("·t").Append(r.TimingBits)
              .Append("·extr").Append(r.Extrinsic ? 1 : 0).Append("·perm").Append(r.Permanent ? 1 : 0).Append("·W2=").Append(r.StructuredW2 ? 1 : 0);
        }
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>v7 见证单位只读快照：四维数值 + alive/remnant/stun + 全部相关关键词 KwValue + TempBuffs/TraitEffects 明细。</summary>
    static string V7Snap(UnitState u)
    {
        if (u == null) return "unit=null";
        var kw = new StringBuilder();
        for (int i = 0; i < V7Kws.Length; i++)
        {
            if (i > 0) kw.Append(' ');
            string k = V7Kws[i];
            kw.Append(k).Append('=').Append(u.KwValue(k));
        }
        return "id=" + (u.Card != null ? u.Card.Id : "?") + " name=" + (u.Name ?? "?") + " hp=" + u.Health + "/" + u.MaxHealth
             + " atk=" + u.Attack + " rng=" + u.RangedAttack + " armour=" + u.Armor + " alive=" + (u.IsAlive ? 1 : 0) + " remnant=" + (u.IsRemnant ? 1 : 0)
             + " stun=" + (u.Has("stun") ? 1 : 0) + " isStunned=" + (u.IsStunned ? 1 : 0) + " kw[" + kw + "] "
             + V7Temps(u) + " " + V7Recs(u);
    }

    static string V7Seat(BattleContext ctx, int seat)
    {
        if (ctx == null || ctx.Players == null || seat < 0 || seat > 1) return " (bad seat)";
        var sb = new StringBuilder();
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[seat].Board[s];
            if (u == null) continue;
            sb.Append(" [p").Append(seat).Append("s").Append(s).Append(' ').Append(V7Snap(u)).Append(']');
        }
        return sb.Length == 0 ? " (none)" : sb.ToString();
    }

    static string V7Board(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++) sb.Append(V7Seat(ctx, p));
        return sb.Length == 0 ? " (none)" : sb.ToString();
    }

    /// <summary>v7 只读计划快照（不执行、不计数）：v7 专属谓词/快照 + v6/v4/v2 旧面为空 + 逐步 kinds/shape/stat 增量/trait 号与值/休眠增量/到期编码/amounts。</summary>
    static string AtomV7Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        var generic = RuleCore.StructuredAtomSnapshotForTest(c);
        var v6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
        string plan = s == null ? "null"
            : "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0])
              + "/stepTraits=" + string.Join(",", s.StepTraits ?? new int[0]) + "/stepTraitValues=" + string.Join(",", s.StepTraitValues ?? new int[0])
              + "/dormantMelee=" + string.Join(",", s.StepDormantMelee ?? new int[0]) + "/dormantRanged=" + string.Join(",", s.StepDormantRanged ?? new int[0])
              + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0]);
        return "ownsTimedBuffTactic=" + RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) + " ownsBuffOnly(v6)=" + RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c)
             + " ownsBuffOthers(v4)=" + RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) + " ownsTacticBody(v2)=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c)
             + " cardTargeted=" + c.Targeted + " v7Snapshots=" + (snaps != null ? snaps.Length : -1) + " v6Snapshots=" + (v6 != null ? v6.Length : -1)
             + " genericSnapshots=" + (generic != null ? generic.Length : -1) + " snapshot=[" + plan + "]";
    }

    /// <summary>真手牌注入一张真 CardDef 部队 → drv.SimulatePlay(idx,0) 自然上场 → Pump+等1.2s → 只读回填 sink（U/Slot/Code）。</summary>
    static IEnumerator V7PlayUnit(BattleDriver drv, string fx, string tag, string unitId, V7Unit sink)
    {
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (sink != null) { sink.Id = unitId; sink.U = null; sink.Slot = -1; sink.Code = -999; }
        if (ctx == null || ctx.IsOver) { E(fx + " unitPlay[" + tag + "]: battle over/null ctx before " + unitId); yield break; }
        if (ctx.Active != me) { E(fx + " unitPlay[" + tag + "]: active=" + ctx.Active + " != my=" + me + " before " + unitId + " ⇒ 不出牌"); yield break; }
        var def = FindCard(unitId);
        if (def == null) { E(fx + " unitPlay[" + tag + "]: CardDatabase 找不到 " + unitId); yield break; }
        int evU = ctx.Events.Count;
        string cP0 = AtomCounters();
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int e0 = ctx.Players[me].Energy;
        L(fx + " unitPlay[" + tag + "] def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " targeted=" + def.Targeted
            + " attack=" + def.Attack + " health=" + def.Health + " rangedAttack=" + def.RangedAttack + " armourFromPool=" + def.ArmourFromPool + " armourFromKeywords=" + def.ArmourFromKeywords + " subtype=" + (def.Subtype ?? "null"));
        L(fx + " unitPlay[" + tag + "]: card=" + unitId + " handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energyBefore=" + e0 + " countersBefore[" + cP0 + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var u = FindOnBoard(ctx, me, unitId);
        int slot = SlotOf(ctx, me, u);
        if (sink != null) { sink.U = u; sink.Slot = slot; sink.Code = code; }
        L(fx + "_UNIT_PLAYED[" + tag + "] card=" + unitId + " playCode=" + code + " landedSlot=" + slot + " onBoard=" + (u != null) + " alive=" + (u != null && u.IsAlive)
            + " energyBefore=" + e0 + " energyAfter=" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count
            + " countersBefore[" + cP0 + "] countersAfter[" + AtomCounters() + "] self[" + V7Snap(u) + "]");
        L(fx + " atomEventsAfterUnit[" + tag + "]:" + AtomEngineEvents(ctx, evU) + " (expect none: real unit " + unitId + " is not an atom tactic)");
        if (code != RuleCodes.OK || u == null || slot < 0) E(fx + " unitPlay[" + tag + "]: " + unitId + " 未成功落到我方场上 (playCode=" + code + " slot=" + slot + ") ⇒ 后续按实际读数如实记录");
    }

    /// <summary>真结束我方回合（EndPlayerTurn → RuleCore.EndTurn 入队回合末到期 → BeginTurn 对手）+ 排空动作队列（真撤 untilEndOfTurn）。</summary>
    static void V7FinishOwnTurn(BattleDriver drv)
    {
        var ctx = drv.Ctx;
        drv.SimulateEndTurn();
        RuleCore.PumpActionQueues(ctx);
        RuleCore.PumpActionQueues(ctx);
    }

    /// <summary>对手真打完整回合（SimulateAiTurn → 真 EndTurnAndAdvance）→ 补 ResetClock 配对等 1.8s 让本机 BeginTurnTail（含回合开始到期撤）真跑完。</summary>
    static IEnumerator V7AdvanceThroughOpponentTurn(BattleDriver drv)
    {
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (ctx == null || ctx.IsOver) yield break;
        if (ctx.Active != me)
        {
            L("v7Advance: active=" + ctx.Active + " != my=" + me + " turn=" + ctx.Turn + " → drv.SimulateAiTurn()（真对手回合）");
            drv.SimulateAiTurn();
            RuleCore.PumpActionQueues(ctx);
        }
        if (ctx.IsOver) { L("v7Advance: battle over after SimulateAiTurn turn=" + ctx.Turn + " winner=" + ctx.Winner); yield break; }
        if (ctx.Active == me) yield return SettleLocalTurnStart(drv);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        RuleCore.PumpActionQueues(ctx);
        L("v7Advance: settled turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw);
    }

    /// <summary>只读：该 V7Unit 此刻是否仍存活且在我方棋盘任一槽（AI 回合可能真打死见证单位或令阵型补位；不要求仍在原槽）。</summary>
    static bool V7StillThere(BattleContext ctx, int seat, V7Unit v)
    {
        if (v == null || v.U == null || ctx == null || ctx.Players == null || seat < 0 || seat > 1 || !v.U.IsAlive) return false;
        for (int s = 0; s < BoardSpec.Size; s++) if (ReferenceEquals(ctx.Players[seat].Board[s], v.U)) return true;
        return false;
    }

    /// <summary>只读计数：敌方可被 SAU44 row1 命中的「当前有 destroyer/frenzied」单位数（仅诊断用，不改状态）。</summary>
    static int V7CountDestroyers(BattleContext ctx, int seat)
    {
        int n = 0;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[seat].Board[s];
            if (u == null) continue;
            if (u.Has("destroyer") || u.Has("frenzied")) n++;
        }
        return n;
    }

    // ── ATOM_DA50：DA50 Sacred Standard（两行 untilEndOfTurn，ta10 己方督军+全部非残骸友方部队；row0 melee+1 全体 → row1 blast(350)+1 全体）──────────
    // 见证（全部真卡真手牌自然上场）：SW5 Hunting Wolf（Beast，baseline 2/0/0/2，无 blast）；AM12 Flamer Trooper（Infantry，静态 Blast 1 → KwValue blast=1）；
    //   ASH68 Night Spinner（Vehicle，静态 Blast 3 → KwValue blast=3）；再加己方督军 ASH1（baseline atk2 rng2 armour0 hp35/35，无 blast）。
    // 期望 AFTER_PLAY：playCode=0、真扣 3 费（RaiseEnergy 20 → SW5 1 → AM12 3 → ASH68 7 后 cast 前 9 → cast 后 6；以日志 e0→eAfter 为准）、手牌 −1；四个己方目标 Attack 各 +1（ASH1 2→3、SW5 2→3、AM12 2→3、ASH68 2→3）；Ranged/Armour/Health 不变；
    //   blast KwValue：ASH1 0→1、SW5 0→1、AM12 1→2（静态层保留+新挂 t1 记录1条）、ASH68 3→4（静态3层+新挂 t1 记录1条）；
    //   每目标 TempBuffs=2：stat `attack=1·own<me>·tow<me>·myNext0·oppNext0` + kw `blast=1·own<me>·tow<me>·myNext0·oppNext0·rec(blast,t1,v1)`；
    //   非静态目标（ASH1/SW5）traitRecs 0→1 条 blast t1 v1；静态目标（AM12/ASH68）原 recs0 → 新增同样一条 t1 记录（原静态层不被写入记录账）。
    //   计数增量 executions+1 steps+2 buffed+8（4 目标×2 行）applied+0 stunned+0 declined+0 drift+0。敌方督军/敌方部队全文不变。
    // 期望 AFTER_ENDTURN（SimulateEndTurn + Pump 真到期）：ctx.Active=foe、turn+1；四目标 Attack 回原值、blast KwValue 回原值（ASH1/SW5 0 且无关键词；AM12 1 仍静态；ASH68 3 仍静态）、
    //   traitRecs 全回 0、TempBuffs 全回 0；敌方不变；计数保持 exec1 steps2 buffed8 不再变化。atomEvents 恰 3 条（step0 AddStats / step1 AddTrait / 汇总 buffHits=8）。
    static IEnumerator RunAtomV7Da50(BattleDriver drv)
    {
        string fx = "ATOM_DA50"; string cardId = "DA50";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null"));
        L(fx + " planReadOnly: " + AtomV7Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V7Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V7Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V7Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真卡见证单位（费用 1+3+7=11；RaiseEnergy 到 20 足够连真战术 3 费）
        var vBeast = new V7Unit { Id = "SW5" };
        var vInf = new V7Unit { Id = "AM12" };
        var vVeh = new V7Unit { Id = "ASH68" };
        yield return V7PlayUnit(drv, fx, "Beast", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": witness SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V7PlayUnit(drv, fx, "Infantry", "AM12", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness AM12 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after AM12 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V7PlayUnit(drv, fx, "Vehicle", "ASH68", vVeh);
        if (vVeh.U == null || vVeh.Slot < 0) { E(fx + ": witness ASH68 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        // ② 出战术前基线（真 Player 实收，不硬编码）
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string myBl = V7Snap(wMy), foeBl = V7Snap(wFoe);
        string swBl = V7Snap(vBeast.U), amBl = V7Snap(vInf.U), ashBl = V7Snap(vVeh.U);
        string foeBoardBl = V7Seat(ctx, foe);
        L(fx + " baselineBeforeCast: myWarlord[" + myBl + "] beast[" + swBl + "] infantry[" + amBl + "] vehicle[" + ashBl + "]");
        L(fx + " baselineBeforeCastOthers: foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ③ 真手牌真战术 DA50（targeted=0：Editor 自然口径 targetSlot=-1；ta10 自动取己方督军+全部非残骸部队）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=" + c.Targeted + ") countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfterPlay = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + c0 + "] countersAfter[" + cAfterPlay + "]");
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " myWarlord[" + V7Snap(wMy) + "]");
        L(fx + "_BEFORE_EXPIRY_UNITS beast[" + V7Snap(vBeast.U) + "] infantry[" + V7Snap(vInf.U) + "] vehicle[" + V7Snap(vVeh.U) + "]");
        L(fx + "_BEFORE_EXPIRY_OTHERS foeWarlord[" + V7Snap(wFoe) + "] foeBoard[" + V7Seat(ctx, foe) + "]");
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after play turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续结束回合，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0)); yield break; }
        // ④ 真结束我方回合 + 排空动作队列（untilEndOfTurn 到期撤）
        V7FinishOwnTurn(drv);
        string cAfterEnd = AtomCounters();
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw + " counters[" + cAfterEnd + "]");
        L(fx + "_AFTER_ENDTURN_STATE myWarlord[" + V7Snap(wMy) + "] beast[" + V7Snap(vBeast.U) + "] infantry[" + V7Snap(vInf.U) + "] vehicle[" + V7Snap(vVeh.U) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterEndTurn:" + V7Board(ctx));
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targeted=" + c.Targeted + " expectedTargets=4(ownWarlord+SW5+AM12+ASH68)"
            + " myWarlordBefore[" + myBl + "] myWarlordAfterExpiry[" + V7Snap(wMy) + "]"
            + " beastBefore[" + swBl + "] beastAfterExpiry[" + V7Snap(vBeast.U) + "]"
            + " infantryBefore[" + amBl + "] infantryAfterExpiry[" + V7Snap(vInf.U) + "]"
            + " vehicleBefore[" + ashBl + "] vehicleAfterExpiry[" + V7Snap(vVeh.U) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfterExpiry[" + V7Snap(wFoe) + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterExpiry[" + V7Seat(ctx, foe) + "]"
            + " countersBefore[" + c0 + "] countersAfterPlay[" + cAfterPlay + "] countersAfterExpiry[" + cAfterEnd + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── ATOM_SAU44：SAU44 Disruption Blades（两行 untilEndOfTurn，ta10 己方督军+全部非残骸部队；row0 melee+1 全体 → row1 同池当前带 Destroyer/frenzied(680) 者再 melee+2）──────
    // 见证（全部真卡真手牌自然上场）：SAU18 Skorpekh Destroyer（Infantry，静态 Destroyer/Remnant/Flank；baseline atk5 rng0 armour0 hp4/4，当前非残骸）→ 唯一 Destroyer；
    //   AM12 Flamer Trooper（普通 Infantry）、SW5 Hunting Wolf（普通 Beast）、ASH68 Night Spinner（普通 Vehicle）→ 均非 Destroyer；再加己方督军 ASH1（非 Destroyer）。
    // 期望 AFTER_PLAY：playCode=0、真扣 3 费（RaiseEnergy 20 → SAU18 4 → AM12 3 → SW5 1 → ASH68 7 后 cast 前 5 → cast 后 2；以日志 e0→eAfter 为准）、手牌 −1；SAU18 Attack 5→8（row0 +1 后再 +2；TempBuffs=2：stat attack=1 + stat attack=2，均 own<me>·tow<me>·myNext0·oppNext0；无新 traitRecs）；
    //   ASH1 2→3、AM12 2→3、SW5 2→3、ASH68 2→3（各只 +1，各 TempBuffs=1 attack=1）；所有目标 Ranged/Armour/Health/stomp 等关键词不变、无新 traitRecs；
    //   计数增量 executions+1 steps+2 buffed+6（row0 5 个目标 + row1 仅 Destroyer 1 个）applied+0 stunned+0 declined+0 drift+0。
    // 期望 AFTER_ENDTURN（SimulateEndTurn + Pump）：ctx.Active=foe、turn+1；五个己方目标 Attack 全精确回基线（SAU18 8→5，其余回原值）、TempBuffs 全 0、traitRecs 全 0；敌方不变；计数保持 exec1 steps2 buffed6。
    //   ⚠️ 真实 Player 的敌方是 GOF 督军卡组：`foeDestroyerCount` 预期 0 ⇒ 「敌方 Destroyer 不被选」在真 Player 无该见证（仅 Editor B498 覆盖），这里只证明实际在场的敌方督军/部队未被改。
    static IEnumerator RunAtomV7Sau44(BattleDriver drv)
    {
        string fx = "ATOM_SAU44"; string cardId = "SAU44";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null"));
        L(fx + " planReadOnly: " + AtomV7Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V7Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V7Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V7Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真实见证（费用 4+3+1+7=15；RaiseEnergy 20 足够再付 SAU44 3 费）
        var vDes = new V7Unit { Id = "SAU18" };
        var vInf = new V7Unit { Id = "AM12" };
        var vBeast = new V7Unit { Id = "SW5" };
        var vVeh = new V7Unit { Id = "ASH68" };
        yield return V7PlayUnit(drv, fx, "Destroyer", "SAU18", vDes);
        if (vDes.U == null || vDes.Slot < 0) { E(fx + ": witness SAU18 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SAU18 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V7PlayUnit(drv, fx, "InfantryNormal", "AM12", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness AM12 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after AM12 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V7PlayUnit(drv, fx, "BeastNormal", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": witness SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V7PlayUnit(drv, fx, "VehicleNormal", "ASH68", vVeh);
        if (vVeh.U == null || vVeh.Slot < 0) { E(fx + ": witness ASH68 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        // ② 出战术前基线 + Destroyer 当前态诊断（只读 Has/KwValue）
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int friendlyTargets = 0;
        for (int s = 0; s < BoardSpec.Size; s++) { var b = ctx.Players[me].Board[s]; if (b != null && b.IsAlive && !b.IsRemnant) friendlyTargets++; }
        int friendlyDestroyers = V7CountDestroyers(ctx, me); int foeDestroyers = V7CountDestroyers(ctx, foe);
        L(fx + " destroyerProbe: friendlyTargets(row0池)=N" + friendlyTargets + " friendlyDestroyers(row1池)=D" + friendlyDestroyers + " expectedBuffed=" + (friendlyTargets + friendlyDestroyers) + " foeDestroyers=" + foeDestroyers + " SAU18_hasDestroyer=" + vDes.U.Has("destroyer") + " SAU18_hasFrenzied=" + vDes.U.Has("frenzied") + " SAU18_isRemnantState=" + vDes.U.IsRemnant);
        string myBl = V7Snap(wMy), foeBl = V7Snap(wFoe);
        string desBl = V7Snap(vDes.U), amBl = V7Snap(vInf.U), swBl = V7Snap(vBeast.U), ashBl = V7Snap(vVeh.U);
        string foeBoardBl = V7Seat(ctx, foe);
        L(fx + " baselineBeforeCast: myWarlord[" + myBl + "] destroyer[" + desBl + "] infantry[" + amBl + "] beast[" + swBl + "] vehicle[" + ashBl + "]");
        L(fx + " baselineBeforeCastOthers: foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ③ 真手牌真战术 SAU44（targeted=0：Editor 自然口径 targetSlot=-1）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=" + c.Targeted + ") countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfterPlay = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + c0 + "] countersAfter[" + cAfterPlay + "]");
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " myWarlord[" + V7Snap(wMy) + "]");
        L(fx + "_BEFORE_EXPIRY_UNITS destroyer[" + V7Snap(vDes.U) + "] infantry[" + V7Snap(vInf.U) + "] beast[" + V7Snap(vBeast.U) + "] vehicle[" + V7Snap(vVeh.U) + "]");
        L(fx + "_BEFORE_EXPIRY_OTHERS foeWarlord[" + V7Snap(wFoe) + "] foeBoard[" + V7Seat(ctx, foe) + "]");
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after play turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续结束回合，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0)); yield break; }
        // ④ 真结束我方回合 + 排空动作队列（两行限时攻击同时到期）
        V7FinishOwnTurn(drv);
        string cAfterEnd = AtomCounters();
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw + " counters[" + cAfterEnd + "]");
        L(fx + "_AFTER_ENDTURN_STATE myWarlord[" + V7Snap(wMy) + "] destroyer[" + V7Snap(vDes.U) + "] infantry[" + V7Snap(vInf.U) + "] beast[" + V7Snap(vBeast.U) + "] vehicle[" + V7Snap(vVeh.U) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterEndTurn:" + V7Board(ctx));
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targeted=" + c.Targeted + " expectedTargets=N" + friendlyTargets + "(row0 all)+D" + friendlyDestroyers + "(row1 destroyer) expectedBuffed=" + (friendlyTargets + friendlyDestroyers)
            + " myWarlordBefore[" + myBl + "] myWarlordAfterExpiry[" + V7Snap(wMy) + "]"
            + " destroyerBefore[" + desBl + "] destroyerAfterExpiry[" + V7Snap(vDes.U) + "]"
            + " infantryBefore[" + amBl + "] infantryAfterExpiry[" + V7Snap(vInf.U) + "]"
            + " beastBefore[" + swBl + "] beastAfterExpiry[" + V7Snap(vBeast.U) + "]"
            + " vehicleBefore[" + ashBl + "] vehicleAfterExpiry[" + V7Snap(vVeh.U) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfterExpiry[" + V7Snap(wFoe) + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterExpiry[" + V7Seat(ctx, foe) + "] foeDestroyersBefore=" + foeDestroyers + " foeDestroyersAfterExpiry=" + V7CountDestroyers(ctx, foe)
            + " countersBefore[" + c0 + "] countersAfterPlay[" + cAfterPlay + "] countersAfterExpiry[" + cAfterEnd + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── ATOM_TAU43：TAU43 For The Greater Good（两行 untilPlayerTurnStart，ta30 chosen 同一目标；row0 vanguard(980)+1 → row1 armour+3）──────────────
    // 见证：AM13 Ogryn（真卡真手牌自然上场；真实静态 Vanguard 1、Armour 0、Attack4/Ranged3/Health4/4，无其它触发）。点定它 = drv.SimulatePlay(idx, 其实际槽位)。
    // 期望 AFTER_PLAY：playCode=0、真扣 2 费（RaiseEnergy 20 → AM13 3 后 cast 前 17 → cast 后 15；以日志 e0→eAfter 为准）、手牌 −1；目标 Attack4/Ranged3/Health4/4 不变、Armour 0→3；vanguard KwValue 1→2（静态1层+限时1层），
    //   traitRecs：原0 → 1 条 `vanguard:v1·bt3·t2·extr0·perm0·W2=1`（timingBits2=untilPlayerTurnStart）；TempBuffs=2：
    //   `vanguard=1·kw·own<me>·tow<me>·myNext1·oppNext0·rec(vanguard,t2,v1)` + `armour=3·stat·own<me>·tow<me>·myNext1·oppNext0`；
    //   己方督军/敌方督军/敌方部队不变；计数增量 exec+1 steps+2 buffed+2 applied0 stunned0 declined0 drift0。atomEvents 3条：step0 AddTrait vanguard / step1 AddStats armour / 汇总 buffHits=2。
    // 期望 AFTER_ENDTURN（自己回合结束+对手回合已开始）：仍 Armour3、vanguard KwValue2、记录1条 t2、TempBuffs2、Attack4/Ranged3 不变、计数不变（不提前到期）。
    // 期望 AFTER_NEXT_OWN_TURN（SimulateAiTurn 真打完对手回合 → 回到我方 BeginTurn，施放者=我方）：Armour 0、vanguard KwValue 1（只剩静态层）、traitRecs 0、TempBuffs 0、
    //   Attack4/Ranged3 回原值。⚠️ 对手 AI 可能真攻击该单位：Health 若因此下降属战斗伤害不回滚（如实打印）；若目标被 AI 打死则打印 _NOT_HIT_TARGET_DEAD，重跑换局。
    static IEnumerator RunAtomV7Tau43(BattleDriver drv)
    {
        string fx = "ATOM_TAU43"; string cardId = "TAU43";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null"));
        L(fx + " planReadOnly: " + AtomV7Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V7Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V7Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V7Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌真卡 AM13 Ogryn（3 费）自然上场作 chosen
        var vTgt = new V7Unit { Id = "AM13" };
        yield return V7PlayUnit(drv, fx, "ChosenOgryn", "AM13", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness AM13 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after AM13 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string myBl = V7Snap(wMy), foeBl = V7Snap(wFoe), tgtBl = V7Snap(vTgt.U);
        string foeBoardBl = V7Seat(ctx, foe);
        L(fx + " baselineBeforeCast: targetSlot=" + vTgt.Slot + " target[" + tgtBl + "] myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ② 真手牌真战术 TAU43（targeted=1：targetSlot=chosen 实际槽位；旧正文 PickSide=own ⇒ chosen=我方 Board[slot]）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + vTgt.Slot + " countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, vTgt.Slot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfterPlay = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string tgtAfterPlay = V7Snap(vTgt.U);
        string myAfterPlay = V7Snap(wMy); string foeAfterPlay = V7Snap(wFoe);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + vTgt.Slot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[vTgt.Slot], vTgt.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + c0 + "] countersAfter[" + cAfterPlay + "]");
        L(fx + "_AFTER_PLAY_STATE target[" + tgtAfterPlay + "] myWarlord[" + myAfterPlay + "] foeWarlord[" + foeAfterPlay + "]");
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " target[" + tgtAfterPlay + "] myWarlord[" + myAfterPlay + "] foeWarlord[" + foeAfterPlay + "] counters[" + cAfterPlay + "]");
        L(fx + " boardBeforeExpiry:" + V7Board(ctx));
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after play turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续结束回合，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0)); yield break; }
        // ③ 真结束我方回合 + Pump：untilPlayerTurnStart 此时【不该】到期
        V7FinishOwnTurn(drv);
        string cAfterEnd = AtomCounters();
        string tgtAfterEnd = V7Snap(vTgt.U);
        bool aliveAtEnd = V7StillThere(ctx, me, vTgt);
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw + " targetStillAtSlotAlive=" + aliveAtEnd + " counters[" + cAfterEnd + "]");
        L(fx + "_AFTER_ENDTURN_STATE target[" + tgtAfterEnd + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterEndTurn:" + V7Board(ctx));
        if (ctx.IsOver) { E(fx + ": battle over at own end turn ⇒ 无法过对手回合，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0)); yield break; }
        // ④ 真对手回合（SimulateAiTurn）→ 回到我方下一回合开始（SettleLocalTurnStart：ResetClock 配对 + 等 1.8s + Pump）→ 此时才撤
        yield return V7AdvanceThroughOpponentTurn(drv);
        string cAfterNext = AtomCounters();
        bool aliveAtNext = V7StillThere(ctx, me, vTgt);
        string tgtAfterNext = V7Snap(vTgt.U);
        L(fx + "_AFTER_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " targetSlot=" + vTgt.Slot + " targetStillAtSlotAlive=" + aliveAtNext + " counters[" + cAfterNext + "]");
        L(fx + "_AFTER_NEXT_OWN_TURN_STATE target[" + tgtAfterNext + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterNextOwnTurn:" + V7Board(ctx));
        if (!aliveAtNext) E(fx + "_NOT_HIT_TARGET_DEAD: 对手 AI 回合后 AM13 不在场或已死（alive=" + aliveAtNext + " hp=" + vTgt.U.Health + "/" + vTgt.U.MaxHealth + "）⇒ 本轮无法据此判到期读数，请重跑换局；AFTER_ENDTURN 的快照仍有效。");
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + vTgt.Slot + " targeted=" + c.Targeted + " aliveAtEnd=" + aliveAtEnd + " aliveAtNextOwnTurn=" + aliveAtNext
            + " targetBefore[" + tgtBl + "] targetAfterPlay[" + tgtAfterPlay + "] targetAfterOwnEndTurn[" + tgtAfterEnd + "] targetAfterNextOwnTurn[" + tgtAfterNext + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfterPlay[" + myAfterPlay + "] myWarlordAfterExpiry[" + V7Snap(wMy) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfterPlay[" + foeAfterPlay + "] foeWarlordAfterExpiry[" + V7Snap(wFoe) + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterExpiry[" + V7Seat(ctx, foe) + "]"
            + " countersBefore[" + c0 + "] countersAfterPlay[" + cAfterPlay + "] countersAfterOwnEndTurn[" + cAfterEnd + "] countersAfterExpiry[" + cAfterNext + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── ATOM_E01：e01e8e933ad574b44bce5473ae486667 Rites of Penance（两行 untilPlayerTurnStart，ta30 chosen 同一目标；row0 melee+3/ranged+3 → row1 invulnerable(310)+1）──────────
    // 见证：ASH68 Night Spinner（真卡真手牌自然上场；真实 Vehicle，baseline Attack2/Ranged6/Armour0/Health8/8，无 invulnerable）。点定它 = drv.SimulatePlay(idx, 其实际槽位)。
    // 期望 AFTER_PLAY：playCode=0、真扣 2 费（RaiseEnergy 20 → ASH68 7 后 cast 前 13 → cast 后 11；以日志 e0→eAfter 为准）、手牌 −1；目标 Attack 2→5、RangedAttack 6→9、Armour 0→0、Health 8/8 不变；invulnerable KwValue 0→1；
    //   traitRecs：原0 → 1 条 `invulnerable:v1·bt3·t2·extr0·perm0·W2=1`；TempBuffs=3：`attack=3·stat·own<me>·tow<me>·myNext1·oppNext0` +
    //   `ranged=3·stat·own<me>·tow<me>·myNext1·oppNext0` + `invulnerable=1·kw·own<me>·tow<me>·myNext1·oppNext0·rec(invulnerable,t2,v1)`；
    //   己方督军/敌方督军/敌方部队不变；计数增量 exec+1 steps+2 buffed+2 applied0 stunned0 declined0 drift0。atomEvents 3条：step0 AddStats melee+3/ranged+3 / step1 AddTrait invulnerable / 汇总 buffHits=2。
    // 期望 AFTER_ENDTURN（自己回合结束+对手回合已开始）：仍 Attack5/Ranged9、invulnerable KwValue1、记录1条 t2、TempBuffs3、Armour0/Health8/8 不变、计数不变（不提前到期）。
    // 期望 AFTER_NEXT_OWN_TURN（真对手回合过完 → 回到我方 BeginTurn）：Attack 回原值、RangedAttack 回原值、Armour/Health 不变；invulnerable KwValue 0（关键词摘除）、traitRecs 0、TempBuffs 0。
    //   ⚠️ 对手 AI 可能真攻击：invulnerable 在对手回合仍生效预期可挡伤害，但若 AI 有穿伤/强行消灭致 HP 变化或死亡，如实打印；目标不在/已死则 _NOT_HIT_TARGET_DEAD，重跑换局。
    static IEnumerator RunAtomV7E01(BattleDriver drv)
    {
        string fx = "ATOM_E01"; string cardId = "e01e8e933ad574b44bce5473ae486667";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null"));
        L(fx + " planReadOnly: " + AtomV7Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V7Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V7Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V7Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌真卡 ASH68 Night Spinner（7 费 Vehicle）自然上场作 chosen
        var vTgt = new V7Unit { Id = "ASH68" };
        yield return V7PlayUnit(drv, fx, "ChosenVehicle", "ASH68", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness ASH68 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string myBl = V7Snap(wMy), foeBl = V7Snap(wFoe), tgtBl = V7Snap(vTgt.U);
        string foeBoardBl = V7Seat(ctx, foe);
        L(fx + " baselineBeforeCast: targetSlot=" + vTgt.Slot + " target[" + tgtBl + "] myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ② 真手牌真战术 e01 Rites of Penance（targeted=1：targetSlot=chosen 实际槽位；旧正文 PickSide=own ⇒ chosen=我方 Board[slot]）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + vTgt.Slot + " countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, vTgt.Slot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfterPlay = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string tgtAfterPlay = V7Snap(vTgt.U);
        string myAfterPlay = V7Snap(wMy); string foeAfterPlay = V7Snap(wFoe);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + vTgt.Slot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[vTgt.Slot], vTgt.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + c0 + "] countersAfter[" + cAfterPlay + "]");
        L(fx + "_AFTER_PLAY_STATE target[" + tgtAfterPlay + "] myWarlord[" + myAfterPlay + "] foeWarlord[" + foeAfterPlay + "]");
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " target[" + tgtAfterPlay + "] myWarlord[" + myAfterPlay + "] foeWarlord[" + foeAfterPlay + "] counters[" + cAfterPlay + "]");
        L(fx + " boardBeforeExpiry:" + V7Board(ctx));
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after play turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续结束回合，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0)); yield break; }
        // ③ 真结束我方回合 + Pump：untilPlayerTurnStart 此时【不该】到期
        V7FinishOwnTurn(drv);
        string cAfterEnd = AtomCounters();
        string tgtAfterEnd = V7Snap(vTgt.U);
        bool aliveAtEnd = V7StillThere(ctx, me, vTgt);
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw + " targetStillAtSlotAlive=" + aliveAtEnd + " counters[" + cAfterEnd + "]");
        L(fx + "_AFTER_ENDTURN_STATE target[" + tgtAfterEnd + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterEndTurn:" + V7Board(ctx));
        if (ctx.IsOver) { E(fx + ": battle over at own end turn ⇒ 无法过对手回合，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0)); yield break; }
        // ④ 真对手回合（SimulateAiTurn）→ 回到我方下一回合开始（SettleLocalTurnStart）→ 此时才撤
        yield return V7AdvanceThroughOpponentTurn(drv);
        string cAfterNext = AtomCounters();
        bool aliveAtNext = V7StillThere(ctx, me, vTgt);
        string tgtAfterNext = V7Snap(vTgt.U);
        L(fx + "_AFTER_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " targetSlot=" + vTgt.Slot + " targetStillAtSlotAlive=" + aliveAtNext + " counters[" + cAfterNext + "]");
        L(fx + "_AFTER_NEXT_OWN_TURN_STATE target[" + tgtAfterNext + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterNextOwnTurn:" + V7Board(ctx));
        if (!aliveAtNext) E(fx + "_NOT_HIT_TARGET_DEAD: 对手 AI 回合后 ASH68 不在场或已死（alive=" + aliveAtNext + " hp=" + vTgt.U.Health + "/" + vTgt.U.MaxHealth + "）⇒ 本轮无法据此判到期读数，请重跑换局；AFTER_ENDTURN 的快照仍有效。");
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + vTgt.Slot + " targeted=" + c.Targeted + " aliveAtEnd=" + aliveAtEnd + " aliveAtNextOwnTurn=" + aliveAtNext
            + " targetBefore[" + tgtBl + "] targetAfterPlay[" + tgtAfterPlay + "] targetAfterOwnEndTurn[" + tgtAfterEnd + "] targetAfterNextOwnTurn[" + tgtAfterNext + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfterPlay[" + myAfterPlay + "] myWarlordAfterExpiry[" + V7Snap(wMy) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfterPlay[" + foeAfterPlay + "] foeWarlordAfterExpiry[" + V7Snap(wFoe) + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterPlay[" + V7Seat(ctx, foe) + "]"
            + " countersBefore[" + c0 + "] countersAfterPlay[" + cAfterPlay + "] countersAfterOwnEndTurn[" + cAfterEnd + "] countersAfterExpiry[" + cAfterNext + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── ATOM_GOF101：GOF101 Da Old Ways（混合到期；targeted=1；两行都是 ta90 只点验 chosen 自身，一次施放只作用被点定的那一个单位）────────────────────
    //   row0 = untilEndOfTurn AddStats ta90_friendly_hero_minions_trait1240：仅当 chosen 当前【已有】stomp(1240) → melee+2 限时；
    //   row1 = 永久 AddTrait ta90_friendly_hero_minions_trait1240_exclude：仅当 chosen 当前【没有】stomp → 得 stomp(1240) 永久（timingBits0、无 TempBuff、攻击不变）。
    //   ⇒ 两行对同一 chosen 互斥；要同时看到两种结果必须两次施放、各点定一个单位（不是一张牌给两人）。
    // 见证：GOF82 Beast Snagga Nob（真卡真手牌自然上场；Infantry，静态 Stomp→Has/KwValue 1、traitRecs0；baseline Attack4/Ranged2/Armour0/Health4/4）；
    //       TAU23 Breacher Shas'ui（真卡真手牌自然上场；Infantry，无 stomp；baseline Attack5/Ranged5/Armour0/Health6/6）。
    // 期望 AFTER_CAST1（点定 GOF82 的实际槽位）：playCode1=0、真扣 2 费（RaiseEnergy 20 → GOF82 3 → TAU23 5 后 cast1 前 12 → cast1 后 10，cast2 前 10 → cast2 后 8；以日志 energyBefore/After 为准）；GOF82 Attack 4→6（只 +2）、Ranged2/Armour0/Health 不变、stomp KwValue 仍1、
    //   traitRecs 仍0（不重复挂、不加记录）、TempBuffs=1 `attack=2·stat·own<me>·tow<me>·myNext0·oppNext0`；TAU23 完全不变；计数 exec1 steps2 buffed1；
    //   atomEvents：step0 `[AddStats]·GOF101·step0 … ta90_friendly_hero_minions_trait1240 · untilEndOfTurn … melee+2 … 生效 1/1 … Attack 4→6 … TempBuffs 0→1 ✓`；
    //              step1 `[AddTrait]·GOF101·step1 … ta90_friendly_hero_minions_trait1240_exclude · permanent … stomp(1240) … 生效 0/0 个目标（目标表为空）`；汇总 `buffHits=1`。
    // 期望 AFTER_CAST2（点定 TAU23 的实际槽位）：playCode2=0；TAU23 Attack5/Ranged5/Armour0/Health6/6 全不变、stomp KwValue 0→1、traitRecs 0→1 条 `stomp:v1·bt3·t0·extr0·perm0·W2=1`（永久 timingBits0）、TempBuffs 仍0（永久不建 TempBuff）；
    //   GOF82 保持 cast1 后的限时状态；计数累计 exec2 steps4 buffed2（本cast +1）；atomEvents：step0 `[AddStats]·GOF101·step0 … 生效 0/0 个目标（目标表为空）`；
    //              step1 `[AddTrait]·GOF101·step1 … ta90_friendly_hero_minions_trait1240_exclude · permanent … stomp(1240) traitValue=0（写入层数 1）… KwValue 0→1，记录 0→1 · 新挂 · 永久无TempBuff ✓ 生效 1/1`；汇总 `buffHits=1`（本cast）。
    // 期望 AFTER_ENDTURN（SimulateEndTurn+Pump 真到期）：ctx.Active=foe；GOF82 Attack 6→4 回基线、TempBuffs 1→0，stomp 仍 KwValue1、traitRecs0（静态词保留）；
    //   TAU23 Attack 仍5（从未被 row0 改）、stomp 仍 KwValue1、traitRecs 仍1条 t0、TempBuffs0（永久不随回合末撤）；计数保持 exec2 steps4 buffed2。
    // 期望 AFTER_NEXT_OWN_TURN（真对手回合过完 → 我方 BeginTurn）：TAU23 若仍存活 Attack5/stomp1/记录1条 t0/TempBuffs0 全保持；GOF82 的限时攻击早已回滚且不会复燃（存活则 Attack4、stomp1、Temp0）。
    //   ⚠️ 对手 AI 可能真攻击/打死我方单位：TAU23 若已死打印 `ATOM_GOF101_NOT_HIT_TARGET2_DEAD`（永久见证失效，重跑换局）；GOF82 若已死仅 `ATOM_GOF101_NOTE_TARGET1_DEAD`（其回滚已在 AFTER_ENDTURN 读到，不用于证明永久）。
    static IEnumerator RunAtomV7Gof101(BattleDriver drv)
    {
        string fx = "ATOM_GOF101"; string cardId = "GOF101";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null"));
        L(fx + " planReadOnly: " + AtomV7Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V7Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V7Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V7Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出两个真实见证（费用 3+5=8；RaiseEnergy 20 足够再付两张 GOF101 各 2）
        var vStomp = new V7Unit { Id = "GOF82" };
        var vPlain = new V7Unit { Id = "TAU23" };
        yield return V7PlayUnit(drv, fx, "StaticStompGOF82", "GOF82", vStomp);
        if (vStomp.U == null || vStomp.Slot < 0) { E(fx + ": witness GOF82 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after GOF82 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V7PlayUnit(drv, fx, "NoStompInfantryTAU23", "TAU23", vPlain);
        if (vPlain.U == null || vPlain.Slot < 0) { E(fx + ": witness TAU23 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after TAU23 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string myBl = V7Snap(wMy), foeBl = V7Snap(wFoe), gofBl = V7Snap(vStomp.U), tauBl = V7Snap(vPlain.U);
        string foeBoardBl = V7Seat(ctx, foe);
        L(fx + " baselineBeforeCast1: target1Slot=" + vStomp.Slot + " target1(GOF82 staticStomp)[" + gofBl + "] target2Slot=" + vPlain.Slot + " target2(TAU23 noStomp)[" + tauBl + "]");
        L(fx + " baselineBeforeCast1Others: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ② Cast#1：真手牌 GOF101 点定 GOF82（静态已有 stomp → 只 row0 限时 +2）
        var inst1 = AddToHand(ctx, me, c);
        int idx1 = HandIndexOf(ctx, me, inst1);
        int evCast1 = ctx.Events.Count;
        string cB1 = AtomCounters();
        int eB1 = ctx.Players[me].Energy; int hB1 = ctx.Players[me].Hand.Count;
        L(fx + " playCast1: card=" + cardId + " handIdx=" + idx1 + " handCount=" + hB1 + " energyBefore=" + eB1 + " targetSlot=" + vStomp.Slot + " (chosen=GOF82 hasStomp current=" + vStomp.U.Has("stomp") + ") countersBefore[" + cB1 + "]");
        int code1 = drv.SimulatePlay(idx1, vStomp.Slot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cA1 = AtomCounters();
        int eA1 = ctx.Players[me].Energy; int hA1 = ctx.Players[me].Hand.Count;
        string gofAfter1 = V7Snap(vStomp.U); string tauAfter1 = V7Snap(vPlain.U);
        int evCast2 = ctx.Events.Count;
        L(fx + "_AFTER_CAST1 playCode1=" + code1 + " energy=" + eB1 + "→" + eA1 + " handCount=" + hB1 + "→" + hA1 + " targetSlot=" + vStomp.Slot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[vStomp.Slot], vStomp.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + cB1 + "] countersAfter[" + cA1 + "]");
        L(fx + "_AFTER_CAST1_STATE target1(GOF82)[" + gofAfter1 + "] target2(TAU23 untouched)[" + tauAfter1 + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " atomEventsAfterCast1:" + AtomEngineEvents(ctx, evCast1));
        if (ctx.IsOver || ctx.Active != me || code1 != RuleCodes.OK) { E(fx + ": after cast1 code1=" + code1 + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再进行 cast2，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1)); yield break; }
        // ③ Cast#2：同回合再打第二张真 GOF101 手牌，点定 TAU23（当前无 stomp → 只 row1 永久 grant）
        var inst2 = AddToHand(ctx, me, c);
        int idx2 = HandIndexOf(ctx, me, inst2);
        string cB2 = AtomCounters();
        int eB2 = ctx.Players[me].Energy; int hB2 = ctx.Players[me].Hand.Count;
        L(fx + " playCast2: card=" + cardId + " handIdx=" + idx2 + " handCount=" + hB2 + " energyBefore=" + eB2 + " targetSlot=" + vPlain.Slot + " (chosen=TAU23 hasStomp current=" + vPlain.U.Has("stomp") + ") countersBefore[" + cB2 + "]");
        int code2 = drv.SimulatePlay(idx2, vPlain.Slot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cA2 = AtomCounters();
        int eA2 = ctx.Players[me].Energy; int hA2 = ctx.Players[me].Hand.Count;
        string gofAfter2 = V7Snap(vStomp.U); string tauAfter2 = V7Snap(vPlain.U);
        string myAfterCast2 = V7Snap(wMy); string foeAfterCast2 = V7Snap(wFoe);
        L(fx + "_AFTER_CAST2 playCode2=" + code2 + " energy=" + eB2 + "→" + eA2 + " handCount=" + hB2 + "→" + hA2 + " targetSlot=" + vPlain.Slot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[vPlain.Slot], vPlain.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + cB2 + "] countersAfter[" + cA2 + "]");
        L(fx + "_AFTER_CAST2_STATE target1(GOF82)[" + gofAfter2 + "] target2(TAU23)[" + tauAfter2 + "] myWarlord[" + myAfterCast2 + "] foeWarlord[" + foeAfterCast2 + "]");
        L(fx + " atomEventsAfterCast2:" + AtomEngineEvents(ctx, evCast2));
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " target1(GOF82)[" + gofAfter2 + "] target2(TAU23)[" + tauAfter2 + "] myWarlord[" + myAfterCast2 + "] foeWarlord[" + foeAfterCast2 + "] counters[" + cA2 + "]");
        L(fx + " boardBeforeExpiry:" + V7Board(ctx));
        if (ctx.IsOver || ctx.Active != me || code2 != RuleCodes.OK) { E(fx + ": after cast2 code2=" + code2 + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续到到期观察，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1)); yield break; }
        // ④ 真结束我方回合 + Pump：GOF82 的 untilEndOfTurn +2 撤；TAU23 的永久 stomp 记录不撤
        V7FinishOwnTurn(drv);
        string cAfterEnd = AtomCounters();
        string gofAfterEnd = V7Snap(vStomp.U); string tauAfterEnd = V7Snap(vPlain.U);
        bool alive1End = V7StillThere(ctx, me, vStomp); bool alive2End = V7StillThere(ctx, me, vPlain);
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw + " target1StillAtSlotAlive=" + alive1End + " target2StillAtSlotAlive=" + alive2End + " counters[" + cAfterEnd + "]");
        L(fx + "_AFTER_ENDTURN_STATE target1(GOF82)[" + gofAfterEnd + "] target2(TAU23)[" + tauAfterEnd + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterEndTurn:" + V7Board(ctx));
        if (ctx.IsOver) { E(fx + ": battle over at own end turn ⇒ 无法过对手回合，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1)); yield break; }
        // ⑤ 真对手回合（SimulateAiTurn）→ 回到我方下一回合开始（SettleLocalTurnStart）→ 永久 stomp 应仍在
        yield return V7AdvanceThroughOpponentTurn(drv);
        string cAfterNext = AtomCounters();
        bool alive1Next = V7StillThere(ctx, me, vStomp); bool alive2Next = V7StillThere(ctx, me, vPlain);
        string gofAfterNext = V7Snap(vStomp.U); string tauAfterNext = V7Snap(vPlain.U);
        L(fx + "_AFTER_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " target1Slot=" + vStomp.Slot + " target1StillAtSlotAlive=" + alive1Next + " target2Slot=" + vPlain.Slot + " target2StillAtSlotAlive=" + alive2Next + " counters[" + cAfterNext + "]");
        L(fx + "_AFTER_NEXT_OWN_TURN_STATE target1(GOF82)[" + gofAfterNext + "] target2(TAU23)[" + tauAfterNext + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterNextOwnTurn:" + V7Board(ctx));
        if (!alive1Next) L(fx + "_NOTE_TARGET1_DEAD: GOF82 在对手回合后不在场或已死（alive=" + alive1Next + " hp=" + vStomp.U.Health + "/" + vStomp.U.MaxHealth + "）⇒ 其计时回滚以 _AFTER_ENDTURN 为准；永久见证看 target2 TAU23。");
        if (!alive2Next) E(fx + "_NOT_HIT_TARGET2_DEAD: 对手 AI 回合后 TAU23 不在场或已死（alive=" + alive2Next + " hp=" + vPlain.U.Health + "/" + vPlain.U.MaxHealth + "）⇒ 永久 stomp 过回合的见证失效，请重跑换局；_AFTER_ENDTURN 快照仍有效。");
        L(fx + "_RESULT card=" + cardId + " playCode1=" + code1 + " playCode2=" + code2 + " energy=" + eB1 + "→" + eA1 + "→" + eA2 + " handCount=" + hB1 + "→" + hA1 + "→" + hA2 + " targeted=" + c.Targeted + " casts=2(each chosen-only ta90)" + " target1Slot=" + vStomp.Slot + " target2Slot=" + vPlain.Slot + " alive1AtEnd=" + alive1End + " alive1AtNextOwnTurn=" + alive1Next + " alive2AtEnd=" + alive2End + " alive2AtNextOwnTurn=" + alive2Next
            + " target1Before[" + gofBl + "] target1AfterCast1[" + gofAfter1 + "] target1AfterCast2[" + gofAfter2 + "] target1AfterOwnEndTurn[" + gofAfterEnd + "] target1AfterNextOwnTurn[" + gofAfterNext + "]"
            + " target2Before[" + tauBl + "] target2AfterCast1[" + tauAfter1 + "] target2AfterCast2[" + tauAfter2 + "] target2AfterOwnEndTurn[" + tauAfterEnd + "] target2AfterNextOwnTurn[" + tauAfterNext + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfterCast2[" + myAfterCast2 + "] myWarlordAfterExpiry[" + V7Snap(wMy) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfterCast2[" + foeAfterCast2 + "] foeWarlordAfterExpiry[" + V7Snap(wFoe) + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterCast2[" + V7Seat(ctx, foe) + "]"
            + " countersBeforeCast1[" + cB1 + "] countersAfterCast1[" + cA1 + "] countersBeforeCast2[" + cB2 + "] countersAfterCast2[" + cA2 + "] countersAfterOwnEndTurn[" + cAfterEnd + "] countersAfterExpiry[" + cAfterNext + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1));
        L(fx + " events:" + EventsSince(ctx, evCast1));
    }

    // ── ATOM_TAU74：TAU74 Thundering Rampage（混合到期；targeted=1；row0 ta30 chosen 限时 melee+3；row1 ta90 只点验 chosen 自身是否友方非残骸 Infantry(kw5) → 永久 flank(460)）──────
    //   ⚠️ 原版/实现口径：row1 是 ta90（targetCard 先入池再公共筛选）⇒ 只有被点定的 chosen 若为友方非残骸 Infantry 才得 flank；不是在场的所有步兵各得 flank。
    //   为同时正向观测两行与排除边界，本场景同回合两次真出牌：
    //     见证 V = ASH68 Night Spinner（真卡 Vehicle，非 Infantry；baseline Attack2/Ranged6/Armour0/Health8/8，无 flank）；
    //     见证 I = TAU23 Breacher Shas'ui（真卡 Infantry，无 flank；baseline Attack5/Ranged5/Armour0/Health6/6）；
    //     旁观 B = AM12 Flamer Trooper（真卡 Infantry，无 flank；baseline Attack2/Ranged3/Armour0/Health3/3；始终不被点定）。
    // 期望 AFTER_CAST1（点定 V=ASH68 的实际槽位）：playCode1=0；V Attack 2→5（只 row0 +3 限时）、Ranged6/Armour0/Health8/8 不变、flank KwValue 仍0、traitRecs 仍0、TempBuffs=1 `attack=3·stat·own<me>·tow<me>·myNext0·oppNext0`；
    //   row1 对 Vehicle 不命中（0/0）。I、B、己方督军、敌方全文不变。计数 exec1 steps2 buffed1。
    //   atomEvents：step0 `[AddStats]·TAU74·step0 … ta30_chosen · untilEndOfTurn … melee+3 … 生效 1/1 … Attack 2→5 … TempBuffs 0→1 ✓`；
    //              step1 `[AddTrait]·TAU74·step1 … ta90_friendly_minions_kw5 · permanent … flank(460) … 生效 0/0 个目标（目标表为空）`；汇总 buffHits=1。
    // 期望 AFTER_CAST2（点定 I=TAU23 的实际槽位）：playCode2=0；I Attack 5→8（row0 +3 限时）、Ranged5/Armour0/Health6/6 不变；flank KwValue 0→1；traitRecs 0→1 条 `flank:v1·bt3·t0·extr0·perm0·W2=1`（永久 timingBits0）；
    //   TempBuffs=1 `attack=3·stat·own<me>·tow<me>·myNext0·oppNext0`（永久 flank 不建 TempBuff、无关键词 TempBuff）；本cast buffed+2，累计 exec2 steps4 buffed3；
    //   V 保持 cast1 后限时 +3；旁观 B 仍 Attack2/flank0/traitRecs0/TempBuffs0（证明不是群体步兵光环）。atomEvents cast2：step0 命中 I +3；step1 `flank(460) … KwValue 0→1，记录 0→1 · 新挂 · 永久无TempBuff ✓ 生效 1/1`；汇总 buffHits=2。
    // 期望 AFTER_ENDTURN（SimulateEndTurn+Pump）：ctx.Active=foe；V Attack 5→2 回基线、TempBuffs→0、flank仍0；I Attack 8→5 回基线、TempBuffs→0，但 flank 仍 KwValue1、traitRecs 仍1条 t0（同一目标上「限时攻击撤、永久 flank 留」）；
    //   B 不变；计数保持 exec2 steps4 buffed3、declined0、Drift0。
    // 期望 AFTER_NEXT_OWN_TURN（真对手回合过完 → 我方 BeginTurn）：I 若存活 Attack 仍基线5、flank 仍1、记录1条 t0、TempBuffs0（永久不随回合撤）；V 若存活 Attack2、flank0、Temp0。
    //   ⚠️ 对手 AI 可能真攻击：主要永久见证 I(TAU23) 若已死打印 `ATOM_TAU74_NOT_HIT_TARGET2_DEAD`（重跑换局）；V 若已死仅 `ATOM_TAU74_NOTE_TARGET1_DEAD`（其回滚已在 AFTER_ENDTURN 读到）；B 若已死仅备注。
    static IEnumerator RunAtomV7Tau74(BattleDriver drv)
    {
        string fx = "ATOM_TAU74"; string cardId = "TAU74";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null"));
        L(fx + " planReadOnly: " + AtomV7Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V7Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V7Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V7Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真卡见证（费用 7+5+3=15；RaiseEnergy 20 足够再付两张 TAU74 各 2）
        var vVeh = new V7Unit { Id = "ASH68" };
        var vInf = new V7Unit { Id = "TAU23" };
        var vBy = new V7Unit { Id = "AM12" };
        yield return V7PlayUnit(drv, fx, "VehicleNonInfantryASH68", "ASH68", vVeh);
        if (vVeh.U == null || vVeh.Slot < 0) { E(fx + ": witness ASH68 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V7PlayUnit(drv, fx, "InfantryChosenTAU23", "TAU23", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness TAU23 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after TAU23 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V7PlayUnit(drv, fx, "InfantryBystanderAM12", "AM12", vBy);
        if (vBy.U == null || vBy.Slot < 0) { E(fx + ": witness AM12 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after AM12 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string myBl = V7Snap(wMy), foeBl = V7Snap(wFoe), vBl = V7Snap(vVeh.U), iBl = V7Snap(vInf.U), bBl = V7Snap(vBy.U);
        string foeBoardBl = V7Seat(ctx, foe);
        L(fx + " baselineBeforeCast1: target1Slot=" + vVeh.Slot + " target1(ASH68 Vehicle)[" + vBl + "] target2Slot=" + vInf.Slot + " target2(TAU23 Infantry)[" + iBl + "] bystanderSlot=" + vBy.Slot + " bystander(AM12 Infantry)[" + bBl + "]");
        L(fx + " baselineBeforeCast1Others: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ② Cast#1：真手牌 TAU74 点定 V=ASH68（Vehicle ⇒ row1 不命中，只 row0 限时 +3）
        var inst1 = AddToHand(ctx, me, c);
        int idx1 = HandIndexOf(ctx, me, inst1);
        int evCast1 = ctx.Events.Count;
        string cB1 = AtomCounters();
        int eB1 = ctx.Players[me].Energy; int hB1 = ctx.Players[me].Hand.Count;
        L(fx + " playCast1: card=" + cardId + " handIdx=" + idx1 + " handCount=" + hB1 + " energyBefore=" + eB1 + " targetSlot=" + vVeh.Slot + " (chosen=ASH68 Vehicle) countersBefore[" + cB1 + "]");
        int code1 = drv.SimulatePlay(idx1, vVeh.Slot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cA1 = AtomCounters();
        int eA1 = ctx.Players[me].Energy; int hA1 = ctx.Players[me].Hand.Count;
        string vAfter1 = V7Snap(vVeh.U); string iAfter1 = V7Snap(vInf.U); string bAfter1 = V7Snap(vBy.U);
        int evCast2 = ctx.Events.Count;
        L(fx + "_AFTER_CAST1 playCode1=" + code1 + " energy=" + eB1 + "→" + eA1 + " handCount=" + hB1 + "→" + hA1 + " targetSlot=" + vVeh.Slot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[vVeh.Slot], vVeh.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + cB1 + "] countersAfter[" + cA1 + "]");
        L(fx + "_AFTER_CAST1_STATE target1(ASH68 Vehicle)[" + vAfter1 + "] target2(TAU23 Infantry untouched)[" + iAfter1 + "] bystander(AM12 Infantry untouched)[" + bAfter1 + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " atomEventsAfterCast1:" + AtomEngineEvents(ctx, evCast1));
        if (ctx.IsOver || ctx.Active != me || code1 != RuleCodes.OK) { E(fx + ": after cast1 code1=" + code1 + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再进行 cast2，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1)); yield break; }
        // ③ Cast#2：同回合再打第二张真 TAU74 手牌，点定 I=TAU23（Infantry ⇒ row0 +3 限时 + row1 永久 flank）
        var inst2 = AddToHand(ctx, me, c);
        int idx2 = HandIndexOf(ctx, me, inst2);
        string cB2 = AtomCounters();
        int eB2 = ctx.Players[me].Energy; int hB2 = ctx.Players[me].Hand.Count;
        L(fx + " playCast2: card=" + cardId + " handIdx=" + idx2 + " handCount=" + hB2 + " energyBefore=" + eB2 + " targetSlot=" + vInf.Slot + " (chosen=TAU23 Infantry) countersBefore[" + cB2 + "]");
        int code2 = drv.SimulatePlay(idx2, vInf.Slot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cA2 = AtomCounters();
        int eA2 = ctx.Players[me].Energy; int hA2 = ctx.Players[me].Hand.Count;
        string vAfter2 = V7Snap(vVeh.U); string iAfter2 = V7Snap(vInf.U); string bAfter2 = V7Snap(vBy.U);
        string myAfterCast2 = V7Snap(wMy); string foeAfterCast2 = V7Snap(wFoe);
        L(fx + "_AFTER_CAST2 playCode2=" + code2 + " energy=" + eB2 + "→" + eA2 + " handCount=" + hB2 + "→" + hA2 + " targetSlot=" + vInf.Slot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[vInf.Slot], vInf.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + cB2 + "] countersAfter[" + cA2 + "]");
        L(fx + "_AFTER_CAST2_STATE target1(ASH68 Vehicle)[" + vAfter2 + "] target2(TAU23 Infantry)[" + iAfter2 + "] bystander(AM12 Infantry)[" + bAfter2 + "] myWarlord[" + myAfterCast2 + "] foeWarlord[" + foeAfterCast2 + "]");
        L(fx + " atomEventsAfterCast2:" + AtomEngineEvents(ctx, evCast2));
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " target1(ASH68)[" + vAfter2 + "] target2(TAU23)[" + iAfter2 + "] bystander(AM12)[" + bAfter2 + "] myWarlord[" + myAfterCast2 + "] foeWarlord[" + foeAfterCast2 + "] counters[" + cA2 + "]");
        L(fx + " boardBeforeExpiry:" + V7Board(ctx));
        if (ctx.IsOver || ctx.Active != me || code2 != RuleCodes.OK) { E(fx + ": after cast2 code2=" + code2 + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续到到期观察，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1)); yield break; }
        // ④ 真结束我方回合 + Pump：两张的限时 +3 全撤；TAU23 的永久 flank 记录不撤
        V7FinishOwnTurn(drv);
        string cAfterEnd = AtomCounters();
        string vAfterEnd = V7Snap(vVeh.U); string iAfterEnd = V7Snap(vInf.U); string bAfterEnd = V7Snap(vBy.U);
        bool aliveVEnd = V7StillThere(ctx, me, vVeh); bool aliveIEnd = V7StillThere(ctx, me, vInf); bool aliveBEnd = V7StillThere(ctx, me, vBy);
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " pendingTurnDraw=" + ctx.PendingTurnDraw + " target1StillAtSlotAlive=" + aliveVEnd + " target2StillAtSlotAlive=" + aliveIEnd + " bystanderStillAtSlotAlive=" + aliveBEnd + " counters[" + cAfterEnd + "]");
        L(fx + "_AFTER_ENDTURN_STATE target1(ASH68)[" + vAfterEnd + "] target2(TAU23)[" + iAfterEnd + "] bystander(AM12)[" + bAfterEnd + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterEndTurn:" + V7Board(ctx));
        if (ctx.IsOver) { E(fx + ": battle over at own end turn ⇒ 无法过对手回合，如实记录"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1)); yield break; }
        // ⑤ 真对手回合（SimulateAiTurn）→ 回到我方下一回合开始（SettleLocalTurnStart）→ 永久 flank 应仍在
        yield return V7AdvanceThroughOpponentTurn(drv);
        string cAfterNext = AtomCounters();
        bool aliveVNext = V7StillThere(ctx, me, vVeh); bool aliveINext = V7StillThere(ctx, me, vInf); bool aliveBNext = V7StillThere(ctx, me, vBy);
        string vAfterNext = V7Snap(vVeh.U); string iAfterNext = V7Snap(vInf.U); string bAfterNext = V7Snap(vBy.U);
        L(fx + "_AFTER_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " target1Slot=" + vVeh.Slot + " target1StillAtSlotAlive=" + aliveVNext + " target2Slot=" + vInf.Slot + " target2StillAtSlotAlive=" + aliveINext + " bystanderSlot=" + vBy.Slot + " bystanderStillAtSlotAlive=" + aliveBNext + " counters[" + cAfterNext + "]");
        L(fx + "_AFTER_NEXT_OWN_TURN_STATE target1(ASH68)[" + vAfterNext + "] target2(TAU23)[" + iAfterNext + "] bystander(AM12)[" + bAfterNext + "] myWarlord[" + V7Snap(wMy) + "] foeWarlord[" + V7Snap(wFoe) + "]");
        L(fx + " boardAfterNextOwnTurn:" + V7Board(ctx));
        if (!aliveVNext) L(fx + "_NOTE_TARGET1_DEAD: ASH68 在对手回合后不在场或已死（alive=" + aliveVNext + " hp=" + vVeh.U.Health + "/" + vVeh.U.MaxHealth + "）⇒ 其计时回滚以 _AFTER_ENDTURN 为准；永久见证看 target2 TAU23。");
        if (!aliveINext) E(fx + "_NOT_HIT_TARGET2_DEAD: 对手 AI 回合后 TAU23 不在场或已死（alive=" + aliveINext + " hp=" + vInf.U.Health + "/" + vInf.U.MaxHealth + "）⇒ 永久 flank 过回合的见证失效，请重跑换局；_AFTER_ENDTURN 快照仍有效。");
        if (!aliveBNext) L(fx + "_NOTE_BYSTANDER_DEAD: 旁观 AM12 在对手回合后已不在场/已死（alive=" + aliveBNext + "）⇒ 其读数以 _AFTER_ENDTURN 为准，不影响两目标结论。");
        L(fx + "_RESULT card=" + cardId + " playCode1=" + code1 + " playCode2=" + code2 + " energy=" + eB1 + "→" + eA1 + "→" + eA2 + " handCount=" + hB1 + "→" + hA1 + "→" + hA2 + " targeted=" + c.Targeted + " casts=2(first Vehicle->row0 only; second Infantry->row0+row1)" + " target1Slot=" + vVeh.Slot + " target2Slot=" + vInf.Slot + " bystanderSlot=" + vBy.Slot
            + " aliveAtEnd[v/i/b]=" + (aliveVEnd ? 1 : 0) + "/" + (aliveIEnd ? 1 : 0) + "/" + (aliveBEnd ? 1 : 0) + " aliveAtNextOwnTurn[v/i/b]=" + (aliveVNext ? 1 : 0) + "/" + (aliveINext ? 1 : 0) + "/" + (aliveBNext ? 1 : 0)
            + " target1VehicleBefore[" + vBl + "] target1AfterCast1[" + vAfter1 + "] target1AfterCast2[" + vAfter2 + "] target1AfterOwnEndTurn[" + vAfterEnd + "] target1AfterNextOwnTurn[" + vAfterNext + "]"
            + " target2InfantryBefore[" + iBl + "] target2AfterCast1[" + iAfter1 + "] target2AfterCast2[" + iAfter2 + "] target2AfterOwnEndTurn[" + iAfterEnd + "] target2AfterNextOwnTurn[" + iAfterNext + "]"
            + " bystanderInfantryBefore[" + bBl + "] bystanderAfterCast1[" + bAfter1 + "] bystanderAfterCast2[" + bAfter2 + "] bystanderAfterOwnEndTurn[" + bAfterEnd + "] bystanderAfterNextOwnTurn[" + bAfterNext + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfterCast2[" + myAfterCast2 + "] myWarlordAfterExpiry[" + V7Snap(wMy) + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfterCast2[" + foeAfterCast2 + "] foeWarlordAfterExpiry[" + V7Snap(wFoe) + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterCast2[" + V7Seat(ctx, foe) + "]"
            + " countersBeforeCast1[" + cB1 + "] countersAfterCast1[" + cA1 + "] countersBeforeCast2[" + cB2 + "] countersAfterCast2[" + cA2 + "] countersAfterOwnEndTurn[" + cAfterEnd + "] countersAfterExpiry[" + cAfterNext + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1));
        L(fx + " events:" + EventsSince(ctx, evCast1));
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话496 · 第二棒 · 原子引擎 v6（lane `tactic_body_buffonly`，纯增益战术永久 AddStats/AddTrait；六卡十二行）定向动态证据
    //  · 只读：RuleCore.StructuredAtom*ForTest 计数/快照（StructuredAtomBuffOnlySnapshotForTest / StructuredAtomOwnsBuffOnlyTacticForTest）、
    //    UnitState 公开字段（Attack/RangedAttack/Armor/Health/MaxHealth/IsAlive/IsRemnant/Has/KwValue/TempBuffs/TraitEffects）、ctx.Events 原文。
    //    ⛔ 不直接调任何 TryExecute*ForTest、不写假状态、不伪造日志。
    //  · 唯一「写」= 与其他原子夹具同口径的夹具测试注入：AddToHand(CardDatabase.Load/FindById 的真 CardDef) + RaiseEnergy(20)；
    //    出牌 = BattleDriver.SimulatePlay（LocalAct → RuleCore.PlayCard 自然产品入口）；出牌后只 RuleCore.PumpActionQueues + 等真实时间。
    //  · v6 六卡均为一次性永久增益（AddTrait 永久 = timingBits 0 / TbPerm：不建 TempBuff、不随回合撤；AddStats 永久直接入属性）：
    //    本批场景**不结束回合、不调用 SimulateAiTurn** ⇒ 无到期步骤、无对手 AI 随机性；六卡本身 0 RNG（每行 maxTargets=0 不掷骰）。
    //  · ⚠️⚠️ ATOM_GOF72 仅引擎层（engine_layer_only=1）：GOF72 旧正文被解析为 chooseone/PickTarget=null，真实 UI 选靶另有缺陷/修复线；
    //    本场景走 drv.SimulatePlay(idx, 己方实际占用槽) 直达 RuleCore.PlayCard，把 targetSlot 当 chosen 交给原子执行体 ⇒
    //    只证明「引擎层按 truth 对 chosen 分流正确」，⛔ 绝不能当 GOF72 真实选靶/UI 层证据；真实两段式 UI 链由主对话另加场景验证。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static readonly string[] V6Kws = new string[] { "concussive", "stealth", "shield", "bloodthirst", "blast", "vanguard", "invulnerable", "stomp", "flank", "destroyer", "frenzied" };

    /// <summary>v6 见证单位只读快照：四维数值 + alive/remnant/stun/isStunned/hasShield + 相关关键词 KwValue（含 v6 新词 concussive/stealth/bloodthirst/shield）+ TempBuffs/TraitEffects 明细。
    /// 其中 TempBuffs/TraitEffects 的序列化复用既有只读工具 V7Temps/V7Recs（纯 UnitState 字段读取，不依赖 lane）。</summary>
    static string V6Snap(UnitState u)
    {
        if (u == null) return "unit=null";
        var kw = new StringBuilder();
        for (int i = 0; i < V6Kws.Length; i++)
        {
            if (i > 0) kw.Append(' ');
            string k = V6Kws[i];
            kw.Append(k).Append('=').Append(u.KwValue(k));
        }
        return "id=" + (u.Card != null ? u.Card.Id : "?") + " name=" + (u.Name ?? "?") + " hp=" + u.Health + "/" + u.MaxHealth
             + " atk=" + u.Attack + " rng=" + u.RangedAttack + " armour=" + u.Armor + " alive=" + (u.IsAlive ? 1 : 0) + " remnant=" + (u.IsRemnant ? 1 : 0)
             + " stun=" + (u.Has("stun") ? 1 : 0) + " isStunned=" + (u.IsStunned ? 1 : 0) + " hasShield=" + (u.HasShield ? 1 : 0)
             + " kw[" + kw + "] " + V7Temps(u) + " " + V7Recs(u);
    }

    static string V6Seat(BattleContext ctx, int seat)
    {
        if (ctx == null || ctx.Players == null || seat < 0 || seat > 1) return " (bad seat)";
        var sb = new StringBuilder();
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[seat].Board[s];
            if (u == null) continue;
            sb.Append(" [p").Append(seat).Append("s").Append(s).Append(' ').Append(V6Snap(u)).Append(']');
        }
        return sb.Length == 0 ? " (none)" : sb.ToString();
    }

    static string V6Board(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++) sb.Append(V6Seat(ctx, p));
        return sb.Length == 0 ? " (none)" : sb.ToString();
    }

    /// <summary>v6 只读计划快照（不执行、不计数）：v6 专属谓词/快照 + v7/v4/v2 旧面为空 + 逐步 kinds/shape/stat 增量/trait 号与值/休眠增量/到期编码/amounts。</summary>
    static string AtomV6Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        var generic = RuleCore.StructuredAtomSnapshotForTest(c);
        var timed = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
        string plan = s == null ? "null"
            : "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0])
              + "/stepTraits=" + string.Join(",", s.StepTraits ?? new int[0]) + "/stepTraitValues=" + string.Join(",", s.StepTraitValues ?? new int[0])
              + "/dormantMelee=" + string.Join(",", s.StepDormantMelee ?? new int[0]) + "/dormantRanged=" + string.Join(",", s.StepDormantRanged ?? new int[0])
              + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0]);
        return "ownsBuffOnlyTactic(v6)=" + RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) + " ownsTimedBuffTactic(v7)=" + RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)
             + " ownsBuffOthers(v4)=" + RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) + " ownsTacticBody(v2)=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c)
             + " cardTargeted=" + c.Targeted + " v6Snapshots=" + (snaps != null ? snaps.Length : -1) + " timedSnapshots=" + (timed != null ? timed.Length : -1)
             + " genericSnapshots=" + (generic != null ? generic.Length : -1) + " snapshot=[" + plan + "]";
    }

    /// <summary>v6 见证前置：真手牌注入一张真 CardDef 部队 → drv.SimulatePlay(idx,0) 自然上场 → Pump+等1.2s → 只读回填 sink（sink 复用 V7Unit 纯数据载体：Id/U/Slot/Code；不改 v7 任何 helper）。</summary>
    static IEnumerator V6PlayUnit(BattleDriver drv, string fx, string tag, string unitId, V7Unit sink)
    {
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (sink != null) { sink.Id = unitId; sink.U = null; sink.Slot = -1; sink.Code = -999; }
        if (ctx == null || ctx.IsOver) { E(fx + " unitPlay[" + tag + "]: battle over/null ctx before " + unitId); yield break; }
        if (ctx.Active != me) { E(fx + " unitPlay[" + tag + "]: active=" + ctx.Active + " != my=" + me + " before " + unitId + " ⇒ 不出牌"); yield break; }
        var def = FindCard(unitId);
        if (def == null) { E(fx + " unitPlay[" + tag + "]: CardDatabase 找不到 " + unitId); yield break; }
        string why5 = null, why10 = null;
        bool? kw5 = def.IsKeyword(5, out why5);
        bool? kw10 = def.IsKeyword(10, out why10);
        int evU = ctx.Events.Count;
        string cP0 = AtomCounters();
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int e0 = ctx.Players[me].Energy;
        L(fx + " unitPlay[" + tag + "] def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " targeted=" + def.Targeted
            + " attack=" + def.Attack + " health=" + def.Health + " rangedAttack=" + def.RangedAttack + " armourFromPool=" + def.ArmourFromPool + " armourFromKeywords=" + def.ArmourFromKeywords + " subtype=" + (def.Subtype ?? "null")
            + " IsKeyword(5)=" + (kw5.HasValue ? kw5.Value.ToString() : "unknown") + " why5=" + (why5 ?? "") + " IsKeyword(10)=" + (kw10.HasValue ? kw10.Value.ToString() : "unknown") + " why10=" + (why10 ?? ""));
        L(fx + " unitPlay[" + tag + "]: card=" + unitId + " handIdx=" + idx + " handCount=" + ctx.Players[me].Hand.Count + " energyBefore=" + e0 + " countersBefore[" + cP0 + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var u = FindOnBoard(ctx, me, unitId);
        int slot = SlotOf(ctx, me, u);
        if (sink != null) { sink.U = u; sink.Slot = slot; sink.Code = code; }
        L(fx + "_UNIT_PLAYED[" + tag + "] card=" + unitId + " playCode=" + code + " landedSlot=" + slot + " onBoard=" + (u != null) + " alive=" + (u != null && u.IsAlive)
            + " energyBefore=" + e0 + " energyAfter=" + ctx.Players[me].Energy + " handCount=" + ctx.Players[me].Hand.Count
            + " countersBefore[" + cP0 + "] countersAfter[" + AtomCounters() + "] self[" + V6Snap(u) + "]");
        L(fx + " atomEventsAfterUnit[" + tag + "]:" + AtomEngineEvents(ctx, evU) + " (expect none: real unit " + unitId + " is not an atom tactic)");
        if (code != RuleCodes.OK || u == null || slot < 0) E(fx + " unitPlay[" + tag + "]: " + unitId + " 未成功落到我方场上 (playCode=" + code + " slot=" + slot + ") ⇒ 后续按实际读数如实记录");
    }

    // ── ATOM_AM45：AM45 Thunderous Charge（2 费，targeted=1；[T30 近战+2/远程+2 → T30 Trait 930 concussive（行内休眠 melee+2/ranged+2 ⛔不施加）]，两条均永久）──────────────
    // 见证（真卡真手牌自然上场）：点定目标 ASH62 Dire Avenger（Infantry kw5，raw 费4 atk2/rng4/arm0/hp4，静态 Waystone/Shuriken 2、无 concussive）；
    //   旁观 SW5 Hunting Wolf（Beast kw35，费1，raw 2/0/0/2，无 concussive；未被点定 ⇒ 应完全不变）。
    // 期望 AFTER_PLAY：playCode=0、真扣 2 费（RaiseEnergy 20 → ASH62 4 → SW5 1 后 cast 前 15 → cast 后 13；以日志 e0→eAfter 为准）、手牌 −1；
    //   ASH62 **Attack 2→4、RangedAttack 4→6**（各只 +2；第 2 行休眠 +2 ⛔不施加 ⇒ 不是 +4 / +4）；Armour 0→0、Health 4/4 不变；
    //   **concussive KwValue 0→1**、traitRecs 0→1 条 `concussive:v1·bt3·t0·extr0·perm0·W2=1`（永久 timingBits0）、**TempBuffs 0**；其它 kw 原值不变（blast0/vanguard0/stealth0/shield0/bloodthirst0；hasShield 0）；
    //   旁观 SW5、己方督军、敌方督军、敌部队全文不变；计数增量 **executions+1 steps+2 buffed+2** applied+0 stunned+0 declined+0 drift+0。
    //   atomEvents 期望恰 3 条：`原子引擎[AddStats]·AM45·step0 … ta30_chosen … melee+2 ranged+2 … 生效 1/1 个目标：#0 Dire Avenger(slot=N) Attack 2→4 RangedAttack 4→6 Armour 0→0 Health 4/4→4/4 ✓`；
    //   `原子引擎[AddTrait]·AM45·step1 … 永久 addTrait(3) concussive(930) traitValue=0（写入层数 1）· 休眠属性 melee+2 ranged+2 仅入闸/投影、⛔不施加 … 生效 1/1 … KwValue 0→1，记录 0→1 · 新挂 ✓`；汇总 `原子引擎[AddStats+AddTrait]·AM45·tactic：…（buffHits=2）`。
    //   注：旧错键 `concussion` 不应出现；本 lane 不建 TempBuff（永久）。真实卡面值若与 raw 不同，一律按 before→after 增量判（+2/+2、+1 条记录）。
    static IEnumerator RunAtomV6Am45(BattleDriver drv)
    {
        string fx = "ATOM_AM45"; string cardId = "AM45";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null") + " desc=" + (c.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV6Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V6Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真卡见证（费用 4+1=5；RaiseEnergy 到 20 足够再付 AM45 2 费）
        var vTgt = new V7Unit { Id = "ASH62" };
        var vBy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "TargetInfantryASH62", "ASH62", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderBeastSW5", "SW5", vBy);
        if (vBy.U == null || vBy.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        // ② 出战术前基线（真 Player 实收，不硬编码）+ 现场取目标实际槽位
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int tgtSlot = SlotOf(ctx, me, vTgt.U);
        if (tgtSlot < 0 || tgtSlot == BoardSpec.WarlordSlot) { E(fx + ": 目标 ASH62 当前不在有效部队槽 (slot=" + tgtSlot + ") ⇒ 如实中止"); yield break; }
        string tgtBl = V6Snap(vTgt.U), byBl = V6Snap(vBy.U), myBl = V6Snap(wMy), foeBl = V6Snap(wFoe);
        string foeBoardBl = V6Seat(ctx, foe);
        L(fx + " baselineBeforeCast: targetSlot=" + tgtSlot + " target(ASH62 Infantry)[" + tgtBl + "] bystander(SW5 Beast)[" + byBl + "]");
        L(fx + " baselineBeforeCastOthers: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ③ 真手牌真战术 AM45（targeted=1：targetSlot=目标实际槽位；旧正文 PickSide=own ⇒ chosen=我方 Board[slot]）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + tgtSlot + " (chosen=ASH62 at own Board[slot]) countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, tgtSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfter = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string tgtAfter = V6Snap(vTgt.U), byAfter = V6Snap(vBy.U), myAfter = V6Snap(wMy), foeAfter = V6Snap(wFoe);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + tgtSlot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[tgtSlot], vTgt.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + c0 + "] countersAfter[" + cAfter + "]");
        L(fx + "_AFTER_PLAY_STATE target[" + tgtAfter + "] bystander[" + byAfter + "] myWarlord[" + myAfter + "] foeWarlord[" + foeAfter + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targeted=" + c.Targeted + " expectedTargets=1 targetSlot=" + tgtSlot
            + " targetBefore[" + tgtBl + "] targetAfter[" + tgtAfter + "]"
            + " bystanderBefore[" + byBl + "] bystanderAfter[" + byAfter + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + myAfter + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + foeAfter + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfter[" + V6Seat(ctx, foe) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + cAfter + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── ATOM_UM33：UM33 Pariah Vanguard（1 费，targeted=1；[T30 近战+2 → T30 Trait 980 vanguard（行内休眠 melee+2 ⛔不施加）]，两条均永久）──────────────
    // 见证（真卡真手牌自然上场）：点定目标 BL2 Black Legionary（Infantry kw5，raw 费2 atk3/rng3/arm0/hp2，无任何静态关键词/描述 ⇒ 无静态 vanguard）；
    //   旁观 SW5 Hunting Wolf（Beast kw35，费1，2/0/0/2；未被点定 ⇒ 应完全不变）。
    // 期望 AFTER_PLAY：playCode=0、真扣 1 费（RaiseEnergy 20 → BL2 2 → SW5 1 后 cast 前 17 → cast 后 16；以日志 e0→eAfter 为准）、手牌 −1；
    //   BL2 **Attack 3→5**（只 +2；第 2 行休眠 melee+2 ⛔不施加 ⇒ 不是 +4）、**RangedAttack 3→3 不变**、Armour 0→0、Health 2/2 不变；
    //   **vanguard KwValue 0→1**、traitRecs 0→1 条 `vanguard:v1·bt3·t0·extr0·perm0·W2=1`、TempBuffs 0；其它 kw 全 0 不变；
    //   旁观 SW5、己方督军、敌方督军、敌部队全文不变；计数增量 **executions+1 steps+2 buffed+2** applied+0 stunned+0 declined+0 drift+0。
    //   atomEvents 期望恰 3 条：`原子引擎[AddStats]·UM33·step0 … ta30_chosen … melee+2 ranged+0 armour+0 health+0 … 生效 1/1 个目标：#0 Black Legionary(slot=N) Attack 3→5 RangedAttack 3→3 Armour 0→0 Health 2/2→2/2 ✓`；
    //   `原子引擎[AddTrait]·UM33·step1 … 永久 addTrait(3) vanguard(980) traitValue=0（写入层数 1）· 休眠属性 melee+2 ranged+0 仅入闸/投影、⛔不施加 … 生效 1/1 … KwValue 0→1，记录 0→1 · 新挂 ✓`；汇总 `原子引擎[AddStats+AddTrait]·UM33·tactic：…（buffHits=2）`。
    //   注：真实卡面值若与 raw 不同，一律按 before→after 增量判（Attack +2、Ranged 不变、vanguard +1 条记录）。
    static IEnumerator RunAtomV6Um33(BattleDriver drv)
    {
        string fx = "ATOM_UM33"; string cardId = "UM33";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null") + " desc=" + (c.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV6Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V6Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真卡见证（费用 2+1=3；RaiseEnergy 到 20 足够再付 UM33 1 费）
        var vTgt = new V7Unit { Id = "BL2" };
        var vBy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "TargetInfantryBL2", "BL2", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness BL2 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after BL2 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderBeastSW5", "SW5", vBy);
        if (vBy.U == null || vBy.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        // ② 出战术前基线 + 现场取目标实际槽位
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int tgtSlot = SlotOf(ctx, me, vTgt.U);
        if (tgtSlot < 0 || tgtSlot == BoardSpec.WarlordSlot) { E(fx + ": 目标 BL2 当前不在有效部队槽 (slot=" + tgtSlot + ") ⇒ 如实中止"); yield break; }
        string tgtBl = V6Snap(vTgt.U), byBl = V6Snap(vBy.U), myBl = V6Snap(wMy), foeBl = V6Snap(wFoe);
        string foeBoardBl = V6Seat(ctx, foe);
        L(fx + " baselineBeforeCast: targetSlot=" + tgtSlot + " target(BL2 Infantry)[" + tgtBl + "] bystander(SW5 Beast)[" + byBl + "]");
        L(fx + " baselineBeforeCastOthers: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ③ 真手牌真战术 UM33（targeted=1：targetSlot=目标实际槽位；旧正文 PickSide=own ⇒ chosen=我方 Board[slot]）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + tgtSlot + " (chosen=BL2 at own Board[slot]) countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, tgtSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfter = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string tgtAfter = V6Snap(vTgt.U), byAfter = V6Snap(vBy.U), myAfter = V6Snap(wMy), foeAfter = V6Snap(wFoe);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + tgtSlot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[tgtSlot], vTgt.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + c0 + "] countersAfter[" + cAfter + "]");
        L(fx + "_AFTER_PLAY_STATE target[" + tgtAfter + "] bystander[" + byAfter + "] myWarlord[" + myAfter + "] foeWarlord[" + foeAfter + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targeted=" + c.Targeted + " expectedTargets=1 targetSlot=" + tgtSlot
            + " targetBefore[" + tgtBl + "] targetAfter[" + tgtAfter + "]"
            + " bystanderBefore[" + byBl + "] bystanderAfter[" + byAfter + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + myAfter + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + foeAfter + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfter[" + V6Seat(ctx, foe) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + cAfter + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── ATOM_SOR40：SOR40 Inspiring Oratory（2 费，targeted=1；[T30 Trait 80 shield → T30 Trait 980 vanguard]，两条均永久，纯 trait 不改属性）──────────────
    // 见证（真卡真手牌自然上场）：点定目标 AM12 Flamer Trooper（Infantry kw5，raw 费3 atk2/rng3/arm0/hp3，静态 Blast 1/Duty；无 shield、无 vanguard）；
    //   旁观 SW5 Hunting Wolf（Beast，费1，2/0/0/2；未被点定 ⇒ 不应得 shield/vanguard）。
    // 期望 AFTER_PLAY：playCode=0、真扣 2 费（RaiseEnergy 20 → AM12 3 → SW5 1 后 cast 前 16 → cast 后 14；以日志 e0→eAfter 为准）、手牌 −1；
    //   AM12 **四属性完全不变**（Attack 2→2、RangedAttack 3→3、Armour 0→0、Health 3/3→3/3）；静态 blast KwValue 1→1 不变；
    //   **shield KwValue 0→1、vanguard KwValue 0→1**；hasShield 0→1；traitRecs 0→2 条按行序 `shield:v1·bt3·t0·extr0·perm0·W2=1;vanguard:v1·bt3·t0·extr0·perm0·W2=1`（各恰 1 条、永久 timingBits0）；**TempBuffs 0**；
    //   旁观 SW5（shield0/vanguard0/traitRecs0）、己方督军、敌方督军、敌部队全文不变；计数增量 **executions+1 steps+2 buffed+2** applied+0 stunned+0 declined+0 drift+0。
    //   atomEvents 期望恰 3 条：`原子引擎[AddTrait]·SOR40·step0 … 永久 addTrait(3) shield(80) traitValue=0（写入层数 1）· 休眠属性 melee+0 ranged+0 … ⇒ 生效 1/1 个目标：#0 Flamer Trooper(slot=N) shield(80) traitValue=0 写入层数 1：KwValue 0→1，记录 0→1 · 新挂 ✓`；
    //   `原子引擎[AddTrait]·SOR40·step1 … vanguard(980) traitValue=0（写入层数 1）… 生效 1/1 … KwValue 0→1，记录 0→1 · 新挂 ✓`；汇总 `原子引擎[AddTrait+AddTrait]·SOR40·tactic：…（buffHits=2）`。
    static IEnumerator RunAtomV6Sor40(BattleDriver drv)
    {
        string fx = "ATOM_SOR40"; string cardId = "SOR40";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null") + " desc=" + (c.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV6Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V6Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真卡见证（费用 3+1=4；RaiseEnergy 到 20 足够再付 SOR40 2 费）
        var vTgt = new V7Unit { Id = "AM12" };
        var vBy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "TargetInfantryAM12", "AM12", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness AM12 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after AM12 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderBeastSW5", "SW5", vBy);
        if (vBy.U == null || vBy.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        // ② 出战术前基线 + 现场取目标实际槽位
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int tgtSlot = SlotOf(ctx, me, vTgt.U);
        if (tgtSlot < 0 || tgtSlot == BoardSpec.WarlordSlot) { E(fx + ": 目标 AM12 当前不在有效部队槽 (slot=" + tgtSlot + ") ⇒ 如实中止"); yield break; }
        string tgtBl = V6Snap(vTgt.U), byBl = V6Snap(vBy.U), myBl = V6Snap(wMy), foeBl = V6Snap(wFoe);
        string foeBoardBl = V6Seat(ctx, foe);
        L(fx + " baselineBeforeCast: targetSlot=" + tgtSlot + " target(AM12 Infantry)[" + tgtBl + "] bystander(SW5 Beast)[" + byBl + "]");
        L(fx + " baselineBeforeCastOthers: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ③ 真手牌真战术 SOR40（targeted=1：targetSlot=目标实际槽位；旧正文 PickSide=own ⇒ chosen=我方 Board[slot]）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + tgtSlot + " (chosen=AM12 at own Board[slot]) countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, tgtSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfter = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string tgtAfter = V6Snap(vTgt.U), byAfter = V6Snap(vBy.U), myAfter = V6Snap(wMy), foeAfter = V6Snap(wFoe);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + tgtSlot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[tgtSlot], vTgt.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + c0 + "] countersAfter[" + cAfter + "]");
        L(fx + "_AFTER_PLAY_STATE target[" + tgtAfter + "] bystander[" + byAfter + "] myWarlord[" + myAfter + "] foeWarlord[" + foeAfter + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targeted=" + c.Targeted + " expectedTargets=1 targetSlot=" + tgtSlot
            + " targetBefore[" + tgtBl + "] targetAfter[" + tgtAfter + "]"
            + " bystanderBefore[" + byBl + "] bystanderAfter[" + byAfter + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + myAfter + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + foeAfter + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfter[" + V6Seat(ctx, foe) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + cAfter + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── ATOM_TAU73：TAU73 Hidden Hunters（2 费，targeted=0；[ta10 友方非残骸 Infantry(kw5) 部队 melee+1 → 同池 permanent AddTrait 70 stealth]）──────────────
    // 见证（全部真卡真手牌自然上场）：
    //   友方步兵目标（raw keyword=5 ⇒ ta10 池内）：A=ASH62 Dire Avenger（raw 2/4/0/4，静态 Waystone/Shuriken 2，无 stealth）；
    //     B=AM12 Flamer Trooper（raw 2/3/0/3，静态 Blast 1，无 stealth）；C=BL2 Black Legionary（raw 3/3/0/2，无任何静态关键词/描述，无 stealth）。
    //   友方非步兵旁观（应完全不变）：V=ASH81 Bright Lance Vyper（Vehicle kw10，raw 2/4/0/5，Flying）；K=SW5 Hunting Wolf（Beast kw35，raw 2/0/0/2，Ferocity）。
    //   另有己方督军（Hero，ta10 includeHero=0 ⇒ 不在池）、敌方督军/敌方在场部队（非友方 ⇒ 不在池）作旁观。
    // 期望 AFTER_PLAY：playCode=0、真扣 2 费（RaiseEnergy 20 → ASH62 4 → AM12 3 → BL2 2 → ASH81 4 → SW5 1 后 cast 前 6 → cast 后 4；以日志 e0→eAfter 为准）、手牌 −1；
    //   A Attack 2→3、B Attack 2→3、C Attack 3→4（各只 +1；RangedAttack/Armour/Health 不变）；三名步兵各 **stealth KwValue 0→1**、各 traitRecs 0→1 条 `stealth:v1·bt3·t0·extr0·perm0·W2=1`、TempBuffs 0；
    //   AM12 静态 blast KwValue 1→1 保留；非步兵 V/K、己方督军、敌方督军、敌部队全文不变（V/K Attack 不变、stealth 仍 0、traitRecs 仍 0）；
    //   计数增量 **executions+1 steps+2 buffed=2×N**（N=现场 expectedTargetsProbe 数出的合格友方步兵数，预期 3 ⇒ buffed=6）applied+0 stunned+0 declined+0 drift+0。
    //   atomEvents 期望恰 3 条：`原子引擎[AddStats]·TAU73·step0 … ta10_friendly_minions_kw5 · 永久 addStats 固定值 fold=1）melee+1 ranged+0 armour+0 health+0 ⇒ 生效 N/N 个目标：#… Attack a→a+1 … ✓`；
    //   `原子引擎[AddTrait]·TAU73·step1 … 永久 addTrait(3) stealth(70) traitValue=0（写入层数 1）· 休眠属性 melee+0 ranged+0 … ⇒ 生效 N/N 个目标：#… KwValue 0→1，记录 0→1 · 新挂 ✓`；汇总 `原子引擎[AddStats+AddTrait]·TAU73·tactic：…（buffHits=2N）`。
    //   注：targeted=0 ⇒ 自然口径 targetSlot=-1（无点定目标，ta10 自动取全体合格者）；目标顺序按波3 PlayOrder（棋盘格先、督军后），以日志实际顺序为准。
    //   若 Player 实收卡面/body 静态值与 raw 不同，按 before→after 增量判（每名目标 Attack +1、stealth +1 条记录；旁观 0 变化）；敌方若先行已在场，其快照在 foeBoardBeforeCast/After 中全文对照，应零变化。
    static IEnumerator RunAtomV6Tau73(BattleDriver drv)
    {
        string fx = "ATOM_TAU73"; string cardId = "TAU73";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null") + " desc=" + (c.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV6Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V6Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真卡见证（费用 4+3+2+4+1=14；RaiseEnergy 到 20 足够再付 TAU73 2 费）
        var vInfA = new V7Unit { Id = "ASH62" };
        var vInfB = new V7Unit { Id = "AM12" };
        var vInfC = new V7Unit { Id = "BL2" };
        var vVehBy = new V7Unit { Id = "ASH81" };
        var vBeastBy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "InfantryTargetA_ASH62", "ASH62", vInfA);
        if (vInfA.U == null || vInfA.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "InfantryTargetB_AM12", "AM12", vInfB);
        if (vInfB.U == null || vInfB.Slot < 0) { E(fx + ": witness AM12 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after AM12 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "InfantryTargetC_BL2", "BL2", vInfC);
        if (vInfC.U == null || vInfC.Slot < 0) { E(fx + ": witness BL2 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after BL2 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "VehicleBystander_ASH81", "ASH81", vVehBy);
        if (vVehBy.U == null || vVehBy.Slot < 0) { E(fx + ": bystander ASH81 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH81 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BeastBystander_SW5", "SW5", vBeastBy);
        if (vBeastBy.U == null || vBeastBy.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        // ② 出战术前基线 + 只读目标池探针（现场按 raw keyword=5 数合格友方步兵，不硬编码 buffed）
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int expectedInf = 0;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[me].Board[s];
            if (u == null || u.Card == null) continue;
            if (s == BoardSpec.WarlordSlot || ReferenceEquals(u, ctx.Players[me].Warlord)) { L(fx + " targetPoolProbe: slot=" + s + " id=" + u.Card.Id + " name=" + u.Name + " skip=ownWarlordOrHeroSlot"); continue; }
            if (!u.IsAlive || u.IsRemnant || !u.Card.IsUnit) { L(fx + " targetPoolProbe: slot=" + s + " id=" + u.Card.Id + " name=" + u.Name + " skip=notAliveOrRemnantOrNotUnit alive=" + u.IsAlive + " remnant=" + u.IsRemnant + " isUnit=" + u.Card.IsUnit); continue; }
            string why5 = null; bool? k5 = u.Card.IsKeyword(5, out why5);
            bool isInf = k5.HasValue && k5.Value;
            L(fx + " targetPoolProbe: slot=" + s + " id=" + u.Card.Id + " name=" + u.Name + " alive=" + u.IsAlive + " remnant=" + u.IsRemnant + " rawKeywordId=" + u.Card.KeywordId + " IsKeyword(5)=" + (k5.HasValue ? k5.Value.ToString() : "unknown") + " why=" + (why5 ?? "") + " qualifies=" + isInf);
            if (isInf) expectedInf++;
        }
        int expectedBuffed = 2 * expectedInf;
        L(fx + " expectedTargetsProbe: friendlyInfantryTargets=" + expectedInf + " expectedBuffed=" + expectedBuffed + " (row0 melee+1 each + row1 stealth each; expected 3 targets / buffed 6)");
        string aBl = V6Snap(vInfA.U), bBl = V6Snap(vInfB.U), cBl = V6Snap(vInfC.U), vByBl = V6Snap(vVehBy.U), kByBl = V6Snap(vBeastBy.U);
        string myBl = V6Snap(wMy), foeBl = V6Snap(wFoe);
        string foeBoardBl = V6Seat(ctx, foe);
        L(fx + " baselineBeforeCast: infantryA(ASH62)[" + aBl + "] infantryB(AM12)[" + bBl + "] infantryC(BL2)[" + cBl + "] vehicleBystander(ASH81)[" + vByBl + "] beastBystander(SW5)[" + kByBl + "]");
        L(fx + " baselineBeforeCastOthers: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ③ 真手牌真战术 TAU73（targeted=0：自然口径 targetSlot=-1；ta10 自动取己方全部非残骸 Infantry 部队，不含督军/敌方）
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int ev0 = ctx.Events.Count;
        string c0 = AtomCounters();
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=" + c.Targeted + " auto-all ta10) countersBefore[" + c0 + "]");
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfter = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string aAfter = V6Snap(vInfA.U), bAfter = V6Snap(vInfB.U), cAfterSnap = V6Snap(vInfC.U), vByAfter = V6Snap(vVehBy.U), kByAfter = V6Snap(vBeastBy.U);
        string myAfter = V6Snap(wMy), foeAfter = V6Snap(wFoe);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + c0 + "] countersAfter[" + cAfter + "]");
        L(fx + "_AFTER_PLAY_STATE infantryA(ASH62)[" + aAfter + "] infantryB(AM12)[" + bAfter + "] infantryC(BL2)[" + cAfterSnap + "] vehicleBystander(ASH81)[" + vByAfter + "] beastBystander(SW5)[" + kByAfter + "] myWarlord[" + myAfter + "] foeWarlord[" + foeAfter + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + "_RESULT card=" + cardId + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targeted=" + c.Targeted + " expectedTargets=N" + expectedInf + " expectedBuffed=" + expectedBuffed
            + " infantryABefore[" + aBl + "] infantryAAfter[" + aAfter + "]"
            + " infantryBBefore[" + bBl + "] infantryBAfter[" + bAfter + "]"
            + " infantryCBefore[" + cBl + "] infantryCAfter[" + cAfterSnap + "]"
            + " vehicleBystanderBefore[" + vByBl + "] vehicleBystanderAfter[" + vByAfter + "]"
            + " beastBystanderBefore[" + kByBl + "] beastBystanderAfter[" + kByAfter + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfter[" + myAfter + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfter[" + foeAfter + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfter[" + V6Seat(ctx, foe) + "]"
            + " countersBefore[" + c0 + "] countersAfter[" + cAfter + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, ev0));
        L(fx + " events:" + EventsSince(ctx, ev0));
    }

    // ── ATOM_AM50：AM50 Thermal Weaponry（3 费，targeted=1；[ta30 chosen permanent AddTrait 350 blast traitValue=3 → ta90 仅友方非残骸 Vehicle(kw10) chosen armour+1（永久）]）──────────────
    // 见证（真卡真手牌自然上场）：V=ASH81 Bright Lance Vyper（Vehicle kw10，raw 费4 atk2/rng4/arm0/hp5，Flying，无 blast）；
    //   旁观另一辆友方 Vehicle P=ASH61 Weapons Platform（Vehicle kw10，raw 费2 atk0/rng3/arm0/hp3，无关键词、无 blast）；
    //   非 Vehicle 部队 I=ASH62 Dire Avenger（Infantry kw5，raw 费4 atk2/rng4/arm0/hp4）。
    // 能量路径（RaiseEnergy 20）：ASH81 4 → 16；ASH61 2 → 14；ASH62 4 → 10；cast1 AM50 3 → 7；cast2 AM50 3 → 4（以日志 e0→eAfter 为准）。
    // 期望 AFTER_CAST1（点定 V=ASH81 当前实际槽位）：playCode1=0；V **blast KwValue 0→3**（静态无 blast ⇒ 新挂；traitRecs 0→1 条 `blast:v3·bt3·t0·extr0·perm0·W2=1`；TempBuffs 0）、**Armour 0→1**（AddStats armour+1）、Attack2/Ranged4/Health5/5 不变；
    //   旁观 P(ASH61) 与 I(ASH62) 完全不变（P Armour 仍 0、blast 仍 0；ta90 只点验 chosen 自身，不给另一辆 Vehicle 加甲）；双方督军/敌部队不变；
    //   计数增量 **exec1 steps2 buffed2** applied0 stunned0 declined0 drift0。atomEvents cast1：`[AddTrait]·AM50·step0 … ta30_chosen … blast(350) traitValue=3（写入层数 3）… KwValue 0→3，记录 0→1 · 新挂 ✓ 生效 1/1`；
    //   `[AddStats]·AM50·step1 … ta90_friendly_minions_kw10 · 永久 addStats 固定值 fold=1）melee+0 ranged+0 armour+1 health+0 ⇒ 生效 1/1 个目标：#0 Bright Lance Vyper(slot=N) Attack 2→2 RangedAttack 4→4 Armour 0→1 Health 5/5→5/5 ✓`；汇总 `[AddTrait+AddStats]·AM50·tactic …（buffHits=2）`。
    // 期望 AFTER_CAST2（点定 I=ASH62 当前实际槽位）：playCode2=0；I **只 blast KwValue 0→3**（traitRecs 0→1 条 blast v3 t0、TempBuffs 0）、**Armour 0→0 不变**、Attack2/Ranged4/Health4/4 不变；row1 对非 Vehicle 0/0 ⇒ 本 cast buffed1 declined0；
    //   V 保持 cast1 后（blast3/记录1条/Armour1/Attack2）；P 仍完全不变（Armour0/blast0/记录0）；双方督军/敌部队不变；累计 **exec2 steps4 buffed3 declined0**。
    //   atomEvents cast2：`[AddTrait]·AM50·step0 … 生效 1/1 个目标：#0 Dire Avenger(slot=N) … KwValue 0→3，记录 0→1 · 新挂 ✓`；`[AddStats]·AM50·step1 … ta90_friendly_minions_kw10 … ⇒ 生效 0/0 个目标（目标表为空）`；汇总 `[AddTrait+AddStats]·AM50·tactic …（buffHits=1）`。
    //   注：两 cast 均同回合、永久增益不设到期 ⇒ 不结束回合。真实基线以日志 baselineBeforeCast 为准（ASH81 raw armour0/blast0；若实收自带 Armour/blast 则按 before→after：Armour +1、blast 总层数 before+3 且新增一条 v3 t0 记录）。
    static IEnumerator RunAtomV6Am50(BattleDriver drv)
    {
        string fx = "ATOM_AM50"; string cardId = "AM50";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null") + " desc=" + (c.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV6Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V6Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真卡见证（费用 4+2+4=10；RaiseEnergy 到 20 足够再付两张 AM50 各 3）
        var vVeh = new V7Unit { Id = "ASH81" };
        var vByVeh = new V7Unit { Id = "ASH61" };
        var vInf = new V7Unit { Id = "ASH62" };
        yield return V6PlayUnit(drv, fx, "VehicleTarget_ASH81", "ASH81", vVeh);
        if (vVeh.U == null || vVeh.Slot < 0) { E(fx + ": witness ASH81(Vehicle) 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH81 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderVehicle_ASH61", "ASH61", vByVeh);
        if (vByVeh.U == null || vByVeh.Slot < 0) { E(fx + ": bystander ASH61(Vehicle) 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH61 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "InfantryTarget_ASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness ASH62(non-Vehicle) 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        // ② 出战术前基线
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string vehBl = V6Snap(vVeh.U), byVehBl = V6Snap(vByVeh.U), infBl = V6Snap(vInf.U);
        string myBl = V6Snap(wMy), foeBl = V6Snap(wFoe);
        string foeBoardBl = V6Seat(ctx, foe);
        L(fx + " baselineBeforeCast1: vehicle(ASH81)[" + vehBl + "] bystanderVehicle(ASH61)[" + byVehBl + "] nonVehicleInfantry(ASH62)[" + infBl + "]");
        L(fx + " baselineBeforeCast1Others: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ③ Cast#1：真手牌 AM50 点定 V=ASH81（Vehicle ⇒ row0 blast(350)=3 全体目标 + row1 Armour+1 仅该 Vehicle）
        int slotVeh1 = SlotOf(ctx, me, vVeh.U);
        if (slotVeh1 < 0 || slotVeh1 == BoardSpec.WarlordSlot) { E(fx + ": cast1 目标 ASH81 当前不在有效部队槽 (slot=" + slotVeh1 + ") ⇒ 如实中止"); yield break; }
        var inst1 = AddToHand(ctx, me, c);
        int idx1 = HandIndexOf(ctx, me, inst1);
        int evCast1 = ctx.Events.Count;
        string cB1 = AtomCounters();
        int eB1 = ctx.Players[me].Energy; int hB1 = ctx.Players[me].Hand.Count;
        L(fx + " playCast1: card=" + cardId + " handIdx=" + idx1 + " handCount=" + hB1 + " energyBefore=" + eB1 + " targetSlot=" + slotVeh1 + " (chosen=ASH81 Vehicle, live slot) countersBefore[" + cB1 + "]");
        int code1 = drv.SimulatePlay(idx1, slotVeh1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cA1 = AtomCounters();
        int eA1 = ctx.Players[me].Energy; int hA1 = ctx.Players[me].Hand.Count;
        string vehAfter1 = V6Snap(vVeh.U); string byVehAfter1 = V6Snap(vByVeh.U); string infAfter1 = V6Snap(vInf.U);
        int evCast2 = ctx.Events.Count;
        L(fx + "_AFTER_CAST1 playCode1=" + code1 + " energy=" + eB1 + "→" + eA1 + " handCount=" + hB1 + "→" + hA1 + " targetSlot=" + slotVeh1 + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[slotVeh1], vVeh.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + cB1 + "] countersAfter[" + cA1 + "]");
        L(fx + "_AFTER_CAST1_STATE target(ASH81 Vehicle)[" + vehAfter1 + "] bystanderVehicle(ASH61 untouched)[" + byVehAfter1 + "] nonVehicleInfantry(ASH62 untouched until cast2)[" + infAfter1 + "] myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " atomEventsAfterCast1:" + AtomEngineEvents(ctx, evCast1));
        if (ctx.IsOver || ctx.Active != me || code1 != RuleCodes.OK)
        {
            E(fx + ": after cast1 code1=" + code1 + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再进行 cast2，如实记录（打印部分 RESULT 供判读）");
            L(fx + "_RESULT card=" + cardId + " playCode1=" + code1 + " playCode2=NOT_RUN energy=" + eB1 + "→" + eA1 + " handCount=" + hB1 + "→" + hA1 + " targeted=" + c.Targeted + " abortedAfterCast1=True slotCast1=" + slotVeh1
                + " vehicleBefore[" + vehBl + "] vehicleAfterCast1[" + vehAfter1 + "]"
                + " bystanderVehicleBefore[" + byVehBl + "] bystanderVehicleAfterCast1[" + byVehAfter1 + "]"
                + " nonVehicleBefore[" + infBl + "] nonVehicleAfterCast1[" + infAfter1 + "]"
                + " myWarlordBefore[" + myBl + "] myWarlordAfterCast1[" + V6Snap(wMy) + "] foeWarlordBefore[" + foeBl + "] foeWarlordAfterCast1[" + V6Snap(wFoe) + "]"
                + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterCast1[" + V6Seat(ctx, foe) + "]"
                + " countersBeforeCast1[" + cB1 + "] countersAfterCast1[" + cA1 + "]");
            L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
            L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1));
            L(fx + " events:" + EventsSince(ctx, evCast1));
            yield break;
        }
        // ④ Cast#2：同回合再打第二张真 AM50 手牌，点定 I=ASH62（Infantry 非 Vehicle ⇒ 只 row0 blast；row1 0/0）
        int slotInf2 = SlotOf(ctx, me, vInf.U);
        if (slotInf2 < 0 || slotInf2 == BoardSpec.WarlordSlot) { E(fx + ": cast2 目标 ASH62 当前不在有效部队槽 (slot=" + slotInf2 + ") ⇒ 如实中止"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1)); yield break; }
        var inst2 = AddToHand(ctx, me, c);
        int idx2 = HandIndexOf(ctx, me, inst2);
        string cB2 = AtomCounters();
        int eB2 = ctx.Players[me].Energy; int hB2 = ctx.Players[me].Hand.Count;
        L(fx + " playCast2: card=" + cardId + " handIdx=" + idx2 + " handCount=" + hB2 + " energyBefore=" + eB2 + " targetSlot=" + slotInf2 + " (chosen=ASH62 Infantry non-Vehicle, live slot) countersBefore[" + cB2 + "]");
        int code2 = drv.SimulatePlay(idx2, slotInf2);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cA2 = AtomCounters();
        int eA2 = ctx.Players[me].Energy; int hA2 = ctx.Players[me].Hand.Count;
        string vehAfter2 = V6Snap(vVeh.U); string byVehAfter2 = V6Snap(vByVeh.U); string infAfter2 = V6Snap(vInf.U);
        string myAfter2 = V6Snap(wMy); string foeAfter2 = V6Snap(wFoe);
        L(fx + "_AFTER_CAST2 playCode2=" + code2 + " energy=" + eB2 + "→" + eA2 + " handCount=" + hB2 + "→" + hA2 + " targetSlot=" + slotInf2 + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[slotInf2], vInf.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + cB2 + "] countersAfter[" + cA2 + "]");
        L(fx + "_AFTER_CAST2_STATE target(ASH81 Vehicle)[" + vehAfter2 + "] bystanderVehicle(ASH61)[" + byVehAfter2 + "] target2(ASH62 Infantry chosen)[" + infAfter2 + "] myWarlord[" + myAfter2 + "] foeWarlord[" + foeAfter2 + "]");
        L(fx + " atomEventsAfterCast2:" + AtomEngineEvents(ctx, evCast2));
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + "_RESULT card=" + cardId + " playCode1=" + code1 + " playCode2=" + code2 + " energy=" + eB1 + "→" + eA1 + "→" + eA2 + " handCount=" + hB1 + "→" + hA1 + "→" + hA2 + " targeted=" + c.Targeted + " casts=2(first chosen Vehicle->blast+armour; second chosen non-Vehicle->blast only)"
            + " slotCast1=" + slotVeh1 + " slotCast2=" + slotInf2
            + " vehicleBefore[" + vehBl + "] vehicleAfterCast1[" + vehAfter1 + "] vehicleAfterCast2[" + vehAfter2 + "]"
            + " bystanderVehicleBefore[" + byVehBl + "] bystanderVehicleAfterCast1[" + byVehAfter1 + "] bystanderVehicleAfterCast2[" + byVehAfter2 + "]"
            + " nonVehicleBefore[" + infBl + "] nonVehicleAfterCast1[" + infAfter1 + "] nonVehicleAfterCast2[" + infAfter2 + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfterCast1[" + V6Snap(wMy) + "] myWarlordAfterCast2[" + myAfter2 + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfterCast1[" + V6Snap(wFoe) + "] foeWarlordAfterCast2[" + foeAfter2 + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterCast1[" + V6Seat(ctx, foe) + "] foeBoardAfterCast2[" + V6Seat(ctx, foe) + "]"
            + " countersBeforeCast1[" + cB1 + "] countersAfterCast1[" + cA1 + "] countersBeforeCast2[" + cB2 + "] countersAfterCast2[" + cA2 + "]");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1));
        L(fx + " events:" + EventsSince(ctx, evCast1));
    }

    // ── ATOM_GOF72：GOF72 Dead Choppy（3 费，targeted=1；⚠️ engine_layer_only=1）— [ta90 友方非残骸 Vehicle(kw10) chosen permanent AddTrait 220 bloodthirst → ta90 友方非 Vehicle 非残骸部队 chosen（excludeRace=1）melee+2] ──
    //   ⚠️⚠️ 仅引擎层回归（engine_layer_only=1）：本场景用 drv.SimulatePlay(idx, targetSlot) 直达 RuleCore.PlayCard，把 targetSlot（己方当前真实占用的部队槽）
    //     当成 chosen 交给原子执行体；它**绕过**真实 UI 的 OnCardDeployed→TryBeginPlayTargetPick→ResolvePlayTargetByUnit ⇒
    //     ⛔ 绝不能当「GOF72 真实 UI 能选靶/能点出效果」的证据；真实两段式选靶链由主对话另用 UI 场景验证。
    //   见证（真卡真手牌自然上场）：V=ASH81 Bright Lance Vyper（Vehicle kw10，raw 费4 atk2/rng4/arm0/hp5，Flying，无 bloodthirst）；
    //     N=ASH62 Dire Avenger（Infantry kw5 非 Vehicle，raw 费4 atk2/rng4/arm0/hp4，无 bloodthirst）；K=SW5 Hunting Wolf（Beast kw35 非 Vehicle 旁观，费1，2/0/0/2）。
    // 能量路径（RaiseEnergy 20）：ASH81 4 → 16；ASH62 4 → 12；SW5 1 → 11；cast1 GOF72 3 → 8；cast2 GOF72 3 → 5（以日志 e0→eAfter 为准）。
    // 期望 AFTER_CAST1（点定 V=ASH81 当前实际占用槽）：playCode1=0；V **bloodthirst KwValue 0→1**（traitRecs 0→1 条 `bloodthirst:v1·bt3·t0·extr0·perm0·W2=1`、TempBuffs 0）、**Attack 2→2 不变**、Ranged4/Armour0/Health5/5 不变；
    //   N/K、己方督军、敌方督军、敌部队完全不变（无 bloodthirst、Attack 不变）；计数增量 **exec1 steps2 buffed1** applied0 stunned0 declined0 drift0。
    //   atomEvents cast1：`原子引擎[AddTrait]·GOF72·step0 … ta90_friendly_minions_kw10 · 永久 addTrait(3) bloodthirst(220) traitValue=0（写入层数 1）… ⇒ 生效 1/1 个目标：#0 Bright Lance Vyper(slot=N) bloodthirst(220) … KwValue 0→1，记录 0→1 · 新挂 ✓`；
    //   `原子引擎[AddStats]·GOF72·step1 … ta90_friendly_minions_kw10_exclude · 永久 addStats 固定值 fold=1）melee+2 … ⇒ 生效 0/0 个目标（目标表为空）`；汇总 `原子引擎[AddTrait+AddStats]·GOF72·tactic：…（buffHits=1）`。
    // 期望 AFTER_CAST2（点定 N=ASH62 当前实际占用槽）：playCode2=0；N **只 Attack 2→4**（近战 +2；Ranged4/Armour0/Health4/4 不变）、**bloodthirst 仍 0、traitRecs 仍 0、TempBuffs 0**；本 cast row0 0/0、row1 命中 N ⇒ buffed+1 declined0；
    //   V 保持 cast1 后（bloodthirst1、记录1条 t0、Attack2 不变）；K 仍完全不变（Attack2、bloodthirst0、记录0）；双方督军/敌部队不变；累计 **exec2 steps4 buffed2 declined0**。
    //   atomEvents cast2：`[AddTrait]·GOF72·step0 … ⇒ 生效 0/0 个目标（目标表为空）`；`[AddStats]·GOF72·step1 … ta90_friendly_minions_kw10_exclude … melee+2 … ⇒ 生效 1/1 个目标：#0 Dire Avenger(slot=N) Attack 2→4 RangedAttack 4→4 Armour 0→0 Health 4/4→4/4 ✓`；汇总 `[AddTrait+AddStats]·GOF72·tactic …（buffHits=1）`。
    //   注：excludeRace=1 原版语义=「没有 keywordFilter 关键词」⇒ row1 只命中非 Vehicle 友方部队。两 cast 均永久增益、同回合不结束回合。engine_layer_only=1 同时写在 planReadOnly 与 RESULT 行。
    static IEnumerator RunAtomV6Gof72(BattleDriver drv)
    {
        string fx = "ATOM_GOF72"; string cardId = "GOF72";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null") + " desc=" + (c.Desc ?? ""));
        L(fx + " planReadOnly: engine_layer_only=1 " + AtomV6Plan(c));
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V6Snap(ctx.Players[foe].Warlord) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "]");
        // ① 真手牌逐张打出真卡见证（费用 4+4+1=9；RaiseEnergy 到 20 足够再付两张 GOF72 各 3）
        var vVeh = new V7Unit { Id = "ASH81" };
        var vNonVeh = new V7Unit { Id = "ASH62" };
        var vBeast = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "VehicleTarget_ASH81", "ASH81", vVeh);
        if (vVeh.U == null || vVeh.Slot < 0) { E(fx + ": witness ASH81(Vehicle) 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH81 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "NonVehicleTarget_ASH62", "ASH62", vNonVeh);
        if (vNonVeh.U == null || vNonVeh.Slot < 0) { E(fx + ": witness ASH62(non-Vehicle) 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderBeast_SW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        // ② 出战术前基线
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string vehBl = V6Snap(vVeh.U), nonvehBl = V6Snap(vNonVeh.U), beastBl = V6Snap(vBeast.U);
        string myBl = V6Snap(wMy), foeBl = V6Snap(wFoe);
        string foeBoardBl = V6Seat(ctx, foe);
        L(fx + " baselineBeforeCast1: vehicle(ASH81)[" + vehBl + "] nonVehicle(ASH62)[" + nonvehBl + "] bystanderBeast(SW5)[" + beastBl + "]");
        L(fx + " baselineBeforeCast1Others: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeBoard[" + foeBoardBl + "]");
        // ③ Cast#1：⚠️ engine_layer_only=1 — drv.SimulatePlay(idx, V 当前真实占用槽) 直达 RuleCore.PlayCard，targetSlot 作 chosen
        int slotV1 = SlotOf(ctx, me, vVeh.U);
        if (slotV1 < 0 || slotV1 == BoardSpec.WarlordSlot || !ReferenceEquals(ctx.Players[me].Board[slotV1], vVeh.U)) { E(fx + ": cast1 目标 ASH81 当前不在有效占用部队槽 (slot=" + slotV1 + ") ⇒ 如实中止"); yield break; }
        var inst1 = AddToHand(ctx, me, c);
        int idx1 = HandIndexOf(ctx, me, inst1);
        int evCast1 = ctx.Events.Count;
        string cB1 = AtomCounters();
        int eB1 = ctx.Players[me].Energy; int hB1 = ctx.Players[me].Hand.Count;
        L(fx + " playCast1: engine_layer_only=1 call=drv.SimulatePlay(idx,targetSlot)->RuleCore.PlayCard card=" + cardId + " handIdx=" + idx1 + " handCount=" + hB1 + " energyBefore=" + eB1 + " targetSlot=" + slotV1 + " (live occupied own troop slot; chosen=ASH81 Vehicle) countersBefore[" + cB1 + "]");
        int code1 = drv.SimulatePlay(idx1, slotV1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cA1 = AtomCounters();
        int eA1 = ctx.Players[me].Energy; int hA1 = ctx.Players[me].Hand.Count;
        string vehAfter1 = V6Snap(vVeh.U); string nonvehAfter1 = V6Snap(vNonVeh.U); string beastAfter1 = V6Snap(vBeast.U);
        int evCast2 = ctx.Events.Count;
        L(fx + "_AFTER_CAST1 engine_layer_only=1 playCode1=" + code1 + " energy=" + eB1 + "→" + eA1 + " handCount=" + hB1 + "→" + hA1 + " targetSlot=" + slotV1 + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[slotV1], vVeh.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + cB1 + "] countersAfter[" + cA1 + "]");
        L(fx + "_AFTER_CAST1_STATE targetVehicle(ASH81)[" + vehAfter1 + "] nonVehicle(ASH62 untouched)[" + nonvehAfter1 + "] bystanderBeast(SW5 untouched)[" + beastAfter1 + "] myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " atomEventsAfterCast1:" + AtomEngineEvents(ctx, evCast1));
        if (ctx.IsOver || ctx.Active != me || code1 != RuleCodes.OK)
        {
            E(fx + ": after cast1 code1=" + code1 + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 不再进行 cast2，如实记录（打印部分 RESULT 供判读）");
            L(fx + "_RESULT engine_layer_only=1 card=" + cardId + " playCode1=" + code1 + " playCode2=NOT_RUN energy=" + eB1 + "→" + eA1 + " handCount=" + hB1 + "→" + hA1 + " targeted=" + c.Targeted + " abortedAfterCast1=True slotCast1=" + slotV1
                + " vehicleBefore[" + vehBl + "] vehicleAfterCast1[" + vehAfter1 + "]"
                + " nonVehicleBefore[" + nonvehBl + "] nonVehicleAfterCast1[" + nonvehAfter1 + "]"
                + " bystanderBeastBefore[" + beastBl + "] bystanderBeastAfterCast1[" + beastAfter1 + "]"
                + " myWarlordBefore[" + myBl + "] myWarlordAfterCast1[" + V6Snap(wMy) + "] foeWarlordBefore[" + foeBl + "] foeWarlordAfterCast1[" + V6Snap(wFoe) + "]"
                + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterCast1[" + V6Seat(ctx, foe) + "]"
                + " countersBeforeCast1[" + cB1 + "] countersAfterCast1[" + cA1 + "]"
                + " NOTE=engine_layer_only_SimulatePlay_direct_to_RuleCore.PlayCard_bypasses_UI_target_pick_NOT_UI_evidence");
            L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
            L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1));
            L(fx + " events:" + EventsSince(ctx, evCast1));
            yield break;
        }
        // ④ Cast#2：⚠️ engine_layer_only=1 — 同回合再打第二张真 GOF72 手牌，targetSlot=N 当前真实占用槽（ASH62 非 Vehicle）
        int slotN2 = SlotOf(ctx, me, vNonVeh.U);
        if (slotN2 < 0 || slotN2 == BoardSpec.WarlordSlot || !ReferenceEquals(ctx.Players[me].Board[slotN2], vNonVeh.U)) { E(fx + ": cast2 目标 ASH62 当前不在有效占用部队槽 (slot=" + slotN2 + ") ⇒ 如实中止"); L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1)); yield break; }
        var inst2 = AddToHand(ctx, me, c);
        int idx2 = HandIndexOf(ctx, me, inst2);
        string cB2 = AtomCounters();
        int eB2 = ctx.Players[me].Energy; int hB2 = ctx.Players[me].Hand.Count;
        L(fx + " playCast2: engine_layer_only=1 call=drv.SimulatePlay(idx,targetSlot)->RuleCore.PlayCard card=" + cardId + " handIdx=" + idx2 + " handCount=" + hB2 + " energyBefore=" + eB2 + " targetSlot=" + slotN2 + " (live occupied own troop slot; chosen=ASH62 Infantry non-Vehicle) countersBefore[" + cB2 + "]");
        int code2 = drv.SimulatePlay(idx2, slotN2);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cA2 = AtomCounters();
        int eA2 = ctx.Players[me].Energy; int hA2 = ctx.Players[me].Hand.Count;
        string vehAfter2 = V6Snap(vVeh.U); string nonvehAfter2 = V6Snap(vNonVeh.U); string beastAfter2 = V6Snap(vBeast.U);
        string myAfter2 = V6Snap(wMy); string foeAfter2 = V6Snap(wFoe);
        L(fx + "_AFTER_CAST2 engine_layer_only=1 playCode2=" + code2 + " energy=" + eB2 + "→" + eA2 + " handCount=" + hB2 + "→" + hA2 + " targetSlot=" + slotN2 + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[slotN2], vNonVeh.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBefore[" + cB2 + "] countersAfter[" + cA2 + "]");
        L(fx + "_AFTER_CAST2_STATE targetVehicle(ASH81 after cast1)[" + vehAfter2 + "] target2(ASH62 non-Vehicle chosen)[" + nonvehAfter2 + "] bystanderBeast(SW5)[" + beastAfter2 + "] myWarlord[" + myAfter2 + "] foeWarlord[" + foeAfter2 + "]");
        L(fx + " atomEventsAfterCast2:" + AtomEngineEvents(ctx, evCast2));
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + "_RESULT engine_layer_only=1 card=" + cardId + " playCode1=" + code1 + " playCode2=" + code2 + " energy=" + eB1 + "→" + eA1 + "→" + eA2 + " handCount=" + hB1 + "→" + hA1 + "→" + hA2 + " targeted=" + c.Targeted + " casts=2(first chosen Vehicle->bloodthirst only; second chosen non-Vehicle->melee+2 only)"
            + " slotCast1=" + slotV1 + " slotCast2=" + slotN2
            + " vehicleBefore[" + vehBl + "] vehicleAfterCast1[" + vehAfter1 + "] vehicleAfterCast2[" + vehAfter2 + "]"
            + " nonVehicleBefore[" + nonvehBl + "] nonVehicleAfterCast1[" + nonvehAfter1 + "] nonVehicleAfterCast2[" + nonvehAfter2 + "]"
            + " bystanderBeastBefore[" + beastBl + "] bystanderBeastAfterCast1[" + beastAfter1 + "] bystanderBeastAfterCast2[" + beastAfter2 + "]"
            + " myWarlordBefore[" + myBl + "] myWarlordAfterCast1[" + V6Snap(wMy) + "] myWarlordAfterCast2[" + myAfter2 + "]"
            + " foeWarlordBefore[" + foeBl + "] foeWarlordAfterCast1[" + V6Snap(wFoe) + "] foeWarlordAfterCast2[" + foeAfter2 + "]"
            + " foeBoardBeforeCast[" + foeBoardBl + "] foeBoardAfterCast1[" + V6Seat(ctx, foe) + "] foeBoardAfterCast2[" + V6Seat(ctx, foe) + "]"
            + " countersBeforeCast1[" + cB1 + "] countersAfterCast1[" + cA1 + "] countersBeforeCast2[" + cB2 + "] countersAfterCast2[" + cA2 + "]"
            + " NOTE=engine_layer_only_SimulatePlay_direct_to_RuleCore.PlayCard_bypasses_UI_target_pick_NOT_UI_evidence");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEvents:" + AtomEngineEvents(ctx, evCast1));
        L(fx + " events:" + EventsSince(ctx, evCast1));
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话496 · 第三棒 · ATOM_GOF72_UI：GOF72 Dead Choppy 真产品两段式 UI 链定向证据（仅测试夹具）
    //  · ⛔ GOF72 本体绝不经 drv.SimulatePlay / RuleCore.PlayCard 直调：只走产品既有自检入口
    //      drv.SimulateCardDroppedForTest(视图下标, 落点槽) → OnCardDeployed(真实产品落位回调) → TryBeginPlayTargetPick(真两段式/松手直打闸)
    //      →（等点态）drv.SimulatePlayTargetPickForTest(绝对座位, 槽) → ResolvePlayTargetByUnit → BeginPlay → DoPlay → LocalAct → RuleCore.PlayCard(chosen)
    //      → PlayTacticCore → 原子执行体。前置见证单位才用既有 V6PlayUnit（内部 drv.SimulatePlay）自然上场。
    //  · 只读：drv.AwaitingPlayTarget / PlayTargetPoolForTest / HandViewsForTest / LastPlayTargetForTest / MySeat；
    //      V6Snap/V6Board（含 bloodthirst、kw、tempBuffs、traitRecs）；Gof72UiAtomNow=RuleCore.StructuredAtom*ForTest；ctx.Events 原文。
    //  · 唯一「写」= 与其他夹具同口径测试注入：AddToHand(真 CardDatabase GOF72 CardDef) + RaiseEnergy(20) + drv.RefreshAll()（公开刷新，真 SyncHand 建手牌视图）。
    //    ⛔ 不直接调用 TryExecute*ForTest、不写假状态/假日志、不改产品。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    sealed class Gof72UiAtom
    {
        public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift;
    }

    static Gof72UiAtom Gof72UiAtomNow()
    {
        return new Gof72UiAtom
        {
            Exec = RuleCore.StructuredAtomExecutionsForTest, Applied = RuleCore.StructuredAtomAppliedForTest,
            Stunned = RuleCore.StructuredAtomStunnedForTest, Buffed = RuleCore.StructuredAtomBuffedForTest,
            Steps = RuleCore.StructuredAtomStepsForTest, Declined = RuleCore.StructuredAtomDeclinedForTest,
            Drift = RuleCore.StructuredAtomDriftRejectsForTest,
        };
    }

    static string Gof72UiAtomText(Gof72UiAtom c)
    {
        if (c == null) return "null";
        return "executions=" + c.Exec + " applied=" + c.Applied + " stunned=" + c.Stunned + " buffed=" + c.Buffed
             + " steps=" + c.Steps + " declined=" + c.Declined + " drift=" + c.Drift;
    }

    static string Gof72UiSigned(int d) { return (d >= 0 ? "+" : "") + d; }

    static string Gof72UiAtomDelta(Gof72UiAtom b, Gof72UiAtom a)
    {
        if (b == null || a == null) return "null";
        return "exec" + Gof72UiSigned(a.Exec - b.Exec) + " applied" + Gof72UiSigned(a.Applied - b.Applied) + " stunned" + Gof72UiSigned(a.Stunned - b.Stunned)
             + " buffed" + Gof72UiSigned(a.Buffed - b.Buffed) + " steps" + Gof72UiSigned(a.Steps - b.Steps) + " declined" + Gof72UiSigned(a.Declined - b.Declined)
             + " drift" + Gof72UiSigned(a.Drift - b.Drift);
    }

    /// <summary>增量是否恰为 expectedExec/expectedSteps/expectedBuffed，其余四项增量恒 0。</summary>
    static bool Gof72UiAtomDeltaOk(Gof72UiAtom b, Gof72UiAtom a, int expectedExec, int expectedSteps, int expectedBuffed)
    {
        if (b == null || a == null) return false;
        return a.Exec - b.Exec == expectedExec && a.Steps - b.Steps == expectedSteps && a.Buffed - b.Buffed == expectedBuffed
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Declined - b.Declined == 0 && a.Drift - b.Drift == 0;
    }

    static bool Gof72UiAtomZeroDelta(Gof72UiAtom b, Gof72UiAtom a)
    {
        return Gof72UiAtomDeltaOk(b, a, 0, 0, 0);
    }

    static string Gof72UiSpec(EffectTargetSpec s)
    {
        if (s == null) return "null";
        return "Raw=" + (s.Raw ?? "null") + "/Side=" + (s.Side ?? "null") + "/Kind=" + (s.Kind ?? "null") + "/Count=" + s.Count + "/Random=" + s.Random;
    }

    /// <summary>产品手牌视图列表里按「实例身份」找注入的那一张 GOF72；返回 _handViews 下标（= SimulateCardDroppedForTest 的 handIdx 口径），找不到 -1。</summary>
    static int Gof72UiFindView(BattleDriver drv, CardInstance inst)
    {
        if (drv == null || inst == null) return -1;
        var vs = drv.HandViewsForTest;
        if (vs == null) return -1;
        for (int i = 0; i < vs.Count; i++) { var v = vs[i]; if (v != null && ReferenceEquals(v.Inst, inst)) return i; }
        return -1;
    }

    static int Gof72UiCountViewsOfInst(BattleDriver drv, CardInstance inst)
    {
        if (drv == null || inst == null) return -1;
        var vs = drv.HandViewsForTest;
        if (vs == null) return -1;
        int n = 0;
        for (int i = 0; i < vs.Count; i++) { var v = vs[i]; if (v != null && ReferenceEquals(v.Inst, inst)) n++; }
        return n;
    }

    /// <summary>只读列出手牌视图（下标:Data.id[Inst.Card.Id]），不触发 SyncHand、不改任何状态。</summary>
    static string Gof72UiViewSig(BattleDriver drv)
    {
        var vs = drv != null ? drv.HandViewsForTest : null;
        if (vs == null) return "views=null";
        var sb = new StringBuilder();
        sb.Append("count=").Append(vs.Count).Append('[');
        for (int i = 0; i < vs.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            var v = vs[i];
            if (v == null) { sb.Append(i).Append(":<null>"); continue; }
            sb.Append(i).Append(':').Append(v.Data.id ?? "?");
            if (v.Inst != null && v.Inst.Card != null) sb.Append('[').Append(v.Inst.Card.Id).Append(']');
        }
        sb.Append(']');
        return sb.ToString();
    }

    static string Gof72UiPoolList(BattleContext ctx, int me, List<UnitState> pool)
    {
        if (pool == null) return "null";
        var sb = new StringBuilder();
        sb.Append("count=").Append(pool.Count).Append('[');
        for (int i = 0; i < pool.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            var u = pool[i];
            if (u == null) { sb.Append('#').Append(i).Append(" null"); continue; }
            sb.Append('#').Append(i).Append(" slot=").Append(SlotOf(ctx, me, u)).Append(" id=").Append(u.Card != null ? u.Card.Id : "?")
              .Append(" name=").Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
              .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" remnant=").Append(u.IsRemnant ? 1 : 0);
        }
        sb.Append(']');
        return sb.ToString();
    }

    static string Gof72UiUnitRef(BattleContext ctx, int me, UnitState u)
    {
        if (u == null) return "null";
        return (u.Card != null ? u.Card.Id : "?") + "/" + (u.Name ?? "?") + "/slot=" + SlotOf(ctx, me, u) + "/alive=" + (u.IsAlive ? 1 : 0);
    }

    static bool Gof72UiInHand(BattleContext ctx, int me, CardInstance inst)
    {
        return ctx != null && inst != null && ctx.Players != null && ctx.Players[me] != null && ctx.Players[me].Hand != null && ctx.Players[me].Hand.IndexOf(inst) >= 0;
    }

    static bool Gof72UiInDiscard(BattleContext ctx, int me, CardInstance inst)
    {
        return ctx != null && inst != null && ctx.Players != null && ctx.Players[me] != null && ctx.Players[me].Discard != null && ctx.Players[me].Discard.Contains(inst);
    }

    static bool Gof72UiHasEvent(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null || string.IsNullOrEmpty(needle)) return false;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i];
            if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return true;
        }
        return false;
    }

    /// <summary>只读取 ctx.Events[from..] 里含 needle 的事件原文（不截断，仅换行压空格），多条以 「 | 」 连接；无命中 "(none)"。</summary>
    static string Gof72UiEventLines(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null) return "null";
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i];
            if (s == null || (needle != null && s.IndexOf(needle, StringComparison.Ordinal) < 0)) continue;
            if (sb.Length > 0) sb.Append(" | ");
            sb.Append("<E").Append(i).Append('>').Append(s.Replace("\r", " ").Replace("\n", " "));
        }
        return sb.Length == 0 ? "(none)" : sb.ToString();
    }

    /// <summary>期望合法池成员数：己方棋盘上存活、非残骸、非督军的部队（与 truth 投影 own/troop 同口径的动态计数，只供对账）。</summary>
    static int Gof72UiExpectedPoolCount(BattleContext ctx, int me)
    {
        int n = 0;
        var w = ctx.Players[me].Warlord;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[me].Board[s];
            if (u == null || u.Card == null || ReferenceEquals(u, w) || !u.Card.IsUnit || !u.IsAlive || u.IsRemnant) continue;
            n++;
        }
        return n;
    }

    /// <summary>只读核对池内每个成员都是己方棋盘上的存活非残骸非督军部队，且不泄入敌方单位。</summary>
    static bool Gof72UiPoolIsClean(BattleContext ctx, int me, int foe, List<UnitState> pool)
    {
        if (pool == null) return false;
        var w = ctx.Players[me].Warlord;
        for (int i = 0; i < pool.Count; i++)
        {
            var u = pool[i];
            if (u == null || u.Card == null || !u.IsAlive || u.IsRemnant || ReferenceEquals(u, w) || !u.Card.IsUnit) return false;
            if (SlotOf(ctx, me, u) < 0) return false;
        }
        for (int i = 0; i < pool.Count; i++)
        {
            var u = pool[i];
            if (ReferenceEquals(u, ctx.Players[foe].Warlord)) return false;
            for (int s = 0; s < BoardSpec.Size; s++) if (ReferenceEquals(ctx.Players[foe].Board[s], u)) return false;
        }
        return true;
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_GOF72_UI：真产品两段式选靶链（修复后；仅测试夹具，只读观测 + 产品既有自检口）
    //  前置（仅见证单位走既有 V6PlayUnit→SimulatePlay 真手牌上场）：ASH81 Bright Lance Vyper（Vehicle kw10，raw 4 费 2/4/0/5，无 bloodthirst）；
    //    ASH62 Dire Avenger（非 Vehicle Infantry kw5，raw 4 费 2/4/0/4，无 bloodthirst）；SW5 Hunting Wolf（Beast kw35，旁观，1 费 2/0/0/2）。己方督军 ASH1。
    //  能量期望（真卡 raw 费；以日志 before/after 为准）：RaiseEnergy 20 → ASH81 4 → ASH62 4 → SW5 1 = cast 前 11；A 成功 11→8；B 成功 8→5；C 取消保持 5。
    //  A（两段式）：注入真 GOF72 → drv.RefreshAll() 建手牌视图 → 由 ReferenceEquals(view.Inst, inst) 取 _handViews 下标 gofViewIdx →
    //     drv.SimulateCardDroppedForTest(gofViewIdx, 己方督军格4)（非合法落点，不进快捷路）→ TryBeginPlayTargetPick 进等待态并返回；
    //     期望 dropReturn=true、AwaitingPlayTarget=True、PlayTargetPoolForTest(def) 恰为 {ASH81,ASH62,SW5}（Count=3；不含督军/敌方/残骸）、能量11不变、instA仍在引擎手牌与视图、原子计数零增量；
    //     ctx.Events 出现 `「Dead Choppy」要选目标：点棋盘上的合法目标（原版 playingTargetedSpell …`（若 CardText.Name 本地化则 named 布尔 false，但通用 `要选目标：点棋盘上的合法目标` 必真，原文见 STAGE_A_DROP lines）；旧缺陷日志 `没有目标规格` 应不出现。
    //     drv.SimulatePlayTargetPickForTest(drv.MySeat, vehSlot) → 期望返回 true、Awaiting=False、日志 `点定目标：Bright Lance Vyper（<vehSlot> 号格）`；
    //     ASH81 **bloodthirst 0→1**（traitRecs 1 条 `bloodthirst:v1·bt3·t0·extr0·perm0·W2=1`、TempBuffs0）、Attack2/Ranged4/Armour0/Health5/5 不变；ASH62/SW5/双方督军/敌部队不变；
    //     增量 exec+1 steps+2 buffed+1 其余0；能量 11→8；instA 离手、在弃牌堆、视图中不再有它。LastPlayTargetForTest 仅直打支写 ⇒ A 后预期仍 null（不是失败）。
    //  B（松手即结算快捷路）：第二张真 GOF72 → RefreshAll → gofViewIdx2 → drv.SimulateCardDroppedForTest(gofViewIdx2, infSlot=ASH62实际槽)（合法目标自己的格；自检无指针命中 ⇒ 产品按 SpellTargetBoardOwner=own 回查 own.Board[slot]）：
    //     期望 dropReturn=true 且返回时已不进等待态（awaiting=False）、LastPlayTargetForTest 引用==ASH62 原 UnitState；日志 `「Dead Choppy」直接打向松手时指针下的「Dire Avenger」…`；无 `要选目标`/`点定目标：`/旧 `没有目标规格`；
    //     ASH62 **只 Attack 2→4**（近战+2），Ranged4/Armour0/Health4/4 不变、bloodthirst 仍0、traitRecs仍0、TempBuffs0；ASH81 保持 A 后 bloodthirst1/记录1条t0/Attack2；SW5/督军/敌方不变；
    //     累计 exec2 steps4 buffed2（本段增量 +1/+2/+1）；能量 8→5；instB 离手且在弃牌堆。
    //  C（非法点选取消）：第三张真 GOF72 → RefreshAll → gofViewIdx3 → drv.SimulateCardDroppedForTest(gofViewIdx3, 4) → 期望返回 true、Awaiting=True、池仍3、仍在手、能量5不变、计数不变、日志 `要选目标：点棋盘上的合法目标`；
    //     随后 drv.SimulatePlayTargetPickForTest(drv.MySeat, 4)（己方督军，不在合法池）→ 期望返回 true（该次点选被消费）、Awaiting=False、
    //     日志 `没点中合法目标 ⇒ 取消「Dead Choppy」的选目标，这张牌留在手里（原版 …`；instC 仍在引擎手牌且手牌视图复位（viewsOfInst>0）、不在弃牌堆、能量仍5、单位指纹与取消前逐字相同、原子计数零增量、LastPlayTargetForTest=null。
    //  未命中：若任何阶段前提/返回不符，打印 `_NOT_HIT_A_ENTER_WAIT` / `_NOT_HIT_A_PICK_ACCEPTED` / `_NOT_HIT_A_SETTLE_MISMATCH` / `_NOT_HIT_B_NO_HAND_VIEW` / `_NOT_HIT_B_DIRECT_SHORTCUT_MISMATCH` / `_NOT_HIT_C_NO_HAND_VIEW` / `_NOT_HIT_C_ENTER_WAIT` / `_NOT_HIT_C_CANCEL_NOT_CONSUMED` / `_NOT_HIT_C_CARD_LOST` / `_NOT_HIT_C_VIEW_NOT_RESTORED` / `_NOT_HIT_C_ENERGY_CHANGED` / `_NOT_HIT_C_COUNTERS_CHANGED` / `_NOT_HIT_C_STATE_CHANGED` / `_NOT_HIT_OLD_NO_SPEC_LOG` 等，不伪造读数。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomGof72Ui(BattleDriver drv)
    {
        string fx = "ATOM_GOF72_UI"; string cardId = "GOF72";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: ui_chain_two_stage=1 engine_layer_only=0 via=SimulateCardDroppedForTest->OnCardDeployed->TryBeginPlayTargetPick->ResolvePlayTargetByUnit->BeginPlay->DoPlay->RuleCore.PlayCard(chosen) " + AtomV6Plan(def));
        // 修复后的有效选靶规格（只读投影；旧正文仍 chooseone/null，但 TacticPickTarget/TacticPickSide 走合成 own/troop/1）
        var ops = EffectText.Parse(def.Desc, out _, out _, card: def);
        var oldSpec = EffectText.PickTarget(ops);
        string oldSide = EffectText.PickSide(ops) ?? "";
        EffectTargetSpec truthSpec = null; bool truthPick = RuleCore.TryGetAtomTacticTruthPick(def, out truthSpec);
        EffectTargetSpec effSpec = RuleCore.TacticPickTarget(def, ops);
        string effSide = RuleCore.TacticPickSide(def, ops) ?? "";
        bool sameSpecRef = effSpec != null && truthSpec != null && ReferenceEquals(effSpec, truthSpec);
        L(fx + " pickMeta: truthPick=" + truthPick + " oldPickTarget=" + (oldSpec == null ? "null" : "nonnull") + " oldPickSide=\"" + oldSide + "\" effectivePickTarget=[" + Gof72UiSpec(effSpec) + "] effectivePickSide=\"" + effSide + "\" effectiveSpecSameRefAsTruth=" + sameSpecRef + " parsedOps=" + (ops != null ? ops.Count : -1) + " (expect truthPick=True oldPickTarget=null oldPickSide=\"\" effective=own/troop/Count1/RandomFalse effectivePickSide=\"own\")");
        bool awaitingInitial = drv.AwaitingPlayTarget;
        int eOpening = ctx.Players[me].Energy;
        L(fx + " opening: mySeat=" + me + " drv.MySeat=" + drv.MySeat + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + eOpening + "/" + ctx.Players[me].MaxEnergy + " awaitingInitial=" + awaitingInitial + " lastPlayTargetInitial=" + Gof72UiUnitRef(ctx, me, drv.LastPlayTargetForTest) + " myWarlord[" + V6Snap(ctx.Players[me].Warlord) + "] foeWarlord[" + V6Snap(ctx.Players[foe].Warlord) + "] views=" + Gof72UiViewSig(drv));
        L(fx + " boardOpening:" + V6Board(ctx));
        string cOpening = AtomCounters();
        L(fx + " countersOpening[" + cOpening + "] (expect all 0 in fresh process)");
        // ① 前置见证：真手牌逐张打出真卡（仅这里用既有 V6PlayUnit→drv.SimulatePlay；⛔ 不是 GOF72 本体）
        var vVeh = new V7Unit { Id = "ASH81" };
        var vNonVeh = new V7Unit { Id = "ASH62" };
        var vBeast = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "VehicleTarget_ASH81", "ASH81", vVeh);
        if (vVeh.U == null || vVeh.Slot < 0) { E(fx + ": witness ASH81(Vehicle) 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH81 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "NonVehicleTarget_ASH62", "ASH62", vNonVeh);
        if (vNonVeh.U == null || vNonVeh.Slot < 0) { E(fx + ": witness ASH62(non-Vehicle) 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderBeast_SW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": witness SW5(Beast 旁观) 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int lordSlot = SlotOf(ctx, me, wMy);
        int nonTargetSlot = BoardSpec.WarlordSlot;   // 4：己方督军格，不在 GOF72 合法池
        string my0 = V6Snap(wMy), foe0 = V6Snap(wFoe), veh0 = V6Snap(vVeh.U), inf0 = V6Snap(vNonVeh.U), beast0 = V6Snap(vBeast.U);
        string foeBoard0 = V6Seat(ctx, foe);
        Gof72UiAtom cBase = Gof72UiAtomNow();
        int eBase = ctx.Players[me].Energy;
        int expectedPool = Gof72UiExpectedPoolCount(ctx, me);
        var pool0 = drv.PlayTargetPoolForTest(def);
        string pool0List = Gof72UiPoolList(ctx, me, pool0);
        bool pool0Clean = Gof72UiPoolIsClean(ctx, me, foe, pool0);
        L(fx + " baselineAfterUnits: energy=" + eBase + " counters[" + Gof72UiAtomText(cBase) + "] awaiting=" + drv.AwaitingPlayTarget + " myWarlord[" + my0 + "] foeWarlord[" + foe0 + "] vehicleASH81[" + veh0 + "] infantryASH62[" + inf0 + "] beastSW5[" + beast0 + "]");
        L(fx + " baselineAfterUnitsOthers: myWarlordSlot=" + lordSlot + " expect4 drv.MySeat=" + drv.MySeat + " foeBoard[" + foeBoard0 + "] views=" + Gof72UiViewSig(drv));
        L(fx + " poolBaseline: " + pool0List + " expectedFriendlyTroops=" + expectedPool + " poolClean=" + pool0Clean);

        // ② 注入第一张真 GOF72 → drv.RefreshAll() → 找到它的真实手牌视图
        CardInstance instA = AddToHand(ctx, me, def);
        drv.RefreshAll();
        int viewA = Gof72UiFindView(drv, instA);
        CardView viewAObj = viewA >= 0 ? drv.HandViewsForTest[viewA] : null;
        string uiSideA = viewAObj != null ? (CardInteraction.TacticTargetSideForTest(viewAObj) ?? "") : "noview";
        string viewsA0 = Gof72UiViewSig(drv);
        int gofViewsA0 = Gof72UiCountViewsOfInst(drv, instA);
        Gof72UiAtom cA0 = Gof72UiAtomNow();
        int eA0 = ctx.Players[me].Energy; int handA0 = ctx.Players[me].Hand.Count;
        int evA = ctx.Events.Count;
        L(fx + "_STAGE_A_PREPARE inst=GOF72 viewIdx=" + viewA + " viewExists=" + (viewAObj != null) + " gofViewsForInst=" + gofViewsA0 + " CardInteraction.TacticTargetSideForTest=\"" + uiSideA + "\" handViews=" + viewsA0 + " instInEngineHand=" + Gof72UiInHand(ctx, me, instA) + " engineHandCount=" + handA0 + " energy=" + eA0 + " awaiting=" + drv.AwaitingPlayTarget + " counters[" + Gof72UiAtomText(cA0) + "] lastPlayTarget=" + Gof72UiUnitRef(ctx, me, drv.LastPlayTargetForTest));
        if (viewA < 0 || viewAObj == null) { E(fx + "_NOT_HIT_A_NO_HAND_VIEW: 注入 GOF72 后 drv.RefreshAll() 的手牌视图里找不到该实例 viewIdx=" + viewA + " views=" + viewsA0 + " ⇒ 中止，不伪造读数"); yield break; }
        bool dropRetA = drv.SimulateCardDroppedForTest(viewA, nonTargetSlot);
        yield return new WaitForSeconds(0.3f);
        bool awaitA = drv.AwaitingPlayTarget;
        int eADrop = ctx.Players[me].Energy; int handADrop = ctx.Players[me].Hand.Count;
        bool instAInHandDrop = Gof72UiInHand(ctx, me, instA); int viewsADrop = Gof72UiCountViewsOfInst(drv, instA);
        Gof72UiAtom cADrop = Gof72UiAtomNow();
        var poolA = drv.PlayTargetPoolForTest(def); string poolAList = Gof72UiPoolList(ctx, me, poolA);
        bool poolAClean = Gof72UiPoolIsClean(ctx, me, foe, poolA);
        bool poolAOk = poolAClean && poolA.Count == expectedPool && poolA.Contains(vVeh.U) && poolA.Contains(vNonVeh.U) && poolA.Contains(vBeast.U) && !poolA.Contains(wMy) && !poolA.Contains(wFoe);
        bool aLogWait = Gof72UiHasEvent(ctx, evA, "要选目标：点棋盘上的合法目标");
        bool aLogNamed = Gof72UiHasEvent(ctx, evA, "「Dead Choppy」要选目标");
        bool aOldNoSpec = Gof72UiHasEvent(ctx, evA, "没有目标规格");
        string aWaitLines = Gof72UiEventLines(ctx, evA, "要选目标");
        L(fx + "_STAGE_A_DROP dropToSlot=" + nonTargetSlot + " dropReturn=" + dropRetA + " awaiting=" + awaitA + " energy=" + eA0 + "→" + eADrop + " handCount=" + handA0 + "→" + handADrop + " instAInEngineHand=" + instAInHandDrop + " gofViewsForInst=" + viewsADrop + " countersBefore[" + Gof72UiAtomText(cA0) + "] countersAfterDrop[" + Gof72UiAtomText(cADrop) + "] delta[" + Gof72UiAtomDelta(cA0, cADrop) + "]");
        L(fx + "_STAGE_A_DROP pool: " + poolAList + " expectedCount=" + expectedPool + " poolOk=" + poolAOk + " containsVehicleASH81=" + poolA.Contains(vVeh.U) + " containsInfantryASH62=" + poolA.Contains(vNonVeh.U) + " containsBeastSW5=" + poolA.Contains(vBeast.U) + " containsOwnWarlord=" + poolA.Contains(wMy) + " containsFoeWarlord=" + poolA.Contains(wFoe));
        L(fx + "_STAGE_A_DROP uiLog: waitTargetPrompt=" + aLogWait + " namedDeadChoppy=" + aLogNamed + " oldNoSpecLog=" + aOldNoSpec + " lines=" + aWaitLines);
        if (!dropRetA || !awaitA) { E(fx + "_NOT_HIT_A_ENTER_WAIT: 拖到己方督军格后期望进等点目标态，实际 dropReturn=" + dropRetA + " awaiting=" + awaitA + " energy=" + eADrop + " counters[" + Gof72UiAtomText(cADrop) + "] ⇒ 不再点选，如实中止"); L(fx + " eventsAfterDropA:" + EventsSince(ctx, evA)); yield break; }
        if (eADrop != eA0 || instAInHandDrop == false || !Gof72UiAtomZeroDelta(cA0, cADrop)) E(fx + "_NOT_HIT_A_PREMATURE_CHANGE: 等目标态应零扣费/牌仍在手/零计数；实际 energy=" + eA0 + "→" + eADrop + " inHand=" + instAInHandDrop + " delta[" + Gof72UiAtomDelta(cA0, cADrop) + "]");
        // ③ A 的第二次点击：点定己方 Vehicle ASH81 的实际槽位
        int evPickA = ctx.Events.Count;
        Gof72UiAtom cABeforePick = Gof72UiAtomNow();
        bool pickRetA = drv.SimulatePlayTargetPickForTest(drv.MySeat, vVeh.Slot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        bool awaitAPick = drv.AwaitingPlayTarget;
        Gof72UiAtom cA1 = Gof72UiAtomNow();
        int eA1 = ctx.Players[me].Energy; int handA1 = ctx.Players[me].Hand.Count;
        string vehA = V6Snap(vVeh.U), infA = V6Snap(vNonVeh.U), beastA = V6Snap(vBeast.U), myA = V6Snap(wMy), foeA = V6Snap(wFoe);
        bool instAInHandAfter = Gof72UiInHand(ctx, me, instA); bool instAInDiscardAfter = Gof72UiInDiscard(ctx, me, instA); int instAViewsAfter = Gof72UiCountViewsOfInst(drv, instA);
        string viewsAfterA = Gof72UiViewSig(drv);
        string lastA = Gof72UiUnitRef(ctx, me, drv.LastPlayTargetForTest);
        bool aLogPick = Gof72UiHasEvent(ctx, evPickA, "点定目标：");
        bool aLogPickSlot = Gof72UiHasEvent(ctx, evPickA, "（" + vVeh.Slot + " 号格）");
        string aPickLines = Gof72UiEventLines(ctx, evPickA, "点定目标：");
        bool aLogOldFinal = Gof72UiHasEvent(ctx, evA, "没有目标规格");
        bool aDeltaOk = Gof72UiAtomDeltaOk(cABeforePick, cA1, 1, 2, 1);
        bool aEnergyOk = eA1 == eA0 - 3;
        bool aLeftHand = !instAInHandAfter && instAInDiscardAfter;
        bool aSettledOk = pickRetA && !awaitAPick && aDeltaOk && aEnergyOk && aLeftHand;
        string atomA = AtomEngineEvents(ctx, evA);
        L(fx + "_AFTER_PICK_VEHICLE mySeat=" + drv.MySeat + " pickedOwner=drv.MySeat(" + drv.MySeat + ") pickedSlot=" + vVeh.Slot + " pickReturn=" + pickRetA + " awaiting=" + awaitAPick + " energy=" + eA0 + "→" + eA1 + " handCount=" + handA0 + "→" + handA1 + " instAInEngineHand=" + instAInHandAfter + " instAInDiscard=" + instAInDiscardAfter + " gofViewsForInst=" + instAViewsAfter + " lastPlayTarget=" + lastA + " countersBefore[" + Gof72UiAtomText(cABeforePick) + "] countersAfter[" + Gof72UiAtomText(cA1) + "] delta[" + Gof72UiAtomDelta(cABeforePick, cA1) + "] deltaOk=" + aDeltaOk + " energyOk=" + aEnergyOk + " leftHandToDiscard=" + aLeftHand + " settledOk=" + aSettledOk);
        L(fx + "_AFTER_PICK_VEHICLE uiLog: pickedPhrase=" + aLogPick + " pickedWithSlot=" + aLogPickSlot + " waitPromptSeen=" + aLogWait + " namedDeadChoppySeen=" + aLogNamed + " oldNoSpecSeen=" + aLogOldFinal + " pickLines=" + aPickLines);
        L(fx + "_AFTER_PICK_VEHICLE_STATE vehicle[" + vehA + "] infantry[" + infA + "] beast[" + beastA + "] myWarlord[" + myA + "] foeWarlord[" + foeA + "] handViews=" + viewsAfterA);
        L(fx + " boardAfterPickVehicle:" + V6Board(ctx));
        L(fx + " atomEventsAfterPickVehicle:" + atomA);
        L(fx + " eventsAfterPickVehicle:" + EventsSince(ctx, evA));
        if (!pickRetA || awaitAPick) E(fx + "_NOT_HIT_A_PICK_ACCEPTED: 点定合法 Vehicle 期望 pickReturn=true 且 Awaiting=False；实际 pickReturn=" + pickRetA + " awaiting=" + awaitAPick + " energy=" + eA1 + " counters[" + Gof72UiAtomText(cA1) + "]");
        if (!aSettledOk) E(fx + "_NOT_HIT_A_SETTLE_MISMATCH: 点定后读数不符预期（playCode不可由此口读，看能量/计数/手牌/单位）：energy=" + eA0 + "→" + eA1 + " delta[" + Gof72UiAtomDelta(cABeforePick, cA1) + "] inHand=" + instAInHandAfter + " inDiscard=" + instAInDiscardAfter + " awaiting=" + awaitAPick);

        // ④ B：第二张真 GOF72 直接落到合法非 Vehicle 目标自己的格 → 松手即结算快捷路（不等待）
        CardInstance instB = AddToHand(ctx, me, def);
        drv.RefreshAll();
        int viewB = Gof72UiFindView(drv, instB);
        CardView viewBObj = viewB >= 0 ? drv.HandViewsForTest[viewB] : null;
        string uiSideB = viewBObj != null ? (CardInteraction.TacticTargetSideForTest(viewBObj) ?? "") : "noview";
        string viewsB0 = Gof72UiViewSig(drv);
        int gofViewsB0 = Gof72UiCountViewsOfInst(drv, instB);
        Gof72UiAtom cB0 = Gof72UiAtomNow();
        int eB0 = ctx.Players[me].Energy; int handB0 = ctx.Players[me].Hand.Count;
        L(fx + "_STAGE_B_PREPARE inst=GOF72 viewIdx=" + viewB + " viewExists=" + (viewBObj != null) + " gofViewsForInst=" + gofViewsB0 + " CardInteraction.TacticTargetSideForTest=\"" + uiSideB + "\" handViews=" + viewsB0 + " instInEngineHand=" + Gof72UiInHand(ctx, me, instB) + " engineHandCount=" + handB0 + " energy=" + eB0 + " awaiting=" + drv.AwaitingPlayTarget + " counters[" + Gof72UiAtomText(cB0) + "] lastPlayTarget=" + Gof72UiUnitRef(ctx, me, drv.LastPlayTargetForTest));
        if (viewB < 0 || viewBObj == null) { E(fx + "_NOT_HIT_B_NO_HAND_VIEW: 第二张 GOF72 注入后手牌视图里找不到该实例 viewIdx=" + viewB + " views=" + viewsB0 + " ⇒ 中止，不伪造读数"); yield break; }
        int evB = ctx.Events.Count;
        bool dropRetB = drv.SimulateCardDroppedForTest(viewB, vNonVeh.Slot);
        bool awaitBRightAfter = drv.AwaitingPlayTarget;
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        bool awaitB = drv.AwaitingPlayTarget;
        Gof72UiAtom cB1 = Gof72UiAtomNow();
        int eB1 = ctx.Players[me].Energy; int handB1 = ctx.Players[me].Hand.Count;
        string vehB = V6Snap(vVeh.U), infB = V6Snap(vNonVeh.U), beastB = V6Snap(vBeast.U), myB = V6Snap(wMy), foeB = V6Snap(wFoe);
        bool instBInHandAfter = Gof72UiInHand(ctx, me, instB); bool instBInDiscardAfter = Gof72UiInDiscard(ctx, me, instB); int instBViewsAfter = Gof72UiCountViewsOfInst(drv, instB);
        string viewsAfterB = Gof72UiViewSig(drv);
        bool lastBIsInf = ReferenceEquals(drv.LastPlayTargetForTest, vNonVeh.U);
        string lastB = Gof72UiUnitRef(ctx, me, drv.LastPlayTargetForTest);
        bool bLogDirect = Gof72UiHasEvent(ctx, evB, "直接打向松手时指针下的");
        bool bLogNamed = Gof72UiHasEvent(ctx, evB, "直接打向松手时指针下的「" + (vNonVeh.U.Name ?? "?") + "」");
        bool bLogWait = Gof72UiHasEvent(ctx, evB, "要选目标：点棋盘上的合法目标");
        bool bLogPick = Gof72UiHasEvent(ctx, evB, "点定目标：");
        bool bOldNoSpec = Gof72UiHasEvent(ctx, evB, "没有目标规格");
        string bDirectLines = Gof72UiEventLines(ctx, evB, "直接打向松手时指针下的");
        bool bDeltaOk = Gof72UiAtomDeltaOk(cB0, cB1, 1, 2, 1);
        bool bEnergyOk = eB1 == eB0 - 3;
        bool bLeftHand = !instBInHandAfter && instBInDiscardAfter;
        bool bSettledOk = dropRetB && !awaitBRightAfter && !awaitB && lastBIsInf && bLogDirect && !bLogWait && bDeltaOk && bEnergyOk && bLeftHand;
        string atomB = AtomEngineEvents(ctx, evB);
        L(fx + "_AFTER_DROP_DIRECT dropToSlot=" + vNonVeh.Slot + " dropReturn=" + dropRetB + " awaitingRightAfterDrop=" + awaitBRightAfter + " awaiting=" + awaitB + " energy=" + eB0 + "→" + eB1 + " handCount=" + handB0 + "→" + handB1 + " instBInEngineHand=" + instBInHandAfter + " instBInDiscard=" + instBInDiscardAfter + " gofViewsForInst=" + instBViewsAfter + " lastPlayTarget=" + lastB + " lastPlayTargetIsASH62=" + lastBIsInf + " countersBefore[" + Gof72UiAtomText(cB0) + "] countersAfter[" + Gof72UiAtomText(cB1) + "] delta[" + Gof72UiAtomDelta(cB0, cB1) + "] deltaOk=" + bDeltaOk + " energyOk=" + bEnergyOk + " leftHandToDiscard=" + bLeftHand + " settledOk=" + bSettledOk);
        L(fx + "_AFTER_DROP_DIRECT uiLog: directShortcut=" + bLogDirect + " directNamedTarget=" + bLogNamed + " waitPrompt(expectFalse)=" + bLogWait + " pickedLog(expectFalse)=" + bLogPick + " oldNoSpecLog=" + bOldNoSpec + " lines=" + bDirectLines);
        L(fx + "_AFTER_DROP_DIRECT_STATE vehicle[" + vehB + "] infantry[" + infB + "] beast[" + beastB + "] myWarlord[" + myB + "] foeWarlord[" + foeB + "] handViews=" + viewsAfterB);
        L(fx + " boardAfterDropDirect:" + V6Board(ctx));
        L(fx + " atomEventsAfterDropDirect:" + atomB);
        L(fx + " eventsAfterDropDirect:" + EventsSince(ctx, evB));
        if (!dropRetB) E(fx + "_NOT_HIT_B_DROP_RETURN_FALSE: SimulateCardDroppedForTest 返回 false（viewB=" + viewB + " 注入=" + instB.Id + "）");
        if (awaitBRightAfter || awaitB) E(fx + "_NOT_HIT_B_DIRECT_SHORTCUT_MISS: 落到合法目标 ASH62 自己的格应走松手即结算（Awaiting 期望 False），实际 rightAfterDrop=" + awaitBRightAfter + " afterWait=" + awaitB + " lastPlayTarget=" + lastB + " energy=" + eB1 + " ⇒ 可能进了等待态或未结算，如实记录");
        if (!lastBIsInf) E(fx + "_NOT_HIT_B_LAST_TARGET: LastPlayTargetForTest 期望引用==ASH62(Dire Avenger)，实际=" + lastB + " referenceMatch=" + lastBIsInf);
        if (!bSettledOk && !(awaitBRightAfter || awaitB)) E(fx + "_NOT_HIT_B_DIRECT_SHORTCUT_MISMATCH: 直打快捷路读数不符预期：energy=" + eB0 + "→" + eB1 + " delta[" + Gof72UiAtomDelta(cB0, cB1) + "] lastTargetOk=" + lastBIsInf + " logDirect=" + bLogDirect + " inHand=" + instBInHandAfter + " inDiscard=" + instBInDiscardAfter);

        // ⑤ C：第三张真 GOF72 → 拖到督军格进等待 → 点己方督军(非法)取消；牌留手、视图复位、能量/单位/计数零增量
        CardInstance instC = AddToHand(ctx, me, def);
        drv.RefreshAll();
        int viewC = Gof72UiFindView(drv, instC);
        CardView viewCObj = viewC >= 0 ? drv.HandViewsForTest[viewC] : null;
        string uiSideC = viewCObj != null ? (CardInteraction.TacticTargetSideForTest(viewCObj) ?? "") : "noview";
        string viewsC0 = Gof72UiViewSig(drv);
        int gofViewsC0 = Gof72UiCountViewsOfInst(drv, instC);
        Gof72UiAtom cC0 = Gof72UiAtomNow();
        int eC0 = ctx.Players[me].Energy; int handC0 = ctx.Players[me].Hand.Count;
        int evC = ctx.Events.Count;
        L(fx + "_STAGE_C_PREPARE inst=GOF72 viewIdx=" + viewC + " viewExists=" + (viewCObj != null) + " gofViewsForInst=" + gofViewsC0 + " CardInteraction.TacticTargetSideForTest=\"" + uiSideC + "\" handViews=" + viewsC0 + " instInEngineHand=" + Gof72UiInHand(ctx, me, instC) + " engineHandCount=" + handC0 + " energy=" + eC0 + " awaiting=" + drv.AwaitingPlayTarget + " counters[" + Gof72UiAtomText(cC0) + "] lastPlayTarget=" + Gof72UiUnitRef(ctx, me, drv.LastPlayTargetForTest));
        if (viewC < 0 || viewCObj == null) { E(fx + "_NOT_HIT_C_NO_HAND_VIEW: 第三张 GOF72 注入后手牌视图里找不到该实例 viewIdx=" + viewC + " views=" + viewsC0 + " ⇒ 中止，不伪造读数"); yield break; }
        bool dropRetC = drv.SimulateCardDroppedForTest(viewC, nonTargetSlot);
        yield return new WaitForSeconds(0.3f);
        bool awaitC = drv.AwaitingPlayTarget;
        int eCDrop = ctx.Players[me].Energy;
        Gof72UiAtom cCDrop = Gof72UiAtomNow();
        bool instCInHandDrop = Gof72UiInHand(ctx, me, instC); int viewsCDrop = Gof72UiCountViewsOfInst(drv, instC);
        var poolC = drv.PlayTargetPoolForTest(def); string poolCList = Gof72UiPoolList(ctx, me, poolC);
        bool poolCOk = Gof72UiPoolIsClean(ctx, me, foe, poolC) && poolC.Count == expectedPool && poolC.Contains(vVeh.U) && poolC.Contains(vNonVeh.U) && poolC.Contains(vBeast.U) && !poolC.Contains(wMy);
        bool cLogWait = Gof72UiHasEvent(ctx, evC, "要选目标：点棋盘上的合法目标");
        bool cLogNamed = Gof72UiHasEvent(ctx, evC, "「Dead Choppy」要选目标");
        bool cOldNoSpecDrop = Gof72UiHasEvent(ctx, evC, "没有目标规格");
        string cWaitLines = Gof72UiEventLines(ctx, evC, "要选目标");
        L(fx + "_STAGE_C_DROP dropToSlot=" + nonTargetSlot + " dropReturn=" + dropRetC + " awaiting=" + awaitC + " energy=" + eC0 + "→" + eCDrop + " instCInEngineHand=" + instCInHandDrop + " gofViewsForInst=" + viewsCDrop + " countersBefore[" + Gof72UiAtomText(cC0) + "] countersAfterDrop[" + Gof72UiAtomText(cCDrop) + "] delta[" + Gof72UiAtomDelta(cC0, cCDrop) + "]");
        L(fx + "_STAGE_C_DROP pool: " + poolCList + " expectedCount=" + expectedPool + " poolOk=" + poolCOk + " awaiting=" + awaitC + " uiLog: waitTargetPrompt=" + cLogWait + " namedDeadChoppy=" + cLogNamed + " oldNoSpecLog=" + cOldNoSpecDrop + " lines=" + cWaitLines);
        if (!dropRetC || !awaitC) { E(fx + "_NOT_HIT_C_ENTER_WAIT: 第三张拖到督军格后期望进等待态，实际 dropReturn=" + dropRetC + " awaiting=" + awaitC + " energy=" + eCDrop + " instInHand=" + instCInHandDrop + " ⇒ 不再尝试取消，如实中止"); L(fx + " eventsAfterDropC:" + EventsSince(ctx, evC)); yield break; }
        int evCancel = ctx.Events.Count;
        Gof72UiAtom cCBeforeCancel = Gof72UiAtomNow();
        bool cancelRetC = drv.SimulatePlayTargetPickForTest(drv.MySeat, nonTargetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        bool awaitAfterCancel = drv.AwaitingPlayTarget;
        Gof72UiAtom cC1 = Gof72UiAtomNow();
        int eC1 = ctx.Players[me].Energy; int handC1 = ctx.Players[me].Hand.Count;
        string vehC = V6Snap(vVeh.U), infC = V6Snap(vNonVeh.U), beastC = V6Snap(vBeast.U), myC = V6Snap(wMy), foeC = V6Snap(wFoe);
        bool instCInHandAfter = Gof72UiInHand(ctx, me, instC); bool instCInDiscardAfter = Gof72UiInDiscard(ctx, me, instC); int instCViewsAfter = Gof72UiCountViewsOfInst(drv, instC);
        string viewsAfterC = Gof72UiViewSig(drv);
        string lastC = Gof72UiUnitRef(ctx, me, drv.LastPlayTargetForTest); bool lastCIsNull = ReferenceEquals(drv.LastPlayTargetForTest, null);
        bool cLogCancel = Gof72UiHasEvent(ctx, evCancel, "没点中合法目标 ⇒ 取消");
        bool cLogCancelNamed = Gof72UiHasEvent(ctx, evCancel, "取消「Dead Choppy」的选目标，这张牌留在手里");
        bool cOldNoSpecCancel = Gof72UiHasEvent(ctx, evCancel, "没有目标规格");
        string cCancelLines = Gof72UiEventLines(ctx, evCancel, "没点中合法目标");
        bool cZeroDelta = Gof72UiAtomZeroDelta(cCBeforeCancel, cC1);
        bool cEnergySame = eC1 == eC0;
        bool cFingerprintSame = vehC == vehB && infC == infB && beastC == beastB && myC == myB && foeC == foeB;
        bool cViewRestored = instCViewsAfter > 0;
        bool cCancelOk = cancelRetC && !awaitAfterCancel && instCInHandAfter && !instCInDiscardAfter && cViewRestored && cEnergySame && cZeroDelta && cFingerprintSame;
        string atomC = AtomEngineEvents(ctx, evC);
        L(fx + "_AFTER_CANCEL illegalPickOwnerSlot=drv.MySeat(" + drv.MySeat + ")/" + nonTargetSlot + " cancelReturn=" + cancelRetC + " awaitingAfterCancel=" + awaitAfterCancel + " energy=" + eC0 + "→" + eC1 + " handCount=" + handC0 + "→" + handC1 + " instCInEngineHand=" + instCInHandAfter + " instCInDiscard=" + instCInDiscardAfter + " gofViewsForInst=" + instCViewsAfter + " viewRestored=" + cViewRestored + " lastPlayTarget=" + lastC + " lastPlayTargetIsNull=" + lastCIsNull + " countersBefore[" + Gof72UiAtomText(cCBeforeCancel) + "] countersAfter[" + Gof72UiAtomText(cC1) + "] delta[" + Gof72UiAtomDelta(cCBeforeCancel, cC1) + "] zeroDelta=" + cZeroDelta + " energyUnchanged=" + cEnergySame + " fingerprintUnchangedVsAfterB=" + cFingerprintSame + " cancelOk=" + cCancelOk);
        L(fx + "_AFTER_CANCEL uiLog: cancelPhrase=" + cLogCancel + " cancelNamedDeadChoppy=" + cLogCancelNamed + " waitPromptSeen=" + cLogWait + " oldNoSpecLog=" + (cOldNoSpecDrop || cOldNoSpecCancel) + " cancelLines=" + cCancelLines);
        L(fx + "_AFTER_CANCEL_STATE vehicle[" + vehC + "] infantry[" + infC + "] beast[" + beastC + "] myWarlord[" + myC + "] foeWarlord[" + foeC + "] handViews=" + viewsAfterC);
        L(fx + " boardAfterCancel:" + V6Board(ctx));
        L(fx + " atomEventsAfterCancel:" + atomC);
        L(fx + " eventsAfterCancel:" + EventsSince(ctx, evCancel));
        if (!cancelRetC || awaitAfterCancel) E(fx + "_NOT_HIT_C_CANCEL_NOT_CONSUMED: 点己方督军期望被取消分支消费并返回 true 且 Awaiting=False；实际 cancelReturn=" + cancelRetC + " awaiting=" + awaitAfterCancel);
        if (!instCInHandAfter || instCInDiscardAfter) E(fx + "_NOT_HIT_C_CARD_LOST: 取消后 GOF72 应仍在手且不在弃牌堆；实际 inHand=" + instCInHandAfter + " inDiscard=" + instCInDiscardAfter);
        if (!cViewRestored) E(fx + "_NOT_HIT_C_VIEW_NOT_RESTORED: 取消后 GOF72 手牌视图未复位（goViews=" + instCViewsAfter + " views=" + viewsAfterC + "）");
        if (!cEnergySame) E(fx + "_NOT_HIT_C_ENERGY_CHANGED: 取消不应扣费；energy " + eC0 + "→" + eC1);
        if (!cZeroDelta) E(fx + "_NOT_HIT_C_COUNTERS_CHANGED: 取消不应执行原子；delta[" + Gof72UiAtomDelta(cCBeforeCancel, cC1) + "]");
        if (!cFingerprintSame) E(fx + "_NOT_HIT_C_STATE_CHANGED: 取消后单位指纹与取消前(AfterB)不一致；见 AFTER_CANCEL_STATE 对 AFTER_DROP_DIRECT_STATE");
        if (aLogOldFinal || bOldNoSpec || cOldNoSpecDrop || cOldNoSpecCancel) E(fx + "_NOT_HIT_OLD_NO_SPEC_LOG: 修复后不应再出现旧缺陷日志 `没有目标规格`；实际 A=" + aLogOldFinal + " B=" + bOldNoSpec + " Cdrop=" + cOldNoSpecDrop + " Ccancel=" + cOldNoSpecCancel);

        // ⑥ 收口：一行 RESULT（全部只读读数；atomEvents 原文同时已在各阶段行打印）
        var rb = new StringBuilder();
        rb.Append(fx).Append("_RESULT fixture=").Append(fx).Append(" card=").Append(cardId).Append(" cardName=").Append(def.Name ?? "?").Append(" ui_chain_two_stage=1 engine_layer_only=0 via_simulate_play_for_gof72=0");
        rb.Append(" true_path=SimulateCardDroppedForTest->OnCardDeployed->TryBeginPlayTargetPick->ResolvePlayTargetByUnit/BeginPlay->DoPlay->RuleCore.PlayCard(chosen)->AtomEngine");
        rb.Append(" pickMeta[truthPick=").Append(truthPick).Append(" oldPickTarget=").Append(oldSpec == null ? "null" : "nonnull").Append(" oldPickSide=\"").Append(oldSide).Append("\" effectivePickTarget[").Append(Gof72UiSpec(effSpec)).Append("] effectivePickSide=\"").Append(effSide).Append("\" sameRefAsTruth=").Append(sameSpecRef).Append(']');
        rb.Append(" mySeat=").Append(me).Append(" drv.MySeat=").Append(drv.MySeat).Append(" lordSlot=").Append(lordSlot).Append(" awaitingInitial=").Append(awaitingInitial).Append(" countersOpening[").Append(cOpening).Append("] energyOpening=").Append(eOpening).Append(" energyAfterSetupUnits=").Append(eBase).Append(" expectedPoolCount=").Append(expectedPool).Append(" poolBaseline[").Append(pool0List).Append("] poolBaselineClean=").Append(pool0Clean).Append(" targetSlots[veh=").Append(vVeh.Slot).Append(",inf=").Append(vNonVeh.Slot).Append(",beast=").Append(vBeast.Slot).Append(",nonTarget=4]");
        rb.Append(" baselineAfterUnits: myWarlord[").Append(my0).Append("] foeWarlord[").Append(foe0).Append("] vehicleASH81[").Append(veh0).Append("] infantryASH62[").Append(inf0).Append("] beastSW5[").Append(beast0).Append("] foeBoard[").Append(foeBoard0).Append(']');
        rb.Append(" A: viewIdx=").Append(viewA).Append(" handIdxIsViewIndex=True TacticTargetSide=\"").Append(uiSideA).Append("\" dropToSlot=").Append(nonTargetSlot).Append(" dropReturn=").Append(dropRetA).Append(" awaitingAfterDrop=").Append(awaitA).Append(" energyBefore=").Append(eA0).Append(" energyAfterDrop=").Append(eADrop).Append(" instAInHandAtWait=").Append(instAInHandDrop).Append(" poolAfterDrop[").Append(poolAList).Append("] poolOk=").Append(poolAOk).Append(" pickOwnerSlot=").Append(drv.MySeat).Append('/').Append(vVeh.Slot).Append(" pickReturn=").Append(pickRetA).Append(" awaitingAfterPick=").Append(awaitAPick).Append(" energy=").Append(eA0).Append("→").Append(eA1).Append(" handCount=").Append(handA0).Append("→").Append(handA1).Append(" inHandAfter=").Append(instAInHandAfter).Append(" inDiscardAfter=").Append(instAInDiscardAfter).Append(" viewsOfInstA=").Append(instAViewsAfter).Append(" lastPlayTargetAfterA=").Append(lastA).Append(" countersBefore[").Append(Gof72UiAtomText(cABeforePick)).Append("] countersAfter[").Append(Gof72UiAtomText(cA1)).Append("] delta[").Append(Gof72UiAtomDelta(cABeforePick, cA1)).Append("] deltaOk=").Append(aDeltaOk).Append(" energyOk=").Append(aEnergyOk).Append(" settledOk=").Append(aSettledOk).Append(" logWaitPrompt=").Append(aLogWait).Append(" logNamedDeadChoppy=").Append(aLogNamed).Append(" logPicked=").Append(aLogPick).Append(" logPickedSlot=").Append(aLogPickSlot).Append(" oldNoSpecLog=").Append(aLogOldFinal);
        rb.Append(" stateAfterA: vehicleASH81[").Append(vehA).Append("] infantryASH62[").Append(infA).Append("] beastSW5[").Append(beastA).Append("] myWarlord[").Append(myA).Append("] foeWarlord[").Append(foeA).Append(']');
        rb.Append(" B: viewIdx=").Append(viewB).Append(" TacticTargetSide=\"").Append(uiSideB).Append("\" dropToSlot=").Append(vNonVeh.Slot).Append(" dropReturn=").Append(dropRetB).Append(" awaitingRightAfterDrop=").Append(awaitBRightAfter).Append(" awaitingAfterWait=").Append(awaitB).Append(" energy=").Append(eB0).Append("→").Append(eB1).Append(" handCount=").Append(handB0).Append("→").Append(handB1).Append(" inHandAfter=").Append(instBInHandAfter).Append(" inDiscardAfter=").Append(instBInDiscardAfter).Append(" viewsOfInstB=").Append(instBViewsAfter).Append(" lastPlayTargetAfterB=").Append(lastB).Append(" lastPlayTargetIsASH62=").Append(lastBIsInf).Append(" countersBefore[").Append(Gof72UiAtomText(cB0)).Append("] countersAfter[").Append(Gof72UiAtomText(cB1)).Append("] delta[").Append(Gof72UiAtomDelta(cB0, cB1)).Append("] deltaOk=").Append(bDeltaOk).Append(" energyOk=").Append(bEnergyOk).Append(" settledOk=").Append(bSettledOk).Append(" logDirect=").Append(bLogDirect).Append(" logDirectNamed=").Append(bLogNamed).Append(" logWaitPrompt(expectFalse)=").Append(bLogWait).Append(" logPicked(expectFalse)=").Append(bLogPick).Append(" oldNoSpecLog=").Append(bOldNoSpec);
        rb.Append(" stateAfterB: vehicleASH81[").Append(vehB).Append("] infantryASH62[").Append(infB).Append("] beastSW5[").Append(beastB).Append("] myWarlord[").Append(myB).Append("] foeWarlord[").Append(foeB).Append(']');
        rb.Append(" C: viewIdx=").Append(viewC).Append(" TacticTargetSide=\"").Append(uiSideC).Append("\" dropToSlot=").Append(nonTargetSlot).Append(" dropReturn=").Append(dropRetC).Append(" awaitingAfterDrop=").Append(awaitC).Append(" energyBefore=").Append(eC0).Append(" energyAfterDrop=").Append(eCDrop).Append(" instCInHandAtWait=").Append(instCInHandDrop).Append(" poolAfterDrop[").Append(poolCList).Append("] poolOk=").Append(poolCOk).Append(" illegalPickOwnerSlot=").Append(drv.MySeat).Append('/').Append(nonTargetSlot).Append(" cancelReturn=").Append(cancelRetC).Append(" awaitingAfterCancel=").Append(awaitAfterCancel).Append(" energy=").Append(eC0).Append("→").Append(eC1).Append(" handCount=").Append(handC0).Append("→").Append(handC1).Append(" instCInHandAfter=").Append(instCInHandAfter).Append(" instCInDiscard=").Append(instCInDiscardAfter).Append(" viewsOfInstC=").Append(instCViewsAfter).Append(" viewRestored=").Append(cViewRestored).Append(" lastPlayTargetAfterCancel=").Append(lastC).Append(" lastPlayTargetIsNull=").Append(lastCIsNull).Append(" countersBeforeDrop[").Append(Gof72UiAtomText(cC0)).Append("] countersAfterDrop[").Append(Gof72UiAtomText(cCDrop)).Append("] countersBeforeCancel[").Append(Gof72UiAtomText(cCBeforeCancel)).Append("] countersAfterCancel[").Append(Gof72UiAtomText(cC1)).Append("] deltaCancel[").Append(Gof72UiAtomDelta(cCBeforeCancel, cC1)).Append("] zeroDelta=").Append(cZeroDelta).Append(" energyUnchanged=").Append(cEnergySame).Append(" fingerprintUnchangedVsAfterB=").Append(cFingerprintSame).Append(" cancelOk=").Append(cCancelOk).Append(" logWaitPrompt=").Append(cLogWait).Append(" logNamedDeadChoppy=").Append(cLogNamed).Append(" logCancel=").Append(cLogCancel).Append(" logCancelNamed=").Append(cLogCancelNamed).Append(" oldNoSpecLog=").Append(cOldNoSpecDrop || cOldNoSpecCancel);
        rb.Append(" stateAfterCancel: vehicleASH81[").Append(vehC).Append("] infantryASH62[").Append(infC).Append("] beastSW5[").Append(beastC).Append("] myWarlord[").Append(myC).Append("] foeWarlord[").Append(foeC).Append(']');
        rb.Append(" countersDeltaExpected[A=exec+1,steps+2,buffed+1;B=exec+1,steps+2,buffed+1;C=all0] cumulativeAfterA[").Append(Gof72UiAtomText(cA1)).Append("] cumulativeAfterB[").Append(Gof72UiAtomText(cB1)).Append("] cumulativeAfterC[").Append(Gof72UiAtomText(cC1)).Append(']');
        rb.Append(" atomEventsAfterPickVehicle=[").Append(atomA).Append("] atomEventsAfterDropDirect=[").Append(atomB).Append("] atomEventsAfterCancel=[").Append(atomC).Append(']');
        rb.Append(" NOTE=real_product_two_stage_UI_chain_via_existing_self_test_hooks_GOF72_never_played_by_SimulatePlay");
        L(rb.ToString());
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
        L(fx + " atomEventsA:" + atomA);
        L(fx + " atomEventsB:" + atomB);
        L(fx + " atomEventsC:" + atomC);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话496续 · 第四棒 · trait930 别名统一后的真 Player 定向（仅测试夹具；只读观测 + 既有 V6PlayUnit 真单位前置/SimulatePlay 真战术）
    //  产品口径（alias_fix 报告）：RuleCore.HasConcussiveTrait(u)=u.Has("concussion")||u.Has("concussive")，DeclareAttack 主攻击 :7459 与反击 :17614 均读它；
    //    Atom v8/v6 只写规范键 concussive（无 legacy 镜像、无 legacy TempBuff）。静态卡面/GivePayload legacy 仍可由 reader 读到。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>别名/眩晕见证专用只读快照：属性 + faceDown/exhausted/alive/remnant + concussive 与 legacy concussion 分别 KwValue/Has + stun + 全部 Keywords 字典 + V7Temps/V7Recs 全量。</summary>
    static string ConcSnap(UnitState u)
    {
        if (u == null) return "unit=null";
        var keys = new List<string>();
        if (u.Keywords != null) keys.AddRange(u.Keywords.Keys);
        keys.Sort(StringComparer.Ordinal);
        var sb = new StringBuilder();
        sb.Append("id=").Append(u.Card != null ? u.Card.Id : "?").Append(" name=").Append(u.Name ?? "?")
          .Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth).Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack)
          .Append(" armour=").Append(u.Armor).Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" faceDown=").Append(u.FaceDown ? 1 : 0)
          .Append(" exhausted=").Append(u.Exhausted ? 1 : 0).Append(" remnant=").Append(u.IsRemnant ? 1 : 0)
          .Append(" stunned=").Append(u.IsStunned ? 1 : 0).Append(" isStunned=").Append(u.IsStunned ? 1 : 0).Append(" unstunnable=").Append(RuleCore.StunBlockedByTraits(u) ? 1 : 0);
        sb.Append(" concussive[kw=").Append(u.KwValue("concussive")).Append(" has=").Append(u.Has("concussive") ? 1 : 0).Append(" ·legacyConcussion[kw=").Append(u.KwValue("concussion")).Append(" has=").Append(u.Has("concussion") ? 1 : 0).Append("] ·stun[kw=").Append(u.KwValue("stun")).Append(" has=").Append(u.Has("stun") ? 1 : 0).Append(" isStunned=").Append(u.IsStunned ? 1 : 0).Append(']');
        sb.Append(" hasConcussiveTrait=").Append(RuleCore.HasConcussiveTrait(u) ? 1 : 0);
        sb.Append(" keywords=").Append(keys.Count).Append('{');
        for (int i = 0; i < keys.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(keys[i]).Append('=').Append(u.Keywords[keys[i]]);
        }
        sb.Append("} ").Append(V7Temps(u)).Append(' ').Append(V7Recs(u));
        return sb.ToString();
    }

    static string ConcSeat(BattleContext ctx, int seat)
    {
        if (ctx == null || ctx.Players == null || seat < 0 || seat > 1) return " (bad seat)";
        var sb = new StringBuilder();
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[seat].Board[s];
            if (u == null) continue;
            sb.Append(" [p").Append(seat).Append("s").Append(s).Append(' ').Append(ConcSnap(u)).Append(']');
        }
        return sb.Length == 0 ? " (none)" : sb.ToString();
    }

    static string ConcBoard(BattleContext ctx)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++) sb.Append(ConcSeat(ctx, p));
        return sb.Length == 0 ? " (none)" : sb.ToString();
    }

    /// <summary>只读计数：ctx.Events[from..] 里含 needle 的事件条数（用于「打晕了（Concussion）」恰一次/零次判读）。</summary>
    static int ConcCountEvents(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null || string.IsNullOrEmpty(needle)) return 0;
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i];
            if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++;
        }
        return n;
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_CONCUSSIVE_AM45：旧 v6 永久规范键 concussive → 真攻击消费 → 敌方督军真眩晕（修复前旧 v6 只写规范键、主攻只读 legacy ⇒ 此链必失败）
    //  前置（既有 V6PlayUnit→drv.SimulatePlay 真手牌）：ASH62 Dire Avenger（Infantry，raw 4 费 atk2/rng4/arm0/hp4；静态 Waystone/Shuriken 2；无 concussive/legacy）＋旁观 SW5 Hunting Wolf（1 费 Beast 2/0/0/2，可兼吸收 AI 攻击）。
    //  真战术 AM45 Thunderous Charge（2 费，targeted=1，v6 永久 lane）：drv.SimulatePlay(idx, ASH62槽) → ASH62 Attack2→4、RangedAttack4→6、Armour0/Health4/4 不变；
    //    **只写规范 `concussive` KwValue0→1 / Has=True，legacy `concussion` KwValue0/Has=False**；TraitEffects 恰1条 `concussive:v1·bt3·t0·extr0·perm0·W2=1`，TempBuffs0；旁观/双方督军/敌部队不变；exec1 steps2 buffed2 applied0 stunned0 declined0 drift0；cast 阶段不应有眩晕日志/敌督军 stun0。
    //  回合：EndTurn → 0.8s → SimulateAiTurn → SettleLocalTurnStart（ResetClock 配对+1.8s）→ Pump/0.6s/Pump。ASH62 若被 AI 打死去打 `ATOM_CONCUSSIVE_AM45_NOT_HIT_ATTACKER_DEAD`（重跑换局）；存活 expect Exhausted=False、未晕、CanAttackNow(melee/ranged)=0（RuleCodes.OK）。
    //  真攻击入口：SimulateOpenCommand(ASH62当前槽) → HasCommand(Melee) 优先（无近战才回落 Ranged，并如实记 fallbackRanged）→ SimulateCommand(kind) → SimulateResolve(敌方督军槽 BoardSpec.WarlordSlot=4) → Pump+1.5s+Pump。
    //  期望 AFTER_ATTACK：simCode=0；敌方督军 **hp −6（近战：Shuriken 2 先追加 + 主角近战 4；Ranged 回落则 2+6=8）** 且存活；`Has("stun")=True IsStunned=True KwValue("stun")>=1`（首次 AddKeyword(stun,1) 期望恰 1）；ctx.Events 出现 `打晕了（Concussion）` 恰 1 条（含 `<敌方督军名> 被 Dire Avenger 打晕了（Concussion）`）；Shuriken 日志 1 条、反击日志可能 1 条（若敌督军反击，ASH62 hp4 可能下降但期望存活）。
    //  AFTER_ATTACK 的 ASH62：仍带规范 `concussive` KwValue1/Has True、legacy `concussion` KwValue0/Has False、TraitEffects 仍仅1条 t0、TempBuffs0；Attack/Ranged 仍 4/6；原子计数攻击前后不变（仍 exec1 steps2 buffed2）。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomConcussiveAm45(BattleDriver drv)
    {
        string fx = "ATOM_CONCUSSIVE_AM45"; string cardId = "AM45";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null") + " desc=" + (c.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV6Plan(c));
        L(fx + " ruleReader: RuleCore.HasConcussiveTrait(null)=" + RuleCore.HasConcussiveTrait(null) + " (expect False; runtime canonical concussive read by DeclareAttack main + counter)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + ConcSnap(wMy) + "] foeWarlord[" + ConcSnap(wFoe) + "]");
        L(fx + " boardOpening:" + ConcBoard(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0 in fresh process)");
        // ① 真手牌：ASH62 点定目标 + SW5 旁观/诱饵（费用 4+1=5；RaiseEnergy20 后再付 AM45 2）
        var vTgt = new V7Unit { Id = "ASH62" };
        var vBy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "TargetInfantryASH62", "ASH62", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderSW5", "SW5", vBy);
        if (vBy.U == null || vBy.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        int tgtSlot = SlotOf(ctx, me, vTgt.U);
        if (tgtSlot < 0 || tgtSlot == BoardSpec.WarlordSlot) { E(fx + ": ASH62 不在有效部队槽 slot=" + tgtSlot + " ⇒ 中止"); yield break; }
        string tgtBl = ConcSnap(vTgt.U), byBl = ConcSnap(vBy.U), myBl = ConcSnap(wMy), foeBl = ConcSnap(wFoe);
        int atk0 = vTgt.U.Attack, rng0 = vTgt.U.RangedAttack, hp0 = vTgt.U.Health;
        L(fx + " baselineBeforeCast: targetSlot=" + tgtSlot + " target(ASH62 Infantry)[" + tgtBl + "] bystander(SW5 Beast)[" + byBl + "] energy=" + ctx.Players[me].Energy + " counters[" + AtomCounters() + "]");
        L(fx + " baselineBeforeCastOthers: myWarlord[" + myBl + "] foeWarlord[" + foeBl + "] foeWarlordStunBefore=" + (wFoe.Has("stun") ? 1 : 0));
        // ② 真战术 AM45
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        string cBeforeCast = AtomCounters();
        int eBefore = ctx.Players[me].Energy; int hBefore = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + hBefore + " energyBefore=" + eBefore + " targetSlot=" + tgtSlot + " (chosen=ASH62 at own Board[slot]) countersBefore[" + cBeforeCast + "]");
        int code = drv.SimulatePlay(idx, tgtSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfterPlay = AtomCounters();
        int eAfterState = ctx.Players[me].Energy; int hAfterState = ctx.Players[me].Hand.Count;
        string tgtAfterPlay = ConcSnap(vTgt.U), byAfterPlay = ConcSnap(vBy.U), myAfterPlay = ConcSnap(wMy), foeAfterPlay = ConcSnap(wFoe);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int castStunLogs = ConcCountEvents(ctx, evPlay, "打晕了（Concussion）");
        bool foeStunnedAfterCast = wFoe.Has("stun") || wFoe.IsStunned;
        bool legacyAbsentAfterCast = !vTgt.U.Has("concussion") && vTgt.U.KwValue("concussion") == 0;
        bool canonicalOnlyAfterCast = vTgt.U.Has("concussive") && vTgt.U.KwValue("concussive") == 1 && legacyAbsentAfterCast && vTgt.U.TraitEffects != null && vTgt.U.TraitEffects.Count == 1 && vTgt.U.TempBuffs != null && vTgt.U.TempBuffs.Count == 0;
        bool grantOk = code == RuleCodes.OK && vTgt.U.Attack == atk0 + 2 && vTgt.U.RangedAttack == rng0 + 2 && vTgt.U.Armor == 0 && vTgt.U.Health == hp0 && canonicalOnlyAfterCast && RuleCore.HasConcussiveTrait(vTgt.U);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + eBefore + "→" + eAfterState + " handCount=" + hBefore + "→" + hAfterState + " targetSlot=" + tgtSlot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[tgtSlot], vTgt.U)
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " castStunLogs=" + castStunLogs + " foeWarlordStunnedAfterCast=" + foeStunnedAfterCast + " canonicalOnlyAfterCast=" + canonicalOnlyAfterCast + " grantOk=" + grantOk + " countersBefore[" + cBeforeCast + "] countersAfter[" + cAfterPlay + "]");
        L(fx + "_AFTER_PLAY_STATE target[" + tgtAfterPlay + "] bystander[" + byAfterPlay + "] myWarlord[" + myAfterPlay + "] foeWarlord[" + foeAfterPlay + "]");
        L(fx + " boardAfterCast:" + ConcBoard(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK || !grantOk) { E(fx + "_NOT_HIT_AM45_GRANT: 期望 ASH62 Attack+2/Ranged+2、只规范 concussive=1/legacy=0/记录1条t0/Temp0；实际 playCode=" + code + " target[" + tgtAfterPlay + "] counters[" + cAfterPlay + "] ⇒ 不再攻击，如实中止"); yield break; }
        if (castStunLogs > 0 || foeStunnedAfterCast) E(fx + "_NOT_HIT_PREMATURE_STUN_AT_CAST: AM45 授予阶段不应出现眩晕日志/敌督军 stun；实际 castStunLogs=" + castStunLogs + " foeStunned=" + foeStunnedAfterCast);
        // ③ 真过一轮：结束我方回合 → 对手 AI → 回到我方下回合开始
        if (ctx.Active != me) { E(fx + ": after cast active=" + ctx.Active + " != my=" + me + " ⇒ 中止"); yield break; }
        L(fx + " waitNextOwnTurn: drv.SimulateEndTurn() → 0.8s → drv.SimulateAiTurn() → SettleLocalTurnStart");
        drv.SimulateEndTurn();
        yield return new WaitForSeconds(0.8f);
        L(fx + " afterOwnEndTurn: turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " target[" + ConcSnap(vTgt.U) + "] foeWarlord[" + ConcSnap(wFoe) + "]");
        if (!ctx.IsOver && ctx.Active != me)
        {
            L(fx + " aiTurn: drv.SimulateAiTurn()");
            drv.SimulateAiTurn();
        }
        if (!ctx.IsOver && ctx.Active == me) yield return SettleLocalTurnStart(drv);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        RuleCore.PumpActionQueues(ctx);
        string cAtNext = AtomCounters();
        int atkSlot = SlotOf(ctx, me, vTgt.U);
        bool attackerAliveAtNext = vTgt.U.IsAlive && atkSlot >= 0;
        L(fx + "_AT_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " attackerSlot=" + atkSlot + " attackerAlive=" + attackerAliveAtNext + " attackerExhausted=" + vTgt.U.Exhausted + " counters[" + cAtNext + "]");
        L(fx + "_AT_NEXT_OWN_TURN_STATE attacker[" + ConcSnap(vTgt.U) + "] bystander(SW5)[" + ConcSnap(vBy.U) + "] myWarlord[" + ConcSnap(wMy) + "] foeWarlord[" + ConcSnap(wFoe) + "]");
        L(fx + " boardAtNextOwnTurn:" + ConcBoard(ctx));
        if (ctx.IsOver) { E(fx + "_NOT_HIT_BATTLE_OVER: 过一轮后对局已结束 winner=" + ctx.Winner + " ⇒ 不攻击，如实中止"); yield break; }
        if (ctx.Active != me) { E(fx + "_NOT_HIT_NOT_MY_TURN: 过一轮后 active=" + ctx.Active + " != my=" + me + " ⇒ 不攻击，如实中止"); yield break; }
        if (!attackerAliveAtNext) { E(fx + "_NOT_HIT_ATTACKER_DEAD: 过对手回合后 ASH62 不在场或已死（slot=" + atkSlot + " hp=" + vTgt.U.Health + "/" + vTgt.U.MaxHealth + "）⇒ 无法真攻击，请重跑换局；AM45 授予读数见 AFTER_PLAY，非伪造"); yield break; }
        if (vTgt.U.Exhausted || vTgt.U.IsStunned) E(fx + "_NOT_HIT_ATTACKER_NOT_READY: 下回合 ASH62 期望 Exhausted=False/未晕；实际 exhausted=" + vTgt.U.Exhausted + " isStunned=" + vTgt.U.IsStunned + "（仍按产品选择器实测，若不可用则如实中止）");
        // ④ 真攻击：打开指令 → 选 Melee（优先）→ 点敌方督军槽 → 结算
        int canMelee = RuleCore.CanAttackNow(ctx, me, atkSlot, false);
        int canRanged = RuleCore.CanAttackNow(ctx, me, atkSlot, true);
        bool exhaustedAtNext = vTgt.U.Exhausted;
        string attackerBeforeAttack = ConcSnap(vTgt.U); string targetBeforeAttack = ConcSnap(wFoe);
        int foeHpBefore = wFoe.Health;
        string cBeforeAttack = AtomCounters();
        bool opened = drv.SimulateOpenCommand(atkSlot);
        bool hasMelee = drv.HasCommand(AttackKind.Melee);
        bool hasRanged = drv.HasCommand(AttackKind.Ranged);
        AttackKind kind = hasMelee ? AttackKind.Melee : AttackKind.Ranged;
        bool kindOk = hasMelee || hasRanged;
        bool fallbackRanged = !hasMelee && hasRanged;
        int targetSlot = BoardSpec.WarlordSlot;
        L(fx + "_ATTACK_SELECTOR attackOpened=" + opened + " hasMelee=" + hasMelee + " hasRanged=" + hasRanged + " pick=" + kind + " kindOk=" + kindOk + " fallbackRanged=" + fallbackRanged + " canAttackNowMelee=" + canMelee + " canAttackNowRanged=" + canRanged + " attackerExhausted=" + vTgt.U.Exhausted + " attackerSlot=" + atkSlot + " targetSeat=" + foe + " targetSlot=" + targetSlot + " target[" + targetBeforeAttack + "]");
        if (!opened || !kindOk) { E(fx + "_NOT_HIT_ATTACK_SELECTOR_UNAVAILABLE: attackOpened=" + opened + " hasMelee=" + hasMelee + " hasRanged=" + hasRanged + " canAttackNowMelee=" + canMelee + " canAttackNowRanged=" + canRanged + " ⇒ 不攻击，如实记录"); if (opened) drv.SimulateDeselect(); yield break; }
        int evAtk = ctx.Events.Count;
        L(fx + "_ATTACK_EXECUTE attackerSlot=" + atkSlot + " kind=" + kind + " targetSeat=" + foe + " targetSlot=" + targetSlot + " energy=" + ctx.Players[me].Energy + " countersBefore[" + cBeforeAttack + "] attackerBefore[" + attackerBeforeAttack + "] targetBefore[" + targetBeforeAttack + "]");
        drv.SimulateCommand(kind);
        int rcode = drv.SimulateResolve(targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        // ⑤ 攻击后只读：敌方督军眩晕 + ASH62 规范键仍在
        string cAfterAttack = AtomCounters();
        int slotAfterAtk = SlotOf(ctx, me, vTgt.U);
        bool attackerAliveAfter = vTgt.U.IsAlive && slotAfterAtk >= 0;
        UnitState ashNow = slotAfterAtk >= 0 ? ctx.Players[me].Board[slotAfterAtk] : null;
        string attackerAfterAttack = ConcSnap(ashNow ?? vTgt.U);
        UnitState foeNow = ctx.Players[foe].Board[targetSlot];
        string targetAfterAttack = ConcSnap(foeNow);
        int foeHpAfter = foeNow != null ? foeNow.Health : -1;
        int hpDrop = foeHpBefore - foeHpAfter;
        bool targetStunned = foeNow != null && foeNow.Has("stun") && foeNow.IsStunned;
        int stunKw = foeNow != null ? foeNow.KwValue("stun") : -1;
        bool targetAlive = foeNow != null && foeNow.IsAlive;
        int attackStunLogs = ConcCountEvents(ctx, evAtk, "打晕了（Concussion）");
        string stunLines = Gof72UiEventLines(ctx, evAtk, "打晕了（Concussion）");
        string shurikenLines = Gof72UiEventLines(ctx, evAtk, "Shuriken");
        string counterLines = Gof72UiEventLines(ctx, evAtk, "反击");
        string atomAtk = AtomEngineEvents(ctx, evAtk);
        bool canonicalKept = ashNow != null && ashNow.Has("concussive") && ashNow.KwValue("concussive") == 1 && !ashNow.Has("concussion") && ashNow.KwValue("concussion") == 0 && ashNow.TraitEffects != null && ashNow.TraitEffects.Count == 1 && ashNow.TempBuffs != null && ashNow.TempBuffs.Count == 0;
        L(fx + "_AFTER_ATTACK attackOpened=" + opened + " kindOk=" + kindOk + " attackKind=" + kind + " fallbackRanged=" + fallbackRanged + " simCode=" + rcode + " attackerSlot=" + atkSlot + " targetSlot=" + targetSlot + " attackerAliveAfter=" + attackerAliveAfter + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[foe].Board[targetSlot], foeNow) + " targetAlive=" + targetAlive + " targetHp=" + foeHpBefore + "→" + foeHpAfter + " targetHpDrop=" + hpDrop + " targetHasStun=" + targetStunned + " targetIsStunned=" + (foeNow != null && foeNow.IsStunned) + " targetStunKw=" + stunKw + " targetHasConcussive=" + (foeNow != null && RuleCore.HasConcussiveTrait(foeNow)) + " attackStunLogs=" + attackStunLogs + " canonicalKeptOnAttacker=" + canonicalKept + " countersBefore[" + cBeforeAttack + "] countersAfter[" + cAfterAttack + "]");
        L(fx + "_AFTER_ATTACK_STATE attacker[" + attackerAfterAttack + "] target[" + targetAfterAttack + "] bystander(SW5)[" + ConcSnap(vBy.U) + "] myWarlord[" + ConcSnap(wMy) + "]");
        L(fx + " boardAfterAttack:" + ConcBoard(ctx));
        L(fx + " atomEventsAfterAttack:" + atomAtk + " (expect none: concussive consumption is RuleCore DeclareAttack, no extra atom execution)");
        L(fx + " attackStunLines:" + stunLines);
        L(fx + " attackShurikenLines:" + shurikenLines);
        L(fx + " attackCounterLines:" + counterLines);
        L(fx + " eventsAfterAttack:" + EventsSince(ctx, evAtk));
        if (!targetAlive || !targetStunned || stunKw < 1) E(fx + "_NOT_HIT_TARGET_NOT_STUNNED: 期望真攻击后敌方督军存活且 Has(stun)/IsStunned/KwValue(stun)>=1；实际 alive=" + targetAlive + " stunned=" + targetStunned + " stunKw=" + stunKw + " hp=" + foeHpAfter + " simCode=" + rcode + " ⇒ 规范 concussive 可能未被消费，按实际记录");
        if (attackStunLogs != 1) E(fx + "_NOT_HIT_STUN_LOG_COUNT: 期望攻击事件含「打晕了（Concussion）」恰 1 条，实际=" + attackStunLogs + " lines=" + stunLines);
        if (attackerAliveAfter && !canonicalKept) E(fx + "_NOT_HIT_ATTACKER_CANONICAL_LOST: ASH62 存活但规范 concussive=1/legacy0/记录1/Temp0 不成立；见 attackerAfterAttack");
        if (!attackerAliveAfter) L(fx + "_NOTE_ATTACKER_DIED_FROM_COUNTER: ASH62 攻击后不在场或已死（hp=" + vTgt.U.Health + "）⇒ 仍以敌方真实眩晕判消费；其永久键/记录随死亡的实际读值见 attackerAfterAttack");
        L(fx + "_RESULT fixture=" + fx + " card=AM45 targetUnit=ASH62 attackerSlotAtNext=" + atkSlot + " attackOpened=" + opened + " kindOk=" + kindOk + " hasMelee=" + hasMelee + " hasRanged=" + hasRanged + " attackKind=" + kind + " fallbackRanged=" + fallbackRanged + " simCode=" + rcode
            + " canAttackNowMelee=" + canMelee + " canAttackNowRanged=" + canRanged + " attackerExhaustedAtNext=" + (exhaustedAtNext ? "True" : "False") + " attackerAliveAfterAttack=" + attackerAliveAfter + " targetSeat=" + foe + " targetSlot=" + targetSlot
            + " playCode=" + code + " energyCast=" + eBefore + "→" + eAfterState + " energyAfterAttack=" + ctx.Players[me].Energy + " handCountAtCast=" + hBefore + "→" + hAfterState + " grantOk=" + grantOk + " castStunLogs=" + castStunLogs + " foeStunnedAfterCast=" + foeStunnedAfterCast
            + " attackerBeforeCast[" + tgtBl + "] attackerAfterCast[" + tgtAfterPlay + "] attackerBeforeAttack[" + attackerBeforeAttack + "] attackerAfterAttack[" + attackerAfterAttack + "]"
            + " bystanderBeforeCast[" + byBl + "] bystanderAfterCast[" + byAfterPlay + "] bystanderAfterAttack[" + ConcSnap(vBy.U) + "]"
            + " targetBeforeCast[" + foeBl + "] targetAfterCast[" + foeAfterPlay + "] targetBeforeAttack[" + targetBeforeAttack + "] targetAfterAttack[" + targetAfterAttack + "]"
            + " enemyWarlordHpBefore=" + foeHpBefore + " enemyWarlordHpAfter=" + foeHpAfter + " enemyWarlordHpDrop=" + hpDrop + " enemyWarlordAlive=" + targetAlive + " enemyWarlordHasStun=" + targetStunned + " enemyWarlordIsStunned=" + (foeNow != null && foeNow.IsStunned) + " enemyWarlordStunKw=" + stunKw + " enemyWarlordBlockedByUnstunnable=" + (foeNow != null && RuleCore.StunBlockedByTraits(foeNow))
            + " canonicalKeptOnAttacker=" + canonicalKept + " attackStunLogs=" + attackStunLogs + " attackStunLines=[" + stunLines + "] attackShurikenLines=[" + shurikenLines + "] attackCounterLines=[" + counterLines + "]"
            + " myWarlordBeforeCast[" + myBl + "] myWarlordAfterAttack[" + ConcSnap(wMy) + "]" + " countersInitial[" + cInit + "] countersAfterCast[" + cAfterPlay + "] countersBeforeAttack[" + cBeforeAttack + "] countersAfterAttack[" + cAfterAttack + "]"
            + " atomEventsAfterCast=[" + atomCast + "] atomEventsAfterAttack=[" + atomAtk + "] NOTE=AM45_v6_permanent_canonical_concussive_consumed_by_real_DeclareAttack");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_CONCUSSIVE_GSC69：真伏击（GSC69 Jackal Outrider，3 费 Vehicle atk2/rng4/hp4）→ v8 原子 ca40 buffSelf 只写规范 flank/blast/concussive 三条限时 → 同次真攻击眩晕敌方督军 → 回合末精确到期
    //  真手牌 SimulatePlay(GSC69,0) 只面朝下上场：期望 playCode=0、energy（RaiseEnergy20→可选诱饵 SW5 1 → GSC69 cast 前19→16；无诱饵则20→17）为实扣、landedSlot 动态、FaceDown=True、hasAmbush=True、flank/blast/concussive/legacy 全无、TraitEffects0、TempBuffs0、计数全0、无原子日志。
    //  另真出 SW5 Hunting Wolf（1 费 Beast，既有 V6PlayUnit）作诱饵吸收 AI 攻击，提高面朝下的 GSC69 活到己方下回合的概率（不改规则；若仍被 AI 翻开/打死见 _NOT_HIT_REVEALED/_NOT_HIT_ATTACKER_DEAD，重跑换局）。
    //  真过轮：SimulateEndTurn →0.8s→ 若 active!=me drv.SimulateAiTurn() → 若回到我方 SettleLocalTurnStart（ResetClock+1.8s）→Pump/0.6s/Pump。下回合期望 active=me、GSC69 仍存活且在 board（动态 SlotOf）、FaceDown=True、Has("ambush")=True、Exhausted=False、CanAttackNow(melee/ranged)=OK。
    //  真攻击入口：SimulateOpenCommand(slot) → HasCommand(Melee) 优先（无近战才回落 Ranged，记 fallbackRanged）→ SimulateCommand(kind) → SimulateResolve(敌方督军槽 BoardSpec.WarlordSlot=4) → Pump+1.5s+Pump。
    //  期望 AFTER_ATTACK：simCode=0；GSC69 翻开 FaceDown=False、ambush 已消耗 KwValue0/Has False、无 legacy `concussion`；
    //    规范 **flank=1、blast=2、concussive=1**（Has 真；HasConcussiveTrait=True）；Keywords 字典恰3项；TraitEffects.Count=3（`flank:v1·bt3·t1…;blast:v2·bt3·t1…;concussive:v1·bt3·t1…` 各 StructuredW2=1）；
    //    TempBuffs.Count=3（纯关键词条 `flank=1·kw·own<me>·tow<me>·myNext0·oppNext0·perm0·extr0·rec(flank,t1,v1)`、`blast=2…rec(blast,t1,v2)`、`concussive=1…rec(concussive,t1,v1)`；无 legacy TempBuff、无 stat 条）；
    //    原子计数增量 **executions+1 steps+3 buffed+3** applied0 stunned0 declined0 drift0；atomEventsAfterAttack 3 条 v8 日志 step0/1/2 + 汇总 buffHits=3（不含 legacy/「另镜像」）。
    //    GSC69 属性基线 Attack2/Ranged4/Armour0/Health4（TempBuffs 只挂词不改数值）；敌督军 **近战期望 hp H→H−2**（Ranged 回落则 −4）且存活、`Has("stun")=True IsStunned=True KwValue("stun")>=1`、攻击段 ctx.Events 出现 `打晕了（Concussion）` 恰1条（真消费规范键；修复前只镜像时此处靠 legacy，删镜像后仍必须真晕）。
    //    GSC69 可能吃敌方督军反击掉血（期望存活 hp=2 左右，若死打 `_NOTE_ATTACKER_DIED_AFTER_ATTACK`，以日志为准）。
    //  再真结束己方回合 V7FinishOwnTurn（EndTurn+Pump，untilEndOfTurn 到期撤）立即读 `_AFTER_ENDTURN`，再等1.5s读 settled：期望 GSC69（若存活）规范三词全 absent `KwValue=0/Has=False`、legacy `concussion` 从未存在=0、TraitEffects.Count=0、TempBuffs.Count=0、Keywords.Count=0（ambush 已消耗不回）、Attack2/Ranged4 不变；Events 含 `回合末：3 条「本回合」增益到期`、原子计数仍 exec1 steps3 buffed3 不增。若 GSC69 已死则 `ATOM_CONCUSSIVE_GSC69_NOTE_ATTACKER_GONE_AT_EXPIRY`（到期逻辑 Editor B501 已覆，Player 如实记录）。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomConcussiveGsc69(BattleDriver drv)
    {
        string fx = "ATOM_CONCUSSIVE_GSC69"; string cardId = "GSC69";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var c = FindCard(cardId);
        if (c == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + c.Id + " name=" + c.Name + " cost=" + c.Cost + " isUnit=" + c.IsUnit + " cardType=" + c.CardType + " keywordId=" + c.KeywordId + " hasActive=" + c.HasActiveAbility + " targeted=" + c.Targeted + " subtype=" + (c.Subtype ?? "null") + " desc=" + (c.Desc ?? ""));
        L(fx + " ruleReader: RuleCore.HasConcussiveTrait(null)=" + RuleCore.HasConcussiveTrait(null) + " (expect False; atom v8 writes canonical concussive only; legacy concussion must stay absent)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string myBaseline = ConcSnap(wMy); string foeBaseline = ConcSnap(wFoe);
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + ConcSnap(wMy) + "] foeWarlord[" + ConcSnap(wFoe) + "]");
        L(fx + " boardOpening:" + ConcBoard(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyPlay[" + cInit + "] (expect all 0 in fresh process)");
        // ① 可选但默认启用的诱饵真卡 SW5（仅用既有 V6PlayUnit→SimulatePlay 上场；费1）
        var vDecoy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "BystanderDecoySW5", "SW5", vDecoy);
        if (vDecoy.U == null || vDecoy.Slot < 0) { E(fx + ": 诱饵 SW5 没上场 ⇒ 如实中止（不伪造读数）"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        L(fx + " decoyReady: SW5 slot=" + vDecoy.Slot + " self[" + ConcSnap(vDecoy.U) + "] energy=" + ctx.Players[me].Energy + " counters[" + AtomCounters() + "]");
        // ② 真手牌 GSC69：面朝下上场（PlayCard 不发 ambush）
        string cBeforePlay = AtomCounters();
        int evPlay = ctx.Events.Count;
        var inst = AddToHand(ctx, me, c);
        int idx = HandIndexOf(ctx, me, inst);
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " slotArg=0 countersBeforePlay[" + cBeforePlay + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        var u = FindOnBoard(ctx, me, cardId);
        int slot = SlotOf(ctx, me, u);
        string cAfterPlay = AtomCounters();
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string afterPlay = ConcSnap(u);
        int baseAtk = u != null ? u.Attack : -1; int baseRng = u != null ? u.RangedAttack : -1; int baseArmor = u != null ? u.Armor : -1; int baseHp = u != null ? u.Health : -1; int baseMaxHp = u != null ? u.MaxHealth : -1;
        bool wordsCleanAtPlay = u != null && u.FaceDown && u.Has("ambush") && !u.Has("flank") && !u.Has("blast") && !u.Has("concussive") && !u.Has("concussion") && u.KwValue("concussive") == 0 && u.KwValue("concussion") == 0 && u.TraitEffects != null && u.TraitEffects.Count == 0 && u.TempBuffs != null && u.TempBuffs.Count == 0;
        string atomPlay = AtomEngineEvents(ctx, evPlay);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " landedSlot=" + slot + " onBoard=" + (u != null) + " faceDown=" + (u != null && u.FaceDown) + " hasAmbush=" + (u != null && u.Has("ambush")) + " wordsCleanAtPlay=" + wordsCleanAtPlay
            + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " countersBeforePlay[" + cBeforePlay + "] countersAfterPlay[" + cAfterPlay + "] self[" + afterPlay + "]");
        L(fx + " atomEventsAfterPlay:" + atomPlay + " (expect none: PlayCard itself does not fire ambush)");
        if (u == null || slot < 0) { E(fx + ": GSC69 没上场 ⇒ 如实中止"); yield break; }
        if (code != RuleCodes.OK || !wordsCleanAtPlay) { E(fx + "_NOT_HIT_AMBUSH_PLAY_STATE: 期望 code=0 面朝下仅 ambush、无临时规范/遗留词、无记录/Temp、计数0；实际 code=" + code + " self[" + afterPlay + "] counters[" + cAfterPlay + "]"); yield break; }
        if (ctx.Active != me) { E(fx + ": after play active=" + ctx.Active + " != my=" + me + " ⇒ 中止"); yield break; }
        // ③ 真过一轮：结束我方回合 → 对手 AI → 下回合我方开始
        L(fx + " waitNextOwnTurn: drv.SimulateEndTurn() → 0.8s → drv.SimulateAiTurn() → SettleLocalTurnStart");
        drv.SimulateEndTurn();
        yield return new WaitForSeconds(0.8f);
        L(fx + " afterOwnEndTurnBeforeAi: turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " self[" + ConcSnap(u) + "] decoy[" + ConcSnap(vDecoy.U) + "]");
        if (!ctx.IsOver && ctx.Active != me)
        {
            L(fx + " aiTurn: drv.SimulateAiTurn()（对手回合：若 AI 攻击了面朝下的 GSC69，原版只在卡主自己回合翻开才触发伏击 ⇒ 对手回合只翻开/可能打死，不结算本题）");
            drv.SimulateAiTurn();
        }
        if (!ctx.IsOver && ctx.Active == me) yield return SettleLocalTurnStart(drv);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(0.6f);
        RuleCore.PumpActionQueues(ctx);
        string cAtNext = AtomCounters();
        int slotNext = SlotOf(ctx, me, u);
        bool aliveAtNext = slotNext >= 0 && u.IsAlive && ReferenceEquals(ctx.Players[me].Board[slotNext], u);
        L(fx + "_AT_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " originalSlot=" + slot + " currentSlot=" + slotNext + " attackerAliveOnBoard=" + aliveAtNext + " counters[" + cAtNext + "]");
        L(fx + "_AT_NEXT_OWN_TURN_STATE attacker[" + ConcSnap(u) + "] decoy(SW5)[" + ConcSnap(vDecoy.U) + "] myWarlord[" + ConcSnap(wMy) + "] foeWarlord[" + ConcSnap(wFoe) + "]");
        L(fx + " boardAtNextOwnTurn:" + ConcBoard(ctx));
        if (ctx.IsOver) { E(fx + "_NOT_HIT_BATTLE_OVER: 过一轮后对局已结束 winner=" + ctx.Winner + " ⇒ 不攻击，如实记录"); yield break; }
        if (!aliveAtNext)
        {
            if (u.IsAlive) E(fx + "_NOT_HIT_ATTACKER_NOT_FOUND: 过对手回合后 GSC69 对象仍存活但不在我方棋盘（可能已变形/回手）originalSlot=" + slot + " currentSlot=" + slotNext);
            else E(fx + "_NOT_HIT_ATTACKER_DEAD: 过对手回合后 GSC69 已死（hp=" + u.Health + "/" + u.MaxHealth + "）⇒ 无法由其攻击触发伏击，请重跑换局；lastSelf[" + ConcSnap(u) + "] counters[" + cAtNext + "]");
            yield break;
        }
        if (ctx.Active != me) { E(fx + "_NOT_HIT_NOT_MY_TURN: 过一轮后 active=" + ctx.Active + " != my=" + me + " ⇒ 不攻击，如实记录"); yield break; }
        if (!u.FaceDown || !u.Has("ambush"))
        {
            E(fx + "_NOT_HIT_REVEALED: 过对手回合后 GSC69 已被翻开/ambush 已消耗（faceDown=" + u.FaceDown + " hasAmbush=" + u.Has("ambush") + "）⇒ 原版只在卡主自己回合翻开才触发，本次伏击不结算；原子计数应仍全0 counters[" + cAtNext + "] self[" + ConcSnap(u) + "] ⇒ 环境未命中，请重跑换局");
            yield break;
        }
        slot = slotNext;
        u = ctx.Players[me].Board[slot];
        // ④ 真攻击：打开指令 → Melee 优先 → 点敌方督军槽4 → 结算（翻面触发 ambush → v8 → 同次攻击伤害+规范 concussive 眩晕）
        int canMelee = RuleCore.CanAttackNow(ctx, me, slot, false);
        int canRanged = RuleCore.CanAttackNow(ctx, me, slot, true);
        bool exhaustedAtNext = u.Exhausted;
        string attackerBeforeAttack = ConcSnap(u);
        string targetBeforeAttack = ConcSnap(wFoe);
        int foeHpBefore = wFoe.Health;
        string cBeforeAttack = AtomCounters();
        Gof72UiAtom aBefore = Gof72UiAtomNow();
        bool opened = drv.SimulateOpenCommand(slot);
        bool hasMelee = drv.HasCommand(AttackKind.Melee);
        bool hasRanged = drv.HasCommand(AttackKind.Ranged);
        AttackKind kind = hasMelee ? AttackKind.Melee : AttackKind.Ranged;
        bool kindOk = hasMelee || hasRanged;
        bool fallbackRanged = !hasMelee && hasRanged;
        int targetSlot = BoardSpec.WarlordSlot;
        L(fx + "_ATTACK_SELECTOR attackOpened=" + opened + " hasMelee=" + hasMelee + " hasRanged=" + hasRanged + " pick=" + kind + " kindOk=" + kindOk + " fallbackRanged=" + fallbackRanged + " canAttackNowMelee=" + canMelee + " canAttackNowRanged=" + canRanged + " attackerExhausted=" + u.Exhausted + " attackerSlot=" + slot + " targetSeat=" + foe + " targetSlot=" + targetSlot + " attackerBefore[" + attackerBeforeAttack + "] targetBefore[" + targetBeforeAttack + "] countersBefore[" + cBeforeAttack + "]");
        if (!opened || !kindOk) { E(fx + "_NOT_HIT_ATTACK_SELECTOR_UNAVAILABLE: attackOpened=" + opened + " hasMelee=" + hasMelee + " hasRanged=" + hasRanged + " canAttackNowMelee=" + canMelee + " canAttackNowRanged=" + canRanged + " ⇒ 不攻击，如实记录"); if (opened) drv.SimulateDeselect(); yield break; }
        int evAtk = ctx.Events.Count;
        drv.SimulateCommand(kind);
        int rcode = drv.SimulateResolve(targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        // ⑤ 攻击后即时只读：翻开/规范三词/记录/Temp 全量 + 敌方督军 hp/stun + 原子计数增量 + 事件原文
        string cAfterAttack = AtomCounters();
        Gof72UiAtom aAfter = Gof72UiAtomNow();
        bool atomDeltaOk = Gof72UiAtomDeltaOk(aBefore, aAfter, 1, 3, 3);
        int slotAfterAtk = SlotOf(ctx, me, u);
        bool attackerOnBoardAfter = slotAfterAtk >= 0 && u.IsAlive;
        UnitState uBoardAfter = slotAfterAtk >= 0 ? ctx.Players[me].Board[slotAfterAtk] : null;
        string attackerAfterAttack = ConcSnap(uBoardAfter ?? u);
        UnitState foeNow = ctx.Players[foe].Board[targetSlot];
        string targetAfterAttack = ConcSnap(foeNow);
        int foeHpAfter = foeNow != null ? foeNow.Health : -1;
        int hpDrop = foeHpBefore - foeHpAfter;
        bool targetStunned = foeNow != null && foeNow.Has("stun") && foeNow.IsStunned;
        int stunKw = foeNow != null ? foeNow.KwValue("stun") : -1;
        bool targetAlive = foeNow != null && foeNow.IsAlive;
        int kwCountAfter = u.Keywords != null ? u.Keywords.Count : -1;
        int recCountAfter = u.TraitEffects != null ? u.TraitEffects.Count : -1;
        int tempCountAfter = u.TempBuffs != null ? u.TempBuffs.Count : -1;
        int canonRecAfter = 0, legacyRecAfter = 0, canonTempAfter = 0, legacyTempAfter = 0;
        if (u.TraitEffects != null) for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r == null) continue; if (string.Equals(r.Trait, "concussion", StringComparison.Ordinal)) legacyRecAfter++; else if (string.Equals(r.Trait, "flank", StringComparison.Ordinal) || string.Equals(r.Trait, "blast", StringComparison.Ordinal) || string.Equals(r.Trait, "concussive", StringComparison.Ordinal)) canonRecAfter++; }
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var tb = u.TempBuffs[i]; if (tb == null) continue; if (string.Equals(tb.Name, "concussion", StringComparison.Ordinal)) legacyTempAfter++; else if (string.Equals(tb.Name, "flank", StringComparison.Ordinal) || string.Equals(tb.Name, "blast", StringComparison.Ordinal) || string.Equals(tb.Name, "concussive", StringComparison.Ordinal)) canonTempAfter++; }
        bool wordsAfterAttackOk = !u.FaceDown && !u.Has("ambush") && u.KwValue("ambush") == 0 && u.KwValue("flank") == 1 && u.KwValue("blast") == 2 && u.KwValue("concussive") == 1 && u.Has("concussive") && RuleCore.HasConcussiveTrait(u)
            && !u.Has("concussion") && u.KwValue("concussion") == 0 && kwCountAfter == 3 && recCountAfter == 3 && tempCountAfter == 3 && canonRecAfter == 3 && canonTempAfter == 3 && legacyRecAfter == 0 && legacyTempAfter == 0;
        int attackStunLogs = ConcCountEvents(ctx, evAtk, "打晕了（Concussion）");
        string stunLines = Gof72UiEventLines(ctx, evAtk, "打晕了（Concussion）");
        string attackKillLines = Gof72UiEventLines(ctx, evAtk, "反击");
        string atomAtk = AtomEngineEvents(ctx, evAtk);
        L(fx + "_AFTER_ATTACK attackOpened=" + opened + " kindOk=" + kindOk + " attackKind=" + kind + " fallbackRanged=" + fallbackRanged + " simCode=" + rcode + " attackerSlot=" + slot + " targetSlot=" + targetSlot + " attackerAliveOnBoardAfter=" + attackerOnBoardAfter + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[foe].Board[targetSlot], foeNow) + " targetAlive=" + targetAlive + " targetHp=" + foeHpBefore + "→" + foeHpAfter + " targetHpDrop=" + hpDrop + " targetHasStun=" + targetStunned + " targetIsStunned=" + (foeNow != null && foeNow.IsStunned) + " targetStunKw=" + stunKw + " attackStunLogs=" + attackStunLogs
            + " wordsAfterAttackOk=" + wordsAfterAttackOk + " kwCount=" + kwCountAfter + " traitRecs=" + recCountAfter + " tempBuffs=" + tempCountAfter + " canonRecs=" + canonRecAfter + " legacyRecs=" + legacyRecAfter + " canonTemps=" + canonTempAfter + " legacyTemps=" + legacyTempAfter + " atomDeltaOk=" + atomDeltaOk + " countersBeforeAttack[" + cBeforeAttack + "] countersAfterAttack[" + cAfterAttack + "] delta[" + Gof72UiAtomDelta(aBefore, aAfter) + "]");
        L(fx + "_AFTER_ATTACK_STATE attacker[" + attackerAfterAttack + "] target[" + targetAfterAttack + "] decoy(SW5)[" + ConcSnap(vDecoy.U) + "] myWarlord[" + ConcSnap(wMy) + "]");
        L(fx + " boardAfterAttack:" + ConcBoard(ctx));
        L(fx + " atomEventsAfterAttack:" + atomAtk);
        L(fx + " attackStunLines:" + stunLines);
        L(fx + " attackCounterLines:" + attackKillLines);
        L(fx + " eventsAfterAttack:" + EventsSince(ctx, evAtk));
        if (!targetAlive || !targetStunned || stunKw < 1) E(fx + "_NOT_HIT_TARGET_NOT_STUNNED: 期望同次真攻击后敌方督军存活且 Has(stun)/IsStunned/KwValue(stun)>=1；实际 alive=" + targetAlive + " stunned=" + targetStunned + " stunKw=" + stunKw + " hp=" + foeHpAfter + " simCode=" + rcode + " ⇒ 规范 concussive 未被消费或攻击未命中，按实际记录");
        if (attackStunLogs != 1) E(fx + "_NOT_HIT_STUN_LOG_COUNT: 期望攻击事件含「打晕了（Concussion）」恰1条，实际=" + attackStunLogs + " lines=" + stunLines);
        if (attackerOnBoardAfter && !wordsAfterAttackOk) E(fx + "_NOT_HIT_AFTER_ATTACK_WORDS: GSC69 存活但规范三词/记录3/Temp3/无legacy 的组合不成立；见 attackerAfterAttack 与 _AFTER_ATTACK 各计数");
        if (!atomDeltaOk) E(fx + "_NOT_HIT_ATOM_COUNTERS: 期望触发增量 exec+1 steps+3 buffed+3 其余0；实际 delta[" + Gof72UiAtomDelta(aBefore, aAfter) + "] countersAfter[" + cAfterAttack + "]");
        if (!attackerOnBoardAfter) L(fx + "_NOTE_ATTACKER_DIED_AFTER_ATTACK: GSC69 攻击/反击后不在场或已死（hp=" + u.Health + "）⇒ 敌方真实眩晕+atomic计数仍为准；后续到期面若已死只如实记状态");
        // ⑥ 真结束己方回合 + Pump：untilEndOfTurn 三条规范 TempBuff/记录到期；立即读一次，再等 1.5s 读 settled（AI 若已开始行动只影响存活/血量，不改变已到期事实）
        if (ctx.IsOver) { E(fx + "_NOT_HIT_BATTLE_OVER_BEFORE_ENDTURN: 攻击后对局已结束，无法读回合末到期"); yield break; }
        if (ctx.Active != me) { E(fx + "_NOT_HIT_NOT_MY_TURN_BEFORE_ENDTURN: 攻击后 active=" + ctx.Active + " != my=" + me + "，无法由我方结束回合读到 untilEndOfTurn 到期"); yield break; }
        int evEnd = ctx.Events.Count;
        Gof72UiAtom aBeforeEnd = Gof72UiAtomNow();
        V7FinishOwnTurn(drv);
        string cAfterEnd = AtomCounters();
        Gof72UiAtom aAfterEnd = Gof72UiAtomNow();
        bool countersFrozenAtEnd = Gof72UiAtomZeroDelta(aBeforeEnd, aAfterEnd);
        int slotAfterEnd = SlotOf(ctx, me, u);
        bool aliveAfterEnd = slotAfterEnd >= 0 && u.IsAlive;
        string afterEnd = ConcSnap(u);
        bool expiryOk = aliveAfterEnd && !u.Has("flank") && !u.Has("blast") && !u.Has("concussive") && !u.Has("concussion") && u.KwValue("flank") == 0 && u.KwValue("blast") == 0 && u.KwValue("concussive") == 0 && u.KwValue("concussion") == 0 && u.Attack == baseAtk && u.RangedAttack == baseRng && u.Armor == baseArmor
            && u.Keywords != null && u.Keywords.Count == 0 && u.TraitEffects != null && u.TraitEffects.Count == 0 && u.TempBuffs != null && u.TempBuffs.Count == 0;
        string expiryLines = Gof72UiEventLines(ctx, evEnd, "增益到期");
        string atomEnd = AtomEngineEvents(ctx, evEnd);
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " attackerStillOnBoardAlive=" + aliveAfterEnd + " attackerSlot=" + slotAfterEnd + " expiryOk=" + expiryOk + " countersFrozen=" + countersFrozenAtEnd + " countersBeforeEnd[" + Gof72UiAtomText(aBeforeEnd) + "] countersAfterEnd[" + Gof72UiAtomText(aAfterEnd) + "]");
        L(fx + "_AFTER_ENDTURN_STATE attacker[" + afterEnd + "] myWarlord[" + ConcSnap(wMy) + "] foeWarlord[" + ConcSnap(wFoe) + "]");
        L(fx + "_AFTER_ENDTURN_LOGS expiryLines=[" + expiryLines + "] atomEventsAfterEnd=" + atomEnd);
        L(fx + " boardAfterEndTurn:" + ConcBoard(ctx));
        L(fx + " eventsAfterEndTurn:" + EventsSince(ctx, evEnd));
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        string cAfterWait = AtomCounters();
        string afterWait = ConcSnap(u);
        L(fx + "_AFTER_ENDTURN_SETTLED turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " attackerAliveOnBoard=" + (SlotOf(ctx, me, u) >= 0 && u.IsAlive) + " attacker[" + afterWait + "] counters[" + cAfterWait + "]");
        if (!aliveAfterEnd) L(fx + "_NOTE_ATTACKER_GONE_AT_EXPIRY: 回合末读面时 GSC69 已不在场/已死（slot=" + slotAfterEnd + " hp=" + u.Health + "）⇒ Player 无法从其存活态读三词到期，仅以 Editor B501 为准；lastSnap[" + afterEnd + "]");
        else if (!expiryOk) E(fx + "_NOT_HIT_EXPIRY_NOT_CLEAN: 回合末期望 flank/blast/concussive 全撤、legacy 恒0、Keywords0/TraitEffects0/TempBuffs0、攻击属性回施放前基线；实际见 attacker[" + afterEnd + "]");
        L(fx + "_RESULT fixture=" + fx + " card=GSC69 unitName=" + (c.Name ?? "?") + " playCode=" + code + " energyCast=" + e0 + "→" + eAfter + " handCountAtCast=" + h0 + "→" + hAfter + " landedSlot=" + slot + " attackOpened=" + opened + " kindOk=" + kindOk + " hasMelee=" + hasMelee + " hasRanged=" + hasRanged + " attackKind=" + kind + " fallbackRanged=" + fallbackRanged + " simCode=" + rcode
            + " canAttackNowMelee=" + canMelee + " canAttackNowRanged=" + canRanged + " attackerExhaustedAtNext=" + (exhaustedAtNext ? "True" : "False") + " attackerOnBoardAfterAttack=" + attackerOnBoardAfter + " targetSeat=" + foe + " targetSlot=" + targetSlot
            + " baselineStatsAtPlay[atk=" + baseAtk + ",rng=" + baseRng + ",armour=" + baseArmor + ",hp=" + baseHp + "/" + baseMaxHp + "] wordsCleanAtPlay=" + wordsCleanAtPlay + " afterPlay[" + afterPlay + "] decoySW5AfterPlay[" + ConcSnap(vDecoy.U) + "]" + " countersInitial[" + cInit + "] countersAfterPlay[" + cAfterPlay + "] countersBeforeAttack[" + cBeforeAttack + "] countersAfterAttack[" + cAfterAttack + "]"
            + " attackerBeforeAttack[" + attackerBeforeAttack + "] attackerAfterAttack[" + attackerAfterAttack + "] attackerAfterOwnEndTurn[" + afterEnd + "] attackerAfterWait[" + afterWait + "]"
            + " targetBeforeAttack[" + targetBeforeAttack + "] targetAfterAttack[" + targetAfterAttack + "] enemyWarlordHpBefore=" + foeHpBefore + " enemyWarlordHpAfter=" + foeHpAfter + " enemyWarlordHpDrop=" + hpDrop + " enemyWarlordAlive=" + targetAlive + " enemyWarlordHasStun=" + targetStunned + " enemyWarlordIsStunned=" + (foeNow != null && foeNow.IsStunned) + " enemyWarlordStunKw=" + stunKw
            + " wordsAfterAttackOk=" + wordsAfterAttackOk + " kwCountAfter=" + kwCountAfter + " canonRecsAfter=" + canonRecAfter + " legacyRecsAfter=" + legacyRecAfter + " canonTempsAfter=" + canonTempAfter + " legacyTempsAfter=" + legacyTempAfter + " atomDeltaOk=" + atomDeltaOk + " deltaAfterAttack[" + Gof72UiAtomDelta(aBefore, aAfter) + "]"
            + " attackStunLogs=" + attackStunLogs + " attackStunLines=[" + stunLines + "] attackCounterLines=[" + attackKillLines + "]"
            + " expiryOk=" + expiryOk + " attackerAliveAtOwnEndTurn=" + aliveAfterEnd + " countersFrozenAtEnd=" + countersFrozenAtEnd + " expiryLines=[" + expiryLines + "] countersAfterEnd[" + cAfterEnd + "] countersAfterWait[" + cAfterWait + "]"
            + " myWarlordBaseline[" + myBaseline + "] myWarlordFinal[" + ConcSnap(wMy) + "] foeWarlordBaseline[" + foeBaseline + "] foeWarlordAfterAttack[" + targetAfterAttack + "] atomEventsAfterPlay=[" + atomPlay + "] atomEventsAfterAttack=[" + atomAtk + "] atomEventsAfterEnd=[" + atomEnd + "] NOTE=v8_ambush_canonical_concussive_stuns_on_same_attack_then_expires_on_endturn");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话497 · 第五棒 · 原子引擎 v10 lane `tactic_body_positive_stats`（参数化正向属性增益战术；仅测试夹具）
    //  · 只读：新 API StructuredAtomOwnsPositiveStatsTacticForTest / StructuredAtomPositiveStatsSnapshotForTest；既有 AtomCounters/Gof72UiAtom* 增量、
    //    V6Snap/V7Temps/V7Recs（stats hp=当前/上限、atk/rng/armour、TempBuff stat 名称/值/myNext、traitRecs）、ctx.RandomNumbersIndex、ctx.Events 原文。
    //  · 真手牌注入真 CardDatabase CardDef（含隐藏 GUID 卡）→ drv.SimulatePlay 自然出牌（既有 V6PlayUnit 仅用于前置真单位）。
    //  · 公开辅助公开事实表：AtomPosStats canon 固定 11 卡；本棒 5 场景 GOF33/GOF45（可见）＋Xylocil/Ramshackle/Grisly Feast（隐藏但有真 CardDef）。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static string AtomV10Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        var generic = RuleCore.StructuredAtomSnapshotForTest(c);
        var v7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
        var v6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
        string plan = s == null ? "null"
            : "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0])
              + "/stepTraits=" + string.Join(",", s.StepTraits ?? new int[0]) + "/stepTraitValues=" + string.Join(",", s.StepTraitValues ?? new int[0])
              + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0]);
        return "ownsPositiveStatsTactic=" + RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) + " ownsTimedBuff(v7)=" + RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)
             + " ownsBuffOnly(v6)=" + RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) + " ownsBuffOthers(v4)=" + RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c)
             + " ownsTacticBody(v2)=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c) + " cardTargeted=" + c.Targeted + " positiveSnapshots=" + (snaps != null ? snaps.Length : -1)
             + " v7Snapshots=" + (v7 != null ? v7.Length : -1) + " v6Snapshots=" + (v6 != null ? v6.Length : -1) + " genericSnapshots=" + (generic != null ? generic.Length : -1) + " snapshot=[" + plan + "]";
    }

    static int V10CountBoard(BattleContext ctx, int seat)
    {
        int n = 0;
        for (int s = 0; s < BoardSpec.Size; s++) if (ctx.Players[seat].Board[s] != null) n++;
        return n;
    }

    static int V10CountBoardAll(BattleContext ctx) { return V10CountBoard(ctx, 0) + V10CountBoard(ctx, 1); }

    static bool V10BoardHasId(BattleContext ctx, int seat, string id)
    {
        for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[seat].Board[s]; if (u != null && u.Card != null && u.Card.Id == id) return true; }
        return false;
    }

    static string V10OldParse(CardDef def)
    {
        if (def == null) return "def=null";
        var ops = EffectText.Parse(def.Desc ?? "", out _, out _, card: def);
        var oldSpec = EffectText.PickTarget(ops);
        string oldSide = EffectText.PickSide(ops) ?? "";
        EffectTargetSpec truthSpec = null; bool truthPick = RuleCore.TryGetAtomTacticTruthPick(def, out truthSpec);
        return "oldPickTarget=" + (oldSpec == null ? "null" : "nonnull[" + Gof72UiSpec(oldSpec) + "]") + " oldPickSide=\"" + oldSide + "\" atomTruthPick=" + truthPick + " parsedOps=" + (ops != null ? ops.Count : -1);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V10_GOF33：GOF33 'Ard as Nails（可见普通战术，2 费，targeted=0；v10 参数化：ta10_friendly_hero_minions health+2 PERM；truth summon Follower of Gork 为休眠残键不施放）
    //  真手牌前置：ASH62 Dire Avenger（Infantry，raw atk2/rng4/arm0/hp4/4，4 费）＋SW5 Hunting Wolf（Beast，raw atk2/rng0/arm0/hp2/2，1 费）。Raise20 → ASH62 → SW5 = 15；真打 GOF33 2 费 → 13。
    //  期望 AFTER_PLAY：playCode=0、energy 15→13、手牌 −1；己方督军 ASH1 与实际两友方部队 **Health 当前 +2、MaxHealth +2**（ASH1 例如 35/35→37/37；若回合初曾受伤则 current+2、max+2，以 before→after delta 为准；ASH62 4/4→6/6；SW5 2/2→4/4）；
    //    所有目标 Attack/RangedAttack/Armour 不变；TempBuffs 仍0、TraitEffects 仍0（属性非关键词）；敌方督军/部队全文不变；计数 executions=1 steps=1 buffed=3 其余0；RNG 前后相等；
    //    **休眠 summon 不施放**：棋盘总单位数/己方单位数不变、不出现 id `6ba4b132d24528844a86304f8ce67833`（Follower of Gork）、手牌 h0→h0−1 无新增。atomEventsAfterPlay 原文 2 条：step0 `原子引擎[AddStats]·GOF33·step0：组合步骤 0/1 ca30 buffOthers（ta10_friendly_hero_minions · permanent(永久无到期) addStats 固定值 fold=1）melee+0 ranged+0 armour+0 health+2 ⇒ 生效 3/3 个目标：#… Health …→…+2/…+2 ✓`；汇总 `原子引擎[AddStats]·GOF33·tactic：… 1 步（buffHits=3）`。
    //  期望 AFTER_ENDTURN（SimulateEndTurn+Pump）：Health/MaxHealth 增量永久保留不变，Attack/Ranged/Armour/Temp0 不变；敌方不变；计数仍 exec1 steps1 buffed3。⚠ 若真实目标数因 Player 盘面不同，以 `_AFTER_PLAY` 快照与 buffed 实读为准（期望 3 = 督军+ASH62+SW5）。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV10Gof33(BattleDriver drv)
    {
        string fx = "ATOM_V10_GOF33"; string cardId = "GOF33";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV10Plan(def));
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "] boardUnits=" + V10CountBoardAll(ctx));
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        var vInf = new V7Unit { Id = "ASH62" }; var vBeast = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "FriendlyInfantryASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "FriendlyBeastSW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": witness SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        string my0 = V6Snap(wMy), inf0 = V6Snap(vInf.U), beast0 = V6Snap(vBeast.U), foeW0 = V6Snap(wFoe), foeBoard0 = V6Seat(ctx, foe);
        int mh0 = wMy.Health, mm0 = wMy.MaxHealth, ma0 = wMy.Attack, mr0 = wMy.RangedAttack, mar0 = wMy.Armor;
        int ih0 = vInf.U.Health, im0 = vInf.U.MaxHealth, ia0 = vInf.U.Attack, ir0 = vInf.U.RangedAttack, iar0 = vInf.U.Armor;
        int bh0 = vBeast.U.Health, bm0 = vBeast.U.MaxHealth, ba0 = vBeast.U.Attack, br0 = vBeast.U.RangedAttack, bar0 = vBeast.U.Armor;
        int boardAll0 = V10CountBoardAll(ctx), boardMe0 = V10CountBoard(ctx, me);
        int expectedTargets = 3; // 己方督军 + 全部友方存活非残骸部队 ASH62/SW5
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: energy=" + e0 + " handCount=" + h0 + " targetCountExpected=" + expectedTargets + " rngBefore=" + rng0 + " boardUnitsAll=" + boardAll0 + " boardUnitsMine=" + boardMe0 + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: myWarlord[" + my0 + "] infantryASH62[" + inf0 + "] beastSW5[" + beast0 + "] foeWarlord[" + foeW0 + "] foeBoard[" + foeBoard0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=0 ta10 auto) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string myA = V6Snap(wMy), infA = V6Snap(vInf.U), beastA = V6Snap(vBeast.U), foeWA = V6Snap(wFoe), foeBoardA = V6Seat(ctx, foe);
        int boardAll1 = V10CountBoardAll(ctx), boardMe1 = V10CountBoard(ctx, me);
        bool noSummon = boardAll1 == boardAll0 && boardMe1 == boardMe0 && !V10BoardHasId(ctx, me, "6ba4b132d24528844a86304f8ce67833") && !V10BoardHasId(ctx, foe, "6ba4b132d24528844a86304f8ce67833");
        bool healthDeltaOk = wMy.Health == mh0 + 2 && wMy.MaxHealth == mm0 + 2 && wMy.Attack == ma0 && wMy.RangedAttack == mr0 && wMy.Armor == mar0
            && vInf.U.Health == ih0 + 2 && vInf.U.MaxHealth == im0 + 2 && vInf.U.Attack == ia0 && vInf.U.RangedAttack == ir0 && vInf.U.Armor == iar0
            && vBeast.U.Health == bh0 + 2 && vBeast.U.MaxHealth == bm0 + 2 && vBeast.U.Attack == ba0 && vBeast.U.RangedAttack == br0 && vBeast.U.Armor == bar0;
        bool statsClean = wMy.TempBuffs != null && wMy.TempBuffs.Count == 0 && wMy.TraitEffects != null && wMy.TraitEffects.Count == 0
            && vInf.U.TempBuffs != null && vInf.U.TempBuffs.Count == 0 && vInf.U.TraitEffects != null && vInf.U.TraitEffects.Count == 0
            && vBeast.U.TempBuffs != null && vBeast.U.TempBuffs.Count == 0 && vBeast.U.TraitEffects != null && vBeast.U.TraitEffects.Count == 0;
        bool enemySame = foeWA == foeW0 && foeBoardA == foeBoard0;
        bool deltaOk = Gof72UiAtomDeltaOk(a0, a1, 1, 1, expectedTargets);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " healthDeltaOk=" + healthDeltaOk + " statsClean=" + statsClean + " enemySame=" + enemySame + " noSummon=" + noSummon + " boardUnitsAll=" + boardAll0 + "→" + boardAll1 + " boardUnitsMine=" + boardMe0 + "→" + boardMe1 + " hasFollowerOfGork=" + V10BoardHasId(ctx, me, "6ba4b132d24528844a86304f8ce67833") + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "] deltaOk=" + deltaOk);
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + myA + "] infantryASH62[" + infA + "] beastSW5[" + beastA + "] foeWarlord[" + foeWA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: GOF33 playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际");
        if (!healthDeltaOk) E(fx + "_NOT_HIT_HEALTH_DELTA: 期望督军/ASH62/SW5 Health+2 且 MaxHealth+2、Attack/Ranged/Armour 不变；实际见 _AFTER_PLAY_STATE");
        if (!statsClean) E(fx + "_NOT_HIT_UNEXPECTED_TEMP_OR_TRAIT: 永久属性增益期望 TempBuffs0 / traitRecs0；实际见快照");
        if (!noSummon) E(fx + "_NOT_HIT_DORMANT_SUMMON_FIRED: truth summon 休眠残键不应施放；棋盘新增单位或出现 Follower of Gork ⇒ 实际 boardUnits=" + boardAll0 + "→" + boardAll1);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+" + expectedTargets + " 其余0；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: GOF33 纯增益0 RNG，期望 rng 不变；实际 " + rng0 + "→" + rng1);
        if (!enemySame) E(fx + "_NOT_HIT_ENEMY_CHANGED: 敌方督军/部队应不变；见 baseline/after foeBoard");
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " (GOF33 永久属性，无 TempBuff 到期；仅确认结束前状态) myWarlord[" + V6Snap(wMy) + "] infantryASH62[" + V6Snap(vInf.U) + "] beastSW5[" + V6Snap(vBeast.U) + "] counters[" + AtomCounters() + "]");
        // 永久性：真结束我方回合 + Pump 后 Health 增量仍在
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after cast turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续结束回合"); yield break; }
        V7FinishOwnTurn(drv);
        Gof72UiAtom aEnd = Gof72UiAtomNow();
        string myE = V6Snap(wMy), infE = V6Snap(vInf.U), beastE = V6Snap(vBeast.U), foeWE = V6Snap(wFoe);
        bool permanentKept = wMy.Health == mh0 + 2 && wMy.MaxHealth == mm0 + 2 && wMy.Attack == ma0 && vInf.U.Health == ih0 + 2 && vInf.U.MaxHealth == im0 + 2 && vInf.U.Attack == ia0 && vBeast.U.Health == bh0 + 2 && vBeast.U.MaxHealth == bm0 + 2 && vBeast.U.Attack == ba0;
        bool endClean = wMy.TempBuffs.Count == 0 && vInf.U.TempBuffs.Count == 0 && vBeast.U.TempBuffs.Count == 0 && wMy.TraitEffects.Count == 0 && vInf.U.TraitEffects.Count == 0 && vBeast.U.TraitEffects.Count == 0;
        bool endCountersFrozen = Gof72UiAtomZeroDelta(a1, aEnd);
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " permanentKept=" + permanentKept + " endCleanNoTempNoTrait=" + endClean + " countersFrozen=" + endCountersFrozen + " counters[" + Gof72UiAtomText(aEnd) + "]");
        L(fx + "_AFTER_ENDTURN_STATE myWarlord[" + myE + "] infantryASH62[" + infE + "] beastSW5[" + beastE + "] foeWarlord[" + foeWE + "]");
        if (!permanentKept || !endClean) E(fx + "_NOT_HIT_PERMANENT_NOT_KEPT: 回合末后 Health/MaxHealth 增量应仍保留且无 TempBuff/记录；实际见 _AFTER_ENDTURN_STATE");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " expectedTargets=" + expectedTargets + " (ownWarlord+ASH62+SW5)"
            + " healthDeltaOk=" + healthDeltaOk + " statsClean=" + statsClean + " enemySame=" + enemySame + " noSummon=" + noSummon + " boardUnitsAll=" + boardAll0 + "→" + boardAll1 + " boardUnitsMine=" + boardMe0 + "→" + boardMe1 + " followerOfGorkOnBoard=" + V10BoardHasId(ctx, me, "6ba4b132d24528844a86304f8ce67833")
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "] permanentKept=" + permanentKept + " endCleanNoTempNoTrait=" + endClean + " countersFrozenAtEnd=" + endCountersFrozen
            + " myWarlordBefore[" + my0 + "] myWarlordAfterPlay[" + myA + "] myWarlordAfterEndTurn[" + myE + "] infantryASH62Before[" + inf0 + "] infantryASH62AfterPlay[" + infA + "] infantryASH62AfterEndTurn[" + infE + "] beastSW5Before[" + beast0 + "] beastSW5AfterPlay[" + beastA + "] beastSW5AfterEndTurn[" + beastE + "]"
            + " foeWarlordBefore[" + foeW0 + "] foeWarlordAfterPlay[" + foeWA + "] foeWarlordAfterEndTurn[" + foeWE + "] foeBoardBeforeCast[" + foeBoard0 + "] foeBoardAfterPlay[" + foeBoardA + "]"
            + " countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + Gof72UiAtomText(aEnd) + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v10_positive_stats_GOF33_health_plus2_permanent_dormant_summon_not_fired");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V10_GOF45：GOF45 Get'em ladz!（可见普通战术，4 费，targeted=0；v10：ta10_friendly_hero_minions melee+2 untilEndOfTurn；truth damage{2,4,type5,vo8}+furtherMultiplier=1 休眠不施放）
    //  真手牌前置同上：ASH62(4 费) + SW5(1 费)；Raise20 → 16 → 15；真打 GOF45 4 费 → 11。
    //  期望 AFTER_PLAY：playCode=0、energy 15→11、手牌−1；己方督军 ASH1 与实际两友方部队 **Attack 各 +2**（ASH1 例如2→4、ASH62 2→4、SW5 2→4；以 baseline before→after 为准）；RangedAttack/Armour/Health/MaxHealth 全不变；每目标 TempBuffs=1 `attack=2·stat·own<me>·tow<me>·myNext0·oppNext0·perm0·extr0`、traitRecs 仍0；
    //    **休眠 damage 不施放**：任何人（我方督军/ASH62/SW5/敌方督军/敌部队）都不掉血、不出现随机伤害日志；ctx.RandomNumbersIndex 前后相等；敌方督军/部队快照不变；计数 exec1 steps1 buffed=3 applied0 stunned0 declined0 drift0。
    //    atomEventsAfterPlay 原文2条：step0 `原子引擎[AddStats]·GOF45·step0：组合步骤 0/1 ca30 buffOthers（ta10_friendly_hero_minions · untilEndOfTurn(本回合结束撤) addStats 固定值 fold=1）melee+2 ranged+0 armour+0 health+0 ⇒ 生效 3/3 个目标：#… Attack a→a+2 … TempBuffs 0→1 ✓`；汇总 `原子引擎[AddStats]·GOF45·tactic：…（buffHits=3）`。
    //  期望 AFTER_ENDTURN（SimulateEndTurn+Pump 真 EOT 到期）：active=foe；己方督军与两部队 Attack 全精确回基线、TempBuffs 全0、traitRecs0；Ranged/Armour/Health 仍原值；敌方不变；计数 exec1 steps1 buffed3 不变。若真实目标数不同以日志为准。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV10Gof45(BattleDriver drv)
    {
        string fx = "ATOM_V10_GOF45"; string cardId = "GOF45";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV10Plan(def));
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        var vInf = new V7Unit { Id = "ASH62" }; var vBeast = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "FriendlyInfantryASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "FriendlyBeastSW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": witness SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        string my0 = V6Snap(wMy), inf0 = V6Snap(vInf.U), beast0 = V6Snap(vBeast.U), foeW0 = V6Snap(wFoe), foeBoard0 = V6Seat(ctx, foe);
        int ma0 = wMy.Attack, mr0 = wMy.RangedAttack, mar0 = wMy.Armor, mh0 = wMy.Health, mm0 = wMy.MaxHealth;
        int ia0 = vInf.U.Attack, ir0 = vInf.U.RangedAttack, iar0 = vInf.U.Armor, ih0 = vInf.U.Health, im0 = vInf.U.MaxHealth;
        int ba0 = vBeast.U.Attack, br0 = vBeast.U.RangedAttack, bar0 = vBeast.U.Armor, bh0 = vBeast.U.Health, bm0 = vBeast.U.MaxHealth;
        int expectedTargets = 3; int foeHp0 = wFoe.Health, myHp0 = wMy.Health;
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: energy=" + e0 + " handCount=" + h0 + " targetCountExpected=" + expectedTargets + " rngBefore=" + rng0 + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: myWarlord[" + my0 + "] infantryASH62[" + inf0 + "] beastSW5[" + beast0 + "] foeWarlord[" + foeW0 + "] foeBoard[" + foeBoard0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=0 ta10 auto) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string myA = V6Snap(wMy), infA = V6Snap(vInf.U), beastA = V6Snap(vBeast.U), foeWA = V6Snap(wFoe), foeBoardA = V6Seat(ctx, foe);
        bool attackDeltaOk = wMy.Attack == ma0 + 2 && wMy.RangedAttack == mr0 && wMy.Armor == mar0 && wMy.Health == mh0 && wMy.MaxHealth == mm0
            && vInf.U.Attack == ia0 + 2 && vInf.U.RangedAttack == ir0 && vInf.U.Armor == iar0 && vInf.U.Health == ih0 && vInf.U.MaxHealth == im0
            && vBeast.U.Attack == ba0 + 2 && vBeast.U.RangedAttack == br0 && vBeast.U.Armor == bar0 && vBeast.U.Health == bh0 && vBeast.U.MaxHealth == bm0;
        bool buffsOk = wMy.TempBuffs != null && wMy.TempBuffs.Count == 1 && vInf.U.TempBuffs != null && vInf.U.TempBuffs.Count == 1 && vBeast.U.TempBuffs != null && vBeast.U.TempBuffs.Count == 1
            && wMy.TraitEffects != null && wMy.TraitEffects.Count == 0 && vInf.U.TraitEffects != null && vInf.U.TraitEffects.Count == 0 && vBeast.U.TraitEffects != null && vBeast.U.TraitEffects.Count == 0;
        bool nobodyDamaged = wMy.Health == myHp0 && vInf.U.Health == ih0 && vBeast.U.Health == bh0 && wFoe.Health == foeHp0 && foeWA == foeW0 && foeBoardA == foeBoard0;
        bool deltaOk = Gof72UiAtomDeltaOk(a0, a1, 1, 1, expectedTargets);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " attackDeltaOk=" + attackDeltaOk + " buffsOk=" + buffsOk + " nobodyDamaged=" + nobodyDamaged + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "] deltaOk=" + deltaOk);
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + myA + "] infantryASH62[" + infA + "] beastSW5[" + beastA + "] foeWarlord[" + foeWA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: GOF45 playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际");
        if (!attackDeltaOk) E(fx + "_NOT_HIT_ATTACK_DELTA: 期望督军/ASH62/SW5 各 Attack+2、Ranged/Armour/Health 不变；实际见 _AFTER_PLAY_STATE");
        if (!buffsOk) E(fx + "_NOT_HIT_TEMP_BUFF_SHAPE: 期望每目标1条 stat attack=2 EOT TempBuff、无 traitRecs；实际见 tempBuffs/traitRecs");
        if (!nobodyDamaged) E(fx + "_NOT_HIT_DORMANT_DAMAGE_FIRED: truth damage{2,4,type5,vo8} 休眠不应施放；任何 HP 变化/敌方变化均记此诊断；见快照");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+" + expectedTargets + " 其余0；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: 休眠 vo8 伤害骰不得掷；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " myWarlord[" + V6Snap(wMy) + "] infantryASH62[" + V6Snap(vInf.U) + "] beastSW5[" + V6Snap(vBeast.U) + "] counters[" + AtomCounters() + "]");
        // 真结束回合 → EOT 到期全回基线
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after cast turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续结束回合"); yield break; }
        V7FinishOwnTurn(drv);
        Gof72UiAtom aEnd = Gof72UiAtomNow();
        string myE = V6Snap(wMy), infE = V6Snap(vInf.U), beastE = V6Snap(vBeast.U), foeWE = V6Snap(wFoe), foeBoardE = V6Seat(ctx, foe);
        bool reverted = wMy.Attack == ma0 && wMy.RangedAttack == mr0 && wMy.Armor == mar0 && wMy.Health == mh0 && wMy.MaxHealth == mm0
            && vInf.U.Attack == ia0 && vInf.U.RangedAttack == ir0 && vInf.U.Armor == iar0 && vInf.U.Health == ih0 && vInf.U.MaxHealth == im0
            && vBeast.U.Attack == ba0 && vBeast.U.RangedAttack == br0 && vBeast.U.Armor == bar0 && vBeast.U.Health == bh0 && vBeast.U.MaxHealth == bm0;
        bool tempsGone = wMy.TempBuffs.Count == 0 && vInf.U.TempBuffs.Count == 0 && vBeast.U.TempBuffs.Count == 0 && wMy.TraitEffects.Count == 0 && vInf.U.TraitEffects.Count == 0 && vBeast.U.TraitEffects.Count == 0;
        bool endCountersFrozen = Gof72UiAtomZeroDelta(a1, aEnd);
        bool endEnemySame = foeWE == foeW0 && foeBoardE == foeBoard0;
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " revertedToBaseline=" + reverted + " tempsGone=" + tempsGone + " endEnemySame=" + endEnemySame + " countersFrozen=" + endCountersFrozen + " counters[" + Gof72UiAtomText(aEnd) + "]");
        L(fx + "_AFTER_ENDTURN_STATE myWarlord[" + myE + "] infantryASH62[" + infE + "] beastSW5[" + beastE + "] foeWarlord[" + foeWE + "]");
        if (!reverted || !tempsGone) E(fx + "_NOT_HIT_EOT_ROLLBACK: 回合末期望 Attack 全回基线且 TempBuffs0；实际见 _AFTER_ENDTURN_STATE");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " expectedTargets=" + expectedTargets + " (ownWarlord+ASH62+SW5)"
            + " attackDeltaOk=" + attackDeltaOk + " buffsOk=" + buffsOk + " nobodyDamaged=" + nobodyDamaged + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "] revertedToBaseline=" + reverted + " tempsGone=" + tempsGone + " endEnemySame=" + endEnemySame + " countersFrozenAtEnd=" + endCountersFrozen
            + " myWarlordBefore[" + my0 + "] myWarlordAfterPlay[" + myA + "] myWarlordAfterEndTurn[" + myE + "] infantryASH62Before[" + inf0 + "] infantryASH62AfterPlay[" + infA + "] infantryASH62AfterEndTurn[" + infE + "] beastSW5Before[" + beast0 + "] beastSW5AfterPlay[" + beastA + "] beastSW5AfterEndTurn[" + beastE + "]"
            + " foeWarlordBefore[" + foeW0 + "] foeWarlordAfterPlay[" + foeWA + "] foeWarlordAfterEndTurn[" + foeWE + "] foeBoardBeforeCast[" + foeBoard0 + "] foeBoardAfterPlay[" + foeBoardA + "] foeBoardAfterEndTurn[" + foeBoardE + "]"
            + " countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + Gof72UiAtomText(aEnd) + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v10_positive_stats_GOF45_attack_plus2_EOT_dormant_damage_not_fired");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V10_XYLOCIL：隐藏 Combat Elixir「Xylocil」（真 CardDef id aa45079b714e3ff498549e533c5954a1；raw 0 费 targeted=1 spellType260 ctx50；v10：ta30_chosen melee+2 PERM）
    //  ⚠ 可玩性未证：showInCollectionOptions=0/inventoryOptions=10/cantBeRandomlyCreated=1，本夹具用真 CardDatabase CardDef 注入真手牌（Editor B503 同口径）；⛔ 不代表正常获取途径。
    //  前置真出 ASH62 Dire Avenger（点定目标，raw 2/4/0/4/4）＋SW5 Hunting Wolf（旁观，2/0/0/2/2）；Raise20→ASH62 16→SW5 15；真打 Xylocil 0 费 → energy 15→15、手牌−1。
    //  期望 AFTER_PLAY：playCode=0；仅 ASH62 **Attack 2→4（+2 永久）**，Ranged4/Armour0/Health4/4 不变、TempBuffs0、TraitEffects0（属性非关键词）；SW5、己方/敌方督军、敌部队快照逐字不变；计数 exec1 steps1 buffed1 applied/stunned/declined/drift0；RNG 不变。
    //  `oldParse:` 同时打印旧正文 PickTarget/PickSide 与 TryGetAtomTacticTruthPick（Xylocil 旧正文 “friendly troop” 本就有规格；v10 认领仍由 lane 参数化闸，不靠旧 parser）。
    //  atomEventsAfterPlay 原文2条：`原子引擎[AddStats]·aa45079b714e3ff498549e533c5954a1·step0：组合步骤 0/1 ca30 buffOthers（ta30_chosen · permanent(永久无到期) addStats 固定值 fold=1）melee+2 ranged+0 armour+0 health+0 ⇒ 生效 1/1 个目标：#0 Dire Avenger(slot=…) Attack 2→4 … ✓`；汇总 `原子引擎[AddStats]·aa45079b…·tactic：…（buffHits=1）`。若 playCode≠0 如实打 `_NOT_HIT_PLAY_CODE` 并保留 RESULT/atomEvents 实际，不伪造。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV10Xylocil(BattleDriver drv)
    {
        string fx = "ATOM_V10_XYLOCIL"; string cardId = "aa45079b714e3ff498549e533c5954a1";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到隐藏真 CardDef " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV10Plan(def));
        L(fx + " oldParse: " + V10OldParse(def) + " (只读；并非 v10 认领条件)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        var vTgt = new V7Unit { Id = "ASH62" }; var vBy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "ChosenInfantryASH62", "ASH62", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderBeastSW5", "SW5", vBy);
        if (vBy.U == null || vBy.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        int tgtSlot = SlotOf(ctx, me, vTgt.U);
        if (tgtSlot < 0 || tgtSlot == BoardSpec.WarlordSlot) { E(fx + ": ASH62 不在有效部队槽 slot=" + tgtSlot + " ⇒ 中止"); yield break; }
        string tgt0 = V6Snap(vTgt.U), by0 = V6Snap(vBy.U), my0 = V6Snap(wMy), foeW0 = V6Snap(wFoe), foeBoard0 = V6Seat(ctx, foe);
        int ia0 = vTgt.U.Attack, ir0 = vTgt.U.RangedAttack, iar0 = vTgt.U.Armor, ih0 = vTgt.U.Health, im0 = vTgt.U.MaxHealth;
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: targetSlot=" + tgtSlot + " energy=" + e0 + " handCount=" + h0 + " rngBefore=" + rng0 + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: targetASH62[" + tgt0 + "] bystanderSW5[" + by0 + "] myWarlord[" + my0 + "] foeWarlord[" + foeW0 + "] foeBoard[" + foeBoard0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + tgtSlot + " (chosen=ASH62 at own Board[slot]) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, tgtSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string tgtA = V6Snap(vTgt.U), byA = V6Snap(vBy.U), myA = V6Snap(wMy), foeWA = V6Snap(wFoe), foeBoardA = V6Seat(ctx, foe);
        bool targetOk = vTgt.U.Attack == ia0 + 2 && vTgt.U.RangedAttack == ir0 && vTgt.U.Armor == iar0 && vTgt.U.Health == ih0 && vTgt.U.MaxHealth == im0
            && vTgt.U.TempBuffs != null && vTgt.U.TempBuffs.Count == 0 && vTgt.U.TraitEffects != null && vTgt.U.TraitEffects.Count == 0;
        bool othersSame = byA == by0 && myA == my0 && foeWA == foeW0 && foeBoardA == foeBoard0;
        bool deltaOk = Gof72UiAtomDeltaOk(a0, a1, 1, 1, 1);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + tgtSlot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[tgtSlot], vTgt.U) + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " targetOk=" + targetOk + " othersSame=" + othersSame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "] deltaOk=" + deltaOk);
        L(fx + "_AFTER_PLAY_STATE targetASH62[" + tgtA + "] bystanderSW5[" + byA + "] myWarlord[" + myA + "] foeWarlord[" + foeWA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: Xylocil playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际 RESULT/atomEvents");
        if (!targetOk) E(fx + "_NOT_HIT_XYLOCIL_EFFECT: 期望仅 ASH62 Attack+" + 2 + " 永久、其余属性不变、Temp0/traitRecs0；实际见 targetASH62");
        if (!othersSame) E(fx + "_NOT_HIT_BYSTANDER_CHANGED: 旁观的 SW5/双方督军/敌部队应逐字不变；实际见 after 快照");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+1 其余0；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: Xylocil 纯增益0 RNG，期望 rng 不变，实际 " + rng0 + "→" + rng1);
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + tgtSlot + " oldParse={" + V10OldParse(def) + "} targetOk=" + targetOk + " othersSame=" + othersSame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "]"
            + " targetASH62Before[" + tgt0 + "] targetASH62After[" + tgtA + "] bystanderSW5Before[" + by0 + "] bystanderSW5After[" + byA + "] myWarlordBefore[" + my0 + "] myWarlordAfter[" + myA + "] foeWarlordBefore[" + foeW0 + "] foeWarlordAfter[" + foeWA + "] foeBoardBeforeCast[" + foeBoard0 + "] foeBoardAfter[" + foeBoardA + "] countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v10_positive_stats_Xylocil_hidden_real_CardDef_ta30_chosen_melee_plus2_permanent");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V10_RAMSHACKLE：隐藏「Ramshackle」（真 CardDef id 98d3c65702746b04baf7f5ead1a9e507；raw 0 费 targeted=1，关键字 Ephemeral；v10：ta30_chosen_friendly_minions_kw10_max1 health+4 PERM；truth damage{3,5,type5,vo8} 休眠不施放）
    //  ⚠ 隐藏卡可玩性未证（show=0/cantBeRandomlyCreated=1）；真 CardDef 注入真手牌打出，不等于正常获取途径。ta30 在 ca30 GetTargets 只收 targetCard，不筛关键词/maxTargets；夹具自然点定真 Vehicle ASH68。
    //  前置真出 ASH68 Night Spinner（Vehicle kw10，raw atk2/rng6/arm0/hp8/8，7 费）作目标；SW5 Hunting Wolf（Beast，1 费）与 ASH62 Dire Avenger（Infantry，4 费）作非载具旁观。Raise20→ASH68 13→SW5 12→ASH62 8；真打 Ramshackle 0 费 → energy 8→8、手牌−1。
    //  期望 AFTER_PLAY：playCode=0；**仅 ASH68 Health 8→12、MaxHealth 8→12（各+4 永久）**，Attack2/Ranged6/Armour0 不变、TempBuffs0、TraitEffects0；SW5、ASH62、己方/敌方督军、敌部队、任何其他单位 HP/属性均不变（休眠 damage type5 vo8 不施放，无随机伤害/无人掉血）；RNG 前后相等；
    //    计数 exec1 steps1 buffed1 applied0 stunned0 declined0 drift0。atomEventsAfterPlay 原文2条：`原子引擎[AddStats]·98d3c65702746b04baf7f5ead1a9e507·step0：组合步骤 0/1 ca30 buffOthers（ta30_chosen_friendly_minions_kw10_max1 · permanent(永久无到期) addStats 固定值 fold=1）melee+0 ranged+0 armour+0 health+4 ⇒ 生效 1/1 个目标：#0 Night Spinner(slot=…) Attack 2→2 RangedAttack 6→6 Armour 0→0 Health 8/8→12/12 ✓`；汇总 `原子引擎[AddStats]·98d3…·tactic：…（buffHits=1）`。
    //  说明：若直接入口给非载具 chosen，ta30 不筛仍会施加；自然 UI/引擎目标选真 Vehicle 才符合卡面。本场景只证明正向选 Vehicle 的永久 +4 与休眠伤害不触发。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV10Ramshackle(BattleDriver drv)
    {
        string fx = "ATOM_V10_RAMSHACKLE"; string cardId = "98d3c65702746b04baf7f5ead1a9e507";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到隐藏真 CardDef " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV10Plan(def));
        L(fx + " oldParse: " + V10OldParse(def) + " (只读；ta30 的 keywordFilter/maxTargets 对 chosen 不筛不裁，v10 只执行已选目标)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        var vVeh = new V7Unit { Id = "ASH68" }; var vBeast = new V7Unit { Id = "SW5" }; var vInf = new V7Unit { Id = "ASH62" };
        yield return V6PlayUnit(drv, fx, "ChosenVehicleASH68", "ASH68", vVeh);
        if (vVeh.U == null || vVeh.Slot < 0) { E(fx + ": witness ASH68(Vehicle) 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderBeastSW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderInfantryASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": bystander ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        int tgtSlot = SlotOf(ctx, me, vVeh.U);
        if (tgtSlot < 0 || tgtSlot == BoardSpec.WarlordSlot) { E(fx + ": ASH68 不在有效部队槽 slot=" + tgtSlot + " ⇒ 中止"); yield break; }
        string veh0 = V6Snap(vVeh.U), beast0 = V6Snap(vBeast.U), inf0 = V6Snap(vInf.U), my0 = V6Snap(wMy), foeW0 = V6Snap(wFoe), foeBoard0 = V6Seat(ctx, foe);
        int va0 = vVeh.U.Attack, vr0 = vVeh.U.RangedAttack, var0 = vVeh.U.Armor, vh0 = vVeh.U.Health, vm0 = vVeh.U.MaxHealth;
        int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health, swHp0 = vBeast.U.Health, infHp0 = vInf.U.Health;
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: targetSlot=" + tgtSlot + " energy=" + e0 + " handCount=" + h0 + " rngBefore=" + rng0 + " targetVehicleIdAtSlot=" + (ctx.Players[me].Board[tgtSlot] != null && ctx.Players[me].Board[tgtSlot].Card != null ? ctx.Players[me].Board[tgtSlot].Card.Id : "?") + " targetKeywordId=" + (vVeh.U.Card != null ? vVeh.U.Card.KeywordId : -999) + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: targetVehicleASH68[" + veh0 + "] bystanderBeastSW5[" + beast0 + "] bystanderInfantryASH62[" + inf0 + "] myWarlord[" + my0 + "] foeWarlord[" + foeW0 + "] foeBoard[" + foeBoard0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + tgtSlot + " (chosen=ASH68 Vehicle at own Board[slot]) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, tgtSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string vehA = V6Snap(vVeh.U), beastA = V6Snap(vBeast.U), infA = V6Snap(vInf.U), myA = V6Snap(wMy), foeWA = V6Snap(wFoe), foeBoardA = V6Seat(ctx, foe);
        bool vehicleOk = vVeh.U.Health == vh0 + 4 && vVeh.U.MaxHealth == vm0 + 4 && vVeh.U.Attack == va0 && vVeh.U.RangedAttack == vr0 && vVeh.U.Armor == var0
            && vVeh.U.TempBuffs != null && vVeh.U.TempBuffs.Count == 0 && vVeh.U.TraitEffects != null && vVeh.U.TraitEffects.Count == 0;
        bool bystandersSame = beastA == beast0 && infA == inf0 && myA == my0 && foeWA == foeW0 && foeBoardA == foeBoard0;
        bool nobodyElseDamaged = wMy.Health == wMyHp0 && wFoe.Health == wFoeHp0 && vBeast.U.Health == swHp0 && vInf.U.Health == infHp0 && vVeh.U.Health > vh0;
        bool deltaOk = Gof72UiAtomDeltaOk(a0, a1, 1, 1, 1);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + tgtSlot + " targetStillAtSlot=" + ReferenceEquals(ctx.Players[me].Board[tgtSlot], vVeh.U) + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " vehicleOk=" + vehicleOk + " bystandersSame=" + bystandersSame + " nobodyElseDamaged=" + nobodyElseDamaged + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "] deltaOk=" + deltaOk);
        L(fx + "_AFTER_PLAY_STATE targetVehicleASH68[" + vehA + "] bystanderBeastSW5[" + beastA + "] bystanderInfantryASH62[" + infA + "] myWarlord[" + myA + "] foeWarlord[" + foeWA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: Ramshackle playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际");
        if (!vehicleOk) E(fx + "_NOT_HIT_RAMSHACKLE_EFFECT: 期望仅 ASH68 Health/MaxHealth 各+4 永久、攻/远/甲不变、Temp0/traitRecs0；实际见 targetVehicleASH68");
        if (!bystandersSame || !nobodyElseDamaged) E(fx + "_NOT_HIT_DORMANT_DAMAGE_OR_BYSTANDER: 休眠 damage{3,5,type5,vo8} 不得施放；非载具/督军/敌方应不变且无人掉血；实际见 after 快照");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+1 其余0；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: 休眠 vo8 伤害骰不得掷；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetSlot=" + tgtSlot + " vehicleOk=" + vehicleOk + " bystandersSame=" + bystandersSame + " nobodyElseDamaged=" + nobodyElseDamaged + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "]"
            + " targetVehicleASH68Before[" + veh0 + "] targetVehicleASH68After[" + vehA + "] bystanderBeastSW5Before[" + beast0 + "] bystanderBeastSW5After[" + beastA + "] bystanderInfantryASH62Before[" + inf0 + "] bystanderInfantryASH62After[" + infA + "] myWarlordBefore[" + my0 + "] myWarlordAfter[" + myA + "] foeWarlordBefore[" + foeW0 + "] foeWarlordAfter[" + foeWA + "] foeBoardBeforeCast[" + foeBoard0 + "] foeBoardAfter[" + foeBoardA + "] countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v10_positive_stats_Ramshackle_hidden_real_CardDef_ta30_chosen_Vehicle_health_plus4_permanent_dormant_damage_not_fired");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    /// <summary>只读：u 身上恰有 1 条 v10 PTS melee TempBuff —— stat attack=1、Owner=TargetOwner=owner、UntilMyNextTurn=true、UntilOpponentNextTurn=false、非关键词/非永久/非extrinsic。</summary>
    static bool V10HasSinglePtsAttackBuff(UnitState u, int owner)
    {
        if (u == null || u.TempBuffs == null || u.TempBuffs.Count != 1) return false;
        var b = u.TempBuffs[0];
        return b != null && !b.IsKeyword && string.Equals(b.Name, "attack", StringComparison.Ordinal) && b.Value == 1 && b.Owner == owner && b.TargetOwner == owner
            && b.UntilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && !b.Extrinsic;
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V10_GRISLY：隐藏四行混合「Grisly Feast」（真 CardDef id b3735ef3d1408d544b0947e31f898e20；raw 2 费 targeted=0，关键字 Ephemeral；v10 唯一四步多行：PTS melee 与永久 health 同卡）
    //  ⚠ 隐藏卡可玩性未证（show=0/cantBeRandomlyCreated=1）；真 CardDef 注入真手牌打出。truth 行序：row0 ta10_friendly_hero melee+1 untilPlayerTurnStart；row1 ta10_friendly_minions_infantry(kw5) melee+1 untilPlayerTurnStart；
    //    row2 ta10_friendly_hero health+1 永久；row3 ta10_friendly_minions_infantry health+1 永久。→ 期望 buffed=1(督军 PTS)+1(ASH62 PTS)+1(督军永久生命)+1(ASH62永久生命)=4（每目标每行一次原语；同目标不同时限分行不合并）。
    //  前置真出 ASH62 Dire Avenger（Infantry kwId5，raw atk2/rng4/arm0/hp4/4，4 费）+ SW5 Hunting Wolf（Beast kw35 非 Infantry 旁观，1 费 2/0/0/2）+ ASH68 Night Spinner（Vehicle kw10 非 Infantry 旁观，7 费 2/6/0/8/8）；Raise20→ASH62 16→SW5 15→ASH68 8；真打 Grisly Feast 2 费 → energy 8→6、手牌−1。
    //  期望 AFTER_PLAY：playCode=0；己方督军 ASH1 **Attack +1（PTS 临时）且 Health/MaxHealth 各 +1（永久）**（如基线 atk2 rng2 arm0 hp35/35 → atk3 rng2 arm0 hp36/36）；ASH62 **Attack 2→3（PTS）且 Health/MaxHealth 4/4→5/5（永久）**，Ranged4/Armour0 不变；
    //    督军与 ASH62 各 TempBuffs=1 `attack=1·stat·own<me>·tow<me>·myNext1·oppNext0·perm0·extr0`（仅 PTS 近战条；永久 Health 不加 TempBuff、scb 永久 MaxHealth 投影）；两者 traitRecs=0[]（属性非关键词）；
    //    SW5(Beast)/ASH68(Vehicle) 非 Infantry 全快照不变、TempBuffs0；敌方督军/部队不变；计数 executions=1 steps=4 buffed=4 applied0 stunned0 declined0 drift0；RNG 不变。
    //    atomEventsAfterPlay 原文5条（4 step + 汇总）：step0 `原子引擎[AddStats]·b3735ef3d1408d544b0947e31f898e20·step0：组合步骤 0/4 ca30 buffOthers（ta10_friendly_hero · untilPlayerTurnStart(施放者下个回合开始撤) addStats 固定值 fold=1）melee+1 ranged+0 armour+0 health+0 ⇒ 生效 1/1 个目标：#0 <督军名>(slot=4) Attack a→a+1 … TempBuffs 0→1 ✓`；
    //    step1 `…（ta10_friendly_minions_infantry · untilPlayerTurnStart …）melee+1 … ⇒ 生效 1/1：#0 Dire Avenger(slot=…) Attack 2→3 … TempBuffs 0→1 ✓`；step2 `…（ta10_friendly_hero · permanent(永久无到期) …）melee+0 … health+1 ⇒ 生效 1/1：#0 <督军名> … Health H/M→H+1/M+1 ✓`（无 TempBuffs 字样）；
    //    step3 `…（ta10_friendly_minions_infantry · permanent …）health+1 ⇒ 生效 1/1：#0 Dire Avenger(slot=…) … Health 4/4→5/5 ✓`；汇总 `原子引擎[AddStats+AddStats+AddStats+AddStats]·b373…·tactic：按 truth logic 行序组合结算完成 4 步（buffHits=4）`。grep `原子引擎[AddStats]·b3735ef3d1408d544b0947e31f898e20·step0`…`step3` `buffHits=4`。
    //  期望 AFTER_ENDTURN（自己回合结束+Pump；对手回合刚开始）：PTS 不该在施放者回合末撤 ⇒ 督军与 ASH62 **Attack 仍 +1、TempBuff attack=1 myNext1 仍在**；Health/MaxHealth 永久增量仍 +1；SW5/ASH68/敌不变（此时 AI 尚未行动）；计数不变。
    //  期望 AFTER_NEXT_OWN_TURN（SimulateAiTurn 真打完对手回合 → 回到我方 BeginTurn）：督军与 ASH62（若存活）**Attack 精确回基线、TempBuffs0、traitRecs0、Ranged/Armour 不变**；**MaxHealth 仍为基线+1（永久 Health 保留）**；当前 Health 理想=基线+1，但若真 AI 打过它们，当前值=基线+1−战斗伤害（MaxHealth 不受影响，仍是最硬永久证据）。
    //  未命中：若 ASH62 被 AI 打死/不在场打 `ATOM_V10_GRISLY_NOT_HIT_INFANTRY_WITNESS_GONE_AFTER_AI`（仍以督军 PTS 回基线 + MaxHealth 永久保留判读；ASH62 生命周期/health 到期以 Editor B503 已覆，重跑换局可再取步兵存活读数）；SW5/ASH68 被 AI 打死只记 NOTE（非目标，不影响到期判读）。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV10Grisly(BattleDriver drv)
    {
        string fx = "ATOM_V10_GRISLY"; string cardId = "b3735ef3d1408d544b0947e31f898e20";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到隐藏真 CardDef " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV10Plan(def));
        L(fx + " oldParse: " + V10OldParse(def) + " (只读)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        var vInf = new V7Unit { Id = "ASH62" }; var vBeast = new V7Unit { Id = "SW5" }; var vVeh = new V7Unit { Id = "ASH68" };
        yield return V6PlayUnit(drv, fx, "FriendlyInfantryASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness ASH62(Infantry) 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderBeastSW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": bystander SW5(Beast) 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "BystanderVehicleASH68", "ASH68", vVeh);
        if (vVeh.U == null || vVeh.Slot < 0) { E(fx + ": bystander ASH68(Vehicle) 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        string my0 = V6Snap(wMy), inf0 = V6Snap(vInf.U), beast0 = V6Snap(vBeast.U), veh0 = V6Snap(vVeh.U), foeW0 = V6Snap(wFoe), foeBoard0 = V6Seat(ctx, foe);
        int ma0 = wMy.Attack, mr0 = wMy.RangedAttack, mar0 = wMy.Armor, mh0 = wMy.Health, mm0 = wMy.MaxHealth;
        int ia0 = vInf.U.Attack, ir0 = vInf.U.RangedAttack, iar0 = vInf.U.Armor, ih0 = vInf.U.Health, im0 = vInf.U.MaxHealth;
        int expectedTargets = 4; // 行0 督军 + 行1 ASH62 + 行2 督军 + 行3 ASH62
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: energy=" + e0 + " handCount=" + h0 + " expectedBuffed=" + expectedTargets + " (hero row0+row2, ASH62 Infantry row1+row3) rngBefore=" + rng0 + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: myWarlord[" + my0 + "] infantryASH62[" + inf0 + "] beastSW5[" + beast0 + "] vehicleASH68[" + veh0 + "] foeWarlord[" + foeW0 + "] foeBoard[" + foeBoard0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=0 ta10 auto four rows) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string myA = V6Snap(wMy), infA = V6Snap(vInf.U), beastA = V6Snap(vBeast.U), vehA = V6Snap(vVeh.U), foeWA = V6Snap(wFoe), foeBoardA = V6Seat(ctx, foe);
        bool heroAttrs = wMy.Attack == ma0 + 1 && wMy.RangedAttack == mr0 && wMy.Armor == mar0 && wMy.Health == mh0 + 1 && wMy.MaxHealth == mm0 + 1;
        bool infAttrs = vInf.U.Attack == ia0 + 1 && vInf.U.RangedAttack == ir0 && vInf.U.Armor == iar0 && vInf.U.Health == ih0 + 1 && vInf.U.MaxHealth == im0 + 1;
        bool ptsBuffsOk = V10HasSinglePtsAttackBuff(wMy, me) && V10HasSinglePtsAttackBuff(vInf.U, me);
        bool noRecordsAny = wMy.TraitEffects != null && wMy.TraitEffects.Count == 0 && vInf.U.TraitEffects != null && vInf.U.TraitEffects.Count == 0 && vBeast.U.TraitEffects != null && vBeast.U.TraitEffects.Count == 0 && vVeh.U.TraitEffects != null && vVeh.U.TraitEffects.Count == 0;
        bool nonInfUntouched = beastA == beast0 && vehA == veh0 && vBeast.U.TempBuffs.Count == 0 && vVeh.U.TempBuffs.Count == 0;
        bool enemySame = foeWA == foeW0 && foeBoardA == foeBoard0;
        bool deltaOk = Gof72UiAtomDeltaOk(a0, a1, 1, 4, expectedTargets);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " heroAttrs=" + heroAttrs + " infAttrs=" + infAttrs + " ptsBuffsOk=" + ptsBuffsOk + " noRecordsAny=" + noRecordsAny + " nonInfUntouched=" + nonInfUntouched + " enemySame=" + enemySame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "] deltaOk=" + deltaOk);
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + myA + "] infantryASH62[" + infA + "] beastSW5[" + beastA + "] vehicleASH68[" + vehA + "] foeWarlord[" + foeWA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: Grisly Feast playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际");
        if (!heroAttrs || !infAttrs) E(fx + "_NOT_HIT_GRISLY_ATTRIBUTES: 期望督军/ASH62 各 Attack+1 且 Health/MaxHealth 各+1、Ranged/Armour不变；实际见 _AFTER_PLAY_STATE");
        if (!ptsBuffsOk || !noRecordsAny) E(fx + "_NOT_HIT_PTS_TEMPBUFF_SHAPE: 期望督军与ASH62各恰1条 stat attack=1 myNext1 PTS TempBuff、全部 traitRecs0；实际见 tempBuffs/traitRecs");
        if (!nonInfUntouched || !enemySame) E(fx + "_NOT_HIT_BYSTANDER_CHANGED: 非Infantry SW5/ASH68 与敌方应全不变；实际见 after 快照");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+4 buffed+4 其余0；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: Grisly 纯增益0 RNG，期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (ctx.Active != me || ctx.IsOver) { E(fx + ": after cast active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 无法继续结束回合"); yield break; }
        L(fx + "_BEFORE_EXPIRY turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " myWarlord[" + V6Snap(wMy) + "] infantryASH62[" + V6Snap(vInf.U) + "] beastSW5[" + V6Snap(vBeast.U) + "] vehicleASH68[" + V6Snap(vVeh.U) + "] counters[" + AtomCounters() + "]");
        // 自己回合结束：PTS 不该在施放者回合末撤
        V7FinishOwnTurn(drv);
        Gof72UiAtom aOwnEnd = Gof72UiAtomNow();
        string myE = V6Snap(wMy), infE = V6Snap(vInf.U), beastE = V6Snap(vBeast.U), vehE = V6Snap(vVeh.U), foeWE = V6Snap(wFoe);
        bool ptsPersistAtOwnEnd = wMy.Attack == ma0 + 1 && vInf.U.Attack == ia0 + 1 && V10HasSinglePtsAttackBuff(wMy, me) && V10HasSinglePtsAttackBuff(vInf.U, me)
            && wMy.Health == mh0 + 1 && wMy.MaxHealth == mm0 + 1 && vInf.U.Health == ih0 + 1 && vInf.U.MaxHealth == im0 + 1;
        bool ownEndClean = wMy.TraitEffects.Count == 0 && vInf.U.TraitEffects.Count == 0 && vBeast.U.TempBuffs.Count == 0 && vVeh.U.TempBuffs.Count == 0 && beastE == beast0 && vehE == veh0 && foeWE == foeW0;
        bool ownEndCountersFrozen = Gof72UiAtomZeroDelta(a1, aOwnEnd);
        L(fx + "_AFTER_ENDTURN turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ptsPersistAtOwnEnd=" + ptsPersistAtOwnEnd + " ownEndClean=" + ownEndClean + " countersFrozen=" + ownEndCountersFrozen + " counters[" + Gof72UiAtomText(aOwnEnd) + "]");
        L(fx + "_AFTER_ENDTURN_STATE myWarlord[" + myE + "] infantryASH62[" + infE + "] beastSW5[" + beastE + "] vehicleASH68[" + vehE + "] foeWarlord[" + foeWE + "]");
        if (!ptsPersistAtOwnEnd) E(fx + "_NOT_HIT_PTS_REMOVED_TOO_EARLY: untilPlayerTurnStart 在自己回合末不应撤；期望 Attack 仍+1、TempBuff仍在、Health仍+1；实际见 _AFTER_ENDTURN_STATE");
        if (ctx.IsOver) { E(fx + "_NOT_HIT_BATTLE_OVER_AT_OWN_ENDTURN: 我方回合末对局已结束 winner=" + ctx.Winner + " ⇒ 无法过对手回合读下回合"); yield break; }
        // 真过对手回合 → 回到我方下回合开始（PTS 此时才撤；永久 Health 保留）
        yield return V7AdvanceThroughOpponentTurn(drv);
        Gof72UiAtom aNext = Gof72UiAtomNow();
        int heroSlotNext = SlotOf(ctx, me, wMy);
        bool heroAlive = wMy.IsAlive && heroSlotNext >= 0;
        bool infAlive = V7StillThere(ctx, me, vInf);
        int infSlotNext = SlotOf(ctx, me, vInf.U);
        string myN = V6Snap(wMy), infN = V6Snap(vInf.U), beastN = V6Snap(vBeast.U), vehN = V6Snap(vVeh.U);
        bool heroTempoReverted = heroAlive && wMy.Attack == ma0 && wMy.RangedAttack == mr0 && wMy.Armor == mar0 && wMy.TempBuffs != null && wMy.TempBuffs.Count == 0 && wMy.TraitEffects != null && wMy.TraitEffects.Count == 0;
        bool heroPermMaxKept = heroAlive && wMy.MaxHealth == mm0 + 1;
        int heroHealthDelta = wMy.Health - mh0;
        bool infTempoReverted = infAlive && vInf.U.Attack == ia0 && vInf.U.RangedAttack == ir0 && vInf.U.Armor == iar0 && vInf.U.TempBuffs != null && vInf.U.TempBuffs.Count == 0 && vInf.U.TraitEffects != null && vInf.U.TraitEffects.Count == 0;
        bool infPermMaxKept = infAlive && vInf.U.MaxHealth == im0 + 1;
        int infHealthDelta = infAlive ? vInf.U.Health - ih0 : -999;
        bool countersFrozenAtNext = Gof72UiAtomZeroDelta(a1, aNext);
        L(fx + "_AFTER_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " heroAlive=" + heroAlive + " heroSlot=" + heroSlotNext + " infantryAlive=" + infAlive + " infantrySlot=" + infSlotNext + " heroTempoReverted=" + heroTempoReverted + " heroPermMaxKept=" + heroPermMaxKept + " heroHealthDeltaVsBase=" + (heroHealthDelta >= 0 ? "+" : "") + heroHealthDelta + " infTempoReverted=" + infTempoReverted + " infPermMaxKept=" + infPermMaxKept + " infHealthDeltaVsBase=" + (infHealthDelta == -999 ? "n/a" : ((infHealthDelta >= 0 ? "+" : "") + infHealthDelta)) + " countersFrozen=" + countersFrozenAtNext + " counters[" + Gof72UiAtomText(aNext) + "]");
        L(fx + "_AFTER_NEXT_OWN_TURN_STATE myWarlord[" + myN + "] infantryASH62[" + infN + "] beastSW5[" + beastN + "] vehicleASH68[" + vehN + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardAfterNextOwnTurn:" + V6Board(ctx));
        if (ctx.IsOver) E(fx + "_NOT_HIT_BATTLE_OVER_DURING_ROUND: 过对手回合后对局结束 winner=" + ctx.Winner + " ⇒ 下回合到期读数以实际以上为准");
        if (!heroTempoReverted || !heroPermMaxKept) E(fx + "_NOT_HIT_HERO_EXPIRY: 下回合开始期望督军 Attack 回基线、Temp0、MaxHealth 仍+1；实际见 myWarlord");
        if (!infAlive) E(fx + "_NOT_HIT_INFANTRY_WITNESS_GONE_AFTER_AI: 对手 AI 回合后 ASH62 不在场或已死（slot=" + infSlotNext + " hp=" + vInf.U.Health + "/" + vInf.U.MaxHealth + "）⇒ ASH62 的 PTS 到期/永久 Health 保留本轮不可读，以 Editor B503 已覆 + 督军实测为准；可重跑换局取 ASH62 存活读数");
        else if (!infTempoReverted || !infPermMaxKept) E(fx + "_NOT_HIT_INFANTRY_EXPIRY: ASH62 存活但下回合开始期望 Attack 回基线、Temp0、MaxHealth 仍+1；实际见 infantryASH62");
        if (!heroAlive) E(fx + "_NOT_HIT_HERO_GONE_AFTER_AI: 督军不在场/已死，无法读其到期（极少见）");
        if (!beastN.Equals(beast0, StringComparison.Ordinal)) L(fx + "_NOTE_SW5_BYSTANDER_CHANGED_BY_AI_ACTION: SW5 非目标，对手回合可能被攻击/击杀 ⇒ 快照变化不代表法术效果；以 _AFTER_ENDTURN_STATE 为准");
        if (!vehN.Equals(veh0, StringComparison.Ordinal)) L(fx + "_NOTE_ASH68_BYSTANDER_CHANGED_BY_AI_ACTION: ASH68 非目标，对手回合可能被攻击 ⇒ 快照变化不代表法术效果；以 _AFTER_ENDTURN_STATE 为准");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " expectedBuffed=" + expectedTargets + " rows=4 (row0 hero melee+1 PTS; row1 Infantry melee+1 PTS; row2 hero health+1 PERM; row3 Infantry health+1 PERM)"
            + " heroAttrs=" + heroAttrs + " infAttrs=" + infAttrs + " ptsBuffsOk=" + ptsBuffsOk + " noRecordsAny=" + noRecordsAny + " nonInfUntouched=" + nonInfUntouched + " enemySame=" + enemySame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "]"
            + " ptsPersistAtOwnEnd=" + ptsPersistAtOwnEnd + " ownEndClean=" + ownEndClean + " ownEndCountersFrozen=" + ownEndCountersFrozen + " heroAliveAtNext=" + heroAlive + " infAliveAtNext=" + infAlive + " heroTempoReverted=" + heroTempoReverted + " heroPermMaxKept=" + heroPermMaxKept + " heroHealthDeltaVsBase=" + heroHealthDelta + " infTempoReverted=" + infTempoReverted + " infPermMaxKept=" + infPermMaxKept + " infHealthDeltaVsBase=" + infHealthDelta + " countersFrozenAtNext=" + countersFrozenAtNext
            + " myWarlordBefore[" + my0 + "] myWarlordAfterPlay[" + myA + "] myWarlordAfterOwnEndTurn[" + myE + "] myWarlordAfterNextOwnTurn[" + myN + "] infantryASH62Before[" + inf0 + "] infantryASH62AfterPlay[" + infA + "] infantryASH62AfterOwnEndTurn[" + infE + "] infantryASH62AfterNextOwnTurn[" + infN + "] bystanderBeastSW5Before[" + beast0 + "] bystanderBeastSW5AfterPlay[" + beastA + "] bystanderBeastSW5AfterOwnEndTurn[" + beastE + "] bystanderBeastSW5AfterNextOwnTurn[" + beastN + "] bystanderVehicleASH68Before[" + veh0 + "] bystanderVehicleASH68AfterPlay[" + vehA + "] bystanderVehicleASH68AfterOwnEndTurn[" + vehE + "] bystanderVehicleASH68AfterNextOwnTurn[" + vehN + "]"
            + " foeWarlordBefore[" + foeW0 + "] foeWarlordAfterPlay[" + foeWA + "] foeWarlordAfterOwnEndTurn[" + foeWE + "] foeBoardBeforeCast[" + foeBoard0 + "] foeBoardAfterPlay[" + foeBoardA + "] countersInitial[" + cInit + "] countersAfterPlay[" + Gof72UiAtomText(a1) + "] countersAfterOwnEndTurn[" + Gof72UiAtomText(aOwnEnd) + "] countersAfterNextOwnTurn[" + Gof72UiAtomText(aNext) + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v10_positive_stats_Grisly_hidden_real_CardDef_4rows_mixed_PTS_attack_and_permanent_health");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话498 · 原子引擎 v11 lane `tactic_body_fixed_damage`（定值普通伤害能力族参数化；仅测试夹具）
    //  · 只读：RuleCore.StructuredAtomOwnsFixedDamageBodyForTest / StructuredAtomFixedDamageBodySnapshotForTest（新 lane 专属面）、
    //    既有 AtomCounters/Gof72UiAtom* 增量、V6Snap/V6Board（含 hp/atk/rng/armour/alive/remnant/hasShield/kw/TempBuffs/TraitEffects）、
    //    ctx.RandomNumbersIndex、ctx.Events 原文（AtomEngineEvents）。
    //  · 真手牌：AddToHand(真 CardDatabase CardDef，含隐藏真 id) → drv.SimulatePlay → LocalAct → RuleCore.PlayCard（真实战术入口）。
    //    友方旁观者用既有 V6PlayUnit 真手牌真上场；敌方见证为定向夹具合成盘面：V11ClearMinions 清空双方非督军槽后，
    //    V11InjectEnemyUnit 用真 CardDatabase CardDef 建真 UnitState 直接摆到敌方 PlayerState.Board[slot]（仅测试注入；不经过敌方出牌/召唤/事件）。
    //    ⛔ 不代表正常获取途径；隐藏卡 eb17/9238 可玩性仍未证。敌人全部选高血线真卡 ASH68（Vehicle 8/8）以免被这几点伤害打死，保证读数干净。
    //  · 四场景（均为我方回合内一次真 SimulatePlay + Pump + 1.5s；不结束回合、不推 AI，0 随机）：
    //    ATOM_V11_TL42   Darkened Skies（可见，真费 2，targeted=0）：真实友方 ASH62+SW5 旁观；敌方督军＋步兵(ASH68 hp8)＋残骸(ASH68 IsRemnant)＋带盾(ASH68 shield)。
    //                    真 PlayCard(-1) → 敌方督军/步兵/残骸各 −1、带盾者整下吸收 HP 不变且盾被消耗但仍计一次 Hurt；己方全不动；
    //                    truth 休眠 buff bt1 health+3 不施放（无人 MaxHealth/Health 增、无 TempBuff）；exec1 steps1 applied4(hits incl shielded) declined0，RNG 不变。
    //    ATOM_V11_SAU38  Extermination Protocol（可见，真费 1，targeted=1）：友方 ASH62 旁观；敌方 slot2 锚点 ASH68 夹具设 Armor=1，slot1/slot3 邻兵 ASH68。
    //                    真 SimulatePlay(idx,2) → 仅锚点 −1（2 点被护甲减到 1），RangedAttack 保持基线（休眠 +2 远程未加），邻兵/督军/己方不动；exec1 steps1 applied1。
    //    ATOM_V11_EB17   Particle Whip（隐藏真 id，真费 6，targeted=1，2 行）：友方 ASH62+SW5 旁观；敌方 slot0 远兵、slot1 外侧残骸、slot2 锚点(Armor=2)、slot3 内侧邻、slot5 另一翼。
    //                    真 SimulatePlay(idx,2) → row0 锚点 8 点经 Armor2 实扣 6；row1 ta110 原序外侧残骸→内侧各 −3；锚点不双打；远兵/另一翼/敌方督军/己方不动；
    //                    无 Attack+1、无 TempBuff、无召唤（棋盘占位/数量不变）；exec1 steps2 applied3 declined0，RNG 不变。
    //    ATOM_V11_9238   Master of the Fleet（隐藏真 id，真费 2，targeted=1，2 行）：友方 ASH62+SW5 旁观；敌方同样五兵槽位（全部 ASH68，无护甲修正）。
    //                    真 SimulatePlay(idx,2) → row0 锚点 −1（只一次、不双打）；row1 ta110 外侧 slot1→内侧 slot3 各 −1；远兵/另一翼/敌方督军/己方不动；
    //                    休眠 buff bt1 rangeAttackChange=-2 untilPlayerTurnStart=1 ⛔不施放：所有单位 RangedAttack 保持基线、无 TempBuff；exec1 steps2 applied3 declined0，RNG 不变。
    //  · 日志：照 v10 `fx + "_AFTER_PLAY ..."` / `_AFTER_PLAY_STATE` / `boardAfter:` / `atomEventsAfterPlay:` / `_NOT_HIT_*` / `_RESULT fixture=... countersInitial[...] countersAfterPlay[...] atomEventsAfterPlay=[...] NOTE=...` / `countersText=`。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static int V11Tmp(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }

    /// <summary>v11 只读计划快照（不执行不计数）：新 lane 专属快照+谓词；旧 v10/v9/v6/v7/v4/v2 面与 generic 应全空。</summary>
    static string AtomV11Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomFixedDamageBodySnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        var generic = RuleCore.StructuredAtomSnapshotForTest(c);
        var v10 = RuleCore.StructuredAtomPositiveStatsSnapshotForTest(c);
        var v9 = RuleCore.StructuredAtomTacticDamageRowsSnapshotForTest(c);
        var v7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
        var v6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
        string plan = s == null ? "null"
            : "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0])
              + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0])
              + "/stepTraits=" + string.Join(",", s.StepTraits ?? new int[0]) + "/stepTraitValues=" + string.Join(",", s.StepTraitValues ?? new int[0])
              + "/dormantMelee=" + string.Join(",", s.StepDormantMelee ?? new int[0]) + "/dormantRanged=" + string.Join(",", s.StepDormantRanged ?? new int[0])
              + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]);
        return "ownsFixedDamageBody=" + RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) + " ownsPositiveStats(v10)=" + RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c)
             + " ownsDamageRows(v9)=" + RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c) + " ownsTimedBuff(v7)=" + RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c)
             + " ownsBuffOnly(v6)=" + RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) + " ownsBuffOthers(v4)=" + RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c)
             + " ownsTacticBody(v2)=" + RuleCore.StructuredAtomOwnsTacticBodyForTest(c) + " cardTargeted=" + c.Targeted + " fixedDamageSnapshots=" + (snaps != null ? snaps.Length : -1)
             + " positiveSnapshots=" + (v10 != null ? v10.Length : -1) + " v9Snapshots=" + (v9 != null ? v9.Length : -1) + " v7Snapshots=" + (v7 != null ? v7.Length : -1)
             + " v6Snapshots=" + (v6 != null ? v6.Length : -1) + " genericSnapshots=" + (generic != null ? generic.Length : -1) + " snapshot=[" + plan + "]";
    }

    /// <summary>v11 增量是否恰为 exec/steps/applied，且 stunned/buffed/declined/drift 增量全 0（v11 伤害 lane：applied=实际 Hurt 调用次数）。</summary>
    static bool V11AtomDeltaOk(Gof72UiAtom b, Gof72UiAtom a, int expectedExec, int expectedSteps, int expectedApplied)
    {
        if (b == null || a == null) return false;
        return a.Exec - b.Exec == expectedExec && a.Steps - b.Steps == expectedSteps && a.Applied - b.Applied == expectedApplied
            && a.Stunned - b.Stunned == 0 && a.Buffed - b.Buffed == 0 && a.Declined - b.Declined == 0 && a.Drift - b.Drift == 0;
    }

    /// <summary>测试注入（非产品）：清空双方除督军外的 Board 槽，给 v11 场景确定性的合成盘面。返回清掉的单位数。</summary>
    static int V11ClearMinions(BattleContext ctx)
    {
        int n = 0;
        if (ctx == null || ctx.Players == null) return 0;
        for (int p = 0; p < 2; p++)
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                if (s == BoardSpec.WarlordSlot) continue;
                if (ctx.Players[p].Board[s] != null) { ctx.Players[p].Board[s] = null; n++; }
            }
        return n;
    }

    /// <summary>测试注入（非产品）：用真 CardDatabase CardDef 建真 UnitState 直接摆到 seat 的 Board[slot]（仅敌方见证；不入手牌/不走召唤事件）。
    /// armorOrNeg=≥0 时直接覆盖 Armor 字段（模拟带护甲，原版护甲吸收公式由唯一 RuleCore.Hurt 消费）；remnant=true 置 IsRemnant；shield=true 挂 KeywordTable.Shield。失败返回 null。</summary>
    static UnitState V11InjectEnemyUnit(BattleContext ctx, int seat, int slot, CardDef def, int armorOrNeg = -1, bool remnant = false, bool shield = false)
    {
        if (ctx == null || def == null || ctx.Players == null || seat < 0 || seat > 1) return null;
        if (slot < 0 || slot >= BoardSpec.Size || slot == BoardSpec.WarlordSlot) return null;
        if (ctx.Players[seat].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(def), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(seat);
        if (armorOrNeg >= 0) u.Armor = armorOrNeg;
        if (remnant) u.IsRemnant = true;
        if (shield) u.AddKeyword(KeywordTable.Shield, 1);
        ctx.Players[seat].Board[slot] = u;
        return u;
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V11_TL42：TL42 Darkened Skies（可见普通战术，真费 2，targeted=0；v11：单行 ca10 ta10_enemy_hmr 固定 1 点 Normal；休眠 buff bt1 health+3 ⛔不施放）
    //  友方旁观真上场：ASH62 Dire Avenger(4 费) + SW5 Hunting Wolf(1 费)：RaiseEnergy20 → 16 → 15；真打 TL42 2 费 → 13、手牌 −1。
    //  敌方合成盘面（真 ASH68 Night Spinner ×3）：slot3 普通 ASH68(hp8→7)、slot2 残骸 ASH68(hp8→7，仍 IsRemnant)、slot1 带 Shield ASH68（整下吸收 HP 8→8，盾 1→0，但仍经唯一 Hurt 调用 ⇒ 计 applied）；敌方督军 hp H→H−1。
    //  期望 AFTER_PLAY：playCode=0、energy e0→e0−2、handCount −1；己方督军/ASH62/SW5 V6Snap 逐字不变；敌方四目标只有上述 HP 变化；所有单位 Attack/RangedAttack/Armor/MaxHealth/TempBuffs 与基线一致（尤其无人 MaxHealth +3、无人被治疗）；exec+1 steps+1 applied+4 stunned/buffed/declined/drift 全0；RNG 前后相等；棋盘单位数不变。
    //  atomEventsAfterPlay 关键：`原子引擎[FixedDamage]·TL42·step0：组合步骤 0/1 doDamage 固定 1 点（ta10_enemy_hmr；truth 行序 0，…）⇒ 命中 4/4 个目标：…` + 汇总 `…·tactic：… 1 步（damageHits=4）`（Shield 挡下的引擎日志也会引用 by 串，但原子自身行以「原子引擎[」开头；applied 仍=4）。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV11Tl42(BattleDriver drv)
    {
        string fx = "ATOM_V11_TL42"; string cardId = "TL42";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        var eDef = FindCard("ASH68");
        if (eDef == null) { E(fx + ": CardDatabase 找不到敌方见证 ASH68"); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV11Plan(def));
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "] boardUnitsAll=" + V10CountBoardAll(ctx));
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        int cleared = V11ClearMinions(ctx);
        L(fx + " setupReset: clearedNonWarlordUnits=" + cleared + " (fixture-only deterministic synthetic board; product untouched)");
        var vInf = new V7Unit { Id = "ASH62" }; var vBeast = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderSW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": witness SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        var ePlain = V11InjectEnemyUnit(ctx, foe, 3, eDef, 0, false, false);
        var eRem = V11InjectEnemyUnit(ctx, foe, 2, eDef, 0, true, false);
        var eShield = V11InjectEnemyUnit(ctx, foe, 1, eDef, 0, false, true);
        if (ePlain == null || eRem == null || eShield == null) { E(fx + ": 敌方见证注入失败 plain=" + (ePlain != null) + " remnant=" + (eRem != null) + " shielded=" + (eShield != null) + " ⇒ 中止"); yield break; }
        L(fx + " setupEnemyInjected: foeSeat=" + foe + " enemyPlainASH68(slot=3)[" + V6Snap(ePlain) + "] enemyRemnantASH68(slot=2)[" + V6Snap(eRem) + "] enemyShieldedASH68(slot=1)[" + V6Snap(eShield) + "] (fixture-only real CardDef UnitState on foe Board)");
        string my0 = V6Snap(wMy), inf0 = V6Snap(vInf.U), beast0 = V6Snap(vBeast.U), foeW0 = V6Snap(wFoe);
        string plain0 = V6Snap(ePlain), rem0 = V6Snap(eRem), shield0 = V6Snap(eShield);
        int mHp0 = wMy.Health, mMax0 = wMy.MaxHealth, mAtk0 = wMy.Attack, mRng0 = wMy.RangedAttack, mArm0 = wMy.Armor, mTmp0 = V11Tmp(wMy);
        int fHp0 = wFoe.Health, fMax0 = wFoe.MaxHealth, fAtk0 = wFoe.Attack, fRng0 = wFoe.RangedAttack, fArm0 = wFoe.Armor, fTmp0 = V11Tmp(wFoe);
        int plHp0 = ePlain.Health, plMax0 = ePlain.MaxHealth, plAtk0 = ePlain.Attack, plRng0 = ePlain.RangedAttack, plArm0 = ePlain.Armor, plTmp0 = V11Tmp(ePlain);
        int rHp0 = eRem.Health, rMax0 = eRem.MaxHealth, rAtk0 = eRem.Attack, rRng0 = eRem.RangedAttack, rArm0 = eRem.Armor, rTmp0 = V11Tmp(eRem);
        int sHp0 = eShield.Health, sMax0 = eShield.MaxHealth, sAtk0 = eShield.Attack, sRng0 = eShield.RangedAttack, sArm0 = eShield.Armor, sTmp0 = V11Tmp(eShield);
        int enemyTargetsExpected = 4; int boardAll0 = V10CountBoardAll(ctx), boardFoe0 = V10CountBoard(ctx, foe), boardMe0 = V10CountBoard(ctx, me);
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: energy=" + e0 + " handCount=" + h0 + " expectedApplied=" + enemyTargetsExpected + " (foeWarlord+plain+remnant+shielded) rngBefore=" + rng0 + " boardUnitsAll=" + boardAll0 + " boardUnitsFoe=" + boardFoe0 + " boardUnitsMine=" + boardMe0 + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: myWarlord[" + my0 + "] friendlyBystanderASH62[" + inf0 + "] friendlyBystanderSW5[" + beast0 + "] foeWarlord[" + foeW0 + "] enemyPlainASH68[" + plain0 + "] enemyRemnantASH68[" + rem0 + "] enemyShieldedASH68[" + shield0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=0 ta10 enemy HMR auto) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string myA = V6Snap(wMy), infA = V6Snap(vInf.U), beastA = V6Snap(vBeast.U), foeWA = V6Snap(wFoe);
        string plainA = V6Snap(ePlain), remA = V6Snap(eRem), shieldA = V6Snap(eShield);
        int boardAll1 = V10CountBoardAll(ctx), boardFoe1 = V10CountBoard(ctx, foe), boardMe1 = V10CountBoard(ctx, me);
        bool paidOk = code == RuleCodes.OK && eAfter == e0 - 2 && hAfter == h0 - 1;
        bool ownSame = myA == my0 && infA == inf0 && beastA == beast0;
        bool foeWarlordOk = wFoe.Health == fHp0 - 1 && wFoe.MaxHealth == fMax0 && wFoe.Attack == fAtk0 && wFoe.RangedAttack == fRng0 && wFoe.Armor == fArm0 && wFoe.IsAlive && V11Tmp(wFoe) == fTmp0;
        bool plainOk = ePlain.Health == plHp0 - 1 && ePlain.MaxHealth == plMax0 && ePlain.Attack == plAtk0 && ePlain.RangedAttack == plRng0 && ePlain.Armor == plArm0 && V11Tmp(ePlain) == plTmp0 && ePlain.IsAlive && !ePlain.IsRemnant;
        bool remnantOk = eRem.Health == rHp0 - 1 && eRem.MaxHealth == rMax0 && eRem.Attack == rAtk0 && eRem.RangedAttack == rRng0 && eRem.Armor == rArm0 && V11Tmp(eRem) == rTmp0 && eRem.IsAlive && eRem.IsRemnant;
        bool shieldOk = eShield.Health == sHp0 && eShield.MaxHealth == sMax0 && eShield.Attack == sAtk0 && eShield.RangedAttack == sRng0 && eShield.Armor == sArm0 && V11Tmp(eShield) == sTmp0 && eShield.IsAlive && !eShield.HasShield;
        bool dormantHealthNotApplied = myA == my0 && mMax0 == wMy.MaxHealth && fMax0 == wFoe.MaxHealth && plMax0 == ePlain.MaxHealth && rMax0 == eRem.MaxHealth && sMax0 == eShield.MaxHealth
            && V11Tmp(wMy) == mTmp0 && V11Tmp(wFoe) == fTmp0 && ePlain.MaxHealth == plMax0 && ePlain.Attack == plAtk0 && ePlain.RangedAttack == plRng0 && ePlain.Armor == plArm0
            && eRem.Attack == rAtk0 && eRem.RangedAttack == rRng0 && eRem.Armor == rArm0 && eShield.Attack == sAtk0 && eShield.RangedAttack == sRng0 && eShield.Armor == sArm0;
        bool boardCountsSame = boardAll1 == boardAll0 && boardFoe1 == boardFoe0 && boardMe1 == boardMe0;
        bool deltaOk = V11AtomDeltaOk(a0, a1, 1, 1, enemyTargetsExpected);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        bool atomEventsOk = atomCast.IndexOf("原子引擎[FixedDamage]·TL42·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta10_enemy_hmr", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("命中 4/4", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("原子引擎[FixedDamage]·TL42·tactic", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("damageHits=4", StringComparison.Ordinal) >= 0;
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " paidOk=" + paidOk + " expectedApplied=" + enemyTargetsExpected + " ownSame=" + ownSame + " foeWarlordOk=" + foeWarlordOk + " plainTakes1=" + plainOk + " remnantTakes1=" + remnantOk + " shieldedAbsorbsWholeHitShieldConsumed=" + shieldOk + " dormantHealthPlus3NotApplied=" + dormantHealthNotApplied + " boardCountsSame=" + boardCountsSame + " boardUnitsAll=" + boardAll0 + "→" + boardAll1 + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomEventsOk=" + atomEventsOk + " deltaOk=" + deltaOk + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + myA + "] friendlyBystanderASH62[" + infA + "] friendlyBystanderSW5[" + beastA + "] foeWarlord[" + foeWA + "] enemyPlainASH68[" + plainA + "] enemyRemnantASH68[" + remA + "] enemyShieldedASH68[" + shieldA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: TL42 playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际");
        if (!paidOk) E(fx + "_NOT_HIT_PAYMENT: 期望 TL42 真扣2费且手牌−1；实际 energy " + e0 + "→" + eAfter + " hand " + h0 + "→" + hAfter);
        if (!foeWarlordOk) E(fx + "_NOT_HIT_ENEMY_WARLORD: 期望敌方督军 HP " + fHp0 + "→" + (fHp0 - 1) + "、其余属性/MaxHealth 不变；实际见 foeWarlord");
        if (!plainOk) E(fx + "_NOT_HIT_PLAIN_ASH68: 期望普通敌方 ASH68 HP −1 且其余属性/TempBuffs 不变；实际见 enemyPlainASH68");
        if (!remnantOk) E(fx + "_NOT_HIT_REMNANT: 期望残骸 ASH68 HP −1、仍 IsRemnant、其余不变；实际见 enemyRemnantASH68");
        if (!shieldOk) E(fx + "_NOT_HIT_SHIELD: 期望带盾 ASH68 HP 不变、盾被消耗、其余属性不变；实际见 enemyShieldedASH68");
        if (!ownSame) E(fx + "_NOT_HIT_FRIENDLY_HIT: ta10 仅敌方，己方督军/ASH62/SW5 应逐字不变；实际见 after state");
        if (!dormantHealthNotApplied) E(fx + "_NOT_HIT_DORMANT_HEALTH3_FIRED: truth 休眠 buff bt1 health+3 不得施放（无 MaxHealth/HP 增、无 TempBuff）；实际见 after state");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 applied+4(实际 Hurt 调用含被盾吸收者) 其余0；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: TL42 固定1点0 RNG，期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomEventsOk) E(fx + "_NOT_HIT_ATOM_EVENTS: 期望含 step0 固定1 ta10_enemy_hmr 命中4/4 与汇总 damageHits=4；实际 atomEventsAfterPlay 见上");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " paidOk=" + paidOk + " expectedApplied=4"
            + " ownSame=" + ownSame + " foeWarlordOk=" + foeWarlordOk + " plainTakes1=" + plainOk + " remnantTakes1=" + remnantOk + " shieldedAbsorbsWholeHitShieldConsumed=" + shieldOk + " dormantHealthPlus3NotApplied=" + dormantHealthNotApplied + " boardCountsSame=" + boardCountsSame
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomEventsOk=" + atomEventsOk + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "]"
            + " myWarlordBefore[" + my0 + "] myWarlordAfter[" + myA + "] friendlyBystanderASH62Before[" + inf0 + "] friendlyBystanderASH62After[" + infA + "] friendlyBystanderSW5Before[" + beast0 + "] friendlyBystanderSW5After[" + beastA + "]"
            + " foeWarlordBefore[" + foeW0 + "] foeWarlordAfter[" + foeWA + "] enemyPlainBefore[" + plain0 + "] enemyPlainAfter[" + plainA + "] enemyRemnantBefore[" + rem0 + "] enemyRemnantAfter[" + remA + "] enemyShieldedBefore[" + shield0 + "] enemyShieldedAfter[" + shieldA + "]"
            + " countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v11_fixed_damage_TL42_ta10_enemy_hmr_fixed1_dormant_health_plus3_not_applied_shield_absorb_counts_hurt_applied");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V11_SAU38：SAU38 Extermination Protocol（可见普通战术，真费 1，targeted=1；v11：单行 ca10 ta30_chosen 固定 2 点 Normal；休眠 buff bt1 rangeAttackChange=+2 ⛔不施放）
    //  友方旁观真上场：ASH62 Dire Avenger(4 费)：RaiseEnergy20 → 16；真打 SAU38 1 费 → 15、手牌 −1。
    //  敌方合成盘面：slot1 邻兵 ASH68(无甲)、slot2 **chosen 锚点 ASH68（夹具设 Armor=1，hp8）**、slot3 邻兵 ASH68(无甲)。真 SimulatePlay(idx, targetSlot=2)。
    //  期望 AFTER_PLAY：playCode=0、energy e0→e0−1、handCount −1；**仅锚点 Health 8→7**（2 点 Normal 经原版护甲公式 max(1,2−1)=1；Armor 仍1）；
    //    锚点 Attack/RangedAttack/MaxHealth 全保持基线——尤其 **RangedAttack 不 +2**、无 TempBuff（休眠 buff 不施放）；相邻 slot1/slot3、敌方督军、友方 ASH62、己方督军 V6Snap 逐字不变；棋盘计数不变；
    //    exec+1 steps+1 applied+1 stunned/buffed/declined/drift 全0；RNG 不变。
    //  atomEventsAfterPlay 关键：`原子引擎[FixedDamage]·SAU38·step0：组合步骤 0/1 doDamage 固定 2 点（ta30_chosen；truth 行序 0，…）⇒ 命中 1/1 个目标：…#0 Night Spinner(slot=2) HP 8→7` + 汇总 `…·tactic：… 1 步（damageHits=1）`。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV11Sau38(BattleDriver drv)
    {
        string fx = "ATOM_V11_SAU38"; string cardId = "SAU38";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        var eDef = FindCard("ASH68");
        if (eDef == null) { E(fx + ": CardDatabase 找不到敌方见证 ASH68"); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV11Plan(def));
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "] boardUnitsAll=" + V10CountBoardAll(ctx));
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        int cleared = V11ClearMinions(ctx);
        L(fx + " setupReset: clearedNonWarlordUnits=" + cleared + " (fixture-only deterministic synthetic board; product untouched)");
        var vInf = new V7Unit { Id = "ASH62" };
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        int targetSlot = 2; const int targetArmor = 1; int expectedDamage = 2 - targetArmor; if (expectedDamage < 1) expectedDamage = 1;
        var eAdjOuter = V11InjectEnemyUnit(ctx, foe, 1, eDef, 0, false, false);
        var eTarget = V11InjectEnemyUnit(ctx, foe, targetSlot, eDef, targetArmor, false, false);
        var eAdjInner = V11InjectEnemyUnit(ctx, foe, 3, eDef, 0, false, false);
        if (eAdjOuter == null || eTarget == null || eAdjInner == null) { E(fx + ": 敌方见证注入失败 outer=" + (eAdjOuter != null) + " target=" + (eTarget != null) + " inner=" + (eAdjInner != null) + " ⇒ 中止"); yield break; }
        L(fx + " setupEnemyInjected: foeSeat=" + foe + " adjacentOuterASH68(slot=1)[" + V6Snap(eAdjOuter) + "] chosenArmoredASH68(slot=2, fixtureArmor=" + targetArmor + ")[" + V6Snap(eTarget) + "] adjacentInnerASH68(slot=3)[" + V6Snap(eAdjInner) + "] (fixture-only real CardDef UnitState on foe Board)");
        string my0 = V6Snap(wMy), inf0 = V6Snap(vInf.U), foeW0 = V6Snap(wFoe), outer0 = V6Snap(eAdjOuter), target0 = V6Snap(eTarget), inner0 = V6Snap(eAdjInner);
        int tHp0 = eTarget.Health, tMax0 = eTarget.MaxHealth, tAtk0 = eTarget.Attack, tRng0 = eTarget.RangedAttack, tArm0 = eTarget.Armor, tTmp0 = V11Tmp(eTarget);
        int tTrait0 = eTarget.TraitEffects != null ? eTarget.TraitEffects.Count : -1;
        int boardAll0 = V10CountBoardAll(ctx), boardFoe0 = V10CountBoard(ctx, foe), boardMe0 = V10CountBoard(ctx, me);
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: energy=" + e0 + " handCount=" + h0 + " targetSlot=" + targetSlot + " targetArmor=" + tArm0 + " expectedApplied=1 expectedArmorReducedDamage=" + expectedDamage + " rngBefore=" + rng0 + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: myWarlord[" + my0 + "] friendlyBystanderASH62[" + inf0 + "] foeWarlord[" + foeW0 + "] adjacentOuterASH68[" + outer0 + "] chosenArmoredASH68[" + target0 + "] adjacentInnerASH68[" + inner0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + targetSlot + " (chosen=foe Board[slot] armored ASH68) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string myA = V6Snap(wMy), infA = V6Snap(vInf.U), foeWA = V6Snap(wFoe), outerA = V6Snap(eAdjOuter), targetA = V6Snap(eTarget), innerA = V6Snap(eAdjInner);
        int boardAll1 = V10CountBoardAll(ctx), boardFoe1 = V10CountBoard(ctx, foe), boardMe1 = V10CountBoard(ctx, me);
        bool paidOk = code == RuleCodes.OK && eAfter == e0 - 1 && hAfter == h0 - 1;
        bool targetHpOk = eTarget.Health == tHp0 - expectedDamage && eTarget.MaxHealth == tMax0 && eTarget.IsAlive && eTarget.Armor == tArm0;
        bool targetRangedNotBuff = eTarget.RangedAttack == tRng0 && eTarget.Attack == tAtk0 && V11Tmp(eTarget) == tTmp0 && (eTarget.TraitEffects != null ? eTarget.TraitEffects.Count : -1) == tTrait0;
        bool othersSame = myA == my0 && infA == inf0 && foeWA == foeW0 && outerA == outer0 && innerA == inner0;
        bool boardCountsSame = boardAll1 == boardAll0 && boardFoe1 == boardFoe0 && boardMe1 == boardMe0;
        bool deltaOk = V11AtomDeltaOk(a0, a1, 1, 1, 1);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        bool atomEventsOk = atomCast.IndexOf("原子引擎[FixedDamage]·SAU38·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("固定 2 点", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("slot=2", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("原子引擎[FixedDamage]·SAU38·tactic", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("damageHits=1", StringComparison.Ordinal) >= 0;
        string cAfter = AtomCounters();
        bool targetOk = targetHpOk && targetRangedNotBuff;
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " paidOk=" + paidOk + " targetSlot=" + targetSlot + " targetArmor=" + tArm0 + " expectedArmorReducedDamage=" + expectedDamage + " targetOk=" + targetOk + " targetHpOk=" + targetHpOk + " targetRangedNotBuff=" + targetRangedNotBuff + " othersSame=" + othersSame + " boardCountsSame=" + boardCountsSame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomEventsOk=" + atomEventsOk + " deltaOk=" + deltaOk + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + myA + "] friendlyBystanderASH62[" + infA + "] foeWarlord[" + foeWA + "] adjacentOuterASH68[" + outerA + "] chosenArmoredASH68[" + targetA + "] adjacentInnerASH68[" + innerA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: SAU38 playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际");
        if (!paidOk) E(fx + "_NOT_HIT_PAYMENT: 期望 SAU38 真扣1费且手牌−1；实际 energy " + e0 + "→" + eAfter + " hand " + h0 + "→" + hAfter);
        if (!targetHpOk) E(fx + "_NOT_HIT_ARMORED_TARGET: 期望锚点 HP " + tHp0 + "→" + (tHp0 - expectedDamage) + "（Armor " + tArm0 + " 吸收后）、MaxHealth/Armor 不变；实际见 chosenArmoredASH68");
        if (!targetRangedNotBuff) E(fx + "_NOT_HIT_DORMANT_RANGE_PLUS2_FIRED: 期望锚点 RangedAttack 保持基线 " + tRng0 + "、Attack 不变、无 TempBuff/traitRecs；实际见 chosenArmoredASH68");
        if (!othersSame) E(fx + "_NOT_HIT_TA30_ONLY_CHOSEN: ta30 仅打点定锚点；相邻/督军/友方应逐字不变；实际见 after state");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 applied+1 其余0；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: SAU38 固定2点0 RNG，期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomEventsOk) E(fx + "_NOT_HIT_ATOM_EVENTS: 期望含 step0 固定2 ta30_chosen 命中1/1 slot=2 与汇总 damageHits=1；实际 atomEventsAfterPlay 见上");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " paidOk=" + paidOk + " targetSlot=" + targetSlot + " targetArmor=" + tArm0 + " expectedApplied=1 expectedArmorReducedDamage=" + expectedDamage
            + " targetOk=" + targetOk + " targetHpOk=" + targetHpOk + " targetRangedNotBuff=" + targetRangedNotBuff + " othersSame=" + othersSame + " boardCountsSame=" + boardCountsSame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomEventsOk=" + atomEventsOk + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "]"
            + " myWarlordBefore[" + my0 + "] myWarlordAfter[" + myA + "] friendlyBystanderASH62Before[" + inf0 + "] friendlyBystanderASH62After[" + infA + "] foeWarlordBefore[" + foeW0 + "] foeWarlordAfter[" + foeWA + "] adjacentOuterBefore[" + outer0 + "] adjacentOuterAfter[" + outerA + "] chosenArmoredBefore[" + target0 + "] chosenArmoredAfter[" + targetA + "] adjacentInnerBefore[" + inner0 + "] adjacentInnerAfter[" + innerA + "]"
            + " countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v11_fixed_damage_SAU38_ta30_chosen_fixed2_armor_reduced_to1_dormant_range_plus2_not_applied_adjacent_untouched");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V11_EB17：Particle Whip（隐藏真 CardDef id eb17…；真费 6，targeted=1，2 行；v11：row0 ca10 ta30_chosen 固定 8（休眠镜像 maxTargets=1）+ row1 ca10 ta110_adjacent_enemy_hmr 固定 3；两行休眠 buff bt1 melee+1 untilPlayerTurnStart=1 ⛔不施放；summon.unitsToSummon_null=1 ⛔不召唤）
    //  ⚠ 隐藏卡可玩性未证；真 CardDef 注入真手牌打出，不等于正常获取途径。友方旁观真上场 ASH62(4 费)+SW5(1 费)：Raise20 →16 →15；真打 eb17 6 费 →9、手牌 −1。
    //  敌方合成盘面（全部真 ASH68）：slot0 远兵无修正；slot1 **外侧残骸**(IsRemnant)；slot2 **chosen 锚点（夹具 Armor=2）**；slot3 **内侧邻兵**；slot5 另一翼（右翼最内）。左翼由内到外槽序 3→2→1→0；锚点 slot2 的相邻原序 = 外侧 slot1 → 内侧 slot3。
    //  期望 AFTER_PLAY：playCode=0、energy e0→e0−6、handCount −1；**锚点 8 点经 Armor2 实扣 6（hp8→2，仍存活，Armor 仍2，只吃 row0 一次、不在自己的相邻表里）**；**外侧残骸 8→5（仍 IsRemnant）**、**内侧邻兵 8→5**（各恰 −3）；远兵/另一翼/敌方督军/友方 ASH62/SW5/己方督军 V6Snap 逐字不变；
    //    全体 Attack/RangedAttack/Armor/MaxHealth/Health(未伤者)/TempBuffs/TraitEffects 与基线一致：尤其锚点及两邻 **Attack 不 +1**、无 TempBuff（休眠 melee+1 不施放）；
    //    **无召唤**：双方棋盘单位数不变（mine3=督军+ASH62+SW5；foe6=督军+5兵）、槽位引用不变、无敌方新单位；exec+1 steps+2 applied+3（row0锚点1+row1两邻2）其余计数增量0；RNG 不变。
    //  atomEventsAfterPlay 关键：step0 `原子引擎[FixedDamage]·eb17…·step0：组合步骤 0/2 doDamage 固定 8 点（ta30_chosen；…）⇒ 命中 1/1 个目标：#0 Night Spinner(slot=2) HP 8→2`；
    //    step1 `…·step1：组合步骤 1/2 doDamage 固定 3 点（ta110_adjacent_enemy_hmr；…）⇒ 命中 2/2 个目标：#0 Night Spinner(slot=1,残骸) HP 8→5；#1 Night Spinner(slot=3) HP 8→5`；汇总 `原子引擎[FixedDamage+FixedDamage]·eb17…·tactic：… 2 步（damageHits=3）`。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV11Eb17(BattleDriver drv)
    {
        string fx = "ATOM_V11_EB17"; string cardId = "eb17cd22c6a5d7941a7456838d927ab1";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到隐藏真 CardDef " + cardId); yield break; }
        var eDef = FindCard("ASH68");
        if (eDef == null) { E(fx + ": CardDatabase 找不到敌方见证 ASH68"); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV11Plan(def));
        L(fx + " hiddenCardNote: hidden engine-only real CardDef injected to hand (fixture-only; acquisition/UI playability unproven)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "] boardUnitsAll=" + V10CountBoardAll(ctx));
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        int cleared = V11ClearMinions(ctx);
        L(fx + " setupReset: clearedNonWarlordUnits=" + cleared + " (fixture-only deterministic synthetic board; product untouched)");
        var vInf = new V7Unit { Id = "ASH62" }; var vBeast = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderSW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": witness SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        int anchorSlot = 2; const int anchorArmor = 2; int expectedAnchorDamage = 8 - anchorArmor; if (expectedAnchorDamage < 1) expectedAnchorDamage = 1;
        var eFar = V11InjectEnemyUnit(ctx, foe, 0, eDef, 0, false, false);
        var eOuter = V11InjectEnemyUnit(ctx, foe, 1, eDef, 0, true, false);
        var eAnchor = V11InjectEnemyUnit(ctx, foe, anchorSlot, eDef, anchorArmor, false, false);
        var eInner = V11InjectEnemyUnit(ctx, foe, 3, eDef, 0, false, false);
        var eOther = V11InjectEnemyUnit(ctx, foe, 5, eDef, 0, false, false);
        if (eFar == null || eOuter == null || eAnchor == null || eInner == null || eOther == null) { E(fx + ": 敌方见证注入失败 ⇒ 中止 far=" + (eFar != null) + " outer=" + (eOuter != null) + " anchor=" + (eAnchor != null) + " inner=" + (eInner != null) + " other=" + (eOther != null)); yield break; }
        L(fx + " setupEnemyInjected: foeSeat=" + foe + " farASH68(slot=0)[" + V6Snap(eFar) + "] outerRemnantASH68(slot=1)[" + V6Snap(eOuter) + "] chosenAnchorASH68(slot=2, fixtureArmor=" + anchorArmor + ")[" + V6Snap(eAnchor) + "] innerASH68(slot=3)[" + V6Snap(eInner) + "] otherWingASH68(slot=5)[" + V6Snap(eOther) + "] (fixture-only real CardDef UnitState on foe Board)");
        string my0 = V6Snap(wMy), inf0 = V6Snap(vInf.U), beast0 = V6Snap(vBeast.U), foeW0 = V6Snap(wFoe);
        string far0 = V6Snap(eFar), outer0 = V6Snap(eOuter), anchor0 = V6Snap(eAnchor), inner0 = V6Snap(eInner), other0 = V6Snap(eOther);
        int aHp0 = eAnchor.Health, aMax0 = eAnchor.MaxHealth, aAtk0 = eAnchor.Attack, aRng0 = eAnchor.RangedAttack, aArm0 = eAnchor.Armor, aTmp0 = V11Tmp(eAnchor);
        int oHp0 = eOuter.Health, oMax0 = eOuter.MaxHealth, oAtk0 = eOuter.Attack, oRng0 = eOuter.RangedAttack, oArm0 = eOuter.Armor, oTmp0 = V11Tmp(eOuter);
        int iHp0 = eInner.Health, iMax0 = eInner.MaxHealth, iAtk0 = eInner.Attack, iRng0 = eInner.RangedAttack, iArm0 = eInner.Armor, iTmp0 = V11Tmp(eInner);
        int mAtk0 = wMy.Attack, mRng0 = wMy.RangedAttack, mArm0 = wMy.Armor, mTmp0 = V11Tmp(wMy);
        int fHp0 = eFar.Health, fAtk0 = eFar.Attack, fRng0 = eFar.RangedAttack;
        int xHp0 = eOther.Health, xAtk0 = eOther.Attack, xRng0 = eOther.RangedAttack;
        int boardAll0 = V10CountBoardAll(ctx), boardFoe0 = V10CountBoard(ctx, foe), boardMe0 = V10CountBoard(ctx, me);
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: energy=" + e0 + " handCount=" + h0 + " targetSlot=" + anchorSlot + " anchorArmor=" + aArm0 + " expectedAnchorDamage=" + expectedAnchorDamage + " expectedApplied=3 (row0 anchor1 + row1 outer+inner2) rngBefore=" + rng0 + " boardUnitsAll=" + boardAll0 + " boardUnitsFoe=" + boardFoe0 + " boardUnitsMine=" + boardMe0 + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: myWarlord[" + my0 + "] friendlyBystanderASH62[" + inf0 + "] friendlyBystanderSW5[" + beast0 + "] foeWarlord[" + foeW0 + "] farASH68[" + far0 + "] outerRemnantASH68[" + outer0 + "] chosenAnchorASH68[" + anchor0 + "] innerASH68[" + inner0 + "] otherWingASH68[" + other0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + anchorSlot + " (chosen=foe Board[slot] ASH68 at left-wing middle; row1 adjacency expected outer slot1 then inner slot3) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, anchorSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string myA = V6Snap(wMy), infA = V6Snap(vInf.U), beastA = V6Snap(vBeast.U), foeWA = V6Snap(wFoe);
        string farA = V6Snap(eFar), outerA = V6Snap(eOuter), anchorA = V6Snap(eAnchor), innerA = V6Snap(eInner), otherA = V6Snap(eOther);
        int boardAll1 = V10CountBoardAll(ctx), boardFoe1 = V10CountBoard(ctx, foe), boardMe1 = V10CountBoard(ctx, me);
        bool paidOk = code == RuleCodes.OK && eAfter == e0 - 6 && hAfter == h0 - 1;
        bool anchorOk = eAnchor.Health == aHp0 - expectedAnchorDamage && eAnchor.MaxHealth == aMax0 && eAnchor.Armor == aArm0 && eAnchor.Attack == aAtk0 && eAnchor.RangedAttack == aRng0 && V11Tmp(eAnchor) == aTmp0 && eAnchor.IsAlive && ReferenceEquals(ctx.Players[foe].Board[anchorSlot], eAnchor);
        bool outerOk = eOuter.Health == oHp0 - 3 && eOuter.MaxHealth == oMax0 && eOuter.Armor == oArm0 && eOuter.Attack == oAtk0 && eOuter.RangedAttack == oRng0 && V11Tmp(eOuter) == oTmp0 && eOuter.IsAlive && eOuter.IsRemnant && ReferenceEquals(ctx.Players[foe].Board[1], eOuter);
        bool innerOk = eInner.Health == iHp0 - 3 && eInner.MaxHealth == iMax0 && eInner.Armor == iArm0 && eInner.Attack == iAtk0 && eInner.RangedAttack == iRng0 && V11Tmp(eInner) == iTmp0 && eInner.IsAlive && ReferenceEquals(ctx.Players[foe].Board[3], eInner);
        bool farOtherUntouched = farA == far0 && otherA == other0 && eFar.IsAlive && eOther.IsAlive && eFar.Health == fHp0 && eOther.Health == xHp0 && eFar.Attack == fAtk0 && eFar.RangedAttack == fRng0 && eOther.Attack == xAtk0 && eOther.RangedAttack == xRng0 && ReferenceEquals(ctx.Players[foe].Board[0], eFar) && ReferenceEquals(ctx.Players[foe].Board[5], eOther);
        bool foeWarlordOk = foeWA == foeW0;
        bool ownSame = myA == my0 && infA == inf0 && beastA == beast0;
        bool dormantMeleeNotApplied = eAnchor.Attack == aAtk0 && eAnchor.RangedAttack == aRng0 && V11Tmp(eAnchor) == aTmp0 && eOuter.Attack == oAtk0 && eOuter.RangedAttack == oRng0 && V11Tmp(eOuter) == oTmp0 && eInner.Attack == iAtk0 && eInner.RangedAttack == iRng0 && V11Tmp(eInner) == iTmp0
            && eFar.Attack == fAtk0 && eFar.RangedAttack == fRng0 && eOther.Attack == xAtk0 && eOther.RangedAttack == xRng0 && wMy.Attack == mAtk0 && wMy.RangedAttack == mRng0 && wMy.Armor == mArm0 && V11Tmp(wMy) == mTmp0 && ownSame && foeWarlordOk;
        bool noSummon = boardAll1 == boardAll0 && boardFoe1 == boardFoe0 && boardMe1 == boardMe0 && ReferenceEquals(ctx.Players[foe].Board[0], eFar) && ReferenceEquals(ctx.Players[foe].Board[1], eOuter) && ReferenceEquals(ctx.Players[foe].Board[anchorSlot], eAnchor) && ReferenceEquals(ctx.Players[foe].Board[3], eInner) && ReferenceEquals(ctx.Players[foe].Board[5], eOther);
        bool deltaOk = V11AtomDeltaOk(a0, a1, 1, 2, 3);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int pS0 = atomCast.IndexOf("原子引擎[FixedDamage]·eb17cd22c6a5d7941a7456838d927ab1·step0", StringComparison.Ordinal);
        int pS1 = atomCast.IndexOf("原子引擎[FixedDamage]·eb17cd22c6a5d7941a7456838d927ab1·step1", StringComparison.Ordinal);
        int pSum = atomCast.IndexOf("原子引擎[FixedDamage+FixedDamage]·eb17cd22c6a5d7941a7456838d927ab1·tactic", StringComparison.Ordinal);
        bool atomEventsOk = pS0 >= 0 && pS1 > pS0 && pSum > pS1 && atomCast.IndexOf("固定 8 点", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("固定 3 点", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta110_adjacent_enemy_hmr", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("残骸", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0;
        string cAfter = AtomCounters();
        bool effectOk = anchorOk && outerOk && innerOk;
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " paidOk=" + paidOk + " targetSlot=" + anchorSlot + " anchorArmor=" + aArm0 + " expectedAnchorDamage=" + expectedAnchorDamage + " expectedApplied=3 effectOk=" + effectOk + " anchorOk=" + anchorOk + " outerRemnantOk=" + outerOk + " innerOk=" + innerOk + " farOtherUntouched=" + farOtherUntouched + " foeWarlordUntouched=" + foeWarlordOk + " ownSame=" + ownSame + " dormantMeleePlus1NotApplied=" + dormantMeleeNotApplied + " noSummon=" + noSummon + " boardUnitsAll=" + boardAll0 + "→" + boardAll1 + " boardUnitsFoe=" + boardFoe0 + "→" + boardFoe1 + " boardUnitsMine=" + boardMe0 + "→" + boardMe1 + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomEventsOk=" + atomEventsOk + " deltaOk=" + deltaOk + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + myA + "] friendlyBystanderASH62[" + infA + "] friendlyBystanderSW5[" + beastA + "] foeWarlord[" + foeWA + "] farASH68[" + farA + "] outerRemnantASH68[" + outerA + "] chosenAnchorASH68[" + anchorA + "] innerASH68[" + innerA + "] otherWingASH68[" + otherA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: Particle Whip playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际");
        if (!paidOk) E(fx + "_NOT_HIT_PAYMENT: 期望 eb17 真扣6费且手牌−1；实际 energy " + e0 + "→" + eAfter + " hand " + h0 + "→" + hAfter);
        if (!anchorOk) E(fx + "_NOT_HIT_ANCHOR: 期望锚点 HP " + aHp0 + "→" + (aHp0 - expectedAnchorDamage) + "（8 点经 Armor " + aArm0 + " 后实扣 " + expectedAnchorDamage + "，只吃一次 row0）、Armor/Attack/Ranged/MaxHealth 不变且仍在原槽；实际见 chosenAnchorASH68");
        if (!outerOk) E(fx + "_NOT_HIT_OUTER_REMNANT: 期望外侧残骸 HP " + oHp0 + "→" + (oHp0 - 3) + "、仍 IsRemnant、其余不变；实际见 outerRemnantASH68");
        if (!innerOk) E(fx + "_NOT_HIT_INNER: 期望内侧邻兵 HP " + iHp0 + "→" + (iHp0 - 3) + "、其余不变；实际见 innerASH68");
        if (!farOtherUntouched || !foeWarlordOk) E(fx + "_NOT_HIT_NON_TARGETS: 远兵/另一翼/敌方督军应逐字不变；实际见 after state");
        if (!ownSame) E(fx + "_NOT_HIT_FRIENDLY_CHANGED: 己方督军/ASH62/SW5 应逐字不变；实际见 after state");
        if (!dormantMeleeNotApplied) E(fx + "_NOT_HIT_DORMANT_MELEE_PLUS1_FIRED: truth 休眠 buff bt1 melee+1 untilPlayerTurnStart 不得施放（攻击不 +1、无 TempBuff）；实际见 after state");
        if (!noSummon) E(fx + "_NOT_HIT_DORMANT_SUMMON_FIRED: truth summon.unitsToSummon_null=1 休眠槽不得召唤；期望棋盘单位数/槽位引用不变；实际 boardUnits " + boardAll0 + "→" + boardAll1);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+2 applied+3(stunned/buffed/declined/drift全0)；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: eb17 固定8/3 0 RNG（maxTargets=1 仅 ta30 镜像不掷），期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomEventsOk) E(fx + "_NOT_HIT_ATOM_EVENTS: 期望 step0 固定8 ta30_chosen 命中1/1 → step1 固定3 ta110_adjacent_enemy_hmr 命中2/2(含残骸) → 汇总 damageHits=3 顺序；实际 atomEventsAfterPlay 见上");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " hiddenEngineOnlyCard=" + (def.InventoryOptions == 10) + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " paidOk=" + paidOk + " targetSlot=" + anchorSlot + " anchorArmor=" + aArm0 + " expectedAnchorDamage=" + expectedAnchorDamage + " expectedApplied=3"
            + " effectOk=" + effectOk + " anchorOk=" + anchorOk + " outerRemnantOk=" + outerOk + " innerOk=" + innerOk + " farOtherUntouched=" + farOtherUntouched + " foeWarlordUntouched=" + foeWarlordOk + " ownSame=" + ownSame + " dormantMeleePlus1NotApplied=" + dormantMeleeNotApplied + " noSummon=" + noSummon + " boardUnitsAll=" + boardAll0 + "→" + boardAll1 + " boardUnitsFoe=" + boardFoe0 + "→" + boardFoe1 + " boardUnitsMine=" + boardMe0 + "→" + boardMe1
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomEventsOk=" + atomEventsOk + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "]"
            + " myWarlordBefore[" + my0 + "] myWarlordAfter[" + myA + "] friendlyBystanderASH62Before[" + inf0 + "] friendlyBystanderASH62After[" + infA + "] friendlyBystanderSW5Before[" + beast0 + "] friendlyBystanderSW5After[" + beastA + "] foeWarlordBefore[" + foeW0 + "] foeWarlordAfter[" + foeWA + "] farBefore[" + far0 + "] farAfter[" + farA + "] outerRemnantBefore[" + outer0 + "] outerRemnantAfter[" + outerA + "] chosenAnchorBefore[" + anchor0 + "] chosenAnchorAfter[" + anchorA + "] innerBefore[" + inner0 + "] innerAfter[" + innerA + "] otherWingBefore[" + other0 + "] otherWingAfter[" + otherA + "]"
            + " countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v11_fixed_damage_EB17_hidden_real_CardDef_two_rows_chosen8_armor2_to6_then_adjacent3x2_outer_remnant_then_inner_no_melee_plus1_no_summon");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  ATOM_V11_9238：Master of the Fleet（隐藏真 CardDef id 9238…；真费 2，targeted=1，2 行；v11：row0 ca10 ta30_chosen 固定 1（休眠镜像 enemyUnits/hero/minions/remnants=1）+ row1 ca10 ta110_adjacent_enemy_hmr 固定 1；两行休眠 buff bt1 rangeAttackChange=-2 untilPlayerTurnStart=1 ⛔绝不施放）
    //  ⚠ 隐藏卡可玩性未证；真 CardDef 注入真手牌打出，不等于正常获取途径。友方旁观真上场 ASH62(4 费)+SW5(1 费)：Raise20 →16 →15；真打 9238 2 费 →13、手牌 −1。
    //  敌方合成盘面（全部真 ASH68 无护甲修正）：slot0 远兵、slot1 外侧邻兵、slot2 **chosen 锚点**、slot3 内侧邻兵、slot5 另一翼（右翼最内）。锚点 slot2 相邻原序 = 外侧 slot1 → 内侧 slot3。
    //  期望 AFTER_PLAY：playCode=0、energy e0→e0−2、handCount −1；**锚点 hp8→7（仅 row0 的1，不双打；虽 ta30 truth 带 enemyUnits=1 等镜像，GetTargets ta30 只收 chosen 不筛）**；**外侧 slot1 8→7、内侧 slot3 8→7（row1 各恰1）**；
    //    远兵/另一翼/敌方督军/友方 ASH62/SW5/己方督军 V6Snap 逐字不变；全体 Attack/Armor/MaxHealth/TempBuffs/TraitEffects 不变；
    //    **休眠负值 rangeAttackChange=-2 ⛔不施放**：锚点/两邻/全部单位 RangedAttack 保持基线（不下调2、不出现 ranged TempBuff），无属性被改变；
    //    exec+1 steps+2 applied+3（row0锚点1+row1两邻2）stunned/buffed/declined/drift 增量0；RNG 不变；棋盘单位数不变。
    //  atomEventsAfterPlay 关键：step0 `原子引擎[FixedDamage]·9238…·step0：组合步骤 0/2 doDamage 固定 1 点（ta30_chosen；…）⇒ 命中 1/1 个目标：#0 Night Spinner(slot=2) HP 8→7`；
    //    step1 `…·step1：组合步骤 1/2 doDamage 固定 1 点（ta110_adjacent_enemy_hmr；…）⇒ 命中 2/2 个目标：#0 Night Spinner(slot=1) HP 8→7；#1 Night Spinner(slot=3) HP 8→7`；汇总 `原子引擎[FixedDamage+FixedDamage]·9238…·tactic：… 2 步（damageHits=3）`。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunAtomV11MasterOfFleet(BattleDriver drv)
    {
        string fx = "ATOM_V11_9238"; string cardId = "9238c27730a0c424288d46ed0f4a742c";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到隐藏真 CardDef " + cardId); yield break; }
        var eDef = FindCard("ASH68");
        if (eDef == null) { E(fx + ": CardDatabase 找不到敌方见证 ASH68"); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV11Plan(def));
        L(fx + " hiddenCardNote: hidden engine-only real CardDef injected to hand (fixture-only; acquisition/UI playability unproven)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "] boardUnitsAll=" + V10CountBoardAll(ctx));
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        int cleared = V11ClearMinions(ctx);
        L(fx + " setupReset: clearedNonWarlordUnits=" + cleared + " (fixture-only deterministic synthetic board; product untouched)");
        var vInf = new V7Unit { Id = "ASH62" }; var vBeast = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderASH62", "ASH62", vInf);
        if (vInf.U == null || vInf.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderSW5", "SW5", vBeast);
        if (vBeast.U == null || vBeast.Slot < 0) { E(fx + ": witness SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        int anchorSlot = 2;
        var eFar = V11InjectEnemyUnit(ctx, foe, 0, eDef, 0, false, false);
        var eOuter = V11InjectEnemyUnit(ctx, foe, 1, eDef, 0, false, false);
        var eAnchor = V11InjectEnemyUnit(ctx, foe, anchorSlot, eDef, 0, false, false);
        var eInner = V11InjectEnemyUnit(ctx, foe, 3, eDef, 0, false, false);
        var eOther = V11InjectEnemyUnit(ctx, foe, 5, eDef, 0, false, false);
        if (eFar == null || eOuter == null || eAnchor == null || eInner == null || eOther == null) { E(fx + ": 敌方见证注入失败 ⇒ 中止 far=" + (eFar != null) + " outer=" + (eOuter != null) + " anchor=" + (eAnchor != null) + " inner=" + (eInner != null) + " other=" + (eOther != null)); yield break; }
        L(fx + " setupEnemyInjected: foeSeat=" + foe + " farASH68(slot=0)[" + V6Snap(eFar) + "] outerASH68(slot=1)[" + V6Snap(eOuter) + "] chosenAnchorASH68(slot=2)[" + V6Snap(eAnchor) + "] innerASH68(slot=3)[" + V6Snap(eInner) + "] otherWingASH68(slot=5)[" + V6Snap(eOther) + "] (fixture-only real CardDef UnitState on foe Board)");
        string my0 = V6Snap(wMy), inf0 = V6Snap(vInf.U), beast0 = V6Snap(vBeast.U), foeW0 = V6Snap(wFoe);
        string far0 = V6Snap(eFar), outer0 = V6Snap(eOuter), anchor0 = V6Snap(eAnchor), inner0 = V6Snap(eInner), other0 = V6Snap(eOther);
        int mAtk0 = wMy.Attack, mRng0 = wMy.RangedAttack, mArm0 = wMy.Armor, mTmp0 = V11Tmp(wMy);
        int aHp0 = eAnchor.Health, aMax0 = eAnchor.MaxHealth, aAtk0 = eAnchor.Attack, aRng0 = eAnchor.RangedAttack, aArm0 = eAnchor.Armor, aTmp0 = V11Tmp(eAnchor);
        int oHp0 = eOuter.Health, oMax0 = eOuter.MaxHealth, oAtk0 = eOuter.Attack, oRng0 = eOuter.RangedAttack, oArm0 = eOuter.Armor, oTmp0 = V11Tmp(eOuter);
        int iHp0 = eInner.Health, iMax0 = eInner.MaxHealth, iAtk0 = eInner.Attack, iRng0 = eInner.RangedAttack, iArm0 = eInner.Armor, iTmp0 = V11Tmp(eInner);
        int boardAll0 = V10CountBoardAll(ctx), boardFoe0 = V10CountBoard(ctx, foe), boardMe0 = V10CountBoard(ctx, me);
        var inst = AddToHand(ctx, me, def);
        int idx = HandIndexOf(ctx, me, inst);
        int evPlay = ctx.Events.Count;
        Gof72UiAtom a0 = Gof72UiAtomNow();
        int rng0 = ctx.RandomNumbersIndex;
        int e0 = ctx.Players[me].Energy; int h0 = ctx.Players[me].Hand.Count;
        L(fx + " baselineBeforeCast: energy=" + e0 + " handCount=" + h0 + " targetSlot=" + anchorSlot + " expectedApplied=3 (row0 anchor1 + row1 outer+inner2) rngBefore=" + rng0 + " boardUnitsAll=" + boardAll0 + " boardUnitsFoe=" + boardFoe0 + " boardUnitsMine=" + boardMe0 + " counters[" + Gof72UiAtomText(a0) + "]");
        L(fx + " baselineBeforeCastState: myWarlord[" + my0 + "] friendlyBystanderASH62[" + inf0 + "] friendlyBystanderSW5[" + beast0 + "] foeWarlord[" + foeW0 + "] farASH68[" + far0 + "] outerASH68[" + outer0 + "] chosenAnchorASH68[" + anchor0 + "] innerASH68[" + inner0 + "] otherWingASH68[" + other0 + "]");
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + anchorSlot + " (chosen=foe Board[slot] ASH68 at left-wing middle; row1 adjacency expected outer slot1 then inner slot3) countersBefore[" + AtomCounters() + "]");
        int code = drv.SimulatePlay(idx, anchorSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom a1 = Gof72UiAtomNow();
        int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy; int hAfter = ctx.Players[me].Hand.Count;
        string myA = V6Snap(wMy), infA = V6Snap(vInf.U), beastA = V6Snap(vBeast.U), foeWA = V6Snap(wFoe);
        string farA = V6Snap(eFar), outerA = V6Snap(eOuter), anchorA = V6Snap(eAnchor), innerA = V6Snap(eInner), otherA = V6Snap(eOther);
        int boardAll1 = V10CountBoardAll(ctx), boardFoe1 = V10CountBoard(ctx, foe), boardMe1 = V10CountBoard(ctx, me);
        bool paidOk = code == RuleCodes.OK && eAfter == e0 - 2 && hAfter == h0 - 1;
        bool anchorOk = eAnchor.Health == aHp0 - 1 && eAnchor.MaxHealth == aMax0 && eAnchor.Armor == aArm0 && eAnchor.Attack == aAtk0 && eAnchor.RangedAttack == aRng0 && V11Tmp(eAnchor) == aTmp0 && eAnchor.IsAlive && ReferenceEquals(ctx.Players[foe].Board[anchorSlot], eAnchor);
        bool outerOk = eOuter.Health == oHp0 - 1 && eOuter.MaxHealth == oMax0 && eOuter.Armor == oArm0 && eOuter.Attack == oAtk0 && eOuter.RangedAttack == oRng0 && V11Tmp(eOuter) == oTmp0 && eOuter.IsAlive && ReferenceEquals(ctx.Players[foe].Board[1], eOuter);
        bool innerOk = eInner.Health == iHp0 - 1 && eInner.MaxHealth == iMax0 && eInner.Armor == iArm0 && eInner.Attack == iAtk0 && eInner.RangedAttack == iRng0 && V11Tmp(eInner) == iTmp0 && eInner.IsAlive && ReferenceEquals(ctx.Players[foe].Board[3], eInner);
        bool farOtherUntouched = farA == far0 && otherA == other0 && eFar.IsAlive && eOther.IsAlive;
        bool foeWarlordOk = foeWA == foeW0;
        bool ownSame = myA == my0 && infA == inf0 && beastA == beast0;
        bool dormantRangeMinus2NotApplied = eAnchor.RangedAttack == aRng0 && eOuter.RangedAttack == oRng0 && eInner.RangedAttack == iRng0 && V11Tmp(eAnchor) == aTmp0 && V11Tmp(eOuter) == oTmp0 && V11Tmp(eInner) == iTmp0
            && eAnchor.Attack == aAtk0 && eOuter.Attack == oAtk0 && eInner.Attack == iAtk0 && eAnchor.Armor == aArm0 && eOuter.Armor == oArm0 && eInner.Armor == iArm0
            && wMy.Attack == mAtk0 && wMy.RangedAttack == mRng0 && wMy.Armor == mArm0 && V11Tmp(wMy) == mTmp0 && ownSame && foeWarlordOk;
        bool boardStable = boardAll1 == boardAll0 && boardFoe1 == boardFoe0 && boardMe1 == boardMe0 && ReferenceEquals(ctx.Players[foe].Board[0], eFar) && ReferenceEquals(ctx.Players[foe].Board[1], eOuter) && ReferenceEquals(ctx.Players[foe].Board[anchorSlot], eAnchor) && ReferenceEquals(ctx.Players[foe].Board[3], eInner) && ReferenceEquals(ctx.Players[foe].Board[5], eOther);
        bool deltaOk = V11AtomDeltaOk(a0, a1, 1, 2, 3);
        bool rngSame = rng1 == rng0;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int pS0 = atomCast.IndexOf("原子引擎[FixedDamage]·9238c27730a0c424288d46ed0f4a742c·step0", StringComparison.Ordinal);
        int pS1 = atomCast.IndexOf("原子引擎[FixedDamage]·9238c27730a0c424288d46ed0f4a742c·step1", StringComparison.Ordinal);
        int pSum = atomCast.IndexOf("原子引擎[FixedDamage+FixedDamage]·9238c27730a0c424288d46ed0f4a742c·tactic", StringComparison.Ordinal);
        bool atomEventsOk = pS0 >= 0 && pS1 > pS0 && pSum > pS1 && atomCast.IndexOf("固定 1 点", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("命中 1/1", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("ta110_adjacent_enemy_hmr", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("命中 2/2", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("damageHits=3", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("slot=2", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("slot=1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("slot=3", StringComparison.Ordinal) >= 0;
        string cAfter = AtomCounters();
        bool effectOk = anchorOk && outerOk && innerOk;
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " paidOk=" + paidOk + " targetSlot=" + anchorSlot + " expectedApplied=3 effectOk=" + effectOk + " anchorOk=" + anchorOk + " outerOk=" + outerOk + " innerOk=" + innerOk + " anchorNotDoubleHit=" + (eAnchor.Health == aHp0 - 1) + " farOtherUntouched=" + farOtherUntouched + " foeWarlordUntouched=" + foeWarlordOk + " ownSame=" + ownSame + " dormantRangeMinus2NotApplied=" + dormantRangeMinus2NotApplied + " boardStable=" + boardStable + " boardUnitsAll=" + boardAll0 + "→" + boardAll1 + " boardUnitsFoe=" + boardFoe0 + "→" + boardFoe1 + " boardUnitsMine=" + boardMe0 + "→" + boardMe1 + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomEventsOk=" + atomEventsOk + " deltaOk=" + deltaOk + " countersBefore[" + Gof72UiAtomText(a0) + "] countersAfter[" + Gof72UiAtomText(a1) + "] delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + myA + "] friendlyBystanderASH62[" + infA + "] friendlyBystanderSW5[" + beastA + "] foeWarlord[" + foeWA + "] farASH68[" + farA + "] outerASH68[" + outerA + "] chosenAnchorASH68[" + anchorA + "] innerASH68[" + innerA + "] otherWingASH68[" + otherA + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: Master of the Fleet playCode=" + code + " 期望0 ⇒ 不伪造效果，仅记录实际");
        if (!paidOk) E(fx + "_NOT_HIT_PAYMENT: 期望 9238 真扣2费且手牌−1；实际 energy " + e0 + "→" + eAfter + " hand " + h0 + "→" + hAfter);
        if (!anchorOk) E(fx + "_NOT_HIT_ANCHOR: 期望锚点 HP " + aHp0 + "→" + (aHp0 - 1) + "（仅 row0 的1点，不双打；ta30 镜像不筛仍打 chosen）、Armor/Attack/Ranged/MaxHealth 不变且仍在原槽；实际见 chosenAnchorASH68");
        if (!outerOk) E(fx + "_NOT_HIT_OUTER: 期望外侧邻兵 HP " + oHp0 + "→" + (oHp0 - 1) + "、其余不变；实际见 outerASH68");
        if (!innerOk) E(fx + "_NOT_HIT_INNER: 期望内侧邻兵 HP " + iHp0 + "→" + (iHp0 - 1) + "、其余不变；实际见 innerASH68");
        if (!farOtherUntouched || !foeWarlordOk) E(fx + "_NOT_HIT_NON_TARGETS: 远兵/另一翼/敌方督军应逐字不变；实际见 after state");
        if (!ownSame) E(fx + "_NOT_HIT_FRIENDLY_CHANGED: 己方督军/ASH62/SW5 应逐字不变；实际见 after state");
        if (!dormantRangeMinus2NotApplied) E(fx + "_NOT_HIT_DORMANT_RANGE_MINUS2_FIRED: truth 休眠负值 buff bt1 rangeAttackChange=-2 untilPlayerTurnStart 绝不施放（RangedAttack 不下调、无 ranged TempBuff、无其它属性变化）；实际见 after state");
        if (!boardStable) E(fx + "_NOT_HIT_BOARD_CHANGED: 9238 无 summon；期望棋盘单位数/槽位引用不变；实际 boardUnits " + boardAll0 + "→" + boardAll1);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+2 applied+3(stunned/buffed/declined/drift全0)；实际 delta[" + Gof72UiAtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG_CONSUMED: 9238 固定1/1 0 RNG，期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomEventsOk) E(fx + "_NOT_HIT_ATOM_EVENTS: 期望 step0 固定1 ta30_chosen 命中1/1(slot2) → step1 固定1 ta110_adjacent_enemy_hmr 命中2/2(slot1,slot3) → 汇总 damageHits=3 顺序；实际 atomEventsAfterPlay 见上");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " hiddenEngineOnlyCard=" + (def.InventoryOptions == 10) + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " paidOk=" + paidOk + " targetSlot=" + anchorSlot + " expectedApplied=3"
            + " effectOk=" + effectOk + " anchorOk=" + anchorOk + " outerOk=" + outerOk + " innerOk=" + innerOk + " anchorNotDoubleHit=" + (eAnchor.Health == aHp0 - 1) + " farOtherUntouched=" + farOtherUntouched + " foeWarlordUntouched=" + foeWarlordOk + " ownSame=" + ownSame + " dormantRangeMinus2NotApplied=" + dormantRangeMinus2NotApplied + " boardStable=" + boardStable + " boardUnitsAll=" + boardAll0 + "→" + boardAll1 + " boardUnitsFoe=" + boardFoe0 + "→" + boardFoe1 + " boardUnitsMine=" + boardMe0 + "→" + boardMe1
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomEventsOk=" + atomEventsOk + " deltaOk=" + deltaOk + " deltaAfterPlay[" + Gof72UiAtomDelta(a0, a1) + "]"
            + " myWarlordBefore[" + my0 + "] myWarlordAfter[" + myA + "] friendlyBystanderASH62Before[" + inf0 + "] friendlyBystanderASH62After[" + infA + "] friendlyBystanderSW5Before[" + beast0 + "] friendlyBystanderSW5After[" + beastA + "] foeWarlordBefore[" + foeW0 + "] foeWarlordAfter[" + foeWA + "] farBefore[" + far0 + "] farAfter[" + farA + "] outerBefore[" + outer0 + "] outerAfter[" + outerA + "] chosenAnchorBefore[" + anchor0 + "] chosenAnchorAfter[" + anchorA + "] innerBefore[" + inner0 + "] innerAfter[" + innerA + "] otherWingBefore[" + other0 + "] otherWingAfter[" + otherA + "]"
            + " countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] atomEventsAfterPlay=[" + atomCast + "] NOTE=v11_fixed_damage_9238_hidden_real_CardDef_two_rows_chosen1_then_adjacent1x2_no_double_hit_dormant_negative_range_minus2_never_applied");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话498 · 原子引擎 v12 lane `keyword_unit_positive_stats`（部队关键词路正向属性增益参数化；仅测试夹具）
    //  · 只读：RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest / StructuredAtomKeywordUnitPositiveStatsSnapshotForTest；既有 AtomCounters/Gof72UiAtom* 增量、
    //    V6Snap/V6Board、ctx.RandomNumbersIndex、AtomEngineEvents。
    //  · 真手牌注入真 CardDatabase CardDef → drv.SimulatePlay 自然上场（V12PlayUnit；真扣费/手牌−1）→ 我方结束(V7FinishOwnTurn) → 真对手 AI 回合(V7AdvanceThroughOpponentTurn) → 下个自己回合
    //    用真 Player 攻击入口（SimulateOpenCommand→HasCommand→SimulateCommand(Ranged/Melee)→SimulateResolve(敌方督军槽)）→ 真实 RuleCore.DeclareAttack/FireTriggerAt →
    //    StructuredAbilityPilot.ExecuteStructuredPilotKeyword → TryExecuteStructuredAtomKeyword → 本 lane。不直调 atom/关键词测试口。
    //  · 为让新上场单位解除部署回合疲劳并腾出能量供两神射手，夹具只做 RaiseEnergy 后置 40/40（测试注入）；为吸收对手 AI 攻击各放 1 只真 SW5 Hunting Wolf 诱饵（若被 AI 打死只记 NOTE）。
    //    对手 AI 随机行动若打死/翻开我方见证，按既有夹具口径记 `_NOT_HIT_*` 候选并如实中止，不伪造读数；重跑换局。
    //  三个场景：
    //    ATOM_V12_AM14   AM14 Autocannon Squad（可见 cost3，tr301 Regiment ctx50 ca40 buffSelf ta20 self，永久 Ranged+1）：真手牌 SW5诱饵/AM14/ASH68远射；
    //                    过一轮后 ASH68 真选 Ranged 攻击敌督军 → AM14 Ranged 4→5 永久、攻/甲/血/Temp0不变，其他人不动；exec1 steps1 buffed1，RNG不变；EndTurn后仍5。
    //    ATOM_V12_AM37   AM37 Rogal Dorn Tank（可见 cost9，tr301 ctx40 ca30 buffOthers ta10 friendly hero+minions+self，EOT Ranged+1）：真手牌 SW5诱饵/ASH68×2/AM37；
    //                    过一轮后两 ASH68 依序各真 Ranged 攻击敌督军（同回合两次 Regiment 触发）：己方督军+AM37+两 ASH68 共4目标 Ranged 各 +1→再+1（AM37 9→10→11），
    //                    每目标 1→2 条 ranged TempBuff(value1 Owner=TargetOwner=me UntilMyNextTurn=false Src=B03W2|AM37|E|atomv12:AM37#…)；敌方不 buff；累计 exec2 steps2 buffed8，RNG不变；EndTurn 后全部回基线 Temp0。
    //    ATOM_V12_GSC32 Abominant（可见 cost7，tr670 Ambush ctx40 ca40 buffSelf ta20 self，pa10休眠，永久 Armour+1）：真手牌 SW5诱饵/GSC32面朝下上场；
    //                    同一己方回合仅作测试预备清掉新上场耗尽（vCar.U.Exhausted=false，类比 RaiseEnergy，非自然可达）→ GSC32 真攻击敌方督军（DeclareAttack 先翻面摘 ambush + FireTriggerAt(ambush)）→ Armour 1→2 永久（攻/远/血上限不变、Temp0）→ 续攻照常；exec1 steps1 buffed1，RNG不变；EndTurn后仍 Armour2。
    //                    原版语义：对手回合被攻击而揭示只露脸不触发（SetAmbush(false) 只在卡主是行动方时 OnTrigger；非行动侧不加甲、无原子计数）。S498g 两跑真 Player trace 的 AmbushExit effect=attacked / Armour 仍1 / 计数全0 即该负向行为证据；本场景因此不过 AI 回合，改在己方回合主动攻击取证。
    //  · 日志照 v10/v11：`fx + "_RESULT fixture=... card=... ... countersInitial[...] countersAfterPlay[...] atomEventsAfterPlay=[...] NOTE=..."`、`_AFTER_PLAY`、`_NOT_HIT_*`；`countersText=`。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static string AtomV12Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0]) + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0]) + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]);
        return "ownsKeywordUnitPositiveStats=" + RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c) + " cardTargeted=" + c.Targeted + " snapshots=" + (snaps != null ? snaps.Length : -1)
             + " genericSnapshots=" + RuleCore.StructuredAtomSnapshotForTest(c).Length + " v8=" + RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) + " v11=" + RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) + " snapshot=[" + plan + "]";
    }

    sealed class V12AtkInfo { public bool Opened, HasMelee, HasRanged, KindOk, FallbackRanged; public AttackKind Kind; public int Code = -999, Ev0, HpBefore, HpAfter = -1; public string AtomEvents = ""; }

    /// <summary>真手牌注入真 CardDef → drv.SimulatePlay(idx,0) 上场；用 before/after Board 引用差找新落位（支持同名多张 ASH68）。</summary>
    static IEnumerator V12PlayUnit(BattleDriver drv, string fx, string tag, string unitId, V7Unit sink)
    {
        var ctx = drv.Ctx; int me = drv.MyIndex;
        if (sink != null) { sink.Id = unitId; sink.U = null; sink.Slot = -1; sink.Code = -999; }
        if (ctx == null || ctx.IsOver) { E(fx + " unitPlay[" + tag + "]: battle over/null ctx before " + unitId); yield break; }
        if (ctx.Active != me) { E(fx + " unitPlay[" + tag + "]: active=" + ctx.Active + " != my=" + me + " before " + unitId + " ⇒ 不出牌"); yield break; }
        var def = FindCard(unitId);
        if (def == null) { E(fx + " unitPlay[" + tag + "]: CardDatabase 找不到 " + unitId); yield break; }
        var before = new List<UnitState>();
        for (int s = 0; s < BoardSpec.Size; s++) { var bu = ctx.Players[me].Board[s]; if (bu != null) before.Add(bu); }
        int evU = ctx.Events.Count; string cP0 = AtomCounters();
        var inst = AddToHand(ctx, me, def); int idx = HandIndexOf(ctx, me, inst);
        int e0 = ctx.Players[me].Energy, h0 = ctx.Players[me].Hand.Count;
        L(fx + " unitPlay[" + tag + "] def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " attack=" + def.Attack + " ranged=" + def.RangedAttack + " health=" + def.Health + " targeted=" + def.Targeted);
        L(fx + " unitPlay[" + tag + "]: card=" + unitId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " countersBefore[" + cP0 + "]");
        int code = drv.SimulatePlay(idx, 0);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.2f);
        RuleCore.PumpActionQueues(ctx);
        UnitState u = null; int slot = -1;
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var bu = ctx.Players[me].Board[s];
            if (bu == null || bu.Card == null || bu.Card.Id != unitId || before.Contains(bu)) continue;
            u = bu; slot = s; break;
        }
        if (u == null) { u = FindOnBoard(ctx, me, unitId); slot = SlotOf(ctx, me, u); }
        if (sink != null) { sink.Id = unitId; sink.U = u; sink.Slot = slot; sink.Code = code; }
        L(fx + "_UNIT_PLAYED[" + tag + "] card=" + unitId + " playCode=" + code + " landedSlot=" + slot + " onBoard=" + (u != null) + " alive=" + (u != null && u.IsAlive) + " energy=" + e0 + "→" + ctx.Players[me].Energy + " handCount=" + h0 + "→" + ctx.Players[me].Hand.Count + " countersBefore[" + cP0 + "] countersAfter[" + AtomCounters() + "] self[" + V6Snap(u) + "]");
        L(fx + " atomEventsAfterUnit[" + tag + "]:" + AtomEngineEvents(ctx, evU) + " (expect none at deploy)");
        if (code != RuleCodes.OK || u == null || slot < 0) E(fx + " unitPlay[" + tag + "]: " + unitId + " 未成功落到我方场上 (playCode=" + code + " slot=" + slot + ") ⇒ 后续如实记录");
    }

    /// <summary>真 Player 攻击入口：SimulateOpenCommand(attackerSlot) → HasCommand → SimulateCommand(kind) → SimulateResolve(敌方督军槽) → Pump+1.5s+Pump。preferRanged=true 时必须显式选 Ranged（Regiment301 只在 ranged 攻击触发）。</summary>
    static IEnumerator V12DoAttack(BattleDriver drv, string fx, string tag, int attackerSlot, bool preferRanged, V12AtkInfo info, int targetSlotOverride = -1)   // 会话499：可选目标槽（缺省仍敌方督军槽，旧调用逐字不受影响）；GSC32 召唤病打不了督军只能打单位
    {
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me; int targetSlot = targetSlotOverride >= 0 ? targetSlotOverride : BoardSpec.WarlordSlot;
        if (info == null) info = new V12AtkInfo();
        var atkU = me >= 0 && attackerSlot >= 0 && attackerSlot < BoardSpec.Size ? ctx.Players[me].Board[attackerSlot] : null;
        var tgtU0 = ctx.Players[foe].Board[targetSlot];
        info.HpBefore = targetSlotOverride >= 0 ? (tgtU0 != null ? tgtU0.Health : -1) : (ctx.Players[foe].Warlord != null ? ctx.Players[foe].Warlord.Health : -1);
        int canMelee = atkU != null ? RuleCore.CanAttackNow(ctx, me, attackerSlot, false) : -999;
        int canRanged = atkU != null ? RuleCore.CanAttackNow(ctx, me, attackerSlot, true) : -999;
        info.Opened = atkU != null && drv.SimulateOpenCommand(attackerSlot);
        info.HasMelee = info.Opened && drv.HasCommand(AttackKind.Melee);
        info.HasRanged = info.Opened && drv.HasCommand(AttackKind.Ranged);
        info.KindOk = false; info.FallbackRanged = false;
        if (preferRanged) { if (info.HasRanged) { info.Kind = AttackKind.Ranged; info.KindOk = true; } }
        else { if (info.HasMelee) { info.Kind = AttackKind.Melee; info.KindOk = true; } else if (info.HasRanged) { info.Kind = AttackKind.Ranged; info.KindOk = true; info.FallbackRanged = true; } }
        L(fx + "_ATTACK_SELECTOR[" + tag + "] attackerSlot=" + attackerSlot + " attackerBefore[" + V6Snap(atkU) + "] canAttackNowMelee=" + canMelee + " canAttackNowRanged=" + canRanged + " preferRanged=" + preferRanged + " attackOpened=" + info.Opened + " hasMelee=" + info.HasMelee + " hasRanged=" + info.HasRanged + " pick=" + info.Kind + " kindOk=" + info.KindOk + " fallbackRanged=" + info.FallbackRanged + " turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver);
        if (!info.Opened || !info.KindOk) { E(fx + "_NOT_HIT_ATTACK_SELECTOR_UNAVAILABLE[" + tag + "]: opened=" + info.Opened + " hasMelee=" + info.HasMelee + " hasRanged=" + info.HasRanged + " preferRanged=" + preferRanged + " canMelee=" + canMelee + " canRanged=" + canRanged + " ⇒ 不攻击，如实记录"); yield break; }
        info.Ev0 = ctx.Events.Count;
        L(fx + "_ATTACK_EXECUTE[" + tag + "] attackerSlot=" + attackerSlot + " kind=" + info.Kind + " targetSeat=" + foe + " targetSlot=" + targetSlot + " energy=" + ctx.Players[me].Energy + " countersBefore[" + AtomCounters() + "]");
        drv.SimulateCommand(info.Kind);
        info.Code = drv.SimulateResolve(targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var foeNow = ctx.Players[foe].Board[targetSlot];
        info.HpAfter = foeNow != null ? foeNow.Health : -1;
        info.AtomEvents = AtomEngineEvents(ctx, info.Ev0);
        L(fx + "_ATTACK_DONE[" + tag + "] simCode=" + info.Code + " kind=" + info.Kind + " hpBefore=" + info.HpBefore + " hpAfter=" + info.HpAfter + " targetAlive=" + (foeNow != null && foeNow.IsAlive) + " countersAfter[" + AtomCounters() + "] attackerAfter[" + V6Snap(atkU) + "] atomEvents=[" + info.AtomEvents + "]");
    }

    /// <summary>count ranged TempBuffs matching AM37 v12 shape: non-keyword stat ranged=expectedValue Owner=TargetOwner=owner UntilMyNextTurn=false UntilOpponentNextTurn=false Permanent=false Extrinsic=false TraitRec=null Src starts B03W2|AM37|E|atomv12:AM37#。</summary>
    static int V12CountRangedTemp(UnitState u, int expectedValue, int owner)
    {
        int n = 0;
        if (u == null || u.TempBuffs == null) return 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (!b.IsKeyword && b.Name == "ranged" && b.Value == expectedValue && b.Owner == owner && b.TargetOwner == owner && !b.UntilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && !b.Extrinsic && b.TraitRec == null && b.Src != null && b.Src.StartsWith("B03W2|AM37|E|atomv12:AM37#", StringComparison.Ordinal)) n++;
        }
        return n;
    }

    /// <summary>only attack/armour/ranged stats + temp count signature (ignores health/exhausted) to verify non-targets never changed while attacks deal damage.</summary>
    static string V12StatsNoHp(UnitState u)
    {
        if (u == null) return "null";
        return "atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " maxhp=" + u.MaxHealth + " tmp=" + (u.TempBuffs != null ? u.TempBuffs.Count : -1);
    }

    static string V12SideNoHp(BattleContext ctx, int seat)
    {
        var sb = new StringBuilder();
        for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[seat].Board[s]; if (u != null) sb.Append("[p").Append(seat).Append("s").Append(s).Append(' ').Append(V12StatsNoHp(u)).Append(']'); }
        return sb.ToString();
    }

    static int V12Tmp(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static bool V12KitZero(Gof72UiAtom k) { return k != null && k.Exec == 0 && k.Applied == 0 && k.Stunned == 0 && k.Buffed == 0 && k.Steps == 0 && k.Declined == 0 && k.Drift == 0; }

    static IEnumerator RunAtomV12Am14(BattleDriver drv)
    {
        string fx = "ATOM_V12_AM14"; string cardId = "AM14";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV12Plan(def));
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        var vBait = new V7Unit { Id = "SW5" }; var vCar = new V7Unit { Id = "AM14" }; var vAtk = new V7Unit { Id = "ASH68" };
        yield return V12PlayUnit(drv, fx, "BaitSW5", "SW5", vBait);
        if (vBait.U == null || vBait.Slot < 0) { E(fx + ": bait SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after bait turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        yield return V12PlayUnit(drv, fx, "CarrierAM14", "AM14", vCar);
        if (vCar.U == null || vCar.Slot < 0) { E(fx + ": carrier AM14 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after AM14 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        yield return V12PlayUnit(drv, fx, "RangedAttackerASH68", "ASH68", vAtk);
        if (vAtk.U == null || vAtk.Slot < 0) { E(fx + ": attacker ASH68 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        int rBase = vCar.U.RangedAttack; int atkBase = vCar.U.Attack, armBase = vCar.U.Armor, hpBase = vCar.U.Health, mhBase = vCar.U.MaxHealth;
        L(fx + "_AFTER_DEPLOY carrierAM14[" + V6Snap(vCar.U) + "] attackerASH68[" + V6Snap(vAtk.U) + "] baitSW5[" + V6Snap(vBait.U) + "] counters[" + AtomCounters() + "] (deploy must not trigger Regiment)");
        if (vCar.U.RangedAttack != 4 || vCar.U.Attack != 1 || vCar.U.Armor != 0 || V12Tmp(vCar.U) != 0 || !V12KitZero(Gof72UiAtomNow())) E(fx + "_NOT_HIT_DEPLOY_BASELINE: AM14 期望 1/4/0 Temp0 且部署零计数；实际[" + V6Snap(vCar.U) + "] counters[" + AtomCounters() + "]");
        // 真过一轮：自己末 → 对手真 AI → 回到自己下回合开始（解除部署当回合疲劳）
        V7FinishOwnTurn(drv);
        yield return V7AdvanceThroughOpponentTurn(drv);
        RuleCore.PumpActionQueues(ctx); yield return new WaitForSeconds(0.4f); RuleCore.PumpActionQueues(ctx);
        int carSlot = SlotOf(ctx, me, vCar.U); int atkSlot = SlotOf(ctx, me, vAtk.U);
        bool carReadyOk = !ctx.IsOver && ctx.Active == me && vCar.U.IsAlive && carSlot >= 0 && vAtk.U != null && vAtk.U.IsAlive && atkSlot >= 0;
        L(fx + "_AT_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " carrierSlot=" + carSlot + " carrierExhausted=" + vCar.U.Exhausted + " attackerSlot=" + atkSlot + " attackerAlive=" + (vAtk.U != null && vAtk.U.IsAlive) + " attackerExhausted=" + (vAtk.U != null && vAtk.U.Exhausted) + " carrier[" + V6Snap(vCar.U) + "] attacker[" + V6Snap(vAtk.U) + "] baitAlive=" + (vBait.U != null && vBait.U.IsAlive) + " counters[" + AtomCounters() + "]");
        if (!carReadyOk) { E(fx + "_NOT_HIT_WITNESS_GONE_AFTER_AI: carrierAlive=" + vCar.U.IsAlive + " carSlot=" + carSlot + " attackerAlive=" + (vAtk.U != null && vAtk.U.IsAlive) + " atkSlot=" + atkSlot + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止（重跑换局）"); yield break; }
        int heroR0 = wMy.RangedAttack, heroAtk0 = wMy.Attack, heroArm0 = wMy.Armor, heroHp0 = wMy.Health, heroMh0 = wMy.MaxHealth; int dr0 = vCar.U.RangedAttack, datk0 = vCar.U.Attack, darm0 = vCar.U.Armor, dhp0 = vCar.U.Health, dmh0 = vCar.U.MaxHealth;
        int aR0 = vAtk.U.RangedAttack, aAtk0 = vAtk.U.Attack, aArm0 = vAtk.U.Armor, aHp0 = vAtk.U.Health, aMh0 = vAtk.U.MaxHealth; int baitTmp0 = vBait.U != null ? (vBait.U.TempBuffs != null ? vBait.U.TempBuffs.Count : -1) : -99; int foeHp0 = wFoe.Health; string foeSig0 = V12SideNoHp(ctx, foe); string heroSig0 = V12StatsNoHp(wMy), baitSig0 = V6Snap(vBait.U);
        Gof72UiAtom k0 = Gof72UiAtomNow(); int rng0 = ctx.RandomNumbersIndex; string carBefore = V6Snap(vCar.U);
        L(fx + " baselineBeforeAttack: carrierRanged=" + dr0 + " attackerRanged=" + aR0 + " heroRanged=" + heroR0 + " enemyWarlordHp=" + foeHp0 + " rng=" + rng0 + " counters[" + Gof72UiAtomText(k0) + "]");
        var atkInfo = new V12AtkInfo();
        yield return V12DoAttack(drv, fx, "AM14_REGIMENT_RANGED_TRIGGER", atkSlot, true, atkInfo);
        Gof72UiAtom k1 = Gof72UiAtomNow(); int rng1 = ctx.RandomNumbersIndex;
        bool carrierOk = vCar.U.IsAlive && vCar.U.RangedAttack == dr0 + 1 && vCar.U.RangedAttack == rBase + 1 && vCar.U.Attack == datk0 && vCar.U.Attack == atkBase && vCar.U.Armor == darm0 && vCar.U.Armor == armBase && vCar.U.MaxHealth == dmh0 && vCar.U.MaxHealth == mhBase && V12Tmp(vCar.U) == 0;
        bool heroSame = V12StatsNoHp(wMy) == heroSig0 && V12Tmp(wMy) == 0;
        bool attackerSame = vAtk.U.Attack == aAtk0 && vAtk.U.RangedAttack == aR0 && vAtk.U.Armor == aArm0 && vAtk.U.MaxHealth == aMh0 && V12Tmp(vAtk.U) == 0;
        bool baitUnchanged = String.Equals(V6Snap(vBait.U), baitSig0, StringComparison.Ordinal);
        bool enemySideSame = String.Equals(V12SideNoHp(ctx, foe), foeSig0, StringComparison.Ordinal) && V12Tmp(wFoe) == 0;
        bool attackedOk = atkInfo.Code == RuleCodes.OK && atkInfo.Kind == AttackKind.Ranged && atkInfo.HpAfter == atkInfo.HpBefore - aR0;
        bool deltaOk = Gof72UiAtomDeltaOk(k0, k1, 1, 1, 1); bool rngSame = rng1 == rng0;
        int evAll = atkInfo.Ev0; string atomCast = atkInfo.AtomEvents;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddStats]·AM14·regiment·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ca40 buffSelf", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta20_self_buffSelf", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("permanent(永久无到期)", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("ranged+1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("RangedAttack " + dr0 + "→" + (dr0 + 1), StringComparison.Ordinal) >= 0 && atomCast.IndexOf("自己", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("原子引擎[AddStats]·AM14·regiment：按 truth logic 行序组合结算完成 1 步（buffHits=1）", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("给了 1 个目标", StringComparison.Ordinal) < 0;
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + atkInfo.Code + " attackKind=" + atkInfo.Kind + " carrierSlot=" + carSlot + " attackerSlot=" + atkSlot + " expectedApplied=1 expectedBuffed=1 carrierOk=" + carrierOk + " heroSame=" + heroSame + " attackerSame=" + attackerSame + " baitUnchanged=" + baitUnchanged + " enemySideSame=" + enemySideSame + " attackedOk=" + attackedOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " countersBefore[" + Gof72UiAtomText(k0) + "] countersAfter[" + Gof72UiAtomText(k1) + "] delta[" + Gof72UiAtomDelta(k0, k1) + "]");
        L(fx + "_AFTER_PLAY_STATE carrierAM14[" + V6Snap(vCar.U) + "] hero[" + V6Snap(wMy) + "] attackerASH68[" + V6Snap(vAtk.U) + "] baitSW5[" + V6Snap(vBait.U) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (atkInfo.Code != RuleCodes.OK || atkInfo.Kind != AttackKind.Ranged) E(fx + "_NOT_HIT_ATTACK: 期望 ASH68 显式 Ranged 攻击成功；实际 code=" + atkInfo.Code + " kind=" + atkInfo.Kind + " selector=" + atkInfo.Opened + "/" + atkInfo.HasMelee + "/" + atkInfo.HasRanged);
        if (!carrierOk) E(fx + "_NOT_HIT_AM14_REGIMENT: 期望 AM14 RangedAttack " + rBase + "→" + (rBase + 1) + " 永久（其余攻/甲/血上限不变、Temp0）；实际[" + V6Snap(vCar.U) + "]");
        if (!heroSame || !attackerSame || !baitUnchanged) E(fx + "_NOT_HIT_BYSTANDER_CHANGED: 己方督军/攻击者/诱饵不应被 AM14 ca40 buffSelf 改动（攻击者仅正常攻击结算）");
        if (!enemySideSame || !attackedOk) E(fx + "_NOT_HIT_ATTACK_TARGET: 期望仅敌方督军受 ASH68 正常 ranged 攻击掉血 " + aR0 + "，敌方不被 buff；实际 hp " + atkInfo.HpBefore + "→" + atkInfo.HpAfter);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+1 其余0；实际 delta[" + Gof72UiAtomDelta(k0, k1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v12 0 RNG；实际 rng " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望 step0 ca40 buffSelf ta20_self_buffSelf permanent ranged+1 RangedAttack " + dr0 + "→" + (dr0 + 1) + " 生效1/1 + summary buffHits=1；实际见 atomEventsAfterPlay");
        // 永久：自己回合结束仍 Ranged+1、Temp0、计数不变
        bool endedOk = false; string afterEndSnap = ""; string cEnd = cAfter;
        if (ctx.Active == me && !ctx.IsOver)
        {
            V7FinishOwnTurn(drv);
            Gof72UiAtom kEnd = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(kEnd);
            afterEndSnap = V6Snap(vCar.U);
            endedOk = vCar.U.IsAlive && vCar.U.RangedAttack == rBase + 1 && V12Tmp(vCar.U) == 0 && Gof72UiAtomZeroDelta(k1, kEnd);
            L(fx + "_AFTER_ENDTURN carrier[" + afterEndSnap + "] active=" + ctx.Active + " turn=" + ctx.Turn + " permanentKept=" + endedOk + " counters[" + cEnd + "]");
            if (!endedOk) E(fx + "_NOT_HIT_PERMANENT_NOT_KEPT: EndTurn 后 AM14 应仍 RangedAttack " + (rBase + 1) + " / Temp0 / 计数不增；实际[" + afterEndSnap + "] " + cEnd);
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " carrierSlot=" + carSlot + " attackerSlot=" + atkSlot + " attackKind=" + atkInfo.Kind + " attackCode=" + atkInfo.Code + " attackerBeforeRanged=" + rBase + " carrierBeforeRanged=" + rBase + " carrierAfterRanged=" + vCar.U.RangedAttack + " expectedApplied=1 expectedBuffed=1"
            + " carrierOk=" + carrierOk + " heroSame=" + heroSame + " attackerSame=" + attackerSame + " baitUnchanged=" + baitUnchanged + " enemySideSame=" + enemySideSame + " attackedOk=" + attackedOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " deltaAfterPlay[" + Gof72UiAtomDelta(k0, k1) + "] permanentKeptAfterEndTurn=" + endedOk
            + " carrierBefore[" + carBefore + "] carrierAfter[" + V6Snap(vCar.U) + "] enemyWarlordHpBeforeAttack=" + atkInfo.HpBefore + " enemyWarlordHpAfter=" + atkInfo.HpAfter + " atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] NOTE=v12_AM14_real_ranged_attack_triggers_Regiment301_ca40_self_ranged_plus1_permanent");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    static IEnumerator RunAtomV12Am37(BattleDriver drv)
    {
        string fx = "ATOM_V12_AM37"; string cardId = "AM37";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV12Plan(def));
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        var vA1 = new V7Unit { Id = "ASH68" }; var vA2 = new V7Unit { Id = "ASH68" }; var vCar = new V7Unit { Id = "AM37" };
        yield return V12PlayUnit(drv, fx, "RangedAttacker1ASH68", "ASH68", vA1);
        if (vA1.U == null || vA1.Slot < 0) { E(fx + ": attacker1 ASH68 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68#1 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        yield return V12PlayUnit(drv, fx, "RangedAttacker2ASH68", "ASH68", vA2);
        if (vA2.U == null || vA2.Slot < 0 || ReferenceEquals(vA2.U, vA1.U)) { E(fx + ": attacker2 ASH68 没上场或误认同一对象 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH68#2 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        yield return V12PlayUnit(drv, fx, "CarrierAM37", "AM37", vCar);
        if (vCar.U == null || vCar.Slot < 0) { E(fx + ": carrier AM37 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after AM37 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        int rBase = vCar.U.RangedAttack; int cAtkBase = vCar.U.Attack, cArmBase = vCar.U.Armor, cHpBase = vCar.U.Health, cMhBase = vCar.U.MaxHealth;
        L(fx + "_AFTER_DEPLOY carrierAM37[" + V6Snap(vCar.U) + "] attacker1ASH68[" + V6Snap(vA1.U) + "] attacker2ASH68[" + V6Snap(vA2.U) + "] counters[" + AtomCounters() + "] (deploy must not trigger Regiment)");
        if (vCar.U.RangedAttack != 9 || vCar.U.Attack != 6 || vCar.U.Armor != 1 || V12Tmp(vCar.U) != 0 || !V12KitZero(Gof72UiAtomNow())) E(fx + "_NOT_HIT_DEPLOY_BASELINE: AM37 期望 baseline 6/9/1 Temp0 且部署零计数；实际[" + V6Snap(vCar.U) + "] counters[" + AtomCounters() + "]");
        V7FinishOwnTurn(drv);
        yield return V7AdvanceThroughOpponentTurn(drv);
        RuleCore.PumpActionQueues(ctx); yield return new WaitForSeconds(0.4f); RuleCore.PumpActionQueues(ctx);
        int slotCar = SlotOf(ctx, me, vCar.U); int slotA1 = SlotOf(ctx, me, vA1.U); int slotA2 = SlotOf(ctx, me, vA2.U);
        bool witnessesOk = !ctx.IsOver && ctx.Active == me && vCar.U.IsAlive && slotCar >= 0 && vA1.U != null && vA1.U.IsAlive && slotA1 >= 0 && vA2.U != null && vA2.U.IsAlive && slotA2 >= 0 && slotCar != slotA1 && slotCar != slotA2 && slotA1 != slotA2;
        L(fx + "_AT_NEXT_OWN_TURN turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " carrierSlot=" + slotCar + " a1Slot=" + slotA1 + " a2Slot=" + slotA2 + " carrierExhausted=" + vCar.U.Exhausted + " a1Exhausted=" + (vA1.U != null && vA1.U.Exhausted) + " a2Exhausted=" + (vA2.U != null && vA2.U.Exhausted) + " carrier[" + V6Snap(vCar.U) + "] a1[" + V6Snap(vA1.U) + "] a2[" + V6Snap(vA2.U) + "] counters[" + AtomCounters() + "]");
        if (!witnessesOk) { E(fx + "_NOT_HIT_WITNESS_GONE_AFTER_AI: AM37/两 ASH68 中至少一个不在场或已死（若被 AI 击杀请重跑换局）；实际 carrierAlive=" + (vCar.U != null && vCar.U.IsAlive) + " a1Alive=" + (vA1.U != null && vA1.U.IsAlive) + " a2Alive=" + (vA2.U != null && vA2.U.IsAlive) + " active=" + ctx.Active + " over=" + ctx.IsOver); yield break; }
        int heroR = wMy.RangedAttack, carR = vCar.U.RangedAttack, a1R = vA1.U.RangedAttack, a2R = vA2.U.RangedAttack;
        int heroAtk = wMy.Attack, heroArm = wMy.Armor, heroMh = wMy.MaxHealth, a1Atk = vA1.U.Attack, a1Arm = vA1.U.Armor, a1Mh = vA1.U.MaxHealth, a2Atk = vA2.U.Attack, a2Arm = vA2.U.Armor, a2Mh = vA2.U.MaxHealth;
        int heroT0 = V12Tmp(wMy), carT0 = V12Tmp(vCar.U), a1T0 = V12Tmp(vA1.U), a2T0 = V12Tmp(vA2.U);
        string foeSig0 = V12SideNoHp(ctx, foe); Gof72UiAtom k0 = Gof72UiAtomNow(); int rng0 = ctx.RandomNumbersIndex;
        string carBefore = V6Snap(vCar.U);
        L(fx + " baselineBeforeFirstAttack: expectedBuffedTargets=4 (ownWarlord+AM37+ASH68x2) heroRanged=" + heroR + " am37Ranged=" + carR + " a1Ranged=" + a1R + " a2Ranged=" + a2R + " enemyWarlordHp=" + wFoe.Health + " rng=" + rng0 + " counters[" + Gof72UiAtomText(k0) + "]");
        var atk1 = new V12AtkInfo();
        yield return V12DoAttack(drv, fx, "AM37_FIRST_RANGED_TRIGGER", slotA1, true, atk1);
        Gof72UiAtom k1 = Gof72UiAtomNow();
        bool firstStats = wMy.RangedAttack == heroR + 1 && vCar.U.RangedAttack == carR + 1 && vA1.U.RangedAttack == a1R + 1 && vA2.U.RangedAttack == a2R + 1
            && wMy.Attack == heroAtk && wMy.Armor == heroArm && wMy.MaxHealth == heroMh && vCar.U.Attack == cAtkBase && vCar.U.Armor == cArmBase && vCar.U.MaxHealth == cMhBase
            && vA1.U.Attack == a1Atk && vA1.U.Armor == a1Arm && vA1.U.MaxHealth == a1Mh && vA2.U.Attack == a2Atk && vA2.U.Armor == a2Arm && vA2.U.MaxHealth == a2Mh;
        bool firstTemps = V12Tmp(wMy) == heroT0 + 1 && V12Tmp(vCar.U) == carT0 + 1 && V12Tmp(vA1.U) == a1T0 + 1 && V12Tmp(vA2.U) == a2T0 + 1
            && V12CountRangedTemp(wMy, 1, me) == 1 && V12CountRangedTemp(vCar.U, 1, me) == 1 && V12CountRangedTemp(vA1.U, 1, me) == 1 && V12CountRangedTemp(vA2.U, 1, me) == 1
            && V12Tmp(wMy) == 1 && V12Tmp(vCar.U) == 1 && V12Tmp(vA1.U) == 1 && V12Tmp(vA2.U) == 1;
        bool firstEnemySame = String.Equals(V12SideNoHp(ctx, foe), foeSig0, StringComparison.Ordinal) && V12Tmp(wFoe) == 0;
        bool firstOk = atk1.Code == RuleCodes.OK && atk1.Kind == AttackKind.Ranged && firstStats && firstTemps && firstEnemySame;
        bool firstDelta = Gof72UiAtomDeltaOk(k0, k1, 1, 1, 4);
        bool firstAtomOk = atk1.AtomEvents.IndexOf("原子引擎[AddStats]·AM37·regiment·step0", StringComparison.Ordinal) >= 0 && atk1.AtomEvents.IndexOf("ca30 buffOthers", StringComparison.Ordinal) >= 0 && atk1.AtomEvents.IndexOf("ta10_friendly_minions_hero_self", StringComparison.Ordinal) >= 0
            && atk1.AtomEvents.IndexOf("untilEndOfTurn(本回合结束撤)", StringComparison.Ordinal) >= 0 && atk1.AtomEvents.IndexOf("ranged+1", StringComparison.Ordinal) >= 0 && atk1.AtomEvents.IndexOf("生效 4/4 个目标", StringComparison.Ordinal) >= 0 && atk1.AtomEvents.IndexOf("TempBuffs 0→1", StringComparison.Ordinal) >= 0
            && atk1.AtomEvents.IndexOf("原子引擎[AddStats]·AM37·regiment：按 truth logic 行序组合结算完成 1 步（buffHits=4）", StringComparison.Ordinal) >= 0 && atk1.AtomEvents.IndexOf("给了 1 个目标", StringComparison.Ordinal) < 0;
        L(fx + "_AFTER_FIRST_ATTACK attackCode=" + atk1.Code + " kind=" + atk1.Kind + " firstOk=" + firstOk + " firstStats=" + firstStats + " firstTemps=" + firstTemps + " firstEnemySame=" + firstEnemySame + " firstDeltaOk=" + firstDelta + " firstAtomOk=" + firstAtomOk + " heroRanged=" + heroR + "→" + wMy.RangedAttack + " am37Ranged=" + carR + "→" + vCar.U.RangedAttack + " a1Ranged=" + a1R + "→" + vA1.U.RangedAttack + " a2Ranged=" + a2R + "→" + vA2.U.RangedAttack
            + " tempCounts=" + V12Tmp(wMy) + "/" + V12Tmp(vCar.U) + "/" + V12Tmp(vA1.U) + "/" + V12Tmp(vA2.U) + " countersAfter[" + Gof72UiAtomText(k1) + "] delta1[" + Gof72UiAtomDelta(k0, k1) + "] am37AfterFirst[" + V6Snap(vCar.U) + "]");
        if (!firstOk || !firstDelta) { E(fx + "_NOT_HIT_FIRST_TRIGGER: 期望第一次 ranged 攻击后4目标 Ranged +1、各1条 ranged TempBuff(value1 EOT Src=atomv12:AM37#…)、敌方不变、delta exec+1 steps+1 buffed+4；实际见 _AFTER_FIRST_ATTACK"); L(fx + " atomEventsFirst:" + atk1.AtomEvents); }
        if (!firstAtomOk) E(fx + "_NOT_HIT_FIRST_ATOM_TEXT: 期望 step0 ca30 buffOthers ta10_friendly_minions_hero_self EOT ranged+1 生效4/4 TempBuffs 0→1 buffHits=4；实际 atomEventsFirst 见上");
        // 第二次同回合真 ranged 攻击（另一名 ASH68）：Regiment 再触发一次 → 4目标各 +1 累计+2，每目标2条 ranged TempBuff
        var atk2 = new V12AtkInfo();
        yield return V12DoAttack(drv, fx, "AM37_SECOND_RANGED_TRIGGER", slotA2, true, atk2);
        Gof72UiAtom k2 = Gof72UiAtomNow(); int rngEnd = ctx.RandomNumbersIndex;
        bool secondStats = wMy.RangedAttack == heroR + 2 && vCar.U.RangedAttack == carR + 2 && vA1.U.RangedAttack == a1R + 2 && vA2.U.RangedAttack == a2R + 2
            && wMy.Attack == heroAtk && wMy.Armor == heroArm && wMy.MaxHealth == heroMh && vCar.U.Attack == cAtkBase && vCar.U.Armor == cArmBase && vCar.U.MaxHealth == cMhBase
            && vA1.U.Attack == a1Atk && vA1.U.Armor == a1Arm && vA1.U.MaxHealth == a1Mh && vA2.U.Attack == a2Atk && vA2.U.Armor == a2Arm && vA2.U.MaxHealth == a2Mh;
        bool secondTemps = V12Tmp(wMy) == heroT0 + 2 && V12Tmp(vCar.U) == carT0 + 2 && V12Tmp(vA1.U) == a1T0 + 2 && V12Tmp(vA2.U) == a2T0 + 2
            && V12CountRangedTemp(wMy, 1, me) == 2 && V12CountRangedTemp(vCar.U, 1, me) == 2 && V12CountRangedTemp(vA1.U, 1, me) == 2 && V12CountRangedTemp(vA2.U, 1, me) == 2
            && V12Tmp(wMy) == 2 && V12Tmp(vCar.U) == 2 && V12Tmp(vA1.U) == 2 && V12Tmp(vA2.U) == 2;
        bool secondEnemySame = String.Equals(V12SideNoHp(ctx, foe), foeSig0, StringComparison.Ordinal) && V12Tmp(wFoe) == 0;
        bool secondOk = atk2.Code == RuleCodes.OK && atk2.Kind == AttackKind.Ranged && secondStats && secondTemps && secondEnemySame;
        bool secondDelta = Gof72UiAtomDeltaOk(k1, k2, 1, 1, 4); bool totalDelta = Gof72UiAtomDeltaOk(k0, k2, 2, 2, 8);
        bool secondAtomOk = atk2.AtomEvents.IndexOf("原子引擎[AddStats]·AM37·regiment·step0", StringComparison.Ordinal) >= 0 && atk2.AtomEvents.IndexOf("生效 4/4 个目标", StringComparison.Ordinal) >= 0 && atk2.AtomEvents.IndexOf("TempBuffs 1→2", StringComparison.Ordinal) >= 0
            && atk2.AtomEvents.IndexOf("RangedAttack " + (carR + 1) + "→" + (carR + 2), StringComparison.Ordinal) >= 0 && atk2.AtomEvents.IndexOf("原子引擎[AddStats]·AM37·regiment：按 truth logic 行序组合结算完成 1 步（buffHits=4）", StringComparison.Ordinal) >= 0;
        bool rngSame = rngEnd == rng0;
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + atk2.Code + " attackKind=" + atk2.Kind + " expectedApplied=2 expectedBuffed=8 firstOk=" + firstOk + " secondOk=" + secondOk + " firstDeltaOk=" + firstDelta + " secondDeltaOk=" + secondDelta + " totalDeltaOk=" + totalDelta + " rngBefore=" + rng0 + " rngAfter=" + rngEnd + " rngSame=" + rngSame + " firstAtomOk=" + firstAtomOk + " secondAtomOk=" + secondAtomOk
            + " heroRanged=" + heroR + "→" + (heroR + 1) + "→" + wMy.RangedAttack + " am37Ranged=" + carR + "→" + (carR + 1) + "→" + vCar.U.RangedAttack + " a1Ranged=" + a1R + "→" + (a1R + 1) + "→" + vA1.U.RangedAttack + " a2Ranged=" + a2R + "→" + (a2R + 1) + "→" + vA2.U.RangedAttack
            + " tempCountsAfter=" + V12Tmp(wMy) + "/" + V12Tmp(vCar.U) + "/" + V12Tmp(vA1.U) + "/" + V12Tmp(vA2.U) + " countersBefore[" + Gof72UiAtomText(k0) + "] countersAfterFirst[" + Gof72UiAtomText(k1) + "] countersAfter[" + Gof72UiAtomText(k2) + "] deltaFirst[" + Gof72UiAtomDelta(k0, k1) + "] deltaSecond[" + Gof72UiAtomDelta(k1, k2) + "] delta[" + Gof72UiAtomDelta(k0, k2) + "]");
        L(fx + "_AFTER_PLAY_STATE carrierAM37[" + V6Snap(vCar.U) + "] hero[" + V6Snap(wMy) + "] attacker1[" + V6Snap(vA1.U) + "] attacker2[" + V6Snap(vA2.U) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterFirstAttack:" + atk1.AtomEvents);
        L(fx + " atomEventsAfterPlay:" + atk2.AtomEvents);
        if (!secondOk || !secondDelta || !totalDelta) E(fx + "_NOT_HIT_SECOND_TRIGGER: 期望第二次 ranged 攻击后4目标 Ranged 累计+2、各2条 ranged TempBuff、敌方不变、delta exec+1 steps+1 buffed+4 累计2/2/8；实际见 _AFTER_PLAY");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v12 0 RNG；实际 rng " + rng0 + "→" + rngEnd);
        if (!secondAtomOk) E(fx + "_NOT_HIT_SECOND_ATOM_TEXT: 期望 step0 生效4/4 TempBuffs 1→2 RangedAttack " + (carR + 1) + "→" + (carR + 2) + " buffHits=4；实际见 atomEventsAfterPlay");
        // EOT：自己回合结束+Pump → 全部撤、Ranged 精确回基线、TempBuffs回基线、计数不变
        bool eotOk = false; string cEnd = cAfter; string carEnd = "";
        if (ctx.Active == me && !ctx.IsOver)
        {
            V7FinishOwnTurn(drv);
            Gof72UiAtom kEnd = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(kEnd); carEnd = V6Snap(vCar.U);
            bool rev = wMy.RangedAttack == heroR && V12Tmp(wMy) == heroT0 && vCar.U.RangedAttack == carR && V12Tmp(vCar.U) == carT0 && vA1.U.RangedAttack == a1R && V12Tmp(vA1.U) == a1T0 && vA2.U.RangedAttack == a2R && V12Tmp(vA2.U) == a2T0
                && wMy.Attack == heroAtk && wMy.Armor == heroArm && wMy.MaxHealth == heroMh && vCar.U.Attack == cAtkBase && vCar.U.Armor == cArmBase && vCar.U.MaxHealth == cMhBase && wMy.IsAlive && vCar.U.IsAlive && vA1.U.IsAlive && vA2.U.IsAlive;
            bool enemySameEnd = String.Equals(V12SideNoHp(ctx, foe), foeSig0, StringComparison.Ordinal);
            eotOk = rev && enemySameEnd && Gof72UiAtomZeroDelta(k2, kEnd);
            L(fx + "_AFTER_ENDTURN active=" + ctx.Active + " turn=" + ctx.Turn + " eotOk=" + eotOk + " revertedToBaseline=" + rev + " enemyUnchanged=" + enemySameEnd + " countersFrozen=" + Gof72UiAtomZeroDelta(k2, kEnd) + " counters[" + cEnd + "] carrier[" + carEnd + "] hero[" + V6Snap(wMy) + "] a1[" + V6Snap(vA1.U) + "] a2[" + V6Snap(vA2.U) + "]");
            if (!eotOk) E(fx + "_NOT_HIT_EOT_ROLLBACK: EndTurn 后期望 4目标 Ranged 回基线、TempBuffs回基线、计数不增；实际见 _AFTER_ENDTURN");
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " carrierSlot=" + slotCar + " attacker1Slot=" + slotA1 + " attacker2Slot=" + slotA2 + " expectedApplied=2 expectedBuffed=8 firstAttackKind=" + atk1.Kind + " secondAttackKind=" + atk2.Kind + " firstCode=" + atk1.Code + " secondCode=" + atk2.Code
            + " carrierRangedBefore=" + carR + " carrierRangedAfterFirst=" + (carR + 1) + " carrierRangedAfterSecond=" + vCar.U.RangedAttack + " heroRangedBefore=" + heroR + " heroRangedAfter=" + wMy.RangedAttack + " a1RangedBefore=" + a1R + " a1RangedAfter=" + vA1.U.RangedAttack + " a2RangedBefore=" + a2R + " a2RangedAfter=" + vA2.U.RangedAttack
            + " tempBuffCountsAfterFirst=" + (heroT0 + 1) + "/" + (carT0 + 1) + "/" + (a1T0 + 1) + "/" + (a2T0 + 1) + " tempBuffCountsAfterSecond=" + V12Tmp(wMy) + "/" + V12Tmp(vCar.U) + "/" + V12Tmp(vA1.U) + "/" + V12Tmp(vA2.U) + " rangedTempShape=stat:ranged=1 Owner=TargetOwner=mySeat UntilMyNextTurn=false Permanent=false Src=B03W2|AM37|E|atomv12:AM37#…"
            + " firstOk=" + firstOk + " secondOk=" + secondOk + " firstDeltaOk=" + firstDelta + " secondDeltaOk=" + secondDelta + " totalDeltaOk=" + totalDelta + " rngBefore=" + rng0 + " rngAfter=" + rngEnd + " rngSame=" + rngSame + " firstAtomOk=" + firstAtomOk + " secondAtomOk=" + secondAtomOk + " eotOk=" + eotOk
            + " deltaAfterFirst[" + Gof72UiAtomDelta(k0, k1) + "] deltaAfterSecond[" + Gof72UiAtomDelta(k1, k2) + "] deltaAfterPlay[" + Gof72UiAtomDelta(k0, k2) + "] carrierBefore[" + carBefore + "] carrierAfterSecond[" + V6Snap(vCar.U) + "] carrierAfterEndTurn[" + carEnd + "] atomEventsAfterFirstAttack=[" + atk1.AtomEvents + "] atomEventsAfterPlay=[" + atk2.AtomEvents + "] countersInitial[" + cInit + "] countersAfterFirst[" + Gof72UiAtomText(k1) + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] NOTE=v12_AM37_two_real_ranged_attacks_each_trigger_Regiment301_ca30_buffOthers_EOTranged_plus1_stacks_to_plus2_then_reverts");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    static IEnumerator RunAtomV12Gsc32(BattleDriver drv)
    {
        string fx = "ATOM_V12_GSC32"; string cardId = "GSC32";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + AtomV12Plan(def));
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cInit = AtomCounters();
        L(fx + " countersBeforeAnyCast[" + cInit + "] (expect all 0)");
        var vBait = new V7Unit { Id = "SW5" }; var vCar = new V7Unit { Id = "GSC32" };
        yield return V12PlayUnit(drv, fx, "BaitSW5", "SW5", vBait);
        if (vBait.U == null || vBait.Slot < 0) { E(fx + ": bait SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after bait turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        yield return V12PlayUnit(drv, fx, "CarrierGSC32FaceDown", "GSC32", vCar);
        if (vCar.U == null || vCar.Slot < 0) { E(fx + ": carrier GSC32 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after GSC32 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        int armBase = vCar.U.Armor, atkBase = vCar.U.Attack, rBase = vCar.U.RangedAttack, hpBase = vCar.U.Health, mhBase = vCar.U.MaxHealth, tmpBase = V12Tmp(vCar.U);
        bool deployOk = armBase == 1 && atkBase == 8 && rBase == 0 && hpBase == 8 && mhBase == 8 && tmpBase == 0 && vCar.U.FaceDown && vCar.U.Has("ambush") && V12KitZero(Gof72UiAtomNow());
        L(fx + "_AFTER_DEPLOY carrier[" + V6Snap(vCar.U) + "] baitSW5[" + V6Snap(vBait.U) + "] faceDown=" + vCar.U.FaceDown + " hasAmbush=" + vCar.U.Has("ambush") + " deployOk=" + deployOk + " counters[" + AtomCounters() + "] (deploy must only put face-down Ambush unit; no trigger yet)");
        if (!deployOk) E(fx + "_NOT_HIT_DEPLOY_BASELINE: 期望 GSC32 面朝下 8/0/1/8/8 Temp0 有 ambush 且部署零计数；实际[" + V6Snap(vCar.U) + "] counters[" + AtomCounters() + "]");
        // 原版语义（先记一句）：对手回合被攻击而揭示只「露脸」不触发 —— 原版 CardScript__SetAmbush(false) 只在卡主自己一方是行动方（card.isPlayer == BattleManager.IsPlayerTurn()）才 OnTrigger(0x29e = Ambush 670)；
        //   对手 AI 回合里我方面朝下的伏击单位被攻击、真掉血时由 ResolveDamageDealt(self) 翻开并摘 ambush，但不进伏击 ability ⇒ 不加 Armour、原子计数不增。
        //   S498g 两跑真 Player trace 已是该负向行为的实测证据（AmbushExit effect=attacked、Armour 仍 1、计数全 0，rc=0 复跑）；本场景要取的是「卡主自己回合主动攻击而揭示」的正向读数。
        // 所以这里【不再过对手回合】：过一轮则真 AI 把面朝下的 GSC32 当合法目标攻击，按原版只露脸不触发 ⇒ 旧版在 _AT_NEXT_OWN_TURN 处以 _NOT_HIT_AMBUSH_ALREADY_CONSUMED_BY_AI 中止（环境未命中，不是产品缺陷）。
        // 测试预备（仅夹具，非自然可达，类比 RaiseEnergy）：新上场单位同时置 Exhausted(耗尽) 与 CannotAttackThisTurn(新部署禁攻位，CanAttackNow 末闸 ErrNoAttack=7)；这里只把 GSC32 的两个位清掉，让它仍在【当前己方回合】即可出手（首跑只清 Exhausted 实测 canAttackNowMelee=7）。被测动作仍是真 Player 攻击入口 DeclareAttack（V12DoAttack → SimulateOpenCommand/SimulateCommand/SimulateResolve），不直接调引擎、也不直接调 atom。
        vCar.U.Exhausted = false;
        vCar.U.CannotAttackThisTurn = false;
        RuleCore.PumpActionQueues(ctx);
        int carSlot = SlotOf(ctx, me, vCar.U);
        L(fx + "_AT_OWN_TURN_PRE_ATTACK turn=" + ctx.Turn + " active=" + ctx.Active + " my=" + me + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " carrierSlot=" + carSlot + " carrierExhausted=" + vCar.U.Exhausted + " carrier[" + V6Snap(vCar.U) + "] baitAlive=" + (vBait.U != null && vBait.U.IsAlive) + " counters[" + AtomCounters() + "] testPrep=clearedExhaustedOnly(类比RaiseEnergy,非自然可达;不过AI回合;opponent-turn attacked reveal only reveals and never triggers Ambush)");
        if (ctx.IsOver || ctx.Active != me || !vCar.U.IsAlive || carSlot < 0) { E(fx + "_NOT_HIT_WITNESS_GONE_BEFORE_ATTACK: GSC32 测试预备后不在场/已死或非我方回合（active=" + ctx.Active + " over=" + ctx.IsOver + " alive=" + vCar.U.IsAlive + " slot=" + carSlot + "）；如实中止"); yield break; }
        if (!vCar.U.FaceDown || !vCar.U.Has("ambush")) { E(fx + "_NOT_HIT_NOT_FACEDOWN_BEFORE_ATTACK: 期望测试预备后仍面朝下持有 ambush；实际 faceDown=" + vCar.U.FaceDown + " hasAmbush=" + vCar.U.Has("ambush") + " hp=" + vCar.U.Health + " ⇒ 无 ambush 可触发，如实中止"); yield break; }
        // 召唤病的另一面（第二跑实测）：清掉 Exhausted/CannotAttackThisTurn 后 CanAttackNow=0，但新部署仍 SummonSickness ⇒ 打敌方督军被 ErrCantAttackFlank(27) 拒。原版伏击者当回合可打敌方单位、只是不能打督军；故注入一只真 CardDef 的敌方 AM37 作为攻击目标（真 DeclareAttack 点选该槽，不是直接调引擎/原子）。
        var gscTargetDef = FindCard("AM37");
        UnitState gscTarget = null; int gscTargetSlot = -1;
        if (gscTargetDef != null)
        {
            for (int ts = 0; ts < BoardSpec.Size && gscTarget == null; ts++)
            {
                if (ts == BoardSpec.WarlordSlot) continue;
                var cand = V11InjectEnemyUnit(ctx, foe, ts, gscTargetDef);
                if (cand != null) { gscTarget = cand; gscTargetSlot = ts; }
            }
        }
        if (gscTarget == null) { E(fx + "_NOT_HIT_NO_TARGET_UNIT: 无法为 GSC32 注入敌方 AM37 目标单位 ⇒ 如实中止"); yield break; }
        L(fx + "_INJECTED_TARGET_UNIT slot=" + gscTargetSlot + " [" + V6Snap(gscTarget) + "] (真 CardDef 敌方 AM37，供召唤病下合法攻击)");
        int arm0 = vCar.U.Armor, atk0 = vCar.U.Attack, r0 = vCar.U.RangedAttack, hp0 = vCar.U.Health, mh0 = vCar.U.MaxHealth, tmp0 = V12Tmp(vCar.U); string carBefore = V6Snap(vCar.U); int heroHp0 = wMy.Health;
        Gof72UiAtom k0 = Gof72UiAtomNow(); int rng0 = ctx.RandomNumbersIndex;
        var atk = new V12AtkInfo();
        yield return V12DoAttack(drv, fx, "GSC32_AMBUSH_REVEAL_ATTACK", carSlot, false, atk, gscTargetSlot);
        Gof72UiAtom k1 = Gof72UiAtomNow(); int rng1 = ctx.RandomNumbersIndex;
        bool revealed = !vCar.U.FaceDown && !vCar.U.Has("ambush");
        bool armourOk = vCar.U.IsAlive && arm0 == 1 && vCar.U.Armor == armBase + 1 && vCar.U.Armor == 2 && vCar.U.Attack == atkBase && vCar.U.Attack == atk0 && vCar.U.RangedAttack == rBase && vCar.U.RangedAttack == r0 && vCar.U.MaxHealth == mhBase && vCar.U.MaxHealth == mh0 && V12Tmp(vCar.U) == tmp0 && tmp0 == 0;
        bool deltaOk = Gof72UiAtomDeltaOk(k0, k1, 1, 1, 1); bool rngSame = rng1 == rng0;
        string atomCast = atk.AtomEvents;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddStats]·GSC32·ambush·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ca40 buffSelf", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta20_self_buffSelf", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("permanent(永久无到期)", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("armour+1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("Abominant", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("自己", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("Armour 1→2", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("Armour 1→2 Health 8/8→8/8 ✓", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("原子引擎[AddStats]·GSC32·ambush：按 truth logic 行序组合结算完成 1 步（buffHits=1）", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("给了 1 个目标", StringComparison.Ordinal) < 0;
        bool attackedOk = atk.Code == RuleCodes.OK && atk.Kind == AttackKind.Melee && atk.HpAfter < atk.HpBefore;
        string cAfter = AtomCounters();
        L(fx + "_AFTER_PLAY playCode=" + atk.Code + " attackKind=" + atk.Kind + " carrierSlot=" + carSlot + " expectedApplied=1 expectedBuffed=1 revealed=" + revealed + " armourOk=" + armourOk + " armour=" + arm0 + "→" + vCar.U.Armor + " attackedOk=" + attackedOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " countersBefore[" + Gof72UiAtomText(k0) + "] countersAfter[" + Gof72UiAtomText(k1) + "] delta[" + Gof72UiAtomDelta(k0, k1) + "]");
        L(fx + "_AFTER_PLAY_STATE carrierGSC32[" + V6Snap(vCar.U) + "] hero[" + V6Snap(wMy) + "] baitSW5[" + V6Snap(vBait.U) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V6Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (atk.Code != RuleCodes.OK || atk.Kind != AttackKind.Melee) E(fx + "_NOT_HIT_ATTACK: 期望 GSC32 在自己回合以 Melee（或可用攻击）真出手并揭示；实际 code=" + atk.Code + " kind=" + atk.Kind + " selector=" + atk.Opened + "/" + atk.HasMelee + "/" + atk.HasRanged);
        if (!revealed || !armourOk) E(fx + "_NOT_HIT_GSC32_AMBUSH: 期望揭示后 Armour 1→2 永久、攻8/远0/血上限8不变、Temp0；实际 before[" + carBefore + "] after[" + V6Snap(vCar.U) + "]");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+1 其余0；实际 delta[" + Gof72UiAtomDelta(k0, k1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v12 0 RNG；实际 rng " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望 step0 ca40 buffSelf ta20_self_buffSelf permanent armour+1 Abominant 自己 Armour 1→2 ✓ 生效1/1 + summary buffHits=1；实际见 atomEventsAfterPlay");
        bool endedOk = false; string cEnd = cAfter; string carEnd = "";
        if (ctx.Active == me && !ctx.IsOver)
        {
            V7FinishOwnTurn(drv);
            Gof72UiAtom kEnd = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(kEnd); carEnd = V6Snap(vCar.U);
            endedOk = vCar.U.IsAlive && vCar.U.Armor == armBase + 1 && vCar.U.Armor == 2 && vCar.U.Attack == atkBase && vCar.U.RangedAttack == rBase && V12Tmp(vCar.U) == tmp0 && Gof72UiAtomZeroDelta(k1, kEnd);
            L(fx + "_AFTER_ENDTURN carrier[" + carEnd + "] active=" + ctx.Active + " turn=" + ctx.Turn + " permanentKept=" + endedOk + " counters[" + cEnd + "]");
            if (!endedOk) E(fx + "_NOT_HIT_PERMANENT_NOT_KEPT: EndTurn 后 GSC32 应仍 Armour2 / Temp0 / 计数不增；实际[" + carEnd + "] " + cEnd);
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " carrierSlot=" + carSlot + " attackCode=" + atk.Code + " attackKind=" + atk.Kind + " expectedApplied=1 expectedBuffed=1 deployOk=" + deployOk + " revealed=" + revealed + " armourOk=" + armourOk + " armourBefore=" + arm0 + " armourAfter=" + vCar.U.Armor + " attackBefore=" + atk0 + " attackAfter=" + vCar.U.Attack + " rangedBefore=" + r0 + " rangedAfter=" + vCar.U.RangedAttack + " maxHealthBefore=" + mh0 + " maxHealthAfter=" + vCar.U.MaxHealth
            + " tempBuffCount=" + V12Tmp(vCar.U) + " attackedOk=" + attackedOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " permanentKeptAfterEndTurn=" + endedOk + " deltaAfterPlay[" + Gof72UiAtomDelta(k0, k1) + "] carrierBefore[" + carBefore + "] carrierAfter[" + V6Snap(vCar.U) + "] carrierAfterEndTurn[" + carEnd + "] enemyWarlordHpBeforeAttack=" + atk.HpBefore + " enemyWarlordHpAfter=" + atk.HpAfter + " atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + cInit + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] NOTE=v12_GSC32_real_faceDown_ambush_reveal_by_DeclareAttack_ca40_self_armour_plus1_permanent_pa10_dormant");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }


    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话499 · 第八棒 · 原子引擎 v13 lane `body_single_addtrait` 真 Player 定向 L2 夹具（6 场景）
    //  · 产品：RuleEngine/Core/StructuredAbility_AtomEngine.cs v13；只读新 API StructuredAtomOwnsBodySingleAddTraitForTest /
    //    StructuredAtomBodySingleAddTraitSnapshotForTest + 既有 AtomCounters/Gof72UiAtom* + UnitState 公开状态 + ctx.Events。
    //    ⛔ 不直接调 StructuredAtomTryExecute*ForTest、不写假日志/假计数；计数器全部读产品真值。
    //  · 被测六卡：Flickerjump/Path of the Warrior（隐藏真 CardDef 注入手牌，同 v10 Xylocil/Ramshackle/Grisly 做法；隐藏卡正常获取/可玩性仍未证）、
    //    SAU47/GOF64（可见真战术直接 drv.SimulatePlay(idx,-1)）、TAU12/TL27（可见真单位从手牌部署）。
    //  · 见证：需要干净基线/邻接阵型的单位用既有 V11InjectEnemyUnit（真 CardDatabase CardDef 建真 UnitState 直接摆 Board；可放任意 seat，仅测试注入、不走召唤/不触发入场）；
    //    其余友方旁观用 V6PlayUnit 真手牌自然上场。TAU12 从手牌真实 SimulatePlay(idx,6) 落在两只既有 Drone 中间触发真 Rally(trigger0 关键词)；
    //    TL27 targeted=1 必须真实两段式：RefreshAll 建手牌/棋盘视图 → SimulateCardDroppedForTest → AwaitingPlayTarget → SimulatePlayTargetPickForTest(敌方座位,chosen槽)
    //    → 产品 DoPlay → RuleCore.PlayCard(..., chosen) → 真 Rally。⛔ 不用 SimulatePlay 硬塞 chosen（该口不带 chosen，unit 路 chosen 恒 null）。
    //  · 0 RNG：六卡均无抽取；每场景只比较「真出牌/选靶前后」ctx.RandomNumbersIndex（TAU12 跨 AI 回合后不再宣称 RNG 不变）。
    //  · 场景/prefix（与 WF_AUTODRIVE_TEST_FIXTURE 同名）：
    //      ATOM_V13_FLICKERJUMP  Flickerjump（隐藏，0费 targeted1；[ta30 chosen shuriken1 EOT → ta30 chosen flying EOT → ta90 chosen 有 stealth 才 flank 永久]）
    //                            预置真 TAU12（静态 stealth）为友方点定目标：shuriken 0→1、flying 0→1（各 timing1 + IsKeyword TempBuff，Src=B476|<id>）、flank 0→1 永久(tb0 无 TempBuff)；
    //                            旁观 ASH62/双方督军不变；缺省/休眠 damage 1-3 type5 vo90 不掷不伤；exec1 steps3 buffed3 declined0；EndTurn 只撤 shuriken/flying 两层，flank 永久留、静态 stealth 仍 1。
    //      ATOM_V13_PATHWARRIOR  Path of the Warrior（隐藏，2费 targeted0；ta10 friendly hero+minions shuriken1 EOT）真出 ASH62(静态 shuriken2)+TAU4 → 真打 →
    //                            己方督军+ASH62+TAU4 共3目标各 shuriken+1（ASH62 2→3）、各1条 timing1 记录与 IsKeyword TempBuff；友方残骸 TAU8/敌方 SW5 不在表；RNG 不变；EndTurn 全回基线（ASH62 回 2）。
    //      ATOM_V13_SAU47       Curse of the Phaeron（可见，4费 targeted0；lg0 ca30 ta10 enemy minions vulnerable2 永久；lg1 ca3 doOnlyVfx 归 B14）
    //                            真出 TAU8 旁观；敌方注入 ASH62/AM12/SW5/左翼 TAU8 存活非残骸部队 + 右翼 TAU4 残骸 → 四只存活部队 vulnerable 0→2 永久(timing0 记录1条，无 TempBuff)，督军/残骸/友方不动；
    //                            攻/远/甲/血全不变（ca3 休眠 melee+2 不施放）；exec1 steps1 buffed4，仅 lg0 日志；EndTurn 后 vulnerable2 仍在。
    //      ATOM_V13_GOF64       Pyromaniaks（可见，3费 targeted0；ta10 friendly hero+minions blast3 EOT）真出 TAU8(静态 flying1/blast2)；注入真 TL27(静态 blast5)与友方残骸 TAU4；敌 SW5 旁观 →
    //                            真打 GOF64 → 己方督军/TAU8/TL27 各 blast+3（2→5、5→8、督军基线→+3）、各 TempBuff blast=3(EOT myNext0)+timing1 记录 val3；残骸/敌不动、攻/远/甲/血不变；exec1 steps1 buffed3；
    //                            EndTurn 全部回基线（TAU8 回2、TL27 回5）、TempBuff/限时记录清空。
    //      ATOM_V13_TAU12       Darkstrider（可见，3费 单位 targeted0；ab1 trigger0 Rally ca30 ta100 相邻己方 Drone(kw30)部队 stealth 永久记录）
    //                            右翼预置真 TAU4(slot5)/TAU8(slot6) → 真手牌 TAU12 SimulatePlay(idx,6)：插在二者之间落 slot6，真 Rally → 两相邻 Drone 各 stealth 0→1（timing0 记录 val1，无 TempBuff）；
    //                            载体自身仅静态 stealth/rally/talent；休眠 summon [f279…] 不召唤；exec1 steps1 buffed2 declined0；己方回合末 Stealth 仍在；真过对手 AI 回合回到自己下回合开始 → 原版 OnTurnStart 整摘 Stealth，两 Drone stealth 回 0、记录清空、静态 vanguard/flying/blast 保留。
    //      ATOM_V13_TL27        Exocrine（可见，8费 单位 targeted1；ab0 trigger0 Rally [ta30 chosen vulnerable2 永久 → ta110 chosen 相邻敌方非残骸部队 vulnerable2 永久]）
    //                            真出 TAU8 旁观；RefreshAll → 真两段式拖 TL27(手牌视图) 到左翼 → 等点目标(未扣费/仍在手/计数0/池含敌方部队) → SimulatePlayTargetPickForTest(敌方座位, slot6 的 AM12) →
    //                            chosen AM12 vulnerable 0→2；其内邻 ASH62/外邻 SW5 各 0→2（timing0 记录 val2，无 TempBuff）；远兵 TAU4/敌方督军/友方 TAU8/己方督军/载体自己不动；exec1 steps2 buffed3；EndTurn 后 vulnerable2 仍永久保留。
    //  · 日志风格：每场景 `fx+" def:"`、`fx+" planReadOnly:"`（V13Plan 真快照）、`fx+" boardBaseline:"`、`fx+"_AFTER_PLAY ... countersBefore[...] countersAfter[...] delta[...]"`、
    //    `fx+"_AFTER_PLAY_STATE ..."`、`fx+" atomEventsAfterPlay:"`、`fx+"_AFTER_ENDTURN ..."`、可选 `fx+"_AFTER_NEXT_OWN_TURN ..."`、`fx+"_RESULT fixture=... countersInitial[...] countersAfter[...] ..."`、`fx+" countersText="`。
    //    失败诊断用 `Debug.LogError(TAG,...)` → ownerprobe/Player 日志以 `[AutoDrive][TEST-FIXTURE] <fx>_NOT_HIT_*` 呈现；RESULT 汇总布尔不替代逐项 _NOT_HIT。
    //  ⚠️ 仅定向 L2 证据；隐藏卡注入不等于正常获取；本夹具不改 any 产品/truth；不设 WF_AUTODRIVE_TEST_FIXTURE 时零影响。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    static readonly string[] V13Kws = new string[] { "shuriken", "flying", "flank", "stealth", "blast", "vulnerable", "vanguard" };

    /// <summary>v13 只读单位快照：四维数值/alive/remnant + 本族相关关键词 KwValue（shuriken/flying/flank/stealth/blast/vulnerable/vanguard）+ TempBuffs/TraitEffects 全量（复用 V7Temps/V7Recs）。</summary>
    static string V13Snap(UnitState u)
    {
        if (u == null) return "unit=null";
        var kw = new StringBuilder();
        for (int i = 0; i < V13Kws.Length; i++)
        {
            if (i > 0) kw.Append(' ');
            string k = V13Kws[i];
            kw.Append(k).Append('=').Append(u.KwValue(k));
        }
        return "id=" + (u.Card != null ? u.Card.Id : "?") + " name=" + (u.Name ?? "?") + " hp=" + u.Health + "/" + u.MaxHealth
             + " atk=" + u.Attack + " rng=" + u.RangedAttack + " armour=" + u.Armor + " alive=" + (u.IsAlive ? 1 : 0) + " remnant=" + (u.IsRemnant ? 1 : 0)
             + " kw[" + kw + "] " + V7Temps(u) + " " + V7Recs(u);
    }

    /// <summary>v13 只读数值指纹（不含 keywords/TempBuffs/TraitEffects/Exhausted）：用于确认 AddTrait 不误改攻/远/甲/血。</summary>
    static string V13Stats(UnitState u)
    {
        if (u == null) return "unit=null";
        return "atk=" + u.Attack + " rng=" + u.RangedAttack + " armour=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " remnant=" + (u.IsRemnant ? 1 : 0);
    }

    static string V13Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0])
              + "/stepTraits=" + string.Join(",", s.StepTraits ?? new int[0]) + "/stepTraitValues=" + string.Join(",", s.StepTraitValues ?? new int[0])
              + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]) + "/dormantMelee=" + string.Join(",", s.StepDormantMelee ?? new int[0]) + "/dormantRanged=" + string.Join(",", s.StepDormantRanged ?? new int[0]);
        return "ownsBodySingleAddTrait=" + RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) + " ownsOldGenericKeyword=" + RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") + " cardTargeted=" + c.Targeted + " cardType=" + c.CardType + " snapshots=" + (snaps != null ? snaps.Length : -1)
             + " genericSnapshots=" + RuleCore.StructuredAtomSnapshotForTest(c).Length + " keywordForCard=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null") + " snapshot=[" + plan + "]";
    }

    /// <summary>v13 增量：exec/steps/buffed/declined 为期望，applied/stunned/drift 恒 0（declined 仅整卡 0 次成功时=1）。</summary>
    static bool V13AtomDeltaOk(Gof72UiAtom b, Gof72UiAtom a, int expectedExec, int expectedSteps, int expectedBuffed, int expectedDeclined)
    {
        if (b == null || a == null) return false;
        return a.Exec - b.Exec == expectedExec && a.Steps - b.Steps == expectedSteps && a.Buffed - b.Buffed == expectedBuffed && a.Declined - b.Declined == expectedDeclined
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Drift - b.Drift == 0;
    }

    /// <summary>只读计数：该单位 TraitEffects 中该 trait + timingBits 的 TbApplyTrait 生效记录条数（buffType3 / 非 extrinsic / StructuredW2）。</summary>
    static int V13RecCount(UnitState u, string key, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return 0;
        int n = 0;
        for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic && r.StructuredW2) n++;
        }
        return n;
    }

    /// <summary>只读逐格：该 trait + timingBits 最新一条 W2 记录的值 = value 且无 markOfChaos/daemonHost。</summary>
    static bool V13RecOk(UnitState u, string key, int timingBits, int value)
    {
        if (u == null || u.TraitEffects == null) return false;
        for (int i = u.TraitEffects.Count - 1; i >= 0; i--)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic && r.StructuredW2)
                return r.TraitValue == value && r.MarkOfChaosType == 0 && r.DaemonHostType == 0;
        }
        return false;
    }

    /// <summary>TbApplyTrait 限时关键词 TempBuff 逐格计数：IsKeyword / Name / Value / Owner=TargetOwner=owner / UntilMyNextTurn / 非 Opp·Permanent·Extrinsic / TraitRec 非空 / Src="B476|"+cardId。</summary>
    static int V13CountKwTemp(UnitState u, string name, int value, int owner, bool untilMy, string cardId)
    {
        if (u == null || u.TempBuffs == null) return 0;
        string wantSrc = "B476|" + cardId;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMy && !b.UntilOpponentNextTurn
                && !b.Permanent && !b.Extrinsic && b.TraitRec != null && string.Equals(b.Src, wantSrc, StringComparison.Ordinal) && !string.IsNullOrEmpty(b.SourceCard)) n++;
        }
        return n;
    }

    static int V13Occurrences(string s, string needle)
    {
        if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(needle)) return 0;
        int n = 0, p = 0;
        while ((p = s.IndexOf(needle, p, StringComparison.Ordinal)) >= 0) { n++; p += needle.Length; }
        return n;
    }

    // ── ATOM_V13_FLICKERJUMP：Flickerjump（隐藏，0 费 targeted=1）真手牌自然出牌 → 点定友方静态 stealth 单位 TAU12 → EOT/flank 永久分流 ─────────────
    static IEnumerator RunAtomV13Flickerjump(BattleDriver drv)
    {
        string fx = "ATOM_V13_FLICKERJUMP"; string cardId = "67adbc7f7bce2bd4c8f6937fab3134e5";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tauDef = FindCard("TAU12"); var ashDef = FindCard("ASH62");
        if (def == null || tauDef == null || ashDef == null) { E(fx + ": CardDatabase 缺少隐藏/真卡 id=" + cardId + " tau=" + (tauDef != null) + " ash62=" + (ashDef != null) + " ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V13Plan(def));
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int tauSlot = BoardSpec.WarlordSlot - 1; int ashSlot = BoardSpec.WarlordSlot + 1;
        var vTau = V11InjectEnemyUnit(ctx, me, tauSlot, tauDef);
        var vAsh = V11InjectEnemyUnit(ctx, me, ashSlot, ashDef);
        if (vTau == null || vAsh == null) { E(fx + ": 友方见证注入失败 tauSlot=" + tauSlot + " ashSlot=" + ashSlot + " cleared=" + cleared + " ⇒ 中止"); yield break; }
        string tau0 = V13Snap(vTau), ash0 = V13Snap(vAsh), my0 = V13Snap(wMy), foe0 = V13Snap(wFoe);
        L(fx + " setup: clearedMinions=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " (友方见证为真 CardDef 测试注入：TAU12 static stealth 作 chosen，ASH62 旁观)");
        L(fx + " boardBaseline:" + V7Board(ctx));
        L(fx + " baselineChosenTAU12[" + tau0 + "] bystanderASH62[" + ash0 + "] myWarlord[" + my0 + "] foeWarlord[" + foe0 + "]");
        bool baseOk = vTau.KwValue("stealth") == 1 && vTau.KwValue("shuriken") == 0 && vTau.KwValue("flying") == 0 && vTau.KwValue("flank") == 0 && V12Tmp(vTau) == 0 && vTau.TraitEffects.Count == 0 && vAsh.KwValue("stealth") == 0 && vAsh.KwValue("shuriken") == 2 && vAsh.KwValue("flank") == 0 && V12Tmp(vAsh) == 0;
        Gof72UiAtom cInit = Gof72UiAtomNow(); int e0 = ctx.Players[me].Energy, h0 = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        var inst = AddToHand(ctx, me, def); int idx = HandIndexOf(ctx, me, inst);
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + tauSlot + " (chosen=TAU12 at own Board[slot]) rngBefore=" + rng0 + " countersBefore[" + Gof72UiAtomText(cInit) + "] baseOk=" + baseOk);
        int code = drv.SimulatePlay(idx, tauSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom c1 = Gof72UiAtomNow(); int rng1 = ctx.RandomNumbersIndex, eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        bool tShur = vTau.KwValue("shuriken") == 1, tFly = vTau.KwValue("flying") == 1, tFlank = vTau.KwValue("flank") == 1, tStealth = vTau.KwValue("stealth") == 1;
        bool tempsOk = V12Tmp(vTau) == 2 && V13CountKwTemp(vTau, "shuriken", 1, me, false, cardId) == 1 && V13CountKwTemp(vTau, "flying", 1, me, false, cardId) == 1 && V13CountKwTemp(vTau, "flank", 1, me, false, cardId) == 0;
        bool recsOk = V13RecCount(vTau, "shuriken", 1) == 1 && V13RecOk(vTau, "shuriken", 1, 1) && V13RecCount(vTau, "flying", 1) == 1 && V13RecOk(vTau, "flying", 1, 1) && V13RecCount(vTau, "flank", 0) == 1 && V13RecOk(vTau, "flank", 0, 1) && V13RecCount(vTau, "flank", 1) == 0;
        bool othersSame = String.Equals(V13Snap(vAsh), ash0, StringComparison.Ordinal) && String.Equals(V13Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foe0, StringComparison.Ordinal);
        bool statsOk = vTau.Attack == 2 && vTau.RangedAttack == 4 && vTau.Armor == 0 && vTau.Health == 3 && vTau.MaxHealth == 3 && vAsh.Attack == 2 && vAsh.RangedAttack == 4 && vAsh.Health == 4 && vAsh.MaxHealth == 4;
        bool deltaOk = V13AtomDeltaOk(cInit, c1, 1, 3, 3, 0); bool rngSame = rng1 == rng0;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddTrait]·" + cardId + "·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("untilEndOfTurn(本回合结束撤) addTrait(3) shuriken(1120) traitValue=1", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("原子引擎[AddTrait]·" + cardId + "·step1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("untilEndOfTurn(本回合结束撤) addTrait(3) flying(390)", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("原子引擎[AddTrait]·" + cardId + "·step2", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("permanent(永久无到期) addTrait(3) flank(460)", StringComparison.Ordinal) >= 0
            && V13Occurrences(atomCast, "生效 1/1 个目标") == 3 && V13Occurrences(atomCast, "✗未生效") == 0
            && atomCast.IndexOf("原子引擎[AddTrait+AddTrait+AddTrait]·" + cardId + "·tactic：按 truth logic 行序组合结算完成 3 步（buffHits=3）", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "原子引擎[") == 4;
        bool afterOk = code == RuleCodes.OK && eAfter == e0 && hAfter == h0 && tShur && tFly && tFlank && tStealth && tempsOk && recsOk && othersSame && statsOk && rngSame && deltaOk;
        string cAfter = Gof72UiAtomText(c1);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " expectedExec=1 expectedSteps=3 expectedBuffed=3 chosenTAU12After[" + V13Snap(vTau) + "] shuriken0to1=" + tShur + " flying0to1=" + tFly + " flank0to1=" + tFlank + " tempsOk=" + tempsOk + " recsOk=" + recsOk + " bystanderSame=" + othersSame + " statsOk=" + statsOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " countersBefore[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cAfter + "] delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        L(fx + "_AFTER_PLAY_STATE chosenTAU12[" + V13Snap(vTau) + "] bystanderASH62[" + V13Snap(vAsh) + "] myWarlord[" + V13Snap(wMy) + "] foeWarlord[" + V13Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: Flickerjump 真手牌自然出牌返回 " + code + "（期望0）");
        if (!(tShur && tFly && tFlank && tempsOk && recsOk)) E(fx + "_NOT_HIT_FLICKERJUMP_EFFECT: 期望 TAU12 shuriken0→1(EOT)+flying0→1(EOT)+flank0→1(永久 tb0 无TempBuff)，两限时各1条 timing1 记录+1条 IsKeyword TempBuff；实际[" + V13Snap(vTau) + "]");
        if (!othersSame || !statsOk) E(fx + "_NOT_HIT_BYSTANDER_OR_STATS: 旁观 ASH62/双方督军应逐字不变，四维数值不变；实际见 _AFTER_PLAY_STATE");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+3 buffed+3 declined0 其余0；实际 delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: truth 休眠 damage 1-3 type5 vo90 不得掷骰；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望三步 AddTrait/SHURIKEN1 EOT/flying EOT/flank permanent + summary buffHits=3 共4条；实际见 atomEventsAfterPlay");
        // EOT：真结束己方回合 → 只撤 shuriken/flying 两层限时；flank 永久留、TAU12 静态 stealth 仍 1；不推 AI。
        bool endOk = false; string cEnd = cAfter; string tauEnd = "";
        if (ctx.Active == me && !ctx.IsOver)
        {
            int evEnd = ctx.Events.Count;
            V7FinishOwnTurn(drv);
            Gof72UiAtom cE = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(cE); tauEnd = V13Snap(vTau);
            bool eotReverted = vTau.IsAlive && vTau.KwValue("shuriken") == 0 && vTau.KwValue("flying") == 0 && vTau.KwValue("flank") == 1 && vTau.KwValue("stealth") == 1 && V12Tmp(vTau) == 0 && vTau.TraitEffects.Count == 1
                && V13RecCount(vTau, "shuriken", 1) == 0 && V13RecCount(vTau, "flying", 1) == 0 && V13RecCount(vTau, "flank", 0) == 1 && V13RecOk(vTau, "flank", 0, 1);
            bool othersStill = String.Equals(V13Snap(vAsh), ash0, StringComparison.Ordinal) && String.Equals(V13Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foe0, StringComparison.Ordinal);
            endOk = eotReverted && othersStill && Gof72UiAtomZeroDelta(c1, cE) && AtomEngineEvents(ctx, evEnd).IndexOf("原子引擎[", StringComparison.Ordinal) < 0;
            L(fx + "_AFTER_ENDTURN chosenTAU12[" + tauEnd + "] bystanderASH62[" + V13Snap(vAsh) + "] active=" + ctx.Active + " turn=" + ctx.Turn + " eotLayersRemoved=" + eotReverted + " flankPermanentKept=" + (vTau.KwValue("flank") == 1 && V13RecCount(vTau, "flank", 0) == 1) + " othersSame=" + othersStill + " countersFrozen=" + Gof72UiAtomZeroDelta(c1, cE) + " endOk=" + endOk + " counters[" + cEnd + "]");
            if (!endOk) E(fx + "_NOT_HIT_EOT_ROLLBACK: EndTurn 后应只撤 shuriken/flying 两层、TempBuffs/Timing1 记录清空，flank1+timing0记录保留、静态 stealth1 保留、计数不增；实际[" + tauEnd + "] " + cEnd);
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " hiddenCardInjected=1 playCode=" + code + " targetSlot=" + tauSlot + " targetCard=TAU12 expectedExec=1 expectedSteps=3 expectedBuffed=3 expectedDeclined=0"
            + " shurikenBefore=0 shurikenAfter=" + vTau.KwValue("shuriken") + " flyingAfterEot=" + vTau.KwValue("flying") + " flankAfterEot=" + vTau.KwValue("flank") + " stealthStaticKept=" + vTau.KwValue("stealth") + " tempBuffsAfterEot=" + V12Tmp(vTau)
            + " afterPlayOk=" + afterOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " eotOk=" + endOk
            + " testedChosenBefore[" + tau0 + "] testedChosenAfterPlay[" + V13Snap(vTau) + "] testedChosenAfterEndTurn[" + tauEnd + "] bystanderBefore[" + ash0 + "] bystanderAfterEndTurn[" + V13Snap(vAsh) + "]"
            + " deltaAfterPlay[" + Gof72UiAtomDelta(cInit, c1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cEnd + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] NOTE=v13_Flickerjump_real_hand_hidden_targeted_chosen_TAU12_static_stealth_shuriken1_flying_EOT_flank_permanent_condition_traitsFilter70");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ── ATOM_V13_PATHWARRIOR：Path of the Warrior（隐藏，2 费 targeted=0）真手牌自然出牌 → 己方督军+全部存活非残骸部队 shuriken+1 EOT ─────────────
    static IEnumerator RunAtomV13PathWarrior(BattleDriver drv)
    {
        string fx = "ATOM_V13_PATHWARRIOR"; string cardId = "1bfe0893592c9dd40bed8d68d5d2b516";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tau8Def = FindCard("TAU8"); var sw5Def = FindCard("SW5");
        if (def == null || tau8Def == null || sw5Def == null) { E(fx + ": CardDatabase 缺少隐藏/真卡 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V13Plan(def));
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        var vAsh = new V7Unit { Id = "ASH62" }; var vTau4 = new V7Unit { Id = "TAU4" };
        yield return V6PlayUnit(drv, fx, "FriendlyASH62_staticShuriken2", "ASH62", vAsh);
        if (vAsh.U == null || vAsh.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "FriendlyTAU4", "TAU4", vTau4);
        if (vTau4.U == null || vTau4.Slot < 0) { E(fx + ": witness TAU4 没上场 ⇒ 中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after TAU4 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        int remSlot = BoardSpec.WarlordSlot + 1; int foeSlot = BoardSpec.WarlordSlot + 1;
        var vRem = V11InjectEnemyUnit(ctx, me, remSlot, tau8Def, -1, true, false);
        var vFoe = V11InjectEnemyUnit(ctx, foe, foeSlot, sw5Def);
        if (vRem == null || vFoe == null) { E(fx + ": 残骸/敌方见证注入失败 rem=" + (vRem != null) + " foe=" + (vFoe != null) + " ⇒ 中止"); yield break; }
        string my0 = V13Snap(wMy), ash0 = V13Snap(vAsh.U), tau40 = V13Snap(vTau4.U), rem0 = V13Snap(vRem), foeW0 = V13Snap(wFoe), enemy0 = V13Snap(vFoe);
        L(fx + " setup: cleared=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " ASH62_slot=" + vAsh.Slot + " TAU4_slot=" + vTau4.Slot + " friendlyRemnantTAU8_injectedSlot=" + remSlot + " enemySW5_injectedSlot=" + foeSlot);
        L(fx + " boardBaseline:" + V7Board(ctx));
        L(fx + " baseline myWarlord[" + my0 + "] friendlyASH62[" + ash0 + "] friendlyTAU4[" + tau40 + "] friendlyRemnantTAU8[" + rem0 + "] foeWarlord[" + foeW0 + "] enemySW5[" + enemy0 + "]");
        bool baseOk = wMy.KwValue("shuriken") == 0 && vAsh.U.KwValue("shuriken") == 2 && vAsh.U.KwValue("stealth") == 0 && vTau4.U.KwValue("shuriken") == 0 && vRem.IsRemnant && vRem.KwValue("shuriken") == 0 && vFoe.KwValue("shuriken") == 0;
        Gof72UiAtom cInit = Gof72UiAtomNow(); int e0 = ctx.Players[me].Energy, h0 = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        var inst = AddToHand(ctx, me, def); int idx = HandIndexOf(ctx, me, inst);
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=0 ta10 auto friendly hero+minions) rngBefore=" + rng0 + " countersBefore[" + Gof72UiAtomText(cInit) + "] baseOk=" + baseOk);
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom c1 = Gof72UiAtomNow(); int rng1 = ctx.RandomNumbersIndex, eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        bool vMy = wMy.KwValue("shuriken") == 1, vAshOk = vAsh.U.KwValue("shuriken") == 3, vTau4Ok = vTau4.U.KwValue("shuriken") == 1;
        bool tempsOk = V12Tmp(wMy) == 1 && V12Tmp(vAsh.U) == 1 && V12Tmp(vTau4.U) == 1 && V13CountKwTemp(wMy, "shuriken", 1, me, false, cardId) == 1 && V13CountKwTemp(vAsh.U, "shuriken", 1, me, false, cardId) == 1 && V13CountKwTemp(vTau4.U, "shuriken", 1, me, false, cardId) == 1;
        bool recsOk = V13RecCount(wMy, "shuriken", 1) == 1 && V13RecOk(wMy, "shuriken", 1, 1) && V13RecCount(vAsh.U, "shuriken", 1) == 1 && V13RecOk(vAsh.U, "shuriken", 1, 1) && V13RecCount(vTau4.U, "shuriken", 1) == 1 && V13RecOk(vTau4.U, "shuriken", 1, 1);
        bool excludedSame = String.Equals(V13Snap(vRem), rem0, StringComparison.Ordinal) && String.Equals(V13Snap(vFoe), enemy0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal) && vRem.KwValue("shuriken") == 0 && vFoe.KwValue("shuriken") == 0 && V12Tmp(vRem) == 0 && V12Tmp(vFoe) == 0;
        bool deltaOk = V13AtomDeltaOk(cInit, c1, 1, 1, 3, 0); bool rngSame = rng1 == rng0;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddTrait]·" + cardId + "·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta10_friendly_hero_minions", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("untilEndOfTurn(本回合结束撤) addTrait(3) shuriken(1120) traitValue=1", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("生效 3/3 个目标", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "✗未生效") == 0 && atomCast.IndexOf("原子引擎[AddTrait]·" + cardId + "·tactic：按 truth logic 行序组合结算完成 1 步（buffHits=3）", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "原子引擎[") == 2 && atomCast.IndexOf(remSlot + ",残骸", StringComparison.Ordinal) < 0 && atomCast.IndexOf("Hunting Wolf", StringComparison.Ordinal) < 0;
        bool afterOk = code == RuleCodes.OK && eAfter == e0 - 2 && hAfter == h0 && vMy && vAshOk && vTau4Ok && tempsOk && recsOk && excludedSame && rngSame && deltaOk;
        string cAfter = Gof72UiAtomText(c1);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " expectedExec=1 expectedSteps=1 expectedBuffed=3 myWarlordShuriken=" + wMy.KwValue("shuriken") + " ASH62Shuriken=" + vAsh.U.KwValue("shuriken") + " TAU4Shuriken=" + vTau4.U.KwValue("shuriken") + " remnantTAU8Shuriken=" + vRem.KwValue("shuriken") + " enemySW5Shuriken=" + vFoe.KwValue("shuriken") + " tempsOk=" + tempsOk + " recsOk=" + recsOk + " excludedSame=" + excludedSame + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " countersBefore[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cAfter + "] delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + V13Snap(wMy) + "] friendlyASH62[" + V13Snap(vAsh.U) + "] friendlyTAU4[" + V13Snap(vTau4.U) + "] friendlyRemnantTAU8[" + V13Snap(vRem) + "] foeWarlord[" + V13Snap(wFoe) + "] enemySW5[" + V13Snap(vFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: Path of the Warrior 真手牌自然出牌返回 " + code + "（期望0）");
        if (!(vMy && vAshOk && vTau4Ok && tempsOk && recsOk)) E(fx + "_NOT_HIT_PATH_EFFECT: 期望己方督军/ASH62(2→3)/TAU4 shuriken 各 +1 且各1条 timing1 记录+IsKeyword TempBuff；实际见 _AFTER_PLAY_STATE");
        if (!excludedSame) E(fx + "_NOT_HIT_EXCLUDED_CHANGED: 友方残骸 TAU8、敌方 SW5、敌方督军不应被 ca30 ta10 friendly hero+minions 命中；实际见 _AFTER_PLAY_STATE");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+3 declined0 其余0；实际 delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: truth 休眠 damage 2-4 type5 vo0 不得掷骰；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望 step0 ta10_friendly_hero_minions shuriken1 EOT 生效3/3 不列残骸/敌 + summary buffHits=3 共2条；实际见 atomEventsAfterPlay");
        bool endOk = false; string cEnd = cAfter;
        if (ctx.Active == me && !ctx.IsOver)
        {
            V7FinishOwnTurn(drv);
            Gof72UiAtom cE = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(cE);
            bool reverted = String.Equals(V13Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V13Snap(vAsh.U), ash0, StringComparison.Ordinal) && String.Equals(V13Snap(vTau4.U), tau40, StringComparison.Ordinal) && String.Equals(V13Snap(vRem), rem0, StringComparison.Ordinal) && String.Equals(V13Snap(vFoe), enemy0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal);
            bool tempsGone = V12Tmp(wMy) == 0 && V12Tmp(vAsh.U) == 0 && V12Tmp(vTau4.U) == 0 && V13RecCount(wMy, "shuriken", 1) == 0 && V13RecCount(vAsh.U, "shuriken", 1) == 0 && V13RecCount(vTau4.U, "shuriken", 1) == 0;
            endOk = reverted && tempsGone && Gof72UiAtomZeroDelta(c1, cE);
            L(fx + "_AFTER_ENDTURN myWarlord[" + V13Snap(wMy) + "] friendlyASH62[" + V13Snap(vAsh.U) + "] friendlyTAU4[" + V13Snap(vTau4.U) + "] active=" + ctx.Active + " turn=" + ctx.Turn + " allTargetsRevertedToBaseline=" + reverted + " ASH62BackToStatic2=" + (vAsh.U.KwValue("shuriken") == 2) + " tempsAndTimedRecordsGone=" + tempsGone + " countersFrozen=" + Gof72UiAtomZeroDelta(c1, cE) + " endOk=" + endOk + " counters[" + cEnd + "]");
            if (!endOk) E(fx + "_NOT_HIT_EOT_ROLLBACK: EndTurn 后应全部回基线（ASH62 静态 shuriken2、督军/TAU4 0）、TempBuff 与 timing1 记录清空、计数不增；实际见 _AFTER_ENDTURN");
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " hiddenCardInjected=1 playCode=" + code + " expectedExec=1 expectedSteps=1 expectedBuffed=3 expectedDeclined=0"
            + " heroShurikenBefore=0 heroShurikenAfter=" + wMy.KwValue("shuriken") + " ASH62ShurikenBefore=2 ASH62ShurikenAfterPlay=3 ASH62ShurikenAfterEndTurn=" + vAsh.U.KwValue("shuriken") + " TAU4ShurikenAfterPlay=" + vTau4.U.KwValue("shuriken") + " TAU4ShurikenAfterEndTurn=" + vTau4.U.KwValue("shuriken") + " remnantShuriken=" + vRem.KwValue("shuriken") + " enemyShuriken=" + vFoe.KwValue("shuriken") + " tempBuffsAfterEndTurn=" + V12Tmp(wMy) + "/" + V12Tmp(vAsh.U) + "/" + V12Tmp(vTau4.U)
            + " afterPlayOk=" + afterOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " eotOk=" + endOk
            + " myWarlordAfterPlay[" + V13Snap(wMy) + "] friendlyASH62AfterEndTurn[" + V13Snap(vAsh.U) + "] friendlyTAU4AfterEndTurn[" + V13Snap(vTau4.U) + "] friendlyRemnantTAU8After[" + V13Snap(vRem) + "] enemySW5After[" + V13Snap(vFoe) + "]"
            + " deltaAfterPlay[" + Gof72UiAtomDelta(cInit, c1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cEnd + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] NOTE=v13_PathWarrior_real_hand_hidden_targeted0_ta10_friendly_hero_plus_living_nonremnant_minions_shuriken1_EOT_static_ASH62_2to3_then_back2");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ── ATOM_V13_SAU47：Curse of the Phaeron（可见，4 费 targeted=0；lg0 ca30 ta10 敌方存活非残骸部队 vulnerable+2 永久；lg1 ca3 doOnlyVfx 归 B14）─────────────
    static IEnumerator RunAtomV13Sau47(BattleDriver drv)
    {
        string fx = "ATOM_V13_SAU47"; string cardId = "SAU47";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var sw5Def = FindCard("SW5"); var tau8Def = FindCard("TAU8");
        if (def == null || sw5Def == null || tau8Def == null) { E(fx + ": CardDatabase 缺少真卡 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V13Plan(def));
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        var vFriend = new V7Unit { Id = "TAU8" };
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderTAU8", "TAU8", vFriend);
        if (vFriend.U == null || vFriend.Slot < 0) { E(fx + ": 友方旁观 TAU8 没上场 ⇒ 中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after friendly TAU8 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        int r0 = BoardSpec.WarlordSlot + 1; int l0 = BoardSpec.WarlordSlot - 1;
        var e1 = V11InjectEnemyUnit(ctx, foe, r0 + 0, FindCard("ASH62")); var e2 = V11InjectEnemyUnit(ctx, foe, r0 + 1, FindCard("AM12")); var e3 = V11InjectEnemyUnit(ctx, foe, r0 + 2, sw5Def); var eRem = V11InjectEnemyUnit(ctx, foe, r0 + 3, FindCard("TAU4"), -1, true, false); var eLeft = V11InjectEnemyUnit(ctx, foe, l0, tau8Def);
        if (e1 == null || e2 == null || e3 == null || eRem == null || eLeft == null) { E(fx + ": 敌方见证注入失败 ⇒ 中止"); yield break; }
        string my0 = V13Snap(wMy), foeW0 = V13Snap(wFoe), fr0 = V13Snap(vFriend.U), e10 = V13Snap(e1), e20 = V13Snap(e2), e30 = V13Snap(e3), er0 = V13Snap(eRem), el0 = V13Snap(eLeft);
        string stFr = V13Stats(vFriend.U), st1 = V13Stats(e1), st2 = V13Stats(e2), st3 = V13Stats(e3), stEr = V13Stats(eRem), stEl = V13Stats(eLeft), stW1 = V13Stats(wFoe), stW0 = V13Stats(wMy);
        L(fx + " setup: cleared=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " friendlyNaturalTAU8_slot=" + vFriend.Slot + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " enemyInjected right[slot" + (r0 + 0) + "=ASH62 living,slot" + (r0 + 1) + "=AM12 living,slot" + (r0 + 2) + "=SW5 living,slot" + (r0 + 3) + "=TAU4 remnant] left[slot" + l0 + "=TAU8 living]");
        L(fx + " boardBaseline:" + V7Board(ctx));
        L(fx + " baseline friendlyTAU8[" + fr0 + "] enemyASH62[" + e10 + "] enemyAM12[" + e20 + "] enemySW5[" + e30 + "] enemyRemnantTAU4[" + er0 + "] enemyLeftTAU8[" + el0 + "] myWarlord[" + my0 + "] foeWarlord[" + foeW0 + "]");
        bool baseOk = e1.KwValue("vulnerable") == 0 && e2.KwValue("vulnerable") == 0 && e3.KwValue("vulnerable") == 0 && eLeft.KwValue("vulnerable") == 0 && wFoe.KwValue("vulnerable") == 0 && eRem.IsRemnant && V12Tmp(e1) == 0 && V12Tmp(e2) == 0 && V12Tmp(e3) == 0 && V12Tmp(eLeft) == 0;
        Gof72UiAtom cInit = Gof72UiAtomNow(); int e0 = ctx.Players[me].Energy, h0 = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        var inst = AddToHand(ctx, me, def); int idx = HandIndexOf(ctx, me, inst);
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=0 ta10 enemy minions auto both wings) rngBefore=" + rng0 + " countersBefore[" + Gof72UiAtomText(cInit) + "] baseOk=" + baseOk);
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom c1 = Gof72UiAtomNow(); int rng1 = ctx.RandomNumbersIndex, eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        bool v1 = e1.KwValue("vulnerable") == 2, v2 = e2.KwValue("vulnerable") == 2, v3 = e3.KwValue("vulnerable") == 2, vl = eLeft.KwValue("vulnerable") == 2;
        bool recsOk = V13RecCount(e1, "vulnerable", 0) == 1 && V13RecOk(e1, "vulnerable", 0, 2) && V13RecCount(e2, "vulnerable", 0) == 1 && V13RecOk(e2, "vulnerable", 0, 2) && V13RecCount(e3, "vulnerable", 0) == 1 && V13RecOk(e3, "vulnerable", 0, 2) && V13RecCount(eLeft, "vulnerable", 0) == 1 && V13RecOk(eLeft, "vulnerable", 0, 2);
        bool noTemps = V12Tmp(e1) == 0 && V12Tmp(e2) == 0 && V12Tmp(e3) == 0 && V12Tmp(eLeft) == 0 && V13CountKwTemp(e1, "vulnerable", 2, me, false, cardId) == 0;
        bool excludedSame = String.Equals(V13Snap(vFriend.U), fr0, StringComparison.Ordinal) && String.Equals(V13Snap(eRem), er0, StringComparison.Ordinal) && String.Equals(V13Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal) && eRem.KwValue("vulnerable") == 0 && wFoe.KwValue("vulnerable") == 0 && vFriend.U.KwValue("vulnerable") == 0;
        bool statsOk = String.Equals(V13Stats(e1), st1, StringComparison.Ordinal) && String.Equals(V13Stats(e2), st2, StringComparison.Ordinal) && String.Equals(V13Stats(e3), st3, StringComparison.Ordinal) && String.Equals(V13Stats(eLeft), stEl, StringComparison.Ordinal) && String.Equals(V13Stats(eRem), stEr, StringComparison.Ordinal) && String.Equals(V13Stats(wFoe), stW1, StringComparison.Ordinal) && String.Equals(V13Stats(wMy), stW0, StringComparison.Ordinal) && String.Equals(V13Stats(vFriend.U), stFr, StringComparison.Ordinal);
        bool deltaOk = V13AtomDeltaOk(cInit, c1, 1, 1, 4, 0); bool rngSame = rng1 == rng0;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddTrait]·SAU47·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta10_enemy_minions", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("permanent(永久无到期) addTrait(3) vulnerable(480) traitValue=2（写入层数 2）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("生效 4/4 个目标", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "✗未生效") == 0 && atomCast.IndexOf("原子引擎[AddTrait]·SAU47·tactic：按 truth logic 行序组合结算完成 1 步（buffHits=4）", StringComparison.Ordinal) >= 0
            && V13Occurrences(atomCast, "原子引擎[") == 2 && atomCast.IndexOf("·step1", StringComparison.Ordinal) < 0 && atomCast.IndexOf("doOnlyVfx", StringComparison.Ordinal) < 0;
        bool afterOk = code == RuleCodes.OK && eAfter == e0 - 4 && hAfter == h0 && v1 && v2 && v3 && vl && recsOk && noTemps && excludedSame && statsOk && rngSame && deltaOk;
        string cAfter = Gof72UiAtomText(c1);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " expectedExec=1 expectedSteps=1 expectedBuffed=4 enemyASH62Vulnerable=" + e1.KwValue("vulnerable") + " enemyAM12Vulnerable=" + e2.KwValue("vulnerable") + " enemySW5Vulnerable=" + e3.KwValue("vulnerable") + " enemyLeftTAU8Vulnerable=" + eLeft.KwValue("vulnerable") + " enemyRemnantTAU4Vulnerable=" + eRem.KwValue("vulnerable") + " enemyWarlordVulnerable=" + wFoe.KwValue("vulnerable") + " friendlyTAU8Vulnerable=" + vFriend.U.KwValue("vulnerable") + " recsOk=" + recsOk + " noTemps=" + noTemps + " excludedSame=" + excludedSame + " statsOk=" + statsOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " countersBefore[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cAfter + "] delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        L(fx + "_AFTER_PLAY_STATE friendlyTAU8[" + V13Snap(vFriend.U) + "] enemyASH62[" + V13Snap(e1) + "] enemyAM12[" + V13Snap(e2) + "] enemySW5[" + V13Snap(e3) + "] enemyRemnantTAU4[" + V13Snap(eRem) + "] enemyLeftTAU8[" + V13Snap(eLeft) + "] myWarlord[" + V13Snap(wMy) + "] foeWarlord[" + V13Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: SAU47 真手牌自然出牌返回 " + code + "（期望0）");
        if (!(v1 && v2 && v3 && vl && recsOk && noTemps)) E(fx + "_NOT_HIT_SAU47_EFFECT: 期望敌方两翼4只存活非残骸部队 vulnerable 0→2 永久(timing0 记录1条 val2 无TempBuff)；实际见 _AFTER_PLAY_STATE");
        if (!excludedSame) E(fx + "_NOT_HIT_EXCLUDED_CHANGED: 敌方督军/敌方残骸 TAU4/友方 TAU8/双方督军不应被 buff；实际见 _AFTER_PLAY_STATE");
        if (!statsOk) E(fx + "_NOT_HIT_DORMANT_CA3_APPLIED: SAU47 为纯 vulnerable AddTrait；攻/远/甲/血必须不变（lg1 ca3 doOnlyVfx 休眠 buff trait480 melee+2 不得施放）实际见 statsOk=false");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+4 declined0 其余0（ca3 兄弟行不计数）；实际 delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v13 纯 AddTrait 0 RNG；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望仅 lg0 step0 ta10_enemy_minions vulnerable2 permanent 生效4/4 + summary buffHits=4 共2条、无 step1/doOnlyVfx；实际见 atomEventsAfterPlay");
        bool endOk = false; string cEnd = cAfter;
        if (ctx.Active == me && !ctx.IsOver)
        {
            V7FinishOwnTurn(drv);
            Gof72UiAtom cE = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(cE);
            bool kept = e1.KwValue("vulnerable") == 2 && e2.KwValue("vulnerable") == 2 && e3.KwValue("vulnerable") == 2 && eLeft.KwValue("vulnerable") == 2 && V13RecCount(e1, "vulnerable", 0) == 1 && V13RecOk(e1, "vulnerable", 0, 2) && V13RecCount(e2, "vulnerable", 0) == 1 && V13RecCount(e3, "vulnerable", 0) == 1 && V13RecCount(eLeft, "vulnerable", 0) == 1 && V12Tmp(e1) == 0 && V12Tmp(e2) == 0 && V12Tmp(e3) == 0 && V12Tmp(eLeft) == 0;
            bool othersSame = String.Equals(V13Snap(vFriend.U), fr0, StringComparison.Ordinal) && String.Equals(V13Snap(eRem), er0, StringComparison.Ordinal) && String.Equals(V13Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal);
            bool statsStill = String.Equals(V13Stats(e1), st1, StringComparison.Ordinal) && String.Equals(V13Stats(e2), st2, StringComparison.Ordinal) && String.Equals(V13Stats(e3), st3, StringComparison.Ordinal) && String.Equals(V13Stats(eLeft), stEl, StringComparison.Ordinal);
            endOk = kept && othersSame && statsStill && Gof72UiAtomZeroDelta(c1, cE);
            L(fx + "_AFTER_ENDTURN enemyASH62[" + V13Snap(e1) + "] enemyAM12[" + V13Snap(e2) + "] enemySW5[" + V13Snap(e3) + "] enemyLeftTAU8[" + V13Snap(eLeft) + "] enemyRemnantTAU4[" + V13Snap(eRem) + "] foeWarlord[" + V13Snap(wFoe) + "] active=" + ctx.Active + " turn=" + ctx.Turn + " permanentVulnerable2Kept=" + kept + " excludedStillBaseline=" + othersSame + " statsUnchanged=" + statsStill + " countersFrozen=" + Gof72UiAtomZeroDelta(c1, cE) + " endOk=" + endOk + " counters[" + cEnd + "]");
            if (!endOk) E(fx + "_NOT_HIT_PERMANENT_NOT_KEPT: EndTurn 后敌方4目标应仍 vulnerable2/记录1条/Temp0、残骸/督军/友方不变、计数不增；实际见 _AFTER_ENDTURN");
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " expectedExec=1 expectedSteps=1 expectedBuffed=4 expectedDeclined=0"
            + " enemyLivingNonRemnantTargets=4 enemyASH62VulnerableAfter=" + e1.KwValue("vulnerable") + " enemyAM12VulnerableAfter=" + e2.KwValue("vulnerable") + " enemySW5VulnerableAfter=" + e3.KwValue("vulnerable") + " enemyLeftTAU8VulnerableAfter=" + eLeft.KwValue("vulnerable") + " enemyRemnantTAU4Vulnerable=" + eRem.KwValue("vulnerable") + " enemyWarlordVulnerable=" + wFoe.KwValue("vulnerable") + " friendlyTAU8Vulnerable=" + vFriend.U.KwValue("vulnerable")
            + " tempBuffsAfterEndTurn=" + V12Tmp(e1) + "/" + V12Tmp(e2) + "/" + V12Tmp(e3) + "/" + V12Tmp(eLeft) + " afterPlayOk=" + afterOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " statsOk=" + statsOk + " permanentKeptAfterEndTurn=" + endOk
            + " friendlyTAU8After[" + V13Snap(vFriend.U) + "] enemyASH62AfterEndTurn[" + V13Snap(e1) + "] enemyRemnantTAU4AfterEndTurn[" + V13Snap(eRem) + "] foeWarlordAfterEndTurn[" + V13Snap(wFoe) + "]"
            + " deltaAfterPlay[" + Gof72UiAtomDelta(cInit, c1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cEnd + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] NOTE=v13_SAU47_real_hand_ca30_ta10_enemy_minions_vulnerable2_permanent_ca3_doOnlyVfx_sibling_not_executed_dormant_melee_plus2_not_applied");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ── ATOM_V13_GOF64：Pyromaniaks（可见，3 费 targeted=0；ta10 friendly hero+minions blast+3 untilEndOfTurn）真手牌自然出牌 → EOT 精确回滚/静态层保留 ─────────────
    static IEnumerator RunAtomV13Gof64(BattleDriver drv)
    {
        string fx = "ATOM_V13_GOF64"; string cardId = "GOF64";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var eoxDef = FindCard("TL27"); var sw5Def = FindCard("SW5"); var tau4Def = FindCard("TAU4");
        if (def == null || eoxDef == null || sw5Def == null || tau4Def == null) { E(fx + ": CardDatabase 缺少真卡 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V13Plan(def));
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        var vTau8 = new V7Unit { Id = "TAU8" };
        yield return V6PlayUnit(drv, fx, "FriendlyTAU8_staticBlast2", "TAU8", vTau8);
        if (vTau8.U == null || vTau8.Slot < 0) { E(fx + ": witness TAU8 没上场 ⇒ 中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after TAU8 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        int r0 = BoardSpec.WarlordSlot + 1; int eoxSlot = r0 + 0; int remSlot = r0 + 1; int foeSlot = r0;
        var vEox = V11InjectEnemyUnit(ctx, me, eoxSlot, eoxDef);
        var vRem = V11InjectEnemyUnit(ctx, me, remSlot, tau4Def, -1, true, false);
        var vFoe = V11InjectEnemyUnit(ctx, foe, foeSlot, sw5Def);
        if (vEox == null || vRem == null || vFoe == null) { E(fx + ": 友方 TL27/残骸/敌方见证注入失败 eox=" + (vEox != null) + " rem=" + (vRem != null) + " foe=" + (vFoe != null) + " ⇒ 中止"); yield break; }
        string my0 = V13Snap(wMy), t80 = V13Snap(vTau8.U), eox0 = V13Snap(vEox), rem0 = V13Snap(vRem), foeW0 = V13Snap(wFoe), enemy0 = V13Snap(vFoe);
        int bMy0 = wMy.KwValue("blast"), bT80 = vTau8.U.KwValue("blast"), bEox0 = vEox.KwValue("blast");
        string stMy = V13Stats(wMy), stT8 = V13Stats(vTau8.U), stEox = V13Stats(vEox), stRem = V13Stats(vRem), stEnemy = V13Stats(vFoe), stFoeW = V13Stats(wFoe);
        L(fx + " setup: cleared=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " friendlyNaturalTAU8_slot=" + vTau8.Slot + " friendlyInjectedTL27_staticBlast5_slot=" + eoxSlot + " friendlyInjectedRemnantTAU4_slot=" + remSlot + " enemyInjectedSW5_slot=" + foeSlot + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy);
        L(fx + " boardBaseline:" + V7Board(ctx));
        L(fx + " baseline myWarlord[" + my0 + "] friendlyTAU8[" + t80 + "] friendlyTL27[" + eox0 + "] friendlyRemnantTAU4[" + rem0 + "] foeWarlord[" + foeW0 + "] enemySW5[" + enemy0 + "] baselineBlast my/TAU8/TL27=" + bMy0 + "/" + bT80 + "/" + bEox0);
        bool baseOk = bT80 == 2 && vTau8.U.KwValue("flying") == 1 && bEox0 == 5 && vEox.KwValue("rally") == 1 && vRem.IsRemnant && vRem.KwValue("blast") == 0 && vFoe.KwValue("blast") == 0 && V12Tmp(wMy) == 0 && V12Tmp(vTau8.U) == 0 && V12Tmp(vEox) == 0;
        Gof72UiAtom cInit = Gof72UiAtomNow(); int e0 = ctx.Players[me].Energy, h0 = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        var inst = AddToHand(ctx, me, def); int idx = HandIndexOf(ctx, me, inst);
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=-1 (targeted=0 ta10 friendly hero+minions auto) rngBefore=" + rng0 + " countersBefore[" + Gof72UiAtomText(cInit) + "] baseOk=" + baseOk);
        int code = drv.SimulatePlay(idx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom c1 = Gof72UiAtomNow(); int rng1 = ctx.RandomNumbersIndex, eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        bool bMyOk = wMy.KwValue("blast") == bMy0 + 3, bT8Ok = vTau8.U.KwValue("blast") == bT80 + 3 && vTau8.U.KwValue("blast") == 5, bEoxOk = vEox.KwValue("blast") == bEox0 + 3 && vEox.KwValue("blast") == 8;
        bool tempsOk = V12Tmp(wMy) == 1 && V12Tmp(vTau8.U) == 1 && V12Tmp(vEox) == 1 && V13CountKwTemp(wMy, "blast", 3, me, false, cardId) == 1 && V13CountKwTemp(vTau8.U, "blast", 3, me, false, cardId) == 1 && V13CountKwTemp(vEox, "blast", 3, me, false, cardId) == 1;
        bool recsOk = V13RecCount(wMy, "blast", 1) == 1 && V13RecOk(wMy, "blast", 1, 3) && V13RecCount(vTau8.U, "blast", 1) == 1 && V13RecOk(vTau8.U, "blast", 1, 3) && V13RecCount(vEox, "blast", 1) == 1 && V13RecOk(vEox, "blast", 1, 3);
        bool excludedSame = String.Equals(V13Snap(vRem), rem0, StringComparison.Ordinal) && String.Equals(V13Snap(vFoe), enemy0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal) && vRem.KwValue("blast") == 0 && vFoe.KwValue("blast") == 0;
        bool statsOk = String.Equals(V13Stats(wMy), stMy, StringComparison.Ordinal) && String.Equals(V13Stats(vTau8.U), stT8, StringComparison.Ordinal) && String.Equals(V13Stats(vEox), stEox, StringComparison.Ordinal) && String.Equals(V13Stats(vRem), stRem, StringComparison.Ordinal) && String.Equals(V13Stats(vFoe), stEnemy, StringComparison.Ordinal) && String.Equals(V13Stats(wFoe), stFoeW, StringComparison.Ordinal);
        bool staticKept = vTau8.U.KwValue("flying") == 1 && vEox.KwValue("rally") == 1;
        bool deltaOk = V13AtomDeltaOk(cInit, c1, 1, 1, 3, 0); bool rngSame = rng1 == rng0;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddTrait]·GOF64·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta10_friendly_hero_minions", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("untilEndOfTurn(本回合结束撤) addTrait(3) blast(350) traitValue=3（写入层数 3）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("生效 3/3 个目标", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "✗未生效") == 0 && atomCast.IndexOf("原子引擎[AddTrait]·GOF64·tactic：按 truth logic 行序组合结算完成 1 步（buffHits=3）", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "原子引擎[") == 2;
        bool afterOk = code == RuleCodes.OK && eAfter == e0 - 3 && hAfter == h0 && bMyOk && bT8Ok && bEoxOk && tempsOk && recsOk && excludedSame && statsOk && staticKept && rngSame && deltaOk;
        string cAfter = Gof72UiAtomText(c1);
        L(fx + "_AFTER_PLAY playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " expectedExec=1 expectedSteps=1 expectedBuffed=3 heroBlast=" + bMy0 + "→" + wMy.KwValue("blast") + " TAU8Blast=" + bT80 + "→" + vTau8.U.KwValue("blast") + " TL27Blast=" + bEox0 + "→" + vEox.KwValue("blast") + " remnantTAU4Blast=" + vRem.KwValue("blast") + " enemySW5Blast=" + vFoe.KwValue("blast") + " tempsOk=" + tempsOk + " recsOk=" + recsOk + " excludedSame=" + excludedSame + " statsOk=" + statsOk + " staticKept=" + staticKept + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " countersBefore[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cAfter + "] delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + V13Snap(wMy) + "] friendlyTAU8[" + V13Snap(vTau8.U) + "] friendlyTL27[" + V13Snap(vEox) + "] friendlyRemnantTAU4[" + V13Snap(vRem) + "] foeWarlord[" + V13Snap(wFoe) + "] enemySW5[" + V13Snap(vFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: GOF64 真手牌自然出牌返回 " + code + "（期望0）");
        if (!(bMyOk && bT8Ok && bEoxOk && tempsOk && recsOk && staticKept)) E(fx + "_NOT_HIT_GOF64_EFFECT: 期望己方督军/TAU8(静态2→5)/TL27(静态5→8) blast 各 +3、各1条 blast EOT TempBuff(value3)+timing1 记录 val3、静态层保留；实际见 _AFTER_PLAY_STATE");
        if (!excludedSame) E(fx + "_NOT_HIT_EXCLUDED_CHANGED: 友方残骸 TAU4、敌方 SW5、敌方督军不应被 ca30 ta10 friendly hero+minions 命中；实际见 _AFTER_PLAY_STATE");
        if (!statsOk) E(fx + "_NOT_HIT_STATS_CHANGED: GOF64 只加 blast trait；攻/远/甲/血必不变；实际 statsOk=false");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+3 declined0 其余0；实际 delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: truth 休眠 damage 0-0 type5 vo0 不得掷骰；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望 step0 ta10_friendly_hero_minions blast3 EOT 生效3/3 + summary buffHits=3 共2条；实际见 atomEventsAfterPlay");
        bool endOk = false; string cEnd = cAfter; string myE = "", t8E = "", eoxE = "";
        if (ctx.Active == me && !ctx.IsOver)
        {
            V7FinishOwnTurn(drv);
            Gof72UiAtom cE = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(cE); myE = V13Snap(wMy); t8E = V13Snap(vTau8.U); eoxE = V13Snap(vEox);
            bool reverted = String.Equals(myE, my0, StringComparison.Ordinal) && String.Equals(t8E, t80, StringComparison.Ordinal) && String.Equals(eoxE, eox0, StringComparison.Ordinal) && String.Equals(V13Snap(vRem), rem0, StringComparison.Ordinal) && String.Equals(V13Snap(vFoe), enemy0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal);
            bool tempsGone = wMy.KwValue("blast") == bMy0 && vTau8.U.KwValue("blast") == 2 && vEox.KwValue("blast") == 5 && V12Tmp(wMy) == 0 && V12Tmp(vTau8.U) == 0 && V12Tmp(vEox) == 0 && V13RecCount(wMy, "blast", 1) == 0 && V13RecCount(vTau8.U, "blast", 1) == 0 && V13RecCount(vEox, "blast", 1) == 0 && vTau8.U.KwValue("flying") == 1 && vEox.KwValue("rally") == 1;
            endOk = reverted && tempsGone && Gof72UiAtomZeroDelta(c1, cE);
            L(fx + "_AFTER_ENDTURN myWarlord[" + myE + "] friendlyTAU8[" + t8E + "] friendlyTL27[" + eoxE + "] friendlyRemnantTAU4[" + V13Snap(vRem) + "] enemySW5[" + V13Snap(vFoe) + "] active=" + ctx.Active + " turn=" + ctx.Turn + " allTargetsRevertedToBaseline=" + reverted + " TAU8BackToStatic2=" + (vTau8.U.KwValue("blast") == 2) + " TL27BackToStatic5=" + (vEox.KwValue("blast") == 5) + " tempsAndTimedRecordsGone=" + tempsGone + " countersFrozen=" + Gof72UiAtomZeroDelta(c1, cE) + " endOk=" + endOk + " counters[" + cEnd + "]");
            if (!endOk) E(fx + "_NOT_HIT_EOT_ROLLBACK: EndTurn 后 blast 应回基线（督军回" + bMy0 + "、TAU8 回2、TL27 回5）、TempBuff/timing1 记录清空、静态 flying/rally 保留、计数不增；实际见 _AFTER_ENDTURN");
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " expectedExec=1 expectedSteps=1 expectedBuffed=3 expectedDeclined=0"
            + " heroBlastBefore=" + bMy0 + " heroBlastAfterPlay=" + (bMy0 + 3) + " heroBlastAfterEndTurn=" + wMy.KwValue("blast") + " TAU8BlastBefore=2 TAU8BlastAfterPlay=5 TAU8BlastAfterEndTurn=" + vTau8.U.KwValue("blast") + " TL27BlastBefore=5 TL27BlastAfterPlay=8 TL27BlastAfterEndTurn=" + vEox.KwValue("blast") + " remnantTAU4Blast=" + vRem.KwValue("blast") + " enemySW5Blast=" + vFoe.KwValue("blast")
            + " tempBuffsAfterEndTurn=" + V12Tmp(wMy) + "/" + V12Tmp(vTau8.U) + "/" + V12Tmp(vEox) + " afterPlayOk=" + afterOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " statsOk=" + statsOk + " eotOk=" + endOk
            + " myWarlordAfterEndTurn[" + myE + "] friendlyTAU8AfterEndTurn[" + t8E + "] friendlyTL27AfterEndTurn[" + eoxE + "] friendlyRemnantTAU4AfterEndTurn[" + V13Snap(vRem) + "] enemySW5AfterEndTurn[" + V13Snap(vFoe) + "]"
            + " deltaAfterPlay[" + Gof72UiAtomDelta(cInit, c1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cEnd + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] NOTE=v13_GOF64_real_hand_ca30_ta10_friendly_hero_minions_blast3_EOT_static_TAU8_2to5_TL27_5to8_then_exact_rollback");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ── ATOM_V13_TAU12：Darkstrider（可见，3 费 单位 targeted=0；从手牌部署触发真 Rally=trigger0 关键词 → ca30 ta100 相邻己方 Drone(kw30) 非残骸部队 stealth 永久记录）──────────
    static IEnumerator RunAtomV13Tau12(BattleDriver drv)
    {
        string fx = "ATOM_V13_TAU12"; string cardId = "TAU12";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tau4Def = FindCard("TAU4"); var tau8Def = FindCard("TAU8");
        if (def == null || tau4Def == null || tau8Def == null) { E(fx + ": CardDatabase 缺少真卡 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V13Plan(def));
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int r0 = BoardSpec.WarlordSlot + 1;
        var dA = V11InjectEnemyUnit(ctx, me, r0 + 0, tau4Def);
        var dB = V11InjectEnemyUnit(ctx, me, r0 + 1, tau8Def);
        if (dA == null || dB == null) { E(fx + ": 相邻 Drone 见证注入失败 A=" + (dA != null) + " B=" + (dB != null) + " ⇒ 中止"); yield break; }
        string a0 = V13Snap(dA), b0 = V13Snap(dB), my0 = V13Snap(wMy), foeW0 = V13Snap(wFoe);
        L(fx + " setup: cleared=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " friendlyDroneA_TAU4_staticVanguard_injectedSlot=" + (r0 + 0) + " friendlyDroneB_TAU8_staticFlying1Blast2_injectedSlot=" + (r0 + 1) + " requestDeploySlot=" + (r0 + 1) + " (夹在两 Drone 之间插入)");
        L(fx + " boardBaseline:" + V7Board(ctx));
        L(fx + " baseline droneA_TAU4[" + a0 + "] droneB_TAU8[" + b0 + "] myWarlord[" + my0 + "] foeWarlord[" + foeW0 + "]");
        bool baseOk = dA.KwValue("stealth") == 0 && dA.KwValue("vanguard") == 1 && dB.KwValue("stealth") == 0 && dB.KwValue("flying") == 1 && dB.KwValue("blast") == 2 && V12Tmp(dA) == 0 && V12Tmp(dB) == 0 && dA.TraitEffects.Count == 0 && dB.TraitEffects.Count == 0 && ctx.Players[me].Board[r0 + 0] == dA && ctx.Players[me].Board[r0 + 1] == dB;
        var beforeUnits = new List<UnitState>(); for (int s = 0; s < BoardSpec.Size; s++) { var bu = ctx.Players[me].Board[s]; if (bu != null) beforeUnits.Add(bu); }
        Gof72UiAtom cInit = Gof72UiAtomNow(); int e0 = ctx.Players[me].Energy, h0 = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        var inst = AddToHand(ctx, me, def); int idx = HandIndexOf(ctx, me, inst);
        L(fx + " play: card=" + cardId + " handIdx=" + idx + " handCount=" + h0 + " energyBefore=" + e0 + " requestedSlot=" + (r0 + 1) + " (真手牌真实部署 → PlayCard 单位路 → FireTriggerOnBoard(Rally) → 原子引擎 v13 rally 分支) rngBefore=" + rng0 + " countersBefore[" + Gof72UiAtomText(cInit) + "] baseOk=" + baseOk);
        int code = drv.SimulatePlay(idx, r0 + 1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom c1 = Gof72UiAtomNow(); int rng1 = ctx.RandomNumbersIndex, eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        UnitState carrier = null; int carrierSlot = -1;
        for (int s = 0; s < BoardSpec.Size; s++) { var bu = ctx.Players[me].Board[s]; if (bu != null && bu.Card != null && bu.Card.Id == cardId && !beforeUnits.Contains(bu)) { carrier = bu; carrierSlot = s; break; } }
        bool landedOk = carrier != null && carrierSlot == r0 + 1 && ReferenceEquals(ctx.Players[me].Board[r0 + 0], dA) && ReferenceEquals(ctx.Players[me].Board[r0 + 2], dB);
        bool aStealth = dA.KwValue("stealth") == 1, bStealth = dB.KwValue("stealth") == 1;
        bool recsOk = V13RecCount(dA, "stealth", 0) == 1 && V13RecOk(dA, "stealth", 0, 1) && V13RecCount(dA, "stealth", 1) == 0 && V13RecCount(dB, "stealth", 0) == 1 && V13RecOk(dB, "stealth", 0, 1) && V13RecCount(dB, "stealth", 1) == 0;
        bool noTemps = V12Tmp(dA) == 0 && V12Tmp(dB) == 0 && V13CountKwTemp(dA, "stealth", 1, me, false, cardId) == 0;
        bool staticKept = dA.KwValue("vanguard") == 1 && dB.KwValue("flying") == 1 && dB.KwValue("blast") == 2;
        bool carrierOk = carrier != null && carrier.KwValue("stealth") == 1 && carrier.KwValue("rally") == 1 && carrier.KwValue("talent") == 1 && carrier.TraitEffects.Count == 0 && V12Tmp(carrier) == 0 && carrier.Attack == 2 && carrier.RangedAttack == 4 && carrier.Armor == 0 && carrier.Health == 3 && carrier.MaxHealth == 3 && carrier.IsAlive;
        bool othersOk = String.Equals(V13Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal);
        bool deltaOk = V13AtomDeltaOk(cInit, c1, 1, 1, 2, 0); bool rngSame = rng1 == rng0;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddTrait]·TAU12·rally·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta100_adjacent_self_friendly_minions_kw30", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("permanent(永久无到期) addTrait(3) stealth(70) traitValue=0（写入层数 1）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "✗未生效") == 0 && atomCast.IndexOf("原子引擎[AddTrait]·TAU12·rally：按 truth logic 行序组合结算完成 1 步（buffHits=2）", StringComparison.Ordinal) >= 0
            && V13Occurrences(atomCast, "原子引擎[") == 2 && atomCast.IndexOf("召唤", StringComparison.Ordinal) < 0 && atomCast.IndexOf("Structural Analyzer", StringComparison.Ordinal) < 0;
        bool afterOk = code == RuleCodes.OK && eAfter == e0 - 3 && hAfter == h0 && landedOk && aStealth && bStealth && recsOk && noTemps && staticKept && carrierOk && othersOk && rngSame && deltaOk;
        string cAfter = Gof72UiAtomText(c1);
        L(fx + "_AFTER_PLAY playCode=" + code + " landedSlot=" + carrierSlot + " expectedLandedSlot=" + (r0 + 1) + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " expectedExec=1 expectedSteps=1 expectedBuffed=2 droneA_slot=" + SlotOf(ctx, me, dA) + " droneB_slot=" + SlotOf(ctx, me, dB) + " droneAStealth=" + dA.KwValue("stealth") + " droneBStealth=" + dB.KwValue("stealth") + " recsOk=" + recsOk + " noTemps=" + noTemps + " staticKept=" + staticKept + " carrierOk=" + carrierOk + " othersOk=" + othersOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " countersBefore[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cAfter + "] delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        L(fx + "_AFTER_PLAY_STATE carrierTAU12[" + V13Snap(carrier) + "] droneA_TAU4[" + V13Snap(dA) + "] droneB_TAU8[" + V13Snap(dB) + "] myWarlord[" + V13Snap(wMy) + "] foeWarlord[" + V13Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: TAU12 真手牌部署返回 " + code + "（期望0）");
        if (!landedOk) E(fx + "_NOT_HIT_LANDING: 期望 TAU12 落 slot" + (r0 + 1) + "（TAU4 仍 slot" + (r0 + 0) + "、TAU8 外移 slot" + (r0 + 2) + "）；实际 carrier=" + (carrier != null ? carrierSlot : -1) + " board:" + V7Board(ctx));
        if (!(aStealth && bStealth && recsOk && noTemps && staticKept)) E(fx + "_NOT_HIT_TAU12_RALLY_EFFECT: 期望两相邻 Drone stealth 各 0→1、各1条 timing0 记录 val1、无 TempBuff、静态 vanguard/flying/blast 保留；实际见 _AFTER_PLAY_STATE");
        if (!carrierOk) E(fx + "_NOT_HIT_CARRIER_STATE: 载体 Darkstrider 应只保留静态 stealth/rally/talent、无记录/TempBuff、2/4/0/3 数值不变；实际[" + V13Snap(carrier) + "]");
        if (!othersOk) E(fx + "_NOT_HIT_WARLORDS_CHANGED: 双方督军不应被 ta100 相邻与 includeHero=0 命中；实际见 _AFTER_PLAY_STATE");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+2 declined0 其余0；实际 delta[" + Gof72UiAtomDelta(cInit, c1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v13 纯 AddTrait 0 RNG、休眠 summon 不掷；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望 step0 TAU12/rally ta100_..._kw30 permanent stealth(70) 生效2/2 + summary buffHits=2 共2条、无召唤日志；实际见 atomEventsAfterPlay");
        // 边界 1：己方回合末（EOT）→ Stealth 是永久记录，不在回合末撤；无 TempBuff。
        bool endOk = false; string cEnd = cAfter; string aEnd = "", bEnd = "";
        if (ctx.Active == me && !ctx.IsOver)
        {
            V7FinishOwnTurn(drv);
            Gof72UiAtom cE = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(cE); aEnd = V13Snap(dA); bEnd = V13Snap(dB);
            bool kept = dA.IsAlive && dB.IsAlive && carrier != null && carrier.IsAlive && dA.KwValue("stealth") == 1 && dB.KwValue("stealth") == 1 && V13RecCount(dA, "stealth", 0) == 1 && V13RecOk(dA, "stealth", 0, 1) && V13RecCount(dB, "stealth", 0) == 1 && V13RecOk(dB, "stealth", 0, 1) && V12Tmp(dA) == 0 && V12Tmp(dB) == 0;
            endOk = kept && Gof72UiAtomZeroDelta(c1, cE);
            L(fx + "_AFTER_ENDTURN droneA_TAU4[" + aEnd + "] droneB_TAU8[" + bEnd + "] carrier[" + V13Snap(carrier) + "] active=" + ctx.Active + " turn=" + ctx.Turn + " ownEndTurnStealthStillOnDrones=" + kept + " notEotEffectNoTempBuff=true countersFrozen=" + Gof72UiAtomZeroDelta(c1, cE) + " endOk=" + endOk + " counters[" + cEnd + "]");
            if (!endOk) E(fx + "_NOT_HIT_TAU12_STEALTH_SHOULD_REMAIN_AFTER_OWN_ENDTURN: stealth 记录 timingBits0 非 EOT，己方回合末应仍在两只 Drone 上且计数不增；实际见 _AFTER_ENDTURN");
        }
        // 边界 2：真过对手 AI 回合 → 回到自己下回合开始（原版 CardScript__OnTurnStart:110-118 / 引擎 RuleCore.cs:2165）→ 持有效方自己回合开始整摘 Stealth（含 StructuredW2 记录一并收账），静态 vanguard/flying/blast 保留。
        bool nextOk = false; string cRound = cEnd; string aRound = "", bRound = "";
        if (!ctx.IsOver)
        {
            Gof72UiAtom cPre = Gof72UiAtomNow();
            yield return V7AdvanceThroughOpponentTurn(drv);
            RuleCore.PumpActionQueues(ctx); yield return new WaitForSeconds(0.4f); RuleCore.PumpActionQueues(ctx);
            Gof72UiAtom cR = Gof72UiAtomNow(); cRound = Gof72UiAtomText(cR); aRound = V13Snap(dA); bRound = V13Snap(dB);
            bool roundReady = !ctx.IsOver && ctx.Active == me && dA.IsAlive && dB.IsAlive && carrier != null && carrier.IsAlive && SlotOf(ctx, me, dA) >= 0 && SlotOf(ctx, me, dB) >= 0;
            bool stripped = dA.KwValue("stealth") == 0 && dB.KwValue("stealth") == 0 && V13RecCount(dA, "stealth", 0) == 0 && V13RecCount(dB, "stealth", 0) == 0 && V12Tmp(dA) == 0 && V12Tmp(dB) == 0 && dA.KwValue("vanguard") == 1 && dB.KwValue("flying") == 1 && dB.KwValue("blast") == 2;
            bool atomFrozen = Gof72UiAtomZeroDelta(cPre, cR);
            nextOk = roundReady && stripped && atomFrozen;
            L(fx + "_AFTER_NEXT_OWN_TURN roundReady=" + roundReady + " active=" + ctx.Active + " my=" + me + " turn=" + ctx.Turn + " over=" + ctx.IsOver + " winner=" + ctx.Winner + " pendingTurnDraw=" + ctx.PendingTurnDraw + " droneA_TAU4[" + aRound + "] droneB_TAU8[" + bRound + "] carrier[" + V13Snap(carrier) + "] stealthStrippedAtOwnerTurnStart=" + stripped + " staticTraitsKept=" + (dA.KwValue("vanguard") == 1 && dB.KwValue("flying") == 1 && dB.KwValue("blast") == 2) + " atomCountersFrozen=" + atomFrozen + " nextOk=" + nextOk + " counters[" + cRound + "]");
            if (!roundReady) E(fx + "_NOT_HIT_WITNESS_GONE_AFTER_AI: 真过对手 AI 回合后回到自己回合时载体/Drone 不在场或对局已结束（若被 AI 击杀请重跑换局）；roundReady=" + roundReady + " over=" + ctx.IsOver + " active=" + ctx.Active);
            if (roundReady && !stripped) E(fx + "_NOT_HIT_TAU12_STEALTH_EXPIRY: 期望自己下回合开始 Stealth 被原版 OnTurnStart 整摘（两 Drone stealth0、记录0、Temp0、静态 vanguard/flying/blast 保留）；实际见 _AFTER_NEXT_OWN_TURN");
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " playCode=" + code + " landedSlot=" + carrierSlot + " droneASlot=" + SlotOf(ctx, me, dA) + " droneBSlot=" + SlotOf(ctx, me, dB) + " expectedExec=1 expectedSteps=1 expectedBuffed=2 expectedDeclined=0"
            + " droneAStealthAfterPlay=1 droneBStealthAfterPlay=1 droneAStealthAfterOwnEndTurn=1 droneBStealthAfterOwnEndTurn=1 droneAStealthAfterNextOwnTurnStart=" + dA.KwValue("stealth") + " droneBStealthAfterNextOwnTurnStart=" + dB.KwValue("stealth") + " droneARecordsAfterNextOwnTurnStart=" + V13RecCount(dA, "stealth", 0) + " droneBRecordsAfterNextOwnTurnStart=" + V13RecCount(dB, "stealth", 0)
            + " afterPlayOk=" + afterOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " ownEndTurnStealthKept=" + endOk + " nextOwnTurnStartStealthStripped=" + nextOk
            + " carrierAfterPlay[" + V13Snap(carrier) + "] droneAAfterPlay[" + V13Snap(dA) + "] droneBAfterPlay[" + V13Snap(dB) + "] droneAAfterEndTurn[" + aEnd + "] droneBAfterEndTurn[" + bEnd + "] droneAAfterNextOwnTurnStart[" + aRound + "] droneBAfterNextOwnTurnStart[" + bRound + "]"
            + " deltaAfterPlay[" + Gof72UiAtomDelta(cInit, c1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cRound + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] countersAfterNextOwnTurnStart[" + cRound + "] NOTE=v13_TAU12_real_hand_deploy_real_Rally_trigger0_keyword_ta100_adjacent_friendly_Drone_stealth_permanent_record_then_original_owner_turn_start_strips_Stealth; rng asserted only around cast; counters frozen across opponent AI turn=" + nextOk);
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ── ATOM_V13_TL27：Exocrine（可见，8 费 单位 targeted=1；从手牌真实两段式点定敌方部队 → 真 Rally=trigger0 → ta30 chosen +2 永久 → ta110 chosen 相邻敌方非残骸部队 +2 永久）──────────
    static IEnumerator RunAtomV13Tl27(BattleDriver drv)
    {
        string fx = "ATOM_V13_TL27"; string cardId = "TL27";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var sw5Def = FindCard("SW5"); var tau8Def = FindCard("TAU8"); var tau4Def = FindCard("TAU4");
        if (def == null || sw5Def == null || tau8Def == null || tau4Def == null) { E(fx + ": CardDatabase 缺少真卡 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V13Plan(def));
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        var vFriend = new V7Unit { Id = "TAU8" };
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderTAU8", "TAU8", vFriend);
        if (vFriend.U == null || vFriend.Slot < 0) { E(fx + ": 友方旁观 TAU8 没上场 ⇒ 中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after friendly TAU8 turn=" + ctx.Turn + " active=" + ctx.Active + " ⇒ 中止"); yield break; }
        int r0 = BoardSpec.WarlordSlot + 1;
        var vInner = V11InjectEnemyUnit(ctx, foe, r0 + 0, FindCard("ASH62")); var vChosen = V11InjectEnemyUnit(ctx, foe, r0 + 1, FindCard("AM12")); var vOuter = V11InjectEnemyUnit(ctx, foe, r0 + 2, sw5Def); var vFar = V11InjectEnemyUnit(ctx, foe, r0 + 3, tau4Def);
        if (vInner == null || vChosen == null || vOuter == null || vFar == null) { E(fx + ": 敌方见证注入失败 inner=" + (vInner != null) + " chosen=" + (vChosen != null) + " outer=" + (vOuter != null) + " far=" + (vFar != null) + " ⇒ 中止"); yield break; }
        string fr0 = V13Snap(vFriend.U), my0 = V13Snap(wMy), foeW0 = V13Snap(wFoe), in0 = V13Snap(vInner), ch0 = V13Snap(vChosen), out0 = V13Snap(vOuter), far0 = V13Snap(vFar);
        string stFr = V13Stats(vFriend.U), stMy = V13Stats(wMy), stIn = V13Stats(vInner), stCh = V13Stats(vChosen), stOut = V13Stats(vOuter), stFar = V13Stats(vFar), stW = V13Stats(wFoe);
        L(fx + " setup: cleared=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " friendlyNaturalTAU8_slot=" + vFriend.Slot + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " enemyInjectedRightWing[slot" + (r0 + 0) + "=ASH62 inner自然邻居,slot" + (r0 + 1) + "=AM12 chosen点定目标,slot" + (r0 + 2) + "=SW5 outer自然邻居,slot" + (r0 + 3) + "=TAU4 far非邻居] (truth相邻表原序 outer→inner)");
        L(fx + " boardBaseline:" + V7Board(ctx));
        L(fx + " baseline enemyInnerASH62[" + in0 + "] chosenAM12[" + ch0 + "] enemyOuterSW5[" + out0 + "] enemyFarTAU4[" + far0 + "] friendlyTAU8[" + fr0 + "] myWarlord[" + my0 + "] foeWarlord[" + foeW0 + "]");
        bool baseOk = vChosen.KwValue("vulnerable") == 0 && vInner.KwValue("vulnerable") == 0 && vOuter.KwValue("vulnerable") == 0 && vFar.KwValue("vulnerable") == 0 && wFoe.KwValue("vulnerable") == 0 && vFriend.U.KwValue("vulnerable") == 0 && V12Tmp(vChosen) == 0 && V12Tmp(vInner) == 0 && V12Tmp(vOuter) == 0 && V12Tmp(vFar) == 0;
        Gof72UiAtom cInit = Gof72UiAtomNow(); int eBeforeDrop = ctx.Players[me].Energy, hBeforeDrop = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex;
        var inst = AddToHand(ctx, me, def);
        drv.RefreshAll();
        int viewIdx = Gof72UiFindView(drv, inst);
        int dropSlot = 0;
        L(fx + " playStage1: card=" + cardId + " engineHandIdx=" + ctx.Players[me].Hand.IndexOf(inst) + " handViewIdx=" + viewIdx + " handViews=" + Gof72UiViewSig(drv) + " energyBefore=" + eBeforeDrop + " dropRequestedSlot=" + dropSlot + " rngBefore=" + rng0 + " counters[" + Gof72UiAtomText(cInit) + "] baseOk=" + baseOk + " (hand views refreshed so injected enemy Board units have real CardViews for highlighting)");
        if (viewIdx < 0) { E(fx + "_NOT_HIT_NO_HAND_VIEW: AddToHand(TL27)+drv.RefreshAll() 后手牌视图找不到该实例；views=" + Gof72UiViewSig(drv) + " ⇒ 中止"); yield break; }
        int evStage1 = ctx.Events.Count;
        bool dropRet = drv.SimulateCardDroppedForTest(viewIdx, dropSlot);
        yield return new WaitForSeconds(0.3f);
        bool awaiting = drv.AwaitingPlayTarget;
        Gof72UiAtom cDrop = Gof72UiAtomNow(); int eDrop = ctx.Players[me].Energy, hDrop = ctx.Players[me].Hand.Count;
        var pool = drv.PlayTargetPoolForTest(def);
        bool poolHasChosen = pool != null && pool.Contains(vChosen);
        bool poolHasInner = pool != null && pool.Contains(vInner), poolHasOuter = pool != null && pool.Contains(vOuter), poolHasFar = pool != null && pool.Contains(vFar), poolHasOwn = pool != null && (pool.Contains(vFriend.U) || pool.Contains(wMy)), poolHasFoeWarlord = pool != null && pool.Contains(wFoe);
        bool stage1Ok = dropRet && awaiting && eDrop == eBeforeDrop && hDrop == hBeforeDrop + 1 && ctx.Players[me].Hand.IndexOf(inst) >= 0 && Gof72UiAtomZeroDelta(cInit, cDrop) && poolHasChosen;
        L(fx + "_WAITING_TARGET dropReturn=" + dropRet + " awaiting=" + awaiting + " energy=" + eBeforeDrop + "→" + eDrop + " handCount=" + hBeforeDrop + "→" + hDrop + " instStillInEngineHand=" + (ctx.Players[me].Hand.IndexOf(inst) >= 0) + " pool=" + Gof72UiPoolList(ctx, foe, pool) + " poolHasChosenAM12=" + poolHasChosen + " containsInnerASH62=" + poolHasInner + " containsOuterSW5=" + poolHasOuter + " containsFarTAU4=" + poolHasFar + " containsOwn=" + poolHasOwn + " containsFoeWarlord=" + poolHasFoeWarlord + " deltaAfterDrop[" + Gof72UiAtomDelta(cInit, cDrop) + "] stage1Ok=" + stage1Ok + " uiEvents=" + EventsSince(ctx, evStage1));
        if (!stage1Ok) { E(fx + "_NOT_HIT_ENTER_WAIT: TL27 targeted=1 单位真手牌拖落后应进等点目标态且未扣费/仍在手/计数0/池含 chosen AM12；实际 dropReturn=" + dropRet + " awaiting=" + awaiting + " energy=" + eBeforeDrop + "→" + eDrop + " inHand=" + (ctx.Players[me].Hand.IndexOf(inst) >= 0) + " poolCount=" + (pool != null ? pool.Count : -1) + " delta[" + Gof72UiAtomDelta(cInit, cDrop) + "] ⇒ 如实中止，不伪造读数"); yield break; }
        var beforePickUnits = new List<UnitState>(); for (int s = 0; s < BoardSpec.Size; s++) { var bu = ctx.Players[me].Board[s]; if (bu != null) beforePickUnits.Add(bu); }
        int evCast = ctx.Events.Count; Gof72UiAtom cPick0 = Gof72UiAtomNow(); int eBeforePick = ctx.Players[me].Energy, hBeforePick = ctx.Players[me].Hand.Count;
        L(fx + " playStage2: SimulatePlayTargetPickForTest(owner=" + foe + ", slot=" + (r0 + 1) + " → chosen=AM12) energyBefore=" + eBeforePick + " handCount=" + hBeforePick + " rng=" + ctx.RandomNumbersIndex + " counters[" + Gof72UiAtomText(cPick0) + "]");
        bool pickRet = drv.SimulatePlayTargetPickForTest(foe, r0 + 1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom c1 = Gof72UiAtomNow(); int rng1 = ctx.RandomNumbersIndex, eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        string atomCast = AtomEngineEvents(ctx, evCast);
        bool awaitAfter = drv.AwaitingPlayTarget; bool lastIsChosenDiag = ReferenceEquals(drv.LastPlayTargetForTest, vChosen); // 诊断：两段式第二击经 _chosenTargetForNextPlay 传目标，产品只在直打快捷路写 LastPlayTargetForTest ⇒ 这里预期 false/null，不纳入通过条件
        UnitState carrier = null; int carrierSlot = -1;
        for (int s = 0; s < BoardSpec.Size; s++) { var bu = ctx.Players[me].Board[s]; if (bu != null && bu.Card != null && bu.Card.Id == cardId && !beforePickUnits.Contains(bu)) { carrier = bu; carrierSlot = s; break; } }
        bool landedOk = carrier != null && carrierSlot == 2 && ReferenceEquals(ctx.Players[me].Board[vFriend.Slot], vFriend.U);
        bool chV = vChosen.KwValue("vulnerable") == 2, inV = vInner.KwValue("vulnerable") == 2, outV = vOuter.KwValue("vulnerable") == 2, farV = vFar.KwValue("vulnerable") == 0;
        bool recsOk = V13RecCount(vChosen, "vulnerable", 0) == 1 && V13RecOk(vChosen, "vulnerable", 0, 2) && V13RecCount(vInner, "vulnerable", 0) == 1 && V13RecOk(vInner, "vulnerable", 0, 2) && V13RecCount(vOuter, "vulnerable", 0) == 1 && V13RecOk(vOuter, "vulnerable", 0, 2) && V13RecCount(vFar, "vulnerable", 0) == 0 && V13RecCount(vFriend.U, "vulnerable", 0) == 0 && V13RecCount(wFoe, "vulnerable", 0) == 0 && V13RecCount(wMy, "vulnerable", 0) == 0;
        bool noTemps = V12Tmp(vChosen) == 0 && V12Tmp(vInner) == 0 && V12Tmp(vOuter) == 0 && V12Tmp(vFar) == 0 && V12Tmp(vFriend.U) == 0 && V12Tmp(carrier) == 0 && V13CountKwTemp(vChosen, "vulnerable", 2, me, false, cardId) == 0;
        bool excludedSame = String.Equals(V13Snap(vFar), far0, StringComparison.Ordinal) && String.Equals(V13Snap(vFriend.U), fr0, StringComparison.Ordinal) && String.Equals(V13Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal) && farV && vFriend.U.KwValue("vulnerable") == 0 && wFoe.KwValue("vulnerable") == 0 && wMy.KwValue("vulnerable") == 0;
        bool statsOk = String.Equals(V13Stats(vChosen), stCh, StringComparison.Ordinal) && String.Equals(V13Stats(vInner), stIn, StringComparison.Ordinal) && String.Equals(V13Stats(vOuter), stOut, StringComparison.Ordinal) && String.Equals(V13Stats(vFar), stFar, StringComparison.Ordinal) && String.Equals(V13Stats(vFriend.U), stFr, StringComparison.Ordinal) && String.Equals(V13Stats(wMy), stMy, StringComparison.Ordinal) && String.Equals(V13Stats(wFoe), stW, StringComparison.Ordinal);
        bool carrierOk = carrier != null && carrier.KwValue("blast") == 5 && carrier.KwValue("rally") == 1 && carrier.KwValue("vulnerable") == 0 && carrier.TraitEffects.Count == 0 && V12Tmp(carrier) == 0 && carrier.Attack == 5 && carrier.RangedAttack == 10 && carrier.Armor == 0 && carrier.Health == 10 && carrier.MaxHealth == 10 && carrier.IsAlive;
        bool deltaOk = V13AtomDeltaOk(cPick0, c1, 1, 2, 3, 0); bool rngSame = rng1 == rng0;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddTrait]·TL27·rally·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("permanent(永久无到期) addTrait(3) vulnerable(480) traitValue=2（写入层数 2）", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("原子引擎[AddTrait]·TL27·rally·step1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ta110_adjacent_target_enemy_minions", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "✗未生效") == 0
            && atomCast.IndexOf("原子引擎[AddTrait+AddTrait]·TL27·rally：按 truth logic 行序组合结算完成 2 步（buffHits=3）", StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "原子引擎[") == 3 && atomCast.IndexOf("step0", StringComparison.Ordinal) < atomCast.IndexOf("step1", StringComparison.Ordinal);
        bool afterOk = pickRet && !awaitAfter && eAfter == eBeforePick - 8 && hAfter == hBeforePick - 1 && ctx.Players[me].Hand.IndexOf(inst) < 0 && landedOk && chV && inV && outV && farV && recsOk && noTemps && excludedSame && statsOk && carrierOk && rngSame && deltaOk;
        string cAfter = Gof72UiAtomText(c1);
        L(fx + "_AFTER_PLAY pickReturn=" + pickRet + " awaitingAfter=" + awaitAfter + " lastPlayTargetForTestIsChosenDiag=" + lastIsChosenDiag + " (diag only; pick path uses _chosenTargetForNextPlay and effect on chosen AM12 proves it) landedSlot=" + carrierSlot + " expectedLandedSlot=2 energy=" + eBeforePick + "→" + eAfter + " handCount=" + hBeforePick + "→" + hAfter + " expectedExec=1 expectedSteps=2 expectedBuffed=3 chosenVulnerable=" + vChosen.KwValue("vulnerable") + " innerASH62Vulnerable=" + vInner.KwValue("vulnerable") + " outerSW5Vulnerable=" + vOuter.KwValue("vulnerable") + " farTAU4Vulnerable=" + vFar.KwValue("vulnerable") + " recsOk=" + recsOk + " noTemps=" + noTemps + " excludedSame=" + excludedSame + " statsOk=" + statsOk + " carrierOk=" + carrierOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " countersBefore[" + Gof72UiAtomText(cPick0) + "] countersAfter[" + cAfter + "] delta[" + Gof72UiAtomDelta(cPick0, c1) + "]");
        L(fx + "_AFTER_PLAY_STATE carrierTL27[" + V13Snap(carrier) + "] chosenAM12[" + V13Snap(vChosen) + "] enemyInnerASH62[" + V13Snap(vInner) + "] enemyOuterSW5[" + V13Snap(vOuter) + "] enemyFarTAU4[" + V13Snap(vFar) + "] friendlyTAU8[" + V13Snap(vFriend.U) + "] myWarlord[" + V13Snap(wMy) + "] foeWarlord[" + V13Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (!pickRet || awaitAfter) E(fx + "_NOT_HIT_PICK_ACCEPTED: 点定合法敌方部队 AM12 应 pickReturn=true 且 Awaiting=false；实际 pickReturn=" + pickRet + " awaiting=" + awaitAfter);
        if (!landedOk) E(fx + "_NOT_HIT_LANDING: 期望 TL27 在真两段式点定后落我方 slot2（左侧已有 TAU8 内格）且 TAU8 原位；实际 carrierSlot=" + carrierSlot + " board:" + V7Board(ctx));
        if (eAfter != eBeforePick - 8 || hAfter != hBeforePick - 1) E(fx + "_NOT_HIT_ENERGY_OR_HAND: 期望真扣 8 费、手牌 −1；实际 energy " + eBeforePick + "→" + eAfter + " hand " + hBeforePick + "→" + hAfter);
        if (!(chV && inV && outV && farV && recsOk && noTemps)) E(fx + "_NOT_HIT_TL27_RALLY_EFFECT: 期望 chosen AM12 与相邻敌方部队 ASH62/SW5 各 vulnerable 0→2 永久(timing0 记录1条 val2 无TempBuff)，far TAU4 仍0；实际见 _AFTER_PLAY_STATE");
        if (!excludedSame) E(fx + "_NOT_HIT_EXCLUDED_CHANGED: 远处 TAU4、友方 TAU8、双方督军不应被 TL27 触碰；实际见 _AFTER_PLAY_STATE");
        if (!statsOk || !carrierOk) E(fx + "_NOT_HIT_STATS_OR_CARRIER: AddTrait 不应改任何攻/远/甲/血，载体应仅静态 blast5/rally1 无记录/TempBuff；实际见 _AFTER_PLAY_STATE");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+2 buffed+3 declined0 其余0；实际 delta[" + Gof72UiAtomDelta(cPick0, c1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v13 纯 AddTrait 0 RNG；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望 step0 ta30_chosen 生效1/1 → step1 ta110_adjacent_target_enemy_minions 生效2/2 → summary buffHits=3 共3条；实际见 atomEventsAfterPlay");
        bool endOk = false; string cEnd = cAfter;
        if (ctx.Active == me && !ctx.IsOver)
        {
            V7FinishOwnTurn(drv);
            Gof72UiAtom cE = Gof72UiAtomNow(); cEnd = Gof72UiAtomText(cE);
            bool kept = vChosen.KwValue("vulnerable") == 2 && vInner.KwValue("vulnerable") == 2 && vOuter.KwValue("vulnerable") == 2 && V13RecCount(vChosen, "vulnerable", 0) == 1 && V13RecOk(vChosen, "vulnerable", 0, 2) && V13RecCount(vInner, "vulnerable", 0) == 1 && V13RecOk(vInner, "vulnerable", 0, 2) && V13RecCount(vOuter, "vulnerable", 0) == 1 && V13RecOk(vOuter, "vulnerable", 0, 2) && V12Tmp(vChosen) == 0 && V12Tmp(vInner) == 0 && V12Tmp(vOuter) == 0;
            bool othersSame = vFar.KwValue("vulnerable") == 0 && String.Equals(V13Snap(vFar), far0, StringComparison.Ordinal) && String.Equals(V13Snap(vFriend.U), fr0, StringComparison.Ordinal) && String.Equals(V13Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V13Snap(wFoe), foeW0, StringComparison.Ordinal);
            bool statsStill = String.Equals(V13Stats(vChosen), stCh, StringComparison.Ordinal) && String.Equals(V13Stats(vInner), stIn, StringComparison.Ordinal) && String.Equals(V13Stats(vOuter), stOut, StringComparison.Ordinal) && String.Equals(V13Stats(vFar), stFar, StringComparison.Ordinal);
            endOk = kept && othersSame && statsStill && Gof72UiAtomZeroDelta(c1, cE);
            L(fx + "_AFTER_ENDTURN chosenAM12[" + V13Snap(vChosen) + "] enemyInnerASH62[" + V13Snap(vInner) + "] enemyOuterSW5[" + V13Snap(vOuter) + "] enemyFarTAU4[" + V13Snap(vFar) + "] friendlyTAU8[" + V13Snap(vFriend.U) + "] carrier[" + V13Snap(carrier) + "] active=" + ctx.Active + " turn=" + ctx.Turn + " permanentVulnerable2Kept=" + kept + " excludedStillBaseline=" + othersSame + " statsUnchanged=" + statsStill + " countersFrozen=" + Gof72UiAtomZeroDelta(c1, cE) + " endOk=" + endOk + " counters[" + cEnd + "]");
            if (!endOk) E(fx + "_NOT_HIT_PERMANENT_NOT_KEPT: EndTurn 后 chosen+两相邻应仍 vulnerable2/记录1条/Temp0，远兵/友方/督军不变、计数不增；实际见 _AFTER_ENDTURN");
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " hiddenCardInjected=0 twoStagePick=1 dropReturn=" + dropRet + " awaitingAtDrop=" + awaiting + " pickReturn=" + pickRet + " lastPlayTargetForTestIsChosenDiag=" + lastIsChosenDiag + " landedSlot=" + carrierSlot + " expectedExec=1 expectedSteps=2 expectedBuffed=3 expectedDeclined=0"
            + " chosenVulnerableBefore=0 chosenVulnerableAfter=" + vChosen.KwValue("vulnerable") + " innerASH62VulnerableBefore=0 innerASH62VulnerableAfter=" + vInner.KwValue("vulnerable") + " outerSW5VulnerableBefore=0 outerSW5VulnerableAfter=" + vOuter.KwValue("vulnerable") + " farTAU4VulnerableAfter=" + vFar.KwValue("vulnerable") + " friendlyTAU8VulnerableAfter=" + vFriend.U.KwValue("vulnerable") + " enemyWarlordVulnerableAfter=" + wFoe.KwValue("vulnerable") + " carrierVulnerableAfter=" + (carrier != null ? carrier.KwValue("vulnerable") : -1) + " carrierStaticBlast=" + (carrier != null ? carrier.KwValue("blast") : -1)
            + " tempBuffsAfterEndTurn=" + V12Tmp(vChosen) + "/" + V12Tmp(vInner) + "/" + V12Tmp(vOuter) + " afterPlayOk=" + afterOk + " deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " statsOk=" + statsOk + " carrierOk=" + carrierOk + " permanentKeptAfterEndTurn=" + endOk
            + " carrierAfterPlay[" + V13Snap(carrier) + "] chosenAfterEndTurn[" + V13Snap(vChosen) + "] innerAfterEndTurn[" + V13Snap(vInner) + "] outerAfterEndTurn[" + V13Snap(vOuter) + "] farAfterEndTurn[" + V13Snap(vFar) + "] friendlyTAU8AfterEndTurn[" + V13Snap(vFriend.U) + "]"
            + " deltaAfterPlay[" + Gof72UiAtomDelta(cPick0, c1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + Gof72UiAtomText(cInit) + "] countersAfter[" + cEnd + "] countersAfterPlay[" + cAfter + "] countersAfterEndTurn[" + cEnd + "] NOTE=v13_TL27_real_hand_two_stage_targetPick_chosen_AM12_real_Rally_ta30_chosen_plus_ta110_adjacent_enemy_minions_vulnerable2_permanent");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest);
    }

    // ═══════════════════════════════════════════════════════════════════════════════
    //  会话499 · W3-EC v14 · 原子引擎 lane `keyword_unit_ec_actions` 真 Player 定向 L2 夹具（2 场景）
    //  · 产品：StructuredAbility_AtomEngine.cs v14（EC18 Stimulation710 / EC24 Cruelty720；RuleCore.FireTriggerOnSide HasFx||Atom）。
    //    只读产品公开 ForTest：StructuredAtomOwnsKeywordUnitEcActionsForTest / StructuredAtomKeywordUnitEcActionsSnapshotForTest /
    //    StructuredAtomEcHealCallsForTest / StructuredAtomEcHealActualForTest + 既有 Gof72UiAtomNow / AtomCounters / AtomEngineEvents / V14Snap(V13Snap+)。
    //    ⛔ 不直调 TryExecute*ForTest、不写假日志/假计数/不改产品。
    //  · ATOM_V14_EC18：真手牌 EC18（可见，真费2，base atk2/rng2/hp3/arm0，刺激710）自然部署；测试预备仅把其当前 Health 置 MaxHealth-1=2（模拟已受伤，直接改场景状态，不走产品伤害/不加事件）；
    //    再真手牌零费真战术 ASH56 Inspiring Legacy 经 drv.SimulatePlay(idx,ec18Slot) 真 PlayTacticCore 点选己方 EC18 → Stimulation710→Atom：
    //    row0 Scb +1攻+1远永久，row1 真 HealUnit +1 回满。期望 Attack2→3、Ranged2→3、Health2/3→3/3、MaxHealth仍3（row1 truth残键 buff 若误施加会多攻/Max变大，被布尔排除）；
    //    旁观友方/敌方真注入 SW5 与双方督军不动；标准 delta exec+1 steps+2 buffed+1 applied0 stunned0 declined0 drift0；Heal独立 delta healCalls+1 healedActual+1；RNG不变；Atom日志 AddStats.step0→Heal.step1→summary；
    //    EndTurn 后永久属性仍在、计数冻结。
    //  · ATOM_V14_EC24：真手牌 EC24（可见，真费3，base atk3/rng0/hp2/arm0，残忍720）自然部署，部署零计数；测试预备：类比 GSC32/RaiseEnergy，仅清 Exhausted 与 CannotAttackThisTurn（新部署禁攻位；SummonSickness 不清，只打敌方部队不打督军）；
    //    敌方见证=真 CardDatabase TAU13 DS8 Support Turret（攻0/血5/无甲/非飞行；敌方回合开始效果在本夹具己方回合内不触发）测试注入敌方右翼槽，确保被 EC24 真近战打伤且不反击致死 EC24。
    //    真 V12DoAttack(targetSlotOverride=敌方见证槽) → 真 HurtCore→FireTriggerOnSide(cruelty)→HasFx||Atom→Pilot→Atom：
    //    row0 Scb +1攻永久，row1 TbApplyTrait460 flank tv0 TbPerm；休眠 melee+1 只入闸/投影，绝不施加第二次攻。期望载体 Attack3→4（仅+1，不是+2）、Ranged0/Armour0/Health2/Max2不动、flank=1（timing0永久记录1条，无TempBuff）；
    //    目标真实掉血 Hp-3 且存活；标准 delta exec+1 steps+2 buffed+2 declined0 其余0；Heal delta 0/0；RNG围原子不变；日志 step0 AddStats→step1 AddTrait（明示休眠 melee+1 不施加，Attack4→4）→summary；
    //    EndTurn 后 Attack4/flank1/记录/无TempBuff 保留、计数冻结。
    //  · 日志沿用 V13 风格：def/planReadOnly/setup/boardBaseline、_AFTER_DEPLOY、_FIXTURE_*（测试预备明示）、_AFTER_PLAY、_AFTER_PLAY_STATE、atomEventsAfterPlay、_AFTER_ENDTURN、_RESULT（含 countersInitial/countersAfterPlay/countersAfterEndTurn 与 heal 独立字段）、countersText；失败 _NOT_HIT_*。
    //  ⚠️ 仅定向 L2 证据，不是批验收；两卡自然部署均受新部署当回合耗尽规则，EC24 的出手为与 GSC32 同款的测试预备（清两个禁攻布尔），真实玩家需自然过一轮；EC18 受伤为夹具直设 Health。夹具不写任何产品/truth。
    // ═══════════════════════════════════════════════════════════════════════════════
    sealed class V14HealCounter { public int Calls, Actual; }
    static V14HealCounter V14HealNow() { return new V14HealCounter { Calls = RuleCore.StructuredAtomEcHealCallsForTest, Actual = RuleCore.StructuredAtomEcHealActualForTest }; }
    static string V14HealText(V14HealCounter h) { return h == null ? "null" : "healCalls=" + h.Calls + " healedActual=" + h.Actual; }
    static string V14HealDelta(V14HealCounter b, V14HealCounter a) { return b == null || a == null ? "null" : "healCalls+" + (a.Calls - b.Calls) + " healedActual+" + (a.Actual - b.Actual); }
    static bool V14HealDeltaOk(V14HealCounter b, V14HealCounter a, int expectedCalls, int expectedActual)
    {
        return b != null && a != null && a.Calls - b.Calls == expectedCalls && a.Actual - b.Actual == expectedActual && a.Calls >= b.Calls && a.Actual >= b.Actual;
    }
    /// <summary>v14 只读单位快照：V13Snap（含攻/远/甲/血上限/alive/remnant/flank等关键词/TempBuffs/TraitEffects 明细）+ stimulation/cruelty 当前关键词值 + 新部署两个状态位。</summary>
    static string V14Snap(UnitState u)
    {
        if (u == null) return "unit=null";
        return V13Snap(u) + " stimulation=" + u.KwValue("stimulation") + " cruelty=" + u.KwValue("cruelty") + " exhausted=" + (u.Exhausted ? 1 : 0) + " cannotAttackThisTurn=" + (u.CannotAttackThisTurn ? 1 : 0);
    }
    /// <summary>v14 只读计划快照（不执行、不计数）：lane/atom/kw/trigger/逐步 Kind/Amount/Melee/Ranged/Traits/Dormant/Expiry + 旧面冻结。</summary>
    static string V14Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trigger=" + s.TriggerNumber
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0])
              + "/melee=" + string.Join(",", s.StepMelee ?? new int[0]) + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0])
              + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0])
              + "/traits=" + string.Join(",", s.StepTraits ?? new int[0]) + "/traitValues=" + string.Join(",", s.StepTraitValues ?? new int[0])
              + "/dormantMelee=" + string.Join(",", s.StepDormantMelee ?? new int[0]) + "/dormantRanged=" + string.Join(",", s.StepDormantRanged ?? new int[0]) + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]);
        return "ownsV14=" + RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) + " keywordForCard=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null") + " snaps=" + (snaps != null ? snaps.Length : -1)
             + " genericSnapshots=" + RuleCore.StructuredAtomSnapshotForTest(c).Length + " cardType=" + c.CardType + " targeted=" + c.Targeted + " snapshot=[" + plan + "]";
    }

    // ── ATOM_V14_EC18：EC18 真部署 → 夹具预备受伤(Health=Max-1) → 真战术 ASH56 Inspiring Legacy 点选己方 EC18 → Stimulation710 → AddStats→Heal ─────────────
    static IEnumerator RunAtomV14Ec18(BattleDriver drv)
    {
        string fx = "ATOM_V14_EC18"; string cardId = "EC18"; string tacticId = "ASH56";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tac = FindCard(tacticId); var byDef = FindCard("SW5");
        if (def == null || tac == null || byDef == null) { E(fx + ": CardDatabase 缺少真卡 EC18/ASH56/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " attack=" + def.Attack + " ranged=" + def.RangedAttack + " health=" + def.Health + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V14Plan(def));
        L(fx + " tacticDef: id=" + tac.Id + " name=" + tac.Name + " cost=" + tac.Cost + " isUnit=" + tac.IsUnit + " cardType=" + tac.CardType + " targeted=" + tac.Targeted + " desc=" + (tac.Desc ?? ""));
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        int ownSlot = BoardSpec.WarlordSlot - 1; int enemySlot = BoardSpec.WarlordSlot + 2;
        var vOwn = V11InjectEnemyUnit(ctx, me, ownSlot, byDef); var vFoe = V11InjectEnemyUnit(ctx, foe, enemySlot, byDef);
        if (vOwn == null || vFoe == null) { E(fx + ": 见证 SW5 注入失败 ownSlot=" + ownSlot + " enemySlot=" + enemySlot + " cleared=" + cleared + " ⇒ 中止"); yield break; }
        Gof72UiAtom cInit = Gof72UiAtomNow(); V14HealCounter hInit = V14HealNow();
        L(fx + " setup: clearedMinions=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " ownSW5_injectedSlot=" + ownSlot + " enemySW5_injectedSlot=" + enemySlot + " (见证为真 CardDef 测试注入，不走召唤)");
        L(fx + " countersInitial[" + Gof72UiAtomText(cInit) + "] " + V14HealText(hInit));
        L(fx + " boardBaseline:" + V7Board(ctx));
        var vCar = new V7Unit { Id = cardId }; int eDep0 = ctx.Players[me].Energy, hDep0 = ctx.Players[me].Hand.Count;
        yield return V12PlayUnit(drv, fx, "CarrierEC18", cardId, vCar);
        if (vCar.U == null || vCar.Slot < 0) { E(fx + ": EC18 真手牌部署失败 ⇒ 如实中止"); yield break; }
        var u = vCar.U; int ecSlot = SlotOf(ctx, me, u);
        Gof72UiAtom cDep = Gof72UiAtomNow(); V14HealCounter hDep = V14HealNow(); int eAfterDep = ctx.Players[me].Energy, hAfterDep = ctx.Players[me].Hand.Count;
        bool deployStats = u.IsAlive && u.Attack == 2 && u.RangedAttack == 2 && u.Armor == 0 && u.Health == 3 && u.MaxHealth == 3 && u.Has("stimulation") && V12Tmp(u) == 0 && V13RecCount(u, "flank", 0) == 0;
        bool deployOk = vCar.Code == RuleCodes.OK && ecSlot >= 0 && ecSlot != BoardSpec.WarlordSlot && def.Cost == 2 && eAfterDep == eDep0 - 2 && deployStats && Gof72UiAtomZeroDelta(cInit, cDep) && V14HealDeltaOk(hInit, hDep, 0, 0);
        L(fx + "_AFTER_DEPLOY playCode=" + vCar.Code + " landedSlot=" + ecSlot + " cost=" + def.Cost + " energy=" + eDep0 + "→" + eAfterDep + " handCount=" + hDep0 + "→" + hAfterDep + " carrier[" + V14Snap(u) + "] deployOk=" + deployOk + " counters[" + Gof72UiAtomText(cDep) + "] " + V14HealText(hDep));
        if (!deployOk) E(fx + "_NOT_HIT_DEPLOY_BASELINE: 期望 EC18 真手牌部署成功扣2费落非督军格、base atk2/rng2/arm0/hp3/3、有 stimulation、无 Temp/记录、部署零计数；实际 code=" + vCar.Code + " slot=" + ecSlot + " energy=" + eDep0 + "→" + eAfterDep + " [" + V14Snap(u) + "]");
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after EC18 deploy turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 如实中止"); yield break; }
        // 仅夹具预备：直设当前生命模拟已受伤（不走产品 Hurt、不发事件、不改任何上限/属性）。
        string carDepSnap = V14Snap(u);
        int fullHp = u.MaxHealth; u.Health = fullHp - 1; RuleCore.PumpActionQueues(ctx);
        string carWounded = V14Snap(u);
        int atkBefore = u.Attack, rngAtkBefore = u.RangedAttack, armBefore = u.Armor, hpWounded = u.Health, mhBefore = u.MaxHealth, tmpBefore = V12Tmp(u);
        string own0 = V14Snap(vOwn), foe0 = V14Snap(vFoe), hero0 = V14Snap(wMy), heroFoe0 = V14Snap(wFoe);
        L(fx + "_FIXTURE_WOUND carrierEC18[" + V14Snap(u) + "] NOTE=only_fixture_preparation_direct_Health=MaxHealth-1(scope state; no product damage/event) fullHp=" + fullHp + " woundedHp=" + hpWounded);
        bool baseOk = u.IsAlive && atkBefore == 2 && rngAtkBefore == 2 && armBefore == 0 && hpWounded == 2 && mhBefore == 3 && fullHp == 3 && tmpBefore == 0;
        if (!baseOk) { E(fx + "_NOT_HIT_WOUND_BASELINE: 预备受伤后应 atk2/rng2/arm0/hp2/3；实际[" + V14Snap(u) + "]"); yield break; }
        Gof72UiAtom c0 = Gof72UiAtomNow(); V14HealCounter h0 = V14HealNow(); int e0 = ctx.Players[me].Energy, hand0 = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        var inst = AddToHand(ctx, me, tac); int idx = HandIndexOf(ctx, me, inst);
        L(fx + " play: tactic=" + tacticId + " handIdx=" + idx + " handCount=" + hand0 + " energyBefore=" + e0 + " targetSlot=" + ecSlot + " (chosen=己方 EC18 at own Board[slot]) rngBefore=" + rng0 + " countersBefore[" + Gof72UiAtomText(c0) + "] " + V14HealText(h0) + " (expect exec+1 steps+2 buffed+1 healCalls+1 healed+1)");
        int code = drv.SimulatePlay(idx, ecSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        Gof72UiAtom c1 = Gof72UiAtomNow(); V14HealCounter h1 = V14HealNow(); int eAfter = ctx.Players[me].Energy, handAfter = ctx.Players[me].Hand.Count, rng1 = ctx.RandomNumbersIndex;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        bool statsOk = u.IsAlive && u.Attack == atkBefore + 1 && u.Attack == 3 && u.RangedAttack == rngAtkBefore + 1 && u.RangedAttack == 3 && u.Armor == armBefore && u.Armor == 0
            && u.Health == fullHp && u.Health == 3 && u.MaxHealth == mhBefore && u.MaxHealth == 3;
        bool residueExcluded = u.Attack == 3 && u.RangedAttack == 3 && u.Health == 3 && u.MaxHealth == 3 && u.Armor == 0 && u.Health - hpWounded == 1 && u.MaxHealth - mhBefore == 0;
        bool othersSame = String.Equals(V14Snap(vOwn), own0, StringComparison.Ordinal) && String.Equals(V14Snap(vFoe), foe0, StringComparison.Ordinal) && String.Equals(V14Snap(wMy), hero0, StringComparison.Ordinal) && String.Equals(V14Snap(wFoe), heroFoe0, StringComparison.Ordinal);
        bool deltaOk = V13AtomDeltaOk(c0, c1, 1, 2, 1, 0); bool healDeltaOk = V14HealDeltaOk(h0, h1, 1, 1); bool rngSame = rng1 == rng0;
        bool energyHandOk = code == RuleCodes.OK && eAfter == e0 && tac.Cost == 0 && handAfter == hand0 && eAfter == e0 - tac.Cost;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddStats]·EC18·stimulation·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ca40 buffSelf 永久 addStats melee+1 ranged+1 armour+0 health+0（fold=1）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("Attack 2→3 RangedAttack 2→3 Armour 0→0 Health 2/3→2/3", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("原子引擎[Heal]·EC18·stimulation·step1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ca20 doHeal 固定自疗 1（唯一口 RuleCore.HealUnit；truth 残键 buff 不施放）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("Health 2/3→3/3 实际治疗=1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("本lane累计 healCalls=", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("原子引擎[AddStats+Heal]·EC18·stimulation：v14 EC 两步按 truth 行序结算完成（buffHits=1 healHits=1，实际治疗=", StringComparison.Ordinal) >= 0
            && V13Occurrences(atomCast, "原子引擎[") == 3 && atomCast.IndexOf("✗未生效", StringComparison.Ordinal) < 0;
        bool afterOk = energyHandOk && statsOk && residueExcluded && othersSame && rngSame && deltaOk && healDeltaOk && atomTextOk;
        string cAfter = Gof72UiAtomText(c1); string hAfter = V14HealText(h1);
        L(fx + "_AFTER_PLAY playCode=" + code + " tactic=ASH56 cost=" + tac.Cost + " energy=" + e0 + "→" + eAfter + " handCount=" + hand0 + "→" + handAfter + " expectedExec=1 expectedSteps=2 expectedBuffed=1 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedHealCalls=1 expectedHealedActual=1"
            + " attack=" + atkBefore + "→" + u.Attack + " ranged=" + rngAtkBefore + "→" + u.RangedAttack + " armour=" + armBefore + "→" + u.Armor + " health=" + hpWounded + "/" + mhBefore + "→" + u.Health + "/" + u.MaxHealth + " statsOk=" + statsOk + " residueExcluded=" + residueExcluded + " othersSame=" + othersSame
            + " deltaOk=" + deltaOk + " delta[" + Gof72UiAtomDelta(c0, c1) + "] healDeltaOk=" + healDeltaOk + " healDelta[" + V14HealDelta(h0, h1) + "] rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterOk=" + afterOk
            + " countersBefore[" + Gof72UiAtomText(c0) + "] countersAfter[" + cAfter + "] healBefore[" + V14HealText(h0) + "] healAfter[" + hAfter + "]");
        L(fx + "_AFTER_PLAY_STATE carrierEC18[" + V14Snap(u) + "] friendlyBystanderSW5[" + V14Snap(vOwn) + "] enemyWitnessSW5[" + V14Snap(vFoe) + "] myWarlord[" + V14Snap(wMy) + "] foeWarlord[" + V14Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        L(fx + "_HEAL_COUNTERS before[" + V14HealText(h0) + "] after[" + hAfter + "] delta[" + V14HealDelta(h0, h1) + "] initial[" + V14HealText(hInit) + "] afterDeploy[" + V14HealText(hDep) + "] (独立诊断：不进 buffed/applied)");
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: ASH56 真手牌自然出牌返回 " + code + "（期望0）");
        if (!statsOk || !residueExcluded) E(fx + "_NOT_HIT_EC18_EFFECT: 期望 EC18 Attack2→3、Ranged2→3（各仅+1）、Armour0不变、Health2/3→3/3（实际回1）、MaxHealth仍3（row1 残留 buff 若误读会多攻/抬上限）；实际[" + V14Snap(u) + "]");
        if (!othersSame) E(fx + "_NOT_HIT_BYSTANDER_OR_WARLORDS: 旁观友方/敌方 SW5 与双方督军应逐字不变；实际见 _AFTER_PLAY_STATE");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+2 buffed+1 applied0 stunned0 declined0 drift0；实际 delta[" + Gof72UiAtomDelta(c0, c1) + "]");
        if (!healDeltaOk) E(fx + "_NOT_HIT_HEAL_COUNTERS: 期望独立 Heal 计数 delta healCalls+1 healedActual+1；实际[" + V14HealDelta(h0, h1) + "] after[" + hAfter + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v14 纯 AddStats+HealUnit 0 RNG；期望 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望 AddStats.step0(Attack2→3 Ranged2→3 Health2/3→2/3)+Heal.step1(实际治疗=1)+summary(buffHits=1 healHits=1) 共3条、无未生效；实际见 atomEventsAfterPlay");
        bool endOk = false; string cEnd = cAfter; string hEnd = hAfter; string carEnd = V14Snap(u);
        if (ctx.Active == me && !ctx.IsOver)
        {
            int evEnd = ctx.Events.Count;
            V7FinishOwnTurn(drv);
            Gof72UiAtom cE = Gof72UiAtomNow(); V14HealCounter hE = V14HealNow(); cEnd = Gof72UiAtomText(cE); hEnd = V14HealText(hE); carEnd = V14Snap(u);
            bool kept = u.IsAlive && u.Attack == 3 && u.RangedAttack == 3 && u.Armor == 0 && u.Health == 3 && u.MaxHealth == 3;
            bool frozen = Gof72UiAtomZeroDelta(c1, cE) && V14HealDeltaOk(h1, hE, 0, 0) && AtomEngineEvents(ctx, evEnd).IndexOf("原子引擎[", StringComparison.Ordinal) < 0;
            endOk = kept && frozen;
            L(fx + "_AFTER_ENDTURN carrierEC18[" + carEnd + "] active=" + ctx.Active + " turn=" + ctx.Turn + " permanentStatsKept=" + kept + " countersHealFrozen=" + frozen + " counters[" + cEnd + "] heal[" + hEnd + "]");
            if (!endOk) E(fx + "_NOT_HIT_ENDTURN_KEPT: EndTurn 后 EC18 应仍 Attack3/Ranged3/Armour0/Health3/Max3 且标准/Heal 计数不增无新Atom日志；实际[" + carEnd + "] " + cEnd + " " + hEnd);
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " tactic=" + tacticId + " tacticName=" + (tac.Name ?? "?") + " cost=" + def.Cost + " tacticCost=" + tac.Cost + " targeted=" + def.Targeted + " carrierSlot=" + ecSlot + " targetSlot=" + ecSlot
            + " expectedExec=1 expectedSteps=2 expectedBuffed=1 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedHealCalls=1 expectedHealedActual=1 playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + hand0 + "→" + handAfter
            + " beforeWoundedAtk=" + atkBefore + " beforeWoundedRng=" + rngAtkBefore + " beforeWoundedHp=" + hpWounded + "/" + mhBefore + " afterAtk=" + u.Attack + " afterRng=" + u.RangedAttack + " afterArmour=" + u.Armor + " afterHp=" + u.Health + "/" + u.MaxHealth + " hpFullBeforeWound=" + fullHp
            + " statsOk=" + statsOk + " residueNotApplied=" + residueExcluded + " othersSame=" + othersSame + " deltaOk=" + deltaOk + " healDeltaOk=" + healDeltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk + " endTurnKeptOk=" + endOk
            + " healCallsAfter=" + h1.Calls + " healedActualAfter=" + h1.Actual + " healCallsDelta=" + (h1.Calls - h0.Calls) + " healedActualDelta=" + (h1.Actual - h0.Actual)
            + " deltaAfterPlay[" + Gof72UiAtomDelta(c0, c1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + Gof72UiAtomText(cInit) + "] countersAfterEndTurn[" + cEnd + "] countersAfterPlay[" + cAfter + "] healCountersInitial[" + V14HealText(hInit) + "] healCountersAfterDeploy[" + V14HealText(hDep) + "] healCountersAfterPlay[" + hAfter + "] healCountersAfterEndTurn[" + hEnd + "]"
            + " carrierAfterDeploy[" + carDepSnap + "] carrierAfterFixtureWound[" + carWounded + "] carrierAfterEndTurn[" + carEnd + "] NOTE=v14_EC18_real_hand_real_tactic_ASH56_Stimulation710_onlyFixturePrep_Health2of3; friendlyAndEnemyBystandersAreInjectedRealSW5");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V14HealText(V14HealNow()));
    }

    // ── ATOM_V14_EC24：EC24 真部署（3费）→ 测试预备清两禁攻布尔（类比 GSC32）→ 真 Melee 攻击注入的真敌方 TAU13 → Cruelty720 → AddStats→AddTrait460(flank) ─────────────
    static IEnumerator RunAtomV14Ec24(BattleDriver drv)
    {
        string fx = "ATOM_V14_EC24"; string cardId = "EC24"; string targetId = "TAU13";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tgtDef = FindCard(targetId);
        if (def == null || tgtDef == null) { E(fx + ": CardDatabase 缺少真卡 EC24/TAU13 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " attack=" + def.Attack + " ranged=" + def.RangedAttack + " health=" + def.Health + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V14Plan(def));
        L(fx + " targetDef: id=" + tgtDef.Id + " name=" + tgtDef.Name + " cost=" + tgtDef.Cost + " attack=" + tgtDef.Attack + " ranged=" + tgtDef.RangedAttack + " health=" + tgtDef.Health + " armourFromPool=" + tgtDef.ArmourFromPool + " desc=" + (tgtDef.Desc ?? "") + " (攻0/血5/无甲/非飞行地面部队，真敌方部队见证；吃EC24 Melee 3点伤后存活且反击攻0)");
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        Gof72UiAtom cInit = Gof72UiAtomNow(); V14HealCounter hInit = V14HealNow();
        L(fx + " setup: clearedMinions=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " countersInitial[" + Gof72UiAtomText(cInit) + "] " + V14HealText(hInit));
        L(fx + " boardBaseline:" + V7Board(ctx));
        var vCar = new V7Unit { Id = cardId }; int eDep0 = ctx.Players[me].Energy, hDep0 = ctx.Players[me].Hand.Count;
        yield return V12PlayUnit(drv, fx, "CarrierEC24", cardId, vCar);
        if (vCar.U == null || vCar.Slot < 0) { E(fx + ": EC24 真手牌部署失败 ⇒ 如实中止"); yield break; }
        var u = vCar.U; int carSlot = SlotOf(ctx, me, u);
        Gof72UiAtom cDep = Gof72UiAtomNow(); V14HealCounter hDep = V14HealNow(); int eAfterDep = ctx.Players[me].Energy, hAfterDep = ctx.Players[me].Hand.Count;
        bool deployStats = u.IsAlive && u.Attack == 3 && u.RangedAttack == 0 && u.Armor == 0 && u.Health == 2 && u.MaxHealth == 2 && u.Has("cruelty") && u.KwValue("flank") == 0 && V12Tmp(u) == 0 && V13RecCount(u, "flank", 0) == 0;
        bool deployOk = vCar.Code == RuleCodes.OK && carSlot >= 0 && carSlot != BoardSpec.WarlordSlot && def.Cost == 3 && eAfterDep == eDep0 - 3 && deployStats && Gof72UiAtomZeroDelta(cInit, cDep) && V14HealDeltaOk(hInit, hDep, 0, 0);
        L(fx + "_AFTER_DEPLOY playCode=" + vCar.Code + " landedSlot=" + carSlot + " cost=" + def.Cost + " energy=" + eDep0 + "→" + eAfterDep + " handCount=" + hDep0 + "→" + hAfterDep + " carrier[" + V14Snap(u) + "] deployOk=" + deployOk + " counters[" + Gof72UiAtomText(cDep) + "] " + V14HealText(hDep));
        if (!deployOk) E(fx + "_NOT_HIT_DEPLOY_BASELINE: 期望 EC24 真手牌部署成功扣3费落非督军格、base atk3/rng0/arm0/hp2/2、有 cruelty、flank0、无 Temp/记录、部署零计数；实际 code=" + vCar.Code + " slot=" + carSlot + " energy=" + eDep0 + "→" + eAfterDep + " [" + V14Snap(u) + "]");
        if (ctx.IsOver || ctx.Active != me || !u.IsAlive) { E(fx + ": after EC24 deploy turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " alive=" + u.IsAlive + " ⇒ 如实中止"); yield break; }
        int targetSlot = BoardSpec.WarlordSlot + 2;
        var vTgt = V11InjectEnemyUnit(ctx, foe, targetSlot, tgtDef);
        if (vTgt == null) { E(fx + ": 敌方见证 " + targetId + " 注入失败 slot=" + targetSlot + " ⇒ 如实中止"); yield break; }
        int tHp0 = vTgt.Health, tMax0 = vTgt.MaxHealth, tAtk0 = vTgt.Attack;
        bool targetBaseOk = vTgt.IsAlive && tAtk0 == 0 && tHp0 >= 4 && V12Tmp(vTgt) == 0;
        string tgtBefore = V14Snap(vTgt), carBefore = V14Snap(u), hero0 = V14Snap(wMy), heroFoe0 = V14Snap(wFoe);
        L(fx + "_INJECTED_TARGET_UNIT slot=" + targetSlot + " enemySeat=" + foe + " [" + tgtBefore + "] targetBaseOk=" + targetBaseOk + " (真 CardDatabase " + targetId + "，仅测试注入不走敌方出牌)");
        if (!targetBaseOk) { E(fx + "_NOT_HIT_TARGET_BASELINE: 期望注入敌方见证 TAU13 存活、攻0、血>=4(实测应5) 无 TempBuff；实际[" + tgtBefore + "]"); yield break; }
        // 测试预备（仅夹具，非自然可达，对照 GSC32/RaiseEnergy）：新部署同时置 Exhausted 与 CannotAttackThisTurn；只清这两个禁攻布尔。
        // SummonSickness 保留不清；按 GSC32 实测只打敌方部队（targetSlotOverride）即可合法出手，打敌方督军会被 ErrCantAttackFlank27 拒。真实玩家须自然过一轮。
        bool wasExh = u.Exhausted, wasCannot = u.CannotAttackThisTurn;
        u.Exhausted = false; u.CannotAttackThisTurn = false; RuleCore.PumpActionQueues(ctx);
        L(fx + "_FIXTURE_PREREQ carrierSlot=" + carSlot + " wasExhausted=" + wasExh + " wasCannotAttackThisTurn=" + wasCannot + " → clearedBoth=true carrier[" + V14Snap(u) + "] NOTE=only_fixture_preparation_same_as_GSC32; newDeploySummonSickness_kept; targetIsEnemyUnitNotWarlord");
        int carSlotNow = SlotOf(ctx, me, u);
        if (ctx.IsOver || ctx.Active != me || !u.IsAlive || carSlotNow < 0) { E(fx + "_NOT_HIT_WITNESS_GONE_BEFORE_ATTACK: carrierAlive=" + u.IsAlive + " slot=" + carSlotNow + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 如实中止"); yield break; }
        int atkBase = u.Attack, rBase = u.RangedAttack, armBase = u.Armor, hpBase = u.Health, mhBase = u.MaxHealth, tmpBase = V12Tmp(u);
        Gof72UiAtom c0 = Gof72UiAtomNow(); V14HealCounter h0 = V14HealNow(); int rng0 = ctx.RandomNumbersIndex; int wFoeHp0 = wFoe.Health, wMyHp0 = wMy.Health;
        L(fx + " preAttack: expectedExec=1 expectedSteps=2 expectedBuffed=2 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedHealDelta=0/0 carrier[atk" + atkBase + " rng" + rBase + " arm" + armBase + " hp" + hpBase + "/" + mhBase + " flank" + u.KwValue("flank") + " tmp" + tmpBase + "] target[" + V14Snap(vTgt) + "] rng=" + rng0 + " counters[" + Gof72UiAtomText(c0) + "] " + V14HealText(h0));
        var atk = new V12AtkInfo();
        yield return V12DoAttack(drv, fx, "CRUELTY_MELEE_TRIGGER", carSlotNow, false, atk, targetSlot);
        Gof72UiAtom c1 = Gof72UiAtomNow(); V14HealCounter h1 = V14HealNow(); int rng1 = ctx.RandomNumbersIndex;
        string atomCast = atk.AtomEvents;
        bool kindOk = atk.Code == RuleCodes.OK && atk.Kind == AttackKind.Melee && atk.KindOk && !atk.FallbackRanged;
        bool carrierOk = u.IsAlive && u.Attack == atkBase + 1 && u.Attack == 4 && u.RangedAttack == rBase && u.RangedAttack == 0 && u.Armor == armBase && u.Armor == 0 && u.Health == hpBase && u.Health == 2 && u.MaxHealth == mhBase && u.MaxHealth == 2 && u.KwValue("flank") == 1 && V12Tmp(u) == 0;
        bool onlyOnceNotTwice = u.Attack == 4 && u.Attack != atkBase + 2 && u.MaxHealth == mhBase && u.Health == hpBase;
        bool recOk = V13RecCount(u, "flank", 0) == 1 && V13RecOk(u, "flank", 0, 1) && V13RecCount(u, "flank", 1) == 0 && V12Tmp(u) == 0;
        bool targetHurtOk = vTgt.IsAlive && atk.HpBefore == tHp0 && atk.HpAfter == tHp0 - 3 && vTgt.Health == tHp0 - 3 && vTgt.Health < tHp0 && vTgt.MaxHealth == tMax0;
        bool warlordsOk = wMy.IsAlive && wMy.Health == wMyHp0 && wFoe.IsAlive && wFoe.Health == wFoeHp0 && String.Equals(V14Snap(wMy), hero0, StringComparison.Ordinal) && String.Equals(V14Snap(wFoe), heroFoe0, StringComparison.Ordinal);
        bool deltaOk = V13AtomDeltaOk(c0, c1, 1, 2, 2, 0); bool healDeltaOk = V14HealDeltaOk(h0, h1, 0, 0); bool rngSame = rng1 == rng0;
        bool atomTextOk = atomCast.IndexOf("原子引擎[AddStats]·EC24·cruelty·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ca40 buffSelf 永久 addStats melee+1 ranged+0 armour+0 health+0（fold=1）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("Attack 3→4 RangedAttack 0→0 Armour 0→0 Health 2/2→2/2", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("原子引擎[AddTrait]·EC24·cruelty·step1", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("trait=460(flank) tv=0 到期=永久（休眠 melee+1 只入闸/投影，不施加）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("Attack 4→4 RangedAttack 0→0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("Has(flank)=True", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("原子引擎[AddStats+AddTrait]·EC24·cruelty：v14 EC 两步按 truth 行序结算完成（buffHits=2 healHits=0，实际治疗=", StringComparison.Ordinal) >= 0
            && V13Occurrences(atomCast, "原子引擎[") == 3 && atomCast.IndexOf("✗未生效", StringComparison.Ordinal) < 0;
        bool afterOk = kindOk && carrierOk && onlyOnceNotTwice && recOk && targetHurtOk && warlordsOk && rngSame && deltaOk && healDeltaOk && atomTextOk;
        string cAfter = Gof72UiAtomText(c1); string hAfter = V14HealText(h1); string carAfter = V14Snap(u); string tgtAfter = V14Snap(vTgt); int hpAfterPlay = u.Health;   // 攻击后真实生命（之后 EndTurn 段有仅夹具存活预备，不改写此读数）
        L(fx + "_AFTER_PLAY playCode=" + atk.Code + " attackKind=" + atk.Kind + " kindOk=" + kindOk + " fallbackRanged=" + atk.FallbackRanged + " expectedExec=1 expectedSteps=2 expectedBuffed=2 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedHealDelta=0"
            + " attack=" + atkBase + "→" + u.Attack + " (onlyOnceNotTwice=" + onlyOnceNotTwice + ") ranged=" + rBase + "→" + u.RangedAttack + " armour=" + armBase + "→" + u.Armor + " health=" + hpBase + "/" + mhBase + "→" + u.Health + "/" + u.MaxHealth + " flank=" + u.KwValue("flank") + " tempBuffs=" + V12Tmp(u) + " recFlank0=" + V13RecCount(u, "flank", 0) + " recOk=" + recOk
            + " carrierOk=" + carrierOk + " target=" + targetId + " hp=" + tHp0 + "/" + tMax0 + "→" + vTgt.Health + "/" + vTgt.MaxHealth + " atkInfoHp=" + atk.HpBefore + "→" + atk.HpAfter + " targetAlive=" + vTgt.IsAlive + " targetHurtOk=" + targetHurtOk + " warlordsOk=" + warlordsOk
            + " deltaOk=" + deltaOk + " delta[" + Gof72UiAtomDelta(c0, c1) + "] healDeltaOk=" + healDeltaOk + " healDelta[" + V14HealDelta(h0, h1) + "] rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterOk=" + afterOk
            + " countersBefore[" + Gof72UiAtomText(c0) + "] countersAfter[" + cAfter + "] healBefore[" + V14HealText(h0) + "] healAfter[" + hAfter + "]");
        L(fx + "_AFTER_PLAY_STATE carrierEC24[" + carAfter + "] targetTAU13_enemySlot" + targetSlot + "[" + tgtAfter + "] myWarlord[" + V14Snap(wMy) + "] foeWarlord[" + V14Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        L(fx + "_HEAL_COUNTERS before[" + V14HealText(h0) + "] after[" + hAfter + "] delta[" + V14HealDelta(h0, h1) + "] (EC24无Heal步骤 expect +0/+0)");
        if (!kindOk) E(fx + "_NOT_HIT_ATTACK: 期望 EC24 真近战出手成功 code=0 kind=Melee 非fallback；实际 code=" + atk.Code + " kind=" + atk.Kind + " selector=" + atk.HasMelee + "/" + atk.HasRanged);
        if (!carrierOk || !onlyOnceNotTwice) E(fx + "_NOT_HIT_EC24_EFFECT: 期望 Attack3→4 仅+1（禁+2）、Ranged0/Armour0/Health2/Max2不动、flank=1永久且无TempBuff；实际[" + carAfter + "]");
        if (!recOk) E(fx + "_NOT_HIT_FLANK_RECORD: 期望恰好1条 flank timing0 StructuredW2 记录 value=1、无 timing1、无 TempBuff；实际[" + carAfter + "]");
        if (!targetHurtOk) E(fx + "_NOT_HIT_TARGET_DAMAGE: 期望真 Melee 让敌方见证 TAU13 存活掉3血（" + tHp0 + "→" + (tHp0 - 3) + "）；实际 alive=" + vTgt.IsAlive + " hp=" + vTgt.Health + "/" + vTgt.MaxHealth + " atkInfo=" + atk.HpBefore + "→" + atk.HpAfter);
        if (!warlordsOk) E(fx + "_NOT_HIT_WARLORDS_CHANGED: 双方督军应逐字不变；实际见 _AFTER_PLAY_STATE");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+2 buffed+2 applied0 stunned0 declined0 drift0；实际 delta[" + Gof72UiAtomDelta(c0, c1) + "]");
        if (!healDeltaOk) E(fx + "_NOT_HIT_HEAL_COUNTERS: EC24 无 Heal 步骤，healCalls/healedActual 应 +0/+0；实际[" + V14HealDelta(h0, h1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v14 Cruelty 原子部分 0 RNG；期望围原子 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望 AddStats.step0(Attack3→4)+AddTrait.step1(flank460 tv0 permanent 休眠melee+1不施加 Attack4→4 Hasflank=True)+summary(buffHits=2 healHits=0) 共3条；实际见 atomEventsAfterPlay");
        bool endOk = false; string cEnd = cAfter; string hEnd = hAfter; string carEnd = carAfter; string tgtEnd = tgtAfter;
        if (ctx.Active == me && !ctx.IsOver)
        {
            int evEnd = ctx.Events.Count;
            // 测试预备（仅夹具，不改产品）：真 SimulateEndTurn 立即进入对手回合开始；本场敌方督军 Grukk Face-Rippa 的回合开始 Talent「deal 2 damage to all enemies」会把 2 血的 EC24 直接打死（首跑 _AFTER_ENDTURN hp=0/2 alive=0，属对手回合开始的环境伤害，不是 flank/Attack 失效）。为读「过回合边界后永久 flank/Attack 是否保留」，只在此处把 EC24 当前生命抬到 MaxHealth+8=10 让它扛过这 2 点；不改攻/甲/flank/记录/上限，不改产品，afterPlay 读数在抬血前已采集。
            int hpBeforeEndPrep = u.Health; u.Health = u.MaxHealth + 8;
            L(fx + "_FIXTURE_ENDTURN_SURVIVAL_PREP hpBefore=" + hpBeforeEndPrep + " → " + u.Health + " MaxHealth=" + u.MaxHealth + " unchanged NOTE=only_Health_boost_fixture_prep_to_survive_opponentTurnStart_talent_deal2_to_all_enemies; reads_afterPlay_were_taken_before_this");
            V7FinishOwnTurn(drv);
            Gof72UiAtom cE = Gof72UiAtomNow(); V14HealCounter hE = V14HealNow(); cEnd = Gof72UiAtomText(cE); hEnd = V14HealText(hE); carEnd = V14Snap(u); tgtEnd = V14Snap(vTgt);
            bool kept = u.IsAlive && u.Attack == 4 && u.RangedAttack == 0 && u.Armor == 0 && u.MaxHealth == 2 && u.KwValue("flank") == 1 && V12Tmp(u) == 0 && V13RecCount(u, "flank", 0) == 1 && V13RecOk(u, "flank", 0, 1);
            bool frozen = Gof72UiAtomZeroDelta(c1, cE) && V14HealDeltaOk(h1, hE, 0, 0) && AtomEngineEvents(ctx, evEnd).IndexOf("原子引擎[", StringComparison.Ordinal) < 0;
            endOk = kept && frozen;
            L(fx + "_AFTER_ENDTURN carrierEC24[" + carEnd + "] targetTAU13[" + tgtEnd + "] active=" + ctx.Active + " turn=" + ctx.Turn + " attack4Flank1PermanentKept=" + kept + " countersHealFrozen=" + frozen + " counters[" + cEnd + "] heal[" + hEnd + "]");
            if (!endOk) E(fx + "_NOT_HIT_ENDTURN_KEPT: EndTurn(入对手回合开始) 后 EC24 应仍存活且 Attack4/Ranged0/Armour0/Max2/flank1/记录1条value1/Temp0（生命仅夹具预备抬到10以存活）且标准与Heal计数不增无新Atom日志；实际[" + carEnd + "] " + cEnd + " " + hEnd);
        }
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " carrierSlot=" + carSlotNow + " targetCard=" + targetId + " targetName=" + (tgtDef.Name ?? "?") + " targetSlot=" + targetSlot + " attackCode=" + atk.Code + " attackKind=" + atk.Kind + " fallbackRanged=" + atk.FallbackRanged
            + " expectedExec=1 expectedSteps=2 expectedBuffed=2 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedHealCalls=0 expectedHealedActual=0 energyAtDeploy=" + eDep0 + "→" + eAfterDep + " costPaid=" + (eDep0 - eAfterDep)
            + " attackBefore=" + atkBase + " attackAfter=" + u.Attack + " onlyPlusOneNotPlusTwo=" + onlyOnceNotTwice + " rangedBefore=" + rBase + " rangedAfter=" + u.RangedAttack + " armourBefore=" + armBase + " armourAfter=" + u.Armor + " healthBefore=" + hpBase + "/" + mhBase + " healthAfter=" + hpAfterPlay + "/" + mhBase
            + " flankBefore=0 flankAfter=" + u.KwValue("flank") + " recFlankTiming0=" + V13RecCount(u, "flank", 0) + " recOkValue1=" + V13RecOk(u, "flank", 0, 1) + " tempBuffsAfter=" + V12Tmp(u) + " targetHpBefore=" + tHp0 + " targetHpAfter=" + vTgt.Health + " targetAlive=" + vTgt.IsAlive + " targetHurtOk=" + targetHurtOk
            + " carrierOk=" + carrierOk + " recOk=" + recOk + " warlordsOk=" + warlordsOk + " deltaOk=" + deltaOk + " healDeltaOk=" + healDeltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk + " endTurnKeptOk=" + endOk
            + " healCallsAfter=" + h1.Calls + " healedActualAfter=" + h1.Actual + " healCallsDelta=" + (h1.Calls - h0.Calls) + " healedActualDelta=" + (h1.Actual - h0.Actual)
            + " deltaAfterPlay[" + Gof72UiAtomDelta(c0, c1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + Gof72UiAtomText(cInit) + "] countersAfterEndTurn[" + cEnd + "] countersAfterPlay[" + cAfter + "] healCountersInitial[" + V14HealText(hInit) + "] healCountersAfterDeploy[" + V14HealText(hDep) + "] healCountersAfterPlay[" + hAfter + "] healCountersAfterEndTurn[" + hEnd + "]"
            + " carrierAfterDeploy[" + carBefore + "] carrierAfterPlay[" + carAfter + "] carrierAfterEndTurn[" + carEnd + "] targetAfterPlay[" + tgtAfter + "] NOTE=v14_EC24_real_hand_deploy_real_DeclareAttack_enemyRealUnitTAU13_onlyFixturePrep_clearExhaustedAndCannotAttackThisTurn_like_GSC32; endTurnSection_adds_only_Health_boost_to_survive_opponentTurnStart_talent_deal2_after_afterPlay_readings; targetIsInjectedRealCardDef; dormantBt3MeleeNotApplied");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V14HealText(V14HealNow()));
    }

    // ═══════════════════════════════════════════════════════════════════════════════
    //  会话500 · W4 v15 · 原子引擎 lane `heal_fixed` 真 Player 定向 L2 夹具（2 场景）
    //  · 产品（已冻结，本夹具只读）：StructuredAbility_AtomEngine.cs v15；公开 ForTest：StructuredAtomOwnsHealFixedForTest /
    //    StructuredAtomHealFixedSnapshotForTest / StructuredAtomHealFixedCallsForTest / StructuredAtomHealFixedActualForTest + 既有 Gof72UiAtomNow / AtomCounters / AtomEngineEvents / V6Snap。
    //    ⛔ 不直调 TryExecute*ForTest、不写假日志/假计数、不改产品。只读 ctx.Events/ActionLog/Tally 与 drv 自检只读属性。
    //  · ATOM_V15_GOF18：可见 Goff 部队 GOF18 Painboy Sniklaw（raw 费5 · 6/3/6/0 Infantry · 静态 rally/talent · targeted=1 · 隐藏前无）。
    //    真手牌前置 V6PlayUnit 真出 ASH62 Dire Avenger（被治疗目标）+ SW5 Hunting Wolf（旁观）；测试预备仅把 ASH62 当前 Health 直设 1（1/4，模拟已受伤；不造伤害/事件/RNG）。
    //    AddToHand(GOF18) → drv.RefreshAll() → Gof72UiFindView → drv.SimulateCardDroppedForTest(view, 首个空槽) → 产品 TryBeginPlayTargetPick 进等目标态（未扣费/仍在手/零计数/池含 ASH62）→
    //    drv.SimulatePlayTargetPickForTest(me, ASH62实际槽) → ResolvePlayTargetByUnit/BeginPlay/DoPlay/PlayCard(chosen) → 真部署扣5费 → PlayCardCore 对单位自身发 Rally → AtomEngine v15 HealUnit。
    //    期望：energy e0→e0−5、手牌−1、载体落场 6/3/0/6/6 静态 rally 无 Temp/无 TraitEffects；ASH62 1/4→4/4（声明治3 实得3，MaxHealth不变，攻/远/甲不变）；
    //    SW5/双方督军/敌方盘面不变；同行休眠 summon=Sawbonez(b4d6…) 不召唤（己方单位数仅+1载体、无该 id、无额外手牌）；RNG不变；
    //    delta exec+1 steps+1 buffed+0 applied+0 stunned+0 declined+0 drift+0；healFixedCalls+1 healedActual+3；v14 EC 两计数 delta0；EvtKind.Heal 恰1条 Amt3 + Tally.HealDoneOf(me)+3；
    //    atomEvents 恰2条：`原子引擎[Heal]·GOF18·rally·step0…ca20 doHeal 固定治疗 3 · ta30_chosen 点定 Dire Avenger…实际治疗=3…healCalls=… healed=…` + 汇总 `原子引擎[Heal]·GOF18·rally：v15 固定治疗结算完成 1 步（healHits=1，实际治疗=…）`。
    //  · ATOM_V15_QUAIL：隐藏 EmperorsChildren 战术 Quail `6e6d14006d8e9514b83a6c99e572081c`（真 CardDatabase CardDef；0 费 · CombatElixir spellType260 · targeted=1 · ctx50；隐藏注入不代表正常获取）。
    //    同样真 V6PlayUnit ASH62 + SW5 后夹具预备仅设 ASH62 Health=1（1/4）；V10OldParse/poolDiagnostic 只读记录旧正文解析与池（v15 认领不依赖它；本路径不走 UI 两段式）。
    //    AddToHand(隐藏真 CardDef) → 取 engineHandIdx=ctx.Players[me].Hand.IndexOf(inst) → 直接 drv.SimulatePlay(engineHandIdx, ASH62实际槽)（v13 隐藏点定战术 Flickerjump 同路；⛔ 非 RefreshAll/SimulateCardDroppedForTest/AwaitingPlayTarget/pick）→ PlayCard(chosen)→PlayTacticCore→原子正文→Atom v15 HealUnit。
    //    Player 实测旧两段式拖到空槽会落非单位「松手即结算」快捷路、指针命中己方督军 ⇒ awaiting=False 且旧正文治疗督军；故本场景只作 directSimulatePlay=1 twoStagePick=0 的引擎层定向证据，不再使用 ENTER_WAIT 失败标签。
    //    期望：0费能量 e0→e0；手牌−1进弃牌；不占槽（己方单位数不变、无 Quail 单位）；ASH62 1/4→3/4（实得2，MaxHealth/攻/远/甲不变）；SW5/双督军/敌方盘面不变；RNG不变；
    //    delta exec+1 steps+1 buffed+0 applied+0 stunned+0 declined+0 drift+0；healFixedCalls+1 healedActual+2；v14 EC 两计数 delta0；EvtKind.Heal 恰1条 Amt2 + Tally+2；
    //    atomEvents 恰2条：`原子引擎[Heal]·6e6d…·step0…ca20 doHeal 固定治疗 2 · ta30_chosen 点定 Dire Avenger…实际治疗=2` + `原子引擎[Heal]·6e6d…·tactic：v15 固定治疗结算完成 1 步（healHits=1，实际治疗=…）`。
    //  · 失败诊断：全用 `E(fx+"_NOT_HIT_*")` 如实落日志并中止；不伪造读数。隐藏卡/受伤直设均为夹具预备，不是产品功能/不是验收；未设 WF_AUTODRIVE_TEST_FIXTURE 零影响。
    // ═══════════════════════════════════════════════════════════════════════════════
    sealed class V15Atom
    {
        public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift, HealCalls, HealedActual, EcCalls, EcActual;
    }

    static V15Atom V15AtomNow()
    {
        return new V15Atom
        {
            Exec = RuleCore.StructuredAtomExecutionsForTest, Applied = RuleCore.StructuredAtomAppliedForTest,
            Stunned = RuleCore.StructuredAtomStunnedForTest, Buffed = RuleCore.StructuredAtomBuffedForTest,
            Steps = RuleCore.StructuredAtomStepsForTest, Declined = RuleCore.StructuredAtomDeclinedForTest,
            Drift = RuleCore.StructuredAtomDriftRejectsForTest,
            HealCalls = RuleCore.StructuredAtomHealFixedCallsForTest, HealedActual = RuleCore.StructuredAtomHealFixedActualForTest,
            EcCalls = RuleCore.StructuredAtomEcHealCallsForTest, EcActual = RuleCore.StructuredAtomEcHealActualForTest,
        };
    }

    static string V15AtomText(V15Atom c)
    {
        if (c == null) return "null";
        return "executions=" + c.Exec + " applied=" + c.Applied + " stunned=" + c.Stunned + " buffed=" + c.Buffed + " steps=" + c.Steps
             + " declined=" + c.Declined + " drift=" + c.Drift + " healFixedCalls=" + c.HealCalls + " healedActual=" + c.HealedActual
             + " ecHealCalls=" + c.EcCalls + " ecHealedActual=" + c.EcActual;
    }

    static string V15AtomDelta(V15Atom b, V15Atom a)
    {
        if (b == null || a == null) return "null";
        return "exec" + Gof72UiSigned(a.Exec - b.Exec) + " applied" + Gof72UiSigned(a.Applied - b.Applied) + " stunned" + Gof72UiSigned(a.Stunned - b.Stunned)
             + " buffed" + Gof72UiSigned(a.Buffed - b.Buffed) + " steps" + Gof72UiSigned(a.Steps - b.Steps) + " declined" + Gof72UiSigned(a.Declined - b.Declined)
             + " drift" + Gof72UiSigned(a.Drift - b.Drift) + " healFixedCalls" + Gof72UiSigned(a.HealCalls - b.HealCalls) + " healedActual" + Gof72UiSigned(a.HealedActual - b.HealedActual)
             + " ecHealCalls" + Gof72UiSigned(a.EcCalls - b.EcCalls) + " ecHealedActual" + Gof72UiSigned(a.EcActual - b.EcActual);
    }

    /// <summary>v15 期望增量：exec/steps/declined/healFixedCalls/healedActual 照给；buffed/applied/stunned/drift 与 v14 EC 两计数增量恒 0。</summary>
    static bool V15AtomDeltaOk(V15Atom b, V15Atom a, int expectedExec, int expectedSteps, int expectedDeclined, int expectedHealCalls, int expectedHealedActual)
    {
        if (b == null || a == null) return false;
        return a.Exec - b.Exec == expectedExec && a.Steps - b.Steps == expectedSteps && a.Declined - b.Declined == expectedDeclined
            && a.HealCalls - b.HealCalls == expectedHealCalls && a.HealedActual - b.HealedActual == expectedHealedActual
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Buffed - b.Buffed == 0 && a.Drift - b.Drift == 0
            && a.EcCalls - b.EcCalls == 0 && a.EcActual - b.EcActual == 0;
    }

    static bool V15AtomFrozen(V15Atom b, V15Atom a) { return V15AtomDeltaOk(b, a, 0, 0, 0, 0, 0); }

    static string V15Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var snaps = RuleCore.StructuredAtomHealFixedSnapshotForTest(c);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null"
            : "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
              + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0])
              + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0]) + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]);
        return "ownsHealFixed=" + RuleCore.StructuredAtomOwnsHealFixedForTest(c) + " keywordForCard=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null")
             + " genericSnapshots=" + RuleCore.StructuredAtomSnapshotForTest(c).Length + " snapshots=" + (snaps != null ? snaps.Length : -1)
             + " cardType=" + c.CardType + " targeted=" + c.Targeted + " spellType=" + c.SpellType + " snapshot=[" + plan + "]";
    }

    static int V15HealEventCount(BattleContext ctx, int fromActionLog)
    {
        if (ctx == null || ctx.ActionLog == null) return 0;
        int n = 0;
        for (int i = Math.Max(0, fromActionLog); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n++; }
        return n;
    }

    static int V15HealEventAmount(BattleContext ctx, int fromActionLog)
    {
        if (ctx == null || ctx.ActionLog == null) return 0;
        int n = 0;
        for (int i = Math.Max(0, fromActionLog); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n += e.Amount; }
        return n;
    }

    static int V15UnitCount(BattleContext ctx, int seat)
    {
        if (ctx == null || ctx.Players == null || seat < 0 || seat > 1) return -1;
        int n = 0;
        for (int s = 0; s < BoardSpec.Size; s++) if (ctx.Players[seat].Board[s] != null) n++;
        return n;
    }

    // ── ATOM_V15_GOF18：可见 targeted=1 单位 Rally，真两段式点定受伤友方 ASH62 → HealUnit 3（1/4→4/4）──────────────
    static IEnumerator RunAtomV15Gof18(BattleDriver drv)
    {
        string fx = "ATOM_V15_GOF18"; string cardId = "GOF18"; string sawbonezId = "b4d6d186eb95a3f468013c5be649ee3b";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到 " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " subtype=" + (def.Subtype ?? "null") + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V15Plan(def));
        L(fx + " oldParseWholeDesc: " + V10OldParse(def) + " (只读诊断；单位 Rally 真实目标池由产品 PlayTargetPool→card.TriggerOps(Rally)/EffectText.Parse 决定)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cOpening = V15AtomText(V15AtomNow());
        L(fx + " countersOpening[" + cOpening + "] (expect all 0 in fresh process)");
        // ① 前置见证：真手牌 V6PlayUnit 真出真卡 ASH62（被治疗目标）+ SW5（旁观）；费用照常扣，只有这两张前置经 drv.SimulatePlay。
        var vTgt = new V7Unit { Id = "ASH62" }; var vBy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "FriendlyTargetASH62", "ASH62", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderSW5", "SW5", vBy);
        if (vBy.U == null || vBy.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        var target = vTgt.U; var bystander = vBy.U;
        int targetSlot = SlotOf(ctx, me, target);
        if (targetSlot < 0 || targetSlot == BoardSpec.WarlordSlot) { E(fx + ": ASH62 不在有效部队槽 slot=" + targetSlot + " ⇒ 中止"); yield break; }
        // ② 测试预备（仅夹具，不改产品）：直设 ASH62 当前 Health=1 模拟已受伤；不经过 Hurt、不加事件/临时状态、不耗 RNG。
        int hpBeforePrep = target.Health; int maxBefore = target.MaxHealth;
        target.Health = 1;
        L(fx + "_FIXTURE_PREP_HEALTH targetASH62 current Health " + hpBeforePrep + "/" + maxBefore + " → " + target.Health + "/" + maxBefore + " NOTE=fixture-only direct current-Health set to 1 for wounded-heal read; no product damage/events/triggers/RNG");
        if (!target.IsAlive || target.Health != 1) { E(fx + ": fixture prep Health=1 failed ⇒ 中止"); yield break; }
        string my0 = V6Snap(wMy), foe0 = V6Snap(wFoe), by0 = V6Snap(bystander), foeBoard0 = V6Seat(ctx, foe), tgtW0 = V6Snap(target);
        int atk0 = target.Attack, tgtRng0 = target.RangedAttack, arm0 = target.Armor;
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        V15Atom cBase = V15AtomNow();
        L(fx + " baselineWounded: targetSlot=" + targetSlot + " targetASH62[" + tgtW0 + "] bystanderSW5[" + by0 + "] myWarlord[" + my0 + "] foeWarlord[" + foe0 + "] foeBoard[" + foeBoard0 + "] ownUnits=" + ownUnitsBefore + " foeUnits=" + foeUnitsBefore + " counters[" + V15AtomText(cBase) + "]");
        // ③ 真手牌注入可见 GOF18 → RefreshAll → 手牌视图 → 产品两段式第一击：拖到空槽 → 进等点目标态。
        var inst = AddToHand(ctx, me, def);
        drv.RefreshAll();
        int viewIdx = Gof72UiFindView(drv, inst);
        CardView viewObj = viewIdx >= 0 ? drv.HandViewsForTest[viewIdx] : null;
        string views = Gof72UiViewSig(drv); int gofViews = Gof72UiCountViewsOfInst(drv, inst);
        V15Atom cInit = V15AtomNow();
        int eBeforeDrop = ctx.Players[me].Energy, hBeforeDrop = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex;
        int dropSlot = -1; for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot) continue; if (ctx.Players[me].Board[s] == null) { dropSlot = s; break; } }
        var poolPreview = drv.PlayTargetPoolForTest(def);
        bool poolPreviewHasTarget = poolPreview != null && poolPreview.Contains(target);
        L(fx + " playStage1: card=" + cardId + " engineHandIdx=" + ctx.Players[me].Hand.IndexOf(inst) + " handViewIdx=" + viewIdx + " viewExists=" + (viewObj != null) + " gofViewsForInst=" + gofViews + " handViews=" + views + " energyBefore=" + eBeforeDrop + " handCountBefore=" + hBeforeDrop + " dropRequestedSlot=" + dropSlot + " targetSlot=" + targetSlot + " rngBefore=" + rng0 + " counters[" + V15AtomText(cInit) + "] poolPreview=[" + Gof72UiPoolList(ctx, me, poolPreview) + "] poolPreviewHasTargetASH62=" + poolPreviewHasTarget);
        if (viewIdx < 0 || viewObj == null) { E(fx + "_NOT_HIT_NO_HAND_VIEW: AddToHand(GOF18)+drv.RefreshAll() 后手牌视图找不到该实例；views=" + views + " ⇒ 中止"); yield break; }
        if (dropSlot < 0) { E(fx + ": no empty own slot for GOF18 drop ⇒ 中止"); yield break; }
        int evWait = ctx.Events.Count;
        bool dropRet = drv.SimulateCardDroppedForTest(viewIdx, dropSlot);
        yield return new WaitForSeconds(0.3f);
        bool awaiting = drv.AwaitingPlayTarget;
        V15Atom cDrop = V15AtomNow();
        int eDrop = ctx.Players[me].Energy, hDrop = ctx.Players[me].Hand.Count;
        bool instStillInHand = Gof72UiInHand(ctx, me, inst);
        var pool = drv.PlayTargetPoolForTest(def);
        bool poolHasTarget = pool != null && pool.Contains(target), poolHasBystander = pool != null && pool.Contains(bystander);
        bool stage1Ok = dropRet && awaiting && eDrop == eBeforeDrop && hDrop == hBeforeDrop && instStillInHand && V15AtomFrozen(cInit, cDrop) && poolHasTarget;
        L(fx + "_WAITING_TARGET dropReturn=" + dropRet + " awaiting=" + awaiting + " energy=" + eBeforeDrop + "→" + eDrop + " handCount=" + hBeforeDrop + "→" + hDrop + " instStillInEngineHand=" + instStillInHand + " pool=[" + Gof72UiPoolList(ctx, me, pool) + "] poolHasTargetASH62=" + poolHasTarget + " poolHasBystanderSW5=" + poolHasBystander + " deltaAfterDrop[" + V15AtomDelta(cInit, cDrop) + "] stage1Ok=" + stage1Ok + " uiEvents=" + EventsSince(ctx, evWait));
        if (!dropRet || !awaiting) { E(fx + "_NOT_HIT_ENTER_WAIT: GOF18 targeted=1 单位真手牌拖落后未进等点目标态；dropReturn=" + dropRet + " awaiting=" + awaiting + " poolCount=" + (pool != null ? pool.Count : -1) + " oldParseWholeDesc={" + V10OldParse(def) + "} events=" + EventsSince(ctx, evWait) + " ⇒ 如实中止，不伪造读数"); yield break; }
        if (!stage1Ok) { E(fx + "_NOT_HIT_WAIT_MISMATCH: GOF18 等目标态应未扣费/仍在手/池含 ASH62/零计数零回血；实际 energy=" + eBeforeDrop + "→" + eDrop + " hand=" + hBeforeDrop + "→" + hDrop + " inHand=" + instStillInHand + " poolHasTarget=" + poolHasTarget + " delta[" + V15AtomDelta(cInit, cDrop) + "] ⇒ 中止"); yield break; }
        // ④ 产品两段式第二击：点定受伤友方 ASH62 的实际槽 → 真部署 + Rally(v15) → HealUnit。
        var beforePickUnits = new List<UnitState>(); for (int s = 0; s < BoardSpec.Size; s++) { var bu = ctx.Players[me].Board[s]; if (bu != null) beforePickUnits.Add(bu); }
        int evCast = ctx.Events.Count; int alCast = ctx.ActionLog.Count; int tally0 = ctx.Tally.HealDoneOf(me);
        V15Atom c0 = V15AtomNow(); int eBeforePick = ctx.Players[me].Energy, hBeforePick = ctx.Players[me].Hand.Count;
        L(fx + " playStage2: SimulatePlayTargetPickForTest(owner=" + me + ", slot=" + targetSlot + " → chosen=ASH62) energyBefore=" + eBeforePick + " handCount=" + hBeforePick + " rng=" + ctx.RandomNumbersIndex + " counters[" + V15AtomText(c0) + "]");
        bool pickRet = drv.SimulatePlayTargetPickForTest(me, targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        V15Atom c1 = V15AtomNow(); int rng1 = ctx.RandomNumbersIndex, eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        bool awaitAfter = drv.AwaitingPlayTarget;
        string atomCast = AtomEngineEvents(ctx, evCast);
        UnitState carrier = null; int carrierSlot = -1;
        for (int s = 0; s < BoardSpec.Size; s++) { var bu = ctx.Players[me].Board[s]; if (bu != null && bu.Card != null && bu.Card.Id == cardId && !beforePickUnits.Contains(bu)) { carrier = bu; carrierSlot = s; break; } }
        int actual = Math.Min(3, Math.Max(0, maxBefore - 1)); int expectHp = 1 + actual;
        bool landedOk = carrier != null && carrierSlot >= 0 && carrierSlot != BoardSpec.WarlordSlot && ReferenceEquals(ctx.Players[me].Board[carrierSlot], carrier);
        bool costOk = eAfter == eBeforePick - 5;
        bool handOk = hAfter == hBeforePick - 1 && !Gof72UiInHand(ctx, me, inst);
        bool targetHealed = actual == 3 && target.IsAlive && target.Health == expectHp && target.MaxHealth == maxBefore && target.Attack == atk0 && target.RangedAttack == tgtRng0 && target.Armor == arm0 && V12Tmp(target) == 0 && target.TraitEffects.Count == 0;
        bool othersSame = String.Equals(V6Snap(bystander), by0, StringComparison.Ordinal) && String.Equals(V6Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V6Snap(wFoe), foe0, StringComparison.Ordinal) && String.Equals(V6Seat(ctx, foe), foeBoard0, StringComparison.Ordinal);
        bool carrierOk = carrier != null && carrier.IsAlive && carrier.Card != null && carrier.Card.Id == cardId && carrier.Attack == 6 && carrier.RangedAttack == 3 && carrier.Armor == 0 && carrier.Health == 6 && carrier.MaxHealth == 6 && carrier.Has("rally") && V12Tmp(carrier) == 0 && carrier.TraitEffects.Count == 0;
        bool noSummon = V15UnitCount(ctx, me) == ownUnitsBefore + 1 && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, sawbonezId) == null && FindOnBoard(ctx, foe, sawbonezId) == null;
        bool deltaOk = V15AtomDeltaOk(c0, c1, 1, 1, 0, 1, 3); bool rngSame = rng1 == rng0;
        int healEv = V15HealEventCount(ctx, alCast), healAmt = V15HealEventAmount(ctx, alCast), tallyDelta = ctx.Tally.HealDoneOf(me) - tally0;
        bool healSignalOk = healEv == 1 && healAmt == 3 && tallyDelta == 3;
        string stepTag = "原子引擎[Heal]·GOF18·rally·step0";
        string sumTag = "原子引擎[Heal]·GOF18·rally：v15 固定治疗结算完成 1 步（healHits=1，实际治疗=" + c1.HealedActual + "）";
        bool atomTextOk = atomCast.IndexOf(stepTag, StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ca20 doHeal 固定治疗 3", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("ta30_chosen 点定 " + target.Name, StringComparison.Ordinal) >= 0 && atomCast.IndexOf("实际治疗=3", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("本lane累计 healCalls=" + c1.HealCalls + " healed=" + c1.HealedActual, StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(sumTag, StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "原子引擎[") == 2 && atomCast.IndexOf("Sawbonez", StringComparison.Ordinal) < 0;
        bool afterOk = pickRet && !awaitAfter && costOk && handOk && landedOk && targetHealed && othersSame && carrierOk && noSummon && rngSame && deltaOk && healSignalOk && atomTextOk;
        L(fx + "_AFTER_PLAY pickReturn=" + pickRet + " awaitingAfter=" + awaitAfter + " landedSlot=" + carrierSlot + " energy=" + eBeforePick + "→" + eAfter + " expectedCost=5 handCount=" + hBeforePick + "→" + hAfter + " targetASH62[" + V6Snap(target) + "] hpBeforePrep=" + hpBeforePrep + " hpWounded=1/" + maxBefore + " actualHealed=" + actual + " expectedHp=" + expectHp + "/" + maxBefore + " carrier[" + V6Snap(carrier) + "] bystanderSW5[" + V6Snap(bystander) + "] ownUnits=" + ownUnitsBefore + "→" + V15UnitCount(ctx, me) + " foeUnits=" + foeUnitsBefore + "→" + V15UnitCount(ctx, foe) + " sawbonezOnBoard=" + (FindOnBoard(ctx, me, sawbonezId) != null || FindOnBoard(ctx, foe, sawbonezId) != null));
        L(fx + "_AFTER_PLAY_COUNTERS deltaOk=" + deltaOk + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " healEvents=" + healEv + " healEventAmount=" + healAmt + " tallyDelta=" + tallyDelta + " healSignalOk=" + healSignalOk + " atomTextOk=" + atomTextOk + " countersBefore[" + V15AtomText(c0) + "] countersAfter[" + V15AtomText(c1) + "] delta[" + V15AtomDelta(c0, c1) + "]");
        L(fx + " atomEventsAfterPlay:" + atomCast);
        L(fx + " boardAfter:" + V6Board(ctx));
        if (!pickRet || awaitAfter) E(fx + "_NOT_HIT_PICK_REJECTED: 点定合法受伤友方 ASH62 期望 pickReturn=true 且 Awaiting=false；实际 pickReturn=" + pickRet + " awaiting=" + awaitAfter + " energy=" + eBeforePick + "→" + eAfter + " counters[" + V15AtomText(c1) + "]");
        if (!costOk || !handOk || !landedOk) E(fx + "_NOT_HIT_DEPLOY_OR_COST: 期望 GOF18 真部署落场、扣5费 energy=" + eBeforePick + "→" + (eBeforePick - 5) + "、手牌−1；实际 landedSlot=" + carrierSlot + " energy=" + eBeforePick + "→" + eAfter + " hand=" + hBeforePick + "→" + hAfter);
        if (!targetHealed) E(fx + "_NOT_HIT_HEAL_TARGET: 期望 ASH62 1/" + maxBefore + "→" + expectHp + "/" + maxBefore + " 实得3、Max/攻/远/甲不变、Temp0/TraitRecs0；实际[" + V6Snap(target) + "] actual=" + actual);
        if (!othersSame) E(fx + "_NOT_HIT_BYSTANDER_OR_WARLORDS: 旁观 SW5/双方督军/敌方盘面应逐字不变；实际 bystander[" + V6Snap(bystander) + "] foeBoard[" + V6Seat(ctx, foe) + "]");
        if (!carrierOk) E(fx + "_NOT_HIT_CARRIER_STATE: GOF18 落场应为 6/3/0/6/6 alive、静态 rally、无 TempBuff/TraitEffects；实际[" + V6Snap(carrier) + "]");
        if (!noSummon) E(fx + "_NOT_HIT_DORMANT_SUMMON_CAST: 同行休眠 summon=Sawbonez 不应召唤（己方单位数只应+1载体且无该 id、无额外手牌）；实际 ownUnits=" + ownUnitsBefore + "→" + V15UnitCount(ctx, me) + " foeUnits=" + foeUnitsBefore + "→" + V15UnitCount(ctx, foe) + " sawbonez=" + (FindOnBoard(ctx, me, sawbonezId) != null || FindOnBoard(ctx, foe, sawbonezId) != null));
        if (!rngSame) E(fx + "_NOT_HIT_RNG: 期望 RNG 索引不变；实际 " + rng0 + "→" + rng1);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 exec+1 steps+1 declined0 buffed/applied/stunned/drift+0 healFixedCalls+1 healedActual+3 ec两计数+0；实际 delta[" + V15AtomDelta(c0, c1) + "]");
        if (!healSignalOk) E(fx + "_NOT_HIT_HEAL_SIGNAL: 期望 EvtKind.Heal 恰1条 Amt3 且 Tally.HealDoneOf(me)+3（唯一口 HealUnit）；实际 events=" + healEv + " amount=" + healAmt + " tallyDelta=" + tallyDelta);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望恰2条 atomEvents（Heal/GOF18/rally step0 实际治疗3 + summary healHits1）且无 Sawbonez；实际见 atomEventsAfterPlay");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " targeted=" + def.Targeted + " hiddenCardInjected=0 twoStagePick=1 dropSlot=" + dropSlot + " awaitingAtDrop=" + awaiting + " pickReturn=" + pickRet + " awaitingAfterPick=" + awaitAfter + " landedSlot=" + carrierSlot
            + " targetCard=ASH62 targetSlot=" + targetSlot + " hpBeforeFixturePrep=" + hpBeforePrep + "/" + maxBefore + " hpWounded=1/" + maxBefore + " actualHealed=" + actual + " hpAfter=" + target.Health + "/" + target.MaxHealth
            + " energyBeforeDrop=" + eBeforeDrop + " energyBeforePick=" + eBeforePick + " energyAfter=" + eAfter + " costPaid=" + (eBeforePick - eAfter) + " handCountBeforePick=" + hBeforePick + " handCountAfter=" + hAfter
            + " expectedExec=1 expectedSteps=1 expectedBuffed=0 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedHealFixedCalls=1 expectedHealedActual=3"
            + " deltaOk=" + deltaOk + " healSignalOk=" + healSignalOk + " healEvents=" + healEv + " healEventAmount=" + healAmt + " tallyDelta=" + tallyDelta + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterOk=" + afterOk
            + " startingCounters[" + V15AtomText(cBase) + "] countersInitial[" + V15AtomText(cInit) + "] recordAfterDrop[" + V15AtomText(cDrop) + "] countersAfterPlay[" + V15AtomText(c1) + "] deltaAfterPlay[" + V15AtomDelta(c0, c1) + "]"
            + " targetBeforeWounded[" + tgtW0 + "] targetAfter[" + V6Snap(target) + "] bystanderBefore[" + by0 + "] bystanderAfter[" + V6Snap(bystander) + "] myWarlordBefore[" + my0 + "] myWarlordAfter[" + V6Snap(wMy) + "] foeWarlordBefore[" + foe0 + "] foeWarlordAfter[" + V6Snap(wFoe) + "] carrierAfter[" + V6Snap(carrier) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "] NOTE=v15_heal_fixed_GOF18_real_hand_twoStagePick_targeted_friendly_ASH62_fixturePrepHealth1of4_heal3_to_4of4_dormantSummonNotCast");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V15AtomText(V15AtomNow()));
    }

    // ── ATOM_V15_QUAIL：隐藏 EC 战术 Quail（0费 CombatElixir ctx50 targeted1）真手牌 → drv.SimulatePlay(engineHandIdx, ASH62实际槽) 真引擎层点定 → HealUnit 2（1/4→3/4）──
    //    ⚠️ Player 实测：产品两段式 SimulateCardDroppedForTest(dropSlot=0) 会走非单位「松手即结算」快捷路，指针命中己方督军 ⇒ 旧正文把治疗给督军、awaiting=False。本场景按 v13 Flickerjump 同路用 drv.SimulatePlay(idx,targetSlot) 直达 RuleCore.PlayCard(chosen)；非 UI 两段式证据。
    static IEnumerator RunAtomV15Quail(BattleDriver drv)
    {
        string fx = "ATOM_V15_QUAIL"; string cardId = "6e6d14006d8e9514b83a6c99e572081c";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 找不到隐藏真 CardDef " + cardId); yield break; }
        RaiseEnergy(ctx, me);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " keywordId=" + def.KeywordId + " hasActive=" + def.HasActiveAbility + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V15Plan(def));
        L(fx + " oldParse: " + V10OldParse(def) + " (只读诊断：旧正文解析/truth投影；v15 认领不依赖它；本路径为 drv.SimulatePlay 引擎层点定，不走 UI 两段式选靶池)");
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        L(fx + " opening: mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " myWarlord[" + V6Snap(wMy) + "] foeWarlord[" + V6Snap(wFoe) + "]");
        L(fx + " boardOpening:" + V6Board(ctx));
        string cOpening = V15AtomText(V15AtomNow());
        L(fx + " countersOpening[" + cOpening + "] (expect all 0 in fresh process)");
        // ① 前置真卡见证：V6PlayUnit 真出 ASH62（目标）+ SW5（旁观）。
        var vTgt = new V7Unit { Id = "ASH62" }; var vBy = new V7Unit { Id = "SW5" };
        yield return V6PlayUnit(drv, fx, "FriendlyTargetASH62", "ASH62", vTgt);
        if (vTgt.U == null || vTgt.Slot < 0) { E(fx + ": witness ASH62 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after ASH62 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        yield return V6PlayUnit(drv, fx, "FriendlyBystanderSW5", "SW5", vBy);
        if (vBy.U == null || vBy.Slot < 0) { E(fx + ": bystander SW5 没上场 ⇒ 如实中止"); yield break; }
        if (ctx.IsOver || ctx.Active != me) { E(fx + ": after SW5 turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " ⇒ 中止"); yield break; }
        var target = vTgt.U; var bystander = vBy.U;
        int targetSlot = SlotOf(ctx, me, target);
        if (targetSlot < 0 || targetSlot == BoardSpec.WarlordSlot) { E(fx + ": ASH62 不在有效部队槽 slot=" + targetSlot + " ⇒ 中止"); yield break; }
        // ② 测试预备（仅夹具，不改产品）：直设 ASH62 当前 Health=1 模拟已受伤；不经过 Hurt、不加事件/临时状态、不耗 RNG。
        int hpBeforePrep = target.Health; int maxBefore = target.MaxHealth;
        target.Health = 1;
        L(fx + "_FIXTURE_PREP_HEALTH targetASH62 current Health " + hpBeforePrep + "/" + maxBefore + " → " + target.Health + "/" + maxBefore + " NOTE=fixture-only direct current-Health set to 1 for wounded-heal read; no product damage/events/triggers/RNG");
        if (!target.IsAlive || target.Health != 1) { E(fx + ": fixture prep Health=1 failed ⇒ 中止"); yield break; }
        string my0 = V6Snap(wMy), foe0 = V6Snap(wFoe), by0 = V6Snap(bystander), foeBoard0 = V6Seat(ctx, foe), tgtW0 = V6Snap(target);
        int atk0 = target.Attack, tgtRng0 = target.RangedAttack, arm0 = target.Armor;
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        V15Atom cBase = V15AtomNow();
        var poolDiagnostic = drv.PlayTargetPoolForTest(def);
        bool poolDiagnosticHasTarget = poolDiagnostic != null && poolDiagnostic.Contains(target);
        L(fx + " baselineWounded: targetSlot=" + targetSlot + " targetASH62[" + tgtW0 + "] bystanderSW5[" + by0 + "] myWarlord[" + my0 + "] foeWarlord[" + foe0 + "] foeBoard[" + foeBoard0 + "] ownUnits=" + ownUnitsBefore + " foeUnits=" + foeUnitsBefore + " counters[" + V15AtomText(cBase) + "] oldParse={" + V10OldParse(def) + "} poolDiagnostic=[" + Gof72UiPoolList(ctx, me, poolDiagnostic) + "] poolDiagnosticHasTargetASH62=" + poolDiagnosticHasTarget + " (仅诊断，本路径不依赖 UI 池)");
        // ③ 注入隐藏真 CardDef 到手牌 → 取引擎手牌下标 → 真 Player 同款引擎层点定入口 drv.SimulatePlay(engineHandIdx, targetSlot)（与 v13 隐藏点定战术 Flickerjump 同路）。
        var inst = AddToHand(ctx, me, def);
        int engineHandIdx = ctx.Players[me].Hand.IndexOf(inst);
        int evPlay = ctx.Events.Count; int alCast = ctx.ActionLog.Count; int tally0 = ctx.Tally.HealDoneOf(me);
        V15Atom c0 = V15AtomNow();
        int e0 = ctx.Players[me].Energy, h0 = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex;
        L(fx + " play: card=" + cardId + " hiddenCardInjected=1 engineHandIdx=" + engineHandIdx + " handCount=" + h0 + " energyBefore=" + e0 + " targetSlot=" + targetSlot + " chosen=ASH62 directSimulatePlay=1 twoStagePick=0 rngBefore=" + rng0 + " countersBefore[" + V15AtomText(c0) + "]");
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(隐藏 Quail) 后 ctx.Players[me].Hand.IndexOf(inst)<0；handCount=" + h0 + " ⇒ 如实中止"); yield break; }
        int playCode = drv.SimulatePlay(engineHandIdx, targetSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        V15Atom c1 = V15AtomNow();
        int rng1 = ctx.RandomNumbersIndex, eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int actual = Math.Min(2, Math.Max(0, maxBefore - 1)); int expectHp = 1 + actual;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = eAfter == e0;
        bool leftHandToDiscard = hAfter == h0 - 1 && !Gof72UiInHand(ctx, me, inst) && Gof72UiInDiscard(ctx, me, inst);
        bool noUnitAdded = V15UnitCount(ctx, me) == ownUnitsBefore && V15UnitCount(ctx, foe) == foeUnitsBefore && FindOnBoard(ctx, me, cardId) == null && ReferenceEquals(ctx.Players[me].Board[targetSlot], target);
        bool targetHealed = actual == 2 && target.IsAlive && target.Health == expectHp && target.MaxHealth == maxBefore && target.Attack == atk0 && target.RangedAttack == tgtRng0 && target.Armor == arm0 && V12Tmp(target) == 0 && target.TraitEffects.Count == 0;
        bool othersSame = String.Equals(V6Snap(bystander), by0, StringComparison.Ordinal) && String.Equals(V6Snap(wMy), my0, StringComparison.Ordinal) && String.Equals(V6Snap(wFoe), foe0, StringComparison.Ordinal) && String.Equals(V6Seat(ctx, foe), foeBoard0, StringComparison.Ordinal);
        bool deltaOk = V15AtomDeltaOk(c0, c1, 1, 1, 0, 1, 2); bool rngSame = rng1 == rng0;
        bool ecFrozen = c1.EcCalls == cBase.EcCalls && c1.EcActual == cBase.EcActual;
        int healEv = V15HealEventCount(ctx, alCast), healAmt = V15HealEventAmount(ctx, alCast), tallyDelta = ctx.Tally.HealDoneOf(me) - tally0;
        bool healSignalOk = healEv == 1 && healAmt == 2 && tallyDelta == 2;
        string stepTag = "原子引擎[Heal]·" + cardId + "·step0";
        string sumTag = "原子引擎[Heal]·" + cardId + "·tactic：v15 固定治疗结算完成 1 步（healHits=1，实际治疗=" + c1.HealedActual + "）";
        bool atomTextOk = atomCast.IndexOf(stepTag, StringComparison.Ordinal) >= 0 && atomCast.IndexOf("ca20 doHeal 固定治疗 2", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("ta30_chosen 点定 " + target.Name, StringComparison.Ordinal) >= 0 && atomCast.IndexOf("实际治疗=2", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("本lane累计 healCalls=" + c1.HealCalls + " healed=" + c1.HealedActual, StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(sumTag, StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "原子引擎[") == 2;
        bool afterOk = playOk && energyOk && leftHandToDiscard && noUnitAdded && targetHealed && othersSame && rngSame && deltaOk && ecFrozen && healSignalOk && atomTextOk;
        L(fx + "_AFTER_PLAY playCode=" + playCode + " directSimulatePlay=1 twoStagePick=0 engineHandIdx=" + engineHandIdx + " energy=" + e0 + "→" + eAfter + " handCount=" + h0 + "→" + hAfter + " targetASH62[" + V6Snap(target) + "] hpBeforePrep=" + hpBeforePrep + " hpWounded=1/" + maxBefore + " actualHealed=" + actual + " expectedHp=" + expectHp + "/" + maxBefore + " bystanderSW5[" + V6Snap(bystander) + "] ownUnits=" + ownUnitsBefore + "→" + V15UnitCount(ctx, me) + " foeUnits=" + foeUnitsBefore + "→" + V15UnitCount(ctx, foe) + " quailInDiscard=" + Gof72UiInDiscard(ctx, me, inst) + " afterOk=" + afterOk);
        L(fx + "_AFTER_PLAY_COUNTERS deltaOk=" + deltaOk + " ecFrozen=" + ecFrozen + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " healEvents=" + healEv + " healEventAmount=" + healAmt + " tallyDelta=" + tallyDelta + " healSignalOk=" + healSignalOk + " atomTextOk=" + atomTextOk + " countersBefore[" + V15AtomText(c0) + "] countersAfter[" + V15AtomText(c1) + "] delta[" + V15AtomDelta(c0, c1) + "]");
        L(fx + " atomEventsAfterPlay:" + atomCast);
        L(fx + " boardAfter:" + V6Board(ctx));
        if (!playOk) E(fx + "_NOT_HIT_PLAY_CODE: Quail direct drv.SimulatePlay(engineHandIdx=" + engineHandIdx + ", targetSlot=" + targetSlot + ") 返回 " + playCode + "（期望 OK=0）；energy=" + e0 + "→" + eAfter + " counters[" + V15AtomText(c1) + "]");
        if (!energyOk || !leftHandToDiscard || !noUnitAdded) E(fx + "_NOT_HIT_COST_HAND_OR_SLOT: 期望 Quail 0费能量不变、手牌−1进弃牌、不占槽；实际 energy=" + e0 + "→" + eAfter + " hand=" + h0 + "→" + hAfter + " inHand=" + Gof72UiInHand(ctx, me, inst) + " inDiscard=" + Gof72UiInDiscard(ctx, me, inst) + " ownUnits=" + ownUnitsBefore + "→" + V15UnitCount(ctx, me));
        if (!targetHealed) E(fx + "_NOT_HIT_HEAL_TARGET: 期望 ASH62 1/" + maxBefore + "→" + expectHp + "/" + maxBefore + " 实得2、Max/攻/远/甲不变、Temp0/TraitRecs0；实际[" + V6Snap(target) + "] actual=" + actual);
        if (!othersSame) E(fx + "_NOT_HIT_BYSTANDER_OR_WARLORDS: 旁观 SW5/双方督军/敌方盘面应逐字不变；实际 bystander[" + V6Snap(bystander) + "] foeBoard[" + V6Seat(ctx, foe) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: 期望 RNG 索引不变；实际 " + rng0 + "→" + rng1);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 exec+1 steps+1 declined0 buffed/applied/stunned/drift+0 healFixedCalls+1 healedActual+2 ec两计数+0；实际 delta[" + V15AtomDelta(c0, c1) + "]");
        if (!healSignalOk) E(fx + "_NOT_HIT_HEAL_SIGNAL: 期望 EvtKind.Heal 恰1条 Amt2 且 Tally.HealDoneOf(me)+2（唯一口 HealUnit）；实际 events=" + healEv + " amount=" + healAmt + " tallyDelta=" + tallyDelta);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望恰2条 atomEvents（Heal/" + cardId + "/step0 实际治疗2 + summary tactic healHits1）；实际见 atomEventsAfterPlay");
        L(fx + "_RESULT fixture=" + fx + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " hiddenCardInjected=1 directSimulatePlay=1 twoStagePick=0 engineHandIdx=" + engineHandIdx + " targetSlot=" + targetSlot + " playCode=" + playCode
            + " targetCard=ASH62 hpBeforeFixturePrep=" + hpBeforePrep + "/" + maxBefore + " hpWounded=1/" + maxBefore + " actualHealed=" + actual + " hpAfter=" + target.Health + "/" + target.MaxHealth
            + " energyBefore=" + e0 + " energyAfter=" + eAfter + " energyDelta=" + (eAfter - e0) + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " inDiscard=" + Gof72UiInDiscard(ctx, me, inst) + " quailOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnits=" + ownUnitsBefore + "→" + V15UnitCount(ctx, me) + " foeUnits=" + foeUnitsBefore + "→" + V15UnitCount(ctx, foe)
            + " expectedExec=1 expectedSteps=1 expectedBuffed=0 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedHealFixedCalls=1 expectedHealedActual=2 expectedEcCallsDelta=0 expectedEcHealedDelta=0"
            + " deltaOk=" + deltaOk + " ecFrozen=" + ecFrozen + " healSignalOk=" + healSignalOk + " healEvents=" + healEv + " healEventAmount=" + healAmt + " tallyDelta=" + tallyDelta + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterOk=" + afterOk
            + " oldParse={" + V10OldParse(def) + "} poolDiagnosticHasTargetASH62=" + poolDiagnosticHasTarget
            + " startingCounters[" + V15AtomText(cBase) + "] countersInitial[" + V15AtomText(c0) + "] countersAfterPlay[" + V15AtomText(c1) + "] deltaAfterPlay[" + V15AtomDelta(c0, c1) + "]"
            + " targetBeforeWounded[" + tgtW0 + "] targetAfter[" + V6Snap(target) + "] bystanderBefore[" + by0 + "] bystanderAfter[" + V6Snap(bystander) + "] myWarlordBefore[" + my0 + "] myWarlordAfter[" + V6Snap(wMy) + "] foeWarlordBefore[" + foe0 + "] foeWarlordAfter[" + V6Snap(wFoe) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "] NOTE=v15_heal_fixed_Quail_hidden_real_CardDef_injected_direct_drv_SimulatePlay_engineHandIdx_targetSlot_friendlyASH62_fixturePrepHealth1of4_heal2_to_3of4_cost0_toDiscard_noSlot");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V15AtomText(V15AtomNow()));
    }
    // ═══════════════════════════════════════════════════════════════════════════════
    //  会话500 · 第十一棒 v16 · 原子引擎 lane `keyword_unit_ec_multi_ability` 真 Player 定向 L2 夹具（2 场景；前缀 ATOM_V16_EC21）
    //  · 产品（已冻结，本夹具只读）：StructuredAbility_AtomEngine.cs v16；公开 ForTest：StructuredAtomOwnsEcMultiAbilityForTest(card,keyword) /
    //    StructuredAtomEcMultiAbilitySnapshotForTest(card,keyword) / StructuredAtomEcMultiHealCallsForTest / StructuredAtomEcMultiHealActualForTest
    //    + 既有 StructuredAtom*ForTest / Gof72UiAtomNow / AtomEngineEvents / V12PlayUnit / V12DoAttack / V11InjectEnemyUnit / V7FinishOwnTurn。
    //    ⛔ 不直调 TryExecute*ForTest、不写假日志/假计数/不改产品/不改 truth；只读 ctx.Events/ActionLog/Tally 与 drv 真入口。
    //  · ATOM_V16_EC21_ECSTASY：可见常规部队 EC21 Malgarash the Adamant（真费5 · base atk3/rng5/hp5/armour1 · 印 ecstasy=2/stimulation）真手牌 V12PlayUnit 部署。
    //    测试预备仅清 Exhausted + CannotAttackThisTurn 两禁攻布尔（同 v14 EC24/GSC32；保留 SummonSickness；新部署当回合出手为夹具预备，真实玩家需自然过一轮）；未改 EC21 生命。
    //    敌方见证=真 CardDatabase AM17 Commissar（真单位：melee atk4 / rng4 / hp4 / armour0 / keywords=[]；仅测试注入敌方非督军槽，不走敌方出牌）。
    //    真 V12DoAttack(Melee, targetSlotOverride=AM17槽)：EC21 近战3 打 AM17 4→1（存活、能反击）；AM17 真反击4 → EC21 armour1 后实伤3 → Health5→2 越线（≤2 且 >0 未将死）→ 真 HurtCore→CheckEcstasyCrossing→FireTriggerOnBoard(ecstasy)→Atom v16 HealUnit2 → 当前 Health2→4（Max5不变）。
    //    期望：攻击后 EC21 Attack3/RangedAttack5/Armour1/MaxHealth5 不变、TempBuffs0、ecstasy仍2/stimulation仍1；AM17 掉3血存活；
    //    标准 delta exec+1 steps+1 buffed+0 applied+0 stunned+0 declined+0 drift+0；EcMultiHealCalls+1/Actual+2；旧 v14 EcHealCalls/Actual 与 v15 HealFixedCalls/Actual delta恒0；
    //    真实攻击/反击全程 RNG 前后如实记录；EvtKind.Heal 恰1条 Amt2、Tally.HealDoneOf(me)+2；atomEvents 恰2条 Heal.step0(实际治疗=2)+summary(healHits=1)；双方督军逐字不变。
    //  · ATOM_V16_EC21_STIM：同真卡 EC21 独立新局真手牌 V12PlayUnit 部署（不动生命/不禁攻预备）；真手牌注入零费真战术 ASH56 Inspiring Legacy → drv.SimulatePlay(idx, EC21实际槽) → 真 PlayCard/PlayTacticCore → Stimulation710 → Atom v16 ScbApplyAddStats 只给载体永久 Ranged+1。
    //    期望：真扣0费、手牌−1、RangedAttack5→6，Attack3/Armour1/Health5/MaxHealth5不变；非关键词 ranged TempBuff=0（ASH56 自身给的关键词 shuriken 临时增益不计入本 lane）；ecstasy/stimulation静态保留；
    //    标准 delta exec+1 steps+1 buffed+1 applied+0 stunned+0 declined+0 drift+0；EcMultiHealCalls/Actual delta+0/+0（truth ab1 heal{2,2} 休眠残键不施放）；旧 v14/v15 计数 delta0；RNG不变、无 Heal 事件/Tally0；
    //    atomEvents 恰2条 AddStats.step0（trigger710/ranged+1/休眠 heal 不治疗/RangedAttack 5→6）+summary（ability[1] buffHits=1 healHits=0）。
    //    EndTurn 段：afterPlay 读数先采集；之后类比 v14 EC24 仅把当前 Health 抬到 MaxHealth+8（夹具存活预备，不改攻/远/甲/上限/临时增益，防对手回合开始 Talent 环境伤害）→ V7FinishOwnTurn → Ranged6/Attack3/Armour1/Max5 仍保留、全部计数冻结、无新原子日志。
    //  · 只读只写口径：写仅限 V12PlayUnit/V12DoAttack/V7FinishOwnTurn 真入口 + AddToHand/RaiseEnergy/V11ClearMinions/V11InjectEnemyUnit 及上述夹具预备；失败全部 `E(fx+"_NOT_HIT_*")` 如实记录不伪造。仅定向 L2 证据，不是批验收/核销。
    // ═══════════════════════════════════════════════════════════════════════════════
    sealed class V16Atom
    {
        public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift, MultiCalls, MultiActual, EcCalls, EcActual, HfCalls, HfActual;
    }

    static V16Atom V16AtomNow()
    {
        return new V16Atom
        {
            Exec = RuleCore.StructuredAtomExecutionsForTest, Applied = RuleCore.StructuredAtomAppliedForTest,
            Stunned = RuleCore.StructuredAtomStunnedForTest, Buffed = RuleCore.StructuredAtomBuffedForTest,
            Steps = RuleCore.StructuredAtomStepsForTest, Declined = RuleCore.StructuredAtomDeclinedForTest,
            Drift = RuleCore.StructuredAtomDriftRejectsForTest,
            MultiCalls = RuleCore.StructuredAtomEcMultiHealCallsForTest, MultiActual = RuleCore.StructuredAtomEcMultiHealActualForTest,
            EcCalls = RuleCore.StructuredAtomEcHealCallsForTest, EcActual = RuleCore.StructuredAtomEcHealActualForTest,
            HfCalls = RuleCore.StructuredAtomHealFixedCallsForTest, HfActual = RuleCore.StructuredAtomHealFixedActualForTest,
        };
    }

    static string V16AtomText(V16Atom c)
    {
        if (c == null) return "null";
        return "executions=" + c.Exec + " applied=" + c.Applied + " stunned=" + c.Stunned + " buffed=" + c.Buffed + " steps=" + c.Steps
             + " declined=" + c.Declined + " drift=" + c.Drift + " ecMultiHealCalls=" + c.MultiCalls + " ecMultiHealActual=" + c.MultiActual
             + " ecHealCalls=" + c.EcCalls + " ecHealedActual=" + c.EcActual + " healFixedCalls=" + c.HfCalls + " healFixedActual=" + c.HfActual;
    }

    static string V16AtomDelta(V16Atom b, V16Atom a)
    {
        if (b == null || a == null) return "null";
        return "exec" + Gof72UiSigned(a.Exec - b.Exec) + " applied" + Gof72UiSigned(a.Applied - b.Applied) + " stunned" + Gof72UiSigned(a.Stunned - b.Stunned)
             + " buffed" + Gof72UiSigned(a.Buffed - b.Buffed) + " steps" + Gof72UiSigned(a.Steps - b.Steps) + " declined" + Gof72UiSigned(a.Declined - b.Declined)
             + " drift" + Gof72UiSigned(a.Drift - b.Drift) + " ecMultiHealCalls" + Gof72UiSigned(a.MultiCalls - b.MultiCalls) + " ecMultiHealActual" + Gof72UiSigned(a.MultiActual - b.MultiActual)
             + " ecHealCalls" + Gof72UiSigned(a.EcCalls - b.EcCalls) + " ecHealedActual" + Gof72UiSigned(a.EcActual - b.EcActual)
             + " healFixedCalls" + Gof72UiSigned(a.HfCalls - b.HfCalls) + " healFixedActual" + Gof72UiSigned(a.HfActual - b.HfActual);
    }

    /// <summary>v16 期望增量：exec/steps/buffed/declined/ecMultiHealCalls/ecMultiHealActual 照给；applied/stunned/drift 与旧 v14 EcHeal、v15 HealFixed 四计数增量恒 0。</summary>
    static bool V16AtomDeltaOk(V16Atom b, V16Atom a, int expectedExec, int expectedSteps, int expectedBuffed, int expectedDeclined, int expectedMultiCalls, int expectedMultiActual)
    {
        if (b == null || a == null) return false;
        return a.Exec - b.Exec == expectedExec && a.Steps - b.Steps == expectedSteps && a.Buffed - b.Buffed == expectedBuffed && a.Declined - b.Declined == expectedDeclined
            && a.MultiCalls - b.MultiCalls == expectedMultiCalls && a.MultiActual - b.MultiActual == expectedMultiActual
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Drift - b.Drift == 0
            && a.EcCalls - b.EcCalls == 0 && a.EcActual - b.EcActual == 0 && a.HfCalls - b.HfCalls == 0 && a.HfActual - b.HfActual == 0;
    }

    static bool V16AtomFrozen(V16Atom b, V16Atom a) { return V16AtomDeltaOk(b, a, 0, 0, 0, 0, 0, 0); }

    static string V16Snap(UnitState u)
    {
        if (u == null) return "unit=null";
        return V14Snap(u) + " ecstasy=" + u.KwValue("ecstasy");
    }

    static int V16NonKeywordRangedTempCount(UnitState u)
    {
        int n = 0;
        if (u == null || u.TempBuffs == null) return 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b != null && !b.IsKeyword && b.Name == "ranged") n++;
        }
        return n;
    }

    static string V16PlanText(RuleCore.AtomEngineSnapshot s)
    {
        if (s == null) return "null";
        return "lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig=" + s.TriggerNumber + "/amount=" + s.Amount
             + "/steps=" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts=" + string.Join(",", s.StepAmounts ?? new int[0])
             + "/shapes=" + string.Join("+", s.StepTargetShapes ?? new string[0]) + "/melee=" + string.Join(",", s.StepMelee ?? new int[0])
             + "/ranged=" + string.Join(",", s.StepRanged ?? new int[0]) + "/armour=" + string.Join(",", s.StepArmour ?? new int[0]) + "/health=" + string.Join(",", s.StepHealth ?? new int[0])
             + "/expiry=" + string.Join(",", s.StepExpiry ?? new int[0]);
    }

    static string V16Plan(CardDef c)
    {
        if (c == null) return "card=null";
        var se = RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, "ecstasy");
        var ss = RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, "stimulation");
        string pe = se != null && se.Length == 1 ? V16PlanText(se[0]) : "null";
        string ps = ss != null && ss.Length == 1 ? V16PlanText(ss[0]) : "null";
        return "ownsEcMulti[ecstasy]=" + RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") + " ownsEcMulti[stimulation]=" + RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "stimulation")
             + " snapsEcstasy=" + (se != null ? se.Length : -1) + " snapsStimulation=" + (ss != null ? ss.Length : -1)
             + " oldV14OwnsEcActions=" + RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) + " oldV15OwnsHealFixed=" + RuleCore.StructuredAtomOwnsHealFixedForTest(c) + " genericSnapshots=" + RuleCore.StructuredAtomSnapshotForTest(c).Length
             + " ecstasyPlan=[" + pe + "] stimulationPlan=[" + ps + "]";
    }

    // ── ATOM_V16_EC21_ECSTASY：真部署 EC21 → 夹具预备仅清两禁攻位 → 真近战打 AM17 → 真反击4(经甲实3) 5→2 越线 → HealUnit2 → 4 ─────────────
    static IEnumerator RunAtomV16Ec21Ecstasy(BattleDriver drv)
    {
        string fx = "ATOM_V16_EC21_ECSTASY"; string cardId = "EC21"; string targetId = "AM17";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tgtDef = FindCard(targetId);
        if (def == null || tgtDef == null) { E(fx + ": CardDatabase 缺少真卡 EC21/AM17 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " attack=" + def.Attack + " ranged=" + def.RangedAttack + " health=" + def.Health + " armourFromPool=" + def.ArmourFromPool + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V16Plan(def));
        L(fx + " targetDef: id=" + tgtDef.Id + " name=" + tgtDef.Name + " cost=" + tgtDef.Cost + " isUnit=" + tgtDef.IsUnit + " cardType=" + tgtDef.CardType + " attack=" + tgtDef.Attack + " ranged=" + tgtDef.RangedAttack + " health=" + tgtDef.Health + " armourFromPool=" + tgtDef.ArmourFromPool + " desc=" + (tgtDef.Desc ?? "") + " (真敌方部队见证：melee4/血4/无甲/无关键字；吃 EC21 近战3 后存活且反击4，经 EC21 armour1 实伤3)");
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        V16Atom aInit = V16AtomNow();
        L(fx + " setup: clearedMinions=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " countersInitial[" + V16AtomText(aInit) + "]");
        L(fx + " boardBaseline:" + V7Board(ctx));
        var vCar = new V7Unit { Id = cardId }; int eDep0 = ctx.Players[me].Energy, hDep0 = ctx.Players[me].Hand.Count;
        yield return V12PlayUnit(drv, fx, "CarrierEC21", cardId, vCar);
        if (vCar.U == null || vCar.Slot < 0) { E(fx + ": EC21 真手牌部署失败 ⇒ 如实中止"); yield break; }
        var u = vCar.U; int ecSlot = SlotOf(ctx, me, u);
        V16Atom aDep = V16AtomNow(); int eAfterDep = ctx.Players[me].Energy, hAfterDep = ctx.Players[me].Hand.Count;
        bool deployStats = u.IsAlive && u.Attack == 3 && u.RangedAttack == 5 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5 && u.Has("ecstasy") && u.KwValue("ecstasy") == 2 && u.Has("stimulation") && u.KwValue("stimulation") >= 1 && V12Tmp(u) == 0;
        bool deployOk = vCar.Code == RuleCodes.OK && ecSlot >= 0 && ecSlot != BoardSpec.WarlordSlot && def.Cost == 5 && eAfterDep == eDep0 - 5 && deployStats && V16AtomFrozen(aInit, aDep);
        string carDeploySnap = V16Snap(u);
        L(fx + "_AFTER_DEPLOY playCode=" + vCar.Code + " landedSlot=" + ecSlot + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfterDep) + " energy=" + eDep0 + "→" + eAfterDep + " handCount=" + hDep0 + "→" + hAfterDep + " carrier[" + carDeploySnap + "] deployOk=" + deployOk + " counters[" + V16AtomText(aDep) + "]");
        if (!deployOk) E(fx + "_NOT_HIT_DEPLOY_BASELINE: 期望 EC21 真手牌部署成功扣5费落非督军格、base atk3/rng5/armour1/hp5/5、印 ecstasy2/stimulation、无Temp、部署零计数零Drift；实际 code=" + vCar.Code + " slot=" + ecSlot + " energy=" + eDep0 + "→" + eAfterDep + " [" + carDeploySnap + "] delta[" + V16AtomDelta(aInit, aDep) + "]");
        if (ctx.IsOver || ctx.Active != me || !u.IsAlive) { E(fx + ": after EC21 deploy turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " alive=" + u.IsAlive + " ⇒ 如实中止"); yield break; }
        int targetSlot = BoardSpec.WarlordSlot + 2;
        var vTgt = V11InjectEnemyUnit(ctx, foe, targetSlot, tgtDef);
        if (vTgt == null) { E(fx + ": 敌方见证 AM17 注入失败 slot=" + targetSlot + " ⇒ 如实中止"); yield break; }
        int tHp0 = vTgt.Health, tMax0 = vTgt.MaxHealth, tAtk0 = vTgt.Attack, tArm0 = vTgt.Armor;
        bool targetBaseOk = vTgt.IsAlive && tAtk0 == 4 && tArm0 == 0 && tHp0 >= 4 && tMax0 == tHp0 && V12Tmp(vTgt) == 0;
        string tgtBefore = V16Snap(vTgt);
        L(fx + "_INJECTED_TARGET_UNIT slot=" + targetSlot + " enemySeat=" + foe + " [" + tgtBefore + "] targetBaseOk=" + targetBaseOk + " targetKind=enemyUnitNotWarlord (真 CardDatabase AM17 Commissar，仅测试注入不走敌方出牌；反击=其近战Attack)");
        if (!targetBaseOk) { E(fx + "_NOT_HIT_TARGET_BASELINE: 期望注入敌方 AM17 存活、近战攻4、甲0、血4/4、无TempBuff；实际[" + tgtBefore + "]"); yield break; }
        // 测试预备（仅夹具，非自然可达，同 GSC32/v14 EC24）：新部署置 Exhausted+CannotAttackThisTurn；只清这两个禁攻布尔，保留 SummonSickness，只打敌方部队不打督军。未改 EC21 生命/属性。
        bool wasExh = u.Exhausted, wasCannot = u.CannotAttackThisTurn;
        u.Exhausted = false; u.CannotAttackThisTurn = false; RuleCore.PumpActionQueues(ctx);
        L(fx + "_FIXTURE_PREREQ carrierSlot=" + ecSlot + " wasExhausted=" + wasExh + " wasCannotAttackThisTurn=" + wasCannot + " → clearedBoth=true carrier[" + V16Snap(u) + "] NOTE=only_fixture_preparation_same_as_GSC32_v14EC24; newDeploySummonSickness_kept; targetIsEnemyUnitNotWarlord; carrierHealthWasNotModified");
        int carSlotNow = SlotOf(ctx, me, u);
        if (ctx.IsOver || ctx.Active != me || !u.IsAlive || carSlotNow < 0 || !vTgt.IsAlive) { E(fx + "_NOT_HIT_WITNESS_GONE_BEFORE_ATTACK: carrierAlive=" + u.IsAlive + " slot=" + carSlotNow + " active=" + ctx.Active + " over=" + ctx.IsOver + " targetAlive=" + vTgt.IsAlive + " ⇒ 如实中止"); yield break; }
        int hpBase = u.Health, atkBase = u.Attack, rngBase = u.RangedAttack, armBase = u.Armor, mhBase = u.MaxHealth, tmpBase = V12Tmp(u);
        string carBefore = V16Snap(u), hero0 = V14Snap(wMy), heroFoe0 = V14Snap(wFoe); int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health;
        V16Atom a0 = V16AtomNow(); int rng0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, tally0 = ctx.Tally.HealDoneOf(me);
        int expectedCounterActual = Math.Max(1, tAtk0 - armBase); int expectedLow = hpBase - expectedCounterActual; int expectedHeal = Math.Min(2, mhBase - expectedLow); int expectedFinal = expectedLow + expectedHeal;
        L(fx + " preAttack: expectedExec=1 expectedSteps=1 expectedBuffed=0 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedEcMultiHealCalls=1 expectedEcMultiHealActual=2 carrier[atk" + atkBase + " rng" + rngBase + " arm" + armBase + " hp" + hpBase + "/" + mhBase + " tmp" + tmpBase + "] target[atk" + tAtk0 + " hp" + tHp0 + "/" + tMax0 + " arm" + tArm0 + "] expectCounterRaw=" + tAtk0 + " expectCounterActual=" + expectedCounterActual + " expectHealth" + hpBase + "→" + expectedLow + "→" + expectedFinal + " rng=" + rng0 + " counters[" + V16AtomText(a0) + "]");
        var atk = new V12AtkInfo();
        yield return V12DoAttack(drv, fx, "ECSTASY_COUNTER_MELEE", carSlotNow, false, atk, targetSlot);
        V16Atom a1 = V16AtomNow(); int rng1 = ctx.RandomNumbersIndex;
        string atomCast = atk.AtomEvents;
        int healEv = V15HealEventCount(ctx, al0), healAmt = V15HealEventAmount(ctx, al0), tallyDelta = ctx.Tally.HealDoneOf(me) - tally0;
        bool kindOk = atk.Code == RuleCodes.OK && atk.Kind == AttackKind.Melee && atk.KindOk && !atk.FallbackRanged;
        bool premiseOk = hpBase == 5 && mhBase == 5 && atkBase == 3 && rngBase == 5 && armBase == 1 && tAtk0 == 4 && expectedCounterActual == 3 && expectedLow == 2 && expectedHeal == 2 && expectedFinal == 4;
        bool carrierOk = premiseOk && u.IsAlive && u.Attack == atkBase && u.Attack == 3 && u.RangedAttack == rngBase && u.RangedAttack == 5 && u.Armor == armBase && u.Armor == 1 && u.MaxHealth == mhBase && u.MaxHealth == 5
            && u.Health == expectedFinal && u.Health == 4 && u.Health - expectedLow == 2 && V12Tmp(u) == 0 && u.KwValue("ecstasy") == 2 && u.KwValue("stimulation") >= 1;
        int expectedTargetHp = Math.Max(0, tHp0 - Math.Max(1, atkBase - tArm0));
        bool targetSurvivedOk = vTgt.IsAlive && vTgt.Health > 0 && vTgt.Health == expectedTargetHp && vTgt.Health == tHp0 - 3 && vTgt.MaxHealth == tMax0 && vTgt.Attack == tAtk0 && atk.HpBefore == tHp0 && atk.HpAfter == vTgt.Health;
        bool warlordsOk = wMy.IsAlive && wFoe.IsAlive && wMy.Health == wMyHp0 && wFoe.Health == wFoeHp0 && String.Equals(V14Snap(wMy), hero0, StringComparison.Ordinal) && String.Equals(V14Snap(wFoe), heroFoe0, StringComparison.Ordinal);
        bool deltaOk = V16AtomDeltaOk(a0, a1, 1, 1, 0, 0, 1, 2);
        bool healSignalOk = healEv == 1 && healAmt == 2 && tallyDelta == 2;
        bool rngSame = rng1 == rng0;
        bool oldEcZero = a1.EcCalls == a0.EcCalls && a1.EcActual == a0.EcActual;
        bool oldHfZero = a1.HfCalls == a0.HfCalls && a1.HfActual == a0.HfActual;
        string stepTag = "原子引擎[Heal]·EC21·ecstasy·step0"; string sumTag = "原子引擎[Heal]·EC21·ecstasy：v16 EC21 单步按 truth ability[0] 结算完成（buffHits=0 healHits=1，实际治疗=";
        bool atomTextOk = atomCast.IndexOf(stepTag, StringComparison.Ordinal) >= 0 && atomCast.IndexOf("trigger 715 → ca20 doHeal 固定自疗 2 · ta20 self（唯一口 RuleCore.HealUnit）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("Health 2/5→4/5 实际治疗=2", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("本lane累计 healCalls=", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(sumTag, StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "原子引擎[") == 2 && atomCast.IndexOf("✗未生效", StringComparison.Ordinal) < 0;
        bool afterOk = kindOk && premiseOk && carrierOk && targetSurvivedOk && warlordsOk && rngSame && deltaOk && healSignalOk && oldEcZero && oldHfZero && atomTextOk;
        string carAfter = V16Snap(u); string tgtAfter = V16Snap(vTgt);
        L(fx + "_AFTER_PLAY playCode=" + atk.Code + " attackKind=" + atk.Kind + " kindOk=" + kindOk + " fallbackRanged=" + atk.FallbackRanged + " expectedExec=1 expectedSteps=1 expectedBuffed=0 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedEcMultiHealCalls=1 expectedEcMultiHealActual=2 expectedOldEcDelta=0 expectedOldHealFixedDelta=0"
            + " healthBefore=" + hpBase + " counterRaw=" + tAtk0 + " carrierArmour=" + armBase + " counterActual=" + expectedCounterActual + " healthAfterHurtBeforeHeal=" + expectedLow + " healed=" + expectedHeal + " healthAfter=" + u.Health + "/" + u.MaxHealth + " attack=" + atkBase + "→" + u.Attack + " ranged=" + rngBase + "→" + u.RangedAttack + " armour=" + armBase + "→" + u.Armor + " tempBuffs=" + V12Tmp(u)
            + " carrierOk=" + carrierOk + " targetCard=" + targetId + " hp=" + tHp0 + "/" + tMax0 + "→" + vTgt.Health + "/" + vTgt.MaxHealth + " atkInfoHp=" + atk.HpBefore + "→" + atk.HpAfter + " targetAlive=" + vTgt.IsAlive + " targetSurvivedOk=" + targetSurvivedOk + " warlordsOk=" + warlordsOk
            + " deltaOk=" + deltaOk + " delta[" + V16AtomDelta(a0, a1) + "] oldEcZero=" + oldEcZero + " oldHealFixedZero=" + oldHfZero + " healSignalOk=" + healSignalOk + " healEvents=" + healEv + " healEventAmount=" + healAmt + " tallyDelta=" + tallyDelta + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " countersBefore[" + V16AtomText(a0) + "] countersAfter[" + V16AtomText(a1) + "]");
        L(fx + "_AFTER_PLAY_STATE carrierEC21[" + carAfter + "] targetAM17_enemySlot" + targetSlot + "[" + tgtAfter + "] myWarlord[" + V14Snap(wMy) + "] foeWarlord[" + V14Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        L(fx + "_HEAL_COUNTERS ecMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " ecMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual) + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual) + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual) + " (v16独立诊断：不进 buffed/applied)");
        if (!kindOk) E(fx + "_NOT_HIT_ATTACK: 期望 EC21 真近战出手成功 code=0 kind=Melee 非fallback；实际 code=" + atk.Code + " kind=" + atk.Kind + " selector=" + atk.HasMelee + "/" + atk.HasRanged);
        if (!premiseOk) E(fx + "_NOT_HIT_PREMISE: 期望 EC21 hp5/5 atk3 rng5 armour1、AM17 atk4 → 反击经甲实伤3、5→2越线回2→4；实际 premise hp=" + hpBase + "/" + mhBase + " atk=" + atkBase + " rng=" + rngBase + " arm=" + armBase + " targetAtk=" + tAtk0);
        if (!carrierOk) E(fx + "_NOT_HIT_EC21_ECSTASY_HEAL: 期望真反击后 Health 5→2 越线 HealUnit2 → 4/5，Attack3/RangedAttack5/Armour1/MaxHealth5/Temp0 不变；实际[" + carAfter + "]");
        if (!targetSurvivedOk) E(fx + "_NOT_HIT_TARGET_OR_COUNTER: 期望 AM17 4血被 EC21 近战3 打至1且存活并真反击4；实际 alive=" + vTgt.IsAlive + " hp=" + vTgt.Health + "/" + vTgt.MaxHealth + " atk=" + vTgt.Attack + " atkInfo=" + atk.HpBefore + "→" + atk.HpAfter);
        if (!warlordsOk) E(fx + "_NOT_HIT_WARLORDS_CHANGED: 双方督军应逐字不变；实际见 _AFTER_PLAY_STATE");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+0 applied0 stunned0 declined0 drift0 ecMultiHealCalls+1 ecMultiHealActual+2 旧v14/v15四计数+0；实际 delta[" + V16AtomDelta(a0, a1) + "]");
        if (!healSignalOk) E(fx + "_NOT_HIT_HEAL_SIGNAL: 期望 EvtKind.Heal 恰1条 Amt2 且 Tally.HealDoneOf(me)+2（唯一口 HealUnit）；实际 healEvents=" + healEv + " amount=" + healAmt + " tallyDelta=" + tallyDelta);
        if (!rngSame) E(fx + "_NOT_HIT_RNG: EC21 Ecstasy 原子自疗0 RNG；期望真攻击/反击围原子 RNG 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望恰2条 atomEvents：Heal.step0(trigger715 ca20固定自疗2 ta20self Health2/5→4/5 实际治疗2 本lane累计healCalls=…) + summary(ability[0] buffHits0 healHits1 实际治疗=…)，无未生效；实际见 atomEventsAfterPlay");
        L(fx + "_RESULT fixture=" + fx + " scenario=ECSTASY card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfterDep) + " baseAttack=" + def.Attack + " baseRanged=" + def.RangedAttack + " baseArmourFromPool=" + def.ArmourFromPool + " baseHealth=" + def.Health + " printedEcstasy=2 printedStimulation=" + u.KwValue("stimulation")
            + " carrierSlot=" + carSlotNow + " targetCard=" + targetId + " targetName=" + (tgtDef.Name ?? "?") + " targetSlot=" + targetSlot + " targetAttack=" + tAtk0 + " targetHpBefore=" + tHp0 + " targetHpAfter=" + vTgt.Health + " targetAlive=" + vTgt.IsAlive + " attackCode=" + atk.Code + " attackKind=" + atk.Kind + " kindOk=" + kindOk + " fallbackRanged=" + atk.FallbackRanged
            + " expectedExec=1 expectedSteps=1 expectedBuffed=0 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedEcMultiHealCalls=1 expectedEcMultiHealActual=2 expectedOldEcHealDelta=0 expectedOldHealFixedDelta=0"
            + " healthBefore=" + hpBase + " maxHealthBefore=" + mhBase + " counterAttackRaw=" + tAtk0 + " carrierArmour=" + armBase + " counterDamageActual=" + expectedCounterActual + " healthAfterHurtBeforeHeal=" + expectedLow + " actualHealed=" + expectedHeal + " healthAfter=" + u.Health + " maxHealthAfter=" + u.MaxHealth + " attackAfter=" + u.Attack + " rangedAfter=" + u.RangedAttack + " armourAfter=" + u.Armor + " tempBuffsAfter=" + V12Tmp(u)
            + " premiseOk=" + premiseOk + " carrierOk=" + carrierOk + " targetSurvivedOk=" + targetSurvivedOk + " warlordsOk=" + warlordsOk + " deltaOk=" + deltaOk + " oldEcHealCountersZeroDelta=" + oldEcZero + " oldHealFixedCountersZeroDelta=" + oldHfZero + " healSignalOk=" + healSignalOk + " healEvents=" + healEv + " healEventAmount=" + healAmt + " tallyDelta=" + tallyDelta
            + " ecMultiHealCallsAfter=" + a1.MultiCalls + " ecMultiHealActualAfter=" + a1.MultiActual + " ecMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " ecMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual)
            + " oldEcHealCallsAfter=" + a1.EcCalls + " oldEcHealedActualAfter=" + a1.EcActual + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual)
            + " oldHealFixedCallsAfter=" + a1.HfCalls + " oldHealFixedActualAfter=" + a1.HfActual + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual)
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " deltaAfterPlay[" + V16AtomDelta(a0, a1) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + V16AtomText(aInit) + "] recordAfterDeploy[" + V16AtomText(aDep) + "] recordAfterAttack[" + V16AtomText(a0) + "] countersAfterPlay[" + V16AtomText(a1) + "]"
            + " carrierAfterDeploy[" + carDeploySnap + "] carrierBeforeAttack[" + carBefore + "] carrierAfterPlay[" + carAfter + "] targetBefore[" + tgtBefore + "] targetAfter[" + tgtAfter + "]"
            + " NOTE=v16_EC21_real_hand_deploy_real_Melee_attack_vs_injected_real_AM17_real_counter4_armour1_to_actual3_5to2_ecstasy_trigger_real_HealUnit2_to_4of5_onlyFixturePrep_clearExhaustedAndCannotAttackThisTurn_like_v14EC24");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V16AtomText(V16AtomNow()));
    }

    // ── ATOM_V16_EC21_STIM：独立新局真部署 EC21 → 真手牌零费战术 ASH56 Inspiring Legacy 点选己方 EC21 → Stimulation710 → AddStats 永久 Ranged+1（5→6）─────────────
    static IEnumerator RunAtomV16Ec21Stimulation(BattleDriver drv)
    {
        string fx = "ATOM_V16_EC21_STIM"; string cardId = "EC21"; string tacticId = "ASH56";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tac = FindCard(tacticId);
        if (def == null || tac == null) { E(fx + ": CardDatabase 缺少真卡 EC21/ASH56 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me); ctx.Players[me].Energy = 40; ctx.Players[me].MaxEnergy = 40;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " attack=" + def.Attack + " ranged=" + def.RangedAttack + " health=" + def.Health + " armourFromPool=" + def.ArmourFromPool + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: " + V16Plan(def));
        L(fx + " tacticDef: id=" + tac.Id + " name=" + tac.Name + " cost=" + tac.Cost + " isUnit=" + tac.IsUnit + " cardType=" + tac.CardType + " targeted=" + tac.Targeted + " desc=" + (tac.Desc ?? ""));
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        V16Atom aInit = V16AtomNow();
        L(fx + " setup: clearedMinions=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " countersInitial[" + V16AtomText(aInit) + "]");
        L(fx + " boardBaseline:" + V7Board(ctx));
        var vCar = new V7Unit { Id = cardId }; int eDep0 = ctx.Players[me].Energy, hDep0 = ctx.Players[me].Hand.Count;
        yield return V12PlayUnit(drv, fx, "CarrierEC21", cardId, vCar);
        if (vCar.U == null || vCar.Slot < 0) { E(fx + ": EC21 真手牌部署失败 ⇒ 如实中止"); yield break; }
        var u = vCar.U; int ecSlot = SlotOf(ctx, me, u);
        V16Atom aDep = V16AtomNow(); int eAfterDep = ctx.Players[me].Energy, hAfterDep = ctx.Players[me].Hand.Count;
        bool deployStats = u.IsAlive && u.Attack == 3 && u.RangedAttack == 5 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5 && u.Has("ecstasy") && u.KwValue("ecstasy") == 2 && u.Has("stimulation") && u.KwValue("stimulation") >= 1 && V12Tmp(u) == 0;
        bool deployOk = vCar.Code == RuleCodes.OK && ecSlot >= 0 && ecSlot != BoardSpec.WarlordSlot && def.Cost == 5 && eAfterDep == eDep0 - 5 && deployStats && V16AtomFrozen(aInit, aDep);
        string carDepSnap = V16Snap(u);
        L(fx + "_AFTER_DEPLOY playCode=" + vCar.Code + " landedSlot=" + ecSlot + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfterDep) + " energy=" + eDep0 + "→" + eAfterDep + " handCount=" + hDep0 + "→" + hAfterDep + " carrier[" + carDepSnap + "] deployOk=" + deployOk + " counters[" + V16AtomText(aDep) + "]");
        if (!deployOk) E(fx + "_NOT_HIT_DEPLOY_BASELINE: 期望 EC21 真手牌部署成功扣5费落非督军格、base atk3/rng5/armour1/hp5/5、印 ecstasy2/stimulation、无Temp、部署零计数零Drift；实际 code=" + vCar.Code + " slot=" + ecSlot + " energy=" + eDep0 + "→" + eAfterDep + " [" + carDepSnap + "] delta[" + V16AtomDelta(aInit, aDep) + "]");
        if (ctx.IsOver || ctx.Active != me || !u.IsAlive) { E(fx + ": after EC21 deploy turn=" + ctx.Turn + " active=" + ctx.Active + " over=" + ctx.IsOver + " alive=" + u.IsAlive + " ⇒ 如实中止"); yield break; }
        int atkBefore = u.Attack, rngAtkBefore = u.RangedAttack, armBefore = u.Armor, hpBefore = u.Health, mhBefore = u.MaxHealth, tmpBefore = V12Tmp(u);
        string carBefore = V16Snap(u), hero0 = V14Snap(wMy), heroFoe0 = V14Snap(wFoe); int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health;
        V16Atom a0 = V16AtomNow(); int e0 = ctx.Players[me].Energy, hand0 = ctx.Players[me].Hand.Count, rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, al0 = ctx.ActionLog.Count, tally0 = ctx.Tally.HealDoneOf(me);
        var inst = AddToHand(ctx, me, tac); int idx = HandIndexOf(ctx, me, inst); int handWithCard = ctx.Players[me].Hand.Count;
        L(fx + " play: tactic=" + tacticId + " handIdx=" + idx + " handCount=" + hand0 + "→" + handWithCard + " energyBefore=" + e0 + " tacticCost=" + tac.Cost + " targetSlot=" + ecSlot + " (chosen=己方 EC21 at own Board[slot]) rngBefore=" + rng0 + " countersBefore[" + V16AtomText(a0) + "] expect exec+1 steps+1 buffed+1 applied0 stunned0 declined0 drift0 ecMultiHealCalls+0 ecMultiHealActual+0 oldEc+0 oldHealFixed+0");
        int code = drv.SimulatePlay(idx, ecSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        V16Atom a1 = V16AtomNow(); int eAfter = ctx.Players[me].Energy, handAfter = ctx.Players[me].Hand.Count, rng1 = ctx.RandomNumbersIndex;
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int healEv = V15HealEventCount(ctx, al0), healAmt = V15HealEventAmount(ctx, al0), tallyDelta = ctx.Tally.HealDoneOf(me) - tally0;
        int rangedTmp = V16NonKeywordRangedTempCount(u);
        bool statsOk = u.IsAlive && u.Attack == atkBefore && u.Attack == 3 && u.RangedAttack == rngAtkBefore + 1 && u.RangedAttack == 6 && u.Armor == armBefore && u.Armor == 1 && u.Health == hpBefore && u.Health == 5 && u.MaxHealth == mhBefore && u.MaxHealth == 5 && u.KwValue("ecstasy") == 2 && u.KwValue("stimulation") >= 1;
        bool noLaneTemp = rangedTmp == 0;
        bool othersSame = wMy.IsAlive && wFoe.IsAlive && wMy.Health == wMyHp0 && wFoe.Health == wFoeHp0 && String.Equals(V14Snap(wMy), hero0, StringComparison.Ordinal) && String.Equals(V14Snap(wFoe), heroFoe0, StringComparison.Ordinal);
        bool energyHandOk = code == RuleCodes.OK && eAfter == e0 && tac.Cost == 0 && eAfter == e0 - tac.Cost && handAfter == handWithCard - 1 && handAfter == hand0;
        bool deltaOk = V16AtomDeltaOk(a0, a1, 1, 1, 1, 0, 0, 0);
        bool oldEcZero = a1.EcCalls == a0.EcCalls && a1.EcActual == a0.EcActual;
        bool oldHfZero = a1.HfCalls == a0.HfCalls && a1.HfActual == a0.HfActual;
        bool noHeal = healEv == 0 && healAmt == 0 && tallyDelta == 0 && a1.MultiCalls == a0.MultiCalls && a1.MultiActual == a0.MultiActual;
        bool rngSame = rng1 == rng0;
        string stepTag = "原子引擎[AddStats]·EC21·stimulation·step0"; string sumTag = "原子引擎[AddStats]·EC21·stimulation：v16 EC21 单步按 truth ability[1] 结算完成（buffHits=1 healHits=0，实际治疗=";
        bool atomTextOk = atomCast.IndexOf(stepTag, StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("trigger 710 → ca40 buffSelf 永久 addStats melee+0 ranged+1 armour+0 health+0（fold=1；truth 同行 heal{2,2} 是 ca40 不读休眠残键，只入闸/投影、⛔不治疗）", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("Attack 3→3 RangedAttack 5→6 Armour 1→1 Health 5/5→5/5", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("本lane累计 healCalls=", StringComparison.Ordinal) >= 0 && atomCast.IndexOf(" healed=", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(sumTag, StringComparison.Ordinal) >= 0 && V13Occurrences(atomCast, "原子引擎[") == 2 && atomCast.IndexOf("✗未生效", StringComparison.Ordinal) < 0;
        bool afterOk = statsOk && noLaneTemp && othersSame && energyHandOk && deltaOk && noHeal && rngSame && oldEcZero && oldHfZero && atomTextOk;
        string carAfter = V16Snap(u);
        L(fx + "_AFTER_PLAY playCode=" + code + " tactic=ASH56 cost=" + tac.Cost + " energy=" + e0 + "→" + eAfter + " handCount=" + handAfter + " expectedExec=1 expectedSteps=1 expectedBuffed=1 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedEcMultiHealCallsDelta=0 expectedEcMultiHealActualDelta=0 expectedOldEcDelta=0 expectedOldHealFixedDelta=0"
            + " attack=" + atkBefore + "→" + u.Attack + " ranged=" + rngAtkBefore + "→" + u.RangedAttack + " armour=" + armBefore + "→" + u.Armor + " health=" + hpBefore + "/" + mhBefore + "→" + u.Health + "/" + u.MaxHealth + " tempBuffsAfter=" + V12Tmp(u) + " nonKeywordRangedTempBuffs=" + rangedTmp
            + " statsOk=" + statsOk + " noLaneTemp=" + noLaneTemp + " othersSame=" + othersSame + " energyHandOk=" + energyHandOk + " deltaOk=" + deltaOk + " delta[" + V16AtomDelta(a0, a1) + "] noHeal=" + noHeal + " healEvents=" + healEv + " tallyDelta=" + tallyDelta + " oldEcZero=" + oldEcZero + " oldHealFixedZero=" + oldHfZero + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " countersBefore[" + V16AtomText(a0) + "] countersAfter[" + V16AtomText(a1) + "]");
        L(fx + "_AFTER_PLAY_STATE carrierEC21[" + carAfter + "] myWarlord[" + V14Snap(wMy) + "] foeWarlord[" + V14Snap(wFoe) + "]");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        L(fx + "_HEAL_COUNTERS ecMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " ecMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual) + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual) + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual) + " (AddStats路不调 HealUnit；truth heal{2,2}休眠未施放)");
        if (code != RuleCodes.OK) E(fx + "_NOT_HIT_PLAY_CODE: ASH56 真手牌自然出牌返回 " + code + "（期望0）");
        if (!energyHandOk) E(fx + "_NOT_HIT_COST_HAND: 期望 ASH56 真手牌0费、能量 " + e0 + " 不变、手牌 " + handWithCard + "→" + (handWithCard - 1) + "（回到 " + hand0 + "）；实际 code=" + code + " energy=" + e0 + "→" + eAfter + " hand=" + handWithCard + "→" + handAfter);
        if (!statsOk) E(fx + "_NOT_HIT_EC21_STIMULATION: 期望 EC21 RangedAttack 5→6 永久、Attack3/Armour1/Health5/MaxHealth5/ecstasy2/stimulation不变；实际[" + carAfter + "]");
        if (!noLaneTemp) E(fx + "_NOT_HIT_LANE_TEMP: EC21 v16 AddStats 应永久改 RangedAttack、不产生非关键词 ranged TempBuff；实际 nonKeywordRangedTempBuffs=" + rangedTmp + " [" + carAfter + "]");
        if (!othersSame) E(fx + "_NOT_HIT_WARLORDS_CHANGED: 双方督军应逐字不变；实际见 _AFTER_PLAY_STATE");
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta exec+1 steps+1 buffed+1 applied0 stunned0 declined0 drift0 ecMultiHealCalls+0 ecMultiHealActual+0 旧v14/v15四计数+0；实际 delta[" + V16AtomDelta(a0, a1) + "]");
        if (!noHeal) E(fx + "_NOT_HIT_DORMANT_HEAL_CAST: EC21 ab1 的 truth heal{2,2} 是 ca40 不读休眠残键，运行期无治疗投影；期望无 Heal事件/Tally0/ecMultiHeal计数不增；实际 healEvents=" + healEv + " amount=" + healAmt + " tallyDelta=" + tallyDelta + " ecMultiCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " ecMultiActualDelta=" + (a1.MultiActual - a0.MultiActual));
        if (!rngSame) E(fx + "_NOT_HIT_RNG: v16 AddStats 0 RNG；期望围原子 rng 不变，实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望恰2条 atomEvents：AddStats.step0(trigger710 ca40永久 ranged+1、休眠heal不治疗、RangedAttack5→6) + summary(ability[1] buffHits1 healHits0)，无未生效；实际见 atomEventsAfterPlay");
        bool endOk = false; V16Atom aEnd = a1; string carEnd = carAfter; int endHealth = -1, tempEnd = -1, rangedTmpEnd = -1;
        if (ctx.Active == me && !ctx.IsOver)
        {
            int evEnd = ctx.Events.Count;
            // 测试预备（仅夹具，不改产品）：afterPlay 读数已采集。仅把 EC21 当前生命抬到 MaxHealth+8 以扛过对手回合开始 Talent 的环境伤害；不改攻/远/甲/上限/临时增益/计数，不用于 afterPlay 读数。
            int hpBeforeEndPrep = u.Health; u.Health = u.MaxHealth + 8;
            L(fx + "_FIXTURE_ENDTURN_SURVIVAL_PREP hpBefore=" + hpBeforeEndPrep + " → " + u.Health + " MaxHealth=" + u.MaxHealth + " unchanged NOTE=only_Health_boost_fixture_prep_to_survive_opponentTurnStart_talent_same_as_v14EC24; reads_afterPlay_were_taken_before_this");
            V7FinishOwnTurn(drv);
            aEnd = V16AtomNow(); carEnd = V16Snap(u); endHealth = u.Health; tempEnd = V12Tmp(u); rangedTmpEnd = V16NonKeywordRangedTempCount(u);
            bool kept = u.IsAlive && u.Attack == 3 && u.RangedAttack == 6 && u.Armor == 1 && u.MaxHealth == 5 && rangedTmpEnd == 0;
            bool frozen = V16AtomFrozen(a1, aEnd) && AtomEngineEvents(ctx, evEnd).IndexOf("原子引擎[", StringComparison.Ordinal) < 0;
            endOk = kept && frozen;
            L(fx + "_AFTER_ENDTURN carrierEC21[" + carEnd + "] active=" + ctx.Active + " turn=" + ctx.Turn + " over=" + ctx.IsOver + " endHealth=" + endHealth + " tempBuffsAfterEndTurn=" + tempEnd + " nonKeywordRangedTempBuffs=" + rangedTmpEnd + " permanentRanged6Kept=" + kept + " allCountersFrozen=" + frozen + " deltaEnd[" + V16AtomDelta(a1, aEnd) + "] counters[" + V16AtomText(aEnd) + "]");
            if (!endOk) E(fx + "_NOT_HIT_ENDTURN_KEPT: EndTurn 后 EC21 应仍存活且 Attack3/RangedAttack6/Armour1/MaxHealth5/无本lane TempBuff（Ranged6 为永久，非 ASH56 的限时 shuriken）且全部计数/旧计数冻结、无新原子日志；实际[" + carEnd + "] delta[" + V16AtomDelta(a1, aEnd) + "] endEvents[" + AtomEngineEvents(ctx, evEnd) + "]");
        }
        L(fx + "_RESULT fixture=" + fx + " scenario=STIMULATION card=" + cardId + " cardName=" + (def.Name ?? "?") + " tactic=" + tacticId + " tacticName=" + (tac.Name ?? "?") + " cost=" + def.Cost + " tacticCost=" + tac.Cost + " costPaid=" + (eDep0 - eAfterDep) + " baseAttack=" + def.Attack + " baseRanged=" + def.RangedAttack + " baseArmourFromPool=" + def.ArmourFromPool + " baseHealth=" + def.Health + " printedEcstasy=2 printedStimulation=" + u.KwValue("stimulation")
            + " carrierSlot=" + ecSlot + " targetTacticChosen=EC21 targetSlot=" + ecSlot + " expectedExec=1 expectedSteps=1 expectedBuffed=1 expectedApplied=0 expectedStunned=0 expectedDeclined=0 expectedDrift=0 expectedEcMultiHealCallsDelta=0 expectedEcMultiHealActualDelta=0 expectedOldEcHealDelta=0 expectedOldHealFixedDelta=0"
            + " playCode=" + code + " energy=" + e0 + "→" + eAfter + " handCount=" + handWithCard + "→" + handAfter + " attackBefore=" + atkBefore + " attackAfter=" + u.Attack + " rangedBefore=" + rngAtkBefore + " rangedAfter=" + u.RangedAttack + " armourBefore=" + armBefore + " armourAfter=" + u.Armor + " healthBefore=" + hpBefore + " healthAfter=" + u.Health + " maxHealthBefore=" + mhBefore + " maxHealthAfter=" + u.MaxHealth
            + " tempBuffsAfterPlay=" + V12Tmp(u) + " nonKeywordRangedTempBuffsAfterPlay=" + rangedTmp + " statsOk=" + statsOk + " noLaneTemp=" + noLaneTemp + " othersSame=" + othersSame + " energyHandOk=" + energyHandOk + " deltaOk=" + deltaOk + " dormantHealNotCastOk=" + noHeal + " healEvents=" + healEv + " healEventAmount=" + healAmt + " tallyDelta=" + tallyDelta + " oldEcHealCountersZeroDelta=" + oldEcZero + " oldHealFixedCountersZeroDelta=" + oldHfZero
            + " ecMultiHealCallsAfter=" + a1.MultiCalls + " ecMultiHealActualAfter=" + a1.MultiActual + " ecMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " ecMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual)
            + " oldEcHealCallsAfter=" + a1.EcCalls + " oldEcHealedActualAfter=" + a1.EcActual + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual)
            + " oldHealFixedCallsAfter=" + a1.HfCalls + " oldHealFixedActualAfter=" + a1.HfActual + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual)
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk + " endTurnKeptOk=" + endOk + " endHealthAfterPrepAndOpponentTurnStart=" + endHealth + " tempBuffsAfterEndTurn=" + tempEnd + " nonKeywordRangedTempBuffsAfterEndTurn=" + rangedTmpEnd
            + " deltaAfterPlay[" + V16AtomDelta(a0, a1) + "] deltaAfterEndTurn[" + V16AtomDelta(a1, aEnd) + "] atomEventsAfterPlay=[" + atomCast + "] countersInitial[" + V16AtomText(aInit) + "] recordAfterDeploy[" + V16AtomText(aDep) + "] countersAfterPlay[" + V16AtomText(a1) + "] recordAfterEndTurn[" + V16AtomText(aEnd) + "]"
            + " carrierAfterDeploy[" + carDepSnap + "] carrierBeforePlay[" + carBefore + "] carrierAfterPlay[" + carAfter + "] carrierAfterEndTurn[" + carEnd + "]"
            + " NOTE=v16_EC21_real_hand_deploy_real_tactic_ASH56_Stimulation710_to_permanent_Ranged1_5to6_only_afterPlay_has_dormantHealIgnored; endTurnSection_adds_only_Health_boost_after_afterPlay_readings_like_v14EC24_to_survive_opponentTurnStart_talent; no_other_attributes_changed");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V16AtomText(V16AtomNow()));
    }
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    //  会话500 · 第十二棒 · 原子引擎 v17 lane `keyword_unit_summon_fixed`（owner `atom_summon_fixed`；真手牌真发射链定向 L2）
    //  四场景（真池 CardDatabase.Load + live truth；AtomEngine v17 已冻结）：

    //    ATOM_V17_SAU28  Ghost Ark（可见 Sautekh 常规部队，真费7，攻5/远5/甲0/血9；ab0 Artifice560→ca70→[SAU5 Necron Warrior 2/2/2/0]；ab1 Talent 归旧 TalentGrant）
    //      EnsureMyTurn → RaiseEnergy20 → V11ClearMinions → 真手牌 V12PlayUnit(SAU28)（真部署，能量20→13；部署本身不触发 Artifice/不召唤）→
    //      真 CardDatabase 旁观 SW5 Hunting Wolf 测试注入己方远处空格（不走部署事件、不占邻格）→ _BEFORE_TRIGGER →
    //      真手牌 AddToHand(ASH56 Inspiring Legacy 0费) → drv.SimulatePlay(idx, caster实际槽) → 真 PlayTacticCore → BroadcastTacticPlayed→FireTriggerOnSide(artifice) → Atom v17。
    //      期望：新 SAU5 出现在 caster 相邻格（NextSlotToCard=贴施法者向外邻格）、OwnerSeat=my、Attack2/Ranged2/Armour0/Health2/Max2、Alive、非残骸、非伏击、新 InstanceId；
    //      计数 delta exec+1 steps+1 runs+1 summoned+1 applied0 stunned0 buffed0 declined0 drift0，v14/v15/v16旧计数+0、旧owner(Unstable/Talent/Codex)+0；RNG不变；atomEvents 恰2条（B115 step chosenAbility70/召出1个/1轮/己方侧/cap0 + v17 summary 固定模板SAU5/trigger560/实际召出1个）；
    //      caster 数值 5/5/0/9 不变仅承受 ASH56 明示的 shuriken 增益（夹具不改）；SW5旁观与双方督军全文逐字不变。结束后不 EndTurn/不跑 AI。
    //    ATOM_V17_SAU34  Monolith（同族 Artifice，可见 Sautekh 常规部队，真费10，攻8/远10/甲3/血10；**ab1 Artifice560**→ca70→[SAU5]；ab0 Talent 归旧 TalentGrant）
    //      流程同 SAU28；部署能量20→10；新 SAU5 相邻格 owner=my 2/2/2/0；delta 同上；旧 owner 计数不增（本场景不推进回合，Talent 未执行；夹具只核 delta=0）。
    //    ATOM_V17_GOF61  Rukkatrukk Squigbuggy（可见 Goff 常规部队，真费6，攻3/远5/甲1/血5，Strike；ab0 Strike580→ca70→[GOF3 Bomb Squig 2/0/2/0]；ab1 Unstable 归旧 Unstable81）
    //      EnsureMyTurn → RaiseEnergy20 → 清盘 → 真手牌 V12PlayUnit(GOF61)（20→14；部署当刻不召唤、Unstable不执行）→
    //      夹具预备（明示仅夹具、非自然可达，同 v14 EC24/v16 EC21）：只清新上场 Exhausted+CannotAttackThisTurn 两位，**保留 SummonSickness**，只打敌方部队不走督军；
    //      注入真敌卡 TL6 Biovore（攻1/远3/甲0/血4，无静态trait；只作挨打/反击见证，不走敌方出牌；其自身 TurnEnd 能力本场景不会到回合末）到敌方 slot6；己方远处注入旁观真 SW5。
    //      真 Player V12DoAttack(melee, targetSlotOverride=6) → SimulateOpenCommand/SimulateCommand(Melee)/SimulateResolve → 真 DeclareAttack → 近战3 + Strike580 → Atom v17。
    //      期望：目标 TL6 4→1 仍存活并反击（近战Attack1），GOF61 5→4 仍存活且仍在原槽（攻3/远5/甲1/Max5不变）；新 GOF3 相邻格 Owner=my、2/0/2/0、alive、非残骸、非伏击、新 InstanceId；
    //      delta exec+1 steps+1 runs+1 summoned+1 其它0；旧 Unstable81执行计数 delta0（GOF61未死；GOF3自带Unstable未触发）；RNG相对（仅记录，真攻击若耗骰如实，不拿 RNG同 当通过条件）；atomEvents 恰2条（B115 step + v17 summary 固定模板GOF3/trigger580/实际召出1个）。
    //    ATOM_V17_UM17   Primaris Impulsor（可见 Ultramarines 常规部队，真费5，攻3/远3/甲0/血6，Codex；唯一 ability Codex145→ca70→[UM6 Primaris Intercessor 2/2/3/0]）
    //      EnsureMyTurn → RaiseEnergy20 → 夹具把能量设为恰好5/20 → 清盘 → _BEFORE_TRIGGER(预打状态) → 真手牌 V12PlayUnit(UM17)：真 PlayCard 5费使法力5→0 → 真 CheckCodex → FireTriggerAt(codex) → Atom v17（同一次 SimulatePlay 内完成部署与 Codex 触发，故 _AFTER_DEPLOY 为返回后状态并注明同拍）。
    //      期望：真扣5能量5→0；新 UM6 相邻格 Owner=my、2/2/3/0、alive、非残骸、非伏击、新 InstanceId；delta exec+1 steps+1 runs+1 summoned+1 其它0；旧 Codex145 owner执行计数 delta0（只UM82）；RNG不变；atomEvents恰2条（B115 step + v17 summary 固定模板UM6/trigger145/实际召出1个）。
    //  · 只读观测：RuleCore.StructuredAtom*ForTest / StructuredAtomSummonFixedRunsForTest / StructuredAtomSummonFixedSummonedForTest / StructuredAtomSummonFixedSnapshotForTest / 旧 owner ExecutionsForTest / UnitState公开状态 / ctx.Events。
    //  · 日志：每场景 `_AFTER_DEPLOY`、`_BEFORE_TRIGGER`、`_AFTER_PLAY`、`_AFTER_PLAY_STATE`、`boardAfter:`、`atomEventsAfterPlay:`、`_RESULT`（countersInitial/countersBeforeTrigger/countersAfterPlay + deltaAfterPlay + 新lane独立计数delta + 旧计数delta + 关键布尔）；失败 `_NOT_HIT_*` 如实中止/记录，绝不伪造。仅定向 L2 证据，不是批验收/核销。
    // ═══════════════════════════════════════════════════════════════════════════════════════════════
    sealed class V17Atom
    {
        public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift, Runs, Summoned, EcCalls, EcActual, HfCalls, HfActual, MultiCalls, MultiActual, UExec, TExec, CExec;
    }

    static V17Atom V17AtomNow()
    {
        return new V17Atom
        {
            Exec = RuleCore.StructuredAtomExecutionsForTest, Applied = RuleCore.StructuredAtomAppliedForTest,
            Stunned = RuleCore.StructuredAtomStunnedForTest, Buffed = RuleCore.StructuredAtomBuffedForTest,
            Steps = RuleCore.StructuredAtomStepsForTest, Declined = RuleCore.StructuredAtomDeclinedForTest,
            Drift = RuleCore.StructuredAtomDriftRejectsForTest,
            Runs = RuleCore.StructuredAtomSummonFixedRunsForTest, Summoned = RuleCore.StructuredAtomSummonFixedSummonedForTest,
            EcCalls = RuleCore.StructuredAtomEcHealCallsForTest, EcActual = RuleCore.StructuredAtomEcHealActualForTest,
            HfCalls = RuleCore.StructuredAtomHealFixedCallsForTest, HfActual = RuleCore.StructuredAtomHealFixedActualForTest,
            MultiCalls = RuleCore.StructuredAtomEcMultiHealCallsForTest, MultiActual = RuleCore.StructuredAtomEcMultiHealActualForTest,
            UExec = RuleCore.StructuredUnstable81ExecutionsForTest, TExec = RuleCore.StructuredTalentGrantExecutionsForTest, CExec = RuleCore.StructuredCodex145ExecutionsForTest,
        };
    }

    static string V17AtomText(V17Atom c)
    {
        if (c == null) return "null";
        return "executions=" + c.Exec + " applied=" + c.Applied + " stunned=" + c.Stunned + " buffed=" + c.Buffed + " steps=" + c.Steps + " declined=" + c.Declined + " drift=" + c.Drift
             + " runs=" + c.Runs + " summoned=" + c.Summoned
             + " ecHealCalls=" + c.EcCalls + " ecHealedActual=" + c.EcActual + " healFixedCalls=" + c.HfCalls + " healFixedActual=" + c.HfActual + " ecMultiHealCalls=" + c.MultiCalls + " ecMultiHealActual=" + c.MultiActual
             + " unstable81Executions=" + c.UExec + " talentGrantExecutions=" + c.TExec + " codex145Executions=" + c.CExec;
    }

    static string V17AtomDelta(V17Atom b, V17Atom a)
    {
        if (b == null || a == null) return "null";
        return "exec" + Gof72UiSigned(a.Exec - b.Exec) + " steps" + Gof72UiSigned(a.Steps - b.Steps) + " applied" + Gof72UiSigned(a.Applied - b.Applied) + " stunned" + Gof72UiSigned(a.Stunned - b.Stunned) + " buffed" + Gof72UiSigned(a.Buffed - b.Buffed)
             + " declined" + Gof72UiSigned(a.Declined - b.Declined) + " drift" + Gof72UiSigned(a.Drift - b.Drift) + " runs" + Gof72UiSigned(a.Runs - b.Runs) + " summoned" + Gof72UiSigned(a.Summoned - b.Summoned)
             + " ecHealCalls" + Gof72UiSigned(a.EcCalls - b.EcCalls) + " ecHealedActual" + Gof72UiSigned(a.EcActual - b.EcActual) + " healFixedCalls" + Gof72UiSigned(a.HfCalls - b.HfCalls) + " healFixedActual" + Gof72UiSigned(a.HfActual - b.HfActual)
             + " ecMultiHealCalls" + Gof72UiSigned(a.MultiCalls - b.MultiCalls) + " ecMultiHealActual" + Gof72UiSigned(a.MultiActual - b.MultiActual)
             + " unstable81Executions" + Gof72UiSigned(a.UExec - b.UExec) + " talentGrantExecutions" + Gof72UiSigned(a.TExec - b.TExec) + " codex145Executions" + Gof72UiSigned(a.CExec - b.CExec);
    }

    /// <summary>v17 期望增量：exec/steps/runs/summoned 照给；applied/stunned/buffed/drift 恒0；旧 v14/v15/v16 Heal 六计数与旧 owner Unstable81/TalentGrant/Codex145 三计数 delta 恒0。</summary>
    static bool V17AtomDeltaOk(V17Atom b, V17Atom a, int expectedExec, int expectedSteps, int expectedRuns, int expectedSummoned, int expectedDeclined)
    {
        if (b == null || a == null) return false;
        return a.Exec - b.Exec == expectedExec && a.Steps - b.Steps == expectedSteps && a.Runs - b.Runs == expectedRuns && a.Summoned - b.Summoned == expectedSummoned && a.Declined - b.Declined == expectedDeclined
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Buffed - b.Buffed == 0 && a.Drift - b.Drift == 0
            && a.EcCalls - b.EcCalls == 0 && a.EcActual - b.EcActual == 0 && a.HfCalls - b.HfCalls == 0 && a.HfActual - b.HfActual == 0 && a.MultiCalls - b.MultiCalls == 0 && a.MultiActual - b.MultiActual == 0
            && a.UExec - b.UExec == 0 && a.TExec - b.TExec == 0 && a.CExec - b.CExec == 0;
    }

    static bool V17AtomFrozen(V17Atom b, V17Atom a) { return V17AtomDeltaOk(b, a, 0, 0, 0, 0, 0); }

    static string V17Snap(UnitState u)
    {
        if (u == null) return "unit=null";
        return "instanceId=" + u.InstanceId + " " + V14Snap(u) + " ownerSeat=" + u.OwnerSeat + " summonSickness=" + (u.SummonSickness ? 1 : 0) + " faceDown=" + (u.FaceDown ? 1 : 0) + " isWarlord=" + (u.IsWarlord ? 1 : 0);
    }

    /// <summary>打印值四维核对（不含临时增益/Exhausted）：真 CardDef Attack/Ranged/Health/MaxHealth/护甲KwValue 逐项相等且存活。</summary>
    static bool V17PrintedStatsOk(UnitState u, CardDef def)
    {
        return u != null && u.Card != null && def != null && u.Card.Id == def.Id && u.IsAlive && u.Attack == def.Attack && u.RangedAttack == def.RangedAttack && u.Armor == def.KwValue("armour") && u.Health == def.Health && u.MaxHealth == def.Health;
    }

    static int V17CountNonWarlord(BattleContext ctx, int seat)
    {
        int n = 0; for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[seat].Board[s]; if (u != null && !u.IsWarlord) n++; } return n;
    }

    static int V17CountCard(BattleContext ctx, int seat, string id)
    {
        int n = 0; for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[seat].Board[s]; if (u != null && !u.IsWarlord && u.Card != null && u.Card.Id == id) n++; } return n;
    }

    static UnitState V17FirstCard(BattleContext ctx, int seat, string id)
    {
        for (int s = 0; s < BoardSpec.Size; s++) { var u = ctx.Players[seat].Board[s]; if (u != null && !u.IsWarlord && u.Card != null && u.Card.Id == id) return u; }
        return null;
    }

    static int V17PickFarFreeSlot(BattleContext ctx, int seat, int casterSlot, int avoidSlot)
    {
        int[] order = { 8, 7, 6, 5, 1, 0 };
        for (int i = 0; i < order.Length; i++) { int s = order[i]; if (s == casterSlot || s == avoidSlot || s == BoardSpec.WarlordSlot) continue; if (BoardSpec.IsValid(s) && ctx.Players[seat].Board[s] == null) return s; }
        return -1;
    }

    static string V17Plan(CardDef c, string keyword)
    {
        if (c == null) return "card=null";
        bool owns = RuleCore.StructuredAtomOwnsSummonFixedForTest(c, keyword);
        var snaps = RuleCore.StructuredAtomSummonFixedSnapshotForTest(c, keyword);
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        string plan = s == null ? "null" : "owner=" + s.Owner + "/lane=" + s.Lane + "/atom=" + s.Atom + "/kw=" + s.Keyword + "/trig=" + s.TriggerNumber + "/ab=" + s.AbilityIndex + "/lg=" + s.LogicIndex + "/ca=" + s.Ca + "/shape=" + s.Shape + "/tmpl=" + s.TemplateId + "/pa=" + s.PlayersAffected + "/cap=" + s.CreateAtPos + "/mv=" + s.MoveToPos + "/all=" + s.SummonAllTargets + "/enemy=" + s.IsForEnemy + "/choose=" + s.ChooseCardInPlay + "/keep=" + s.KeepEffects + "/cem=" + s.ShouldRemoveFromCemetery + "/fm=" + s.FurtherMultiplier + "/repeats=" + s.Repeats;
        return "ownsSummonFixed[" + keyword + "]=" + owns + " snapshots=" + (snaps != null ? snaps.Length : -1) + " genericSnapshots=" + RuleCore.StructuredAtomSnapshotForTest(c).Length + " oldOwnsHealFixed=" + RuleCore.StructuredAtomOwnsHealFixedForTest(c) + " oldOwnsEcMulti=" + (RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "stimulation")) + " snapshot=[" + plan + "]";
    }

    // ── ATOM_V17_SAU28 / ATOM_V17_SAU34：真手牌部署 SAU28/SAU34 → 真零费战术 ASH56 Inspiring Legacy 点选施法者 → Artifice560 → v17 贴邻召出 SAU5 ─────────────
    static IEnumerator RunAtomV17SummonArtifice(BattleDriver drv, string fx, string cardId, string tmplId, string keyword, int expectedTrigger)
    {
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tmplDef = FindCard(tmplId); var tacticDef = FindCard("ASH56"); var bystanderDef = FindCard("SW5");
        if (def == null || tmplDef == null || tacticDef == null || bystanderDef == null) { E(fx + ": CardDatabase 缺少真卡 " + cardId + "/" + tmplId + "/ASH56/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string heroMy0 = V17Snap(wMy), heroFoe0 = V17Snap(wFoe);
        V17Atom aInit = V17AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " attack=" + def.Attack + " ranged=" + def.RangedAttack + " health=" + def.Health + " armourFromPool=" + def.ArmourFromPool + " armourKw=" + def.KwValue("armour") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " templateDef: id=" + tmplDef.Id + " name=" + tmplDef.Name + " cost=" + tmplDef.Cost + " attack=" + tmplDef.Attack + " ranged=" + tmplDef.RangedAttack + " health=" + tmplDef.Health + " armourKw=" + tmplDef.KwValue("armour"));
        L(fx + " tacticDef: id=" + tacticDef.Id + " name=" + tacticDef.Name + " cost=" + tacticDef.Cost + " desc=" + (tacticDef.Desc ?? ""));
        L(fx + " planReadOnly: " + V17Plan(def, keyword));
        L(fx + " setup: clearedMinions=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " countersInitial[" + V17AtomText(aInit) + "]");
        L(fx + " boardBaseline:" + V7Board(ctx));
        var vCar = new V7Unit { Id = cardId }; int eDep0 = ctx.Players[me].Energy, hDep0 = ctx.Players[me].Hand.Count;
        yield return V12PlayUnit(drv, fx, "Caster" + cardId, cardId, vCar);
        if (vCar.U == null || vCar.Slot < 0 || ctx.IsOver) { E(fx + "_NOT_HIT_DEPLOY: " + cardId + " 真手牌部署失败或战斗已结束 code=" + vCar.Code + " slot=" + vCar.Slot + " over=" + (ctx == null || ctx.IsOver) + " countersNow[" + V17AtomText(V17AtomNow()) + "] ⇒ 如实中止"); yield break; }
        var caster = vCar.U; int casterSlot = SlotOf(ctx, me, caster);
        int eAfterDep = ctx.Players[me].Energy, hAfterDep = ctx.Players[me].Hand.Count;
        V17Atom aDep = V17AtomNow();
        bool deployStats = V17PrintedStatsOk(caster, def);
        bool deployOk = vCar.Code == RuleCodes.OK && casterSlot >= 0 && casterSlot != BoardSpec.WarlordSlot && eDep0 == 20 && eAfterDep == 20 - def.Cost && hAfterDep == hDep0 && deployStats && V17AtomFrozen(aInit, aDep);   // 会话500 主对话修：hDep0 在 V12PlayUnit 前采；该 helper 内部先 AddToHand(+1) 再真打出(−1) ⇒ 相对夹具前手数净不变（真 Player 首跑 3 卡 handCount 5→5/5→5/7→7，deployStats 与计数均 True，原 hDep0-1 期望系夹具笔误）
        string casterDeploySnap = V17Snap(caster);
        L(fx + "_AFTER_DEPLOY playCode=" + vCar.Code + " landedSlot=" + casterSlot + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfterDep) + " energy=" + eDep0 + "→" + eAfterDep + " handCount=" + hDep0 + "→" + hAfterDep + " caster[" + casterDeploySnap + "] deployStatsOk=" + deployStats + " deployOk=" + deployOk + " countersAfterDeploy[" + V17AtomText(aDep) + "] NOTE=unitDeployAloneDoesNotFireArtifice_v17CountersMustBeZero");
        if (!deployOk) { E(fx + "_NOT_HIT_DEPLOY_BASELINE: 期望 " + cardId + " 真手牌部署 code=0、能量20→" + (20 - def.Cost) + "、实付" + def.Cost + "、落非督军格、打印四维一致、部署零计数零Drift；实际 code=" + vCar.Code + " slot=" + casterSlot + " energy=" + eDep0 + "→" + eAfterDep + " paid=" + (eDep0 - eAfterDep) + " [" + casterDeploySnap + "] delta[" + V17AtomDelta(aInit, aDep) + "]"); yield break; }
        if (ctx.Active != me || !caster.IsAlive) { E(fx + "_NOT_HIT_AFTER_DEPLOY: active=" + ctx.Active + " my=" + me + " casterAlive=" + caster.IsAlive + " ⇒ 如实中止"); yield break; }
        int expectedAdj = RuleCore.NextSlotToCard(ctx, me, caster);
        int bySlot = V17PickFarFreeSlot(ctx, me, casterSlot, expectedAdj);
        var bystander = bySlot >= 0 ? V11InjectEnemyUnit(ctx, me, bySlot, bystanderDef) : null;
        if (bystander == null) { E(fx + "_NOT_HIT_BYSTANDER_SETUP: 无法为己方旁观 SW5 找到远处空格 casterSlot=" + casterSlot + " expectedAdj=" + expectedAdj + " ⇒ 如实中止"); yield break; }
        string bystander0 = V17Snap(bystander);
        var tacInst = AddToHand(ctx, me, tacticDef); int tacIdx = HandIndexOf(ctx, me, tacInst);
        int eBef = ctx.Players[me].Energy, hBef = ctx.Players[me].Hand.Count, eMaxBef = ctx.Players[me].MaxEnergy;
        V17Atom a0 = V17AtomNow(); int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        L(fx + "_BEFORE_TRIGGER triggerKind=Artifice560 tactic=ASH56 tacticHandIdx=" + tacIdx + " chosenCasterSlot=" + casterSlot + " expectedAdjacentCandidate=" + expectedAdj + " energy=" + eBef + "/" + eMaxBef + " handCount=" + hBef + " rngBefore=" + rng0 + " countersBeforePlay[" + V17AtomText(a0) + "] caster[" + V17Snap(caster) + "] bystanderSW5[slot=" + bySlot + " " + bystander0 + "] myWarlord[" + V17Snap(wMy) + "] foeWarlord[" + V17Snap(wFoe) + "]");
        int code2 = drv.SimulatePlay(tacIdx, casterSlot);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        V17Atom a1 = V17AtomNow(); int rng1 = ctx.RandomNumbersIndex;
        string atomCast = AtomEngineEvents(ctx, ev0);
        int eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        var born = V17FirstCard(ctx, me, tmplId); int bornSlot = SlotOf(ctx, me, born);
        bool numericCaster = ReferenceEquals(ctx.Players[me].Board[casterSlot], caster) && caster.IsAlive && caster.Attack == def.Attack && caster.RangedAttack == def.RangedAttack && caster.Armor == def.KwValue("armour") && caster.Health == def.Health && caster.MaxHealth == def.Health;
        bool bystanderOk = bystander != null && ReferenceEquals(ctx.Players[me].Board[bySlot], bystander) && String.Equals(V17Snap(bystander), bystander0, StringComparison.Ordinal);
        bool heroesOk = wMy != null && wFoe != null && String.Equals(V17Snap(wMy), heroMy0, StringComparison.Ordinal) && String.Equals(V17Snap(wFoe), heroFoe0, StringComparison.Ordinal);
        bool adjacentOk = born != null && bornSlot == expectedAdj && bornSlot != casterSlot && bornSlot != BoardSpec.WarlordSlot && Math.Abs(bornSlot - casterSlot) == 1;
        bool bornStatsOk = born != null && born.Card != null && born.Card.Id == tmplId && V17PrintedStatsOk(born, tmplDef) && !born.IsRemnant && !born.FaceDown && born.OwnerSeat == me && !born.IsWarlord;
        bool newInstanceOk = born != null && caster != null && born.InstanceId != caster.InstanceId && !ReferenceEquals(born, caster);
        bool countOk = V17CountCard(ctx, me, tmplId) == 1 && V17CountCard(ctx, foe, tmplId) == 0 && V17CountNonWarlord(ctx, me) == 3 && V17CountNonWarlord(ctx, foe) == 0;
        bool energyHandOk = code2 == RuleCodes.OK && eAfter == eBef && eAfter == 20 - def.Cost && hAfter == hBef - 1 && hBef == hDep0 + 1;
        bool deltaOk = V17AtomDeltaOk(a0, a1, 1, 1, 1, 1, 0);
        bool rngSame = rng1 == rng0;
        string pref = "原子引擎[SummonUnit]·" + cardId + "·" + keyword;
        bool atomTextOk = atomCast.IndexOf(pref + "·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("chosenAbility 70", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("召出 1 个", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("1 轮", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("己方侧", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("createAtPos = 0", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(pref + "：v17 summon_fixed", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("固定模板 " + tmplId, StringComparison.Ordinal) >= 0 && atomCast.IndexOf("trigger " + expectedTrigger, StringComparison.Ordinal) >= 0 && atomCast.IndexOf("实际召出 1 个", StringComparison.Ordinal) >= 0
            && V13Occurrences(atomCast, "原子引擎[") == 2 && atomCast.IndexOf("原子引擎[Heal]", StringComparison.Ordinal) < 0 && atomCast.IndexOf("原子引擎[AddStats]", StringComparison.Ordinal) < 0 && atomCast.IndexOf("NOT_HIT", StringComparison.Ordinal) < 0;
        bool afterOk = deployOk && numericCaster && bystanderOk && heroesOk && adjacentOk && bornStatsOk && newInstanceOk && countOk && energyHandOk && deltaOk && rngSame && atomTextOk;
        string casterAfter = V17Snap(caster);
        string bornAfter = born != null ? ("slot=" + bornSlot + " " + V17Snap(born)) : "slot=-1 unit=null";
        L(fx + "_AFTER_PLAY playCode=" + code2 + " energy=" + eBef + "→" + eAfter + " handCount=" + hBef + "→" + hAfter + " casterSlot=" + casterSlot + " expectedAdjacent=" + expectedAdj + " bornSlot=" + bornSlot + " bornCard=" + (born != null && born.Card != null ? born.Card.Id : "null")
            + " expectedExecutions=1 expectedSteps=1 expectedRuns=1 expectedSummoned=1 expectedApplied=0 expectedStunned=0 expectedBuffed=0 expectedDeclined=0 expectedDrift=0"
            + " casterNumericOk=" + numericCaster + " bystanderOk=" + bystanderOk + " warlordsUnchanged=" + heroesOk + " adjacentOk=" + adjacentOk + " bornStatsOk=" + bornStatsOk + " newInstanceOk=" + newInstanceOk + " countOk=" + countOk + " energyHandOk=" + energyHandOk
            + " deltaOk=" + deltaOk + " rngSame=" + rngSame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual) + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual)
            + " oldEcMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " oldEcMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual) + " oldUnstable81ExecDelta=" + (a1.UExec - a0.UExec) + " oldTalentGrantExecDelta=" + (a1.TExec - a0.TExec) + " oldCodex145ExecDelta=" + (a1.CExec - a0.CExec)
            + " runsDelta=" + (a1.Runs - a0.Runs) + " summonedDelta=" + (a1.Summoned - a0.Summoned) + " countersBeforePlay[" + V17AtomText(a0) + "] countersAfterPlay[" + V17AtomText(a1) + "] deltaAfterPlay[" + V17AtomDelta(a0, a1) + "]");
        L(fx + "_AFTER_PLAY_STATE caster" + cardId + "_slot" + casterSlot + "[" + casterAfter + "] born" + tmplId + "_slot" + bornSlot + "[" + bornAfter + "] bystanderSW5_slot" + bySlot + "[" + (bystander != null ? V17Snap(bystander) : "null") + "] myWarlord[" + (wMy != null ? V17Snap(wMy) : "null") + "] foeWarlord[" + (wFoe != null ? V17Snap(wFoe) : "null") + "] casterNumericUnchanged=" + numericCaster + " NOTE=casterChosenByASH56_getsFixtureTacticShurikenBuff_notFromV17");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (!numericCaster) E(fx + "_NOT_HIT_CASTER_NUMERIC: 期望 " + cardId + " 仍在原槽存活、打印攻" + def.Attack + "/远" + def.RangedAttack + "/甲" + def.KwValue("armour") + "/血" + def.Health + " 不变；实际[" + casterAfter + "]");
        if (!bystanderOk || !heroesOk) E(fx + "_NOT_HIT_OTHER_UNITS: 旁观SW5/双方督军应逐字不变；实际 bystanderOk=" + bystanderOk + " heroesOk=" + heroesOk);
        if (!adjacentOk || !countOk) E(fx + "_NOT_HIT_PLACEMENT: 期望新 " + tmplId + " 恰1只在己方、施法者相邻格(期望候选" + expectedAdj + ")、总己方兵线3(施法者+旁观+新单位)、敌方0；实际 bornSlot=" + bornSlot + " countOk=" + countOk + " board=" + V7Board(ctx));
        if (!bornStatsOk || !newInstanceOk) E(fx + "_NOT_HIT_BORN_STATS: 期望新实例 " + tmplId + " 打印" + tmplDef.Attack + "/" + tmplDef.RangedAttack + "/" + tmplDef.Health + " 甲" + tmplDef.KwValue("armour") + "、owner=" + me + "、alive、非残骸、非伏击；实际[" + bornAfter + "] newInstanceOk=" + newInstanceOk);
        if (!energyHandOk) E(fx + "_NOT_HIT_ENERGY_HAND: 期望战术code=0、0费能量仍" + eBef + "(" + (20 - def.Cost) + ")、手牌消耗刚打的ASH56回到" + (hBef - 1) + "、牌堆/墓正常；实际 code=" + code2 + " energy=" + eAfter + " hand=" + hAfter);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 delta[" + V17AtomDelta(a0, a1) + "] == exec+1 steps+1 runs+1 summoned+1 applied0 stunned0 buffed0 declined0 drift0 旧Heal六计数0 旧owner三计数0；实际[" + V17AtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: 期望 ASH56+Artifice+v17 全程 RNG 不变；实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望恰2条原子日志：B115 step(" + pref + "·step0 chosenAbility70/召出1个/1轮/己方侧/createAtPos=0) + v17 summary(" + pref + "：v17 summon_fixed 固定模板" + tmplId + "/trigger" + expectedTrigger + "/实际召出1个)；见 atomEventsAfterPlay");
        L(fx + "_RESULT fixture=" + fx + " scenario=ARTIFICE card=" + cardId + " cardName=" + (def.Name ?? "?") + " keyword=" + keyword + " trigger=" + expectedTrigger + " template=" + tmplId + " templateName=" + (tmplDef.Name ?? "?")
            + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfterDep) + " energyBeforeDeploy=" + eDep0 + " energyAfterDeploy=" + eAfterDep + " energyBeforeTactic=" + eBef + " energyAfterPlay=" + eAfter + " casterSlot=" + casterSlot + " expectedAdjacentSlot=" + expectedAdj + " bornSlot=" + bornSlot + " bornCard=" + (born != null && born.Card != null ? born.Card.Id : "null") + " bornName=" + (born != null ? (born.Name ?? "?") : "null") + " bornOwnerSeat=" + (born != null ? born.OwnerSeat : -99)
            + " baseAttack=" + def.Attack + " baseRanged=" + def.RangedAttack + " baseArmourKw=" + def.KwValue("armour") + " baseHealth=" + def.Health + " bornAttack=" + (born != null ? born.Attack : -1) + " bornRanged=" + (born != null ? born.RangedAttack : -1) + " bornArmour=" + (born != null ? born.Armor : -1) + " bornHealth=" + (born != null ? born.Health : -1) + " bornMaxHealth=" + (born != null ? born.MaxHealth : -1) + " bornAlive=" + (born != null && born.IsAlive) + " bornRemnant=" + (born != null && born.IsRemnant) + " bornFaceDown=" + (born != null && born.FaceDown)
            + " bystanderSlot=" + bySlot + " ownBoardCount=" + V17CountNonWarlord(ctx, me) + " foeBoardCount=" + V17CountNonWarlord(ctx, foe)
            + " expectedExecutions=1 expectedSteps=1 expectedRuns=1 expectedSummoned=1 expectedApplied=0 expectedStunned=0 expectedBuffed=0 expectedDeclined=0 expectedDrift=0"
            + " countersInitial[" + V17AtomText(aInit) + "] countersBeforeTrigger[" + V17AtomText(a0) + "] countersAfterPlay[" + V17AtomText(a1) + "] countersAfterDeploy[" + V17AtomText(aDep) + "]"
            + " deltaAfterPlay[" + V17AtomDelta(a0, a1) + "] runsDelta=" + (a1.Runs - a0.Runs) + " summonedDelta=" + (a1.Summoned - a0.Summoned) + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual) + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual) + " oldEcMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " oldEcMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual) + " oldUnstable81ExecDelta=" + (a1.UExec - a0.UExec) + " oldTalentGrantExecDelta=" + (a1.TExec - a0.TExec) + " oldCodex145ExecDelta=" + (a1.CExec - a0.CExec)
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " deployOk=" + deployOk + " casterNumericOk=" + numericCaster + " bystanderOk=" + bystanderOk + " warlordsUnchanged=" + heroesOk + " adjacentOk=" + adjacentOk + " bornStatsOk=" + bornStatsOk + " newInstanceOk=" + newInstanceOk + " countOk=" + countOk + " energyHandOk=" + energyHandOk + " deltaOk=" + deltaOk + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " casterAfterDeploy[" + casterDeploySnap + "] casterAfterPlay[" + casterAfter + "] bornAfterPlay[" + bornAfter + "] bystanderBefore[" + bystander0 + "] bystanderAfter[" + (bystander != null ? V17Snap(bystander) : "null") + "] myWarlordBefore[" + heroMy0 + "] foeWarlordBefore[" + heroFoe0 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "] NOTE=v17_SAU28_SAU34_realHandDeploy_realASH56_tactic_Artifice560_v17_adjacent_SUMMON_SAU5_fixtureOnly_bystanderSW5_injected_trueCard_witness_ASH56_gives_chosen_caster_shuriken_not_from_v17");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V17AtomText(V17AtomNow()));
    }

    // ── ATOM_V17_GOF61：真手牌部署 GOF61 → 夹具仅清两禁攻位(保留SummonSickness) → 真 Melee 打真敌 TL6 Biovore(攻1/血4) → Strike580 → v17 贴邻召出 GOF3 Bomb Squig ──
    static IEnumerator RunAtomV17Gof61(BattleDriver drv)
    {
        string fx = "ATOM_V17_GOF61", cardId = "GOF61", tmplId = "GOF3", keyword = "strike", targetId = "TL6";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tmplDef = FindCard(tmplId); var targetDef = FindCard(targetId); var bystanderDef = FindCard("SW5");
        if (def == null || tmplDef == null || targetDef == null || bystanderDef == null) { E(fx + ": CardDatabase 缺少真卡 GOF61/GOF3/TL6/SW5 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string heroMy0 = V17Snap(wMy), heroFoe0 = V17Snap(wFoe);
        V17Atom aInit = V17AtomNow();
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " attack=" + def.Attack + " ranged=" + def.RangedAttack + " health=" + def.Health + " armourKw=" + def.KwValue("armour") + " strike=" + def.KwValue("strike") + " desc=" + (def.Desc ?? ""));
        L(fx + " templateDef: id=" + tmplDef.Id + " name=" + tmplDef.Name + " cost=" + tmplDef.Cost + " attack=" + tmplDef.Attack + " ranged=" + tmplDef.RangedAttack + " health=" + tmplDef.Health + " armourKw=" + tmplDef.KwValue("armour"));
        L(fx + " targetDef: id=" + targetDef.Id + " name=" + targetDef.Name + " cost=" + targetDef.Cost + " isUnit=" + targetDef.IsUnit + " attack=" + targetDef.Attack + " ranged=" + targetDef.RangedAttack + " health=" + targetDef.Health + " armourKw=" + targetDef.KwValue("armour") + " desc=" + (targetDef.Desc ?? ""));
        L(fx + " planReadOnly: " + V17Plan(def, keyword));
        L(fx + " setup: clearedMinions=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energy=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " countersInitial[" + V17AtomText(aInit) + "]");
        L(fx + " boardBaseline:" + V7Board(ctx));
        var vCar = new V7Unit { Id = cardId }; int eDep0 = ctx.Players[me].Energy, hDep0 = ctx.Players[me].Hand.Count;
        yield return V12PlayUnit(drv, fx, "CasterGOF61", cardId, vCar);
        if (vCar.U == null || vCar.Slot < 0 || ctx.IsOver) { E(fx + "_NOT_HIT_DEPLOY: GOF61 真手牌部署失败或战斗已结束 code=" + vCar.Code + " slot=" + vCar.Slot + " countersNow[" + V17AtomText(V17AtomNow()) + "] ⇒ 如实中止"); yield break; }
        var caster = vCar.U; int casterSlot = SlotOf(ctx, me, caster);
        int eAfterDep = ctx.Players[me].Energy, hAfterDep = ctx.Players[me].Hand.Count;
        V17Atom aDep = V17AtomNow();
        bool deployStats = V17PrintedStatsOk(caster, def) && caster.Has(KeywordTable.Strike);
        bool deployOk = vCar.Code == RuleCodes.OK && casterSlot >= 0 && casterSlot != BoardSpec.WarlordSlot && eDep0 == 20 && eAfterDep == 20 - def.Cost && hAfterDep == hDep0 && deployStats && V17AtomFrozen(aInit, aDep);   // 会话500 主对话修：hDep0 在 V12PlayUnit 前采；该 helper 内部先 AddToHand(+1) 再真打出(−1) ⇒ 相对夹具前手数净不变（真 Player 首跑 3 卡 handCount 5→5/5→5/7→7，deployStats 与计数均 True，原 hDep0-1 期望系夹具笔误）
        string casterDeploySnap = V17Snap(caster);
        L(fx + "_AFTER_DEPLOY playCode=" + vCar.Code + " landedSlot=" + casterSlot + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfterDep) + " energy=" + eDep0 + "→" + eAfterDep + " handCount=" + hDep0 + "→" + hAfterDep + " caster[" + casterDeploySnap + "] deployStatsOk=" + deployStats + " deployOk=" + deployOk + " countersAfterDeploy[" + V17AtomText(aDep) + "] NOTE=deployAloneNoStrikeNoSummon_oldUnstable81ExecutionsMustBeZero");
        if (!deployOk) { E(fx + "_NOT_HIT_DEPLOY_BASELINE: 期望 GOF61 真手牌部署 code=0、能量20→14、落非督军格、打印3/5/5/1带strike、部署零计数零Drift；实际 code=" + vCar.Code + " slot=" + casterSlot + " energy=" + eDep0 + "→" + eAfterDep + " [" + casterDeploySnap + "] delta[" + V17AtomDelta(aInit, aDep) + "]"); yield break; }
        if (ctx.Active != me || !caster.IsAlive) { E(fx + "_NOT_HIT_AFTER_DEPLOY: active=" + ctx.Active + " my=" + me + " casterAlive=" + caster.IsAlive + " ⇒ 如实中止"); yield break; }
        int expectedAdj = RuleCore.NextSlotToCard(ctx, me, caster);
        int bySlot = V17PickFarFreeSlot(ctx, me, casterSlot, expectedAdj);
        var bystander = bySlot >= 0 ? V11InjectEnemyUnit(ctx, me, bySlot, bystanderDef) : null;
        int targetSlot = BoardSpec.WarlordSlot + 2;
        var target = V11InjectEnemyUnit(ctx, foe, targetSlot, targetDef);
        if (bystander == null || target == null) { E(fx + "_NOT_HIT_WITNESS_SETUP: 注入真卡旁观SW5或敌TL6失败 bySlot=" + bySlot + " targetSlot=" + targetSlot + " ⇒ 如实中止"); yield break; }
        string bystander0 = V17Snap(bystander), targetBefore = V17Snap(target);
        bool targetBaseOk = target.IsAlive && target.Attack == 1 && target.RangedAttack == targetDef.RangedAttack && target.Armor == 0 && target.Health == 4 && target.MaxHealth == 4 && target.OwnerSeat == foe;
        if (!targetBaseOk) { E(fx + "_NOT_HIT_TARGET_BASELINE: 期望真敌 TL6 Biovore 攻1/甲0/血4/4 存活；实际[" + targetBefore + "] ⇒ 如实中止"); yield break; }
        // 明示夹具预备（同 v14 EC24/v16 EC21，非自然可达）：新部署置 Exhausted+CannotAttackThisTurn；只清这两个禁攻布尔，保留 SummonSickness，只打敌方部队不走督军；不改 GOF61 生命/属性。
        bool wasExh = caster.Exhausted, wasCannot = caster.CannotAttackThisTurn, ssKept = caster.SummonSickness;
        caster.Exhausted = false; caster.CannotAttackThisTurn = false; RuleCore.PumpActionQueues(ctx);
        L(fx + "_FIXTURE_PREREQ carrierSlot=" + casterSlot + " wasExhausted=" + wasExh + " wasCannotAttackThisTurn=" + wasCannot + " summonSicknessKept=" + (caster.SummonSickness ? 1 : 0) + " wasSummonSickness=" + ssKept + " → clearedBothBannedFlagsOnly=true carrier[" + V17Snap(caster) + "] NOTE=only_fixture_preparation_same_as_GSC32_v14EC24_v16EC21; targetIsEnemyUnitNotWarlord; carrierHealthWasNotModified; opponentTurnNotRun");
        V17Atom a0 = V17AtomNow(); int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        string casterBeforeAtk = V17Snap(caster);
        L(fx + "_BEFORE_TRIGGER triggerKind=Strike580 attackMode=realPlayerMeleeViaV12DoAttack casterSlot=" + casterSlot + " expectedAdjacentCandidate=" + expectedAdj + " targetCard=" + targetId + " targetSlot=" + targetSlot + " targetOwnerSeat=" + foe + " energy=" + ctx.Players[me].Energy + " rngBefore=" + rng0 + " countersBeforePlay[" + V17AtomText(a0) + "] caster[" + casterBeforeAtk + "] target[" + targetBefore + "] bystanderSW5[slot=" + bySlot + " " + bystander0 + "] myWarlord[" + V17Snap(wMy) + "] foeWarlord[" + V17Snap(wFoe) + "]");
        var atk = new V12AtkInfo();
        yield return V12DoAttack(drv, fx, "V17_STRIKE_MELEE", casterSlot, false, atk, targetSlot);
        V17Atom a1 = V17AtomNow(); int rng1 = ctx.RandomNumbersIndex;
        string atomCast = atk.AtomEvents ?? "";
        var born = V17FirstCard(ctx, me, tmplId); int bornSlot = SlotOf(ctx, me, born);
        int cHpAfter = caster != null ? caster.Health : -99, tHpAfter = target != null ? target.Health : -99;
        bool kindOk = atk.Code == RuleCodes.OK && atk.Kind == AttackKind.Melee && atk.KindOk && !atk.FallbackRanged;
        bool casterOk = ReferenceEquals(ctx.Players[me].Board[casterSlot], caster) && caster.IsAlive && caster.Health == 4 && caster.MaxHealth == 5 && caster.Attack == 3 && caster.RangedAttack == 5 && caster.Armor == 1 && caster.Has(KeywordTable.Strike);
        bool targetOk = ReferenceEquals(ctx.Players[foe].Board[targetSlot], target) && target.IsAlive && target.Health == 1 && target.MaxHealth == 4 && target.Attack == 1 && target.Armor == 0 && atk.HpBefore == 4 && atk.HpAfter == 1;
        bool bystanderOk = bystander != null && ReferenceEquals(ctx.Players[me].Board[bySlot], bystander) && String.Equals(V17Snap(bystander), bystander0, StringComparison.Ordinal);
        bool heroesOk = wMy != null && wFoe != null && String.Equals(V17Snap(wMy), heroMy0, StringComparison.Ordinal) && String.Equals(V17Snap(wFoe), heroFoe0, StringComparison.Ordinal);
        bool adjacentOk = born != null && bornSlot == expectedAdj && bornSlot != casterSlot && bornSlot != BoardSpec.WarlordSlot && Math.Abs(bornSlot - casterSlot) == 1;
        bool bornStatsOk = born != null && born.Card != null && born.Card.Id == tmplId && V17PrintedStatsOk(born, tmplDef) && !born.IsRemnant && !born.FaceDown && born.OwnerSeat == me && !born.IsWarlord;
        bool newInstanceOk = born != null && caster != null && born.InstanceId != caster.InstanceId && !ReferenceEquals(born, caster);
        bool countOk = V17CountCard(ctx, me, tmplId) == 1 && V17CountCard(ctx, foe, tmplId) == 0 && V17CountNonWarlord(ctx, me) == 3 && V17CountNonWarlord(ctx, foe) == 1;
        bool deltaOk = V17AtomDeltaOk(a0, a1, 1, 1, 1, 1, 0);
        bool rngSame = rng1 == rng0;
        string pref = "原子引擎[SummonUnit]·GOF61·strike";
        bool atomTextOk = atomCast.IndexOf(pref + "·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("chosenAbility 70", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("召出 1 个", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("1 轮", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("己方侧", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("createAtPos = 0", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(pref + "：v17 summon_fixed", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("固定模板 GOF3", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("trigger 580", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("实际召出 1 个", StringComparison.Ordinal) >= 0
            && V13Occurrences(atomCast, "原子引擎[") == 2;
        bool afterOk = deployOk && kindOk && casterOk && targetOk && bystanderOk && heroesOk && adjacentOk && bornStatsOk && newInstanceOk && countOk && deltaOk && atomTextOk;
        string casterAfter = V17Snap(caster), targetAfter = V17Snap(target), bornAfter = born != null ? ("slot=" + bornSlot + " " + V17Snap(born)) : "slot=-1 unit=null";
        L(fx + "_AFTER_PLAY playCode=" + atk.Code + " attackKind=" + atk.Kind + " kindOk=" + kindOk + " fallbackRanged=" + atk.FallbackRanged + " casterSlot=" + casterSlot + " targetSlot=" + targetSlot + " casterHealth=" + cHpAfter + "/5 targetHP=" + atk.HpBefore + "→" + atk.HpAfter + " expectedAdjacent=" + expectedAdj + " bornSlot=" + bornSlot + " bornCard=" + (born != null && born.Card != null ? born.Card.Id : "null")
            + " expectedExecutions=1 expectedSteps=1 expectedRuns=1 expectedSummoned=1 expectedApplied=0 expectedStunned=0 expectedBuffed=0 expectedDeclined=0 expectedDrift=0"
            + " casterOk=" + casterOk + " targetOk=" + targetOk + " bystanderOk=" + bystanderOk + " warlordsUnchanged=" + heroesOk + " adjacentOk=" + adjacentOk + " bornStatsOk=" + bornStatsOk + " newInstanceOk=" + newInstanceOk + " countOk=" + countOk + " deltaOk=" + deltaOk + " rngSame=" + rngSame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " oldUnstable81ExecDelta=" + (a1.UExec - a0.UExec) + " oldTalentGrantExecDelta=" + (a1.TExec - a0.TExec) + " oldCodex145ExecDelta=" + (a1.CExec - a0.CExec) + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual) + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual) + " oldEcMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " oldEcMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual)
            + " runsDelta=" + (a1.Runs - a0.Runs) + " summonedDelta=" + (a1.Summoned - a0.Summoned) + " countersBeforePlay[" + V17AtomText(a0) + "] countersAfterPlay[" + V17AtomText(a1) + "] deltaAfterPlay[" + V17AtomDelta(a0, a1) + "]");
        L(fx + "_AFTER_PLAY_STATE casterGOF61_slot" + casterSlot + "[" + casterAfter + "] targetTL6_enemySlot" + targetSlot + "[" + targetAfter + "] bornGOF3_slot" + bornSlot + "[" + bornAfter + "] bystanderSW5_slot" + bySlot + "[" + (bystander != null ? V17Snap(bystander) : "null") + "] myWarlord[" + (wMy != null ? V17Snap(wMy) : "null") + "] foeWarlord[" + (wFoe != null ? V17Snap(wFoe) : "null") + "] attackerHealth5to4_survived=" + casterOk + " targetHealth4to1_survived=" + targetOk + " NOTE=enemyTL6_Biovore_is_injected_trueCard_witness_notEnemyPlay; itsTurnEndAbility_notReached");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (!kindOk) E(fx + "_NOT_HIT_ATTACK: 期望 GOF61 真 Player 近战出手 code=0 kind=Melee 非fallback；实际 code=" + atk.Code + " kind=" + atk.Kind + " selector=" + atk.HasMelee + "/" + atk.HasRanged + " canAttackMelee=" + atk.Opened);
        if (!casterOk || !targetOk) E(fx + "_NOT_HIT_COMBAT_OR_REGEN: 期望 GOF61 5→4 存活（仍在原槽、3/5/1/Max5）且敌TL6 4→1 存活反击1；实际 caster[" + casterAfter + "] target[" + targetAfter + "] atkHp=" + atk.HpBefore + "→" + atk.HpAfter);
        if (!bystanderOk || !heroesOk) E(fx + "_NOT_HIT_OTHER_UNITS: 旁观SW5/双方督军应逐字不变；实际 bystanderOk=" + bystanderOk + " heroesOk=" + heroesOk);
        if (!adjacentOk || !countOk) E(fx + "_NOT_HIT_PLACEMENT: 期望新 GOF3 恰1只己方、施法者相邻格候选" + expectedAdj + "、己方兵线3(施法者+旁观+GOF3)、敌方1(TL6)；实际 bornSlot=" + bornSlot + " countOk=" + countOk + " board=" + V7Board(ctx));
        if (!bornStatsOk || !newInstanceOk) E(fx + "_NOT_HIT_BORN_STATS: 期望新实例 GOF3 打印2/0/2/0、owner=" + me + "、alive、非残骸、非伏击；实际[" + bornAfter + "] newInstanceOk=" + newInstanceOk);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 exec+1 steps+1 runs+1 summoned+1 其它0、旧Unstable81/TalentGrant/Codex145与旧Heal计数delta0；实际[" + V17AtomDelta(a0, a1) + "]");
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望恰2条原子日志：B115 step(原子引擎[SummonUnit]·GOF61·strike·step0 chosenAbility70/召出1个/1轮/己方侧/createAtPos=0) + v17 summary(固定模板GOF3/trigger580/实际召出1个)；见 atomEventsAfterPlay");
        L(fx + "_RESULT fixture=" + fx + " scenario=STRIKE card=" + cardId + " cardName=" + (def.Name ?? "?") + " keyword=" + keyword + " trigger=580 template=" + tmplId + " templateName=" + (tmplDef.Name ?? "?") + " targetCard=" + targetId + " targetName=" + (targetDef.Name ?? "?") + " targetOwnerSeat=" + foe
            + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfterDep) + " energyBeforeDeploy=" + eDep0 + " energyAfterDeploy=" + eAfterDep + " energyBeforeAttack=" + ctx.Players[me].Energy + " casterSlot=" + casterSlot + " targetSlot=" + targetSlot + " expectedAdjacentSlot=" + expectedAdj + " bornSlot=" + bornSlot + " bornCard=" + (born != null && born.Card != null ? born.Card.Id : "null") + " bornName=" + (born != null ? (born.Name ?? "?") : "null") + " bornOwnerSeat=" + (born != null ? born.OwnerSeat : -99)
            + " baseAttack=" + def.Attack + " baseRanged=" + def.RangedAttack + " baseArmourKw=" + def.KwValue("armour") + " baseHealth=" + def.Health + " casterHealthBefore=5 casterHealthAfter=" + cHpAfter + " casterAliveAfter=" + (caster != null && caster.IsAlive) + " targetAttack=1 targetArmour=0 targetHpBefore=" + atk.HpBefore + " targetHpAfter=" + tHpAfter + " targetMaxHealth=" + (target != null ? target.MaxHealth : -1) + " targetAliveAfter=" + (target != null && target.IsAlive)
            + " bornAttack=" + (born != null ? born.Attack : -1) + " bornRanged=" + (born != null ? born.RangedAttack : -1) + " bornArmour=" + (born != null ? born.Armor : -1) + " bornHealth=" + (born != null ? born.Health : -1) + " bornMaxHealth=" + (born != null ? born.MaxHealth : -1) + " bornAlive=" + (born != null && born.IsAlive) + " bornRemnant=" + (born != null && born.IsRemnant) + " bornFaceDown=" + (born != null && born.FaceDown)
            + " bystanderSlot=" + bySlot + " ownBoardCount=" + V17CountNonWarlord(ctx, me) + " foeBoardCount=" + V17CountNonWarlord(ctx, foe) + " attackKind=" + atk.Kind + " attackSimCode=" + atk.Code + " fixturePrepClearedExhaustedAndCannotAttackThisTurn=true summonSicknessKept=" + (ssKept ? 1 : 0)
            + " expectedExecutions=1 expectedSteps=1 expectedRuns=1 expectedSummoned=1 expectedApplied=0 expectedStunned=0 expectedBuffed=0 expectedDeclined=0 expectedDrift=0"
            + " countersInitial[" + V17AtomText(aInit) + "] countersBeforeTrigger[" + V17AtomText(a0) + "] countersAfterPlay[" + V17AtomText(a1) + "] countersAfterDeploy[" + V17AtomText(aDep) + "]"
            + " deltaAfterPlay[" + V17AtomDelta(a0, a1) + "] runsDelta=" + (a1.Runs - a0.Runs) + " summonedDelta=" + (a1.Summoned - a0.Summoned) + " oldUnstable81ExecDelta=" + (a1.UExec - a0.UExec) + " oldTalentGrantExecDelta=" + (a1.TExec - a0.TExec) + " oldCodex145ExecDelta=" + (a1.CExec - a0.CExec) + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual) + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual) + " oldEcMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " oldEcMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual)
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " deployOk=" + deployOk + " kindOk=" + kindOk + " casterOk=" + casterOk + " targetOk=" + targetOk + " bystanderOk=" + bystanderOk + " warlordsUnchanged=" + heroesOk + " adjacentOk=" + adjacentOk + " bornStatsOk=" + bornStatsOk + " newInstanceOk=" + newInstanceOk + " countOk=" + countOk + " deltaOk=" + deltaOk + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " casterAfterDeploy[" + casterDeploySnap + "] casterBeforeAttack[" + casterBeforeAtk + "] casterAfterPlay[" + casterAfter + "] targetBefore[" + targetBefore + "] targetAfter[" + targetAfter + "] bornAfterPlay[" + bornAfter + "] bystanderBefore[" + bystander0 + "] bystanderAfter[" + (bystander != null ? V17Snap(bystander) : "null") + "]"
            + " atomEventsAfterPlay=[" + atomCast + "] NOTE=v17_GOF61_realHandDeploy_onlyFixturePrep_clearExhaustedAndCannotAttackThisTurn_like_v14EC24_v16EC21_keepSummonSickness_realPlayerMeleeAttack_via_V12DoAttack_vs_injected_trueTL6_TurnEndNotReached_Strike580_v17_adjacent_SUMMON_GOF3");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V17AtomText(V17AtomNow()));
    }

    // ── ATOM_V17_UM17：真手牌部署 Primaris Impulsor 恰好5费→能量5→0 → 真 Codex145 → v17 贴邻召出 UM6 Primaris Intercessor（部署与触发同一次 SimulatePlay，_AFTER_DEPLOY 取返回后状态）──
    static IEnumerator RunAtomV17Um17(BattleDriver drv)
    {
        string fx = "ATOM_V17_UM17", cardId = "UM17", tmplId = "UM6", keyword = "codex";
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx.IsOver) { E(fx + ": battle over before setup"); yield break; }
        var def = FindCard(cardId); var tmplDef = FindCard(tmplId);
        if (def == null || tmplDef == null) { E(fx + ": CardDatabase 缺少真卡 UM17/UM6 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        ctx.Players[me].Energy = 5; ctx.Players[me].MaxEnergy = 20;   // 夹具仅把能量设为恰好够付5费：真 PlayCard 5→0 才过原版 Codex 闸（同 B512/Editor 能量5→0）
        int cleared = V11ClearMinions(ctx);
        var wMy = ctx.Players[me].Warlord; var wFoe = ctx.Players[foe].Warlord;
        string heroMy0 = V17Snap(wMy), heroFoe0 = V17Snap(wFoe);
        V17Atom aInit = V17AtomNow(); V17Atom a0 = V17AtomNow();
        int eDep0 = ctx.Players[me].Energy, eMaxDep0 = ctx.Players[me].MaxEnergy, hDep0 = ctx.Players[me].Hand.Count;
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " attack=" + def.Attack + " ranged=" + def.RangedAttack + " health=" + def.Health + " armourKw=" + def.KwValue("armour") + " codex=" + def.KwValue("codex") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " templateDef: id=" + tmplDef.Id + " name=" + tmplDef.Name + " cost=" + tmplDef.Cost + " attack=" + tmplDef.Attack + " ranged=" + tmplDef.RangedAttack + " health=" + tmplDef.Health + " armourKw=" + tmplDef.KwValue("armour"));
        L(fx + " planReadOnly: " + V17Plan(def, keyword));
        L(fx + " setup: clearedMinions=" + cleared + " mySeat=" + me + " foeSeat=" + foe + " turn=" + ctx.Turn + " active=" + ctx.Active + " energyFixtureSet=" + ctx.Players[me].Energy + "/" + ctx.Players[me].MaxEnergy + " codexGate=paidCost5_leaves0 countersInitial[" + V17AtomText(aInit) + "]");
        L(fx + " boardBaseline:" + V7Board(ctx));
        L(fx + "_BEFORE_TRIGGER triggerKind=Codex145 prePlay=true energyBefore=" + eDep0 + "/" + eMaxDep0 + " handCountBeforeAdd=" + hDep0 + " rngBefore=" + rng0 + " countersBeforePlay[" + V17AtomText(a0) + "] boardBefore:" + V7Board(ctx));
        var vCar = new V7Unit { Id = cardId };
        yield return V12PlayUnit(drv, fx, "CasterUM17", cardId, vCar);
        if (vCar.U == null || vCar.Slot < 0 || ctx.IsOver) { E(fx + "_NOT_HIT_DEPLOY: UM17 真手牌部署失败或战斗已结束 code=" + vCar.Code + " slot=" + vCar.Slot + " countersNow[" + V17AtomText(V17AtomNow()) + "] ⇒ 如实中止"); yield break; }
        var caster = vCar.U; int casterSlot = SlotOf(ctx, me, caster);
        V17Atom a1 = V17AtomNow(); int rng1 = ctx.RandomNumbersIndex;
        int eAfter = ctx.Players[me].Energy, hAfter = ctx.Players[me].Hand.Count;
        string atomCast = AtomEngineEvents(ctx, ev0);
        var born = V17FirstCard(ctx, me, tmplId); int bornSlot = SlotOf(ctx, me, born);
        int expectedAdj = RuleCore.NextSlotToCard(ctx, me, caster);
        bool statsCaster = V17PrintedStatsOk(caster, def) && caster.Has(KeywordTable.Codex);
        bool deployOk = vCar.Code == RuleCodes.OK && casterSlot >= 0 && casterSlot != BoardSpec.WarlordSlot && eDep0 == 5 && eAfter == 0 && hAfter == hDep0 && statsCaster && V17AtomDeltaOk(a0, a1, 1, 1, 1, 1, 0);   // 会话500 主对话修：V12PlayUnit 内部先加手再打出，相对夹具前手数净不变（Player 首跑 handCount 5→5；原 hDep0-1 为夹具笔误）
        bool adjacentOk = born != null && bornSlot == expectedAdj && bornSlot != casterSlot && bornSlot != BoardSpec.WarlordSlot && Math.Abs(bornSlot - casterSlot) == 1;
        bool bornStatsOk = born != null && born.Card != null && born.Card.Id == tmplId && V17PrintedStatsOk(born, tmplDef) && !born.IsRemnant && !born.FaceDown && born.OwnerSeat == me && !born.IsWarlord;
        bool newInstanceOk = born != null && caster != null && born.InstanceId != caster.InstanceId && !ReferenceEquals(born, caster);
        bool countOk = V17CountCard(ctx, me, tmplId) == 1 && V17CountCard(ctx, foe, tmplId) == 0 && V17CountNonWarlord(ctx, me) == 2 && V17CountNonWarlord(ctx, foe) == 0;
        bool heroesOk = wMy != null && wFoe != null && String.Equals(V17Snap(wMy), heroMy0, StringComparison.Ordinal) && String.Equals(V17Snap(wFoe), heroFoe0, StringComparison.Ordinal);
        bool deltaOk = V17AtomDeltaOk(a0, a1, 1, 1, 1, 1, 0);
        bool rngSame = rng1 == rng0;
        string pref = "原子引擎[SummonUnit]·UM17·codex";
        bool atomTextOk = atomCast.IndexOf(pref + "·step0", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("chosenAbility 70", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("召出 1 个", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("1 轮", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("己方侧", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("createAtPos = 0", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf(pref + "：v17 summon_fixed", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("固定模板 UM6", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("trigger 145", StringComparison.Ordinal) >= 0 && atomCast.IndexOf("实际召出 1 个", StringComparison.Ordinal) >= 0
            && V13Occurrences(atomCast, "原子引擎[") == 2;
        bool afterOk = deployOk && adjacentOk && bornStatsOk && newInstanceOk && countOk && heroesOk && deltaOk && rngSame && atomTextOk;
        string casterAfter = V17Snap(caster), bornAfter = born != null ? ("slot=" + bornSlot + " " + V17Snap(born)) : "slot=-1 unit=null";
        L(fx + "_AFTER_DEPLOY playCode=" + vCar.Code + " landedSlot=" + casterSlot + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfter) + " energy=" + eDep0 + "→" + eAfter + " handCount=" + hDep0 + "→" + hAfter + " caster[" + casterAfter + "] bornUM6_slot" + bornSlot + "[" + bornAfter + "] deployOk=" + deployOk + " countersAfterDeploy[" + V17AtomText(a1) + "] NOTE=codexTriggeredSynchronouslyDuringSameRealSimulatePlay_deployAndTriggerInseparable_AfterDeployAndAfterPlaySameSnapshot");
        if (!deployOk) { E(fx + "_NOT_HIT_DEPLOY_CODEX: 期望 UM17 真手牌部署 code=0、5费使能量5→0 触发 Codex145、打印3/3/6/0带codex、落非督军格，并同步得到 exec+1 steps+1 runs+1 summoned+1 其它0；实际 code=" + vCar.Code + " slot=" + casterSlot + " energy=" + eDep0 + "→" + eAfter + " paid=" + (eDep0 - eAfter) + " [" + casterAfter + "] born[" + bornAfter + "] delta[" + V17AtomDelta(a0, a1) + "]"); yield break; }
        L(fx + "_AFTER_PLAY playCode=" + vCar.Code + " energy=" + eDep0 + "→" + eAfter + " handCount=" + hDep0 + "→" + hAfter + " casterSlot=" + casterSlot + " expectedAdjacent=" + expectedAdj + " bornSlot=" + bornSlot + " bornCard=" + (born != null && born.Card != null ? born.Card.Id : "null")
            + " expectedExecutions=1 expectedSteps=1 expectedRuns=1 expectedSummoned=1 expectedApplied=0 expectedStunned=0 expectedBuffed=0 expectedDeclined=0 expectedDrift=0"
            + " adjacentOk=" + adjacentOk + " bornStatsOk=" + bornStatsOk + " newInstanceOk=" + newInstanceOk + " countOk=" + countOk + " warlordsUnchanged=" + heroesOk + " deltaOk=" + deltaOk + " rngSame=" + rngSame + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " oldCodex145ExecDelta=" + (a1.CExec - a0.CExec) + " oldTalentGrantExecDelta=" + (a1.TExec - a0.TExec) + " oldUnstable81ExecDelta=" + (a1.UExec - a0.UExec) + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual) + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual) + " oldEcMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " oldEcMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual)
            + " runsDelta=" + (a1.Runs - a0.Runs) + " summonedDelta=" + (a1.Summoned - a0.Summoned) + " countersBeforePlay[" + V17AtomText(a0) + "] countersAfterPlay[" + V17AtomText(a1) + "] deltaAfterPlay[" + V17AtomDelta(a0, a1) + "]");
        L(fx + "_AFTER_PLAY_STATE casterUM17_slot" + casterSlot + "[" + casterAfter + "] bornUM6_slot" + bornSlot + "[" + bornAfter + "] myWarlord[" + (wMy != null ? V17Snap(wMy) : "null") + "] foeWarlord[" + (wFoe != null ? V17Snap(wFoe) : "null") + "] NOTE=noFriendlyBystanderInjected_deployAndCodexTriggerInseparableInSameSimulatePlay_enemyBoardEmpty");
        L(fx + " boardAfter:" + V7Board(ctx));
        L(fx + " atomEventsAfterPlay:" + atomCast);
        if (!adjacentOk || !countOk) E(fx + "_NOT_HIT_PLACEMENT: 期望新 UM6 恰1只己方、施法者相邻格候选" + expectedAdj + "、己方兵线2(UM17+UM6)、敌方0；实际 bornSlot=" + bornSlot + " countOk=" + countOk + " board=" + V7Board(ctx));
        if (!bornStatsOk || !newInstanceOk) E(fx + "_NOT_HIT_BORN_STATS: 期望新实例 UM6 打印2/2/3/0、owner=" + me + "、alive、非残骸、非伏击；实际[" + bornAfter + "] newInstanceOk=" + newInstanceOk);
        if (!heroesOk) E(fx + "_NOT_HIT_WARLORDS: 双方督军应逐字不变；实际 warlordsUnchanged=" + heroesOk);
        if (!deltaOk) E(fx + "_NOT_HIT_COUNTERS: 期望 exec+1 steps+1 runs+1 summoned+1 其它0、旧Codex145/TalentGrant/Unstable81与旧Heal计数delta0；实际[" + V17AtomDelta(a0, a1) + "]");
        if (!rngSame) E(fx + "_NOT_HIT_RNG: 期望 UM17 Codex145+v17 RNG不变；实际 " + rng0 + "→" + rng1);
        if (!atomTextOk) E(fx + "_NOT_HIT_ATOM_TEXT: 期望恰2条原子日志：B115 step(原子引擎[SummonUnit]·UM17·codex·step0 chosenAbility70/召出1个/1轮/己方侧/createAtPos=0) + v17 summary(固定模板UM6/trigger145/实际召出1个)；见 atomEventsAfterPlay");
        L(fx + "_RESULT fixture=" + fx + " scenario=CODEX card=" + cardId + " cardName=" + (def.Name ?? "?") + " keyword=" + keyword + " trigger=145 template=" + tmplId + " templateName=" + (tmplDef.Name ?? "?")
            + " cost=" + def.Cost + " costPaid=" + (eDep0 - eAfter) + " energyBeforeDeploy=" + eDep0 + " energyAfterDeploy=" + eAfter + " energyAfterPlay=" + eAfter + " energyMaxFixture=" + eMaxDep0 + " casterSlot=" + casterSlot + " expectedAdjacentSlot=" + expectedAdj + " bornSlot=" + bornSlot + " bornCard=" + (born != null && born.Card != null ? born.Card.Id : "null") + " bornName=" + (born != null ? (born.Name ?? "?") : "null") + " bornOwnerSeat=" + (born != null ? born.OwnerSeat : -99)
            + " baseAttack=" + def.Attack + " baseRanged=" + def.RangedAttack + " baseArmourKw=" + def.KwValue("armour") + " baseHealth=" + def.Health + " bornAttack=" + (born != null ? born.Attack : -1) + " bornRanged=" + (born != null ? born.RangedAttack : -1) + " bornArmour=" + (born != null ? born.Armor : -1) + " bornHealth=" + (born != null ? born.Health : -1) + " bornMaxHealth=" + (born != null ? born.MaxHealth : -1) + " bornAlive=" + (born != null && born.IsAlive) + " bornRemnant=" + (born != null && born.IsRemnant) + " bornFaceDown=" + (born != null && born.FaceDown)
            + " ownBoardCount=" + V17CountNonWarlord(ctx, me) + " foeBoardCount=" + V17CountNonWarlord(ctx, foe) + " deployAndCodexTriggerSameSimulatePlay=true codexGatePaidLeaves0=true"
            + " expectedExecutions=1 expectedSteps=1 expectedRuns=1 expectedSummoned=1 expectedApplied=0 expectedStunned=0 expectedBuffed=0 expectedDeclined=0 expectedDrift=0"
            + " countersInitial[" + V17AtomText(aInit) + "] countersBeforeTrigger[" + V17AtomText(a0) + "] countersAfterPlay[" + V17AtomText(a1) + "] countersAfterDeploy[" + V17AtomText(a1) + "]"
            + " deltaAfterPlay[" + V17AtomDelta(a0, a1) + "] runsDelta=" + (a1.Runs - a0.Runs) + " summonedDelta=" + (a1.Summoned - a0.Summoned) + " oldCodex145ExecDelta=" + (a1.CExec - a0.CExec) + " oldTalentGrantExecDelta=" + (a1.TExec - a0.TExec) + " oldUnstable81ExecDelta=" + (a1.UExec - a0.UExec) + " oldEcHealCallsDelta=" + (a1.EcCalls - a0.EcCalls) + " oldEcHealedActualDelta=" + (a1.EcActual - a0.EcActual) + " oldHealFixedCallsDelta=" + (a1.HfCalls - a0.HfCalls) + " oldHealFixedActualDelta=" + (a1.HfActual - a0.HfActual) + " oldEcMultiHealCallsDelta=" + (a1.MultiCalls - a0.MultiCalls) + " oldEcMultiHealActualDelta=" + (a1.MultiActual - a0.MultiActual)
            + " rngBefore=" + rng0 + " rngAfter=" + rng1 + " rngSame=" + rngSame + " deployOk=" + deployOk + " adjacentOk=" + adjacentOk + " bornStatsOk=" + bornStatsOk + " newInstanceOk=" + newInstanceOk + " countOk=" + countOk + " warlordsUnchanged=" + heroesOk + " deltaOk=" + deltaOk + " atomTextOk=" + atomTextOk + " afterPlayOk=" + afterOk
            + " casterAfterDeploy[" + casterAfter + "] casterAfterPlay[" + casterAfter + "] bornAfterPlay[" + bornAfter + "] myWarlordBefore[" + heroMy0 + "] foeWarlordBefore[" + heroFoe0 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "] NOTE=v17_UM17_realHandDeploy_realPlayCard_5cost5to0_realCheckCodex_FireTriggerAt_codex_v17_adjacent_SUMMON_UM6_deployAndTriggerSameSynchronousSimulatePlay_countersAfterDeployEqualsAfterPlay; noFriendlyBystanderInjected");
        L(fx + " countersText=" + RuleCore.StructuredAtomCountersForTest + " " + V17AtomText(V17AtomNow()));
    }
}
