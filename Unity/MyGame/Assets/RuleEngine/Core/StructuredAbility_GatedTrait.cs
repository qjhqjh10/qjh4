// StructuredAbility_GatedTrait.cs — 会话 477 · W8：B04 buffType3「带 ability 级闸门的纯 addTrait」竖切执行体
//
// 范围（只读重算见 d:/4/_tmp_view/s477_battle/w8gate/{recompute.py,disposition.tsv,notes.md}）：
//   台账 ability_rows_v50.tsv 的 B04_trait_special_buff 待批 287 行 → buffType3 190 行 → 整卡单 ability 单 logic 45 行
//   → 带 ability 级闸门 30 行 → buff 原始字段只有 trait[,traitValue]（永久或 untilEndOfTurn/untilPlayerTurnStart）27 行
//   （其中 GOF5 另带 heal、SW15 是 WhileInPlayVariable(240) 常驻，不取）→ 纯 trait/traitValue + 无兄弟载荷 26 行。
//   本文件先只接管其中**真触发已由引擎现成 `FireTriggerAt` 关键词路打到、且闸门所需输入齐全**的 **10 行 / 10 卡**：
//     · rally → ThisCardPlayed(0)：AM19(限时 bloodThirst) · ASH70(限时 vanguard，ability targetCriteria) · DA21 · GOF7 · GOF89 · SAU15 · TAU72
//     · strike → Strike(580)：SW22(huntMark 1；abilityContext40 + targetCriteria 条件220取反) · TAU18(markerlight 2；默认 context=Play)
//     · ambush → Ambush(670)：GSC20(vanguard；abilityContext40)
//   其余 16 行（见 disposition.tsv）本轮不取：5 行 trigger600 走独立 ResolveSpiritAbility 文本路；TAU7(30)/TAU10(40) 走
//   ResolveAtTurn 的 AtTurnUnitJob 文本路；AM7/ASH66/SAU2/DA69/SAU3/TAU15/UM81/UM99 走 WhenEvents/numeric 路（当前不经过本 owner）；
//   70199 是战术正文路且 abilityContext 在 trigger0 上被原版 skip；SW15 常驻；GOF57 extrinsicVariable 光环；GOF20 夹 meleeAttackChange。
//   ⛔ 不在本文件的行/漂移行/运行时 Unsupported 闸一律**整行回旧路**，不半执行。
//
// ── 执行语义（照 W2 已验证的同一套原语，不新造规则）────────────────────────────────────────────────
//   · 闸：`TruthAbilityGate.Evaluate`（只读）；**先判闸再结算**。Reject ⇒ 本 owner 仍认领该关键词（旧 ResolveOps 不跑）但 0 效果；
//     Unsupported ⇒ 本 owner 不认领（FireTriggerAt 的 structuredPilotOwned / 早期闸谓词 `StructuredGatedTraitHandlesKeyword` 为 false）⇒ 旧路照旧。
//   · 取靶：ca40 buffSelf ⇒ [carrier]；ca30 ta30 ⇒ [chosen]（点定/StrikeChosenOrNull）。无随机、无裁剪。
//   · 落状态：原版 `CardScript.AddEffect case 3` → 既有 `UnitState.ApplyTraitEffect(buffType3)`（TraitEffectRecord + AddKeyword 合并/副作用）
//     + 限时再挂既有 `TempBuff{IsKeyword=true,TraitRec=rec}`；到期走既有 EndTurn/BeginTurn 扫描。记录标既有 `StructuredW2=true` ⇒
//     `UnitState.RemoveAll` 的原版强制摘词（blind/markerlight/camouflage/stealth 等）会经既有 `PurgeStructuredTraitBuffRecords` 同步收账。
//     附带信号复用 W2 的 `TbAfterTraitApplied`（StatusApplied / HuntMark·Markerlight 广播 / Tally），不新造事件。
//   · trait 号→规范键：220 bloodthirst · 980 vanguard · 460 flank · 40 fast · 70 stealth · 1260 huntmark · 1170 markerlight。
//     数值词（本切片 huntmark / markerlight）tv>0 原值写；存在词 tv==0 规范成 1 层（同 W2 口径）。
//
// ── 形状闸（TryGetStructuredGatedTraitPlan）──────────────────────────────────────────────────────
//   白名单卡 + 关键词通道吻合 + live truth ability/logic **整行规范快照**等于白名单内嵌串（canonical：字段名排序、0/空省略）
//   ⇒ ability 的 trigger/triggerValue/priority/abilityContext/randomAbilityChoice/actingCardCriteria/targetCriteria/
//   boardCriteria/multiCountCriteria 与整条 logic（ca/pa/全部 criteria/buff 全字段）任一漂移即拒收；再显式核 buffType3/纯 trait 字段/ca-ta 组合。
//   cards_truth.json 的 DTO 由 JsonUtility 物化，缺键嵌套对象为全 0 —— canonical 忽略 0/空，故与紧凑 truth 同串。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        const int GtPerm = 0;
        const int GtEnd = 1;    // untilEndOfTurn
        const int GtStart = 2;  // untilPlayerTurnStart
        const string GtSrcPrefix = "B477|";

        /// <summary>白名单一行：通道/数值审计快照 + 整条 truth ability 头与 logic 的规范串（任何闸字段/载荷字段漂移都拒收）。</summary>
        sealed class StructuredGatedTraitRow
        {
            public string CardId, Name, KeywordChannel, GateCanon, LogicCanon;
            public int TriggerNumber, Ca, Pa, TraitNumber, TraitValue, Expiry, Ta;
        }

        sealed class StructuredGatedTraitPlan
        {
            public StructuredGatedTraitRow Row;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId, KeywordChannel;
            public int TriggerNumber, Ca, TraitNumber, TraitValue, Expiry, Ta;
        }

        /// <summary>Editor 只读快照（DATA 断言用）。</summary>
        public sealed class GatedTraitSnapshot
        {
            public string CardId, Name, KeywordChannel, GateCanon, LogicCanon, TraitKey;
            public int TriggerNumber, Ca, Pa, TraitNumber, TraitValue, Expiry, Ta;
        }

        static StructuredGatedTraitRow GtRow(string id, string name, string keyword, int trigger, int ca, int pa,
                                             int traitNumber, int traitValue, int expiry, int ta, string gateCanon, string logicCanon)
        {
            return new StructuredGatedTraitRow
            {
                CardId = id, Name = name, KeywordChannel = keyword, TriggerNumber = trigger, Ca = ca, Pa = pa,
                TraitNumber = traitNumber, TraitValue = traitValue, Expiry = expiry, Ta = ta, GateCanon = gateCanon, LogicCanon = logicCanon,
            };
        }

        /// <summary>10 行白名单（顺序固定；canon 串由 d:/4/_tmp_view/s477_battle/w8gate/snapshot.py 从 worktree cards_truth.json 生成；⛔ 别手改）。</summary>
        static readonly StructuredGatedTraitRow[] _structuredGatedTraitRows =
        {
            GtRow("AM19", "Attilan Rough Rider", "rally", 0, 40, 0, 220, 0, GtEnd, 20,
                  "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;triggerIf=1",
                  "buff=buffType=3;trait=220;untilEndOfTurn=1;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GtRow("ASH70", "Swooping Hawk Exarch", "rally", 0, 30, 0, 980, 0, GtStart, 30,
                  "targetCriteria=excludeTrait=1;maxTargets=1;targetsAffected=30;traitsFilter=980",
                  "buff=buffType=3;trait=980;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30"),
            GtRow("DA21", "Land Speeder Vengeance", "rally", 0, 40, 10, 460, 0, GtPerm, 0,
                  "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;playerTurn=10;triggerIf=1",
                  "buff=buffType=3;trait=460;chosenAbility=40;playersAffected=10"),
            GtRow("GOF7", "Warbiker", "rally", 0, 40, 0, 40, 0, GtPerm, 20,
                  "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;triggerIf=1",
                  "buff=buffType=3;trait=40;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GtRow("GOF89", "Squighog Boyz", "rally", 0, 40, 10, 460, 0, GtPerm, 20,
                  "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;triggerIf=1",
                  "buff=buffType=3;trait=460;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20"),
            GtRow("GSC20", "Aberrant", "ambush", 670, 40, 0, 980, 0, GtPerm, 20,
                  "abilityContext=40;trigger=670",
                  "buff=buffType=3;trait=980;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GtRow("SAU15", "Deathmark", "rally", 0, 40, 10, 70, 0, GtPerm, 20,
                  "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;playerTurn=10;triggerIf=1",
                  "buff=buffType=3;trait=70;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20"),
            GtRow("SW22", "Blackmane Inceptor", "strike", 580, 30, 0, 1260, 1, GtPerm, 30,
                  "abilityContext=40;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeMinions=1;targetsAffected=10;trigger=580",
                  "buff=buffType=3;trait=1260;traitValue=1;chosenAbility=30;targetCriteria=targetsAffected=30"),
            GtRow("TAU18", "Fire Warrior Marksman", "strike", 580, 30, 0, 1170, 2, GtPerm, 30,
                  "targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;targetsAffected=10;trigger=580",
                  "buff=buffType=3;trait=1170;traitValue=2;chosenAbility=30;targetCriteria=targetsAffected=30"),
            GtRow("TAU72", "Lone-spear", "rally", 0, 40, 0, 460, 0, GtPerm, 20,
                  "boardCriteria=countCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;triggerIf=1",
                  "buff=buffType=3;trait=460;chosenAbility=40;targetCriteria=targetsAffected=20"),
        };

        // ── 独立计数（只给自检；不参与规则）──────────────────────────────────────────────
        public static int StructuredGatedTraitExecutionsForTest { get; private set; }
        public static int StructuredGatedTraitRejectedForTest { get; private set; }
        public static int StructuredGatedTraitUnsupportedForTest { get; private set; }
        public static int StructuredGatedTraitAppliedTargetsForTest { get; private set; }
        public static void ResetStructuredGatedTraitForTest()
        {
            StructuredGatedTraitExecutionsForTest = 0;
            StructuredGatedTraitRejectedForTest = 0;
            StructuredGatedTraitUnsupportedForTest = 0;
            StructuredGatedTraitAppliedTargetsForTest = 0;
            _structuredGatedTraitDriftNoted.Clear();
        }
        public static int StructuredGatedTraitCountForTest { get { return _structuredGatedTraitRows.Length; } }
        public static string[] StructuredGatedTraitIdsForTest()
        {
            var ids = new string[_structuredGatedTraitRows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredGatedTraitRows[i].CardId;
            return ids;
        }
        public static GatedTraitSnapshot[] StructuredGatedTraitSnapshotsForTest()
        {
            var a = new GatedTraitSnapshot[_structuredGatedTraitRows.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var w = _structuredGatedTraitRows[i];
                a[i] = new GatedTraitSnapshot
                {
                    CardId = w.CardId, Name = w.Name, KeywordChannel = w.KeywordChannel, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Pa = w.Pa,
                    TraitNumber = w.TraitNumber, TraitValue = w.TraitValue, Expiry = w.Expiry, Ta = w.Ta, TraitKey = GtTraitKeyOfNumber(w.TraitNumber),
                    GateCanon = w.GateCanon, LogicCanon = w.LogicCanon,
                };
            }
            return a;
        }

        static StructuredGatedTraitRow FindStructuredGatedTraitRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredGatedTraitRows.Length; i++)
                if (string.Equals(_structuredGatedTraitRows[i].CardId, id, StringComparison.Ordinal)) return _structuredGatedTraitRows[i];
            return null;
        }

        /// <summary>本切片用到的 DefinedTrait 号 → 本引擎 `_keywords` 规范键（小写 camel）。只列白名单 7 个。</summary>
        static string GtTraitKeyOfNumber(int traitNumber)
        {
            switch (traitNumber)
            {
                case 220: return "bloodthirst";
                case 980: return "vanguard";
                case 460: return "flank";
                case 40: return "fast";
                case 70: return "stealth";
                case 1260: return "huntmark";
                case 1170: return "markerlight";
                default: return null;
            }
        }

        static bool GtIsValuedTrait(string traitKey) { return traitKey == "huntmark" || traitKey == "markerlight"; }

        static string GtDefinedEnumNameOfKey(string traitKey)
        {
            switch (traitKey)
            {
                case "bloodthirst": return "bloodThirst";
                case "huntmark": return "huntMark";
                default: return traitKey;
            }
        }

        // ── truth DTO → 规范串（与 snapshot.py 同算法；只读反射 public 字段）──────────────────────────
        static string GtCanonValue(object v)
        {
            if (v == null) return null;
            string s = v as string;
            if (s != null) return s.Length == 0 ? null : "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            if (v is bool) return ((bool)v) ? "true" : null;
            if (v is int) { int x = (int)v; return x == 0 ? null : x.ToString(CultureInfo.InvariantCulture); }
            if (v is long) { long x = (long)v; return x == 0L ? null : x.ToString(CultureInfo.InvariantCulture); }
            if (v is uint) { uint x = (uint)v; return x == 0u ? null : x.ToString(CultureInfo.InvariantCulture); }
            if (v is short) { short x = (short)v; return x == 0 ? null : x.ToString(CultureInfo.InvariantCulture); }
            if (v is float) { float x = (float)v; return x == 0f ? null : x.ToString("R", CultureInfo.InvariantCulture); }
            if (v is double) { double x = (double)v; return x == 0d ? null : x.ToString("R", CultureInfo.InvariantCulture); }
            var arr = v as IEnumerable;
            if (arr != null)
            {
                var items = new List<string>();
                foreach (var it in arr) { string c = GtCanonValue(it); if (c != null) items.Add(c); }
                return items.Count == 0 ? null : "[" + string.Join(",", items.ToArray()) + "]";
            }
            var fs = v.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(fs, (a, b) => string.CompareOrdinal(a.Name, b.Name));
            var parts = new List<string>();
            for (int i = 0; i < fs.Length; i++)
            {
                string c = GtCanonValue(fs[i].GetValue(v));
                if (c != null) parts.Add(fs[i].Name + "=" + c);
            }
            parts.Sort(StringComparer.Ordinal);   // 字段已按名排序；这里保证即使反射返回顺序不同也逐字节确定
            return parts.Count == 0 ? null : string.Join(";", parts.ToArray());
        }

        /// <summary>ability 头（不含 logic 数组）的规范串；logic 缺失时返回 null。</summary>
        internal static string GtCanonAbility(CardAbilitiesTruth.AbilityDto ab)
        {
            if (ab == null) return null;
            var parts = new List<string>();
            var fs = typeof(CardAbilitiesTruth.AbilityDto).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(fs, (a, b) => string.CompareOrdinal(a.Name, b.Name));
            for (int i = 0; i < fs.Length; i++)
            {
                if (fs[i].Name == "logic") continue;
                string c = GtCanonValue(fs[i].GetValue(ab));
                if (c != null) parts.Add(fs[i].Name + "=" + c);
            }
            parts.Sort(StringComparer.Ordinal);
            return parts.Count == 0 ? null : string.Join(";", parts.ToArray());
        }

        internal static string GtCanonLogic(CardAbilitiesTruth.LogicDto lg)
        {
            return lg == null ? null : GtCanonValue(lg);
        }

        static readonly HashSet<string> _structuredGatedTraitDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredGatedTraitDrift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredGatedTraitDriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B477-GT] 白名单卡「" + cardId + "」的 truth 形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>严格形状闸：白名单 + 关键词通道 + live truth 整行规范串等于快照 + 显式纯 trait 形状。任何不符 ⇒ false（回旧路）。</summary>
        static bool TryGetStructuredGatedTraitPlan(CardDef card, string keyword, out StructuredGatedTraitPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id) || string.IsNullOrEmpty(keyword)) return false;
            var w = FindStructuredGatedTraitRow(card.Id);
            if (w == null) return false;
            if (!string.Equals(keyword, w.KeywordChannel, StringComparison.OrdinalIgnoreCase)) return false;
            // 关键词 ↔ 原版 trigger 名自证（rally→ThisCardPlayed(0) / strike→Strike(580) / ambush→Ambush(670)）
            string req = TriggerNameOfKeyword(keyword), rowName = null;
            if (req == null || !CardDef.TryAbilityTriggerNameOfNumber(w.TriggerNumber, out rowName) || !string.Equals(req, rowName, StringComparison.Ordinal))
            { NoteStructuredGatedTraitDrift(card.Id, "关键词通道与原版 trigger 名不符 kw=" + keyword + " req=" + req + " rowTrig=" + rowName); return false; }
            string traitKey = GtTraitKeyOfNumber(w.TraitNumber);
            if (string.IsNullOrEmpty(traitKey) || w.Expiry < GtPerm || w.Expiry > GtStart) { NoteStructuredGatedTraitDrift(card.Id, "白名单 trait/expiry 非法"); return false; }
            if (GtIsValuedTrait(traitKey) ? w.TraitValue <= 0 : w.TraitValue != 0) { NoteStructuredGatedTraitDrift(card.Id, "白名单 traitValue 与词性（数值词/存在词）不符"); return false; }
            if (w.Ca != 30 && w.Ca != 40) { NoteStructuredGatedTraitDrift(card.Id, "ca 非 30/40"); return false; }
            if (w.Ca == 30 && w.Ta != 30) { NoteStructuredGatedTraitDrift(card.Id, "ca30 切片只认 ta30 点定"); return false; }
            if (w.Ca == 40 && w.Ta != 0 && w.Ta != 20) { NoteStructuredGatedTraitDrift(card.Id, "ca40 只认自身（ta0/ta20）"); return false; }
            if (w.Pa != 0 && w.Pa != 10) { NoteStructuredGatedTraitDrift(card.Id, "playersAffected 非 0/10"); return false; }

            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredGatedTraitDrift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredGatedTraitDrift(card.Id, "ability[0] 空"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredGatedTraitDrift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredGatedTraitDrift(card.Id, "logic[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || lg.chosenAbility != w.Ca || lg.playersAffected != w.Pa)
            { NoteStructuredGatedTraitDrift(card.Id, "trigger/ca/pa 与快照不符"); return false; }
            string gc = GtCanonAbility(ab), lc = GtCanonLogic(lg);
            if (!string.Equals(gc, w.GateCanon, StringComparison.Ordinal))
            { NoteStructuredGatedTraitDrift(card.Id, "ability 级字段规范快照漂移 live=[" + (gc ?? "null") + "]"); return false; }
            if (!string.Equals(lc, w.LogicCanon, StringComparison.Ordinal))
            { NoteStructuredGatedTraitDrift(card.Id, "logic 规范快照漂移 live=[" + (lc ?? "null") + "]"); return false; }

            // 显式纯 trait 形状（即便 canonical 已覆盖，仍逐项写明语义，防 canonical 实现将来被改坏）
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0 || !TruthCriteriaAbsent(lg.multiplier))
            { NoteStructuredGatedTraitDrift(card.Id, "fm/chance/checkIfCasterInPlay/multiplier 非空"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredGatedTraitDrift(card.Id, "夹带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null || b.buffType != 3 || b.trait != w.TraitNumber || b.traitValue != w.TraitValue) { NoteStructuredGatedTraitDrift(card.Id, "buff 空 / buffType≠3 / trait 载荷漂移"); return false; }
            if (!string.Equals(CardDef.DefinedTraitName(w.TraitNumber), GtDefinedEnumNameOfKey(traitKey), StringComparison.Ordinal))
            { NoteStructuredGatedTraitDrift(card.Id, "trait 号与 DefinedTrait 枚举名不一致"); return false; }
            int wantEnd = w.Expiry == GtEnd ? 1 : 0, wantStart = w.Expiry == GtStart ? 1 : 0;
            if (b.untilEndOfTurn != wantEnd || b.untilPlayerTurnStart != wantStart || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredGatedTraitDrift(card.Id, "until* 时长旗标与快照不符"); return false; }
            if (b.extrinsic != 0 || b.extrinsicVariable != 0 || b.doNotStack != 0 || b.permanentBuff != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0 || b.newRace != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredGatedTraitDrift(card.Id, "extrinsic/doNotStack/permanentBuff/mark/daemonHost/mutation/newRace/triggerEnchantAnim 非零"); return false; }
            if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0 || b.costChange != 0 || b.randomValueChange != 0
                || b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.costValueOptions != 0)
            { NoteStructuredGatedTraitDrift(card.Id, "夹带属性/费用/随机数值变化或 valueOptions"); return false; }
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText) || (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)))
            { NoteStructuredGatedTraitDrift(card.Id, "buff 引用附魔/自定义文本非空"); return false; }

            plan = new StructuredGatedTraitPlan { Row = w, Ability = ab, Logic = lg, CardId = card.Id, KeywordChannel = w.KeywordChannel, TriggerNumber = w.TriggerNumber, Ca = w.Ca, TraitNumber = w.TraitNumber, TraitValue = w.TraitValue, Expiry = w.Expiry, Ta = w.Ta };
            return true;
        }

        /// <summary>仅供自检：静态形状闸（不看闸门结果、不触计数）。</summary>
        public static bool StructuredGatedTraitOwnsChannelForTest(CardDef card, string keyword)
        {
            StructuredGatedTraitPlan p;
            return TryGetStructuredGatedTraitPlan(card, keyword, out p);
        }

        /// <summary>仅供自检：ability/logic 规范串直接暴露给 DATA 断言对账。</summary>
        public static string StructuredGatedTraitGateCanonForTest(CardAbilitiesTruth.AbilityDto ab) { return GtCanonAbility(ab); }
        public static string StructuredGatedTraitLogicCanonForTest(CardAbilitiesTruth.LogicDto lg) { return GtCanonLogic(lg); }

        /// <summary>载体所在座位/格；不在棋盘但 OwnerSeat 已知 ⇒ (OwnerSeat,-1)（供 IsRightContext 的待死档）。</summary>
        static bool GtResolveSeat(BattleContext ctx, UnitState carrier, out int owner, out int slot)
        {
            owner = -1; slot = -1;
            if (carrier == null) return false;
            int o, s;
            if (FindUnit(ctx, carrier, out o, out s)) { owner = o; slot = s; return true; }
            if (carrier.OwnerSeat >= 0) { owner = carrier.OwnerSeat; slot = -1; return true; }
            return false;
        }

        static TruthAbilityTriggerContext GtBuildContext(BattleContext ctx, UnitState carrier, StructuredGatedTraitPlan plan, UnitState chosen, int owner, int slot)
        {
            // 关键词入口（FireTriggerAt）只携 carrier/keyword/chosen：actingCard 在该入口无可靠来源 ⇒ 置 null；
            // 若将来白名单行带 actingCardCriteria，TruthAbilityGate 会因缺 actingCard 返回 Unsupported ⇒ Handles=false ⇒ 回旧路（不猜）。
            return new TruthAbilityTriggerContext
            {
                TriggerNumber = plan.TriggerNumber, Keyword = plan.KeywordChannel, OwnerSeat = owner, Slot = slot,
                ActingCard = null, TargetCard = chosen,
            };
        }

        static GateResult GtEvaluateKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out StructuredGatedTraitPlan plan, out int owner)
        {
            plan = null; owner = -1;
            if (ctx == null || carrier == null || carrier.Card == null) return null;
            if (!TryGetStructuredGatedTraitPlan(carrier.Card, keyword, out plan)) return null;
            int slot;
            GtResolveSeat(ctx, carrier, out owner, out slot);
            var trig = GtBuildContext(ctx, carrier, plan, chosen, owner, slot);
            return TruthAbilityGate.Evaluate(ctx, carrier, plan.Ability, trig);
        }

        /// <summary>
        /// FireTriggerAt 的运行时所有权谓词（早期闸 + structuredPilotOwned 共用）：白名单/形状成立且 gate **可判定**（Pass 或 Reject）⇒ true。
        /// Reject 仍 true：本 owner 认领该关键词并由执行体返回 0，旧 ResolveOps 不得再跑。Unsupported ⇒ false：不认领，整个触发落回旧路。
        /// </summary>
        internal static bool StructuredGatedTraitHandlesKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            StructuredGatedTraitPlan p; int owner;
            var g = GtEvaluateKeyword(ctx, carrier, keyword, chosen, out p, out owner);
            return g != null && g.Decidable;
        }

        /// <summary>仅供自检：与生产同一谓词的 Handles。</summary>
        public static bool StructuredGatedTraitHandlesKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            return StructuredGatedTraitHandlesKeyword(ctx, carrier, keyword, chosen);
        }

        /// <summary>仅供自检：生产同一评估的直接读数（无 plan ⇒ null）。不触计数。</summary>
        public static GateResult StructuredGatedTraitEvaluateForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            StructuredGatedTraitPlan p; int owner;
            return GtEvaluateKeyword(ctx, carrier, keyword, chosen, out p, out owner);
        }

        /// <summary>落一个目标的 addTrait：既有 ApplyTraitEffect + （限时）TempBuff + 既有附带口。返回 false = 残骸/记录被拒（原版整支跳过）。</summary>
        static bool GtApplyTrait(BattleContext ctx, UnitState target, StructuredGatedTraitRow w, int owner, string sourceName, string by)
        {
            if (ctx == null || target == null || target.Card == null || !target.IsAlive || w == null) return false;
            string keyword = GtTraitKeyOfNumber(w.TraitNumber);
            if (string.IsNullOrEmpty(keyword)) return false;
            // G CardScript__AddEffect.c:159-170：残骸只收 buffType1+healthChange!=0 / buffType90 addTraitRemnant；buffType3 整条拒收。
            if (target.IsRemnant && !target.IsLeavingRemnant)
            {
                ctx.Log(by + "：'" + target.Name + "' 是残骸 —— 原版 CardScript__AddEffect.c:159-170 的 addTrait(3) 整条不生效");
                return false;
            }
            bool timed = w.Expiry != GtPerm;
            int val = TbInternalValue(w.TraitValue);
            int timingBits = w.Expiry == GtEnd ? 0x01 : (w.Expiry == GtStart ? 0x02 : 0);
            bool hadKw = target.KwValue(keyword) > 0;
            var rec = target.ApplyTraitEffect(keyword, val, buffType: UnitState.BuffTypeAddTrait, stackType: -1,
                                              source: sourceName ?? by, extrinsic: false, markOfChaosType: 0, daemonHostType: 0,
                                              timingBits: timingBits, origin: default(UnitState.EffectOrigin), permanent: false);
            if (rec == null) return false;          // AddKeyword 拒收（毒×抗性等）⇒ 不建记录/不挂 TempBuff
            rec.StructuredW2 = true;                // 复用 W2 强制摘词收账标记（UnitState.RemoveAll → PurgeStructuredTraitBuffRecords）
            if (timed)
            {
                target.AddTempBuff(new UnitState.TempBuff
                {
                    IsKeyword = true, Name = keyword, Value = val,
                    Owner = owner, TargetOwner = owner,                  // +0x33 到期归属 = 施放者 originalIsPlayer（同 W2/B127 校正）
                    UntilMyNextTurn = w.Expiry == GtStart, UntilOpponentNextTurn = false,
                    Src = GtSrcPrefix + w.CardId, SourceCard = sourceName ?? w.Name,
                    Extrinsic = false, Permanent = false, TraitRec = rec,
                });
            }
            TbAfterTraitApplied(ctx, target, keyword, owner, hadKw);     // 既有 StatusApplied / HuntMark·Markerlight 广播 / Tally（同 W2）
            return true;
        }

        static int RunStructuredGatedTraitRow(BattleContext ctx, int owner, UnitState carrier, StructuredGatedTraitPlan plan, UnitState chosen, string by)
        {
            if (ctx == null || plan == null || plan.Row == null || plan.Logic == null || carrier == null) return 0;
            var w = plan.Row;
            string sourceName = carrier.Card != null ? carrier.Card.Name : (w.Name ?? w.CardId);
            int hit = 0;
            if (w.Ca == 40)
            {
                if (GtApplyTrait(ctx, carrier, w, owner, sourceName, by)) hit = 1;
                StructuredGatedTraitAppliedTargetsForTest += hit;
            }
            else if (w.Ca == 30 && w.Ta == 30)
            {
                if (chosen != null && GtApplyTrait(ctx, chosen, w, owner, sourceName, by)) hit = 1;
                StructuredGatedTraitAppliedTargetsForTest += hit;
            }
            string traitKey = GtTraitKeyOfNumber(w.TraitNumber) ?? "?";
            ctx.Log(by + "：chosenAbility " + w.Ca + "（" + (w.Ca == 40 ? "buffSelf→carrier" : "buffOthers→chosen") + "）· addTrait(3) " + traitKey + "=" + w.TraitValue
                + "（写入层数 " + TbInternalValue(w.TraitValue) + "）· " + (w.Expiry == GtPerm ? "permanent" : (w.Expiry == GtEnd ? "untilEndOfTurn" : "untilPlayerTurnStart"))
                + " ⇒ 生效 " + hit + "/" + (w.Ca == 40 || chosen != null ? 1 : 0) + "（W8 带闸结构化 owner；闸通过）");
            return hit;
        }

        /// <summary>
        /// Pilot 关键词链最前端调用（ActiveDamage/Trait/Timed/.../旧路之前）。返回值 = 本 owner 是否认领；
        /// 认领时 fired 已写结果（gate Reject ⇒ 0；Pass ⇒ 实际命中目标数）。形状不匹配或 gate Unsupported ⇒ 返回 false 让既有链继续。
        /// </summary>
        internal static bool TryExecuteStructuredGatedTraitKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            StructuredGatedTraitPlan plan; int owner;
            var g = GtEvaluateKeyword(ctx, carrier, keyword, chosen, out plan, out owner);
            if (g == null) return false;
            if (!g.Decidable)
            {
                StructuredGatedTraitUnsupportedForTest++;
                ctx.Log("结构化W8·" + plan.CardId + "·" + keyword + "：ability 闸判不了（" + g.Reason + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            StructuredGatedTraitExecutionsForTest++;
            string by = "结构化W8·" + plan.CardId + "·" + keyword;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredGatedTraitRejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 触发了但不执行，旧路亦不跑");
                return true;      // 认领但 0 效果：阻止旧 ResolveOps
            }
            fired = RunStructuredGatedTraitRow(ctx, owner, carrier, plan, chosen, by);
            return true;
        }

        /// <summary>仅供自检：直接调同一 `TryExecuteStructuredGatedTraitKeyword`（绕开 EnqueueAbility 的既有引擎预闸，单独验证本 owner 的 Pass/Reject/Unsupported 三态）。⛔ 生产侧别调。</summary>
        public static bool StructuredGatedTraitExecuteKeywordProbeForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            return TryExecuteStructuredGatedTraitKeyword(ctx, carrier, keyword, chosen, out fired);
        }

        /// <summary>数值触发链留口：本切片 10 行全是关键词通道（rally/strike/ambush），无 trigger-number 行 ⇒ 永不认领；保留调用点供后续扩族。</summary>
        internal static bool TryExecuteStructuredGatedTraitTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target, out int fired)
        {
            fired = 0;
            if (carrier == null || carrier.Card == null) return false;
            // 只认白名单里 Keyword 通道为空的行（当前 0 行）。
            for (int i = 0; i < _structuredGatedTraitRows.Length; i++)
                if (_structuredGatedTraitRows[i].KeywordChannel == null && _structuredGatedTraitRows[i].TriggerNumber == triggerNumber) return false;
            return false;
        }
    }
}
