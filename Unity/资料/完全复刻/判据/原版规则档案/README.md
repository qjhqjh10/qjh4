# 原版规则档案（战斗引擎子代理加速设施 · v0.7.1）

> 立：会话480（2026-12-30）。目的：把"每接一批新卡都重新翻 truth 整数、重新全库 grep 反编译"改成
> **规则卡（自动解码）+ 锚点表（实读一次、反复复用、可机验）+ 施工手册/skill**。
> 本目录只读资料/只产工具与文档；**不改产品源码、不改 truth、不改战斗台账**。子代理仍按原口径由主对话派工、实跑、落账。

## 一、三十秒上手

```bash
T="Unity/资料/完全复刻/判据/原版规则档案/tools/wf_rulecard.py"
python -I -X utf8 "$T" show UM82                 # 某张卡的规则卡（全部账本行 + 模板展开 + 锚点）
python -I -X utf8 "$T" show "UM82|normal|0|0"    # 只出一行（row_uid）
python -I -X utf8 "$T" show UM82 --out _tmp_view/s480_rulecard/UM82.md
python -I -X utf8 "$T" decomp ca260              # 按 ca/trigger/buffType/ta/枚举名/关键词查已登记锚点
python -I -X utf8 "$T" decomp ca260 --show       # 连反编译原文片段一起看（长）
python -I -X utf8 "$T" decomp trigger145
python -I -X utf8 "$T" decomp cond220            # 条件/机制锚点：condition 220 = EnoughPendingDamageToDie（枚举名 dealtKillDmg 误导）
python -I -X utf8 "$T" src BattleManager__CheckIfCodexTriggered.c 28 38   # 只读打印 Ghidra 原文片段（--clean 读 cpp2il）
python -I -X utf8 "$T" find "TriggerOtherCardAbility"   # 在可读 C# 工程按字面找符号（--regex / --ghidra）
python -I -X utf8 "$T" pending --by ca --top 15  # 未开工行按 ca 聚合（--by trigger/batch/pair/shape 粗形状指纹）
python -I -X utf8 "$T" owners codex              # 查已落地 owner 能力登记表 atlas/owner_caps.tsv（可筛标签/文件/关键词）
python -I -X utf8 "$T" runtime ASH73             # v0.6.0：运行期投影预览（triggerAbilityIndices/abilityTargetCriteria/unitConditions/abilityDamage…）
python -I -X utf8 "$T" pending --by canon --top 12 --uids   # v0.7.0：未开工行按完整 canon 精确聚类（gt_canon 全字段）
python -I -X utf8 "$T" pending --by family --top 15        # v0.7.0：数值幅度归一后的同形骨架聚类
python -I -X utf8 "$T" scaffold GOF79 --owner Gof79 --out _tmp_view/s485_scaffold/Gof79   # v0.7.0：新 owner 脚手架草稿（机械件；语义/运行期闸/执行体留 TODO）
python -I -X utf8 "$T" runtime SOR26 --json    # v0.7.1：机读运行期投影 JSON（含 engine_md5/projection；供生成器/断言矩阵消费）
python -I -X utf8 "$T" scaffold SOR26 --owner Pray655 --family --out _tmp_view/s486_pray/scaffold   # v0.7.1：按 pending 完整 canon 簇生成一表多卡家族草稿 + runtime/<Card>.json
python -I -X utf8 "$T" export --out _tmp_view/s480_rulecard/out --status 未开工  # 批量：每卡一个 md + index.tsv（--status 留空=全部）
python -I -X utf8 "$T" verify --verbose          # 指纹 + 逐行切片 + 枚举名比对 + 模板索引 + 锚点复验 + 冒烟
```

Windows Git Bash 下 `|` 要加引号。输出是纯 UTF-8 文本，可直接重定向成文件交给子代理读。

## 二、目录

| 路径 | 性质 | 说明 |
| --- | --- | --- |
| `tools/wf_rulecard.py` | 工具（Python 3 标准库，只读） | 规则卡（含 canonical 快照串）/ 单卡与批量 export / 锚点查询 / src 原文 / clean C# 查找 / 待办与粗形状聚类 / owner 登记查询 / 自校验 |
| `tools/gt_canon.py` | 工具（只读） | `GtCanonAbility/GtCanonLogic` 的 Python 对等实现（源自 UM82 子代理 canon_emu.py，已对 T9/UM82/TAU42 等 7 组串逐字校准）；`show` 直接输出 canon，不必每批重写 |
| `atlas/owner_caps.tsv` | 最小 owner 能力登记（34 个 owner tag） | 由台账已实现行聚合的 owner_tag→family_file/入口/行数/例；是索引不是严格形状规格，落地以源码头注为准 |
| `atlas/anchors.tsv` | 人工+子代理实读的锚点正本 | 每行一条"代码/机制 → 反编译 file:line + 校验片段 + 结论"；`verify` 逐条复验 |
| `atlas/template_path_ids.tsv` | 派生索引（86 行） | truth 里 `buff.enchantment.m_PathID` → 模板 uniqueId；由 `cards_raw.json` + `enchantment_templates.json` 生成 |
| `战斗引擎子代理施工手册_v0.5.md` | 指导正本 | truth 字段字典 + 原版执行链 + 已落地 owner 模板食谱 + 新 owner 步骤 + 红线 + 交付格式 |
| `../../../../../.claude/skills/rule-engine-wave/SKILL.md` | skill 薄入口 | 指向本 README 与手册；不替代主对话简报里的白名单/红线 |

## 三、三层边界（⛔ 不要越界）

| 层 | 工具给什么 | 可信度 | 谁负责 |
| --- | --- | --- | --- |
| L1 机械解码 | truth 原值 + 枚举名 + 模板展开 + 机械抽取的"待核清单"（RNG/动态倍率/限时/特殊目标池…） | 确定无损；但只是"数据说了什么"，不等于"原版会怎样跑" | 工具 100% 自动 |
| L2 语义锚点 | 某 ca/trigger/ta/buffType 在原版哪个方法哪几行、实读结论 | 实读一次后登记，可复验；未登记的如实说"未登记" | 子代理/主对话读原版后回填 |
| L3 落到新引擎 | 手册给 owner 模板食谱与红线；产品代码与断言 | 只有 Editor 实跑绿；不是原版动态对拍、不是批验收 | 执行子代理写，主对话审/合/实跑/落账 |

## 四、规则卡里每块怎么读

- **卡面（§0）**：`cards_engine.json` 的英文/中文描述，只作人读；规则以 truth 为准。
- **能力头**：`trigger`（何时/资格）、`abilityContext`、`triggerValue`、费用、`ability 级 targetCriteria`（候选闸）、`actingCardCriteria`、`boardCriteria`、`multiCountCriteria`、`priority`、`randomAbilityChoice`。主动能力另有 `ctx=active` 提示：费用是主动能力费用。
- **整卡 abilities 全览（v0.4.0）**：规则卡 §0 后列出 truth `abilities[]` 全部条目（含空占位/多条 logic/无 logic 行），原生 trait（如 Stomp）只作静态层提示；多 ability 卡不再只看账本单行。
- **模板 boardCriteria/ca15 自动警示（v0.4.0）**：模板展开会从 truth 模板卡读 `boardCriteria`（模板 JSON 不导出）并解释 triggerIf/countOptions/referenceValue；`countCriteria.maxTargets>0` 亮 ⚠⚠ 说明预检 `GetTargets(checkMaxTargets=1)` 会先消耗随机；`ca15` 的自指 buff 亮 ⚠ 说明不消费；模板末尾提示「外层同形≠可复用 owner」四要素。规则卡头部带工具版本+md5+gt_canon md5。
- **canonical 快照串**：规则卡在能力头代码块直接打印 `canon.ability[i] = …` 与全部 `canon.logic[i] = …`（= `RuleCore.GtCanonAbility/GtCanonLogic`，由 `tools/gt_canon.py` 实现，`verify` 用 7 组已落地串校准）。可直接抄进新 owner 的 `AbilityCanon/LogicCanon/TemplateLogicCanon` 做整副形状闸，不必再手写序列化器。模板展开里也打印模板 truth 的 canon。
- **本行 logic（L1）**：`chosenAbility`（做什么）、`targetCriteria`（选谁）、`playersAffected`、`multiplier`/`furtherMultiplier`、`damage`/`heal`/`buff`/`handBuff`/`manaBuff`/`summon`、`chanceOfHappening`。枚举一律带原版英文名。
- **K04 §三 读块（参考）**：每行 `chosenAbility` 后列出 `Unity/资料/卡牌制作_参数手册.md` 该 ca 支真正消费的块；数据里有非默认值但该 ca 不读的块会进"待核清单"标 ⚠ —— **可能是原版脏数据，⛔ 不要当有效载荷实现**。K04 是 2026-10-18 旧稿，工具已按会话479 T9 实读订正 ca260（模板取自 `buffEffect.enchantment`）；其它 ca 如与之矛盾，以锚点实读为准并回填 `CA_READS_OVERRIDE`。
- **待核清单**：只自动抽取风险点（概率、动态数值 `valueOptions`、随机区间、多候选召唤、限时 buff、特殊目标池、未识别枚举等），**不是缺陷清单也不是判定**。
- **已证口径直标（v0.5.0）**：`ca30/31` 的 `furtherMultiplier` 是 AdjustCardEffect 的数值系数（不增次数）；`blind(975)` 行写明朝向并自动挂 A096/A097；`*ValueOptions=17` 标「已证无规则效果（A069）」。这些是实读/动态已证的结论，不再只给 ⚠ 待核。
- **mechanic 锚点自动挂接（v0.5.0）**：`kind=mechanic` 的锚点 code 为空，旧版从未被 `show` 自动列出；现按卡特征挂接（blind、opt17/opt90、ca30 fm、ca10 伤害链、ca260、ca320/325、ca238、ca15 等）。仍可用 `decomp A096` 按编号直查或 `decomp mechanic` 列全表。
- **附魔模板展开**：`truth buff.enchantment.m_PathID` 经索引解析到模板 uniqueId，展开模板的 trigger/ca/ta/criteria/damage/mana/summon/abilityBuffs。模板语义仍由原版模板执行器解释，外层 ca 是"挂载"还是"立即触发"以原版为准（例：buffType12 → AddEnchantment 挂；ca260 → 立即以目标为 thisCard/actingCard 跑模板 trigger0）。
- **反编译锚点**：只列本卡代码集合命中的已登记条目。没命中就是"未登记"，不是"没有语义"。

## 五、锚点表 `atlas/anchors.tsv`

UTF-8（无 BOM）、LF、Tab 分隔，列为：

`anchor_id  kind  code  enum_name  topic  source  file  line_start  line_end  check_token  conclusion  session  verified_at`

- `kind`：`ca`（AbilityEffect）/ `trigger`（AbilityTrigger）/ `ta`（TargetsAffected）/ `buffType`（BuffType）/ `condition`（UnitConditions，`decomp cond220`）/ `mechanic`（跨代码机制，code 留空）。其它枚举可扩展，`decomp` 按 kind+code 查。
- `source`：`ghidra` = `d:/2/tools/decomp_full/<类>__<方法>.c`（第一权威；有真实跳转表/调用）；`clean` = `d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/<类>.cs`（可读 C#，便于按枚举名定位；**部分方法体是空壳，以实际为准**）。
- `file`：相对 source 根的文件名。`line_start..line_end`：1 起始闭区间。`check_token`：必须出现在该范围原文里的子串（`verify` 用）。
- `conclusion`：人读结论（实读到了什么、边界、未决）。不要贴整段反编译；不要写推测当结论；未整段读的地方明说"尚未整段实读"。
- 新增：读原版后追加一行（新 `anchor_id` 递增），`python -I -X utf8 "$T" verify --verbose` 必须 `ok`。若结论推翻旧条目，改结论或删旧行并写 `session` 依据，勿留两条矛盾。

当前 v0.3.0 共 **97 条**（`verify` 97/97 ok）：会话480首批种子 19 条（ca10/13/12/20/260/410、buffType12、trigger145 TriggerCodex、TriggerOtherCardAbility→OnTriggerEffectInCard→TriggerAbilities 转发、AddEnchantment、GetTargets ta120 与 selectFromChooseResolution、GetAdjustedDamage 随机取值）；UM82 试点回填 A020–A039（Codex 入队/ResolveTriggerPlayerCodex 自身先发+同侧逐个/650 广播/ta10 筛选/maxTargets 随机裁剪/GetUnitsInPlayPooledList/cond220=EnoughPendingDamageToDie/opt90 返 min/ResolveMultiDamage 逐目标掷骰）；FollowUp410 只读分诊回填 A040–A069（ca320/325 AddFollowAfterResolution 入队 Action58、410 唯一来源与出队、abilityContext ctx30/50、ca260 外壳、blind 限时 trait 等）；GOF97 Mob97 试点回填 A070–A080（trigger300 Mob 近战同侧外部单位、acting/target 归属、固定值 opt0、DealMultiDamage/GetDeathType type0→Unknown、Stomp trait1240 等）；SAU52 SelfDestruct52 试点回填 A081–A095（ca15 分支、DealMultiDamageAndDestroySelf 入队/自我摧毁、模板 boardCriteria.countCriteria.maxTargets 预检吃随机、GetDeathType type0 等）。其余代码靠后续每批回填。

## 六、已知容易误读的点（工具已按此实现）

1. truth 省掉的键 = SO 默认 `0/false/空`；但模板全形里 `-1` 是"未导出/缺省"，不是真实枚举值。
2. 已知 SO 有超出枚举桩的值：`ChooseValueOptions` 的 `8`（37 处逻辑）与 `17`（8 处逻辑），K09 §六早有记录、语义未坐实。工具输出 `UNKNOWN<ChooseValueOptions:8 …>`，⛔ 不猜；字段字典按需查原版。
3. `TargetsAffected.any(0)` 的原版 Tooltip：'Any' disregards all other filters —— 其余筛选器即使非零也被忽略。
4. `dictionaries.cards_engine.json` 的 `activeAbilityLogic` 摘要不全，不能当主动能力载荷真值；一律读 truth 切片。
5. 复刻侧旧 RuleEngine 的正文解析路是近似，**不是**字段字典的真相源。
6. 旧文档 `卡牌制作_参数手册.md`（K04）与 `卡牌制作_三张表.md`（K09）立稿 2026-10-18：字段含义可继承；其中"我们引擎已接/未接"列已过期，不可引用为现状。
7. 本工具不改台账状态；`pending` 读的是 `ability_rows_v50.tsv` 当时内容。
8. **`UnitConditions.dealtKillDmg = 220` 枚举名与语义相反**：原版 `MeetsConditionCriteria` case220 = `EnoughPendingDamageToDie(candidate)`「将死」；`excludeCondition=1` 只取反一次 ⇒ 排除将死，不是排除已受伤、也不是「曾造成/本回合造成击杀」。工具在规则卡/模板展开里亮 ⚠ 并挂 A035–A037；精确分支见锚点。
9. 模板 `d4ef…「Sergeant Gadriel」` 的 `cardType=0`（Minion），与 T9 三张战术模板 `cardType=20` 不同：别照抄 T9 的 `tmpl.CardType != 20` 闸。
10. `ResolveTriggerPlayerCodex` 的 `local_140/local_240` 经 `BattleAction` 构造 (+0xd8 = casterCard) 对照实为同一个 casterCard，不是未知幻影形参（A021–A025）。旧 RuleCore 注释里「幻影」说法待订正，以锚点为准。

## 七、环境与可移植性

- 默认根：仓库 `d:/4`（由脚本位置推导）；枚举桩 `d:/2/Warpforge_code/Scripts/Assembly-CSharp`；Ghidra 伪 C `d:/2/tools/decomp_full`；可读 C# `d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp`。均只读；`d:/2` 为只读档案库。
- 可用环境变量覆盖：`WF_RULE_STUB_DIR`、`WF_RULE_DECOMP_DIR`、`WF_RULE_CLEAN_DIR`。
- 若 `atlas/template_path_ids.tsv` 缺失，工具会退化读 67MB `cards_raw.json`（慢但结果相同）。
- 规则卡生成是确定的（同一 truth/ledger 同输出，无时间戳）；会话证据输出建议放 `_tmp_view/s480_rulecard/`，不污染正本。

## 八、变更记录

- 2026-12-30 会话480 v0.1.0：建 `wf_rulecard.py`（show/row/decomp/find/pending/verify）；生成模板 path_id 索引 86 条；种子锚点 19 条；手册 v0.5 + skill；全量 1044 张有行卡渲染零异常；`verify` PASS（切片 0 失败、trigger 1621/ca 1814 名称零不一致、锚点 19/19）。
- 2026-12-30 会话480 v0.2.0（UM82 试点回填）：加 `export` 批量导出、`src` 原文片段；锚点合并 A020–A039 → **39 条**（verify 39/39 ok）；`condition` 类锚点可查；规则卡模板展开对 `cond220 + excludeCondition` 自动亮 ⚠ 并解释「将死」语义；UM82 经该工具+手册由子代理落地并由主对话 Unity 实跑绿（见报告 §八）。
- 2026-12-30 会话480 v0.3.0（放量前补工具）：`tools/gt_canon.py` + `show` 直接输出 canon（verify 7 组校准）；`find` 对 clean C# 文件标注 `throw null` 空壳/行内原始指针；`decomp <未登记符号>` 列 Ghidra 同名候选并提示 `src`；`pending --by shape` 粗形状聚类（未开工1429行 Top：trig0 ca10 ta30 37行、trig0 ca30 ta30 buff1 perm 31行、trig0 ca30 ta30 buff3 perm 25行…仅候选线索）；`owners` 查 `atlas/owner_caps.tsv`（32 tags）。verify仍PASS。
- 2026-12-30 会话480 v0.4.0（三试点反馈回填 + 瘦身）：`wf_rulecard.py` 1572行；规则卡新增 truth abilities 全览（空占位/多logic/原生trait提示）、头部版本+md5；模板 truth `boardCriteria` 语义展开+预检随机 ⚠⚠、ca15 自指 buff 不消费 ⚠、外层同形≠可复用owner四要素；实测 `show SAU52` 自动展开 countCriteria maxTargets=1 预检吃随机与 ca15 提示，`show GOF97` 显示 ab0 空占位/ab1 Rally两logic/ab2 Mob，`verify`仍 PASS（95/95锚点、canon7/7）。同会话台账已实现376/1814=20.73%（UM82+SAU52+GOF97Mob）、Player最终重建c4689859…；流程瘦身见手册 r5 §十一。
- 2026-12-30 会话481（GOF31 落账）：锚点 95→**97**（A096 `CardScript__OnTurnStart.c:123-126` 置 +0x56；A097 `CardScript__OnTurnEnd.c:130-134` +0x56 支摘 blind；token 已核、verify PASS）；工具版本仍 v0.4.0 未改。
- 2026-12-30 会话482 v0.5.0（GOF31 工具反馈回填，`wf_rulecard.py` 1693行 md5 `5cacb70a86ec7be752f2123c4ecc1ff1`）：① `ca30/31` 的 `furtherMultiplier` 改标为「AdjustCardEffect 的 multiplierFactor 数值系数，不增施放次数/轮数（A052/A053/A068）」，不再误报为 K04 休眠脏数据；② `blind(975)` 行自动挂 A064/A065/A066/**A096/A097** 并写明到期口径（持盲方回合开始只置 +0x56 仍盲，持盲方回合末首摘，早于施放方下回合开始）；③ `*ValueOptions=17` 直标「已证无规则效果（A069）」不再渲染成 UNKNOWN 待猜；④ 修 `relevant_anchors` 对空白 code 的 `int()` 抛错——mechanic 锚点改为按特征显式自动挂接（blind/opt17/opt90、ca30 fm、ca10 伤害 A073–A077/A088、ca260 A008/A010、ca320/325 A040–A044、ca325 A057、ca238 A063、ca15 A082–A087），GOF31 规则卡自动带出锚点由 13→29 条；⑤ `decomp A096` 可按锚点编号直查、`decomp mechanic` 列全部 57 条；⑥ `verify` 新增 §7 注解回归（10 项全 PASS，fails=0）。实测 `verify` PASS、`export --status 未开工` 794 卡/1424 行零异常。同会话两批施工新实读锚点已合并入 `atlas/anchors.tsv`：GSC45 ca100/ca50 族 A098–A105（8 条）、GOF97 Rally ca130/stun 族 A106–A115 中的 A106–A115 共 10 条（其中 A106=ca130、A107–A115=mechanic，含 clean 源 2 条）→ 锚点 **97→115**（随后会话483 再并入 ASH73 ca325/410 实读 **A116–A120** 五条 ⇒ atlas **120 条**，最新 `verify` ok=120 bad=0）。
- 2026-12-30 会话484 **v0.6.0**（优化试点快赢，`wf_rulecard.py` 1848行 md5 `a053f16df6f4237e03ce5d5649f75e69`）：新增 `runtime <cardId>` 子命令——直接预览 `cards_engine.json` 运行期投影：triggerAbilityIndices（含枚举名，提示普通卡行无 Ta/Fm/Mult）、abilityTargetCriteria 逐行非中性格、**unitConditions**（ab/lg/role/cond/ex，cond220 警示）、abilityDamage/abilityHeal/abilityMana/abilityActingCriteria/abilityLevelCriteria/abilitySummon/abilityBuffs。明确提示：普通卡运行期条件读 `card.Conditions`/`TryGetCondition(ab,lg,role)`，`AbilityTargetConditionAt` 只读模板字典；这正是会话483 ASH73 首跑 44/23 的根因。`verify` 新增 §8：ASH73 投影 5 项冒烟 + 全 1142 张卡渲染 0 异常，整体 PASS。新锚点同样已纳入按特征自动挂接：`ca100`→A100/A101/A102/A104/A105、`ca50`→A103/A105、`ca130`→A107–A113、`ta110`→A114/A115；实测 `show GSC45` 自动带出全部 8 条新锚点、`show GOF97` 带出含 A106–A115 共 21 条锚点。
