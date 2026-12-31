// StructuredAbility_AtomEngine_V19.cs — 会话501 · 原子引擎 v19：独立 lane `control_stun_targeted`（family control_atoms · Stun 扩认领）
//
// ── 范围（只收整卡可闭合的 clean/param 候选；本波现算只有 2 卡 2 行，均 Rally·trigger0·ca130·ta30 点定）──────────────────
//   · GSC21 Clamavus（可见 Genestealers 部队 · 5费 4/3/5/0 · 静态 talent(845)+rally(10) · targeted=1 · maxTargets=1）
//       abilities[0] trigger46 Talent → ca100 createCardInHand summon=[Vox-Hacker e9952f50921d2844a94d39ce883430f4]：归既有 structured_talentgrant_wave1，本 lane 只锁整卡 canon，不执行；
//       abilities[1] trigger0 ThisCardPlayed（卡面 Rally；关键词入口 "rally"）：
//         logic[0] ca130 stun · targetCriteria = { targetsAffected=30 target · enemyUnits=1 · includeHero=1 · includeMinions=1 · includeRemnants=1 · traitsFilter=100(stun) · excludeTrait=1 · maxTargets=1 }；无 buff/damage/heal/summon/mana 残键。
//   · SAU17 Psychomancer（可见 Sautekh 部队 · 4费 4/3/5/0 · 静态 rally(10)+remnant(1050) · targeted=1 · maxTargets=1）
//       abilities[0] trigger0 ThisCardPlayed（Rally）：
//         logic[0] ca130 stun · targetCriteria = { targetsAffected=30 · enemyUnits=1 · includeMinions=1 · traitsFilter=100(stun) · excludeTrait=1 · conditionsFilter=220 · excludeCondition=1 · maxTargets=1 }
//           + buff{ buffType=3 addTrait · trait=100(stun) · traitValue=0 }。该 buff 是 ca130 不读的休眠残键：只入闸/运行期投影，⛔ 不另走 AddEffect 施加（眩晕由 ca130→CardScript.Stun 唯一路径挂上）。
//   不认卡号做执行；`_atomCtlStunFacts` 只是两卡的整卡机读 canon 事实表（wf_rulecard.py show 原样登记），执行体对两卡同一套。
//   ⛔ 本波 Destroy / Recall 无可闭合整卡 clean/param 候选（clean/param 行全落在未闭合的混族卡上），故本 lane 不含二者、不写半成品原子；见 REPORT.md 分诊表。
//
// ── 原版证据（本轮实读 d:/2/tools/decomp_full Ghidra 伪 C；可读 C# 仅作对照）────────────────────────────────────────────
//   【入口】从手牌打出单位：RuleCore.PlayCardCore:4221 `FireTriggerOnBoard(ctx, unit, KeywordTable.Rally, chosen)`（chosen=玩家点定）。
//     · RawCardScript__OnCardPlayedWithTarget.c:20-43：thisCard==cardPlayed；raw.targeted(+0x268)!=0 且 targetCard==null ⇒ 不进 trigger0；否则 TriggerAbilities(trigger=0, thisCard=cardPlayed, targetCard=chosen)。
//     · RawCardScript__TriggerAbilities.c:200-232 → CardAbility__CanTriggerAbility → RawCardScript__TriggerAbility.c:28-104：AbilityData(thisCard=actingCard=打出的单位, targetCard=chosen)；randomAbilityChoice==0 ⇒ 按 ability.logic 原序逐行 PlayAbility。
//     · GSC21 的 ab0 trigger46 Talent 不在 trigger0 扫描内；SAU17 仅 ab0。两卡本行均无 ability 级 acting/target/board/multiCount 闸、triggerValue=0、priority=0、abilityContext=0（truth canon 逐字锁定）。
//   【ca130 读什么】Ghidra AbilityLogic__PlayAbility.c:642-657（iVar8==0x82）：只遍历本行 possibleTargets（param_1+0x78）逐目标 BattleManager__AddStun(bm, target, priority, logic+0x74 checkIfCasterInPlay, abilityData+0x10 thisCard, block)；不读 buff/damage/heal/mana/chance/multiplier，无 GetRandomInt。
//     ⇒ SAU17 truth 的 buff{buffType3,trait100} 不被 ca130 走 AddEffect（休眠）；眩晕 trait 只由 AddStun→ResolveAction case0x11→CardScript.Stun 的 AddTraitSilently(100) 挂上（唯一路径）。truth 行内 damage/heal 等全缺省；GSC21 无 buff。
//   【ta30 目标池】Ghidra AbilityLogic__GetTargets.c:192-206：iVar6==0x1e(30)（或0xdc=220）：targetCard!=null 才把它加进 pooled 列表，随后 goto LAB_180818474 直接返回该列表（bVar16=true）—— 不走后续任何逐候选筛选/maxTargets 裁剪。targetCard==null ⇒ 空表。无随机。
//     ⇒ 结算层 possibleTargets = [chosen] 原样、不按阵营/卡种/残骸/trait/cond 再筛；本行 truth 里那批额外格（enemyUnits/includeHero/includeMinions/includeRemnants/traitsFilter/excludeTrait/conditionsFilter/excludeCondition/maxTargets）与 SAU17 的条件行不参与 GetTargets ta30 的结算筛选（仍逐格入闸/投影）。
//   【谁能被打出时点选】RawCardScript__IsValidTarget（可读 C# RawCardScript.cs:2167-2207，与 Ghidra 同构；RawCardScript__GetValidTargets.c / GetTargetsMeetingCriteria.c）：GetValidTargets 遍历 manager.unitsInPlay 逐个 IsValidTarget；BattleManager AI 可用动作枚举（可读 BattleManager.cs:21367 `raw.GetValidTargets(this, cardScript1)`）与 IsThereValidUnitTarget（:23999）同口。
//     IsValidTarget 逐闸：cardTargetCriteria(+0x280)!=null → targetCard.IsInPlay()（cardState∈{2,15,3,17}，不含 waitingToDie5）→ targetCard.isCurrentlyWarded 且异侧 ⇒ 拒 → targetCard.isCurrentlyCamouflaged 且本卡是 Tactic 且异侧 ⇒ 拒（本 lane 两卡均 Minion unit，此闸不适用）→ targetCard.HasCurrentTrait(stealth) 且异侧 ⇒ 拒 → FilterMethods.CheckIfMeetsCriteria(thisCard, targetCard, targetCard, cardTargetCriteria)（36 格）。
//     ⇒ 原版「这张卡打出时能点谁」只由卡级 cardTargetCriteria 决定，不是 ability.logic.targetCriteria。两卡 cards_engine.json `cardTargetCriteriaSet`（生成器取自原始 SO cardTargetCriteria）：targetsAffected=10、enemyUnits=1、friendlyUnits=0、includeHero=1、includeMinions=1、includeRemnants=0、其余筛选/裁剪全 0、playerTurn=-1；两卡均无 role="cardtarget" 的 unitConditions 行。
//       ⇒ 合法点选面 = 敌方督军 + 敌方非残骸部队（且在 Play 四档内、非异侧 ward/wardWb、非异侧 stealth）。SAU17 逻辑行 includeHero=0 不阻止点选敌方督军；GSC21 逻辑行 includeRemnants=1 不使残骸可选（原版自然动作不可能带非法 targetCard 进 PlayAbility）。
//     ⇒ 本 lane 在执行原语前用同一份卡级投影 `card.CardTargetCriteria` 复现 IsValidTarget（InPlay + 异侧 ward + 异侧 stealth + TargetCriteriaEval.Matches(卡级, thisCard=carrier)），判不了 ⇒ 不施放、declined。它是**出牌点选资格层**，不是把逻辑行的 36 格套到 ta30 上。
//   【ca130 资格/例外/时限】G `CardScript__Stun.c:42-132`（既有 Control 头注已逐句实读；规则卡锚点 CardScript__Stun.c 已登记）：① raw.IsUnit（Minion或Hero；残骸仍是 unit 卡种）② cardState∈{2,15,3,17} ③ HasCurrentTrait(250 unstunnable) ⇒ 免疫返回0 ④ AddTraitSilently(100)（同id已在⇒不叠层直接return，但继续走完并返回真）⑤ 清 +0x55 stunnedAtStartOfTurn、清 canAct/canAttack/CancelAttack、DisplayStatusAnim(100)、RemoveActiveEffects(4,100)，返回1。
//     · 已眩晕：CtlStunOne 走 reapply 支：不叠层（层数仍 1/keyword 仅一条），EmitStatusApplied(reapply:true)+GetsStun 广播再发，返回 true ⇒ 本 lane applied 计 1。
//     · 不查 invulnerable / shield / armour / 阵营：无敌、护盾、带甲单位照晕，血量/护盾/其它关键词不变（ca130 无伤害）。
//     · 不在 Play 四档（已死不占槽 / waitingToDie 将死 / 离场）⇒ IsUnitInPlay=false 返回 false；非 unit/hero 卡种（tactic/whisper 等）不在 unitsInPlay 面。
//     · 时限：不是永久。G `CardScript__OnTurnStart.c:119-122`：受害者自己一方回合开始且仍带 stun ⇒ +0x55=1（不摘）；`CardScript__OnTurnEnd.c:124-129`：该回合末 +0x55 且仍有 stun ⇒ RemoveTrait(100)+RemoveActiveEffect(100)+清位。引擎唯一原语 CtlStunOne + 既有 BeginTurn/EndTurn 到期链（会话477/482 已核），本 lane 不建第二套到期器/存储。
//     · 玩家点选规则里「已眩晕/将死」是否排除？看的是卡级 cardTargetCriteria（traitsFilter=0、无 role=cardtarget 条件）⇒ 原版仍可点选已眩晕敌人；将死(waitingToDie)不满足 IsInPlay ⇒ 不可点。SAU17 逻辑行的 traitsFilter=100 excludeTrait=1 / conditionsFilter=220 excludeCondition=1 在结算 ta30 里不被读取（仍锁进 truth canon 与运行期投影，供审计/未来 UI 层）。
//   【死亡/召回】本 lane 只有 ca130 Stun：无伤害、无 deathType、无 CleanupDeaths、无回手/回库调用。
//   【复用唯一原语】真正施加只调既有 `CtlStunOne(ctx, target, by, source)`（StructuredAbility_Control.cs，B477 Editor 绿）。本文件不复制 CardScript.Stun 的施加逻辑、不另建 stun 存储、不改 Control 表/计数/Rally97/v2/v5/v15。
//
// ── 计数（全独立，⛔ 不读写旧 `_atomKit` / v14 EC / v15 Heal / v16 EcMulti / v17 Summon / Control / Rally97 / TalentGrant 计数）──
//   _atomCtlStunRuns：认领并进入执行体次数（每次命中事实卡+rally+编译通过即 +1，含 chosen=null/不合格/免疫）
//   _atomCtlStunCalls：调 CtlStunOne 次数（仅点选资格通过的目标；每个 chosen 至多 1 次）
//   _atomCtlStunApplied：CtlStunOne 返回 true 次数（首次眩晕 / 已晕重施加返回真 / 无敌护盾照晕 均计；unstunnable 免疫不计）
//   _atomCtlStunDeclined：一次执行结束 applied==0 的次数
//   _atomCtlStunDriftRejects：事实卡运行期投影漂移导致整卡拒认的次数（每次编译失败 +1；同卡同因警告只出一次）
//   0 RNG / 0 新游戏状态 / 0 新存储。只读 ForTest：StructuredAtomOwnsControlStunForTest / StructuredAtomControlStunSnapshotForTest /
//   StructuredAtomControlStunRunsForTest / CallsForTest / AppliedForTest / DeclinedForTest / DriftRejectsForTest / ResetStructuredAtomControlStunForTest。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomLaneControlStun = "control_stun_targeted";
        internal const string AtomCtlStunKeyRally = "rally";
        internal const int AtomCtlStunCaNumber = 130;

        sealed class AtomCtlStunRowSpec
        {
            public int Ca, Ta, EnemyUnits, FriendlyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            public int TraitsFilter, ExcludeTrait, MaxTargets, ConditionsFilter, ExcludeCondition;
        }

        sealed class AtomCtlStunFactEntry
        {
            public string CardId, Name, Keyword;
            public int CardType, Targeted, Trigger, AbilityIndex, LogicIndex, AbilityContext;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
            public string OwnedLogicCanon;
            // 本行 truth targetCriteria 逐格期望（全为原值；未列字段必须 0）
            public int Ca, Ta, EnemyUnits, FriendlyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            public int TraitsFilter, ExcludeTrait, MaxTargets, ConditionsFilter, ExcludeCondition;
            // ca130 不读的休眠 buff（truth lg.buff + 运行期 abilityBuffs 同一份）；false = truth 必须无任何 buff 载荷
            public bool DormantStunBuff;
            public int DormantBuffType, DormantTrait, DormantTraitValue;
            // 原版卡级 cardTargetCriteria（RawCardScript +0x280 → cards_engine cardTargetCriteriaSet）：出牌点选资格
            public int PickTa, PickFriendlyUnits, PickEnemyUnits, PickIncludeHero, PickIncludeMinions, PickIncludeRemnants;
        }

        // 逐字抄自 wf_rulecard.py v0.7.1 show GSC21 / SAU17 的 GtCanonAbility/GtCanonLogic（真值 cards_truth.json md5 2e1f9bb6…）。
        static readonly AtomCtlStunFactEntry[] _atomCtlStunFacts =
        {
            new AtomCtlStunFactEntry
            {
                CardId = "GSC21", Name = "Clamavus", Keyword = AtomCtlStunKeyRally,
                CardType = 0, Targeted = 1, Trigger = 0, AbilityIndex = 1, LogicIndex = 0, AbilityContext = 0,
                AbilityCanons = new string[] { "trigger=46", null },
                LogicCanons = new[]
                {
                    new[] { "chosenAbility=100;summon=unitsToSummon=[\"e9952f50921d2844a94d39ce883430f4\"]" },
                    new[] { "chosenAbility=130;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=30;traitsFilter=100" },
                },
                OwnedLogicCanon = "chosenAbility=130;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=30;traitsFilter=100",
                Ca = 130, Ta = 30, EnemyUnits = 1, FriendlyUnits = 0, IncludeHero = 1, IncludeMinions = 1, IncludeRemnants = 1,
                TraitsFilter = 100, ExcludeTrait = 1, MaxTargets = 1, ConditionsFilter = 0, ExcludeCondition = 0,
                DormantStunBuff = false, DormantBuffType = 0, DormantTrait = 0, DormantTraitValue = 0,
                PickTa = 10, PickFriendlyUnits = 0, PickEnemyUnits = 1, PickIncludeHero = 1, PickIncludeMinions = 1, PickIncludeRemnants = 0,
            },
            new AtomCtlStunFactEntry
            {
                CardId = "SAU17", Name = "Psychomancer", Keyword = AtomCtlStunKeyRally,
                CardType = 0, Targeted = 1, Trigger = 0, AbilityIndex = 0, LogicIndex = 0, AbilityContext = 0,
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[] { "buff=buffType=3;trait=100;chosenAbility=130;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;excludeTrait=1;includeMinions=1;maxTargets=1;targetsAffected=30;traitsFilter=100" },
                },
                OwnedLogicCanon = "buff=buffType=3;trait=100;chosenAbility=130;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;excludeTrait=1;includeMinions=1;maxTargets=1;targetsAffected=30;traitsFilter=100",
                Ca = 130, Ta = 30, EnemyUnits = 1, FriendlyUnits = 0, IncludeHero = 0, IncludeMinions = 1, IncludeRemnants = 0,
                TraitsFilter = 100, ExcludeTrait = 1, MaxTargets = 1, ConditionsFilter = 220, ExcludeCondition = 1,
                DormantStunBuff = true, DormantBuffType = 3, DormantTrait = 100, DormantTraitValue = 0,
                PickTa = 10, PickFriendlyUnits = 0, PickEnemyUnits = 1, PickIncludeHero = 1, PickIncludeMinions = 1, PickIncludeRemnants = 0,
            },
        };

        /// <summary>v19 只读审计快照（仅供断言/诊断，不参与执行）。</summary>
        public sealed class AtomCtlStunSnapshot
        {
            public string CardId, Name, Lane, Atom, Keyword, OwnedLogicCanon;
            public int TriggerNumber, CardType, AbilityIndex, LogicIndex, AbilityContext, Ca, Ta;
            public int EnemyUnits, FriendlyUnits, IncludeHero, IncludeMinions, IncludeRemnants, TraitsFilter, ExcludeTrait, MaxTargets, ConditionsFilter, ExcludeCondition;
            public int DormantBuffType, DormantTrait, DormantTraitValue;
            public int PickTargetsAffected, PickFriendlyUnits, PickEnemyUnits, PickIncludeHero, PickIncludeMinions, PickIncludeRemnants;
        }

        sealed class AtomCtlStunPlan
        {
            public string CardId, Name, Keyword, Lane;
            public int TriggerNumber, AbilityIndex, LogicIndex;
            public CardAbilitiesTruth.LogicDto Logic;
            public AtomCtlStunRowSpec Spec;
            public AtomCtlStunFactEntry Fact;
        }

        static int _atomCtlStunRuns;
        static int _atomCtlStunCalls;
        static int _atomCtlStunApplied;
        static int _atomCtlStunDeclined;
        static int _atomCtlStunDriftRejects;
        static readonly HashSet<string> _atomCtlStunDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredAtomControlStunRunsForTest { get { return _atomCtlStunRuns; } }
        public static int StructuredAtomControlStunCallsForTest { get { return _atomCtlStunCalls; } }
        public static int StructuredAtomControlStunAppliedForTest { get { return _atomCtlStunApplied; } }
        public static int StructuredAtomControlStunDeclinedForTest { get { return _atomCtlStunDeclined; } }
        public static int StructuredAtomControlStunDriftRejectsForTest { get { return _atomCtlStunDriftRejects; } }
        public static void ResetStructuredAtomControlStunForTest()
        {
            _atomCtlStunRuns = 0; _atomCtlStunCalls = 0; _atomCtlStunApplied = 0; _atomCtlStunDeclined = 0; _atomCtlStunDriftRejects = 0;
            _atomCtlStunDriftNoted.Clear();
        }
        static string AtomCtlStunCountersText()
        {
            return "runs=" + _atomCtlStunRuns + " calls=" + _atomCtlStunCalls + " applied=" + _atomCtlStunApplied + " declined=" + _atomCtlStunDeclined + " drift=" + _atomCtlStunDriftRejects;
        }
        static void AtomCtlStunNoteDrift(string cardId, string why)
        {
            _atomCtlStunDriftRejects++;
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (_atomCtlStunDriftNoted.Add(key))
                UnityEngine.Debug.LogWarning("[B514ATOMCTL] 原子引擎 v19 " + AtomLaneControlStun + " 「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡拒认回落旧路（⛔ 不半执行、不掷随机、不改状态、不计 runs）。");
        }

        static AtomCtlStunFactEntry AtomCtlStunFactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomCtlStunFacts.Length; i++)
                if (string.Equals(_atomCtlStunFacts[i].CardId, id, StringComparison.Ordinal)) return _atomCtlStunFacts[i];
            return null;
        }

        /// <summary>v19 事实快筛（不编译、不计数、不记 Drift）：仅两卡事实表 × 请求关键词 rally。非本 lane 立即 null。</summary>
        static AtomCtlStunFactEntry AtomCtlStunRequestEntry(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(card.Id) || string.IsNullOrEmpty(keyword)) return null;
            if (!string.Equals(keyword, AtomCtlStunKeyRally, StringComparison.OrdinalIgnoreCase)) return null;
            return AtomCtlStunFactOf(card.Id);
        }

        // ── truth 整卡 canon + 逐格 ──────────────────────────────────────────────────────────────
        static bool AtomCtlStunTruthHasTrait(CardAbilitiesTruth.CardDto tc, int traitId)
        {
            if (tc == null || tc.cardTraits == null) return false;
            for (int i = 0; i < tc.cardTraits.Length; i++)
                if (tc.cardTraits[i] != null && tc.cardTraits[i]._trait == traitId) return true;
            return false;
        }

        static bool AtomCtlStunWholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomCtlStunFactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != entry.CardType || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != entry.Targeted) return false;
            if (!AtomCtlStunTruthHasTrait(tc, 10)) return false;           // 卡面静态 rally(10)：Rally 只是 ThisCardPlayed 的卡面写法，缺它说明卡型已漂移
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

        /// <summary>SAU17 休眠 buff：除 buffType/trait/traitValue 外其余字段必须全默认（同 PilotTruthBuffNeutral 全字段表）。</summary>
        static bool AtomCtlStunBuffOtherFieldsZero(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.untilEndOfTurn == 0
                && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0
                && b.untilNextAttack == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 0
                && b.costChange == 0 && b.costValueOptions == 0 && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0
                && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText)
                && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
        }

        /// <summary>v19 活动行解码：ca130 stun + 整行其它载荷中性 + 休眠 buff 精确匹配 + targetCriteria 逐格等于事实期望。返回 null=吻合。</summary>
        static string AtomCtlStunRowTruthWhy(CardAbilitiesTruth.LogicDto lg, AtomCtlStunFactEntry entry, out AtomCtlStunRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 130) return "chosenAbility=" + lg.chosenAbility + "≠130(stun)";
            if (lg.playersAffected != 0) return "playersAffected=" + lg.playersAffected + "≠0（ca130 不读）";
            if (lg.furtherMultiplier != 0) return "furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席（动态倍率不归本 lane）";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性（ca130 只读眩晕，不读伤害）";
            if (!PilotTruthHealNeutral(lg.heal)) return "heal 非中性";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "summon 非中性";
            if (entry.DormantStunBuff)
            {
                var b = lg.buff;
                if (b == null) return "休眠 buff 缺席（truth 应带 buffType3 trait100）";
                if (b.buffType != entry.DormantBuffType || b.trait != entry.DormantTrait || b.traitValue != entry.DormantTraitValue)
                    return "休眠 buff 内容漂移 bt=" + b.buffType + " trait=" + b.trait + " tv=" + b.traitValue;
                if (!AtomCtlStunBuffOtherFieldsZero(b)) return "休眠 buff 夹带属性/时限/旗标字段";
            }
            else if (!PilotTruthBuffNeutral(lg.buff)) return "buff 非中性（GSC21 truth 无 buff 载荷）";

            var c = lg.targetCriteria;
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != entry.Ta) return "targetsAffected=" + c.targetsAffected + "≠" + entry.Ta;
            if (c.friendlyUnits != entry.FriendlyUnits || c.enemyUnits != entry.EnemyUnits) return "friendly/enemy=" + c.friendlyUnits + "/" + c.enemyUnits + " 与期望不符";
            if (c.includeHero != entry.IncludeHero || c.includeMinions != entry.IncludeMinions || c.includeRemnants != entry.IncludeRemnants)
                return "includeHero/Minions/Remnants=" + c.includeHero + "/" + c.includeMinions + "/" + c.includeRemnants + " 与期望不符";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "夹带其它 include 旗标";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "夹带其它 exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return "夹带 army/keyword 筛选";
            if (c.traitsFilter != entry.TraitsFilter) return "traitsFilter=" + c.traitsFilter + "≠" + entry.TraitsFilter;
            if (c.excludeTrait != entry.ExcludeTrait) return "excludeTrait=" + c.excludeTrait + "≠" + entry.ExcludeTrait;
            if (c.conditionsFilter != entry.ConditionsFilter) return "conditionsFilter=" + c.conditionsFilter + "≠" + entry.ConditionsFilter;
            if (c.excludeCondition != entry.ExcludeCondition) return "excludeCondition=" + c.excludeCondition + "≠" + entry.ExcludeCondition;
            if (c.maxTargets != entry.MaxTargets) return "maxTargets=" + c.maxTargets + "≠" + entry.MaxTargets;
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "夹带数值筛选维度";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带 spellType/selectFromChooseResolution";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            spec = new AtomCtlStunRowSpec
            {
                Ca = 130, Ta = entry.Ta, EnemyUnits = entry.EnemyUnits, FriendlyUnits = entry.FriendlyUnits,
                IncludeHero = entry.IncludeHero, IncludeMinions = entry.IncludeMinions, IncludeRemnants = entry.IncludeRemnants,
                TraitsFilter = entry.TraitsFilter, ExcludeTrait = entry.ExcludeTrait, MaxTargets = entry.MaxTargets,
                ConditionsFilter = entry.ConditionsFilter, ExcludeCondition = entry.ExcludeCondition,
            };
            return null;
        }

        // ── 运行期投影（只读 CardDef/CardDatabase/truth）───────────────────────────────────────────────
        static bool AtomCtlStunStrArrEmpty(string[] a) { return a == null || a.Length == 0; }

        /// <summary>非活动行（如 GSC21 ab0 Talent 行）运行期 36 格必须全中性（playerTurn -1/0 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomCtlStunRuntimeCriteriaNeutral(CardDef.CountSetSpec s)
        {
            if (s == null) return false;
            if (!AtomCtlStunStrArrEmpty(s.FilterSpecificCardIds) || !AtomCtlStunStrArrEmpty(s.ExcludeEnchantmentIds)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == 0 && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.TraitsFilter == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0 && s.AttackFilter == 0 && s.AttackFilterOption == 0
                && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0 && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0
                && s.RarityFilter == 0 && s.RarityFilterOption == 0 && s.SpellType == 0 && s.FriendlyUnits == 0 && s.EnemyUnits == 0
                && s.IncludeHero == 0 && s.IncludeMinions == 0 && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0
                && s.IncludeRemnants == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0 && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0
                && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0 && s.ExcludeRace == 0 && s.ExcludeTrait == 0
                && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v19 本行运行期 36 格：逐格等于事实期望（ta30 + 该卡真实的筛选格；条件格在 unitConditions 另核）。</summary>
        static bool AtomCtlStunRuntimeCriteriaOwnedOk(CardDef.CountSetSpec s, AtomCtlStunFactEntry e)
        {
            if (s == null || e == null) return false;
            if (!AtomCtlStunStrArrEmpty(s.FilterSpecificCardIds) || !AtomCtlStunStrArrEmpty(s.ExcludeEnchantmentIds)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == e.Ta && s.FriendlyUnits == e.FriendlyUnits && s.EnemyUnits == e.EnemyUnits
                && s.IncludeHero == e.IncludeHero && s.IncludeMinions == e.IncludeMinions && s.IncludeRemnants == e.IncludeRemnants
                && s.TraitsFilter == e.TraitsFilter && s.ExcludeTrait == e.ExcludeTrait && s.MaxTargets == e.MaxTargets
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TargetSelectMethod == 0
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>原版卡级 cardTargetCriteria（RawCardScript.IsValidTarget 的 36 格）运行期投影：两卡同一份敌方督军+非残骸部队、不裁剪。</summary>
        static bool AtomCtlStunRuntimePickCriteriaOk(CardDef.CountSetSpec s, AtomCtlStunFactEntry e)
        {
            if (s == null || e == null) return false;
            if (!AtomCtlStunStrArrEmpty(s.FilterSpecificCardIds) || !AtomCtlStunStrArrEmpty(s.ExcludeEnchantmentIds)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == e.PickTa && s.FriendlyUnits == e.PickFriendlyUnits && s.EnemyUnits == e.PickEnemyUnits
                && s.IncludeHero == e.PickIncludeHero && s.IncludeMinions == e.PickIncludeMinions && s.IncludeRemnants == e.PickIncludeRemnants
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0 && s.ExcludeRace == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>运行期 abilityBuffs 单行 vs truth 休眠 stun buff（SAU17）：bt3/trait100/tv0，其余全 0 且非 handBuff。</summary>
        static string AtomCtlStunRuntimeDormantBuffWhy(CardDatabase.AbilityBuffSpec b, AtomCtlStunFactEntry e)
        {
            if (b == null) return "runtime abilityBuff 行为 null";
            if (b.Ab != e.AbilityIndex || b.Lg != e.LogicIndex || b.IsHandBuff) return "runtime abilityBuff 行占位/车道不符 ab=" + b.Ab + " lg=" + b.Lg + " hand=" + b.IsHandBuff;
            if (b.BuffType != e.DormantBuffType || b.Trait != e.DormantTrait || b.TraitValue != e.DormantTraitValue)
                return "runtime abilityBuff 内容漂移 bt=" + b.BuffType + " trait=" + b.Trait + " tv=" + b.TraitValue;
            if (b.NewRace != 0 || b.MeleeAttackChange != 0 || b.MeleeAttackValueOptions != 0 || b.RangeAttackChange != 0 || b.RangeAttackValueOptions != 0
                || b.ArmourChange != 0 || b.ArmourValueOptions != 0 || b.HealthChange != 0 || b.HealthValueOptions != 0
                || b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0 || b.PermanentBuff != 0 || b.DoNotStack != 0
                || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0 || b.Extrinsic != 0 || b.ExtrinsicVariable != 0
                || b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0
                || !string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0)
                return "runtime abilityBuff 夹带属性/时限/旗标字段（休眠残键只允许 bt3/trait/traitValue）";
            return null;
        }

        /// <summary>运行期 unitConditions：GSC21 必须 0 行；SAU17 必须恰 1 行 ab0/lg0/role target/cond220/ex=true（dealtKillDmg 名同原表）。</summary>
        static string AtomCtlStunRuntimeConditionsWhy(CardDef card, AtomCtlStunFactEntry e)
        {
            if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
            if (!e.DormantStunBuff)
            {
                if (card.Conditions.Count != 0) return "runtime unitConditions 行数=" + card.Conditions.Count + "≠0（GSC21 truth 无条件行）";
                CardDef.ConditionSpec extra;
                if (card.TryGetCondition(e.AbilityIndex, e.LogicIndex, "target", out extra)) return "runtime unitConditions 多出 target 行";
                return null;
            }
            if (card.Conditions.Count != 1) return "runtime unitConditions 行数=" + card.Conditions.Count + "≠1（SAU17 truth 恰一行 cond220 ex）";
            var c = card.Conditions[0];
            if (c == null) return "runtime unitConditions[0] 为空";
            if (c.Ability != e.AbilityIndex || c.Logic != e.LogicIndex) return "runtime unitConditions 行 ab/lg=" + c.Ability + "/" + c.Logic + " 与 truth 不符";
            if (!string.Equals(c.Role, "target", StringComparison.Ordinal)) return "runtime unitConditions role=" + (c.Role ?? "null") + "≠target";
            if (c.Condition != e.ConditionsFilter) return "runtime unitConditions cond=" + c.Condition + "≠" + e.ConditionsFilter;
            if (c.Exclude != (e.ExcludeCondition != 0)) return "runtime unitConditions ex=" + c.Exclude + "≠" + (e.ExcludeCondition != 0);
            if (!string.Equals(c.Name, "dealtKillDmg", StringComparison.Ordinal)) return "runtime unitConditions name=" + (c.Name ?? "null") + "≠dealtKillDmg";
            CardDef.ConditionSpec got;
            if (!card.TryGetCondition(e.AbilityIndex, e.LogicIndex, "target", out got) || got == null || got.Condition != e.ConditionsFilter || got.Exclude != (e.ExcludeCondition != 0))
                return "runtime TryGetCondition(" + e.AbilityIndex + "," + e.LogicIndex + ",target) 与 truth 不一致";
            return null;
        }

        /// <summary>v19 运行期投影闸（只读 CardDef/CardDatabase/truth）。返回 null=全符；否则 Drift 原因。</summary>
        static string AtomCtlStunRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomCtlStunFactEntry entry, AtomCtlStunRowSpec spec)
        {
            if (card == null || tc == null || entry == null || spec == null) return "v19 内部事实/规格为空";
            if (tc.abilities == null || entry.AbilityIndex < 0 || entry.AbilityIndex >= tc.abilities.Length || tc.abilities[entry.AbilityIndex] == null) return "v19 事实表 AbilityIndex 越界";
            if (card.CardType != entry.CardType || card.IsUnit != (entry.CardType == 0)) return "v19 runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与事实表 " + entry.CardType + " 不一致";
            if (card.Targeted != entry.Targeted) return "v19 runtime Targeted=" + card.Targeted + " 与事实表 targeted=" + entry.Targeted + " 不一致";
            // ① TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
            var all = card.TriggerAbilityIndices;
            if (all == null) return "v19 runtime TriggerAbilityIndices 未知（旧表）";
            var expIdx = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0 == null || ab0.logic == null) return "v19 truth abilities[" + ai + "] 结构异常";
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    if (lg0 == null) return "v19 truth abilities[" + ai + "].logic[" + li + "] 为 null";
                    expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (all.Length != expIdx.Count) return "v19 runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
            for (int i = 0; i < expIdx.Count; i++)
            {
                var ar = all[i];
                if (ar == null) return "v19 runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "v19 runtime TriggerAbilityIndices[" + i + "]=" + sig + " 与 truth " + expIdx[i] + " 不一致";
            }
            // ② TriggerAbilityRowsOf(0) = truth 全部 trigger0 行（GSC21 只 ab1；SAU17 ab0）；不读普通卡运行期 row.Ta/Fm（恒 -1 的已知口径）
            var rows = card.TriggerAbilityRowsOf(entry.Trigger);
            var expRows = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != entry.Trigger) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (rows == null || rows.Length != expRows.Count) return "v19 runtime TriggerAbilityRowsOf(" + entry.Trigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "v19 runtime TriggerAbilityRowsOf(" + entry.Trigger + ")[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "v19 runtime TriggerAbilityRowsOf(" + entry.Trigger + ")[" + i + "]=" + rsig + " 与 truth " + expRows[i] + " 不一致";
            }
            // ③ 36 格逐行：truth 每一行都必须有运行期行；活动行=事实逐格，其余行（GSC21 ab0）必须中性；truth 之外不得多出行
            if (!card.AbilityTargetCriteriaVersioned) return "v19 runtime abilityTargetCriteria 未知（旧表）";
            for (int ai = 0; ai <= tc.abilities.Length; ai++)
            {
                for (int li = 0; li < 4; li++)
                {
                    bool truthHas = ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
                    var cs = card.AbilityTargetCriteriaAt(ai, li);
                    if (!truthHas) { if (cs != null) return "v19 runtime 多出 abilityTargetCriteria(" + ai + "," + li + ")（truth 无此行）"; continue; }
                    if (cs == null) return "v19 runtime abilityTargetCriteria(" + ai + "," + li + ") 缺失/未知";
                    bool owned = ai == entry.AbilityIndex && li == entry.LogicIndex;
                    if (owned) { if (!AtomCtlStunRuntimeCriteriaOwnedOk(cs, entry)) return "v19 runtime AbilityTargetCriteriaAt(" + ai + "," + li + ") 与 truth 行" + li + " 36 格期望不一致"; }
                    else if (!AtomCtlStunRuntimeCriteriaNeutral(cs)) return "v19 runtime 非活动行 AbilityTargetCriteriaAt(" + ai + "," + li + ") 非中性";
                }
            }
            // ④ abilityBuffs：GSC21 必须空表；SAU17 必须恰一行且等于 truth 休眠 buff（⛔ 不施加，只入闸/投影）
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "v19 runtime abilityBuffs 未知（旧表）";
            int eb = entry.DormantStunBuff ? 1 : 0;
            if (buffs.Count != eb) return "v19 runtime abilityBuffs 行数=" + buffs.Count + "≠" + eb + "（truth " + (entry.DormantStunBuff ? "一行休眠 stun buff" : "无 buff 载荷") + "）";
            if (eb == 1)
            {
                string bw = AtomCtlStunRuntimeDormantBuffWhy(buffs[0], entry);
                if (bw != null) return "v19 " + bw;
            }
            // ⑤ damage/heal/mana/summon：整卡全部 truth 行逐行投影（本 lane 两卡这些载荷全中性/缺席；只入闸/投影，⛔ 不施放）
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v19 runtime 载荷列未知（旧表）";
            if (card.AbilityManaBuffSole() != null) return "v19 runtime abilityMana 有行（truth 无能量载荷）";
            if (card.AbilityHealSole() != null) return "v19 runtime abilityHeal 有行（truth 无治疗载荷）";
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg = ab2.logic[li];
                    var d = card.AbilityDamageAt(ai, li);
                    int emin = lg.damage != null ? lg.damage.minDamage : 0, emax = lg.damage != null ? lg.damage.maxDamage : 0, etype = lg.damage != null ? lg.damage.damageType : 0, evo = lg.damage != null ? lg.damage.valueOptions : 0;
                    if (d == null || d.Ab != ai || d.Lg != li || d.Min != emin || d.Max != emax || d.Type != etype || d.ValueOptions != evo) return "v19 runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致（ca130 不读伤害；只入闸）";
                    if (card.AbilityHealAt(ai, li) != null) return "v19 runtime abilityHeal(" + ai + "," + li + ") 非空（truth 无治疗载荷）";
                    if (card.AbilityManaBuffAt(ai, li) != null) return "v19 runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                    string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lg.summon, ai, li);
                    if (sw != null) return "v19 " + sw;
                }
            }
            // ⑥ 闸列/隐藏条件：两卡无 ability acting/level criteria 行
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v19 runtime abilityActingCriteria 非空/未知";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v19 runtime abilityLevelCriteria 非空/未知";
            string cw = AtomCtlStunRuntimeConditionsWhy(card, entry);
            if (cw != null) return "v19 " + cw;
            // ⑦ 卡级点选资格投影（RawCardScript.cardTargetCriteria +0x280）：必须存在且等于事实期望（执行前点选资格闸读同一对象）
            if (!card.CardTargetCriteriaVersioned || card.CardTargetCriteria == null) return "v19 runtime cardTargetCriteria 未知（旧表）";
            if (!AtomCtlStunRuntimePickCriteriaOk(card.CardTargetCriteria, entry)) return "v19 runtime cardTargetCriteriaSet 与事实表点选资格投影不一致";
            return null;
        }

        /// <summary>v19 编译：事实快筛 → truth 整卡 canon 逐字 → ability 头/本行逐格 → 运行期投影。truth/canon 不符静默 false 零计数零 Drift；仅运行期投影不符记一次 Drift。</summary>
        static bool TryCompileAtomCtlStunPlan(CardDef card, string keyword, out AtomCtlStunPlan plan)
        {
            plan = null;
            var entry = AtomCtlStunRequestEntry(card, keyword);
            if (entry == null) return false;                                   // 非事实卡/非 rally：静默 false
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            if (!AtomCtlStunWholeTruthMatches(tc, entry)) return false;        // truth 漂移：静默 false（零 Drift）
            if (entry.AbilityIndex < 0 || entry.AbilityIndex >= tc.abilities.Length) return false;
            var ab = tc.abilities[entry.AbilityIndex];
            if (ab == null) return false;
            if (ab.trigger != entry.Trigger || ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0 || ab.abilityContext != entry.AbilityContext) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || entry.LogicIndex < 0 || entry.LogicIndex >= lgs.Length || lgs[entry.LogicIndex] == null) return false;
            AtomCtlStunRowSpec spec;
            if (AtomCtlStunRowTruthWhy(lgs[entry.LogicIndex], entry, out spec) != null || spec == null) return false;
            string rwhy = AtomCtlStunRuntimeProjectionWhy(card, tc, entry, spec);
            if (rwhy != null) { AtomCtlStunNoteDrift(card.Id, rwhy); return false; }
            plan = new AtomCtlStunPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Keyword = entry.Keyword, Lane = AtomLaneControlStun,
                TriggerNumber = entry.Trigger, AbilityIndex = entry.AbilityIndex, LogicIndex = entry.LogicIndex,
                Logic = lgs[entry.LogicIndex], Spec = spec, Fact = entry,
            };
            return true;
        }

        // ── 执行（唯一施加原语 CtlStunOne；唯一目标=chosen）──────────────────────────────────────────
        /// <summary>
        /// 出牌点选资格（原版 RawCardScript.IsValidTarget 的等价物，读卡级 cardTargetCriteria）：targetCard.IsInPlay → 异侧 ward 拒 → 异侧 stealth 拒
        /// （camouflaged 闸只对 Tactic 生效，本 lane 两卡 cardType=0 恒不适用）→ TargetCriteriaEval.Matches(卡级 36 格, thisCard=carrier)。
        /// 判不了/不过 ⇒ 不施放（不猜）。这是动作能否成立的那道原版闸；结算层 ta30 仍是 [chosen] 不另筛。
        /// </summary>
        static bool AtomCtlStunPickEligible(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, out string why)
        {
            why = null;
            if (chosen == null) { why = "chosen=null（无点定目标：原版 targetCard null 时 ta30 空池，Rally 点定卡不进 trigger0）"; return false; }
            if (carrier == null || carrier.Card == null) { why = "载体缺失"; return false; }
            if (!IsUnitInPlay(ctx, chosen)) { why = "目标不在场（原版 IsValidTarget 首闸 !targetCard.IsInPlay()：Play 四档之外含已死/将死 waitingToDie）"; return false; }
            int tOwner, tSlot;
            if (!FindUnit(ctx, chosen, out tOwner, out tSlot)) { why = "目标棋盘席位未知"; return false; }
            bool opposite = tOwner != owner;
            if (opposite && IsCurrentlyWarded(chosen)) { why = "异侧 ward/wardWb（原版 IsValidTarget isCurrentlyWarded 闸拒）"; return false; }
            // 原版：targetCard.isCurrentlyCamouflaged && thisCard.cardType == Tactic && 异侧 ⇒ 拒；两卡 cardType=0 Minion，此闸不适用。
            if (opposite && chosen.Has(KeywordTable.Stealth)) { why = "异侧 stealth（原版 IsValidTarget HasCurrentTrait(stealth) 闸拒）"; return false; }
            var pick = carrier.Card.CardTargetCriteria;
            if (pick == null) { why = "卡级 cardTargetCriteria 缺席（编译期已拒，这里防御）"; return false; }
            string gap;
            bool? ok = TargetCriteriaEval.Matches(ctx, owner, pick, chosen, null, carrier, chosen, out gap, actingCard: carrier);
            if (ok == null) { why = "卡级 cardTargetCriteria 判不了（" + (gap ?? "?") + "）"; return false; }
            if (!ok.Value) { why = "不过卡级 cardTargetCriteria（原版 IsValidTarget 末闸 CheckIfMeetsCriteria：仅敌方督军+非残骸部队等）"; return false; }
            return true;
        }

        /// <summary>v19 关键词执行体（关键词入口前缀独立分支；非本 lane 立即 false 零计数零状态）。返回 true=已认领；fired=成功眩晕目标数（0/1）。</summary>
        static bool TryExecuteStructuredAtomCtlStunKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (AtomCtlStunRequestEntry(carrier.Card, keyword) == null) return false;
            AtomCtlStunPlan plan;
            if (!TryCompileAtomCtlStunPlan(carrier.Card, keyword, out plan) || plan == null || plan.Lane != AtomLaneControlStun) return false;   // 漂移：编译已记一次 Drift，整卡零计数零状态
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) return false;
            _atomCtlStunRuns++;
            string by = "原子引擎[" + AtomStunName + "]·" + plan.CardId + "·" + plan.Keyword;
            string source = string.IsNullOrEmpty(carrier.Name) ? plan.CardId : carrier.Name;
            string why;
            bool eligible = AtomCtlStunPickEligible(ctx, owner, carrier, chosen, out why);
            int applied = 0;
            if (eligible)
            {
                _atomCtlStunCalls++;
                bool already = chosen.Has(KeywordTable.Stun);             // 仅日志读状态；施加/重施加返回真全由 CtlStunOne 决定
                bool okStun = CtlStunOne(ctx, chosen, by, source);
                if (okStun) { applied = 1; _atomCtlStunApplied++; }
                ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca130 Stun（" + plan.Lane + " · ta30 点定 chosen；truth 额外筛选与休眠 buff 仅入闸/投影、⛔不另施放）⇒ 唯一原语 CtlStunOne " + (okStun ? "返回真：" : "返回假（非单位/不在场/unstunnable 等）未施加：") + (chosen.Name ?? "?") + (already ? "（已眩晕：不叠层、重播广播）" : "") + "；原子计数[" + AtomCtlStunCountersText() + "]");
            }
            else
            {
                ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca130 Stun（" + plan.Lane + " · ta30 点定 chosen）点选资格不过 ⇒ 不调用 CtlStunOne、不施加：" + why + "；原子计数[" + AtomCtlStunCountersText() + "]");
            }
            fired = applied;
            if (applied == 0) _atomCtlStunDeclined++;
            ctx.Log("原子引擎[" + AtomStunName + "]·" + plan.CardId + "·" + plan.Keyword + "：v19 点定眩晕结算完成 1 步（fired=" + fired + " " + AtomCtlStunCountersText() + "）；计数[" + AtomCtlStunCountersText() + "]");
            return true;
        }

        // ── 只读 ForTest（仅供断言/诊断；⛔ 生产侧别调）──────────────────────────────────────────────
        /// <summary>v19 只读自检门：是否命中 control_stun_targeted lane（事实卡 × rally + truth canon + 运行期投影全符）。</summary>
        public static bool StructuredAtomOwnsControlStunForTest(CardDef card)
        {
            AtomCtlStunPlan plan;
            return TryCompileAtomCtlStunPlan(card, AtomCtlStunKeyRally, out plan) && plan != null && plan.Lane == AtomLaneControlStun;
        }

        /// <summary>v19 只读审计快照：仅当卡命中 control_stun_targeted lane 返回 1 条，否则空数组（⛔ 不含旧 v1–v17 lane）。</summary>
        public static AtomCtlStunSnapshot[] StructuredAtomControlStunSnapshotForTest(CardDef card)
        {
            AtomCtlStunPlan p;
            if (!TryCompileAtomCtlStunPlan(card, AtomCtlStunKeyRally, out p) || p == null || p.Lane != AtomLaneControlStun) return new AtomCtlStunSnapshot[0];
            var e = p.Fact; var s = p.Spec; var pick = card.CardTargetCriteria;
            return new[]
            {
                new AtomCtlStunSnapshot
                {
                    CardId = p.CardId, Name = p.Name, Lane = p.Lane, Atom = AtomStunName, Keyword = p.Keyword, OwnedLogicCanon = e.OwnedLogicCanon,
                    TriggerNumber = p.TriggerNumber, CardType = e.CardType, AbilityIndex = p.AbilityIndex, LogicIndex = p.LogicIndex, AbilityContext = e.AbilityContext, Ca = s.Ca, Ta = s.Ta,
                    EnemyUnits = s.EnemyUnits, FriendlyUnits = s.FriendlyUnits, IncludeHero = s.IncludeHero, IncludeMinions = s.IncludeMinions, IncludeRemnants = s.IncludeRemnants,
                    TraitsFilter = s.TraitsFilter, ExcludeTrait = s.ExcludeTrait, MaxTargets = s.MaxTargets, ConditionsFilter = s.ConditionsFilter, ExcludeCondition = s.ExcludeCondition,
                    DormantBuffType = e.DormantStunBuff ? e.DormantBuffType : 0, DormantTrait = e.DormantStunBuff ? e.DormantTrait : 0, DormantTraitValue = e.DormantStunBuff ? e.DormantTraitValue : 0,
                    PickTargetsAffected = pick != null ? pick.TargetsAffected : -999, PickFriendlyUnits = pick != null ? pick.FriendlyUnits : -999, PickEnemyUnits = pick != null ? pick.EnemyUnits : -999,
                    PickIncludeHero = pick != null ? pick.IncludeHero : -999, PickIncludeMinions = pick != null ? pick.IncludeMinions : -999, PickIncludeRemnants = pick != null ? pick.IncludeRemnants : -999,
                },
            };
        }
    }
}
