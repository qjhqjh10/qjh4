// StructuredAbility_AtomComposer_EnchantBuff.cs — 会话511 · Wave4 · bt12/15「附魔文本型活性 buff」通用 owner（B548ENCHBUF）
//
// ── 定位（无卡号白名单；只认 truth/runtime 封闭形状）───────────────────────────────────────────────────────────
//   普通打出的战术牌（cardType=20 · 唯一 normal ability trigger=0 ThisCardPlayed）的全部 logic 行都是
//   `chosenAbility=30 buffOthers`，且 `buffEffect.buffType ∈ {12 enchantment, 15 singleUseEnchantment}`、带非空
//   `buffEffect.enchantment` 模板 PPtr。整卡由本 owner 一次接管：解算每行目标 → 逐个调用既有唯一挂载原语
//   `Enchantments.Attach`（= 原版 CardScript.AddEffect → CardScript.AddEnchantment）。不另造附魔表/状态机/到期器。
//   入口只接在 `StructuredAbility_AtomEngine.cs` 的 `TryExecuteStructuredAtomTactic`（旧 v1–v23 行组合器 / D2a / D2b 之后）；
//   并在 `EffectResolver.PlayTacticCore` 的旧「打出即挂」钩子处对已认领卡让路（同 W5 先例，防同拍双挂）。
//   不接关键词/单位触发（GOF91 trigger20、SOR* pray trigger655）、不接 ca260（SW56/GOF56：立刻触发模板而非挂载）、
//   不接 ca40/50/60/0 残键行、不接主动/替代能力、不接手牌目标 ta50（DA42 有专属链）。以上一律 NotMine 交旧路。
//
// ── 原版实读（第一权威 d:/2/tools/decomp_full；字段偏移对照 d:/2/tools/il2cpp_out/dump.cs）──────────────────────
//   · `AbilityLogic__PlayAbility.c:1176-1262`：iVar8(chosenAbility) ∈ {0x1e=30,0x1f=31} 支逐目标：
//       `CardEffect__GetNewInstanceOfThisEffect(logic.buffEffect)` → `AbilityLogic__AdjustCardEffect` →
//       写回 `enchantingCard(+0x18)=AbilityData.thisCard`、`originalIsPlayer(+0xa0)`、`baseEnchantmentCard(+0x98)`、
//       `enchantmentCardId(+0xa4)`；`extrinsic(+0x30) = AbilityData.whileInPlay(+0x40) || whileInPlayVariable(+0x41)`、
//       `extrinsicVariable(+0x31)=whileInPlayVariable` → `BattleManager__AddEffect(target, newEffect, …)`。
//       **普通手牌打出的战术**（不在场、非常驻触发）⇒ whileInPlay=false/whileInPlayVariable=false ⇒ extrinsic=false
//       ⇒ `CardScript__AddEffect.c:86-135` 的 AlreadyContainsEffect 去重块**不进入**（不去重、不合并；每次打出各挂一条）。
//       该支只读 `EffectLogic +0x50 buffEffect`；同行 damage/heal/handBuff/manaBuff/summon 一概不读（Ghidra 分支正文实读）。
//   · `CardScript__AddEffect.c:68-82`：目标 cardState(+0x228) ∈ {waitingToDie=5, inCemetery=6, removedFromGame=11} ⇒ LogWarning + return。
//     `:113-133`：target `+0x65`(isRemnant 冻结快照)≠0 且 buffType 不是 1(healthChange≠0) / 90 时 ⇒ LogWarning + return（bt12/15 拒收残骸）。
//     `:823-829`：case 0xc(12) 与 case 0xf(15) **共用一句** `CardScript__AddEnchantment(param_1,param_2)`；
//     bt12/15 在 AddEffect 不消费 outer 的 melee/range/armour/health/cost/random、trait/traitValue、markOfChaosType 等列。
//     `:830` case 0x10(16 choice) 是另一条内联支 —— 本 owner 不接 16。
//   · `CardScript__AddEnchantment.c:22-91`：`effect.enchantment(+0x88)` 空 ⇒ LogWarning+return；否则建记录 {enchantmentCard,
//     id=bm.enchatmentsUsed(+0x4e4)}、bm.UsedEnchantment()（流水号+1）、追加 activeEnchantments(+0x110) 与 activeEffects(+0x108)、
//     `ActivateTraitsOnSummonOrEnchantment(carrier,false,true)`；**不按模板/来源去重、不合并**。
//   · 到期：`CardScript__ClearEndOfTurnEffects.c:19-33` 扫 activeEffects 中 `untilEndOfTurn(+0x32)≠0` → `SendRemoveEffect(effect,3)`。
//     本引擎唯一到期口 = 既有 `RuleCore.EnqueueSpecialBuffEndOfTurnEnchantmentRemovals`（回合末 action61）→ `Enchantments.EnqueueRemove/Remove`。
//     ⚠️ untilPlayerTurnStart(+0x33)/untilEnemyTurnStart(+0x34)/untilFollowingPlayerTurnStart(+0x35)/untilNextAttack(+0x36) 的
//       清理在 `CardScript__OnTurnSetup.c:29/71/90` / `ResolveUnitAttacked.c:85`；本引擎 ActiveCardEffect 未建这四档 → 封闭闸拒认（不让它们被静默降级成永久）。
//   · bt15 singleUse：`EntityScript__SpendEnchantment.c:35-60` 只对 buffType==0xf(15) 且 !usedEnchantment(+0x92) 置 used=1；
//     `EntityScript__IsSpentEnchantment.c` 全花光则跳过。本引擎 `Enchantments.Attach(buffType:15)` 写 BuffType=15/Used=false，
//     `Enchantments.Spend/AllSpent` 为既有唯一消费口（本 owner 不另写花费逻辑）。bt12 不进 Spend。
//   · 目标（W5 已实读的 GetTargets，本 owner 沿用同口径）：ta120 friendlyHero → `WarlordOfSide(ctx, owner)`（其余筛选格不进常规筛）；
//     ta30 → 玩家点定 chosen 本人。
//   · `BattleManager__AddEffect.c`：原版此处只入队 BattleAction(0xf)，由 ResolveAddEffect → CardScript.AddEffect 执行；
//     其中仅 buffType16/17 会改写成 bm.cardChosenInSelection(+0x2e8)。engine 各结构化挂载 owner 一律同步 Attach（W5 先例）。
//
// ── truth 封闭形（live CardAbilitiesTruth.Find；逐字段；JsonUtility 缺席物化成零 ⇒ 按值判）───────────────────────────
//   · tc.cardType==20、keyword==0、hasActiveAbility/hasAlternativeAbility==0、cardTraits 空、targeted∈{0,1}、maxTargets∈{0,1}
//   · abilities 恰 1 条；ability.trigger==0/triggerValue==0/priority==0/abilityContext==0/randomAbilityChoice==0；
//     acting/target/board/multiCount criteria 严格中性（AtomRowComposerCriteriaStrictNeutral）。
//   · logic 行数>=1，**每一行**都须通过下面的 ca30 attach 行闸（任一行不过 ⇒ 整卡 NotMine，零半执行）：
//       chosenAbility==30；playersAffected∈{0,10}（ca30 分支不读，休眠观测值）；furtherMultiplier==0；chanceOfHappening==0；
//       checkIfCasterInPlay==0；multiplier 严格中性；targetCriteria 恰为已审计封闭形之一：纯形（仅 targetsAffected∈{30,120}、其余全中性），或 ta30 点定友军形 {ta30,friendlyUnits1,includeMinions1,maxTargets1}（ASH72）。
//       buff：buffType∈{12,15}；enchantment{m_FileID==0,m_PathID≠0}；effectText 非空（只作表现键，不参与规则）；effectName 空；
//             untilEndOfTurn∈{0,1} 且其余四个 until*==0；extrinsic/extrinsicVariable/permanentBuff/doNotStack/triggerEnchantAnim ==0；
//             trait/traitValue/newRace/daemonHostType/mutationType==0；六项数值增量与其 valueOptions==0；
//             markOfChaosType==0，或恰为 bt15 ∧ markOfChaosType==50（ASH72 观测休眠形；AddEnchantment 不读它）。
//       —— 以上非零字段一律 Rejected，不静默丢弃。
//   · 同行休眠兄弟块（只入闸/投影/快照，⛔ 执行体绝不读取施加）：
//       damage 中性，或观测到的区间随机残形 {valueOptions==0, damageType==5, 0<minDamage<=maxDamage}（ASH72 实读 damage{2..4,type5,vo0}，ca30 不读）；
//       heal/handBuff/summon 必须中性（AtomRowComposerHandBuffNeutral / PilotTruthHealNeutral / PilotTruthSummonNeutral）；
//       manaBuff 中性，或观测到的信仰造能残形 {friendlyPlayer==1, createMana==1, faithMana==1, manaAmount>0, 其余 8 格全 0}
//         （SOR57 实读 manaBuff{5,friendly,create,faith}；ca30 只读 buffEffect ⇒ 不涨信仰/不改能量；卡面亦无此法）。
//
// ── runtime 投影（CardDef；truth 过闸后才判；不符 ⇒ kit.Drift 一次并拒认，零计数零状态零 RNG）────────────────────
//   · Id/Name 与 truth 一致；CardType==20、IsUnit==false、SpellType==0、HasActiveAbility/HasAlternativeAbility==0、Targeted==truth.targeted；
//   · TriggerAbilityIndices 恰为 truth 行序 (Ab=0,Lg=i,Trigger=0,TriggerValue=0,Ca=30,Pa=行 playersAffected)；
//   · AbilityTargetCriteriaVersioned；每行 AbilityTargetCriteriaAt(0,i) 非空、SelectFromChooseResolution==0、与 truth 逐格一致（D2a 同一比较器）；
//   · 附魔授予投影 `Enchantments.GrantedEnchantmentRowsOf(card)`（cards_engine `enchantment` 列）非空、行数==logic 行数；
//     逐行恰一条 {Trigger==0, BuffType==truth buffType, TargetsAffected==truth ta, AbilityIndex==0, LogicIndex==i, ChosenAbility==30, TemplateCardId 非空}；
//     TemplateToken 取自此运行期投影行（truth 只带 PathID；PPtr→uniqueId 的映射由生成器保证，Core 不另建表）。
//
// ── 计数（独立 OwnerAuditKit，tag B548ENCHBUF；不读写 _atomKit / D2a / D2b / W5 计数）────────────────────────────
//   executions=整卡认领执行次数 · rows=已执行 logic 行数 · targets=各行解算到的候选目标数 · attached=Enchantments.Attach 成功条数 ·
//   refused=原版 AddEffect 守卫/原语拒收的目标数（非存活/残骸/Attach 返回 null）· templateMissing=运行期模板查不到的行数（照原版 LogWarning 不挂）。
//   fired（返回给调用方）= attached 总数。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string EnchBuffTag = "B548ENCHBUF";
        internal const int EnchBuffCaBuffOthers = 30;
        internal const int EnchBuffCardTypeTactic = 20;
        internal const int EnchBuffTaChosen = 30;
        internal const int EnchBuffTaFriendlyHero = 120;
        internal const int EnchBuffBuffTypeEnchantment = 12;
        internal const int EnchBuffBuffTypeSingleUse = 15;
        // 🔴 会话511 紧急收口（主对话裁定）：生产接管总闸 = 关。全量 RuleEngineTest 17368→17363 的 5 红全部来自过早接管 SW46(t726)/ASH72(t80)：
        //   现有下游非环境模板派发口 B478/B478R4 只服务 W5 白名单 `StructuredSpecialBuffTemplateDispatchEnabled(tmpl)`；B466 只扫 spellType200 环境模板；
        //   B115 `RunEnchantmentLogicRows*` 只执行已被既有 FireTriggerByNumber/keyword 送达的行，并不自带这 7 张 spellType0 模板的事件接入。
        //   ⇒ 7 张候选模板无一能被证明由现有执行器真实派发。按「先挂载不管下游」接管会吞掉旧正文近似路（PersistentEffects/when 伤害、backlash/Fx）＝做少。
        //   故生产认领/接管/旧钩子让路全部恒 false（零计数零 Drift，旧路照旧）；truth/runtime 封闭闸、运行期投影、Attach 执行体原样保留，仅供 ForTest 直接执行入口的 L1 能力候选。
        //   将来某模板获得真实派发接线后，只需把该模板形状纳入下方能力闸并重跑全量；⛔ 不是卡号白名单。
        //
        // 🆕 会话514（下游派发接线；逐模板封闭形取证后才放行）：
        //   总闸打开，但**生产整卡认领还须逐行模板通过 `EnchBuffTemplateDispatchProven(tmpl)`**（按运行期模板形状分类，无卡号/模板 id 白名单）。
        //   已证放行的模板封闭形（每条均有原版反编译 + 镜像 ownerprobe 真事件读数，见 _tmp_view/s514_agents/enchant/报告.md）：
        //     · `slay_heal_excess_mark`（EC38 的 t120）：Slay(120) 关键词路 FireTriggerAt→RunEnchantmentLogicRowsByKeyword→B115：ca20 治载体 2；ca40→ApplyAbilityBuff case8 给载体一份 markOfChaosType30（Dark Pact of Excess）。
        //     · `death_codex_all_friendly`（UM113 的 t80）：Backlash→ThisUnitDeath(80) 死亡关键词路→B115 ca410→RunTriggerCodexRowOfEnchantment 给全部友方（含督军/部队）各排一条真 codex 触发。
        //     · `rage_followup_damage`（SOR57 的 t130）：Penitence→Rage(130) 受伤关键词路→B115 ca320 RunFollowAfterResolutionRow→既有 410 sink→本模板 ab1 ca10→对至多 2 个随机敌方部队各 1 伤（mana/faith 残键不读）。
        //     · `turnstart_elixir_to_hand`（EC51 的 t31）：新增最小事件接线 RunEnchantBuffTurnStartPlayerPass（RuleCore.BeginTurnCore 的 turn_start 段，只认这一封闭形）→既有 B115 ca100→从 6 张 Combat Elixir 里随机 1 张进手。
        //   仍未放行（模板形状不满足任何已证形 ⇒ 整卡 NotMine，旧路逐字照旧）：
        //     · GOF106 t300 Mob ca40 带 untilPlayerTurnStart=1：B115→ApplyAbilityBuff case1 不登记到期项；实测 +1 攻击跨自己下个回合开始仍在且重复触发叠加（旧正文路会到期撤销）＝做错。
        //     · SW46 t726 TriggeredFerocity：引擎无任何 726 发射点（只有名字表/WhenEvent 名）；直接挂载后真 UseAlternative(ferocity) 无事发生；旧正文路另有 PersistentEffects 近似（RuleEngineTest 旧断言钉着它）。
        //     · ASH72 t80 ThisUnitDeath ca140 return-to-hand：B115 RunRecallToOwnerHandRowOfEnchantment 只收存活 chosen，死亡触发时无目标且载体已倒；实测模板不派人回手（旧正文 FxOps 能回手）＝做少。
        internal const bool EnchBuffProductionTakeoverEnabled = true;
        internal const string EnchBuffKindSlayHealMark = "slay_heal_excess_mark";
        internal const string EnchBuffKindDeathCodex = "death_codex_all_friendly";
        internal const string EnchBuffKindRageFollowUp = "rage_followup_damage";
        internal const string EnchBuffKindTurnStartElixir = "turnstart_elixir_to_hand";

        static readonly OwnerAuditKit _enchBuffKit = new OwnerAuditKit(EnchBuffTag, "*", "executions", "rows", "targets", "attached", "refused", "templateMissing");

        public static int StructuredEnchantBuffExecutionsForTest { get { return _enchBuffKit.Get("executions"); } }
        public static int StructuredEnchantBuffRowsForTest { get { return _enchBuffKit.Get("rows"); } }
        public static int StructuredEnchantBuffTargetsForTest { get { return _enchBuffKit.Get("targets"); } }
        public static int StructuredEnchantBuffAttachedForTest { get { return _enchBuffKit.Get("attached"); } }
        public static int StructuredEnchantBuffRefusedForTest { get { return _enchBuffKit.Get("refused"); } }
        public static int StructuredEnchantBuffTemplateMissingForTest { get { return _enchBuffKit.Get("templateMissing"); } }
        public static int StructuredEnchantBuffDriftRejectsForTest { get { return _enchBuffKit.DriftRejects; } }
        public static string StructuredEnchantBuffCountersForTest() { return _enchBuffKit.CountersText(); }
        public static void ResetStructuredEnchantBuffForTest() { _enchBuffKit.Reset(); }

        internal sealed class StructuredEnchantBuffRow
        {
            public int AbilityIndex, LogicIndex, Ca, PlayersAffected, BuffType, UntilEndOfTurn, MarkOfChaosType, TargetsAffected;
            public int DormantDamageMin, DormantDamageMax, DormantManaAmount;
            public long PathId;
            public string EffectText, TemplateToken;
            public bool DormantFaithMana;
        }

        internal sealed class StructuredEnchantBuffPlan
        {
            public string CardId, Name;
            public int CardType, Targeted;
            public StructuredEnchantBuffRow[] Rows;
        }

        /// <summary>只读快照（DATA 断言/诊断；不参与执行、不触计数；不暴露可写引用给产品）。</summary>
        public sealed class StructuredEnchantBuffSnapshot
        {
            public string CardId, Name;
            public int CardType, Targeted, Rows;
            public int[] Ca, PlayersAffected, BuffType, UntilEndOfTurn, MarkOfChaosType, TargetsAffected, DormantDamageMin, DormantDamageMax, DormantManaAmount;
            public bool[] DormantFaithMana;
            public string[] EffectText, TemplateToken;
        }

        // ── truth 闸辅助 ──────────────────────────────────────────────────────────────────────────────
        static bool EnchBuffStrArrayEmpty(string[] a) { return a == null || a.Length == 0; }
        static bool EnchBuffIntArrayEmpty(int[] a) { return a == null || a.Length == 0; }

        /// <summary>targetCriteria 只收两个已审计封闭形（原版 GetTargets ta30/ta120 直接取点定/本方督军，其余筛选格不进常规筛）：
        ///   ① 纯形：仅 targetsAffected=ta，其余全中性（EC38/UM113 ta30 · EC51/GOF106/SOR57/SW46 ta120 等）；
        ///   ② 点定友军形：ta30 ∧ friendlyUnits=1 ∧ includeMinions=1 ∧ maxTargets=1，其余全中性（ASH72 实读；只是点选提示，不改收件人=chosen）。</summary>
        static bool EnchBuffCriteriaAllowed(CardAbilitiesTruth.CriteriaDto c, int ta)
        {
            if (c == null) return false;
            if (c.targetsAffected != ta) return false;
            bool friendlyMinionChosen = ta == EnchBuffTaChosen && c.friendlyUnits == 1 && c.includeMinions == 1 && c.maxTargets == 1;
            if (!friendlyMinionChosen && (c.friendlyUnits != 0 || c.includeMinions != 0 || c.maxTargets != 0)) return false;
            if (c.enemyUnits != 0 || c.includeHero != 0 || c.includeSpells != 0) return false;
            if (c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return false;
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return false;
            if (c.traitsFilter != 0 || c.conditionsFilter != 0 || c.excludeTrait != 0 || c.excludeCondition != 0) return false;
            if (c.targetSelectMethod != 0) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return false;
            if (!EnchBuffStrArrayEmpty(c.filterSpecificCards) || !EnchBuffIntArrayEmpty(c.excludeEnchantments)) return false;
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return false;
            if (!Chd2aCountCriteriaNeutral(c.countCriteria)) return false;
            return true;
        }

        /// <summary>同行休眠兄弟块闸（只入闸；返回 null=中性或已审计封闭残形，非 null=拒认原因）。</summary>
        static string EnchBuffDormantSiblingsWhy(CardAbilitiesTruth.LogicDto lg, StructuredEnchantBuffRow r)
        {
            r.DormantDamageMin = r.DormantDamageMax = r.DormantManaAmount = 0; r.DormantFaithMana = false;
            // damage：中性 或 ASH72 观测残形 {vo0, type5, 0<min<=max}
            if (!PilotTruthDamageNeutral(lg.damage))
            {
                var d = lg.damage;
                if (d.valueOptions != 0) return "休眠 damage.valueOptions=" + d.valueOptions + "≠0";
                if (d.damageType != 5) return "休眠 damage.damageType=" + d.damageType + "≠5（只收区间随机残形）";
                if (d.minDamage <= 0 || d.minDamage > d.maxDamage) return "休眠 damage{" + d.minDamage + ".." + d.maxDamage + "} 非正区间";
                r.DormantDamageMin = d.minDamage; r.DormantDamageMax = d.maxDamage;
            }
            if (!PilotTruthHealNeutral(lg.heal)) return "ca30 attach 行夹带非中性 heal（不归封闭残形）";
            if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) return "ca30 attach 行夹带非中性 handBuff（不归封闭残形）";
            if (!PilotTruthSummonNeutral(lg.summon)) return "ca30 attach 行夹带非中性 summon";
            // manaBuff：中性 或 SOR57 观测残形 {friendly, create, faith, amount>0, 其余全 0}
            if (!PilotTruthManaNeutral(lg.manaBuff))
            {
                var m = lg.manaBuff;
                if (m.friendlyPlayer != 1 || m.createMana != 1 || m.faithMana != 1) return "休眠 manaBuff 非 {friendlyPlayer=1,createMana=1,faithMana=1}";
                if (m.enemyPlayer != 0 || m.refillMana != 0 || m.untilEndOfTurn != 0 || m.psychicMana != 0 || m.plasmaMana != 0 || m.spiritStoneMana != 0 || m.questPoints != 0)
                    return "休眠 manaBuff 夹带其它能量格（enemy/refill/untilEndOfTurn/psychic/plasma/spiritStone/quest）";
                if (m.manaAmount <= 0) return "休眠 manaBuff.manaAmount=" + m.manaAmount + "≤0";
                r.DormantManaAmount = m.manaAmount; r.DormantFaithMana = true;
            }
            return null;
        }

        /// <summary>bt12/15 attach 的 outer buff 封闭闸（返回 null=吻合；r 带出模板指针/时限/休眠观测值）。</summary>
        static string EnchBuffOuterBuffWhy(CardAbilitiesTruth.BuffDto b, StructuredEnchantBuffRow r)
        {
            if (b == null) return "buff 缺席";
            int bt = b.buffType;
            if (bt != EnchBuffBuffTypeEnchantment && bt != EnchBuffBuffTypeSingleUse) return "buffType=" + bt + "∉{12,15}";
            if (b.enchantment == null) return "enchantment 指针缺席";
            if (b.enchantment.m_FileID != 0) return "enchantment.m_FileID=" + b.enchantment.m_FileID + "≠0";
            if (b.enchantment.m_PathID == 0) return "enchantment.m_PathID=0";
            if (string.IsNullOrEmpty(b.effectText)) return "effectText 空（文本型附魔须有表现键）";
            if (!string.IsNullOrEmpty(b.effectName)) return "effectName 非空 " + b.effectName;
            if (b.untilEndOfTurn != 0 && b.untilEndOfTurn != 1) return "untilEndOfTurn=" + b.untilEndOfTurn + "∉{0,1}";
            if (b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
                return "untilPlayerTurnStart/untilEnemyTurnStart/untilFollowingPlayerTurnStart/untilNextAttack 非零（ActiveCardEffect 未建这四档到期器，拒认不降级）";
            if (b.extrinsic != 0 || b.extrinsicVariable != 0) return "truth extrinsic/extrinsicVariable 非零（本封闭形只收普通手牌打出：运行期两者恒 false）";
            if (b.permanentBuff != 0 || b.doNotStack != 0) return "permanentBuff/doNotStack 非零";
            if (b.triggerEnchantAnim != 0) return "triggerEnchantAnim 非零";
            if (b.trait != 0 || b.traitValue != 0) return "outer trait/traitValue 非零（AddEffect case12/15 不施加 outer trait）";
            if (b.newRace != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "outer newRace/daemonHostType/mutationType 非零";
            if (b.markOfChaosType != 0 && !(bt == EnchBuffBuffTypeSingleUse && b.markOfChaosType == 50)) return "markOfChaosType=" + b.markOfChaosType + " 不在 {0} ∪ {bt15:50}";
            if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0 || b.costChange != 0 || b.randomValueChange != 0)
                return "outer 数值增量非零（case12/15 不消费；未纳入休眠封闭形）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.costValueOptions != 0)
                return "outer valueOptions 非零";
            r.BuffType = bt; r.UntilEndOfTurn = b.untilEndOfTurn; r.MarkOfChaosType = b.markOfChaosType; r.PathId = b.enchantment.m_PathID; r.EffectText = b.effectText;
            return null;
        }

        static string EnchBuffRowWhy(CardAbilitiesTruth.LogicDto lg, int ai, int li, StructuredEnchantBuffRow r)
        {
            r.AbilityIndex = ai; r.LogicIndex = li; r.Ca = lg.chosenAbility;
            if (lg.chosenAbility != EnchBuffCaBuffOthers) return "chosenAbility=" + lg.chosenAbility + "≠30";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected=" + lg.playersAffected + "∉{0,10}";
            if (lg.furtherMultiplier != 0) return "furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay≠0";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "multiplier 非严格中性";
            var c = lg.targetCriteria;
            int ta = c != null ? c.targetsAffected : -1;
            if (ta != EnchBuffTaChosen && ta != EnchBuffTaFriendlyHero) return "targetsAffected=" + ta + "∉{30,120}";
            if (!EnchBuffCriteriaAllowed(c, ta)) return "targetCriteria 不在已审计封闭形（纯 ta=" + ta + " / ta30 点定友军形）";
            string dw = EnchBuffDormantSiblingsWhy(lg, r);
            if (dw != null) return dw;
            string bw = EnchBuffOuterBuffWhy(lg.buff, r);
            if (bw != null) return bw;
            r.PlayersAffected = lg.playersAffected; r.TargetsAffected = ta;
            return null;
        }

        // ── truth 整卡封闭形（纯函数；失败静默 false：非本 owner 成员或形状不合）────────────────────────────
        static bool TryBuildEnchBuffPlanFromTruth(CardAbilitiesTruth.CardDto tc, out StructuredEnchantBuffPlan plan, out string why)
        {
            plan = null; why = null;
            if (tc == null || string.IsNullOrEmpty(tc.id)) { why = "truth 缺卡"; return false; }
            if (tc.cardType != EnchBuffCardTypeTactic) { why = "cardType=" + tc.cardType + "≠20"; return false; }
            if (tc.keyword != 0) { why = "keyword=" + tc.keyword + "≠0"; return false; }
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { why = "带 active/alternative 能力"; return false; }
            if (tc.cardTraits != null && tc.cardTraits.Length != 0) { why = "卡级 cardTraits 非空"; return false; }
            if (tc.targeted != 0 && tc.targeted != 1) { why = "targeted=" + tc.targeted + "∉{0,1}"; return false; }
            if (tc.maxTargets != 0 && tc.maxTargets != 1) { why = "maxTargets=" + tc.maxTargets + "∉{0,1}"; return false; }
            if (tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null) { why = "abilities 不是恰 1 条"; return false; }
            var ab = tc.abilities[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { why = "ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零"; return false; }
            if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.targetCriteria)
                || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
            { why = "ability 级 acting/target/board/multiCount criteria 非中性（带闸）"; return false; }
            var lgs = ab.logic;
            if (lgs == null || lgs.Length < 1) { why = "logic 空"; return false; }
            var rows = new StructuredEnchantBuffRow[lgs.Length];
            for (int i = 0; i < lgs.Length; i++)
            {
                var lg = lgs[i];
                if (lg == null) { why = "logic[" + i + "] 空"; return false; }
                var r = new StructuredEnchantBuffRow();
                string rw = EnchBuffRowWhy(lg, 0, i, r);
                if (rw != null) { why = "logic[" + i + "] " + rw; return false; }
                rows[i] = r;
            }
            plan = new StructuredEnchantBuffPlan { CardId = tc.id, Name = tc.name ?? tc.id, CardType = tc.cardType, Targeted = tc.targeted, Rows = rows };
            return true;
        }

        // ── runtime 投影闸（truth 通过后才调用；纯读；TemplateToken 只在全部通过后写回 draft）──────────────
        static bool EnchBuffRuntimeMatches(CardDef card, CardAbilitiesTruth.CardDto tc, StructuredEnchantBuffPlan draft, out string why)
        {
            why = null;
            if (!string.Equals(card.Id, tc.id, StringComparison.Ordinal)) { why = "运行期 Id 与 truth.id 不一致"; return false; }
            if (!string.Equals(card.Name ?? "", tc.name ?? "", StringComparison.Ordinal)) { why = "运行期 Name=" + (card.Name ?? "null") + " 与 truth 不一致"; return false; }
            if (card.CardType != EnchBuffCardTypeTactic) { why = "运行期 CardType=" + card.CardType + "≠20"; return false; }
            if (card.IsUnit) { why = "运行期 IsUnit=true（truth 为战术）"; return false; }
            if (card.SpellType != 0) { why = "运行期 SpellType=" + card.SpellType + "≠0"; return false; }
            if (card.HasActiveAbility != 0 || card.HasAlternativeAbility != 0) { why = "运行期 HasActiveAbility/HasAlternativeAbility≠0"; return false; }
            if (card.Targeted != draft.Targeted) { why = "运行期 Targeted=" + card.Targeted + "≠truth " + draft.Targeted; return false; }
            int n = draft.Rows.Length;
            var idx = card.TriggerAbilityIndices;
            if (idx == null) { why = "运行期 triggerAbilityIndices 列未知"; return false; }
            if (idx.Length != n) { why = "运行期 triggerAbilityIndices 行数=" + idx.Length + "≠" + n; return false; }
            var truthRows = tc.abilities[0].logic;
            for (int i = 0; i < n; i++)
            {
                var got = idx[i]; var r = draft.Rows[i];
                if (got == null || got.Ab != r.AbilityIndex || got.Lg != r.LogicIndex || got.Trigger != 0 || got.TriggerValue != 0 || got.Ca != r.Ca || got.Pa != r.PlayersAffected)
                { why = "运行期 triggerAbilityIndices[" + i + "] 与 truth 行不符（Ab/Lg/Trigger/TriggerValue/Ca/Pa）"; return false; }
            }
            if (!card.AbilityTargetCriteriaVersioned) { why = "运行期 abilityTargetCriteria 列未知"; return false; }
            for (int i = 0; i < n; i++)
            {
                var r = draft.Rows[i];
                var crit = card.AbilityTargetCriteriaAt(r.AbilityIndex, r.LogicIndex);
                if (crit == null) { why = "运行期 abilityTargetCriteria(" + r.AbilityIndex + "," + r.LogicIndex + ") 缺行"; return false; }
                if (crit.SelectFromChooseResolution != 0) { why = "运行期 targetCriteria.selectFromChooseResolution≠0"; return false; }
                if (!Chd2aRuntimeCriteriaMatches(crit, truthRows[r.LogicIndex] != null ? truthRows[r.LogicIndex].targetCriteria : null))
                { why = "运行期 abilityTargetCriteria(" + r.AbilityIndex + "," + r.LogicIndex + ") 与 truth targetCriteria 投影不一致"; return false; }
            }
            var grants = Enchantments.GrantedEnchantmentRowsOf(card);
            if (grants == null) { why = "运行期 enchantment 授予投影（cards_engine `enchantment` 列/Provider）缺失"; return false; }
            if (grants.Count != n) { why = "运行期 enchantment 授予行数=" + grants.Count + "≠ truth attach 行数 " + n; return false; }
            var tokens = new string[n];
            for (int i = 0; i < n; i++)
            {
                var r = draft.Rows[i];
                Enchantments.GrantedEnchantmentRow hit = null;
                for (int g = 0; g < grants.Count; g++)
                {
                    var row = grants[g];
                    if (row == null) continue;
                    if (row.LogicIndex == r.LogicIndex && row.AbilityIndex == r.AbilityIndex) { hit = row; break; }
                }
                if (hit == null) { why = "运行期 enchantment 授予投影缺 (ab=" + r.AbilityIndex + ",lg=" + r.LogicIndex + ") 行"; return false; }
                if (hit.Trigger != 0) { why = "enchantment 授予行 trigger=" + hit.Trigger + "≠0"; return false; }
                if (hit.BuffType != r.BuffType) { why = "enchantment 授予行 buffType=" + hit.BuffType + "≠truth " + r.BuffType; return false; }
                if (hit.TargetsAffected != r.TargetsAffected) { why = "enchantment 授予行 ta=" + hit.TargetsAffected + "≠truth " + r.TargetsAffected; return false; }
                if (hit.ChosenAbility != r.Ca) { why = "enchantment 授予行 chosenAbility=" + hit.ChosenAbility + "≠truth " + r.Ca; return false; }
                if (string.IsNullOrEmpty(hit.TemplateCardId)) { why = "enchantment 授予行 TemplateCardId 空"; return false; }
                tokens[i] = hit.TemplateCardId;
            }
            for (int i = 0; i < n; i++) draft.Rows[i].TemplateToken = tokens[i];
            return true;
        }

        /// <summary>能力候选整卡闸（ForTest/诊断口径）：truth 封闭形 + 既有 W5 owner 让位 + 运行期投影。truth 不符/W5 已拥有 ⇒ 静默 false 零 Drift；truth 过而运行期漂移 ⇒ kit.Drift 一次并 false。
        /// ⚠️ 通过此闸 ≠ 生产自然认领：生产接管还须过 `TryGetStructuredEnchantBuffPlan` 的总闸；当前总闸关闭（下游派发未证）。</summary>
        internal static bool TryGetStructuredEnchantBuffCandidatePlan(CardDef card, out StructuredEnchantBuffPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            StructuredEnchantBuffPlan draft; string truthWhy;
            if (!TryBuildEnchBuffPlanFromTruth(tc, out draft, out truthWhy)) return false;
            // 旧 W5 结构化 owner 已拥有的行（白名单 6 卡）让回：同一 truth 形，不抢、不双挂、不计 Drift。
            if (StructuredSpecialBuffOwnsTacticCard(card)) return false;
            string runtimeWhy;
            if (!EnchBuffRuntimeMatches(card, tc, draft, out runtimeWhy)) { _enchBuffKit.Drift(draft.CardId + "：" + runtimeWhy); return false; }
            plan = draft;
            return true;
        }

        // ── 下游派发能力闸（会话514）：按运行期模板对象形状分类，⛔ 无卡号/模板 id 白名单 ─────────────────────
        //   静态口径（OwnsTacticBody / OwnsCard / 生产快照）没有 BattleContext，用 CardDatabase.LoadEnchantmentTemplates()
        //   的同一份模板定义做同一形状判定（缓存一次；执行体仍用 ctx.FindEnchantmentTemplate(token) 取本局对象再判一次）。
        static Dictionary<string, CardDef> _enchBuffStaticTemplates;
        static CardDef EnchBuffStaticTemplate(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            if (_enchBuffStaticTemplates == null)
            {
                var map = new Dictionary<string, CardDef>(StringComparer.Ordinal);
                List<CardDef> list = null;
                try { list = CardDatabase.LoadEnchantmentTemplates(); } catch { list = null; }
                if (list != null)
                    for (int i = 0; i < list.Count; i++)
                    {
                        var t = list[i];
                        if (t != null && !string.IsNullOrEmpty(t.Id) && !map.ContainsKey(t.Id)) map[t.Id] = t;
                    }
                _enchBuffStaticTemplates = map;
            }
            CardDef def;
            return _enchBuffStaticTemplates.TryGetValue(token, out def) ? def : null;
        }

        /// <summary>形状：Slay(120) → ca20 治自己 2；同 ability lg1 ca40 只带一份 buffType8 markOfChaosType30 的 Dark Pact（外层无任何时限/外源/叠层旗标）。
        /// 下游 = 既有关键词路 Slay→B115 ca20 `RunHealRowOfEnchantment`＋ca40 `RunAbilityBuffRowOfEnchantment→ApplyAbilityBuff case8→ApplyMarkOfChaosBuff(excess)`。</summary>
        static bool EnchBuffShapeSlayHealMark(CardDef t, CardDef.TriggerAbilityIndexSpec[] idx)
        {
            if (idx.Length != 2) return false;
            var r0 = idx[0]; var r1 = idx[1];
            if (r0 == null || r1 == null) return false;
            if (r0.Ab != 0 || r0.Lg != 0 || r0.Trigger != 120 || r0.TriggerValue != 0 || r0.Ca != 20 || r0.Ta != 20 || r0.Pa != 10 || r0.Fm != 0) return false;
            if (r1.Ab != 0 || r1.Lg != 1 || r1.Trigger != 120 || r1.TriggerValue != 0 || r1.Ca != 40 || r1.Ta != 20 || r1.Pa != 10 || r1.Fm != 0) return false;
            var heal = t.AbilityHealAt(0, 0);
            if (heal == null || heal.Min != 2 || heal.Max != 2 || heal.ValueOptions != 0) return false;
            var buffs = CardDatabase.AbilityBuffsOf(t);
            if (buffs == null || buffs.Count != 1) return false;
            var b = buffs[0];
            if (b == null || b.IsHandBuff || b.Ab != 0 || b.Lg != 1) return false;
            if (b.BuffType != 8 || b.MarkOfChaosType != 30) return false;
            if (b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0 || b.PermanentBuff != 0 || b.DoNotStack != 0) return false;
            if (b.Trait != 0 || b.TraitValue != 0 || b.NewRace != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.MeleeAttackChange != 0 || b.RangeAttackChange != 0 || b.ArmourChange != 0 || b.HealthChange != 0 || b.CostChange != 0 || b.RandomValueChange != 0) return false;
            return true;
        }

        /// <summary>形状：ThisUnitDeath(80) → ca410 ta10，目标筛选恰 {targetsAffected=10, friendlyUnits=1, includeHero=1, includeMinions=1, maxTargets=0, selectMethod=0} 且无其它筛选。
        /// 下游 = 既有 Backlash→ThisUnitDeath 死亡路→B115 ca410 `RunTriggerCodexRowOfEnchantment`（逐目标 `EnqueueGrantedTrigger(codex)`）。</summary>
        static bool EnchBuffShapeDeathCodex(CardDef t, CardDef.TriggerAbilityIndexSpec[] idx)
        {
            if (idx.Length != 1) return false;
            var r = idx[0];
            if (r == null || r.Ab != 0 || r.Lg != 0 || r.Trigger != 80 || r.TriggerValue != 0 || r.Ca != 410 || r.Ta != 10 || r.Pa != 0 || r.Fm != 0) return false;
            var c = t.AbilityTargetCriteriaAt(0, 0);
            if (c == null) return false;
            if (c.TargetsAffected != 10 || c.FriendlyUnits != 1 || c.IncludeHero != 1 || c.IncludeMinions != 1 || c.MaxTargets != 0 || c.TargetSelectMethod != 0) return false;
            if (c.EnemyUnits != 0 || c.IncludeRemnants != 0 || c.IncludeSelf != 0 || c.IncludeSpells != 0 || c.IncludeWhispers != 0 || c.IncludeWeapons != 0 || c.IncludeHeroParts != 0) return false;
            if (c.AttackFilter != 0 || c.CurrentHealthFilter != 0 || c.ManaCostFilter != 0 || c.RarityFilter != 0 || c.KeywordFilter != 0 || c.TraitsFilter != 0 || c.ExcludeTrait != 0) return false;
            return true;
        }

        /// <summary>形状：两条 ability —— ab0 Rage(130) 单行 ca320 ta20；ab1 FollowUpResolution(410) triggerValue=1 单行 ca10 ta10，固定伤害 1（vo0/type0/min=max=1），筛选 {enemyUnits=1, includeMinions=1, maxTargets=2}。
        /// 下游 = 既有 Penitence→Rage(130) 路→B115 ca320 `RunFollowAfterResolutionRow`→既有 410 sink→本模板 ab1 ca10 `RunDoDamageRowOfEnchantment`。ca10 只读 damageCriteria（原版 PlayAbility.c:1461-1508 同一支），同行 manaBuff{5 faith} 不施加。</summary>
        static bool EnchBuffShapeRageFollowUp(CardDef t, CardDef.TriggerAbilityIndexSpec[] idx)
        {
            if (idx.Length != 2) return false;
            var r0 = idx[0]; var r1 = idx[1];
            if (r0 == null || r1 == null) return false;
            if (r0.Ab != 0 || r0.Lg != 0 || r0.Trigger != 130 || r0.TriggerValue != 0 || r0.Ca != 320 || r0.Ta != 20 || r0.Pa != 0 || r0.Fm != 0) return false;
            if (r1.Ab != 1 || r1.Lg != 0 || r1.Trigger != 410 || r1.TriggerValue != 1 || r1.Ca != 10 || r1.Ta != 10 || r1.Pa != 0 || r1.Fm != 0) return false;
            var dmg = t.AbilityDamageAt(1, 0);
            if (dmg == null || dmg.Min != 1 || dmg.Max != 1 || dmg.ValueOptions != 0 || dmg.Type != 0) return false;
            var c = t.AbilityTargetCriteriaAt(1, 0);
            if (c == null) return false;
            if (c.TargetsAffected != 10 || c.EnemyUnits != 1 || c.IncludeMinions != 1 || c.MaxTargets != 2 || c.TargetSelectMethod != 0) return false;
            if (c.FriendlyUnits != 0 || c.IncludeHero != 0 || c.IncludeRemnants != 0 || c.IncludeSelf != 0 || c.IncludeSpells != 0) return false;
            return true;
        }

        /// <summary>形状：TurnStartPlayer(31) 单行 ca100 ta0，载荷 = 非空 `summon.unitsToSummon` 模板 id 表，targetCriteria {friendlyUnits=1, includeSpells=1, spellType=260, maxTargets=1}。
        /// 下游 = 会话514 新增最小事件接线 `RunEnchantBuffTurnStartPlayerPass`（turn_start）→既有 B115 ca100 `RunCreateCardInHandRowOfEnchantment`。</summary>
        static bool EnchBuffShapeTurnStartElixir(CardDef t, CardDef.TriggerAbilityIndexSpec[] idx)
        {
            if (idx.Length != 1) return false;
            var r = idx[0];
            if (r == null || r.Ab != 0 || r.Lg != 0 || r.Trigger != 31 || r.TriggerValue != 0 || r.Ca != 100 || r.Ta != 0 || r.Pa != 0 || r.Fm != 0) return false;
            var sm = t.AbilitySummonAt(0, 0);
            if (sm == null || sm.UnitsToSummon == null || sm.UnitsToSummon.Length == 0) return false;
            for (int i = 0; i < sm.UnitsToSummon.Length; i++) if (string.IsNullOrEmpty(sm.UnitsToSummon[i])) return false;
            var c = t.AbilityTargetCriteriaAt(0, 0);
            if (c == null) return false;
            if (c.TargetsAffected != 0 || c.FriendlyUnits != 1 || c.IncludeSpells != 1 || c.SpellType != 260 || c.MaxTargets != 1 || c.TargetSelectMethod != 0) return false;
            if (c.EnemyUnits != 0 || c.IncludeHero != 0 || c.IncludeMinions != 0 || c.IncludeRemnants != 0 || c.IncludeSelf != 0) return false;
            return true;
        }

        /// <summary>模板形状 → 已证下游派发类别（空串/null = 未证）。只读；供生产闸与 B563 诊断。</summary>
        internal static string EnchBuffDownstreamDispatchKind(CardDef tmpl)
        {
            if (tmpl == null || string.IsNullOrEmpty(tmpl.Id)) return null;
            if (tmpl.SpellType != 0) return null;
            var idx = tmpl.TriggerAbilityIndices;
            if (idx == null) return null;
            if (EnchBuffShapeSlayHealMark(tmpl, idx)) return EnchBuffKindSlayHealMark;
            if (EnchBuffShapeDeathCodex(tmpl, idx)) return EnchBuffKindDeathCodex;
            if (EnchBuffShapeRageFollowUp(tmpl, idx)) return EnchBuffKindRageFollowUp;
            if (EnchBuffShapeTurnStartElixir(tmpl, idx)) return EnchBuffKindTurnStartElixir;
            return null;
        }

        /// <summary>模板运行期派发能力闸：W5 白名单照旧先放行；其余只放行四个已证封闭形（见 EnchBuffDownstreamDispatchKind）。
        /// 返回 false 的模板 ⇒ 整卡 NotMine，旧路逐字照旧（GOF106/SW46/ASH72 即如此）。</summary>
        internal static bool EnchBuffTemplateDispatchProven(CardDef tmpl)
        {
            if (tmpl == null || string.IsNullOrEmpty(tmpl.Id)) return false;
            if (StructuredSpecialBuffTemplateDispatchEnabled(tmpl)) return true;
            return !string.IsNullOrEmpty(EnchBuffDownstreamDispatchKind(tmpl));
        }

        /// <summary>只读诊断：静态模板表里某 token 的派发类别（空串=未证；"template missing"=表里没有）。不触计数。</summary>
        public static string StructuredEnchantBuffTemplateDispatchKindForTest(string token)
        {
            var tmpl = EnchBuffStaticTemplate(token);
            if (tmpl == null) return "template missing";
            var kind = EnchBuffDownstreamDispatchKind(tmpl);
            return kind ?? "";
        }

        /// <summary>生产整卡闸：能力候选通过 **且** 生产总闸开启 **且** 每行模板都能被既有/已接线下游证明派发。任一模板未证 ⇒ 整卡 NotMine（静默零计数零 Drift，旧路照旧）。</summary>
        internal static bool TryGetStructuredEnchantBuffPlan(CardDef card, out StructuredEnchantBuffPlan plan)
        {
            plan = null;
            if (!EnchBuffProductionTakeoverEnabled) return false;
            StructuredEnchantBuffPlan cand;
            if (!TryGetStructuredEnchantBuffCandidatePlan(card, out cand) || cand == null) return false;
            for (int i = 0; i < cand.Rows.Length; i++)
            {
                var tmpl = EnchBuffStaticTemplate(cand.Rows[i].TemplateToken);
                if (tmpl == null || !EnchBuffTemplateDispatchProven(tmpl)) return false;
            }
            plan = cand;
            return true;
        }

        internal static bool StructuredEnchantBuffOwnsCard(CardDef card)
        {
            StructuredEnchantBuffPlan p;
            return TryGetStructuredEnchantBuffPlan(card, out p);
        }

        /// <summary>ForTest：能力候选口径（不看生产总闸；用于验证 truth/runtime 闸、漂移、封闭形状）。</summary>
        public static bool StructuredEnchantBuffCandidateOwnsForTest(CardDef card)
        {
            StructuredEnchantBuffPlan p;
            return TryGetStructuredEnchantBuffCandidatePlan(card, out p);
        }
        public static bool StructuredEnchantBuffProductionEnabledForTest { get { return EnchBuffProductionTakeoverEnabled; } }

        /// <summary>正文让路口径（同 W5）：chosen 带 Synapse ⇒ 交回旧复读/旧正文路（不认领、零计数、旧打出钩子照旧）。</summary>
        internal static bool StructuredEnchantBuffOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!EnchBuffProductionTakeoverEnabled) return false;   // 紧急收口：下游派发未证 ⇒ 生产恒不接管，旧正文/旧打出钩子/D2/付费等旧路逐字照旧
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            StructuredEnchantBuffPlan p;
            return TryGetStructuredEnchantBuffPlan(card, out p);
        }

        /// <summary>旧「打出即挂」钩子让路用（EffectResolver.PlayTacticCore）：本 owner 将接管整卡时返回 true ⇒ 旧草稿钩子不挂（由本 owner 在正文拍单挂）。</summary>
        internal static bool StructuredEnchantBuffOwnsTacticPlayedCard(CardDef card, UnitState chosen)
        {
            return StructuredEnchantBuffOwnsTacticBody(card, chosen);
        }

        public static bool StructuredEnchantBuffOwnsCardForTest(CardDef card) { return StructuredEnchantBuffOwnsCard(card); }
        public static bool StructuredEnchantBuffOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredEnchantBuffOwnsTacticBody(card, chosen); }

        /// <summary>只读诊断：为什么拒认（"owned" / "truth: …" / "runtime: …" / "truth missing" / "earlier owner(W5)"）。仅供断言/排查。</summary>
        public static string StructuredEnchantBuffWhyForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "null card";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth missing";
            StructuredEnchantBuffPlan draft; string why;
            if (!TryBuildEnchBuffPlanFromTruth(tc, out draft, out why)) return "truth: " + why;
            if (StructuredSpecialBuffOwnsTacticCard(card)) return "earlier owner(W5)";
            string rwhy;
            if (!EnchBuffRuntimeMatches(card, tc, draft, out rwhy)) return "runtime: " + rwhy;
            if (!EnchBuffProductionTakeoverEnabled) return "production gate: downstream template dispatch unproven(candidate only)";
            for (int i = 0; i < draft.Rows.Length; i++)
            {
                var tmpl = EnchBuffStaticTemplate(draft.Rows[i].TemplateToken);
                if (tmpl == null) return "production gate: template downstream dispatch unproven(token missing " + draft.Rows[i].TemplateToken + ")";
                if (!EnchBuffTemplateDispatchProven(tmpl)) return "production gate: template downstream dispatch unproven(" + (EnchBuffDownstreamDispatchKind(tmpl) ?? "shape") + ")";
            }
            return "owned";
        }

        /// <summary>只读诊断（全 truth 形状，不看运行期 CardDef/旧 owner；计零计数）。truth 通过 ≠ 自然认领。</summary>
        public static bool StructuredEnchantBuffTruthShapeForTest(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return false;
            var tc = CardAbilitiesTruth.Find(cardId);
            if (tc == null) return false;
            StructuredEnchantBuffPlan draft; string why;
            return TryBuildEnchBuffPlanFromTruth(tc, out draft, out why);
        }

        /// <summary>只读诊断（truth 拒认原因；空串=通过）。</summary>
        public static string StructuredEnchantBuffTruthWhyForTest(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return "empty id";
            var tc = CardAbilitiesTruth.Find(cardId);
            if (tc == null) return "truth missing";
            StructuredEnchantBuffPlan draft; string why;
            return TryBuildEnchBuffPlanFromTruth(tc, out draft, out why) ? "" : (why ?? "rejected");
        }

        /// <summary>全池枚举（只读）：CardDef.RawCardPool 逐个过整卡闸（含 W5 让位）；按 CardId 排序返回快照。不触执行计数（运行期漂移会记 Drift）。</summary>
        public static StructuredEnchantBuffSnapshot[] StructuredEnchantBuffSnapshotsForTest()
        {
            // 生产口径（会话514）：只回**真正生产 owned** 的快照（候选里被模板下游闸挡下的仍只在 CandidateSnapshotsForTest 展示）。
            if (!EnchBuffProductionTakeoverEnabled) return new StructuredEnchantBuffSnapshot[0];
            var all = StructuredEnchantBuffCandidateSnapshotsForTest();
            var keep = new List<StructuredEnchantBuffSnapshot>();
            var pool = CardDef.RawCardPool;
            for (int k = 0; k < all.Length; k++)
            {
                var sn = all[k]; if (sn == null) continue;
                CardDef c = null;
                if (pool != null) for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == sn.CardId) { c = pool[i]; break; }
                StructuredEnchantBuffPlan p;
                if (c != null && TryGetStructuredEnchantBuffPlan(c, out p) && p != null) keep.Add(sn);
            }
            return keep.ToArray();
        }

        /// <summary>能力候选全池枚举（只读；不看生产总闸）：7 张候选逐卡快照。通过 ≠ 生产自然认领。</summary>
        public static StructuredEnchantBuffSnapshot[] StructuredEnchantBuffCandidateSnapshotsForTest()
        {
            var plans = new List<StructuredEnchantBuffPlan>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var pool = CardDef.RawCardPool;
            if (pool != null)
                for (int i = 0; i < pool.Count; i++)
                {
                    var c = pool[i]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
                    StructuredEnchantBuffPlan p;
                    if (TryGetStructuredEnchantBuffCandidatePlan(c, out p) && p != null && seen.Add(p.CardId)) plans.Add(p);
                }
            plans.Sort(delegate (StructuredEnchantBuffPlan a, StructuredEnchantBuffPlan b) { return string.CompareOrdinal(a.CardId, b.CardId); });
            var arr = new StructuredEnchantBuffSnapshot[plans.Count];
            for (int k = 0; k < plans.Count; k++)
            {
                var p = plans[k]; int n = p.Rows.Length;
                var s = new StructuredEnchantBuffSnapshot
                {
                    CardId = p.CardId, Name = p.Name, CardType = p.CardType, Targeted = p.Targeted, Rows = n,
                    Ca = new int[n], PlayersAffected = new int[n], BuffType = new int[n], UntilEndOfTurn = new int[n], MarkOfChaosType = new int[n], TargetsAffected = new int[n],
                    DormantDamageMin = new int[n], DormantDamageMax = new int[n], DormantManaAmount = new int[n], DormantFaithMana = new bool[n], EffectText = new string[n], TemplateToken = new string[n],
                };
                for (int r = 0; r < n; r++)
                {
                    var row = p.Rows[r];
                    s.Ca[r] = row.Ca; s.PlayersAffected[r] = row.PlayersAffected; s.BuffType[r] = row.BuffType; s.UntilEndOfTurn[r] = row.UntilEndOfTurn; s.MarkOfChaosType[r] = row.MarkOfChaosType;
                    s.TargetsAffected[r] = row.TargetsAffected; s.DormantDamageMin[r] = row.DormantDamageMin; s.DormantDamageMax[r] = row.DormantDamageMax;
                    s.DormantManaAmount[r] = row.DormantManaAmount; s.DormantFaithMana[r] = row.DormantFaithMana; s.EffectText[r] = row.EffectText; s.TemplateToken[r] = row.TemplateToken;
                }
                arr[k] = s;
            }
            return arr;
        }

        // ── 执行体（唯一生产入口：AtomEngine.TryExecuteStructuredAtomTactic 末端；旧 owner 全部未认领之后）──────────

        /// <summary>普通战术正文 trigger0 · ca30 bt12/15 附魔挂载整卡执行。false = 不归本 owner（W5 已有/形状不合/运行期漂移/带 Synapse），零状态零计数零 RNG（运行期漂移只记 Drift）。</summary>
        internal static bool TryExecuteStructuredEnchantBuffTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            if (!EnchBuffProductionTakeoverEnabled) return false;   // 紧急收口：AtomEngine 钩子保留但生产恒不接管（零计数零 Drift零状态，旧路照旧）
            if (ctx == null || owner < 0 || owner > 1) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;   // 同 W5：突触目标让回旧复读路（零计数零状态）
            StructuredEnchantBuffPlan plan;
            if (!TryGetStructuredEnchantBuffPlan(card, out plan) || plan == null) return false;
            // 模板运行期派发能力闸：逐行取运行期模板对象，仅当 EnchBuffTemplateDispatchProven(tmpl)=true 才允许接管；否则整卡 NotMine 零计数零 Drift。
            for (int i = 0; i < plan.Rows.Length; i++)
            {
                CardDef tmpl = ctx.FindEnchantmentTemplate(plan.Rows[i].TemplateToken);
                if (!EnchBuffTemplateDispatchProven(tmpl)) return false;
            }
            return ExecuteStructuredEnchantBuff(ctx, owner, card, plan, chosen, out fired);
        }

        /// <summary>行目标解算（沿用 W5 已实读的 GetTargets ta120/ta30 口径）。返回 null=判不了；空表=无目标。</summary>
        static List<UnitState> EnchBuffResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredEnchantBuffRow r)
        {
            if (ctx == null || owner < 0 || owner > 1 || r == null) return null;
            if (r.TargetsAffected == EnchBuffTaFriendlyHero)
            {
                var list = new List<UnitState>(1);
                var hero = WarlordOfSide(ctx, owner);
                if (hero != null) list.Add(hero);
                return list;
            }
            if (r.TargetsAffected == EnchBuffTaChosen)
            {
                var list = new List<UnitState>(1);
                if (chosen != null) list.Add(chosen);
                return list;
            }
            return null;
        }

        static bool ExecuteStructuredEnchantBuff(BattleContext ctx, int owner, CardDef card, StructuredEnchantBuffPlan plan, UnitState chosen, out int fired)
        {
            fired = 0;
            _enchBuffKit.Inc("executions");
            string byRoot = "原子引擎[EnchantBuff]·" + plan.CardId;
            string sourceName = string.IsNullOrEmpty(plan.Name) ? plan.CardId : plan.Name;
            int attachedTotal = 0;
            for (int i = 0; i < plan.Rows.Length; i++)
            {
                var r = plan.Rows[i];
                _enchBuffKit.Inc("rows");
                string by = byRoot + "·step" + i;
                if (string.IsNullOrEmpty(r.TemplateToken)) { _enchBuffKit.Inc("templateMissing"); ctx.Log("⚠️" + by + "：enchantment 投影令牌为空 ⇒ 原版 CardScript__AddEnchantment.c:25-27 LogWarning + 不挂"); continue; }
                CardDef tmpl = ctx.FindEnchantmentTemplate(r.TemplateToken);
                if (tmpl == null)
                {
                    // 原版 CardScript__AddEnchantment.c:25-33：PPtr 取不到模板 ⇒ LogWarning + return（不挂、不抛；本行 0 目标生效）。
                    _enchBuffKit.Inc("templateMissing");
                    ctx.Log("⚠️" + by + "：buffType " + r.BuffType + " 指向的附魔模板 `" + r.TemplateToken + "` 在池与第二张表里都查不到 ⇒ 原版 CardScript__AddEnchantment.c:25-33 LogWarning + 不挂");
                    continue;
                }
                var targets = EnchBuffResolveTargets(ctx, owner, chosen, r);
                if (targets == null) { ctx.Log(by + "：目标解算判不了 ⇒ 本行不结算（⛔ 不半执行）"); continue; }
                int hit = 0, refused = 0;
                for (int t = 0; t < targets.Count; t++)
                {
                    var u = targets[t];
                    _enchBuffKit.Inc("targets");
                    // 原版 CardScript__AddEffect.c:68-82（waitingToDie/inCemetery/removedFromGame ⇒ warning+return）与 :113-133（残骸只收 bt1 healthChange≠0 / bt90；bt12/15 拒收）。
                    if (u == null || u.Instance == null || u.Card == null || !u.IsAlive || (u.IsRemnant && !u.IsLeavingRemnant))
                    {
                        refused++; _enchBuffKit.Inc("refused");
                        ctx.Log(by + "：「" + (u != null ? (u.Name ?? "?") : "null") + "」不在存活可挂态（已倒下/残骸/无实例）—— 原版 CardScript__AddEffect.c:68-82,113-133 拒收 buffType " + r.BuffType);
                        continue;
                    }
                    // 唯一挂载口 Enchantments.Attach（逐条复刻 AddEnchantment.c:22-91）。acting=null：施放者是场外战术卡；trait ""：outer trait 对 bt12/15 不施加，显式空（⛔ 传 null 会回落载体 EnchantTrait）；permanent:false（outer permanentBuff 闸已限 0）。
                    var eff = Enchantments.Attach(ctx, u.Instance, tmpl, buffType: r.BuffType, source: sourceName, acting: null, trait: "", permanent: false, untilEndOfTurn: r.UntilEndOfTurn == 1);
                    if (eff != null) { hit++; attachedTotal++; _enchBuffKit.Inc("attached"); }
                    else { refused++; _enchBuffKit.Inc("refused"); }
                }
                ctx.Log(by + "：`chosenAbility 30`（buffOthers · buffType " + r.BuffType + (r.UntilEndOfTurn == 1 ? " untilEndOfTurn" : " permanent") + " · 模板 " + r.TemplateToken
                      + "；结构化 EnchantBuff B548）⇒ 对 " + hit + "/" + targets.Count + " 个目标挂上附魔（owner=" + owner
                      + (refused > 0 ? "；拒收 " + refused : "") + "；原版 AbilityLogic__PlayAbility.c:1176-1262 → CardScript__AddEffect.c:823-829 → AddEnchantment.c:22-91）");
            }
            fired = attachedTotal;
            return true;
        }

        // ── 会话514 最小事件接线：TurnStartPlayer(31) 只对「已证 turnstart_elixir_to_hand 封闭形」的附魔模板行 ────────
        //   原版 RawCardScript__TriggerAbilities.c:50-190：载体身上 activeEnchantments(+0x110) 每件未花尽的附魔，把其 cardAbilities
        //   里触发号==传入 trigger 的 ability 逐条派发。BeginTurnCore 的 turn_start 段已有 ResolveAtTurn(载体自己) / B466(环境 spellType200)
        //   / B478 W5 白名单 三条派发；本 pass 只补「非 W5、非环境、已证 turnstart 形」的缺口，内部只调既有 B115 行执行器，不另写效果。
        //   范围 = 当前行动方（ctx.Active）的督军 + 棋盘单位（同一实例只走一次）；已花尽附魔照原版跳过。
        internal static int RunEnchantBuffTurnStartPlayerPass(BattleContext ctx)
        {
            if (ctx == null || ctx.IsOver || ctx.Players == null || ctx.Players.Length < 2) return 0;
            int p = ctx.Active; if (p < 0 || p > 1) return 0;
            var ps = ctx.Players[p]; if (ps == null) return 0;
            int done = 0;
            var seen = new HashSet<int>();
            var w = ps.Warlord;
            if (w != null && w.Instance != null && seen.Add(w.Instance.Id)) done += RunEnchBuffTurnStartCarrier(ctx, w, p, BoardSpec.WarlordSlot);
            var board = ps.Board;
            if (board != null)
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s]; if (u == null || u.Instance == null) continue;
                    if (ReferenceEquals(u, w) || !seen.Add(u.Instance.Id)) continue;
                    done += RunEnchBuffTurnStartCarrier(ctx, u, p, s);
                }
            return done;
        }

        static int RunEnchBuffTurnStartCarrier(BattleContext ctx, UnitState u, int owner, int slot)
        {
            var active = u.Instance.ActiveEnchantments;
            if (active == null || active.Count == 0) return 0;
            int done = 0; int count = active.Count;
            for (int i = 0; i < count; i++)
            {
                var e = active[i];
                if (e == null || e.Card == null) continue;
                var card = e.Card;
                if (EnchBuffDownstreamDispatchKind(card) != EnchBuffKindTurnStartElixir) continue;
                if (IsHandWrittenEnchantmentLane(card) || CarrierBodyCoversSelfEnchantment(e, u)) continue;
                if (Enchantments.AllSpent(u.Instance, card)) continue;
                done += RunEnchantmentLogicRows(ctx, e, u, owner, slot, 31, "TurnStartPlayer", null, null);
            }
            return done;
        }

        public static int RunEnchantBuffTurnStartPlayerPassForTest(BattleContext ctx) { return RunEnchantBuffTurnStartPlayerPass(ctx); }

        // ── ForTest：与生产同一执行体（不复制逻辑；供负例/边界直投）────────────────────────────────────
        public static bool StructuredEnchantBuffTryExecuteForTest(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            // ⚠️ 仅 ForTest：绕过生产总闸（当前关闭），与生产 execute 共用同一 ExecuteStructuredEnchantBuff 执行体；不能当作生产自然认领证据。
            fired = 0;
            if (ctx == null || owner < 0 || owner > 1) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            StructuredEnchantBuffPlan plan;
            if (!TryGetStructuredEnchantBuffCandidatePlan(card, out plan) || plan == null) return false;
            return ExecuteStructuredEnchantBuff(ctx, owner, card, plan, chosen, out fired);
        }
    }
}
