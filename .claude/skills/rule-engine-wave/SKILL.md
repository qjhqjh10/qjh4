---
name: rule-engine-wave
description: D4 战斗引擎结构化 owner 施工/分诊入口。用于把 RuleEngine 的 truth 整数行（trigger/ca/ta/buff/template）解码成规则卡、查原版反编译锚点、按现有 owner 模板实现或只读分诊；被主对话派战斗引擎批次时先读本 skill。
---

# rule-engine-wave（战斗引擎批次子代理薄入口）

> 正本不是本文件：规范与红线挂在仓库资料区，本 skill 只负责把你领到那里。

## 开工必读（按顺序）

1. `d:/4/Unity/资料/完全复刻/判据/原版规则档案/README.md` —— 工具用法、三层边界、锚点格式。
2. `d:/4/Unity/资料/完全复刻/判据/原版规则档案/战斗引擎子代理施工手册_v0.5.md` —— truth 字段字典、原版执行链、已落地 owner 模板食谱、新 owner 步骤、红线、交付格式。
3. `d:/4/Unity/资料/完全复刻/判据/战斗引擎分批台账/README.md` 的 §三/§四（证据级别与状态口径）；主对话本次简报里的白名单/红线优先于一切。

## 第一步命令

```bash
T="Unity/资料/完全复刻/判据/原版规则档案/tools/wf_rulecard.py"
python -I -X utf8 "$T" verify
python -I -X utf8 "$T" show <卡号或 row_uid> --out _tmp_view/s480_rulecard/<卡号>.md
python -I -X utf8 "$T" decomp <ca/trigger/buffType/ta/数值>
python -I -X utf8 "$T" find "<原版方法名/枚举名>"
```

读规则卡：能力头（trigger/abilityContext/闸）→ 本行 logic L1 → 待核清单 → 模板展开 → 锚点。待核清单只是机械抽取的风险点；⛔ 不要把 ⚠ 休眠块（K04 称该 ca 不读的脏数据）当有效载荷实现；未识别枚举（如 ChooseValueOptions 8/17）不猜。

## 工作口径

- 真相优先级：原版动态 > 原版反编译/truth（L0b）> Editor 断言（L1）> 正文旧路。可读 C# 部分方法为空壳，以 Ghidra `decomp_full/<类>__<方法>.c` 为准；复刻旧 RuleEngine/旧摘要不是字典真相源。
- 先分类：A 现有 owner 支持的同形 → 报候选；B 同机制新形状 → 新 owner/受控扩展；C 证据不足/冲突 → 只交证据。一次一批只做同构子簇。
- 新 owner：自有白名单（逐行、禁通配）+ live truth 严格形状闸 + 正确事件入口 + 复用唯一原语（Hurt/HealUnit/TargetCriteriaEval/TruthAbilityGate/B115 等）+ 独立计数 + 真行为 Editor 断言；漂移整行回落旧路不半执行。
- ⛔ 不改既有 owner 原表/原断言/truth/台账/RuleEngineTest；⛔ 不让产品伪造日志或 PersistentEffects；红断言先按原版裁夹具，真回归整批回退（T1 GSC45 教训）。
- ⛔ 子代理不跑 Unity/游戏/git 写、不改正本；worktree 基线可能远古，交付相对主仓当前源码的真实改动/新文件，由主对话逐文件合并实跑落账。
- 新读到的原版结论按 `atlas/anchors.tsv` 列格式写"回填建议"进报告（source/file/line/token/结论）；未整段实读的明说未定。

## 交回前自测（会话484 起 · 新方法标准步骤）
- 执行子代理写好自己的 `Editor/B48x_*_Assert.cs` 后，**交回主对话前必须跑**：`bash Unity/工具/ownerprobe/ownerprobe.sh --brief <AssertClass>`（会话488起推荐：只回摘要与FAIL/GAP行，输出 −97.8%；可省 `_Assert` 后缀；多目标/全量可 `--brief all` 默认并行），要求 **rc=0**；红时加 `-v` 看 FAIL 行 / `--diag` 看 JsonUtility 桩诊断。用法/已对齐基线/桩边界见 `Unity/工具/ownerprobe/README.md`。
- 它把同一份未改的 `Editor/*_Assert.cs` 与 `RuleEngine/Core/*.cs` 编成 net8 离屏控制台真跑（重编 ~1–3 s；Rally97 101、Ash73 67、Gsc45 94 与 Unity 终值逐字对齐；另带 11 张旧断言），专供抓首跑红/夹具错/形状闸误杀。
- ⚠ **它不是验收**：Unity Editor L1 / Player 仍是权威，最终计数以主对话 Unity 实跑为准；`UnityEngine.Random`/协程/表现层/UnityEditor API 不在覆盖内，`--diag` 报 mismatch/notes 或断言依赖 Unity-only API 时须在报告写明未离屏验证。新断言若用新 `Data/*.cs` 还需在 `ownerprobe.csproj` 显式加一行；主对话 Unity 对齐后可在 `Program.cs` Baselines 登记新终值。

## 交回格式（r5 瘦身版，默认）

按手册 §九精简：结论（认领行/状态）· 改动清单 · 原版证据与新锚点建议 · 正例/负例/边界证据 · 未证/待裁定 · 建议台账回写（只建议）。**目标 ≤150 行**；大表/全量日志/长清单放同目录附属文件，不贴正文；锚点只登记本次真正用于实现/证明的（执行批约 ≤12 条）。工具 v0.4 规则卡已自动提示模板 boardCriteria/预检吃随机/ca15 自指 buff/整卡 abilities 全览——先读规则卡再写闸。默认 1–3 行一个同形簇/一张卡；不可闭合只交 ≤1 页分诊，不硬写半成品。
