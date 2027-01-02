// RuleCore.Primitives_AddStats.cs — M1-06 原语中性化（会话517 · 线E）· addStats 唯一原语（永久 Scb / 限时 Tsb）
//
// 纯结构搬移：从 StructuredAbility_StatCostBuff.cs（B03 波1）与 StructuredAbility_TimedStatBuff.cs（B03 波2）原样整段迁出。
// 同一 partial 类 RuleCore：旧名 ScbApplyAddStats / TsbApplyAddStats 与全部调用点零改动，行为零变化。
//   · StructuredStatCostBuffRow  ← StatCostBuff.cs  :82-92   （ScbApplyAddStats 入参值对象；新内核也直接构造）
//   · ScbApplyAddStats           ← StatCostBuff.cs  :365-407 （段标题 + doc + 方法体，永久 addStats）
//   · TtbUntil* / TtbSrcPrefix   ← TimedStatBuff.cs :90-95   （限时档位常量）
//   · StructuredTimedStatBuffRow ← TimedStatBuff.cs :97-110  （TsbApplyAddStats 入参值对象）
//   · TsbSrcTag / TsbRegisterTemp / TsbApplyAddStats ← TimedStatBuff.cs :348-427（段标题起至方法体止）
//     Src 令牌语义原样保留：TsbSrcTag = "B03W2|" + CardId + "|" + 档位(E/P/O) + "|" + sourceToken。
// 旧宿主只留指针注释；其白名单表/形状闸/RunStructured*Row/入口分发等旧 lane 逻辑原样不动。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>B03 波 1 一行：truth 形状审计快照 + 所属通道（Keyword=null ⇒ 战术正文路）。</summary>
        sealed class StructuredStatCostBuffRow
        {
            public string CardId;
            public int TriggerNumber;
            public string Keyword;
            public int Ca;
            public int Pa;
            public int Melee, Ranged, Armour, Health;
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSelf, KeywordFilter, TraitsFilter;
        }

        // ==========================================================================================
        //  落状态：原版 CardScript.AddEffect 的 buffType 1 数值臂（永久 / 固定值 / 无 extrinsic）
        // ==========================================================================================
        /// <summary>
        /// 把一个 addStats 生效到目标（原型：PlayAbility ca30/ca40 → AdjustCardEffect → BattleManager.AddEffect → CardScript.AddEffect case 1）。
        /// 数值已按 NewBuffStat(vo=0) 折好 = truth *Change × fold（本波 fold=1）。
        /// </summary>
        static bool ScbApplyAddStats(BattleContext ctx, UnitState target, StructuredStatCostBuffRow w, int fold, string by)
        {
            if (target == null || target.Card == null || !target.IsAlive) return false;
            int m = w.Melee * fold, r = w.Ranged * fold, a = w.Armour * fold, h = w.Health * fold;
            if (m == 0 && r == 0 && a == 0 && h == 0) return false;
            // AddEffect.c:159-170：残骸只能收「带 healthChange 的 addStats」；只有攻/远/甲的整条拒绝。
            if (target.IsRemnant && h == 0)
            {
                ctx.Log(by + "：'" + target.Name + "' 是残骸 —— 原版 CardScript__AddEffect.c:159-170 只收带 healthChange 的 addStats，本行整条不生效");
                return false;
            }
            bool any = false, atkChanged = false;
            // ① 攻击/远程/生命上限：AddStatMod（同既有 ApplyOneGain 的永久 addStats 落点）。属性名同 UnitState 投影："attack"/"ranged"/"health"。
            if (m != 0) { target.AddStatMod("attack", m, null, extrinsic: false, buffType: 1); any = true; atkChanged = true; }
            if (r != 0) { target.AddStatMod("ranged", r, null, extrinsic: false, buffType: 1); any = true; atkChanged = true; }
            // ② 当前生命：原版 case1 `healthChange != 0`：正数 currentHealth += Δ（不向上夹）；非正夹到 processed 上限（新修饰入账后）。
            if (h != 0)
            {
                if (h >= 1) target.Health += h;
                target.AddStatMod("health", h, null, extrinsic: false, buffType: 1);
                any = true;
            }
            if (h < 0) target.ClampHealthToMax();
            // ③ 护甲：原版 AddArmour（+n，结果 <0 夹 0）。走既有 AddKeyword/RemoveKeyword(armour)，UnitState 内同步 Armor 字段。
            if (a != 0)
            {
                int before = target.Armor;
                int after = Math.Max(0, before + a);
                int delta = after - before;
                if (delta > 0) { target.AddKeyword(KeywordTable.Armour, delta); any = true; }
                else if (delta < 0) { target.RemoveKeyword(KeywordTable.Armour, -delta); any = true; }
            }
            // ④ UpdateFigures → UpdateAttackText：攻/远变化后按当前数值重挑攻击型（既有 ApplyOneGain 同一跳）。
            if (atkChanged) RecomputeCurrentAttackTypeOf(ctx, target);
            return any;
        }

        // ── M1-06 原语中性化 · 限时 addStats（Tsb）——原样迁自 StructuredAbility_TimedStatBuff.cs ─────────────────────
        const int TtbUntilEndOfTurn = 0;
        const int TtbUntilPlayerTurnStart = 1;
        // 会话516 buffothers3b：第三档 untilEnemyTurnStart（truth buff.untilEnemyTurnStart）。落既有 UnitState.TempBuff 的 UntilOpponentNextTurn 位（+0x34）：
        // 回合末 EnqueueEndOfTurnEffectRemovals 跳过（!UntilMyNextTurn && !UntilOpponentNextTurn 才撤）；敌方回合开始 RevertBuffs/IsDueAtTurnStart(Owner != turnPlayer) 撤。⛔ 不新建到期器/记录。
        const int TtbUntilEnemyTurnStart = 2;
        const string TtbSrcPrefix = "B03W2|";

        /// <summary>B03 波 2 一行：truth 形状审计快照 + 所属通道（Tactic=true 战术正文路；Keyword=null 且 Tactic=false ⇒ 仅数值触发路，如 BL20）。</summary>
        sealed class StructuredTimedStatBuffRow
        {
            public string CardId;
            public string Name;
            public bool Tactic;
            public string Keyword;
            public int TriggerNumber;
            public int Ca;
            public int Pa;
            public int Melee, Ranged, Armour, Health;
            public int Expiry;              // TtbUntilEndOfTurn / TtbUntilPlayerTurnStart
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSelf, KeywordFilter, TraitsFilter;
        }

        // ==========================================================================================
        //  落状态：原版 CardScript.AddEffect 的 buffType 1 数值臂 + 时长旗标 → 既有 UnitState.TempBuff 机器
        // ==========================================================================================
        static string TsbSrcTag(StructuredTimedStatBuffRow w, int expiry, string sourceToken)
        {
            // E=untilEndOfTurn(+0x32) · P=untilPlayerTurnStart(+0x33) · O=untilEnemyTurnStart(+0x34，会话516 新增；三档各守一后缀，护甲同源同刻合并标签不串档)
            string d = expiry == TtbUntilPlayerTurnStart ? "P" : (expiry == TtbUntilEnemyTurnStart ? "O" : "E");
            return TtbSrcPrefix + (w != null ? w.CardId : "?") + "|" + d + "|" + (sourceToken ?? "");
        }

        static void TsbRegisterTemp(UnitState target, string attr, int value, int owner, bool untilStart, string srcTag, string cardName, bool untilOpponent = false)
        {
            target.AddTempBuff(new UnitState.TempBuff
            {
                IsKeyword = false,
                Name = attr,
                Value = value,
                Owner = owner,               // 施放者座位（原版 originalIsPlayer 的等价物）
                TargetOwner = owner,         // 到期方=施放者（原版 originalIsPlayer；既有 IsDueAtTurnStart 对 +0x33 取此格）。⛔ 不是持效果方（敌方目标主人）
                UntilMyNextTurn = untilStart, // +0x33 untilPlayerTurnStart；false+UntilOpponentNextTurn=false ⇒ +0x32 untilEndOfTurn
                UntilOpponentNextTurn = untilOpponent, // 会话516：+0x34 untilEnemyTurnStart（既有 IsDueAtTurnStart：Owner != turnPlayer 的回合开始撤）
                Src = srcTag,
                SourceCard = cardName,
                Extrinsic = false,
                Permanent = false,
            });
        }

        /// <summary>
        /// 把一条限时 addStats 施加到目标（PlayAbility ca30/ca40 → AdjustCardEffect → AddEffect case1）。
        /// owner = 施放者座位；sourceToken = 实体来源身份（兵种载体 UnitState.InstanceId / 战术牌 CardInstance.Id），用于复现原版「同一 enchantingCard 指针同刻合并、护甲增量不并入」。
        /// </summary>
        static bool TsbApplyAddStats(BattleContext ctx, UnitState target, StructuredTimedStatBuffRow w, int owner, string sourceToken, string by)
        {
            if (target == null || target.Card == null || !target.IsAlive || w == null) return false;
            int m = w.Melee, r = w.Ranged, a = w.Armour, h = w.Health;
            if (m == 0 && r == 0 && a == 0 && h == 0) return false;
            // G AddEffect.c:159-170：残骸只收带 healthChange 的 addStats；本波 16 行 h=0 ⇒ 整条拒绝。
            if (target.IsRemnant && h == 0)
            {
                ctx.Log(by + "：'" + target.Name + "' 是残骸 —— 原版 CardScript__AddEffect.c:159-170 只收带 healthChange 的 addStats，本行整条不生效");
                return false;
            }
            if (a < 0) { ctx.Log(by + "：负 armourChange=" + a + " 不在 B03 波 2 白名单口径 ⇒ 本行不结算（不半执行）"); return false; }
            bool untilStart = w.Expiry == TtbUntilPlayerTurnStart;
            bool untilOpponent = w.Expiry == TtbUntilEnemyTurnStart;
            string tag = TsbSrcTag(w, w.Expiry, sourceToken);
            bool any = false, atkChanged = false;
            // ① 近战/远程：每条 = 一条既有限时修饰（AddTempBuff 建 StatMod，投影现算、负值 clamp0）。
            if (m != 0) { TsbRegisterTemp(target, "attack", m, owner, untilStart, tag, w.Name, untilOpponent); any = true; atkChanged = true; }
            if (r != 0) { TsbRegisterTemp(target, "ranged", r, owner, untilStart, tag, w.Name, untilOpponent); any = true; atkChanged = true; }
            // ② 当前/最大生命（本波行 h=0，口径照 AddEffect case1 写全以备 helper 探针）：正 Δ ⇒ 上限 +Δ、currentHealth += Δ（不向上夹）；负 Δ ⇒ 上限 +Δ 后 currentHealth=min(current,max)。
            if (h != 0)
            {
                TsbRegisterTemp(target, "health", h, owner, untilStart, tag, w.Name, untilOpponent);
                if (h > 0) target.Health += h; else target.ClampHealthToMax();
                any = true;
            }
            // ③ 护甲：原版每次施加都 AddArmour(Δ)（当前护甲 += Δ，<0 夹0）。
            //    🔴 同源同刻重复：原版 AddEffect 的合并清单只累加 melee/range/health/cost，**不累加 armourChange** ⇒
            //       已存在同一 enchantingCard + 同计时的记录时，新 Δ 只加当前护甲、不登记进任何会到期的记录 ⇒ 到期只撤第一次。
            //       这里用 Src 标签（row + 计时 + 实体来源）识别该既有记录：已在表里就不再 AddTempBuff（AddKeyword 照加），复现该原版 bug。
            //       不同实体卡/不同计时的 armour 条目标签不同 ⇒ 各自登记、各自到期。
            if (a != 0)
            {
                bool mergedIntoExistingRecord = false;
                var buffs = target.TempBuffs;
                for (int i = 0; i < buffs.Count; i++)
                {
                    var eb = buffs[i];
                    if (eb != null && !eb.IsKeyword && string.Equals(eb.Name, "armour", StringComparison.Ordinal) && string.Equals(eb.Src, tag, StringComparison.Ordinal)) { mergedIntoExistingRecord = true; break; }
                }
                if (!mergedIntoExistingRecord) TsbRegisterTemp(target, "armour", a, owner, untilStart, tag, w.Name, untilOpponent);
                target.AddKeyword(KeywordTable.Armour, a);
                any = true;
            }
            // ④ UpdateFigures → UpdateAttackText：攻/远变化后按当前数值重挑攻击型（既有 ApplyOneGain / 波1 同一跳）。
            if (atkChanged) RecomputeCurrentAttackTypeOf(ctx, target);
            return any;
        }
    }
}
