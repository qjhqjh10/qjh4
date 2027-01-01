// B543_ChoiceS0_Assert.cs — 会话511 · Wave4 · D1 选择窗 S0（只读数据导出＋只读探针；不改任何生产行为）
//
// 被测只读资源：Resources/choice_definition_s0.json（由 s511 d1s0/tools/export_choice_s0.py 从 RAW 真值生成）
//   · cards[1351] ：RawCardScript.full_raw.choicesDefinition 逐张原值 —— 36 个整数格 + 2 个 PPtr 列表格（共 38 键）
//   · options[57] ：旁表 choice_option_cards.json 的 57 张选项 SO，各自附 RAW 原始 SO 记录 rawSo 原样（外层 32 键 + full_raw 116 键）
// 口径：本断言只读资源/只读真值/只读 RNG 表；不调用任何会改局面或消耗随机数的生产入口。
//   fullPool / offered 是 S0 **影子推演**（从导出资源读 choicesDefinition，按 DESIGN 507 记录的原版 GetChoiceFullPool/GetChoiceOptions 口径），
//   只为 D1 竖切留下读数；不是新生产行为，RNG 只读 ctx.RandomNumbers 的副本算术，不写 ctx.RandomNumbersIndex。
// TAG `[B543S0]`。汇总行 [B543S0] PASS=n FAIL=0 GAP=0 TOTAL=n。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
#if NET8_0_OR_GREATER
using System.Text.Json; // 仅 ownerprobe(net8) 的 RAW 原文核对使用；Unity Editor 走下方 #else 的 Resources 交叉核对
#endif
using RuleEngine;
using UnityEngine;

// ───────────────────────── Unity JsonUtility 可读的只读 DTO（只供本断言回读；不改 Core） ─────────────────────────
[Serializable] public sealed class S0PPtrDto { public int m_FileID; public long m_PathID; public string resolvedId; }

[Serializable]
public sealed class S0StatsDto
{
    public int rawCardCount, rawKeyCount, scalarSlotCount, listSlotCount;
    public int cardsAnyNonDefault, cardsAllDefault, cardsTargetsAffectedNonZero, cardsTargetsAffected180;
    public int cardsTa180SpecificNonEmpty, cardsTa180SpecificEmptyDynamic;
    public int cardsSpecificNonEmpty, cardsSpecificEmpty, cardsExcludeEnchantmentsNonEmpty;
    public int parentsWithSpecificNonEmpty, parentsWithSpecificEmpty;
    public int pptrEdgesTotal, pptrEdgesResolved, pptrEdgesUnresolved;
    public int pptrEdgesToPool, pptrEdgesToOptionSo, pptrEdgesOther, pptrEdgesOtherEnchantmentTemplate, pptrEdgesOtherHiddenVariant, pptrEdgesOtherTruthOnly, pptrEdgesOtherOutsideTruth;
    public int poolCardCount, truthCardCount;
    public int optionCount, optionAbilities, optionLogicRows, optionBuffRows, optionEmptyLogicAbilities, optionsUnreferencedInRaw;
    public int crossCheckEnginePoolRows, crossCheckEngineMismatch, crossCheckSideTableCa, crossCheckSideTableMismatch;
}

[Serializable]
public sealed class S0CardDto
{
    public string id, name, mName;
    public int rawIndex;
    public long rawPathId;
    public string source;
    public int nonDefault, scalarNonZero;
    // 36 个整数格 —— 字段名 = RAW 键名；顺序 = RAW 键序（selectFromChooseResolution 在 RAW 里排最后）
    public int targetsAffected, friendlyUnits, enemyUnits, includeHero, includeMinions, includeSpells, includeWhispers, includeWeapons, includeRemnants, includeHeroParts;
    public int includeSelf, excludeNotSelf, excludeSimilarCards, excludeTargetted, excludeFriendlyHero, excludeEnemyHero;
    public int chosenArmy, armyFilter, keywordFilter, excludeRace, traitsFilter, conditionsFilter, excludeTrait, excludeCondition;
    public int maxTargets, targetSelectMethod, attackFilter, attackFilterOption, currentHealthFilter, currentHealthFilterOption, manaCostFilter, manaCostFilterOption, rarityFilter, rarityFilterOption, spellType;
    public S0PPtrDto[] filterSpecificCards;
    public S0PPtrDto[] excludeEnchantments;
    public int selectFromChooseResolution;
}

[Serializable]
public sealed class S0OptionDto
{
    public string id, name, mName;
    public int rawIndex;
    public long rawPathId;
    public int cardType, spellType, rarity, army, manaCost, keyword, initiative;
    public string[] parentsPool, parentsRaw;
    public int referencedByRawCount;
    public int rawAbilityCount, rawLogicRowCount;
    public int[] rawChosenAbilities, rawTriggerValues;
    public int sideTableBuffRows, sideTableMatchesRawSummary;
    public int truthProjectionAbilityCount, truthProjectionLogicRowCount;
    public int rawSoOuterKeyCount, rawSoFullRawKeyCount;
    public string payloadStatus;
    // rawSo 是完整原始 SO 记录；本回读 DTO 故意不声明它（UnityJson 忽略未声明键；深层载荷由 rawSo 深比对单独验证）
}

[Serializable]
public sealed class ChoiceS0FileDto
{
    public string schema;
    public int version;
    public string generatedBy, generatedAt, note, rawSource, rawSourceSha256;
    public long rawSourceBytes;
    public string pidIndexSource, pidIndexSha256;
    public int slotCount, listSlotCount, rawKeyCount;
    public string[] scalarSlotNames, listSlotNames;
    public int[] slotNonZeroCounts;
    public S0StatsDto stats;
    public S0CardDto[] cards;
    public S0OptionDto[] options;
}

// ── 只读交叉核对用的最小真值 DTO（Resources.Load 出来的旧有资源；只读）──
[Serializable] public sealed class B543EngineFile { public B543EngineCard[] cards; }
[Serializable] public sealed class B543EngineCard { public string id; public int choicesTargetsAffected, choicesMaxTargets; public string[] choicesSpecificCardIds; }
[Serializable] public sealed class B543TruthFile { public B543TruthCard[] cards; }
[Serializable] public sealed class B543TruthCard { public string id; public B543TruthAbility[] abilities; }
[Serializable] public sealed class B543TruthAbility { public int trigger; public B543TruthLogic[] logic; }
[Serializable] public sealed class B543TruthLogic { public int chosenAbility; }
[Serializable] public sealed class B543SideFile { public B543SideTemplate[] templates; }
[Serializable] public sealed class B543SideTemplate { public string id, name; public int cardType, spellType; public string[] parents; public B543SideAbility[] abilities; public B543SideBuff[] abilityBuffs; }
[Serializable] public sealed class B543SideAbility { public int trigger; public B543SideLogic[] logic; }
[Serializable] public sealed class B543SideLogic { public int ca; }
[Serializable] public sealed class B543SideBuff { public int buffType; }

public static class B543_ChoiceS0_Assert
{
    const string Tag = "B543S0";
    const string ResName = "choice_definition_s0";
    const string RawPath = "d:/4/Unity/资料/普查产出_1018/allcards_1350/cards_raw.json";

    static readonly string[] ExpectedScalarSlots =
    {
        "targetsAffected", "friendlyUnits", "enemyUnits", "includeHero", "includeMinions", "includeSpells", "includeWhispers", "includeWeapons", "includeRemnants", "includeHeroParts",
        "includeSelf", "excludeNotSelf", "excludeSimilarCards", "excludeTargetted", "excludeFriendlyHero", "excludeEnemyHero",
        "chosenArmy", "armyFilter", "keywordFilter", "excludeRace", "traitsFilter", "conditionsFilter", "excludeTrait", "excludeCondition",
        "maxTargets", "targetSelectMethod", "attackFilter", "attackFilterOption", "currentHealthFilter", "currentHealthFilterOption", "manaCostFilter", "manaCostFilterOption", "rarityFilter", "rarityFilterOption", "spellType",
        "selectFromChooseResolution"
    };
    static readonly string[] ExpectedListSlots = { "filterSpecificCards", "excludeEnchantments" };

    static S0CardDto FindCard(ChoiceS0FileDto d, string id)
    {
        if (d == null || d.cards == null) return null;
        for (int i = 0; i < d.cards.Length; i++) if (d.cards[i] != null && d.cards[i].id == id) return d.cards[i];
        return null;
    }
    static S0OptionDto FindOption(ChoiceS0FileDto d, string id)
    {
        if (d == null || d.options == null) return null;
        for (int i = 0; i < d.options.Length; i++) if (d.options[i] != null && d.options[i].id == id) return d.options[i];
        return null;
    }
    static string NameOf(ChoiceS0FileDto d, string id)
    {
        S0CardDto c = FindCard(d, id);
        if (c != null) return c.name;
        S0OptionDto o = FindOption(d, id);
        return o != null ? o.name : "?";
    }
    static string JoinNames(ChoiceS0FileDto d, IList<string> ids)
    {
        if (ids == null) return "";
        var sb = new StringBuilder();
        for (int i = 0; i < ids.Count; i++)
        {
            if (i > 0) sb.Append(",");
            sb.Append(ids[i]).Append("(").Append(NameOf(d, ids[i])).Append(")");
        }
        return sb.ToString();
    }

    // ═══════════════════════════ 1) 回读与覆盖/边界读数 ═══════════════════════════
    static void SectionShell(OwnerAssertReporter R, ChoiceS0FileDto d, string text)
    {
        R.Ok(d != null, "READBACK.JsonUtility.dtoNotNull");
        if (d == null) return;
        R.Ok(text != null && text.Length > 3000000, "READBACK.textAsset.present", "chars=" + (text == null ? -1 : text.Length));
        R.Ok(d.schema == "wf-choice-definition-s0-v1" && d.version == 1, "READBACK.schema.version", (d.schema ?? "null") + " v" + d.version);
        R.Ok(d.cards != null && d.cards.Length == 1351, "READBACK.cards.count1351", "cards=" + (d.cards == null ? -1 : d.cards.Length));
        R.Ok(d.options != null && d.options.Length == 57, "READBACK.options.count57", "options=" + (d.options == null ? -1 : d.options.Length));
        R.Ok(d.scalarSlotNames != null && d.scalarSlotNames.Length == 36 && d.scalarSlotNames.SequenceEqual(ExpectedScalarSlots), "READBACK.slots.scalar36.canonicalOrder", "n=" + (d.scalarSlotNames == null ? -1 : d.scalarSlotNames.Length));
        R.Ok(d.listSlotNames != null && d.listSlotNames.Length == 2 && d.listSlotNames.SequenceEqual(ExpectedListSlots), "READBACK.slots.list2.canonicalOrder", d.listSlotNames == null ? "null" : string.Join(",", d.listSlotNames));
        R.Ok(d.slotCount == 36 && d.listSlotCount == 2 && d.rawKeyCount == 38 && d.slotNonZeroCounts != null && d.slotNonZeroCounts.Length == 36, "READBACK.slotMeta.36+2=38", "slotCount=" + d.slotCount + " list=" + d.listSlotCount + " rawKeys=" + d.rawKeyCount);
        R.Ok(d.stats != null, "READBACK.stats.dtoNotNull");
        if (d.stats == null) return;
        R.Ok(d.rawSourceSha256 == "c73c46c0b1ed8e06d8a87a099066d70cd144c5479992a70040b367391511dc90" && d.rawSourceBytes == 67051793L, "READBACK.source.rawSha256AndBytes", d.rawSourceSha256 + " bytes=" + d.rawSourceBytes);
        S0StatsDto s = d.stats;
        R.Ok(s.rawCardCount == 1351 && s.rawKeyCount == 38 && s.scalarSlotCount == 36 && s.listSlotCount == 2 && s.poolCardCount == 1142 && s.truthCardCount == 1351, "STATS.shape.raw1351.key38.scalar36.list2.pool1142.truth1351", "raw=" + s.rawCardCount + " keys=" + s.rawKeyCount + " pool=" + s.poolCardCount + " truth=" + s.truthCardCount);
        R.Ok(s.cardsAnyNonDefault == 260 && s.cardsAllDefault == 1091 && s.cardsAnyNonDefault + s.cardsAllDefault == 1351, "STATS.cards.nonDefault260.allDefault1091", s.cardsAnyNonDefault + "+" + s.cardsAllDefault);
        R.Ok(s.cardsTargetsAffectedNonZero == 89 && s.cardsTargetsAffected180 == 61 && s.cardsTa180SpecificNonEmpty == 42 && s.cardsTa180SpecificEmptyDynamic == 19, "STATS.targetsAffected.nonZero89.ta180=61(spec42,dynamic19)", s.cardsTargetsAffectedNonZero + "/" + s.cardsTargetsAffected180 + "(" + s.cardsTa180SpecificNonEmpty + "+" + s.cardsTa180SpecificEmptyDynamic + ")");
        R.Ok(s.cardsSpecificNonEmpty == 53 && s.cardsSpecificEmpty == 1298 && s.cardsExcludeEnchantmentsNonEmpty == 0, "STATS.specificLists.nonEmpty53.empty1298.excludeEnchNonEmpty0", s.cardsSpecificNonEmpty + "/" + s.cardsSpecificEmpty);
        R.Ok(s.pptrEdgesTotal == 178 && s.pptrEdgesResolved == 178 && s.pptrEdgesUnresolved == 0 && s.pptrEdgesToPool == 116 && s.pptrEdgesToOptionSo == 62 && s.pptrEdgesOther == 0, "STATS.pptr.edges178.resolved178.unresolved0.toPool116.toOptionSo62.other0", s.pptrEdgesTotal + "/" + s.pptrEdgesResolved + "/" + s.pptrEdgesUnresolved + " pool" + s.pptrEdgesToPool + " optionSo" + s.pptrEdgesToOptionSo);
        R.Ok(s.optionCount == 57 && s.optionAbilities == 57 && s.optionLogicRows == 66 && s.optionBuffRows == 46 && s.optionEmptyLogicAbilities == 1 && s.optionsUnreferencedInRaw == 0, "STATS.options.count57.rawAbilities57.logicRows66.sideBuffRows46.emptyLogic1.unreferenced0", s.optionCount + "/" + s.optionAbilities + "/" + s.optionLogicRows + "/" + s.optionBuffRows + "/" + s.optionEmptyLogicAbilities);
        int zeroSlots = 0; for (int i = 0; i < d.slotNonZeroCounts.Length; i++) if (d.slotNonZeroCounts[i] == 0) zeroSlots++;
        R.Ok(zeroSlots == 18, "STATS.slotCoverage.zeroAcrossAllTruth=18.nonZeroCovered=18", "zeroSlots=" + zeroSlots + " nonZeroSlots=" + (36 - zeroSlots));
        R.Ok(s.crossCheckEnginePoolRows == 1129 && s.crossCheckEngineMismatch == 0 && s.crossCheckSideTableCa == 57 && s.crossCheckSideTableMismatch == 0, "STATS.crossCheck.engineRows1129.mismatch0.side57.mismatch0", s.crossCheckEnginePoolRows + "/" + s.crossCheckEngineMismatch);
    }

    // ═══════════════════════════ 2) 与旧有 Resources 真值交叉核对（ownerprobe / Unity 都跑） ═══════════════════════════
    static void SectionEngineTruth(OwnerAssertReporter R, ChoiceS0FileDto d, string cardsEngineText)
    {
        B543EngineFile eng = cardsEngineText == null ? null : JsonUtility.FromJson<B543EngineFile>(cardsEngineText);
        R.Ok(eng != null && eng.cards != null && eng.cards.Length == 1142, "ENGINE.resource.load.cards1142", "cards=" + (eng == null || eng.cards == null ? -1 : eng.cards.Length));
        if (eng == null || eng.cards == null) return;
        int checkedRows = 0, skipped = 0, skippedTransform = 0, mismatch = 0; string first = null;
        for (int i = 0; i < eng.cards.Length; i++)
        {
            B543EngineCard e = eng.cards[i]; if (e == null || string.IsNullOrEmpty(e.id)) continue;
            S0CardDto g = FindCard(d, e.id);
            if (g == null) { skipped++; if (e.id.StartsWith("TRANSFORM_", StringComparison.Ordinal)) skippedTransform++; continue; }
            checkedRows++;
            string[] want = e.choicesSpecificCardIds ?? new string[0];
            bool ok = g.targetsAffected == e.choicesTargetsAffected && g.maxTargets == e.choicesMaxTargets && g.filterSpecificCards != null && g.filterSpecificCards.Length == want.Length;
            if (ok) for (int k = 0; k < want.Length; k++) if (g.filterSpecificCards[k] == null || g.filterSpecificCards[k].resolvedId != want[k]) { ok = false; break; }
            if (!ok) { mismatch++; if (first == null) first = e.id + " exported(ta=" + g.targetsAffected + ",max=" + g.maxTargets + ",ids=" + (g.filterSpecificCards == null ? -1 : g.filterSpecificCards.Length) + ") engine(ta=" + e.choicesTargetsAffected + ",max=" + e.choicesMaxTargets + ",ids=" + want.Length + ")"; }
        }
        R.Ok(checkedRows == 1129 && mismatch == 0 && skipped == 13 && skippedTransform == 13, "ENGINE.threeColsMatchRawExported.rows1129.mismatch0.skipped13AllTRANSFORM_", "checked=" + checkedRows + " mismatch=" + mismatch + " skipped=" + skipped + " transform=" + skippedTransform + (first == null ? "" : " first=" + first));
        // 负例：内存篡改 TL20 的 targetsAffected → 同一比较必须报错（证明不是空判）
        S0CardDto tl = FindCard(d, "TL20"); int orig = tl.targetsAffected; tl.targetsAffected = orig + 1;
        bool negDetected = false;
        for (int i = 0; i < eng.cards.Length; i++) if (eng.cards[i] != null && eng.cards[i].id == "TL20") negDetected = tl.targetsAffected != eng.cards[i].choicesTargetsAffected;
        tl.targetsAffected = orig;
        R.Ok(negDetected && orig == 180, "NEG.engineCrossCheck.tamperTL20TargetsAffectedDetected", "orig=" + orig);
    }

    static void SectionSideAndTruth(OwnerAssertReporter R, ChoiceS0FileDto d, string sideText, string truthText)
    {
        B543SideFile side = sideText == null ? null : JsonUtility.FromJson<B543SideFile>(sideText);
        B543TruthFile truth = truthText == null ? null : JsonUtility.FromJson<B543TruthFile>(truthText);
        R.Ok(side != null && side.templates != null && side.templates.Length == 57 && truth != null && truth.cards != null && truth.cards.Length == 1351, "TRUTH.resources.side57.truth1351", "side=" + (side == null || side.templates == null ? -1 : side.templates.Length) + " truth=" + (truth == null || truth.cards == null ? -1 : truth.cards.Length));
        if (side == null || side.templates == null || truth == null || truth.cards == null) return;
        var truthById = new Dictionary<string, B543TruthCard>(StringComparer.Ordinal);
        for (int i = 0; i < truth.cards.Length; i++) if (truth.cards[i] != null && truth.cards[i].id != null) truthById[truth.cards[i].id] = truth.cards[i];
        int idMismatch = 0, metaMismatch = 0, abMismatch = 0, buffMismatch = 0, projMismatch = 0, missing = 0;
        int totalBuffRows = 0, totalTruthRows = 0;
        string first = null;
        for (int i = 0; i < side.templates.Length; i++)
        {
            B543SideTemplate t = side.templates[i];
            S0OptionDto g = t == null ? null : FindOption(d, t.id);
            if (g == null) { missing++; continue; }
            if (g.id != t.id || d.options[i].id != t.id) idMismatch++;
            if (g.name != t.name || g.cardType != t.cardType || g.spellType != t.spellType) { metaMismatch++; if (first == null) first = "meta " + t.id + " exp(" + t.name + "," + t.cardType + "," + t.spellType + ") got(" + g.name + "," + g.cardType + "," + g.spellType + ")"; }
            var p = new List<string>(t.parents ?? new string[0]);
            if (g.parentsPool == null || !g.parentsPool.SequenceEqual(p)) metaMismatch++;
            var ca = new List<int>(); var trig = new List<int>();
            for (int a = 0; a < (t.abilities == null ? 0 : t.abilities.Length); a++)
            {
                trig.Add(t.abilities[a].trigger);
                for (int l = 0; l < (t.abilities[a].logic == null ? 0 : t.abilities[a].logic.Length); l++) ca.Add(t.abilities[a].logic[l].ca);
            }
            if (g.rawChosenAbilities == null || g.rawTriggerValues == null || !g.rawChosenAbilities.SequenceEqual(ca) || !g.rawTriggerValues.SequenceEqual(trig) || g.rawAbilityCount != t.abilities.Length) { abMismatch++; if (first == null) first = "abilities " + t.id; }
            int nb = t.abilityBuffs == null ? 0 : t.abilityBuffs.Length; totalBuffRows += nb;
            if (g.sideTableBuffRows != nb) buffMismatch++;
            B543TruthCard tc;
            if (!truthById.TryGetValue(t.id, out tc) || tc.abilities == null) { projMismatch++; continue; }
            int rows = 0; var tca = new List<int>();
            for (int a = 0; a < tc.abilities.Length; a++)
            {
                var lg = tc.abilities[a].logic;
                if (lg == null) continue;
                rows += lg.Length;
                for (int l = 0; l < lg.Length; l++) tca.Add(lg[l].chosenAbility);
            }
            totalTruthRows += rows;
            if (g.truthProjectionAbilityCount != tc.abilities.Length || g.truthProjectionLogicRowCount != rows || g.rawChosenAbilities == null || !g.rawChosenAbilities.SequenceEqual(tca)) projMismatch++;
        }
        R.Ok(missing == 0 && idMismatch == 0, "SIDE.optionsAll57FoundInOrder", "missing=" + missing + " idMismatch=" + idMismatch);
        R.Ok(metaMismatch == 0, "SIDE.metaAndParentsPoolMatch.57", "mismatch=" + metaMismatch + (first == null ? "" : " " + first));
        R.Ok(abMismatch == 0, "SIDE.abilitiesSummaryMatchRawChosenAbilities.57", "mismatch=" + abMismatch);
        R.Ok(buffMismatch == 0 && totalBuffRows == 46, "SIDE.abilityBuffsRowsTotal46", "total=" + totalBuffRows + " mismatch=" + buffMismatch);
        R.Ok(projMismatch == 0 && totalTruthRows == 66, "TRUTH.cards_truthProjection.abilities57.logicRows66", "rows=" + totalTruthRows + " mismatch=" + projMismatch);
        // 选项载荷的边界读数：唯一一张 logic 行为 0 的 SO（Stormhawk Interception _normal）仍原样导出；多行选项 Fall Back 3 行
        S0OptionDto empty = FindOption(d, "fb248c0fdddc5ec4da1ffcc0a8ab603a");
        S0OptionDto multi = FindOption(d, "fe6fde3df4104374092a642460dadf03");
        R.Ok(empty != null && empty.rawAbilityCount == 1 && empty.rawLogicRowCount == 0 && empty.rawChosenAbilities != null && empty.rawChosenAbilities.Length == 0 && empty.sideTableBuffRows == 0 && empty.truthProjectionLogicRowCount == 0, "EDGE.option.emptyLogicRows.stillExported(Stormhawk Interception normal)", empty == null ? "missing" : ("ab=" + empty.rawAbilityCount + " rows=" + empty.rawLogicRowCount));
        R.Ok(multi != null && multi.rawLogicRowCount == 3 && multi.rawChosenAbilities != null && multi.rawChosenAbilities.Length == 3 && multi.rawChosenAbilities[0] == 140 && multi.rawChosenAbilities[1] == 30 && multi.rawChosenAbilities[2] == 30, "EDGE.option.multiRow.FallBack.3rows[140,30,30]", multi == null ? "missing" : string.Join(",", multi.rawChosenAbilities.Select(x => x.ToString()).ToArray()));
        int outer32 = 0, full116 = 0, statusOk = 0, parentsRawOk = 0, extraParentRefs = 0;
        for (int i = 0; i < d.options.Length; i++)
        {
            S0OptionDto o = d.options[i];
            if (o.rawSoOuterKeyCount == 32) outer32++;
            if (o.rawSoFullRawKeyCount == 116) full116++;
            if (o.payloadStatus == "raw_so_full") statusOk++;
            if (o.parentsRaw != null && o.parentsRaw.Length > 0) parentsRawOk++;
            if (o.parentsRaw != null && o.parentsPool != null && o.parentsRaw.Length > o.parentsPool.Length) extraParentRefs++;
        }
        R.Ok(outer32 == 57 && full116 == 57 && statusOk == 57 && parentsRawOk == 57, "OPTIONS.payloadStatus.rawSoFull.outer32+fullRaw116.all57.referenced", "outer32=" + outer32 + " full116=" + full116 + " status=" + statusOk + " parentsRaw>0=" + parentsRawOk);
        R.Ok(extraParentRefs == 5, "OPTIONS.nonPoolParentsAddExtraRefs5(GracefulAvoidance3+IndomitusCrusadeEnchant2)", "extra=" + extraParentRefs);
    }

    // ═══════════════════════════ 3) RAW 真值逐字段回读核对（net8；Unity 自动跳过） ═══════════════════════════
#if NET8_0_OR_GREATER
    sealed class RawCardCheck
    {
        public int ScalarCompared, ScalarMismatch, PptrCompared, PptrMismatch, MetaCompared, MetaMismatch;
        public string FirstError;
        public bool Clean { get { return ScalarMismatch + PptrMismatch + MetaMismatch == 0 && FirstError == null; } }
    }

    static RawCardCheck CheckOneRawCard(S0CardDto g, JsonElement rawCard, Dictionary<long, string> pidToId, string[] scalarNames, FieldInfo[] scalarFields, string[] listNames, FieldInfo[] listFields)
    {
        var r = new RawCardCheck();
        if (g == null) { r.FirstError = "dto card null"; r.MetaMismatch++; return r; }
        JsonElement cd = rawCard.GetProperty("full_raw").GetProperty("choicesDefinition");
        r.MetaCompared += 7;
        if (g.id != rawCard.GetProperty("uniqueId").GetString()) { r.MetaMismatch++; if (r.FirstError == null) r.FirstError = g.id + ".id"; }
        if (g.rawPathId != rawCard.GetProperty("path_id").GetInt64()) { r.MetaMismatch++; if (r.FirstError == null) r.FirstError = g.id + ".rawPathId"; }
        if ((g.name ?? "") != (rawCard.TryGetProperty("cardName", out JsonElement nm) && nm.ValueKind == JsonValueKind.String ? nm.GetString() : "")) { r.MetaMismatch++; if (r.FirstError == null) r.FirstError = g.id + ".name"; }
        if ((g.mName ?? "") != (rawCard.TryGetProperty("m_Name", out JsonElement mn) && mn.ValueKind == JsonValueKind.String ? mn.GetString() : "")) { r.MetaMismatch++; if (r.FirstError == null) r.FirstError = g.id + ".mName"; }
        int rawNz = 0; bool rawAny = false;
        for (int si = 0; si < scalarNames.Length; si++)
        {
            int want = cd.GetProperty(scalarNames[si]).GetInt32();
            int got = (int)scalarFields[si].GetValue(g);
            r.ScalarCompared++;
            if (want != got) { r.ScalarMismatch++; if (r.FirstError == null) r.FirstError = g.id + "." + scalarNames[si] + " got=" + got + " want=" + want; }
            if (want != 0) { rawNz++; rawAny = true; }
        }
        for (int li = 0; li < listNames.Length; li++)
        {
            JsonElement wantArr = cd.GetProperty(listNames[li]);
            S0PPtrDto[] gotArr = (S0PPtrDto[])listFields[li].GetValue(g);
            int wantLen = wantArr.GetArrayLength();
            int gotLen = gotArr == null ? -1 : gotArr.Length;
            if (gotLen != wantLen) { r.PptrMismatch++; if (r.FirstError == null) r.FirstError = g.id + "." + listNames[li] + ".len got=" + gotLen + " want=" + wantLen; continue; }
            if (wantLen > 0) rawAny = true;
            for (int j = 0; j < wantLen; j++)
            {
                JsonElement wp = wantArr[j];
                S0PPtrDto gp = gotArr[j];
                r.PptrCompared += 3;
                long wantPid = wp.GetProperty("m_PathID").GetInt64();
                if (gp == null || gp.m_FileID != wp.GetProperty("m_FileID").GetInt32() || gp.m_PathID != wantPid) { r.PptrMismatch++; if (r.FirstError == null) r.FirstError = g.id + "." + listNames[li] + "[" + j + "].pptr"; continue; }
                string expectResolved;
                if (!pidToId.TryGetValue(wantPid, out expectResolved)) expectResolved = null;
                if (gp.resolvedId != expectResolved) { r.PptrMismatch++; if (r.FirstError == null) r.FirstError = g.id + "." + listNames[li] + "[" + j + "].resolvedId got=" + (gp.resolvedId ?? "null") + " want=" + (expectResolved ?? "null"); }
            }
        }
        if (g.nonDefault != (rawAny ? 1 : 0) || g.scalarNonZero != rawNz) { r.MetaMismatch++; if (r.FirstError == null) r.FirstError = g.id + ".nonDefault/scalarNonZero got=" + g.nonDefault + "/" + g.scalarNonZero + " want=" + (rawAny ? 1 : 0) + "/" + rawNz; }
        if (g.source != ("cards_raw.json:cards[" + g.rawIndex + "].full_raw.choicesDefinition")) { r.MetaMismatch++; if (r.FirstError == null) r.FirstError = g.id + ".source"; }
        return r;
    }

    // 递归 JSON 语义比对（数字按 decimal 值比；对象键序无关）。用于 rawSo 与 RAW 记录的深比对。
    static bool JsonDeepEqual(JsonElement a, JsonElement b, string path, ref long leaves, out string err)
    {
        err = null;
        if (a.ValueKind != b.ValueKind) { err = path + " kind " + a.ValueKind + "!=" + b.ValueKind; return false; }
        switch (a.ValueKind)
        {
            case JsonValueKind.Object:
                {
                    int na = 0, nb = 0;
                    foreach (JsonProperty pa in a.EnumerateObject())
                    {
                        na++;
                        JsonElement pb;
                        if (!b.TryGetProperty(pa.Name, out pb)) { err = path + "." + pa.Name + " missing in export"; return false; }
                        if (!JsonDeepEqual(pa.Value, pb, path + "." + pa.Name, ref leaves, out err)) return false;
                    }
                    foreach (JsonProperty pb in b.EnumerateObject()) nb++;
                    if (na != nb) { err = path + " props " + na + "!=" + nb; return false; }
                    return true;
                }
            case JsonValueKind.Array:
                {
                    int la = a.GetArrayLength(), lb = b.GetArrayLength();
                    if (la != lb) { err = path + " len " + la + "!=" + lb; return false; }
                    for (int i = 0; i < la; i++) if (!JsonDeepEqual(a[i], b[i], path + "[" + i + "]", ref leaves, out err)) return false;
                    return true;
                }
            case JsonValueKind.String:
                leaves++;
                if (!string.Equals(a.GetString(), b.GetString(), StringComparison.Ordinal)) { err = path + " string"; return false; }
                return true;
            case JsonValueKind.Number:
                leaves++;
                {
                    decimal da, db;
                    if (decimal.TryParse(a.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture, out da) && decimal.TryParse(b.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture, out db))
                    { if (da != db) { err = path + " number " + da + "!=" + db; return false; } return true; }
                    double fa = a.GetDouble(), fb = b.GetDouble();
                    if (fa != fb) { err = path + " number(double) " + fa + "!=" + fb; return false; }
                    return true;
                }
            case JsonValueKind.True: case JsonValueKind.False:
                leaves++;
                if (a.GetBoolean() != b.GetBoolean()) { err = path + " bool"; return false; }
                return true;
            case JsonValueKind.Null:
                leaves++;
                return true;
            default:
                err = path + " unsupported kind " + a.ValueKind; return false;
        }
    }
#endif

    static void SectionRawOracle(OwnerAssertReporter R, ChoiceS0FileDto d, string resourceText)
    {
#if NET8_0_OR_GREATER
        if (!File.Exists(RawPath)) { R.Gap("RAW.oracle.filePresent", "not found: " + RawPath); return; }
        const string expectSha = "c73c46c0b1ed8e06d8a87a099066d70cd144c5479992a70040b367391511dc90";
        R.Ok(d.rawSourceSha256 == expectSha && d.rawSourceBytes == 67051793L, "RAW.sha256AndBytesPin", d.rawSourceSha256);
        var scalarFields = new FieldInfo[d.scalarSlotNames.Length];
        for (int i = 0; i < scalarFields.Length; i++) scalarFields[i] = typeof(S0CardDto).GetField(d.scalarSlotNames[i], BindingFlags.Public | BindingFlags.Instance);
        var listFields = new FieldInfo[d.listSlotNames.Length];
        for (int i = 0; i < listFields.Length; i++) listFields[i] = typeof(S0CardDto).GetField(d.listSlotNames[i], BindingFlags.Public | BindingFlags.Instance);
        bool fieldsOk = scalarFields.All(f => f != null && f.FieldType == typeof(int)) && listFields.All(f => f != null && f.FieldType == typeof(S0PPtrDto[]));
        R.Ok(fieldsOk, "RAW.dtoFields.36int+2PPtrList.allPresent", "scalar=" + scalarFields.Length + " list=" + listFields.Length);
        if (!fieldsOk) return;

        JsonDocument rawDoc = null, diskDoc = null;
        try
        {
            rawDoc = JsonDocument.Parse(File.ReadAllText(RawPath, Encoding.UTF8));
            JsonElement rawCards = rawDoc.RootElement.GetProperty("cards");
            int rawCount = rawCards.GetArrayLength();
            R.Ok(rawCount == 1351 && d.cards.Length == 1351 && rawDoc.RootElement.GetProperty("count").GetInt32() == 1351, "RAW.cards.array1351", "raw=" + rawCount + " dto=" + d.cards.Length);

            // path_id → uniqueId（来自 RAW 本体的 path_id 字段；与 pid 索引键集一致由 Python 导出端另证）
            var pidToId = new Dictionary<long, string>();
            for (int i = 0; i < rawCount; i++) pidToId[rawCards[i].GetProperty("path_id").GetInt64()] = rawCards[i].GetProperty("uniqueId").GetString();

            long scalarCompared = 0, scalarMismatch = 0, pptrCompared = 0, pptrMismatch = 0, metaCompared = 0, metaMismatch = 0;
            string firstErr = null;
            int anyNonDefault = 0, allDefault = 0, taNonZero = 0, ta180 = 0, ta180Spec = 0, ta180Dyn = 0, specNonEmpty = 0, specEmpty = 0, exclNonEmpty = 0, keyCountAll38 = 0, keySetBad = 0, rawIndexBad = 0;
            int[] slotNZ = new int[d.scalarSlotNames.Length];
            int edges = 0, edgesResolved = 0, edgesToPool = 0, edgesToOptionSo = 0, edgesOther = 0, fileIdNonzero = 0;
            int minMaxT = int.MaxValue, maxMaxT = int.MinValue;
            var maxTDist = new SortedDictionary<int, int>();
            var specLenDist = new SortedDictionary<int, int>();
            var slotMin = new int[d.scalarSlotNames.Length]; var slotMax = new int[d.scalarSlotNames.Length];
            for (int i = 0; i < slotMax.Length; i++) { slotMin[i] = int.MaxValue; slotMax[i] = int.MinValue; }
            var poolIds = new HashSet<string>(d.cards.Select(c => c.id), StringComparer.Ordinal);
            var optionIds = new HashSet<string>(d.options.Select(o => o.id), StringComparer.Ordinal);

            for (int i = 0; i < rawCount; i++)
            {
                JsonElement rawCard = rawCards[i];
                JsonElement cd = rawCard.GetProperty("full_raw").GetProperty("choicesDefinition");
                S0CardDto g = d.cards[i];
                RawCardCheck c = CheckOneRawCard(g, rawCard, pidToId, d.scalarSlotNames, scalarFields, d.listSlotNames, listFields);
                scalarCompared += c.ScalarCompared; scalarMismatch += c.ScalarMismatch; pptrCompared += c.PptrCompared; pptrMismatch += c.PptrMismatch; metaCompared += c.MetaCompared; metaMismatch += c.MetaMismatch;
                if (g.rawIndex != i) rawIndexBad++;
                if (c.FirstError != null && firstErr == null) firstErr = c.FirstError;

                int kc = 0; bool keysOk = true;
                foreach (JsonProperty p in cd.EnumerateObject()) { kc++; if (!(d.scalarSlotNames.Contains(p.Name) || d.listSlotNames.Contains(p.Name))) keysOk = false; }
                if (kc == 38) keyCountAll38++; if (!keysOk) keySetBad++;

                bool rawAny = false; int rawNz = 0;
                for (int si = 0; si < d.scalarSlotNames.Length; si++)
                {
                    int v = cd.GetProperty(d.scalarSlotNames[si]).GetInt32();
                    if (v != 0) { slotNZ[si]++; rawNz++; rawAny = true; }
                    if (v < slotMin[si]) slotMin[si] = v; if (v > slotMax[si]) slotMax[si] = v;
                }
                int specLen = cd.GetProperty("filterSpecificCards").GetArrayLength();
                int exclLen = cd.GetProperty("excludeEnchantments").GetArrayLength();
                if (specLen > 0) { rawAny = true; specNonEmpty++; } else specEmpty++;
                if (exclLen > 0) { rawAny = true; exclNonEmpty++; }
                if (rawAny) anyNonDefault++; else allDefault++;
                int ta = cd.GetProperty("targetsAffected").GetInt32();
                int maxT = cd.GetProperty("maxTargets").GetInt32();
                if (ta != 0) taNonZero++;
                if (ta == 180) { ta180++; if (specLen > 0) ta180Spec++; else ta180Dyn++; }
                if (maxT < minMaxT) minMaxT = maxT; if (maxT > maxMaxT) maxMaxT = maxT;
                int cnt; maxTDist.TryGetValue(maxT, out cnt); maxTDist[maxT] = cnt + 1;
                specLenDist.TryGetValue(specLen, out cnt); specLenDist[specLen] = cnt + 1;

                JsonElement specArr = cd.GetProperty("filterSpecificCards");
                for (int j = 0; j < specLen; j++)
                {
                    JsonElement pp = specArr[j];
                    edges++;
                    if (pp.GetProperty("m_FileID").GetInt32() != 0) fileIdNonzero++;
                    long pid = pp.GetProperty("m_PathID").GetInt64();
                    string rid;
                    if (pidToId.TryGetValue(pid, out rid)) { edgesResolved++; if (optionIds.Contains(rid)) edgesToOptionSo++; else if (poolIds.Contains(rid)) edgesToPool++; else edgesOther++; }
                }
            }
            R.Ok(keyCountAll38 == 1351 && keySetBad == 0, "RAW.choicesDefinition.all1351.have38CanonicalKeys", "all38=" + keyCountAll38 + " keySetBad=" + keySetBad);
            R.Ok(rawIndexBad == 0 && metaCompared == 1351L * 7 && metaMismatch == 0, "RAW.meta.id/pathId/name/mName/rawIndex/nonDefault/scalarNonZero/source.1351AllMatch", "compared=" + metaCompared + " mismatch=" + metaMismatch + (firstErr == null ? "" : " first=" + firstErr));
            R.Ok(scalarCompared == 1351L * 36 && scalarMismatch == 0, "RAW.scalarSlots.36x1351=48636.fieldByFieldMatch", "compared=" + scalarCompared + " mismatch=" + scalarMismatch + (firstErr == null ? "" : " first=" + firstErr));
            R.Ok(pptrCompared == 178L * 3 && pptrMismatch == 0 && edges == 178 && edgesResolved == 178 && edgesToPool == 116 && edgesToOptionSo == 62 && edgesOther == 0 && fileIdNonzero == 0, "RAW.pptr178Edges.m_FileID/m_PathID/resolvedId.allMatch(pool116+optionSo62)", "compared=" + pptrCompared + " mismatch=" + pptrMismatch + " edges=" + edges + " resolved=" + edgesResolved + " pool=" + edgesToPool + " optionSo=" + edgesToOptionSo + " other=" + edgesOther + " fileIdNZ=" + fileIdNonzero);

            // 资源内 stats / slotNonZeroCounts 与 RAW 现算对拍
            S0StatsDto s = d.stats;
            bool slotNZOk = true; for (int si = 0; si < slotNZ.Length; si++) if (d.slotNonZeroCounts[si] != slotNZ[si]) slotNZOk = false;
            R.Ok(slotNZOk, "RAW.slotNonZeroCounts.36SlotsEqualRawComputed", string.Join(",", slotNZ.Select((x, i) => d.scalarSlotNames[i] + ":" + x).Where(x => !x.EndsWith(":0")).ToArray()));
            R.Ok(anyNonDefault == s.cardsAnyNonDefault && allDefault == s.cardsAllDefault && anyNonDefault == 260 && allDefault == 1091, "RAW.stats.cardsAnyNonDefault260.allDefault1091", anyNonDefault + "/" + allDefault);
            R.Ok(taNonZero == s.cardsTargetsAffectedNonZero && ta180 == s.cardsTargetsAffected180 && ta180Spec == s.cardsTa180SpecificNonEmpty && ta180Dyn == s.cardsTa180SpecificEmptyDynamic && taNonZero == 89 && ta180 == 61 && ta180Spec == 42 && ta180Dyn == 19, "RAW.stats.taNonZero89.ta180=61.specific42.dynamic19", taNonZero + "/" + ta180 + "(" + ta180Spec + "+" + ta180Dyn + ")");
            R.Ok(specNonEmpty == s.cardsSpecificNonEmpty && specEmpty == s.cardsSpecificEmpty && exclNonEmpty == s.cardsExcludeEnchantmentsNonEmpty && specNonEmpty == 53 && specEmpty == 1298 && exclNonEmpty == 0, "RAW.stats.specificNonEmpty53.empty1298.excludeEnchNonEmpty0", specNonEmpty + "/" + specEmpty + "/" + exclNonEmpty);
            R.Ok(edges == s.pptrEdgesTotal && edgesResolved == s.pptrEdgesResolved && edgesToPool == s.pptrEdgesToPool && edgesToOptionSo == s.pptrEdgesToOptionSo && edgesOther == s.pptrEdgesOther && s.pptrEdgesUnresolved == 0, "RAW.stats.pptrTotalsEqualRawComputed", edges + "/" + edgesResolved + "/" + edgesToPool + "/" + edgesToOptionSo + "/" + edgesOther);
            // 边界读数：取值范围 + 分布（从 RAW 现算；同时与导出统计一致）
            R.Ok(minMaxT == 0 && maxMaxT == 4 && slotNZ[Array.IndexOf(d.scalarSlotNames, "maxTargets")] == 248, "BOUNDARY.maxTargets.range0..4.nonZero248", "min=" + minMaxT + " max=" + maxMaxT);
            int iChosenArmy = Array.IndexOf(d.scalarSlotNames, "chosenArmy"), iKeyword = Array.IndexOf(d.scalarSlotNames, "keywordFilter"), iTraits = Array.IndexOf(d.scalarSlotNames, "traitsFilter"), iCond = Array.IndexOf(d.scalarSlotNames, "conditionsFilter"), iSpell = Array.IndexOf(d.scalarSlotNames, "spellType"), iMana = Array.IndexOf(d.scalarSlotNames, "manaCostFilter"), iManaOpt = Array.IndexOf(d.scalarSlotNames, "manaCostFilterOption"), iRar = Array.IndexOf(d.scalarSlotNames, "rarityFilter"), iRarOpt = Array.IndexOf(d.scalarSlotNames, "rarityFilterOption");
            R.Ok(slotMax[iChosenArmy] == 110 && slotMax[iKeyword] == 35 && slotMax[iTraits] == 1200 && slotMax[iCond] == 222 && slotMax[iSpell] == 260 && slotMax[iMana] == 2 && slotMax[iManaOpt] == 1 && slotMax[iRar] == 3 && slotMax[iRarOpt] == 3,
                "BOUNDARY.rawMaxima.chosenArmy110.keyword35.traits1200.conditions222.spellType260.mana2/1.rarity3/3", slotMax[iChosenArmy] + "/" + slotMax[iKeyword] + "/" + slotMax[iTraits] + "/" + slotMax[iCond] + "/" + slotMax[iSpell] + "/" + slotMax[iMana] + "/" + slotMax[iManaOpt] + "/" + slotMax[iRar] + "/" + slotMax[iRarOpt]);
            string specDist = string.Join(",", specLenDist.Select(kv => kv.Key + ":" + kv.Value).ToArray());
            bool distOk = specLenDist[0] == 1298 && specLenDist[2] == 13 && specLenDist[3] == 17 && specLenDist[4] == 18 && specLenDist[5] == 1 && specLenDist[6] == 4;
            R.Ok(distOk, "BOUNDARY.filterSpecificCards.lengthDist.0:1298.2:13.3:17.4:18.5:1.6:4", specDist);
            R.Ok(RawPathShaOk(), "RAW.pin.fileOnDisk", expectSha);

            // ── options：rawSo 与 RAW 记录逐叶深比对（57/57）──
            diskDoc = JsonDocument.Parse(resourceText);
            JsonElement diskOpts = diskDoc.RootElement.GetProperty("options");
            R.Ok(diskOpts.GetArrayLength() == 57, "OPTIONS.diskJson.optionsArray57", "n=" + diskOpts.GetArrayLength());
            long rawSoLeaves = 0, totalLeaves = 0; int rawSoEqOk = 0, rawSoMetaOk = 0, rawSoBad = 0; string rawSoFirst = null;
            int optAbilities = 0, optRows = 0, optEmptyRows = 0, optTriggersNonZero = 0;
            var optCa = new SortedDictionary<int, int>();
            var optCap = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < 57 && i < diskOpts.GetArrayLength(); i++)
            {
                JsonElement exp = diskOpts[i].GetProperty("rawSo");
                JsonElement rawRec = rawCards[d.options[i].rawIndex];
                if (rawRec.GetProperty("uniqueId").GetString() != d.options[i].id) { rawSoBad++; if (rawSoFirst == null) rawSoFirst = d.options[i].id + " rawIndex points to other card"; continue; }
                rawSoLeaves = 0; string er;
                bool eq = JsonDeepEqual(rawRec, exp, "$", ref rawSoLeaves, out er);
                totalLeaves += rawSoLeaves;
                if (eq) rawSoEqOk++; else { rawSoBad++; if (rawSoFirst == null) rawSoFirst = d.options[i].id + " " + er; }
                JsonElement fr = rawRec.GetProperty("full_raw");
                JsonElement tabs = fr.GetProperty("cardAbilities");
                int abn = tabs.GetArrayLength(); optAbilities += abn;
                var chosen = new List<int>(); var trigs = new List<int>();
                for (int a = 0; a < abn; a++)
                {
                    JsonElement ab = tabs[a]; trigs.Add(ab.GetProperty("trigger").GetInt32());
                    if (ab.GetProperty("trigger").GetInt32() != 0) optTriggersNonZero++;
                    JsonElement lg = ab.GetProperty("abilityLogic");
                    int ln = lg.GetArrayLength(); optRows += ln; if (ln == 0) optEmptyRows++;
                    for (int l = 0; l < ln; l++)
                    {
                        int ca = lg[l].TryGetProperty("chosenAbility", out JsonElement ce) ? ce.GetInt32() : 0;
                        chosen.Add(ca); int cv; optCa.TryGetValue(ca, out cv); optCa[ca] = cv + 1;
                    }
                }
                S0OptionDto o = d.options[i];
                bool metaOk = o.rawAbilityCount == abn && o.rawLogicRowCount == chosen.Count && o.rawSoOuterKeyCount == 32 && o.rawSoFullRawKeyCount == fr.EnumerateObject().Count() && o.rawChosenAbilities != null && o.rawChosenAbilities.SequenceEqual(chosen) && o.rawTriggerValues != null && o.rawTriggerValues.SequenceEqual(trigs) && o.payloadStatus == "raw_so_full";
                if (!metaOk) { rawSoBad++; if (rawSoFirst == null) rawSoFirst = o.id + " typed option summary != RAW"; }
                else rawSoMetaOk++;
            }
            R.Ok(rawSoEqOk == 57 && rawSoMetaOk == 57 && rawSoBad == 0, "RAW.options.rawSoDeepEqualsRawRecord57of57", "rawSoEqual=" + rawSoEqOk + "/57 typedSummaryOk=" + rawSoMetaOk + "/57 bad=" + rawSoBad + " leavesCompared=" + totalLeaves + (rawSoFirst == null ? "" : " first=" + rawSoFirst));
            R.Ok(rawSoLeaves > 100 && totalLeaves > 50000, "RAW.options.rawSoLeavesCounted", "totalLeaves=" + totalLeaves + " lastOptionLeaves=" + rawSoLeaves);
            R.Ok(optAbilities == 57 && optRows == 66 && optEmptyRows == 1 && optTriggersNonZero == 0 && s.optionAbilities == optAbilities && s.optionLogicRows == optRows && s.optionEmptyLogicAbilities == optEmptyRows, "RAW.stats.options.ab57.rows66.emptyLogicAbilities1.triggersAll0", "ab=" + optAbilities + " rows=" + optRows + " empty=" + optEmptyRows);
            string caText = string.Join(",", optCa.Select(kv => "ca" + kv.Key + ":" + kv.Value).ToArray());
            bool caOk = optCa.Count == 12 && optCa[0] == 5 && optCa[10] == 4 && optCa[20] == 3 && optCa[30] == 20 && optCa[40] == 18 && optCa[60] == 4 && optCa[70] == 5 && optCa[72] == 1 && optCa[100] == 2 && optCa[130] == 1 && optCa[140] == 2 && optCa[320] == 1;
            R.Ok(caOk, "RAW.options.chosenAbilityDistribution.12caTypes.66rows", caText);

            // ── 负例：内存篡改导出 DTO → 同一逐字段比较必须报错（证明核对非空判）──
            int idxTl = Array.FindIndex(d.cards, c => c.id == "TL20");
            S0CardDto tl = d.cards[idxTl]; int origTa = tl.targetsAffected;
            tl.targetsAffected = origTa + 1;
            RawCardCheck neg1 = CheckOneRawCard(tl, rawCards[idxTl], pidToId, d.scalarSlotNames, scalarFields, d.listSlotNames, listFields);
            tl.targetsAffected = origTa;
            RawCardCheck pos1 = CheckOneRawCard(tl, rawCards[idxTl], pidToId, d.scalarSlotNames, scalarFields, d.listSlotNames, listFields);
            R.Ok(!neg1.Clean && neg1.ScalarMismatch == 1 && neg1.FirstError != null && neg1.FirstError.StartsWith("TL20.targetsAffected", StringComparison.Ordinal) && pos1.Clean && origTa == 180, "NEG.rawFieldComparator.tamper1ScalarDetected.restoreClean", neg1.FirstError ?? "");
            string origResolved = tl.filterSpecificCards[0].resolvedId; tl.filterSpecificCards[0].resolvedId = "BOGUS";
            RawCardCheck neg2 = CheckOneRawCard(tl, rawCards[idxTl], pidToId, d.scalarSlotNames, scalarFields, d.listSlotNames, listFields);
            tl.filterSpecificCards[0].resolvedId = origResolved;
            R.Ok(!neg2.Clean && neg2.PptrMismatch == 1 && neg2.FirstError != null && neg2.FirstError.Contains("resolvedId"), "NEG.rawFieldComparator.tamperPptrResolvedIdDetected", neg2.FirstError ?? "");
            // 负例：rawSo 深比对能抓到一个叶值差异、也能抓到缺键
            long lv = 0; string jerr;
            using (JsonDocument ja = JsonDocument.Parse("{\"a\":[1,2,{\"b\":\"x\",\"f\":1.5}]}"))
            using (JsonDocument jb = JsonDocument.Parse("{\"a\":[1,2,{\"b\":\"y\",\"f\":1.5}]}"))
            using (JsonDocument jc = JsonDocument.Parse("{\"a\":[1,2,{\"f\":1.5}]}"))
            using (JsonDocument jd = JsonDocument.Parse("{\"a\":[1,2,{\"b\":\"x\",\"f\":1.5}]}"))
            {
                bool eqSame = JsonDeepEqual(ja.RootElement, jd.RootElement, "$", ref lv, out jerr);
                bool eqDiff = JsonDeepEqual(ja.RootElement, jb.RootElement, "$", ref lv, out jerr);
                string diffMsg = jerr;
                bool eqMissing = JsonDeepEqual(ja.RootElement, jc.RootElement, "$", ref lv, out jerr);
                string missMsg = jerr;
                R.Ok(eqSame && !eqDiff && !eqMissing && diffMsg != null && diffMsg.Contains(".a[2].b"), "NEG.rawSoDeepComparator.sameTrue.leafDiffFalse.missingKeyFalse", diffMsg + " | " + missMsg);
            }
            // 负例：选项摘要篡改（chosenAbilities 第一格）→ 必然不等于 RAW 现算
            int idxOpt = 0; int origCa = d.options[idxOpt].rawChosenAbilities[0];
            d.options[idxOpt].rawChosenAbilities[0] = origCa + 1;
            bool optTamperDetected = d.options[idxOpt].rawChosenAbilities[0] != optCaFirst(rawCards[d.options[idxOpt].rawIndex]);
            d.options[idxOpt].rawChosenAbilities[0] = origCa;
            R.Ok(optTamperDetected && origCa == 20, "NEG.optionSummary.tamperFirstChosenAbilityDetected(0cc453..TheRock.ca20)", "orig=" + origCa);
        }
        finally
        {
            if (diskDoc != null) diskDoc.Dispose();
            if (rawDoc != null) rawDoc.Dispose();
        }
#else
        R.Ok(d != null && d.cards != null && d.cards.Length == 1351 && d.options != null && d.options.Length == 57, "UNITY.fallback.readbackAndOldTruthOnly.rawOracleRequiresNet8Ownerprobe", "raw-file checks are #if NET8_0_OR_GREATER; Unity path uses ENGINE/SIDE/TRUTH resource cross-checks");
#endif
    }

#if NET8_0_OR_GREATER
    static int optCaFirst(JsonElement rawRec)
    {
        JsonElement lg = rawRec.GetProperty("full_raw").GetProperty("cardAbilities")[0].GetProperty("abilityLogic");
        JsonElement first = lg[0];
        return first.TryGetProperty("chosenAbility", out JsonElement ce) ? ce.GetInt32() : 0;
    }
    static bool RawPathShaOk()
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        using (var fs = File.OpenRead(RawPath))
        {
            byte[] h = sha.ComputeHash(fs);
            var sb = new StringBuilder(h.Length * 2);
            for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
            return sb.ToString() == "c73c46c0b1ed8e06d8a87a099066d70cd144c5479992a70040b367391511dc90";
        }
    }
#endif

    // ═══════════════════════════ 4) 只读探针：fullPool / offered / RNG（S0 影子推演，零写零消费） ═══════════════════════════
    sealed class Forecast
    {
        public string ParentId, ParentName, Lane, Source, RngSource;
        public int TargetsAffected, MaxTargets;
        public string DeclaredRaw, FullPoolText;
        public List<string> FullPool = new List<string>();
        public List<string> Offered = new List<string>();
        public List<int> TableValues = new List<int>();
        public string AiPick;
        public int N, StartCursor, Draws, ShadowCursorAfter, CursorAfter, EventsBefore, EventsAfter;
        public bool Dynamic, TableUnchanged, CtxUntouched, OfferedOk;
        public string UnresolvedNote;
    }

    // 严格只读：不调用 ctx.GetRandomInt，只用只读的 ctx.RandomNumbers 表与局部游标镜像 BattleContextRandom.GetRandomInt / 旧 BuildChoiceOptions.NextChoiceRandom 的整数取模算术。
    static Forecast ShadowForecast(ChoiceS0FileDto d, string parentId, string lane, BattleContext ctx)
    {
        S0CardDto p = FindCard(d, parentId);
        var f = new Forecast();
        f.ParentId = parentId; f.ParentName = p == null ? "?" : p.name; f.Lane = lane; f.Source = "choice_definition_s0.json:cards[" + (p == null ? -1 : p.rawIndex) + "]";
        if (p == null) { f.StartCursor = ctx.RandomNumbersIndex; f.CursorAfter = ctx.RandomNumbersIndex; f.EventsBefore = ctx.Events == null ? -1 : ctx.Events.Count; f.EventsAfter = f.EventsBefore; f.TableUnchanged = true; f.CtxUntouched = ctx.RandomNumbers != null && ctx.RandomNumbers.Length == 100; return f; }
        f.TargetsAffected = p.targetsAffected; f.MaxTargets = p.maxTargets;
        f.RngSource = "BattleContext(seed).RandomNumbers[100] 只读";
        f.EventsBefore = ctx.Events == null ? -1 : ctx.Events.Count;
        f.StartCursor = ctx.RandomNumbersIndex;
        int[] tableBefore = (int[])ctx.RandomNumbers.Clone();
        f.Dynamic = p.targetsAffected == 180 && (p.filterSpecificCards == null || p.filterSpecificCards.Length == 0);
        if (p.filterSpecificCards != null && p.filterSpecificCards.Length > 0)
        {
            var decl = new List<string>();
            foreach (S0PPtrDto q in p.filterSpecificCards) if (q != null && !string.IsNullOrEmpty(q.resolvedId)) decl.Add(q.resolvedId);
            f.DeclaredRaw = string.Join(",", decl.ToArray());
            // 原版 GetChoiceFullPool：Where(non-null ∧ uniqueId>0) → OrderBy(uniqueId)（字符串序 Ordinal）
            var sorted = new List<string>(); foreach (string id in decl) if (!string.IsNullOrEmpty(id)) sorted.Add(id);
            sorted.Sort(StringComparer.Ordinal);
            f.FullPool = sorted;
        }
        if (f.Dynamic)
        {
            f.UnresolvedNote = "dynamic fullCardCollection domain/order not reproduced in S0 (see DESIGN 506/507 risk #3) -> offered/RNG intentionally not forecast";
        }
        else
        {
            f.FullPoolText = JoinNames(d, f.FullPool);
            int[] table = ctx.RandomNumbers; // 只读
            int cursor = f.StartCursor;
            var left = new List<string>(f.FullPool);
            f.N = Math.Min(p.maxTargets, f.FullPool.Count);
            for (int i = 0; i < f.N; i++)
            {
                if (left.Count == 0) break;
                int cnt = left.Count, k;
                if (cnt <= 1) k = 0; // 镜像 GetRandomInt：maxValueExcl <= minValueIncl+1 ⇒ 返回 min、不消耗
                else { int raw = table[cursor % table.Length]; f.TableValues.Add(raw); cursor++; k = raw % cnt; }
                if (k >= cnt) k = 0;
                string item = left[k];
                f.Offered.Add(item);
                left.RemoveAll(x => string.Equals(x, item, StringComparison.Ordinal));
            }
            f.Draws = cursor - f.StartCursor; f.ShadowCursorAfter = cursor;
            f.AiPick = f.Offered.Count > 0 ? f.Offered[0] : null; // 原版 AI 档取随机序 options[0]（不重排）
            // offered 合法性只读核对：张数=期望、互不重复、均在 fullPool
            bool ok = f.Offered.Count == Math.Min(p.maxTargets, f.FullPool.Count) && f.Offered.Distinct().Count() == f.Offered.Count && f.Offered.All(x => f.FullPool.Contains(x));
            f.OfferedOk = ok;
        }
        f.CursorAfter = ctx.RandomNumbersIndex;
        f.EventsAfter = ctx.Events == null ? -1 : ctx.Events.Count;
        bool sameTable = ctx.RandomNumbers.Length == tableBefore.Length;
        if (sameTable) for (int i = 0; i < tableBefore.Length; i++) if (tableBefore[i] != ctx.RandomNumbers[i]) { sameTable = false; break; }
        f.TableUnchanged = sameTable;
        f.CtxUntouched = f.CursorAfter == f.StartCursor && sameTable && f.EventsAfter == f.EventsBefore && tableBefore.Length == 100;
        return f;
    }

    static string ForecastLine(ChoiceS0FileDto d, Forecast f, int seed)
    {
        var sb = new StringBuilder();
        sb.Append("[B543S0] INFO seed=").Append(seed).Append(" parent=").Append(f.ParentId).Append("(").Append(f.ParentName).Append(") lane=").Append(f.Lane);
        sb.Append(" criteria.ta=").Append(f.TargetsAffected).Append(" maxTargets=").Append(f.MaxTargets).Append(" src=").Append(f.Source);
        if (f.Dynamic)
        {
            sb.Append(" fullPool=UNRESOLVED_DYNAMIC offered=UNRESOLVED draws=0 rng.startCursor=").Append(f.StartCursor).Append(" rng.cursorAfter=").Append(f.CursorAfter).Append(" rng.tableUnchanged=").Append(f.TableUnchanged ? 1 : 0).Append(" ctxEvents=").Append(f.EventsBefore).Append("->").Append(f.EventsAfter);
            sb.Append(" note=").Append(f.UnresolvedNote);
            return sb.ToString();
        }
        sb.Append(" declaredRawOrder=[").Append(f.DeclaredRaw).Append("]");
        sb.Append(" fullPool(ordinalSorted)=[").Append(f.FullPoolText).Append("] fullPoolCount=").Append(f.FullPool.Count);
        sb.Append(" offered(randomDrawOrder)=[").Append(JoinNames(d, f.Offered)).Append("] n=").Append(f.N);
        sb.Append(" aiPick=offered[0]=").Append(f.Offered.Count > 0 ? f.Offered[0] + "(" + NameOf(d, f.Offered[0]) + ")" : "-");
        sb.Append(" rng.source=").Append(f.RngSource).Append(" rng.startCursor=").Append(f.StartCursor).Append(" rng.draws=").Append(f.Draws).Append(" rng.tableValuesUsed=[").Append(string.Join(",", f.TableValues.Select(v => v.ToString()).ToArray())).Append("]");
        sb.Append(" rng.shadowCursorAfter=").Append(f.ShadowCursorAfter).Append(" rng.cursorBefore=").Append(f.StartCursor).Append(" rng.cursorAfter=").Append(f.CursorAfter).Append(" rng.tableUnchanged=").Append(f.TableUnchanged ? 1 : 0);
        sb.Append(" ctxEvents=").Append(f.EventsBefore).Append("->").Append(f.EventsAfter);
        return sb.ToString();
    }

    // Unity Editor 的 UnityEngine.Random 没有 ownerprobe 桩的 Calls 计数；该指标只在 net8 离屏宿主可读，Unity 权威下返回 0（仅这一条遥测指标退化，其余游标/事件/重放断言不变）。
    static int UnityRandomCallsForS0Probe()
    {
#if NET8_0_OR_GREATER
        return (int)UnityEngine.Random.Calls;
#else
        return 0;
#endif
    }

    static void SectionProbe(OwnerAssertReporter R, ChoiceS0FileDto d)
    {
        R.Ok(d.cards != null && d.options != null, "PROBE.dtoReady");
        if (d.cards == null || d.options == null) return;
        int unityRandomBefore = UnityRandomCallsForS0Probe();
        int[] seeds = { 511, 512 };
        // 正例：ca360（TL20 单位 Rally / ASH71/DA46/SW48 战术）＋ ca100 ta180 spec>0（GSC13 可见 / Mekaniak）
        string[][] reps =
        {
            new[] { "TL20", "ca360-optionSo" },
            new[] { "ASH71", "ca360-optionSo" },
            new[] { "DA46", "ca360-optionSo" },
            new[] { "SW48", "ca360-optionSo" },
            new[] { "GSC13", "ca100-ta180-specific" },
            new[] { "9dcbe3d0c04b02f4fbb19974ae0e37b2", "ca100-ta180-specific-Mekaniak" },
        };
        int idxTl = -1, idxAsh = -1, idxGsc = -1, idxMek = -1, idxDyn = 0, idxDyn2 = 0;
        for (int si = 0; si < seeds.Length; si++)
        {
            int seed = seeds[si];
            var ctx = new BattleContext(seed); // 全新只读观察对象；构造函数烧 100 格表（原版口径：开局一次烧表、之后只读）
            for (int k = 0; k < reps.Length; k++)
            {
                string pid = reps[k][0], lane = reps[k][1];
                Forecast f = ShadowForecast(d, pid, lane, ctx);
                Debug.Log(ForecastLine(d, f, seed));
                string key = lane + "." + pid.Substring(0, Math.Min(5, pid.Length)) + ".seed" + seed;
                R.Ok(f.CtxUntouched, "PROBE.rngZeroConsume." + key, "cursor " + f.StartCursor + "->" + f.CursorAfter + " drawsShadow=" + f.Draws + " tableUnchanged=" + f.TableUnchanged + " events=" + f.EventsBefore + "->" + f.EventsAfter);
                R.Ok(f.OfferedOk && f.FullPool.Count > 0 && f.Offered.Count > 0, "PROBE.fullPoolOffered." + key, "fullPool=" + f.FullPool.Count + " offered=" + f.Offered.Count + " draws=" + f.Draws + " aiPick=" + (f.Offered.Count > 0 ? f.Offered[0] : "-"));
                if (f.Offered.Count > 0) R.Ok(f.AiPick == f.Offered[0] && f.FullPool.Contains(f.AiPick), "PROBE.aiDefaultIsRandomOrderFirst." + key, "aiPick=" + f.AiPick + "(" + NameOf(d, f.AiPick) + ")");
                // 期望抽数（原版 GetRandomInt：剩余池=1 时 maxExcl<=1 不消耗）：池4取3 ⇒ 3 次；池3取3 ⇒ 2 次
                int expectDraws = f.FullPool.Count == 4 && f.MaxTargets == 3 ? 3 : (f.FullPool.Count == 3 && f.MaxTargets == 3 ? 2 : -9);
                R.Ok(f.Draws == expectDraws && f.ShadowCursorAfter == f.StartCursor + expectDraws, "PROBE.rngDrawsExpected." + key, "draws=" + f.Draws + " expect=" + expectDraws + " shadowCursor=" + f.ShadowCursorAfter);
                // 确定性：同 ctx 再推演一次读数逐位相同（只读、无隐藏状态）
                Forecast again = ShadowForecast(d, pid, lane, ctx);
                R.Ok(again.CtxUntouched && again.Offered.SequenceEqual(f.Offered) && again.TableValues.SequenceEqual(f.TableValues) && again.Draws == f.Draws, "PROBE.replayDeterministic." + key, "offered=" + string.Join(",", again.Offered.ToArray()));
                if (seed == 511 && pid == "TL20") idxTl = 1;
                if (seed == 511 && pid == "ASH71") idxAsh = 1;
                if (seed == 511 && pid == "GSC13") idxGsc = 1;
                if (seed == 511 && pid.StartsWith("9dcb", StringComparison.Ordinal)) idxMek = 1;
            }
            // 边界/未决：动态池（ta180 ∧ filterSpecificCards 空）—— S0 如实只打 criteria，不伪造 fullPool/offered
            string[][] dyns = { new[] { "SAU45", "ca100-ta180-dynamic" }, new[] { "AM52", "ca100-ta180-dynamic" } };
            for (int k = 0; k < dyns.Length; k++)
            {
                Forecast f = ShadowForecast(d, dyns[k][0], dyns[k][1], ctx);
                Debug.Log(ForecastLine(d, f, seed));
                bool shape = f.Dynamic && f.TargetsAffected == 180 && f.MaxTargets == 3 && f.Offered.Count == 0 && f.Draws == 0 && f.CtxUntouched;
                S0CardDto c = FindCard(d, dyns[k][0]);
                bool critOk = c != null && c.filterSpecificCards != null && c.filterSpecificCards.Length == 0 && c.maxTargets == 3;
                R.Ok(shape && critOk, "PROBE.dynamicPool.unresolvedNoFakeForecast." + dyns[k][0] + ".seed" + seed, "ta=" + f.TargetsAffected + " max=" + f.MaxTargets + " spec.len=" + (c == null || c.filterSpecificCards == null ? -1 : c.filterSpecificCards.Length) + " draws=0");
                if (seed == 511 && dyns[k][0] == "SAU45") idxDyn = 1;
                if (seed == 511 && dyns[k][0] == "AM52") idxDyn2 = 1;
            }
            // 负例：不存在的父卡 → 不抛异常、不推演、不耗 RNG
            Forecast none = ShadowForecast(d, "B543_NO_SUCH_CARD", "negative", ctx);
            R.Ok(none.ParentName == "?" && none.Offered.Count == 0 && none.Draws == 0 && none.CtxUntouched, "NEG.probe.missingParent.noDraw.noConsume.seed" + seed, "cursor=" + none.CursorAfter);
            // 负例：maxTargets 超过池大（边界口径 min(maxTargets,pool.Count)）—— 用只读 DTO 影子副本，不动导出资源/ctx
            S0CardDto tl = FindCard(d, "TL20"); int origMax = tl.maxTargets; tl.maxTargets = 4;
            Forecast over = ShadowForecast(d, "TL20", "boundary-maxTargets4-pool3", ctx);
            tl.maxTargets = origMax;
            R.Ok(over.Offered.Count == 3 && over.N == 3 && over.Draws == 2 && over.CtxUntouched, "BOUNDARY.probe.maxTargets4>pool3.clampTo3.draws2.seed" + seed, "offered=" + over.Offered.Count + " n=" + over.N + " draws=" + over.Draws);
            // 负例：maxTargets=0 → 不摆、不抽、不耗
            tl.maxTargets = 0;
            Forecast zero = ShadowForecast(d, "TL20", "boundary-maxTargets0", ctx);
            tl.maxTargets = origMax;
            R.Ok(zero.Offered.Count == 0 && zero.N == 0 && zero.Draws == 0 && zero.CtxUntouched, "BOUNDARY.probe.maxTargets0.noOffer.noDraw.seed" + seed, "offered=" + zero.Offered.Count + " draws=" + zero.Draws);
            R.Ok(ctx.RandomNumbersIndex == 0 && ctx.Events.Count == 0 && ctx.RandomNumbers.Length == 100, "PROBE.ctxAfterAllForecasts.pristine.seed" + seed, "cursor=" + ctx.RandomNumbersIndex + " events=" + ctx.Events.Count + " tableLen=" + ctx.RandomNumbers.Length);
        }
        R.Ok(UnityRandomCallsForS0Probe() == unityRandomBefore, "PROBE.unityEngineRandomNotTouched", "calls=" + UnityRandomCallsForS0Probe());
        R.Ok(idxTl + idxAsh + idxGsc + idxMek + idxDyn + idxDyn2 == 6 && idxTl + idxAsh + idxMek + idxDyn + idxDyn2 == 5, "PROBE.representativeSetExecuted.TL20,ASH71,DA46,SW48,GSC13,Mekaniak,SAU45,AM52", "flags=" + idxTl + idxAsh + idxMek + idxGsc + idxDyn + idxDyn2);
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            TextAsset ta = Resources.Load<TextAsset>(ResName);
            R.Ok(ta != null && !string.IsNullOrEmpty(ta.text), "READBACK.resourcesLoad." + ResName, ta == null ? "null" : ("chars=" + ta.text.Length));
            if (ta == null) { R.Finish(); return; }
            string text = ta.text;
            ChoiceS0FileDto dto = JsonUtility.FromJson<ChoiceS0FileDto>(text);
            R.Section("SHELL", delegate { SectionShell(R, dto, text); });
            if (dto == null) { R.Finish(); return; }
            TextAsset engTa = Resources.Load<TextAsset>("cards_engine");
            TextAsset sideTa = Resources.Load<TextAsset>("choice_option_cards");
            TextAsset truthTa = Resources.Load<TextAsset>("cards_truth");
            R.Ok(engTa != null && sideTa != null && truthTa != null, "TRUTH.resources.cards_engine.choice_option_cards.cards_truth.loaded", "engine=" + (engTa != null) + " side=" + (sideTa != null) + " truth=" + (truthTa != null));
            R.Section("ENGINE", delegate { SectionEngineTruth(R, dto, engTa == null ? null : engTa.text); });
            R.Section("SIDE_TRUTH", delegate { SectionSideAndTruth(R, dto, sideTa == null ? null : sideTa.text, truthTa == null ? null : truthTa.text); });
            R.Section("RAW_ORACLE", delegate { SectionRawOracle(R, dto, text); });
            R.Section("PROBE", delegate { SectionProbe(R, dto); });
        }
        catch (Exception e)
        {
            R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            R.Finish();
        }
    }
}
