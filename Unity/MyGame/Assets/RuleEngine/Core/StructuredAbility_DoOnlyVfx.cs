// StructuredAbility_DoOnlyVfx.cs — 会话 473 · B14「仅表现/空效果 ca3 doOnlyVfx」核销（10 行 / 10 卡）
//
// ── 结论（静态第一权威；写这文件时只读反编译/truth，未跑 Unity/Player）────────────────────────────
//   cards_truth.json 的 normal abilities 里 chosenAbility==3（AbilityEffect.doOnlyVfx = 3，见 d:/2/tools/il2cpp_out/dump.cs:20650）
//   共 10 行 / 10 卡；enchantment_templates.json / choice_option_cards.json / activeAbility / alternativeAbility 里 0 行。
//   原版语义 = 「只播表现 + 写一行调试日志，然后返回；不改任何规则状态」：
//     · d:/2/tools/decomp_full/AbilityLogic__PlayAbility.c:286 `iVar8 = *(int *)(param_1 + 0x10);`（chosenAbility，+0x10）
//     · 同文件 :1439 起 `if (iVar8 == 0) { drawCard… } else { … }`；:1456-1458
//         `if (iVar8 == 3) { CustomDebug__Log(DAT_1842ace18, 0); return; }`
//       ⇒ ca3 分支只写日志就 return；后面的 switch（damage/heal/buff/summon/create/destroy/…）一条都到不了。
//     · 到该分支之前只做了两件不写规则状态的事：
//         ① :273 `AbilityLogic__PlayAnim(param_1, param_2, param_3, targets, 0)`（:271 PlayAnim 调用门 ≠0x32/0x145/0xc）
//            —— 只读动画片段并 `BattleManager__AddCardAnim`（见 AbilityLogic__PlayAnim.c 全文：无 Set/Add/Remove 棋盘/手牌/资源），
//            对应表现数据是 cards_engine.json 的 animTimes；
//         ② GetTargets（:276 目标表 / :188 multiplier 表）—— 只选目标；不伤害、不改攻防、不召唤。
//     · 调用方 RawCardScript__TriggerAbility.c:82-104 与 RawCardScript__ResolveAbilities.c:15-45 都只是逐条 logic 调
//       PlayAbility，对 ca3 没有额外特判（只有对 trigger 值 20/240/600 的入队前处理，不是 chosenAbility）。
//   ⇒ 本批 10 行都是规则的 no-op。6 行在 truth 里还带着 damage/buff/summon/targetCriteria 载荷（见下表），
//     原版 ca3 分支根本读不到它们 ⇒ 是死载荷：⛔ 不得当伤害/加护甲/增益/召唤/加攻执行。
//
// ── D4 引擎现状与本次改动 ───────────────────────────────────────────────────────────────────────
//   · 旧正文路（tactic = EffectText.Parse(desc) → ResolveOps；unit = 文本/关键词触发）：不读 truth 的 ca3 行。
//     Improvised Barricade 的 desc「Does nothing」还有 EffectText 专有原子（EffectText.cs:8948-8956）。⇒ 旧路没有把 ca3 载荷当规则执行。
//   · 但 `EffectResolver.FireTriggerRowsByChosenAbility`（正文 op 为空时按 chosenAbility 兜底）原先把 ca3 归 BodyOp
//     ⇒ 落进 `NoteTriggerRowKindGap`，警告「原版这一刻会执行它的效果，我们这一版没有它的非正文执行器 ⇒ 本行不结算」。
//     这是对 ca3 的错判（原版本就不执行任何规则效果）。本批只做分类纠正，不造第二套效果器：
//       ① `TriggerRowKind` 末尾增 `VfxOnly = 4`；`TriggerRowKindOf(3)` → VfxOnly（其余 ca 逐字不变）；
//       ② `FireTriggerRowsByChosenAbility` 的 VfxOnly 支 → `RunStructuredDoOnlyVfxRow`：
//            - 卡/行在严格白名单且 truth 形状成立 ⇒ 记一次结构化计数、不出声、返回 0（fired 不加，= 原版规则层零动作）；
//            - 形状漂移 / 不在表 ⇒ 回落旧行为（`NoteTriggerRowKindGap` 出声，不结算）。
//   · ⛔ 不是效果器：本文件不掷骰、不伤害、不加 buff、不召唤、不抽牌、不写 BattleContext。
//
// ── 白名单（10 行 = truth 全量 ca3；row_uid；卡种/可见/trigger/ab/lg；载荷；animTimes 线索仅备注）──────────────
//   334a32d196d46ed4387bf3740cce069b  Improvised Barricade   tactic 隐藏 trig 0  ab0/lg0  bare（only row）｜animTimes tg0 GSC_Warlord Sabotage
//   68909cf02f472734ea391665e0d28e15  Jammed Communications  tactic 隐藏 trig 0  ab1/lg0  bare｜ab0 trig10 ca10 属别批｜tg0 GSC_Warlord Sabotage
//   7c666a04c1b9e8b4e9a96247e9fe115a  Cult Propaganda        tactic 隐藏 trig 0  ab1/lg0  bare｜ab0 trig40 ca100 属别批｜tg0 GSC_Warlord Sabotage
//   GOF90                             Wurrboy                unit   可见 trig 40 ab1/lg0  targetCriteria{enemyUnits,includeHero/Minions/Remnants=1,conditionsFilter220,excludeCondition1,maxTargets1}+damage{1-2,type5,vo90}+buff{trait40,buffType3}（死载荷）｜同 ability lg1 ca260 属别批
//   SAU46                             Spyder Nest            tactic 可见 trig 0  ab0/lg2  summon{unitsToSummon[SAU1],summonAllTargets1}（死载荷）｜lg0/lg1 ca70 属别批｜tg0 Wait_1s @o=0.2.0
//   SAU47                             Curse of the Phaeron   tactic 可见 trig 0  ab0/lg1  targetCriteria{enemyUnits1,includeMinions1}+buff{buffType3,trait480,meleeAttackChange2}（死载荷）｜lg0 ca30 属别批｜tg0 Wait_1,5s @o=0.1.0
//   SAU55                             Immortal Pride         tactic 可见 trig 0  ab0/lg1  targetCriteria{ta113,friendlyUnits1,includeMinions1}+buff{buffType1,armourChange1}（死载荷）｜lg0 ca30 / lg2 ca50 属别批｜tg0 Sau_ImmortalPride@o=0.0.1
//   SW49                              Fenrisian Blizzard     tactic 可见 trig 0  ab0/lg0  targetCriteria{ta10,includeHero1}（死载荷）｜同卡 ab0/lg1 与 ab1 各行属别批
//   a7bb23355a30d344e9d2decf976d91e1  Poisoned Supplies      tactic 隐藏 trig 0  ab1/lg0  bare｜ab0 trig40 ca10 属别批｜tg0 GSC_Warlord Sabotage
//   cbabeb234380634479feab1a1b4c733a  Master Chronomancer    tactic 隐藏 trig 0  ab0/lg1  targetCriteria{ta65,friendlyUnits,includeMinions,includeSpells,maxTargets1,selectFromChooseResolution1}+damage{1,type0,vo0}+buff{buffType1,meleeAttackChange1,untilPlayerTurnStart1}（死载荷）｜lg0 ca420 属别批
//
// ── 纳入条件（缺一不纳；以后 truth 真值漂移就回落旧路，⛔ 不猜）──────────────────────────────────────
//   卡/行在表；CardAbilitiesTruth：abilities 数 = 表、ability[ab].trigger = 表、logic 数 = 表、logic[lg].chosenAbility == 3、
//   logic[lg] 的 playersAffected / furtherMultiplier / chanceOfHappening / checkIfCasterInPlay 全 0（本批 10 行真值如此）。
//   ⚠️ 载荷字段不参与 gate：ca3 分支不读它们，变不变都不影响「只表现/空效果」；它们只作为 notes 的审计快照。
//
// ── 灭自证（改哪一句会红 → Editor/B473_DoOnlyVfx_Assert.cs）────────────────────────────────────────
//   · 删/改白名单行、把 StructuredDoOnlyVfxOwnsRow 的 truth 复核去掉 ⇒ DATA 组红；
//   · 去掉 TriggerRowKindOf 的 ca==3 支 ⇒ A 组 red；
//   · 把 VfxOnly 支退回 NoteTriggerRowKindGap 不再调用 RunStructuredDoOnlyVfxRow ⇒ B 组计数 !=1 红；
//   · 让 RunStructuredDoOnlyVfxRow 真结算/改状态 ⇒ B 组 fired/状态快照红。
//
// ── 未决 / 非本批（如实）────────────────────────────────────────────────────────────────────────
//   ① 表现（PlayAnim → AddCardAnim / animTimes）不在 Core 规则层；本批只保证规则状态不变，⛔ 不冒充观感/Player 验收。
//   ② RNG：原版在 return 前仍调 GetTargets；`AbilityLogic__GetTargets.c:1164`（门）/:1258（GetRandomInt）显示当 checkMaxTargets=true、
//      maxTargets>=1、候选数>maxTargets 且 targetSelectMethod==0（default 随机支）时逐个 GetRandomInt 随机剔除。
//      本批形状中可能命中的两行：GOF90 ab1/lg0 与 Master Chronomancer ab0/lg1（都 maxTargets=1、targetSelectMethod 缺省 0）。
//      D4 无动画目标选择，故不复刻这几次随机消耗；是否影响后续随机结果属 B16/原版动态对拍范围，未验。
//   ③ 手牌上下文派发 CardAbilityDispatch_B116.HandAbilityRowKindOf 对非 {160,100,165} 的 ca 仍报 Unsupported（ca3 亦如此），
//      该文件不在本批白名单、未改；以上 10 张按静态数据不因 ca3 行产生规则效果。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>一行已审计的 ca3 doOnlyVfx truth 行（只在 normal abilities 内；字段值来自 cards_truth.json 快照）。</summary>
        sealed class StructuredDoOnlyVfxRow
        {
            public string CardId;
            public string Name;
            public int TriggerNumber;
            public int AbilityIndex;
            public int LogicIndex;
            public int AbilityCount;
            public int LogicCount;
        }

        static StructuredDoOnlyVfxRow VfxRow(string id, string name, int trigger, int ab, int lg, int abilityCount, int logicCount)
        {
            return new StructuredDoOnlyVfxRow
            {
                CardId = id, Name = name, TriggerNumber = trigger, AbilityIndex = ab, LogicIndex = lg,
                AbilityCount = abilityCount, LogicCount = logicCount,
            };
        }

        /// <summary>
        /// 会话 473 · B14 的唯一白名单（10 行 / 10 卡 = 当前 cards_truth.json 全量 normal ca3）。
        /// ⛔ 别按名字/前缀/「带 payload 看起来像伤害」批量放行；新增行必须先有同等原版/truth 证据。
        /// </summary>
        static readonly StructuredDoOnlyVfxRow[] _structuredDoOnlyVfxRows =
        {
            VfxRow("334a32d196d46ed4387bf3740cce069b", "Improvised Barricade",   0, 0, 0, 1, 1),
            VfxRow("68909cf02f472734ea391665e0d28e15", "Jammed Communications",  0, 1, 0, 2, 1),
            VfxRow("7c666a04c1b9e8b4e9a96247e9fe115a", "Cult Propaganda",        0, 1, 0, 2, 1),
            VfxRow("GOF90",                            "Wurrboy",               40, 1, 0, 2, 2),
            VfxRow("SAU46",                            "Spyder Nest",            0, 0, 2, 1, 3),
            VfxRow("SAU47",                            "Curse of the Phaeron",   0, 0, 1, 1, 2),
            VfxRow("SAU55",                            "Immortal Pride",         0, 0, 1, 1, 3),
            VfxRow("SW49",                             "Fenrisian Blizzard",     0, 0, 0, 2, 2),
            VfxRow("a7bb23355a30d344e9d2decf976d91e1", "Poisoned Supplies",      0, 1, 0, 2, 1),
            VfxRow("cbabeb234380634479feab1a1b4c733a", "Master Chronomancer",    0, 0, 1, 1, 2),
        };

        /// <summary>结构化 ca3 owner 被真实走到（= 确认「仅表现/空效果」并静默放行）的次数。只供 Editor 灭自证；⛔ 不参与规则。</summary>
        public static int StructuredDoOnlyVfxExecutionsForTest { get; private set; }
        public static void ResetStructuredDoOnlyVfxForTest() { StructuredDoOnlyVfxExecutionsForTest = 0; }
        public static int StructuredDoOnlyVfxWhitelistCountForTest { get { return _structuredDoOnlyVfxRows.Length; } }

        public static string[] StructuredDoOnlyVfxIdsForTest()
        {
            var ids = new string[_structuredDoOnlyVfxRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredDoOnlyVfxRows[i].CardId;
            return ids;
        }

        static StructuredDoOnlyVfxRow FindStructuredDoOnlyVfxRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredDoOnlyVfxRows.Length; i++)
            {
                var w = _structuredDoOnlyVfxRows[i];
                if (string.Equals(w.CardId, id, StringComparison.Ordinal)) return w;
            }
            return null;
        }

        /// <summary>
        /// 单 owner 判据：卡 × 行确实是 B14 审计过的 ca3 doOnlyVfx（白名单 + truth DTO 逐格形状复核）。
        /// 任一格对不上（缺表 / 卡不在表 / ca 变了 / trigger/ab/lg 漂移 / abilities 或 logic 行数变了 / 额外非零闸字段）⇒ false（回落旧行为）。
        /// </summary>
        internal static bool StructuredDoOnlyVfxOwnsRow(CardDef card, CardDef.TriggerAbilityIndexSpec row)
        {
            if (card == null || row == null || string.IsNullOrEmpty(card.Id)) return false;
            if (row.Ca != 3) return false;                               // `3 = doOnlyVfx` 是唯一入口；别拿名字/载荷猜
            var w = FindStructuredDoOnlyVfxRow(card.Id);
            if (w == null) return false;
            if (row.Trigger != w.TriggerNumber || row.Ab != w.AbilityIndex || row.Lg != w.LogicIndex) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != w.AbilityCount) return false;
            var ab = tc.abilities[w.AbilityIndex];
            if (ab == null || ab.trigger != w.TriggerNumber || ab.logic == null || ab.logic.Length != w.LogicCount) return false;
            var lg = ab.logic[w.LogicIndex];
            if (lg == null || lg.chosenAbility != 3) return false;
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return false;
            return true;
        }

        /// <summary>
        /// `FireTriggerRowsByChosenAbility` 的 `VfxOnly` 支（唯一生产调用点）。
        /// 命中白名单+形状闸 ⇒ 原版 ca3 只 PlayAnim + 日志后 return：规则层没有动作，记一次计数、不出声、返回 0（fired 不增）。
        /// 漂移/不在表 ⇒ 回落旧行为 `NoteTriggerRowKindGap`（只出声、不结算）。⛔ 永不触碰 ctx / 状态 / 随机。
        /// </summary>
        internal static int RunStructuredDoOnlyVfxRow(UnitState u, int triggerNumber, CardDef.TriggerAbilityIndexSpec row)
        {
            if (u == null || u.Card == null || row == null) return 0;
            if (row.Ca != 3) return 0;                                   // 非 ca3 不归本函数（别把 Unknown 等折进来）
            if (triggerNumber != row.Trigger) return 0;                  // 防御：行与查询 trigger 不一致 ⇒ 不认
            if (!StructuredDoOnlyVfxOwnsRow(u.Card, row))
            {
                NoteTriggerRowKindGap(u.Card, triggerNumber, row);       // 漂移回落旧路：只警告，不结算
                return 0;
            }
            StructuredDoOnlyVfxExecutionsForTest++;
            return 0;
        }

        /// <summary>自检口：白名单+形状判据（只读；不改任何计数/状态）。</summary>
        public static bool StructuredDoOnlyVfxOwnsRowForTest(CardDef card, CardDef.TriggerAbilityIndexSpec row)
        {
            return StructuredDoOnlyVfxOwnsRow(card, row);
        }
    }
}
