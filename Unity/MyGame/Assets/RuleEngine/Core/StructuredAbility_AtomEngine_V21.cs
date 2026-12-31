// StructuredAbility_AtomEngine_V21.cs — 会话503 · 原子引擎 v21：独立 lane `tactic_body_heal_and_buff`（owner `atom_heal_buff_tactics`）
//
// ── 范围（只收「可见/隐藏引擎内战术 · 普通正文 trigger0 · 同 ability 两行逻辑 · 治疗＋属性/特性」两行都 clean 的整卡）──────
//   · SOR41 Conviction of Faith（Sororitas 可见战术 3费 · targeted=0 · 单 ability trigger0 两行）
//       logic[0] ca20 doHeal  · ta10 friendlyUnits=1 includeHero=1 includeMinions=1 · heal{2,2,vo0} → 己方在场督军+部队各治 2（先）。
//       logic[1] ca30 buffOthers · 同一 ta10 目标表 · buff{bt1 armourChange=+2, untilPlayerTurnStart=1} → 同表每个目标 Armour+2，持续到施放者下个回合开始（后）。
//   · SAU54 Conquering Tyrant（Sautekh 可见战术 6费 · targeted=0 · 单 ability trigger0 两行）
//       logic[0] ca20 doHeal · ta120 friendlyHero · heal{5,5,vo0} → 施放方督军治 5（先）。
//       logic[1] ca30 buffOthers · ta120 · buff{bt1 meleeAttackChange=+2} 永久 → 施放方督军近战 Attack+2 永久（后）。
//       休眠残键：同行 heal{4,4,vo0} —— ca30 只读 buffEffect，⛔ 不第二次治疗；只入整卡 canon 闸/投影。
//   · GOF42 Da Irongob（Goff 可见战术 4费 · targeted=0 · 单 ability trigger0 两行；⚠ 与另两张行序相反）
//       logic[0] ca30 buffOthers · ta120 · buff{bt3 trait=930(concussive) traitValue=0, untilPlayerTurnStart=1} → 施放方督军获得 concussive 直到施放者下个回合开始（先）。
//       logic[1] ca20 doHeal · ta120 · heal{5,5,vo0} → 施放方督军治 5（后）。
//       休眠残键：同行 buff{buffType=1, trait=930, armourChange=+5} —— ca20 只读 healCriteria，⛔ 不加甲/不加特性；只入整卡 canon 闸/投影。
//   · 7831725387c8a774dbdf5b6492d928e0 Nexus of Devotion（Genestealers 隐藏战术 2费 · 静态 ephemeral(5) · targeted=0 · 引擎 cards_engine.json 实有可加载 CardDef 行，inventoryOptions=10/showInCollectionOptions=0 同 v15 Quail · 单 ability trigger0 两行）
//       logic[0] ca20 doHeal · ta10 友方 H/M · heal{1,1,vo0} → 同 SOR41 目标形状各治 1（先）。
//       logic[1] ca30 buffOthers · 同一 ta10 目标表 · buff{bt1 meleeAttackChange=+1, rangeAttackChange=+1, untilEndOfTurn=1} → 同表每个目标 Attack+1、RangedAttack+1，至本回合结束（后）。
//
// ── 原版语义（第一权威 d:/2/tools/decomp_full Ghidra；clean C# 仅对照；详见 REPORT.md §3 新锚点建议）────────────────────────
//   · ca20 doHeal：AbilityLogic__PlayAbility.c:1262-1306（:1178 iVar8!=0x14 分叉；:1262 取 healCriteria +0x48；:1275 GetValueFromCriteria；
//       :1291 targets.Count<2 → HealOneCharacter(targets[0])；:1301 else → HealMultipleCharacters(targets)）。
//       只读 healCriteria min/max/valueOptions；该支不引用 buffEffect(+0x50)/damage/summon/handBuff/manaBuff/playersAffected ⇒ 同行为休眠残键。
//       vo0 且 min==max>0 ⇒ 固定量、不掷骰。落地唯一原语 RuleCore.HealUnit(ctx,target,amount,false)（满血/溢疗/残骸/corrupt 实疗按原版四闸）。
//   · ca30 buffOthers：PlayAbility.c:1179-1224（:1186-1187 每次 GetNewInstanceOfThisEffect(logic.buffEffect +0x50)；:1188 AdjustCardEffect；
//       :1198-1205 originalIsPlayer=thisCard.isPlayer、enchantingCard=thisCard；:1218 BattleManager.AddEffect(target,…)）。
//       只对 possibleTargets 每个目标施加 buffEffect 一次；该支不引用 healCriteria(+0x48) ⇒ SAU54 lg1 heal{4,4} 休眠（A053/A183 既有实读）。
//       bt1 → ScbApplyAddStats（永久）/ TsbApplyAddStats（限时，既有 TempBuff 到期机）；bt3 → TbApplyTrait（唯一原语）。
//   · ta10 allFiltered：AbilityLogic__GetTargets.c:972-989 以 thisCard(+0x40 isPlayer) 选 friendly/enemy 旗，GetUnitsInPlayList(includeHero +0x16, includeMinions +0x17,
//       includeRemnants +0x1b, …)；:1081-1095 公共 FilterMethods.CheckIfMeetsCriteria。战术正文 thisCard=战术牌本身（非单位）⇒ 不含「自己」；
//       includeRemnants=0 ⇒ 残骸排除；不含敌方；顺序=PlayOrder（合同 [T1]）。本 lane 走 RuleCore.ResolveUnitTargets(ta10, CasterSeat=owner, ThisCard=null, ActingCard=null, Chosen=chosen)（v6/v7 先例）。
//   · ta120 friendlyHero：GetTargets.c:721-735 iVar6==0x78 → :727 uVar18=*(param_4+0x40)（actingCard.isPlayer）→ :729 GetHero(manager, that side)。
//       ⚠ 不是 thisCard.isPlayer（A017 旧注已由 TC [T4] 订正为 actingCard 口径）。
//       战术正文的 actingCard 归属（本次新实读）：RawCardScript__OnCardPlayedWithTarget.c:20 op_Equality(param_3=thisCard, param_4=cardPlayed)
//       → :43 TriggerAbilities(raw, trigger 0, manager, thisCard, cardPlayed, targetCard, …) → RawCardScript__TriggerAbilities.c:184/231 原样转 TriggerAbility
//       → RawCardScript__TriggerAbility.c:31 AbilityData__SetNewData(abilityData, param_4=thisCard, param_5=cardPlayed, param_6=targetCard, …)
//       → AbilityData__SetNewData.c:7/9/11 写 +0x10/+0x18/+0x20 ⇒ AbilityData.actingCard=cardPlayed；ThisCardPlayed 入口已证 thisCard==cardPlayed ⇒ actingCard=刚打出的战术牌本身，
//       其 isPlayer=施放方座位。⇒ 原版 ta120 = GetHero(施放方座位) = 施放方督军（恰与 truth 文本 "your Warlord" 一致）。
//       本引擎战术正文无载体 UnitState；按 TC [T4] 合同必须显式给 ActingCard：本 lane 对 ta120 行传 ActingCard=RuleCore.WarlordOfSide(ctx, owner)（施放方督军的 UnitState），
//       合同 TargetContractsSeatOf→该督军座位=owner→WarlordOfSide(ctx, owner) 单例返回；与原版取同一督军对象。ta10 行仍传 ActingCard=null（v6/v7 先例）。
//   · bt1 限时/永久：ScbApplyAddStats（永久 AddStatMod / armour AddKeyword）· TsbApplyAddStats（既有 B03 波2：TempBuff Owner=TargetOwner=施放者、
//       untilPlayerTurnStart→UntilMyNextTurn=true 在施放者下个 BeginTurn 到期；untilEndOfTurn→UntilMyNextTurn=false 本回合末到期；护甲同源同刻合并口径原样复用）。
//       来源令牌：与 v7 同口径，每次施放生成一个新令牌 `atomv21:<CardId>#<seq>`（仅作 TsbApplyAddStats 的 Src 标签；不新造到期器/存储）。
//   · bt3 限时：TbApplyTrait（既有 B04 W2：ApplyTraitEffect(buffType3, stackType-1, timingBits=0x02) + TempBuff{IsKeyword=true,Name="concussive",Value=1,
//       Owner=TargetOwner=owner,UntilMyNextTurn=true,TraitRec=rec}）。trait930 规范键 `concussive`（TbTraitKeyOfNumber）；traitValue=0 → 内部层数 1。
//   · 行序与快照：按 truth logic[] 原序逐行执行（SOR41/SAU54/Nexus 先治后增益；GOF42 先特性后治疗）。与 v7/v9/v20 同口径：进入执行体前按行序把全部 unit-target 行
//       经 ResolveUnitTargets 预解成表（CommitRandom=true；本 canon maxTargets=0 全程零抽取），再逐行施加。canon 内各行判据只有「友方/敌我＋H/M＋无其它筛」，
//       前一行（治/加属性/加特性）不改变任何候选的 IsAlive/IsRemnant/座位/卡种/关键字/条件 ⇒ 预解快照与逐行现解同集同序；ta120 为直接档与盘面无关。边界如实报告。
//   · 0 RNG / 0 新游戏状态 / 0 新存储：所有行 vo0 固定量、maxTargets=0 不裁、ta10 无随机、ta120 直接档。
//
// ── 入口（AtomEngine.cs 唯一锚点纯插入 1 条；旧 v1–v20 分支/计数/日志逐字不动）──────────────────────────────────────────────────
//   EffectResolver.PlayTacticBodyDeferred → … → RunTacticBodyOpsWithDamageHealOwner → TryExecuteStructuredAtomTactic 顶部（v18 事实分流之后、TryCompileStructuredAtomPlan 之前）
//      if (AtomHealBuffIsFactCard(card)) return TryExecuteStructuredAtomHealBuffTactic(ctx, owner, card, chosen, out fired);
//   事实表未命中 ⇒ 立即 false，旧路逐字不变；事实表命中但 truth/运行期漂移 ⇒ NoteDrift 一次 + false（整卡回落旧路，⛔ 不再落其它 Atom lane 重复编译）。
//   chosen 带 Synapse ⇒ 编译后、计数前让回旧复读路（与 v4/v6/v7 同口径；四卡 targeted=0，自然出牌 chosen=null）。
//
// ── 计数（全独立；⛔ 不读写旧 `_atomKit` / v6/v7/v15 / 旧 owner 计数）──────────────────────────────────────────────────────────
//   runs：编译通过且全部行经 ResolveUnitTargets 预解为 Ok/Empty 后进入执行体的次数（含 0 目标/满血/已死等合法零效果）
//   steps：已执行 logic 行数（每次 run 按 truth 行序逐行 +1，恒为 2）
//   hits：累计成功施加次数（fired 之和）= 实际回血>0 的目标数 + Scb/Tsb 返回真的目标数 + TbApplyTrait 返回真的目标数
//   declined：一次 run 结束时 hits==0 的次数 · heals=HealUnit 调用次数 · healActual=HealUnit 实际回血总点数
//   statHits：ScbApplyAddStats/TsbApplyAddStats 返回真次数 · traitHits：TbApplyTrait 返回真次数
//   drift：事实卡 truth 整卡 canon/行解码 或 运行期投影 不符导致整卡拒认（同卡同因只记一次，直到 Reset）
//   ForTest：StructuredAtomOwnsHealBuffTacticForTest / StructuredAtomHealBuffSnapshotForTest / Runs/Steps/Hits/Declined/Drift/Heals/HealActual/StatHits/TraitHits + ResetStructuredAtomHealBuffForTest。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomLaneHealBuff = "tactic_body_heal_and_buff";
        internal const string AtomHealBuffOwner = "atom_heal_buff_tactics";
        internal const string AtomHealBuffName = "HealBuff";

        const string AtomHealBuffKindHeal = "Heal";
        const string AtomHealBuffKindAddStats = "AddStats";
        const string AtomHealBuffKindAddTrait = "AddTrait";

        const string AtomHealBuffShapeTa10 = "ta10_friendly_hero_minions";
        const string AtomHealBuffShapeTa120 = "ta120_caster_hero";

        // 本 lane 自用到期标签（0/1/2 恰与 TbPerm/TbUntilEndOfTurn/TbUntilPlayerTurnStart 同值；喂 Tsb 时再映射到 Ttb*）
        const int AtomHbExpiryPermanent = 0;
        const int AtomHbExpiryEndOfTurn = 1;
        const int AtomHbExpiryPlayerTurnStart = 2;

        /// <summary>本 lane 一行执行步骤（编译产物；只读视图，不写回 truth/CardDef）。</summary>
        sealed class AtomHealBuffRowPlan
        {
            public int AbilityIndex, LogicIndex, Ca, PlayersAffected;
            public string Kind;              // Heal / AddStats / AddTrait
            public string TargetShape;       // ta10_friendly_hero_minions / ta120_caster_hero
            public bool NeedsCasterHero;     // ta120 行：合同 ActingCard 显式传施放方督军 UnitState
            public int Amount;               // Heal: 固定治疗量；其它 0
            public int Melee, Ranged, Armour, Health;
            public int TraitNumber, TraitValue, Expiry; // Expiry: AtomHbExpiry*（AddStats 限时/永久；AddTrait 同值映射 Tb*）
            public int DormantHealAmount;    // ca30 行不读的 healCriteria 残值（SAU54 lg1=4）；只入闸/投影，⛔ 不施放
            public int DormantBuffArmour;    // ca20 行不读的 buffEffect.armourChange 残值（GOF42 lg1=5）；只入闸/投影，⛔ 不施放
            public int DormantBuffTrait;     // ca20 行不读的 buffEffect.trait 残值（GOF42 lg1=930）；只入闸/投影，⛔ 不施放
            public CardAbilitiesTruth.LogicDto Logic;
            /// <summary>永久 AddStats 交给既有 ScbApplyAddStats 的只读视图（其它步骤 null）。</summary>
            public StructuredStatCostBuffRow StatRow;
            /// <summary>限时 AddStats 交给既有 TsbApplyAddStats 的只读视图（其它步骤 null）。</summary>
            public StructuredTimedStatBuffRow TimedRow;
            /// <summary>AddTrait 交给既有 TbApplyTrait 的只读视图（其它步骤 null）。</summary>
            public StructuredTraitBuffRow TraitRow;
        }

        sealed class AtomHealBuffPlan
        {
            public string CardId, Name, Lane;
            public List<AtomHealBuffRowPlan> Steps;
            public AtomHealBuffFactEntry Fact;
            public CardAbilitiesTruth.CardDto Truth;
        }

        /// <summary>整卡机读 canon 事实表：逐字抄自 wf_rulecard.py v0.7.1 show 的 GtCanonAbility/GtCanonLogic（truth 全 `abilities[]`，含兄弟行/dormant 键）＋卡级 truth 标量/静态 trait。</summary>
        sealed class AtomHealBuffFactEntry
        {
            public string CardId, Name;
            public int CardType, Keyword, Targeted, MaxTargets, HasActiveAbility, HasAlternativeAbility;
            public string TraitsCanon;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
        }

        static readonly AtomHealBuffFactEntry[] _atomHealBuffFacts =
        {
            new AtomHealBuffFactEntry
            {
                CardId = "SOR41", Name = "Conviction of Faith",
                CardType = 20, Keyword = 0, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "",
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "chosenAbility=20;heal=maxValue=2;minValue=2;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                        "buff=armourChange=2;buffType=1;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                    },
                },
            },
            new AtomHealBuffFactEntry
            {
                CardId = "SAU54", Name = "Conquering Tyrant",
                CardType = 20, Keyword = 0, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "",
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "chosenAbility=20;heal=maxValue=5;minValue=5;targetCriteria=targetsAffected=120",
                        "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;heal=maxValue=4;minValue=4;targetCriteria=targetsAffected=120",
                    },
                },
            },
            new AtomHealBuffFactEntry
            {
                CardId = "GOF42", Name = "Da Irongob",
                CardType = 20, Keyword = 0, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "",
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=buffType=3;trait=930;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=120",
                        "buff=armourChange=5;buffType=1;trait=930;chosenAbility=20;heal=maxValue=5;minValue=5;targetCriteria=targetsAffected=120",
                    },
                },
            },
            new AtomHealBuffFactEntry
            {
                CardId = "7831725387c8a774dbdf5b6492d928e0", Name = "Nexus of Devotion",
                CardType = 20, Keyword = 0, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "ephemeral:5:0",
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "chosenAbility=20;heal=maxValue=1;minValue=1;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                        "buff=buffType=1;meleeAttackChange=1;rangeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                    },
                },
            },
        };

        static int _atomHealBuffRuns;
        static int _atomHealBuffSteps;
        static int _atomHealBuffHits;
        static int _atomHealBuffDeclined;
        static int _atomHealBuffDriftRejects;
        static int _atomHealBuffHealCalls;
        static int _atomHealBuffHealActual;
        static int _atomHealBuffStatHits;
        static int _atomHealBuffTraitHits;
        static int _atomHealBuffCastSeq;
        static readonly HashSet<string> _atomHealBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredAtomHealBuffRunsForTest { get { return _atomHealBuffRuns; } }
        public static int StructuredAtomHealBuffStepsForTest { get { return _atomHealBuffSteps; } }
        public static int StructuredAtomHealBuffHitsForTest { get { return _atomHealBuffHits; } }
        public static int StructuredAtomHealBuffDeclinedForTest { get { return _atomHealBuffDeclined; } }
        public static int StructuredAtomHealBuffDriftForTest { get { return _atomHealBuffDriftRejects; } }
        public static int StructuredAtomHealBuffHealsForTest { get { return _atomHealBuffHealCalls; } }
        public static int StructuredAtomHealBuffHealActualForTest { get { return _atomHealBuffHealActual; } }
        public static int StructuredAtomHealBuffStatHitsForTest { get { return _atomHealBuffStatHits; } }
        public static int StructuredAtomHealBuffTraitHitsForTest { get { return _atomHealBuffTraitHits; } }
        public static void ResetStructuredAtomHealBuffForTest()
        {
            _atomHealBuffRuns = 0; _atomHealBuffSteps = 0; _atomHealBuffHits = 0; _atomHealBuffDeclined = 0; _atomHealBuffDriftRejects = 0;
            _atomHealBuffHealCalls = 0; _atomHealBuffHealActual = 0; _atomHealBuffStatHits = 0; _atomHealBuffTraitHits = 0; _atomHealBuffCastSeq = 0;
            _atomHealBuffDriftNoted.Clear();
        }
        static string AtomHealBuffCountersText()
        {
            return "runs=" + _atomHealBuffRuns + " steps=" + _atomHealBuffSteps + " hits=" + _atomHealBuffHits + " declined=" + _atomHealBuffDeclined + " drift=" + _atomHealBuffDriftRejects
                + " healCalls=" + _atomHealBuffHealCalls + " healActual=" + _atomHealBuffHealActual + " statHits=" + _atomHealBuffStatHits + " traitHits=" + _atomHealBuffTraitHits;
        }
        /// <summary>整卡拒认记账：同卡同因只记一次 Drift（重复编译失败不重复累加），并只出一次 Warning。</summary>
        static void AtomHealBuffNoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_atomHealBuffDriftNoted.Add(key)) return;
            _atomHealBuffDriftRejects++;
            UnityEngine.Debug.LogWarning("[B517ATOMHBT] 原子引擎 v21 " + AtomLaneHealBuff + " 「" + (cardId ?? "?") + "」拒认（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps、不掷随机、不改状态）。");
        }

        static AtomHealBuffFactEntry AtomHealBuffFactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomHealBuffFacts.Length; i++)
                if (string.Equals(_atomHealBuffFacts[i].CardId, id, StringComparison.Ordinal)) return _atomHealBuffFacts[i];
            return null;
        }

        /// <summary>v21 事实快筛（不编译、不计数、不记 Drift）：仅四卡事实表。非本 lane 立即 false。</summary>
        static bool AtomHealBuffIsFactCard(CardDef card)
        {
            return card != null && !string.IsNullOrEmpty(card.Id) && AtomHealBuffFactOf(card.Id) != null;
        }

        // ── truth 整卡 canon + 逐格 ──────────────────────────────────────────────────────────────
        static bool AtomHealBuffWholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomHealBuffFactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != entry.CardType || tc.keyword != entry.Keyword || tc.targeted != entry.Targeted || tc.maxTargets != entry.MaxTargets) return false;
            if (tc.hasActiveAbility != entry.HasActiveAbility || tc.hasAlternativeAbility != entry.HasAlternativeAbility) return false;
            if (!string.Equals(AtomCodex145TruthTraitsCanon(tc), entry.TraitsCanon ?? "", StringComparison.Ordinal)) return false;
            var abils = tc.abilities;
            if (abils == null || entry.AbilityCanons == null || entry.LogicCanons == null || abils.Length != entry.AbilityCanons.Length || abils.Length != entry.LogicCanons.Length) return false;
            for (int a = 0; a < abils.Length; a++)
            {
                var ab = abils[a];
                if (ab == null) return false;
                if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanons[a] ?? "", StringComparison.Ordinal)) return false;
                var lgs = ab.logic; var want = entry.LogicCanons[a];
                if (lgs == null || want == null || lgs.Length != want.Length) return false;
                for (int l = 0; l < lgs.Length; l++)
                {
                    if (lgs[l] == null) return false;
                    if (!string.Equals(GtCanonLogic(lgs[l]) ?? "", want[l] ?? "", StringComparison.Ordinal)) return false;
                }
            }
            return true;
        }

        static bool AtomHealBuffStrArrEmpty(string[] a) { return a == null || a.Length == 0; }

        /// <summary>ta10 封闭形状：targetsAffected=10 · friendlyUnits=1 · includeHero=1 · includeMinions=1，其余 32 格/条件/白名单全 0/空。</summary>
        static bool AtomHealBuffCriteriaIsFriendlyHeroMinionsTa10(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return false;
            return c.targetsAffected == 10 && c.friendlyUnits == 1 && c.includeHero == 1 && c.includeMinions == 1
                && c.enemyUnits == 0 && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeRemnants == 0 && c.includeHeroParts == 0 && c.includeSelf == 0
                && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0
                && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeCondition == 0
                && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0 && c.spellType == 0
                && c.selectFromChooseResolution == 0 && c.playerTurn == 0 && c.countOptions == 0 && c.triggerIf == 0 && c.referenceValue == 0
                && AtomHealBuffStrArrEmpty(c.filterSpecificCards) && (c.excludeEnchantments == null || c.excludeEnchantments.Length == 0);
        }

        /// <summary>ta120 封闭形状：targetsAffected=120，其余格全 0/空（原版直接 GetHero(actingCard.isPlayer)，不筛不裁）。</summary>
        static bool AtomHealBuffCriteriaIsCasterHeroTa120(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return false;
            return c.targetsAffected == 120
                && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.includeHero == 0 && c.includeMinions == 0 && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0
                && c.includeRemnants == 0 && c.includeHeroParts == 0 && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0
                && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 0
                && c.conditionsFilter == 0 && c.excludeTrait == 0 && c.excludeCondition == 0 && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.attackFilter == 0 && c.attackFilterOption == 0
                && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0 && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && c.selectFromChooseResolution == 0 && c.playerTurn == 0 && c.countOptions == 0 && c.triggerIf == 0 && c.referenceValue == 0
                && AtomHealBuffStrArrEmpty(c.filterSpecificCards) && (c.excludeEnchantments == null || c.excludeEnchantments.Length == 0);
        }

        /// <summary>ca20 行可带、但 ca20 不读的休眠 buff 残键（实读形：GOF42 lg1 buff{bt1 trait=930 armourChange=+5} 无任何旗标/文本/附魔）。</summary>
        static bool AtomHealBuffIsDormantBuffAfterHeal(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            if (b.buffType != 1 || b.trait != 930 || b.traitValue != 0 || b.newRace != 0) return false;
            if (b.armourChange != 5 || b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.healthChange != 0 || b.costChange != 0 || b.randomValueChange != 0) return false;
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.costValueOptions != 0) return false;
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return false;
            return AtomCodex145BuffOtherFieldsZero(b);
        }

        /// <summary>活动 AddStats(bt1) 解码：固定 vo0 正增量、无 trait/cost/random/flag/文本/附魔；时限只认 永久 / untilEndOfTurn=1 / untilPlayerTurnStart=1 单旗。返回 null=吻合。</summary>
        static string AtomHealBuffDecodeAddStats(CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health, out int expiry)
        {
            melee = ranged = armour = health = 0; expiry = AtomHbExpiryPermanent;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1";
            if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt1 夹带旗标/文本/附魔";
            if (b.trait != 0 || b.traitValue != 0) return "bt1 活动行夹带 trait";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt1 动态取值选项≠0";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt1 夹带 cost/random";
            int eot = b.untilEndOfTurn, pts = b.untilPlayerTurnStart;
            if (b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "bt1 时限组合不归本 lane";
            if (eot != 0 && pts != 0) return "bt1 untilEndOfTurn 与 untilPlayerTurnStart 同时置位";
            if (eot == 1) expiry = AtomHbExpiryEndOfTurn; else if (eot != 0) return "bt1 untilEndOfTurn=" + eot;
            if (pts == 1) expiry = AtomHbExpiryPlayerTurnStart; else if (pts != 0) return "bt1 untilPlayerTurnStart=" + pts;
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange;
            if (melee < 0 || ranged < 0 || armour < 0 || health < 0) return "bt1 负增量不归本 lane";
            if (melee == 0 && ranged == 0 && armour == 0 && health == 0) return "bt1 全零增量";
            return null;
        }

        /// <summary>活动 AddTrait(bt3) 解码：本 lane 只收 trait930 concussive、traitValue=0、无属性/费用/旗标/文本/附魔；时限 永久/EOT/PTS 单旗。</summary>
        static string AtomHealBuffDecodeAddTrait(CardAbilitiesTruth.BuffDto b, out int traitNumber, out int traitValue, out int expiry)
        {
            traitNumber = traitValue = 0; expiry = AtomHbExpiryPermanent;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3";
            if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt3 夹带旗标/文本/附魔";
            if (b.newRace != 0 || b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0) return "bt3 夹带属性/种族增量（本 lane 只认纯存在词）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt3 动态属性选项≠0";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt3 夹带 cost/random";
            int eot = b.untilEndOfTurn, pts = b.untilPlayerTurnStart;
            if (b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "bt3 时限组合不归本 lane";
            if (eot != 0 && pts != 0) return "bt3 untilEndOfTurn 与 untilPlayerTurnStart 同时置位";
            if (eot == 1) expiry = AtomHbExpiryEndOfTurn; else if (eot != 0) return "bt3 untilEndOfTurn=" + eot;
            if (pts == 1) expiry = AtomHbExpiryPlayerTurnStart; else if (pts != 0) return "bt3 untilPlayerTurnStart=" + pts;
            traitNumber = b.trait; traitValue = b.traitValue;
            if (traitNumber != 930) return "trait=" + traitNumber + " 不归本 lane（只收 930 concussive）";
            if (traitValue != 0) return "trait930 concussive 为纯存在词，traitValue=" + traitValue + "≠0";
            return null;
        }

        /// <summary>v21 活动行解码（整卡恰 1 ability × 2 logic；全部字段严格核对，休眠残键只认已实读形）。返回 false 时 why 给拒认原因。</summary>
        static bool AtomHealBuffDecodeRows(CardAbilitiesTruth.CardDto tc, AtomHealBuffFactEntry e, out List<AtomHealBuffRowPlan> steps, out string why)
        {
            steps = new List<AtomHealBuffRowPlan>(2); why = null;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) { why = "整卡 abilities 不是恰 1 条"; return false; }
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) { why = "ability 头 trigger/triggerValue/priority/context/random 不符 trigger0/全零"; return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) { why = "ability 级 criteria 闸非缺席"; return false; }
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != 2) { why = "logic 行数≠2"; return false; }
            for (int li = 0; li < 2; li++)
            {
                var lg = lgs[li];
                if (lg == null) { why = "logic[" + li + "] 为 null"; return false; }
                if (lg.furtherMultiplier != 0) { why = "logic[" + li + "] furtherMultiplier=" + lg.furtherMultiplier + "≠0"; return false; }
                if (lg.chanceOfHappening != 0) { why = "logic[" + li + "] chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return false; }
                if (lg.checkIfCasterInPlay != 0) { why = "logic[" + li + "] checkIfCasterInPlay≠0"; return false; }
                if (lg.playersAffected != 0) { why = "logic[" + li + "] playersAffected=" + lg.playersAffected + "≠0"; return false; }
                if (!TruthCriteriaAbsent(lg.multiplier)) { why = "logic[" + li + "] multiplier 非缺席"; return false; }
                if (!PilotTruthDamageNeutral(lg.damage)) { why = "logic[" + li + "] damage 非中性"; return false; }
                if (!PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff)) { why = "logic[" + li + "] handBuff/mana 非中性"; return false; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "logic[" + li + "] summon 非中性"; return false; }
                var c = lg.targetCriteria;
                if (c == null) { why = "logic[" + li + "] targetCriteria 缺席"; return false; }
                bool ta10 = AtomHealBuffCriteriaIsFriendlyHeroMinionsTa10(c);
                bool ta120 = AtomHealBuffCriteriaIsCasterHeroTa120(c);
                if (!ta10 && !ta120) { why = "logic[" + li + "] targetCriteria 不在本 lane 封闭形状(ta10 友方H/M 或 ta120)"; return false; }
                string shape = ta120 ? AtomHealBuffShapeTa120 : AtomHealBuffShapeTa10;
                var st = new AtomHealBuffRowPlan { AbilityIndex = 0, LogicIndex = li, Ca = lg.chosenAbility, PlayersAffected = lg.playersAffected, Logic = lg, TargetShape = shape, NeedsCasterHero = ta120 };
                if (lg.chosenAbility == 20)
                {
                    // ca20 doHeal：只读 healCriteria（固定 vo0 min==max>0）；buff 若为非中性只认已实读休眠残键形（GOF42 lg1）。
                    var h = lg.heal;
                    if (h == null || h.valueOptions != 0 || h.minValue <= 0 || h.minValue != h.maxValue) { why = "logic[" + li + "] doHeal heal 非固定正等值 vo0"; return false; }
                    if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff))
                    {
                        if (!AtomHealBuffIsDormantBuffAfterHeal(lg.buff)) { why = "logic[" + li + "] doHeal 夹带非白名单 buff"; return false; }
                        st.DormantBuffArmour = lg.buff.armourChange; st.DormantBuffTrait = lg.buff.trait;
                    }
                    st.Kind = AtomHealBuffKindHeal; st.Amount = h.minValue;
                }
                else if (lg.chosenAbility == 30)
                {
                    // ca30 buffOthers：只读 buffEffect；heal 若为非中性只认已实读休眠残键形（SAU54 lg1 heal{4,4,vo0}）。
                    if (lg.heal != null && !PilotTruthHealNeutral(lg.heal))
                    {
                        if (lg.heal.valueOptions != 0 || lg.heal.minValue != 4 || lg.heal.maxValue != 4) { why = "logic[" + li + "] buffOthers 夹带非白名单 heal"; return false; }
                        st.DormantHealAmount = lg.heal.minValue;
                    }
                    if (lg.buff == null || PilotTruthBuffNeutral(lg.buff)) { why = "logic[" + li + "] buffOthers buff 缺席"; return false; }
                    int expiry, m, r, a, hp;
                    if (lg.buff.buffType == 1)
                    {
                        string dw = AtomHealBuffDecodeAddStats(lg.buff, out m, out r, out a, out hp, out expiry);
                        if (dw != null) { why = "logic[" + li + "] buffOthers " + dw; return false; }
                        st.Kind = AtomHealBuffKindAddStats; st.Melee = m; st.Ranged = r; st.Armour = a; st.Health = hp; st.Expiry = expiry;
                        if (expiry == AtomHbExpiryPermanent)
                        {
                            st.StatRow = new StructuredStatCostBuffRow
                            {
                                CardId = e.CardId, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                                Ta = c.targetsAffected, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions,
                                IncludeSelf = c.includeSelf, KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                            };
                        }
                        else
                        {
                            st.TimedRow = new StructuredTimedStatBuffRow
                            {
                                CardId = e.CardId, Name = e.Name, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, Melee = m, Ranged = r, Armour = a, Health = hp,
                                Expiry = expiry == AtomHbExpiryEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart,
                                Ta = c.targetsAffected, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions,
                                IncludeSelf = c.includeSelf, KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter,
                            };
                        }
                    }
                    else if (lg.buff.buffType == 3)
                    {
                        int tn, tv;
                        string dw = AtomHealBuffDecodeAddTrait(lg.buff, out tn, out tv, out expiry);
                        if (dw != null) { why = "logic[" + li + "] buffOthers " + dw; return false; }
                        st.Kind = AtomHealBuffKindAddTrait; st.TraitNumber = tn; st.TraitValue = tv; st.Expiry = expiry;
                        st.TraitRow = new StructuredTraitBuffRow
                        {
                            CardId = e.CardId, Name = e.Name, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, TraitNumber = tn, TraitValue = tv,
                            Expiry = expiry == AtomHbExpiryEndOfTurn ? TbUntilEndOfTurn : (expiry == AtomHbExpiryPlayerTurnStart ? TbUntilPlayerTurnStart : TbPerm),
                            Ta = c.targetsAffected, FriendlyUnits = c.friendlyUnits, EnemyUnits = c.enemyUnits, IncludeHero = c.includeHero, IncludeMinions = c.includeMinions,
                            IncludeSelf = c.includeSelf, KeywordFilter = c.keywordFilter, TraitsFilter = c.traitsFilter, ExcludeTrait = c.excludeTrait, MaxTargets = c.maxTargets, TargetSelectMethod = c.targetSelectMethod,
                        };
                    }
                    else { why = "logic[" + li + "] buffOthers buffType=" + lg.buff.buffType + " 不归本 lane"; return false; }
                }
                else { why = "logic[" + li + "] chosenAbility=" + lg.chosenAbility + " 不归本 lane"; return false; }
                steps.Add(st);
            }
            return steps.Count == 2;
        }

        // ── 运行期投影（只读 CardDef/CardDatabase/truth；索引/36 格/条件/伤害/治疗/法力/召唤/buff/静态 trait 逐行逐格）────────────────
        static string AtomHealBuffRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomHealBuffFactEntry e)
        {
            if (card == null || tc == null || e == null || tc.abilities == null) return "内部事实/truth 为空";
            // ① 卡级：卡种/目标旗/静态 trait 投影
            if (card.CardType != 20 || card.IsUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与事实表 20/tactic 不一致";
            if (card.Targeted != 0) return "runtime Targeted=" + card.Targeted + "≠0";
            if (!card.CardTraitsKnown || card.CardTraits == null) return "runtime cardTraits 未知";
            int expTraitCount = tc.cardTraits != null ? tc.cardTraits.Length : 0;
            if (card.CardTraits.Count != expTraitCount) return "runtime cardTraits 条数=" + card.CardTraits.Count + "≠truth " + expTraitCount;
            for (int i = 0; i < expTraitCount; i++)
            {
                var tt = tc.cardTraits[i]; var rt = card.CardTraits[i];
                if (tt == null || rt == null) return "runtime cardTraits[" + i + "] 空项";
                if (!string.Equals(tt.name ?? "", rt.Name ?? "", StringComparison.OrdinalIgnoreCase)) return "runtime cardTraits[" + i + "] name=" + (rt.Name ?? "null") + "≠truth " + (tt.name ?? "null");
                if (rt.Value != tt._traitValue) return "runtime cardTraits[" + i + "] value=" + rt.Value + "≠truth " + tt._traitValue;
            }
            // ② TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)（运行期 Ta/Fm/Mult 哨兵不读）
            var all = card.TriggerAbilityIndices;
            if (all == null) return "runtime TriggerAbilityIndices 未知（旧表）";
            var expIdx = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0 == null || ab0.logic == null) return "truth abilities[" + ai + "] 结构异常";
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    if (lg0 == null) return "truth abilities[" + ai + "].logic[" + li + "] 为 null";
                    expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (all.Length != expIdx.Count) return "runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
            for (int i = 0; i < expIdx.Count; i++)
            {
                var ar = all[i];
                if (ar == null) return "runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "runtime TriggerAbilityIndices[" + i + "]=" + sig + "≠truth " + expIdx[i];
            }
            // ③ TriggerAbilityRowsOf(0) = truth 全部 trigger0 行
            var rows = card.TriggerAbilityRowsOf(0);
            var expRows = new List<string>(4);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != 0) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (rows == null || rows.Length != expRows.Count) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "runtime TriggerAbilityRowsOf(0)[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(0)[" + i + "]=" + rsig + "≠truth " + expRows[i];
            }
            // ④ 36 格逐行：truth 每行都得有运行期行并逐格等于 truth（含休眠条件格）；truth 之外不得多出行
            if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
            for (int ai = 0; ai <= tc.abilities.Length; ai++)
            {
                for (int li = 0; li < 8; li++)
                {
                    bool truthHas = ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
                    var cs = card.AbilityTargetCriteriaAt(ai, li);
                    if (!truthHas) { if (cs != null) return "runtime 多出 abilityTargetCriteria(" + ai + "," + li + ")（truth 无此行）"; continue; }
                    string cw = AtomCodex145RuntimeCriteriaWhy(cs, tc.abilities[ai].logic[li].targetCriteria, ai, li);
                    if (cw != null) return cw;
                }
            }
            // ⑤ abilityBuffs：truth 每行非中性 buff 在运行期旁表恰有一行且逐格相等（含休眠残键 GOF42(0,1)）；不施加（执行只按解码的活动块走唯一原语）
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "runtime abilityBuffs 未知（旧表）";
            int eb = 0;
            var seen = new bool[buffs.Count];
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg = ab2.logic[li];
                    bool nn = lg.buff != null && !PilotTruthBuffNeutral(lg.buff);
                    if (nn) eb++;
                    int found = -1;
                    for (int k = 0; k < buffs.Count; k++) { var b = buffs[k]; if (b != null && b.Ab == ai && b.Lg == li) { found = k; break; } }
                    if (!nn) { if (found >= 0) return "runtime abilityBuffs 多出 (" + ai + "," + li + ")（truth 该行 buff 中性）"; continue; }
                    if (found < 0) return "runtime abilityBuffs 缺 truth(" + ai + "," + li + ")";
                    string bw = AtomSingleAddTraitRuntimeDormantBuffWhy(buffs[found], ai, li, lg.buff);
                    if (bw != null) return "v21 " + bw;
                    seen[found] = true;
                }
            }
            if (buffs.Count != eb) return "runtime abilityBuffs 行数=" + buffs.Count + "≠truth 非中性 buff " + eb;
            for (int k = 0; k < seen.Length; k++) if (!seen[k]) return "runtime abilityBuffs[" + k + "] 无对应 truth 行";
            // ⑥ damage/heal/mana/summon 整卡逐行投影（休眠载荷只入闸/投影，⛔ 不施放）
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
            if (card.AbilityManaBuffSole() != null) return "runtime abilityMana 有行（本波全部 truth 行 mana 缺省）";
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg = ab2.logic[li];
                    var d = lg.damage;
                    int emin = d != null ? d.minDamage : 0, emax = d != null ? d.maxDamage : 0, etype = d != null ? d.damageType : 0, evo = d != null ? d.valueOptions : 0;
                    var rd = card.AbilityDamageAt(ai, li);
                    if (rd == null || rd.Ab != ai || rd.Lg != li || rd.Min != emin || rd.Max != emax || rd.Type != etype || rd.ValueOptions != evo) return "runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致";
                    // 运行期 abilityHeal 列只落 chosenAbility==20 且 heal 非零的行（gen_cards_engine.ability_heal_of）；ca30 的 heal 残键（SAU54 lg1）运行期不落行 ⇒ 该处必须为空。
                    bool healExpected = lg.chosenAbility == 20 && lg.heal != null && !PilotTruthHealNeutral(lg.heal);
                    var rh = card.AbilityHealAt(ai, li);
                    if (!healExpected) { if (rh != null) return "runtime abilityHeal(" + ai + "," + li + ") 非空（truth 该行非 ca20 治疗读点或 heal 缺席）"; }
                    else
                    {
                        if (rh == null || rh.Ab != ai || rh.Lg != li || rh.Min != lg.heal.minValue || rh.Max != lg.heal.maxValue || rh.ValueOptions != lg.heal.valueOptions)
                            return "runtime abilityHeal(" + ai + "," + li + ") 与 truth heal 投影不一致";
                    }
                    if (card.AbilityManaBuffAt(ai, li) != null) return "runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                    string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lg.summon, ai, li);
                    if (sw != null) return "v21 " + sw;
                }
            }
            // ⑦ 闸列/隐藏条件
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知";
            string cw2 = AtomCodex145RuntimeConditionsWhy(card, tc);
            if (cw2 != null) return "v21 " + cw2;
            return null;
        }

        /// <summary>v21 编译：事实快筛 → live truth 整卡 canon/卡级事实逐字 → 活动行严格解码 → 运行期投影。任一不符整卡拒认并记一次 Drift（同卡同因去重）；零计数零状态零 RNG。</summary>
        static bool TryCompileAtomHealBuffPlan(CardDef card, out AtomHealBuffPlan plan)
        {
            plan = null;
            var entry = card != null ? AtomHealBuffFactOf(card.Id) : null;
            if (entry == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { AtomHealBuffNoteDrift(card.Id, "live truth 缺失"); return false; }
            if (!AtomHealBuffWholeTruthMatches(tc, entry)) { AtomHealBuffNoteDrift(card.Id, "truth 整卡 canon/卡级事实漂移"); return false; }
            List<AtomHealBuffRowPlan> steps; string why;
            if (!AtomHealBuffDecodeRows(tc, entry, out steps, out why) || steps == null || steps.Count != 2) { AtomHealBuffNoteDrift(card.Id, "truth 活动行解码失败：" + (why ?? "?")); return false; }
            string rwhy = AtomHealBuffRuntimeProjectionWhy(card, tc, entry);
            if (rwhy != null) { AtomHealBuffNoteDrift(card.Id, rwhy); return false; }
            plan = new AtomHealBuffPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name ?? entry.Name, Lane = AtomLaneHealBuff, Steps = steps, Fact = entry, Truth = tc,
            };
            return true;
        }

        // ── 执行（唯一原语：RuleCore.HealUnit / ScbApplyAddStats / TsbApplyAddStats / TbApplyTrait；目标解算唯一契约 ResolveUnitTargets）────────
        static bool TryExecuteStructuredAtomHealBuffTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            if (!AtomHealBuffIsFactCard(card)) return false;   // 非事实卡：静默 false 零计数零编译
            AtomHealBuffPlan plan;
            if (!TryCompileAtomHealBuffPlan(card, out plan) || plan == null || plan.Lane != AtomLaneHealBuff) return false;   // 漂移：已记 Drift，零计数零状态零 RNG
            // Synapse 守卫（与 v4/v6/v7 同口径，计数与施加之前）：旧 RepeatTacticOnAdjacent 只认 ResolveOps；四卡 targeted=0 自然出牌 chosen=null 不触发本闸。
            if (chosen != null && chosen.Has(KeywordTable.Synapse))
            {
                ctx.Log("原子引擎[" + AtomHealBuffName + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                return false;
            }
            int n = plan.Steps.Count;
            // ① 先按 truth 行序把所有 unit-target 行的收件人表解齐（共享契约 ResolveUnitTargets；三值判不了 ⇒ 整卡不进执行体零计数零状态）
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                UnitState acting = null;
                if (st.NeedsCasterHero)
                {
                    // ta120：原版 GetTargets 取 GetHero(actingCard.isPlayer)；战术正文 actingCard=打出的战术牌(isPlayer=施放方) ⇒ 施放方督军。
                    // 合同 [T4] 要显式 ActingCard：传施放方督军的 UnitState（其座位=owner），契约返回同一督军单例。
                    acting = WarlordOfSide(ctx, owner);
                    if (acting == null)
                    {
                        ctx.Log("原子引擎[" + AtomHealBuffName + "]·" + plan.CardId + "·step" + i + "：ta120 需显式 ActingCard=施放方督军，但 owner=" + owner + " 无督军 UnitState ⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                        return false;
                    }
                }
                var req = new UnitTargetRequest
                {
                    Ctx = ctx, CasterSeat = owner, ThisCard = null, ActingCard = acting, Chosen = chosen,
                    CriteriaRow = st.Logic != null ? st.Logic.targetCriteria : null,
                    Role = st.Kind == AtomHealBuffKindHeal ? TargetPayloadRole.Heal : TargetPayloadRole.Buff,
                    CommitRandom = true,
                };
                UnitTargetResolution res = ResolveUnitTargets(req);
                if (res == null || (res.Status != TargetStatus.Ok && res.Status != TargetStatus.Empty))
                {
                    ctx.Log("原子引擎[" + AtomHealBuffName + "]·" + plan.CardId + "·step" + i + "：ResolveUnitTargets 状态=" + (res == null ? "null" : res.Status.ToString()) + "（" + (res == null ? "?" : ((res.Error ?? "") + " " + (res.Detail ?? ""))) + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                var list = new List<UnitState>(res.Status == TargetStatus.Ok && res.Ordered != null ? res.Ordered.Count : 0);
                if (res.Status == TargetStatus.Ok && res.Ordered != null) for (int k = 0; k < res.Ordered.Count; k++) list.Add(res.Ordered[k]);
                resolved[i] = list;
            }
            // ② 目标表全确定后才记账并按 truth 行序逐行施加
            _atomHealBuffRuns++;
            string sourceName = string.IsNullOrEmpty(card.Name) ? plan.CardId : card.Name;
            string byRoot = "原子引擎[" + AtomHealBuffName + "]·" + plan.CardId + "·tactic";
            // 每次施放一个新来源令牌（与 v7 同口径：仅作 TsbApplyAddStats 的 Src 标签 → 同源护甲合并判定；不新造到期器/存储）。
            string castToken = "atomv21:" + plan.CardId + "#" + (++_atomHealBuffCastSeq);
            int totalHits = 0;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                var targets = resolved[i] ?? new List<UnitState>();
                _atomHealBuffSteps++;
                string by = byRoot + "·step" + i;
                int stepHits = 0;
                if (st.Kind == AtomHealBuffKindHeal)
                {
                    int declared = 0, stepActual = 0;
                    for (int k = 0; k < targets.Count; k++)
                    {
                        var t = targets[k];
                        if (t == null) continue;
                        _atomHealBuffHealCalls++;
                        int before = t.Health;
                        int actual = HealUnit(ctx, t, st.Amount, false);
                        declared += st.Amount;
                        stepActual += actual;
                        if (actual > 0) { _atomHealBuffHealActual += actual; stepHits++; }
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca20 doHeal 固定 " + st.Amount + "（" + st.TargetShape + "）⇒ HealUnit 声明 " + st.Amount + " 实际治疗=" + actual + "（Health " + before + "/" + t.MaxHealth + "→" + t.Health + "/" + t.MaxHealth + (t.IsRemnant ? "（残骸）" : "") + "）");
                    }
                    ctx.Log(by + "：ca20 doHeal 固定治疗 " + st.Amount + " · " + st.TargetShape + " · ca20 只读 healCriteria（vo0 固定不掷骰）⇒ 目标 " + targets.Count + " 个 · 成功回血 " + stepHits + " · 声明总量 " + declared + " · 实际治疗=" + stepActual + "（休眠残键只入闸/投影、⛔不施放）；计数[" + AtomHealBuffCountersText() + "]");
                }
                else if (st.Kind == AtomHealBuffKindAddStats)
                {
                    bool timed = st.Expiry != AtomHbExpiryPermanent;
                    string expiryLabel = st.Expiry == AtomHbExpiryEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (st.Expiry == AtomHbExpiryPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                    for (int k = 0; k < targets.Count; k++)
                    {
                        var t = targets[k];
                        if (t == null) continue;
                        int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                        int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                        bool ok = timed ? TsbApplyAddStats(ctx, t, st.TimedRow, owner, castToken, by) : ScbApplyAddStats(ctx, t, st.StatRow, 1, by);
                        int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                        if (ok) { _atomHealBuffStatHits++; stepHits++; }
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 buffOthers " + expiryLabel + " addStats melee+" + st.Melee + " ranged+" + st.Ranged + " armour+" + st.Armour + " health+" + st.Health + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/无可变属性等）") + " atk " + atk0 + "→" + t.Attack + " rng " + rng0 + "→" + t.RangedAttack + " arm " + arm0 + "→" + t.Armor + " hp " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (timed ? " TempBuffs " + tb0 + "→" + tb1 + " src=" + castToken : " 永久无 TempBuff") + "（唯一原语 " + (timed ? "TsbApplyAddStats" : "ScbApplyAddStats") + "）");
                    }
                    ctx.Log(by + "：ca30 buffOthers " + expiryLabel + " addStats（" + st.TargetShape + " · 固定值 fold=1 · 休眠残键只入闸/投影、⛔不施放）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + AtomHealBuffCountersText() + "]");
                }
                else if (st.Kind == AtomHealBuffKindAddTrait)
                {
                    string keyword = TbTraitKeyOfNumber(st.TraitNumber) ?? "?";
                    int writeVal = TbInternalValue(st.TraitValue);
                    int timingBits = TbTimingBits(st.Expiry);
                    bool timed = st.Expiry != TbPerm;
                    string expiryLabel = st.Expiry == TbUntilEndOfTurn ? "untilEndOfTurn(本回合末撤)" : (st.Expiry == TbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "永久");
                    for (int k = 0; k < targets.Count; k++)
                    {
                        var t = targets[k];
                        if (t == null) continue;
                        int kv0 = t.KwValue(keyword), tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                        bool ok = TbApplyTrait(ctx, t, st.TraitRow, owner, sourceName, by);
                        int kv1 = t.KwValue(keyword), tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                        if (ok) { _atomHealBuffTraitHits++; stepHits++; }
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca30 buffOthers addTrait(3) " + keyword + "(" + st.TraitNumber + ") traitValue=" + st.TraitValue + "（写入层数 " + writeVal + "）" + expiryLabel + " ⇒ " + (ok ? "已施加" : "未施加（已死/残骸/拒收等）") + " KwValue " + kv0 + "→" + kv1 + (timed ? " 限时TempBuff " + tb0 + "→" + tb1 + " timingBits=" + timingBits : " 永久无 TempBuff") + "（唯一原语 TbApplyTrait）");
                    }
                    ctx.Log(by + "：ca30 buffOthers " + expiryLabel + " addTrait(3) " + keyword + "(" + st.TraitNumber + ") traitValue=" + st.TraitValue + "（写入层数 " + writeVal + " · " + st.TargetShape + " · 休眠属性残键只入闸/投影、⛔不施加）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + AtomHealBuffCountersText() + "]");
                }
                else return false;   // 编译期已封闭；到不了
                totalHits += stepHits;
            }
            fired = totalHits;
            _atomHealBuffHits += totalHits;
            if (totalHits == 0) _atomHealBuffDeclined++;
            ctx.Log("原子引擎[" + AtomHealBuffName + "]·" + plan.CardId + "·tactic：v21 治疗+增益整卡结算完成 " + n + " 步（fired=" + fired + " " + AtomHealBuffCountersText() + "）；计数[" + AtomHealBuffCountersText() + "]");
            return true;
        }

        // ── 只读 ForTest（仅供断言/诊断；⛔ 生产侧别调）──────────────────────────────────────────────
        /// <summary>只读审计快照（DATA 断言用；不参与执行）。</summary>
        public sealed class AtomHealBuffSnapshot
        {
            public string CardId, Name, Lane;
            public int CardType, Keyword, Targeted, MaxTargets, HasActiveAbility, HasAlternativeAbility;
            public string TraitsCanon;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
            public string[] StepKinds, StepTargetShapes;
            public int[] StepCa, StepAmount, StepMelee, StepRanged, StepArmour, StepHealth, StepTraits, StepTraitValues, StepExpiry, StepDormantHeal, StepDormantBuffArmour, StepDormantBuffTrait;
        }

        static AtomHealBuffSnapshot AtomHealBuffSnapshotOf(AtomHealBuffPlan p)
        {
            var e = p.Fact; int n = p.Steps.Count;
            var s = new AtomHealBuffSnapshot
            {
                CardId = p.CardId, Name = p.Name, Lane = p.Lane, CardType = e.CardType, Keyword = e.Keyword, Targeted = e.Targeted, MaxTargets = e.MaxTargets,
                HasActiveAbility = e.HasActiveAbility, HasAlternativeAbility = e.HasAlternativeAbility, TraitsCanon = e.TraitsCanon,
                AbilityCanons = e.AbilityCanons, LogicCanons = e.LogicCanons,
                StepKinds = new string[n], StepTargetShapes = new string[n], StepCa = new int[n], StepAmount = new int[n],
                StepMelee = new int[n], StepRanged = new int[n], StepArmour = new int[n], StepHealth = new int[n],
                StepTraits = new int[n], StepTraitValues = new int[n], StepExpiry = new int[n],
                StepDormantHeal = new int[n], StepDormantBuffArmour = new int[n], StepDormantBuffTrait = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.StepKinds[i] = st.Kind; s.StepTargetShapes[i] = st.TargetShape; s.StepCa[i] = st.Ca; s.StepAmount[i] = st.Amount;
                s.StepMelee[i] = st.Melee; s.StepRanged[i] = st.Ranged; s.StepArmour[i] = st.Armour; s.StepHealth[i] = st.Health;
                s.StepTraits[i] = st.TraitNumber; s.StepTraitValues[i] = st.TraitValue; s.StepExpiry[i] = st.Expiry;
                s.StepDormantHeal[i] = st.DormantHealAmount; s.StepDormantBuffArmour[i] = st.DormantBuffArmour; s.StepDormantBuffTrait[i] = st.DormantBuffTrait;
            }
            return s;
        }

        /// <summary>v21 只读自检门：是否命中 tactic_body_heal_and_buff lane（事实卡 + truth 整卡 canon/行解码 + 运行期投影全符）。</summary>
        public static bool StructuredAtomOwnsHealBuffTacticForTest(CardDef card)
        {
            AtomHealBuffPlan plan;
            return TryCompileAtomHealBuffPlan(card, out plan) && plan != null && plan.Lane == AtomLaneHealBuff;
        }

        /// <summary>v21 只读审计快照：仅当卡命中 tactic_body_heal_and_buff lane 返回 1 条，否则空数组（⛔ 不含旧 v1–v20 lane）。</summary>
        public static AtomHealBuffSnapshot[] StructuredAtomHealBuffSnapshotForTest(CardDef card)
        {
            AtomHealBuffPlan p;
            if (!TryCompileAtomHealBuffPlan(card, out p) || p == null || p.Lane != AtomLaneHealBuff) return new AtomHealBuffSnapshot[0];
            return new[] { AtomHealBuffSnapshotOf(p) };
        }
    }
}
