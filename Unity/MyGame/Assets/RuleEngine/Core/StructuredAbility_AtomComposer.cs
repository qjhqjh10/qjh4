// StructuredAbility_AtomComposer.cs — 会话505 · 原子引擎 v23 扩展内核（extension kernel）：行计划模型 + 原子/目标/入口帧注册表 + 通用调度 + 计数/ForTest
//
// ── 这是什么（会话505 只做「底座拆分」，行为逐字不变）────────────────────────────────────────────────────────
//   会话504 的 v23（StructuredAbility_AtomEngine_V23.cs）把「通用行序列组合执行器」跑通：普通战术 trigger0、每行 ta30_chosen、
//   三种内置原子（Heal / AddStats / AddTrait）。本文件把一体式实现拆成稳定扩展点；对外行为、认领集合（TL43/ASH50/TL45/UM42 四卡八行）、
//   日志逐字、9 计数、Drift、Synapse 让路、旧 lane 优先级、ForTest 契约全部与 504 一致。
//   ⛔ 本步不新增任何原子/目标形状/触发帧；三个并行槽（LineA/LineB/LineC）均为空实现；⛔ 核心不按新 Kind 写 switch。
//
// ── 模型：一张卡 = 入口帧 EntryFrame + 有序行列表 RowPlan[]；一行 = 目标规格 Target + 原子调用 Kind/Payload + 修饰 Modifiers ──
//   · AtomRowComposerRowPlan：AbilityIndex/LogicIndex/Ca/Kind/Target/Modifiers/Payload/Dormant/Logic/Handler/TargetAdapter。
//       Payload 由 handler 私有（Heal→AtomHealPayload；AddStats→AtomAddStatsPayload；AddTrait→AtomAddTraitPayload；新原子自定义）。
//       Dormant 是「同行休眠残键」只入闸/投影、⛔ 绝不施加（TL43 lg0 health+3、ASH50 lg1 heal5、UM42 lg0 bt3 内 range+2 …）。
//       Target.Subject ∈ {Unit, Player, None}：非单位行与单位目标行按 truth 行序混排；非单位行不调 ResolveUnitTargets，handler 自己从 ec.Owner/ec.Ctx 取值。
//   · AtomRowComposerPlan：CardId/Name/Lane/FrameKey/Frame/Binding/Steps/Truth；Binding 承载触发条件(Trigger/TriggerValue)、付费闸(RequiresPayment/PaymentAmount)、
//       acting·this·target 归属（Caster/ThisCard/ActingCard/…，本步内置帧固定 OwnerSeat/None/None）。
//   · 不再假设「恰一 ability trigger0 战术」：这些闸属于入口帧 Trigger0TacticFrame.TryDecodeTruth；行列表解码 AtomComposerDecodeRowList 可被任意帧复用。
//
// ── 三个注册表（显式、确定性、只追加；重复键忽略返回 false，先注册者优先）──────────────────────────────────────
//   原子 AtomRowHandler（键 Kind）：TryDecodeRow（三态 NotMine / Accepted / Rejected；按注册顺序询问，第一非 NotMine 决定）
//       / TargetRole（传给目标预解的 TargetPayloadRole；默认 Buff，Heal→Heal）/ RuntimeProjectionWhy（行级投影钩）
//       / RuntimeCardProjectionWhy（整卡投影钩；内置 AddStats 兼管整卡 abilityBuffs 旁表审计）/ ExecuteRow（按已解目标调用唯一原语，返回本步 fired）。
//       内置 Heal / AddStats / AddTrait：StructuredAbility_AtomComposer_BuiltinAtoms.cs。
//   目标 AtomRowTargetAdapter（键 Shape）：TryClassify（truth 目标形状 → AtomRowTargetSpec；认领返回 true）
//       / RuntimeProjectionWhy（可选行级附加核对）/ Resolve（返回 AtomRowTargetResolution；单位适配器继承 AtomUnitTargetAdapterBase，默认最终走共享契约 ResolveUnitTargets）
//       / AcceptsTargetStatus（Ok/Empty/Indeterminate/NeedsRandomCommit 策略；默认只收 Ok/Empty，其它整卡不认领零计数）。
//       内置 ta30_chosen：StructuredAbility_AtomComposer_BuiltinTargets.cs。
//   入口帧 AtomRowEntryFrame（键 FrameKey；按 Order 升序评估，同 Order 按注册先后）：TriggerKind/RequiresPayment/IsEligible/TryDecodeTruth/
//       RuntimeProjectionWhy/PreExecutionGuard（让路守卫；内置 = Synapse）/PreResolveTargets（执行前目标预解）/TryPayGate（付费闸骨架默认放行）/
//       Dispatch（执行调度；基类默认 = AtomComposerDispatchRows 通用行执行器）。内置 trigger0_tactic Order=0：
//       StructuredAbility_AtomComposer_BuiltinFrames.cs；后续帧默认 Order=100 ⇒ 内置帧先评估，内置拒认（非其形状）才轮到后续帧。
//
// ── 初始化 / 并行槽（显式、幂等、懒加载）────────────────────────────────────────────────────────────────────
//   AtomComposerEnsureKernel() 在首个编译/执行/注册调用处触发一次（lock 内）：先注册内置（目标→原子→帧，固定顺序），
//   再依次调用三个空槽（各文件见 Core/）：
//     RegisterRowComposerLineA() → StructuredAbility_AtomEngine_V24_LineA.cs（线 A「正文原子」：新原子 handler + 自注册；非单位行所需适配器也可在 A 模块内注册）
//     RegisterRowComposerLineB() → StructuredAbility_AtomEngine_V24_LineB.cs（线 B「目标面/闸」：ta10/ta20/ta120/ta90/ta110 等目标适配器）
//     RegisterRowComposerLineC() → StructuredAbility_AtomEngine_V24_LineC.cs（线 C「触发帧」：付费/关键词/时点入口帧）
//   三条线各自只改自己的槽文件 + 新建自己的模块/断言文件；⛔ 不改本文件、V23 外观、Builtin*、AtomEngine.cs、彼此槽文件。
//   注册 API：AtomComposerRegisterHandler / AtomComposerRegisterTargetAdapter / AtomComposerRegisterEntryFrame（仅槽/模块内调用）。
//
// ── 编译流水（与 504 等价）────────────────────────────────────────────────────────────────────────────────
//   TryExecuteStructuredAtomRowComposerTactic（V23 外观）→ AtomComposerExecuteTactic：
//     TryCompileAtomRowComposerPlan：truth 存在 → EnsureKernel → 按 Order 询问入口帧（首个 TryDecodeTruth=true 的帧给出 plan）→ 帧 RuntimeProjectionWhy：
//       不符 ⇒ AtomRowComposerNoteDrift（同卡同因去重）+ 整卡 false；帧都不认 ⇒ 静默 false 零计数零 Drift。
//     AtomComposerOwnsTacticForGate / Snapshot（ForTest 只读门）：先排除 v18/v21 事实卡 → 帧解码 → 旧 atom lane 优先（AtomRowComposerOlderAtomLaneClaims）→ 投影。
//     执行：帧 PreExecutionGuard（Synapse 让路）→ 帧 PreResolveTargets（默认按行序逐行 TargetAdapter.Resolve，先全部解齐；非 Accepted 状态 ⇒ 记日志、整卡 false 零计数）→
//       帧 TryPayGate（骨架）→ 帧 Dispatch（默认 AtomComposerDispatchRows：runs++、逐行 steps++、handler.ExecuteRow、hits/declined 汇总、末行总结日志）。
//
// ── 独立计数（⛔ 不读写旧 `_atomKit` / v21 / v22 计数；口径同 504）──────────────────────────────────────────────
//   runs / steps / hits / declined / drift / heals / healActual / statHits / traitHits 与 ResetStructuredAtomRowComposerForTest 原样；
//   ForTest：StructuredAtomOwnsRowComposerTacticForTest / StructuredAtomRowComposerSnapshotForTest 仍在 V23 外观转发；快照类 AtomRowComposerSnapshot 字段原样。
//   日志前缀「原子引擎[RowComposer]·…」与内容全部留在内置帧/内置 handler/调度器内，逐字来自 504。
// =====================================================================================================================

using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ── 标识常量（原 V23 值）──────────────────────────────────────────────────────────────────────────
        internal const string AtomLaneRowComposer = "tactic_body_row_composer";
        internal const string AtomRowComposerOwner = "atom_row_composer";
        internal const string AtomRowComposerName = "RowComposer";

        internal const string AtomRowComposerKindHeal = "Heal";
        internal const string AtomRowComposerKindAddStats = "AddStats";
        internal const string AtomRowComposerKindAddTrait = "AddTrait";
        internal const string AtomRowComposerShapeTa30 = "ta30_chosen";
        internal const string AtomRowComposerFrameTrigger0Tactic = "trigger0_tactic";

        // ── 枚举 ─────────────────────────────────────────────────────────────────────────────────────────
        /// <summary>一行目标规格的收件人种类：Unit=走单位目标预解；Player=玩家/施放方（抽牌/资源等，不调 ResolveUnitTargets）；None=无收件人。</summary>
        internal enum AtomRowTargetSubject { None, Unit, Player }

        /// <summary>handler 对一行的 truth 解码结果（三态）：NotMine=这一行不归我；Accepted=已填 Payload；Rejected=这一行归我但形状不合（整卡拒认）。</summary>
        internal enum AtomRowDecodeOutcome { NotMine, Accepted, Rejected }

        /// <summary>入口帧的 acting/this 归属骨架（运行期由帧/适配器解释；内置 trigger0_tactic 固定 Caster=OwnerSeat, ThisCard=None, ActingCard=None）。</summary>
        internal enum AtomRowActorSource { None, OwnerSeat, CarrierUnit, ChosenUnit }

        // ── 模型：修饰 / 休眠残键 / 目标规格 / 载荷 / 行计划 / 入口计划 / 绑定 ───────────────────────────────
        /// <summary>一行修饰（truth 行级字段）。本步内置三原子只收全中性；字段已入模型，后续线可在 handler 里放开。</summary>
        internal sealed class AtomRowModifiers
        {
            internal int PlayersAffected, FurtherMultiplier, ChanceOfHappening, CheckIfCasterInPlay;

            internal static AtomRowModifiers FromLogic(CardAbilitiesTruth.LogicDto lg)
            {
                var m = new AtomRowModifiers();
                if (lg == null) return m;
                m.PlayersAffected = lg.playersAffected;
                m.FurtherMultiplier = lg.furtherMultiplier;
                m.ChanceOfHappening = lg.chanceOfHappening;
                m.CheckIfCasterInPlay = lg.checkIfCasterInPlay;
                return m;
            }

            internal bool IsNeutral { get { return PlayersAffected == 0 && FurtherMultiplier == 0 && ChanceOfHappening == 0 && CheckIfCasterInPlay == 0; } }
        }

        /// <summary>同行休眠残键（只入闸/快照/投影，⛔ 执行体绝不读取施加）。字段名对应 v23 快照 StepDormant*。</summary>
        internal sealed class AtomRowDormantResidue
        {
            internal int BuffType, BuffTrait, BuffTraitValue, BuffMelee, BuffRanged, BuffArmour, BuffHealth, BuffExpiry, HealAmount;
        }

        /// <summary>一行目标规格（由目标适配器 TryClassify 产出并绑定到行）。</summary>
        internal sealed class AtomRowTargetSpec
        {
            internal string Shape;                       // 适配器键（ta30_chosen / 线 B 新键 / 线 A 非单位键）
            internal int Ta;                             // truth targetsAffected
            internal AtomRowTargetSubject Subject;       // Unit / Player / None
            internal CardAbilitiesTruth.CriteriaDto Criteria; // truth 原引用（只读）
            internal int FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSelf, MaxTargets, TargetSelectMethod;
            internal object AdapterData;                 // 适配器私有数据（可选）

            internal static AtomRowTargetSpec FromCriteria(string shape, AtomRowTargetSubject subject, CardAbilitiesTruth.CriteriaDto c)
            {
                var s = new AtomRowTargetSpec { Shape = shape, Subject = subject, Criteria = c, Ta = c != null ? c.targetsAffected : 0 };
                if (c != null)
                {
                    s.FriendlyUnits = c.friendlyUnits; s.EnemyUnits = c.enemyUnits; s.IncludeHero = c.includeHero; s.IncludeMinions = c.includeMinions; s.IncludeSelf = c.includeSelf;
                    s.MaxTargets = c.maxTargets; s.TargetSelectMethod = c.targetSelectMethod;
                }
                return s;
            }
        }

        /// <summary>原子载荷基类：各 handler 自定义私有子类（Heal→AtomHealPayload；AddStats→AtomAddStatsPayload；AddTrait→AtomAddTraitPayload；新原子自定义）。</summary>
        internal abstract class AtomRowPayload { }

        /// <summary>一行执行步骤（编译产物；只读视图，不写回 truth/CardDef/DTO）。</summary>
        internal sealed class AtomRowComposerRowPlan
        {
            internal int AbilityIndex, LogicIndex, Ca;
            internal string Kind;                          // handler.Kind（Heal / AddStats / AddTrait / 线 A 新 kind）
            internal AtomRowTargetSpec Target;             // 目标规格
            internal AtomRowModifiers Modifiers;           // 修饰
            internal AtomRowPayload Payload;               // handler 私有载荷
            internal AtomRowDormantResidue Dormant = new AtomRowDormantResidue();
            internal CardAbilitiesTruth.LogicDto Logic;
            internal AtomRowHandler Handler;               // 编译期绑定的原子 handler
            internal AtomRowTargetAdapter TargetAdapter;   // 编译期绑定的目标适配器
            internal string TargetShape { get { return Target != null ? Target.Shape : null; } }
        }

        /// <summary>入口帧的运行期绑定（触发条件 / 付费闸 / acting·this·target 归属）。本步内置帧固定 Trigger=0、无付费、This/Acting=None、Caster=OwnerSeat。</summary>
        internal sealed class AtomRowEntryBinding
        {
            internal int Trigger, TriggerValue, AbilityIndex;
            internal bool RequiresPayment;
            internal int PaymentAmount;
            internal AtomRowActorSource Caster = AtomRowActorSource.OwnerSeat;
            internal AtomRowActorSource ThisCard = AtomRowActorSource.None;
            internal AtomRowActorSource ActingCard = AtomRowActorSource.None;
        }

        internal sealed class AtomRowComposerPlan
        {
            internal string CardId, Name, Lane;
            internal string FrameKey;                      // 产出本计划的入口帧键（内置 "trigger0_tactic"）
            internal AtomRowEntryFrame Frame;              // 入口帧引用
            internal AtomRowEntryBinding Binding;          // 触发/付费/归属绑定（骨架）
            internal List<AtomRowComposerRowPlan> Steps;   // truth 行序
            internal CardAbilitiesTruth.CardDto Truth;
            internal int RootFriendly, RootEnemy;   // 会话516 · 主动能力帧：truth 根闸候选侧旗（friendlyUnits/enemyUnits；其余帧默认 0，零行为变化）
            internal bool UnifiedGenericPath;       // M1-04：true=由唯一正文帧通用接管路径（新通用原子）产出；运行期投影走逐行原子钩子的通用审计，而非旧窄形核心审计
        }

        // ── 钩子上下文 ─────────────────────────────────────────────────────────────────────────────────────
        internal sealed class AtomRowDecodeContext
        {
            internal CardDef Card;
            internal CardAbilitiesTruth.CardDto Truth;
            internal CardAbilitiesTruth.AbilityDto Ability;
            internal int AbilityIndex, LogicIndex;
            internal string CardId;        // truth.id（payload CardId 列口径，同 v23 cid）
            internal string DisplayName;   // truth.name 回退（同 v23 display）
            internal AtomRowTargetSpec Target;
        }

        internal sealed class AtomRowProjectionContext
        {
            internal CardDef Card;
            internal CardAbilitiesTruth.CardDto Truth;
            internal AtomRowComposerPlan Plan;
            internal AtomRowComposerRowPlan Step;
            internal int AbilityIndex, LogicIndex;
        }

        internal sealed class AtomRowCardProjectionContext
        {
            internal CardDef Card;
            internal CardAbilitiesTruth.CardDto Truth;
            internal AtomRowComposerPlan Plan;
        }

        internal sealed class AtomRowExecuteContext
        {
            internal BattleContext Ctx;
            internal int Owner;                            // 施放方座位（CasterSeat）
            internal CardDef Card;
            internal UnitState Carrier;                    // 会话516 · 主动能力帧：施放者本体（Active.* 原子 actingCard；其余帧 null，零行为变化）
            internal AtomRowComposerPlan Plan;
            internal AtomRowComposerRowPlan Step;
            internal int StepIndex;
            internal List<UnitState> Targets;               // 单位目标表（非单位行为空表；handler 用 Owner/Ctx/Binding）
            internal string By;                            // "原子引擎[RowComposer]·<CardId>·step<i>"
            internal string ByRoot;                        // "原子引擎[RowComposer]·<CardId>"
            internal string SourceName;                    // 卡名（空则 CardId）
            internal string CastToken;                     // "atomv23:<CardId>#<seq>"（每次 run 一个新令牌）
            internal AtomRowEntryFrame Frame;
            internal AtomRowEntryBinding Binding;
        }

        internal sealed class AtomRowExecutionRequest
        {
            internal BattleContext Ctx;
            internal int Owner;
            internal CardDef Card;
            internal UnitState Carrier;                    // 会话516 · 主动能力帧：施放者本体（其余帧 null）
            internal UnitState Chosen;
        }

        internal sealed class AtomRowTargetResolveContext
        {
            internal BattleContext Ctx;
            internal int Owner;
            internal CardDef Card;
            internal AtomRowComposerPlan Plan;
            internal AtomRowComposerRowPlan Step;
            internal int StepIndex;
            internal UnitState Chosen;
            internal AtomRowEntryBinding Binding;
            internal TargetPayloadRole Role;               // 本行 handler.TargetRole（Heal→Heal，其余 Buff）
            internal bool CommitRandom;                    // 内核统一传 true（真实结算）；适配器据此决定随机裁剪是否提交
            internal List<UnitState>[] Resolved;           // 同一整卡前面各行已解出的目标表（只读；尚未解的行为 null）
        }

        internal sealed class AtomRowTargetResolution
        {
            internal TargetStatus Status;
            internal List<UnitState> Targets = new List<UnitState>(); // Ok 时 = 最终有序目标表；Empty/其它 = 空表
            internal string Error, Detail;
            internal int RandomDraws;
        }

        // ── 扩展点抽象基类 ─────────────────────────────────────────────────────────────────────────────────
        /// <summary>原子 handler：解码（truth 行 → 载荷/休眠残键）、运行期投影核对、执行（调用既有唯一原语）。</summary>
        internal abstract class AtomRowHandler
        {
            internal abstract string Kind { get; }
            /// <summary>传给目标预解的 TargetPayloadRole。默认 Buff；Heal 覆盖为 Heal（与 v23 口径一致）。</summary>
            internal virtual TargetPayloadRole TargetRole { get { return TargetPayloadRole.Buff; } }
            /// <summary>truth 行解码。只读 dc/row.Logic/row.Modifiers；Accepted 时必须填 row.Payload；Rejected 时 why=原因（内核加 "logic[i] " 前缀）。</summary>
            internal abstract AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why);
            /// <summary>运行期投影核对（行级，内置帧对每条 truth 行调用一次 step.Handler.RuntimeProjectionWhy）。返回 null=吻合，否则为 Drift 原因。</summary>
            internal virtual string RuntimeProjectionWhy(AtomRowProjectionContext pc) { return null; }
            /// <summary>运行期投影核对（整卡级，内置帧在逐行循环后对每个已注册 handler 调用一次）。返回 null=吻合，否则为 Drift 原因。</summary>
            internal virtual string RuntimeCardProjectionWhy(AtomRowCardProjectionContext pc) { return null; }
            /// <summary>🆕 会话509 · 运行期 abilityMana 投影列核对（行级；内置帧原逐行直判改经本钩）。默认口径（内置 Heal/AddStats/AddTrait 与既有线 A 原子）：
            /// 本行 truth 不读能量 ⇒ runtime abilityMana(ai,li) 必须为空，非空即 Drift（与旧内置帧逐行检查同文案同口径）。认领 ca60 buffMana 的 handler 覆盖为逐格核对 truth。</summary>
            internal virtual string RuntimeManaProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null) return "runtime abilityMana 核对上下文为空";
                if (pc.Card.AbilityManaBuffAt(pc.AbilityIndex, pc.LogicIndex) != null) return "runtime abilityMana(" + pc.AbilityIndex + "," + pc.LogicIndex + ") 非空（truth 无能量载荷）";
                return null;
            }
            /// <summary>按已解目标逐目标执行并写日志；返回本步 fired（命中数，口径由 handler 定义：内置 Heal=实际回血>0 目标数；AddStats/Trait=原语返回真次数）。</summary>
            internal abstract int ExecuteRow(AtomRowExecuteContext ec);
        }

        /// <summary>目标适配器：truth 目标形状识别 + 运行期投影钩 + 执行前预解 + 状态接受策略。</summary>
        internal abstract class AtomRowTargetAdapter
        {
            internal abstract string Shape { get; }
            internal abstract AtomRowTargetSubject Subject { get; }
            /// <summary>truth 目标形状识别：属本适配器形状返回 true 并给 spec（Ta/Subject/Criteria…）；否则 false（视为 NotMine，不产出 why）。</summary>
            internal abstract bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why);
            /// <summary>运行期投影附加核对（可选；36 格 criteria 的通用逐格核对在帧内）。返回 null=吻合。</summary>
            internal virtual string RuntimeProjectionWhy(AtomRowProjectionContext pc) { return null; }
            /// <summary>执行前目标预解（整卡所有行先解齐，后才 runs++/执行）。返回 null 表示解算器本身未返回（同 v23 res==null 日志口径）。</summary>
            internal abstract AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc);
            /// <summary>该状态是否接受进入执行（默认只收 Ok/Empty；Indeterminate/Unsupported/NeedsRandomCommit/NeedsChoice/InvalidRequest 一律整卡不认领零计数）。随机裁剪/三值策略扩展位。</summary>
            internal virtual bool AcceptsTargetStatus(TargetStatus status) { return status == TargetStatus.Ok || status == TargetStatus.Empty; }
        }

        /// <summary>单位目标适配器基类：Resolve 统一走唯一共享契约 ResolveUnitTargets（⛔ 线 B 不新造平行解算器）。
        /// 默认请求 = v23 ta30 口径：CasterSeat=owner, ThisCard=null, ActingCard=null, Chosen=chosen, CriteriaRow=该行 truth targetCriteria, Role=rc.Role, CommitRandom=true。
        /// 线 B 若需 acting/this 归属（如 ta120 actingCard）或随机提交策略，覆盖 BuildRequest / AcceptsTargetStatus。</summary>
        internal abstract class AtomUnitTargetAdapterBase : AtomRowTargetAdapter
        {
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Unit; } }

            internal virtual UnitTargetRequest BuildRequest(AtomRowTargetResolveContext rc)
            {
                return new UnitTargetRequest
                {
                    Ctx = rc.Ctx, CasterSeat = rc.Owner, ThisCard = null, ActingCard = null, Chosen = rc.Chosen,
                    CriteriaRow = rc.Step != null && rc.Step.Logic != null ? rc.Step.Logic.targetCriteria : null,
                    Role = rc.Role, CommitRandom = rc.CommitRandom,
                };
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                UnitTargetRequest req = BuildRequest(rc);
                UnitTargetResolution res = ResolveUnitTargets(req);
                if (res == null) return null;
                var list = new List<UnitState>(res.Status == TargetStatus.Ok && res.Ordered != null ? res.Ordered.Count : 0);
                if (res.Status == TargetStatus.Ok && res.Ordered != null) for (int k = 0; k < res.Ordered.Count; k++) list.Add(res.Ordered[k]);
                return new AtomRowTargetResolution { Status = res.Status, Targets = list, Error = res.Error, Detail = res.Detail, RandomDraws = res.RandomDraws };
            }
        }

        /// <summary>入口帧适配器：资格 / 整卡形状校验 / 运行期投影 / 执行前守卫 / 执行前目标预解 / 付费闸 / 执行调度。默认执行路径全部委托内核通用实现。</summary>
        internal abstract class AtomRowEntryFrame
        {
            internal abstract string FrameKey { get; }
            /// <summary>评估顺序（升序；内置 trigger0_tactic=0，后续帧默认 100）。</summary>
            internal virtual int Order { get { return 100; } }
            /// <summary>本帧的 truth trigger 值（内置 0=ThisCardPlayed；线 C 付费帧如 605/600 覆盖）。</summary>
            internal abstract int TriggerKind { get; }
            internal virtual bool RequiresPayment { get { return false; } }
            /// <summary>🆕 会话506 · 线 C：本帧是否参与「战术正文」编译/只读门/快照（TryCompileAtomRowComposerPlan / AtomRowComposerCompileForGate → AtomComposerDecodeAnyFrame）。
            /// 默认 true（内置 trigger0_tactic 及一切既有帧逐字不变）；线 C 的付费触发帧（trigger605_faith / trigger600_spiritstone）覆盖为 false：
            /// 它们只在真实付费触发入口（FaithAbilityDeferred / ResolveSpiritGroupWithGatedTraitR2 → 线 C runner）被调用，
            /// ⛔ 不由 TryExecuteStructuredAtomTactic 战术正文入口驱动，也不进 StructuredAtomOwnsRowComposerTacticForTest / 快照。
            /// 本属性只影响「哪些帧是战术正文帧」，内置帧行为/认领集合/计数/日志/快照逐字不变。</summary>
            internal virtual bool ParticipatesInTacticBodyCompile { get { return true; } }
            /// <summary>① 资格：运行期入口快速门（默认 card/truth 非空；帧可加更严条件）。</summary>
            internal virtual bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null; }
            /// <summary>② 整卡形状校验（纯读 truth，无副作用）：成功输出 plan（Binding + Steps 按 truth 行序）；失败 why=非本帧成员原因（静默交下一帧）。</summary>
            internal abstract bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why);
            /// <summary>③ 运行期投影核对（只读 CardDef/CardDatabase/truth）。返回 null=吻合；非 null ⇒ Drift 一次 + 整卡 false。</summary>
            internal abstract string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan);
            /// <summary>④ 执行前守卫（让路；返回 false=不认领零计数零状态）。内置帧 = chosen 带 Synapse 让回旧复读路。</summary>
            internal virtual bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan) { return true; }
            /// <summary>⑤ 执行前目标预解：默认 = AtomComposerPreResolveTargetsByRow（按 truth 行序逐行调 TargetAdapter.Resolve，全部先解齐）。</summary>
            internal virtual bool PreResolveTargets(AtomRowExecutionRequest req, AtomRowComposerPlan plan, out List<UnitState>[] resolved) { return AtomComposerPreResolveTargetsByRow(req, plan, out resolved); }
            /// <summary>⑥ 付费闸骨架（在目标预解全部成功之后、Dispatch 之前调用）：默认放行无副作用；线 C 付费帧可覆盖（或直接覆盖 Dispatch）。denyWhy=日志原因（可选）。</summary>
            internal virtual bool TryPayGate(AtomRowExecutionRequest req, AtomRowComposerPlan plan, out string denyWhy) { denyWhy = null; return true; }
            /// <summary>⑦ 执行调度：默认 = AtomComposerDispatchRows（按 truth 行序逐行 handler.ExecuteRow + 计数 + 日志）。</summary>
            internal virtual bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired) { return AtomComposerDispatchRows(req, plan, resolved, out fired); }
        }

        // ── 注册表（静态内联初始化；只追加；先注册者优先）────────────────────────────────────────────────────
        static readonly Dictionary<string, AtomRowHandler> _atomRowHandlersByKind = new Dictionary<string, AtomRowHandler>(StringComparer.Ordinal);
        static readonly List<AtomRowHandler> _atomRowHandlerOrder = new List<AtomRowHandler>();
        static readonly Dictionary<string, AtomRowTargetAdapter> _atomRowTargetAdaptersByShape = new Dictionary<string, AtomRowTargetAdapter>(StringComparer.Ordinal);
        static readonly List<AtomRowTargetAdapter> _atomRowTargetAdapterOrder = new List<AtomRowTargetAdapter>();
        static readonly Dictionary<string, AtomRowEntryFrame> _atomRowEntryFramesByKey = new Dictionary<string, AtomRowEntryFrame>(StringComparer.Ordinal);
        static readonly List<AtomRowEntryFrame> _atomRowEntryFrameOrder = new List<AtomRowEntryFrame>();
        // M1-04：登记来源（Boot 时由哪个描述符模块登记）——唯一通用正文帧据此判断全局原子是否具备「通用正文」资格；Boot 后只读。
        static readonly Dictionary<AtomRowHandler, AtomRegistryModuleDescriptor> _atomRowHandlerOrigin = new Dictionary<AtomRowHandler, AtomRegistryModuleDescriptor>();
        static readonly Dictionary<AtomRowTargetAdapter, AtomRegistryModuleDescriptor> _atomRowTargetAdapterOrigin = new Dictionary<AtomRowTargetAdapter, AtomRegistryModuleDescriptor>();
        static AtomRegistryModuleDescriptor _atomRegistryBootDescriptor;
        static readonly object _atomComposerKernelLock = new object();
        static bool _atomComposerKernelReady;

        /// <summary>内核懒初始化（幂等；线程安全）。M1-01：不再写死注册清单——按只读描述符表 AtomRegistryManifestEntries（Order 升序=声明序）逐个调用注册委托，
        /// 全部成功后封表（AtomRegistryIsSealed）。Boot 内重复键 ⇒ 抛 InvalidOperationException（启动失败）；失败后内核保持未就绪并对后续调用重抛同一故障。</summary>
        internal static void AtomComposerEnsureKernel()
        {
            if (_atomComposerKernelReady) return;
            lock (_atomComposerKernelLock)
            {
                if (_atomComposerKernelReady) return;
                if (_atomComposerBootFault != null) throw new InvalidOperationException(_atomComposerBootFault);
                _atomComposerKernelReady = true;
                _atomComposerBooting = true;
                _atomRegistryBootModuleId = null;
                _atomRegistryMembers.Clear();
                try
                {
                    var manifest = _atomRegistryManifest;
                    for (int i = 0; i < manifest.Length; i++)
                    {
                        var d = manifest[i];
                        if (d == null) throw new InvalidOperationException("原子注册表启动失败：manifest[" + i + "] 为 null");
                        if (d.Register == null) throw new InvalidOperationException("原子注册表启动失败：模块 " + d.Id + " 缺注册委托");
                        _atomRegistryBootModuleId = d.Id;
                        _atomRegistryBootDescriptor = d;
                        d.Register();
                    }
                    _atomRegistryBootModuleId = null;
                    _atomRegistryBootDescriptor = null;
                    _atomComposerRegistrySealed = true;
                }
                catch (Exception ex)
                {
                    _atomRegistryBootModuleId = null;
                    _atomRegistryBootDescriptor = null;
                    _atomComposerRegistrySealed = false;
                    _atomComposerBootFault = ex.Message;
                    _atomComposerKernelReady = false;
                    throw;
                }
                finally
                {
                    _atomComposerBooting = false;
                }
            }
        }

        static string _atomComposerBootFault;

        /// <summary>注册原子 handler（键 Kind）。空对象/空键返回 false。Boot 期间重复键 ⇒ 抛 InvalidOperationException（启动失败）；封表后调用 ⇒ 抛（不再允许运行期扩表）。</summary>
        internal static bool AtomComposerRegisterHandler(AtomRowHandler handler)
        {
            if (handler == null || string.IsNullOrEmpty(handler.Kind)) return false;
            AtomComposerEnsureKernel();
            var dry = _atomRegistryDryRun;
            if (dry != null) return dry.Add("handler", handler.Kind);
            if (_atomComposerRegistrySealed) throw new InvalidOperationException("原子注册表已封表：拒绝运行期登记 handler「" + handler.Kind + "」（只经 Core/StructuredAbility_AtomRegistryManifest.cs 描述符登记）");
            if (!_atomRowHandlersByKind.ContainsKey(handler.Kind))
            {
                _atomRowHandlersByKind.Add(handler.Kind, handler);
                _atomRowHandlerOrder.Add(handler);
                _atomRowHandlerOrigin[handler] = _atomRegistryBootDescriptor;
                AtomRegistryNoteBootMember("handler", handler.Kind, _atomRowHandlerOrder.Count - 1);
                return true;
            }
            if (_atomComposerBooting) AtomRegistryBootDuplicate("handler", handler.Kind);
            return false;
        }

        /// <summary>注册目标适配器（键 Shape）。空对象/空键返回 false；Boot 重复键 ⇒ 抛；封表后调用 ⇒ 抛。</summary>
        internal static bool AtomComposerRegisterTargetAdapter(AtomRowTargetAdapter adapter)
        {
            if (adapter == null || string.IsNullOrEmpty(adapter.Shape)) return false;
            AtomComposerEnsureKernel();
            var dry = _atomRegistryDryRun;
            if (dry != null) return dry.Add("adapter", adapter.Shape);
            if (_atomComposerRegistrySealed) throw new InvalidOperationException("原子注册表已封表：拒绝运行期登记目标适配器「" + adapter.Shape + "」（只经 Core/StructuredAbility_AtomRegistryManifest.cs 描述符登记）");
            if (!_atomRowTargetAdaptersByShape.ContainsKey(adapter.Shape))
            {
                _atomRowTargetAdaptersByShape.Add(adapter.Shape, adapter);
                _atomRowTargetAdapterOrder.Add(adapter);
                _atomRowTargetAdapterOrigin[adapter] = _atomRegistryBootDescriptor;
                AtomRegistryNoteBootMember("adapter", adapter.Shape, _atomRowTargetAdapterOrder.Count - 1);
                return true;
            }
            if (_atomComposerBooting) AtomRegistryBootDuplicate("adapter", adapter.Shape);
            return false;
        }

        /// <summary>注册入口帧（键 FrameKey；按 Order 升序稳定插入，同 Order 按注册先后）。空对象/空键返回 false；Boot 重复键 ⇒ 抛；封表后调用 ⇒ 抛。</summary>
        internal static bool AtomComposerRegisterEntryFrame(AtomRowEntryFrame frame)
        {
            if (frame == null || string.IsNullOrEmpty(frame.FrameKey)) return false;
            AtomComposerEnsureKernel();
            var dry = _atomRegistryDryRun;
            if (dry != null) return dry.Add("frame", frame.FrameKey);
            if (_atomComposerRegistrySealed) throw new InvalidOperationException("原子注册表已封表：拒绝运行期登记入口帧「" + frame.FrameKey + "」（只经 Core/StructuredAbility_AtomRegistryManifest.cs 描述符登记）");
            if (!_atomRowEntryFramesByKey.ContainsKey(frame.FrameKey))
            {
                _atomRowEntryFramesByKey.Add(frame.FrameKey, frame);
                int at = _atomRowEntryFrameOrder.Count;
                while (at > 0 && _atomRowEntryFrameOrder[at - 1].Order > frame.Order) at--;
                _atomRowEntryFrameOrder.Insert(at, frame);
                AtomRegistryNoteBootMember("frame", frame.FrameKey, at);
                return true;
            }
            if (_atomComposerBooting) AtomRegistryBootDuplicate("frame", frame.FrameKey);
            return false;
        }

        static string AtomComposerRegisteredKindList()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _atomRowHandlerOrder.Count; i++) { if (i > 0) sb.Append('/'); sb.Append(_atomRowHandlerOrder[i].Kind); }
            return sb.ToString();
        }

        static string AtomComposerRegisteredShapeList()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _atomRowTargetAdapterOrder.Count; i++) { if (i > 0) sb.Append('/'); sb.Append(_atomRowTargetAdapterOrder[i].Shape); }
            return sb.ToString();
        }

        // ── 行列表解码（所有入口帧共用）：目标适配器识别 + handler 三态分派；不认卡号 ─────────────────────────────
        /// <summary>按 truth ability.logic[] 原序解码为行计划表。每行：lg 非空 → 建 row（Ca/Modifiers）→ 按注册序询问目标适配器得 spec → 按注册序询问原子 handler（第一非 NotMine 决定）。
        /// 失败 why=原因（非成员）。纯读无副作用。</summary>
        internal static bool AtomComposerDecodeRowList(CardDef card, CardAbilitiesTruth.CardDto tc, int abilityIndex, string payloadCardId, string displayName, out List<AtomRowComposerRowPlan> steps, out string why)
        {
            bool ignoredUnifiedOnly;
            return AtomComposerDecodeRowListCore(card, tc, abilityIndex, payloadCardId, displayName, false, out steps, out why, out ignoredUnifiedOnly);
        }

        /// <summary>M1-04：唯一通用正文帧（ThisCardPlayed）的通用接管路径解码：同一全局表、同一三态分派。目标适配器全表可用（纯形状识别/目标解算，新原子可复用既有 ta20_ca40_self 等选择器）；
        /// 原子 handler 只询问来源模块声明 UnifiedBodyAtoms 的（内核原生核心 Heal/AddStats/AddTrait 与之后新增的通用原子；旧分族专用原子不参与，避免借旧原子意外扩面）。
        /// usedUnifiedOnlyAtom=true 表示至少一行由「新通用原子」（UnifiedBodyAtoms 且非核心）命中——通用接管据此启动。纯读无副作用。</summary>
        internal static bool AtomComposerDecodeRowListUnified(CardDef card, CardAbilitiesTruth.CardDto tc, int abilityIndex, string payloadCardId, string displayName, out List<AtomRowComposerRowPlan> steps, out string why, out bool usedUnifiedOnlyAtom)
        {
            return AtomComposerDecodeRowListCore(card, tc, abilityIndex, payloadCardId, displayName, true, out steps, out why, out usedUnifiedOnlyAtom);
        }

        static bool AtomComposerDecodeRowListCore(CardDef card, CardAbilitiesTruth.CardDto tc, int abilityIndex, string payloadCardId, string displayName, bool unifiedFilter, out List<AtomRowComposerRowPlan> steps, out string why, out bool usedUnifiedOnlyAtom)
        {
            steps = new List<AtomRowComposerRowPlan>(); why = null; usedUnifiedOnlyAtom = false;
            var ab = tc != null && tc.abilities != null && abilityIndex >= 0 && abilityIndex < tc.abilities.Length ? tc.abilities[abilityIndex] : null;
            if (ab == null || ab.logic == null) { why = "ability[" + abilityIndex + "] 结构异常"; return false; }
            var lgs = ab.logic;
            for (int li = 0; li < lgs.Length; li++)
            {
                var lg = lgs[li];
                if (lg == null) { why = "logic[" + li + "] 为 null"; return false; }
                var row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = li, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
                // ① 目标规格：内置 ta30_chosen 最先；线 B/线 A 的适配器按注册先后排在其后。统一通用路径只问符合资格的适配器。
                AtomRowTargetSpec spec = null; AtomRowTargetAdapter specAdapter = null;
                for (int a = 0; a < _atomRowTargetAdapterOrder.Count; a++)
                {
                    var ad = _atomRowTargetAdapterOrder[a];
                    AtomRowTargetSpec s; string aw;
                    if (!ad.TryClassify(tc, abilityIndex, li, lg, out s, out aw)) continue;
                    if (s == null) { why = "logic[" + li + "] 目标适配器 " + ad.Shape + " 认领但未给出规格"; return false; }
                    spec = s; specAdapter = ad; break;
                }
                if (spec == null) { why = "logic[" + li + "] targetCriteria 非已注册目标形状（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "；已注册适配器=" + AtomComposerRegisteredShapeList() + "）"; return false; }
                row.Target = spec; row.TargetAdapter = specAdapter;
                // ② 原子调用：三态分派（⛔ 内核不认识任何具体 Kind；新增原子只在各自模块注册 handler）。统一通用路径只问符合资格的原子。
                var dc = new AtomRowDecodeContext
                {
                    Card = card, Truth = tc, Ability = ab, AbilityIndex = abilityIndex, LogicIndex = li,
                    CardId = payloadCardId ?? "?", DisplayName = string.IsNullOrEmpty(displayName) ? (payloadCardId ?? "?") : displayName, Target = spec,
                };
                AtomRowHandler chosenHandler = null; string rejectWhy = null;
                for (int h = 0; h < _atomRowHandlerOrder.Count; h++)
                {
                    var handler = _atomRowHandlerOrder[h];
                    if (unifiedFilter && !AtomRegistryHandlerUnifiedEligible(handler)) continue;
                    string hw;
                    AtomRowDecodeOutcome oc = handler.TryDecodeRow(dc, row, out hw);
                    if (oc == AtomRowDecodeOutcome.NotMine) continue;
                    if (oc == AtomRowDecodeOutcome.Rejected) { rejectWhy = hw ?? ("被原子 handler " + handler.Kind + " 拒认"); break; }
                    chosenHandler = handler; break;
                }
                if (chosenHandler == null)
                {
                    why = rejectWhy != null ? ("logic[" + li + "] " + rejectWhy) : ("logic[" + li + "] chosenAbility=" + lg.chosenAbility + " 不在已注册原子 {" + AtomComposerRegisteredKindList() + "}");
                    return false;
                }
                if (row.Payload == null) { why = "logic[" + li + "] 原子 handler " + chosenHandler.Kind + " 接受但未产出载荷"; return false; }
                if (unifiedFilter && AtomRegistryHandlerUnifiedNew(chosenHandler)) usedUnifiedOnlyAtom = true;
                row.Handler = chosenHandler; row.Kind = chosenHandler.Kind;
                steps.Add(row);
            }
            return steps.Count == lgs.Length;
        }

        /// <summary>入口帧运行期整卡投影钩：对每个已注册 handler 调一次 RuntimeCardProjectionWhy，返回首个非 null 原因（内置 AddStats 兼管整卡 abilityBuffs 旁表审计）。</summary>
        internal static string AtomComposerRunCardProjectionHooks(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
        {
            if (card == null || tc == null || plan == null) return "内部 truth/steps 为空";
            var pc = new AtomRowCardProjectionContext { Card = card, Truth = tc, Plan = plan };
            for (int i = 0; i < _atomRowHandlerOrder.Count; i++)
            {
                string w = _atomRowHandlerOrder[i].RuntimeCardProjectionWhy(pc);
                if (w != null) return w;
            }
            return null;
        }

        // ── 编译（入口帧调度）──────────────────────────────────────────────────────────────────────────────
        /// <summary>按 Order 询问已注册入口帧；首个 TryDecodeTruth=true 的帧产出 plan。都不认 ⇒ false（why=最后一帧原因，仅诊断）。</summary>
        static bool AtomComposerDecodeAnyFrame(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowEntryFrame frame, out AtomRowComposerPlan plan, out string why)
        {
            frame = null; plan = null; why = null;
            for (int i = 0; i < _atomRowEntryFrameOrder.Count; i++)
            {
                var f = _atomRowEntryFrameOrder[i];
                // 会话506 · 线 C：本函数只服务「战术正文」编译（TryCompileAtomRowComposerPlan / AtomRowComposerCompileForGate）。
                // 非战术正文帧（线 C 付费触发帧）不在此列：它们由真实付费触发入口调用，⛔ 不经 TryExecuteStructuredAtomTactic 误碰。
                if (!f.ParticipatesInTacticBodyCompile) continue;
                if (!f.IsEligible(card, tc)) continue;
                AtomRowComposerPlan p; string fw;
                if (!f.TryDecodeTruth(card, tc, out p, out fw) || p == null) { why = fw; continue; }
                frame = f; plan = p; return true;
            }
            return false;
        }

        static void AtomComposerFinalizePlan(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowEntryFrame frame, AtomRowComposerPlan p)
        {
            p.CardId = card.Id;
            p.Name = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
            p.Lane = AtomLaneRowComposer;
            p.Truth = tc;
            p.Frame = frame;
            p.FrameKey = frame.FrameKey;
        }

        /// <summary>真执行路径编译：truth 存在 → 入口帧解码 → 帧运行期投影。truth 不属任何帧静默 false；属某帧而投影不符记一次 Drift + false。零计数零状态零 RNG。</summary>
        static bool TryCompileAtomRowComposerPlan(CardDef card, out AtomRowComposerPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            AtomComposerEnsureKernel();
            AtomRowEntryFrame frame; AtomRowComposerPlan p; string why;
            if (!AtomComposerDecodeAnyFrame(card, tc, out frame, out p, out why) || p == null) return false;
            string rwhy = frame.RuntimeProjectionWhy(card, tc, p);
            if (rwhy != null) { AtomRowComposerNoteDrift(card.Id, rwhy); return false; }
            AtomComposerFinalizePlan(card, tc, frame, p);
            plan = p;
            return true;
        }

        /// <summary>既有 atom lane 是否优先于 v23：旧通用编译器命中（含 v4/v6/v7/v10/v13/v15…）或记录了旧运行期 Drift ⇒ 是。</summary>
        static bool AtomRowComposerOlderAtomLaneClaims(CardDef card)
        {
            if (card == null) return false;
            int d0 = _atomKit.DriftRejects;
            StructuredAtomPlan oldPlan;
            bool claimed = TryCompileStructuredAtomPlan(card, out oldPlan);
            return claimed || _atomKit.DriftRejects != d0;
        }

        /// <summary>ForTest 门用编译：与 TryExecuteStructuredAtomTactic 的分流顺序同口径——先 v18/v21 事实卡排除，再帧解码，再既有 atom lane 优先，最后帧运行期投影。</summary>
        static bool AtomRowComposerCompileForGate(CardDef card, out AtomRowComposerPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            if (AtomCostReduceIsFactCard(card) || AtomHealBuffIsFactCard(card)) return false;   // 调度里排在 v23 之前的事实专属分流
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            AtomComposerEnsureKernel();
            AtomRowEntryFrame frame; AtomRowComposerPlan p; string why;
            if (!AtomComposerDecodeAnyFrame(card, tc, out frame, out p, out why) || p == null) return false;
            if (AtomRowComposerOlderAtomLaneClaims(card)) return false;
            string rwhy = frame.RuntimeProjectionWhy(card, tc, p);
            if (rwhy != null) { AtomRowComposerNoteDrift(card.Id, rwhy); return false; }
            AtomComposerFinalizePlan(card, tc, frame, p);
            plan = p;
            return true;
        }

        // ── 执行（帧守卫 → 预解 → 付费闸 → 调度）──────────────────────────────────────────────────────────────
        /// <summary>v23 战术正文执行体实现（V23 外观转发到此）。false = 不归本 lane（调用方 return false 交回旧 ResolveOps 主路）；true = 已按 truth 行序整卡结算。</summary>
        static bool AtomComposerExecuteTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            AtomRowComposerPlan plan;
            if (!TryCompileAtomRowComposerPlan(card, out plan) || plan == null || plan.Lane != AtomLaneRowComposer || plan.Frame == null) return false;   // 漂移已记 Drift；非形状静默 false
            var frame = plan.Frame;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            // ④ 执行前守卫（内置 trigger0_tactic = Synapse 让回旧复读路；计数与施加之前，零计数零状态）。
            if (!frame.PreExecutionGuard(req, plan)) return false;
            // ⑤ 执行前目标预解：默认按 truth 行序把所有行的收件人表解齐；任一行不被接受 ⇒ 整卡不认领零计数零状态（⛔ 不半执行）。
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) return false;
            // ⑥ 付费闸骨架（内置帧 no-op；线 C 付费帧可覆盖）。
            string denyWhy;
            if (!frame.TryPayGate(req, plan, out denyWhy)) return false;
            // ⑦ 执行调度：默认通用行执行器（runs++ → 逐行 handler.ExecuteRow → hits/declined/总结日志）。
            return frame.Dispatch(req, plan, resolved, out fired);
        }

        /// <summary>默认执行前目标预解：按 truth 行序逐行调 step.TargetAdapter.Resolve；只有 adapter.AcceptsTargetStatus(status) 接受（默认 Ok/Empty）才继续。
        /// 失败日志与 v23 逐字一致（ResolveUnitTargets 状态=…）。非单位行不调 ResolveUnitTargets（适配器自定，通常直接 Ok 空表）。</summary>
        internal static bool AtomComposerPreResolveTargetsByRow(AtomRowExecutionRequest req, AtomRowComposerPlan plan, out List<UnitState>[] resolved)
        {
            resolved = null;
            if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
            var ctx = req.Ctx;
            int n = plan.Steps.Count;
            var table = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.TargetAdapter == null) return false;
                var rc = new AtomRowTargetResolveContext
                {
                    Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Chosen = req.Chosen, Binding = plan.Binding,
                    Role = st.Handler != null ? st.Handler.TargetRole : TargetPayloadRole.Buff, CommitRandom = true, Resolved = table,
                };
                AtomRowTargetResolution res = st.TargetAdapter.Resolve(rc);
                if (res == null || !st.TargetAdapter.AcceptsTargetStatus(res.Status))
                {
                    ctx.Log("原子引擎[" + AtomRowComposerName + "]·" + plan.CardId + "·step" + i + "：ResolveUnitTargets 状态=" + (res == null ? "null" : res.Status.ToString()) + "（" + (res == null ? "?" : ((res.Error ?? "") + " " + (res.Detail ?? ""))) + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                table[i] = res.Targets ?? new List<UnitState>();
            }
            resolved = table;
            return true;
        }

        /// <summary>默认执行调度（通用行执行器）：目标表全确定后才记账，并按 truth 行序逐行调用 row.Handler.ExecuteRow。计数/日志/令牌口径逐字同 v23。</summary>
        internal static bool AtomComposerDispatchRows(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
        {
            fired = 0;
            if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
            var ctx = req.Ctx;
            int n = plan.Steps.Count;
            // M1-02：唯一执行上下文——runs+1 与 castToken 由内核台账统一分配（通道 kernel.v23，历史前缀 atomv23 逐字不变）。
            var run = AtomExecLedger.BeginRun(AtomExecChannels.Kernel, plan.CardId);
            string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
            string byRoot = "原子引擎[" + AtomRowComposerName + "]·" + plan.CardId;
            // 每次施放一个新来源令牌（同 v7/v21 口径：仅作 TsbApplyAddStats 的 Src 标签；不新造到期器/存储）。
            string castToken = run.CastToken;
            int totalHits = 0;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.Handler == null) return false;   // 编译期已绑定；到不了
                var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                string atomKind = run.Step(AtomExecAtomKindOf(st));
                string by = byRoot + "·step" + i;
                var ec = new AtomRowExecuteContext
                {
                    Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                    SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                };
                int stepHits = st.Handler.ExecuteRow(ec);
                run.StepDone(atomKind, stepHits);
                totalHits += stepHits;
            }
            fired = totalHits;
            run.Finish(totalHits);
            ctx.Log(byRoot + "·tactic：v23 通用行序列组合结算完成 " + n + " 步（按 truth 行序逐行调用原子；fired=" + fired + " " + AtomRowComposerCountersText() + "）；计数[" + AtomRowComposerCountersText() + "]");
            return true;
        }

        // ── 内核计数 = 台账通道 kernel.v23 的只读兼容投影（M1-02：不再有静态计数字段；旧 9 个 ForTest 名字/口径/Reset 原样）──────────
        //   扩展槽：healCalls / healActual / statHits / traitHits（BuiltinAtoms 逐步累加，见 StructuredAbility_AtomComposer_BuiltinAtoms.cs）。
        internal const string AtomExecKernelExtraHealCalls = "healCalls";
        internal const string AtomExecKernelExtraHealActual = "healActual";
        internal const string AtomExecKernelExtraStatHits = "statHits";
        internal const string AtomExecKernelExtraTraitHits = "traitHits";

        internal static AtomExecChannel AtomExecKernel { get { return AtomExecLedger.Kernel; } }

        /// <summary>一步的原子名：优先 row.Kind（编译期绑定 handler 时写入），否则 handler.Kind；都没写时用 "?"。</summary>
        internal static string AtomExecAtomKindOf(AtomRowComposerRowPlan st)
        {
            if (st == null) return "?";
            if (!string.IsNullOrEmpty(st.Kind)) return st.Kind;
            if (st.Handler != null && !string.IsNullOrEmpty(st.Handler.Kind)) return st.Handler.Kind;
            return "?";
        }

        public static int StructuredAtomRowComposerRunsForTest { get { return AtomExecKernel.Runs; } }
        public static int StructuredAtomRowComposerStepsForTest { get { return AtomExecKernel.Steps; } }
        public static int StructuredAtomRowComposerHitsForTest { get { return AtomExecKernel.Hits; } }
        public static int StructuredAtomRowComposerDeclinedForTest { get { return AtomExecKernel.Declined; } }
        public static int StructuredAtomRowComposerDriftForTest { get { return AtomExecKernel.Drift; } }
        public static int StructuredAtomRowComposerHealsForTest { get { return AtomExecKernel.Extra(AtomExecKernelExtraHealCalls); } }
        public static int StructuredAtomRowComposerHealActualForTest { get { return AtomExecKernel.Extra(AtomExecKernelExtraHealActual); } }
        public static int StructuredAtomRowComposerStatHitsForTest { get { return AtomExecKernel.Extra(AtomExecKernelExtraStatHits); } }
        public static int StructuredAtomRowComposerTraitHitsForTest { get { return AtomExecKernel.Extra(AtomExecKernelExtraTraitHits); } }
        public static void ResetStructuredAtomRowComposerForTest()
        {
            // 内核自有通道（kernel.v23：runs/steps/hits/declined/drift/castSeq + 扩展槽 + 去重集 + 逐原子表）归零。
            AtomExecLedger.Reset(AtomExecChannels.Kernel);
            // M1-01：不再写死 17 项归零——遍历只读描述符表，调用每个模块的重置委托（Reset=null 的模块不持有需归零的计数）。
            var manifest = _atomRegistryManifest;
            for (int i = 0; i < manifest.Length; i++)
            {
                var d = manifest[i];
                if (d != null && d.Reset != null) d.Reset();
            }
        }
        static string AtomRowComposerCountersText()
        {
            var ch = AtomExecKernel;
            return "runs=" + ch.Runs + " steps=" + ch.Steps + " hits=" + ch.Hits + " declined=" + ch.Declined + " drift=" + ch.Drift
                + " heals=" + ch.Extra(AtomExecKernelExtraHealCalls) + " healActual=" + ch.Extra(AtomExecKernelExtraHealActual) + " statHits=" + ch.Extra(AtomExecKernelExtraStatHits) + " traitHits=" + ch.Extra(AtomExecKernelExtraTraitHits);
        }
        /// <summary>整卡拒认记账：同卡同因只记一次 Drift（重复编译失败不重复累加），并只出一次 Warning。</summary>
        static void AtomRowComposerNoteDrift(string cardId, string why)
        {
            if (!AtomExecKernel.NoteDrift(cardId, why)) return;
            UnityEngine.Debug.LogWarning("[B520ATOMROWC] 原子引擎 v23 " + AtomLaneRowComposer + " 「" + (cardId ?? "?") + "」拒认（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps、不掷随机、不改状态）。");
        }

        // ── 只读 ForTest（仅供断言/诊断；⛔ 生产侧别调）──────────────────────────────────────────────────────────
        /// <summary>只读审计快照（DATA 断言用；不参与执行）。字段与 v23 完全一致。</summary>
        public sealed class AtomRowComposerSnapshot
        {
            public string CardId, Name, Lane;
            public int CardType, Keyword, Targeted, MaxTargets, HasActiveAbility, HasAlternativeAbility;
            public string TraitsCanon, AbilityCanon;
            public string[] LogicCanons;
            public string[] StepKinds, StepLogicCanons;
            public int[] StepCa, StepAmount, StepMelee, StepRanged, StepArmour, StepHealth, StepTraits, StepTraitValues, StepExpiry;
            public int[] StepDormantBuffType, StepDormantBuffTrait, StepDormantBuffTraitValue, StepDormantBuffMelee, StepDormantBuffRanged, StepDormantBuffArmour, StepDormantBuffHealth, StepDormantBuffExpiry, StepDormantHeal;
        }

        static AtomRowComposerSnapshot AtomRowComposerSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new AtomRowComposerSnapshot
            {
                CardId = p.CardId, Name = p.Name, Lane = p.Lane,
                CardType = tc.cardType, Keyword = tc.keyword, Targeted = tc.targeted, MaxTargets = tc.maxTargets, HasActiveAbility = tc.hasActiveAbility, HasAlternativeAbility = tc.hasAlternativeAbility,
                TraitsCanon = AtomCodex145TruthTraitsCanon(tc), AbilityCanon = tc.abilities != null && tc.abilities.Length > 0 ? GtCanonAbility(tc.abilities[0]) : null,
                LogicCanons = new string[n], StepKinds = new string[n], StepLogicCanons = new string[n], StepCa = new int[n], StepAmount = new int[n],
                StepMelee = new int[n], StepRanged = new int[n], StepArmour = new int[n], StepHealth = new int[n],
                StepTraits = new int[n], StepTraitValues = new int[n], StepExpiry = new int[n],
                StepDormantBuffType = new int[n], StepDormantBuffTrait = new int[n], StepDormantBuffTraitValue = new int[n], StepDormantBuffMelee = new int[n], StepDormantBuffRanged = new int[n],
                StepDormantBuffArmour = new int[n], StepDormantBuffHealth = new int[n], StepDormantBuffExpiry = new int[n], StepDormantHeal = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                var d = st.Dormant ?? new AtomRowDormantResidue();
                s.StepKinds[i] = st.Kind; s.StepLogicCanons[i] = GtCanonLogic(st.Logic) ?? ""; s.LogicCanons[i] = s.StepLogicCanons[i];
                s.StepCa[i] = st.Ca;
                // 内置三原子载荷列（其余原子在快照里只体现 StepKinds/StepCa；旧快照数值列默认 0）
                var hp = st.Payload as AtomHealPayload;
                if (hp != null) { s.StepAmount[i] = hp.Amount; }
                var ap = st.Payload as AtomAddStatsPayload;
                if (ap != null) { s.StepMelee[i] = ap.Melee; s.StepRanged[i] = ap.Ranged; s.StepArmour[i] = ap.Armour; s.StepHealth[i] = ap.Health; s.StepExpiry[i] = ap.Expiry; }
                var tp = st.Payload as AtomAddTraitPayload;
                if (tp != null) { s.StepTraits[i] = tp.TraitNumber; s.StepTraitValues[i] = tp.TraitValue; s.StepExpiry[i] = tp.Expiry; }
                s.StepDormantBuffType[i] = d.BuffType; s.StepDormantBuffTrait[i] = d.BuffTrait; s.StepDormantBuffTraitValue[i] = d.BuffTraitValue;
                s.StepDormantBuffMelee[i] = d.BuffMelee; s.StepDormantBuffRanged[i] = d.BuffRanged; s.StepDormantBuffArmour[i] = d.BuffArmour; s.StepDormantBuffHealth[i] = d.BuffHealth;
                s.StepDormantBuffExpiry[i] = d.BuffExpiry; s.StepDormantHeal[i] = d.HealAmount;
            }
            return s;
        }

        /// <summary>ForTest 只读门实现：该 CardDef 是否由通用行序列组合执行器认领（任一口径的帧解码通过 + 既有 atom lane 未优先认领 + 运行期投影全符）。不计数 runs/steps/hits；属形状而投影漂移时记一次 Drift。</summary>
        static bool AtomComposerOwnsTacticForGate(CardDef card)
        {
            AtomRowComposerPlan plan;
            return AtomRowComposerCompileForGate(card, out plan) && plan != null && plan.Lane == AtomLaneRowComposer;
        }

        /// <summary>ForTest 只读审计快照实现：仅当该卡由本 lane 认领返回 1 条，否则空数组。</summary>
        static AtomRowComposerSnapshot[] AtomComposerSnapshotArrayForGate(CardDef card)
        {
            AtomRowComposerPlan p;
            if (!AtomRowComposerCompileForGate(card, out p) || p == null || p.Lane != AtomLaneRowComposer) return new AtomRowComposerSnapshot[0];
            return new[] { AtomRowComposerSnapshotOf(p) };
        }
    }
}
