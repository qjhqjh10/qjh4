// RuleCore.Primitives_HandBuff.cs — M1-06b 共享 helper 中性化（会话517 · 线E）· 手牌费用增益（ca50 buffHand）共享 helper
//
// 纯结构搬移：自 StructuredAbility_ManaHandBuff.cs（B07 旧竖切宿主）原样整段迁出（同 partial 类 RuleCore），旧名/调用点零改动。
//   · StructuredManaHandBuffTagPrefix / StructuredManaHandBuffSourcePrefix ← 原 :111-114（含 doc 注释；Tag="B07手牌增益#", Source="B07MH|"）
//   · StructuredManaHandBuffRow ← 原 :116-130 · StructuredManaHandBuffPlan ← 原 :132-139（helper 入参值对象；V18 新内核也直接构造）整段 :111-139
//   · MhbEngineHandSpecMatches ← 原 :275-295（doc + 方法体；cards_engine AbilityBuffSpec vs 行快照；旧形状闸 :342 与 V18 :369 共用）
//   · MhbIsOurs ← 原 :567-570（Source 前缀判族；RunReconcile/旧 lane :621… 与引擎钩子 RuleCorePartial_B115W20.cs:403 共用）
//   · MhbTagOf ← 原 :572（Tag 拼装；MhbPinAndAttach 及旧 lane Attach 副本 :640 共用）
//   · MhbHandCardEligible :581-597 + MhbPinAndAttach :599-613（整段 :581-613；旧 lane :547/:552 与 V18 :570/:575 共用）
// 说明：MhbRecordIdOfTag(:574，仅旧 lane Expire/Reconcile 反解) 与 MhbMakeUses(:560，仅旧 lane 执行体建 Uses 盒) 留在旧宿主，未搬。
// 旧宿主只留指针注释；其白名单表/形状闸/RunStructured*/Attach/Reconcile/Forget 等旧 lane 逻辑原样不动。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>本族 CostMod.Tag 前缀；完整 Tag = 前缀 + HandEffect.RecordId（十进制）。</summary>
        public const string StructuredManaHandBuffTagPrefix = "B07手牌增益#";
        /// <summary>本族 HandEffect.Source 前缀；= 前缀 + truth 卡 id。用来把本族的记录/效果与旧文本、附魔模板 Spec 记录分开。</summary>
        public const string StructuredManaHandBuffSourcePrefix = "B07MH|";

        sealed class StructuredManaHandBuffRow
        {
            public string CardId, Name, Lane, Keyword;
            public bool IsHand;
            public int TriggerNumber, Ca, Pa;
            // 逻辑级 targetCriteria 期望（未列的格一律 0；HasTc=false 时要求整格 absent）
            public bool HasTc;
            public int TcTa, TcFriendly, TcEnemy, TcHero, TcMinions, TcSpells, TcWhispers, TcSelf, TcKeyword, TcMaxTargets, TcSelect;
            // manaBuff 快照（11 格；HasMana=true 时逐格相等）
            public bool HasMana;
            public int ManaAmount, MFriendly, MEnemy, MCreate, MRefill, MUntilEot, MPsychic, MPlasma, MSpirit, MFaith, MQuest;
            // handBuff 快照（HasHand=true 时）
            public bool HasHand;
            public int HbPa, HbLimited, HbNumUses, HbCostChange, HbUntilEot;
        }

        sealed class StructuredManaHandBuffPlan
        {
            public StructuredManaHandBuffRow Row;
            public CardDef Card;
            public string CardId;
            public bool IsHand;
            public CardDatabase.AbilityBuffSpec HandSpec;
        }

        /// <summary>cards_engine 归一化 AbilityBuffSpec 是否与本族快照一致（防 truth/engine 两列打架；只用于贴牌/到期/次数读取）。</summary>
        static bool MhbEngineHandSpecMatches(CardDatabase.AbilityBuffSpec s, StructuredManaHandBuffRow w)
        {
            if (s == null || !s.IsHandBuff || !w.HasHand) return false;
            if (s.Ab != 0 || s.Lg != 0) return false;
            if (s.BuffType != 2 || s.CostChange != w.HbCostChange || s.UntilEndOfTurn != w.HbUntilEot) return false;
            if (s.PlayersAffected != w.HbPa || s.LimitedUses != w.HbLimited || s.NumberOfUses != w.HbNumUses) return false;
            if (s.UntilPlayerTurnStart != 0 || s.UntilEnemyTurnStart != 0 || s.UntilFollowingPlayerTurnStart != 0 || s.UntilNextAttack != 0) return false;
            if (s.Extrinsic != 0 || s.ExtrinsicVariable != 0 || s.CostValueOptions != 0 || s.RandomValueChange != 0 || s.PermanentBuff != 0 || s.DoNotStack != 0) return false;
            if (s.Trait != 0 || s.TraitValue != 0 || s.NewRace != 0 || s.MeleeAttackChange != 0 || s.RangeAttackChange != 0 || s.ArmourChange != 0 || s.HealthChange != 0) return false;
            if (s.MeleeAttackValueOptions != 0 || s.RangeAttackValueOptions != 0 || s.ArmourValueOptions != 0 || s.HealthValueOptions != 0) return false;
            if (s.MarkOfChaosType != 0 || s.DaemonHostType != 0 || s.MutationType != 0 || s.EnchantmentPathId != 0 || !string.IsNullOrEmpty(s.EnchantmentId)) return false;
            var c = s.Criteria;
            if (c == null) return false;
            return c.TargetsAffected == w.TcTa && c.FriendlyUnits == w.TcFriendly && c.EnemyUnits == 0
                && c.IncludeMinions == w.TcMinions && c.IncludeSpells == w.TcSpells && c.IncludeHero == 0 && c.IncludeSelf == 0
                && c.IncludeWhispers == 0 && c.IncludeRemnants == 0 && c.IncludeHeroParts == 0 && c.IncludeWeapons == 0
                && c.KeywordFilter == w.TcKeyword && c.ExcludeRace == 0 && c.TraitsFilter == 0 && c.MaxTargets == 0
                && c.SelectFromChooseResolution == 0 && c.SpellType == 0 && c.ArmyFilter == 0 && c.ChosenArmy == 0
                && (c.FilterSpecificCardIds == null || c.FilterSpecificCardIds.Length == 0);
        }

        static bool MhbIsOurs(CardInstance.HandEffect e)
        {
            return e != null && !string.IsNullOrEmpty(e.Source) && e.Source.StartsWith(StructuredManaHandBuffSourcePrefix, StringComparison.Ordinal);
        }

        static string MhbTagOf(int recordId) { return StructuredManaHandBuffTagPrefix + recordId; }

        /// <summary>
        /// 一张**本方手牌**吃不吃得上 —— 原版 `FilterMethods.CheckIfMeetsCriteria(enchantingCard, evaluated, evaluated, targetCriteria)` 的运行时等价。
        /// 本族记录只在本方（施放者）HandEffectRecords 里 ⇒ 候选必与本方同侧：friendlyUnits 那一闸由「只在本方手」保证；
        /// 其余卡种门（includeMinions/includeSpells/…）、keywordFilter、stat/army 等交给唯一实现 `TargetCriteriaEval.MatchesRawCard`。
        /// 判不了（null/gap）⇒ 不放行。⛔ 不可把敌方手牌喂进来。
        /// </summary>
        static bool MhbHandCardEligible(CardInstance inst, int casterOwner, CardDatabase.AbilityBuffSpec spec, out string gap)
        {
            gap = null;
            if (inst == null || inst.Card == null) { gap = "手牌实例没有 Card"; return false; }
            if (spec == null || spec.Criteria == null) { gap = "handBuff.targetCriteria 缺列"; return false; }
            var c = spec.Criteria;
            if (c.TargetsAffected != 10 && c.TargetsAffected != 50) { gap = "targetsAffected=" + c.TargetsAffected + " 不是 ta10/ta50"; return false; }
            if (c.FriendlyUnits <= 0) { gap = "friendlyUnits=" + c.FriendlyUnits + "（本族五行原版 friendlyUnits=1）"; return false; }
            bool? ok = TargetCriteriaEval.MatchesRawCard(inst.Card, c, out gap);
            return ok == true;
        }

        static void MhbPinAndAttach(BattleContext ctx, int owner, CardInstance inst, StructuredManaHandBuffPlan plan, CardInstance.HandEffect entry, string by)
        {
            var spec = plan.HandSpec;
            ctx.CostMods.Add(new CostMod
            {
                Player = owner, HandOf = owner, Key = "*", HandInstanceId = inst.Id,
                Delta = spec.CostChange,
                ExpireTurn = spec.UntilEndOfTurn != 0 ? ctx.Turn : -1,
                Tag = MhbTagOf(entry.RecordId),
            });
            inst.HandEffects.Add(entry);
            ctx.Log(by + "：「" + inst.Card.Name + "」#" + inst.Id + " 吃上手牌效果「" + plan.Card.Name + "」：费用 " + spec.CostChange
                  + "（钉这一份；现价 " + CostOf(ctx, owner, inst) + " / 印价 " + inst.Card.Cost + "；RecordId=" + entry.RecordId
                  + (spec.UntilEndOfTurn != 0 ? "；本回合结束摘" : "；不过期，限次用完摘") + "）");
        }

    }
}
