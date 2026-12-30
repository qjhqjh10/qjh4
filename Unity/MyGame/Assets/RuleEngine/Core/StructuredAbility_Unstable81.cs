// StructuredAbility_Unstable81.cs — 会话485 · B485UNSTABLE81「兽人 Goff · Unstable(81) 关键词 18 行」表驱动家族 owner（首版只收编：与旧 UnstableBlast 逐字等价）
//
// ── 范围（一个执行器 × 18 张真卡 × 每卡恰 1 条认领行；⛔ 无前缀/名字通配）──────────────────────────────
//   row_uid 见下表（GOF95|0|0 · GOF90|0|0 · GOF96|0|0 · GOF92|0|0 · GOF3|1|0 · GOF66|0|0 · GOF24|0|0 · GOF58|0|0 ·
//   GOF22|0|0 · GOF56|0|0 · GOF25|0|0 · GOF10|0|0 · GOF63|0|0 · GOF17|0|0 · GOF70|1|0 · GOF61|1|0 · GOF26|0|0 · GOF69|0|0）
//   全部 Goff(truth army20) · unit(cardType0) · 原生 cardTraits 含 unstable=1010；GOF3/GOF70/GOF61 的 Unstable 在 abilities[1]，其余 15 张在 abilities[0]。
//   GOF69 truth name「Mega Blasta Deffkopta」无连字符 / 运行期 cards_engine name「Mega-Blasta Deffkopta」有连字符 ⇒ 表分列 TruthName/RuntimeName。
//   18 张的 trigger81 ability 原始 JSON 逐字同一对象（only 396 chars）：
//     {"trigger":81,"abilityContext":40,"logic":[{"chosenAbility":10,"targetCriteria":{"targetsAffected":10,"friendlyUnits":1,"enemyUnits":1,
//      "includeHero":1,"includeMinions":1,"includeRemnants":1,"conditionsFilter":220,"excludeCondition":1,"maxTargets":1},
//      "damage":{"minDamage":1,"maxDamage":3,"damageType":5,"valueOptions":90},"buff":{"buffType":3,"trait":40}}]}
//   卡面统一语义：不稳定——死亡时对随机单位（双方督军/部队/残骸）造成 1-3 点伤害；⛔ 不是「只打敌人」。
//
// ── 原版第一权威（G=d:/2/tools/decomp_full Ghidra 伪 C；本次逐段实读，复核 485 分诊 A121–A126）─────────────
//   · G RawCardScript__OnMinionDeath.c:17-24：thisCard(param_3)==deadCard(param_5)（死者自己）时 :22 OnTrigger(0x50 ThisUnitDeath), :23 OnTrigger(0x51 Unstable)
//     同参 this=acting=死者、target=deadCard；观察者只走 :19 0x5a(90)。:25-37 死因 10→175 / 20→180 / 40→170 在其后。
//   · G CardScript__TriggerOnMinionDeath.c:96-100：raw!=null 转发 RawCardScript.OnMinionDeath(raw, bm, this, actingCard, deadCard, deathType, skipBacklash)。
//     G BattleManager._ResolveBacklash_d__451__MoveNext.c:88 ResolveDeadCard(dead,…) → :94 TriggerUnitDeathActions → :96 AddReassembleMinionsOrder → :144 BroadcastDeadUnit
//     → :146 alreadyTriggeredBacklash=1 ⇒ 80(Backlash) → 81(Unstable) → 观察者 90。
//   · G CardScript__IsInPlayOrDying.c:8-13：state∈{2,15,3,17,5 waitingToDie} 为真；G CardAbility__IsRightContext.c:52-55 ctx40 调它 ⇒ 死者 state5 仍过 abilityContext=40。
//     G RawCardScript__TriggerAbility.c:29-32：(ability+0x18) priority 经 AbilityData.SetNewData (G AbilityData__SetNewData.c:16) 存 AbilityData+0x44 → PlayAbility:1505 作 DealMultiDamage 第4参。
//     G RawCardScript__TriggerAbility.c:82-105：randomAbilityChoice==0 或 logic 只有1条 ⇒ 不抽签，按原序 PlayAbility(logic[i],…,trigger,0)；本行 rac=0、logic 恰1条。
//   · ⚠️ priority 订正（分诊 §2.2/A125「省略=0=Player」有误）：cards_truth.json defaults.exceptions 明写「priority：默认 1（不是 0），只有 !=1 才落」；
//     全 truth 仅 12 条显式落 priority（0×2 / 2×6 / 3×4），本族 18 行均未落键 = 原版默认 **1 = ActionPriority.Instant**。DTO AbilityDto.priority 读到 0 只是「缺席」的
//     导出哨兵（与旧 owner 口径同：StructuredPilot / Gof79 都比 DTO==0）。原版 G CardAbility__.ctor.c:1 `*(int*)(this+0x18)=1`。⇒ 旧路 `EnqueueAbility(ActionPriority.Instant)` 与原版一致，不是偏差。
//     （残余表示限制：DTO 无法区分「缺席=1」与「显式落 0=Player」；live truth 现只落 !=1，形状闸按快照整串比对。）
//   · G AbilityLogic__PlayAbility.c:131-134 仅 0<chance<100 掷；:257-265 `possibleTargets=GetTargets(bm, logic.targetCriteria(+0x28), abilityData, checkMaxTargets=1,0)`，选靶在同步阶段。
//     G AbilityLogic__GetTargets.c:972-989 ta10：按 thisCard.isPlayer 定友/敌；本行 friendly=enemy=1 两方都开；includeHero/Minions/Remnants=1，includeHeroParts/Weapons=0。
//     G BattleManager__GetUnitsInPlayList.c → GetUnitsInPlayPooledList.c:30-87：遍历 unitsInPlay(+0x470)，英雄/随从白名单、排 cardType20/40；includeRemnants=1 收残骸；
//     ta10 末参=0 ⇒ 只收 IsInPlay（不含 state5 waitingToDie）。GetTargets.c:1084-1097 池成后从尾向前逐候选 FilterMethods.CheckIfMeetsCriteria(thisCard=死者,candidate,targetCard,…) 滤不合。
//     G FilterMethods__MeetsConditionCriteria.c:253-257 cond220 → CardScript.EnoughPendingDamageToDie；:384-388 exclude=1 取反一次 ⇒ 排除将死/致命待结/state5者。
//     G CardScript__EnoughPendingDamageToDie.c:31-57：state5 直接真；否则 血>0 或 当前 Survivor!=0 才继续看待结伤害（本引擎等价判据只有 Core 的 EnoughPendingDamageToDie）。
//     G AbilityLogic__GetTargets.c:1164-1170 + :1250-1267：仅 maxTargets≥1 且 池.Count>maxTargets 才按 targetSelectMethod（本行0随机）逐次 GetRandomInt(bm,0,当前表.Count) 取下标、加入新表并 RemoveAt；
//     maxTargets=1 ⇒ N>1 恰掷1次，N==1 不掷，N==0 无目标。本行条件过滤后池 ≤1。
//   · G AbilityLogic__PlayAbility.c:1461-1508（ca10/13）：只读 logic.damageCriteria(+0x40) 的 valueOptions(+0x10)/min(+0x14)/max(+0x18)/type(+0x1c)；
//     G AbilityLogic__GetValueFromCriteria.c:25,130-131：opt90(RandomizedOnResolution) 算值阶段直接返 min=1、不掷。:1488 DamageInfo(actingCard=abilityData+0x10=死者, value=1, type=5, secondary=max=3)；
//     :1493-1501 仅 opt!=90 且 type==5 时才把 DamageInfo+0x1c 纠成 0 —— 本行 opt=90 跳过（DamageInfo 仍 type5）；:1504-1507 DealMultiDamage(bm,dmg,possibleTargets,priority=abilityData+0x44,
//     checkIfCasterInPlay=logic+0x74=0,casterCard=abilityData+0x10=死者,block=abilityData+0x48,fast=(ca==13)。**全程不引用 logic.buffEffect ⇒ 休眠残值不施放**。
//     G BattleManager__DealMultiDamage.c:40-107：一条 BattleAction(type9) 入队 AddAutoActionToQueue 后立即逐目标 RecordPendingDamage；G _ResolveMultiDamage…:124-168 出队后逐目标 GetAdjustedDamage→BroadcastUnitDamaged→ReceiveDamage。
//     G CardScript__GetAdjustedDamage.c:22-38：type<13 且 (0x1420>>type)&1（位5/10/12）⇒ GetRandomInt(bm, value(+0x18)=1, secondary(+0x20)+1=4) 得 1..3；type5 仅用于死因映射成0。
//     G BattleManager__GetDeathType.c:258-372：来源卡为 GOF unit（非 Spell/Whispers）不返 30；type5 不在 0x1088（位3/7/12）不返 20；末尾 :414/:455 默认返回 0 Unknown。
//   ⇒ 单次自爆 RNG：先选靶（仅 N>1 一次 GetRandomInt(0,N)）后伤害（N>0 一次 GetRandomInt(1,4)）。N>1 共2次、N=1共1次、N=0共0次。
//
// ── ⚠️ 休眠 buff 残值（只入形状闸，⛔ 不执行）────────────────────────────────────────────────────────────
//   truth logic.buff={buffType:3 addTrait, trait:40}，其余全 0。DefinedTrait.cs:9 `fast = 40`、:101 `unstable = 1010` ⇒ 这是「加 Fast」载荷，不是 Unstable 标记、不是模板附魔；
//   同一枚残值还出现在 GOF95/GOF90/GOF22/GOF69 的非 Unstable 兄弟行。原版 ca10 不读它；本 owner 绝不 ApplyTrait/AddTrait/写 StatMod/TempBuff，只把它当整行 canon 快照的一部分用于漂移核对。
//   真正的 Unstable 在卡级 cardTraits.unstable=1010 + ability trigger81；truth 全表没有任何 buff/active/alt 授予 trait1010。
//
// ── 旧路（RuleCore.cs，只读实读；本 owner 只在 UnstableBlastDeferred 里让位，未命中/漂移原样回落）──────────────
//   · RuleCore.cs:10246-10266 CleanupDeaths：deathTriggersAllowed && u.Has("unstable") && ctx.EffectChain < MaxEffectChain(8) 时
//     EnqueueAbility(ctx, ActionPriority.Instant, "Unstable:"+u.Name, () => { EmitUnstableDeathTrigger(ctx,_bu,p,slot); UnstableBlastDeferred(ctx,_bu); }, actor:_bu, requireActorInPlay:…, abilityContext:AbilityContextOfAbilityV14(...))。
//     ⇒ 唯一入队点；优先级 Instant=1 与原版默认 priority1 一致；EvtKind.Trigger(Unstable) 表现信号由闭包先发，本 owner 内不再发。
//   · RuleCore.cs:13756-13765 UnstableBlastDeferred：EffectChain>=8 时打旧日志「效果链已达 8 层，…不再连锁」return；随后热挂接一行
//     `if (TryExecuteStructuredUnstable81(ctx, u)) return;`（本批唯一产品热改）→ 命中让位；false 顺落旧 UnstableBlast(ctx)。
//   · RuleCore.cs:13767-13802 UnstableBlast：候选 q=0..1 / s=0..BoardSpec.Size-1 `Board[s]!=null && !EnoughPendingDamageToDie`；空即 return；
//     pick=cands[ctx.GetRandomInt(0,cands.Count)]；dmg=ctx.GetRandomInt(1,4)；EffectChain++；dealt=Hurt(ctx,target,dmg,"Unstable")；EffectChain--；Log「不稳定：{name} 挨了 {dealt} 点（随机自爆）」。
//   本 owner 认领后旧 UnstableBlast 同次不跑（不双发、不二次选靶）。EnqueueAbility 不改 EffectChain；队列化后自然连锁深度通常为0出队，真实结构闸是 MaxPumpedActionsPerDrain(4096)；
//   本 owner ⛔ 不引入任何「8连上限」或额外排序，保持旧路 `ctx.EffectChain++ try Hurt finally--`。
//
// ── 形状闸（TryGetStructuredUnstable81Plan；任一漂移 ⇒ kit.Drift(reason) 返回 false：零执行、零随机、零伤害、旧路接手）────────
//   ① 白名单按 card.Id 精确匹配 18 项；非白名单直接 false（不记 DriftRejects：合成 FixtureBomb / 其它卡 / 隐藏 Deffkopta c40a0661… 不碰）。
//   ② live truth 整卡严格快照：OwnerTruthGate.CanonExact(card.Id, w.Truth) 覆盖该卡全部 abilities×logic（18 卡共 33 行：18 认领 + 15 兄弟）。
//      选整卡而非 RowExact：与 Rally97/Gof79 同纪律，任何兄弟行/多行/少行/空位/首行漂移都整卡回落，证明 owner 只执行指定 (AbilityIndex,0) 行；GOF3 的 Backlash ab0 等兄弟行绝不归本 owner。
//   ③ truth 显式逐项复核（canon 已覆盖仍写明语义）：cardType0、truth name==TruthName（GOF69 用无连字符真值名）、hasActive/Alt==0、缺席 active/alternative 对象按全零中性（JsonUtility 物化非 null）；
//      abilities/gof trigger81 恰1条且在 AbilityIndex；ability trigger81/tv0/priority DTO0(=原版默认1 Instant)/ctx40/rac0；acting/target/board/multiCount criteria 全中性；
//      logic 恰1条：chosenAbility10、pa0、fm0、chance0、checkIfCasterInPlay0、multiplier 中性、heal/handBuff/manaBuff/summon 中性（全零/缺席对象视中性）；
//      damage 恰 {min1,max3,type5,opt90}；buff 恰 {buffType3,trait40} 其余所有标量0/无附魔/无文本；targetCriteria 恰 {ta10,friendly1,enemy1,hero1,minions1,remnants1,cond220,ex1,maxTargets1} 其余全0/空、countCriteria 中性。
//   ④ 运行期投影闸（cards_engine v50 实测投影，只读 CardDef/CardDatabase）：CardType0/unit/IsUnit/Cost/Faction=="Goff"/Name==RuntimeName(GOF69 带连字符)；
//      TriggerAbilityRowsOf(81) 恰1行且 Ab=AbilityIndex,Lg0,Trigger81,TriggerValue0,Ca10,Pa0（普通卡行 Ta/Fm/Mult 恒 -1 是 mapper 未填哨兵，⛔ 不读作语义）；
//      AbilityTargetCriteriaAt(ab,0) 逐格（PlayerTurn==-1 Unknown 哨兵单列核，不要求0；数组为等价空）；普通卡条件走 card.Conditions + TryGetCondition(ab,0,"target")（⛔ 不用只读模板字典的 AbilityTargetConditionAt 作正判）：
//      ability[ab] 下仅有 logic0 的 target 行恰1条，Condition220/Exclude=true/Role="target"/count参数-1/无 CountSet/Mult/Multi/Avail/Choice；模板字典 AbilityTargetConditionAt 值中性；
//      AbilityDamageAt(ab,0) 恰 {Ab=ab,Lg0,Min1,Max3,Type5,ValueOptions90}；AbilityHeal/Mana/Summon/Mutation 对 (ab,0) 无正载荷；
//      CardDatabase.AbilityBuffsOf(card.Id) 非 null 且恰一条 (Ab==ab,Lg==0,!IsHandBuff) 行，形状恰 buffType3/trait40，其余属性/时限/extrinsic/doNotStack/permanentBuff/changed flags/附魔全0；
//      此残值仅核形状，⛔ 不施放。其它兄弟行的运行期投影不归本 owner（整卡 truth 快照已锁 truth 侧）。
//   运行期 priority 无独立投影列 ⇒ 只在 truth DTO 核，不伪造运行期读数。
//
// ── 执行体（命中白名单+全部闸；每一步与旧 UnstableBlast 同形）──────────────────────────────────────────────
//   kit.Inc("executions")（空池也认领并计数）→ 候选按旧遍历 q0..1/s0..Size-1 非空且 !EnoughPendingDamageToDie（集合=原版两方在场 hero+minions+remnants 去掉将死/死者；顺序沿用旧棋盘序，⛔ 不改）
//   → 空池：declined+1 / emptyPool+1，ctx.Log「不稳定：…空池…0次随机」，return true（旧路不补跑）。
//   → pick=cands[ctx.GetRandomInt(0,N)]（N>1 才计 targetPickRolls；N==1 GetRandomInt(0,1) 不耗游标）→ dmg=ctx.GetRandomInt(1,4)（damageRolls+1）
//   → ctx.EffectChain++；try { dealt=Hurt(ctx,target,dmg,"Unstable"); } finally { ctx.EffectChain--; }（保留旧签名：actingCard=null/killer=-1/deathType=Unknown/kind=Unknown）
//   → damageEvents+1、totalDealt+=dealt → ctx.Log($"不稳定：{target.Name} 挨了 {dealt} 点（随机自爆·结构化Unstable81·{plan.CardId}）")（真实事件日志；保留「不稳定：」与「随机自爆」旧标记，D5 次序不变）→ return true。
//
// ── 与旧路逐字等价的范围 & 已知偏差（只收编；语义改进另由主对话裁定）──────────────────────────────────────────
//   · RNG 次数/次序、候选集合、遍历顺序、Hurt 调用签名、EffectChain ++/--、入队道 Instant、shared Deferred 守卫、Emit 表现信号全部与旧路相同（既有种子/回放/测试输出不变）。
//   · 保留的旧近似（非本 owner 新增）：(a) 候选枚举序=Board 槽序 q0..1/s0..8，未动态证与原版 unitsInPlay 列表序同序；
//     (b) 旧/新在队列体同步先掷1..3再同步 Hurt，原版在动作出队结算时对每目标 GetAdjustedDamage 掷，且先 RecordPendingDamage；单次自爆无穿插时终态/总RNG同；
//     (c) Hurt 签名为旧 `Hurt(ctx,target,dmg,"Unstable")`：未传 actingCard=死者/killer/kind（原版来源=死者 casterCard、死因 type5→Unknown0 与旧同）；击杀归属(Slay/成就)未对齐原版，留缺口待裁；
//     (d) 空池旧路静默无日志；本 owner 为可观测加一条含「不稳定：」日志（不伤旧断言）；非空日志尾部加结构化标记，前缀/数值/旧字样保留。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string Unstable81Tag = "B485UNSTABLE81";
        internal const string Unstable81Location = "GOF 18 rows trigger81 (abilities[AbilityIndex].logic[0])";
        const int Unstable81TriggerNumber = 81;
        const int Unstable81Ca = 10;
        const int Unstable81AbilityContext = 40;
        const int Unstable81PriorityExportedDefault = 0;   // DTO 读到的缺席哨兵；原版默认值是 1 (Instant)，见文件头 priority 订正
        const string Unstable81AbilityCanon = "abilityContext=40;trigger=81";
        const string Unstable81LogicCanon = "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10";

        sealed class StructuredUnstable81Row
        {
            public string CardId, TruthName, RuntimeName, Faction;
            public int Cost, CardType, AbilityIndex, AbilityCount;
            public OwnerTruthRowSpec[] Truth;
        }

        sealed class StructuredUnstable81Plan
        {
            public StructuredUnstable81Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
        }

        /// <summary>Editor 只读快照（DATA 断言用；不参与规则）。</summary>
        public sealed class Unstable81Snapshot
        {
            public string CardId, TruthName, RuntimeName, Faction, TruthAbilityCanon, TruthLogicCanon;
            public int Cost, CardType, AbilityIndex, AbilityCount, TruthRowCount;
        }

        // 审计快照：wf_rulecard v0.7.0 / gt_canon.py 从 live truth 导出（GtCanonAbility/GtCanonLogic 同源；整卡 33 行）。⛔ 别手改 canon 字面量。
        static readonly StructuredUnstable81Row[] _structuredUnstable81Rows =
        {
            new StructuredUnstable81Row { CardId = "GOF95", TruthName = "Kill Rig", RuntimeName = "Kill Rig", Cost = 8, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, null, "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=4;minDamage=3;valueOptions=90;targetCriteria=conditionsFilter=244;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=90"), new OwnerTruthRowSpec(1, 1, null, "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=7;minDamage=5;valueOptions=90;targetCriteria=conditionsFilter=244;enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=90"), }, },
            new StructuredUnstable81Row { CardId = "GOF90", TruthName = "Wurrboy", RuntimeName = "Wurrboy", Cost = 5, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, "abilityContext=40;boardCriteria=playerTurn=10;multiCountCriteria=friendlyUnits=1;includeMinions=1;includeSelf=1;trigger=40", "buff=buffType=3;trait=40;chosenAbility=3;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 1, "abilityContext=40;boardCriteria=playerTurn=10;multiCountCriteria=friendlyUnits=1;includeMinions=1;includeSelf=1;trigger=40", "buff=buffType=3;enchantment=m_PathID=-6741922911817036509;trait=40;chosenAbility=260;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=90;multiplier=friendlyUnits=1;includeMinions=1;includeSelf=1;targetCriteria=friendlyUnits=1;includeMinions=1;includeSelf=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF96", TruthName = "Snakebite Battlewagon", RuntimeName = "Snakebite Battlewagon", Cost = 9, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, "trigger=300", "buff=buffType=3;trait=980;chosenAbility=75;summon=createAtPos=14;moveToPos=14;unitsToSummon=[\"GOF79\"];targetCriteria=armyFilter=1;chosenArmy=20;friendlyUnits=1;includeMinions=1;manaCostFilter=3;manaCostFilterOption=3;maxTargets=1"), }, },
            new StructuredUnstable81Row { CardId = "GOF92", TruthName = "Weirdboy", RuntimeName = "Weirdboy", Cost = 6, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, "trigger=46", "chosenAbility=100;summon=unitsToSummon=[\"e3d67d86f73f7564eb0bf886ec848af6\"]"), }, },
            new StructuredUnstable81Row { CardId = "GOF3", TruthName = "Bomb Squig", RuntimeName = "Bomb Squig", Cost = 2, CardType = 0, Faction = "Goff", AbilityIndex = 1, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "actingCardCriteria=targetsAffected=20;trigger=80", "chosenAbility=10;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=90;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF66", TruthName = "Rokkit Boy", RuntimeName = "Rokkit Boy", Cost = 4, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 1, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF24", TruthName = "Battlewagon", RuntimeName = "Battlewagon", Cost = 8, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;trigger=300", "buff=buffType=2;costChange=-3;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;manaCostFilter=1;manaCostFilterOption=2;maxTargets=1;targetsAffected=50"), }, },
            new StructuredUnstable81Row { CardId = "GOF58", TruthName = "Boomdakka Snazzwagon", RuntimeName = "Boomdakka Snazzwagon", Cost = 5, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 1, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF22", TruthName = "Deff Dread", RuntimeName = "Deff Dread", Cost = 7, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;trigger=300", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF56", TruthName = "Deffkopta", RuntimeName = "Deffkopta", Cost = 4, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, null, "buff=buffType=15;enchantment=m_PathID=-3126687715588798843;chosenAbility=260;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=filterSpecificCards=[\"GOF56\"];friendlyUnits=1;includeMinions=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF25", TruthName = "Gorkanaut", RuntimeName = "Gorkanaut", Cost = 9, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 1, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF10", TruthName = "Grot Tank", RuntimeName = "Grot Tank", Cost = 3, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 1, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF63", TruthName = "Gunwagon", RuntimeName = "Gunwagon", Cost = 8, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 1, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF17", TruthName = "Killa Kan", RuntimeName = "Killa Kan", Cost = 5, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, "trigger=300", "buff=buffType=1;meleeAttackChange=1;untilEndOfTurn=1;chosenAbility=40;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=enemyUnits=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=20"), }, },
            new StructuredUnstable81Row { CardId = "GOF70", TruthName = "Krumpaklaw", RuntimeName = "Krumpaklaw", Cost = 8, CardType = 0, Faction = "Goff", AbilityIndex = 1, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "trigger=300", "buff=armourChange=1;buffType=1;meleeAttackChange=2;chosenAbility=40;targetCriteria=targetsAffected=20"), new OwnerTruthRowSpec(1, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF61", TruthName = "Rukkatrukk Squigbuggy", RuntimeName = "Rukkatrukk Squigbuggy", Cost = 6, CardType = 0, Faction = "Goff", AbilityIndex = 1, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "trigger=580", "chosenAbility=70;playersAffected=10;summon=unitsToSummon=[\"GOF3\"]"), new OwnerTruthRowSpec(1, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), }, },
            new StructuredUnstable81Row { CardId = "GOF26", TruthName = "Stompa", RuntimeName = "Stompa", Cost = 10, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, null, "chosenAbility=130;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;excludeTrait=1;includeHero=1;includeMinions=1;maxTargets=1;targetsAffected=10;traitsFilter=100"), }, },
            new StructuredUnstable81Row { CardId = "GOF69", TruthName = "Mega Blasta Deffkopta", RuntimeName = "Mega-Blasta Deffkopta", Cost = 7, CardType = 0, Faction = "Goff", AbilityIndex = 0, AbilityCount = 2, Truth = new OwnerTruthRowSpec[] { new OwnerTruthRowSpec(0, 0, "abilityContext=40;trigger=81", "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"), new OwnerTruthRowSpec(1, 0, null, "buff=buffType=3;trait=40;chosenAbility=100;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;playersAffected=10;summon=unitsToSummon=[\"GOF32\"];targetCriteria=enemyUnits=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1"), }, },
        };

        static readonly OwnerAuditKit _unstable81Kit = new OwnerAuditKit(Unstable81Tag, "Unstable81",
            "executions", "declined", "emptyPool", "targetPickRolls", "damageRolls", "damageEvents", "totalDealt");

        // 最近一次非空自爆的只读诊断（Reset 清除；只给断言/排障，不参与规则）。
        static int _unstable81LastPoolSize;
        static int _unstable81LastPickedIndex = -1;
        static int _unstable81LastTargetSeat = -1;
        static int _unstable81LastTargetSlot = -1;
        static string _unstable81LastTargetName;
        static int _unstable81LastDamageRolled;
        static int _unstable81LastDealt;
        static int _unstable81LastTargetHealthBefore;
        static int _unstable81LastTargetHealthAfter;

        /// <summary>认领立即 +1（含空池）；只增；Reset 仅供断言。</summary>
        public static int StructuredUnstable81ExecutionsForTest { get { return _unstable81Kit.Get("executions"); } }
        /// <summary>认领但合法不造成伤害的次数（当前仅空池）。</summary>
        public static int StructuredUnstable81DeclinedForTest { get { return _unstable81Kit.Get("declined"); } }
        /// <summary>认领后候选池为空的次数（旧路此处静默 return；仍归本 owner）。</summary>
        public static int StructuredUnstable81EmptyPoolForTest { get { return _unstable81Kit.Get("emptyPool"); } }
        /// <summary>只在候选数 N&gt;1 时实际消耗随机表选靶的次数。</summary>
        public static int StructuredUnstable81TargetPickRollsForTest { get { return _unstable81Kit.Get("targetPickRolls"); } }
        /// <summary>非空池掷 1..3 伤害骰的次数。</summary>
        public static int StructuredUnstable81DamageRollsForTest { get { return _unstable81Kit.Get("damageRolls"); } }
        /// <summary>实际调用 Hurt 原语的次数（一次成功认领的非空自爆恰 +1）。</summary>
        public static int StructuredUnstable81DamageEventsForTest { get { return _unstable81Kit.Get("damageEvents"); } }
        /// <summary>Hurt 返回值累计（实际扣血/盾护结算后的 dealt）。</summary>
        public static int StructuredUnstable81TotalDealtForTest { get { return _unstable81Kit.Get("totalDealt"); } }
        /// <summary>白名单卡命中但 truth/运行期投影漂移被拒（整条回落旧路）的累计次数。</summary>
        public static int StructuredUnstable81DriftRejectsForTest { get { return _unstable81Kit.DriftRejects; } }
        public static string StructuredUnstable81CountersForTest { get { return _unstable81Kit.CountersText(); } }
        public static int StructuredUnstable81LastPoolSizeForTest { get { return _unstable81LastPoolSize; } }
        /// <summary>GetRandomInt(0,N) 返回的下标（N&gt;1 生效；N==1 恒 0 不耗表）。</summary>
        public static int StructuredUnstable81LastPickedIndexForTest { get { return _unstable81LastPickedIndex; } }
        public static int StructuredUnstable81LastTargetSeatForTest { get { return _unstable81LastTargetSeat; } }
        public static int StructuredUnstable81LastTargetSlotForTest { get { return _unstable81LastTargetSlot; } }
        public static string StructuredUnstable81LastTargetNameForTest { get { return _unstable81LastTargetName; } }
        public static int StructuredUnstable81LastDamageRolledForTest { get { return _unstable81LastDamageRolled; } }
        public static int StructuredUnstable81LastDealtForTest { get { return _unstable81LastDealt; } }
        public static int StructuredUnstable81LastTargetHealthBeforeForTest { get { return _unstable81LastTargetHealthBefore; } }
        public static int StructuredUnstable81LastTargetHealthAfterForTest { get { return _unstable81LastTargetHealthAfter; } }

        /// <summary>清零全部计数/漂移记账/最近诊断（仅供 Editor 断言；不参与游戏逻辑）。</summary>
        public static void ResetStructuredUnstable81ForTest()
        {
            _unstable81Kit.Reset();
            _unstable81LastPoolSize = 0;
            _unstable81LastPickedIndex = -1;
            _unstable81LastTargetSeat = -1;
            _unstable81LastTargetSlot = -1;
            _unstable81LastTargetName = null;
            _unstable81LastDamageRolled = 0;
            _unstable81LastDealt = 0;
            _unstable81LastTargetHealthBefore = 0;
            _unstable81LastTargetHealthAfter = 0;
        }

        public static int StructuredUnstable81CountForTest { get { return _structuredUnstable81Rows.Length; } }
        public static string[] StructuredUnstable81IdsForTest()
        {
            var ids = new string[_structuredUnstable81Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredUnstable81Rows[i].CardId;
            return ids;
        }
        public static Unstable81Snapshot[] StructuredUnstable81SnapshotsForTest()
        {
            var a = new Unstable81Snapshot[_structuredUnstable81Rows.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var w = _structuredUnstable81Rows[i];
                OwnerTruthRowSpec claimed = null;
                for (int k = 0; k < w.Truth.Length; k++) if (w.Truth[k].AbilityIndex == w.AbilityIndex && w.Truth[k].LogicIndex == 0) { claimed = w.Truth[k]; break; }
                a[i] = new Unstable81Snapshot
                {
                    CardId = w.CardId, TruthName = w.TruthName, RuntimeName = w.RuntimeName, Faction = w.Faction,
                    Cost = w.Cost, CardType = w.CardType, AbilityIndex = w.AbilityIndex, AbilityCount = w.AbilityCount, TruthRowCount = w.Truth.Length,
                    TruthAbilityCanon = claimed == null ? null : claimed.AbilityCanon, TruthLogicCanon = claimed == null ? null : claimed.LogicCanon,
                };
            }
            return a;
        }

        static StructuredUnstable81Row FindStructuredUnstable81Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredUnstable81Rows.Length; i++)
                if (string.Equals(_structuredUnstable81Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredUnstable81Rows[i];
            return null;
        }

        // ==========================================================================================
        //  truth 显式逐项复核（canonical 整卡闸之外再逐格写明；全部只读 DTO）
        // ==========================================================================================
        /// <summary>⚠️ JsonUtility 把缺席的嵌套 [Serializable] 对象物化成非 null 全零实例（GOF truth 无 activeAbility/alternativeAbility 键）⇒ 不用 != null 判存在，全零/空视缺席，真非零才拒。</summary>
        static bool Unstable81TruthOptionalAbilityAbsent(CardAbilitiesTruth.ActiveAbilityDto a)
        {
            if (a == null) return true;
            if (a.manaCost != 0 || a.plasmaCost != 0 || a.psychicCost != 0 || a.targeted != 0 || a.playAnim != 0 || a.needsLoading != 0) return false;
            if (a.targetCriteria != null && !TruthCriteriaAbsent(a.targetCriteria)) return false;
            if (a.logic != null && a.logic.Length > 0) return false;
            return true;
        }

        /// <summary>logic.buff 形状恰为 {buffType=3 addTrait, trait=40}；其余所有标量 0、无附魔、无文本。⚠️ trait40=DefinedTrait.fast 是 ca10 不读的休眠残值：只核形状，⛔ 不施放。</summary>
        static bool Unstable81TruthBuffExact(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            if (b.buffType != 3 || b.trait != 40) return false;
            if (b.traitValue != 0 || b.newRace != 0) return false;
            if (b.meleeAttackChange != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackChange != 0 || b.rangeAttackValueOptions != 0
                || b.armourChange != 0 || b.armourValueOptions != 0 || b.healthChange != 0 || b.healthValueOptions != 0
                || b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return false;
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return false;
            if (b.extrinsic != 0 || b.extrinsicVariable != 0 || b.triggerEnchantAnim != 0) return false;
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return false;
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return false;
            return true;
        }

        /// <summary>truth logic.targetCriteria 全格：恰 {ta10,friendly1,enemy1,hero1,minions1,remnants1,cond220,ex1,maxTargets1}；其余数值格全 0、两数组空、countCriteria 缺席/全零。</summary>
        static bool Unstable81TruthTargetCriteriaExact(CardAbilitiesTruth.CriteriaDto d)
        {
            if (d == null) return false;
            if (d.targetsAffected != 10 || d.friendlyUnits != 1 || d.enemyUnits != 1 || d.includeHero != 1 || d.includeMinions != 1 || d.includeRemnants != 1) return false;
            if (d.conditionsFilter != 220 || d.excludeCondition != 1 || d.maxTargets != 1) return false;
            if (d.includeSpells != 0 || d.includeWhispers != 0 || d.includeWeapons != 0 || d.includeHeroParts != 0 || d.includeSelf != 0) return false;
            if (d.excludeNotSelf != 0 || d.excludeSimilarCards != 0 || d.excludeTargetted != 0 || d.excludeFriendlyHero != 0 || d.excludeEnemyHero != 0) return false;
            if (d.chosenArmy != 0 || d.armyFilter != 0 || d.keywordFilter != 0 || d.excludeRace != 0 || d.traitsFilter != 0 || d.excludeTrait != 0) return false;
            if (d.targetSelectMethod != 0 || d.attackFilter != 0 || d.attackFilterOption != 0 || d.currentHealthFilter != 0 || d.currentHealthFilterOption != 0) return false;
            if (d.manaCostFilter != 0 || d.manaCostFilterOption != 0 || d.rarityFilter != 0 || d.rarityFilterOption != 0 || d.spellType != 0 || d.selectFromChooseResolution != 0) return false;
            if (d.playerTurn != 0 || d.countOptions != 0 || d.triggerIf != 0 || d.referenceValue != 0) return false;
            if (d.filterSpecificCards != null && d.filterSpecificCards.Length > 0) return false;
            if (d.excludeEnchantments != null && d.excludeEnchantments.Length > 0) return false;
            if (d.countCriteria != null && !TruthCriteriaAbsent(d.countCriteria.ToCriteriaDto())) return false;
            return true;
        }

        static bool Unstable81TruthDamageExact(CardAbilitiesTruth.DamageDto d)
        {
            return d != null && d.minDamage == 1 && d.maxDamage == 3 && d.damageType == 5 && d.valueOptions == 90;
        }

        /// <summary>truth 显式复核：null=全符；非 null=漂移原因。</summary>
        static string Unstable81TruthExplicitDrift(CardAbilitiesTruth.CardDto tc, StructuredUnstable81Row w)
        {
            if (tc.cardType != w.CardType) return "truth cardType=" + tc.cardType + "≠" + w.CardType;
            if (!string.Equals(tc.name, w.TruthName, StringComparison.Ordinal)) return "truth name=" + (tc.name ?? "null") + "≠" + w.TruthName;
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return "truth hasActive/Alt 非0 =" + tc.hasActiveAbility + "/" + tc.hasAlternativeAbility;
            if (!Unstable81TruthOptionalAbilityAbsent(tc.activeAbility) || !Unstable81TruthOptionalAbilityAbsent(tc.alternativeAbility)) return "truth 出现非空 active/alternative ability 对象";
            var abils = tc.abilities;
            if (abils == null || abils.Length != w.AbilityCount) return "truth abilities 条数=" + (abils == null ? "null" : abils.Length.ToString()) + "≠" + w.AbilityCount;
            int trig81 = 0;
            for (int a = 0; a < abils.Length; a++)
            {
                if (abils[a] == null) return "truth abilities[" + a + "] 为 null";
                if (abils[a].trigger == Unstable81TriggerNumber) trig81++;
            }
            if (trig81 != 1) return "truth trigger81 ability 条数=" + trig81 + "≠1";
            if (w.AbilityIndex < 0 || w.AbilityIndex >= abils.Length) return "白名单 AbilityIndex 越界";
            var ab = abils[w.AbilityIndex];
            if (ab.trigger != Unstable81TriggerNumber) return "认领 ability[" + w.AbilityIndex + "].trigger=" + ab.trigger + "≠81";
            if (ab.triggerValue != 0 || ab.priority != Unstable81PriorityExportedDefault || ab.abilityContext != Unstable81AbilityContext || ab.randomAbilityChoice != 0)
                return "认领 ability 头漂移 tv=" + ab.triggerValue + " priority(DTO 缺席哨兵)=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice;
            string ca = GtCanonAbility(ab);
            if (!string.Equals(ca, Unstable81AbilityCanon, StringComparison.Ordinal)) return "认领 ability canonical=[" + (ca ?? "null") + "]";
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
                return "认领 ability 级 acting/target/board/multiCount criteria 非中性";
            if (ab.logic == null || ab.logic.Length != 1) return "认领 ability.logic 条数=" + (ab.logic == null ? "null" : ab.logic.Length.ToString()) + "≠1";
            var lg = ab.logic[0];
            if (lg == null) return "认领 ability.logic[0]=null";
            if (lg.chosenAbility != Unstable81Ca) return "logic.chosenAbility=" + lg.chosenAbility + "≠10";
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
                return "logic pa/fm/chance/caster 非0 pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay;
            if (!TruthCriteriaAbsent(lg.multiplier)) return "logic.multiplier 非中性";
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
                return "logic 夹带 heal/handBuff/manaBuff/summon 非中性载荷";
            if (!Unstable81TruthDamageExact(lg.damage)) return "logic.damage 非 {min1,max3,type5,opt90}";
            if (!Unstable81TruthBuffExact(lg.buff)) return "logic.buff 非恰 {buffType3,trait40} 或夹带时限/属性/附魔/文本（休眠残值形状漂移）";
            if (!Unstable81TruthTargetCriteriaExact(lg.targetCriteria)) return "logic.targetCriteria 非恰 {ta10,friend1,enemy1,hero1,minions1,remnants1,cond220,ex1,maxTargets1}";
            string cl = GtCanonLogic(lg);
            if (!string.Equals(cl, Unstable81LogicCanon, StringComparison.Ordinal)) return "认领 logic canonical=[" + (cl ?? "null") + "]";
            return null;
        }

        // ==========================================================================================
        //  运行期投影闸（cards_engine v50 → CardDef/CardDatabase；全部只读）
        // ==========================================================================================
        static string Unstable81RuntimeTargetCriteriaDrift(CardDef.CountSetSpec s)
        {
            if (s == null) return "runtime AbilityTargetCriteriaAt(ab,0)=null";
            if (s.PlayerTurn != CardDef.CountSetSpec.Unknown) return "crit.playerTurn=" + s.PlayerTurn + "≠-1(普通行 Unknown 哨兵)";
            if (s.TargetsAffected != 10 || s.FriendlyUnits != 1 || s.EnemyUnits != 1 || s.IncludeHero != 1 || s.IncludeMinions != 1 || s.IncludeRemnants != 1 || s.MaxTargets != 1)
                return "crit 8 格非 {ta10,friendly1,enemy1,hero1,minions1,remnants1,maxTargets1} ta=" + s.TargetsAffected + " fr=" + s.FriendlyUnits + " en=" + s.EnemyUnits + " hero=" + s.IncludeHero + " min=" + s.IncludeMinions + " rem=" + s.IncludeRemnants + " max=" + s.MaxTargets;
            if (s.ChosenArmy != 0 || s.ArmyFilter != 0 || s.KeywordFilter != 0 || s.TraitsFilter != 0) return "crit 夹带 army/keyword/traits 过滤";
            if (s.TargetSelectMethod != 0) return "crit.targetSelectMethod=" + s.TargetSelectMethod + "≠0(随机)";
            if (s.AttackFilter != 0 || s.AttackFilterOption != 0 || s.CurrentHealthFilter != 0 || s.CurrentHealthFilterOption != 0
                || s.ManaCostFilter != 0 || s.ManaCostFilterOption != 0 || s.RarityFilter != 0 || s.RarityFilterOption != 0 || s.SpellType != 0) return "crit 夹带 attack/health/mana/rarity/spellType 过滤";
            if (s.IncludeSpells != 0 || s.IncludeWhispers != 0 || s.IncludeWeapons != 0 || s.IncludeHeroParts != 0 || s.IncludeSelf != 0) return "crit 夹带 spells/whispers/weapons/heroParts/self";
            if (s.ExcludeNotSelf != 0 || s.ExcludeSimilarCards != 0 || s.ExcludeTargetted != 0 || s.ExcludeFriendlyHero != 0 || s.ExcludeEnemyHero != 0) return "crit 夹带 excludeNotSelf/Similar/Targetted/FriendlyHero/EnemyHero";
            if (s.ExcludeRace != 0 || s.ExcludeTrait != 0 || s.SelectFromChooseResolution != 0) return "crit 夹带 excludeRace/excludeTrait/selectFromChooseResolution";
            if (s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) return "crit.filterSpecificCards 非空";
            if (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0) return "crit.excludeEnchantments 非空";
            return null;
        }

        static bool Unstable81RuntimeHealPayload(CardDef.AbilityHealSpec h)
        {
            return h != null && (h.Min > 0 || h.Max > 0 || h.ValueOptions > 0);
        }

        static bool Unstable81RuntimeManaPayload(CardDef.AbilityManaBuffSpec m)
        {
            if (m == null) return false;
            return m.ManaAmount > 0 || m.FriendlyPlayer > 0 || m.EnemyPlayer > 0 || m.CreateMana > 0 || m.RefillMana > 0 || m.UntilEndOfTurn > 0
                || m.PsychicMana > 0 || m.PlasmaMana > 0 || m.SpiritStoneMana > 0 || m.FaithMana > 0 || m.QuestPoints > 0;
        }

        static string Unstable81RuntimeSummonDrift(CardDef.AbilitySummonSpec sm)
        {
            if (sm == null) return null;
            if (sm.UnitsToSummon != null && sm.UnitsToSummon.Length > 0) return "abilitySummon(ab,0) 夹带 unitsToSummon";
            if (sm.IsForEnemy > 0 || sm.CreateAtPos > 0 || sm.MoveToPos > 0 || sm.SummonAllTargets > 0 || sm.ChooseCardInPlay > 0 || sm.KeepEffects > 0 || sm.ShouldRemoveFromCemetery > 0)
                return "abilitySummon(ab,0) 标志非中性";
            return null;
        }

        /// <summary>运行期 abilityBuffs 的 (ab,lg0,!handBuff) 唯一行：形状恰 buffType3/trait40，其余载荷/时限/旗标/附魔全 0。⚠️ 休眠残值：只核形状不施放。
        /// PlayersAffected/LimitedUses/NumberOfUses/Criteria 是 handBuff 专用哨兵，at=buffEffect 行不读（同 Gof79 口径）。</summary>
        static bool Unstable81RuntimeBuffRowOk(CardDatabase.AbilityBuffSpec b, int ab)
        {
            if (b == null) return false;
            if (b.Ab != ab || b.Lg != 0 || b.IsHandBuff) return false;
            if (b.BuffType != 3 || b.Trait != 40) return false;
            if (b.TraitValue != 0 || b.NewRace != 0) return false;
            if (b.MeleeAttackChange != 0 || b.MeleeAttackValueOptions != 0 || b.RangeAttackChange != 0 || b.RangeAttackValueOptions != 0
                || b.ArmourChange != 0 || b.ArmourValueOptions != 0 || b.HealthChange != 0 || b.HealthValueOptions != 0
                || b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        /// <summary>运行期投影闸：null=逐格吻合；非 null=漂移原因（只读，不抛）。</summary>
        static string Unstable81RuntimeProjectionDrift(CardDef card, StructuredUnstable81Row w)
        {
            if (card.CardType != w.CardType || !card.IsUnit || card.Type != "unit" || card.Cost != w.Cost || !string.Equals(card.Faction, w.Faction, StringComparison.Ordinal)
                || !string.Equals(card.Name, w.RuntimeName, StringComparison.Ordinal))
                return "runtime 卡面字段漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " type=" + (card.Type ?? "null") + " cost=" + card.Cost + " faction=" + (card.Faction ?? "null") + " name=" + (card.Name ?? "null");
            var rows = card.TriggerAbilityRowsOf(Unstable81TriggerNumber);
            if (rows == null || rows.Length != 1) return "runtime TriggerAbilityRowsOf(81) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠1";
            var r = rows[0];
            if (r == null || r.Ab != w.AbilityIndex || r.Lg != 0 || r.Trigger != Unstable81TriggerNumber || r.TriggerValue != 0 || r.Ca != Unstable81Ca || r.Pa != 0)
                return "runtime TriggerAbilityRowsOf(81)[0] 漂移 ab=" + (r == null ? "?" : r.Ab.ToString()) + " lg=" + (r == null ? "?" : r.Lg.ToString()) + " trig=" + (r == null ? "?" : r.Trigger.ToString()) + " tv=" + (r == null ? "?" : r.TriggerValue.ToString()) + " ca=" + (r == null ? "?" : r.Ca.ToString()) + " pa=" + (r == null ? "?" : r.Pa.ToString());
            string cd = Unstable81RuntimeTargetCriteriaDrift(card.AbilityTargetCriteriaAt(w.AbilityIndex, 0));
            if (cd != null) return cd;
            int ab = w.AbilityIndex;
            var conds = card.Conditions;
            if (conds == null) return "runtime unitConditions 未知/null";
            int mine = 0, otherInAbility = 0;
            for (int i = 0; i < conds.Count; i++)
            {
                var cs = conds[i];
                if (cs == null) return "runtime unitConditions[" + i + "]=null";
                if (cs.Ability != ab) continue;
                if (cs.Logic == 0 && string.Equals(cs.Role, "target", StringComparison.Ordinal)) mine++;
                else otherInAbility++;
            }
            if (otherInAbility != 0) return "runtime ability[" + ab + "] 夹带 " + otherInAbility + " 条非 (lg0,target) 条件行";
            if (mine != 1) return "runtime ability[" + ab + "] (lg0,target) 条件行数=" + mine + "≠1";
            CardDef.ConditionSpec spec;
            if (!card.TryGetCondition(ab, 0, "target", out spec) || spec == null) return "runtime TryGetCondition(ab,0,\"target\") 未命中";
            if (spec.Ability != ab || spec.Logic != 0 || !string.Equals(spec.Role, "target", StringComparison.Ordinal) || spec.Condition != 220 || !spec.Exclude)
                return "runtime target 条件头漂移 ab=" + spec.Ability + " lg=" + spec.Logic + " role=" + (spec.Role ?? "null") + " cond=" + spec.Condition + " ex=" + spec.Exclude;
            if (spec.CountOption != -1 || spec.StatOption != -1 || spec.ReferenceValue != -1) return "runtime target 条件夹带 count 参数 opt/op/ref=" + spec.CountOption + "/" + spec.StatOption + "/" + spec.ReferenceValue;
            if (spec.CountSet != null || spec.MultiplierSet != null || spec.MultiSet != null || spec.AvailSet != null || spec.ChoiceSet != null) return "runtime target 条件夹带 countSet/mult/multi/avail/choice 集合";
            var tcm = card.AbilityTargetConditionAt(ab, 0);
            if (tcm != null && (tcm.Condition != 0 || tcm.Exclude)) return "runtime AbilityTargetConditionAt(ab,0) 模板字典值非中性";
            var d = card.AbilityDamageAt(ab, 0);
            if (d == null) return "runtime abilityDamage(ab,0)=null";
            if (d.Ab != ab || d.Lg != 0 || d.Min != 1 || d.Max != 3 || d.Type != 5 || d.ValueOptions != 90)
                return "runtime abilityDamage(ab,0) 漂移 ab=" + d.Ab + " lg=" + d.Lg + " min=" + d.Min + " max=" + d.Max + " type=" + d.Type + " opt=" + d.ValueOptions;
            if (Unstable81RuntimeHealPayload(card.AbilityHealAt(ab, 0))) return "runtime abilityHeal(ab,0) 夹带正载荷";
            if (Unstable81RuntimeManaPayload(card.AbilityManaBuffAt(ab, 0))) return "runtime abilityManaBuff(ab,0) 夹带正载荷";
            string sd = Unstable81RuntimeSummonDrift(card.AbilitySummonAt(ab, 0));
            if (sd != null) return sd;
            if (card.MutationTypeAt(ab, 0) > 0) return "runtime abilityMutations(ab,0) 夹带正载荷";
            var buffs = CardDatabase.AbilityBuffsOf(card.Id);
            if (buffs == null) return "runtime abilityBuffs 未知/null";
            int match = 0;
            for (int i = 0; i < buffs.Count; i++)
            {
                var b = buffs[i];
                if (b == null || b.Ab != ab || b.Lg != 0 || b.IsHandBuff) continue;
                match++;
                if (!Unstable81RuntimeBuffRowOk(b, ab)) return "runtime abilityBuffs(ab,lg0,!hand) 残值形状漂移 buffType=" + b.BuffType + " trait=" + b.Trait + " traitValue=" + b.TraitValue + " etc";
            }
            if (match != 1) return "runtime abilityBuffs(ab,lg0,!hand) 行数=" + match + "≠1";
            return null;
        }

        /// <summary>
        /// 严格形状闸：白名单 id → live truth 整卡 OwnerTruthGate.CanonExact → truth 显式逐格 → 运行期投影逐格。任一漂移 ⇒ kit.Drift（整条回落旧路、不触执行计数）。
        /// 非白名单 / card==null ⇒ 直接 false（不记 DriftRejects）。只读；不掷随机、不改状态。
        /// </summary>
        static bool TryGetStructuredUnstable81Plan(CardDef card, out StructuredUnstable81Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredUnstable81Row(card.Id);
            if (w == null) return false;
            string why;
            if (!OwnerTruthGate.CanonExact(card.Id, w.Truth, out why)) return _unstable81Kit.Drift("truth整卡快照：" + why);
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return _unstable81Kit.Drift("truth 缺卡");
            string td = Unstable81TruthExplicitDrift(tc, w);
            if (td != null) return _unstable81Kit.Drift("truth显式逐格：" + td);
            string rd = Unstable81RuntimeProjectionDrift(card, w);
            if (rd != null) return _unstable81Kit.Drift("运行期投影：" + rd);
            plan = new StructuredUnstable81Plan { Row = w, Truth = tc, Ability = tc.abilities[w.AbilityIndex], Logic = tc.abilities[w.AbilityIndex].logic[0], CardId = card.Id };
            return true;
        }

        /// <summary>只读所有权探针（仅供断言/漂移矩阵）：白名单 + 整卡 truth 闸 + truth 显式逐格 + 运行期投影；不读局面、不触执行计数（漂移会计 DriftRejects）。</summary>
        public static bool StructuredUnstable81OwnsForTest(CardDef card)
        {
            StructuredUnstable81Plan plan;
            return TryGetStructuredUnstable81Plan(card, out plan);
        }

        internal static bool StructuredUnstable81Owns(CardDef card) { return StructuredUnstable81OwnsForTest(card); }

        // ==========================================================================================
        //  唯一执行入口（UnstableBlastDeferred 在 EffectChain>=Max 守卫之后、旧 UnstableBlast(ctx) 之前调用）
        // ==========================================================================================
        /// <summary>
        /// true = 本 owner 认领（含空池）；旧 UnstableBlast 同次不再跑。false = 非白名单/漂移/空参：零计数零随机零伤害，调用方顺落旧 UnstableBlast。
        /// 前置：调用方已过共享 Deferred 的 `ctx.EffectChain >= MaxEffectChain` 守卫；此处 ⛔ 不再加任何上限。
        /// </summary>
        internal static bool TryExecuteStructuredUnstable81(BattleContext ctx, UnitState carrier)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            StructuredUnstable81Plan plan;
            if (!TryGetStructuredUnstable81Plan(carrier.Card, out plan)) return false;
            _unstable81Kit.Inc("executions");

            // 候选池：与旧 RuleCore.UnstableBlast 逐字同形（q0..1 × s0..BoardSpec.Size-1，非空且 !EnoughPendingDamageToDie；编码 owner*Size+slot）。
            // 语义：q0..1 全 Board 已含双方督军(slot4)/普通部队/残骸；死者已离场不在 Board；将死/待结致死被 EnoughPendingDamageToDie 排除（= 原版 ta10 池只收 IsInPlay 且 cond220 exclude）。
            var cands = new List<int>();
            for (int q = 0; q < 2; q++)
            {
                var ps = ctx.Players[q];
                if (ps == null || ps.Board == null) continue;
                for (int s = 0; s < BoardSpec.Size; s++)
                {
                    var t = ps.Board[s];
                    if (t != null && !EnoughPendingDamageToDie(t)) cands.Add(q * BoardSpec.Size + s);
                }
            }
            int n = cands.Count;
            _unstable81LastPoolSize = n;

            if (n == 0)
            {
                // 旧路此处静默 return；本 owner 仍认领并计数（旧路不补跑），留一条含「不稳定：」的真实诊断日志。
                _unstable81Kit.Inc("declined");
                _unstable81Kit.Inc("emptyPool");
                _unstable81LastPickedIndex = -1;
                _unstable81LastTargetSeat = -1;
                _unstable81LastTargetSlot = -1;
                _unstable81LastTargetName = null;
                _unstable81LastDamageRolled = 0;
                _unstable81LastDealt = 0;
                _unstable81LastTargetHealthBefore = 0;
                _unstable81LastTargetHealthAfter = 0;
                ctx.Log("不稳定：没有可命中的单位（空池0次随机·结构化Unstable81·" + plan.CardId + "）");
                return true;
            }

            // 选靶：先掷（仅 N>1 实际耗表；N==1 时 GetRandomInt(0,1) 原版约定不推进游标）。pick 是过滤后候选下标，语义 = 剩余候选位置。
            int pickedIndex = ctx.GetRandomInt(0, n);
            if (n > 1) _unstable81Kit.Inc("targetPickRolls");
            int pick = cands[pickedIndex];
            int targetSeat = pick / BoardSpec.Size;
            int targetSlot = pick % BoardSpec.Size;
            var target = ctx.Players[targetSeat].Board[targetSlot];

            // 伤害骰：后掷 GetRandomInt(1,4) = 1..3（原版 opt90 算值仅返 min1；type5 在结算 GetAdjustedDamage 掷 [1, secondary+1=4)）。只掷一次（单目标表）。
            int dmg = ctx.GetRandomInt(1, 4);
            _unstable81Kit.Inc("damageRolls");

            _unstable81LastPickedIndex = pickedIndex;
            _unstable81LastTargetSeat = targetSeat;
            _unstable81LastTargetSlot = targetSlot;
            _unstable81LastTargetName = target != null ? target.Name : null;
            _unstable81LastDamageRolled = dmg;
            _unstable81LastTargetHealthBefore = target != null ? target.Health : 0;

            // 与旧路逐字同签名（"Unstable"；未传 actingCard/killer/deathType/kind —— 保持旧口径等价，见文件头已知偏差 c）；EffectChain 成对 ++/finally--。
            ctx.EffectChain++;
            int dealt;
            try { dealt = Hurt(ctx, target, dmg, "Unstable"); }
            finally { ctx.EffectChain--; }

            _unstable81Kit.Inc("damageEvents");
            _unstable81Kit.Inc("totalDealt", dealt);
            _unstable81LastDealt = dealt;
            _unstable81LastTargetHealthAfter = target != null ? target.Health : 0;

            // 真实事件日志：保留旧前缀「不稳定：」与「随机自爆」字样/数值，尾部附结构化 owner 标记（D5 次序断言依赖「不稳定：」，非伪造旧账）。
            ctx.Log($"不稳定：{target.Name} 挨了 {dealt} 点（随机自爆·结构化Unstable81·{plan.CardId}）");
            return true;
        }
    }
}
