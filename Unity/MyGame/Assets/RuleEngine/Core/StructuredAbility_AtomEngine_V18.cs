// StructuredAbility_AtomEngine_V18.cs — 会话501 · 原子引擎 v18：底座 lane `cost_change_reduce`（普通战术正文 ca50 buffHand 固定减费）
//
// ── 范围与认领面（只认整卡可闭合的 clean/param 两卡两行；不认卡号通配，事实表只登记已逐格核过的两张）──────────────────
//   · GOF37  Da Green Horde（Goff · 战术 · 印费3 · targeted=0）：abilities[0] trigger0 → 单行 ca50 buffHand
//       handBuff{ cardEffect{ buffType=2 changeCost, costChange=-1, untilEndOfTurn=1 }, playersAffected 缺省=0 Both,
//                 limitedUses=0/numberOfUses=0, targetCriteria{ ta50 inHandFiltered, friendlyUnits=1, includeMinions=1, keywordFilter=0 } }
//       EN「Your troops cost 1 less this turn」⇒ 本方手牌里所有「部队卡」(cardType Minion＝CardDef type unit，任意关键词) 本回合 −1 费。
//       同行休眠残键（⛔ 不施放，只入闸/运行期投影）：buff{ buffType=1, rangeAttackChange=2, untilPlayerTurnStart=1 }、
//       furtherMultiplier=1、logic.targetCriteria{ friendlyUnits=1, includeMinions=1, ta0 }。
//   · TL41  Overwhelming Swarm（Leviathan · 战术 · 印费3 · targeted=0）：abilities[0] trigger0 → 单行 ca50 buffHand
//       handBuff{ cardEffect{ buffType=2, costChange=-1, untilEndOfTurn=1 }, playersAffected=10 Self, limitedUses=0/numberOfUses=0,
//                 targetCriteria{ ta50, friendlyUnits=1, includeMinions=1, keywordFilter=5 Infantry } }
//       EN「Your Infantry troops cost 1 less this turn」⇒ 本方手牌里 keyword==5 Infantry 的部队卡本回合 −1 费。
//       同行休眠残键：buff{ buffType=1, healthChange=3 }（永久、无时限）只入闸/不施加；logic.targetCriteria 缺席。
//   其余 ca50 / ChangeCost 行（clean row-only、gated 8 卡、dirty、subsystem/aura/extrinsic、dynamic VO、limitedUses、随机手牌…）一律不收：
//     事实表未命中 ⇒ AtomCostReduceIsFactCard=false ⇒ 下方旧路逐字不变；不靠卡号前缀/名字通配。
//
// ── 原版语义（本轮实读 d:/2/tools/decomp_full；C=可读 cpp2il AbilityLogic.cs）────────────────────────────────────────
//   · ca50 分支：G `AbilityLogic__PlayAbility.c:1377-1437`（既有锚点 A099；本行 token `HandEffect__GetNewInstanceOfThisEffect`）
//       iVar8==0x32(50) 非 whileInPlay 支：handBuff(+0x60) GetNewInstance → cardEffect.enchantingCard=thisCard、originalIsPlayer=thisCard.isPlayer、
//       isHandBuff=1；按 **handBuff.playersAffected(+0x18)** 分派：Self(10)→AddHandEffect(thisCard.isPlayer)；Both(0)→先 AddHandEffect(thisCard.isPlayer)
//       再 AddHandEffect(!isPlayer)；Enemy(20)→只 AddHandEffect(!isPlayer)。C `AbilityLogic.cs:714-762` 同构。
//       ⇒ GOF37 playersAffected=0 Both：自己手一趟 + 敌方手一趟；TL41 playersAffected=10 Self：只自己手一趟。
//       ⇒ 逻辑级 playersAffected（两卡 truth 均 0）在 ca50 支里一次不读；truth 的 logic.targetCriteria / buffEffect / furtherMultiplier 也不读：
//         furtherMultiplier(+0x38) 只在序言 `AbilityLogic__PlayAbility.c:232-237` 乘进 local_178（既有 A052/A160），case50 全段不引用 local_178 / possibleTargets
//         （possibleTargets 只来自序言 GetTargets，本两卡 maxTargets=0 不掷骰）⇒ fm=1（GOF37）与 buff range+2 / health+3 全是休眠残键，只入闸/投影。
//   · AddHandEffect：G `PlayerHand__AddHandEffect.c:88-139`（既有 A103）：先 cardEffect.doNotStack(+0x75)=1 并把该 HandEffect 收进 activeEffects(+0x48)（无条件），
//       再遍历 currentHand(+0x50) 逐张 FilterMethods.CheckIfMeetsCriteria(enchantingCard, raw, card, handEffect.targetCriteria, 0) 命中 → CardScript.AddEffect(card, cardEffect, −1)。
//   · 手牌筛选：G `FilterMethods__CheckIfMeetsCriteria.c:216-232`（A033）：候选与施放者同方(+0x40 相等)才要求 friendlyUnits(+0x14)!=0，异方要求 enemyUnits(+0x15)!=0；
//       ⇒ Both 的敌方手那一趟：criteria friendlyUnits=1、enemyUnits=0 ⇒ 敌方手任何牌恒不命中（唯一产物是敌方手记录表里一条永不生效的惰性记录，沿用 B07 口径不建模；
//         本引擎记录只落在施放者自己的 HandEffectRecords 上、只贴施放者自己的手牌）。Self 行原版根本不调敌方手。
//       `:281-293`（A034）卡种白名单：raw cardType 0 Minion 要求 includeMinions(+0x17)；20 Tactic 要 includeSpells、10 Hero 要 includeHero、0x28 要 includeWhispers。
//       `:304-313` keywordFilter(+0x2c)!=0 ⇒ RawCardScript.IsKeyword(raw, kf)（excludeRace=0 取包含型）；⇒ GOF37 只 includeMinions=1：部队卡（任意关键词）；
//         TL41 includeMinions=1 + keywordFilter=5(Infantry)：仅 Infantry 部队卡。两卡 includeHero=0、includeSpells=0 ⇒ 战术/防御/督军/附魔不进。
//   · 费用落点：G `CardScript__AddEffect.c:331-405`：buffType∈{1,2,10} 共用 activeEffects(+0x108)；合并到既有记录的必要条件含「新卡效果 doNotStack(+0x75)==0」；
//       PlayerHand.AddHandEffect 已把新记录预置 +0x75=1 ⇒ 每次施放对每张命中手牌 List.Add 一条独立 bt2 记录（不合并）⇒ 连打两张线性叠加（各 −1）。
//       G `EntityScript__get_CurrentCost.c:30-92`：正序遍历该牌自己的 activeEffects，buffType==2 逐条累加 costChange(+0x68)；无 setCost(0x5f) 时 = clamp0(印费 + Σ costChange)。
//       ⇒ 费用是「按份」的：只有命中那一刻在施放者手上的那些 CardInstance 各得一条 −1；同名卡另一份/牌库/敌方手不加；印费 0 时夹在 0（CostOf 既有 max(0,…)）。
//   · 到期：G `PlayerHand__UpdateCardEffects.c:95-104,329-333`：BattleManager.ResolveEndTurn 对双方手传 endOfTurn=1；endOfTurn 且 cardEffect.untilEndOfTurn(+0x32)!=0 ⇒ RemoveHandEffectAt 摘记录。
//       ⇒ untilEndOfTurn=1 的减费在施放这一回合结束时全部消失（不论谁的回合标记；本两卡只在己方回合自然打出）。两个手牌行不限次：
//       G `PlayerHand__CardPlayedWithEffects.c:24-46`：只有 limitedUses(+0x28)!=0 才 numberUses-- 并在 <1 时 RemoveHandEffectAt；本两卡 limitedUses=0 ⇒ 打出被减费的牌不核销记录。
//   · 后进手牌：G `PlayerHand__SetupCardInHand.c:36-76`（A105）：新牌进手时遍历 activeEffects，过同一 targetCriteria 且尚未带该记录 ⇒ AddEffect ⇒ 本回合后来抽到/造到手里的合格牌也吃 −1。
//
// ── 原语复用（⛔ 不另造费用系统/手牌效果表/到期器）──────────────────────────────────────────────────────────────────
//   · 记录与费用账 = 既有 B07 手牌增益机器（`StructuredAbility_ManaHandBuff.cs`）的同一本账、同一协议：
//       HandEffect{ Op=null, Spec=CardDatabase.AbilityBuffsOf(card) 里那条 at=handBuff 的运行期 AbilityBuffSpec, Source="B07MH|"+cardId,
//                   Uses=null(不限次), Expire=EndOfTurn, ExpireTurn=ctx.Turn, RecordId=ctx.NextHandEffectRecord() } 加入 ctx.Players[owner].HandEffectRecords；
//       每张合格手牌：`MhbHandCardEligible(inst, owner, spec)`（TargetCriteriaEval.MatchesRawCard 卡面级等价）+ `MhbPinAndAttach` 钉一条带 Tag `B07手牌增益#<rid>` 的
//       CostMod{ Player=owner, HandOf=owner, Key="*", HandInstanceId=inst.Id, Delta=spec.CostChange(负), ExpireTurn=ctx.Turn, Tag=… } 并把同一 entry 加进 inst.HandEffects。
//     既有钩子因此自动接管本 lane 的记录（零改 ManaHandBuff.cs/RuleCore.cs/EffectResolver.cs）：
//       · 后进手牌：RuleCore.SetupCardInHand → HandEffectFits(Spec 支) → AttachHandEffectCopy → AttachHandAbilityBuffCopy：`MhbIsOurs(src)` 命中（Source 前缀）→ StructuredManaHandBuffAttachCopy：
//         再判 MhbHandCardEligible → 钉同形 Tagged CostMod（ExpireTurn=spec.UntilEndOfTurn!=0?ctx.Turn:-1）并共享同一 entry/RecordId。
//       · 回合末：RuleCore.ExpireHandBuffs(endOfTurn:true) 按 entry.Expire==EndOfTurn 从记录表与所有手牌摘掉 → 末尾 StructuredManaHandBuffReconcilePinned 把不再带同 RecordId 条目的 Tagged CostMod 当场移除 ⇒ CostOf 立刻回印价。
//       · 打出被减费的部队：RuleCore.PlayCard → ApplyHandBuffs：本 lane 条目 Op=null 不产生旧文本 op、Uses=null 不核销次数；ClearHandEffect(inst) 后 ReconcilePinned 摘掉该份的 Tagged CostMod；记录表条目仍在 ⇒ 其余手牌/后来进手的合格牌继续 −1。
//       · 销毁式离手/弃牌：RemoveCostEffects → StructuredManaHandBuffForgetInstanceEffects(inst) 摘该份本族条目 + 既有按 HandInstanceId 清 CostMod；Reset（回手/偷/变身）：StructuredManaHandBuffResetForInstance。
//       · 战术/防御牌正常不可能带本 lane 条目（criteria includeSpells=0）；若将来有带条目的牌走战术路，既有 StructuredManaHandBuffOnTacticPlayed 也按同族处理。
//     ⛔ 不调用 B07 的 RunStructuredManaHandBuffTacticBody/RunStructuredManaBuffRow，不读写 StructuredManaHandBuffExecutionsForTest；B07 的 15 行白名单/审计表/计数/行为逐字不变。
//     ⛔ 不改 RuleCore.CostOf / ExpireCostMods / ApplyHandBuffs / ExpireHandBuffs 任何一行：本 lane 只是既有 CostMods + 手牌效果账的又一个写入者。
//   · 唯一绑定原语：`CostOf` 现算；0 RNG（固定 −1、不限次、无 maxTargets、无随机选牌）、0 新存储、0 新到期器。
//
// ── 整卡闸（事实表 canon + 逐格 + 运行期投影）＋漂移口径（照 v15–v17）────────────────────────────────────────────────
//   · 入口：只在 `TryExecuteStructuredAtomTactic` 顶部加一条事实表专属分流 `if (AtomCostReduceIsFactCard(card)) return TryExecuteStructuredAtomHandCostReduceTactic(...)`；
//     不进 TryCompileTacticAtomPlan / TryCompileStructuredAtomPlan ⇒ 旧 v1–v17 lane 的编译/认领/专属快照/public 谓词面零改（StructuredAtomSnapshotForTest 对本两卡仍返回空）。
//   · truth：GtCanonAbility/GtCanonLogic 整卡逐字等于事实表 + ability 头逐格 + row 解码逐格（含休眠残键 profile）。truth 任一不符 ⇒ 静默 false：零计数零状态零 RNG 零审计日志（不记 Drift，同 v15）。
//   · 运行期：CardDef 卡种/type/targeted、TriggerAbilityIndices 整卡一行签名 {Ab0,Lg0,Trigger0,TV0,Ca50,Pa0}、TriggerAbilityRowsOf(0) 同签名、
//     AbilityTargetCriteriaAt(0,0) 36 格 = truth 逻辑级 criteria 投影、CardDatabase.AbilityBuffsOf(card) 恰 2 行（休眠 buffEffect ↔ truth buff 全字段；handBuff ↔ 运行期 spec 全字段+criteria）、
//     abilityDamage(0,0) 全零中性、abilityHeal/abilityMana 行缺席且 Sole 为 null、abilitySummon(0,0) 中性、acting/level criteria 无行、Conditions 空且无 (0,0,"target") 条件行。
//     任一不符 ⇒ `_atomKit.Drift(card.Id + "：" + why)` **一次** + false；事实表卡归本 lane 专属，TryExecuteStructuredAtomTactic 直接返回 false 交回旧正文链（⛔ 不再落其它 Atom lane 重复编译/重复记 Drift）。
//   · 旧路回落：自然 PlayCard 下 Atom 返回 false ⇒ RunTacticBodyOpsWithDamageHealOwner 继续旧 ResolveOps/既有 owner（本两卡不在任何其它 owner 白名单 ⇒ 旧正文 lowercost 路径照常把牌打出去；不断言旧路数值）。
//
// ── 计数（B492ATOM 原 kit 语义不变 + 本 lane 独立诊断；⛔ 不读写 v14/v15/v16/v17 计数）────────────────────────────────
//   · _atomKit：executions 每卡每次认领进入执行体 +1 · steps 每行 +1（恒 1）· applied/stunned/buffed 恒 0 · declined 仅当 fired==0 · drift 仅运行期投影不符。
//   · fired = hits = 本次施放在「当时己方手牌」里实际钉上 Tagged CostMod 的合格 CardInstance 数（≥0；敌方手惰性一趟不建模、不计）。
//       注：hits==0 时记录仍按原版无条件登记（之后本回合新进手的合格牌照样吃减费），只是本次没有当场命中任何手牌 ⇒ 标准 kit 记 declined+1。
//   · StructuredAtomCostReduceCastsForTest = 本 lane 实际进入执行体次数（每次施放 1；直接 Atom 入口也计）；StructuredAtomCostReducePinnedForTest = 各次施放当场钉上手牌数之和。
//     后进手补挂（既有 B07 钩子）、到期清扫、Reconcile 不计入本 lane 计数。
//   · 版本化只读审计：StructuredAtomOwnsCostReduceTacticForTest / StructuredAtomCostReduceSnapshotForTest 只报本 lane；旧通用/v6…v17 快照面不看本 lane。
// ==========================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomLaneCostReduce = "cost_change_reduce";
        internal const string AtomCostReduceName = "ChangeCost";
        internal const string AtomCostReduceShapeTroops = "ta50_friendly_minions_eot";
        internal const string AtomCostReduceShapeInfantry = "ta50_friendly_infantry_eot";

        /// <summary>事实表一行：整卡 truth canon 固定快照（两张已逐格实读的原版卡；⛔ 不按名字/前缀通配）。</summary>
        sealed class AtomCostReduceFactEntry
        {
            public string CardId, Name;
            public int CardType, Targeted, Trigger, AbilityIndex, AbilityContext;
            public int[] OwnedLogic;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
        }

        static readonly AtomCostReduceFactEntry[] _atomCostReduceFacts =
        {
            new AtomCostReduceFactEntry
            {   // GOF37 Da Green Horde · 可见 Goff 战术 · 印费3 · targeted=0 · 单 ability trigger0 ctx0 · 单行 ca50 buffHand
                // 行使能：handBuff.cardEffect bt2 costChange−1 untilEndOfTurn=1；playersAffected 缺省=0(Both)；limitedUses/numberOfUses=0；criteria ta50 friendly1 minions1 kw0
                // 休眠：buffEffect bt1 range+2 untilPlayerTurnStart=1；furtherMultiplier=1；logic.targetCriteria friendly1 minions1(ta0)
                CardId = "GOF37", Name = "Da Green Horde", CardType = 20, Targeted = 0, Trigger = 0, AbilityIndex = 0, AbilityContext = 0,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=buffType=1;rangeAttackChange=2;untilPlayerTurnStart=1;chosenAbility=50;furtherMultiplier=1;handBuff=cardEffect=buffType=2;costChange=-1;untilEndOfTurn=1;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=50;targetCriteria=friendlyUnits=1;includeMinions=1",
                    },
                },
            },
            new AtomCostReduceFactEntry
            {   // TL41 Overwhelming Swarm · 可见 Leviathan 战术 · 印费3 · targeted=0 · 单 ability trigger0 ctx0 · 单行 ca50 buffHand
                // 行使能：handBuff.cardEffect bt2 costChange−1 untilEndOfTurn=1；playersAffected=10(Self)；limitedUses/numberOfUses=0；criteria ta50 friendly1 minions1 keywordFilter=5 Infantry
                // 休眠：buffEffect bt1 health+3（无时限旗标）；logic.targetCriteria 缺席
                CardId = "TL41", Name = "Overwhelming Swarm", CardType = 20, Targeted = 0, Trigger = 0, AbilityIndex = 0, AbilityContext = 0,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=buffType=1;healthChange=3;chosenAbility=50;handBuff=cardEffect=buffType=2;costChange=-1;untilEndOfTurn=1;playersAffected=10;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=50",
                    },
                },
            },
        };

        /// <summary>v18 逐格运行期行规格（由 live truth 解码 + 运行期投影核对后绑定 HandSpec；旧 v1–v17 步骤为 null）。</summary>
        sealed class AtomCostReduceRowSpec
        {
            public string Shape;
            public int Ca;
            public int CostChange;                       // 负值固定减费（本两卡 −1）
            public int UntilEndOfTurn;                   // 本波只收 1（回合末到期）
            public int HandPlayersAffected;              // HandEffect.playersAffected：0 Both / 10 Self（ca50 读这一格）
            public int HandTargetsAffected, HandFriendlyUnits, HandIncludeMinions, HandKeywordFilter, HandMaxTargets;
            public int DormantFurtherMultiplier;         // truth furtherMultiplier：只入序言 local_178，ca50 不读
            public int DormantLogicCriteriaKind;         // 0 缺席（TL41）/ 1 friendlyUnits=1+includeMinions=1（GOF37）
            public int DormantBuffType, DormantBuffHealthChange, DormantBuffRangeChange, DormantBuffUntilPlayerTurnStart, DormantBuffUntilEndOfTurn;
            public CardDatabase.AbilityBuffSpec HandSpec; // 运行期 abilityBuffs 里 at=handBuff 的那一行（闸通过后绑定；记录/钉费用用它）
        }

        static int _atomCostReduceCasts;
        static int _atomCostReducePinned;
        /// <summary>v18 只读诊断：本 lane 实际进入执行体的次数（累计；ResetStructuredAtomCostReduceForTest 清零；⛔ 与 B07/v14/v15/v16/v17 计数无关）。</summary>
        public static int StructuredAtomCostReduceCastsForTest { get { return _atomCostReduceCasts; } }
        /// <summary>v18 只读诊断：各次施放当场钉上带 Tag 费用记录的己方手牌张数之和（后进手补挂/到期不计；累计；Reset 清零）。</summary>
        public static int StructuredAtomCostReducePinnedForTest { get { return _atomCostReducePinned; } }
        public static void ResetStructuredAtomCostReduceForTest() { _atomCostReduceCasts = 0; _atomCostReducePinned = 0; }

        /// <summary>v18 只读审计快照（DATA 断言/诊断用；不含 v1–v17 任何 lane）。</summary>
        public sealed class AtomCostReduceSnapshot
        {
            public string CardId, Name, Atom, Lane, Shape;
            public int TriggerNumber, CardType, CostChange, UntilEndOfTurn, HandPlayersAffected, HandTargetsAffected, HandFriendlyUnits, HandIncludeMinions, HandKeywordFilter;
            public int DormantFurtherMultiplier, DormantLogicCriteriaKind, DormantBuffType, DormantBuffHealthChange, DormantBuffRangeChange, DormantBuffUntilPlayerTurnStart, DormantBuffUntilEndOfTurn;
        }

        static AtomCostReduceFactEntry AtomCostReduceFactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomCostReduceFacts.Length; i++)
                if (string.Equals(_atomCostReduceFacts[i].CardId, id, StringComparison.Ordinal)) return _atomCostReduceFacts[i];
            return null;
        }

        /// <summary>v18 事实表专属分流谓词：仅登记的两张战术卡为真（执行入口据此先于通用编译分流；⛔ 不用于其它 lane/单位）。</summary>
        static bool AtomCostReduceIsFactCard(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var e = AtomCostReduceFactOf(card.Id);
            return e != null && e.CardType == 20;
        }

        /// <summary>v18 整卡 truth canon 闸：全部 ability 的 GtCanonAbility + 每行 GtCanonLogic 逐字等于事实表；卡种/targeted/无主动替代同事实表。</summary>
        static bool AtomCostReduceWholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomCostReduceFactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != entry.CardType || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != entry.Targeted) return false;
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

        // ── truth 逐格解码（canon 已锁全形；这里再把语义字段读成强类型规格，任一非白名单格 → 原因串，false 回落旧路）────────────

        /// <summary>criteria 里「除 targetsAffected/friendlyUnits/includeMinions/keywordFilter 以外」的所有格必须中性。
        /// ⚠️ JsonUtility 会把缺席嵌套对象物化成全零实例 ⇒ countCriteria 用 TruthCriteriaAbsent 判，不拿 != null 当存在。</summary>
        static string AtomCostReduceCriteriaTailWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c.enemyUnits != 0 || c.includeHero != 0 || c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0
                || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "夹带其它卡种/阵营 include 旗标";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0)
                return "夹带 exclude* 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.excludeRace != 0) return "夹带 army/excludeRace 筛选";
            if (c.traitsFilter != 0 || c.excludeTrait != 0 || c.conditionsFilter != 0 || c.excludeCondition != 0) return "夹带 trait/condition 筛选";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "maxTargets/selectMethod≠0（不裁剪不随机）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带 stat/spell/choose 筛选";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        /// <summary>logic 级 targetCriteria（ca50 不读；只入闸/投影）：只允许缺席(TL41)或 GOF37 的 friendlyUnits=1+includeMinions=1(ta0) 休眠形状。</summary>
        static string AtomCostReduceDormantLogicCriteriaWhy(CardAbilitiesTruth.CriteriaDto c, out int kind)
        {
            kind = 0;
            if (TruthCriteriaAbsent(c)) return null;
            if (c == null) return "空引用";
            if (c.targetsAffected == 0 && c.friendlyUnits == 1 && c.includeMinions == 1 && c.keywordFilter == 0)
            {
                string tail = AtomCostReduceCriteriaTailWhy(c);
                if (tail != null) return tail;
                kind = 1;
                return null;
            }
            return "不在休眠白名单（仅允许缺席或 friendlyUnits=1+includeMinions=1+ta0）";
        }

        /// <summary>truth.buff（ca50 不读的休眠残键 buffEffect）：只允许事实表两种 profile；其它任何非零字段一律拒。返回 null=吻合。</summary>
        static string AtomCostReduceDormantBuffTruthWhy(CardAbilitiesTruth.BuffDto b, out int buffType, out int rangeChange, out int healthChange, out int untilPlayerTurnStart, out int untilEndOfTurn)
        {
            buffType = 0; rangeChange = 0; healthChange = 0; untilPlayerTurnStart = 0; untilEndOfTurn = 0;
            if (b == null) return "truth.buff 缺席（事实表两卡都带休眠残键，须逐格入闸）";
            if (b.buffType != 1) return "truth.buff.buffType=" + b.buffType + "≠1(addStats 休眠残键)";
            bool gof = b.rangeAttackChange == 2 && b.healthChange == 0 && b.untilPlayerTurnStart == 1 && b.untilEndOfTurn == 0;
            bool tl = b.rangeAttackChange == 0 && b.healthChange == 3 && b.untilPlayerTurnStart == 0 && b.untilEndOfTurn == 0;
            if (!gof && !tl) return "truth.buff 休眠 profile 漂移（range=" + b.rangeAttackChange + " health=" + b.healthChange + " pts=" + b.untilPlayerTurnStart + " eot=" + b.untilEndOfTurn + "）";
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "truth.buff 夹带时限/表现/extrinsic 旗标";
            if (b.trait != 0 || b.traitValue != 0 || b.newRace != 0 || b.meleeAttackChange != 0 || b.armourChange != 0 || b.costChange != 0 || b.randomValueChange != 0) return "truth.buff 夹带其它属性/改费/随机增量";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.costValueOptions != 0) return "truth.buff 带动态 valueOptions";
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "truth.buff 夹带特殊旗标";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "truth.buff 带 effectName/effectText";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "truth.buff 引用附魔模板";
            buffType = b.buffType; rangeChange = b.rangeAttackChange; healthChange = b.healthChange; untilPlayerTurnStart = b.untilPlayerTurnStart; untilEndOfTurn = b.untilEndOfTurn;
            return null;
        }

        /// <summary>handBuff.cardEffect：只收 buffType2 changeCost 负固定值 + untilEndOfTurn=1；其余增量/旗标/动态值/附魔/文本全中性。</summary>
        static string AtomCostReduceHandCardEffectTruthWhy(CardAbilitiesTruth.BuffDto b, out int costChange)
        {
            costChange = 0;
            if (b == null) return "handBuff.cardEffect 缺席";
            if (b.buffType != 2) return "buffType=" + b.buffType + "≠2(changeCost)";
            if (b.costChange >= 0) return "costChange=" + b.costChange + "（本波只收负值固定减费）";
            if (b.untilEndOfTurn != 1) return "untilEndOfTurn=" + b.untilEndOfTurn + "≠1（本波只收本回合限时）";
            if (b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "cardEffect 夹带其它 until* 时限";
            if (b.costValueOptions != 0 || b.randomValueChange != 0) return "cardEffect 带动态值(costValueOptions/randomValueChange)";
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.permanentBuff != 0 || b.doNotStack != 0) return "cardEffect 夹带表现/extrinsic/permanent/doNotStack 旗标";
            if (b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "cardEffect 夹带特殊类型旗标";
            if (b.trait != 0 || b.traitValue != 0 || b.newRace != 0 || b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0) return "cardEffect 夹带属性/trait 增量";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "cardEffect 带属性动态 valueOptions";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "cardEffect 带 effectName/effectText";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "cardEffect 引用附魔模板";
            costChange = b.costChange;
            return null;
        }

        /// <summary>handBuff.targetCriteria：恰 ta50 + friendlyUnits=1 + includeMinions=1 + keywordFilter∈{0,5}；其余格由 Tail 全中性。</summary>
        static string AtomCostReduceHandCriteriaTruthWhy(CardAbilitiesTruth.CriteriaDto c, AtomCostReduceRowSpec sp)
        {
            if (c == null) return "handBuff.targetCriteria 缺席";
            if (c.targetsAffected != 50) return "targetsAffected=" + c.targetsAffected + "≠50(inHandFiltered)";
            if (c.friendlyUnits != 1) return "friendlyUnits=" + c.friendlyUnits + "≠1（只作用施放方自己手牌）";
            if (c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "≠1（只作用部队卡）";
            if (c.keywordFilter != sp.HandKeywordFilter) return "keywordFilter=" + c.keywordFilter + "≠" + sp.HandKeywordFilter;
            string tail = AtomCostReduceCriteriaTailWhy(c);
            if (tail != null) return tail;
            return null;
        }

        /// <summary>v18 truth 行解码：ca50 buffHand 固定减费 + 两卡已登记的休眠残键 profile。返回 null=吻合并输出 spec；否则给原因。</summary>
        static string AtomCostReduceRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomCostReduceRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 50) return "chosenAbility=" + lg.chosenAbility + "≠50(buffHand)";
            if (lg.playersAffected != 0) return "逻辑级 playersAffected=" + lg.playersAffected + "≠0（ca50 不读它，两卡 truth 均 0）";
            if (lg.furtherMultiplier != 0 && lg.furtherMultiplier != 1) return "furtherMultiplier=" + lg.furtherMultiplier + " 不在{0,1}";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席（动态倍率不归本波）";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性（ca50 不读伤害，truth 两卡全零）";
            if (!PilotTruthHealNeutral(lg.heal)) return "heal 非中性（ca50 不读治疗）";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性（ca50 不读法力）";
            if (!PilotTruthSummonNeutral(lg.summon)) return "summon 非中性（ca50 不读召唤）";
            int lcKind;
            string why = AtomCostReduceDormantLogicCriteriaWhy(lg.targetCriteria, out lcKind);
            if (why != null) return "logic.targetCriteria：" + why;
            int dbType, dbRange, dbHealth, dbPts, dbEot;
            why = AtomCostReduceDormantBuffTruthWhy(lg.buff, out dbType, out dbRange, out dbHealth, out dbPts, out dbEot);
            if (why != null) return why;
            var hb = lg.handBuff;
            if (hb == null) return "handBuff 缺席";
            if (hb.playersAffected != 0 && hb.playersAffected != 10) return "handBuff.playersAffected=" + hb.playersAffected + " 不在{0 Both,10 Self}";
            if (hb.limitedUses != 0 || hb.numberOfUses != 0) return "handBuff.limitedUses/numberOfUses=" + hb.limitedUses + "/" + hb.numberOfUses + "≠0/0（本波只收不限次）";
            int cc;
            why = AtomCostReduceHandCardEffectTruthWhy(hb.cardEffect, out cc);
            if (why != null) return "handBuff.cardEffect：" + why;
            var hc = hb.targetCriteria;
            if (hc == null) return "handBuff.targetCriteria 缺席";
            int kw = hc.keywordFilter;
            if (kw != 0 && kw != 5) return "handBuff.targetCriteria.keywordFilter=" + kw + " 不在{0(none),5(Infantry)}";
            spec = new AtomCostReduceRowSpec
            {
                Shape = kw == 5 ? AtomCostReduceShapeInfantry : AtomCostReduceShapeTroops, Ca = 50, CostChange = cc, UntilEndOfTurn = 1,
                HandPlayersAffected = hb.playersAffected, HandTargetsAffected = 50, HandFriendlyUnits = 1, HandIncludeMinions = 1, HandKeywordFilter = kw, HandMaxTargets = 0,
                DormantFurtherMultiplier = lg.furtherMultiplier, DormantLogicCriteriaKind = lcKind,
                DormantBuffType = dbType, DormantBuffHealthChange = dbHealth, DormantBuffRangeChange = dbRange, DormantBuffUntilPlayerTurnStart = dbPts, DormantBuffUntilEndOfTurn = dbEot,
            };
            why = AtomCostReduceHandCriteriaTruthWhy(hc, spec);
            if (why != null) { spec = null; return "handBuff.targetCriteria：" + why; }
            return null;
        }

        // ── 运行期投影闸（CardDef/CardDatabase；返回 null=全符，否则 Drift 原因）────────────────────────────────────────

        /// <summary>运行期逻辑级 36 格 criteria 投影：普通卡 playerTurn=-1/0 哨兵容许；其余 = truth 逻辑级休眠 criteria（GOF37 friendly+minions；TL41 全零）。</summary>
        static bool AtomCostReduceRuntimeLogicCriteriaOk(CardDef.CountSetSpec s, AtomCostReduceRowSpec sp)
        {
            if (s == null || sp == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            int fr = sp.DormantLogicCriteriaKind == 1 ? 1 : 0;
            return s.TargetsAffected == 0 && s.FriendlyUnits == fr && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == fr && s.IncludeRemnants == 0
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>运行期 at=handBuff 那行是否等于 truth 逐格规格：复用 B07 既有 spec 对照器（BuffType2/CostChange/UntilEndOfTurn/pa/Uses/旗标/36格 criteria）。</summary>
        static bool AtomCostReduceRuntimeHandSpecOk(CardDatabase.AbilityBuffSpec s, AtomCostReduceRowSpec sp)
        {
            if (s == null || sp == null || !s.IsHandBuff) return false;
            var w = new StructuredManaHandBuffRow
            {
                CardId = "v18", IsHand = true, HasHand = true, Ca = 50,
                HbPa = sp.HandPlayersAffected, HbLimited = 0, HbNumUses = 0, HbCostChange = sp.CostChange, HbUntilEot = sp.UntilEndOfTurn,
                HasTc = true, TcTa = 50, TcFriendly = 1, TcMinions = 1, TcSpells = 0, TcKeyword = sp.HandKeywordFilter,
            };
            if (!MhbEngineHandSpecMatches(s, w)) return false;
            // B07 的 spec 对照器只覆盖它自己五行用到的格；v18 运行期 handBuff 行再加一道「其余格必须中性」补齐（防未被它检查的格被篡改后漏放）：
            // TargetSelectMethod / ExcludeTrait / 各 exclude* / Attack·Health·ManaCost·Rarity 四组筛选及 Option / PlayerTurn 真值 / excludeEnchantments。
            var c = s.Criteria;
            if (c == null) return false;
            if (c.TargetSelectMethod != 0 || c.ExcludeTrait != 0 || c.ExcludeNotSelf != 0 || c.ExcludeSimilarCards != 0 || c.ExcludeTargetted != 0 || c.ExcludeFriendlyHero != 0 || c.ExcludeEnemyHero != 0) return false;
            if (c.AttackFilter != 0 || c.AttackFilterOption != 0 || c.CurrentHealthFilter != 0 || c.CurrentHealthFilterOption != 0
                || c.ManaCostFilter != 0 || c.ManaCostFilterOption != 0 || c.RarityFilter != 0 || c.RarityFilterOption != 0) return false;
            if (c.PlayerTurn != -1 && c.PlayerTurn != 0) return false;
            if (c.ExcludeEnchantmentIds != null && c.ExcludeEnchantmentIds.Length > 0) return false;
            return true;
        }

        /// <summary>运行期 at=buffEffect 那行（休眠残键）是否逐格等于 truth.buff profile：只许命中 truth 的增量与时限，其余全中性（⛔ 不施加，只证明投影没漂）。</summary>
        static bool AtomCostReduceRuntimeDormantBuffOk(CardDatabase.AbilityBuffSpec r, AtomCostReduceRowSpec sp)
        {
            if (r == null || sp == null || r.IsHandBuff) return false;
            if (r.Ab != 0 || r.Lg != 0 || r.BuffType != 1 || r.BuffType != sp.DormantBuffType) return false;
            if (r.RangeAttackChange != sp.DormantBuffRangeChange || r.HealthChange != sp.DormantBuffHealthChange) return false;
            if (r.UntilPlayerTurnStart != sp.DormantBuffUntilPlayerTurnStart || r.UntilEndOfTurn != sp.DormantBuffUntilEndOfTurn) return false;
            if (r.UntilEnemyTurnStart != 0 || r.UntilFollowingPlayerTurnStart != 0 || r.UntilNextAttack != 0) return false;
            if (r.Trait != 0 || r.TraitValue != 0 || r.NewRace != 0 || r.MeleeAttackChange != 0 || r.ArmourChange != 0 || r.CostChange != 0 || r.RandomValueChange != 0) return false;
            if (r.MeleeAttackValueOptions != 0 || r.RangeAttackValueOptions != 0 || r.ArmourValueOptions != 0 || r.HealthValueOptions != 0 || r.CostValueOptions != 0) return false;
            if (r.PermanentBuff != 0 || r.DoNotStack != 0 || r.MarkOfChaosType != 0 || r.DaemonHostType != 0 || r.MutationType != 0) return false;
            if (r.Extrinsic != 0 || r.ExtrinsicVariable != 0) return false;
            if (r.EnchantmentPathId != 0 || !string.IsNullOrEmpty(r.EnchantmentId)) return false;
            return true;
        }

        /// <summary>v18 运行期投影闸（只读 CardDef/CardDatabase）。全符时把 at=handBuff 运行期行绑定到 sp.HandSpec。返回 null=全符；否则 Drift 原因。</summary>
        static string AtomCostReduceRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomCostReduceFactEntry entry, AtomCostReduceRowSpec sp)
        {
            if (card == null || tc == null || entry == null || sp == null || sp.HandSpec != null) return "v18 内部事实/规格不一致";
            if (card.IsUnit || card.CardType != 20) return "v18 runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != entry.Targeted) return "v18 runtime Targeted=" + card.Targeted + " 与事实表 targeted=" + entry.Targeted + " 不一致";
            // 运行期 v17/v20/v32 列投影：abilityTriggers / abilityTargets.ta / abilityMultipliers.fm / chosenAbility（truth 整卡 canon 已锁，这里核运行期投影是否同格）。
            if (!card.AbilityTriggersVersioned) return "v18 runtime abilityTriggers 未知（旧表）";
            if (!card.AbilityTargetsVersioned || !card.AbilityMultipliersVersioned) return "v18 runtime abilityTargets/abilityMultipliers 未知（旧表）";
            var ats = card.AbilityTargets;
            if (ats == null || ats.Count != 1) return "v18 runtime AbilityTargets 行数=" + (ats == null ? "null" : ats.Count.ToString()) + "≠1";
            var at = ats[0];
            if (at == null || at.Trigger != 0) return "v18 runtime AbilityTargets[0].Trigger≠0";
            if (at.TargetsAffected == null || at.TargetsAffected.Length != 1 || at.TargetsAffected[0] != 0) return "v18 runtime abilityTargets.ta[0] 不是 [0]（truth 逻辑级 ta=any）";
            if (at.FurtherMultiplier == null || at.FurtherMultiplier.Length != 1 || at.FurtherMultiplier[0] != sp.DormantFurtherMultiplier) return "v18 runtime abilityMultipliers.fm[0] 与 truth furtherMultiplier=" + sp.DormantFurtherMultiplier + " 不一致";
            var chosenAb = card.ChosenAbilities;
            if (chosenAb == null || chosenAb.Length != 1 || chosenAb[0] != 50) return "v18 runtime chosenAbility 不是 [50]";
            var all = card.TriggerAbilityIndices;
            if (all == null) return "v18 runtime TriggerAbilityIndices 未知（旧表）";
            if (all.Length != 1) return "v18 runtime TriggerAbilityIndices 行数=" + all.Length + "≠1";
            var ar = all[0];
            if (ar == null || ar.Ab != 0 || ar.Lg != 0 || ar.Trigger != 0 || ar.TriggerValue != 0 || ar.Ca != 50 || ar.Pa != 0) return "v18 runtime TriggerAbilityIndices[0] 不是 {Ab0,Lg0,Trigger0,TV0,Ca50,Pa0}";
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 1) return "v18 runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠1";
            var rr = rows[0];
            if (rr == null || rr.Ab != 0 || rr.Lg != 0 || rr.Trigger != 0 || rr.TriggerValue != 0 || rr.Ca != 50 || rr.Pa != 0) return "v18 runtime TriggerAbilityRowsOf(0)[0] 不是 {Ab0,Lg0,Trigger0,TV0,Ca50,Pa0}";
            if (!card.AbilityTargetCriteriaVersioned) return "v18 runtime abilityTargetCriteria 未知（旧表）";
            if (!AtomCostReduceRuntimeLogicCriteriaOk(card.AbilityTargetCriteriaAt(0, 0), sp)) return "v18 runtime AbilityTargetCriteriaAt(0,0) 与 truth 逻辑级休眠 criteria 投影不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "v18 runtime abilityBuffs 未知（旧表）";
            if (buffs.Count != 2) return "v18 runtime abilityBuffs 行数=" + buffs.Count + "≠2（truth：[休眠 buffEffect, handBuff]）";
            bool handOk = false, dormantOk = false; CardDatabase.AbilityBuffSpec handSpec = null;
            for (int i = 0; i < buffs.Count; i++)
            {
                var b = buffs[i];
                if (b == null) return "v18 runtime abilityBuffs[" + i + "] 为空";
                if (AtomCostReduceRuntimeHandSpecOk(b, sp))
                {
                    if (handOk) return "v18 runtime abilityBuffs 有重复的 handBuff 行";
                    handOk = true; handSpec = b;
                }
                else if (AtomCostReduceRuntimeDormantBuffOk(b, sp))
                {
                    if (dormantOk) return "v18 runtime abilityBuffs 有重复的休眠 buffEffect 行";
                    dormantOk = true;
                }
                else return "v18 runtime abilityBuffs[" + i + "] 与 truth 投影不一致（isHand=" + b.IsHandBuff + " bt=" + b.BuffType + " cost=" + b.CostChange + " range=" + b.RangeAttackChange + " health=" + b.HealthChange + " eot=" + b.UntilEndOfTurn + " pts=" + b.UntilPlayerTurnStart + " pa=" + b.PlayersAffected + "）";
            }
            if (!handOk || !dormantOk || handSpec == null) return "v18 runtime abilityBuffs 缺 truth 的 handBuff 或休眠 buffEffect 行";
            sp.HandSpec = handSpec;
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v18 runtime 载荷列未知（旧表）";
            var d = card.AbilityDamageAt(0, 0);
            if (d == null || d.Ab != 0 || d.Lg != 0 || d.Min != 0 || d.Max != 0 || d.ValueOptions != 0 || d.Type != 0) return "v18 runtime abilityDamage(0,0) 非全零中性占位";
            if (card.AbilityHealAt(0, 0) != null) return "v18 runtime abilityHeal(0,0) 非空（truth 无治疗载荷）";
            if (card.AbilityManaBuffAt(0, 0) != null) return "v18 runtime abilityMana(0,0) 非空（truth 无能量载荷）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "v18 runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, 0), 0)) return "v18 runtime abilitySummon(0,0) 不是全零中性占位";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v18 runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v18 runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v18 runtime unitConditions 非空/未知（truth 外层无此列）";
            CardDef.ConditionSpec csDrop;
            if (card.TryGetCondition(0, 0, "target", out csDrop)) return "v18 runtime unitConditions 有 (0,0,target) 行";
            return null;
        }

        /// <summary>v18 编译：仅事实表两卡；live truth canon→逐格解码→运行期投影。任何不符 false；仅运行期不符记一次 Drift。</summary>
        static bool TryCompileTacticHandCostReducePlan(CardDef card, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var entry = AtomCostReduceFactOf(card.Id);
            if (entry == null || entry.CardType != 20) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            if (!AtomCostReduceWholeTruthMatches(tc, entry)) return false;                      // truth 漂移：静默 false（零计数零 Drift）
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return false;
            var ab = abils[0];
            if (ab.trigger != entry.Trigger || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != entry.AbilityContext || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != 1 || lgs[0] == null) return false;
            AtomCostReduceRowSpec sp;
            if (AtomCostReduceRowTruthWhy(lgs[0], out sp) != null || sp == null) return false;
            string rwhy = AtomCostReduceRuntimeProjectionWhy(card, tc, entry, sp);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }
            var steps = new List<StructuredAtomStep>(1)
            {
                new StructuredAtomStep
                {
                    Kind = AtomCostReduceName, LogicIndex = 0, Ca = 50, Amount = sp.CostChange, Logic = lgs[0],
                    Wave3 = null, AddStats = null, Trait = null, TimedStats = null, TargetShape = sp.Shape, Expiry = sp.UntilEndOfTurn, CostReduce = sp,
                },
            };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomCostReduceName, Keyword = null, Lane = AtomLaneCostReduce,
                TriggerNumber = entry.Trigger, OwnerCost = card.Cost, Amount = sp.CostChange, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v18 防御性步骤核对（编译期已封闭；到不了 false）。</summary>
        static bool AtomCostReduceStepsValid(StructuredAtomPlan plan, out AtomCostReduceRowSpec sp)
        {
            sp = null;
            if (plan == null || plan.Lane != AtomLaneCostReduce || plan.Keyword != null || plan.TriggerNumber != 0 || plan.Steps == null || plan.Steps.Count != 1) return false;
            var st = plan.Steps[0];
            if (st == null || st.CostReduce == null || st.Logic == null) return false;
            sp = st.CostReduce;
            if (st.Kind != AtomCostReduceName || st.Ca != 50 || sp.Ca != 50 || st.Amount != sp.CostChange || sp.CostChange >= 0) return false;
            if (st.LogicIndex != 0 || sp.UntilEndOfTurn != 1 || st.Expiry != 1) return false;
            if (sp.HandTargetsAffected != 50 || sp.HandFriendlyUnits != 1 || sp.HandIncludeMinions != 1 || sp.HandMaxTargets != 0) return false;
            if (sp.HandKeywordFilter != 0 && sp.HandKeywordFilter != 5) return false;
            if (sp.HandPlayersAffected != 0 && sp.HandPlayersAffected != 10) return false;
            if (!string.Equals(sp.Shape, sp.HandKeywordFilter == 5 ? AtomCostReduceShapeInfantry : AtomCostReduceShapeTroops, StringComparison.Ordinal)) return false;
            if (!string.Equals(st.TargetShape, sp.Shape, StringComparison.Ordinal)) return false;
            if (st.Wave3 != null || st.AddStats != null || st.TimedStats != null || st.Trait != null || st.Ec != null) return false;
            if (sp.HandSpec == null || !sp.HandSpec.IsHandBuff || sp.HandSpec.Ab != 0 || sp.HandSpec.Lg != 0) return false;
            if (sp.HandSpec.BuffType != 2 || sp.HandSpec.CostChange != sp.CostChange || sp.HandSpec.UntilEndOfTurn != 1) return false;
            if (st.Logic.chosenAbility != 50 || st.Logic.handBuff == null || st.Logic.handBuff.cardEffect == null || st.Logic.handBuff.cardEffect.costChange != sp.CostChange) return false;
            return true;
        }

        // ==========================================================================================
        //  执行体：原版 ca50 → AddHandEffect（自己手记录 + 逐张命中牌钉 Tagged CostMod）；唯一原语 = 既有 B07 账 + RuleCore.CostOf/到期/后进手钩子。
        // ==========================================================================================
        static bool TryExecuteStructuredAtomHandCostReduceTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            StructuredAtomPlan plan;
            if (!TryCompileTacticHandCostReducePlan(card, out plan) || plan == null || plan.Lane != AtomLaneCostReduce) return false;
            AtomCostReduceRowSpec sp;
            if (!AtomCostReduceStepsValid(plan, out sp)) return false;
            // 同 v4/v6/v7/v10/v13/v15 战术正文口径：chosen 带突触 ⇒ 计数前整卡让回旧路（零计数零状态零 RNG；本两卡 targeted=0，自然路 chosen=null）。
            if (chosen != null && chosen.Has(KeywordTable.Synapse))
            {
                ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                return false;
            }
            _atomKit.Inc("executions");
            _atomCostReduceCasts++;
            _atomKit.Inc("steps");
            string by = "原子引擎[" + AtomCostReduceName + "]·" + plan.CardId + "·step0";
            var ps = ctx.Players[owner];
            var spec = sp.HandSpec;
            // ── ① 原版 PlayerHand.AddHandEffect：记录无条件收进施放者自己的 activeEffects（HandEffectRecords），即使当前零张命中 ──
            // 同一本账/同一协议（Source 前缀 B07MH| + Tag B07手牌增益#<RecordId>）⇒ 后进手/到期/打出/丢弃/Reset 全部由既有钩子处理。
            var entry = new CardInstance.HandEffect
            {
                Op = null,
                Spec = spec,
                Source = StructuredManaHandBuffSourcePrefix + plan.CardId,
                RecordId = ctx.NextHandEffectRecord(),
                Uses = null,                                  // limitedUses=0：不限次；打出被减费的牌不核销
                ActingUnit = ctx.ActingUnit,
                Target = null,
                Expire = CardInstance.HandBuffExpiry.EndOfTurn, // untilEndOfTurn=1
                ExpireTurn = ctx.Turn,
                Extrinsic = false, Permanent = false,
            };
            ps.HandEffectRecords.Add(entry);
            // ── ② 逐张当前己方手牌过原版手牌筛选（卡面级匹配：includeMinions=1 / 可选 keywordFilter=5 Infantry；friendlyUnits 由「只扫本方手」保证）──
            int hits = 0; int scanned = ps.Hand.Count;
            var mhbPlan = new StructuredManaHandBuffPlan { Row = null, Card = card, CardId = card.Id, IsHand = true, HandSpec = spec };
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
                MhbPinAndAttach(ctx, owner, hi, mhbPlan, entry, by);   // 既有 B07 钉法：CostMod{Player=HandOf=owner, Key="*", HandInstanceId=hi.Id, Delta=spec.CostChange, ExpireTurn=ctx.Turn, Tag} + hi.HandEffects.Add(entry)
                hits++;
            }
            _atomCostReducePinned += hits;
            fired = hits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log(by + "：trigger 0 → ca50 buffHand changeCost " + sp.CostChange + " untilEndOfTurn=1（HandEffect.playersAffected=" + sp.HandPlayersAffected + " → "
                  + (sp.HandPlayersAffected == 0 ? "Both：本方手命中 " + hits + " 张；敌方手那一趟 friendlyUnits=1 对敌方牌恒不命中，惰性记录沿用 B07 不建模" : "Self：本方手命中 " + hits + " 张")
                  + "；handBuff.targetCriteria ta50 friendlyUnits=1 includeMinions=1 keywordFilter=" + sp.HandKeywordFilter + (sp.HandKeywordFilter == 5 ? "(Infantry)" : "(none=全部部队)")
                  + " limitedUses=0 不限次）⇒ 钉带 Tag 的费用记录 " + hits + " 条，RecordId=" + entry.RecordId
                  + "；休眠 buffEffect（buffType=" + sp.DormantBuffType + " range+" + sp.DormantBuffRangeChange + " health+" + sp.DormantBuffHealthChange + " untilPlayerTurnStart=" + sp.DormantBuffUntilPlayerTurnStart
                  + "）与 furtherMultiplier=" + sp.DormantFurtherMultiplier + " 仅入闸/投影、⛔不施放；原子计数[" + _atomKit.CountersText() + "] 本lane累计 casts=" + _atomCostReduceCasts + " pinned=" + _atomCostReducePinned);
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：v18 手牌减费结算完成 1 步（pinned=" + hits + "，costChange=" + sp.CostChange + " untilEndOfTurn=1）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v18 只读自检门：是否命中普通战术正文手牌固定减费 lane（独立 lane `cost_change_reduce`；不改旧 v1–v17 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsCostReduceTacticForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileTacticHandCostReducePlan(card, out plan) && plan != null && plan.Lane == AtomLaneCostReduce;
        }

        /// <summary>v18 只读审计快照：仅当卡命中 `cost_change_reduce` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v17 lane）。</summary>
        public static AtomCostReduceSnapshot[] StructuredAtomCostReduceSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileTacticHandCostReducePlan(card, out plan) || plan == null || plan.Lane != AtomLaneCostReduce) return new AtomCostReduceSnapshot[0];
            if (plan.Steps == null || plan.Steps.Count != 1 || plan.Steps[0] == null || plan.Steps[0].CostReduce == null) return new AtomCostReduceSnapshot[0];
            var sp = plan.Steps[0].CostReduce;
            return new[]
            {
                new AtomCostReduceSnapshot
                {
                    CardId = plan.CardId, Name = plan.Name, Atom = plan.Atom, Lane = plan.Lane, Shape = sp.Shape,
                    TriggerNumber = plan.TriggerNumber, CardType = 20, CostChange = sp.CostChange, UntilEndOfTurn = sp.UntilEndOfTurn,
                    HandPlayersAffected = sp.HandPlayersAffected, HandTargetsAffected = sp.HandTargetsAffected, HandFriendlyUnits = sp.HandFriendlyUnits, HandIncludeMinions = sp.HandIncludeMinions, HandKeywordFilter = sp.HandKeywordFilter,
                    DormantFurtherMultiplier = sp.DormantFurtherMultiplier, DormantLogicCriteriaKind = sp.DormantLogicCriteriaKind,
                    DormantBuffType = sp.DormantBuffType, DormantBuffHealthChange = sp.DormantBuffHealthChange, DormantBuffRangeChange = sp.DormantBuffRangeChange, DormantBuffUntilPlayerTurnStart = sp.DormantBuffUntilPlayerTurnStart, DormantBuffUntilEndOfTurn = sp.DormantBuffUntilEndOfTurn,
                },
            };
        }
    }
}
