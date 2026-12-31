// StructuredAbility_AtomTruthPick.cs — 会话496 · GOF72「Dead Choppy」选靶断层的只读 truth 投影
//
// ── 为什么有它（只读分诊 `_tmp_view/s496_agents/gof72_ui/REPORT.md`）──────────────────────────────────────
//   GOF72 旧正文被解析成 chooseone（PickTarget=null / PickSide=""），而原子引擎 v6 lane `tactic_body_buffonly`
//   已按 truth 认领它：两行 ca30 buffOthers ta90，只有被玩家点定的 `chosen` 才进池（row0 = 己方非残骸 Vehicle
//   得 bloodthirst(220)；row1 = 己方非残骸非 Vehicle 部队近战+2）。旧正文丢了目标 ⇒ 真实拖拽不进选靶态，
//   落点几何格号 s 被 `PlayTacticCore` 回查成 `own.Board[s]`：静默加错人，或 chosen=null 空过仍扣 3 费。
//
// ── 本文件做什么（最小、只读、不认卡号）─────────────────────────────────────────────────────────────────
//   给「已被原子 lane 认领 ∧ truth targeted==1 ∧ 旧 PickTarget(ops)==null ∧ 两步目标形状恰为 ta90 chosen
//   条件族（己方存活非残骸部队 · 一行 Vehicle 含 / 一行非 Vehicle 排除）」的战术，合成一份只读的
//   `EffectTargetSpec { Side="own", Kind="troop", Count=1, Random=false, Auto=false }`，供既有选靶链使用：
//     RuleCore.TacticPickTarget(card, ops) / RuleCore.TacticPickSide(card, ops)  ← 旧正文 PickTarget/PickSide 非空时原样返回
//   消费者只读这份有效规格：EffectResolver.CanPlayTactic / PlayTacticCore / PlayTargetPool·IsLegalPick（仅合成规格剔残骸）
//   / BattleDriver.SpellTargetSide / CardInteraction.TacticTargetSide / SimpleAI.TargetSideOf。
//
//   ⛔ 不改原子闸/目标解算/施加/计数/truth/旧正文解析器；不写任何战斗状态；不施加任何效果。
//   ⛔ 不认卡号：形状判据全部来自 AtomEngine 的公开计划视图（Lane/Steps[].TargetShape/Truth.targeted）与 CardDef.Targeted。
//   ⛔ 为什么 Kind 用 "troop" 不是 "unit"：既有 IsLegalPick/AddSide 对 troop 剔督军（slot4 不在合法池）；
//      GOF72 两行 truth 均 includeHero=0 includeMinions=1 includeRemnants=0 ⇒ 督军/残骸一律不是合法目标。
//      truth 的 keywordFilter=10/excludeRace 0|1 两行互斥且穷尽全部己方部队 ⇒ 合法范围 = 己方存活非残骸部队全体，
//      不按关键词再收窄（旧目标池对普通己方部队本来就不筛关键词）。
//
// ── 副作用与缓存 ─────────────────────────────────────────────────────────────────────────────────────────
//   · `TryCompileStructuredAtomPlan` 在「truth 命中但运行期投影漂移」时会 `_atomKit.Drift(...)`（+1）。为不让
//     拖拽/校验高频路径给**其它**战术（TAU73/DA50/SAU44 等旧 PickTarget 也为 null 的卡）多记 Drift，先过一道
//     纯读 truth 的廉价预闸 `AtomTruthPickPreGate`（不碰 kit、不分配大对象），只有形状确实属于 ta90 chosen 对
//     且 `card.Targeted==1` 时才调原子编译。真漂移的 GOF72 形卡在 UI 预检时仍会记 1 次 Drift（原子编译自身语义），
//     随后执行入口自己的编译照旧再记；这是既有 Drift 计数面，不改它。
//   · 结果按 `CardDef` 引用缓存（同卡反复查询只编译一次）；缓存项带 `CardTargeted` 与 truth DTO 引用作廉价指纹，
//     二者变化即重算。truth 在运行期是不可变数据；仅 Editor 断言会临时改内存 DTO/运行期投影，改完调
//     `ResetAtomTruthPickCacheForTest()`（断言专用，生产不调）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>合成规格的 Raw 标记（只作排查/识别用；既有消费者不拿 Raw 做行为判据，旧正文 Op.Target 永不等于它）。</summary>
        internal const string AtomTruthPickRawMarker = "(truth 选靶投影：ta90 chosen 己方存活非残骸部队 · own/troop)";

        sealed class AtomTruthPickEntry
        {
            public bool Projected;
            public EffectTargetSpec Spec;
            public int CardTargeted;
            public object TruthRef;
        }

        static readonly object _atomTruthPickGate = new object();
        static readonly Dictionary<CardDef, AtomTruthPickEntry> _atomTruthPickCache = new Dictionary<CardDef, AtomTruthPickEntry>();

        /// <summary>断言专用：清掉 truth 选靶投影缓存（Editor 临时改内存 truth/运行期投影后必须清；生产代码不调）。</summary>
        public static void ResetAtomTruthPickCacheForTest() { lock (_atomTruthPickGate) { _atomTruthPickCache.Clear(); } }

        /// <summary>本规格是不是 GOF72 这一族的 truth 合成选靶投影（只读识别；仅对合成规格收紧残骸，旧卡默认行为不动）。</summary>
        internal static bool IsAtomTruthPickSpec(EffectTargetSpec spec)
        {
            return spec != null && spec.Count == 1 && !spec.Random && !spec.Auto
                && string.Equals(spec.Side, "own", StringComparison.Ordinal)
                && string.Equals(spec.Kind, "troop", StringComparison.Ordinal)
                && string.Equals(spec.Raw, AtomTruthPickRawMarker, StringComparison.Ordinal);
        }

        /// <summary>廉价纯读预闸（不碰 kit、不编译）：truth 是不是「恰两行 ca30 · 恰一对 ta90 己方非残骸部队 kw10 含/排 Vehicle」。
        /// 只是过滤器：通过后仍必须由 `TryCompileStructuredAtomPlan` 的 canon/逐格/运行期投影闸做最终认领。</summary>
        static CardAbilitiesTruth.CardDto AtomTruthPickPreGate(CardDef card)
        {
            if (card == null) return null;
            if (card.Targeted != 1) return null;
            string id = card.Id;
            if (string.IsNullOrEmpty(id)) return null;
            var tc = CardAbilitiesTruth.Find(id);
            if (tc == null) return null;
            if (tc.cardType != 20 || tc.targeted != 1) return null;
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return null;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return null;
            var lgs = abils[0].logic;
            if (lgs == null || lgs.Length != 2 || lgs[0] == null || lgs[1] == null) return null;
            int veh = 0, nonVeh = 0;
            for (int i = 0; i < 2; i++)
            {
                var lg = lgs[i];
                if (lg.chosenAbility != 30) return null;
                var c = lg.targetCriteria;
                if (c == null) return null;
                if (c.targetsAffected != 90) return null;
                if (c.friendlyUnits != 1 || c.enemyUnits != 0) return null;
                if (c.includeMinions != 1 || c.includeHero != 0 || c.includeRemnants != 0 || c.includeSelf != 0) return null;
                if (c.keywordFilter != 10) return null;
                if (c.excludeRace == 0) veh++;
                else if (c.excludeRace == 1) nonVeh++;
                else return null;
            }
            // 两行必须一行「含 Vehicle」一行「排除 Vehicle」：合起来恰是己方存活非残骸部队全体（互斥且穷尽）。
            if (veh != 1 || nonVeh != 1) return null;
            return tc;
        }

        static AtomTruthPickEntry ComputeAtomTruthPickEntry(CardDef card, CardAbilitiesTruth.CardDto tc)
        {
            var neg = new AtomTruthPickEntry { Projected = false, Spec = null, CardTargeted = card.Targeted, TruthRef = tc };
            if (tc == null) return neg;

            // ① 原子 lane 最终认领（canon 固定快照 + 逐格 + 运行期投影；漂移 ⇒ false，绝不半认领）。
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan == null) return neg;

            // ② 严格形状闸：独立 lane `tactic_body_buffonly`（⛔ 不含 v7 timed / 旧 v2/v4/v5）+ truth targeted=1 + 运行期 Targeted=1。
            if (plan.Lane != AtomLaneTacticBuffOnly) return neg;
            if (card.Targeted != 1) return neg;
            if (plan.Truth == null || plan.Truth.targeted != 1 || plan.Truth.cardType != 20) return neg;
            if (plan.Steps == null || plan.Steps.Count != 2) return neg;

            // ③ 两步目标形状恰为 ta90 chosen 条件族：一行 kw10 含 Vehicle、一行 kw10 排除 Vehicle（均来自 AtomEngine 已核的封闭形状）。
            bool veh = false, nonVeh = false;
            for (int i = 0; i < 2; i++)
            {
                var st = plan.Steps[i];
                if (st == null) return neg;
                string shape = st.TargetShape;
                if (string.Equals(shape, AtomBuffOnlyShapeFriendlyVehicleTa90, StringComparison.Ordinal))
                {
                    if (veh) return neg;
                    veh = true;
                }
                else if (string.Equals(shape, AtomBuffOnlyShapeFriendlyNonVehicleTa90, StringComparison.Ordinal))
                {
                    if (nonVeh) return neg;
                    nonVeh = true;
                }
                else return neg;   // ta30 点定 / ta10 步兵全体 / 其它：一律不投影
                // 复核该步 truth 行仍是 chosen 条件：ca30 且 ta90 仅己方非残骸部队（不含自己/督军）。
                var lg = st.Logic;
                var c = lg != null ? lg.targetCriteria : null;
                if (lg == null || lg.chosenAbility != 30 || c == null) return neg;
                if (c.targetsAffected != 90 || c.friendlyUnits != 1 || c.enemyUnits != 0) return neg;
                if (c.includeMinions != 1 || c.includeHero != 0 || c.includeRemnants != 0 || c.includeSelf != 0) return neg;
                if (c.keywordFilter != 10) return neg;
            }
            if (!(veh && nonVeh)) return neg;

            // ④ 合成只读规格：own + troop + Count=1（非随机/非自动）。
            //    Kind=troop ⇒ 旧 IsLegalPick/AddSide 剔督军；includeRemnants：仅对合成规格在 IsLegalPick/PlayTargetPool 传 false。
            var spec = new EffectTargetSpec
            {
                Raw = AtomTruthPickRawMarker,
                Side = "own",
                Kind = "troop",
                Count = 1,
                Random = false,
                Auto = false,
            };
            return new AtomTruthPickEntry { Projected = true, Spec = spec, CardTargeted = card.Targeted, TruthRef = tc };
        }

        static AtomTruthPickEntry AtomTruthPickEntryOf(CardDef card)
        {
            if (card == null) return null;
            lock (_atomTruthPickGate)
            {
                var tc = CardAbilitiesTruth.Find(card.Id ?? "");
                AtomTruthPickEntry e;
                if (_atomTruthPickCache.TryGetValue(card, out e) && e != null
                    && e.CardTargeted == card.Targeted && ReferenceEquals(e.TruthRef, tc))
                    return e;
                var pre = AtomTruthPickPreGate(card);
                // 预闸不过 ⇒ 直接负缓存（不调用原子编译 ⇒ 零计数零 Drift）。
                e = pre == null
                    ? new AtomTruthPickEntry { Projected = false, Spec = null, CardTargeted = card.Targeted, TruthRef = tc }
                    : ComputeAtomTruthPickEntry(card, pre);
                _atomTruthPickCache[card] = e;
                return e;
            }
        }

        /// <summary>truth 选靶投影：true ⇒ <paramref name="spec"/> 是该战术的只读目标规格（own/troop/Count=1）。
        /// 仅覆盖「原子 lane 已认领 ∧ truth targeted=1 ∧ 两步 ta90 chosen 己方非残骸部队条件族」；其余一律 false。
        /// ⛔ 不读 ops：调用方（TacticPickTarget/TacticPickSide）保证旧正文规格为 null 时才问这里。</summary>
        public static bool TryGetAtomTacticTruthPick(CardDef card, out EffectTargetSpec spec)
        {
            spec = null;
            var e = AtomTruthPickEntryOf(card);
            if (e == null || !e.Projected || e.Spec == null) return false;
            spec = e.Spec;
            return true;
        }

        /// <summary>战术卡的**有效选靶规格**（旧正文优先，逐字不变）：`EffectText.PickTarget(ops)` 非空直接返回旧值；
        /// 仅当旧值为 null 时才问 truth 投影（GOF72 一族的只读合成规格）。其它行为零改。</summary>
        public static EffectTargetSpec TacticPickTarget(CardDef card, IReadOnlyList<EffectOp> ops)
        {
            var old = EffectText.PickTarget(ops);
            if (old != null) return old;
            EffectTargetSpec spec;
            return TryGetAtomTacticTruthPick(card, out spec) ? spec : null;
        }

        /// <summary>战术卡的**有效选靶侧**（`"enemy"` / `"own"` / `""`）：旧正文 `EffectText.PickSide(ops)` 非空直接返回旧值；
        /// 旧值为空时才取 truth 投影规格的 Side。与 <see cref="TacticPickTarget"/> 同一份规格。</summary>
        public static string TacticPickSide(CardDef card, List<EffectOp> ops)   // 入参类型与 EffectText.PickSide(List<EffectOp>) 一致
        {
            var old = EffectText.PickSide(ops);
            if (!string.IsNullOrEmpty(old)) return old;
            EffectTargetSpec spec;
            if (TryGetAtomTacticTruthPick(card, out spec) && spec != null && !string.IsNullOrEmpty(spec.Side)) return spec.Side;
            return "";
        }
    }
}
