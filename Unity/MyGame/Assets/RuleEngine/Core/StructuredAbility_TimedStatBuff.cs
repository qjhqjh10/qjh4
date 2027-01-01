// StructuredAbility_TimedStatBuff.cs — 会话 475 · B03「属性/费用数值增益族」波 2：限时 addStats buff
//
// 范围（只读筛选 d:/4/_tmp_view/s474_battle/b03w1/disposition.tsv 中 decision=LEGACY_CLEAN_NOT_TAKEN 且 reason 含 timed）：
//   B03 batch 355 行里「整张卡 = 单 ability = 单 logic、buffType1 addStats、固定值、无 extrinsic/fm/multiplier」但带时长旗标的 16 行。
//   本波逐行读 truth 后 **16/16 接管**：
//     A. 战术正文路（trigger 0 · ThisCardPlayed · 无载体 UnitState）8 行：
//        4d4b… Murderous Hurricane   ca30 ta30 友方单位 近战+2            untilEndOfTurn
//        TL33   Adrenal Surge         ca30 ta30 友方单位 近战+2 远程+2      untilEndOfTurn
//        TAU52  Storm of Fire         ca30 ta10 己方 hero+随从 远程+2      untilEndOfTurn
//        DA53   Steadfast Warriors    ca30 ta10 己方 hero+随从 护甲+2      untilPlayerTurnStart
//        GSC58  Gestalt Energy        ca30 ta10 己方 hero+随从 近战+2      untilPlayerTurnStart
//        b551…  Tempest's Wrath       ca30 ta30 敌方 troop    远程-2       untilPlayerTurnStart
//        SW45   Unbridled Fury        ca30 ta10 己方 Infantry 近战+2 远程-2 untilPlayerTurnStart
//        c064…  Lord Commander        ca30 ta10 己方 hero+随从 近战+1 远程+1 untilPlayerTurnStart
//     B. 兵种关键词路（FireTriggerAt → keyword）7 行：
//        EC16   Screamer Kakophonist  ca30 ta30 点定敌方单位 近战-4 远程-4 untilEndOfTurn   (Rally)
//        TAU71  Krootox Rampager      ca40 self 近战+3                    untilEndOfTurn   (Rally)
//        UM78   Heavy Intercessor     ca40 self 远程+1                    untilEndOfTurn   (Codex)
//        UM9    Primaris Inceptor     ca40 self 远程+1                    untilEndOfTurn   (Codex)
//        UM57   Primaris Invader      ca30 ta10 己方 Vehicles(含 self) 远程+1 untilEndOfTurn (Codex)
//        EC14   Varius, Lord Kakophonist ca30 ta10 敌方 hero+随从 近战-1 远程-1 untilPlayerTurnStart (Stimulation)
//        GSC24  Nexos                 ca30 ta10 己方 hero+随从+self 近战+1 untilPlayerTurnStart (Artifice)
//     C. 兵种数值触发路（FireTriggerByNumber → triggerNumber；无关键词映射）1 行：
//        BL20   Child of Torment      ca40 self 远程+1                    untilEndOfTurn   (UnitDamaged 60)
//   ⛔ 未纳：untilEnemyTurnStart/untilFollowingPlayerTurnStart/untilNextAttack（16 行 truth 全是 0；形状闸逐格核对）、
//      doNotStack / markOfChaosType / extrinsic*/while-in-play / valueOptions / multiplier / buffType2 费用 / 带其它兄弟载荷的 ARCH_BLOCKED 行。
//
// ── 原版第一权威（本轮现读）─────────────────────────────────────────────────────────────────────────
//   G = d:/2/tools/decomp_full/ ；I = d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/
//   · [P30/P40/VAL/AE/GATE] 数值、倍率、目标、残骸闸、AddEffect case1 合并/施加：完全沿用波 1 头注（StructuredAbility_StatCostBuff.cs:29-60）。
//     本波 16 行 fm=0、multiplier 空、valueOptions 全 0、randomValueChange=0 ⇒ 每目标 delta = truth 四格增量 × 1；Pa 全 0。
//     G AbilityLogic__PlayAbility.c:1176-1220（ca30，每个 possibleTargets 元素一份 GetNewInstanceOfThisEffect 副本；:1197-1203 extrinsic/originalIsPlayer/enchantingCard 写入；:1218 AddEffect 入队）
//     G AbilityLogic__PlayAbility.c:1310-1372（ca40：复制 abilityData、buffEffect.enchantingCard=thisCard、originalIsPlayer=thisCard.isPlayer、只 AddEffect 到 thisCard 自己）
//     G AbilityLogic__PlayAbility.c:1199 / :1343  `effect.enchantingCard(+0x18) = abilityData.thisCard(+0x10)`；:1203 / :1347 `effect.originalIsPlayer(+0xa0) = thisCard.isPlayer(+0x40)`。
//       ⇒ **originalIsPlayer = 施放方（承载这条 ability 的那张卡的主人）**，不是 buff 挂着的目标的主人。ca30 可打到敌方（EC16/EC14/b551/SW45 的敌方侧），归属仍是施放者。
//     G BattleManager__AddEffect.c:34,113-135：只把 addEffect 动作入队，不改 CardEffect 的计时/归属字段。
//   · [记录字段] I CardEffect.cs:14-18 `untilEndOfTurn(+0x32) / untilPlayerTurnStart(+0x33) / untilEnemyTurnStart(+0x34) /
//       untilFollowingPlayerTurnStart(+0x35) / untilNextAttack(+0x36)`；:44 `originalIsPlayer(+0xa0)`；:48-91 GetNewInstanceOfThisEffect 复制全部计时位与归属。
//   · [同源同刻合并] G CardScript__AddEffect.c:335-443（I CardScript.cs:10736-10800）case 1/2/10：
//       仅当既有记录的 enchantingCard != null 且与新记录 enchantingCard 同一对象、enchantmentCardId/buffType/markOfChaosType 同、
//       既有 daemonHostType/mutationType=none、新 doNotStack=0、`newEffect.SameTimingAsEffect(existing)`（I CardEffect.cs:94-156）时：
//         既有.meleeAttackChange += new.melee(+0x48) · range(+0x50) += · health(+0x60) += · cost(+0x68) +=；bVar2=true ⇒ **不再 List.Add(new)**。
//         🔴 合并清单 **不含 armourChange(+0x58)**；而合并后无论是否合并，`:445-447`（I :10837-10839）仍对当前护甲 `AddArmour(newEffect.armourChange)`。
//         ⇒ 同一张实体卡的同一本记录在到期前被再次施加：攻/远/血/费增量并进旧记录（到期一次撤总和）；**护甲每次都加进当前值，但旧记录的 armourChange 不累加 ⇒ 到期只撤第一次那一份，续上的护甲永久留下（原版 bug，照抄）**。
//         不同实体卡（enchantingCard 指针不同）各自 List.Add 新记录 ⇒ 各自叠加、各自到期；不同计时位 SameTiming=false ⇒ 追加并存。
//       SameTimingAsEffect：先比 untilEndOfTurn/untilPlayerTurnStart/untilEnemyTurnStart/untilFollowingPlayerTurnStart/untilNextAttack 各位；
//         I CardEffect.cs:158-170 SameIsPlayerEffect = 两 enchantingCard 都非空时比 isPlayer；只在已有“同卡指针”前提下讨论合并，故本波不改合并结果。
//       ⇒ 本引擎表达：TempBuff 一条 = 一次施加的一个属性（原版一条 CardEffect 同拍带多属性；数值等价拆成每属性一条）。
//         同源同刻重复的攻/远：多条 StatMod 求和 == 原有记录累加；到期逐条摘除，最终值相同。异源/异时：天然各自一条、并存。
//         护甲（本波仅 DA53 +2 untilPlayerTurnStart）：用 Src 标签识别「同一实体卡实例 + 同计时」的既有 armour 记录 —— 重复时只 AddKeyword、不再登记第二条 TempBuff，复现原版“续上的护甲到期不撤”的 bug。
//   · [施加时数值] G CardScript__AddEffect.c:444-449（I CardScript.cs:10802-10840）：
//       新记录入表后：healthChange>0 ⇒ currentHealth += Δ（不向上夹，可超上限）；healthChange<0 ⇒ currentHealth=min(current, currentMaxHealthProcessed（已含负Δ）)；
//       armourChange!=0 ⇒ AddArmour(Δ)（G CardScript__AddArmour.c: `armour += Δ; if (armour<0) armour=0`）；随后 UpdateFigures()。
//       本波 16 行 truth healthChange 全 0、仅 DA53 armourChange=+2，其余全是近战/远程增量（含负值 -4/-1/-2）。
//   · [回合结束到期 untilEndOfTurn] G CardScript__OnTurnEnd.c:150,205：每张在场卡 OnTurnEnd 末尾入队动作 0x3d(61)（priority 3）。
//       G BattleManager__ResolveAction.c:5034-5062 `case 0x3d` → `actingCard.ClearEndOfTurnEffects()`。
//       G CardScript__ClearEndOfTurnEffects.c:19-28：正序扫该卡 activeEffects(+0x108)，`effect.untilEndOfTurn(+0x32)!=0` ⇒ SendRemoveEffect(effect, 3)。**不看 originalIsPlayer、不看目标属谁**；
//       BroadcastTurnEnd（G BattleManagerSupport__BroadcastTurnEnd.c:18-55）对双方在场卡都调 OnTurnEnd ⇒ **施放方/目标的当前回合结束即全部到期**；敌方回合里获得的 “this turn” buff 也在那个敌方回合末到期。
//   · [下个己方回合开始到期 untilPlayerTurnStart] G CardScript__OnTurnSetup.c:21-68（playerTurn=param_2 本回合方）：
//       `+0x33 != 0` 且 `enchantingCard(+0x18) != null` 时：`playerTurn == originalIsPlayer(+0xa0)` ⇒ SendRemoveEffect(effect, instantPriority)（:57 → :65）。否则保留。
//       同一函数里 `+0x34 untilEnemyTurnStart` 是 `playerTurn != originalIsPlayer` 撤（:71-84），`+0x35 untilFollowingPlayerTurnStart` 在施放者回合开始把 +0x35 清零、+0x32 置 1（:90-130）改由回合末撤；`+0x33==0` 且 enchantingCard==null 的旧式记录才比 holder 的 isPlayer(+0x40)（:29-40）。
//       ⇒ 本波 16 行全是 ca30/ca40 新建 effect，enchantingCard=thisCard 非空（PlayAbility 直接解引用 thisCard 读 isPlayer）⇒ untilPlayerTurnStart 到期看 **originalIsPlayer=施放者**。
//         EC14 把 -1/-1 挂在敌方全体（含敌方督军）身上：整个敌方回合都保留，直到施放者自己的下个回合开始才撤；DA53/GSC58/SW45/c064/b551/GSC24 同理。
//   · [到期回退] G CardScript__RemoveEffect.c:43-47（permanentBuff(+0x74) 早退；从 activeEffects.Remove 记录）；:147-181 case1：
//       记录先从表里摘掉后：
//         ① healthChange(+0x60)!=0 ⇒ currentHealth = min(currentHealth, get_currentMaxHealthProcessed())（新上限；**只向下夹、不回血**）；
//         ② armourChange(+0x58)!=0 ⇒ AddArmour(-armourChange)（当前护甲减去名义增量、<0 夹 0；若施放时曾夹过负值，到期加回 |Δ| 会不对称——原版口径，负护甲行不在本波白名单）；
//         ③ UpdateFigures()。攻/远/生命上限不是存量字段而是 activeEffects 投影，记录摘掉即不再计入；本引擎对应 RemoveStatMod(该条引用)、RemoveKeyword(Armour, Δ)、ClampHealthToMax()，由既有 UnitState.RemoveTempBuff / ApplyTempBuffRemoval 一处完成。
//   · [本引擎既有原语核对] Core/UnitState.cs：
//       · TempBuff{Owner,TargetOwner,UntilMyNextTurn,UntilOpponentNextTurn}（:1637-1700, :3767-3777）；AddTempBuff 非关键词时建同值 StatMod（:1681-1685）。
//       · IsDueAtTurnStart(turnPlayer)（:3775-3778）：UntilOpponentNextTurn ⇒ Owner!=turnPlayer；否则 UntilMyNextTurn && (TargetOwner>=0 ? TargetOwner : Owner)==turnPlayer。
//         ⇒ 本执行体 **Owner=施放者座位、TargetOwner=同一施放者座位(owner)**：既有 IsDueAtTurnStart 对 UntilMyNextTurn 取 TargetOwner ⇒ 到期判 `施放者座位==turnPlayer`，正好是原版 originalIsPlayer=施放者。
//           ⛔ 不填持效果方（敌方目标的主人）：那会让 +0x33 被持有效果的一方提前撤，与 OnTurnSetup.c:51-65 相反（会话475追补：主对话实跑 B127 暴露；新 owner 把 TargetOwner 用作「到期回合归属方」，legacy ApplyOneGain 仍写持卡人，旧路不改）。
//       · 回合末：RuleCore.EndTurnCore 入队 action61 → EnqueueEndOfTurnEffectRemovals 扫双方棋盘所有 u.TempBuffs，`!UntilMyNextTurn && !UntilOpponentNextTurn` ⇒ 逐条 Instant/DelayedInstant 摘除（RuleCore.cs:2449-2473, :16693-16724）。
//       · 回合开始：BeginTurnCore → EnqueueTurnSetupEffectRemovals(ctx, ctx.Active) 扫双方棋盘所有 TempBuff，IsDueAtTurnStart(本回合方) ⇒ 逐条入队摘除（RuleCore.cs:1912-1913, :17398-17430）。
//         ⇒ 现有原语口径足够；不另建第二本账、不改到期谓词。只用两条已存在的生产路径自然驱动（断言里真调 RuleCore.EndTurn / BeginTurn + Pump）。
//       · ApplyTempBuffRemoval（:3844-3861）：attack/ranged RemoveStatMod(b.Mod)；health RemoveStatMod+Clamp；armour RemoveKeyword(Armour,b.Value)。
//         🆕 窄修一行：armour 支补 `RemoveStatMod(b.Mod)`—— AddTempBuff 对非关键词 armour 会建同值 StatMod（attr=armour），此前到期只摘关键词账、不留引用，会残留一条永远摘不掉的修饰；本波 DA53 是第一个走该支的白名单行，补上引用摘除与 attack/ranged/health 同形。仅影响 Name="armour" 且 Mod!=null 的既有 TempBuff（此前同样残留），其它属性/无 Mod 的关键词式条目零影响。
//       · RemoveTempBuff 到期后调 SyncAttackTypeAfterStatChange；施加攻/远/血改变后照波1调 RuleCore.RecomputeCurrentAttackTypeOf(ctx,target)。
//   · [边界口径] 载体离场：PlayAbility 写入 extrinsic=false（本波行 whileInPlay*=0）⇒ 原版只按目标自己的 activeEffects 到期，来源离场不撤（RemoveExtrinsicEffectsFrom 只认 extrinsic!=0，G CardScript__RemoveExtrinsicEffectsFrom.c:32 合取，见波1头注）。
//       残骸：G AddEffect.c:159-170 残骸只收带 healthChange 的 addStats；本波 16 行 h=0 ⇒ 残骸目标整条拒绝。
//       目标死亡/离场：原版 ClearEndOfTurnEffects/OnTurnSetup 只遍历仍在场/手牌的 CardScript；已离开棋盘的卡不再被扫，其效果随卡不可达（不再单独回退）。本引擎 TempBuff 挂 UnitState，Enqueue 两路只扫双方棋盘格；被移出棋盘/阵亡的目标与之一致“不再清”，记录对象随对局回收。查不到原版对“同一 UnitState 复活后旧 activeEffects 是否保留”的判据 ⇒ 不私设复活清理。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        const int TtbUntilEndOfTurn = 0;
        const int TtbUntilPlayerTurnStart = 1;
        // 会话516 buffothers3b：第三档 untilEnemyTurnStart（truth buff.untilEnemyTurnStart）。落既有 UnitState.TempBuff 的 UntilOpponentNextTurn 位（+0x34）：
        // 回合末 EnqueueEndOfTurnEffectRemovals 跳过（!UntilMyNextTurn && !UntilOpponentNextTurn 才撤）；敌方回合开始 RevertBuffs/IsDueAtTurnStart(Owner != turnPlayer) 撤。⛔ 不新建到期器/记录。
        const int TtbUntilEnemyTurnStart = 2;
        const string TtbSrcPrefix = "B03W2|";

        /// <summary>B03 波 2 一行：truth 形状审计快照 + 所属通道（Tactic=true 战术正文路；Keyword=null 且 Tactic=false ⇒ 仅数值触发路，如 BL20）。</summary>
        sealed class StructuredTimedStatBuffRow
        {
            public string CardId;
            public string Name;
            public bool Tactic;
            public string Keyword;
            public int TriggerNumber;
            public int Ca;
            public int Pa;
            public int Melee, Ranged, Armour, Health;
            public int Expiry;              // TtbUntilEndOfTurn / TtbUntilPlayerTurnStart
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSelf, KeywordFilter, TraitsFilter;
        }

        sealed class StructuredTimedStatBuffPlan
        {
            public StructuredTimedStatBuffRow Row;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
            public int TriggerNumber;
            public int Ca;
            public string Keyword;
            public bool TacticLane;
        }

        static StructuredTimedStatBuffRow TsbRow(string id, string name, bool tactic, string keyword, int trigger, int ca, int pa,
                                                 int melee, int ranged, int armour, int health, int expiry,
                                                 int ta, int friendly = 0, int enemy = 0, int hero = 0, int minions = 0, int self = 0,
                                                 int keywordFilter = 0, int traitsFilter = 0)
        {
            return new StructuredTimedStatBuffRow
            {
                CardId = id, Name = name, Tactic = tactic, Keyword = keyword, TriggerNumber = trigger, Ca = ca, Pa = pa,
                Melee = melee, Ranged = ranged, Armour = armour, Health = health, Expiry = expiry,
                Ta = ta, FriendlyUnits = friendly, EnemyUnits = enemy, IncludeHero = hero, IncludeMinions = minions, IncludeSelf = self,
                KeywordFilter = keywordFilter, TraitsFilter = traitsFilter,
            };
        }

        /// <summary>
        /// B03 波 2 白名单（16 行 / 16 卡）。逐行 = live cards_truth.json 的逐字段审计快照（selfcheck.py 对账）。
        /// ⛔ 别按名字/前缀通配放行；形状漂移 ⇒ TryGet… 返回 false ⇒ 整条回落旧路（⛔ 半执行）。
        /// </summary>
        static readonly StructuredTimedStatBuffRow[] _structuredTimedStatBuffRows =
        {
            // ── A · 战术正文路（ca30 · 无载体 · trigger 0 ThisCardPlayed）8 行 ─────────────────────────────
            TsbRow("4d4b9170663891f488c0e96ee8e55ba1", "Murderous Hurricane", true, null, 0, 30, 0, melee: 2, ranged: 0, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 30),                                   // 近战+2 友方单位 this turn
            TsbRow("TL33", "Adrenal Surge", true, null, 0, 30, 0, melee: 2, ranged: 2, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 30),                                                          // 近战+2 远程+2 友方单位 this turn
            TsbRow("TAU52", "Storm of Fire", true, null, 0, 30, 0, melee: 0, ranged: 2, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 10, friendly: 1, hero: 1, minions: 1),                      // 己方 hero+随从 远程+2 this turn
            TsbRow("DA53", "Steadfast Warriors", true, null, 0, 30, 0, melee: 0, ranged: 0, armour: 2, health: 0, expiry: TtbUntilPlayerTurnStart, ta: 10, friendly: 1, hero: 1, minions: 1),            // 己方 hero+随从 护甲+2 直到己方下回合开始
            TsbRow("GSC58", "Gestalt Energy", true, null, 0, 30, 0, melee: 2, ranged: 0, armour: 0, health: 0, expiry: TtbUntilPlayerTurnStart, ta: 10, friendly: 1, hero: 1, minions: 1),              // 己方 hero+随从 近战+2 until next turn
            TsbRow("b551c8351ebe5784faf9912b573eaf93", "Tempest's Wrath", true, null, 0, 30, 0, melee: 0, ranged: -2, armour: 0, health: 0, expiry: TtbUntilPlayerTurnStart, ta: 30),                    // 敌方 troop 远程-2 until next turn
            TsbRow("SW45", "Unbridled Fury", true, null, 0, 30, 0, melee: 2, ranged: -2, armour: 0, health: 0, expiry: TtbUntilPlayerTurnStart, ta: 10, friendly: 1, minions: 1, keywordFilter: 5),      // 己方 Infantry 近战+2 远程-2 until next turn
            TsbRow("c06453b330af61745beb5fa567ba863e", "Lord Commander", true, null, 0, 30, 0, melee: 1, ranged: 1, armour: 0, health: 0, expiry: TtbUntilPlayerTurnStart, ta: 10, friendly: 1, hero: 1, minions: 1), // 己方 hero+随从 近战+1 远程+1 until next turn
            // ── B · 兵种关键词路（FireTriggerAt）7 行 ───────────────────────────────────────────────────
            TsbRow("EC16", "Screamer Kakophonist", false, "rally", 0, 30, 0, melee: -4, ranged: -4, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 30),                                          // Rally：点定敌方单位 近战-4 远程-4 this turn
            TsbRow("TAU71", "Krootox Rampager", false, "rally", 0, 40, 0, melee: 3, ranged: 0, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 20),                                                 // Rally：self 近战+3 this turn
            TsbRow("UM78", "Heavy Intercessor", false, "codex", 145, 40, 0, melee: 0, ranged: 1, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 20),                                              // Codex：self 远程+1 this turn
            TsbRow("UM9", "Primaris Inceptor", false, "codex", 145, 40, 0, melee: 0, ranged: 1, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 20),                                              // Codex：self 远程+1 this turn
            TsbRow("UM57", "Primaris Invader", false, "codex", 145, 30, 0, melee: 0, ranged: 1, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 10, friendly: 1, minions: 1, self: 1, keywordFilter: 10), // Codex：己方 Vehicles（含 self）远程+1 this turn
            TsbRow("EC14", "Varius, Lord Kakophonist", false, "stimulation", 710, 30, 0, melee: -1, ranged: -1, armour: 0, health: 0, expiry: TtbUntilPlayerTurnStart, ta: 10, enemy: 1, hero: 1, minions: 1), // Stimulation：敌方 hero+随从 近战-1 远程-1 until your next turn
            TsbRow("GSC24", "Nexos", false, "artifice", 560, 30, 0, melee: 1, ranged: 0, armour: 0, health: 0, expiry: TtbUntilPlayerTurnStart, ta: 10, friendly: 1, hero: 1, minions: 1, self: 1),      // Artifice：己方 hero+随从+self 近战+1 until your next turn
            // ── C · 兵种数值触发路（FireTriggerByNumber；truth trigger 60 UnitDamaged，无关键词映射）1 行 ──────
            TsbRow("BL20", "Child of Torment", false, null, 60, 40, 0, melee: 0, ranged: 1, armour: 0, health: 0, expiry: TtbUntilEndOfTurn, ta: 20),                                                    // UnitDamaged：self 远程+1 this turn
        };

        /// <summary>B03 波 2 结构化执行次数（只增；Editor 单 owner 灭自证用；⛔ 不参与规则；与波 1/旧 pilot/B02/B06 计数各自独立）。</summary>
        public static int StructuredTimedStatBuffExecutionsForTest { get; private set; }
        public static void ResetStructuredTimedStatBuffForTest()
        {
            StructuredTimedStatBuffExecutionsForTest = 0;
            _structuredTimedStatBuffDriftNoted.Clear();
        }
        public static int StructuredTimedStatBuffCountForTest { get { return _structuredTimedStatBuffRows.Length; } }
        public static string[] StructuredTimedStatBuffIdsForTest()
        {
            var ids = new string[_structuredTimedStatBuffRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredTimedStatBuffRows[i].CardId;
            return ids;
        }

        static StructuredTimedStatBuffRow FindStructuredTimedStatBuffRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredTimedStatBuffRows.Length; i++)
                if (string.Equals(_structuredTimedStatBuffRows[i].CardId, id, StringComparison.Ordinal)) return _structuredTimedStatBuffRows[i];
            return null;
        }

        /// <summary>targetCriteria 逐格等于审计快照（36 格；本族只带 Ta/Friendly/Enemy/Hero/Minions/Self/KeywordFilter/TraitsFilter 非零，其余必须全 0/空）。</summary>
        static bool TsbCriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredTimedStatBuffRow w)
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

        static readonly HashSet<string> _structuredTimedStatBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredTimedStatBuffDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredTimedStatBuffDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B03-TSB-W2] 白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>B03 波 2 严格形状闸：白名单卡 + live truth 逐字段（含计时位）等于审计快照才 true；否则 false（整行旧路接管）。</summary>
        static bool TryGetStructuredTimedStatBuffPlan(CardDef card, out StructuredTimedStatBuffPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredTimedStatBuffRow(card.Id);
            if (w == null) return false;
            if (w.Expiry != TtbUntilEndOfTurn && w.Expiry != TtbUntilPlayerTurnStart) return false;
            if (w.Armour < 0) return false;                         // 原版负护甲施加/到期夹零不对称，本波无此类行；表外绝不放行
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredTimedStatBuffDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredTimedStatBuffDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredTimedStatBuffDrift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredTimedStatBuffDrift(card.Id, "ability 级 criteria 非空（带闸门条件的行不归本表）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredTimedStatBuffDrift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredTimedStatBuffDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredTimedStatBuffDrift(card.Id, "ca 漂移 " + lg.chosenAbility); return false; }
            if (lg.playersAffected != w.Pa) { NoteStructuredTimedStatBuffDrift(card.Id, "playersAffected 漂移 " + lg.playersAffected + "≠" + w.Pa); return false; }
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredTimedStatBuffDrift(card.Id, "fm/chance/checkIfCasterInPlay 非零（fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay + "）"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredTimedStatBuffDrift(card.Id, "multiplier 非空（动态倍率不归本波）"); return false; }
            if (!TsbCriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredTimedStatBuffDrift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredTimedStatBuffDrift(card.Id, "附带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null) { NoteStructuredTimedStatBuffDrift(card.Id, "buff 空"); return false; }
            if (b.buffType != 1) { NoteStructuredTimedStatBuffDrift(card.Id, "buffType=" + b.buffType + "（本波只做 addStats=1）"); return false; }
            if (b.meleeAttackChange != w.Melee || b.rangeAttackChange != w.Ranged || b.armourChange != w.Armour || b.healthChange != w.Health)
            { NoteStructuredTimedStatBuffDrift(card.Id, "addStats 四格增量与快照不一致（m=" + b.meleeAttackChange + " r=" + b.rangeAttackChange + " a=" + b.armourChange + " h=" + b.healthChange + "）"); return false; }
            if (w.Melee == 0 && w.Ranged == 0 && w.Armour == 0 && w.Health == 0) return false;
            if (b.costChange != 0 || b.costValueOptions != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0
                || b.randomValueChange != 0) { NoteStructuredTimedStatBuffDrift(card.Id, "valueOptions/randomValueChange/costChange 非零（动态值或费用臂不归本波）"); return false; }
            // 计时位：逐格等于快照 —— 只允许「仅 untilEndOfTurn=1」或「仅 untilPlayerTurnStart=1」；其余三档与组合一律整行拒绝。
            int wantEnd = w.Expiry == TtbUntilEndOfTurn ? 1 : 0;
            int wantStart = w.Expiry == TtbUntilPlayerTurnStart ? 1 : 0;
            if (b.untilEndOfTurn != wantEnd || b.untilPlayerTurnStart != wantStart || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredTimedStatBuffDrift(card.Id, "until* 时长旗标与快照不一致（end=" + b.untilEndOfTurn + " playerStart=" + b.untilPlayerTurnStart + " enemyStart=" + b.untilEnemyTurnStart + " following=" + b.untilFollowingPlayerTurnStart + " nextAttack=" + b.untilNextAttack + "）"); return false; }
            if (b.extrinsic != 0 || b.extrinsicVariable != 0) { NoteStructuredTimedStatBuffDrift(card.Id, "extrinsic/extrinsicVariable 非零（while-in-play 不归本波）"); return false; }
            if (b.doNotStack != 0 || b.markOfChaosType != 0 || b.permanentBuff != 0 || b.trait != 0 || b.traitValue != 0 || b.newRace != 0
                || b.daemonHostType != 0 || b.mutationType != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredTimedStatBuffDrift(card.Id, "doNotStack/markOfChaos/trait/permanentBuff 等非零（特殊分类不归本波）"); return false; }
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)
                || (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)))
            { NoteStructuredTimedStatBuffDrift(card.Id, "buff 引用附魔/自定义文本非空"); return false; }
            if (w.Tactic)
            {
                if (w.Ca != 30 || w.TriggerNumber != 0 || (w.Ta != 30 && w.Ta != 10)) { NoteStructuredTimedStatBuffDrift(card.Id, "表行通道自相矛盾（tactic）"); return false; }
            }
            else
            {
                if (w.Ca == 40 && w.Ta != 20) { NoteStructuredTimedStatBuffDrift(card.Id, "ca40 本波只认 targetCriteria.ta=20(self)"); return false; }
                if (w.Ca == 30 && w.Ta != 30 && w.Ta != 10) { NoteStructuredTimedStatBuffDrift(card.Id, "ca30 本波只认 targetCriteria.ta∈{10,30}"); return false; }
                if (w.Ca != 30 && w.Ca != 40) return false;
            }
            plan = new StructuredTimedStatBuffPlan
            {
                Row = w, Logic = lg, CardId = card.Id, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Keyword = w.Keyword, TacticLane = w.Tactic,
            };
            return true;
        }

        static bool TsbKeywordMatchesPlan(string keyword, StructuredTimedStatBuffPlan plan)
        {
            if (plan == null || plan.TacticLane || string.IsNullOrEmpty(plan.Keyword) || string.IsNullOrEmpty(keyword)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(plan.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>波 2 关键词入口 owner：白名单兵种行 + 该关键词映射到的原版 trigger 名 == 该行 truth trigger 且行声明了该关键词。</summary>
        internal static bool StructuredTimedStatBuffOwnsKeyword(CardDef card, string keyword)
        {
            StructuredTimedStatBuffPlan p;
            return TryGetStructuredTimedStatBuffPlan(card, out p) && TsbKeywordMatchesPlan(keyword, p);
        }

        /// <summary>波 2 数值触发入口 owner：白名单兵种行 + triggerNumber == 该行 truth trigger（含无关键词映射的 BL20 UnitDamaged 60）。</summary>
        internal static bool StructuredTimedStatBuffOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredTimedStatBuffPlan p;
            return TryGetStructuredTimedStatBuffPlan(card, out p) && !p.TacticLane && p.TriggerNumber == triggerNumber;
        }

        /// <summary>波 2 战术正文入口 owner：白名单战术卡。</summary>
        internal static bool StructuredTimedStatBuffOwnsTacticCard(CardDef card)
        {
            StructuredTimedStatBuffPlan p;
            return TryGetStructuredTimedStatBuffPlan(card, out p) && p.TacticLane;
        }

        /// <summary>战术正文 body owner：chosen 带 Synapse 时整条让回旧路（旧突触复读只认 ResolveOps，避免半 owner；与波 1 同口径）。</summary>
        internal static bool StructuredTimedStatBuffOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredTimedStatBuffOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        /// <summary>truth ta10(allFiltered) 的本波战术行：原版自动取全部合格者、不需玩家点定（GetTargets ta10 不读 targetCard）。仅本波白名单 strictly-owned 的 ta10 战术行；带 Synapse 同 OwnsTacticBody 让回旧路。</summary>
        internal static bool StructuredTimedStatBuffTacticIsAutoAll(CardDef card, UnitState chosen)
        {
            StructuredTimedStatBuffPlan p;
            if (!TryGetStructuredTimedStatBuffPlan(card, out p) || !p.TacticLane || p.Row == null || p.Row.Ta != 10) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        public static bool StructuredTimedStatBuffTacticIsAutoAllForTest(CardDef card, UnitState chosen) { return StructuredTimedStatBuffTacticIsAutoAll(card, chosen); }
        public static bool StructuredTimedStatBuffOwnsKeywordForTest(CardDef card, string keyword) { return StructuredTimedStatBuffOwnsKeyword(card, keyword); }
        public static bool StructuredTimedStatBuffOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredTimedStatBuffOwnsTriggerNumber(card, triggerNumber); }
        public static bool StructuredTimedStatBuffOwnsTacticForTest(CardDef card) { return StructuredTimedStatBuffOwnsTacticCard(card); }
        public static bool StructuredTimedStatBuffOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredTimedStatBuffOwnsTacticBody(card, chosen); }

        // ==========================================================================================
        //  目标解算（只在形状闸通过后调用）：直接复用波 1 的 ScbResolveTargets（同一份 TargetCriteriaEval / PlayOrder / 残骸池口径）
        // ==========================================================================================
        static List<UnitState> TsbResolveTargets(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredTimedStatBuffPlan plan)
        {
            var w = plan.Row;
            var mirror = ScbRow(w.CardId, w.TriggerNumber, null, w.Ca, w.Pa, w.Melee, w.Ranged, w.Armour, w.Health, w.Ta,
                                w.FriendlyUnits, w.EnemyUnits, w.IncludeHero, w.IncludeMinions, w.IncludeSelf, w.KeywordFilter, w.TraitsFilter);
            var fake = new StructuredStatCostBuffPlan { Row = mirror, Logic = plan.Logic, CardId = plan.CardId, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Keyword = null, TacticLane = plan.TacticLane };
            return ScbResolveTargets(ctx, owner, carrier, chosen, fake);
        }

        // ==========================================================================================
        //  落状态：原版 CardScript.AddEffect 的 buffType 1 数值臂 + 时长旗标 → 既有 UnitState.TempBuff 机器
        // ==========================================================================================
        static string TsbSrcTag(StructuredTimedStatBuffRow w, int expiry, string sourceToken)
        {
            // E=untilEndOfTurn(+0x32) · P=untilPlayerTurnStart(+0x33) · O=untilEnemyTurnStart(+0x34，会话516 新增；三档各守一后缀，护甲同源同刻合并标签不串档)
            string d = expiry == TtbUntilPlayerTurnStart ? "P" : (expiry == TtbUntilEnemyTurnStart ? "O" : "E");
            return TtbSrcPrefix + (w != null ? w.CardId : "?") + "|" + d + "|" + (sourceToken ?? "");
        }

        static void TsbRegisterTemp(UnitState target, string attr, int value, int owner, bool untilStart, string srcTag, string cardName, bool untilOpponent = false)
        {
            target.AddTempBuff(new UnitState.TempBuff
            {
                IsKeyword = false,
                Name = attr,
                Value = value,
                Owner = owner,               // 施放者座位（原版 originalIsPlayer 的等价物）
                TargetOwner = owner,         // 到期方=施放者（原版 originalIsPlayer；既有 IsDueAtTurnStart 对 +0x33 取此格）。⛔ 不是持效果方（敌方目标主人）
                UntilMyNextTurn = untilStart, // +0x33 untilPlayerTurnStart；false+UntilOpponentNextTurn=false ⇒ +0x32 untilEndOfTurn
                UntilOpponentNextTurn = untilOpponent, // 会话516：+0x34 untilEnemyTurnStart（既有 IsDueAtTurnStart：Owner != turnPlayer 的回合开始撤）
                Src = srcTag,
                SourceCard = cardName,
                Extrinsic = false,
                Permanent = false,
            });
        }

        /// <summary>
        /// 把一条限时 addStats 施加到目标（PlayAbility ca30/ca40 → AdjustCardEffect → AddEffect case1）。
        /// owner = 施放者座位；sourceToken = 实体来源身份（兵种载体 UnitState.InstanceId / 战术牌 CardInstance.Id），用于复现原版「同一 enchantingCard 指针同刻合并、护甲增量不并入」。
        /// </summary>
        static bool TsbApplyAddStats(BattleContext ctx, UnitState target, StructuredTimedStatBuffRow w, int owner, string sourceToken, string by)
        {
            if (target == null || target.Card == null || !target.IsAlive || w == null) return false;
            int m = w.Melee, r = w.Ranged, a = w.Armour, h = w.Health;
            if (m == 0 && r == 0 && a == 0 && h == 0) return false;
            // G AddEffect.c:159-170：残骸只收带 healthChange 的 addStats；本波 16 行 h=0 ⇒ 整条拒绝。
            if (target.IsRemnant && h == 0)
            {
                ctx.Log(by + "：'" + target.Name + "' 是残骸 —— 原版 CardScript__AddEffect.c:159-170 只收带 healthChange 的 addStats，本行整条不生效");
                return false;
            }
            if (a < 0) { ctx.Log(by + "：负 armourChange=" + a + " 不在 B03 波 2 白名单口径 ⇒ 本行不结算（不半执行）"); return false; }
            bool untilStart = w.Expiry == TtbUntilPlayerTurnStart;
            bool untilOpponent = w.Expiry == TtbUntilEnemyTurnStart;
            string tag = TsbSrcTag(w, w.Expiry, sourceToken);
            bool any = false, atkChanged = false;
            // ① 近战/远程：每条 = 一条既有限时修饰（AddTempBuff 建 StatMod，投影现算、负值 clamp0）。
            if (m != 0) { TsbRegisterTemp(target, "attack", m, owner, untilStart, tag, w.Name, untilOpponent); any = true; atkChanged = true; }
            if (r != 0) { TsbRegisterTemp(target, "ranged", r, owner, untilStart, tag, w.Name, untilOpponent); any = true; atkChanged = true; }
            // ② 当前/最大生命（本波行 h=0，口径照 AddEffect case1 写全以备 helper 探针）：正 Δ ⇒ 上限 +Δ、currentHealth += Δ（不向上夹）；负 Δ ⇒ 上限 +Δ 后 currentHealth=min(current,max)。
            if (h != 0)
            {
                TsbRegisterTemp(target, "health", h, owner, untilStart, tag, w.Name, untilOpponent);
                if (h > 0) target.Health += h; else target.ClampHealthToMax();
                any = true;
            }
            // ③ 护甲：原版每次施加都 AddArmour(Δ)（当前护甲 += Δ，<0 夹0）。
            //    🔴 同源同刻重复：原版 AddEffect 的合并清单只累加 melee/range/health/cost，**不累加 armourChange** ⇒
            //       已存在同一 enchantingCard + 同计时的记录时，新 Δ 只加当前护甲、不登记进任何会到期的记录 ⇒ 到期只撤第一次。
            //       这里用 Src 标签（row + 计时 + 实体来源）识别该既有记录：已在表里就不再 AddTempBuff（AddKeyword 照加），复现该原版 bug。
            //       不同实体卡/不同计时的 armour 条目标签不同 ⇒ 各自登记、各自到期。
            if (a != 0)
            {
                bool mergedIntoExistingRecord = false;
                var buffs = target.TempBuffs;
                for (int i = 0; i < buffs.Count; i++)
                {
                    var eb = buffs[i];
                    if (eb != null && !eb.IsKeyword && string.Equals(eb.Name, "armour", StringComparison.Ordinal) && string.Equals(eb.Src, tag, StringComparison.Ordinal)) { mergedIntoExistingRecord = true; break; }
                }
                if (!mergedIntoExistingRecord) TsbRegisterTemp(target, "armour", a, owner, untilStart, tag, w.Name, untilOpponent);
                target.AddKeyword(KeywordTable.Armour, a);
                any = true;
            }
            // ④ UpdateFigures → UpdateAttackText：攻/远变化后按当前数值重挑攻击型（既有 ApplyOneGain / 波1 同一跳）。
            if (atkChanged) RecomputeCurrentAttackTypeOf(ctx, target);
            return any;
        }

        /// <summary>波 2 普通 ability 行执行体：一次解析目标 → 逐目标挂限时记录（全同步；到期由既有 EndTurn/BeginTurn 的 TempBuff 扫描逐条摘）。</summary>
        static int RunStructuredTimedStatBuffRow(BattleContext ctx, int owner, UnitState carrier, CardInstance sourceInst, StructuredTimedStatBuffPlan plan, UnitState chosen, string by)
        {
            if (ctx == null || plan == null || plan.Logic == null || plan.Row == null || owner < 0 || owner > 1) return 0;
            var w = plan.Row;
            var targets = TsbResolveTargets(ctx, owner, carrier, chosen, plan);
            if (targets == null) { ctx.Log(by + "：目标解算判不了 ⇒ 本行不结算（⛔ 不半执行）"); return 0; }
            // 实体来源身份：兵种 = 载体 UnitState.InstanceId；战术 = 实际打出的那张 CardInstance.Id（同一实体牌回手再打 id 不变；不同副本 id 不同）。
            string sourceToken = carrier != null ? ("u:" + carrier.InstanceId) : (sourceInst != null ? ("i:" + sourceInst.Id) : "i:nil");
            string cardName = carrier != null && carrier.Card != null ? carrier.Card.Name : (w.Name ?? w.CardId);
            int hit = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                if (TsbApplyAddStats(ctx, targets[i], w, owner, sourceToken, by)) hit++;
            }
            string until = w.Expiry == TtbUntilPlayerTurnStart ? "untilPlayerTurnStart(施放者下个回合开始撤)" : "untilEndOfTurn(本回合结束撤)";
            ctx.Log(by + "：`chosenAbility " + w.Ca + "`（" + (w.Ca == 40 ? "buffSelf" : "buffOthers") + " · 限时 addStats(1) 固定值 · " + until + "；结构化 B03 波2）⇒ "
                  + "近战 " + w.Melee.ToString("+#;-#;0") + " · 远程 " + w.Ranged.ToString("+#;-#;0") + " · 护甲 " + w.Armour.ToString("+#;-#;0") + " · 生命 " + w.Health.ToString("+#;-#;0")
                  + " ⇒ 对 " + hit + "/" + targets.Count + " 个目标生效（owner=" + owner + " src=" + sourceToken + "；原版 `AbilityLogic__PlayAbility.c:1176-1372` + `CardScript__AddEffect.c:331-449` + `CardScript__ClearEndOfTurnEffects.c:19-28` / `CardScript__OnTurnSetup.c:21-68` + `CardScript__RemoveEffect.c:43-47,147-186`）");
            return hit;
        }

        // ==========================================================================================
        //  入口（由 StructuredAbilityPilot / EffectResolver 在波 1 之前先问本波 owner；命中即本波单 owner）
        // ==========================================================================================
        /// <summary>兵种关键词路（FireTriggerAt → ExecuteStructuredPilotKeyword）。</summary>
        internal static int ExecuteStructuredTimedStatBuffKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredTimedStatBuffPlan plan;
            if (!TryGetStructuredTimedStatBuffPlan(carrier.Card, out plan) || plan.TacticLane || !TsbKeywordMatchesPlan(keyword, plan)) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B03W2 结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredTimedStatBuffExecutionsForTest++;
            return RunStructuredTimedStatBuffRow(ctx, owner, carrier, null, plan, chosen, "结构化B03W2·" + plan.CardId + "·" + keyword);
        }

        /// <summary>兵种数值触发路（FireTriggerByNumber → ExecuteStructuredPilotTrigger；BL20 UnitDamaged 60 走这里）。</summary>
        internal static int ExecuteStructuredTimedStatBuffTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredTimedStatBuffPlan plan;
            if (!TryGetStructuredTimedStatBuffPlan(carrier.Card, out plan) || plan.TacticLane || plan.TriggerNumber != triggerNumber) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B03W2 结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredTimedStatBuffExecutionsForTest++;
            return RunStructuredTimedStatBuffRow(ctx, owner, carrier, null, plan, target, "结构化B03W2·" + plan.CardId + "·trigger" + triggerNumber);
        }

        /// <summary>战术/防御卡正文的结构化限时 addStats：carrier=null；owner=出牌方；inst=打出的实体牌实例（来源身份/护甲合并判据）。</summary>
        internal static int RunStructuredTimedStatBuffTacticBody(BattleContext ctx, int owner, CardDef card, CardInstance inst, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredTimedStatBuffPlan plan;
            if (!TryGetStructuredTimedStatBuffPlan(card, out plan) || !plan.TacticLane) return 0;
            StructuredTimedStatBuffExecutionsForTest++;
            return RunStructuredTimedStatBuffRow(ctx, owner, null, inst, plan, chosen, by);
        }

        /// <summary>
        /// 战术/防御正文队列体的新唯一分叉点（EffectResolver.PlayTacticBodyDeferred 原调波1包装那一拍改调本方法）。
        /// 命中 B03 波2 → 结构化限时 addStats；否则原样转回波1包装（其再转 B06/B02/旧路）。
        /// </summary>
        internal static void RunTacticBodyOpsWithStatCostBuffWave2Owner(BattleContext ctx, int p, CardDef card, CardInstance inst, List<EffectOp> ops, UnitState chosen,
                                                                        List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            if (StructuredTimedStatBuffOwnsTacticBody(card, chosen))
            {
                RunStructuredTimedStatBuffTacticBody(ctx, p, card, inst, chosen, "结构化B03W2·" + (card != null ? (card.Id ?? card.Name) : "?") + "·tactic");
                return;
            }
            // 会话475合入：先让费用子波（UM74）认领，再落波1（B03W1 -> B06 -> B02 -> 旧路）。
            RunTacticBodyOpsWithCostBuffOwner(ctx, p, card, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }

        // ==========================================================================================
        //  Editor helper 探针（只读边界：直接调同一个 TsbApplyAddStats；不计生产执行次数，不是任何卡行入口）
        // ==========================================================================================
        /// <summary>
        /// 自检专用：直接把一组固定增量挂成一条限时 addStats（走真实 TempBuff 到期机器）。用于本波 16 行没有的 healthChange / 护甲被消耗 边界；
        /// 不经过 truth 形状闸、不增 StructuredTimedStatBuffExecutionsForTest。⛔ 生产侧别调。
        /// </summary>
        public static bool StructuredTimedStatBuffApplyProbeForTest(BattleContext ctx, UnitState target, int owner, int melee, int ranged, int armour, int health, bool untilPlayerTurnStart, string tag)
        {
            if (ctx == null || target == null) return false;
            string code = string.IsNullOrEmpty(tag) ? "probe" : tag;
            var w = TsbRow("PROBE:" + code, "B03W2 Probe " + code, false, null, 0, 30, 0, melee: melee, ranged: ranged, armour: armour, health: health,
                           expiry: untilPlayerTurnStart ? TtbUntilPlayerTurnStart : TtbUntilEndOfTurn, ta: 20);
            return TsbApplyAddStats(ctx, target, w, owner, "probe:" + code, "探针B03W2·" + code);
        }
    }
}
