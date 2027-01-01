// StructuredAbility_DamageHeal.cs — 会话 469 · B02「伤害与治疗族」第一批（波 1：固定等值 · 不掷骰 · 目标确定）
//
// 目标：把 truth（cards_truth.json → CardAbilitiesTruth）里的**普通 ability 伤害/治疗行**
//   纳入结构化数据驱动直派：normal ca10 doDamage（247 行）/ ca20 doHeal（60 行）/ ca12 doDamageMultiRandom（4 行）
//   共 311 行 / 261 卡。本文件是**分批竖切**：只接管能用形状闸证明与原版同语义的行；
//   · 波 1：固定等值 · 确定目标 **21 行 / 21 卡**（表 `_structuredDamageHealRows`）；
//   · 波 2a：固定等值 · 多目标/随机取 N/条件筛（`maxTargets` 默认随机裁剪 + conditionsFilter 220/40）**17 行 / 17 卡**（表 `_structuredDamageHealWave2Rows`）；
//   · 波 2b：随机区间 · damageType=5 valueOptions=90（`CardScript.GetAdjustedDamage.c:23-30` 每目标 `GetRandomInt(min,max+1)`）**5 行 / 5 卡**（表 `_structuredDamageHealWave2BRows`）；
//   合计 **43 行 / 43 卡**；其余 268 行一律不抢旧路（照旧 EffectText.Parse → ResolveOps），逐行状态见 `_tmp_view/s469_b02/notes.md`。
//
// ── 原版第一权威（`d:/2/tools/decomp_full/AbilityLogic__PlayAbility.c`，本批现读）────────────────────
//   · ca 10 / 13 doDamage（`:1461-1508`，`case 10 / 0xd`）：
//       damageCriteria(+0x40) 的 valueOptions(+0x10) / min(+0x14) / max(+0x18) → GetValueFromCriteria **算一次**数值；
//       建**一个** DamageInfo → `BattleManager.DealMultiDamage(manager, damageInfo, targets, priority, checkIfCasterInPlay, thisCard, block, fast, 0)`
//       ⇒ 「先算一个值、打整张目标表」。valueOptions==0 且 min==max ⇒ `GetValueFromCriteria.c:32-36` 直接返回 min（**不掷骰**）。
//       `:1489-1494`：valueOptions≠90 且 damageType==5 ⇒ LogError + 把类型清 0（本批不含 damageType≠0）。
//   · ca 20 doHeal（`:1262-1306`，`case 0x14` 支）：
//       healCriteria(+0x48) 的 valueOptions/min/max → GetValueFromCriteria 一次；
//       `*puVar1`（GetTargets 的目标表）`Count < 2` ⇒ `HealOneCharacter(targets[0], …)`，否则 `HealMultipleCharacters(targets, …)`。
//       实际加减血 = `CardScript.Heal` 的四道闸（见 RuleCore.HealUnit doc：amount≤0 / corrupt / min(MaxHealth) 上限 / healed>0 才发事件）。
//   · ca 12 doDamageMultiRandom（`:1511-1627`，`case 0xc`）：**循环** local_178 次，每次重新 GetTargets + GetValueFromCriteria；
//       DamageInfo 的 damageType **强制 = 3**；按目标累计 pendingDamage 后 `DealMultiDamageVariable`。
//       ⇒ 多段随机、目标每段重选、数值每段重算；**不是**本批波 1 的形状，4 行全部未接管。
//
// ── 为什么普通行用本文件的执行体、不直接调 B115 的 RunDoDamageRowOfEnchantment / RunHealRowOfEnchantment ──
//   · B115 那两个执行器是**模板/附魔专用**：载荷来自模板 CardDef 的 `AbilityDamageAt/AbilityHealAt/AbilityTargetCriteriaAt`
//     （`CardDatabase.AttachEnchantmentLogicPayload` 注入）；普通卡的 CardDef 只挂了 `abilityDamage/abilityHeal`，**没有** 36 格 criteria 载体。
//   · B115 的目标解算只覆盖无条件下的 ta 列表；普通行还要处理 `conditionsFilter/excludeCondition` 与 `maxTargets` 随机裁剪（波 2a），
//     且环境/附赠模板的既有行为不能改（B466/B465/B463 回归冻结）。
//   ⇒ 本文件是**普通 ability 行的数据驱动 owner**：自带从 truth DTO 出发的形状闸与目标解算（同一个 `TargetCriteriaEval.Matches`，
//     并显式传 `sideOverride: 所属座位`；候选池 = 双方 Board（含 BoardSpec.WarlordSlot 上的督军）+ 兜底补 WarlordOfSide 去重；
//     `null`（判不了）整行不结算 + Warning，⛔ 不半打），执行仍走同一个唯一伤害口 `Hurt` / 唯一治疗口 `HealUnit`。
//   · B115 一行不改；它的 `EnvActingCriteriaFromTruth` / `TruthCriteriaAbsent` 与本文件的 `PilotTruth*Neutral` 等判据复用同一份。
//
// ── 原语（⛔ 不另造第二套伤害/治疗公式）──────────────────────────────────────────────────────────
//   · 伤害逐目标 → `RuleCore.Hurt`（全引擎唯一伤害入口：护甲/护盾/免疫/易伤/过量/致死/死亡广播全在里面）；
//     参数口径同 B115：`actingCard` = 兵种的触发载体（战术 = null）· `deathType: DeathTypeOfSource(ctx, dmg.Type=0)` · `kind: DamageKind.Spell`。
//   · 治疗逐目标 → `RuleCore.HealUnit`（唯一治疗落地口：0 量 / corrupt / MaxHealth 封顶 / EvtKind.Heal / 成就计数）。
//   · 数值：形状闸已证 `valueOptions == 0 ∧ min == max` ⇒ 原版 `GetValueFromCriteria.c:32-36` 直接返回 min、不掷骰 ⇒ 值 = truth 的 min（= plan.Amount）。
//   · 目标筛选：`TargetCriteriaEval.Matches`（= FilterMethods.CheckIfMeetsCriteria 的唯一实现）+ `EnvActingCriteriaFromTruth`（truth CriteriaDto → CountSetSpec，复用 B115 的逐格映射）。
//
// ── owner 判定（单 owner，禁双跑）──────────────────────────────────────────────────────────────
//   · 兵种（关键词路）：`RuleCore.FireTriggerAt` 的 `structuredPilotOwned` 扩为
//       `StructuredPilotOwnsKeyword || StructuredDamageHealOwnsKeyword` → `FireTriggerDeferred` → `ExecuteStructuredPilotKeyword`
//       → 本文件 `ExecuteStructuredDamageHealKeyword`。关键词是否归属由 `TriggerNameOfKeyword(keyword)` 与该行 truth trigger 名比对。
//   · 兵种（数值路）：`EffectResolver.FireTriggerByNumberWithSink` 的 `pilotOwned` 扩为
//       `StructuredPilotOwnsTriggerNumber || StructuredDamageHealOwnsTriggerNumber` → `ExecuteStructuredPilotTrigger` → 本文件。
//   · 战术/防御（正文路）：`PlayTacticBodyDeferred` 的 `ResolveOps` 调用改经 `RunTacticBodyOpsWithDamageHealOwner`；
//       命中本表 → 结构化执行、**不再**跑 ResolveOps；未命中 → 逐字旧路。（`chosen` 带 Synapse 时不行使结构化：突触重复走的就是旧 ops，保持单 owner。）
//   · 旧路让位由旗标在入队那一刻决定；一旦 owned，`FireTriggerDeferred` 不再 `ResolveOps`，战术体不再 `ResolveOps` ⇒ 不存在两条都跑。
//
// ── 本批表（21 行 / 21 卡；全部：官方主池、truth 恰 1 个 ability、恰 1 行 logic、无任何 ab 级额外条件）────────────
//   固定等值（min==max、valueOptions=0、ca10 另须 damageType=0；**truth 同一行若还带 heal/damage 另一格载荷则不纳**，如 UM89 的 heal{2,2} 未接管），
//   无 sibling 载荷（buff/handBuff/manaBuff/summon/multiplier 全空）。目标表只有**确定**形状（无随机、无筛选条件）：
//     ta=20 self（载体自己）· ta=30 target（调用方点定）· ta=130 enemyHero（敌方督军）·
//     ta=10 且 criteria 只声明「全体敌人（含督军/随从/残骸）」「全体敌方随从（不含督军/残骸）」或「双方全体（含双方督军/随从/残骸）」。
//   任何一行若以后 truth 形状漂移（多一个字段/值变了/目标筛变了），`TryGetStructuredDamageHealPlan` 返回 false ⇒ 自动回落旧路并出声。
//
// ── 灭自证（改哪一句会红 → Editor/B469_DamageHeal_Assert.cs）────────────────────────────────────
//   · 删表行 / 把 `StructuredDamageHealOwnsKeyword` 的 trigger 名比对去掉 → 对应 DATA/正例红；
//   · 把 `StructuredDamageHealOwnsTacticBody` 改成恒 false → 战术正例的 DH 计数 0 红；恒 true（不看表）→ 非表战术被抢 ⇒ 负例红；
//   · 把 `ResolveStructuredDamageHealTargets` 的 ta10 换回不带 sideOverride 的 B115 路 → UM71/AM57/UM38 的「己方督军不得掉血」断言红；
//   · 把 `RunTacticBodyOpsWithDamageHealOwner` 改回直接 ResolveOps → 战术计数 0 红；
//   · 让旧路也跑 → DH 计数/生命读数翻倍 ⇒ 单 owner 断言红。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>一行已审计的「固定等值伤害/治疗」truth 形状。字段值来自 live cards_truth 的审计快照（s469 B02 盘点）。</summary>
        sealed class StructuredDamageHealRow
        {
            public string CardId;
            public int TriggerNumber;
            /// <summary>关键词路的关键词；`null` = 战术/防御正文路（无关键词）。</summary>
            public string Keyword;
            public int Ca;
            public int Amount;
            public int Ta;
            public int FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants;
            /// <summary>波 2a 目标筛：truth targetCriteria 的 conditionsFilter / excludeCondition / maxTargets / targetSelectMethod（波 1 行全 0）。</summary>
            public int ConditionsFilter, ExcludeCondition, MaxTargets, TargetSelectMethod;
            /// <summary>波 2b 伤害载荷：maxAmount（固定值行=Amount）· damageType · valueOptions（波1/2a 全为 0/0/Amount）。</summary>
            public int MaxAmount, DamageType, ValueOptions;
        }

        internal sealed class StructuredDamageHealPlan
        {
            public string CardId;
            public int TriggerNumber;
            public int Ca;
            public int Amount;
            public string Keyword;
            public bool TacticLane;
            public int AbilityIndex;
            public int LogicIndex;
            public int MaxAmount;
            public int DamageType;
            public int ValueOptions;
            public CardAbilitiesTruth.LogicDto Logic;
        }

        static StructuredDamageHealRow DhRow(string id, int trigger, string keyword, int ca, int amount, int ta,
                                             int friendly = 0, int enemy = 0, int hero = 0, int minions = 0, int remnants = 0,
                                             int cond = 0, int excludeCond = 0, int maxTargets = 0, int selectMethod = 0,
                                             int maxAmount = -1, int damageType = 0, int valueOptions = 0)
        {
            return new StructuredDamageHealRow
            {
                CardId = id, TriggerNumber = trigger, Keyword = keyword, Ca = ca, Amount = amount, Ta = ta,
                FriendlyUnits = friendly, EnemyUnits = enemy, IncludeHero = hero, IncludeMinions = minions, IncludeRemnants = remnants,
                ConditionsFilter = cond, ExcludeCondition = excludeCond, MaxTargets = maxTargets, TargetSelectMethod = selectMethod,
                MaxAmount = maxAmount < 0 ? amount : maxAmount, DamageType = damageType, ValueOptions = valueOptions,
            };
        }

        /// <summary>
        /// 波 1 白名单（21 行；逐行 = truth 形状 + 入口通道的审计快照）。
        /// ⛔ 别按名字/前缀批量放行：新增一行必须先给出同等形状证据并更新 `_tmp_view/s469_b02/notes.md`。
        /// </summary>
        static readonly StructuredDamageHealRow[] _structuredDamageHealRows =
        {
            // ── ca 20 doHeal · 固定值 · 自身 / 点定友方 ─────────────────────────────────────────────
            DhRow("6e4f9040e8cc59641a32f29e33ea4cbc", 580, KeywordTable.Strike, 20, 3, 20),   // Tyrnak and Fenrir · Strike: Heals 3
            DhRow("AM70",  0, KeywordTable.Rally, 20, 2, 30),                                   // Scion Medic · Rally: Heal 2 to a friendly unit
            DhRow("BL14", 580, KeywordTable.Strike, 20, 2, 20),                                 // Daemon Blade Legionary · Strike: Heals 2
            DhRow("TL28", 580, KeywordTable.Strike, 20, 4, 20),                                 // Haruspex · Strike: Heals 4
            DhRow("UM23", 145, KeywordTable.Codex, 20, 3, 20),                                  // Bladeguard Lieutenant · Codex: Heals 3
            // ── ca 10 doDamage · 固定值 · 点定 / 敌方督军 ─────────────────────────────────────────
            DhRow("AM71", 120, KeywordTable.Slay, 10, 3, 130),                                  // Tempestus Aquilon · Slay: Deal 3 to enemy Warlord
            DhRow("BL68",   0, KeywordTable.Rally, 10, 1, 30),                                  // Zealot Legionary · Rally: Deal 1 to an enemy
            DhRow("BL70",   0, KeywordTable.Rally, 10, 4, 30),                                  // Veteran Havoc · Deal 4 to an enemy troop
            DhRow("EC11", 120, KeywordTable.Slay, 10, 2, 130),                                  // Flawless Blade · Slay: Deal 2 to enemy Warlord
            DhRow("SAU65",  0, KeywordTable.Rally, 10, 3, 30),                                  // Royal Warden · Rally: Deal 3 to an enemy
            DhRow("TAU33",  0, KeywordTable.Rally, 10, 2, 30),                                  // Razorshark Fighter · Deal 2 damage
            DhRow("TAU69",  0, KeywordTable.Rally, 10, 2, 30),                                  // Krootox Rider · Rally: Deal 2 to an enemy
            DhRow("TL22",   0, KeywordTable.Rally, 10, 3, 30),                                  // Hive Crone · Deal 3 to an enemy
            DhRow("UM24", 145, KeywordTable.Codex, 10, 3, 130),                                 // Lieutenant Calsius · Codex: Deal 3 to enemy Warlord
            // ── ca 10 doDamage · 固定值 · ta=10 确定全体（无 maxTargets / 无条件 / 无筛选）────────────
            DhRow("UM71", 145, KeywordTable.Codex, 10, 1, 10, friendly: 0, enemy: 1, hero: 1, minions: 1, remnants: 1),   // Storm Speeder Hailstrike · Codex: Deal 1 to all enemies
            // ── 战术 / 防御正文路（Keyword=null）：PlayTacticBodyDeferred 的结构化分支 ────────────────
            DhRow("AM57", 0, null, 10, 10, 10, friendly: 0, enemy: 1, hero: 0, minions: 1, remnants: 0),   // Godspear Warhead · Deal 10 damage to all enemy troops（truth：仅随从，不含督军/残骸）
            DhRow("EC43", 0, null, 10, 1, 10, friendly: 1, enemy: 1, hero: 1, minions: 1, remnants: 1),   // Plains of Excess · Deal 1 damage to all units
            DhRow("EC53", 0, null, 10, 7, 10, friendly: 1, enemy: 1, hero: 1, minions: 1, remnants: 1),   // Rapturous Ruination · Deal 7 damage to all units
            DhRow("TAU44", 0, null, 10, 3, 30),                                                          // Pulse Onslaught · Deal 3 damage
            DhRow("TAU54", 0, null, 10, 5, 30),                                                          // Razorshark Strike · Deal 5 damage to an enemy troop
            DhRow("UM38", 0, null, 10, 2, 10, friendly: 0, enemy: 1, hero: 1, minions: 1, remnants: 1),   // Stormraven · Deal 2 damage to all enemies
        };

        /// <summary>
        /// 波 2a 白名单（17 行 / 17 卡）：固定等值（min==max、vo0、ca10 type0）但目标表是
        /// 「按 truth 36 格筛选 → 若候选数 > maxTargets 则按原版 `GetTargets.c:1249-1273` default 支随机取 maxTargets 个（逐个 `GetRandomInt(0,Count)` + RemoveAt）」。
        /// 目标筛只用原版已建模的条件：`conditionsFilter=220 excludeCondition=1`（排除将死/已死）、`conditionsFilter=40`（已受伤）。
        /// `targetSelectMethod` 必须为 0（default 随机支）；ta=30 行按原版 `GetTargets.c:192-207` 直接取调用方点定目标（其余 criteria 不参与筛选/裁剪）。
        /// 纳入前逐行核对 cards_truth 原始形状（见 `_tmp_view/s469_b02/notes.md` §2b）；形状漂移同样自动回落旧路。
        /// </summary>
        static readonly StructuredDamageHealRow[] _structuredDamageHealWave2Rows =
        {
            // ── 随机取 N · 全体敌人（含督军/随从/残骸） ─────────────────────────────────────────────
            DhRow("SAU25", 560, KeywordTable.Artifice, 10, 1, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 4),   // Hexmark Destroyer · Artifice: Deal 1 to 4 random enemies
            DhRow("GSC38", 680, KeywordTable.Uprising, 10, 5, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 1),   // Cult Leman Russ · Uprising: Deal 5 to a random enemy
            DhRow("GSC6",  680, KeywordTable.Uprising, 10, 1, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 1),   // Neophyte Initiate · Deal 1 to a random enemy
            DhRow("SAU26", 560, KeywordTable.Artifice, 10, 3, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 1),   // Plasmancer · Artifice: Deal 3 to a random enemy
            DhRow("SAU6",  560, KeywordTable.Artifice, 10, 1, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 1),   // Tesla Immortal · Deal 1 to a random enemy
            DhRow("UM55",  145, KeywordTable.Codex,    10, 2, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 1),   // Sternguard Sergeant · Codex: Deal 2 to a random enemy
            DhRow("DA17",  690, KeywordTable.Teleport, 10, 2, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 3),   // Deathwing Terminator · Teleport: Deal 2 to three random enemies
            // ── 随机取 N · 仅敌方随从 / 限定兵种 ────────────────────────────────────────────────────
            DhRow("UM56",  145, KeywordTable.Codex,    10, 1, 10, enemy: 1, minions: 1, cond: 220, excludeCond: 1, maxTargets: 1),                          // Intercessor Sergeant · Codex: Deal 1 to a random enemy troop
            DhRow("UM59",  145, KeywordTable.Codex,    10, 3, 10, enemy: 1, minions: 1, cond: 220, excludeCond: 1, maxTargets: 1),                          // Stormtalon · Deal 3 to a random enemy troop
            DhRow("DA60",    0, null,                  10, 2, 10, enemy: 1, minions: 1, cond: 220, excludeCond: 1, maxTargets: 1),                          // Defensive Turrets · Deal 2 to a random enemy troop
            // ── 随机取 N · 无 conditions ───────────────────────────────────────────────────────────
            DhRow("7a01882fe4610244292d16b15f4b873e", 0, null, 10, 1, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, maxTargets: 3),                        // Living Lightning · Deal 1 to three random enemies
            DhRow("DA54",    0, null,                  10, 3, 10, enemy: 1, hero: 1, minions: 1, maxTargets: 3),                                             // Unwavering Zeal · Deal 3 to three random enemies
            DhRow("AM61",    0, null,                  10, 1, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 3),    // Defence Batteries · Deal 1 to three random enemies
            // ── ca20 治疗 · 已受伤的己方单位（含己方督军/随从），无随机 ─────────────────────────────
            DhRow("SAU42",   0, null,                  20, 3, 10, friendly: 1, hero: 1, minions: 1, cond: 40),                                                // Relentless Advance · Heal 3 to your damaged units
            // ── ta=30 target · 额外 criteria 不参与（原版 GetTargets.c:192-207 直接取调用方点定目标）──────
            DhRow("UM1",     0, KeywordTable.Rally,    10, 1, 30, enemy: 1, hero: 1, minions: 1, maxTargets: 1),                                             // Scout · Rally: Deal 1 to an enemy
            DhRow("UM11",    0, KeywordTable.Rally,    10, 2, 30, enemy: 1, hero: 1, minions: 1, maxTargets: 1),                                             // 7th Company Bike · Rally: Deal 2 to an enemy
            DhRow("UM30",    0, KeywordTable.Rally,    10, 8, 30, enemy: 1, minions: 1, maxTargets: 1),                                                       // Repulsor Executioner · Rally: Deal 8 to an enemy troop
        };

        /// <summary>
        /// 波 2b 白名单（5 行 / 5 卡）：**随机区间伤害** `damageType=5, valueOptions=90, min<max`。
        /// 原版依据：`AbilityLogic__GetValueFromCriteria.c` opt90 返回 min；`CardScript__GetAdjustedDamage.c:23-30`
        ///   的掩码 `0x1420`（bit5/10/12）⇒ type5 命中：每次 `BattleManager.GetRandomInt(min, max+1)` 重新掷（[min,max] 双闭）；
        ///   `PlayAbility.c:1461-1508` 建一个 DamageInfo → `DealMultiDamage` 逐目标调 GetAdjustedDamage ⇒ **每个目标独立掷一次**，不是整表共享一个值。
        /// 形状闸另要求：单 ability/单 logic、纯 damage（无 sibling/ab 级 extras）、目标筛只含已建模项（含波2a的 cond220/maxTargets）。
        /// 未纳：SW30（traitsFilter=1260 hunt mark，夹具/目标状态未证）；其余 type5 行带 sibling/多 ability/ability 闸，留旧路。
        /// </summary>
        static readonly StructuredDamageHealRow[] _structuredDamageHealWave2BRows =
        {
            // 指定单体（敌方督军）
            DhRow("BL15", 580, KeywordTable.Strike, 10, 3, 130, maxAmount: 5, damageType: 5, valueOptions: 90),                                                // Master of Executions · Strike: Deal 3-5 to enemy Warlord
            // 全体敌人（含督军/随从/残骸）：每目标独立 2-3
            DhRow("SAU51",  0, null, 10, 2, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, maxAmount: 3, damageType: 5, valueOptions: 90),                    // Scythe Assault · Deal 2-3 to all enemies
            // Codex：全体敌人，每目标独立 1-2
            DhRow("UM28", 145, KeywordTable.Codex, 10, 1, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, maxAmount: 2, damageType: 5, valueOptions: 90),      // Redemptor Dreadnought · Codex: Deal 1-2 to all enemies
            // 随机取 3（敌全部候选）：每目标独立 3-6
            DhRow("BL53",   0, null, 10, 3, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, maxTargets: 3, maxAmount: 6, damageType: 5, valueOptions: 90),    // Heldrake Strike · Deal 3-6 to three random enemies
            // Mob：随机取 1（cond220 排除将死）：1-2
            DhRow("GOF9", 300, KeywordTable.Mob, 10, 1, 10, enemy: 1, hero: 1, minions: 1, remnants: 1, cond: 220, excludeCond: 1, maxTargets: 1, maxAmount: 2, damageType: 5, valueOptions: 90),   // Shoota Boy · Mob: Deal 1-2 to a random enemy
        };

        /// <summary>结构化伤害/治疗真实执行次数（只增；Editor 单 owner 灭自证用；⛔ 不参与规则）。</summary>
        public static int StructuredDamageHealExecutionsForTest { get; private set; }
        public static void ResetStructuredDamageHealForTest() { StructuredDamageHealExecutionsForTest = 0; StructuredDamageHealWave3ExecutionsForTest = 0; StructuredDamageHealWave4ExecutionsForTest = 0; }   // 🆕 会话473 波3：一并复位波3计数（定义在 StructuredAbility_DamageHealWave3.cs）；🆕 会话474 波4：一并复位波4计数（StructuredAbility_DamageHealWave4.cs）

        /// <summary>波 1 表白名单张数（Editor/B469 旧断言用它对照 Matrix=21；⛔ 不参与规则）。</summary>
        public static int StructuredDamageHealWhitelistCountForTest { get { return _structuredDamageHealRows.Length; } }

        /// <summary>波 1 白名单卡 id 快照（Editor/B469 用来逐行验 owner；⛔ 不参与规则）。</summary>
        public static string[] StructuredDamageHealIdsForTest()
        {
            return DhIdsOf(_structuredDamageHealRows);
        }

        /// <summary>波 2a 白名单张数（Editor/B469_Wave2 用；⛔ 不参与规则）。</summary>
        public static int StructuredDamageHealWave2CountForTest { get { return _structuredDamageHealWave2Rows.Length; } }
        /// <summary>波1+波2a 合计（B469_Wave2 的 `AllCount=38` 保持原口径；含波2b 的总数看 TotalCount）。</summary>
        public static int StructuredDamageHealAllCountForTest { get { return _structuredDamageHealRows.Length + _structuredDamageHealWave2Rows.Length; } }
        public static string[] StructuredDamageHealWave2IdsForTest() { return DhIdsOf(_structuredDamageHealWave2Rows); }
        /// <summary>波 2b（type5/vo90 随机区间）张数 / id 快照 / 全部三表合计（⛔ 不参与规则）。</summary>
        public static int StructuredDamageHealWave2BCountForTest { get { return _structuredDamageHealWave2BRows.Length; } }
        public static int StructuredDamageHealTotalCountForTest { get { return _structuredDamageHealRows.Length + _structuredDamageHealWave2Rows.Length + _structuredDamageHealWave2BRows.Length; } }
        public static string[] StructuredDamageHealWave2BIdsForTest() { return DhIdsOf(_structuredDamageHealWave2BRows); }

        static string[] DhIdsOf(StructuredDamageHealRow[] rows)
        {
            var ids = new string[rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = rows[i].CardId;
            return ids;
        }

        static StructuredDamageHealRow FindStructuredDamageHealRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int pass = 0; pass < 3; pass++)
            {
                var rows = pass == 0 ? _structuredDamageHealRows : (pass == 1 ? _structuredDamageHealWave2Rows : _structuredDamageHealWave2BRows);
                for (int i = 0; i < rows.Length; i++)
                    if (string.Equals(rows[i].CardId, id, StringComparison.Ordinal)) return rows[i];
            }
            return null;
        }

        /// <summary>truth 的 logic 级 targetCriteria 必须与审计快照逐格一致：其余 30+ 格全 0/空（不做隐式筛选/随机）。</summary>
        static bool DhCriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredDamageHealRow w)
        {
            if (c == null) return false;
            if (c.targetsAffected != w.Ta) return false;
            if (c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != w.EnemyUnits) return false;
            if (c.includeHero != w.IncludeHero || c.includeMinions != w.IncludeMinions || c.includeRemnants != w.IncludeRemnants) return false;
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0) return false;
            if (c.includeSelf != 0 || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0) return false;
            if (c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return false;
            if (c.traitsFilter != 0 || c.excludeTrait != 0) return false;
            if (c.conditionsFilter != w.ConditionsFilter || c.excludeCondition != w.ExcludeCondition) return false;
            if (c.maxTargets != w.MaxTargets || c.targetSelectMethod != w.TargetSelectMethod) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            return true;
        }

        static readonly HashSet<string> _structuredDamageHealDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredDamageHealShapeDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredDamageHealDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B02-DH] 结构化伤害/治疗白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        static void NoteStructuredDamageHealTargetGap(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredDamageHealDriftNoted.Add("tg|" + cardId)) return;
            UnityEngine.Debug.LogWarning("[B02-DH] 结构化伤害/治疗白名单卡「" + cardId + "」目标筛选判不了（" + why
                + "）⇒ 本行不结算（⛔ 不把判不了当放行）。");
        }

        /// <summary>严格形状闸：白名单卡 + live truth 逐字段等于审计快照才返回 true；否则 false（旧路接管）。</summary>
        static bool TryGetStructuredDamageHealPlan(CardDef card, out StructuredDamageHealPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredDamageHealRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredDamageHealShapeDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredDamageHealShapeDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredDamageHealShapeDrift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredDamageHealShapeDrift(card.Id, "ability 级 criteria 非空（本批不接管带闸门条件的行）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredDamageHealShapeDrift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredDamageHealShapeDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredDamageHealShapeDrift(card.Id, "ca 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredDamageHealShapeDrift(card.Id, "pa/fm/chance/checkIfCasterInPlay 非零"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredDamageHealShapeDrift(card.Id, "multiplier 非空"); return false; }
            if (!DhCriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredDamageHealShapeDrift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredDamageHealShapeDrift(card.Id, "附带非本族载荷（buff/handBuff/manaBuff/summon）"); return false; }
            if (w.Ca == 10)
            {
                var d = lg.damage;
                if (d == null || d.valueOptions != w.ValueOptions || d.damageType != w.DamageType || d.minDamage != w.Amount || d.maxDamage != w.MaxAmount || !PilotTruthHealNeutral(lg.heal))
                { NoteStructuredDamageHealShapeDrift(card.Id, "damage 载荷与快照不一致（type=" + w.DamageType + " vo=" + w.ValueOptions + " min/max=" + w.Amount + "/" + w.MaxAmount + "；且不得有同行 heal 附加载荷）"); return false; }
            }
            else if (w.Ca == 20)
            {
                var h = lg.heal;
                if (h == null || h.valueOptions != 0 || h.minValue != w.Amount || h.maxValue != w.Amount || !PilotTruthDamageNeutral(lg.damage))
                { NoteStructuredDamageHealShapeDrift(card.Id, "heal 载荷与快照不一致（需 vo0/min=max=Amount 且无同行 damage 附加载荷）"); return false; }
            }
            else { NoteStructuredDamageHealShapeDrift(card.Id, "ca 不在本批表"); return false; }
            plan = new StructuredDamageHealPlan
            {
                CardId = card.Id, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Amount = w.Amount, Keyword = w.Keyword,
                TacticLane = w.Keyword == null, AbilityIndex = 0, LogicIndex = 0,
                MaxAmount = w.MaxAmount, DamageType = w.DamageType, ValueOptions = w.ValueOptions, Logic = lg,
            };
            return true;
        }

        static bool StructuredDamageHealKeywordMatchesPlan(string keyword, StructuredDamageHealPlan plan)
        {
            if (plan == null || plan.TacticLane || string.IsNullOrEmpty(plan.Keyword) || string.IsNullOrEmpty(keyword)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(plan.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>关键词入口 owner：白名单卡 + 该关键词映射到的原版 trigger 名 == 该行 truth trigger。</summary>
        internal static bool StructuredDamageHealOwnsKeyword(CardDef card, string keyword)
        {
            StructuredDamageHealPlan p;
            // 🆕 会话473 波3：旧三表未命中时报波3自己的严格形状闸（`StructuredAbility_DamageHealWave3.cs`）；两表卡 id 互斥。
            return (TryGetStructuredDamageHealPlan(card, out p) && StructuredDamageHealKeywordMatchesPlan(keyword, p))
                || StructuredDamageHealWave3OwnsKeyword(card, keyword);
        }

        /// <summary>数值触发入口 owner：白名单卡 + triggerNumber == 该行 truth trigger（战术/防御行不接数值路）。</summary>
        internal static bool StructuredDamageHealOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredDamageHealPlan p;
            return (TryGetStructuredDamageHealPlan(card, out p) && !p.TacticLane && p.TriggerNumber == triggerNumber)
                || StructuredDamageHealWave3OwnsTriggerNumber(card, triggerNumber);   // 🆕 会话473 波3
        }

        /// <summary>战术/防御正文入口 owner：白名单里的战术/防御卡（Keyword=null）。</summary>
        internal static bool StructuredDamageHealOwnsTacticCard(CardDef card)
        {
            StructuredDamageHealPlan p;
            return (TryGetStructuredDamageHealPlan(card, out p) && p.TacticLane)
                || StructuredDamageHealWave3OwnsTacticCard(card);   // 🆕 会话473 波3
        }

        /// <summary>正文入口带 chosen 的版本：chosen 带 Synapse 时突触重复仍走旧 ops ⇒ 本次不行使结构化，保持单 owner。</summary>
        internal static bool StructuredDamageHealOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredDamageHealOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        public static bool StructuredDamageHealOwnsKeywordForTest(CardDef card, string keyword) { return StructuredDamageHealOwnsKeyword(card, keyword); }
        public static bool StructuredDamageHealOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredDamageHealOwnsTriggerNumber(card, triggerNumber); }
        public static bool StructuredDamageHealOwnsTacticForTest(CardDef card) { return StructuredDamageHealOwnsTacticCard(card); }

        /// <summary>
        /// 普通 ability 行的目标解算（只在形状闸通过后调用；无随机、无条件筛、无 maxTargets）。
        /// ta=20 self → 载体；ta=30 target → 调用方点定；ta=120/130 → 己方/敌方督军；
        /// ta=10 → 双方棋盘 + 双方督军，逐个交 `TargetCriteriaEval.Matches(..., sideOverride: 所属座位)`。
        /// 返回 `null` = 有候选判不了 ⇒ 调用方整行不结算（⛔ 不半打、不把判不了当放行）。
        /// </summary>
        static List<UnitState> ResolveStructuredDamageHealTargets(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredDamageHealPlan plan)
        {
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || plan == null || plan.Logic == null) return null;
            int ta = plan.Logic.targetCriteria != null ? plan.Logic.targetCriteria.targetsAffected : -1;
            switch (ta)
            {
                case 20: return carrier != null ? new List<UnitState>(1) { carrier } : new List<UnitState>();
                case 30: return chosen != null ? new List<UnitState>(1) { chosen } : new List<UnitState>();
                case 120: { var w = WarlordOfSide(ctx, owner); return w != null ? new List<UnitState>(1) { w } : new List<UnitState>(); }
                case 130: { var w = WarlordOfSide(ctx, 1 - owner); return w != null ? new List<UnitState>(1) { w } : new List<UnitState>(); }
                case 10: break;
                default: NoteStructuredDamageHealTargetGap(plan.CardId, "ta=" + ta + " 不在本批形状闸"); return null;
            }
            var tc = plan.Logic.targetCriteria;
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { NoteStructuredDamageHealTargetGap(plan.CardId, "criteria 映射为空"); return null; }
            // 波 2a：conditionsFilter / excludeCondition（形状闸已核过只可能是表内快照值：220/排除将死 或 40/已受伤）。
            CardDef.ConditionSpec cond = null;
            if (tc.conditionsFilter != 0 || tc.excludeCondition != 0)
                cond = new CardDef.ConditionSpec { Ability = plan.AbilityIndex, Logic = plan.LogicIndex, Role = "target", Condition = tc.conditionsFilter, Exclude = tc.excludeCondition != 0 };
            var seen = new List<UnitState>(12);
            var kept = new List<UnitState>(8);
            bool unable = false; string gap = null;
            // 次序对齐 B115 AllUnitsBothSides：己方棋盘 → 敌方棋盘 → 己方督军 → 敌方督军。
            int[] seats = { owner, 1 - owner };
            for (int si = 0; si < 2 && !unable; si++)
            {
                var ps = ctx.Players[seats[si]];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || !u.IsAlive || seen.Contains(u)) continue;
                    seen.Add(u);
                    string g;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, u, cond, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                    if (ok == null) { unable = true; gap = g; break; }
                    if (ok.Value) kept.Add(u);
                }
            }
            for (int si = 0; si < 2 && !unable; si++)
            {
                var w = WarlordOfSide(ctx, seats[si]);
                if (w == null || !w.IsAlive || seen.Contains(w)) continue;
                seen.Add(w);
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, w, cond, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                if (ok == null) { unable = true; gap = g; break; }
                if (ok.Value) kept.Add(w);
            }
            if (unable) { NoteStructuredDamageHealTargetGap(plan.CardId, gap ?? "TargetCriteriaEval.Matches 返回 null"); return null; }
            // 波 2a：maxTargets 裁剪。原版 `GetTargets.c:1164-1273`：仅当 `maxTargets >= 1 ∧ 候选数 > maxTargets` 才裁；
            //   targetSelectMethod 走 default 支（0）：循环 maxTargets 次，每次 `GetRandomInt(0, 当前个数)` 取一个并从候选移除（与 B115 同一算式）。
            int maxT = set.MaxTargets;
            if (maxT > 0 && kept.Count > maxT)
            {
                if (set.TargetSelectMethod != 0)
                {
                    NoteStructuredDamageHealTargetGap(plan.CardId, "maxTargets=" + maxT + " 且 targetSelectMethod=" + set.TargetSelectMethod + " 未实现（本表形状闸不含此形状）");
                    return null;
                }
                var copy = new List<UnitState>(kept);
                kept.Clear();
                for (int i = 0; i < maxT && copy.Count > 0; i++)
                {
                    int idx = ctx.GetRandomInt(0, copy.Count);   // 原版 `GetTargets.c:1258` BattleManager.GetRandomInt(0, list.Count)
                    kept.Add(copy[idx]);
                    copy.RemoveAt(idx);
                }
            }
            return kept;
        }

        /// <summary>单位关键词路 fallback（由 StructuredAbilityPilot.ExecuteStructuredPilotKeyword 在白名单 15 例未命中时转来）。</summary>
        internal static int ExecuteStructuredDamageHealKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredDamageHealPlan plan;
            if (TryGetStructuredDamageHealPlan(carrier.Card, out plan) && StructuredDamageHealKeywordMatchesPlan(keyword, plan))
                return RunStructuredDamageHealPlan(ctx, carrier, plan, chosen, "结构化·" + plan.CardId + "·" + keyword);
            // 🆕 会话473 波3：旧三表未命中 ⇒ 交波3执行体（自己的严格形状闸；不归它管的返回 0，与原行为一致）。
            return ExecuteStructuredDamageHealWave3Keyword(ctx, carrier, keyword, chosen);
        }

        /// <summary>单位数值触发路 fallback（由 ExecuteStructuredPilotTrigger 转来）。</summary>
        internal static int ExecuteStructuredDamageHealTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredDamageHealPlan plan;
            if (TryGetStructuredDamageHealPlan(carrier.Card, out plan) && !plan.TacticLane && plan.TriggerNumber == triggerNumber)
                return RunStructuredDamageHealPlan(ctx, carrier, plan, target, "结构化·" + plan.CardId + "·trigger" + triggerNumber);
            // 🆕 会话473 波3
            return ExecuteStructuredDamageHealWave3Trigger(ctx, carrier, triggerNumber, acting, target);
        }

        static int RunStructuredDamageHealPlan(BattleContext ctx, UnitState carrier, StructuredDamageHealPlan plan, UnitState chosen, string by)
        {
            if (ctx == null || carrier == null || plan == null || carrier.Card == null) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B02 结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredDamageHealExecutionsForTest++;
            return RunStructuredDamageHealRow(ctx, owner, carrier, plan, chosen, actingCard: carrier, by: by);
        }

        /// <summary>普通 ability 行的伤害/治疗执行体：数值 = truth 固定值；逐目标走唯一 `Hurt` / `HealUnit`。</summary>
        static int RunStructuredDamageHealRow(BattleContext ctx, int owner, UnitState carrier, StructuredDamageHealPlan plan, UnitState chosen, UnitState actingCard, string by)
        {
            var targets = ResolveStructuredDamageHealTargets(ctx, owner, carrier, chosen, plan);
            if (targets == null || targets.Count == 0) return 0;
            int amount = plan.Amount;
            if (plan.Ca == 10)
            {
                // 波 2b：type5 ∧ vo90 ⇒ 每个目标单独 `GetRandomInt(min, max+1)`（原版 `CardScript__GetAdjustedDamage.c:23-30` 的 0x1420 掩码）；
                // 其余已接管行（type0 vo0 min==max）不掷骰。`deathType` 口径同 B115：`DeathTypeOfSource(ctx, dmg.Type)`。
                bool rollPerTarget = plan.DamageType == 5 && plan.ValueOptions == 90;
                int lo = plan.Amount, hi = plan.MaxAmount; if (hi < lo) hi = lo;
                int hits = 0;
                for (int i = 0; i < targets.Count; i++)
                {
                    var t = targets[i];
                    if (t == null || !t.IsAlive) continue;
                    int v = (rollPerTarget && hi > lo) ? ctx.GetRandomInt(lo, hi + 1) : lo;
                    Hurt(ctx, t, v, by + "·伤害", actingCard: actingCard, deathType: DeathTypeOfSource(ctx, plan.DamageType), kind: DamageKind.Spell);
                    hits++;
                }
                ctx.Log(by + "：`chosenAbility 10`（doDamage，truth 结构化·" + (rollPerTarget ? ("随机区间 type5/vo90 [" + lo + "," + hi + "] 每目标独立掷") : "固定值") + "）⇒ 对 " + hits + "/" + targets.Count + " 张结算"
                      + (rollPerTarget ? "" : "各 " + amount + " 点伤害") + "（原版 `AbilityLogic__PlayAbility.c:1461-1508` + `CardScript__GetAdjustedDamage.c:23-30`；伤害口 = `RuleCore.Hurt`）");
                return hits;
            }
            if (plan.Ca == 20)
            {
                // 原版 `PlayAbility.c:1262-1306`：targets.Count < 2 ⇒ HealOneCharacter(targets[0])；否则 HealMultipleCharacters(targets)。
                int healed = 0;
                if (targets.Count < 2)
                {
                    var one = targets[0];
                    if (one != null && one.IsAlive) healed += HealUnit(ctx, one, amount, false) > 0 ? 1 : 0;
                }
                else
                {
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var t = targets[i];
                        if (t == null || !t.IsAlive) continue;
                        HealUnit(ctx, t, amount, false);
                        healed++;
                    }
                }
                ctx.Log(by + "：`chosenAbility 20`（doHeal，truth 结构化·固定值）⇒ " + healed + "/" + targets.Count + " 张各治疗 " + amount
                      + "（原版 `AbilityLogic__PlayAbility.c:1262-1306`；治疗口 = `RuleCore.HealUnit`）");
                return healed;
            }
            return 0;
        }

        /// <summary>
        /// 战术/防御正文队列体的分叉点（唯一调用点 = `EffectResolver.PlayTacticBodyDeferred` 原 `ResolveOps` 那一拍）。
        /// 命中本批结构化表 → 走 truth 行执行器（不再跑正文 op）；否则逐字旧路 `ResolveOps`，未解析清单照旧并回调用方。
        /// </summary>
        internal static void RunTacticBodyOpsWithDamageHealOwner(BattleContext ctx, int p, CardDef card, List<EffectOp> ops, UnitState chosen,
                                                                  List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            // 🆕 会话493 · 通用原子引擎 v2：战术正文多原子组合（truth logic 行序：FixedDamage→Stun 等）。不归原子引擎管的卡返回 false，原链逐字继续。
            int atomTacticFired;
            if (TryExecuteStructuredAtomTactic(ctx, p, card, chosen, out atomTacticFired)) return;
            // 🆕 会话510 · 线 C C1-b：付费战术复合帧（trigger0 正文 + trigger605/600 付费 ability 整卡接管；独立 owner/计数）。
            //   位置 = 旧 v1–v23/D2a/D2b 与旧结构化战术 owner 之后、旧文本 ResolveOps 之前；未命中/让路 false ⇒ 原链逐字继续。
            int paidTacticFired;
            if (LineCPaidTacticTryExecuteTactic(ctx, p, card, chosen, out paidTacticFired)) return;
            if (StructuredDamageHealOwnsTacticBody(card, chosen))
            {
                RunStructuredDamageHealTacticBody(ctx, p, card, chosen, "结构化·" + (card != null ? (card.Id ?? card.Name) : "?") + "·tactic");
                return;
            }
            List<string> u;
            ResolveOps(ctx, p, null, ops, chosen, out u, sourceCard: card, paidOut: paidFlags,
                       abilityFamilyCard: card, abilityFamilyTrigger: "ThisCardPlayed", groupSinks: groupSinks, groupOfOp: groupOfOp);
            if (u != null && unresolvedSink != null) unresolvedSink.AddRange(u);
        }

        /// <summary>战术/防御卡的结构化伤害/治疗执行：没有载体 UnitState（carrier=null、actingCard=null）；规则原语同兵种行。</summary>
        internal static int RunStructuredDamageHealTacticBody(BattleContext ctx, int owner, CardDef card, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredDamageHealPlan plan;
            if (!TryGetStructuredDamageHealPlan(card, out plan) || !plan.TacticLane)
                // 🆕 会话473 波3：`StructuredDamageHealOwnsTacticBody` 已把波3战术卡（BL42/AM53）放进本分支 ⇒ 旧三表未命中时转波3执行体。
                return RunStructuredDamageHealWave3TacticBody(ctx, owner, card, chosen, by);
            StructuredDamageHealExecutionsForTest++;
            return RunStructuredDamageHealRow(ctx, owner, null, plan, chosen, actingCard: null, by: by);
        }
    }
}
