# 校准剧本清单（会话517 · M5-04 第一段 · 待主对话实跑）

> 工具与剧本都只在 `_tmp_view/s517_agents/V-ORACLE/`；**尚未启动过原版**。下面每条命令由主对话在 `d:/4/_tmp_view/s517_agents/V-ORACLE/` 下运行（`python -I -X utf8`）。
> 每个场景 JSON 自带：目的、卡片与 `cards_truth.json` 行锚点、步骤、`expected_readings`、判别表/读法、混杂项。**先 `--dry-run` 看步骤**再实跑。
> 输出：`--out` 目录下 `summary.json`（status/stable/warnings）、`raw_events.jsonl`（全部桥调用原文）、`orig_cmd/out.jsonl`（EnvOracle 原生）、`snapshots/B.raw.json`+`B.canonical.json`、`S_end.*`、`canonical_baseline.json`、`canonical_final.json`。

## 一、清单（9 个 JSON 场景）

| 文件 | 组 | 真实卡（truth id） | 一次试次做什么 / 读什么 | 默认试次 |
| --- | --- | --- | --- | ---: |
| `smoke_um82_leftover_no_codex.json` | 冒烟（s481 已知） | UM82 Sergeant Gadriel | 加到 8/8 法力打出 UM82（付7余1）⇒ 不触发 Codex：余1、UM82 以 7 血入场、敌督军仍 30（s481_B_leftover） | 1 |
| `r1_greatest_warboss.json` | **R1** 整卡预解 vs 逐行取目标 | `3ebb1590…` Greatest Warboss → GOF1 Grot；对照 UM6×2 | 先部署 GOF1、后续 410 给“你的部队”+1 近战：读原有 UM6（应2→3）与新 Grot（2=逐行惰性；1=整卡预解） | 1 |
| `r2_ec40_1_survive_hp3.json` | **R2** 兄弟 ability（阳性对照） | EC40 Embrace the Pain 选 UM6 | 预伤到 hp3 → 受2伤存活 → 410 Heal5 是否可观察（hp 回 3 或 6） | 1 |
| `r2_ec40_2_lethal_hp2.json` | **R2** 兄弟 ability | 同上 | 预伤到 hp2 → 受2伤恰好0 → 410 Heal5 前是否已清死（目标消失=已清；被治愈存活=未清） | 1 |
| `r2_ec40_3_overkill_hp1.json` | **R2** 兄弟 ability | 同上 | 预伤到 hp1 → 受2伤过量−1 → 同上，排除过量路径差异 | 1 |
| `r2_sau56_methodical_destruction.json` | **R2** 同一 ability 行间 | SAU56 Methodical Destruction 选三只白板 UM6 的中间只 | 行0 ca110 摧毁选定目标 → 行1 ca10 ta110 相邻 2–3 伤害：读两侧邻居是否掉血（2→hp1；3→消失） | 1（可 `--repeat 3` 采2/3） |
| `r2_control_master_of_the_fleet.json` | **R2 对照**（相邻夹具阳性） | `9238c277…` Master of the Fleet；敌方 UM6,ASH32,UM6 | 无死亡：选定中间 ASH32 −1（8→7），两侧 UM6 若相邻各 −1（3→2）。对照失败则 SAU56「邻居无伤」不可判 R2 | 1 |
| `r5_am53_artillery_strike.json` | **R5** maxTargets 随机裁剪 + 3–5 区间 | AM53 Artillery Strike；敌方 BL26,TAU30,AM33（hp8白板） | 每试次新进程；读受伤对象对（是否总是2个不同对象）与各自伤害（同值打全部 vs 独立掷骰）；按池分组支持集/频数 | 24 |
| `r5_am44_shock_troops.json` | **R5** ca12 随机多段 | AM44 Shock Troops；己方 UM6×3；敌方 BL26,TAU30 | 己方在场=督军+3 → 段数 4（或3）每段随机1敌1点；读总伤害是否恒定=段数、是否同目标多次叠伤（≥2） | 24 |

## 二、主对话执行命令（在 `d:/4/_tmp_view/s517_agents/V-ORACLE/` 下）

```bash
# 0) 零副作用自检（全部 9 个；已跑过，见 logs/dryrun_all.txt）
python -I -X utf8 tools/wf_oracle_run.py --scenario scenarios/r1_greatest_warboss.json --out runs/r1 --dry-run

# 1) 冒烟 + R1（各 1 进程 ≈1.5–2 分钟）
python -I -X utf8 tools/wf_oracle_run.py --scenario scenarios/smoke_um82_leftover_no_codex.json --out runs/smoke_um82_leftover_no_codex
python -I -X utf8 tools/wf_oracle_run.py --scenario scenarios/r1_greatest_warboss.json --out runs/r1_greatest_warboss
# 读 B→S_end（先读原版自己的差分）：
python -I -X utf8 tools/wf_battle_diff.py --a runs/r1_greatest_warboss/snapshots/B.canonical.json --b runs/r1_greatest_warboss/snapshots/S_end.canonical.json --show-same --show-gap

# 2) R2 三份 EC40（顺序：先对照 hp3 确认治疗可观察，再读致命两份）
for s in r2_ec40_1_survive_hp3 r2_ec40_2_lethal_hp2 r2_ec40_3_overkill_hp1; do
  python -I -X utf8 tools/wf_oracle_run.py --scenario scenarios/$s.json --out runs/$s
done
# 2b) R2 行间：先跑对照（阳性），再跑 SAU56
python -I -X utf8 tools/wf_oracle_run.py --scenario scenarios/r2_control_master_of_the_fleet.json --out runs/r2_control_master_of_the_fleet
python -I -X utf8 tools/wf_oracle_run.py --scenario scenarios/r2_sau56_methodical_destruction.json --out runs/r2_sau56_methodical_destruction
#    读法：直接看各 runs/<s>/snapshots/S_end.canonical.json 的 board.foe / board.own（或 diff B→S_end）

# 3) R5 随机（各自默认 repeat=24；可先 --repeat 2 冒烟，再全量；可中断后 --resume 续跑）
python -I -X utf8 tools/wf_oracle_run.py --scenario scenarios/r5_am53_artillery_strike.json --out runs/r5_am53_artillery_strike
python -I -X utf8 tools/wf_battle_diff.py --mode random --runs-a runs/r5_am53_artillery_strike
python -I -X utf8 tools/wf_oracle_run.py --scenario scenarios/r5_am44_shock_troops.json --out runs/r5_am44_shock_troops
python -I -X utf8 tools/wf_battle_diff.py --mode random --runs-a runs/r5_am44_shock_troops
#    之后有复刻同剧本样本时：--mode random --runs-a <原版base> --runs-b <复刻base>（只报支持集是否一致+频数表；退出码1=支持集不一致）
```

- 单个试次 JSON 场景：`--out` 就是该 run 目录；`repeat>1`（含 R5 默认 24）时 `<out>/<tag>_rNN/` 是各次 run，`<out>/_repeat_summary.json` 汇总。
- 每次试次是新原版进程（启动前 taskkill 残留 `Warpforge.exe/WarpforgeOffline.exe/UnityCrashHandler64.exe`；结束也清理）。**主对话别同时另行开着原版跑别的**；若已有别的原版进程要保留，加 `--keep-existing`（会拒绝并退出）。
- 原版对拍尚无双端同剧本复刻样本：`canonical_snapshot.py replica --trace <battle_trace.jsonl>` 已可把复刻 trace 归一，`wf_battle_diff.py --a <原版canonical> --b <trace>` 可直接比；GAP 即合同 §二.5 的不可得字段，不算通过也不算产品错。
- `--json` 输出机器可读 diff；`--out file` 另存文本。

## 三、读结论时的固定纪律

1. **先验收工具读数本身**：`summary.status=completed`、B/S_end `stable=true`、`play_card_changed.changed=true`；否则先查 `raw_events.jsonl`/`run.log`，不拿废试次下语义结论。
2. **B 每次不同是常态**：原版练习局起手/起点随机（turn1 35/30 或 turn2 33/29 带敌方单位）；所有结论用 B→S_end 差分，不拿别的试次的绝对值硬套。
3. **随机只比支持集/频数**：不控种子；单次落点不同不判错；N=24 只探支持集/发现重复，不称分布相等。
4. **GAP 不是通过**：复刻 trace 无有效费用/合法动作/槽位等投影；原版无槽位/敌方手牌/有效时限等。`CONFOUNDED`（词条层数编码未校准；或 `--confound-attack` 下的攻击差）不是已证产品错。
5. 这些剧本是**校准工具读数**；M5-04 只有主对话实跑出 R1/R2/R5 结论并回写规格后才可标 ✅。
