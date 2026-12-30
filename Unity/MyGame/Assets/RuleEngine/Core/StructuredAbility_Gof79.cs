// StructuredAbility_Gof79.cs — 会话485 · B485-GOF79「Beast Snagga Boy / 豢兽师小子」整卡 1 行结构化 owner（wf_rulecard v0.7.0 scaffold 起草，人工实读原版后补全）
//
// ── 范围（只此一卡、只此一 ability、只此一 logic 行；⛔ 无通配）────────────────────────────────────────────
//   row_uid  GOF79|normal|0|0 · row_status=未开工(待批)（本文件只为「实现级候选」，不是验收）
//   Goff(cardArmy20) · unit(cardType0 Minion) · Infantry(keyword5) · Rare · cost2 · melee3 / range1 / health3 / armour0 · targeted=0 · maxTargets=0 · initiative20
//   cardTraits: tide(910,1) · stomp(1240,0) · rally(10,0)（静态特性；Tide/Stomp 各自另算，不产生本行 logic）
//   卡面 EN：Tide 1. Stomp. Rally: If you control a Beast, gain +1 [Attack].
//   卡面 ZH：潮涌 1。践踏。集结：如果你控制一只野兽，获得 +1 [攻击]。
//   truth cards_truth.json → GOF79.abilities 恰 1 条，logic 恰 1 行：
//     ability[0]：trigger=0 ThisCardPlayed · 其余头字段缺省(priority0/abilityContext0/actingCriteria空/targetCriteria空/multiCountCriteria空/randomAbilityChoice0)
//       boardCriteria：playerTurn=10 Self · countOptions=0 · triggerIf=2 EqualOrHigher · referenceValue=1
//                      countCriteria：targetsAffected=10 allFiltered · friendlyUnits=1 · includeMinions=1 · keywordFilter=35 Beast（其余 33 格全 0/空）
//     logic[0]：chosenAbility=40 buffSelf · playersAffected=0 · targetCriteria={targetsAffected=20 self} · multiplier 空 · fm=0 · chance=0
//               buff：buffType=1 addStats · meleeAttackChange=1 · 其余属性/费用/valueOptions/时长/extrinsic/doNotStack/permanentBuff 全 0（=永久、可叠）
//   规范串（GtCanonAbility/GtCanonLogic，与规则卡 show GOF79 逐字一致；OwnerTruthGate.CanonExact 整卡比对）：
//     ability[0] = "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=35;targetsAffected=10;playerTurn=10;referenceValue=1;triggerIf=2"
//     logic[0]   = "buff=buffType=1;meleeAttackChange=1;chosenAbility=40;targetCriteria=targetsAffected=20"
//
// ── 原版第一权威（G=d:/2/tools/decomp_full Ghidra 伪 C；I=d:/2/tools/cpp2il/out_il2csharp 可读 C# 仅作对照；均为本次实读）──────────────
//   【何时触发：ThisCardPlayed(0)；rally 只是引擎关键词写法】
//     · G RawCardScript__OnCardPlayedWithTarget.c:20-44（锚点 A111）：thisCard==cardPlayed 才进本卡被打出支；targeted!=0 且 targetCard==null 只警告不进；
//       GOF79 targeted=0 ⇒ :43 RawCardScript.TriggerAbilities(raw,0,manager,thisCard,cardPlayed,targetCard,…)。trigger0 是全部打出牌的通用入口，无「必须带 rally trait」闸。
//     · G RawCardScript__TriggerAbilities.c:42-48（A112）：本卡带 jam(0x82) 才跳过自身 abilities；GOF79 正常无 jam ⇒ :199-232 扫 raw.cardAbilities，
//       :207-208 CanTriggerAbility(ability,0,manager,thisCard,cardPlayed,targetCard,…) 通过才 :231-232 TriggerAbility。唯一 ability 恰好被扫一次。
//     · G CardAbility__CanTriggerAbility.c:71-78,126-141（A049/A090）：trigger 不等直接 false；trigger 0/80/145/220/500 在短名单内跳过 abilityContext；
//       随后 actingCardCriteria(thisCard,actingCard,targetCard) → targetCriteria(thisCard,targetCard,targetCard) → BoardAnalysis.MeetsCriteria。
//       GOF79 acting/target 两级 criteria 缺省(全 0 ⇒ 恒真)，唯一实闸 = :136-138 的 boardCriteria。
//     · G BoardAnalysis__MeetsCriteria.c:33-52：boardCriteria/countCriteria 缺失恒真；playerTurn==10(Self) 要求 IsPlayerTurn(bm)==thisCard.isPlayer(+0x40)，
//       20(Enemy) 要求不等；本条 playerTurn=10 ⇒ 只有 GOF79 的拥有者回合成立（对方回合被迫打出/再次触发不成立）。
//       :53-93 仅 triggerIf==8(RandomChance) 且 ignoreRandom==0 且 referenceValue>0 才 GetRandomInt(0,100)；本条 triggerIf=2 不入随机支。
//       :94-148 countCriteria.targetsAffected!=0 ⇒ :101 AbilityLogic.GetTargets(manager,countCriteria,thisCard,actingCard,targetCard,checkMaxTargets=1,0) 取池；
//       triggerIf==2(EqualOrHigher) ⇒ :125-128 `iVar6 < referenceValue ⇒ return false`，即「命中个数 ≥ referenceValue」。本条 ≥1。
//       （池构造/筛选见既有 A029/A030/A033/A034/A093：ta10 friendly 侧→逐候选 FilterMethods.CheckIfMeetsCriteria；includeRemnants=0 剔残骸、
//        cardType Minion 要求 includeMinions=1、Hero 要求 includeHero=1（本条0⇒督军不入池）、friendly/enemy 由候选与 thisCard 同/异方决定；
//        G FilterMethods__CheckIfMeetsCriteria.c:304-312：keywordFilter(+0x2c)!=0 时须 RawCardScript.IsKeyword(候选raw,+0x2c)==true（excludeRace 未置）⇒ 必须是 keyword=35 Beast。
//        maxTargets=0 ⇒ :1164-1270 的裁剪/随机不执行 ⇒ 本条闸全程 RNG 0 次。）
//     · G RawCardScript__TriggerAbility.c:28-104（A113）：AbilityData.SetNewData(thisCard=cardPlayed=self,actingCard=self,targetCard,isPlayerTurn,priority,…)；
//       ability.randomAbilityChoice(+0x48)==0 ⇒ 按 ability.logic 原序逐条 AbilityLogic.PlayAbility(logic[i],bm,abilityData,trigger,0)（本卡恰 1 行）。
//     · G AbilityLogic__PlayAbility.c:131-191,257-265（A051/A052）：chanceOfHappening 0/100 不掷；multiplier(+)空/targetsAffected0 ⇒ 轮数 local_178=1；fm0 不放大；
//       possibleTargets=GetTargets(logic.targetCriteria)。G AbilityLogic__GetTargets.c:184-190：ta==0x14(20 self) ⇒ 直接 Add(thisCard) 后返回 ⇒ possibleTargets=[GOF79]，Count=1。
//   【做什么：ca40 buffSelf】
//     · G AbilityLogic__PlayAbility.c:1310-1376（case 0x28=40，本次新读）：:1337 取 logic.buffEffect 的新实例；:1343-1349 enchantingCard(+0x18)=abilityData.thisCard=GOF79，
//       originalIsPlayer(+0xa0)=thisCard.isPlayer，baseEnchantmentCard(+0x98)=abilityData.targetCard；:1350-1355 extrinsic = (abilityData+0x40!=0) ? 1 : (abilityData+0x41!=0)；
//       TriggerAbility 只在 trigger20/240 才置那两位（:34-41），本卡 trigger0 ⇒ extrinsic=false；:1358-1360 AdjustCardEffect(logic,&effect,复制abilityData,local_178 * possibleTargets.Count=1*1,bm)；
//       :1362-1366 仅 extrinsic 非零才 AlreadyContainsEffect 去重 ⇒ 本条不去重；:1369-1372 BattleManager.AddEffect(bm, thisCard=GOF79, effect, priority, checkIfCasterInPlay, thisCard, block)。
//     · G AbilityLogic__AdjustCardEffect.c:12-22（A068）：buffType==1 属数值折叠名单；首格调 NewBuffStat(logic,bm, effect.meleeAttackValueOptions(+0x4c), effect.meleeAttackChange(+0x48), …, randomValueChange(+0x70),0)。
//       G AbilityLogic__NewBuffStat.c:60-69：valueOptions(param_3)==0 ⇒ `param_4 = param_4 * param_6` 并返回；本条 = 1 × 1 = **+1**（近战攻击增量；远程/护甲/生命/费用格全 0 不动）。
//     · G BattleManager__AddEffect.c:36,129（A062）：构造 BattleAction(actionType 0xf=15 addEffect) 后 AddAutoActionToQueue —— 只入队；出队 BattleManager__ResolveAddEffect.c:28-31 才 CardScript.AddEffect(target=GOF79,effect,-1)。
//     · G CardScript__AddEffect.c:67-197 前置闸（残骸只收带 healthChange 的 addStats 等；本条目标是刚入场的自身、非残骸）；
//       :331-457（case 1/2/10）：先正序扫 activeEffects(+0x108)，找同 enchantingCard(+0x18)∧同 enchantmentCardId(+0xa4)∧同 buffType(+0x38)∧同 markOfChaosType(+0x78)∧既有 daemonHost/mutation 为0∧新 doNotStack(+0x75)==0∧
//       CardEffect.SameTimingAsEffect（G CardEffect__SameTimingAsEffect.c:11-30：五格 until* 布尔逐一相等；本条全 0 ⇒ 同刻）的既有记录 ⇒ 命中则把 meleeAttackChange(+0x48) 等 += 新值（:387-402），否则 :415-418 追加新记录；
//       随后 :419-453 healthChange!=0 才动当前生命、:454-456 armourChange!=0 才 AddArmour（本条皆0，均不动）。攻击投影 = 基础 melee3 + 在场 activeEffects 的 meleeAttackChange 合计。
//     ⇒ 语义一句话：**GOF79 被打出的那一刻，若「它自己拥有者的回合」且其场上「己方非残骸随从里至少有一只 keyword=35 Beast」，则 GOF79 永久获得 +1 近战攻击（一次性、无随机、不随时间撤销、doNotStack=0 可叠加、只加自己）。**
//
// ── 旧路现状（先查明，⛔ 不假定旧路不存在）────────────────────────────────────────────────────────────
//   · 现有结构化 owner 均不认领 GOF79：StructuredPilot 表 / StatCostBuff 波1(要求 ability 级 criteria 全空，GOF79 boardCriteria 非空) / GatedTrait R1/R2 / Rally97(GOF97) 等 grep 无 GOF79；旧路 = 卡面文本解析。
//   · 真实 RuleCore.PlayCard 的旧路实测（_tmp_view/s485_ab/Gof79/probe_old.log）：解析出 1 条 op `Verb=gain Payload="+1 attack"`，带
//     Condition="you control a beast" / ConditionKind="controlcount" / SubjectTargetsAffected=20；旧 EffectResolver.cs:14727-14745 的 controlcount 只数 owner 棋盘上存活且
//     UnitMatchesControlAlt(cu,"beast")（CreatePool.MatchesKind 按 subtype 词表 或卡名全等）的单位 ⇒ 基础正例（有友方 Beast +1 / 无 Beast +0）本来就能出近似结果。
//   · 但旧路不是 truth：它不读 playerTurn=10（对方回合仍可能加）、不读 keywordFilter=35 的原版 RawCardScript.IsKeyword/keyword 数值（走 subtype 近似）、
//     includeHero=0/includeRemnants=0 也不在其 controlcount 里（只排 !IsAlive）⇒ 本 owner 以 truth 整卡严格闸 + TruthAbilityGate/CountEval/TargetCriteriaEval + ScbApplyAddStats 收口，旧路原样保留为漂移回落。
//
// ── 形状闸（TryGetStructuredGof79Plan；任一漂移 ⇒ kit.Drift(reason) 返回 false，整条让位旧路：零执行、零计数、零随机、不改状态）──────
//   ① 白名单逐行仅 GOF79；非白名单直接 false（不触 DriftRejects）。
//   ② live truth 整卡闸 OwnerTruthGate.CanonExact(card.Id, w.Truth)：多/少 ability、多/少 logic、任一字段漂移都拒；scaffold 快照原样保留。
//   ③ truth 显式语义复核（即便 canonical 已覆盖仍逐项写明）：cardType0/name/targeted0/无 active/alt；ability trigger0 tv0 priority0 ctx0 rac0、acting/target/multi CriteriaAbsent；
//      boardCriteria playerTurn10 countOptions0 triggerIf2 ref1 + countCriteria 恰 {ta10,friendly1,includeMinions1,keywordFilter35}；logic ca40 pa0 fm0 chance0 caster0 multiplier空
//      targetCriteria 恰 {ta20}；damage/heal/handBuff/manaBuff/summon 全中性；buff 恰 {buffType1,meleeAttackChange1} 其余全 0/空（无 until*/extrinsic/extrinsicVariable/doNotStack/permanentBuff/...）。
//   ④ 运行期投影逐格（以 cards_engine/truth 为准；本机实测值见 _tmp_view/s485_ab/Gof79/probe_runtime.log）：
//      · CardDef：CardType0 / IsUnit / Cost2 / Name="Beast Snagga Boy" / Targeted0。
//      · TriggerAbilityIndices 整列恰 1 行：Ab0 Lg0 Trigger0 TriggerValue0 Ca40 Pa0。
//        （⚠️ 坑15：普通卡运行期行 Ta/Fm/Mult 恒 -1、是 mapper 不填的哨兵，不是语义；本条 ta/multiplier 一律取 truth DTO，故不拿它们当闸。）
//      · AbilityTargetCriteriaAt(0,0) 36 格：TargetsAffected20 · PlayerTurn=-1(Unknown) · 其余 34 格全 0、两数组空；且 (0,1) 不存在。
//      · Conditions 恰 1 行且 TryGetCondition(0,-1,"count") 命中：Ability0 Logic-1 Role="count" Condition0 Exclude=false CountOption0 StatOption2 ReferenceValue1；
//        MultiplierSet/MultiSet/AvailSet/ChoiceSet 全 null；CountSet 36 格 = {PlayerTurn10,TargetsAffected10,FriendlyUnits1,IncludeMinions1,KeywordFilter35} 其余全 0、两数组空。
//      · AbilityTargetConditionAt(0,0) 中性(null 或 cond0/ex0)；AbilityDamageAt(0,0) 中性(null 或 Min/Max/ValueOptions/Type 全0)。
//      · CardDatabase.AbilityBuffsOf(card) 恰 1 行：Ab0 Lg0 IsHandBuff=false BuffType1 MeleeAttackChange1 MeleeAttackValueOptions0 · range/armour/health/cost/random 增量与 valueOptions 全0 ·
//        trait/traitValue/newRace 0 · PermanentBuff/DoNotStack/MarkOfChaosType/DaemonHostType/MutationType 0 · Extrinsic/ExtrinsicVariable 0 · 五个 until* 0 · EnchantmentId 空/PathId0。
//        （PlayersAffected/LimitedUses/NumberOfUses/Criteria 是 at=handBuff 行专用哨兵，AddEffect addStats 臂不读 ⇒ 不入闸。）
//      ⚠️ 闸只读不写；Drift 只在白名单卡形状/投影不符时记账；非白名单卡/运行时无 ctx 不触计数。
//
// ── 落状态（唯一原语复用，不另造公式）──────────────────────────────────────────────────────────────
//   · 物理落点 = 既有 B03 波1 `ScbApplyAddStats(ctx, carrier, Gof79ApplyRow{Melee=1}, fold:1, by)`（StructuredAbility_StatCostBuff.cs:372-407；不复制不修改）：
//     AddStatMod("attack", +1, source:null, extrinsic:false, buffType:1) + RecomputeCurrentAttackTypeOf。Permanent 由不建 TempBuff/不设时限自然成立（与 Scb 家族同模型；原版同源合并成一条记录 ↔ 本引擎多条 StatMod 求和，终值等价）。
//   · 闸求值 = 既有 `TruthAbilityGate.Evaluate(ctx, carrier, plan.Ability, trig)`（唯一 boardCriteria 评估层）：TriggerNumber0 · Keyword="rally" · OwnerSeat/Slot 实测 · ActingCard=carrier（原版 thisCard=actingCard=cardPlayed）· TargetCard=chosen。
//     → CountEval.MeetsBoardCriteria → TargetCriteriaEval.Matches（keywordFilter35 走 CardDef.KeywordId==35 的原版 IsKeyword 口径）+ ConditionEval。RNG 0 次（triggerIf=2；无 maxTargets 裁剪）。
//   · 三态：Pass ⇒ RunRow（executions+1；ScbApplyAddStats 成功 applied+1/fired=1）；Reject ⇒ **本 owner 仍认领**（executions+1, declined+1, fired=0；旧 ResolveOps 不跑 ⇒ 不双发、旧近似不补跑）；
//     Unsupported/无归属座位 ⇒ 本 owner 不认领（false，旧路接手；与 GatedTrait R1 同口径）。形状/投影漂移 ⇒ false（旧路接手）。
//
// ── 接线（热改既有文件仅 2 个，均最小追加；行号为改前/改后位置）────────────────────────────────────────
//   · `Core/RuleCore.cs:12882`（FireTriggerAt「没正文=不触发」早闸内的 structured owner OR 链）行尾追加 ` || StructuredGof79HandlesKeyword(ctx, u, keyword, chosen)`；
//     同文件 `:12981`（structuredPilotOwned OR 链，`StructuredRally97OwnsKeyword(u.Card, keyword)` 之后）追加同一调用。
//     为真 ⇒ structuredPilotOwned=true ⇒ 泵点 FireTriggerDeferred 只走 ExecuteStructuredPilotKeyword，旧 ResolveOps/ResolveEffect 不跑；为假（非本卡/非 rally/漂移/闸不可判定）⇒ 原样落旧路。
//   · `Core/StructuredAbilityPilot.cs:306`（ExecuteStructuredPilotKeyword 的 `if (carrier == null) return 0;` 之后、Rally97 之前）插入 3 行（注释 + `int gof79Fired;` + `if (TryExecuteStructuredGof79Keyword(ctx, carrier, keyword, chosen, out gof79Fired)) return gof79Fired;`）。
//   · 数值触发口 ExecuteStructuredPilotTrigger 不插行：本卡自然入口只有 PlayCard:4221 `FireTriggerOnBoard(ctx, unit, KeywordTable.Rally, chosen)` → keyword "rally"；
//     同拍 DispatchCardAbilityRows(card,trigger0) 的 B116 行判定对 ca40 属 B6（真效果种类由正文/关键词路负责）⇒ 不再派，零重复。
//   · 本文件由 `wf_rulecard.py v0.7.0 scaffold GOF79 --owner Gof79` 草稿扩写而来：保留其 tag/cardId/Row/Plan/快照表/kit/计数名/ForTest 入口；手写运行期闸、truth 显式复核、三态执行体、seat/gate helpers。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string Gof79Tag = "B485Gof79";
        internal const string Gof79CardId = "GOF79";
        const int Gof79TriggerNumber = 0;
        const int Gof79CaBuffSelf = 40;
        const int Gof79TaSelf = 20;

        sealed class StructuredGof79Row
        {
            public string CardId, Name, KeywordChannel;
            public int Cost, CardType, TriggerNumber, Ca, Ta, Melee;
            public int BoardPlayerTurn, BoardTriggerIf, BoardReferenceValue;
            public int CountTargetsAffected, CountFriendlyUnits, CountIncludeMinions, CountKeywordFilter;
            public OwnerTruthRowSpec[] Truth;
        }

        sealed class StructuredGof79Plan
        {
            public StructuredGof79Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
        }

        /// <summary>Editor 只读快照（DATA 断言用；不参与规则）。</summary>
        public sealed class Gof79Snapshot
        {
            public string CardId, Name, KeywordChannel, TruthAbilityCanon, TruthLogicCanon;
            public int Cost, CardType, TriggerNumber, Ca, Ta, Melee;
            public int BoardPlayerTurn, BoardTriggerIf, BoardReferenceValue;
            public int CountTargetsAffected, CountFriendlyUnits, CountIncludeMinions, CountKeywordFilter;
        }

        // 审计快照：wf_rulecard.py v0.7.0 scaffold 从 live truth 生成（GtCanonAbility/GtCanonLogic，与规则卡 canon 行同源）。⛔ 别手改 canon 字面量。
        static readonly StructuredGof79Row[] _structuredGof79Rows =
        {
            new StructuredGof79Row
            {
                CardId = Gof79CardId, Name = "Beast Snagga Boy", KeywordChannel = KeywordTable.Rally,
                Cost = 2, CardType = 0, TriggerNumber = Gof79TriggerNumber, Ca = Gof79CaBuffSelf, Ta = Gof79TaSelf, Melee = 1,
                BoardPlayerTurn = 10, BoardTriggerIf = 2, BoardReferenceValue = 1,
                CountTargetsAffected = 10, CountFriendlyUnits = 1, CountIncludeMinions = 1, CountKeywordFilter = 35,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=35;targetsAffected=10;playerTurn=10;referenceValue=1;triggerIf=2", "buff=buffType=1;meleeAttackChange=1;chosenAbility=40;targetCriteria=targetsAffected=20"),
                },
            },
        };

        // 落状态只复用 B03 波1 的 ScbApplyAddStats（它只读 Row.Melee/Ranged/Armour/Health 四格；其余字段此处无意义）。
        static readonly StructuredStatCostBuffRow Gof79ApplyRow = new StructuredStatCostBuffRow
        {
            CardId = Gof79CardId, Ca = Gof79CaBuffSelf, Pa = 0, Ta = Gof79TaSelf, Melee = 1, Ranged = 0, Armour = 0, Health = 0,
        };

        static readonly OwnerAuditKit _gof79Kit = new OwnerAuditKit(Gof79Tag, Gof79CardId, "executions", "applied", "declined");

        /// <summary>诊断读数：本 owner 在形状+关键词成立且闸可判定后认领并进入执行体的次数（Pass 与 Reject 都 +1；只增；Reset 仅供断言）。</summary>
        public static int StructuredGof79ExecutionsForTest { get { return _gof79Kit.Get("executions"); } }
        /// <summary>诊断读数：ScbApplyAddStats 真正把 +1 近战落到载体并改变状态的次数。</summary>
        public static int StructuredGof79AppliedForTest { get { return _gof79Kit.Get("applied"); } }
        /// <summary>诊断读数：已认领但按原版合法地不产生属性变化（boardCriteria Reject 或目标不可施加）的次数。</summary>
        public static int StructuredGof79DeclinedForTest { get { return _gof79Kit.Get("declined"); } }
        /// <summary>诊断读数：白名单卡命中但 truth/运行期投影漂移被拒（整条回落旧路）的累计次数。</summary>
        public static int StructuredGof79DriftRejectsForTest { get { return _gof79Kit.DriftRejects; } }

        /// <summary>清零全部计数与漂移记账（仅供 Editor 断言；不参与游戏逻辑）。</summary>
        public static void ResetStructuredGof79ForTest() { _gof79Kit.Reset(); }

        public static int StructuredGof79CountForTest { get { return _structuredGof79Rows.Length; } }
        public static string[] StructuredGof79IdsForTest()
        {
            var ids = new string[_structuredGof79Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredGof79Rows[i].CardId;
            return ids;
        }
        public static Gof79Snapshot[] StructuredGof79SnapshotsForTest()
        {
            var a = new Gof79Snapshot[_structuredGof79Rows.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var w = _structuredGof79Rows[i];
                a[i] = new Gof79Snapshot
                {
                    CardId = w.CardId, Name = w.Name, KeywordChannel = w.KeywordChannel, TruthAbilityCanon = w.Truth[0].AbilityCanon, TruthLogicCanon = w.Truth[0].LogicCanon,
                    Cost = w.Cost, CardType = w.CardType, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.Ta, Melee = w.Melee,
                    BoardPlayerTurn = w.BoardPlayerTurn, BoardTriggerIf = w.BoardTriggerIf, BoardReferenceValue = w.BoardReferenceValue,
                    CountTargetsAffected = w.CountTargetsAffected, CountFriendlyUnits = w.CountFriendlyUnits, CountIncludeMinions = w.CountIncludeMinions, CountKeywordFilter = w.CountKeywordFilter,
                };
            }
            return a;
        }

        static StructuredGof79Row FindStructuredGof79Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredGof79Rows.Length; i++)
                if (string.Equals(_structuredGof79Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredGof79Rows[i];
            return null;
        }

        static bool Gof79KeywordMatches(string keyword)
        {
            if (string.IsNullOrEmpty(keyword) || !string.Equals(keyword, KeywordTable.Rally, StringComparison.OrdinalIgnoreCase)) return false;
            string req = TriggerNameOfKeyword(keyword), rowName;
            return req != null && CardDef.TryAbilityTriggerNameOfNumber(Gof79TriggerNumber, out rowName) && string.Equals(req, rowName, StringComparison.OrdinalIgnoreCase);
        }

        // ==========================================================================================
        //  truth 形状显式复核（canonical 闸之外再逐项写明语义；全部只读 DTO）
        // ==========================================================================================
        /// <summary>CriteriaDto 36 格：仅允许 targetsAffected/friendlyUnits/includeMinions/keywordFilter 四格取给定值；其余全 0/空（含 board-only 标量与嵌套 countCriteria 缺席）。</summary>
        static bool Gof79TruthCriteriaExact(CardAbilitiesTruth.CriteriaDto d, int ta, int friendly, int minions, int keyword)
        {
            if (d == null) return false;
            if (d.targetsAffected != ta || d.friendlyUnits != friendly || d.includeMinions != minions || d.keywordFilter != keyword) return false;
            if (d.enemyUnits != 0 || d.includeHero != 0 || d.includeSpells != 0 || d.includeWhispers != 0 || d.includeWeapons != 0 || d.includeRemnants != 0 || d.includeHeroParts != 0 || d.includeSelf != 0) return false;
            if (d.excludeNotSelf != 0 || d.excludeSimilarCards != 0 || d.excludeTargetted != 0 || d.excludeFriendlyHero != 0 || d.excludeEnemyHero != 0) return false;
            if (d.chosenArmy != 0 || d.armyFilter != 0 || d.excludeRace != 0 || d.traitsFilter != 0) return false;
            if (d.conditionsFilter != 0 || d.excludeTrait != 0 || d.excludeCondition != 0) return false;
            if (d.maxTargets != 0 || d.targetSelectMethod != 0) return false;
            if (d.attackFilter != 0 || d.attackFilterOption != 0 || d.currentHealthFilter != 0 || d.currentHealthFilterOption != 0) return false;
            if (d.manaCostFilter != 0 || d.manaCostFilterOption != 0 || d.rarityFilter != 0 || d.rarityFilterOption != 0) return false;
            if (d.spellType != 0 || d.selectFromChooseResolution != 0) return false;
            if (d.filterSpecificCards != null && d.filterSpecificCards.Length > 0) return false;
            if (d.excludeEnchantments != null && d.excludeEnchantments.Length > 0) return false;
            if (d.playerTurn != 0 || d.countOptions != 0 || d.triggerIf != 0 || d.referenceValue != 0) return false;
            if (d.countCriteria != null && !TruthCriteriaAbsent(d.countCriteria.ToCriteriaDto())) return false;
            return true;
        }

        static bool Gof79TruthBoardExact(CardAbilitiesTruth.CriteriaDto bc, StructuredGof79Row w)
        {
            if (bc == null) return false;
            if (bc.playerTurn != w.BoardPlayerTurn || bc.countOptions != 0 || bc.triggerIf != w.BoardTriggerIf || bc.referenceValue != w.BoardReferenceValue) return false;
            if (bc.countCriteria == null) return false;
            return Gof79TruthCriteriaExact(bc.countCriteria.ToCriteriaDto(), w.CountTargetsAffected, w.CountFriendlyUnits, w.CountIncludeMinions, w.CountKeywordFilter);
        }

        /// <summary>⚠️ 坑16：Unity JsonUtility 把缺席的嵌套 [Serializable] 对象物化成非 null 全 0 实例（truth GOF79 的 activeAbility/alternativeAbility 即如此）⇒ ⛔ 不用 != null 判存在；全 0/空视同缺席，真非零才拒。</summary>
        static bool Gof79TruthOptionalAbilityAbsent(CardAbilitiesTruth.ActiveAbilityDto a)
        {
            if (a == null) return true;
            if (a.manaCost != 0 || a.plasmaCost != 0 || a.psychicCost != 0 || a.targeted != 0 || a.playAnim != 0 || a.needsLoading != 0) return false;
            if (a.targetCriteria != null && !PilotTruthCriteriaNeutral(a.targetCriteria)) return false;
            if (a.logic != null && a.logic.Length > 0) return false;
            return true;
        }

        /// <summary>logic.buff 恰为 addStats(buffType1) 固定近战 +1、永久、无 extrinsic/doNotStack/permanentBuff/valueOptions/附魔。</summary>
        static bool Gof79TruthBuffExact(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            if (b.buffType != 1 || b.meleeAttackChange != 1 || b.meleeAttackValueOptions != 0) return false;
            if (b.rangeAttackChange != 0 || b.rangeAttackValueOptions != 0 || b.armourChange != 0 || b.armourValueOptions != 0
                || b.healthChange != 0 || b.healthValueOptions != 0 || b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return false;
            if (b.trait != 0 || b.traitValue != 0 || b.newRace != 0) return false;
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return false;
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return false;
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return false;
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return false;
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return false;
            return true;
        }

        // ==========================================================================================
        //  运行期投影闸（cards_engine 投影逐格；全部只读 CardDef/CardDatabase）
        // ==========================================================================================
        static bool Gof79RuntimeSelfCriteriaOk(CardDef.CountSetSpec s)
        {
            if (s == null) return false;
            if (s.TargetsAffected != Gof79TaSelf) return false;
            if (s.PlayerTurn != CardDef.CountSetSpec.Unknown) return false;   // 普通行 targetsAffected 行的 playerTurn 哨兵 -1（cards_engine 投影实测）
            if (s.ChosenArmy != 0 || s.ArmyFilter != 0 || s.KeywordFilter != 0 || s.TraitsFilter != 0) return false;
            if (s.MaxTargets != 0 || s.TargetSelectMethod != 0) return false;
            if (s.AttackFilter != 0 || s.AttackFilterOption != 0 || s.CurrentHealthFilter != 0 || s.CurrentHealthFilterOption != 0) return false;
            if (s.ManaCostFilter != 0 || s.ManaCostFilterOption != 0 || s.RarityFilter != 0 || s.RarityFilterOption != 0) return false;
            if (s.SpellType != 0) return false;
            if (s.FriendlyUnits != 0 || s.EnemyUnits != 0 || s.IncludeHero != 0 || s.IncludeMinions != 0 || s.IncludeSpells != 0 || s.IncludeWhispers != 0 || s.IncludeWeapons != 0 || s.IncludeRemnants != 0 || s.IncludeHeroParts != 0 || s.IncludeSelf != 0) return false;
            if (s.ExcludeNotSelf != 0 || s.ExcludeSimilarCards != 0 || s.ExcludeTargetted != 0 || s.ExcludeFriendlyHero != 0 || s.ExcludeEnemyHero != 0) return false;
            if (s.ExcludeRace != 0 || s.ExcludeTrait != 0 || s.SelectFromChooseResolution != 0) return false;
            if (s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) return false;
            if (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0) return false;
            return true;
        }

        static bool Gof79RuntimeCountSetOk(CardDef.CountSetSpec s)
        {
            if (s == null) return false;
            if (s.PlayerTurn != 10 || s.TargetsAffected != 10 || s.FriendlyUnits != 1 || s.IncludeMinions != 1 || s.KeywordFilter != 35) return false;
            if (s.ChosenArmy != 0 || s.ArmyFilter != 0 || s.TraitsFilter != 0) return false;
            if (s.MaxTargets != 0 || s.TargetSelectMethod != 0) return false;
            if (s.AttackFilter != 0 || s.AttackFilterOption != 0 || s.CurrentHealthFilter != 0 || s.CurrentHealthFilterOption != 0) return false;
            if (s.ManaCostFilter != 0 || s.ManaCostFilterOption != 0 || s.RarityFilter != 0 || s.RarityFilterOption != 0) return false;
            if (s.SpellType != 0) return false;
            if (s.EnemyUnits != 0 || s.IncludeHero != 0 || s.IncludeSpells != 0 || s.IncludeWhispers != 0 || s.IncludeWeapons != 0 || s.IncludeRemnants != 0 || s.IncludeHeroParts != 0 || s.IncludeSelf != 0) return false;
            if (s.ExcludeNotSelf != 0 || s.ExcludeSimilarCards != 0 || s.ExcludeTargetted != 0 || s.ExcludeFriendlyHero != 0 || s.ExcludeEnemyHero != 0) return false;
            if (s.ExcludeRace != 0 || s.ExcludeTrait != 0 || s.SelectFromChooseResolution != 0) return false;
            if (s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) return false;
            if (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0) return false;
            return true;
        }

        /// <summary>运行期 abilityBuffs 唯一行 = truth buff{type1 addStats melee+1, 永久}。at=buffEffect 行不读 handBuff 专用的 PlayersAffected/LimitedUses/NumberOfUses/Criteria（未入闸）。</summary>
        static bool Gof79RuntimeBuffRowOk(CardDatabase.AbilityBuffSpec b)
        {
            if (b == null) return false;
            if (b.Ab != 0 || b.Lg != 0 || b.IsHandBuff) return false;
            if (b.BuffType != 1 || b.MeleeAttackChange != 1 || b.MeleeAttackValueOptions != 0) return false;
            if (b.Trait != 0 || b.TraitValue != 0 || b.NewRace != 0) return false;
            if (b.RangeAttackChange != 0 || b.RangeAttackValueOptions != 0 || b.ArmourChange != 0 || b.ArmourValueOptions != 0
                || b.HealthChange != 0 || b.HealthValueOptions != 0 || b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        /// <summary>运行期闸：返回 null = 逐格吻合；非 null = 漂移原因（只读，不抛）。</summary>
        static string Gof79RuntimeProjectionDrift(CardDef card, StructuredGof79Row w)
        {
            if (card.CardType != w.CardType || !card.IsUnit || card.Cost != w.Cost || card.Targeted != 0 || !string.Equals(card.Name, w.Name, StringComparison.Ordinal))
                return "runtime 卡面字段漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " cost=" + card.Cost + " targeted=" + card.Targeted + " name=" + (card.Name ?? "null");
            var all = card.TriggerAbilityIndices;
            if (all == null || all.Length != 1) return "runtime triggerAbilityIndices 行数≠1（" + (all == null ? "null" : all.Length.ToString()) + "）";
            var row = all[0];
            if (row == null || row.Ab != 0 || row.Lg != 0 || row.Trigger != w.TriggerNumber || row.TriggerValue != 0 || row.Ca != w.Ca || row.Pa != 0)
                return "runtime triggerAbilityIndices[0] 漂移 ab=" + (row == null ? "?" : row.Ab.ToString()) + " lg=" + (row == null ? "?" : row.Lg.ToString()) + " trig=" + (row == null ? "?" : row.Trigger.ToString()) + " tv=" + (row == null ? "?" : row.TriggerValue.ToString()) + " ca=" + (row == null ? "?" : row.Ca.ToString()) + " pa=" + (row == null ? "?" : row.Pa.ToString());
            if (!Gof79RuntimeSelfCriteriaOk(card.AbilityTargetCriteriaAt(0, 0))) return "runtime abilityTargetCriteria(0,0) 36 格不是 {ta20, playerTurn=-1, 其余0}";
            if (card.AbilityTargetCriteriaAt(0, 1) != null) return "runtime abilityTargetCriteria(0,1) 多出一行";
            var conds = card.Conditions;
            if (conds == null || conds.Count != 1) return "runtime unitConditions 行数≠1（" + (conds == null ? "null" : conds.Count.ToString()) + "）";
            CardDef.ConditionSpec cs;
            if (!card.TryGetCondition(0, -1, "count", out cs) || cs == null) return "runtime unitConditions 缺 (ab0,lg-1,count) 行";
            if (cs.Ability != 0 || cs.Logic != -1 || !string.Equals(cs.Role, "count", StringComparison.Ordinal) || cs.Condition != 0 || cs.Exclude
                || cs.CountOption != 0 || cs.StatOption != w.BoardTriggerIf || cs.ReferenceValue != w.BoardReferenceValue)
                return "runtime count 条件头漂移 ab=" + cs.Ability + " lg=" + cs.Logic + " role=" + (cs.Role ?? "null") + " cond=" + cs.Condition + " ex=" + cs.Exclude + " opt=" + cs.CountOption + " op=" + cs.StatOption + " ref=" + cs.ReferenceValue;
            if (cs.MultiplierSet != null || cs.MultiSet != null || cs.AvailSet != null || cs.ChoiceSet != null) return "runtime count 条件夹带 mult/multi/avail/choice 集合";
            if (!Gof79RuntimeCountSetOk(cs.CountSet)) return "runtime unitConditions.count.countSet 与 truth countCriteria 不一致";
            var tc0 = card.AbilityTargetConditionAt(0, 0);
            if (tc0 != null && (tc0.Condition != 0 || tc0.Exclude)) return "runtime abilityTargetCondition(0,0) 非中性";
            var rd = card.AbilityDamageAt(0, 0);
            if (rd != null && (rd.Min != 0 || rd.Max != 0 || rd.ValueOptions != 0 || rd.Type != 0))
                return "runtime abilityDamage(0,0) 非中性 min=" + rd.Min + " max=" + rd.Max + " opt=" + rd.ValueOptions + " type=" + rd.Type;
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 1) return "runtime abilityBuffs 行数≠1（" + (buffs == null ? "null" : buffs.Count.ToString()) + "）";
            if (!Gof79RuntimeBuffRowOk(buffs[0])) return "runtime abilityBuffs[0] 与 truth buff{buffType1, meleeAttackChange1, 永久/无旗标} 不一致";
            return null;
        }

        /// <summary>
        /// 严格形状闸：白名单 id → live truth 整卡 OwnerTruthGate.CanonExact → truth 显式复核 → 运行期投影逐格。任一漂移 ⇒ kit.Drift（整条回落旧路、不触执行计数）。
        /// 非白名单 / card==null ⇒ 直接 false（不记 DriftRejects）。只读；不掷随机、不改状态。
        /// </summary>
        static bool TryGetStructuredGof79Plan(CardDef card, out StructuredGof79Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredGof79Row(card.Id);
            if (w == null) return false;
            string why;
            if (!OwnerTruthGate.CanonExact(card.Id, w.Truth, out why)) { return _gof79Kit.Drift(why); }
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { return _gof79Kit.Drift("truth 缺卡"); }
            if (tc.cardType != w.CardType) return _gof79Kit.Drift("truth cardType=" + tc.cardType + "≠0(Minion)");
            if (!string.Equals(tc.name, w.Name, StringComparison.Ordinal)) return _gof79Kit.Drift("truth name=" + (tc.name ?? "null"));
            if (tc.targeted != 0 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.maxTargets != 0)
                return _gof79Kit.Drift("truth 卡级字段漂移 targeted=" + tc.targeted + " hasActive=" + tc.hasActiveAbility + " hasAlt=" + tc.hasAlternativeAbility + " maxTargets=" + tc.maxTargets);
            if (!Gof79TruthOptionalAbilityAbsent(tc.activeAbility) || !Gof79TruthOptionalAbilityAbsent(tc.alternativeAbility)) return _gof79Kit.Drift("truth 出现非空 active/alternative ability 对象");
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return _gof79Kit.Drift("truth abilities 条数≠1");
            var ab = abils[0];
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                return _gof79Kit.Drift("truth ability 头漂移 trigger=" + ab.trigger + " tv=" + ab.triggerValue + " priority=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice);
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
                return _gof79Kit.Drift("truth ability 级 acting/target/multi criteria 非空");
            if (!Gof79TruthBoardExact(ab.boardCriteria, w)) return _gof79Kit.Drift("truth boardCriteria 非 {playerTurn10, countOptions0, triggerIf2, ref1, count:{ta10,friendly1,includeMinions1,keywordFilter35}}");
            if (ab.logic == null || ab.logic.Length != 1 || ab.logic[0] == null) return _gof79Kit.Drift("truth abilities[0].logic 条数≠1");
            var lg = ab.logic[0];
            if (lg.chosenAbility != w.Ca) return _gof79Kit.Drift("truth logic.chosenAbility=" + lg.chosenAbility + "≠40");
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
                return _gof79Kit.Drift("truth logic pa/fm/chance/caster 非0 pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay);
            if (!TruthCriteriaAbsent(lg.multiplier)) return _gof79Kit.Drift("truth logic.multiplier 非空（出现动态轮数）");
            if (!Gof79TruthCriteriaExact(lg.targetCriteria, w.Ta, 0, 0, 0)) return _gof79Kit.Drift("truth logic.targetCriteria 非恰 {ta20 self}");
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
                return _gof79Kit.Drift("truth logic 夹带 damage/heal/handBuff/manaBuff/summon 兄弟载荷");
            if (!Gof79TruthBuffExact(lg.buff)) return _gof79Kit.Drift("truth logic.buff 非 {buffType1 addStats meleeAttackChange1 固定/永久/无旗标}");
            string rd = Gof79RuntimeProjectionDrift(card, w);
            if (rd != null) return _gof79Kit.Drift(rd);
            plan = new StructuredGof79Plan { Row = w, Truth = tc, Ability = ab, Logic = lg, CardId = card.Id };
            return true;
        }

        /// <summary>只读所有权探针（仅供断言/漂移矩阵）：白名单 + live truth 整卡闸 + 显式复核 + 运行期投影；不读局面、不触执行计数（漂移会计 DriftRejects）。</summary>
        public static bool StructuredGof79OwnsForTest(CardDef card)
        {
            StructuredGof79Plan plan;
            return TryGetStructuredGof79Plan(card, out plan);
        }

        // ==========================================================================================
        //  闸评估 + 执行体（TruthAbilityGate 唯一判定；ScbApplyAddStats 唯一落状态）
        // ==========================================================================================
        static bool Gof79ResolveSeat(BattleContext ctx, UnitState carrier, out int owner, out int slot)
        {
            owner = -1; slot = -1;
            if (ctx == null || carrier == null) return false;
            int o, s;
            if (FindUnit(ctx, carrier, out o, out s)) { owner = o; slot = s; return true; }
            if (carrier.OwnerSeat >= 0) { owner = carrier.OwnerSeat; slot = -1; return true; }
            return false;
        }

        /// <summary>null = 非白名单/非 rally 通道/形状或投影漂移/无归属座位；否则 = TruthAbilityGate 三态结果（Pass/Reject/Unsupported）。只读。</summary>
        static GateResult Gof79EvaluateKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out StructuredGof79Plan plan, out int owner, out int slot)
        {
            plan = null; owner = -1; slot = -1;
            if (ctx == null || carrier == null || carrier.Card == null) return null;
            if (!Gof79KeywordMatches(keyword)) return null;
            if (!TryGetStructuredGof79Plan(carrier.Card, out plan)) return null;
            if (!Gof79ResolveSeat(ctx, carrier, out owner, out slot)) return null;
            var trig = new TruthAbilityTriggerContext
            {
                TriggerNumber = Gof79TriggerNumber, Keyword = keyword, OwnerSeat = owner, Slot = slot,
                ActingCard = carrier, TargetCard = chosen,
            };
            return TruthAbilityGate.Evaluate(ctx, carrier, plan.Ability, trig);
        }

        /// <summary>
        /// FireTriggerAt 的运行时所有权谓词（早闸 + structuredPilotOwned 共用）：白名单/rally/整卡+运行期形状成立且闸可判定（Pass 或 Reject）⇒ true。
        /// Reject 仍 true：本 owner 认领并由执行体返回 0，旧 ResolveOps 不得再跑；Unsupported/漂移/非本卡 ⇒ false（旧路照旧）。
        /// </summary>
        internal static bool StructuredGof79HandlesKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            StructuredGof79Plan plan; int owner, slot;
            var g = Gof79EvaluateKeyword(ctx, carrier, keyword, chosen, out plan, out owner, out slot);
            return g != null && g.Decidable;
        }

        /// <summary>仅供自检：与生产同一谓词。</summary>
        public static bool StructuredGof79HandlesKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            return StructuredGof79HandlesKeyword(ctx, carrier, keyword, chosen);
        }

        static int RunStructuredGof79(BattleContext ctx, int owner, UnitState carrier, StructuredGof79Plan plan, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || plan.Logic == null || carrier == null) return 0;
            // fold = local_178(1) × possibleTargets.Count(1) = 1；ScbApplyAddStats 只对存活目标加 attack StatMod + RecomputeCurrentAttackTypeOf。
            bool ok = ScbApplyAddStats(ctx, carrier, Gof79ApplyRow, 1, by);
            int hit = ok ? 1 : 0;
            ctx.Log(by + "：[GOF79|normal|0|0] chosenAbility 40 buffSelf · ta20 self ⇒ 自身 addStats(buffType1) 近战 " + (hit > 0 ? "+1（" + carrier.Name + " 当前近战 " + carrier.Attack + "；永久，无 until* 旗标）" : "0（目标不可施加：已死/残骸/无增量）")
                + "；原版 `AbilityLogic__PlayAbility.c:1310-1376` ca40 → `AdjustCardEffect.c:19-22` → `NewBuffStat.c:60-69` ×1 → `BattleManager__AddEffect.c:36,129` → `CardScript__AddEffect.c:331-457` case1；闸 Pass 读数 [" + (plan.Row != null ? plan.Row.CardId : "?") + "]");
            return hit;
        }

        /// <summary>
        /// 关键词路（FireTriggerAt 的 rally）执行入口。false = 非本卡/非 rally/形状或投影漂移/闸 Unsupported（旧路原样接手）；
        /// true = 认领：Pass ⇒ fired=ScbApplyAddStats 返回真(1/0)；Reject ⇒ fired=0 且旧路不补跑。
        /// </summary>
        internal static bool TryExecuteStructuredGof79Keyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            StructuredGof79Plan plan; int owner, slot;
            var g = Gof79EvaluateKeyword(ctx, carrier, keyword, chosen, out plan, out owner, out slot);
            if (g == null) return false;
            string by = "结构化Gof79·" + plan.CardId + "·" + keyword;
            if (!g.Decidable)
            {
                ctx.Log(by + "：ability 闸判不了（" + g.Reason + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            _gof79Kit.Inc("executions");
            if (g.Verdict == GateVerdict.Reject)
            {
                _gof79Kit.Inc("declined");
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 触发了但不执行（addStats 0），旧路亦不跑");
                return true;
            }
            int hit = RunStructuredGof79(ctx, owner, carrier, plan, by);
            if (hit > 0) { _gof79Kit.Inc("applied", hit); fired = hit; }
            else _gof79Kit.Inc("declined");
            return true;
        }

        /// <summary>仅供自检：直接调同一 TryExecuteStructuredGof79Keyword（绕开既有泵点，单独验三态/计数）。⛔ 生产侧别调。</summary>
        public static bool StructuredGof79TryExecuteKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            return TryExecuteStructuredGof79Keyword(ctx, carrier, keyword, chosen, out fired);
        }
    }
}
