# gatekit — 闸 facts 数据驱动原型（会话496 · 方法优化）

> **定位**：纯工具/原型，**未集成产品、未改 `Unity/MyGame/Assets/**`**。把原子引擎 v7（`tactic_body_buffonly_timed`）与 v8（`keyword_unit_addtrait`）的
> 「canon 固定快照 + truth 逐格闸 + 运行期投影闸 + NEG 漂移矩阵」抽成 **每 lane 一份紧凑 `.lane` 政策 + 由 live truth 自动导出的 facts**，
> 由共享校验器 `cs/GateCore.cs` 解释。执行体/选靶/施加/日志/计数/ForTest 面仍归产品手写，本工具不生成也不替代。
> 🔶 工具/原型（非原版）。

## 一条命令自测

```bash
python -I -X utf8 d:/4/Unity/工具/atomkit/gatekit/selftest/test_gatekit.py --out d:/4/_tmp_view/s496_agents/method_gate/selftest_out
# → SELFTEST PASS=10586 FAIL=0 （net8 离屏编译 GateCore；不跑 Unity/Player/游戏；约 3 s）
```

单独生成（写 `--out` 目录，不碰正本）：

```bash
python -I -X utf8 d:/4/Unity/工具/atomkit/gatekit/gategen.py --out d:/4/_tmp_view/s496_agents/method_gate/selftest_out/gen --neg
```

## 目录

| 路径 | 行 | md5 | 作用 |
|---|---:|---|---|
| `lanes/v7_timed.lane` | 19 | `bc8009916db99efa6e0e50bd8a069200` | v7 政策（17 条指令）：tactic cardType20、2 行、AddStats bt1 + AddTrait bt3 traits5 个、到期 permanent/EOT/PTS、6 形状、6 卡 |
| `lanes/v8_unit.lane` | 12 | `c27a8a81687150e4cd9552fdd770495a` | v8 政策（11 条指令）：unit cardType0、2–3 行、keyword trigger 绑定、AddTrait bt3 traits{350,460,930}、到期 permanent/EOT、1 形状、2 卡 |
| `gatelib.py` | 213 | `c74335815befaa258da555aec38b7189` | DSL 解析；live truth + `gt_canon.py` → 逐卡 canon/行事实（不手写逐卡常量） |
| `gategen.py` | 149 | `0552009eea5678ca90f14bf158147d35` | 生成 facts C#/JSON、canon 表、NEG TSV；`--neg` |
| `negmatrix.py` | 281 | `2a618c334f5149125a43fce9c9644e0e` | 从 DTO schema + 政策/事实自动枚举 NEG 漂移矩阵（truth 逐叶 + 运行期逐格） |
| `cs/GateCore.cs` | 345 | `f1817e9233947c6e1029ac2364e05119` | **共享校验器产品候选**：规格模型 + `GateTruth.Check` + `GateRuntime.Check`（只判定不施加） |
| `selftest/test_gatekit.py` | 313 | `3a81a7c839a2484d9ac57af9a48c12df` | 自测总控（生成→编译→正例→手写等价→NEG 对拍→自动矩阵） |
| `selftest/product_negs.py` | 144 | `a45d696dea119e95e291af2be1ac8900` | 只读解析 B498/B499 手写漂移用例 + 真实 ownerprobe 日志 |
| `selftest/rtnorm.py` | 194 | `e9792db0b5c2dfcbfad4f54b068abd4c` | 真实 rt 投影 → harness 输入（v7 `rt/*.json`；v8 探针落盘行） |
| `selftest/harness/*`（3 文件） | 149 | csproj `f9258543…` · Inputs `8d0377d6…` · Program `45ea410d…` | net8 离屏宿主 + 同形 DTO/CardDef stub（不是产品源码） |

生成工件（`selftest_out/gen/`）：`gate_facts_v7.g.cs` 64 行 `833f51c5…` · `gate_facts_v8.g.cs` 35 行 `f6f26a65…` ·
`gate_registry.g.cs` 9 行 · `canon_table.cs` 37 行 · `lane_facts_v*.json` · `neg_truth_v7.tsv` 6031 行 · `neg_runtime_v7.tsv` 1267 行 ·
`neg_truth_v8.tsv` 2349 行 · `neg_runtime_v8.tsv` 517 行 · `gen_summary.json`。

## 原型架构一页

```
 lanes/*.lane (政策: 原子白名单/形状/到期码/行数/绑定) ─┐
 live cards_truth.json + tools/gt_canon.py (只读) ───────┼─ gategen.py ─┬─ gate_facts_<cls>.g.cs  (GateLane: 政策 + canon 快照 + 逐行事实)
                                                         │              ├─ lane_facts_<cls>.json / canon_table.cs
                                                         │              └─ negmatrix.py → neg_{truth,runtime}_<cls>.tsv
 GateCore.cs (读取 GateLane) ← gates
   GateTruth.Check(lane, TruthCard, canonAbility, canonLogic[], kw) → Reject(reason,drift=false) | Ok(rows[])
   GateRuntime.Check(lane, entry, RtCard)                          → Reject(reason,drift=true)  | Ok
```

- **truth 闸**（等价 v7 `TryCompileTacticBuffOnlyTimedPlan` ①② / v8 `TryCompileUnitKeywordAddTraitPlan` ①②③ 的判定段）：先按
  `(abilityCanon, logicCanons[])` 查 canon 快照（v7=六对、abilityCanon=null；v8=两形状含 trigger/abilityContext）；再显式核 card/ability/逐行：
  chosenAbility、playersAffected 白名单、兄弟 payload 中性、criteria 40 格精确等于形状向量、buff 原子白名单（trait 集/数值 trait 区间/纯存在词=0/休眠属性/到期位）、
  v8 `trigger == 绑定关键字(kw)`。任一不符静默 false（零计数零 Drift）。
- **运行期投影闸**：卡种/IsUnit/targeted → trigger 行数及逐行 `{Ab,Lg,Trigger,TriggerValue,Ca,Pa}` 等于 truth 行事实 → 每行 criteria 35 整格 + 2 数组 + PlayerTurn∈{-1,0} →
  buffs 按 `Lg` 一一对应（数量/重复/越界/每格与 truth 行事实相等 + 五 until* 位等于到期码 + 中性字段零/false/空）→ 每行 damage 全零中性占位、heal/mana 无行、
  summon 全零中性 → 版本旗标/acting/level/conditions 空。任一不符 Drift=true。
- **行事实统一形状** `GateRow{Kind,BuffType,Ca,Pa,Shape,Melee,Ranged,Armour,Health,Trait,TraitValue,Expiry}`：v7 的 AddStats 四增量、AddTrait trait/traitValue/休眠 melee/range；
  v8 的四增量全 0 + trait/traitValue + Pa 镜像，皆同一模型，无 lane 特判。
- **NEG 矩阵**：truth 按 `gt_canon` 的 DTO schema（card 4 字段 + ability 全字段/四 criteria + 每行 logic 全嵌套：buff/criteria/countCriteria/multiplier/damage/heal/handBuff.cardEffect/targetCriteria/manaBuff/summon）
  逐叶改成必然不同的值（新值零→1、1→2、其它→1；字符串 `"gatekit_mut"`；数组追加）；运行期按规格构造期望投影后对闸读到的每个格（卡级 15、每行 trigger 6+criteria 37+buff 32+damage 6+summon 10+heal/mana 注入、TargetConditions、结构 5）各改一次。

## 自测证据（真实输出摘录；`selftest.out`）

- `harness[positive] truth=8 runtime=8 accepts=16`：v7 六卡真 truth + 六份真实 `rt/*.json`；v8 SOR27/GSC69 真 truth + `probe_post_filtered.txt` 运行期投影；**16/16 认领**。
- `v7 canon fixed snapshot string-for-string == handwritten _atomBuffOnlyTimedCanonPairs (12/12)` + `targeted {0,1,0,1,1,1}`；
  `v8 canon fixed snapshot == handwritten _atomUnitAddTraitCanonShapes`（2 形状：ability canon + 2/3 行 logic canon + trigger/ctx 全等）；逐行 kinds/expiries/traits/traitValues/shapes 与报告真值 8/8。
- `harness[manual_negs] truth=189 runtime=171 accepts=0`：把 B498/B499 手写的全部 **360** 条用例（v7 rt78+td78；v8 rt93+td111）变更表达式作用到真值上；
  原型 **189/189 truth 静默拒绝（Drift=false）+ 171/171 runtime 拒绝且 Drift=true**；产品真实 ownerprobe 日志同 360 条全部 PASS（720 行含 360 条 restored 全 PASS），名称集合完全一致。
- `harness[generated_matrix] truth=8378 runtime=1790 accepts=8`：自动矩阵 **truth 8378/8378 拒绝零 Drift**（v7 6030 / v8 2348）、**runtime 突变 1782/1782 拒绝 Drift=true**（v7 1266 / v8 516）、
  合成期望投影 8/8 未突变先接受。手写实改到的不同字段/格（v7 truth77 + runtime78；v8 truth111 + runtime93）**全部包含**在自动矩阵内（missing 0）。

## 边界与未证

- 原型是**离线对拍**：`GateCore.cs` 用同形 stub 编译（net8 `dotnet build` 0 错 0 警），**没有**用真实 `CardDef`/`CardAbilitiesTruth` 类型编译、没有接进 `RuleEngine`、没跑 Unity/Player/游戏/ownerprobe。
  canon 串由 Python `gt_canon.py` 对等实现预计算传入（与产品 `GtCanonLogic` 的同源已由 lanespec/规则档案校准）；产品私有函数未直接调用，产品结论取自冻结源码快照与已落盘真实日志。
- 冻结快照 `_tmp_view/s496_agents/method_gate/snap/AtomEngine_live.cs` md5 `34a920cc…`（v8 交付态）；之后并行子代理又改了 live `AtomEngine`/`B499`，本工具不依赖其瞬时状态，truth md5 仍 `2e1f9bb6…`。
- v8 运行期基准来自探针打印行：探针未打印的 26 个 criteria 格、summon 除 ab/lg/units 外 7 旗标、v7 版本/条件旗标按中性默认填（该卡 B498/B499 正向实跑已通过同一闸）；手写 NEG 实际改到的格全部有打印值。自动矩阵中未被手写覆盖的新增格只证明「规格自洽下会被拒」，未逐条跑产品。
- GateCore 只判定：**不生成**执行体/目标解算/施加原语/日志/计数/ForTest 面，也不决定政策是否正确。生成 facts 锚定生成时 truth；truth 正本变化后须重生成并重跑整套自测。

## 建议并入 `atomkit/README.md`（由主对话执行；本代理未改原 README）

建议在 `## C. lanespec 原型 + tax 量化` 之后、`## 交付边界` 之前新增一节（同时更新首行工具包描述与交付边界）：

```markdown
## D. `gatekit/` —— 闸 facts 数据驱动原型（会话496 · 方法优化；未集成产品）

python -I -X utf8 d:/4/Unity/工具/atomkit/gatekit/selftest/test_gatekit.py   # → SELFTEST PASS=10586 FAIL=0（约 3 s，net8 离屏）
python -I -X utf8 d:/4/Unity/工具/atomkit/gatekit/gategen.py --out <scratch>/gen --neg

- `.lane` 政策（v7 17 / v8 11 条指令）+ live truth/gt_canon → `gate_facts_*.g.cs`（v7 64 / v8 35 行）；共享 `cs/GateCore.cs`（345 行）解释为 canon 查表 + truth 逐格 + 运行期投影闸；
  `negmatrix.py` 自动产 NEG 漂移 TSV（v7 truth 6030 + runtime 1266；v8 truth 2348 + runtime 516）。
- 自测：真实 truth/rt 正例 16/16 认领；手写 canon v7 12/12 串 + targeted、v8 两形状全字面量一致；手写 360 条漂移用例原型判定与 B498/B499 真实 ownerprobe 日志 360/360 一致；自动矩阵 10160 例全按期望拒绝。
- 只是离线原型（stub DTO/harness；不跑 Unity/Player；不写产品）。收益/迁移建议见 `_tmp_view/s496_agents/method_gate/REPORT.md`：v8 型新 lane 估 ~225 行；v7 型估 ~445–460 行（到不了 250–300）；共享核心 345 行一次性；断言 NEG 用例手写量归零但生成数据行更多。
```
