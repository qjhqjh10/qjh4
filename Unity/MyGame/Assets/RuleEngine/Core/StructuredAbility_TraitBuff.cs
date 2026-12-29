// StructuredAbility_TraitBuff.cs — 会话 476 · B04「特性/特殊增益族」W2：buffType 3 addTrait（加特性/关键词/属性词条）
//
// 🆕 会话 477 续波 W7（同一 owner · 本文件尾部「会话477 · B04 W2 同 owner 续波 W7」段）：
//   在 W2 41 行之外，新增 `_structuredTraitAuraRows` **7 行 / 7 卡**：BL18 · DA27 · SW25 · UM106 · SAU67 · UM107（trigger240 WhileInPlayVariable）+ UM93（trigger20 WhileInPlay）。
//   它们都是「ca30 单 logic buffType3 纯 trait」的 WhileInPlay 常驻光环：运行期必为 extrinsic，由 `StructuredTraitBuffReconcileAura(ctx)`（唯一写点，Auras.RecomposeCore ②·c：
//   在旧 Aura ③ 迭代之前，全量 Recompose 与 numericOnly 窄口都经此处）按当前棋盘做「每源每目标一条 TraitEffectRecord{Extrinsic=true, StructuredW2=true, StructuredAuraKey=…}」的幂等差量对账；
//   撤销时 `UnitState.RemoveTraitEffect` 对 W7 记录只减它自己那份 `_keywords`。旧正文 AuraSpecs / 旧 Oath 布尔授予层对 owned 来源 continue 让路（⛔ 不双跑）；truth 漂移 ⇒ 旧层照旧。
//   ⛔ 下方 W2 的 41 行原表、形状闸、三入口、TempBuff 到期/TbApplyTrait 行为与 `StructuredTraitBuffExecutionsForTest` 计数口径全部保持原样（W7 只是真正新增记录时同族累加该计数）；新断言入口 `Editor/B477_TraitAura_Assert.cs`。
//
// 范围（只读筛选 d:/4/_tmp_view/s476_battle/b04trait/{dump.py,classify.py,table.py,traits_map.py,channels.py}）：
//   台账 ability_rows_v50.tsv 的 batch_id=B04_trait_special_buff 共 328 行，其中 buffType 3 231 行；G-clean 51 行里
//   **整张卡 = 单 ability = 单 logic、无 ability 闸门/概率/fm/multiplier/外族载荷，buff 原始字段只有
//   `trait[,traitValue]` 加可选一个计时位** 的同形行共 **44 行**（永久 32 + 限时 12；roadmap §4.4/§五 W2）。
//   本文件逐行读 truth 后接管 **41 行 / 41 卡**：
//     A. 战术正文路（Tactic=true · trigger 0 ThisCardPlayed · ca30 · 无载体 UnitState）23 行：
//        永久 16：ASH42 Dance of Death(点定：Shuriken 2) · ASH37 Webway Incursion(点定：Stealth) · AM41 Move! Move! Move!(己方 Infantry：Flank) ·
//                 SW39 Canis Helix(点定：Pack) · SW50 Hordeslayer(敌方全部随从：Hunt Mark 1) · TAU39 Kauyon Tactics(敌方全部随从：Markerlight 2) ·
//                 TAU50 Priority Target(点定：Markerlight 2) · TAU53 Fortified Positions(己方 hero+随从：Long Range) ·
//                 684196db… Shield Generator(点定：Shield) · f279c5cf… Structural Analyzer(点定：Markerlight 2) ·
//                 TAU41 Zephyr's Grace(点定：Shield) · TL39 Ambush Predator(点定：Camouflage) · TL32 Encircle the Prey(点定：Stealth) ·
//                 TL48 Predator Instincts(点定：Flank) · TL51 Toxic Miasma(敌方无 Blind 者随机至多 2：Blind) · UM31 Sheltered Location(己方随从：Camouflage)
//        限时 untilEndOfTurn 4：ASH47 Bladestorm(己方 hero+随从：Shuriken 2) · SW52 Proper Hunt(己方督军 ta120：Blood Thirst) ·
//                              TL63 Bounding Leap(点定：Blast 2) · TL64 Ravenous Hunter(点定：Blood Thirst)
//        限时 untilPlayerTurnStart 3：98cd4c… Renowned Bodyguard(己方督军 ta120：Invulnerable) · GSC57 Perfect Ambush(点定：Invulnerable) ·
//                                    UM60 Humanity's Shield(己方督军 ta120：Invulnerable)
//     B. 兵种关键词路（FireTriggerAt → ExecuteStructuredPilotKeyword；真池卡自带印着的触发关键词）17 行：
//        BL71 Havoc Champion(Strike 580：敌方全部随从 Vulnerable 2) · EC6 Plasma Gun Tormentor(Stimulation 710：self Blast 1) ·
//        SAU9 Ophydian Destroyer(Artifice 560：self Stealth) · GOF62 Kommando(Strike 580：self Stealth) ·
//        SW6 Blood Claw Pack Leader(Artifice 560：敌方随从随机 1 Hunt Mark 1) · SW29 Sons of Morkai Eliminator(Rally 0：同前) ·
//        SW12 Thunderwolf Cavalry(Rally 0：点定 Hunt Mark 1) · TAU9 Pathfinder(Rally 0：点定 Markerlight 2) ·
//        TAU35 Longstrike(Rally 0：点定 Markerlight 3) · TAU37 Sun Shark Bomber(Rally 0：点定 Markerlight 2) ·
//        TL26 Maleceptor(Artifice 560：己方无 Shield 者 hero/随从/self 随机 1 得 Shield) ·
//        UM16 Sergeant Allectius(Codex 145：敌方无 Blind 者 hero/随从随机 1 得 Blind) ·
//        限时 untilEndOfTurn：ASH16 Nuadhu 'Fireheart'(Strike 580：与载体相邻的己方随从 Invulnerable) · BL66 Ghallaron's Disciple(Backlash/ThisUnitDeath 80：敌方 hero+随从 Vulnerable 1) ·
//                            GOF81 Thump Gun Beast Snagga(Mob 300：self Blast 1)；
//        限时 untilPlayerTurnStart：SOR33 Saint Celestine(Rally 0：self Invulnerable) · UM2 Octavio Infiltrator(Rally 0：点定敌方 Blind)
//     C. 兵种数值触发路（FireTriggerByNumber → ExecuteStructuredPilotTrigger；无关键词映射）1 行：
//        SW10 Grey Hunter(ThisUnitSummoned 195：敌方随从随机 1 Hunt Mark 1 永久)
//   ⛔ 同 44 行形状内**未取 3 行**（整行留旧路，原因见 notes §逐行）：
//        SAU67 Damaged Plasmacyte(trigger 240 WhileInPlayVariable：相邻友方 Regeneration 2) · UM107 Whirlwind(trigger 240 WhileInPlayVariable：其他友军 Sentry 2) ·
//        UM93 Vico Therbeus(trigger 20 WhileInPlay：友方部队 OathInAllTurns)。三行虽是永久 extrinsic=0，但触发时机是 while-in-play 常驻，
//        由既有 Aura / WhileInPlay 层驱动（FireTriggerByNumber 路不会到）；本波三层入口接不到，不冒领。⇒（会话477 W7 续波：这 3 行连同 extrinsic 光环 4 行已由文件尾 W7 常驻账本接管；W2 41 行原样。）
//   ⛔ 其余 bt3 183 行（multi/闸门/夹属性值/指定 effectText/其他计时）不在本波；buffType 12/16/8 等另案不碰。W7 只取上述 7 行，183 行仍留旧路。
//
// ── 原版第一权威（本轮现读；G=d:/2/tools/decomp_full/ · I=d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/ · W=d:/2/Warpforge_code/Scripts/Assembly-CSharp/）──
//   · [取牌/记账前半段与 buffType 无关] ca30/ca40：G AbilityLogic__PlayAbility.c:1176-1220（ca30 逐目标 GetNewInstanceOfThisEffect→AdjustCardEffect→
//     extrinsic/originalIsPlayer/enchantingCard→BattleManager.AddEffect）· :1310-1372（ca40 只 AddEffect 给 thisCard 自己，buff.enchantingCard=thisCard、
//     originalIsPlayer=thisCard.isPlayer）· BattleManager__AddEffect.c:34,113-135（只入队）。同 B03 波1/2 头注，不重复。
//   · [AdjustCardEffect 不碰 traitValue] G AbilityLogic__AdjustCardEffect.c:1-59：只对五对数值字段做 NewBuffStat 折叠，buffType 3 无 traitValue 乘倍率；
//     本波 fm=0、multiplier 空、valueOptions 全0 ⇒ 每目标一条原值记录（traitValue 原样）。
//   · [残骸闸] G CardScript__AddEffect.c:159-170：残骸只放行 buffType==1 且 healthChange!=0、或 buffType==90 addTraitRemnant；buffType 3 整条拒收。
//   · [case 3 加特性 · 核心] G CardScript__AddEffect.c:460-697（`case 3: switchD_1805e5668_caseD_3`）：
//       ① 记录 trait 号→CardTraitCollection.GetTrait(trait)（lVar8；`_stackable` 在 +0x24）。
//       ② 毒×抗性：trait==200 poisoned 且目标 HasCurrentTrait(600 resistant) ⇒ 跳过整条（不建记录）。（本波 41 行无 poisoned，保留口径在 UnitState.AddKeyword。）
//       ③ `RemoveActiveEffects(removeTrait=4)`（IL 两参版带 trait，只清同名已移除簿记 → UnitState.AddKeyword:1151 同口径）。
//       ④ trait==0x3cf(975 blind)：清若干位、`+0x120=1`（攻击型改近战）→ 本引擎 AddKeyword→SyncKeywordState:1244 同一跳。
//       ⑤ 倒序扫 activeEffects(+0x108)：`buffType==3 或 0x5a(90)` ∧ 同 trait(+0x3c) ∧ 同 markOfChaosType(+0x78) ∧ 同 daemonHostType(+0x7c) ∧
//          CardEffect.SameTimingAsEffect（五个 until 位）∧ **既有.extrinsic==0 ∧ 新.extrinsic==0** ⇒ 合并进既有记录（不再 List.Add）：
//            `_stackable==0 replace` ⇒ existing.traitValue=Max(existing,new)（:531-535）
//            `_stackable==10 add`    ⇒ existing.traitValue += new.traitValue（:544）
//            `_stackable==20 count`  ⇒ existing.traitValue += 1（不看新值，:554）
//          本 build 真值（W CardTrait.cs TraitStackType{replace=0,add=10,count=20}；判据/CardTrait_stackable_真值表_第2轮.md，UnitState.cs:2918-2926）：
//          74 add · 1 count（markOfChaos 330）· 0 replace。本波 13 个 trait 无 markOfChaos ⇒ 全 add。
//       ⑥ 扫完无命中 ⇒（若 CardTrait SO 存在）stackType==count(0x14) 时新记录 traitValue 强置 1（:496-498）；`List.Add(newEffect)`；`AddTraitSilently(card,trait)`（:501-503）。
//          ⚠️ 对 traitValue==0 照样 List.Add、照样 AddTraitSilently（:567-568 无值闸）⇒ 「0 值 trait 仍存在」。
//       ⑦ 加完/合并后：trait==fast(40) 或 flank(460) ⇒ UpdateSummonSicknessAnims（重算能动/能攻击）；trait==dropPod 重置数值；trait==430 survivor 静默摘 440；
//          trait==600 resistant 且身上有毒 ⇒ RemoveTrait(poisoned)；tide/companion 快照（仅 traitValue!=0）；`bVar2=true`；trait==pindown(970) 远程攻击型并 bVar2=false；
//          trait==0x492(1170 markerlight) ⇒ BattleManager.BroadcastMarkerlightResolved；trait==0x4ec(1260 huntMark) ⇒ DisplayTriggerAnim + BroadcastHuntMarkResolved（:636-643）。
//       ⑧ 末尾：`if (!bVar2) goto CheckPossibleCombinations; UpdateFigures(); CheckPossibleCombinations();`（:958-973）。UpdateTraitIcons 在 :670 前。
//   · [记录模型 = 本引擎既有 UnitState.ApplyTraitEffect] I/Core UnitState.cs:2861-3104：TraitEffectRecord{Trait,BuffType,TraitValue,StackType,Extrinsic,MarkOfChaosType,
//     DaemonHostType,TimingBits,...}；ApplyTraitEffect(:2943-2997) 正是上面 ⑤⑥ 的倒序 FindTraitEffect(:3005-3018) + add/replace/count + AddKeyword；
//     `_keywords` 是所有运行期读点（Has/KwValue）的唯一数值账。本波**只用既有原语**，不改 UnitState。
//   · [traitValue 读数] G EntityScript__GetCurrentTraitValueWithModifiers.c:1-80：Σ activeEffects 中 buffType3 同 trait 的 traitValue + 卡面默认值，负则夹 0；
//     Has 看存在不看值（UnitState.Has:968-974 已照此）。⇒ 本波 tv>0 的数值词（Shuriken/Blast/Vulnerable/Markerlight/Hunt Mark）直接按值相加（KwValue）；
//     tv==0 的纯存在词（Stealth/Shield/Flank/Pack/Blind/Camouflage/Long Range/Invulnerable/Blood Thirst）原版记录值恒 0、只表达「在身上」；
//     本引擎的既有表示是 `_keywords` 正整数计数（Has=ContainsKey，RemoveKeyword 按值减、<=0 才摘；legacy 文本 give 同口径）⇒ 本执行体把 tv==0 规范成
//     内部层数 1（见 TbInternalValue）。效果：存在/叠加层数/到期回退与既有 AddKeyword/TempBuff 完全一致；差别只在 `KwValue(布尔词)` 由原版 0 变为层数 1..N
//     —— 这 9 个词的全仓读点均只看 `Has(...)`/`HasCurrentTrait`（见 notes §原版取证·读点），无 KwValue 消费者；数值词 tv>0 逐值相等。
//   · [到期 · RemoveEffect] G CardScript__RemoveEffect.c:43-47：permanentBuff(+0x74) 早退（本波 41 行都 0）；activeEffects.Remove(记录)；
//     :92-116（0x46<type 的 switch 落 `case 0x5a`→caseD_3；`case 3: goto caseD_3`）：RawCardScript.HasDefaultTrait(trait)==false 且
//     EntityScript.HasCurrentTraitActiveEffect(card,trait)==false ⇒ RemoveTraitSilently(trait)（**不重算** fast/flank 召唤病）；trait==dropPod 无当前则 RemoveDropPod；
//     trait==0x262(610 pack) 且无当前 trait ⇒ 清 +0x358；UpdateTraitIcons→UpdateFigures。
//     ⇒ 到期是「记录摘掉；只有当卡面没印、也没有别的 activeEffect 再给同一 trait 时才摘词」。本引擎 TempBuff 到期走
//       UnitState.ApplyTempBuffRemoval(:3844-3850) `if (b.IsKeyword) { RemoveKeyword(b.Name,b.Value); ExpireTraitEffect(b.TraitRec,b.Value); }`：
//       外层计数的每层=1 份记录增量；同刻重复合并进同一 TraitEffectRecord，各 TempBuff 到期各减自己那份，减到 <=0 记录才消失，词计数到 0 才摘；
//       卡面默认那份是 `_keywords` 的基底，不会被减掉；永久记录不同 timingBits 独立，不随限时到期消失。净效果 = 原版规则。
//   · [untilEndOfTurn 到期方] G CardScript__OnTurnEnd.c:150,205 + BattleManager__ResolveAction.c:5034-5062 + CardScript__ClearEndOfTurnEffects.c:19-28 +
//     BattleManagerSupport__BroadcastTurnEnd.c:18-55：每个回合末对**双方场上所有卡**撤 untilEndOfTurn 记录，不看 originalIsPlayer/holder。
//     本引擎既有生产路：RuleCore.EndTurnCore 入队 action61→EnqueueEndOfTurnEffectRemovals 扫双方棋盘 TempBuffs `!UntilMyNextTurn && !UntilOpponentNextTurn`。
//   · [untilPlayerTurnStart 到期方] G CardScript__OnTurnSetup.c:21-68：+0x33 真且 enchantingCard!=null ⇒ playerTurn==originalIsPlayer(+0xa0) 才撤；
//     originalIsPlayer 由 PlayAbility ca30/ca40 写 = 施放方 thisCard.isPlayer（会话475追补 73df4e29 + B127 校正）。⇒ 本执行体 TempBuff：
//     `Owner=owner`（施放者座位）、`TargetOwner=owner`（+0x33 到期归属方 = 施放者；既有 IsDueAtTurnStart 读此格）、`UntilMyNextTurn=(Expiry==UntilPlayerTurnStart)`、
//     `UntilOpponentNextTurn=false`；permanent 不建 TempBuff。⛔ 不填 holder 座位（那会让挂敌方或己方队友的 untilPlayerTurnStart 在敌方回合开始误撤）。
//   · [限时记录的合并键] ApplyTraitEffect timingBits = TbTimingBits：永久 0 · untilEndOfTurn 0x01(bit0) · untilPlayerTurnStart 0x02(bit1)（与 EffectResolver.TimingBitsOfDuration 一致）。
//     ⇒ 永久与限时同 trait 分属不同 TraitEffectRecord；同计时（不论来源/实体）合并成同一记录累加 = 原版 case3 ⑤。
//   · [附带信号] 原版 case3 在 trait==1170/1260 广播；本引擎既有 legacy 路 EffectResolver.ApplyOneGain:12337-12361 的对应跳 = EmitStatusApplied（展示，重用）+
//     BroadcastKeywordEvent(GetsHuntMark)→PreCall+BroadcastWhen（UnitReceivesHuntMark 520 监听者）+ ctx.Tally.AddHuntMark(owner)；GetsMarkerlight→UnitReceivesMarkerlight 515；
//     Shield 同 legacy 发 GetsShield。本执行体在 ApplyTraitEffect 成功后照同一份既有口发，不新造事件。flank 的召唤病重算与 blind 的攻击型改近战在 AddKeyword 内部自动发生。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        const int TbPerm = 0;
        const int TbUntilEndOfTurn = 1;
        const int TbUntilPlayerTurnStart = 2;
        const string TbSrcPrefix = "B476|";

        /// <summary>B04 W2 一行：truth 形状审计快照 + 所属通道（Tactic=true 战术正文路；Keyword!=null 兵种关键词路；两者皆非 ⇒ 仅数值触发路）。</summary>
        sealed class StructuredTraitBuffRow
        {
            public string CardId;
            public string Name;
            public bool Tactic;
            public string Keyword;
            public int TriggerNumber, Ca, Pa;
            public int TraitNumber, TraitValue, Expiry;
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSelf, KeywordFilter, TraitsFilter, ExcludeTrait, MaxTargets, TargetSelectMethod;
        }

        sealed class StructuredTraitBuffPlan
        {
            public StructuredTraitBuffRow Row;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
            public int TriggerNumber, Ca;
            public string Keyword;
            public bool TacticLane;
        }

        static StructuredTraitBuffRow TbRow(string id, string name, bool tactic, string keyword, int trigger, int ca, int pa,
                                            int traitNumber, int traitValue, int expiry, int ta,
                                            int friendly = 0, int enemy = 0, int hero = 0, int minions = 0, int self = 0,
                                            int keywordFilter = 0, int traitsFilter = 0, int excludeTrait = 0, int maxTargets = 0, int selectMethod = 0)
        {
            return new StructuredTraitBuffRow
            {
                CardId = id, Name = name, Tactic = tactic, Keyword = keyword, TriggerNumber = trigger, Ca = ca, Pa = pa,
                TraitNumber = traitNumber, TraitValue = traitValue, Expiry = expiry, Ta = ta,
                FriendlyUnits = friendly, EnemyUnits = enemy, IncludeHero = hero, IncludeMinions = minions, IncludeSelf = self,
                KeywordFilter = keywordFilter, TraitsFilter = traitsFilter, ExcludeTrait = excludeTrait, MaxTargets = maxTargets, TargetSelectMethod = selectMethod,
            };
        }

        /// <summary>
        /// B04 W2 白名单（41 行 / 41 卡 = 永久 29 + 限时 12）。逐行 = live cards_truth.json 的逐字段审计快照（selfcheck.py 对账）。
        /// ⛔ 别按名字/前缀通配放行；新增一行必须先给出同等取证。形状漂移 ⇒ TryGet… 返回 false ⇒ 整条回落旧路（不半执行）。
        /// </summary>
        static readonly StructuredTraitBuffRow[] _structuredTraitBuffRows =
        {
            // ── A · 战术正文路（tactic=true · TriggerNumber=0 ThisCardPlayed · ca30 · Keyword=null）── 永久 16 行
            TbRow("684196db974ab254090f39ef6e89868c", "Shield Generator", true, null, 0, 30, 0, 80, 0, TbPerm, 30),
            TbRow("AM41", "Move! Move! Move!", true, null, 0, 30, 0, 460, 0, TbPerm, 10, friendly: 1, minions: 1, keywordFilter: 5),
            TbRow("ASH37", "Webway Incursion", true, null, 0, 30, 0, 70, 0, TbPerm, 30),
            TbRow("ASH42", "Dance of Death", true, null, 0, 30, 0, 1120, 2, TbPerm, 30),
            TbRow("SW39", "Canis Helix", true, null, 0, 30, 0, 610, 0, TbPerm, 30),
            TbRow("SW50", "Hordeslayer", true, null, 0, 30, 0, 1260, 1, TbPerm, 10, enemy: 1, minions: 1),
            TbRow("TAU39", "Kauyon Tactics", true, null, 0, 30, 0, 1170, 2, TbPerm, 10, enemy: 1, minions: 1),
            TbRow("TAU41", "Zephyr's Grace", true, null, 0, 30, 0, 80, 0, TbPerm, 30),
            TbRow("TAU50", "Priority Target", true, null, 0, 30, 0, 1170, 2, TbPerm, 30),
            TbRow("TAU53", "Fortified Positions", true, null, 0, 30, 0, 1160, 0, TbPerm, 10, friendly: 1, hero: 1, minions: 1),
            TbRow("TL32", "Encircle the Prey", true, null, 0, 30, 0, 70, 0, TbPerm, 30),
            TbRow("TL39", "Ambush Predator", true, null, 0, 30, 0, 985, 0, TbPerm, 30),
            TbRow("TL48", "Predator Instincts", true, null, 0, 30, 0, 460, 0, TbPerm, 30),
            TbRow("TL51", "Toxic Miasma", true, null, 0, 30, 0, 975, 0, TbPerm, 10, enemy: 1, hero: 1, minions: 1, traitsFilter: 975, excludeTrait: 1, maxTargets: 2),
            TbRow("UM31", "Sheltered Location", true, null, 0, 30, 0, 985, 0, TbPerm, 10, friendly: 1, minions: 1),
            TbRow("f279c5cf1c3e16e4db6b9df4d941ad11", "Structural Analyzer", true, null, 0, 30, 0, 1170, 2, TbPerm, 30),
            // ── B · 兵种关键词/数值触发路（tactic=false）── 永久 13 行（Keyword=null 且非战术 ⇒ 仅数值触发路 SW10）
            TbRow("BL71", "Havoc Champion", false, "strike", 580, 30, 0, 480, 2, TbPerm, 10, enemy: 1, minions: 1),
            TbRow("EC6", "Plasma Gun Tormentor", false, "stimulation", 710, 40, 0, 350, 1, TbPerm, 20),
            TbRow("GOF62", "Kommando", false, "strike", 580, 40, 10, 70, 0, TbPerm, 20),
            TbRow("SAU9", "Ophydian Destroyer", false, "artifice", 560, 40, 0, 70, 0, TbPerm, 20),
            TbRow("SW10", "Grey Hunter", false, null, 195, 30, 0, 1260, 1, TbPerm, 10, enemy: 1, minions: 1, maxTargets: 1),
            TbRow("SW12", "Thunderwolf Cavalry", false, "rally", 0, 30, 0, 1260, 1, TbPerm, 30),
            TbRow("SW29", "Sons of Morkai Eliminator", false, "rally", 0, 30, 0, 1260, 1, TbPerm, 10, enemy: 1, minions: 1, maxTargets: 1),
            TbRow("SW6", "Blood Claw Pack Leader", false, "artifice", 560, 30, 0, 1260, 1, TbPerm, 10, enemy: 1, minions: 1, maxTargets: 1),
            TbRow("TAU35", "Longstrike", false, "rally", 0, 30, 0, 1170, 3, TbPerm, 30),
            TbRow("TAU37", "Sun Shark Bomber", false, "rally", 0, 30, 0, 1170, 2, TbPerm, 30),
            TbRow("TAU9", "Pathfinder", false, "rally", 0, 30, 0, 1170, 2, TbPerm, 30),
            TbRow("TL26", "Maleceptor", false, "artifice", 560, 30, 0, 80, 0, TbPerm, 10, friendly: 1, hero: 1, minions: 1, self: 1, traitsFilter: 80, excludeTrait: 1, maxTargets: 1),
            TbRow("UM16", "Sergeant Allectius", false, "codex", 145, 30, 0, 975, 0, TbPerm, 10, enemy: 1, hero: 1, minions: 1, traitsFilter: 975, excludeTrait: 1, maxTargets: 1),
            // ── C · 限时 untilEndOfTurn（7 行：战术 4 + 兵种 3）──
            TbRow("ASH16", "Nuadhu 'Fireheart'", false, "strike", 580, 30, 0, 310, 0, TbUntilEndOfTurn, 100, friendly: 1, minions: 1),
            TbRow("ASH47", "Bladestorm", true, null, 0, 30, 0, 1120, 2, TbUntilEndOfTurn, 10, friendly: 1, hero: 1, minions: 1),
            TbRow("BL66", "Ghallaron's Disciple", false, "backlash", 80, 30, 0, 480, 1, TbUntilEndOfTurn, 10, enemy: 1, hero: 1, minions: 1),
            TbRow("GOF81", "Thump Gun Beast Snagga", false, "mob", 300, 40, 0, 350, 1, TbUntilEndOfTurn, 20),
            TbRow("SW52", "Proper Hunt", true, null, 0, 30, 0, 220, 0, TbUntilEndOfTurn, 120),
            TbRow("TL63", "Bounding Leap", true, null, 0, 30, 0, 350, 2, TbUntilEndOfTurn, 30),
            TbRow("TL64", "Ravenous Hunter", true, null, 0, 30, 0, 220, 0, TbUntilEndOfTurn, 30),
            // ── D · 限时 untilPlayerTurnStart（5 行：战术 3 + 兵种 2）──
            TbRow("98cd4c021d615174aba88df6012219c4", "Renowned Bodyguard", true, null, 0, 30, 0, 310, 0, TbUntilPlayerTurnStart, 120, friendly: 1, hero: 1, minions: 1),
            TbRow("GSC57", "Perfect Ambush", true, null, 0, 30, 0, 310, 0, TbUntilPlayerTurnStart, 30),
            TbRow("SOR33", "Saint Celestine", false, "rally", 0, 40, 0, 310, 0, TbUntilPlayerTurnStart, 20),
            TbRow("UM2", "Octavio Infiltrator", false, "rally", 0, 30, 0, 975, 0, TbUntilPlayerTurnStart, 30, enemy: 1, hero: 1, minions: 1, maxTargets: 1),
            TbRow("UM60", "Humanity's Shield", true, null, 0, 30, 0, 310, 0, TbUntilPlayerTurnStart, 120),
        };

        /// <summary>B04 W2 结构化执行次数（只增；Editor 单 owner 灭自证用；⛔ 不参与规则；与既有各 owner 计数独立）。</summary>
        public static int StructuredTraitBuffExecutionsForTest { get; private set; }
        public static void ResetStructuredTraitBuffForTest()
        {
            StructuredTraitBuffExecutionsForTest = 0;
            _structuredTraitBuffDriftNoted.Clear();
            _structuredTraitAuraDriftNoted.Clear();
        }
        public static int StructuredTraitBuffCountForTest { get { return _structuredTraitBuffRows.Length; } }
        public static string[] StructuredTraitBuffIdsForTest()
        {
            var ids = new string[_structuredTraitBuffRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredTraitBuffRows[i].CardId;
            return ids;
        }

        static StructuredTraitBuffRow FindStructuredTraitBuffRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredTraitBuffRows.Length; i++)
                if (string.Equals(_structuredTraitBuffRows[i].CardId, id, StringComparison.Ordinal)) return _structuredTraitBuffRows[i];
            return null;
        }

        /// <summary>DefinedTrait 号码 → 本引擎 `_keywords` 规范键（小写，与 KeywordTable.Normalize / legacy give 同字）。本波只列白名单会用到的 13 个。</summary>
        static string TbTraitKeyOfNumber(int traitNumber)
        {
            switch (traitNumber)
            {
                case 70: return "stealth";
                case 80: return "shield";
                case 220: return "bloodthirst";
                case 310: return "invulnerable";
                case 350: return "blast";
                case 460: return "flank";
                case 480: return "vulnerable";
                case 610: return "pack";
                case 975: return "blind";
                case 985: return "camouflage";
                case 1120: return "shuriken";
                case 1160: return "longrange";
                case 1170: return "markerlight";
                case 1260: return "huntmark";
                default: return null;
            }
        }

        /// <summary>数值读点（KwValue 有意义）的 trait：truth 侧 traitValue 必为正。其余本波 trait 为纯存在词（原版 traitValue==0，只表达在身上）。</summary>
        static bool TbIsValuedTrait(string traitKey)
        {
            return traitKey == "shuriken" || traitKey == "blast" || traitKey == "vulnerable" || traitKey == "markerlight" || traitKey == "huntmark";
        }

        /// <summary>条目写入 `_keywords`/TraitEffectRecord 的层数：数值词 = 原值；纯存在词（tv==0）= 1 层（既有 AddKeyword 计数模型，见文件头 traitValue 读数）。</summary>
        static int TbInternalValue(int traitValue) { return traitValue > 0 ? traitValue : 1; }

        static int TbTimingBits(int expiry)
        {
            if (expiry == TbUntilEndOfTurn) return 0x01;
            if (expiry == TbUntilPlayerTurnStart) return 0x02;
            return 0;
        }

        /// <summary>targetCriteria 逐格等于审计快照（36 格 + 两张引用表；本族白名单用到 Ta/Friendly/Enemy/Hero/Minions/Self/KeywordFilter/TraitsFilter/ExcludeTrait/MaxTargets/SelectMethod）。</summary>
        static bool TbCriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredTraitBuffRow w)
        {
            if (c == null) return false;
            if (c.targetsAffected != w.Ta) return false;
            if (c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != w.EnemyUnits) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeSelf != w.IncludeSelf) return false;
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0) return false;
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != w.KeywordFilter || c.excludeRace != 0) return false;
            if (c.traitsFilter != w.TraitsFilter || c.excludeTrait != w.ExcludeTrait || c.conditionsFilter != 0 || c.excludeCondition != 0) return false;
            if (c.maxTargets != w.MaxTargets || c.targetSelectMethod != w.TargetSelectMethod) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            return true;
        }

        static readonly HashSet<string> _structuredTraitBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredTraitBuffDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredTraitBuffDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B04-TB-W2] 白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>B04 W2 严格形状闸：白名单卡 + live truth 逐字段等于审计快照才 true；否则 false（整行旧路接管）。</summary>
        static bool TryGetStructuredTraitBuffPlan(CardDef card, out StructuredTraitBuffPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredTraitBuffRow(card.Id);
            if (w == null) return false;
            string traitKey = TbTraitKeyOfNumber(w.TraitNumber);
            if (string.IsNullOrEmpty(traitKey)) return false;
            if (w.Expiry != TbPerm && w.Expiry != TbUntilEndOfTurn && w.Expiry != TbUntilPlayerTurnStart) return false;
            if (w.TraitValue < 0) return false;
            if (TbIsValuedTrait(traitKey) ? (w.TraitValue <= 0) : (w.TraitValue != 0)) return false;
            if (w.Ta == 100 && (w.MaxTargets != 0 || w.TargetSelectMethod != 0)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredTraitBuffDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredTraitBuffDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredTraitBuffDrift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredTraitBuffDrift(card.Id, "ability 级 criteria 非空（带闸门条件的行不归本表）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredTraitBuffDrift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredTraitBuffDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredTraitBuffDrift(card.Id, "ca 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != w.Pa) { NoteStructuredTraitBuffDrift(card.Id, "playersAffected 漂移 " + lg.playersAffected + "≠" + w.Pa); return false; }
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredTraitBuffDrift(card.Id, "fm/chance/checkIfCasterInPlay 非零（fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay + "）"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredTraitBuffDrift(card.Id, "multiplier 非空（动态倍率不归本波）"); return false; }
            if (!TbCriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredTraitBuffDrift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredTraitBuffDrift(card.Id, "附带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null) { NoteStructuredTraitBuffDrift(card.Id, "buff 空"); return false; }
            if (b.buffType != 3) { NoteStructuredTraitBuffDrift(card.Id, "buffType=" + b.buffType + "（本波只做 addTrait=3）"); return false; }
            if (b.trait != w.TraitNumber || b.traitValue != w.TraitValue)
            { NoteStructuredTraitBuffDrift(card.Id, "trait/traitValue 漂移 " + b.trait + "/" + b.traitValue + " ≠ " + w.TraitNumber + "/" + w.TraitValue); return false; }
            if (!string.Equals(CardDef.DefinedTraitName(w.TraitNumber), TbDefinedEnumNameOfKey(traitKey), StringComparison.Ordinal))
            { NoteStructuredTraitBuffDrift(card.Id, "trait 号与规范键不一致 " + w.TraitNumber + " ↔ " + traitKey); return false; }
            int wantEnd = w.Expiry == TbUntilEndOfTurn ? 1 : 0;
            int wantStart = w.Expiry == TbUntilPlayerTurnStart ? 1 : 0;
            if (b.untilEndOfTurn != wantEnd || b.untilPlayerTurnStart != wantStart || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredTraitBuffDrift(card.Id, "until* 时长旗标与快照不一致（end=" + b.untilEndOfTurn + " playerStart=" + b.untilPlayerTurnStart + " enemyStart=" + b.untilEnemyTurnStart + " following=" + b.untilFollowingPlayerTurnStart + " nextAttack=" + b.untilNextAttack + "）"); return false; }
            if (b.extrinsic != 0 || b.extrinsicVariable != 0) { NoteStructuredTraitBuffDrift(card.Id, "extrinsic/extrinsicVariable 非零（while-in-play 光环不归本波）"); return false; }
            if (b.doNotStack != 0 || b.permanentBuff != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0 || b.newRace != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredTraitBuffDrift(card.Id, "doNotStack/permanentBuff/markOfChaos/daemonHost/mutation/newRace/triggerEnchantAnim 非零（特殊分类不归本波）"); return false; }
            if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0 || b.costChange != 0 || b.randomValueChange != 0)
            { NoteStructuredTraitBuffDrift(card.Id, "夹带数值变化（m=" + b.meleeAttackChange + " r=" + b.rangeAttackChange + " a=" + b.armourChange + " h=" + b.healthChange + " cost=" + b.costChange + " rnd=" + b.randomValueChange + "）；本波只做纯 addTrait"); return false; }
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.costValueOptions != 0)
            { NoteStructuredTraitBuffDrift(card.Id, "valueOptions 非零（动态值不归本波）"); return false; }
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)
                || (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)))
            { NoteStructuredTraitBuffDrift(card.Id, "buff 引用附魔/自定义文本非空"); return false; }
            if (w.Tactic)
            {
                if (w.Ca != 30 || w.TriggerNumber != 0 || w.Keyword != null || (w.Ta != 30 && w.Ta != 10 && w.Ta != 120)) { NoteStructuredTraitBuffDrift(card.Id, "表行通道自相矛盾（tactic）"); return false; }
            }
            else
            {
                if (w.Ca == 40 && w.Ta != 20) { NoteStructuredTraitBuffDrift(card.Id, "表行通道自相矛盾（ca40 必 ta20 self）"); return false; }
                if (w.Keyword == null && w.Ta != 10) { NoteStructuredTraitBuffDrift(card.Id, "表行通道自相矛盾（数值触发路只认 ta10）"); return false; }
                if (w.Ca != 30 && w.Ca != 40) { NoteStructuredTraitBuffDrift(card.Id, "表行通道自相矛盾（ca）"); return false; }
            }
            plan = new StructuredTraitBuffPlan
            {
                Row = w, Logic = lg, CardId = card.Id, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Keyword = w.Keyword, TacticLane = w.Tactic,
            };
            return true;
        }

        /// <summary>规范键 → DefinedTrait 枚举名（只用于形状闸自证；与 DefinedTrait.cs 拼写一致，大小写敏感）。</summary>
        static string TbDefinedEnumNameOfKey(string traitKey)
        {
            switch (traitKey)
            {
                case "bloodthirst": return "bloodThirst";
                case "huntmark": return "huntMark";
                default: return traitKey;
            }
        }

        static bool TbKeywordMatchesPlan(string keyword, StructuredTraitBuffPlan plan)
        {
            if (plan == null || plan.TacticLane || string.IsNullOrEmpty(plan.Keyword) || string.IsNullOrEmpty(keyword)) return false;
            if (!string.Equals(keyword, plan.Keyword, StringComparison.OrdinalIgnoreCase)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(plan.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.Ordinal);
        }

        /// <summary>兵种关键词入口 owner：白名单兵种行 + 输入关键词 == 行声明的触发关键词 + 关键词映射的原版 trigger 名 == truth trigger 名。</summary>
        internal static bool StructuredTraitBuffOwnsKeyword(CardDef card, string keyword)
        {
            StructuredTraitBuffPlan p;
            return TryGetStructuredTraitBuffPlan(card, out p) && TbKeywordMatchesPlan(keyword, p);
        }

        /// <summary>兵种数值触发入口 owner：只认白名单里 **Keyword==null 的非战术行**（本波仅 SW10 trigger195）。关键词触发的行一律走 FireTriggerAt，不在此认领（防同拍双 owner）。</summary>
        internal static bool StructuredTraitBuffOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredTraitBuffPlan p;
            return TryGetStructuredTraitBuffPlan(card, out p) && !p.TacticLane && p.Keyword == null && p.TriggerNumber == triggerNumber;
        }

        /// <summary>战术/防御正文入口 owner：白名单里的战术卡。</summary>
        internal static bool StructuredTraitBuffOwnsTacticCard(CardDef card)
        {
            StructuredTraitBuffPlan p;
            return TryGetStructuredTraitBuffPlan(card, out p) && p.TacticLane;
        }

        /// <summary>战术正文 body owner：chosen 带 Synapse 时整条让回旧路（与波1/波2同口径，旧突触复读只认 ResolveOps）。</summary>
        internal static bool StructuredTraitBuffOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredTraitBuffOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        /// <summary>truth ta10(allFiltered) 的本波战术行：原版自动取全部合格者、不需玩家点定（GetTargets ta10 不读 targetCard）。带 Synapse 同 OwnsTacticBody 让回旧路。</summary>
        internal static bool StructuredTraitBuffTacticIsAutoAll(CardDef card, UnitState chosen)
        {
            StructuredTraitBuffPlan p;
            if (!TryGetStructuredTraitBuffPlan(card, out p) || !p.TacticLane || p.Row == null || p.Row.Ta != 10) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        public static bool StructuredTraitBuffTacticIsAutoAllForTest(CardDef card, UnitState chosen) { return StructuredTraitBuffTacticIsAutoAll(card, chosen); }
        public static bool StructuredTraitBuffOwnsKeywordForTest(CardDef card, string keyword) { return StructuredTraitBuffOwnsKeyword(card, keyword); }
        public static bool StructuredTraitBuffOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredTraitBuffOwnsTriggerNumber(card, triggerNumber); }
        public static bool StructuredTraitBuffOwnsTacticForTest(CardDef card) { return StructuredTraitBuffOwnsTacticCard(card); }
        public static bool StructuredTraitBuffOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredTraitBuffOwnsTacticBody(card, chosen); }
        public static string StructuredTraitBuffTraitKeyForTest(int traitNumber) { return TbTraitKeyOfNumber(traitNumber); }
        public static int StructuredTraitBuffInternalValueForTest(int traitValue) { return TbInternalValue(traitValue); }

        // ==========================================================================================
        //  目标解算（只在形状闸通过后调用）
        // ==========================================================================================
        /// <summary>ta100 adjacentToSelfIfMeetsCriteria：候选池 = 双方棋盘+督军（同 Wave3 建池次序），逐候选过 TargetCriteriaEval.Matches(thisCard=carrier)；
        /// 该函数已含 ta100 尾巴「候选必须在 thisCard 相邻表里」（G FilterMethods__CheckIfMeetsCriteria.c:407-425 + MinionManager__GetAdjacentUnits.c）。
        /// 本波仅 ASH16 一行用它（maxTargets=0，闸已拒裁剪）。返回 null=判不了（不结算）。</summary>
        static List<UnitState> TbResolveAdjacentTargets(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredTraitBuffPlan plan)
        {
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || carrier == null || plan == null || plan.Logic == null) return null;
            if (plan.Row == null || plan.Row.Ta != 100) return null;
            var tc = plan.Logic.targetCriteria;
            if (tc == null) return null;
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { ctx.Log("结构化B04·" + plan.CardId + "：ta100 criteria 映射为空 ⇒ 不结算"); return null; }
            var kept = new List<UnitState>(8);
            var seen = new List<UnitState>(12);
            int[] seats = { owner, 1 - owner };
            bool unable = false; string gap = null;
            for (int si = 0; si < 2 && !unable; si++)
            {
                var ps = ctx.Players[seats[si]];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || !u.IsAlive || seen.Contains(u)) continue;
                    seen.Add(u);
                    string g;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, u, null, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                    if (ok == null) { unable = true; gap = g; break; }
                    if (ok.Value) kept.Add(u);
                }
            }
            for (int si = 0; si < 2 && !unable; si++)
            {
                var hw = WarlordOfSide(ctx, seats[si]);
                if (hw == null || !hw.IsAlive || seen.Contains(hw)) continue;
                seen.Add(hw);
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, hw, null, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                if (ok == null) { unable = true; gap = g; break; }
                if (ok.Value) kept.Add(hw);
            }
            if (unable) { ctx.Log("结构化B04·" + plan.CardId + "：ta100 候选判定不了（" + (gap ?? "null") + "）⇒ 不结算（不半执行）"); return null; }
            StableSortByPlayOrder(kept, u => u.PlayOrder);
            return kept;
        }

        /// <summary>
        /// 目标解算。返回 null = 判不了（不结算），空表 = 无目标。
        ///   ca40 buffSelf：原版只给 thisCard 自己 ⇒ [carrier]（不读 targetCriteria）。
        ///   ca30 ta30：原版 GetTargets.c:192-207 只放玩家点定的 targetCard（chosen；null ⇒ 空）。
        ///   ca30 ta120 friendlyHero：G AbilityLogic__GetTargets.c:721-736 直接 GetHero(thisCard.isPlayer) ⇒ 施放方督军（唯一）。
        ///   ca30 ta10：复用 B02 波3 `ResolveStructuredDamageHealWave3Targets`（TargetCriteriaEval.Matches 逐格 / 残骸与将死剔除 / PlayOrder 池序 / maxTargets 随机或指定裁剪）。
        ///   ca30 ta100：本文件 TbResolveAdjacentTargets（相邻 + 36 格，含 excludeTrait/traitsFilter/keywordFilter/includeSelf？— 本波仅 ASH16）。
        /// </summary>
        static List<UnitState> TbResolveTargets(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredTraitBuffPlan plan)
        {
            var w = plan.Row;
            if (ctx == null || owner < 0 || owner > 1) return null;
            if (w.Ca == 40)
            {
                if (carrier == null) return null;
                return new List<UnitState>(1) { carrier };
            }
            if (w.Ca != 30) return null;
            if (w.Ta == 30) return chosen != null ? new List<UnitState>(1) { chosen } : new List<UnitState>();
            if (w.Ta == 120)
            {
                var hero = WarlordOfSide(ctx, owner);
                return hero != null ? new List<UnitState>(1) { hero } : new List<UnitState>();
            }
            if (w.Ta == 100) return TbResolveAdjacentTargets(ctx, owner, carrier, chosen, plan);
            if (w.Ta != 10) return null;
            var fake = new StructuredDamageHealWave3Plan
            {
                CardId = plan.CardId, Logic = plan.Logic, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.Ta, Keyword = w.Keyword, TacticLane = plan.TacticLane,
                Row = new StructuredDamageHealWave3Row
                {
                    CardId = plan.CardId, TriggerNumber = w.TriggerNumber, Keyword = w.Keyword, Ca = w.Ca, Ta = w.Ta,
                    FriendlyUnits = w.FriendlyUnits, EnemyUnits = w.EnemyUnits, IncludeHero = w.IncludeHero, IncludeMinions = w.IncludeMinions,
                    ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = w.MaxTargets, TargetSelectMethod = w.TargetSelectMethod,
                    KeywordFilter = w.KeywordFilter, ExcludeRace = 0, TraitsFilter = w.TraitsFilter, ExcludeTrait = w.ExcludeTrait,
                },
            };
            return ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, chosen, fake);
        }

        // ==========================================================================================
        //  落状态：原版 CardScript.AddEffect case 3（addTrait）→ 既有 UnitState.ApplyTraitEffect（TraitEffectRecord + _keywords）+ 限时既有 TempBuff
        // ==========================================================================================
        /// <summary>施加后附带信号（同 legacy EffectResolver.ApplyOneGain:12337-12361 的既有口；不改规则读数）。</summary>
        static void TbAfterTraitApplied(BattleContext ctx, UnitState u, string keyword, int owner, bool hadKw)
        {
            EmitStatusApplied(ctx, u, keyword, hadKw);
            if (keyword == "huntmark")
            {
                BroadcastKeywordEvent(ctx, WhenEventKind.GetsHuntMark, u);
                ctx.Tally.AddHuntMark(owner);
            }
            else if (keyword == "markerlight")
            {
                BroadcastKeywordEvent(ctx, WhenEventKind.GetsMarkerlight, u);
            }
            else if (keyword == KeywordTable.Shield)
            {
                BroadcastKeywordEvent(ctx, WhenEventKind.GetsShield, u);
            }
        }

        /// <summary>
        /// 把一行 truth addTrait 落到一个目标：owner = 施放者座位（ca30/ca40 的 thisCard.isPlayer → originalIsPlayer）。
        /// 永久：ApplyTraitEffect(buffType3, timingBits0) 一条记录，同 trait 同刻自动累加（原版 case3 ⑤）。
        /// 限时：ApplyTraitEffect(buffType3, timingBits=bit0/bit1) + AddTempBuff(IsKeyword=true, TraitRec=该记录, Owner=TargetOwner=owner)。
        /// </summary>
        static bool TbApplyTrait(BattleContext ctx, UnitState target, StructuredTraitBuffRow w, int owner, string sourceName, string by)
        {
            if (ctx == null || target == null || target.Card == null || !target.IsAlive || w == null) return false;
            string keyword = TbTraitKeyOfNumber(w.TraitNumber);
            if (string.IsNullOrEmpty(keyword)) return false;
            // G CardScript__AddEffect.c:159-170：残骸只收 buffType1+healthChange!=0 或 buffType90；buffType3 对残骸整条不生效。
            if (target.IsRemnant && !target.IsLeavingRemnant)
            {
                ctx.Log(by + "：'" + target.Name + "' 是残骸 —— 原版 CardScript__AddEffect.c:159-170 只放行 buffType90 addTraitRemnant / 带生命增减的 addStats；addTrait(3) 整条不生效");
                return false;
            }
            bool timed = w.Expiry != TbPerm;
            int val = TbInternalValue(w.TraitValue);
            int timingBits = TbTimingBits(w.Expiry);
            bool hadKw = target.KwValue(keyword) > 0;
            // ① 记录账 + 关键词账（既有唯一原语；内部：倒序合并同 trait+timing+非 extrinsic → add → AddKeyword 副作用）。
            var rec = target.ApplyTraitEffect(keyword, val, buffType: UnitState.BuffTypeAddTrait, stackType: -1,
                                              source: sourceName ?? by, extrinsic: false, markOfChaosType: 0, daemonHostType: 0,
                                              timingBits: timingBits, origin: default(UnitState.EffectOrigin), permanent: false);
            if (rec == null) return false;      // AddKeyword 拒收（毒×抗性等）⇒ 不建记录、不登记 TempBuff（原版整支跳过）
            rec.StructuredW2 = true;            // W2 结构化记录标记：原版强制摘词（blind/markerlight/camouflage/stealth 自带回合末/消耗清除）走 UnitState.RemoveAll 时一并收账
            // ② 限时：既有 TempBuff 机器；到期方 = 施放者 originalIsPlayer（OnTurnSetup.c:21-68；B127 校正）。
            if (timed)
            {
                target.AddTempBuff(new UnitState.TempBuff
                {
                    IsKeyword = true,
                    Name = keyword,
                    Value = val,
                    Owner = owner,
                    TargetOwner = owner,                         // +0x33 到期归属方 = 施放者（⛔ 不是持效果方）
                    UntilMyNextTurn = w.Expiry == TbUntilPlayerTurnStart,
                    UntilOpponentNextTurn = false,               // 本波无 untilEnemyTurnStart；两个都 false ⇒ 回合末撤（+0x32）
                    Src = TbSrcPrefix + w.CardId,
                    SourceCard = sourceName ?? w.Name,
                    Extrinsic = false,
                    Permanent = false,
                    TraitRec = rec,
                });
            }
            // ③ 既有附带口（展示 StatusApplied / HuntMark·Markerlight 监听广播 / 成就计数）。
            TbAfterTraitApplied(ctx, target, keyword, owner, hadKw);
            return true;
        }

        /// <summary>一行执行体：一次解析目标 → 逐目标 TbApplyTrait（全同步；限时期由既有 EndTurn/BeginTurn 的 TempBuff 扫描到期）。</summary>
        static int RunStructuredTraitBuffRow(BattleContext ctx, int owner, UnitState carrier, StructuredTraitBuffPlan plan, UnitState chosen, string by)
        {
            if (ctx == null || plan == null || plan.Logic == null || plan.Row == null || owner < 0 || owner > 1) return 0;
            var w = plan.Row;
            var targets = TbResolveTargets(ctx, owner, carrier, chosen, plan);
            if (targets == null) { ctx.Log(by + "：目标解算判不了 ⇒ 本行不结算（⛔ 不半执行）"); return 0; }
            string sourceName = carrier != null && carrier.Card != null ? carrier.Card.Name : (w.Name ?? w.CardId);
            int hit = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (TbApplyTrait(ctx, targets[i], w, owner, sourceName, by)) hit++;
            }
            string traitKey = TbTraitKeyOfNumber(w.TraitNumber) ?? "?";
            string until = w.Expiry == TbPerm ? "permanent(无时长)" : (w.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合结束撤)" : "untilPlayerTurnStart(施放者下个回合开始撤)");
            ctx.Log(by + "：`chosenAbility " + w.Ca + "`（" + (w.Ca == 40 ? "buffSelf" : "buffOthers") + " · addTrait(3) " + traitKey + "=" + w.TraitValue
                  + "（写入层数 " + TbInternalValue(w.TraitValue) + "）· " + until + "；结构化 B04 W2）⇒ 对 " + hit + "/" + targets.Count + " 个目标生效（owner=" + owner
                  + "；原版 `AbilityLogic__PlayAbility.c:1176-1372` + `CardScript__AddEffect.c:460-697` case3"
                  + (w.Expiry == TbPerm ? "；永久无到期动作" : "；到期走 CardScript__ClearEndOfTurnEffects.c:19-28 / OnTurnSetup.c:21-68 + RemoveEffect.c:43-47,92-116") + "）");
            return hit;
        }

        // ==========================================================================================
        //  三入口（由 StructuredAbilityPilot / EffectResolver 在既有 owner 链之前先问本波；命中即本波单 owner）
        // ==========================================================================================
        /// <summary>兵种关键词路：FireTriggerAt → ExecuteStructuredPilotKeyword。</summary>
        internal static int ExecuteStructuredTraitBuffKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredTraitBuffPlan plan;
            if (!TryGetStructuredTraitBuffPlan(carrier.Card, out plan) || plan.TacticLane || !TbKeywordMatchesPlan(keyword, plan)) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B04W2 结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredTraitBuffExecutionsForTest++;
            return RunStructuredTraitBuffRow(ctx, owner, carrier, plan, chosen, "结构化B04W2·" + plan.CardId + "·" + keyword);
        }

        /// <summary>兵种数值触发路：FireTriggerByNumber → ExecuteStructuredPilotTrigger（本波仅 SW10 trigger195）。</summary>
        internal static int ExecuteStructuredTraitBuffTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredTraitBuffPlan plan;
            if (!TryGetStructuredTraitBuffPlan(carrier.Card, out plan) || plan.TacticLane || plan.Keyword != null || plan.TriggerNumber != triggerNumber) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B04W2 结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredTraitBuffExecutionsForTest++;
            return RunStructuredTraitBuffRow(ctx, owner, carrier, plan, target, "结构化B04W2·" + plan.CardId + "·trigger" + triggerNumber);
        }

        /// <summary>战术/防御卡正文的结构化 addTrait：carrier=null；owner=出牌方。</summary>
        internal static int RunStructuredTraitBuffTacticBody(BattleContext ctx, int owner, CardDef card, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredTraitBuffPlan plan;
            if (!TryGetStructuredTraitBuffPlan(card, out plan) || !plan.TacticLane) return 0;
            StructuredTraitBuffExecutionsForTest++;
            return RunStructuredTraitBuffRow(ctx, owner, null, plan, chosen, by);
        }

        /// <summary>
        /// 战术/防御正文队列体的最外层分叉（EffectResolver.PlayTacticBodyDeferred 原调波2包装那一拍改调本方法）。
        /// 命中 B04 W2 → 结构化 addTrait；未命中/漂移/chosen 带 Synapse → 原样转回 B03 波2 包装（其再转费用/波1/B06/B02/旧路）。
        /// </summary>
        internal static void RunTacticBodyOpsWithTraitBuffOwner(BattleContext ctx, int p, CardDef card, CardInstance inst, List<EffectOp> ops, UnitState chosen,
                                                                 List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            if (StructuredTraitBuffOwnsTacticBody(card, chosen))
            {
                RunStructuredTraitBuffTacticBody(ctx, p, card, chosen, "结构化B04W2·" + (card != null ? (card.Id ?? card.Name) : "?") + "·tactic");
                return;
            }
            RunTacticBodyOpsWithStatCostBuffWave2Owner(ctx, p, card, inst, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }

        // ==========================================================================================
        //  Editor helper 探针（直接调同一个 TbApplyTrait；不计生产执行次数，不是任何卡行入口）
        // ==========================================================================================
        /// <summary>自检专用：给任意目标挂一条固定 addTrait（走真实 ApplyTraitEffect + TempBuff 到期机器）。用于白名单行没有的残骸拒收/布尔层数边界；⛔ 生产侧别调。</summary>
        public static bool StructuredTraitBuffApplyProbeForTest(BattleContext ctx, UnitState target, int traitNumber, int traitValue, int expiry, int owner, string tag)
        {
            if (ctx == null || target == null) return false;
            string code = string.IsNullOrEmpty(tag) ? "probe" : tag;
            var w = TbRow("PROBE:" + code, "B04W2 Probe " + code, false, null, 0, 30, 0, traitNumber, traitValue, expiry, 20);
            return TbApplyTrait(ctx, target, w, owner, "probe:" + code, "探针B04W2·" + code);
        }

        // ==========================================================================================
        //  会话477 · B04 W2 同 owner 续波 W7：WhileInPlay(20)/WhileInPlayVariable(240) 常驻纯 trait 光环 7 行 / 7 卡
        //    BL18 Bringer of Decay(240 · 敌方全体含督军 · Vulnerable 1)
        //    DA27 Ravenwing Talonmaster(240 · 己方随从/自身中 keywordFilter=10 Vehicle · Flank)
        //    SW25 Wolf Guard Battle Leader(240 · ta100 相邻的己方含督军 · Pack; SO doNotStack=1)
        //    UM106 Ferren Areios(240 · 己方随从含自身 · oathTripleActivation)
        //    SAU67 Damaged Plasmacyte(240 · ta100 相邻的己方含督军 · Regeneration 2)
        //    UM107 Whirlwind(240 · 其他己方含督军 · Sentry 2)
        //    UM93 Vico Therbeus(20 · 己方随从含自身 · oathInAllTurns)
        //
        //  原版第一权威（本轮现读；G=d:/2/tools/decomp_full/）：
        //   · 触发：G CardScript__UpdateWhileInPlay.c:18-24 → RawCardScript__UpdateWhileInPlay.c:12-20 连发 TriggerAbilities(raw,0x14=20) 与 (raw,0xf0=240)；
        //     BattleManagerSupport__BroadcastWhileInPlay.c:52-58 对 unitsInPlay 里 IsInPlay 且 HasWhileInPlayAbility 的每张卡调 CardScript__UpdateWhileInPlay；
        //     BattleManager__FinishResolvingAction.c:91 在每条顶层动作收尾广播 ⇒ 240 每动作重算，20 每次也重新走 AddEffect（同源同 buffType 已存在则由 AddEffect 幂等早退，见下）。
        //   · AbilityData 两格：RawCardScript__TriggerAbility.c:44-51 对 trigger==20 置 +0x40=1、对 trigger==240 置 +0x41=1。
        //   · 运行期 extrinsic（SO 里 extrinsic/extrinsicVariable 两列只是序列化残留，不可当运行期真值）：
        //     G AbilityLogic__PlayAbility.c:1182-1207（ca30 逐目标）：cVar4 = (+0x40==0) ? +0x41 : true；effect.extrinsic(+0x30)=cVar4；effect.extrinsicVariable(+0x31)=AbilityData+0x41；
        //     effect.enchantingCard(+0x18)=AbilityData.thisCard(+0x10)（光环来源单位）；effect.originalIsPlayer(+0xa0)=*(thisCard+0x40)=来源当时所属方。
        //     ⇒ 本表 7 行运行期一律 extrinsic=true；BL18/DA27/SW25/UM106 的 SO extrinsic 旗标只是静态快照（闸里逐格核对），SAU67/UM107/UM93 的 SO 两位为 0 但 trigger=240/20 同样在运行期被置为 extrinsic。
        //   · 同源幂等/重挂：同文件 :1208-1231 —— 新 effect.extrinsic==true 时先 AlreadyContainsEffect(target,new)：同源同形→跳过；
        //     否则 AddEffect。G CardScript__AddEffect.c:91-157：effect.extrinsic!=0 ⇒ ContainsExtrinsicEffectFrom(target, enchantingCard, buffType, +0x98)；
        //       · 已有同源同 buffType 记录且 extrinsicVariable==0（trigger20）⇒ :97-99 直接 return 0（不重复加、不改值）；
        //       · extrinsicVariable!=0（trigger240）：扫 activeEffects 找同源且 IsSameEffect 的；找到⇒return；否则 RemoveExtrinsicEffectsFrom(target,来源) 后重加（:112/:147）。
        //     G CardScript__AddEffect.c:521-556：case3 合并记录要求既有.extrinsic==0 && 新.extrinsic==0 ⇒ extrinsic 记录永不并入别的记录；本表每源每目标恰一条。
        //   · WhileInPlayVariable 目标池缩小：G AbilityLogic__PlayAbility.c:1237-1258 + :2819-2845（LAB_180820c60）：trigger240 时对 manager.unitsInPlay 里已不在此次 targets 内、
        //     但仍带着本来源 extrinsic 的单位，补一条 buffType 0xb(11) 效果；G CardScript__AddEffect.c:823-825 `case 0xb: RemoveExtrinsicEffectsFrom(card, effect.enchantingCard)` ⇒ 撤掉该来源的全部 extrinsic。
        //     trigger20 不跑这段（+0x41==0）；新进场合资格者下次广播时 AlreadyContainsEffect 为假 ⇒ 补加。
        //   · 来源被沉默(jam=130)：G RawCardScript__TriggerAbilities.c:41-45 + :212-223 —— 来源带 jam(0x82) 时跳过自身 cardAbilities；trigger240 的 CanTrigger 为假支 RemoveExtrinsicEffectsFrom(manager,thisCard,1)；
        //     G CardScript__AddEffect.c:84-89 对 enchantingCard 带 jam 的外来效果直接拒收；G CardScript__ReactToUnitJammed.c:48-51（别人被 jam）→ RemoveExtrinsicEffectsFrom + UpdateWhileInPlay(false)。本引擎对应口：ResolveJamUnit ④ RemoveExtrinsicEffectsFrom(jammed.Name) + ⑥ Auras.RefreshInPlayNumericAndKeywords；本账本在重算时只从「在场、存活、未 jam」的来源重建 ⇒ 被沉默来源的授予全部撤销且不再重挂。
        //   · 来源离场/回手/变形/被夺控：原版 ResolveDeadCard / BroadcastRemoveEffectsFrom / TransformUnit / RemoveAllExtrinsicEffects；本引擎这些路径最终调 Auras.Recompose 或窄口 Refresh，本账本按当前棋盘重算 ⇒ 来源不在棋盘即撤。
        //   · case3 的 trait 数值：G CardScript__AddEffect.c:468-568 对 extrinsic 新建记录（不合并），AddTraitSilently；tv==0 的纯存在词仍建记录（:499-502 无值闸）。
        //     本引擎用既有 ApplyTraitEffect(extrinsic:true) 建独立 TraitEffectRecord + AddKeyword（tv==0 规范成内部正层数 1，口径同 W2）；数值词按原值（vulnerable1 / regeneration2 / sentry2）。
        //   · doNotStack（G CardEffect.cs:74 "Don't stack bonuses"，+0x75）：全反编译只两处读 —— G CardScript__AddEffect.c:376（buffType 1/2/10 的数值合并条件）与 PlayerHand__AddHandEffect.c；
        //     buffType3 的 case3 合并不读它；同源去重本来就由 AlreadyContainsEffect/ContainsExtrinsicEffectFrom 完成（本表 SW25 doNotStack=1 仅作 SO 快照核对，不另造规则）。
        //   · 誓约两条 trait（1276/1278）：G CardScript__CanUseOathAbility.c:8/:16 读被激活牌自己的 HasCurrentTrait；本引擎旧模型落 OathAllTurnsGranted/OathTripleGranted 布尔（Auras.Recompose ②·b，由 desc 文本布尔驱动）。
        //     本账本改走 `_keywords`（oathinallturns / oathtripleactivation 已在 KeywordTable.Prefixes）+ 记录账；读点 RuleCore.OathActivationCap/OathAllTurns 改为「旧布尔 || HasCurrentTrait(该词)」，旧布尔仍留给非 W7 的旧层/合成夹具卡。EffectsToShow.IsExcludedOathTrait 本就排除这三词（原版 GetCardEffectsToShow.c:146-164），投影不出现在效果列表 = 原版一致。
        //   · 旧 Aura 文本层让路（⛔ 不双跑）：Auras.RecomposeCore ②·b 誓约授予循环与 ③ AuraSpecs 循环遇到本表 owned 来源跳过；CardDef.AuraSpecs / OathTripleActivation / OathInAllTurns 静态解析原样保留（旧解析断言仍查它们）。
        //     truth 漂移 ⇒ TryGetStructuredTraitAuraPlan=false ⇒ 不跳过 ⇒ 旧 Aura/Oath 层照旧接管；本账本同时撤掉自己残留的 W7 记录。重置 truth 后旧层自动让路。⛔ 绝不两个 owner 同时施加。
        //   · 账本：每源每目标一条 TraitEffectRecord{Extrinsic=true, StructuredW2=true, StructuredAuraKey=唯一键, TimingBits=0, Source=来源卡名}；不建 TempBuff。对账 = 现棋盘算期望边 → 逐目标比现有 W7 记录 → 多余/失配的按原版 RemoveEffect 语义摘、缺的 ApplyTraitEffect。重复 Recompose/Refresh 幂等（边已满足不动记录、不计数）。
        //   · 唯一 `_keywords` 减法：UnitState.RemoveTraitEffect 对 W7 记录调 RemoveStructuredTraitAuraKeywordContribution —— 只减该记录自己的 TraitValue（RemoveKeyword），降到 0 才 RemoveAll（连带 Purge 结构化记录）；卡面印的/别的来源记录那份不动。
        // ==========================================================================================
        const int TwTriggerWhileInPlay = 20;
        const int TwTriggerWhileInPlayVariable = 240;
        const string TwRecordKeyPrefix = "B477|";

        sealed class StructuredTraitAuraPlan
        {
            public StructuredTraitBuffRow Row;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
        }

        sealed class StructuredTraitAuraEdge
        {
            public string Key, Trait, SourceName, CardId;
            public int Value, TraitNumber;
        }

        /// <summary>W7 白名单 7 行 / 7 卡（truth 逐字段审计快照；selfcheck 对账）。字段复用 W2 审计行；Tactic=false/Keyword=null/Expiry=perm 仅作形状值。</summary>
        static readonly StructuredTraitBuffRow[] _structuredTraitAuraRows =
        {
            TbRow("BL18", "Bringer of Decay", false, null, 240, 30, 0, 480, 1, TbPerm, 10, enemy: 1, hero: 1, minions: 1),
            TbRow("DA27", "Ravenwing Talonmaster", false, null, 240, 30, 0, 460, 0, TbPerm, 10, friendly: 1, minions: 1, self: 1, keywordFilter: 10),
            TbRow("SW25", "Wolf Guard Battle Leader", false, null, 240, 30, 0, 610, 0, TbPerm, 100, friendly: 1, hero: 1, minions: 1),
            TbRow("UM106", "Ferren Areios", false, null, 240, 30, 0, 1278, 0, TbPerm, 10, friendly: 1, minions: 1, self: 1),
            TbRow("SAU67", "Damaged Plasmacyte", false, null, 240, 30, 0, 1030, 2, TbPerm, 100, friendly: 1, hero: 1, minions: 1),
            TbRow("UM107", "Whirlwind", false, null, 240, 30, 0, 1280, 2, TbPerm, 10, friendly: 1, hero: 1, minions: 1),
            TbRow("UM93", "Vico Therbeus", false, null, 20, 30, 0, 1276, 0, TbPerm, 10, friendly: 1, minions: 1, self: 1),
        };

        static readonly HashSet<string> _structuredTraitAuraDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredTraitAuraDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredTraitAuraDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B04-TB-W7] 白名单卡「" + cardId + "」的 truth 形状与 WhileInPlay 审计快照不符（" + why
                + "）⇒ 本卡整条回落旧 Aura/Oath 路（⛔ 不双跑、不半执行）。");
        }

        static StructuredTraitBuffRow FindStructuredTraitAuraRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredTraitAuraRows.Length; i++)
                if (string.Equals(_structuredTraitAuraRows[i].CardId, id, StringComparison.Ordinal)) return _structuredTraitAuraRows[i];
            return null;
        }

        public static int StructuredTraitAuraCountForTest { get { return _structuredTraitAuraRows.Length; } }
        public static string[] StructuredTraitAuraIdsForTest()
        {
            var ids = new string[_structuredTraitAuraRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredTraitAuraRows[i].CardId;
            return ids;
        }
        public static string StructuredTraitAuraKeyForTest(int traitNumber) { return TwTraitKeyOfNumber(traitNumber); }
        internal static bool StructuredTraitBuffOwnsAura(CardDef card)
        {
            StructuredTraitAuraPlan p;
            return TryGetStructuredTraitAuraPlan(card, out p);
        }
        public static bool StructuredTraitBuffOwnsAuraForTest(CardDef card) { return StructuredTraitBuffOwnsAura(card); }

        /// <summary>W7 新增 7 个 trait 号 → 本引擎 `_keywords` 规范键（小写，过 KeywordTable.Normalize）。</summary>
        static string TwTraitKeyOfNumber(int traitNumber)
        {
            switch (traitNumber)
            {
                case 460: return "flank";
                case 480: return "vulnerable";
                case 610: return "pack";
                case 1030: return "regeneration";
                case 1276: return "oathinallturns";
                case 1278: return "oathtripleactivation";
                case 1280: return "sentry";
                default: return null;
            }
        }
        /// <summary>规范键 → DefinedTrait 枚举名（只用于形状闸自证；大小写敏感）。</summary>
        static string TwDefinedEnumNameOfKey(string traitKey)
        {
            switch (traitKey)
            {
                case "oathtripleactivation": return "oathTripleActivation";
                case "oathinallturns": return "oathInAllTurns";
                default: return traitKey;
            }
        }
        static bool TwIsValuedTrait(string traitKey)
        {
            return traitKey == "vulnerable" || traitKey == "regeneration" || traitKey == "sentry";
        }

        /// <summary>SO 序列化残留的审计快照（truth buff.extrinsic/extrinsicVariable/doNotStack）。运行期 extrinsic 由 trigger∈{20,240} 决定，见头注。</summary>
        static bool TwSoFlagsOf(string id, out int ext, out int extVar, out int dns)
        {
            ext = 0; extVar = 0; dns = 0;
            switch (id)
            {
                case "BL18": ext = 1; return true;
                case "DA27": extVar = 1; return true;
                case "SW25": extVar = 1; dns = 1; return true;
                case "UM106": extVar = 1; return true;
                case "SAU67": case "UM107": case "UM93": return true;
                default: return false;
            }
        }

        /// <summary>B04 W7 严格形状闸：白名单 + live truth 与审计快照逐字段相等才 true；否则整行回落旧路。</summary>
        static bool TryGetStructuredTraitAuraPlan(CardDef card, out StructuredTraitAuraPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredTraitAuraRow(card.Id);
            if (w == null) return false;
            string traitKey = TwTraitKeyOfNumber(w.TraitNumber);
            if (string.IsNullOrEmpty(traitKey)) return false;
            if (w.Tactic || w.Keyword != null || w.Expiry != TbPerm || w.Ca != 30 || w.Pa != 0) return false;
            if (w.TriggerNumber != TwTriggerWhileInPlay && w.TriggerNumber != TwTriggerWhileInPlayVariable) { NoteStructuredTraitAuraDrift(card.Id, "表行 trigger 非 20/240"); return false; }
            if (w.Ta != 10 && w.Ta != 100) { NoteStructuredTraitAuraDrift(card.Id, "表行 ta 非 10/100"); return false; }
            if (w.MaxTargets != 0 || w.TargetSelectMethod != 0 || w.TraitsFilter != 0 || w.ExcludeTrait != 0) { NoteStructuredTraitAuraDrift(card.Id, "表行带裁剪/trait 过滤（本表无此形状）"); return false; }
            if (TwIsValuedTrait(traitKey) ? (w.TraitValue <= 0) : (w.TraitValue != 0)) return false;
            int soExt, soExtVar, soDns;
            if (!TwSoFlagsOf(w.CardId, out soExt, out soExtVar, out soDns)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredTraitAuraDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredTraitAuraDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredTraitAuraDrift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredTraitAuraDrift(card.Id, "ability 级 criteria 非空（带闸门条件不归本表）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredTraitAuraDrift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredTraitAuraDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredTraitAuraDrift(card.Id, "ca 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != w.Pa) { NoteStructuredTraitAuraDrift(card.Id, "playersAffected 漂移 " + lg.playersAffected + "≠" + w.Pa); return false; }
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredTraitAuraDrift(card.Id, "fm/chance/checkIfCasterInPlay 非零（fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay + "）"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredTraitAuraDrift(card.Id, "multiplier 非空（动态倍率不归本波）"); return false; }
            if (!TbCriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredTraitAuraDrift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredTraitAuraDrift(card.Id, "附带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null) { NoteStructuredTraitAuraDrift(card.Id, "buff 空"); return false; }
            if (b.buffType != 3) { NoteStructuredTraitAuraDrift(card.Id, "buffType=" + b.buffType + "（只做 addTrait=3）"); return false; }
            if (b.trait != w.TraitNumber || b.traitValue != w.TraitValue)
            { NoteStructuredTraitAuraDrift(card.Id, "trait/traitValue 漂移 " + b.trait + "/" + b.traitValue + " ≠ " + w.TraitNumber + "/" + w.TraitValue); return false; }
            if (!string.Equals(CardDef.DefinedTraitName(w.TraitNumber), TwDefinedEnumNameOfKey(traitKey), StringComparison.Ordinal))
            { NoteStructuredTraitAuraDrift(card.Id, "trait 号与规范键不一致 " + w.TraitNumber + " ↔ " + traitKey); return false; }
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredTraitAuraDrift(card.Id, "until* 非零（WhileInPlay 永久记录不带到时位）"); return false; }
            if (b.extrinsic != soExt || b.extrinsicVariable != soExtVar || b.doNotStack != soDns)
            { NoteStructuredTraitAuraDrift(card.Id, "SO extrinsic/extrinsicVariable/doNotStack 漂移 " + b.extrinsic + "/" + b.extrinsicVariable + "/" + b.doNotStack + " ≠ " + soExt + "/" + soExtVar + "/" + soDns); return false; }
            if (b.permanentBuff != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0 || b.newRace != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredTraitAuraDrift(card.Id, "permanentBuff/markOfChaos/daemonHost/mutation/newRace/triggerEnchantAnim 非零（特殊分类不归本表）"); return false; }
            if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0 || b.costChange != 0 || b.randomValueChange != 0)
            { NoteStructuredTraitAuraDrift(card.Id, "夹带数值变化（m=" + b.meleeAttackChange + " r=" + b.rangeAttackChange + " a=" + b.armourChange + " h=" + b.healthChange + " cost=" + b.costChange + " rnd=" + b.randomValueChange + "）；本表只做纯 addTrait"); return false; }
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.costValueOptions != 0)
            { NoteStructuredTraitAuraDrift(card.Id, "valueOptions 非零（动态值不归本表）"); return false; }
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)
                || (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)))
            { NoteStructuredTraitAuraDrift(card.Id, "buff 引用附魔/自定义文本非空"); return false; }
            plan = new StructuredTraitAuraPlan { Row = w, Logic = lg, CardId = card.Id };
            return true;
        }

        /// <summary>
        /// W7 的 ta100 相邻表 —— 逐句照原版 `MinionManager__GetAdjacentUnits.c:18-115`（W7 新读）：
        ///   · 载体是督军 ⇒ 左、右两条侧列各自的 [0]（贴督军那格）；
        ///   · 载体是随从 ⇒ 在它所在那条侧列的下标 i：先 [i+1]（外侧，若有），再 [i-1]（内侧）；`i==0` 时内侧那个就是督军本人（督军占位不算在两侧 List 里）。
        ///   · 原版两条列表都是稠密的（本引擎 `BoardSlots.SlotOf(side,0..3)` 格序 = 从贴督军往外），这里按非空稠密序取。
        /// ⚠️ 不复用 `TargetCriteriaEval.CandidateAdjacentTo`：它对「候选=督军」在 `DenseIndexOf(candidate)<0` 处提前 false（督军不属任一侧列），
        ///    会把 truth `includeHero=1` 的相邻督军漏掉（旧 Aura 文本层 `ForEachTarget → BoardSpec.AdjacentSlots` 反而含督军）。W7 在这里按原版补回；不改全局那条，免得动到 W2 已验收行。
        /// 返回 null = 载体不在该方棋盘（判不了）。
        /// </summary>
        static List<UnitState> TwAdjacentUnitsOriginal(BattleContext ctx, int owner, UnitState carrier)
        {
            if (ctx == null || ctx.Players == null || owner < 0 || owner > 1 || carrier == null) return null;
            var ps = ctx.Players[owner];
            var board = ps != null ? ps.Board : null;
            if (board == null) return null;
            var res = new List<UnitState>(2);
            if (ReferenceEquals(ps.Warlord, carrier) || carrier.IsWarlord)
            {
                for (int si = 0; si < 2; si++)
                {
                    int side = si == 0 ? BoardSlots.Left : BoardSlots.Right;
                    for (int i = 0; i < BoardSpec.SlotsPerSide; i++)
                    {
                        var x = board[BoardSlots.SlotOf(side, i)];
                        if (x == null) continue;
                        res.Add(x); break;
                    }
                }
                return res;
            }
            for (int si = 0; si < 2; si++)
            {
                int side = si == 0 ? BoardSlots.Left : BoardSlots.Right;
                var dense = new List<UnitState>(4);
                for (int i = 0; i < BoardSpec.SlotsPerSide; i++)
                {
                    var x = board[BoardSlots.SlotOf(side, i)];
                    if (x != null) dense.Add(x);
                }
                int idx = -1;
                for (int k = 0; k < dense.Count; k++) if (ReferenceEquals(dense[k], carrier)) { idx = k; break; }
                if (idx < 0) continue;
                if (idx + 1 < dense.Count) res.Add(dense[idx + 1]);
                if (idx > 0) res.Add(dense[idx - 1]);
                else if (ps.Warlord != null) res.Add(ps.Warlord);
                return res;
            }
            return null;
        }

        /// <summary>W7 目标解算（ta10 复用 B02 波3 同一 TargetCriteriaEval 路径；ta100 = TwAdjacentUnitsOriginal 相邻表 + 同一 TargetCriteriaEval.Matches 过滤其余格）。null=判不了。</summary>
        static List<UnitState> TwResolveTargets(BattleContext ctx, int owner, UnitState carrier, StructuredTraitAuraPlan plan)
        {
            if (ctx == null || carrier == null || plan == null || plan.Row == null || plan.Logic == null) return null;
            var w = plan.Row;
            if (w.Ta == 100)
            {
                var tc = plan.Logic.targetCriteria;
                if (tc == null) return null;
                var adj = TwAdjacentUnitsOriginal(ctx, owner, carrier);
                if (adj == null) return null;
                var adjSet = EnvActingCriteriaFromTruth(tc);
                if (adjSet == null) return null;
                adjSet.TargetsAffected = 10;   // 相邻资格已由原版相邻表给定；余下 friendly/enemy/includeHero/includeMinions/keywordFilter/... 全走同一个 Matches
                var keptAdj = new List<UnitState>(2);
                for (int i = 0; i < adj.Count; i++)
                {
                    var c = adj[i];
                    if (c == null || !c.IsAlive || keptAdj.Contains(c)) continue;
                    string gap;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, adjSet, c, null, carrier, null, out gap, sideOverride: owner, actingCard: null);
                    if (ok == null) { ctx.Log("结构化B04W7·" + plan.CardId + "：相邻候选判定不了（" + (gap ?? "null") + "）⇒ 不结算（不半执行）"); return null; }
                    if (ok.Value) keptAdj.Add(c);
                }
                return keptAdj;
            }
            if (w.Ta != 10) return null;
            var fake = new StructuredDamageHealWave3Plan
            {
                CardId = plan.CardId, Logic = plan.Logic, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = w.Ta, Keyword = null, TacticLane = false,
                Row = new StructuredDamageHealWave3Row
                {
                    CardId = plan.CardId, TriggerNumber = w.TriggerNumber, Keyword = null, Ca = w.Ca, Ta = w.Ta,
                    FriendlyUnits = w.FriendlyUnits, EnemyUnits = w.EnemyUnits, IncludeHero = w.IncludeHero, IncludeMinions = w.IncludeMinions,
                    ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = w.MaxTargets, TargetSelectMethod = w.TargetSelectMethod,
                    KeywordFilter = w.KeywordFilter, ExcludeRace = 0, TraitsFilter = w.TraitsFilter, ExcludeTrait = w.ExcludeTrait,
                },
            };
            return ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, null, fake);
        }

        static string TwSourceToken(UnitState src)
        {
            long id = src != null ? src.InstanceId : 0;
            if (id == 0 && src != null) id = 2000000L + src.PlayOrder;   // 纯夹具无实例号时退进场号（真对局/PlaceReady 都走 ctx.NewInstance，InstanceId>0）
            return id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// W7 光环对账（由 `Auras.RecomposeCore` 在每次 `Recompose` / `RefreshInPlayNumericAndKeywords` 的 ②·c = 旧 Aura ③ 迭代之前调用；全量/窄口都经过）。
        /// 期望边 = 当前棋盘上每个「在场、存活、非 jam」的 W7 来源按其 truth 行解出的目标；现有 = 各目标 `_traitEffects` 中带 `StructuredAuraKey` 的记录。
        /// 差量落地：多余的/键值失配的 → `RemoveTraitEffect`（W7 专用减账，见 UnitState partial 尾）；缺的 → `ApplyTraitEffect(extrinsic:true)` + 打标。
        /// 幂等：边已满足不重建、不重复计数（`StructuredTraitBuffExecutionsForTest` 只在真正新增一条 W7 记录时 +1，与 W2 41 行同族累计）。
        /// </summary>
        internal static void StructuredTraitBuffReconcileAura(BattleContext ctx)
        {
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2) return;
            var units = new List<UnitState>(24);
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p];
                if (ps == null) continue;
                var b = ps.Board;
                if (b != null)
                    for (int s = 0; s < b.Length; s++) { var u = b[s]; if (u != null && !units.Contains(u)) units.Add(u); }
                if (ps.Warlord != null && !units.Contains(ps.Warlord)) units.Add(ps.Warlord);
            }
            var desiredByTarget = new Dictionary<UnitState, List<StructuredTraitAuraEdge>>();
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var src = board[s];
                    if (src == null || src.Card == null || !src.IsAlive) continue;
                    StructuredTraitAuraPlan plan;
                    if (!TryGetStructuredTraitAuraPlan(src.Card, out plan)) continue;
                    if (src.HasCurrentTrait(KeywordTable.Jam)) continue;   // 来源被沉默 ⇒ 自身 WhileInPlay 能力不触发、已有 extrinsic 撤销（原版 TriggerAbilities + AddEffect 闸）
                    string traitKey = TwTraitKeyOfNumber(plan.Row.TraitNumber);
                    if (string.IsNullOrEmpty(traitKey)) continue;
                    int val = TbInternalValue(plan.Row.TraitValue);
                    var targets = TwResolveTargets(ctx, p, src, plan);
                    if (targets == null) { ctx.Log("结构化B04W7·" + plan.CardId + "：WhileInPlay 目标解算判不了 ⇒ 本来源本拍不结算（不半执行）"); continue; }
                    string token = TwSourceToken(src);
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var t = targets[i];
                        if (t == null || t.Card == null || !t.IsAlive) continue;
                        if (t.IsRemnant && !t.IsLeavingRemnant) continue;   // G CardScript__AddEffect.c:159-170：残骸不收 buffType3（addTrait）外来/内在效果
                        string key = TwRecordKeyPrefix + plan.CardId + "|" + token + "|" + traitKey + "|" + val;
                        List<StructuredTraitAuraEdge> lst;
                        if (!desiredByTarget.TryGetValue(t, out lst)) { lst = new List<StructuredTraitAuraEdge>(2); desiredByTarget[t] = lst; }
                        bool dup = false;
                        for (int k = 0; k < lst.Count; k++) if (lst[k].Key == key) { dup = true; break; }
                        if (dup) continue;
                        lst.Add(new StructuredTraitAuraEdge { Key = key, Trait = traitKey, SourceName = src.Name, CardId = plan.CardId, Value = val, TraitNumber = plan.Row.TraitNumber });
                    }
                }
            }
            int removed = 0, added = 0;
            for (int ui = 0; ui < units.Count; ui++)
            {
                var u = units[ui];
                if (u == null) continue;
                List<StructuredTraitAuraEdge> want;
                desiredByTarget.TryGetValue(u, out want);
                var existing = new List<UnitState.TraitEffectRecord>(2);
                var recs = u.TraitEffects;
                for (int i = recs.Count - 1; i >= 0; i--)
                {
                    var r = recs[i];
                    if (r != null && !string.IsNullOrEmpty(r.StructuredAuraKey)) existing.Add(r);
                }
                if ((want == null || want.Count == 0) && existing.Count == 0) continue;
                var pending = new Dictionary<string, StructuredTraitAuraEdge>(StringComparer.Ordinal);
                if (want != null) for (int i = 0; i < want.Count; i++) pending[want[i].Key] = want[i];
                for (int i = 0; i < existing.Count; i++)
                {
                    var r = existing[i];
                    StructuredTraitAuraEdge e;
                    if (pending.TryGetValue(r.StructuredAuraKey, out e) && r.Trait == e.Trait && r.TraitValue == e.Value && r.Extrinsic && r.TimingBits == 0 && r.BuffType == UnitState.BuffTypeAddTrait)
                    {
                        pending.Remove(r.StructuredAuraKey);   // 已满足：原版 AlreadyContainsEffect/IsSameEffect ⇒ 不重加、不改戳
                    }
                    else
                    {
                        if (u.RemoveTraitEffect(r)) removed++;
                    }
                }
                foreach (var kv in pending)
                {
                    var e = kv.Value;
                    var nr = u.ApplyTraitEffect(e.Trait, e.Value, buffType: UnitState.BuffTypeAddTrait, stackType: -1, source: e.SourceName,
                                                extrinsic: true, markOfChaosType: 0, daemonHostType: 0, timingBits: 0, origin: default(UnitState.EffectOrigin), permanent: false);
                    if (nr == null) continue;
                    nr.StructuredW2 = true;
                    nr.StructuredAuraKey = e.Key;
                    StructuredTraitBuffExecutionsForTest++;
                    added++;
                }
            }
            if (added > 0 || removed > 0)
                ctx.Log("结构化B04W7·WhileInPlay 光环对账：新增 " + added + " 条 extrinsic addTrait 记录，撤销 " + removed + " 条（原版 RawCardScript__UpdateWhileInPlay.c:12-20 + AbilityLogic__PlayAbility.c:1182-1258 + CardScript__AddEffect.c:91-157,460-568）");
        }
    }
    // ==========================================================================================
    //  W2 结构化 addTrait 记录的原版强制清除同步（同一文件追加；⛔ 不另建第二本状态账）
    //  原版除 until* 到期外，若干 trait 自带强制清除：blind OnTurnEnd（G CardScript__OnTurnEnd.c:130-134，
    //  +0x56 在己方 OnTurnStart 置位 → 该回合末 RemoveActiveEffect(blind)+RemoveTrait(blind)）；markerlight 回合末
    //  （同上 :138-143 +0x57）；camouflage 攻击后、stealth 攻击/指定后等。本引擎对应清除口统一为 UnitState.RemoveAll(keyword)。
    //  W2 的 ApplyTraitEffect 记录/TempBuff 若只靠自身到期会晚于原版关键词清除而残留成孤儿账（TraitEffectValue/展示残留，
    //  再施加会与旧值合并）。⇒ RemoveAll 同物理行尾调本方法：只清 StructuredW2=true 且 Trait==keyword 的记录，并摘掉引用它们的
    //  本引擎 TempBuff（关键词本体已被 RemoveAll 摘掉，不再 RemoveKeyword/不发 Expire 二次动作）。legacy 记录 StructuredW2=false 不受影响。
    // ==========================================================================================
    public partial class UnitState
    {
        internal int PurgeStructuredTraitBuffRecords(string keyword)
        {
            if (string.IsNullOrEmpty(keyword) || _traitEffects.Count == 0) return 0;
            int removed = 0;
            for (int i = _traitEffects.Count - 1; i >= 0; i--)
            {
                var r = _traitEffects[i];
                if (r == null || !r.StructuredW2 || r.Trait != keyword) continue;
                for (int j = _buffs.Count - 1; j >= 0; j--)
                {
                    var b = _buffs[j];
                    if (b != null && ReferenceEquals(b.TraitRec, r)) _buffs.RemoveAt(j);
                }
                _traitEffects.RemoveAt(i); removed++;
            }
            return removed;
        }

        /// <summary>
        /// 会话477 B04 W7：结构化 extrinsic 光环记录（`StructuredAuraKey` 非空）被 `RemoveTraitEffect` 摘除时的**唯一减账口**。
        /// `RemoveTraitEffect` 已把记录从 `_traitEffects` 摘掉；这里把这条记录当初经 `ApplyTraitEffect→AddKeyword` 加进 `_keywords` 的那份
        /// `TraitValue` **只减一次**（`RemoveKeyword`：仍大于 0 ⇒ 精确减并保留卡面/其它来源的份；降到 ≤0 ⇒ `RemoveAll` 整词摘除并 Purge 同词的结构化记录）。
        /// ⛔ 对非 W7 记录（`StructuredAuraKey` 空）不走本口，旧行为不变。仅由 `RuleCore.RemoveTraitEffect` 调用；W7 对账删除也走 `RemoveTraitEffect`。
        /// </summary>
        internal void RemoveStructuredTraitAuraKeywordContribution(TraitEffectRecord rec)
        {
            if (rec == null || string.IsNullOrEmpty(rec.Trait)) return;
            string kw = rec.Trait;
            int v = rec.TraitValue > 0 ? rec.TraitValue : 0;
            if (v > 0) RemoveKeyword(kw, v);   // now>0：只减这一份；now<=0：RemoveAll(kw)（非 silent：fast/flank 重算 + TraitRev++）→ Purge 结构化记录
            if (_traitEffects.Contains(rec)) _traitEffects.Remove(rec);   // now>0 分支 RemoveKeyword 不摘记录 ⇒ 这里摘；Purge 已摘则为空操作
        }
    }
}
