// RuleCore.Primitives_DamageTargets.cs — M1-06b 共享 helper 中性化（会话517 · 线E）· ta0/ta10/ta30/ta240 目标解算 + 波3 行伤害执行体
//
// 纯结构搬移：自 StructuredAbility_DamageHealWave3.cs（B02 波3 旧竖切宿主）原样整段迁出（同 partial 类 RuleCore），旧名/调用点零改动。
//   · StructuredDamageHealWave3Row ← 原 :67-81 · StructuredDamageHealWave3Plan ← 原 :83-93（入参值对象；AtomEngine 及各 ta10 复用方直接构造）整段 :67-93
//   · 目标解算段（:273-481 连续整段，含 :273-275 分节标题）：
//       DhW3HighestAttackKey :277-282（selectMethod=1 排序键 max(近战,远程)；RuleCore.TargetContracts.cs 也调）
//       DhW3Value202 :284-308（vo202 = Amount + Σ己方在场非残骸随从 markOfChaos × MaxAmount）
//       DhW3ResolveLowestHealth :310-354（ta240 GetLowestHealthUnit 等价）
//       ResolveStructuredDamageHealWave3Targets :356-481（唯一 ta10 解算器：AtomEngine×7、Control、Wave4、GatedTrait、StatCostBuff、TraitBuff×2 共用）
//   · RunStructuredDamageHealWave3Row ← 原 :525-560（doc + 方法体；AtomEngine ×3 调；逐目标走唯一 Hurt，vo0/vo90/vo202/vo204 原口径）
// 说明：告警 helper NoteStructuredDamageHealTargetGap 定义在 StructuredAbility_DamageHeal.cs:280（不在本线独占文件名单内，未动，仍是共享供血点，见报告未搬清单）。
// 旧宿主只留指针注释；其白名单表 10 行、形状闸、RunStructuredDamageHealWave3Plan、入口分发等旧 lane 逻辑原样不动。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>波 3 一行：truth 形状 + 入口通道的审计快照（字段含义同 `StructuredDamageHealRow`，另加 keyword/trait 筛选四格）。</summary>
        sealed class StructuredDamageHealWave3Row
        {
            public string CardId;
            public int TriggerNumber;
            /// <summary>关键词路的关键词；`null` = 战术/防御正文路。</summary>
            public string Keyword;
            public int Ca;
            public int Ta;
            public int Amount, MaxAmount;
            public int DamageType, ValueOptions;
            public int FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            public int ConditionsFilter, ExcludeCondition, MaxTargets, TargetSelectMethod;
            public int KeywordFilter, ExcludeRace, TraitsFilter, ExcludeTrait;
        }

        sealed class StructuredDamageHealWave3Plan
        {
            public StructuredDamageHealWave3Row Row;
            public string CardId;
            public int TriggerNumber;
            public int Ca;
            public int Ta;
            public string Keyword;
            public bool TacticLane;
            public CardAbilitiesTruth.LogicDto Logic;
        }

        // ==========================================================================================
        //  目标解算（只在形状闸通过后调用；与波1/2 的 ResolveStructuredDamageHealTargets 分开：波3 新增 ta0/ta240/selectMethod1/PlayOrder 池序）
        // ==========================================================================================

        static int DhW3HighestAttackKey(UnitState u)
        {
            if (u == null) return int.MinValue;
            int melee = u.CurrentMeleeAttack, ranged = u.CurrentRangeAttack;
            return melee >= ranged ? melee : ranged;            // CardScript.GetHighestAttackValue（out_il2csharp/CardScript.cs:13702-13709）
        }

        /// <summary>vo202 = AllFriendlyMarkOfChaos：min + Σ(己方在场、**非残骸随从**的当前 markOfChaos 值) × max。
        /// 判据 out_il2csharp/AbilityLogic.cs:5366-5391 + BattleManager.cs:19739（inclHero=false, inclMinions=true, inclRemnants=false, inclPlayer=thisCard.isPlayer, inclEnemy=!isPlayer, includeDying=false）。
        /// 我方等价：`ctx.Players[owner].Board` 是整张棋盘数组 —— **督军也在 `Board[WarlordSlot]` 上**（见本类旧波注释与 `BoardSpec.WarlordSlot`），
        /// 而原版这一支 `inclHero:false` 只收随从 ⇒ 必须显式跳过该侧督军（以及任何非 unit 卡）；否则督军身上的印记会被多算。
        /// 其余闸：存活∧!残骸∧!将死（IsInPlay）；`KwValue(markofchaos)` = GetCurrentTraitValueWithModifiers(0x14a) 夹 0 读口。</summary>
        static int DhW3Value202(BattleContext ctx, int owner, StructuredDamageHealWave3Plan plan)
        {
            int sum = 0;
            var ps = ctx.Players[owner];
            var board = ps != null ? ps.Board : null;
            if (board != null)
            {
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || !u.IsAlive) continue;       // IsInPlay
                    if (ReferenceEquals(u, ps.Warlord)) continue; // inclHero=false：督军在 Board[WarlordSlot] 上，不计
                    if (u.Card == null || !string.Equals(u.Card.Type, "unit", StringComparison.OrdinalIgnoreCase)) continue;   // inclMinions=true：只收随从（hero/tactic 等都不计）
                    if (u.IsRemnant) continue;                   // inclRemnants=false
                    if (ctx.IsPendingDeath(u)) continue;         // waitingToDie 不在 IsInPlay 四档内
                    sum += u.KwValue(KeywordTable.MarkOfChaos);
                }
            }
            return plan.Row.Amount + sum * plan.Row.MaxAmount;   // minValue + sum × maxValue（BL31: 0 + sum×1）
        }

        /// <summary>ta=240 lowestHealth：GetLowestHealthUnit(isPlayerSide) 的等价物（out_il2csharp/BattleManager.cs:20764-20836；decomp_full/BattleManager__GetLowestHealthUnit.c）。</summary>
        static List<UnitState> DhW3ResolveLowestHealth(BattleContext ctx, int owner, StructuredDamageHealWave3Plan plan)
        {
            var w = plan.Row;
            // GetTargets.c:204-212 / out_il2csharp:3229-3258：flag2 = thisCard.isPlayer ? friendlyUnits!=0 : enemyUnits!=0；flag2=true ⇒ this.playerManager（座位 0），否则 enemyManager（座位 1）。
            bool isPlayerCard = owner == 0;
            bool flag2 = isPlayerCard ? (w.FriendlyUnits != 0) : (w.EnemyUnits != 0);
            int sideIdx = flag2 ? 0 : 1;
            var ps = ctx.Players[sideIdx];
            if (ps == null) { NoteStructuredDamageHealTargetGap(plan.CardId, "ta240 目标侧 PlayerState 为空"); return null; }
            var hero = WarlordOfSide(ctx, sideIdx);
            if (hero == null) { NoteStructuredDamageHealTargetGap(plan.CardId, "ta240 初始 best = 该侧督军，但本刻取不到督军"); return null; }
            var cand = new List<UnitState>(8);
            var board = ps.Board;
            if (board != null)
            {
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null) continue;
                    if (u.Card != null)
                    {
                        // 原版收集闸：cardType ∉ {Tactic(20), Whispers(40)}（我们的 Board 只放 unit，此处照判据写明）
                        string ty = u.Card.Type ?? "";
                        if (string.Equals(ty, "tactic", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "whispers", StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    if (u.IsRemnant) continue;                       // !__field_isRemnant
                    if (!u.IsAlive || ctx.IsPendingDeath(u)) continue; // IsInPlay()
                    if (EnoughPendingDamageToDie(u)) continue;       // :127 第二道判死闸
                    cand.Add(u);
                }
            }
            // 原版遍历 this.unitsInPlay（进场追加序）；我方等价 = PlayOrder 升序（-1 排末尾）。
            StableSortByPlayOrder(cand, u => u.PlayOrder);
            UnitState best = hero;
            int bestHp = hero.Health;
            for (int i = 0; i < cand.Count; i++)
            {
                var u = cand[i];
                if (u.Health < bestHp) { best = u; bestHp = u.Health; }   // 严格小于：并列督军优先、随从间先进场者优先
            }
            var list = new List<UnitState>(1);
            if (best != null) list.Add(best);
            return list;
        }

        /// <summary>
        /// 波3 目标解算。返回 `null` = 判不了/本刻不结算（⛔ 不半打）。
        /// ta=0 any（全单位）· ta=10 逐候选 TargetCriteriaEval.Matches + PlayOrder 池序 + maxTargets 裁剪（random / highestAttack）·
        /// ta=30 调用方点定 · ta=240 GetLowestHealthUnit。
        /// </summary>
        static List<UnitState> ResolveStructuredDamageHealWave3Targets(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredDamageHealWave3Plan plan)
        {
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || plan == null || plan.Row == null || plan.Logic == null) return null;
            var w = plan.Row;
            int ta = w.Ta;
            if (ta == 30) return chosen != null ? new List<UnitState>(1) { chosen } : new List<UnitState>();   // GetTargets.c:192-207：只放 targetCard
            if (ta == 240) return DhW3ResolveLowestHealth(ctx, owner, plan);

            var kept = new List<UnitState>(8);
            if (ta == 0)
            {
                // GetTargets.c:884-892 / out_il2csharp:3824-3827：ta any ⇒ 双方 unitsInPlay 全部单位（含督军/残骸/将死）；CheckIfMeetsCriteria 对 any 恒 true。
                for (int si = 0; si < 2; si++)
                {
                    var ps = ctx.Players[si];
                    var b = ps != null ? ps.Board : null;
                    if (b != null)
                        for (int s = 0; s < b.Length; s++)
                        {
                            var u = b[s];
                            if (u != null && (u.IsAlive || ctx.IsPendingDeath(u))) kept.Add(u);
                        }
                }
                for (int si = 0; si < 2; si++)
                {
                    var hw = WarlordOfSide(ctx, si);
                    if (hw != null && !kept.Contains(hw) && (hw.IsAlive || ctx.IsPendingDeath(hw))) kept.Add(hw);
                }
                StableSortByPlayOrder(kept, u => u.PlayOrder);       // 原版池序 = unitsInPlay 追加序
                return kept;
            }
            if (ta != 10) { NoteStructuredDamageHealTargetGap(plan.CardId, "ta=" + ta + " 不在波3形状闸"); return null; }

            var tc = plan.Logic.targetCriteria;
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { NoteStructuredDamageHealTargetGap(plan.CardId, "criteria 映射为空"); return null; }
            CardDef.ConditionSpec cond = null;
            if (w.ConditionsFilter != 0 || w.ExcludeCondition != 0)
                cond = new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = w.ConditionsFilter, Exclude = w.ExcludeCondition != 0 };
            var seen = new List<UnitState>(12);
            bool unable = false; string gap = null;
            int[] seats = { owner, 1 - owner };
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
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, u, cond, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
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
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, hw, cond, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                if (ok == null) { unable = true; gap = g; break; }
                if (ok.Value) kept.Add(hw);
            }
            if (unable) { NoteStructuredDamageHealTargetGap(plan.CardId, gap ?? "TargetCriteriaEval.Matches 返回 null"); return null; }

            // 波3：池序 = 原版 unitsInPlay 追加序（PlayOrder 升序；-1 排末尾）。
            StableSortByPlayOrder(kept, u => u.PlayOrder);

            int maxT = w.MaxTargets;
            if (maxT > 0 && kept.Count > maxT)                   // GetTargets.c:1164-1170：仅超出才裁
            {
                if (w.TargetSelectMethod == 0)
                {
                    // default random（GetTargets.c:1252-1273）：循环 maxT 次 GetRandomInt(0,当前个数) 取一个并移除（与波2a同一算式）。
                    var copy = new List<UnitState>(kept);
                    kept.Clear();
                    for (int i = 0; i < maxT && copy.Count > 0; i++)
                    {
                        int idx = ctx.GetRandomInt(0, copy.Count);
                        kept.Add(copy[idx]);
                        copy.RemoveAt(idx);
                    }
                }
                else if (w.TargetSelectMethod == 1)
                {
                    // highestAttack（GetTargets.c:1171-1214）：OrderBy(isRemnant) 非残骸在前 → ThenByDescending(GetHighestAttackValue) → 稳定（并列保持池序）→ Take(maxT)。
                    var pool = new List<UnitState>(kept);
                    for (int i = 1; i < pool.Count; i++)        // 稳定插入排序：键 = (isRemnant asc, HighestAttackKey desc)；并列不动 ⇒ 保持池序（PlayOrder）
                    {
                        var x = pool[i];
                        int rx = (x != null && x.IsRemnant) ? 1 : 0;
                        int kx = DhW3HighestAttackKey(x);
                        int j = i - 1;
                        while (j >= 0)
                        {
                            var y = pool[j];
                            int ry = (y != null && y.IsRemnant) ? 1 : 0;
                            int ky = DhW3HighestAttackKey(y);
                            bool yAfterX = ry > rx || (ry == rx && ky < kx);   // y 应排在 x 之后？
                            if (!yAfterX) break;
                            pool[j + 1] = y;
                            j--;
                        }
                        pool[j + 1] = x;
                    }
                    kept.Clear();
                    for (int i = 0; i < maxT && i < pool.Count; i++) kept.Add(pool[i]);
                }
                else
                {
                    NoteStructuredDamageHealTargetGap(plan.CardId, "maxTargets=" + maxT + " 且 targetSelectMethod=" + w.TargetSelectMethod + " 不在波3形状闸");
                    return null;
                }
            }
            return kept;
        }

        /// <summary>波3 普通 ability 行执行体：值按 vo 取原版公式（一次）→ 逐目标走唯一 `Hurt`。</summary>
        static int RunStructuredDamageHealWave3Row(BattleContext ctx, int owner, UnitState carrier, StructuredDamageHealWave3Plan plan, UnitState chosen, UnitState actingCard, string by)
        {
            var w = plan.Row;
            var targets = ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, chosen, plan);
            if (targets == null || targets.Count == 0) return 0;
            bool rollPerTarget = w.DamageType == 5 && w.ValueOptions == 90;
            int lo = w.Amount, hi = w.MaxAmount; if (hi < lo) hi = lo;
            int amount = lo; string valueWhy;
            if (rollPerTarget) { valueWhy = "type5/vo90 随机区间 [" + lo + "," + hi + "] 每目标独立掷"; }
            else if (w.ValueOptions == 0) { amount = w.Amount; valueWhy = "固定值 " + amount; }
            else if (w.ValueOptions == 202)
            {
                amount = DhW3Value202(ctx, owner, plan);
                valueWhy = "vo202 AllFriendlyMarkOfChaos = " + w.Amount + " + Σ己方在场非残骸随从 markOfChaos × " + w.MaxAmount + " = " + amount;
            }
            else if (w.ValueOptions == 204)
            {
                amount = ctx.Players[owner].GetCurrentFaith();
                valueWhy = "vo204 FaithValue = 施放方当前 Faith = " + amount;
            }
            else { NoteStructuredDamageHealTargetGap(plan.CardId, "valueOptions=" + w.ValueOptions + " 不在波3形状闸"); return 0; }

            int hits = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t == null || !t.IsAlive) continue;
                int v = (rollPerTarget && hi > lo) ? ctx.GetRandomInt(lo, hi + 1) : amount;
                Hurt(ctx, t, v, by + "·伤害", actingCard: actingCard, deathType: DeathTypeOfSource(ctx, w.DamageType), kind: DamageKind.Spell);
                hits++;
            }
            ctx.Log(by + "：`chosenAbility 10`（doDamage，truth 结构化波3·" + valueWhy + "）⇒ 对 " + hits + "/" + targets.Count + " 张结算"
                  + "（原版 `AbilityLogic__PlayAbility.c:1461-1508` + `AbilityLogic__GetValueFromCriteria.c`；伤害口 = `RuleCore.Hurt`）");
            return hits;
        }

    }
}
