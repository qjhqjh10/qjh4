// StructuredAbility_AtomEngine_V20.cs — 会话502 · 原子引擎 v20：独立 lane `codex145_unit_atoms`（W3 · trigger145 Codex 单位整卡首波）
//
// ── 范围（只收「旧引擎已经真发 Codex 事件、无需新触发源」且整卡 normal abilities 可闭合的单位）──────────────────────────────
//   · UM3  Firstborn（可见 Ultramarines 部队 · 2费 1/2/2/0 · codex1000）
//       abilities[0] trigger145 → logic[0] ca40 buffSelf · ta20 self · buff{bt1 melee+1 range+1 health+1} 永久。
//       休键：同 logic 的 damage{1,1,type0,vo0}、criteria 里 enemyUnits/includeHero/includeMinions/includeRemnants/maxTargets1/cond220+ex1 —— ca40 只读 buffEffect，全部只入闸/投影，⛔ 不造成伤害、不按 criteria 选敌。
//   · UM26 Epistolary Librarian（可见 Ultramarines 部队 · 7费 8/5/8/0 · codex1000）
//       abilities[0] trigger145：
//         logic[0] ca0 drawCard · playersAffected=10(Self) · 无 criteria → 己方抽 1 张（唯一原语 RuleCore.Draw）。
//         logic[1] ca30 buffOthers · ta120 friendlyHero · buff{bt3 trait80 shield,tv0} 永久 → 己方督军 +shield（唯一原语 TbApplyTrait）；playersAffected=10 对 ca30 休眠只入闸/投影。
//   · UM29 Captain Sicarius（可见 Ultramarines 部队 · 9费 10/7/10/0 · talent845 + codex1000）
//       abilities[0] trigger46 Talent → ca100 summon=[Greatest Deeds]：归既有 structured_talentgrant_wave1，本 lane 只锁整卡 canon，不执行；
//       abilities[1] trigger145：
//         logic[0] ca20 doHeal · ta20 self · heal{5,5,vo0} → 自身治 5（HealUnit）。休眠 buff{bt3 trait980 untilPlayerTurnStart} 与 summon=[0544…] 是 ca20 不读残键，只入闸/投影。
//         logic[1] ca40 buffSelf · ta20 self · buff{bt3 trait980 vanguard, untilPlayerTurnStart=1} → 自身获得 vanguard 直到施放者下个回合开始（TbApplyTrait 既有限时到期）。休眠 summon=[0544…] 只入闸/投影。
//   · UM68 Primaris Techmarine（可见 Ultramarines 部队 · 3费 4/3/4/0 · codex1000）
//       abilities[0] trigger145：
//         logic[0] ca30 buffOthers · ta10 friendlyUnits+includeMinions keywordFilter=10 Vehicle · buff{bt1 armour+1} 永久 → 每个己方 Vehicle 部队（含残基默认 0，不含督军/敌方）Armour+1（ScbApplyAddStats）。
//         logic[1] ca20 doHeal · 同一目标形状 · heal{2,2} → 每个己方 Vehicle 部队治 2（HealUnit）；休眠 buff{bt1 armour+1} 是 ca20 不读残键，只入闸/投影（⛔ 不二次加甲）。
//   · UM87 Roboute Guilliman（可见 Ultramarines 英雄 · 2费 2/2/30/0 · talent845 + codex1000）
//       abilities[0] trigger46 Talent → ca100 summon=[Author of the Codex]：归既有 TalentGrant，本 lane 只锁 canon；
//       abilities[1] trigger145 → logic[0] ca20 doHeal · ta20 self · heal{1,1} → 自身治 1（HealUnit）。休眠 summon=[4066…] 只入闸/投影。
//       activeAbility（ctx=active，台账独立 active 行）不归本 lane、不执行、不改动；本 lane 只响应关键词 "codex" 触发的 trigger145 normal 行。
//   · UM96 Chapter Champion（可见 Ultramarines 部队 · 4费 3/2/5/1 · codex1000 + oath1275）
//       abilities[0] trigger145 → logic[0] ca40 buffSelf · ta20 self · buff{bt1 melee+2} 永久 → 自身 Attack+2（ScbApplyAddStats）。
//       卡有 activeAbility（ctx=active 两行，台账独立 active 行）同 UM87：不归本 lane、不抢、不执行。
//   ⛔ 不入本波（见 TRIAGE_CODEX145.tsv）：UM15（row1 gated maxTargets/cond40）、UM20（gated 手牌减费+能量残键）、5 张战术自身 trigger145（UM37/Master Tactician/UM86/UM84/UM85）、UM64（多 ability 75/320/410）与 UM17/UM82 等已实现行。
//
// ── 入口（零 RuleCore/Pilot 热改；沿用 v15–v19 独立前缀事实快筛）──────────────────────────────────────────────────────────
//   CheckCodex（既有）→ FireTriggerAt(kw="codex")：早闸与 structuredPilotOwned 的 OR 链已含 StructuredAtomHandlesKeyword；
//   → ExecuteStructuredPilotKeyword（旧 owner 先问，全部未命中）→ TryExecuteStructuredAtomKeyword。
//   本 lane 只在这两个函数最前各插一段事实快筛分支（AtomEngine.cs 纯插入）；旧 `_atomTriggerBindings` 6 条不动、codex 仍 -1、通用 v1–v19 分派/Step/Plan 零改。
//   carrier=己方在场带 codex 的单位；keyword="codex"；chosen 不经本 lane 选靶（原版 Codex 的 TriggerCodex target 缺省自身；本波全部行 ta20/ta10/ta120 自行派生收件人，不读 chosen）。
//
// ── 原版证据（d:/2/tools/decomp_full Ghidra 第一权威；可读 C# 仅作对照；详见 REPORT.md §3 新锚点建议）──────────────────────────
//   · 入口：A020 `CheckIfCodexTriggered.c:30-37`（manaLeft==0 且 shouldCheckCost 时付费牌 CurrentCost≥1）；A022/A024/A025 `ResolveTriggerPlayerCodex.c:184-185/285-509`（刚付费牌自身先发，再扫同方在场带 codex 者）。
//   · ca40 buffSelf：G `AbilityLogic__PlayAbility.c:1310-1376`（case 0x28）/ clean `AbilityLogic.cs:649-707`：以 buffEffect 建实例，targetCard=thisCard、enchantingCard=thisCard、originalIsPlayer=thisCard.isPlayer，只 AddEffect(thisCard,…)；不遍历 possibleTargets、不读 damage/summon/heal/mana/criteria。⇒ UM3/UM96/UM29 row1 只施加 buff。
//   · ca20 doHeal：A004 `PlayAbility.c:1262-1306` / clean `AbilityLogic.cs:903-956`：只读 healCriteria min/max/valueOptions 经 GetValueFromCriteria 一次算值；possibleTargets.Count>1 → HealMultipleCharacters，否则首目标 HealOneCharacter；不读 buff/summon/damage。⇒ UM29 row0 仅治5、UM68 row1 仅治2、UM87 仅治1。
//   · ca30 buffOthers：A053 `PlayAbility.c:1183-1221` / clean `AbilityLogic.cs:895-903`：遍历可能目标逐个新建 buffEffect 实例 → AdjustCardEffect → AddEffect(target,…)；不读 heal/damage/summon/mana/playersAffected。⇒ UM26 row1 仅给己方督军 shield；UM68 row0 仅给己方 Vehicle 部队 +1 甲。
//   · ca0 drawCard：G `PlayAbility.c:1439-1454`：pa∈{0,10} 对 thisCard.isPlayer 侧 AddDrawCard(count=local_178)；local_178=multiplier.ta==any→1，再 ×furtherMultiplier（缺省不乘）。UM26 row0 pa=10、fm=0 → 己方抽1。唯一原语 RuleCore.Draw（疲劳/手牌上限/广播/Pending 同一实现）。
//   · 目标：A017 ta120 → GetHero(thisCard.isPlayer)；A029/A030 ta10 → GetUnitsInPlayList + FilterMethods.CheckIfMeetsCriteria（friendly+includeMinions+keywordFilter Vehicle）；ta20 → [thisCard]。本 lane 全部 unit-target 行走 P1 共享契约 `RuleCore.ResolveUnitTargets`（r26 新规）。
//   · buffType3 限时：A147/A067 等既有证据 + 既有 `TbApplyTrait`（StructuredAbility_TraitBuff.cs）唯一原语：PTS=timingBits 0x02 + TempBuff{IsKeyword,Owner=TargetOwner=施放者,UntilMyNextTurn=true}，施放者下回合 Begin 既有到期链摘除；本文件不建第二套到期器/存储。
//
// ── 计数（全独立；⛔ 不读写旧 `_atomKit`/v14–v19/旧 Codex145/Heal/Trait/Summon/Control 计数）──────────────────────────────
//   runs：编译通过且所有 unit-target 行经 ResolveUnitTargets 预解为 Ok/Empty 后进入执行体的次数（含 0 目标/满血/corrupt 等合法零效果）
//   steps：已执行 logic 行数（每次 run 按 truth 行序逐行 +1）
//   hits：累计成功施加次数（fired 之和）：Heal=实际回血>0 的目标数 · AddStats=ScbApplyAddStats 返回真目标数 · AddTrait=TbApplyTrait 返回真目标数 · Draw=RuleCore.Draw 实际调用次数
//   declined：一次 run 结束时 hits==0 的次数 · healCalls=HealUnit 调用次数 · healActual=HealUnit 实际回血总点数
//   statHits/traitHits/drawCalls：各原语成功/调用次数 · drift：事实卡 truth/运行期投影不符导致整卡拒认（同卡同因只记一次，直到 Reset）
//   0 RNG / 0 新游戏状态 / 0 新存储。只读 ForTest：StructuredAtomOwnsCodex145ForTest / StructuredAtomCodex145OwnsKeywordForTest / StructuredAtomCodex145SnapshotForTest / Runs/Steps/Hits/Declined/DriftRejects/HealCalls/HealActual/StatHits/TraitHits/DrawCalls + ResetStructuredAtomCodex145ForTest。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomLaneCodex145Unit = "codex145_unit_atoms";
        internal const string AtomCodex145Owner = "atom_codex145_unit_atoms";
        internal const string AtomCodex145Name = "Codex145";
        internal const string AtomCodex145Key = "codex";

        // 步骤种类（仅本 lane 内部字符串）
        const string AtomCodex145KindDraw = "Draw";
        const string AtomCodex145KindHeal = "Heal";
        const string AtomCodex145KindAddStats = "AddStats";
        const string AtomCodex145KindAddTrait = "AddTrait";

        // 本 lane 认得的封闭目标形状（执行仍由 ResolveUnitTargets 按 truth criteria 现算；这里只做事实/快照审计）
        const string AtomCodex145ShapeSelfTa20 = "ta20_self";
        const string AtomCodex145ShapeSelfBuffSelfTa20 = "ta20_self_buffSelf";
        const string AtomCodex145ShapeFriendlyVehicleMinionsTa10 = "ta10_friendly_vehicle_minions";
        const string AtomCodex145ShapeFriendlyHeroTa120 = "ta120_friendly_hero";
        const string AtomCodex145ShapeDrawSelfPa10 = "draw_self_pa10";

        /// <summary>本 lane 一行执行步骤（编译产物；只读视图，不写回 truth/CardDef）。</summary>
        sealed class AtomCodex145RowPlan
        {
            public int AbilityIndex, LogicIndex, Ca, PlayersAffected;
            public string Kind;              // Draw / Heal / AddStats / AddTrait
            public string TargetShape;
            public int Amount;               // Heal: 固定治疗量；Draw: 1；其它 0
            public int Melee, Ranged, Armour, Health;
            public int TraitNumber, TraitValue, Expiry;
            public CardAbilitiesTruth.LogicDto Logic;
            public bool NeedsUnitTargets;
            /// <summary>AddStats 交给既有 ScbApplyAddStats 的只读视图（其它步骤 null）。</summary>
            public StructuredStatCostBuffRow StatRow;
            /// <summary>AddTrait 交给既有 TbApplyTrait 的只读视图（其它步骤 null）。</summary>
            public StructuredTraitBuffRow TraitRow;
        }

        sealed class AtomCodex145Plan
        {
            public string CardId, Name, Lane, Keyword;
            public int TriggerNumber, OwnedAbilityIndex, OwnedLogicStart, OwnedLogicCount;
            public List<AtomCodex145RowPlan> Steps;
            public AtomCodex145FactEntry Fact;
            public CardAbilitiesTruth.CardDto Truth;
        }

        /// <summary>整卡机读 canon 事实表：逐字抄自 wf_rulecard.py v0.7.1 show 的 GtCanonAbility/GtCanonLogic（truth 全 `abilities[]`，含兄弟 ability 行）＋卡级 truth 标量/静态 trait。</summary>
        sealed class AtomCodex145FactEntry
        {
            public string CardId, Name;
            public int CardType, Keyword, Targeted, MaxTargets, HasActiveAbility, HasAlternativeAbility;
            public string TraitsCanon;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
            public int OwnedAbilityIndex, OwnedLogicStart, OwnedLogicCount;
        }

        static readonly AtomCodex145FactEntry[] _atomCodex145Facts =
        {
            new AtomCodex145FactEntry
            {
                CardId = "UM3", Name = "Firstborn",
                CardType = 0, Keyword = 5, Targeted = 0, MaxTargets = 1, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "codex:1000:0",
                AbilityCanons = new string[] { "trigger=145" },
                LogicCanons = new[]
                {
                    new[] { "buff=buffType=1;healthChange=1;meleeAttackChange=1;rangeAttackChange=1;chosenAbility=40;damage=maxDamage=1;minDamage=1;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=20" },
                },
                OwnedAbilityIndex = 0, OwnedLogicStart = 0, OwnedLogicCount = 1,
            },
            new AtomCodex145FactEntry
            {
                CardId = "UM26", Name = "Epistolary Librarian",
                CardType = 0, Keyword = 5, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "codex:1000:0",
                AbilityCanons = new string[] { "trigger=145" },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "playersAffected=10",
                        "buff=buffType=3;trait=80;chosenAbility=30;playersAffected=10;targetCriteria=targetsAffected=120",
                    },
                },
                OwnedAbilityIndex = 0, OwnedLogicStart = 0, OwnedLogicCount = 2,
            },
            new AtomCodex145FactEntry
            {
                CardId = "UM29", Name = "Captain Sicarius",
                CardType = 0, Keyword = 5, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "talent:845:0|codex:1000:0",
                AbilityCanons = new string[] { "trigger=46", "trigger=145" },
                LogicCanons = new[]
                {
                    new[] { "chosenAbility=100;summon=unitsToSummon=[\"0544047df88d2ba4cad9c17ff080c0eb\"]" },
                    new[]
                    {
                        "buff=buffType=3;trait=980;untilPlayerTurnStart=1;chosenAbility=20;heal=maxValue=5;minValue=5;summon=unitsToSummon=[\"0544047df88d2ba4cad9c17ff080c0eb\"];targetCriteria=targetsAffected=20",
                        "buff=buffType=3;trait=980;untilPlayerTurnStart=1;chosenAbility=40;summon=unitsToSummon=[\"0544047df88d2ba4cad9c17ff080c0eb\"];targetCriteria=targetsAffected=20",
                    },
                },
                OwnedAbilityIndex = 1, OwnedLogicStart = 0, OwnedLogicCount = 2,
            },
            new AtomCodex145FactEntry
            {
                CardId = "UM68", Name = "Primaris Techmarine",
                CardType = 0, Keyword = 5, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "codex:1000:0",
                AbilityCanons = new string[] { "trigger=145" },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=armourChange=1;buffType=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=10",
                        "buff=armourChange=1;buffType=1;chosenAbility=20;heal=maxValue=2;minValue=2;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=10",
                    },
                },
                OwnedAbilityIndex = 0, OwnedLogicStart = 0, OwnedLogicCount = 2,
            },
            new AtomCodex145FactEntry
            {
                CardId = "UM87", Name = "Roboute Guilliman",
                CardType = 10, Keyword = 0, Targeted = 0, MaxTargets = 0, HasActiveAbility = 0, HasAlternativeAbility = 0,
                TraitsCanon = "talent:845:0|codex:1000:0",
                AbilityCanons = new string[] { "trigger=46", "trigger=145" },
                LogicCanons = new[]
                {
                    new[] { "chosenAbility=100;summon=unitsToSummon=[\"40667e346ae58a84dbda1033dff70ccb\"]" },
                    new[] { "chosenAbility=20;heal=maxValue=1;minValue=1;summon=unitsToSummon=[\"40667e346ae58a84dbda1033dff70ccb\"];targetCriteria=targetsAffected=20" },
                },
                OwnedAbilityIndex = 1, OwnedLogicStart = 0, OwnedLogicCount = 1,
            },
            new AtomCodex145FactEntry
            {
                CardId = "UM96", Name = "Chapter Champion",
                CardType = 0, Keyword = 5, Targeted = 0, MaxTargets = 0, HasActiveAbility = 1, HasAlternativeAbility = 0,
                TraitsCanon = "codex:1000:0|oath:1275:2",
                AbilityCanons = new string[] { "trigger=145" },
                LogicCanons = new[]
                {
                    new[] { "buff=buffType=1;meleeAttackChange=2;chosenAbility=40;targetCriteria=targetsAffected=20" },
                },
                OwnedAbilityIndex = 0, OwnedLogicStart = 0, OwnedLogicCount = 1,
            },
        };

        static int _atomCodex145Runs;
        static int _atomCodex145Steps;
        static int _atomCodex145Hits;
        static int _atomCodex145Declined;
        static int _atomCodex145DriftRejects;
        static int _atomCodex145HealCalls;
        static int _atomCodex145HealActual;
        static int _atomCodex145StatHits;
        static int _atomCodex145TraitHits;
        static int _atomCodex145DrawCalls;
        static readonly HashSet<string> _atomCodex145DriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredAtomCodex145RunsForTest { get { return _atomCodex145Runs; } }
        public static int StructuredAtomCodex145StepsForTest { get { return _atomCodex145Steps; } }
        public static int StructuredAtomCodex145HitsForTest { get { return _atomCodex145Hits; } }
        public static int StructuredAtomCodex145DeclinedForTest { get { return _atomCodex145Declined; } }
        public static int StructuredAtomCodex145DriftRejectsForTest { get { return _atomCodex145DriftRejects; } }
        public static int StructuredAtomCodex145HealCallsForTest { get { return _atomCodex145HealCalls; } }
        public static int StructuredAtomCodex145HealActualForTest { get { return _atomCodex145HealActual; } }
        public static int StructuredAtomCodex145StatHitsForTest { get { return _atomCodex145StatHits; } }
        public static int StructuredAtomCodex145TraitHitsForTest { get { return _atomCodex145TraitHits; } }
        public static int StructuredAtomCodex145DrawCallsForTest { get { return _atomCodex145DrawCalls; } }
        public static void ResetStructuredAtomCodex145ForTest()
        {
            _atomCodex145Runs = 0; _atomCodex145Steps = 0; _atomCodex145Hits = 0; _atomCodex145Declined = 0; _atomCodex145DriftRejects = 0;
            _atomCodex145HealCalls = 0; _atomCodex145HealActual = 0; _atomCodex145StatHits = 0; _atomCodex145TraitHits = 0; _atomCodex145DrawCalls = 0;
            _atomCodex145DriftNoted.Clear();
        }
        static string AtomCodex145CountersText()
        {
            return "runs=" + _atomCodex145Runs + " steps=" + _atomCodex145Steps + " hits=" + _atomCodex145Hits + " declined=" + _atomCodex145Declined + " drift=" + _atomCodex145DriftRejects
                + " healCalls=" + _atomCodex145HealCalls + " healActual=" + _atomCodex145HealActual + " statHits=" + _atomCodex145StatHits + " traitHits=" + _atomCodex145TraitHits + " drawCalls=" + _atomCodex145DrawCalls;
        }
        /// <summary>整卡拒认记账：同卡同因只记一次 Drift（重复编译失败不重复累加），并只出一次 Warning。</summary>
        static void AtomCodex145NoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_atomCodex145DriftNoted.Add(key)) return;
            _atomCodex145DriftRejects++;
            UnityEngine.Debug.LogWarning("[B516ATOMCODEX] 原子引擎 v20 " + AtomLaneCodex145Unit + " 「" + (cardId ?? "?") + "」拒认（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps、不掷随机、不改状态）。");
        }

        static AtomCodex145FactEntry AtomCodex145FactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomCodex145Facts.Length; i++)
                if (string.Equals(_atomCodex145Facts[i].CardId, id, StringComparison.Ordinal)) return _atomCodex145Facts[i];
            return null;
        }

        /// <summary>v20 事实快筛（不编译、不计数、不记 Drift）：仅六卡事实表 × 请求关键词 codex。非本 lane 立即 null。</summary>
        static AtomCodex145FactEntry AtomCodex145RequestEntry(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(card.Id) || string.IsNullOrEmpty(keyword)) return null;
            if (!string.Equals(keyword, AtomCodex145Key, StringComparison.OrdinalIgnoreCase)) return null;
            return AtomCodex145FactOf(card.Id);
        }

        // ── truth 整卡 canon + 逐格 ──────────────────────────────────────────────────────────────
        static string AtomCodex145TruthTraitsCanon(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null || tc.cardTraits == null || tc.cardTraits.Length == 0) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < tc.cardTraits.Length; i++)
            {
                var t = tc.cardTraits[i];
                if (t == null) return "<null>";
                if (i > 0) sb.Append('|');
                sb.Append(t.name ?? "").Append(':').Append(t._trait).Append(':').Append(t._traitValue);
            }
            return sb.ToString();
        }

        static bool AtomCodex145WholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomCodex145FactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != entry.CardType || tc.keyword != entry.Keyword || tc.targeted != entry.Targeted || tc.maxTargets != entry.MaxTargets) return false;
            if (tc.hasActiveAbility != entry.HasActiveAbility || tc.hasAlternativeAbility != entry.HasAlternativeAbility) return false;
            if (!string.Equals(AtomCodex145TruthTraitsCanon(tc), entry.TraitsCanon, StringComparison.Ordinal)) return false;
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

        static bool AtomCodex145BuffOtherFieldsZero(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.newRace == 0
                && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText)
                && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
        }

        static bool AtomCodex145IntArrEmpty(string[] a) { return a == null || a.Length == 0; }

        /// <summary>AddStats(bt1) 解码：固定 vo0 正增量、永久、无旗标/附魔/文本。返回 null=吻合。</summary>
        static string AtomCodex145DecodeAddStats(CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health)
        {
            melee = ranged = armour = health = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1";
            if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt1 夹带旗标/文本/附魔";
            if (b.trait != 0 || b.traitValue != 0) return "bt1 夹带 trait";
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "bt1 非永久（限时档不归本波）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt1 动态取值选项≠0";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt1 夹带 cost/random";
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange;
            if (melee < 0 || ranged < 0 || armour < 0 || health < 0) return "bt1 负增量不归本波";
            if (melee == 0 && ranged == 0 && armour == 0 && health == 0) return "bt1 全零增量";
            return null;
        }

        /// <summary>AddTrait(bt3) 解码：只认 trait80 shield 永久 或 trait980 vanguard untilPlayerTurnStart；无属性增量/其它旗标。</summary>
        static string AtomCodex145DecodeAddTrait(CardAbilitiesTruth.BuffDto b, out int traitNumber, out int traitValue, out int expiry)
        {
            traitNumber = traitValue = expiry = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3";
            if (!AtomCodex145BuffOtherFieldsZero(b)) return "bt3 夹带永久/叠加/文本/附魔旗标";
            if (b.newRace != 0 || b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0) return "bt3 夹带属性增量（本波只认纯存在词）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "bt3 动态属性选项≠0";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "bt3 夹带 cost/random";
            if (b.untilEndOfTurn != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "bt3 时限组合不归本波";
            traitNumber = b.trait; traitValue = b.traitValue;
            if (traitValue != 0) return "traitValue=" + traitValue + "≠0";
            if (traitNumber == 80)
            {
                if (b.untilPlayerTurnStart != 0) return "trait80 shield 应为永久";
                expiry = TbPerm; return null;
            }
            if (traitNumber == 980)
            {
                if (b.untilPlayerTurnStart != 1) return "trait980 vanguard 应为 untilPlayerTurnStart=1";
                expiry = TbUntilPlayerTurnStart; return null;
            }
            return "trait=" + traitNumber + " 不在本波白名单(80/980)";
        }

        static bool AtomCodex145CriteriaIsVehicleTa10(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return false;
            return c.targetsAffected == 10 && c.friendlyUnits == 1 && c.enemyUnits == 0 && c.includeMinions == 1 && c.includeHero == 0 && c.includeRemnants == 0
                && c.keywordFilter == 10 && c.traitsFilter == 0 && c.excludeTrait == 0 && c.conditionsFilter == 0 && c.excludeCondition == 0
                && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.includeSelf == 0 && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0
                && c.includeHeroParts == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.excludeRace == 0;
        }

        /// <summary>v20 活动行解码（只解 Owned 区段；其余兄弟行只入整卡 canon）。返回 false 时 why 给拒认原因。</summary>
        static bool AtomCodex145DecodeOwnedRows(CardAbilitiesTruth.CardDto tc, AtomCodex145FactEntry e, out List<AtomCodex145RowPlan> steps, out string why)
        {
            steps = new List<AtomCodex145RowPlan>(4); why = null;
            var ab = tc.abilities[e.OwnedAbilityIndex];
            if (ab.trigger != 145 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) { why = "activity 头 trigger/triggerValue/priority/context/random 不符"; return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) { why = "ability 级 criteria 闸非缺席"; return false; }
            var lgs = ab.logic;
            if (lgs == null || e.OwnedLogicStart < 0 || e.OwnedLogicStart + e.OwnedLogicCount > lgs.Length) { why = "Owned logic 区段越界"; return false; }
            for (int li = e.OwnedLogicStart; li < e.OwnedLogicStart + e.OwnedLogicCount; li++)
            {
                var lg = lgs[li];
                if (lg == null) { why = "logic[" + li + "] 为 null"; return false; }
                if (lg.furtherMultiplier != 0) { why = "logic[" + li + "] furtherMultiplier=" + lg.furtherMultiplier + "≠0"; return false; }
                if (lg.chanceOfHappening != 0) { why = "logic[" + li + "] chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return false; }
                if (lg.checkIfCasterInPlay != 0) { why = "logic[" + li + "] checkIfCasterInPlay≠0"; return false; }
                if (!TruthCriteriaAbsent(lg.multiplier)) { why = "logic[" + li + "] multiplier 非缺席"; return false; }
                var st = new AtomCodex145RowPlan { AbilityIndex = e.OwnedAbilityIndex, LogicIndex = li, Ca = lg.chosenAbility, PlayersAffected = lg.playersAffected, Logic = lg };
                var c = lg.targetCriteria;
                if (lg.chosenAbility == 0)
                {
                    // ca0 drawCard：只读 playersAffected（Self/Both/Enemy 对侧），张数 local_178=1（multiplier any、fm=0）；其余载荷全中性。
                    if (lg.playersAffected != 10) { why = "drawCard playersAffected=" + lg.playersAffected + "≠10 Self"; return false; }
                    if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon)) { why = "drawCard 行夹带非中性载荷"; return false; }
                    if (!TruthCriteriaAbsent(c)) { why = "drawCard 行 targetCriteria 非缺席"; return false; }
                    st.Kind = AtomCodex145KindDraw; st.Amount = 1; st.TargetShape = AtomCodex145ShapeDrawSelfPa10; st.NeedsUnitTargets = false;
                }
                else if (lg.chosenAbility == 20)
                {
                    // ca20 doHeal：只读 healCriteria；damage/handBuff/mana 必须中性；buff/summon 为 ca20 不读残键（canon 已锁原值，只投影不施放）。
                    if (!PilotTruthDamageNeutral(lg.damage)) { why = "doHeal damage 非中性"; return false; }
                    if (!PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff)) { why = "doHeal handBuff/mana 非中性"; return false; }
                    var h = lg.heal;
                    if (h == null || h.valueOptions != 0 || h.minValue <= 0 || h.minValue != h.maxValue) { why = "doHeal heal 非固定正等值"; return false; }
                    if (c == null) { why = "doHeal targetCriteria 缺席"; return false; }
                    if (c.targetsAffected == 20)
                    {
                        st.TargetShape = AtomCodex145ShapeSelfTa20;
                    }
                    else if (AtomCodex145CriteriaIsVehicleTa10(c))
                    {
                        st.TargetShape = AtomCodex145ShapeFriendlyVehicleMinionsTa10;
                    }
                    else { why = "doHeal 目标形状不归本波 ta=" + c.targetsAffected; return false; }
                    st.Kind = AtomCodex145KindHeal; st.Amount = h.minValue; st.NeedsUnitTargets = true;
                }
                else if (lg.chosenAbility == 40)
                {
                    // ca40 buffSelf：只读 buffEffect，target 恒 thisCard（ta20）；damage/summon 休眠残键由 canon 锁；heal/handBuff/mana 中性。
                    if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff)) { why = "buffSelf heal/handBuff/mana 非中性"; return false; }
                    if (c == null || c.targetsAffected != 20) { why = "buffSelf 行 targetCriteria 非 ta20"; return false; }
                    if (lg.buff == null || PilotTruthBuffNeutral(lg.buff)) { why = "buffSelf buff 缺席"; return false; }
                    st.TargetShape = AtomCodex145ShapeSelfBuffSelfTa20; st.NeedsUnitTargets = true;
                    string dw;
                    if (lg.buff.buffType == 1)
                    {
                        int m, r, a, hp;
                        dw = AtomCodex145DecodeAddStats(lg.buff, out m, out r, out a, out hp); if (dw != null) { why = "buffSelf " + dw; return false; }
                        st.Kind = AtomCodex145KindAddStats; st.Melee = m; st.Ranged = r; st.Armour = a; st.Health = hp;
                        st.StatRow = new StructuredStatCostBuffRow { CardId = e.CardId, TriggerNumber = 145, Keyword = AtomCodex145Key, Ca = 40, Pa = lg.playersAffected, Melee = m, Ranged = r, Armour = a, Health = hp, Ta = c.targetsAffected, FriendlyUnits = c.friendlyUnits, IncludeMinions = c.includeMinions, IncludeSelf = c.includeSelf, KeywordFilter = c.keywordFilter };
                    }
                    else if (lg.buff.buffType == 3)
                    {
                        int tn, tv, ex;
                        dw = AtomCodex145DecodeAddTrait(lg.buff, out tn, out tv, out ex); if (dw != null) { why = "buffSelf " + dw; return false; }
                        st.Kind = AtomCodex145KindAddTrait; st.TraitNumber = tn; st.TraitValue = tv; st.Expiry = ex;
                        st.TraitRow = new StructuredTraitBuffRow { CardId = e.CardId, Name = e.Name, Tactic = false, Keyword = AtomCodex145Key, TriggerNumber = 145, Ca = 40, Pa = lg.playersAffected, TraitNumber = tn, TraitValue = tv, Expiry = ex, Ta = c.targetsAffected };
                    }
                    else { why = "buffSelf buffType=" + lg.buff.buffType + " 不归本波"; return false; }
                }
                else if (lg.chosenAbility == 30)
                {
                    // ca30 buffOthers：只读 buffEffect + possibleTargets；不读 heal/damage/summon/mana/playersAffected。
                    if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon)) { why = "buffOthers 夹带 ca30 不读载荷（本波只认纯 buff）"; return false; }
                    if (c == null || lg.buff == null || PilotTruthBuffNeutral(lg.buff)) { why = "buffOthers targetCriteria/buff 缺席"; return false; }
                    string dw;
                    if (lg.buff.buffType == 1)
                    {
                        if (!AtomCodex145CriteriaIsVehicleTa10(c)) { why = "buffOthers bt1 目标形状不归本波 ta=" + c.targetsAffected; return false; }
                        int m, r, a, hp;
                        dw = AtomCodex145DecodeAddStats(lg.buff, out m, out r, out a, out hp); if (dw != null) { why = "buffOthers " + dw; return false; }
                        st.Kind = AtomCodex145KindAddStats; st.Melee = m; st.Ranged = r; st.Armour = a; st.Health = hp; st.TargetShape = AtomCodex145ShapeFriendlyVehicleMinionsTa10; st.NeedsUnitTargets = true;
                        st.StatRow = new StructuredStatCostBuffRow { CardId = e.CardId, TriggerNumber = 145, Keyword = AtomCodex145Key, Ca = 30, Pa = lg.playersAffected, Melee = m, Ranged = r, Armour = a, Health = hp, Ta = c.targetsAffected, FriendlyUnits = c.friendlyUnits, IncludeMinions = c.includeMinions, KeywordFilter = c.keywordFilter };
                    }
                    else if (lg.buff.buffType == 3)
                    {
                        if (c.targetsAffected != 120) { why = "buffOthers bt3 目标形状不归本波 ta=" + c.targetsAffected; return false; }
                        int tn, tv, ex;
                        dw = AtomCodex145DecodeAddTrait(lg.buff, out tn, out tv, out ex); if (dw != null) { why = "buffOthers " + dw; return false; }
                        if (tn != 80) { why = "buffOthers bt3 只收 trait80 shield，实得 " + tn; return false; }
                        st.Kind = AtomCodex145KindAddTrait; st.TraitNumber = tn; st.TraitValue = tv; st.Expiry = ex; st.TargetShape = AtomCodex145ShapeFriendlyHeroTa120; st.NeedsUnitTargets = true;
                        st.TraitRow = new StructuredTraitBuffRow { CardId = e.CardId, Name = e.Name, Tactic = false, Keyword = AtomCodex145Key, TriggerNumber = 145, Ca = 30, Pa = lg.playersAffected, TraitNumber = tn, TraitValue = tv, Expiry = ex, Ta = c.targetsAffected };
                    }
                    else { why = "buffOthers buffType=" + lg.buff.buffType + " 不归本波"; return false; }
                }
                else { why = "chosenAbility=" + lg.chosenAbility + " 不归本波"; return false; }
                steps.Add(st);
            }
            return steps.Count == e.OwnedLogicCount;
        }

        // ── 运行期投影（只读 CardDef/CardDatabase/truth；36 格/条件/伤害/治疗/法力/召唤/buff 逐行逐格）──────────────────────────────
        static bool AtomCodex145StrArrEmpty(string[] a) { return a == null || a.Length == 0; }

        /// <summary>会话516 buffothers3b：运行期两张引用表（CountSetSpec.FilterSpecificCardIds / ExcludeEnchantmentIds）⇄ truth（string[] filterSpecificCards / int[] excludeEnchantments）真实逐项核对（原为「非空即拒」）。
        ///   · filterSpecificCards：truth 卡 id 表，逐项序等（truth 缺席/null 视为空表；运行期 null=未知 ⇒ 拒，⛔ 不当空表）。
        ///   · excludeEnchantments：truth 存 m_PathID[]，运行期 CountSetIds 已解成卡 id[]。truth 为空时要求运行期也空；truth 非空时没有 PathID→uniqueId 反查表 ⇒ 判「不可核」拒（不猜、不放行）。全池这两张表恒空的现状下，旧 owner 调用本审计的投影结论逐字不变。
        /// 返回 null=吻合。</summary>
        internal static string AtomCodex145RuntimeCriteriaListsWhy(CardDef.CountSetSpec s, CardAbilitiesTruth.CriteriaDto c, string p)
        {
            string[] tf = c != null ? c.filterSpecificCards : null;
            if (s.FilterSpecificCardIds == null) return p + "filterSpecificCards 运行期未知(null)";
            int tn = tf != null ? tf.Length : 0;
            if (s.FilterSpecificCardIds.Length != tn) return p + "filterSpecificCards 长度=" + s.FilterSpecificCardIds.Length + "≠truth " + tn;
            for (int i = 0; i < tn; i++) if (!string.Equals(s.FilterSpecificCardIds[i], tf[i], StringComparison.Ordinal)) return p + "filterSpecificCards[" + i + "]=" + (s.FilterSpecificCardIds[i] ?? "null") + "≠truth " + (tf[i] ?? "null");
            int[] te = c != null ? c.excludeEnchantments : null;
            if (s.ExcludeEnchantmentIds == null) return p + "excludeEnchantments 运行期未知(null)";
            int en = te != null ? te.Length : 0;
            if (en == 0) { if (s.ExcludeEnchantmentIds.Length != 0) return p + "excludeEnchantments 运行期=" + s.ExcludeEnchantmentIds.Length + "项≠truth 0"; return null; }
            if (s.ExcludeEnchantmentIds.Length != en) return p + "excludeEnchantments 运行期=" + s.ExcludeEnchantmentIds.Length + "项≠truth " + en + "项";
            return p + "excludeEnchantments truth=" + en + "项(PathID) 与运行期卡id表无可核解析 ⇒ 拒（不猜）";
        }

        /// <summary>ForTest（Editor 程序集可见；本仓无 InternalsVisibleTo）：只读转交两张引用表的运行期⇄truth 逐项核对。</summary>
        public static string StructuredAtomRuntimeCriteriaListsWhyForTest(CardDef.CountSetSpec s, CardAbilitiesTruth.CriteriaDto c, string prefix)
        {
            return AtomCodex145RuntimeCriteriaListsWhy(s, c, prefix ?? "");
        }

        /// <summary>运行期 36 格（CountSetSpec）逐格等于 truth logic.targetCriteria；PlayerTurn 在 truth 缺省(0)时容许运行期哨兵 -1/0；两张引用表逐项核对见 AtomCodex145RuntimeCriteriaListsWhy。</summary>
        static string AtomCodex145RuntimeCriteriaWhy(CardDef.CountSetSpec s, CardAbilitiesTruth.CriteriaDto c, int ab, int lg)
        {
            string p = "runtime abilityTargetCriteria(" + ab + "," + lg + ") ";
            if (s == null) return p + "缺失/未知";
            int eT = c != null ? c.targetsAffected : 0, eF = c != null ? c.friendlyUnits : 0, eE = c != null ? c.enemyUnits : 0;
            int eIH = c != null ? c.includeHero : 0, eIM = c != null ? c.includeMinions : 0, eIS = c != null ? c.includeSpells : 0, eIW = c != null ? c.includeWhispers : 0;
            int eIWp = c != null ? c.includeWeapons : 0, eIR = c != null ? c.includeRemnants : 0, eIHP = c != null ? c.includeHeroParts : 0, eISelf = c != null ? c.includeSelf : 0;
            int eENS = c != null ? c.excludeNotSelf : 0, eESC = c != null ? c.excludeSimilarCards : 0, eETg = c != null ? c.excludeTargetted : 0, eEFH = c != null ? c.excludeFriendlyHero : 0, eEEH = c != null ? c.excludeEnemyHero : 0;
            int eCA = c != null ? c.chosenArmy : 0, eAF = c != null ? c.armyFilter : 0, eKF = c != null ? c.keywordFilter : 0, eER = c != null ? c.excludeRace : 0, eTF = c != null ? c.traitsFilter : 0;
            int eCF = c != null ? c.conditionsFilter : 0, eET = c != null ? c.excludeTrait : 0, eEC = c != null ? c.excludeCondition : 0, eMT = c != null ? c.maxTargets : 0, eTSM = c != null ? c.targetSelectMethod : 0;
            int eAtkF = c != null ? c.attackFilter : 0, eAtkO = c != null ? c.attackFilterOption : 0, eHpF = c != null ? c.currentHealthFilter : 0, eHpO = c != null ? c.currentHealthFilterOption : 0;
            int eManaF = c != null ? c.manaCostFilter : 0, eManaO = c != null ? c.manaCostFilterOption : 0, eRarF = c != null ? c.rarityFilter : 0, eRarO = c != null ? c.rarityFilterOption : 0;
            int eSp = c != null ? c.spellType : 0, eSel = c != null ? c.selectFromChooseResolution : 0, ePT = c != null ? c.playerTurn : 0;
            string listWhy = AtomCodex145RuntimeCriteriaListsWhy(s, c, p);
            if (listWhy != null) return listWhy;
            if (ePT == 0) { if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return p + "PlayerTurn=" + s.PlayerTurn + " 哨兵不符"; }
            else if (s.PlayerTurn != ePT) return p + "PlayerTurn=" + s.PlayerTurn + "≠truth " + ePT;
            if (s.TargetsAffected != eT) return p + "TargetsAffected=" + s.TargetsAffected + "≠" + eT;
            if (s.FriendlyUnits != eF || s.EnemyUnits != eE) return p + "friendly/enemy=" + s.FriendlyUnits + "/" + s.EnemyUnits + "≠" + eF + "/" + eE;
            if (s.IncludeHero != eIH || s.IncludeMinions != eIM || s.IncludeSpells != eIS || s.IncludeWhispers != eIW || s.IncludeWeapons != eIWp || s.IncludeRemnants != eIR || s.IncludeHeroParts != eIHP || s.IncludeSelf != eISelf)
                return p + "include* 与 truth 不一致";
            if (s.ExcludeNotSelf != eENS || s.ExcludeSimilarCards != eESC || s.ExcludeTargetted != eETg || s.ExcludeFriendlyHero != eEFH || s.ExcludeEnemyHero != eEEH) return p + "exclude* 与 truth 不一致";
            if (s.ChosenArmy != eCA || s.ArmyFilter != eAF || s.KeywordFilter != eKF || s.ExcludeRace != eER || s.TraitsFilter != eTF || s.ExcludeTrait != eET) return p + "army/keyword/traits 与 truth 不一致";
            // 条件行（conditionsFilter/excludeCondition）不在 CountSetSpec 上：由 AtomCodex145RuntimeConditionsWhy 逐行核 unitConditions。
            if (s.MaxTargets != eMT || s.TargetSelectMethod != eTSM) return p + "maxTargets/targetSelectMethod 与 truth 不一致";
            if (s.AttackFilter != eAtkF || s.AttackFilterOption != eAtkO || s.CurrentHealthFilter != eHpF || s.CurrentHealthFilterOption != eHpO || s.ManaCostFilter != eManaF || s.ManaCostFilterOption != eManaO || s.RarityFilter != eRarF || s.RarityFilterOption != eRarO)
                return p + "数值筛选维度与 truth 不一致";
            if (s.SpellType != eSp || s.SelectFromChooseResolution != eSel) return p + "spellType/selectFromChooseResolution 与 truth 不一致";
            return null;
        }

        static bool AtomCodex145TruthBuffNonNeutral(CardAbilitiesTruth.BuffDto b)
        {
            return b != null && !PilotTruthBuffNeutral(b);
        }

        static string AtomCodex145RuntimeConditionsWhy(CardDef card, CardAbilitiesTruth.CardDto tc)
        {
            if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
            int expected = 0;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai];
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var c = ab.logic[li].targetCriteria;
                    bool has = c != null && (c.conditionsFilter != 0 || c.excludeCondition != 0);
                    if (has) expected++;
                    CardDef.ConditionSpec got;
                    bool found = card.TryGetCondition(ai, li, "target", out got);
                    if (!has) { if (found) return "runtime unitConditions 多出 (" + ai + "," + li + ") target 行（truth 无）"; continue; }
                    if (!found || got == null) return "runtime unitConditions 缺 (" + ai + "," + li + ") target 行（truth cond=" + c.conditionsFilter + " ex=" + c.excludeCondition + "）";
                    if (got.Condition != c.conditionsFilter) return "runtime unitConditions(" + ai + "," + li + ") cond=" + got.Condition + "≠" + c.conditionsFilter;
                    if (got.Exclude != (c.excludeCondition != 0)) return "runtime unitConditions(" + ai + "," + li + ") ex=" + got.Exclude + "≠" + (c.excludeCondition != 0);
                }
            }
            if (card.Conditions.Count != expected) return "runtime unitConditions 行数=" + card.Conditions.Count + "≠truth " + expected;
            if (expected > 0)
            {
                var c0 = card.Conditions[0];
                if (c0 == null) return "runtime unitConditions[0] 为空";
                if (!string.Equals(c0.Role, "target", StringComparison.Ordinal)) return "runtime unitConditions role=" + (c0.Role ?? "null") + "≠target";
                if (!string.Equals(c0.Name, "dealtKillDmg", StringComparison.Ordinal)) return "runtime unitConditions name=" + (c0.Name ?? "null") + "≠dealtKillDmg";
            }
            return null;
        }

        /// <summary>v20 运行期投影闸（只读 CardDef/CardDatabase/truth）。返回 null=全符；否则 Drift 原因。</summary>
        static string AtomCodex145RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomCodex145FactEntry e)
        {
            if (card == null || tc == null || e == null || tc.abilities == null) return "内部事实/truth 为空";
            bool expUnit = e.CardType == 0 || e.CardType == 10;
            if (card.CardType != e.CardType || card.IsUnit != expUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与事实表 " + e.CardType + " 不一致";
            if (card.Targeted != e.Targeted) return "runtime Targeted=" + card.Targeted + "≠" + e.Targeted;
            // ① TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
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
            // ② TriggerAbilityRowsOf(145) = truth 全部 trigger145 行
            var rows = card.TriggerAbilityRowsOf(145);
            var expRows = new List<string>(4);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != 145) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (rows == null || rows.Length != expRows.Count) return "runtime TriggerAbilityRowsOf(145) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "runtime TriggerAbilityRowsOf(145)[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(145)[" + i + "]=" + rsig + "≠truth " + expRows[i];
            }
            // ③ 36 格逐行：truth 每行都得有运行期行并逐格等于 truth（含休眠条件格）；truth 之外不得多出行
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
            // ④ abilityBuffs：truth 每行非中性 buff 在运行期旁表恰有一行且逐格相等（含休眠缓冲）；不施加（执行只按解码的活动块走唯一原语）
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
                    bool nn = AtomCodex145TruthBuffNonNeutral(lg.buff);
                    if (nn) eb++;
                    int found = -1;
                    for (int k = 0; k < buffs.Count; k++) { var b = buffs[k]; if (b != null && b.Ab == ai && b.Lg == li) { found = k; break; } }
                    if (!nn) { if (found >= 0) return "runtime abilityBuffs 多出 (" + ai + "," + li + ")（truth 该行 buff 中性）"; continue; }
                    if (found < 0) return "runtime abilityBuffs 缺 truth(" + ai + "," + li + ")";
                    string bw = AtomSingleAddTraitRuntimeDormantBuffWhy(buffs[found], ai, li, lg.buff);
                    if (bw != null) return bw;
                    seen[found] = true;
                }
            }
            if (buffs.Count != eb) return "runtime abilityBuffs 行数=" + buffs.Count + "≠truth 非中性 buff " + eb;
            for (int k = 0; k < seen.Length; k++) if (!seen[k]) return "runtime abilityBuffs[" + k + "] 无对应 truth 行";
            // ⑤ damage/heal/mana/summon 整卡逐行投影（休眠载荷只入闸/投影，⛔ 不施放）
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
                    bool healNN = lg.heal != null && !PilotTruthHealNeutral(lg.heal);
                    var rh = card.AbilityHealAt(ai, li);
                    if (!healNN) { if (rh != null) return "runtime abilityHeal(" + ai + "," + li + ") 非空（truth 无治疗载荷）"; }
                    else
                    {
                        if (rh == null || rh.Ab != ai || rh.Lg != li || rh.Min != lg.heal.minValue || rh.Max != lg.heal.maxValue || rh.ValueOptions != lg.heal.valueOptions)
                            return "runtime abilityHeal(" + ai + "," + li + ") 与 truth heal 投影不一致";
                    }
                    if (card.AbilityManaBuffAt(ai, li) != null) return "runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                    string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lg.summon, ai, li);
                    if (sw != null) return "v20 " + sw;
                }
            }
            // ⑥ 闸列/隐藏条件
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知";
            string cw2 = AtomCodex145RuntimeConditionsWhy(card, tc);
            if (cw2 != null) return "v20 " + cw2;
            return null;
        }

        /// <summary>v20 编译：事实快筛 → truth 整卡 canon/卡级事实逐字 → Owned 行严格解码 → 运行期投影。任一不符整卡拒认并记一次 Drift（同卡同因去重）；零计数零状态零 RNG。</summary>
        static bool TryCompileAtomCodex145Plan(CardDef card, string keyword, out AtomCodex145Plan plan)
        {
            plan = null;
            var entry = AtomCodex145RequestEntry(card, keyword);
            if (entry == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { AtomCodex145NoteDrift(card.Id, "live truth 缺失"); return false; }
            if (!AtomCodex145WholeTruthMatches(tc, entry)) { AtomCodex145NoteDrift(card.Id, "truth 整卡 canon/卡级事实漂移"); return false; }
            if (entry.OwnedAbilityIndex < 0 || entry.OwnedAbilityIndex >= tc.abilities.Length || tc.abilities[entry.OwnedAbilityIndex] == null) { AtomCodex145NoteDrift(card.Id, "事实表 OwnedAbilityIndex 越界"); return false; }
            List<AtomCodex145RowPlan> steps; string why;
            if (!AtomCodex145DecodeOwnedRows(tc, entry, out steps, out why) || steps == null || steps.Count == 0) { AtomCodex145NoteDrift(card.Id, "truth 活动行解码失败：" + (why ?? "?")); return false; }
            string rwhy = AtomCodex145RuntimeProjectionWhy(card, tc, entry);
            if (rwhy != null) { AtomCodex145NoteDrift(card.Id, rwhy); return false; }
            plan = new AtomCodex145Plan
            {
                CardId = card.Id, Name = card.Name ?? tc.name ?? entry.Name, Lane = AtomLaneCodex145Unit, Keyword = AtomCodex145Key, TriggerNumber = 145,
                OwnedAbilityIndex = entry.OwnedAbilityIndex, OwnedLogicStart = entry.OwnedLogicStart, OwnedLogicCount = entry.OwnedLogicCount,
                Steps = steps, Fact = entry, Truth = tc,
            };
            return true;
        }

        // ── 执行（唯一原语：RuleCore.Draw / RuleCore.HealUnit / ScbApplyAddStats / TbApplyTrait；目标解算唯一契约 ResolveUnitTargets）──────────────
        static bool TryExecuteStructuredAtomCodex145Keyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (AtomCodex145RequestEntry(carrier.Card, keyword) == null) return false;   // 非事实卡/非 codex：静默 false 零计数零编译
            AtomCodex145Plan plan;
            if (!TryCompileAtomCodex145Plan(carrier.Card, keyword, out plan) || plan == null || plan.Lane != AtomLaneCodex145Unit) return false;   // 漂移：已记 Drift，零计数零状态零 RNG
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0 || owner > 1) return false;
            int n = plan.Steps.Count;
            // ① 先按 truth 行序把所有 unit-target 行的收件人表解齐（共享契约；三值判不了 ⇒ 整卡不进执行体零计数零状态）
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (!st.NeedsUnitTargets) { resolved[i] = null; continue; }
                var req = new UnitTargetRequest
                {
                    Ctx = ctx, CasterSeat = owner, ThisCard = carrier, ActingCard = carrier, Chosen = chosen,
                    CriteriaRow = st.Logic != null ? st.Logic.targetCriteria : null,
                    Role = st.Kind == AtomCodex145KindHeal ? TargetPayloadRole.Heal : TargetPayloadRole.Buff,
                    CommitRandom = true,
                };
                UnitTargetResolution res = ResolveUnitTargets(req);
                if (res == null || (res.Status != TargetStatus.Ok && res.Status != TargetStatus.Empty))
                {
                    ctx.Log("原子引擎[" + AtomCodex145Name + "]·" + plan.CardId + "·codex·step" + i + "：ResolveUnitTargets 状态=" + (res == null ? "null" : res.Status.ToString()) + "（" + (res == null ? "?" : ((res.Error ?? "") + " " + (res.Detail ?? ""))) + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                var list = new List<UnitState>(res.Status == TargetStatus.Ok && res.Ordered != null ? res.Ordered.Count : 0);
                if (res.Status == TargetStatus.Ok && res.Ordered != null) for (int k = 0; k < res.Ordered.Count; k++) list.Add(res.Ordered[k]);
                resolved[i] = list;
            }
            // ② 目标表全确定后才记账并按 truth 行序逐行施加
            _atomCodex145Runs++;
            string sourceName = string.IsNullOrEmpty(carrier.Name) ? plan.CardId : carrier.Name;
            string byRoot = "原子引擎[" + AtomCodex145Name + "]·" + plan.CardId + "·codex";
            int totalHits = 0;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                _atomCodex145Steps++;
                string by = byRoot + "·step" + i;
                int stepHits = 0;
                if (st.Kind == AtomCodex145KindDraw)
                {
                    if (!ctx.IsOver) { RuleCore.Draw(ctx, owner); _atomCodex145DrawCalls++; stepHits++; }
                    ctx.Log(by + "：trigger 145 → ca0 drawCard（" + st.TargetShape + " · playersAffected=Self · 固定 1 张）⇒ RuleCore.Draw(owner=" + owner + ") " + (stepHits > 0 ? "已调用（疲劳/手牌上限/广播走同一唯一实现）" : "ctx.IsOver 跳过") + "；计数[" + AtomCodex145CountersText() + "]");
                }
                else if (st.Kind == AtomCodex145KindHeal)
                {
                    var targets = resolved[i] ?? new List<UnitState>();
                    int declared = 0;
                    for (int k = 0; k < targets.Count; k++)
                    {
                        var t = targets[k];
                        if (t == null) continue;
                        _atomCodex145HealCalls++;
                        int actual = HealUnit(ctx, t, st.Amount, false);
                        declared += st.Amount;
                        if (actual > 0) { _atomCodex145HealActual += actual; stepHits++; }
                        ctx.Log(by + "：ca20 doHeal 固定 " + st.Amount + "（" + st.TargetShape + "）⇒ HealUnit(" + (t.Name ?? "?") + ") 声明 " + st.Amount + " 实际回血 " + actual + "（当前 " + t.Health + "/" + t.MaxHealth + "）");
                    }
                    ctx.Log(by + "：trigger 145 → ca20 doHeal 固定 " + st.Amount + "（truth 解码 · " + st.TargetShape + "；休眠残键只入闸/投影、⛔ 不施放）目标 " + targets.Count + " 个 · 成功回血目标 " + stepHits + "；计数[" + AtomCodex145CountersText() + "]");
                }
                else if (st.Kind == AtomCodex145KindAddStats)
                {
                    var targets = resolved[i] ?? new List<UnitState>();
                    for (int k = 0; k < targets.Count; k++)
                    {
                        var t = targets[k];
                        if (t == null) continue;
                        int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                        bool ok = ScbApplyAddStats(ctx, t, st.StatRow, 1, by);
                        if (ok) { _atomCodex145StatHits++; stepHits++; }
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 " + (ok ? "已施加" : "未施加（存活/残骸/无可变属性等）") + " addStats melee+" + st.Melee + " range+" + st.Ranged + " armour+" + st.Armour + " health+" + st.Health + " ⇒ atk " + atk0 + "→" + t.Attack + " rng " + rng0 + "→" + t.RangedAttack + " arm " + arm0 + "→" + t.Armor + " hp " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth);
                    }
                    ctx.Log(by + "：trigger 145 → ca" + st.Ca + " addStats（" + st.TargetShape + " · 固定永久 " + st.Melee + "/" + st.Ranged + "/" + st.Armour + "/" + st.Health + " · 休眠残键只入闸/投影）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "（唯一原语 ScbApplyAddStats）；计数[" + AtomCodex145CountersText() + "]");
                }
                else if (st.Kind == AtomCodex145KindAddTrait)
                {
                    var targets = resolved[i] ?? new List<UnitState>();
                    for (int k = 0; k < targets.Count; k++)
                    {
                        var t = targets[k];
                        if (t == null) continue;
                        bool had = t.KwValue(TbTraitKeyOfNumber(st.TraitNumber) ?? "") > 0;
                        bool ok = TbApplyTrait(ctx, t, st.TraitRow, owner, sourceName, by);
                        if (ok) { _atomCodex145TraitHits++; stepHits++; }
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 " + (ok ? "已施加" : "未施加（已死/残骸/拒收等）") + " addTrait trait=" + st.TraitNumber + "（" + (TbTraitKeyOfNumber(st.TraitNumber) ?? "?") + "）tv=" + st.TraitValue + " 到期=" + (st.Expiry == TbPerm ? "永久" : "untilPlayerTurnStart") + " 之前已有=" + had + "（唯一原语 TbApplyTrait，到期由既有 TempBuff 链）");
                    }
                    ctx.Log(by + "：trigger 145 → ca" + st.Ca + " addTrait（" + st.TargetShape + " · trait=" + st.TraitNumber + " · " + (st.Expiry == TbPerm ? "永久" : "untilPlayerTurnStart") + " · 休眠残键只入闸/投影）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + AtomCodex145CountersText() + "]");
                }
                else return false;   // 编译期已封闭；到不了
                totalHits += stepHits;
            }
            fired = totalHits;
            _atomCodex145Hits += totalHits;
            if (totalHits == 0) _atomCodex145Declined++;
            ctx.Log("原子引擎[" + AtomCodex145Name + "]·" + plan.CardId + "·codex：v20 trigger145 单位整卡结算完成 " + n + " 步（fired=" + fired + " " + AtomCodex145CountersText() + "）；计数[" + AtomCodex145CountersText() + "]");
            return true;
        }

        // ── 只读 ForTest（仅供断言/诊断；⛔ 生产侧别调）──────────────────────────────────────────────
        /// <summary>只读审计快照（DATA 断言用；不参与执行）。</summary>
        public sealed class AtomCodex145Snapshot
        {
            public string CardId, Name, Lane, Keyword;
            public int TriggerNumber, OwnedAbilityIndex, OwnedLogicStart, OwnedLogicCount;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
            public string[] StepKinds, StepTargetShapes;
            public int[] StepCa, StepAmount, StepMelee, StepRanged, StepArmour, StepHealth, StepTraits, StepTraitValues, StepExpiry;
        }

        static AtomCodex145Snapshot AtomCodex145SnapshotOf(AtomCodex145Plan p)
        {
            var e = p.Fact; int n = p.Steps.Count;
            var s = new AtomCodex145Snapshot
            {
                CardId = p.CardId, Name = p.Name, Lane = p.Lane, Keyword = p.Keyword, TriggerNumber = p.TriggerNumber,
                OwnedAbilityIndex = p.OwnedAbilityIndex, OwnedLogicStart = p.OwnedLogicStart, OwnedLogicCount = p.OwnedLogicCount,
                AbilityCanons = e.AbilityCanons, LogicCanons = e.LogicCanons,
                StepKinds = new string[n], StepTargetShapes = new string[n], StepCa = new int[n], StepAmount = new int[n],
                StepMelee = new int[n], StepRanged = new int[n], StepArmour = new int[n], StepHealth = new int[n], StepTraits = new int[n], StepTraitValues = new int[n], StepExpiry = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.StepKinds[i] = st.Kind; s.StepTargetShapes[i] = st.TargetShape; s.StepCa[i] = st.Ca; s.StepAmount[i] = st.Amount;
                s.StepMelee[i] = st.Melee; s.StepRanged[i] = st.Ranged; s.StepArmour[i] = st.Armour; s.StepHealth[i] = st.Health;
                s.StepTraits[i] = st.TraitNumber; s.StepTraitValues[i] = st.TraitValue; s.StepExpiry[i] = st.Expiry;
            }
            return s;
        }

        /// <summary>v20 只读自检门：是否命中 codex145_unit_atoms lane（事实卡 × codex + truth canon + 行解码 + 运行期投影全符）。</summary>
        public static bool StructuredAtomOwnsCodex145ForTest(CardDef card)
        {
            AtomCodex145Plan plan;
            return TryCompileAtomCodex145Plan(card, AtomCodex145Key, out plan) && plan != null && plan.Lane == AtomLaneCodex145Unit;
        }

        /// <summary>v20 只读自检门（带请求关键词）：仅事实卡 × codex 命中；其它关键词/非事实卡静默 false 不计 Drift。</summary>
        public static bool StructuredAtomCodex145OwnsKeywordForTest(CardDef card, string keyword)
        {
            if (AtomCodex145RequestEntry(card, keyword) == null) return false;
            AtomCodex145Plan plan;
            return TryCompileAtomCodex145Plan(card, keyword, out plan) && plan != null && plan.Lane == AtomLaneCodex145Unit;
        }

        /// <summary>v20 只读审计快照：仅当卡命中 codex145_unit_atoms lane 返回 1 条，否则空数组（⛔ 不含旧 v1–v19 lane）。</summary>
        public static AtomCodex145Snapshot[] StructuredAtomCodex145SnapshotForTest(CardDef card)
        {
            AtomCodex145Plan p;
            if (!TryCompileAtomCodex145Plan(card, AtomCodex145Key, out p) || p == null || p.Lane != AtomLaneCodex145Unit) return new AtomCodex145Snapshot[0];
            return new[] { AtomCodex145SnapshotOf(p) };
        }
    }
}
