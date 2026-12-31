// gatekit/cs/GateCore.cs — 闸 facts 共享校验器（会话496 方法优化原型；纯工具，不集成产品）。
// 一份「声明式 lane 规格」(generated gate_facts_*.g.cs) + 本校验器 = 取代每 lane 手写的
//   canon 固定快照 / truth 逐格白名单 / 运行期投影逐格闸。
// 只做判定，不施加状态、不写日志、不碰 RNG：返回 Ok / Drift / Reason / 行事实；执行体与日志仍留产品手写。
// 输入用同形 stub DTO（harness/Inputs.cs；字段名与产品 CardAbilitiesTruth.* / CardDef.* 一致）；canon 串由 Python gt_canon 预计算传入。
// 🔶 工具/原型（非原版）。
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Gatekit
{
    // ── 声明式规格模型（generated facts 直接实例化）──────────────────────────────────────────────
    public sealed class GateAtom
    {
        public string Kind;            // AddStats / AddTrait
        public int BuffType;           // 1 / 3
        public int[] Traits;           // AddTrait 封闭集合
        public int NumericTrait, NumericMin, NumericMax; // 唯一数值型 trait（350 blast）允许的 traitValue 区间
        public bool DormantMeleeRange; // AddTrait 行是否允许非负休眠 melee/range（只入闸/投影、执行不施加）
        public static GateAtom Stats(int buffType) { return new GateAtom { Kind = "AddStats", BuffType = buffType }; }
        public static GateAtom Trait(int buffType, int[] traits, int numericTrait, int numericMin, int numericMax, bool dormantMeleeRange)
        {
            return new GateAtom { Kind = "AddTrait", BuffType = buffType, Traits = traits, NumericTrait = numericTrait, NumericMin = numericMin, NumericMax = numericMax, DormantMeleeRange = dormantMeleeRange };
        }
    }

    public sealed class GateShape
    {
        public readonly string Name;
        public readonly int Ta, Friendly, Enemy, Hero, Minions, Remnants, Self, Kw, ExRace, Traits, ExTrait;
        public GateShape(string name, int ta = 0, int friendly = 0, int enemy = 0, int hero = 0, int minions = 0, int remnants = 0, int self = 0, int kw = 0, int exRace = 0, int traits = 0, int exTrait = 0)
        { Name = name; Ta = ta; Friendly = friendly; Enemy = enemy; Hero = hero; Minions = minions; Remnants = remnants; Self = self; Kw = kw; ExRace = exRace; Traits = traits; ExTrait = exTrait; }
        public int Truth(string field)
        {
            switch (field)
            {
                case "targetsAffected": return Ta; case "friendlyUnits": return Friendly; case "enemyUnits": return Enemy;
                case "includeHero": return Hero; case "includeMinions": return Minions; case "includeRemnants": return Remnants;
                case "includeSelf": return Self; case "keywordFilter": return Kw; case "excludeRace": return ExRace;
                case "traitsFilter": return Traits; case "excludeTrait": return ExTrait; default: return 0;
            }
        }
    }

    public sealed class GateRow
    {
        public string Kind; public int BuffType, Ca, Pa, Shape, Melee, Ranged, Armour, Health, Trait, TraitValue, Expiry;
        public GateRow(string kind, int buffType, int ca, int pa, int shape, int melee = 0, int ranged = 0, int armour = 0, int health = 0, int trait = 0, int traitValue = 0, int expiry = 0)
        { Kind = kind; BuffType = buffType; Ca = ca; Pa = pa; Shape = shape; Melee = melee; Ranged = ranged; Armour = armour; Health = health; Trait = trait; TraitValue = traitValue; Expiry = expiry; }
        public int Increment(string name)
        {
            switch (name) { case "melee": return Melee; case "ranged": return Ranged; case "armour": return Armour; default: return Health; }
        }
    }

    public sealed class GateEntry
    {
        public string AbilityCanon; public string[] LogicCanons; public int Trigger, AbilityContext, Targeted; public GateRow[] Rows;
        public GateEntry(string abilityCanon, string[] logicCanons, int trigger, int abilityContext, int targeted, GateRow[] rows)
        { AbilityCanon = abilityCanon; LogicCanons = logicCanons; Trigger = trigger; AbilityContext = abilityContext; Targeted = targeted; Rows = rows; }
    }

    public sealed class GateLane
    {
        public string Name; public int CardType, ChosenAbility; public bool IsUnit, KeywordBound;
        public int[] PlayersAffectedAllowed, Expiries; public GateAtom[] Atoms; public GateShape[] Shapes; public GateEntry[] Entries;
        public GateLane(string name, int cardType, bool isUnit, bool keywordBound, int chosenAbility, int[] playersAffectedAllowed, int[] expiries, GateAtom[] atoms, GateShape[] shapes, GateEntry[] entries)
        { Name = name; CardType = cardType; IsUnit = isUnit; KeywordBound = keywordBound; ChosenAbility = chosenAbility; PlayersAffectedAllowed = playersAffectedAllowed; Expiries = expiries; Atoms = atoms; Shapes = shapes; Entries = entries; }
    }

    public sealed class GateResult
    {
        public bool Ok, Drift; public string Reason; public int Entry = -1; public GateRow[] Rows;
        public static GateResult Reject(string why, bool drift) { return new GateResult { Ok = false, Drift = drift, Reason = why }; }
    }

    public static class GateSchema
    {
        // 五个 until* 位的到期编码：0 永久全0 / 1 untilEndOfTurn / 2 untilPlayerTurnStart（与产品 AtomTimedExpiry* 同值）。
        public static bool ExpiryBits(int[] expiries, int expiry, int end, int start, int enemy, int following, int nextAttack)
        {
            if (expiries == null) return false;
            bool listed = false; foreach (var c in expiries) if (c == expiry) listed = true;
            if (!listed) return false;
            switch (expiry)
            {
                case 0: return end == 0 && start == 0 && enemy == 0 && following == 0 && nextAttack == 0;
                case 1: return end == 1 && start == 0 && enemy == 0 && following == 0 && nextAttack == 0;
                case 2: return end == 0 && start == 1 && enemy == 0 && following == 0 && nextAttack == 0;
                default: return false;
            }
        }
    }

    // ── truth 闸（等价于 v7 TryCompileTacticBuffOnlyTimedPlan ①② + v8 TryCompileUnitKeywordAddTraitPlan ①②³ 的闸部分）──
    public static class GateTruth
    {
        static readonly int[] TriggerNumbers = { 130, 301, 670, 715 };
        static readonly string[] TriggerKeywords = { "penitence", "regiment", "ambush", "ecstasy" };

        public static int TriggerOfKeyword(string kw)
        {
            for (int i = 0; i < TriggerKeywords.Length; i++) if (string.Equals(TriggerKeywords[i], kw, StringComparison.OrdinalIgnoreCase)) return TriggerNumbers[i];
            return -1;
        }

        public static bool CriteriaAbsent(TruthCriteria c)
        {
            if (c == null) return true;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            if (c.countCriteria != null && !CriteriaAbsent(c.countCriteria)) return false;
            foreach (var f in typeof(TruthCriteria).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (f.FieldType == typeof(int) && (int)f.GetValue(c) != 0) return false;
            return true;
        }

        static bool ShapeMatch(TruthCriteria c, GateShape s)
        {
            if (c == null || s == null) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            if (c.countCriteria != null && !CriteriaAbsent(c.countCriteria)) return false;
            foreach (var f in typeof(TruthCriteria).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (f.FieldType == typeof(int) && (int)f.GetValue(c) != s.Truth(f.Name)) return false;
            return true;
        }

        static bool ZeroInts(object o)
        {
            foreach (var f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (f.FieldType == typeof(int) && (int)f.GetValue(o) != 0) return false;
                else if (f.FieldType == typeof(long) && (long)f.GetValue(o) != 0) return false;
            return true;
        }

        static bool PptrZero(TruthPptr p) { return p == null || (p.m_FileID == 0 && p.m_PathID == 0); }
        static bool StrEmpty(string s) { return string.IsNullOrEmpty(s); }

        static bool BuffNeutral(TruthBuff b)
        {
            if (b == null) return true;
            return ZeroInts(b) && StrEmpty(b.effectName) && StrEmpty(b.effectText) && PptrZero(b.enchantment);
        }
        static bool DamageNeutral(TruthDamage d) { return d == null || ZeroInts(d); }
        static bool HealNeutral(TruthHeal h) { return h == null || ZeroInts(h); }
        static bool ManaNeutral(TruthManaBuff m) { return m == null || ZeroInts(m); }
        static bool HandBuffNeutral(TruthHandBuff h) { return h == null || (ZeroInts(h) && CriteriaAbsent(h.targetCriteria) && BuffNeutral(h.cardEffect)); }
        static bool SummonNeutral(TruthSummon s)
        {
            if (s == null) return true;
            if (s.unitsToSummon != null && s.unitsToSummon.Length > 0) return false;
            return ZeroInts(s);
        }

        // buff 封闭白名单：返回 null=吻合；atom 取自 lane.Atoms，expiry 输出到期编码。
        static string BuffWhy(GateLane lane, TruthBuff b, out GateAtom atom, out int expiry)
        {
            atom = null; expiry = 0;
            if (b == null) return "buff 缺席";
            foreach (var a in lane.Atoms) if (a.BuffType == b.buffType) atom = a;
            if (atom == null) return "buffType=" + b.buffType + " 不在 lane 原子集合";
            // 与原子种类无关的中性字段（v7/v8 手写闸逐项一致）
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "属性增量带 valueOptions";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "夹带费用/随机增量";
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return "夹带 triggerEnchantAnim/extrinsic 旗标";
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "夹带 permanentBuff/doNotStack/markOfChaos/daemonHost/mutation 旗标";
            if (!StrEmpty(b.effectName) || !StrEmpty(b.effectText)) return "夹带 effectName/effectText";
            if (!PptrZero(b.enchantment)) return "夹带 enchantment 引用";
            if (b.newRace != 0) return "夹带 newRace";
            if (atom.Kind == "AddStats")
            {
                if (b.trait != 0 || b.traitValue != 0) return "夹带 trait/traitValue";
                if (b.meleeAttackChange < 0 || b.rangeAttackChange < 0 || b.armourChange < 0 || b.healthChange < 0) return "出现负属性增量";
                if (b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.healthChange == 0) return "四项属性增量全 0";
            }
            else
            {
                bool known = false; foreach (var t in atom.Traits) if (t == b.trait) known = true;
                if (!known) return "trait=" + b.trait + " 不在 lane 封闭集合";
                if (b.trait == atom.NumericTrait) { if (b.traitValue < atom.NumericMin || b.traitValue > atom.NumericMax) return "数值型 trait" + atom.NumericTrait + " 的 traitValue=" + b.traitValue + " 越界"; }
                else if (b.traitValue != 0) return "纯存在词 trait" + b.trait + " 的 traitValue=" + b.traitValue + "≠0";
                if (b.meleeAttackChange < 0 || b.rangeAttackChange < 0) return "休眠属性增量为负";
                if (!atom.DormantMeleeRange && (b.meleeAttackChange != 0 || b.rangeAttackChange != 0)) return "bt3 行带 melee/range 增量（本 lane 不收休眠残值）";
                if (b.armourChange != 0 || b.healthChange != 0) return "bt3 行带 armour/health 增量";
            }
            int exp = -1;
            foreach (var c in lane.Expiries)
                if (GateSchema.ExpiryBits(lane.Expiries, c, b.untilEndOfTurn, b.untilPlayerTurnStart, b.untilEnemyTurnStart, b.untilFollowingPlayerTurnStart, b.untilNextAttack)) exp = c;
            if (exp < 0) return "until* 旗标不在 lane 白名单";
            expiry = exp;
            return null;
        }

        public static GateResult Check(GateLane lane, TruthCard tc, string canonAbility, string[] canonLogic, string kw)
        {
            if (lane == null || tc == null) return GateResult.Reject("lane/card null", false);
            if (tc.cardType != lane.CardType) return GateResult.Reject("cardType=" + tc.cardType + "≠" + lane.CardType, false);
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return GateResult.Reject("hasActive/AlternativeAbility≠0", false);
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return GateResult.Reject("abilities.len≠1", false);
            var ab = abils[0];
            var lgs = ab.logic;
            if (lgs == null || lgs.Length < 2 || lgs.Length > 3) return GateResult.Reject("logic.len 不在 2..3", false);
            if (lane.KeywordBound)
            {
                int bound = TriggerOfKeyword(kw);
                if (bound < 0 || ab.trigger != bound) return GateResult.Reject("trigger≠绑定关键字(" + (kw ?? "null") + ")=" + bound, false);
            }
            if (canonLogic == null || canonLogic.Length != lgs.Length) return GateResult.Reject("canonLogic 长度不符", false);
            // ① canon 固定快照查表（ability canon + 逐行 canon 序列）
            GateEntry entry = null; int entryIdx = -1;
            for (int k = 0; k < lane.Entries.Length && entry == null; k++)
            {
                var cand = lane.Entries[k];
                if (cand.Trigger != ab.trigger || cand.LogicCanons.Length != lgs.Length) continue;
                if (!string.Equals(canonAbility ?? "", cand.AbilityCanon ?? "", StringComparison.Ordinal)) continue;
                bool all = true;
                for (int i = 0; i < lgs.Length && all; i++) if (lgs[i] == null || !string.Equals(canonLogic[i] ?? "", cand.LogicCanons[i], StringComparison.Ordinal)) all = false;
                if (all) { entry = cand; entryIdx = k; }
            }
            if (entry == null) return GateResult.Reject("canon 快照不命中", false);
            // ② 整卡/ability 头显式核对
            if (tc.targeted != entry.Targeted) return GateResult.Reject("targeted=" + tc.targeted + "≠" + entry.Targeted, false);
            if (ab.trigger != entry.Trigger || ab.abilityContext != entry.AbilityContext) return GateResult.Reject("trigger/abilityContext 与 canon 形状不符", false);
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0) return GateResult.Reject("triggerValue/priority/randomAbilityChoice≠0", false);
            if (!CriteriaAbsent(ab.actingCardCriteria) || !CriteriaAbsent(ab.targetCriteria) || !CriteriaAbsent(ab.boardCriteria) || !CriteriaAbsent(ab.multiCountCriteria)) return GateResult.Reject("ability 级 criteria 非缺席", false);
            // ③ 逐行逐格
            int n = lgs.Length; var rows = new GateRow[n];
            for (int i = 0; i < n; i++)
            {
                var lg = lgs[i];
                if (lg == null) return GateResult.Reject("logic[" + i + "] null", false);
                if (lg.chosenAbility != lane.ChosenAbility) return GateResult.Reject("row" + i + ".chosenAbility≠" + lane.ChosenAbility, false);
                bool paOk = false; foreach (var p in lane.PlayersAffectedAllowed) if (p == lg.playersAffected) paOk = true;
                if (!paOk) return GateResult.Reject("row" + i + ".playersAffected=" + lg.playersAffected + " 不在白名单", false);
                if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return GateResult.Reject("row" + i + ".furtherMultiplier/chance/checkCaster≠0", false);
                if (!CriteriaAbsent(lg.multiplier)) return GateResult.Reject("row" + i + ".multiplier 非缺席", false);
                if (!DamageNeutral(lg.damage) || !HealNeutral(lg.heal) || !HandBuffNeutral(lg.handBuff) || !ManaNeutral(lg.manaBuff) || !SummonNeutral(lg.summon)) return GateResult.Reject("row" + i + " 兄弟载荷非中性", false);
                int shape = -1;
                for (int s = 0; s < lane.Shapes.Length && shape < 0; s++) if (ShapeMatch(lg.targetCriteria, lane.Shapes[s])) shape = s;
                if (shape < 0) return GateResult.Reject("row" + i + ".targetCriteria 不在 lane 封闭形状", false);
                GateAtom atom; int exp; string bwhy = BuffWhy(lane, lg.buff, out atom, out exp);
                if (bwhy != null) return GateResult.Reject("row" + i + " buff: " + bwhy, false);
                var b = lg.buff;
                rows[i] = new GateRow(atom.Kind, atom.BuffType, lg.chosenAbility, lg.playersAffected, shape, b.meleeAttackChange, b.rangeAttackChange, b.armourChange, b.healthChange, b.trait, b.traitValue, exp);
            }
            return new GateResult { Ok = true, Drift = false, Entry = entryIdx, Rows = rows };
        }
    }

    // ── 运行期投影闸（等价于 v7/v8 RuntimeProjectionWhy + Runtime*RowOk；只读）────────────────────────
    public static class GateRuntime
    {
        static bool Empty(string[] a) { return a == null || a.Length == 0; }
        static bool Empty(int[] a) { return a == null || a.Length == 0; }

        // 36 格投影（普通卡 playerTurn=-1 哨兵容许；空数组 null/[] 等价）；其余格等于该行 truth 形状。
        public static bool CriteriaOk(RtCriteria s, GateShape shape)
        {
            if (s == null || shape == null) return false;
            if (!Empty(s.FilterSpecificCardIds) || !Empty(s.ExcludeEnchantmentIds)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == shape.Ta && s.FriendlyUnits == shape.Friendly && s.EnemyUnits == shape.Enemy && s.IncludeHero == shape.Hero && s.IncludeMinions == shape.Minions
                && s.IncludeRemnants == shape.Remnants && s.IncludeSelf == shape.Self && s.KeywordFilter == shape.Kw && s.ExcludeRace == shape.ExRace && s.TraitsFilter == shape.Traits && s.ExcludeTrait == shape.ExTrait
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        // 运行期单行 buff 与 truth 行事实逐格相等；非白名单/中性字段全零/false/空。
        public static bool BuffRowOk(GateLane lane, RtBuff b, int expectedLg, GateRow r)
        {
            if (b == null || r == null) return false;
            if (b.Ab != 0 || b.Lg != expectedLg || b.IsHandBuff) return false;
            if (b.BuffType != r.BuffType || b.Trait != r.Trait || b.TraitValue != r.TraitValue || b.NewRace != 0) return false;
            if (b.MeleeAttackChange != r.Melee || b.RangeAttackChange != r.Ranged || b.ArmourChange != r.Armour || b.HealthChange != r.Health) return false;
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (!GateSchema.ExpiryBits(lane.Expiries, r.Expiry, b.UntilEndOfTurn, b.UntilPlayerTurnStart, b.UntilEnemyTurnStart, b.UntilFollowingPlayerTurnStart, b.UntilNextAttack)) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        public static GateResult Check(GateLane lane, GateEntry entry, RtCard card)
        {
            if (lane == null || entry == null || card == null) return GateResult.Reject("lane/entry/card null", true);
            int n = entry.Rows.Length;
            if (lane.IsUnit) { if (!card.IsUnit || card.CardType != lane.CardType) return GateResult.Reject("runtime 不是 " + lane.Name + " 的卡种/IsUnit", true); }
            else if (card.IsUnit || card.CardType != lane.CardType) return GateResult.Reject("runtime 不是战术卡/卡种不符", true);
            if (card.Targeted != entry.Targeted) return GateResult.Reject("runtime Targeted=" + card.Targeted + "≠truth " + entry.Targeted, true);
            var rows = card.TriggerRows;
            if (rows == null || rows.Length != n) return GateResult.Reject("runtime trigger 行数不符", true);
            for (int i = 0; i < n; i++)
            {
                var rr = rows[i];
                if (rr == null || rr.Ab != 0 || rr.Lg != i || rr.Trigger != entry.Trigger || rr.TriggerValue != 0 || rr.Ca != entry.Rows[i].Ca || rr.Pa != entry.Rows[i].Pa)
                    return GateResult.Reject("runtime trigger 行[" + i + "] 与 truth 行不符", true);
            }
            if (!card.TargetCritVersioned) return GateResult.Reject("runtime abilityTargetCriteria 未知（旧表）", true);
            var crit = card.Criteria;
            if (crit == null || crit.Length != n) return GateResult.Reject("runtime criteria 行数不符", true);
            for (int i = 0; i < n; i++) if (!CriteriaOk(crit[i], lane.Shapes[entry.Rows[i].Shape])) return GateResult.Reject("runtime AbilityTargetCriteria(0," + i + ") 与 truth 行" + i + "形状不一致", true);
            var buffs = card.Buffs;
            if (buffs == null || buffs.Count != n) return GateResult.Reject("runtime abilityBuffs 行数不符", true);
            var seen = new bool[n];
            for (int i = 0; i < buffs.Count; i++)
            {
                var b = buffs[i];
                if (b == null) return GateResult.Reject("runtime abilityBuffs 有空行", true);
                int lg = b.Lg;
                if (lg < 0 || lg >= n) return GateResult.Reject("runtime abilityBuffs lg=" + lg + " 越界", true);
                if (seen[lg]) return GateResult.Reject("runtime abilityBuffs 行" + lg + " 重复", true);
                if (!BuffRowOk(lane, b, lg, entry.Rows[lg])) return GateResult.Reject("runtime abilityBuffs 行" + lg + " 不匹配 truth 原子", true);
                seen[lg] = true;
            }
            for (int i = 0; i < n; i++) if (!seen[i]) return GateResult.Reject("runtime abilityBuffs 缺 truth 行" + i, true);
            var dmg = card.Damage; var heal = card.Heal; var mana = card.Mana; var summon = card.Summon;
            if (dmg == null || dmg.Length != n) return GateResult.Reject("runtime abilityDamage 行数不符", true);
            for (int i = 0; i < n; i++)
            {
                var d = dmg[i];
                if (d == null || d.Ab != 0 || d.Lg != i || d.Min != 0 || d.Max != 0 || d.ValueOptions != 0 || d.Type != 0) return GateResult.Reject("runtime abilityDamage(0," + i + ") 非全零中性占位", true);
                if (heal != null && heal.Count > 0) return GateResult.Reject("runtime abilityHeal 非空（truth 无治疗载荷）", true);
                if (mana != null && mana.Count > 0) return GateResult.Reject("runtime abilityMana 非空（truth 无能量载荷）", true);
                var s = summon != null && i < summon.Length ? summon[i] : null;
                if (s == null || s.Ab != 0 || s.Lg != i || !Empty(s.UnitsToSummon) || s.IsForEnemy != 0 || s.CreateAtPos != 0 || s.MoveToPos != 0 || s.SummonAllTargets != 0 || s.ChooseCardInPlay != 0 || s.KeepEffects != 0 || s.ShouldRemoveFromCemetery != 0)
                    return GateResult.Reject("runtime abilitySummon(0," + i + ") 不是全零中性占位", true);
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return GateResult.Reject("runtime 载荷列未知（旧表）", true);
            if (card.HealSolePresent || card.ManaSolePresent) return GateResult.Reject("runtime abilityHeal/abilityMana 有行（truth 无载荷）", true);
            if (!card.ActingVersioned || card.ActingRowCount != 0 || card.ActingRow0Present) return GateResult.Reject("runtime abilityActingCriteria 非空/未知", true);
            if (!card.LevelVersioned || card.LevelRowCount != 0 || card.LevelRow0Present) return GateResult.Reject("runtime abilityLevelCriteria 非空/未知", true);
            if (!card.ConditionsVersioned || card.ConditionsCount != 0) return GateResult.Reject("runtime unitConditions 非空/未知", true);
            if (card.TargetConditions != null) for (int i = 0; i < card.TargetConditions.Length; i++) if (card.TargetConditions[i]) return GateResult.Reject("runtime unitConditions 有 (0," + i + ",target) 行", true);
            return new GateResult { Ok = true, Drift = false, Entry = -1, Rows = entry.Rows };
        }
    }
}
