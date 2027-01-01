// StructuredAbility_AtomComposer_GateBoardCriteria.cs — 会话511 · Wave3 · 闸 II「actingCardCriteria / boardCriteria / countCriteria」只读合同
//
// ── 性质（先读这一段）──────────────────────────────────────────────────────────────────────────────
//   ✅ 只读合同 / 纯查询：不写 BattleContext、不写 UnitState、不写 DTO/CardDef、不动任何计数器、不发事件/信号、不写日志、不掷随机。
//   ✅ 零生产调用：本文件只新增类型与方法，不改任何既有文件；当前没有任何生产入口调用它 ⇒ **只读合同，不改行为、自然认领 Δ0**。
//      后续 Wave3 入口帧若接入，只应在「整卡已解码 + 目标已解齐」之后、任何施加/扣费/掷骰之前调用，并把 Indeterminate 当「整卡不认领」。
//   ✅ 封闭解码：只放行原版反编译实读证明、且在 live truth 里出现的档；未证明/动态/三值不确定一律 Indeterminate（⛔ 不半执行、不当 Pass/Reject）。
//   ✅ 0 新存储 / 0 RNG：无静态可变字段、无缓存；原版会掷骰的形状一律不自己掷 —— RandomChance 须调用方在提交点
//      `ctx.GetRandomInt(0,100)` 后把结果经 `AtomGateBCInput.PrecomputedRandomRoll` 传入（纯函数）；未传 ⇒ Indeterminate + NeedsRandom。
//      countCriteria 的随机裁剪（maxTargets>0 且 targetSelectMethod∈{random,cardTarget,…}）不提供代掷 ⇒ Indeterminate + NeedsRandom。
//
// ── 原版第一权威（本会话逐句实读；G = d:/2/tools/decomp_full/）────────────────────────────────────────
//   ① 派发链 `CardAbility__CanTriggerAbility.c:131-141`（CardAbility.CanTriggerAbility(this=ability, trigger, manager, thisCard, actingCard, targetCard, ignoreRandomTrigger)）：
//        CheckIfMeetsCriteria(thisCard, actingCard, targetCard, ability.actingCardCriteria=+0x28)
//     && CheckIfMeetsCriteria(thisCard, targetCard, targetCard, ability.targetCriteria=+0x30)      ← 本闸不碰（gate1 负责）
//     && BoardAnalysis.MeetsCriteria(manager, ability.boardCriteria=+0x38, thisCard, actingCard, targetCard, ignoreRandomTrigger)
//     三条是短路 &&（acting 假 ⇒ 后面都不评）；本闸只覆盖第 1 条与第 3 条。
//   ② actingCardCriteria → `FilterMethods__CheckIfMeetsCriteria.c`（clean 签名：CheckIfMeetsCriteria(CardScript thisCard, CardScript evaluatedCard, CardScript targetCard, TargetCriteria targetCriteria)）：
//        :52-55  criteria == null ⇒ LogError + false（原版 SO 的四个 criteria 字段恒为非 null 对象：raw 1496/1496 全为 dict ⇒ 真卡走不到 null 支）
//        :56-59  targetsAffected == 0(any) ⇒ **直接 return 1，其余筛选器一个都不读**（Tooltip：Any disregards all other filters）
//        :60-75  ta==20(self) ⇒ evaluatedCard==null ⇒ 0；否则 return (thisCard == evaluatedCard)（候选身份判定后即返回，不读任何筛选格）
//        :76-91  ta==30(target) ⇒ evaluatedCard==null ⇒ 0；否则 evaluatedCard == targetCard（本闸 closed set 未纳入，见下）
//        :158-166 evaluatedCard==null（常规档）⇒ LogWarning + return 0
//        :167-202 actingCard(80) 直接真；90 身份准入后继续；100 等特殊档；:203-408 常规 15 步 AND（excludeSimilar/friendly·enemy/includeSelf·excludeNotSelf/…/conditionsFilter→MeetsConditionCriteria/…/spellType/…/四组 MeetsStatCriteria/filterSpecificCards/excludeEnchantments/armyFilter/ta100 相邻）。
//        原版早退档里的 ta=40 attacker / 70 abilityOwner 在 CheckIfMeetsCriteria 里是「evaluatedCard == thisCard」；而 TargetCriteriaEval.Matches 的 40/70/80 是 GetTargets **建池侧**口径（候选池=[actingCard]）⇒ 两者在 acting 位不同义。
//        ⇒ 本闸 acting 位 closed set 只收 live truth 实有的 {0 any, 10 allFiltered, 20 self}（raw：0×13 行 / 10×89 行 / 20×30 行），其它 ta 一律 Indeterminate、不借 Matches 猜。
//   ③ boardCriteria → `BoardAnalysis__MeetsCriteria.c`（manager=param_1, criteria(+0x10..)=param_2, thisCard=param_3, actingCard=param_4, targetCard=param_5, ignoreRandomTrigger=param_6）：
//        :33-38  criteria==null 或 criteria.countCriteria(+0x18)==null ⇒ true
//                （raw 实读：1496 条 ability 的 boardCriteria 全是 dict 且 countCriteria 全是 dict；truth 紧凑导出对「非 null 全 0」省略键
//                 ⇒ truth 缺 countCriteria 键 = 原版**非 null 全 0 对象**，不是空指针；TruthAbilityGate 的「缺省按全 0 补齐」与此一致）
//        :39-52  playerTurn(+0x10)==10(Self) ⇒ 要求 IsPlayerTurn(manager,0)==thisCard.isPlayer(+0x40)；==20(Enemy) ⇒ 要求两者不等；其余值不设闸。
//                manager/thisCard 为 null 时原版走 :41/:48 goto LAB_77b2（空引用桩，不返回）⇒ 本闸返回 Indeterminate，不复制崩溃、不静默放行。
//        :53-93  (ignoreRandomTrigger==0) && triggerIf(+0x24)==8(RandomChance) && referenceValue(+0x28)>0：
//                :55 GetRandomInt(manager,0,100)；:82 return roll < referenceValue。**这一支直接 return，不读 countCriteria/countOptions**。
//                ignoreRandomTrigger!=0 或 referenceValue<=0 ⇒ 不进随机支，落到 :95 计数段；triggerIf 仍是 8 ⇒ :135 `else if(local_28 != 8)` 不比较、不 LogError ⇒ 恒真。
//        :95-101 countCriteria 非空且 targetsAffected(+0x10)!=0 ⇒ GetTargets(manager, countCriteria, thisCard, actingCard, targetCard, checkMaxTargets=1, 0)。
//                targetsAffected==0(any) ⇒ 整段跳过 ⇒ true（不比 triggerIf/referenceValue）。
//        :103-118 count = GetTargets 返回表 Count；countOptions(+0x20)==10(EnemiesMinusAllies) ⇒ 逐候选：与 thisCard.isPlayer(+0x40) 同方 −1、异方 +1（权重在 GetTargets 截断之后的表上累加）。
//                其它 countOptions 值原版不特判（等价 AllTargets）；本闸封闭只收 live 实有的 {0} 与枚举另一档 {10}，其它值 Indeterminate。
//        :119-134 triggerIf==1 EqualTo ⇒ count==ref；==2 EqualOrHigher ⇒ count>=ref；==3 EqualOrLower ⇒ count<=ref；不满足 return false。
//        :135-146 其它 triggerIf（live 实有 0 = 53 行）⇒ LogError 后**照样 return true**（不比）⇒ 比较档休眠，本闸 Pass+Vacuous（不调用旧 CountEval 的 LogError 旁路）。
//        :148    return true。
//   ④ countCriteria 本体 = 一条完整 TargetCriteria，由 `AbilityLogic.GetTargets(..., checkMaxTargets=1)` 建池/逐个 CheckIfMeetsCriteria/尾段裁剪：
//        本闸 **不重写 GetTargets / 36 格 / 裁剪** —— 唯一实现仍是 `TargetCriteriaEval.Matches`（36 格逐候选，内部含 ConditionEval）与 `CountEval.CountSet/ApplyMaxTargets`；
//        计数+加权+比较整层直接委托 `CountEval.MeetsBoardCriteria`（与 TruthAbilityGate.EvalBoard 同一入口同一实参）。
//        countCriteria 只在 boardCriteria 里出现（全 truth 顶层/行级 countCriteria 键 0 处；嵌套 88 行非零）⇒ 它不是独立可判定的布尔闸，只能作为 boardCriteria 的计数层求值。
//        已知旧组件边界（本轮不改旧组件，只在合同层挡住/标注）：
//          · CountEval 只吃 conditionsFilter，不吃 excludeCondition（TruthAbilityGate 亦 Unsupported）⇒ 本题 excludeCondition!=0 直接 Indeterminate。
//          · CountEval 对 ta∈{160 currentMana, 162 currentFaith} 没有实现（返回 null+gap）⇒ 本闸原样 Indeterminate（live 34 行，池内 25 行）。不在这里私造资源计数。
//          · CountEval 对 targetSelectMethod∈{random(0),cardTarget(4)} 的加权裁剪返回 null；原版在 pool.Count>maxTargets 时会 GetRandomInt 抽签 ⇒ 本闸 Indeterminate+NeedsRandom（不掷）。
//          · 纯计数档(countOptions=0)+maxTargets>=1+随机抽取方法：CountEval 直接给 min(count,max) 而不掷骰；原版 GetTargets 仍会抽 maxTargets 次（改变 RNG 流）⇒ 本闸不委托该形状，直接 Indeterminate+NeedsRandom。
//          · CountEval 对 triggerIf==8 且 referenceValue<0 会误入掷骰支（原版 0<ref 不成立 ⇒ 落计数段不比 ⇒ 真）；本闸在委托前自行处理 RandomChance 全档并挡 referenceValue<0 的 1/2/3 比较（-1 是未知哨兵）⇒ 不触发该边界。
//   ⑤ BoardCriteria ctor `BoardCriteria__.ctor.c:4` 把 triggerIf(+0x24) 初值置 1(EqualTo)，但序列化真值里大量是 0（raw 实读 triggerIf 0×53 行）；truth 是序列化原值权威，本闸按 truth 原值解码（缺键=0），不按 ctor 默认改读成 1。
//   ⑥ multiCountCriteria（+0x??，RawCardScript.TriggerAbilities 的「重复触发 N 遍」放大器）不属于本闸；doNotStack / ability.targetCriteria 属 gate1；本文件一律不读、不判、不登记。
//
// ── 复用边界（一句话）──────────────────────────────────────────────────────────────────────────────
//   actingCardCriteria : 词法/闭集/早退档（any/self）本闸判；常规档交 `TargetCriteriaEval.Matches`（唯一 36 格判据）+ `ConditionEval`（经 Matches / cond）。
//   boardCriteria      : 标量闭集、playerTurn、RandomChance（纯函数）、triggerIf 0/8 的「恒真/休眠」本闸判；其余直接交既有唯一组件。
//   countCriteria      : 只经 `CountEval.MeetsBoardCriteria`（内部 `TargetCriteriaEval` + `ConditionEval` + `ApplyMaxTargets`）；本闸只做闭集/RNG/未证形状的闸前拦截与结果三态化。
//
// ── 三态契约 ─────────────────────────────────────────────────────────────────────────────────────
//   Pass        = 原版这条 && 链的这一环会返回 true。
//   Reject      = 原版会返回 false（确定不满足）。
//   Indeterminate = 本层拒绝猜测（缺输入/未证 ta/CountEval gap/原版需 RNG 而合同未获预掷值）⇒ 调用方必须整卡不认领、⛔ 不当 Pass 或 Reject。
//   Vacuous=true 仅出现在 Pass：criteria 语义非空但原版早退/不比 ⇒ 结果与其余载荷无关（休眠残键只入闸、⛔ 不施加）。
//
// 仅 Editor/ownerprobe L1 合同自测用；不是原版动态对拍、不是批验收、不是生产接线。⛔ 不改 truth/台账/旧断言/旧 lane/既有组件。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    /// <summary>闸 II 三态结论（数值沿用 TruthAbilityGate.GateVerdict 的 -1/0/1 约定，独立成类以免混用两套合同）。</summary>
    public enum AtomGateBCVerdict
    {
        Indeterminate = -1,
        Reject = 0,
        Pass = 1,
    }

    /// <summary>闸 II 只读输入快照（对应原版 `CanTriggerAbility` / `BoardAnalysis.MeetsCriteria` 的实参；只读，不被本闸改写）。
    /// Owner = thisCard.isPlayer 的座位快照（0/1）；ActingCard/TargetCard 是原版同名形参；ActingSide 供已离场候选判友/敌（同 TruthAbilityGate.ActingSide）。</summary>
    public sealed class AtomGateBCInput
    {
        public BattleContext Ctx;
        /// <summary>thisCard.isPlayer → 0/1；-1 = 未给。</summary>
        public int Owner = -1;
        /// <summary>原版 thisCard（载体单位快照；判 includeSelf/excludeSimilar/四组 stat 的「本卡攻」等要它）。</summary>
        public UnitState ThisCard;
        /// <summary>原版 actingCard（actingCardCriteria 的候选本身）。</summary>
        public UnitState ActingCard;
        /// <summary>原版 targetCard（actingCardCriteria 的第三形参；也是 board countCriteria 里 ta=30/90 的池）。</summary>
        public UnitState TargetCard;
        /// <summary>actingCard 所在方（0/1）；null = 由棋表现查（已离场/不在盘 ⇒ 常规档阵营判不了 → Indeterminate）。</summary>
        public int? ActingSide;
        /// <summary>原版 CanTriggerAbility 第 7 实参 ignoreRandomTrigger：true ⇒ 跳过 RandomChance 掷骰支。</summary>
        public bool IgnoreRandomTrigger;
        /// <summary>调用方**已经**在提交点掷出的 `ctx.GetRandomInt(0,100)` 结果（原版上界开 ⇒ 合法域 [0,100)）。本闸只读不掷；未给 ⇒ RandomChance 形状 Indeterminate+NeedsRandom。</summary>
        public int? PrecomputedRandomRoll;
    }

    /// <summary>闸 II 只读结论。DormantFields = 原版在该形状下不读/读了不比较的残键名（K04 口径：只登记为休眠，⛔ 不当载荷施加）。</summary>
    public sealed class AtomGateBCResult
    {
        public AtomGateBCVerdict Verdict;
        /// <summary>产出本结论的那一层："ActingCardCriteria" / "BoardCriteria"（标量/playerTurn/随机支）/ "CountCriteria"（countCriteria 计数层）。</summary>
        public string Kind;
        /// <summary>封闭形状码（诊断/断言用；如 "any(ta=0)" "self(ta=20)" "allFiltered(ta=10)" "randomChance" "triggerIf=0(noCompare)" "count:ta=10,mode=equal"）。</summary>
        public string Shape;
        public string Reason;
        /// <summary>true = 语义非空但原版早退/不比 ⇒ 结果与其余载荷无关（休眠残键）。仅 Pass 时为 true。</summary>
        public bool Vacuous;
        /// <summary>true = 原版这一形状会（或可能）消耗随机（1 次 RandomChance 掷骰，或 maxTargets 次随机裁剪抽取）而合同自身没有掷。
        /// Indeterminate 时 = 不放行的原因；Pass+Vacuous 时 = 结论恒真，但原版在执行那个「读了不比」的休眠计数时仍可能掷骰（合同未掷，见 NeedsRandom 的休眠分支）。</summary>
        public bool NeedsRandom;
        /// <summary>true = 本次结论真的调用了 CountEval.MeetsBoardCriteria（计数层被委托求值）。</summary>
        public bool CountLayerDelegated;
        /// <summary>true = countCriteria 带非零载荷（或非 neutralize）但原版在此形状下不比较/不读 ⇒ 休眠残键。</summary>
        public bool CountDormant;
        public string[] DormantFields = new string[0];

        public bool IsPass { get { return Verdict == AtomGateBCVerdict.Pass; } }
        public bool IsReject { get { return Verdict == AtomGateBCVerdict.Reject; } }
        public bool IsIndeterminate { get { return Verdict == AtomGateBCVerdict.Indeterminate; } }
        public bool Decided { get { return Verdict != AtomGateBCVerdict.Indeterminate; } }
        /// <summary>true = 三态里确定 pass（Vacuous 也是 Pass，但调用方若想区分「真的读了载荷」可看 !Vacuous）。</summary>
        public bool Passed { get { return Verdict == AtomGateBCVerdict.Pass; } }

        public override string ToString()
        {
            return Verdict + "[" + Kind + "/" + Shape + (Vacuous ? "/vacuous" : "") + (NeedsRandom ? "/needsRandom" : "") + (CountLayerDelegated ? "/countDelegated" : "")
                + (DormantFields != null && DormantFields.Length > 0 ? "/dormant=" + string.Join(",", DormantFields) : "") + "]"
                + (string.IsNullOrEmpty(Reason) ? "" : " " + Reason);
        }
    }

    /// <summary>闸 II：actingCardCriteria / boardCriteria / countCriteria 只读合同（零生产调用）。</summary>
    public static class AtomGateBoardCriteria
    {
        /// <summary>只读谓词：CriteriaDto 语义为空（全 0 且两数组空/null）= 原版没有这一格（同 RuleCore.TruthCriteriaAbsent；Editor 断言程序集不共享 internal，故此公开转调）。</summary>
        public static bool CriteriaSemanticallyAbsent(CardAbilitiesTruth.CriteriaDto c) { return RuleCore.TruthCriteriaAbsent(c); }

        /// <summary>只读谓词：boardCriteria 严格中性（缺席 或 36 格 + playerTurn/countOptions/triggerIf/referenceValue + 嵌套 countCriteria 全 0）= 原版恒真（同 RuleCore.AtomRowComposerCriteriaStrictNeutral）。</summary>
        public static bool BoardCriteriaStrictNeutral(CardAbilitiesTruth.CriteriaDto board) { return RuleCore.AtomRowComposerCriteriaStrictNeutral(board); }

        // 原版枚举常量（d:/2/Warpforge_code/Scripts/Assembly-CSharp/*.cs 桩）
        const int TaAny = 0, TaAllFiltered = 10, TaSelf = 20;
        const int TurnBoth = 0, TurnSelf = 10, TurnEnemy = 20;
        const int CountAllTargets = 0, CountEnemiesMinusAllies = 10;
        const int IfNotApplicable = 0, IfEqualTo = 1, IfEqualOrHigher = 2, IfEqualOrLower = 3, IfRandomChance = 8;

        static AtomGateBCResult Make(AtomGateBCVerdict v, string kind, string shape, string reason)
        {
            return new AtomGateBCResult { Verdict = v, Kind = kind, Shape = shape, Reason = reason };
        }

        /// <summary>原版 GetTargets 尾段 targetSelectMethod 里**不掷骰**的确定性档（:1172-1214 highestAttack / :1215-1246 highestValue / :1247-1261 lowestValue / :1274-1313 lastAdded / :1314-1338 lowestHealth / :1339-1361 firstAdded）；其余（0 random、4 cardTarget、越界）都进 :1252-1273 随机抽循环。</summary>
        static bool IsDeterministicSelectMethod(int method) { return method == 1 || method == 2 || method == 3 || method == 5 || method == 6 || method == 7; }

        static AtomGateBCResult Indet(string kind, string shape, string reason)
        {
            return Make(AtomGateBCVerdict.Indeterminate, kind, shape, reason);
        }

        // ═══════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ① actingCardCriteria —— 原版 CheckIfMeetsCriteria(thisCard, actingCard, targetCard, actingCardCriteria)
        // ═══════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>只读评估 ability 级 `actingCardCriteria`（候选 = input.ActingCard）。null / 全 0 DTO ⇒ Pass(Vacuous, absent)。
        /// 闭集：targetsAffected ∈ {0 any, 10 allFiltered, 20 self}（live truth 全部 132 行只有这三档）；其余 ta → Indeterminate。</summary>
        public static AtomGateBCResult EvaluateActingCardCriteria(AtomGateBCInput input, CardAbilitiesTruth.CriteriaDto c)
        {
            const string K = "ActingCardCriteria";
            if (c == null || RuleCore.TruthCriteriaAbsent(c))
                return new AtomGateBCResult { Verdict = AtomGateBCVerdict.Pass, Kind = K, Shape = "absent", Vacuous = true, Reason = "actingCardCriteria 缺席/全 0 ⇒ 原版无非空条件（SO 对象 ta=0 any 亦直接真）" };

            int ta = c.targetsAffected;

            // —— ta=0 any：原版 :56-59 第一条 return 1；其它筛选器全部不读（K04 休眠残键）——
            if (ta == TaAny)
            {
                var r = new AtomGateBCResult { Verdict = AtomGateBCVerdict.Pass, Kind = K, Shape = "any(ta=0)", Vacuous = true };
                r.DormantFields = NonZeroNames(c, "targetsAffected", null).ToArray();
                r.Reason = "targetsAffected=0(any)：原版 FilterMethods__CheckIfMeetsCriteria.c:56-59 直接 return 1，其余筛选器一律不读 ⇒ 语义非空也恒真（休眠残键）";
                return r;
            }

            // —— 封闭档：只收原版实读 + live 实有的 10 / 20 ——
            if (ta != TaAllFiltered && ta != TaSelf)
                return Indet(K, "ta=" + ta, "actingCardCriteria.targetsAffected=" + ta + " 不在已证闭集 {0 any,10 allFiltered,20 self}；"
                    + "原版 :60-202 其它 ta 档（target/actingCard/adjacent/…）与 TargetCriteriaEval.Matches 的建池侧分支口径不同，本闸不借 Matches 猜");

            // —— ta=20 self：原版 :60-75 只比身份，读完候选/载体两个指针即 return，不看任何其它格 ——
            if (ta == TaSelf)
            {
                var r = new AtomGateBCResult { Kind = K, Shape = "self(ta=20)" };
                r.DormantFields = NonZeroNames(c, "targetsAffected", null).ToArray();
                if (input == null || input.ThisCard == null)
                {
                    r.Verdict = AtomGateBCVerdict.Indeterminate;
                    r.Reason = "self(ta=20) 要拿 thisCard 与候选比对象身份（原版 :60-75 param_1 == evaluatedCard），本次没给 thisCard 快照 ⇒ 判不了";
                    return r;
                }
                if (input.ActingCard == null)
                {
                    r.Verdict = AtomGateBCVerdict.Reject;
                    r.Reason = "self(ta=20)：evaluatedCard=null ⇒ 原版 :64-68 op_Inequality(null)==false ⇒ return 0";
                    return r;
                }
                bool same = ReferenceEquals(input.ThisCard, input.ActingCard);
                r.Verdict = same ? AtomGateBCVerdict.Pass : AtomGateBCVerdict.Reject;
                r.Reason = "self(ta=20)：actingCard " + (same ? "==" : "!=") + " thisCard（对象身份）" + (r.DormantFields.Length > 0 ? "；其余非零格原版早退不读（休眠）" : "");
                return r;
            }

            // —— ta=10 allFiltered：原版 :158-166 候选 null ⇒ LogWarning+0；常规 15 步 AND ⇒ 唯一 TargetCriteriaEval.Matches ——
            if (input == null)
                return Indet(K, "allFiltered(ta=10)", "ta=10 全过滤档需要输入快照（ctx/owner/actingCard/thisCard）");
            if (input.ActingCard == null)
                return Make(AtomGateBCVerdict.Reject, K, "allFiltered(ta=10)", "allFiltered(ta=10)：evaluatedCard=null ⇒ 原版 :158-166 CustomDebug.LogWarning + return 0");
            if (input.Owner < 0 || input.Owner > 1)
                return Indet(K, "allFiltered(ta=10)", "ta=10 需要 owner=thisCard.isPlayer 座位快照（0/1），本次=" + input.Owner);
            if (input.ThisCard == null)
                return Indet(K, "allFiltered(ta=10)", "ta=10 常规档原版 :216 起解引用 thisCard（阵营/includeSelf/四组 stat 的本卡攻等）⇒ 缺 thisCard 快照判不了，不复制崩溃");
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)
                return Indet(K, "allFiltered(ta=10)", "actingCardCriteria.excludeEnchantments 非空：truth 只留 m_PathID 未解引用成卡 id（EnvActingCriteriaFromTruth 丢该表）⇒ 判不了");

            var set = RuleCore.EnvActingCriteriaFromTruth(c);
            if (set == null) return Indet(K, "allFiltered(ta=10)", "criteria DTO 映射不出 CountSetSpec");
            CardDef.ConditionSpec cond = null;
            if (c.conditionsFilter != 0 || c.excludeCondition != 0)
                cond = new CardDef.ConditionSpec { Condition = c.conditionsFilter, Exclude = c.excludeCondition != 0, Role = "acting-gate" };
            string gap;
            // acting 位候选 = ActingCard；第三形参 targetCard = input.TargetCard；thisCard = input.ThisCard；actingCard 形参传候选自身（闭集下 Matches 的 40/70/80 支走不到）。
            bool? ok = TargetCriteriaEval.Matches(input.Ctx, input.Owner, set, input.ActingCard, cond, input.ThisCard, input.TargetCard, out gap, input.ActingSide, input.ActingCard);
            var rr = new AtomGateBCResult { Kind = K, Shape = "allFiltered(ta=10)" };
            rr.DormantFields = DeadAtActingTa10(c).ToArray();
            if (ok == null)
            {
                rr.Verdict = AtomGateBCVerdict.Indeterminate;
                rr.Reason = "TargetCriteriaEval.Matches 判不了 actingCard：" + (string.IsNullOrEmpty(gap) ? "（未给原因）" : gap);
                return rr;
            }
            rr.Verdict = ok.Value ? AtomGateBCVerdict.Pass : AtomGateBCVerdict.Reject;
            rr.Reason = "actingCard「" + (input.ActingCard.Name ?? "?") + "」" + (ok.Value ? "通过" : "不满足") + " actingCardCriteria（ta=10；唯一 36 格判据=TargetCriteriaEval.Matches"
                + (cond != null ? "；cond=" + cond.Condition + " ex=" + (cond.Exclude ? 1 : 0) : "") + (string.IsNullOrEmpty(gap) ? "" : "；" + gap) + "）";
            return rr;
        }

        // ═══════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ② boardCriteria（含 ③ countCriteria 计数层）—— 原版 BoardAnalysis.MeetsCriteria
        // ═══════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>只读评估 ability 级 `boardCriteria`（playerTurn / countOptions / triggerIf / referenceValue / countCriteria）。
        /// 零 RNG：RandomChance 需 input.PrecomputedRandomRoll；随机裁剪形状 → Indeterminate+NeedsRandom。计数层委托 CountEval.MeetsBoardCriteria。</summary>
        public static AtomGateBCResult EvaluateBoardCriteria(AtomGateBCInput input, CardAbilitiesTruth.CriteriaDto bc)
        {
            const string K = "BoardCriteria";
            if (bc == null || RuleCore.AtomRowComposerCriteriaStrictNeutral(bc))
                return new AtomGateBCResult { Verdict = AtomGateBCVerdict.Pass, Kind = K, Shape = "absent/neutral", Vacuous = true, Reason = "boardCriteria 缺席或严格全 0（含自有标量与嵌套 countCriteria）⇒ 原版恒真" };

            int pt = bc.playerTurn, co = bc.countOptions, ti = bc.triggerIf, rv = bc.referenceValue;

            // —— 标量闭集（只收原版实读 + live truth 实有档；未证值一律 Indeterminate，不按「大概」归一）——
            if (pt != TurnBoth && pt != TurnSelf && pt != TurnEnemy)
                return Indet(K, "playerTurn=" + pt, "boardCriteria.playerTurn=" + pt + " 不在 PlayersAffected {0 Both,10 Self,20 Enemy}；原版只特判 10/20，其它值不设闸，本闸不把未知当 Both");
            if (co != CountAllTargets && co != CountEnemiesMinusAllies)
                return Indet(K, "countOptions=" + co, "boardCriteria.countOptions=" + co + " 不在 {0 AllTargets,10 EnemiesMinusAllies}；原版 :104 只特判 10，其余按 AllTargets 走，本闸不把未知当 0");
            if (ti != IfNotApplicable && ti != IfEqualTo && ti != IfEqualOrHigher && ti != IfEqualOrLower && ti != IfRandomChance)
                return Indet(K, "triggerIf=" + ti, "boardCriteria.triggerIf=" + ti + " 不在已证闭集 {0 NotApplicable,1 EqualTo,2 EqualOrHigher,3 EqualOrLower,8 RandomChance}（原版 :135-146 对其余值 LogError 后恒真；本闸不静默放行）");

            CardAbilitiesTruth.CriteriaDto cc = bc.countCriteria != null ? bc.countCriteria.ToCriteriaDto() : null;
            bool ccAbsent = cc == null || RuleCore.TruthCriteriaAbsent(cc);
            int ccTa = ccAbsent ? TaAny : cc.targetsAffected;
            bool ptLive = pt == TurnSelf || pt == TurnEnemy;   // playerTurn 这道闸已真实参与；其后若恒真也不再把整条标成 Vacuous

            // —— playerTurn（原版 :39-52）：整条闸；判假=确定 Reject ——
            if (pt == TurnSelf || pt == TurnEnemy)
            {
                if (input == null || input.Ctx == null || input.Owner < 0 || input.Owner > 1)
                    return Indet(K, "playerTurn=" + pt, "playerTurn=" + pt + " 需 ctx（IsPlayerTurn）+ owner=thisCard.isPlayer 快照；原版 :40-41/:47-48 缺 manager/thisCard 走空引用桩 ⇒ 判不了、不复制崩溃");
                bool myTurn = input.Ctx.Active == input.Owner;
                if (pt == TurnSelf && !myTurn)
                    return Make(AtomGateBCVerdict.Reject, K, "playerTurn=10", "playerTurn=Self(10)：当前行动方 P" + input.Ctx.Active + " ≠ thisCard.isPlayer P" + input.Owner + " ⇒ 原版 :42-44 return false（整条闸，未到随机/计数）");
                if (pt == TurnEnemy && myTurn)
                    return Make(AtomGateBCVerdict.Reject, K, "playerTurn=20", "playerTurn=Enemy(20)：当前行动方 P" + input.Ctx.Active + " == thisCard.isPlayer P" + input.Owner + " ⇒ 原版 :49-51 return false（整条闸，未到随机/计数）");
            }

            // —— RandomChance(8)（原版 :53-93）：纯函数；只读调用方预掷值，自己不掷 ——
            if (ti == IfRandomChance)
            {
                bool ignore = input != null && input.IgnoreRandomTrigger;
                if (!ignore && rv > 0)
                {
                    var rr = new AtomGateBCResult { Kind = K, Shape = "randomChance(triggerIf=8,ref=" + rv + ")", NeedsRandom = true };
                    if (input == null || !input.PrecomputedRandomRoll.HasValue)
                    {
                        rr.Verdict = AtomGateBCVerdict.Indeterminate;
                        rr.Reason = "triggerIf=8(RandomChance) 且 !ignoreRandomTrigger 且 referenceValue=" + rv + ">0：原版 :53-93 掷 GetRandomInt(0,100) 并 return roll<ref（不读 countCriteria）；合同零 RNG ⇒ 未获 PrecomputedRandomRoll，判不了（调用方若要放行须在提交点先掷再传值）";
                        return rr;
                    }
                    int roll = input.PrecomputedRandomRoll.Value;
                    if (roll < 0 || roll >= 100)
                    {
                        rr.Verdict = AtomGateBCVerdict.Indeterminate;
                        rr.Reason = "PrecomputedRandomRoll=" + roll + " 不在 GetRandomInt(0,100) 的合法域 [0,100) ⇒ 判不了（不放行）";
                        return rr;
                    }
                    rr.NeedsRandom = false;   // 调用方已掷；本闸未掷
                    bool pass = roll < rv;
                    rr.Verdict = pass ? AtomGateBCVerdict.Pass : AtomGateBCVerdict.Reject;
                    rr.Reason = "RandomChance: roll=" + roll + " " + (pass ? "<" : ">=") + " ref=" + rv + " ⇒ " + (pass ? "Pass" : "Reject") + "（原版 :82 严格小于；此支不读 countCriteria）";
                    return rr;
                }
                var skip = new AtomGateBCResult { Verdict = AtomGateBCVerdict.Pass, Kind = K, Shape = ignore ? "randomChance-ignored(ignoreRandomTrigger)" : "randomChance-skipped(ref<=0)", Vacuous = !ptLive, CountDormant = !ccAbsent };
                skip.DormantFields = ccAbsent ? new string[0] : DormantCountNames(cc);
                // 结论恒真（不比），但原版仍会落 :95 计数段调 GetTargets(checkMaxTargets=1)：若 countCriteria 是「ta!=0 ∧ maxTargets>=1 ∧ 随机抽取方法」，原版在那里仍可能掷骰（✅ 只标注 NeedsRandom，合同自身绝不掷、不委托）。
                skip.NeedsRandom = !ccAbsent && ccTa != TaAny && cc.maxTargets >= 1 && !IsDeterministicSelectMethod(cc.targetSelectMethod);
                skip.Reason = "triggerIf=8 但 " + (ignore ? "ignoreRandomTrigger=true ⇒ 原版跳过随机支" : "referenceValue=" + rv + "<=0 ⇒ 原版 :53 不成立、不进随机支")
                    + "；落计数段后 :135 `else if(local_28 != 8)` 不比较 ⇒ return true（恒真；countCriteria 即使有载荷也不影响结论，合同不调用计数层=零 RNG）";
                return skip;
            }

            // —— triggerIf=0 NotApplicable（live 53 行）：原版数完不比较，LogError 后照样 true ⇒ 比较档休眠 ——
            if (ti == IfNotApplicable)
            {
                var r0 = new AtomGateBCResult { Verdict = AtomGateBCVerdict.Pass, Kind = K, Shape = (ptLive ? "playerTurn=" + pt + ";triggerIf=0(noCompare)" : "triggerIf=0(noCompare)"), Vacuous = !ptLive, CountDormant = !ccAbsent };
                var dl = new List<string>();
                if (!ccAbsent) { dl.Add("countCriteria"); dl.AddRange(DormantCountNames(cc)); }
                if (rv != 0) dl.Add("referenceValue");
                r0.DormantFields = dl.ToArray();
                // 同 skip：ti==0 时原版 :95-101 仍先 GetTargets 再 LogError+return true ⇒ 休眠计数若带随机裁剪仍会推进 RNG；只标注，合同不掷、不委托。
                r0.NeedsRandom = !ccAbsent && ccTa != TaAny && cc.maxTargets >= 1 && !IsDeterministicSelectMethod(cc.targetSelectMethod);
                r0.Reason = "triggerIf=0(NotApplicable) 不是比较档：原版 :119-146 对非 1/2/3/8 CustomDebug.LogError 后照样 return true（参考值/referenceValue 与 countCriteria 均不参与结论）⇒ 恒真"+ (pt != 0 ? "；playerTurn=" + pt + " 那道闸仍已先行判过" : "") + "；合同不调用旧 CountEval（不产生其 LogError 旁路）=零 RNG";
                return r0;
            }

            // —— 1/2/3 比较档 ——
            if (rv < 0)
                return Indet(K, "triggerIf=" + ti, "triggerIf=" + ti + " 比较档的 referenceValue=" + rv + "<0：truth 缺键=0，负值只可能是未知/哨兵（CountEval 视 -1 为 Unknown）⇒ 判不了");
            if (ccAbsent)
            {
                var ra = new AtomGateBCResult { Verdict = AtomGateBCVerdict.Pass, Kind = K, Shape = "countAbsent(ta=any)", Vacuous = !ptLive, CountDormant = false };
                ra.Reason = "countCriteria 缺席/全 0（原版非 null 全 0 对象，targetsAffected=0 any）：原版 :97 整段跳过 ⇒ return true，不比 triggerIf/referenceValue=" + rv + "（此比较档无对象可数=休眠）";
                return ra;
            }
            bool ccAny = ccTa == TaAny;
            if (ccAny)
            {
                var rc = new AtomGateBCResult { Verdict = AtomGateBCVerdict.Pass, Kind = K, Shape = "countAny(ta=0)", Vacuous = !ptLive, CountDormant = true };
                rc.DormantFields = DormantCountNames(cc);
                rc.Reason = "countCriteria.targetsAffected=0(any)：原版 :97 整段跳过 ⇒ return true；countCriteria 其余非零筛格与 triggerIf/referenceValue 全不参与（K04 休眠残键）";
                return rc;
            }

            // —— countCriteria 非零且 ta!=0：进入计数层（先做闸前封闭/RNG 拦截，再委托唯一组件）——
            const string KC = "CountCriteria";
            string shape = "count:ta=" + ccTa + ",ti=" + ti + ",co=" + co + ",ref=" + rv;
            if (input == null || input.Ctx == null)
                return Indet(KC, shape, "countCriteria 计数层需要 BattleContext 棋盘/资源/墓地快照（ctx=null ⇒ 原版/CountEval 判不了）");
            if (input.Owner < 0 || input.Owner > 1)
                return Indet(KC, shape, "countCriteria 计数层需要 owner=thisCard.isPlayer 座位快照（0/1），本次=" + input.Owner);
            if (input.ThisCard == null)
                return Indet(KC, shape, "countCriteria 计数层缺 thisCard 单位快照（原版 GetTargets 以 thisCard 为 has 载体；CountEval 的 actor 也要它判 includeSelf/同方−1）⇒ 判不了");
            if (cc.excludeCondition != 0)
                return Indet(KC, shape, "countCriteria.excludeCondition=" + cc.excludeCondition + "≠0：CountEval.MeetsBoardCriteria 只收 conditionsFilter、不收取反标志（truth 实有 SAU52 模板 Self-Destruction 此形）⇒ 本合同不静默忽略、判不了");
            if (cc.excludeEnchantments != null && cc.excludeEnchantments.Length > 0)
                return Indet(KC, shape, "countCriteria.excludeEnchantments 非空：truth 只留 m_PathID（EnvActingCriteriaFromTruth 丢该表）⇒ 判不了");
            if (cc.maxTargets < 0 || cc.targetSelectMethod < 0)
                return Indet(KC, shape, "countCriteria.maxTargets/targetSelectMethod 为负（未知哨兵）⇒ 判不了");

            var set = RuleCore.EnvActingCriteriaFromTruth(cc);
            if (set == null) return Indet(KC, shape, "countCriteria 映射不出 CountSetSpec");
            set.PlayerTurn = pt;

            // 原版 GetTargets(checkMaxTargets=1) 的尾段随机裁剪会消耗 RNG（:1252-1273 逐个 GetRandomInt(0,pool.Count)）。
            // CountEval 对随机档不掷、只在加权档返回 gap；纯计数档直接给 min(count,max) 不掷 —— 后者与原版 RNG 流不一致 ⇒ 合同层直接拦截、零 RNG。
            bool maxOn = set.MaxTargets >= 1;
            int method = set.TargetSelectMethod;
            bool randomPickMethod = !IsDeterministicSelectMethod(method);   // 原版 :1252 default：0 random / 4 cardTarget / 其它越界值都进随机抽循环
            if (maxOn && co == CountEnemiesMinusAllies)
            {
                // 🔴 既有 CountEval 的加权+裁剪档在本会话只读核对时发现潜在偏差（本轮不改旧组件）：CountEval.MeetsBoardCriteria 在 countOptions=10 且 maxTargets>=1 时
                //    needCands=true ⇒ CountSet 的收集档只累加“命中个数”(+1)，真正的同方−1/异方+1 权重只在未收集档或 ApplyMaxTargets 的裁剪后求和里做；
                //    而 ApplyMaxTargets 开头 `if (max < 1 || count <= max) return count;` 直接返回未加权的命中数 ⇒ count<=maxTargets 时会拿原始个数去比（原版 :104-118 是在 GetTargets 截断后的表上逐候选累加权重）。
                //    live truth countOptions=10 共 0 行 ⇒ 今天零自然影响；封闭合同不继承该未证档：加权+maxTargets>=1 整形状判不了（不委托），待 CountEval 所有者另证/修。
                var rw = Indet(KC, shape + ",maxTargets=" + set.MaxTargets + ",method=" + method, "countOptions=10 加权档 + maxTargets=" + set.MaxTargets + ">=1：既有 CountEval 的收集档在 count<=maxTargets 时返回未加权命中个数（ApplyMaxTargets 早退 return count），与原版截断后逐候选同方−1/异方+1 累加不符 ⇒ 合同不委托、不继承、判不了（live countOptions=10 为 0 行，零自然影响；待旧组件所有者裁定）");
                rw.NeedsRandom = randomPickMethod;   // 随机抽取方法在原版 pool.Count>maxTargets 时还会掷骰；合同不掷
                return rw;
            }
            if (maxOn && co == CountAllTargets && randomPickMethod)
            {
                var rx = new AtomGateBCResult { Verdict = AtomGateBCVerdict.Indeterminate, Kind = KC, Shape = shape + ",maxTargets=" + set.MaxTargets + ",method=" + method, NeedsRandom = true, CountLayerDelegated = false };
                rx.Reason = "countCriteria.maxTargets=" + set.MaxTargets + ">=1 且 targetSelectMethod=" + method + " 属随机抽取档：原版 GetTargets(checkMaxTargets=1) 在 pool.Count>maxTargets 时逐个 GetRandomInt 抽签并删池（:1252-1273）；"
                    + "纯计数结论 min(count,max) 虽确定，但原版 RNG 流会被推进 maxTargets 次 ⇒ 零 RNG 合同不代掷、不委托 CountEval（避免掩盖未消耗的随机）⇒ 判不了+NeedsRandom";
                return rx;
            }

            var gate = new CardDef.BoardGateSpec
            {
                CountOption = co,
                StatOption = ti,
                ReferenceValue = rv,
                CountSet = set,
            };
            string gap;
            bool? ok = CountEval.MeetsBoardCriteria(input.Ctx, input.Owner, gate, input.ThisCard, out gap, ignoreRandom: false, cond: cc.conditionsFilter, target: input.TargetCard, targetKnown: input.TargetCard != null);
            var r = new AtomGateBCResult { Kind = KC, Shape = shape, CountLayerDelegated = true };
            if (ok == null)
            {
                r.Verdict = AtomGateBCVerdict.Indeterminate;
                // 加权裁剪的随机档：CountEval 对 count>max 且方法∈{0,4,…} 返回 gap；原版此处也会掷骰 ⇒ 标注 NeedsRandom（本闸仍未掷）。
                if (maxOn && co == CountEnemiesMinusAllies && randomPickMethod) r.NeedsRandom = true;
                r.Reason = "CountEval.MeetsBoardCriteria 判不了 countCriteria（计数层未闭合 ⇒ 整卡不认领）：" + (string.IsNullOrEmpty(gap) ? "（未给原因）" : gap);
                return r;
            }
            r.Verdict = ok.Value ? AtomGateBCVerdict.Pass : AtomGateBCVerdict.Reject;
            r.Reason = "CountEval.MeetsBoardCriteria(countCriteria ta=" + ccTa + " countOptions=" + co + " triggerIf=" + ti + " ref=" + rv + ") ⇒ " + (ok.Value ? "Pass" : "Reject") + (string.IsNullOrEmpty(gap) ? "" : "；" + gap);
            return r;
        }

        // ═══════════════════════════════════════════════════════════════════════════════════════════════════════
        //  组合入口（仍只读、零生产调用）：按原版 CanTriggerAbility 的 && 次序只跑本闸两环：acting → board（含 count）
        // ═══════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>组合评估一条 ability 的 actingCardCriteria 与 boardCriteria（含 countCriteria）。
        /// ⛔ 不评估 ability.targetCriteria / multiCountCriteria（前者 gate1，后者是重复触发放大器不在本闸）；调用方仍须自行过那两闸与付费/上下文闸。
        /// 短路次序 = 原版 :131-141：acting 先；acting 非 Pass（Reject 或 Indeterminate）立即返回；再 board。两者 Pass ⇒ Pass（仅当两者都 Vacuous 才 Vacuous）。</summary>
        public static AtomGateBCResult EvaluateAbilityCriteria(AtomGateBCInput input, CardAbilitiesTruth.AbilityDto ability)
        {
            if (ability == null) return Indet("Ability", "null", "ability 为 null");
            var a = EvaluateActingCardCriteria(input, ability.actingCardCriteria);
            if (a.Verdict != AtomGateBCVerdict.Pass) return a;
            var b = EvaluateBoardCriteria(input, ability.boardCriteria);
            if (b.Verdict != AtomGateBCVerdict.Pass) return b;
            var both = new AtomGateBCResult
            {
                Verdict = AtomGateBCVerdict.Pass, Kind = b.Vacuous ? "ActingCardCriteria" : b.Kind,
                Shape = "acting[" + a.Shape + "]+board[" + b.Shape + "]",
                Vacuous = a.Vacuous && b.Vacuous,
                CountDormant = b.CountDormant, CountLayerDelegated = b.CountLayerDelegated,
                DormantFields = MergeNames(a.Vacuous ? a.DormantFields : new string[0], b.DormantFields),
                Reason = "acting: " + (a.Reason ?? "") + " || board: " + (b.Reason ?? ""),
            };
            return both;
        }

        // ═══════════════════════════════════════════════════════════════════════════════════════════════════════
        //  休眠残键登记（K04 口径）：只列出该形状下原版不读/读了不比的可疑残键名；⛔ 不把它们的值用在任何判定里。
        // ═══════════════════════════════════════════════════════════════════════════════════════════════════════
        static void AddInt(List<string> l, string name, int v) { if (v != 0) l.Add(name); }

        /// <summary>36 格 + 两表中的非零格（跳过 exceptA/exceptB）。</summary>
        static List<string> NonZeroNames(CardAbilitiesTruth.CriteriaDto c, string exceptA, string exceptB)
        {
            var l = new List<string>();
            if (c == null) return l;
            Action<string, int> A = delegate (string n, int v) { if (v != 0 && n != exceptA && n != exceptB) l.Add(n); };
            A("targetsAffected", c.targetsAffected); A("friendlyUnits", c.friendlyUnits); A("enemyUnits", c.enemyUnits);
            A("includeHero", c.includeHero); A("includeMinions", c.includeMinions); A("includeSpells", c.includeSpells); A("includeWhispers", c.includeWhispers);
            A("includeWeapons", c.includeWeapons); A("includeRemnants", c.includeRemnants); A("includeHeroParts", c.includeHeroParts); A("includeSelf", c.includeSelf);
            A("excludeNotSelf", c.excludeNotSelf); A("excludeSimilarCards", c.excludeSimilarCards); A("excludeTargetted", c.excludeTargetted);
            A("excludeFriendlyHero", c.excludeFriendlyHero); A("excludeEnemyHero", c.excludeEnemyHero);
            A("chosenArmy", c.chosenArmy); A("armyFilter", c.armyFilter); A("keywordFilter", c.keywordFilter); A("excludeRace", c.excludeRace);
            A("traitsFilter", c.traitsFilter); A("conditionsFilter", c.conditionsFilter); A("excludeTrait", c.excludeTrait); A("excludeCondition", c.excludeCondition);
            A("maxTargets", c.maxTargets); A("targetSelectMethod", c.targetSelectMethod);
            A("attackFilter", c.attackFilter); A("attackFilterOption", c.attackFilterOption);
            A("currentHealthFilter", c.currentHealthFilter); A("currentHealthFilterOption", c.currentHealthFilterOption);
            A("manaCostFilter", c.manaCostFilter); A("manaCostFilterOption", c.manaCostFilterOption);
            A("rarityFilter", c.rarityFilter); A("rarityFilterOption", c.rarityFilterOption); A("spellType", c.spellType);
            A("selectFromChooseResolution", c.selectFromChooseResolution);
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0 && "filterSpecificCards" != exceptA && "filterSpecificCards" != exceptB) l.Add("filterSpecificCards");
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0 && "excludeEnchantments" != exceptA && "excludeEnchantments" != exceptB) l.Add("excludeEnchantments");
            // BoardCriteria 自有标量（只应在 board 位非零；误挂 acting 位时原版 CheckIfMeetsCriteria 同样不读）
            A("playerTurn", c.playerTurn); A("countOptions", c.countOptions); A("triggerIf", c.triggerIf); A("referenceValue", c.referenceValue);
            if (c.countCriteria != null && !RuleCore.TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) l.Add("countCriteria");
            return l;
        }

        /// <summary>acting ta=10 常规档里原版 CheckIfMeetsCriteria **从不读**的格（非零即休眠）：includeWeapons/includeHeroParts（:280-293 只读四格卡种，无卡种落这两格）、excludeTargetted（全树无读者）、maxTargets/targetSelectMethod/selectFromChooseResolution（不是筛：CheckIfMeetsCriteria 不读）以及 BoardCriteria 四个自有标量/嵌套。</summary>
        static List<string> DeadAtActingTa10(CardAbilitiesTruth.CriteriaDto c)
        {
            var l = new List<string>();
            if (c == null) return l;
            AddInt(l, "includeWeapons", c.includeWeapons); AddInt(l, "includeHeroParts", c.includeHeroParts); AddInt(l, "excludeTargetted", c.excludeTargetted);
            AddInt(l, "maxTargets", c.maxTargets); AddInt(l, "targetSelectMethod", c.targetSelectMethod); AddInt(l, "selectFromChooseResolution", c.selectFromChooseResolution);
            AddInt(l, "playerTurn", c.playerTurn); AddInt(l, "countOptions", c.countOptions); AddInt(l, "triggerIf", c.triggerIf); AddInt(l, "referenceValue", c.referenceValue);
            if (c.countCriteria != null && !RuleCore.TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) l.Add("countCriteria");
            return l;
        }

        /// <summary>countCriteria 内部非零格（除 targetsAffected 外的休眠残键名，前缀 countCriteria.）。</summary>
        static string[] DormantCountNames(CardAbilitiesTruth.CriteriaDto cc)
        {
            var names = NonZeroNames(cc, "targetsAffected", null);
            for (int i = 0; i < names.Count; i++) names[i] = "countCriteria." + names[i];
            return names.ToArray();
        }

        static string[] MergeNames(string[] a, string[] b)
        {
            if (a == null || a.Length == 0) return b ?? new string[0];
            if (b == null || b.Length == 0) return a;
            var l = new List<string>(a); l.AddRange(b); return l.ToArray();
        }
    }
}
