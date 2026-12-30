// StructuredAbility_Codex145.cs — 会话 480 · B13「trigger145 Codex → ca260 triggerEffectInCard → 模板 trigger0 ca10」结构化 owner（首批 1 行 / 1 卡）
//
// ── 范围（只认下面这一行的整副正文；任何漂移一律整条交回旧路，⛔ 不半执行）──────────────────────────────
//   row_uid UM82|normal|0|0 · Sergeant Gadriel / 军士加德里尔 · Ultramarines · unit(cardType0 Minion) · Legendary · cost7 · melee7 / range6 / health7 / armour0
//   cardTraits: flying(390) + codex(1000)（静态层；codex 是 trigger145 的资格特性，不产生额外 logic 行）
//   truth UM82.abilities[0]：trigger=145 Codex · triggerValue0 · 全 ability 级闸缺省（无 actingCardCriteria / targetCriteria / boardCriteria / multiCountCriteria / randomAbilityChoice / priority 非默认）
//     logic[0]（唯一一行）：chosenAbility=260 triggerEffectInCard · playersAffected=0 · furtherMultiplier=0 · multiplier 缺省 · chanceOfHappening=0 · checkIfCasterInPlay=0
//       targetCriteria：targetsAffected=10 allFiltered · friendlyUnits=1 · includeHero=1 · includeMinions=1 · includeSelf=1（其余全 0/缺省）
//       buff：buffType=0（none 默认，不是 buffType12/15/16 的挂载）· 唯一有效载荷 buff.enchantment.m_PathID=-4255833173094542867
//     → 模板 d4ef67e300a56834f9cef7715118362f「Sergeant Gadriel」(mName 6 Ultramarines-Sergeant Gadriel_enchantment)
//       cardType=0 Minion（⚠️ 与 T9 三张战术模板 cardType=20 不同）· spellType0 · manaCost7 · traits Flying/Rally
//       abilities[0] trigger=0 ThisCardPlayed · triggerValue0 · logic[0] ca=10 doDamage · pa=0 · ta=10 · fm=0 · mult=0
//         criteria：targetsAffected=10 · maxTargets=1 · enemyUnits=1 · includeHero=1 · includeMinions=1 · includeRemnants=1（其余全 0）
//         cond=220 dealtKillDmg（原版枚举名与语义相反：= EnoughPendingDamageToDie「将死」）· ex=1（取反 ⇒ 只要「未将死」的敌人）
//         damage：minDamage=1 · maxDamage=2 · damageType=5 Random · valueOptions=90 RandomizedOnResolution
//
// ── 原版第一权威（本轮实读；G=d:/2/tools/decomp_full 伪C · I=.../cpp2il/out_il2csharp/Assembly-CSharp 可读C#仅作对照）──────
//   【触发 ①】谁让 Codex 响：花光法力
//     · `BattleManager__CheckIfCodexTriggered.c:30-37`：param_3(manaLeft)==0 才继续；param_5(shouldCheckCost)!=0 时读 card.CurrentCost，<1 直接 return。
//       PayCardCost.c:30 传 shouldCheckCost=1；PayActiveAbilityCostOath.c:30 / PayCardPlayedCostOath.c:24 传 0（Oath 付费支不看 card.CurrentCost）。
//       ⇒ 只有「付费后剩余法力恰为 0」才入队；不是每次出牌、也不是攻击后。
//     · 入队物 = BattleAction(actionType 0x46=70 triggerPlayerCodex, casterCard=刚付费的牌, targetCard=出牌时点选的目标或 null)。不在这里选「哪些单位」。
//   【触发 ②】ResolveTriggerPlayerCodex（BattleManager__ResolveTriggerPlayerCodex.c:184-509）：
//     · local_140 / local_240 不是幻影形参：Ghidra 把同一个按值传入的 BattleAction 复制到了两块栈区（local_218 区与 local_318 区）；
//       两区的 +0xd8 槽分别是 local_140 / local_240，= BattleAction.casterCard（ctor 写 `param_1+0x36`/*dword*/ = +0xd8；见 `BattleAction__.ctor.c:15`）。
//       所以 `if (local_140 != 0)` = casterCard 非空；整段是「先 casterCard、再同侧其它在场单位」，不是两个未知来源。
//     · :184-185 `CardScript__TriggerCodex(casterCard, targetCard)`：刚付费的那张牌自己先作为载体发一次 trigger145。
//     · :233-234/:283 若 casterCard.raw.HasAbilityType(0x91=Codex) → `BroadcastUnitCodex(bm, casterCard)`：其余在场单位收 TriggeredCodex(650)。
//     · :285-509 遍历 bm.unitsInPlay（+0x470 活列表）：跳过 == casterCard 的那张；每轮现判 IsInPlay；
//       `:445 *(card+0x40) == *(casterCard+0x40)` 同一方 ⇒ `:496 CardScript__TriggerCodex(card, targetCard)`；
//       随后 `:500 HasCurrentTrait(card,1000=codex)` 为真则 `:504 BroadcastUnitCodex(bm, card)`（触发 650 监听者，不是再发一次 145）。
//     ⇒ **自动 Codex 只响「付费方自己」场上的单位（含刚打出/刚用完主动能力的那张本身），不响对方场上带 Codex 的单位。**
//   【触发 ③】CardScript__TriggerCodex.c:23-30：OnTrigger(raw, 0x91=145 Codex, bm, thisCard=param_1, actingCard=param_1, targetCard = param_2!=null?param_2:param_1)。
//     ⇒ 监听单位自己就是 thisCard / actingCard；自动出牌非指定目标时 targetCard 回落自己（出牌有目标时是该目标）。本行外层 ta10 不读 targetCard。
//   【外层 ca260】AbilityLogic__PlayAbility.c 跳转表 0x104 支（2534-2551 → LAB_18081e1c0 2851-2877；锚点 A005-A007 已载）：
//     · 先按 logic.targetCriteria 收外层目标（本行 ta10…）；模板 raw = logic.buffEffect.enchantment（buffType==16 才用 cardChosenInSelection，本行 buffType=0）。
//     · 外层 multiplier 缺省(any→1) × furtherMultiplier 缺省(0→不乘) ⇒ 恰 1 轮；每轮对**外层列表每个目标 T** 调 `CardScript__TriggerOtherCardAbility(T, 模板raw, 0)`。
//   【模板立即触发】CardScript__TriggerOtherCardAbility.c:14-22（A008）→ RawCardScript__OnTriggerEffectInCard.c:9-16（A010）
//     → RawCardScript__TriggerAbilities(raw=模板, trigger=0, bm, thisCard=T, actingCard=T, targetCard=0, …（A010：匿名对象0、第8参=1、其余0）)。
//     ⇒ **不是把模板附到 T 身上**（不建 ActiveEnchantments），而是以 T 为该模板的 thisCard/actingCard 立即跑模板 trigger0 那一条 ability。
//   【外层目标池】AbilityLogic__GetTargets.c:972-990 ta=10/210 支：GetUnitsInPlayList 按**thisCard(=UM82) 所在方**取单位；CheckIfMeetsCriteria 再逐候选筛；
//     · FilterMethods__CheckIfMeetsCriteria.c:216-228 同侧要 friendlyUnits、异侧要 enemyUnits；:232-243 includeSelf=0 时排除 thisCard、excludeNotSelf 非 0 排除非自身；
//       :273-278 includeRemnants=0 排除残骸；:280-293 卡种白名单（10 Hero→includeHero、0 Minion→includeMinions、20 Tactic→includeSpells、40 Whispers→includeWhispers）；
//       :298-303 conditionsFilter/excludeCondition → MeetsConditionCriteria（本行外层无 condition）；maxTargets=0 ⇒ 不裁剪、不抛随机数。
//     ⇒ 外层 = UM82 所在方的在场单位中「督军 + 所有非残骸部队」，**包含 UM82 自己**；不含对方单位、不含己方残骸。
//        （核查期己方单位可能已被前一次模板触发带来的连锁打死/离场：原版外层 list 是快照、逐项仍调 TriggerOtherCardAbility；我们的 B115 执行器对已死/离场载体也不会补判。）
//   【模板 ca10 目标池】AbilityLogic__PlayAbility.c:1461-1508（A001）：DamageCriteria opt/min/max → DamageInfo → DealMultiDamage。
//     · GetTargets(thisCard=T, criteria)：ta=10 enemyUnits=1 includeHero=1 includeMinions=1 includeRemnants=1 maxTargets=1 targetSelectMethod=0(缺省)。
//       `GetUnitsInPlayPooledList.c:30-86`：源 = bm.unitsInPlay 活列表；按 includeHero/Minions(卡种 10/0) 与 includeRemnants（参数 !=0 时残骸也算）及 IsInPlay 过滤；
//       相对侧由 `GetTargets.c:924-990` 的 friendly/enemy 位与 bVar16/cond 控制（本行为 thisCard=T 的敌方一侧）。
//     · FilterMethods__MeetsConditionCriteria.c:253-257：cond 0xdc(220) → CardScript__EnoughPendingDamageToDie；
//       CardScript__EnoughPendingDamageToDie.c:31-42…:133-135：state==5(waitingToDie) ⇒ true；否则 Health>0 或 CurrentSurvivor!=0 时看 pendingDamage（空⇒false，非空⇒EnoughPendingDamageToDieWithDamageValues），Health<=0 且 Survivor==0 ⇒ true。
//       `MeetsConditionCriteria.c:384-389`：exclude ? !match : match。ex=1 ⇒ **排除「已经救不回来/将死」的候选**；
//       ⚠️ 它**不是**「已受伤」(cond40 damaged)、**不是**「曾造成击杀/本回合击杀过」——枚举名 `dealtKillDmg` 会误导；活着的满血/受伤单位只要没被待结伤害判死就都合法。
//     · 池子建好后多于 maxTargets：`GetTargets.c:1250-1262` default 支：每轮 `GetRandomInt(bm, 0, list.Count)` 取一个并从暂存表 RemoveAt，直到取满 maxTargets ⇒ maxTargets=1 且合法目标 N>1 时恰掷 1 次选 1 个；N==1 不掷；N==0 无目标。
//     · 伤害数值：`AbilityLogic__GetValueFromCriteria.c` opt 0x5a(90) 支直接返回 min（=1，不掷）；`GetAdjustedDamage.c:22-31`：type(+0x1c)<13 且掩码 0x1420（位 5/10/12）命中 ⇒ `GetRandomInt(bm, min, max+1)`；type5→构造的 DamageInfo 类型归 0（:33-38）。
//       `BattleManager._ResolveMultiDamage_d__456__MoveNext.c:130-141`：逐目标循环里对每个仍 IsInPlay 的目标调 GetAdjustedDamage(目标, damageInfo, true) ⇒ **每个实际被打的目标各掷一次 [1,2]**（本模板 maxTargets=1 ⇒ 每次模板触发至多 1 次伤害掷骰）。
//       PlayAbility.c:1461-1508 尾：opt!=90 且 type==5 会 LogError 并把类型清 0；本行 opt=90 合法走随机档。
//   【随机次序/次数小结（每次 Codex 触发、外层 N_out 个己方单位、每个单位模板触发时合法敌人数 N_in）】
//     · 外层选人：无随机（ta10 全取、maxTargets0）。按外层列表顺序逐个模板触发。
//     · 每个外层目标：① 内层 GetTargets：N_in>1 才有 1 次 ctx.GetRandomInt(0,N_in) 选目标；N_in==1 → 0 次；N_in==0 → 无伤害（也不会掷伤害骰）。
//       ② 有目标后：该目标 1 次 GetAdjustedDamage → ctx.GetRandomInt(1,3) 得 1 或 2；Hurt。
//     ⇒ 不预先为「整张卡」掷一次伤害；不存在「同一单位打多个目标」（模板 maxTargets=1）。
//
// ── 落到本 owner（复用唯一原语，不另造平行系统）─────────────────────────────────────────────────────────
//   · 入口 = `RuleCore.FireTriggerAt(keyword="codex")` → `FireTriggerDeferred(structuredPilotOwned:true)` → `ExecuteStructuredPilotKeyword` 最前问本族。
//     自动 Codex（RuleCore.CheckCodex）与强行触发（TriggerKeywordOf / EnqueueGrantedTrigger(ca410)）都汇到同一个关键词入口；不改它们。
//   · 外层目标 = 既有 B115 `ResolveEnchantmentTargets(ctx, owner, carrier=UM82, chosen, ta=10, card=UM82, runtimeRow)`：
//     同一 `AllUnitsBothSides` 超集 + `TargetCriteriaEval.Matches`（36 格 + cond/ex）+ maxTargets 随机裁剪；本行外层 maxTargets0 不裁。
//   · 模板本体 = 与 T9 完全相同的唯一执行器：临时 `ActiveEnchantment{Card=模板, Effect=null}`（不写目标 ActiveEnchantments、不建附魔账）
//     喂 `RunEnchantmentLogicRows(ctx, transient, carrier:T, owner, slot(T), triggerNumber:0, "ThisCardPlayed", actingCard:T, targetCard:null)`；
//     ca10 由既有 B115 `RunDoDamageRowOfEnchantment` 执行：同一 ResolveEnchantmentTargets（模板 36 格 + cond220/ex1 + maxTargets1 随机）、
//     opt90/type5 逐目标 `ctx.GetRandomInt(lo,hi+1)`、`Hurt(actingCard: carrier=T, deathType: DeathTypeOfSource(ctx, dmg.Type=5), kind: DamageKind.Spell)`。
//     本文件**不复制**伤害/掷骰/目标筛选规则，只做：认领路由、整副形状闸、模板 token/canon 闸、外层循环与计数。
//   · 模板运行时行：enchantment_templates.json 的 ca10 行 ta=10；运行时 `MapEnchantmentTriggerAbilityIndices` 落 `Ta=10`、`AttachEnchantmentLogicPayload` 落 damage{1,2,5,90} 与 criteria/cond{220,ex1}。本文件在运行期再核一遍。
//   · 死因/伤害种类：与 T9 GOF41 模板（同 damage{1,2,5,90}、同 cond220）共用同一个 B115 原语；伤害走 `Hurt(... damageType:5 → DeathTypeOfSource(ctx,5) = Unknown(0)，kind: Spell)`。
//     ⚠️ 原版 GetDeathType 在 ResolveMultiDamage 里对「单位能力/模板触发」的完整死因映射本轮**未单独重证**；如实沿用既有原语，不宣称动态对拍。
//
// ── 与既有文件/旧路的边界 ─────────────────────────────────────────────────────────────────────────
//   · 不改 T9 `StructuredAbility_TriggerEffectInCard.cs` 的白名单（ASH43/ASH46/GOF41）/断言；本卡是单位 trigger145，不是战术 trigger0，T9 的 TryGetStructuredTickPlan 本来也不会认它。
//   · 不改其它 keyword owner 的表/计数；本表只此 1 行，逐行白名单，不按卡名/前缀通配。
//   · 旧正文路：`EffectText.TryEachUnitDeal` ② 以卡面文字解析出 `eachunitdeal`，`EffectResolver.DoEachUnitDeal` 做近似结算（逐单位掷 [Amount,AmountMax]、池一次解算后按存活剔除、无 truth cond220/exclude 语义）。
//     本 owner 命中时 FireTriggerDeferred 只走结构化、旧 ResolveOps 不跑；形状/模板/运行时任一漂移 ⇒ HandlesKeyword=false ⇒ 整条回落旧路（⛔ 不半执行）。
//   · 仅关键词路；`FireTriggerByNumberWithSink` 的数值路现读只发 60/185/187/210/410，产品代码从不以 145 调它，故不动 EffectResolver.cs。
//   · 不改 truth / 模板 / 引擎数据；不伪造 PersistentEffects / 旧日志串。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const int Codex145TriggerNumber = 145;
        internal const int Codex145CaTriggerEffectInCard = 260;

        sealed class StructuredCodex145Row
        {
            public string CardId, Name;
            public int Cost, CardType;
            public string TriggerKeyword;
            public int TriggerNumber, Ca;
            public long TemplatePathId;
            public string TemplateId, TemplateName;
            public string AbilityCanon, LogicCanon;
            public string TemplateAbilityCanon, TemplateLogicCanon;
            public int TemplateCardType, TemplateTa, TemplateMinDamage, TemplateMaxDamage, TemplateDamageType, TemplateValueOptions;
            public int TemplateCondition, TemplateExclude, TemplateMaxTargets, TemplateSelectMethod;
        }

        sealed class StructuredCodex145Plan
        {
            public StructuredCodex145Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public CardDef.TriggerAbilityIndexSpec[] RuntimeRows;
            public string CardId;
        }

        /// <summary>Edit-only readout for DATA assertions (never participates in gameplay decisions).</summary>
        public sealed class Codex145Snapshot
        {
            public string CardId, Name, TriggerKeyword, TemplateId, TemplateName, AbilityCanon, LogicCanon, TemplateAbilityCanon, TemplateLogicCanon;
            public int Cost, CardType, TriggerNumber, Ca, RowCount, TemplateCardType, TemplateTa, TemplateMaxTargets, TemplateSelectMethod;
            public int TemplateMinDamage, TemplateMaxDamage, TemplateDamageType, TemplateValueOptions, TemplateCondition, TemplateExclude;
            public long TemplatePathId;
        }

        // 真值快照：cards_truth.json（wf_rulecard verify 指纹 md5 2e1f9bb681231077120474fcf98f5ab7）live 实读经 GtCanonAbility/GtCanonLogic 同算法映出（tools/canon_emu.py 曾以 T9 三张卡的快照串校准逐字一致）。
        // 模板 token/pathid 对：cards_raw.json path_id → uniqueId；模板 truth = cards_truth.json[id=d4ef…].abilities[0]；模板表 = enchantment_templates.json[id=d4ef…]。
        static readonly StructuredCodex145Row[] _structuredCodex145Rows =
        {
            new StructuredCodex145Row
            {
                CardId = "UM82", Name = "Sergeant Gadriel", Cost = 7, CardType = 0,
                TriggerKeyword = "codex", TriggerNumber = 145, Ca = 260,
                TemplatePathId = -4255833173094542867L,
                TemplateId = "d4ef67e300a56834f9cef7715118362f",
                TemplateName = "Sergeant Gadriel",
                AbilityCanon = "trigger=145",
                LogicCanon = "buff=enchantment=m_PathID=-4255833173094542867;chosenAbility=260;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;includeSelf=1;targetsAffected=10",
                TemplateAbilityCanon = null,
                TemplateLogicCanon = "chosenAbility=10;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
                TemplateCardType = 0,
                TemplateTa = 10,
                TemplateMinDamage = 1, TemplateMaxDamage = 2, TemplateDamageType = 5, TemplateValueOptions = 90,
                TemplateCondition = 220, TemplateExclude = 1, TemplateMaxTargets = 1, TemplateSelectMethod = 0,
            },
        };

        internal static int _b480Codex145Executions;
        internal static int _b480Codex145TemplateTriggers;
        /// <summary>诊断读数：本 owner 真正认领并跑完「触发 → 外层 ca260」的次数（只增；Reset 仅供断言）。</summary>
        public static int StructuredCodex145ExecutionsForTest { get { return _b480Codex145Executions; } }
        /// <summary>诊断读数：本 owner 对外层每个己方目标发起的模板 trigger0 执行次数（= 原版 ca260 逐个目标 TriggerOtherCardAbility 的调用数）。</summary>
        public static int StructuredCodex145TemplateTriggersForTest { get { return _b480Codex145TemplateTriggers; } }
        public static void ResetStructuredCodex145ForTest() { _b480Codex145Executions = 0; _b480Codex145TemplateTriggers = 0; }

        static readonly HashSet<string> _b480Codex145DriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredCodex145Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_b480Codex145DriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B480-CODEX145] 白名单卡「" + cardId + "」的形状与审计快照不符（" + why + "）⇒ 本卡整条回落旧路（⛔ 不半执行）。");
        }

        static bool Codex145KeywordMatches(string keyword)
        {
            return string.Equals(keyword, KeywordTable.Codex, StringComparison.OrdinalIgnoreCase);
        }

        static StructuredCodex145Row FindStructuredCodex145Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredCodex145Rows.Length; i++)
                if (string.Equals(_structuredCodex145Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredCodex145Rows[i];
            return null;
        }

        /// <summary>严格形状闸：白名单 id + 运行时 CardDef（名/费/卡种 unit） + live truth 整副 ability/logic canonical == 快照 + 显式字段复核 + 运行时 trigger145 行/36 格一致。
        /// 任一不符 ⇒ false ⇒ 整条回落旧正文链。不看 chosen、不读局面、不触计数。</summary>
        static bool TryGetStructuredCodex145Plan(CardDef card, out StructuredCodex145Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredCodex145Row(card.Id);
            if (w == null) return false;
            if (card.CardType != w.CardType || !card.IsUnit || card.Cost != w.Cost || !string.Equals(card.Name, w.Name, StringComparison.Ordinal))
            { NoteStructuredCodex145Drift(card.Id, "运行时卡面字段漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " cost=" + card.Cost + " name=" + (card.Name ?? "null")); return false; }
            var tc = CardAbilitiesTruth.Find(w.CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredCodex145Drift(card.Id, "truth 缺卡或 abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null || ab.trigger != w.TriggerNumber || ab.logic == null || ab.logic.Length != 1)
            { NoteStructuredCodex145Drift(card.Id, "truth ability[0] 不是唯一 trigger145 / logic 行数≠1"); return false; }
            string gc = GtCanonAbility(ab);
            if (!string.Equals(gc, w.AbilityCanon, StringComparison.Ordinal))
            { NoteStructuredCodex145Drift(card.Id, "ability 级规范快照漂移 live=[" + (gc ?? "null") + "]"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredCodex145Drift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != w.Ca) { NoteStructuredCodex145Drift(card.Id, "logic[0].chosenAbility≠" + w.Ca); return false; }
            string lc = GtCanonLogic(lg);
            if (!string.Equals(lc, w.LogicCanon, StringComparison.Ordinal))
            { NoteStructuredCodex145Drift(card.Id, "logic[0] 规范快照漂移 live=[" + (lc ?? "null") + "]"); return false; }

            // 显式语义复核（即便 canonical 实现将来被改坏，下面也会把非本族形状挡掉）
            if (ab.trigger != 145 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) { NoteStructuredCodex145Drift(card.Id, "ability 级头字段非默认"); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredCodex145Drift(card.Id, "ability 级 criteria 非空（本行 truth 全缺省）"); return false; }
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) { NoteStructuredCodex145Drift(card.Id, "pa/fm/chance/checkIfCasterInPlay 非本行默认"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredCodex145Drift(card.Id, "multiplier 非空（外层轮数不再恒 1）"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredCodex145Drift(card.Id, "ca260 外层行夹带 damage/heal/handBuff/manaBuff/summon（非本族形状）"); return false; }
            var cr = lg.targetCriteria;
            if (cr == null || cr.targetsAffected != 10 || cr.friendlyUnits != 1 || cr.enemyUnits != 0 || cr.includeHero != 1 || cr.includeMinions != 1 || cr.includeSelf != 1
                || cr.maxTargets != 0 || cr.targetSelectMethod != 0 || cr.excludeNotSelf != 0 || cr.includeRemnants != 0 || cr.conditionsFilter != 0 || cr.excludeCondition != 0
                || (cr.filterSpecificCards != null && cr.filterSpecificCards.Length > 0) || (cr.excludeEnchantments != null && cr.excludeEnchantments.Length > 0) || cr.selectFromChooseResolution != 0)
            { NoteStructuredCodex145Drift(card.Id, "外层 targetCriteria 不是 ta10 friendly{hero,minions,self} 全取"); return false; }
            var b = lg.buff;
            if (b == null || b.buffType != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.permanentBuff != 0 || b.doNotStack != 0
                || b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0
                || b.trait != 0 || b.traitValue != 0 || b.newRace != 0 || b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0
                || b.costChange != 0 || b.randomValueChange != 0 || b.triggerEnchantAnim != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0
                || !string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText))
            { NoteStructuredCodex145Drift(card.Id, "buff 不是纯 buffType0 + enchantment 引用形状"); return false; }
            if (b.enchantment == null || b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != w.TemplatePathId)
            { NoteStructuredCodex145Drift(card.Id, "buff.enchantment 不是快照 pathid"); return false; }

            var rows = card.TriggerAbilityRowsOf(w.TriggerNumber);
            if (rows == null || rows.Length != 1) { NoteStructuredCodex145Drift(card.Id, "运行时 trigger145 行数≠1"); return false; }
            var r = rows[0];
            if (r == null || r.Ab != 0 || r.Lg != 0 || r.Trigger != w.TriggerNumber || r.TriggerValue != 0 || r.Ca != w.Ca) { NoteStructuredCodex145Drift(card.Id, "运行时 trigger145 行[0] 与快照不符"); return false; }
            var set = card.AbilityTargetCriteriaAt(r.Ab, r.Lg);
            if (set == null) { NoteStructuredCodex145Drift(card.Id, "运行时缺 trigger145 logic[0] targetCriteria 36 格"); return false; }
            if (set.TargetsAffected != 10 || set.FriendlyUnits != 1 || set.EnemyUnits != 0 || set.IncludeHero != 1 || set.IncludeMinions != 1 || set.IncludeSelf != 1
                || set.MaxTargets != 0 || set.TargetSelectMethod != 0 || set.ExcludeNotSelf != 0 || set.IncludeRemnants != 0 || set.IncludeSpells != 0 || set.IncludeWhispers != 0)
            { NoteStructuredCodex145Drift(card.Id, "运行时 trigger145 logic[0] 36 格与 truth 不一致"); return false; }

            plan = new StructuredCodex145Plan { Row = w, Truth = tc, Ability = ab, Logic = lg, RuntimeRows = rows, CardId = card.Id };
            return true;
        }

        /// <summary>运行期模板本体闸：token 在第二张表查得到 + 模板 truth 的 trigger0 单 logic canonical == 快照（ability 头为空 ⇒ null）
        /// + 运行时模板行/伤害/36 格/条件载荷一致。模板卡种必须 = 0（Minion；与 T9 三张战术模板 cardType20 不同，⛔ 不照抄 20）。</summary>
        static bool TryValidateStructuredCodex145Template(BattleContext ctx, StructuredCodex145Row w, out CardDef tmpl, out string why)
        {
            tmpl = null; why = null;
            if (ctx == null || w == null) { why = "ctx/row null"; return false; }
            var tc = CardAbilitiesTruth.Find(w.TemplateId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { why = "truth 模板缺失或 abilities 不唯一"; return false; }
            var ab = tc.abilities[0];
            if (ab == null || ab.trigger != 0 || ab.logic == null || ab.logic.Length != 1) { why = "truth 模板不是 trigger0 单 logic"; return false; }
            if (!string.Equals(GtCanonAbility(ab), w.TemplateAbilityCanon, StringComparison.Ordinal)) { why = "模板 ability canonical 漂移"; return false; }
            if (!string.Equals(GtCanonLogic(ab.logic[0]), w.TemplateLogicCanon, StringComparison.Ordinal)) { why = "模板 logic canonical 漂移"; return false; }
            tmpl = ctx.FindEnchantmentTemplate(w.TemplateId);
            if (tmpl == null) { why = "ctx.FindEnchantmentTemplate 查不到 " + w.TemplateId; return false; }
            if (!string.Equals(tmpl.Id, w.TemplateId, StringComparison.Ordinal) || tmpl.CardType != w.TemplateCardType)
            { why = "运行时模板 id/cardType 漂移 id=" + (tmpl.Id ?? "null") + " cardType=" + tmpl.CardType; return false; }
            var rows = tmpl.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 1 || rows[0] == null || rows[0].Ab != 0 || rows[0].Lg != 0 || rows[0].Trigger != 0 || rows[0].Ca != 10)
            { why = "运行时模板 trigger0 行不是唯一 ab0/lg0/ca10"; return false; }
            if (rows[0].Ta != w.TemplateTa || rows[0].Fm != 0 || rows[0].Pa != 0) { why = "运行时模板行 ta/fm/pa 漂移 ta=" + rows[0].Ta + " fm=" + rows[0].Fm + " pa=" + rows[0].Pa; return false; }
            var rd = tmpl.AbilityDamageAt(0, 0);
            if (rd == null || rd.Min != w.TemplateMinDamage || rd.Max != w.TemplateMaxDamage || rd.Type != w.TemplateDamageType || rd.ValueOptions != w.TemplateValueOptions)
            { why = "运行时模板 damage 载荷与快照不符"; return false; }
            var set = tmpl.AbilityTargetCriteriaAt(0, 0);
            if (set == null) { why = "运行时模板缺 targetCriteria 36 格"; return false; }
            if (set.TargetsAffected != 10 || set.EnemyUnits != 1 || set.FriendlyUnits != 0 || set.IncludeHero != 1 || set.IncludeMinions != 1 || set.IncludeRemnants != 1
                || set.IncludeSelf != 0 || set.ExcludeNotSelf != 0 || set.MaxTargets != w.TemplateMaxTargets || set.TargetSelectMethod != w.TemplateSelectMethod)
            { why = "运行时模板 36 格与快照不符（ta/enemy/hero/minions/remnants/self/maxTargets/select）"; return false; }
            var cond = tmpl.AbilityTargetConditionAt(0, 0);
            if (cond == null || cond.Condition != w.TemplateCondition || cond.Exclude != (w.TemplateExclude != 0))
            { why = "运行时模板 conditionsFilter/excludeCondition 与快照不符"; return false; }
            return true;
        }

        /// <summary>RuleCore.FireTriggerAt 两处 OR 的运行时所有权谓词（早期闸 + structuredPilotOwned 共用）：白名单/整副形状成立且运行期模板闸通过 ⇒ true。
        /// true ⇒ 本 owner 认领该关键词，旧 ResolveOps 不得再跑；false（非本卡/非 codex/形状或模板漂移）⇒ 整条落回旧路。</summary>
        internal static bool StructuredCodex145HandlesKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (!Codex145KeywordMatches(keyword)) return false;
            StructuredCodex145Plan plan;
            if (!TryGetStructuredCodex145Plan(carrier.Card, out plan)) return false;
            CardDef tmpl; string why;
            if (!TryValidateStructuredCodex145Template(ctx, plan.Row, out tmpl, out why))
            {
                NoteStructuredCodex145Drift(plan.CardId, "template:" + why);
                return false;
            }
            return true;
        }

        /// <summary>关键词队列体内调用（StructuredAbilityPilot.ExecuteStructuredPilotKeyword 最前转来）。返回 false = 不认领（交回既有链）；
        /// true = 认领（fired = B115 执行器返回的行命中数合计；无合法外层/内层目标时为 0，仍算认领、不回退旧正文）。</summary>
        internal static bool TryExecuteStructuredCodex145Keyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (!Codex145KeywordMatches(keyword)) return false;
            StructuredCodex145Plan plan;
            if (!TryGetStructuredCodex145Plan(carrier.Card, out plan)) return false;
            CardDef tmpl; string why;
            if (!TryValidateStructuredCodex145Template(ctx, plan.Row, out tmpl, out why))
            {
                NoteStructuredCodex145Drift(plan.CardId, "template:" + why);
                return false;
            }
            var lg = plan.Logic; var row = plan.RuntimeRows[0]; var w = plan.Row;
            string by = "结构化B13·" + plan.CardId + "·codex";
            int owner = -1, selfSlot = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat;
            if (!FindUnit(ctx, carrier, out owner, out selfSlot) && carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat;
            // 认领即计数：即使随后没有合法外层目标（如出牌后己方只剩 UM82 自己之外无单位/已全灭）也代表本 owner 处理了这次 Codex 触发。
            _b480Codex145Executions++;
            if (owner < 0) { ctx.Log(by + "：找不到 carrier 的归属座位 ⇒ 本行不结算（仍归本 owner，旧正文不跑）"); return true; }

            // 外层 ca260：ta 取 truth DTO（运行时普通卡的行 Ta 不保证可读；36 格已由上面闸核过）；multiplier/fm 已钉死为默认 ⇒ 恰 1 轮。
            int ta = lg.targetCriteria.targetsAffected;
            if (ta != 10) { ctx.Log(by + "：外层 ta≠10（" + ta + "）⇒ 不结算"); return true; }
            var outer = ResolveEnchantmentTargets(ctx, owner, carrier, chosen, ta, carrier.Card, row, "triggerEffectInCard");
            if (outer == null || outer.Count == 0)
            {
                ctx.Log(by + "：ca260 外层目标池为空/判不了（ta10 friendlyUnits+hero+minions+self；owner=" + owner + "）⇒ 不触发任何模板（仍归本 owner，旧正文不跑）");
                return true;
            }

            int templates = 0, done = 0, seen = 0;
            for (int i = 0; i < outer.Count; i++)
            {
                var target = outer[i];
                if (target == null) continue;
                seen++;
                int o, slot;
                if (!FindUnit(ctx, target, out o, out slot)) { o = -1; slot = -1; }
                templates++;
                // 与 T9 同一形：临时 ActiveEnchantment（不挂载、不写目标附魔账、Effect=null 不触发“载体正文已覆盖”让路闸）。
                // 模板以 target（外层命中的己方单位：督军 / 部队 / UM82 本身）为 thisCard=actingCard；targetCard=null（原版 OnTriggerEffectInCard 实参 0）。
                var transient = new ActiveEnchantment
                {
                    Card = tmpl,
                    EnchantmentCardId = 0,
                    SpellType = tmpl.SpellType,
                    Effect = null,
                };
                done += RunEnchantmentLogicRows(ctx, transient, target, owner, slot, 0, "ThisCardPlayed", target, null);
            }
            _b480Codex145TemplateTriggers += templates;
            fired = done;
            ctx.Log(by + "：原版 trigger145 Codex 命中 · truth ca260（triggerEffectInCard）⇒ 外层 ta10 己方全单位（含督军/含自身；本次 " + outer.Count + " 个，实际逐个触发 " + templates + " 个）"
                  + "；模板 " + w.TemplateId + "「" + w.TemplateName + "」以各目标为 thisCard/actingCard 立即跑 trigger0 · ca10 doDamage{1-2,type5 Random,opt90} → 随机 1 个未将死敌人（enemyUnits+hero+minions+remnants, cond220 ex1, maxTargets1）；"
                  + "B115 既有执行器返回行命中 " + done + "；不挂附魔、旧正文 ResolveOps 不跑");
            return true;
        }

        /// <summary>Editor 只读快照（DATA 对账）：白名单每行的运行时卡/truth canon/模板 id 期望值。</summary>
        public static Codex145Snapshot[] StructuredCodex145SnapshotsForTest()
        {
            var arr = new Codex145Snapshot[_structuredCodex145Rows.Length];
            for (int i = 0; i < _structuredCodex145Rows.Length; i++)
            {
                var w = _structuredCodex145Rows[i];
                arr[i] = new Codex145Snapshot
                {
                    CardId = w.CardId, Name = w.Name, TriggerKeyword = w.TriggerKeyword, TemplateId = w.TemplateId, TemplateName = w.TemplateName,
                    AbilityCanon = w.AbilityCanon, LogicCanon = w.LogicCanon, TemplateAbilityCanon = w.TemplateAbilityCanon, TemplateLogicCanon = w.TemplateLogicCanon,
                    Cost = w.Cost, CardType = w.CardType, TriggerNumber = w.TriggerNumber, Ca = w.Ca, RowCount = 1, TemplatePathId = w.TemplatePathId,
                    TemplateCardType = w.TemplateCardType, TemplateTa = w.TemplateTa, TemplateMaxTargets = w.TemplateMaxTargets, TemplateSelectMethod = w.TemplateSelectMethod,
                    TemplateMinDamage = w.TemplateMinDamage, TemplateMaxDamage = w.TemplateMaxDamage, TemplateDamageType = w.TemplateDamageType, TemplateValueOptions = w.TemplateValueOptions,
                    TemplateCondition = w.TemplateCondition, TemplateExclude = w.TemplateExclude,
                };
            }
            return arr;
        }

        /// <summary>自检门：静态形状闸（只看运行时卡 + live truth + 自身 36 格，不看模板运行期本体、不触计数）。</summary>
        public static bool StructuredCodex145OwnsKeywordForTest(CardDef card, string keyword)
        {
            if (!Codex145KeywordMatches(keyword)) return false;
            StructuredCodex145Plan p;
            return TryGetStructuredCodex145Plan(card, out p);
        }

        /// <summary>自检门：同时验证运行期模板本体（ctx.FindEnchantmentTemplate + 模板行/36 格/cond/damage）。不触计数。</summary>
        public static bool StructuredCodex145TemplateReadyForTest(BattleContext ctx, CardDef card)
        {
            if (ctx == null || card == null || card.Id != "UM82") return false;
            StructuredCodex145Plan p; CardDef tmpl; string why;
            return TryGetStructuredCodex145Plan(card, out p) && TryValidateStructuredCodex145Template(ctx, p.Row, out tmpl, out why);
        }

        /// <summary>自检门：走一遍与生产相同的运行时所有权谓词（不触计数）。</summary>
        public static bool StructuredCodex145HandlesKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            return StructuredCodex145HandlesKeyword(ctx, carrier, keyword, chosen);
        }

        public static string StructuredCodex145TemplateIdForTest(string cardId)
        {
            var w = FindStructuredCodex145Row(cardId);
            return w != null ? w.TemplateId : null;
        }
    }
}
