// StructuredAbility_TalentGrant.cs — 会话 475 · B10「天赋发放（Talent grant）」96 行 / 96 卡的**专用结构化 owner 门面**
//
// ── 这是什么 ─────────────────────────────────────────────────────────────
// 台账 ability_rows_v50.tsv `batch_id=B10_talent_grant` = 96 行 / 96 卡（hero 56 · unit 40）：
//   全部 normal · `abilities[ai].trigger == 46 (Talent)` · 该 ability 恰 1 条 logic · `logic[0].chosenAbility == 100 (createCardInHand)`
//   · logic 只有 `summon.unitsToSummon`（94 卡 1 个候选；BL23 Sorcerer / BL36 Sylar Hexscorn 3 个候选同表）
//   · 无 targetCriteria / multiplier / furtherMultiplier / chance / 兄弟载荷；ability 无 criteria / 触发数值 / 随机逻辑。
// 这条天赋在原版**不是卡面正文**，而是 `CardScript.OnTurnStart` 的特判（见下）；本仓本来就有专用实现
// `RuleCore.SpawnTalents`（真值表 `TalentCardData` → `ctx.GetRandomInt` → `ctx.NewInstance` + `EphemeralMarked` → `AddCardToHandWithinLimit`）。
// 本文件**不另起一套天赋系统**：只把那 96 行收成一个有**显式白名单 + live truth 形状闸 + 执行计数**的 owner，
// 原 `SpawnTalents` 的真值表分支在命中本 owner 时改调这里；算术/落区仍只调既有原语（`ctx.GetRandomInt` /
// `ctx.NewInstance` / `AddCardToHandWithinLimit` / `ctx.Removed`）。
//
// ── 原版第一权威（本轮现读：d:/2/tools/decomp_full/）────────────────────────
//   · `CardScript__OnTurnStart.c:130-171`：入口 card+battleManager 非空；残骸/即将阵亡的 pending-death 单位整卡早退；
//       `:137` OnTrigger(30 TurnStart) → `:140 if (param_2 != card.isPlayer) return;` → `:144` 31 → `:151` 230
//       → `:154-171` 若 `!(IsTutorialMatch && scriptedData != null && byte[+0x1a] != 0)` 且 `HasCurrentTrait(card, 0x34d=845 talent)`
//       ⇒ `OnTrigger(0x2e = 46 Talent)`。⇒ **只给行动方自己的、当前带 talent trait 的在场卡**；每张各发一次。
//   · `RawCardScript__TriggerAbilities.c:207-232`（正常在场分支）：遍历 `raw.cardAbilities`，`CardAbility__CanTriggerAbility`
//       按 trigger==46（`CardAbility__CanTriggerAbility.c:63-65` 第一道闸）+ 该 ability 级 criteria 通过后 → `TriggerAbility`。
//   · `RawCardScript__TriggerAbility.c:47-99`：`AbilityData.SetNewData(card, card, isPlayer, …)` → `PlayTriggerTraitAnim(46)`
//       → 若 `abilityLogic.Count > 1 && *(ability+0x48)` 才随机挑一条，否则逐条 `PlayAbility`。B10 每张 trigger46 恰 1 条 logic。
//   · `AbilityLogic__PlayAbility.c:190-237`：`local_178 = 1`（本行 multiplier.targetsAffected=0；furtherMultiplier=0 ⇒ 不乘）；
//       `:986-1037` `case 0x64 (100)`：循环 `local_178`（=1）次 → `GetCardToSummon(...)` → 对返回的每张
//       `AddNewCardToHand(bm, card, actingCard=天赋载体, isPlayer…, …)`，并把创建的卡挂到 logic 的结果表。
//   · `AbilityLogic__GetCardToSummon.c:224-236`：`summonCriteria.unitsToSummon (+0x18)` 非空 且 `+0x28 == 0`（= summonAllTargets 默认 0）
//       ⇒ `GetRandomInt(bm, 0, count)` **随机取 1 张**（count==1 也调；`MatchData__GetRandomInt.c` 对 max<=min+1 直接返 min、不耗游标）。
//   · `BattleManager__AddNewCardToHand.c`：按施法卡 `isPlayer` 取该方手牌根，`BattleCardManager.CreateCard` **新造一份**并入队动作 0x17。
//   · `PlayerHand._AddCardNotDrawnToHand_d__39__MoveNext.c:26-30`：`hand.Count < BattleManager.MaxCardsInHand()` ⇒ `List.Add` +
//       `SetupCardInHand` + 重排；`:63-65` 满手 ⇒ 提示 + `CardScript__SendToCemetery(刚造的这张)`（手牌一张不动）。
//   · `CardScript__SendToCemetery.c` → `CardScript__GoToCemetery.c:14-30`：卡带 `ephemeral`(trait 5) ⇒ 只 `SetActive(false)` 后 return
//       （**跳过 `AddToCemetery`**）；否则才 `BattleManager__AddToCemetery`。B10 的 92 张不同候选战术卡 truth `cardTraits` 全带
//       `{name:"ephemeral",_trait:5}`（引擎 `cardTraits` 亦全带 `Ephemeral`）⇒ **满手时新造的天赋牌不进弃牌堆，而是移出游戏**。
//     原 `AddCardToHandWithinLimit` 的满手支不分青红皂白 `AddToCemetery`；本 owner 只在**自己这一路**按原版分流（见 Execute）。
//   · 临时性：候选卡自身带 trait `ephemeral`；回合结束 `CardScript__OnTurnEnd.c:141-147` → 仍在手牌的临时牌走 `GoToCemetery`
//       → trait 5 ⇒ 移出游戏、不进墓地。引擎既有 `RuleCore.SweepEphemeral`（`TryTakeOneEphemeral` → `RemoveCardFromHandToRemoved`）
//       在 EndTurn 已照此落区；本 owner 生成时同时置 `EphemeralMarked=true`（与原 SpawnTalents 相同，亦兜住引擎 keywords 缺 Ephemeral 而 cardTraits 有的 `Daemonbreaker`）。
//   · 重复 / 已在手：原版 `OnTurnStart` 每次都对每张带 talent 的在场卡无条件 `OnTrigger(46)`；**没有**「手里已有同名就不发」的闸；
//       两个带 talent 的在场卡各自触发。没打出的临时牌在该方 EndTurn 已被移出，所以正常循环每回合每张恰好一张新牌。
//   · 「已是副将」：本引擎/原版 B10 没有副将位这一概念；每个在场带 talent 的督军/部队各按自己那一行发牌。
//   · 离场：已生成的牌是独立 `CardInstance`；来源离场不撤它；它只由 EndTurn 的临时卡清扫离手。
//   · 时序如实标：原版 `_NextTurn:371 BroadcastTurnStart → 卡 Script.OnTurnStart` 早于 `:384 ActivateMinions/:385 TurnStarted`；
//     本引擎把 `SpawnTalents` 放在 `BeginTurn` 的 `ResolveAtTurn("turn_start")` + `ActivateMinions`/`TurnStarted` 之后（既有结构，本波未挪）。
//     逐行正例直接驱动生产 `SpawnTalents`（`SpawnTalentsForTest` 只是可见性薄封装）；`BeginTurn` 全链接线另由 B475 的 INT 用例钉 AM1/ASH19。
//
// ── 形状闸 / 漂移 ─────────────────────────────────────────────────────────
//   白名单 = 下面 96 行（id + ability 下标 + 候选 id 序列；机读自 live truth，selfcheck 对账）。每次执行前重新读
//   `CardAbilitiesTruth.Find(card.Id)`：要求恰好 1 条 trigger46 ability 且下标==快照、ability 头全默认、四 criteria 全空、
//   logic 恰 1 条且 chosenAbility==100 / pa=fm=chance=checkCaster=0 / targetCriteria·multiplier 空 / 五类非本族载荷全中性 /
//   summon.unitsToSummon 序列逐项==快照且其余旗标全 0。任一不符 ⇒ 记一次 warning、owner=false：
//   `SpawnTalents` 对**白名单内**卡跳过真值表（不半执行），整行回落既有的按天赋名/池子旧路；非白名单卡（隐藏督军、自检合成夹具）
//   仍走原 `TalentCardData.Resolve` 老路，一字不改。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>满手时天赋牌移出游戏在 `ctx.Removed[].Reason` 里的标记（goes to game-removed, NOT discard）。</summary>
        public const string StructuredTalentGrantOverflowReason = "talent-hand-full-ephemeral";
        const int StructuredTalentGrantTalentTrigger = 46;
        const int StructuredTalentGrantCreateInHand = 100;

        internal sealed class StructuredTalentGrantRow
        {
            public string CardId;
            public int AbilityIndex;
            public string[] Candidates;
        }

        internal sealed class StructuredTalentGrantPlan
        {
            public StructuredTalentGrantRow Row;
            public string[] Candidates;
        }

        static StructuredTalentGrantRow TgRow(string id, int abilityIndex, params string[] candidates)
        {
            return new StructuredTalentGrantRow { CardId = id, AbilityIndex = abilityIndex, Candidates = candidates };
        }

        /// <summary>B10 白名单：96 行 / 96 卡。每行 = live cards_truth 的 trigger46 ability（下标 + unitsToSummon 有序候选）审计快照。
        /// ⛔ 别按名字/前缀通配放行；增删先给同等取证。drift → TryGet… false → 整行旧路。</summary>
        static readonly StructuredTalentGrantRow[] _structuredTalentGrantRows =
        {
            TgRow("AM1", 0, "c06453b330af61745beb5fa567ba863e"), // Lord Solar Leontus → Lord Commander
            TgRow("AM15", 0, "3a52026b99bb56f40aa9dc130fc66f34"), // Minka Lesk → Cadian Honour [trigger46 is ab0 of 2]
            TgRow("AM2", 0, "af98d423c7279a14c84c0d0382c53541"), // Ursula Creed → Legendary Commandant
            TgRow("AM27", 0, "98cd4c021d615174aba88df6012219c4"), // Nork Deddog → Renowned Bodyguard
            TgRow("AM3", 0, "cc11838649ff68a40b7d5d2b9fccd2bc"), // Commissar Denkler → Lead by Example
            TgRow("AM66", 0, "1ff4815a506d2f34e94ec2f50900d352"), // Tempestor Prime → Efficiency and Excellence
            TgRow("ASH1", 0, "09bcb1b3b8794c4429d82d4b2e68fa1f"), // Anvirr Keltoc → Path of the Seer
            TgRow("ASH19", 0, "d3e99cb18b8cbba4081486f57f510f75"), // Witchblade Warlock → Witchfire
            TgRow("ASH2", 0, "1bfe0893592c9dd40bed8d68d5d2b516"), // Eliac Zephyrblade → Path of the Warrior
            TgRow("ASH29", 0, "e59ac9e46f4ea804784e954c3b820e77"), // Wave Serpent → Path of the Warrior
            TgRow("ASH3", 0, "9c3562ffa183ede41b1626d9c9dc1e2f"), // Medreyal Ghaelyn → Path of Command
            TgRow("ASH34", 0, "33eabec155f628440a426a4ba480ec24"), // Avatar of Khaine → Wrath of Khaine [trigger46 is ab0 of 2]
            TgRow("ASH74", 0, "851f73daf747eb642934a16429b391db"), // Jain Zar → Storm of Silence [trigger46 is ab0 of 2]
            TgRow("ASH76", 0, "dc7e575c0a328f446be1521c23ec850b"), // Lhykhis → Empyric Ambush
            TgRow("ASH79", 0, "67adbc7f7bce2bd4c8f6937fab3134e5"), // Orian Laratharjos → Flickerjump [trigger46 is ab0 of 2]
            TgRow("BL22", 0, "3f38d2e2c83df4b4c9052ef4a510cfbb"), // Master of Possession → Rites of Possession
            TgRow("BL23", 0, "7bf8ce67fb6be4744ae44345a5b465fd", "453b0e8f88e094a17866a6979f389ef5", "141c5ed661a9e42bd9a793f0d2a1c682"), // Sorcerer → Diabolic Strength + Infernal Gaze + Unhallowed Gifts (3-choice random, 3 candidates)
            TgRow("BL34", 0, "97e959444b53f424ea4285e2ca02c7e6"), // Abaddon the Despoiler → Warmaster
            TgRow("BL35", 0, "61046837c330b48978b4af5201230b6e"), // Haarken Worldclaimer → Helspear Assault [trigger46 is ab0 of 2]
            TgRow("BL36", 0, "7bf8ce67fb6be4744ae44345a5b465fd", "453b0e8f88e094a17866a6979f389ef5", "141c5ed661a9e42bd9a793f0d2a1c682"), // Sylar Hexscorn → Diabolic Strength + Infernal Gaze + Unhallowed Gifts (3-choice random, 3 candidates)
            TgRow("BL65", 0, "9176318eaf469354e858f51af2333aa3"), // Ghallaron the Pious → Litany of Despair [trigger46 is ab0 of 2]
            TgRow("BL67", 1, "36892cd906b0e5e4c9bbbe249db009b8"), // Ghallaron's Champion → Bitter Blows [trigger46 at ability index 1]
            TgRow("DA1", 1, "dd535f7a54bcf6241b24ca6d0e81bbb4"), // Azrael, Grand Master → Supreme Grand Master [trigger46 at ability index 1]
            TgRow("DA2", 1, "9e0eecf8cb9a8df49bf18cc5d9051109"), // Belial, Master of the Deathwing → Master of the Deathwing [trigger46 at ability index 1]
            TgRow("DA3", 1, "4cdc1b5f965f99945b685bca7660e9fa"), // Asmodai, Master Interrogator → Exemplar of Hate [trigger46 at ability index 1]
            TgRow("DA31", 0, "a84a5b49f0ca9144585058db6987c2a0"), // Ezekiel → Master Interromancer
            TgRow("DA36", 1, "7c45a641ec845994097d185af58715f6"), // Sammael → Master of Manoeuvre [trigger46 at ability index 1]
            TgRow("DA75", 1, "38871853fabb5244d8148766829230cd"), // Master Zacharial → Refuse to Yield [trigger46 at ability index 1]
            TgRow("EC55", 0, "6ed51d59b9f8ea24ab0dc7ceaef7956c"), // Lucius the Eternal → Duelist's Hubris [trigger46 is ab0 of 2]
            TgRow("EC56", 0, "b9665eadf1207ff49bcf0a730b0b7f9d"), // Lord Kaphrael → Euphoric Strike [trigger46 is ab0 of 2]
            TgRow("EC57", 0, "2621d4280735baf4c952e6afea8d0686"), // Xarahan Daemon Prince → Excessive Vigour [trigger46 is ab0 of 2]
            TgRow("GOF18", 1, "b4d6d186eb95a3f468013c5be649ee3b"), // Painboy Sniklaw → Sawbonez [trigger46 at ability index 1]
            TgRow("GOF21", 0, "9dcbe3d0c04b02f4fbb19974ae0e37b2"), // Mekboy Gazmek → Mekaniak [trigger46 is ab0 of 2]
            TgRow("GOF23", 0, "6ba4b132d24528844a86304f8ce67833"), // 'Ardshell Gurk → Follower of Gork
            TgRow("GOF27", 0, "8425b809e9e64e24f9035f709f5aaee4"), // Boss Zagstruk → Worst Temper
            TgRow("GOF28", 0, "3ebb159036778d14ebd1c48451aa6ca0"), // GhazghkullThraka → Greatest Warboss
            TgRow("GOF29", 0, "20d0f4451f16fc441836a02f99bf77da"), // Grukk Face-Rippa → Da Red Waaagh [trigger46 is ab0 of 2]
            TgRow("GOF75", 0, "6899b199f5e36144ebbdd7ed9d9e7afe"), // Warboss Gordrang → Uge Choppa
            TgRow("GOF76", 0, "64a657fc5ed5bbb4fa7b585cf29c1e95"), // Mozrog Skragbad → Da Bigger Dey Iz...
            TgRow("GOF77", 0, "84d4d192e0f57a34a90ac0f6172c3358"), // Beastboss Morgrim → Ferocious Rage [trigger46 is ab0 of 2]
            TgRow("GOF87", 0, "d19e8b68aaa9a884781d06697ad237a6"), // Zodgrod Wortsnagga → Special Dose [trigger46 is ab0 of 2]
            TgRow("GOF92", 1, "e3d67d86f73f7564eb0bf886ec848af6"), // Weirdboy → Waaagh! Energy [trigger46 at ability index 1]
            TgRow("GOF94", 0, "8f35df0536e4f7e4d86f3885e2597404"), // Painboss → Dok’s Toolz [trigger46 is ab0 of 2]
            TgRow("GSC1", 0, "d01a5ba5865ded4418194ea50e333b21"), // Primus Saffa Rhiannor → Inscrutable Cunning
            TgRow("GSC10", 0, "4959cd9e99597f74ca9af0bd65ae6307"), // Biophagus → Experimental Bio-Horrors [trigger46 is ab0 of 2]
            TgRow("GSC2", 0, "fd67b47572987b84cb2990ea1ecfe982"), // Magus Uthrel Naas → Brood Prophet
            TgRow("GSC21", 0, "e9952f50921d2844a94d39ce883430f4"), // Clamavus → Vox-Hacker [trigger46 is ab0 of 2]
            TgRow("GSC3", 0, "7831725387c8a774dbdf5b6492d928e0"), // Iconward Malak Vorenth → Nexus of Devotion
            TgRow("GSC37", 0, "f45dd53721b645b4ab45d334edb986af"), // Patriarch → Deadliest Killer [trigger46 is ab0 of 3]
            TgRow("GSC66", 0, "c433e3dde4952cc448220908226127ae"), // Shanus Daskovian → Master Outrider
            TgRow("SAU19", 0, "27a4b748a7bf358499f038aa09895ead"), // Canoptek Reanimator → Reanimate [trigger46 is ab0 of 2]
            TgRow("SAU20", 0, "27a4b748a7bf358499f038aa09895ead"), // Chronomancer → Reanimate [trigger46 is ab0 of 2]
            TgRow("SAU24", 0, "27a4b748a7bf358499f038aa09895ead"), // Command Barge → Reanimate
            TgRow("SAU28", 1, "27a4b748a7bf358499f038aa09895ead"), // Ghost Ark → Reanimate [trigger46 at ability index 1]
            TgRow("SAU29", 0, "65b2be828179515458a282cf1b027182"), // Necron Lord → Indomitable Will
            TgRow("SAU34", 0, "eb17cd22c6a5d7941a7456838d927ab1"), // Monolith → Particle Whip [trigger46 is ab0 of 2]
            TgRow("SAU35", 0, "30007162b68992e41a422f2061705b65"), // Imotekh the Stormlord → Lord of the Storm
            TgRow("SAU36", 0, "d8a14171b08b54144ba9dbf324b0a042"), // Nemesor Zahndrekh → Relentless March [trigger46 is ab0 of 2]
            TgRow("SAU37", 0, "cbabeb234380634479feab1a1b4c733a"), // Orikan the Diviner → Master Chronomancer [trigger46 is ab0 of 2]
            TgRow("SAU66", 0, "461354d98aa5e3142afa4eb4922e5456"), // Ramatekh the Cruel → Hardwired Destruction [trigger46 is ab0 of 2]
            TgRow("SOR1", 0, "8901e35c5de30eb48804da6651cfb132"), // Erika Luminas → Fury of the Righteous [trigger46 is ab0 of 2]
            TgRow("SOR16", 0, "4d348cff71208c24d8e39252d913ff9d"), // Missionary → Hymn of Battle [trigger46 is ab0 of 2]
            TgRow("SOR2", 0, "65cfec7d2bc719040b3b4b88622931b2"), // Junith Eruita → Lead the Righteous [trigger46 is ab0 of 2]
            TgRow("SOR3", 0, "f104d4c21abe84546abc9365d9eda8dd"), // Morvenn Vahl → Righteous Repugnance [trigger46 is ab0 of 2]
            TgRow("SOR65", 0, "e01f4d54e8a474d96b5a1167cc28eebf"), // Celestian Sacresant Aveline → Daemonbreaker [trigger46 is ab0 of 2] [engine keywords=[] but cardTraits=[Ephemeral]; EphemeralMarked also set]
            TgRow("SOR9", 0, "4d348cff71208c24d8e39252d913ff9d"), // Preacher → Hymn of Battle [trigger46 is ab0 of 2]
            TgRow("SW1", 0, "b3dce3f10cc118541910156ec8da1d9b"), // Logan Grimnar → High King of Fenris
            TgRow("SW2", 0, "a51adc8f5c311584385c3117cfd919e9"), // Njal Stormcaller → High Rune Priest [trigger46 is ab0 of 2]
            TgRow("SW3", 0, "e3b5735d801fcbd49aa8d3975a5b0c31"), // Ragnar Blackmane → War Howl
            TgRow("TAU1", 0, "9f75a6fe11922eb409ffbad4ecdeb405"), // Shadowsun → Hero of the Empire
            TgRow("TAU12", 0, "f279c5cf1c3e16e4db6b9df4d941ad11"), // Darkstrider → Structural Analyzer [trigger46 is ab0 of 2]
            TgRow("TAU19", 0, "f2b80d575cbf8f64597b991022beaf35"), // Honoured Ethereal → Serene Unifier [trigger46 is ab0 of 2]
            TgRow("TAU2", 0, "f8260229254a09746af6d9ff7a9b0b54"), // Aun'Va → Ethereal Supreme
            TgRow("TAU21", 0, "1688c6146abb1e04f98e540b4cbbabd7"), // Stealth Battlesuit → Homing Beacon
            TgRow("TAU3", 0, "c4f5c920744030c4e84428dc5a0f1bf2"), // Commander O'Maisos → Drone Companion [trigger46 is ab0 of 2]
            TgRow("TAU32", 0, "f2b80d575cbf8f64597b991022beaf35"), // Aun'Shi → Serene Unifier [trigger46 is ab0 of 2]
            TgRow("TAU36", 0, "684196db974ab254090f39ef6e89868c"), // Riptide Battlesuit → Shield Generator
            TgRow("TAU38", 0, "507f79fa60945d04e93fe806aca912b7"), // Stormsurge → Deploy Anchors
            TgRow("TAU65", 0, "b3735ef3d1408d544b0947e31f898e20"), // War Shaper → Grisly Feast [trigger46 is ab0 of 2]
            TgRow("TL23", 0, "c0ddba6cc45944f46a65f4fd93bcc0a5"), // Tyrannocyte → Aerial Seeding
            TgRow("TL25", 0, "a58e05916eb5e994daa0349cbe237001"), // Hive Tyrant → Synaptic Imperative
            TgRow("TL34", 0, "cbc9d98e39cc7fb4fa6f94c7e69bda18"), // Tervigon → Brood Progenitor
            TgRow("TL35", 0, "5b5425f6e2848b449807bd1643d0d936"), // Swarmlord → Hive Commander
            TgRow("TL36", 0, "760bd3afde513774d96d6492f995fd37"), // Neurothrope → Spirit Leech
            TgRow("TL68", 0, "468db99b4b10d0745bab346df37d3fb2"), // Psychophage → Feeding Frenzy [trigger46 is ab0 of 2]
            TgRow("TL74", 0, "8f2da557fe484ee4bbf427c13eccd4cb"), // Terror of Vardenghast → Alpha Warrior [trigger46 is ab0 of 2]
            TgRow("UM100", 0, "8482077f309b08943b190f18b5874871"), // Chaplain Cassius → Catechism of Death
            TgRow("UM12", 0, "d94f91051ecfe014f97577ff573571aa"), // Antaro Chronus → Spear of Macragge [trigger46 is ab0 of 2]
            TgRow("UM29", 0, "0544047df88d2ba4cad9c17ff080c0eb"), // Captain Sicarius → Greatest Deeds [trigger46 is ab0 of 2]
            TgRow("UM46", 0, "dcbd28525888ce54aaa93a47ba4de1e6"), // Marneus Calgar → Master Tactician
            TgRow("UM47", 0, "9238c27730a0c424288d46ed0f4a742c"), // Uriel Ventris → Master of the Fleet
            TgRow("UM48", 0, "f923701f207d23a4f81d6ff5891b4a0c"), // Varro Tigurius → Master of Arcana
            TgRow("UM65", 0, "315d9f293e4f56d4f813584b43f0511c"), // Chaplain Letharius → Exhortation of Rage [trigger46 is ab0 of 2]
            TgRow("UM76", 0, "cc1400347b15ee3449bc18bbdb9ddec9"), // Lieutenant Titus → Exemplary Warrior
            TgRow("UM87", 0, "40667e346ae58a84dbda1033dff70ccb"), // Roboute Guilliman → Author of the Codex [trigger46 is ab0 of 2]
            TgRow("UM88", 0, "4de4fcfb5d7e0554a88b9f419a2cd7c2"), // Valius Paxor → Angel's Wrath [trigger46 is ab0 of 2]
        };

        // ==========================================================================================
        //  计数 / 只读观察口（只为 Editor 单 owner 灭自证；⛔ 不参与规则）
        // ==========================================================================================
        /// <summary>B10 专用 owner 真正执行（过了白名单+形状闸、进入 Execute；含满手移出那一档）的次数。只增。</summary>
        public static int StructuredTalentGrantExecutionsForTest { get; private set; }
        public static void ResetStructuredTalentGrantForTest() { StructuredTalentGrantExecutionsForTest = 0; }
        public static int StructuredTalentGrantCountForTest { get { return _structuredTalentGrantRows.Length; } }

        public static string[] StructuredTalentGrantIdsForTest()
        {
            var ids = new string[_structuredTalentGrantRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredTalentGrantRows[i].CardId;
            return ids;
        }

        static StructuredTalentGrantRow FindStructuredTalentGrantRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredTalentGrantRows.Length; i++)
                if (string.Equals(_structuredTalentGrantRows[i].CardId, id, StringComparison.Ordinal)) return _structuredTalentGrantRows[i];
            return null;
        }

        internal static bool StructuredTalentGrantIsWhitelisted(string cardId) { return FindStructuredTalentGrantRow(cardId) != null; }
        public static bool StructuredTalentGrantIsWhitelistedForTest(string cardId) { return StructuredTalentGrantIsWhitelisted(cardId); }

        /// <summary>白名单行的 truth ability 下标（不在表 ⇒ -1）。</summary>
        public static int StructuredTalentGrantAbilityIndexForTest(string cardId)
        {
            var w = FindStructuredTalentGrantRow(cardId);
            return w == null ? -1 : w.AbilityIndex;
        }

        /// <summary>白名单行的 truth unitsToSummon 有序候选快照（克隆；不在表 ⇒ null）。</summary>
        public static string[] StructuredTalentGrantCandidatesForTest(string cardId)
        {
            var w = FindStructuredTalentGrantRow(cardId);
            return w == null || w.Candidates == null ? null : (string[])w.Candidates.Clone();
        }

        // ==========================================================================================
        //  形状闸
        // ==========================================================================================
        static readonly HashSet<string> _structuredTalentGrantDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredTalentGrantDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredTalentGrantDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B10-TalentGrant] 白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡这一次整行回落旧路（⛔ 不半执行、不猜）。");
        }

        internal static void NoteStructuredTalentGrantIncompletePool(string cardId, int got, int need)
        {
            UnityEngine.Debug.LogWarning("[B10-TalentGrant] 白名单卡「" + cardId + "」的候选在卡池里只解析到 " + got + "/" + need
                + " 张 ⇒ 这一次整行回落旧路（⛔ 不半执行）。");
        }

        /// <summary>B10 严格形状闸：白名单 id + live truth（`CardAbilitiesTruth.Find`）逐字段等于审计快照才 true。</summary>
        internal static bool StructuredTalentGrantTryGetPlan(CardDef card, out StructuredTalentGrantPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredTalentGrantRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length == 0)
            {
                NoteStructuredTalentGrantDrift(card.Id, "truth 缺卡 / 没有 abilities");
                return false;
            }
            int hit = -1, count = 0;
            for (int i = 0; i < tc.abilities.Length; i++)
            {
                var a0 = tc.abilities[i];
                if (a0 != null && a0.trigger == StructuredTalentGrantTalentTrigger) { count++; if (hit < 0) hit = i; }
            }
            if (count != 1 || hit != w.AbilityIndex)
            {
                NoteStructuredTalentGrantDrift(card.Id, "trigger46 ability 数=" + count + " 首个下标=" + hit + " 快照下标=" + w.AbilityIndex);
                return false;
            }
            var ab = tc.abilities[hit];
            if (ab == null) { NoteStructuredTalentGrantDrift(card.Id, "ability 空"); return false; }
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            {
                NoteStructuredTalentGrantDrift(card.Id, "ability 头字段漂移 triggerValue=" + ab.triggerValue + " priority=" + ab.priority
                    + " abilityContext=" + ab.abilityContext + " randomAbilityChoice=" + ab.randomAbilityChoice);
                return false;
            }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            {
                NoteStructuredTalentGrantDrift(card.Id, "ability 级 criteria 非空（带闸门的行不归本表）");
                return false;
            }
            if (ab.logic == null || ab.logic.Length != 1)
            {
                NoteStructuredTalentGrantDrift(card.Id, "trigger46 ability 的 logic 行数≠1");
                return false;
            }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredTalentGrantDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != StructuredTalentGrantCreateInHand)
            {
                NoteStructuredTalentGrantDrift(card.Id, "chosenAbility=" + lg.chosenAbility + "≠100");
                return false;
            }
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            {
                NoteStructuredTalentGrantDrift(card.Id, "pa/fm/chance/checkCaster 非零（pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier
                    + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay + "）");
                return false;
            }
            if (!TruthCriteriaAbsent(lg.targetCriteria) || !TruthCriteriaAbsent(lg.multiplier))
            {
                NoteStructuredTalentGrantDrift(card.Id, "logic 的 targetCriteria/multiplier 非空");
                return false;
            }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff)
                || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff))
            {
                NoteStructuredTalentGrantDrift(card.Id, "夹带非本族载荷（damage/heal/buff/handBuff/manaBuff）");
                return false;
            }
            var sm = lg.summon;
            if (sm == null) { NoteStructuredTalentGrantDrift(card.Id, "summon 空"); return false; }
            if (sm.isForEnemy != 0 || sm.createAtPos != 0 || sm.moveToPos != 0 || sm.summonAllTargets != 0
                || sm.chooseCardInPlay != 0 || sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0)
            {
                NoteStructuredTalentGrantDrift(card.Id, "summon 旗标漂移 enemy=" + sm.isForEnemy + " createAtPos=" + sm.createAtPos
                    + " moveToPos=" + sm.moveToPos + " all=" + sm.summonAllTargets + " choose=" + sm.chooseCardInPlay
                    + " keep=" + sm.keepEffects + " cem=" + sm.shouldRemoveFromCemetery);
                return false;
            }
            var ids = sm.unitsToSummon;
            if (ids == null || ids.Length == 0 || ids.Length != w.Candidates.Length)
            {
                NoteStructuredTalentGrantDrift(card.Id, "unitsToSummon 长度漂移 got=" + (ids == null ? -1 : ids.Length) + " snapshot=" + w.Candidates.Length);
                return false;
            }
            for (int i = 0; i < ids.Length; i++)
            {
                if (!string.Equals(ids[i], w.Candidates[i], StringComparison.Ordinal))
                {
                    NoteStructuredTalentGrantDrift(card.Id, "unitsToSummon[" + i + "]=" + ids[i] + "≠快照 " + w.Candidates[i]);
                    return false;
                }
            }
            plan = new StructuredTalentGrantPlan { Row = w, Candidates = (string[])w.Candidates.Clone() };
            return true;
        }

        /// <summary>B10 行级 owner：白名单卡 + 形状闸通过 ⇒ 该卡的 trigger46 这一行归本专用 owner。</summary>
        internal static bool StructuredTalentGrantOwns(CardDef card)
        {
            StructuredTalentGrantPlan p;
            return StructuredTalentGrantTryGetPlan(card, out p);
        }

        public static bool StructuredTalentGrantOwnsForTest(CardDef card) { return StructuredTalentGrantOwns(card); }

        /// <summary>按 trigger 数值问 owner：本 owner 只认 46，其它 trigger 一律 false（那属于其它波/旧路）。</summary>
        internal static bool StructuredTalentGrantOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            if (triggerNumber != StructuredTalentGrantTalentTrigger) return false;
            return StructuredTalentGrantOwns(card);
        }

        public static bool StructuredTalentGrantOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredTalentGrantOwnsTriggerNumber(card, triggerNumber); }

        static List<CardDef> StructuredTalentGrantResolveCards(IReadOnlyList<CardDef> pool, StructuredTalentGrantPlan plan)
        {
            var outp = new List<CardDef>();
            if (pool == null || plan == null || plan.Candidates == null) return outp;
            for (int k = 0; k < plan.Candidates.Length; k++)
            {
                string id = plan.Candidates[k];
                CardDef hit = null;
                for (int i = 0; i < pool.Count; i++)
                {
                    var c = pool[i];
                    if (c != null && string.Equals(c.Id, id, StringComparison.Ordinal)) { hit = c; break; }
                }
                if (hit == null)
                {
                    UnityEngine.Debug.LogWarning("[B10-TalentGrant] 真值快照的候选 `" + id + "`（给 `" + plan.Row.CardId + "`）在卡池里翻不到（id 精确等值都没中）");
                    continue;
                }
                outp.Add(hit);
            }
            return outp;
        }

        // ==========================================================================================
        //  执行体（只在 SpawnTalents 过闸后调用）
        // ==========================================================================================
        /// <summary>
        /// 原版 ca100 的规则侧：按 unitsToSummon 有序表 `ctx.GetRandomInt(0,count)` 取一张（count==1 时原版与引擎均不耗游标）
        /// → `ctx.NewInstance` 新造一份 → `EphemeralMarked=true` → 进本方手牌。
        /// 满手：原版 `_AddCardNotDrawnToHand` 把刚造的那张 `SendToCemetery` → `GoToCemetery`；该候选卡带 trait 5 `ephemeral`
        /// ⇒ **只 SetActive(false)、跳过 AddToCemetery（不进弃牌堆）** ⇒ 本引擎记入 `ctx.Removed`（原因 `StructuredTalentGrantOverflowReason`），手牌一张不动。
        /// 若将来形状闸放进一张**不带 ephemeral**的候选（现快照不可能）：仍走既有 `AddCardToHandWithinLimit` 满手→弃牌堆，不猜。
        /// </summary>
        static void ExecuteStructuredTalentGrant(BattleContext ctx, int side, UnitState carrier, StructuredTalentGrantPlan plan, List<CardDef> cands)
        {
            if (ctx == null || carrier == null || carrier.Card == null || plan == null || cands == null || cands.Count == 0) return;
            if (cands.Count != plan.Candidates.Length) return;           // 池缺候选 ⇒ 调用方已回落，这里不半执行
            if (side < 0 || side >= ctx.Players.Length) return;
            var ps = ctx.Players[side];
            if (ps == null || ps.Hand == null) return;

            var pick = cands[ctx.GetRandomInt(0, cands.Count)];
            var made = ctx.NewInstance(pick);                            // 原版：天赋生成 = 新造一份（不是挪模板/原牌）
            made.EphemeralMarked = true;                                 // 原 SpawnTalents 同形：候选自身也印 ephemeral；标记同时兜住 keywords 缺列
            StructuredTalentGrantExecutionsForTest++;

            if (ps.Hand.Count >= ctx.Vars.handLimit && ctx.IsEphemeral(made))
            {
                // 原版 `_AddCardNotDrawnToHand` 满手支 → `CardScript.SendToCemetery(新造那张)` → `GoToCemetery.c:14-21`：
                // HasCurrentTrait(card, 5 ephemeral) 真 ⇒ SetActive(false); return（**不调 AddToCemetery**）。
                // 从未进过手牌，所以不走 RemoveCardFromHandToRemoved（它要求 Hand.Remove 成功）；直接记移出游戏。
                ctx.Removed.Add(new RemovedCard { Instance = made, Owner = side, Turn = ctx.Turn, Reason = StructuredTalentGrantOverflowReason });
                ctx.Log($"{ps.Name} 的「{carrier.Name}」天赋（真值表：原版 `unitsToSummon`{(cands.Count > 1 ? $" {cands.Count} 选 1 ⇒ **抽到**" : "")}）"
                      + $"生成了「{pick.Name}」，但手牌已满（{ps.Hand.Count}/{ctx.Vars.handLimit}）⇒ 该牌带 `ephemeral`(trait 5) ⇒ "
                      + "原版 `GoToCemetery.c:14-21` 只 `SetActive(false)`、**跳过 `AddToCemetery`** ⇒ 移出游戏（记入 `ctx.Removed`，不进弃牌堆；手牌一张不动）");
                return;
            }
            if (!AddCardToHandWithinLimit(ctx, side, made))
            {
                ctx.Log($"{ps.Name} 的「{carrier.Name}」天赋（真值表）生成了「{pick.Name}」，"
                      + "但**手牌已满 ⇒ 刚造的这张直接进弃牌堆**（原版 `_AddCardNotDrawnToHand`：手牌一张不动）");
                return;
            }
            ctx.Log($"{ps.Name} 的「{carrier.Name}」天赋（真值表：原版 `unitsToSummon`"
                  + $"{(cands.Count > 1 ? $" {cands.Count} 选 1 ⇒ **抽到**" : "")}）生成了「{pick.Name}」（临时卡）");
        }

        /// <summary>🔴 只为 Editor 自检开门的可见性薄封装：转调生产 `RuleCore.SpawnTalents(ctx, side)` 本体（加一层调用帧，不改任何行为）。
        /// ⛔ 生产路径别调。逐行正例用它避开宿主卡**别的** trigger（51/96 张带第二个 ability）在整趟 BeginTurn 里共触；全链由 INT 用例另钉。</summary>
        public static void SpawnTalentsForTest(BattleContext ctx, int side) { SpawnTalents(ctx, side); }
    }
}
