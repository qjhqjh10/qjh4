// StructuredAbility_Ash73.cs — 会话 483 · B483「ASH73 Whirling Death 整卡 3 行」结构化 owner（单个新 owner；白名单只此一卡三行）
//
// ── 白名单（逐行，禁通配；同一张卡的整副正文一起认领）──────────────────────────────────────────────────
//   ASH73|normal|0|0  B02  ability[0] trigger0 ThisCardPlayed · logic[0] ca10 doDamage（点定 5 点 Ability 伤害）
//   ASH73|normal|0|1  B12  ability[0] trigger0 ThisCardPlayed · logic[1] ca325 followResolutionIfPreviousMeetsCriteria（条件跟进）
//   ASH73|normal|1|0  B13  ability[1] trigger410 FollowUpResolution · ctx50 InPlayOrCementery · actingCardCriteria ta20 self · logic[0] ca10 doDamage（原目标相邻 2 点 Normal）
//   ⛔ 不认 DA14/DA29/其它 ca325、其它 trigger410、GOF31/AM54/SW56 等任何行；只在 live truth + 运行时卡/行/36 格逐项成立时认领。
//
// ── 整副形状（truth=cards_truth.json；规则卡 wf_rulecard v0.5.0 `_tmp_view/s483_rulecard/ASH73.md`）──────────
//   ASH73 Whirling Death · SaimHann · cost5 · cardType20 Tactic · spellType0 · targeted1 · maxTargets2（AI 选靶用）· keyword0
//   abilities[0] trigger0（ability 级全默认，canon=null）
//     logic[0] ca10 doDamage · pa0 · fm0 · chance0 · checkIfCasterInPlay0 · multiplier 缺省
//       targetCriteria{ta30 target 仅此一格}
//       damage{min5 max5 type3 Ability valueOptions0}
//     logic[1] ca325 followResolutionIfPreviousMeetsCriteria · pa0 · fm0 · chance0 · checkIfCasterInPlay0 · multiplier 缺省
//       targetCriteria{ta10 allFiltered · friendlyUnits1 · enemyUnits1 · includeHero1 · includeMinions1 · conditionsFilter220 · excludeCondition0(缺省) · maxTargets0 · 其余缺省}
//       damage{min5 max5 type3 valueOptions0} ← SO 残留：ca325 分支不读本行伤害（与 GOF31 logic[1] 的休眠块同理）
//   abilities[1] trigger410 · abilityContext50 InPlayOrCementery · actingCardCriteria{ta20 self} · targetCriteria 缺省(any) · boardCriteria 缺省 · multiCountCriteria 缺省
//     logic[0] ca10 doDamage · pa0 · fm0 · chance0 · checkIfCasterInPlay0 · multiplier 缺省
//       targetCriteria{ta110 adjacentToTargetIfMeetsCriteria · friendlyUnits1 · enemyUnits1 · includeHero1 · includeMinions1 · includeRemnants1 · maxTargets2 · targetSelectMethod0 · 其余缺省}
//       damage{min2 max2 type0 Normal valueOptions0}
//   无附魔模板、无 buff/heal/handBuff/manaBuff/summon 载荷（truth 逐块核中性）。
//
// ── 原版机制实读（第一权威 Ghidra `d:/2/tools/decomp_full`；可读 C# 只做旁证）──────────────────────────────
//   ① 打出战术 → RawCardScript.TriggerAbilities(trigger0) → 同 ability 的 logic[] 按序逐个 PlayAbility（A112/A113）。
//   ② logic[0] ca10（AbilityLogic__PlayAbility.c:1461-1508；clean AbilityLogic.cs case10）：
//      prologue 已先算 possibleTargets=GetTargets(ta30 → [targetCard])。damageCriteria{opt0,min5,max5,type3} 经 GetValueFromCriteria 算一次 =5（opt0∧min==max 不掷）；
//      DealMultiDamage(bm, DamageInfo(actingCard=thisCard=ASH73, value5, type3), possibleTargets, priority, checkIfCasterInPlay, casterCard=thisCard=ASH73, block, fast=0)。
//      DealMultiDamage.c:40-107：**先**把 ActionType9（整表+同一 DamageInfo）入队 AddAutoActionToQueue；**随后同步**对目标表每一项
//      CardScript.RecordPendingDamage(target,同一DamageInfo)（:101-107）→ CardScript__RecordPendingDamage.c 把该 DamageInfo 追加进目标 +0xf8 pendingDamage 列表。
//      回到 PlayAbility：case10/13 的跳出走 LAB_18081cc80 → LAB_18081cc87 AbilityLogic__SetPreviousAbilityTargets(this, possibleTargets)
//      （clean AbilityLogic.cs:469-494 同一语义：SetPreviousAbilityTargets(list112=possibleTargets)）⇒ 静态 previousAbilityTargets = logic[0] 的目标表 = [点定者 T]。
//   ③ logic[1] ca325：AbilityLogic.PlayAbility 进入本行 prologue（clean 同构；规则卡 A057/A058 等已实读）先按**本行自己** criteria 调 GetTargets →
//      possibleTargets = ta10 过滤池。此刻 ② 的 pending 已记上、伤害动作尚未出队出队 ⇒ 候选 T 仍是在场活着、只是 pendingDamage 非空 ⇒
//      MeetsConditionCriteria case220（A035–A037）= CardScript.EnoughPendingDamageToDie(T)：pending 非空 → EnoughPendingDamageToDieWithDamageValues(T, values[5], types[3])
//      「把这笔将结伤害按原版预览算式折算后是否足以判死」（引擎唯一等价物 RuleCore.WouldKillByEntries(T, [5])）。**excludeCondition 缺省0 ⇒ 取正条件「将死」**。
//      Ghidra PlayAbility.c:2420-2478：ref=GetRefCard()=previousAbilityTargets[0]=T；ref 空 → warning 不排；possibleTargets.Contains(ref) →
//      AddFollowAfterResolution(bm, abilityData.thisCard=ASH73, abilityData.targetCard=T, priority, 0) 入队 ActionType58（A040/A041）；否则只 PlayAnim 返回。
//      ⇒ ca325 的「If the target dies」是**入队时刻的将死预测**（pending 记录后立即判），不是「实际已死」；ca325 自身不掷伤害、不读本行 damage/不消费自身目标表出手。
//   ④ 队列：ActionType9（②先入队）在前、ActionType58（③后入队）紧随；同 priority 桶 FIFO ⇒ 先结算 5 点，再出队 follow。
//      ActionType9 出队 ResolveMultiDamage（_ResolveMultiDamage_d__456__MoveNext.c:124-168）：逐目标 GetDeathType→IsInPlay→GetAdjustedDamage→BroadcastUnitDamaged→ReceiveDamage。
//      GetAdjustedDamage.c：type3/type0 均不在 0x1420(type5/10/12) ⇒ 不掷，adjust=5/2；type0/3 不改写。
//      GetDeathType.c:139-147/:248-256：来源卡（action+8 actingCard 或 action+0xd8 casterCard；MultiDamage 的 casterCard=ASH73，cardType20 Tactic）
//      经 SupportMethods.IsSpellType（只认 Tactic20/Whispers40）⇒ **先** return 0x1e(30 Tactic)，不再看 damageType ⇒ 两段伤害的死因都是 Tactic30，不发 180。
//      ReceiveDamage 协程（_ReceiveDamage_d__381__MoveNext.c:308-310）在应用伤害后 ClearPendingDamage(+0xf8 清空) → CheckIfDead；
//      CheckIfDead.c:122-146：不可翻面者置 cardState(+0x228)=5 waitingToDie；可翻面者只把 AddTransformIntoRemnant 入队（都是稍后才离场）⇒
//      轮到 follow 时 T 这个对象**仍占着原兵线列表下标**。a) 非残骸：state5 仍在列表；b) 会翻面：翻面动作排在 follow 之后。
//   ⑤ ActionType58 出队 → ResolveFollowAfterResolution（A0xx）→ action.actingCard 非空 → actingCard.FollowUpResolutionPlayed(action.targetCard=T)
//      → RawCardScript.OnTrigger(410, thisCard=actingCard=ASH73, actingCard=ASH73, targetCard=T)。
//      CardAbility.CanTriggerAbility（clean CardAbility.cs generic else 支 / Ghidra :126-141）：trigger 等；410 不在豁免 ⇒ IsRightContext(ability, thisCard=ASH73)：
//      ctx50 = InPlayOrCementery（Ghidra IsRightContext.c :48-60）= IsInCemetery(ASH73) || IsInPlay(ASH73)（战术打出后已在墓地）；actingCardCriteria{ta20 self}
//      = CheckIfMeetsCriteria(thisCard=ASH73, evaluated=actingCard=ASH73, …) ⇒ 同一对象，真；ability.targetCriteria 缺省(any) → 真；boardCriteria 缺省 → 真。
//   ⑥ 410 ability[1].logic[0] ca10：GetTargets(criteria ta110, thisCard=ASH73, targetCard=T) → Ghidra GetTargets.c:1046-1059：param_5=T 非空 ⇒ pooled=GetAdjacentUnits(bm,T)。
//      BattleManager__GetAdjacentUnits.c:5-22 按 T.isPlayer 取该方 MinionManager；MinionManager__GetAdjacentUnits.c:29-115（clean A114）：
//        · 参考卡=该方督军：先 leftMinions[0]（若有）再 rightMinions[0]（若有）；
//        · 否则在 leftMinions(+0x60) 按引用找到下标 i：先 list[i+1]（外侧，若存在），再 i>0 ? list[i-1] : 该方督军（内侧）；找不到再扫 rightMinions(+0x68) 同法；
//        · 只扫所在那一翼；不含参考卡自己；不滤死活/残骸（过滤交给下一拍）。顺序 = 先外侧后内侧 / 督军先左后右。
//      随后逐候选 FilterMethods.CheckIfMeetsCriteria(thisCard=ASH73, candidate, targetCard=T, criteria)（Ghidra GetTargets.c:1080-1098 反向剔除）：
//        friendlyUnits1+enemyUnits1 ⇒ 两侧都收；includeRemnants1 ⇒ 残骸收；includeHero1/includeMinions1 ⇒ 督军与部队收；无其它筛 ⇒ 相邻表全部通过。
//      maxTargets2 裁剪开关 param_6=1（PlayAbility prologue 传 true）；但 GetAdjacentUnits 结构上至多返回 2 个（督军两翼各 1；随从外侧1+内侧1）⇒ 池≤2 永不裁剪、不掷随机。
//      最后 ca10：一个 DamageInfo{type0 Normal, value2} 打整表；type0 不掷、GetDeathType 仍因 casterCard=ASH73(Tactic) 得 Tactic30；逐目标 IsInPlay 才 ReceiveDamage。
//      残骸邻居：includeRemnants1 收，正常承伤；残骸占格照算相邻。原目标自己永不在其相邻表内。
//   ⑦ 随机合计：一次 ASH73 结算全程 0 次 GetRandomInt（初伤固定5、ca325 不裁、相邻表≤2 永不触发 maxTargets2 裁剪、续伤固定2）。
//
// ── 本引擎如何忠实建模时序（不造平行系统；同步边界如实标）────────────────────────────────────────────────
//   G1 战术正文入口（StructuredAbility_GatedTrait.RunTacticBodyOpsWithGatedTraitR2Owner 在 GSC45 未命中后问本 owner）：
//      认领整卡 → 在**初伤之前**做原版 ca325 的同样预测：predicted = WouldKillByEntries(T,[5])（+ ctx.IsPendingDeath 对应 state5）；
//      refValid = predicted ∧ T 仍是在场非残骸的合法 ta10 候选（TargetCriteriaEval.Matches 用运行时 (0,1) 36 格、cond 另由此处 predicted 承担）。
//      若 refValid ⇒ 先按 MobEvent300Rules.AdjacentUnits(ctx,T) 定格相邻表（= 原版 follow 出队时 T 仍占原位的同一张表；本引擎 Hurt 会当场移除/翻面目标，故必须在 Hurt 前取）。
//      然后才走唯一伤害口 Hurt(T, 5, deathType=Tactic30, kind=Spell)（actingCard=null：战术无 UnitState 载体；死因按原版 GetDeathType 的 source=ASH73 Tactic 显式落 30）。
//      旧正文 ops（EffectText 两 op + targetdies postcheck + 旧相邻近似）整套不跑（return true）。
//   G2 后续出队（CardAbilityDispatch_B116.DispatchCardAbilityRows trigger0 ca325 行、旧 B116 分支之前问本 owner）：
//      仅有 G1 留下的本条 pending（按 ctx+inst 匹配；无则返回 false，旧路逐字不变 ⇒ B116W27 直调仍 0 拍）才认领。
//      Armed=false（ca325 ref 不在 possibleTargets）⇒ 记 NotArmed、无事件无伤害、返回 true。
//      Armed=true ⇒ 本引擎 tactic-body 已把 inst 放进弃牌堆（EffectResolver.cs:2877）→ 此刻 ps.IsInCemetery(inst) 等价原版 ctx50；不过 ⇒ Ctx50Rejects、无事件无伤害。
//      过闸 ⇒ 复用 EmitFollowUpResolution 发 1 拍（conditionally：只有 Armed 才发）；按 G1 定格的相邻表原序过 TargetCriteriaEval.Matches(运行时 (1,0) 36 格) →
//      永不触发的通用 maxTargets 随机裁剪（保留原版算式）→ 唯一伤害口 Hurt(每个合法且仍在场的邻居, 2, deathType=Tactic30, kind=Spell)。
//   G3 旧「战术尾部无条件发一拍 FollowUpResolution」的表现近似（EffectResolver.cs:2921）在 owner 认领本条时让路：+ !StructuredAsh73SuppressesLegacyFollowBeat(ctx, card)。
//      未认领（Synapse 由旧路复读 / 形状漂移）时无 pending 记录 ⇒ 条件为假 ⇒ 旧拍照旧。⇒ 单 owner、无双发、无漏拍。
//
// ── 同步边界（如实标，未宣称逐拍等价）─────────────────────────────────────────────────────────────────────
//   · 原版「伤害动作入队→ca325 预测→follow 入队→稍后出队」；本引擎在 tactic-body 队列动作内同步预测+初伤，follow 在紧随其后的 cardax 队列动作内同步续伤。
//     预测在初伤**之前**用 WouldKillByEntries(T,[5]) 求得，与「先 RecordPendingDamage 再 EnoughPendingDamageToDie」同一时点（pending 唯一一项=本次 5 点；
//     未建模同刻其它已入队未结算动作留在 T 身上的旧 pending 项——正常出牌主阶段不存在；原版预览算式与真实结算本来各走一套，本 owner 两半各用对应一套）。
//   · 预测为真而实际 Hurt 未致死（或反之）时，是否跟进只看预测（= 原版 ca325 入队闸），不看 Hurt 后 T 的生死；
//   · 相邻表在初伤前定格 = 原版 follow 出队时 T 仍占原位的列表；若初伤致 T 翻面，本引擎当场换成残骸对象（同 Instance 新 UnitState），follow 仍按原邻居对象打其 2 点；
//   · Hurt 同步逐目标；死亡触发/广播内部次序仍沿用既有 Hurt 语义（同 GOF97/SAU52/GOF31 边界）。
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const int Ash73TriggerThisCardPlayed = 0;
        internal const int Ash73TriggerFollowUpResolution = 410;
        internal const int Ash73CaDoDamage = 10;
        internal const int Ash73CaFollowIfPreviousMeetsCriteria = 325;
        internal const int Ash73AbilityContextInPlayOrCemetery = 50;
        internal const int Ash73TaTarget = 30;
        internal const int Ash73TaAllFiltered = 10;
        internal const int Ash73TaAdjacentToTargetIfMeetsCriteria = 110;
        internal const int Ash73ConditionEnoughPendingDamageToDie = 220;
        internal const int Ash73DamageTypeNormal = 0;
        internal const int Ash73DamageTypeAbility = 3;
        internal const int Ash73InitialDamage = 5;
        internal const int Ash73FollowDamage = 2;
        internal const int Ash73FollowMaxTargets = 2;
        internal const int Ash73DeathTypeTactic = UnitDeathType.Tactic;
        static readonly int[] Ash73PendingInitialValues = { Ash73InitialDamage };

        sealed class StructuredAsh73Row
        {
            public string CardId, Name;
            public int Cost, CardType, Targeted, MaxTargets;
            public string Ability0Canon, Logic00Canon, Logic01Canon, Ability1Canon, Logic10Canon;
        }

        sealed class StructuredAsh73Plan
        {
            public StructuredAsh73Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability0, Ability1;
            public CardAbilitiesTruth.LogicDto Logic00, Logic01, Logic10;
            public CardDef.TriggerAbilityIndexSpec[] RowsTrigger0, RowsTrigger410;
            public CardDef.CountSetSpec Spec00, Spec01, Spec10, Acting1;
            public string CardId;
        }

        /// <summary>Edit-only readout for DATA assertions (never participates in gameplay decisions).</summary>
        public sealed class Ash73Snapshot
        {
            public string CardId, Name;
            public string Ability0Canon, Logic00Canon, Logic01Canon, Ability1Canon, Logic10Canon;
            public int Cost, CardType, Targeted, MaxTargets;
        }

        // 真值快照：cards_truth.json live 实读经 GtCanonAbility/GtCanonLogic（同规则卡 wf_rulecard.py v0.5.0）。
        static readonly StructuredAsh73Row[] _structuredAsh73Rows =
        {
            new StructuredAsh73Row
            {
                CardId = "ASH73", Name = "Whirling Death", Cost = 5, CardType = 20, Targeted = 1, MaxTargets = 2,
                Ability0Canon = null,
                Logic00Canon = "chosenAbility=10;damage=damageType=3;maxDamage=5;minDamage=5;targetCriteria=targetsAffected=30",
                Logic01Canon = "chosenAbility=325;damage=damageType=3;maxDamage=5;minDamage=5;targetCriteria=conditionsFilter=220;enemyUnits=1;friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                Ability1Canon = "abilityContext=50;actingCardCriteria=targetsAffected=20;trigger=410",
                Logic10Canon = "chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=enemyUnits=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=2;targetsAffected=110",
            },
        };

        /// <summary>一条 ASH73 的待结记录：tactic-body 预测/定格 → 紧随的 cardax 出队消费。不是游戏状态、不改 UnitState。</summary>
        sealed class StructuredAsh73Pending
        {
            public string CardId;
            public CardInstance Inst;
            public int Turn;
            public UnitState Target;
            public int TargetOwner;
            public bool Armed;                    // ca325 ref ∈ possibleTargets（原版已把 ActionType58 入队）
            public List<UnitState> Adjacent;      // Armed 时：初伤前定格的相邻表（原版 GetAdjacentUnits 原序）
            public bool Consumed;
        }

        // `ConditionalWeakTable` ⇒ 不把 ctx 钉住（同 RuleCore 既有 PendingDefence 等写法）。
        static readonly ConditionalWeakTable<BattleContext, List<StructuredAsh73Pending>> _b483Ash73PendingByCtx =
            new ConditionalWeakTable<BattleContext, List<StructuredAsh73Pending>>();

        internal static int _b483Ash73Executions;        // 战术正文入口认领整卡次数（含无点定目标）
        internal static int _b483Ash73InitialInvoked;    // 真对合法在场目标调用初伤 Hurt 的次数
        internal static int _b483Ash73InitialDealt;      // 初伤 Hurt 返回的 dealt 之和
        internal static int _b483Ash73PredictedKills;    // 初伤前 WouldKillByEntries([5]) 判「将死」的次数
        internal static int _b483Ash73RefAccepted;       // 将死 ∧ 仍在 ta10 合法池（ref 有效、follow 已排）次数
        internal static int _b483Ash73FollowClaims;      // cardax ca325 行被本 owner 认领次数（含 NotArmed / ctx50 拒）
        internal static int _b483Ash73FollowNotArmed;    // ref 无效 ⇒ 原版未排 follow
        internal static int _b483Ash73FollowRuns;        // Armed ∧ ctx50 过 ⇒ 真进 410 身体
        internal static int _b483Ash73Ctx50Rejects;      // 410 ctx50 运行期闸拒绝次数
        internal static int _b483Ash73AdjacentPooled;    // 410 GetTargets 候选池（定格相邻表）累计个数
        internal static int _b483Ash73AdjacentTargets;   // 过 criteria（裁剪前）累计个数
        internal static int _b483Ash73FollowHits;        // 续伤真调用 Hurt 的累计目标数
        internal static int _b483Ash73FollowDealt;       // 续伤 Hurt 返回 dealt 之和

        public static int StructuredAsh73ExecutionsForTest { get { return _b483Ash73Executions; } }
        public static int StructuredAsh73InitialInvokedForTest { get { return _b483Ash73InitialInvoked; } }
        public static int StructuredAsh73InitialDealtForTest { get { return _b483Ash73InitialDealt; } }
        public static int StructuredAsh73PredictedKillsForTest { get { return _b483Ash73PredictedKills; } }
        public static int StructuredAsh73RefAcceptedForTest { get { return _b483Ash73RefAccepted; } }
        public static int StructuredAsh73FollowClaimsForTest { get { return _b483Ash73FollowClaims; } }
        public static int StructuredAsh73FollowNotArmedForTest { get { return _b483Ash73FollowNotArmed; } }
        public static int StructuredAsh73FollowRunsForTest { get { return _b483Ash73FollowRuns; } }
        public static int StructuredAsh73Ctx50RejectsForTest { get { return _b483Ash73Ctx50Rejects; } }
        public static int StructuredAsh73AdjacentPooledForTest { get { return _b483Ash73AdjacentPooled; } }
        public static int StructuredAsh73AdjacentTargetsForTest { get { return _b483Ash73AdjacentTargets; } }
        public static int StructuredAsh73FollowHitsForTest { get { return _b483Ash73FollowHits; } }
        public static int StructuredAsh73FollowDealtForTest { get { return _b483Ash73FollowDealt; } }

        public static void ResetStructuredAsh73ForTest()
        {
            _b483Ash73Executions = 0; _b483Ash73InitialInvoked = 0; _b483Ash73InitialDealt = 0; _b483Ash73PredictedKills = 0; _b483Ash73RefAccepted = 0;
            _b483Ash73FollowClaims = 0; _b483Ash73FollowNotArmed = 0; _b483Ash73FollowRuns = 0; _b483Ash73Ctx50Rejects = 0;
            _b483Ash73AdjacentPooled = 0; _b483Ash73AdjacentTargets = 0; _b483Ash73FollowHits = 0; _b483Ash73FollowDealt = 0;
            _b483Ash73DriftNoted.Clear();
        }

        static readonly HashSet<string> _b483Ash73DriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredAsh73Drift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "");
            _b483Ash73DriftNoted.Add(key);
            UnityEngine.Debug.LogWarning("[B483-ASH73] 「" + (cardId ?? "?") + "」整卡形状与审计快照不符（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不掷随机、不改状态、不触计数）。");
        }

        static StructuredAsh73Row FindStructuredAsh73Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredAsh73Rows.Length; i++)
                if (string.Equals(_structuredAsh73Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredAsh73Rows[i];
            return null;
        }

        // ── truth DTO 逐格判定（Unity JsonUtility 把缺席嵌套对象物化成非 null 全零；一律按字段值判）──

        static bool Ash73BoardCriteriaAbsent(CardAbilitiesTruth.CriteriaDto bc)
        {
            if (bc == null) return true;
            if (!TruthCriteriaAbsent(bc)) return false;
            if (bc.playerTurn != 0 || bc.countOptions != 0 || bc.triggerIf != 0 || bc.referenceValue != 0) return false;
            var cc = bc.countCriteria;
            if (cc == null) return true;
            if ((cc.filterSpecificCards != null && cc.filterSpecificCards.Length > 0) || (cc.excludeEnchantments != null && cc.excludeEnchantments.Length > 0)) return false;
            return cc.targetsAffected == 0 && cc.friendlyUnits == 0 && cc.enemyUnits == 0 && cc.includeHero == 0 && cc.includeMinions == 0
                && cc.includeSpells == 0 && cc.includeWhispers == 0 && cc.includeWeapons == 0 && cc.includeRemnants == 0 && cc.includeHeroParts == 0
                && cc.includeSelf == 0 && cc.excludeNotSelf == 0 && cc.excludeSimilarCards == 0 && cc.excludeTargetted == 0
                && cc.excludeFriendlyHero == 0 && cc.excludeEnemyHero == 0 && cc.chosenArmy == 0 && cc.armyFilter == 0 && cc.keywordFilter == 0
                && cc.excludeRace == 0 && cc.traitsFilter == 0 && cc.conditionsFilter == 0 && cc.excludeTrait == 0 && cc.excludeCondition == 0
                && cc.maxTargets == 0 && cc.targetSelectMethod == 0 && cc.attackFilter == 0 && cc.attackFilterOption == 0
                && cc.currentHealthFilter == 0 && cc.currentHealthFilterOption == 0 && cc.manaCostFilter == 0 && cc.manaCostFilterOption == 0
                && cc.rarityFilter == 0 && cc.rarityFilterOption == 0 && cc.spellType == 0 && cc.selectFromChooseResolution == 0;
        }

        /// <summary>truth CriteriaDto 精确形状：只允许 ta/friendly/enemy/hero/minions/remnants/conditionsFilter/excludeCondition/maxTargets 九个非零候选位，其余 36 格/2 表全 0/空。</summary>
        static bool Ash73TruthCriteriaExact(CardAbilitiesTruth.CriteriaDto c, int ta, int friendly, int enemy, int hero, int minions, int remnants, int cond, int excludeCond, int maxTargets)
        {
            if (c == null) return false;
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
            return c.targetsAffected == ta && c.friendlyUnits == friendly && c.enemyUnits == enemy && c.includeHero == hero && c.includeMinions == minions
                && c.includeRemnants == remnants && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeHeroParts == 0 && c.includeSelf == 0
                && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0
                && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 0 && c.excludeTrait == 0
                && c.conditionsFilter == cond && c.excludeCondition == excludeCond && c.maxTargets == maxTargets && c.targetSelectMethod == 0
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && c.selectFromChooseResolution == 0
                && c.playerTurn == 0 && c.countOptions == 0 && c.triggerIf == 0 && c.referenceValue == 0;
        }

        static bool Ash73TruthDamageIs(CardAbilitiesTruth.DamageDto d, int min, int max, int type, int valueOptions)
        {
            return d != null && d.minDamage == min && d.maxDamage == max && d.damageType == type && d.valueOptions == valueOptions;
        }

        /// <summary>ca10 行不消费的旁块（heal/handBuff/manaBuff/summon/buff）必须全默认；damage 另行精确核。</summary>
        static bool Ash73OtherBlocksNeutral(CardAbilitiesTruth.LogicDto lg)
        {
            return lg != null && PilotTruthBuffNeutral(lg.buff) && PilotTruthHealNeutral(lg.heal) && PilotTruthHandBuffNeutral(lg.handBuff)
                && PilotTruthManaNeutral(lg.manaBuff) && PilotTruthSummonNeutral(lg.summon);
        }

        /// <summary>运行时 36 格（v25 abilityTargetCriteria 列）逐格判定：只允许 ta/friendly/enemy/hero/minions/remnants/maxTargets 非零；condition 两格不在此结构里（由 AbilityTargetConditionAt 另核）。PlayerTurn 在 logic 行恒 -1 不读。</summary>
        static bool Ash73SpecExact(CardDef.CountSetSpec s, int ta, int friendly, int enemy, int hero, int minions, int remnants, int maxTargets)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            return s.TargetsAffected == ta && s.FriendlyUnits == friendly && s.EnemyUnits == enemy && s.IncludeHero == hero && s.IncludeMinions == minions
                && s.IncludeRemnants == remnants && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == maxTargets && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        static bool Ash73RuntimeConditionNeutral(CardDef.ConditionSpec cond)
        {
            return cond == null || (cond.Condition == 0 && !cond.Exclude);
        }

        /// <summary>严格形状闸：白名单 id + 运行时卡面 + live truth 整卡 canon/逐块/逐格 + 运行时 trigger0/410 行/36 格/条件/伤害表。任一不符 ⇒ false ⇒ 整卡回落旧路。不读局面、不触计数、不掷随机。</summary>
        static bool TryGetStructuredAsh73Plan(CardDef card, out StructuredAsh73Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredAsh73Row(card.Id);
            if (w == null) return false;
            if (card.CardType != w.CardType || card.IsUnit || card.Cost != w.Cost || !string.Equals(card.Name, w.Name, StringComparison.Ordinal))
            { NoteStructuredAsh73Drift(card.Id, "运行时卡面漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " cost=" + card.Cost + " name=" + (card.Name ?? "null")); return false; }
            var tc = CardAbilitiesTruth.Find(w.CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 2) { NoteStructuredAsh73Drift(card.Id, "truth 缺卡或 abilities 数≠2"); return false; }
            if (!string.Equals(tc.name, w.Name, StringComparison.Ordinal) || tc.cardType != w.CardType || tc.keyword != 0 || tc.targeted != w.Targeted || tc.maxTargets != w.MaxTargets
                || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || (tc.cardTraits != null && tc.cardTraits.Length > 0))
            { NoteStructuredAsh73Drift(card.Id, "truth 卡级字段漂移 name=" + (tc.name ?? "null") + " cardType=" + tc.cardType + " targeted=" + tc.targeted + " maxTargets=" + tc.maxTargets); return false; }

            var ab0 = tc.abilities[0]; var ab1 = tc.abilities[1];
            if (ab0 == null || ab1 == null) { NoteStructuredAsh73Drift(card.Id, "truth ability 空"); return false; }
            if (ab0.trigger != Ash73TriggerThisCardPlayed || ab0.logic == null || ab0.logic.Length != 2) { NoteStructuredAsh73Drift(card.Id, "truth ability[0] 不是 trigger0 两 logic"); return false; }
            if (!string.Equals(GtCanonAbility(ab0), w.Ability0Canon, StringComparison.Ordinal)) { NoteStructuredAsh73Drift(card.Id, "ability[0] canonical 漂移 live=[" + (GtCanonAbility(ab0) ?? "null") + "]"); return false; }
            if (ab0.trigger != 0 || ab0.triggerValue != 0 || ab0.priority != 0 || ab0.abilityContext != 0 || ab0.randomAbilityChoice != 0) { NoteStructuredAsh73Drift(card.Id, "ability[0] 头字段非默认"); return false; }
            if (!TruthCriteriaAbsent(ab0.actingCardCriteria) || !TruthCriteriaAbsent(ab0.targetCriteria) || !Ash73BoardCriteriaAbsent(ab0.boardCriteria) || !TruthCriteriaAbsent(ab0.multiCountCriteria))
            { NoteStructuredAsh73Drift(card.Id, "ability[0] 级 criteria 非缺席"); return false; }

            var lg00 = ab0.logic[0]; var lg01 = ab0.logic[1];
            if (lg00 == null || lg01 == null) { NoteStructuredAsh73Drift(card.Id, "ability[0].logic 空"); return false; }
            if (!string.Equals(GtCanonLogic(lg00), w.Logic00Canon, StringComparison.Ordinal)) { NoteStructuredAsh73Drift(card.Id, "logic[0][0] canonical 漂移 live=[" + (GtCanonLogic(lg00) ?? "null") + "]"); return false; }
            if (lg00.chosenAbility != Ash73CaDoDamage || lg00.playersAffected != 0 || lg00.furtherMultiplier != 0 || lg00.chanceOfHappening != 0 || lg00.checkIfCasterInPlay != 0) { NoteStructuredAsh73Drift(card.Id, "logic[0][0] ca10/pa0/fm0/chance0 非快照"); return false; }
            if (!TruthCriteriaAbsent(lg00.multiplier) || !Ash73OtherBlocksNeutral(lg00)) { NoteStructuredAsh73Drift(card.Id, "logic[0][0] multiplier 或旁块非中性"); return false; }
            if (!Ash73TruthDamageIs(lg00.damage, Ash73InitialDamage, Ash73InitialDamage, Ash73DamageTypeAbility, 0)) { NoteStructuredAsh73Drift(card.Id, "logic[0][0] damage 不是 min=max=5 type3 opt0"); return false; }
            if (!Ash73TruthCriteriaExact(lg00.targetCriteria, Ash73TaTarget, 0, 0, 0, 0, 0, 0, 0, 0)) { NoteStructuredAsh73Drift(card.Id, "logic[0][0] targetCriteria 不是仅 ta30 target"); return false; }

            if (!string.Equals(GtCanonLogic(lg01), w.Logic01Canon, StringComparison.Ordinal)) { NoteStructuredAsh73Drift(card.Id, "logic[0][1] canonical 漂移 live=[" + (GtCanonLogic(lg01) ?? "null") + "]"); return false; }
            if (lg01.chosenAbility != Ash73CaFollowIfPreviousMeetsCriteria || lg01.playersAffected != 0 || lg01.furtherMultiplier != 0 || lg01.chanceOfHappening != 0 || lg01.checkIfCasterInPlay != 0) { NoteStructuredAsh73Drift(card.Id, "logic[0][1] ca325 行头字段非快照"); return false; }
            if (!TruthCriteriaAbsent(lg01.multiplier) || !Ash73OtherBlocksNeutral(lg01)) { NoteStructuredAsh73Drift(card.Id, "logic[0][1] multiplier 或旁块非中性"); return false; }
            if (!Ash73TruthDamageIs(lg01.damage, Ash73InitialDamage, Ash73InitialDamage, Ash73DamageTypeAbility, 0)) { NoteStructuredAsh73Drift(card.Id, "logic[0][1] 残留 damage 形状漂移（应 min=max=5 type3 opt0；ca325 不读但属快照）"); return false; }
            if (!Ash73TruthCriteriaExact(lg01.targetCriteria, Ash73TaAllFiltered, 1, 1, 1, 1, 0, Ash73ConditionEnoughPendingDamageToDie, 0, 0)) { NoteStructuredAsh73Drift(card.Id, "logic[0][1] targetCriteria 不是 ta10 双方hero+minions cond220 exclude0 不裁"); return false; }

            if (ab1.trigger != Ash73TriggerFollowUpResolution || ab1.logic == null || ab1.logic.Length != 1) { NoteStructuredAsh73Drift(card.Id, "truth ability[1] 不是 trigger410 单 logic"); return false; }
            if (!string.Equals(GtCanonAbility(ab1), w.Ability1Canon, StringComparison.Ordinal)) { NoteStructuredAsh73Drift(card.Id, "ability[1] canonical 漂移 live=[" + (GtCanonAbility(ab1) ?? "null") + "]"); return false; }
            if (ab1.trigger != Ash73TriggerFollowUpResolution || ab1.triggerValue != 0 || ab1.priority != 0 || ab1.abilityContext != Ash73AbilityContextInPlayOrCemetery || ab1.randomAbilityChoice != 0) { NoteStructuredAsh73Drift(card.Id, "ability[1] 头字段非 trigger410/ctx50/默认"); return false; }
            if (!Ash73TruthCriteriaExact(ab1.actingCardCriteria, 20, 0, 0, 0, 0, 0, 0, 0, 0)) { NoteStructuredAsh73Drift(card.Id, "ability[1].actingCardCriteria 不是仅 ta20 self"); return false; }
            if (!TruthCriteriaAbsent(ab1.targetCriteria) || !Ash73BoardCriteriaAbsent(ab1.boardCriteria) || !TruthCriteriaAbsent(ab1.multiCountCriteria))
            { NoteStructuredAsh73Drift(card.Id, "ability[1] target/board/multiCount 非缺席"); return false; }
            var lg10 = ab1.logic[0];
            if (lg10 == null) { NoteStructuredAsh73Drift(card.Id, "ability[1].logic[0] 空"); return false; }
            if (!string.Equals(GtCanonLogic(lg10), w.Logic10Canon, StringComparison.Ordinal)) { NoteStructuredAsh73Drift(card.Id, "logic[1][0] canonical 漂移 live=[" + (GtCanonLogic(lg10) ?? "null") + "]"); return false; }
            if (lg10.chosenAbility != Ash73CaDoDamage || lg10.playersAffected != 0 || lg10.furtherMultiplier != 0 || lg10.chanceOfHappening != 0 || lg10.checkIfCasterInPlay != 0) { NoteStructuredAsh73Drift(card.Id, "logic[1][0] ca10/pa0/fm0/chance0 非快照"); return false; }
            if (!TruthCriteriaAbsent(lg10.multiplier) || !Ash73OtherBlocksNeutral(lg10)) { NoteStructuredAsh73Drift(card.Id, "logic[1][0] multiplier 或旁块非中性"); return false; }
            if (!Ash73TruthDamageIs(lg10.damage, Ash73FollowDamage, Ash73FollowDamage, Ash73DamageTypeNormal, 0)) { NoteStructuredAsh73Drift(card.Id, "logic[1][0] damage 不是 min=max=2 type0 opt0"); return false; }
            if (!Ash73TruthCriteriaExact(lg10.targetCriteria, Ash73TaAdjacentToTargetIfMeetsCriteria, 1, 1, 1, 1, 1, 0, 0, Ash73FollowMaxTargets)) { NoteStructuredAsh73Drift(card.Id, "logic[1][0] targetCriteria 不是 ta110 双方hero+minions+remnants maxTargets2"); return false; }

            // ── 运行时卡表（普通卡）：trigger0 两行 + trigger410 一行；Ta/Fm/Mult 对普通卡恒 -1，⛔ 不当 truth 读 ──
            var rows0 = card.TriggerAbilityRowsOf(Ash73TriggerThisCardPlayed);
            if (rows0 == null || rows0.Length != 2) { NoteStructuredAsh73Drift(card.Id, "运行时 trigger0 行数≠2 rows=" + (rows0 == null ? "null" : rows0.Length.ToString())); return false; }
            var r00 = rows0[0]; var r01 = rows0[1];
            if (r00 == null || r01 == null || r00.Ab != 0 || r00.Lg != 0 || r00.Trigger != 0 || r00.TriggerValue != 0 || r00.Ca != Ash73CaDoDamage || r00.Pa != 0
                || r01.Ab != 0 || r01.Lg != 1 || r01.Trigger != 0 || r01.TriggerValue != 0 || r01.Ca != Ash73CaFollowIfPreviousMeetsCriteria || r01.Pa != 0)
            { NoteStructuredAsh73Drift(card.Id, "运行时 trigger0 行不是 (0,0,ca10)/(0,1,ca325)"); return false; }
            var spec00 = card.AbilityTargetCriteriaAt(0, 0); var spec01 = card.AbilityTargetCriteriaAt(0, 1); var spec10 = card.AbilityTargetCriteriaAt(1, 0); var acting1 = card.AbilityActingCriteriaAt(1);
            if (!Ash73SpecExact(spec00, Ash73TaTarget, 0, 0, 0, 0, 0, 0) || !Ash73RuntimeConditionNeutral(card.AbilityTargetConditionAt(0, 0)))
            { NoteStructuredAsh73Drift(card.Id, "运行时 (0,0) 36 格/条件与 truth 不一致"); return false; }
            if (!Ash73SpecExact(spec01, Ash73TaAllFiltered, 1, 1, 1, 1, 0, 0))
            { NoteStructuredAsh73Drift(card.Id, "运行时 (0,1) 36 格与 truth 不一致"); return false; }
            // 会话483 主对话订正：普通卡的运行期条件在 `unitConditions` ⇒ `card.Conditions/TryGetCondition(ab,lg,"target")`；
            // `AbilityTargetConditionAt` 只读附魔模板另存的字典（普通卡恒 null）。首跑 DATA.owns 失败即此闸误杀：
            // 应核普通卡 ConditionsVersioned 且整卡只有一条 (ab0,lg1,role target,cond220,ex0) 的正条件「将死」。
            var ordinaryConds = card.Conditions;
            if (!card.ConditionsVersioned || ordinaryConds == null || ordinaryConds.Count != 1)
            { NoteStructuredAsh73Drift(card.Id, "运行时 unitConditions 不是明确版本且恰一条（count=" + (ordinaryConds == null ? "null" : ordinaryConds.Count.ToString()) + " versioned=" + card.ConditionsVersioned + ")"); return false; }
            var cond01 = ordinaryConds[0];
            if (cond01 == null || cond01.Ability != 0 || cond01.Logic != 1 || !string.Equals(cond01.Role, "target", StringComparison.Ordinal)
                || cond01.Condition != Ash73ConditionEnoughPendingDamageToDie || cond01.Exclude)
            { NoteStructuredAsh73Drift(card.Id, "运行时 unitConditions[0] 不是 (ab0,lg1,target,cond220 正条件将死)"); return false; }
            var rows410 = card.TriggerAbilityRowsOf(Ash73TriggerFollowUpResolution);
            if (rows410 == null || rows410.Length != 1) { NoteStructuredAsh73Drift(card.Id, "运行时 trigger410 行数≠1 rows=" + (rows410 == null ? "null" : rows410.Length.ToString())); return false; }
            var r410 = rows410[0];
            if (r410 == null || r410.Ab != 1 || r410.Lg != 0 || r410.Trigger != 410 || r410.TriggerValue != 0 || r410.Ca != Ash73CaDoDamage || r410.Pa != 0)
            { NoteStructuredAsh73Drift(card.Id, "运行时 trigger410 行不是 (ab1,lg0,ca10)"); return false; }
            if (!Ash73SpecExact(spec10, Ash73TaAdjacentToTargetIfMeetsCriteria, 1, 1, 1, 1, 1, Ash73FollowMaxTargets) || !Ash73RuntimeConditionNeutral(card.AbilityTargetConditionAt(1, 0)))
            { NoteStructuredAsh73Drift(card.Id, "运行时 (1,0) 36 格/条件与 truth 不一致"); return false; }
            if (!Ash73SpecExact(acting1, 20, 0, 0, 0, 0, 0, 0)) { NoteStructuredAsh73Drift(card.Id, "运行时 abilityActingCriteria[1] 不是仅 ta20 self"); return false; }
            var level1 = card.AbilityLevelCriteriaAt(1);
            if (level1 != null && !Ash73SpecExact(level1, 0, 0, 0, 0, 0, 0, 0)) { NoteStructuredAsh73Drift(card.Id, "运行时 abilityLevelCriteria[1] 非缺席/非 any"); return false; }
            var dmg00 = card.AbilityDamageAt(0, 0); var dmg01 = card.AbilityDamageAt(0, 1); var dmg10 = card.AbilityDamageAt(1, 0);
            if (dmg00 == null || dmg00.Min != Ash73InitialDamage || dmg00.Max != Ash73InitialDamage || dmg00.ValueOptions != 0 || dmg00.Type != Ash73DamageTypeAbility
                || dmg01 == null || dmg01.Min != Ash73InitialDamage || dmg01.Max != Ash73InitialDamage || dmg01.ValueOptions != 0 || dmg01.Type != Ash73DamageTypeAbility
                || dmg10 == null || dmg10.Min != Ash73FollowDamage || dmg10.Max != Ash73FollowDamage || dmg10.ValueOptions != 0 || dmg10.Type != Ash73DamageTypeNormal)
            { NoteStructuredAsh73Drift(card.Id, "运行时 abilityDamage 三行与 truth 不一致"); return false; }

            plan = new StructuredAsh73Plan { Row = w, Truth = tc, Ability0 = ab0, Ability1 = ab1, Logic00 = lg00, Logic01 = lg01, Logic10 = lg10,
                RowsTrigger0 = rows0, RowsTrigger410 = rows410, Spec00 = spec00, Spec01 = spec01, Spec10 = spec10, Acting1 = acting1, CardId = card.Id };
            return true;
        }

        static List<StructuredAsh73Pending> Ash73PendingList(BattleContext ctx)
        {
            return _b483Ash73PendingByCtx.GetValue(ctx, delegate (BattleContext c) { return new List<StructuredAsh73Pending>(); });
        }

        static bool Ash73OnBoard(BattleContext ctx, UnitState u)
        {
            if (ctx == null || u == null || ctx.Players == null) return false;
            int n = Math.Min(2, ctx.Players.Length);
            for (int p = 0; p < n; p++)
            {
                var ps = ctx.Players[p]; var b = ps != null ? ps.Board : null;
                if (ps == null) continue;
                if (ReferenceEquals(ps.Warlord, u)) return true;
                if (b == null) continue;
                for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return true;
            }
            return false;
        }

        /// <summary>原版 `CardScript.IsInPlay`（state ∈ {2,15,3,17}）在本引擎的已有等价判据：占着棋盘、IsAlive、且不在待死窗口（ctx.IsPendingDeath）。</summary>
        static bool Ash73InPlay(BattleContext ctx, UnitState u)
        {
            return u != null && ctx != null && u.IsAlive && !ctx.IsPendingDeath(u) && Ash73OnBoard(ctx, u);
        }

        /// <summary>原版 ca325 时刻 `EnoughPendingDamageToDie(T)`（pendingDamage 已含本次 5 点）的等价预测：state5 或 WouldKillByEntries(T,[5])。</summary>
        static bool Ash73PendingWouldKill(BattleContext ctx, UnitState target)
        {
            if (target == null) return false;
            if (ctx != null && ctx.IsPendingDeath(target)) return true;   // 原版 EnoughPendingDamageToDie.c:31-32 state==5 → return 1
            return WouldKillByEntries(target, Ash73PendingInitialValues); // 原版 pending 非空 → EnoughPendingDamageToDieWithDamageValues(T, values=[5], types=[3])
        }

        /// <summary>原版 ca325：ref=T 是否 ∈ 本行 GetTargets(criteria (0,1)) 的 possibleTargets。cond220 由调用方以 Ash73PendingWouldKill 的结果承担；此处判其余 36 格/cardType/残骸等（cond:null 不重复筛）。</summary>
        static bool Ash73RefInPossibleTargets(BattleContext ctx, int owner, CardDef card, UnitState target)
        {
            if (ctx == null || card == null || target == null) return false;
            var set = card.AbilityTargetCriteriaAt(0, 1);
            if (set == null) return false;
            string gap;
            bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, target, null, null, target, out gap);
            if (ok == null) { NoteStructuredAsh73Drift(card.Id, "runtime:ca325 criteria eval gap=" + gap); return false; }
            return ok.Value;
        }

        /// <summary>战术正文入口（由 StructuredAbility_GatedTrait.RunTacticBodyOpsWithGatedTraitR2Owner 在 GSC45 未命中之后询问）。
        /// 命中即认领整卡 ability[0]：ca10 先预测 ca325 的将死/ref 有效并定格相邻表 → 再初伤 5（Hurt 唯一口）→ 返回 true（旧正文 ResolveOps 整套不跑）。
        /// 未命中/形状漂移/Synapse 复读 ⇒ false（不触计数、不掷随机、不改状态）⇒ 整卡回落旧路。</summary>
        internal static bool TryExecuteStructuredAsh73Tactic(BattleContext ctx, int owner, CardDef card, CardInstance inst, UnitState chosen)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;   // 同 GOF31/T9/SAU52：突触复读归旧正文链（旧拍/旧正文原样）
            StructuredAsh73Plan plan;
            if (!TryGetStructuredAsh73Plan(card, out plan)) return false;
            var w = plan.Row;
            string by = "结构化B483·" + w.CardId + "·Ash73";
            var list = Ash73PendingList(ctx);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var old = list[i];
                if (old == null || old.Consumed || old.Turn != ctx.Turn || (inst != null && ReferenceEquals(old.Inst, inst)) || (inst == null && old.Inst == null && string.Equals(old.CardId, w.CardId, StringComparison.Ordinal)))
                    list.RemoveAt(i);
            }
            _b483Ash73Executions++;

            var rec = new StructuredAsh73Pending { CardId = w.CardId, Inst = inst, Turn = ctx.Turn };
            UnitState target = Ash73InPlay(ctx, chosen) ? chosen : null;   // 原版 ResolveMultiDamage 对非 IsInPlay 目标只警告跳过；ta30 目标为空即无伤害
            bool predicted = false, refValid = false;
            if (target != null)
            {
                rec.Target = target; rec.TargetOwner = MobEvent300Rules.SeatOf(ctx, target);
                predicted = Ash73PendingWouldKill(ctx, target);
                if (predicted)
                {
                    _b483Ash73PredictedKills++;
                    refValid = Ash73RefInPossibleTargets(ctx, owner, card, target);
                }
                if (refValid)
                {
                    rec.Armed = true;
                    rec.Adjacent = new List<UnitState>(MobEvent300Rules.AdjacentUnits(ctx, target));   // 原版 follow 出队时 T 仍占原位的那张相邻表（先外侧后内侧/督军先左后右）
                    _b483Ash73RefAccepted++;
                }
            }
            list.Add(rec);

            int dealt = 0;
            if (target != null)
            {
                dealt = Hurt(ctx, target, Ash73InitialDamage, by + "·初始伤害", actingCard: null, deathType: Ash73DeathTypeTactic, kind: DamageKind.Spell);
                _b483Ash73InitialInvoked++; _b483Ash73InitialDealt += dealt;
            }
            ctx.Log(by + "：ability[0] trigger0 认领（旧正文 ops 不跑）· logic[0] ca10 点定固定 5 点 type3 Ability（opt0 min==max 不掷；cap=满分；deathType=Tactic30 因来源卡 ASH73 是 Tactic）⇒ 目标 "
                  + (target != null ? target.Name : "无合法在场目标") + (target != null ? " 实扣 " + dealt : "")
                  + " · logic[1] ca325 于初伤前按 pending[5] 预测将死=" + predicted + " ⇒ ref∈possibleTargets=" + refValid
                  + (rec.Armed ? "（follow 已排；定格相邻表 " + (rec.Adjacent != null ? rec.Adjacent.Count : 0) + " 个）" : "（不排 follow）"));
            return true;
        }

        static StructuredAsh73Pending Ash73TakePending(BattleContext ctx, string cardId, CardInstance inst)
        {
            List<StructuredAsh73Pending> list;
            if (!_b483Ash73PendingByCtx.TryGetValue(ctx, out list) || list == null) return null;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var r = list[i];
                if (r == null || r.Consumed) continue;
                if (r.Turn != ctx.Turn) continue;
                bool match = inst != null ? ReferenceEquals(r.Inst, inst) : (r.Inst == null && string.Equals(r.CardId, cardId, StringComparison.Ordinal));
                if (!match) continue;
                r.Consumed = true; list.RemoveAt(i);
                return r;
            }
            return null;
        }

        /// <summary>旧拍让路判据（供 EffectResolver.cs:2921 尾部硬编码 FollowUpResolution 表现拍调用）：仅当本 ctx 存在本 owner 已认领且尚未出队的 ASH73 记录（= 本次确实由结构化 owner 接管）才压制旧拍；否则旧路逐字不变。</summary>
        internal static bool StructuredAsh73SuppressesLegacyFollowBeat(BattleContext ctx, CardDef card)
        {
            if (ctx == null || card == null || !string.Equals(card.Id, "ASH73", StringComparison.Ordinal)) return false;
            List<StructuredAsh73Pending> list;
            if (!_b483Ash73PendingByCtx.TryGetValue(ctx, out list) || list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                if (r != null && !r.Consumed && r.Turn == ctx.Turn && string.Equals(r.CardId, "ASH73", StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>follow 出队（由 CardAbilityDispatch_B116.DispatchCardAbilityRows 在 trigger0 ca325 行、旧 B116 分支之前询问）。
        /// 返回 true = 本卡本次打出的 ca325 行已由本 owner 认领（含 NotArmed / ctx50 拒）；false = 无本次认领记录 / 非 ASH73 / 形状漂移 ⇒ 旧 B116 逐字接手。</summary>
        internal static bool TryExecuteStructuredAsh73Follow(BattleContext ctx, CardDef card, CardInstance inst, CardDef.TriggerAbilityIndexSpec row, int owner, int slot, UnitState targetCard)
        {
            if (ctx == null || card == null || row == null) return false;
            if (row.Ca != Ash73CaFollowIfPreviousMeetsCriteria || row.Trigger != Ash73TriggerThisCardPlayed || row.TriggerValue != 0 || row.Ab != 0 || row.Lg != 1) return false;
            StructuredAsh73Plan plan;
            if (!TryGetStructuredAsh73Plan(card, out plan)) return false;
            var rec = Ash73TakePending(ctx, plan.CardId, inst);
            if (rec == null) return false;   // 本次没有经 tactic-body owner 认领（例如 B116W27 直调 / 未打出的合成调用）⇒ 旧路一字不改
            var w = plan.Row;
            string by = "结构化B483·" + w.CardId + "·Ash73";
            _b483Ash73FollowClaims++;

            if (!rec.Armed)
            {
                _b483Ash73FollowNotArmed++;
                ctx.Log(by + "：follow 出队（ActionType58 语义）→ ca325 条件未成立（初伤前 pending 预测未将死 或 ref 不在 ta10 合法池）⇒ 原版未入队 follow、不触发 410、无事件无伤害");
                return true;
            }

            var ps = (owner >= 0 && owner < ctx.Players.Length) ? ctx.Players[owner] : null;
            bool inCemetery = inst != null && ps != null && ps.IsInCemetery(inst);   // ctx50 = IsInCemetery(inst) || IsInPlay(inst)；战术此刻只可能在墓地
            if (!inCemetery)
            {
                _b483Ash73Ctx50Rejects++;
                ctx.Log(by + "：follow 出队 → trigger410 ctx50 InPlayOrCementery 运行期闸不过（ASH73 实例不在墓地/不在场）⇒ 410 不触发、无事件无伤害");
                return true;
            }

            int fuOwner = rec.TargetOwner >= 0 ? rec.TargetOwner : owner;
            EmitFollowUpResolution(ctx, card, fuOwner, slot, inst != null ? inst.Id : 0);
            _b483Ash73FollowRuns++;

            var set = plan.Spec10;   // 运行时 (1,0) 36 格，已在 TryGet 精确核过
            var raw = rec.Adjacent;
            int pooled = raw != null ? raw.Count : 0;
            _b483Ash73AdjacentPooled += pooled;
            var targets = new List<UnitState>(2);
            bool resolverGap = false; string gapWhy = null;
            if (raw != null)
            {
                for (int i = 0; i < raw.Count; i++)
                {
                    var n = raw[i];
                    if (n == null) continue;
                    string gap;
                    int? nSide = MobEvent300Rules.SeatOf(ctx, n) >= 0 ? (int?)MobEvent300Rules.SeatOf(ctx, n) : null;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, n, null, null, rec.Target, out gap, sideOverride: nSide, actingCard: null);
                    if (ok == null) { resolverGap = true; gapWhy = gap; break; }
                    if (!ok.Value) continue;
                    if (!targets.Contains(n)) targets.Add(n);
                }
            }
            if (resolverGap)
            {
                // 形状已钉死下不应到达；如实不出手（⛔ 不半执行），仅已发表现拍。
                NoteStructuredAsh73Drift(w.CardId, "runtime:ta110 candidate eval gap=" + gapWhy);
                ctx.Log(by + "：相邻候选判不了（" + gapWhy + "）⇒ 本次续伤不结算（不半打）");
                return true;
            }
            // 原版 AbilityLogic__GetTargets.c:1164-1273 default(0) 随机裁剪：仅当 maxTargets≥1 ∧ 池数>maxTargets。相邻表结构上 ≤2 ⇒ 永不进入、不掷骰；保留同一算式。
            int maxT = set.MaxTargets;
            if (maxT > 0 && targets.Count > maxT)
            {
                if (set.TargetSelectMethod != 0)
                {
                    NoteStructuredAsh73Drift(w.CardId, "runtime:ta110 targets>" + maxT + " 且 targetSelectMethod=" + set.TargetSelectMethod + " 未接");
                    ctx.Log(by + "：相邻候选 " + targets.Count + " > maxTargets" + maxT + " 且非随机选择法 ⇒ 本次续伤不结算（不猜）");
                    return true;
                }
                var copy = new List<UnitState>(targets);
                targets.Clear();
                for (int i = 0; i < maxT && copy.Count > 0; i++)
                {
                    int idx = ctx.GetRandomInt(0, copy.Count);
                    targets.Add(copy[idx]);
                    copy.RemoveAt(idx);
                }
            }
            _b483Ash73AdjacentTargets += targets.Count;

            int hits = 0, dealtSum = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (!Ash73InPlay(ctx, t)) continue;   // 原版 ResolveMultiDamage.c :129 IsInPlay 假 ⇒ warning 跳过
                int d = Hurt(ctx, t, Ash73FollowDamage, by + "·相邻续伤", actingCard: null, deathType: Ash73DeathTypeTactic, kind: DamageKind.Spell);
                hits++; dealtSum += d;
            }
            _b483Ash73FollowHits += hits; _b483Ash73FollowDealt += dealtSum;

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < targets.Count; i++) { if (i > 0) sb.Append("、"); sb.Append(targets[i] != null ? targets[i].Name : "?"); }
            ctx.Log(by + "：follow 出队 → trigger410（ctx50 过：ASH73 在墓地；actingCardCriteria ta20 self=本卡过；board 缺省）→ ca10 固定 2 点 Normal（opt0 min==max 0 掷；type0 0 掷；deathType=Tactic30）"
                  + " · ta110 以原目标 " + (rec.Target != null ? rec.Target.Name : "?") + " 定格的相邻表 " + pooled + " 个 → 过 36 格 " + targets.Count + " 个"
                  + (targets.Count > 0 ? "（" + sb + "）" : "") + " ⇒ 实际承伤 " + hits + " 个 / 实扣合计 " + dealtSum + "（全程 RNG 0 次）");
            return true;
        }

        /// <summary>自检门：静态整卡形状闸（只看运行时卡 + live truth + 本卡运行期行/36 格/条件/伤害表；不触计数、不掷随机、不看局面）。</summary>
        public static bool StructuredAsh73OwnsForTest(CardDef card)
        {
            StructuredAsh73Plan p;
            return TryGetStructuredAsh73Plan(card, out p);
        }

        public static Ash73Snapshot[] StructuredAsh73SnapshotsForTest()
        {
            var arr = new Ash73Snapshot[_structuredAsh73Rows.Length];
            for (int i = 0; i < _structuredAsh73Rows.Length; i++)
            {
                var w = _structuredAsh73Rows[i];
                arr[i] = new Ash73Snapshot { CardId = w.CardId, Name = w.Name, Cost = w.Cost, CardType = w.CardType, Targeted = w.Targeted, MaxTargets = w.MaxTargets,
                    Ability0Canon = w.Ability0Canon, Logic00Canon = w.Logic00Canon, Logic01Canon = w.Logic01Canon, Ability1Canon = w.Ability1Canon, Logic10Canon = w.Logic10Canon };
            }
            return arr;
        }

        /// <summary>自检门：直接调同一战术执行体（与生产 wrapper 同一函数；由调用方负责此时机）。⛔ 生产侧别调。</summary>
        public static bool StructuredAsh73TacticBodyProbeForTest(BattleContext ctx, int owner, CardDef card, CardInstance inst, UnitState chosen)
        {
            return TryExecuteStructuredAsh73Tactic(ctx, owner, card, inst, chosen);
        }

        /// <summary>自检门：直接调同一 follow 执行体（与 B116 钩子同一函数；由调用方负责此时机）。⛔ 生产侧别调。</summary>
        public static bool StructuredAsh73FollowProbeForTest(BattleContext ctx, CardDef card, CardInstance inst, CardDef.TriggerAbilityIndexSpec row, int owner, int slot, UnitState targetCard)
        {
            return TryExecuteStructuredAsh73Follow(ctx, card, inst, row, owner, slot, targetCard);
        }
    }
}
