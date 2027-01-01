// RuleCore.TargetContracts.cs — 会话498 · 目标合同 P0（只读投影）+ P1（TargetResolver v1 只读库；零行为变化）
//
// ── 这是什么（只读合同的数据类型 + 入口；不是新执行器）───────────────────────────────────────────────
//   设计来源 = `_tmp_view/s497_rules/contracts/REPORT.md` 与 `interfaces_draft.cs.txt` 的三层共用合同：
//     A. PickGate      —— 这一次手牌打出 / 主动能力要不要玩家点？合法可点是哪些 UnitState？
//     B. TargetResolver —— 一条被 ca 真读的 UnitState 收件人行，收件人有序表是什么？
//     C. CaScopeAdapter —— (ca, 读块角色) 是在选 RawCard / 手牌 / 牌库，还是棋盘收件人？（P0 只做分诊）
//   P0 口径：**只读投影 + 纯查询**。新 API 在产品和旧 owner 的运行时路径上**零调用点**，只有 Editor 断言
//   `B504_TargetContracts_Assert` 调用；旧 `TacticPickTarget/TacticPickSide/TryGetAtomTacticTruthPick`
//   （StructuredAbility_AtomTruthPick.cs）与 Wave3 / Atom 各 lane **一个字都没改**，仍是 Legacy/B500 兼容口。
//
// ── 原版证据（本次真正用于实现的；第一权威 `d:/2/tools/decomp_full/`）──────────────────────────────
//   [V1] `BattleManager__IsValidSpellTarget.c`：候选先过 `CardScript.IsInPlay`；`get_targeted(spell) != 0` 才进筛选；
//        异侧候选带 stealth(0x46) / isCurrentlyWarded / isCurrentlyCamouflaged ⇒ 拒；再调卡级 `RawCardScript.IsValidTarget`。
//   [V2] `RawCardScript__IsValidTarget.c`：`cardTargetCriteria(+0x280) == null` ⇒ LogError（不是「无需点选」）；
//        `CardScript.IsInPlay(target)` 必须为真；异侧 ward/camouflage(cardType==0x14 Tactic)/stealth ⇒ 拒；
//        最后 `FilterMethods.CheckIfMeetsCriteria(thisCard, targetCard, targetCard, criteria, 0)`。⇒ 谓词 = 我方
//        `TargetCriteriaEval.Matches`（含三值 null）；卡级条件行（role=cardtarget, cond/ex）与 36 格是同一份 criteria，
//        故新门必须把 `CardDef.Conditions` 里那条 `cardtarget` 行一起带给 Matches（否则「已受伤」等门静默放宽）。
//        ⇒ 手牌路的结构闸同样要带出：候选须在 play；**仅异侧**候选被 stealth / isCurrentlyWarded 挡，且只有来源卡非单位
//        （`card.IsUnit == false`，如战术/防御；原版 `cardType == 0x14` 才看 camouflage）才再被 camouflaged 挡。同侧带这些
//        关键字的友军照常可点（本方 buff 自己潜行/护盾单位合法）。`PickGateSpec.CasterIsTacticLike` = `!card.IsUnit`，由投影写入。
//   [V3] `RawCardScript__GetValidTargets.c`：遍历 `bm+0x470` 的 unitsInPlay 追加序逐候选调 IsValidTarget 并收集。
//        我方等价 = 双方棋盘全部在场单位按 `UnitState.PlayOrder` 升序（-1 排末尾，稳定）= `StableSortByPlayOrder`。
//        ⚠️ 旧正文 `PlayTargetPool` 的底池是棋盘格号序；新 truth gate 用原版 unitsInPlay 序。只有 `asIfOnBoard` 预览单位
//        （未上棋盘、无 PlayOrder）按「落位后追加」排在末尾，并对它自己传 `sideOverride=operatorSeat`（落地必在出牌方）。
//   [V4] `BattleManager__IsValidActiveAbilityTarget.c`：候选 IsInPlay；异侧 stealth / warded ⇒ 拒；不分侧 summonRift(0x2da) ⇒ 拒；
//        再 `CardScript.IsValidActiveAbilityTarget`。`RawCardScript__IsValidActiveAbilityTarget.c`：异侧且
//        tainted(0xa0) ∧ !HasVanguardTrait ∧ 载体 cardType==10 Hero ⇒ 拒；候选 IsInPlay；最后同一 `CheckIfMeetsCriteria`
//        （criteria = ActiveAbility+0x38 = 我方 `CardDef.ActiveAbilityPickCriteriaFor(-1)`）。
//        ⇒ 新 EvaluatePickGate 的主动路逐条复刻这些结构闸（按原版 `HasCurrentTrait` 语义；与既有 `CanUseAbilityTarget` 的差别是该旧 helper
//        用 `u.Has` 只读运行期 keywords 字典；新合同读「当前 trait」含卡面 cardTraits，不修改旧 helper）。
//   [V5] `AbilityLogic__GetTargets.c:184-191`（iVar6==0x14 self）：`List.Add(thisCard)` 直接返回，不筛不裁。
//   [V6] `AbilityLogic__GetTargets.c:193-207`（iVar6==0x1e target 或 0xdc=220 targetCountTraits）：`chosen != null`
//        ⇒ `List.Add(chosen)` 直接返回；chosen==null ⇒ 不添加、空表返回。附带筛选/上限一概不看。（报告 §二 I4）
//   [V7] `CardDef.cs:9474-9497` / `gen_cards_engine.py`：`cardTargetCriteriaSet` 只装 36 格；`conditionsFilter/excludeCondition`
//        被拆进 `unitConditions`（cardtarget 行 ab=-3 lg=-1）⇒ `TryGetCardPickGate` 同时读 `TryGetCondition(-3,-1,"cardtarget")`。
//        `CardDef.cs:2975-3009`：主动门 = `activeAbilityPickCriteria[{ab:-1}]` + `unitConditions` 的 `{ab:-1,lg:-1,role:"target"}`。
//
// ── 未证 / 故意收窄（详见 _tmp_view/s498_agents/contracts_p0/REPORT.md）───────────────────────────────
//   · TryGetActiveAbilityPickGate：替代能力（alternativeAbility / ab=-2）运行期没有 targeted/pickCriteria 投影 ⇒ 一律 false；
//     只有 activeAbility（ab=-1）可用。P0 不对替代分支猜数据。
//   · EvaluatePickGate：手牌路只开放 card-level `ta=10`（运行期 246+3 张 targeted=1 全是 ta10）；主动路开放 ta10（需点选）与
//     ta20（AutoSelf）。其余 ta / 缺失 criteria / Matches 三值 null / 条件列未知 ⇒ Unsupported，绝不降级为 NoPickNeeded。
//     `targeted=0` 是唯一的「无需点选」正面信号（即使卡上带休眠 criteria，如 DA60 / AM2 / SOR36）。
//     ta10 的 PickGate **不读** maxTargets / 行级 ta90/ta110（I2/I4）：返回「通过整条卡级/主动门」的全部候选，不裁剪、不掷骰。
//   · ResolveUnitTargets：P0 只开放直接返回档 ta30（= targetCard）/ ta220（与 ta30 同一原版分支）/ ta20（= thisCard）。
//     **P1（会话498续 · W2 底座）扩为通用只读 TargetResolver v1**：另开放 ta10 / ta90 / ta110 / ta120 / ta240 与
//     maxTargets 裁剪（随机档 CommitRandom=false→NeedsRandomCommit 零 RNG；true→ctx.GetRandomInt 无放回 k 次；
//     method1/6/7 确定性稳定排序零 RNG；2/3/5 等未开）。ta0（any/缺省夹带字段）/ta140/ta150/ta180/ta230 等仍未开。
//     P1 仍未接任何产品消费者；atom kit 0；零 Debug.Log/ctx.Log；零棋盘/手牌/事件写；唯一可观察副作用 = CommitRandom=true
//     且随机裁剪真发生时推进既有 ctx 随机表游标（原版 GetTargets.c:1252-1273 同位置）。P0 的 B504 253 条保持全绿。
//   · ResolveCaCardPool：P0 **全部返回 Unsupported**（P3 才实现各 adapter）；本文件只保证 `ClassifyCaScope` 分诊正确、机读。
//   · 所有入口零 `Debug.Log`、零 RNG、零棋盘/手牌/事件写、零 atom 编译/Drift/kit 计数。不建任何静态可变缓存。
//
// 写手：会话498 执行子代理（contracts_p0）。白名单：本文件 + Editor/B504_TargetContracts_Assert.cs + ownerprobe.csproj 一行。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    // ─────────────────────────────────────────────────────────────────────────────
    //  A. PickGate
    // ─────────────────────────────────────────────────────────────────────────────
    public enum PickChannel { HandCardPlay, ActiveAbility, AlternativeAbility }
    public enum PickAuthority { TruthCardGate, TruthActiveGate, LegacyTextGate, Unsupported }

    public enum PickDecision
    {
        NoPickNeeded,       // targeted=0：休眠 criteria / 正文规格不得把它重新变成点选
        AutoSelf,           // 主动 targeted=1 且门 ta20：原版自己指向载体，不弹点选
        PlayerMustPick,     // 操作者必须从 Candidates 选恰一个
        IllegalNoCandidate, // 声明要点选但当前没有合法候选（手牌：原版 NoTargetAvailable）
        Unsupported         // 门数据缺失 / 语义未开放 / 谓词判不了；出声，绝不降级为 NoPickNeeded 或随机
    }

    /// <summary>静态门规格：只由 CardDef 运行期已有字段投影；查询不修改它。</summary>
    public sealed class PickGateSpec
    {
        public PickChannel Channel;
        public PickAuthority Authority;
        /// <summary>运行期 `CardDef.Targeted` / `CardDef.ActiveAbilityTargeted` 原值（0/1；-1/其它 = 未知，Evaluate⇒Unsupported）。</summary>
        public int TargetedFlag;
        /// <summary>36 格 criteria 是否真的拿到了（targeted=0 时可为 true 但 Evaluate 不看；targeted=1 时缺=Unsupported）。</summary>
        public bool HasCriteria;
        /// <summary>手牌：`CardTargetCriteria`（engine `cardTargetCriteriaSet`）；主动：`activeAbilityPickCriteria[-1]` 的 criteria。只读引用。</summary>
        public CardDef.CountSetSpec Criteria;
        /// <summary>手牌：`unitConditions` 的 `{ab:-3,lg:-1,role:"cardtarget"}` 行；主动：`{ab:-1,lg:-1,role:"target"}` 行。null=该格无条件。</summary>
        public CardDef.ConditionSpec GateCond;
        /// <summary>true = unitConditions 列没落（旧表/夹具）且没有行 ⇒ 条件是否为空未知，Evaluate⇒Unsupported。</summary>
        public bool ConditionColumnUnknown;
        /// <summary>主动门对象键：-1=activeAbility；手牌卡级门恒 0（无对象）。</summary>
        public int AbilityObject;
        /// <summary>手牌：来源卡是否「非单位」（`!CardDef.IsUnit`；战术/防御等，原版 camouflage 异侧闸只在来源 cardType==0x14 时生效）。
        /// 主动门恒 false（主动能力载体是在场单位，没有战术 camouflage 闸）。</summary>
        public bool CasterIsTacticLike;
        public string SourceCardId;
        /// <summary>数据来源标注，如 "cards_engine.cardTargetCriteriaSet" / "cards_engine.activeAbilityPickCriteria[-1]"。</summary>
        public string Provenance;
        /// <summary>Legacy 合成规格标记位；Truth 门恒 null。</summary>
        public string RawMarker;
    }

    public sealed class PickGateResult
    {
        public PickDecision Decision;
        public int OperatorSeat;
        public int CasterSeat;
        /// <summary>仅 PlayerMustPick 时非空（有序，按原版 unitsInPlay 序；asIfOnBoard 预览单位在末尾）；其它决策恒为空表。</summary>
        public IReadOnlyList<UnitState> Candidates;
        /// <summary>失败/拒绝的稳定短码；成功（NoPickNeeded/AutoSelf/PlayerMustPick）为 null。</summary>
        public string Error;
        /// <summary>诊断补充（如 Matches 的三值 gap 文本）；不属于稳定码。</summary>
        public string Detail;
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  B. TargetResolver
    // ─────────────────────────────────────────────────────────────────────────────
    public enum TargetStatus { Ok, Empty, NeedsRandomCommit, NeedsChoice, Unsupported, Indeterminate, InvalidRequest }
    public enum TargetPayloadRole { Buff, Damage, Heal, Stun, Destroy, Move, Reinforce, Other }

    public sealed class UnitTargetRequest
    {
        public BattleContext Ctx;
        /// <summary>thisCard 所属方（原版 GetTargets 的 thisCard.isPlayer 基准），0/1。</summary>
        public int CasterSeat;
        /// <summary>手牌战术可为 null；触发载体/主动能力为实际 UnitState（ta20 self 的返回值）。</summary>
        public UnitState ThisCard;
        public UnitState ActingCard;
        public CardAbilitiesTruth.AbilityDto Ability;
        public int AbilityIndex;
        public int LogicIndex;
        /// <summary>truth `logic[].targetCriteria`（Dto）；null = 缺省（不是自动全体）。</summary>
        public CardAbilitiesTruth.CriteriaDto CriteriaRow;
        public TargetPayloadRole Role;
        /// <summary>玩家点定/触发传入；ta30 的唯一输入，不在这里重新判 PickGate。</summary>
        public UnitState Chosen;
        public int ChosenSlot;
        /// <summary>只读快照（可为手牌实例）；P0 开放档不消费。</summary>
        public IReadOnlyList<CardRef> PreviousAbilityTargets;
        /// <summary>false=查询/预览：需要随机裁剪时只回 NeedsRandomCommit + PreCutCandidates，零 RNG 消耗。
        /// true=真实结算：随机裁剪才调用 ctx.GetRandomInt 无放回取 k 次。确定性排序 / 直接返回 / 不超限均不掷骰。</summary>
        public bool CommitRandom;
    }

    public sealed class UnitTargetResolution
    {
        public TargetStatus Status;
        /// <summary>Ok/Empty 时有效（非 null）；其它状态为空表。Ok 为最终有序目标表；Empty=空表。</summary>
        public IReadOnlyList<UnitState> Ordered;
        /// <summary>仅 NeedsRandomCommit：随机裁剪前的完整已筛池（有序快照）；其它状态 null。</summary>
        public IReadOnlyList<UnitState> PreCutCandidates;
        /// <summary>commit 后实际调用 ctx.GetRandomInt 的次数（= 无放回抽取次数 k）；其它状态 0。</summary>
        public int RandomDraws;
        /// <summary>P1 仍未消费 previous targets（ta140/150 Unsupported）⇒ 恒 null。</summary>
        public string PreviousSnapshotTag;
        /// <summary>Unsupported/Indeterminate/InvalidRequest 的稳定短码；Ok/Empty/NeedsRandomCommit 为 null。</summary>
        public string Error;
        /// <summary>诊断补充（三值谓词 gap 等）；不属于稳定码。</summary>
        public string Detail;
    }

    // ─────────────────────────────────────────────────────────────────────────────
    //  C. CaScopeAdapter（P0 只做分诊枚举 + 请求/结果壳）
    // ─────────────────────────────────────────────────────────────────────────────
    public enum CaScopeKind
    {
        Unsupported,        // 未分诊 / 未知 ca / ca30 的未定角色
        UnitBoard,          // 不是 CaScope：棋盘 UnitState 收件人，交 TargetResolver（ca10/12/13/15/20/30族/31/40/110/130/140/150/180/300/301）
        CardPool,           // RawCard 候选池：ca0/100/101/250/270/420/430/470/70/75/77/90；ca30 的 ta50/51/52/65 手牌/牌库向
        HandEffect,         // ca50：嵌套 handBuff.targetCriteria + 持续性手牌效果
        PlayerResource,     // ca60：玩家/资源旗标（manaBuff）
        ChoiceProducer,     // ta180 建选择集（P0 无 ca 直达映射；保留枚举位）
        ChoiceConsumer,     // ca360：施放 chooseResolution 已选 RawCard 的能力
        PredicateOnly,      // ca325：只拿 previous targets 做成员测试
        NoTargetRead,       // ca320：只排后续，本行不读 criteria
        PlaceholderTemplate,// 固定令牌/模板列表（P0 未单独映射；保留枚举位）
        TemplateForward     // ca260：把外层目标传给模板 trigger 作 this/acting（报告 F8；草案枚举外的追加值）
    }

    public enum RawZone { Hand, Deck, Cemetery, InPlayRaw, FullCollection, PreviousTargets, ChosenInSelection, ExplicitWhitelist }

    public sealed class CaScopeRequest
    {
        public BattleContext Ctx;
        public int OwnerSeat;
        public CardAbilitiesTruth.CardDto ThisCardTruth;
        public int AbilityIndex;
        public int LogicIndex;
        public int Ca;
        public CardAbilitiesTruth.CriteriaDto CriteriaRow;
        /// <summary>读块角色；ca30 用它区分手牌/牌库向（见 ClassifyCaScope 头注）。</summary>
        public string ReadBlockRole;
        public RawZone[] Zones;
        public bool SelectFromChooseResolution;
        public string[] ExplicitCardIds;
        public int MaxTargets;
        public int SelectMethod;
        public IReadOnlyList<CardRef> PreviousTargets;
        public bool CommitRandom;
    }

    public sealed class CaScopeResult
    {
        public TargetStatus Status;
        /// <summary>RawCard/CardInstance 引用；绝不输出 UnitState。P0 恒为空表。</summary>
        public IReadOnlyList<CardRef> Cards;
        public int RandomDraws;
        public bool ProducesChoiceSet;
        public string Error;
    }

    public static partial class RuleCore
    {
        static readonly UnitState[] TargetContractsEmptyUnits = new UnitState[0];
        static readonly CardRef[] TargetContractsEmptyRefs = new CardRef[0];

        // =====================================================================================
        //  A. PickGate —— 只读投影
        // =====================================================================================

        /// <summary>手牌卡级门投影（只读 CardDef 运行期字段；不编译 atom、不写缓存、不打日志）。
        /// 返回 true 的三种情形：① targeted=1 且 36 格 criteria 列已落（HasCriteria=true）；
        /// ② targeted=0（无需点选；criteria 可缺可带休眠值）；③ targeted=0 且只落了条件行 —— 同 ②。
        /// 返回 false：card==null；targeted 不是 0/1（-1 未知 / 其它）；targeted=1 但 criteria 列缺失（旧表/夹具）。</summary>
        public static bool TryGetCardPickGate(CardDef card, out PickGateSpec gate)
        {
            gate = null;
            if (card == null) return false;
            int targeted = card.Targeted;
            if (targeted != 0 && targeted != 1) return false;
            bool versioned = card.CardTargetCriteriaVersioned && card.CardTargetCriteria != null;
            if (targeted == 1 && !versioned) return false;      // 声明要点选却没门数据 ⇒ 缺失，不是「不用选」

            var spec = new PickGateSpec
            {
                Channel = PickChannel.HandCardPlay,
                Authority = PickAuthority.TruthCardGate,
                TargetedFlag = targeted,
                HasCriteria = versioned,
                Criteria = versioned ? card.CardTargetCriteria : null,
                AbilityObject = 0,
                CasterIsTacticLike = !card.IsUnit,
                SourceCardId = card.Id,
                Provenance = "cards_engine.cardTargetCriteriaSet",
                RawMarker = null,
            };
            CardDef.ConditionSpec cond;
            if (card.TryGetCondition(-3, -1, "cardtarget", out cond) && cond != null)
            {
                spec.GateCond = cond;
                spec.ConditionColumnUnknown = false;
            }
            else
            {
                spec.GateCond = null;
                spec.ConditionColumnUnknown = !card.ConditionsVersioned;
            }
            gate = spec;
            return true;
        }

        /// <summary>主动能力门投影（只读 CardDef 运行期 v35+ 字段）。
        /// 只开放 `abilityObject == CardDef.ActiveAbilityObject(-1) && !alternative`；替代能力 / 其它对象键一律 false（运行期未投影）。
        /// targeted=0 返回 true（NoPickNeeded；可带休眠 pickCriteria，如 AM2/SOR36）；targeted=1 需要 pickCriteria 列已落，
        /// 列缺失 ⇒ false；列已落但该卡无行（any）⇒ 返回 HasCriteria=false 的 gate，由 Evaluate 判 Unsupported（不猜 any）。</summary>
        public static bool TryGetActiveAbilityPickGate(CardDef card, int abilityObject, bool alternative, out PickGateSpec gate)
        {
            gate = null;
            if (card == null) return false;
            if (alternative) return false;                                    // 替代支运行期无 targeted / pickCriteria 投影
            if (abilityObject != CardDef.ActiveAbilityObject) return false;    // 只认 activeAbility(-1)；-2/其它不支持
            if (!card.ActiveAbilityCostKnown) return false;                   // 旧表 / 手写夹具：v35+ 四格未知
            int targeted = card.ActiveAbilityTargeted;
            if (targeted != 0 && targeted != 1) return false;                // -1 未知 / 其它

            var spec = new PickGateSpec
            {
                Channel = PickChannel.ActiveAbility,
                Authority = PickAuthority.TruthActiveGate,
                TargetedFlag = targeted,
                HasCriteria = false,
                Criteria = null,
                GateCond = null,
                ConditionColumnUnknown = false,
                AbilityObject = CardDef.ActiveAbilityObject,
                SourceCardId = card.Id,
                Provenance = "cards_engine.activeAbilityPickCriteria[-1]",
                RawMarker = null,
            };

            bool versioned = card.ActiveAbilityPickCriteriaVersioned;
            if (!versioned)
            {
                if (targeted == 1) return false;                              // 声明点选但列没落 ⇒ 缺失
                gate = spec;                                                  // targeted=0 不依赖 criteria
                return true;
            }
            string why;
            CardDef.CountSetSpec set = card.ActiveAbilityPickCriteriaFor(CardDef.ActiveAbilityObject, out why);
            if (why != null)
            {
                if (targeted == 1) return false;                              // 需要却读不出
                gate = spec;                                                  // targeted=0：休眠 criteria 读不出也不影响「不点选」
                return true;
            }
            if (set != null)
            {
                spec.HasCriteria = true;
                spec.Criteria = set;
                CardDef.ConditionSpec cond;
                if (card.TryGetCondition(CardDef.ActiveAbilityObject, -1, "target", out cond) && cond != null)
                {
                    spec.GateCond = cond;
                    spec.ConditionColumnUnknown = false;
                }
                else
                {
                    spec.GateCond = null;
                    spec.ConditionColumnUnknown = !card.ConditionsVersioned;
                }
            }
            // set == null && why == null：该列已落且此卡没有这一行（明确无 criteria）。targeted=0 ⇒ 无需点选；
            // targeted=1 ⇒ 返回 HasCriteria=false，Evaluate 判 Unsupported（P0 不把「无行」猜成任意目标）。
            gate = spec;
            return true;
        }

        static PickGateResult PickGateFail(int operatorSeat, int casterSeat, string code, string detail = null)
        {
            return new PickGateResult
            {
                Decision = PickDecision.Unsupported,
                OperatorSeat = operatorSeat,
                CasterSeat = casterSeat,
                Candidates = TargetContractsEmptyUnits,
                Error = code,
                Detail = detail,
            };
        }

        static bool TargetContractsContainsRef(List<UnitState> list, UnitState u)
        {
            if (list == null || u == null) return false;
            for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], u)) return true;
            return false;
        }

        /// <summary>原版 unitsInPlay 序（[V3]）的我方只读枚举：双方棋盘 → 去重 → PlayOrder 稳定升序（-1 末尾）。</summary>
        static List<UnitState> TargetContractsUnitsInPlayOrder(BattleContext ctx, bool requireAlive)
        {
            var pool = new List<UnitState>();
            if (ctx == null || ctx.Players == null) return pool;
            int nPlayers = ctx.Players.Length < 2 ? ctx.Players.Length : 2;
            for (int p = 0; p < nPlayers; p++)
            {
                var ps = ctx.Players[p];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null) continue;
                    if (requireAlive && !u.IsAlive) continue;
                    if (ctx.IsPendingDeath(u)) continue;          // waitingToDie ∉ IsInPlay ([V1][V2][V4])
                    if (TargetContractsContainsRef(pool, u)) continue;
                    pool.Add(u);
                }
            }
            StableSortByPlayOrder(pool, delegate(UnitState x) { return x.PlayOrder; });
            return pool;
        }

        /// <summary>原版 `EntityScript.get_isCurrentlyWarded`（`EntityScript__get_isCurrentlyWarded.c`）= HasCurrentTrait(140 ward) ∨ HasCurrentTrait(145 wardWb)。
        /// 新合同按原版走 `HasCurrentTrait`（含卡面 cardTraits 与运行期授予）；不是只读静态 keywords 字典。</summary>
        static bool TargetContractsWarded(UnitState u)
        {
            return u != null && (u.HasCurrentTrait(ConditionEval.Ward) || u.HasCurrentTrait(ConditionEval.WardWb));
        }

        /// <summary>原版 `EntityScript.HasVanguardTrait`（`EntityScript__HasVanguardTrait.c`）：带 stealth(0x46) ⇒ false；否则 HasCurrentTrait(0x3d4 vanguard)。</summary>
        static bool TargetContractsHasVanguardTrait(UnitState u)
        {
            if (u == null) return false;
            if (u.HasCurrentTrait(KeywordTable.Stealth)) return false;
            return u.HasCurrentTrait(KeywordTable.Vanguard);
        }

        /// <summary>原版主动能力对候选的结构闸（[V4]；按原版 `HasCurrentTrait` 语义；不写状态/不抛日志）。</summary>
        static bool TargetContractsActiveStructuralAllows(BattleContext ctx, int operatorSeat, UnitState casterUnit, UnitState candidate, int candidateOwner)
        {
            if (candidate == null) return false;
            if (ctx.IsPendingDeath(candidate)) return false;
            bool opposite = candidateOwner != operatorSeat;
            if (opposite && candidate.HasCurrentTrait(KeywordTable.Stealth)) return false;
            if (opposite && TargetContractsWarded(candidate)) return false;
            if (candidate.HasCurrentTrait(KeywordTable.SummonRift)) return false;
            if (opposite && candidate.HasCurrentTrait(ConditionEval.Tainted) && !TargetContractsHasVanguardTrait(candidate)
                && casterUnit.Card != null && casterUnit.Card.Type == "hero") return false;
            return true;
        }

        /// <summary>原版手牌卡级目标的结构闸（[V1][V2]）：候选已在场；只有**异侧**候选会被 stealth / isCurrentlyWarded 挡，
        /// camouflage 还要求来源是非单位卡（`!card.IsUnit`）。与旧正文 `PlayTargetPool/AddSide(stealthGate:true)` 同口径；纯读。</summary>
        static bool TargetContractsHandStructuralAllows(int operatorSeat, bool casterIsTacticLike, UnitState candidate, int candidateOwner)
        {
            if (candidate == null) return false;
            if (candidateOwner == operatorSeat) return true;               // 同侧：潜行/护盾/伪装都不挡
            if (candidate.HasCurrentTrait(KeywordTable.Stealth)) return false;
            if (casterIsTacticLike && candidate.HasCurrentTrait(ConditionEval.Camouflage)) return false;
            if (TargetContractsWarded(candidate)) return false;
            return true;
        }

        /// <summary>只读求值一条 PickGate（见文件头证据 [V1]–[V4] 与范围）。
        /// 语义：targeted=0 ⇒ NoPickNeeded；主动 ta20 ⇒ AutoSelf；其余开放档用唯一谓词 `TargetCriteriaEval.Matches`
        /// （36 格 + GateCond 一起）逐候选，任一候选 null ⇒ 整条 Unsupported（不部分保留）；空候选 ⇒ IllegalNoCandidate。
        /// 纯查询：零 RNG、零棋盘/手牌/事件写、零 Debug.Log、零 atom 计数。</summary>
        public static PickGateResult EvaluatePickGate(BattleContext ctx, PickGateSpec gate, int operatorSeat, UnitState casterUnit, UnitState asIfOnBoard = null)
        {
            if (gate == null) return PickGateFail(operatorSeat, operatorSeat, "gate_null");
            if (gate.Authority == PickAuthority.Unsupported) return PickGateFail(operatorSeat, operatorSeat, "authority_unsupported");
            if (gate.Channel == PickChannel.AlternativeAbility) return PickGateFail(operatorSeat, operatorSeat, "channel_alternative_not_supported");
            bool hand = gate.Channel == PickChannel.HandCardPlay;
            bool active = gate.Channel == PickChannel.ActiveAbility;
            if (!hand && !active) return PickGateFail(operatorSeat, operatorSeat, "channel_unknown");
            if (hand && gate.Authority != PickAuthority.TruthCardGate) return PickGateFail(operatorSeat, operatorSeat, "authority_channel_mismatch");
            if (active && gate.Authority != PickAuthority.TruthActiveGate) return PickGateFail(operatorSeat, operatorSeat, "authority_channel_mismatch");

            if (gate.TargetedFlag == 0)
            {
                return new PickGateResult
                {
                    Decision = PickDecision.NoPickNeeded,
                    OperatorSeat = operatorSeat,
                    CasterSeat = operatorSeat,
                    Candidates = TargetContractsEmptyUnits,
                    Error = null,
                    Detail = null,
                };
            }
            if (gate.TargetedFlag != 1) return PickGateFail(operatorSeat, operatorSeat, "targeted_flag_not_0_or_1");
            if (ctx == null) return PickGateFail(operatorSeat, operatorSeat, "ctx_null");
            if (operatorSeat != 0 && operatorSeat != 1) return PickGateFail(operatorSeat, operatorSeat, "operator_seat_invalid");
            if (ctx.Players == null || ctx.Players.Length < 2) return PickGateFail(operatorSeat, operatorSeat, "ctx_players_invalid");

            int casterSeat = operatorSeat;
            if (active)
            {
                if (casterUnit == null) return PickGateFail(operatorSeat, casterSeat, "active_caster_null");
                if (casterUnit.Card == null) return PickGateFail(operatorSeat, casterSeat, "active_caster_card_null");
                if (!string.IsNullOrEmpty(gate.SourceCardId) && !string.Equals(casterUnit.Card.Id, gate.SourceCardId, StringComparison.Ordinal))
                    return PickGateFail(operatorSeat, casterSeat, "active_caster_mismatch");
            }
            if (gate.ConditionColumnUnknown) return PickGateFail(operatorSeat, casterSeat, "cond_column_unknown");
            if (!gate.HasCriteria || gate.Criteria == null)
                return PickGateFail(operatorSeat, casterSeat, active ? "active_criteria_absent" : "criteria_missing");

            CardDef.CountSetSpec set = gate.Criteria;
            int ta = set.TargetsAffected;
            if (ta == CardDef.CountSetSpec.Unknown) return PickGateFail(operatorSeat, casterSeat, "criteria_ta_unknown");

            if (active)
            {
                if (ta == 20)
                {
                    // [V5] + 报告 I2/I4：主动 targeted=1 + 门 ta20 self → 指向载体自己，不弹点选。
                    return new PickGateResult
                    {
                        Decision = PickDecision.AutoSelf,
                        OperatorSeat = operatorSeat,
                        CasterSeat = casterSeat,
                        Candidates = TargetContractsEmptyUnits,
                        Error = null,
                        Detail = null,
                    };
                }
                if (ta != 10) return PickGateFail(operatorSeat, casterSeat, "active_ta_unsupported:" + ta);
            }
            else
            {
                // 手牌卡级门运行期 targeted=1 全是 ta10；其它 ta（含 ta20/30）未被 B504 证明为「点选门」形状，宁缺勿猜。
                if (ta != 10) return PickGateFail(operatorSeat, casterSeat, "hand_ta_unsupported:" + ta);
            }

            var got = new List<UnitState>();
            if (hand)
            {
                UnitState thisCard = asIfOnBoard != null ? asIfOnBoard : casterUnit;
                List<UnitState> pool = TargetContractsUnitsInPlayOrder(ctx, true);
                for (int i = 0; i < pool.Count; i++)
                {
                    var u = pool[i];
                    int candOwner = OwnerOf(ctx, u);
                    if (candOwner < 0) continue;
                    if (!TargetContractsHandStructuralAllows(operatorSeat, gate.CasterIsTacticLike, u, candOwner)) continue;
                    string gap;
                    bool? ok = TargetCriteriaEval.Matches(ctx, operatorSeat, set, u, gate.GateCond, thisCard, u, out gap, null, null);
                    if (ok == null) return PickGateFail(operatorSeat, casterSeat, "criteria_indeterminate", gap);
                    if (ok.Value) got.Add(u);
                }
                if (asIfOnBoard != null && asIfOnBoard.IsAlive && !ctx.IsPendingDeath(asIfOnBoard) && !TargetContractsContainsRef(pool, asIfOnBoard))
                {
                    // 原版落位后再算目标池 ([V3])：预览单位视作刚进场，排在 unitsInPlay 末尾；它不在池 ⇒ 侧由调用方给（落地必在出牌方 ⇒ 同侧）。
                    if (TargetContractsHandStructuralAllows(operatorSeat, gate.CasterIsTacticLike, asIfOnBoard, operatorSeat))
                    {
                        string gap;
                        bool? ok = TargetCriteriaEval.Matches(ctx, operatorSeat, set, asIfOnBoard, gate.GateCond, asIfOnBoard, asIfOnBoard, out gap, operatorSeat, null);
                        if (ok == null) return PickGateFail(operatorSeat, casterSeat, "criteria_indeterminate", gap);
                        if (ok.Value) got.Add(asIfOnBoard);
                    }
                }
            }
            else
            {
                List<UnitState> pool = TargetContractsUnitsInPlayOrder(ctx, false);
                for (int i = 0; i < pool.Count; i++)
                {
                    var u = pool[i];
                    int candOwner = OwnerOf(ctx, u);
                    if (candOwner < 0) continue;
                    if (!TargetContractsActiveStructuralAllows(ctx, operatorSeat, casterUnit, u, candOwner)) continue;
                    string gap;
                    bool? ok = TargetCriteriaEval.Matches(ctx, operatorSeat, set, u, gate.GateCond, casterUnit, u, out gap, candOwner, null);
                    if (ok == null) return PickGateFail(operatorSeat, casterSeat, "criteria_indeterminate", gap);
                    if (ok.Value) got.Add(u);
                }
            }

            if (got.Count == 0)
            {
                return new PickGateResult
                {
                    Decision = PickDecision.IllegalNoCandidate,
                    OperatorSeat = operatorSeat,
                    CasterSeat = casterSeat,
                    Candidates = TargetContractsEmptyUnits,
                    Error = "no_legal_candidate",
                    Detail = null,
                };
            }
            return new PickGateResult
            {
                Decision = PickDecision.PlayerMustPick,
                OperatorSeat = operatorSeat,
                CasterSeat = casterSeat,
                Candidates = got,
                Error = null,
                Detail = null,
            };
        }

        /// <summary>候选是否在 PlayerMustPick 结果的有序候选表里（按对象引用）；其它决策恒 false。</summary>
        public static bool IsLegalPickCandidate(PickGateResult gate, UnitState candidate)
        {
            if (gate == null || gate.Decision != PickDecision.PlayerMustPick || candidate == null || gate.Candidates == null) return false;
            for (int i = 0; i < gate.Candidates.Count; i++)
                if (ReferenceEquals(gate.Candidates[i], candidate)) return true;
            return false;
        }

        // =====================================================================================
        //  B. TargetResolver v1（P0 直接返回档 + P1 通用只读池/筛选/裁剪）
        // =====================================================================================
        //  P1 证据（原版第一权威 `d:/2/tools/decomp_full/`，clean 可读 C# 见 `out_il2csharp/Assembly-CSharp/AbilityLogic.cs`）：
        //   [T1] `AbilityLogic__GetTargets.c:972-990` ta10 allFiltered = `GetUnitsInPlayList(...)` 建在场池
        //        （includeHero/includeMinions/includeRemnants · friendly/enemy 旗）；随后 `:1081-1163` 公共 CheckIfMeetsCriteria。
        //        我方口径与既有 `ResolveStructuredDamageHealWave3Targets` ta10 逐形：双方棋盘存活单位 + 存活督军 → 稳定 PlayOrder 序 →
        //        逐候选 `TargetCriteriaEval.Matches`（唯一谓词）。friendly/enemy/include 旗由 Matches 的 ②/⑤/⑥ 步判。
        //   [T2] `:194-207` ta90 targetIfMeetsCriteria / `:747-759` = targetCard 非空先入池、不 return → 落公共 Matches；
        //        Matches ta90 先身份（候选==targetCard）再继续全套常规格；chosen null ⇒ 空池。既有 Atom v9 BL73/BL73/GOF98 同口径。
        //   [T3] `:1046-1060` ta110 adjacentToTargetIfMeetsCriteria = `GetAdjacentUnits(bm, targetCard)` 原序（不含锚点）→ 公共 Matches；
        //        分支只判 `targetCard(param_5) != null`，**不判锚点死活**（clean `AbilityLogic.cs` 同形：`if (targetCard != null) { pooledPossibleTargets =
        //        manager.GetAdjacentUnits(targetCard); }`）。`BattleManager__GetAdjacentUnits.c:5-18` 只按锚点 `+0x40` 所属方取该方 MinionManager；
        //        `MinionManager__GetAdjacentUnits.c:18-118` 在己方两条部队 List（`+0x60/+0x68`，含督军位）按引用定位锚点后取邻位，不读死活/残骸位
        //        ⇒ 锚点已死但仍是棋盘列表成员时原版照常取邻；锚点不在列表 ⇒ 空表。chosen==null ⇒ 空表（原版此处不回落 actingCard，见 [T7]）。
        //        邻居原表不先滤死活（`MobEvent300Rules.AdjacentUnits` 原序保留督军/残骸/将死者，过滤交 Matches）；结果按原表去重保序。
        //        历史：会话498–509 曾前置 `!Chosen.IsAlive ⇒ Empty`（比原版严，旧 B507/B515 钉过该旧口径）；会话510 按原版去掉该前置。
        //        既有 v9 `AtomTacticDamageRowsResolveAdjacent` 是另一份旧实现，不在本合同内，未改。
        //   [T4] `:721-737` ta120 friendlyHero：取 actingCard(param_4) 一侧 `GetHero(actingCard.isPlayer)` 单例直接返回，不筛不裁。
        //        ⚠️ 规则档案 A017 文字写 thisCard.isPlayer；Ghidra 与 clean 均为 actingCard.__field_isPlayer。本合同只实现原版代码口径：
        //        必须显式给 ActingCard；ActingCard==null ⇒ InvalidRequest（不拿 ThisCard 冒充 actingCard）。acting≠this 的实例未动态对拍。
        //   [T5] `:835-843` ta240 lowestHealth = `GetLowestHealthUnit(bm, flag2)` 单例直接返回，不筛不裁。flag2 = thisCard.isPlayer
        //        ? friendlyUnits!=0 : enemyUnits!=0；内部池 = 该侧存活/非残骸/非将死随从（不含 Tactic/Whispers）PlayOrder 序 + 起始 best=该侧督军，
        //        严格更低生命才换（并列先者胜）。沿用既有 `DhW3ResolveLowestHealth`（Wave3）逐句口径，不新造算法。
        //   [T6] `:1164-1371` 尾段：`checkMaxTargets && maxTargets>=1 && pool.Count>maxTargets` 才裁。`switch(targetSelectMethod)`：
        //        1 highestAttack = `OrderBy(isRemnant)`→`ThenByDescending(GetHighestAttackValue)`→Take N（clean 闭包 b__26_0/1）；
        //        6 lowestHealth = `OrderBy(CurrentIntrinsicHealth)`→Take N（b__26_2，稳定）；7 firstAdded = 取表头 N；
        //        default（0 / 4 等）= 循环 N 次 `idx=BattleManager.GetRandomInt(0,pool.Count)`→Add(pool[idx])→RemoveAt(idx)，无放回；
        //        2/3 依赖 `GetValueInPlay()`（b__26_3/b__26_4，未在 P1 复核值语义）；5 Ghidra 控制流含未命名 `uVar14`，且旧 RuleCore 注释与之有分歧
        //        ⇒ 按简报 2/3/5 等一律 Unsupported，不猜。`OrderBy` 为稳定排序 ⇒ 并列保持传入池序。
        //   [T7] actingCard 回落（`targetCard ?? actingCard`）的**精确作用域**（会话510 实读 Ghidra + clean，两版互证）：
        //        原版 `AbilityLogic.GetTargets(BattleManager manager, TargetCriteria criteria, CardScript thisCard, CardScript actingCard,
        //        CardScript targetCard, bool checkMaxTargets)` 的 `targetCard = actingCard` 只写在 ta180 `choiceResolution`（`0xb4`）分支**内部**：
        //        Ghidra `AbilityLogic__GetTargets.c:89` `if (iVar6 == 0xb4) { … }` 块内 `:156-158` `op_Equality(param_5,0)` ⇒ `param_5 = param_4`；
        //        clean `AbilityLogic.cs` 同处（choiceResolution 的 random-created 全集块）`targetCard == null ? actingCard : targetCard`，只用于
        //        `traitsFilter == mutation` 时逐 RawCard 调 `HasSingleUseMutation`。clean 的参数 `targetCard` 全程无重赋值，Ghidra 的 `param_5`
        //        重赋值只在 `0xb4` 分支体内生效 ⇒ **不是所有 ta 共用**。各 ta 读到 null targetCard 的原版行为：
        //          ta180 choiceResolution : 仅此档回落 actingCard（且只影响 mutation 过滤；池本身是 RawCard 全集，不是 UnitState 收件人）。
        //          ta30 target / ta220 targetCountTraits : `if (targetCard != null) Add(targetCard)`；null ⇒ 不追加（clean :3202-3222）。
        //          ta90 targetIfMeetsCriteria : `if (targetCard != null) Add(targetCard)`；null ⇒ 池保持空（Ghidra :747-758 / clean :3725-3731）。
        //          ta110 adjacentToTargetIfMeetsCriteria : `if (targetCard != null) pooled = GetAdjacentUnits(targetCard)`；null ⇒ 池空（:1046-1059）。
        //          ta20 self : Add(thisCard)，与 targetCard 无关；ta10 allFiltered : GetUnitsInPlayList 自动池，与 targetCard 无关。
        //          ta120 friendlyHero : 取 `actingCard.__field_isPlayer` 侧督军单例（clean :3708-3714；本 Resolver 要求显式 ActingCard）；与 targetCard 无关。
        //          ta240 lowestHealth : flag2 取 thisCard.isPlayer + 两侧旗；与 targetCard/actingCard 均无关。
        //        载体类型：原版三者皆 `CardScript`（含战术/法术等任意在场或打出的牌）；`UnitTargetRequest.ActingCard` 只有 `UnitState`（棋盘单位），
        //        无法无损表达「刚打出的战术牌本身」。因 ta90/ta110/ta30/ta120 都不消费 actingCard 回落，该类型缺口不影响这些档；
        //        ta180 在本 Resolver 仍未开放（非 UnitState 收件人，Unsupported `ta_not_opened_p0:180`），本会话不伪补。
        //        ⇒ 会话510 不把 ActingCard 接进 ta90/ta110 的 chosen 兜底（那会与原版相反）；只加机读作用域声明
        //        `TargetContractsActingCardFallbackApplies(int)` 供后续 ta180/CaScope 线使用。

        /// <summary>原版 `AbilityLogic.GetTargets` 的 `targetCard ?? actingCard` 回落是否适用于该 targetsAffected（证据 [T7]）。
        /// **只有 ta180 choiceResolution**（Ghidra `AbilityLogic__GetTargets.c:89` 分支块内 :156-158；clean `targetCard == null ? actingCard : targetCard`）；
        /// ta30/ta220/ta90/ta110/ta120/ta20/ta10/ta240 等一律 false —— null targetCard 就按 null 处理。纯只读常量判断，不读 ctx、不改分派。</summary>
        public static bool TargetContractsActingCardFallbackApplies(int targetsAffected)
        {
            return targetsAffected == 180;
        }

        static UnitTargetResolution TargetContractsTargetResult(TargetStatus status, IReadOnlyList<UnitState> ordered, string error, string detail = null)
        {
            return new UnitTargetResolution
            {
                Status = status,
                Ordered = ordered ?? TargetContractsEmptyUnits,
                PreCutCandidates = null,
                RandomDraws = 0,
                PreviousSnapshotTag = null,
                Error = error,
                Detail = detail,
            };
        }

        static UnitTargetResolution TargetContractsTargetFail(TargetStatus status, string error, string detail = null)
        {
            return TargetContractsTargetResult(status, TargetContractsEmptyUnits, error, detail ?? null);
        }

        /// <summary>最终非空表 ⇒ Ok；空表 ⇒ Empty（二者 Ordered 均非 null）。</summary>
        static UnitTargetResolution TargetContractsTargetList(List<UnitState> list)
        {
            if (list == null || list.Count == 0) return TargetContractsTargetResult(TargetStatus.Empty, TargetContractsEmptyUnits, null);
            return TargetContractsTargetResult(TargetStatus.Ok, list, null);
        }

        static UnitTargetResolution TargetContractsNeedsRandomCommit(List<UnitState> preCut)
        {
            return new UnitTargetResolution
            {
                Status = TargetStatus.NeedsRandomCommit,
                Ordered = TargetContractsEmptyUnits,
                PreCutCandidates = preCut != null ? new List<UnitState>(preCut) : TargetContractsEmptyUnits,
                RandomDraws = 0,
                PreviousSnapshotTag = null,
                Error = null,
                Detail = null,
            };
        }

        /// <summary>P1 公共筛选/随机档的形状闸（只读 truth CriteriaDto）。通过 ⇒ set/cond 可喂 Matches + 裁剪；否则返回稳定错误码。
        /// 不检查 targetsAffected（调用方分派）；不检查直接返回档（它们根本不进公共尾段）。</summary>
        static string TargetContractsFilteredShapeWhy(CardAbilitiesTruth.CriteriaDto tc, out CardDef.CountSetSpec set, out CardDef.ConditionSpec cond)
        {
            set = null; cond = null;
            if (tc == null) return "criteria_row_missing";
            if (tc.selectFromChooseResolution != 0) return "select_from_choose_resolution_not_supported";
            if (tc.excludeEnchantments != null && tc.excludeEnchantments.Length > 0) return "exclude_enchantments_not_mapped";
            int method = tc.targetSelectMethod;
            if (method != 0 && method != 1 && method != 4 && method != 6 && method != 7)
                return "target_select_method_unsupported:" + method;
            set = EnvActingCriteriaFromTruth(tc);
            if (set == null) return "criteria_map_failed";
            if (tc.conditionsFilter != 0 || tc.excludeCondition != 0)
                cond = new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = tc.conditionsFilter, Exclude = tc.excludeCondition != 0 };
            return null;
        }

        /// <summary>ta10 建池（与 Wave3 ta10 同形 [T1]）：按 owner 优先再对方枚举双方棋盘存活单位 + 存活督军（去重引用）→
        /// `StableSortByPlayOrder`（升序，-1 末尾，稳定）。不含任何 filters/裁剪。</summary>
        static List<UnitState> TargetContractsPoolTa10(BattleContext ctx, int owner)
        {
            var raw = new List<UnitState>(16);
            var seen = new List<UnitState>(16);
            int first = owner == 1 ? 1 : 0;
            int second = first == 0 ? 1 : 0;
            for (int pass = 0; pass < 2; pass++)
            {
                int si = pass == 0 ? first : second;
                var ps = ctx.Players[si];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || !u.IsAlive || seen.Contains(u)) continue;
                    seen.Add(u);
                    raw.Add(u);
                }
            }
            for (int pass = 0; pass < 2; pass++)
            {
                int si = pass == 0 ? first : second;
                var hw = WarlordOfSide(ctx, si);
                if (hw == null || !hw.IsAlive || seen.Contains(hw)) continue;
                seen.Add(hw);
                raw.Add(hw);
            }
            StableSortByPlayOrder(raw, delegate(UnitState u) { return u.PlayOrder; });
            return raw;
        }

        static List<UnitState> TargetContractsTakeFirst(List<UnitState> xs, int n)
        {
            int take = n < 0 ? 0 : (n > xs.Count ? xs.Count : n);
            var res = new List<UnitState>(take);
            for (int i = 0; i < take; i++) res.Add(xs[i]);
            return res;
        }

        /// <summary>公共尾段裁剪 [T6]。调用方保证 pool 是已完整筛选后的有序池（新建可变 List），且形状闸已放行 method∈{0,1,4,6,7}。
        /// 只有 cap=maxTargets≥1 且 pool.Count&gt;cap 才生效；0/4 随机档按 CommitRandom 分离；1/6/7 稳定排序零 RNG。</summary>
        static UnitTargetResolution TargetContractsApplyTrim(BattleContext ctx, List<UnitState> pool, CardAbilitiesTruth.CriteriaDto tc, bool commitRandom)
        {
            if (pool == null) pool = new List<UnitState>();
            int max = tc.maxTargets;
            if (max <= 0 || pool.Count <= max) return TargetContractsTargetList(pool);
            int method = tc.targetSelectMethod;
            if (method == 0 || method == 4)
            {
                // 原版 default 随机抽循环 [T6]：idx=GetRandomInt(0,当前池数)，取一个 Add 再 RemoveAt(idx)，循环 maxTargets 次（= 无放回 k）。
                if (!commitRandom) return TargetContractsNeedsRandomCommit(pool);
                var copy = new List<UnitState>(pool);
                var drawn = new List<UnitState>(max);
                for (int i = 0; i < max && copy.Count > 0; i++)
                {
                    int idx = ctx.GetRandomInt(0, copy.Count);
                    drawn.Add(copy[idx]);
                    copy.RemoveAt(idx);
                }
                return new UnitTargetResolution
                {
                    Status = TargetStatus.Ok,
                    Ordered = drawn,
                    PreCutCandidates = null,
                    RandomDraws = drawn.Count,
                    PreviousSnapshotTag = null,
                    Error = null,
                    Detail = null,
                };
            }
            if (method == 1)
            {
                // OrderBy(isRemnant: false<true) → ThenByDescending(max(CurrentMeleeAttack, CurrentRangeAttack)) → 稳定 → Take N。
                for (int i = 1; i < pool.Count; i++)
                {
                    UnitState x = pool[i];
                    int rx = (x != null && x.IsRemnant) ? 1 : 0;
                    int kx = DhW3HighestAttackKey(x);
                    int j = i - 1;
                    while (j >= 0)
                    {
                        UnitState y = pool[j];
                        int ry = (y != null && y.IsRemnant) ? 1 : 0;
                        int ky = DhW3HighestAttackKey(y);
                        bool yAfterX = ry > rx || (ry == rx && ky < kx);
                        if (!yAfterX) break;
                        pool[j + 1] = y;
                        j--;
                    }
                    pool[j + 1] = x;
                }
                return TargetContractsTargetList(TargetContractsTakeFirst(pool, max));
            }
            if (method == 6)
            {
                // OrderBy(CurrentIntrinsicHealth) 升序 → 稳定 → Take N（原版 b__26_2；null 视为 int.MaxValue 仅防御）。
                for (int i = 1; i < pool.Count; i++)
                {
                    UnitState x = pool[i];
                    int hx = x != null ? x.CurrentIntrinsicHealth : int.MaxValue;
                    int j = i - 1;
                    while (j >= 0)
                    {
                        UnitState y = pool[j];
                        int hy = y != null ? y.CurrentIntrinsicHealth : int.MaxValue;
                        if (hy <= hx) break;
                        pool[j + 1] = y;
                        j--;
                    }
                    pool[j + 1] = x;
                }
                return TargetContractsTargetList(TargetContractsTakeFirst(pool, max));
            }
            if (method == 7)
            {
                // firstAdded：取表头 N（原版复制下标 0..N-1，不排序不掷骰）。
                return TargetContractsTargetList(TargetContractsTakeFirst(pool, max));
            }
            return TargetContractsTargetFail(TargetStatus.Unsupported, "target_select_method_unsupported:" + method);
        }

        /// <summary>ta240 单例最低生命 [T5]：逐句沿用既有无状态口径（Wave3 `DhW3ResolveLowestHealth` 的通用请求版）。</summary>
        static UnitTargetResolution TargetContractsResolveLowestHealth(BattleContext ctx, UnitTargetRequest r, CardAbilitiesTruth.CriteriaDto tc)
        {
            // GetTargets: flag2 = thisCard.isPlayer ? friendlyUnits!=0 : enemyUnits!=0；flag2=true ⇒ 座位0（player），否则座位1（enemy）。
            bool isPlayerCard = r.CasterSeat == 0;
            bool flag2 = isPlayerCard ? (tc.friendlyUnits != 0) : (tc.enemyUnits != 0);
            int sideIdx = flag2 ? 0 : 1;
            var ps = ctx.Players[sideIdx];
            if (ps == null) return TargetContractsTargetFail(TargetStatus.Unsupported, "ta240_player_state_missing");
            var hero = WarlordOfSide(ctx, sideIdx);
            if (hero == null) return TargetContractsTargetFail(TargetStatus.Unsupported, "ta240_warlord_missing");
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
                        string ty = u.Card.Type ?? "";
                        if (string.Equals(ty, "tactic", StringComparison.OrdinalIgnoreCase) || string.Equals(ty, "whispers", StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    if (u.IsRemnant) continue;
                    if (!u.IsAlive || ctx.IsPendingDeath(u)) continue;
                    if (EnoughPendingDamageToDie(u)) continue;
                    cand.Add(u);
                }
            }
            StableSortByPlayOrder(cand, delegate(UnitState u) { return u.PlayOrder; });
            UnitState best = hero;
            int bestHp = hero.Health;
            for (int i = 0; i < cand.Count; i++)
            {
                var u = cand[i];
                if (u.Health < bestHp) { best = u; bestHp = u.Health; }
            }
            if (best == null) return TargetContractsTargetResult(TargetStatus.Empty, TargetContractsEmptyUnits, null);
            return TargetContractsTargetResult(TargetStatus.Ok, new UnitState[] { best }, null);
        }

        static int TargetContractsSeatOf(BattleContext ctx, UnitState u)
        {
            if (u == null) return -1;
            int s = OwnerOf(ctx, u);
            if (s >= 0) return s;
            if (u.OwnerSeat == 0 || u.OwnerSeat == 1) return u.OwnerSeat;
            return -1;
        }

        /// <summary>只读解算一条 truth logic 行的 UnitState 收件人（TargetResolver v1，纯查询；证据/边界见上方 [T1]–[T6]）。
        /// 直接档：ta20→[ThisCard]、ta30/ta220→[Chosen]/Empty、ta120→actingCard 侧督军、ta240→最低生命单例（见范围注）；
        /// 筛选档：ta10 / ta90 / ta110 → 唯一 `TargetCriteriaEval.Matches`（36格+条件行），三值 null ⇒ Indeterminate 不部分保留；
        /// ta110 锚点只判非 null（[T3]）：已死但仍在棋盘列表 ⇒ 照常取邻过 Matches；不在列表 ⇒ Empty。
        /// 公共尾段裁剪：随机档 0/4 按 CommitRandom 分离；1/6/7 确定性稳定排序。其余 ta/选法/形状 ⇒ Unsupported。
        /// 🆕 会话511 · 目标面 II（[T8]）：相邻族 ta113/ta115（督军锚 thisCard.isPlayer 侧/敌侧督军，两翼首员原序）、ta100（显式 ThisCard 载体）、
        /// ta106（显式 ActingCard）同走相邻池 → Matches → 同一裁剪；ta130/ta230 等仍保持旧码。
        /// P0 兼容：B504 旧负例 `CriteriaRow={targetsAffected:10}`（两侧旗 0/0）与 `{targetsAffected:240}`（0/0）保持旧码。</summary>
        public static UnitTargetResolution ResolveUnitTargets(in UnitTargetRequest req)
        {
            UnitTargetRequest r = req;
            if (r == null) return TargetContractsTargetFail(TargetStatus.InvalidRequest, "request_null");
            if (r.Ctx == null) return TargetContractsTargetFail(TargetStatus.InvalidRequest, "ctx_null");
            if (r.CasterSeat != 0 && r.CasterSeat != 1) return TargetContractsTargetFail(TargetStatus.InvalidRequest, "caster_seat_invalid");
            if (r.CriteriaRow == null) return TargetContractsTargetFail(TargetStatus.Unsupported, "criteria_row_missing");

            BattleContext ctx = r.Ctx;
            var tc = r.CriteriaRow;
            int ta = tc.targetsAffected;

            // ── 直接返回档（不筛不裁、零 RNG；附带 criteria 旗标/maxTargets/method 一概不看）──
            if (ta == 30 || ta == 220)
            {
                // [V6][T2] GetTargets.c:193-207：非空 chosen 单元素直接返回；null ⇒ 空表。
                if (r.Chosen == null) return TargetContractsTargetResult(TargetStatus.Empty, TargetContractsEmptyUnits, null);
                return TargetContractsTargetResult(TargetStatus.Ok, new UnitState[] { r.Chosen }, null);
            }
            if (ta == 20)
            {
                // [V5] GetTargets.c:184-191：池 = [thisCard]；ThisCard null 不伪造 [null]。
                if (r.ThisCard == null) return TargetContractsTargetFail(TargetStatus.InvalidRequest, "ta20_requires_this_card");
                return TargetContractsTargetResult(TargetStatus.Ok, new UnitState[] { r.ThisCard }, null);
            }
            if (ta == 120)
            {
                // [T4] 取 actingCard 一侧督军单例直接返回。ActingCard 必须显式给出；不拿 ThisCard 冒充。
                if (r.ActingCard == null) return TargetContractsTargetFail(TargetStatus.InvalidRequest, "ta120_requires_acting_card");
                int actingSeat = TargetContractsSeatOf(ctx, r.ActingCard);
                if (actingSeat < 0) return TargetContractsTargetFail(TargetStatus.InvalidRequest, "ta120_acting_card_not_located");
                var hero = WarlordOfSide(ctx, actingSeat);
                if (hero == null) return TargetContractsTargetFail(TargetStatus.Unsupported, "ta120_warlord_missing");
                return TargetContractsTargetResult(TargetStatus.Ok, new UnitState[] { hero }, null);
            }
            if (ta == 240)
            {
                // [T5] 直接单例。P0 B504 兼容：两侧旗皆 0 的退化请求保持旧 Unsupported 码（旧断言钉住；正式 truth ta240 两行均 enemyUnits=1）。
                if (tc.friendlyUnits == 0 && tc.enemyUnits == 0) return TargetContractsTargetFail(TargetStatus.Unsupported, "ta_not_opened_p0:240");
                return TargetContractsResolveLowestHealth(ctx, r, tc);
            }
            if (ta == 0) return TargetContractsTargetFail(TargetStatus.Unsupported, "ta0_any_not_opened_p0");   // 报告 I5：不把 ta0/省略当自动全体
            if (ta == CardDef.CountSetSpec.Unknown) return TargetContractsTargetFail(TargetStatus.Unsupported, "ta_unknown");

            // ── P1 扩展（会话511 · 目标面 II）· 相邻族：显式锚点的其它 GetTargets 分支 ta100 / ta106 / ta113 / ta115 ──
            //   [T8] 原版第一权威 `AbilityLogic__GetTargets.c`（Ghidra；clean `AbilityLogic.cs:3914-3958` 同形）：
            //     · ta113 adjacentToFriendlyWarlordIfMeetsCriteria `:1061-1070`（0x71）：`hero = GetHero(bm, thisCard.__field_isPlayer(+0x40))`
            //       → `pooled = GetAdjacentUnits(bm, hero)`；不判锚点/邻居死活，不 return，落 `:1086-1098` 公共 Matches 与 `:1164-1371` 裁剪。
            //     · ta115 adjacentToEnemyWarlordIfMeetsCriteria  `:1071-1080`（0x73）：`hero = GetHero(bm, thisCard.__field_isPlayer == 0)`
            //       → `GetAdjacentUnits(bm, hero)`；其余同 ta113。
            //       `MinionManager__GetAdjacentUnits.c`：锚点 == GetHero(锚点.isPlayer)（督军）⇒ 先取左翼列表首员、再取右翼列表首员（两翼稠密表 0..3，
            //       上盘顺序贴督军→外侧），不读死活/残骸；空翼跳过。`MobEvent300Rules.AdjacentUnits(ctx, 督军)` 即该序（左首、右首）。
            //     · ta100 adjacentToSelfIfMeetsCriteria `:1001-1009`（0x64）：`GetAdjacentUnits(bm, param_3 = thisCard)`；`thisCard` 为在场载体单位。
            //     · ta106 adjacentToActingCard            `:1037-1044`（0x6a）：`GetAdjacentUnits(bm, param_4 = actingCard)`，无 null 检查。
            //       `BattleManager__GetAdjacentUnits.c:5-18`：锚点/所属 PlayerManager 为空 ⇒ 原版直接抛（FUN_1803f47a0）⇒ 本合同缺锚点回
            //       InvalidRequest（ta100_requires_this_card / ta106_requires_acting_card），督军缺失回 Unsupported（ta113/115_warlord_missing；
            //       与 ta120_warlord_missing 同保守口径），不猜、不拿别槽位冒充。
            //     · 候选池 = `MobEvent300Rules.AdjacentUnits(ctx, anchor)` 原序（不含锚点；保留死/残骸对象）→ 逐候选唯一 `TargetCriteriaEval.Matches`
            //       （thisCard=r.ThisCard、targetCard=r.Chosen、owner=r.CasterSeat=thisCard.isPlayer；三值 null ⇒ Indeterminate）→ 去重保序 →
            //       同一 `TargetContractsApplyTrim`（含随机 0/4 预览/提交与 1/6/7 确定性）。
            //     · ta113/ta115 的「本方/敌方」= r.CasterSeat（原版 thisCard.__field_isPlayer；战术正文 thisCard=打出的战术牌本身，归属施放方）= ta10 池/ta240 既有替身口径。
            //     · ta105（previousAbilityTargets[0] 否则 thisCard）状态为 CardRef 表，未接入；ta130/ta230 等旧断言钉住的档不改（分诊见报告）。
            if (ta == 100 || ta == 106 || ta == 113 || ta == 115)
            {
                UnitState anchor = null;
                if (ta == 113 || ta == 115)
                {
                    int warlordSide = ta == 113 ? r.CasterSeat : (1 - r.CasterSeat);
                    anchor = WarlordOfSide(ctx, warlordSide);
                    if (anchor == null) return TargetContractsTargetFail(TargetStatus.Unsupported, "ta" + ta + "_warlord_missing");
                }
                else if (ta == 100)
                {
                    anchor = r.ThisCard;
                    if (anchor == null) return TargetContractsTargetFail(TargetStatus.InvalidRequest, "ta100_requires_this_card");
                }
                else
                {
                    anchor = r.ActingCard;
                    if (anchor == null) return TargetContractsTargetFail(TargetStatus.InvalidRequest, "ta106_requires_acting_card");
                }
                CardDef.CountSetSpec adjSet;
                CardDef.ConditionSpec adjCond;
                string adjWhy = TargetContractsFilteredShapeWhy(tc, out adjSet, out adjCond);
                if (adjWhy != null) return TargetContractsTargetFail(TargetStatus.Unsupported, adjWhy);
                var adjRaw = MobEvent300Rules.AdjacentUnits(ctx, anchor);
                var adjKept = new List<UnitState>(adjRaw.Count);
                for (int i = 0; i < adjRaw.Count; i++)
                {
                    var cand = adjRaw[i];
                    if (cand == null || adjKept.Contains(cand)) continue;
                    string adjGap;
                    bool? adjOk = TargetCriteriaEval.Matches(ctx, r.CasterSeat, adjSet, cand, adjCond, r.ThisCard, r.Chosen, out adjGap, null, r.ActingCard);
                    if (adjOk == null) return TargetContractsTargetFail(TargetStatus.Indeterminate, "criteria_indeterminate", adjGap);
                    if (adjOk.Value) adjKept.Add(cand);
                }
                return TargetContractsApplyTrim(ctx, adjKept, tc, r.CommitRandom);
            }

            // ── P1 通用筛选档：ta10 / ta90 / ta110 ──
            if (ta == 10 || ta == 90 || ta == 110)
            {
                if (ta == 10)
                {
                    // P0 B504 兼容：旧负例 `new CriteriaDto{targetsAffected=10}` 两侧旗皆 0（默认）。无任何侧旗的 ta10 不是「自动全体」可用形状 ⇒ 保持旧码。
                    if (tc.friendlyUnits == 0 && tc.enemyUnits == 0) return TargetContractsTargetFail(TargetStatus.Unsupported, "ta_not_opened_p0:10");
                    if (tc.friendlyUnits < 0 || tc.friendlyUnits > 1 || tc.enemyUnits < 0 || tc.enemyUnits > 1)
                        return TargetContractsTargetFail(TargetStatus.Unsupported, "ta10_side_flags_invalid");
                }
                CardDef.CountSetSpec set;
                CardDef.ConditionSpec cond;
                string shapeWhy = TargetContractsFilteredShapeWhy(tc, out set, out cond);
                if (shapeWhy != null) return TargetContractsTargetFail(TargetStatus.Unsupported, shapeWhy);

                var kept = new List<UnitState>(8);
                if (ta == 10)
                {
                    // [T1] ta10 自动池：池序 = PlayOrder 稳定升序；friendly/enemy/include*/筛选/条件全交 Matches。
                    var raw = TargetContractsPoolTa10(ctx, r.CasterSeat);
                    for (int i = 0; i < raw.Count; i++)
                    {
                        var u = raw[i];
                        int candSeat = OwnerOf(ctx, u);
                        if (candSeat < 0) continue;
                        string gap;
                        bool? ok = TargetCriteriaEval.Matches(ctx, r.CasterSeat, set, u, cond, r.ThisCard, r.Chosen, out gap, candSeat, r.ActingCard);
                        if (ok == null) return TargetContractsTargetFail(TargetStatus.Indeterminate, "criteria_indeterminate", gap);
                        if (ok.Value) kept.Add(u);
                    }
                }
                else if (ta == 90)
                {
                    // [T2] ta90：chosen 非空先入单例池，再过 Matches 全套（ta90 身份相符后继续常规格）；chosen null ⇒ 空池
                    // （原版 :747-758 只看 param_5 != null；不回落 ActingCard，见 [T7]）。
                    if (r.Chosen == null) return TargetContractsTargetResult(TargetStatus.Empty, TargetContractsEmptyUnits, null);
                    string gap;
                    bool? ok = TargetCriteriaEval.Matches(ctx, r.CasterSeat, set, r.Chosen, cond, r.ThisCard, r.Chosen, out gap, null, r.ActingCard);
                    if (ok == null) return TargetContractsTargetFail(TargetStatus.Indeterminate, "criteria_indeterminate", gap);
                    if (ok.Value) kept.Add(r.Chosen);
                }
                else
                {
                    // [T3] ta110：锚点只判 null（原版 :1046-1059 `if (targetCard != null)`，分支无 IsAlive 判断）⇒ 空只来自 chosen==null。
                    // 已死但仍是棋盘列表成员（含督军位）⇒ AdjacentUnits 按引用定位照常取邻；已离场/不在任何列表 ⇒ AdjacentUnits 自身返回空表。
                    // 邻表原序（不含锚点；不预滤死活，过滤交 Matches），去重保序；尾段裁剪/RNG 合同不变。
                    if (r.Chosen == null) return TargetContractsTargetResult(TargetStatus.Empty, TargetContractsEmptyUnits, null);
                    var raw = MobEvent300Rules.AdjacentUnits(ctx, r.Chosen);
                    for (int i = 0; i < raw.Count; i++)
                    {
                        var cand = raw[i];
                        if (cand == null || kept.Contains(cand)) continue;
                        string gap;
                        bool? ok = TargetCriteriaEval.Matches(ctx, r.CasterSeat, set, cand, cond, r.ThisCard, r.Chosen, out gap, null, r.ActingCard);
                        if (ok == null) return TargetContractsTargetFail(TargetStatus.Indeterminate, "criteria_indeterminate", gap);
                        if (ok.Value) kept.Add(cand);
                    }
                }
                return TargetContractsApplyTrim(ctx, kept, tc, r.CommitRandom);
            }

            return TargetContractsTargetFail(TargetStatus.Unsupported, "ta_not_opened_p0:" + ta);
        }

        // =====================================================================================
        //  C. CaScopeAdapter —— P0 只做 (ca, 读块角色) 分诊；ResolveCaCardPool 全 Unsupported（P3 才实现）
        // =====================================================================================

        static string TargetContractsNormalizeRole(string role)
        {
            if (string.IsNullOrEmpty(role)) return "";
            var sb = new System.Text.StringBuilder(role.Length);
            for (int i = 0; i < role.Length; i++)
            {
                char c = role[i];
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>ca30 的读块角色分诊（报告 §六 F3）。接受的大小写/下划线不敏感规范词：
        /// · 手牌/牌库向 → CardPool：`ta50`/`inHandFiltered`/`hand`；`ta51`/`inHandAndDeckFiltered`/`handAndDeck`；
        ///   `ta52`/`inHandAndPlayFiltered`/`handAndPlay`；`ta65`/`inDeckFiltered`/`deck`。
        /// · 棋盘向 → UnitBoard：空/null、`unit`、`board`、`target`、`buffOthers`、`logic`、`main`、`default`，以及
        ///   `ta10`/`ta20`/`ta30`/`ta80`/`ta90`/`ta100`/`ta110`/`ta113`/`ta120`/`ta130`。
        /// · 其余（含 `ta140`/`ta150`/`ta200`/`ta235` 等报告标「取决于上一批/未定」的角色）⇒ Unsupported，不猜。</summary>
        static CaScopeKind TargetContractsClassifyCa30(string readBlockRole)
        {
            string norm = TargetContractsNormalizeRole(readBlockRole);
            switch (norm)
            {
                case "":
                case "unit":
                case "units":
                case "board":
                case "unitboard":
                case "target":
                case "targets":
                case "buffothers":
                case "buffother":
                case "logic":
                case "main":
                case "criteria":
                case "targetcriteria":
                case "default":
                case "ta10":
                case "ta20":
                case "ta30":
                case "ta80":
                case "ta90":
                case "ta100":
                case "ta110":
                case "ta113":
                case "ta120":
                case "ta130":
                    return CaScopeKind.UnitBoard;
                case "ta50":
                case "inhandfiltered":
                case "hand":
                case "handcard":
                case "handcards":
                case "ta51":
                case "inhandanddeckfiltered":
                case "handanddeck":
                case "handdeck":
                case "ta52":
                case "inhandandplayfiltered":
                case "handandplay":
                case "handplay":
                case "ta65":
                case "indeckfiltered":
                case "deck":
                case "deckcard":
                case "deckcards":
                    return CaScopeKind.CardPool;
                default:
                    return CaScopeKind.Unsupported;
            }
        }

        /// <summary>CaScopeAdapter 分诊（只读、纯函数；报告 §六）。返回 UnitBoard 表示「不是 CaScope，交 TargetResolver」。
        /// Unsupported = 未登记 ca 或 ca30 的未定角色（绝不默认成 UnitBoard/CardPool）。</summary>
        public static CaScopeKind ClassifyCaScope(int ca, string readBlockRole)
        {
            switch (ca)
            {
                // F4 牌库/收藏/手牌/模板 RawCard 候选池（§六）
                case 0:     // drawCard：牌库 RawCard 过滤/抽
                case 100:   // createCardInHand
                case 101:   // createCardInHand（伴生 1 行）
                case 270:   // createCardInDeck
                case 420:   // setCardDeckToTop
                case 250:   // autoPlayFromHand：上一批/手牌 RawCard → AutoPlay
                case 470:   // showCardsWindow（GSC55 row2；CardPool / ChoiceConsumer 两读法待 P3 按牌区取证，先归非 Unit 作用域）
                case 70:    // summonUnit：模板/来源 RawCard
                case 75:    // summon + buff 附给新召单位
                case 77:    // transform
                case 90:    // revive
                case 430:   // cemetery/revive 族
                    return CaScopeKind.CardPool;
                case 360:   // playChosenCardAbility：施放 chooseResolution 已选 RawCard 的能力
                    return CaScopeKind.ChoiceConsumer;
                case 50:    // buffHand：真选择器是嵌套 handBuff.targetCriteria，不读外层 logic ta
                    return CaScopeKind.HandEffect;
                case 60:    // buffMana：玩家/资源旗标
                    return CaScopeKind.PlayerResource;
                case 325:   // 只判 previous targets 是否在 possibleTargets
                    return CaScopeKind.PredicateOnly;
                case 320:   // 只排后续，不读 criteria
                    return CaScopeKind.NoTargetRead;
                case 260:   // 把外层目标传给模板 trigger 作 this/acting
                    return CaScopeKind.TemplateForward;

                // 棋盘 UnitState 收件人（不是 CaScope；先逐 ca 读块确认后由 TargetResolver 族接手）
                case 10: case 12: case 13: case 15: case 20: case 31: case 40:
                case 110: case 130: case 140: case 150: case 180: case 300: case 301:
                    return CaScopeKind.UnitBoard;
                case 30:    // buffOthers：默认棋盘；ta50/51/52/65 手牌/牌库向由 readBlockRole 区分（报告 §六 F3）
                    return TargetContractsClassifyCa30(readBlockRole);
                default:
                    return CaScopeKind.Unsupported;
            }
        }

        /// <summary>P0：CaScope 卡池解算**全部 Unsupported**（各 adapter 属 P3；见报告 §七）。不读 ctx、不掷骰、不写状态；
        /// Error = 稳定码：`request_null` / `ca_scope_unclassified:ca=N` / `ca_scope_not_cascope:unit_board:ca=N` /
        /// `ca_scope_p3_not_implemented:ca=N:kind=K`。</summary>
        public static CaScopeResult ResolveCaCardPool(in CaScopeRequest req)
        {
            CaScopeRequest r = req;
            string code;
            if (r == null) code = "request_null";
            else
            {
                CaScopeKind kind = ClassifyCaScope(r.Ca, r.ReadBlockRole);
                if (kind == CaScopeKind.Unsupported) code = "ca_scope_unclassified:ca=" + r.Ca;
                else if (kind == CaScopeKind.UnitBoard) code = "ca_scope_not_cascope:unit_board:ca=" + r.Ca;
                else code = "ca_scope_p3_not_implemented:ca=" + r.Ca + ":kind=" + kind;
            }
            return new CaScopeResult
            {
                Status = TargetStatus.Unsupported,
                Cards = TargetContractsEmptyRefs,
                RandomDraws = 0,
                ProducesChoiceSet = false,
                Error = code,
            };
        }
    }
}
