# 会话470（承接469追加）· 优先线真 Player 复验 · 云端 social_v2 部署 · 战斗 B02 波2a · 2026-12-29

> 用户口径：先解决非战斗，尤其账号/云存档/社交，允许部署云端；然后继续其他非战斗；可以派子代理做战斗引擎代码层。主对话负责真机实跑/构建/部署/落账；子代理不跑游戏不部署。**未 git commit/push；未请用户验收。**

## 一、最终状态

- 最终 Player DLL **`65d24ed9326c761193a127c1d8c2d2ed`**，8,702,976 B（`_tmp_view/player/WarpforgePlayer_Data/Managed/Assembly-CSharp.dll`）；`PlayerBuild_s469d.log` Success/Succeeded。构建后 `git checkout -- Unity/MyGame/ProjectSettings/GraphicsSettings.asset` 还原 Unity 自动改写。
- 最终全树 Roslyn typecheck **运行时 0 / 编辑器 0**（`_tmp_view/s469_main/tc_final_r5.log`）。
- 全量 `RuleEngineTest.Run`（B02 波2a 产品代码在树时）**17349/17349 全过 rc=0**（`_tmp_view/s469_main/logs/RuleEngineTest_s469_r3.log`）。
- 生产已部署新版 `social_v2.py`（详见 §三）；`server.py` 未动。
- 工作树 76 项改动/新增（53 M + 23 ??），未提交。

## 二、主对话实跑断言（最终树）

| 入口 | 结果 | 日志（`_tmp_view/s469_main/logs/`） |
|---|---|---|
| `CardPresentation.B469_AccountCloudEdges_Assert.Run` | 追加 I 组后 **通过 157 / 失败 0**（早先 132/0 为旧版断言数） | `B469_AccountCloudEdges_r3.log` |
| `CardPresentation.B469_AccountSocialPolish_Assert.Run` | 首跑 117/1（D12 产品读口真缺陷）→修后 118/0；handoff 断言夹具两次红 E12–E15 订正后 **通过 131 / 失败 0** | `B469_AccountSocialPolish_r1..r5.log` |
| `B469_SocialCloud_Assert.Run` | Alliance 桥改动后回归 **Pass=168 Fail=0** | `B469_SocialCloud_r2b.log` |
| `B469_AllianceSentInvites_Assert.Run` | **Pass=65 Fail=0** | `B469_AllianceSentInvites_r1.log` |
| `B469_DamageHeal_Assert.Run` | **pass=173 fail=0 gap=0** | `B469_DamageHeal_r2b.log` |
| `B469_DamageHeal_Wave2_Assert.Run` | 首跑 141/4（全夹具）→ **pass=145 fail=0 gap=0** | `B469_DamageHeal_Wave2_r1.log`、`_r2b.log` |
| `CardPresentation.CloudSave_Assert.Run` | 既有回归 54/0（前轮实跑，本半场账号新改未破坏） | `CloudSave_Assert_r2.log` |
| `B469_BoosterRender_Assert.Run` / `B469_ShopShelf_Assert.Run` / `B469_CollectionDiff_Assert.Run` | 44/0、45/0、74/0（前轮实跑；本半场未改这些产品域） | 见报告469 |
| `RuleEngineTest.Run` | **17349/17349 全过 rc=0** | `RuleEngineTest_s469_r3.log` |
| Python：`test_sent_invites.py`（服务端补丁副本） | **PASS=80 FAIL=0**，旧字段对拍逐值相等 | `_tmp_view/s469_deploy/py_test_out.txt` |
| Python：上游 `test_social_v2.py` 34 用例挂补丁副本 | **34 tests OK** | `_tmp_view/s469_deploy/py_upstream_out.txt` |

## 三、云端部署（用户授权）

- 目标 `/opt/wf-playfab/social_v2.py`，SSH 只读核对基线 md5 **`a68d253e239fe6f478219d0e2c609d60`** 与 `server.py` **`e17685e30f690a25182b7047d31c31eb`** 与报告463 一致。
- 上传暂存 `social_v2.py.new_s469` md5 **`5ecf01a94205c5d55f7a0a2cd467cd58`**（本地 `_tmp_view/s469_deploy/social_v2.py` 同字节；98,530 B）；远端 `python3.12 -I py_compile` 输出 /tmp OK；`chown/chmod --reference` 对齐 `wfplayfab:wfplayfab`。
- 备份：`/opt/wf-playfab/social_v2.py.bak_20261229_190839_pre_s469_sentinvites`（原 md5 a68d…，cp -a 保留 owner/mtime）。
- `mv -f social_v2.py.new_s469 social_v2.py` 原子替换；复核线上 social_v2.py md5 5ecf…、server.py 仍 e176…；`-B` import OK VERSION 1，`SocialService._alliance_state_locked` 存在。
- `systemctl restart wf-playfab.service`：`wf-playfab active`、`wf-photon active`；MainPID **1504728**、NRestarts=0、ActiveEnter **2026-12-29 19:09:08 CST**；启动日志 `live-20261229-190908`，无 Traceback/ImportError/ERROR（journalctl grep 空）。
- 健康：生产 `GET /__health` HTTP 200 ok=true pid=1504728（新进程）。既有 `prod_smoke_s463.py` 全流程 **SUMMARY pass=14 fail=0**（临时账号注册→saved4 rev/409/401 等→admin 删号清理）。
- 新字段线上冒烟：临时账号注册→`POST /__social?op=alliance.state` HTTP 200 ok=True，**`sentInvites` 键存在、类型 list、长度 0**，旧键 ok/current/invitations/rev/serverTime/serverTimeIso 全保留；admin 删号 cleanup ok=True。临时账号已清。输出 `_tmp_view/s469_main/prod_sentinvites_schema_smoke.out`。
- 补丁内容：`_alliance_state_locked` 纯追加 `sentInvites`（仅 `fromPid==actor` 的 pending 外发，按 createdAtMs/invitationId 排序；sweep 后过期/取消/接受/拒绝等终态不列入；不改落盘/不改 rev/不新增 op/旧字段不变）。客户端 `SocialCloudAllianceBridge.cs` 消费：旧服务端缺字段零变化，新服务端按权威重建 `_sent`，取消在途/邀请在途保护，重启后按钮恢复「取消邀请」并可真正 cancel。**线上双 Player 的端到端邀请→重启→取消流程尚未实跑**（Editor 65/0 + 服务端 80/34 + 线上 schema 已证）。
- 回滚：`cd /opt/wf-playfab && mv social_v2.py social_v2.py.failed_s469 && cp -a social_v2.py.bak_20261229_190839_pre_s469_sentinvites social_v2.py && systemctl restart wf-playfab.service`。

## 四、账号 / 云存档真 Player 实跑（本地隔离回环）

环境：新 Player + `WF_REPLICA_SAVE_ROOT` 隔离根 `_tmp_view/s469_main/iso_acct1` / `iso_smoke1` / `iso_boost1`；回环为隔离副本 `_tmp_view/s469_main/loop_srv`（127.0.0.1:18765，临时账号仅在隔离目录；测后进程已停）。真鼠标键盘经 `wf_click.py`/`s463_ui.py`。

1. **新档启动/起始卡组**（`P_smoke1.log`、`shots/smoke_mainmenu.png`、`smoke_collection.png`）：新 DLL 冷启主菜单正常、agent ping 正常、Exception/NullReference 0；真点收藏→模式选择出现，`[DeckLibrary] 首次无档 ⇒ 按原版离线新玩家模板播种 2 套起始卡组…已落盘`，`PlayerDecks.json` 含 Offline Saim-Hann/ASH1 与马涅乌思·卡尔加/UM46。
2. **游客两态**（`P_acct1_a.log`、`shots/acct_02_account.png`）：账户页红字「未连接服务器」、注册/切换账户、无社交左栏/无聊天圆标。
3. **UI 注册新账号**：键入 `s469acct01`/口令（报告不记录口令）点注册→`account.register active(register-only)` 成功保持游客；`iso_acct1/WarpforgeAccount/identity.json` 随后登录后出现。
4. **UI 登录→受控重启→账号档**：`account.login 成功 outcome=Restarting`、`切账号档已提交；受控重启 ok=True spawned pid=20920`；子进程日志 `[AccountSession] 显示名绑定：本机玩家名 → 账号名（长度 10）`、`restore: persisted -> online_registered`、`DPAPI 快照恢复`、`account.refresh 成功…轮换令牌保存=True`、`UPLOAD first-upload ⇒ rev=1 coreHash=941ff437 wireChars=1928 replays=0`；隔离档 `profiles/acct-OFFLINE3079781820` 与 `profiles/guest` 并存，回环 `saves_d4/OFFLINE3079781820.json` rev1 落盘。截图 `shots/acct_07_child_menu.png` 左上=s469acct01、左栏出现社交、右上聊天圆标；`acct_08_child_account.png` 账户页=s469acct01/掩码/红字「已连接服务器」/重置密码/切换账户，日志 `presence.beat #1..#6 ok`。
5. **DPAPI 密文损坏冷启**（旧构建证据见 `P_acct1_b.log`；重建后 `P_acct1_c.log` + `shots/acct_13_newdll_expired.png` 再验）：翻转 `session.dat` 一字节→启动日志 `[AccountToken] 会话令牌文件已损坏（base64 无效）`、`[AccountSession] boot: 会话令牌不可用（CorruptEncoding）⇒ 已隔离为 session.dat.corrupt-<utc>；保留账号本地档，需重新登录云端`，坏密文改名保留、无新 `session.dat`、无 refresh 网络循环；身份仍 acct、本地档在；截图左上仍 **s469acct01**、账户页红字「登录已过期，请重新登录」。
6. **同号热重登（真机发现真缺陷→已修→复验 PASS）**：在损坏令牌状态点切换账户→同号正确凭据，`account.login 成功 outcome=HotUpdated`、新 `session.dat` 560 B DPAPI 写入、损坏件保留。**旧构建 16f7cdad 上红字 30 s 仍停「登录已过期，请重新登录」**（`shots/acct_12_relogin_later.png`），虽然日志已在线。根因：`AccountSessionController.AcceptLogin` 同 pid HotUpdated 分支只 `SaveVaultFromRuntime/SetCloudOnline/RaiseChanged`，没把 `CloudSessionState` 从 relogin_required 复位 online，`UiConnectionHint` 仍读旧状态。修复后在 **97be9dc7** 复验：日志 `同账号 OFFLINE3079781820 再登录：令牌已轮换保存，不搬档不重启；云会话状态=online（账户页恢复「已连接服务器」）`，截图 `shots/acct_14_newdll_relogin_ok.png` 红字回 **已连接服务器**、左上=s469acct01；Editor I1–I25 覆盖。
7. **云端续传**：热重登后对运行中隔离档 `CosmeticData.json` 追加 1 字节空白（状态层注入，非 UI 操作）→约 4–8 s 内 `[AccountCloudSave] UPLOAD auto ⇒ rev=3 coreHash=1a302e67 wireChars=2620`，回环 `saves_d4/OFFLINE3079781820.json` rev 2→3、hash 更新；`[AccountCloudSave] IDENTITY … marker=rev3`。证明热重登后云同步引擎恢复。
8. **登出回游客 + 受控重启 + 诊断桥交接**（最终 DLL 65d24ed9）：从已连接账号页点切换账户→游客模式；`回游客档已提交；受控重启 ok=True spawned pid=7064`、`账号页退出登录 online_registered -> offline_guest…云端登出前冲刷=已同步/无需上传`；identity generation5 activeKey guest/loggedIn false。**重点**：旧构建 12 s/60 s 重试均失败的诊断桥 8770 问题，最终 DLL 真机复验 —— 重启后 `wf_d4_agent ping` 返回 **pid=7064**（新子 pid），`tasklist` 仅 WarpforgePlayer pid7064，`netstat -ano` 仅 `127.0.0.1:8770 LISTENING 7064`（不再出现已退父 PID 幽灵监听）；`shots/final_guest_after_restart.png` 显示游客主菜单无社交/无聊天圆标。父进程日志因子进程复用同一 `-logFile` 覆盖未保到 `StopForHandoff` 行，但 ping/netstat/截图+Editor 行为断言 E9–E17（同端口重绑成功）已证。
9. **未做真 Player 的新边界**：401(auth_blocked) 运行时令牌过期、503/断网退避恢复、登出脏档超时预算、A→B 直换真机、回放大包真机、删号拦截真机弹窗、线上生产账号新注册/登录（本轮生产仅做 smoke 临时账号+alliance.state schema 实测并清理）。这些目前为 Editor 断言/本地假传输级。

## 五、账号/社收取证新增修复（本轮）

- **AccountSessionController HotUpdated 状态复位**（真机发现，见 §四.6）。
- **TutorialPrefs 分档隔离**（`MenuTutorialFlow.cs`/`WildcardTutorial.cs`）：真实 Player 键 `WfProfile.<activeKey>.*`（guest / acct-<pid>）；账号不读/不继承旧全局键，仅 guest 首次读且缺分档键时一次性迁移旧键并删旧键；完成位 DemoData 随档优先。**D12 实跑暴露真缺陷**：`DemoDataStore.TryGetTutorial(key, out found)` 返回值是 value、out bool 才是 found；旧写法把返回值当 found，显式 false 被当无记录回落旧 Prefs=1。已修为 `bool value=...; if(found) return value;`，只 found=false 才回落分档 Prefs。断言 118/0→handoff 后 131/0。
- **WfD4Agent 受控重启接管**（`WfReplicaAgent.cs` + `AccountRestart.cs` 一处）：Winsock socket 句柄默认可继承；父仍监听时 `Process.Start` 子进程继承监听/已接受连接句柄，父退后内核仍占 8770（netstat LISTENING 归已退父 PID），子自重试永远失败。修复：`TryRelaunch` 在真正 `Process.Start(psi)` 前调用 `WfReplicaAgent.StopForHandoff()`（关监听、停 AcceptLoop 有界 500 ms join、关已接受连接、置关闭标志，幂等），60 s/120 次后台重试保底；`OnApplicationQuit/OnDestroy` 统一 StopListening。只影响诊断桥，不改重启/身份/存档。
- **AccountSettingsStateProbe** 连接提示改读 `AccountSessionController.UiConnectionHint` 并追加 cloudSessionState/Reason/RecoveryAttempts/Successes/ReloginRequired 只读键；UI 本身已读新口径。观察未改：`SettingsWindow.Update` 不订阅 Changed，后台状态变化时已打开账号页不会自动重绘（HotUpdated 登录成功路径会显式 RefreshAccount，不影响本次真机复验）。
- 断言 `B469_AccountSocialPolish_Assert.cs`（131/0）、`B469_AllianceSentInvites_Assert.cs`（65/0）、账号云断言扩 I 组（157/0）已由主对话实跑。

## 六、其他非战斗：SHOP-015 闪烁诊断真机复采（未解决根因，仅新增证据）

- 最终口径同前：新诊断由环境变量 `WF_BOOSTER_FLICKER_PROBE=1` 开启（默认关）。主对话用 16f7cdad 构建（产品渲染代码与最终树同源）在全新隔离根 `iso_boost1` 真 Player：打开商店→点「极限战士」0 价包→五张全部翻开（Champions of Humanity 档2、Scout Sniper×2 档1、Firestrike Servo-Turret 档2、Lieutenant Calsius 档3 Rare）。日志 `_tmp_view/s469_main/logs/P_boost1.log`，事件归档 `_tmp_view/s469_main/boost_flicker_events.txt`；截图 `shots/boost_02_shop.png`、`boost_04_open8s.png`、`boost_06_flip1_7s.png`、`boost_07_allflipped.png`。
- 探针读数：`ARMED` 1（f=1 t=38.325 renderers=175 on=15 cards=5）、`CHANGE` 126、`TIES` 6、**`QUEUE-MISMATCH` 0、`APPEAR` 0、非激活切换类 CHANGE（on 保持不变的 sort/queue/material 变更）0**。126 条 CHANGE 均为翻牌时 Front/Cardback/Text 等节点 `on 0→1` 或卡背退场 `1→0` 的合法激活切换；第一张翻开 f=3589：UI1 Front 各层及 title/keywords 子网格均 queue 3125（含 TMP `<sprite>` 子网格材质实例 queue 3125，与修复目标一致）。五张翻开后稳定窗口未见渲染状态跳变。
- 结论：CPU 侧渲染器/材质/排序状态在可见翻开后无异常；用户所报「数值/图标/底板持续闪烁」仍未在探针/截图中复现，根因未定位。若真实观感仍闪，下一步应转向 GPU 帧级/亚像素/字体图集或外部叠层方向；SHOP-015 保持未解决不核销。独立截图不能证明无闪，仅作为探针证据。

## 七、战斗引擎 B02 波2a（子代理代码层，主对话实跑）

- 累计结构化接管 **38 行 / 38 卡**（波1 21 + 波2a 17；可见 37 + 官方隐藏 1 `6e4f…` Tyrnak and Fenrir）；仍未接管 **273 行 / 223 卡**保持旧路。
- 波2a 17 行：SAU25 Hexmark Destroyer、SAU26 Plasmancer、SAU6 Tesla Immortal、GSC38 Cult Leman Russ、GSC6 Neophyte Initiate、UM55 Sternguard Sergeant、UM56 Intercessor Sergeant、UM59 Stormtalon、DA17 Deathwing Terminator、DA60 Defensive Turrets、7a01882f… Living Lightning、DA54 Unwavering Zeal、AM61 Defence Batteries、SAU42 Relentless Advance、UM1 Scout、UM11 7th Company Bike、UM30 Repulsor Executioner。均固定等值 ca10/ca20；覆盖 Artifice/Uprising/Codex/Teleport/Rally 真实触发入口、战术正文；支持条件筛 `conditionsFilter=220 excludeCondition=1`（排除将死/已死）、`conditionsFilter=40`（已受伤），`maxTargets` 随机取 N（`ctx.GetRandomInt(0,copy.Count)` 取一个即 RemoveAt，与 B115 同算式），ta30 点定不参与额外 criteria，SAU42 对己方已受伤单位(含督军)治疗3封顶，多目标仍逐目标唯一 Hurt/HealUnit。
- 形状闸 live truth 逐字段核对+漂移自动回落+Warning；未证行不接管。更正：早先「B115 督军 SideOf=-1」怀疑已证伪（督军写入 Board[WarlordSlot]，SideOf 可识别），B115 无需因此修；B02 保留自有目标解算是因为普通 CardDef 未挂 criteria 载体及 conditions/maxTargets 扩展需要。
- 主对话实跑 `B469_DamageHeal_Wave2_Assert.Run` 首跑 141/4 全为夹具：SAU42 夹具误以为初始 Health 即 MaxHealth（实测 Health34/Max35，32+3=35 封顶正确）；SAU25/26/6 在读能量前已打 UM32 战术（Refill2），实测 5/5/9=10-cost-1+2 正确。订正为相对真实 MaxHealth/在载体后采样能量，未放宽语义；r2 **145 pass / 0 fail / gap 0**。波1重跑 **173/0/0**。全量 RuleEngineTest **17349/17349**；B466Structured/B462/B463/B466Env 回归在前轮及本轮 B02 改动后均通过（最新全量含波2a）。
- 仍未做：B02 波2b 随机区间/type5/vo90、波3 动态 valueOptions/ca12、波4 护甲/免疫/致残/过量边界原版动态对拍；无真 Player 新卡自然发牌实战、无原版动态对拍、无用户验收；官方整卡通过仍 0。B00 台账运行列未回写本次 38 行。

## 八、剩余清单（如实）

1. 优先线剩余：线上双 Player 联盟邀请持久化 E2E；401 auth_blocked/断网退避/登出脏档预算/A→B 直换/回放大包真 Player；Duel 接受后真开局（未实现，需拍板+服务端房间握手）；翻译 provider；账号页后台状态自动重绘观察项；真跨设备好友完整对局。
2. 其他非战斗：SHOP-015 根因仍未定位；SHOP-014/013/012/007/016 仍未通过/未完成；COLL-002 A-01 待新 Player 整块复拍、A-02～A-06 未开始；主菜单 f5 golden 卡底部日期行排版唯一红待原版实拍定性；TOOL-001 interaction/battle/audio/perf 消费适配器未做；TEST-006 真双端未实跑；其余沿用报告469。
3. 战斗：B02 剩余 273 行、B01、B03–B16 未开工；B00 台账待回写 B02 波1/2a；🔶 Ach_16 本地战役点经济待拍板。
4. 奖励冻结口径不变；所有条目未核销，用户验收待做。

## 九、证据索引

- 主对话日志/截图：`_tmp_view/s469_main/logs/`（`P_smoke1.log`、`P_acct1_a/b/c.log`、`P_acct2_a.log`、`P_acct3_a.log`、`P_boost1.log`、各 `B469_*`、`RuleEngineTest_s469_r3.log`、`PlayerBuild_s469b/c/d.log`）、`shots/`、`boost_flicker_events.txt`、`prod_smoke_after_deploy_s469.out`、`prod_sentinvites_schema_smoke.out`、`tc_final_r5.log`。
- 本地隔离根：`_tmp_view/s469_main/{iso_smoke1,iso_acct1,iso_boost1,loop_srv}`；回环服务/Player 进程测后已停。真实 `C:\warpforgesave` 未触碰；生产临时 smoke 账号已 admin 删除。
- 子代理笔记：`_tmp_view/s469_agents/{acct,social,polish,invites,booster,shop,coll,debt}/notes.md`；`_tmp_view/s469_b02/{shape.md,notes.md,tc/}`；部署草案 `_tmp_view/s469_deploy/DEPLOY_sentInvites_s469.md`。
