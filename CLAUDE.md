# CLAUDE.md — 现行重心：离线版（`E:\warpforge\`）

> 🔴 **2026-11-08 用户定：`D:\4` 的「复刻工程」长期暂停**（等用户通知，⛔ 不主动提醒）；**任务重心 = 离线版 `E:\warpforge\`**。
> 🔴 **新会话第一站** = 读 `E:\warpforge\资料\离线原版\活状态表.md` 的
> 「★ 当前未完成（ACTIVE）」和「★ 长期任务（永久保留 · 不核销）」两节；⛔ 不整份读任务总表。
> **本文件的旧版全文**（D:\4 复刻工程的全部铁律 / 判据 / 历史 / 资源地图）已归档 →
> `D:\4\Unity\资料\历史\CLAUDE_md_复刻工程全文_20261109.md`（**需要查旧知识再去翻，⛔ 不让它主导离线版工作**）。

---

## 一、真相源（先看这里，别凭记忆）

| 要查什么 | 去哪 |
|---|---|
| 现在要做什么 / 什么算做完 | `E:\warpforge\资料\离线原版\活状态表.md`（ACTIVE 区） |
| 打包 exe / 版本更新 / 邮件发送 的流程 | `E:\warpforge\资料\离线原版\长期任务工作流程\`（`打包exe.md` · `版本更新.md` · `邮件发送.md`） |
| 踩过的坑 | `E:\warpforge\资料\离线原版\已知的坑.md` |
| 假 PlayFab / 服务端 | `E:\warpforge\05_工具\server\README.md` |
| 邮件源与格式 | `E:\warpforge\邮件箱\README.md` |
| 本轮报告 / 判据 | `E:\warpforge\资料\离线原版\报告\` · `判据\` |
| 原版资产 / 反编译 | `E:\warpforge\02_解包资源\` · `03_反编译\`（只读；解包到 `_tmp_view/` 的空目录） |

---

## 二、工作规则（离线版长期适用）

1. **判据优先原版资产/反编译**；查不到就写「查不到 + 查过哪些目录/关键词」，⛔ 不猜。
2. **改完必须实机验证**：起客户端 → 截图 → 点击；⛔ 没跑过不说「通过」，⛔ 不用「应该」代替证据。
3. **发现问题当场落盘**：报告 + `活状态表` + `已知的坑`；跨会话只认文件，不认对话记忆。
4. **一个文件同一时刻只有一个写手**；并行派子代理，简报自包含（目标/判据/白名单/已知/输出格式/红线）；
   子代理 **不跑游戏、不碰 git、不改正本**。
5. **双开必须 `game` + `game_b` 两份目录**；同一目录第二个实例会**静默退出**（`Latest.log` 锁）。
6. 改 `.cs` 后**立刻编译**；DLL 同步 `game/Mods/` **和** `game_b/Mods/`。
7. **行尾 / 编码**：改已有文件先看行尾；⛔ 不用 `sed -i`；写文件用 Write/Edit 或 `python -I 文件.py`。
8. **Markdown 表格**：单元格里别写裸 `|`（会切列）；改完跑
   `python -I -X utf8 D:/4/Unity/工具/check_md_tables.py <文件> <起始行> <结束行>`。
9. **只有服务器相关的才允许自己设计**，并在代码里打 `🔶 自己设计（非原版）：…`；其余**照原版**（含原版 bug）。
10. **git**：用户说「收尾 / 交接 / 收工」才 `commit` + `push`；⛔ 没让收尾不动 git；推送失败**只试一次**。
11. **长期任务永不核销**：`LONG-01` 打包 exe · `LONG-02` 版本更新 · `LONG-03` 邮件发送 · `LONG-04` 云服务器运维（巡检 + 发许可，原 `OFF-195`，2026-11-29 移入）· `LONG-05` 游客联机回退开关 · **`LONG-06` APK 维护（仅 1.4 = 1.5 联机版）**（包名 `com.warpforge.offline`，Java 桥 + 账号/好友/联盟/云存档等完整功能；🔴 用户 2026-12-19 会话371 定：**1.2 离线版 `com.Everguild.WarhammerWarpforge` 线退役、不再需要、不再维护**，其 APK 交付物/历史回滚包/构建缓存已删；以后出包/改版只维护并提醒 1.4 这一条线的「正式标识 / 测试候选件」状态，⛔ 不再为 1.2 出新包或要求先改 1.2；1.2 源码 `08_安卓JS移植` 仅作历史档案保留）；流程变了改对应 md。
12. `d:/2` 是**只读档案库**；解包到全新空目录，⛔ 不执行解出来的东西，⛔ 不改一个字节。
13. **遇到问题先看 PC 离线版是怎么做的**（`E:\warpforge\05_工具\mod\WfOfflineProbe\Probes\` + `E:\warpforge\05_工具\server\`）：
    安卓照搬同一套机制与判据（登录重定向 · 假服务端模板 · 打桩 · `Addressables.InternalIdTransformFunc` 这类）；
    PC 也没有、确实只能自己设计的，才标 `🔶 自己设计`。⛔ 不要先在安卓侧另发明一套。
14. 🔴 **哪里遇到问题就在哪里加探针**（用户 2026-11-21 定）：现象出现在哪一层（UI 组件 / 引擎方法 / 服务端回包 /
    渲染），就先在**那一处**加只读探针（日志/字段/坐标/顶点数/状态），拿到证据再改；
    ⛔ **不要盲目反复测试**（同一现象反复跑几轮还是没数据 = 方法错了，先补探针）。
    探针要能回答「这条路径被走到没有 / 参数是什么 / 结果是什么」；验证完把噪声探针收掉、保留有用的一行。
15. **出 APK 默认只放 `E:\warpforge\安卓版\APK\`（+ `版本记录.md`）**（用户 2026-11-22 改口径，推翻「每次都复制」）：
    ⛔ 出包时**不要顺手**往 `E:\warpforge\打包专用文件夹\` 复制；**只有用户明确要求**时才复制一份，
    且复制过去的是**无探针发布版**（必须保留的功能性件除外）。旧包由用户自己删，⛔ 不主动清理。

---

## 三、常用命令

```bash
# 启动（推荐）：起假服务端 + 起游戏 + 退出时自动清理
E:\warpforge\WarpforgeOffline.exe

# 只起假服务端（开发/多开）
cd E:/warpforge/05_工具/server && python -I -X utf8 server.py --strict
# 双开：config_a (8765) / config_b (8766)
python -I -X utf8 server.py --config config_a.json
python -I -X utf8 server.py --config config_b.json

# 编 mod（游戏关着；产物 bin/WfOfflineProbe.dll）
cd E:/warpforge/05_工具/mod/WfOfflineProbe
MelonLoaderDir="E:/warpforge/game/MelonLoader" bash build.sh
# 拷 DLL 到两边
cp bin/WfOfflineProbe.dll E:/warpforge/game/Mods/
cp bin/WfOfflineProbe.dll E:/warpforge/game_b/Mods/

# 起游戏（直接，可带环境变量）
cd E:/warpforge/game
export ELECTRON_RUN_AS_NODE= WF_OFFLINE_REDIRECT=http://127.0.0.1:8765 \
  WF_OFFLINE_STUBS=1 WF_OFFLINE_STEPPROBE=0 WF_OFFLINE_XFORM=1 WF_OFFLINE_FINISH=1 \
  WF_OFFLINE_DISCLAIMER_MODE=ingame
cmd //c start "" Warpforge.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900

# 🔴 PC 界面操控：优先用 agent CLI（⛔ 不要一上来就截图+手点）
# 手册：E:/warpforge/资料/离线原版/PC_Agent操控手册.md
python -I -X utf8 E:/warpforge/05_工具/tools/wf_agent.py ping
python -I -X utf8 E:/warpforge/05_工具/tools/wf_agent.py press 收藏       # 引擎点击（自绘 tab 自动上溯祖先/指针兜底）
python -I -X utf8 E:/warpforge/05_工具/tools/wf_agent.py nav 收藏
python -I -X utf8 E:/warpforge/05_工具/tools/wf_agent.py collection 卡组
python -I -X utf8 E:/warpforge/05_工具/tools/wf_agent.py mode 经典
python -I -X utf8 E:/warpforge/05_工具/tools/wf_agent.py battle "机械教 测试卡组"
python -I -X utf8 E:/warpforge/05_工具/tools/wf_agent.py battle-state / battle-mulligan / battle-end-turn
# ⚠️ 只有 CLI 覆盖不到的（拖拽卡组/换战将、看观感截图）才用 wf_click 截图+真鼠标

# 截图 / 点击（先把窗口置前）
python -I D:/4/Unity/工具/wf_click.py win Warpforge
python -I D:/4/Unity/工具/wf_click.py shot E:/warpforge/_tmp_view/shots/<日期>/x.png Warpforge
python -I D:/4/Unity/工具/wf_click.py click <x> <y> left 1
# 🔴 双开时**必须用 PID**（两个窗口都叫 Warpforge，按标题找永远只拿到枚举里的第一个 ⇒ 坑 223）
python -I -X utf8 D:/4/Unity/工具/wf_click.py pidlist Warpforge      # 先查 PID
python -I D:/4/Unity/工具/wf_click.py win 39620                      # 之后窗口名一律换成 PID
python -I D:/4/Unity/工具/wf_click.py shot out.png 39620

# 录屏（只录目标窗口 / 可出 MP4；ffmpeg 是随包的，不用装）
python -I -X utf8 D:/4/Unity/工具/wf_record.py E:/warpforge/_tmp_view/rec/<名字> 8 --fps 12 --win Warpforge --mp4
python -I -X utf8 D:/4/Unity/工具/wf_record.py <目录> 6 --at 1.5 --drag 458 580 600 460 --mp4

# 多窗口定位（双开时）
python -I -X utf8 E:/warpforge/_tmp_view/tools/win_pick.py list
python -I -X utf8 E:/warpforge/_tmp_view/tools/win_pick.py focus <pid>
python -I -X utf8 E:/warpforge/_tmp_view/tools/win_pick.py move <pid> x y w h

# 读窗口样式 / 光标（排障）
python -I -X utf8 E:/warpforge/_tmp_view/tools/win_style.py
python -I -X utf8 E:/warpforge/_tmp_view/tools/cursor_id.py

# 邮件箱检查（不起游戏）
cd E:/warpforge/05_工具/server && python -I -X utf8 tools/mailbox_check.py --check
```

**证据目录**：截图放 `E:/warpforge/_tmp_view/shots/<日期_会话>/`；探针 TSV 默认 `E:/warpforge/07_产物/phase0/`
（或 `WF_PROBE_OUT` 指定；双开用 `07_mp/a`、`07_mp/b`）。

---

## 四、当前优先级（**以 `活状态表` 为准，这里只是指针**）

> 🆕 **2026-12-11 第三百一十会话（战术卡逐张点验 + 安卓移植调查 · 核销 0 · ACTIVE 5）**：
> ① **36 张可见战术卡：27 PASS / 9 未过或未验**。本会话新 PASS 15 张（T04/T05/T06/T07/T11/T13/T15/T16/T18/
>    T22/T23/T25/T28/T35/T36）；此前 12 张（T01/T02/T03/T10/T12/T14/T17/T21/T27/T30/T34/T37）。
> ② **已改数据**：T06 生成 2 张 + 各 +1 血（`furtherMultiplier=2` + 第二段 buff）· T13 生成 2 张；
>    卡表四份 **`aeb7e31ba4b197834268f67d2f4ff61b`**。T05 手卡 buff 实测生效（手牌面板不刷新，打出后 4/5）。
> ③ **未过**：T08 给敌方加 1170（原版 TAU50 正常、克隆卡不正常）· T09 弃手牌（165 无原版用例）·
>    T19/T33 墓地取战术卡（recall 只支持单位）· T20 牌库有合格步兵仍 0 部署（BL55 原版可部署）·
>    T26「原铸单位」机械教无定义 · T29 `maxTargets=1` 只清 1 条（改 0 单敌人可过）。
>    **T24/T38 判「未验（环境）」**：原版 UM61/GSC55 同条件也不回卡组（测试摧毁入口问题）。
> ④ 新测试 op（🔶 仅测试）：`battle.clear_hand` / `battle.lists` / `destroy_unit{silent}`；DLL **`920085c8…`**；
>    坑 **1060–1064**；报告 `报告/会话310_战术卡逐张点验_1211.md`；脚本 `_tmp_view/s310_cards/`。
> ⑤ 🆕 **安卓移植调查（四路子代理）已完成** → 方案 `方案/机械教_安卓移植_实施方案_1211.md`：
>    结论「可行、分期做」，先做 1 张卡竖切（对象+收藏+卡面+能打出+一条能力）；最大不确定 = 安卓 Addressables
>    内容包（需 Android 重打 ASTC/ETC2 + `{persistentDataPath}` 路径）；1.4 线新增、1.2 线不加功能；估 18–31 会话。
> ⏭ 下一会话：**按战术卡信息文件点名的参考卡重做**（T08→优先目标/压制火力 · T19/T33→重组规程 · T24→战团的应得 ·
>    T38→起义前夕 · T20→死亡天使）→ T26 按「极限战士原铸卡」口径改部署池 → T29 改「随机一名」→
>    T24/T38 用真战斗死亡复验 → 其余逐卡收口 → 联机/2v2 回归。用户已允许在参考卡也不支持时用 C# 新建功能（🔶）。

> 🆕 **2026-12-11 第三百零九会话（才能选择插图 + 部队真值还原 + T30/T12 验证 · 核销 0 · ACTIVE 5）**：
> ① **身体强化三选一插图（用户第 ④ 项）PASS**：远程/近战/生命强化统一为 **1024² 战术卡尺寸** →
>    内容工程 `MECH-W02-T1A/B/C_card.png`（GUID 不变）→ Unity batchmode 重建 Addressables →
>    `catalog.bin` `66aea330…` + 新 bundle `79c15e49…` 部署 game/game_b；补 768² raw 回退；
>    实机三选一窗三张卡各显其图、点选结算正常（`shots/s309_talent_1211/10_choices.png`）。
> ② **DLC1 部队（用户第 ③ 项）5/5 已在游戏**，raw 美术与源图逐像素一致；**战术卡剪影（第 ② 项）用户定不做**。
> ③ **部队真值还原（主线）**：30 张基础部队按原文恢复近战/远程/血量/费用、护甲归 0
>    （脚本 `tools/mech_units_restore_true_1211.py`）；卡表四份 **`6cec0367…`**；实机 U22 8 费 7 血、U05 6 费 6 血、U01 1 费 3 血。
> ④ **T30 才能卡发放 PASS**（此前是时机误判）：U07 上场后**下个自己回合开始** T30「战斗协议」进手
>    （`CardScript.OnTurnStart` 对 `trait 845` 的在场卡触发 Talent=46）。**坑 1056**。
> ⑤ **T12 机械军团 PASS + 先锋修复**：部署 3 张 6+ 费载具正常；`autoPlayFromHand(250)` 不应用 `buffEffect`
>    ⇒ 先锋 980 由 `NewArmyProbe.Pre_AddAutoPlayFromHand` 收口，实机三张均带 980。**坑 1057**。
> ⑥ 产物：DLL **`b7b458d6f8557b58b61d84891358963e`**（game/game_b 已同步；`LONG-01` 必重打）；
>    报告 `报告/会话309_才能插图与部队真值_T30T12_1211.md`；交接 `交接_第三百零九会话.md`。
> ⑦ ⏭ 下一会话：38 张战术卡逐卡余项（T27 指定单卡生成未过）→ 联机/2v2 回归 → `LONG-06` 出包提醒。
> ⑧ 🆕 **同日追加**：U05 常驻【盔甲1】补回（`armour=1`，盾牌 icon 与原版 AM25 同款 · 坑 1058）·
>    W01 血 35 / 护甲 0 / 常驻「从手卡部署的步兵+1血」（坑 1059）· **T27 复核 PASS**（生成 T01）；
>    卡表四份 `689ed571…`；新增 `tools/mech_armor_warlord_fix_1211.py`；报告 §八；证据 `shots/s310_armor_w01/`。

> 🆕 **2026-12-11 第三百零八会话（相关卡收口 + 生成卡动画图标 + 研发卡禁入点验 · 核销 0 · ACTIVE 5）**：
> ① **相关卡收口 PASS（菜单 + 战斗两扇窗）**：T01 相关 T34/T37、T03 相关 T17/T12 都以**扇面**从主卡左侧露边、
>    **点击换位成功**（T01→T37、T03→T12）；督军 W03 的相关才能卡同样显示。
>    🔴 **307「未见相关卡条」是误判**——那次看的是**火力齐射 T08**（没有 `relatedCardN`）；有相关卡的是
>    T01/T03/T37/T30 + 三督军（坑 1052）。
> ② **相关卡大图 PASS**：换到前面的 T37/T12/T01 插图/卡框/费用/文本正常。
> ③ **生成卡动画图标已修（用户第 ③ 项）**：动画实例 = `CreateCard Gold(Clone)`，里面的「卡」= **卡组阵营默认卡背**
>    （`CardDeck.GetDeckCardback` → `ArmyUtilities.GetDefaultCardback(army)`）；MECH 没卡背 ⇒ 落别家（实测 UM，用户见 DA）。
>    新探针 `CardAnimIconProbe` 在 **`AnimFXModuleCardback.Initialize` 后置**把粒子贴图 sprite 换成 `MEC_icon`；
>    非 MECH 不替换。实机 `CARDBACK acting=MECH-T13 spritesReplaced=1`，录像帧 98_c48 = 机械教徽记（坑 1053/1054）。
> ④ **研发卡 UI 禁入 PASS**：编辑卡组卡池里中级/高级研发**完全不出现**（`inventoryOptions=5`）；初级研发右键可加
>    （1/2→2/2，8/12→9/12）（坑 1055）。
> ⑤ 产物：DLL **`5269a3650af15a8610417beca5df8a62`**（game/game_b 已同步；`LONG-01` 必重打）；报告
>    `报告/会话308_相关卡收口与生成卡动画图标_1211.md`；交接 `交接_第三百零八会话.md`。
> ⑥ ⏭ 下一会话顺序：**T30 才能卡发放 → T12 真验 → 部队真值还原 →（可选）战术卡剪影**。

> 🆕 **2026-12-11 第三百零七会话（卡框宝石/费用 + 多选一压暗 + 大图战术卡插图/文本 · 核销 0 · ACTIVE 5）**：
> ① **多选一弹窗压暗是 bug、已修**：原版 `ChooseCardMenu.ShowChooseCardElements` 自己 `SwitchShade(showY)`
>    ⇒ 压暗常驻；我们的 `Battle4Probe.ShadeGuardTick` 只认 `GameWindow`，3 s 后把 ChooseCardMenu 的压暗当残留关掉。
>    修 = 补 `AgentChooseMenuOpen(bm)`。**306 的「原版只压 ~3 s」结论作废**（坑 1048）。
> ② **机械教战术/部队卡宝石位置（小卡+大图）**按菱形槽纯黑内芯离线实测重定：小卡战术 (381.5,701) ·
>    小卡部队 (382,718) · 大图战术 (340,905) · 大图部队 (341,928.5)；小卡费用容器按原版 AM 内容相对位置
>    (0.8524,0.2820) 反算重摆（坑 1049）。
> ③ **大图战术卡插图不见已修**：战术卡没有出框剪影，frameMask 材质会挡掉窗口；改回原版 `Card Image Overflow`
>    （不挂 frameMask）+ 遮罩比例固定 0.643/0.933（坑 1050）。
> ④ **战术卡效果文本太大已修**：`DescTextTactic` 在 `states[].descriptionText`（不在 descriptionTexts），
>    且 SetTexts 早于 sprite ⇒ 缩字号从未生效；修 = SetTexts 补丁 + 读 states 字段 + 延后重试 + 战术上限 ×0.85
>    （⛔ 不调 `ToggleState()`；上限取快照不写回）（坑 1051）。实机 fs=15.45。
> ⑤ 产物：DLL **`fb6b324df7d95d983939bbdada37b7ad`**（`LONG-01` 必重打）；新增只读诊断 op
>    `newarmy.desc` / `newarmy.img`；报告 `报告/会话307_卡框宝石费用对齐与多选一压暗_1211.md`；
>    交接 `交接_第三百零七会话.md`。
> ⑥ ⏭ 下一会话顺序不变：① 相关卡收口（详情窗显示/换位）→ ② 相关卡大图 → ③ 生成卡动画图标替换。

> 🆕 **2026-12-11 第三百零六会话（机械教三卡改值 + DLC1 五部队 + 相关卡 · 核销 0 · ACTIVE 5）**：
> ① **三卡按用户原文改**：T17 死亡直击导弹 12 费 / 8 伤·盔甲 12 · T03 高级研发 10 费、减费 **-7** · T12 机械军团 12 费；
>    **去掉「战术卡全部 1 费」的构建覆盖**，恢复原文真值（T01=4/T37=7/T27=0…）。
> ② **DLC1 五个部队**（U31 卡拉克诺斯突击坦克 · U32 卡斯特兰机器人（怒焰喷火器） · U33 卡塔弗隆毁灭者 ·
>    U34 克里奥斯战斗坦克 · U35 掠夺者级战斗泰坦）：数值/稀有度/美术 768²/PPU135/语音特效复用全部落表。
> ③ **实机 PASS**：T17 8/12 · T03 生成 T17 费用 5 · U34 6/8 · U33 2 伤 · U35 同回合两次充能（5/5→7/7）·
>    U31 充能后近战目标被摧毁（1.5 s 收口，盾吸收也摧毁）。**未完成**：T30 才能卡仍未进手、T12 未真验、相关卡 UI 未显。
> ④ **新测试指令** `battle.add_unit`（场上直接生成单位，默认敌方）→ `判据/新阵营_测试剧本方法_1210.md` §3.6。
> ⑤ 坑 **1043–1046**（条件伤害两条逻辑不成立 · trigger50 的 traitsFilter 不生效 · buff 词条查不到 · battle-state 攻击力旧值）。
> ⑥ **同日追加（用户两问）**：① 机械教卡全部注册 **Tier4**（`RegisterCardTier`）⇒ 卡面不再有「可升级」特效（坑 **1047**）；
>    ② 多选一**就是原版 `choiceResolution` 弹窗** —— 与钛帝国 O'Maisos 天赋（无人机三选一）同局对比完全同款
>    （截图 `s306_1210/60_our_choice.png` vs `61_tau_choice.png`），数据也同构。
> ⚠️ 启动必须手动带 `WF_OFFLINE_NEWARMY=1`；产物卡表 `15f4d2ac…` · DLL **`a85e2724…`**（LONG-01 必重打）。
> 报告 → `资料/离线原版/报告/会话306_机械教改值与DLC1部队_1211.md`。

> 🆕 **2026-12-10 第三百零五会话（用户四条口径 + 机械教战术卡实现与实机验证 · 核销 0 · ACTIVE 5）**：
> ① 用户口径：SKRANK 遗留核销（别管了）· 坑 1037 边界不验 · **出包/真机验证改用设备 A** ·
>    机械教战术卡**全部 1 费**、抽到哪张用哪张 · 允许**自建测试剧本**造环境。
> ② 机械教战术卡主线开工：A–F 已拍板；卡表 **77 张**（T01–T38，31/32=U07A/B）+ U30 + U07 集结/才能；
>    36 张新卡美术 raw 已导入；四份卡表一致。方案 `方案/机械教_战术卡与部队补全_实施方案_1210.md`。
> ③ 实机 PASS（小冲突）：T02 近战 2→4 · T10 清 5 条负面 · T14 定向护盾 · T21 2/2→4/4 ·
>    T34 伤害（护甲挡 1）· U07 二选一→协议费用 0 · U30 充能执行 · T01 法力上限+1 + 生成卡 0 费。
> ④ 三条系统性根因已修：**CardAbility 四个 criteria 默认 null**（坑 1038）· **BoardCriteria 默认 triggerIf=1/countCriteria=null**（1039）·
>    **定向法术只看 `cardTargetCriteria(0x280)`**（1040）；生成卡减费=两段式（1041）。
> ⑤ 未通过：T27 `createCardInHand+unitsToSummon` 指定单卡生成 · T30 才能卡发放（`relatedCard1` 已接）。
> ⑥ 测试剧本方法（🔶 自建）：`battle.add_hand/add_mana/add_trait` + `play_card_ui{target}` →
>    `资料/离线原版/判据/新阵营_测试剧本方法_1210.md`（以后新阵营测试照做）。
> ⑦ 报告 `报告/会话305_机械教战术卡_实现与验证_1210.md` · 坑 **1038–1042**。

> 🆕 **2026-12-10 第三百零三会话（机械教方案 + 302 遗留回合条 + 结算 DRAW 修复链 · 核销 0 · ACTIVE 5）**：
> ① 机械教 9 条方案 → `资料/离线原版/方案/机械教_战术卡与部队补全_实施方案_1210.md`（8 WP；A–F 待拍板；**代码未开工**）。
> ② 会话 302 遗留「回房回合指示条」**PASS**：1.4/1.2 回房延迟重刷（日志 `isPlayerTurn=true`，结束回合条显示倒计时）。
> ③ 结算 DRAW 根因：`DeadHero` 一方死/一方活仍算 30；1.4 `o_t10` 在 `SetBattleResult` 写入前按**调用前快照**改 10/20，
>    B 端 PASS（`30→10`、`SETUP-DOOR 10`、VICTORY、无崩溃）；A 输方待新会话；1.2/PC 待移植；
>    `o_t9` abort 是测试包自造（枚举参数 `|0` 成 0，坑 **1034**）。
> ④ 设备：A/B 均装 `20261210o_t10`（**自用测试包，不替代正式**）；正式线 1.4 `20261210n` / 1.2 `单驱动7`。
> ⑤ `OFF-235` 按用户本会话口令「继续挂起」改回 ⏸；ACTIVE 5（进行中 2 = `OFF-234`/`OFF-232` · 挂起 3 = `OFF-233`/`OFF-192`/`OFF-235`）；核销 0。
> ⑥ 交接 → `Unity/资料/完全复刻/交接_第三百零三会话.md`；报告 → `资料/离线原版/报告/会话302遗留_回房回合指示条与设备冻结_1210.md`；坑 **1030–1034**。

> 🆕 **2026-12-10 第三百零四会话（结算 DRAW 两端验证 + 1.2/PC 移植 + SKRANK 冻结修复 · 核销 0 · ACTIVE 5）**：
> ① **t10 两端结算 PASS（DRAW 未复现）**：A=1.2 DEFEAT `won=false`（1 骷髅）· B=1.4 VICTORY `won=true`（3 骷髅）；
>   `SETUP-DOOR winner=20/10`、无 abort。⚠️ 本局引擎没返回 30（`DEADHERO-FIX skip`）⇒ 改写分支仍未真机触发。
> ② **Draw 修正已移植**：1.2 新 `WFDrawFix` + DeadHero 方向（APK `…_单驱动13_方向修正_20261210.apk` · md5 `809bf56d…` 已装 A）；
>   PC 新 `SettlementFixProbe`（DLL `393b4dd356c47080fca2140108e6a77f`，game/game_b 已同步），hook OK，
>   练习局放弃 DEFEAT 正常（用户：PC 基本没有结算问题）。
> ③ **用户报 B 卡死 + 段位图标消失已修到可接受形态**：`[SKRANK]` 二次打开 `access violation 0xc` 卡死主线程（坑 1035）；
>   战斗后素材释放白块（坑 1036）。修法 = 销毁判活 + 自持模板副本 + **禁止重载**（同步/异步都挂）+ 4 s 看门狗回退原版左列。
>   遗留：**打完一局后本进程不再显示段位块**（显示原版进度列），重启恢复。
> ④ **坑 1037 已修**：`DeadHero` 前置方向（`isPlayerDying`）+ `SetBattleResult` 首次写入强制 10/20（3 s 窗口）；
>   真机 B 放弃 → `FORCE 10 → 20`、`won=false`、DEFEAT（A VICTORY）。1.2/PC 同款已移植。
> ⑤ 闪退对比子代理：t9 结算 abort 与外机启动 SIGSEGV **不同源**；报告 `报告/会话303闪退对比_外机是否同源_1210.md`。
> ⑥ 报告 `报告/会话304_结算DRAW验证与SKRANK冻结修复_1210.md` · 坑 **1035–1037** · 交接 `Unity/资料/完全复刻/交接_第三百零四会话.md`。
> ⑦ **1.4 正式包 `20261210p`**（845,091,060 B · md5 `c97b1eb3…` · release · `--no-external` · 断言 PASS）已装 B。
>   `LONG-06`：1.4 正式 = `20261210p` / 1.2 正式仍是 `单驱动7`（`单驱动13` 为测试件）。`LONG-01` 出包必重打新 DLL。

> 🆕 **2026-12-10 第三百零二会话（1.2↔1.4 直接对局 + 断线重连真实对局修复 · 核销 0 · ACTIVE 5）**：
> ① **1.2 ↔ 1.4 直接对局首次 PASS**：平板 `ROD2-W69`（1.2）↔ 手机 `PTP-AN00`（1.4），云端 `/__mm` 同队列
>   `mode=skirmish` → 同房 `players=2` → 同一局；回合同步双向 PASS。
> ② **会话 301「1.4 自身断线 PASS」是日志误判**：真实对局里服务端 `RejoinOnly` 回 **32748**（旧连接仍 active）
>   → `room is full` 循环 → 重连方 **VICTORY**、对手冻结。四层根因 = 服务端不回房 / 1.4 双驱动踢线 /
>   `/__health` 蜂窝假阳性 / 1.2 被裸连 Master 打断回房（坑 1021–1024）。
> ③ **修复（全部真机 PASS）**：
>   · 服务端（🔶 自己设计，已部署云端）：`pyphotonrealtime/server/game_server.py` 允许同 user_id 的 RejoinOnly
>     **接管旧连接**（md5 `ec7e4ec8…`，备份 `.bak_20261210_rejoin`；补丁脚本 `_tmp_view/tools/patch_photon_rejoin_20261210.py`）。
>   · **1.4 `20261210g`**（md5 `a9cd5652…`）：RECONN 单驱动 + `photonUp()`；`doRedirect` 在房内跳过、`OnJoinedRoom` 置 alive。
>   · **1.2 `…_单匹配_重连_单驱动4_20261210`**（md5 `4f530ee4…`）：待回房时改走 `ReconnectAndRejoin`、1.5 s 节流、
>     回房重试 40 次/60 s、`LeaveRoom` 不清标记。
>   · 真机：1.4 断网 12 s / 1.2 断网 12 s 与 20 s → 回房成功、不判负、战斗继续、回合续跑。
>   · 🆕 **追加优化（同日第三轮，真机 PASS）**：服务端 `idle_timeout=10 s`（`run_server.py` md5 `4abe19dd…`）；
>     对手掉线自动结算（1.4 `otherPlayers[].IsInactive` / 1.2 `[OPPWATCH]`，**判负窗口 60 s 对齐 PlayerTtl**，
>     回房即取消、actor 移除立即判负）；匹配 8 s 改为「连续无响应」+ 搜索窗关闭才退队（单人排队 25.7 s 仍可配对）。
>   · 🆕 **LAN 双机（同日第四轮，真机 PASS）**：1.4 开房 ↔ 1.4 加入（`lan-skirmish-…` · players=2 · bothReady）；
>     修 LAN 房主两缺陷（坑 1028/1029）：Init appId 是 `"LoadBalancing"+空格`（改按认证参数 224 校验）、
>     房主 `idleTimeout=0 → 10 s`（掉线判死）。
> ④ 产物：**1.4 `20261210n`**（md5 `867d37d8…`）· **1.2 `单驱动7_20261210`**（md5 `a45b556d…`）· PC DLL 未改（`f03833cc…`，`LONG-01` 必重打）。
> ⑤ 遗留：回房瞬间回连方回合条偶显「敌方回合」（点一次结束回合恢复）；1.4 房主诊断日志 `DEBUG_FILE=false`。
>   报告 → `资料/离线原版/报告/联机重连_1.2x1.4对局与断线修复_1210.md`；交接 → `Unity/资料/完全复刻/交接_第三百零二会话.md`。

> 🆕 **2026-12-10 第三百零一会话（`OFF-235` M4.1 共享服务端 + 联机断线重连 P0 + 云端部署 · 核销 0 · ACTIVE 5）**：
> ① **`OFF-235` 已重新开口（🟡 进行中；会话 299 的「长期挂起」口令作废）**：M4.1 完成并实机 —— 服务端
>   `/__starmap`（271 星球 · 主星帝国 / 1 敌星 / 269 中立 · 每玩家全额产出 · UTC+8 每小时结算 · 建造队列）＋
>   客户端 `StarMapNet`（启动同步拉取 + 5 s 轮询）＋星球界面服务端权威。⏭ 下一步 M4.2 经济面板 → M5 → M6.2。
> ② **断线重连 P0 完成并三种组合实测 PASS**：PC 探活改 Photon 连接态 + 战斗场景锁存（坑 1019）+
>   显式 `ReconnectAndRejoin` + `PlayerTtl=60000`；1.4/1.2 同步补回房与 PlayerTtl。
>   PC 持续断 10 s、1.4/1.2 断手机 Wi-Fi 均回原房 `players=2` 继续，不判负。
> ③ **云端已部署（用户授权）**：`server.py` `1766c5cf…` + `run_server.py` `e4422fa8…`（备份 `.bak_20261210_p0`）；
>   `/__mm` fresh 修复线上生效，`/__starmap` 路由已上（银河数据未上传）。
> ④ 产物：PC DLL **`f03833cc29a1d9bece89c68d89dec8b6`**（`LONG-01` 必重打）· 1.4 **`20261210d`**（md5 `9f8a59d8…`）·
>   1.2 **`…_单匹配_重连_20261210.apk`**（md5 `1f79bc76…`）；设备 A 主用户已装后两者。
> ⑤ **核销 0 条，ACTIVE 5**（进行中 `OFF-235`/`OFF-234`/`OFF-232` · 挂起 `OFF-233`/`OFF-192`）；
>   交接 → `Unity/资料/完全复刻/交接_第三百零一会话.md`。
> ⑥ ⏭ **新会话再测试**：1.2↔1.4 直接对局、LAN AppId 双机、回归「匹配→断线→回房」；云端星图数据未上传。

> 🆕 **2026-12-09 第二百九十八会话（`OFF-235` 星际战役 v2 + 星图代号/去圆环 + 卡组编辑器回 30 张 · 核销 0 · ACTIVE 5）**：
> ① **用户最终口径**：卡组 **30 张**（同名非金 2／金 1，金色库存 1）· 5 阵营玩家可选、不做 AI 玩家 ·
>   资源服务器每小时结算（金币/水晶/黑石/能量）· 开局**只有主星**是帝国、敌方 1 颗、其余中立 ·
>   **每个玩家拿帝国星球全额产出、星球不独占、任何玩家都能建造** · 星球名 **主星/代号N** ·
>   多人 HD2 式（多人打同一星球、胜利次数判定占领/防御）· **AI 9:00–01:00** 进攻（战斗力 vs 防御力、每小时、
>   胜利削弱、10 人缩放、导演队列决定目标）· 战术圆环只在交战星球（已先去掉）。
> ② **方案 v2**：`E:/warpforge/资料/离线原版/方案/星图mod_星际战役_经济与卡组体系_方案_v2_1209.md`
>   （v1 作废）。AI 10 人：A=35/47/59、侵蚀 4–6/h、2 并发；开局先殖民中立到 3 颗再进攻；
>   10 人每人 5 胜击退 47 攻势。待拍板 D4–D11（时区/主星保护/增援/建筑/能量/并发/殖民阶段）。
> ③ **已实机**：星图客户端 `主星/代号N` + 战术/事件圆环去掉（编译 + build43 Success + 截图
>   `_tmp_view/shots/off235_m3_ui/10_starmap_codes_norings.png`）；视觉稿 5 阵营/247 卡/每阵营 30 张/
>   左键大图右键加牌/库存；`deck_rules.json` v3。
> ④ **核销 0，ACTIVE 5**；交接 → `D:/4/Unity/资料/完全复刻/交接_第二百九十八会话.md`。
> ⑤ ⏭ 新会话：M3.1 卡组编辑器实现 → M4.1 共享服务端 + 经济 tick → M5 战损 → M6.2 AI 进攻实战测试。

> 🆕 **2026-12-09 第二百九十三会话（`OFF-235` 星图 mod · 方案 v1 + 卡组编辑审计 · 核销 1 条 · ACTIVE 4→5）**：
> ① **`OFF-138` 用户核实核销**（ACTIVE 5→4）—— 明细 → `E:/warpforge/资料/离线原版/历史/任务_离线原版_已核销明细_20261108.md`。
> ② **`OFF-235` 新立项（用户 2026-12-09 已拍板）**：星图 mod = **独立 Unity 星图客户端 + Warpforge 战斗后端**（复用
>   `AgentBridgeProbe`；原版只加可开关入口卡「星图战役」+ `decks.upsert`）；**12 星区 × 3–4 星球 ≈ 40**、13 阵营、单机战役
>   （HD2 式叙事）；**安卓 = 双 APK**（游戏 1.4 线 + 星图 APK，Intent + 环回 HTTP；**用户 2026-12-09：安卓不急，先记着**）。
>   卡组规则已落 `E:/warpforge/12_mod/星图/数据/deck_rules.json`（30 张 / 同名 2 / 必须战将 / 防御选填）。参考 HD2 星图（已下载 `12_mod/星图/原版`
>   与 `12_mod/星图/原版网页/HD2-Galatic_war-Map/`）。方案 → `E:/warpforge/资料/离线原版/方案/星图mod_实施方案_1209.md`
>   （§十 = 已拍板决策；§7.4 = 安卓接入）。
> ③ **卡组编辑子代理审计**：复刻工程 `D:/4/Unity/MyGame` 基本完整（新建/编辑/拖拽/过滤/30 张/导入/美容品；仅
>   「默认卡组」不在本工程）；独立工程依赖清单见方案 §6.3（**以 MyGame 为基础裁剪，不建议新建空工程**）。
> ⏭ `OFF-235` **M1.5（3D 重做）已完成并实机验收（2026-12-09）**：`E:/warpforge/12_mod/星图/客户端`
>   （核心 + 4 层 × 6 区 = 25 星区 · 每区 4 颗 · 97 星球 `代号-1…97` · 145 条路径每颗都有/全连通 ·
>   HD2 图标原色 + 3D 透视；星区颜色先取消；平移/缩放/右键旋转/选中面板/关闭 PASS）→ 报告
>   `E:/warpforge/资料/离线原版/报告/OFF-235_M15_3D星图_1209.md`；证据 `_tmp_view/shots/off235_m15_c/`。
>   ⏭ **新会话第一件 = 核对路径箭头是否原版素材**（查 `galaxy-map-v2.html` supply/attack 图层 + bot repo
>   `waypoints.json`；很可能普通路径无箭头、只有入侵/攻击线红箭头），再 **M2 战斗接入**（`decks.upsert` + 入口卡 + `battle.start`）；
>   交接 → `Unity/资料/完全复刻/交接_第二百九十三会话.md`；
>   `OFF-234` raw/wav 清理等整个新建阵营任务完成；`OFF-233` 等外机；`OFF-192` 等口令。

> 🆕 **2026-12-09 第二百九十二会话（`OFF-138` Phase 3 显式数据树 + 全卡实机 + 大图剪影修复 · 核销 0 · ACTIVE 5）**：
> ① **`OFF-138` Phase 3 完成**：U07/U07A/B、U13、W01(W01-T1)、W02(W02-T1/T1A/B/C)、W03(W03-T1) 共 13 张的
>   `cardAbilities`/`choicesDefinition`/`relatedCard1..4` 写成 JSON 显式树，旧 `abilitySourceCardId`/`abilityCopy`/
>   `choicesFromCardId`/`abilityPatches` 删除；迁移前后 dump **40/40 diff=0**；`--verify` 非技能字段逐字段未变。
> ② **21 张逐卡实机全部 PASS**（U01–U29 中有主动技能的 23 张 + W01/W02/W03 督军天赋 + 誓言 1275 0 泄漏；
>   明细见 `报告/OFF-138_Phase3_显式数据树_1209.md` §4.5）。U13 无护甲对照未做（反编译已核实 `hasArmour`）。
> ③ **卡牌大图只剩剪影（用户报）已修**：catalog 卡框无 raw ⇒ `WindowBBox` 失败；卡表加 `*WindowPx` 窗口 bbox +
>   运行时兜底；U07 大图恢复完整插图（坑 989）。
> ④ **agent 指定非法目标不再消耗技能（用户报）**：`battle.use_skill` 返回 `tgt_invalid`、`used_active=False`（坑 991）。
> ⑤ **验证方法成文**（方案 §14.6）：验证卡组 A/B/C + 冲突模式 + 「剩余卡同副、抽到哪张验哪张」+ `verify_card.py`；
>   冲突派系列表用 `ui.scroll {"name":"Army Selector","value":0}` 选机械教（坑 990）。
> ⑥ **会话结束时核销 0 条、ACTIVE 5**；🎯 **用户 2026-12-09 核实核销 `OFF-138`**（「有问题我会再说的」，不再另行验收）
>   ⇒ ACTIVE **5 → 4**；明细 → `E:/warpforge/资料/离线原版/历史/任务_离线原版_已核销明细_20261108.md`；
>   `OFF-234` 剩 raw/wav 清理（**不随本任务核销**）。
>   产物：卡表 md5 **`114afc4e6cd90392f6b1d8e34bf8d854`**（四份一致）· DLL **`2af646faaecbbb9e9dbeabaa3700ab82`**
>   （game/game_b 已同步；`LONG-01` 下次必重打）· 坑 **985–991** · 交接 → `Unity/资料/完全复刻/交接_第二百九十二会话.md`。
> ⏭ **新会话第一件事**：`OFF-138` 已核销；`OFF-234` raw/wav 清理等「整个新建阵营任务完成」；
>   `OFF-233` 等外机、`OFF-192` 等口令、`LONG-04` 只提醒、`LONG-06` 出包提醒两条 APK 线。

> 🆕 **2026-12-02 第二百六十九会话（`OFF-230`/`OFF-231` 核销 · `OFF-138` Phase A · 核销 2 条 · ACTIVE 4→2）**：
> ① **`OFF-230` 余项实机 → 用户验收核销**：账号（textile）登录后开房（cloud→lan、云端 online=false；关房恢复）·
>   好友挑战整局 + PC「放弃」结算（PC DEFEAT / 手机 VICTORY、手机落战斗记录第 19 条 + 录像）。
> ② **`OFF-231` 核销**：PC 云存档口径对齐安卓（无标记首同步静默用云端 + 本地备份；冲突超时 defer；选本地先备份云端；
>   首轮失败重试；同进程切号重跑）；PC 真机 A/B/C 三场景 PASS。发现同账号云端档 PC/安卓**互不互通**（另案）。
> ③ **`OFF-138` Phase A 完成（B/C/D 待新会话）**：71 条新音色（单位 29 intro + 督军 3×14；W02 机械女声）·
>   29 单位数值/类型/稀有度/描述/`fxFromCardId` 落卡 · `FX-COPY 4/4` · `MechVoiceProbe` 语音注入
>   （懒创建 AudioClip，仅 MECH 卡）实机 HIT summon/attack/chat · 督军/天赋结构取证（UM76 三选一 · 3 督军方案）。
> ④ DLL **`3ef70b419fff606f9a0be7e9effc7364`**（game/game_b 已同步；下次 `LONG-01` 重打）· 坑 **784–789** ·
>   交接 → `Unity/资料/完全复刻/交接_第二百六十九会话.md`。
> ⏭ **新会话**：`OFF-138` Phase B（充能/过载 + 29 卡效果）→ C（督军天赋卡/相关卡/W03 常驻被动）→ D（战术卡）；
>   `OFF-192` 等口令；`OFF-138` ⛔ 未核销。

> 🆕 **2026-12-01 第二百六十八会话（`OFF-230` 开工+续作三件 · 双版本共存/游客联机/开房断云 · 核销 0 条）**：
> ① **`OFF-230` 实机完成（待验收，⛔ 未核销）**：默认匹配复测（安卓 `/__mm` + PC「战斗！」1 秒配对同房进对局）·
>   **安卓加好友被回滚修复**（`fr_add` 推送与同步共用 `"fr"` 锁，busy 丢弃 + 旧快照回滚；改 `act` 通道 + 3 次重试 +
>   `pendAdd/pendDel` 90 s 待确认 + 同步 busy 重试，坑 **776**）· **PC 端好友挑战中转新实现**（`DuelRelayProbe.cs`：
>   接管 CheckUserOnline/SendPrivateMessage、轮询 `/__chat` 后走原版 `OnPrivateMessage`；坑 **778/779**；
>   DLL **`03573443cdee039e4416802fb6c4befa`**，game/game_b 已同步）· 好友挑战 E2E 到双端换牌。
> ② **用户交办续作（均实机通过）**：**双版本共存**（新包名 `com.warpforge.offline`、显示名「Warpforge 离线版」、
>   沿用原 keystore；构建基建 `--pkg/--label` + 源码 `__WF_PKG__` 占位 + 工具链 `--pkg`；坑 **781**）·
>   **游客可联机**（`onlineAllowed()` 统一闸；游客心跳/名册/匹配全放开；坑 **782**）·
>   **开房断开服务器**（房主任意身份可开、running 强制 lan、删旧「自动关房」、`cloudSuspended()` 暂停全部云模块；
>   关房自动恢复；坑 **783**）。**只出共存版，不要覆盖版**（用户定）。
> ③ **长期任务**：新增 **`LONG-05`**（游客联机回退开关 `WF_GUEST_ONLINE` / `wfq/guest_offline`）。
> ④ **产物**：正式共存包 **`Warpforge离线版_安卓_内嵌版_20261201f_co.apk`**（845,336,755 B · md5
>   `745a395f232bbacb2b34dcee34fa4767`，A 机已装）· 自用热更版 `20261201e_coDev.apk`（md5 `83c79762…`）·
>   当前基线 `20261201d` 已归档 `安卓版/APK/归档/`。**ACTIVE 仍 4 条**（进行中 1 = `OFF-230` 待验收 ·
>   挂起 `OFF-192`/`OFF-138` · 待新会话 `OFF-231`）。交接 → `Unity/资料/完全复刻/交接_第二百六十八会话.md`。
> ⏭ **新会话第一件事**：读 `活状态表` ACTIVE；`OFF-230` 由用户验收（可补：账号登录后开房、好友挑战整局结算）；
>   `OFF-231` 按交接 §4.2 起手；`OFF-192`/`OFF-138` ⛔ 不主动开工；`LONG-04` 只提醒。

> 🆕 **2026-12-01 第二百六十七会话（APK 热更从未生效 · 重打 `20261201d` · 两端登录 · 核销 0 条 · ACTIVE 2→4）**：
> ① **热更根因**：`20261201c` 带 `--no-external` ⇒ 不读 `files/wfmain.js`，此前所有热更（含 JS 稳定化修复）都没跑过
>   （坑 **774**）；重打 **`20261201d`**（release、去掉 `--no-external`，845,336,755 B · md5 `21a51f06…`）装 A，
>   外部热更生效；**发人仍用 `--no-external`**。
> ② **JS 稳定化 6 处**（`duel` LAN 分支 + `CheckUserOnline` pin/判活 · `lansettings` alive · `alliance` aliveObj ·
>   `reconnect` probeHealth 自链式+看门狗 · `photon` 熔断计入 1025）+ 两个只读子代理审计（安装完整性可排除 / JS 风险）；
>   报告 `JS稳定性与安装完整性审查_1201.md`；坑 **771–773**。
> ③ **两端登录**：A `textile`（密码经管理员重置为 `warpforge`）→ 云同步/心跳/`CheckUserOnline` 实机通过；
>   PC `deviceb` 登录 + **修复伪重启后账户页空/无红字**（坑 **775**，DLL `2c359d46…`，game/game_b 已同步）。
> ④ 外部设备 553 份崩溃报告定性为 ART 噪声（报告 `外部设备crash2_553份报告分析_1201.md`，坑 **770**）。
> ⑤ **ACTIVE 2 → 4**：新增 **`OFF-230`**（PC↔安卓联机回归排查）· **`OFF-231`**（PC 存档冲突口径，对比安卓）
>   —— 新会话做；`OFF-192`/`OFF-138` 仍挂起。交接 → `Unity/资料/完全复刻/交接_第二百六十七会话.md`。

> 🆕 **2026-11-30 第二百六十五会话（`OFF-168` 核销后追加修复 · 大图「整幅缩进卡框」· 核销 0 条）**：
> ① 用户复验「插图仍超出卡框、问原版怎么处理」⇒ 取证：原版 `CardImageController.ChangeState(Big)` 用材质 `_Clamp_Range`
>   （**BIG = 0.75/0.89/0.25/0.10**，从 `GameAssembly.dll` 读常量）+ `frameMask`（只作用于 textBackground）**裁成矩形、不缩放**；
>   `bigSizeMultiplier = 1.27` ⇒ **卡框/插图 = 0.644 × 0.934**（实机 `CardFrame 351×509` / `CardImage 545²`），
>   旧遮罩按 prefab 0.817 × 1.185 算 ⇒ **窗口大 27%**（真根因）。
> ② 按用户口径「**整幅画缩小放进框里**」：`fit = 0.742`（插图内容/窗口）→ `CardImage.sizeDelta × fit` + 遮罩按 `rw/fit` 重建；
>   `frameMask.maskMaterial` + 1024² 窗口遮罩 + `renderQueue=3000` + `HardBlend/CutOff=0.5`；大图关 `Card Highlight And Shadow`
>   （SDF 高光会放大成彩色条纹）、非机械教卡再打开。
> ③ 实机：W01/W02 大图整幅缩进、无条纹；收藏网格小卡复位；原版卡大图 SDF 框正常
>   （截图 `_tmp_view/shots/off168_fix_1130/43/45/47/46/44/48`）。
> ④ **核销 0 条**（`OFF-168` 264 已核销，本会话为核销后追加修复，已落账：报告 §十一 · 坑 **761–763** · 历史 264 节「追加」）；
>   ACTIVE 仍 **2 条**（`OFF-192` · `OFF-138`，均等口令）。
> ⑤ DLL **`9247977fd07acf95d1cad2015e205cb5`**（game/game_b 已同步，**下次出包 `LONG-01` 必须重打**）；
>   交接 → `Unity/资料/完全复刻/交接_第二百六十五会话.md`。
> ⑥ 追加（用户同日两问）：**① 战场场景组成** → `报告/战场场景_组成_1201.md`（1 个烘焙场景 ≈80 个网格道具 +
>   天空/地面/建筑烘焙 3 张图集 + Scenario 灯光粒子 + BattlePrefab HUD；图集拼图/俯视布置图在 `_tmp_view/shots/arena_1130/`）；
>   **② 原版阵营大图回归** → PASS（`regress_1130/04/07/12`，MEC↔原版来回切都正常）。
>   ⚠️ 遗留（MEC 侧纯观感）：先开原版卡再开机械教大图时插图可能有彩色条纹（`regress_1130/03/05/08/10`），未定位、不影响原版卡。
> ⏭ **新会话第一件事**：等用户口令；`OFF-192`/`OFF-138` ⛔ 不主动开工；`LONG-04` 只提醒。

> 🆕 **2026-11-30 第二百六十三会话（两封初始邮件进 APK · APK `20261130a` · `OFF-229` 核销 · 测试账号核查）**：
> ① **两封初始邮件三处齐**：PC 内置（262）· 云端 `邮件箱/`（本会话部署，`/__mail` 实测 3 封）· **APK `mail.js` 内置**
>   （`builtinEvents` 三封；正文由服务端同一 `md_body_to_tmp` 生成；同 id 云端优先）⇒ 纯离线也能看到。
> ② **APK `20261130a`**（845,328,563 B · md5 `3b428f1974ea1ee94ec2fc909c8bf935` · release · 52 模块 · 断言 PASS）
>   → `安卓版/APK/` + **`打包专用文件夹/`**（用户点名复制）；⛔ **未真机验收**（用户「不必实机验收，我自己来看」）。
> ③ **`OFF-229` 核销**（用户「可以核销任务」）⇒ ACTIVE **7 → 6**（进行中 **0** · 挂起 6）；安卓 P2/P3 随任务关闭、真人对手不补测。
> ④ **测试账号核查**：云端 `accounts.json` 仅 `deviceb` / `textile` / `泉镜花` 三个 active，测试账号无残留
>   （`泉镜花` 用户 2026-11-30 确认「这个账号我建的」⇒ **保留**）。
> ⑤ 报告 → `报告/初始邮件进APK_1130.md` · 交接 → `Unity/资料/完全复刻/交接_第二百六十三会话.md`；
>   出包日志 `_tmp_view/build_20261130a.log`。
> ⑥ **2026-11-30 追加记账**：`20261130a` **用户已自验**（「我已检查」）· `OFF-162` **并入 `OFF-138`**（用户：「同一个任务」）·
>   `OFF-175` 选秀冲突模式 **用户「取消掉」⇒ 不做**（方案留档）⇒ ACTIVE **6 → 4**。
> ⑦ **`OFF-173`（手牌/卡池高光 SDF）已实现但用户复验「效果还是不行」⇒ 未通过，新会话继续（未核销）**：
>   `gen_mec_sdf.py` 生成 128² SDF（+ raw）接回原版高光链路、删「整框染色」补丁 ⇒ 光能出（手牌绿/卡池悬停蓝、框恒白），
>   但与原版仍有差距。现场并排对比调了 **9 轮**，当前口径（坑 **758**）：**内部实心 R=255**（光从卡框半透明边缘透出）、
>   外轮廓按**原版 SDF 纹理坐标 x 37..89 / y 25..106**、`GRAD 24.6`；游戏按整张 128 纹理拉伸（`sprite.textureRect` 不生效）。
>   ⏭ **下一会话第一件事 = 继续 `OFF-173`**（线索：原版/自绘 R 场同坐标差分 · 试 Sprite rect 路线 · 兜底用原版 SDF，见交接 §1.6/报告 §7.5）。
>   DLL **`c82ea41973f392a54839dd74e5cc5a31`**（C# 自此后未改，只换 SDF 资源；下次出包重打）· 坑 **755–758** ·
>   报告 `报告/OFF173_手牌绿光_SDF还原_1130.md`。
> ⏭ **新会话第一件事**：无进行中任务，等用户口令；ACTIVE **4 条** = `OFF-173` **待用户验收** + 挂起 3 条
>   （`OFF-192` · `OFF-138`（含原 `OFF-162`）· `OFF-168`）⛔ 不主动开工；`LONG-04` 云运维等用户开口（只提醒）。

> 🆕 **2026-11-29 第二百六十一会话（`OFF-229` PC 收口：P1 余项 · 联机本地侧动作同步 · 战斗帧率实测 · **核销 0 条**）**：
> ① **P1 余项完成**：`battle.start`（原子练习局）· `decks.list` · `battle.state.choosing/choices` · `battle.choose` · `battle.result`；
>   真机整局 E2E 3 局（换牌→最长 19 回合→PostBattle→胜负→点击回主菜单）。修 3 条：直开练习局必须设
>   `GameModes.CurrentPlayingEvent`（否则结算链不跑）· `battle.mulligan` 走 `MulliganManager.ProcessMulliganDone()`（否则「替换」按钮残留）·
>   结算后要等门关完（~11 s）再点击（`matchFinishedAndWaitingToLeave`）。
> ② **联机本地侧（PC 双开）打通**：出牌/技能 = `AI.ExecuteAction` + 原版 `CommunicateBattleAction`；**攻击 = 原版 `AddAttackAction` 入队**；
>   实测战将/小兵攻击 + 出牌 + 结束回合全同步、**0 弹窗**、回合连续推进。⛔ 不要手造 `PlayerAction` 手填 `num`（会 desync 弹「对手已离开」）。
> ③ **帧率实测**（用户问）：单实例战斗 120–141 fps、菜单 167–170；探针开销 0.17–0.25 ms/帧；双开每端 71–87 fps ⇒ `报告/PC帧率实测_1129.md`。
> ④ **安卓 P2/P3 用户定挂起**（「先别做，等我命令」）；**ACTIVE 仍 8 条**（进行中 1 = `OFF-229` · 挂起 7）；
>   `OFF-229` 余项：主动技能/地石联机实测 · 选牌窗正向路径（1v1 引擎不弹窗）。
> ⑤ 坑 **745–749**；DLL **`69566f47073941e555db4155b40aae4c`**（game/game_b 已同步）；交接 → `Unity/资料/完全复刻/交接_第二百六十一会话.md`。
> ⏭ **新会话第一件事**：读 `活状态表` ACTIVE；`OFF-229` 按余项继续（或等用户口令/安卓口径）；`OFF-195` 记得提醒。

> 🆕 **2026-11-29 第二百六十会话（`OFF-227`/`OFF-228` 核销 · 伪重启崩溃修复 · `OFF-229` Agent 操控 PC P0+P1 · APK `20261129c`）**：
> ① **`OFF-228` 根因+修复**：伪重启窗口里 1 Hz `cloudsave.mainMenuUp()` 对已销毁 `GeneralMenuController.Instance` 调 `get_gameObject`
>   （真机栈 `Component.get_gameObject+80`，线程 `gum-js-loop`）⇒ 托管异常冲出桥 ⇒ abort / Frida `siglongjmp` 崩；
>   修 = `WF.alive`（`op_Implicit`）+ 重启静默窗 15 s + dev `[SIG]` 信号追踪默认关（「卡 65%」元凶）。
>   验证：A dev 账号切换 **20/20**（abort/terminate/JMP 全 0）· 冷启动 **5/5** · release `20261129c` 伪重启 **10/10**，无新崩溃报告。
> ② **核销**：`OFF-227` + `OFF-228`（用户「直接核销掉任务，不必再验收」）⇒ ACTIVE 9 → 7；测试账号 `off228t` 已删（云端 purge + A 机 profile 清理）。
> ③ **APK `20261129c`**（845,324,467 B · md5 `b752d4f0a9e347570799f17300b611bf` · release · 52 模块 · 断言 PASS）→ `安卓版/APK/` + `版本记录.md`；A 机已装。
> ④ **`OFF-229` 新任务（Agent 操控）**：三路只读调查 + 方案 `方案/Agent可控_方案_1129.md`；用户拍板 **PC 先行 · HTTP+CLI · 含在线联机（只驱动本地玩家侧）**。
>   PC **P0+P1 已落地并真机验证**：`AgentBridgeProbe`（`127.0.0.1:8767` HTTP/JSON）+ `wf_agent.py` CLI（tree/find/click/wait/shot）
>   + `battle.state/act/end_turn/mulligan`（练习局：9 个合法动作 → 出牌 手牌 5→4/场上 0→1 → 结束回合 turn 1→2）；演示 `wf_agent_demo.py`。
>   余项：安卓 P2（UI 通道）/ P3（战斗动作）· `battle.start` · 天赋/多选一 · 在线联机本地侧验证。
> ⑤ 新坑 **740–744**（Frida 勿挂 `__cxa_throw` · JS `try/catch` 接不住托管异常 · Il2Cpp `GetWorldCorners` 恒 0 · 全树扫描三条性能红线 · 手写 HTTP 单线程 accept 卡死）。
>   PC DLL **`3ad731f72f91ee3c04bb44484c889cb2`**（**下次出 PC 包 `LONG-01` 必须重打**）；交接 → `Unity/资料/完全复刻/交接_第二百六十会话.md`。
> **ACTIVE 8 条**（进行中 1 = `OFF-229` · 挂起 7）。

> 🆕 **2026-11-29 第二百五十九会话（`OFF-227` 用户 3+6 条 · 云端部署 · 许可不限制 · APK `20261129b`）**：
> ① **登录窗按钮恒亮**（原版按「名字>4/密码>5」置灰 ⇒ 短名字合法账号点不动；安卓 `accounts.js` + PC `ServerLinkProbe` 三方法后置 + Open 后置强制）·
>   **游客账户页恒「未连接服务器」**（不再按 `/__health`）· **账户页去掉外部连接图标**（`socialMediaLinks`+`twitchLink`，两侧）；
> ② **管理网页「删除账号」**：`admin_delete_account`（任意状态 → 标记 deleted → 级联清存档/好友/联盟/players → 移除账号行）+ 页面两处按钮；
> ③ **云端已部署** `server.py` **`5193ae91…`** / `admin_page.html` **`78e8b890…`**（备份 `*.bak_20261129_off227`）；
> ④ **许可次数不限制**：`AGENT_DEFAULT_MAX_REQUESTS=0` + `op=setmax` + `agent_admin.py setmax`；两枚 active token 已设 0；
> ⑤ **APK `20261129b`**（845,320,371 B · md5 `7badbee4…` · release 52 模块 · 断言 PASS）已装 A 并冒烟 PASS，已复制 `打包专用文件夹/`；
> ⑥ 注册/登录/游客切换/再次登入真机验通、测试账号已删（数据层全对）；⚠️ 切换后的 `RestartSession` 仍有**既有**崩溃（坑 733，需手动重开 App）；
> ⑦ **`OFF-226` 回退房真机复跑 PASS**（小冲突 → `lan-fixed-d30ea1b8`，draft 对照 `lan-draft-d30ea1b8`）·
>   **`LONG-01` PC 便携包重出**：`打包专用文件夹/WarpforgeOffline_便携版_20261129/` + `Warpforge离线版1.2.zip`（2,737,041,983 B · md5 `a23518aa…`），prepack **PASS 37 / WARN 2 / FAIL 0**（S7 0 差异），包内冒烟进主菜单；
> ⑧ 坑 **738/739** · 报告 `报告/OFF227_账号连接状态与登录按钮_1129.md` · 交接 `交接_第二百五十九会话.md`。
> ⑨ 🆕 **`OFF-228`（伪重启崩溃）已出修复方案，⏭ 下会话执行**：崩溃 = `siglongjmp` 全 0 jmp_buf（Frida 17.27.4）；
>   触发源 ≈ 重启窗口里 1 s 定时器对**已销毁** `GeneralMenuController.Instance` 调 `get_gameObject()`（桥裸调不捕获托管异常）。
>   方案 → `方案/OFF-228_RestartSession崩溃_修复方案_1129.md`（P0 探针 → P1 `WF.alive` → P2 静默窗 → P3 验证 → P4 relaunch 兜底）。
> **ACTIVE 9 条**（进行中 2 = `OFF-227` 待验收 · `OFF-228` 待执行 · 挂起 7）。

> 🆕 **2026-11-29 第二百五十八会话（核销 5 条 · `OFF-220` 对拍 + `OFF-226` 选秀联机 · 许可文件 · APK `20261129a`）**：
> ① **`OFF-220` 核销**：PC 内置 C# 与 `server.py` 对拍 S7 `DIFF(clean)=0`；**过半差异是 `server.py` 自身 bug**（`ranked_check_season` 错放进 `Handler`、线上同 md5 也带）→ 移回 `State`，云端已部署 **`bfafb4d5…`**（备份 `server.py.bak_20261129_off220`）；另修 `time`/`FriendsData`/`VictoryCounters`/`HighestEloSeason`/`MainCampaignData`。
> ② **`OFF-226` 核销**（用户「可以核销了」）：选秀联机 —— 代码 4 处（`matchbot.js` playMode=7 强制 false · `photon.js` 回退房按模式分开 · `mmqueue.js` matchType 兜底 · PC `MatchClientProbe` +7），DLL **`b6cb3923…`**；**单机 + 双机（A+PC）真机 PASS**（draft 队列配对 `match=2f902c4b` · 同局 · 回合同步）+ 人机兜底 + 结算（`DraftMatchFinished 0/1/0`）。方案 `方案/OFF-226_选秀联机_方案_1129.md` · 报告 `报告/OFF226_选秀联机_硬化与单机验证_1129.md`。
> ③ **`OFF-217`/`OFF-218` 核销**（用户验收）· **`OFF-178` 核销**（覆盖目标 `OFF-194` 已完成）。
> ④ **交付**：服务器许可文件 `打包专用文件夹/服务器许可_agent-e75469d68bc7_20261129.md`（token active · 30 天/500）· release APK **`20261129a`**（md5 `4325d7ed…`）进 `安卓版/APK/` + `打包专用文件夹/`。
> ⑤ 坑 **736**（server.py 方法放错类）/ **737**（A 机点击坐标偏移）· 报告 `报告/OFF220_内置服务端对拍追平_1129.md` 等 · 交接 → `Unity/资料/完全复刻/交接_第二百五十八会话.md`。
> **ACTIVE 9 → 7**（进行中 0 · 挂起 7：`OFF-195`/`OFF-192`/`OFF-138`/`OFF-162`/`OFF-168`/`OFF-173`/`OFF-175`）· 无进行中项 · `OFF-195` 要求提醒。
> ⏭ **新会话第一件事**：无进行中任务，等用户口令；`OFF-195`（发许可 / 巡检）记得提醒。

> 🆕 **2026-11-29 第二百五十七会话（`OFF-225` Phase 5 剩余回归全部通过 ⇒ 核销 · 正式包 `20261128j2`）**：
> ① **`OFF-225` 核销**（用户「可以核销」）⇒ **ACTIVE 10 → 9**（进行中 1 = `OFF-220` · 挂起 7 · 覆盖 1）。
> ② 回归结果：**单机**（发现并修掉「人机局被我们自己的断线窗强判负」，坑 732）· **PC 客机**同房+双向回合+投降结算 PASS ·
>   **关房/端口释放** + **重启重开房** PASS（⚠️ 关房清空房间密码）· **登录账号自动关房切 cloud** 功能 PASS（坑 735：
>   伪重启后不再跑 `WFLan.refresh`，修为「登录先关房 + 伪重启后补算」）· **B 机**同房/关房掉线提示/重启回连 PASS。
> ③ **伪重启不稳定（坑 733）归因**：不开房 6/6 正常、开房 2/6 卡死；**禁用 Photon 重连仍 2/6**、**256 之前的旧 JS 同样失败**
>   ⇒ **既有问题、非近期改动**；用户 2026-11-29「算了，小概率」⇒ **不追**；诊断探针已撤。
> ④ 正式包 **`20261128j2`**（release · 断言 PASS · 52 模块 · md5 `b632adf8…`）已装 A/B；测试账号 `s257test` 已删除并 purge。
> ⑤ 记账：`OFF-219` 并入 `OFF-195`（云服务器运维：巡检 + 许可文件发放，**用户要求提醒**）。
> ⑥ 坑 **732–735**；报告 → `报告/OFF225_Phase5回归与修复_1128.md`；交接 → `交接_第二百五十七会话.md`。
> ⏭ **新会话第一件事**：`OFF-220`（PC 内置 C# 服务端对拍，判据 `prepack_check` S7 = 0 差异）。

> 🆕 **2026-11-28 第二百五十六会话（`OFF-225` Phase 4 完成 · Phase 5 两机通过 · 正式包 `20261128j`）**：
> ① **Phase 4 完成**：Android 侧房主可编排 —— 新 `MiniHttpServer`（替 `com.sun.net.httpserver`）· `LanHostServer.Host`（start/stop）·
> `LanHostControl`（开/关/查房 + 局域网 IP）· `WfBridge` 的 `wfq/lan_cmd.json → lan_status.json`；支持页「开房」按钮（四按钮同行 + 自建点击层）。
> ② **Phase 5 通过**：A 房主 + B 第二台手机（均游客）→ `/__mm` 配对 **242 ms / 2.1 s**、同房 `players=2`、`verify/ready` OK、**回合双向同步**。
> ③ **正式包 `20261128j`**（845,320,371 B · md5 `b0b061d1c7dc7a2ca52650d52be02f7b`）已装 A/B（release，热更失效，坑 709）；`g/h/i` 作废。
> ④ 用户 UI 两条：账户页红字两态 **「已连接服务器 / 未连接服务器」**（已做）；模式卡「结束于」只在小冲突/经典显示——实现后判定不稳，
>   用户「算了，别管了」⇒ **已回退原行为**（`eventdate.js` 保留 `HIDE_OTHER_CARDS=false`）。
> ⑤ 新坑 **727–731**（按钮点击区 / Photon 双断开+JS 线程 / 非 tab 挡射线 / adb 路径 / push_js 旧 JS）；报告 → `报告/OFF225_Phase4_APK集成与两机联机_1128.md`。
> ⑥ **本会话整条核销 0 条**（ACTIVE 10 不变：进行中 `OFF-220` · `OFF-225`）；`OFF-225` 剩 PC 客机回归 / 关房·重启·单机回归 / 用户验收。
>   交接 → `Unity/资料/完全复刻/交接_第二百五十六会话.md`。

> 🆕 **2026-11-28 第二百五十五会话（`OFF-223` 核销 · 用户三件落地并部署 · `OFF-225` Phase 0–3 完成）**：
> ① 用户：「`OFF-223` 手机当房主，这个不使用 Termux 了，这个任务是不是应该核销了」⇒ **`OFF-223` 核销**
>   （Termux 路线终止；「两台手机不用 PC 互连」转 `OFF-225` Phase 5）。
> ② 用户三件：**PC 录像上传**（`RecordingUploadProbe`，仅账号档、`/__rec`、账本 `<rid>|<pid>`）·
>   **战斗记录时间**（PC/安卓写 `time` + PC 回填；`battles_list` 时间优先，`days>0` 时无时间的行不列出；管理页默认「全部时间」）·
>   **清除已删账号**（`admin_purge`）。云端已部署：`server.py` `1f549860…` / `admin_page.html` `fdd34a3d…`；账号 **7 → 2**。
> ③ **`OFF-225` Phase 0–3 全完成**：取证（`op_surface`）→ Java 协议栈（载荷 1000/1000、报文 68/68）→
>   Java 服务端（自检 18/18、真机 PC+A 机同房回合同步）→ LAN HTTP（29/29、**Java-only 房主真机通过**）。
>   修掉两个协议 bug（DH 响应载荷；空 Slice 丢声明元素类型 = 真机「等待敌人」根因，坑 726）。
> ④ **ACTIVE 10 → 9**（进行中 1 = `OFF-225` · 挂起 7 · 覆盖 1）；下一步 = **Phase 4 集成 APK**（用户定「剩下的新会话继续」）。
>   交接 → `交接_第二百五十五会话.md`；报告 5 份（服务器核查复核 / PC录像上传与时间 / Phase0 / Phase2 / Phase3）；坑 724–726。
> ⑤ **ACTIVE 10 → 9**（进行中 1 = `OFF-225` · 挂起 7 · 已被覆盖 1）；本会话从 `OFF-225` Phase 0 取证起手。

> 🆕 **2026-11-28 第二百五十四会话（`OFF-221`/`OFF-224` 核销 · `OFF-223` Termux 真机 · `OFF-225` 方案 · 坑 718–723）**：
> ① ✅ **`OFF-221` 核销**：A 机真打一局 → 430 落盘 → 重启后回放可播 → 登录测试账号上传 `/__rec` → 云 `/__battles` `replay=true`；
>   测试账号已删、设备还原。② ✅ **`OFF-224` 核销**（用户「分开、不做一键复制」「PC 侧都做」「部署」）：安卓 `profiles.js`
>   （身份键 `guest`/`acct-<pid>`）+ PC `StateProfiles.cs`（含 `.bak`）+ 服务端注册**一律新 pid**，**云端已部署**
>   （`server.py` `bac944d9…`）；两端真机验：游客/账号档互不继承，PC 登录窗新增「游客模式」（退出回游客）。
> ③ 🟡 `OFF-223` **Termux 真机实通**（A 机房主 + PC 客机配对/同局/回合同步；两台手机互连待第二台设备）。
> ④ 🟡 `OFF-225`（内置手机房主）**方案已出** → `方案_内置手机房主_1128.md`（Java 重写服务端子集，不需要 Gradle/NDK）。
> ⑤ 坑 710（release 缺「在线对战」卡）用户定**别管**。**ACTIVE 12 → 10**（进行中 2：`OFF-223`/`OFF-225`）。
>   交接 → `Unity/资料/完全复刻/交接_第二百五十四会话.md`。

> 🆕 **2026-11-28 第二百五十三会话（OFF-221 战斗回放 / OFF-222 支持页 / OFF-223 手机房主）**：
> ① **`OFF-221` 战斗回放已完成**（只剩真打一局端到端）：结算 430 落 `files/wf_rec/`、440 取回并**能播**、
>   620/650 回显；`replaysVersion` 补非空（可点判据是 `replaysVersion != ""`，不是 `recordingIndex`）；
>   登录账号才上传 `/__rec`（游客/LAN 只本地）。云端 `server.py` **`a6019c78…` 已部署**（备份 `…bak_20261128_1134_replay`）。
> ② ✅ **`OFF-222` 已核销**：设置→支持页原版内容**稳定隐藏**（PC 0.5 s 补隐 / 安卓递归+每次打开+1 s 补隐）；
>   IP 输入框下方按钮行三个并列 **确定 / 连接测试 / 填入IP**（只认局域网 IP，PC 保留端口）。PC DLL **`7c060cb9…`**；
>   安卓 **`20261128e`**（md5 `413b426d…`）已装 A 机。
> ③ 🟡 **`OFF-223` 手机房主（用户说「新会话再做」）**：房主 = `server.py --lan` + Photon 服务端，APK 只有客户端 ⇒
>   两手机单独不能互连。已交付 Termux 包 `05_工具/lan_host/安卓房主_Termux/` + `打包专用文件夹/Warpforge手机房主_Termux_20261128.zip`
>   （包内 server/photon PC 上已验，Termux 真机未验）；APK 内置房主 = Photon 服务端移植，新工程未做。
> ④ **Agent** `agent-0f9e9ad15ff9` 已按用户口径**预批准**（active 到 2026-12-28 11:34 · 500 次）。
> ⑤ **ACTIVE 12 → 10**（进行中 2：`OFF-220` / `OFF-223` · 挂起 7 · 覆盖 1）；`OFF-221` 完成待端到端、`OFF-222` 已核销；
>   坑 **711–717**；交接 → `Unity/资料/完全复刻/交接_第二百五十三会话.md`；报告 3 份（`OFF221_…` / `OFF222_…` / `OFF223_…`）。

> 🆕 **2026-11-28 第二百五十二会话（B4 修复 / currency.js 退役 / PC 账号+战斗记录+一次性 Agent / PC 出包 + APK 出货）**：
> ① ✅ **`OFF-194` 核销**（B4 查明**不需要资产生成**：配置来自 `InitializeLiveOps.TitleData`，真缺口是 `PointsConfig.CampaignPoints`；
>   `currency.js` 已退役）· ✅ **`OFF-203` 核销**（① PC 推送更新 `PcUpdateProbe`+启动器 `ApplyPendingUpdates`；② 伪重启 6/6；③ 出包）·
>   ✅ **`OFF-217`**（PC 账号 = 玩家名+密码，同/异 pid 登录均真机验）· ✅ **`OFF-218`**（`/__battles` + 管理网页「战斗记录」，云端已部署）·
>   ✅ **`OFF-219`**（一次性限权 Agent token，文件在打包文件夹，**未激活等我们批准**，云端已部署）。
> ② **ACTIVE 只剩 9 条（进行中 1：`OFF-220`）**：`OFF-220` = PC 内置 C# 服务端与 `server.py` 对拍追平（出包时 `prepack S7` 暴露 8 处差异；
>   **不是功能故障**，正常启动用内置数据）。其余 7 条挂起 + 1 条覆盖。
> ③ 产物：PC 包 `打包专用文件夹/WarpforgeOffline_便携版_20261128/` + `Warpforge离线版1.2.zip`；APK `20261128a`（md5 `489ba6bb…`）
>   已放 `安卓版/APK/` 与 `打包专用文件夹/`；旧 APK 清理 **159 个 / ≈134 GB**；DLL `af9fb37d…`。
> ④ 待查：release APK 主菜单缺「在线对战」卡（坑 710）。交接 → `Unity/资料/完全复刻/交接_第二百五十二会话.md`。

> 🆕 **2026-11-26 第二百四十七会话（跨玩家 Elo 部署验证 · 赛季四桶 · 防御卡 · G15 服务端切片 · **`OFF-209` 核销**）**：
> ① ✅ **`OFF-209` 整条核销**（用户「检查任务是否核销、已完成任务落账」）⇒ **ACTIVE 13 → 12**；唯一遗留
>   「`RankedApi.java` 下沉」是架构项，**转入 `OFF-194` F3**。明细 → `历史/任务_离线原版_已核销明细_20261108.md` 247 节。
> ② **主线上最要紧的**：**暂停升段默认开**（三处开关）；**G15 会话令牌只做了服务端**（`SessionStore` + `resolve_caller` +
>   `/__acct?op=login|guest` + 四个接口按会话认 pid，老客户端灰度），**未部署、未做客户端接线** ⇒ 新会话先做 `src/session.js` 接线，
>   再**请用户点名授权**部署云端。
> ③ **已部署的云端 `server.py` = `be0ae506…`**（246 跨玩家 Elo + 暂停期段位封顶）；本地 `server.py` 已含 G15（**领先云端**），
>   下次部署会一并上，先备份。**暂停期 presence 分对外一律 0**（存储真值保留）。
> ④ **业务口径**：暂停升段期间**别人看到的段位也是铁 I**；战绩照记、四桶（经典/小冲突 × 排位/非排位），`rating` 仍 0。
> ⑤ **用户新要求已做**：初始/预组卡组每套都补**防御卡**（安卓 `DecksApi.fillDefense`；PC 已有）⇒ 不再弹「未分配防御张牌」。
>   单测 18/18；**Java 层 ⇒ 下一个 APK 才生效**（用户：不单独验收，出包后顺手验）。
> ⑥ 🔴 **新坑 667/668**：安卓 `pullDir` 丢评分字段（他人资料页永远 0，已修）；偶发 `duel.js httpGet` 的 `Il2Cpp.perform`
>   永久不返回（JS 循环没冻、8 s 锁自愈）；⚠️「A 机按钮失效」**是我点错坐标**，真值是 开关 `(575,1515)` / 排行榜 `(500,1695)` /
>   战斗 `(2490,1635)` —— **量坐标必须裁图换算、等窗口动画停稳**。
> ⑦ DLL 本会话未改，仍 `3aaa6c38…`；交接 → `Unity/资料/完全复刻/交接_第二百四十七会话.md`；报告三份
>   （`OFF209_跨玩家Elo部署与赛季战绩_1126.md` · `OFF207_G15会话令牌_服务端_1126.md` · `OFF207_初始卡组防御卡_1126.md`）。
> ⏭ 新会话第一件事：**G15 客户端接线**（`src/session.js` + 各请求带 `sess`）→ 获授权后部署；再按 ACTIVE（`OFF-194` F3 / `OFF-207` 阶段 2 / `OFF-203` 等用户）。

> 🆕 **2026-11-26 第二百四十六会话（事件日期化 · 暂停升段+赛季战绩 · G3 好友 · 跨玩家 Elo 代码）**：
> ① **事件「结束于」改成日期**（用户口径：不搞倒计时）：PC `Probes/EventDateProbe.cs` · 安卓新模块 `src/eventdate.js`；
>   小冲突/经典 = 2027年2月28日；`Nullable<DateTime>` 读不出 ⇒ 用「服务器时间 + 倒计时文本时长」反推（坑 665/666）。
> ② **暂停升段**（三处开关：安卓 `PAUSE_PROMOTION` / PC `PromotionPaused` / `server.py RANKED_PROMOTION_PAUSED`，改 false 恢复）；
>   战绩照记，按赛季 + **经典/小冲突 × 排位/非排位** 四桶留档（`seasons["1"].classicRanked …`）。
> ③ **`OFF-207` G3 完成**：好友表以服务端为准（别人删我也会消失）+ PC 登录回灌 `UserData.FriendsData`。
> ④ **`OFF-209` 跨玩家 Elo 代码完成**（presence 带 rating；PC/安卓读取）——**云端未部署**（用户已授权，新会话做）。
> ⑤ **`OFF-206` 用户要求暂停**（不做在线对战模式卡）；整条核销 **0 条**（ACTIVE 13）。
> 交接 → `Unity/资料/完全复刻/交接_第二百四十六会话.md`；坑 **659–666**；DLL `3aaa6c3807a30a8df06e42dadb5b7d19`。
> ⏭ 新会话第一件事：**部署云端 `server.py`** → 验「A 看 B 资料显示 B 的段位」+ 赛季战绩落盘；再继续 `OFF-207` G15/P1。

> 🆕 **2026-11-26 第二百四十五会话（PC 排位结算 · 开关/显示修复 · 赛季掉段 · 统计口径 · 云端两次部署）**：
> ① **PC 排位结算补齐**：新增 `Server/Ranked.cs`（与 `server.py`/安卓 `ranked.js` 同口径：Honours + 护盾 + Elo + 阵营分），
>   接进登录统计 / `GetLeaderboard` / `InitializeLiveOps` / 1089·1105·1111 结算；PC 真机段位块 / 排行榜 7 人 / DEFEAT「-1」；
> ② **小冲突「未排名/排名」真生效**（以前两边硬编码 `isRanked=true`）：PC `RankedModeProbe` + 安卓 `ranked.js` 读
>   `GameStaticData.unrankedFastMode`；安卓修掉「`Clicked()` 翻成经典事件」（坑 655）；
> ③ **传奇段 −2380 → 120**：PC 关 `ZeroBasedRank`，安卓钩 `RankingDisplay.Initialize` 补 points（坑 656）；
> ④ **赛季结束掉段**（用户定）：Iron–Diamond 掉 2 小段 · 传奇 >门槛+500 归到传奇起点 120、否则 Diamond 4 ·
>   赛季结束 **2027-02-28**（4 个排位事件 endDate）· 三处同口径 + 单测（Python 15 / JS 12 条 PASS）；
> ⑤ **统计口径**（用户定）：只记经典+小冲突且对手=AI、排位/非排位分开；PC 补 `Server/BattleStats.cs`；
> ⑥ **云端部署完成**（用户授权，两次）：`server.py` md5 `f23dd34f…`；模板 4 个 endDate 已上；
> ⑦ **整条核销 0 条，ACTIVE 仍 13**；报告 `OFF209_PC排位结算_1126.md` / `OFF211_战斗统计口径调整_1126.md`；
>   方案 `方案_赛季结束掉段_1126.md`；坑 **655–658**（658 = 假服务端时钟冻结，用户定**不修**）；
>   交接 → `Unity/资料/完全复刻/交接_第二百四十五会话.md`。
> ⏭ 新会话第一件事：A 机真机验 `OFF-206` 阶段 0 的「房间玩家属性」→ 再按 ACTIVE 继续（`OFF-209` 跨玩家 Elo / `RankedApi.java`）。
> （244 会话：`OFF-214` 核销 · 选秀入口页修复 · 账号名=玩家名 → 见 `交接_第二百四十四会话.md`）

> 🆕 **2026-11-26 第二百四十三会话（OFF-208 核销 · OFF-214 小冲突段位 PC 完成/安卓暂停 · OFF-209 弹窗模板+赛季护盾）**：
> ① **`OFF-208` ✅ 核销**（用户：「这个问题我请别人解决」）⇒ ACTIVE 15 → **14**；
> ② **`OFF-214` PC 已实现并真机验**（`Probes/SkirmishDivisionProbe.cs`，紧凑横条 `[铁 I][徽章]`）；
>   安卓做到「`ComponentReference<RankingDisplay>.Load()` 加载成功」，卡在 frida 字符串带引号（`cleanStr` 一行）；
>   🔴 用户叫停「先记着任务，以后再搞」⇒ **两边默认关、游戏已恢复原样**；
> ③ **`OFF-209` 升段弹窗**：三条事件模板补 `EventComponents[Popup=12]`（`c3ea6a2c…`），dist/data.js/WfOfflineData 已同步；
>   **真机未验**（需胜利越段，输局被保护 `25→25`）；**赛季护盾**（Legendary 每阵营每季 2 个）已实现，两侧单测全 PASS，
>   **未推 A 机/未部署云端**。
> 交接 → `Unity/资料/完全复刻/交接_第二百四十三会话.md`；坑 **637–641**。
> ⏭ 新会话第一件事：推 A 机 JS（护盾+forceWin 诊断）→ 用 `forceWin`/44→45 验升段弹窗；再继续 `OFF-206` B/C。

> 🆕 **2026-11-26 第二百四十二会话（OFF-213 多阵营战役 · OFF-212 锻造厂满级 · OFF-215 货币空节点修复）**：
> ① **`OFF-213` 多阵营战役 ✅ 核销**：13 阵营 × 47 节点 / 33100 满级，背景/饰品/卡包/通配符用真实资产；
>   `tools/gen_campaign_tracks.py` 幂等；PC + A 机 13 家可切、资料页「当前战役 47」。
> ② **`OFF-212` 锻造厂 ✅ 核销**（用户「锻造厂也满级，多出的锻造点别管了」）：13 阵营 × 50 档、
>   `currentPoints=25490` / `rewardsCollected=50`；阈值 `t(i)=10*(i*i+i-1)`（10/50/110 与实拍吻合）；5 档奖励循环；
>   `tools/gen_forge_tracks.py` 幂等；PC + A 机「等级 50/50」、资料页 50。
> ③ **`OFF-215` 货币空节点 ✅ 核销**：根因 = Currency SO 无 `uniqueId` ⇒ `LoadableReference` 解析不到 ⇒
>   `RewardInfo.Item=null` ⇒ `CampaignNode.Setup` 不调 `ItemDrawer.Draw`；
>   PC `Probes/CurrencyReferenceFixProbe.cs` + 安卓 `src/currencyref.js`；PC/A 机节点显示**红水晶**。
> ④ **战役节点奖励是服务端下发的**（`CampaignEventData.Nodes`；`Graph` 是 `[JsonIgnore]`；打包资产无 `Nodes`）——
>   本地 47 节点奖励是编辑器占位值；`OFF-210` 的「真实奖励」说法已在 `OFF215_战役空节点_诊断_1126.md` §七 降级说明。
> ⑤ 用户口径：**玩家等级始终 1 级**；本次会话内决策点按建议执行（**仅当次，以后仍需先问**）。
> **本会话核销 3 条（`OFF-212`/`OFF-213`/`OFF-215`）**；ACTIVE **18 → 15**；
> 交接 → `Unity/资料/完全复刻/交接_第二百四十二会话.md`；坑 **633（更新）/634–636**。
> ⏭ 新会话第一件事：按 ACTIVE 继续 `OFF-206` / `OFF-209`；`OFF-214`（小冲突段位）待实现；`OFF-208`/`OFF-203` 等用户。

> 🆕 **2026-11-25 第二百四十会话（排位荣誉制+Elo · 小冲突排位 · 资料页真实化 · 战役方案）**：
> ① **排位规则改成原版口径**（🟢 官方 FAQ/Steam 公告）：**7 大段 × 5 小段 = 30 级 + Legendary**；
>   Iron–Diamond 用 **Honours**（胜 +1 / 负 −1 / 3 连胜起每胜 +2 · 每级 2/3/4/5/5/5 · Iron/Bronze/Rank1 保护）；
>   **Legendary = Elo（K=32，🔶 官方未公布）**；`rankedRanks` 换成 **31 行累计荣誉 0…120 / `legendaryElo=120`**。
> ② **小冲突也是排位**（`RankedFastMode`）：排行榜 **`MaxFastRating`**、分支 1111、独立状态 `ranked_fast`；
>   小冲突窗口本身是里程碑进度条（无段位控件），**段位在资料页**（当前排名取活动优先级 50>40）。
> ③ **资料页**：自己的资料窗是 `LocalPlayerInfo`（不走 `GetPlayerProfile`）；「常用战将」=`VictoryCounters`
>   胜场最多的战将（**空表 NRE**，已用 `_send_ok` 统一兜底）；真机「银 I / 银 II / 卡尔加 胜利:5」。
> ④ **`OFF-210` 战役方案成文**（奖励页第三页签 · 47 节点 · 满级 = NodesCollected 47 + 点数 33100）；**未实现**。
> ⑤ 坑 **626**（安装器可 `uiautomator dump` 驱动）· **627**（默认禁机器人会挡经典「人机」）· **628**（临时关开关后立刻还原 ⇒ 黑屏）。
> **整条核销 0 条（ACTIVE 15）**；交接 → `Unity/资料/完全复刻/交接_第二百四十会话.md`。
> ⏭ **新会话第一件事**：`OFF-210` 先加战役页只读探针 → 再按方案实现；随后 `OFF-206` 资料余项 / `OFF-209` 阶段 3。
>
> 🆕 **2026-11-25 第二百三十八会话（JS 冻结根因修复 · 卡组保存链路 · OFF-205 双点 · dev 包 f238b）**：
> ① **A 机「卡 65%」根因定位到 frida-gum 源码级**：`Process.enumerateThreads()` → `gum_process_modify_thread`
>   （socketpair + clone 单线程子进程 + PTRACE_ATTACH；子进程卡住 ⇒ 调用线程永久阻塞在 socket read）。
>   主犯 = `[ALIVE] … threads=`（dev 每 3 s，跑在 JS 事件循环线程）；四处全改 `/proc/self/task`，
>   **运行路径禁止 `Process.enumerateThreads()`**。真机 **冷启动 20/20 + 伪重启 6/6 PASS**，`js_dead` 不新增、`pidof` 单 pid。
> ② **卡组保存「没反应」**：原版 = `ValidateDeck → UploadDeck`（不完整不能存）；我们保留本地优先 + ≤2 s 云同步。
>   根因 = 邮箱登录 `LoginWithEmailAddress` 不在 `DecksApi`/`inv.js`/`friends.js` 白名单 + 模板残留 28 张 `Offline Saim-Hann`；
>   已修，13 套 30 张初始卡组出现，保存 / 重启 / 云端 **rev=130** 全 PASS。
> ③ **OFF-205**：A `netgate.js` 恒返回可达（飞行模式待 USB）；B 合成测试无双窗（暂不抑制，真断网待复核）。
> ④ **OFF-204**：已登录账户页 UI 修好（延迟回写 `playFabEmail` + `AccountTab.Refresh`）；剩删除链路 / 重装 / 正式包。
> ⑤ **整条核销 0 条（ACTIVE 仍 13）**；坑 **614（已复验）/615/616**；交接 → `Unity/资料/完全复刻/交接_第二百三十八会话.md`。
> ⏭ **新会话第一件事**：OFF-205 A 飞行模式（需 USB）+ B 真断网；OFF-204 redfox 删除链路 → 重装=游客（先问用户）→ release 包。

> 🆕 **2026-11-24 第二百三十六会话（阶段 F2 三项下沉 Java · 启动等待改「按实际就绪」· 最终包 `20261124p`）**：
> ① **F2 先做的三项全部完成并真机验证**：**成就**（`StateApi` + `StateStore` + `JsonSpan`；`achievements.js` 不随包；
>   成就页显示 Java 写入值 **77/1000**）· **商店购买/两段式开包**（`ShopApi`；`shop.js`/`shop_data.js` 不随包；
>   游戏内「购买→开包→5 张卡」+ 重启 `purchases=2`）· **卡组 CRUD + 登录注入**（`DecksApi`；`decks.js`/`starterdecks.js` 不随包；
>   列表 13 阵营 + 注入卡组可见；重启持久）。数据源进包 = `assets/wf_shop.json` / `assets/wf_decks.json`（构建断言）。
> ② **启动门改「按实际就绪」**（用户口径「根据实际，不要固定数值」）：`libil2cpp + global-metadata + (UnityMain|UnityGfxDeviceW)`
>   + **最短 3 s**（原固定 10 s；低内存 12 s 档已删）；`--floor-ms` 实验开关。A 机：JS 3.0 s 开工、首个请求 11.3 s ⇒ 余量 **1.3 s → 8 s**，
>   同门 **8/8**、进主菜单总墙钟不变。⚠️ Unity 线程 1 s 就出现（不能当「初始化完成」）；`nativeRender` 本机挂不上（坑 546）。
> ③ **等待界面保持原版**（用户 2026-11-24 定：不改 0% 上面的文字）：中间那版「隐藏空面板 + 写『正在准备…』+ 自动重试」**已全部撤掉**；
>   实测从 JS 调 `LoginManager.RetryLogin()` 会**卡主线程**（坑 607）。迟到时交给玩家点原版「重试」。
> ④ **包 `20261124p`**（844,930,489 B · md5 `7e755ae01d077b21494fd5f4deef457f` · **41 模块**）已放 `安卓版/APK/`，A 机已装、冷 3/3。
> ⑤ **坑 603–607**：方法名在路径里 · 状态键单一写者 · 墙钟余量 · `FindObjectOfType` 必须泛型 inflate · `RetryLogin` 卡主线程。
> ⑥ ⚠️ **未验**：游戏内「编辑卡组 → 保存」按钮当时点了没反应（写接口已用同形状请求验过）。**本会话整条核销 0 条（ACTIVE 仍 11）**。
> 报告 → `资料/离线原版/报告/OFF194_阶段F2_{成就,商店,卡组}下沉Java_1124.md` · `OFF194_启动等待自适应_1124.md`；
> 交接 → `Unity/资料/完全复刻/交接_第二百三十六会话.md`。
> ⏭ **新会话第一件事**：补验「编辑卡组→保存」；继续 F2 余项（好友/联盟列表）→ F3 → B4；外部设备等用户日志。

> 🆕 **2026-11-24 第二百三十五会话（阶段 B1 catalog 本地化 · 阶段 F1 云存档 Java 同步 · 包 `20261124m`）**：
> ① **B1**：catalog 87 bundle = **84 本地 + 3 CCD**（allcards/alternateartstyles/localization）；出包时只改这 3 条并
>   **crc 归零**（坑 599）；`build_app.verify_catalog()` 产物级断言；`xform.js` 转**兼容垫片**（热更不换 catalog，≤g 老包仍依赖，坑 600）。
> ② **F1**：新增 `java/.../CloudSync.java` —— 启动最早期（Unity 读档前）处理「无同步标记 + 云端有档」：
>   本地先备份 → 应用云端 → 写标记（files 缺时用 Android/media 镜像，**先恢复再比较**，坑 601）。真机 `[SAVE-J]` 早于 JS 阶段 A 10 s。
> ③ **B2/B3 数据级证伪**（PlayFab URL 是代码派生；Photon 走 region 名字服务器）⇒ **不再改资产**，长期走阶段 C 原生钩子。
> ④ **真机 A**：`env5`（无 xform 对照）9/9 · m 冷启动 **8/8**（env 11.6–12.1 s）· 卡牌页完整 · F1 两条路径 PASS。
> ⑤ **最终包 `20261124m`**（844,918,070 B · md5 `c490abc16ce66f3264564c21d2340fae`）；报告 → `报告/OFF194_阶段B1_catalog本地化_1124.md`；
>   交接 → `Unity/资料/完全复刻/交接_第二百三十五会话.md`。**本会话整条核销 0 条**；剩余 = F2/F3 · B4 · 外部设备 · JS 冻死根因。

> 🆕 **2026-11-24 第二百三十三会话（存档上云 · 游戏内伪重启 · 服务器推送文件更新 · PC 云存档；核销 OFF-201/OFF-202，ACTIVE 13 → 11）**：
> ① **`OFF-201` 核销**：服务器 `/__save`（`SaveStore`，`saves/<pid>.json`，`baseRev`/409）+ 安卓 `src/cloudsave.js`
>   （**加载/登录零联网**，`GeneralMenuController.Instance` 有效（主菜单起来）才检测；离线照常玩、20 s 重试；冲突窗
>   「使用本地/使用云端」；选本地立即上传覆盖、选云端应用）。弹窗按钮被原版 `Localize`/`EverguildTextController` 改回「继续」⇒ 关脚本+5 次重写（坑 362）。
> ② **游戏内伪重启（用户点名要原版那种）**：`SessionManager.RestartSession(true)` → `Reset Scene` → `Intro` → 主菜单；
>   安卓直接可用、真机 4 次 PASS；⛔ 别绕过 `EverguildSceneManager` 直接 LoadScene（坑 588）、重置期间停自家 JS→Unity 轮询（坑 589）。
> ③ **`OFF-202` 核销**：`/__update`（`UpdateStore`，`updates/rev-N/` + sha256）+ Java `fetch`（下载+校验+原子写盘）/`commit`
>   + 启动 `verifyUpdate` + wrapper 优先加载；客户端 `src/updater.js`（同意窗 rev+体积 → 进度弹窗 n/N → 完成弹窗）；
>   发布工具 `tools/publish_update.py`。真机 rev1/rev2 全链路 PASS；**JS 更新必须下次进程启动生效**。
> ④ **`OFF-203` PC（仍 ACTIVE）**：`Probes/CloudSaveProbe.cs`（`player_state.json`+`account_save.json` 同 `/__save` 协议）+
>   冲突窗 + **手动伪重启**（PC 原版 `RestartSession` 被 `Steamworks is not initialized` 打断 ⇒ 坑 590）；PC 真机 PASS。
>   ⏳ 未做：PC 推送更新（DLL 被锁 ⇒ `.pending`+启动器替换）· `CloseAllWindows`/销毁 PDM 反射取到 null（4/6 步）。
> ⑤ **出包 `20261124b`**（839,957,814 B · md5 `698560d7…`，release · 内嵌 JS · 含伪重启+推送更新）已装 A 机；云端测试更新已清空（rev0）。
> ⑥ **开发链修复**：本机 Frida `File.readAll/readBytes` 截断 ⇒ 外部 JS 改 libc（坑 583）· `.busy` 文件传递（坑 584）· `perform(main)`（坑 585）· `Activity.recreate` 杀进程（坑 586）· 菜单就绪判据（坑 587）。
> 报告 → `资料/离线原版/报告/OFF201_存档上云_1124.md`；交接 → `Unity/资料/完全复刻/交接_第二百三十三会话.md`；坑 **583–590**。
> ⏭ **新会话第一件事**：等用户验收 `20261124b`；继续 `OFF-203`（PC 推送更新 + 2 步反射）；`OFF-200` 第 2 件等 B 机。

> 🆕 **2026-11-23 第二百三十会话（外部设备闪退：n0–n6 六个对照包 + 本地活捉「卡在 65%」）**：
> ① **`wf(5)`（m）**：5/5 活过 10 s 等待、开工后 6 ms–0.33 s 停日志；同机 j 构建曾**装完 47 个模块**后照样停
>   ⇒「哪个 install 有毒」排除。**c vs m 逐项对比**：802 条目/13 so/87 bundle/gadget 同一文件，**唯一差别是 `libwfmod.so`**
>   （c 22 模块/极简壳 vs m 44 模块/重壳）。
> ② **对照包**：`n0` 无注入 · `n1` 空壳 · `n2` = c 壳 + m 模块 · `n4` = 关开场视频两钩子 · `n5` = 换 **Frida 17.27.4** ·
>   **`n6` = 假服务端自愈 + 30 s 看门狗**（= `打包专用文件夹/Warpforge离线版_诊断版8.apk` · md5 `f692f492…`，**当前唯一推荐**）。
> ③ **`wf(6)`**（n2 · OnePlus）：整套安装跑完（367 ms）后才死，最后一行落在开场视频段；**能跑的 c 里 `VideoPlayer`/`GameBootController` 出现 0 次**
>   ⇒ n4 关掉它俩（`src/probe.js` 的 `DIAG_BOOT_VIDEO=false`）。**`wf(7)`**：**换成 realme RMX5060 · Android 17 (SDK 37)**，
>   有一次**连 10 s 等待都没撑过** ⇒ 框架层（坑 560）。
> ④ 🔴 **本会话最大发现（A 机活捉）**：进程活着、**卡在 65%**、`wf.log` 20 分钟不动、**假服务端 8765 监听口消失**、
>   `gum-js-loop` 在但 utime 不动、无崩溃报告 ⇒ 「闪退」可能是「**卡住 + 人关掉**」（坑 561）。据此做 n6（`server.js` 自愈 + 看门狗）。
> ⑤ **本会话整条核销 0 条，ACTIVE 仍 10 条**；坑 **556–561**；新工具 `tools/build_vanilla.py`；
>   **A 机今晚起偶发卡住（约 3/6 次）⇒ 不再当稳定 oracle**。交接 → `交接_第二百三十会话.md`。
> ⏭ **新会话第一件事**：收 `诊断版8` 的 `wf.log`，看 `[SRV] 看门狗` 有没有打出来（打不出来 = 整个 JS 停了）+
>   问对方「是不是卡在加载条某个百分比」。

> 🆕 **2026-11-23 第二百二十九会话（外部设备闪退二分 / 改名同步 / 账号绑定合并）**：
> ① **外部设备闪退收窄**：设备查明 = **OnePlus PLQ110 · Android 16 · 11,117 MB**；30+ 次启动全部死在「脚本开工后 0.26–0.52 s」，
>   **0 份普通崩溃报告**（38 份 early 全是 ART 空指针噪声，坑 551）。🔴 **`20261121c` 是同机连跑 23 分钟的那一版**
>   （已拆包核对：它也是**固定 10 s** 等待 ⇒ 时间点猜测排除），与现在差 **20 个模块** ⇒ **下一步做减模块二分包 `20261123n`**。
>   ⚠️ `k`（晚加载 25 s）实验**作废**：假服务端也在脚本里才起，前 25 s 游戏必然登录失败。交接 → `交接_第二百二十九会话.md`。
> ② **出包 j / k / m**（均已在 `打包专用文件夹/`）：**m = 最新诊断包**（`844,559,699 B · md5 c027f108…`）= j 的全探针 + 账号修复 + 绑定跟随。
> ③ **改名/头像/头衔立刻同步**（坑 554：`S.name` 只在 install 取一次）⇒ 每次心跳取最新名 + `WFDuel.pushNow()` 在落盘点立刻推。
> ④ **账号绑定/合并 BIND_20261123 完成并部署云端**（`chat_bind.json` + `op=bind` + `beat` 回 `bind` + 管理网页「合并到…」+
>   安卓心跳自动改用主 pid）；**已实际合并**：主 = `OFFLINE5908336281`（PC 的青剑湖）← 被并 `OFFLINE1676234100`（安卓的青剑湖）。
>   云端 server.py `03a562d2…` / admin_page.html `5f146328…`（已重启，备份 `*.bak_20261123_*`）。
> ⑤ **后台轮询保持原速**（调密会让资料页卡 90 s，坑 555）· PC `SocialCloudProbe` 30→10 s + `BeatNow()`（DLL 已同步，运行时未点测）。
>   **本会话整条核销 0 条，ACTIVE 仍 10**；坑 **549–555**；新工具 `tools/audit_apk.py`。

> 🆕 **2026-11-23 第二百二十八会话（外部设备闪退调查 · 诊断包 i · A 机恢复 · 管理网页优化）**：
> ① **OPPO Reno 14（15497 MB）启动闪退调查（未结案）**：f/h 两版 100% 闪退；核对 APK 与日志，**APK 未损坏**
>   （md5 与 h 逐字节一致 · ZIP 802 条 CRC · 87 bundle 全 STORED · 16 KB 对齐）；f 的 `[BOOTSTRAP] 开始复制 … ← jar:`
>   属旧 UnityWebRequest 自举（坑 540），**g/h 没有这行**；`openFd` 是 libc `open`、不是 `AssetManager.openFd`。
>   h 的真死亡点在 `[SRV]` 后、`[REDIR]/[STUB]` 前（安装早期竞态），不是 bundle 复制。已给对方技术回复。
> ② **A 机零残留自举复测**：h + 删光 4 个 bundle ⇒ `复制 4/0/0 · 232 ms` → 主菜单（复制路径本身没问题）。
> ③ **诊断包 `20261123i`**（844,555,603 B · md5 `d7e7ab7f…`，已放 `打包专用文件夹/`）：3 s `[ALIVE]` 心跳 · 自举 5 步打点 ·
>   `perform 提交/执行/完成` · `[READY]`/`[MENU]` · 好友/联盟启动拉取与 DOTween 清扫推迟到就绪后 · `mem` 改读 `/proc/meminfo`。
>   ⚠️ 帧就绪钩子 `nativeRender` 是 JNI 注册、非动态导出 ⇒ `frames=0/未挂钩`（坑 546）。
> ④ **A 机恢复 dev228 + 热更**（用户口径：我们的设备用热更版）：热更 JS = 从 h 包还原的 `out/wfmain_pre_diag.js`（无诊断探针），
>   实测载入外部 JS、`[ALIVE]` 0 条、主菜单正常；存档保留。`src/` 里的诊断改动**未推**。
> ⑤ **`OFF-200` 第 1 件（管理网页优化）完成并部署**：概览可点卡/三面板 · 账号联盟列/复制/相对时间/详情 · 联盟搜索排序/
>   隐私徽章/**改公告**/成员在线点/踢人/解散 · 日志搜索/动作筛选/CSV · hash 路由/后台暂停/令牌掩码/手机两列；
>   云端 **45,403 B · md5 `71ed66fd…`**（备份 `admin_page.html.bak_20261123_opt`，**未重启**）；本地+云端+手机截图验收，
>   云端「改公告同值保存」PASS。报告 → `报告/OFF200_管理网页优化_1123.md` · 交接 → `交接_第二百二十八会话.md` · 坑 **546–548**。
> ⏭ **新会话第一件事**：等外部设备 `wf.log` / `dumpsys activity exit-info` / 安装包 md5 → 按
>   `20261121c → 20261122l → 20261123b → 20261123h` 二分；`OFF-200` 第 2 件（联盟双机同时在线）等 B 机。

> 🆕 **2026-11-22 第二百二十五会话（服务器迁移阿里云 · 卡组滚动条 · 好友对战第二局/误判负/邀请补投 · 出包 l）**：
> ① **服务器搬到阿里云轻量 `106.14.41.15`**（Ubuntu 24.04 · 2C2G · 200 Mbps）：Photon（4530/4531/4533 · 版本闸 1.2）·
>   假 PlayFab（127.0.0.1:4540 + nginx 443）· Let's Encrypt IP 证书（续期演练 PASS）· 3 个 timer；客户端 9 处 IP 已切；
>   玩家数据按用户口径**不迁移**；旧机 `106.54.162.245` 保留到 2026-12-08 作回退点。
> ② **卡组详情超 30 条溢出**：`Deck List` 加 `RectMask2D + ScrollRect` + 底部横向滚动条（`src/deckscroll.js`）；
>   ⛔ 别再让第二个模块挂 `DeckInfoControls.Initialize`（会顶掉「默认卡组」按钮，坑 525）。
> ③ **好友对战第二局卡「等待敌人」**：进房前 `joinWhenFree` 退干净 + 菜单禁止 `DoRejoinSavedRoom` + 轮询超时 9 s。
> ④ **换牌期「一方莫名判负」**：换牌期两端会短暂掉出房再回来，原 20 s 判负不取消 ⇒ 对手进房即取消 + 到点复核房人数（坑 528）；
>   并撤销误伤的 12 s 换牌自愈（`MulliganElementsAreVisible()` 不可信，坑 529）。
> ⑤ **邀请补投**：服务端 `/__chat` 改 `since` 游标（不删 · 保留 30 min · 带 `ts`）+ 客户端投递成功才推进游标 + 180 s 新鲜度。
> **用户用打包版连打 3 局全部正常 ⇒ 本会话任务核销**。出包 **`20261122l`**（844,514,643 B · md5 `e303fdbe…`），
> 已复制到 `打包专用文件夹/`；🔴 用户定「**PC 版暂不打包**，之后还要继续改」。
> 交接 → `Unity/资料/完全复刻/交接_第二百二十五会话.md`；报告 → `报告/OFF194_好友对战第二局与卡组滚动_1122.md`；坑 **520–529**。

> 🆕 **2026-11-22 第二百二十三会话（默认卡组经典修复 · 未认证弹窗 · OFF-197 三项 · 出包 f/g/h）**：
> ① **默认卡组「经典」已修并核销 `OFF-196`**：按 `deck.GameMode` 分流写 `IFastModeEvent` / `RankedV3Event` + `IClassicEvent`，
> 合成事件 Save 补 `defaultDeckId` 重启回灌，`ref(true)` 钉住 + 探活重建（坑 509–512）；按钮只在「收藏 → 卡组」弹窗、点完自动关窗。
> ② **赛后「未认证」弹窗已修**：PlayFab 本地 `NotAuthenticated(1074)` 且调用点被内联 ⇒ 接管 `CloudscriptHandler.HandlePlayfabError`，
> 用 `data.js` 模板直接调 onSuccess（等价本地成功包）；判负/VICTORY 不变，结算链/战斗记录照走（坑 515）。
> ③ `OFF-197` 第 3/14/7 条实测完：搜索窗吞顶栏点击 · 卸载会删 `Android/media`（坑 513）· 同会话第二局加速 PASS。
> ④ **adb 坐标订正**：A 机导航 `玩 (93,348)` · `收藏 (93,570)` · `商店 (93,795)` · `奖励 (93,1050)` · `社交 (93,1282)`；
> 齿轮 `(2850,60)`（之前点 435 落在「玩」的标签区）。A/B 都可用 adb 驱动。
> 出包 **`20261122h`**（B 已装；g 上一回退点，f 作废）· 交接 → `Unity/资料/完全复刻/交接_第二百二十三会话.md`；
> 报告 → `资料/离线原版/报告/OFF196_默认卡组经典模式修复_1122.md` · `OFF197_用户15条_1122.md` §六/§七；坑 **509–515**。
> 🔴 **新会话第一件事**：**用正式包 h 复测「未认证」——让 B 留在场上、杀 A**；通过即核销 `OFF-197`（ACTIVE 10 → 9）。

> 🆕 **2026-11-22 第二百二十二会话（A+B 双机）**：`OFF-198`（匹配传输）**已完成待核销** —— 探针取数后定位两个客户端根因
> （桥 `Il2Cpp.mainThread` 每次 perform 重新枚举线程 ⇒ 随机抛 `couldn't collect attached threads`；`duel` 后台轮询抢 JS 线程），
> 修后 **入队→配对 260 ms**（`q` 1–6 ms / `hdr` 255 ms）；**用户拍板长轮询不做**。
> `OFF-197` 第 **1/4/5/7** 条双机验完（我方断线改挂 `OnDisconnectedFromPhoton`；快速判负状态位复位）；
> **卡组详情新增「默认卡组」按钮（照 PC，`deckdefault.js`）**，发起方/接受方都实测走默认卡组。
> 出包 **`20261122e`（allin22）**；坑 **504–508**；交接 → `Unity/资料/完全复刻/交接_第二百二十二会话.md`；
> 报告 → `资料/离线原版/报告/OFF198_匹配传输探针_1122.md` · `OFF197_用户15条_1122.md` §五。
> ✅ **2026-11-22 17:10 收口**：用户确认「默认卡组正常」；**经典模式已修**（按 `deck.GameMode` 分流写 `RankedV3Event` + `IClassicEvent`；
> 合成事件 `ref(true)` 钉住 + 探活重建）⇒ A 机实测「收藏 → 卡组 → 经典 → 默认卡组」**自动关窗**、重启回灌；出包 **`20261122g`**（B 已装；f 作废，坑 **512**）。
> 报告 → `资料/离线原版/报告/OFF196_默认卡组经典模式修复_1122.md`。
> ⚠️ ~~A 机左侧导航对 adb 不响应~~ **是坐标点错了**：图标中心原坐标 = `玩 (93,348)` · `收藏 (93,570)` · `商店 (93,795)` · `奖励 (93,1050)` · `社交 (93,1282)`（截图 3000x1920）⇒ A/B 都可用 adb 驱动。

> 🆕 **2026-11-22 第二百二十一会话（安卓 A 机：用户 15 条反馈）**：新增 **`OFF-197`**（15 条）与
> **`OFF-198`**（匹配传输优化，用户指定新会话再做）⇒ ACTIVE 10 → **12 条**。
> A 机可做的全部落地并实测：Java 层 12 s 触摸闸（开场点屏不再卡 0%）· 帧率显示稳定+默认关 · 去 `Time.frameCount`
> 帧钩子（PERF 55–56）· 设置退出落盘 · 头像/头衔重启保留 + 云端档案 · 默认卡组回灌（Goff 生效）· 匹配修复与加速
> （2.4–4.1 s）· 进房等对手 20 s 超时 · 跨卸载备份恢复链路。**本会话无整条核销**；B 机/装包项挂起。
> 交接 → `Unity/资料/完全复刻/交接_第二百二十一会话.md` · 报告 → `报告/OFF197_用户15条_1122.md` · 坑 **495–503**。
>
> 🆕 **2026-11-20 第二百一十会话（安卓：战斗后闪退排查 —— 未修好，已收窄到「结算视频」）**：
> ① **闪退稳定复现**：小冲突 → 战斗 → 齿轮「放弃」→ `DEFEAT` 结算 → 回主菜单时进程消失
>   （`SIGABRT` + `Il2CppExceptionWrapper`）。**与联机无关**，任何「进战斗 → 回主菜单」都走这条。
> ② ✅ **排除 4 条假设**（真机探针实测，别再重走）：`ToCurrency(0x47)` 返 null（实测非 null）·
>   `GetOwnedCount(0x47)` 抛（实测返 0）· `ResourcesBarController.Initialize` 的 `Toggle()` 摸死对象
>   （第一版修复实测无效，`deadToggles=0`）· `UIResourceCounter.Initialize` 的 `icon` 为 null（练习局实测非 null）。
> ③ 🆕 **用户关键补充：必须先点「结算视频」，回主菜单才崩**。线索 = `videos_assets_all.bundle`
>   **在 APK 里存在**（13.5 MB），但本地 `files/aa` **只有 3 个包** ⇒ 走 Unity 缓存 ⇒ 离线必失败
>   ⇒ `EndBattleDoors`（`videoPlayer 0x90` / `renderTex 0xA8`）坏状态。
>   **下次第一件事 = 把 84 个 bundle 全解到本地**，再测「打完 → 点视频 → 回主菜单」。
> ④ ⚠️ 第一版修复包 `20261120b`（md5 `6becde4c…`）**无效，⛔ 别发人**；发人仍用 `20261120.apk`（`57480f33…`）。
> ⑤ 🔴 **手机当前装的是 listen 开发包**（12:32），**脱离电脑起不来**，要恢复可玩先装回正式包。
> ⑥ 坑 **423**（本闪退，含已证伪清单）· **424**（`install-multiple` 在这台机不可用）· **425**（重装首启免责声明视口 0 ⇒ 整屏卡死，已临时绕过）。
> ⑦ 🔴 教训：**先加只读探针确认「这条路径被走到」再改代码** —— 本会话没验就出包，白跑一轮（打包+安装约 25 min）。
> 报告 → `资料/离线原版/报告/OFF194_联机开战闪退_根因_1120.md`（**§八 = 最新**）；交接 → `Unity/资料/完全复刻/交接_第二百一十会话.md`。
> **本会话无整条核销，ACTIVE 仍 8 条**。

> 🆕 **2026-11-21 第二百零九会话（OFF-194 安卓：防御卡修好 / 图形设置实测 / 改名提示窗 / 崩溃诊断说明 / 重装联机 PASS）**：
> ① **防御卡**：根因 = 离线事件数据 6 个事件 `assignDefensiveCardsInEditMode` 全 false ⇒ 卡池把 39 张防御卡滤光；
>   全改 true（模板 + `offline_data.js` + `WfOfflineData` + `dist/wf_server/responses` 已同步）⇒ 卡池出现、保存落 `defenseCard`、小冲突不再提示；
>   **用户 2026-11-21 亲测真手指拖入正常 ⇒ 子项核销**（坑 **419**）。
> ② **图形设置实测**：高刷新率 ON=60 / OFF=30 fps（60.18 vs 30.09）；质量五档 = URP Low/Medium/Medium/High/Ultra + 钳制 1280/1920/1920·原生/1920·原生/原生 + AA；
>   屏幕 60Hz 下各档都稳 60 fps；安卓帧率上限看 `hiFPS`、PC 的 `FPSLimit` 在安卓是死字段（坑 **420**）。
> ③ **改名后提示窗卡死**：`MessagePopupWindow` 无可用按钮 + `BackgroundCloseButton.window=null` + `closeOnEsc=false` ⇒ 永久卡死；
>   新模块 `mod_popupfix.js` 2 秒自动关（已进正式包，坑 **421**）。
> ④ **崩溃诊断**：正式包自带；原生崩溃可查（栈/寄存器/模块偏移/日志尾巴），OOM/ANR/温度/性能不采集；最多 10 份 + latest + 标记。
> ⑤ **重装后联机 PASS**：单 APK 重装 → 小冲突「战斗！」→ 云端 `/__mm` 配对 `wf-mm-skirmish-5` players=2 → 双端同局、回合同步。
> 报告 → `报告/OFF194_防御卡与图形设置_1120.md` · `OFF194_改名弹窗与崩溃诊断_1120.md` · `OFF194_重装后联机对战实测_1121.md`；
> APK 980,530,806 B · md5 `57480f33f5a3442fff621893c78e8f51`；交接 → `交接_第二百零九会话.md`。**本会话无整条核销，ACTIVE 仍 8 条**。

> 🆕 **2026-11-19 第二百零二会话（OFF-194 安卓：贴图包打通 / 在线对战面板与 2v2 房 / 本地存档唯一 / 混战规则移植）**：
> ① **贴图 AssetBundle 全链路打通（安卓首次）**：`wfart`（6000.3.23f1 打，Android 目标）→ 手机 `files/art/wfart` →
>   `LoadFromFile` + **`LoadAllAssetsAsync`** → `Image.sprite`；主菜单「在线对战」卡显示基里曼立绘。
>   🔴 同步 `LoadAsset` 真机**必 abort**（坑 **376**）；必须**按需加载 + 同拍就贴**（坑 **377**）。
> ② **在线对战面板 / 2v2 房**：点卡 → 探云端 `/__health`（`HttpClient` https 手机实测通）→ 面板（三张模式卡带贴图）→
>   2v2 房按 PC 常量重排（`plate=2004x856 nodes=8/8`）。中途切云端会崩主菜单 ⇒ **只探测不切换**；克隆卡会被网格重建销毁 ⇒ 常驻模板（坑 **378/379**）。
> ③ **本地存档唯一（用户 2026-11-19 口径）**：`ServerLinkProbe.OverrideBase` **恒 null**；实机验「云端可达（仅信息）」+ decks 16 套不变；
>   在线走 **Photon**，云端**不复制**本地卡组。DLL md5 **`3ee0ff850a132a96586d12ebf68922cb`**（game/game_b 已同步）。
> ④ **混战规则移植**：`src/melee_rules.js` + `tools/test_melee_rules.js` **28/28**；`mod_server.js` 落盘 `gameMode=15`。
> ⑤ 环境：Android 模块 / Windows IL2CPP / Unity 6000.2.6f2 + Android 模块 / builtin_shaders / Unity 6.3 文档 —— 全装好（Serctl 代理下载）。
> ⑥ 新坑 **376–380**；报告 → `资料/离线原版/报告/OFF194_安卓贴图与在线对战_1119.md`；交接 → `Unity/资料/完全复刻/交接_第二百零二会话.md`。
> **本会话无核销，ACTIVE 仍 8 条**。

> 🆕 **2026-11-18 第二百零一会话（OFF-194 安卓：2v2 发牌收尾 / 在线对战骨架 / 2v2 房真开局 / 资源包路线）**：
> ① **2v2 克隆座位初始手牌走通原版换牌链**（`AddCardsToMulligan → 协程 → CompleteMulliganPhase`），四座 12 拍轮转；
> ② **修掉原生 SIGSEGV**：自建 `List<CardScript>` 没托管根被 GC ⇒ `obj.ref(true)` 固定（坑 372）；
> ③ **在线对战骨架实机验**：主菜单「在线对战」卡（克隆 `LiveopMenuContainer`）+ 模式面板（快速对战/2v2/混战）+ 2v2 四座房，
>   点击用 `Button.Press` hook 按名字分发（坑 367–369）；
> ④ **2v2 房 → 真开局跑通**：`StartMatch(OwnDeckTraining, pbd, deck, deck, Easy, 1)`，卡组 = `AssetLocator.GetAssets<PrebuiltDeck>()`
>   → `new CardDeck(prebuilt,null)`；关键坑 = **`MatchMakerManager` 在 `Everguild` 命名空间**（坑 371）；
> ⑤ **贴图判死 → 转 Unity AssetBundle**：运行时建/克隆 `Texture2D` 全部 abort（坑 373）；已建 `E:/warpforge/09_安卓资源包/WfArtBundle`，
>   等 **Unity Android 模块**（用户手机下载）到位后打 `wfart`；
> ⑥ **E:/2hhl（HH Legions）安卓版拆解**写进 `08_安卓JS移植/方案.md` **附录 D**（同一套 Gadget+JS+本地服务端架构，资源用 `assets/offline` + `assets.json`）；
> ⑦ **模拟器排除**：BlueStacks（仅 32 位实例）与 MuMu 12（`igvk64.dll` Vulkan 崩）均已卸载（坑 374）；测试回到真机；
> ⑧ 新坑 **367–375**；交接 → `Unity/资料/完全复刻/交接_第二百零一会话.md`；**本会话无核销，ACTIVE 仍 8 条**。

> 🆕 **2026-11-18 第二百会话（安卓：P3 选秀状态 · B 档免责声明/错误弹窗 · 观感两条 · 2v2 P0 前 3 步）**：
> ① **P3 选秀 run 状态完成并实机验**：`mod_server.js` 照 PC `_apply_draft` 移植 12 个分支 + `InitializeLiveOps` 整块替换
>   `Persistence`；手机实跑建 run→选将(UM46)→选包(PFX1)→战绩 1-0-0，重启 `读回状态 … 选秀 run 1`；`tools/test_draft_js.js` 29/29。
> ② **B 档第一批**：连接错误弹窗 **10 s 宽限 + 重试**（`/__health` 真检查）；**游戏内免责声明滚动版**
>   （正文逐字照 PC 第六版 1,888 字 / version 5，`RectMask2D+ScrollRect` 手指拖动实测生效，闸 = 真拖过 `OnBeginDrag` + 10 s 倒计时，
>   **只在主菜单场景弹**、**不拦登录**、用全屏透明点击盾挡背后 UI）。
> ③ **两条用户纠偏**（已落代码）：不要分页只要滚动；加载阶段那扇「很小的声明窗」去掉。
>   🔴 重大教训：**别用「拦 `LoginManager.TryCompleteLogin` 再续跑」当闸** —— 会把**新手引导**带出来（坑 365）。
> ④ **观感两条**：小冲突 5 条奖励 `1256` = prefab 占位（事件 Data 缺 `rewardsPerTier`，已补 1/3/6/10/15）；
>   联盟计分条 NRE 同源缺 `DraftEventData.allianceRewards`（已补 1/2/3）。新增 **运行时 UI dump**（`curl /__uidump` → `files/ui_dump.txt`）。
> ⑤ **2v2 P0 前 3 步**（`mod_battle4.js` + `/__b4?cmd=arm|status|disarm`）：实机确认桥能读 `BattleManager` 两侧槽位；
>   捕获 P1/P2 基座 + **克隆 P3/P4**（`CreateDeck` + `SetupFullHero` + 写回基座引用 + 挂起新战将，无崩溃）；
>   挂 `NextTurn.MoveNext`（只 attach）+ **换座生效**（`TURN#3 side1 seat3 → TURN#4 side0 seat2`，四座轮转）。
>   ⏭ 未完成：克隆座位**初始手牌**（`AddDrawCard` 只入动作队列不生效）· AI 座位出牌 · 四人打完一局。
> ⑥ 新坑 **359–366**（ShowPopUp 7 参取法 · `SetParent` 在 Transform · `Il2Cpp.Array` 无 `.method` ·
>   `Localize`/`EverguildTextController` 改字 · `input swipe` 不是拖拽 · 弹窗被场景切换销毁 ·
>   拦 TryCompleteLogin 带出新手引导 · `1256`=prefab 占位）。
> ⑦ ⚠️ **模板改了 PC/安卓共用的 `ExecuteCloudScript.InitializeLiveOps.json`** ⇒ 下次出 PC 包（`LONG-01`）
>   必须重打 `WfOfflineData` / `wf_server.exe`。
> ⑧ 交接 → `Unity/资料/完全复刻/交接_第二百会话.md`；报告 → `资料/离线原版/报告/OFF194_M2P3与B档_1118.md`（§七–§十一）；ACTIVE **8 条**（本会话**无核销**）。

> 🆕 **2026-11-18 凌晨 第一百九十九会话（OFF-194 M0 达成 · 安卓离线进中文主菜单）**：
> ① **M0 达成**：`08_安卓JS移植` 独立 APK（script 模式）**不连电脑**启动 → 登录 → **中文主菜单**
>   （截图 `_tmp_view/shots/s209_1117_localcur/after.png`：玩家名 WarpforgeOffline · 顶栏水晶 9999/100/金币 2000 真图标 ·
>   玩/收藏/商店/奖励/社交 · 小冲突/选秀/播放教程/经典/练习）。手机 adb `192.168.2.103:41709`。
> ② **三个根因（均已修）**：token 的「环境名」= **`aud` 数组里 `envName:` 前缀项**（坑 348）·
>   跳过教程后 `SignInAnonymouslyAsync` 真连 Unity 后端回 400 ⇒ `stubAuth` 本地走 `ProcessAuthenticationTokens`（坑 349）·
>   安卓 `ConfigManager.GetConfig<CurrencyConfig>()` = null ⇒ 资源条 NRE ⇒ **hook `ToCurrency` 优先返回
>   `AssetLocator.GetAssets<Currency>()` 的 7 个本地资产**（含 gold/raidMedals）+ `GetIcon` 安全实现（坑 350/351）。
> ③ FTUE 四道闸照 PC `Stubs.cs` 补齐；工具修：adb 多条目必须 `-s`（坑 352）· script/listen split 混装会黑屏（坑 353）·
>   新增 `_tmp_view/tools/phone_round.sh`（出包→装包→启动→拉日志/截图 一条命令）。
> ④ **M1 摸底（实机）**：收藏（卡牌/卡组）、商店（13 包 + 详情弹窗）、社交/联盟、练习对战与结算
>   **天然可用**（同一批服务端模板）；补 **选秀「战斗！」自动转人机** —— `FindMatch` attach →
>   `ChangeToBotBattle` + `StartBotBattle`（坑 **356**；截图 `s216_botmd2.png` 进换牌界面）。
> ⑤ **M2 状态层 P0/P1/P2（实机验收）**：`files/wf_state.json` —— 卡组写盘/登录注入（P0）、
>   商店购买 + 两段式开包（P1，`shop_data.js` 权重掉表 + 30 抽保底）、成就进度 + 卡牌升级档回灌
>   `UserInventory[].CustomData.CardTier`（P2）；重启判据 `读回状态：卡组 1 · 成就 5 · 档位 1 · 购买 1`。
>   聊天封禁 4 入口（照 PC `ChatBanProbe`）。坑 **357/358**。
> ⑥ 报告 → `OFF194_M0_JS离线自举_1117.md` §七 · `OFF194_M1_安卓功能盘点_1118.md` ·
>   `OFF194_M2_服务端状态方案_1118.md`；坑 **348–358**；交接 → `交接_第一百九十九会话.md`。
> ⑦ ⏭ **新会话**：P3 选秀 run 状态 · B 档 mod 特性（错误弹窗 10 s 宽限 / 免责声明 / 2v2 本地房 / 混战）。
>   手机现走 **USB**：`ADB_LIBUSB=1`，序列号 `A9SE024A26003434`；`_tmp_view/tools/phone_round.sh` 一键轮次。

> 🆕 **2026-11-17 第一百九十八会话（安卓原生版跑通 · 只剩主菜单）**：
> ① **安卓原生版今晚跑通**：`08_安卓JS移植` 的 script 模式**独立 APK 不连电脑**即可启动 → 登录 →
>   **资源 0 报错** → **进教程战斗场景**（中文正常、可交互）；重定向/进程内假服务端/模板回包全部实机验证。
> ② **资源根因**：不是版本问题，而是 **Unity 缓存放错位置** —— 按
>   `E:\warpforge\02_解包资源\安卓版\com.Everguild.WarhammerWarpforge\files\UnityCache`（**一台能正常跑的设备的原样数据**）
>   原样回填后 `Unable to load asset bundle` / `couldn't find item` 全部归零（坑 **347**：`adb push` 目录语义 ·
>   根/条目两级 `__info` 格式不同 · 目录名 = catalog 的 BundleName/Hash128）。
> ③ **新模板** `ExecuteCloudScript.OnUnityAuth.json`（CloudHandle 1099；缺它 ⇒ NotImplemented ⇒「无法初始化服务 Game UI」）。
> ④ **打桩**：`stubCatalog` 有效；返回的托管 `Task` 必须**缓存 + GCHandle 固定**（否则 await 永不醒，坑 345）；
>   `stubUnity`/`stubContent` 会让客户端更早停住；`stubTutorial` 能跳过教程但会撞 Unity auth ⇒ GameUI 失败。
> ⑤ **手机侧两个硬坑**：Honor **logcat 被系统关**（自写 `files/wf_offline.log`，坑 343）· **Gadget 没有 Java 桥**
>   （`typeof Java === undefined`，改用 Unity `Application.*Path` + Frida Socket，坑 344）。
> ⑥ ⏭ **新会话第一件事 = 攻主菜单**：`OnUnityAuth` 的 access token 过不了 `Unity.Services.Authentication` 校验；
>   字段表已按 `AccessToken`（安卓 dump TypeDefIndex 19337）对上（`aud`/`scp` 数组、`ext` 对象、`exp/iat/nbf` 整数），
>   卡在 `environment` claim 名（`configured environment(production) … access token one(null) don't match`）。
>   细节与复跑命令 → `Unity/资料/完全复刻/交接_第一百九十八会话.md`；报告 → `资料/离线原版/报告/OFF194_M0_JS离线自举_1117.md`。

> 🆕 **2026-11-17 第一百九十七会话（手机两条路线实测 + OFF-194 转向 Frida/JS）**：
> ① **手机跑 PC 版成功**（盖世游戏 `com.xiaoji.egggame`）：绕开启动器直接跑 `game\Warpforge.exe` → 进中文主菜单；
>   两个关键坑：**目录名不能有中文**（MelonLoader `plthook_open error` ⇒ 卡「更新数据板…」，坑 337）·
>   **启动器 `WarpforgeOffline.exe` 在容器里 exit 255**（缺 .NET 6，坑 338）。
> ② **OFF-194 路线转向并验证**：**Frida Gadget + frida-il2cpp-bridge 在本游戏 Unity 6000.2.6f2 / metadata v31.1 上可用**
>   —— smali 在 `UnityPlayer.loadNative` 注入 `System.loadLibrary("gadget")`，桥枚举出 **143 个程序集**；
>   旧 LemonLoader/Cpp2IL 路线作废。报告 `报告/OFF194_FridaGadget_Unity6_验证_1117.md`。
> ③ **实施方案与新工作区**：`E:\warpforge\08_安卓JS移植\`（`方案.md` · `build/build_apk.py` 一键出包已实测 ·
>   `build/run_on_phone.py` 热加载 · `src/main.js` M0 骨架 · `tools/` 含 gadget/bridge/`Assembly-CSharp.ts`）。
>   M0 落点已从安卓 dump 确认：`PlayFabSettings.LocalApiServer` + `PlayFabSettingsRedirect.get_ProductionEnvironmentUrl`；
>   假服务端数据 = `05_工具/server/responses/*.json` 103 个模板。
> ④ **`LONG-01` 出包**：`打包专用文件夹\WarpforgeOffline_便携版_20261117\`（2.6 GB，prepack **PASS 37/WARN 2/FAIL 0**，实机进主菜单）；
>   同包在手机盖世游戏里实测可玩；按用户指示**手机上的副本已删**。
> ⑤ 坑 **337–339**（中文路径 / 盖世游戏启动器 / Honor 无线调试息屏失效）。
> ⑥ ⏭ **新会话第一件事 = 做 JS（M0）**：重定向 + 进程内假服务端 + 打桩 ⇒ 判据「断网进中文主菜单」。

> 🆕 **2026-11-17 第一百九十六会话（OFF-193 联机混战房双开实测 + 编辑器收尾）**：
> ① **分页按钮**只跟「卡组」tab 显示（`TickPagerVisibility`；坑 331 已修）· **池按钮高亮**加强 · **副战将重选**（换阵营自动清副栏）· **经典 1v1 回归 PASS**。
> ② **联机混战房（真人双开）跑通**：建房 → 客机进房（`source=melee deck`）→ 准备/开始 → 两端 `BATTLE-GV match=True` → 双端天赋窗
>   （`TALENT-HEROES main/sub raws=2` · `done continueBtn chosen=1`，手牌换成所选副天赋）。
> ③ **天赋窗「继续」**在战斗场景里没有监听 ⇒ 开窗自挂 `AddListener` + 3 s 自动收窗兜底（坑 332）· **客机「没有可用卡组」** ⇒ 两条取库存都走 + `serializedDecks` 兜底（坑 333）。
> ④ ⚠️ **云端可达时点「在线对战」会把 base 切云端，本地票据 401**（`ExecuteCloudScript`）⇒「放弃/结算上报」弹「连接服务器错误」；未改代码，属服务器相关设计（坑 334）。
> ⑤ **混战参数残留**：打完混战再开「小冲突」曾被套 `OfflineMelee` 参数 ⇒ `OnMeleeBattleEnded` 清状态（坑 335）。
> ⑥ **用户选项 A 已落地**：云端可用时先**强制重登云端拿票据**（`CloudscriptHandler.LoginWithSteamAccount`，泛型 `Action<bool,TRes,TErr>` 委托；成功 `RELOGIN-OK` 1.1 s，失败退回本地 60 s 不重试）⇒ 401 的根因被拿掉。
> ⑦ **「卡组详情→练习」电脑卡组列表为空已修**（坑 336：原版按 `CustomGameModeEvent` 逐字过滤，混战卡组带 OfflineMelee ⇒ 全灭；修法 = 空列表时用 `practiceDecks` 经典 48 套直接喂 `collectionDisplay.Initialize`）· **池按钮高亮观感已验**（金框+高光，三态截图）。
> ⑧ 报告 → `资料/离线原版/报告/OFF193_联机混战房与编辑器收尾_1117.md`；DLL md5 **`fb8fd026fd39ba128a2c5a363e7010ad`**。
> ⑨ ✅ **`OFF-193` 用户 2026-11-17 拍板核销**（真人双端结算实测 / 出包 / 战将插图三项均定「不必再管」）
>   → 明细 `资料/离线原版/历史/任务_离线原版_已核销明细_20261108.md`。
> ⑩ 🆕 **`OFF-194`（安卓版 mod 运行时移植）已立项**：用户选「直接冲『完整 mod 体验』」，但明确「**先信息搜索、执行别急做**」。
>   现状：同一款游戏 1.35.0 / Unity 6000.2.6f2 / metadata **v31**，但 PC 与安卓是两份独立平台构建，**不能转换只能移植**；
>   现成安卓 C# 加载器（LemonLoader **0.6.5.1 / 2025-03**、BepInEx.Android.Launcher）大概率解析不了 v31（Cpp2IL 旧版支持 23–29，ML #768/#1100）；
>   桌面 ML 0.7.3 能跑 v31（我们 PC 现役）；**本地 Il2CppDumper 已成功 dump 安卓包**（`07_产物/android_il2cpp_1117/dump`）。
>   ⚠️ 本阶段**未安装任何工具、未接设备**（BlueStacks 安装器已下载未安装）。报告 `资料/离线原版/报告/安卓移植可行性_1117.md`。
> ⑪ 交接 → `Unity/资料/完全复刻/交接_第一百九十六会话.md`；ACTIVE **8 条**。

> 🆕 **2026-11-17 第一百九十五会话（OFF-193 阶段 D · 战斗，实机验完）**：
> ① **天赋窗**：复用 2v2 链路（`Battle4Probe.TalentChoiceCo`），混战分支 = 主战将天赋 + **副战将天赋**各 1 张候选、
>   **只能选 1**（点第二张自动取消第一张，再点自己 = 取消；0 张 `needOne`）；选副天赋后手牌里换成副天赋卡。
>   副战将天赋**不能走 `GetTalentCard()`**（它是 `CardScript` 的方法，副将不入场）⇒ 静态抽取
>   `cardAbilities[trigger=46].abilityLogic[0].summonCriteria.unitsToSummon[0]`（坑 322）。
> ② **判「本局是混战」= `BattleManager.GameplayData` 指针 == `OfflineMelee` 的 `gameplayVariables`**（坑 323），
>   外加 `MeleeProbe.BattleArmed`（只在混战人机开局登记）+ 主将 id 校验；⛔ 不按卡组名/战将/场景推断。
> ③ **特殊资源只随主阵营**：prefix `PlayerManager.AddFaithMana/AddSpiritStoneMana/AddQuestPoints`，
>   主战将 `Uses*` 为 false 时拦（实机：主 SOR1 用 faith 放行 +1、spirit/quest 拦截；诊断命令 `res <kind>`）。
> ④ **副战将不入场**（场上只有主战将）。**2v2 语义未改**（`_talentSingle` 默认 false；混战分支要求 `!IsLocal2v2`；
>   `MeleeReset` 在 2v2 里直接 return）。⚠️ **2v2 实机回归没跑通**（「2v2（人机）」本地房 P4 一直「等待对手」、
>   点开始不进战斗）⇒ 仍欠一次实机回归。
> ⑤ **2v2 实机回归 PASS**（正确顺序 = 进房先**点一个空位入座** → 再加 3 个电脑 → 开始；先加满 4 个电脑会被
>   `全是电脑，拒绝开始` 挡掉，坑 327）。实测四座轮转、天赋窗仍**多选**（`toggle idx=0/1`、`done chosen=2`）、
>   `b4:melee` **0 条**；`BATTLE-GV … match=False` = 指针判据把 2v2 判成非混战 ⇒ 混战分支零泄漏。
> ⑥ **C 视觉（用户口径）**：主/副栏文字「主栏 20/20」「副栏 10/10」**放下面** + 两栏之间**黄色横线**
>   （抽屉锚点改成 0–0.44 / 0.56–1 留位；坑 326 = 克隆的 TMP 源是 `SetActive(false)`，克隆后要手动打开）；
>   **费用曲线/狂野计数 = 整副 30 张统一口径、不分栏**（用户 2026-11-17 定，现状即如此）。
> ⑦ **E 练习入口（实机通）**：卡组详情 →「练习」→ 原版选电脑卡组（13 套经典预设，列表本来就有、不需要改过滤）
>   →「选择卡组」⇒ prefix `DeckInfoPopup.StartPracticeMatch` 改走**统一内核** `OnlineGameProbe.StartMeleeMatch(deck, ai, "practice")`
>   （第 3 页「混战（人机）」= `source=room`，两边共用）；实机 `MELEE start source=practice aiMode=classic mode=15`
>   → 进战斗 → `TALENT-HEROES main=UM46 sub=SAU66 raws=2`。
> ⑧ **用户 5 条复查（报告 §十）**：① 主栏**改在上面**（主抽屉 0.56–1.00 / 副 0–0.44）· ② 卡池**按原版排序**
>   （= `DeckEditingWindow.GetCardCollection` 的 `OrderBy(manaCost)` 稳定排序；英雄池先按阵营）· ③ **副阵营防御卡可入槽**
>   （根因 `CheckCardDrag` 先问 `CanAddCard`，坑 328）· ④ 战将插图「只显示部分」**未定位 · 用户 2026-11-17 定「先记着、⛔ 不主动追」**（数据层 66 张战将卡图全非空、
>   GUID 互不相同、无串图；等用户给具体战将再查）· ⑤ 拖出战将后残留名字已修（引擎重建 Hero 行不一定带 `(Clone)`，
>   坑 329：全隐藏 + 清槽内 TMP + 0.15 s 延迟整理）。
> ⑨ DLL **`f0ba8422c991ffd655dfe565e55dc37b`**；报告 → `资料/离线原版/报告/OFF193_混战模式_阶段D_1117.md`（§八 · §九 · §十）；
>   坑 **322–329**；⏭ 剩：④ 等用户举例 · 池按钮高亮/飘出卡槽残留 · 副战将手感 · 联机混战房真人 · 出包（⚠️ 重打 DLL）。

> 🆕 **2026-11-17 第一百九十四会话（用户三令：OFF-191 核销 / OFF-192 长期挂着 / 继续主线做新模式）**：
> ① **`OFF-191` 已核销**（用户拍板，不再等观感验收；明细 → `历史/任务_离线原版_已核销明细_20261108.md`）。
> ② **`OFF-192` 长期挂着**（P3 引擎默认开关；⛔ 不主动改默认、不主动提醒）。
> ③ **`OFF-193` 混战模式已开工并推进到「能建、能存、能打」** ——
>   **A 数据/规则**：事件 `OfflineMelee`（服务端模板 + 排行榜定义）· `PlayModes=15` **不能 patch 事件 getter**
>   （il2cpp cctor 阶段 AccessViolation，坑 315）⇒ 改 patch 消费方 `GameModes.GetActiveEvent(PlayModes)`；
>   卡组标记 `warcry=WFM1|SUB=<副将>|S=<卡id>xN,…`；`CardDeck.gameMode` 是 `Nullable<PlayModes>` 反射写不进（坑 316）
>   ⇒ **服务端落盘归一化 gameMode=15**；`MeleeDeckRules` selftest 正/负三例 PASS。
>   **B 入口**：收藏→卡组→选择游戏模式 **第 2 页 = 混战**（上一页/下一页 + 标题 + 用户给的卡图 `mode_melee_p.raw`）；
>   在线对战→创建房间 **第 3 页 = 混战 / 混战（人机）**；`ApplyRoomModeGameplay` 对 15 套 `OfflineMelee` 参数。
>   **C 编辑器（功能通、视觉待收）**：原版编辑器上克隆副栏抽屉（影子卡组 `DeckListDrawer.Initialize` prefix）+ 顶部
>   `主卡池/副卡池/副战将` 三按钮 + 副池加减卡 + 保存写 `warcry`；⛔ 混战必须跳过 `DeckUtility.RemoveInvalidCards`
>   （它会删光非主阵营卡，坑 317）。**E**：混战（人机）= 玩家混战卡组 vs 原版经典练习 AI，`StartMatch(OwnDeckTraining)`，
>   实机进战斗且 turn 推进。
>   ⏭ 剩：副战将重选手感/双栏视觉 · **D 天赋窗（主+副各 1 选 1）/特殊资源只随主阵营** · 卡组详情→练习链路 · 联机混战房真人 ·
>   经典/冲突/2v2 回归 + `hook_audit`。报告 → `资料/离线原版/报告/OFF193_混战模式_阶段ABC_1117.md`；
>   坑 **315–320**；DLL **`93d217f1f368208c82c05a4b114b5626`**；⚠️ 出包要重打 DLL 与 `wf_server.exe`。
>   🆕 **2026-11-17 追加（用户 3 条）**：① **选战将流程** —— 混战先选主+副战将再开卡池；任一战将点回卡池
>   ⇒ 回到选战将界面（`OpenCardInformation` prefix 拦战将行）；② **副战将槽**始终可见（空槽写「副战将/主战将」）
>   并清掉原版 `Initialize` 残留的旧战将克隆行；③ 卡图/效果文本核查（子代理，先死灵后全阵营）：
>   **13 阵营 39 张防御卡卡图 GUID 39 个互不相同、文本齐全，数据层没有串图**；用户看到的「死灵防御卡=兽人图」
>   是原版隐藏副本 `Earthquake`（`03b4f101…`，spellType=200 进攻、借 GOF49 Gretchen Tower 图、无文本、`show=0 Hide`）
>   —— 根因 = 我们的混战池没走原版 `show/inventoryOptions/IsHidden` 过滤（187 张隐藏卡会进池、23 张借图）。
>   已修：`MeleeProbe.IsEligibleCard` 统一过滤 + 打开编辑器清理旧存档坏卡（主池 181→115 / 副池 86→68；坑 **321**）。

> 🆕 **2026-11-16 第一百九十三会话**：`OFF-191` 的 **P3 自身复验完成** —— 换 **右队 P4** 才暴露
> `B4TurnCo` 用座位奇偶当队伍的缺陷（敌方座位被装进我方侧），已改 `TeamOfSeat`；顺带修 `SwapSeat`
> 手牌指针竞态（`inv.I5`）与**结算后冻结**（postBattle 停自愈 / P3 循环 `loop.stop` / `_NextTurn` 交还引擎）。
> **问题 5 手卡显示模型已落地**：敌方回合不再把底部还原成本机手牌（顶部敌方卡背照常、张数可见），
> 等用户观感验收；🔴 **P3 默认开 = 用户 2026-11-16 定「按建议执行 ⇒ 保持默认关」**，并已**挂成 `OFF-192`**
> （等用户实机验收 2v2 后给口令再议切换；⛔ 不主动改默认、不主动提醒）。1v1 练习回归 + `hook_audit` 零泄漏 **PASS**。
> 🆕 **`OFF-193` = 新增「混战模式」**（主 20 + 副 10 · 双战将 · 双卡池 · 回合开始天赋窗 · 建房第 3 页 + 卡组模式第 2 页），
> **方案 v3 已定稿、无剩余决策，待用户发开工令**（报告：`资料/离线原版/报告/OFF193_混战模式_实施方案_1116.md`）。
> 🆕 追加修两条用户反馈：**结算前空白弹窗** = `UpdatePooledTrophies` 的 `NotImplemented`
> （`server.py` 加 `Handle` 兜底 + 分支模板，⚠️ 出包要重打 `wf_server.exe`）；**2v2 克隆战将少 +10 血**
> （练习事件 `warlordLifeChange` 补齐，四座一致）。
> DLL `c19c623f0fbc5194db7dc57df6b01e27`；坑 **308–314**；报告 `报告/OFF191_P3复验与手卡显示模型_1116.md`。

> 🆕 **现读（2026-11-16 第一百九十二会话收尾）**：ACTIVE **7 条** = `OFF-191` + 原 6 条（全等用户）。
> **本会话（192）**：① **坑 301 三条全装**（`AddDrawSpecificCard` 7→6 参、`BroadcastUnitSummoned` 2→3 参
> **+ 第 4 实参 `false` 是「只找非静态」而它是 `static`**；`hook_audit.py` 的 `KNOWN_NOT_INSTALLED` 清空；
> 1v1 `hook_audit` 零泄漏 PASS）· ② **2v2 本地房战将阵亡后结算不出**已修（`CurrentPlayingEvent` 未设 ⇒
> `GameModes.CombatFinished` 首句 return；两局含连打第二局结算链全走通）· ③ **用户 6 条反馈**：
> 4 房间不出名片（坑 303）· 3 电脑阵营跟玩家（坑 306）· 1/2 电脑初始手牌只剩 1 张（坑 305）·
> 6 回合间隔 1.5 s（坑 307）**均已修/已加并实机验**；**5 手卡切换动画未做（口径已定）** ——
> 两边队伍各自看自己当前行动队友的手卡，需把「显示座位 / 装载座位」按队伍解耦。
> DLL **`df6b4a1892d7bed69b3899d3c45ef179`**；报告 `报告/OFF191_2v2五条反馈与结算_1116.md`；
> 交接 → `Unity/资料/完全复刻/交接_第一百九十二会话.md`。
> ⚠️ 下次出包（`LONG-01`）必须重打 DLL。
>
> （以下为第一百九十会话存档）🆕 **现读（2026-11-16 第一百九十会话收尾）**：ACTIVE **7 条** —— **`OFF-190` 已整条核销**（19 条全部完成，
> 用户亲测断网可进游戏；明细 → `历史/任务_离线原版_已核销明细_20261108.md`）· `OFF-191`（2v2 重构：**P0 + P1 + P2 已落地并实机验**
> （P0 = 钩子作用域表 + `b4:hit` + `hook_audit.py`；P1 = `SeatBinding` + 4 条不变量；P2 = `BattleDriver` 单一分叉
> （`WF_B4_DRIVER=native` 可 A/B）；1v1 三模式 + 2v2 全 PASS、`b4:inv`/`b4:bind` 零违例；**P3 `B4TurnCo` 已实机跑通 8 拍**
> （四座轮转、`b4:turn` 每拍 1 行，双跑结构上消失；默认关，`WF_B4_TURN_ENGINE=1` 启用），长局/结算/1v1 回归待验）· 原 6 条（`OFF-138/162/168/173/175/178`，全等用户）。2026-11-16 `LONG-01` 已出包：
> `打包专用文件夹\WarpforgeOffline_便携版_20261116`（2.6 GB）+ `Warpforge离线版1.2.zip`（2,730,761,339 B / 1,459 条目），
> prepack **PASS 37 / WARN 2 / FAIL 0**。
> 🆕 2026-11-16（服务器相关，用户口径）：**连接错误弹窗改成「10 s 宽限内静默、超时才弹 + 重试/关闭」**
> （`WF_OFFLINE_ERR_GRACE` 可调；重试走真 `/__health`）· **2v2 保留联机房**（左卡，可见可加入）；
> **新增「2v2（人机）」卡**（右卡）= 纯本地房，不建 Photon 房、进房即切回本地基址 · 提示弹窗 2 s 自动收起。
> 报告 → `报告/服务器错误弹窗与2v2本地房_1116.md`；DLL `0bf8afb37fea97fff852766a8db06023`。
> 第二批摘要：① **进游戏不再检查云服务器**（启动链零云端请求），点「在线对战」卡才 `/__health` 检查；
> 失败不开面板 + 弹窗指导去 设置→账户 断开重连（可达/不可达两路实机验过）· ② 设置-账户页右下新增说明文字
> （输入 warpforge / 点注册连接；切换账户断开）· ③ 选秀战将候选存在 run 存档里（不重开就固定）；新增
> **「刷新战将」按钮，每笔 run 限 3 次**（退出重进保持、新 run 清零；进入自动重掷默认关）· ④ 卡包页「免费」
> **限 3 次** + 右侧新增 **「放弃」**（回到选秀入口可重开）· ⑤ 坑：`OnReRollFailed` 补丁会启动即栈溢出（已不挂）、
> `GetComponent` 返回基类代理需 `TryCast<T>()`、克隆按钮有多个 TMP 要全清。
> DLL `09f9dcad049e5c25ca8492e2ac2b8a1b`；报告 `报告/OFF190_启动云检查与选秀刷新_1116.md`。
>
> （以下为 2026-11-15 夜存档）🆕 **现读（2026-11-15 第一百九十会话 · 夜）**：ACTIVE **8 条** —— `OFF-190`（用户 9 条 + 追加 5 条，10/11 已处理，
> 只剩 **④ 无网可玩等用户断网复验**；⑦ 手牌上限用户已定 **保持 2v2 放宽**）· 🆕 **`OFF-191`**（2v2 外壳「复制原版代码」
> 重构，**方案已出、用户定以后再做**）+ 原 6 条（`OFF-138/162/168/173/175/178`，全等用户）。
> 追加摘要：① 在线房间就绪闸已修（真缺陷 = 客机一进房就点亮开始按钮；现要求 `guestReady=1`，按钮文案三档
> 「等待玩家 / 等待对方准备 / 开始游戏」；⚠️ 本机双开 Photon `room=null`，ready 同步需用户真机确认）·
> ② 选秀战将随机性：同进程 5 次全不同、重启后不同 ⇒ 未复现「三个固定」，补位 RNG 固定种子已改时间种子 ·
> ③ `OFF-191` 推荐方案 C（模式分叉 + 驱动接口，先做 P0 钩子作用域表）。DLL `ab81b51a8b6546a94864432168943460`。
>
> （以下为第一百八十九会话存档）🆕 **现读（2026-11-15 第一百八十九会话收尾）**：ACTIVE 仍 **6 条**、全部等用户（`OFF-138/162/168/173/175/178`）；
> 本会话处理 **`OFF-183` 余波 4 条用户复查反馈**（不新开任务 ID，已落 `历史/任务_离线原版_已核销明细_20261108.md`）：
> ① 2v2 **队友手卡散开** = `SwapSeat` 早退 + 手牌指针串牌 ⇒ 已修（坑 293/294）；
> ② **手卡张数** = 队友拍从本机手牌出牌 / 后手卡按「侧」取 raw ⇒ 已修（坑 293/295；换牌补牌本身正常）；
> ③ **练习局战将 ≤10 血不再受伤** = **原版 FTUE 新手保护**（`winCount=0/2` 命中、离线胜场永远 0）⇒ 已 patch
>   `MatchData.GetBotConfigFTUEShouldUseFirstGameLogic()` 返回 false（坑 298），实机战将 22→8→7→3→1→-1 阵亡；
> ④ **2v2 天赋串到经典/冲突** = `_local2v2` 从不清零 ⇒ 新增 `ResetLocal2v2`（坑 296，实机 `reset2v2`）；
> 另：压暗层守卫扩到**所有战斗**（坑 299）、只读诊断钩子一批、`FindMethod` DeclaredOnly（坑 300）。
> 交接 → `Unity/资料/完全复刻/交接_第一百八十九会话.md`；DLL `13bc84fbb9939bdc3acd424ed58102ee`；坑 293–300。
>
> 现读（2026-11-15 第一百八十七/八十八会话收尾）：ACTIVE **6 条**，全部等用户（`OFF-138` / `162` / `168` / `173` / `175` / `178`）；
> **`OFF-183`（2v2）已整条核销**（D4 结案=截图伪影 · D5/D3 已修 · AI 卡死/开局双跑按用户口径不修 · alerts 结束观察；
> 真人对战验收由用户做）→ `历史/任务_离线原版_已核销明细_20261108.md`。
> 🆕 **2026-11-15 第一百八十七/八十八会话**：① **敌方回合我方手牌消失**已修（`RestoreHandDisplay` + `_shownHandSeat`，坑 284）；
> ② **2v2「有点卡」**已修（新增 `phase0/perf.tsv` 探针开销采样，元凶 = UiNav/ProfileFix/Config/Inventory 的秒级全场景扫 +
>   `DisconnectPopupProbe` 每帧 2 ms；修后 OnUpdate 4.5–5.6 ms → 0.24–0.31 ms，坑 285）；③ 机器人换牌窗残留（坑 286）；
> ④ **D4 结案 = 截图伪影**（窗口 8–12 px 不可见边框透出背景；`wf_click.py shot` 改成只截客户区，坑 289）；
> ⑤ 天赋窗「选择」按钮跟着面板走（坑 288）+ 压暗层残留守卫（坑 290）；
> ⑥ **启动先本地、云端健康才连** + 非在线流程不弹「连接服务器出错」（新探针 `ServerErrorPopupProbe`，坑 291），
>   「初始化Game UI失败」= `SceneInitializer.OnInitializableError`，钩子在、近期未触发；
> ⑦ **2v2 四座各一副随机卡组**（坑 292）；⑧ **`LONG-01` 已出包**（`打包专用文件夹/WarpforgeOffline_便携版_20261115` 2.6 GB +
>   `Warpforge离线版1.2.zip` 2.54 GB，prepack PASS 35/WARN 2/FAIL 0）；⑨ **`LONG-02` 版本 1.2 全齐**（云端
>   `WF_PHOTON_EXPECT_VERSION=1.2` 已 SSH 改好）。DLL `1a2ee2a6a1388b104468bba349618d3e`；坑 284–292；
>   交接 → `Unity/资料/完全复刻/交接_第一百八十八会话.md`。
> 🆕 **2026-11-15 第一百八十六会话（`OFF-183` · 交接 §四 ①②③ 全做完）**：
> ① **重复登场真根因** = `PlayCardTypeValue()` 查错枚举（AI 动作 `AvailableAction.actionType` 是 `PlayerActions.playCard = 0`，
>   旧码按 `BattleActionType.playCard` 查 ⇒ `Enum.Parse` 恒抛 ⇒ **-1**）⇒ `skip.inPlay` / `skip.doublePlay` 两道闸**从未生效**。
>   修好后实机拦下重复出牌并落 `alerts.tsv play.double`（坑 **276**）。
> ② **`TurnStarted n=2` 对照**：**原生 1v1 一拍一次**（`turn=1..11`）；2v2 那次双跑与 **224 s 的 AI 长停滞同段**，两次复跑未复现（待收口）。
> ③ `hand.gap` 假阳性（换手牌等待窗口）已修（坑 **278**）· `deploy.repeat` 误报（回手后再打出）已改判（坑 **279**）·
>   `talent.timeout`「开窗 0.2 s 被关」= `b4_cmd.txt` 残留 `endturn` 的假象（坑 **277**）。
> ④ **2v2 长局显示问题**（用户要求长局里截图检查）：D1 换牌窗与天赋窗同屏 · D2 自动完成后压暗层残留 · D4 战斗里残留主菜单左右边条 · D5 换牌后大图面板残留；D1/D2 **已改待实机确认**，D4/D5 待查。
> DLL `d995538d0382ad285af6a6edd971c0ec`（停滞判据改为「距上一条动作多久」，长但活跃的 AI 回合不再误报）；坑 **276–283**；报告 `报告/OFF183_重复登场与双开局_1115.md` · `报告/OFF183_2v2长局观测_1115.md`。
> 上一会话（185）：天赋窗反选/选目标/间隔 0.7 s/挡板/2v2 能量/停滞自愈，坑 268–275，DLL `3e614ecb…`。

- **`OFF-183` 2v2**：✅ **已完成子项 18 条全部核销**（用户 2026-11-15 指示；含「绿眼镜 = 去掉、不做」），
  明细 → `资料/离线原版/历史/任务_离线原版_已核销明细_20261108.md`
  「🆕 2026-11-15（第一百八十六会话）核销」。**仍 ACTIVE 的只剩 4 条**：
  ① **真·AI 卡死**（186 把「长而活跃的 AI 回合」排除后仍未复现；`b4:stall snap` 带 `aiAge/aiCur/bmActive`）·
  ② 「开局双跑」（原生 1v1 一拍一次；2v2 只在 14:09 那段长 AI 回合出现过一次，之后 5 轮未再现）·
  ③ `alerts.tsv` 继续观察（`hand.gap` / `deploy.repeat` / `turn.stall` 判据 186 全部改过）·
  ④ **2v2 长局显示问题**：D4 战斗里残留主菜单（最稳复现）· D5/D3 换牌后大图残留 —— 待查；
  D1 已改未复验 · D2 已实机确认修好（见 `报告/OFF183_2v2长局观测_1115.md`）。
  真人 4 端联机仍由**用户亲自做**；🔴 2v2 电脑随机性（`aiDecks`）= 用户定「主线做完后再做」。
  🔴 用户 2026-11-14 定：**共享 8 格上限保持不变**（不扩槽）。
  → `报告/OFF183_重复登场与双开局_1115.md` · 坑 276–279 · 交接 `交接_第一百八十六会话.md`
- **`OFF-138` 机械神教**：⏸ 用户暂停，等命令恢复（效果与数值未写完）。
- **`OFF-162`**（等数值/音频）· **`OFF-168`**（暂缓）· **`OFF-173`**（方案）· **`OFF-175`**（方案）· **`OFF-178`**（安卓，暂停）
  —— 都是「已出方案/等用户」，⛔ 不主动开工。
- **长期**：`LONG-01`（打包）/ `LONG-02`（版本）/ `LONG-03`（邮件），永不核销。
- **另一个项目（不在本仓库）**：`E:\视频剪辑工具\` —— 本地网页版视频剪辑工具（AI 可驱动 + 字幕拖框 + 配音/语音克隆）。
  进度看它自己的 `进度_P0P1.md` / `进度_P2.md` / `方案_1109.md`；⛔ 不要拿 `资料/离线原版/` 的任务表管它。
- ⛔ `OFF-131` 已并入 `LONG-01`；⛔ 不再按旧的 D:\4 复刻任务开工。

---

## 五、D:\4 复刻工程（只读参考）

- **暂停**（等用户通知）；**不再新增复刻任务**、不再跑 Unity 自检、不改 `Unity/MyGame`。
- 需要旧判据 / 资源地图 / 反编译用法时：看归档的旧 CLAUDE.md，或 `D:\4\Unity\资料\`。
- 现有 `Unity/资料/交接_*.md`、`任务线/`、`项目任务.md` 都是**历史**，⛔ 不要拿它们当离线版待办。

---

## 六、变更记录

- 2026-11-09：按用户要求瘦身；旧全文归档到 `Unity/资料/历史/CLAUDE_md_复刻工程全文_20261109.md`；
  重心改为离线版，新增长期任务（打包/版本/邮件）与离线版命令、真相源表。
- 2026-11-14（第一百七十五会话）：§三 常用命令加「双开必须用 PID」（坑 223，`wf_click.py pidlist`）；
  §四 当前优先级从「2026-11-09 · ACTIVE 2 条」更新为「2026-11-14 · ACTIVE 8 条」，
  并把 **`OFF-185` 商店列为下一个会话的重点**。
- 2026-11-14（第一百七十六会话）：§三 再补「同 PID 多窗口要加标题子串 / 可用 hwnd」（坑 230）；
  §四 更新为 **ACTIVE 7 条·全部等用户**，`OFF-185` 商店与 `OFF-186/187/188` 已核销
  （交接 → `Unity/资料/完全复刻/交接_第一百七十六会话.md`）。
- 2026-11-14（第一百七十七会话）：新增 **`OFF-189` 选秀模式**（ACTIVE 7 → **8 条**）；§四 把它列为
  **下个会话第一件事**（选秀匹配走 Photon、默认启动必弹「连接服务器出错」，用户定「加人机按钮」）；
  新增坑 **237/238**；交接 → `Unity/资料/完全复刻/交接_第一百七十七会话.md`。
- 2026-11-14（第一百七十八会话）：**`OFF-189` 完成并核销**（ACTIVE 8 → **7 条**）——
  选秀「搜索中…」窗加并列「人机」按钮，点击走原版 `ChangeToBotBattle` 进人机对局；
  顺带吞掉选秀的匹配错误弹窗（否则按钮点不到）。新增坑 **239–242**（真窗口是 `SearchingMatchWindowDemo` ·
  Photon 二次失败 43 ms · 按钮父容器的 LayoutGroup 只能 Destroy · 缩尺寸必须 `localScale` + 补锚点偏移）。
  报告 `报告/OFF189_人机按钮_1114.md`；交接 → `Unity/资料/完全复刻/交接_第一百七十八会话.md`。
- 2026-11-14（第一百七十九会话）：**`OFF-183` 2v2 系统性排查**（仍 ACTIVE 7 条）—— 原版棋盘机制取证（每翼 `slotsPerSide=4`、`InsertMinion` 索引插入=连续、战将不占槽、两块棋盘不镜像）；实机修掉两条硬缺陷：① **翼列表 `leftMinions/rightMinions` 重复项** ⇒ 部队位置乱/左右横跳；② **AI 回合空转**（同一动作连发 14 次、卡 3 分钟）⇒ `sameActionBreak`。新增坑 **243/244**；🔴 用户定「**共享 8 格上限不变**」；⏭ 新会话继续：动画在队友回合重演 · 队友回合 UI 仍可交互。
  报告 `报告/OFF183_2v2系统梳理_1114.md`；交接 → `Unity/资料/完全复刻/交接_第一百七十九会话.md`。

- 2026-11-15（第一百八十三会话）：**`OFF-183` 动画/闸/天赋/换牌窗/告警**（仍 ACTIVE 7 条，未核销）——
  ① **回合闸自锁**已修（⛔ 不能拿 `resolvingTurnEndFlag`/`actionQueue` 判忙，它们含被闸住的这次结束回合本身；补发前 1 s 免闸窗口）；
  ② **换手牌四段顺序 + 1 s 间隔**（旧手牌飞出 0.55 s → 1 s → 引擎 `SetupCardInHand` 入手 → 1 s → 抽卡 → 1 s → 天赋窗），
  代码驱动动作间隔 3 s（动画 2 s + 间隔 1 s）；③ **天赋窗**：标题直接写 `titleTextField` 的 TMP（I2 Localize 拦不到）、
  只认真实输入（`EndSelectionWithDelay` 会随机替玩家选）、0 张 `needOne`、电脑座位 `aiPick` + 出牌门闸；
  ④ **手牌幽灵卡/空位**：每拍按 GO id 去重 + 当前座位被关掉的卡补开；⑤ **场上卡牌始终显示**（跳过正在播动画/特效的卡，
  隐藏前先 `IsOnBoard`）；⑥ **换牌窗第 4 张卡**：布局按前两帧等差对齐；第 4 颗按钮偏窄 = 父级半倍缩放（lossyScale 6.05 vs 12.36）；
  ⑦ **新增 UI 导航工具 `UiNavProbe`**（`ui_cmd.txt`：state/click/clickoff/path）与 **告警表 `alerts.tsv`**；
  ⑧ `Battle4Probe.cs` 曾被批量脚本改坏、已按成员边界重建并 0 error 编译（坑 259）。新增坑 **253–263**；
  DLL `e6b1669be6c7dc233f029bbe7d6ada32`；报告 `报告/OFF183_四修与动画重放探针_1114.md`；交接 → `Unity/资料/完全复刻/交接_第一百八十三会话.md`。

- 2026-11-15（第一百八十四会话）：**卡牌「多选一」闸口修正**（`OFF-183` 仍 ACTIVE 7 条）——
  用户报「星界军卡弹出基因窃取者教会三选一」「卡尔加（UM46）天赋看着像提古里乌斯」。查明两条**同源**：
  `ChoiceFixProbe` 断点 B（`_fixB` 默认开）把「`choicesDefinition.targetsAffected == any` 且 `filterSpecificCards` 非空」
  的卡一律开闸，而原版 `CardScript.NeedsToChooseFromPool` 对 `any` **恒返回 false**（反编译 `CardScript.cs:10219`）。
  全库命中 **11 张**，其中 **5 张是战将天赋**（卡尔加 / 列昂图斯 / 登克勒 / 风暴统领 / 简·扎尔）；
  卡尔加天赋 `Master Tactician` 的候选表与提古里乌斯 `Master of Arcana` 完全相同（3 张 UM 灵能）⇒ 观感错位；
  星界军 5 张卡的候选表原本就写着 4 张 GSC token（原版死数据）。
  **改动**：`_fixB` 默认 `false`（断点 A 保留；调试用 `WF_CHOICE_FIXB=1`），DLL `2e7ed91e6d08ba7bff6ecf95cc867baf`；
  实机 2v2（P4 · 卡尔加卡组）验证：天赋窗 = 2 张「战术大师」，打出后 `CHOICE-FIXB … skip reason=WF_CHOICE_FIXB=0`
  且无 `ChooseCardMenu`。另派子代理做全量卡牌审查（1,351 卡 / 66 战将 / 251 多选一 / 776 有图）：卡数据无串、
  角色卡无错挂立绘、服务端卡表 0 差异、uniqueId 无重复。新增坑 **264**；
  报告 `报告/OFF183_多选一开闸与阵营串味_1115.md` · `报告/卡牌效果与阵营对应_审查_1115.md`。

- 2026-11-15（第一百八十四会话 · 续）：① **2v2 等待对手恢复 120 s 超时**（用户要求；`RoomWaitCo` 去掉 2v2 跳过分支，
  实机 02:10:38→02:12:38 = 120.0 s，超时后回列表、刷新 `n=0` 房间已解散；DLL `2d792cbe6096ed3f771bb8e3b7c90db7`；
  报告 `报告/OFF183_2v2等待超时_1115.md`）。② **卡牌效果代码级全量校验**：1,358 张 typetree（1,351 正式 + 7 张 `#HB_*`），
  引用零悬空、uniqueId 零重复、卡图 GUID 全部命中 catalog；11 张原版死数据候选池、8 张跨阵营全在其中、
  13 张 choiceEnchantment 空附魔为原版设计；报告 `报告/卡牌效果_代码级校验_1115.md`（脚本 `_tmp_view/scripts/card_effect_validate.py`）。
  ③ **绿「眼镜」按钮**查明 = 原版 `BattleManager.chatButton`，首回合后一直显示；大图详情里另有一颗同图标语音按钮（关窗消失），
  实机 `s242_1115_choicefix/30–32` 证明两者独立（坑 265）。④ **2v2 电脑随机性（`aiDecks`）未解决** —— 同侧两座仍共用一份 raw。

- 2026-11-15（第一百八十四会话 · 主线推进）：`OFF-183` 交接 §六 ①②④ ——
  ① **两张相同天赋 → 手里两张（已修+实机）**：引擎 `ResolveCreateHandCard` 协程在 `targetCard==null` 时整段跳过
  （反编译 `_ResolveCreateHandCard_d__512__MoveNext.c` state0）；改成 `BattleCardManager.CreateCard(raw, parent, isPlayer, army)`
  + 加进当拍座位手牌列表。实机 P4 卡尔加：`done chosen=2`，dump 两条同 uniqueId 不同 GO（`#-197244` / `#-201670`）。
  ④ **UiNavProbe**：场景遍历 20000/24 → **60000/32**；无文字按钮用 GameObject 名/父链名；新增 `find <名字>` 与
  `clickname <名字>`（深层找第一个 onClick）。`clickname MulliganContinueButton` 4 s 后出 `turnStart`，换牌窗不用鼠标坐标。
  ② **重复登场未结案**：本轮 3 条 deployAnim 全 n=1；托管层两处 `MoveMinionIntoSlot` 都传 `useMinionConversionAnim=false`，
  同 GO 重放只能来自 `PlayMinionFromHand` 第二次调用 ⇒ 下一步盯同 GO 的 `b4:fx playFromHand` 重复。
  DLL `7ca0c3d830df6f14b8f6b2664dba702a`；坑 **266/267**；报告 `报告/OFF183_天赋第二张与UiNav_1115.md`。

- 2026-11-15（第一百八十五会话）：用户 6 条 + 内部 2 条，全部实机验证，**无任务核销**（`OFF-183` 仍 ACTIVE）——
  ① 天赋窗**反选**（原版 `SelectCardButtonFrame.SelectButtonOnClick` 选中后无条件置灰；postfix 重设，确认按钮常亮 + `needOne`）；
  ② **选目标卡住**（`NeedToChooseMinionTarget` 首条判 `card.isPlayer`，本方 AI 座位进 `UIstate=9` 等鼠标 ⇒ 非本机座位直接 `false`，
  ⛔ 不要用 `FinishedChoosingAbilityTargetByClick`，会 NRE）；③ 动画间隔 **1 s→0.7 s**（`AnimGap`、动作间隔 2 s+0.7）；
  ④ 审计：只有手牌四段/天赋窗等待/AI 动作 3 处前台用间隔，背景特效不受影响；
  ⑤ 天赋窗 **全屏点击挡板**（自建透明 Image，raycastTarget=true，菜单前一个兄弟位）；
  ⑥ **2v2 能量**：座位首次轮到先垫 `StartingMana + HeroInitialManaModifier`（首回合 2/2，之后每座位每回合 +1）。
  内部：重复 `ResolvePlayCardFromHand` 协程闸（丢协程时要清 `resolvingActionFlag`）；深局停滞定因 + raf 连续 >15 s 自愈
  （实机 turn 28 / `turn.stall` 0 次）；手牌重复挪进 1 s 心跳去重。
  DLL `3e614ecbbf1b1f6f49a0016f057a2175`；坑 **268–275**；报告 `报告/OFF183_天赋反选与选目标卡住_1115.md`；
  交接 `交接_第一百八十五会话.md`；截图 `s244_1115_off183/` · `s245_1115_blocker/`。

- 2026-11-15（第一百八十六会话）：**`OFF-183` 交接 §四 ①②③ 全做完，无任务核销** ——
  ① **重复登场真根因**：`PlayCardTypeValue()` 查错枚举（AI 动作是 `AvailableAction`，`actionType` 类型 = **`PlayerActions`**，
  `playCard = 0`；旧码按 `BattleActionType.playCard` 查、那边只有 `playCardFromHand = 5` ⇒ `Enum.Parse` 恒抛 ⇒ **-1**）
  ⇒ `skip.inPlay` / `skip.doublePlay` 两道闸**从落地起从未生效**（全库日志 0 次命中）。改查 `PlayerActions.playCard` 后
  实机拦下 `UM52#-176072`（同一动作 2.8 s 后又挑一次、法力 0）+ `alerts.tsv play.double`。
  ② **`TurnStarted n=2` 对照**：**原生 1v1 一拍一次**（`b4:turn … turn=1..11`，不开外壳）；2v2 那次双跑
  （14:09:17 / 14:09:51，`_NextTurn` 协程指针不变；反编译 `state=2` → `LAB_1809aaf0c` 重跑开局段）与 **224 s 的 AI 长停滞同段**，
  两次复跑（`turn=1..10`）未再复现 ⇒ 留作收口项。
  ③ 顺带：`talent.timeout`「开窗 0.2 s 被关」= `b4_cmd.txt` 残留 `endturn` 的假象；`hand.gap` 换手牌等待窗口假阳性已修；
  `deploy.repeat` 误报（回手后再打出）改判 `deploy.replay`；天赋窗真人路径（反选 / 两张全选 / 继续）实机通过。
  DLL `827830f9fd54452d3bdcf9b794d03b44`；坑 **276–279**；报告 `报告/OFF183_重复登场与双开局_1115.md`；截图 `s246_1115_off183/`。

- 2026-11-15（第一百八十七/八十八会话 · 同日连续）：**`OFF-183` 整条核销**（用户 2026-11-15 定）——
  ① **敌方回合我方手牌消失**：手牌 UI 按侧一块，队友拍换走后对手拍没换回 ⇒ 新增 `_shownHandSeat` + `RestoreHandDisplay`（坑 284）；
  ② **2v2 卡顿**：新增 `phase0/perf.tsv` 逐探针计时，元凶 = `UiNav.WatchScreen` 每秒全场景遍历（尖峰 110–127 ms）/
     `ProfileFix`·`Config`·`Inventory` 秒级全量扫 / `DisconnectPopupProbe` 每帧 2.2 ms / `MenuLayout.FindLayout` 每秒重扫；
     修后 OnUpdate 平均 4.5–5.6 ms → 0.24–0.31 ms、峰值 153 → 7.6 ms（坑 285）；
  ③ 机器人换牌窗残留（坑 286）；④ **D4 结案 = 截图伪影**（`GetWindowRect` 含 8–12 px 不可见边框，`PrintWindow`/客户区都没有；
     `工具/wf_click.py shot` 与 `wf_record.py` 改成只截客户区，坑 289）；⑤ 天赋窗「选择」按钮跟着面板走（坑 288）；
  ⑥ 压暗层（Shade）残留守卫（坑 290）；⑦ **启动先本地、云端健康才连** + 非在线流程不弹「连接服务器出错」
     （新探针 `ServerErrorPopupProbe`，坑 291）；「初始化Game UI失败」= `SceneInitializer.OnInitializableError`，钩子在、近期未触发；
  ⑧ **2v2 四座各一副随机卡组**（`Set2v2SeatRaws`/`SeatRawFor`，坑 292）；
  ⑨ **`LONG-01` 出包**：`打包专用文件夹/WarpforgeOffline_便携版_20261115`（2.6 GB）+ `Warpforge离线版1.2.zip`（2.54 GB，真 ZIP），
     prepack **PASS 35 / WARN 2 / FAIL 0**，包内冒烟通过；重打 `wf_server.exe`、刷新 `WfOfflineData`（对拍 0 差异）；
  ⑩ **`LONG-02` 1.2 全齐**：云端 `WF_PHOTON_EXPECT_VERSION=1.2`（SSH 已改，`version_guard=1.2`），与客户端/包 `版本.txt` 一致。
  DLL `1a2ee2a6a1388b104468bba349618d3e`；坑 284–292；交接 → `Unity/资料/完全复刻/交接_第一百八十八会话.md`。

- 2026-11-15（第一百八十九会话 · `OFF-183` 余波 4 条用户复查）：① **2v2 队友手卡散开** = 队友拍 `SwapSeat` 因
  `_loadedSeat` 与手牌指针脱钩而早退 + `PlayerHand.currentHand` 被当显示开关导致别家抽牌落进本机手牌 ⇒
  加「手牌列表必须是该座位的」早退判据 + 三个加牌入口 `RestoreTrueHandPointer` + 幽灵手牌清理（坑 293/294）；
  ② **手卡张数** = 队友拍从本机手牌出牌 / 后手卡用 `RawForSide` 取到别阵营 ⇒ 已修（坑 293/295；换牌补牌本身正常）；
  ③ **练习局战将 ≤10 血不再受伤** = **原版 FTUE 新手保护**（`CardScript` 里 `isPlayer && currentHealth<=10 &&
  ShouldBecomeInvulnerableWithLowLife` ⇒ `AddTraitSilently(invulnerable)`；flag 来自 `AIBotsConfig.BotListFTUE` 的
  `winCount=0/2`，离线练习胜场永远 0 ⇒ 每局命中）⇒ patch `MatchData.GetBotConfigFTUEShouldUseFirstGameLogic()` 返回 false，
  实机战将 22→8→7→3→1→-1 阵亡（坑 298）；④ **2v2 天赋串到经典/冲突** = `_local2v2` 只置 true 从不清零 ⇒ 新增
  `ResetLocal2v2()`，见过 Arena 后离开战斗场景 2 s 复位（坑 296，实机 `b4:seat reset2v2`）；另：压暗层守卫扩到
  **所有战斗模式**（用 `GameWindow.IsOpen` 判合法压暗，坑 299）、只读诊断钩子一批（`battle:CounterText/Adjusted/AddEffect/
  AddTraitSilently`）、`ProbeUtil.FindMethod` 是 DeclaredOnly 要用 `FindMethodInHierarchy`（坑 300）。
  DLL `13bc84fbb9939bdc3acd424ed58102ee`；坑 **293–300**；报告 `资料/离线原版/报告/OFF183_手牌指针与2v2外壳_1115.md`；
  交接 → `Unity/资料/完全复刻/交接_第一百八十九会话.md`。⚠️ 下次出包（LONG-01）必须重打 DLL。

- 2026-11-16（第一百九十二会话）：**坑 301 修复 + 2v2 五条反馈 + 结算修复**（ACTIVE 仍 7 条，未核销任务）——
  ① **坑 301 三条全装**（用户拍板）：`AddDrawSpecificCard` 代码按 7 参、实际 **6 参**（两处）；
  `BroadcastUnitSummoned` 按 2 参、实际 **3 参**，且 `FindMethodInHierarchy(..., false)` 的 `false` = 「只找非静态」
  而它是 `public static`（两个错叠加）⇒ 全部改为正确参数 + `isStatic=true`；`Post_UnitSummoned` 改取 `__args[1]`；
  `hook_audit.py` 的 `KNOWN_NOT_INSTALLED` 清空。实机三行均 `OK`、`b4:fx summoned card=ASH5#-198452`、
  1v1 `hook_audit` **零泄漏 PASS**。
  ② **新缺陷已修（坑 304）**：2v2 本地房**战将阵亡后结算不出、敌人停手** —— 根因 `GameModes.CombatFinished` 首句
  `currentEvent == null ⇒ return`，本地房走 `StartMatch` 从未设 `CurrentPlayingEvent`；开局前设成 `PracticeEvent`。
  实机两局（含**连打第二局**）`COMBAT-FINISHED → PROCESS-MATCH-RESULT → SFS → EndBattleDoors` 全走通。
  ③ **用户 6 条反馈**：4 房间不出名片（坑 303，`Refresh2v2Room` 早退于 Photon 房 null）· 3 电脑阵营/战将跟玩家
  （坑 306，`DeckCollection` 未加载 ⇒ 回落玩家卡组；改「等 ≤10 s」+ `AssetLocator.GetAssets<PrebuiltDeck>()` 兜底）·
  1/2 某电脑初始手牌只剩 1 张（坑 305，换牌协程被回合推进打断 ⇒ `CompleteMulliganPhase` 没跑；电脑换牌**默认关**）·
  6 回合结束到下一名玩家留 **1.5 s**（坑 307）**均已修/已加并实机验证**；**5 手卡切换动画未做（口径已定）** ——
  **两边队伍各自看自己当前行动队友的手卡**，需把「显示座位 / 装载座位」按队伍解耦（改 `SwapSeat` /
  `RestoreHandDisplayCo` / `_shownHandSeat`）。
  DLL **`df6b4a1892d7bed69b3899d3c45ef179`**；坑 **301 转已修 + 新增 303–307**；
  报告 `报告/OFF191_2v2五条反馈与结算_1116.md`；交接 → `Unity/资料/完全复刻/交接_第一百九十二会话.md`。
  ⚠️ 下次出包（LONG-01）必须重打 DLL。
