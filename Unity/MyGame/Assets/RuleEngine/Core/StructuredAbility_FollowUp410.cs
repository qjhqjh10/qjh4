// StructuredAbility_FollowUp410.cs — 会话 481 · B481「GOF31 Cloud of Smoke 整卡 3 行」结构化 owner（单个新 owner；白名单只此一卡三行）
//
// ── 白名单（逐行，禁通配；同一张卡的整副正文一起认领）──────────────────────────────────────────────────
//   GOF31|normal|0|0  B04  ability[0] trigger0 ThisCardPlayed · logic[0] ca30 buffOthers（外层初发盲）
//   GOF31|normal|0|1  B12  ability[0] trigger0 ThisCardPlayed · logic[1] ca320 followAfterResolution（只排后续）
//   GOF31|normal|1|0  B13  ability[1] trigger410 FollowUpResolution · ctx30 Cemetery · logic[0] ca260 triggerEffectInCard
//   ⛔ 不认 SW56、其它 trigger410、ca320/ca325 调度行、任何旧 owner 白名单行；只在 live truth + 运行时卡/模板逐格成立时认领。
//
// ── 整副形状（truth=cards_truth.json md5 2e1f9bb681231077120474fcf98f5ab7；规则卡 wf_rulecard v0.4.0）────────────
//   GOF31 Cloud of Smoke · Goff · cost2 · cardType20 Tactic · spellType0 · non-unit · targeted0
//   abilities[0] trigger0（ability 级全默认，canon=null）
//     logic[0] ca30 buffOthers · pa0 · fm1 · chance0 · checkIfCasterInPlay0 · multiplier 缺省(any)
//       targetCriteria{ta10 allFiltered · enemyUnits1 · includeHero1 · includeMinions1 · traitsFilter975 blind · excludeTrait1 · maxTargets1 · 其余全缺省}
//       buff{buffType3 addTrait · trait975 blind · traitValue0 · untilPlayerTurnStart1 · healthValueOptions17(!) · 其余全缺省}
//     logic[1] ca320 followAfterResolution · pa0 · fm1 · chance0
//       targetCriteria{ta20 self} · buff{buffType3 trait975 untilPlayerTurnStart1 healthValueOptions17}（全休眠/残留：ca320 不读）
//   abilities[1] trigger410 · abilityContext30 Cemetery · triggerValue0 · priority0（canon=abilityContext=30;trigger=410）
//     logic[0] ca260 triggerEffectInCard · pa0 · fm1 · chanceOfHappening100（0/100 都必中）· checkIfCasterInPlay0 · multiplier 缺省(any→1 轮)
//       targetCriteria{ta10 allFiltered · friendlyUnits1 · includeMinions1 · keywordFilter10 Vehicle · 其余全缺省：不含督军/残骸}
//       buff{仅 enchantment.m_PathID=-1735153906028455678（buffType 缺省0，不是12/15/16 挂载）}
//   → 模板 cde6b147d68431341a6408b7720ca460「EnchantmentCloud of Smoke」(mName T2 Goff-Cloud of Smoke_enchantment)
//       truth 卡：cardType20 Tactic · spellType0 · manaCost2 · 唯一 ability trigger0 单 logic
//       logic[0] ca30 buffOthers · pa0 · fm1 · ta10 · mult0 · criteria{ta10 · enemyUnits1 · includeHero1 · includeMinions1 · traitsFilter975 · excludeTrait1 · maxTargets1 · 其余0}
//       buff{buffType3 addTrait · trait975 blind · untilPlayerTurnStart1 · traitValue0 · healthValueOptions0}
//       abilityBuffs 唯一行 ab0/lg0 at=buffEffect：buffType3 addTrait · trait975 · traitValue0 · untilPlayerTurnStart1 · 其余全0
//       ability 级 acting/target/board/multiCount 全缺省（boardCriteria 亦无 → 本模板没有 SAU52 那类预检吃随机）
//
// ── 原版第一权威（Ghidra decomp_full；分诊报告 s480_triage_followup410 A040–A069 已实读，本代理复核关键锚点并用 truth 逐格核对）──
//   【时序 · 先全部决策入队，后依次落盘】
//   ① 打出 GOF31 → RawCardScript.TriggerAbilities(trigger0) → CanTriggerAbility → TriggerAbility → PlayAbility(ability[0].logic[0])：
//      possibleTargets = GetTargets(enemy hero+minions 当前不带 blind, maxTargets1)。池数 N>1 → GetRandomInt(0,N) 恰掷 1 次取 1
//      (PlayAbility.c:257-265, GetTargets.c:1250-1267)。ca30(:1183-1221) 对选中目标克隆 buff → AdjustCardEffect（fm=1 只作系数；healthValueOptions=17 在
//      NewBuffStat.c:273-279 无分支 → 返回 healthChange 原值 0，不产生任何治疗/数值）→ BattleManager.AddEffect(bm,target,eff,priority0,...)。
//      AddEffect.c:36-129 只构造 ActionType15 并 AddAutoActionToQueue → **入队，不立即改目标**（A062）。
//   ② 同 ability 下一条 logic[1] ca320 → PlayAbility.c:2244/2473-2478 → AddFollowAfterResolution(thisCard=GOF31,targetCard=null,priority0)
//      → AddFollowAfterResolution.c:28-32,80 构造 ActionType58(0x3a) 入队（A040/A041/A055）。ca320 不读本行 buff/criteria/fm，不施加任何东西。
//   ③ 队列出队顺序：tactic-body 动作把 ① 的 AddEffect 落盘（初发 blind 生效）→ 之后才轮到 follow 动作。故模板选目标时**初发目标已被 blind 排除**。
//   ④ ActionType58 出队 → ResolveFollowAfterResolution.c:379-380 → FollowUpResolutionPlayed.c:5-9 → OnTrigger(410,this=acting=GOF31,targetCard=null)
//      → CanTriggerAbility.c:126-141：410 不豁免 IsRightContext；ctx30 Cemetery → IsRightContext.c:51-55 要求本卡此刻在墓地(cardState6)。
//      GOF31 的 410 ability triggerValue=0，不触发 TriggerAbilities.c:148-165 的 triggerValue==1 去重特例。
//   ⑤ ability[1].logic[0] ca260（PlayAbility.c:2534-2551,2852-2877）：raw=logic.buffEffect.enchantment（buffType0≠16）；
//      轮数=multiplier any→1，fm1 不增轮；chance100 不掷骰。外层 GetTargets(ta10 friendlyUnits includeMinions keywordFilter10 Vehicle) = 施放方在场、
//      非残骸、带 Vehicle(10) 的**部队**（includeHero 缺省0 ⇒ 不含督军；includeRemnants 缺省0 ⇒ 不含残骸；maxTargets0 ⇒ 不裁剪不掷骰）。
//      按目标表顺序逐辆 T 同步调用 CardScript.TriggerOtherCardAbility(T,raw,0) → RawCardScript.OnTriggerEffectInCard(this=T,acting=T) →
//      模板 trigger0 ability（ability 级全缺省 → CanTriggerAbility 直接过；无 boardCriteria 预检）。
//   ⑥ 模板 logic[0] ca30：以 T 为 thisCard/actingCard（owner=施放方）possibleTargets = 相对 T 敌方的 hero+minions（非残骸）中**当前**不带 blind 者，
//      maxTargets1 → N>1 掷 1 次(0,N)，N=1/N=0 不掷。ca30 克隆模板 abilityBuffs 的 buffType3 blind → **AddEffect 入队**，不立即施加。
//      ⇒ 同一 ca260 循环里所有载具 T 选目标时看到同一个池：初发盲已排除，但彼此尚未落盘 ⇒ **不同载具可独立随机选中同一名敌人**（可重复命中），
//      也可选不同目标；每辆载具恰触发 1 次模板（fm1 只系数，不重复施放）。
//   ⑦ 全部模板调用返回后，队列按入队顺序执行各条 AddEffect（ActionType15 → CardScript.AddEffect case3 addTrait blind）落盘。
//      本 owner 用「先把每辆载具的选中目标收进 pending 表（只掷骰不写状态），全部选完后按序 Fu410ApplyBlind」复刻该时序。
//   【blind 限时 · 局部小径（不改全局 B115/TraitBuff/TimedStatBuff/B97W2）】
//      CardScript.AddEffect case3（AddEffect.c:475-488，A064）挂 blind(0x3cf) 时：保留 +0x33 untilPlayerTurnStart（原 so 自带1），强制 +0x35=1，
//      清 +0x32/+0x34/+0x36，攻击型置近战型，清 BlindedAtStartOfTurn(+0x56)。OnTurnSetup.c:29-65（A065）：+0x33 且 originalIsPlayer(施放方)==本回合方
//      → SendRemoveEffect；:90-129（A066）是 +0x35 支（转到施放者回合末摘）；+0x33 在施放者自己的下个回合开始先排移除。
//      另有原版 OnTurnStart.c:119-126：己方回合开始若已有 blind → +0x56=1；OnTurnEnd.c:130-134：+0x56 且仍有 blind → RemoveActiveEffect(blind)+RemoveTrait(blind)
//      （回合末强制清除；本引擎既有 RuleCore.EndTurn 的 BlindedAtStartOfTurn 扫场 + UnitState.RemoveAll 就是这一条，StructuredAbility_TraitBuff.cs:1037-1042 已记）。
//      ⇒ 实读结论（供主对话裁）：施放方回合内挂上的 blind 撑过整个敌方回合（不在敌方回合开始撤）；敌回合末 +0x56 支会先摘；到施放方下个回合开始时
//        关键词/记录/TempBuff 都已不在、远程恢复。本 owner 的限时登记仍照裁定用 TbApplyTrait 同款：ApplyTraitEffect(buffType3, timingBits=0x02)
//        + AddTempBuff{IsKeyword,Name=blind,Value=1(内部层数，同 TbInternalValue),Owner=施放方,TargetOwner=施放方,UntilMyNextTurn=true,UntilOpponentNextTurn=false}；
//        未另写第二份到期逻辑，全部交既有 EndTurn/BeginTurn TempBuff 扫描与 RemoveAll 的结构化收账。
//      重复命中同一目标：每命中一次 TbApplyTrait 调一次；既有 ApplyTraitEffect 倒序合并同 trait+timing → 一条记录 traitValue=层数；每个 TempBuff 各减一份；
//        RemoveAll(blind) 时 PurgeStructuredTraitBuffRecords 把该记录引用的 TempBuff 一并摘净 ⇒ 到期全清、不永久、不残留。
//   【RNG 合计（一次 GOF31 结算）】
//      初发：N_init>1 掷 1 次 GetRandomInt(0,N_init)；N_init∈{0,1} 不掷。
//      模板：每辆己方合法载具各 1 次选择；该次 N_tmpl>1 掷 1 次 GetRandomInt(0,N_tmpl)，N_tmpl∈{0,1} 不掷。
//      chance100 不掷、healthValueOptions17 不掷不治疗、ca320 不掷。总次数 = [N_init>1] + Σ_vehicles [N_tmpl(T)>1]。
//
// ── 入口 / 让路（唯一热文件改动）────────────────────────────────────────────────────────────────────
//   G1 `StructuredAbility_GatedTrait.RunTacticBodyOpsWithGatedTraitR2Owner`：SAU52 未命中之后追加一行问 `TryExecuteStructuredFollowUp410Tactic`。
//      命中 ⇒ 本 owner 做 ability[0]：初发选目标/落 blind，返回 true ⇒ RunTacticBodyOps 直接 return，旧 ResolveOps/旧关键词 owner 整套不跑。
//      未命中/形状或模板任一漂移 ⇒ false（未掷随机、未改状态、未触计数）⇒ 整卡原样下落旧正文链。
//   G2 `CardAbilityDispatch_B116.DispatchCardAbilityRows`：trigger0 行循环开头，对 `row.Ca==320 && tacticPath` 先问 `TryExecuteStructuredFollowUp410Follow`。
//      命中 ⇒ 该行由本 owner 的 follow 分支处理并计 fired，**不走**旧 DispatchCardAbility320；未命中 ⇒ 旧 B116 逐字不变。
//      follow 分支在 PlayTacticCore 已把 tactic-body 动作跑完、`ps.Discard.Add(inst)` 之后才被队列调到（cardax 动作）：
//        重新过同一形状/模板闸 → ctx30 运行期闸(`ps.IsInCemetery(inst)`，含墓地放逐闩)不过 ⇒ 记 Ctx30Rejects、不发表演事件、不跑模板、无副作用，仍返回 true（本卡已认领，不让旧 B116 补发）。
//        过闸 ⇒ 复用既有 `EmitFollowUpResolution` 发一条 EvtKind.Trigger(FollowUpResolution)（与原 B116 对 GOF31 正常路径的 1 拍表现事件等价）
//        → 跑 ability[1] logic[0] ca260：既有 B115 `ResolveEnchantmentTargets` 求外层己方载具表；逐辆再调同一解算器求模板 ca30 目标（此阶段只收 pending）；
//        全部选完才逐条 `Fu410ApplyBlind` 落盘。
//   ⛔ 不改 T9 ASH43/ASH46/GOF41、Codex145 UM82、SAU52、Mob97、Mob300、TraitBuff、TimedStatBuff 的白名单/断言；不改 EnchantmentExecutor_B115.cs / EffectResolverPartial_B97W2.cs。
//   ⛔ 不写 ActiveEnchantments/ActiveEffects、不挂附魔、不伪造 PersistentEffects/旧日志；healthValueOptions17 不产生任何血量变化。
//   ⚠️ 边界（如实标）：原版是通用动作队列逐条出队；本引擎把「初发落盘」放在 tactic-body 队列动作内同步完成、follow 放在紧随其后的 cardax 队列动作内，
//      模板阶段是「全选完→同步按序落盘」而非逐条 AddEffect 出队。静态盘面/RNG 次数/范围/重复命中分布/到期等价；队列中间态表现事件逐拍顺序未宣称等价。
//      第二次校验失败只可能发生在同一同步泵内 truth/模板被外力改写（生产不可达）；此时本分支返回 false 回落旧 B116（其仅发表演事件），初发已落的部分不自动回滚。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const int FollowUp410TriggerThisCardPlayed = 0;
        internal const int FollowUp410TriggerFollowUpResolution = 410;
        internal const int FollowUp410AbilityContextCemetery = 30;
        internal const int FollowUp410CaBuffOthers = 30;
        internal const int FollowUp410CaFollowAfterResolution = 320;
        internal const int FollowUp410CaTriggerEffectInCard = 260;
        internal const int FollowUp410TraitBlind = 975;
        internal const int FollowUp410KeywordVehicle = 10;
        internal const int FollowUp410TemplateFm = 1;

        sealed class StructuredFollowUp410Row
        {
            public string CardId, Name;
            public int Cost, CardType;
            public string Ability0Canon, Logic00Canon, Logic01Canon, Ability1Canon, Logic10Canon;
            public long TemplatePathId;
            public string TemplateId, TemplateName, TemplateMName;
            public string TemplateAbilityCanon, TemplateLogicCanon;
            public int TemplateCardType, TemplateCa, TemplatePa, TemplateFm, TemplateTa, TemplateTraitNumber;
        }

        sealed class StructuredFollowUp410Plan
        {
            public StructuredFollowUp410Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability0, Ability1;
            public CardAbilitiesTruth.LogicDto Logic00, Logic01, Logic10;
            public CardDef.TriggerAbilityIndexSpec[] RowsTrigger0, RowsTrigger410;
            public string CardId;
        }

        /// <summary>Edit-only readout for DATA assertions (never participates in gameplay decisions).</summary>
        public sealed class FollowUp410Snapshot
        {
            public string CardId, Name, TemplateId, TemplateName, TemplateMName;
            public string Ability0Canon, Logic00Canon, Logic01Canon, Ability1Canon, Logic10Canon;
            public string TemplateAbilityCanon, TemplateLogicCanon;
            public int Cost, CardType, TemplateCardType, TemplateCa, TemplatePa, TemplateFm, TemplateTa, TemplateTraitNumber;
            public long TemplatePathId;
        }

        // 真值快照：cards_truth.json live 实读经 GtCanonAbility/GtCanonLogic（同规则卡 wf_rulecard v0.4.0）。
        // 模板 pathid -1735153906028455678 → uniqueId cde6b147d68431341a6408b7720ca460；模板 truth=cards_truth.json[id=cde6…].abilities[0]。
        static readonly StructuredFollowUp410Row[] _structuredFollowUp410Rows =
        {
            new StructuredFollowUp410Row
            {
                CardId = "GOF31", Name = "Cloud of Smoke", Cost = 2, CardType = 20,
                Ability0Canon = null,
                Logic00Canon = "buff=buffType=3;healthValueOptions=17;trait=975;untilPlayerTurnStart=1;chosenAbility=30;furtherMultiplier=1;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;maxTargets=1;targetsAffected=10;traitsFilter=975",
                Logic01Canon = "buff=buffType=3;healthValueOptions=17;trait=975;untilPlayerTurnStart=1;chosenAbility=320;furtherMultiplier=1;targetCriteria=targetsAffected=20",
                Ability1Canon = "abilityContext=30;trigger=410",
                Logic10Canon = "buff=enchantment=m_PathID=-1735153906028455678;chanceOfHappening=100;chosenAbility=260;furtherMultiplier=1;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=10",
                TemplatePathId = -1735153906028455678L,
                TemplateId = "cde6b147d68431341a6408b7720ca460",
                TemplateName = "EnchantmentCloud of Smoke",
                TemplateMName = "T2 Goff-Cloud of Smoke_enchantment",
                TemplateAbilityCanon = null,
                TemplateLogicCanon = "buff=buffType=3;trait=975;untilPlayerTurnStart=1;chosenAbility=30;furtherMultiplier=1;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;maxTargets=1;targetsAffected=10;traitsFilter=975",
                TemplateCardType = 20, TemplateCa = 30, TemplatePa = 0, TemplateFm = FollowUp410TemplateFm, TemplateTa = 10, TemplateTraitNumber = FollowUp410TraitBlind,
            },
        };

        internal static int _b481Fu410Executions;
        internal static int _b481Fu410InitialBlinds;
        internal static int _b481Fu410FollowClaims;
        internal static int _b481Fu410FollowRuns;
        internal static int _b481Fu410Ctx30Rejects;
        internal static int _b481Fu410TemplateTriggers;
        internal static int _b481Fu410TemplateDecided;
        internal static int _b481Fu410TemplateApplied;

        /// <summary>诊断读数：本 owner 在战术正文入口认领并跑完 GOF31 ability[0]（初发）的次数（只增；Reset 仅供断言）。</summary>
        public static int StructuredFollowUp410ExecutionsForTest { get { return _b481Fu410Executions; } }
        /// <summary>诊断读数：初发 blind 真落盘（TbApplyTrait 成功）的次数。</summary>
        public static int StructuredFollowUp410InitialBlindsForTest { get { return _b481Fu410InitialBlinds; } }
        /// <summary>诊断读数：cardax 出队到 ca320 行、本 owner 认领 follow 的次数（含 ctx30 拒绝）。</summary>
        public static int StructuredFollowUp410FollowClaimsForTest { get { return _b481Fu410FollowClaims; } }
        /// <summary>诊断读数：follow 过 ctx30、真正进入 trigger410 → ca260 的次数。</summary>
        public static int StructuredFollowUp410FollowRunsForTest { get { return _b481Fu410FollowRuns; } }
        /// <summary>诊断读数：follow 出队时 GOF31 不在墓地的次数（ctx30 拒绝、无模板副作用）。</summary>
        public static int StructuredFollowUp410Ctx30RejectsForTest { get { return _b481Fu410Ctx30Rejects; } }
        /// <summary>诊断读数：对每辆外层己方载具发起的模板 trigger0 入口调用数（= 原版 ca260 逐个 T TriggerOtherCardAbility 调用数，含该次池为空的）。</summary>
        public static int StructuredFollowUp410TemplateTriggersForTest { get { return _b481Fu410TemplateTriggers; } }
        /// <summary>诊断读数：模板 ca30 选中并排入 pending（决定施加、尚未落盘）的 blind 条数（可重复命中同一目标）。</summary>
        public static int StructuredFollowUp410TemplateDecidedForTest { get { return _b481Fu410TemplateDecided; } }
        /// <summary>诊断读数：pending 中实际落盘成功的模板 blind 条数。</summary>
        public static int StructuredFollowUp410TemplateAppliedForTest { get { return _b481Fu410TemplateApplied; } }

        public static void ResetStructuredFollowUp410ForTest()
        {
            _b481Fu410Executions = 0; _b481Fu410InitialBlinds = 0; _b481Fu410FollowClaims = 0; _b481Fu410FollowRuns = 0;
            _b481Fu410Ctx30Rejects = 0; _b481Fu410TemplateTriggers = 0; _b481Fu410TemplateDecided = 0; _b481Fu410TemplateApplied = 0;
            _b481Fu410DriftNoted.Clear();
        }

        static readonly HashSet<string> _b481Fu410DriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredFollowUp410Drift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "");
            _b481Fu410DriftNoted.Add(key);
            UnityEngine.Debug.LogWarning("[B481-FU410] 「" + (cardId ?? "?") + "」整卡形状与审计快照不符（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不掷随机、不改状态）。");
        }

        static StructuredFollowUp410Row FindStructuredFollowUp410Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredFollowUp410Rows.Length; i++)
                if (string.Equals(_structuredFollowUp410Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredFollowUp410Rows[i];
            return null;
        }

        // ── truth DTO 逐格判定（JsonUtility 会把缺席的嵌套 [Serializable] 物化成非 null 全零对象 ⇒ 一律按字段值判，⛔ 不用 != null 当存在）──

        static bool Fu410CountCriteriaAbsent(CardAbilitiesTruth.CountCriteriaDto c)
        {
            if (c == null) return true;
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
            return c.targetsAffected == 0 && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.includeHero == 0 && c.includeMinions == 0
                && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0
                && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0
                && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeCondition == 0
                && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.attackFilterOption == 0
                && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0 && c.manaCostFilter == 0 && c.manaCostFilterOption == 0
                && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.spellType == 0 && c.selectFromChooseResolution == 0;
        }

        /// <summary>ability.boardCriteria 语义缺席：36 格全零/空 且 board 自有标量全零、countCriteria 缺席或全零。</summary>
        static bool Fu410BoardCriteriaAbsent(CardAbilitiesTruth.CriteriaDto bc)
        {
            if (bc == null) return true;
            if (!TruthCriteriaAbsent(bc)) return false;
            if (bc.playerTurn != 0 || bc.countOptions != 0 || bc.triggerIf != 0 || bc.referenceValue != 0) return false;
            return Fu410CountCriteriaAbsent(bc.countCriteria);
        }

        /// <summary>truth CriteriaDto 精确形状：expected 六格 + 其余 30 格全 0 + 两引用表空。GOF31 三条 criteria 只用 ta/friendly/enemy/hero/minions/keyword/traits/excludeTrait/maxTargets。</summary>
        static bool Fu410CriteriaExact(CardAbilitiesTruth.CriteriaDto c, int ta, int friendly, int enemy, int hero, int minions, int keyword, int traits, int excludeTrait, int maxTargets)
        {
            if (c == null) return false;
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return false;
            return c.targetsAffected == ta && c.friendlyUnits == friendly && c.enemyUnits == enemy
                && c.includeHero == hero && c.includeMinions == minions && c.includeRemnants == 0 && c.includeSpells == 0 && c.includeWhispers == 0
                && c.includeWeapons == 0 && c.includeHeroParts == 0 && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0
                && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.excludeRace == 0
                && c.keywordFilter == keyword && c.traitsFilter == traits && c.excludeTrait == excludeTrait
                && c.conditionsFilter == 0 && c.excludeCondition == 0 && c.chosenArmy == 0 && c.armyFilter == 0
                && c.maxTargets == maxTargets && c.targetSelectMethod == 0
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && c.selectFromChooseResolution == 0;
        }

        /// <summary>truth CardEffect 精确形状：addTrait(3) blind(975) value0 untilPlayerTurnStart1；外层两条 buff 另带 healthValueOptions=17（SO 残留，规则上只折叠为0）。其余全零/空。</summary>
        static bool Fu410BuffIsBlindAddTrait(CardAbilitiesTruth.BuffDto b, int expectedHealthValueOptions)
        {
            if (b == null) return false;
            bool enchantAbsent = b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0);
            return enchantAbsent && b.buffType == 3 && b.trait == FollowUp410TraitBlind && b.traitValue == 0
                && b.untilPlayerTurnStart == 1 && b.untilEndOfTurn == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                && b.healthValueOptions == expectedHealthValueOptions && b.healthChange == 0
                && b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0
                && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText);
        }

        /// <summary>truth CardEffect 只允许「buffType0 none + 唯一 enchantment PPtr=m_PathID」，其余全默认（ca260 行）。</summary>
        static bool Fu410BuffIsOnlyEnchantment(CardAbilitiesTruth.BuffDto b, long pathId)
        {
            if (b == null || b.enchantment == null || b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != pathId) return false;
            return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0
                && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0 && b.buffType == 0 && b.trait == 0 && b.traitValue == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 0 && b.costChange == 0 && b.costValueOptions == 0
                && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText);
        }

        /// <summary>ca30/ca260 行不消费的载荷块必须中性（damage/heal/handBuff/manaBuff/summon）。</summary>
        static bool Fu410OtherBlocksNeutral(CardAbilitiesTruth.LogicDto lg)
        {
            return lg != null && PilotTruthDamageNeutral(lg.damage) && PilotTruthHealNeutral(lg.heal) && PilotTruthHandBuffNeutral(lg.handBuff)
                && PilotTruthManaNeutral(lg.manaBuff) && PilotTruthSummonNeutral(lg.summon);
        }

        // ── 运行时 36 格（普通卡 abilityTargets 列 · 模板附魔表映射）逐格判定 ──
        static bool Fu410SpecExact(CardDef.CountSetSpec s, int ta, int friendly, int enemy, int hero, int minions, int keyword, int traits, int excludeTrait, int maxTargets)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            return s.TargetsAffected == ta && s.FriendlyUnits == friendly && s.EnemyUnits == enemy && s.IncludeHero == hero && s.IncludeMinions == minions
                && s.IncludeRemnants == 0 && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0
                && s.IncludeSelf == 0 && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0
                && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0 && s.ExcludeRace == 0 && s.KeywordFilter == keyword && s.TraitsFilter == traits && s.ExcludeTrait == excludeTrait
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.MaxTargets == maxTargets && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        static bool Fu410RuntimeConditionAbsent(CardDef card, int ab, int lg)
        {
            if (card == null) return false;
            var cond = card.AbilityTargetConditionAt(ab, lg);
            return cond == null || (cond.Condition == 0 && !cond.Exclude);
        }

        /// <summary>严格形状闸：白名单 id + 运行时卡面 + live truth 整卡 canon/显式逐格 + 运行时 trigger0/410 行与 36 格。任一不符 ⇒ false ⇒ 整卡回落旧路。不读局面、不触计数、不掷随机。</summary>
        static bool TryGetStructuredFollowUp410Plan(CardDef card, out StructuredFollowUp410Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredFollowUp410Row(card.Id);
            if (w == null) return false;
            if (card.CardType != w.CardType || card.IsUnit || card.Cost != w.Cost || !string.Equals(card.Name, w.Name, StringComparison.Ordinal))
            { NoteStructuredFollowUp410Drift(card.Id, "运行时卡面漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " cost=" + card.Cost + " name=" + (card.Name ?? "null")); return false; }
            var tc = CardAbilitiesTruth.Find(w.CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 2) { NoteStructuredFollowUp410Drift(card.Id, "truth 缺卡或 abilities 数≠2"); return false; }
            if (!string.Equals(tc.name, w.Name, StringComparison.Ordinal) || tc.cardType != w.CardType || tc.keyword != 0 || tc.targeted != 0
                || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.maxTargets != 1 || (tc.cardTraits != null && tc.cardTraits.Length > 0))
            { NoteStructuredFollowUp410Drift(card.Id, "truth 卡级字段漂移 name=" + (tc.name ?? "null") + " cardType=" + tc.cardType + " keyword=" + tc.keyword + " targeted=" + tc.targeted); return false; }

            var ab0 = tc.abilities[0]; var ab1 = tc.abilities[1];
            if (ab0 == null || ab1 == null) { NoteStructuredFollowUp410Drift(card.Id, "truth ability 空"); return false; }
            if (ab0.trigger != FollowUp410TriggerThisCardPlayed || ab0.logic == null || ab0.logic.Length != 2) { NoteStructuredFollowUp410Drift(card.Id, "truth ability[0] 不是 trigger0 两 logic"); return false; }
            if (!string.Equals(GtCanonAbility(ab0), w.Ability0Canon, StringComparison.Ordinal)) { NoteStructuredFollowUp410Drift(card.Id, "ability[0] canonical 漂移 live=[" + (GtCanonAbility(ab0) ?? "null") + "]"); return false; }
            if (ab0.trigger != 0 || ab0.triggerValue != 0 || ab0.priority != 0 || ab0.abilityContext != 0 || ab0.randomAbilityChoice != 0) { NoteStructuredFollowUp410Drift(card.Id, "ability[0] 头字段非默认"); return false; }
            if (!TruthCriteriaAbsent(ab0.actingCardCriteria) || !TruthCriteriaAbsent(ab0.targetCriteria) || !Fu410BoardCriteriaAbsent(ab0.boardCriteria) || !TruthCriteriaAbsent(ab0.multiCountCriteria))
            { NoteStructuredFollowUp410Drift(card.Id, "ability[0] 级 criteria 非缺席"); return false; }

            var lg00 = ab0.logic[0]; var lg01 = ab0.logic[1];
            if (lg00 == null || lg01 == null) { NoteStructuredFollowUp410Drift(card.Id, "ability[0].logic 空"); return false; }
            if (!string.Equals(GtCanonLogic(lg00), w.Logic00Canon, StringComparison.Ordinal)) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][0] canonical 漂移 live=[" + (GtCanonLogic(lg00) ?? "null") + "]"); return false; }
            if (lg00.chosenAbility != FollowUp410CaBuffOthers || lg00.playersAffected != 0 || lg00.furtherMultiplier != 1 || lg00.chanceOfHappening != 0 || lg00.checkIfCasterInPlay != 0) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][0] ca/pa/fm/chance 非快照"); return false; }
            if (!TruthCriteriaAbsent(lg00.multiplier) || !Fu410OtherBlocksNeutral(lg00)) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][0] multiplier 或旁块非中性"); return false; }
            if (!Fu410CriteriaExact(lg00.targetCriteria, 10, 0, 1, 1, 1, 0, FollowUp410TraitBlind, 1, 1)) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][0] targetCriteria 不是 ta10 enemy{hero,minions} 未盲 max1"); return false; }
            if (!Fu410BuffIsBlindAddTrait(lg00.buff, 17)) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][0] buff 不是 addTrait blind untilPlayerTurnStart healthValueOptions17 快照"); return false; }

            if (!string.Equals(GtCanonLogic(lg01), w.Logic01Canon, StringComparison.Ordinal)) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][1] canonical 漂移 live=[" + (GtCanonLogic(lg01) ?? "null") + "]"); return false; }
            if (lg01.chosenAbility != FollowUp410CaFollowAfterResolution || lg01.playersAffected != 0 || lg01.furtherMultiplier != 1 || lg01.chanceOfHappening != 0 || lg01.checkIfCasterInPlay != 0) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][1] ca320 行头字段非快照"); return false; }
            if (!TruthCriteriaAbsent(lg01.multiplier) || !Fu410OtherBlocksNeutral(lg01)) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][1] multiplier 或旁块非中性"); return false; }
            if (!Fu410CriteriaExact(lg01.targetCriteria, 20, 0, 0, 0, 0, 0, 0, 0, 0)) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][1] ca320 行 targetCriteria 不是仅 ta20 self（SO 残留形状）"); return false; }
            if (!Fu410BuffIsBlindAddTrait(lg01.buff, 17)) { NoteStructuredFollowUp410Drift(card.Id, "logic[0][1] ca320 行休眠 buff 形状漂移"); return false; }

            if (ab1.trigger != FollowUp410TriggerFollowUpResolution || ab1.logic == null || ab1.logic.Length != 1) { NoteStructuredFollowUp410Drift(card.Id, "truth ability[1] 不是 trigger410 单 logic"); return false; }
            if (!string.Equals(GtCanonAbility(ab1), w.Ability1Canon, StringComparison.Ordinal)) { NoteStructuredFollowUp410Drift(card.Id, "ability[1] canonical 漂移 live=[" + (GtCanonAbility(ab1) ?? "null") + "]"); return false; }
            if (ab1.trigger != FollowUp410TriggerFollowUpResolution || ab1.triggerValue != 0 || ab1.priority != 0 || ab1.abilityContext != FollowUp410AbilityContextCemetery || ab1.randomAbilityChoice != 0) { NoteStructuredFollowUp410Drift(card.Id, "ability[1] 头字段非 trigger410/ctx30/默认"); return false; }
            if (!TruthCriteriaAbsent(ab1.actingCardCriteria) || !TruthCriteriaAbsent(ab1.targetCriteria) || !Fu410BoardCriteriaAbsent(ab1.boardCriteria) || !TruthCriteriaAbsent(ab1.multiCountCriteria))
            { NoteStructuredFollowUp410Drift(card.Id, "ability[1] 级 criteria 非缺席"); return false; }
            var lg10 = ab1.logic[0];
            if (lg10 == null) { NoteStructuredFollowUp410Drift(card.Id, "ability[1].logic[0] 空"); return false; }
            if (!string.Equals(GtCanonLogic(lg10), w.Logic10Canon, StringComparison.Ordinal)) { NoteStructuredFollowUp410Drift(card.Id, "logic[1][0] canonical 漂移 live=[" + (GtCanonLogic(lg10) ?? "null") + "]"); return false; }
            if (lg10.chosenAbility != FollowUp410CaTriggerEffectInCard || lg10.playersAffected != 0 || lg10.furtherMultiplier != 1 || lg10.chanceOfHappening != 100 || lg10.checkIfCasterInPlay != 0) { NoteStructuredFollowUp410Drift(card.Id, "logic[1][0] ca260/pa/fm1/chance100 非快照"); return false; }
            if (!TruthCriteriaAbsent(lg10.multiplier) || !Fu410OtherBlocksNeutral(lg10)) { NoteStructuredFollowUp410Drift(card.Id, "logic[1][0] multiplier 或旁块非中性"); return false; }
            if (!Fu410CriteriaExact(lg10.targetCriteria, 10, 1, 0, 0, 1, FollowUp410KeywordVehicle, 0, 0, 0)) { NoteStructuredFollowUp410Drift(card.Id, "logic[1][0] targetCriteria 不是 ta10 friendly minions Vehicle 全取"); return false; }
            if (!Fu410BuffIsOnlyEnchantment(lg10.buff, w.TemplatePathId)) { NoteStructuredFollowUp410Drift(card.Id, "logic[1][0] buff 不是纯 enchantment 引用快照 pathid"); return false; }

            // ── 运行时卡表（普通卡）：trigger0 两行 + trigger410 一行；Ta/Fm/Mult 对普通卡恒 -1，⛔ 不当 truth 读 ──
            var rows0 = card.TriggerAbilityRowsOf(FollowUp410TriggerThisCardPlayed);
            if (rows0 == null || rows0.Length != 2) { NoteStructuredFollowUp410Drift(card.Id, "运行时 trigger0 行数≠2 rows=" + (rows0 == null ? "null" : rows0.Length.ToString())); return false; }
            var r00 = rows0[0]; var r01 = rows0[1];
            if (r00 == null || r01 == null || r00.Ab != 0 || r00.Lg != 0 || r00.Trigger != 0 || r00.TriggerValue != 0 || r00.Ca != FollowUp410CaBuffOthers || r00.Pa != 0
                || r01.Ab != 0 || r01.Lg != 1 || r01.Trigger != 0 || r01.TriggerValue != 0 || r01.Ca != FollowUp410CaFollowAfterResolution || r01.Pa != 0)
            { NoteStructuredFollowUp410Drift(card.Id, "运行时 trigger0 行不是 (0,0,ca30)/(0,1,ca320)"); return false; }
            if (!Fu410SpecExact(card.AbilityTargetCriteriaAt(0, 0), 10, 0, 1, 1, 1, 0, FollowUp410TraitBlind, 1, 1) || !Fu410RuntimeConditionAbsent(card, 0, 0))
            { NoteStructuredFollowUp410Drift(card.Id, "运行时 abilityTargetCriteria(0,0) 36 格/条件与 truth 不一致"); return false; }
            var rows410 = card.TriggerAbilityRowsOf(FollowUp410TriggerFollowUpResolution);
            if (rows410 == null || rows410.Length != 1) { NoteStructuredFollowUp410Drift(card.Id, "运行时 trigger410 行数≠1 rows=" + (rows410 == null ? "null" : rows410.Length.ToString())); return false; }
            var r410 = rows410[0];
            if (r410 == null || r410.Ab != 1 || r410.Lg != 0 || r410.Trigger != 410 || r410.TriggerValue != 0 || r410.Ca != FollowUp410CaTriggerEffectInCard || r410.Pa != 0)
            { NoteStructuredFollowUp410Drift(card.Id, "运行时 trigger410 行不是 (ab1,lg0,ca260)"); return false; }
            if (!Fu410SpecExact(card.AbilityTargetCriteriaAt(1, 0), 10, 1, 0, 0, 1, FollowUp410KeywordVehicle, 0, 0, 0) || !Fu410RuntimeConditionAbsent(card, 1, 0))
            { NoteStructuredFollowUp410Drift(card.Id, "运行时 abilityTargetCriteria(1,0) 36 格/条件与 truth 不一致"); return false; }

            plan = new StructuredFollowUp410Plan { Row = w, Truth = tc, Ability0 = ab0, Ability1 = ab1, Logic00 = lg00, Logic01 = lg01, Logic10 = lg10, RowsTrigger0 = rows0, RowsTrigger410 = rows410, CardId = card.Id };
            return true;
        }

        /// <summary>运行期模板本体闸：模板 truth canon/逐格 + 运行时 ctx.FindEnchantmentTemplate + 模板行/criteria/条件/abilityBuffs 载荷。任一不符 ⇒ false（调用方整卡回落）。</summary>
        static bool TryValidateStructuredFollowUp410Template(BattleContext ctx, StructuredFollowUp410Row w, out CardDef tmpl, out string why)
        {
            tmpl = null; why = null;
            if (ctx == null || w == null) { why = "ctx/row null"; return false; }
            var tt = CardAbilitiesTruth.Find(w.TemplateId);
            if (tt == null || tt.abilities == null || tt.abilities.Length != 1) { why = "truth 模板缺失或 abilities 不唯一"; return false; }
            if (!string.Equals(tt.name, w.TemplateName, StringComparison.Ordinal) || tt.cardType != w.TemplateCardType || tt.keyword != 0 || tt.targeted != 0
                || tt.hasActiveAbility != 0 || tt.hasAlternativeAbility != 0 || tt.maxTargets != 1 || (tt.cardTraits != null && tt.cardTraits.Length > 0))
            { why = "模板 truth 卡级字段漂移 name=" + (tt.name ?? "null") + " cardType=" + tt.cardType; return false; }
            var ab = tt.abilities[0];
            if (ab == null || ab.trigger != 0 || ab.logic == null || ab.logic.Length != 1) { why = "模板 truth 不是 trigger0 单 logic"; return false; }
            if (!string.Equals(GtCanonAbility(ab), w.TemplateAbilityCanon, StringComparison.Ordinal)) { why = "模板 ability canonical 漂移 live=[" + (GtCanonAbility(ab) ?? "null") + "]"; return false; }
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) { why = "模板 ability 头字段非默认"; return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !Fu410BoardCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { why = "模板 ability 级 criteria 非缺席（本模板无 boardCriteria 预检）"; return false; }
            var lg = ab.logic[0];
            if (lg == null) { why = "模板 logic[0] 空"; return false; }
            if (!string.Equals(GtCanonLogic(lg), w.TemplateLogicCanon, StringComparison.Ordinal)) { why = "模板 logic canonical 漂移 live=[" + (GtCanonLogic(lg) ?? "null") + "]"; return false; }
            if (lg.chosenAbility != FollowUp410CaBuffOthers || lg.playersAffected != 0 || lg.furtherMultiplier != 1 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) { why = "模板 ca30/pa0/fm1 非快照"; return false; }
            if (!TruthCriteriaAbsent(lg.multiplier) || !Fu410OtherBlocksNeutral(lg)) { why = "模板 multiplier 或旁块非中性"; return false; }
            if (!Fu410CriteriaExact(lg.targetCriteria, 10, 0, 1, 1, 1, 0, FollowUp410TraitBlind, 1, 1)) { why = "模板 truth targetCriteria 不是 ta10 enemy{hero,minions} 未盲 max1"; return false; }
            if (!Fu410BuffIsBlindAddTrait(lg.buff, 0)) { why = "模板 truth buff 不是 addTrait blind untilPlayerTurnStart（无 healthValueOptions17 残留）"; return false; }

            tmpl = ctx.FindEnchantmentTemplate(w.TemplateId);
            if (tmpl == null) { why = "ctx.FindEnchantmentTemplate 查不到 " + w.TemplateId; return false; }
            if (!string.Equals(tmpl.Id, w.TemplateId, StringComparison.Ordinal) || tmpl.CardType != w.TemplateCardType || tmpl.SpellType != 0 || !string.Equals(tmpl.Name, w.TemplateName, StringComparison.Ordinal))
            { why = "运行时模板 id/cardType/spellType/name 漂移 id=" + (tmpl.Id ?? "null") + " cardType=" + tmpl.CardType + " spellType=" + tmpl.SpellType + " name=" + (tmpl.Name ?? "null"); return false; }
            var rows = tmpl.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 1 || rows[0] == null || rows[0].Ab != 0 || rows[0].Lg != 0 || rows[0].Trigger != 0 || rows[0].TriggerValue != 0 || rows[0].Ca != w.TemplateCa)
            { why = "运行时模板 trigger0 行不是唯一 ab0/lg0/ca30"; return false; }
            var row = rows[0];
            if (row.Ta != w.TemplateTa || row.Fm != w.TemplateFm || row.Pa != w.TemplatePa) { why = "运行时模板行 ta/fm/pa 漂移 ta=" + row.Ta + " fm=" + row.Fm + " pa=" + row.Pa; return false; }
            if (!Fu410SpecExact(tmpl.AbilityTargetCriteriaAt(0, 0), 10, 0, 1, 1, 1, 0, FollowUp410TraitBlind, 1, 1) || !Fu410RuntimeConditionAbsent(tmpl, 0, 0))
            { why = "运行时模板 36 格/条件与快照不符"; return false; }

            var buffs = CardDatabase.AbilityBuffsOf(tmpl);
            if (buffs == null) { why = "运行时模板 abilityBuffs 列缺失(未知)"; return false; }
            if (buffs.Count != 1) { why = "运行时模板 abilityBuffs 行数≠1 count=" + buffs.Count; return false; }
            var br = buffs[0];
            if (br == null || br.Ab != 0 || br.Lg != 0 || br.IsHandBuff || br.BuffType != 3 || br.Trait != FollowUp410TraitBlind || br.TraitValue != 0 || br.UntilPlayerTurnStart != 1
                || br.NewRace != 0 || br.MeleeAttackChange != 0 || br.MeleeAttackValueOptions != 0 || br.RangeAttackChange != 0 || br.RangeAttackValueOptions != 0
                || br.ArmourChange != 0 || br.ArmourValueOptions != 0 || br.HealthChange != 0 || br.HealthValueOptions != 0 || br.CostChange != 0 || br.CostValueOptions != 0
                || br.RandomValueChange != 0 || br.PermanentBuff != 0 || br.DoNotStack != 0 || br.MarkOfChaosType != 0 || br.DaemonHostType != 0 || br.MutationType != 0
                || br.Extrinsic != 0 || br.ExtrinsicVariable != 0 || br.UntilEndOfTurn != 0 || br.UntilEnemyTurnStart != 0 || br.UntilFollowingPlayerTurnStart != 0 || br.UntilNextAttack != 0
                || br.EnchantmentPathId != 0 || !string.IsNullOrEmpty(br.EnchantmentId))
            { why = "运行时模板 abilityBuffs[0] 不是唯一 buffEffect addTrait blind untilPlayerTurnStart 快照"; return false; }
            return true;
        }

        /// <summary>局部 blind 落盘小径（照 StructuredAbility_TraitBuff.TbApplyTrait 思路，复用 UnitState 既有 ApplyTraitEffect/TempBuff 到期机器；⛔ 不写附魔/旧账）。
        /// owner=施放方座位（originalIsPlayer）；内部层数1（TbInternalValue(0)，同 W2）；timingBits0x02 + UntilMyNextTurn/TargetOwner=施放方。</summary>
        static bool Fu410ApplyBlind(BattleContext ctx, UnitState target, int owner, string by, string srcId)
        {
            if (ctx == null || target == null || target.Card == null || !target.IsAlive || owner < 0 || owner > 1) return false;
            var shape = new StructuredTraitBuffRow
            {
                CardId = string.IsNullOrEmpty(srcId) ? "GOF31" : srcId, Name = "Cloud of Smoke", Tactic = true, Keyword = null,
                TriggerNumber = FollowUp410TriggerThisCardPlayed, Ca = FollowUp410CaBuffOthers, Pa = 0,
                TraitNumber = FollowUp410TraitBlind, TraitValue = 0, Expiry = TbUntilPlayerTurnStart, Ta = 10,
                EnemyUnits = 1, IncludeHero = 1, IncludeMinions = 1, TraitsFilter = FollowUp410TraitBlind, ExcludeTrait = 1, MaxTargets = 1, TargetSelectMethod = 0,
            };
            bool ok = TbApplyTrait(ctx, target, shape, owner, "Cloud of Smoke", by);
            if (ok) target.BlindedAtStartOfTurn = false;   // 原版 AddEffect.c:487（A064）：挂上 blind 清 +0x56
            return ok;
        }

        /// <summary>战术正文入口（由 StructuredAbility_GatedTrait.RunTacticBodyOpsWithGatedTraitR2Owner 在 SAU52 未命中之后询问）。
        /// 命中即认领 GOF31 ability[0]：初发选目标（N>1 掷1）→ 落 blind；返回 true ⇒ 旧正文 ResolveOps 整套不跑。
        /// 未命中/形状或模板漂移 ⇒ false（不触计数、不掷随机、不改状态）⇒ 整卡回落旧路。</summary>
        internal static bool TryExecuteStructuredFollowUp410Tactic(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;   // 同 T9/SAU52：突触复读归旧正文链
            StructuredFollowUp410Plan plan;
            if (!TryGetStructuredFollowUp410Plan(card, out plan)) return false;
            CardDef tmpl; string why;
            if (!TryValidateStructuredFollowUp410Template(ctx, plan.Row, out tmpl, out why))
            {
                NoteStructuredFollowUp410Drift(card.Id, "template:" + why);
                return false;
            }
            var w = plan.Row; var lg = plan.Logic00;
            string by = "结构化B481·" + w.CardId + "·FollowUp410";
            // 外层 ta：truth DTO 唯一真值（canon/显式已钉10）；运行时 36 格 TargetsAffected 已在 TryGet 独立复核。普通卡运行时行 Ta/Fm/Mult=-1，⛔ 不读 outerRow.Ta。
            int ta = lg.targetCriteria.targetsAffected;
            // ① 初发选目标：沿用 B115 统一解算口（ta10 全取池→TargetCriteriaEval 36 格→maxTargets1 随机裁剪 GetRandomInt(0,N) 恰1次 iff N>1）。
            var initial = ResolveEnchantmentTargets(ctx, owner, null, null, ta, card, plan.RowsTrigger0[0], "buffOthers");
            if (initial == null) { NoteStructuredFollowUp410Drift(card.Id, "runtime:initial target resolver null"); return false; }   // 已校验形状下不应到达；未改任何状态

            _b481Fu410Executions++;
            int landed = 0;
            for (int i = 0; i < initial.Count; i++)
                if (initial[i] != null && Fu410ApplyBlind(ctx, initial[i], owner, by, w.CardId)) landed++;
            _b481Fu410InitialBlinds += landed;
            ctx.Log(by + "：GOF31 ability[0] trigger0 认领（旧正文不跑）· logic[0] ca30 初发盲：敌方 hero+minions 未盲池 " + (initial.Count > 0 ? "命中 " + initial[0].Name : "无合法目标") + " ⇒ 落盘 " + landed
                  + "（fm1 只系数；healthValueOptions17=SO残留不产数值；AddEffect 队列语义：本盲先于 follow 410 落盘）；logic[1] ca320 只排后续、本行休眠 buff 不施加");
            return true;
        }

        /// <summary>follow 出队（由 CardAbilityDispatch_B116.DispatchCardAbilityRows 在 trigger0 ca320 行、旧 DispatchCardAbility320 之前询问）。
        /// 返回 true = 本卡已认领该 ca320 行（含 ctx30 拒绝）；false = 非 GOF31/形状漂移 ⇒ 旧 B116 逐字接手。</summary>
        internal static bool TryExecuteStructuredFollowUp410Follow(BattleContext ctx, CardDef card, CardInstance inst, CardDef.TriggerAbilityIndexSpec row, int owner, int slot, UnitState targetCard)
        {
            if (ctx == null || card == null || row == null) return false;
            StructuredFollowUp410Plan plan;
            if (!TryGetStructuredFollowUp410Plan(card, out plan)) return false;
            if (row.Ab != 0 || row.Lg != 1 || row.Trigger != FollowUp410TriggerThisCardPlayed || row.TriggerValue != 0 || row.Ca != FollowUp410CaFollowAfterResolution) return false;
            CardDef tmpl; string why;
            if (!TryValidateStructuredFollowUp410Template(ctx, plan.Row, out tmpl, out why))
            {
                NoteStructuredFollowUp410Drift(card.Id, "template(follow):" + why);
                return false;
            }
            var w = plan.Row;
            var ps = (owner >= 0 && owner < ctx.Players.Length) ? ctx.Players[owner] : null;
            string by = "结构化B481·" + w.CardId + "·FollowUp410";
            _b481Fu410FollowClaims++;

            // ② 410 出队时本卡必须在墓地（ctx30；IsInCemetery 含放逐闩，等价原版 cardState==6）。不在墓地 ⇒ 410 不触发：不发事件、不跑模板、无任何副作用，仍归本 owner。
            bool inCemetery = inst != null && ps != null && ps.IsInCemetery(inst);
            if (!inCemetery)
            {
                _b481Fu410Ctx30Rejects++;
                ctx.Log(by + "：follow 出队（ActionType58 语义）→ trigger410 ctx30 Cemetery 运行期闸不过（GOF31 实例不在墓地）⇒ 410 不触发、无模板副作用");
                return true;
            }

            // 正常在墓地 ⇒ 410 过闸：复用既有表现事件口发 1 拍 FollowUpResolution（与原 B116 对 GOF31 正常路径的 1 拍等价；⛔ 不再经旧 DispatchCardAbility320）。
            EmitFollowUpResolution(ctx, card, owner, slot, inst != null ? inst.Id : 0);
            _b481Fu410FollowRuns++;
            var lg = plan.Logic10;
            int ta = lg.targetCriteria.targetsAffected;   // truth=10；runtime 36 格已在 TryGet 复核

            // ③ ca260：模板 raw=logic.buffEffect.enchantment（buffType0≠16，不读 cardChosenInSelection）；轮数=1（multiplier any→1，fm1 不增轮）；chance100 不掷。
            //    外层 = 施放方在场非残骸、keyword Vehicle(10) 的部队（carrier=null/owner=施放方；maxTargets0 ⇒ 不裁剪不掷骰，池序即目标表序）。
            var outer = ResolveEnchantmentTargets(ctx, owner, null, null, ta, card, plan.RowsTrigger410[0], "triggerEffectInCard");
            if (outer == null)
            {
                NoteStructuredFollowUp410Drift(w.CardId, "runtime:ca260 outer target resolver null");
                ctx.Log(by + "：ca260 外层载具表解算意外为空 ⇒ 本次不跑模板（不回退旧路，避免与已落初发双发）");
                return true;
            }
            var tmplRow = tmpl.TriggerAbilityRowsOf(0)[0];   // TryValidate 已核唯一 ab0/lg0/trigger0/ca30/Ta10/Fm1/Pa0
            var pending = new List<UnitState>(outer.Count);
            var pendingFrom = new List<UnitState>(outer.Count);
            int calls = 0; bool resolverGap = false;
            for (int i = 0; i < outer.Count; i++)
            {
                var t = outer[i];
                if (t == null) continue;
                calls++;   // 原版 ca260 对每个外层目标 T 同步调一次 CardScript.TriggerOtherCardAbility(T, raw, 0)；模板无 ability 级闸/无 boardCriteria 预检
                // 模板 logic[0] ca30 目标：既有 B115 同一解算器，carrier=actingCard=T（thisCard=T, actingCard=T, owner=施放方）→ enemyUnits 相对 T 阵营；
                // maxTargets1 ⇒ N>1 恰掷 1 次 GetRandomInt(0,N)，N∈{0,1} 0 次。此阶段只收集 pending，⛔ 尚不落任何 blind ⇒ 后一辆看不到前一发。
                var picks = ResolveEnchantmentTargets(ctx, owner, t, null, FollowUp410TemplateTa(w), tmpl, tmplRow, "30 buffOthers", t);
                if (picks == null) { resolverGap = true; NoteStructuredFollowUp410Drift(w.CardId, "runtime:template target resolver null at vehicle " + i); break; }
                for (int k = 0; k < picks.Count; k++)
                    if (picks[k] != null) { pending.Add(picks[k]); pendingFrom.Add(t); }
            }
            _b481Fu410TemplateTriggers += calls;
            if (resolverGap)
            {
                ctx.Log(by + "：模板目标解算意外判不了 ⇒ 本次 pending " + pending.Count + " 条一律不落盘（⛔ 不半执行/不回退旧路）");
                return true;
            }
            // ④ 全部模板调用返回后，再按入队顺序依次落盘（ActionType15 出队语义）。同一目标被多辆载具选中 ⇒ 逐次 TbApplyTrait：关键词层数/合并记录/TempBuff 同增。
            int applied = 0;
            for (int j = 0; j < pending.Count; j++)
                if (Fu410ApplyBlind(ctx, pending[j], owner, by, w.TemplateId)) applied++;
            _b481Fu410TemplateDecided += pending.Count;
            _b481Fu410TemplateApplied += applied;

            var sb = new System.Text.StringBuilder();
            for (int j = 0; j < pending.Count; j++)
            {
                if (j > 0) sb.Append("；");
                sb.Append((pendingFrom[j] != null ? pendingFrom[j].Name : "?")).Append("→").Append(pending[j] != null ? pending[j].Name : "?");
            }
            ctx.Log(by + "：follow 出队 → trigger410(ctx30 过,GOF31 在墓地) → ca260 1 轮 × 外层己方非残骸 Vehicle 部队 " + outer.Count + " 辆 ⇒ 模板 cde6 trigger0 ca30 调用 " + calls
                  + " 次；模板盲决策 " + pending.Count + " 条先入 pending（同一池、互不可见、可重复命中）→ 全部选完后按序落盘 " + applied + " 条"
                  + (pending.Count > 0 ? "（" + sb + "）" : "") + "；blind=untilPlayerTurnStart/施放者下个回合开始口径（TbApplyTrait 小径；不挂附魔、不写旧账、无血量变化）");
            return true;
        }

        static int FollowUp410TemplateTa(StructuredFollowUp410Row w) { return w != null ? w.TemplateTa : 10; }

        /// <summary>自检门：静态整卡形状闸（只看运行时卡 + live truth + 本卡运行期行/36 格；不触计数、不掷随机、不看模板本体）。</summary>
        public static bool StructuredFollowUp410OwnsForTest(CardDef card)
        {
            StructuredFollowUp410Plan p;
            return TryGetStructuredFollowUp410Plan(card, out p);
        }

        /// <summary>自检门：整卡形状 + 运行期模板本体（模板 truth canon/逐格 + ctx.FindEnchantmentTemplate + 模板行/36 格/abilityBuffs）。不触计数、不掷随机。</summary>
        public static bool StructuredFollowUp410TemplateReadyForTest(BattleContext ctx, CardDef card)
        {
            if (ctx == null || card == null) return false;
            StructuredFollowUp410Plan p; CardDef tmpl; string why;
            return TryGetStructuredFollowUp410Plan(card, out p) && TryValidateStructuredFollowUp410Template(ctx, p.Row, out tmpl, out why);
        }

        public static string StructuredFollowUp410TemplateIdForTest(string cardId)
        {
            var w = FindStructuredFollowUp410Row(cardId);
            return w != null ? w.TemplateId : null;
        }

        /// <summary>Editor 只读快照：白名单行期望值。</summary>
        public static FollowUp410Snapshot[] StructuredFollowUp410SnapshotsForTest()
        {
            var arr = new FollowUp410Snapshot[_structuredFollowUp410Rows.Length];
            for (int i = 0; i < _structuredFollowUp410Rows.Length; i++)
            {
                var w = _structuredFollowUp410Rows[i];
                arr[i] = new FollowUp410Snapshot
                {
                    CardId = w.CardId, Name = w.Name, TemplateId = w.TemplateId, TemplateName = w.TemplateName, TemplateMName = w.TemplateMName,
                    Ability0Canon = w.Ability0Canon, Logic00Canon = w.Logic00Canon, Logic01Canon = w.Logic01Canon, Ability1Canon = w.Ability1Canon, Logic10Canon = w.Logic10Canon,
                    TemplateAbilityCanon = w.TemplateAbilityCanon, TemplateLogicCanon = w.TemplateLogicCanon,
                    Cost = w.Cost, CardType = w.CardType, TemplatePathId = w.TemplatePathId, TemplateCardType = w.TemplateCardType, TemplateCa = w.TemplateCa,
                    TemplatePa = w.TemplatePa, TemplateFm = w.TemplateFm, TemplateTa = w.TemplateTa, TemplateTraitNumber = w.TemplateTraitNumber,
                };
            }
            return arr;
        }

        /// <summary>自检门：直接调同一战术执行体（与生产 wrapper 同一函数；由调用方负责此时机）。⛔ 生产侧别调。</summary>
        public static bool StructuredFollowUp410TacticBodyProbeForTest(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            return TryExecuteStructuredFollowUp410Tactic(ctx, owner, card, chosen);
        }

        /// <summary>自检门：直接调同一 follow 执行体（与 B116 钩子同一函数；由调用方负责此时机）。⛔ 生产侧别调。</summary>
        public static bool StructuredFollowUp410FollowProbeForTest(BattleContext ctx, CardDef card, CardInstance inst, CardDef.TriggerAbilityIndexSpec row, int owner, int slot, UnitState targetCard)
        {
            return TryExecuteStructuredFollowUp410Follow(ctx, card, inst, row, owner, slot, targetCard);
        }
    }
}
