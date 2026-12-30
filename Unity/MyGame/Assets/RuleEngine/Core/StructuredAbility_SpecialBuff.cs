// StructuredAbility_SpecialBuff.cs — 会话477 · B04 W5「buffType 12 附魔挂接」结构化 owner
//
// 范围（历史设计，当前白名单已因下游未消费全量回滚清空，见下表注释）：cards_truth.json 的 B04_trait_special_buff 批里 chosenAbility=30 / buffType=12
//   的原审计 10 行 / 10 卡（全部战术卡、trigger 0、单 ability 单 logic）：
//   AM51 Cadia Stands · BL75 Idolatrous Despoilers · DA55 Wages of Retribution · EC51 Coterie of the Conceited ·
//   EC38 Pledge to the Dark Prince · GOF106 Power of the Waaagh! · GOF71 Krump da Gitz · TAU42 Experimental Drones ·
//   UM44 Armoured Support · UM113 Duty's End。
//
// 原版语义（第一权威 = d:/2/tools/decomp_full/，本波现读）：
//   · AbilityLogic__PlayAbility.c ca30：逐目标 newInstance → AdjustCardEffect → AddEffect（本类 10 行 fm=0、无 valueOptions）。
//   · CardScript__AddEffect.c:823-829：case 0xc(12) / 0xf(15) 共用一句 `CardScript__AddEnchantment(param_1, param_2)`。
//     ⇒ buffType12 在 AddEffect 里**只**做挂载：本条 buff 上别的数值列（如 UM44 truth 的 meleeAttackChange:2）不被 case12 消费
//       （原版 case1 addStats 才加减属性；这里照抄「不应用外层数值」）。
//   · CardScript__AddEnchantment.c:22-91：newEffect(+0x88 enchantment PPtr) 为空 → LogWarning + return；
//     否则 activeEnchantments(+0x110).Add({enchantment, bm.enchatmentsUsed(+0x4e4)}); UsedEnchantment()（流水号+1）；
//     同一份 CardEffect 追加进 activeEffects(+0x108)；ActivateTraitsOnSummonOrEnchantment(this, 0, 1, 0)。
//     **不合并、不去重**：同卡同源重复 / 异源各挂一条。buffType12 不进 SpendEnchantment 的 {15,16} 档。
//   · 持久：outer buff 无 until* 位 ⇒ 记录长存（载体离场/回手由既有附魔层清理链处理，本类不另造状态账）。
//   · 限时：仅 GOF71 outer buff untilEndOfTurn=1(+0x32)。原版 CardScript__ClearEndOfTurnEffects.c:19-28 回合末扫
//     activeEffects(+0x108) 的直到回合末记录 → SendRemoveEffect(effect, 3) → RemoveEffect 把 activeEffects 与
//     activeEnchantments 各摘一条。本引擎既有回合末到期口 = RuleCore.EnqueueEndOfTurnEffectRemovals（action61/DelayedInstant），
//     W5 在其中加扫 `ActiveCardEffect.UntilEndOfTurn`（Attach 新形参写入；旧记录缺省 false 零变化）→ `Enchantments.EnqueueRemove`
//     → `Enchantments.Remove`（唯一摘除口，发 EnchantmentRemoved）。
//
// 数据/模板：truth 的 `buff.enchantment.m_PathID` 为已审计快照；运行期模板 token 取既有 `Enchantments.GrantedEnchantmentRowsOf`
//   （cards_engine `enchantment` 列，逐行核对 token/buffType/trigger/ta/ab/lg）；模板本体取 `ctx.FindEnchantmentTemplate(token)`
//   （第二张表 `enchantment_templates.json` 的 86 行之一）。模板被触发的效果由既有 `EnchantmentExecutor_B115` ca 执行器消费，
//   本 owner **不另造平行附魔系统、不直接跑模板行**。模板查不到 ⇒ 照原版 AddEnchantment.c:25-27 LogWarning + 不挂（0 目标）。
//
// 目标解算（AbilityLogic__GetTargets.c 现读）：
//   · ta120 (0x78 friendlyHero)：:721-735 直接 GetHero(thisCard.isPlayer) —— 只取施放方督军，其它 criteria 不进常规筛；
//   · ta30 (0x1e 点定)：只放玩家点定的 targetCard；
//   · 末尾 :1101-1140：criteria.selectFromChooseResolution(+0x80)!=0 且 bm.cardChosenInSelection(+0x2e8)!=null ⇒
//     候选池按选定卡 raw 收窄并清空（TAU42 / UM44 两行带此旗标；委托既有消费端 CountEval.ApplySelectFromChooseResolution，
//     null 时原样返回 = 平常手牌打出取施放方督军）。
//
// 单 owner：仅战术正文入口。白名单 + live truth 逐字段 == 审计快照 + 运行期 engine token 行一致才接管；任何漂移整行走旧路。
//   ⚠️ 首跑订正（ab130014 之后追补）：既有 PlayTacticCore 的通用附魔挂载钩子 `Enchantments.AttachGrantedByPlayedCard(ctx,inst,chosen)`
//   会对 ta30 点定的 EC38/UM113 也挂一次（chosen!=null）⇒ 与 W5 双挂（used=2）。现于该调用点加 `!StructuredSpecialBuffOwnsTacticBody(card,chosen)` 让回：
//   W5 命中即由本 owner 单挂（漂移/带 Synapse/非白名单则本 owner 不接管，旧钩子照旧运行）。
// 计数：StructuredSpecialBuffExecutionsForTest（只增，与外层各 owner 独立；进 RunRow 即 +1，模板缺失/目标为空也算「本 owner 处理」）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        const int SpPerm = 0;
        const int SpUntilEndOfTurn = 1;
        const string SpLogTag = "[B477-SB] ";

        sealed class StructuredSpecialBuffRow
        {
            public string CardId, Name, TemplateId, EffectText;
            public long PathId;
            public int Cost, Ta, FriendlyUnits, IncludeMinions, ChosenArmy, ArmyFilter, KeywordFilter, SelectFromChooseResolution, MeleeAttackChange, Expiry;
        }

        sealed class StructuredSpecialBuffPlan
        {
            public StructuredSpecialBuffRow Row;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId, TemplateId;
            public int Ta, Expiry;
        }

        static StructuredSpecialBuffRow SpRow(string id, string name, int cost, string templateId, long pathId, string effectText, int expiry, int ta,
                                              int friendly = 0, int minions = 0, int chosenArmy = 0, int armyFilter = 0, int keywordFilter = 0, int select = 0, int melee = 0)
        {
            return new StructuredSpecialBuffRow
            {
                CardId = id, Name = name, Cost = cost, TemplateId = templateId, PathId = pathId, EffectText = effectText, Expiry = expiry, Ta = ta,
                FriendlyUnits = friendly, IncludeMinions = minions, ChosenArmy = chosenArmy, ArmyFilter = armyFilter, KeywordFilter = keywordFilter,
                SelectFromChooseResolution = select, MeleeAttackChange = melee,
            };
        }

        /// <summary>
        /// B04 W5 白名单。会话478 · W5-R2 放回 AM51 Cadia Stands / BL75 Idolatrous Despoilers；会话479 · T4 按主对话裁定放回
        /// TAU42 Experimental Drones（trigger 0 把模板挂到己方督军，由 `EnchantmentExecutor_B478.cs` 的通用非环境附魔模板派发口喂 trigger190 行）；
        /// 会话479 · T6 放回 GOF71 Krump da Gitz / UM44 Armoured Support（同一条 trigger 0 外层挂接，模板 trigger10 OtherCardPlayed 由 B478 的 Play 口派发）；
        /// 会话479 · T7 放回 DA55 Wages of Retribution（同一条 trigger 0 外层挂接，模板 trigger90 OtherUnitDeath 由 `EnchantmentExecutor_B478R4.cs` 的通用非环境附魔模板 Die 口派发）；
        /// 其余 4 行仍走旧文本路。
        /// 逐行 = live cards_truth.json + 第二张表 owners 的审计快照。
        /// ⛔ 别按名字/前缀通配放行；truth 任一字段或运行期模板行漂移 ⇒ TryGet… false ⇒ 整条回落旧路（不半执行）。
        /// </summary>
        static readonly StructuredSpecialBuffRow[] _structuredSpecialBuffRows =
        {
            // 会话478 · W5-R2 放回 #1（EnchantmentExecutor_B478 trigger31 TurnStartPlayer 派发 + B478 断言）：Cadia Stands → 己方督军挂模板 → 每个己方回合开始 ca70 召 1 个 AM5 Shock Trooper。
            SpRow("AM51", "Cadia Stands", 4, "44761bc257d1f1243ac5f6058459ede6", 2111494787056346657L, "EffectCadiaStands", SpPerm, 120),
            // 会话478 · W5-R2 放回 #2（EnchantmentExecutor_B478 trigger190 OtherUnitSummoned 派发 + B478 断言）：Idolatrous Despoilers → 己方督军挂模板 → 敌方部署部队时（模板 ability actingCardCriteria = 敌方 minion）ca30 ta80 给新单位 addTrait vulnerable 1（trait 480 / traitValue 1）。
            SpRow("BL75", "Idolatrous Despoilers", 4, "b15f2dbd58f65b5468f4e0e483cf500a", -7460075879893859663L, "EffectIdolatrous", SpPerm, 120),
            // 会话479 · T4 放回 #3（主对话裁定：旧 RuleEngineTest TAU42 段改行为级；EnchantmentExecutor_B478 trigger190 + B477/B478/B479 断言）：Experimental Drones → 外层 ca30 ta120 把模板挂到己方督军 → 每有一只新的己方 Drone 被召唤，模板 trigger190（actingCardCriteria friendly minions keywordFilter30 Drone）→ ca30 ta80 addTrait shield（trait80，traitValue 0 空给）发给被召唤的那只 Drone。
            SpRow("TAU42", "Experimental Drones", 4, "bfd9797b5365aa0429914f12ec4d6df2", -6317540647689107148L, "ExperimentalDronesEffect", SpPerm, 120, select: 1),
            // 会话479 · T6 放回 #4（B478 trigger10 OtherCardPlayed + B479_SpecialBuffR3_Assert）：Krump da Gitz → 外层 truth buff.untilEndOfTurn=1（本回合结束撤外层附魔）ca30 ta120 把模板 91fed153… 挂到己方督军 → 模板 ability[0] trigger10 actingCardCriteria{friendlyUnits1,includeMinions1}(己方部队) · logic ca30 ta80 · buff{buffType3 addTrait,trait460 flank,traitValue缺省0,until*全0} → 每个「此附魔在场时己方真打出的下一张部队」本人得 Flank（ta80=actingCard 本人，不是全体；内层行无 until 位 ⇒ 原版 AddEffect case3 挂到该单位自己身上，回合末摘的是督军那条外层 untilEndOfTurn 记录，不动单位 trait）。
            SpRow("GOF71", "Krump da Gitz", 2, "91fed153a7ef8734b89b7892c67201ef", 1721673706669784449L, "EffectKrump", SpUntilEndOfTurn, 120),
            // 会话479 · T6 放回 #5（B478 trigger10 OtherCardPlayed + B479_SpecialBuffR3_Assert）：Armoured Support → 外层 truth buff 无 until 位 ca30 ta120（selectFromChooseResolution=1，空选时取施放方督军；外层 meleeAttackChange:2 是 buffType12 不消费的死数据）把模板 3d012092… 挂到己方督军 → 模板 ability[0] trigger10 actingCardCriteria{friendlyUnits1,includeMinions1,keywordFilter10 Vehicle}(己方载具部队) · logic ca30 ta80 · buff{buffType1 addStats,armourChange1,until*全0} → 每张此附魔在场时己方真打出的载具部队本人护甲 +1（ta80=actingCard 本人；不追溯、不惠及非载具/敌方；内层无 until 位 ⇒ 永久属性）。
            SpRow("UM44", "Armoured Support", 4, "3d012092ba60a2f49acbf766ab556600", 396766327380317720L, "EffectArmouredSupport", SpPerm, 120, friendly: 1, minions: 1, chosenArmy: 10, armyFilter: 1, keywordFilter: 10, select: 1, melee: 2),
            // 会话479 · T7 放回 #6（EnchantmentExecutor_B478.cs Die 跳 → EnchantmentExecutor_B478R4.cs trigger90 OtherUnitDeath + B479_SpecialBuffR4_Assert）：Wages of Retribution → 外层 truth 无 until 位（SpPerm 永久）ca30 ta120 把模板 41642ef5… 挂到己方督军 → 模板 ability[0] trigger90 · targetCriteria{ta10,enemyUnits1,includeMinions1,includeRemnants1}（死者是载体方之敌的部队/残骸）· logic ca60 pa10 · manaBuff{manaAmount1,friendlyPlayer1,enemyPlayer0,questPoints1,create/refill/spirit/faith全0} · fm0 → RunManaBuffRowOfEnchantment 给载体属主 +1 任务点（不是能量；跨回合永久、每次合格死亡各结算一次）。
            SpRow("DA55", "Wages of Retribution", 3, "41642ef512a2dbf42889c51fff3a8aaa", 5500860342435260374L, "EffectWagesRetribution", SpPerm, 120),
        };
        // 🔴 会话477 · W5 追补2（全量回归 17345/17349 → 4 红后回滚隔离）→ 会话478 R2 逐行放回 → 会话479 T4 放回 TAU42 → 会话479 T6 放回 GOF71 / UM44 → 会话479 T7 放回 DA55。现行口径：
        //   ✅ 已放回 6 行（W5 战术正文由本 owner 单挂；旧文本常驻 DoPersist/PersistentEffects 不再登记）：
        //     · AM51 Cadia Stands：trigger31 TurnStartPlayer → 既有 B115 ca70 `RunSummonUnitRowOfEnchantment` 召 AM5 Shock Trooper。
        //     · BL75 Idolatrous Despoilers：trigger190 OtherUnitSummoned（ability actingCardCriteria=敌方 minion）→ ca30 ta80 addTrait vulnerable 1。
        //     · TAU42 Experimental Drones：外层 truth trigger0 / ca30 / ta120 friendlyHero（selectFromChooseResolution=1，空选时原样取施放方督军）
        //       → buffType12 把模板 `bfd9797b…` 挂到己方督军；模板 truth trigger190 OtherUnitSummoned · actingCardCriteria friendlyUnits:1 + includeMinions:1 + keywordFilter:30(drone)
        //       → ca30 ta80 addTrait shield（trait80 / traitValue 0 空给 = AddKeyword 存在词、KwValue 0）发给 actingCard=新召唤的己方 Drone。
        //       派发口唯一 owner = EnchantmentExecutor_B478.RunGenericB478OnPlayOrDeploy（Deploy 广播）；关键词/数值/环境口对 spellType0 模板不重复派发。
        //       会话479 裁定：旧 RuleEngineTest TAU42 段以 PersistentEffects/旧 ResolveDeploy 日志串判定属实现耦合，已改行为级 B479_TAU42_Assert（从 RuleEngineTest.Run 聚合）；
        //       ⛔ 产品不伪造旧常驻记录/旧日志串来讨好旧测（双轨假绿）。
        //   ✅ 会话479 · T6 放回的 trigger10 OtherCardPlayed 两行（派发口唯一 owner = EnchantmentExecutor_B478.RunGenericB478OnPlayOrDeploy 的 Play 分支）：
        //     · GOF71 Krump da Gitz：外层 untilEndOfTurn=1（SpUntilEndOfTurn → Enchantments.Attach(untilEndOfTurn:true)，回合末由既有 action61 摘外层）；
        //       模板 trigger10 acting=己方部队 → ca30 ta80 actTrait flank(460) 值0，给「此附魔在场时己方打出的部队」本人。
        //       truth 内层 buff 的 until* 五位全 0 ⇒ 不是限时属性：已有 ApplyAbilityBuff case3 → AddKeyword("flank",0)（值≤0 的记录口径见 B120-W7）。
        //     · UM44 Armoured Support：外层永久模板挂己方督军；模板 trigger10 acting=己方载具部队(keywordFilter10) → ca30 ta80 addStats armour+1 给打出的那张载具本人，永久（内层 until* 全 0）。
        //   ✅ 会话479 · T7 放回的 trigger90 OtherUnitDeath 一行（派发口唯一 owner = EnchantmentExecutor_B478.cs 的 Die 跳 → EnchantmentExecutor_B478R4.RunGenericB478R4OtherUnitDeath）：
        //     · DA55 Wages of Retribution：外层永久模板挂己方督军；模板 truth ability[0] trigger90 targetCriteria{ta10,enemyUnits1,includeMinions1,includeRemnants1} → 每次「载体属主之敌」的部队/残骸死亡（含翻面成残骸的那次死亡与残骸被摧毁；原版 BroadcastDeadUnit 棋盘跳不含 actingCard=凶手本人）各触发一次 ca60 pa10 manaBuff{amount1,friendly1,quest1} → 载体属主 +1 任务点（上限/里程碑走既有 DoFactionResource/QuestPointThreshold）。
        //     ⛔ 仍未放回 4 行（全部保持旧文本路，不在白名单里）：EC51（trigger31 ca100 随机取牌未证）/
        //      EC38、UM113（仅换挂载 owner、无新增下游）/ GOF106（Mob 不含督军本人 + 限时 StatMod 收尾未证）。
        //   详见 `_tmp_view/s478_battle/w5r/notes.md` 逐行表。⛔ 别把旧审计表当现行白名单；恢复某行前先给真实对拍/全量回归证据与形状快照。

        /// <summary>B04 W5 结构化执行次数（只增；Editor 单 owner 灭自证用；⛔ 不参与规则；与既有各 owner 计数独立）。</summary>
        public static int StructuredSpecialBuffExecutionsForTest { get; private set; }
        public static void ResetStructuredSpecialBuffForTest()
        {
            StructuredSpecialBuffExecutionsForTest = 0;
            _structuredSpecialBuffDriftNoted.Clear();
        }
        public static int StructuredSpecialBuffCountForTest { get { return _structuredSpecialBuffRows.Length; } }
        public static string[] StructuredSpecialBuffIdsForTest()
        {
            var ids = new string[_structuredSpecialBuffRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredSpecialBuffRows[i].CardId;
            return ids;
        }
        public static string StructuredSpecialBuffTemplateIdForTest(string cardId)
        {
            var w = FindStructuredSpecialBuffRow(cardId);
            return w != null ? w.TemplateId : null;
        }

        /// <summary>会话478 · W5-R2：这件附魔模板是不是当前白名单某一行所挂的模板（= 允许由 B478 通用事件派发口喂模板行）。
        /// 白名单为空/某行未放回 ⇒ 恒 false ⇒ 通用派发口不碰它（旧文本路/其它模板的既有行为逐字不变）。</summary>
        internal static bool StructuredSpecialBuffTemplateDispatchEnabled(CardDef tmpl)
        {
            if (tmpl == null || string.IsNullOrEmpty(tmpl.Id)) return false;
            for (int i = 0; i < _structuredSpecialBuffRows.Length; i++)
                if (string.Equals(_structuredSpecialBuffRows[i].TemplateId, tmpl.Id, StringComparison.Ordinal)) return true;
            return false;
        }
        public static bool StructuredSpecialBuffTemplateDispatchEnabledForTest(CardDef tmpl) { return StructuredSpecialBuffTemplateDispatchEnabled(tmpl); }

        static StructuredSpecialBuffRow FindStructuredSpecialBuffRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredSpecialBuffRows.Length; i++)
                if (string.Equals(_structuredSpecialBuffRows[i].CardId, id, StringComparison.Ordinal)) return _structuredSpecialBuffRows[i];
            return null;
        }

        static readonly HashSet<string> _structuredSpecialBuffDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredSpecialBuffDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredSpecialBuffDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning(SpLogTag + "白名单卡「" + cardId + "」的 truth/engine 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>36 格 criteria + 两张引用表逐格等于快照（本波全部行只用到 ta / friendlyUnits / includeMinions / chosenArmy / armyFilter / keywordFilter / selectFromChooseResolution）。</summary>
        static bool SpCriteriaMatchesRow(CardAbilitiesTruth.CriteriaDto c, StructuredSpecialBuffRow w)
        {
            if (c == null) return false;
            if (c.targetsAffected != w.Ta) return false;
            if (c.friendlyUnits != w.FriendlyUnits || c.enemyUnits != 0) return false;
            if (c.includeHero != 0 || c.includeMinions != w.IncludeMinions || c.includeSelf != 0) return false;
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0) return false;
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return false;
            if (c.chosenArmy != w.ChosenArmy || c.armyFilter != w.ArmyFilter || c.keywordFilter != w.KeywordFilter || c.excludeRace != 0) return false;
            if (c.traitsFilter != 0 || c.excludeTrait != 0 || c.conditionsFilter != 0 || c.excludeCondition != 0) return false;
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return false;
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return false;
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return false;
            if (c.spellType != 0 || c.selectFromChooseResolution != w.SelectFromChooseResolution) return false;
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return false;
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return false;
            return true;
        }

        /// <summary>运行期 engine 数据（cards_engine `enchantment` 列物化）必须仍有同一张模板的授予行：token / buffType12 / trigger0 / ta / ab0 / lg0 全等。</summary>
        static bool SpRuntimeGrantMatches(CardDef card, StructuredSpecialBuffRow w)
        {
            var rows = Enchantments.GrantedEnchantmentRowsOf(card);
            if (rows == null) return false;
            for (int i = 0; i < rows.Count; i++)
            {
                var g = rows[i];
                if (g == null) continue;
                if (string.Equals(g.TemplateCardId, w.TemplateId, StringComparison.Ordinal)
                    && g.BuffType == 12 && g.Trigger == 0 && g.TargetsAffected == w.Ta
                    && g.AbilityIndex == 0 && g.LogicIndex == 0)
                    return true;
            }
            return false;
        }

        /// <summary>B04 W5 严格形状闸：白名单卡 + live truth 逐字段等于审计快照 + 运行期 engine 授予行一致才 true；否则 false（整行旧路）。</summary>
        static bool TryGetStructuredSpecialBuffPlan(CardDef card, out StructuredSpecialBuffPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredSpecialBuffRow(card.Id);
            if (w == null) return false;
            if (w.Expiry != SpPerm && w.Expiry != SpUntilEndOfTurn) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredSpecialBuffDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredSpecialBuffDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredSpecialBuffDrift(card.Id, "ability 头字段漂移 trig=" + ab.trigger + " tv=" + ab.triggerValue + " prio=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice); return false; }
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
            { NoteStructuredSpecialBuffDrift(card.Id, "ability 级 criteria 非空（带闸门的行不归本表）"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredSpecialBuffDrift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredSpecialBuffDrift(card.Id, "logic[0] 空"); return false; }
            if (lg.chosenAbility != 30) { NoteStructuredSpecialBuffDrift(card.Id, "ca 漂移 " + lg.chosenAbility + "（本波只做 ca30 buffOthers）"); return false; }
            if (lg.playersAffected != 0) { NoteStructuredSpecialBuffDrift(card.Id, "playersAffected 漂移 " + lg.playersAffected); return false; }
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
            { NoteStructuredSpecialBuffDrift(card.Id, "fm/chance/checkIfCasterInPlay 非零（fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay + "）"); return false; }
            if (!TruthCriteriaAbsent(lg.multiplier)) { NoteStructuredSpecialBuffDrift(card.Id, "multiplier 非空（动态倍率不归本波）"); return false; }
            if (!SpCriteriaMatchesRow(lg.targetCriteria, w)) { NoteStructuredSpecialBuffDrift(card.Id, "targetCriteria 与快照不一致"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredSpecialBuffDrift(card.Id, "附带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null) { NoteStructuredSpecialBuffDrift(card.Id, "buff 空"); return false; }
            if (b.buffType != 12) { NoteStructuredSpecialBuffDrift(card.Id, "buffType=" + b.buffType + "（本波只做 enchantment=12）"); return false; }
            if (!string.Equals(b.effectText ?? "", w.EffectText ?? "", StringComparison.Ordinal)) { NoteStructuredSpecialBuffDrift(card.Id, "effectText 漂移 " + (b.effectText ?? "null")); return false; }
            if (!string.IsNullOrEmpty(b.effectName)) { NoteStructuredSpecialBuffDrift(card.Id, "effectName 非空 " + b.effectName); return false; }
            if (b.enchantment == null || b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != w.PathId)
            { NoteStructuredSpecialBuffDrift(card.Id, "enchantment PPtr 漂移 path=" + (b.enchantment == null ? "null" : b.enchantment.m_PathID.ToString()) + " ≠ " + w.PathId); return false; }
            int wantEnd = w.Expiry == SpUntilEndOfTurn ? 1 : 0;
            if (b.untilEndOfTurn != wantEnd || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredSpecialBuffDrift(card.Id, "until* 旗标与快照不一致（end=" + b.untilEndOfTurn + " playerStart=" + b.untilPlayerTurnStart + "）"); return false; }
            if (b.extrinsic != 0 || b.extrinsicVariable != 0) { NoteStructuredSpecialBuffDrift(card.Id, "extrinsic/extrinsicVariable 非零"); return false; }
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0 || b.newRace != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredSpecialBuffDrift(card.Id, "permanentBuff/doNotStack/markOfChaos/daemonHost/mutation/newRace/triggerEnchantAnim 非零"); return false; }
            if (b.trait != 0 || b.traitValue != 0) { NoteStructuredSpecialBuffDrift(card.Id, "trait/traitValue 非零（buffType12 不落 addTrait）"); return false; }
            if (b.meleeAttackChange != w.MeleeAttackChange) { NoteStructuredSpecialBuffDrift(card.Id, "meleeAttackChange 漂移 " + b.meleeAttackChange + " ≠ " + w.MeleeAttackChange); return false; }
            if (b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0 || b.costChange != 0 || b.randomValueChange != 0)
            { NoteStructuredSpecialBuffDrift(card.Id, "夹带非快照数值变化"); return false; }
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.costValueOptions != 0)
            { NoteStructuredSpecialBuffDrift(card.Id, "valueOptions 非零（动态值不归本波）"); return false; }
            if (card.Cost != w.Cost) { NoteStructuredSpecialBuffDrift(card.Id, "运行期费用 " + card.Cost + " ≠ 快照 " + w.Cost); return false; }
            if (!SpRuntimeGrantMatches(card, w)) { NoteStructuredSpecialBuffDrift(card.Id, "运行期 engine 授予行（token/buffType12/trigger0/ta/ab/lg）与快照不一致或缺失"); return false; }
            plan = new StructuredSpecialBuffPlan { Row = w, Logic = lg, CardId = card.Id, TemplateId = w.TemplateId, Ta = w.Ta, Expiry = w.Expiry };
            return true;
        }

        /// <summary>战术正文入口 owner：白名单里的 10 张战术卡。</summary>
        internal static bool StructuredSpecialBuffOwnsTacticCard(CardDef card)
        {
            StructuredSpecialBuffPlan p;
            return TryGetStructuredSpecialBuffPlan(card, out p);
        }

        /// <summary>战术正文 body owner：与既有结构化战术 owner 同口径 —— chosen 带 Synapse 时让回旧路（旧突触复读）。</summary>
        internal static bool StructuredSpecialBuffOwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (!StructuredSpecialBuffOwnsTacticCard(card)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        /// <summary>truth ta120 friendlyHero 的本波战术行：原版自动取施放方督军，无需玩家点定（旧解析若误标需选目标也按 truth 放行）。</summary>
        internal static bool StructuredSpecialBuffTacticIsAutoAll(CardDef card, UnitState chosen)
        {
            StructuredSpecialBuffPlan p;
            if (!TryGetStructuredSpecialBuffPlan(card, out p) || p.Row == null || p.Row.Ta != 120) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            return true;
        }

        public static bool StructuredSpecialBuffOwnsTacticForTest(CardDef card) { return StructuredSpecialBuffOwnsTacticCard(card); }
        public static bool StructuredSpecialBuffOwnsTacticBodyForTest(CardDef card, UnitState chosen) { return StructuredSpecialBuffOwnsTacticBody(card, chosen); }
        public static bool StructuredSpecialBuffTacticIsAutoAllForTest(CardDef card, UnitState chosen) { return StructuredSpecialBuffTacticIsAutoAll(card, chosen); }
        public static int StructuredSpecialBuffPendingUntilEndForTest(UnitState u)
        {
            if (u == null || u.Instance == null || u.Instance.ActiveEffects == null) return 0;
            int n = 0;
            for (int i = 0; i < u.Instance.ActiveEffects.Count; i++)
            {
                var e = u.Instance.ActiveEffects[i];
                if (e != null && e.BuffType == 12 && e.UntilEndOfTurn) n++;
            }
            return n;
        }

        // ==========================================================================================
        //  目标解算（只在形状闸通过后调用）
        // ==========================================================================================
        static List<UnitState> SpResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredSpecialBuffPlan plan, string by)
        {
            var w = plan.Row;
            if (ctx == null || owner < 0 || owner > 1) return null;
            List<UnitState> targets;
            if (w.Ta == 120)
            {
                var hero = WarlordOfSide(ctx, owner);                       // G AbilityLogic__GetTargets.c:721-735：GetHero(thisCard.isPlayer)
                targets = new List<UnitState>(1);
                if (hero != null) targets.Add(hero);
            }
            else if (w.Ta == 30)
            {
                targets = new List<UnitState>(1);
                if (chosen != null) targets.Add(chosen);                   // G :192-207：ta30 只放玩家点定 targetCard
            }
            else return null;
            // G AbilityLogic__GetTargets.c:1101-1140：+0x80 旗标只看「当前选牌窗是否点定了一张」（null ⇒ 原样返回）。既有唯一消费端 CountEval。
            if (w.SelectFromChooseResolution != 0) targets = CountEval.ApplySelectFromChooseResolution(ctx, w.SelectFromChooseResolution, targets, by);
            return targets;
        }

        // ==========================================================================================
        //  落状态：原版 AddEffect case12 (0xc) → AddEnchantment → 既有 Enchantments.Attach（唯一挂载口）
        // ==========================================================================================
        /// <summary>把一行 truth buffType12 挂到一个目标身上。outer 的 untilEndOfTurn 写入 ActiveCardEffect.UntilEndOfTurn 供回合末 action61 扫描；其它 until* 不上（形状闸已拒）。</summary>
        static bool SpAttachEnchantment(BattleContext ctx, UnitState target, StructuredSpecialBuffPlan plan, int owner, string sourceName, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || target == null || target.Instance == null || target.Card == null) return false;
            var w = plan.Row;
            if (!target.IsAlive) { ctx.Log(by + "：「" + target.Name + "」已不在存活态 ⇒ 不挂附魔"); return false; }
            // G CardScript__AddEffect.c:159-170：残骸只收 buffType1(healthChange!=0) / buffType90；buffType12 整条拒收。
            if (target.IsRemnant && !target.IsLeavingRemnant)
            {
                ctx.Log(by + "：「" + target.Name + "」是残骸 —— 原版 CardScript__AddEffect.c:159-170 只放行 buffType90 addTraitRemnant / 带生命增减的 addStats；buffType12 整条不生效");
                return false;
            }
            CardDef tmpl = ctx.FindEnchantmentTemplate(plan.TemplateId);
            if (tmpl == null)
            {
                // 原版 CardScript__AddEnchantment.c:25-33：PPtr 取不到模板 ⇒ LogWarning + return（不挂、不抛）。
                ctx.Log("⚠️" + by + "：buffType12 指向的附魔模板 `" + plan.TemplateId + "` 在池与第二张表里都查不到 ⇒ 原版 CardScript__AddEnchantment.c:25-33 LogWarning + 不挂（本行 0 目标生效）");
                return false;
            }
            // 唯一挂载口：Enchantments.Attach（逐条复刻 AddEnchantment.c:22-91：令牌/流水号+1/两条 list 同插/激活 trait）。
            // trait 显式传 ""（原版外层 CardEffect.trait==0 → 无 trait；⛔ 传 null 会让 Attach 回落载体 EnchantTrait）。
            // acting=null：施放者是场外战术卡（无 UnitState）；outer permanentBuff=0；untilEndOfTurn 只在 GOF71 为真。
            var eff = Enchantments.Attach(ctx, target.Instance, tmpl, buffType: Enchantments.BuffTypeEnchantment,
                                          source: string.IsNullOrEmpty(sourceName) ? w.Name : sourceName,
                                          acting: null, trait: "", permanent: false, untilEndOfTurn: w.Expiry == SpUntilEndOfTurn);
            if (eff == null) { ctx.Log("⚠️" + by + "：Enchantments.Attach 拒收 ⇒ 本目标没挂上"); return false; }
            return true;
        }

        /// <summary>一行执行体：解算目标 → 逐目标 SpAttachEnchantment（全同步；限时由既有回合末 action61 → EnqueueEndOfTurnEffectRemovals → 本波 EnqueueSpecialBuffEndOfTurnEnchantmentRemovals 入队摘）。</summary>
        static int RunStructuredSpecialBuffRow(BattleContext ctx, int owner, CardDef card, StructuredSpecialBuffPlan plan, UnitState chosen, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || owner < 0 || owner > 1) return 0;
            var w = plan.Row;
            var targets = SpResolveTargets(ctx, owner, chosen, plan, by);
            if (targets == null) { ctx.Log(by + "：目标解算判不了 ⇒ 本行不结算（⛔ 不半执行）"); return 0; }
            string sourceName = w.Name ?? (card != null ? card.Name : w.CardId);
            int hit = 0;
            for (int i = 0; i < targets.Count; i++)
                if (SpAttachEnchantment(ctx, targets[i], plan, owner, sourceName, by)) hit++;
            string until = w.Expiry == SpUntilEndOfTurn ? "untilEndOfTurn(本回合结束撤)" : "permanent(无时长)";
            ctx.Log(by + "：`chosenAbility 30`（buffOthers · enchantment(12) 模板 " + plan.TemplateId + " · " + until
                  + "；结构化 B04 W5）⇒ 对 " + hit + "/" + targets.Count + " 个目标挂上附魔（owner=" + owner
                  + "；原版 `AbilityLogic__PlayAbility.c:1176-1220` + `CardScript__AddEffect.c:823-829` case12 + `CardScript__AddEnchantment.c:22-91`）");
            return hit;
        }

        /// <summary>战术正文的结构化 buffType12 挂接：owner=出牌方；chosen=玩家点定目标（ta120 行忽略）。</summary>
        internal static int RunStructuredSpecialBuffTacticBody(BattleContext ctx, int owner, CardDef card, UnitState chosen, string by)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return 0;
            StructuredSpecialBuffPlan plan;
            if (!TryGetStructuredSpecialBuffPlan(card, out plan)) return 0;
            StructuredSpecialBuffExecutionsForTest++;
            return RunStructuredSpecialBuffRow(ctx, owner, card, plan, chosen, by);
        }

        /// <summary>
        /// 战术/防御正文队列体的最外层分叉（EffectResolver.PlayTacticBodyDeferred 原调 W4 包装那一拍改调本方法）。
        /// 命中 B04 W5 → 结构化附魔挂接；未命中/漂移/chosen 带 Synapse → 原样转回 W4 ManaHand 包装（其再转 TraitBuff → … → 旧路）。
        /// </summary>
        internal static void RunTacticBodyOpsWithSpecialBuffOwner(BattleContext ctx, int p, CardDef card, CardInstance inst, List<EffectOp> ops, UnitState chosen,
                                                                   List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            if (StructuredSpecialBuffOwnsTacticBody(card, chosen))
            {
                RunStructuredSpecialBuffTacticBody(ctx, p, card, chosen, "结构化B04W5·" + (card != null ? (card.Id ?? card.Name) : "?") + "·tactic");
                return;
            }
            // 会话477合入：未命中本族先让 W6 Control 外层（其再转 ManaHand -> Trait -> Timed -> Cost -> 波1 -> B06 -> B02 -> 旧路）。
            RunTacticBodyOpsWithControlOwner(ctx, p, card, inst, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }

        // ==========================================================================================
        //  回合末到期：原版 CardScript__ClearEndOfTurnEffects.c:19-28（action61 → DelayedInstant → 逐条 SendRemoveEffect(effect,3)）
        //  既有 RuleCore.EnqueueEndOfTurnEffectRemovals 只扫限时 TempBuff；本波附魔记在 CardInstance.ActiveEffects（ActiveCardEffect.UntilEndOfTurn）。
        //  这里只多扫这一格，仍走 Enchantments.EnqueueRemove → Enchantments.Remove 唯一摘除口（两条 list 同摘 + EnchantmentRemoved 事件）。
        // ==========================================================================================
        internal static int EnqueueSpecialBuffEndOfTurnEnchantmentRemovals(BattleContext ctx)
        {
            if (ctx == null || ctx.Players == null) return 0;
            int queued = 0, due = 0;
            for (int pl = 0; pl < ctx.Players.Length; pl++)
            {
                var board = ctx.Players[pl] != null ? ctx.Players[pl].Board : null;
                if (board == null) continue;
                for (int s = 0; s < BoardSpec.Size; s++)
                {
                    var u = board[s];
                    var inst = u != null ? u.Instance : null;
                    if (inst == null || inst.ActiveEffects == null) continue;
                    int n = inst.ActiveEffects.Count;                 // 正序 = 原版 activeEffects 列表序；EnqueueRemove 此刻只入队不改表
                    for (int i = 0; i < n; i++)
                    {
                        var eff = inst.ActiveEffects[i];
                        if (eff == null || !eff.UntilEndOfTurn) continue;
                        due++;
                        if (Enchantments.EnqueueRemove(ctx, inst, eff, ActionPriority.DelayedInstant, "removeEffect:" + (eff.EnchantmentCard != null ? eff.EnchantmentCard.Name : "enchantment"))) queued++;
                    }
                }
            }
            if (due > 0)
                ctx.Log("（回合末：附魔层 " + due + " 条 untilEndOfTurn 记录到期 ⇒ 入队 " + queued + " 条逐条摘除动作 —— 原版 CardScript__ClearEndOfTurnEffects.c:19-28 的 activeEffects 扫描 → SendRemoveEffect(…, 3)）");
            return queued;
        }
    }
}
