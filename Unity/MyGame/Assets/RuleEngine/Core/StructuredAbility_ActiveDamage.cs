// StructuredAbility_ActiveDamage.cs — 会话 476 · B11-A「主动能力 · 单 logic 固定直伤」结构化 owner
//
// 目标：把 truth（cards_truth.json → CardAbilitiesTruth）里 **active 车道**（ctx=active，truth.activeAbility，
//   ab = -1）的「整条 activeAbility 只有一行 logic、只做 ca=10 固定直伤」的行纳入 truth 结构化直派。
//
// ── 本轮重算（不是照抄 44 的上限）──────────────────────────────────────────────────────────────
//   台账 B11_active_alt 待批 active 160 行 → 单 logic 79 行 → 单 logic 且只 damage 49 行 → 固定直伤（type0/vo0/min=max）44 行。
//   这 44 行里 **34 行是英雄身上 hasActiveAbility=0 的门=0 死数据**（20 条费2/目标1/2伤/fm1 + 14 条费2/目标0/1伤/fm1；
//   truth.activeAbility 里挂着一个 SQL 模板般的 2 点伤害，但 RawCardScript.hasActiveAbility=0 ⇒ 原版 SetBaseCardTraits 灌进
//   CardScript.+0x220 就是 false ⇒ ResolveActiveAbilityPlayed 第一句 LogWarning 直接 return；引擎 activeAbilityLogic[].gate 也=0）。
//   它们真正的入口是 Talent（trait 845 → trigger46 → B10 天赋发牌 owner），与本 owner 无关 ⇒ 整批不取。
//   余下 10 行 gate=1：SW21 Wulfen Pack Leader 是 hasAlternativeAbility=1 的二选一条件支 + ta10 maxTargets1 随机目标（不取）；
//   5 行 Oath 单位（UM94/UM98/UM101/UM106/UM108）真入口是 `RuleCore.UseOathAbility(ctx,p,slot)` → `ResolveOathAbility` 的
//   **誓约文本 ops 路径**（没有 targetSlot 形参，truth 却全是 targeted=1；费用按 trait1275 / 重放按 OathExtraReplays），
//   要真值化必须同时改誓约入口签名/表现层选靶/付费与重放归属，超出本波「active 派发处窄接线」⇒ 不硬凑，记入 disposition。
//   最终可接管 = **4 行 / 4 卡**（原版三族入口都在 `CardScript.ResolveActiveAbilityPlayed → RawCardScript.ResolveActiveAbility` 同一条链）：
//     · duty（trait 1220）3 行：AM1 Lord Solar Leontus（英雄·费0·3伤·fm=1）· AM5 Shock Trooper（单位·费0·1伤·fm=0）·
//       AM38 Baneblade Tank（单位·费0·8伤·fm=0）；
//     · ferocity（trait 1265）1 行：SW4 Blood Claw（单位·费0·2伤·fm=0）。
//
// ── 原版第一权威（d:/2/tools/decomp_full/ 与本轮现读的 cpp2il/out_il2csharp/Assembly-CSharp/ 清洁版）──────────────
//   · 入口闸：`CardScript.cs:5420 SetBaseCardTraits` → `__field_hasActiveAbility = rawCardData.hasActiveAbility`；
//     `CardScript.cs:8314 ResolveActiveAbilityPlayed` 开头 `if (!hasActiveAbility) { LogWarning("Can't resolve active ability for " + name); return; }`。
//     ⇒ 34 条 gate=0 的英雄行在该 build 永不结算（不是「本版未实现」）。
//   · 分支选对象：`RawCardScript.cs:1438 ResolveActiveAbility`：`hasAlternativeAbility==0` ⇒ 只取 `activeAbility`；
//     truth 中本波 4 行 hasAlternativeAbility 全 0（SW21=1 已排除）。
//   · 逐行执行：同一函数 `foreach logic in activeAbility.activeAbilityLogic: logic.PlayAbility(manager, pooledAbilityData, AbilityTrigger.ThisUnitAbilityUsed)`；
//     `AbilityData.SetNewData(thisCard=施放者, cardPlayed=本卡, targetCard=玩家点定或 null, …)`。
//   · ca10：`AbilityLogic.cs:447-485 case 10/13`：`GetValueFromCriteria(minDamage,maxDamage,…valueOptions=0…)` 得一个值
//     （`AbilityLogic.cs:5061+`：Normal 且 min==max ⇒ 直接返回 min，不掷骰）；`new DamageInfo(thisCard, value, (DamageType)damageType, secondary=maxDamage)`
//     → `BattleManager.DealMultiDamage(damageInfo, possibleTargets, …)`。damageType=0 Normal、valueOptions=0、min=max=固定 ⇒ 每目标同值、无随机消费。
//     `furtherMultiplier`（logic +0x38）在 `PlayAbility` 开头只乘「目标表条数 / 重复次数」（Ghidra `AbilityLogic__PlayAbility.c:203-206`；
//     `if (0 < fm) local_178 *= fm`），本波 fm∈{0,1} ⇒ 0=不乘、1=×1，均中性；它**不乘伤害数值**（GetValueFromCriteria 的 multiplierFactor 形参在 Normal 支未参与）。
//   · 目标：根部 `ActiveAbility.targetCriteria` 是**点选闸**（`RawCardScript.IsValidActiveAbilityTarget` 末句 → `FilterMethods.CheckIfMeetsCriteria(... activeAbility.targetCriteria)`；
//     `BattleManager.TryUsingActiveAbility` 先看 `IsActiveAbilityTargeted()`）。duty/ferocity 的 targeted 在 truth 都是 1；本波 4 行 root：
//       AM1/AM5/AM38 = ta10 friendlyUnits1 enemyUnits1 includeHero1 includeMinions1 includeRemnants1（任意一方单位，含督军与残骸）；
//       SW4 = ta10 enemyUnits1 only（敌方单位，含督军与残骸）。
//     logic 自身 `targetCriteria`：4 行都是 ta30 target（`AbilityLogic.GetTargets` 对 ta30 原样返回调用方点定的 targetCard，不再筛）⇒ 固定单目标。
//   · 动作经济：`CardScript.UsedActiveAbility`（Ghidra/cpp2il）：duty → BroadcastUnitDuty；ferocity → BroadcastUnitFerocity + 洗回牌库（除非 dontReturnFerocity/待死）。
//     duty 每局一次：`BattleManager.CanUseActiveAbility` 里 `HasCurrentTrait(duty) && card.+0x4C(ActiveAbilityUsed) != 0 ⇒ return 0`；+0x4C 只在 UsedActiveAbility 置位，不随回合清。
//     ferocity 每回合一次：靠行动后 Exhausted（下回合刷新）而非 +0x4C；结算后回牌库。
//   · 伤害流程：不另造公式；逐目标调 `RuleCore.Hurt`（护甲 max(1,伤害−Armour)、Shield/Dodge/Invulnerable 全挡、扣血、将死清理、死亡广播与触发全在这一口）。
//     deathType 口径同 B02：`DeathTypeOfSource(ctx, damageType=0)`；kind = DamageKind.Spell；actingCard = 施放者。
//
// ── 本引擎真实入口（为什么不是只接 UseActiveAbilityCore）──────────────────────────────────────
//   产品路由 `BattleDriver.DoResolve`（BattleDriver.cs:16466-16479）：`AltActionOf(u)` 非空 ⇒ `RuleCore.UseAlternative(ctx,me,slot,alt,targetSlot)`；
//   否则誓约 → `UseOathAbility`；最后才是「五缺」卡的 `UseActiveAbility`。`IsActiveAbilityEntry`（BattleDriver.cs:36768）明确排除
//   `AlternativeActionKeyword != null` 与 `OathOps.Count>0` 的卡 ⇒ AM1/AM5/AM38/SW4 的产品真入口是 **UseAlternativeCore（duty/ferocity）**，
//   它们旧实现走 `FireTriggerAt(keyword)` → `ResolveOps(卡面正文解析出的 ops)`。所以本 owner 接在**同一条关键词派发链**上（与 B02/B03 关键词 owner 同形）：
//     `UseAlternativeCore`（选靶：本 owner 拥有时按 truth 根部 criteria 解，⭐窄改）→ `FireTriggerAt` 两处 OR（`StructuredActiveDamageOwnsKeyword`）
//     → `FireTriggerDeferred`（owned ⇒ 不再 ResolveOps）→ `StructuredAbilityPilot.ExecuteStructuredPilotKeyword` → 本文件 `ExecuteStructuredActiveDamageKeyword`。
//   另外，`RuleCore.UseActiveAbility`（真 API，测试/其他调用方可达）也把本 owner 的卡视为 truth 直派：
//     `CanUseActiveAbility`（owned ⇒ 按 truth 根部 criteria 校验 targetSlot，缺/非法目标回 ErrTarget）→ `UseActiveAbilityCore` 计划表放行 ca10 行
//     → 行循环走 `ExecuteStructuredActiveDamageActiveCoreRow`（旧 `RunActiveRowOpsOrGrantedTrigger` 不再执行）。旧 `StructuredAbility_*.cs` 全部不抢这些卡。
//   ⇒ 两条入口各自单 owner、不双跑；同一次激活只会让 `StructuredActiveDamageExecutionsForTest` +1，旧结构化计数全 0。
//
// ── SW4 旧正文与 truth 的冲突（如实记）────────────────────────────────────────────────────────────
//   引擎卡面 `desc`（SW4 Blood Claw）= "Deal 3 damage to an enemy"（旧 `EffectText.TryDeal` 解析成 3 伤），
//   而 truth.activeAbility.logic[0].damage = {minDamage:2,maxDamage:2,damageType:0,valueOptions:0}。原版运行时读的是 RawCardScript.activeAbility（truth），
//   不读本地化文本 ⇒ 本 owner 接管后 SW4 ferocity 打 2 点（旧路是 3 点）。这是「结构化 owner 把旧正文近似纠正回 SO 真值」，不是新造数值；
//   漂移夹具会显示：真值一漂 owner 退出后，旧路仍按 desc 打 3 —— 两条路的差别一眼可辨。
//
// ── 灭自证（Editor/B476_ActiveDamage_Assert.cs）──────────────────────────────────────────────────
//   · 删/改本文件 `_structuredActiveDamageRows` 任一行 → 对应 DATA/POS 红；
//   · 去掉 `FireTriggerAt` 两处 OR 的 `StructuredActiveDamageOwnsKeyword` → 关键词正例 Exec=0、目标不掉血红；
//   · 去掉 `UseAlternativeCore` 的选靶分支 → AM1/AM5/AM38 的「己方友军也可被点」正例落回旧路只认敌方 ⇒ ErrTarget/无伤红；
//   · 去掉 `UseActiveAbilityCore` 计划表/行循环分支 → ACT 正例 Exec=0 或旧路半跑红；
//   · 让旧 ResolveOps 照跑 → 伤害翻倍，生命读数红。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>一行已审计的 active 固定直伤 truth 形状快照（值机读自 cards_truth.json；selfcheck.py 逐格对账）。</summary>
        sealed class StructuredActiveDamageRow
        {
            public string CardId;
            /// <summary>产品真入口的替代行动关键词：`duty` / `ferocity`（= truth.cardTraits 的 1220 / 1265）。</summary>
            public string Keyword;
            /// <summary>truth.cardType（0 unit / 10 hero）。</summary>
            public int CardType;
            /// <summary>truth.keyword（卡面 keyword 位掩码原值，只做形状对账，不参与规则）。</summary>
            public int KeywordMask;
            /// <summary>truth.activeAbility 标量快照。</summary>
            public int ManaCost, PlasmaCost, PsychicCost, Targeted, NeedsLoading;
            /// <summary>truth.activeAbility.targetCriteria（根部点选闸）非零格快照；其余 36 格必须全 0。</summary>
            public int RootTa, RootFriendly, RootEnemy, RootIncludeHero, RootIncludeMinions, RootIncludeRemnants;
            /// <summary>truth.activeAbility.logic[0]（唯一一行）快照。</summary>
            public int Ca, Fm, Ta;
            /// <summary>logic.targetCriteria 非零格快照（其余必须全 0）。</summary>
            public int LogEnemy, LogIncludeHero, LogIncludeMinions;
            /// <summary>logic.damage 快照：min=max=Amount · damageType=0 · valueOptions=0。</summary>
            public int Amount, DamageType, ValueOptions;
        }

        internal sealed class StructuredActiveDamagePlan
        {
            public string CardId;
            public string Keyword;
            public int Amount, DamageType, ValueOptions;
            public int ManaCost, Targeted;
            public int RootTa, RootFriendly, RootEnemy;
            public CardAbilitiesTruth.CriteriaDto Root;
            public CardAbilitiesTruth.LogicDto Logic;
        }

        // id, keyword, cardType, keywordMask, active(mana,plasma,psychic,targeted,needsLoading),
        // root(ta,friendly,enemy,includeHero,includeMinions,includeRemnants),
        // logic(ca,fm,ta, enemy,includeHero,includeMinions), damage(amount,type,vo)
        // 逐格来自 cards_truth.json（sha1 280ec672…）；顺序 = duty 3 + ferocity 1。
        static readonly StructuredActiveDamageRow[] _structuredActiveDamageRows =
        {
            new StructuredActiveDamageRow { CardId = "AM1",  Keyword = "duty",     CardType = 10, KeywordMask = 0,
                ManaCost = 0, PlasmaCost = 0, PsychicCost = 0, Targeted = 1, NeedsLoading = 0,
                RootTa = 10, RootFriendly = 1, RootEnemy = 1, RootIncludeHero = 1, RootIncludeMinions = 1, RootIncludeRemnants = 1,
                Ca = 10, Fm = 1, Ta = 30, LogEnemy = 1, LogIncludeHero = 1, LogIncludeMinions = 1,
                Amount = 3, DamageType = 0, ValueOptions = 0 },
            new StructuredActiveDamageRow { CardId = "AM5",  Keyword = "duty",     CardType = 0, KeywordMask = 5,
                ManaCost = 0, PlasmaCost = 0, PsychicCost = 0, Targeted = 1, NeedsLoading = 0,
                RootTa = 10, RootFriendly = 1, RootEnemy = 1, RootIncludeHero = 1, RootIncludeMinions = 1, RootIncludeRemnants = 1,
                Ca = 10, Fm = 0, Ta = 30, LogEnemy = 0, LogIncludeHero = 0, LogIncludeMinions = 0,
                Amount = 1, DamageType = 0, ValueOptions = 0 },
            new StructuredActiveDamageRow { CardId = "AM38", Keyword = "duty",     CardType = 0, KeywordMask = 10,
                ManaCost = 0, PlasmaCost = 0, PsychicCost = 0, Targeted = 1, NeedsLoading = 0,
                RootTa = 10, RootFriendly = 1, RootEnemy = 1, RootIncludeHero = 1, RootIncludeMinions = 1, RootIncludeRemnants = 1,
                Ca = 10, Fm = 0, Ta = 30, LogEnemy = 0, LogIncludeHero = 0, LogIncludeMinions = 0,
                Amount = 8, DamageType = 0, ValueOptions = 0 },
            new StructuredActiveDamageRow { CardId = "SW4",  Keyword = "ferocity", CardType = 0, KeywordMask = 5,
                ManaCost = 0, PlasmaCost = 0, PsychicCost = 0, Targeted = 1, NeedsLoading = 0,
                RootTa = 10, RootFriendly = 0, RootEnemy = 1, RootIncludeHero = 1, RootIncludeMinions = 1, RootIncludeRemnants = 1,
                Ca = 10, Fm = 0, Ta = 30, LogEnemy = 0, LogIncludeHero = 0, LogIncludeMinions = 0,
                Amount = 2, DamageType = 0, ValueOptions = 0 },
        };

        /// <summary>本 owner 实际走完「形状闸 + 派发到 RunStructuredActiveDamagePlan」的次数（纯观察，不是第二本状态账）。</summary>
        public static int StructuredActiveDamageExecutionsForTest { get; private set; }
        public static void ResetStructuredActiveDamageForTest() { StructuredActiveDamageExecutionsForTest = 0; }
        public static int StructuredActiveDamageWhitelistCountForTest { get { return _structuredActiveDamageRows.Length; } }
        public static string[] StructuredActiveDamageIdsForTest()
        {
            var ids = new string[_structuredActiveDamageRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredActiveDamageRows[i].CardId;
            return ids;
        }
        public static bool StructuredActiveDamageIsWhitelistedForTest(string cardId) { return FindStructuredActiveDamageRow(cardId) != null; }
        public static bool StructuredActiveDamageOwnsCardForTest(CardDef card) { return StructuredActiveDamageOwnsCard(card); }
        public static bool StructuredActiveDamageOwnsKeywordForTest(CardDef card, string keyword) { return StructuredActiveDamageOwnsKeyword(card, keyword); }
        public static bool StructuredActiveDamageOwnsActiveRowForTest(CardDef card, int abilityObject, int logic) { return StructuredActiveDamageOwnsActiveRow(card, abilityObject, logic); }

        static StructuredActiveDamageRow FindStructuredActiveDamageRow(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return null;
            for (int i = 0; i < _structuredActiveDamageRows.Length; i++)
                if (string.Equals(_structuredActiveDamageRows[i].CardId, cardId, StringComparison.Ordinal)) return _structuredActiveDamageRows[i];
            return null;
        }

        static readonly HashSet<string> _structuredActiveDamageDriftNoted = new HashSet<string>(StringComparer.Ordinal);
        static void NoteStructuredActiveDamageShapeDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredActiveDamageDriftNoted.Add(cardId + "|" + why)) return;
            UnityEngine.Debug.LogWarning("[B11-A] active 固定直伤白名单卡「" + cardId + "」live truth/引擎投影形状漂移（" + why
                + "）⇒ 本 owner 退出，整条回落旧路（⛔ 不半执行）。");
        }

        static bool SadStrArrayEmpty(string[] a) { return a == null || a.Length == 0; }
        static bool SadIntArrayEmpty(int[] a) { return a == null || a.Length == 0; }

        /// <summary>truth 的 36 格 criteria 逐格对快照（列出的 9 格取快照值，其余标量必须全 0，两张引用表必须空）。</summary>
        static bool SadCriteriaMatches(CardAbilitiesTruth.CriteriaDto c,
            int ta, int friendly, int enemy, int includeHero, int includeMinions, int includeRemnants)
        {
            if (c == null) return false;
            if (c.targetsAffected != ta || c.friendlyUnits != friendly || c.enemyUnits != enemy) return false;
            if (c.includeHero != includeHero || c.includeMinions != includeMinions || c.includeRemnants != includeRemnants) return false;
            return c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0 && c.includeHeroParts == 0
                && c.includeSelf == 0 && c.excludeNotSelf == 0 && c.excludeSimilarCards == 0 && c.excludeTargetted == 0
                && c.excludeFriendlyHero == 0 && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0
                && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0
                && c.excludeTrait == 0 && c.excludeCondition == 0 && c.maxTargets == 0 && c.targetSelectMethod == 0
                && c.attackFilter == 0 && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && SadStrArrayEmpty(c.filterSpecificCards) && SadIntArrayEmpty(c.excludeEnchantments)
                && c.selectFromChooseResolution == 0;
        }

        static bool SadTruthHasTrait(CardAbilitiesTruth.CardDto tc, int traitId)
        {
            if (tc == null || tc.cardTraits == null) return false;
            for (int i = 0; i < tc.cardTraits.Length; i++)
                if (tc.cardTraits[i] != null && tc.cardTraits[i]._trait == traitId) return true;
            return false;
        }

        /// <summary>严格形状闸：白名单卡 + live truth 逐字段等于审计快照 + 引擎投影（CardDef 标量/行表）一致才返回 true。
        /// 任一不符 ⇒ false + 出声一次 ⇒ 所有入口回落旧路并整条不认本 owner（⛔ 不半执行）。</summary>
        static bool TryGetStructuredActiveDamagePlan(CardDef card, out StructuredActiveDamagePlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredActiveDamageRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { NoteStructuredActiveDamageShapeDrift(card.Id, "truth 缺卡"); return false; }
            if (tc.hasActiveAbility != 1) { NoteStructuredActiveDamageShapeDrift(card.Id, "truth.hasActiveAbility=" + tc.hasActiveAbility + "（非 1 ⇒ 原版入口闸关）"); return false; }
            if (tc.hasAlternativeAbility != 0) { NoteStructuredActiveDamageShapeDrift(card.Id, "truth.hasAlternativeAbility=" + tc.hasAlternativeAbility + "（二选一分支不在本批）"); return false; }
            if (tc.cardType != w.CardType || tc.keyword != w.KeywordMask) { NoteStructuredActiveDamageShapeDrift(card.Id, "truth.cardType/keyword 漂移 " + tc.cardType + "/" + tc.keyword); return false; }
            int traitId = w.Keyword == "duty" ? 1220 : 1265;
            if (!SadTruthHasTrait(tc, traitId)) { NoteStructuredActiveDamageShapeDrift(card.Id, "truth.cardTraits 缺 " + w.Keyword + "(" + traitId + ")"); return false; }
            var ab = tc.activeAbility;
            if (ab == null) { NoteStructuredActiveDamageShapeDrift(card.Id, "truth.activeAbility 缺"); return false; }
            if (ab.manaCost != w.ManaCost || ab.plasmaCost != w.PlasmaCost || ab.psychicCost != w.PsychicCost || ab.targeted != w.Targeted || ab.needsLoading != w.NeedsLoading)
            { NoteStructuredActiveDamageShapeDrift(card.Id, "activeAbility 标量漂移 mana=" + ab.manaCost + " plasma=" + ab.plasmaCost + " psychic=" + ab.psychicCost + " targeted=" + ab.targeted + " needsLoading=" + ab.needsLoading); return false; }
            if (!SadCriteriaMatches(ab.targetCriteria, w.RootTa, w.RootFriendly, w.RootEnemy, w.RootIncludeHero, w.RootIncludeMinions, w.RootIncludeRemnants))
            { NoteStructuredActiveDamageShapeDrift(card.Id, "activeAbility.targetCriteria（根部点选闸）与快照不一致"); return false; }
            if (ab.logic == null || ab.logic.Length != 1 || ab.logic[0] == null) { NoteStructuredActiveDamageShapeDrift(card.Id, "activeAbility.logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg.chosenAbility != w.Ca) { NoteStructuredActiveDamageShapeDrift(card.Id, "logic.chosenAbility=" + lg.chosenAbility + "（非 ca10）"); return false; }
            if (lg.furtherMultiplier != w.Fm) { NoteStructuredActiveDamageShapeDrift(card.Id, "logic.furtherMultiplier=" + lg.furtherMultiplier + " 与快照 " + w.Fm + " 不一致"); return false; }
            if (lg.playersAffected != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) { NoteStructuredActiveDamageShapeDrift(card.Id, "pa/chance/checkIfCasterInPlay 非零"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredActiveDamageShapeDrift(card.Id, "logic.multiplier 非空"); return false; }
            if (!SadCriteriaMatches(lg.targetCriteria, w.Ta, 0, w.LogEnemy, w.LogIncludeHero, w.LogIncludeMinions, 0)) { NoteStructuredActiveDamageShapeDrift(card.Id, "logic.targetCriteria 与快照不一致（本批只接 ta30 单目标）"); return false; }
            if (!PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon) || !PilotTruthHealNeutral(lg.heal))
            { NoteStructuredActiveDamageShapeDrift(card.Id, "附带非本族载荷（buff/handBuff/manaBuff/summon/heal）"); return false; }
            var d = lg.damage;
            if (d == null || d.minDamage != w.Amount || d.maxDamage != w.Amount || d.damageType != w.DamageType || d.valueOptions != w.ValueOptions)
            { NoteStructuredActiveDamageShapeDrift(card.Id, "damage 载荷与快照不一致（需 type0/vo0/min=max=Amount 固定直伤；随机/多类型不在本批）"); return false; }
            // ── 引擎投影一致性（CardDef 来自 cards_engine.json，必须与 truth 快照同值；否则不认）──
            if (card.HasActiveAbility != 1 || card.HasAlternativeAbility != 0) { NoteStructuredActiveDamageShapeDrift(card.Id, "CardDef 的 hasActiveAbility/hasAlternativeAbility 与 truth 不一致"); return false; }
            string _ = null;
            if (!card.ActiveAbilityCostKnown || card.ActiveAbilityTargeted < 0)
            { NoteStructuredActiveDamageShapeDrift(card.Id, "CardDef.ActiveAbilityCostKnown/Targeted 未知（卡表 < v35）"); return false; }
            if (card.ActiveAbilityManaCost != w.ManaCost || card.ActiveAbilityPsychicCost != w.PsychicCost || card.ActiveAbilityPlasmaCost != w.PlasmaCost || card.ActiveAbilityTargeted != w.Targeted)
            { NoteStructuredActiveDamageShapeDrift(card.Id, "CardDef.ActiveAbility* 标量与 truth 不一致"); return false; }
            if (!card.ActiveAbilityPickCriteriaVersioned || card.ActiveAbilityPickCriteriaFor(CardDef.ActiveAbilityObject, out _) == null)
            { NoteStructuredActiveDamageShapeDrift(card.Id, "CardDef.activeAbilityPickCriteria（根部 36 格）缺失/未落版"); return false; }
            var grp = card.ActiveAbilityLogicGroup(CardDef.ActiveAbilityObject);
            if (grp == null || grp.Count != 1) { NoteStructuredActiveDamageShapeDrift(card.Id, "CardDef.activeAbilityLogic(ab=-1) 行数≠1"); return false; }
            var es = grp[0];
            if (es == null || es.Gate != 1) { NoteStructuredActiveDamageShapeDrift(card.Id, "CardDef activeAbilityLogic gate≠1"); return false; }
            if (es.ChosenAbility == null || es.ChosenAbility.Length != 1 || es.ChosenAbility[0] != w.Ca
                || es.TargetsAffected == null || es.TargetsAffected.Length != 1 || es.TargetsAffected[0] != w.Ta
                || es.FurtherMultiplier == null || es.FurtherMultiplier.Length != 1 || es.FurtherMultiplier[0] != w.Fm)
            { NoteStructuredActiveDamageShapeDrift(card.Id, "CardDef activeAbilityLogic 行 ca/ta/fm 与 truth 不一致"); return false; }
            if (es.Damage == null || es.Damage.Length != 1 || es.Damage[0] == null
                || es.Damage[0].Min != w.Amount || es.Damage[0].Max != w.Amount || es.Damage[0].Type != w.DamageType || es.Damage[0].ValueOptions != w.ValueOptions)
            { NoteStructuredActiveDamageShapeDrift(card.Id, "CardDef activeAbilityLogic.dmg 与 truth 不一致"); return false; }
            plan = new StructuredActiveDamagePlan
            {
                CardId = card.Id, Keyword = w.Keyword, Amount = w.Amount, DamageType = w.DamageType, ValueOptions = w.ValueOptions,
                ManaCost = w.ManaCost, Targeted = w.Targeted, RootTa = w.RootTa, RootFriendly = w.RootFriendly, RootEnemy = w.RootEnemy,
                Root = ab.targetCriteria, Logic = lg,
            };
            return true;
        }

        /// <summary>关键词入口 owner：白名单卡（严格形状闸通过）且关键词 = 该卡的 truth 替代行动关键词（duty/ferocity）。</summary>
        internal static bool StructuredActiveDamageOwnsKeyword(CardDef card, string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return false;
            StructuredActiveDamagePlan p;
            if (!TryGetStructuredActiveDamagePlan(card, out p)) return false;
            return string.Equals(p.Keyword, keyword, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool StructuredActiveDamageOwnsCard(CardDef card)
        {
            StructuredActiveDamagePlan p;
            return TryGetStructuredActiveDamagePlan(card, out p);
        }

        /// <summary>UseActiveAbilityCore 的逐行计划用：只认 truth 里唯一那行 (ab=-1, logic=0, ca10)。</summary>
        internal static bool StructuredActiveDamageOwnsActiveRow(CardDef card, int abilityObject, int logic)
        {
            if (abilityObject != CardDef.ActiveAbilityObject || logic != 0) return false;
            StructuredActiveDamagePlan p;
            return TryGetStructuredActiveDamagePlan(card, out p);
        }

        /// <summary>truth 根部点选闸的候选侧次序：敌方优先，其次己方（= 引擎 AbilityPickSideOf 的 Any 既有次序：先 1-p 后 p）。
        /// 候选合法性整段转调 `CanUseAbilityTarget`（含潜行/ward/summonRift/tainted 与 36 格 ActiveAbilityPickGate；判据只此一份）。
        /// 返回 OK 且吐出被点中的 UnitState；缺目标 / 空槽 / 不在 root 允许的侧 / 被既有合法性闸拒 ⇒ ErrTarget。</summary>
        internal static int StructuredActiveDamageResolvePick(BattleContext ctx, int p, UnitState caster, int targetSlot,
            out UnitState target, out int targetSeat)
        {
            target = null; targetSeat = -1;
            StructuredActiveDamagePlan plan;
            if (ctx == null || caster == null || caster.Card == null || !TryGetStructuredActiveDamagePlan(caster.Card, out plan)) return RuleCodes.ErrTarget;
            if (p != 0 && p != 1) return RuleCodes.ErrTarget;
            if (!BoardSpec.IsValid(targetSlot)) return RuleCodes.ErrTarget;
            int first = plan.RootEnemy > 0 ? 1 - p : -1;
            int second = plan.RootFriendly > 0 ? p : -1;
            for (int i = 0; i < 2; i++)
            {
                int seat = i == 0 ? first : second;
                if (seat < 0 || seat > 1) continue;
                if (ctx.Players == null || ctx.Players[seat] == null || ctx.Players[seat].Board == null) continue;
                var cand = ctx.Players[seat].Board[targetSlot];
                if (cand == null) continue;
                if (CanUseAbilityTarget(ctx, p, caster, seat, targetSlot) != RuleCodes.OK) continue;
                target = cand; targetSeat = seat;
                return RuleCodes.OK;
            }
            return RuleCodes.ErrTarget;
        }

        /// <summary>关键词路（产品真入口：UseAlternativeCore → FireTriggerAt(duty/ferocity) → 本函数）。返回实际结算的目标数。</summary>
        internal static int ExecuteStructuredActiveDamageKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredActiveDamagePlan plan;
            if (!TryGetStructuredActiveDamagePlan(carrier.Card, out plan)) return 0;
            if (!string.Equals(plan.Keyword, keyword, StringComparison.OrdinalIgnoreCase)) return 0;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ B11-A active 固定直伤：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            StructuredActiveDamageExecutionsForTest++;
            return RunStructuredActiveDamagePlan(ctx, owner, carrier, plan, chosen, "B11-A·" + plan.CardId + "·" + keyword);
        }

        /// <summary>truth 原生 active 入口（RuleCore.UseActiveAbility）的逐行执行体；旧 RunActiveRowOpsOrGrantedTrigger 不再执行。</summary>
        internal static int ExecuteStructuredActiveDamageActiveCoreRow(BattleContext ctx, int p, UnitState carrier, int abilityObject, int logic, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            if (abilityObject != CardDef.ActiveAbilityObject || logic != 0) return 0;
            StructuredActiveDamagePlan plan;
            if (!TryGetStructuredActiveDamagePlan(carrier.Card, out plan)) return 0;
            StructuredActiveDamageExecutionsForTest++;
            return RunStructuredActiveDamagePlan(ctx, p, carrier, plan, chosen, "B11-A·" + plan.CardId + "·active");
        }

        /// <summary>唯一执行体：targets = [调用方点定的 chosen]（truth logic ta30 原样返回，不再筛）；值 = truth 固定 min；逐目标走唯一伤害口 Hurt。</summary>
        static int RunStructuredActiveDamagePlan(BattleContext ctx, int owner, UnitState carrier, StructuredActiveDamagePlan plan, UnitState chosen, string by)
        {
            if (ctx == null || carrier == null || plan == null || plan.Logic == null) return 0;
            if (plan.Logic.targetCriteria == null || plan.Logic.targetCriteria.targetsAffected != 30) return 0;
            if (plan.DamageType != 0 || plan.ValueOptions != 0 || plan.Amount <= 0) return 0;
            if (chosen == null || !chosen.IsAlive) return 0;
            int amount = plan.Amount;
            int deathType = DeathTypeOfSource(ctx, plan.DamageType);
            Hurt(ctx, chosen, amount, by + "·伤害", actingCard: carrier, deathType: deathType, kind: DamageKind.Spell);
            ctx.Log(by + "：`chosenAbility 10`（doDamage，truth 结构化·固定直伤）⇒ 对 1/1 张结算 " + amount
                + " 点普通伤害（damageType=0/valueOptions=0/min=max=" + amount + "；原版 AbilityLogic.PlayAbility ca10 → DealMultiDamage → "
                + "本引擎唯一伤害口 RuleCore.Hurt；fm=" + (plan.Logic.furtherMultiplier == 1 ? "1（×1 中性）" : "0（不乘，中性）") + "）");
            return 1;
        }
    }
}
