// StructuredAbility_Pray655.cs — 会话486 · B486PRAY655「Sororitas · Pray(655) 23 行」表驱动挂载阶段家族 owner（窄口径收编旧近似）
//
// ── 范围（一个挂载阶段执行体 × 23 张真卡 × 每卡恰 1 条认领行；⛔ 无前缀/名字/关键词通配）──────────────
//   19 张严格同 canon（AbilityIndex 按真值：SOR26|0|0 · SOR6|0|0 · SOR5|0|0 · SOR30|0|0 · SOR34|0|0 · SOR15|0|0 · SOR18|0|0 · SOR29|0|0 ·
//     SOR20|0|0 · SOR25|0|0 · SOR13|0|0 · SOR24|0|0 · SOR17|0|0 · SOR37|0|0 · SOR35|0|0 · SOR65|1|0 · SOR1|1|0 · SOR2|1|0 · SOR3|1|0）
//   ＋ 4 张 PosVariant（只多休眠落位字段：SOR4|0|0 · SOR67|0|0 · SOR68|0|0 · SOR69|0|0；summon.createAtPos=14、moveToPos=14）。
//   row_uid = CardId|normal|AbilityIndex|LogicIndex（LogicIndex 恒 0）；23 张全部 Sororitas(cardArmy80) · 部队(cardType0)/督军(cardType10) ·
//   认领 trigger655 ability 的 logic[0]（chosenAbility=40 buffSelf；SOR1/2/3/65 的 655 在 abilities[1]，其余 20 张在 abilities[0]）。
//   truth 整卡 34 条 logic 行 = 认领 23 + 兄弟 11（talent46×4 · t660×2 · t180×1 · t605×4；不含 activeAbility 行）。
//   名字双列：SOR24 truth「Simulacrum Imperialis」/ 运行期 cards_engine「Simulacrum Celestian」；SOR37 truth「Triumph of Saint Katherine」/
//   运行期「Triumph of St. Katherine」；其余 21 张同名。表由 `wf_rulecard.py v0.7.1 scaffold SOR26 --owner Pray655 --family` 的 19 行草稿起步，
//   4 张 PosVariant 按 triage 手工并入（scaffold --family 按 pending 完整 canon 分簇，不含这 4 行）。canon 字面量由 GtCanonAbility/GtCanonLogic 逐字导出。
//
// ── 原版第一权威（G=d:/2/tools/decomp_full Ghidra 伪 C；本批逐段实读复核 triage §2）──────────────────────
//   · 谁触发：G AbilityLogic__PlayAbility.c:1838-1853（case 0x1ce=462）遍历 possibleTargets，逐目标 AddTriggerPray(bm,目标卡,abilityData.thisCard(+0x10),priority,1,0)。
//     G BattleManager__AddTriggerPray.c:28-31,80 构造 BattleAction(0x52) 入队；G BattleManager__ResolveTriggerPray.c:29 先判 IsInPlayOrDying，:217 对该卡
//     RawCardScript__OnTrigger(0x28f=655, this=acting=该卡,target=0) → :266 set_isPraying(该卡,1) → :314 BroadcastUnitPray（另发 TriggeredPray=660 给监听者，不属本行）。
//     ⇒ 655 是祈祷卡自己的被动：ctx 的 this/acting 都是祈祷者，target=null；不是任意友方响应者。
//   · ca40 buffSelf 读什么/给谁：G AbilityLogic__PlayAbility.c:1310-1376：只读 logic.buffEffect(+0x50)；GetNewInstanceOfThisEffect 克隆，enchantingCard(+0x18)=
//     abilityData.thisCard、originalIsPlayer(+0xa0)=isPlayer、baseEnchantmentCard(+0x98)=abilityData+0x28、extrinsic(+0x30)=(+0x40?true:+0x41)、+0x31=+0x41、
//     enchantmentCardId(+0xa4)=abilityData+0x4c；仅 possibleTargets 非空，系数=个数×multiplier 交 AdjustCardEffect（buffType15 不在数值折叠名单 ⇒ 零调整）；
//     仅 extrinsic 非零才 AlreadyContainsEffect 去重；最后 AddEffect(bm, target=abilityData.thisCard=施放者自身, eff, priority, checkIfCasterInPlay=logic+0x74,
//     casterCard=thisCard, block=abilityData+0x48)。⇒ 自施自挂一张；targetCriteria ta20 self 与之一致。
//   · AddEffect → AddEnchantment：G CardScript__AddEffect.c:826-829（case 0xc/0xf=12/15）→ CardScript__AddEnchantment(param_1,param_2)（case0x10 是 choiceEnchantment 另支）；
//     buffType15 本函数不施加 trait、不改数值。G CardScript__AddEnchantment.c:25-34 eff.enchantment(+0x88) 空则 LogWarning+return；:43-48 新 ActiveEnchantment{card=eff+0x88, id=bm.enchantmentsUsed(+0x4e4)} 后 UsedEnchantment 流水号+1；
//     :50-64 append 到 target+0x110 activeEnchantments；:69-88 同一 CardEffect append 到 target+0x108 activeEffects；:91 ActivateTraitsOnSummonOrEnchantment(target,0,1,0)。
//     ⇒ 每次无条件 append、无去重、不置 usedEnchantment（+0x92）；PE 模板 truth m_PathID=1528516720421242597 → 9218576f… 存在。
//   · 外层 trait=1185 pray 是 CardEffect 自带的 DefinedTrait 名（表现层状态框键）；旧 Enchantments.Attach 存 ActiveCardEffect.Trait（默认取载体 EnchantTrait="pray"）。
//   · 模板 9218576fd3e26554db5b4c239a36dbc7「Pray Enchantment」：运行期探测 Name=Pray Enchantment/Type=enchantment/IsEnchantment=True/CardType=20/Cost=2/Rarity=epic/
//     Faction=Sororitas/SpellType=0/EnchantTrait=""/WhileInPlayAnim=0；TriggerAbilityIndices = ab0lg0 trigger60 ca340 · ab1lg0 trigger31 ca60 · ab1lg1 trigger31 ca340；
//     abilityBuffs 3 行全 {buffType3,trait1170,traitValue2}=休眠残值（ca340/ca60 不读）。模板本体 PE 行为不在本 owner 改：仍由既有手写等价链
//     GrantPrayEnchantmentFaith / EnqueueRemovePray / ApplyDamage 承担（B115 对该模板整张让路）。
//
// ── 休眠/脏字段（只入形状闸，⛔ 不执行）────────────────────────────────────────────────────────────────────
//   · 外层 logic.summon.unitsToSummon=["f104d4c21abe84546abc9365d9eda8dd"]（=真卡 Righteous Repugnance，SOR3 天赋的合法召唤物）在 23 行 655 logic 里是 ca40 不读的模板污染；
//     19 行 createAtPos=moveToPos=0，SOR4/67/68/69 为 14/14（PosVariant）。旧卡面（SOR26「Give +1 Health to your units」等）与召唤无关。本 owner ⛔ 绝不 DeployFree/Spawn/ResolveSummon。
//   · logic.buff 之外的 damage/heal/manaBuff/handBuff/multiplier 全中性；ca40 的 furtherMultiplier 只喂 AdjustCardEffect（buffType15 无事发生）。
//   · SOR29 兄弟行 trigger180 ca60 的 buff 也写同一 PE 模板，但 ca60 只读 manaBuff；它是脏值，不是第二个挂载点（旧路也不挂；本 owner 只认 trigger655 行，⛔ 不因它多挂）。
//
// ── 旧路现状与热挂接（只改 RuleCore.cs 两处，各物理一行）──────────────────────────────────────────────────
//   · 旧路主入口 = 正文替代行动：UseAlternativeCore:12347-12366（u.Prayed=true; :12356 Enchantments.AttachPray(ctx,u); :12361 FireTriggerAt(ctx,u,"pray",p,slot);
//     :12366 BroadcastWhen(Prays)）。AttachPray（Enchantment.cs:755）幂等（FindPray 有则直接返回那一条），否则 FindPrayCard→Attach(buffType15)，是旧路
//     对 truth 655 行的硬编码等价实现（不校验 truth 形状/token/模板引用）。
//   · 另一入口 UseActiveAbilityCore ca462 分支（RuleCore.cs:15828-15839）：FireTriggerAt(pray) → Prayed=true → BroadcastWhen(Prays)，旧路不调 AttachPray（挂载缺位）。
//   · 热挂接①：UseAlternativeCore:12356 `Enchantments.AttachPray(ctx,u)` → `if (!StructuredPray655Owns(ctx,u)) Enchantments.AttachPray(ctx,u)`（仅把旧直挂让位；
//     Prayed/事件/经济/正文 ops/广播一字不动）。Owns 与执行体同一份判定（含模板闸）；非白名单/任一漂移/模板不符 ⇒ 旧直挂原样恰一次。
//   · 热挂接②：FireTriggerAt 入口（函数体第一条，取 ops 之前）调 `TryExecuteStructuredPray655(ctx,u,keyword,only,opsOverride)`——挂载阶段 side-hook：
//     只对 only==null ∧ opsOverride==null ∧ keyword=="pray" 的白名单全闸命中者挂 PE。**它不 early-return、不进 StructuredPilotOwnsKeyword OR 链、不算 structuredPilotOwned**：
//     旧正文 ops（SOR的 `Pray: …` 可见效果，如 SOR6 对敌 2 伤 / SOR15 得 Shield / SOR26 给友军 +1 血）仍由 FireTriggerDeferred 原样 ResolveOps；EvtKind.Trigger / 日志 /
//     When … triggers pray / BroadcastWhen(Prays) / 兄弟行（talent46、t660、t180、t605、active ca30）全部照旧。对 UseAlternativeCore 的合法白名单卡，旧直挂已让位 ⇒ 本 hook 唯一挂一次；
//     对 active ca462 路，本 hook 补上原版 OnTrigger655 应挂的那一张；对其它 FireTriggerAt(pray) 调用同为挂载兜底。Enchantments.Matching(u,"pray") 不匹配 PE（模板触发只有 60/31），不会因先挂而多派发。
//   · 旧路触发器：L0/A011/A012 既有附魔层；本 owner 只调用既有 `Enchantments.AttachPray(ctx,u)`，⛔ 不改 Enchantment.cs / AttachPray / Attach / 模板手写结算 / 旧正文 ops / 既有 owner 表。
//
// ── 形状闸（StructuredPray655Evaluate；任一漂移 ⇒ kit.Drift(reason) → false：零挂载、零计数、旧路整条接手）──────────────
//   ① 白名单按 card.Id 精确匹配 23 项；非白名单直接 false（不记 DriftRejects）。
//   ② live truth 整卡严格快照 OwnerTruthGate.CanonExact(card.Id, w.Truth)（34 行全锁：多/少 ability、多/少 logic、任一字段漂移都拒）。
//   ③ truth 显式逐项复核：tc.cardType==w.CardType、name==w.TruthName、hasActiveAbility==1、hasAlternativeAbility==0、targeted==0、cardTraits 含 pray _trait1185 _traitValue0；
//      abilities.Length==AbilityCount、trigger655 恰 1 条且在 AbilityIndex；认领 ability：trigger655/tv0/priority DTO0(=原版默认1 Instant)/ctx0/rac0、acting/target/board/multiCount criteria 全中性、
//      canon=="trigger=655"、logic 恰 1 条；logic：chosenAbility==40、pa0、fm0、chance0、checkIfCasterInPlay0、multiplier 中性、damage/heal/handBuff/manaBuff 中性（全零/缺席对象视中性，⛔ 不拿 !=null）；
//      buff 恰 {buffType15,trait1185,enchantment m_PathID=1528516720421242597 (m_FileID0)} 其余属性/数值/时限/extrinsic/doNotStack/permanentBuff/…/文本全 0/空；
//      targetCriteria 恰 {targetsAffected=20} 其余格全 0、两数组空、countCriteria 缺席/全零（playerTurn 缺席哨兵 0/-1 视中性；canon 仍逐字比对）；
//      summon 恰 unitsToSummon=[f104…]、isForEnemy/summonAllTargets/chooseCardInPlay/keepEffects/shouldRemoveFromCemetery==0、createAtPos/moveToPos==w.CreateAtPos/w.MoveToPos（19 行 0/0、4 变体 14/14）。
//   ④ 运行期投影逐格（只读 CardDef/CardDatabase，实测见 _tmp_view/s486_pray/probe/summary.txt）：CardType==w.CardType、IsUnit、Type==unit/hero、Name==w.RuntimeName、Cost==w.Cost、
//      Faction=="Sororitas"、Rarity==w.Rarity、Targeted==0、HasActiveAbility==1、EnchantTrait=="pray"；TriggerAbilityRowsOf(655) 恰 1 行且 Ab==w.AbilityIndex,Lg0,Trigger655,TriggerValue0,Ca40,Pa0
//      （普通卡行 Ta/Fm/Mult 恒 -1 是 mapper 未填哨兵，⛔ 不读作语义）；AbilityTargetCriteriaAt(ab,0)：PlayerTurn==-1(Unknown 哨兵) ∧ TargetsAffected==20 ∧ 其余格全 0、两数组空；
//      Conditions 非 null 且 0 行；AbilityTargetConditionAt(ab,0) 中性（null 或 cond0/ex false）；AbilityDamageAt(ab,0) 非 null 且 Ab=ab,Lg0,Min/Max/Type/ValueOptions 全 0；
//      AbilityHealAt/AbilityManaBuffAt 无正载荷；MutationTypeAt(ab,0)==0；AbilitySummonAt(ab,0) ids==[f104…]、CreateAtPos/MoveToPos==w、其余旗标 0（只核休眠形状，⛔ 不施放）；
//      CardDatabase.AbilityBuffsOf(card) 中 (Ab==ab,Lg0,!IsHandBuff) 恰 1 条且恰 {BuffType15,Trait1185} 其余载荷/时限/extrinsic/doNotStack/附魔指向全 0（PlayersAffected/LimitedUses/NumberOfUses/Criteria 是 handBuff 专用哨兵，at=buffEffect 行不读；
//      SOR29 另有 (Ab=1,Lg0,BuffType15,Trait1185) 兄弟脏行、SOR26/34/37/67 等另有 Ab!=ab 行 ⇒ 不经本闸也不执行）；CardDatabase.EnchantmentGrantsOf(id) 中 Trigger==655 的行恰 1 条且
//      SourceCardId==id、TemplateCardId==921857…、BuffType15、TargetsAffected20、ChosenAbility40、AbilityIndex==ab、LogicIndex==0（SOR29 另有 Trigger180/ChosenAbility60 脏授予行：不拒整卡、也不执行）。
//      priority 运行期无独立投影列 ⇒ 只在 truth DTO 核，不伪造读数。其它兄弟行运行期投影不归本 owner（truth 整卡快照已锁 truth 侧）。
//   ⑤ 模板闸：ctx.FindEnchantmentTemplate(921857…) 非 null、Id==常数、IsEnchantment、CardType==20、Name=="Pray Enchantment"，且 ReferenceEquals(Enchantments.FindPrayCard(ctx),tmpl)
//      （拒绝仅按名字兜底到别的对象；模板缺失/走偏 ⇒ Drift("template…") 不伪造）。模板三条 abilityBuffs/触发方式由断言 DATA 固定，不在运行时重写其执行器。
//
// ── 执行体（命中白名单+全部闸；先完成全部无副作用校验，最后才挂）────────────────────────────────────────────
//   kit.Inc("executions") → 已有 Enchantments.FindPray(u) != null ⇒ kit.Inc("alreadyPresent")、return true（继承旧 AttachPray 幂等：不追加第二条、流水号不动；原版 AddEnchantment 每次 append 的差异见下）；
//   → 否则调既有 Enchantments.AttachPray(ctx,u)：返回 null（如 u.Instance==null）⇒ kit.Inc("declined")；返回模板实例（Card.Id==921857…）⇒ kit.Inc("attachments")。
//   原则：不掷随机、不改 StatMod/Trait/HP/Hand/Deck/Diamond、不写 PersistentEffects、不造第二条日志——Attach 自己的「附魔层：把「Pray Enchantment」挂到…」是唯一新增/原生日志。
//
// ── 已知偏差（继承旧路，本批 ⛔ 不修；均不宣称逐字原版）────────────────────────────────────────────────────
//   (a) 幂等 vs 追加：同卡第二次祈祷（摘除前）旧 AttachPray 早退只一条；原版 AddEnchantment 每次 append，会叠两条 PE。本 owner 走 AttachPray ⇒ 同旧幂等，EngineX13 合成卡口径不变。
//   (b) 时点/顺序：旧路 u.Prayed=true 与挂载同步发生在动作/正文解析前；原版 OnTrigger655 只入队 AddEffect，挂载在后续动作出队，isPraying 在 OnTrigger 返回后置。常见路径终态同、逐步广播顺序未对齐。
//   (c) 模板 PE 手写结算近似（GrantPrayEnchantmentFaith 扫描面/次序、EnqueueRemovePray 排队、吸收/0伤不摘、疲劳仅督军、重复副本只加一次信仰/摘一条、其余摘除路径）全部原样。
//   (d) 旧正文可见 Pray 效果（+1 血/治疗/伤害/部署/抽牌等）由 Desc 旧解析 ops 执行，对应 truth activeAbilityLogic 行；不属 655 行，本 owner 不收编也不抑制。
//   (e) 旧路以「旧正文可解析」当替代行动资格（SOR13 裸写 Pray 经 BareBodyKeyword 还原）；本 owner 不改入口资格。
//   (f) 运行期兄弟行（非认领 ability 的 projected criteria/buff/summon 等）未逐项入闸；truth 整卡快照已锁全部 34 行。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string Pray655Tag = "B486PRAY655";
        internal const string Pray655Location = "SOR 23 rows trigger655 (abilities[AbilityIndex].logic[0])";
        const int Pray655TriggerNumber = 655;
        const int Pray655CaBuffSelf = 40;
        const int Pray655TaSelf = 20;
        const int Pray655BuffTypeSingleUse = 15;
        const int Pray655TraitPray = 1185;
        const int Pray655PriorityExportedDefault = 0;   // DTO 缺席哨兵；原版 AbilityData.priority 默认 1 (Instant)，见文件头
        const int Pray655AbilityContextNormal = 0;
        const long Pray655TemplatePathId = 1528516720421242597L;
        const string Pray655TemplateId = Enchantments.PrayEnchantmentCardId;
        const string Pray655TemplateName = Enchantments.PrayEnchantmentName;
        const int Pray655TemplateCardType = 20;
        const string Pray655DormantSummonId = "f104d4c21abe84546abc9365d9eda8dd";
        const string Pray655Faction = "Sororitas";
        const string Pray655EnchantTrait = "pray";
        const int Pray655VariantPos = 14;
        const string Pray655AbilityCanon = "trigger=655";

        sealed class StructuredPray655Row
        {
            public string CardId, TruthName, RuntimeName, Rarity, Faction;
            public int Cost, CardType, AbilityIndex, AbilityCount, CreateAtPos, MoveToPos;
            public OwnerTruthRowSpec[] Truth;
            public bool PosVariant { get { return CreateAtPos == Pray655VariantPos && MoveToPos == Pray655VariantPos; } }
            public string Variant { get { return PosVariant ? "PosVariant" : "Canon19"; } }
        }

        sealed class StructuredPray655Plan
        {
            public StructuredPray655Row Row;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId;
        }

        /// <summary>Editor 只读快照（DATA 断言用；不参与规则）。</summary>
        public sealed class Pray655Snapshot
        {
            public string CardId, TruthName, RuntimeName, Rarity, Faction, Variant, ClaimedRowUid, TruthAbilityCanon, TruthLogicCanon;
            public int Cost, CardType, AbilityIndex, AbilityCount, TruthRowCount, CreateAtPos, MoveToPos;
        }

        // 审计快照：前 19 行由 wf_rulecard.py v0.7.1 `scaffold SOR26 --owner Pray655 --family` 生成（整卡 truth，GtCanonAbility/GtCanonLogic 同源）；
        // 末 4 行（SOR4/SOR67/SOR68/SOR69，PosVariant）按 triage 手工并入，canon 由同一 GtCanon 函数从 live truth 导出。⛔ 别手改 canon 字面量。
        static readonly StructuredPray655Row[] _structuredPray655Rows =
        {
            new StructuredPray655Row {
                CardId = "SOR26", TruthName = "Aestred-Thurga", RuntimeName = "Aestred-Thurga", Rarity = "legendary", Cost = 5, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 2, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                    new OwnerTruthRowSpec(1, 0, "actingCardCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;includeSelf=1;targetsAffected=10;trigger=660", "buff=buffType=3;trait=80;chosenAbility=30;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=80"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR6", TruthName = "Battle Sister Gunner", RuntimeName = "Battle Sister Gunner", Rarity = "rare", Cost = 2, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR5", TruthName = "Battle Sister", RuntimeName = "Battle Sister", Rarity = "common", Cost = 2, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR30", TruthName = "Celestian Sacresant", RuntimeName = "Celestian Sacresant", Rarity = "rare", Cost = 6, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR34", TruthName = "Celestian Superior", RuntimeName = "Celestian Superior", Rarity = "epic", Cost = 7, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 2, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                    new OwnerTruthRowSpec(1, 0, "trigger=605;triggerValue=6", "buff=armourChange=1;buffType=1;chosenAbility=70;damage=maxDamage=1;minDamage=1;furtherMultiplier=1;summon=createAtPos=14;moveToPos=14;unitsToSummon=[\"SOR15\"];targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR15", TruthName = "Celestian", RuntimeName = "Celestian", Rarity = "rare", Cost = 3, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR18", TruthName = "Dialogus", RuntimeName = "Dialogus", Rarity = "epic", Cost = 4, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR29", TruthName = "Ephrael Stern", RuntimeName = "Ephrael Stern", Rarity = "epic", Cost = 6, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 2, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                    new OwnerTruthRowSpec(1, 0, "actingCardCriteria=targetsAffected=20;trigger=180", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=60;manaBuff=createMana=1;faithMana=1;friendlyPlayer=1;manaAmount=1;playersAffected=10;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR20", TruthName = "Hospitaller", RuntimeName = "Hospitaller", Rarity = "common", Cost = 4, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR25", TruthName = "Imagifier", RuntimeName = "Imagifier", Rarity = "epic", Cost = 5, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR13", TruthName = "Simulacrum Bearer", RuntimeName = "Simulacrum Bearer", Rarity = "common", Cost = 3, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR24", TruthName = "Simulacrum Imperialis", RuntimeName = "Simulacrum Celestian", Rarity = "epic", Cost = 5, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR17", TruthName = "Sister Superior", RuntimeName = "Sister Superior", Rarity = "common", Cost = 4, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR37", TruthName = "Triumph of Saint Katherine", RuntimeName = "Triumph of St. Katherine", Rarity = "legendary", Cost = 9, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 2, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                    new OwnerTruthRowSpec(1, 0, "actingCardCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;includeSelf=1;targetsAffected=10;trigger=660", "buff=armourChange=1;buffType=1;chosenAbility=30;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=80"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR35", TruthName = "Immolator", RuntimeName = "Immolator", Rarity = "common", Cost = 8, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR65", TruthName = "Celestian Sacresant Aveline", RuntimeName = "Celestian Sacresant Aveline", Rarity = "legendary", Cost = 2, CardType = 10, Faction = "Sororitas", AbilityIndex = 1, AbilityCount = 2, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=46", "chosenAbility=100;summon=unitsToSummon=[\"e01f4d54e8a474d96b5a1167cc28eebf\"]"),
                    new OwnerTruthRowSpec(1, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR1", TruthName = "Erika Luminas", RuntimeName = "Erika Luminas", Rarity = "rare", Cost = 2, CardType = 10, Faction = "Sororitas", AbilityIndex = 1, AbilityCount = 2, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=46", "chosenAbility=100;summon=unitsToSummon=[\"8901e35c5de30eb48804da6651cfb132\"]"),
                    new OwnerTruthRowSpec(1, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR2", TruthName = "Junith Eruita", RuntimeName = "Junith Eruita", Rarity = "epic", Cost = 2, CardType = 10, Faction = "Sororitas", AbilityIndex = 1, AbilityCount = 2, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=46", "chosenAbility=100;summon=unitsToSummon=[\"65cfec7d2bc719040b3b4b88622931b2\"]"),
                    new OwnerTruthRowSpec(1, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR3", TruthName = "Morvenn Vahl", RuntimeName = "Morvenn Vahl", Rarity = "legendary", Cost = 2, CardType = 10, Faction = "Sororitas", AbilityIndex = 1, AbilityCount = 2, CreateAtPos = 0, MoveToPos = 0,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=46", "chosenAbility=100;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"]"),
                    new OwnerTruthRowSpec(1, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR4", TruthName = "Sister Novitiate", RuntimeName = "Sister Novitiate", Rarity = "rare", Cost = 1, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 2, CreateAtPos = 14, MoveToPos = 14,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=createAtPos=14;moveToPos=14;unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                    new OwnerTruthRowSpec(1, 0, "trigger=605;triggerValue=3", "buff=buffType=1;enchantment=m_PathID=1528516720421242597;healthChange=1;chosenAbility=40;summon=createAtPos=14;moveToPos=14;unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR67", TruthName = "Sacred Rose Sister", RuntimeName = "Sacred Rose Sister", Rarity = "rare", Cost = 2, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 3, CreateAtPos = 14, MoveToPos = 14,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=createAtPos=14;moveToPos=14;unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                    new OwnerTruthRowSpec(1, 0, "trigger=605;triggerValue=2", "buff=buffType=1;meleeAttackChange=1;rangeAttackChange=1;chosenAbility=40;targetCriteria=targetsAffected=20"),
                    new OwnerTruthRowSpec(2, 0, "trigger=605;triggerValue=4", "buff=buffType=1;healthChange=1;chosenAbility=40;targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR68", TruthName = "Ministorum Priest", RuntimeName = "Ministorum Priest", Rarity = "common", Cost = 3, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 14, MoveToPos = 14,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=createAtPos=14;moveToPos=14;unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
            new StructuredPray655Row {
                CardId = "SOR69", TruthName = "Zephyrim Superior", RuntimeName = "Zephyrim Superior", Rarity = "common", Cost = 5, CardType = 0, Faction = "Sororitas", AbilityIndex = 0, AbilityCount = 1, CreateAtPos = 14, MoveToPos = 14,
                Truth = new OwnerTruthRowSpec[]
                {
                    new OwnerTruthRowSpec(0, 0, "trigger=655", "buff=buffType=15;enchantment=m_PathID=1528516720421242597;trait=1185;chosenAbility=40;summon=createAtPos=14;moveToPos=14;unitsToSummon=[\"f104d4c21abe84546abc9365d9eda8dd\"];targetCriteria=targetsAffected=20"),
                },
            },
        };

        static readonly OwnerAuditKit _pray655Kit = new OwnerAuditKit(Pray655Tag, "Pray655", "executions", "attachments", "alreadyPresent", "declined");

        /// <summary>认领立即 +1（白名单+全闸命中即计，含最终 AttachPray 返回 null 的 declined 分支）；只增；Reset 仅供断言。</summary>
        public static int StructuredPray655ExecutionsForTest { get { return _pray655Kit.Get("executions"); } }
        /// <summary>本 owner 调 Enchantments.AttachPray 后新建并挂上一条 Pray Enchantment 的次数。</summary>
        public static int StructuredPray655AttachmentsForTest { get { return _pray655Kit.Get("attachments"); } }
        /// <summary>命中时身上已有 PE（继承 AttachPray 幂等，不追加第二条、流水号不动）的次数。</summary>
        public static int StructuredPray655AlreadyPresentForTest { get { return _pray655Kit.Get("alreadyPresent"); } }
        /// <summary>命中且无既有 PE、但 AttachPray 返回 null 的次数（例如 UnitState.Instance==null；AttachPray 自己已出声）。</summary>
        public static int StructuredPray655DeclinedForTest { get { return _pray655Kit.Get("declined"); } }
        /// <summary>白名单卡命中但 truth/运行期投影/模板漂移被拒（整条回落旧路）的累计次数。</summary>
        public static int StructuredPray655DriftRejectsForTest { get { return _pray655Kit.DriftRejects; } }
        public static string StructuredPray655CountersForTest { get { return _pray655Kit.CountersText(); } }

        /// <summary>清零全部计数与漂移记账（仅供 Editor 断言；不参与游戏逻辑）。</summary>
        public static void ResetStructuredPray655ForTest() { _pray655Kit.Reset(); }

        public static int StructuredPray655FamilyCountForTest { get { return _structuredPray655Rows.Length; } }
        public static string[] StructuredPray655IdsForTest()
        {
            var ids = new string[_structuredPray655Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredPray655Rows[i].CardId;
            return ids;
        }
        public static Pray655Snapshot[] StructuredPray655SnapshotsForTest()
        {
            var a = new Pray655Snapshot[_structuredPray655Rows.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var w = _structuredPray655Rows[i];
                OwnerTruthRowSpec claimed = null;
                for (int k = 0; k < w.Truth.Length; k++) if (w.Truth[k].AbilityIndex == w.AbilityIndex && w.Truth[k].LogicIndex == 0) { claimed = w.Truth[k]; break; }
                a[i] = new Pray655Snapshot
                {
                    CardId = w.CardId, TruthName = w.TruthName, RuntimeName = w.RuntimeName, Rarity = w.Rarity, Faction = w.Faction, Variant = w.Variant,
                    ClaimedRowUid = w.CardId + "|normal|" + w.AbilityIndex + "|0",
                    Cost = w.Cost, CardType = w.CardType, AbilityIndex = w.AbilityIndex, AbilityCount = w.AbilityCount, TruthRowCount = w.Truth.Length,
                    CreateAtPos = w.CreateAtPos, MoveToPos = w.MoveToPos,
                    TruthAbilityCanon = claimed == null ? null : claimed.AbilityCanon, TruthLogicCanon = claimed == null ? null : claimed.LogicCanon,
                };
            }
            return a;
        }

        /// <summary>生成器产物中的认领行索引（供断言 DATA 逐行核）：row_uid = CardId|normal|AbilityIndex|LogicIndex。</summary>
        public static string[] StructuredPray655ClaimedRowIdsForTest()
        {
            var ids = new string[_structuredPray655Rows.Length];
            for (int i = 0; i < ids.Length; i++) { var w = _structuredPray655Rows[i]; ids[i] = w.CardId + "|normal|" + w.AbilityIndex + "|0"; }
            return ids;
        }

        static StructuredPray655Row FindStructuredPray655Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredPray655Rows.Length; i++)
                if (string.Equals(_structuredPray655Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredPray655Rows[i];
            return null;
        }

        // ==========================================================================================
        //  truth 显式逐项复核（canonical 整卡闸之外再逐格写明；全部只读 DTO）
        // ==========================================================================================
        /// <summary>认领 logic.buff 形状恰为 {buffType=15 singleUseEnchantment, trait=1185 pray, enchantment→PE m_PathID}；其余所有标量 0/空。休眠/辅助字段只核形状。</summary>
        static bool Pray655TruthBuffExact(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return false;
            if (b.buffType != Pray655BuffTypeSingleUse || b.trait != Pray655TraitPray) return false;
            if (b.traitValue != 0 || b.newRace != 0) return false;
            if (b.meleeAttackChange != 0 || b.meleeAttackValueOptions != 0 || b.rangeAttackChange != 0 || b.rangeAttackValueOptions != 0
                || b.armourChange != 0 || b.armourValueOptions != 0 || b.healthChange != 0 || b.healthValueOptions != 0
                || b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return false;
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return false;
            if (b.extrinsic != 0 || b.extrinsicVariable != 0 || b.triggerEnchantAnim != 0) return false;
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return false;
            if (b.enchantment == null || b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != Pray655TemplatePathId) return false;
            return true;
        }

        /// <summary>truth logic.targetCriteria 全格：恰 {targetsAffected=20}（ta20 self）；其余数值格全 0、两数组空、countCriteria 缺席/全零。playerTurn 缺席哨兵 0/-1 视中性（live=0，且整卡 canon 仍逐字锁）。</summary>
        static bool Pray655TruthTargetCriteriaExact(CardAbilitiesTruth.CriteriaDto d)
        {
            if (d == null) return false;
            if (d.targetsAffected != Pray655TaSelf) return false;
            if (d.playerTurn != 0 && d.playerTurn != -1) return false;
            if (d.countOptions != 0 || d.triggerIf != 0 || d.referenceValue != 0) return false;
            if (d.friendlyUnits != 0 || d.enemyUnits != 0 || d.includeHero != 0 || d.includeMinions != 0 || d.includeSpells != 0 || d.includeWhispers != 0
                || d.includeWeapons != 0 || d.includeRemnants != 0 || d.includeHeroParts != 0 || d.includeSelf != 0) return false;
            if (d.excludeNotSelf != 0 || d.excludeSimilarCards != 0 || d.excludeTargetted != 0 || d.excludeFriendlyHero != 0 || d.excludeEnemyHero != 0) return false;
            if (d.chosenArmy != 0 || d.armyFilter != 0 || d.keywordFilter != 0 || d.excludeRace != 0 || d.traitsFilter != 0) return false;
            if (d.conditionsFilter != 0 || d.excludeTrait != 0 || d.excludeCondition != 0 || d.maxTargets != 0 || d.targetSelectMethod != 0) return false;
            if (d.attackFilter != 0 || d.attackFilterOption != 0 || d.currentHealthFilter != 0 || d.currentHealthFilterOption != 0) return false;
            if (d.manaCostFilter != 0 || d.manaCostFilterOption != 0 || d.rarityFilter != 0 || d.rarityFilterOption != 0 || d.spellType != 0 || d.selectFromChooseResolution != 0) return false;
            if (d.filterSpecificCards != null && d.filterSpecificCards.Length > 0) return false;
            if (d.excludeEnchantments != null && d.excludeEnchantments.Length > 0) return false;
            if (d.countCriteria != null && !TruthCriteriaAbsent(d.countCriteria.ToCriteriaDto())) return false;
            return true;
        }

        /// <summary>truth logic.summon 只核形状（ca40 不读的休眠脏值）：恰 unitsToSummon=[f104…]，19 行其余全 0、4 变体 createAtPos=moveToPos=14，其余旗标全 0。⛔ 绝不施放。</summary>
        static bool Pray655TruthSummonExact(CardAbilitiesTruth.SummonDto sm, int cap, int mv)
        {
            if (sm == null) return false;
            if (sm.unitsToSummon == null || sm.unitsToSummon.Length != 1 || !string.Equals(sm.unitsToSummon[0], Pray655DormantSummonId, StringComparison.Ordinal)) return false;
            if (sm.isForEnemy != 0 || sm.summonAllTargets != 0 || sm.chooseCardInPlay != 0 || sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0) return false;
            if (sm.createAtPos != cap || sm.moveToPos != mv) return false;
            return true;
        }

        /// <summary>truth 显式复核：null=全符；非 null=漂移原因。</summary>
        static string Pray655TruthExplicitDrift(CardAbilitiesTruth.CardDto tc, StructuredPray655Row w)
        {
            if (tc.cardType != w.CardType) return "truth cardType=" + tc.cardType + "≠" + w.CardType;
            if (!string.Equals(tc.name, w.TruthName, StringComparison.Ordinal)) return "truth name=" + (tc.name ?? "null") + "≠" + w.TruthName;
            if (tc.hasActiveAbility != 1) return "truth hasActiveAbility=" + tc.hasActiveAbility + "≠1";
            if (tc.hasAlternativeAbility != 0) return "truth hasAlternativeAbility=" + tc.hasAlternativeAbility + "≠0";
            if (tc.targeted != 0) return "truth targeted=" + tc.targeted + "≠0";
            bool prayTrait = false;
            if (tc.cardTraits != null) for (int i = 0; i < tc.cardTraits.Length; i++) { var tr = tc.cardTraits[i]; if (tr != null && tr._trait == Pray655TraitPray && tr._traitValue == 0) prayTrait = true; }
            if (!prayTrait) return "truth cardTraits 缺 pray(1185)=0 静态特性";
            var abils = tc.abilities;
            if (abils == null || abils.Length != w.AbilityCount) return "truth abilities 条数=" + (abils == null ? "null" : abils.Length.ToString()) + "≠" + w.AbilityCount;
            int trig655 = 0;
            for (int a = 0; a < abils.Length; a++)
            {
                if (abils[a] == null) return "truth abilities[" + a + "] 为 null";
                if (abils[a].trigger == Pray655TriggerNumber) trig655++;
            }
            if (trig655 != 1) return "truth trigger655 ability 条数=" + trig655 + "≠1";
            if (w.AbilityIndex < 0 || w.AbilityIndex >= abils.Length) return "白名单 AbilityIndex 越界";
            var ab = abils[w.AbilityIndex];
            if (ab.trigger != Pray655TriggerNumber) return "认领 ability[" + w.AbilityIndex + "].trigger=" + ab.trigger + "≠655";
            if (ab.triggerValue != 0 || ab.priority != Pray655PriorityExportedDefault || ab.abilityContext != Pray655AbilityContextNormal || ab.randomAbilityChoice != 0)
                return "认领 ability 头漂移 tv=" + ab.triggerValue + " priority(DTO 缺席哨兵)=" + ab.priority + " ctx=" + ab.abilityContext + " rac=" + ab.randomAbilityChoice;
            string ca = GtCanonAbility(ab);
            if (!string.Equals(ca, Pray655AbilityCanon, StringComparison.Ordinal)) return "认领 ability canonical=[" + (ca ?? "null") + "]";
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria))
                return "认领 ability 级 acting/target/board/multiCount criteria 非中性";
            if (ab.logic == null || ab.logic.Length != 1) return "认领 ability.logic 条数=" + (ab.logic == null ? "null" : ab.logic.Length.ToString()) + "≠1";
            var lg = ab.logic[0];
            if (lg == null) return "认领 ability.logic[0]=null";
            if (lg.chosenAbility != Pray655CaBuffSelf) return "logic.chosenAbility=" + lg.chosenAbility + "≠40";
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
                return "logic pa/fm/chance/caster 非0 pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " chance=" + lg.chanceOfHappening + " caster=" + lg.checkIfCasterInPlay;
            if (!TruthCriteriaAbsent(lg.multiplier)) return "logic.multiplier 非中性";
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff))
                return "logic 夹带 damage/heal/handBuff/manaBuff 非中性载荷";
            if (!Pray655TruthBuffExact(lg.buff)) return "logic.buff 非恰 {buffType15,trait1185,enchantment=m_PathID=1528516720421242597} 或夹带属性/时限/extrinsic/文本/错误模板";
            if (!Pray655TruthTargetCriteriaExact(lg.targetCriteria)) return "logic.targetCriteria 非恰 {targetsAffected=20} 或夹带其它筛选/计数";
            if (!Pray655TruthSummonExact(lg.summon, w.CreateAtPos, w.MoveToPos)) return "logic.summon 形状漂移（期望 unitsToSummon=[f104…] createAtPos=" + w.CreateAtPos + " moveToPos=" + w.MoveToPos + " 其余旗标0）";
            return null;
        }

        // ==========================================================================================
        //  运行期投影闸（cards_engine v50 → CardDef/CardDatabase；全部只读）
        // ==========================================================================================
        static string Pray655RuntimeTargetCriteriaDrift(CardDef.CountSetSpec s)
        {
            if (s == null) return "runtime AbilityTargetCriteriaAt(ab,0)=null";
            if (s.PlayerTurn != CardDef.CountSetSpec.Unknown) return "crit.playerTurn=" + s.PlayerTurn + "≠-1(普通行 Unknown 哨兵)";
            if (s.TargetsAffected != Pray655TaSelf) return "crit.targetsAffected=" + s.TargetsAffected + "≠20(self)";
            if (s.ChosenArmy != 0 || s.ArmyFilter != 0 || s.KeywordFilter != 0 || s.TraitsFilter != 0) return "crit 夹带 army/keyword/traits 过滤";
            if (s.MaxTargets != 0 || s.TargetSelectMethod != 0) return "crit.maxTargets/targetSelectMethod 非0";
            if (s.AttackFilter != 0 || s.AttackFilterOption != 0 || s.CurrentHealthFilter != 0 || s.CurrentHealthFilterOption != 0
                || s.ManaCostFilter != 0 || s.ManaCostFilterOption != 0 || s.RarityFilter != 0 || s.RarityFilterOption != 0 || s.SpellType != 0) return "crit 夹带 attack/health/mana/rarity/spellType 过滤";
            if (s.FriendlyUnits != 0 || s.EnemyUnits != 0 || s.IncludeHero != 0 || s.IncludeMinions != 0 || s.IncludeSpells != 0 || s.IncludeWhispers != 0
                || s.IncludeWeapons != 0 || s.IncludeRemnants != 0 || s.IncludeHeroParts != 0 || s.IncludeSelf != 0) return "crit 夹带 friendly/enemy/include* 集合位";
            if (s.ExcludeNotSelf != 0 || s.ExcludeSimilarCards != 0 || s.ExcludeTargetted != 0 || s.ExcludeFriendlyHero != 0 || s.ExcludeEnemyHero != 0) return "crit 夹带 excludeNotSelf/Similar/Targetted/FriendlyHero/EnemyHero";
            if (s.ExcludeRace != 0 || s.ExcludeTrait != 0 || s.SelectFromChooseResolution != 0) return "crit 夹带 excludeRace/excludeTrait/selectFromChooseResolution";
            if (s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) return "crit.filterSpecificCards 非空";
            if (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0) return "crit.excludeEnchantments 非空";
            return null;
        }

        static bool Pray655RuntimeHealPayload(CardDef.AbilityHealSpec h)
        {
            return h != null && (h.Min > 0 || h.Max > 0 || h.ValueOptions > 0);
        }

        static bool Pray655RuntimeManaPayload(CardDef.AbilityManaBuffSpec m)
        {
            if (m == null) return false;
            return m.ManaAmount > 0 || m.FriendlyPlayer > 0 || m.EnemyPlayer > 0 || m.CreateMana > 0 || m.RefillMana > 0 || m.UntilEndOfTurn > 0
                || m.PsychicMana > 0 || m.PlasmaMana > 0 || m.SpiritStoneMana > 0 || m.FaithMana > 0 || m.QuestPoints > 0;
        }

        static string Pray655RuntimeSummonDrift(CardDef.AbilitySummonSpec sm, StructuredPray655Row w)
        {
            if (sm == null) return "runtime abilitySummon(ab,0)=null";
            if (sm.UnitsToSummon == null || sm.UnitsToSummon.Length != 1 || !string.Equals(sm.UnitsToSummon[0], Pray655DormantSummonId, StringComparison.Ordinal))
                return "runtime abilitySummon(ab,0).unitsToSummon 非恰 [f104…]";
            if (sm.CreateAtPos != w.CreateAtPos || sm.MoveToPos != w.MoveToPos)
                return "runtime abilitySummon(ab,0) 休眠落位漂移 cap=" + sm.CreateAtPos + " mv=" + sm.MoveToPos + " 期望 " + w.CreateAtPos + "/" + w.MoveToPos;
            if (sm.SummonAllTargets != 0 || sm.ChooseCardInPlay != 0 || sm.KeepEffects != 0 || sm.ShouldRemoveFromCemetery != 0 || sm.IsForEnemy != 0)
                return "runtime abilitySummon(ab,0) 旗标非中性";
            return null;
        }

        /// <summary>运行期 abilityBuffs 的 (ab,lg0,!handBuff) 唯一行：形状恰 buffType15/trait1185，其余载荷/时限/旗标/附魔指向全 0。
        /// PlayersAffected/LimitedUses/NumberOfUses/Criteria 是 handBuff 专用哨兵，at=buffEffect 行不读（同 Gof79/Unstable81 口径）。</summary>
        static bool Pray655RuntimeBuffRowOk(CardDatabase.AbilityBuffSpec b, int ab)
        {
            if (b == null) return false;
            if (b.Ab != ab || b.Lg != 0 || b.IsHandBuff) return false;
            if (b.BuffType != Pray655BuffTypeSingleUse || b.Trait != Pray655TraitPray) return false;
            if (b.TraitValue != 0 || b.NewRace != 0) return false;
            if (b.MeleeAttackChange != 0 || b.MeleeAttackValueOptions != 0 || b.RangeAttackChange != 0 || b.RangeAttackValueOptions != 0
                || b.ArmourChange != 0 || b.ArmourValueOptions != 0 || b.HealthChange != 0 || b.HealthValueOptions != 0
                || b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        /// <summary>运行期投影闸：null=逐格吻合；非 null=漂移原因（只读，不抛）。</summary>
        static string Pray655RuntimeProjectionDrift(CardDef card, StructuredPray655Row w)
        {
            if (card == null) return "runtime card=null";
            string wantType = w.CardType == 10 ? "hero" : "unit";
            if (card.CardType != w.CardType || !card.IsUnit || !string.Equals(card.Type, wantType, StringComparison.Ordinal))
                return "runtime 卡型漂移 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " type=" + (card.Type ?? "null") + " 期望 cardType=" + w.CardType + " type=" + wantType;
            if (!string.Equals(card.Name, w.RuntimeName, StringComparison.Ordinal)) return "runtime name=[" + (card.Name ?? "null") + "]≠[" + w.RuntimeName + "]";
            if (card.Cost != w.Cost) return "runtime cost=" + card.Cost + "≠" + w.Cost;
            if (!string.Equals(card.Faction, w.Faction, StringComparison.Ordinal)) return "runtime faction=[" + (card.Faction ?? "null") + "]≠[" + w.Faction + "]";
            if (!string.Equals(card.Rarity, w.Rarity, StringComparison.Ordinal)) return "runtime rarity=[" + (card.Rarity ?? "null") + "]≠[" + w.Rarity + "]";
            if (card.Targeted != 0) return "runtime targeted=" + card.Targeted + "≠0";
            if (card.HasActiveAbility != 1) return "runtime hasActiveAbility=" + card.HasActiveAbility + "≠1";
            if (!string.Equals(card.EnchantTrait, Pray655EnchantTrait, StringComparison.Ordinal)) return "runtime enchantTrait=[" + (card.EnchantTrait ?? "null") + "]≠pray";
            var rows = card.TriggerAbilityRowsOf(Pray655TriggerNumber);
            if (rows == null || rows.Length != 1) return "runtime TriggerAbilityRowsOf(655) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠1";
            var r = rows[0];
            if (r == null || r.Ab != w.AbilityIndex || r.Lg != 0 || r.Trigger != Pray655TriggerNumber || r.TriggerValue != 0 || r.Ca != Pray655CaBuffSelf || r.Pa != 0)
                return "runtime TriggerAbilityRowsOf(655)[0] 漂移 ab=" + (r == null ? "?" : r.Ab.ToString()) + " lg=" + (r == null ? "?" : r.Lg.ToString()) + " trig=" + (r == null ? "?" : r.Trigger.ToString()) + " tv=" + (r == null ? "?" : r.TriggerValue.ToString()) + " ca=" + (r == null ? "?" : r.Ca.ToString()) + " pa=" + (r == null ? "?" : r.Pa.ToString()) + " 期望 ab=" + w.AbilityIndex + " lg=0";
            int ab = w.AbilityIndex;
            string cd = Pray655RuntimeTargetCriteriaDrift(card.AbilityTargetCriteriaAt(ab, 0));
            if (cd != null) return cd;
            var conds = card.Conditions;
            if (conds == null) return "runtime unitConditions 未知/null";
            if (conds.Count != 0) return "runtime unitConditions 行数=" + conds.Count + "≠0";
            var tcm = card.AbilityTargetConditionAt(ab, 0);
            if (tcm != null && (tcm.Condition != 0 || tcm.Exclude)) return "runtime AbilityTargetConditionAt(ab,0) 模板字典值非中性";
            var d = card.AbilityDamageAt(ab, 0);
            if (d == null) return "runtime abilityDamage(ab,0)=null";
            if (d.Ab != ab || d.Lg != 0 || d.Min != 0 || d.Max != 0 || d.Type != 0 || d.ValueOptions != 0)
                return "runtime abilityDamage(ab,0) 非全0 ab=" + d.Ab + " lg=" + d.Lg + " min=" + d.Min + " max=" + d.Max + " type=" + d.Type + " opt=" + d.ValueOptions;
            if (Pray655RuntimeHealPayload(card.AbilityHealAt(ab, 0))) return "runtime abilityHeal(ab,0) 夹带正载荷";
            if (Pray655RuntimeManaPayload(card.AbilityManaBuffAt(ab, 0))) return "runtime abilityManaBuff(ab,0) 夹带正载荷";
            string sd = Pray655RuntimeSummonDrift(card.AbilitySummonAt(ab, 0), w);
            if (sd != null) return sd;
            if (card.MutationTypeAt(ab, 0) != 0) return "runtime abilityMutations(ab,0)=" + card.MutationTypeAt(ab, 0) + "≠0";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "runtime abilityBuffs 未知/null";
            int match = 0;
            for (int i = 0; i < buffs.Count; i++)
            {
                var b = buffs[i];
                if (b == null || b.Ab != ab || b.Lg != 0 || b.IsHandBuff) continue;
                match++;
                if (!Pray655RuntimeBuffRowOk(b, ab)) return "runtime abilityBuffs(ab,lg0,!hand) 形状漂移 buffType=" + b.BuffType + " trait=" + b.Trait + " traitValue=" + b.TraitValue + " pathId=" + b.EnchantmentPathId + " id=" + (b.EnchantmentId ?? "null");
            }
            if (match != 1) return "runtime abilityBuffs(ab,lg0,!hand) 行数=" + match + "≠1";
            var grants = CardDatabase.EnchantmentGrantsOf(card.Id);
            if (grants == null) return "runtime EnchantmentGrantsOf(id)=null";
            int g655 = 0;
            for (int i = 0; i < grants.Count; i++)
            {
                var g = grants[i];
                if (g == null) return "runtime EnchantmentGrantsOf[" + i + "]=null";
                if (g.Trigger != Pray655TriggerNumber) continue;   // 兄弟脏行（SOR29 trigger180 ca60）不归本族：不拒整卡、也不执行
                g655++;
                if (!string.Equals(g.SourceCardId, card.Id, StringComparison.Ordinal)) return "runtime grant.source=" + (g.SourceCardId ?? "null") + "≠" + card.Id;
                if (!string.Equals(g.TemplateCardId, Pray655TemplateId, StringComparison.Ordinal)) return "runtime grant.template=" + (g.TemplateCardId ?? "null") + "≠" + Pray655TemplateId;
                if (g.BuffType != Pray655BuffTypeSingleUse || g.TargetsAffected != Pray655TaSelf || g.ChosenAbility != Pray655CaBuffSelf || g.AbilityIndex != ab || g.LogicIndex != 0)
                    return "runtime grant(655) 漂移 buffType=" + g.BuffType + " ta=" + g.TargetsAffected + " chosen=" + g.ChosenAbility + " ab=" + g.AbilityIndex + " lg=" + g.LogicIndex;
            }
            if (g655 != 1) return "runtime EnchantmentGrantsOf Trigger655 行数=" + g655 + "≠1";
            return null;
        }

        /// <summary>模板闸（只读）：必须是真值模板对象本身，不许仅按名字兜底到别的附魔。null=通过；非 null=漂移原因。</summary>
        static string Pray655TemplateDrift(BattleContext ctx)
        {
            if (ctx == null) return "ctx=null";
            var tmpl = ctx.FindEnchantmentTemplate(Pray655TemplateId);
            if (tmpl == null) return "templateMissing：ctx.FindEnchantmentTemplate(" + Pray655TemplateId + ")=null";
            if (!string.Equals(tmpl.Id, Pray655TemplateId, StringComparison.Ordinal)) return "template.Id=" + (tmpl.Id ?? "null") + "≠" + Pray655TemplateId;
            if (!tmpl.IsEnchantment) return "template.Type=" + (tmpl.Type ?? "null") + " 非 enchantment";
            if (tmpl.CardType != Pray655TemplateCardType) return "template.CardType=" + tmpl.CardType + "≠20";
            if (!string.Equals(tmpl.Name, Pray655TemplateName, StringComparison.Ordinal)) return "template.Name=[" + (tmpl.Name ?? "null") + "]≠[" + Pray655TemplateName + "]";
            var viaAttach = Enchantments.FindPrayCard(ctx);
            if (!ReferenceEquals(viaAttach, tmpl)) return "Enchantments.FindPrayCard(ctx) 未指向同 id 模板对象（仅名字兜底/缺失/被别的附魔占名）";
            return null;
        }

        /// <summary>
        /// 纯判定核心（零副作用、不记 Drift/计数）：白名单 id → live truth 整卡 CanonExact → truth 显式逐格 → 运行期投影逐格。
        /// 非白名单/card==null ⇒ false 且 drift=null；白名单但任一闸不过 ⇒ false 且 drift=原因。
        /// </summary>
        static bool StructuredPray655Evaluate(CardDef card, out StructuredPray655Plan plan, out string drift)
        {
            plan = null; drift = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredPray655Row(card.Id);
            if (w == null) return false;
            string why;
            if (!OwnerTruthGate.CanonExact(card.Id, w.Truth, out why)) { drift = "truth整卡快照：" + why; return false; }
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) { drift = "truth 缺卡"; return false; }
            string td = Pray655TruthExplicitDrift(tc, w);
            if (td != null) { drift = "truth显式逐格：" + td; return false; }
            string rd = Pray655RuntimeProjectionDrift(card, w);
            if (rd != null) { drift = "运行期投影：" + rd; return false; }
            plan = new StructuredPray655Plan { Row = w, Truth = tc, Ability = tc.abilities[w.AbilityIndex], Logic = tc.abilities[w.AbilityIndex].logic[0], CardId = card.Id };
            return true;
        }

        /// <summary>只读所有权探针（仅供断言/漂移矩阵）：白名单 + truth 整卡闸 + truth 显式逐格 + 运行期投影。不读局面/模板、不触执行计数；漂移计 DriftRejects。</summary>
        public static bool StructuredPray655OwnsForTest(CardDef card)
        {
            StructuredPray655Plan plan; string drift;
            if (StructuredPray655Evaluate(card, out plan, out drift)) return true;
            if (drift != null) _pray655Kit.Drift(drift);
            return false;
        }

        /// <summary>只读所有权探针（含模板闸，同执行体判定）；不记 Drift/计数。</summary>
        public static bool StructuredPray655WillHandleForTest(BattleContext ctx, UnitState u)
        {
            return StructuredPray655Owns(ctx, u);
        }

        /// <summary>
        /// UseAlternativeCore:12356 旧直挂让位闸：与 TryExecuteStructuredPray655 完全同源（cardside 闸 + 模板闸），但纯只读、不记 Drift/计数。
        /// true ⇒ 旧 `Enchantments.AttachPray` 跳过，由随后的 FireTriggerAt 入口 owner 唯一挂一次；false ⇒ 旧直挂原样（非白名单/漂移/模板缺失或错位）。
        /// </summary>
        internal static bool StructuredPray655Owns(BattleContext ctx, UnitState u)
        {
            if (ctx == null || u == null || u.Card == null) return false;
            StructuredPray655Plan plan; string drift;
            if (!StructuredPray655Evaluate(u.Card, out plan, out drift)) return false;
            return Pray655TemplateDrift(ctx) == null;
        }

        // ==========================================================================================
        //  唯一执行入口（FireTriggerAt 入口 side-hook；只挂 PE，不吞旧正文 ops/信号/广播）
        // ==========================================================================================
        /// <summary>
        /// true = 本 owner 认领了 655 挂载（含 alreadyPresent / declined 分支）；false = 非 pray/附魔递归/opsOverride/非白名单/漂移/模板不符：零计数零挂载零状态变更。
        /// ⚠️ FireTriggerAt 调用方不因 true 而跳过旧正文结算——本 owner 只是挂载阶段 owner。
        /// </summary>
        internal static bool TryExecuteStructuredPray655(BattleContext ctx, UnitState u, string keyword, ActiveEnchantment only, List<EffectOp> opsOverride)
        {
            if (ctx == null || u == null || u.Card == null) return false;
            if (only != null || opsOverride != null) return false;
            if (!string.Equals(keyword, KeywordTable.Pray, StringComparison.Ordinal)) return false;
            StructuredPray655Plan plan; string drift;
            if (!StructuredPray655Evaluate(u.Card, out plan, out drift))
            {
                if (drift != null) _pray655Kit.Drift(drift);
                return false;
            }
            string td = Pray655TemplateDrift(ctx);
            if (td != null) return _pray655Kit.Drift(td);
            _pray655Kit.Inc("executions");
            if (Enchantments.FindPray(u) != null)
            {
                // 继承旧 AttachPray 幂等：已有 PE 直接返回那一条，不追加第二条、流水号不动（原版 AddEnchantment 无去重 append，见文件头已知偏差 a）。
                _pray655Kit.Inc("alreadyPresent");
                return true;
            }
            var attached = Enchantments.AttachPray(ctx, u);
            if (attached == null || attached.Card == null || !string.Equals(attached.Card.Id, Pray655TemplateId, StringComparison.Ordinal))
            {
                // AttachPray 自己已说明原因（Instance==null / 模板缺失）；模板闸已过 ⇒ 正常只剩载体实例缺失；⛔ 不伪造第二条日志。
                _pray655Kit.Inc("declined");
                return true;
            }
            _pray655Kit.Inc("attachments");
            return true;
        }
    }
}
