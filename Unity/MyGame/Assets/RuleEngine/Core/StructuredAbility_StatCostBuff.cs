// StructuredAbility_StatCostBuff.cs — 会话 474 · B03「属性/费用数值增益族」波 1（首波）
//
// 范围（只读筛选见 d:/4/_tmp_view/s474_battle/b03w1/{screen.py,cand.py,notes.md}）：
//   台账 ability_rows_v50.tsv 的 batch_id=B03_stat_cost_buff 共 355 行（ca30 buffOthers 282 · ca40 buffSelf 73；
//   buffType1 addStats 298 · buffType2 changeCost 57）。其中「整张卡 = 单 ability = 单 logic」且无兄弟载荷/无门槛条件的 72 行里，
//   本波只接管 **30 行 / 30 卡**：全部是 **ca30/ca40 · buffType 1 addStats · 固定数值(valueOptions 全 0) · 无时长旗标(永久) · 无 extrinsic/叠加分类/附魔 · fm=0 · multiplier 空**：
//     A. 战术正文路（trigger 0 · ThisCardPlayed · ta30 点定一个友方单位）9 行：
//        BL54 Drach'nyen(+4 近战) · GSC42 Enhanced Musculature(+3 近战) · GSC43 Enhanced Resilience(+1 护甲 +2 生命) ·
//        SW55 Legendary Tenacity(+4/+4/+4) · TAU49 Inspired to Greatness(+2 远程 +2 生命) · TL31 Enhanced Organism(+3 生命) ·
//        UM41 Sacred Bolter(+2 远程) · 5b54… Hive Commander(+2 近战 +2 远程 +1 生命) · a58e… Synaptic Imperative(+2/+2/+2)
//     B. 战术正文路（trigger 0 · ta10 己方全体/带筛选）4 行：
//        ASH40 Nightshade Interceptors(己方载具 +1 远程 +2 生命) · TAU46 Sense of Stone(己方随从 +1 护甲) ·
//        TL73 Bestial Rage(己方随从 +4 近战) · UM43 Knights of Macragge(己方随从 +1/+1/+1)
//     C. 兵种关键词路（ca40 buffSelf · 只给载体自己）6 行：
//        EC8 Infractor(Cruelty +1 近战 +1 远程) · GSC23 Hybrid Metamorph(Uprising +2 远程 +1 生命) · GOF14 Skarboy Nob(Mob +1 近战) ·
//        SW27 Wolf Guard Terminator Pack Leader(Slay +1/+1/+1) · UM25 Devastator Centurion(Codex +1 护甲) · UM67 Outrider(Codex +1 近战 +1 远程)
//     D. 兵种关键词路（ca30 buffOthers · ta10 己方）10 行：
//        ASH69 Howling Banshee Exarch(Strike：己方含督军+随从 +1 近战) · DA30 Deathwing Strikemaster(Teleport：己方随从含自己 +1/+1/+1) ·
//        EC13 Lord Exultant(Stimulation：己方随从含自己 +1 近战 +1 远程) · GSC18 Neophyte Leader(Uprising：同前) ·
//        UM22 Inceptor Sergeant(Codex：己方其他随从 +1 远程，不含自己) ·
//        DA26 Ravenwing Ancient(Slay：己方载具 keywordFilter=10 +1/+1) · EC35 Blissbringer(Cruelty：己方恶魔 keywordFilter=40 +1 近战) ·
//        UM13 Primaris Chaplain(Codex：己方步兵 keywordFilter=5 +1/+1) · SW28 Blackmane Aggressor(Rally：己方带 Pack traitsFilter=610 +1 生命) ·
//        SW37 Wulfen Dreadnought(Rally：己方带 Pack +2 近战) · EC32 Daemonette(Rally：点定一个敌方 troop −1 近战 −1 远程，永久；本波唯一负值行，用于钉住 clamp0)
//   ⛔ 未纳（全部留旧路，逐行原因见 notes.md）：以下情况一律不碰——
//     buffType2 changeCost（全是手牌选牌/静态手牌降费 + costValueOptions/extrinsicVariable）、带 untilEndOfTurn/untilPlayerTurnStart/… 的行、
//     trigger 20/240 或 buff.extrinsic/extrinsicVariable（while-in-play 光环）、valueOptions≠0、furtherMultiplier>0、multiplier 非空、
//     doNotStack/markOfChaosType/trait/enchantment、非单 ability/logic、兄弟载荷、ability 级 criteria、多目标筛选以外未验证分支。
//
// ── 原版第一权威（本轮现读：d:/2/tools/decomp_full/ + d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/）──────────────
//   · AbilityLogic__PlayAbility.c:181-237：value 倍率 `local_178` 来自 **this.multiplier(+0x30)** 的目标表（不是 targetCriteria！）：
//       multiplier.targetsAffected==0 ⇒ 1；==210/220 且 traitsFilter≠0 ⇒ 该表 trait 值求和；其它 ⇒ 该表个数；再乘 furtherMultiplier(+0x38)。
//       ca30/ca40 分支把它作为 `AdjustCardEffect(..., local_178[, param_2])` 的 multiplier。
//   · ca30/ca31（0x1e/0x1f）：PlayAbility.c:1176-1260（IL2CPP AbilityLogic.cs:~811-850）：遍历 `possibleTargets`（= GetTargets(this.targetCriteria, abilityData)）；
//       每个目标 `buffEffect.GetNewInstanceOfThisEffect()` → `AdjustCardEffect(&eff, abilityData, local_178, battleManager)` →
//       设 extrinsic = abilityData.whileInPlay || whileInPlayVariable、extrinsicVariable、enchantingCard = abilityData.thisCard、originalIsPlayer = thisCard.isPlayer、
//       baseEnchantmentCard、enchantmentCardId → extrinsic 为假直接 `BattleManager.AddEffect(target, eff, …)`；为真先 `AlreadyContainsEffect` 去重再 AddEffect。
//   · ca40（0x28）：PlayAbility.c:1310-1376（IL2CPP AbilityLogic.cs:667-710）：复制 abilityData 一份、targetCard 改 thisCard，新建 buffEffect 实例，
//       extrinsic 同上，enchantingCard = thisCard、originalIsPlayer = thisCard.isPlayer；`AdjustCardEffect(..., local_178 * possibleTargets.Count, ...)` →
//       AddEffect(abilityData.thisCard = **载体自己**, eff, …)（extrinsic 时同样先 AlreadyContainsEffect）。⇒ ca40 只加自己；多目标 criteria 只进 value 倍率。
//       本波 ca40 行 targetCriteria 全是 ta20(self) ⇒ possibleTargets=[thisCard]，Count=1。
//   · ca30/ca40 两条分支**都不读 playersAffected**（只读 targetCriteria/multiplier/furtherMultiplier/whileInPlay*）。
//   · AbilityLogic__AdjustCardEffect.c:1-59：仅 buffType ∈ {1,3,90,2,10,70,85,95} 做数值折叠；对 buffType 1：
//       NewBuffStat(valueOptions, change, abilityData, multiplier, randomValueChange) × 五格：melee(+0x48/+0x4c) · range(+0x50/+0x54) · health(+0x60/+0x64) ·
//       armour(+0x58/+0x5c) · cost(+0x68/+0x6c)。本波 valueOptions=0、randomValueChange=0 ⇒ NewBuffStat(valueOptions=0) = **change × multiplier**
//       （AbilityLogic__NewBuffStat.c:70-73, :89-92 => LAB_18081bf52 返回 param_4*param_6）。因此 30 行数值就是 truth buff 的 *Change × 1。
//   · CardScript__AddEffect.c:67-197 前置闸；:198-208 doubleAttack(0x14) 改写（仅 buffType20，不进本波）；:331-457（IL2CPP CardScript.cs:10743-10843）
//       `case 1/2/10`：
//         ① 正序遍历 activeEffects：同 enchantingCard ∧ 同 enchantmentCardId ∧ 同 buffType ∧ 同 markOfChaosType ∧ 既有.daemonHostType==0 ∧
//            既有.mutationType==0 ∧ new.doNotStack==0 ∧ SameTimingAsEffect ⇒ 把 melee/range/health/cost 四个增量 += 进既有记录；找不到才 List.Add(new)。
//         ② 若 new.healthChange != 0：正数 ⇒ currentHealth += healthChange（不向上夹）；非正 ⇒ currentHealth = min(currentHealth, currentMaxHealthProcessed)
//            （此时新记录已入账；processed 上限 = base + Σ addStats.healthChange，见 EntityScript.cs:796-899）。
//         ③ new.armourChange != 0 ⇒ CardScript.AddArmour(armourChange)（CardScript__AddArmour.c：armour += n；结果 <0 夹 0）。
//         ④ 最后 UpdateFigures()（CardScript.cs:10449-10469：刷血/攻/费文本、重挑攻击型等）。
//     ⇒ 数值臂（攻击/远程/生命上限）对本引擎就是既有修饰账 `UnitState.AddStatMod`；当前生命正/负口径与既有 `EffectResolver.ApplyOneGain`（它自己就是照 AddEffect 写的）一致；
//       护甲走既有关键词账 `AddKeyword/RemoveKeyword(KeywordTable.Armour, …)`（UnitState 内同步 Armor 字段）。⛔ 不另造第二套公式。
//   · 旧路关系：未接管的行仍由 `EffectResolver.ResolveOps`（自研 EffectText 正文 op → DoGive/ApplyOneGain）处理；
//     本波接管的 30 行 = 整张卡的规则语义只有这一条 truth 行（人工逐卡核过卡面：无付费组、无条件段、无后置触发、无第二 effects 子句；见 notes.md §2 卡面列）。
//     命中后旧正文**完全不跑**（⛔ 双跑），因此也不存在旧 ApplyOneGain 的同一条再加一次。
//   · 与既有 `ApplyAbilityBuff`（EffectResolverPartial_B97W2.cs，附魔/选项卡路）的关系：那份是早期折叠臂（无时长旗标/合并账较粗），⛔ 不在本波白名单文件里；
//     本文件按上面 ca30/ca40 → AddEffect 第一权威另写窄执行体，但落状态仍只调 UnitState/RuleCore 既有原语。
//
// ── 实现边界 / 如实标 ─────────────────────────────────────────────────────────────────────────────
//   · 只支持 buffType 1 · valueOptions 全 0 · 无时长 · extrinsic=false · 无 doNotStack/markOfChaosType/trait/enchantment · fm=0 · multiplier 空。
//     任何一项漂移 ⇒ `TryGetStructuredStatCostBuffPlan` 返回 false 并出声一次 ⇒ 整条回落旧路（⛔ 半执行）。
//   · 永久加值的原版「同源同型同刻合并成一条 CardEffect」在本引擎等价为多条 StatMod 求和（与既有 ApplyOneGain 永久 addStats 完全同一模型）；
//     后续若遇到「按来源整条摘」的卡，两条路受同一份 StatMod 模型限制，不在本波私改。
//   · 无时限 ⇒ 不建 TempBuff、不参与回合末/回合开始到期；不写 CostMods（本波无费用行）。
//   · Synapse（突触）重复：原版被友方战术选中的 Synapse 单位会让相邻单位再吃一次同一战术；本引擎该尾段 `RepeatTacticOnAdjacent` 直接走旧 `ResolveOps`。
//     为保持单 owner，`StructuredStatCostBuffOwnsTacticBody` 在 chosen 带 synapse 时返回 false ⇒ **整张战术这一次交回旧路**（旧路本身支持这些简单 give）。
//   · 🆕 首跑集成修正（ASH40）：truth ta10(allFiltered) 的本波战术行原版是**自动取全部合格者**（GetTargets ta10 从不读玩家点定的 targetCard），
//     但旧正文 `EffectText.PickTarget` 把 “your Vehicles” 误标成需点定目标，`CanPlayTactic` 在进入正文前就回 ErrNoTargetAvailable（首跑 code=18、scb=0）。
//     窄修只在本波「整条正文 owner 已确认」且 truth ta=10 的 4 行（ASH40/TAU46/TL73/UM43）：`CanPlayTactic` 把旧 spec 视为无需点定；
//     `PlayTacticCore` 清掉误带的 pickedByPlayer/targetSlot，事件与正文按无点定目标处理。⛔ 不改旧文本解析器、不影响表外卡或 ta30 点定行。
//   · 测试计数 `StructuredStatCostBuffExecutionsForTest` 只作 Editor 单 owner 灭自证；不参与规则；独立于旧 pilot/B02/B06 计数。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>B03 波 1 一行：truth 形状审计快照 + 所属通道（Keyword=null ⇒ 战术正文路）。</summary>
        sealed class StructuredStatCostBuffRow
        {
            public string CardId;
            public int TriggerNumber;
            public string Keyword;
            public int Ca;
            public int Pa;
            public int Melee, Ranged, Armour, Health;
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSelf, KeywordFilter, TraitsFilter;
        }

        sealed class StructuredStatCostBuffPlan
        {
            public StructuredStatCostBuffRow Row;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
            public int TriggerNumber;
            public int Ca;
            public string Keyword;
            public bool TacticLane;
        }

        static StructuredStatCostBuffRow ScbRow(string id, int trigger, string keyword, int ca, int pa,
                                                int melee, int ranged, int armour, int health,
                                                int ta, int friendly = 0, int enemy = 0, int hero = 0, int minions = 0, int self = 0,
                                                int keywordFilter = 0, int traitsFilter = 0)
        {
            return new StructuredStatCostBuffRow
            {
                CardId = id, TriggerNumber = trigger, Keyword = keyword, Ca = ca, Pa = pa,
                Melee = melee, Ranged = ranged, Armour = armour, Health = health,
                Ta = ta, FriendlyUnits = friendly, EnemyUnits = enemy, IncludeHero = hero, IncludeMinions = minions, IncludeSelf = self,
                KeywordFilter = keywordFilter, TraitsFilter = traitsFilter,
            };
        }

        /// <summary>
        /// B03 波 1 白名单（30 行 / 30 卡）。逐行 = live cards_truth.json 的逐字段审计快照（由 screen/cand 脚本机读产出，再由 selfcheck.py 对账）。
        /// ⛔ 别按名字/前缀通配放行；新增一行必须先给出同等取证。形状漂移 ⇒ TryGet… 返回 false ⇒ 整条回落旧路。
        /// </summary>
        static readonly StructuredStatCostBuffRow[] _structuredStatCostBuffRows =
        {
            // ── A · 战术正文路 · ca30 buffOthers · ta30 点定一个友方单位（永久）─────────────────────────────
            ScbRow("BL54", 0, null, 30, 0, melee: 4, ranged: 0, armour: 0, health: 0, ta: 30),                                   // Drach'nyen
            ScbRow("GSC42", 0, null, 30, 0, melee: 3, ranged: 0, armour: 0, health: 0, ta: 30),                                  // Enhanced Musculature
            ScbRow("GSC43", 0, null, 30, 0, melee: 0, ranged: 0, armour: 1, health: 2, ta: 30),                                  // Enhanced Resilience
            ScbRow("SW55", 0, null, 30, 0, melee: 4, ranged: 4, armour: 0, health: 4, ta: 30),                                   // Legendary Tenacity
            ScbRow("TAU49", 0, null, 30, 0, melee: 0, ranged: 2, armour: 0, health: 2, ta: 30),                                  // Inspired to Greatness
            ScbRow("TL31", 0, null, 30, 0, melee: 0, ranged: 0, armour: 0, health: 3, ta: 30),                                   // Enhanced Organism
            ScbRow("UM41", 0, null, 30, 0, melee: 0, ranged: 2, armour: 0, health: 0, ta: 30),                                   // Sacred Bolter
            ScbRow("5b5425f6e2848b449807bd1643d0d936", 0, null, 30, 0, melee: 2, ranged: 2, armour: 0, health: 1, ta: 30),      // Hive Commander
            ScbRow("a58e05916eb5e994daa0349cbe237001", 0, null, 30, 0, melee: 2, ranged: 2, armour: 0, health: 2, ta: 30),      // Synaptic Imperative
            // ── B · 战术正文路 · ca30 buffOthers · ta10 己方全体/带筛选（永久）──────────────────────────────
            ScbRow("ASH40", 0, null, 30, 0, melee: 0, ranged: 1, armour: 0, health: 2, ta: 10, friendly: 1, minions: 1, keywordFilter: 10),   // Nightshade Interceptors → 己方 Vehicles
            ScbRow("TAU46", 0, null, 30, 0, melee: 0, ranged: 0, armour: 1, health: 0, ta: 10, friendly: 1, minions: 1),                      // Sense of Stone → 己方随从
            ScbRow("TL73", 0, null, 30, 10, melee: 4, ranged: 0, armour: 0, health: 0, ta: 10, friendly: 1, minions: 1),                      // Bestial Rage → 己方随从
            ScbRow("UM43", 0, null, 30, 0, melee: 1, ranged: 1, armour: 0, health: 1, ta: 10, friendly: 1, minions: 1),                       // Knights of Macragge → 己方随从
            // ── C · 兵种关键词路 · ca40 buffSelf · 只给载体自己（永久）──────────────────────────────────────
            ScbRow("EC8", 720, "cruelty", 40, 10, melee: 1, ranged: 1, armour: 0, health: 0, ta: 20),                            // Infractor · Cruelty
            ScbRow("GSC23", 680, "uprising", 40, 0, melee: 0, ranged: 2, armour: 0, health: 1, ta: 20),                           // Hybrid Metamorph · Uprising
            ScbRow("GOF14", 300, "mob", 40, 0, melee: 1, ranged: 0, armour: 0, health: 0, ta: 20),                               // Skarboy Nob · Mob
            ScbRow("SW27", 120, "slay", 40, 0, melee: 1, ranged: 1, armour: 0, health: 1, ta: 20),                               // Wolf Guard Terminator Pack Leader · Slay
            ScbRow("UM25", 145, "codex", 40, 0, melee: 0, ranged: 0, armour: 1, health: 0, ta: 20),                              // Devastator Centurion · Codex
            ScbRow("UM67", 145, "codex", 40, 10, melee: 1, ranged: 1, armour: 0, health: 0, ta: 20),                             // Outrider · Codex
            // ── D · 兵种关键词路 · ca30 buffOthers · ta10 己方（永久）───────────────────────────────────────
            ScbRow("ASH69", 580, "strike", 30, 0, melee: 1, ranged: 0, armour: 0, health: 0, ta: 10, friendly: 1, hero: 1, minions: 1, self: 1),     // Strike → 己方含督军与随从
            ScbRow("DA30", 690, "teleport", 30, 0, melee: 1, ranged: 1, armour: 0, health: 1, ta: 10, friendly: 1, minions: 1, self: 1),          // Teleport → 己方随从（不含督军）
            ScbRow("EC13", 710, "stimulation", 30, 0, melee: 1, ranged: 1, armour: 0, health: 0, ta: 10, friendly: 1, minions: 1, self: 1),       // Stimulation → 己方随从
            ScbRow("GSC18", 680, "uprising", 30, 0, melee: 1, ranged: 1, armour: 0, health: 0, ta: 10, friendly: 1, minions: 1, self: 1),         // Uprising → 己方随从
            ScbRow("UM22", 145, "codex", 30, 0, melee: 0, ranged: 1, armour: 0, health: 0, ta: 10, friendly: 1, minions: 1),                      // Codex → 己方其他随从（不含自己）
            ScbRow("DA26", 120, "slay", 30, 0, melee: 1, ranged: 1, armour: 0, health: 0, ta: 10, friendly: 1, minions: 1, self: 1, keywordFilter: 10),   // Slay → 己方 Vehicles
            ScbRow("EC35", 720, "cruelty", 30, 0, melee: 1, ranged: 0, armour: 0, health: 0, ta: 10, friendly: 1, minions: 1, self: 1, keywordFilter: 40), // Cruelty → 己方 Daemons
            ScbRow("UM13", 145, "codex", 30, 0, melee: 1, ranged: 1, armour: 0, health: 0, ta: 10, friendly: 1, minions: 1, self: 1, keywordFilter: 5),   // Codex → 己方 Infantry
            ScbRow("SW28", 0, "rally", 30, 0, melee: 0, ranged: 0, armour: 0, health: 1, ta: 10, friendly: 1, hero: 1, minions: 1, self: 1, traitsFilter: 610),   // Rally → 己方 Pack
            ScbRow("SW37", 0, "rally", 30, 0, melee: 2, ranged: 0, armour: 0, health: 0, ta: 10, friendly: 1, hero: 1, minions: 1, self: 1, traitsFilter: 610),   // Rally → 己方 Pack
            ScbRow("EC32", 0, "rally", 30, 0, melee: -1, ranged: -1, armour: 0, health: 0, ta: 30),                                                 // Rally → 点定一个敌方 troop：−1 近战 −1 远程（永久）
        };

        /// <summary>B03 波 1 结构化执行次数（只增；Editor 单 owner 灭自证用；⛔ 不参与规则）。</summary>
        public static int StructuredStatCostBuffExecutionsForTest { get; private set; }
        public static void ResetStructuredStatCostBuffForTest() { StructuredStatCostBuffExecutionsForTest = 0; }
        public static int StructuredStatCostBuffCountForTest { get { return _structuredStatCostBuffRows.Length; } }
        public static string[] StructuredStatCostBuffIdsForTest()
        {
            var ids = new string[_structuredStatCostBuffRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredStatCostBuffRows[i].CardId;
            return ids;
        }

        static StructuredStatCostBuffRow FindStructuredStatCostBuffRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredStatCostBuffRows.Length; i++)
                if (string.Equals(_structuredStatCostBuffRows[i].CardId, id, StringComparison.Ordinal)) return _structuredStatCostBuffRows[i];
            return null;
        }

        /// <summary>targetCriteria 逐格等于审计快照（36 格；本族快照只带 Ta/Friendly/Enemy/Hero/Minions/Self/KeywordFilter/TraitsFilter 八格非零，其余必须全 0/空）。</summary>
        static bool ScbCriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredStatCostBuffRow w)
        {
            if (c == null) return false;
            if (c.targetsAffected != w.Ta) return false;
            if (c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != w.EnemyUnits) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeSelf != w.IncludeSelf) return false;
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0) return false;
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != w.KeywordFilter || c.excludeRace != 0) return false;
            if (c.traitsFilter != w.TraitsFilter || c.conditionsFilter != 0 || c.excludeTrait != 0 || c.excludeCondition != 0) return false;
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            return true;
        }

        static readonly HashSet<string> _structuredStatCostBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredStatCostBuffDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredStatCostBuffDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B03-SCB-W1] 白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>B03 波 1 严格形状闸：白名单卡 + live truth 逐字段等于审计快照才 true；否则 false（旧路接管）。</summary>
        static bool TryGetStructuredStatCostBuffPlan(CardDef card, out StructuredStatCostBuffPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredStatCostBuffRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredStatCostBuffDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredStatCostBuffDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredStatCostBuffDrift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredStatCostBuffDrift(card.Id, "ability 级 criteria 非空（带闸门条件的行不归本表）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredStatCostBuffDrift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredStatCostBuffDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredStatCostBuffDrift(card.Id, "ca 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != w.Pa) { NoteStructuredStatCostBuffDrift(card.Id, "playersAffected 漂移 " + lg.playersAffected + "≠" + w.Pa); return false; }
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredStatCostBuffDrift(card.Id, "fm/chance/checkIfCasterInPlay 非零（fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay + "）"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredStatCostBuffDrift(card.Id, "multiplier 非空（动态倍率不归波 1）"); return false; }
            if (!ScbCriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredStatCostBuffDrift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredStatCostBuffDrift(card.Id, "附带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null) { NoteStructuredStatCostBuffDrift(card.Id, "buff 空"); return false; }
            if (b.buffType != 1) { NoteStructuredStatCostBuffDrift(card.Id, "buffType=" + b.buffType + "（波 1 只做 addStats=1）"); return false; }
            if (b.meleeAttackChange != w.Melee || b.rangeAttackChange != w.Ranged || b.armourChange != w.Armour || b.healthChange != w.Health)
            { NoteStructuredStatCostBuffDrift(card.Id, "addStats 四格增量与快照不一致（m=" + b.meleeAttackChange + " r=" + b.rangeAttackChange + " a=" + b.armourChange + " h=" + b.healthChange + "）"); return false; }
            if (w.Melee == 0 && w.Ranged == 0 && w.Armour == 0 && w.Health == 0) return false;
            if (b.costChange != 0 || b.costValueOptions != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0
                || b.randomValueChange != 0) { NoteStructuredStatCostBuffDrift(card.Id, "valueOptions/randomValueChange/costChange 非零（动态值或费用臂不归波 1）"); return false; }
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredStatCostBuffDrift(card.Id, "带 until* 时长旗标（定时撤销不归波 1）"); return false; }
            if (b.extrinsic != 0 || b.extrinsicVariable != 0) { NoteStructuredStatCostBuffDrift(card.Id, "extrinsic/extrinsicVariable 非零（while-in-play 不归波 1）"); return false; }
            if (b.doNotStack != 0 || b.markOfChaosType != 0 || b.permanentBuff != 0 || b.trait != 0 || b.traitValue != 0 || b.newRace != 0
                || b.daemonHostType != 0 || b.mutationType != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredStatCostBuffDrift(card.Id, "doNotStack/markOfChaos/trait/enchantment/permanentBuff 等非零（特殊分类不归波 1）"); return false; }
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)
                || (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)))
            { NoteStructuredStatCostBuffDrift(card.Id, "buff 引用附魔/自定义文本非空"); return false; }
            if (w.Keyword == null)
            {
                if (w.Ca != 30 || w.TriggerNumber != 0 || w.Ta != 30 && w.Ta != 10) { NoteStructuredStatCostBuffDrift(card.Id, "表行通道自相矛盾（tactic）"); return false; }
            }
            else
            {
                if (w.Ca == 40 && w.Ta != 20) { NoteStructuredStatCostBuffDrift(card.Id, "ca40 波 1 只认 targetCriteria.ta=20(self)"); return false; }
                if (w.Ca == 30 && w.Ta != 30 && w.Ta != 10) { NoteStructuredStatCostBuffDrift(card.Id, "ca30 波 1 只认 targetCriteria.ta∈{10,30}"); return false; }
            }
            plan = new StructuredStatCostBuffPlan
            {
                Row = w, Logic = lg, CardId = card.Id, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Keyword = w.Keyword, TacticLane = w.Keyword == null,
            };
            return true;
        }

        static bool ScbKeywordMatchesPlan(string keyword, StructuredStatCostBuffPlan plan)
        {
            if (plan == null || plan.TacticLane || string.IsNullOrEmpty(plan.Keyword) || string.IsNullOrEmpty(keyword)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(plan.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>波 1 关键词入口 owner：白名单卡 + 非战术行 + 该关键词映射到的原版 trigger 名 == 该行 truth trigger。</summary>
        internal static bool StructuredStatCostBuffOwnsKeyword(CardDef card, string keyword)
        {
            StructuredStatCostBuffPlan p;
            return TryGetStructuredStatCostBuffPlan(card, out p) && ScbKeywordMatchesPlan(keyword, p);
        }

        /// <summary>波 1 数值触发入口 owner：白名单卡 + 非战术行 + triggerNumber == 该行 truth trigger。</summary>
        internal static bool StructuredStatCostBuffOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredStatCostBuffPlan p;
            return TryGetStructuredStatCostBuffPlan(card, out p) && !p.TacticLane && p.TriggerNumber == triggerNumber;
        }

        /// <summary>波 1 战术/防御正文入口 owner：白名单里的战术卡（Keyword=null）。</summary>
        internal static bool StructuredStatCostBuffOwnsTacticCard(CardDef card)
        {
            StructuredStatCostBuffPlan p;
            return TryGetStructuredStatCostBuffPlan(card, out p) && p.TacticLane;
        }

        /// <summary>战术正文 body owner：白名单战术行；⚠️ 目标带 Synapse（突触）时整条让回旧路（旧突触复读只认 ResolveOps，避免半结构化/双 owner）。</summary>
        internal static bool StructuredStatCostBuffOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredStatCostBuffOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        /// <summary>
        /// 🆕 会话474 追加（首跑 ASH40 集成缺口）：本波战术行里 truth `targetCriteria.targetsAffected == 10`（allFiltered）的那些，
        /// 原版 PlayAbility/GetTargets 是**自动取全部合格者**（ta10 从不读玩家点定的 targetCard），不需要玩家选靶。
        /// 旧正文 `EffectText.PickTarget` 把某些复数筛选措辞（实测 ASH40 “your Vehicles”）标成了需点定目标，
        /// 会使 `CanPlayTactic` 在进入正文前返回 ErrNoTargetAvailable、结构化执行体永远到不了。
        /// ⇒ 仅当本卡命中 B03 波1 严格形状闸（整条战术正文 owner 已确认）且该行 truth ta=10，才让 PlayCard/CanPlayTactic
        /// 按 truth 把旧 spec 视为「无需点定」；只作用于本表白名单的 ta10 行（ASH40/TAU46/TL73/UM43），不改旧文本解析器、不影响其它卡。
        /// chosen 带 Synapse 时仍与 OwnsTacticBody 同口径返回 false（保持整条让回旧路，不半 owner）。
        /// </summary>
        internal static bool StructuredStatCostBuffTacticIsAutoAll(CardDef card, UnitState chosen)
        {
            StructuredStatCostBuffPlan p;
            if (!TryGetStructuredStatCostBuffPlan(card, out p) || !p.TacticLane || p.Row == null || p.Row.Ta != 10) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        public static bool StructuredStatCostBuffTacticIsAutoAllForTest(CardDef card, UnitState chosen) { return StructuredStatCostBuffTacticIsAutoAll(card, chosen); }
        public static bool StructuredStatCostBuffOwnsKeywordForTest(CardDef card, string keyword) { return StructuredStatCostBuffOwnsKeyword(card, keyword); }
        public static bool StructuredStatCostBuffOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredStatCostBuffOwnsTriggerNumber(card, triggerNumber); }
        public static bool StructuredStatCostBuffOwnsTacticForTest(CardDef card) { return StructuredStatCostBuffOwnsTacticCard(card); }
        public static bool StructuredStatCostBuffOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredStatCostBuffOwnsTacticBody(card, chosen); }

        // ==========================================================================================
        //  目标解算（只在形状闸通过后调用）
        // ==========================================================================================
        /// <summary>
        /// 返回 null = 判不了（不结算），空表 = 无目标。
        ///   ca40 buffSelf：原版只给 abilityData.thisCard ⇒ 载载体自己（不管 targetCriteria 选出谁；本波 ta20=self）。
        ///   ca30 ta30：原版 GetTargets.c:192-207 只放玩家点定的 targetCard（chosen；null ⇒ 空）。
        ///   ca30 ta10：复用 B02 波 3 的 `ResolveStructuredDamageHealWave3Targets`（同一份 TargetCriteriaEval.Matches / EnvActingCriteriaFromTruth /
        ///     PlayOrder 排序 / 残骸与将死过滤；本波无 maxTargets/selectMethod/conditions）。carrier=thisCard 供 includeSelf 判定；战术 carrier=null ⇒ 跳过 includeSelf（与原版 thisCard 为战术卡、不等于任何候选一致）。
        /// </summary>
        static List<UnitState> ScbResolveTargets(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredStatCostBuffPlan plan)
        {
            var w = plan.Row;
            if (w.Ca == 40)
            {
                if (carrier == null) return null;
                return new List<UnitState>(1) { carrier };
            }
            if (w.Ta == 30) return chosen != null ? new List<UnitState>(1) { chosen } : new List<UnitState>();
            if (w.Ta != 10) return null;
            var fake = new StructuredDamageHealWave3Plan
            {
                CardId = plan.CardId, Logic = plan.Logic,
                Row = new StructuredDamageHealWave3Row
                {
                    CardId = plan.CardId, Ta = w.Ta, FriendlyUnits = w.FriendlyUnits, EnemyUnits = w.EnemyUnits,
                    IncludeHero = w.IncludeHero, IncludeMinions = w.IncludeMinions, IncludeRemnants = 0,
                    ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                    KeywordFilter = w.KeywordFilter, ExcludeRace = 0, TraitsFilter = w.TraitsFilter, ExcludeTrait = 0,
                },
            };
            return ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, chosen, fake);
        }

        // ==========================================================================================
        //  落状态：原版 CardScript.AddEffect 的 buffType 1 数值臂（永久 / 固定值 / 无 extrinsic）
        // ==========================================================================================
        /// <summary>
        /// 把一个 addStats 生效到目标（原型：PlayAbility ca30/ca40 → AdjustCardEffect → BattleManager.AddEffect → CardScript.AddEffect case 1）。
        /// 数值已按 NewBuffStat(vo=0) 折好 = truth *Change × fold（本波 fold=1）。
        /// </summary>
        static bool ScbApplyAddStats(BattleContext ctx, UnitState target, StructuredStatCostBuffRow w, int fold, string by)
        {
            if (target == null || target.Card == null || !target.IsAlive) return false;
            int m = w.Melee * fold, r = w.Ranged * fold, a = w.Armour * fold, h = w.Health * fold;
            if (m == 0 && r == 0 && a == 0 && h == 0) return false;
            // AddEffect.c:159-170：残骸只能收「带 healthChange 的 addStats」；只有攻/远/甲的整条拒绝。
            if (target.IsRemnant && h == 0)
            {
                ctx.Log(by + "：'" + target.Name + "' 是残骸 —— 原版 CardScript__AddEffect.c:159-170 只收带 healthChange 的 addStats，本行整条不生效");
                return false;
            }
            bool any = false, atkChanged = false;
            // ① 攻击/远程/生命上限：AddStatMod（同既有 ApplyOneGain 的永久 addStats 落点）。属性名同 UnitState 投影："attack"/"ranged"/"health"。
            if (m != 0) { target.AddStatMod("attack", m, null, extrinsic: false, buffType: 1); any = true; atkChanged = true; }
            if (r != 0) { target.AddStatMod("ranged", r, null, extrinsic: false, buffType: 1); any = true; atkChanged = true; }
            // ② 当前生命：原版 case1 `healthChange != 0`：正数 currentHealth += Δ（不向上夹）；非正夹到 processed 上限（新修饰入账后）。
            if (h != 0)
            {
                if (h >= 1) target.Health += h;
                target.AddStatMod("health", h, null, extrinsic: false, buffType: 1);
                any = true;
            }
            if (h < 0) target.ClampHealthToMax();
            // ③ 护甲：原版 AddArmour（+n，结果 <0 夹 0）。走既有 AddKeyword/RemoveKeyword(armour)，UnitState 内同步 Armor 字段。
            if (a != 0)
            {
                int before = target.Armor;
                int after = Math.Max(0, before + a);
                int delta = after - before;
                if (delta > 0) { target.AddKeyword(KeywordTable.Armour, delta); any = true; }
                else if (delta < 0) { target.RemoveKeyword(KeywordTable.Armour, -delta); any = true; }
            }
            // ④ UpdateFigures → UpdateAttackText：攻/远变化后按当前数值重挑攻击型（既有 ApplyOneGain 同一跳）。
            if (atkChanged) RecomputeCurrentAttackTypeOf(ctx, target);
            return any;
        }

        /// <summary>波 1 普通 ability 行执行体：一次解析目标 → 逐目标落 addStats（全同步；无队列动作、无 RNG）。</summary>
        static int RunStructuredStatCostBuffRow(BattleContext ctx, int owner, UnitState carrier, StructuredStatCostBuffPlan plan, UnitState chosen, string by)
        {
            if (ctx == null || plan == null || plan.Logic == null || plan.Row == null) return 0;
            var w = plan.Row;
            var targets = ScbResolveTargets(ctx, owner, carrier, chosen, plan);
            if (targets == null) { ctx.Log(by + "：目标解算判不了 ⇒ 本行不结算（⛔ 不半执行）"); return 0; }
            // 原型 PlayAbility.c:189-237：本波 multiplier 空 ⇒ local_178=1；fm=0 不放大；ca40 再 × possibleTargets.Count(=1 for ta20)。⇒ fold=1（形状闸已拒 fm≠0/multiplier 非空）。
            int fold = 1;
            int hit = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (ScbApplyAddStats(ctx, targets[i], w, fold, by)) hit++;
            }
            ctx.Log(by + "：`chosenAbility " + w.Ca + "`（" + (w.Ca == 40 ? "buffSelf" : "buffOthers") + " · addStats(1) 固定永久值；结构化 B03 波1）⇒ "
                  + "近战 " + (w.Melee * fold).ToString("+#;-#;0") + " · 远程 " + (w.Ranged * fold).ToString("+#;-#;0") + " · 护甲 " + (w.Armour * fold).ToString("+#;-#;0")
                  + " · 生命 " + (w.Health * fold).ToString("+#;-#;0") + " ⇒ 对 " + hit + "/" + targets.Count + " 个目标生效"
                  + "（原版 `AbilityLogic__PlayAbility.c:1176-1376` + `AdjustCardEffect.c` + `NewBuffStat.c` vo0 + `CardScript__AddEffect.c:331-457`）");
            return hit;
        }

        // ==========================================================================================
        //  三个入口（由 StructuredAbilityPilot 的旧 pilot 未命中处 / EffectResolver 战术正文包装转来）
        // ==========================================================================================
        /// <summary>兵种关键词路（FireTriggerAt → ExecuteStructuredPilotKeyword 未命中旧 15 例/旧 B02 表时转来）。</summary>
        internal static int ExecuteStructuredStatCostBuffKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredStatCostBuffPlan plan;
            if (!TryGetStructuredStatCostBuffPlan(carrier.Card, out plan) || plan.TacticLane || !ScbKeywordMatchesPlan(keyword, plan)) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B03 结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredStatCostBuffExecutionsForTest++;
            return RunStructuredStatCostBuffRow(ctx, owner, carrier, plan, chosen, "结构化B03·" + plan.CardId + "·" + keyword);
        }

        /// <summary>兵种数值触发路（FireTriggerByNumber → ExecuteStructuredPilotTrigger 未命中旧 15 例/旧 B02 表时转来）。</summary>
        internal static int ExecuteStructuredStatCostBuffTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredStatCostBuffPlan plan;
            if (!TryGetStructuredStatCostBuffPlan(carrier.Card, out plan) || plan.TacticLane || plan.TriggerNumber != triggerNumber) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B03 结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredStatCostBuffExecutionsForTest++;
            return RunStructuredStatCostBuffRow(ctx, owner, carrier, plan, target, "结构化B03·" + plan.CardId + "·trigger" + triggerNumber);
        }

        /// <summary>战术/防御卡正文的结构化 addStats：没有载体 UnitState（carrier=null）；owner=出牌方。</summary>
        internal static int RunStructuredStatCostBuffTacticBody(BattleContext ctx, int owner, CardDef card, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredStatCostBuffPlan plan;
            if (!TryGetStructuredStatCostBuffPlan(card, out plan) || !plan.TacticLane) return 0;
            StructuredStatCostBuffExecutionsForTest++;
            return RunStructuredStatCostBuffRow(ctx, owner, null, plan, chosen, by);
        }

        /// <summary>
        /// 战术/防御正文队列体的唯一分叉点（`EffectResolver.PlayTacticBodyDeferred` 原调 B06 包装那一拍改调本方法）。
        /// 命中 B03 波 1 → 结构化 addStats（不再跑正文 op）；未命中/漂移/chosen 带 Synapse → 原样转回 B06 包装（其再转 B02/旧 ResolveOps）。
        /// </summary>
        internal static void RunTacticBodyOpsWithStatCostBuffOwner(BattleContext ctx, int p, CardDef card, List<EffectOp> ops, UnitState chosen,
                                                                   List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            if (StructuredStatCostBuffOwnsTacticBody(card, chosen))
            {
                RunStructuredStatCostBuffTacticBody(ctx, p, card, chosen, "结构化B03·" + (card != null ? (card.Id ?? card.Name) : "?") + "·tactic");
                return;
            }
            RunTacticBodyOpsWithDrawDeckOwner(ctx, p, card, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }
    }
}
