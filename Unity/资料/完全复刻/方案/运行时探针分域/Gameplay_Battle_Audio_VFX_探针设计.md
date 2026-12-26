# 玩法域（E）运行时探针设计 · 战斗 / 音频 / 特效 / 性能

> 会话 447 · 2026-12-26 · D4 复刻工程（`d:/4`）· 只设计与制作探针/工具，**不跑验证**。
> 依据：`方案/原版全域运行时探针覆盖总表_1226.md`、`取证/会话446/运行时探针调查/E_gameplay_battle_audiovfx.md`（8 组 83 项）、现有产品源码只读核对。
> 本轮**只新增** D4 探针源文件、本设计文档与 `Unity/工具/wf_runtime/scenarios/battle/` 原始模板；**未改**产品源码、RuleEngine、既有通用探针/Python 工具、`E:/warpforge` 任何 oracle 探针/ModMain/DLL、账本；**未运行** Unity/Player/原版游戏/假服务端/git；**没有产出任何真实 trace 或 golden**。
> 口径沿用用户定调：先备齐工具，等对应功能域全部复刻完，再用**新进程、新目录采到的新运行数据**逐项对拍；本件所有字段均为「探针已读到才写」的设计，未实跑不声称通过。

## 一、交付件与自证状态

| 文件（相对 `d:/4`） | 行数 | 角色 | 状态 |
| --- | ---: | --- | --- |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/GameplayProbeSupport.cs` | 373 | 玩法域三探针共用：env/JSON 转义与序列化/流式文本助手/限长落盘/去重报错 | 已写；仅被本域三个探针引用，不引用产品状态 |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/BattleRuntimeProbe.cs` | 1388 | 战斗运行时只读 trace（`wf-battle-trace/1`） | 已写；只读、env 默认休眠 |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/AudioRuntimeProbe.cs` | 700 | 音频运行时只读观察（`wf-audio-trace/1`） | 已写；只读、专用 env 门控；无侵入 hook ⇒ 只做观察得到的部分 |
| `Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/PerfRuntimeProbe.cs` | 398 | 帧时间/GC/内存 ring buffer 遥测（`wf-perf-trace/1`） | 已写；只读、专用 env 门控 |
| `Unity/资料/完全复刻/方案/运行时探针分域/Gameplay_Battle_Audio_VFX_探针设计.md` | 本件 | 字段、映射、runner/AnimTrace/回放/VFX 后续设计、边界 | 设计稿 |
| `Unity/工具/wf_runtime/scenarios/battle/battle_control.example.jsonl` | 6 行 | `battle_control.jsonl` 原始示例控制行 | 模板；当前 runner 不消费 |
| `Unity/工具/wf_runtime/scenarios/battle/probe_env.example.json` | — | 原版/复刻未来 `wf_battle_run.py` 的 env/argv/产物模板（`calibrated:false`） | 模板；未实跑 |

**编译自证（只 typecheck，不是运行）**

- 官方入口 `TMPDIR=/tmp/wfcheck_probe_gameplay bash d:/4/Unity/工具/typecheck.sh`：最终整包（含同目录其他域子代理新增的全部探针文件）**运行时程序集错误数 0 · 编辑器程序集错误数 0**；随后用同一份最终 rsp 直调 csc 复核：运行时 rc=0 / error CS 0、编辑器 rc=0 / error CS 0，日志中本域 4 个 `.cs` 的 error/warning 行数 **0**（`/tmp/wfcheck_probe_gameplay/wfcheck/WFCheck.dll` 8,666,624 B md5 `dd3e3b5925c40bb64df81550624ca97f`；`WFCheckEditor.dll` 15,278,080 B md5 `6a15f2d4b8919a9db6dee7638354c991`）。
- 过程中（他域 `Collection*.cs` 尚在写）一度有 6 条不属于本域的 error 使运行时 DLL 未生成；为隔离干扰，本域另用同一份 rsp 的**临时副本**（仅 `grep -v "RuntimeProbes/Collection"`，未改仓库任何文件）直调同一 Roslyn csc，得到运行时 **rc=0 / error CS 0**、编辑器 **rc=0 / error CS 0**；随后他域收尾，官方入口复跑为上述 0/0。两次都只是编译检查，不是运行通过。
- 未生成 `.meta`（Unity 打开工程时自动导入）；未运行 Editor Play、PlayerBuild、原版客户端；未写任何测试 trace 冒充实采。

## 二、启用、休眠与总体机制

| 探针 | 门控环境变量 | 输出文件 | 默认（未设 env 时） |
| --- | --- | --- | --- |
| `BattleRuntimeProbe` | 专用 `WF_BATTLE_TRACE_DIR` 优先；未设则回落 `WF_RUNTIME_DIR` | `<dir>/battle_trace.jsonl`；可选控制 `<dir>/battle_control.jsonl` | `Install()` 立即 false：不建对象/目录/文件/缓冲 |
| `AudioRuntimeProbe` | 仅专用 `WF_AUDIO_TRACE_DIR` | `<dir>/audio_trace.jsonl` | 同上；不跟随 `WF_RUNTIME_DIR`，避免外壳采样被 AudioSource 全扫干扰 |
| `PerfRuntimeProbe` | 仅专用 `WF_PERF_TRACE_DIR` | `<dir>/perf_trace.jsonl` | 同上；不分配 ring 数组 |

- **不碰产品一行**：三个探针都靠 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` 自动安装；启用时创建 `DontDestroyOnLoad` 的隐藏 pump（`~BattleRuntimePump` / `~AudioRuntimePump` / `~PerfRuntimePump`），在 `LateUpdate` 读一帧的最终状态；`OnApplicationQuit` / `OnDestroy` 幂等收尾。
- **不用 Harmony/补丁**：D4 没有 Harmony 依赖，也没有在探针里引入 IL 改写。需要方法级事件的地方（战斗动作边界、音频逐次调用）只能做只读 polling 或在以后由产品在单点加一个「默认 no-op 的只读事件 sink」（见 §六），届时才升级。
- **只读含义**：不改游戏字段、不写返回值、不拦逻辑、不调按钮/结算/抽牌/开始战斗；异常只记 `kind:"error"`（同一 code 去重）并继续，不影响游戏。
- **时钟**：`t_ms = Time.realtimeSinceStartup * 1000`（观察时刻，毫秒）；`app_time_s = Time.time`；`scaled_dt_ms = Time.deltaTime*1000`；`unscaled_dt_ms = Time.unscaledDeltaTime*1000`；`time_scale = Time.timeScale`；`utc_ms = Unix epoch ms`。数值 invariant、UTF-8 无 BOM、LF。
- **落盘自我保护**：`GameplayTraceFile` 带近似字节上限（默认 Battle 64 MB / Audio 64 MB / Perf 64 MB，env 可调，0=不限）；超限写一条 `{"kind":"error","code":"max_bytes_reached"}` 后停写；打开/写失败只在 Unity 日志警告一次并关闭探针，不抛给游戏。

## 三、`BattleRuntimeProbe`（D4 复刻侧）

### 3.1 观察路径与只读边界

1. pump `LateUpdate` → `FindFirstObjectByType<BattleDriver>()`（无驱动缓存时每 `WF_BATTLE_TRACE_POLL_MS`，默认 250 ms 轮询一次）→ 取 `BattleDriver.Ctx`（`BattleContext`）。
2. `_ctx` 引用变化 ⇒ 新 `battle_id`，写 `battle_begin`；清除旧状态的增量水位；`driver` 销毁/`Ctx==null`/退出 ⇒ `battle_detached(reason)`。
3. 每帧读 `ctx.Events`（`List<string>`）与 `ctx.ActionLog`（`List<BattleEvent>`）增量 → `log` / `evt` 行；再构建 `state` 载荷，与上次载荷逐字符比对，变化或心跳（默认 1000 ms）才写 `state`（`StringBuilder` 复用，逐帧零 JObj/零字典分配，只有真正落盘时 ToString）。
4. **不读** `ctx.Signals`：它由表现层 `DrainSignals()` 搬走，读它既抢队列又会和表现层消耗竞态。`ActionLog` 是 `Emit()` 留档副本（不被搬走，>400 从头部裁剪；紧跟同一 `Play` 的 `Deploy` 不入档）。
5. **不调用** `RuleCore.*` 查询/计算接口、`BattleDriver.Show*/Settle*/Play*/EndTurn/Mulligan` 等动作方法、不调 `GetRandomInt`、不调 `ctx.Log/Emit`、不调 `DrainSignals`、不调 TMP/Label 刷新、不调 `BattleSfx.Tick` 等。只读公开字段与纯投影 getter：
   - `UnitState.Attack / RangedAttack / MaxHealth` 经核实为 `Project*` 只遍历 `_statMods` 的纯函数；`Keywords` 返回 `_keywords` 只读字典；`IsAlive` = `Health>0`；`IsDefeated` = `Warlord==null || Warlord.Health<=0`。
   - `BattleDriver` 的 `Ctx / MyIndex / Recording / Choose / Mulligan / End / Settings / Wait / CardDisplay / Replay / ErrorBanner / ClockLeft / Clock / ...` 均为读字段或 `activeSelf`/列表计数的只读属性；仍用 try/catch 把 UI 段落隔离成独立 section（失败该段写 `null` 并记 error）。
   - seed：优先 `driver.Recording.start.seed`（公开对象）；录像关闭/为空时反射只读私有实例字段 `BattleDriver._seed`（`GetField("_seed", NonPublic|Instance)`）；两者都不得 ⇒ `null`，`seed_source` 说明来源。
6. 另提供 `BattleRuntimeProbe.Marker(name, detail)` / `Flush()` 公共 API 供未来 runner/宿主调用；当前产品零调用、零改动。

### 3.2 `battle_trace.jsonl` 记录类型

| kind | 何时 | 关键字段（除统一 seq/t_ms/frame 等） |
| --- | --- | --- |
| `meta` | `Install` 成功首行 | `schema:"wf-battle-trace/1"`, `side:"replica"`, `probe:"BattleRuntimeProbe"`, `probeVersion:1`, `domain:"E.gameplay.battle"`, `unity`, `platform`, `isEditor`, `screen`, `target_fps`, `vsync`, `env_gate`, `heartbeat_ms`, `driver_poll_ms`, `winner_encoding`, `state_payload`/`evt_fields`/`keywords_order` 说明 |
| `battle_begin` | 首次观察到某个 `BattleContext`（或换局） | `battle_id`, `seed`, `seed_source`, `play_mode`（`ctx.PlayMode.ToString()`）, `match_type`, `rule_vars`, `driver{my_seat, play_mode, replay_session, force_seed, has_recording}`, `players[{seat,name}]`, `recording{...}`, `events_count_at_first_sight`, `action_log_count_at_first_sight`, `signals_count_not_read:true` |
| `log` | `ctx.Events` 新增（或重同步）每条 | `n`（当前列表下标）, `text`, `turn`, `active`；重同步/首见标 `backlog:true` / `resync:true` |
| `evt` | `ctx.ActionLog` 新增（或重同步）每条 | `n`, `event{...}`（见 §3.4）, `obs_turn`, `obs_active`；`backlog`/`resync` 同上 |
| `resync` | 日志列表发生头部裁剪/清空/锚点对不上 | `stream:"events" 或 "evt"`, `prev_count`, `new_count`, `overlap`（对上的尾锚条数）, `lost_unknown`（overlap==0）, `anchor_pos`, `new_items` |
| `state` | `initial` / 载荷变化（`change`）/ 到心跳（`heartbeat`）/ 控制强制（`forced`） | 统一信封 + §3.3 载荷；`reason`, 可选 `name` |
| `marker` | 控制文件 `marker` 或外部 API | `name`, `detail` |
| `control_ack` | 控制 `ping/stop/start/flush` | `cmd`, `stopped`, `capped` |
| `battle_end` | 首次 `ctx.IsOver` 或 `driver.Settled` | `end_trigger`, `winner`, `outcome`, `forfeited_by`, `turn`, `active`, `is_over`, `settled`, `settle_count`, `leave_requested`, `leave_count`, `replay_session`, `events_count/events_emitted`, `action_log_count/evt_emitted`, `players[]` 终局摘要, `recording{...}` |
| `battle_detached` | 驱动销毁 / `Ctx` 变 null / 换局 / 退出 | `battle_id`, `reason`, 未消费完的 `events_count/action_log_count` 与已发条数 |
| `trace_end` | 进程退出收尾 | `battles_seen`, `capped`, `bytes_written` |
| `error` | 读/序列化/控制行异常（按 code 去重） | `code`, `msg` |

`state` 统一信封：`kind`, `schema`, `battle_id`, `seq`, `reason`, 可选 `name`, `t_ms`, `app_time_s`, `frame`, `utc_ms`, `scaled_dt_ms`, `unscaled_dt_ms`, `time_scale`，随后是载荷字段（与信封同层平铺）。

### 3.3 `state` 载荷字段字典（全部来自真实对象，读不到写 `null` 不猜）

**顶层**

| 字段 | 来源 | 说明 |
| --- | --- | --- |
| `turn`, `active`, `first_seat` | `ctx.Turn/Active/FirstSeat` | 全局回合序号从 1 起；`active` 0/1 |
| `is_over`, `winner`, `outcome` | `ctx.IsOver`(=Winner!=0), `ctx.Winner`, 派生 | Winner 原始编码：0 无/进行中 · 1 座位 0 胜 · 2 座位 1 胜 · 3 平局（`RuleCore` DeadHero/CheckWinner 核实；`outcome`=ongoing/seat0_win/seat1_win/draw） |
| `forfeited_by` | `ctx.ForfeitedBy` | -1 无 |
| `mulligan_open` | `ctx.MulliganOpen` | 引擎换牌阶段 |
| `is_overtime`, `cards_played_in_turn`, `effect_chain` | ctx 同名字段 | 加时/本回合已出牌数/效果链深度 |

**`players[2]`**（座位 0/1；null 保护）

| 字段 | 来源 |
| --- | --- |
| `seat`, `name`, `is_defeated` | 下标、`p.Name`、`p.IsDefeated` |
| `energy`, `max_energy` | `p.Energy`（当前可用，= 原版 GetUnusedMana）/`p.MaxEnergy`（永久法力槽，= GetTotalMana） |
| `faith`, `spirit_stones`, `quest_points`, `quest_milestone` | `p.Faith/SpiritStones/QuestPoints/QuestMilestone`（特殊资源全量） |
| `secrets_played`, `turn_count`, `mana_carry`, `fatigue`, `psychic_mana`, `plasma_mana` | 同名公开字段 |
| `deck_count`, `hand_count`, `cemetery_count` | `p.Deck.Count` / `p.Hand.Count` / `p.Discard.Count`；D4 的「弃牌/墓地」就是 `PlayerState.Discard`（`IsInCemetery` 判它）；`_banishedFromCemetery` 私有无拆 ⇒ `cemetery_count` 含被放逐出墓地的条目，未单列放逐数 |
| `warlord` | `p.Warlord` 的单位对象（与 `board[WarlordSlot]` 同一引用；null 保护） |
| `hand[]` | 按 `p.Hand` 顺序：`{instance: CardInstance.Id, card: CardDef.Id, name: CardDef.Name, card_cost: CardDef.Cost, cost_delta: CardInstance.CostDelta}`；**不计算最终费用**（费用可能还有引擎折扣逻辑），只给原始两列；不在手牌区外的牌不列 |
| `board[]` | 遍历 `p.Board[0..Length-1]` 非 null：`{slot, ...单位字段}`（含督军；空槽不占位） |
| `cemetery_ids[]` | `p.Discard` 每项 `Card.Id` 顺序数组 |

**单位字段**（`warlord` 与 `board[]` 共用；`UnitState` 只读）

`instance`（`InstanceId`）、`card`（`Card.Id`）、`name`（`Name`）、`warlord`（`IsWarlord`）、`health`、`max_health`（纯投影 `MaxHealth`）、`attack`（纯投影）、`ranged_attack`（纯投影）、`armor`、`exhausted`、`summon_sickness`、`cannot_attack`、`attacks_this_turn`、`last_attack_type`、`current_attack_type`、`remnant`（`IsRemnant`）、`leaving_remnant`、`face_down`、`alive`、`play_order`、`deployed_turn`、`used_active`、`duty_used`、`prayed`、`keywords`（JSON 对象 `{关键词名: 值}`，来自 `UnitState.Keywords`；**键序 = Dictionary 枚举序不保证稳定，对拍按 key**）。

**`pending`**（引擎侧待选/资源/环境）— 来源 `ctx`：
`choose_sites`, `choose_answered`, `choose_picks[]`（`Queue<int>` 当前内容 → `ChoosePicks`）, `choose_card_ids[]`（`ChooseCardIds`）, `choice_options[]`（`ChoiceOptions` 的 `CardDef.Id`）, `choice_source`（`ChoiceOptionsSource.Id`）, `offensive_chosen`, `offensive_slot`, `offensive_seat`, `offensive_env`, `defensive_slot`, `has_tutorial`（`ctx.Tutorial != null`）, `has_campaign_stage`（`ctx.CampaignStage != null`）。

**`windows`**（`BattleDriver` 只读面板状态；面板对象为 null 的字段写 `null`）

`choose_open`（`Choose.Visible`）, `choose_mode`（`Choose.Mode`）, `choose_cards`（`Choose.CardCount`）, `choose_ask_index`（`ChooseAskIndex`）, `choose_option_count`（`ChooseOptionCount`）, `awaiting_play_target`（`AwaitingPlayTarget`，战术卡等选目标）, `mulligan_panel`（`Mulligan.Visible`）, `in_mulligan`（`InMulligan`）, `mulligan_seconds_left`（`MulliganSecondsLeft`）, `ctx_mulligan_open`, `settings_open`（`Settings.Visible`）, `wait_banner`（`Wait.Visible`）, `card_display_open`（`CardDisplay.Visible`）, `end_visible`, `end_content`, `end_title`, `end_exit_ready`, `end_outcome`（`End.Outcome`：None/Victory/Defeat/Draw）, `end_shown_skulls`（`End.ShownSkulls`）, `end_sub_text`（`End.SubText`）, `replay_bar`（`Replay.HolderVisible`）, `error_visible_count`（`ErrorBanner.VisibleCount`）, `error_last_shown`（`ErrorBanner.LastShownText`）。

**`clock`**（回合计时/回合条，`BattleDriver` 公开只读）
`left`（`ClockLeft`）, `counting_down`（`ClockCountingDown`）, `no_actions_latched`（`NoActionsLatched`）, `hurry_said`（`HurrySaidThisTurn`）, `timeline_pending`（`TimelinePending`）, `driver_clock`（`Clock`）, `turn_heads_up_holds`（`TurnHeadsUpHolds`）, `cards_played_this_turn`（`CardsPlayedThisTurn`）。

**`flags`**（结算/离开/回放/禁操作，`BattleDriver` 公开只读）
`my_seat`（`MyIndex`）, `settled`, `settle_count`, `leave_requested`, `leave_count`, `replay_session`（`ReplaySession`）, `replay_paused`, `replay_playback_finished`（`ReplayPlaybackFinished`）, `player_input_frozen`（`PlayerInputFrozen`）, `net_clock_paused`（`NetClockPaused`）, `ai_drives_opponent`（`AiShouldDriveOpponent`）, `replay_cursor_divergence`（`ReplayCursorDivergenceForTest`）, `replay_same`（`ReplaySameForTest`）, `replay_finished_for_test`, `replay_cursor`（`ReplayCursorForTest`）, `replay_load_error_count`, `replay_last_load_error`, `replay_divergence_test`（`ReplayDivergenceForTest`）。

**`tutorial`**（教程提示/后日谈脚本，`BattleDriver` 公开只读）
`waiting_tip`, `tip_elapsed`, `tip_limit`, `tip_prevent_skip`, `tip_with_continue`, `script_wait_armed`, `script_wait_left`, `skip_clicked`, `skips_normal_end`, `post_available`, `post_started`, `post_count`, `post_step`, `post_executed`, `post_done`。

**`hud`**（只读 `Label.Text` 原始字符串；观感仍以截图为准）
`end_turn_text`, `my_energy_text`, `foe_energy_text`, `my_hand_text`, `my_pile_text`, `foe_pile_text`, `skull_score_text`。

**`recording_live`**（`driver.Recording` 即 `ReplayRecord` 的只读摘要；null=录像关/无对象）
`saved_at`, `version`, `my_seat`, `result`, `final_hash`, `start_full_hash`, `trace_full_len`, `actions_len`, `trace_len`, `my_hero`, `foe_hero`, `tutorial_stage`, `bot_seat_plus2`, `mulligan_plus1`。**不含**整份 `hostDeckJson/clientDeckJson` 或 `traceFull[]` 内容（只给长度；避免把完整牌组 JSON 每帧写爆；`battle_begin.recording` 含 `host_card_ids/client_card_ids` 与 `start{seed,mode,arena,host_first,host_faction,client_faction,my_name,foe_name,host_deck_json_len,client_deck_json_len}`）。

### 3.4 `evt.event` 字段（`BattleEvent` 只读快照；NULL 原样写 null）

`kind`（`EvtKind`：Play/Deploy/Attack/Hit/Death/Ability/Trigger/Return/GainFaith/GainSpirit/GainQuest/CollectWaystone/Draw/… 以运行枚举 ToString 为准）, `player`, `slot`, `card`, `instance`, `target_player`, `target_slot`, `target_card`, `target_instance`, `amount`, `turn`, `ranged`, `keyword`, `effect`, `ability_index`, `ambush`, `deploy_from`, `vulnerable_second_hit`, `popup_amount`, `damage_kind`, `counter_exempt`, `fully_blocked`, `heal_syphon`, `priority`, `create_at_pos`, `move_to_pos`, `quest_after`, `card_names`（若填）, `ability_targets[{player,slot,card,instance}]`（若填）, `ability_row_targets[[...]]`（若填）, `ability_row_targets_object`。读取异常时该条 `event` 退化为 `{"error":"..."}`，不影响后续。

### 3.5 增量与裁剪重同步（头部会丢，不能只用 `Count` 游标）

- `ctx.Events`：`Log(message)` 追加；`Count > EventCapacity(2000)` 时 `RemoveRange(0, n)` 从头部删；列表可能长期停在 2000。
- `ctx.ActionLog`：`Emit→AppendLog` 追加；`Count > LogCapacity(400)` 从头部删；`Deploy` 紧跟同 `Play`（同玩家同卡）不入档；引用对象在留档后不再改字段（实测来源：`Emit` 只设 `e.Turn` 后加入）。
- 本探针每帧：正常追加要求「上次水位之前的最后至多 4 条（`events` 比字符串值 / `ActionLog` 比对象引用）仍与当时记的尾锚一致」；`n == cursor` 且锚一致 ⇒ 没新增。
- 锚不一致（头部裁剪/清空/被改写）⇒ 在「最近 16 条已发条目的尾锚」与当前列表找**最长后缀重叠**（events 按文本相等、evt 按 `ReferenceEquals`）；从重叠段之后继续发增量并标 `resync:true`，先写一条 `resync` 记录。完全对不上（overlap=0）⇒ `lost_unknown:true`，把当前列表全部当重同步样本发出（不冒称没丢）。
- 首见战斗时列表已有内容 ⇒ `backlog:true` 全量发出再进入增量。
- **时间精度声明**：同帧多条 `log/evt` 共享该帧 `LateUpdate` 的观察 `t_ms/frame`，顺序 = 列表顺序；不是原版方法调用时刻。`state` 是帧末快照；帧内出现又消失的中间态若没有进 `ActionLog/Events` 就看不到（需要正式 hook 才能补，不在本轮）。

### 3.6 控制文件 `battle_control.jsonl`（可选，简化版）

pump 每 50 ms 检查 `<dir>/battle_control.jsonl` 增量字节（只读，`FileShare.ReadWrite|Delete`；文件被截短则从头读；每行扁平 JSON，UTF-8，`\n` 结尾）。每行认 `cmd`，可选 `name/detail`：

| cmd | 行为 |
| --- | --- |
| `ping` | 写 `control_ack(cmd=ping,pong=ok)` 并 flush |
| `marker` | 写 `marker{name,detail}` 并 flush |
| `snapshot` | 设强制采样；下一帧（有 ctx 时）写一条 `state reason:"forced" name:<name>` |
| `stop` | 停止 log/evt/state 采样并写 `control_ack`；仍每 50 ms 轮询控制文件以便 `start` |
| `start` | 恢复采样并强制补一条 `state reason:"forced" name:"resume"` |
| `flush` | 立即刷盘并 ack |
| 其它 / 坏行 | 写 `error(code=unknown_cmd 或 bad_control_line)`，不抛 |

原始示例见 `Unity/工具/wf_runtime/scenarios/battle/battle_control.example.jsonl`（6 行：ping / marker / snapshot / stop / start / flush）。外壳的 `wf_runtime_run.py` 写的是 `<run>/control.jsonl`（Shell 协议），与本文件**不同名不同格式**；E 域未来 runner 需写 `battle_control.jsonl` 或直接 `BattleRuntimeProbe.Marker`。

## 四、字段映射设计（D4 ↔ 原版离线探针；只设计，不写 diff、不声称已对齐）

> 原版离线侧探针都跑在带离线 mod 的客户端（L3）：`SettlementFixProbe`、`AudioVolumeFixProbe`、`TipSkipProbe`、`IntroSkipGuardProbe` 等默认安装且部分**改行为**；`phase0/` 每次启动被覆盖。任何未来 golden 必须另存独立 run 目录并记录这些环境标签。D4 侧为 L2。

### 4.1 ↔ `BattleProbe`（`battle.tsv` 列：`ts probe method args result ms`）

| 原版行（`probe.method` / `args` 关键列） | D4 探针来源 | D4 字段 | 对齐程度 / 注意 |
| --- | --- | --- | --- |
| `ts` | `state/log/evt/battle_end` | `t_ms`（另 `frame/app_time_s`） | 原版是 hook 发生时刻；D4 是帧末观察时刻，只能做「同帧/相对顺序」对齐，不能做亚帧耗时比较 |
| `battle:ResolveAction type=playCardFromHand player=… actor=… target=… vUnits=… vTens=… dmgInfo=…` | `ctx.ActionLog` 的 `Play`（+随后 `Deploy` 或被合并）/ `Ability` / `Trigger` 等 | `evt.event{kind,player,slot,card,instance,target_*,amount,popup_amount,...}` | **语义映射非逐行**：D4 无 `actionType` 枚举字符串；`Play` 即出牌，`player` 相对 `flags.my_seat` 可判本机/AI；`vUnits/vTens` 无直接同名字段（可能体现为 `amount`/`ability_targets` 条数/效果文本 `effect`）；`dmgInfo.*` 在后续 `Hit` 的 `amount/popup_amount/fully_blocked/vulnerable_second_hit` |
| `battle:ResolveAction type=drawCard`、`createHandCard`、`createDeckCard` | `evt.kind = Draw` / `Play` / `Create...` 枚举实值；`log.text` 兜底 | `event.player/card/instance/effect`；`players[i].hand/deck_count` 差分 | 抽取/生成卡以运行枚举为准，不保证与「每一条原版 action」一一对应 |
| `battle:ResolveAction type=attack` + `ResolveAttackDamage` + `ReceiveDamage` | `evt.kind = Attack` 然后 `Hit`（易伤可两条：`vulnerable_second_hit=false/true`），还可能有 `Retaliation` | Attack:`player/slot/instance/target_*/ranged`；Hit:`target_*`、`amount`、`popup_amount`、`damage_kind`、`fully_blocked` | 攻击宣言/命中在 D4 已分事件；原版 `GetAdjustedDamage` 中间步骤 D4 无事件；`amount` 为实际血量伤害（护盾全挡=0），`popup_amount` 为飘字原值（-1=没写） |
| `battle:HealOneCharacter` / `CardScript.Heal` | `evt.kind` 对应治疗类事件（若枚举有）/ `players[].board[].health` 差分 | `event.amount/target_*`；单位血量 | 需实跑看 EvtKind 实际枚举名；无专门的「治疗中间量」字段就只认差分 |
| `battle:PlayMinionFromHand` | `evt.kind = Deploy`（带 `deploy_from`；同卡紧跟 `Play` 时 `ActionLog` 只留 `Play`） | `event.card/instance/player/slot/deploy_from` + `state.players[].board[]` | 召唤来的单位只有 `Deploy`；从手牌打出的见 `Play` 后 board 新增；`PlayMinionFromHand` 的动画时长参数无对应 |
| `battle:AbilityLogic.PlayAbility a1=AbilityData a2=Talent/...` | `evt.kind = Ability`（主动技能）或 `Trigger`（Rally/Strike/…）或 `Play`（战术卡） | `event.player/slot/card/instance/keyword/effect/ability_index/ability_targets/ability_row_targets` | D4 触发名在 `keyword`（可能带 `#序号` 后缀，`ability_index` 为拆出的 0 基/ -1）；原版 `a2=AbilityTrigger` 枚举名 D4 不直接给，需要映射表 |
| `battle:RemoveMinion` / `ResolveDeadCard` / `CheckIfDead` / `DeadHero` | `evt.kind = Death`（督军死也发，槽位仍是督军槽）/ `Return`；`battle_end` | `event.player/slot/card/instance/amount/...`；`battle_end{winner,outcome,forfeited_by,players[].warlord_hp}`；`state.is_over/winner` | D4 无独立 `CheckIfDead`/`DeadHero` 方法事件；死亡原因细分仅在 `effect/keyword/damage_kind` 可用时给；`Winner` 是引擎终值（`SettlementFixProbe` 可能改原版 DRAW 分支 ⇒ 该场景不作 vanilla golden） |
| `battle:NextTurn` / `BroadcastTurnStart` / `OnTurnSetup` | `state.turn/active/first_seat` 变化；`players[].turn_count/energy/max_energy/fatigue`；`evt.kind=Trigger`（若是回合触发） | state 差分 | **无同名事件**；D4 只能在 state 变化时定位，帧内多次换边合并成末态（`Turn`/`Active` 变化本身可靠） |
| `battle:ActivateMinions` | `state.players[].board[].exhausted` 翻转 | 单位 `exhausted` | 无事件，仅逐帧差分 |
| `battle:AddTraitSilently` / `AddEffect` | `state.players[].board[].keywords{}`、`attack/ranged_attack/max_health/armor` 投影变化；部分触发会在 `evt.Trigger.effect/keyword` 出现 | 单位 keywords/数值 diff | **无逐次施加事件/无层数来源**；同帧内加了又撤则丢失；keyword 键序不稳定按 key 对齐 |
| `battle:UpdateHealthText` / `CounterText.SetText(obj,a,b,c)` | 无对应 hook；只有 state 的 `health/max_health/attack/armor/energy` 原始值 + `hud.*_text` 粗粒度字符串 | state / hud | D4 自绘 Label 不走原版 `CounterText`；逐次数字文本变化需未来的卡面/计数文本探针或 hook（本轮未做） |
| `battle:noFtueInvul` | — | — | 原版离线 mod 补丁（关闭 FTUE 保护），D4 无此函数；不在对拍范围 |
| `result`、`ms` | — | — | 原版 Harmony postfix 返回值/耗时；D4 无 hook 不提供，写 diff 时归 N/A（不参与通过率） |

### 4.2 ↔ 原版 `AgentBridgeProbe battle.state`（调查 §三/§四；原版字段由原版 HTTP 回包给出）

| 原版 `battle.state` 字段（调查所列） | D4 `state` | 备注 |
| --- | --- | --- |
| `turn`, `player_turn` | `turn`, `active` | D4 `active` 0/1 座位；原版 `player_turn` 语义需 runner 实取核对（本机/AI 侧） |
| `mana_unused`, `mana_total` | `players[i].energy`, `players[i].max_energy` | 见 §3.3；D4 `Energy`=可用，`MaxEnergy`=总槽 |
| `faith`, `spirit` | `players[i].faith`, `players[i].spirit_stones` | D4 另有 `quest_points/quest_milestone/psychic_mana/plasma_mana/mana_carry`（原版 state 未列 ⇒ 额外项） |
| `hero_player`, `hero_enemy`（uniqueInGameID）, `hero_hp_player`, `hero_hp_enemy` | `players[i].warlord.instance/card/name`、`players[i].warlord.health`（亦在 `board[slot==督军槽]`） | D4 实例号是 `CardInstance.Id`（引擎本地），不保证与原版 `uniqueInGameID` 数值相同 → 只作各自轨迹身份，跨端用卡 id/名称/槽位对齐 |
| `units_player`, `units_enemy` | `players[i].board[]` | D4 多给每单位 attack/ranged/armor/exhausted/keywords/remnant/play_order 等 |
| `hand` | `players[i].hand[]` | D4 给 instance/card/name/card_cost/cost_delta，不给卡面玩法文本；原版 state 是 id/名列表 |
| `choosing`, `choices` | `windows.choose_open/choose_cards/choose_option_count/choose_mode`, `pending.choose_*`, `pending.choice_options[]` | 原版 `choosing/choices` 也用于天赋/环境效果选牌窗；D4 `choice_options` 是引擎候选，`windows.choose_cards` 是面板实际摆出的数量，两者可能不同（面板未开/动画中） |
| `actions`（合法动作表） | — | **未实现**：D4 没有不触发规则引擎的公开 `AvailableActions` 只读快照；调 `RuleCore` 查询可能带副作用/分配，本轮不读 |
| `stage`, `ui_state`, `allowed`, `allow_player_actions` | 部分：`windows.*`、`flags.player_input_frozen`、`flags.settled`、`clock.*` | 无与 `stage` 一一对应的公开字段；不猜 |
| `sent_counter`, `recv_counter`（联机） | — | 本轮无联机对账字段；P2P/多人只 D4 L1，原版在线不可采 |

### 4.3 ↔ 原版音频探针

**`SfxProbe` → `sfx.tsv`（`ts cue clip mode caller`）与 `sfxsrc.tsv`（`ts how volume pitch group mixer clip playing`）**

| 原版列 | D4 `AudioRuntimeProbe` 字段 | 对齐程度 |
| --- | --- | --- |
| `sfx.tsv ts` | `sfx_battle.t_ms`（观察时刻）与 `sfx_battle.at`（`BattleSfx.Clock` 秒） | 不同钟源；只做同段顺序/相对间隔参考 |
| `sfx.tsv cue`（AudioCue 资产名） | `cue_stamps.changed[].cue`（`WFSoundCue.name`，来自 `_lastAt` 键） | 仅当两端资产名表同名时可对齐；D4 与离线 mod 的机械教自建 cue 不可当 vanilla；不假定同名 |
| `sfx.tsv clip`（GetRandomClip 实际选中） | `sfx_battle.clip`（`BattleSfx.Log.clip`，`PlayLegacyOnMaster` 实际交给 `PlayOneShot` 的 clip 名；null=没响）；`audio_state.sources.playing[].clip`（场景 AudioSource 当前 clip） | `sfx_battle.clip` 是逐条选中值，可逐条比；`sources.playing[].clip` 是采样瞬间在播源 |
| `sfx.tsv mode`（2D/3D/ASSET:属性） | `sfx_battle.field`（原版 `SoundAssetCollection` 字段名如 `drawCardFromDeck`）、`wfsound.pool[].spatial_blend`、`sources.playing[].is_3d` | `sfx_battle` 是队列 2D FIFO（legacy master 源），对应原版 `mode=ASSET:<field>` 族；无逐条 2D/3D 字符串列（池路径看 pool/source 的 spatial_blend） |
| `sfx.tsv caller`（调用栈） | — | **未实现**：D4 无调用栈拦截；需 §六 正式 sink 或栈采样 |
| `sfxsrc.tsv volume` | `audio_state.wfsound.pool[].volume` / `sources.*.volume`（AudioSource 序列化 volume，不是 PlayOneShot 单次实参）；`sfx_battle.last_legacy_volume`（`BattleSfx.LastLegacyPlayVolume` = 最近一次 legacy 播放的实际音量实参） | 单次 one-shot 的 per-call volume 只有 legacy 路径暴露「最近一次」；同帧多条会只看到最后值 ⇒ 不逐条强比 |
| `sfxsrc.tsv pitch` | pool/sources `pitch`；`sfx_battle` 无逐条 pitch；`cue_stamps` 给 cue 的 min/max 区间 | 同上，单次随机 pitch 只有 pool 当前值可观测 |
| `sfxsrc.tsv group / mixer` | pool/sources `group`（`outputAudioMixerGroup.name`）、`sources.*.mixer`（其 `audioMixer.name`）、`wfsound.pool[].mixer` | D4 组名 `FX/Music/Voices/Jingles/General` 等与原版同名（产品代码注释所记），但探针只读实际挂在源上的名字；池源未播放时也可见 group |
| `sfxsrc.tsv clip` | pool `clip`（通常 null，因为 `PlayOneShot` 不写 `AudioSource.clip`，原样记录）；sources `clip`；`sfx_battle.clip` | 不拿 null 当「没响」：`playing`/`isPlaying` 与 `sfx_battle.audible` 才是各自口径 |
| `sfxsrc.tsv playing` | `isPlaying`（pool/sources）；`sources_playing` 计数 | 直接可对 |
| *(原版无逐条混合器状态)* | `audio_state.mixer_main/music/fx`、`sliders`、`listener`、`warpforge_jingle` | D4 额外观测 |

**`AudioDiagProbe` → `audiodiag.tsv`（启动一次快照）**

| 原版行 | D4 `audio_state.obs` | 说明 |
| --- | --- | --- |
| `LISTENER volume=…` | `listener.volume`（另 `listener.pause`） | 直接可对 |
| `GS music=… fx=… voices=…` | `sliders.music/sound_fx/voice_over`（反射 `WarpforgeAudio._music/_fx/_vo` 线性 0..1） | D4 单源在 `WarpforgeAudio`（`GameStaticData` 是镜像）；读字段不触发 `Ensure()` |
| `MIXER audioMixer=True name=Main Mixer` | `mixer_main.name`（null=未初始化/没加载到） | 直接可对存在性与名字 |
| `GROUPS music=…/fx=…/voices=…/jingles=…` | —（未读路由表） | 探针对路由是间接观察：`sources.*.group/mixer` 与 `wfsound.pool[].group` 显示实际挂载；不推断静态路由 |
| `PARAM VolumeMusic ok=True dB=…` 等四根 | `mixer_main.params.VolumeMusic/.ok`、`VolumeFX`、`VolumeVoices`、`VolumeJingles`、另有 `VolumeMaster`；子 mixer `mixer_music.params.TrackLowVolume/TrackMediumVolume/TrackHighVolume`、`mixer_fx.params{}` | `AudioMixer.GetFloat` 原始读数；`Jingles=FX` 同值关系可对拍。子 mixer 名字样/D8 参数暴露情况以真实 Player 为准（Editor 的 `SetFloat` 空操作，只有 Player 能验证） |
| `MM musicVolumeMultiplier=0.2` | —（未采样；D4 产品常量 `WarpforgeAudio.MusicVolumeMultiplier=0.2`） | 未来可在 meta 加常量读数；本轮不读 |
| `SOURCES count=24 playing=0` + 逐源 | `sources_total`, `sources_playing`, `sources.playing[]`, `sources.configured[]`, `wfsound.pool[]` | 原版离线是 24 源池；D4 场景扫描找所有 `AudioSource`（含 inactive/DDOL），数量不要求相等，按 `clip/group/playing` 语义对照 |
| *(原版无)* | `warpforge_jingle{created,playing,clip,volume,pitch,group,time}` | D4 `WarpforgeAudio.PlayJingle` 私有源（若建过） |

### 4.4 ↔ 性能探针

| 原版离线 | D4 `PerfRuntimeProbe` | 说明 |
| --- | --- | --- |
| `perf.tsv frames=… up=均值/峰值 dt=均值/峰值/最小 fps=… scene=…` | `perf_window{window_start_ms, wall_ms, frames, frames_measured, fps_avg, unscaled_dt_ms{avg,p95,max,min}, scaled_dt_ms{...}, scene_last}` | 原版每 5 s 行；`up`/`dt` 的原始口径（unscaled/scaled）以离线 `ModMain` perf 行的实现为准，本轮未重读该实现 ⇒ 不先假定等同；D4 明确分列 `unscaled_dt_ms`/`scaled_dt_ms` 并写明 `fps_avg` 公式，对比前需核对原版列定义后按重算值对齐 |
| `perf.tsv … <探针名>=avg/max` | `perf_window.probe_cost_us{avg,max}` + `hitch` | D4 目前只量本探针自身 Tick 微秒；其余探针开销以后可用同法各自统计或 A/B env off/on；原版逐探针耗时是 mod 专属，不逐项等同 |
| `heartbeat.tsv frame/t`（Δframe/Δt 平均帧率） | `perf_window.frames/wall_ms/fps_avg` + `scene/hitch` | 同机同场景趋势对照；不要求两引擎帧率数值相同即可判「一致」，只作基线观测/回归阈值需未来按重复采样定 |
| `AgentBridge sys.ping fps` 瞬时值 | `hitch` / `unscaled_dt_ms` 窗口 | 瞬时 vs 窗口统计不同口径 |
| *(原版无内存探针)* | `memory{gc_total_memory_last, mono_used_min/max/last, mono_heap_last, total_allocated_last/max, total_reserved_last, unused_reserved_last, temp_allocator_last, working_set_min/max/last}`、`gc{gen0,gen1,gen2,gen0_total…}` | D4-only L2 基线；release 下 `Profiler.*` 可能为 0/不可用（原样 0/ -1 + error），不冒称量到；对象池计数/累计 allocated bytes 未实现（见 §九） |

### 4.5 对拍器建议（本轮**不写** `wf_battle_diff.py`）

- 输入两份新 trace；先验 `meta.schema` 与 side；报告写明每份 trace 的 utc/t_ms 起点、DLL md5、env 标签（offline_mod 等）。
- **状态**：比对 `state.players[].*` 数值/集合（手牌按 `(instance,card)` 有序；board 按 slot+instance；keywords 按 key；cemetery_ids 顺序）；去除 `t_ms/frame/dt` 等时钟字段；`hud.*` 是近似观测单独分组；`recording_live` 与对局无关字段可忽略；原版 `battle.state` 缺的字段（如 `actions`、`stage`）标 N/A 不算 D4 缺失通过。
- **事件**：按 (turn, active, 语义) 对齐而非按原始行号；原版原始方法事件粒度比 D4 `ActionLog` 细（多次 `CounterText`/`ActivateMinions`/`FinishResolvingAction`），比较前必须经过双方适配器归一为语义动作序列（如 Play/Attack/Hit/Death/Draw/Ability/Trigger）+ 数值；D4-only 事件（如无原版对应的内部 Trigger 名）标额外项，不算差异通过。纯顺序/数量差异不直接判红，先看是否等价语义。
- **音频**：`sfx_battle.field+clip` 序列 vs 原版 `sfx.tsv` 中 `mode=ASSET:<field>` 对应行（cue 名按资产表别名）；`clip` 逐条严格；混音 dB 浮点容差建议 ±0.05 dB、线性滑块 ±0.005（**未校准**，未来按重复采样噪声定，不临场放宽）；每局的 cue 次数受随机/动画/AI 路径影响，报告给集合差与关键时机对齐，不要求逐条顺序全同。
- **性能**：只做「同机同场景多轮分布」统计比较（中位数/分位/峰值），不逐帧严格等；GC 次数受探针自身分配影响（本探针热路径零分配，但 state 变化时 ToString 有分配；测纯 perf 基线时只开 `WF_PERF_TRACE_DIR`，不开 Battle/Audio/Shell 探针）。

## 五、`AnimTrace`（既有）真实 Player 使用流程（本轮不运行，写清步骤）

现状（调查 §E7-04）：`AnimTrace` 在 `CardPresentation/Core/EventTiming.cs`（`AnimTrace` 类，约 :1373 起），由 `BattleDriver.PendingSignalQueue.Add` 调用；`compare_anim_trace.py` 只对合成 trace 自测过，**真实 Player 一份 `WarpforgeAnimTrace/*.tsv` 都没有**。它是 E 域已有但未实战的管道，本轮**不改**它，只给流程：

1. 等验证轮重建 PlayerBuild（本轮不构建）。启动前设环境变量（进程级）：
   - `WF_ANIM_TRACE=1`（只认 `1`/`true`，大小写不敏感；其它值=关，关时零产物）
   - 建议同时开三个新探针（各自专用目录见 §二）用于关联：`WF_BATTLE_TRACE_DIR=<run>/replica_battle`、`WF_AUDIO_TRACE_DIR=<run>/replica_audio`、`WF_PERF_TRACE_DIR=<run>/replica_perf`。
2. 运行（现有 `PlayerBoot` 参数，`-wfscene <子串>` 切场景；`-wfdrive` AI 代打整局 / `-wfhuman` 我方走 UI 路径；`-wfshot` 同目录产出 `auto_<序号>_<阶段>.png`；`-wfquit` 只是保险丝秒数；可加 `-wfwatch -wfwatchfile <run>/watch.log` 看门狗）：
   ```text
   _tmp_view/player/WarpforgePlayer.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 ^
     -wfscene Battle -wfdrive -wfshot <run>/shots/auto.png -wfquit 240
   ```
   （`-wfdrive/-wfhuman` 是测试驱动口、不是产品默认流程；报告标 `auto_drive` 环境标签。）
3. 进程退出后取件：`%LocalLow%/QJHWarpforge/WarpforgeReplica/WarpforgeAnimTrace/<yyyyMMdd_HHmmss>.tsv`（`Application.persistentDataPath` 下；边记边写 AutoFlush；TSV 列固定 `seq cardId evtKind piece startOffset holdSeconds seat cueKind firstOfEvent` 9 列；`cardId` 实际是英文卡名不是卡 ID；`startOffset` 是 `_clock` 口径绝对秒；`holdSeconds` 阻塞时长；`cueKind` = event/beat/cueVfx/cueAction；`firstOfEvent=1` 切组）。复制到 `<run>/replica_anim/` 存档；同目录保留 `player.log`、battle/audio/perf trace。
4. 对账：`python -I -X utf8 D:/4/Unity/工具/compare_anim_trace.py --check --trace <run>/replica_anim/<文件>.tsv [--card <卡id>] [--tol 0.02] [--max-diffs N]`（默认取最新 trace；`--relative` 默认开；退出码 0 有比到的卡全一致或没比到、1 有差异、2 用法/IO 错）。它只比 `cueKind==beat` 的拍与 `Unity/数据/游戏数据/card_anim_order.json` + `animinfo_lookup.json` 的件名序列/相对起始偏移/阻塞时长；原版 N 拍是上限，运行时跳过合法，拍数差要人看具体卡，不自动判红。
5. 与本次新探针关联（设计）：`AnimTrace.seat/cardId/evtKind/startOffset/holdSeconds` ↔ `battle_trace` 的 `evt(Play/Deploy/Attack/Hit/Ability/Trigger)` 与 `state.clock.driver_clock/timeline_pending` ↔ `audio_trace.sfx_battle(field/clip/at)`；按调度顺序与游戏时钟相对偏移做序列关联。**声明**：`AnimTrace` 只记「被调度」的拍（`DropSignals` 撤掉的 cue 仍在 trace 里，属调度事实，不代表实际起播/播完）；实际起播/取消/播完需未来的实际播放 hook（§七）。两边时钟不同源（AnimTrace `_clock` vs probe realtime/Time.time），只做相对顺序与窗口内偏移，不混判。
6. 本轮未执行以上任何一步；真实 trace 数量仍为 0。

## 六、音频正式事件 hook 设计（以后可做，本轮不改产品）

当前 `AudioRuntimeProbe` 已经能无侵入拿到：`BattleSfx.Log` 出队级逐条 `field/clip/at/length`、公开计数器、WFSoundPlayer 冷却表 `_lastAt` 戳、池 AudioSource 状态、场景 AudioSource、mixer 暴露参数。仍缺：逐次 `AudioCue.Play2D/Play3D` 级别的 cue/clip/调用者、每 one-shot 的 pitch/volume、语音卡 id/事件关联、BGM 快照切换事件。建议将来（功能域收口后）在产品里加「默认零开销的只读 sink」而不是让探针反射私改：

1. 定义 `AudioTraceSink`（`CardPresentation` 或 `WarpforgeVFX` 内，静态 `Action<...>` 或直写无锁 ring；默认 null）。
2. 只在**单一出口**挂钩（避免两处写规则）：`WFSoundPlayer.Play(AudioClip,…)` / `PlayPrepared`（cue 名、选中 clip、is2d、worldPos、pitch、实际 one-shot 音量、mixerGroup 名、`Enabled/池满/Dropped` 结果、主线程调用者由 sink 侧 `Environment.StackTrace` 或标记枚举）；`WarpforgeAudio.PlayJingle`；`RemnantSfx.Play`；`WindowSounds.PlayFx/PlayJingles`（cueName/context）；`UnitChatPanel`/`CardDisplayWindow` 语音 `audio.Play()`（cardId/事件/台词 clip/字幕）；`BattleSfx.DrainOne` 已有 Log 可保留。
3. `AudioRuntimeProbe` 启用时订阅 sink 逐条写 `kind:"sfx_call"`（字段对齐原版 `SfxProbe` 的 `cue/clip/mode/caller` + `sfxsrc` 的 `volume/pitch/group/mixer/playing`），未启用时 sink 为 null/直返回，保证零分配。
4. 原版侧对应物已经是 `SfxProbe`（Harmony postfix 在 `AudioCue.GetRandomClip/Play2D/Play3D`、`SoundManager.Play*`、`SoundAssetCollection` getters）；D4 sink 的字段名照它设计即可直接对拍。本轮交付不包含 sink 与任何产品改动。

## 七、回放闭环 / VFX / 其它后续设计（均未实现为独立探针，本轮不声称有动态覆盖）

### 7.1 回放闭环（E5-01/03/04）

- 已知：D4 回放是本地自设计（`Battle/ReplayStore.cs`，LocalLow `WarpforgeReplays/*.json`，version 4/5，字段 `start{seed,mode,myDeckSeat,hostDeckJson,clientDeckJson,GameMode,arena,myName,foeName,myHero,foeHero,hostFirst…}`、`actions[]`、`traceFull[]`、`finalHash/startFullHash/result`）；会话438 真 Player 实测回放在第 3 条动作分叉、终局指纹不一致（P0）；原版回放依赖服务器，离线 mod 无法提供 vanilla 回放 golden ⇒ **只能 D4 L2 自洽 + 原版静态 L0**。
- 已落进 `BattleRuntimeProbe` 的观测：`battle_begin.recording`（seed/mode/deck ids/start meta）、每次变化的 `state.recording_live{result,final_hash,start_full_hash,trace_full_len,actions_len,...}`、`state.flags.replay_session/replay_paused/replay_playback_finished/replay_same/replay_cursor/replay_finished_for_test/replay_load_error_count/replay_divergence_test/replay_cursor_divergence`、`state.windows.replay_bar`、`battle_end.recording`、完整 `evt/log/state` 序列。
- 计划工具 `wf_replay_check.py`（本轮不写）：① 跑一局新录制的 Player（开 `WF_BATTLE_TRACE_DIR=<run>/rec`）→ 退出后从 LocalLow 取最新 `WarpforgeReplays/*.json`，记 `startFullHash/finalHash/result/traceFull` 长度与哈希，复制进 run 目录；② 再起新进程（或同进程经 UI 进回放，需真鼠标/键盘；runner 记录操作）开 `<run>/replay`，看 `battle_begin.flags.replay_session=true` 确认观测到的是回放局，收集 `evt/state`、`battle_end.recording`；③ 比录制 run 与回放 run 的语义事件序列（`evt.event{kind,player,slot,card,instance,target_*,amount}`）与状态哈希序列，取第一处分叉的 `(turn, evt 下标)`；同时看回放局 `final_hash/start_full_hash`（若 `driver.Recording` 在回放里有值）是否等于录像文件；④ 输出分叉定位表，不改录像、不触发重放。
- 边界：`driver.Recording` 在读回放时可能为 null（回放走 `_replayRec` 私有路径，本轮未读私有 `_replayRec`）；若为 null，回放局仍有 `evt/state/flags` 语义差分，但拿不到回放局 `traceFull` 内容（探针只给长度）；`traceFull[]` 的逐项值目前不落 trace（避免大数组每帧写），需分叉定位到随机游标时后续再加「battle_end 一次性导出 `traceFull` 或 `actions` 摘要」的只读字段/独立脚本读录像文件。旧 LocalLow 8 份录像只作格式旁证，不作本轮证据。

### 7.2 VFX 运行探针（E7-01..09，未来 `VfxRuntimeProbe.cs`，暂不写）

- 原版侧**零只读 VFX 探针**（仅有 `wf_record.py` 录屏与静态 AnimFX 数据/账）；D4 侧现只有 Editor 断言、白板和 `Play` 的相机 dump。E7 几乎全是 🟠/🟡，属最大动态空白之一。
- 设计目标（建议 schema `wf-vfx-trace/1`，默认休眠专用 `WF_VFX_TRACE_DIR`，pump `LateUpdate`）：
  1. 效果实例生命周期：`WarpforgeEffectPlayer` 活跃实例 `{instanceId, effectName/cue, owner seat/slot/instance, worldPos, startTime(real/app), duration, done}`；关卡/池借还计数。
  2. 模块时间线：`AnimFXController`/`WarpforgeEffectLibrary` 每个模块（Tween/ScaleByTarget/ChangeMaterial/PostProcess/ScreenShake/TransformModifier/Cardback…）的 `{moduleType, target, delay, duration, ease, from/to}` 与起止时刻；粒子系统 `{goName, isPlaying, particleCount, time, loop}`（`ParticleSystem.particleCount` 只读）。
  3. 震屏/镜头：`CameraShaker`/`BattlePostFx`/`CombatAutoZoom`/`CameraIntro` 当前预设名、强度、剩余时长、相机位置/缩放/FOV/后处理权重（公开字段或反射读字段，不调 `Play/Shake`）。
  4. 数值反馈：`PopNumber` 文本/颜色/位置/时长、`EndPanel.ShownSkulls`（已在 Battle probe）、`CardDisplayLevelUp*`、生成卡动画实例贴图名。
  5. 运行环境：先跑已有 `-wfscene VFXWhiteboard`（12 效果白板 Player 场景）做工具自证，再 `-wfscene Battle`；与 `audio_trace.sfx_battle` 按时刻关联「同一 AnimFX 模块的 sound」。
- 风险：模块类名/字段多在 `WarpforgeVFX.Runtime`，部分为私有；材质参数读取须避免实例化（用 `sharedMaterial.HasProperty/GetColor/GetFloat`），粒子数读取有成本需降频；原版无对应探针 ⇒ VFX 对拍只能靠录屏像素/时序（`wf_record.py`+`wf_pixdiff.py`）＋原版静态 AnimFX 表，标 L2/L3，不冒称 L4。本轮仅设计，不交付 VfxRuntimeProbe。

### 7.3 选秀 / 教程 / 战役 / 战斗 UI 状态机（缺口）

- 当前 `BattleRuntimeProbe` 只覆盖战斗内：`pending.has_tutorial/has_campaign_stage`、`tutorial.*`（drivers 公开 getter）、`post_*`（后日谈脚本进度）、`windows.*`（多选/换牌/结算/设置/等待/错误横幅计数）、`clock.*`；**没有**选秀 `DraftLocalEvent/DraftModeWindow` 阶段/付费态/候选三将/卡包/胜负回灌、没有独立 `TutorialOverlay` 气泡/指针/高亮、没有 `CampaignScriptRunner` 步骤、没有 `Raid/Survival/Scoring` 活动规则。
- 后续各自专用只读探针建议：`DraftRuntimeProbe`（`DraftLocalEvent` 的 joinState/payState/matchesWon/matchesLost/rewardsCollected/pickedKeys/selectedCards/reRolls/seed + `WarpforgeDraft/run.json` 只读回读 + `DraftModeWindow` 可见态；原版侧既有 `DraftFlowProbe/draftflow.tsv` 可作字段蓝本，注意离线 `DraftBotButtonProbe/DraftPackRerollProbe/DraftWarlordRerollProbe` 是改行为、不作 vanilla golden）；`TutorialUiProbe`（`TutorialOverlay` 当前步骤/气泡文本/高亮 rect/指针位置/跳过状态；原版 `TutorialGateProbe` 只覆盖白名单）；`CampaignStateProbe`（脚本 actionCounter/节点/进度；原版无探针，仅静态/复刻 L2）；`BattleUiProbe` 可把 `clock.windows.hud` 扩到逐帧计时/催时材质/结束回合按钮文本可点态/EndPanel 骷髅与材质/BattleDoors 视频状态。活动 Raid/Survival/Scoring 先定范围（原版离线是否可进未证；D4 规则未实现）再谈探针。

## 八、原版 golden runner `wf_battle_run.py` 设计（本轮不写代码、不运行）

**现状**：`Unity/工具/wf_runtime_run.py` 只服务外壳 `wf-runtime-trace/1`（启 replica `-wfscene Shell`；控制 `control.jsonl`；原版默认等 `[WFP][SHELL-RUNTIME]`），**不能直接跑本域**。E 域需要单独 `wf_battle_run.py`（或未来扩展名），读 `scenarios/battle/probe_env.example.json` 形状的模板。

**职责草案**

1. **预检**：无残留 `Warpforge*`/`MelonLoader*`/`WarpforgePlayer*` 进程；端口 8765/8767 空闲；`--probe-dll` 必须显式给（归档诊断 DLL）并与归档生产 DLL md5 比对；磁盘可用空间足够；本轮 `out-root/<session>_oracle_runN` 与 `_replica_runN` 原子占位、不覆盖旧 run。
2. **原版（oracle）**：从归档备份生产 `game/Mods/WfOfflineProbe.dll` → 拷入诊断 DLL 并核 md5 → 起自己的假服务端 `05_工具/server/server.py --strict`（仅等自己的 8765）→ 设 `WF_PROBE_OUT=<run>/phase0_probe_out`（**每轮独立，防 `E:/warpforge/07_产物/phase0` 被下次启动覆盖**）→ 启 `E:/warpforge/game/Warpforge.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900`（env `ELECTRON_RUN_AS_NODE` 清空）→ 等 `wf_agent.py ping`/日志就绪 → 由 `wf_agent.py` / raw HTTP 驱动一局（`battle.start mode=practice`；经典/小冲突走 `mode`/`press` 真 UI 进战斗）→ 循环 `battle.state`、`battle.act`/`use_skill`/`end_turn`/`mulligan`/`choose`、`battle.result`；需真鼠标手势时用 `wf_click.py`/`wf_record.py` 按 PID 锁定游戏窗 → `finally` 只杀自己起的进程树、停自己的服务端、写回生产 DLL 并核对三处 md5（`game/Mods` 与归档；`game_b` 只读比对不动）。
3. **原版归档**：把本轮 `WF_PROBE_OUT` 下的 `battle.tsv/attack.tsv/sfx.tsv/sfxsrc.tsv/audiodiag.tsv/cemetery.tsv/battleend.tsv/battlelogprobe.tsv/battleprofile.tsv/practice.tsv/choice.tsv/draftflow.tsv/draft.tsv/tutorialgate.tsv/perf.tsv/heartbeat.tsv/agent.log` 复制进 `<run>/oracle/`；写 `run_meta.json`：utc、命令行、DLL md5、假服务端与账号/存档快照 hash、`environment_tags` 必含 `offline_mod`、`fake_server`，并逐条列出默认安装的改行为探针（至少 `SettlementFixProbe`、`AudioVolumeFixProbe`、`TipSkipProbe`、`IntroSkipGuardProbe`、`ChoiceFixProbe`（默认关，启用需标）、`NewArmyProbe`/`MechVoiceProbe`（若机械教路径）、以及非原版 2v2/Melee 系列不用于 vanilla 对照）。`--dry-run` 只打印计划、不探测不写盘。
4. **复刻（replica）**：启当轮重建的 `_tmp_view/player/WarpforgePlayer.exe`，env 至少：`WF_BATTLE_TRACE_DIR=<run>/replica_battle`、`WF_AUDIO_TRACE_DIR=<run>/replica_audio`、`WF_PERF_TRACE_DIR=<run>/replica_perf`、`WF_ANIM_TRACE=1`；argv `-wfscene Battle` + `-wfdrive`（AI 整局）或 `-wfhuman`（我方 UI 路径）+ `-wfshot <run>/shots/auto.png` + `-wfquit <保险丝秒>` + 可选 `-wfwatch -wfwatchfile <run>/watch.log`；如需从 Shell 真手点进游戏，则不用 `-wfscene Battle`，而用 Shell 路径 + 真鼠标（本轮未设计坐标模板）。带 `-logFile <run>/player.log` 或复制 Player.log。轮询 `<run>/replica_battle/battle_trace.jsonl` 的 `battle_begin/state` 与 `battle_end`（`kill` 前等 `trace_end` 或进程自行退出）；退出后把 `%LocalLow%/QJHWarpforge/WarpforgeReplica/WarpforgeAnimTrace/<新文件>.tsv`（按启动前后文件列表取差）与最新 `WarpforgeReplays/*.json` 复制进 run 目录；`finally` 只杀自己起的进程。
5. **产物目录**（`_tmp_view/runtime_probe/E/<scene>/<session>_oracle_runN/` 与 `..._replica_runN/`）：`run_meta.json`、`battle_trace.jsonl`、`battle_control.jsonl`、`audio_trace.jsonl`、`perf_trace.jsonl`、`anim/*.tsv`、`shots/`、`player.log|watch.log` 或 `oracle/*.tsv + agent.log + server.log`。`run_meta` 记文件 sha256/md5、trace 行数与 kinds 统计、输入日志、error 条数。
6. **后续**：`wf_battle_diff.py`（§4.5）与 `wf_replay_check.py`（§7.1）另行编写；本域模板文件只描述 env/argv/控制示例，当前不改 `wf_runtime_run.py` 不抢外壳协议。

## 九、未实现 / 风险边界（逐项如实，不当作通过）

**`BattleRuntimeProbe`**

- 没有方法级 hook：动作起止（`ResolveAction` 开始→`FinishResolvingAction`）、耗时 `ms`、`CounterText` 每次变值、`ActivateMinions`、`AddTraitSilently/AddEffect` 逐次施加、`OnTurnSetup` 逐卡触发等原版细粒度事件**不可得**；只有 `ActionLog` 语义事件 + 帧末状态差分。帧内加了又撤、或多次变化的中间态在两次采样间丢失（若未进 ActionLog）。
- `ctx.ActionLog` 是留档日志（合并紧邻 `Deploy`、容量 400）；`Events` 容量 2000；重同步以尾锚重叠为界，`overlap=0` 时只能标 `lost_unknown` 并全量重发当前列表，丢失条数不可知。
- `ActionLog` 引用的 `BattleEvent` 若未来某个产品改动在留档后原地改字段，本探针会按引用锚定但内容取最新值，可能把旧条目当新内容；当前源码核实无此行为，属未来回归风险。
- `events/evt` 的时间是观察时刻而非调用时刻；同帧共享 t_ms/frame。`winner` 编码依赖当前 `RuleCore` 语义（0/1/2/3）；`outcome` 派生写死该映射，若引擎改编码需同步。
- `ctx.Signals` 不读 ⇒ 依赖 Signals-only 且不入 ActionLog 的瞬态信号看不到；`Emit` 目前全部进 ActionLog（合并 Deploy 除外）。
- `actions`（合法动作表）、`stage/ui_state/allowed`、`sent_counter/recv_counter`、AI 评分/候选、时钟剩余秒在引擎层的精确倒计时源未暴露；只给 driver 公开 `clock.left/counting_down` 等。`run_meta`/`trace` 中 `hud.*` 文本是粗读数，不能替代卡面逐件渲染。
- `cemetery_count` 含被放逐条目（私有 `_banishedFromCemetery` 未读）；`deck` 不给顺序/牌表（只给 `battle_begin.recording.host_card_ids/client_card_ids` 若录像开启）；`hand.card_cost` 为基础费用，未计算所有引擎折扣后的最终费用；`CostDelta` 原始值。
- `keyword` 的 JSON 键序不稳定；`keywords` 可能含 Value=0 的存在型关键词（引擎 `Has` 按存在），对拍必须按 key/存在语义，不按顺序或数值>0。
- 反射 `_seed` 依赖私有字段名，若改名则回落 null（seed_source 标明）；`Recording` 关闭时无 seed 来源。
- `driver.Recording` 在回放局可能 null；`traceFull[]/actions[]` 内容不导出（只长度）。
- `FindFirstObjectByType<BattleDriver>()` 默认只找 active；若未来战斗驱动在 inactive 对象上运行会找不到（当前 BattleDriver 在激活场景对象上）。多驱动同场（若未来 2v2 四窗）只取第一个，E1-15 非原版不复刻目标。P2P 联机双方各自本地进程独立观测，未做跨端对账。
- `windows.*` 依赖当前 `ChoosePanel/MulliganPanel/EndPanel/SettingsPanel/WaitBanner/CardDisplayWindow/ReplayBar/ErrorMessageBanner` 公开 getter；若未来这些 getter 改成有副作用（例如懒实例化/排版），需改为只读字段反射（仿 `ShellRuntimeProbe` 的边界）。`state_build` 异常时该帧跳过并记 error，不崩。
- **未运行**：所有字段是否在当前 PlayerBuild 真值上都可读（尤其 UI 面板 getter、`Recording` 字段、`ctx.ActionLog` 枚举名）均未经实跑；本轮只做了编译检查。

**`AudioRuntimeProbe`**

- 没有拦截播放调用 ⇒ 无统一逐次 `cue/clip/caller`；`sfx_battle` 只覆盖走 `BattleSfx` 队列且实际出队的 `PlayLegacyOnMaster` 路径（`clip==null` 代表被冷却/静音/池外没响，**不是**调用次数）；`BattleSfx.Play` 直放或其它模块走 `WFSoundPlayer.Play(cue)` 不经 `BattleSfx.Log`，只在 `cue_stamps`/池/计数器体现。
- `cue_stamps` 是 `WFSoundPlayer._lastAt` 冷却表的只读反射遍历：通过冷却即写戳（挑 clip/租源之前）⇒ 不等于出声；采样间隔（默认 100 ms）内同 cue 多次只剩最后一个戳；`ResetThrottle()` 会清表 ⇒ 记 `removed`/新 `is_new`。`_lastAt` 是私有字段，若改名/换容器类型，meta.observers 会显示 false 且静默不产 `cue_stamps`。
- `WFSoundPlayer.PlayOneShot(clip, vol)` 不写 `AudioSource.clip`，池项 `clip` 原始为 null；`AudioSource.volume` 也不是单次 one-shot 音量实参（仅 `BattleSfx.LastLegacyPlayVolume` 给最近一次 legacy 实际值；同帧多条只有末值）。`time/timeSamples` 的读取按 AudioSource 原始行为为准，不推断播完。
- `RemnantSfx`/`WindowSounds` 只有公开计数器与「最近一次」字段；同一帧多次播放只知次数增量 + 末次字段，无逐条历史。
- `VoiceLines/UnitChatPanel/CardDisplayWindow` 语音只经场景 `AudioSource` 扫描看到 clip 名/音量/进度/3D 位置，**没有卡 id/事件名/字幕关联**；`VoiceWave*` 未读。
- 场景 `AudioSource` 全扫（`FindObjectsByType Include inactive`）默认每 100 ms 一次，可能含池化/隐藏源；不保证覆盖不存在于已加载场景（纯 asset 未实例化）的源；`sources.configured` 只列不在播但 `clip!=null` 的源；池 `configured` 仅 `WFSoundPlayer` 池；`WarpforgeAudio._jingle` 单列。
- `AudioMixer` 当前快照名、子 mixer 名字样、组路由表只读 API 不可得，未读；`AudioMixer.GetFloat` 在 Editor 子 mixer 可能空操作，只有真 Player 有意义；release 下 mixer 资源缺失/未初始化时 `mixer_*` 为 null，如实记 null。
- 三个子 mixer 的 `Track*Volume` 暴露参数读的是子 mixer 对象（反射 `_musicMixer/_fxMixer`），若未创建（EnsureSubMixers 未触发）则为 null；不调用 `Ensure*`。
- 反射成员清单在 meta.observers 里逐项记 true/false；缺成员只静默跳对应观测（不伪造数据）；`typeof(BattleSfx).GetField("Log")` 同样列入。
- 本轮未运行：真实 Player 下 `BattleSfx.Log` 内容、池 isPlaying/time 行为、`_lastAt` 反射、mixer 参数值均未采样。

**`PerfRuntimeProbe`**

- `Profiler.GetMonoUsedSizeLong/GetMonoHeapSizeLong/GetTotalAllocatedMemoryLong/GetTotalReservedMemoryLong/GetTotalUnusedReservedMemoryLong/GetTempAllocatorSize` 在非 Development/release Player 可能返回 0 或不可用；未实测。`Environment.WorkingSet` 平台语义（Windows 为进程工作集）未实测；都原样记录，读异常写 -1 + error。
- 未采集：累计 GC 分配字节（allocated bytes total）、对象池借还计数（`WFSoundPlayer` 池 20、`CardTween`、VFX 池、卡牌对象池）、GPU 内存/显存、ProfilerRecorder 逐项 `GC.Alloc`、逐探针耗时（只量自身 Tick 微秒）、线程/CPU 占用、帧率上限实际 vs 目标。`hitch` 阈值默认 50 ms 可调，窗口内最多默认 200 条明细，超出只计 `hitch_suppressed`。
- `unscaledDeltaTime` 含暂停/切窗/场景加载/首次编译尖峰；`fps_avg` 只对窗口内实测帧；`ring_overflow=true` 时聚合只覆盖 ring 里保留的最近样本（`frames` 为窗口总帧数，`frames_measured` 为实测数）。
- 原版无同口径内存/GC 探针；跨端只宜比同机同场景帧率趋势，不把 D4 绝对值冒充原版真值。开启其他探针或 `ToString` 落盘自身会扰动帧时间/GC；纯 perf 基线只开 `WF_PERF_TRACE_DIR`。本轮未运行，无任何实测帧率/内存数字产出。

**总体**

- 本件所述「已写/已编译」均不是运行验证；E 域动态证据仍为：D4 侧此前仅旧日志/截图/Editor 断言；本轮没有新 trace；原版侧仍只有历史/归档的 mod 日志与零散探针产物，**没有本轮新 golden**。所有 E 域条目的 L4 仍是 0。
- `E1-15` 2v2 四座/混战是离线 mod 自设计，不在 vanilla 对拍目标；活动 Raid/Survival/Scoring 规则与探针均未实现；选秀限时/排行等若离线不做需先定范围。
- 未来首轮实跑必须先做：关闭 env 对照（探针零输出、默认行为不变）、探针开销 A/B、只读性抽查（开/关探针同 seed 同输入的状态/动作序列一致）、真实 Player 下字段可读性核对、再校准阈值；各条均未做。
