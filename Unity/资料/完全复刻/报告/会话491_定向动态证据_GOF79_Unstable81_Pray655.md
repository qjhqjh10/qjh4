# 会话491（2026-12-31）· 定向动态证据首批：GOF79 / Unstable81 / Pray655 三批新 owner 在真 Player 里的定向命中读数

> 用户「按照你的建议执行」→ 执行交接490 §六：① 复核基线；② 第一优先「补定向动态证据（可靠性债）」。
> 真相源：本报告 → `_tmp_view/s491_dyn/player/logs/S491c_*.log`（最终 DLL 的 11 份 Player 日志）与同目录 `rt_*/battle_trace.jsonl`。
> **一句话：三批新 owner 都拿到了真 Player 的定向命中证据（GOF79 正向、Unstable81 代表 GOF66/GOF3、Pray655 SOR15/SOR26/SOR6）；同时抓到 2 个只在真 Player 出现的新问题（GOF79 负向不认领；AI 先手时新上场单位下一回合仍耗尽待定性）。这些是 L2 定向证据，不是批验收、不是用户核销；台账不改、核销仍 0。**

## 一、结论速览

| # | 场景（真 Player `-wfdrive`） | Player 实测结果 | 判读 |
| --- | --- | --- | --- |
| 0 | 默认自然局对照（不设夹具环境变量） | rc=0 · 28.8 s · `TEST-FIXTURE` 日志 0 行 · `battle_end settled=true settle_count=1 turn=10 winner=2 outcome=seat1_win` · 异常 0 | 夹具默认关：零动作零日志；自然局回归正常 |
| 1 | GOF79_POS：先真打出 SW5 Hunting Wolf，再真打出 GOF79 | SW5 落 p0s3（keywordId=35，IsKeyword(35)=True）；GOF79 落 p0s2，**attack=4**（基础 3 +1），ranged=1，hp=3/3；计数 exec 0→1、applied 0→1、declined=0、drift=0；事件 `结构化Gof79·GOF79·rally … 近战 +1（当前近战 4）` | **PASS（正向）**：结构化 owner 在真 Player 真出牌路径认领并落 +1 |
| 2 | GOF79_NEG：无友方野兽，直接真打出 GOF79 | 落 p0s3，**attack=3**（未加），hp=3/3；计数 **exec=0 applied=0 declined=0 drift=0**；事后只读谓词 `ownsForTest=True handlesKeywordForTestNow=True` | **结果正确但 owner 未认领**：负向由旧路产出 +0；结构化 Reject 分支在真 Player 未被走到（见 §四·1） |
| 3 | UNSTABLE66：真打出 GOF66 Rokkit Boy（3/5/5）→ 自检伤害口致死 | 落 p0s3；致死 `HurtWithSourceForTest(99)` 返回 99，尸体离场 hp=-94；计数 exec 0→1、pickRolls 0→1、dmgRolls 0→1、dmgEvents 0→1、totalDealt 0→2、emptyPool=0、drift=0；last：pool=2 pickIdx=1 → 敌方督军 Grukk Face-Rippa（p1s4）rolled=2 dealt=2 hp 33→31；事件 `不稳定：Grukk Face-Rippa 挨了 2 点（随机自爆·结构化Unstable81·GOF66）` | **PASS**：强韧自爆走结构化 owner，目标排除死者、伤害落到真棋盘真血量 |
| 4 | UNSTABLE3：真打出 GOF3 Bomb Squig（2/2）→ 致死 | 落 p0s3；死前 P1 督军 ASH1 33/35、P2 督军 GOF29 33/35；死后双方各 31/35；计数 exec=1、pickRolls=1、dmgRolls=1、dmgEvents=1、totalDealt=2、drift=0；last：pool=2 pickIdx=0 → 己方督军 Anvirr Keltoc rolled=2 dealt=2 hp 33→31；事件顺序 E19 `Bomb Squig 触发 BACKLASH` → E20 `BACKLASH … 对 1 个目标造成 2 点伤害` → E21 `不稳定：Anvirr Keltoc 挨了 2 点（随机自爆·结构化Unstable81·GOF3）` → E22 `Bomb Squig 阵亡` | **PASS**：GOF3 的 trigger81 行由结构化 owner 认领；Backlash(abilities[0]) 先、Unstable(abilities[1]) 后，两行都生效且不互相吞 |
| 5 | UNSTABLE3_CHAIN：真打出 3 张 GOF3 → 致死第 1 张 | 3 张均落场(p0s1/s2/s3)；计数 exec=1、pickRolls=1、dmgRolls=1、dmgEvents=1、totalDealt=3；rolled=3 → 己方督军 Anvirr Keltoc 35→32；另两张 GOF3 仍 2/2 存活；事件同序 BACKLASH(1 伤) → 不稳定 3 伤 → 阵亡 | **未命中连锁**：随机目标打到督军，未打死另一张不稳定单位；连锁/空池仍只有 Editor L1，**不宣称 Player 已验** |
| 6 | PRAY655_SOR15：真打出 SOR15 Celestian → 过一回合 → 真祈祷 | 祈祷前 self：hp=4/4、shield=0、pe=none、activeEnchantments=0；祈祷后 self：hp=4/4、**shield=1、pe=attached**、peId=`9218576fd3e26554db5b4c239a36dbc7`、activeEnchantments=1、activeEffects=1；计数 exec 0→1、attachments 0→1、already=0、declined=0、drift=0；事件 `附魔层：把「Pray Enchantment」挂到「Celestian」身上` → `Celestian 触发 PRAY：「Gain Shield」` → `P1 的 Celestian 执行了祈祷` → `PRAY：「Gain Shield」给了 1 个目标` | **PASS**：真祈祷同时得到 PE 挂载（结构化）与旧 ops「Gain Shield」 |
| 7 | PRAY655_SOR26：真打出 SOR26 Aestred-Thurga → 过一回合 → 真祈祷 | 祈祷前（回合初）self 6/6 shield=0 pe=none；督军 ASH1 33/35。祈祷后 self **7/7 shield=1 pe=attached**、activeEnchantments=1、activeEffects=1；督军 ASH1 **34/36**（+1 当前、+1 上限）；计数 exec=1、attachments=1、already=0、declined=0、drift=0；事件：挂 PE → `触发 PRAY：「Give +1 Health to your units」` → `事件「prays」触发：… listener → 友方 prays unit → give it Shield` → `TriggeredPray 已由监听者「Aestred-Thurga」派发` → `P1 的 Aestred-Thurga 执行了祈祷` → `PRAY…给了 2 个目标` → `事件触发：「give it Shield」给了 1 个目标` | **PASS**：PE 挂载 + 旧 ops（+1 生命 2 目标）+ 兄弟行 t660 TriggeredPray 给 Shield 三者同拍都在 |
| 8 | PRAY655_SOR6：真打出 SOR6 Battle Sister Gunner → 过一回合 → 真祈祷（目标敌方督军槽 4） | 祈祷前 self hp=1/3 pe=none；敌方督军 GOF29 34/35。祈祷后 self hp=1/3 **pe=attached**、activeEnchantments=1、activeEffects=1；敌方督军 GOF29 **32/35**（−2）；计数 exec=1、attachments=1、already=0、declined=0、drift=0；事件：挂 PE → `触发 PRAY：「Deal 2 damage to an enemy」` → `P1 的 Battle Sister Gunner 执行了祈祷` → `按原版 targetCriteria 36 格筛（(ab=-1, lg=0)）：5 → 1` → `PRAY：「Deal 2 damage to an enemy」对 1 个目标造成 2 点伤害（共 2）` | **PASS**：PE 挂载 + 旧 ops 2 伤（选靶过滤后 1 目标） |

运行健康度：最终 DLL 上 11 份 `S491c_*` 日志全部 rc=0、`收工，退出 player`、`Exception/NullReference` 计数 0、`battle_end settled=true`。两份 AI 先手时的祈祷夹具（`S491c_PRAY655_SOR26`、`S491c_PRAY655_SOR6`）在「过一回合」后 `CanUseActiveAbility=6 (ErrExhausted)` 未做成祈祷；换到本机先手的新进程（`_b`）后成功。这两份是**环境/就绪未到**的失败尝试，不计入成功样本，其现象见 §四·2。

## 二、改动清单（只加测试夹具；产品规则零改动）

| 文件 | 改动 |
| --- | --- |
| `Unity/MyGame/Assets/CardPresentation/Core/BattleDirectedFixture.cs`（新，+ `.meta`） | 🔶 仅测试：Player 自动驱动用的定向夹具。只有 `-wfdrive` 路径 + 环境变量 `WF_AUTODRIVE_TEST_FIXTURE` 设了已知名字才动作；未设/空白第一条 `yield break`（零注入、零日志、零状态变化）。场景：`GOF79_NEG`、`GOF79_POS`、`UNSTABLE66`、`UNSTABLE3`、`UNSTABLE3_CHAIN`、`PRAY655_SOR15`、`PRAY655_SOR26`、`PRAY655_SOR6`。 |
| `Unity/MyGame/Assets/CardPresentation/Core/BattleAutoDrive.cs` | +3 行：在 `InjectTestEnvCards()` 之后 `yield return BattleDirectedFixture.RunIfRequested(_drv);`（含说明注释）。与既有 `InjectTestEnvCards` 同一纪律。 |

夹具做的事：在换牌完成 + 2 s 后、自动驱动第一步之前，向**本机座位**的真实 `BattleContext` 用 `CardDatabase.Load()` 的真 `CardDef` 经 `ctx.NewInstance` 加进手牌，把 `Energy/MaxEnergy` 抬到 20；出牌走 `BattleDriver.SimulatePlay`（与 `-wfdrive` 自然出牌同一入口：LocalAct → `RuleCore.PlayCard`）；Unstable 致死走既有自检伤害口 `RuleCore.HurtWithSourceForTest(ctx,u,99,…)` + `PumpActionQueues`（同一 Hurt→CleanupDeaths→Pump 真链）；祈祷走与 `-wfhuman` 相同的 UI 入口三段：`SimulateOpenCommand(slot)` → `HasCommand(AttackKind.Ability)` 为真 → `SimulateCommand(AttackKind.Ability)`（有目标再 `SimulateResolve(targetSlot)`）。夹具只读 `ctx.Players[*].Board`、`Enchantments.FindPray`、owner 的 `*ForTest` 计数与 `ctx.Events` 并打 `[AutoDrive][TEST-FIXTURE]` 日志；不改规则、不写 PersistentEffects、不改 RNG 表。

未改：`RuleCore.cs`、三个 owner、`StructuredOwnerKit/OwnerAssertKit`、ownerprobe、truth、台账、规则档案工具、skill。未 commit/push（未下达收尾口令）。

### Player 重建（最终证据全部来自同一 DLL）

- 命令：`Unity.exe -batchmode -quit -projectPath D:/4/Unity/MyGame -executeMethod PlayerBuild.Run -logFile D:/4/_tmp_view/s491_dyn/main_unity/PlayerBuild_run4.log` → `PBLD === 构建结束：Succeeded ===`，rc=0。
- 最终 DLL `_tmp_view/player/WarpforgePlayer_Data/Managed/Assembly-CSharp.dll`：9,169,920 B · md5 **`0b4d3f701bf041134255469388346b5d`**（会话486 基线为 9,149,952 B · `4fe274e4a9bc9055ddad96fb52149adc`；差异 = 夹具文件 + 3 行挂接，规则代码同 HEAD）。
- 构建期间 `ProjectSettings/GraphicsSettings.asset` 被 Unity 临时改写，已按 HEAD 恢复（`git status` 不再列出）。迭代中曾产出 `f0a09dff…`、`14b40141…` 两个中间 DLL（首版夹具 / 加祈祷过回合），其日志仅作排障，不作最终证据。
- 运行器：`_tmp_view/s491_dyn/run_fixture.py <run_name> <fixture|->`（沿用会话486 `run_nat_s486.py`：全新 `WF_REPLICA_SAVE_ROOT` 隔离存档、`WF_BATTLE_TRACE_DIR` 落 trace、`-wfscene Battle -wfdrive -wfquit 240`，运行前清掉 `WF_AUTODRIVE_TEST_ENV*`/`WF_AUTODRIVE_TEST_FIXTURE`）。

### 基线复核（开工时）

- `bash Unity/工具/ownerprobe/ownerprobe.sh all`：rc=0，green=17 red=0 err=0 total=17，约 17.9 s；B485_Gof79 209/0/0、B485_Unstable81 271/0/0、B486_Pray655 300/0/0 baseline MATCH。本轮未改这些文件。

## 三、逐项读数（摘自最终 DLL 的 Player 日志原文）

日志目录 `_tmp_view/s491_dyn/player/logs/`；每份同名 trace 在 `_tmp_view/s491_dyn/player/rt_<run>/battle_trace.jsonl`。下列行号是日志行号，前缀 `[AutoDrive][TEST-FIXTURE]` 略。

### 3.1 GOF79（B485Gof79）

- `S491c_GOF79_POS.log`
  - :35023 `beast def: id=SW5 name=Hunting Wolf cost=1 keywordId=35 IsKeyword(35)=True`
  - :35074 `after Beast play: handIdx=3 code=0 onBoard=True slot=3 alive=True cardKeywordId=35 IsKeyword(35)=True atk=2 hp=2`
  - :35107 `GOF79_RESULT fixture=GOF79_POS playCode=0 landedSlot=2 onBoard=True attack=4 rangedAttack=1 health=3/3 countersBefore[exec=0 applied=0 declined=0 drift=0] countersAfter[exec=1 applied=1 declined=0 drift=0]`
  - :35109 `boardAfter: [p0s2 GOF79 hp=3/3 atk=4 rng=1 …] [p0s3 SW5 hp=2/2 atk=2 …] [p0s4 ASH1 hp=35/35 …] [p1s4 GOF29 hp=35/35 …]`
  - :35111 事件含 `结构化Gof79·GOF79·rally：[GOF79|normal|0|0] chosenAbility 40 buffSelf · ta20 self ⇒ 自身 addStats(buffType1) 近战 +1（Beast Snagga Boy 当前近战 4；永久，无 until* 旗标）`
- `S491c_GOF79_NEG.log`
  - :35025 `precondition: friendlyBeastsOnBoard=0 (expect 0)`
  - :35084 `GOF79_RESULT fixture=GOF79_NEG playCode=0 landedSlot=3 onBoard=True attack=3 rangedAttack=1 health=3/3 countersBefore[exec=0 applied=0 declined=0 drift=0] countersAfter[exec=0 applied=0 declined=0 drift=0]`
  - :35087 `diagReadOnly: ownsForTest=True handlesKeywordForTestNow=True unitHasRally=True counters[exec=0 applied=0 declined=0 drift=0]`
  - 事件尾：部署（能量 18）→ `Beast Snagga Boy 触发 RALLY：「If you control a Beast, gain +1 [Attack]」` → 潮涌复制 → 回合初相位；**没有** `结构化Gof79` 日志。

判读：正向是结构化 owner 自己的日志 + 独立计数 + 近战 4 三证同向。负向结果（攻击 3、不加）正确，但执行者是旧路，不是 owner 的 Reject 分支。旧路近似在本例给出相同终值；GOF79 owner 文件头宣称的「Reject ⇒ 本 owner 仍认领（declined+1），旧 ResolveOps 不跑」**在真 Player 的这一条负向样本里没有发生**。原因待钉（§四·1）。

### 3.2 Unstable81（B485UNSTABLE81）

- `S491c_UNSTABLE66.log`（AI 先手，ensureMyTurn 后 turn=2）
  - :35096 `after play: code=0 slot=3 onBoard=True hp=5/5 atk=3 hasUnstable=True`
  - :35098 `boardBeforeKill: [p0s3 GOF66 hp=5/5 atk=3 rng=5 …] [p0s4 ASH1 hp=33/35 …] [p1s4 GOF29 hp=33/35 …]`
  - :35115 `UNSTABLE66_RESULT … hurtReturned=99 victimStillOnBoard=False victimAlive=False victimHp=-94 countersBefore[exec=0 …] countersAfter[exec=1 declined=0 emptyPool=0 pickRolls=1 dmgRolls=1 dmgEvents=1 totalDealt=2 drift=0] last[pool=2 pickIdx=1 tgtSeat=1 tgtSlot=4 tgtName=Grukk Face-Rippa rolled=2 dealt=2 hpBefore=33 hpAfter=31]`
  - :35116 `boardAfterKill: [p0s4 ASH1 hp=33/35 …] [p1s4 GOF29 hp=31/35 …]`
  - :35117 事件 `<E22>不稳定：Grukk Face-Rippa 挨了 2 点（随机自爆·结构化Unstable81·GOF66） <E23>P1 的 Rokkit Boy 阵亡，进弃牌堆`
- `S491c_UNSTABLE3.log`（AI 先手，turn=2）
  - :37434 `boardBeforeKill: [p0s3 GOF3 hp=2/2 atk=2 rng=0 …] [p0s4 ASH1 hp=33/35 …] [p1s4 GOF29 hp=33/35 …]`
  - :37455 `UNSTABLE3_RESULT mode=SINGLE … hurtReturned=99 copiesPlayed=1 stillOnBoardAlive=0 countersAfter[exec=1 declined=0 emptyPool=0 pickRolls=1 dmgRolls=1 dmgEvents=1 totalDealt=2 drift=0] last[pool=2 pickIdx=0 tgtSeat=0 tgtSlot=4 tgtName=Anvirr Keltoc rolled=2 dealt=2 hpBefore=33 hpAfter=31]`
  - :37456 `boardAfterKill: [p0s4 ASH1 hp=31/35 …] [p1s4 GOF29 hp=31/35 …]`（ASH1 −2 = 不稳定；GOF29 −2 = Backlash）
  - :37457 事件 `<E19>Bomb Squig 触发 BACKLASH：「Deal 1-2 damage to all enemies」 <E20>BACKLASH：「Deal 1-2 damage to all enemies」对 1 个目标造成 2 点伤害（共 2） <E21>不稳定：Anvirr Keltoc 挨了 2 点（随机自爆·结构化Unstable81·GOF3） <E22>P1 的 Bomb Squig 阵亡，进弃牌堆`
- `S491c_UNSTABLE3_CHAIN.log`（本机先手，turn=1）
  - play#1/#2/#3 均 `code=0`，依次落 p0s3 / p0s2 / p0s1，均 hp=2/2。
  - :35126 `UNSTABLE3_RESULT mode=CHAIN … copiesPlayed=3 stillOnBoardAlive=2 countersBefore[exec=0 …] countersAfter[exec=1 declined=0 emptyPool=0 pickRolls=1 dmgRolls=1 dmgEvents=1 totalDealt=3 drift=0] last[pool=4 pickIdx=2 tgtSeat=0 tgtSlot=4 tgtName=Anvirr Keltoc rolled=3 dealt=3 hpBefore=35 hpAfter=32]`
  - :35127 死后 `[p0s2 GOF3 hp=2/2 …] [p0s3 GOF3 hp=2/2 …] [p0s4 ASH1 hp=32/35 …] [p1s4 GOF27 hp=34/35 …]`
  - :35128 事件 `BACKLASH … 对 1 个目标造成 1 点伤害（共 1）` → `不稳定：Anvirr Keltoc 挨了 3 点（随机自爆·结构化Unstable81·GOF3）` → 阵亡。

判读：GOF66 与 GOF3 均走到结构化执行体（日志带「结构化Unstable81·卡号」+ 计数 + 实际血量变化三证）。候选池 pool=2 = 双方督军（死者被排除）；pool=4 = 双方督军 + 另两张 GOF3。GOF3 场景 Backlash 与 Unstable 各造成 2 点，分别落到敌方督军与我方督军，顺序与 owner 声明一致。连锁：真 Player 随机源把 3 点打到我方督军，未击毙另一张 GOF3，因此**未观察到 depth≥2 连锁**；空池同理未出现。二者仍只有 Editor L1（`B485_Unstable81_Assert` 271/0/0）覆盖，不计入 Player 已验。

### 3.3 Pray655（B486PRAY655）

- `S491c_PRAY655_SOR15.log`（本机先手，turn=1 上场；过回合后 turn=3 祈祷）
  - :35077 `after play: code=0 slot=3 onBoard=True`；:35078 `beforePray: self[id=SOR15 hp=4/4 atk=2 shield=0 pe=none activeEnchantments=0 activeEffects=0]`
  - :35133 `pray: CanUseActiveAbility(slot=3, targetSlot=-1)=0`
  - :35134 `praySelector: opened=True hasAbilityCmd=True altKeyword=pray unitHasAbility=False`
  - :35160 `RESULT simCode=0 canCode=0 slotStill=True peId=9218576fd3e26554db5b4c239a36dbc7 counteredAfter[exec=1 attachments=1 already=0 declined=0 drift=0] countersBefore[exec=0 attachments=0 already=0 declined=0 drift=0]`
  - :35161 `afterPray: self[id=SOR15 hp=4/4 atk=2 shield=1 pe=attached activeEnchantments=1 activeEffects=1]`
  - :35163 事件 `<E36>附魔层：把「Pray Enchantment」挂到「Celestian」身上（#id 0，buffType 15，spellType 0，来源 Celestian） <E37>Celestian 触发 PRAY：「Gain Shield」 … <E39>P1 的 Celestian 执行了祈祷 <E40>PRAY：「Gain Shield」给了 1 个目标`
- `S491c_PRAY655_SOR26_b.log`（本机先手，turn=1 上场；turn=3 祈祷）
  - :35076 `beforePray: self[id=SOR26 hp=6/6 atk=5 shield=0 pe=none …] board: [… ASH1 hp=35/35 …]`
  - :35131 `nextOwnTurn: turn=3 active=0 … self[id=SOR26 hp=6/6 atk=5 shield=0 pe=none …] [… ASH1 hp=33/35 …]`（敌方回合督军受了 2）
  - :35132 `pray: CanUseActiveAbility(slot=3, targetSlot=-1)=0`；:35133 `praySelector: opened=True hasAbilityCmd=True altKeyword=pray unitHasAbility=False`
  - :35157 `RESULT simCode=0 canCode=0 slotStill=True peId=9218576fd3e26554db5b4c239a36dbc7 counteredAfter[exec=1 attachments=1 already=0 declined=0 drift=0]`
  - :35158 `afterPray: self[id=SOR26 hp=7/7 atk=5 shield=1 pe=attached activeEnchantments=1 activeEffects=1]`
  - :35159 `boardAfterPray: [p0s3 SOR26 hp=7/7 atk=5 rng=4 … shield=1 alive=1] [p0s4 ASH1 hp=34/36 atk=2 … shield=0 alive=1] […]`
  - :35160 事件 `<E32>附魔层：把「Pray Enchantment」挂到「Aestred-Thurga」身上（#id 0，buffType 15，spellType 0，来源 Aestred-Thurga） <E33>Aestred-Thurga 触发 PRAY：「Give +1 Health to your units」 <E34>—— 事件「prays」触发：「Aestred-Thurga」的监听器 → 友方 prays unit → give it Shield —— <E35>事件 TriggeredPray 已由监听者「Aestred-Thurga」派发（原版 AbilityTrigger） … <E37>P1 的 Aestred-Thurga 执行了祈祷 <E38>PRAY：「Give +1 Health to your units」给了 2 个目标 <E39>事件触发：「give it Shield」给了 1 个目标`
- `S491c_PRAY655_SOR6_b.log`（本机先手，turn=1 上场；turn=3 祈祷，targetSlot=4）
  - :35077 `beforePray: self[id=SOR6 hp=3/3 atk=1 shield=0 pe=none …] [… GOF29 hp=35/35 …]`
  - :35134 `nextOwnTurn: turn=3 active=0 … self[id=SOR6 hp=1/3 atk=1 shield=0 pe=none …] [p1s4 GOF29 hp=34/35 …]`（敌方回合 SOR6 受了 2、敌督军 35→34）
  - :35135 `pray: CanUseActiveAbility(slot=3, targetSlot=4)=0`；:35136 `praySelector: opened=True hasAbilityCmd=True altKeyword=pray unitHasAbility=False`
  - :35159 `RESULT simCode=0 canCode=0 slotStill=True peId=9218576fd3e26554db5b4c239a36dbc7 counteredAfter[exec=1 attachments=1 already=0 declined=0 drift=0]`
  - :35160 `afterPray: self[id=SOR6 hp=1/3 atk=1 shield=0 pe=attached activeEnchantments=1 activeEffects=1]`
  - :35161 `boardAfterPray: [p0s3 SOR6 hp=1/3 … pe 由 afterPray 行给出] … [p1s4 GOF29 hp=32/35 …]`
  - :35162 事件 `<E47>附魔层：把「Pray Enchantment」挂到「Battle Sister Gunner」身上（#id 0，buffType 15，spellType 0，来源 Battle Sister Gunner） <E48>Battle Sister Gunner 触发 PRAY：「Deal 2 damage to an enemy」 … <E50>P1 的 Battle Sister Gunner 执行了祈祷 <E51>（按原版 targetCriteria 36 格筛（(ab=-1, lg=0)）：5 → 1） <E52>PRAY：「Deal 2 damage to an enemy」对 1 个目标造成 2 点伤害（共 2）`

判读：三张 SOR 真卡都从「真抽牌口以外」的夹具注入手牌，再经 `SimulatePlay`→`RuleCore.PlayCard` 真实上场，下一回合经选择器点「能力」真祈祷。三张都得到：结构化计数 `exec=1 attachments=1 already=0 declined=0 drift=0`、`Enchantments.FindPray` 返回 PE 实例（模板 id `921857…`）、`ActiveEnchantments=1`、`ActiveEffects=1`；且旧正文可见 ops 全部照跑（SOR15 Gain Shield、SOR26 给 2 个友方 +1 生命、SOR6 对 1 个敌方目标 2 伤），SOR26 的兄弟 t660 TriggeredPray 监听者也照常派发并给出 Shield。PE 计数只 +1（不是旧直挂与结构化各挂一次的双发）。这覆盖了 owner 声称的新行为「active ca462 路补挂 PE」中「真祈祷会挂上 PE」的入口；**未测**：PE 后续摘下条件（真伤/回合开始 Faith+1）、重复祈祷幂等、存档/回放/重连表现层。

## 四、本轮新发现（未定性/未修，必须挂账）

1. **GOF79 负向在真 Player 未被结构化 owner 认领（结果仍正确，归因待钉）**。现象：`GOF79_NEG`（本机先手 turn=1，场上仅双方督军，无友方野兽）真打出 GOF79 后 `exec=0 applied=0 declined=0 drift=0`，攻击 3，日志无 `结构化Gof79`；而同一进程 1.2 s 后只读谓词 `StructuredGof79OwnsForTest=True`、`StructuredGof79HandlesKeywordForTest(ctx,u,"rally",null)=True`。正向同 build 同入口 `exec=1 applied=1`。中间 DLL `14b40141…` 上曾加 1.8 s 回合初稳定等待仍同样为 0（最终 DLL 亦同），排除「转场未稳」。候选解释（均未证）：pump 时刻 `Gof79ResolveSeat` 取不到归属、或 `TruthAbilityGate` 当时返回 Unsupported 后回落旧路、`structuredPilotOwned` 在 enqueue 时求值为假。下一步应在 `Gof79EvaluateKeyword`/`TryExecuteStructuredGof79Keyword` 加只读一次性探针（记录 enqueue 与 pump 两次求值的 carrier 归属、Verdict、Reason、FieldsRead）再跑 NEG/POS；⛔ 在此之前不要改 owner 判据，也不要把它写成「Reject 分支已动态验证」。
2. **AI 先手时新上场单位下一回合仍 `Exhausted`（疑似既有引擎回合就绪问题，与本轮三 owner 无关）**。两次 Bot 先手进程（`S491c_PRAY655_SOR26` AI 先手、`S491c_PRAY655_SOR6` AI 先手）：`ensureMyTurn` 让 AI 走完第一拍后 ctx.Turn=2 active=0；真打出 SOR26/SOR6 于 turn=2；`SimulateEndTurn`→turn=3（active=1）→ `SimulateAiTurn`→turn=4（active=0）；此时单位仍活且未受状态，但 `CanUseActiveAbility=6 (ErrExhausted)`，选择器 `opened=False`。同两张卡在本机先手进程（turn=1 上场，turn=3 再动）`CanUseActiveAbility=0` 正常。SOR15 带 Vanguard，仅在本机先手进程测过，未做 AI 先手对照。可能是 `SimulateAiTurn` 在 turn0→2 的推进/就绪记账与正常开局不同，也可能是真实就绪复位缺陷；**未定性、未改代码**。若属实会影响「敌方先手时玩家新下的单位下一回合能否行动」，建议下一会话优先用只读探针（`DeployedTurn`、`Exhausted`、`Turn`、reset 调用点）在真 Player 自然局对照组钉死，并按结论决定是否立 issue。
3. **测试口经验（供后续夹具）**：`BattleDriver.SimulateUseAbility` 包装要求 `u.HasAbility`（旧正文 Ability）或 ④ 档纯主动能力；带替代行动关键词的祈祷卡（`AlternativeActionKeyword="pray"`、`u.HasAbility=False`）会被它直接回 `14 ErrNoAbility`，而 `RuleCore.CanUseActiveAbility=0` 且选择器 `Ability` 项亮着。正确做法是照 `-wfhuman` 的 `NextUiAction` 逐拍：`SimulateOpenCommand` → `HasCommand(AttackKind.Ability)` → `SimulateCommand` →（需目标时）`SimulateResolve`。另外新上场单位同回合 `CanUseActiveAbility=6`（Vanguard 的 SOR15 亦然），要过一回合再祈祷。旧日志里对被替换的尝试（`S491b_*`）不要当成功证据。

## 五、账务口径（本轮未改台账）

- 已实现(Editor绿) 仍 **428/1814 = 23.59%**；本轮没有新增 owner、没有新增 Editor 行、没有改 truth/台账/evidence_index。
- 批验收（代理验收）**0 行 / 0 卡**；用户核销 **0 条**。本报告的 Player 定向读数属于 L2 定向命中证据，只能说明「真 Player 真入口下这些样本走到了结构化执行体并产生预期读数」，**不等于**整族验收：GOF79 负向归属未明；Unstable81 只代表 GOF66/GOF3（其余 16 张同表未逐张动态打）；连锁/空池未命中；Pray655 只抽 SOR15/SOR26/SOR6 三张（剩余 20 行未逐张动态打），PE 后续生命周期未验；三批旧近似偏差（Unstable 候选槽序/Hurt 签名、Pray 幂等/时点/PE 手写近似）原样未改。
- `issues` 仍 11 条（`B00-I001` open、`B09-I001` fixed_pending_reverify）；本轮新发现 §四·1/2 尚未分配 issue 号，先在本报告与交接491挂账，待主会话/用户裁定是否转正式 issue。
- git：未 commit/push。工作区：`M BattleAutoDrive.cs`、`?? BattleDirectedFixture.cs`、`?? BattleDirectedFixture.cs.meta`、历史 `?? .claude/worktrees/`。Player 验证构建仍在 `_tmp_view/player/`（非离线交付/非 APK）；`LONG-01` 下次 PC 打包仍按原规则重打。

## 六、建议下一步

1. 先做 §四·1 的 GOF79 负向只读探针（不改判据），把「Reject 是否真的认领」钉死；再决定是否需要修 owner 或修交接485的声明。
2. 钉 §四·2 的 AI 先手就绪问题：若是引擎既有缺陷，它比继续加新 owner 更影响自然局；若只是夹具 `SimulateEndTurn` 用法差异，则在夹具层改用与自然 `-wfdrive` 相同的推进方式即可。
3. 补更多定向样本（可选）：Unstable81 其余代表卡/真正连锁（可考虑多打几张不同费用不稳定单位提高命中，或如实只交 Editor 结论）；Pray655 的 PE 摘除/重复祈祷动态；随后才回到交接490 §六·2 的单子代理合并降本 A/B 与 §六·3 的新候选分诊。本轮因把预算用于第一优先的动态证据与新发现，**②③ 尚未开工**。
