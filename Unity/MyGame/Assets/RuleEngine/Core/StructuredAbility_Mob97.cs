// StructuredAbility_Mob97.cs — 会话 480 · B02「GOF97 Gargantuan Squiggoth · trigger300 Mob → ca10 固定 1 点全体敌方伤害」结构化 owner（仅 1 卡 / 1 行）
// r2（2026-12-30 · 首跑 B480_Mob97_Assert_s480_run1.log 后订正）：`Mob97TruthCriteriaIsExactDmgAllEnemies` 曾以 `c.countCriteria != null` 误杀 Unity JsonUtility
//   物化的全 0 CountCriteriaDto（共享 TruthCriteriaAbsent 明确不查这五格）⇒ 真卡被闸拒、回旧路。现全 0 子对象视同缺席，仅真非 0/非空才拒；其余闸/载荷/接线不变。r1 备份 `backup/run1/StructuredAbility_Mob97.cs.orig`。
//
// ── 范围（只认下面这一 ability 行；整卡其它 ability 与运行期任一字段漂移 ⇒ 整条交回旧路，⛔ 不半执行）──────────────
//   row_uid GOF97|normal|2|0 · Gargantuan Squiggoth / 巨大的跳跳恐龙 · Goff · unit(cardType0 Minion) · Epic · cost10 · melee10 / range7 / health13 / armour0
//   卡面 EN：Stomp. Rally: Stun an enemy and adjacent units. Mob: Deal 1 damage to all enemies
//   cardTraits: stomp(1240) + rally(10) + mob(920)（静态展示/原生层；mob 是 trigger300 的资格特性，不产生额外 logic 行）
//   truth GOF97.abilities 恰 3 条（整副 canonical 审计快照，见 _structuredMob97Rows）：
//     abilities[0]：trigger=0 · priority=0 · logic 为空数组 —— 占位能力（Stomp 不是 abilityLogic；见下「Stomp」）
//     abilities[1]：trigger=0 · 两条 ca130 stun（Rally）：
//        logic[0] ca130 stun · ta30 target（玩家点定的那个敌人）
//        logic[1] ca130 stun · ta110 adjacentToTargetIfMeetsCriteria · enemyUnits=1 includeHero=1 includeMinions=1 includeRemnants=1
//      本 owner **不接管理解/执行这两行**：关键词通道仅 "mob"；Rally 仍由既有正文主路处理（见报告 §5 只读分诊）。
//     abilities[2]（本 owner 唯一接管的 ability；index=2）：
//       trigger=300 Mob · triggerValue=0 · priority=0 · abilityContext=0 Play · randomAbilityChoice=0 · ability 级 acting/target/board/multiCount criteria 全缺省
//       logic[0]（唯一一行）：chosenAbility=10 doDamage · playersAffected=0 · furtherMultiplier=0 · multiplier 缺省(any⇒1 轮) · chanceOfHappening=0 · checkIfCasterInPlay=0
//         targetCriteria：targetsAffected=10 allFiltered · enemyUnits=1 · includeHero=1 · includeMinions=1 · includeRemnants=1（其余全 0/缺省）
//         damage：minDamage=1 · maxDamage=1 · damageType=0 Normal · valueOptions=0 固定值（无随机区间）
//
// ── 原版第一权威（本轮实读；G=d:/2/tools/decomp_full 伪C；I=.../out_cpp2il_dev_ilspy 可读C#仅作对照）──────────────
//   【触发①：谁发、this/acting/target 各是谁】自然近战攻击的同侧广播
//     · BroadcastUnitAttacked（G `BattleManagerSupport__BroadcastUnitAttacked.c:20-57`）：先对被打者、再对攻击者各 `ResolveUnitAttacked(self,…)`；
//       然后扫 `bm.unitsInPlay(+0x470)`，`CardScript__IsInPlay(u)` 为真才 `ResolveUnitAttacked(u, attacker, declaredTarget, attackType)`。
//       （其后双方手牌也收，但不在场 ⇒ 本行 abilityContext=Play(0) 的 IsRightContext 判假；本引擎手牌无 UnitState 不建模这一拍。）
//     · ResolveUnitAttacked（G `CardScript__ResolveUnitAttacked.c:124-146`）：接收者==攻击者的那一支在更早 return（攻击者本人永不进 Mob）；
//       接收者与攻击者须同方（`:128` 比 +0x40）；attackType==1 Melee 才 `RawCardScript__OnTrigger(raw, 300 Mob, bm, thisCard=接收者, actingCard=攻击者, targetCard=被宣告目标, 0)`（`:131-135`）。
//       ⇒ **trigger300 的 thisCard = 接收者（本卡 GOF97 自己）· actingCard = 那名近战攻击的同方攻击者 · targetCard = 被宣告的敌方目标**。
//       attackType==2 Ranged 只发 301 Regiment（`:148-160`）；其它 attackType 不跑。
//     · OnTrigger（G `RawCardScript__OnTrigger.c:13-16`）→ TriggerAbilities(raw, 300, bm, thisCard=接收者, actingCard=攻击者, targetCard=宣告目标, 匿名空 damageInfo, …)。
//     · RawCardScript__TriggerAbilities.c 本卡 ability 自身那趟：对每条 `cardAbilities` 逐条 `CardAbility__CanTriggerAbility(ability, 300, bm, thisCard=接收者, actingCard, targetCard, …)`；
//       过了才 `RawCardScript__TriggerAbility`（G `RawCardScript__TriggerAbility.c:26-103`）：`AbilityData__SetNewData(abilityData, thisCard=param_4, actingCard=param_5, targetCard=param_6, isPlayerTurn, abilityPriority, …)`
//       ⇒ 然后按 `abilityLogic(+0x50)` 顺序逐条 `AbilityLogic__PlayAbility(logic, bm, abilityData, trigger=300)`。**不读 actingCard 来挑目标方**；ca10 的施害卡取 abilityData.thisCard=接收者。
//       ability.randomAbilityChoice=0 ⇒ 不抽签、两条以上才抽签的 GetRandomInt(`:85`) 不执行。
//   【触发②：ability 闸】G `CardAbility__CanTriggerAbility.c:66-142` + `CardAbility__IsRightContext.c:24-36`
//     · 第 66 行先比 `ability.trigger(+0x10) == param_2(300)`；300 不在跳过 abilityContext 的白名单（0/80/145/220/500）⇒ 必判 IsRightContext。
//     · abilityContext 缺省 = Play(0)：`IsInPlay(thisCard) && !EnoughPendingDamageToDie(thisCard) && !isRemnant(+0x65)`（IsRightContext.c:29-36）
//       ⇒ 只有在场、未将死、非残骸的 GOF97 才会触发；残骸/待死/已离场载体原版直接 false（不结算）。
//     · 随后 `CheckIfMeetsCriteria(thisCard, actingCard, targetCard, ability.actingCardCriteria)` → target → `BoardAnalysis.MeetsCriteria`；
//       本行四格 ability 级 criteria 全缺省 ⇒ 无额外闸。本 owner 用 `TruthAbilityGate.Evaluate`（引擎唯一三态闸实现）实调同一链。
//     · 另一条原版入口 `BattleManager.AddTriggerMob`（BattleAction 80/81 → G `BattleManager__ResolveTriggerMob.c:218` OnTrigger(300, thisCard=目标, actingCard=local_f8, target=0)）
//       本引擎尚未建模该 action（同 T10 头注）；本行走的是上面自然攻击广播关键词路。
//   【ca10 doDamage：算一次值 → 一张目标表 → 逐目标结算】
//     · G `AbilityLogic__PlayAbility.c:1461-1508`（既有锚点 A001）：读 damageCriteria(+0x40) 的 valueOptions/min/max/type，调 `GetValueFromCriteria` **一次**得到数值；
//       `GetValueFromCriteria.c:25,38-44`：valueOptions==0 时若 min==max 直接 return min（**不掷骰**）；min≠max 才 GetRandomInt(min,max+1)。
//       本行 min=max=1、valueOptions=0、type=0 ⇒ 整表共用唯一固定值 1，**不消耗任何随机数**。
//       `:1488` 用该值建**一个** DamageInfo(thisCard=GOF97, value, type=0 Normal)；`:1493-1497` 的「opt≠90 且 type==5 报错清 0」不命中（type 已 0）。
//       `:1504-1507` `BattleManager.DealMultiDamage(bm, damageInfo, targets=*puVar1, priority=abilityData+0x44, checkIfCasterInPlay=logic+0x74, casterCard=abilityData.thisCard=GOF97, block=abilityData+0x48, fast=false, 0)`。
//     · G `BattleManager__DealMultiDamage.c:40,98,101-107`：建 **一条** BattleAction(actionType 9, casterCard=param_6=GOF97) 入队（AddAutoActionToQueue，优先级取 ability.priority）；
//       并对传入目标表逐项 `CardScript__RecordPendingDamage(target, damageInfo, 0)`（只读到调用点；RecordPendingDamage 函数体本轮未整段实读）。
//       ⇒ 不是「每个目标各建一条动作/各算一次值」；整表共享同一 DamageInfo。
//     · G `BattleManager._ResolveMultiDamage_d__456__MoveNext.c:124-168`：协程按目标表顺序逐目标：
//       `:124 GetDeathType(bm, action副本, damageInfo)` → `:129 CardScript__IsInPlay(target)` 假则跳过（只 LogWarning；待死/离场目标不打）→
//       `:136 GetAdjustedDamage(target, damageInfo, true)` → `:141 BroadcastUnitDamaged` → `:154/:168 ReceiveDamage(target, deathType, adjustedDamage, …)`。
//     · G `CardScript__GetAdjustedDamage.c:23-31,63`：仅当 type(+0x1c)<13 且掩码 0x1420（type 5/10/12）才 GetRandomInt；本行 type=0 不在掩码 ⇒ 直接取 damageValue=1；type0 保持 0。
//       ⇒ 逐目标实际值恒 1；RNG 次数 = 0（chance0、无 multiplier 循环、无 maxTargets 裁剪、无逐目标掷骰、无抽签）。
//   【目标池：ta10 allFiltered · enemyUnits · hero+minions+remnants】
//     · PlayAbility 前半（`:178-264` 现行实读）：先按 multiplier(+0x30) 算 `local_178` 轮数（本行 multiplier 缺省 any ⇒ GetTargets 走 ta0，`:198-200` 置 1；furtherMultiplier+0x38 缺省 0 不乘 ⇒ 恰 1 轮）；
//       再 `*puVar1(+0x78) = GetTargets(bm, logic.targetCriteria(+0x28), abilityData, true, 0)` —— 目标表按 **thisCard=GOF97** 建，**不是**按攻击者。
//     · G `AbilityLogic__GetTargets.c:973-989`（锚点 A029）：criteria.targetsAffected==10 ⇒ 相对 thisCard 的 side 选 `inclPlayer=opposite?` / `inclEnemy`：
//       逐位读：`bVar16 = (thisCard.isPlayer==0) ? criteria.enemyUnits!=0 : criteria.friendlyUnits!=0`，own 位 = `(thisCard.isPlayer==0 ? friendlyUnits : enemyUnits)!=0`。
//       本卡 enemyUnits=1 friendlyUnits=0 ⇒ 只收 **thisCard 的异侧**；includeHero(+0x16)=1、includeMinions(+0x17)=1、includeHeroParts(+0x1c)=0、includeWeapons(+0x1a)=0、includeRemnants(+0x1b)=1。
//     · G `BattleManager__GetUnitsInPlayPooledList.c:49-86`（锚点 A032）：遍历 bm.unitsInPlay；inclHero/inclMinions 决定是否收 cardType Hero(10)/Minion(0)；Tactic(20)/Whispers(40) 永不走这一支；
//       `inclRemnants=1` 时残骸(+0x65!=0) 不被剔；**只收 `CardScript.IsInPlay(u)` 为真者**（includeDying 参数为 0 ⇒ 不另收 cardType state5 waitingToDie）。
//     · G `AbilityLogic__GetTargets.c:1080-1098`（锚点 A030）：池建好后从尾向前逐候选 `FilterMethods__CheckIfMeetsCriteria(thisCard=GOF97, candidate, targetCard, criteria, 0)`，false 者 Remove。
//     · G `FilterMethods__CheckIfMeetsCriteria.c:214-280`（锚点 A033/A034）：同侧要 friendlyUnits、异侧要 enemyUnits（本行异侧 enemyUnits=1 通过）；
//       excludeSimilar/excludeTargetted/includeSelf/excludeNotSelf/excludeFriendlyHero/excludeEnemyHero 全 0/criteria 不启用；includeRemnants=1 ⇒ 残骸不被 `:273` 剔；
//       卡种白名单 `:280-293`：Hero 要 includeHero、Minion 要 includeMinions（本行均 1）；后续关键词/特性/四项 stat 筛选全 0 不筛；conditionsFilter=0/ excludeCondition=0 ⇒ MeetsConditionCriteria 无条件放行。
//     · G `AbilityLogic__GetTargets.c:1101-1140,1249-1273`（锚点 A018/A031）：本行 maximalTargets=0、targetSelectMethod=0、selectFromChooseResolution=0、filterSpecificCards 空 ⇒ 不裁剪、不掷随机、不按已选卡收窄。
//     ⇒ 目标集 = **GOF97 对面的在场督军 + 全部敌方部队（含该侧所有 OnMinion 普通单位）+ 敌方残骸（includeRemnants=1）**；不含己方任何单位（含 GOF97/攻击者）、不含敌方已待死(waitingToDie)者。
//       被测的敌方督军同样吃这 1 点（本行 includeHero=1，且检查链不因 candidate 是 hero 而剔）；残骸吃（includeRemnants=1）。
//   【死因 / 击杀归属】
//     · DealMultiDamage 的 casterCard=param_6=abilityData.thisCard=**GOF97 自己**（不是那名攻击者）；ResolveMultiDamage `:124` 逐目标取 GetDeathType(action, damageInfo)。
//     · G `BattleManager__GetDeathType.c:140-146,249-255` 来源卡 IsSpellType ⇒ 30 Tactic；本卡 GOF97 是 unit（cardType0，非 Tactic20/Whispers40）⇒ 不进。
//       `:259` uVar1=damageInfo.damageType=0；`:371-372` `(uVar1<0xd && mask0x1088(type3/7/12)) ⇒ return 0x14 Ability` 不命中；`:415` 走到末尾 `uVar16=0` 返回 ⇒ **死因 = Unknown(0)**（不发 180 UnitDeathByAbility）。
//     · 本 owner 调唯一伤害口 `Hurt(ctx, target, 1, …, actingCard: carrier(GOF97), deathType: UnitDeathType.Unknown, kind: DamageKind.Spell)`：
//       actingCard=攻击来源卡 GOF97（同原版 casterCard）⇒ 死亡延后进批时由 FlushDeaths 记给 GOF97 的 Slay/Kills（`Hurt`/`TryCreditKill` 既有口径）；kind=Spell 与 B02 固定 ca10 同行口径一致（成就计数）。
//   【Stomp（为什么不在本 owner 范围内）】
//     · truth `abilities[0]` 的 logic 为空；卡面 "Stomp." 纯关键词块（EffectText.IsKeywordOnly ⇒ 0 op）。
//     · 原版 Stomp 是攻击流程里的原生 trait 1240：`BattleManager._ResolveAttack_d__438__MoveNext.c:1057` 调 `BattleManager__ShouldTriggerStompDamage.c:13-29`（`HasCurrentTrait(attacker,0x4d8)` 且某项<0且param_4>0）→ `:1089 ResolveTraitStompDamage`。
//       本引擎已有既有实现（RuleCore.cs:7314 附近溢出溅射），本 owner 一字不碰、不认领、不双跑。
//
// ── 为什么另立本 owner（而不塞进 B02 / Mob300 原表）─────────────────────────────────────────────────────
//   · B02 `StructuredAbility_DamageHeal.cs:295` 形状闸要求 `tc.abilities.Length == 1`；GOF97 truth 有 3 条 ability（其中一条空占位）⇒ B02 永不认领。
//     T10 `StructuredAbility_Mob300.cs` 仅 GOF70/GOF67，且旧断言 `B479_Mob300_Assert.LegacyMobIds` 明确要求 GOF97 不被 Mob300 认领 ⇒ ⛔ 不改两张旧表（旧断言不动）。
//   · 本表逐行白名单只 GOF97 一行、只认关键词 "mob"；计数/日志独立（前缀「结构化Mob97·」/标签 `[B480-MOB97]`）。
//
// ── 接线（均为最小追加；本环境未跑 Unity，由主对话合并实跑裁决）────────────────────────────────────────────
//   · `RuleCore.FireTriggerAt` 两处 OR 谓词（现 :12882 提前 return 闸 与 :12981 `structuredPilotOwned`）尾追 `|| StructuredMob97HandlesKeyword(ctx, u, keyword, mobEvent)`：
//       Handles=true（形状成立且闸可判定 Pass/Reject）⇒ structuredPilotOwned=true ⇒ 泵点 `FireTriggerDeferred` 只走 `ExecuteStructuredPilotKeyword`，旧 `ResolveOps` 不跑；
//       Handles=false（非本卡/非 mob/形状或整卡漂移/闸 Unsupported）⇒ 原样旧路。
//   · `EffectResolver.FireMobOrRegimentOnSameSide`（现 :18625）快照捕获条件追加 `RuleCore.StructuredMob97OwnsKeyword(u.Card, kw)`：自然近战广播时为 GOF97 拍 `CaptureUnitAttacked`（Origin=UnitAttackedBroadcast, AttackType=Melee, Receiver=GOF97, Acting=攻击者, Target=宣告目标, 各血量/回合快照）。
//       Mob300 原两卡条件不变；其它卡不拍（仍 null）。
//   · `RuleCore.FireTriggerDeferred` 尾部既有 `MobExtraTriggerDeferred`（GOF68「Mob 再触发一次」额度）→ `FireTriggerAt(attacker,…,mob,extraTrigger:true)`（mobEvent=null）→ 本 owner 以 `CaptureDirectReentry` 快照再认领一次（Origin=DirectReentry, Acting/Target=null）；与 Mob300 EDGE 同形。
//   · `StructuredAbilityPilot.ExecuteStructuredPilotKeyword`：Codex145、Mob300 之后追加本族询问 `TryExecuteStructuredMob97Keyword(...)`；命中即 return fired，不再落其它 owner / 旧正文。
//   · 数值触发口 `FireTriggerByNumberWithSink` 本批不声明 300：生产代码从不以 300 调它（自然 Mob 全走关键词路），不动 EffectResolver.cs:21156。
//
// ── 旧路现状（只读分诊结论，详见报告 §3.4；静态推导，未另跑旧探针）──────────────────────────────────────────
//   · 旧路：FireMobOrRegimentOnSameSide 不给 GOF97 拍快照 → FireTriggerAt 的 ops=GOF97.FxOps("mob")（正文解析出一条 deal）；无 owner 认领 ⇒ ResolveOps → DoDeal 逐目标立即 Hurt。
//     目标侧：EffectText.AssignAbilityTargets 整条 desc 三块对齐三 ability，Mob 块 1 op 命中 ta=[10] 并 AttachTargetCriteria(ab2,lg0)，ResolveTargets 按 36 格筛 alive 敌方含残骸/督军 ⇒ 旧路已能打全体敌方 1 点、actingCard=ctx.ActingUnit=GOF97。
//     但旧路 DoDeal 传 `deathType: DeathTypeOfSource(ctx)`（默认 damageType=3 ⇒ 单位来源落 Ability(20)），原版应为 Unknown(0)；且旧路逐目标当场 Hurt（非原版整表 pending→单动作协程）并只判 IsAlive。
//   · 新 owner 命中后 `FireTriggerDeferred` 的 if/else 结构保证旧 ResolveOps 不跑；实体断言以「每个敌方恰掉 1（不是 2）」与自有计数/日志钉单 owner。闸 Reject（如残骸载体）也认领并 0 效果，旧路不补跑。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const int Mob97TriggerNumber = 300;
        internal const int Mob97CaDoDamage = 10;

        sealed class StructuredMob97Row
        {
            public string CardId, Name;
            public int Cost, CardType;
            public int MobAbilityIndex, MobLogicIndex;
            public int TriggerNumber, Ca;
            public string MobAbilityCanon, MobLogicCanon;
            public string RallyLogic0Canon, RallyLogic1Canon;
            public int MinDamage, MaxDamage, DamageType, ValueOptions;
            public int TargetsAffected, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
        }

        sealed class StructuredMob97Plan
        {
            public StructuredMob97Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
        }

        /// <summary>Edit-only readout for DATA assertions (never participates in gameplay decisions).</summary>
        public sealed class Mob97Snapshot
        {
            public string CardId, Name, MobAbilityCanon, MobLogicCanon, RallyLogic0Canon, RallyLogic1Canon;
            public int Cost, CardType, MobAbilityIndex, MobLogicIndex, TriggerNumber, Ca;
            public int MinDamage, MaxDamage, DamageType, ValueOptions;
            public int TargetsAffected, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
        }

        // 真值快照：cards_truth.json（wf_rulecard verify 指纹 md5 2e1f9bb681231077120474fcf98f5ab7）本轮实读；
        // 三段 canonical 由 tools/wf_rulecard.py v0.3.0（GtCanonAbility/GtCanonLogic 同算法）输出后逐字抄入。⛔ 不按名字/前缀放行，只此一行。
        static readonly StructuredMob97Row[] _structuredMob97Rows =
        {
            new StructuredMob97Row
            {
                CardId = "GOF97", Name = "Gargantuan Squiggoth", Cost = 10, CardType = 0,
                MobAbilityIndex = 2, MobLogicIndex = 0, TriggerNumber = 300, Ca = 10,
                MobAbilityCanon = "trigger=300",
                MobLogicCanon = "chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10",
                RallyLogic0Canon = "chosenAbility=130;targetCriteria=targetsAffected=30",
                RallyLogic1Canon = "chosenAbility=130;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110",
                MinDamage = 1, MaxDamage = 1, DamageType = 0, ValueOptions = 0,
                TargetsAffected = 10, EnemyUnits = 1, IncludeHero = 1, IncludeMinions = 1, IncludeRemnants = 1,
            },
        };

        internal static int _b480Mob97Executions;
        internal static int _b480Mob97Rejected;
        internal static int _b480Mob97Unsupported;
        internal static int _b480Mob97AppliedTargets;
        /// <summary>诊断读数（只增；Reset 仅供断言）：本 owner 真正认领（闸 Pass 或 Reject）的 trigger300 Mob 次数。</summary>
        public static int StructuredMob97ExecutionsForTest { get { return _b480Mob97Executions; } }
        public static int StructuredMob97RejectedForTest { get { return _b480Mob97Rejected; } }
        public static int StructuredMob97UnsupportedForTest { get { return _b480Mob97Unsupported; } }
        public static int StructuredMob97AppliedTargetsForTest { get { return _b480Mob97AppliedTargets; } }
        public static MobEvent300Snapshot StructuredMob97LastEventForTest { get; private set; }

        public static void ResetStructuredMob97ForTest()
        {
            _b480Mob97Executions = 0;
            _b480Mob97Rejected = 0;
            _b480Mob97Unsupported = 0;
            _b480Mob97AppliedTargets = 0;
            StructuredMob97LastEventForTest = null;
            _b480Mob97DriftNoted.Clear();
        }

        public static int StructuredMob97CountForTest { get { return _structuredMob97Rows.Length; } }
        public static string[] StructuredMob97IdsForTest()
        {
            var ids = new string[_structuredMob97Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredMob97Rows[i].CardId;
            return ids;
        }

        static StructuredMob97Row FindStructuredMob97Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredMob97Rows.Length; i++)
                if (string.Equals(_structuredMob97Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredMob97Rows[i];
            return null;
        }

        static readonly HashSet<string> _b480Mob97DriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredMob97Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_b480Mob97DriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B480-MOB97] 白名单卡「" + cardId + "」的整卡/ability 形状与审计快照不符（" + why + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        static bool Mob97KeywordMatches(string keyword)
        {
            if (string.IsNullOrEmpty(keyword) || !string.Equals(keyword, KeywordTable.Mob, StringComparison.OrdinalIgnoreCase)) return false;
            string req = TriggerNameOfKeyword(keyword), rowName;
            return req != null && CardDef.TryAbilityTriggerNameOfNumber(Mob97TriggerNumber, out rowName) && string.Equals(req, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>truth DTO 的 36 格必须逐格等于「ta10 · enemyUnits · includeHero/Minions/Remnants · 其余全 0/空」。
        /// ⚠️ r2（首跑实跑教训）：Unity `JsonUtility` 会把**缺席的可序列化子对象**物化成非 null 的全 0 默认实例——
        /// `CriteriaDto.countCriteria`（类型 `CountCriteriaDto`）即使 truth JSON 里没有这个键，运行时也 `!= null`。
        /// 共享 `TruthCriteriaAbsent`（EnchantmentExecutor_B115.cs:2347-2365）因此只核「36 数值格 + 两个引用数组」，
        /// 不把 `countCriteria != null` 或仅在 boardCriteria 位置有意义的 `playerTurn/countOptions/triggerIf/referenceValue` 当语义。
        /// 本函数对 `targetCriteria` 位置同理：`countCriteria` 缺席/null 或**物化的全 0 对象**都视同缺席（`ToCriteriaDto()` 后复用唯一 `TruthCriteriaAbsent`）；
        /// 只有它真带任何非 0 格/非空数组时才拒（那是把 board-only 计数条件塞进 logic 目标筛的异形，⛔ 不静默吞）。</summary>
        static bool Mob97TruthCriteriaIsExactDmgAllEnemies(CardAbilitiesTruth.CriteriaDto c, StructuredMob97Row w)
        {
            if (c == null) return false;
            if (c.targetsAffected != w.TargetsAffected || c.enemyUnits != w.EnemyUnits || c.friendlyUnits != 0) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeRemnants != w.IncludeRemnants) return false;
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0) return false;
            if (c.includeSelf != 0 || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0) return false;
            if (c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return false;
            if (c.traitsFilter != 0 || c.excludeTrait != 0) return false;
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return false;
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            // board-only 标量：truth 紧凑导出不落在 logic targetCriteria；Unity 缺席默认 0。全 0 放行，真非 0 才拒。
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return false;
            // 🔴 r2：⛔ 不能写 `c.countCriteria != null`（物化的全 0 CountCriteriaDto 是合法缺席）。
            // 复用唯一 TruthCriteriaAbsent：全 0/空 ⇒ true（缺席）；任一非 0/非空 ⇒ false ⇒ 拒。
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return false;
            return true;
        }

        /// <summary>运行期 CountSetSpec（cards_engine abilityTargetCriteria ab2/lg0）逐格等于同一形状。</summary>
        static bool Mob97RuntimeCriteriaMatches(CardDef.CountSetSpec s, StructuredMob97Row w)
        {
            if (s == null) return false;
            if (s.TargetsAffected != w.TargetsAffected || s.EnemyUnits != w.EnemyUnits || s.FriendlyUnits != 0) return false;
            if (s.IncludeHero != w.IncludeHero || s.IncludeMinions != w.IncludeMinions || s.IncludeRemnants != w.IncludeRemnants) return false;
            if (s.IncludeSpells != 0 || s.IncludeWhispers != 0 || s.IncludeWeapons != 0 || s.IncludeHeroParts != 0) return false;
            if (s.IncludeSelf != 0 || s.ExcludeNotSelf != 0 || s.ExcludeSimilarCards != 0 || s.ExcludeTargetted != 0) return false;
            if (s.ExcludeFriendlyHero != 0 || s.ExcludeEnemyHero != 0) return false;
            if (s.ChosenArmy != 0 || s.ArmyFilter != 0 || s.KeywordFilter != 0 || s.ExcludeRace != 0) return false;
            if (s.TraitsFilter != 0 || s.ExcludeTrait != 0) return false;
            if (s.MaxTargets != 0 || s.TargetSelectMethod != 0 || s.SelectFromChooseResolution != 0) return false;
            if (s.AttackFilter != 0 || s.AttackFilterOption != 0 || s.CurrentHealthFilter != 0 || s.CurrentHealthFilterOption != 0) return false;
            if (s.ManaCostFilter != 0 || s.ManaCostFilterOption != 0 || s.RarityFilter != 0 || s.RarityFilterOption != 0) return false;
            if (s.SpellType != 0) return false;
            if (s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) return false;
            if (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0) return false;
            return true;
        }

        /// <summary>严格整卡形状闸：白名单 id + 运行期卡面字段 + live truth 整卡三 ability canonical + 显式语义复核 + 运行期 mob 行/36 格/伤害列。
        /// 任一不符 ⇒ false（整条回落旧路）。不看局面、不写状态、不触计数。</summary>
        static bool TryGetStructuredMob97Plan(CardDef card, out StructuredMob97Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredMob97Row(card.Id);
            if (w == null) return false;
            if (card.CardType != w.CardType || !card.IsUnit || card.Cost != w.Cost || !string.Equals(card.Name, w.Name, StringComparison.Ordinal))
            { NoteStructuredMob97Drift(card.Id, "运行期卡面字段漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " cost=" + card.Cost + " name=" + (card.Name ?? "null")); return false; }
            var tc = CardAbilitiesTruth.Find(w.CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 3)
            { NoteStructuredMob97Drift(card.Id, "truth 缺卡或 abilities 条数≠3"); return false; }
            if (tc.cardType != w.CardType)
            { NoteStructuredMob97Drift(card.Id, "truth cardType=" + tc.cardType + "（只收 unit=0）"); return false; }

            // abilities[0]：空占位（trigger0 / priority0 / 无 logic / 无任何 criteria）
            var ab0 = tc.abilities[0];
            if (ab0 == null || ab0.trigger != 0 || ab0.triggerValue != 0 || ab0.priority != 0 || ab0.abilityContext != 0 || ab0.randomAbilityChoice != 0
                || !TruthCriteriaAbsent(ab0.actingCardCriteria) || !TruthCriteriaAbsent(ab0.targetCriteria) || !TruthCriteriaAbsent(ab0.boardCriteria) || !TruthCriteriaAbsent(ab0.multiCountCriteria)
                || (ab0.logic != null && ab0.logic.Length != 0))
            { NoteStructuredMob97Drift(card.Id, "abilities[0] 不再是空占位（trigger0/priority0/logic空）"); return false; }

            // abilities[1]：Rally（trigger0 · 两条 ca130 stun）。本 owner 不执行它，只把它纳入整卡快照：它一漂移 ⇒ 整条回落旧路。
            var rally = tc.abilities[1];
            if (rally == null || rally.trigger != 0 || rally.triggerValue != 0 || rally.priority != 0 || rally.abilityContext != 0 || rally.randomAbilityChoice != 0
                || !TruthCriteriaAbsent(rally.actingCardCriteria) || !TruthCriteriaAbsent(rally.targetCriteria) || !TruthCriteriaAbsent(rally.boardCriteria) || !TruthCriteriaAbsent(rally.multiCountCriteria))
            { NoteStructuredMob97Drift(card.Id, "abilities[1]（Rally）头字段非本卡真值形状"); return false; }
            if (rally.logic == null || rally.logic.Length != 2 || rally.logic[0] == null || rally.logic[1] == null)
            { NoteStructuredMob97Drift(card.Id, "abilities[1]（Rally）logic 行数≠2"); return false; }
            if (!string.Equals(GtCanonLogic(rally.logic[0]), w.RallyLogic0Canon, StringComparison.Ordinal))
            { NoteStructuredMob97Drift(card.Id, "abilities[1].logic[0] canonical 漂移 live=[" + (GtCanonLogic(rally.logic[0]) ?? "null") + "]"); return false; }
            if (!string.Equals(GtCanonLogic(rally.logic[1]), w.RallyLogic1Canon, StringComparison.Ordinal))
            { NoteStructuredMob97Drift(card.Id, "abilities[1].logic[1] canonical 漂移 live=[" + (GtCanonLogic(rally.logic[1]) ?? "null") + "]"); return false; }

            // abilities[2]：唯一接管行 —— trigger300 Mob → ca10 doDamage 固定 1 点全体敌方
            var ab = tc.abilities[2];
            if (ab == null || ab.trigger != w.TriggerNumber || ab.logic == null || ab.logic.Length != 1)
            { NoteStructuredMob97Drift(card.Id, "abilities[2] 不是唯一 trigger300 / logic 行数≠1"); return false; }
            string gc = GtCanonAbility(ab);
            if (!string.Equals(gc, w.MobAbilityCanon, StringComparison.Ordinal))
            { NoteStructuredMob97Drift(card.Id, "abilities[2] ability 级 canonical 漂移 live=[" + (gc ?? "null") + "]"); return false; }
            if (ab.trigger != 300 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredMob97Drift(card.Id, "abilities[2] 头字段非默认 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredMob97Drift(card.Id, "abilities[2] ability 级 criteria 非空（本行 truth 全缺省）"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredMob97Drift(card.Id, "abilities[2].logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredMob97Drift(card.Id, "abilities[2].logic[0].chosenAbility≠" + w.Ca); return false; }
            string lc = GtCanonLogic(lg);
            if (!string.Equals(lc, w.MobLogicCanon, StringComparison.Ordinal))
            { NoteStructuredMob97Drift(card.Id, "abilities[2].logic[0] canonical 漂移 live=[" + (lc ?? "null") + "]"); return false; }

            // 显式语义复核（即便 canonical 实现将来被改坏，下面也把非本族形状挡掉）
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredMob97Drift(card.Id, "pa/fm/chance/checkIfCasterInPlay 非本行默认"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredMob97Drift(card.Id, "multiplier 非空（重复轮数不再恒 1）"); return false; }
            if (!Mob97TruthCriteriaIsExactDmgAllEnemies(lg.targetCriteria, w))
            { NoteStructuredMob97Drift(card.Id, "targetCriteria 不是 ta10 enemyUnits{hero,minions,remnants} 全取且其余全 0"); return false; }
            var d = lg.damage;
            if (d == null || d.valueOptions != w.ValueOptions || d.damageType != w.DamageType || d.minDamage != w.MinDamage || d.maxDamage != w.MaxDamage)
            { NoteStructuredMob97Drift(card.Id, "damage 载荷不是固定 1 点 Normal（min/max/type/vo 漂移）"); return false; }
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredMob97Drift(card.Id, "ca10 行夹带 heal/buff/handBuff/manaBuff/summon（非本族纯伤害形状）"); return false; }

            // 运行期卡表：triggerAbilityIndices 的 trigger300 唯一行必须是 ab2/lg0/ca10；36 格与 abilityDamage 同步复核
            var rows = card.TriggerAbilityRowsOf(w.TriggerNumber);
            if (rows == null || rows.Length != 1) { NoteStructuredMob97Drift(card.Id, "运行时 trigger300 行数≠1（rows=" + (rows == null ? "null" : rows.Length.ToString()) + "）"); return false; }
            var r = rows[0];
            if (r == null || r.Ab != w.MobAbilityIndex || r.Lg != w.MobLogicIndex || r.Trigger != w.TriggerNumber || r.TriggerValue != 0 || r.Ca != w.Ca)
            { NoteStructuredMob97Drift(card.Id, "运行时 trigger300 行[0] 与快照不符 ab=" + (r == null ? -9 : r.Ab) + " lg=" + (r == null ? -9 : r.Lg) + " ca=" + (r == null ? -9 : r.Ca)); return false; }
            var set = card.AbilityTargetCriteriaAt(r.Ab, r.Lg);
            if (!Mob97RuntimeCriteriaMatches(set, w)) { NoteStructuredMob97Drift(card.Id, "运行时 abilityTargetCriteria(2,0) 36 格与 truth 形状不一致"); return false; }
            var cond = card.AbilityTargetConditionAt(r.Ab, r.Lg);
            if (cond != null && (cond.Condition != 0 || cond.Exclude)) { NoteStructuredMob97Drift(card.Id, "运行时 abilityTargetCondition(2,0) 非空（conditionsFilter 漂移）"); return false; }
            var rd = card.AbilityDamageAt(r.Ab, r.Lg);
            if (rd == null || rd.Min != w.MinDamage || rd.Max != w.MaxDamage || rd.Type != w.DamageType || rd.ValueOptions != w.ValueOptions)
            { NoteStructuredMob97Drift(card.Id, "运行时 abilityDamage(2,0) 与快照不符"); return false; }

            plan = new StructuredMob97Plan { Row = w, Truth = tc, Ability = ab, Logic = lg, CardId = card.Id };
            return true;
        }

        /// <summary>纯形状/白名单所有权（不依赖局面）：白名单卡 + live truth/运行期形状成立 + 关键词映射到原版 Mob(300)。</summary>
        internal static bool StructuredMob97OwnsKeyword(CardDef card, string keyword)
        {
            if (!Mob97KeywordMatches(keyword)) return false;
            StructuredMob97Plan p;
            return TryGetStructuredMob97Plan(card, out p);
        }

        // ==========================================================================================
        //  闸评估（TruthAbilityGate 唯一三态实现；入参由 MobEvent300Snapshot 装配）
        // ==========================================================================================
        static GateResult Mob97EvaluateKeyword(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent,
                                               out StructuredMob97Plan plan, out int owner, out int slot, out MobEvent300Snapshot used)
        {
            plan = null; owner = -1; slot = -1; used = null;
            if (ctx == null || carrier == null || carrier.Card == null) return null;
            if (!TryGetStructuredMob97Plan(carrier.Card, out plan) || !Mob97KeywordMatches(keyword)) return null;
            if (!GtResolveSeat(ctx, carrier, out owner, out slot)) return null;
            if (mobEvent != null && !ReferenceEquals(mobEvent.Receiver, carrier)) return null;
            used = mobEvent ?? MobEvent300Rules.CaptureDirectReentry(ctx, carrier, owner, slot);
            var trig = used.ToTruthTriggerContext(owner, slot);
            return TruthAbilityGate.Evaluate(ctx, carrier, plan.Ability, trig);
        }

        /// <summary>RuleCore.FireTriggerAt 两处 OR 的运行时所有权谓词：白名单/整卡形状成立且闸可判定(Pass 或 Reject) ⇒ true；Unsupported/漂移 ⇒ false 交回旧路。</summary>
        internal static bool StructuredMob97HandlesKeyword(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent)
        {
            StructuredMob97Plan p; int owner, slot; MobEvent300Snapshot used;
            var g = Mob97EvaluateKeyword(ctx, carrier, keyword, mobEvent, out p, out owner, out slot, out used);
            return g != null && g.Decidable;
        }

        // ==========================================================================================
        //  执行体：只做闸通过后的目标解算 + 复用唯一伤害口 Hurt（不另造伤害/护甲/护盾/死亡系统）
        // ==========================================================================================
        static bool Mob97UnitOnBoard(BattleContext ctx, UnitState u)
        {
            if (ctx == null || ctx.Players == null || u == null) return false;
            int n = Math.Min(2, ctx.Players.Length);
            for (int p = 0; p < n; p++)
            {
                var ps = ctx.Players[p];
                if (ps == null) continue;
                if (ReferenceEquals(ps.Warlord, u)) return true;
                var b = ps.Board;
                if (b == null) continue;
                for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true;
            }
            return false;
        }

        /// <summary>原版 ResolveMultiDamage `:129` 的 `IsInPlay(target)`（实际结算那一刻）：仍在棋盘 + 活 + 未进待死队列。
        /// 残骸仍在场（残骸由池按 includeRemnants=1 收入，且 IsInPlay 为真）⇒ 不因 IsRemnant 跳过。</summary>
        static bool Mob97TargetStillInPlayAtResolution(BattleContext ctx, UnitState u)
        {
            return u != null && Mob97UnitOnBoard(ctx, u) && u.IsAlive && !ctx.IsPendingDeath(u);
        }

        /// <summary>
        /// ca10 ta10 目标解算（形状闸通过后才调用）：按原版 GetTargets ta10 + GetUnitsInPlayPooledList + CheckIfMeetsCriteria，
        /// 唯一求值器 = TargetCriteriaEval.Matches（≠ 另写筛选）。候选次序 = B02 既有口径「己方棋盘→敌方棋盘→己方督军→敌方督军」按格号；
        /// 先剔除空/死/待死，再逐候选判 36 格；本行 criteria 首判异侧（enemyUnits=1），己方全部落选、顺序无副作用。
        /// 返回 null = 有候选判不了（gap）⇒ 调用方整行不结算（⛔ 不半打、不把判不了当放行）。
        /// </summary>
        static List<UnitState> ResolveMob97Targets(BattleContext ctx, int owner, UnitState carrier, CardAbilitiesTruth.LogicDto lg, out string gap)
        {
            gap = null;
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || carrier == null || lg == null) { gap = "缺 ctx/carrier/logic"; return null; }
            if (owner < 0 || owner > 1) { gap = "owner 非法(" + owner + ")"; return null; }
            var tc = lg.targetCriteria;
            if (tc == null) { gap = "targetCriteria 为 null"; return null; }
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { gap = "criteria 映射不出 CountSetSpec"; return null; }
            var seen = new List<UnitState>(12);
            var kept = new List<UnitState>(8);
            int[] seats = { owner, 1 - owner };
            for (int si = 0; si < 2; si++)
            {
                var ps = ctx.Players[seats[si]];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || !u.IsAlive || ctx.IsPendingDeath(u) || seen.Contains(u)) continue;
                    seen.Add(u);
                    string g;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, u, null, carrier, null, out g, sideOverride: seats[si], actingCard: null);
                    if (ok == null) { gap = string.IsNullOrEmpty(g) ? "TargetCriteriaEval.Matches 返回 null" : g; return null; }
                    if (ok.Value) kept.Add(u);
                }
            }
            for (int si = 0; si < 2; si++)
            {
                var w = ctx.Players[seats[si]] != null ? ctx.Players[seats[si]].Warlord : null;
                if (w == null || !w.IsAlive || ctx.IsPendingDeath(w) || seen.Contains(w)) continue;
                seen.Add(w);
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, w, null, carrier, null, out g, sideOverride: seats[si], actingCard: null);
                if (ok == null) { gap = string.IsNullOrEmpty(g) ? "TargetCriteriaEval.Matches 返回 null" : g; return null; }
                if (ok.Value) kept.Add(w);
            }
            return kept;
        }

        static int RunStructuredMob97Row(BattleContext ctx, int owner, UnitState carrier, StructuredMob97Plan plan, MobEvent300Snapshot ev, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || plan.Logic == null || carrier == null) return 0;
            var w = plan.Row;
            string gap;
            var targets = ResolveMob97Targets(ctx, owner, carrier, plan.Logic, out gap);
            if (targets == null) { ctx.Log(by + "：ta10 目标池判不了（" + (gap ?? "null") + "）⇒ 本行不结算（⛔ 不半执行）"); return 0; }
            if (targets.Count == 0) { ctx.Log(by + "：没有合法敌方目标（enemyUnits+hero+minions+remnants, ta10；owner=" + owner + "）⇒ 0 个目标结算（仍归本 owner，旧正文不跑）"); return 0; }
            int hits = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (!Mob97TargetStillInPlayAtResolution(ctx, t)) continue;   // 原版 ResolveMultiDamage :129：该目标轮到时 IsInPlay 假 ⇒ 跳过
                // 原版：整表共用一个 DamageInfo(value=1,type=0 Normal)；逐目标 GetAdjustedDamage 对 type0 不再掷骰 ⇒ 实际值恒 1。
                // 死因：casterCard=thisCard=GOF97(unit) + damageType0 ⇒ GetDeathType 返 Unknown(0)。击杀归属：actingCard=carrier(GOF97)。
                Hurt(ctx, t, w.MinDamage, by + "·伤害", actingCard: carrier, deathType: UnitDeathType.Unknown, kind: DamageKind.Spell);
                hits++;
            }
            _b480Mob97AppliedTargets += hits;
            ctx.Log(by + "：`chosenAbility 10`（doDamage · truth 结构化 Mob ca10 · 固定 " + w.MinDamage + " 点 Normal，整表一次算值不掷骰）⇒ 对 " + hits + "/" + targets.Count + " 个敌方目标结算（ta10 allFiltered · enemyUnits+hero+minions+remnants · maxTargets0）；原版 `AbilityLogic__PlayAbility.c:1461-1508` → `DealMultiDamage`（casterCard=GOF97）→ `ResolveMultiDamage`；伤害口=`RuleCore.Hurt`（actingCard=GOF97，deathType=Unknown(0)，kind=Spell）；旧正文 ResolveOps 不跑");
            return hits;
        }

        /// <summary>关键词路（FireTriggerAt 的 mob）执行入口。返回 false = 不是本 owner 或闸 Unsupported（交回既有链 / 旧正文）；true = 认领（fired=实际命中目标数，Reject/无目标时 0，均不回退旧路）。</summary>
        internal static bool TryExecuteStructuredMob97Keyword(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent, out int fired)
        {
            fired = 0;
            StructuredMob97Plan plan; int owner, slot; MobEvent300Snapshot used;
            var g = Mob97EvaluateKeyword(ctx, carrier, keyword, mobEvent, out plan, out owner, out slot, out used);
            if (g == null) return false;
            string by = "结构化Mob97·" + plan.CardId + "·" + keyword;
            if (!g.Decidable)
            {
                _b480Mob97Unsupported++;
                ctx.Log(by + "：ability 闸判不了（" + g.Reason + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            _b480Mob97Executions++;
            StructuredMob97LastEventForTest = used;
            if (g.Verdict == GateVerdict.Reject)
            {
                _b480Mob97Rejected++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 触发了但不执行，旧路亦不跑");
                return true;
            }
            fired = RunStructuredMob97Row(ctx, owner, carrier, plan, used, by);
            return true;
        }

        // ==========================================================================================
        //  Editor 自检口（只读/调用同一实现；产品判断不读）
        // ==========================================================================================
        public static Mob97Snapshot[] StructuredMob97SnapshotsForTest()
        {
            var arr = new Mob97Snapshot[_structuredMob97Rows.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                var w = _structuredMob97Rows[i];
                arr[i] = new Mob97Snapshot
                {
                    CardId = w.CardId, Name = w.Name, Cost = w.Cost, CardType = w.CardType,
                    MobAbilityIndex = w.MobAbilityIndex, MobLogicIndex = w.MobLogicIndex, TriggerNumber = w.TriggerNumber, Ca = w.Ca,
                    MobAbilityCanon = w.MobAbilityCanon, MobLogicCanon = w.MobLogicCanon, RallyLogic0Canon = w.RallyLogic0Canon, RallyLogic1Canon = w.RallyLogic1Canon,
                    MinDamage = w.MinDamage, MaxDamage = w.MaxDamage, DamageType = w.DamageType, ValueOptions = w.ValueOptions,
                    TargetsAffected = w.TargetsAffected, EnemyUnits = w.EnemyUnits, IncludeHero = w.IncludeHero, IncludeMinions = w.IncludeMinions, IncludeRemnants = w.IncludeRemnants,
                };
            }
            return arr;
        }
        public static bool StructuredMob97OwnsKeywordForTest(CardDef card, string keyword) { return StructuredMob97OwnsKeyword(card, keyword); }
        public static bool StructuredMob97HandlesKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent) { return StructuredMob97HandlesKeyword(ctx, carrier, keyword, mobEvent); }
        public static GateResult StructuredMob97EvaluateKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent)
        {
            StructuredMob97Plan p; int owner, slot; MobEvent300Snapshot used;
            return Mob97EvaluateKeyword(ctx, carrier, keyword, mobEvent, out p, out owner, out slot, out used);
        }
        public static bool StructuredMob97TryExecuteKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, MobEvent300Snapshot mobEvent, out int fired)
        {
            return TryExecuteStructuredMob97Keyword(ctx, carrier, keyword, mobEvent, out fired);
        }
    }
}
