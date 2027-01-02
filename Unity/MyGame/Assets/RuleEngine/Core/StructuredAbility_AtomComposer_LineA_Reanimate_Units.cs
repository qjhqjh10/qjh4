// StructuredAbility_AtomComposer_LineA_Reanimate_Units.cs — 会话512 续作 · 线 reanimate · 把 ca430 原子接入**部队上下文行**（Rally trigger0 / Artifice560 followAfterResolution 调度行 / trigger410 FollowUpResolution）
//
// ── 范围（与 LineA.Reanimate 同一 handler/目标适配器/计数；只加部队入口，不改旧 lane/truth/旧 owner 表）──────────────
//   · 入口 A：Rally（关键词 "rally" = 部队 ThisCardPlayed / trigger0）——整卡封闭形：
//       cardType=0 部队（无 active/alt）· truth 里恰一条 trigger0 且**全部行 chosenAbility=430** 的 ability（头 triggerValue/priority/abilityContext/randomAbilityChoice 全 0，
//       ability 级 acting/target/board/multiCount criteria 严格中性，logic 恰 1 行且由 LineA.Reanimate handler Accepted，目标形 ta30_chosen 读调用方 chosen / linea_ta10_only_remnants 自动池）；
//       同类 Rally ability 必须唯一；其余兄弟 ability 若存在必须全部 trigger=46 且**既有** StructuredTalentGrantOwns(card) 为真（Talent 发放归旧 owner，本 lane 不执行不抢）。
//       ⇒ 本 lane 只执行 Rally 那条 ca430 行；Talent 兄弟行仍由既有 TalentGrant owner 负责。SAU19 Canoptek Reanimator = ab0 trigger46 Talent ca100（TalentGrant）+ ab1 trigger0 Rally ca430 ta30（本入口）。
//   · 入口 B：trigger410 FollowUpResolution（数值触发，carrier=部队自身）——整卡封闭形：
//       cardType=0 部队 · truth 里恰一条 trigger410 ability 且**全部行 chosenAbility=430**（头全零、ability 级四组 criteria 严格中性、logic 恰 1 行由 handler Accepted）；
//       其余兄弟 ability 必须恰 1 条、所有行 chosenAbility=320（followAfterResolution 调度行），其 trigger 数经 CardDef.TryAbilityTriggerNameOfNumber 反查的词名须与 "artifice" 等同（关键词入口见 C）。
//       ⇒ SAU11 Technomancer = ab0 trigger560 Artifice ca320（调度行）+ ab1 trigger410 ca430 ta10 onlyRemnants maxTargets=1（本入口执行）；显式 chosen 传入但 ta10 不用，随机裁剪交共享 Resolver。
//   · 入口 C：上述卡的调度关键词本身（例 Artifice / trigger560）——truth 只有 ca320 调度行，原版不直接结算任何效果，只由 FollowUpResolution 链路再触发 410。
//       既有引擎 FireTriggerAt 尾已负责在关键词触发后发射 410（RuleCore.cs:13168）；但旧正文文本路会把「Artifice: Reanimate a random friendly Remnant」直接结算一次。
//       ⇒ 本 lane 在关键词入口认领该 ca320 调度行（只登记/不施放任何效果、不调用 ReanimateRemnantInPlace），让旧正文让路；真正唯一次翻回发生在 410 的 LineA.Reanimate。0 新存储、0 RNG。
//   · 接线（最小 4 行，见报告_续 §2）：StructuredAbility_AtomEngine.cs StructuredAtomHandlesKeyword 顶部；StructuredAbilityPilot.cs ExecuteStructuredPilotKeyword / ExecuteStructuredPilotTrigger 顶部；
//       EffectResolver.cs FireTriggerByNumberWithSink 的 pilotOwned OR 链尾。全部只在 LineAReanimate 计划命中时生效，其它卡逐字走原链。
//   · 运行期投影（只读）：CardType=0∧IsUnit；TriggerAbilityIndices 全卡逐行 = truth；目标 trigger 的 TriggerAbilityRowsOf 逐行 = truth；目标 ability 各 logic 行 AbilityTargetCriteriaAt 与 truth 一致
//       （AtomCodex145RuntimeCriteriaWhy）+ handler 行钩 heal/mana。任一不符 ⇒ 记自有 unitDrift 一次 + 计划不成立（predicate false，旧路接手），零状态零计数零 RNG。
//   · 执行：与战术帧同一 AtomRowComposerRowPlan/AtomRowExecuteContext → LineAReanimateHandler.ExecuteRow（同一 ReanimateRemnantInPlace 原语/同一自有计数）；不经内核 Dispatch ⇒ 不改内核 runs/steps/hits/旧计数。
//       仅 target ability 的 ca430 行被 handler 执行；兄弟 Talent / ca320 调度行只入闸不执行。0 新 RNG（ta10 maxTargets=1 且候选>1 时由共享 Resolver 掷 1 次，复用 ctx 游标）。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const int LineAReanimateUnitEntryRally = 0;
        internal const int LineAReanimateUnitEntryFollow410 = 1;
        internal const int LineAReanimateFollowUpTrigger = 410;
        internal const int LineAReanimateScheduleCa = 320;
        internal const int LineAReanimateTalentTrigger = 46;

        sealed class LineAReanimateUnitPlan
        {
            internal CardDef Card;
            internal CardAbilitiesTruth.CardDto Truth;
            internal int Entry;                 // 0=Rally keyword, 1=Follow410 (keyword scheduler or numeric 410)
            internal int TargetAbilityIndex;    // ca430 ability index
            internal int TargetTrigger;         // 0 or 410
            internal int SchedulerTrigger;      // sibling ca320 trigger number (Entry B/C)
            internal string Keyword;            // rally / artifice (name from trigger)
            internal AtomRowComposerPlan RowPlan;   // Step payload for handler ExecuteRow
        }

        static int _atomReanimateUnitKeywordRuns, _atomReanimateUnitTriggerRuns, _atomReanimateUnitSchedulerPasses, _atomReanimateUnitDriftRejects;
        static readonly HashSet<string> _atomReanimateUnitDriftNoted = new HashSet<string>(StringComparer.Ordinal);
        public static int StructuredAtomReanimateUnitKeywordRunsForTest { get { return _atomReanimateUnitKeywordRuns; } }
        public static int StructuredAtomReanimateUnitTriggerRunsForTest { get { return _atomReanimateUnitTriggerRuns; } }
        public static int StructuredAtomReanimateUnitSchedulerPassesForTest { get { return _atomReanimateUnitSchedulerPasses; } }
        public static int StructuredAtomReanimateUnitDriftForTest { get { return _atomReanimateUnitDriftRejects; } }

        internal static void ResetLineAReanimateUnitCounters()
        {
            _atomReanimateUnitKeywordRuns = 0; _atomReanimateUnitTriggerRuns = 0; _atomReanimateUnitSchedulerPasses = 0; _atomReanimateUnitDriftRejects = 0; _atomReanimateUnitDriftNoted.Clear();
        }
        static void NoteLineAReanimateUnitDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_atomReanimateUnitDriftNoted.Add(key)) return;
            _atomReanimateUnitDriftRejects++;
            UnityEngine.Debug.LogWarning("[B552REANIMUNIT] LineA.Reanimate 部队入口运行期投影漂移「" + (cardId ?? "?") + "」：" + why + " ⇒ 不认领、交旧路（零计数零状态零 RNG）。");
        }

        static bool LineAReanimateUnitTryPlan(CardDef card, int entry, string keyword, int triggerNumber, out LineAReanimateUnitPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length == 0) return false;
            if (tc.cardType != 0 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return false;
            if (card.CardType != 0 || !card.IsUnit) return false;
            if (entry == LineAReanimateUnitEntryRally)
            {
                if (!string.Equals(keyword, KeywordTable.Rally, StringComparison.OrdinalIgnoreCase)) return false;
            }
            else if (entry == LineAReanimateUnitEntryFollow410)
            {
                if (triggerNumber != LineAReanimateFollowUpTrigger) return false;
            }
            else return false;
            // ① 找唯一的 ca430 ability（Entry Rally ⇒ trigger0；Entry Follow410 ⇒ trigger410）。
            int target = -1; int schedTrigger = -1; int schedCount = 0;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai];
                if (ab == null || ab.logic == null || ab.logic.Length == 0) return false;
                bool allCa430 = true, allCa320 = true;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li];
                    if (lg == null) return false;
                    if (lg.chosenAbility != LineAReanimateCa) allCa430 = false;
                    if (lg.chosenAbility != LineAReanimateScheduleCa) allCa320 = false;
                }
                int wantTrigger = entry == LineAReanimateUnitEntryRally ? 0 : LineAReanimateFollowUpTrigger;
                if (ab.trigger == wantTrigger && allCa430)
                {
                    if (target >= 0) return false;   // 两条同形目标 ability：不猜，交旧路
                    target = ai;
                    continue;
                }
                if (entry == LineAReanimateUnitEntryRally)
                {
                    // 兄弟只收 Talent(46) 行，且必须由既有 TalentGrant owner 整卡认领（它有自己的白名单/canon/运行期闸）。
                    if (ab.trigger != LineAReanimateTalentTrigger) return false;
                    if (allCa430) return false;
                }
                else
                {
                    // 兄弟只收 followAfterResolution 调度行 ca320（全部行）；须恰 1 条且在 truth 里非 0/410。
                    if (!allCa320 || ab.trigger == 0 || ab.trigger == LineAReanimateFollowUpTrigger) return false;
                    schedTrigger = ab.trigger; schedCount++;
                }
            }
            if (target < 0) return false;
            var tab = tc.abilities[target];
            if (tab.triggerValue != 0 || tab.priority != 0 || tab.abilityContext != 0 || tab.randomAbilityChoice != 0) return false;
            if (!AtomRowComposerCriteriaStrictNeutral(tab.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(tab.targetCriteria) || !AtomRowComposerCriteriaStrictNeutral(tab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(tab.multiCountCriteria)) return false;
            if (tab.logic.Length != 1) return false;   // 部队上下文只开单行 ca430 封闭形
            string kwName = null;
            if (entry == LineAReanimateUnitEntryRally)
            {
                if (tc.abilities.Length > 1 && !StructuredTalentGrantOwns(card)) return false;   // Talent 兄弟必须确有既有 owner 接（SAU19）
                kwName = KeywordTable.Rally;
            }
            else
            {
                if (schedCount != 1) return false;
                string tn;
                if (!CardDef.TryAbilityTriggerNameOfNumber(schedTrigger, out tn) || string.IsNullOrEmpty(tn)) return false;
                if (string.Equals(tn, KeywordTable.Rally, StringComparison.OrdinalIgnoreCase)) return false;
                // 既有引擎尾只对 FollowUpSchedulerOf(card)==该词名 的卡在关键词触发后发 410 ⇒ 两者必须一致，否则调度词入口不认领。
                string sched = FollowUpSchedulerOf(card);
                if (string.IsNullOrEmpty(sched) || !string.Equals(sched, tn, StringComparison.Ordinal)) return false;
                kwName = tn.ToLowerInvariant();
            }
            AtomComposerEnsureKernel();
            string cid = tc.id ?? "?";
            string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
            List<AtomRowComposerRowPlan> steps; string why;
            if (!AtomComposerDecodeRowList(card, tc, target, cid, display, out steps, out why) || steps == null) return false;
            if (steps.Count != 1) return false;
            var st = steps[0];
            if (st == null || !string.Equals(st.Kind, LineAReanimateKind, StringComparison.Ordinal) || st.Ca != LineAReanimateCa || st.Payload == null || st.Target == null || st.Handler == null || st.TargetAdapter == null) return false;
            var rowPlan = new AtomRowComposerPlan
            {
                CardId = card.Id, Name = string.IsNullOrEmpty(card.Name) ? display : card.Name, Lane = AtomLaneRowComposer, FrameKey = "linea_reanimate_unit", Frame = null, Steps = steps, Truth = tc,
                Binding = new AtomRowEntryBinding { Trigger = tab.trigger, TriggerValue = 0, AbilityIndex = target, RequiresPayment = false, PaymentAmount = 0, Caster = AtomRowActorSource.CarrierUnit, ThisCard = AtomRowActorSource.CarrierUnit, ActingCard = AtomRowActorSource.None },
            };
            plan = new LineAReanimateUnitPlan { Card = card, Truth = tc, Entry = entry, TargetAbilityIndex = target, TargetTrigger = tab.trigger, SchedulerTrigger = schedTrigger, Keyword = kwName, RowPlan = rowPlan };
            string rw = LineAReanimateUnitRuntimeWhy(card, tc, plan);
            if (rw != null) { NoteLineAReanimateUnitDrift(card.Id, rw); plan = null; return false; }
            return true;
        }

        /// <summary>部队 ca430 行的只读运行期投影：卡种/能力索引表/目标 trigger 行表/目标 ability 的 36 格 criteria 与 handler heal·mana 行钩。
        /// 兄弟 Talent 由 StructuredTalentGrantOwns 自己核；兄弟 ca320 调度行只核索引表存在与 truth 一致。</summary>
        static string LineAReanimateUnitRuntimeWhy(CardDef card, CardAbilitiesTruth.CardDto tc, LineAReanimateUnitPlan plan)
        {
            if (card == null || tc == null || plan == null || plan.RowPlan == null) return "内部 truth/plan 为空";
            if (card.CardType != 0 || !card.IsUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与 truth 部队不一致";
            if (card.Targeted != tc.targeted) return "runtime Targeted=" + card.Targeted + "≠truth " + tc.targeted;
            var all = card.TriggerAbilityIndices;
            if (all == null) return "runtime TriggerAbilityIndices 未知（旧表）";
            var expAll = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expAll.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (all.Length != expAll.Count) return "runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expAll.Count;
            for (int i = 0; i < expAll.Count; i++)
            {
                var ar = all[i];
                if (ar == null) return "runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expAll[i], StringComparison.Ordinal)) return "runtime TriggerAbilityIndices[" + i + "]=" + sig + "≠truth " + expAll[i];
            }
            var rows = card.TriggerAbilityRowsOf(plan.TargetTrigger);
            var expRows = new List<string>(4);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != plan.TargetTrigger) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (rows == null || rows.Length != expRows.Count) return "runtime TriggerAbilityRowsOf(" + plan.TargetTrigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "runtime TriggerAbilityRowsOf(" + plan.TargetTrigger + ")[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(" + plan.TargetTrigger + ")[" + i + "]=" + rsig + "≠truth " + expRows[i];
            }
            if (!card.AbilityTargetCriteriaVersioned || !card.HasAbilityHeal || !card.HasAbilityManaBuff) return "runtime 能力列未知（旧表）";
            var tab = tc.abilities[plan.TargetAbilityIndex];
            for (int li = 0; li < tab.logic.Length; li++)
            {
                string cw = AtomCodex145RuntimeCriteriaWhy(card.AbilityTargetCriteriaAt(plan.TargetAbilityIndex, li), tab.logic[li].targetCriteria, plan.TargetAbilityIndex, li);
                if (cw != null) return cw;
                var st = plan.RowPlan.Steps[li];
                var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan.RowPlan, Step = st, AbilityIndex = plan.TargetAbilityIndex, LogicIndex = li };
                string hp = st.Handler.RuntimeProjectionWhy(pc);
                if (hp != null) return hp;
                string mp = st.Handler.RuntimeManaProjectionWhy(pc);
                if (mp != null) return mp;
            }
            return null;
        }

        static int LineAReanimateUnitExecutePlan(BattleContext ctx, UnitState carrier, LineAReanimateUnitPlan plan, UnitState chosen, string byRoot, out bool handled)
        {
            handled = false;
            if (ctx == null || carrier == null || carrier.Card == null || plan == null || plan.RowPlan == null) return 0;
            handled = true;
            int owner = carrier.OwnerSeat;
            if (owner < 0) { int dummy; if (!FindUnit(ctx, carrier, out owner, out dummy)) { ctx.Log(byRoot + "：LineA.Reanimate 部队入口找不到 carrier 归属座位 ⇒ 本行不结算"); return 0; } }
            var rowPlan = plan.RowPlan;
            var st = rowPlan.Steps[0];
            var binding = rowPlan.Binding;
            var rc = new AtomRowTargetResolveContext { Ctx = ctx, Owner = owner, Card = carrier.Card, Plan = rowPlan, Step = st, StepIndex = 0, Chosen = chosen, Binding = binding, Role = st.Handler.TargetRole, CommitRandom = true, Resolved = null };
            AtomRowTargetResolution res = st.TargetAdapter.Resolve(rc);
            if (res == null || (res.Status != TargetStatus.Ok && res.Status != TargetStatus.Empty))
            {
                ctx.Log(byRoot + "：LineA.Reanimate 部队入口目标预解状态=" + (res == null ? "null" : res.Status.ToString()) + " ⇒ 本行不结算（零状态零 RNG）");
                handled = false;
                return 0;
            }
            var targets = res.Targets ?? new List<UnitState>();
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = carrier.Card, Plan = rowPlan, Step = st, StepIndex = 0, Targets = targets, By = byRoot + "·step0", ByRoot = byRoot,
                SourceName = string.IsNullOrEmpty(carrier.Card.Name) ? plan.Card.Id : carrier.Card.Name, CastToken = "atomv24unit:" + plan.Card.Id + "#" + AtomExecLedger.NextSeq(AtomExecChannels.Kernel), Frame = null, Binding = binding,
            };
            return st.Handler.ExecuteRow(ec);
        }

        /// <summary>谓词（关键词入口）：供 StructuredAtomHandlesKeyword 顶部调用；只在封闭形 + 运行期投影全符时为 true。</summary>
        public static bool LineAReanimateHandlesUnitKeyword(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return false;
            LineAReanimateUnitPlan plan;
            if (LineAReanimateUnitTryPlan(card, LineAReanimateUnitEntryRally, keyword, -1, out plan)) return true;
            // 调度关键词（如 artifice）：同一张 follow410 卡的 ca320 兄弟行；词名必须等于兄弟 trigger 的词名（大小写不敏感）。
            if (string.Equals(keyword, KeywordTable.Rally, StringComparison.OrdinalIgnoreCase)) return false;
            LineAReanimateUnitPlan p2;
            if (!LineAReanimateUnitTryPlan(card, LineAReanimateUnitEntryFollow410, null, LineAReanimateFollowUpTrigger, out p2) || p2 == null) return false;
            return string.Equals(p2.Keyword, keyword, StringComparison.OrdinalIgnoreCase);
        }

        public static bool LineAReanimateHandlesUnitTriggerNumber(CardDef card, int triggerNumber)
        {
            if (card == null || triggerNumber != LineAReanimateFollowUpTrigger) return false;
            LineAReanimateUnitPlan plan;
            return LineAReanimateUnitTryPlan(card, LineAReanimateUnitEntryFollow410, null, triggerNumber, out plan);
        }

        /// <summary>关键词执行入口：Rally ⇒ 执行 ca430 行；调度关键词（artifice）⇒ 仅认领让路（0 效果 0 RNG；410 仍由既有尾部链路发射）。未命中返回 false。</summary>
        internal static bool TryExecuteLineAReanimateUnitKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null || string.IsNullOrEmpty(keyword)) return false;
            LineAReanimateUnitPlan plan;
            if (LineAReanimateUnitTryPlan(carrier.Card, LineAReanimateUnitEntryRally, keyword, -1, out plan))
            {
                _atomReanimateUnitKeywordRuns++;
                bool handled;
                fired = LineAReanimateUnitExecutePlan(ctx, carrier, plan, chosen, "原子引擎[RowComposer]·" + plan.Card.Id + "·unit-rally", out handled);
                return handled;
            }
            if (string.Equals(keyword, KeywordTable.Rally, StringComparison.OrdinalIgnoreCase)) return false;
            LineAReanimateUnitPlan sched;
            if (!LineAReanimateUnitTryPlan(carrier.Card, LineAReanimateUnitEntryFollow410, null, LineAReanimateFollowUpTrigger, out sched) || sched == null) return false;
            if (!string.Equals(sched.Keyword, keyword, StringComparison.OrdinalIgnoreCase)) return false;
            _atomReanimateUnitSchedulerPasses++;
            ctx.Log("原子引擎[RowComposer]·" + sched.Card.Id + "·unit-" + keyword + "：ca320 followAfterResolution 调度行（truth ab 兄弟行；本原子不施放任何效果、不掷骰）⇒ 让路旧正文，随后由既有 FollowUpResolution 链发 trigger410 交 LineA.Reanimate");
            return true;
        }

        /// <summary>数值触发执行入口（trigger410）：carrier=部队自身；ta10 onlyRemnants 候选由共享 Resolver 从 carrier 归属方棋盘解算/裁剪；返回 fired=翻回数。</summary>
        internal static bool TryExecuteLineAReanimateUnitTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null || triggerNumber != LineAReanimateFollowUpTrigger) return false;
            LineAReanimateUnitPlan plan;
            if (!LineAReanimateUnitTryPlan(carrier.Card, LineAReanimateUnitEntryFollow410, null, triggerNumber, out plan)) return false;
            _atomReanimateUnitTriggerRuns++;
            bool handled;
            fired = LineAReanimateUnitExecutePlan(ctx, carrier, plan, target, "原子引擎[RowComposer]·" + plan.Card.Id + "·trigger410", out handled);
            return handled;
        }
    }
}
