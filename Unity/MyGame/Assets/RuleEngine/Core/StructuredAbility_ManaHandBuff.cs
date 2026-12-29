// StructuredAbility_ManaHandBuff.cs — 会话 476 · W4 / B07-A「手牌增益 / 资源族」结构化 owner
//
// 范围（只读筛选 → d:/4/_tmp_view/s476_battle/b07res/{rows71.json,rows71.txt,disposition.tsv,notes.md}）：
//   台账 ability_rows_v50.tsv 的 batch_id=B07_hand_mana 共 **71 行 / 71 行全部未开工**。
//   本文件只接管其中 **15 行 / 15 卡**（整张卡 truth 恰 1 ability / 1 logic；无 ability 级闸门；无概率；无外族载荷）：
//     · 纯资源 10 行（ca 60 buffMana / trigger0 的战术·防御 6 + 兵种关键词·数值 4）：
//         ASH55 Aspect Shrine        defence trigger0      manaBuff{amount2, friendly, create, refill, spiritStone} → **只加 2 灵魂石**（spirit 分支最先判；普通能量/上限不动）
//         ASH51 Infinity Circuit     tactic  trigger0      ｜同上 amount5 → **只加 5 灵魂石**
//         AM46  High Command         tactic  trigger0      manaBuff{amount100, friendly, refill} → RefillOneMana ×100：当前能量补到上限（不抬上限）
//         GSC63 Alien Idol           defence trigger0      ｜amount1 refill → 当前能量 +1（夹在上限内）
//         UM32  Tactical Insight     tactic  trigger0      ｜amount2 refill → 当前能量 +2（夹在上限内）
//         DA61  Plasma Generator     defence trigger0      manaBuff{amount1, friendly, create} → AddNewMana(filled=false)：上限/槽 +1，**当前能量不动**（永久，跨回合保留）
//         DA4   Intercessor          unit kw rally t0      manaBuff{amount1, friendly, questPoints} → 任务点 +1（不是法力）
//         DA6   Sergeant Taaman      unit kw slay  t120    ｜任务点 +1
//         DA9   Aggressor            unit kw strike t580   ｜任务点 +1
//         DA10  Black Knight         unit kw slay  t120    ｜任务点 +1
//     · 手牌费用增益 5 行（ca 50 buffHand / trigger0 的战术·防御 5）：
//         AM40  Full Throttle        tactic  trigger0      handBuff{cardEffect{untilEndOfTurn, buffType2, costChange −2}, limitedUses1/numberOfUses1, ta10 friendly units Vehicles(keywordFilter10)}；逻辑级 playersAffected=10，HandEffect.playersAffected=0(Both)
//         GSC54 Rampant Infestation  tactic  trigger0      handBuff{untilEndOfTurn, costChange −3, playersAffected Self, ta10 friendly troops}；limitedUses=0 不限次
//         SAU60 Divination Menhir    defence trigger0      handBuff{costChange −1, limitedUses1/1, pa Both, ta50 friendly spells}（**不过期**）；同 logic 的 manaBuff{amount1,refill} 是 ca50 不读的死字段（见 §D）
//         TL54  Digestion Pool       defence trigger0      handBuff{untilEndOfTurn, costChange −2, limitedUses1/1, pa Self, ta50 friendly troops}；同 logic 的 manaBuff{amount1,refill} 是 ca50 不读的死字段
//         UM53  Hive Factory         defence trigger0      handBuff{untilEndOfTurn, costChange −1, limitedUses1/1, pa Both, ta50 friendly minions+spells}；同 logic 的 manaBuff{amount1,refill} 是 ca50 不读的死字段
//   ⛔ **明确排除** DA29 Darkshroud（第 11 条静态纯 mana 候选）：它的正常 lane 只有 trigger 410 FollowUpResolution + ca60；
//      该 410 在原版只由 activeAbility 里 `chosenAbility 325 (followResolutionIfPreviousMeetsCriteria)` → `AddFollowAfterResolution`
//      → `FollowUpResolutionPlayed` → `OnTrigger(410)` 产生（cleaner AbilityLogic.cs:2268-2304；decomp_full `_ResolvePlayFollowAfterResolution` 链）。
//      本引擎的 FollowUpSchedulerOf 硬表明列 DA29「不收 / 原版本身不触发」（EffectResolver.cs 约 :7951-7953），`ca 325` 明确「本趟不管」
//      （EffectResolver.cs 约 :21400-21410、:21434；CardAbilityDispatch_B116.cs:23、:87），active ability 计划亦不执行它。
//      ⇒ 这一行要真跑必须先做 active lane 的 ca325 条件后续结算（另一族），不在 W4「可直接触发的资源/手牌」范围；整行留旧路。
//   ⛔ 其余 55 行（多 ability / 多 logic / 外族载荷 / ability 级闸门 / 概率 / 动态倍率）一律不碰、整条留旧路；逐行原因见 disposition.tsv。
//
// ── 原版语义（第一权威，本轮现读；G=d:/2/tools/decomp_full/ · I=d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/）──────────────
//   【A. ca60 buffMana 的整条链】
//     I `AbilityLogic.cs:1231,1466-1493`（chosenAbility==buffMana 支；chosenAbility 50 不进这支）：复制 11 格 manaBuff，
//       `manaBuff1.manaAmount = num23 * unknown`（本波这些行 multiplier 空/fm0/chance0 ⇒ 即 truth manaAmount），
//       然后 `battleManager.AddManaBuff(thisCard.isPlayer, thisCard, manaBuff1, priority, blockPlayerActions)`。
//       ⇒ 逻辑级 `playersAffected` / `targetCriteria`（DA61 的 ta20 等）**不被 ca60 读取**；谁收只看 manaBuff.friendlyPlayer / enemyPlayer。
//     G `BattleManager__AddManaBuff.c:1-81`：只是把 ManaBuff 打包成 action type 0x22（isPlayer / casterCard / manaBuff 随行动）入自动队列。
//     G `BattleManager__ResolveManaBuff.c:77-107`（I `BattleManager.cs:15082-15128`）：friendlyPlayer → ProcessManaBuff(action.isPlayer, …)；
//       enemyPlayer → ProcessManaBuff(!action.isPlayer, …)；两旗都真依次各跑一次。
//     G `BattleManager__ProcessManaBuff.c:27-126`（I `BattleManager.cs:15131-15214`）**分支次序就是语义**：
//       ① spiritStoneMana(+0x1b) ⇒ pm.AddSpiritStoneMana(amount) + CollectSpiritStoneSignal + 完；**不再走 ②③④**（create/refill 旗虽为 1 也被忽略）
//       ② faithMana(+0x1c) ⇒ pm.AddFaithMana(amount) + CollectFaithSignal + BroadcastCollectFaith + 完
//       ③ questPoints(+0x1d) ⇒ pm.AddQuestPoints(amount, callback)；随后 for i<amount：源卡属于该方→BroadcastCollectQuestPoints(thisCard)，否则→该方英雄；完（**不加普通法力**）
//       ④ 否则：`for i<amount`：createMana(+0x16) ? pm.AddNewMana(filledMana=refillMana(+0x17), untilEndOfTurn(+0x18)) : refillMana ? pm.RefillOneMana() : 空转
//          负数 amount（第二循环 `while num3 > amount` 从 0 起）：createMana → pm.DestroyManaSlot()；否则 refillMana → pm.UseMana(1, Normal)；否则空转。
//          psychicMana(+0x19)/plasmaMana(+0x1a) **一次都不读**（已知死支，Core/ManaBuffDeadBranch_B116W41.cs 已照抄）。
//          本波 15 行 manaAmount 全是正数（1/2/5/100）且 psychic/plasma/faith/untilEndOfTurn 全 0。
//     I `PlayerManager.cs:139-232` `AddNewMana(bool filledMana, bool untilEndOfTurn)`：`totalMana(+0x38)++` 无条件；untilEndOfTurn 才动 untilEndOfTurnMana(+0x60)；
//         `filledMana` 才 `if (unusedMana(+0x4c) < totalMana) unusedMana++`；末尾 SetMana 刷 HUD。
//       ⇒ create=1/refill=0（DA61）：上限 +1、当前不动；create=1/refill=1：上限+1 且当前+1（若未超上限）。
//     I `PlayerManager.cs:865-924` `RefillOneMana()`：`if (unusedMana != totalMana) unusedMana++`（**!=，不是 min 公式**；正常 0≤当前≤上限时等价于补到上限）。
//       ⇒ AM46 amount100 refill-only：无脑循环 100 次，把当前能量补到上限即停（不抬上限）。
//     I `PlayerManager.cs:645-674` `AddSpiritStoneMana`：spiritStoneMana += n；`AddFaithMana`：faithMana += n；均无上限（HUD 调用此处不建模）。
//     I `PlayerManager.cs:693-760` `AddQuestPoints(n, cb)`：按 alternativeTraitLogic 取阈值(3/4)；累计达阈值 → 减阈值 + OnQuestResolved(督军 490→造隐秘) + delay 1.0；
//       否则 delay 0.5；随后 `SetQuestPointsWithDelay` 回调。引擎既有 `DoFactionResource(quest)` 已逐句等价（含 QuestPointThreshold / EvtKind.GainQuest / 逐点广播）。
//     ⇒ 本执行体对 spirit/faith/quest **直接调用既有 `DoFactionResource`**（引擎唯一资源落点，保留信号/阈值/广播）；对普通法力自写 `MhbForEachManaPoint`，**不走旧 `DoEnergy/DoRefill`**
//       （旧路是正文解析口径：gainenergy 把 create/refill 折成同一个「永久 MaxEnergy+」、refill 用 Min(上限,当前+N) 一次算完，均与 ProcessManaBuff 的逐点/旗标组合不等价）。
//   【B. 引擎资源字段对照】`PlayerState.MaxEnergy` = totalMana(+0x38)，`Energy` = unusedMana(+0x4c)，`Faith` = faithMana，`SpiritStones` = spiritStoneMana，`QuestPoints` = 减阈值后的余数。
//     `MaxEnergy` 每回合在 BeginTurnCore 从公式重算 + `ctx.Vars.ManaBonus(seat)` ⇒ 永久 create 的 `totalMana++` 落成 `ps.MaxEnergy += n; ctx.Vars.AddManaBonus(owner, n)`（旧 DoEnergy 同款，见 GameplayVariables.manaBonusSeat0 注释）。
//   【C. ca50 buffHand 的整条链】
//     I `AbilityLogic.cs:714-815`（chosenAbility==buffHand、非 whileInPlay 支）：`handBuff.GetNewInstanceOfThisEffect()`；cardEffect.enchantingCard=thisCard；
//       originalIsPlayer=thisCard.is_player；isHandBuff=true；然后按 **HandEffect.playersAffected(+0x18)** 分派（⛔ 不是逻辑级 playersAffected）：
//         == Self(10) → AddHandEffect(thisCard.is_player, …) 一次；!= Both(0) 则无；== Both 也 AddHandEffect(thisCard.is_player,…)。
//         另一段：== Enemy(20) → AddHandEffect(!isPlayer)；!= Both 无；== Both → AddHandEffect(!isPlayer)。
//       ⇒ Self=只自己手；Enemy=只敌方手；**Both(0，也就是 truth 省略该键的默认值)=两只手各调一次**。
//       本波 5 行 HandEffect.playersAffected：AM40=0(Both)、GSC54=10(Self)、SAU60=0(Both)、TL54=10(Self)、UM53=0(Both)。truth/engine 两边一致（cards_engine.json abilityBuffs[].pa）。
//       ⚠️ 逻辑级 playersAffected（AM40/GSC54=10）在这条支里一次不读。
//     I `BattleManager.cs:17114-17209` / G `BattleManager__AddHandEffect.c:1-101`：只入队 action type 0x19，携带 isPlayer / HandEffect / caster / priority。
//     G `BattleManager__ResolveAddHandEffect.c:92-114`：isPlayer ? playerHand(bm+0xd0) : enemyHand(bm+0xd8) → `PlayerHand.AddHandEffect`。
//     G `PlayerHand__AddHandEffect.c:88-139`：① `cardEffect.doNotStack(+0x75)=1`；把这条 HandEffect 收进该手 `activeEffects(+0x48)`（= 我们 `PlayerState.HandEffectRecords`），**无条件**（一张没命中/敌方手也登记）；
//       ② 遍历该手 `currentHand(+0x50)` 逐张 `FilterMethods.CheckIfMeetsCriteria(enchantingCard, card, card, handEffect.targetCriteria(+0x20), 0)` → 命中就 `CardScript.AddEffect(card, cardEffect, −1)`。
//     G `FilterMethods__CheckIfMeetsCriteria.c:209-330`（I `FilterMethods.cs:14-710`）：通用档先比 **thisCard.isPlayer(+0x40) == evaluatedCard.isPlayer(+0x40)** ⇒ 看 friendlyUnits(+0x14)，否则看 enemyUnits(+0x15)；
//       再看 includeSelf/excludeSelf/英雄排除/残骸；卡种门（raw+0x94）：Tactic(20) ⇒ includeSpells(+0x18)、Minion(0) ⇒ includeMinions(+0x17)、Hero(10) ⇒ includeHero(+0x16)、Whispers(40) ⇒ includeWhispers(+0x19)；spellType(+0x68)；conditions；keywordFilter(+0x2c) 比 `RawCardScript.IsKeyword`。
//       ⇒ **Both 的第二趟（敌方手）里，5 行的 criteria 都只有 friendlyUnits=1、enemyUnits=0 ⇒ 一张都不可能命中**；该趟唯一的产物是敌方手记录表里一条永远不会贴到任何牌上的惰性记录。
//         本引擎 `HandCardMatchesAbilityBuff` 走的是卡面级 `TargetCriteriaEval.MatchesRawCard`（不看 friendlyUnits），若把 Both 直接交给旧 `AttachHandAbilityBuff` 会把敌方手也降价（错）。本执行体只在 **caster 自己的手** 落记录与贴牌；
//         原版敌方手那条惰性记录不建模（对局状态/费用/提示/次数核销全不可观测；见 notes §C 的等价性说明）。
//         GSC54/TL54 Self 本就只调自己手；5 行合计可观测效果 = 只影响施放者自己手牌。
//     G `EntityScript__get_CurrentCost.c:30-92`：当前费 = clamp0(印价 + Σ activeEffects 的 buffType2 costChange)。本引擎唯一费用账 = `ctx.CostMods` / `RuleCore.CostOf`。
//       ⇒ 每次 AddHandEffect 命中一张，就在该实例上钉一条 `CostMod{Player=HandOf=施放方, Key="*", HandInstanceId=inst.Id, Delta=costChange, ExpireTurn=untilEndOfTurn?ctx.Turn:-1, Tag="B07手牌增益#<RecordId>"}`。
//       原版 `CardScript__AddEffect.c:331-459`：合并的前提含 `新.doNotStack(+0x75)==0`；PlayerHand.AddHandEffect 已把新记录置 doNotStack=1 ⇒ **每次施放对每张命中手牌各追加一条独立记录**（同卡多张、多次施放全部线性相加）。本引擎每次施放发新 RecordId + 新 Tag；CostOf 求和 ⇒ 等价。
//       untilEndOfTurn=0（SAU60）= 永久记录，**不会在回合末消失**：留在 HandEffectRecords 里，后续进手的合格牌也吃上，直到 limitedUses 用完被摘。
//     G `PlayerHand__CardPlayedWithEffects.c:15-52`：倒序扫 activeEffects；`limitedUses(+0x28) 且 打出的牌的效果表 Contains 该条 cardEffect` ⇒ `numberOfUses(+0x2c)--`；`<1` ⇒ `RemoveHandEffectAt`。
//       ⇒ limitedUses 是**开关**、numberOfUses 是次数；被加成的牌每打出一张消耗 1 次（全局共享，不是每张一份）；没吃着减费的牌打出不消耗；不限次(limitedUses=0)永不因次数摘。
//     G `PlayerHand__RemoveHandEffectAt.c:30-40` + `CardScript__RemoveEffect.c`：从 activeEffects 摘记录，再把这条 cardEffect 从每张还带着它的手牌 activeEffects 里摘 ⇒ 其余手牌立刻回印价。
//     G `PlayerHand__UpdateCardEffects.c:95-190,332-334`（I `PlayerHand.cs:745-940`）：`if (endOfTurn)` 内 `untilEndOfTurn(+0x32)` **无条件**摘；`IsPlayerTurn() != originalIsPlayer` 时 `+0x33/+0x35` 摘；`IsPlayerTurn()==enchantingCard.isPlayer` 时 `+0x34` 摘；不读持牌者是谁。
//       调用点：G `BattleManager__ResolveEndTurn.c:678/680` 传 1（双方手都扫）；其余 ResolveAction 等传 0 只处理 extrinsic（本波 5 行 extrinsic=0 ⇒ 与离场清扫无关）。
//       ⇒ 本波 AM40/GSC54/TL54/UM53 untilEndOfTurn=1：在结束这一回合时从记录表与所有手牌上摘掉；SAU60 无 until* ⇒ 不因回合结束而摘。
//     G `PlayerHand__SetupCardInHand.c:38-74`：新牌进手时遍历 activeEffects 逐条 CheckIfMeetsCriteria(enchantingCard…)，命中且未含 ⇒ AddEffect ⇒ 后进手的合格牌也吃减费。
//     G `CardScript__ResetToValuesInHand.c:45-70`：回手/洗回/偷/变身重置清空 activeEffects ⇒ 旧减费记录清空。
//   【D. 3 条 ca50 行同 logic 的 manaBuff 是**死字段**】I `AbilityLogic.cs:341-382,714-815,1466-1493`：PlayAbility 先按 chosenAbility 走巨型 switch；50 只进 buffHand 支，1466+ 的 buffMana 读取只在 chosenAbility==buffMana(60) 支内；全文件 `manaBuff` 读取处仅 1466-1493 与 DeepCopy。truth 这 3 行 chosenAbility=50，且卡面文字（Full/Divination/Digestion/Hive）无「回能」句 ⇒ **原版不会执行那格 manaBuff**，本执行体同样忽略；形状闸仍逐格核对它未被篡改（防未来数据改派系）。
//
// ── 生命周期 / 本引擎落法（与既有 HandEffect 机器同一本账，不另造状态）────────────────────────────────────────────
//   · 登记：`PlayerState.HandEffectRecords.Add(entry)`（entry.Spec = cards_engine 归一化的 AbilityBuffSpec；entry.Op=null；Source="B07MH|"+cardId 作本族标识；Uses=共享盒；Expire=EndOfTurn/Never；ExpireTurn=ctx.Turn/0）。
//     同一 entry 对象加进每张命中的 `inst.HandEffects`（= 原版同一记录发给 N 张牌、共用一个计数盒）。
//   · 推出（打出）：① 兵种/载具（unit）走既有 `RuleCore.PlayCard → ApplyHandBuffs`：收 Uses 盒、清该份 HandEffects、核销次数，归零走既有 `RemoveHandEffectFromHand`（沿 RecordId/Uses 从记录表与其余手牌摘同一条）；
//     ② 战术/防御（cardType20，SAU60/UM53 的 criteria 含 includeSpells，会命中它们）在本文件新增的 `StructuredManaHandBuffOnTacticPlayed` 做同一件事（既有引擎原本只在单位路调 ApplyHandBuffs；此钩子只动本族 Tag 的条目与费用，不影响旧牌）。
//     ③ 本族 CostMod 清理：`StructuredManaHandBuffReconcilePinned(ctx)`（ApplyHandBuffs / ExpireHandBuffs 末尾各一行）——一条本族 Tag 的 CostMod 只有在其 HandInstanceId 那份牌**此刻仍在自己手牌里且身上还带着同 RecordId 的本族记录**时才保留；否则摘。
//        另有 `StructuredManaHandBuffResetForInstance` 在同 `StructuredCostBuffClearPinnedForInstance` 的重置行（EffectResolver.ResetHandCardToValuesInHand）调用：清该份的本族 HandEffects + 该份 Tagged CostMod（对应 ResetToValuesInHand 清 activeEffects；不核销次数）。
//        丢弃/消失离手既有 `RuleCore.RemoveCostEffects(inst)` 已按 HandInstanceId 全摘（含本族 Tag）。
//   · 到期：既有 `RuleCore.ExpireHandBuffs(endOfTurn:true)`（EndTurn 末尾）会按 entry.Expire==EndOfTurn 从记录表与所有手牌摘掉；本文件在其末尾追加 Reconcile ⇒ 被摘牌的 Tagged CostMod 当场移除，CostOf 立刻回印价（不等到下个 BeginTurn 的 ExpireCostMods）。
//   · 新进手：既有 `RuleCore.SetupCardInHand → HandEffectFits(Spec 支) → AttachHandEffectCopy → AttachHandAbilityBuffCopy`；本文件在 `AttachHandAbilityBuffCopy` 顶部加一条**只认本族 Source 前缀**的分流 → `StructuredManaHandBuffAttachCopy`：同份已有同 RecordId 不补；按 caster 自己手牌的运行时判据（MatchesRawCard，friendly 恒成立只因为只在本方手）命中则钉 Tagged CostMod + 挂同一 entry。既有附魔模板的 Spec 记录（Source 不带本前缀）一字不改。
//   · 计数：`StructuredManaHandBuffExecutionsForTest` 每次真正进入本族执行体（资源：关键词/数值触发或战术 wrapper；手牌：ca50 战术正文）= +1；后进手补挂、到期清扫、Reconcile **不计**。漂移/未命中回落旧路恒不增。与既有各 owner 计数互不写。
//   · ⚠️ 模型差（如实标）：原版 Both 行在敌方手 activeEffects 里那条永远贴不上牌的惰性记录不建；本族 RecordId 用引擎全局发号器；CostMod 物理清理是「在打出的 Tick / EndTurn Tick 主动扫」而非原版逐卡 RemoveEffect 即时回调，但 CostOf 读数在每一可操作时点一致。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>本族 CostMod.Tag 前缀；完整 Tag = 前缀 + HandEffect.RecordId（十进制）。</summary>
        public const string StructuredManaHandBuffTagPrefix = "B07手牌增益#";
        /// <summary>本族 HandEffect.Source 前缀；= 前缀 + truth 卡 id。用来把本族的记录/效果与旧文本、附魔模板 Spec 记录分开。</summary>
        public const string StructuredManaHandBuffSourcePrefix = "B07MH|";

        sealed class StructuredManaHandBuffRow
        {
            public string CardId, Name, Lane, Keyword;
            public bool IsHand;
            public int TriggerNumber, Ca, Pa;
            // 逻辑级 targetCriteria 期望（未列的格一律 0；HasTc=false 时要求整格 absent）
            public bool HasTc;
            public int TcTa, TcFriendly, TcEnemy, TcHero, TcMinions, TcSpells, TcWhispers, TcSelf, TcKeyword, TcMaxTargets, TcSelect;
            // manaBuff 快照（11 格；HasMana=true 时逐格相等）
            public bool HasMana;
            public int ManaAmount, MFriendly, MEnemy, MCreate, MRefill, MUntilEot, MPsychic, MPlasma, MSpirit, MFaith, MQuest;
            // handBuff 快照（HasHand=true 时）
            public bool HasHand;
            public int HbPa, HbLimited, HbNumUses, HbCostChange, HbUntilEot;
        }

        sealed class StructuredManaHandBuffPlan
        {
            public StructuredManaHandBuffRow Row;
            public CardDef Card;
            public string CardId;
            public bool IsHand;
            public CardDatabase.AbilityBuffSpec HandSpec;
        }

        // ── 白名单（15 行 / 15 卡）。逐字段 = 2026-12-30 现读 cards_truth.json 该卡唯一 ability[0].logic[0] + cards_engine.json 归一化 abilityBuffs/pa 的审计快照。⛔ 别按名字通配。──
        static StructuredManaHandBuffRow MhbManaRow(string id, string name, string lane, string keyword, int trigger, int ca, int pa,
                                                    int ta, int amount, int friendly, int create, int refill, int spirit, int quest)
        {
            return new StructuredManaHandBuffRow
            {
                CardId = id, Name = name, Lane = lane, Keyword = keyword, TriggerNumber = trigger, Ca = ca, Pa = pa,
                HasTc = ta != 0, TcTa = ta,
                HasMana = true, ManaAmount = amount, MFriendly = friendly, MEnemy = 0, MCreate = create, MRefill = refill,
                MUntilEot = 0, MPsychic = 0, MPlasma = 0, MSpirit = spirit, MFaith = 0, MQuest = quest,
            };
        }

        static StructuredManaHandBuffRow MhbHandRow(string id, string name, int pa, int hbPa, int costChange, int untilEot,
                                                    int limitedUses, int numberOfUses, int ta, int minions, int spells, int keyword, bool inertMana)
        {
            return new StructuredManaHandBuffRow
            {
                CardId = id, Name = name, Lane = "tactic", Keyword = null, IsHand = true, TriggerNumber = 0, Ca = 50, Pa = pa,
                HasHand = true, HbPa = hbPa, HbLimited = limitedUses, HbNumUses = numberOfUses, HbCostChange = costChange, HbUntilEot = untilEot,
                HasTc = true, TcTa = ta, TcFriendly = 1, TcMinions = minions, TcSpells = spells, TcKeyword = keyword,
                // 惰性 manaBuff（ca50 不读；truth 原样）：SAU60/TL54/UM53 = {manaAmount:1,friendlyPlayer:1,refillMana:1}
                HasMana = inertMana, ManaAmount = inertMana ? 1 : 0, MFriendly = inertMana ? 1 : 0, MRefill = inertMana ? 1 : 0,
            };
        }

        static readonly StructuredManaHandBuffRow[] _structuredManaHandBuffRows =
        {
            // ── 纯资源 10 ──────────────────────────────────────────────────────────────────────────────
            //                              id        name                        lane      kw       trig ca pa  ta  amt friendly create refill spirit quest
            MhbManaRow("ASH55", "Aspect Shrine",       "tactic", null,      0, 60,  0,  0,   2, 1, 1, 1, 1, 0),   // 只加 2 灵魂石（spirit 分支先判）
            MhbManaRow("ASH51", "Infinity Circuit",    "tactic", null,      0, 60,  0,  0,   5, 1, 1, 1, 1, 0),   // 只加 5 灵魂石
            MhbManaRow("AM46",  "High Command",        "tactic", null,      0, 60,  0,  0, 100, 1, 0, 1, 0, 0),   // refill only ×100：补到上限
            MhbManaRow("GSC63", "Alien Idol",          "tactic", null,      0, 60, 10,  0,   1, 1, 0, 1, 0, 0),   // refill 1
            MhbManaRow("UM32",  "Tactical Insight",    "tactic", null,      0, 60,  0,  0,   2, 1, 0, 1, 0, 0),   // refill 2
            MhbManaRow("DA61",  "Plasma Generator",    "tactic", null,      0, 60, 10, 20,   1, 1, 1, 0, 0, 0),   // create only 1：上限+1 当前不动（targetCriteria ta20 / pa10 是 truth 原样，ca60 不读）
            MhbManaRow("DA4",   "Intercessor",         "kw",     "rally",  0, 60, 10,  0,   1, 1, 0, 0, 0, 1),   // Rally → 任务点 +1
            MhbManaRow("DA6",   "Sergeant Taaman",     "kw",     "slay", 120, 60, 10,  0,   1, 1, 0, 0, 0, 1),   // Slay → 任务点 +1
            MhbManaRow("DA9",   "Aggressor",           "kw",     "strike",580,60, 10,  0,   1, 1, 0, 0, 0, 1),   // Strike → 任务点 +1
            MhbManaRow("DA10",  "Black Knight",        "kw",     "slay", 120, 60, 10,  0,   1, 1, 0, 0, 0, 1),   // Slay → 任务点 +1
            // ── 手牌费用增益 5 ──────────────────────────────────────────────────────────────────────────
            //                              id        name                      pa hbPa cost untilEOT lim uses ta min spells kw inertMana
            MhbHandRow("AM40",  "Full Throttle",          10,  0, -2, 1, 1, 1, 10, 1, 0, 10, false),   // 自己的载具 −2；Both 敌方手全不命中；限 1 次；回合末摘
            MhbHandRow("GSC54", "Rampant Infestation",    10, 10, -3, 1, 0, 0, 10, 1, 0,  0, false),   // 自己的部队 −3；不限次；回合末摘
            MhbHandRow("SAU60", "Divination Menhir",       0,  0, -1, 0, 1, 1, 50, 0, 1,  0, true),    // 自己的法术 −1；**不过期**；限 1 次；同 logic manaBuff 死字段
            MhbHandRow("TL54",  "Digestion Pool",          0, 10, -2, 1, 1, 1, 50, 1, 0,  0, true),    // 自己的部队 −2；限 1 次；回合末摘；manaBuff 死字段
            MhbHandRow("UM53",  "Hive Factory",            0,  0, -1, 1, 1, 1, 50, 1, 1,  0, true),    // 自己的任意牌 −1；限 1 次；回合末摘；manaBuff 死字段
        };

        /// <summary>本族真实进入执行体的次数（只增；只做灭自证，不参与规则）。</summary>
        public static int StructuredManaHandBuffExecutionsForTest { get; private set; }
        public static void ResetStructuredManaHandBuffForTest() { StructuredManaHandBuffExecutionsForTest = 0; }
        public static int StructuredManaHandBuffCountForTest { get { return _structuredManaHandBuffRows.Length; } }
        public static string[] StructuredManaHandBuffIdsForTest()
        {
            var ids = new string[_structuredManaHandBuffRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredManaHandBuffRows[i].CardId;
            return ids;
        }

        static StructuredManaHandBuffRow FindStructuredManaHandBuffRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredManaHandBuffRows.Length; i++)
                if (string.Equals(_structuredManaHandBuffRows[i].CardId, id, StringComparison.Ordinal)) return _structuredManaHandBuffRows[i];
            return null;
        }

        static readonly HashSet<string> _structuredManaHandBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredManaHandBuffDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredManaHandBuffDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B07-MHB] 白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>targetCriteria 逐格等于快照（36 格 + 两引用表；只允许快照写明的非零格）。HasTc=false 时走 TruthCriteriaAbsent。</summary>
        static bool MhbCriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredManaHandBuffRow w)
        {
            if (!w.HasTc) return TruthCriteriaAbsent(c);
            if (c == null) return false;
            if (c.targetsAffected != w.TcTa) return false;
            if (c.friendlyUnits != w.TcFriendly || c.enemyUnits != w.TcEnemy) return false;
            if (c.includeHero != w.TcHero || c.includeMinions != w.TcMinions || c.includeSelf != w.TcSelf) return false;
            if (c.includeSpells != w.TcSpells || c.includeWhispers != w.TcWhispers) return false;
            if (c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0) return false;
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != w.TcKeyword || c.excludeRace != 0) return false;
            if (c.traitsFilter != 0 || c.conditionsFilter != 0 || c.excludeTrait != 0 || c.excludeCondition != 0) return false;
            if (c.maxTargets != w.TcMaxTargets || c.targetSelectMethod != 0) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != w.TcSelect) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            return true;
        }

        static bool MhbManaBuffEquals(CardAbilitiesTruth.ManaBuffDto m, StructuredManaHandBuffRow w)
        {
            if (m == null) return !w.HasMana;
            return m.manaAmount == w.ManaAmount && m.friendlyPlayer == w.MFriendly && m.enemyPlayer == w.MEnemy
                && m.createMana == w.MCreate && m.refillMana == w.MRefill && m.untilEndOfTurn == w.MUntilEot
                && m.psychicMana == w.MPsychic && m.plasmaMana == w.MPlasma && m.spiritStoneMana == w.MSpirit
                && m.faithMana == w.MFaith && m.questPoints == w.MQuest;
        }

        /// <summary>handBuff.cardEffect（BuffDto）逐格等于本族手牌行快照：只有 untilEndOfTurn / buffType=2 / costChange 三格可取非零，且与快照一致；其余 23+ 格必须全默认。</summary>
        static bool MhbHandCardEffectMatches(CardAbilitiesTruth.BuffDto b, StructuredManaHandBuffRow w)
        {
            if (b == null) return false;
            if (b.buffType != 2 || b.costChange != w.HbCostChange || b.untilEndOfTurn != w.HbUntilEot) return false;
            if (b.costChange == 0) return false;
            return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.untilPlayerTurnStart == 0
                && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                && b.trait == 0 && b.traitValue == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0 && b.rangeAttackValueOptions == 0
                && b.armourChange == 0 && b.armourValueOptions == 0 && b.healthChange == 0 && b.healthValueOptions == 0
                && b.costValueOptions == 0 && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0
                && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0
                && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText)
                && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
        }

        static bool MhbHandBuffMatches(CardAbilitiesTruth.HandBuffDto h, StructuredManaHandBuffRow w)
        {
            if (h == null || !w.HasHand) return h == null && !w.HasHand;
            if (h.playersAffected != w.HbPa || h.limitedUses != w.HbLimited || h.numberOfUses != w.HbNumUses) return false;
            if (!MhbHandCardEffectMatches(h.cardEffect, w)) return false;
            // handBuff.targetCriteria：ta / friendlyUnits / includeMinions / includeSpells / keywordFilter（+ 其余格全 0）
            var hc = new StructuredManaHandBuffRow { HasTc = true, TcTa = w.TcTa, TcFriendly = w.TcFriendly, TcMinions = w.TcMinions, TcSpells = w.TcSpells, TcKeyword = w.TcKeyword };
            return MhbCriteriaMatchesRow(h.targetCriteria, hc);
        }

        /// <summary>cards_engine 归一化 AbilityBuffSpec 是否与本族快照一致（防 truth/engine 两列打架；只用于贴牌/到期/次数读取）。</summary>
        static bool MhbEngineHandSpecMatches(CardDatabase.AbilityBuffSpec s, StructuredManaHandBuffRow w)
        {
            if (s == null || !s.IsHandBuff || !w.HasHand) return false;
            if (s.Ab != 0 || s.Lg != 0) return false;
            if (s.BuffType != 2 || s.CostChange != w.HbCostChange || s.UntilEndOfTurn != w.HbUntilEot) return false;
            if (s.PlayersAffected != w.HbPa || s.LimitedUses != w.HbLimited || s.NumberOfUses != w.HbNumUses) return false;
            if (s.UntilPlayerTurnStart != 0 || s.UntilEnemyTurnStart != 0 || s.UntilFollowingPlayerTurnStart != 0 || s.UntilNextAttack != 0) return false;
            if (s.Extrinsic != 0 || s.ExtrinsicVariable != 0 || s.CostValueOptions != 0 || s.RandomValueChange != 0 || s.PermanentBuff != 0 || s.DoNotStack != 0) return false;
            if (s.Trait != 0 || s.TraitValue != 0 || s.NewRace != 0 || s.MeleeAttackChange != 0 || s.RangeAttackChange != 0 || s.ArmourChange != 0 || s.HealthChange != 0) return false;
            if (s.MeleeAttackValueOptions != 0 || s.RangeAttackValueOptions != 0 || s.ArmourValueOptions != 0 || s.HealthValueOptions != 0) return false;
            if (s.MarkOfChaosType != 0 || s.DaemonHostType != 0 || s.MutationType != 0 || s.EnchantmentPathId != 0 || !string.IsNullOrEmpty(s.EnchantmentId)) return false;
            var c = s.Criteria;
            if (c == null) return false;
            return c.TargetsAffected == w.TcTa && c.FriendlyUnits == w.TcFriendly && c.EnemyUnits == 0
                && c.IncludeMinions == w.TcMinions && c.IncludeSpells == w.TcSpells && c.IncludeHero == 0 && c.IncludeSelf == 0
                && c.IncludeWhispers == 0 && c.IncludeRemnants == 0 && c.IncludeHeroParts == 0 && c.IncludeWeapons == 0
                && c.KeywordFilter == w.TcKeyword && c.ExcludeRace == 0 && c.TraitsFilter == 0 && c.MaxTargets == 0
                && c.SelectFromChooseResolution == 0 && c.SpellType == 0 && c.ArmyFilter == 0 && c.ChosenArmy == 0
                && (c.FilterSpecificCardIds == null || c.FilterSpecificCardIds.Length == 0);
        }

        /// <summary>
        /// 本族严格形状闸：白名单 id + live truth 恰 1 ability / 1 logic + ability 头字段/四 criteria 全默认 + ca∈{60,50} + 逐格快照相等 + 无混入任何外族载荷/倍率/概率。
        /// 任一不符 ⇒ warning **一次** + false（整张卡整条回落旧路）。whitelist 外直接 false、不读 truth。
        /// </summary>
        static bool TryGetStructuredManaHandBuffPlan(CardDef card, out StructuredManaHandBuffPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredManaHandBuffRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredManaHandBuffDrift(card.Id, "truth 缺卡 / abilities 数≠1"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredManaHandBuffDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredManaHandBuffDrift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredManaHandBuffDrift(card.Id, "ability 级 criteria 非空（带闸门/事件筛选的触发不归本波）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredManaHandBuffDrift(card.Id, "logic 行数≠1（同 ability 还有兄弟 logic）"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredManaHandBuffDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredManaHandBuffDrift(card.Id, "ca 漂移 " + lg.chosenAbility + "≠" + w.Ca); return false; }
            if (lg.playersAffected != w.Pa) { NoteStructuredManaHandBuffDrift(card.Id, "逻辑级 playersAffected 漂移 " + lg.playersAffected + "≠" + w.Pa); return false; }
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredManaHandBuffDrift(card.Id, "fm/chance/checkIfCasterInPlay 非零"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredManaHandBuffDrift(card.Id, "multiplier 非空（动态倍率不归本波）"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthSummonNeutral(lg.summon) || !PilotTruthBuffNeutral(lg.buff))
            { NoteStructuredManaHandBuffDrift(card.Id, "附带非本族载荷（damage/heal/summon/buff 非中性）"); return false; }
            // ⚠️ 首跑回填（4abc0096 首跑 90/23/7 根因）：手牌 5 行 truth 的**逻辑级** targetCriteria 缺席（Unity JsonUtility 物化成全 0 默认实例）；
            //   MhbCriteriaMatchesRow(w) 里的 TcTa/TcMinions/… 是 **handBuff.targetCriteria** 的快照，只可供 MhbHandBuffMatches 建临时行用，
            //   ⛔ 不能拿它去比逻辑级 criteria（否则 5 行全被判「逻辑级 targetCriteria 漂移」→ 整行回落旧路）。逻辑级：手牌行必须整格 absent；mana 行照快照（仅 DA61 ta20）。
            if (w.IsHand ? !TruthCriteriaAbsent(lg.targetCriteria) : !MhbCriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredManaHandBuffDrift(card.Id, "逻辑级 targetCriteria 与快照不一致"); return false; }
            if (!MhbManaBuffEquals(lg.manaBuff, w)) { NoteStructuredManaHandBuffDrift(card.Id, "manaBuff 与快照不一致（含惰性死字段漂移）"); return false; }
            if (w.IsHand)
            {
                if (!MhbHandBuffMatches(lg.handBuff, w)) { NoteStructuredManaHandBuffDrift(card.Id, "handBuff / cardEffect / 其 targetCriteria 与快照不一致"); return false; }
                var rows = CardDatabase.AbilityBuffsOf(card);
                if (rows == null) { NoteStructuredManaHandBuffDrift(card.Id, "cards_engine abilityBuffs 列缺失"); return false; }
                CardDatabase.AbilityBuffSpec hs = null; int handRows = 0;
                for (int i = 0; i < rows.Count; i++)
                {
                    var r = rows[i]; if (r == null) continue;
                    if (r.IsHandBuff && r.Ab == 0 && r.Lg == 0) { hs = r; handRows++; }
                }
                if (handRows != 1 || !MhbEngineHandSpecMatches(hs, w)) { NoteStructuredManaHandBuffDrift(card.Id, "cards_engine abilityBuffs[handBuff] 缺失/与快照不一致"); return false; }
                plan = new StructuredManaHandBuffPlan { Row = w, Card = card, CardId = card.Id, IsHand = true, HandSpec = hs };
                return true;
            }
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) { NoteStructuredManaHandBuffDrift(card.Id, "mana 行附带非中性 handBuff（外族载荷）"); return false; }
            if (!lg.HasManaPayload()) { NoteStructuredManaHandBuffDrift(card.Id, "manaBuff 全默认（无载荷）"); return false; }
            plan = new StructuredManaHandBuffPlan { Row = w, Card = card, CardId = card.Id, IsHand = false };
            return true;
        }

        static bool MhbKeywordMatchesPlan(string keyword, StructuredManaHandBuffPlan plan)
        {
            if (plan == null || plan.IsHand || plan.Row.Lane != "kw" || string.IsNullOrEmpty(plan.Row.Keyword) || string.IsNullOrEmpty(keyword)) return false;
            string reqName = TriggerNameOfKeyword(keyword);
            string rowName;
            if (reqName == null || !CardDef.TryAbilityTriggerNameOfNumber(plan.Row.TriggerNumber, out rowName)) return false;
            return string.Equals(reqName, rowName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>关键词入口 owner：只认白名单 kw 行（DA4 rally / DA6、DA10 slay / DA9 strike）且关键词↔trigger 名对得上。</summary>
        internal static bool StructuredManaHandBuffOwnsKeyword(CardDef card, string keyword)
        {
            StructuredManaHandBuffPlan p;
            return TryGetStructuredManaHandBuffPlan(card, out p) && MhbKeywordMatchesPlan(keyword, p);
        }

        /// <summary>数值触发入口 owner：只认白名单 kw 行的 trigger（0 Rally / 120 Slay / 580 Strike）。战术行不在此路。</summary>
        internal static bool StructuredManaHandBuffOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredManaHandBuffPlan p;
            return TryGetStructuredManaHandBuffPlan(card, out p) && !p.IsHand && p.Row.Lane == "kw" && p.Row.TriggerNumber == triggerNumber;
        }

        /// <summary>战术/防御正文入口 owner：白名单里的战术/防御行（6 mana + 5 hand = 11 行；trigger0 ThisCardPlayed）。</summary>
        internal static bool StructuredManaHandBuffOwnsTacticCard(CardDef card)
        {
            StructuredManaHandBuffPlan p;
            return TryGetStructuredManaHandBuffPlan(card, out p) && p.Row.Lane == "tactic";
        }

        /// <summary>战术正文 body owner：白名单战术/防御行；chosen 带 Synapse 时与既有各波同口径整条让回旧路（避免半结构化/双 owner）。</summary>
        internal static bool StructuredManaHandBuffOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredManaHandBuffOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        /// <summary>CanPlayTactic/PlayTacticCore 用：本族白名单战术/防御行 truth 全是非点定（无 targeted / 无 ta30）；旧正文误标需点定时按 truth 视为 auto-all 清 spec。</summary>
        internal static bool StructuredManaHandBuffTacticIsAutoAll(CardDef card, UnitState chosen)
        {
            StructuredManaHandBuffPlan p;
            if (!TryGetStructuredManaHandBuffPlan(card, out p) || p.Row.Lane != "tactic") return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        public static bool StructuredManaHandBuffOwnsKeywordForTest(CardDef card, string keyword) { return StructuredManaHandBuffOwnsKeyword(card, keyword); }
        public static bool StructuredManaHandBuffOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredManaHandBuffOwnsTriggerNumber(card, triggerNumber); }
        public static bool StructuredManaHandBuffOwnsTacticForTest(CardDef card) { return StructuredManaHandBuffOwnsTacticCard(card); }
        public static bool StructuredManaHandBuffOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredManaHandBuffOwnsTacticBody(card, chosen); }
        public static bool StructuredManaHandBuffTacticIsAutoAllForTest(CardDef card, UnitState chosen) { return StructuredManaHandBuffTacticIsAutoAll(card, chosen); }

        // ==========================================================================================
        //  资源执行体（ca60 buffMana）：ProcessManaBuff 的分支次序 + AddNewMana/RefillOneMana/DoFactionResource
        // ==========================================================================================
        internal static int ExecuteStructuredManaHandBuffKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredManaHandBuffPlan plan;
            if (!TryGetStructuredManaHandBuffPlan(carrier.Card, out plan) || plan.IsHand || !MhbKeywordMatchesPlan(keyword, plan)) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0 || owner > 1) { ctx.Log("⚠️ B07 资源/手牌结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            return RunStructuredManaBuffRow(ctx, owner, carrier, plan, "结构化B07资源·" + plan.CardId + "·" + keyword);
        }

        internal static int ExecuteStructuredManaHandBuffTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredManaHandBuffPlan plan;
            if (!TryGetStructuredManaHandBuffPlan(carrier.Card, out plan) || plan.IsHand || plan.Row.Lane != "kw" || plan.Row.TriggerNumber != triggerNumber) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0 || owner > 1) { ctx.Log("⚠️ B07 资源/手牌结构化：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            return RunStructuredManaBuffRow(ctx, owner, carrier, plan, "结构化B07资源·" + plan.CardId + "·trigger" + triggerNumber);
        }

        static int RunStructuredManaBuffRow(BattleContext ctx, int owner, UnitState carrier, StructuredManaHandBuffPlan plan, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || plan.IsHand || owner < 0 || owner > 1) return 0;
            var w = plan.Row;
            StructuredManaHandBuffExecutionsForTest++;
            ctx.Log(by + "：ca60 buffMana amount=" + w.ManaAmount + " friendly=" + w.MFriendly + " create=" + w.MCreate + " refill=" + w.MRefill
                  + " spirit=" + w.MSpirit + " faith=" + w.MFaith + " quest=" + w.MQuest + "（原版 ProcessManaBuff 分支次序 ①spirit ②faith ③quest ④普通法力）");

            if (w.MSpirit != 0)
            {
                // ① spiritStoneMana：只加灵魂石；create/refill 两旗（ASH55/ASH51 truth 里都为 1）**不被读**。
                var op = new EffectOp { Verb = "gainspirit", Amount = w.ManaAmount, Source = "[" + by + "] manaBuff.spiritStoneMana" };
                return DoFactionResource(ctx, owner, by, op, "spirit", new List<string>()) ? 1 : 0;
            }
            if (w.MFaith != 0)
            {
                var op = new EffectOp { Verb = "gainfaith", Amount = w.ManaAmount, Source = "[" + by + "] manaBuff.faithMana" };
                return DoFactionResource(ctx, owner, by, op, "faith", new List<string>()) ? 1 : 0;
            }
            if (w.MQuest != 0)
            {
                // ③ 任务点：原版 ProcessManaBuff 用 AddManaBuff 时带来的 actingCard = thisCard（载体）当来源卡广播。
                //    DoFactionResource 的取源优先级 FactionSourceCard > ActingUnit > CardPlaySource ⇒ 兵种行把作用域钉成「载体自己」。
                var op = new EffectOp { Verb = "gainquest", Amount = w.ManaAmount, Source = "[" + by + "] manaBuff.questPoints" };
                var prevAct = ctx.ActingUnit; var prevFaction = ctx.FactionSourceCard;
                try
                {
                    if (carrier != null) { ctx.ActingUnit = carrier; ctx.FactionSourceCard = null; }
                    return DoFactionResource(ctx, owner, by, op, "quest", new List<string>()) ? 1 : 0;
                }
                finally { ctx.ActingUnit = prevAct; ctx.FactionSourceCard = prevFaction; }
            }

            // ④ 普通法力：逐点执行（amount 可能是 100）。psychic/plasma 不读（原版如此）。
            var ps = ctx.Players[owner];
            int e0 = ps.Energy, m0 = ps.MaxEnergy, bonus0 = ctx.Vars.ManaBonus(owner);
            int points = w.ManaAmount;
            if (points > 0)
            {
                for (int i = 0; i < points; i++)
                {
                    if (w.MCreate != 0)
                    {
                        // PlayerManager.AddNewMana(filledMana: refillMana, untilEndOfTurn: untilEndOfTurn[本族白名单全 0])
                        ps.MaxEnergy++;
                        ctx.Vars.AddManaBonus(owner, 1);
                        if (w.MRefill != 0 && ps.Energy < ps.MaxEnergy) ps.Energy++;
                    }
                    else if (w.MRefill != 0)
                    {
                        // PlayerManager.RefillOneMana：if (unusedMana != totalMana) unusedMana++（逐点；不是一次 Min）
                        if (ps.Energy != ps.MaxEnergy) ps.Energy++;
                    }
                    // create=0 && refill=0：原版两支都不做（空转 amount 次）
                }
            }
            else if (points < 0)
            {
                // 原版负 amount 第二循环（create → DestroyManaSlot；否则 refill → UseMana(1)）。白名单 15 行 manaAmount 全为正；形状闸不接受负/0，此支生产不可达，仅照抄结构以免静默：
                for (int i = 0; i < -points; i++)
                {
                    if (w.MCreate != 0)
                    {
                        if (ps.MaxEnergy > 0) { ps.MaxEnergy--; ctx.Vars.AddManaBonus(owner, -1); if (ps.Energy > ps.MaxEnergy) ps.Energy = ps.MaxEnergy; }
                    }
                    else if (w.MRefill != 0)
                    {
                        if (ps.Energy > 0) ps.Energy--; else ps.Energy = 0;
                    }
                }
            }
            string what;
            if (w.MCreate != 0) what = "createMana：能量槽上限 +" + points + "（当前" + (w.MRefill != 0 ? "亦 +" + points : "不动") + "，永久）";
            else if (w.MRefill != 0) what = "refillMana：逐点补当前能量（RefillOneMana ×" + points + "，夹在上限内，不动上限）";
            else what = "create/refill 皆 0：不产生任何变化（原版空转）";
            ctx.Log(by + "：「" + plan.Card.Name + "」" + what + " ⇒ 能量 " + e0 + "/" + m0 + " → " + ps.Energy + "/" + ps.MaxEnergy
                  + "；ManaBonus " + bonus0 + " → " + ctx.Vars.ManaBonus(owner) + "（原版 ProcessManaBuff ④ → AddNewMana/RefillOneMana）");
            return 1;
        }

        // ==========================================================================================
        //  手牌费用增益执行体（ca50 buffHand）：AddHandEffect → 只在本方手落记录 + 钉 Tagged CostMod
        // ==========================================================================================
        internal static int RunStructuredManaHandBuffTacticBody(BattleContext ctx, int owner, CardDef card, CardInstance inst, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredManaHandBuffPlan plan;
            if (!TryGetStructuredManaHandBuffPlan(card, out plan) || !plan.IsHand || plan.Row.Lane != "tactic") return 0;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return 0;
            StructuredManaHandBuffExecutionsForTest++;
            var w = plan.Row; var spec = plan.HandSpec;
            var ps = ctx.Players[owner];
            var recs = ps.HandEffectRecords;

            // ── 原版 PlayerHand.AddHandEffect ①：无条件收记录（就算手里一张都不命中 / 这是 Both 行的“自己手那趟”）──
            var entry = new CardInstance.HandEffect
            {
                Op = null,
                Spec = spec,
                Source = StructuredManaHandBuffSourcePrefix + plan.CardId,
                RecordId = ctx.NextHandEffectRecord(),
                Uses = MhbMakeUses(w),
                ActingUnit = ctx.ActingUnit,
                Target = null,
                Expire = w.HbUntilEot != 0 ? CardInstance.HandBuffExpiry.EndOfTurn : CardInstance.HandBuffExpiry.Never,
                ExpireTurn = w.HbUntilEot != 0 ? ctx.Turn : 0,
                Extrinsic = false, Permanent = false,
            };
            recs.Add(entry);

            // ── ②：逐张当前手牌过 FilterMethods.CheckIfMeetsCriteria(enchantingCard, card, card, handEffect.targetCriteria) ──
            int hits = 0; int scanned = ps.Hand.Count;
            for (int i = 0; i < scanned; i++)
            {
                var hi = ps.Hand[i];
                if (hi == null || hi.Card == null) continue;
                string gap;
                if (!MhbHandCardEligible(hi, owner, spec, out gap))
                {
                    if (gap != null) ctx.Log("⚠️" + by + "：手牌「" + hi.Card.Name + "」判不了吃不吃得上（" + gap + "）⇒ 不给它（判不了不放行）");
                    continue;
                }
                MhbPinAndAttach(ctx, owner, hi, plan, entry, by); hits++;
            }
            ctx.Log(by + "：「" + plan.Card.Name + "」ca50 buffHand（HandEffect.playersAffected=" + w.HbPa + " → " + (w.HbPa == 0 ? "Both；本方手命中 " + hits + " 张；敌方手那趟 friendlyUnits=1 对敌方牌恒不命中，惰性记录不建模" : "Self；本方手命中 " + hits + " 张") + "）"
                  + " costChange=" + w.HbCostChange + " " + (w.HbUntilEot != 0 ? "untilEndOfTurn（本回合结束摘）" : "不过期（直到次数用尽）")
                  + " limitedUses=" + w.HbLimited + " numberOfUses=" + w.HbNumUses + "；记录已登记 RecordId=" + entry.RecordId + "（当前手牌 " + scanned + " 张）");
            return hits;
        }

        static CardInstance.HandBuffUses MhbMakeUses(StructuredManaHandBuffRow w)
        {
            if (w.HbLimited <= 0) return null;
            int left = w.HbNumUses > 0 ? w.HbNumUses : 1;
            return new CardInstance.HandBuffUses { Limited = true, Left = left, Max = left };
        }

        static bool MhbIsOurs(CardInstance.HandEffect e)
        {
            return e != null && !string.IsNullOrEmpty(e.Source) && e.Source.StartsWith(StructuredManaHandBuffSourcePrefix, StringComparison.Ordinal);
        }

        static string MhbTagOf(int recordId) { return StructuredManaHandBuffTagPrefix + recordId; }

        static int MhbRecordIdOfTag(string tag)
        {
            if (string.IsNullOrEmpty(tag) || !tag.StartsWith(StructuredManaHandBuffTagPrefix, StringComparison.Ordinal)) return -1;
            int v;
            return int.TryParse(tag.Substring(StructuredManaHandBuffTagPrefix.Length), out v) ? v : -1;
        }

        /// <summary>
        /// 一张**本方手牌**吃不吃得上 —— 原版 `FilterMethods.CheckIfMeetsCriteria(enchantingCard, evaluated, evaluated, targetCriteria)` 的运行时等价。
        /// 本族记录只在本方（施放者）HandEffectRecords 里 ⇒ 候选必与本方同侧：friendlyUnits 那一闸由「只在本方手」保证；
        /// 其余卡种门（includeMinions/includeSpells/…）、keywordFilter、stat/army 等交给唯一实现 `TargetCriteriaEval.MatchesRawCard`。
        /// 判不了（null/gap）⇒ 不放行。⛔ 不可把敌方手牌喂进来。
        /// </summary>
        static bool MhbHandCardEligible(CardInstance inst, int casterOwner, CardDatabase.AbilityBuffSpec spec, out string gap)
        {
            gap = null;
            if (inst == null || inst.Card == null) { gap = "手牌实例没有 Card"; return false; }
            if (spec == null || spec.Criteria == null) { gap = "handBuff.targetCriteria 缺列"; return false; }
            var c = spec.Criteria;
            if (c.TargetsAffected != 10 && c.TargetsAffected != 50) { gap = "targetsAffected=" + c.TargetsAffected + " 不是 ta10/ta50"; return false; }
            if (c.FriendlyUnits <= 0) { gap = "friendlyUnits=" + c.FriendlyUnits + "（本族五行原版 friendlyUnits=1）"; return false; }
            bool? ok = TargetCriteriaEval.MatchesRawCard(inst.Card, c, out gap);
            return ok == true;
        }

        static void MhbPinAndAttach(BattleContext ctx, int owner, CardInstance inst, StructuredManaHandBuffPlan plan, CardInstance.HandEffect entry, string by)
        {
            var spec = plan.HandSpec;
            ctx.CostMods.Add(new CostMod
            {
                Player = owner, HandOf = owner, Key = "*", HandInstanceId = inst.Id,
                Delta = spec.CostChange,
                ExpireTurn = spec.UntilEndOfTurn != 0 ? ctx.Turn : -1,
                Tag = MhbTagOf(entry.RecordId),
            });
            inst.HandEffects.Add(entry);
            ctx.Log(by + "：「" + inst.Card.Name + "」#" + inst.Id + " 吃上手牌效果「" + plan.Card.Name + "」：费用 " + spec.CostChange
                  + "（钉这一份；现价 " + CostOf(ctx, owner, inst) + " / 印价 " + inst.Card.Cost + "；RecordId=" + entry.RecordId
                  + (spec.UntilEndOfTurn != 0 ? "；本回合结束摘" : "；不过期，限次用完摘") + "）");
        }

        /// <summary>
        /// 后进本方手牌的牌补挂本族记录（原版 `PlayerHand.SetupCardInHand` → `CardScript.AddEffect(card, handEffect.cardEffect)`）。
        /// 调用点 = `AttachHandAbilityBuffCopy` 顶部只认本族 Source 前缀的分流。共享同一 entry 对象（含 Uses 盒 / RecordId）。
        /// </summary>
        internal static bool StructuredManaHandBuffAttachCopy(BattleContext ctx, CardInstance inst, CardInstance.HandEffect src)
        {
            if (ctx == null || inst == null || inst.Card == null || src == null || !MhbIsOurs(src) || src.Spec == null) return false;
            for (int i = 0; i < inst.HandEffects.Count; i++)
            {
                var e0 = inst.HandEffects[i];
                if (e0 != null && MhbIsOurs(e0) && e0.RecordId == src.RecordId) return false;   // AlreadyContainsEffect：同一份已有同一条
            }
            int owner = HandOwnerOf(ctx, inst);
            if (owner < 0) return false;
            string gap;
            if (!MhbHandCardEligible(inst, owner, src.Spec, out gap))
            {
                if (gap != null) ctx.Log("⚠️（进手牌：「" + inst.Card.Name + "」判不了吃不吃得上「" + src.Source + "」（" + gap + "）⇒ 没给它）");
                return false;
            }
            ctx.CostMods.Add(new CostMod
            {
                Player = owner, HandOf = owner, Key = "*", HandInstanceId = inst.Id,
                Delta = src.Spec.CostChange,
                ExpireTurn = src.Spec.UntilEndOfTurn != 0 ? ctx.Turn : -1,
                Tag = MhbTagOf(src.RecordId),
            });
            inst.HandEffects.Add(src);
            ctx.Log("（进手牌：「" + inst.Card.Name + "」#" + inst.Id + " 吃上了还在生效的手牌效果「" + src.Source + "」（数据行 handBuff costChange=" + src.Spec.CostChange
                  + "；RecordId=" + src.RecordId + "）—— 原版 PlayerHand__SetupCardInHand.c:71；现价 " + CostOf(ctx, owner, inst) + "）");
            return true;
        }

        /// <summary>
        /// 战术/防御牌从手牌打出的核销入口（EffectResolver.PlayTacticCore 付费之后、移出手牌之前那行调用）。
        /// = 原版 `PlayerHand.CardPlayedWithEffects(hand, GetCopyOfCardEffects(card))` 对本族记录那一半：
        /// ① 该份身上的本族效果兑现即摘（本族只做手牌费用，打出后无遗留）；② 每个 length-limited 的共享盒 Left--，<1 走既有 `RemoveHandEffectFromHand` 整条摘（记录表 + 其余手牌）；
        /// ③ Reconcile 清掉不再带记录的 Tagged CostMod（打出的那一份 + 被整条摘掉的剩余牌）。
        /// ⛔ 只处理 MhbIsOurs 的条目；旧文本/附魔手牌效果在战术路的行为一字不改。
        /// </summary>
        internal static void StructuredManaHandBuffOnTacticPlayed(BattleContext ctx, int owner, CardInstance inst)
        {
            if (ctx == null || inst == null || inst.Card == null || owner < 0 || owner > 1) return;
            var boxes = new List<CardInstance.HandBuffUses>();
            int own = 0;
            var he = inst.HandEffects;
            for (int i = 0; i < he.Count; i++)
            {
                var e = he[i]; if (!MhbIsOurs(e)) continue; own++;
                if (e.Uses != null && e.Uses.Limited && !boxes.Contains(e.Uses)) boxes.Add(e.Uses);
            }
            int removedMods = MhbRemovePinnedForInstance(ctx, inst);
            int removedEntries = he.RemoveAll(e => MhbIsOurs(e));
            foreach (var b in boxes)
            {
                b.Left--;
                if (b.Left < 1) RemoveHandEffectFromHand(ctx, owner, b, inst.Card.Name + " 打出");
            }
            StructuredManaHandBuffReconcilePinned(ctx);
            if (own > 0 || removedMods > 0)
                ctx.Log("（B07 手牌增益：战术/防御「" + inst.Card.Name + "」打出 ⇒ 本族兑现即摘 " + removedEntries + " 条，核销 " + boxes.Count + " 个次数盒"
                      + (boxes.Count > 0 ? "（余 " + boxes[0].Left + "）" : "") + "，清本份 Tagged CostMod " + removedMods + " 条）");
        }

        /// <summary>Removes Only Tagged-ours CostMods pinned to this instance; returns count.</summary>
        static int MhbRemovePinnedForInstance(BattleContext ctx, CardInstance inst)
        {
            if (ctx == null || inst == null) return 0;
            int removed = 0;
            for (int i = ctx.CostMods.Count - 1; i >= 0; i--)
            {
                var m = ctx.CostMods[i];
                if (m == null || m.HandInstanceId != inst.Id) continue;
                if (MhbRecordIdOfTag(m.Tag) < 0) continue;
                ctx.CostMods.RemoveAt(i); removed++;
            }
            return removed;
        }

        /// <summary>
        /// 对应 `CardScript.ResetToValuesInHand` 清 activeEffects：该份实例不再保留本族手牌效果（记录表里的那条仍可为别的牌/新进牌生效），
        /// 并清该份在本局账上的 Tagged CostMod。不核销次数（原版重置不是打出）。
        /// </summary>
        public static void StructuredManaHandBuffResetForInstance(BattleContext ctx, CardInstance inst)
        {
            if (ctx == null || inst == null) return;
            int removedMods = MhbRemovePinnedForInstance(ctx, inst);
            int removedEntries = 0;
            if (inst.HandEffects.Count > 0)
            {
                for (int i = inst.HandEffects.Count - 1; i >= 0; i--)
                    if (MhbIsOurs(inst.HandEffects[i])) { inst.HandEffects.RemoveAt(i); removedEntries++; }
            }
            if (removedMods > 0 || removedEntries > 0)
                ctx.Log("（B07 手牌增益：「" + (inst.Card != null ? inst.Card.Name : "?") + "」#" + inst.Id + " ResetToValuesInHand ⇒ 摘本族条目 " + removedEntries + " 条 · Tagged CostMod " + removedMods + " 条）");
        }

        /// <summary>
        /// 把「牌已经不再带着这条本族手牌效果」的费用记录清掉（ApplyHandBuffs / ExpireHandBuffs / 核销 后调用）。
        /// 只碰 Tag 以 `B07手牌增益#` 开头的 CostMod；旧 lowercost/inccost/B03/光环等其它记录一字不动。
        /// 存活判据：该 Tag 的 RecordId 对应条目此刻仍挂在这份实例身上，且该实例仍在同一方手牌里。
        /// </summary>
        internal static int StructuredManaHandBuffReconcilePinned(BattleContext ctx)
        {
            if (ctx == null || ctx.CostMods == null || ctx.Players == null) return 0;
            int removed = 0;
            for (int i = ctx.CostMods.Count - 1; i >= 0; i--)
            {
                var m = ctx.CostMods[i];
                if (m == null) continue;
                int rid = MhbRecordIdOfTag(m.Tag);
                if (rid < 0) continue;
                bool alive = false;
                int owner = m.HandOf >= 0 ? m.HandOf : m.Player;
                if (owner >= 0 && owner < ctx.Players.Length && ctx.Players[owner] != null)
                {
                    var hand = ctx.Players[owner].Hand;
                    for (int k = 0; k < hand.Count && !alive; k++)
                    {
                        var inst = hand[k];
                        if (inst == null || inst.Id != m.HandInstanceId || inst.HandEffects.Count == 0) continue;
                        for (int e = 0; e < inst.HandEffects.Count; e++)
                        {
                            var he = inst.HandEffects[e];
                            if (MhbIsOurs(he) && he.RecordId == rid) { alive = true; break; }
                        }
                    }
                }
                if (!alive) { ctx.CostMods.RemoveAt(i); removed++; }
            }
            return removed;
        }

        /// <summary>
        /// 原版 `CardScript.RemoveCostEffects`（销毁式离手/弃牌前）摘掉该份 activeEffects 里所有 `buffType==2` 的记录。
        /// 本族条目就是 `changeCost` ⇒ 从该份实例的 `HandEffects` 里摘掉本族条目（**只摘该份**；记录表里那条仍可为别的牌/新进牌生效，
        /// `limitedUses` 不核销——不是打出）。费用记录的清除由既有 `RemoveCostEffects` 的按份循环完成（本族 Tagged CostMod 的 HandInstanceId 正是该份）。
        /// </summary>
        internal static void StructuredManaHandBuffForgetInstanceEffects(CardInstance inst)
        {
            if (inst == null || inst.HandEffects == null || inst.HandEffects.Count == 0) return;
            inst.HandEffects.RemoveAll(e => MhbIsOurs(e));
        }

        // ==========================================================================================
        //  战术/防御正文新分叉点（EffectResolver.PlayTacticBodyDeferred 原调波2包装那一拍改调本方法）
        // ==========================================================================================
        internal static void RunTacticBodyOpsWithManaHandBuffOwner(BattleContext ctx, int p, CardDef card, CardInstance inst, List<EffectOp> ops, UnitState chosen,
                                                                  List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            StructuredManaHandBuffPlan plan;
            if (ctx != null && card != null && p >= 0 && p <= 1 && TryGetStructuredManaHandBuffPlan(card, out plan) && plan.Row.Lane == "tactic"
                && !(chosen != null && chosen.Has(KeywordTable.Synapse)))
            {
                string by = "结构化B07·" + plan.CardId + "·tactic";
                if (plan.IsHand) RunStructuredManaHandBuffTacticBody(ctx, p, card, inst, chosen, by);
                else RunStructuredManaBuffRow(ctx, p, null, plan, by);
                return;
            }
            // 未命中 / 漂移 / Synapse 目标 ⇒ 原样落既有链（波2 限时 → 费用 → 波1 → B06 → B02 → 旧路）。
            // 会话476合入：未命中本族先让 W2 Trait 外层（其再转 Timed -> Cost -> 波1 -> B06 -> B02 -> 旧路）。
            RunTacticBodyOpsWithTraitBuffOwner(ctx, p, card, inst, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }
    }

    // 小扩展：LogicDto 上「有没有 manaBuff」按字段值判（Unity JsonUtility 会把缺席对象物化为全 0 默认实例，不能拿 != null）。
    static class MhbLogicDtoExt
    {
        public static bool HasManaPayload(this CardAbilitiesTruth.LogicDto lg)
        {
            var m = lg != null ? lg.manaBuff : null;
            if (m == null) return false;
            return m.manaAmount != 0 || m.friendlyPlayer != 0 || m.enemyPlayer != 0 || m.createMana != 0 || m.refillMana != 0
                || m.untilEndOfTurn != 0 || m.psychicMana != 0 || m.plasmaMana != 0 || m.spiritStoneMana != 0 || m.faithMana != 0 || m.questPoints != 0;
        }
    }
}
