# 会话484 · 优化试点落地：ownerprobe net8 行为自测宿主（主 ROI）+ 规则卡 v0.6.0 运行期投影预览

> 2026-12-30 · 用户「按照你的建议执行」。执行会话483流程分析的①/②建议：先落地 ② ruleprobe 自测宿主并实测对齐，同时做主对话可立即完成的快赢（规则卡运行期投影预览）。③ 同形族表驱动为周级投入，本轮未开工。
> **收尾状态（2026-12-30 用户口令收尾交接）**：主提交 `f1713b28`（会话482–484合计43文件+5978/−55）已本地提交；`git push` 单次尝试 rc=128 Connection was reset，远端未同步（按规矩不重试）。核销0、批验收0；剩余优化见 `交接_第四百八十四会话.md` §四。下文 md5 中 `progress_summary.md` 以收尾最终 `43cf2fb6…`、手册以最终 `88307632…` 为准。

## 一、结果一页

| 项 | 结果 |
| --- | --- |
| 引擎台账进度 | 未动：仍 **386/1814 = 21.28%**（会话483落账；批验收0）；本轮未改任何产品/断言/truth |
| 新工具 | `Unity/工具/ownerprobe/`（net8 离屏行为断言宿主）：**三张关键 owner 断言与 Unity 终值逐字对齐**，主对话独立复跑 rc=0 |
| 对齐主证据 | Rally97 **101/0/0**(expectedDrift68)、Ash73 **67/0/0**、Gsc45 **94/0/0**；另11张旧断言共14/14 GREEN约53 s；篡改truth副本/坏断言/throw 能抓红 |
| 性能 | 清空重建14张全编 **2.65 s**、增量约1.16 s；端到端 Rally97 **6.77 s** / Ash73 **4.49 s** / Gsc45 **3.63 s**（Unity 单次17–50 s且单实例） |
| 规则卡工具 | **v0.6.0**：`wf_rulecard.py runtime <cardId>` 运行期投影预览；`verify` §8 ASH73 5项冒烟+全1142卡渲染0异常，整体 PASS（md5 `a053f16df6f4237e03ce5d5649f75e69`，1848行） |
| 流程接入 | `.claude/skills/rule-engine-wave/SKILL.md` 新增「交回前自测」标准步骤；手册 r9/r10 补 runtime 与 ownerprobe |
| 子代理成本 | ownerprobe 开发：**300,427 tokens / 123 工具调用 / 1,373 s（约23分钟）**（一次性工具投入，不是每行重复成本） |
| 证据 | `evidence_index.tsv` 178→181行（+EV-484-TOOL-V060、EV-484-OWNERPROBE-PROGRAM、EV-484-OWNERPROBE-3KEY），刷新 EV-482-TOOL-V050 哈希至最终 v0.6.0；check_ledger PASS 0/0/28；verify-hashes PASS errors0 warnings9 passed29 |

## 二、ownerprobe —— 让执行子代理交回前自己跑真行为断言

### 2.1 交付（正本工具，全部在 `Unity/工具/ownerprobe/`）

- `ownerprobe.csproj`：net8 控制台，`EnableDefaultCompileItems=false`；只读 Include 产品 `RuleEngine/Core/*.cs`（新 owner 自动纳入）、Data 清单、以及**原样未改的 Editor `*_Assert.cs`**（当前14张）；产物/obj 已由工具自带 `.gitignore` 忽略。未改旧 `Unity/工具/ruleprobe/`、未改产品源码/断言/truth/台账。
- `Program.cs`：反射调 `Run()`、采集 `Debug.Log`、解析汇总行、与登记的 Unity 基线比对；退出码 **0** 全绿且命中基线、**1** FAIL/GAP/基线或逐行不一致、**2** 编译失败/异常/无汇总行、**64** 用法错；输出耗时/内存/诊断。
- `UnityStub.cs`：UnityEngine 桩——Debug/TextAsset/Resources（**多根真读盘**：RuleEngine/Resources 优先，再 Assets/Resources、Assets/*/Resources——实测 `related_cards.json` 在 `CardPresentation/Resources`，只挂一个根会静默缺表）/Random（近似，带调用计数）/JsonUtility 转发。
- `UnityJsonShim.cs`：自写 Unity JsonUtility 兼容反序列化层——缺席嵌套 `[Serializable]` 类→非 null 物化递归；缺键保留字段初值；缺数组→null；漏 `[Serializable]` 类型整字段忽略。三张必对齐断言 `--diag`：`lenientNumbers=0 mismatches=0 nullMaterialized=0 notes=0 unity_random_calls=0`；`cards_truth` 真读 1,415,327 字符与 Unity PASS 行一致；cards_engine 5,860,200 字符。
- `ownerprobe.sh`：Windows bash 入口，构建失败立即停不拿旧 dll 跑，多目标各自独立进程，`all`/`--list`/`--help`/`-q`/`-v`/`--diag`/`--extra <scratch单文件> <类名>`/`--expect`/`--resources`/`--rebuild`。
- `README.md`（约165行）：做什么/不是验收/运行/加断言/基线/读数/桩边界/常见红。scratch 报告 `_tmp_view/s484_ownerprobe/REPORT.md`（85行）+ `TOOL_FEEDBACK.md` + 性能/红测试证据。

### 2.2 标准用法（已写入 skill 与手册 r10）

```bash
bash Unity/工具/ownerprobe/ownerprobe.sh -q B483_Ash73_Assert        # 断言全绿 rc=0
bash Unity/工具/ownerprobe/ownerprobe.sh B482_Rally97 B482_Gsc45     # 多张各自独立进程
bash Unity/工具/ownerprobe/ownerprobe.sh --list | all | --help
# 红：-v 看每条 FAIL detail；--diag 看 JsonUtility/Random 桩诊断
```

- **子代理交回前必须** `ownerprobe.sh -q <自己新断言>` rc=0；新断言写在 `Editor/B48x_*_Assert.cs`（全局命名空间、static Run、末尾 `TOTAL pass=.. fail=.. gap=..` 或 `PASS=.. FAIL=.. GAP=..`），在 csproj 被测断言组加一行；临时可用 `--extra <scratch文件> <类名>`。主对话审合后仍照旧开 Unity 做权威实跑/回归，再在 `Program.cs Baselines` 登记新终值（未登记 `baseline=none` 只按 fail=0&&gap=0 判绿，不防计数漂移）。
- **定位**：只是子代理内环快测场；Unity Editor L1 / Player 才是正式证据/验收。

### 2.3 对齐证据（子代理实跑 + 主对话独立复跑）

| 断言 | Unity 终值 | ownerprobe | 对齐级别 |
| --- | --- | --- | --- |
| B482_Rally97_Assert | 101/0/0 expectedDrift68 | 101/0/0 | Tag 行逐字同序 + 34,552 条产品诊断多重集零差 |
| B483_Ash73_Assert | 67/0/0 | 67/0/0 | Tag 行逐字同序 + 34,452 条产品诊断零差 |
| B482_Gsc45_Assert | 94/0/0 | 94/0/0 | Tag 行逐字同序 + 34,421 条产品诊断零差 |
| B481_FollowUp410 / B480_Mob97 / B480_SelfDestruct52 / B480_Codex145 / B479_TriggerEffects / B479_Mob300 | 154/107/89/49/73/81 | 全部一致 | Tag 行逐字同序 |
| B476_TraitBuff 221、B477_GatedTrait 132、B477_Control 82、B477_TraitAura 90、B478_AdjacentUnits 67 | 全部登记基线 | 全部一致 | 仅核汇总数（未逐行 diff） |

- 子代理终版 `ownerprobe.sh --no-build -q all`：**14/14 GREEN，rc=0，约53 s**。
- **主对话独立复跑**（会话484）：`bash Unity/工具/ownerprobe/ownerprobe.sh -q B482_Rally97_Assert B483_Ash73_Assert B482_Gsc45_Assert` → rc=0，3个 baseline MATCH，总 wall ≈13.3 s；输出 `_tmp_view/s484_main_check.out`。
- **能抓红**（只在 scratch 副本/临时 extra，正本未动）：篡改 truth 副本 ASH73 伤害 5→6 跑真 Ash73 → 44/23/0 rc=1（正是会话483首跑历史红数字）；同副本改 GOF97 chosenAbility 130→110 跑 Rally97 → 82/19/1 rc=1，无关 Gsc45 仍94/0/0 rc=0；坏副本断言改门槛→66/1/0 rc=1；Run() throw→rc=2；`--expect` 不符→rc=1；编译失败→rc=2 不跑旧 dll。
- **性能实测**（dotnet 8.0.425，最终14张）：清空重建 2.65 s；无改动增量 1.16–1.17 s；改源整程序集重编 2.40–2.59 s。端到端增量+运行：Rally97 6.77 s、Ash73 4.49 s、Gsc45 3.63 s。纯跑 `--no-build -q` 三次：Rally97 进程 wall 5.82–6.08 s／峰值180.5–182.1 MB、Ash73 3.51–3.86 s／159–163 MB、Gsc45 2.68–2.70 s／132 MB。对比 Unity 单次17–50 s且单实例：一次 Unity ≈ ownerprobe 3–12 次「改→重编→跑」。

### 2.4 残余风险 / 边界（不可把离屏绿当验收）

1. **JsonUtility 兼容层是实证近似**：未对照边界含 JSON 显式 null 给 `[Serializable]` 类字段、`List<T>` 字段、`[SerializeField]` 私有字段、结构体内嵌套类、`ToJson`（STJ近似）。当前真数据只命中已证路径（三张 --diag 全0）；新 DTO 若触发 notes/mismatch 必须回 Unity 对照。
2. **非 JsonUtility 的 Unity 语义**：`UnityEngine.Random` 是 System.Random 近似（被测三张调用数0，不依赖）；`[RuntimeInitializeOnLoadMethod]` 不执行；无协程/帧/场景/表现层；引用 UnityEditor/CardPresentation/Vector 等的旧断言编不过（实测 B478_TargetSide 缺 CardPresentation），仍只能 Unity 跑。`TutorialDatabase` 装载路径、`ForcedAttackRefundMap/OffensiveCardMap` 新路径未逐条对照；后5张仅核汇总数。
3. **编译清单/基线漂移**：Core 通配自动纳入，但新增 `Data/*.cs` 必须手工入 csproj（否则 CS0246 或 partial 兜底静默）；新断言未登记基线不防计数漂移。子代理报告旧 `ruleprobe.csproj` 缺新 `Data/EnvB466TruthRaw.cs` 等，按红线未改旧工具；新工作优先用 ownerprobe。
4. **不是正式验收**：只测 RuleEngine 离屏逻辑；画面/表现/真机/多人/原版动态对拍不在覆盖内。最终计数与台账证据仍由主对话 Unity 实跑确认。

## 三、快赢：规则卡 v0.6.0 `runtime` 运行期投影预览

- `Unity/资料/完全复刻/判据/原版规则档案/tools/wf_rulecard.py` v0.5.0→**v0.6.0**（1693→1848行 md5 `a053f16df6f4237e03ce5d5649f75e69`）。
- 新命令 `python -I -X utf8 wf_rulecard.py runtime <cardId> [--out f]`：直接读 `cards_engine.json` 打出该卡运行期投影：
  - `triggerAbilityIndices` 逐行 ab/lg/trigger/triggerValue/ca/pa + 枚举名（提示普通卡这些行没有 Ta/Fm/Mult，运行期 row.Ta 等缺省 -1，⛔ 别拿它核 truth 的 ta/fm）。
  - `abilityTargetCriteria` 逐行非中性 36 格与 ta 枚举名。
  - **`unitConditions`** ab/lg/role/cond/ex + 枚举名（cond220 警示“dealtKillDmg 枚举名误导，实为将死”）；显式提示普通卡条件读 `card.Conditions`/`TryGetCondition(ab,lg,role)`，`AbilityTargetConditionAt` 只读模板字典、普通卡恒 null（正是 ASH73 首跑44/23根因）。
  - `abilityDamage` min/max/type/opt + DamageType/_valopt_note 枚举；`abilityActingCriteria`/`abilityLevelCriteria` 非中性格；`abilityHeal`/`abilityMana`；`abilitySummon` ids/flags；`abilityBuffs` 摘要。
- `verify` 新增 §8：ASH73 投影 5 项冒烟（ca325 行、cond220、role target、ta110、读取口提示）+ 全 **1142 张卡**渲染零异常；整体 PASS fails=0、锚点 ok=120 bad=0。实测 `runtime ASH73` 直接暴露了上一会话 subagent 需要手翻 cards_engine 才能发现的 unitConditions 与行投影。
- 文档：规则档案 README 标题/用法/变更记录 v0.6.0；手册 r9。`verify` 仍 PASS。

## 四、流程接入

- `.claude/skills/rule-engine-wave/SKILL.md`：新增「交回前自测（会话484 起 · 新方法标准步骤）」——执行子代理写完断言必须 `ownerprobe.sh -q <AssertClass>` rc=0，红时 -v/--diag；明确不是验收、Unity 权威、残余边界。
- `战斗引擎子代理施工手册_v0.5.md`：r9 runtime 预览；r10 ownerprobe 用法/对齐数据/性能/风险/接入要求。

## 五、未完成 / 下一步

1. **A/B 试跑**：下一个新 owner 批次起按新简报执行（先 `wf_rulecard runtime` 看投影→施工→写断言→**ownerprobe rc=0**→交回），记录首跑红因/tokens/耗时/主对话裁红轮数，对比会话481–483基线（46–55万tokens/路、首跑4/6路有红）。本轮是工具落地与对齐证据，尚无新批次A/B实绩。
2. **建议下一会话继续优化①**：公共 owner 脚手架/自动生成（canon快照/形状闸/计数/ForTest 模板、共享断言夹具库、自动 DRIFT 变异生成）；可先用 ownerprobe 作快速回归验证生成器产物，再挑一个真实新 owner 试点对比手写行数与 tokens。
3. 优化③同形族表驱动通用执行器为周级投入，尚未开工；可用 `pending` 完整 canon 聚类先选1–2个≥5行高频族试点。
4. 动态验收/Player定向夹具仍0，B00-I001仍open；台账进度仍386/1814（本轮未动引擎行）；收尾时会话482–484改动已随主提交 `f1713b28` 本地提交（push 单次尝试失败，远端未同步，见上）。
5. 旧 `ruleprobe` 未被修改；如继续维护它，需由主对话决定是否把缺失的新 Data 文件补齐（子代理报告其清单可能已编不过；ownerprobe 是独立正确清单）。

## 六、本轮文件指纹（会话484新增/改动）

- 新增未跟踪：`Unity/工具/ownerprobe/{.gitignore,README.md,Program.cs,UnityStub.cs,UnityJsonShim.cs,ownerprobe.csproj,ownerprobe.sh}`（bin/obj被工具.gitignore忽略）；报告本文件、交接484；scratch `_tmp_view/s484_ownerprobe/`、`_tmp_view/s484_main_check.out/.err`、`_tmp_view/s484_runs_check_*.out`。
- 修改：`wf_rulecard.py` md5 `a053f16d…`；规则档案 README md5 `bd70e61d…`；手册 md5 见最终文件；`.claude/skills/rule-engine-wave/SKILL.md`；`evidence_index.tsv` 181行 md5 `b41b0691398f9d4350ada1cbaad6eb5b`；`progress_summary.md` md5 `43cf2fb6…`（收尾重生成）（仅证据计数更新，行状态不变）。产品源码/断言/truth本轮未动。
- 子代理成本：ownerprobe 300,427 tokens/123工具/1373 s；主对话独立复跑3断言13.3 s rc0。
