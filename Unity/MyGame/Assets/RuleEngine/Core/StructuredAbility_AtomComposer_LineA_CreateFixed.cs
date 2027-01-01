// StructuredAbility_AtomComposer_LineA_CreateFixed.cs — 会话510 · 原子引擎 v23–v24 线 A「正文原子」：ca100 createCardInHand 固定模板确定造牌（Kind = "LineA.CreateFixed"）
//
// ── 范围（只注册进 LineA 槽；⛔ 不改内核调度 / Builtin* / V23 / AtomEngine / truth / 旧 lane / D2a / D2b / B115 既有行为）──────
//   只解 `chosenAbility=100 createCardInHand` 行的「确定模板」形：
//     · 单模板：`summon.unitsToSummon` 恰 1 个模板 id（`summonAllTargets` 0/1 皆可）；
//     · 固定小列表：`unitsToSummon` ≥2 个 id 且 `summonAllTargets!=0`（按数组原序全给、保留重复）。
//   ⛔ 不认：unitsToSummon 缺席/空（动态池 → D2b/旧 owner）、len>1 且 summonAllTargets==0（多模板随机 → D2a/旧 owner）、
//       selectFromChooseResolution≠0（GetCardToSummon 支⑤ 选择窗 → D1/旧 owner）。这些行本 handler 返回 NotMine/适配器不认领。
//   注册序：内置 ta30_chosen 最先；本模块适配器在线 A 槽内追加（早于线 B/C）。旧 v1–v22 / 事实表在调度里先于 v23；D2a/D2b 在 v23 之后。
//
// ── 原版语义（第一权威 Ghidra d:/2/tools/decomp_full/；本会话实读）────────────────────────────────────────────────
//   · `AbilityLogic__PlayAbility.c:178-237`（前导轮数 local_178）：
//       `multiplier.targetsAffected(+0x10)==0`(any) ⇒ local_178=1；210/220 且 traitsFilter(+0x34)≠0 ⇒ 累加目标 trait 值；
//       其余 ⇒ local_178 = GetTargets(multiplier).Count（动态次数）；随后 `if (0 < furtherMultiplier(+0x38)) local_178 *= fm`。
//       ⇒ 本原子只收 multiplier 严格缺席/any（基准 1）× fm>0?fm:1；multiplier 非中性 = 动态轮数 ⇒ Rejected。
//       `chanceOfHappening(+0x70)`：`:130-184` 仅 0<ch<100 才 GetRandomInt 掷骰并可能 return；0/100 必中不掷骰。
//       `checkIfCasterInPlay(+0x74)`：ca100 支不读作闸（只作 AddSummonUnit/AddNewCardToHand 动作队列参数）⇒ 非零未建模，Rejected。
//   · `AbilityLogic__PlayAbility.c:986-1037`（case 0x64 ca100）：`if (local_178<1) goto 收尾`；do{ 每轮 GetCardToSummon(...)；
//       对返回表逐张（`*(int*)(list+0x18) > i`）`GetPos(...,0x8c)` 取起止坐标 → `AddNewCardToHand(manager, raw, abilityData.thisCard(+0x10),
//       *(char*)(thisCard+0x40) != *(char*)(summonCriteria+0x10), …, abilityData+0x44, 0, abilityData+0x48, 0)`；`}while(++轮 < local_178)`。
//       该支只读 summonCriteria / thisCard / 轮数；同行 damage/heal/buff/handBuff/manaBuff/playersAffected/targetCriteria(除支⑤旗) 一概不读（休眠残键）。
//   · `AbilityLogic__GetCardToSummon.c:39-44`：先看 `logic.targetCriteria(+0x28)`；`+0x80`(selectFromChooseResolution)≠0 ⇒ 支⑤（先于模板表）。
//     `:42-43,191-236`：`summonCriteria.unitsToSummon(+0x18)` 非空：
//         `+0x28`(summonAllTargets)==0 → `GetRandomInt(manager,0,Count)` 取**恰 1 张** `unitsToSummon[idx]`；
//         `summonAllTargets!=0` → `while(i<Count)` 按数组原序逐张复制（保留重复）。
//       ⇒ len==1 且 all==0：GetRandomInt(0,1)；`MatchData__GetRandomInt.c:18-25` `param_3<=param_2+1` 直接 return min(0)，**不耗游标、不读随机表**
//         ⇒ 单模板的「随机取一」是确定取唯一那张（0 RNG）。len>1 且 all==0 才是多模板随机（D2a）。
//       ⇒ 固定模板支不调用 GetTargets(action.targetCriteria)、不扫 fullCardCollection；targetCriteria 只是原版不读的休眠行（除支⑤旗）。
//   · `BattleManager__AddNewCardToHand.c:44-170`：param_4=true → 手牌根 manager+0xd0，false → manager+0xd8；
//       `BattleCardManager__CreateCard(manager+0xb8, raw模板, 手牌 transform, param_4, …, 0)` **Instantiate 全新实例**（不复制任何实例 buff）
//       → `BattleAction___ctor(&local_218, 0x17, 0, thisCard, …)`；`manager+0x294 != 0x3c(PostBattle)` 才 AddAutoActionToQueue；
//       新卡 `*(card+0x268)=param_3=abilityData.thisCard`（createdBy）。⇒ 收牌方 = thisCard.isPlayer XOR isForEnemy（施放方 true ⇒ isForEnemy=0 自己手、=1 对手手）。
//   · `BattleManager._ResolveCreateHandCard_d__512__MoveNext.c:30-148`（动作 0x17 结算协程）：
//       state0 选手牌根；state1 `raw.SpellType(+0x90)==0xE6(230)` ⇒ Signal.Raise + `BroadcastSabotageCreated(GetHero(card.isPlayer))` + DisplayEnemyCardInCenter；
//       state2→ `PlayerHand._AddCardNotDrawnToHand_d__39__MoveNext.c:24-35/58-66`：Count<MaxCardsInHand ⇒ Add+SetupCardInHand；
//         满手 ⇒ ShowHeadsUpMessage + `SendToCemetery(刚造的这张)`（手牌一张不动）；
//       state3 **无条件** `BattleManager__BroadcastCardCreated(manager, card(+0x30))` + FinishResolvingAction。
//       ⇒ 满手溢出实例同样走 state3 广播（本原子照原版：溢出也发 CardCreated 两跳；🆕 会话511 · d2bfix 起 D2a/D2b/Gsc45 已订正为同口径，本文件行为零变化）。
//   · `BattleManager__BroadcastCardCreated.c:16-45`：遍历在场 IsInPlay 卡 + 双方手牌卡逐个 `ReactToCardCreated(card)`。
//       本仓既有唯一等价口 = `BroadcastCardCreatedHandHops` + `BroadcastCardCreatedBoardHop`（actingCard 位传 null 的既有结构残差在彼处记账）。
//       破坏卡前置 = `BroadcastCreatedCardWithWarlordPreCall(ctx, WhenEventKind.CreatesSabotage, owner, made.Card, by, side)`（同 D2a/Gsc45 先例）。
//
// ── 形状闸（整卡；truth 不符 ⇒ NotMine/Rejected 静默零计数零 Drift；运行期投影不符 ⇒ 帧 Drift+整卡 false 零执行零 RNG）──
//   truth（live CardAbilitiesTruth.Find）：
//     · chosenAbility==100；summon 非空；unitsToSummon 非空；len==1 或 summonAllTargets==1；
//       ids 全非空；isForEnemy∈{0,1}；summonAllTargets∈{0,1}；createAtPos/moveToPos/chooseCardInPlay/keepEffects/shouldRemoveFromCemetery 全 0；
//     · targetCriteria（除 selectFromChooseResolution 外原版不读）：selectFromChooseResolution==0；其余格休眠（不筛不裁不掷骰）；
//       目标行由本模块适配器登记为 Subject=Player、Resolve=Ok+空表（纯 ta30 由内置 ta30_chosen 先认领，本 handler 同样接受为休眠目标行）；
//     · playersAffected∈{0,10,20}（原版不读）；furtherMultiplier≥0（0⇒1 轮，>0⇒fm 轮）；chanceOfHappening∈{0,100}（必中不掷骰）；
//       checkIfCasterInPlay==0；multiplier 严格中性（any⇒基准 1；非中性动态次数 ⇒ Rejected）；
//     · 同行休眠残键（只入闸/投影/日志，⛔ 不施加、不写 row.Dormant）：
//         damage：中性 或 既有 AtomBuiltinDormantDamageWhy 封闭残形（固定正等值 Normal vo0）；
//         heal  ：中性 或 既有 AtomBuiltinDormantHealWhy 封闭残形（固定正等值 vo0）；
//         buff  ：中性 或 既有 AtomRowComposerDecodeDormantBuff 可严格解码的 bt1(addStats)/bt3(addTrait) 残形；
//         handBuff：中性 或 既有 AtomBuiltinDormantHandBuffWhy 手牌减费残形；manaBuff：中性 或 既有 AtomBuiltinDormantManaBuffWhy 残形；
//         其余任何非零形（区间/动态 vo/负数/未映射 buff/越形 handBuff·manaBuff）⇒ Rejected。
//   运行期（CardDef）投影：由内置帧 AtomTrigger0TacticFrame.RuntimeProjectionWhy 统一核对（TriggerAbilityIndices / 36 格 criteria / abilityDamage /
//       abilityHeal（本 handler 行级钩 = 非 ca20 行不得有 abilityHeal 投影）/ abilityMana（默认钩：本行不得有）/ abilityBuffs 旁表 / abilitySummon 逐格），
//       本 handler 不另写第二套；B115 唯一原语自己在运行期读 AbilitySummonAt(ab,lg) 做造牌。
//
// ── 执行（⛔ 不另写 RNG/手牌状态机/造牌实例化/广播）────────────────────────────────────────────────────────────────
//   逐轮（r=0..Rounds-1）转调既有唯一行原语 `RuleCore.RunCreateCardInHandRowOfEnchantment(ctx, owner, carrier:本座督军, ec.Card,
//       rowSpec{Ab,Lg,Trigger,TriggerValue,Ca=100,Pa,Fm=0,Mult=0,Ta=-1}, ec.By+…, by)`（每轮一次 ⇒ 每轮一次 GetCardToSummon；Fm 由本原子外层展开）：
//       B115 `GetCardsToSummon` 支①② → `MapSummonIds`（RawCardPool + 隐藏变体显式 id）→ 单模板随机调用 GetRandomInt(0,1) 不耗游标 / 整表原序返回
//       → 逐张 `ctx.NewInstance(模板)`（createdBy = CreationSource = ec.Card，ActingUnit 压 null；scope 结束原样还原）
//       → `AddCardToHandWithinLimit(ctx, side, inst)`（side = isForEnemy!=0 ? 1-owner : owner；满手 ⇒ 该实例进收牌方 Discard）。
//    每轮调用后只读扫描收牌方 Hand/Discard 新增项（先入手的在前、溢出进弃牌的在后 = 原版造牌顺序），对每份新实例调用既有唯一后处理口：
//       ① SpellType==230 ⇒ BroadcastCreatedCardWithWarlordPreCall(CreatesSabotage, owner, made.Card, by, side) + Tally.AddSabotage(owner) + Emit(SabotageCreated)；
//       ② 无论 landed 或 overflow 都调 BroadcastCardCreatedHandHops + BroadcastCardCreatedBoardHop（原版 state3 无条件）。
//    返回 fired = 真进手的新实例数（原语 created 口径）；溢出单列 overflow 计数。
//    计费/打出/牌进弃牌/能量由外层 PlayTactic 照旧（本原子不碰）。
//
// ── 计数（独立；不读写内核 heals/healActual/statHits/traitHits/mana*，也不读写 _atomKit / D2a / D2b / Gsc45 / talent 计数）──
//   createRows=ExecuteRow 进入次数 · createRounds=实际展开轮数 · created=真进手新实例数 · overflow=满手进弃牌堆新实例数 ·
//   broadcasts=发出 CardCreated 广播后处理的实例数（=created+overflow）· sabotage=其中 SpellType==230 的破坏广播次数。
//   handler 返回 fired 仍由内核 Dispatch 照通用口径计入 runs/steps/hits。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineACreateFixedKind = "LineA.CreateFixed";
        internal const string LineACreateFixedShapeCa100 = "linea_ca100_create_fixed";
        internal const int LineACreateFixedCa = 100;
        internal const int LineACreateFixedSpellTypeSabotage = 230;

        // ── 载荷（handler 私有只读视图；不写回 truth/CardDef）────────────────────────────────────────────────
        sealed class LineACreateFixedPayload : AtomRowPayload
        {
            internal string[] TemplateIds;                        // truth unitsToSummon 原序副本
            internal int TemplateCount;                           // 模板个数（1 = 单模板；≥2 且 all=1 = 固定列表）
            internal int IsForEnemy, SummonAllTargets;            // 0/1；all≠0 ⇒ FixedList
            internal int Rounds, FurtherMultiplier;               // 轮数 = fm>0?fm:1；fm 原值
            internal int PlayersAffected, ChanceOfHappening;      // 原版 ca100 不读 pa；chance∈{0,100}
            internal int DormantDamage, DormantHeal, DormantHandBuff, DormantManaBuff, DormantBuffType;   // 同行不读残键只读诊断（⛔ 不施加）
        }

        // ── 独立计数（本原子自有；不读写内核九计数 / 旧 lane 计数）──────────────────────────────────────────────
        static int _atomRowComposerCreateRows;
        static int _atomRowComposerCreateRounds;
        static int _atomRowComposerCreateLanded;
        static int _atomRowComposerCreateOverflow;
        static int _atomRowComposerCreateBroadcasts;
        static int _atomRowComposerCreateSabotage;
        public static int StructuredAtomRowComposerCreateRowsForTest { get { return _atomRowComposerCreateRows; } }
        public static int StructuredAtomRowComposerCreateRoundsForTest { get { return _atomRowComposerCreateRounds; } }
        public static int StructuredAtomRowComposerCreateLandedForTest { get { return _atomRowComposerCreateLanded; } }
        public static int StructuredAtomRowComposerCreateOverflowForTest { get { return _atomRowComposerCreateOverflow; } }
        public static int StructuredAtomRowComposerCreateBroadcastsForTest { get { return _atomRowComposerCreateBroadcasts; } }
        public static int StructuredAtomRowComposerCreateSabotageForTest { get { return _atomRowComposerCreateSabotage; } }
        internal static void ResetLineACreateFixedCounters()
        {
            _atomRowComposerCreateRows = 0; _atomRowComposerCreateRounds = 0; _atomRowComposerCreateLanded = 0; _atomRowComposerCreateOverflow = 0;
            _atomRowComposerCreateBroadcasts = 0; _atomRowComposerCreateSabotage = 0;
        }
        public static void ResetStructuredAtomRowComposerCreateFixedForTest() { ResetLineACreateFixedCounters(); }
        static string LineACreateFixedCountersText()
        {
            return "createRows=" + _atomRowComposerCreateRows + " createRounds=" + _atomRowComposerCreateRounds
                + " created=" + _atomRowComposerCreateLanded + " overflow=" + _atomRowComposerCreateOverflow
                + " broadcasts=" + _atomRowComposerCreateBroadcasts + " sabotage=" + _atomRowComposerCreateSabotage;
        }

        /// <summary>确定模板形判定（纯读 truth 行；适配器/handler 共用同一份）：unitsToSummon 非空且（单模板 或 固定列表 all!=0）。返回 false ⇒ 不属本原子（交旧 owner）。</summary>
        static bool LineACreateFixedIsDeterministicTemplate(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (lg == null) { why = "logic=null"; return false; }
            if (lg.chosenAbility != LineACreateFixedCa) { why = "chosenAbility=" + lg.chosenAbility + "≠100"; return false; }
            var sm = lg.summon;
            if (sm == null) { why = "summon 缺席（动态池空表/未导出，交 D2b/旧 owner）"; return false; }
            var ids = sm.unitsToSummon;
            if (ids == null || ids.Length == 0) { why = "unitsToSummon 空（动态池交 D2b/旧 owner）"; return false; }
            if (ids.Length == 1) return true;                                   // 单模板：all=0 ⇒ GetRandomInt(0,1) 不耗游标；all≠0 ⇒ 整表=该一张。两者都确定。
            if (sm.summonAllTargets == 0) { why = "unitsToSummon 长=" + ids.Length + " 且 summonAllTargets=0（多模板随机取一，交 D2a/旧 owner）"; return false; }
            return true;                                                         // 固定小列表：all≠0 ⇒ 原序全给
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 非单位目标适配器 · linea_ca100_create_fixed（ca100 确定模板行的休眠目标行）
        //    · 原版 GetCardToSummon 固定模板支只读 unitsToSummon/summonAllTargets，不调用 GetTargets(targetCriteria)；收牌方只看 isForEnemy。
        //    · Resolve 不调 ResolveUnitTargets：直接 Ok + 空表（0 RNG / 0 候选筛选）。只认「ca100 且确定模板形」的行；动态池/多模板随机一律 NotMine。
        //    · 注册在列尾（线 A 槽内、线 B/C 之前）：内置 ta30_chosen 先问；本适配器只接内置未认领的 ca100 确定模板行（含 ta10 模板筛选等休眠形状）。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineACa100CreateFixedAdapter : AtomRowTargetAdapter
        {
            internal static readonly LineACa100CreateFixedAdapter Instance = new LineACa100CreateFixedAdapter();
            LineACa100CreateFixedAdapter() { }

            internal override string Shape { get { return LineACreateFixedShapeCa100; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                string dw;
                if (!LineACreateFixedIsDeterministicTemplate(lg, out dw)) { why = dw; return false; }
                var c = lg.targetCriteria;
                spec = new AtomRowTargetSpec { Shape = LineACreateFixedShapeCa100, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  truth 封闭形解码（纯函数；只读 DTO，不写回）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static bool LineACreateFixedFlag01(int v) { return v == 0 || v == 1; }

        /// <summary>ca100 确定模板行封闭形解码。返回 null=Accepted（payload 已填）；非 null=Rejected 原因。调用前已确认确定模板形。</summary>
        static string LineACreateFixedDecode(CardAbilitiesTruth.LogicDto lg, LineACreateFixedPayload p)
        {
            var sm = lg.summon;
            var ids = sm.unitsToSummon;
            int n = ids.Length;
            int all = sm.summonAllTargets;
            if (!LineACreateFixedFlag01(all)) return "summon.summonAllTargets=" + all + "∉{0,1}";
            if (n > 1 && all != 1) return "固定列表(长=" + n + ") 要求 summonAllTargets=1，实际 " + all;
            for (int k = 0; k < n; k++) if (string.IsNullOrEmpty(ids[k])) return "summon.unitsToSummon[" + k + "] 空 id";
            if (!LineACreateFixedFlag01(sm.isForEnemy)) return "summon.isForEnemy=" + sm.isForEnemy + "∉{0,1}";
            if (sm.createAtPos != 0 || sm.moveToPos != 0) return "summon.createAtPos/moveToPos=" + sm.createAtPos + "/" + sm.moveToPos + "≠0（ca100 入手落位不收非零；未映射越形）";
            if (sm.chooseCardInPlay != 0) return "summon.chooseCardInPlay=" + sm.chooseCardInPlay + "≠0（支③场上/墓地取牌不属确定模板形）";
            if (sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0) return "summon.keepEffects/shouldRemoveFromCemetery=" + sm.keepEffects + "/" + sm.shouldRemoveFromCemetery + "≠0（未映射越形）";

            var c = lg.targetCriteria;
            if (c != null && c.selectFromChooseResolution != 0) return "targetCriteria.selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0（GetCardToSummon 支⑤ 先判，不属确定模板形）";
            // 以下为原版 ca100 固定模板支不读的修饰/残键封闭闸（只入闸/投影/日志，⛔ 不施加）。
            if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) return "playersAffected=" + lg.playersAffected + "∉{0,10,20}（同行休眠值仅收现池三档）";
            if (lg.furtherMultiplier < 0) return "furtherMultiplier=" + lg.furtherMultiplier + "<0（未映射）";
            int ch = lg.chanceOfHappening;
            if (ch != 0 && ch != 100) return "chanceOfHappening=" + ch + "（1..99 概率掷骰未映射；原版仅 0/100 必中不掷骰）";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（动作队列参数未建模）";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "multiplier 非中性（原版 local_178 = GetTargets(multiplier).Count × fm ⇒ 动态轮数，不归固定模板确定形）";

            string dmw = AtomBuiltinDormantDamageWhy(lg.damage);
            if (dmw != null) return "同行休眠 damage 不在封闭残形：" + dmw;
            int dh;
            string hw = AtomBuiltinDormantHealWhy(lg, out dh);
            if (hw != null) return "同行休眠 heal 不在封闭残形：" + hw;
            string hbw = AtomBuiltinDormantHandBuffWhy(lg.handBuff);
            if (hbw != null) return "同行休眠 handBuff 不在封闭残形：" + hbw;
            string mw = AtomBuiltinDormantManaBuffWhy(lg.manaBuff);
            if (mw != null) return "同行休眠 manaBuff 不在封闭残形：" + mw;
            int dbt = 0;
            if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff))
            {
                int bt, tn, tv, d1, d2, d3, d4, d5;
                string fw = AtomRowComposerDecodeDormantBuff(lg.buff, out bt, out tn, out tv, out d1, out d2, out d3, out d4, out d5);
                if (fw != null) return "同行休眠 buff 不在封闭残形：" + fw;
                dbt = bt;
            }

            p.TemplateIds = (string[])ids.Clone();
            p.TemplateCount = n; p.IsForEnemy = sm.isForEnemy; p.SummonAllTargets = all;
            p.Rounds = lg.furtherMultiplier > 0 ? lg.furtherMultiplier : 1; p.FurtherMultiplier = lg.furtherMultiplier;
            p.PlayersAffected = lg.playersAffected; p.ChanceOfHappening = ch;
            p.DormantDamage = !PilotTruthDamageNeutral(lg.damage) ? lg.damage.minDamage : 0;
            p.DormantHeal = dh;
            p.DormantHandBuff = !AtomRowComposerHandBuffNeutral(lg.handBuff) ? 1 : 0;
            p.DormantManaBuff = !PilotTruthManaNeutral(lg.manaBuff) ? 1 : 0;
            p.DormantBuffType = dbt;
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 5 · CreateFixed（ca100 createCardInHand 固定模板确定造牌 · 非单位 Player 行 → B115 唯一行原语）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineACreateFixedHandler : AtomRowHandler
        {
            internal static readonly LineACreateFixedHandler Instance = new LineACreateFixedHandler();
            LineACreateFixedHandler() { }

            internal override string Kind { get { return LineACreateFixedKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || lg.chosenAbility != LineACreateFixedCa) return AtomRowDecodeOutcome.NotMine;
                // 旧 owner 边界先行：动态池空表 / 多模板随机一律 NotMine（不占 D2a/D2b 的认领面）。
                string dw;
                if (!LineACreateFixedIsDeterministicTemplate(lg, out dw)) return AtomRowDecodeOutcome.NotMine;
                var t = dc != null ? dc.Target : null;
                bool ourShape = t != null && t.Subject == AtomRowTargetSubject.Player && string.Equals(t.Shape, LineACreateFixedShapeCa100, StringComparison.Ordinal);
                bool builtinTa30 = t != null && t.Subject == AtomRowTargetSubject.Unit && string.Equals(t.Shape, AtomRowComposerShapeTa30, StringComparison.Ordinal);   // 内置 ta30_chosen 先认领的纯 ta30 休眠行
                if (!ourShape && !builtinTa30)
                {
                    why = "LineA.CreateFixed ca100 确定模板只收本模块非单位行(" + LineACreateFixedShapeCa100 + ")或内置 ta30 休眠行（当前 " + (t != null ? t.Subject + "/" + t.Shape + "/ta" + t.Ta : "null") + "）";
                    return AtomRowDecodeOutcome.Rejected;
                }
                var p = new LineACreateFixedPayload();
                string w = LineACreateFixedDecode(lg, p);
                if (w != null) { why = "LineA.CreateFixed " + w; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = p;
                return AtomRowDecodeOutcome.Accepted;
            }

            /// <summary>行级投影（既有钩）：ca100 不是 ca20 固定治疗读点 ⇒ 运行期 abilityHeal(ai,li) 必须为空（同行 truth heal 残键运行期不落治疗行）。</summary>
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return AtomBuiltinRuntimeRowHealColumnWhy(pc != null ? pc.Card : null, pc != null ? pc.Truth : null, pc != null ? pc.AbilityIndex : -1, pc != null ? pc.LogicIndex : -1);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as LineACreateFixedPayload : null;
                if (p == null || ec.Ctx == null || ec.Card == null) return 0;
                var ctx = ec.Ctx; int owner = ec.Owner; string by = ec.By;
                _atomRowComposerCreateRows++;
                if (ctx.Players == null || owner < 0 || owner > 1 || owner >= ctx.Players.Length || ctx.Players[owner] == null)
                {
                    ctx.Log((by ?? "LineA.CreateFixed") + "：LineA.CreateFixed 上下文缺玩家座位 ⇒ 不造牌（零状态）");
                    return 0;
                }
                // B115 行原语要求非空 carrier；ca100 支①②不读它（同 D2a/D2b/Gsc45 先例借本座督军作非空句柄）。极早无督军夹具 ⇒ 不认领式空转（零造牌）。
                var carrier = ctx.Players[owner].Warlord;
                if (carrier == null)
                {
                    ctx.Log((by ?? "LineA.CreateFixed") + "：LineA.CreateFixed 无本座督军句柄（极早夹具）⇒ 不造牌（零状态零计数落地）");
                    return 0;
                }
                int side = p.IsForEnemy != 0 ? 1 - owner : owner;      // 原版 param_4 = thisCard.isPlayer(true) XOR summonCriteria.isForEnemy；true→+0xd0 施放方手，false→+0xd8 对手手
                var receiver = ctx.Players[side];
                if (receiver == null || receiver.Hand == null || receiver.Discard == null)
                {
                    ctx.Log((by ?? "LineA.CreateFixed") + "：LineA.CreateFixed 收牌方座位" + side + "缺手牌/弃牌区 ⇒ 不造牌（零状态）");
                    return 0;
                }
                // createdBy（原版 +0x268 = abilityData.thisCard）：战术正文 thisCard = 刚打出的战术牌 ec.Card（ActingUnit 压 null，靠 CreationSource 盖章）。作用域结束原样还原。
                var prevActing = ctx.ActingUnit;
                var prevSource = ctx.PushCreationSource(ec.Card);
                ctx.ActingUnit = null;
                int landedTotal = 0, spillTotal = 0, broadcasts = 0, sabotage = 0, roundsDone = 0;
                try
                {
                    for (int r = 0; r < p.Rounds; r++)
                    {
                        _atomRowComposerCreateRounds++;
                        roundsDone++;
                        int handBefore = receiver.Hand.Count;
                        int discardBefore = receiver.Discard.Count;
                        // 唯一原语：B115 RunCreateCardInHandRowOfEnchantment。本轮 Fm=0（外层按轮展开，原版 do{}while(local_178) 每轮一次 GetCardToSummon）。
                        var spec = new CardDef.TriggerAbilityIndexSpec
                        {
                            Ab = ec.Step.AbilityIndex, Lg = ec.Step.LogicIndex,
                            Trigger = ec.Binding != null ? ec.Binding.Trigger : 0, TriggerValue = ec.Binding != null ? ec.Binding.TriggerValue : 0,
                            Ca = LineACreateFixedCa, Pa = p.PlayersAffected, Fm = 0, Mult = 0, Ta = -1,
                        };
                        string roundBy = (by ?? "LineA.CreateFixed") + "·round" + r;
                        int createdByPrimitive = RunCreateCardInHandRowOfEnchantment(ctx, owner, carrier, ec.Card, spec, null, null, roundBy);
                        // 只读扫描本轮新增实例：先真进手（手牌尾段，按造牌顺序），后满手溢出（弃牌尾段，保持造牌顺序）。每份都走后处理（原版协程 state1/2/3）。
                        for (int h = handBefore; h < receiver.Hand.Count; h++)
                        {
                            var m = receiver.Hand[h];
                            if (m == null || m.Card == null) continue;
                            landedTotal++;
                            broadcasts++;
                            LineACreateFixedAfterCreatedInstance(ctx, owner, side, m, true, by, ref sabotage);
                        }
                        for (int d = discardBefore; d < receiver.Discard.Count; d++)
                        {
                            var m = receiver.Discard[d];
                            if (m == null || m.Card == null) continue;
                            spillTotal++;
                            broadcasts++;
                            LineACreateFixedAfterCreatedInstance(ctx, owner, side, m, false, by, ref sabotage);
                        }
                        int landedHere = receiver.Hand.Count - handBefore;
                        if (createdByPrimitive != landedHere)
                            ctx.Log(roundBy + "：⚠️ B115 原语返 created=" + createdByPrimitive + " 与实测本轮新进手 " + landedHere + " 张不一致（如实按实测记账）");
                    }
                }
                finally
                {
                    ctx.ActingUnit = prevActing;
                    ctx.CreationSource = prevSource;
                }
                _atomRowComposerCreateLanded += landedTotal;
                _atomRowComposerCreateOverflow += spillTotal;
                _atomRowComposerCreateBroadcasts += broadcasts;
                _atomRowComposerCreateSabotage += sabotage;
                ctx.Log((by ?? "LineA.CreateFixed") + "：ca100 createCardInHand（LineA.CreateFixed · " + (p.TemplateCount == 1 ? "单模板" : "固定列表" + p.TemplateCount + "张原序全给") + " [" + string.Join(",", p.TemplateIds) + "]"
                    + " · all=" + p.SummonAllTargets + " · isForEnemy=" + p.IsForEnemy + " → 收牌方座位" + side + " " + (p.IsForEnemy != 0 ? "对手" : "施放方") + "手牌"
                    + " · " + roundsDone + " 轮（multiplier=any 基准1 × fm=" + p.FurtherMultiplier + "；单模板 GetRandomInt(0,1) 不耗游标 / 固定列表不掷骰） · pa=" + p.PlayersAffected + " 仅休眠"
                    + " · 同行休眠残键 dormantDamage=" + p.DormantDamage + " dormantHeal=" + p.DormantHeal + " dormantHandBuff=" + p.DormantHandBuff + " dormantManaBuff=" + p.DormantManaBuff + " dormantBuffType=" + p.DormantBuffType + " 只入闸/投影、⛔不施加）"
                    + " ⇒ 唯一原语 RunCreateCardInHandRowOfEnchantment（B115）新实例进手 " + landedTotal + " 张、满手溢出进收牌方弃牌堆 " + spillTotal + " 张；CardCreated 广播后处理 " + broadcasts + " 份（溢出亦广播，原版 state3 无条件）；破坏卡 " + sabotage + " 份；createdBy=施放牌「" + (ec.Card != null ? ec.Card.Id : "?") + "」；"
                    + "计数[" + LineACreateFixedCountersText() + "]");
                return landedTotal;
            }
        }

        /// <summary>原版 _ResolveCreateHandCard 协程造出的那一份实例的后处理（既有唯一口；与 D2a/Gsc45 同族同口径，溢出实例也广播 CardCreated，原版 state3 无条件；🆕 会话511 · d2bfix 起三处旧 owner 均已对齐）：
        /// SpellType==230 ⇒ 破坏预调/成就计数/SabotageCreated 信号（无论是否满手，原版在 AddCardNotDrawnToHand 之前发）；
        /// 随后无论 landedInHand 或 overflow 都发 CardCreated 手牌+棋盘两跳（原版 state3 在 AddCardNotDrawnToHand 协程结束后无条件 BroadcastCardCreated）。</summary>
        static void LineACreateFixedAfterCreatedInstance(BattleContext ctx, int owner, int side, CardInstance made, bool landedInHand, string by, ref int sabotage)
        {
            if (ctx == null || made == null || made.Card == null) return;
            if (made.Card.SpellType == LineACreateFixedSpellTypeSabotage)
            {
                BroadcastCreatedCardWithWarlordPreCall(ctx, WhenEventKind.CreatesSabotage, owner, made.Card, by, side);
                ctx.Tally.AddSabotage(owner);
                ctx.Emit(EvtKind.SabotageCreated, owner, -1, made.Card.Name, targetPlayer: side, targetCardId: made.Card.Name);
                sabotage++;
            }
            // 真进手 / 满手溢出：原版 state3 都广播（溢出实例已被 AddCardNotDrawnToHand 送墓地，但协程照常 Finish 并 BroadcastCardCreated(manager, card)）。
            int h = BroadcastCardCreatedHandHops(ctx, made);
            int b = BroadcastCardCreatedBoardHop(ctx, made);
            if (!landedInHand)
                ctx.Log((by ?? "LineA.CreateFixed") + "：满手溢出实例「" + (made.Card != null ? made.Card.Name : "?") + "」已进收牌方弃牌堆；原版 state3 仍 BroadcastCardCreated ⇒ 手牌/棋盘两跳监听 " + h + "/" + b + " 条照发");
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  只读/合成 ForTest 诊断口（仅供 B538；⛔ 生产侧别调；不改变旧计数含义）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>合成/真读 truth 行只读解码：直接用同一 LineACreateFixedHandler.TryDecodeRow 判一行（先过本模块适配器同一判定）。
        /// 返回 "NotMine"（动态池/多模板随机/非 ca100，交旧 owner） / "Rejected"（why=原因） / "Accepted|templates=..;n=..;all=..;enemy=..;rounds=..;fm=..;pa=..;dormantDamage=..;…"。零计数零状态。</summary>
        public static string StructuredAtomRowComposerCreateFixedDecodeForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!LineACa100CreateFixedAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw)) { why = aw; return "NotMine"; }
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B538_SYNTH", DisplayName = "B538_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineACreateFixedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            var p = (LineACreateFixedPayload)row.Payload;
            return "Accepted|templates=" + string.Join("+", p.TemplateIds) + ";n=" + p.TemplateCount + ";all=" + p.SummonAllTargets + ";enemy=" + p.IsForEnemy + ";rounds=" + p.Rounds + ";fm=" + p.FurtherMultiplier
                + ";pa=" + p.PlayersAffected + ";chance=" + p.ChanceOfHappening + ";dormantDamage=" + p.DormantDamage + ";dormantHeal=" + p.DormantHeal + ";dormantHandBuff=" + p.DormantHandBuff + ";dormantManaBuff=" + p.DormantManaBuff + ";dormantBuffType=" + p.DormantBuffType;
        }

        /// <summary>合成 DTO 直调：对**合成** truth 行（如固定小列表 all=1、同行休眠残键组合、越形负例）走同一 handler.TryDecodeRow + 同一 ExecuteRow。
        /// caster = 调用方给的运行期 CardDef（合成卡的 AbilitySummons[0] 须与 lg.summon 一致；B115 唯一原语从运行期投影取模板表）；
        /// 不经内核 Dispatch/帧 ⇒ 只动本原子独立计数；runs/steps/hits 与旧计数不动。返回 fired = 真进手新实例数；Rejected/NotMine ⇒ 0 + why，零计数零状态。</summary>
        public static int StructuredAtomRowComposerCreateFixedExecuteSyntheticForTest(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            if (ctx == null || caster == null) { why = "ctx/caster=null"; return 0; }
            if (lg == null) { why = "logic=null"; return 0; }
            AtomComposerEnsureKernel();
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!LineACa100CreateFixedAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw)) { why = aw ?? "NotMine"; return 0; }
            var dc = new AtomRowDecodeContext { Card = caster, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = caster.Id ?? "B538_SYNTH", DisplayName = caster.Name ?? "B538_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineACreateFixedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = why ?? "NotMine"; return 0; }
            row.Handler = LineACreateFixedHandler.Instance; row.Kind = LineACreateFixedKind; row.Target = spec; row.TargetAdapter = LineACa100CreateFixedAdapter.Instance;
            string by = "B538合成DTO·" + (caster.Id ?? "?");
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0 };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = caster, Step = row, StepIndex = 0, Targets = new List<UnitState>(), By = by, ByRoot = "B538合成DTO", SourceName = caster.Name ?? caster.Id ?? "?", CastToken = "b538:synthdto", Binding = binding,
            };
            return LineACreateFixedHandler.Instance.ExecuteRow(ec);
        }

        /// <summary>只读诊断（整卡行表）：直接问内置 trigger0_tactic 帧的 TryDecodeTruth / RuntimeProjectionWhy，返回 "ok:&lt;kinds&gt;" / "decodeFail: …" / "runtimeDrift: …"。
        /// 仅用于断言/排查为什么一张卡没被 v23 认领（零计数零状态；不改任何表）。</summary>
        public static string StructuredAtomRowComposerCreateFixedFrameDiagForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "null card";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth missing";
            AtomComposerEnsureKernel();
            AtomRowComposerPlan p; string why;
            if (!AtomTrigger0TacticFrame.Instance.TryDecodeTruth(card, tc, out p, out why) || p == null) return "decodeFail: " + (why ?? "?");
            var kinds = new List<string>();
            for (int i = 0; i < p.Steps.Count; i++) kinds.Add(p.Steps[i].Kind + "/" + p.Steps[i].TargetShape);
            string rw = AtomTrigger0TacticFrame.Instance.RuntimeProjectionWhy(card, tc, p);
            return rw == null ? "ok: " + string.Join(" ", kinds.ToArray()) : "runtimeDrift: " + rw;
        }

        /// <summary>合成真读诊断口：一行 truth DTO + 指定「目标行形状」（默认本模块适配器；传 "ta30_chosen" 模拟内置 ta30 先认领）走同一 handler 解码。零计数零状态。</summary>
        public static string StructuredAtomRowComposerCreateFixedDecodeWithShapeForTest(CardAbilitiesTruth.LogicDto lg, string shape, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null;
            if (string.Equals(shape, AtomRowComposerShapeTa30, StringComparison.Ordinal)) spec = new AtomRowTargetSpec { Shape = AtomRowComposerShapeTa30, Ta = 30, Subject = AtomRowTargetSubject.Unit, Criteria = lg.targetCriteria };
            else if (string.Equals(shape, LineACreateFixedShapeCa100, StringComparison.Ordinal)) spec = new AtomRowTargetSpec { Shape = LineACreateFixedShapeCa100, Ta = lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : 0, Subject = AtomRowTargetSubject.Player, Criteria = lg.targetCriteria };
            else spec = new AtomRowTargetSpec { Shape = shape ?? "null", Ta = lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : 0, Subject = AtomRowTargetSubject.Unit, Criteria = lg.targetCriteria };
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B538_SYNTH", DisplayName = "B538_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineACreateFixedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            var p = (LineACreateFixedPayload)row.Payload;
            return "Accepted|templates=" + string.Join("+", p.TemplateIds) + ";n=" + p.TemplateCount + ";all=" + p.SummonAllTargets + ";enemy=" + p.IsForEnemy + ";rounds=" + p.Rounds + ";fm=" + p.FurtherMultiplier
                + ";pa=" + p.PlayersAffected + ";chance=" + p.ChanceOfHappening + ";dormantDamage=" + p.DormantDamage + ";dormantHeal=" + p.DormantHeal + ";dormantHandBuff=" + p.DormantHandBuff + ";dormantManaBuff=" + p.DormantManaBuff + ";dormantBuffType=" + p.DormantBuffType;
        }

        /// <summary>合成直调：对真实 live truth 行 (ab,lg) 走同一 handler 解码 + 同一 ExecuteRow（不经内核 Dispatch ⇒ 只动本原子独立计数；runs/steps/hits 不动）。
        /// 要求该行属确定模板形且 live 运行期卡投影有对应 abilitySummon（真实卡表卡）。返回 fired = 真进手新实例数；why=非 Accepted 原因。若 ctx/card 上下文缺 → 返回 0 并在 why 说明。</summary>
        public static int StructuredAtomRowComposerCreateFixedExecuteTruthRowForTest(BattleContext ctx, int owner, CardDef card, int abilityIndex, int logicIndex, out string why)
        {
            why = null;
            if (ctx == null || card == null) { why = "ctx/card=null"; return 0; }
            AtomComposerEnsureKernel();
            var tc = CardAbilitiesTruth.Find(card.Id);
            var lg = tc != null && tc.abilities != null && abilityIndex >= 0 && abilityIndex < tc.abilities.Length && tc.abilities[abilityIndex] != null && tc.abilities[abilityIndex].logic != null && logicIndex >= 0 && logicIndex < tc.abilities[abilityIndex].logic.Length ? tc.abilities[abilityIndex].logic[logicIndex] : null;
            if (lg == null) { why = "truth 行不存在"; return 0; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = logicIndex, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            if (!LineACa100CreateFixedAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, lg, out spec, out aw)) { why = aw ?? "NotMine（非 ca100 确定模板形）"; return 0; }
            var dc = new AtomRowDecodeContext { Card = card, Truth = tc, Ability = tc.abilities[abilityIndex], AbilityIndex = abilityIndex, LogicIndex = logicIndex, CardId = tc.id ?? card.Id, DisplayName = string.IsNullOrEmpty(tc.name) ? card.Id : tc.name, Target = spec };
            AtomRowDecodeOutcome oc = LineACreateFixedHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = "NotMine"; return 0; }
            row.Handler = LineACreateFixedHandler.Instance; row.Kind = LineACreateFixedKind; row.Target = spec; row.TargetAdapter = LineACa100CreateFixedAdapter.Instance;
            string by = "B538合成·" + card.Id + "·row(" + abilityIndex + "," + logicIndex + ")";
            var binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = abilityIndex, RequiresPayment = false, PaymentAmount = 0 };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = card, Step = row, StepIndex = logicIndex, Targets = new List<UnitState>(), By = by, ByRoot = "B538合成", SourceName = string.IsNullOrEmpty(card.Name) ? card.Id : card.Name, CastToken = "b538:synth", Binding = binding,
            };
            return LineACreateFixedHandler.Instance.ExecuteRow(ec);
        }
    }
}
