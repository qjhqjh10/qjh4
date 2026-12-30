// StructuredAbility_TriggerEffectInCard.cs — 会话 479 · T9 · B13「triggerEffectInCard(ca260) 模板触发」结构化 owner（首批 3 行 / 3 卡）
//
// ── 范围（只认下面三张战术卡的整副正文；任何漂移/非本表一律整条交回旧路，⛔ 不半执行）──────────────────────
//   ASH43 Sudden Assault      tactic cost3 : trigger 0 · ability[0] 单 logic
//       lg0 ca260 targetCriteria{ta10, friendlyUnits1, includeHero1, includeMinions1} buff.enchantment -> 5286042081437557910
//   ASH46 Aerial Dominion     tactic cost4 : trigger 0 · ability[0] 两条 logic
//       lg0 ca10  damage{3,3,normal}  ta10 enemy{hero,minions,remnants} cond220(exclude1) maxTargets1
//       lg1 ca260 targetCriteria{ta10, friendlyUnits1, includeMinions1, keywordFilter10(Vehicle)} buff.enchantment -> 5836081716097262346
//   GOF41 Unbridled Carnage   tactic cost4 : trigger 0 · ability[0] 两条 logic
//       lg0 ca10  damage{1,2,Random(5),valueOptions90} ta10 enemy{hero,minions,remnants} cond220(exclude1) maxTargets1
//       lg1 ca260 targetCriteria{ta10, friendlyUnits1, includeMinions1} buff.enchantment -> 2643992678453108964
//
// ── 原版第一权威（本轮实读；G=d:/2/tools/decomp_full · I=d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp）──────
//   · ca260 = `AbilityLogic__PlayAbility.c:2534-2551`（Ghidra 0x104 支）+ `LAB_18081e1c0:2851-2877`；clean C# `AbilityLogic.cs` 的
//     `if (chosenAbility == AbilityEffect.triggerEffectInCard)` 支逐句同形：
//       ① `possibleTargets = GetTargets(logic.targetCriteria)` 收集进 list158；
//       ② 模板 raw = `logic.buffEffect.enchantment`（`buffType == choiceEnchantment(16)` 时改装 `manager.cardChosenInSelection`；
//          本文件三行 buffType 皆 0 / 无 choice 分支，故只认 PPtr 直指）；
//       ③ 重复次数 `local_178` = 外层 `multiplier` 的 GetTargets 结果数（`multiplier.targetsAffected == 0` ⇒ **1**）× furtherMultiplier(>0 时)；
//          三行 multiplier 全空、fm=0 ⇒ 恰 1 轮；
//       ④ 每轮对 list 里**每个目标**调 `CardScript.TriggerOtherCardAbility(raw)`；
//          `CardScript.cs:2185-2190` → `abilityCard.OnTriggerEffectInCard(ThisCardPlayed, bm, this, this, null)`；
//          `RawCardScript__OnTriggerEffectInCard.c:1-18` 纯转发 `TriggerAbilities(trigger=0, mgr, thisCard=目标, actingCard=目标, targetCard=null, …)`。
//     ⇒ **不是把附魔挂到目标身上**（旧 `Enchantments.AttachRowToCarrierSet` 的挂载形状是 ca30/31 那一支）；是「以目标为该模板的 thisCard/actingCard，
//        立刻跑模板 raw 的 trigger0 ability」。本文件用**临时** `ActiveEnchantment{Card=模板, Effect=null}` 喂既有唯一执行器
//        `EnchantmentExecutor_B115.RunEnchantmentLogicRows`（不写进目标的 ActiveEnchantments，不建平行附魔账、不改旧挂载钩子）。
//   · 模板（`cards_raw.json` path_id → uniqueId 实解；`enchantment_templates.json` 86 行内）：
//       5286042081437557910 → 74d2e50e16f323548a7c329ff80b788b 「Sudden Assault」 trigger0 · ca10 ·
//           damage{min0,max1,type0,opt203 ThisCardShuriken} · ta10 enemy{hero,minions,remnants} cond220 ex1 maxTargets1
//           ⇒ `TryResolveValueOption(203)` = `min + thisCard.CurrentShuriken × max`（`GetValueFromCriteria.c:320-325`；carrier=被触发的己方单位）。
//       5836081716097262346 → 2ece07942d1524d2e8856cfa94d21db1 「Aerial Dominion」 trigger0 · ca10 · damage{3,3,type0,opt0} · 同一敌群筛选。
//       2643992678453108964 → fae4ef61e87b2ee44b8e52fc705c2030 「Unbridled Carnage」 trigger0 · ca10 · damage{1,2,type5,opt90} · 同一敌群筛选。
//   · 模板 ca10 走 B115 `RunDoDamageRowOfEnchantment`：carrier=被触发目标（= 原版 thisCard=actingCard），
//     `ResolveEnchantmentTargets` 36 格筛 + maxTargets=1 random（`ctx.GetRandomInt`）→ `Hurt(actingCard: carrier, deathType: DeathTypeOfSource(type), kind: Spell)`；
//     type5+opt90 逐目标掷 [min,max]；opt203 读 carrier.KwValue("shuriken")。这几条全部由既有 B115 执行器承担，本文件**不复制**伤害/掷骰/目标筛选规则。
//   · 自己的 ca10 前段（ASH46 lg0 / GOF41 lg0）：同一 truth 行直接以战术卡为主体结算；目标池复用 B115 `ResolveEnchantmentTargets`
//     （ta10 → 双方全场 → TargetCriteriaEval.Matches 36 格 + cond220/ex1 + maxTargets=1 随机）；伤害只放行本表白名单的两种形状：
//     opt0/type0 固定 `min==max`（ASH46=3）与 opt90/type5 逐目标掷 [1,2]（GOF41）；`Hurt(actingCard:null, DeathTypeOfSource(type), Spell)`。
//     ⚠️ 旧文本路 `DoEachUnitDeal` 对 0 值单位跳过；结构化按原版对每个 friendlyUnits 目标各触发一次模板（0 值仍走一遍 ca10 → Hurt 0，
//        消耗随机目标格），总量与「按各自 Shuriken 打」一致；行为断言只钉总量/触发次数，不钉旧文本的跳过副作用。
//
// ── 与既有 owner / 热文件的边界 ──────────────────────────────────────────────────────────────────────
//   · 自有行快照 `_structuredTickRows`、自有计数、自有日志前缀「结构化B13·」/漂移告警「[B479-TEIC]」。
//   · 唯一热文件改动 = `StructuredAbility_GatedTrait.cs` 的 `RunTacticBodyOpsWithGatedTraitR2Owner`：在 R2 / GatedControlR3 未命中之后、
//     `RunTacticBodyOpsWithSpecialBuffOwner` 之前加一行询问本 owner。R1/R2/W5/W6/… 语义不变；本表三行不在其它 owner 白名单。
//   · ⛔ 不动 truth/engine/模板数据、旧 RuleEngineTest、既有断言；⛔ 不伪造 PersistentEffects / 旧正文日志串。
//   · 仅战术正文口。单位行（GOF56 trigger0 / GOF90 TurnEnd40 / UM82 Codex145 / TL19 Synapse630 / GSC71 Strike580 / GOF68 OtherCardMob645）、
//     战术 FollowUpResolution 410 行（GOF31/SW56/GOF104 ab2）、choiceEnchantment16（DA39/TL49/TL50）、以及带 multiplier 计数/多段前段的 BL49/SAU52/GOF104
//     一律**不认领**，照旧路；分诊理由见交接报告。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        const int TickCaTriggerEffectInCard = 260;

        sealed class StructuredTickRow
        {
            public string CardId, Name;
            public int Cost;
            public long TemplatePathId;
            public string TemplateId;
            public string AbilityCanon;
            public string[] LogicCanons;
            public int[] Cas;
            public string TemplateAbilityCanon, TemplateLogicCanon;
            public int TemplateMinDamage, TemplateMaxDamage, TemplateDamageType, TemplateValueOptions;
        }

        sealed class StructuredTickPlan
        {
            public StructuredTickRow Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto[] Logics;
            public CardDef.TriggerAbilityIndexSpec[] RuntimeRows;
            public string CardId;
        }

        /// <summary>Edit-only readout for DATA assertions (never participates in gameplay decisions).</summary>
        public sealed class TriggerEffectInCardSnapshot
        {
            public string CardId, Name, TemplateId, AbilityCanon, TemplateAbilityCanon, TemplateLogicCanon;
            public int Cost, RowCount;
            public long TemplatePathId;
            public string[] LogicCanons, Cas, TemplateDamage;
        }

        static StructuredTickRow TickRow(string id, string name, int cost, long pathId, string templateId,
            string abilityCanon, string[] logicCanons, int[] cas,
            string templateLogicCanon, int tMin, int tMax, int tType, int tOpt)
        {
            return new StructuredTickRow
            {
                CardId = id, Name = name, Cost = cost, TemplatePathId = pathId, TemplateId = templateId,
                AbilityCanon = abilityCanon, LogicCanons = logicCanons, Cas = cas,
                TemplateAbilityCanon = null, TemplateLogicCanon = templateLogicCanon,
                TemplateMinDamage = tMin, TemplateMaxDamage = tMax, TemplateDamageType = tType, TemplateValueOptions = tOpt,
            };
        }

        // 真值快照现读：cards_truth.json sha1 280ec672a5f9c73890d97d660a9775ce65ee6c53；canon 串 = GtCanonAbility / GtCanonLogic 同算法（零值省略）。
        // 模板 token/pathid 对：cards_raw.json path_id → uniqueId；模板 truth ability/logic 与 enchantment_templates.json 同源。
        static readonly StructuredTickRow[] _structuredTickRows =
        {
            TickRow("ASH43", "Sudden Assault", 3, 5286042081437557910L, "74d2e50e16f323548a7c329ff80b788b",
                null,
                new[] { "buff=enchantment=m_PathID=5286042081437557910;chosenAbility=260;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10" },
                new[] { 260 },
                "chosenAbility=10;damage=maxDamage=1;valueOptions=203;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
                0, 1, 0, 203),
            TickRow("ASH46", "Aerial Dominion", 4, 5836081716097262346L, "2ece07942d1524d2e8856cfa94d21db1",
                null,
                new[]
                {
                    "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
                    "buff=enchantment=m_PathID=5836081716097262346;chosenAbility=260;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=10",
                },
                new[] { 10, 260 },
                "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
                3, 3, 0, 0),
            TickRow("GOF41", "Unbridled Carnage", 4, 2643992678453108964L, "fae4ef61e87b2ee44b8e52fc705c2030",
                null,
                new[]
                {
                    "chosenAbility=10;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
                    "buff=enchantment=m_PathID=2643992678453108964;chosenAbility=260;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10",
                },
                new[] { 10, 260 },
                "chosenAbility=10;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10",
                1, 2, 5, 90),
        };

        internal static int _b479TickExecutions;
        internal static int _b479TickTemplateTriggers;
        /// <summary>诊断读数：本 owner 真正认领并跑完的战术次数（只增；Reset 仅供断言）。</summary>
        public static int StructuredTriggerEffectInCardExecutionsForTest { get { return _b479TickExecutions; } }
        /// <summary>诊断读数：本 owner 对模板 raw 发起的 `TriggerOtherCardAbility` 次数（= ca260 逐个目标的调用数）。</summary>
        public static int StructuredTriggerEffectInCardTemplateTriggersForTest { get { return _b479TickTemplateTriggers; } }
        public static void ResetStructuredTriggerEffectInCardForTest() { _b479TickExecutions = 0; _b479TickTemplateTriggers = 0; }

        static readonly HashSet<string> _b479TickDriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredTickDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_b479TickDriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B479-TEIC] 白名单卡「" + cardId + "」的形状与审计快照不符（" + why + "）⇒ 本卡整条回落旧路（⛔ 不半执行）。");
        }

        static StructuredTickRow FindStructuredTickRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredTickRows.Length; i++)
                if (string.Equals(_structuredTickRows[i].CardId, id, StringComparison.Ordinal)) return _structuredTickRows[i];
            return null;
        }

        /// <summary>严格形状闸：白名单 id + 运行时 CardDef（名/费/卡种 tactic）+ live truth 整行 canonical == 快照 + 运行时行索引一致 + ca10 载荷一致。
        /// 任一不符 ⇒ false ⇒ 整条回落既有正文链。不看 chosen。</summary>
        static bool TryGetStructuredTickPlan(CardDef card, out StructuredTickPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredTickRow(card.Id);
            if (w == null) return false;
            if (card.CardType != 20 || card.IsUnit || card.Cost != w.Cost || !string.Equals(card.Name, w.Name, StringComparison.Ordinal))
            { NoteStructuredTickDrift(card.Id, "运行时卡面字段漂移 cardType=" + card.CardType + " cost=" + card.Cost + " name=" + (card.Name ?? "null")); return false; }
            var tc = CardAbilitiesTruth.Find(w.CardId);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredTickDrift(card.Id, "truth 缺卡或 abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null || ab.trigger != 0 || ab.logic == null || ab.logic.Length != w.Cas.Length)
            { NoteStructuredTickDrift(card.Id, "truth ability[0] 不是 trigger0 / logic 行数与快照不符"); return false; }
            string gc = GtCanonAbility(ab);
            if (!string.Equals(gc, w.AbilityCanon, StringComparison.Ordinal))
            { NoteStructuredTickDrift(card.Id, "ability 级规范快照漂移 live=[" + (gc ?? "null") + "]"); return false; }
            for (int i = 0; i < w.Cas.Length; i++)
            {
                var lg = ab.logic[i];
                if (lg == null) { NoteStructuredTickDrift(card.Id, "logic[" + i + "] 空"); return false; }
                if (lg.chosenAbility != w.Cas[i]) { NoteStructuredTickDrift(card.Id, "logic[" + i + "].chosenAbility≠" + w.Cas[i]); return false; }
                string lc = GtCanonLogic(lg);
                if (!string.Equals(lc, w.LogicCanons[i], StringComparison.Ordinal))
                { NoteStructuredTickDrift(card.Id, "logic[" + i + "] 规范快照漂移 live=[" + (lc ?? "null") + "]"); return false; }
            }
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != w.Cas.Length) { NoteStructuredTickDrift(card.Id, "运行时 trigger0 行数≠" + w.Cas.Length); return false; }
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null || r.Ab != 0 || r.Lg != i || r.Trigger != 0 || r.Ca != w.Cas[i])
                { NoteStructuredTickDrift(card.Id, "运行时行[" + i + "] 与快照不符"); return false; }
            }
            for (int i = 0; i < w.Cas.Length; i++)
            {
                var lg = ab.logic[i];
                var r = rows[i];
                if (card.AbilityTargetCriteriaAt(r.Ab, r.Lg) == null) { NoteStructuredTickDrift(card.Id, "运行时缺 logic[" + i + "] targetCriteria 36 格"); return false; }
                if (w.Cas[i] != 10) continue;
                var rd = card.AbilityDamageAt(r.Ab, r.Lg);
                if (rd == null || lg.damage == null) { NoteStructuredTickDrift(card.Id, "运行时/truth 缺 logic[" + i + "] damage 载荷"); return false; }
                if (rd.Min != lg.damage.minDamage || rd.Max != lg.damage.maxDamage || rd.Type != lg.damage.damageType || rd.ValueOptions != lg.damage.valueOptions)
                { NoteStructuredTickDrift(card.Id, "运行时 damage 载荷≠truth logic[" + i + "]"); return false; }
                bool fixedAllowed = rd.ValueOptions == 0 && rd.Type == 0 && rd.Min == rd.Max && rd.Min > 0;
                bool rollAllowed = rd.ValueOptions == 90 && rd.Type == 5 && rd.Min >= 1 && rd.Max >= rd.Min;
                if (!fixedAllowed && !rollAllowed) { NoteStructuredTickDrift(card.Id, "ca10 自身伤害形状不在本 owner 两种白名单形状内"); return false; }
            }
            plan = new StructuredTickPlan { Row = w, Truth = tc, Ability = ab, Logics = ab.logic, RuntimeRows = rows, CardId = card.Id };
            return true;
        }

        /// <summary>运行期模板本体闸：token 在第二张表查得到 + 模板 truth 的 trigger0 单 logic canonical == 快照 + 运行时模板行/伤害载荷一致。</summary>
        static bool TryValidateStructuredTickTemplate(BattleContext ctx, StructuredTickRow w, out CardDef tmpl, out string why)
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
            if (!string.Equals(tmpl.Id, w.TemplateId, StringComparison.Ordinal) || tmpl.CardType != 20) { why = "运行时模板 id/cardType 漂移 id=" + (tmpl.Id ?? "null") + " cardType=" + tmpl.CardType; return false; }
            var rows = tmpl.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 1 || rows[0] == null || rows[0].Ab != 0 || rows[0].Lg != 0 || rows[0].Trigger != 0 || rows[0].Ca != 10)
            { why = "运行时模板 trigger0 行不是唯一 ab0/lg0/ca10"; return false; }
            var rd = tmpl.AbilityDamageAt(0, 0);
            if (rd == null || rd.Min != w.TemplateMinDamage || rd.Max != w.TemplateMaxDamage || rd.Type != w.TemplateDamageType || rd.ValueOptions != w.TemplateValueOptions)
            { why = "运行时模板 damage 载荷与快照不符"; return false; }
            if (tmpl.AbilityTargetCriteriaAt(0, 0) == null) { why = "运行时模板缺 targetCriteria 36 格"; return false; }
            return true;
        }

        /// <summary>战术正文分叉（由 StructuredAbility_GatedTrait.RunTacticBodyOpsWithGatedTraitR2Owner 在 R2/GatedControlR3 未命中后询问）。
        /// 命中本表且形状全过 ⇒ 结构化跑完整张战术正文并返回 true（旧 ResolveOps 不再跑）。否则 false 原样下落。</summary>
        internal static bool TryExecuteStructuredTriggerEffectInCardTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;   // 同 W2/R2：突触复读仍归旧正文链
            StructuredTickPlan plan;
            if (!TryGetStructuredTickPlan(card, out plan)) return false;
            CardDef tmpl; string why;
            if (!TryValidateStructuredTickTemplate(ctx, plan.Row, out tmpl, out why))
            {
                NoteStructuredTickDrift(card.Id, "template:" + why);
                return false;
            }
            string by = "结构化B13·" + plan.CardId + "·triggerEffectInCard";
            int hits = 0, targetsSeen = 0, templates = 0;
            for (int i = 0; i < plan.Logics.Length; i++)
            {
                var lg = plan.Logics[i];
                var row = plan.RuntimeRows[i];
                if (row.Ca == 10)
                {
                    hits += TickRunOwnTacticDamageRow(ctx, owner, card, row, lg, by);
                }
                else if (row.Ca == TickCaTriggerEffectInCard)
                {
                    hits += TickRunTriggerEffectInCardRow(ctx, owner, card, row, lg, tmpl, by, ref targetsSeen, ref templates);
                }
            }
            _b479TickExecutions++;
            _b479TickTemplateTriggers += templates;
            ctx.Log(by + "：整副正文按 truth 结构化结算（" + plan.CardId + " · " + plan.Row.Name + " · " + plan.Logics.Length + " 条 logic；ca260 模板 "
                  + plan.Row.TemplateId + " ⇒ 逐目标触发 " + templates + " 次 / 命中 " + targetsSeen + " 目标；合计结算 " + hits + " 行/目标；旧正文不跑）");
            return true;
        }

        /// <summary>本卡自己的 ca10 前段（仅 ASH46 lg0 / GOF41 lg0）：目标池复用 B115 `ResolveEnchantmentTargets`（36 格筛 + cond/ex + maxTargets 随机），
        /// 伤害口 = `Hurt`；固定 opt0/type0（min==max）或逐目标掷 opt90/type5 [min,max]。</summary>
        static int TickRunOwnTacticDamageRow(BattleContext ctx, int owner, CardDef card, CardDef.TriggerAbilityIndexSpec row,
                                             CardAbilitiesTruth.LogicDto lg, string by)
        {
            var dmg = lg != null ? lg.damage : null;
            if (dmg == null) return 0;
            // ⚠️ 常规卡表的 `triggerAbilityIndices` 行不带 Ta（MapTriggerAbilityIndices 只填 Ab/Lg/Trigger/TriggerValue/Ca/Pa ⇒ 运行时 row.Ta 恒 -1）；
            //    ta 取 truth DTO 的 targetCriteria.targetsAffected（=10；canon 已钉）。
            int ta = lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1;
            if (ta != 10) return 0;
            var targets = ResolveEnchantmentTargets(ctx, owner, null, null, ta, card, row, "doDamage");
            if (targets == null || targets.Count == 0) return 0;
            bool rollPerTarget = dmg.valueOptions == 90 && dmg.damageType == 5;
            int amount = dmg.minDamage;
            int hits = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var t = targets[i];
                if (t == null || !t.IsAlive) continue;
                int v = amount;
                if (rollPerTarget)
                {
                    int lo = dmg.minDamage, hi = dmg.maxDamage;
                    if (hi < lo) hi = lo;
                    v = (hi > lo) ? ctx.GetRandomInt(lo, hi + 1) : lo;
                }
                Hurt(ctx, t, v, by + "·战术伤害", actingCard: null,
                     deathType: DeathTypeOfSource(ctx, dmg.damageType), kind: DamageKind.Spell);
                hits++;
            }
            ctx.Log(by + "：chosenAbility 10（doDamage · 本卡前段）⇒ 对 " + hits + "/" + targets.Count + " 张各 " + amount + " 点"
                  + (rollPerTarget ? "（90 档逐目标掷 [" + dmg.minDamage + "," + dmg.maxDamage + "]）" : "") + "；伤害口 = RuleCore.Hurt");
            return hits;
        }

        /// <summary>ca260 本体：外层目标 = `GetTargets(logic.targetCriteria)`（B115 同一 36 格解析器）；每轮对每个目标调用一次模板 trigger0 能力。
        /// 模板以**临时** ActiveEnchantment（不挂载）喂 B115 唯一执行器；carrier = actingCard = 被触发的那个目标，targetCard = null。</summary>
        static int TickRunTriggerEffectInCardRow(BattleContext ctx, int owner, CardDef card, CardDef.TriggerAbilityIndexSpec row,
                                                 CardAbilitiesTruth.LogicDto lg, CardDef tmpl, string by,
                                                 ref int targetsSeen, ref int templates)
        {
            if (lg == null || lg.targetCriteria == null) return 0;
            // ⚠️ 同 TickRunOwnTacticDamageRow：常规卡运行时 row.Ta 恒 -1 ⇒ ta 取 truth DTO 的 targetCriteria.targetsAffected（=10）。
            int ta = lg.targetCriteria.targetsAffected;
            if (ta != 10) return 0;
            var targets = ResolveEnchantmentTargets(ctx, owner, null, null, ta, card, row, "triggerEffectInCard");
            if (targets == null || targets.Count == 0) return 0;
            int repeat = 1;
            if (lg.furtherMultiplier > 1) repeat = lg.furtherMultiplier;   // 本表 fm=0；原版 fm>0 乘在 multiplier 目标数上（multiplier 空 ⇒ 基数 1）
            int done = 0;
            for (int r = 0; r < repeat; r++)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    var target = targets[i];
                    if (target == null) continue;
                    int o, slot;
                    if (!FindUnit(ctx, target, out o, out slot)) slot = -1;
                    templates++;
                    if (r == 0) targetsSeen++;
                    var transient = new ActiveEnchantment
                    {
                        Card = tmpl,
                        EnchantmentCardId = 0,
                        SpellType = tmpl.SpellType,
                        Effect = null,
                    };
                    done += RunEnchantmentLogicRows(ctx, transient, target, owner, slot, 0, "ThisCardPlayed", target, null);
                }
            }
            return done;
        }

        /// <summary>Editor 只读快照（DATA 对账）：白名单每行的运行时卡/truth canon/模板 id 期望值。</summary>
        public static TriggerEffectInCardSnapshot[] StructuredTriggerEffectInCardSnapshotsForTest()
        {
            var arr = new TriggerEffectInCardSnapshot[_structuredTickRows.Length];
            for (int i = 0; i < _structuredTickRows.Length; i++)
            {
                var w = _structuredTickRows[i];
                arr[i] = new TriggerEffectInCardSnapshot
                {
                    CardId = w.CardId, Name = w.Name, Cost = w.Cost, TemplateId = w.TemplateId, TemplatePathId = w.TemplatePathId,
                    AbilityCanon = w.AbilityCanon, TemplateAbilityCanon = w.TemplateAbilityCanon, TemplateLogicCanon = w.TemplateLogicCanon,
                    RowCount = w.Cas.Length, LogicCanons = (string[])w.LogicCanons.Clone(),
                    Cas = Array.ConvertAll(w.Cas, x => x.ToString()), TemplateDamage = new[] { w.TemplateMinDamage.ToString(), w.TemplateMaxDamage.ToString(), w.TemplateDamageType.ToString(), w.TemplateValueOptions.ToString() },
                };
            }
            return arr;
        }

        /// <summary>自检门：静态形状闸（不看模板运行期本体、不触计数）。</summary>
        public static bool StructuredTriggerEffectInCardOwnsTacticForTest(CardDef card)
        {
            StructuredTickPlan p;
            return TryGetStructuredTickPlan(card, out p);
        }

        /// <summary>自检门：同时验证运行期模板本体（ctx.FindEnchantmentTemplate + 模板行/伤害载荷）。</summary>
        public static bool StructuredTriggerEffectInCardTemplateReadyForTest(BattleContext ctx, CardDef card)
        {
            StructuredTickPlan p; CardDef tmpl; string why;
            return TryGetStructuredTickPlan(card, out p) && TryValidateStructuredTickTemplate(ctx, p.Row, out tmpl, out why);
        }

        public static string StructuredTriggerEffectInCardTemplateIdForTest(string cardId)
        {
            var w = FindStructuredTickRow(cardId);
            return w != null ? w.TemplateId : null;
        }

        /// <summary>自检门：直接调同一执行体（参数 chosen=null；不计入生产 wrapper 之外的新入口）。</summary>
        public static bool StructuredTriggerEffectInCardTacticBodyProbeForTest(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            return TryExecuteStructuredTriggerEffectInCardTactic(ctx, owner, card, chosen);
        }
    }
}
