# 运行时动态探针工具链（wf-runtime-trace/1）

会话 446 · 2026-12-26。对应设计：`Unity/资料/完全复刻/方案/运行时动态探针与对拍工具_设计方案_1226.md`。

> 状态：**工具已写好并做了纯 Python / 合成图自测；本轮没有启动游戏、假服务端或 Unity，也没有跑真实两端的动态验证。**
> 真实验证要等某个域复刻完成后另起一轮：原版新采 golden + 复刻 PlayerBuild 新采同场景 → diff/pixdiff。
> 合成自测与 `--dry-run` 结果只是工具自证，**不是运行期证据**。

## 文件

- `Unity/工具/wf_runtime_run.py` — 剧本运行器：真鼠标/键盘（复用 `wf_click.py`）+ 控制文件 + 进程/DLL 安全包装。
- `Unity/工具/wf_runtime_diff.py` — 状态快照 + watch 时序对拍，输出 Markdown + JSON。
- `Unity/工具/wf_pixdiff.py` — 同分辨率截图逐像素/mask/热图/可选 SSIM。
- `wf_runtime/scenarios/**` — 未校准模板场景（`calibrated:false`，runner 拒绝实跑，只能 `--dry-run`）。
- `wf_runtime/specs/default.tolerances.json` — 默认阈值示例，`--spec` 可传自己的。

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
- **未校准模板闸**：`calibrated:false` 时非 `--dry-run` 直接退出 2，不会预检/启动/写盘。校准坐标与选择器后改 true 或删字段。

### 运行目录与元数据

`<out-root>/<run-name或UTC时间戳>_<side>_runN/`，N 自增，`os.makedirs(exist_ok=False)` 原子占位，不覆盖旧 run。
含 `run_meta.json`、`control.jsonl`、`inputs.jsonl`、探针写的 `runtime_trace.jsonl`/`snapshots/`、`shots/`、`server.log`（oracle）、
`player.log`/`watch.log`（replica）、oracle `backup/WfOfflineProbe.live_before.dll`。

`run_meta.json` 记 side、scenario id/version/domain/path/sha256、UTC 起止/耗时、environment_tags、命令 argv/cwd/仅覆盖的 env（不落整份环境）、
窗口 hwnd/pid/rect/客户区、ready 依据、逐步耗时/结果、trace 行数/大小/kinds、inputs/controls 数、清理结果、DLL md5 前后与恢复核对、error。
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

## 2. 对拍器 `wf_runtime_diff.py`

```bash
python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py summarize <run_dir|runtime_trace.jsonl> [--json out.json]
python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py compare <oracle_run_dir> <replica_run_dir> \
  --out diff.md --json diff.json [--spec tolerances.json] [--fail-on-diff]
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
- `summarize`：schema、md5、counts_by_kind、markers、snapshot ref/文件/节点数、watch 组/目标/属性/app 范围、group_done、events、errors。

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
# runner：两个模板 --dry-run（不启动/不写盘）；另见交接里的纯函数检查
python -I -X utf8 D:/4/Unity/工具/wf_runtime_run.py --side both --scenario D:/4/Unity/工具/wf_runtime/scenarios/d4/d4.profile.open.json --out-root D:/4/_tmp_view/runtime_probe/_dryrun --dry-run
```

自测覆盖：diff 完全相同→EQUAL/diff0、容差内微差→equal、tint/outlineWidth/rect/text/material 变异→对应叶子 diff、漏节点→missing_replica、多节点→missing_oracle、watch +40ms→时序 diff、
材质 (Instance) 归一、显式 allow_material_alias 才放行、trace error→unresolved、整份 snapshot 缺失、spec override、旧 oracle 扁平节点与新版 oracle components 同构两套 raw-rich 适配（TMP_Text/Label/Image/ImageQuad）。
pixdiff 相同图→0 差/SSIM1、局部改色块→超阈计数精确等于块面积且热区/瓦片落块内、mask 覆盖后 0 差、阈值内微差默认 EQUAL(tol2 时 DIFF)、尺寸不一致报错、纯 Pillow 指标/纯 Python SSIM 与 numpy 一致、RGBA alpha 差。

## 5. 未运行 / 未覆盖边界

- 未启动游戏/假服务端/Unity；oracle 安全包装实际运行路径（DLL 替换/恢复、taskkill、日志就绪、wf_agent ping、窗口选择）只做了代码审查/纯函数与 `--dry-run`，**首次实跑仍须盯盘核对 run_meta 与 DLL md5 恢复**。
- 未在真实两端采过数据；`raw-rich` 适配按当前两份探针源码字段写成并用同形合成夹具自测，真实探针日后改名/结构调整需同步适配器。
- 模板场景的坐标与对象路径/名称是占位（`calibrated:false`），不是可直接运行的 UI 坐标；需按真实 1600×900 客户区与探针 tree 校准。
- 不覆盖：Android/联机输入；模糊/抗锯齿感知指标；跨分辨率配准；视频/动画中段截图（会扰帧）；OCR；事件/字符串 watch 时序；真实 Toggle.isOn（replica 当前未采）；原始文件之外的探针二进制校验签名（只核 md5）。
- 任何真实两端的通过/失败结论必须来自之后新的 run 目录及 md5，不能引用本 README 的合成自测当 L2/L4 证据。
