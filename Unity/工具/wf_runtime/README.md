# 运行时动态探针工具链（wf-runtime-trace/1）

会话 446 · 2026-12-26。对应设计：`Unity/资料/完全复刻/方案/运行时动态探针与对拍工具_设计方案_1226.md`。

> 状态：**工具已写好并做了纯 Python / 合成图自测；本轮没有启动游戏、假服务端或 Unity，也没有跑真实两端的动态验证。**
> 真实验证要等某个域复刻完成后另起一轮：原版新采 golden + 复刻 PlayerBuild 新采同场景 → diff/pixdiff。
> 合成自测与 `--dry-run` 结果只是工具自证，**不是运行期证据**。
> 会话447 追加（同样只做纯 Python）：`wf_runtime_diff.py` 已消费 `domain_state_*.jsonl`（对拍 + 单侧 `state` 报告），
> `wf_runtime_run.py` 新增 `state_checkpoint` op（按各探针源码的实际控制文件写，`--dry-run` 可看计划）。
> 真机触发/落盘/ack 时序仍**未实跑**，见 §6 待实跑核对项。
> 会话449 追加：`wf_runtime_run.py` 对 replica 默认启用 **PlayerPrefs 注册表（HKCU）自动备份/还原/校验**（`--no-registry-restore` 仅调试关闭；oracle 不碰；dry-run 不读写注册表）。工具只在临时测试键 `_wf_selftest_<pid>` 上做了纯 Python 自测（13/13），**真实 Player 运行并经 runner 还原**由主对话实跑验收；详见 §1「replica 的 PlayerPrefs 注册表保护」。

## 文件

- `Unity/工具/wf_runtime_run.py` — 剧本运行器：真鼠标/键盘（复用 `wf_click.py`）+ 控制文件 + 进程/DLL 安全包装。
- `Unity/工具/wf_runtime_diff.py` — 状态快照 + watch 时序 + 领域状态（`domain_state_*.jsonl`）对拍/单侧报告，输出 Markdown + JSON。
- `Unity/工具/wf_pixdiff.py` — 同分辨率截图逐像素/mask/热图/可选 SSIM。
- `wf_runtime/scenarios/**` — 未校准模板场景（`calibrated:false`，runner 拒绝实跑，只能 `--dry-run`）。
- `wf_runtime/specs/default.tolerances.json` — 默认阈值示例，`--spec` 可传自己的（领域状态阈值有内置默认，见 §2 领域状态；spec 可另加 `state_tolerances/state_ignore/state_overrides`）。

旧 `wf_shell_run.py` / `wf_shell_diff.py` / `wf-shell-trace/1` 没动。

## 1. 剧本运行器 `wf_runtime_run.py`

```bash
# 只规划，不探测进程/端口、不写文件、不启动任何东西
python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side both \
  --scenario D:/4/Unity/工具/wf_runtime/scenarios/d3/settings.tabs.json \
  --out-root D:/4/_tmp_view/runtime_probe/d3/settings --run-name s001 --dry-run

# 复刻 Player（实际运行时）
python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side replica \
  --scenario <已校准场景.json> --out-root <evidence-root> --run-name s001

# 原版（必须显式给或自动找到 RuntimeOracle/ShellRuntime 归档诊断 DLL）
python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side oracle \
  --scenario <已校准场景.json> --out-root <evidence-root> --run-name s001 \
  --probe-dll <WfOfflineProbe.RuntimeOracle...dll>

# 顺序各起一次新进程：先 oracle 后 replica；完成后只打印 diff_hint，不自动跑 diff
python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side both ... --probe-dll <...dll>
```

常用选项：`--exe`（仅单侧）、`--oracle-exe`、`--replica-exe`、`--hwnd 0x...`（锁游戏窗）、
`--ready-sec`（窗口就绪后稳定等待，默认 22 s）、`--window-timeout-sec`（默认 90）、
`--server-ready-sec`（默认 20）、`--oracle-ready any|log|ping`（默认 any）、`--oracle-ready-regex`
（默认匹配 `[WFP][SHELL-RUNTIME]`，当前 oracle 探针会打 `[WFP][SHELL-RUNTIME] patch=none installed=True ...`）。

### 场景 JSON

必填 `id,version,domain,steps`；可选 `description,locale,calibrated,targets,env`。`steps` 每步 `op`：

| op | 参数 |
| --- | --- |
| `wait_ms`（别名 `wait`） | `ms` |
| `wait_until_trace` | `kind` / `marker` / `name` / `group` / `match` 至少一项；`timeout_ms` 默认 15000，`poll_ms` 默认 50 |
| `marker` | `name` |
| `snapshot` | `name`；可选 `targets,max_nodes,max_depth` |
| `shot` | `name` → `<run>/shots/<name>.png`，调用 `wf_click.py shot <out> <hwnd>` |
| `watch_begin` | `name`；透传 `targets,props,max_ms`（兼容 `ms`）及 `max_frames,end_on,every_frame,max_nodes,max_depth,max_result_nodes` |
| `watch_end` | `name` 可省；可透传 `targets,props,max_ms` |
| `send_control` | 内联或 `raw`/`control` 对象的原始控制指令（`cmd` 必须 marker/snapshot/watch_begin/watch_end/stop）；runner 只补 `seq` |
| `state_checkpoint` | `name`（必填，strip 后 1..120 字、单行）；可选 `domain`（默认 `account`；`account/collection/social/shop`，别名 `collection_deck_reward`）；可选 `wait_ack_ms`（默认 1500，0=不等）→ 见下「领域状态检查点」 |
| `move` | `xy` |
| `click` / `click_xy` | `xy`；`button` 默认 left；`times`/`count` 默认 1 |
| `down` / `up` | `button` 默认 left；可选 `xy`（先真 move 到该点，move 也单独记 inputs） |
| `drag` | `xy` 起点、`xy2` 或 `to` 终点；`hold_ms` 默认 0，`step_ms` 默认 12 |
| `wheel` | `xy`；`notches` 默认 1（正=向上） |
| `key` | `key`（如 `esc`、`ctrl+s`、`w:200`），传给 `wf_click.py key` |
| `wait_window` | `timeout_ms` 可选；等游戏窗口可定位 |

- **坐标**：`xy` / `xy2` 是目标窗口**客户区相对像素**，整数。runner 每次输入前 `wf_click.py win 0x<hwnd>` 置前，
  再从 `wf_click.py box` 取客户区左上换算屏幕绝对坐标；不是拿 `GetWindowRect` 的带边框矩形硬算。
  原版同 PID 的 `MelonLoader ... - Warpforge 1.35.0` 控制台按标题（melonloader/console）排除；
  优先自有 PID、纯标题 `Warpforge`、较大窗口。`--hwnd` 可强锁。
- **按端覆写**：任意 step 字段 `foo_by_side: {"oracle": ..., "replica": ...}` → 命中端覆盖 `foo`。顶层同样支持
  `targets_by_side` / `env_by_side`。例：`xy_by_side`、`targets_by_side`、`props_by_side`。
- **targets 形状要对齐当前探针**（已读两份 `ShellRuntime*Probe.cs`）：
  - oracle `ShellRuntimeOracleProbe` 的 `targets[]` 要**对象**：`{"key":"逻辑键","path":"...","name":"...","mode":"node|subtree"}`，
    还支持 `nameContains,ignoreCase,textContains,max,first,...`；只给字符串会被判 `bad_target`。
  - replica `ShellRuntimeProbe` 接受注册键字符串或 `{"key":...,"path":...,"name":...,"type":"Label|ImageQuad|...","match":"exact|contains"}`。
  - 当前两份探针没有预注册业务语义键；所以模板用 `targets_by_side` 给两端原生选择器。**两端 `key` 必须同字**，diff 按它对齐。
- **控制指令**：runner 追加写 `<run>/control.jsonl`（每行含 `seq,cmd,name`）。`snapshot` / `watch_begin` 自动带场景顶层
  `targets`（步骤显式 targets 优先）；`watch_begin` 带 `props,max_ms`。实际两端探针都是增量读这同一文件。
- **输入日志**：每次真实输入**注入前**写 `<run>/inputs.jsonl`：`op,rel,screen,hwnd,utc_ms,marker,side,...`；drag 另记 `rel2/screen2`。
  `marker` 记录当前最近一次 marker 名（可能是 null）。
- **领域状态检查点 `state_checkpoint`**（会话447）：向只读领域状态探针发「现在采一份具名 state」的请求。**不发真实输入、不写存档**，只写 `<run>/` 下的旁路控制文件（run 目录每次新建）。各域按探针 `.cs` 源码实际协议映射（不改探针）：

  | `domain` | 探针 | 写哪里 | 实际写入 | 探针落盘 | 确认（`wait_ack_ms`） |
  | --- | --- | --- | --- | --- | --- |
  | `account`（缺省） | `AccountSettingsStateProbe` | `<run>/account_control.jsonl`（每域独立 `seq`，从 1 单调） | `{"seq":N,"cmd":"state","name":"<名>"}` 追加一行 | `domain_state_account.jsonl` `kind:state name=<名>` + `kind:ack cmd:state seq:N ok:true name:<名>` | 等新落盘的 `ack`（`seq+name+cmd` 对上），`confirm.via="ack"` |
  | `collection`（别名 `collection_deck_reward`） | `CollectionDeckPersistenceStateProbe` | `<run>/collection_control.jsonl`（每域独立 `seq`） | 同上 | `domain_state_collection.jsonl` `kind:state reason=transition name=<名>`（无 ack；探针不读 seq） | 等新落盘的 `state` 行 `name==<名>`，`via="state_row"` |
  | `social` | `SocialRuntimeStateProbe` | `<run>/state_request.txt`（不写 control.jsonl） | **整文件覆盖**为单行 `"<名>" + (N-1) 个尾随空格 + LF`（N=本域第 N 次；探针按文件原文变化触发、trim 后仍是同名，所以重复同名也能再触发） | `domain_state_social.jsonl` `kind:state reason=request:<名>` | 等新落盘的 `state` 行 `reason=="request:"+<名>`，`via="state_row"` |
  | `shop` | `ShopEconomyStateProbe` | 共享 `<run>/control.jsonl`（占 runner 共享 `seq`） | `{"seq":N,"cmd":"marker","name":"<名>"}`（等价于一条 `marker`） | `domain_state_shop.jsonl` `kind:state why=marker marker=<名>` | 不等（`confirm:null`）。⚠️ 副作用：`runtime_trace.jsonl` 也会记同名 marker，social 也旁听 |
  | `mainmenu` | `MainMenuRuntimeStateProbe` | — | **不支持**：无控制文件/手动触发（逐帧变化+1000ms 心跳自动写）；场景校验阶段直接 `ScenarioError`（退出 2） | `domain_state_mainmenu.jsonl`（只能等自动行） | — |

  - `wait_ack_ms` 超时（如原版端还没装该探针）**不抛错**：`confirm.received=false` 如实记录后继续；探针稍慢可用 `wait_ms` 再等。account 的 ack 正常应很快；collection/social 的 `via="state_row"` 是 runner 读新追加行确认，不是探针 ack。
  - 每次检查点写 `<run>/inputs.jsonl` 一条 `op:"state_checkpoint"`（`domain/channel/mode/control_file/state_file/seq/name/written/written_utc_ms/utc_ms/confirm/elapsed_ms`，shop 另含 `cmd:"marker"`、`shared_control:true`），并进 `run_meta.state_controls` 与 `state_checkpoints_sent`。**不占共享 `control.jsonl` 的 seq**（shop 除外），不改变现有 `marker/snapshot/watch_*/send_control` 行为。
  - `--dry-run` 的计划每个 run 多一个 `state_controls` 列表（`step_index/domain/channel/mode/control_file/state_file/seq/line|content/wait_ack_ms/target_path/confirm`），与实跑共用 `build_control_plan()`；示例模板 `wf_runtime/scenarios/account/state_checkpoint.example.json`（`calibrated:false`，占位坐标，仅 `--dry-run`/校准）。
  - runner 已把 `WF_RUNTIME_DIR` 指到 `<out-root>/<run>/`（oracle/replica 都是，`build_plan` 里覆盖场景 env）；探针写 `<WF_RUNTIME_DIR>/domain_state_*.jsonl` 正好落在 run 目录，diff 自动发现。未新增任何写真实存档的行为。

  ```json
  {"op":"marker","name":"settings_open"},
  {"op":"state_checkpoint","name":"settings_open"},
  {"op":"state_checkpoint","name":"after_toggle_audio","domain":"account","wait_ack_ms":1500},
  {"op":"state_checkpoint","name":"social_open","domain":"social"},
  {"op":"state_checkpoint","name":"shop_packs","domain":"shop"},
  {"op":"state_checkpoint","name":"collection_open","domain":"collection"}
  ```

- **未校准模板闸**：`calibrated:false` 时非 `--dry-run` 直接退出 2，不会预检/启动/写盘。校准坐标与选择器后改 true 或删字段。

### 运行目录与元数据

`<out-root>/<run-name或UTC时间戳>_<side>_runN/`，N 自增，`os.makedirs(exist_ok=False)` 原子占位，不覆盖旧 run。
含 `run_meta.json`、`control.jsonl`、`inputs.jsonl`、探针写的 `runtime_trace.jsonl`/`snapshots/`/`domain_state_*.jsonl`、`shots/`、`server.log`（oracle）、
`player.log`/`watch.log`（replica）、oracle `backup/WfOfflineProbe.live_before.dll`、replica `backup/playerprefs_before.reg`（仅原键存在时）与 `backup/playerprefs_before.json`（始终写，见注册表保护）。

`run_meta.json` 记 side、scenario id/version/domain/path/sha256、UTC 起止/耗时、environment_tags、命令 argv/cwd/仅覆盖的 env（不落整份环境）、
窗口 hwnd/pid/rect/客户区、ready 依据、逐步耗时/结果、trace 行数/大小/kinds、inputs/controls 数、清理结果、DLL md5 前后与恢复核对、error；
replica 另有 **`registry_backup`**（PlayerPrefs 注册表备份/还原核对，见下）、`state_checkpoints_sent/state_controls`（会话447）。
oracle 的 tags = `["offline_mod","fake_server"]`；replica = `["replica_player"]`（场景 env 覆盖时加 `scenario_env_override`）。
两端 env 都带 `WF_RUNTIME_DIR/WF_RUNTIME_SCENARIO/WF_RUNTIME_DOMAIN`；replica 另带 `-wfscene Shell -wfwatch -wfwatchfile ... -logFile ...`，
oracle 另带 `WF_OFFLINE_REDIRECT/STUBS/STEPPROBE/XFORM/FINISH/DISCLAIMER_MODE`。

### oracle 安全包装（实际运行路径；本轮未执行）

1. 预检：`--probe-dll` 必须存在且 md5 不等于生产归档；检查 `tasklist` 无 `warpforge*`/`melonloader*` 进程，
   `127.0.0.1:8765` 与 AgentBridge `:8767` 未被占用；任一不满足拒绝启动，不写 DLL。
2. 备份当前 `E:/warpforge/game/Mods/WfOfflineProbe.dll` 到 run/backup 并核对 md5；拷入指定诊断 DLL 并核对 md5。
3. 起 `[sys.executable,"-I","-X","utf8","server.py","--strict"]`，cwd `E:/warpforge/05_工具/server`，stdout/stderr → `server.log`，
   只等自己这个进程的 8765 监听；不按镜像名杀服务端。
4. 起 `E:/warpforge/game/Warpforge.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900`，cwd game；env 清 `ELECTRON_RUN_AS_NODE`。
5. **finally**：先 `taskkill /PID <own> /T /F` 只杀自己起的游戏/服务端进程树，关闭日志；只要碰过 DLL（`dll_touched`），
   不论成功/异常/中断都从生产归档 `_tmp_view/shell_probe/tools/WfOfflineProbe.bin.production.ba01b6e9.dll`（可 `--prod-dll`）写回，
   重试规避文件锁，核对 `prod_archive md5 == game/Mods live md5 == 预检记录的生产 md5`；`game_b` 只读 md5 前后比对、永不写入。
   预检失败/备份失败未碰 DLL 时不会去写 live。恢复失败会追加到 `cleanup.errors` 并使退出非零。
6. 不修改 bin/game_b/探针/存档；不按镜像名结束不是自己启动的进程。

默认诊断 DLL 发现规则：在 `D:/4/_tmp_view/shell_probe/tools/WfOfflineProbe*.dll` 里取文件名含 `runtime/shellruntime/shelltrace`
或 `.oracle.`/`.bin.oracle` 的归档，排除 `production` 与旧 D2 归档 `WfOfflineProbe.ShellOracle.55b85871.dll`；多份取最新 mtime。
产线归档命名不同时请显式 `--probe-dll`，`--dry-run` 会显示 `probe_dll:null` 与查找说明。

### replica 路径

启 `D:/4/_tmp_view/player/WarpforgePlayer.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -wfscene Shell -wfwatch -wfwatchfile <run>/watch.log -logFile <run>/player.log`，
cwd player；env 继承、清 `ELECTRON_RUN_AS_NODE`，加 runtime 三变量与场景 `env`（状态变更场景用来传隔离档 override；runner 不清/不删真实存档）。
预检已有 `WarpforgePlayer*/WarpforgeReplica*` 进程或 `WarpforgeReplica` 窗口则拒绝并发；finally `taskkill /PID <own> /T /F`。

### replica 的 PlayerPrefs 注册表保护（会话449；默认开，仅 replica）

为什么需要：`WF_REPLICA_SAVE_ROOT`/存档 override 只隔离**文件型**存档；Unity Windows 独立版 `PlayerPrefs` 落**真实注册表** `HKCU\Software\QJHWarpforge\WarpforgeReplica`（companyName `QJHWarpforge` / productName `WarpforgeReplica`；64 位视图 `KEY_WOW64_64KEY`）。会话448 真点设置开关曾新建 `SuperSampling_h1945233671` 污染真实复刻偏好，只能手工 `reg delete` 恢复；现在 runner 自动兜住运行前/后。

- **默认启用范围**：`--side replica` 与 `--side both` 的 replica run。**oracle 完全不碰**（计划里 `registry.enabled=false`，oracle 分支无任何注册表读写）。`--no-registry-restore` 默认 false；仅调试用，显式关闭后不备份不还原（改动保留，stderr 打 `DISABLED` 警告）。
- **只保护「运行后恢复」，不重定向读取**：运行期间游戏与只读探针（如 `AccountSettingsStateProbe` 的 `prefsRaw.MusicVolume`）读到的仍是真实 `HKCU` 值；隔离只保证 run 结束后注册表回到运行前原样，**不是**把读也改到副本。因此运行中不要并发别的会写该键的程序；读到的 PlayerPrefs 值仍是真实基线/运行中被产品写入的值。
- **时序**：replica 分支 `preflight_replica` 成功之后、`runner.update_meta()` 落盘之后、`launch_replica()`（Popen Player）**之前**备份；`finally` 先 `runner.cleanup()` 杀游戏进程树，再还原/回读校验，然后写最终 `run_meta.json`。备份失败即 `RuntimeFailure` **拒绝启动 replica**（`launch_replica` 不会被调用），不假装有备份。
- **备份产物**（`<run>/backup/`）：
  - `playerprefs_before.reg`：整键 `%SystemRoot%\System32\reg.exe export "HKCU\Software\QJHWarpforge\WarpforgeReplica" <run>\backup\playerprefs_before.reg /y`（Python subprocess 参数列表，不经过 Git Bash 的 `/y` 路径转换）。UTF-16LE BOM + `Windows Registry Editor Version 5.00` 头；meta 记 `bytes/sha256`。
  - `playerprefs_before.json`：只读快照（winreg 64 位视图递归枚举）：`schema=wf-playerprefs-backup/1`、`exists`、`values[]`（name/type/type_name/规范 data/data_md5，支持 REG_SZ/EXPAND_SZ/BINARY/DWORD/QWORD/MULTI_SZ/默认值）、`subkeys{}`、`value_count/value_names/types/subkey_count/digest_md5/digest_sha256`。
- **键不存在**：先 `winreg.OpenKey` 只读探测；不存在 → `existed=false`，**不创建键、不调用 export、不产生假 `.reg`**，只写 `playerprefs_before.json`（`exists=false,values=[]`）；`export_ok:null, export_skipped:true, backup_ok:true, backup_file:null, sha256:null, bytes:0`。
- **还原告别**：
  - `existed=true`：先校验 `.reg` 存在、sha256 与备份时一致、文件头有效，并校验 snapshot 与 meta 摘要一致；任一不符**不删当前键**直接失败（避免拿坏备份毁现场）。通过后**递归删除整键**（含运行期新增子键）→ `reg.exe import <备份.reg>` → 用 winreg 重新枚举并逐值/类型/数据/子键/摘要与原快照比较，必须完全一致（备份时的 session id/玩家偏好原值回来，运行期新增的 `SuperSampling_*`、新 session 值消失）。
  - `existed=false`：**递归删除整键**（运行期 Unity 新建的键、session id、`SuperSampling_*`、子键全部删）→ 回读确认键不存在。幂等：键已不存在仍 ok。
- **失败行为**：备份失败 → 拒绝启动 replica，run 失败非零，`registry_backup.backup_ok=false/error`，`restore.attempted=false(backup_failed_or_player_not_launched)`。还原/校验失败 → 每轮先校验备份完整性再重试 `delete→import→verify`（默认 `REG_RESTORE_RETRIES=3`）；仍失败则 `registry_backup.restore.ok=false,verified=false,error,attempts[]`，追加 `cleanup.errors: "PlayerPrefs registry restore/verify failed: …"`，stderr 打 `WARNING …`，`run_meta.ok=false/status="error"`，`run_side` 抛 `RuntimeFailure`（CLI rc 非零）——**绝不静默**。此时 `<run>/backup/playerprefs_before.reg` 仍保留可人工恢复；`existed=false` 的失败现场也可由 `restore` 记录/重跑清理。
- **`run_meta.registry_backup`**（仅 replica）：`enabled,key,subkey,hive,view,enabled_for_side,oracle_touched,backup_before_launch,backup_dir,planned_backup_file,planned_snapshot_file,backup_file,snapshot_file,snapshot_sha256,existed,export_ok,export_skipped,export_skip_reason,export_rc,export_output,backup_ok,sha256,bytes,value_count,value_names,types,subkey_count,values_md5,values_sha256,started_utc,done_utc,error,restore{attempted,ok,verified,method,existed,error,attempts[],retries_used,after_exists,after_value_count,after_values_md5,matches_backup,backup_sha256_checked,snapshot_digest_checked,differences[],elapsed_ms,...}`。`restore.method` = `delete_key_tree+reg_import`（existed=true）/`delete_key_tree`（existed=false）；disabled 时 `enabled=false,disabled_by="--no-registry-restore",restore.attempted=false,ok=null`。
- **摘要行（stderr）**：备份 `[wf_runtime_run] replica PlayerPrefs registry backup: key=… existed=True values=26 types=… backup=… sha256=…`（或 `existed=False … export_skipped=True snapshot=…`）；还原 `[wf_runtime_run] replica PlayerPrefs registry restore: ok=True verified=True existed=True method=… after_exists=True values=… values_md5=… attempts=1 error=None`；失败 `[wf_runtime_run] WARNING replica PlayerPrefs registry restore/verify failed: …`；关闭 `… WARNING replica PlayerPrefs registry protect DISABLED by --no-registry-restore …`。
- **dry-run**：只读场景/规划，不读写注册表、不建 run 目录；plan 每个 run 有 `registry`：oracle `{enabled:false,reason}`；replica `{enabled:true,key,view,backup_dir,backup_file,snapshot_file,backup_before_launch:true,restore_in_finally_after_game_killed:true,if_present,if_absent,on_backup_failure,on_restore_failure,reads_redirected:false,note}`（带 `--no-registry-restore` 时 `enabled:false,disabled_by,disabled_note`）。
- **安全护栏**：还原/删除只接受 `HKCU\Software\QJHWarpforge\` 前缀下的键（真实 `…\WarpforgeReplica` 或自测 `…\_wf_selftest_<pid>`），其他路径 `ValueError`/`restore ok=false`；还原前先校验备份完整性；oracle 不读写。

## 2. 对拍器 `wf_runtime_diff.py`

```bash
python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py summarize <run_dir|runtime_trace.jsonl> [--json out.json]
python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py compare <oracle_run_dir> <replica_run_dir> \
  --out diff.md --json diff.json [--spec tolerances.json] [--fail-on-diff] [--ignore-domain-state]
python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py state <run_dir|domain_state_account.jsonl> \
  [--out state.md] [--json state.json] [--domain account]
python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py selftest
```

- 输入 trace 必须 `meta.schema == wf-runtime-trace/1`；compare 校验第一输入 side=oracle、第二 side=replica，scenario 相同、version/domain 若都有则相同；
  `run_meta.json` 存在时只做交叉校验。`compare` 默认写出报告即退出 0；`--fail-on-diff` 非 EQUAL → 1；输入/spec 错 → 2。
- **状态**：`snapshot_ref` 按 name（重名加 `#occ`）对齐 → 节点按 key 对齐 → 字段递归叶子逐项判定。
  缺 snapshot 文件/节点/字段/额外节点 / unresolved 节点 / trace `error` 行 / `truncated:true` / 值写 `unavailable*` 都单列，不吞。
  `counts` = `equal,diff,missing_oracle,missing_replica,unresolved,ignored`。
  - `diff`：共有字段/数值超差。
  - `missing_replica`：oracle 有、replica 缺（缺节点/字段/序列）。
  - `missing_oracle`：replica 多出（额外节点规则 `DIFF_NODE_EXTRA`、额外字段）。
  - `unresolved`：未决/不可采/读取错误，不当作通过；`verdict` 优先级 DIFF > UNRESOLVED > EQUAL。
  - `ignored`：规范节点默认 `path,kind,extra`（端特异元数据）；可用 `spec.ignore` 追加，不能静默忽略近似。
- **阈值默认**：rect/textBounds/margin/preferred/anchored/sizeDelta 等 px `±0.05`；fontSize/min/max `±0.05`；alpha 字段与颜色 alpha 通道 `±0.002`；
  颜色 RGB `±1/255`；材质其它 float `±1/255`；其它未知 float `±0.001`。renderQueue/排序/字符计数等整数严格相等。
  `test.raw`/`plain`/fontStyle/alignment 等字符串逐字；材质名字段归一化末尾 ` (Instance)`；`spec.allow_material_alias` 不默认启用。
- **spec JSON**：

```json
{
  "tolerances": {"rect": 0.1, "color": 0.01, "material": 0.005, "alpha": 0.002, "font_size": 0.05, "float": 0.001},
  "timing": {"crossing_ms": 16.7},
  "overrides": [
    {"path": "mat._OutlineWidth", "tol": 0.01},
    {"path": "visible_raw.rect", "tol": 0.2}
  ],
  "ignore": ["extra.rawProbeNote"],
  "allow_material_alias": {"image.material": [["UI/Default", "Known/Equivalent Material"]]}
}
```

  `path` 支持相对节点的叶子前缀（`mat._OutlineWidth`、`visible_raw.rect`）或 `*`/`?` glob；overrides 先匹配先用；`allow_material_alias` 也可写列表
  `[{"path":"font.asset","oracle":"原版名","replica":"复刻名"}]`。阈值变更要随报告留档（diff.json 存 spec sha256 与生效值）。
- **当前真实探针 raw-rich 适配（只读投影）**：设计 §3.3 的规范嵌套形态走原样递归；真实探针输出更原始，diff 自动识别 `schema=wf-runtime-trace/1` 的 snapshot 并投影到公共字段，避免把字段命名/组件组织差异误报：
  - **截至 2026-12-26 23:02，oracle 探针已更新为与 replica 同构输出**：节点带 `components[]`（TMP_Text/Image/RawImage/Graphic/CanvasGroup/Selectable/Renderer 组件对象，字段名与复刻 Capture* 对齐）+ 同名 `visible_raw(effectiveAlpha…)` + `screenRect`；此时两端走同一投影路径（selftest `compat-oracle-adapter`）。
  - 仅当遇到旧版 oracle 扁平节点（无 dict components；`fontInfo`/`image`/`rect` 顶置）时才走 oracle 旧适配分支（selftest `raw-rich-adapter`）。两套分支都保留，探针若继续调整字段需同步维护适配器。
  - `visible_raw`: activeSelf, activeInHierarchy, graphicEnabled, cgAlphaSelf, effectiveAlpha, renderQueue, rect。两端 `screenRect` 是 Unity 屏幕像素底左；用该端 snapshot `screen.height` 翻成顶左 `[x, H-(y+h), w,h]`。旧 oracle `rect` 已是顶左就直接取。effectiveAlpha 以探针同名派生值为准（新 oracle 与 replica 都直接给 `visible_raw.effectiveAlpha`；旧 oracle 才由 `cgAlphaProduct*colorAlpha` 推）。alpha 口径见各端 meta.alphaRule；有差回探针解释，不放大阈值掩盖。
  - `text`（oracle TMP_Text/Graphic ↔ replica Label/TMP_Text）：raw, plain, fontStyle, fontSize, min, max, alignment, margin（TMP_Text 用 `margin` ↔ Label 用 `marginRaw`）, color。`characterCount/textBounds/lineCount/wordCount/fontSizeBase` 等引擎内部或可读性不同的原始量不进公共叶子。
  - `font`: asset, sharedMaterial, runtimeMaterial, material(有效材质名), shader；`mat`: `_FaceColor,_OutlineColor,_UnderlayColor,_GlowColor,_OutlineWidth,_FaceDilate,_GradientScale,_ScaleRatioA/B/C,_OutlineSoftness`。CaptureMaterial 里 `_FaceColor2/_Color` 等额外属性和 name/baseName/instance 元数据不进公共 mat 叶子。
  - `image`: UGUI Image↔Image 比 sprite,texture(spriteTexture),tint(color),material.name,shader,type(imageType),ppuMultiplier(pixelsPerUnitMultiplier),preserveAspect；oracle UGUI Image ↔ replica 自绘 ImageQuad/Graphic 时仅比两端都有语义的 texture,tint,material,shader（不硬比 sprite/type）。RawImage 同理只比公共渲染字段。
  - `selection`: interactable、blocksRaycasts（CaptureSelectable/CaptureCanvasGroup 两端都能读）。当前两端兼容组件都未采 `Toggle.isOn`，所以真实 raw-rich 路径暂不比 isOn；规范节点或后续探针补采后可按 `selection.isOn` 比。端特异的 layer/siblingIndex/instanceId/color32/完整 components 数组等不入判据。
  - 这些合成夹具是**按探针源码同形手写**，不等于真实运行样本；实采后若探针字段再变要回归两个 adapter selftest。
- **watch 时序**：`sample` 按 `(group,target,prop)` 聚合；props 支持嵌套数值数组展开（如 tint→tint[0..3]），字符串/布尔/不可用 null 跳过（当前不做事件/文本时序）。
  游戏时钟基准 = 同名 marker（watch_begin 两端都写 marker name=group）的 app_time_s；缺 marker 时两端都回退首 sample 并注明，只有一侧有时标未决。
  每个序列算 min/max/first/last/range、10/50/90% 首达时刻相对 marker（ms）、末次变化收尾参考；曲线在相对游戏时钟上分段线性插值取最大残差。
  判定：数值 stats/曲线残差超过该属性值容差，或 crossings 最大差 > `timing.crossing_ms`（默认 16.7ms ≈ 60fps 一帧）→ diff；
  看齐的过渡一方有 crossing 另一方没有 → diff；无完整 app_time_s/单侧 marker → value 可判但时间未决→ unresolved。**墙钟 t_ms 只列 first/last/span 观测，不判设计参数。**
  通用数值序列，不把所有属性硬套 OutQuad；D2 专用回归仍用旧 `wf_shell_diff.py`。跨端 local x/y 单位可能不同（如 UGUI 设计 px vs replica 世界单位），
  scenario 优先选同量纲属性（alpha/scaleY/fontPx 等）；确需换算时在报告里注明并扩展 spec，别把量纲差当通过。
- 输出：Markdown 按 snapshot 分组表（节点/字段/oracle/replica/差/容差/判定/规则），watch 表（范围/最大差/最大时序差/crossings），
  未决错误表，阈值表；JSON 含 inputs trace md5、counts、全部 state_entries/watch_entries、nodes 摘要、spec。数值 `diff=oracle-replica`，字符串差为 null。
- `summarize`：schema、md5、counts_by_kind、markers、snapshot ref/文件/节点数、watch 组/目标/属性/app 范围、group_done、events、errors；另含 `domain_state`（见下）。
- 输出补充：Markdown 在「状态快照」与「watch 时序」之间新增 **`## 领域状态`** 节；JSON 顶层新增 **`domain_state`** 字段（`included_in_verdict/present/status/single_sided/domains/entries`）；领域状态的条目同时进顶层 `entries`/`counts`/`verdict`（除非显式 `--ignore-domain-state`）。

### 领域状态 `domain_state_*.jsonl`（会话447 新增；通用消费，不写死 account）

- **发现**：对拍/摘要自动扫描 run 目录下的 `domain_state_*.jsonl`（通道名 = 文件名后缀 `domain_state_<通道>.jsonl`，如 `account/collection/social/shop/mainmenu`）。无此类文件的 run **行为与以前完全一致**（`domain_state.present=false`，MD 仅注明无证据）。单个文件也可直接喂 `state` 子命令。
- **实际探针形态不同，diff 按源码适配（不是一套假想 schema）**：

  | 通道/文件 | schema | kind | 检查点名怎么取 | 负载取哪 | 备注 |
  | --- | --- | --- | --- | --- | --- |
  | `account` `domain_state_account.jsonl` | `wf-domain-state/1` | meta/state/error/ack | 显式 `name` | `state{}` | `unavailable{路径:原因}` 单独计未决；时钟/`utc`/`t_ms`/`frame`/`seq` 不属负载 |
  | `collection` `domain_state_collection.jsonl` | `wf-domain-state/1` | meta/state/error/ack + deck_event/log…（计入 other） | 显式 `name`（空=自动采样无名） | 行顶层去掉簿记键 | 声明 `domain=collection_deck_reward`，通道仍按文件名 `collection`；`probe{}` 是探针内部计数（state_count/logs_hooked…）不入判据；**真实 state 行顶层 `probe` 是对象**（覆盖了同名 ProbeName 串）→ `probes[]` 只收 meta/log 等行的字符串 ProbeName，dict 不入列表（否则 `",".join(probes)` 崩）；10 个语义节 windows/collection/card_detail/deck_editor/card_progress/wallet/daily/forge/campaign/storage（未打开页时 collection/card_detail/deck_editor 等真实值可为 `null`） |
  | `social` `domain_state_social.jsonl` | `wf-domain-state/1` | meta/marker/state/ack/error | `reason` 前缀 `request:<n>`/`marker:<n>`/`snapshot:<n>`/`watch_begin:<n>`/`watch_end:<n>` → `<n>`；`boot`/`periodic` 无名 | `data{}` | `state_hash/changed_sections/t_ms` 不入判据；`errors[]` 非空 → 该检查点 `STATE_SECTION_ERRORS` unresolved；`marker` 行只计 other |
  | `shop` `domain_state_shop.jsonl` | `wf-domain-state-shop/1` | state/error（无 meta、无 `domain` 字段） | `why∈{marker,snapshot}` 且 `marker` 非空 → `marker` 值；`boot/periodic/stop/quit` 无名 | 行顶层去掉簿记键 | `wallet/shop_pages/shop_vip/shop_price_book/ledger/inventory/counters/ui_windows/ui_shop/ui_hud/ui_info_popup/ui_open_window`；`errors[]`/`error_count` 非空 → unresolved |
  | `mainmenu` `domain_state_mainmenu.jsonl` | `wf-runtime-domain-state/1` | meta/state/error | **没有 name**（逐帧变化/心跳/transition 流，全部无名） | `state` 字段：真实自证落盘是**对象**；源码路径也可能输出 JSON 字符串 → 两种都接受（对象直接用、字符串解析） | 双端只有无名行 → `STATE_NO_NAMED_CHECKPOINTS` unresolved；不会因两端都无名而 EQUAL |

- **对齐**：同一通道内只把**具名检查点**按 `name` 对齐（oracle 顺序在前，replica 独有的随后）。
  - **重名**：某端同名出现 >1 次 → `STATE_DUPLICATE_NAME` **unresolved**，在 `domain_state.domains[ch].duplicates` 与 MD「重名检查点」单列，**不按出现次序猜配**。
  - **缺项**：oracle 有 replica 缺 → `missing_replica`（`STATE_CHECKPOINT_MISSING_REPLICA`）；replica 多 → `missing_oracle`（`STATE_CHECKPOINT_MISSING_ORACLE`）；`domain_state.domains[ch].missing`/MD「缺项检查点」单列。
  - **无名行**（boot/periodic/startup/heartbeat/transition 及 mainmenu 全部）：背景流采样，只计数（`unnamed_state_rows`、摘要样本）不配对。有具名检查点时它们不影响该域判定；**双端都没有任何具名行**时该域记 `unresolved`（`STATE_NO_NAMED_CHECKPOINTS`；若连 state 行都没有则 `STATE_NO_STATE_ROWS`），整体不可能 EQUAL。
- **负载递归叶子比较**（`compare_domain_payload`，键路径 `audio.mixerParams.VolumeMusic`、`offers[0].price`…）：
  - 浮点（任一侧是 float，含 int↔float 同值）：`|o-r| ≤ abs + rel×max(|o|,|r|)`，默认 **abs=1e-3、rel=1e-6**（`spec.state_tolerances:{"abs":..,"rel":..}` 可改；`spec.state_overrides:[{"path":"audio.music","abs":0.01,"rel":0.0}]`，`tol` 为 `abs` 别名，先匹配先用；`spec.state_ignore:[glob]` 显式忽略并计 `ignored`，默认不忽略任何路径）。规则 `STATE_NUMERIC_TOL`，条目带 `diff=o-r/tolerance(abs)/rel_tolerance/effective_tolerance`。
  - **整数**（两侧都是 JSON int）：严格相等 `STATE_INT_EXACT`（tol=0）。**布尔**严格 `STATE_BOOL_EXACT`。**字符串/枚举**逐字 `STATE_STRING_EXACT`。类型不一致（bool↔int、int↔str…）→ `diff`（`STATE_TYPE_MISMATCH`）。空对象 `{}`/空数组 `[]` 作为叶子严格比。
  - **NaN/Inf**（非有限浮点）→ `unresolved`（`STATE_NONFINITE`，值以字符串落 JSON）。
  - **null**：任一侧为 `null` → `unresolved`（`STATE_NULL_VALUE`），绝不算 equal/diff。
  - **unavailable**：`unavailable` 映射每个键一条 `unresolved`（`STATE_UNAVAILABLE`，带端别/原因）。与某键**精确同路径或其后代**的负载叶子由该条覆盖、不再重复计；`profile.avatar`/`profile.title` 这类「组名」不是 `avatarId`/`titleId` 的路径前缀，那些 null 兄弟会另行按 `STATE_NULL_VALUE` 计入未决（宁可多列，不放成 equal）。
  - **分区采集错误**：负载内 dict 带 `_error` 或 `error`（非空）→ 该路径子树 `unresolved`（`STATE_SECTION_ERROR`，条目含 oracle/replica 错误串）；state 行自带 `errors[]`/`error_count>0` → `STATE_SECTION_ERRORS` unresolved。**探针 `kind:"error"` 行** → `STATE_ERROR_ROW` unresolved（带端、seq、code、where、msg）。坏 JSON 行/非对象行/state 负载不可解析 → `STATE_PARSE_ERROR` unresolved；未知 `schema` → `STATE_SCHEMA_UNSUPPORTED` unresolved；`ack.ok=false` → `STATE_ACK_NOT_OK` unresolved；run 端的 `meta.side` 与期望端不符 → `STATE_META_SIDE_MISMATCH` unresolved。
  - 缺字段：oracle 有 replica 无 → `missing_replica`（`STATE_FIELD_MISSING_REPLICA`）；反之 `missing_oracle`（`STATE_FIELD_MISSING_ORACLE`）。双方负载皆空且无其它标记 → `STATE_EMPTY_PAYLOAD` unresolved。
- **单侧证据（关键口径）**：某通道只在**一端**有 `domain_state_<通道>.jsonl`（哪怕只有 meta/只有无名行）时：
  - 该域 `status=SINGLE_SIDED_REPLICA_ONLY`（只有 replica）/`SINGLE_SIDED_ORACLE_ONLY`（只有 oracle），`domain_state.status=single_sided`（有双端域又有单侧域则 `partial_single_sided`），`domain_state.single_sided[]` 记 `present_side/label/missing_verdict/named_checkpoints/state_rows/unnamed_state_rows`。
  - 产出：**域级一条 `state_domain`** + **每个具名检查点一条 `state_checkpoint`**，verdict 一律 `missing_oracle`（replica-only，即「单侧证据（replica-only L2） / missing_oracle」）或 `missing_replica`（oracle-only）。因此既有汇总规则 `missing_* → DIFF` 生效：**整体 verdict 不可能 EQUAL**，`--fail-on-diff` 退出 1，CLI 摘要也打印 `[domain_state] 单侧证据…`；MD 顶部有 ⚠️ 单侧证据行、按域两处写明「不得判 EQUAL」。注意这里的 DIFF 由缺失计数驱动（`counts.diff` 可仍为 0），不是值不一致。
  - 现状提示：复刻 Player 的五个探针都随 `WF_RUNTIME_DIR` 自动启用，而原版 `WfOfflineProbe` 目前还没有对等领域状态探针 → 真跑 replica 会落多份 `domain_state_*`。所以「oracle 无、replica 有」的对拍会得到上述单侧态（这是有意的，不静默通过）。只想要旧 UI 快照/watch 结论时，用**显式** `--ignore-domain-state`：报告与 JSON 仍列全部领域状态证据并标 `included_in_verdict:false`，但不计入 counts/verdict。
- **`state` 子命令（单侧报告入口）**：`wf_runtime_diff.py state <run_dir|domain_state_x.jsonl> [--out state.md] [--json state.json] [--domain account] [--side replica|oracle]`。只读**一端**，stdout 打印 Markdown，可选落盘；JSON schema `wf-runtime-domain-state-report/1`。固定 `verdict:"SINGLE_SIDED_EVIDENCE"`、`evidence:"replica-only L2（复刻 Player 运行期单侧证据）"`（或 oracle-only / 端别未知），**不做跨端比较、不是 PASS/EQUAL**。内容：每域 `counts{meta,state,error,ack,other_total,other}`、声明 domain/schema/probe、文件 md5、`checkpoints[]`（name/seq/name_source/reason/app_time_s/top_level_keys/leaf_count/unavailable/section_errors）、`top_level_keys{键:{count,types}}`、无名流样本、`errors[]`、`acks[]`、`parse_errors/schema_errors`。目录无 `domain_state_*.jsonl` 或 `--domain` 指定的域无证据 → 退出 2。`--side` 仅覆盖标注（默认取 `run_meta.json.side`，否则探针 meta 的 side）。
- **`summarize`**：结果多 `domain_state:{present,run_dir,domains:{<通道>:{files,file_md5,declared_domains,schemas,sides,probes,counts,state_rows,named_checkpoint_rows,unnamed_state_rows,checkpoints[],unnamed_states_sample[],top_level_keys,errors,acks,parse_errors,schema_errors}}}`；文本摘要多 `domain_state domains(N)` 段：每域 counts、顶层键×次数/类型、各具名检查点 `name=… seq=… reason=… app_time_s=… leaves=… keys=[…] unavailable=[…]`、无名行数与样本、error/parse 行。元数据列表 `declared_domains/schemas/sides/probes` 只收标量并统一为字符串（真实 collection state 的 `probe` 簿记对象被跳过，不会污染 `probes[]`）。
- JSON `domain_state.domains[ch]`：`domain/status/oracle/replica/checkpoints/duplicates/missing/single_sided/unnamed`；`oracle|replica` 为该端摘要；`checkpoints[]` 为对拍结果（name/status/oracle_seq/replica_seq/app_time_s/reason/top_keys/counts）。条目 `kind` ∈ `state_field / state_unavailable / state_section_error / state_error / state_parse_error / state_schema_error / state_meta / state_ack / state_domain / state_checkpoint`；叶子条目沿用 `oracle/replica/oracle_present/replica_present/diff/tolerance/tolerance_category/rule/verdict`。
- spec 新增（全部可选，默认不影响旧 snapshot/watch）：`state_tolerances:{abs,rel}`、`state_ignore:[glob]`、`state_overrides:[{path,abs?,rel?,tol?}]`；`diff.json.spec` 回显生效值。规则编号/单侧语义变了请同步 `selftest` 的 `domain-*` 夹具。

## 3. 截图对拍 `wf_pixdiff.py`

```bash
python -I -X utf8 D:/4/Unity/工具/wf_pixdiff.py diff <oracle.png> <replica.png> --out-dir <dir> \
  [--mask mask.json] [--ignore "x,y,w,h;x2,y2,w2,h2"] [--tol 8] [--ssim] [--grid 32] [--top 10] [--no-numpy] [--fail-on-diff]
python -I -X utf8 D:/4/Unity/工具/wf_pixdiff.py selftest
```

- Pillow 必需；numpy 可选（有则加速指标/瓦片用 numpy；没有或 `--no-numpy` 走纯 Pillow 指标/热图 + 纯 Python 积分图 SSIM 兜底）。
- **同分辨率硬校验**：不同宽高明确报错退出 2，不自动缩略/对齐。RGBA 载入；双方 alpha 都全 255 → 按 RGB 3 通道，否则按 RGBA 4 通道（含 alpha 差）。
- `--tol` 默认 8：任一比较通道绝对差 > tol 的像素计为超阈（每像素只计一次）；`over_threshold_pixels==0` → verdict EQUAL（阈值内微差仍如实报 mean/rmse/max）。
  `mean_abs_diff` = 所有评估像素×通道绝对差平均；`rmse` 同域；`max_diff` 单通道最大；`over_threshold_ratio` = 超阈/评估；
  `any_diff_pixels` 非零差像素；`psnr_db` rmse=0 时为无穷 → JSON null + `psnr_infinite:true`；`evaluated_pixels/ignored_pixels/total_pixels`。
- `mask.json`: `{"ignore_rects":[[left,top,width,height],...]}`；CLI `--ignore` 可重复，每串支持 `x,y,w,h`、分号分隔多矩形、或 4 的倍数整数、或 JSON 数组；越界裁剪，负宽高报错。
  所有指标在 mask 外（多矩形并集）统计；全图被 mask 覆盖则报错。
- 产物：`heatmap.png`（replica 底图暗化 30%，差异红色亮显，强度 `sqrt(clamp(max|Δ|/tol))` 饱和；tol=0 时按最大差归一；忽略区暗蓝）；
  `diff.json`（schema `wf-pixdiff/1`、指标、mask 裁剪结果、SSIM、top rectangles、artifact 路径）；`report.md`。
- `--ssim`：灰度（非不透明先合成白底；与纯 Python 兜底同口径：PIL 转 L 整数灰度），本地 7x7 均匀窗口积分图；
  **仅整个窗口都在 mask 外才计入平均**（窗口跨入忽略区就剔除）；无 numpy 时 >384 的图先双线性缩到最长边 384、mask 最近邻同步缩并在 JSON 标 `downscaled_to`。
  `value` 1.0=局部结构一致；若剔除后无有效窗口为 null 并注明。使用 `--no-numpy` 可自证两套后端一致。
- `top_diff_rects`：固定 `--grid` px 瓦片按每个评估像素最大通道差之和排序取前 `--top`，列 rect/总和/均值/最大值/超阈像素；纯 Pillow 兜底不计算瓦片（JSON `top_diff_rects_available:false`）。
- 默认生成报告即 0；`--fail-on-diff` 时 DIFF → 1；输入/尺寸/mask 错 → 2。像素差只定位与佐证，设计参数结论回探针。

## 4. 自测命令

```bash
python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py selftest
python -I -X utf8 D:/4/Unity/工具/wf_pixdiff.py selftest
# runner：--dry-run（不启动/不写盘）；旧模板 + 会话447 state_checkpoint 示例
python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side both --scenario D:/4/Unity/工具/wf_runtime/scenarios/d4/d4.profile.open.json --out-root D:/4/_tmp_view/runtime_probe/_dryrun --dry-run
python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side both --scenario D:/4/Unity/工具/wf_runtime/scenarios/account/state_checkpoint.example.json --out-root D:/4/_tmp_view/s447_tools/_dryrun_unused --run-name s447 --dry-run
# 会话449：注册表备份/还原自测（只操作临时测试键 HKCU\Software\QJHWarpforge\_wf_selftest_<pid>[_absent]，真实 WarpforgeReplica 只读前后比对；不启动游戏）
python -I -X utf8 D:/4/_tmp_view/s449_tools/registry_selftest.py > D:/4/_tmp_view/s449_tools/registry_selftest.txt
```

自测覆盖：diff 完全相同→EQUAL/diff0、容差内微差→equal、tint/outlineWidth/rect/text/material 变异→对应叶子 diff、漏节点→missing_replica、多节点→missing_oracle、watch +40ms→时序 diff、
材质 (Instance) 归一、显式 allow_material_alias 才放行、trace error→unresolved、整份 snapshot 缺失、spec override、旧 oracle 扁平节点与新版 oracle components 同构两套 raw-rich 适配（TMP_Text/Label/Image/ImageQuad）。
会话447 追加 `domain-*` 合成夹具（按探针源码字段同形手写，**非实采**）：双端 account 完全相同→EQUAL；浮点容差内（含 rel）→equal、超差→diff；字符串/布尔/整数严格；NaN/Inf、null、`unavailable`、负载 `_error`、探针 error 行→unresolved；
检查点缺项→missing_replica/missing_oracle；重名→unresolved 单列；仅一侧有（replica-only L2 / oracle-only）→不是 EQUAL、`--fail-on-diff` rc=1、`--ignore-domain-state` 才显式排除；`state` 子命令输出 `SINGLE_SIDED_EVIDENCE`；social/shop/collection/mainmenu 四种真实变体解析；无 domain_state 的旧夹具结果不变。
**真实产物裁剪回归 `domain-real-shape-selfproof1`**：取自会话447 主对话只读自证 run `_tmp_view/s447_probe/selfproof1_ro`（真实 replica 落盘；不进仓库大文件）：account 真 7 section/65 叶/`unavailable={profile.nameOverride}`/ack ok=true + collection state 顶层 `probe` 为对象（原 `state` 子命令 `TypeError: sequence item 1: expected str instance, dict found` 的触发形态）。覆盖 `state` CLI 出 md+json rc=0、`summarize` 文本、`render_markdown` 与自对比计数（account equal60/unresolved6，collection 无名行→1 unresolved，整体 UNRESOLVED）。
pixdiff 相同图→0 差/SSIM1、局部改色块→超阈计数精确等于块面积且热区/瓦片落块内、mask 覆盖后 0 差、阈值内微差默认 EQUAL(tol2 时 DIFF)、尺寸不一致报错、纯 Pillow 指标/纯 Python SSIM 与 numpy 一致、RGBA alpha 差。

## 5. 未运行 / 未覆盖边界

- 未启动游戏/假服务端/Unity；oracle 安全包装实际运行路径（DLL 替换/恢复、taskkill、日志就绪、wf_agent ping、窗口选择）只做了代码审查/纯函数与 `--dry-run`，**首次实跑仍须盯盘核对 run_meta 与 DLL md5 恢复**。
- 未在真实两端采过数据；`raw-rich` 适配按当前两份探针源码字段写成并用同形合成夹具自测，真实探针日后改名/结构调整需同步适配器。
- 模板场景的坐标与对象路径/名称是占位（`calibrated:false`），不是可直接运行的 UI 坐标；需按真实 1600×900 客户区与探针 tree 校准。
- 不覆盖：Android/联机输入；模糊/抗锯齿感知指标；跨分辨率配准；视频/动画中段截图（会扰帧）；OCR；事件/字符串 watch 时序；真实 Toggle.isOn（replica 当前未采）；原始文件之外的探针二进制校验签名（只核 md5）。
- 任何真实两端的通过/失败结论必须来自之后新的 run 目录及 md5，不能引用本 README 的合成自测当 L2/L4 证据。
- 会话447 的领域状态集成同样**没有实跑**：`state_checkpoint` 只做了 `--dry-run` 计划 + 纯 Python 假探针模拟（按源码协议写回执）；真实探针的落盘时延/字段、`account_control.jsonl` 的 ack 实际到达时刻、collection 的 control→Update 落盘、social `state_request.txt` 的原文变化触发、shop 共享 marker 的副作用、探针缺席时 `wait_ack_ms` 超时后的继续行为，都要等主对话首次实跑核对 `run_meta.state_controls`、`inputs.jsonl`、`domain_state_*.jsonl`。
- 领域状态适配按 2026-12-26 各 `.cs` 源码写死字段名（`name/reason/why/marker/state/data/unavailable/errors`）；探针日后改名/改结构需同步 `load_domain_state_file`/`extract_state_payload`/`derive_state_checkpoint_name` 与 `domain-variant-*` selftest。探针里已知的易变/环境相关字段（如 account `graphics.screenWidth/screenHeight/qualitySettingsLevel`、collection `probe.*` 已剥、shop `unity/is_editor` 已剥）若实跑噪声大，用 `spec.state_ignore/state_overrides` 显式列并留档，别默认放宽。
- oracle 目前没有对等领域状态探针；`domain_state_*` 多为 replica-only L2 证据。把它与 oracle 对拍（单侧 → missing_oracle/DIFF）或单独 `state` 报告是两种不同用途，别把单侧报告当 L4。
- 会话449 注册表保护：工具自测只覆盖临时测试键（`_wf_selftest_<pid>[_absent]`，含多类型值/子键/existed=false 新建整键/篡改备份 sha 拒绝/模拟 import 失败重试/模拟备份失败拒绝启动/--no-registry-restore/monkeypatch 的 run_side 编排，见 `_tmp_view/s449_tools/registry_selftest.txt` 13/13 PASS），**未在真实 `WarpforgeReplica` 键上执行任何写/删/还原，也未真实启动 Player 跑 runner**。真实 run 首次验证由主对话做：跑完应看到 run 目录 `backup/playerprefs_before.reg|json`、`run_meta.registry_backup.restore.ok/verified=true`，且真实键值集合/数据摘要（含 `unity_connect.session_id_*` 等 session id 与设置值）回到运行前基线、无 `SuperSampling_*` 残留。若 runner 进程被强杀/断电/系统崩溃，finally 不保证执行，真实键可能保留运行期修改；备份留在 run 目录，可用 `reg import <run>/backup/playerprefs_before.reg` 人工恢复（existed=true），existed=false 则手工 `reg delete` 该键。备份 `.reg/.json` 内含真实注册表值（包括 session id），属本地取证产物，勿发外部。

## 6. 会话447 待主对话实跑核对项

1. 校准一个 account 场景（复制 `scenarios/account/state_checkpoint.example.json` 改真坐标/`calibrated:true`），`--side replica` 单跑：看 `inputs.jsonl` 的 `op:"state_checkpoint"` 记录 `confirm.received=true, via:"ack"`，`domain_state_account.jsonl` 有 `name` 对应的 `kind:state`，`run_meta.state_checkpoints_sent` 正确；再跑 `wf_runtime_diff.py state <replica_run> --domain account` 出单侧 L2 报告。
2. 同场景 `--side oracle`：oracle 端无该探针时 `confirm.received=false` 且运行继续（默认等 1500ms/次），oracle run 目录不应出现 `domain_state_account.jsonl`；随后 `compare oracle_run replica_run --fail-on-diff` 应得 `missing_oracle` 单侧态（rc=1）。
3. collection/social/shop：实跑确认 `via:"state_row"`/共享 marker 与探针实际 `reason/why/marker` 字面量一致；若有差异先看 `domain_state_*.jsonl` 原文再改适配，不改探针。
4. 真实探针在 `domain_state_*.jsonl` 里可能有本 README/合成夹具没覆盖的 null/unavailable/errors 字段（尤其 account 未打开资料页时 `profile.*`、shop 未打开商店时 UI 节、collection 首次启动种子）；它们会按设计进 unresolved，需按场景预期用 `spec.state_ignore` 或修探针只读口径，而不是放宽到 equal。

## 7. 会话449 待主对话实跑核对项（replica PlayerPrefs 注册表保护）

1. 实跑前只读记录基线（`winreg` 64 位）`HKCU\Software\QJHWarpforge\WarpforgeReplica` 的 `values/类型/数据摘要`（含 `unity.player_sessionid_*`、`unity_connect.session_id/installation_id/mega_session_id`、`MusicVolume_*` 等），或直接用主对话已有的 `_tmp_view/s448_compare/reg_after_cleanup.reg` 对照。
2. `wf_runtime_run.py --side replica ...`（不带 `--no-registry-restore`）真跑一个会写 PlayerPrefs 的场景（如设置里切开关）。核对：
   - 启动前 stderr 有 `replica PlayerPrefs registry backup: … existed=True values=… backup=<run>/backup/playerprefs_before.reg sha256=…`；run 目录 `backup/playerprefs_before.reg`（UTF-16 BOM、sha256 与 meta 一致）与 `backup/playerprefs_before.json`（exists=true、value_names、摘要）存在；
   - 运行中注册表确实被产品写入（如出现 `SuperSampling_h1945233671` 或 session id 变化、MusicVolume 值变）——这是预期，探针读到的也是真实注册表值；
   - finally 后 stderr 有 `registry restore: ok=True verified=True existed=True method=delete_key_tree+reg_import …`；`run_meta.registry_backup.existed=true,backup_ok=true,export_ok=true,sha256=…,restore.ok=true,verified=true,matches_backup=true,after_values_md5==values_md5,cleanup.errors=[]`，`meta.ok/status` 正常；
   - 只读重读真实键：值集合/类型/数据/摘要与运行前基线完全一致（session id 这类被还原为备份时旧值；`SuperSampling_*` 等运行期新建值不存在）。
3. 若某个诊断 run 只读不写偏好，也应满足同样前后一致；若基线键本来不存在，`backup/playerprefs_before.reg` 不应生成，`existed=false`，跑完若 Unity 新建了整键应被递归删除且回读 `exists=false`。
4. 失败路径（仅调试/演练）：人为让 `reg import` 失败或改坏备份 sha 可见 `restore.ok=false`、`cleanup.errors` 非空、stderr WARNING、CLI 非零；不要用真实键做破坏性演练，工具自测已在 `_wf_selftest_<pid>` 覆盖。
5. oracle / dry-run 核对：oracle run 的 `run_meta` 应无 `registry_backup`、注册表不被 runner 读写；`--dry-run` 不应创建 run/backup、不应改变注册表摘要（plan 只列 `registry`）。
