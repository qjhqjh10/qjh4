# 战斗引擎分批台账 · 进度摘要

> 本文件由 `tools/check_ledger.py` 从同目录台账生成，**请勿手工修改**。内容只依赖台账当前内容，无运行时间戳，重复运行输出一致。
> 台账初始化：2026-12-29（会话469 B00，静态盘点映射）。这是**运行台账的现状读数**，不是新验收；任何“已实现”均只到实现级，不等于原版动态一致或批验收通过。

## 一、行级总览（主分母：官方 truth 行 1814）

| row_status（行级现状） | 行数 | 占1814 | 口径 |
|---|---|---|---|
| 已实现(Editor绿) | 701 | 38.64% | 当前有确认非正文owner且Editor断言绿的基线行（白名单+主动直派）；仅实现级 |
| 未开工(待批) | 1103 | 60.80% | 尚无确认的结构化/直派owner，待所属批实现；不等于已确认bug |
| 免测（证据） | 10 | 0.55% | 有证据归档为免测；须带evidence_id |
| 合计 | 1814 | 100.00% | 官方1129张的normal/active/alt truth行；不含13张自设计、不含39环境卡 |

- **已实现(Editor绿) = 701 / 1814（38.64%）**，全部为官方行，按上下文：active=40、normal=661。
  - 来源落点：confirmed_gap=1、dedicated_direct_active_ca320=1、dedicated_direct_active_ca462=31、fallback_dedicated_ca50_text_empty=1、structured_data_driven_whitelist=15、unknown_generic_text_main=644、unknown_legacy_active_ops=8。
- 其中白名单结构化15行分布在 B06 2 / B08 8 / B09 5；主动直派32行全在 B11（ca462 31 + ca320 1）。**47行是“已确认非正文owner”的窄口径**：条件性ca50兜底1行（B07，GSC45 ab0/lg1，Editor B123_E1 35/0只证该路）初始仍记`未开工(待批)`、计入下方1766，不计入47；“ca3仅表现待核”10行同样仍记`未开工(待批)`，未先当免测。
- GAP登记 = 0 行（无）；对应issue：无。
- **批验收通过（代理验收） = 0 行；当前没有任何批/行被台账记为批验收通过。** Editor 全量宿主回归最新已复跑 **17368/17368**（会话494最终树，含原子引擎v1–v3 与 GOF79/Unstable81/Pray655，见 EV-494-RULEENGINE-FULL；B00初始基线为17349/17349）——它是宿主回归基线，不是原版动态对拍，也不是全卡正确率。
- 未开工行占比 60.80% 只描述“尚无确认结构化owner”，不表示这些行今天在游戏里全部失效；旧正文路可能部分能跑，但未以原版truth为唯一owner，未计入实现/验收分子。

## 二、卡级派生状态（由逐行现状聚合，不另存、不手工改）

| 卡级派生状态 | 卡数 | 占1142 | 口径 |
|---|---|---|---|
| 已实现(Editor绿) | 420 | 36.78% | 官方卡且其全部truth行均`已实现(Editor绿)`（仅实现级；未批验收，仍需过B15静态层/批验收） |
| 部分已实现 | 123 | 10.77% | 官方卡既有已实现(Editor绿)行又有未开工行；任何一行未闭环，整卡不得为完成 |
| 未开工(待批) | 494 | 43.26% | 官方legacy_generic_fallback卡，全部行未开工（路由级主路判定，不表示卡内没有已实现行以外的贴片） |
| 免测 | 85 | 7.44% | 官方85张无任何效果树的白板/关键词单位：免的是truth效果行实现；不等于整卡免验，仍待B15静态层与自然局回归 |
| 自设计扩展(单列) | 13 | 1.14% | 🔶TRANSFORM_* 13张自设计，不进官方分子分母、不计原版完成度 |
| 其他（见行台账） | 7 | 0.61% | 见行台账 |
| 合计 | 1142 | 100.00% | 1142 = 官方1129（可见1005+隐藏124）+ 自设计13 |

- 官方1129卡口径（可见1005与隐藏124分开、同权重；对外两套都报）：全行`已实现(Editor绿)` **420** 张、部分已实现 **123** 张、全未开工 **494** 张、GAP登记 **0** 张、免测 **85** 张。官方卡的批验收通过/整卡验收通过均为 **0** 张（B15静态层未建、无批验收证据）。
- 全行Editor绿420张：1bfe0893592c9dd40bed8d68d5d2b516、24fcaf45556573549b922c06cad3aa2c、27a4b748a7bf358499f038aa09895ead、3e99603a7b7b2c54c8f1ad40250ee2ae、453b0e8f88e094a17866a6979f389ef5、461354d98aa5e3142afa4eb4922e5456、4d4b9170663891f488c0e96ee8e55ba1、4eec3b13d157dae48b14ed412169e692、507f79fa60945d04e93fe806aca912b7、508002f5d7ee54f4686aefa2e6adce41、55b8e3d2040f86d4190ffb1a91abb5ed、5b5425f6e2848b449807bd1643d0d936、67adbc7f7bce2bd4c8f6937fab3134e5、684196db974ab254090f39ef6e89868c、6ba4b132d24528844a86304f8ce67833、6e4f9040e8cc59641a32f29e33ea4cbc、6e6d14006d8e9514b83a6c99e572081c、70199b6f183ec364082ca16e62f3d0cb、760bd3afde513774d96d6492f995fd37、7693f2b21b2f85644b739da990bc2216、7831725387c8a774dbdf5b6492d928e0、7a01882fe4610244292d16b15f4b873e、7c45a641ec845994097d185af58715f6、8425b809e9e64e24f9035f709f5aaee4、9215799995ff7a941b14737e27021032、9238c27730a0c424288d46ed0f4a742c、98cd4c021d615174aba88df6012219c4、98d3c65702746b04baf7f5ead1a9e507、9c3562ffa183ede41b1626d9c9dc1e2f、9e0eecf8cb9a8df49bf18cc5d9051109、9f4e1b7ea9f00da458c6a859a4e958c8、9f75a6fe11922eb409ffbad4ecdeb405、AM1、AM14、AM19、AM25、AM26、AM27、AM29、AM32、AM37、AM40、AM41、AM42、AM45、AM46、AM47、AM5、AM50、AM51、AM53、AM57、AM6、AM61、AM66、AM67、AM68、AM7、AM71、AM74、ASH12、ASH13、ASH14、ASH15、ASH16、ASH19、ASH20、ASH24、ASH29、ASH32、ASH33、ASH34、ASH35、ASH36、ASH37、ASH39、ASH40、ASH42、ASH43、ASH45、ASH47、ASH50、ASH51、ASH55、ASH65、ASH66、ASH67、ASH69、ASH70、ASH73、ASH77、ASH8、ASH83、BL14、BL15、BL18、BL20、BL22、BL23、BL31、BL42、BL44、BL50、BL53、BL54、BL62、BL66、BL68、BL70、BL71、BL73、BL75、DA10、DA17、DA21、DA24、DA26、DA30、DA31、DA35、DA37、DA4、DA41、DA47、DA50、DA53、DA54、DA55、DA58、DA59、DA6、DA60、DA61、DA67、DA69、DA8、DA9、EC11、EC13、EC14、EC16、EC18、EC19、EC2、EC21、EC24、EC25、EC32、EC34、EC35、EC37、EC38、EC40、EC43、EC5、EC51、EC52、EC53、EC6、EC7、EC8、GOF10、GOF101、GOF14、GOF18、GOF23、GOF25、GOF30、GOF31、GOF32、GOF33、GOF35、GOF36、GOF37、GOF40、GOF42、GOF44、GOF45、GOF47、GOF53、GOF58、GOF60、GOF61、GOF62、GOF63、GOF64、GOF65、GOF66、GOF67、GOF7、GOF70、GOF71、GOF72、GOF78、GOF79、GOF81、GOF83、GOF89、GOF9、GOF92、GOF97、GOF98、GOF99、GSC11、GSC15、GSC18、GSC20、GSC21、GSC23、GSC24、GSC25、GSC27、GSC28、GSC31、GSC32、GSC38、GSC42、GSC43、GSC45、GSC54、GSC57、GSC58、GSC59、GSC6、GSC63、GSC67、GSC69、GSC7、GSC70、GSC9、SAU1、SAU13、SAU15、SAU17、SAU2、SAU24、SAU25、SAU26、SAU28、SAU29、SAU3、SAU34、SAU38、SAU41、SAU42、SAU43、SAU44、SAU49、SAU51、SAU52、SAU54、SAU56、SAU58、SAU6、SAU60、SAU65、SAU67、SAU69、SAU72、SAU73、SAU9、SOR12、SOR14、SOR19、SOR21、SOR27、SOR32、SOR33、SOR36、SOR40、SOR41、SOR43、SOR46、SOR57、SOR60、SOR61、SOR7、SOR75、SOR9、SW10、SW12、SW13、SW22、SW25、SW27、SW28、SW30、SW37、SW39、SW4、SW45、SW50、SW52、SW54、SW55、SW6、TAU10、TAU12、TAU15、TAU18、TAU20、TAU21、TAU33、TAU35、TAU36、TAU37、TAU38、TAU39、TAU41、TAU42、TAU43、TAU44、TAU45、TAU46、TAU49、TAU50、TAU52、TAU53、TAU54、TAU55、TAU67、TAU69、TAU7、TAU71、TAU72、TAU73、TAU74、TAU9、TL11、TL14、TL17、TL22、TL23、TL25、TL26、TL27、TL28、TL31、TL32、TL33、TL39、TL41、TL42、TL43、TL44、TL45、TL48、TL51、TL54、TL63、TL64、TL73、UM1、UM100、UM107、UM11、UM113、UM13、UM16、UM17、UM2、UM21、UM22、UM23、UM24、UM25、UM26、UM28、UM29、UM3、UM30、UM31、UM32、UM33、UM36、UM38、UM39、UM41、UM42、UM43、UM44、UM53、UM54、UM55、UM56、UM57、UM59、UM60、UM62、UM67、UM68、UM69、UM71、UM72、UM74、UM78、UM79、UM81、UM82、UM9、a58e05916eb5e994daa0349cbe237001、aa45079b714e3ff498549e533c5954a1、b14d1db2b0730d649b3bec35af100363、b3735ef3d1408d544b0947e31f898e20、b3dce3f10cc118541910156ec8da1d9b、b551c8351ebe5784faf9912b573eaf93、c06453b330af61745beb5fa567ba863e、c4ff279078605aa42942c8dd16b77147、cbc9d98e39cc7fb4fa6f94c7e69bda18、cc11838649ff68a40b7d5d2b9fccd2bc、d19e8b68aaa9a884781d06697ad237a6、e01e8e933ad574b44bce5473ae486667、e3b5735d801fcbd49aa8d3975a5b0c31、e3d67d86f73f7564eb0bf886ec848af6、e59ac9e46f4ea804784e954c3b820e77、e874c2bd84895e64694daa44bd5fd5c2、eb17cd22c6a5d7941a7456838d927ab1、ef596edae1828bd46bfc4348535a3acc、f279c5cf1c3e16e4db6b9df4d941ad11、f8260229254a09746af6d9ff7a9b0b54（均为可见官方卡；仅实现级）。
- 部分已实现123张：32张`mixed_direct_active`（31张修女会/基因盗贼主动ca462直派卡 + SW9 ca320；其普通/其余主动行仍旧正文）+ AM10（白名单结构化行Editor绿，但同卡另有主动ca30旧路行未开工）。整卡不得因部分行绿而报完成。

## 三、逐批进度（13个互斥行批；B02–B14，合计1814）

| 批ID | 机制 | 波次 | 行数 | 卡数 | 可见卡数 | 已实现(Editor绿)行 | 未开工(待批)行 | GAP登记行 | 批验收通过（代理验收）行 | 其他状态行 | Editor绿口径行占比 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| B02_damage_heal | 伤害与治疗族 | 第1波 | 311 | 261 | 227 | 131 | 180 | 0 | 0 | 0 | 42.12% |
| B03_stat_cost_buff | 属性/费用数值增益族 | 第2波 | 355 | 307 | 246 | 142 | 213 | 0 | 0 | 0 | 40.00% |
| B04_trait_special_buff | 特性/关键词/特殊附魔式增益族 | 第2波 | 328 | 283 | 252 | 169 | 159 | 0 | 0 | 0 | 51.52% |
| B05_control_leave | 控制/离场/移动族 | 第2波 | 67 | 62 | 57 | 34 | 33 | 0 | 0 | 0 | 50.75% |
| B06_draw_deck | 抽牌/牌库流转族 | 第2波 | 100 | 81 | 71 | 17 | 83 | 0 | 0 | 0 | 17.00% |
| B07_hand_mana | 手牌增益/资源族 | 第2波 | 71 | 63 | 57 | 27 | 44 | 0 | 0 | 0 | 38.03% |
| B08_summon_reanimate | 战场召唤/复活族 | 第3波 | 108 | 77 | 68 | 20 | 88 | 0 | 0 | 0 | 18.52% |
| B09_create_autoplay | 造牌入手/自动打出族 | 第3波 | 91 | 75 | 58 | 15 | 76 | 0 | 0 | 0 | 16.48% |
| B10_talent_grant | 天赋牌发放族 | 第3波 | 96 | 96 | 96 | 96 | 0 | 0 | 0 | 0 | 100.00% |
| B11_active_alt | 主动能力与替代行动族 | 第4波 | 193 | 132 | 132 | 40 | 153 | 0 | 0 | 0 | 20.73% |
| B12_dispatch_script | 后续结算/脚本化攻击/选择玩牌族 | 第4波 | 63 | 57 | 47 | 4 | 59 | 0 | 0 | 0 | 6.35% |
| B13_trigger_effects | 触发衍生/特殊效果族 | 第4波 | 21 | 21 | 21 | 6 | 15 | 0 | 0 | 0 | 28.57% |
| B14_vfx_only | 仅表现/空效果核销 | 第4波尾 | 10 | 10 | 5 | 0 | 0 | 0 | 0 | 10 | 0.00% |
| 成员合计（可重复） | 13个互斥行批 | — | 1814 | 1525 | 1337 | 701 | 1103 | 0 | 0 | 10 | 38.64% |

注：批内“卡数/可见卡数”是该批行涉及的去重卡数，可跨批重复计（1044张有行卡合计出现1468次卡-批成员：671张属1批、323张属2批、49张属3批、1张属4批，方案§3.3）。表内占比只是实现级口径（已实现(Editor绿)行/该批行），**不是验收率**；B03/B04/B07等当前全为未开工。

### 3.1 批内卡落点（只看该批自己的行；按批内最完整状态归类）

| 批ID | 批内卡数 | 批内全行已实现(Editor绿)卡 | 批内部分已实现卡 | 批内含GAP登记卡 | 批内全未开工卡 |
|---|---|---|---|---|---|
| B02_damage_heal | 261 | 120 | 3 | 0 | 138 |
| B03_stat_cost_buff | 307 | 130 | 0 | 0 | 177 |
| B04_trait_special_buff | 283 | 155 | 1 | 0 | 127 |
| B05_control_leave | 62 | 32 | 0 | 0 | 30 |
| B06_draw_deck | 81 | 15 | 2 | 0 | 64 |
| B07_hand_mana | 63 | 25 | 0 | 0 | 38 |
| B08_summon_reanimate | 77 | 18 | 0 | 0 | 59 |
| B09_create_autoplay | 75 | 13 | 0 | 0 | 62 |
| B10_talent_grant | 96 | 96 | 0 | 0 | 0 |
| B11_active_alt | 132 | 7 | 31 | 0 | 94 |
| B12_dispatch_script | 57 | 4 | 0 | 0 | 53 |
| B13_trigger_effects | 21 | 6 | 0 | 0 | 15 |
| B14_vfx_only | 10 | 0 | 0 | 0 | 0 |
| 卡-批成员合计（可重复） | 1525 | 621 | 37 | 0 | 857 |

- B11的32行直派已实现分散在38张卡：仅SW9一张在B11内全部行已实现（ca320直派1行）；其余31张修女会/基因盗贼卡各有1行ca462直派已实现，但同卡在本批仍有其它主动旧路行未开工，故只算“批内部分已实现卡”。
- B06两张（DA8、UM69 ca0抽牌）、B08八张（AM10/TAU67/SAU1/SAU13/SAU69/TL14/GSC31/GOF83 ca70召唤）、B09五张（SW13/BL62/SAU72/EC34/AM26 ca100造牌）在各自批内全行Editor绿；它们仍不是批验收通过。

## 四、B01 环境卡39张（独立表，不计入1814/1142）

| env row_status（实现/动态现状） | 张数 | env_id |
|---|---|---|
| 已实现(Editor绿)·动态结论明确 | 18 | UM51、UM49、ASH59、SAU62、BL59、BL60、TL57、TAU59、TAU61、SOR62、SOR63、GSC60、GSC62、AM63、DA64、EC63、SW62、SW63 |
| 已实现(Editor绿)·动态部分结论 | 1 | AM65 |
| 已实现(Editor绿)·动态读数未定 | 1 | SW64 |
| 已实现(Editor绿)·动态未采 | 19 | UM50、GOF50、GOF51、GOF54、ASH58、ASH60、SAU64、SAU63、BL61、TL58、TL59、TAU60、SOR64、GSC61、AM64、DA62、DA63、EC62、EC64 |
| 合计 | 39 | 实现落点39/39（Editor B466 r5 81/0/0，实现级）；批验收通过0张 |

- 原版动态盘点列（冻结盘点值）：结论明确 **18** + 部分结论 **1**（AM65：开局ca60有Trial C结论，641反噬未取得结论性读数）+ 读数未定 **1**（SW64 Everstorm：原版atk_ranged读回基础值）+ 未采 **19** = 39。
- 真Player证据记录（盘点列原文，多为中间DLL）：自然局记录6张（UM51、ASH59、BL60、AM65、DA64、SW63）；注入记录14张；两者都有1张（AM65）；并集19张；无记录20张。**最终DLL c5709d84仅复跑默认自然局R468e_DEFAULT，未逐张复跑39张；这些记录是中间构建/实现级证据，不算最终验收。**
- 39张全有实现落点不等于动态通过：18张结论明确只代表各自已采场景，AM65/SW64/19张未采均在issues留有未决项。

## 五、问题台账 issues.tsv（已知项登记，不是新发现）

- 共 **11** 条：未关闭/未归档 **11** 条；其中已确认复刻缺陷（classification=replica_bug）**1** 条：B09-I001。其余为证据缺口/读数未定（insufficient_evidence），登记后由对应批补证/对拍，不先定性成功能bug。
- 按状态：fixed_pending_reverify=1、open=10；按级别：P0=1、P1=7、P2=3；按分类：insufficient_evidence=10、replica_bug=1。

| issue_id | batch_id | 卡 | 级别 | 状态 | 分类 | owner | 现象（详见issues.tsv） |
|---|---|---|---|---|---|---|---|
| B09-I001 | B09_create_autoplay | GSC45 | P0 | fixed_pending_reverify | replica_bug | structured_gsc45 (B482-A) | GSC45 Underground Network 的 trigger0 ab0/lg0 ca100 行：生成1张随机 Sabotage token 给敌方手牌的效果缺失；该行在 EffectResolver 落入 NoteTriggerRowKindGap「本行不结算」，整卡未闭环 |
| B01-I001 | B01_env39 | SW64 | P1 | open | insufficient_evidence | unassigned | SW64 Everstorm 原版动态读数未定：原版成功挂附魔但 battle.state.atk_ranged 始终读回基础值；floor1与模板直读可能差一格，不记通过也不记证伪 |
| B01-I002 | B01_env39 | AM65 | P1 | open | insufficient_evidence | unassigned | AM65 Manufactorum Overdrive 的641 SpentAllMana反噬ca10未取得结论性原版动态读数：原版Trial C中641未触发，目前仅静态+Editor+真Player（中间构建）证据 |
| B01-I003 | B01_env39 | EC64 | P1 | open | insufficient_evidence | unassigned | EC64 Empyric Rift（trigger15）真Player注入局挂附魔成功但整局未见第三张牌事件：B466事件0条；Round4重试仍未遇到；效果目前仅Editor证据，原版动态未采 |
| B01-I004 | B01_env39 | GOF54 | P1 | open | insufficient_evidence | unassigned | GOF54 Spore Cloud 的R466注入局（中间DLL 2e426434）在 settled=true 后退出码3221225477（0xC0000005，结算后退出阶段）；待定位属产品崩溃还是夹具退出阶段 |
| B01-I005 | B01_env39 | TL57 | P1 | open | insufficient_evidence | unassigned | TL57 Acid Rain 的R466注入局（中间DLL 2e426434）在 settled=true 后退出码3221225477（0xC0000005，结算后退出阶段）；待定位属产品崩溃还是夹具退出阶段 |
| B01-I006 | B01_env39 | SW62 | P1 | open | insufficient_evidence | unassigned | SW62 First Light 的R466注入局（中间DLL 2e426434）在 settled=true 后退出码3221225477（0xC0000005，结算后退出阶段）；待定位属产品崩溃还是夹具退出阶段 |
| B01-I007 | B01_env39 | GOF50 | P2 | open | insufficient_evidence | unassigned | GOF50 Dust Storm 的25%随机取消/重定向原版动态证据仅统计+日志代表，非逐拍对账；随机分支/forced边界覆盖不足 |
| B01-I008 | B01_env39 | （批次级） | P2 | open | insufficient_evidence | unassigned | B01环境卡原版动态证据缺口：19张未采（BL61、AM64、ASH58、GSC61、UM50、GOF54、ASH60、SAU63、SAU64、SOR64、TL58、GOF51、EC62、TAU60、DA63、TL59、DA62、EC64、GOF50）；另最终DLL c5709d84仅复跑默认自然局R468e_DEFAULT，未逐张复跑39张 |
| B16-I001 | B16_full_reconcile | （批次级） | P2 | open | insufficient_evidence | unassigned | 整块同剧本逐拍对账（原版↔复刻最终Player）尚未开展；旧全卡审计（2026-11-02，1128张）已过期仅作历史参考，B16需产出新全卡逐行审计替代 |
| B00-I001 | B00_baseline_ledger | （批次级） | P1 | open | insufficient_evidence | unassigned | 重建后最终DLL 04d24ce7 真Player自然局 S481_NAT_GOF31_01/09：对局 settled=true、trace_end 已写、日志已到「收工，退出 player」且SaveCenter已写后在引擎shutdown阶段进程返回 3221225477(0xC0000005)；同DLL另9局自然局 rc=0 |

## 六、基线证据 evidence_index.tsv

| kind | 条数 |
|---|---|
| editor | 246 |
| build | 22 |
| player_natural | 13 |
| player_injected | 129 |
| oracle | 6 |
| static | 249 |
| inventory | 8 |
| 合计 | 673 |

- 每条登记相对 `d:/4` 路径、定位行/字段、关键读数、实际 sha256+md5+文件大小、来源运行、采集人、文件mtime日期与备注；哈希为B00初始化时现算，不是猜值。
- 基线：RuleEngineTest_s467_r3 17349/17349（Editor宿主回归）；最终Player DLL md5 `c5709d84dadd58ed54a759fe256caa25`（8,651,264 B）；R468e_DEFAULT默认无注入自然局 turn=10 Winner=1 settled=true settle_count=1 capped=false，仅默认回归代表。
- 证据层级与不越界口径见README；使用 `--verify-hashes` 可复算全部登记哈希。

## 七、本摘要不宣称什么

- 不宣称任何批/卡/行“已验收通过”：当前批验收通过0批、0行；卡验收通过0张。
- 不把旧全卡审计（2026-11-02，1128张，716对/327未验到/85免测）当现行进度；GSC45旧判“对”是假阳。旧表只留历史。
- 不把中间DLL/注入局/Editor固定种子/单局自然局代表写成最终验收；原版动态读数仅为已有记录（B00未重跑原版或游戏）。
- 不把环境39实现、结构化白名单15行、旧正文“可能多半能跑”写成完成；未开工行的实际现状是未以原版truth为唯一owner。

