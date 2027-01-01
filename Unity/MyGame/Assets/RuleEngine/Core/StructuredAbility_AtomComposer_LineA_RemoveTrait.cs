// StructuredAbility_AtomComposer_LineA_RemoveTrait.cs — 会话506 · 原子引擎 v24 线 A 第二阶段（A3）：RemoveTrait（ca30 buffOthers · buffType 4 removeTrait）
//
// ── 范围（只注册进 LineA 槽；⛔ 不改内核 / Builtin* / V23 / AtomEngine / LineA_RowAtoms / truth / 旧 lane）──────────────────
//   普通打出的单 ability trigger0 战术（≥2 行）里，ca30 buffOthers 的 buffType=4「移除特性」正文原子；不认卡号、不读 row.Dormant 施加。
//
// ── 原版权威（会话506 现读；G=d:/2/tools/decomp_full/ · I=d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/）────────────────────
//   ① ca30/ca31 buffOthers：G `AbilityLogic__PlayAbility.c:1176-1251`（`if (1 < iVar8 - 0x1eU) return;` 即 ca∈{30,31}）：
//        遍历 possibleTargets（= GetTargets(targetCriteria)）：`CardEffect.GetNewInstanceOfThisEffect(abilityLogic.buffEffect)` 克隆 buff →
//        `AdjustCardEffect(...)` → 设 extrinsic/isPlayer/enchantingCard → `BattleManager.AddEffect(bm, target, effect, priority, checkIfCasterInPlay, thisCard, blockPlayerActions)`。
//        `AdjustCardEffect` 的 8 个 buffType 不含 removeTrait(4)（既有登记 Core/RuleCorePartial_B120W7.cs 头注亦同）⇒ bt4 的 trait 不乘不改；
//        本 handler 只收修饰/倍率/概率/宫主在场全中性、且 buff 其余字段全中性的固定形（与内置 AddStats/AddTrait 同一道 preamble 口径）。
//   ② G `CardScript__AddEffect.c:680-698` `case 4`（buffType removeTrait）语义（按顺序）：
//        · 若 `trait == 0x46(70 stealth)` 且当前带该 trait ⇒ `BattleManager.BroadcastUnitLoseStealth(this)`；
//        · `RemoveActiveEffects(this, 4, trait)`（摘掉同 trait 旧 removeTrait 记录）+ `activeEffects.Add(newEffect)`（留下 removeTrait 记录）；
//        · `RemoveBuffedTrait(this, trait)`（G `CardScript__RemoveBuffedTrait.c`：倒序扫 activeEffects，buffType∈{3 addTrait, 90 addTraitRemnant}
//          且非 extrinsic 且 trait 相同者逐条 `RemoveEffect`；G `CardScript__RemoveEffect.c:38-41,56-82,188`：permanentBuff 记录不可撤，否则从表摘掉，
//          且「卡面无此默认 trait 且再没有别的效果记录在给」时 `RemoveTraitSilently`）；
//        · `RemoveTrait(this, trait)`（G `CardScript__RemoveTrait.c`：从当前 trait 表整条摘掉，不管叠了几层；找不到/层数为 0 只告警返回）；
//        · `if (trait == 0x3cf(975 blind)) blindedAtStartOfTurn = false`（bt4 摘 blind 时清「回合开始时失明」位；见 UnitState.RemoveAll 内同口径）。
//        ⇒ 净效果 = 该 trait **整条**从目标身上消失（不是减一层），与层数/来源/时限无关；不造成伤害/治疗/抽牌/资源变化。
//   ③ 引擎既有等价实现（唯一参考，不另造状态/不另造到期器）：Core/EffectResolver.cs `ApplyOneGain` 的 `lose <trait>` 支（:12382-12430，注释自证
//        = 原版 AddEffect case4）。本文件的 `LineARemoveTraitOne` 是它在**结构化 ca30 buffType4 路径**上的可调用原语（此前只有文本 op 路内联，没有结构化口）：
//        逐行同口径调用 UnitState/Kernel 既有成员：
//          `u.Has(keyword)` / `u.KwValue(keyword)` 取前值 → stealth 且原来有 ⇒ `BroadcastKeywordEvent(ctx, WhenEventKind.LosesStealth, u)`
//          → `u.RemoveAll(keyword)`（非 silent：整条摘关键词 + 撤该词带出的授予 + 置 TraitRev + `PurgeStructuredTraitBuffRecords(keyword)` 收结构化记录；
//             fast/flank 重算、blind 清 `BlindedAtStartOfTurn`、armour 同步清零等全在 UnitState 既有唯一口内）
//          → 原来有则 `u.MarkTraitRemoved(keyword)`（写「已移除」簿记，HasRemovedTrait 读它；同时按原版「先删旧记录再 Add」把有序簿记换到队尾）
//          → 原层数 > 0 则 `EmitTraitRemoved(ctx, u, keyword, kwBefore)`（EvtKind.TraitRemoved 结构化信号，Amount=摘前层数；既有文本路同参）。
//        ⛔ 不直接写 `_keywords` / `_removedTraits` / `TraitEffects` / `TempBuff`；不另发伪造事件；不改旧文本路。
//        ⚠️ 新增唯一原语评审点（报告单列）：既有 `RemoveTraitEffect(rec)` 只按记录摘（有 HasDefaultTrait / 永久 / 其它记录仍给 等闸，且不写已移除簿记），
//           `RemoveTraitImpl` 不存在；文本路内联未抽函数。故本文件新增 `LineARemoveTraitOne` 作为结构化 bt4 的唯一落点，内部只调既有 UnitState/Kernel 口。
//           后续若要统一，可把 `ApplyOneGain` 的 lose 支与本法合并成一个 RuleCore 原语（本批白名单禁改 EffectResolver.cs，未动）。
//
// ── 本原子封闭形状（只认实读并实测过的值域；其余 Rejected / NotMine 留旧路）────────────────────────────────────────────
//   · `chosenAbility == 30`；`buff != null && !PilotTruthBuffNeutral(buff) && buff.buffType == 4`（ca≠30 或 buff 中性/其它 buffType → NotMine：
//     bt1/bt3 由内置 AddStats/AddTrait 先认领；bt2/bt5… 不归本原子）。
//   · `buff.trait ∈ {70 stealth, 985 camouflage}`（本批实读+实测的纯存在词；其它 trait 号码——包括其它已映射 trait——一律 Rejected，留旧路）。
//   · `buff.traitValue == 0`（纯存在词；非零不猜）；`AtomCodex145BuffOtherFieldsZero(b)`：extrinsic/extrinsicVariable/newRace/permanentBuff/doNotStack/
//     markOfChaosType/daemonHostType/mutationType/triggerEnchantAnim 全 0、effectName/effectText 空、enchantment 缺席/零引用；
//     四属性增量与四个 *ValueOptions 全 0、costChange/costValueOptions/randomValueChange 全 0；五个 until* 旗标全 0（removeTrait 立即生效，无时限模型）。
//   · 行修饰全中性：playersAffected=0、furtherMultiplier=0、chanceOfHappening=0、checkIfCasterInPlay=0、multiplier 严格缺席/any；
//     兄弟载荷 damage/heal/buff 以外的 handBuff/manaBuff/summon 全中性（damage/heal 非中性一律拒——即使内置 preamble 放行的固定休眠 heal 也不收）。
//   · 目标：`dc.Target.Subject == Unit`（由已注册单位适配器给出；本批实际命中 LineB `ta10_allfiltered_clean` 的敌方英雄+部队池）。
//     ⛔ 本文件不注册新目标适配器（复用内置 ta30_chosen / LineB ta10_allfiltered_clean 等既有形状），不抢任何适配器/帧/键。
//   · 执行：逐目标 `LineARemoveTraitOne`。**hits = 真正失去该 trait 的目标数**（`u.Has(keyword)` 为真的目标；本来没有 ⇒ 原版 RemoveTrait 告警空转，
//     不计命中，状态不变、不写已移除簿记——与既有文本路 `hadKw` 口径一致）；已死/非在场/残骸跳过不计。0 RNG、0 新存储、0 新到期器。
//   · 快照：数值列仍只映射内置三原子（本原子只体现在 StepKinds/StepCa/StepLogicCanons）；计数只累加内核既有 hits，不另建/不改旧 9 计数。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>线 A · RemoveTrait 载荷（只读诊断）。</summary>
        sealed class LineARemoveTraitPayload : AtomRowPayload
        {
            internal int TraitNumber;   // 70 / 985
            internal string TraitKey;   // "stealth" / "camouflage"
        }

        /// <summary>
        /// 新增结构化原语（会话506 · 线 A）：把一条 buffType=4 removeTrait 落到一个单位上。
        /// 语义 = 原版 `CardScript__AddEffect.c:680-698` case 4（详见文件头）；实现 = 既有文本路 `EffectResolver.ApplyOneGain` lose 支同口径，
        /// 只调用 UnitState / Kernel 既有口。返回 true ⇔ 目标原本带有该 trait 且本次被整条摘掉（hits 口径）。
        /// </summary>
        internal static bool LineARemoveTraitOne(BattleContext ctx, UnitState u, int traitNumber, string keyword, string sourceName, string by)
        {
            if (ctx == null || u == null || u.Card == null || string.IsNullOrEmpty(keyword)) return false;
            if (!u.IsAlive)
            {
                if (ctx != null) ctx.Log(by + "：「" + (u.Name ?? "?") + "」 removeTrait(" + traitNumber + " " + keyword + ") ⇒ 目标已死/已离场，跳过（不计命中）");
                return false;
            }
            // 原版 CardScript__AddEffect.c:159-170（Ghidra 行；既有 TbApplyTrait 同口径）：残骸只放行 buffType1 带生命增减 / buffType90；
            // removeTrait(4) 对残骸整条不生效（非 leaving 残骸）。
            if (u.IsRemnant && !u.IsLeavingRemnant)
            {
                ctx.Log(by + "：「" + (u.Name ?? "?") + "」 是残骸 —— 原版 CardScript__AddEffect.c:159-170 只放行 buffType90 addTraitRemnant / 带生命增减的 addStats；removeTrait(4) 整条不生效（不计命中）");
                return false;
            }
            // 封闭值域：只做本批实读并实测的纯存在词（Handler 已先验；原语自身再守一道）。
            if (traitNumber == 70) keyword = KeywordTable.Stealth;
            else if (traitNumber == 985) keyword = "camouflage";
            else return false;

            int kwBefore = u.KwValue(keyword);
            bool hadKw = u.Has(keyword);
            int tbBefore = u.TempBuffs != null ? u.TempBuffs.Count : -1;
            int recBefore = u.TraitEffects != null ? u.TraitEffects.Count : -1;
            // ① 原版 case4 首句：stealth 被摘且原本带 → BroadcastUnitLoseStealth（在摘之前；既有文本路同句）。
            if (keyword == KeywordTable.Stealth && hadKw)
                BroadcastKeywordEvent(ctx, WhenEventKind.LosesStealth, u);
            // ② RemoveBuffedTrait + RemoveTrait 的净等价（既有 UnitState.RemoveAll 非 silent 口：整条摘，不管层数；含 blind 清位 / fast-flank 重算 /
            //    撤销该词授予 / PurgeStructuredTraitBuffRecords 收 StructuredW2 记录与引用它的 TempBuff；blind 的 BlindedAtStartOfTurn 清零已在其中，正好覆盖 case4 末尾 0x3cf 特例）。
            u.RemoveAll(keyword);
            // ③ 原版 List.Add(removeTrait record) 的簿记等价：只在原本确实带有该 trait 时写（既有文本路同口径）。
            if (hadKw) u.MarkTraitRemoved(keyword);
            // ④ 结构化信号：摘前层数 > 0 才发（既有文本路同口径）。
            if (kwBefore > 0) EmitTraitRemoved(ctx, u, keyword, kwBefore);
            int tbAfter = u.TempBuffs != null ? u.TempBuffs.Count : -1;
            int recAfter = u.TraitEffects != null ? u.TraitEffects.Count : -1;
            ctx.Log(by + "：「" + (u.Name ?? "?") + "」 ca30 buffOthers removeTrait(4) " + keyword + "(" + traitNumber + ")（ta 形状由适配器解算 · 固定永久纯存在词 · 来源=\"" + (sourceName ?? "?") + "\"）⇒ "
                  + (hadKw ? "整条移除（不论层数）" : "原本不带该 trait：空转（原版 RemoveTrait 告警直接返回；不写已移除簿记、不计命中）")
                  + " KwValue " + kwBefore + "→" + u.KwValue(keyword) + " Has " + (hadKw ? "真→" : "假→") + (u.Has(keyword) ? "真" : "假") + " HasRemovedTrait=" + (u.HasRemovedTrait(keyword) ? "真" : "假")
                  + " TraitEffects " + recBefore + "→" + recAfter + (tbBefore >= 0 ? " TempBuffs " + tbBefore + "→" + tbAfter : "") + "（唯一原语 LineARemoveTraitOne → UnitState.RemoveAll 非 silent；原版 CardScript__AddEffect.c:680-698 case4）");
            return hadKw;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 4 · RemoveTrait（ca30 buffOthers · buffType 4 removeTrait · stealth(70)/camouflage(985) 纯存在词 → LineARemoveTraitOne）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineARemoveTraitHandler : AtomRowHandler
        {
            internal static readonly LineARemoveTraitHandler Instance = new LineARemoveTraitHandler();
            LineARemoveTraitHandler() { }

            internal override string Kind { get { return "LineA.RemoveTrait"; } }
            // TargetRole 用默认 Buff（同内置 AddStats/AddTrait；不影响单位适配器解算）。

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg.chosenAbility != 30) return AtomRowDecodeOutcome.NotMine;
                // 内置 AddStats/AddTrait 先被询问：bt1/bt3 在那里已 Accepted；本 handler 只对 ca30 的 buffType4 非中性 buff 认领。
                var b = lg.buff;
                if (b == null || PilotTruthBuffNeutral(b)) return AtomRowDecodeOutcome.NotMine;
                if (b.buffType != 4) return AtomRowDecodeOutcome.NotMine;
                // 以下 = 形状归我（ca30 + 非中性 bt4）但不合封闭形 ⇒ Rejected（整卡不认领、零计数零状态、不记 Drift）。
                if (lg.playersAffected != 0) { why = "LineA.RemoveTrait playersAffected=" + lg.playersAffected + "≠0（只收无修饰固定形）"; return AtomRowDecodeOutcome.Rejected; }
                if (row.Modifiers.FurtherMultiplier != 0) { why = "LineA.RemoveTrait furtherMultiplier=" + row.Modifiers.FurtherMultiplier + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "LineA.RemoveTrait chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "LineA.RemoveTrait checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "LineA.RemoveTrait multiplier 非缺席（动态倍率/重复不归本批）"; return AtomRowDecodeOutcome.Rejected; }
                // buff 活动字段：只读 buffType / trait（tv 只作纯存在词校验）；其余一律须中性。
                if (!AtomCodex145BuffOtherFieldsZero(b)) { why = "LineA.RemoveTrait bt4 夹带旗标/文本/附魔（extrinsic/permanentBuff/doNotStack/markOfChaos/daemonHost/mutation/newRace/effectText/enchantment 须全中性）"; return AtomRowDecodeOutcome.Rejected; }
                if (b.traitValue != 0) { why = "LineA.RemoveTrait bt4 traitValue=" + b.traitValue + "≠0（只收纯存在词实读形 stealth70 / camouflage985，tv=0）"; return AtomRowDecodeOutcome.Rejected; }
                if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0) { why = "LineA.RemoveTrait bt4 夹带属性增量（melee/range/armour/health 须全 0）"; return AtomRowDecodeOutcome.Rejected; }
                if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) { why = "LineA.RemoveTrait bt4 夹带属性动态取值选项≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) { why = "LineA.RemoveTrait bt4 夹带 cost/random 字段"; return AtomRowDecodeOutcome.Rejected; }
                if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) { why = "LineA.RemoveTrait bt4 带时限旗标（removeTrait 立即整条摘、无时限模型；只收五旗全 0）"; return AtomRowDecodeOutcome.Rejected; }
                int tn = b.trait;
                if (tn != 70 && tn != 985) { why = "LineA.RemoveTrait bt4 trait=" + tn + " 不在本批实读实测值域 {70 stealth, 985 camouflage}（其它 trait 留旧路）"; return AtomRowDecodeOutcome.Rejected; }
                string key = TbTraitKeyOfNumber(tn);
                if (string.IsNullOrEmpty(key)) { why = "LineA.RemoveTrait bt4 trait=" + tn + " TbTraitKeyOfNumber=null"; return AtomRowDecodeOutcome.Rejected; }
                // 兄弟载荷：原版 ca30 bt4 只走 AddEffect case4，不读 damage/heal/handBuff/manaBuff/summon；本批只收全中性（休眠残形留旧路）。
                if (!PilotTruthDamageNeutral(lg.damage)) { why = "LineA.RemoveTrait 同行 damage 非中性（休眠/复合残形不归本批干净形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthHealNeutral(lg.heal)) { why = "LineA.RemoveTrait 同行 heal 非中性（休眠/复合残形不归本批干净形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "LineA.RemoveTrait 同行 handBuff 非中性"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "LineA.RemoveTrait 同行 manaBuff 非中性"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "LineA.RemoveTrait 同行 summon 非中性"; return AtomRowDecodeOutcome.Rejected; }
                var t = dc.Target;
                if (t == null || t.Subject != AtomRowTargetSubject.Unit) { why = "LineA.RemoveTrait 只收单位目标行（当前 " + (t != null ? t.Subject + "/" + t.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new LineARemoveTraitPayload { TraitNumber = tn, TraitKey = key };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                // 本批 ca30 bt4 行运行期不得有 abilityHeal 投影行（同内置三原子/线 A 首波口径）；整卡 abilityBuffs 旁表审计仍由内置 AddStats 整卡钩负责。
                return LineARuntimeRowHealColumnWhy(pc);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = (LineARemoveTraitPayload)ec.Step.Payload;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By;
                int stepHits = 0, absent = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    // 唯一原语：整条摘 trait（不论层数）+ LosesStealth 广播（原本带 stealth 时）+ 已移除簿记 + TraitRemoved 信号；0 RNG。
                    bool ok = LineARemoveTraitOne(ctx, t, p.TraitNumber, p.TraitKey, ec.SourceName, by);
                    if (ok) stepHits++; else absent++;
                }
                ctx.Log(by + "：ca30 buffOthers removeTrait(4) " + p.TraitKey + "(" + p.TraitNumber + ")（LineA.RemoveTrait · 固定永久纯存在词 · 不读 damage/heal/handBuff/manaBuff/summon · 整条摘不论层数 · 跟随适配器目标表）⇒ 目标 " + targets.Count + " 个 · 真正移除 " + stepHits + " · 未带/跳过 " + absent + "；计数[" + AtomRowComposerCountersText() + "]");
                return stepHits;
            }
        }
    }
}
