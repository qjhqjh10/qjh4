// StructuredAbility_AtomComposer_LineA_RowAtoms.cs — 会话505 · 原子引擎 v24 线 A「正文原子」（A1）：FixedDamage / Stun / Draw
//
// ── 范围（只注册进 LineA 槽；⛔ 不改内核 / Builtin* / V23 / AtomEngine / truth / 旧 lane）────────────────────────────────
//   普通打出的单 ability trigger0 战术（≥2 行）里，三种既有唯一原语的通用正文原子；不认卡号、不读 row.Dormant 施加：
//   · LineA.FixedDamage（ca10 doDamage）：原版 AbilityLogic.PlayAbility case 10（`d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/AbilityLogic.cs:1408` 起）
//       只读 damageCriteria{min,max,damageType,valueOptions} 与 possibleTargets，走 DealMultiDamage → 唯一伤害口 Hurt。
//       本 handler 只收：ta30_chosen 点定单位目标；固定正整数 Normal（min==max>0、valueOptions=0、damageType=0）；
//       修饰全中性（playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay 全 0、multiplier 严格缺席）；
//       兄弟载荷 heal/buff/handBuff/manaBuff/summon 全中性（原版 ca10 不读它们；非中性残形留给旧 lane，本批不收）。
//       🆕 会话507（线 C 付费帧第二档）：目标面另收两种「已注册干净 ta10 适配器 + 各自封闭 truth 形状」的单位行（仍要求上面全部载荷/修饰严格中性）：
//         · 线 B 既有 `ta10_allfiltered_clean`（LineBTa10AllFilteredCleanAdapter）→ 仅敌方全池无裁剪封闭形（SOR36：enemyUnits=1、includeHero=includeMinions=includeRemnants=1、maxTargets=0/method=0、其余全中性）；
//         · 线 C 新 `ta10_enemy_random_crop`（LineCTa10EnemyRandomCropAdapter）→ 仅敌方随从随机裁剪封闭形（SOR12：enemyUnits=1、includeMinions=1、其余池旗 0、maxTargets∈[1,16]、method∈{0,4}、其余全中性）。
//         筛选/裁剪/抽签全在唯一共享 ResolveUnitTargets（maxTargets 随机裁剪由 ctx.GetRandomInt 无放回抽签）；本 handler ⛔ 不筛不裁不掷骰，其它 ta/未知适配器/非封闭形一律 Rejected。
//       执行：每个存活目标一次 `Hurt(ctx, t, Amount, by+"·伤害", actingCard:null, deathType: DeathTypeOfSource(ctx,0), kind: DamageKind.Spell)`
//       —— 与旧 v9/v11 固定伤害 lane 同参同唯一口（ta10 行同样逐目标同一调用，含残骸按原语自判），⛔ 不另写扣血；已死/离场目标跳过（同 v9/v11）。hits = 调用了 Hurt 的存活目标数。0 RNG（ta10 的随机裁剪 RNG 在预解阶段由 Resolver 消耗，不在执行阶段）。
//   · LineA.Stun（ca130 Stun）：原版 PlayAbility case stun（`AbilityLogic.cs:1511` 起）
//       对 possibleTargets 逐个 battleManager.AddStun(target, priority, checkIfCasterInPlay, thisCard, blockPlayerActions)，不读 damage/buff/概率/倍率。
//       本 handler 只收：ta30_chosen 点定单位目标；修饰全中性；兄弟载荷 damage/heal/buff/handBuff/manaBuff/summon 全中性（只收无闸固定形）。
//       执行：逐目标既有唯一原语 `CtlStunOne(ctx, t, by, ec.SourceName)`（StructuredAbility_Control.cs；与 v19 / 旧控制 lane 同参：by=步骤前缀、source=卡名）。
//       hits = CtlStunOne 返回 true 的个数（首次眩晕/已晕重施加/无敌护盾照晕均真；非单位/不在场/unstunnable 假；不叠层由原语负责）。0 RNG。
//   · LineA.Draw（ca0 drawCard）：原版 PlayAbility case drawCard（clean `AbilityLogic.cs:391` 起）+ AddDrawCard（`:118`）
//       只读 playersAffected（Both/Self 给 thisCard.isPlayer 侧；Enemy 给对侧）、乘数 num23 =（multiplier.targetsAffected==any ? 1 : GetTargets(multiplier)）+ furtherMultiplier>0 时相乘、
//       以及 targetCriteria.targetsAffected==any 才 manager.AddDrawCard 抽牌库顶；否则走 AddDrawSpecificCard 选牌（不在本批）。
//       本 handler 只收：施放方玩家行（Subject=Player，由本文件同时注册的 LineA 非单位适配器 `linea_ca0_draw_any` 按 truth 形状认领）：
//       chosenAbility==0、targetCriteria 严格缺席/any（全 0）、playersAffected==10(Self)、multiplier 严格缺席、furtherMultiplier==0（⇒ num23=1）、
//       chanceOfHappening==0、checkIfCasterInPlay==0；兄弟载荷 damage/heal/buff/handBuff/manaBuff/summon 全中性。
//       ⛔ 带 handBuff / manaBuff / buff / 非 any 筛牌 / 选牌 / furtherMultiplier≠0 / Both·Enemy / 条件闸的行一律 Rejected，交旧路。
//       执行：`RuleCore.Draw(ctx, owner)`（唯一原语：牌库末尾=顶；手牌上限由 AddCardToHandWithinLimit 判、满手入墓地并发 handFull；
//       牌库空按 shouldReshuffle/疲劳原语口径处理；广播/记帐全在原语）；ctx.IsOver 时不调、不计命中（同 v20 口径）。
//       hits = 实际调用 RuleCore.Draw 的次数（本封闭形 Amount=1 ⇒ 0/1）。0 RNG（正常非空牌库路径；洗回掷骰归原语自身）。
//
// ── 与内核/内置的关系 ─────────────────────────────────────────────────────────────────────────────────────────────
//   · 三个 Kind 全局唯一，内置 Heal/AddStats/AddTrait 只认 ca20/ca30，先问它们对 ca10/ca130/ca0 返回 NotMine，不妨碍本文件认领。
//   · 行序完全按 truth：内核 AtomComposerDispatchRows 逐行调各 handler；本文件三 handler + 内置三原子可任意混排
//     （EC37 = FixedDamage → Draw；TAU45 = Stun → 内置 AddTrait；旧 owner 的 AM42/ASH45 = 旧 lane FixedDamage→Stun 不受影响）。
//   · 目标适配器只在 LineA 槽注册一个非单位形状 `linea_ca0_draw_any`（Subject=Player；只认 ca0 且 targetCriteria 严格缺席/any），
//     Resolve 直接 Ok+空表，不调 ResolveUnitTargets；内置 ta30_chosen 先注册先问，本适配器不抢任何单位行。
//   · 运行期投影：内置帧已逐行核 36 格 criteria / abilityDamage / 整卡闸，并调本文件各 handler.RuntimeProjectionWhy 与整卡 abilityBuffs 钩。
//     本文件三 handler 的行级钩都调用既有 `AtomBuiltinRuntimeRowHealColumnWhy` 核 abilityHeal 列（本批三 ca 运行期不得有治疗投影行）；
//     整卡 buff 旁表审计仍由内置 AddStats.RuntimeCardProjectionWhy 统一负责。不改内核/内置文件。
//   · 计数：只累加内核既有 v23 九计数（runs/steps/hits/declined/drift 与内置 heals/healActual/statHits/traitHits 的既有含义不变）；
//     FixedDamage/Stun/Draw 不新增计数、不读写旧 `_atomKit` / v21 计数。快照数值列仍只映射内置三原子（本批三原子仅 StepKinds/StepCa/StepLogicCanons 可靠）。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ── 载荷（handler 私有；只读值，不写回 truth/CardDef）──────────────────────────────────────────────
        sealed class LineAFixedDamagePayload : AtomRowPayload
        {
            internal int Amount;        // 固定 min==max>0 的 Normal 伤害点
            internal int DamageType;    // 恒 0（Normal）
        }

        sealed class LineAStunPayload : AtomRowPayload
        {
            internal int Ca;            // 恒 130（只作只读诊断；不参与施加）
        }

        sealed class LineADrawPayload : AtomRowPayload
        {
            internal int Amount;        // 固定抽牌张数：封闭形恒 1（base=1 × fm 缺省）
        }

        // ── 共用：truth 行级运行期投影钩（heal 列）────────────────────────────────────────────────────────────
        /// <summary>本文件三原子的行级运行期投影：truth 该行非 ca20 固定治疗 ⇒ 运行期 abilityHeal(ai,li) 必须为空（与内置帧对内置三原子的 heal 列口径同源）。</summary>
        static string LineARuntimeRowHealColumnWhy(AtomRowProjectionContext pc)
        {
            if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
            return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 1 · FixedDamage（ca10 doDamage · ta30_chosen · 固定正整数 Normal / vo0 → 唯一原语 Hurt）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineAFixedDamageHandler : AtomRowHandler
        {
            internal static readonly LineAFixedDamageHandler Instance = new LineAFixedDamageHandler();
            LineAFixedDamageHandler() { }

            internal override string Kind { get { return "LineA.FixedDamage"; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Damage; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg.chosenAbility != 10) return AtomRowDecodeOutcome.NotMine;
                // 1) 修饰：本批只收全中性（doDamage 的 num23 倍率只由 furtherMultiplier>0 放大；非零一律拒）。
                if (lg.playersAffected != 0) { why = "LineA.FixedDamage playersAffected=" + lg.playersAffected + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (row.Modifiers.FurtherMultiplier != 0) { why = "LineA.FixedDamage furtherMultiplier=" + row.Modifiers.FurtherMultiplier + "≠0（倍率伤害不归本批固定形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "LineA.FixedDamage chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率不归本批固定形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "LineA.FixedDamage checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "LineA.FixedDamage multiplier 非缺席（动态数量/重复不归本批固定形）"; return AtomRowDecodeOutcome.Rejected; }
                // 2) 本体 damageCriteria：固定正整数 Normal、vo0（原版 GetValueFromCriteria 不掷骰的固定形）。
                var d = lg.damage;
                if (d == null) { why = "LineA.FixedDamage ca10 damage 缺席"; return AtomRowDecodeOutcome.Rejected; }
                if (d.valueOptions != 0) { why = "LineA.FixedDamage valueOptions=" + d.valueOptions + "≠0（取值选项/随机/枚举/公式不归固定形）"; return AtomRowDecodeOutcome.Rejected; }
                if (d.minDamage <= 0 || d.maxDamage <= 0 || d.minDamage != d.maxDamage) { why = "LineA.FixedDamage damage{" + d.minDamage + ".." + d.maxDamage + "} 非固定正整数（区间/零/负值拒认）"; return AtomRowDecodeOutcome.Rejected; }
                if (d.damageType != 0) { why = "LineA.FixedDamage damageType=" + d.damageType + "≠0(Normal)（Random/其它伤害类型不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                // 3) 原版 ca10 只读 damageCriteria（DealMultiDamage）；其余兄弟载荷本批只收中性（非中性休眠残形归旧 lane）。
                if (!PilotTruthHealNeutral(lg.heal)) { why = "LineA.FixedDamage 兄弟 heal 非中性（ca10 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthBuffNeutral(lg.buff)) { why = "LineA.FixedDamage 兄弟 buff 非中性（ca10 不读；本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "LineA.FixedDamage 兄弟 handBuff 非中性（ca10 不读；本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "LineA.FixedDamage 兄弟 manaBuff 非中性（ca10 不读；本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "LineA.FixedDamage 兄弟 summon 非中性（ca10 不读；本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                // 4) 目标：ta30_chosen 点定单位行（内置 ta30 适配器 shape；旧行为逐字不变）；会话507 起另收两个已注册干净 ta10 适配器的封闭形（敌方全池无裁剪 / 敌方随从随机裁剪）。
                //    不接 ta10 的其它筛选形、ta20/ta110/ta90/ta120…：非已证适配器/非封闭形一律 Rejected（交旧 lane/整卡不认领）。
                var t = dc.Target;
                if (t == null || t.Subject != AtomRowTargetSubject.Unit)
                { why = "LineA.FixedDamage 只收 ta30_chosen 点定单位目标行（当前 " + (t != null ? t.Subject + "/" + t.Shape + "/ta" + t.Ta : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                bool ta30Chosen = t.Ta == 30 && string.Equals(t.Shape, AtomRowComposerShapeTa30, StringComparison.Ordinal);
                if (!ta30Chosen)
                {
                    string tw = LineAFixedDamageTa10TargetWhy(row, t);
                    if (tw != null)
                    {
                        why = "LineA.FixedDamage 只收 ta30_chosen 点定单位目标行或已证 ta10 敌方池（ta10_allfiltered_clean·敌方全池无裁剪 / ta10_enemy_random_crop·敌方随从随机裁剪）（当前 " + (t != null ? t.Subject + "/" + t.Shape + "/ta" + t.Ta : "null") + "：" + tw + "）";
                        return AtomRowDecodeOutcome.Rejected;
                    }
                }
                row.Payload = new LineAFixedDamagePayload { Amount = d.minDamage, DamageType = d.damageType };
                return AtomRowDecodeOutcome.Accepted;
            }

            /// <summary>会话507 · ca10 固定伤害的 ta10 目标闸（纯读）：只认「已注册的干净适配器实例 + shape 一致 + 该行 truth targetCriteria 满足对应封闭形」。
            /// ⛔ 不筛候选、不裁剪、不掷骰；返回 null=接受，非 null=Rejected 原因。ta30 不走这里（旧路逐字保留）。</summary>
            internal static string LineAFixedDamageTa10TargetWhy(AtomRowComposerRowPlan row, AtomRowTargetSpec t)
            {
                if (t == null || t.Ta != 10) return "ta=" + (t != null ? t.Ta : -1) + "∉{10,30}";
                var c = row != null && row.Logic != null ? row.Logic.targetCriteria : null;
                if (c == null) return "ta10 targetCriteria 缺席";
                var adapter = row.TargetAdapter;
                // ① 线 B 既有 clean 适配器（SOR36 形）：先复核线 B 自己的干净封闭闸，再钉 FixedDamage 专属的敌方全池精确旗标形（任一叶子改写即离开封闭形）。
                if (ReferenceEquals(adapter, LineBTa10AllFilteredCleanAdapter.Instance))
                {
                    if (!string.Equals(t.Shape, LineBShapeTa10AllFilteredClean, StringComparison.Ordinal)) return "适配器实例与 shape=" + (t.Shape ?? "null") + " 不一致";
                    string cw = LineBTa10CleanCriteriaWhy(c);
                    if (cw != null) return "ta10_allfiltered_clean truth 形状不成立：" + cw;
                    return LineAFixedDamageTa10EnemyAllCriteriaWhy(c);
                }
                // ② 线 C 新适配器（SOR12 形）：与适配器 TryClassify 同一份封闭形判定（随机裁剪档）。
                if (ReferenceEquals(adapter, LineCTa10EnemyRandomCropAdapter.Instance))
                {
                    if (!string.Equals(t.Shape, LineCPaidShapeTa10EnemyRandomCrop, StringComparison.Ordinal)) return "适配器实例与 shape=" + (t.Shape ?? "null") + " 不一致";
                    return LineCPaidTa10EnemyRandomCropCriteriaWhy(c);
                }
                return "ta10 目标适配器不是已注册的干净适配器（" + (adapter != null ? adapter.Shape ?? "null" : "null") + "）";
            }

            /// <summary>会话507 · FixedDamage 专属 ta10 敌方全池封闭形（SOR36 truth 实读：敌方督军+随从+残骸全体 · 无裁剪 · 无任何筛选）。
            /// 在 LineBTa10CleanCriteriaWhy 之上把池旗/排除旗钉成精确值 ⇒ 任意单叶改写都离开封闭形。返回 null=符合。</summary>
            internal static string LineAFixedDamageTa10EnemyAllCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
            {
                if (c == null) return "targetCriteria 缺席";
                if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
                if (c.friendlyUnits != 0) return "friendlyUnits=" + c.friendlyUnits + "≠0（只收纯敌方池）";
                if (c.enemyUnits != 1) return "enemyUnits=" + c.enemyUnits + "≠1";
                if (c.includeHero != 1) return "includeHero=" + c.includeHero + "≠1（敌方全池形须含督军）";
                if (c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "≠1（敌方全池形须含随从）";
                if (c.includeRemnants != 1) return "includeRemnants=" + c.includeRemnants + "≠1（敌方全池形须含残骸）";
                if (c.includeSpells != 0) return "includeSpells=" + c.includeSpells + "≠0";
                if (c.includeWhispers != 0) return "includeWhispers=" + c.includeWhispers + "≠0";
                if (c.includeWeapons != 0) return "includeWeapons=" + c.includeWeapons + "≠0";
                if (c.includeHeroParts != 0) return "includeHeroParts=" + c.includeHeroParts + "≠0";
                if (c.includeSelf != 0) return "includeSelf=" + c.includeSelf + "≠0";
                if (c.excludeNotSelf != 0) return "excludeNotSelf=" + c.excludeNotSelf + "≠0";
                if (c.excludeSimilarCards != 0) return "excludeSimilarCards=" + c.excludeSimilarCards + "≠0";
                if (c.excludeTargetted != 0) return "excludeTargetted=" + c.excludeTargetted + "≠0";
                if (c.excludeFriendlyHero != 0) return "excludeFriendlyHero=" + c.excludeFriendlyHero + "≠0";
                if (c.excludeEnemyHero != 0) return "excludeEnemyHero=" + c.excludeEnemyHero + "≠0";
                if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "阵营/关键词/特性筛选非零";
                if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "条件格非零（conditionsFilter=" + c.conditionsFilter + " excludeCondition=" + c.excludeCondition + "）";
                if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "数值筛选非零";
                if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "spellType/selectFromChooseResolution 非零";
                if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
                if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
                if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "BoardCriteria 标量非零";
                if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "countCriteria 非中性";
                if (c.maxTargets != 0) return "maxTargets=" + c.maxTargets + "≠0（无裁剪全池形）";
                if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0（无裁剪全池形）";
                return null;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return LineARuntimeRowHealColumnWhy(pc);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (LineAFixedDamagePayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0; int deadSkipped = 0;
                // 日志只读标注（不改施加/计数）：ta30 行文案与旧版逐字相同；ta10 行标明目标适配器形状（随机裁剪 RNG 已在预解由 Resolver 消耗）。
                bool ta10Pool = ec.Step != null && ec.Step.Target != null && ec.Step.Target.Ta == 10;
                string ta30OrTa10 = ta10Pool ? ("ta10 敌方池·" + (ec.Step.TargetShape ?? "?")) : "ta30_chosen";
                string targetMode = ta10Pool ? ("ta10 敌方池 · 适配器 " + (ec.Step.TargetShape ?? "?")) : "ta30_chosen 点定目标";
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    if (!t.IsAlive)
                    {
                        deadSkipped++;
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca10 doDamage 固定 " + p.Amount + " 点 Normal ⇒ 目标已死/已离场，跳过 Hurt（不计命中）");
                        continue;
                    }
                    int hp0 = t.Health, mhp0 = t.MaxHealth;
                    bool wasRemnant = t.IsRemnant;
                    // 唯一伤害口：参数与旧 v9/v11 固定伤害 lane 逐项相同（actingCard=null 战术来源、deathType=DeathTypeOfSource(ctx,0)、kind=Spell）。ta10 行同一调用不变。
                    Hurt(ctx, t, p.Amount, by + "·伤害", actingCard: null, deathType: DeathTypeOfSource(ctx, 0), kind: DamageKind.Spell);
                    stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca10 doDamage 固定 " + p.Amount + " 点 Normal（" + targetMode + " · vo0 不掷骰" + (wasRemnant ? " · 残骸" : "") + "）⇒ 唯一原语 Hurt(amount=" + p.Amount + ", actingCard=null, deathType=DeathTypeOfSource(ctx,0), kind=Spell, source=\"" + by + "·伤害\") HP " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (t.IsAlive ? "" : " ☠") + "（存活 " + (t.IsAlive ? 1 : 0) + "）");
                }
                ctx.Log(by + "：ca10 doDamage 固定 " + p.Amount + " 点 Normal（LineA.FixedDamage · " + ta30OrTa10 + " · vo0/damageType0 · 无概率无倍率 · 兄弟载荷只入闸不施加）⇒ 目标 " + targets.Count + " 个 · 命中(调用 Hurt) " + stepHits + " · 已死跳过 " + deadSkipped + "；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 2 · Stun（ca130 Stun · ta30_chosen · 无闸固定形 → 唯一原语 CtlStunOne）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineAStunHandler : AtomRowHandler
        {
            internal static readonly LineAStunHandler Instance = new LineAStunHandler();
            LineAStunHandler() { }

            internal override string Kind { get { return "LineA.Stun"; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Stun; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg.chosenAbility != 130) return AtomRowDecodeOutcome.NotMine;
                // 1) 修饰：只收全中性（原版 stun 支只遍历 possibleTargets 调 AddStun，不读 num23/概率/宫主在场）。
                if (!row.Modifiers.IsNeutral) { why = "LineA.Stun 只收无闸固定形（playersAffected=" + lg.playersAffected + " furtherMultiplier=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "LineA.Stun multiplier 非缺席（动态倍率/重复不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                // 2) 兄弟载荷：原版 ca130 不读 damage/buff/heal/handBuff/manaBuff/summon；本批只收全中性固定形。
                //    （旧 combo_damage_stun 的 ca130 行带固定 damage 休眠缓冲 —— 那类卡由旧 lane 专属认领，本 handler 明确拒认、不抢权。）
                if (!PilotTruthDamageNeutral(lg.damage)) { why = "LineA.Stun 带非中性 damage{min=" + lg.damage.minDamage + ",max=" + lg.damage.maxDamage + ",type=" + lg.damage.damageType + ",vo=" + lg.damage.valueOptions + "}（休眠伤害残块不归本批 Stun 封闭形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff) || !AtomRowComposerHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
                { why = "LineA.Stun 兄弟载荷 heal/buff/handBuff/manaBuff/summon 非中性（只收无闸固定形）"; return AtomRowDecodeOutcome.Rejected; }
                // 3) 目标：ta30_chosen 点定单位行。
                var t = dc.Target;
                if (t == null || t.Subject != AtomRowTargetSubject.Unit || t.Ta != 30 || !string.Equals(t.Shape, AtomRowComposerShapeTa30, StringComparison.Ordinal))
                { why = "LineA.Stun 只收 ta30_chosen 点定单位目标行（当前 " + (t != null ? t.Subject + "/" + t.Shape + "/ta" + t.Ta : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new LineAStunPayload { Ca = 130 };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return LineARuntimeRowHealColumnWhy(pc);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (LineAStunPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                string source = ec.SourceName;   // 与旧 v19/控制 lane 同口径：by=步骤前缀、source=来源卡名
                int stepHits = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    bool already = t.Has(KeywordTable.Stun);       // 仅日志读状态；施加/重施加/免疫全由唯一原语判定
                    bool ok = CtlStunOne(ctx, t, by, source);
                    if (ok) stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca130 Stun（ta30_chosen 点定目标 · 无闸固定形 · 不读 damage/buff/概率）⇒ 唯一原语 CtlStunOne(by=\"" + by + "\", source=\"" + source + "\") " + (ok ? "返回真：已施加/重施加" : "返回假（非单位/不在场/unstunnable 免疫等）未施加") + (already ? "（此前已带 stun：不叠层、重播状态广播）" : "") + " Stun层=" + t.KwValue(KeywordTable.Stun));
                }
                ctx.Log(by + "：ca130 Stun（LineA.Stun · ta30_chosen · 唯一原语 CtlStunOne · 时限/免疫/重施加口径全在原语）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 非单位目标适配器 · linea_ca0_draw_any（ca0 drawCard 行的 truth 目标形状：targetCriteria 严格缺席/any）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineACa0DrawAnyAdapter : AtomRowTargetAdapter
        {
            internal const string ShapeKey = "linea_ca0_draw_any";
            internal static readonly LineACa0DrawAnyAdapter Instance = new LineACa0DrawAnyAdapter();
            LineACa0DrawAnyAdapter() { }

            internal override string Shape { get { return ShapeKey; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            /// <summary>只认 ca0 且 targetCriteria 严格缺席/any（全 0）的行；其它 ca / 带筛牌条件 → NotMine（交后续适配器或整卡拒认）。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 0) return false;
                if (!AtomRowComposerCriteriaStrictNeutral(lg.targetCriteria)) return false;
                spec = new AtomRowTargetSpec { Shape = ShapeKey, Ta = 0, Subject = AtomRowTargetSubject.Player, Criteria = lg.targetCriteria };
                return true;
            }

            /// <summary>非单位行：不调 ResolveUnitTargets；直接 Ok + 空表（handler 从 ec.Owner/ec.Ctx 取施放方）。</summary>
            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 3 · Draw（ca0 drawCard · 施放方玩家 · 固定 1 张干净形 → 唯一原语 RuleCore.Draw）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineADrawHandler : AtomRowHandler
        {
            internal static readonly LineADrawHandler Instance = new LineADrawHandler();
            LineADrawHandler() { }

            internal override string Kind { get { return "LineA.Draw"; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg.chosenAbility != 0) return AtomRowDecodeOutcome.NotMine;
                var t = dc.Target;
                if (t == null || t.Subject != AtomRowTargetSubject.Player || !string.Equals(t.Shape, LineACa0DrawAnyAdapter.ShapeKey, StringComparison.Ordinal))
                { why = "LineA.Draw 只收施放方玩家非单位行（当前 " + (t != null ? t.Subject + "/" + t.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                // 1) targetCriteria 必须严格缺席/any（targetsAffected==any 才走 AddDrawCard 抽牌库顶；有筛/有档走 AddDrawSpecificCard 选牌、不在本批）。
                if (!AtomRowComposerCriteriaStrictNeutral(lg.targetCriteria)) { why = "LineA.Draw targetCriteria 非 strictly any/缺席（筛牌/条件/选牌抽不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                // 2) 归属：只收 playersAffected==10(Self) 抽施放方；Both/Enemy/None 拒认。
                if (lg.playersAffected != 10) { why = "LineA.Draw playersAffected=" + lg.playersAffected + "≠10(Self)（只收抽施放方）"; return AtomRowDecodeOutcome.Rejected; }
                // 3) 数量与闸：原版 num23 = (multiplier.targetsAffected==any ? 1 : …) × (furtherMultiplier>0 时 furtherMultiplier)；本批只收 multiplier 缺席/any 且 fm=0 ⇒ 固定 1 张。
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "LineA.Draw multiplier 非缺席/any（选牌/计数/动态数量不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.furtherMultiplier != 0) { why = "LineA.Draw furtherMultiplier=" + lg.furtherMultiplier + "≠0（倍率抽牌数量不归本批固定 1 张形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "LineA.Draw chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率抽牌不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "LineA.Draw checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（条件闸不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                // 4) 兄弟载荷：原版 ca0 只走 AddDrawCard；带 handBuff / manaBuff / buff / 伤害 / 治疗 / 召唤的复合行属旧路/他线（如 SW61/SW44 等），本批一律拒认。
                if (!PilotTruthDamageNeutral(lg.damage)) { why = "LineA.Draw 同行 damage 非中性（复合抽牌行不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthHealNeutral(lg.heal)) { why = "LineA.Draw 同行 heal 非中性（复合抽牌行不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthBuffNeutral(lg.buff)) { why = "LineA.Draw 同行 buff 非中性（休眠/复合 buff 不归本批干净形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "LineA.Draw 同行 handBuff 非中性（手牌减费/手牌增益不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "LineA.Draw 同行 manaBuff 非中性（回能/能量增益不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "LineA.Draw 同行 summon 非中性（复合召唤不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new LineADrawPayload { Amount = 1 };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return LineARuntimeRowHealColumnWhy(pc);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (LineADrawPayload)ec.Step.Payload;
                var ctx = ec.Ctx; int owner = ec.Owner; string by = ec.By;
                var ps = ctx.Players[owner];
                int hand0 = ps.Hand.Count, deck0 = ps.Deck.Count, discard0 = ps.Discard.Count, fatigue0 = ps.Fatigue;
                int stepHits = 0;
                for (int n = 0; n < p.Amount; n++)
                {
                    if (ctx.IsOver)
                    {
                        ctx.Log(by + "：ca0 drawCard（LineA.Draw · 玩家 " + owner + " · 第 " + (n + 1) + "/" + p.Amount + " 张）⇒ ctx.IsOver 已终局，跳过 RuleCore.Draw（不计命中）");
                        break;
                    }
                    // 唯一抽牌口：RuleCore.Draw(ctx, owner)（asDraw 缺省 true：发 Draw 广播/置 DrawnThisTurn；手牌上限、满手入墓、牌库空疲劳/洗回全在原语）。
                    RuleCore.Draw(ctx, owner);
                    stepHits++;
                }
                ctx.Log(by + "：ca0 drawCard（LineA.Draw · playersAffected=10 Self · 固定 " + p.Amount + " 张 · vo0/无倍率/无手牌增益）⇒ 唯一原语 RuleCore.Draw(ctx, owner=" + owner + ") 调用 " + stepHits + "/" + p.Amount + " 次 · 施放方手牌 " + hand0 + "→" + ps.Hand.Count + " 牌库 " + deck0 + "→" + ps.Deck.Count + " 弃牌 " + discard0 + "→" + ps.Discard.Count + " 疲劳 " + fatigue0 + "→" + ps.Fatigue + (ps.Fatigue != fatigue0 ? "（牌库空：疲劳伤害归原语）" : "") + "；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
        }
    }
}
