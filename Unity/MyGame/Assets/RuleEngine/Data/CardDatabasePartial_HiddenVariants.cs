// CardDatabasePartial_HiddenVariants.cs — 原版隐藏 SO 残差旁表的读取端（会话462 · v2 行为级接线）
//
// 产物 = `Assets/RuleEngine/Resources/hidden_card_variants.json`
//        （生成器 = `工具/gen_hidden_card_variants.py`，显式 `--write` 才落盘；`--check` 可复跑比对）
//
// ── 这张表是什么 ────────────────────────────────────────────────────────────────────────────
// 原版只有一个 `RawCardScript` 资产库（1,351 张）；隐藏卡不是「不存在的卡」，只是不进收藏/组牌。
// `cards_engine.json` 是**可玩池**（1,142 = 官方 1,129 + 13 张自设 `TRANSFORM_*`）；池外 222 张原版
// 隐藏 SO 里，其余四张旁表已覆盖 195 张：
//   · `enchantment_templates.json` 86（池外 80）      → `LoadEnchantmentTemplates`
//   · `choice_option_cards.json` 57                    → `LoadChoiceOptionCards` / `BattleContext.FindChoiceOptionCard`
//   · `offensive_env_cards.json` 39                    → `OffensiveEnvCards`
//   · `tutorial_variants.json` 19                      → `LoadTutorialVariants` / `TutorialVariantLookup`
// 本表补剩下的 **27** 张：
//   13 张 `Normal Conditions (…)` 空进攻槽占位、6 张 FTUE EASY 机器人督军、1 张 `_tutorial` 督军、
//   2 张教程牌组里的变体卡、2 张被 `unitsToSummon` 点名的召唤变体、2 张 `_startinghand`（扫描无引用者）、
//   1 张 `REMOVED_T11 …`（扫描无引用者）。
//
// ── 硬边界（⛔ 不是收藏/组牌/开包/选秀成员）────────────────────────────────────────────────
//   · 27/27 `showInCollectionOptions = 0 (Hide)`、`inventoryOptions = 10 (NotInInventory)`；生成器逐张断言。
//   · ⛔ 本类**不**把自己挂进 `Load()` / `RawCardPoolProvider` / `CardPool`。`Load()` 仍是 1,142 张；
//     `CardDef.RawCardPool` 仍是那 1,142 张（`RawCardPoolOrNull` 读的是 `_cache`）。
//   · ⛔ 不进 `IsOfficialVisible` 的计数、自动组牌、开包、选秀、成就分母：那些只吃已过滤的池。
//     `IsOfficialVisible(c)` 对这些行返回 false（`ShowInCollectionOptions == 0`）。
//   · 只按**原版明确点名**的路径进入玩法：EASY/教程牌组里的显式 heroId/cardId、教程变体 lookup、
//     以及结构化召唤 `unitsToSummon` 的显式 id（`CardDef.HiddenCardVariantProvider`）。不做随机扫描。
//
// ── v2 忠实度（结构化行怎么来的）────────────────────────────────────────────────────────────
//   · 27 行元数据来自 raw `full_raw`（id / flags / 成本 / 数值 / 引用键）。其中 **14 张非占位行**带
//     `engineRow`：由生成器调用主生成器 `gen_cards_engine.build()` 的同一套派生函数产出的
//     **cards_engine 同 schema 完整结构化行**（触发 `triggerAbilityIndices` / `abilityTriggers` /
//     `chosenAbility` / `abilityTargets` / `abilityMultipliers` / `abilitySummon` / `abilityBuffs` /
//     `abilityDamage` / `activeAbilityLogic` / `abilityTargetCriteria` / `unitConditions` …）。
//   · 运行时把全部 `engineRow` 装进一个 cards_engine 形状的 `FileDto`（version 50），交给**主 `Parse` 同一套映射**
//     构造 `CardDef`（不复制映射 schema）⇒ 返回的这些 `CardDef` 就是完整结构化卡：英雄带 `trigger46→ca100`
//     召天赋行、`Tempestus Scion_withVanguard` 带 Vanguard keyword/cardTrait、`Unhallowed Gifts` 带 ca30
//     伤害+buff 载荷、`The Fang…_card` 带 ca20 heal。`engineRow.desc/descZh` 为空：隐藏 SO 没有旧 OCR 文本行，
//     ⛔ 不编造 parser 输入；卡面显示走官方 I2（raw 文本引用已由 Parse 挂上）。
//   · 13 张 `Normal Conditions (…)` 空槽原版 `cardAbilities` 为空 ⇒ 无 engineRow，只按 raw 建基础 `CardDef`（type=tactic）。
//   · **Parse 的副作用与恢复**：主 `Parse` 开头会 `CreatePool.BuildNameIndexFromNames(dto.cards)`；用隐藏行调它会把
//     卡名索引暂时换掉 ⇒ 本类在 `finally` 里用主池 `_cache` 的名字**原样重建回来**（主池已缓存则只是重建同一份）。
//     `RecordAbilityBuffs` 只往旁表写隐藏 id 自己的键，不改主池行。`TalentCardData` 不随主表生成，另行登记：
//     把 7 张隐藏督军的 `trigger46/ca100/abilitySummon.ids` 合并进天赋真值表（`RegisterHiddenEntries`），
//     使 `SpawnTalents` 的 `Resolve(ctx.CardPool, hiddenHeroId)` 与池内督军走同一条 id 查表路。
//   · ⛔ `RawCardPool` 仍是 1,142；`MapSummonIds` 的显式 id 兜底只走 `CardDef.HiddenCardVariantProvider`（见该处注释）。
//
// ── 读法 ───────────────────────────────────────────────────────────────────────────────────
//   `CardDatabase.FindHiddenCardVariant(id)` → 带完整结构化列的 `CardDef`（14 张）或基础 `CardDef`（13 空槽）
//   `CardDatabase.HiddenCardVariantRow(id)`  → 原始行（含 `truth` / `engineRow` DTO）
//   `CardDatabase.LoadHiddenCardVariants()`  → 新 `List<CardDef>` 浅拷贝
//   `CardDatabase.HiddenCardVariantLookup()` → `Func<string, CardDef>`（按 id；⛔ 不按名）
//   `CardDatabase.WithExplicitHiddenVariants(pool, ids)` → 只把**显式列出的**隐藏 id 追加到一份新列表（供 DeckBuilder 解析）
//   `CardDatabase.HiddenVariantArtId(id)` → 原版对照池卡的立绘 id（raw refNameId）
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RuleEngine
{
    public static partial class CardDatabase
    {
        /// <summary>隐藏 SO 残差旁表的资源名（<c>Resources/hidden_card_variants.json</c>）。</summary>
        public const string HiddenCardVariantsResourcePath = "hidden_card_variants";

        /// <summary>engineRow 的 cards_engine schema 版本（生成器写 50；与主池 v50 同一套列语义）。</summary>
        public const int HiddenEngineRowSchemaVersion = 50;

        static List<CardDef> _hiddenCardVariants;
        static Dictionary<string, CardDef> _hiddenCardVariantById;
        static Dictionary<string, HiddenCardVariantDto> _hiddenCardVariantRowsById;
        static bool _hiddenCardVariantsMissingLogged;

        /// <summary>把「按隐藏 id 查」的钩子登记进 Core（静态字段初始化器，同选项旁表的既有做法）。</summary>
        static readonly object _hiddenCardVariantProviderInstalled = InstallHiddenCardVariantProvider();
        static object InstallHiddenCardVariantProvider()
        {
            CardDef.HiddenCardVariantProvider = FindHiddenCardVariant;
            return null;
        }

        /// <summary>文件 DTO（字段名与 JSON 键逐字一致；未列出的 <c>truth</c>/<c>coverage</c> 等列由 JsonUtility 忽略）。</summary>
        [Serializable]
        public class HiddenCardVariantFileDto
        {
            public int version;
            public int count;
            public string source;
            public string note;
            public HiddenCardVariantDto[] cards;
        }

        /// <summary>一张隐藏 SO 变体的原始真值行（基础字段 = raw `full_raw`；显示文本 = 官方 I2 模板原串）。</summary>
        [Serializable]
        public class HiddenCardVariantDto
        {
            public string id;
            public string mName;
            /// <summary>raw `cardName`（SO 自己的写法；如 `Normal Conditions (Goff)`，未换成官方显示名）。</summary>
            public string name;
            public string nameZh;
            public string officialNameEn;
            public string officialNameZh;
            /// <summary>档案形状（warlord_easy / empty_offensive_slot / …）—— 只用于排查，⛔ 不进规则。</summary>
            public string category;
            public string faction;
            public int cardArmy;
            public string type;
            public int cardType;
            public int spellType;
            public int cost;
            public int attack;
            public int ranged;
            public int health;
            public int armour;
            public string rarity;
            public int rarityRaw;
            public int keyword;
            public int cardShortId;
            public int expansionPack;
            public int initiative;
            public int attackDamageType;
            public int useOverDraw;
            public int targeted;
            public int whileInPlayAnim;
            public int hasActiveAbility;
            public int hasAlternativeAbility;
            public int autoAssign;
            public int cantBeRandomlyCreated;
            public int inventoryOptions;
            public int showInCollectionOptions;
            public string refNameId;
            public string cardDescriptionTextReferenceId;
            public string activeAbilityTextReferenceId;
            public string targetingTextReferenceId;
            public string officialNameKey;
            public string textKey;
            public string officialDescEn;
            public string officialDescZh;
            /// <summary>只排查用：原版数据里谁引用了它（生成器只读扫描结果）。</summary>
            public string[] referencedBy;
            /// <summary>🆕 v2：cards_engine 同 schema 的结构化行（14 张非占位有；13 张空槽为 null）。
            /// <para>类型 = 主表的 <see cref="CardDto"/>，因此直接复用主 `Parse` 的整套映射。只读。</para></summary>
            public CardDto engineRow;
        }

        /// <summary>丢掉本表缓存（<see cref="InvalidateCache"/> 里一并调；编辑器改表后重读用）。</summary>
        public static void InvalidateHiddenCardVariants()
        {
            _hiddenCardVariants = null;
            _hiddenCardVariantById = null;
            _hiddenCardVariantRowsById = null;
        }

        /// <summary>读 <c>Resources/hidden_card_variants.json</c> → <c>CardDef</c> 浅拷贝（懒加载、幂等）。
        /// <para>读不到 ⇒ 出声一次并返回空表（不缓存，补上资源后下次可读）—— 与其余旁表同一口径。</para></summary>
        public static List<CardDef> LoadHiddenCardVariants()
        {
            EnsureHiddenCardVariantsLoaded();
            return _hiddenCardVariants != null ? new List<CardDef>(_hiddenCardVariants) : new List<CardDef>();
        }

        /// <summary>按稳定 id 查一张隐藏 SO 的 <c>CardDef</c>；查不到（或表读不到）返回 <c>null</c>。
        /// <para>⛔ 只查本表，不回落可玩池、不按名字猜；要查池内卡请用 `FindById(CardDatabase.Load(), id)`。</para></summary>
        public static CardDef FindHiddenCardVariant(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            EnsureHiddenCardVariantsLoaded();
            if (_hiddenCardVariantById == null) return null;
            CardDef c;
            return _hiddenCardVariantById.TryGetValue(id, out c) ? c : null;
        }

        /// <summary>本表的 <c>id → CardDef</c> 查询委托（按 id；缺表/查不到返回 null）。</summary>
        public static Func<string, CardDef> HiddenCardVariantLookup()
        {
            EnsureHiddenCardVariantsLoaded();
            var map = _hiddenCardVariantById ?? new Dictionary<string, CardDef>(StringComparer.Ordinal);
            return key => { CardDef c; return !string.IsNullOrEmpty(key) && map.TryGetValue(key, out c) ? c : null; };
        }

        /// <summary>这张隐藏 SO 的原始真值行（含 `truth` / `engineRow`；查不到返回 <c>null</c>）。只读，⛔ 别改返回对象。</summary>
        public static HiddenCardVariantDto HiddenCardVariantRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            EnsureHiddenCardVariantsLoaded();
            if (_hiddenCardVariantRowsById == null) return null;
            HiddenCardVariantDto r;
            return _hiddenCardVariantRowsById.TryGetValue(id, out r) ? r : null;
        }

        /// <summary>隐藏变体借用的立绘 id = raw `refNameId`（指向同卡的原版池卡/变体；没有则 <c>null</c>）。
        /// 给 `ArtKeyOr` 兜底：EASY 督军/教程隐藏卡没有自己的独立插画资源时回落到本体那张，不改变规则。</summary>
        public static string HiddenVariantArtId(string id)
        {
            var r = HiddenCardVariantRow(id);
            return r != null && !string.IsNullOrEmpty(r.refNameId) ? r.refNameId : null;
        }

        /// <summary>只把 <paramref name="ids"/> 里**显式点名**的隐藏变体追加进一份新列表（不改入参、不查名字、不随机挑）。
        /// <para>给 `BattleDriver.ResolveDeck` 解析含隐藏 heroId 的原版 EASY 机器人牌组用：普通玩家卡组 / 普通对局没有隐藏 id
        /// ⇒ 返回的列表与入参成员相同。防御卡池/收藏等其它调用仍只吃主池。</para></summary>
        public static List<CardDef> WithExplicitHiddenVariants(IEnumerable<CardDef> pool, params string[] ids)
        {
            var list = new List<CardDef>();
            var have = new HashSet<string>(StringComparer.Ordinal);
            if (pool != null)
                foreach (var c in pool)
                    if (c != null && !string.IsNullOrEmpty(c.Id) && have.Add(c.Id)) list.Add(c);
            if (ids != null)
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i];
                    if (string.IsNullOrEmpty(id) || have.Contains(id)) continue;
                    var h = FindHiddenCardVariant(id);
                    if (h != null) { list.Add(h); have.Add(id); }
                }
            }
            return list;
        }

        static void EnsureHiddenCardVariantsLoaded()
        {
            if (_hiddenCardVariants != null) return;
            var asset = Resources.Load<TextAsset>(HiddenCardVariantsResourcePath);
            if (asset == null)
            {
                if (!_hiddenCardVariantsMissingLogged)
                {
                    _hiddenCardVariantsMissingLogged = true;
                    Debug.LogError($"[RuleEngine] 读不到 `Resources/{HiddenCardVariantsResourcePath}.json` —— "
                                 + "27 张未入其它旁表的隐藏 SO 变体（EASY/教程督军、教程变体卡、召唤变体、空进攻槽等）**一律查不到**。"
                                 + "重跑 `python -I -X utf8 工具/gen_hidden_card_variants.py --write`。");
                }
                return;      // ⚠️ 不缓存：补上资源后下一次还能读到
            }
            ParseHiddenCardVariants(asset.text);
        }

        /// <summary>13 张无 ability 的空槽：只按 raw 元数据建基础 <c>CardDef</c>（与 v1 相同；不接任何行为）。</summary>
        static CardDef BuildBasicHiddenCardVariant(HiddenCardVariantDto c)
        {
            // `Desc` 初值 = 官方 I2 模板原串（本表没有旧 OCR 行）；⛔ 不是规则解析输入。空槽无 ability。
            var def = new CardDef(c.id, string.IsNullOrEmpty(c.name) ? c.id : c.name,
                                  string.IsNullOrEmpty(c.type) ? "hidden" : c.type,
                                  c.officialDescEn ?? "", c.rarity ?? "", c.faction ?? "",
                                  c.cost, c.attack, c.health, c.ranged,
                                  Array.Empty<string>(),
                                  nameZh: c.nameZh ?? "", descZh: c.officialDescZh ?? "",
                                  fromOriginalPool: false,
                                  inventoryOptions: c.inventoryOptions,
                                  showInCollectionOptions: c.showInCollectionOptions,
                                  initiative: c.initiative,
                                  armour: c.armour,
                                  useOverDraw: c.useOverDraw,
                                  spellType: c.spellType,
                                  targeted: c.targeted,
                                  hasActiveAbility: c.hasActiveAbility,
                                  hasAlternativeAbility: c.hasAlternativeAbility,
                                  expansion: c.expansionPack,
                                  cantBeRandomlyCreated: c.cantBeRandomlyCreated != 0);
            def.AttachCardType(c.cardType);
            def.AttachKeywordId(c.keyword);
            def.AttachWhileInPlayAnim(c.whileInPlayAnim);
            def.AttachCardDescriptionTextReference(c.cardDescriptionTextReferenceId ?? "");
            def.AttachActiveAbilityTextReference(c.activeAbilityTextReferenceId ?? "");
            def.AttachTargetingTextReference(c.targetingTextReferenceId ?? "");
            return def;
        }

        /// <summary>主 Parse 用隐藏行会把全局卡名索引换成「只有隐藏名」—— 立刻用主池那份重建回来（同一口径）。</summary>
        static void RestoreMainPoolNameIndexAfterHiddenParse()
        {
            try
            {
                var main = _cache ?? Load();
                var pairs = new List<KeyValuePair<string, string>>(main.Count);
                for (int i = 0; i < main.Count; i++)
                {
                    var c = main[i];
                    if (c != null && !string.IsNullOrEmpty(c.Name))
                        pairs.Add(new KeyValuePair<string, string>(c.Name, c.NameZh));
                }
                CreatePool.BuildNameIndexFromNames(pairs);
            }
            catch (Exception e)
            {
                Debug.LogError("[RuleEngine] 隐藏变体解析后恢复主池卡名索引失败：" + e.Message);
            }
        }

        /// <summary>从隐藏督军的 engineRow 收集 `trigger46→ca100` 的 `abilitySummon.ids`，合并进 TalentCardData（只加不改主表）。</summary>
        static void RegisterHiddenTalentEntries(List<CardDto> rows)
        {
            if (rows == null || rows.Count == 0) return;
            var entries = new List<KeyValuePair<string, string[]>>();
            for (int i = 0; i < rows.Count; i++)
            {
                var d = rows[i];
                if (d == null || string.IsNullOrEmpty(d.id) || d.triggerAbilityIndices == null || d.abilitySummon == null) continue;
                var ids = new List<string>();
                for (int k = 0; k < d.triggerAbilityIndices.Length; k++)
                {
                    var t = d.triggerAbilityIndices[k];
                    if (t == null || t.trigger != 46 || t.ca != 100) continue;
                    for (int j = 0; j < d.abilitySummon.Length; j++)
                    {
                        var s = d.abilitySummon[j];
                        if (s == null || s.ab != t.ab || s.lg != t.lg || s.ids == null) continue;
                        for (int m = 0; m < s.ids.Length; m++)
                            if (!string.IsNullOrEmpty(s.ids[m]) && !ids.Contains(s.ids[m])) ids.Add(s.ids[m]);
                    }
                }
                if (ids.Count > 0) entries.Add(new KeyValuePair<string, string[]>(d.id, ids.ToArray()));
            }
            if (entries.Count > 0) TalentCardData.RegisterHiddenEntries(entries);
        }

        /// <summary>纯解析口（不碰 Resources；自检/离线可直接喂字符串）→ 新的 <c>List&lt;CardDef&gt;</c> 浅拷贝。
        /// <para>v2：先把带 <c>engineRow</c> 的行交给主 <see cref="Parse"/> 走同一套结构化映射；再用主池重建卡名索引；
        /// 无 engineRow 的空槽走基础构造。坏行出声丢弃，`count` 不符出声（与其它旁表同口径）。</para></summary>
        public static List<CardDef> ParseHiddenCardVariants(string json)
        {
            var list = new List<CardDef>();
            var byId = new Dictionary<string, CardDef>(StringComparer.Ordinal);
            var rows = new Dictionary<string, HiddenCardVariantDto>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("[RuleEngine] 隐藏变体旁表是空字符串 —— 返回空表。");
                _hiddenCardVariants = list; _hiddenCardVariantById = byId; _hiddenCardVariantRowsById = rows;
                return new List<CardDef>();
            }
            var file = JsonUtility.FromJson<HiddenCardVariantFileDto>(json);
            if (file == null || file.cards == null)
            {
                Debug.LogError($"[RuleEngine] 隐藏变体旁表解析失败（{json.Length} 字符）—— 返回空表。");
                _hiddenCardVariants = list; _hiddenCardVariantById = byId; _hiddenCardVariantRowsById = rows;
                return new List<CardDef>();
            }
            if (file.version < 1)
                Debug.LogWarning($"[RuleEngine] 隐藏变体旁表 version={file.version} < 1 —— 旧表/缺列，按缺字段读。");

            var ordered = new List<HiddenCardVariantDto>();
            var engineDtos = new List<CardDto>();
            foreach (var c in file.cards)
            {
                if (c == null || string.IsNullOrEmpty(c.id))
                {
                    Debug.LogError("[RuleEngine] 隐藏变体旁表里有一行**没有 `id`** —— 该行丢弃。");
                    continue;
                }
                if (rows.ContainsKey(c.id))
                {
                    Debug.LogError($"[RuleEngine] 隐藏变体旁表里 `id = {c.id}` **重复** —— 后一条丢弃。");
                    continue;
                }
                // 防御：这张表只许装隐藏卡。生成器逐张断言；运行时再出声一次，⛔ 不静默收一张可见卡。
                if (c.showInCollectionOptions != 0 || c.inventoryOptions != 10)
                    Debug.LogError($"[RuleEngine] 隐藏变体旁表 `{c.id}`（{c.name}）的旗标不是 Hide/NotInInventory"
                                 + $"（show={c.showInCollectionOptions} inv={c.inventoryOptions}）—— 表坏了，重跑生成器。");
                rows[c.id] = c;
                ordered.Add(c);
                if (c.engineRow != null) engineDtos.Add(c.engineRow);
            }

            // ---- 结构化行：交给主 Parse 同一套映射（cards_engine FileDto v50 形状）----
            Dictionary<string, CardDef> structured = null;
            if (engineDtos.Count > 0)
            {
                var wrap = new FileDto { version = HiddenEngineRowSchemaVersion, count = engineDtos.Count, cards = engineDtos.ToArray() };
                string engineJson = JsonUtility.ToJson(wrap);
                try
                {
                    var parsed = Parse(engineJson);
                    structured = new Dictionary<string, CardDef>(StringComparer.Ordinal);
                    for (int i = 0; i < parsed.Count; i++)
                        if (parsed[i] != null && !string.IsNullOrEmpty(parsed[i].Id)) structured[parsed[i].Id] = parsed[i];
                }
                finally
                {
                    RestoreMainPoolNameIndexAfterHiddenParse();
                }
                RegisterHiddenTalentEntries(engineDtos);
            }

            foreach (var c in ordered)
            {
                CardDef def = null;
                if (structured != null) structured.TryGetValue(c.id, out def);
                if (def == null) def = BuildBasicHiddenCardVariant(c);       // 空槽 / 未来旧表无 engineRow 的向后兼容
                list.Add(def);
                byId[c.id] = def;
            }
            if (file.version >= 2 && engineDtos.Count > 0 && structured != null)
            {
                // 出声口径：声明有 engineRow 的隐藏行必须被主 Parse 接受，缺一张就是表/映射坏了（⛔ 不静默降级成空壳）。
                for (int i = 0; i < ordered.Count; i++)
                {
                    var c = ordered[i];
                    if (c.engineRow != null && !structured.ContainsKey(c.id))
                        Debug.LogError($"[RuleEngine] 隐藏变体 `{c.id}`（{c.name}）带 engineRow 但主 Parse 没有产出它 —— 已退回基础壳，结构化列为空。");
                }
            }
            if (file.count != list.Count)
                Debug.LogError($"[RuleEngine] 隐藏变体旁表 `count` = {file.count}，实读 {list.Count} 张 —— 表坏了。");
            _hiddenCardVariants = list;
            _hiddenCardVariantById = byId;
            _hiddenCardVariantRowsById = rows;
            Debug.Log($"[RuleEngine] 隐藏变体旁表 v{file.version}：**{list.Count}** 张（结构化 engineRow {engineDtos.Count} 张由主 Parse 挂载；"
                    + "⛔ 不进可玩池/收藏/开包/选秀）—— 来自 `Resources/{HiddenCardVariantsResourcePath}.json`");
            return new List<CardDef>(list);
        }
    }
}
