// StructuredAbility_AtomComposer_LineA_Destroy.cs — 会话509 · v23–v24 通用原子组合器 · 线 A 新原子：Destroy（ca110 · chosenAbility=110）
//
// ── 原版实读（第一权威 = Ghidra 伪 C `d:/2/tools/decomp_full/`；可读旁证 = clean `AbilityLogic.cs` / `BattleManager.cs`）──────
//   · AbilityLogic__PlayAbility.c:1040-1100（`if (iVar8 != 0x6e) return;` 起；clean AbilityLogic.cs:1171-1219，条件写法略异但分支一致）：
//       - 只读 `abilityData.actingCard`(+0x18) / `abilityData.priority`(+0x44) / `abilityData.blockPlayerActions`(+0x48) 与 `possibleTargets`(+0x78)；
//         damageCriteria / healCriteria / buffEffect / summonCriteria / handBuff / manaBuff / 概率 / 倍率一概不读。
//       - 死因码（DestroyUnit 第 5 实参）先由 actingCard 预算：
//           actingCard != null 且 `SupportMethods.IsSpellType(actingCard.cardType)`（SupportMethods.cs:793-801：只认 Tactic(20) / Whispers(40)）⇒ 30 Tactic；
//           actingCard == null ⇒ 保持初值 0 Unknown；
//           否则若 `actingCard.IsUnit()`（Minion/Hero）且 trigger(param_4 / local_res20) ∈ {50 UnitAttack, 60} ⇒
//               `actingCard.isPlayer == IsPlayerTurn()` ? 15(CombatDefender) : 10(CombatAttacker)；
//           其余（单位触发但 trigger 非 50/60、非单位非术法…）⇒ 0 Unknown。
//       - 逐 target ∈ possibleTargets：`if (!target.HasCurrentTrait(0x136 invulnerable)) DestroyUnit(actingCard, target, priority, deathType, blockPlayerActions)`。
//           ⇒ 只有 invulnerable 被跳过；已死/残骸不在本循环另设闸（目标池由 GetTargets 决定；残骸是否入池由 truth targetCriteria 的 includeRemnants/残骸筛选决定）。
//   · BattleManager__DestroyUnit.c:29/82/84（clean BattleManager.cs:19521-19551）：只组 BattleAction(0x2d destroyUnit) 入队 + `targetCard.SetAsUnitDestroyed()`；
//     真正离场在 `BattleManager__ResolveDestroyUnit.c`（:194 HasToTransformIntoRemnant；:371/:703 TriggerUnitBacklashActions；:464 组 0x48 transformToRemnant 入队；
//     已在场残骸(+0x65≠0)走既有直接摧毁支；全文无 Survivor/CheckIfDead）。⇒ 摧毁 ≠ 伤害。
//   · 唯一原语 = 会话477 已验收的 `CtlDestroyOne` / `CtlDestroyDeathType`（StructuredAbility_Control.cs:495-532）：不走 Hurt、不减护甲/不触发护甲吸收；
//     已死(!IsAlive)/不在场/Invulnerable 跳过；alive ⇒ Health=0 → CleanupDeaths(actingCard, deathType, maySurvive:false) → 非延后批 TryCreditKill。
//     残骸/亡语/Backlash/死亡广播/击杀归属全沿既有 CleanupDeaths；⛔ 本文件不重造任何伤害/死亡/翻面/记账原语。
//
// ── 本原子做什么（只注册进 LineA 槽；不认卡号、不读 truth 以外状态、不改旧 lane）────────────────────────────────────────────
//   · Kind = "LineA.Destroy"；TargetRole = Destroy（告知 Resolver 本行角色）；只解 `chosenAbility==110` 行，其它 ca 一律 NotMine 让位。
//   · truth 封闭形状闸（任一不合 ⇒ Rejected 返回原因；内核 DecodeRowList 整卡 false、零 Drift、零计数、零执行、交旧路）：
//       ① 修饰全中性：playersAffected / furtherMultiplier / chanceOfHappening / checkIfCasterInPlay 全 0（`row.Modifiers.IsNeutral`），
//          `multiplier` 严格缺席/any（`AtomRowComposerCriteriaStrictNeutral`）。
//          依据：ca110 支只遍历 GetTargets(this.targetCriteria) 后的 possibleTargets；未实读/未对拍它消费概率、追加倍率或次数乘区（chance/fm/multiplier），只收无闸固定形。
//          实读到的 truth 反例：Bitter Blows ca110 行 playersAffected=10 → 本闸拒认（不猜它是否原版脏数据）。
//       ② 同行兄弟载荷必须全中性（原版 ca110 一支不读它们；未逐个证明「只投影不施加」的残形一律不收）：
//          damage（PilotTruthDamageNeutral）/ heal / buff / handBuff（严格含 targetCriteria）/ manaBuff / summon。
//          实读到的 truth 反例：SW26/SW53/EC49 带非中性 buff、UM116 带伤害、SOR51/Bitter Blows 带 damage+buff → 拒认。
//       ③ 目标行：Subject 必须是 Unit，且必须由「已注册的单位目标适配器实例 + shape 名一致 + 各自封闭形复检」三者同时成立：
//            · ta30_chosen                    → AtomTa30ChosenTargetAdapter.Instance（纯 ta30，AtomOnlyTaWhy）；
//            · ta10_allfiltered_clean         → LineBTa10AllFilteredCleanAdapter.Instance（LineBTa10CleanCriteriaWhy）；
//            · ta90_target_if_meets_criteria  → LineBTa90TargetIfMeetsCriteriaAdapter.Instance（LineBTa90TargetIfMeetsCriteriaWhy）；
//            · ta110_adjacent_to_chosen       → LineBTa110AdjacentToChosenAdapter.Instance（LineBTa110AdjacentToChosenWhy）。
//          ⛔ 不新写任何候选筛选/排序/裁剪/随机：收件人表完全由适配器 → 唯一共享 ResolveUnitTargets 预解产生。
//          ta20(无 self 载体)/ta120 friendlyHero/ta150/任意未登记/伪造适配器 ⇒ Rejected；已知 ta10 带 maxTargets 裁剪等未注册到 ca110 的形 → 由内核判 targetCriteria 非已注册，整卡静默不认领。
//          （本批实读 truth ca110 行只用 ta30/ta10/ta20/ta90；ta10/ta90/ta110 作为通用框架目标面开放，封闭形由线 B 既有适配器负责。）
//   · 死因码从入口帧/执行上下文取（`AtomDestroyResolveDeathType`）：
//       – Binding.ActingCard == None（内置 trigger0_tactic 普通战术正文）：战术牌不在棋盘，credit acting=None；`CtlDestroyDeathType(ctx, null, ec.Card, trigger)` 对 CardDef.Type∈{tactic,whispers,defence} → 30 Tactic；其它 → 0。
//       – Binding.ActingCard == CarrierUnit（线 C 付费单位帧口径：执行期 ctx.ActingUnit=载体）：用该 UnitState 调同一 `CtlDestroyDeathType(ctx, ctx.ActingUnit, actor.Card, trigger)`：
//           trigger∈{50,60} ⇒ 载体座位 == ctx.Active ? 15 : 10；其余 → 0 Unknown；载体缺席但卡本身是术法牌类型（理论的载体帧）→ 30；否则 deathType 判不了。
//       – 其余/缺失载体且非术法牌：判不了（decidable=false）⇒ 本行不调摧毁、记日志/自身计数，绝不默猜 20/30/10。现有两帧都不会走到此支（内置帧=None；线 C 白名单不含本 Kind）。
//       – 击杀归属 actingCard：None→null（同旧 RunCtlDestroy 的战术口径）；CarrierUnit→ctx.ActingUnit（同线 C 的载体口径）。
//   · 执行：逐目标调 `CtlDestroyOne(ctx, actingCard, deathType, t, by, source)`：
//       已死(!IsAlive)/不在场 ⇒ 原语 false（跳过）；Invulnerable ⇒ 原语记日志跳过；alive（含在场残骸 IsRemnant=true）⇒ 置 0 血 → CleanupDeaths。
//       hits（ExecuteRow 返回）= 原语返回 true 的目标数（实际被摧毁，含把带 remnant 词的单位打成残骸/把在场残骸送进弃牌堆）。
//   · 独立计数（自有静态字段，不读写旧 `_atomKit` / v21 / v22 / 内核 9 计数其它列）：rows/calls/destroyed/skippedDead/skippedInvulnerable/destroyedRemnant/skippedOther + lastDeathType/Decidable/Trigger/ActingSource。
//       内核 runs/steps/hits/declined 仍按通用行执行器口径累计（本原子不触碰 heals/healActual/statHits/traitHits）。
//   · ForTest 诊断口（仅供 Editor/ownerprobe 断言；⛔ 生产侧别调）：纯解码快照（整卡帧闸 / 单 ability 行列表）+ 合成 truth 驱动同一真实帧解码/守卫/预解/调度。
//       合成驱动跳过 RuntimeProjectionWhy（合成 DTO 无对应运行期 CardDef 投影）；真实运行期投影漂移用 live 卡原位突变另行验证。
// =============================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineAAtomDestroyKind = "LineA.Destroy";

        // ── 载荷（handler 私有只读）────────────────────────────────────────────────────────────────────────
        sealed class LineADestroyPayload : AtomRowPayload
        {
            internal int Ca;   // 恒 110（只读诊断；执行体不读）
        }

        // ── 自有独立计数 / 最近一次执行只读诊断（⛔ 不触碰旧计数）──────────────────────────────────────────────
        static int _atomDestroyRows, _atomDestroyCalls, _atomDestroyed, _atomDestroySkippedDead, _atomDestroySkippedInvulnerable, _atomDestroyedRemnant, _atomDestroySkippedOther;
        static int _atomDestroyLastDeathType, _atomDestroyLastDeathDecidable, _atomDestroyLastTrigger, _atomDestroyLastActingSource;

        public static int StructuredAtomDestroyRowsForTest { get { return _atomDestroyRows; } }
        public static int StructuredAtomDestroyCallsForTest { get { return _atomDestroyCalls; } }
        public static int StructuredAtomDestroyedForTest { get { return _atomDestroyed; } }
        public static int StructuredAtomDestroySkippedDeadForTest { get { return _atomDestroySkippedDead; } }
        public static int StructuredAtomDestroySkippedInvulnerableForTest { get { return _atomDestroySkippedInvulnerable; } }
        public static int StructuredAtomDestroyedRemnantForTest { get { return _atomDestroyedRemnant; } }
        public static int StructuredAtomDestroySkippedOtherForTest { get { return _atomDestroySkippedOther; } }
        public static int StructuredAtomDestroyLastDeathTypeForTest { get { return _atomDestroyLastDeathType; } }
        public static int StructuredAtomDestroyLastDeathDecidableForTest { get { return _atomDestroyLastDeathDecidable; } }
        public static int StructuredAtomDestroyLastTriggerForTest { get { return _atomDestroyLastTrigger; } }
        public static int StructuredAtomDestroyLastActingSourceForTest { get { return _atomDestroyLastActingSource; } }
        public static void ResetStructuredAtomDestroyForTest()
        {
            _atomDestroyRows = 0; _atomDestroyCalls = 0; _atomDestroyed = 0; _atomDestroySkippedDead = 0; _atomDestroySkippedInvulnerable = 0; _atomDestroyedRemnant = 0; _atomDestroySkippedOther = 0;
            _atomDestroyLastDeathType = 0; _atomDestroyLastDeathDecidable = 0; _atomDestroyLastTrigger = 0; _atomDestroyLastActingSource = 0;
        }
        static string AtomDestroyCountersText()
        {
            return "destroyRows=" + _atomDestroyRows + " destroyCalls=" + _atomDestroyCalls + " destroyed=" + _atomDestroyed + " skippedDead=" + _atomDestroySkippedDead
                + " skippedInvulnerable=" + _atomDestroySkippedInvulnerable + " destroyedRemnant=" + _atomDestroyedRemnant + " skippedOther=" + _atomDestroySkippedOther
                + " lastDeathType=" + _atomDestroyLastDeathType + " decidable=" + _atomDestroyLastDeathDecidable;
        }

        static string AtomDestroyDeathTypeLabel(int deathType)
        {
            switch (deathType)
            {
                case UnitDeathType.Unknown: return "Unknown(0)";
                case UnitDeathType.CombatAttacker: return "CombatAttacker(10)";
                case UnitDeathType.CombatDefender: return "CombatDefender(15)";
                case UnitDeathType.Ability: return "Ability(20)";
                case UnitDeathType.Tactic: return "Tactic(30)";
                case UnitDeathType.Poison: return "Poison(40)";
                default: return deathType.ToString();
            }
        }

        // ── 目标适配器封闭白名单（ca110 专用；不新写筛选，只认已注册实例 + 封闭形复检）────────────────────────────
        internal static string AtomDestroyTargetClosedWhy(AtomRowTargetSpec t, AtomRowTargetAdapter adapter)
        {
            if (t == null) return "目标规格缺席";
            if (t.Subject != AtomRowTargetSubject.Unit) return "只收单位目标行（当前 Subject=" + t.Subject + " shape=" + (t.Shape ?? "null") + " ta=" + t.Ta + "）";
            if (adapter == null) return "目标适配器未绑定";
            if (ReferenceEquals(adapter, AtomTa30ChosenTargetAdapter.Instance))
            {
                if (t.Ta != 30 || !string.Equals(t.Shape, AtomRowComposerShapeTa30, StringComparison.Ordinal)) return "ta30 适配器实例与 shape/ta 不一致（shape=" + (t.Shape ?? "null") + " ta=" + t.Ta + "）";
                string cw = AtomOnlyTaWhy(t.Criteria, 30);
                return cw == null ? null : "ta30_chosen truth 封闭形不成立：" + cw;
            }
            if (ReferenceEquals(adapter, LineBTa10AllFilteredCleanAdapter.Instance))
            {
                if (t.Ta != 10 || !string.Equals(t.Shape, LineBShapeTa10AllFilteredClean, StringComparison.Ordinal)) return "ta10 适配器实例与 shape/ta 不一致（shape=" + (t.Shape ?? "null") + " ta=" + t.Ta + "）";
                string cw = LineBTa10CleanCriteriaWhy(t.Criteria);
                return cw == null ? null : "ta10_allfiltered_clean truth 封闭形不成立：" + cw;
            }
            if (ReferenceEquals(adapter, LineBTa90TargetIfMeetsCriteriaAdapter.Instance))
            {
                if (t.Ta != 90 || !string.Equals(t.Shape, LineBShapeTa90TargetIfMeetsCriteria, StringComparison.Ordinal)) return "ta90 适配器实例与 shape/ta 不一致（shape=" + (t.Shape ?? "null") + " ta=" + t.Ta + "）";
                string cw = LineBTa90TargetIfMeetsCriteriaWhy(t.Criteria);
                return cw == null ? null : "ta90_target_if_meets_criteria truth 封闭形不成立：" + cw;
            }
            if (ReferenceEquals(adapter, LineBTa110AdjacentToChosenAdapter.Instance))
            {
                if (t.Ta != 110 || !string.Equals(t.Shape, LineBShapeTa110AdjacentToChosen, StringComparison.Ordinal)) return "ta110 适配器实例与 shape/ta 不一致（shape=" + (t.Shape ?? "null") + " ta=" + t.Ta + "）";
                string cw = LineBTa110AdjacentToChosenWhy(t.Criteria);
                return cw == null ? null : "ta110_adjacent_to_chosen truth 封闭形不成立：" + cw;
            }
            return "目标适配器 " + (adapter.Shape ?? "null") + " 不在 LineA.Destroy 已证封闭白名单 {ta30_chosen, ta10_allfiltered_clean, ta90_target_if_meets_criteria, ta110_adjacent_to_chosen}";
        }

        // ── 死因码 / 击杀归属：从入口帧 Binding + 执行上下文取（原版 PlayAbility ca110 前导）───────────────────────────
        /// <summary>本次执行里代表原版 actingCard 的在场单位（仅载体帧）：绑定 ActingCard==CarrierUnit 时取线 C 执行期 ctx.ActingUnit；普通战术帧(None)恒 null。</summary>
        internal static UnitState AtomDestroyActingUnitForCredit(AtomRowExecuteContext ec)
        {
            if (ec == null || ec.Ctx == null) return null;
            var b = ec.Binding ?? (ec.Plan != null ? ec.Plan.Binding : null);
            if (b == null) return null;
            if (b.ActingCard == AtomRowActorSource.None) return null;
            if (b.ActingCard == AtomRowActorSource.CarrierUnit) return ec.Ctx.ActingUnit;
            return null;
        }

        /// <summary>ca110 死因码解析（复用既有 CtlDestroyDeathType）。decidable=false ⇒ 入口上下文不足，不猜、不调摧毁。</summary>
        internal static int AtomDestroyResolveDeathType(AtomRowExecuteContext ec, out bool decidable)
        {
            decidable = false;
            if (ec == null) return UnitDeathType.Unknown;
            var ctx = ec.Ctx;
            var b = ec.Binding ?? (ec.Plan != null ? ec.Plan.Binding : null);
            int trigger = b != null ? b.Trigger : 0;
            var src = b != null ? b.ActingCard : AtomRowActorSource.None;
            var def = ec.Card;
            if (src == AtomRowActorSource.None)
            {
                // 普通战术正文：actingCard = 打出的战术牌本身（非棋盘 UnitState）⇒ 旧原语按 CardDef.Type 判术法牌类型 → 30 Tactic；其它类型 → 0。
                decidable = def != null;
                return CtlDestroyDeathType(ctx, null, def, trigger);
            }
            if (src == AtomRowActorSource.CarrierUnit)
            {
                var actor = ctx != null ? ctx.ActingUnit : null;
                if (actor != null && actor.Card != null)
                {
                    decidable = true;
                    return CtlDestroyDeathType(ctx, actor, actor.Card, trigger);
                }
                // 无载体对象：只有「卡本身是术法牌类型」时原版 actingCard 仍是该牌本身 → 30，可判；否则判不了。
                if (def != null && CtlDestroyDeathType(null, null, def, 0) == UnitDeathType.Tactic)
                {
                    decidable = true;
                    return UnitDeathType.Tactic;
                }
                return UnitDeathType.Unknown;
            }
            // ChosenUnit / OwnerSeat 等未在 ca110 已证帧中出现过的 ActingCard 归属：上下文不足，不猜。
            return UnitDeathType.Unknown;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 · Destroy（ca110 · chosenAbility=110 · 已注册单位适配器目标 → 唯一原语 CtlDestroyOne）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineADestroyHandler : AtomRowHandler
        {
            internal static readonly LineADestroyHandler Instance = new LineADestroyHandler();
            LineADestroyHandler() { }

            internal override string Kind { get { return LineAAtomDestroyKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Destroy; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) { why = "LineA.Destroy 行/Logic 为空"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chosenAbility != 110) return AtomRowDecodeOutcome.NotMine;
                // ① 修饰：只收无闸固定形（playersAffected / furtherMultiplier / chanceOfHappening / checkIfCasterInPlay 全 0；multiplier 严格中性）。
                if (!row.Modifiers.IsNeutral)
                {
                    why = "LineA.Destroy 只收无闸固定形（playersAffected=" + lg.playersAffected + " furtherMultiplier=" + lg.furtherMultiplier + " chanceOfHappening=" + lg.chanceOfHappening + " checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "）";
                    return AtomRowDecodeOutcome.Rejected;
                }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "LineA.Destroy multiplier 非缺席/any（动态倍率/重复次数不归本批固定形）"; return AtomRowDecodeOutcome.Rejected; }
                // ② 同行兄弟载荷：原版 ca110 支一律不读；只收全中性残形（未证明为死数据的非中性残块一律拒认）。
                if (!PilotTruthDamageNeutral(lg.damage)) { why = "LineA.Destroy 同行 damage{min=" + lg.damage.minDamage + ",max=" + lg.damage.maxDamage + ",type=" + lg.damage.damageType + ",vo=" + lg.damage.valueOptions + "} 非中性（ca110 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthHealNeutral(lg.heal)) { why = "LineA.Destroy 同行 heal{min=" + lg.heal.minValue + ",max=" + lg.heal.maxValue + ",vo=" + lg.heal.valueOptions + "} 非中性（ca110 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthBuffNeutral(lg.buff)) { why = "LineA.Destroy 同行 buff 非中性（buffType=" + lg.buff.buffType + " trait=" + lg.buff.trait + " traitValue=" + lg.buff.traitValue + "；ca110 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "LineA.Destroy 同行 handBuff 非中性（ca110 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "LineA.Destroy 同行 manaBuff 非中性（manaAmount=" + lg.manaBuff.manaAmount + "；ca110 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "LineA.Destroy 同行 summon 非中性（ca110 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                // ③ 目标：必须是已注册单位适配器实例产出并通过其封闭形复检；不新筛任何人。
                var t = dc != null ? dc.Target : null;
                string tw = AtomDestroyTargetClosedWhy(t, row.TargetAdapter);
                if (tw != null) { why = "LineA.Destroy " + tw; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new LineADestroyPayload { Ca = 110 };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                // ca110 非 ca20 固定治疗行：运行期 abilityHeal(ai,li) 必须为空（与线 A 其它原子同源）。其它运行期列由内置帧通用逐行核。
                return LineARuntimeRowHealColumnWhy(pc);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                if (ec == null || ec.Ctx == null || ec.Step == null) return 0;
                var p = ec.Step.Payload as LineADestroyPayload;
                var ctx = ec.Ctx;
                var targets = ec.Targets ?? new List<UnitState>();
                string by = ec.By ?? "原子引擎[RowComposer]·destroy";
                string source = string.IsNullOrEmpty(ec.SourceName) ? "Destroy" : ec.SourceName;
                var b = ec.Binding ?? (ec.Plan != null ? ec.Plan.Binding : null);
                int trigger = b != null ? b.Trigger : 0;
                _atomDestroyRows++;
                bool decidable;
                int deathType = AtomDestroyResolveDeathType(ec, out decidable);
                _atomDestroyLastDeathType = deathType; _atomDestroyLastDeathDecidable = decidable ? 1 : 0; _atomDestroyLastTrigger = trigger;
                _atomDestroyLastActingSource = b != null ? (int)b.ActingCard : (int)AtomRowActorSource.None;
                if (p == null || p.Ca != 110)
                {
                    ctx.Log(by + "：ca110 Destroy 载荷缺失/畸形 ⇒ 本步不执行（不计命中）");
                    return 0;
                }
                if (!decidable)
                {
                    ctx.Log(by + "：ca110 Destroy（LineA.Destroy）入口上下文不足，死因码判不了（ActingCard=" + (b != null ? b.ActingCard.ToString() : "null") + " trigger=" + trigger + " ctx.ActingUnit=" + (ctx.ActingUnit != null ? "有" : "无") + "）⇒ 不调摧毁（⛔ 不默猜死因、不半执行）");
                    return 0;
                }
                string dtLabel = AtomDestroyDeathTypeLabel(deathType);
                UnitState actingCard = AtomDestroyActingUnitForCredit(ec);
                int stepHits = 0, stepCalls = 0, stepDestroyed = 0, stepDead = 0, stepInvuln = 0, stepRemnants = 0, stepOther = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    // 只读快照：用于把原语返回假归因到自身计数/日志（判定本身全交 CtlDestroyOne）。
                    bool wasAlive = t.IsAlive;
                    bool wasInvuln = t.Has(ConditionEval.Invulnerable);
                    bool wasRemnant = t.IsRemnant;
                    int hp0 = t.Health, arm0 = t.Armor;
                    stepCalls++; _atomDestroyCalls++;
                    // 唯一摧毁原语（会话477 已验收 CtlDestroyOne）：已死/不在场/Invulnerable 拒；alive ⇒ Health=0 → CleanupDeaths → TryCreditKill。⛔ 不经 Hurt、不减护甲。
                    bool ok = CtlDestroyOne(ctx, actingCard, deathType, t, by, source);
                    if (ok)
                    {
                        stepHits++; stepDestroyed++; _atomDestroyed++;
                        if (wasRemnant) { stepRemnants++; _atomDestroyedRemnant++; }
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca110 Destroy（LineA.Destroy · 第 " + (k + 1) + "/" + targets.Count + " 个目标" + (wasRemnant ? " · 在场残骸" : "") + "）⇒ 唯一原语 CtlDestroyOne(actingCard=" + (actingCard != null ? "载体「" + actingCard.Name + "」" : "null") + ", deathType=" + dtLabel + ", target=\"" + (t.Name ?? "?") + "\") 返回真：HP " + hp0 + "→" + t.Health + "（护甲 " + arm0 + "→" + t.Armor + " 不参与；⛔ 未走 Hurt）☠ → CleanupDeaths（残骸/亡语/死亡广播/击杀归属沿旧链）");
                    }
                    else if (!wasAlive)
                    {
                        stepDead++; _atomDestroySkippedDead++;
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca110 Destroy ⇒ 目标已死/已离场（IsAlive=false）跳过（CtlDestroyOne 返回假，不计命中）");
                    }
                    else if (wasInvuln)
                    {
                        stepInvuln++; _atomDestroySkippedInvulnerable++;
                        // 原语内部已打 Invulnerable 挡下日志；此处只归因计数。
                    }
                    else
                    {
                        stepOther++; _atomDestroySkippedOther++;
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca110 Destroy ⇒ 目标不在场/原语未执行（CtlDestroyOne 返回假，不计命中）");
                    }
                }
                ctx.Log(by + "：ca110 Destroy（" + LineAAtomDestroyKind + " · " + (ec.Step.TargetShape ?? "?") + (ec.Step.Target != null ? " ta" + ec.Step.Target.Ta : "") + " · 原版 PlayAbility case110 → DestroyUnit → ResolveDestroyUnit；唯一原语 CtlDestroyOne，⛔ 不经 Hurt/不减护甲）⇒ 目标 " + targets.Count + " 个 · 调用原语 " + stepCalls + " 次 · 摧毁 " + stepDestroyed + "（其中在场残骸 " + stepRemnants + "）· 已死跳过 " + stepDead + " · Invulnerable 跳过 " + stepInvuln + " · 其它未执行 " + stepOther + " · deathType=" + dtLabel + " trigger=" + trigger + " actingSource=" + (b != null ? b.ActingCard.ToString() : "None") + "；自身计数[" + AtomDestroyCountersText() + "]；内核计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest 诊断/合成夹具口（⛔ 生产侧别调；不改任何产品状态机，只复用真实帧/内核函数）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class AtomDestroySynthSnapshotForTest
        {
            public bool Decoded;
            public string FrameKey, Why;
            public int Rows;
            public int[] RowCa;
            public string[] RowKind, RowShape;
            public int[] RowSubject;
            public int[] RowTargetTa;
        }

        static AtomDestroySynthSnapshotForTest AtomDestroyFillSynthSnapshot(AtomRowComposerPlan plan, bool decoded, string why, string frameKey)
        {
            var snap = new AtomDestroySynthSnapshotForTest { Decoded = decoded, Why = why, FrameKey = frameKey, Rows = 0 };
            var steps = decoded && plan != null ? plan.Steps : null;
            int n = steps != null ? steps.Count : 0;
            snap.Rows = n;
            snap.RowCa = new int[n]; snap.RowKind = new string[n]; snap.RowShape = new string[n]; snap.RowSubject = new int[n]; snap.RowTargetTa = new int[n];
            for (int i = 0; i < n; i++)
            {
                var st = steps[i];
                snap.RowCa[i] = st.Ca; snap.RowKind[i] = st.Kind; snap.RowShape[i] = st.TargetShape; snap.RowSubject[i] = st.Target != null ? (int)st.Target.Subject : 0; snap.RowTargetTa[i] = st.Target != null ? st.Target.Ta : -1;
            }
            return snap;
        }

        static CardDef AtomDestroySynthTacticCardDef(CardAbilitiesTruth.CardDto tc)
        {
            string id = string.IsNullOrEmpty(tc.id) ? "B531_SYNTH" : tc.id;
            string name = string.IsNullOrEmpty(tc.name) ? id : tc.name;
            return new CardDef(id, name, "tactic", "", "common", "Test", 0, 0, 0, 0);
        }

        /// <summary>ForTest 纯解码：合成 truth CardDto → 内置 trigger0_tactic 帧的真实整卡闸 + AtomComposerDecodeRowList（不跑运行期投影、零计数零 Drift）。</summary>
        public static AtomDestroySynthSnapshotForTest StructuredAtomDestroyWholeCardDecodeSynthForTest(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null) return AtomDestroyFillSynthSnapshot(null, false, "truth 为空", null);
            AtomComposerEnsureKernel();
            var card = AtomDestroySynthTacticCardDef(tc);
            AtomRowComposerPlan plan; string why;
            bool ok = AtomTrigger0TacticFrame.Instance.TryDecodeTruth(card, tc, out plan, out why);
            return AtomDestroyFillSynthSnapshot(plan, ok && plan != null, why, ok && plan != null ? plan.FrameKey : null);
        }

        /// <summary>ForTest 纯解码：合成 truth CardDto 的指定 ability 直接过 AtomComposerDecodeRowList（行级/目标适配器/handler 三态；不要求卡种/行数等帧级闸；零计数零 Drift）。</summary>
        public static AtomDestroySynthSnapshotForTest StructuredAtomDestroyRowListDecodeSynthForTest(CardAbilitiesTruth.CardDto tc, int abilityIndex)
        {
            if (tc == null) return AtomDestroyFillSynthSnapshot(null, false, "truth 为空", null);
            AtomComposerEnsureKernel();
            var card = AtomDestroySynthTacticCardDef(tc);
            List<AtomRowComposerRowPlan> steps; string why;
            bool ok = AtomComposerDecodeRowList(card, tc, abilityIndex, string.IsNullOrEmpty(tc.id) ? "B531_SYNTH" : tc.id, string.IsNullOrEmpty(tc.name) ? "B531_SYNTH" : tc.name, out steps, out why);
            var plan = new AtomRowComposerPlan { Steps = steps };
            return AtomDestroyFillSynthSnapshot(plan, ok && steps != null, why, null);
        }

        /// <summary>ForTest：合成 truth CardDto 走内置帧真实 TryDecodeTruth → PreExecutionGuard → PreResolveTargets（适配器→ResolveUnitTargets）→ TryPayGate → Dispatch（同一 handler.ExecuteRow/同一内核计数）。
        /// ⚠ 跳过 RuntimeProjectionWhy（合成 DTO 没有对应运行期 CardDef 投影）；真实投影漂移由 live 卡原位突变断言验证。零隐藏状态。</summary>
        public static bool StructuredAtomDestroyExecuteSynthForTest(BattleContext ctx, int owner, UnitState chosen, CardAbilitiesTruth.CardDto tc, out int fired, out string why)
        {
            fired = 0; why = null;
            if (ctx == null || tc == null || owner < 0 || owner > 1) { why = "参数非法（ctx/tc/owner）"; return false; }
            AtomComposerEnsureKernel();
            var card = AtomDestroySynthTacticCardDef(tc);
            AtomRowComposerPlan plan; string fw;
            if (!AtomTrigger0TacticFrame.Instance.TryDecodeTruth(card, tc, out plan, out fw) || plan == null || plan.Frame == null) { why = "帧拒认：" + (fw ?? "?"); return false; }
            var frame = plan.Frame;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) { why = "PreExecutionGuard 让路"; return false; }
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) { why = "PreResolveTargets 失败"; return false; }
            string denyWhy;
            if (!frame.TryPayGate(req, plan, out denyWhy)) { why = "TryPayGate：" + (denyWhy ?? "deny"); return false; }
            bool ok = frame.Dispatch(req, plan, resolved, out fired);
            if (!ok) why = "Dispatch 返回假";
            return ok;
        }

        /// <summary>ForTest：直调同一 LineADestroyHandler.ExecuteRow，但用「载体帧」Binding（ActingCard=CarrierUnit）与显式执行上下文 ctx.ActingUnit。
        /// 仅供验证单位触发类入口帧的死因码取值（trigger∈{50,60} → 同 ctx.Active 方 15 / 异方 10；其它 → 0；载体缺席 → 判不了且不调原语）与载体击杀归属。
        /// ⛔ 不是生产入口：现有帧都不走这里；不改 Dispatch 计数（runs/steps/hits 仍只由真实帧 Dispatch 记账，本口只动本原子自有诊断计数/日志）。</summary>
        public static int StructuredAtomDestroyCarrierRowSynthForTest(BattleContext ctx, int owner, UnitState carrier, int trigger, bool carrierProvidedToContext, UnitState[] targets, out int fired, out int deathType, out bool decidable)
        {
            fired = 0; deathType = UnitDeathType.Unknown; decidable = false;
            if (ctx == null || carrier == null) return 0;
            var row = new AtomRowComposerRowPlan
            {
                AbilityIndex = 0, LogicIndex = 0, Ca = 110, Kind = LineAAtomDestroyKind, Handler = LineADestroyHandler.Instance, Payload = new LineADestroyPayload { Ca = 110 },
                Target = new AtomRowTargetSpec { Shape = AtomRowComposerShapeTa30, Ta = 30, Subject = AtomRowTargetSubject.Unit, Criteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 } },
                Modifiers = new AtomRowModifiers(), Logic = new CardAbilitiesTruth.LogicDto { chosenAbility = 110, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 } },
            };
            var binding = new AtomRowEntryBinding { Trigger = trigger, TriggerValue = 0, AbilityIndex = 0, Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.CarrierUnit, ActingCard = AtomRowActorSource.CarrierUnit };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = carrier.Card, Step = row, StepIndex = 0, Targets = new List<UnitState>(targets ?? new UnitState[0]),
                By = "B531合成·Destroy载体帧·trigger" + trigger, ByRoot = "B531合成·Destroy载体帧", SourceName = carrier.Name, CastToken = "b531:destroycarrier:" + trigger, Binding = binding,
            };
            var prev = ctx.ActingUnit;
            try
            {
                ctx.ActingUnit = carrierProvidedToContext ? carrier : null;
                fired = LineADestroyHandler.Instance.ExecuteRow(ec);
            }
            finally { ctx.ActingUnit = prev; }
            deathType = _atomDestroyLastDeathType; decidable = _atomDestroyLastDeathDecidable == 1;
            return fired;
        }
    }
}
