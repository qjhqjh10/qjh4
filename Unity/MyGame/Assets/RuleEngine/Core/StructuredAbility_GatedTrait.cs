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

        /// <summary>本族（R1 竖切 7 个 + 会话478 W8-R2 新增 5 个）用到的 DefinedTrait 号 → 本引擎 `_keywords` 规范键。</summary>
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
                // 🆕 会话478 · W8-R2（W2 `TbTraitKeyOfNumber` / W7 `TwTraitKeyOfNumber` 已用同一套规范键）
                case 350: return "blast";
                case 310: return "invulnerable";
                case 1120: return "shuriken";
                case 1030: return "regeneration";
                case 1160: return "longrange";
                default: return null;
            }
        }

        static bool GtIsValuedTrait(string traitKey)
        {
            return traitKey == "huntmark" || traitKey == "markerlight" || traitKey == "blast" || traitKey == "shuriken" || traitKey == "regeneration";
        }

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
            if (w == null) return false;
            return GtApplyTraitCore(ctx, target, w.CardId, w.Name, w.TraitNumber, w.TraitValue, w.Expiry, owner, sourceName, by);
        }

        /// <summary>R1/R2 共用的唯一落状态口（逐字同 R1 原体；参数化以便 W8-R2 行复用既有时长/记录/附带信号）。</summary>
        static bool GtApplyTraitCore(BattleContext ctx, UnitState target, string cardId, string cardName, int traitNumber, int traitValue, int expiry,
                                     int owner, string sourceName, string by)
        {
            if (ctx == null || target == null || target.Card == null || !target.IsAlive) return false;
            string keyword = GtTraitKeyOfNumber(traitNumber);
            if (string.IsNullOrEmpty(keyword)) return false;
            // G CardScript__AddEffect.c:159-170：残骸只收 buffType1+healthChange!=0 / buffType90 addTraitRemnant；buffType3 整条拒收。
            if (target.IsRemnant && !target.IsLeavingRemnant)
            {
                ctx.Log(by + "：'" + target.Name + "' 是残骸 —— 原版 CardScript__AddEffect.c:159-170 的 addTrait(3) 整条不生效");
                return false;
            }
            bool timed = expiry != GtPerm;
            int val = TbInternalValue(traitValue);
            int timingBits = expiry == GtEnd ? 0x01 : (expiry == GtStart ? 0x02 : 0);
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
                    UntilMyNextTurn = expiry == GtStart, UntilOpponentNextTurn = false,
                    Src = GtSrcPrefix + cardId, SourceCard = sourceName ?? cardName,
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

        // ==================================================================================================
        //  🆕 会话478 · W8-R2：同一把 TruthAbilityGate 扩到另外四类真实入口（15 行 / 15 卡）
        //  ────────────────────────────────────────────────────────────────────────────────────────────────
        //  资格/口径来源见 d:/4/_tmp_view/s478_battle/w8r2/notes.md（只读 worktree truth + 原版反编译）：
        //    · spirit   trigger600 UseSpiritStone → EffectResolver.ResolveSpiritAbility → SpiritAbilityDeferred（deploy 打出时；门槛=当前灵魂石≥triggerValue，
        //               支付复用旧付费原语 ResolveOne(payOnly) 的 ResolveOneCore 付费支，不另写扣款；forced 免付档按原版 acting≠this 不读门槛）。
        //    · listener Deploy(OtherUnitSummoned190: AM7/ASH66/SAU2) · Die(OtherUnitDeath90: DA69) · Reanimated(570: SAU3) ·
        //               GetsMarkerlight(UnitReceivesMarkerlight515: TAU15) · Play(OtherCardPlayed10: UM81)
        //               → EffectResolver.FireBoardWhenListener（广播那一刻判闸；Pass 才入队，Reject 认领 0 效果、不发触发事件，Unsupported 落回旧正文）。
        //               actingCard 按原版各 trigger 的 OnTrigger 实参：190/10/570/515 = subject；90 = CleanupDeaths 的凶手（actingCard 形参）。
        //               targetCard = 原版传入的那一格（190/10/570/515 = subject；90 = 死者 subject）；归属侧随卡对象快照传进 Gate（死者已摘棋盘仍可判友/敌）。
        //    · atturn   trigger30 TurnStart(TAU7) / trigger40 TurnEnd(TAU10) → EffectResolver.ResolveAtTurn 建 AtTurnUnitJob（与 B02 波4 AM67 同形），
        //               EmitAtTurnTriggers 照旧发 TurnStart/TurnEnd 事件；出队 AtTurnUnitJobDeferred → 本族执行体。闸 = truth boardCriteria.playerTurn=10（自己回合）。
        //               目标：TAU7 ta10 复用 B02 波3 解析器（敌 hero+minions、cond220 exclude、maxTargets1 random）；
        //                     TAU10 ta100 = W7 原版相邻表 TwAdjacentUnitsOriginal + 同一 TargetCriteriaEval.Matches（友方随从、traitsFilter70 exclude=1、maxTargets1 random）。
        //    · tactic   Heliotrophos(70199…, trigger0 abilityContext50 被原版 skip 表跳过 = 非闸) → PlayTacticBodyDeferred 外层分叉（先于 W5/W6/W4/W2 链），
        //               ca30 ta30 → 玩家点定目标 chosen；buff blast1 untilEndOfTurn。
        //  ⛔ 同形仍未取：UM99(trigger180；旧效果在 Oath 正文 targetdies 后置条件，EmitDeathByAbilityTriggers 只发表演事件不结算)、
        //     GOF20(buff 夹 meleeAttackChange=1)、GOF5(同 logic 带 heal 兄弟载荷)、GOF57(extrinsicVariable 光环)、SW15(WhileInPlayVariable 常驻)。
        //     R1 的 10 行仍只由 `_structuredGatedTraitRows` + 既有三通道认领，本表与 R1 API 完全分离。
        // ==================================================================================================

        sealed class StructuredGatedTraitR2Row
        {
            public string CardId, Name, Channel, EventKind, Phase, GateCanon, LogicCanon;
            public int TriggerNumber, TriggerValue, AbilityContext, Ca, Pa, TraitNumber, TraitValue, Expiry, LogicTa;
        }

        sealed class StructuredGatedTraitR2Plan
        {
            public StructuredGatedTraitR2Row Row;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            public string CardId, Channel, EventKind, Phase;
            public int TriggerNumber, Ca, TraitNumber, TraitValue, Expiry;
        }

        /// <summary>Editor 只读快照（R2 DATA 断言用）。</summary>
        public sealed class GatedTraitR2Snapshot
        {
            public string CardId, Name, Channel, EventKind, Phase, TraitKey, GateCanon, LogicCanon;
            public int TriggerNumber, TriggerValue, AbilityContext, Ca, Pa, TraitNumber, TraitValue, Expiry, LogicTa;
        }

        static StructuredGatedTraitR2Row GtR2Row(string id, string name, string channel, string eventKind, string phase,
                                                 int trigger, int triggerValue, int abilityContext, int ca, int pa,
                                                 int traitNumber, int traitValue, int expiry, int logicTa, string gateCanon, string logicCanon)
        {
            return new StructuredGatedTraitR2Row
            {
                CardId = id, Name = name, Channel = channel, EventKind = eventKind, Phase = phase,
                TriggerNumber = trigger, TriggerValue = triggerValue, AbilityContext = abilityContext, Ca = ca, Pa = pa,
                TraitNumber = traitNumber, TraitValue = traitValue, Expiry = expiry, LogicTa = logicTa, GateCanon = gateCanon, LogicCanon = logicCanon,
            };
        }

        /// <summary>W8-R2 的 15 行白名单。canon 串由 d:/4/_tmp_view/s478_battle/w8r2/r2_snapshot.py 从 worktree cards_truth.json 生成；⛔ 别手改。</summary>
        static readonly StructuredGatedTraitR2Row[] _structuredGatedTraitR2Rows =
        {
            // ── spirit600（5）──
            GtR2Row("ASH33", "Hemlock Wraithfighter", "spirit", null, null, 600, 3, 0, 40, 0, 350, 5, GtPerm, 20,
                    "trigger=600;triggerValue=3",
                    "buff=buffType=3;trait=350;traitValue=5;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GtR2Row("ASH35", "Wraithknight", "spirit", null, null, 600, 3, 0, 40, 0, 310, 0, GtStart, 20,
                    "trigger=600;triggerValue=3",
                    "buff=buffType=3;trait=310;untilPlayerTurnStart=1;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GtR2Row("ASH65", "Shining Spear", "spirit", null, null, 600, 1, 0, 40, 0, 1120, 2, GtEnd, 20,
                    "trigger=600;triggerValue=1",
                    "buff=buffType=3;trait=1120;traitValue=2;untilEndOfTurn=1;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GtR2Row("ASH67", "Hornet", "spirit", null, null, 600, 3, 0, 40, 0, 40, 0, GtPerm, 20,
                    "trigger=600;triggerValue=3",
                    "buff=buffType=3;trait=40;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GtR2Row("ASH77", "Death Spinner Warp Spider", "spirit", null, null, 600, 1, 0, 40, 0, 460, 0, GtPerm, 20,
                    "trigger=600;triggerValue=1",
                    "buff=buffType=3;trait=460;chosenAbility=40;targetCriteria=targetsAffected=20"),
            // ── listener / WhenEvents（7）─ EventKind = 引擎真实广播 kind；TriggerNumber = 原版 AbilityTrigger 号 ──
            GtR2Row("AM7", "Vox Operator", "listener", WhenEventKind.Deploy, null, 190, 0, 0, 30, 0, 460, 0, GtPerm, 80,
                    "actingCardCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=10;trigger=190",
                    "buff=buffType=3;trait=460;chosenAbility=30;targetCriteria=targetsAffected=80"),
            GtR2Row("ASH66", "Shining Spear Exarch", "listener", WhenEventKind.Deploy, null, 190, 0, 0, 30, 0, 1120, 1, GtPerm, 80,
                    "actingCardCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=10;trigger=190",
                    "buff=buffType=3;trait=1120;traitValue=1;chosenAbility=30;targetCriteria=targetsAffected=80"),
            GtR2Row("SAU2", "Canoptek Plasmacyte", "listener", WhenEventKind.Deploy, null, 190, 0, 0, 30, 0, 1030, 1, GtPerm, 80,
                    "actingCardCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;traitsFilter=680;targetCriteria=friendlyUnits=1;includeMinions=1;traitsFilter=680;trigger=190",
                    "buff=buffType=3;trait=1030;traitValue=1;chosenAbility=30;targetCriteria=targetsAffected=80;traitsFilter=680"),
            GtR2Row("DA69", "Vengeful Brethren Hellblaster", "listener", WhenEventKind.Die, null, 90, 0, 0, 40, 0, 350, 2, GtPerm, 20,
                    "targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10;trigger=90",
                    "buff=buffType=3;trait=350;traitValue=2;chosenAbility=40;targetCriteria=targetsAffected=20"),
            GtR2Row("SAU3", "Flayed One", "listener", WhenEventKind.Reanimated, null, 570, 0, 0, 40, 0, 40, 0, GtPerm, 0,
                    "targetCriteria=targetsAffected=20;trigger=570",
                    "buff=buffType=3;trait=40;chosenAbility=40"),
            GtR2Row("TAU15", "Sniper Drone", "listener", WhenEventKind.GetsMarkerlight, null, 515, 0, 0, 40, 10, 1160, 0, GtPerm, 20,
                    "targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10;trigger=515",
                    "buff=buffType=3;trait=1160;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20"),
            GtR2Row("UM81", "Eliminator Sergeant", "listener", WhenEventKind.Play, null, 10, 0, 0, 30, 0, 70, 0, GtPerm, 80,
                    "actingCardCriteria=filterSpecificCards=[\"UM8\"];friendlyUnits=1;includeMinions=1;targetsAffected=10;trigger=10",
                    "buff=buffType=3;trait=70;chosenAbility=30;targetCriteria=targetsAffected=80"),
            // ── at-turn（2）─
            GtR2Row("TAU7", "Marker Drone", "atturn", null, "turn_start", 30, 0, 0, 30, 0, 1170, 1, GtPerm, 10,
                    "boardCriteria=playerTurn=10;trigger=30",
                    "buff=buffType=3;trait=1170;traitValue=1;chosenAbility=30;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;maxTargets=1;targetsAffected=10"),
            GtR2Row("TAU10", "Stealth Drone", "atturn", null, "turn_end", 40, 0, 0, 30, 0, 70, 0, GtPerm, 100,
                    "boardCriteria=playerTurn=10;trigger=40",
                    "buff=buffType=3;trait=70;chosenAbility=30;targetCriteria=excludeTrait=1;friendlyUnits=1;includeMinions=1;maxTargets=1;targetsAffected=100;traitsFilter=70"),
            // ── tactic（1）─
            GtR2Row("70199b6f183ec364082ca16e62f3d0cb", "Heliotrophos", "tactic", null, null, 0, 0, 50, 30, 0, 350, 1, GtEnd, 30,
                    "abilityContext=50",
                    "buff=buffType=3;trait=350;traitValue=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=targetsAffected=30"),
        };

        // ── 独立计数（只给自检；不参与规则）──────────────────────────────────────────────
        public static int StructuredGatedTraitR2ExecutionsForTest { get; private set; }
        public static int StructuredGatedTraitR2RejectedForTest { get; private set; }
        public static int StructuredGatedTraitR2UnsupportedForTest { get; private set; }
        public static int StructuredGatedTraitR2AppliedTargetsForTest { get; private set; }
        public static void ResetStructuredGatedTraitR2ForTest()
        {
            StructuredGatedTraitR2ExecutionsForTest = 0;
            StructuredGatedTraitR2RejectedForTest = 0;
            StructuredGatedTraitR2UnsupportedForTest = 0;
            StructuredGatedTraitR2AppliedTargetsForTest = 0;
            _structuredGatedTraitR2DriftNoted.Clear();
        }
        public static int StructuredGatedTraitR2CountForTest { get { return _structuredGatedTraitR2Rows.Length; } }
        public static string[] StructuredGatedTraitR2IdsForTest()
        {
            var ids = new string[_structuredGatedTraitR2Rows.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = _structuredGatedTraitR2Rows[i].CardId;
            return ids;
        }
        public static GatedTraitR2Snapshot[] StructuredGatedTraitR2SnapshotsForTest()
        {
            var a = new GatedTraitR2Snapshot[_structuredGatedTraitR2Rows.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var w = _structuredGatedTraitR2Rows[i];
                a[i] = new GatedTraitR2Snapshot
                {
                    CardId = w.CardId, Name = w.Name, Channel = w.Channel, EventKind = w.EventKind, Phase = w.Phase,
                    TriggerNumber = w.TriggerNumber, TriggerValue = w.TriggerValue, AbilityContext = w.AbilityContext, Ca = w.Ca, Pa = w.Pa,
                    TraitNumber = w.TraitNumber, TraitValue = w.TraitValue, Expiry = w.Expiry, LogicTa = w.LogicTa,
                    TraitKey = GtTraitKeyOfNumber(w.TraitNumber), GateCanon = w.GateCanon, LogicCanon = w.LogicCanon,
                };
            }
            return a;
        }

        static StructuredGatedTraitR2Row FindStructuredGatedTraitR2Row(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _structuredGatedTraitR2Rows.Length; i++)
                if (string.Equals(_structuredGatedTraitR2Rows[i].CardId, id, StringComparison.Ordinal)) return _structuredGatedTraitR2Rows[i];
            return null;
        }

        static readonly HashSet<string> _structuredGatedTraitR2DriftNoted = new HashSet<string>(StringComparer.Ordinal);

        static void NoteStructuredGatedTraitR2Drift(string cardId, string why)
        {
            if (string.IsNullOrEmpty(cardId) || !_structuredGatedTraitR2DriftNoted.Add(cardId)) return;
            UnityEngine.Debug.LogWarning("[B478-GT-R2] 白名单卡「" + cardId + "」的 truth/入口形状与审计快照不符（" + why
                + "）⇒ 本卡整条回落旧路（⛔ 不半执行、不猜）。");
        }

        /// <summary>R2 严格形状闸：白名单 + live truth 整行规范串 == 快照 + 显式纯 trait/traitValue 形状 + 入口卡型/相位自证。任何不符 ⇒ false（回旧路）。</summary>
        static bool TryGetStructuredGatedTraitR2Plan(CardDef card, out StructuredGatedTraitR2Plan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredGatedTraitR2Row(card.Id);
            if (w == null) return false;
            string traitKey = GtTraitKeyOfNumber(w.TraitNumber);
            if (string.IsNullOrEmpty(traitKey) || w.Expiry < GtPerm || w.Expiry > GtStart) { NoteStructuredGatedTraitR2Drift(card.Id, "白名单 trait/expiry 非法"); return false; }
            if (GtIsValuedTrait(traitKey) ? w.TraitValue <= 0 : w.TraitValue != 0) { NoteStructuredGatedTraitR2Drift(card.Id, "白名单 traitValue 与词性（数值词/存在词）不符"); return false; }
            if (w.Ca != 30 && w.Ca != 40) { NoteStructuredGatedTraitR2Drift(card.Id, "ca 非 30/40"); return false; }
            bool isUnit = string.Equals(card.Type, "unit", StringComparison.OrdinalIgnoreCase);
            bool isTactic = string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase);
            if (w.Channel == "spirit")
            {
                if (!isUnit || w.TriggerNumber != 600 || w.Ca != 40 || w.TriggerValue <= 0) { NoteStructuredGatedTraitR2Drift(card.Id, "spirit 入口形状应为 unit/trigger600/ca40/triggerValue>0"); return false; }
            }
            else if (w.Channel == "listener")
            {
                if (!isUnit) { NoteStructuredGatedTraitR2Drift(card.Id, "listener 入口要求 unit"); return false; }
                string tn0 = TriggerNameOfWhenKind(w.EventKind, false), rn0 = null;
                if (tn0 == null || !CardDef.TryAbilityTriggerNameOfNumber(w.TriggerNumber, out rn0) || !string.Equals(tn0, rn0, StringComparison.Ordinal))
                { NoteStructuredGatedTraitR2Drift(card.Id, "EventKind 映射的原版 trigger 名与行不符 kind=" + w.EventKind + " → " + tn0 + " row=" + rn0); return false; }
                if (w.Ca == 40 && w.LogicTa != 0 && w.LogicTa != 20) { NoteStructuredGatedTraitR2Drift(card.Id, "ca40 只认自身（logic ta 0/20）"); return false; }
                if (w.Ca == 30 && w.LogicTa != 80) { NoteStructuredGatedTraitR2Drift(card.Id, "listener ca30 只认 ta80（actingCard）"); return false; }
            }
            else if (w.Channel == "atturn")
            {
                if (!isUnit) { NoteStructuredGatedTraitR2Drift(card.Id, "at-turn 入口要求 unit"); return false; }
                int wantTrig = w.Phase == "turn_start" ? 30 : (w.Phase == "turn_end" ? 40 : -1);
                if (wantTrig != w.TriggerNumber) { NoteStructuredGatedTraitR2Drift(card.Id, "at-turn phase 与原版 trigger 号不符 phase=" + w.Phase + " trig=" + w.TriggerNumber); return false; }
                if (w.Ca != 30) { NoteStructuredGatedTraitR2Drift(card.Id, "at-turn 只认 ca30"); return false; }
            }
            else if (w.Channel == "tactic")
            {
                if (!isTactic || w.TriggerNumber != 0 || w.Ca != 30 || w.LogicTa != 30) { NoteStructuredGatedTraitR2Drift(card.Id, "tactic 入口形状应为 tactic/trigger0/ca30/ta30"); return false; }
            }
            else { NoteStructuredGatedTraitR2Drift(card.Id, "未知 Channel=" + w.Channel); return false; }

            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) { NoteStructuredGatedTraitR2Drift(card.Id, "truth 缺卡 / abilities 不唯一"); return false; }
            var ab = tc.abilities[0];
            if (ab == null) { NoteStructuredGatedTraitR2Drift(card.Id, "ability[0] 空"); return false; }
            if (ab.logic == null || ab.logic.Length != 1) { NoteStructuredGatedTraitR2Drift(card.Id, "logic 行数≠1"); return false; }
            var lg = ab.logic[0];
            if (lg == null) { NoteStructuredGatedTraitR2Drift(card.Id, "logic[0] 空"); return false; }
            if (ab.trigger != w.TriggerNumber || ab.triggerValue != w.TriggerValue || ab.abilityContext != w.AbilityContext || ab.priority != 0 || ab.randomAbilityChoice != 0)
            { NoteStructuredGatedTraitR2Drift(card.Id, "trigger/triggerValue/abilityContext/priority/randomAbilityChoice 与快照不符"); return false; }
            if (!TruthCriteriaAbsent(ab.multiCountCriteria)) { NoteStructuredGatedTraitR2Drift(card.Id, "multiCountCriteria 非空"); return false; }
            if (lg.chosenAbility != w.Ca || lg.playersAffected != w.Pa) { NoteStructuredGatedTraitR2Drift(card.Id, "ca/pa 与快照不符"); return false; }
            string gc = GtCanonAbility(ab), lc = GtCanonLogic(lg);
            if (!string.Equals(gc, w.GateCanon, StringComparison.Ordinal))
            { NoteStructuredGatedTraitR2Drift(card.Id, "ability 级字段规范快照漂移 live=[" + (gc ?? "null") + "]"); return false; }
            if (!string.Equals(lc, w.LogicCanon, StringComparison.Ordinal))
            { NoteStructuredGatedTraitR2Drift(card.Id, "logic 规范快照漂移 live=[" + (lc ?? "null") + "]"); return false; }

            // 显式纯 trait 形状（canonical 已覆盖；逐项写明语义防 canonical 实现将来被改坏）
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0 || !TruthCriteriaAbsent(lg.multiplier))
            { NoteStructuredGatedTraitR2Drift(card.Id, "fm/chance/checkIfCasterInPlay/multiplier 非空"); return false; }
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthSummonNeutral(lg.summon))
            { NoteStructuredGatedTraitR2Drift(card.Id, "夹带非本族载荷（damage/heal/handBuff/manaBuff/summon）"); return false; }
            var b = lg.buff;
            if (b == null || b.buffType != 3 || b.trait != w.TraitNumber || b.traitValue != w.TraitValue) { NoteStructuredGatedTraitR2Drift(card.Id, "buff 空 / buffType≠3 / trait 载荷漂移"); return false; }
            if (!string.Equals(CardDef.DefinedTraitName(w.TraitNumber), GtDefinedEnumNameOfKey(traitKey), StringComparison.Ordinal))
            { NoteStructuredGatedTraitR2Drift(card.Id, "trait 号与 DefinedTrait 枚举名不一致"); return false; }
            int wantEnd = w.Expiry == GtEnd ? 1 : 0, wantStart = w.Expiry == GtStart ? 1 : 0;
            if (b.untilEndOfTurn != wantEnd || b.untilPlayerTurnStart != wantStart || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
            { NoteStructuredGatedTraitR2Drift(card.Id, "until* 时长旗标与快照不符"); return false; }
            if (b.extrinsic != 0 || b.extrinsicVariable != 0 || b.doNotStack != 0 || b.permanentBuff != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0 || b.newRace != 0 || b.triggerEnchantAnim != 0)
            { NoteStructuredGatedTraitR2Drift(card.Id, "extrinsic/doNotStack/permanentBuff/mark/daemonHost/mutation/newRace/triggerEnchantAnim 非零"); return false; }
            if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0 || b.costChange != 0 || b.randomValueChange != 0
                || b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0 || b.costValueOptions != 0)
            { NoteStructuredGatedTraitR2Drift(card.Id, "夹带属性/费用/随机数值变化或 valueOptions"); return false; }
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText) || (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)))
            { NoteStructuredGatedTraitR2Drift(card.Id, "buff 引用附魔/自定义文本非空"); return false; }

            plan = new StructuredGatedTraitR2Plan
            {
                Row = w, Ability = ab, Logic = lg, CardId = card.Id, Channel = w.Channel, EventKind = w.EventKind, Phase = w.Phase,
                TriggerNumber = w.TriggerNumber, Ca = w.Ca, TraitNumber = w.TraitNumber, TraitValue = w.TraitValue, Expiry = w.Expiry,
            };
            return true;
        }

        public static bool StructuredGatedTraitR2OwnsListenerForTest(CardDef card, string kind)
        {
            StructuredGatedTraitR2Plan p;
            return TryGetStructuredGatedTraitR2Plan(card, out p) && p.Channel == "listener" && string.Equals(p.Row.EventKind, kind, StringComparison.Ordinal);
        }
        public static bool StructuredGatedTraitR2OwnsSpiritForTest(CardDef card)
        {
            StructuredGatedTraitR2Plan p;
            return TryGetStructuredGatedTraitR2Plan(card, out p) && p.Channel == "spirit";
        }
        public static bool StructuredGatedTraitR2OwnsAtTurnForTest(CardDef card, string phase)
        {
            StructuredGatedTraitR2Plan p;
            return TryGetStructuredGatedTraitR2Plan(card, out p) && p.Channel == "atturn" && string.Equals(p.Row.Phase, phase, StringComparison.Ordinal);
        }
        public static bool StructuredGatedTraitR2OwnsTacticForTest(CardDef card)
        {
            StructuredGatedTraitR2Plan p;
            return TryGetStructuredGatedTraitR2Plan(card, out p) && p.Channel == "tactic";
        }

        static string GtR2By(StructuredGatedTraitR2Plan plan, string tag)
        {
            return "结构化W8R2·" + plan.CardId + "·" + tag;
        }

        // -------------------------------------------------------------------------------------------------
        //  入口二：WhenEvents 监听者（EffectResolver.FireBoardWhenListener 在广播那一刻同步调用）
        // -------------------------------------------------------------------------------------------------
        /// <summary>
        /// 监听者路的 W8-R2 认领：返回 true = 本次回调已由本 owner 处理（调用方不得再走旧正文 / 不得再发旧路触发事件）。
        /// Pass ⇒ 入队并立刻发同一条 EvtKind.Trigger（与原版 CanTriggerAbility 过了才 TriggerAbility/PlayTriggerTraitAnim 同拍）；
        /// Reject ⇒ 认领但 0 效果、不发事件、不入队；Unsupported / 非本表 / 非本行 kind ⇒ false 整条落回旧路。
        /// UM81 的旧正文解析成 Deploy（190）而原版 truth=OtherCardPlayed(10)：真实执行只在 Play 广播；旧 Deploy 监听这里让路（不执行）。
        /// </summary>
        internal static bool StructuredGatedTraitR2TryHandleListener(BattleContext ctx, UnitState u, int owner, string kind, bool selfOnlyOnly,
                                                                      UnitState subject, UnitState target, UnitState actingCard)
        {
            if (ctx == null || u == null || u.Card == null || string.IsNullOrEmpty(kind)) return false;
            StructuredGatedTraitR2Plan plan;
            if (!TryGetStructuredGatedTraitR2Plan(u.Card, out plan) || plan.Channel != "listener") return false;
            var w = plan.Row;
            if (!string.Equals(w.EventKind, kind, StringComparison.Ordinal))
            {
                // 旧文本别名让路：UM81 的正文解析为 Deploy，但 truth/原版 = OtherCardPlayed(10)（只在「打出」那拍响）。
                if (w.EventKind == WhenEventKind.Play && kind == WhenEventKind.Deploy)
                {
                    ctx.Log("结构化W8R2·" + plan.CardId + "：旧正文 Deploy 监听让路（原版 ability trigger=OtherCardPlayed(10) 只认 Play 广播；本拍不施加、也不跑旧正文）");
                    return true;
                }
                return false;
            }
            string tn = TriggerNameOfWhenKind(kind, selfOnlyOnly), rn = null;
            if (tn == null || !CardDef.TryAbilityTriggerNameOfNumber(w.TriggerNumber, out rn) || !string.Equals(tn, rn, StringComparison.Ordinal)) return false;

            int fo, slot;
            if (!FindSlot(ctx, u, out fo, out slot)) slot = -1;
            UnitState acting = null, targetCand = null;
            switch (w.EventKind)
            {
                case WhenEventKind.Deploy:
                case WhenEventKind.Play:
                case WhenEventKind.Reanimated:
                case WhenEventKind.GetsMarkerlight:
                    acting = subject; targetCand = subject; break;
                case WhenEventKind.Die:
                    acting = actingCard; targetCand = subject; break;
                default: return false;
            }
            var trig = new TruthAbilityTriggerContext
            {
                TriggerNumber = w.TriggerNumber, Keyword = kind, OwnerSeat = owner, Slot = slot,
                ActingCard = acting, TargetCard = targetCand,
                ActingSide = (acting != null && acting.SeatKnown) ? (int?)acting.OwnerSeat : null,
                TargetSide = (targetCand != null && targetCand.SeatKnown) ? (int?)targetCand.OwnerSeat : null,
            };
            var g = TruthAbilityGate.Evaluate(ctx, u, plan.Ability, trig);
            string by = GtR2By(plan, kind);
            if (g == null || !g.Decidable)
            {
                StructuredGatedTraitR2UnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + (g != null ? g.Reason : "gate null") + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            StructuredGatedTraitR2ExecutionsForTest++;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredGatedTraitR2RejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 触发了但不执行，旧路亦不跑");
                return true;
            }
            UnitState recipient = w.Ca == 40 ? u : targetCand;
            bool queued = EnqueueAbility(ctx, ListenerLane(u.Card, tn), (u.Name ?? "?") + "·W8R2listen:" + kind,
                () => { RunStructuredGatedTraitR2EventRow(ctx, owner, u, plan, recipient, by); }, actor: u, requireActorInPlay: false);
            if (queued)
            {
                var evt = EmitListenerTrigger(ctx, u.Card, owner, u, kind, selfOnlyOnly);
                // 目标写回：原版 TriggerAbility→PlayAbility 同拍把 possibleTargets 交给 PlayAnim；我们在广播这一拍就知道唯一受益者（ca40=载体 u / ca30=acting），照同一口令写回事件。
                if (evt != null && recipient != null) ResolveWithTriggerTargetSink(ctx, evt, () => NoteTriggerTargetSink(ctx, new List<UnitState> { recipient }));
            }
            return true;
        }

        static int RunStructuredGatedTraitR2EventRow(BattleContext ctx, int owner, UnitState carrier, StructuredGatedTraitR2Plan plan, UnitState recipient, string by)
        {
            if (ctx == null || carrier == null || plan == null || plan.Row == null) return 0;
            var w = plan.Row;
            int hit = 0;
            if (recipient != null && GtApplyTraitCore(ctx, recipient, w.CardId, w.Name, w.TraitNumber, w.TraitValue, w.Expiry, owner, carrier.Card != null ? carrier.Card.Name : w.Name, by)) hit = 1;
            StructuredGatedTraitR2AppliedTargetsForTest += hit;
            ctx.Log(by + "：ability 闸通过（trigger " + w.TriggerNumber + " · " + w.EventKind + "）⇒ addTrait(3) " + (GtTraitKeyOfNumber(w.TraitNumber) ?? "?") + "=" + w.TraitValue
                + " 落 " + (recipient != null ? recipient.Name : "null") + " ⇒ 生效 " + hit + "/1（W8-R2 结构化 owner；旧正文不跑）");
            return hit;
        }

        // -------------------------------------------------------------------------------------------------
        //  入口三：灵魂石能力 600（EffectResolver.SpiritAbilityDeferred 的队列体；由 ResolveSpiritAbility / ResolveSpiritAbilityForced 入队）
        // -------------------------------------------------------------------------------------------------
        /// <summary>SpiritAbilityDeferred 的唯一分叉：命中本表 spirit 行且闸可判定 ⇒ 本 owner（Pass 付费+施加；Reject 不扣不施）；
        /// R2 未命中 ⇒ 先问会话479 W8-R3 · B03-spirit600 带闸属性 buff owner（自有白名单 5 行，闸可判定即认领）；
        /// 仍未认领才原样转回 ResolveGroupUnderScratchSink 旧文本结算（逐字不变）。</summary>
        internal static BattleEvent ResolveSpiritGroupWithGatedTraitR2(BattleContext ctx, int owner, UnitState unit, IReadOnlyList<EffectOp> ops, out bool activated)
        {
            BattleEvent scratch;
            if (TryExecuteStructuredGatedTraitR2Spirit(ctx, owner, unit, ops, out activated, out scratch)) return scratch;
            // 🆕 会话479 · W8-R3 · B03-spirit600 5 行（ASH83/ASH8/ASH14/ASH20/ASH32）：只插在 R2 spirit600 未命中之后；
            //    R2 原表/原五条路径/原计数/原断言逐字不动；本 owner 未命中/漂移/Unsupported 一律原样落回下方旧路（⛔ 不半执行）。
            if (TryExecuteStructuredGatedStatBuffSpirit(ctx, owner, unit, ops, out activated, out scratch)) return scratch;
            // 🆕 会话506 · 线 C 付费触发帧（trigger600 UseSpiritStone · 单位卡通用帧）：只插在旧 R2→GSB 之后、旧 ResolveGroupUnderScratchSink 之前。
            //   旧 R2/GSB 已认领的 10 张仍归旧 owner（上面两行先返回）；这里仅当两旧 owner 都未命中时才问新帧：
            //   命中（Rejected=认领零效果 / Executed=逐 ability 先扣费后逐行结算）⇒ 整组结构化接管、旧文本不跑；未命中/Unsupported ⇒ 原样回旧路（零改动）。
            //   activated 供 SpiritAbilityDeferred 既有 `if (activated) EmitAbilityUseTrigger(..., UseSpiritStone, 600)`；scratch 供其 CopySinkTarget（与 R2/GSB 同契约）。
            bool lineCActivated; BattleEvent lineCScratch;
            if (LineCPaidTryExecuteSpirit(ctx, owner, unit, out lineCActivated, out lineCScratch))
            {
                activated = lineCActivated;
                return lineCScratch;
            }
            return ResolveGroupUnderScratchSink(ctx, owner, unit, ops, "灵魂石能力", out activated);
        }

        static bool TryExecuteStructuredGatedTraitR2Spirit(BattleContext ctx, int owner, UnitState unit, IReadOnlyList<EffectOp> ops, out bool activated, out BattleEvent scratch)
        {
            activated = false; scratch = new BattleEvent();
            if (ctx == null || unit == null || unit.Card == null || owner < 0 || owner > 1) return false;
            StructuredGatedTraitR2Plan plan;
            if (!TryGetStructuredGatedTraitR2Plan(unit.Card, out plan) || plan.Channel != "spirit") return false;
            var w = plan.Row;
            // 支付原语仍是旧正文那条付费前缀 op（CostKind=spirit、Cost=triggerValue）；拿不到/对不上 ⇒ 不认领（不猜、不另造算法）。
            EffectOp payOp = null;
            if (ops != null) for (int i = 0; i < ops.Count; i++) { var o = ops[i]; if (o != null && o.Cost > 0 && !o.CostShared) { payOp = o; break; } }
            if (payOp == null || EffectText.CostKindOf(payOp.CostKind) != "spirit" || payOp.Cost != w.TriggerValue)
            {
                StructuredGatedTraitR2UnsupportedForTest++;
                ctx.Log("结构化W8R2·" + plan.CardId + "·spirit600：旧付费前缀缺失/不是 spirit/数额≠triggerValue(" + w.TriggerValue + ") ⇒ 不认领，回旧路");
                return false;
            }
            bool waived = ctx.SuppressCostDepth > 0;   // ResolveSpiritAbilityForced（ASH52 等）：原版触发路径不查余额不扣石；acting≠this ⇒ 门槛不读
            int fo, slot;
            if (!FindSlot(ctx, unit, out fo, out slot)) slot = -1;
            var trig = new TruthAbilityTriggerContext
            {
                TriggerNumber = w.TriggerNumber, Keyword = "spirit", OwnerSeat = owner, Slot = slot,
                ActingCard = waived ? null : unit, TargetCard = unit,
                CurrentSpiritStone = ctx.Players[owner].SpiritStones,
            };
            var g = TruthAbilityGate.Evaluate(ctx, unit, plan.Ability, trig);
            string by = GtR2By(plan, "spirit600");
            if (g == null || !g.Decidable)
            {
                StructuredGatedTraitR2UnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + (g != null ? g.Reason : "gate null") + "）⇒ 本 owner 不认领，整条交回旧路");
                return false;
            }
            StructuredGatedTraitR2ExecutionsForTest++;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredGatedTraitR2RejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 不扣灵魂石、不施加；旧路亦不跑");
                return true;
            }
            // Pass：支付走原版唯一扣款口 ResolveOneCore 的 payOnly 支（普通路：ps.SpiritStones -= Cost + BroadcastUnitSpiritStone；forced 免付档：只记免付+广播）。
            var unpaid = new List<string>();
            bool paid = ResolveOne(ctx, owner, unit, "灵魂石能力", payOp, null, unpaid, payOnly: true);
            if (!paid)
            {
                ctx.Log(by + "：闸通过但旧付费前缀未能支付 ⇒ 0 效果（不半执行）");
                return true;
            }
            // 目标写回：SpiritAbilityDeferred 会把本函数返回的 scratch 三位组抄进刚发的 UseSpiritStone EvtKind.Trigger（同旧 ResolveGroupUnderScratchSink 的 arm 口径）。
            int hit = 0;
            ResolveWithTriggerTargetSink(ctx, scratch, () =>
            {
                if (GtApplyTraitCore(ctx, unit, w.CardId, w.Name, w.TraitNumber, w.TraitValue, w.Expiry, owner, unit.Card.Name, by)) hit = 1;
                if (hit > 0) NoteTriggerTargetSink(ctx, new List<UnitState> { unit });
            });
            if (hit > 0) StructuredGatedTraitR2AppliedTargetsForTest++;
            activated = paid;
            ctx.Log(by + "：triggerValue=" + w.TriggerValue + " 灵魂石门槛通过并已支付" + (waived ? "（免付档）" : "") + " ⇒ addTrait(3) " + (GtTraitKeyOfNumber(w.TraitNumber) ?? "?") + "=" + w.TraitValue
                + "（写入层数 " + TbInternalValue(w.TraitValue) + "）· " + (w.Expiry == GtPerm ? "permanent" : (w.Expiry == GtEnd ? "untilEndOfTurn" : "untilPlayerTurnStart")) + " ⇒ 生效 " + hit + "/1（W8-R2 灵魂石 owner）");
            return true;
        }

        // -------------------------------------------------------------------------------------------------
        //  入口四：AtTurn（TurnStart30 / TurnEnd40）—— 建作业/发事件/出队结算，同 B02 波4 AM67 的形状
        // -------------------------------------------------------------------------------------------------
        internal static bool StructuredGatedTraitR2OwnsAtTurn(CardDef card, string phase)
        {
            StructuredGatedTraitR2Plan p;
            return TryGetStructuredGatedTraitR2Plan(card, out p) && p.Channel == "atturn" && string.Equals(p.Row.Phase, phase, StringComparison.Ordinal);
        }

        /// <summary>ResolveAtTurn 棋盘循环用：-2=非本 owner（旧路逐字照跑）；-1=形状命中但闸 Unsupported（按契约回旧路）；0=Reject（认领、不入作业）；1=Pass（入结构化作业，事件照旧由 EmitAtTurnTriggers 发）。</summary>
        internal static int StructuredGatedTraitR2AtTurnGate(BattleContext ctx, int owner, UnitState u, string phase, bool notInPlayBranch)
        {
            if (ctx == null || u == null || u.Card == null || owner < 0 || owner > 1) return -2;
            StructuredGatedTraitR2Plan plan;
            if (!TryGetStructuredGatedTraitR2Plan(u.Card, out plan) || plan.Channel != "atturn" || !string.Equals(plan.Row.Phase, phase, StringComparison.Ordinal)) return -2;
            var w = plan.Row;
            int fo, slot;
            if (!FindSlot(ctx, u, out fo, out slot)) slot = -1;
            var trig = new TruthAbilityTriggerContext { TriggerNumber = w.TriggerNumber, Keyword = phase, OwnerSeat = owner, Slot = slot, ActingCard = null, TargetCard = null };
            var g = TruthAbilityGate.Evaluate(ctx, u, plan.Ability, trig);
            string by = GtR2By(plan, phase);
            if (g == null || !g.Decidable)
            {
                StructuredGatedTraitR2UnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + (g != null ? g.Reason : "gate null") + "）⇒ 本 owner 不认领，整条交回旧路");
                return -1;
            }
            StructuredGatedTraitR2ExecutionsForTest++;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredGatedTraitR2RejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "；读字段 " + string.Join(",", g.FieldsRead) + "）⇒ 触发了但不入作业、不施加（旧正文不跑）");
                return 0;
            }
            return 1;
        }

        /// <summary>AtTurnUnitJobDeferred 的 R2 出队体：重验同一闸 → truth 目标解算（随机裁剪用既有 ctx.GetRandomInt 表）→ 逐目标 GtApplyTraitCore。</summary>
        internal static int ExecuteStructuredGatedTraitR2AtTurnUnit(BattleContext ctx, int owner, UnitState carrier, string label)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            StructuredGatedTraitR2Plan plan;
            if (!TryGetStructuredGatedTraitR2Plan(carrier.Card, out plan) || plan.Channel != "atturn") return 0;
            var w = plan.Row;
            int seat = owner;
            if (seat != 0 && seat != 1) { seat = carrier.OwnerSeat >= 0 ? carrier.OwnerSeat : -1; if (seat < 0) { int found; FindUnit(ctx, carrier, out found, out _); seat = found; } }
            if (seat < 0) { ctx.Log("⚠️ W8R2 at-turn：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            int fo, slot;
            if (!FindSlot(ctx, carrier, out fo, out slot)) slot = -1;
            var trig = new TruthAbilityTriggerContext { TriggerNumber = w.TriggerNumber, Keyword = w.Phase, OwnerSeat = seat, Slot = slot, ActingCard = null, TargetCard = null };
            string by = GtR2By(plan, w.Phase) + (string.IsNullOrEmpty(label) ? "" : "·" + label);
            // 🆕 会话478 首跑实证（TAU10 6 红同因）：TurnEnd(40) 的作业是在 EndTurn 广播那一刻建的，闸当时已 Pass；
            //   出队结算发生在 Active 已轮到对手之后，若在此重验 `boardCriteria.playerTurn=10(Self)` 必然 Reject
            //   （实测 r2Exec=1/r2Applied=0，ctx 日志「出队重验闸未通过 Reject/boardCriteria playerTurn=10」）。
            //   原版 OnTurnEnd(isPlayerTurn) 读的是**触发拍**的回合归属 ⇒ turn_end 以入队拍的 Pass 为快照，不在换人后重验。
            //   TurnStart(30) 出队时 Active 仍=本座，照旧重验（TAU7 已实跑 16 seeds 通过）。
            bool turnEndSnapshot = w.TriggerNumber == 40 && string.Equals(w.Phase, "turn_end", StringComparison.Ordinal);
            if (!turnEndSnapshot)
            {
                var g = TruthAbilityGate.Evaluate(ctx, carrier, plan.Ability, trig);
                if (g == null || !g.Decidable || g.Verdict != GateVerdict.Pass)
                {
                    ctx.Log(by + "：出队重验闸未通过（" + (g != null ? g.Verdict + "/" + g.Reason : "gate null") + "）⇒ 0 效果");
                    return 0;
                }
            }
            else ctx.Log(by + "：turn_end 闸在入队触发拍已 Pass（owner " + seat + "）⇒ 出队按该快照结算，不在 Active 切换后重验 playerTurn");
            var targets = GtR2ResolveAtTurnTargets(ctx, seat, carrier, plan);
            if (targets == null) { ctx.Log(by + "：truth 目标解算判不了 ⇒ 本行不结算（⛔ 不半执行）"); return 0; }
            NoteTriggerTargetSink(ctx, targets);
            int hit = 0;
            string sourceName = carrier.Card.Name ?? w.Name;
            for (int i = 0; i < targets.Count; i++)
                if (GtApplyTraitCore(ctx, targets[i], w.CardId, w.Name, w.TraitNumber, w.TraitValue, w.Expiry, seat, sourceName, by)) hit++;
            StructuredGatedTraitR2AppliedTargetsForTest += hit;
            ctx.Log(by + "：`chosenAbility " + w.Ca + "` addTrait(3) " + (GtTraitKeyOfNumber(w.TraitNumber) ?? "?") + "=" + w.TraitValue + " · " + (w.Expiry == GtPerm ? "permanent" : (w.Expiry == GtEnd ? "untilEndOfTurn" : "untilPlayerTurnStart"))
                + " · truth ta=" + w.LogicTa + (targets.Count > 0 ? " ⇒ 目标 " + targets[0].Name + (targets.Count > 1 ? " 等" : "") : " ⇒ 无合法目标") + " ⇒ 生效 " + hit + "（W8-R2 at-turn owner；旧正文不跑）");
            return hit;
        }

        static List<UnitState> GtR2ResolveAtTurnTargets(BattleContext ctx, int owner, UnitState carrier, StructuredGatedTraitR2Plan plan)
        {
            if (ctx == null || carrier == null || plan == null || plan.Row == null || plan.Logic == null) return null;
            var w = plan.Row;
            var tc = plan.Logic.targetCriteria;
            if (tc == null) return null;
            if (w.LogicTa == 10)
            {
                // TAU7：交给 B02 波3 唯一解析器（ta10 逐候选 Matches / cond220 exclude / PlayOrder 池序 / maxTargets=1 selectMethod0 → ctx.GetRandomInt 一次）。
                var fake = new StructuredDamageHealWave3Plan
                {
                    CardId = plan.CardId, Logic = plan.Logic, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Ta = 10, Keyword = null, TacticLane = false,
                    Row = new StructuredDamageHealWave3Row
                    {
                        CardId = plan.CardId, TriggerNumber = w.TriggerNumber, Keyword = null, Ca = w.Ca, Ta = 10,
                        FriendlyUnits = tc.friendlyUnits, EnemyUnits = tc.enemyUnits, IncludeHero = tc.includeHero, IncludeMinions = tc.includeMinions, IncludeRemnants = tc.includeRemnants,
                        ConditionsFilter = tc.conditionsFilter, ExcludeCondition = tc.excludeCondition, MaxTargets = tc.maxTargets, TargetSelectMethod = tc.targetSelectMethod,
                        KeywordFilter = tc.keywordFilter, ExcludeRace = tc.excludeRace, TraitsFilter = tc.traitsFilter, ExcludeTrait = tc.excludeTrait,
                    },
                };
                return ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, null, fake);
            }
            if (w.LogicTa == 100)
            {
                // TAU10：相邻资格与 truth 36 格同由全局 TargetCriteriaEval.Matches(ta=100 尾判 CandidateAdjacentTo) 给出。
                // 🆕 会话478 合并订正：W7 的私有 TwAdjacentUnitsOriginal 绕行已被遗留小修A删除并由 TbResolveAdjacentTargetsByCriteria 收口
                // （全局 CandidateAdjacentTo 已按原版 MinionManager.GetAdjacentUnits 修好：i==0 邻己方督军、载体=督军两翼内格）。
                // 这里直接复用同一份 ta100 解析器（候选池=双方棋盘+督军、alive、逐候选 Matches、PlayOrder 序），
                // 返回后本函数仍按 truth tc.maxTargets/GetRandomInt 做随机裁剪（W8 独有口径保持不动）。
                var adj = TbResolveAdjacentTargetsByCriteria(ctx, owner, carrier, tc, null, "结构化W8R2·" + plan.CardId);
                if (adj == null) return null;
                // 会话478 首跑实证：上面这一份已经是「ta=100 原样 + 全局 Matches」的最终合法目标表（含 friendly/includeMinions/
                // traitsFilter70 excludeTrait=1/maxTargets 以外的全部 36 格与相邻尾判，且已 alive/去重/PlayOrder）。旧版在此又把
                // TargetsAffected 改 10 再 Matches 一次，把 ta100 尾判改成点选语义 ⇒ 全部候选被拒、TAU10 applied=0。现直接沿用 adj。
                var kept = new List<UnitState>(adj.Count);
                for (int i = 0; i < adj.Count; i++) if (adj[i] != null && adj[i].IsAlive && !kept.Contains(adj[i])) kept.Add(adj[i]);
                int maxT = tc.maxTargets;
                if (maxT > 0 && kept.Count > maxT)
                {
                    if (tc.targetSelectMethod != 0) { ctx.Log("结构化W8R2·" + plan.CardId + "：targetSelectMethod=" + tc.targetSelectMethod + " 本族未接 ⇒ 不结算（不猜）"); return null; }
                    // 原版 AbilityLogic__GetTargets.c:1252-1273 default random：循环 maxT 次 GetRandomInt(0,当前个数) 取一个并移除（同 Wave3 同一算式）。
                    var copy = new List<UnitState>(kept);
                    kept.Clear();
                    for (int i = 0; i < maxT && copy.Count > 0; i++)
                    {
                        int idx = ctx.GetRandomInt(0, copy.Count);
                        kept.Add(copy[idx]);
                        copy.RemoveAt(idx);
                    }
                }
                return kept;
            }
            return null;
        }

        // -------------------------------------------------------------------------------------------------
        //  入口五：战术正文（Heliotrophos）—— EffectResolver.PlayTacticBodyDeferred 最外层分叉
        // -------------------------------------------------------------------------------------------------
        /// <summary>战术正文最外层分叉：命中 W8-R2 战术行（且 chosen 不带 Synapse —— 同 W2 口径，旧突触复读只认 ResolveOps）⇒ 本 owner；
        /// 未命中/漂移/Unsupported/chosen 带 Synapse ⇒ 先问会话479 W8-R3a 带闸控场战术行（BL50；闸可判定即认领）⇒ 仍未认领才原样转回既有最外层 RunTacticBodyOpsWithSpecialBuffOwner（W5休眠→W6→W4→W2→…→旧路）。</summary>
        internal static void RunTacticBodyOpsWithGatedTraitR2Owner(BattleContext ctx, int p, CardDef card, CardInstance inst, List<EffectOp> ops, UnitState chosen,
                                                                   List<string> unresolvedSink, bool[] paidFlags, List<BattleEvent> groupSinks, int[] groupOfOp)
        {
            if (StructuredGatedTraitR2OwnsTacticBody(card, chosen) && TryExecuteStructuredGatedTraitR2Tactic(ctx, p, card, chosen)) return;
            // 🆕 会话479 · W8-R3a：R2 未认领 ⇒ 先问带闸控场战术（BL50 trigger0 ca110 destroy；选中上述 R2 最外层 wrapper 作唯一插入点 = 全战术链最先被调到的那层，且只插在 R2 未命中之后，R1/R2/W5/W6 优先级逐字不变）。
            if (TryExecuteStructuredGatedControlR3Tactic(ctx, p, card, chosen)) return;
            // 🆕 会话479 · T9 / B13：R3a 未认领 ⇒ 再问 triggerEffectInCard(ca260) 模板触发族（ASH43 / ASH46 / GOF41；自有白名单/严格形状闸/计数，命中即整副正文结构化结算；未命中逐字下落）。
            if (TryExecuteStructuredTriggerEffectInCardTactic(ctx, p, card, chosen)) return;
            // ✅ 会话480 · B13：T9 未命中 ⇒ 问 SAU52 Self-Destruction（战术 trigger0 ca260 → 模板 a3f0…：boardCriteria 闸 + ca15 doDamageAndDestroySelf；自有单行白名单/严格形状闸/模板闸/计数，未命中逐字下落）。
            if (TryExecuteStructuredSelfDestruct52Tactic(ctx, p, card, chosen)) return;
            // ✅ 会话481 · B481：SAU52 未命中 ⇒ 再问 GOF31 Cloud of Smoke 整卡 3 行 FollowUp410（自有单行白名单/形状闸/模板闸/独立计数，命中即整卡结构化并返回；未命中/漂移逐字下落）。
            if (TryExecuteStructuredFollowUp410Tactic(ctx, p, card, chosen)) return;
            // ✅ 会话482 · B482-A：GOF31 未命中 ⇒ 再问 GSC45 Underground Network 整卡（唯一白名单 GSC45；ability[0] 两行 ca100 createCardInHand → ca50 buffHand；自有严格形状闸/独立计数，命中即整卡结构化并返回、旧正文 create+costmore 不跑；未命中/漂移逐字下落）。
            if (TryExecuteStructuredGsc45Tactic(ctx, p, card, chosen)) return;
            // ✅ 会话483 · B483-A：GSC45 未命中 ⇒ 再问 ASH73 Whirling Death 整卡 3 行（自有单行白名单/整卡形状闸/独立计数，命中即整卡结构化并返回；未命中/漂移逐字下落）。
            if (TryExecuteStructuredAsh73Tactic(ctx, p, card, inst, chosen)) return;
            RunTacticBodyOpsWithSpecialBuffOwner(ctx, p, card, inst, ops, chosen, unresolvedSink, paidFlags, groupSinks, groupOfOp);
        }

        internal static bool StructuredGatedTraitR2OwnsTacticBody(CardDef card, UnitState chosen)
        {
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            StructuredGatedTraitR2Plan p;
            return TryGetStructuredGatedTraitR2Plan(card, out p) && p.Channel == "tactic";
        }

        static bool TryExecuteStructuredGatedTraitR2Tactic(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            StructuredGatedTraitR2Plan plan;
            if (!TryGetStructuredGatedTraitR2Plan(card, out plan) || plan.Channel != "tactic") return false;
            var w = plan.Row;
            // 战术牌没有 UnitState 载体：TruthAbilityGate 以 thisCard=null 判；trigger0 在 skip 表内 ⇒ abilityContext50 被原版跳过（NonGate）。
            var trig = new TruthAbilityTriggerContext { TriggerNumber = w.TriggerNumber, Keyword = "tactic", OwnerSeat = owner, Slot = -1, ActingCard = chosen, TargetCard = chosen };
            var g = TruthAbilityGate.Evaluate(ctx, null, plan.Ability, trig);
            string by = GtR2By(plan, "tactic");
            if (g == null || !g.Decidable)
            {
                StructuredGatedTraitR2UnsupportedForTest++;
                ctx.Log(by + "：ability 闸判不了（" + (g != null ? g.Reason : "gate null") + "）⇒ 本 owner 不认领，转回既有正文链");
                return false;
            }
            StructuredGatedTraitR2ExecutionsForTest++;
            if (g.Verdict == GateVerdict.Reject)
            {
                StructuredGatedTraitR2RejectedForTest++;
                ctx.Log(by + "：ability 闸拒绝（" + g.Reason + "）⇒ 0 效果，旧正文不跑");
                return true;
            }
            int hit = chosen != null && GtApplyTraitCore(ctx, chosen, w.CardId, w.Name, w.TraitNumber, w.TraitValue, w.Expiry, owner, card.Name ?? w.Name, by) ? 1 : 0;
            if (hit > 0) StructuredGatedTraitR2AppliedTargetsForTest++;
            ctx.Log(by + "：触发0 ThisCardPlayed（abilityContext50 原版 skip ⇒ 非闸）· ca30 ta30 点定 ⇒ addTrait(3) " + (GtTraitKeyOfNumber(w.TraitNumber) ?? "?") + "=" + w.TraitValue
                + "（写入层数 " + TbInternalValue(w.TraitValue) + "）· untilEndOfTurn ⇒ 落 " + (chosen != null ? chosen.Name : "null") + " ⇒ 生效 " + hit + "/1（W8-R2 战术 owner；旧正文不跑）");
            return true;
        }

        /// <summary>仅供自检：直接调同一战术执行体（参数 chosen=null/残骸/阵亡 ⇒ 验证无效目标不施加；不计入生产入口，不强制放行闸）。
        /// 返回 true = 本 owner 认领（Pass 或 Reject；实际命中数看 AppliedTargets 计数增量）。</summary>
        public static bool StructuredGatedTraitR2TacticBodyProbeForTest(BattleContext ctx, int owner, CardDef card, UnitState chosen)
        {
            return TryExecuteStructuredGatedTraitR2Tactic(ctx, owner, card, chosen);
        }
    }
}
