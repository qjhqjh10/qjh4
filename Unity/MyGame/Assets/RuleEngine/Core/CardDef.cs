// CardDef.cs — 静态卡牌定义
//
// 数据来源：`d:/4/Unity/数据/游戏数据/card_stats.json`（1212 张，OCR + 数值合并的产物）
//
// 🔴 **语义判据的顺序（照 `CLAUDE.md` 铁律 2 的 2026-09-25 口径）**：
//   · ✅ **权威 = ① 原版全量反编译方法体** `d:/2/tools/decomp_full/`（26,282 个方法体）
//     → **② 解包资源字段** `d:/2/新解包资源/assets_full/` → **③ 成品卡图卡面文字**
//     `d:/2/Warpforge部队卡片/`。
//   · ⚠️ 《Warpforge Offline Rulebook》（`资料/规则书/…_中文翻译.md`）是**粉丝实体版规则书**
//     （它自己第 5 行写着 `Not official. Fan project.`，第 9 行写着落到实体要 creative
//     interpretation）⇒ **只能当第二来源/旁证**，**不能当权威**。
//   · ⚠️ `d:/warpforge/scripts/rule_core.gd` = **我们自己的上一版 Godot 复刻**（70 个 `.gd`），
//     **只能当对照/旁证**（读作「我们当时是怎么写的」），**不能当原版语义判据**。
//     本文件下面凡引 `rule_core.gd:<行>` 的，一律按此口径读。
//
// ⚠️ **2026-10-18 更正（铁律 5）**：本行原来写「**语义来源**：`rule_core.gd` 的
//   `_parse_keywords` / `KW_MATCH`」—— **那是错的**：那份 `.gd` 是我们自己的复刻、不是原版，
//   它的**语义**没有判据地位；`KeywordTable` 的切分/规范化规则只是**那时照着实现过一版**
//   （出处 = `CLAUDE.md` 铁律 2 的 2026-09-18 更正）。
//
// ⚠️ 本文件属于 `Core/` —— **不允许依赖 UnityEngine**（见 资料/规则引擎_设计.md 第二节）。
using System.Collections.Generic;

namespace RuleEngine
{
    /// <summary>
    /// 卡牌定义（不可变）。表现层通过 <see cref="ICardProvider"/> 消费它。
    ///
    /// 除了关键词，卡上还能带**效果**：`"Rally: Damage 1 EnemyWarlord"` 这种
    /// `关键词: 效果文字`。
    ///
    /// 🔴🔴 **2026-10-12（`A1618`）就地订正（铁律 5）—— 本条原来写「效果文字走 `EffectSpec` 那个
    /// 封闭文法，解析不出来的会被记进 <see cref="UnparsedEffects"/> —— 卡面上标 `*`」，
    /// 那两句**今天都不成立**：**
    ///   ① **不是所有效果文字都走 `EffectSpec`**：那只是**我们自己设计的那批卡**用的**极小封闭文法**
    ///      （只认 `Damage` / `Heal` / `Draw`，见 `EffectSpec.cs` 文件头）。**原版卡的卡面正文明文**
    ///      走的是 <see cref="TriggerOps"/> 那条路（`EffectText` —— 战术卡用的**同一台**解析器，
    ///      判据与理由见 `CollectTriggerOps` 上方那段 2026-09-13 的注释）。把原版卡面英文喂给
    ///      `EffectSpec` 是**问错了层**：全池实测**带那 5 个触发词的 122 处、`EffectSpec` 命中 0**
    ///      ⇒ 那 122 处「解析不出来」**全是假阳性**（正文真的会跑）。
    ///   ② **卡面那个 `*` 不走 `UnparsedEffects`**：真正判它的是
    ///      `BattleDriver.UnimplementedNotes` → `EffectText.WillRunOps` + `EffectText.OpHasMechanism`
    ///      （**按卡类型问对的层**，见那两处的注释）。
    /// ⇒ 所以 <see cref="UnparsedEffects"/> **只对「我们自己设计的那批卡」有意义**，它对原版卡
    ///   恒为空（下面构造函数里那道 `if (FromOriginalPool)` 就是这件事）—— ⛔ 别再把它的条数
    ///    当成「有多少张原版卡的正文跑不了」（那个数在 `EffectText.WillRunOps` 那一路）。
    /// </summary>
    public partial class CardDef : ICardProvider
    {
        // 用只读自动属性而不是字段 —— 接口成员是属性，字段实现不了（会报 CS0535）

        /// <summary>
        /// **牌的身份**（<see cref="ICardProvider.Id"/>）。牌组 / 存档 / 联机 / 卡面缓存全部按它认牌。
        ///
        /// ⚠️ **它不是卡名**（现核 `cards_engine.json`：**0 / 1126 张**的 `id` 等于 `name`，
        /// 形如 `ASH_Autarch` / `ASH32`），而且**卡名会重**（现核 3 个重名：`Terminator Champion` /
        /// `Maulerfiend` / `Terminator`）⇒ **别拿 `Name` 当键**。
        /// </summary>
        public string Id { get; }
        /// <summary>英文卡名（卡面标题行）。**重名是真的**（见 <see cref="Id"/>）⇒ 键一律用 `Id`。</summary>
        public string Name { get; }
        /// <summary>
        /// 卡类：`unit` / `tactic` / `hero` / `defence` / **`enchantment`**
        /// （前四种现核卡池 586 / 445 / 56 / 39；`enchantment` 现读 **1** 张 —— 见下面那一段）。
        /// 🔴 **它决定的是「谁走路」**，不是「谁强」：`unit`+`hero` 才上棋盘
        /// （<see cref="IsUnit"/>）、才收事件监听（<see cref="CanListenForEvents"/>）；
        /// `tactic`/`defence` 走另一条路（打出即结算 / 手牌陷阱）。
        ///
        /// <para>🔴 **🆕 2026-10-25（引擎线 `X20`）：`enchantment` = 原版 `cardType 20` 的【隐藏附魔模板】**
        /// —— 它**不是**「可打出的卡」：不进卡组、不进手牌、不进收藏、不能被 `create` 造出来
        /// （原版 `inventoryOptions = 10 NotInInventory` ∧ `showInCollectionOptions = 0 Hide`）。
        /// 它的唯一存在形式是**挂在某个 `CardInstance` 上**（见 `Core/Enchantment.cs` 的附魔层，
        /// 原版 `EntityScript.activeEnchantments // +0x110`）。
        /// 现读池内只有一张：`Pray Enchantment`（`id = 9218576fd3e26554db5b4c239a36dbc7`，
        /// 23 张 `pray` 卡在祈祷时挂它）。判据 → `资料/普查产出_1025/X20_PrayEnchantment入池_执行报告.md`。</para>
        ///
        /// <para>⛔ **别把 `enchantment` 塞进任何「卡种白名单」**（`IsUnit` / `CanListenForEvents` /
        /// `DeckRules` / `CreatePool` 的候选池 / `CardDatabase.OfFaction` 的阵营卡表）——
        /// 那会让一张**永远不会被打出**的模板卡出现在玩家能看见/能操作的地方。
        /// 判据落点：`IsEnchantment` 一处，消费点逐处写明。</para>
        ///
        /// ⚠️ 多处按**字符串相等**判卡类（`c.Type != "tactic"`），**改这里的取值会静默改变卡池分组**。
        /// </summary>
        public string Type { get; }
        /// <summary>
        /// 卡面效果原文（英文）。`EffectText` 的**唯一输入**（`<see cref="EffectText.Split"/>` 按 `.` 切句）。
        ///
        /// ⚠️ 注意它的含义**随卡类变**：原版卡（<see cref="FromOriginalPool"/>）这一格就是效果原文；
        /// 我们自己设计的那 26 张，这一格是**风味文字**（效果在 `keywords` 里，见那个属性的注释）。
        /// </summary>
        public string Desc { get; }
        /// <summary>
        /// 稀有度（现核卡池取值只有五种：`common` / `rare` / `epic` / `legendary` / `special`）。
        /// **它决定「能带几张」** —— 卡组合法性与收藏的「x1 / x2」都读 `DeckRules.CopyLimit(Rarity)`；
        /// 卡框的四档也按它取。⛔ 别把它当成「卡有多强」的数值判据。
        /// </summary>
        public string Rarity { get; }
        /// <summary>
        /// 阵营（**英文枚举名**：`Ultramarines` / `Goff` / `SaimHann` / …，另有 `Neutral`）。
        /// 与表现侧的卡背表 `CardbackTable` 的 `army` 字段**逐字同名**（那一边按它取卡背 / 取框色）。
        /// ⚠️ 造牌类效果（`Create …`）的候选池也按它筛，见 `CreatePool.Resolve`。
        /// </summary>
        public string Faction { get; }

        /// <summary>中文卡名。**空串 = 这张卡没有翻译** —— 卡面回英文名（不静默）。
        /// 只有原版那 1131 张才有值（来自 `数据/卡牌翻译/zh_cards.json`）；
        /// 我们自己设计的 26 张卡走 `CardText` 那张表，这里留空。</summary>
        public string NameZh { get; }

        /// <summary>中文效果文字。空串 = 没有（原因同 <see cref="NameZh"/>）。</summary>
        public string DescZh { get; }

        /// <summary>
        /// **兵种**（`Infantry` / `Vehicle` / `Drone` / `Beast` / `Daemon` / `Elixir` / `Secret` …）。
        ///
        /// 原版数据（`card_stats.json` 的 `subtype`）里**一直都有**，我们 2026-09-12 才发现自己在
        /// 生成卡表时把它丢了。补回来的用处有两个，都是硬需求：
        ///   ① **目标过滤** —— 卡面写 `a friendly Vehicle` 时能真正筛出载具。
        ///      此前只能按整个目标池打，12 张卡挂在「打得比卡面宽」那一栏里当已知缺陷
        ///      （见 `EffectTargetSpec.KindUnfilterable`）。
        ///   ② **造牌候选池** —— `Create three Ultramarines Vehicles`、
        ///      `Create a random Combat Elixir` 全靠它筛。规则书附录 C 的骰子查找表就是按兵种分组的。
        ///
        /// 空串 = 原版数据里就没有（1212 张里剩 95 张，多半是 token / 未实装卡）。
        /// **不许猜**：空串一律按「不过滤」处理，并如实报出来。
        /// </summary>
        public string Subtype { get; }

        /// <summary>🆕 v19（2026-10-23 · 引擎线 `新账-97` ③/⑤）：原版 `RawCardScript.spellType`
        /// （`d:/2/tools/il2cpp_out/dump.cs` 的 `SpellType` 枚举：`0 Normal` / `60 SecretOrder` /
        /// `120 Quest` / `150 Secret` / `230 Sabotage` / `260 CombatElixir` …）。
        /// <para>`-1` = **未知**（快照里没有这张卡 / 旧表 &lt; v19）—— ⛔ 别当成 `Normal(0)`。</para>
        /// <para>消费端两处：① <see cref="CardCriteria.SpellType"/>（事件主语筛，`DA66` 的 Secret=150）；
        /// ② <see cref="Enchantments"/> 的附魔 `SpellType` 兜底
        /// （原版 `EntityScript__HasSecretOrders.c:31` 读的就是附魔卡这一格 = 60）。</para></summary>
        public int SpellType { get; private set; } = -1;

        /// <summary>
        /// 原版 `PlayerItem.expansionPack`（`CardExpansionType` 枚举，`PlayerItem.cs:8/77`）。
        /// 🆕 **2026-10-25（完全复刻 · 执行代理 A · 收藏域代理 `C` 的改动请求 ②）** 新加。
        ///
        /// <para>**判据（第一权威，现读）**：原版**唯一的运行期读取点** =
        /// `CardNameFilter.CheckInputTextSearch`（`CardNameFilter.cs:132-142`）：
        /// <code>
        ///   if (((PlayerItem)card).expansionPack != CardExpansionType.Default) {
        ///       string s = ((Enum)expansionPack).ToString().ToLower();   // ← 枚举**成员名**
        ///       … 文本包含匹配 …
        ///   }
        /// </code>
        /// ⇒ **收藏页的「名字」搜索框**除了卡名 / 卡牌描述，还会拿**资料片的枚举成员名**
        /// （小写，例如 `leviathandrop1` / `noexpansion`）去做包含匹配；`Default(0)` **不参与**。</para>
        ///
        /// <para>`CardExpansionType` 全表（`CardExpansionType.cs` 现读）：
        /// `Default=0 · NoExpansion=5 · LeviathanDrop1=10 · GoffDrop1=15 · BlackLegionDrop1=20 ·
        /// TauDrop1=25 · UltramarinesDrop1=30 · SautekhDrop1=35 · SaimHannDrop1=40 ·
        /// GenestalerCultsDrop1=45 · SororitasDrop1=50 · UltraMarinesDrop2=55 · AstraMilitarumDrop1=60 ·
        /// OrksExpansion1=65 · SaimHannDrop2=70 · UltramarinesExpansion1=75 · DarkAngelsDrop1=80`。</para>
        ///
        /// <para>`-1` = **未知**（旧表 / 调用方没给）—— ⛔ 别当成 `Default(0)`：
        /// 两者的搜索行为**恰好相同**（都不参与匹配），但「未知」不该被当成「原版说了没有」。
        /// ⚠️ 现读卡池 1128 张的分布：`0`×897 · `75`×38 · `65`×37 · 其余 12~13 张各一档 · `5`×1。</para></summary>
        public int Expansion { get; private set; } = -1;

        /// <summary>
        /// 原版 `RawCardScript.cantBeRandomlyCreated`（`RawCardScript.cs` 的公开 bool 字段）——
        /// 「这张卡不能被随机生成」。🆕 **2026-10-25（完全复刻 · 执行代理 A · 账 2b）** 新加。
        ///
        /// <para>**判据（第一权威，现读）**：原版**唯一**的运行期读取点 =
        /// `AbilityLogic.GetTargets`（`AbilityLogic.cs:723-…`）的 `targetsAffected == choiceResolution`
        /// 分支 —— `filterSpecificCards` 为空时**回落全卡池**，逐张：
        /// `CheckIfRawCardMeetsCriteria(...) ∧ !rawCard.cantBeRandomlyCreated ∧ !rawCard.IsHidden()`
        /// ⇒ 三条闸缺一不可（`grep -rln cantBeRandomlyCreated` 全量反编译只命中 `AbilityLogic` + 定义）。</para>
        ///
        /// <para>📊 **可达性**：现读卡池 **1128 张里 167 张 = 1** ⇒ 这个闸一旦挂上就真的会筛人。</para>
        /// </summary>
        public bool CantBeRandomlyCreated { get; private set; }

        /// <summary>
        /// 资料片的**枚举成员名**（小写），给「名字搜索」用 —— 与 `CardNameFilter.cs:140` 那句
        /// `((Enum)expansionPack).ToString().ToLower()` 逐字同义。
        /// `Expansion &lt;= 0`（未知 / Default）⇒ 返回 `null`（原版那一支不参与匹配）。
        /// ⚠️ 认不出的值 ⇒ 返回 `null` 且由调用方**出声**（别静默当默认）—— 原版那是一个真枚举，
        /// 认不出只可能是我们的表比原版新（`CardExpansionType` 加了成员而我们没跟）。
        /// </summary>
        public string ExpansionSearchName
        {
            get
            {
                switch (Expansion)
                {
                    case 5:  return "noexpansion";
                    case 10: return "leviathandrop1";
                    case 15: return "goffdrop1";
                    case 20: return "blacklegiondrop1";
                    case 25: return "taudrop1";
                    case 30: return "ultramarinesdrop1";
                    case 35: return "sautekhdrop1";
                    case 40: return "saimhanndrop1";
                    case 45: return "genestalercultsdrop1";
                    case 50: return "sororitasdrop1";
                    case 55: return "ultramarinesdrop2";
                    case 60: return "astramilitarumdrop1";
                    case 65: return "orksexpansion1";
                    case 70: return "saimhanndrop2";
                    case 75: return "ultramarinesexpansion1";
                    case 80: return "darkangelsdrop1";
                    default: return null;      // `0` = Default（原版不参与）/ `-1` = 未知
                }
            }
        }

        // ==================================================================
        //  🆕 v21（2026-10-24 · 引擎线 `A20` · 第三批 ①/②）：
        //  主动能力的**分支闸 / 装填位 / 任务位**
        // ==================================================================
        //  判据（第一权威 = 全量反编译；逐条行号 → `工具/gen_cards_engine.py` 的 `ABILITY_GATE_REPORT`）：
        //    · `hasActiveAbility` `+0x220`（由卡数据 `+0x2A9` 灌）—— `CardScript.DoesAbilityRequireLoading:13`；
        //    · `ActiveAbility.needsLoading` **`ActiveAbility` 对象内部 `+0x22`**（⚠️ 不是 `CardScript` 的
        //      `+0x22`：那一带是 `k__BackingField` 打包区，见 `dump.cs:35444-35449`）；
        //    · `hasAlternativeAbility` `+0x2AA` ＋ `normalAbilityBoardCriteria` `+0x2B0`
        //      → `RawCardScript__GetActiveAbility.c` 全文 17 行；
        //    · `_quest` `+0x240` / `questTimes` `+0x7C`。
        //
        //  🔴 **`-1` = 未知**（旧表 < v21 / 真值里没这张卡），⛔ 别当成 `0`（= 假）。
        //     缺列的旧表由 `CardDatabase.Parse` 的 `< 21` 守卫出声。
        //  🔴 **⛔ 别拿 `Ability != null` 顶 `HasActiveAbility`**：池内 `desc` 含 `Ability:` 的卡 **0 张**，
        //     而真值 `hasActiveAbility == 1` 有 **87 张** —— 拿它顶会把 87 张静默判成假
        //     （`资料/普查产出_1023e/C2_引擎线判据_卡表加载位与字段.md` F-01 明写）。

        /// <summary>`-1` 的**唯一来源**（= `ConditionUnknown`；两处必须是同一个数）。</summary>
        public const int GateUnknown = -1;

        /// <summary>🆕 v21：原版 `CardScript.hasActiveAbility`（`+0x220`）。`0` = 没有主动能力；
        /// `1` = 有；`-1` = 未知。读点 = `ConditionEval` 的 280 `siege` / 190 `hasAbility`。</summary>
        public int HasActiveAbility { get; private set; } = GateUnknown;

        /// <summary>🆕 v21：原版 `ActiveAbility.needsLoading`（`ActiveAbility` 对象内 `+0x22`）。
        /// `0` = 不需要装填位；`-1` = 未知。现读 1,351 张**全是 0**（⇒ 280 今天恒假）。</summary>
        public int ActiveAbilityNeedsLoading { get; private set; } = GateUnknown;

        /// <inheritdoc cref="ActiveAbilityNeedsLoading"/>
        public int AlternativeAbilityNeedsLoading { get; private set; } = GateUnknown;

        /// <summary>🆕 v21：原版 `RawCardScript.hasAlternativeAbility`（`+0x2AA`）。
        /// 只有 `1` 才可能走替代支；`-1` = 未知。现读池内只有 `SW21` 一张。</summary>
        public int HasAlternativeAbility { get; private set; } = GateUnknown;

        /// <summary>🆕 v21：原版 `RawCardScript._quest`（`bool @+0x240`）。`0` = 不是任务卡；
        /// `-1` = 未知。现读 1,351 张全是 0。读点 = `ConditionEval` 的 320 `hasQuestCompleted`。</summary>
        public int Quest { get; private set; } = GateUnknown;

        /// <summary>🆕 v21：原版 `RawCardScript.questTimes`（`int @+0x7C`）——
        /// **不在 320 的求值链里**（另一条链：`EntityScript__ReachedQuestCounter.c:5-14`）。
        /// 只落数据，今天没有消费点。</summary>
        public int QuestTimes { get; private set; } = GateUnknown;

        /// <summary>🆕 v21：原版 `RawCardScript.normalAbilityBoardCriteria`（`BoardCriteria @+0x2B0`）。
        /// **`null` = 原版那个恒真的默认 criteria**（缺席这一列），⛔ 不是「判不了」。
        /// 语义 → <see cref="BoardGateSpec"/>；求值 → <see cref="CountEval.MeetsBoardCriteria"/>。</summary>
        public BoardGateSpec NormalAbilityBoardCriteria { get; private set; }

        /// <summary>🆕 v21：原版 `BoardCriteria`（`+0x2B0`）在引擎里的形状 ——
        /// `{countOptions, triggerIf, referenceValue, countSet}`。
        /// <para>🔴 `CountSet` 与 <see cref="ConditionSpec.CountSet"/> **同一个类**（原版都是
        /// `TargetCriteria` ＋ `BoardCriteria.playerTurn`，逐字同形）⇒ ⛔ 别另开一份字段表。</para>
        /// <para>`-1` = 未知/没落（同 <see cref="CountSetSpec.Unknown"/>）。</para></summary>
        public sealed partial class BoardGateSpec
        {
            /// <summary>原版 `BoardCriteria.countOptions`（`0 AllTargets` / `10 EnemiesMinusAllies`）。</summary>
            public int CountOption = GateUnknown;
            /// <summary>原版 `BoardCriteria.triggerIf`（`StatFilterOptions`：1 EqualTo / 2 EqualOrHigher /
            /// 3 EqualOrLower / 8 RandomChance）。</summary>
            public int StatOption = GateUnknown;
            /// <summary>原版 `BoardCriteria.referenceValue`（拿来比的那个数）。</summary>
            public int ReferenceValue = GateUnknown;
            /// <summary>原版 `BoardCriteria.countCriteria` ＋ `playerTurn`。`null` = 未知。</summary>
            public CountSetSpec CountSet;
        }

        /// <summary>
        /// 🆕 v21：**这次该走「替代」那一支吗** —— 原版 `RawCardScript.GetActiveAbility` 的
        /// `hasAlternativeAbility &amp;&amp; !MeetsCriteria(...)` 那两行（全文 17 行）。
        ///
        /// <para>🔴 **方向**：`true` = **替代支**（`alternativeAbility`）；`false` = **普通支**（`activeAbility`）。
        /// 满足 criteria ⇒ 走普通支。⛔ 别把这个取反（`A11` 报告的 `alternative.why` 就写反过一次）。</para>
        ///
        /// <para>`null` = **判不了**（`hasAlternativeAbility` 未知 / criteria 里有本版没实现的筛）。
        /// 调用方拿到 `null` 时**不许自己挑一档** —— 按 `ConditionEval` 的同一契约返回 `null` 并出声。</para>
        ///
        /// <para>`hasAlternativeAbility == 0` ⇒ **原版连 `MeetsCriteria` 都不调**，直接普通支
        /// ⇒ 返回 `false`（不是「条件满足」，是「这条闸根本不看」——两者对本方法的结果相同）。</para>
        /// </summary>
        /// <param name="owner">这张卡的拥有者（`playerTurn` 那一格要拿它比 `ctx.Active`）。</param>
        /// <param name="actor">这张卡在场上的那个单位（`includeSelf` / `excludeNotSelf` 两格要它）。</param>
        public bool? UsesAlternativeAbility(BattleContext ctx, int owner, UnitState actor = null)
        {
            int alt = HasAlternativeAbility;
            if (alt < 0) return null;                     // 未知 ⇒ 不许猜
            if (alt == 0) return false;                   // 原版不调 MeetsCriteria ⇒ 普通支
            bool? met = CountEval.MeetsBoardCriteria(ctx, owner, NormalAbilityBoardCriteria, actor, out _, false, NormalAbilityBoardCriteria != null ? NormalAbilityBoardCriteria.ConditionsFilter : 0);   // 🆕 2026-10-29（B97_W5 · 账 676 的 (b) 格）：`countCriteria.conditionsFilter` 现在跟着 `BoardGateSpec` 走（判据 `BoardAnalysis__MeetsCriteria.c:110-113` 候选逐个过的是 countCriteria 自己的条件）—— 本行是**同行改写**，⛔ 别拆成两行（会把下游账落点推走）
            if (met == null) return null;
            return !met.Value;
        }

        /// <summary>🔴🆕 **2026-10-23（引擎线 `新账-95` #2）：原版 `RawCardScript.targeted`（`+0x268`）**
        /// —— 「这张卡打出时**要在棋盘上点一个目标**」。
        ///
        /// <para>**判据**（第一权威 = 全量反编译）：`RawCardScript__IsValidTarget.c:8-44` 是
        /// `cardTargetCriteria`（`+0x280`）的唯一消费者 —— 它先要求目标 `IsInPlay`、再过
        /// ward / camouflage / `HasCurrentTrait(0x46)` 三道附加闸，最后
        /// `FilterMethods.CheckIfMeetsCriteria(…, cardTargetCriteria, …)`。而
        /// `cardTargetCriteria` **只对 targeted 卡有意义**：`targeted = 0` 的卡全池 3 张
        /// （`Path of the Warrior` / `Skyborne Deployment` / `Alpha Warrior`）也带这一格，
        /// 但它们**从不选目标**（例：`Give Shuriken 1 to your units` 的池子绝不是 `isWarlordOrVehicle`）
        /// ⇒ **没有这一位当闸就会把目标池筛错**。</para>
        ///
        /// <para>`-1` = **未知**（旧表 / 真值里没这张卡）—— ⛔ 别当成 `false`：未知时
        /// **不接** `cardtarget` 那一档（宁可退回正文）。今天卡表 **1127/1127** 都有这一列
        /// （`0` = 881 张 / `1` = 246 张，2026-10-23 现读）。</para>
        ///
        /// <para>**消费点**：`EffectText.AssignCardTargetFallback` —— 对 `Targeted == 1` 的卡，
        /// 把卡级 `role="cardtarget"` 那一条条件行落成 op 的 `TargetCondition`
        /// （= 原版 `IsValidTarget` 的 `cardTargetCriteria` 那一道）。</para></summary>
        public int Targeted { get; private set; } = -1;

        /// <summary>🆕 2026-10-25（P3 · 账里 3 条 C）：原版 `RawCardScript.specialAttackScoringCriteria`
        /// （**bool**，`+0x2F8`，`dump.cs:23358`）。
        ///
        /// <para>**语义**：这张卡的攻击**走自己的 `ScoringCriteria` 打分**（而不是通用的
        /// 「伤害/价值」那套）。原版唯一判据口 = `CardScript.HasSpecialAttackScoring()`
        /// （= 这一位 **∧ 当前不带 `jam`**，`decomp_full/CardScript__HasSpecialAttackScoring.c`）；
        /// 消费点两处（都在 AI）：`AI.SelectBestAction` 的「`endTurn` 平手例外」里作为**排除项**
        /// （`AI.cs:702`）、`AI.IsBetterAction` 同一形状（`AI.cs:822`）。</para>
        ///
        /// <para>🔴 **真值现读 1,351 张全 `0`**（`cards_raw.json` 的 `full_raw` 逐个读；
        /// 与 `资料/普查产出_1018/AUD_T06_AI评分口径.md` §二 同结论）⇒ 本列今天**无可观测差异**，
        /// 只是把「原版有这一维」带进卡表，将来数据出现时自动生效。</para></summary>
        public bool SpecialAttackScoring { get; private set; }

        /// <summary>这张卡是不是来自**原版卡池**（`cards_engine.json`，由
        /// <see cref="CardDatabase.Parse"/> 置 true）。我们自己设计的那 26 张是 false。
        /// <para>用处：卡面文字怎么取。原版卡的卡面写的是**它自己的效果原文**
        /// （`卡面.png` 上就是那段字，见 `Desc`），而我们自设计的卡卡面写的是
        /// **引擎结算得到的关键词**（`Desc` 对我们那 26 张是风味文字，不是效果）。</para></summary>
        public bool FromOriginalPool { get; }

        /// <summary>🔴 🆕 **2026-10-14（`A1070` 第 ③ 档）：督军后手那一局会拿到的那张防御卡**
        /// —— 原版 `RawCardScript.goSecondCardInHand`（督军 SO 上的一个 **PPtr**，偏移 +0x150）。
        /// **只有督军卡（`Type == "hero"`）可能有值**，其余卡恒 `null`。
        ///
        /// 它由 <see cref="CardDatabase.Parse"/> 在建完卡表之后**按 id 反查**置上（数据里存的是
        /// <see cref="GoesSecondId"/> 这个字符串 —— 序列化格式存不了对象引用，原版那个 PPtr 也一样）。
        /// 数据源 = `Unity/数据/游戏数据/warlord_goes_second.json`（**原版真值**，从抢救出的远端包
        /// `allcards` 解出，见该文件的 `provenance`），由 `工具/gen_cards_engine.py` 写进卡表的
        /// `goesSecond` 一列。
        ///
        /// ⚠️ **真值只覆盖 11 个阵营**（原版那份 2025-07-30 快照里 EmperorsChildren / SpaceWolves
        /// 的督军**根本没有这个字段**）⇒ 那两族的督军这里是 `null`，引擎会**出声 + 不给卡**
        /// （⛔ 不许拿卡组里那张顶上，那是猜）。
        /// ⚠️ 消费点**只此一处**：`RuleCore.GoesSecondCard` 的第 ③ 档。
        /// </summary>
        public CardDef GoesSecondCard { get; set; }

        /// <summary>数据里原样存的那条 id（<see cref="GoesSecondCard"/> 的来源；反查失败时非空
        /// —— 那时 <see cref="GoesSecondCard"/> 是 null 且 `CardDatabase` 已经**出过声**）。</summary>
        public string GoesSecondId { get; }

        /// <summary>🔴 🆕 **2026-10-14（`A1798`）：原版 `RawCardScript.inventoryOptions` 的原样值**
        /// （`CardInventoryOptions`：`InInventory = 0` / `CantAddToDeck = 5` / `NotInInventory = 10`）。
        ///
        /// **它是「这张卡能不能进卡组」的唯一判据**（判据只此一处 = <see cref="DeckRules.CannotAddToDeck"/>）——
        /// 原来那个「按 `Subtype` 猜」的自定口径（`DeckRules.IsEffectOnly`）**已按用户 2026-10-14 的拍板删掉**。
        /// 数据源 = `数据/游戏数据/card_inventory_options.json`（原版真值，同 `allcards` 快照）
        /// → `工具/gen_card_inventory_options.py` → `工具/gen_cards_engine.py` → `CardDatabase.Parse`。
        ///
        /// ⚠️ **`-1` = 真值里查不到这张卡**（真值快照 = 2025-07-30，比现池旧；整个 SpaceWolves 阵营与
        /// 暗黑天使 `DA75..DA74` 等新卡快照里没有）—— ⛔ **别把 `-1` 当成 0（InInventory）**。
        /// 取值与含义见那个 JSON 的 `invariant` 段；⛔ 别在别处另写一份判定。</summary>
        public int InventoryOptions { get; }

        /// <summary>同上的 `RawCardScript.showInCollectionOptions`
        /// （`ShowInCollectionOptions`：`Hide = 0` / `Show = 5` / `OnlyIfOwned = 10`）。
        /// 原版 `DeckUtility__ValidateDeckCards.c:73-77` 也用它拦卡组（`!= Show` ⇒ 非法）——
        /// 消费点同样只有 <see cref="DeckRules.CannotAddToDeck"/>。`-1` 含义同上。</summary>
        public int ShowInCollectionOptions { get; }

        /// <summary>🔴 🆕 **2026-10-22（卡牌线 `T04`）：这张卡允不允许「立绘溢出卡框」**
        /// —— 原版 `RawCardScript.useOverDraw`（`Assembly-CSharp/RawCardScript.cs:19`，
        /// 字段偏移 **+0x58**，见下面的判据）。
        ///
        /// <para>🔴 **语义已闭合（一手 = 全量反编译，三处消费点逐句读过）**：原版那个值就是
        /// `CardImageController.ImageInFrameSize` 的开关（`Small = 0` / `Big = 1`）——
        ///   · `CardDisplayWindow__CardOverdrawHandle.c:14-33`：`useOverDraw == 0 || idx != 0`
        ///     ⇒ `SetImageOverDraw(Small)`；`useOverDraw != 0 &amp;&amp; idx == 0` ⇒ `Big`；
        ///   · `CardDisplayWindow__ShowCard.c:75-84`：开窗那张前台同理（`+0x58` 为 0 ⇒ 只 `Small`）；
        ///   · `CardDisplayWindow__ChangeCardPosition.c:75-79`：换位时**让位那张恒 `Small`**、
        ///     **接位那张**直接传 `*(char *)(它的 RawCardScript + 0x58) != '\0'`。
        ///   `Big` 那一档 = `CardImageController.ChangeState(1)`：立绘 ×`bigSizeMultiplier`、
        ///   挂 instanced material + `frameMask`（用立绘 alpha 给卡框挖洞）⇒ 角色压在框上。
        ///   ⚠️ `+0x58` 的偏移不是猜的：`SetRawCardData` 里 `+0x50` = `cardImageReference`、
        ///   `+0x60/0x68/0x70` = `cardName/refNameId/nameModifier`、`+0x78` = `manaCost`、
        ///   `+0x94` = `cardType`（`RawCardScript__IsUnit.c:1-12` 亲读）⇒ 夹在中间的 1 字节就是它。</para>
        ///
        /// <para>⚠️ **原版消费点只在【卡片详情窗】那一族**（上面三处全是 `CardDisplayWindow`）；
        /// 小卡档（手牌 / 卡池 / 收藏 / 卡组格）没有任何一处读它 —— 与本工程
        /// `CardView` 只在**大图档**建 `_artFront` 的现状自洽。</para>
        ///
        /// <para>🔴 **缺值口径 = `true`（允许）**，⛔ 不是 `false`：
        ///   · 数据列 `-1` = 真值快照里没有这张卡（`CardDto.useOverDraw` 的 doc）——
        ///     「没数据」不能静默变成「这张卡不溢出」（铁律 2 那条红线）；
        ///   · 缺列 / 旧卡表（`&lt; v9`）同理，且 `CardDatabase.Parse` 那条 `version &lt; 9` 守卫会出声；
        ///   · 构造函数的缺省也是 `true` ⇒ 全仓测试夹具 / `StarterCards` 行为一个字节不变。</para>
        /// <para>消费点：`CardPresentation/Core/CardView.cs` 的 `UseOverDraw` →
        /// `ArtFrontVisible`（三层门控的最内层，见那边的注释）。</para></summary>
        public bool UseOverDraw { get; }

        /// <summary>🔴 🆕 **2026-10-14（`A1775`）：原版 `RawCardScript.initiative` 的原样值**
        /// （`Initiative` 枚举：`Undefined = 0` / `Low = 10` / `Medium = 20` / `High = 30` /
        /// `VeryHigh = 40`，见 `Assembly-CSharp/Initiative.cs`）—— **谁先手**的判据。
        ///
        /// <para>数据源 = `数据/游戏数据/card_initiative.json`（原版真值，同 `allcards` 快照）
        /// → `工具/gen_card_initiative.py` → `工具/gen_cards_engine.py` 的 `initiative` 一列 →
        /// `CardDatabase.Parse`。**消费点只有一个** = <see cref="FirstSeatRules.ByInitiative"/>
        /// （⛔ 别在别处直接读它算先后手 —— 原版那条链还有 ③④⑤ 三级兜底）。</para>
        ///
        /// <para>⚠️ **`-1` = 真值里查不到这张卡**（快照 2025-07-30 比现池旧）—— ⛔ **别当成
        /// `0`(Undefined)**：判先后手时 `-1` **不比**（退回原版最后一步），拿默认值顶上去
        /// 会把「没数据」静默变成「有数据」。
        /// 🔴 **2026-10-23 现读（`新账-95` · 铁律 5 订正）**：原来这里写「955/1126 有值、另 171 张是 -1」
        /// —— **已过期**：当前池 **1,127/1,127 全有值、且全是 `20`(Medium)**（`-1` 已归零）。
        /// 数据侧那 2 张 `30` 的**教程专用督军**不在池里（见下一段）⇒ `ByInitiative` 的
        /// `>` / `<` 两个分支**今天一次都进不去**，「按先攻定先后手」这条机制**等价于没接**
        /// （口径没错，是数据事实 —— `资料/普查产出_1023c/引擎深审C_数据吻合.md` §四·7）。</para>
        ///
        /// <para>⚠️ 原版真值里只有**两张** ≠ 20（`Marneus Calgar (tutorial)` /
        /// `Uriel Ventris (tutorial)` = `30`），那是**教程装订的督军**、走的是原版
        /// `GetPlayerGoesFirst` 的**教程分支**（`TutorialStage.playerStarts`），**不是**比先攻值
        /// ⇒ 我们池子里这 56 位督军**全是 20**，比先攻值那一段**永远平局**（详见 `FirstSeatRules`）。</para></summary>
        public int Initiative { get; }

        // ==================================================================
        //  🆕 2026-10-21（引擎线 `T03·b` · 回合流程残余）：**开局加成三列**
        //  （原版 `RawCardScript` 上那三个 `initial*Modifier`，只有督军会写）
        // ==================================================================
        //  判据（全量反编译，逐句）：
        //   · **起手张数** —— `PlayerHand._AddCardsToMulligan_d__41__MoveNext.c:35-76`：
        //       `count = ScenarioVariables.startingHand(+0x1C) + 督军 initialHandModifier(+0x118)
        //                + （这一手不是玩家那侧 ? secondExtraCards(+0x20) : 0）`，
        //       第三个实参非 0 时**整个覆盖**（教程关卡的指定起手）。
        //       ⚠️ 那段代码把「负修正」拆成 `base += mod` 两支写、正修正拆成 `handMod = mod` 两支写，
        //          **两种情况下总数都是 `startingHand + mod`** —— 所以这里落成一个整数项即可。
        //   · **初始法力** —— `BattleManager__SetupInitialMana.c:20-46`：
        //       `ResetMana(模式基数(startingMana/Second) + 督军 initialManaModifier(+0x11C) + 教程关卡增量,
        //                  initialPlasma(+0x124), initialPsychic(+0x120), initialSpiritStone(+0x128))`。
        //       ⚠️ `initialPlasma/initialPsychic` **不建模** —— 原版那两个货币在这个 build 是死功能
        //          （`UsesPsychicEnergy()` 恒 false、`ProcessManaBuff` 不读那两个 flag，
        //          判据 → `普查产出_1020/W58_回合流程_三处未定判据.md` §二），
        //          1351 张也全 0 ⇒ 建模没有可观察语义。
        //   · **初始灵魂石** —— 同一个 `ResetMana` 的第 4 个实参（`+0x128`）。灵魂石是**活的**货币
        //      （`ManaType.SpiritStone = 5`），所以这一列**要**建模。
        //
        //  🔴 **今天这三个值在 1351 张里全是 0**（2026-10-21 现读 `cards_raw.json` 的 `full_raw`）
        //     ⇒ **休眠机制**；照铁律 11 建完（卡池数值只决定先后，不决定做不做）。
        //     ⚠️ 生成器**只在非 0 时才落列** ⇒ 卡表字节不变（`--check` 仍一致），别以为「没落列 = 没做」。
        //  ⚠️ 缺列/缺值口径 = **0**（`initial*Modifier` 的 0 是**合法取值**「不加不减」，
        //     与 `inventoryOptions` / `initiative` 那两列的 `-1` 哨兵不同口径 —— ⛔ 别混用）。

        /// <summary>原版 `RawCardScript.initialHandModifier // +0x118`：**起手张数的修正**
        /// （负值 = 少摸）。消费点**只有一处** = `RuleCore.NewBattle`（⛔ 别在别处再算一遍起手张数）。</summary>
        public int InitialHandModifier { get; }

        /// <summary>原版 `RawCardScript.initialManaModifier // +0x11C`：**初始法力上限的修正**。
        /// 我们这边能量是**每回合重算**的 ⇒ 落成 `MaxEnergy` 的一个**常量加项**
        /// （与原版「`totalMana` 一次性抬高、之后逐回合累加」等价 —— 见 `RuleCore.BeginTurn` 的注释）。
        /// 消费点**只有一处** = `RuleCore.BeginTurn` 那句 `MaxEnergy` 式子。</summary>
        public int InitialManaModifier { get; }

        /// <summary>原版 `RawCardScript.initialSpiritStoneModifier // +0x128`：**开局灵魂石**。
        /// 消费点**只有一处** = `RuleCore.NewBattle`（开局一次性加进 `PlayerState.SpiritStones`）。</summary>
        public int InitialSpiritStoneModifier { get; }

        // ==================================================================
        //  🆕 2026-10-21（引擎线 `T03·b`）：**`skipCardDraw` 手牌效果的数据生产者**
        // ==================================================================
        /// <summary>
        /// 原版 `HandEffect` 里 `cardEffect.buffType == BuffType.skipCardDraw(7)` 的那一族
        /// —— **「本回合不抽牌」**（`dump.cs:45441`）。
        ///
        /// 链路（全量反编译，逐句）：
        ///   · **谁写** = `AbilityLogic__PlayAbility.c:1377-1414`：`abilityLogic` 的逻辑类型 = `0x32`(50)
        ///     时，把 `AbilityLogic.handBuff(+0x60)` 复制一份（`HandEffect.GetNewInstanceOfThisEffect`）、
        ///     盖上 `isPlayer` 与 `+0xA8 = 1`，然后 `BattleManager__AddHandEffect(...)`（动作 `0x19`）。
        ///   · **落到哪** = `PlayerHand__AddHandEffect.c:88-139`：**两处**——① 这份记录进
        ///     `PlayerHand.activeEffects(+0x48)`（= 我们的 `PlayerState.HandEffectRecords`）；
        ///     ② 同时按 `HandEffect.targetCriteria` 逐张贴到**手牌里符合条件的那几张**上。
        ///   · **谁读** = `PlayerHand__CanDrawTurnStartCard.c:56-99`：扫 `+0x48` 找
        ///     `cardEffect.buffType == 7` 的**最后一条** ⇒ 不抽牌；`HandEffect.limitedUses(+0x28)`
        ///     真则 `numberOfUses(+0x2C)--`，扣到 <1 `PlayerHand.RemoveHandEffectAt` 整条摘。
        ///
        /// 🔴 **今天 1,351 张卡里 `handBuff` 的 `buffType` 取值只有 0 / 2 / 3**（现读），
        ///    **没有一张是 7** ⇒ **休眠机制**（照铁律 11 建完）。
        /// ⚠️ 数据形状 = `[{"keyword": …, "uses": …, "limited": …}]`：
        ///    原版的 `trigger`（`AbilityTrigger` 数值）在生成器里翻成**引擎触发关键词**，
        ///    对不上的**不落并出声**（⛔ 不编造键名）。消费点 =
        ///    `RuleCore.FireTriggerDeferred`（触发正文结算前挂这条效果）。
        /// ⚠️ 与 <see cref="TriggerOps"/> 是**两条独立的数据流**：一条给「正文 op」、
        ///    一条给「手牌效果」。同一次触发可以两条都有（原版就是两条 ability）。
        /// </summary>
        public IReadOnlyList<SkipDrawSpec> SkipDraws { get { return _skipDraws; } }

        /// <summary>**一次 `skipCardDraw` 手牌效果**（原版 `HandEffect` 上那三格的可观察部分）。</summary>
        public sealed class SkipDrawSpec
        {
            /// <summary>引擎触发关键词（`KeywordTable.*`）—— 这条效果跟着**哪一次触发**挂上去。</summary>
            public string Keyword;
            /// <summary>原版 `HandEffect.numberOfUses // +0x2C`：能顶掉几次回合开始抽牌。</summary>
            public int Uses = 1;
            /// <summary>原版 `HandEffect.limitedUses // +0x28`：`false` = **不限次**（永远不摘）。</summary>
            public bool Limited = true;
            /// <summary>原文（日志用）。</summary>
            public string Source;
        }

        readonly List<SkipDrawSpec> _skipDraws = new List<SkipDrawSpec>();

        /// <summary>这一次触发（<paramref name="keyword"/>）有没有挂 `skipCardDraw` 的规格；
        /// 没有返回 `null`。⚠️ 同一次触发多条时取**第一条**（原版 `RemoveHandEffectAt` 只看最后一条
        /// 命中的**记录**；一条触发对应一条 ability，今天 0 张卡，未见过多条的实例）。</summary>
        public SkipDrawSpec SkipDrawFor(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return null;
            for (int i = 0; i < _skipDraws.Count; i++)
                if (_skipDraws[i] != null && _skipDraws[i].Keyword == keyword) return _skipDraws[i];
            return null;
        }

        /// <summary>
        /// 🆕 **2026-10-15（接线批）**：卡池 v9 的 **`armour` 数值列**原值（`>0` = 卡底那枚银盾里的数字，
        /// `0` = 没有银盾）。
        ///
        /// 🔴 **它不是结算读的那个值，是「列怎么写的」那一个** —— 结算读
        /// <see cref="KwValue"/>`(KeywordTable.Armour)`（= `_keywords` 那一格，构造里已按
        /// 「列优先、旧口径兜底」定下来）。本属性留着只为**对账/自检**：
        /// 自检里那条断言就是拿它与 <see cref="ArmourFromKeywords"/> 逐张比，看两套口径有没有分叉。
        ///
        /// ⚠️ **`0` 是合法值**（卡底没银盾），不是「缺值」—— 与 `inventoryOptions`/`initiative`
        /// 那两列的 `-1` 哨兵**口径不同**，别混用（列本身的 doc → `CardDto.armour`）。
        /// ⚠️ 旧卡表（`version &lt; 9`）读出来**一律是 `0`**（那一列不存在）——
        /// `CardDatabase.Parse` 对 `< 9` 会 `LogWarning`，别把「这一列不存在」静默当成「没有护甲」。
        /// </summary>
        public int ArmourFromPool { get; }

        // ==================================================================
        //  🆕 2026-10-19（引擎线波 2b · `A1959` 数据管线 ＋ `A1960`）：
        //  **原版 `RawCardScript.choicesDefinition`（`TargetCriteria` @0x2A0）** 三列
        // ==================================================================
        //
        // 🔴 **判据**（全量反编译，逐条）：
        //   · `dump.cs:23341` —— `public TargetCriteria choicesDefinition; // 0x2A0`（`RawCardScript`）；
        //   · `BattleManager__GetChoiceFullPool.c:36-49` —— 选牌的候选池：
        //     `if (targetsAffected == 0xb4 /*180 = TargetsAffected.choiceResolution*/)`
        //     ⇒ 用 `filterSpecificCards`（@0x70 的 `List<RawCardScript>`）；
        //     **为空时回落 `BattleManager+0x308`**（那是 `pooledAbilityData`，我们**没有**那一格）。
        //     `maxTargets`（@0x40）在 `GetChoiceOptions.c:40-45` 里被夹到候选张数 —— 面板**摆几张**。
        //   · `TargetsAffected` 枚举 → `dump.cs:20777`（`choiceResolution = 180`）。
        //
        // 🔴 **数据口径**（`工具/gen_cards_engine.py` 的 `choices*` 三列，v10）：
        //   · `ChoicesTargetsAffected` ← `targetsAffected`；`-1` = 真值里没有这张卡（⛔ 别当 0）。
        //   · `ChoicesMaxTargets`      ← `maxTargets`；`-1` = 缺值、`0` = 合法（不摆）。
        //   · `ChoicesSpecificCardIds` ← `filterSpecificCards`（PPtr → `path_id` → `uniqueId`）。
        //     ⚠️ 解出来的 id **未必在我们卡池里**（实测：`Adaptive Strategy` 指向 `_normal`/`_oath`
        //     两张变体卡 SO）⇒ 消费侧要**如实跳过错过的**，⛔ 别在这里过滤（那样看不出原版给了什么）。
        //
        // 🔴 **消费者只有一处**：`EffectText.Parse(…, card)` 在「本卡确实要发 `choosecard` 且正文
        // 没有 choose 子句」时插一条 `choosecard`（`EffectOp.ChooseSpecificIds`）＋
        // `EffectResolver.ChooseCardCandidates` 的 `specific` 候选域。
        // ⚠️ **今天只给「要授予一份未指定 Dark Pact」的卡注入**（`A1960` 的黑暗契约族）——
        // 其余 `targetsAffected=180` 卡要么正文自己已有 choose、要么选项指向池外变体卡、
        // 要么下游动作还没接「消费选中那张」⇒ 注入一个**选了也不生效**的面板是本工程红线
        // （假装有作用）。逐张范围与理由见 `资料/普查产出_1018/W_引擎线_波2b.md` §二/§六。
        /// <summary>原版 `choicesDefinition.targetsAffected` 原值（`TargetsAffected` 枚举；
        /// **`180` = `choiceResolution`**）。`-1` = 真值快照里没有这张卡 —— ⛔ 别当成 `0`（`any`）。</summary>
        public int ChoicesTargetsAffected { get; }

        /// <summary>原版 `choicesDefinition.maxTargets`（面板**摆几张**）。`-1` = 缺值；`0` = 合法（不摆）。
        /// ⚠️ 消费侧读的是 `EffectOp.ChooseShowLimit` 那条路（表现层），引擎结算不读它。</summary>
        public int ChoicesMaxTargets { get; }

        /// <summary>原版 `choicesDefinition.filterSpecificCards` 解出来的卡 id 表（顺序照原版）。
        /// 空表 = 原版那一格空（回落 `BattleManager+0x308`，我们**没有** ⇒ 不猜）。</summary>
        public IReadOnlyList<string> ChoicesSpecificCardIds { get { return _choicesSpecificCardIds; } }
        readonly List<string> _choicesSpecificCardIds = new List<string>();

        /// <summary>
        /// 🆕 **一条候选动画的时间规格**（2026-10-19 第五十五会话 · `E12` · 战斗线 B3/B4 的接口）。
        ///
        /// <para>**判据 = 原版 `CardAnim` SO**（`CardAnim.animInfo`，类定义 `dump.cs:20403-20411`）：
        /// `cardAbilities[].abilityLogic[].cardAnimations[]` 的每一项都是一件 `CardAnim` 资产，
        /// 时间全在它的 `AnimInfo` 里。字段逐条对：
        /// `Delay` ← `vfxDelayTime` · `StartDelay` ← `startDelay` · `TimeAtStartPos` ← `timeAtStartPos` ·
        /// `TimeMoving` ← `timeMoving` · `TimeAtEndPos` ← `timeAtEndPos`。</para>
        ///
        /// <para>`Duration` = `AnimInfo.GetAnimDuration()` **逐字**（`AnimInfo__GetAnimDuration.c:3-6`）
        /// = `TimeMoving + TimeAtStartPos + TimeAtEndPos + Delay`（⚠️ **`StartDelay` 不在内**）。
        /// `Offset` = **同一 `(卡, 原版 trigger)` 组内**、这条候选的起点 ——
        /// = 前面各候选的 `Duration` 之和。依据：原版把每条候选压成一条 `playAnim` 动作、
        /// 队列一次只弹一条、每条等完 `GetAnimDuration` 才结束（判据见
        /// `工具/gen_cards_engine.py` 的 `ANIM_GUID_MAP_TSV` 上面那段）。</para>
        ///
        /// <para>⚠️ **`TimeAtStartPos` 不是「候选之间的间隔」** —— 它是「VFX 在起点停留多久」。
        /// 战斗线 B4 报告里说的「逐候选 `t`（`timeAtStartPos`）」应按本类的
        /// <see cref="Offset"/> 用（数据侧已按原版时长算好）；两者都在这里，⛔ 别自己发明固定间隔。</para>
        /// </summary>
        public sealed class CardAnimTime
        {
            /// <summary>`CardAnim` 资产名（= 运行时 `card_vfx_by_card.json` 的 `es[].a`，**精确 join 键**）。
            /// 空串 = 生成器那边没解出（本轮 0 条）。</summary>
            public string Anim;
            /// <summary>候选的 prefab 名（= `es[].n`；`a` 为空的那几条靠它 join）。
            /// 空串 = 这件 `CardAnim` 没有 VFX（**纯计时占位**，原版合法，不是解错）。</summary>
            public string Prefab;
            /// <summary>原版 `CardAbility.trigger` 数值（`AbilityTrigger` 枚举）。
            /// `-1` = `activeAbility` 那一路（不走 `CardAbility`）。</summary>
            public int Trigger;
            /// <summary>同上枚举名（`AbilityTrigger.cs`；读不到桩时为空串）。</summary>
            public string TriggerName;
            /// <summary>该 `CardAbility` 的 `randomAbilityChoice`（1 = 原版只随机抽**一组**播）。
            /// 现读全池只有 `GOF12 Spanner` 为真（V2 报告 §3·1）。</summary>
            public bool RandomChoice;
            /// <summary>原版字段路径的**索引三元组**（审计用；`i.j.k` =
            /// `cardAbilities[i].abilityLogic[j].cardAnimations[k]`，`-.j.k` = `activeAbility.…`）。
            /// ⚠️ 同一条 `CardAnim` 可以在一张卡里出现多次（现读 59 行同名重复）⇒ `Anim` 名**不唯一**，
            /// 要逐条对账时用这一格 + 顺序，⛔ 别去重（原版各播一次）。</summary>
            public string Order;

            public float Delay;
            public float StartDelay;
            public float TimeAtStartPos;
            public float TimeMoving;
            public float TimeAtEndPos;
            /// <summary>= `AnimInfo.GetAnimDuration()`（见类 doc）。</summary>
            public float Duration;
            /// <summary>组内起点偏移（= 前面各候选的 `Duration` 之和；见类 doc）。</summary>
            public float Offset;
        }

        /// <summary>
        /// 🆕 **逐候选动画时间**（顺序 = 原版 `abilityLogic` 索引顺序 = `card_vfx_by_card.json`
        /// 的 `es` 数组顺序）。空表 = 这张卡没有原版 `cardAnimations`（或真值快照里没有它）。
        /// ⚠️ **本列只落数据**：消费端（表现层 `Core/VfxMap.cs`）怎么用见 `资料/普查产出_1019/E12_报告.md`。
        /// </summary>
        public IReadOnlyList<CardAnimTime> AnimTimes { get { return _animTimes; } }
        readonly List<CardAnimTime> _animTimes = new List<CardAnimTime>();

        /// <summary>
        /// 🆕 **2026-10-19（战斗线 `T21` · 引擎事件缺口）**：这张卡的逐候选动画里，有没有一行标到
        /// **某个原版 trigger 名**（`CardAnimTime.TriggerName`，取值 = `AbilityTrigger` 枚举名，
        /// 大小写不敏感）。
        ///
        /// <para>**它是「这一拍该不该发 `EvtKind.Trigger`」的唯一闸门**（`EffectResolver` 的三族
        /// —— `FollowUpResolution` / 监听者 / 回合起止 —— 共用）。没有对应动画行 = 表现层本来
        /// 就没有东西可播，发了只会多印一行战斗日志（还可能掉进 `trigger` 粗桶乱播）。</para>
        ///
        /// <para>⚠️ **它只回答「有没有」**，不管那张卡这一刻该不该触发（那是结算层的判据）。
        /// 数据来源见 <see cref="AnimTimes"/> 的 doc。</para>
        /// </summary>
        public bool HasAnimTrigger(string triggerName)
        {
            if (string.IsNullOrEmpty(triggerName)) return false;
            for (int i = 0; i < _animTimes.Count; i++)
            {
                var t = _animTimes[i];
                if (t != null && !string.IsNullOrEmpty(t.TriggerName)
                    && string.Equals(t.TriggerName, triggerName, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        // ==================================================================
        //  🆕 2026-10-20（第五十七会话 `FACTION-DOUBLE605`）：
        //  **「同一张卡有多条 605 能力」的判别**（SOR56 / SOR23 / SOR67）
        //
        //  原版判据（`d:/2/tools/decomp_full/`）：
        //    · `RawCardScript__TriggerAbilities.c:59-88,207-265` —— 它**逐条**遍历 `cardAbilities`，
        //      对每一条调 `CardAbility__CanTriggerAbility`，通过就 `TriggerAbility/PlayAbility`
        //      **那一条**（每条各播自己的 `abilityLogic[j].cardAnimations[k]`）；
        //    · 605 的门槛在 `CardAbility__CanTriggerAbility.c:114-126`：
        //      `GetCurrentFaith(...) >= ability.triggerValue`（`param_1 + 0x20`）。
        //    ⇒ **两条 605 能力各自独立判定、各自演一次** —— 我们原来只发一条 `EvtKind.Trigger`
        //      把这张卡全部 `UseFaith` 行一起播掉，门槛只够一条时也会把另一条的演出带出来。
        //
        //  我们这边的数据面对应关系（逐项现读 `cards_engine.json` 核过，3 张全部吻合）：
        //    · 「几组信仰能力」= `FaithOps` 里每条**付费组首**（`Cost > 0 && !CostShared`）
        //      —— 门槛就是正文里那个 `N ☀:` 的 N；
        //    · 「每组的动画行」= `AnimTimes` 里 `Trigger = 605`（`tn = UseFaith`）的行，
        //      它们的 `Order` 第一段就是 `cardAbilities[i]` 的下标（`i.j.k`）。
        //  两边的**条数相等**时按「门槛升序 ↔ 能力下标升序」一一配对（原版卡面/能力数组
        //  就是按门槛升序排的：3 张卡的 SO `triggerValue` 现读 2/4、2/4、4/7 全部升序）。
        //  ⚠️ 任何一条对不上（条数不等 / 门槛不是严格升序 / `Order` 解不出）⇒ **不配**，
        //     调用方退回「一条事件播全部 `UseFaith` 行」的老行为并出声 —— **不猜**。
        // ==================================================================

        /// <summary>🆕 这张卡有几组**信仰能力**（正文每条 `N ☀:` / `N [faith]:` 付费前缀 = 原版一条
        /// `trigger = 605` 的 `CardAbility`）。判据与数据面的对应关系见上面那段注释。
        /// <para>⚠️ 只数**付费组首**（`Cost &gt; 0 &amp;&amp; !CostShared`，`EffectOp.CostShared` 的 doc）；
        /// 同门槛出现两次只算一组（原版不会出现，防御）。</para></summary>
        public int FaithAbilityGroupCount
        {
            get
            {
                int n = 0;
                int last = int.MinValue;
                for (int i = 0; i < _faithOps.Count; i++)
                {
                    var op = _faithOps[i];
                    if (op == null || op.Cost <= 0 || op.CostShared) continue;
                    if (op.Cost == last) continue;
                    last = op.Cost;
                    n++;
                }
                return n;
            }
        }

        /// <summary>🆕 **信仰门槛 → 原版 `cardAbilities[i]` 下标**（0 基）。
        ///
        /// <para>只在这张卡**有多组信仰能力**（<see cref="FaithAbilityGroupCount"/> &gt;= 2）时给答案；
        /// 单组 / 两边对不上 / 门槛不在表里 ⇒ `false`（调用方走老行为）。</para>
        /// <para>两边条数相等是**必要条件**：它保证「每条 605 能力都有自己的动画行」，
        /// 这时才谈得上按能力筛行。⚠️ 条数不等时**不猜**（宁可整张卡还按老行为播）。</para></summary>
        public bool TryGetFaithAbilityIndex(int threshold, out int abilityIndex)
        {
            abilityIndex = -1;
            var thresholds = new List<int>();
            for (int i = 0; i < _faithOps.Count; i++)
            {
                var op = _faithOps[i];
                if (op == null || op.Cost <= 0 || op.CostShared) continue;
                if (!thresholds.Contains(op.Cost)) thresholds.Add(op.Cost);
            }
            if (thresholds.Count < 2) return false;
            // 门槛必须是**严格升序**（配对按「第 k 低门槛 ↔ 第 k 小能力下标」；乱序就不猜）
            for (int i = 1; i < thresholds.Count; i++)
                if (thresholds[i] <= thresholds[i - 1]) return false;

            var indices = new List<int>();
            for (int i = 0; i < _animTimes.Count; i++)
            {
                var t = _animTimes[i];
                if (t == null) continue;
                bool isFaith = t.Trigger == 605
                            || (t.TriggerName != null && string.Equals(t.TriggerName, "UseFaith",
                                                                     System.StringComparison.OrdinalIgnoreCase));
                if (!isFaith) continue;
                int idx;
                if (!TryParseAbilityIndexOfOrder(t.Order, out idx)) continue;
                if (idx < 0 || indices.Contains(idx)) continue;
                indices.Add(idx);
            }
            if (indices.Count != thresholds.Count) return false;
            indices.Sort();

            int k = thresholds.IndexOf(threshold);
            if (k < 0) return false;
            abilityIndex = indices[k];
            return true;
        }

        /// <summary>🆕 `CardAnimTime.Order`（= 原版 `cardAbilities[i].abilityLogic[j].cardAnimations[k]`
        /// 的索引三元组，见 <see cref="CardAnimTime.Order"/>）的**第一段** = `cardAbilities` 下标。
        /// `-.j.k`（`activeAbility`）或空 / 坏串 ⇒ `false`。</summary>
        public static bool TryParseAbilityIndexOfOrder(string order, out int abilityIndex)
        {
            abilityIndex = -1;
            if (string.IsNullOrEmpty(order)) return false;
            int dot = order.IndexOf('.');
            string first = dot >= 0 ? order.Substring(0, dot) : order;
            return int.TryParse(first, System.Globalization.NumberStyles.None,
                                System.Globalization.CultureInfo.InvariantCulture, out abilityIndex);
        }

        /// <summary>
        /// 这张卡**是否带一个「按 `filterSpecificCards` 选牌」的定义**（`A1960` 的注入闸之一）。
        /// 🔴 **三个条件全中才算**：`targetsAffected == 180`（`choiceResolution`）· `maxTargets &gt; 0` ·
        /// `filterSpecificCards` 至少有一项。⚠️ **它不是「该不该开面板」的最终判据** ——
        /// 最终判据在 `EffectText.InjectChoicesDefinitionOp`（还要求正文没有 choose 子句、
        /// 且这张卡的效果**真的会消费**选中那张）。本属性只回答「数据在不在」。
        /// </summary>
        public bool HasSpecificCardChoice
        {
            get
            {
                return ChoicesTargetsAffected == 180 && ChoicesMaxTargets > 0
                       && _choicesSpecificCardIds.Count > 0;
            }
        }

        /// <summary>
        /// 🆕 **2026-10-15（接线批）**：**旧口径**算出来的护甲值 —— `keywords` 里那条 `Armour N`
        /// 字符串经 `KeywordTable.Parse` 抠出来的数（裸 `Armour` 按「存在即真」取 1）。
        ///
        /// 它**只在对账时读**（自检那条断言 + `CardDatabase.Parse` 装载时的出声）。
        /// ⛔ **别拿它当结算判据** —— 结算那一份是 <see cref="KwValue"/>`(KeywordTable.Armour)`，
        /// 两份值只在「列与旧口径都 > 0 且相等」时才必然相同（现读全池 1127 张：**80 张相同 ·
        /// 1 张只有旧口径有（`DA66`）· 0 张只有列有 · 0 张值不等**）。
        /// </summary>
        public int ArmourFromKeywords { get; }

        /// <summary>
        /// 费用（能量）。**这是印在卡上的基准值** —— 真正要付多少要看降费/加费那几族
        /// （`CardDef.CostWhens` / `CostIfControls` / `ctx.CostMods`），判据只有 `RuleCore.CostOf` 一处。
        /// ⚠️ 别在别处直接读它算「打得起吗」。
        /// </summary>
        public int Cost { get; }
        /// <summary>
        /// **近战**攻击力（卡面左圆红剑）。⚠️ 近战与远程是**两套独立数值**、不共用一格
        /// （远程在 <see cref="RangedAttack"/>）—— 卡面上那个「一个攻击值」的直觉在这里不成立。
        /// 「这一次算近战还是远程」的**兼容判据只此一处**（`SimpleAI.UseRanged`，表现侧
        /// `BattleDriver.UseRanged` 是同一份规则的转发）—— ⛔ 别在别处另写一份。
        /// </summary>
        public int Attack { get; }
        /// <summary>
        /// 生命（卡面最右绿框）。⚠️ **它与护甲不是一回事** —— 护甲是关键词 `armour`
        /// （见 `KeywordTable.Armour`，按数值减伤），卡面右起第二个银盾画的是**护甲**不是生命。
        /// </summary>
        public int Health { get; }
        /// <summary>卡面左下紫圆（子弹图标）。注意：JSON 里的 `armor` 字段经核实实为远程攻击，已迁移到这个名字下</summary>
        public int RangedAttack { get; }

        readonly Dictionary<string, int> _keywords;
        readonly HashSet<string> _numericKeywords = new HashSet<string>();
        readonly Dictionary<string, EffectSpec> _effects = new Dictionary<string, EffectSpec>();
        readonly List<string> _unparsed = new List<string>();

        /// <summary>主动技能（`Ability:` 那一条）。没有就是 null</summary>
        public EffectSpec Ability { get; private set; }

        public CardDef(string id, string name, string type, string desc, string rarity, string faction,
                       int cost, int attack, int health, int rangedAttack,
                       IEnumerable<string> keywords = null,
                       string nameZh = null, string descZh = null, bool fromOriginalPool = false,
                       string subtype = null, string goesSecondId = null,
                       int inventoryOptions = -1, int showInCollectionOptions = -1,
                       int initiative = -1,
                       int armour = 0,
                       int choicesTargetsAffected = -1, int choicesMaxTargets = -1,
                       IEnumerable<string> choicesSpecificCardIds = null,
                       IEnumerable<CardAnimTime> animTimes = null,
                       IEnumerable<KeyValuePair<string, int>> triggerPriority = null,
                       int initialHandModifier = 0, int initialManaModifier = 0,
                       int initialSpiritStoneModifier = 0,
                       IEnumerable<SkipDrawSpec> skipDraws = null,
                       // 🆕 2026-10-22（引擎线 `W63` · `T03·c/d`）：原版 `CardAbility.abilityContext`
                       //   （v14 的 `abilityContext` 列）。⚠️ **追加在参数表末尾** —— 前面全是可选形参，
                       //   而全仓有多处**位置传参**的老调用点（测试夹具 / `StarterCards` / `BattleScene`）
                       //   ⇒ 插在中间会把它们静默错位。
                       IEnumerable<AbilityContextSpec> abilityContext = null,
                       // 「这一列**来自 v14 卡表**」的正面信号（只有 `CardDatabase.Parse` 知道；
                       //   缺省 `false` = 未知来源）。⚠️ 它**不参与**上面两个访问器的判定
                       //   （查不到一律 `-1`）—— 只是给自检/探针一个「表够不够新」的判据。
                       bool abilityContextsVersioned = false,
                       // 🆕 2026-10-22（卡牌线 `T04`）：原版 `RawCardScript.useOverDraw`（v9 起那一列）。
                       //   同样**追加在参数表末尾**（理由同上一条：全仓有位置传参的老调用点）。
                       //   🔴 **缺省 `1`（允许溢出）**，⛔ 不是 `0` —— 见 `UseOverDraw` 属性的 doc：
                       //     「没数据」不许静默变成「这张卡不溢出」；同时保证所有老调用点行为不变。
                       int useOverDraw = 1,
                       // 🆕 2026-10-22（引擎线 `W64` · 战斗审计 `B-16`）：原版**结构化条件**
                       //   `TargetCriteria.conditionsFilter`（v15 的 `unitConditions` 列）。
                       //   语义 / 位置编码 / `-1` 契约 → <see cref="ConditionOf"/> 那一节的长注释。
                       //   ⚠️ **追加在参数表末尾**（理由同上：全仓有多处位置传参的老调用点）。
                       IEnumerable<ConditionSpec> abilityConditions = null,
                       // 「这一列**来自 v15 卡表**」的正面信号（只有 `CardDatabase.Parse` 知道；
                       //   缺省 `false` = 未知来源）。🔴 它只在**这一格没有行**时参与判定 ——
                       //   有行以数据为准；没行 + 本标志 = 「没有条件」，没行 + 无本标志 = 「未知」。
                       bool conditionsVersioned = false,
                       // 🆕 v16（2026-10-22 · 引擎线 `W64` · `B-16` 缺口）：`unitConditions` 的
                       //   `count` 行**带不带被数集合**（`countSet`）。只有 `CardDatabase.Parse` 知道
                       //   （按表 `version >= 16`）；缺省 `false` = 未知来源。
                       //   🔴 它**不参与** `ConditionOf` / `TryGetCondition` 的判定 —— 那些看 `countSet`
                       //   本身在不在（<see cref="ConditionSpec.CountSet"/> 非 null）。本标志只给
                       //   自检/探针一个「表够不够新」的判据，⛔ 别拿它当「被数集合是默认值」。
                       bool conditionsCountSetVersioned = false,
                       // 🆕 v17（2026-10-23 · 引擎线 · `B-16` 残余）：`cardAbilities[].trigger` 的
                       //   **全量集合**（`cards_engine.json` 的 `abilityTriggers` 列）。
                       //   判据 = 原版 `RawCardScript.HasAbilityType(raw, trigger)` →
                       //   `RawCardScript__HasAbilityType.c:16-38`（遍历 `cardAbilities`、只看 `trigger`）。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       IEnumerable<int> abilityTriggers = null,
                       // 「这一列**来自 v17 卡表**」的正面信号（只有 `CardDatabase.Parse` 知道）。
                       // 🔴 它只在**这一列缺席**时参与判定 —— 缺席 + 旧表 = **未知(-1)**，
                       //   缺席 + 新表 = 这一列没落（数据坏了，入口已出声）也按未知处置。
                       bool abilityTriggersVersioned = false,
                       // 🆕 v17（2026-10-23 · 引擎线 · 战斗审计 `B-17`）：**逐 ability / 逐 logic 的
                       //   `targetsAffected`**（`cards_engine.json` 的 `abilityTargets` 列）。
                       //   判据 = `AbilityLogic__GetTargets.c` 的 `+0x10` 分发。
                       //   消费端 = `EffectText.AssignAbilityTargets` → `EffectOp.SubjectTargetsAffected`
                       //   → `EffectResolver` 的「无施放者、也没点目标」那一支。
                       //   ⚠️ **下标即语义**（`[i]` = `cardAbilities[i]`）⇒ 空/缺**不许压缩**。
                       IEnumerable<AbilityTargetSpec> abilityTargets = null,
                       // 🔴🆕 v18（2026-10-23 · 引擎线 `P1·①`）：**原版 `AbilityTrigger` 名 → priority**
                       //   （`cards_engine.json` 的 `abilityTriggerPriority` 列，**只落 != 1 的**）。
                       //   与 `triggerPriority`（键 = 引擎关键词）互补、⛔ 不重叠 —— 见
                       //   <see cref="AbilityTriggerPriority"/> 那一节的注释。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       IEnumerable<AbilityTriggerPrioritySpec> abilityTriggerPriority = null,
                       // 「这一列**来自 v18 卡表**」的正面信号（只有 `CardDatabase.Parse` 知道）。
                       bool abilityTriggerPrioritiesVersioned = false,
                       // 🆕 v19（2026-10-23 · 引擎线 `新账-97` ③/⑤）：原版 `RawCardScript.spellType`
                       // 🔶 自己设计（非原版）：我们自设那 26 张卡的 `spellType = -1`（= 未知，⛔ 不是 Normal(0)） · 那 26 张不在原版快照里 ⇒ 原版 `RawCardScript.spellType` 取不到（原版判据拿不到） · 原始拍板人未记（`工具/selfdesign_census.py` 自动打标时的占位）· 补标人：执行代理 `B121_WC`，2026-11-03（只补标记，⛔ 未改语义）｜原注：（`SpellType` 枚举）。`-1` = 未知（快照里没这张卡）—— ⛔ 别当成 Normal(0)。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       int spellType = -1,
                       // 🔴🆕 2026-10-23（引擎线 `新账-95` #2）：原版 `RawCardScript.targeted`（`+0x268`）
                       //   —— 「这张卡打出时**要在棋盘上点一个目标**」。判据/消费点 → <see cref="Targeted"/>。
                       //   `-1` = 未知（旧表/没这一格）—— ⛔ 别当成 `false`。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       int targeted = -1,
                       // 🆕 v20（2026-10-24 · 引擎线 `A12`）：**逐 `abilityLogic` 的 `furtherMultiplier`**
                       //   （`cards_engine.json` 的 `abilityMultipliers` 列；原版 `AbilityLogic.furtherMultiplier`）。
                       //   ⚠️ 形状 = 与 `abilityTargets` **逐条对齐的同一批** `AbilityTargetSpec`
                       //   （`FurtherMultiplier` 那一格），这里只收**这一格**、按 `[i]` 并进 `_abilityTargets`
                       //   （下标即语义，⛔ 不压缩）。判据 / 消费端 → <see cref="AbilityTargetSpec.FurtherMultiplier"/>。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       IEnumerable<int[]> abilityMultipliers = null,
                       // 「这一列**来自 v20 卡表**」的正面信号（只有 `CardDatabase.Parse` 知道）。
                       bool abilityMultipliersVersioned = false,
                       // 🆕 v21（2026-10-24 · 引擎线 `A20` · 第三批 ①/②）：主动能力闸六列。
                       //   语义 / 判据 / `-1` 契约 → 上面那一段 property 的 doc（⛔ 别在这里抄第二份）。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       int hasActiveAbility = GateUnknown,
                       int activeNeedsLoading = GateUnknown,
                       int alternativeNeedsLoading = GateUnknown,
                       int hasAlternativeAbility = GateUnknown,
                       int quest = GateUnknown,
                       int questTimes = GateUnknown,
                       BoardGateSpec normalAbilityBoardCriteria = null,
                       // 🆕 v23（2026-10-24 · 引擎线 `G12`）：**主动能力整条链**（`cards_engine.json` 的
                       //   `activeAbilityLogic` 列）—— 原版 `activeAbility` / `alternativeAbility` 两个对象里
                       //   `activeAbilityLogic[]` **逐行**的 `targetsAffected` / `furtherMultiplier`。
                       //   语义 / 形状 / 闸门 → <see cref="ActiveAbilityLogicSpec"/> 与
                       //   <see cref="ApplyActiveAbilityLogic"/>（⛔ 别在这里抄第二份）。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       //   🔴 **`null` ≠ `[]`**：`null` = 这一列**没落**（旧表 / 调用方没给 ⇒ 未知）；
                       //     `[]` = **明确没有主动能力行**。再叠一层 <see cref="ActiveAbilityLogicVersioned"/>。
                       IEnumerable<ActiveAbilityLogicSpec> activeAbilityLogic = null,
                       // 「这一列**来自 v23 卡表**」的正面信号（只有 `CardDatabase.Parse` 知道）。
                       bool activeAbilityLogicVersioned = false,
                       // 🆕 v25（2026-10-24 · 执行代理 `W2` · `A2` Q7 / `C5` Q4）：**logic 级
                       //   `targetCriteria` 的其余 36 格**（两条支）。
                       //   语义 / join 规则 / `lg = -1` 为什么不在这里 → 上面 v25 那一段 property 的 doc
                       //   （⛔ 别在这里抄第二份）。⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       IEnumerable<TargetCriteriaRowSpec> abilityTargetCriteria = null,
                       // 「这一列**来自 v25 卡表**」的正面信号（只有 `CardDatabase.Parse` 知道）。
                       bool abilityTargetCriteriaVersioned = false,
                       IEnumerable<TargetCriteriaRowSpec> activeAbilityTargetCriteria = null,
                       bool activeAbilityTargetCriteriaVersioned = false,
                       // 🆕 v26（2026-10-25 · 执行代理 `E2` · `A3-2`）：**ability 级 `targetCriteria`
                       //   的其余 36 格**（原版 `CardAbility.targetCriteria` `+0x30`；
                       //   消费点 `CardAbility__CanTriggerAbility.c:131-135`）。
                       //   ⚠️ 与上面 v25 那两列**不是一层**：那两列是 `AbilityLogic.targetCriteria`（`lg >= 0`），
                       //   本参数的行**恒 `lg = -1`**（走 `Logic` 字段的 `-1`，⛔ 别塞进同一个字典）。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       IEnumerable<TargetCriteriaRowSpec> abilityLevelCriteria = null,
                       bool abilityLevelCriteriaVersioned = false,
                       // 🆕 v27（2026-10-25 · 执行代理 `E3` · `E2` 报告 §六）：**ability 级
                       //   `actingCardCriteria` 的其余 36 格**（原版 `CardAbility.actingCardCriteria` `+0x28`；
                       //   消费点 `CardAbility__CanTriggerAbility.c:127-130` —— **第一道闸**，
                       //   短路次序 acting → target → board）。
                       //   ⚠️ 与 v26 那一列是**同一层的两道闸、两个候选**（那列筛 `targetCard`）——
                       //   键同为 `ab`，但**⛔ 别塞进同一个字典**（谁覆盖谁都说不清）。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       IEnumerable<TargetCriteriaRowSpec> abilityActingCriteria = null,
                       bool abilityActingCriteriaVersioned = false,
                       // 🆕 v28（2026-10-25 · 执行代理 `E4` · `E4-2`）：**`ActiveAbility.targetCriteria`
                       //   （`+0x38`）的其余 36 格** —— 主动能力的**目标闸**（「这个格位能不能被点」；
                       //   消费点 `RawCardScript__IsValidActiveAbilityTarget.c:103-107` /
                       //   `BattleManager__IsValidActiveAbilityTarget` 那一族）。
                       //   ⚠️ 与 v25 的 `activeAbilityTargetCriteria` **不是同一格**：那一列是
                       //   `activeAbilityLogic[j].targetCriteria`（**logic 级**、带 `lg`），本列是
                       //   `ActiveAbility.targetCriteria`（**对象级**、只有 `ab = -1/-2`，⛔ 没有 `lg`）。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       IEnumerable<TargetCriteriaRowSpec> activeAbilityPickCriteria = null,
                       bool activeAbilityPickCriteriaVersioned = false,
                       // 🆕 v29（2026-10-25 · 执行代理 `X6` · 口径乙）：`abilityLevelCriteria` 每行的
                       //   **`ca`（能力种类族名）** 这一格**来自 v29 卡表**的正面信号。
                       //   ⚠️ 与 `abilityLevelCriteriaVersioned` **不是一个版本位**：那一列 v26 就有、
                       //   这一格 v29 才有 ⇒ 两张表都可能「有行但没 `ca`」，⛔ 别合并
                       //   （合并会让旧表被读成「家族判不了」而其实连行都没有）。
                       bool abilityLevelCriteriaFamilyVersioned = false,
                       // 🆕 2026-10-25（完全复刻 · 执行代理 A · 收藏域代理 `C` 的改动请求 ②）：
                       //   原版 `PlayerItem.expansionPack`（`CardExpansionType` 枚举）。语义 / 判据 /
                       //   消费点 → <see cref="Expansion"/> 属性的 doc（⛔ 别在这里抄第二份）。
                       //   `-1` = 未知（旧表没这一列 / 调用方没给）—— ⛔ 别当成 `Default(0)`。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       int expansion = -1,
                       // 🆕 2026-10-25（账 2b）：原版 `RawCardScript.cantBeRandomlyCreated`。
                       //   语义 / 判据 / 消费点 → <see cref="CantBeRandomlyCreated"/> 的 doc。
                       bool cantBeRandomlyCreated = false,
                       // 🆕 2026-10-25（P3 · 账里 3 条 C）：原版 `RawCardScript.specialAttackScoringCriteria`
                       //   （**bool**，`+0x2F8`，`dump.cs:23358`）。语义 / 消费点 → <see cref="SpecialAttackScoring"/>。
                       //   真值现读 1,351 张**全 0**（`cards_raw.json` 的 `full_raw` 逐个读；与 `AUD_T06` §二 同结论）
                       //   ⇒ 本列今天**不改变任何行为**，只把这一维带进卡表。`0` 是合法取值（「不带」），
                       //   ⛔ 不设 `-1` 未知档（它是 bool，没有第三种状态）。
                       //   ⚠️ **追加在参数表末尾**（同前几条：全仓有位置传参的老调用点）。
                       int specialAttackScoring = 0)
        {
            Id = id; Name = name; Type = type ?? ""; Desc = desc ?? ""; Rarity = rarity; Faction = faction;
            NameZh = nameZh ?? ""; DescZh = descZh ?? "";
            Subtype = subtype ?? "";
            // 🆕 2026-10-25（同 ②）：原版 `expansionPack` 原样收下（`-1` = 未知）。
            Expansion = expansion;
            CantBeRandomlyCreated = cantBeRandomlyCreated;
            // 🆕 2026-10-25（P3）：原版 `specialAttackScoringCriteria`（bool）—— 原样收下。
            SpecialAttackScoring = specialAttackScoring != 0;
            // 🆕 v19（2026-10-23 · `新账-97`）：原版 `spellType` 原样收下（`-1` = 未知，⛔ 不是 Normal）。
            SpellType = spellType;
            // 🆕 v21（2026-10-24 · 引擎线 `A20`）：主动能力闸六列 —— **原样收下**
            //   （`-1` = 未知；`0` 是合法取值「假 / 无」，⛔ 别在这里把未知补成 0）。
            HasActiveAbility = hasActiveAbility;
            ActiveAbilityNeedsLoading = activeNeedsLoading;
            AlternativeAbilityNeedsLoading = alternativeNeedsLoading;
            HasAlternativeAbility = hasAlternativeAbility;
            Quest = quest;
            QuestTimes = questTimes;
            NormalAbilityBoardCriteria = normalAbilityBoardCriteria;    // `null` = 恒真默认 criteria
            // 🔴🆕 2026-10-23（`新账-95` #2）：`targeted` 同样**原样收下、缺了就是 -1**（三态，⛔ 不是 bool）。
            Targeted = targeted;
            // 🆕 2026-10-14（`A1798`）：原版那两个字段**原样收下**（`-1` = 真值里没有这张卡，别当 0）。
            InventoryOptions = inventoryOptions;
            ShowInCollectionOptions = showInCollectionOptions;
            // 🆕 2026-10-22（卡牌线 `T04`）：`useOverDraw` 是 **0/1 的标志位**，不是三态枚举 ——
            //   但数据列带着 `-1`（真值快照里没这张卡）⇒ **`0` 才是不允许，其余一律允许**。
            //   ⛔ 别写成 `useOverDraw == 1`：那会把 `-1`（以及将来任何非 0 值）静默判成「不溢出」。
            UseOverDraw = useOverDraw != 0;
            // 🆕 2026-10-14（`A1775`）：先攻值同一条规矩 —— **原样收下、缺了就是 -1**。
            Initiative = initiative;
            // 🆕 2026-10-21（引擎线 `T03·b`）：开局加成三列 —— **原样收下、缺省 0**
            //   （`initial*Modifier` 的 0 是**合法取值**「不加不减」，不是缺值哨兵；
            //     判据与「今天全 0」那一格 → <see cref="InitialHandModifier"/> 的 doc）。
            InitialHandModifier = initialHandModifier;
            InitialManaModifier = initialManaModifier;
            InitialSpiritStoneModifier = initialSpiritStoneModifier;
            // 🆕 2026-10-21（引擎线 `T03·b`）：**`skipCardDraw` 手牌效果**的数据生产者
            //   （原版 `abilityLogic.handBuff.cardEffect.buffType == 7`，判据 → <see cref="SkipDraws"/>）。
            if (skipDraws != null)
                foreach (var _sd in skipDraws)
                    if (_sd != null && !string.IsNullOrEmpty(_sd.Keyword)) _skipDraws.Add(_sd);
            // 🆕 2026-10-19（`A1959`/`A1960`）：原版 `choicesDefinition` 三列 —— 同样**原样收下、缺了就是 -1**。
            //    ⚠️ 这里**只落值**；「该不该发 `choosecard`」的判据在 `EffectText.Parse(…, card)`
            //    （见 `HasSpecificCardChoice` 的 doc：本属性只回答「数据在不在」）。
            ChoicesTargetsAffected = choicesTargetsAffected;
            ChoicesMaxTargets = choicesMaxTargets;
            if (choicesSpecificCardIds != null)
                foreach (string _chId in choicesSpecificCardIds)
                    if (!string.IsNullOrEmpty(_chId)) _choicesSpecificCardIds.Add(_chId);
            // 🆕 2026-10-19（`E12`）：逐候选动画时间 —— 原样收下（**只落数据、不在这里做任何判断**）。
            if (animTimes != null)
                foreach (var _at in animTimes)
                    if (_at != null) _animTimes.Add(_at);
            // 🆕 2026-10-21（引擎线 `T03·c` 批 B · 数据层）：逐触发关键词的**原版 priority** ——
            //   原样收下（`cards_engine.json` v13 的 `triggerPriority`，**只出现 != 1 的那几条**）。
            //   🔴 非法值（不在 `ActionPriority` 的 0..3）**出声并丢弃** —— 原版
            //   `BattleManager__AddAutoActionToQueue` 对非法 priority 也是 LogError 后丢弃
            //   （判据报告 §2.2），⛔ 这里**不 clamp、不默认**（静默改口径是本工程红线）。
            if (triggerPriority != null)
                foreach (var _tp in triggerPriority)
                {
                    if (string.IsNullOrEmpty(_tp.Key)) continue;
                    if (_tp.Value < 0 || _tp.Value > 3)
                    {
                        UnityEngine.Debug.LogError(
                            $"[RuleEngine] 卡「{name}」的触发 `{_tp.Key}` priority={_tp.Value} **非法**"
                            + "（合法 0..3）—— 已丢弃该条（原版对非法 priority 也是 LogError 后丢弃）");
                        continue;
                    }
                    _triggerPriority[_tp.Key] = _tp.Value;
                }
            // 🆕 2026-10-22（引擎线 `W63` · `T03·c/d` · 数据层）：原版 `CardAbility.abilityContext` ——
            //   原样收下（`cards_engine.json` v14 的 `abilityContext` 列，**只落 context != 0 的行**）。
            //   这里只**建两本索引**（按 `AbilityTrigger` 枚举名 / 按引擎触发关键词）。
            //   🔴 四道合法性闸（缺 `name` / 缺 `trigger` / `context` 不在 {0,10,20,30,40,50} / 同 key 重复）
            //   **在 `CardDatabase.MapAbilityContext` 那一层就出声丢弃** —— 与 `triggerPriority` 的分工
            //   一致（那四道只在数据入口做一次，⛔ 别在这里再写第二份判据，两处迟早不一致）。
            if (abilityContext != null)
                foreach (var _ac in abilityContext)
                {
                    if (_ac == null || string.IsNullOrEmpty(_ac.Name)) continue;
                    _abilityContexts.Add(_ac);
                    // 同 key 后写覆盖 —— 与 `_triggerPriority` 同口径；重复本当已在数据入口被丢弃。
                    _abilityContextByTriggerName[_ac.Name] = _ac.Context;
                    if (!string.IsNullOrEmpty(_ac.Keyword))
                        _abilityContextByKeyword[_ac.Keyword] = _ac.Context;
                }
            AbilityContextsVersioned = abilityContextsVersioned;
            // 🆕 2026-10-22（引擎线 `W64` · 战斗审计 `B-16`）：原版**结构化条件**（`conditionsFilter`）——
            //   原样收下（`cards_engine.json` v15 的 `unitConditions` 列，**只落非 none(0) 的行**）。
            //   🔴 合法性闸（`role` 不认识 / `ab`/`lg` 缺键 / `cond` 不在 `UnitConditions` 枚举里 /
            //   同 key 重复）**在 `CardDatabase.MapUnitConditions` 那一层就出声丢弃** —— 与
            //   `triggerPriority` / `abilityContext` 的分工一致（数据入口做一次，⛔ 别在这里再写第二份）。
            if (abilityConditions != null)
                foreach (var _cs in abilityConditions)
                {
                    if (_cs == null || string.IsNullOrEmpty(_cs.Role)) continue;
                    _conditions.Add(_cs);
                    // 同 key 后写覆盖 —— 与 `_triggerPriority` 同口径；重复本当已在数据入口被丢弃。
                    _conditionIndex[ConditionKey(_cs.Ability, _cs.Logic, _cs.Role)] = _cs;
                }
            ConditionsVersioned = conditionsVersioned;
            // 🆕 v16：`count` 行的被数集合**来自 v16 卡表**的正面信号（见上面形参那一段）。
            ConditionsCountSetVersioned = conditionsCountSetVersioned;
            // 🆕 v17（2026-10-23 · `B-16` 残余）：`cardAbilities[].trigger` 的全量集合 ——
            //   原样收下（**每张卡都落**；空列 = 明确没有任何 ability）。判据 → `AbilityTriggerPresence`。
            if (abilityTriggers != null)
                foreach (int _tg in abilityTriggers) _abilityTriggers.Add(_tg);
            AbilityTriggersVersioned = abilityTriggersVersioned;
            // 🆕 v17（`B-17`）：逐 ability / 逐 logic 的 `targetsAffected` —— 原样收下
            //   （**下标即语义**：`[i]` 必须还是 `cardAbilities[i]`，所以 null 占位也留着）。
            if (abilityTargets != null)
                foreach (var _at in abilityTargets) _abilityTargets.Add(_at);
            AbilityTargetsVersioned = abilityTriggersVersioned;   // 同一列版本位（v17 一次加的）
            // 🔴🆕 **2026-10-25（引擎线 `A3` · `A3-3`）：两列共用一个版本位 —— 出声，别静默。**
            //
            // **这不是原版语义**：`AbilityTriggersVersioned` / `AbilityTargetsVersioned` 是**我们数据管线
            //   的版本位**（v17 一次加了这两列 ⇒ 只有一个「来自 v17 卡表」的正面信号）。原版那边只有
            //   序列化字段 `cardAbilities[].trigger` 与 `abilityLogic[].targetCriteria.targetsAffected`，
            //   没有「版本」这回事。⇒ 共用版本位是**我们这边的便利默认**，不是原版语义。
            //
            // **病灶（`A2` 2026-10-25 踩过）**：合成夹具只给 `abilityTargets: …`、忘了给
            //   `abilityTriggersVersioned: true` ⇒ `AbilityTargetsVersioned` 静默是 `false`
            //   ⇒ `EffectText.AssignAbilityTargets` / `AttachAtTurn*Criteria` 的
            //   `if (!card.AbilityTargetsVersioned) return;` **整条静默跳过**：夹具「看着给了数据」，
            //   引擎当「旧表整列没有」。⇒ 这里**出声**（每次构造喊一次，不静默、也不去替他猜）。
            // ⚠️ 反方向也要喊：版本位给了、`trigger` 有、而 `targetsAffected` 整列空 —— 那是**数据缺列**，
            //   消费端同样会走「未知」分支。现读 v25 卡池这两列**同进同出**（0 张不一致）⇒ 生产零噪声。
            if (_abilityTargets.Count > 0 && !abilityTriggersVersioned)
            {
                AbilityVersionFlagWarningsForTest++;
                UnityEngine.Debug.LogWarning(
                    $"[RuleEngine] 卡「{Name}」（{Id}）给了 `abilityTargets`（{_abilityTargets.Count} 条）"
                  + "却没给 `abilityTriggersVersioned: true` —— 这两列在 v17 卡表里**共用一个版本位**，"
                  + "所以 `AbilityTargetsVersioned` 现在是 **false**，消费端会把它当「旧表整列没落」"
                  + "**静默跳过**（`AssignAbilityTargets` / at-turn 的 criteria 贴片一条都不跑）。"
                  + "合成夹具/手写卡请显式给 `abilityTriggersVersioned: true`（或干脆走 `CardDatabase` 装载）。");
            }
            else if (abilityTriggersVersioned && _abilityTriggers.Count > 0 && _abilityTargets.Count == 0)
            {
                AbilityVersionFlagWarningsForTest++;
                UnityEngine.Debug.LogWarning(
                    $"[RuleEngine] 卡「{Name}」（{Id}）的 `abilityTriggers` 有 {_abilityTriggers.Count} 条、"
                  + "`abilityTargets` 却**整列为空** —— 两列在 v17 卡表里是同一批落盘的，"
                  + "这个组合说明卡表缺列。消费端按「`targetsAffected` 未知」处置（回落旧近似并出声）。"
                  + "请重跑 工具/gen_cards_engine.py。");
            }
            // 🆕 v20（2026-10-24 · `A12`）：逐 `abilityLogic` 的 `furtherMultiplier` ——
            //   **并进同一批 `AbilityTargetSpec`**（`abilityMultipliers[i].Length == logic 数`，与 `ta` 同形）。
            //   ⚠️ 长度对不上 = 那条 ability 的 fm 读不到（保留 null ⇒ 消费端当**未知**，⛔ 不当 0），
            //      并出声（错位会静默把某一格的倍数挂到别的 op 上）。
            if (abilityMultipliers != null)
            {
                int _i = 0;
                foreach (var _fm in abilityMultipliers)
                {
                    if (_fm != null && _i < _abilityTargets.Count && _abilityTargets[_i] != null)
                    {
                        var _spec = _abilityTargets[_i];
                        if (_spec.TargetsAffected == null || _spec.TargetsAffected.Length == _fm.Length)
                            _spec.FurtherMultiplier = _fm;
                        else
                            UnityEngine.Debug.LogWarning(
                                $"[RuleEngine] 卡「{Name}」（{Id}）第 {_i} 条 ability 的 "
                              + $"`abilityMultipliers.fm` 长度 {_fm.Length} 与 `abilityTargets.ta` 长度 "
                              + $"{_spec.TargetsAffected.Length} 不一致 —— **这一格的 `furtherMultiplier` 按未知(-1)处理**"
                              + "（⛔ 不压缩、不错位）。重跑 工具/gen_cards_engine.py。");
                    }
                    _i++;
                }
            }
            AbilityMultipliersVersioned = abilityMultipliersVersioned;
            // 🆕 v23（2026-10-24 · 引擎线 `G12`）：主动能力链 —— **原样收下**，`null` 与 `[]` 分开保存
            //   （`null` = 这一列没落 ⇒ 未知；`[]` = 明确没有行）。
            //   ⚠️ 挂到 op 上**不在这里**：要等 `CollectTriggerOps` 把 `TriggerOps` / `OathOps`
            //   都收完（它末尾调 `ApplyActiveAbilityLogic`）—— 这里只有数据、还没有正文。
            if (activeAbilityLogic != null)
            {
                _activeAbilityLogic = new List<ActiveAbilityLogicSpec>();
                foreach (var _al in activeAbilityLogic)
                    if (_al != null) _activeAbilityLogic.Add(_al);
            }
            ActiveAbilityLogicVersioned = activeAbilityLogicVersioned;
            // 🆕 v25（2026-10-24 · 执行代理 `W2`）：logic 级 `targetCriteria` 的 36 格 —— **原样收下**。
            //   行级的形状校验（缺 `ab`/`lg`、`criteria` 为 null、同 `(ab,lg)` 重复）在
            //   `CardDatabase.MapTargetCriteriaRows` 那一层就**出声丢弃**；这里只保留一道
            //   防静默串行的「撞键」检查（⛔ 同一格两份 = 谁赢都说不清，必须看得见）。
            AbilityTargetCriteriaVersioned = abilityTargetCriteriaVersioned;
            ActiveAbilityTargetCriteriaVersioned = activeAbilityTargetCriteriaVersioned;
            if (abilityTargetCriteria != null)
                foreach (var _tc in abilityTargetCriteria)
                {
                    if (_tc == null || _tc.Criteria == null) continue;
                    if (_tc.Ability < 0 || _tc.Logic < 0) continue;   // 已经出过声（入口那一层）
                    long _k = CriteriaKey(_tc.Ability, _tc.Logic);
                    if (_abilityTargetCriteria.ContainsKey(_k))
                    {
                        UnityEngine.Debug.LogError(
                            $"[RuleEngine] 卡「{Name}」（{Id}）的 `abilityTargetCriteria` 有**重复的 "
                          + $"(ab={_tc.Ability}, lg={_tc.Logic})** —— 后一条已丢弃（⛔ 撞键 = 谁赢都说不清）。"
                          + "重跑 工具/gen_cards_engine.py。");
                        continue;
                    }
                    _abilityTargetCriteria[_k] = _tc.Criteria;
                }
            if (activeAbilityTargetCriteria != null)
                foreach (var _tc in activeAbilityTargetCriteria)
                {
                    if (_tc == null || _tc.Criteria == null) continue;
                    if (_tc.Ability != ActiveAbilityObject && _tc.Ability != AlternativeAbilityObject) continue;
                    if (_tc.Logic < 0) continue;
                    long _k = CriteriaKey(_tc.Ability, _tc.Logic);
                    if (_activeTargetCriteria.ContainsKey(_k))
                    {
                        UnityEngine.Debug.LogError(
                            $"[RuleEngine] 卡「{Name}」（{Id}）的 `activeAbilityTargets` 有**重复的 "
                          + $"(ab={_tc.Ability}, lg={_tc.Logic})** —— 后一条已丢弃（⛔ 撞键 = 谁赢都说不清）。"
                          + "重跑 工具/gen_cards_engine.py。");
                        continue;
                    }
                    _activeTargetCriteria[_k] = _tc.Criteria;
                }
            // 🆕 v26（2026-10-25 · 执行代理 `E2` · `A3-2`）：**ability 级 `targetCriteria` 的 36 格** ——
            //   原样收下（行级形状校验在 `CardDatabase.MapAbilityLevelCriteria` 那一层出声丢弃；
            //   这里只保留一道防静默串行的「撞键」检查 —— ⛔ 同一条 ability 两份 = 谁赢都说不清）。
            //   🔴 键 = **只有 `ab`**（这一列的行恒 `lg = -1`，⛔ 别走 `CriteriaKey(ab, lg)`：
            //   那会把 `ab` 与 `(ab, lg=-1)` 混进同一个 `long` 键空间，与 `unitConditions` 的
            //   `lg = -1` 行也共用一个键 —— 两层对象虽然同名字段，是**不同对象**）。
            AbilityLevelCriteriaVersioned = abilityLevelCriteriaVersioned;
            AbilityLevelCriteriaFamilyVersioned = abilityLevelCriteriaFamilyVersioned;
            if (abilityLevelCriteria != null)
                foreach (var _tc in abilityLevelCriteria)
                {
                    if (_tc == null || _tc.Criteria == null) continue;
                    if (_tc.Ability < 0 || _tc.Logic != -1) continue;   // 已经出过声（入口那一层）
                    if (_abilityLevelCriteria.ContainsKey(_tc.Ability))
                    {
                        UnityEngine.Debug.LogError(
                            $"[RuleEngine] 卡「{Name}」（{Id}）的 `abilityLevelCriteria` 有**重复的 "
                          + $"ab={_tc.Ability}** —— 后一条已丢弃（⛔ 撞键 = 谁赢都说不清）。"
                          + "重跑 工具/gen_cards_engine.py。");
                        continue;
                    }
                    _abilityLevelCriteria[_tc.Ability] = _tc.Criteria;
                    // 🆕 v29（`X6`）：`ca` 与 `trigger` 另开两张小表（⛔ 别塞进 `_abilityLevelCriteria`
                    //   的值类型 —— 那会让 8 处既有读点全部改签名）。
                    _abilityLevelRowFamily[_tc.Ability] = _tc.Family;      // null = 这一格没落
                    _abilityLevelRowTrigger[_tc.Ability] = _tc.Trigger;
                }
            // 🆕 v27（2026-10-25 · 执行代理 `E3` · `E2` 报告 §六）：**ability 级 `actingCardCriteria`
            //   的 36 格** —— 原样收下（行级形状校验在 `CardDatabase.MapAbilityActingCriteria` 那一层
            //   出声丢弃；这里只保留一道防静默串行的「撞键」检查）。
            //   🔴 键 = **只有 `ab`**，而且**另开一个字典** —— 与 `_abilityLevelCriteria` 是两道闸：
            //   那个筛 `targetCard`（`+0x30`），这个筛 `actingCard`（`+0x28`）。合用一个字典 = 后写的
            //   静默盖掉先写的（零报错）。
            AbilityActingCriteriaVersioned = abilityActingCriteriaVersioned;
            if (abilityActingCriteria != null)
                foreach (var _tc in abilityActingCriteria)
                {
                    if (_tc == null || _tc.Criteria == null) continue;
                    if (_tc.Ability < 0 || _tc.Logic != -1) continue;   // 已经出过声（入口那一层）
                    if (_abilityActingCriteria.ContainsKey(_tc.Ability))
                    {
                        UnityEngine.Debug.LogError(
                            $"[RuleEngine] 卡「{Name}」（{Id}）的 `abilityActingCriteria` 有**重复的 "
                          + $"ab={_tc.Ability}** —— 后一条已丢弃（⛔ 撞键 = 谁赢都说不清）。"
                          + "重跑 工具/gen_cards_engine.py。");
                        continue;
                    }
                    _abilityActingCriteria[_tc.Ability] = _tc.Criteria;
                }
            // 🆕 v28（2026-10-25 · 执行代理 `E4` · `E4-2`）：**`ActiveAbility.targetCriteria`（`+0x38`）
            //   的 36 格** —— 原样收下（行级形状校验在 `CardDatabase.MapActiveAbilityPickCriteria`
            //   那一层出声丢弃；这里只保留一道防静默串行的「撞键」检查）。
            //   🔴 键 = `ab`（`-1` / `-2`），**另开一个字典** —— 与 `_activeTargetCriteria`
            //   （`CriteriaKey(ab, lg)`，logic 级）不是同一格：那个管「这条 logic 从哪儿取目标」，
            //   这个管「这个格位能不能被点」。合用一个字典会被 `-1` 与 `(-1, 0)` 的键差骗过去/撞上。
            ActiveAbilityPickCriteriaVersioned = activeAbilityPickCriteriaVersioned;
            if (activeAbilityPickCriteria != null)
                foreach (var _tc in activeAbilityPickCriteria)
                {
                    if (_tc == null || _tc.Criteria == null) continue;
                    if (_tc.Ability != ActiveAbilityObject && _tc.Ability != AlternativeAbilityObject) continue;
                    if (_activeAbilityPickCriteria.ContainsKey(_tc.Ability))
                    {
                        UnityEngine.Debug.LogError(
                            $"[RuleEngine] 卡「{Name}」（{Id}）的 `activeAbilityPickCriteria` 有**重复的 "
                          + $"ab={_tc.Ability}** —— 后一条已丢弃（⛔ 撞键 = 谁赢都说不清）。"
                          + "重跑 工具/gen_cards_engine.py。");
                        continue;
                    }
                    _activeAbilityPickCriteria[_tc.Ability] = _tc.Criteria;
                }
            // 🔴🆕 v18（`P1·①`）：原版 `AbilityTrigger` 名 → priority —— 原样收下
            //   （`cards_engine.json` 的 `abilityTriggerPriority` 列，**只落 != 1 的行**）。
            //   🔴 合法性闸（缺 `name` / 缺 `trigger` / `priority` 不在 0..3 / 同 key 重复）
            //   **在 `CardDatabase.MapAbilityTriggerPriority` 那一层就出声丢弃** —— 与
            //   `triggerPriority` / `abilityContext` 的分工一致（数据入口做一次，⛔ 别在这里再写第二份）。
            if (abilityTriggerPriority != null)
                foreach (var _atp in abilityTriggerPriority)
                {
                    if (_atp == null || string.IsNullOrEmpty(_atp.Name)) continue;
                    // 同 key 后写覆盖 —— 与 `_triggerPriority` 同口径；重复本当已在数据入口被丢弃。
                    _abilityTriggerPriority[_atp.Name] = _atp.Priority;
                }
            AbilityTriggerPrioritiesVersioned = abilityTriggerPrioritiesVersioned;
            // 督军后手那张防御卡：这里只收**数据里的 id**；对象引用由 `CardDatabase.Parse`
            // 建完卡表之后按 id 反查置上（见 `GoesSecondCard` 的说明）。
            GoesSecondId = goesSecondId ?? "";
            FromOriginalPool = fromOriginalPool;
            Cost = cost; Attack = attack; Health = health; RangedAttack = rangedAttack;
            _keywords = KeywordTable.Parse(keywords);

            // ==================================================================
            //  护甲（关键词 `armour`）—— **读数切到 v9 的 `armour` 列**（2026-10-15 · 接线批）
            // ==================================================================
            //
            // **为什么动这里**：卡池 v9 新加了 `armour` 数值列（`A1776`，>0 共 80 张 ——
            //   ⚠️ 2026-10-15 现读 **81**，见下面那条订正），
            //   而引擎此前唯一的来源是 `keywords` 里那条 `Armour N` **字符串**（`KeywordTable.Parse` 抠出来）
            //   ⇒ 同一件事**两处写**（铁律 9：迟早不一致）。这一步把**读点收成一处**：
            //   **全仓的护甲读点 = `_keywords[KeywordTable.Armour]` 这一格**（`KwValue` / `Has` /
            //   `UnitState.Armor`（`UnitState.cs` 构造里那句 `Armor = KwValue(KeywordTable.Armour)`）/
            //   表现层 `BattleDriver` 的卡面显示，全部走它）。
            //
            // 🔴 **取值口径（两处对账过，2026-10-15 用离线演算台逐张量过全池 1127 张）**：
            //   · **列 > 0 ⇒ 用列**（它是生成器那一侧算好的：PnP 那一层优先、真值兜底）。
            //   · **列 = 0、而 `keywords` 抠出 > 0 ⇒ 用 `keywords` 那一份**（兜底）——
            //     ⛔ 不是「列说没有就没有」：**实测正好差了 1 张**（`DA66 Ravenwing Ballistus Dreadnought`），
            //     它的 `keywords` 是**裸 `Armour`**（没数字）、`desc` 却写着 `Armour 1.`，
            //     而 **PnP 成品卡图 `d:/2/Warpforge部队卡片/Dark Angels/3部队/Warpforge_09_Ballistus-Dreadnought.png`
            //     右下银盾印 `1`、关键词行印 `Armour 1.`**（2026-10-15 亲读）⇒ 真值 = 1，
            //     **是列的缺陷**（生成器那一侧漏了这张，已另立账），不是旧口径错。
            //     ⛔ 所以**不能**把这一支删掉 —— 删了这张卡会**静默少 1 点护甲**。
            //     🔴 **2026-10-15（`AG` 波）就地订正（铁律 5）—— 上面这段的【依据】已经变了**
            //     （原句**照留**）。**原写 X ⇒ 实际 Y**：上面说「那一张是**列的缺陷**、生成器那一侧
            //     漏了这张，**已另立账**」⇒ **那一笔账当天就结了**：生成器 `工具/gen_cards_engine.py`
            //     的 `fix_own_armour` 已把**裸 `Armour`** 那一格原地升级成 `Armour N`
            //     ⇒ 现读 `DA66` 的 `keywords` = `['Armour 1']`、`armour` 列 = **1**
            //     ⇒ **「列 = 0 而 keywords 抠出 > 0」这一档今天已经是空集**
            //     （自检那一格现读 `onlyKw.Count == 0`，`RuleEngineTest.cs` 的护甲块）。
            //     🔑 **结论照旧、理由要换**：兜底那一支**仍然不能删** —— 但今天的理由是
            //     「**列的覆盖面是生成器算出来的，它会不会再漏一张不由这里保证**」，
            //     ⛔ **不再是**「`DA66` 今天正靠它」。
            //     ⚠️ 同段那句「`>0` 共 **80** 张」现读 = **81**（`DA66` 补上之后）。
            //   · **两处都 > 0 且不相等** ⇒ 🔴 **出声**（`ArmourFromPool` vs `ArmourFromKeywords`，
            //     `CardDatabase.Parse` 会在装载时把差异逐张打出来，自检里也有一条断言盯着）。
            //   · ⛔ **列 = 0 不等于「缺值」**：`0` = **卡底没有银盾**（真值），与
            //     `inventoryOptions`/`initiative` 那种 `-1` 哨兵**不是一回事**（列的 doc 见 `CardDto.armour`）。
            ArmourFromKeywords = KwValue(KeywordTable.Armour);
            ArmourFromPool = armour > 0 ? armour : 0;
            if (ArmourFromPool > 0) _keywords[KeywordTable.Armour] = ArmourFromPool;
            // 两个值都留着（只读）—— 只给对账/自检用，**结算一律读 `KwValue`/`Has`**
            //   （同 `NumericKeywords` 的口径：多留一列是为了能**验**，不是为了能**用**）。

            // 🆕 2026-09-29 **卡面原文里写了数字**的那些关键词（角标画不画看它，见 `KeywordTable.HasNumber`）。
            // 顺手把 `keywords` 收进列表 —— 下面那段解析还要再走一遍同一份入参。
            var rawKeywords = keywords as IList<string> ?? (keywords != null ? new List<string>(keywords) : null);
            if (rawKeywords != null)
            {
                foreach (var item in rawKeywords)
                {
                    if (!KeywordTable.HasNumber(item)) continue;
                    string key = KeywordTable.Normalize(item);
                    if (key != null) _numericKeywords.Add(key);
                }
            }

            // 效果文字在 ':' 后面。**关键词和效果分开解析**：
            //   `KeywordTable` 只管「这行是哪个关键词、值几」（切分/规范化的规矩照我们上一版
            //   Godot 复刻实现过的那一版走 —— ⚠️ 那是**旁证**，不是原版语义判据，见文件头）
            //   `EffectSpec`   只管「':' 后面那句话是什么效果」（本工程自己定的封闭文法）
            if (keywords != null)
            {
                foreach (var item in keywords)
                {
                    string name_ = KeywordTable.Normalize(item);
                    // 🔴 **认不出就丢 = 静默失败** ⇒ 先留痕（`RuleEngineTest` 会打出来，见 `Dropped`）。
                    if (name_ == null) { KeywordTable.NoteDropped(item); continue; }

                    string text = KeywordTable.EffectText(item);
                    if (text == null) continue;               // 这个关键词不带效果文字，正常

                    // 🔴🔴 **2026-10-12（`A1618`）—— 这一段【只对「我们自己设计的那批卡」成立】。**
                    //
                    //   **问题（`A1618` 原文）**：同一句卡面正文，这里走 `EffectSpec.Parse`、
                    //   而机制那一路（`CollectTriggerOps` → `TriggerOps`，见下）走 `EffectText.Parse`
                    //   —— **两条解析路径对同一句给出相反的结论**（本工程点名红线：
                    //   「两处写同一条规则 = 迟早不一致」）。
                    //
                    //   **哪条对（判据）**：**机制那一路对**。三条理由，实体判据都在仓里：
                    //     ① **只有 `EffectText` 那一路喂给结算器** —— `RuleCore.FireTriggerAt`
                    //        读的是 `UnitState.FxOps` → `CardDef.TriggerOps`；`_effects` 这一栏
                    //        在**运行期一个读点都没有**（`Effect`/`Effects` 的调用方只有自检与
                    //        我们自定卡的那条卡面通道）。
                    //     ② **卡面那个 `*` 也早就换了判据** —— `BattleDriver.UnimplementedNotes`
                    //        走 `EffectText.WillRunOps` + `OpHasMechanism`（`A1436` / 2026-09-16），
                    //        **不是** `UnparsedEffects`。
                    //     ③ **原版那一侧根本没有「正文 → 结构化效果」这一层**（原版的效果是
                    //        结构化 ability 数据，`desc` 只给玩家看）⇒ 这一层怎么切本来就由
                    //        **我们自己的架构**定：**谁的 op 会被结算，就以谁为判据**。
                    //        判据全文与搜索路径 → `EffectText.cs` 文件头 `D26` 那一段。
                    //
                    //   **实测代价（改前）**：全池 1126 张 —— 带 `rally` 86 · `strike` 23 ·
                    //     `slay` 9 · `backlash` 3 · `penitence` 1 = **122 处**，`EffectSpec` 命中
                    //     **0 / 122**，而 `TriggerOps` 命中 **122 / 122** ⇒ 这 122 处「解析不出来」
                    //     **全是假阳性**；另有 40 张卡被记进 `UnparsedEffects`（41 条，含
                    //     `talent` 27 / `companion` 5 这类**本来就不是效果文本**的条目）。
                    //
                    //   **改法**：原版卡**不再**由 `EffectSpec` 代言 —— 它们的「正文会不会跑」
                    //     归 `TriggerOps`（同一条路上还有 `WhenTriggers` / `SpiritOps` / `OathOps` /
                    //     `FaithOps` / `AttackedOps` / `AuraSpecs` 各收各的，各自有账）。
                    //     ⛔ **没有**把原版正文再喂给 `EffectSpec`（那会把封闭文法撑成一个半吊子
                    //     自然语言解析器 —— 第二台解析器，正是本条要治的病）。
                    //     ⛔ 也**没有**在这里另写一份「正文有没有机制」的判据 —— 那一份只在
                    //     `EffectText.WillRunOps` / `OpHasMechanism`，共用一处。
                    if (!FromOriginalPool)
                    {
                        var spec = EffectSpec.Parse(text);
                        if (spec == null)
                        {
                            _unparsed.Add(name_ + ": " + text);
                            continue;
                        }

                        if (name_ == KeywordTable.Ability)
                        {
                            if (Ability == null) Ability = spec;
                            else _unparsed.Add(name_ + ": " + text);   // 一张卡只能有一个主动技能
                        }
                        else
                        {
                            _effects[name_] = spec;
                        }
                    }
                }
            }

            CollectTriggerOps(keywords);
        }

        // ==================================================================
        //  触发式效果的**正文**（`Rally:` / `Strike:` / … 后面那段）
        // ==================================================================

        /// <summary>
        /// **本版有触发时机**的那几个关键词 —— 只有它们才值得收正文。
        ///
        /// 别的触发词**收下来也没人消费** ——
        /// 注册一条永远不会被消费的效果 = 骗玩家（本工程的静默失败红线）。
        /// ⇒ 它们**照旧判「不认识」**，卡面标 `*`。
        /// ⚠️ **2026-10-10（第十四会话 · `A1398`）就地订正**：本句原来写的是
        ///    「别的触发词（`Talent` 83 条 · `Pray` 22 · `Duty` 17 · `Agenda` 8 · `Artifice` 8 …
        ///     实测 212 条）**引擎里根本没有那个时机**」—— **那一句今天不成立**：
        ///    `Pray` / `Duty` / `Agenda` / `Artifice` **2026-09-13 A2 就已经进了本表**
        ///    （见下面 `KeywordTable.Duty, KeywordTable.Pray, KeywordTable.Ferocity, KeywordTable.Agenda`
        ///    与 `KeywordTable.Artifice` 那几行）。今天**停在本表外面**的只剩三个「正文不是效果文本」
        ///    的词（`talent` 87 张 · `oath` 28 张 · `companion` 8 张）—— 判据与实测见本条末尾那段。
        ///
        /// ✅ 2026-09-13 第三十四轮：`Mob` 与 `Regiment` 从「没有时机」那一栏**搬到了这里** ——
        /// 时机接在 `RuleCore.DeclareAttack` 攻击后那一段（近战 / 远程各一条）。
        /// 同一轮还收了 `Cruelty`（时机在 `RuleCore.Hurt`）。
        /// ⚠️ **`Unstable` 不在这里** —— 它**卡面没有正文**（只写裸关键词），效果完全由规则定义，
        ///    没有「触发式正文」可收。它的机制在 `RuleCore.CleanupDeaths`。
        /// ⚠️ **`Ecstasy` 也不在这里** —— 它**连正文都收不下来**（`AddTriggerOp` 是整词相等比对，
        ///    `Ecstasy 2:` 的 `"ecstasy 2"` 对不上 `"ecstasy"`）。见那个常量的注释。
        /// ✅ **2026-09-14 更正：`Ecstasy` 已经进来了**（`AddTriggerOp` 已认「名字 + 可选数字后缀」，
        ///    那个判据在 `ReTriggerHead`）。上面那条「不在这里」的理由**已不成立**，留一笔。
        ///
        /// 🔴🔴 **2026-10-10（第十四会话 · `A1398`）：本表的【入表判据】—— 普查 47 词后定案。**
        ///
        /// 🔴 **<see cref="Implemented"/> 不是入表依据，两张表本来就不同**（实测
        ///    `Implemented` **70** 词 − **两表共有的 23 词** = **47 词**）。⚠️ **`70 / 23 / 47` 是 2026-10-11 那一版的快照**：2026-10-26（`B8_D` 任务 2）往 `Implemented` 补了 `Jam` / `SneakAttack` 两个词（判据见那一格的注释）⇒ `Implemented` 现值比 70 多 2；**`47` 不受影响**（它数的是下面那三段「正文型关键词」清单，本批一个词都没动）。🔴 **2026-10-30（`B100_F4`）追加**：`Requiem` 同时进了 `RoutableTriggers` / `BodyKeywords` / `Implemented` ⇒ 快照数变成 `RoutableTriggers` 25 → **26** · 两表共有 23 → **24**（`Implemented` 那侧另有 `B8_D` 的 2 个）；**`47` 仍不变**（同一理由：它数的是下面那三段清单，本笔一个词都没动）。⛔ 别把这一行当 `Implemented − 共有 = 47` 的算术校验 —— `47` 是**独立数出来**的。
        ///    ⚠️ **2026-10-11 就地订正（铁律 5）**：这句原来写「− 本表 **23** 词 = 47 词」，
        ///    **那个 23 是错的、算法也不对**（`68 − 23 = 45`，与 47 对不上 —— 那时
        ///    `Implemented` 还是 68）。**现核**（数得出来的）：
        ///    `Implemented` = **70** 条 · `RoutableTriggers` = **25** 条 ·
        ///    两者共有 = **23** 条（表内**不在** `Implemented` 里的有 **2** 条：`spiritstone`
        ///    —— 理由见本表那一格的注释；与 `about to attack` = <see cref="AboutToAttackSpaced"/>，
        ///    那是**同一个词的另一种拼法**、不是第三个词，见它的 doc）
        ///    ⇒ `70 − 23 = 47`，**47 这个数是验过的**。
        ///    （`47` 的逐词清单就在下面那三段，数一遍是 44 + 3 = 47 ⇒ 自洽。）
        ///    🔴 **2026-10-13 就地订正（第二十四会话 · 铁律 5 · `A1696`）**：上表那三个数
        ///    原来写 `68` / `22` / `21`（2026-10-11 那一版）—— **两表后来各加了词**
        ///    （`Implemented` 68 → **70** · `RoutableTriggers` 22 → **25**）⇒ 三个数**一起**
        ///    改成 **70 / 25 / 23**；**`47` 不变**（`70 − 23 = 47`），且它仍被下面那三段
        ///    逐词清单（44 + 3）**独立**验过（两个数分别由两条路数出来，不是抄的）。
        ///    ⛔ **只把 `68` 改成 `70` 是错的**：那会写出 `70 − 21 = 47` 这种**假算式**
        ///    —— 账 `A1696` 要挡的就是这一种「只改一个数、式子对不上」。
        ///    入表要**同时**满足三条，缺一条都不进：
        ///    ① **卡面上真有 `&lt;词&gt;[ N]: &lt;正文&gt;` 这种写法** —— 判据 = PnP 成品卡图
        ///       （`资料/卡表核对_卡图提取/_还原效果文字.md`，1118 行逐行扫）＋ 卡池
        ///       `cards_engine.json`（1126 张的 `desc` / `keywords`，含中文列）；
        ///       ⚠️ **不是**「这个词有没有机制」、**也不是**「它在不在 `Implemented` 里」。
        ///    ② **引擎在某个时机真的会调这个词的正文** —— 即有一个
        ///       `FireTriggerAt` / `FireTriggerAlways` / `TriggerKeywordOf` 的调用点用这个词。
        ///    ③ **那段正文是【效果文本】** —— 不是卡名（`Talent:` / `Companion N:`），
        ///       也不是另一个层自己收的东西（`Oath N:` 走 `OathOps`）。
        ///
        /// **47 词逐词普查的结论：一个都不进本表**（本笔因此是**纯文档改动、零行为改动**）：
        ///   · **44 词「卡面从不写 `<词>:`」** —— 两处卡面来源里 `0` 命中：
        ///     `ability · armour · bastion · blast · blind · bloodthirst · camouflage · cantattack ·
        ///      concussion · darkpact · destroyer · dodge · droppod · ephemeral · fast · flank · flying ·
        ///      huntmark · invulnerable · longrange · markerlight · noncombatant · pack · pindown ·
        ///      poisoned · regeneration · remnant · resistant · sabotage · sentry · shield · shuriken ·
        ///      sniper · stealth · stomp · stun · swarm · synapse · tide · unstable · unstunnable ·
        ///      vanguard · vulnerable · waystone`。
        ///     ⚠️ 方括号那种写法（`Give [Shield] Shield` / `gains [Invulnerable] Invulnerable`）
        ///        **是载荷、不是触发前缀**，逐条看过（共 14 处，一个 `&lt;词&gt;:` 都没有）。
        ///     ⇒ 判据① **结构性不成立**：它们在原版里是 `CardTrait` / 数值关键词
        ///       （原版 `d2/Warpforge_code/Scripts/Assembly-CSharp/AbilityTrigger.cs` 那张枚举里
        ///       **根本没有它们**，只有 `Pack=245` / `Unstable=81` 这类**监听侧**的值）
        ///       —— **与「今天几张卡用得到」无关**（铁律 11 例外①：判据本身就是空的）。
        ///   · **3 词卡面确有 `<词>:` 写法，但正文不是效果文本** ⇒ 判据③不成立：
        ///     `talent`（**87 张**，卡面 `Talent: <天赋名>` —— 名字收在 `TalentName`，见 `CollectTalent`；
        ///       把名字当效果文本收进来 = 多一条假的 op）·
        ///     `oath`（**28 张**，`Oath N: <正文>` —— 效果收在 `OathOps`，见 `CollectOathOps`，
        ///       激活走 `RuleCore.UseOathAbility`，**整条路都不经过** `FireTriggerAt`）·
        ///     `companion`（**8 张**，`Companion N: <部队名>`，见 `CollectCompanionName`）。
        ///   · **`swarm` 单独说明**（它是 47 词里**唯一**有调用点的）：`RuleCore.TrySwarmMerge` 那一跳
        ///     是 `FireTriggerAlways(Swarm)`，而卡面只印裸 `Swarm`、**没有正文** ⇒ 走「没正文」那一支
        ///     **是对的**。同形的还有 `bloodthirst`：`RuleCore.EmitBloodThirst` 的注释写着原版那一跳
        ///     **只演出、不结算**，所以**故意不调** `FireTriggerAlways`（调了会在「将来真有
        ///     `BloodThirst:` 正文」那天多算一件事）。
        ///
        /// 🔴 **实测反证 —— ⛔ 别照「`Implemented` 里有就补」办**：把 47 词**原样**灌进
        ///    本表 ＋ <see cref="BodyKeywords"/>（离线 scratch 复算，⛔ 未落工程、工程文件没动）⇒
        ///    **全池 1126 张里 187 张的解析签名变了，而且全是坏方向**：
        ///      · 一个 `ephemeral` 就**误收 94 张**卡的整条 `desc` 当它的正文
        ///        （<see cref="CollectBareKeywordBody"/> 那条「裸写正文」路的必然结果），
        ///        另有 `oath` 11 · `flying` 5 · `waystone` 4 · `vanguard` 4 · `armour` 4 · `talent` 3 …
        ///      · **54 张丢掉本来收得好好的正文**（`-rally` / `-duty` / `-codex` / `-strike` / `-artifice` …）。
        ///      · **只把 `talent` 补进 `BodyKeywords` 就够翻 4 张**：`AM_Hektor_Thenmann` / `DA40` /
        ///        `DA3` / `UM65` 的 `keywords` 是「`Talent` ＋ 一个带正文词」⇒
        ///        `CollectBareKeywordBody` 那条「带正文关键词**唯一**才敢认」的闸立刻判歧义
        ///        ⇒ 它们**现有的 `duty` / `slay` / `agenda` / `strike` 正文整条消失**
        ///        （改前 `duty=2/…`，改后**空**）。
        ///    ⇒ **本表一个字都不加**。将来真要加，照上面三条逐条核；
        ///      ⛔ 不许拿 `Implemented` 当入表名单（那正是本笔要挡掉的错法）。
        /// </summary>
        public static readonly string[] RoutableTriggers = {
            KeywordTable.Rally, KeywordTable.Strike, KeywordTable.Slay,
            KeywordTable.Backlash, KeywordTable.Penitence,
            KeywordTable.Mob, KeywordTable.Regiment,
            KeywordTable.Cruelty, KeywordTable.Artifice,
            // 替代行动那一族（2026-09-13 A2）：引擎在「玩家主动使用」那条路上调它们的正文
            // （`RuleCore.UseAlternative`）。收在这里 = `Duty:` / `Ferocity:` 的正文收得到。
            KeywordTable.Duty, KeywordTable.Pray, KeywordTable.Ferocity, KeywordTable.Agenda,
            // 起义（2026-09-13 A2）：**之后每部署一个部队时**触发（`RuleCore.FireUprising`）
            KeywordTable.Uprising,
            // 激励（2026-09-13 A2）：**被战术选中时、结算前**触发（`EffectResolver.PlayTactic` 里）
            KeywordTable.Stimulation,
            // 传送（2026-09-13 A2）：**当回合从牌库抽到即打出时**触发（`RuleCore.PlayCard` 里）
            KeywordTable.Teleport,
            // 伏击（2026-09-13 A2）：**面朝下打出**；翻开只有两条路 —— 真挨到伤害
            // （`RuleCore.ApplyDamage`）或**面朝下地出手攻击**（`RuleCore.DeclareAttack`：先翻开、**再补打这一记**）。
            // 🔴 **2026-10-20（`W58-AMBUSH` · 铁律 5 就地订正）**：本行原写「**窗口到期时**翻开
            //   （`RuleCore.RevealAmbush` / `ApplyDamage`）」—— **作废**：原版 `SetAmbush` 的 7 个调用点里
            //   没有一个在回合开始 ⇒ 「窗口到期自动揭示」不存在，`RuleCore.RevealAmbush` **已删除**。
            //   （本表这一条的作用不变：`FireTriggerAt(..., Ambush, …)` 要收得到 `Ambush:` 的正文。）
            KeywordTable.Ambush,
            // 🔴 典籍（2026-09-14 A4 批 4）：`Codex: <正文>` 的正文要收得下来，
            //    否则 `TriggerOps("codex")` **恒为 null** ⇒ 强行触发它（`Author of the Codex`）
            //    和「能量归零自动触发」**两条路都是空转**。
            // ⚠️ **收下来 ≠ 去掉那个条件**：`EffectText` 给 `Codex:` 的每个 op 挂了
            //    `ConditionKind = EnergyZero`（规则书 `:175`），**强制触发时要显式绕过**它
            //    （`RuleCore.BeginForcedTrigger`）—— 不绕就「等于没做」。
            KeywordTable.Codex,
            // ✅ 狂喜（2026-09-14）：`Ecstasy N: <正文>` 与裸写正文两种写法都要收 ——
            //    时机在 `RuleCore.Hurt`（生命降至 X 或以下未死）。
            KeywordTable.Ecstasy,
            // 🆕 2026-09-16 灵魂石能力（`N [Spirit Stone]: 正文`）—— 它**没有** `关键词:` 那种头
            //    （头是 `2 [spirit stone]`），正文收在 `CardDef.SpiritOps`、**不进** `TriggerOps`
            //    ⇒ 这张表放进它**不是**为了让 `AddTriggerOp` 收正文，而是为了让
            //    `EffectText.TryTriggerAbility` 的「关键词必须在 RoutableTriggers 里」那道闸放行：
            //    `Trigger the abilities requiring Spirit Stones of all your troops`（`ASH52 Cosmic Serpent`）
            //    要能解析出来。**消费点在 `EffectResolver.DoTriggerAbility` 里显式分支**
            //    （`kw == KeywordTable.SpiritStone` ⇒ 走 `SpiritOps`、且不付费）——
            //    没有那个分支的话，这里放行就等于「解析得出、结算空转」（本工程红线）。
            KeywordTable.SpiritStone,
            // 🆕 **2026-10-21（第十四会话 · `A1386` / `A1389`）：幸存者与献祭。**
            //
            // 🔴 **不登记时的实测后果**（写手当场跑出来的，不是推断）：拿一张
            //    `keywords = {"survivor 3", "Sacrifice: Gain +1 Attack"}` 的卡，
            //    `Card.TriggerOps("sacrifice")` **返回 `null`**（`Survivor:` 同理）
            //    ⇒ 卡面印着的那段正文**永远收不下来**，`RuleCore.CleanupDeaths` 里那两跳
            //    （`FireTriggerAlways(Sacrifice)` / `FireTriggerAlways(Survivor)`）**必然**走
            //    「没有正文」那一支 —— **只发 `EvtKind.Trigger`、不结算任何效果**
            //    ⇒ 表现层看得到触发动画、数值上什么都不发生（`A1389` 说的就是这件事）。
            //    ⚠️ 全池今天 **0 张卡**带这两个词 ⇒ **不可观测**，一有卡就被**静默吞**掉
            //    （`cards_engine.json` 1126 张整条记录文本扫 `survivor` / `sacrific` 均 0 命中）。
            //
            // 🔴 **消费点已经在位**（这也是「收得到」就该收的理由）：
            //    · 触发时机 = `RuleCore.CleanupDeaths` 的幸存者支路（原版 `CheckIfDead.c:152-165`
            //      → `CardScript.TriggerSacrifice` / `CardScript.UseSurvivor`）；
            //    · 那一支走的是 <see cref="RuleCore"/> 的 `FireTriggerAlways` —— 它在
            //      `u.FxOps(kw) != null` 时**转发给 `FireTriggerAt`**（有正文就结算）。
            //    ⇒ 收下正文之后**两半就同步了**（事件 + 数值），这正是 `A1389` 要的。
            //    ⚠️ 收下**不等于**去掉任何条件：`Survivor:` 的正文照旧只在
            //      `u.Survivor >= 1` 且被救回那一刻跑（条件在结算侧，不在解析侧）。
            //
            // ⚠️ **必须同时进 <see cref="BodyKeywords"/>**（本笔一并做掉了）——
            //    详见那一份里 `survivor` / `sacrifice` 那两行：不进的话
            //    `Rally: … . Survivor: …` 那种多 ability 卡面，`Survivor:` 那段会被**并进
            //    `Rally` 的正文**（`TriggerBodyAt` 靠 `StartsAnotherThing` → `IsBodyKeyword` 断句）
            //    —— 实测量到的读数写在那一份的注释里。
            KeywordTable.Survivor, KeywordTable.Sacrifice,
            // 🆕 2026-10-21（账 `A1566` ≡ `A1395①`）：**`landing` / `abouttoattack`** ——
            //   1×1 对照 §上面那三条入表判据（`A1398` 那份 doc 里逐条写着）：
            //     ① **卡面确有 `<词>:` 写法** —— 两个词都是 **`AbilityTrigger`** 的成员
            //        （`Landing = 440` / `AboutToAttack = 280`），而 ability 是**带正文**的
            //        ⇒ 卡面写 `Landing: <正文>` / `About To Attack: <正文>`，
            //        body 就是**效果文本**（判据 ③ 也成立）。
            //     ② **原版里有触发时机** —— 由本表决定的正是「引擎会不会在某个时机调它的正文」：
            //        · `landing`  → `RuleCore.OpenDropPod` 那一跳（`FireTriggerAlways`）；
            //        · `abouttoattack` → `RuleCore.DeclareAttack` 的「取消这一记」那一支
            //          （`FireTriggerAt`，见 `A1258`）。
            //   🔴 **不入表的实测后果**（与 `survivor` / `sacrifice` 当年**逐字同形**）：
            //      `Card.TriggerOps("landing")` 返回 `null` ⇒ 卡面印着的那段正文
            //      **永远收不下来**，`FireTriggerAlways` 必走「没有正文」那一支
            //      ⇒ 只发 `EvtKind.Trigger`、不结算任何效果（**静默**）。
            //   ⚠️ 全池今天 **0 张卡**带这两个词（现扫 `landing` / `abouttoattack` /
            //      `about to attack` 各 0 命中）⇒ **不可观测、也不改动任何现有解析**；
            //      一有卡就会被静默吞掉，所以先接上（铁律 11）。
            //   ⚠️ **`AboutToAttackSpaced` 那一格是【另一种拼法】、不是第三个词** ——
            //      理由写在它自己的 doc 里（`AddTriggerOp` 的 head 不走 `Normalize`）。
            KeywordTable.Landing,
            KeywordTable.AboutToAttack, KeywordTable.AboutToAttackSpaced,
            // 🆕 2026-10-21（引擎线 `T03·b`）：**花光法力（`SpentAllMana:`）** —— 正文要收得下来，
            //   否则 `FireTriggerAt(..., SpentAllMana, …)` 恒走「没有正文」那一支（只发事件、静默）。
            //   ⚠️ 全池今天 **0 张卡**带这个词 ⇒ 不可观测、不改动任何现有解析（铁律 11 先接上）。
            KeywordTable.SpentAllMana, KeywordTable.Requiem };   // 🆕 2026-10-30（`B100_F4`）：安魂（`Requiem:`，触发 430）—— 与上面那一族同形（触发 id ＋ 可选的「词: 正文」）。不入表 ⇒ `TriggerOps("requiem")` **恒 null** ⇒ `ResolveTriggerRequiem`（`RuleCore.cs:14340`）里那句 `FireTriggerAt(..., KeywordTable.Requiem, …)` 必走「没有正文」那一支 ⇒ **430 连 `EvtKind.Trigger` 都不发**（435「别人看见」那一半照旧广播）。判据/两层语义 → `Requiem` 常量的 doc；全池 0 张卡带它（现扫 0 命中）⇒ 不改动任何现有解析。⚠️ 本行是「同一行内追加」：⛔ 别为了好看把它拆成多行（本文件下游有账落点，插行 = 行号漂移）。

        // ==================================================================
        //  狂喜 X 的**阈值 X**（2026-09-14）
        // ==================================================================

        /// <summary>从 `Ecstasy 2:` 那个**触发前缀**里剥下来的数（`AddTriggerOp` 填）。`0` = 没捡到。</summary>
        int _ecstasyN;
        /// <summary>缓存算好的阈值。`0` = 还没算过。</summary>
        int _ecstasyX;

        /// <summary>
        /// **狂喜的阈值 X** —— `RuleCore.Hurt` 判「生命降至 X 或以下」用它。
        ///
        /// 🔴 **取数有三档，优先级从高到低**（取数逻辑**只此一处**，别让结算层各取各的）：
        ///   ① **卡面正文里印的那个数**（正则 `ecstasy (\d+)`）—— **最终真相**。
        ///      实测 `Terminator` 卡面印 `Ecstasy 2`，而卡表 `keywords` 里是**裸 `Ecstasy`**
        ///      （值会被当成 1）⇒ 只读卡表会**静默用错阈值**。
        ///   ② `AddTriggerOp` 从 `Ecstasy 2:` 那个**触发前缀**里剥下来的数。
        ///   ③ 卡表 `keywords` 的值（`KwValue`）—— **兜底**，没写数字就是 1。
        ///
        /// ⚠️ 卡图核对（铁律 7，2026-09-14 派子代理逐张读过）：
        ///    `Emperor_s Children/3部队/Warpforge_22_Terminator.png` 印 `Ecstasy 2:` ·
        ///    `Warpforge_31_Chaos-Rhino.png` 印 `Ecstasy 5:` ·
        ///    `Warpforge_39_Maulerfiend.png` 印 `Ecstasy 5:`。
        ///    ⚠️ **2026-10-11 就地订正（铁律 5）**：这句原来接着写「（而 `Maulerfiend` 的 `keywords`
        ///    里**根本没有 Ecstasy** —— 它的正文写在 `desc` 里，由 `CollectBareKeywordBody` 收）」
        ///    —— **两句都不成立**（现核 `cards_engine.json`）：`EC39 Maulerfiend` 的
        ///    `keywords` 现读 **`['Ecstasy 5']`**（有它）；而它的正文（`desc` =
        ///    `Ecstasy 5: Double this troop's [Melee] and [Ranged].`）走的是 **`AddTriggerOp`**
        ///    那条路（头 `ecstasy 5` → `StripParamSuffix` → `ecstasy`），**不是**裸写路。
        ///    ⛔ 拿 `CollectBareKeywordBody` 去查它一定会找不到 —— 那条路对它早就 `return` 了。
        ///    ⚠️ **裸写路今天真正收的是 `EC31 Chaos Rhino`**（`keywords = ['Ecstasy 5']`，
        ///    而 `desc` = `Deploy a random Emperor's Children Infantry that costs 3 or less`
        ///    —— `desc` 里**没有** `Ecstasy:` 头）⇒ 本表收「裸写」那一半的说法对它才成立。
        /// </summary>
        public int EcstasyX
        {
            get
            {
                if (_ecstasyX > 0) return _ecstasyX;
                int x = 0;
                var m = System.Text.RegularExpressions.Regex.Match(
                    Desc ?? "", @"ecstasy\s+(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (m.Success) x = int.Parse(m.Groups[1].Value);
                if (x <= 0) x = _ecstasyN;
                if (x <= 0) x = KwValue(KeywordTable.Ecstasy);
                _ecstasyX = x > 0 ? x : 1;
                return _ecstasyX;
            }
        }

        /// <summary>`Ecstasy 2` → 组 1 = `ecstasy`、组 2 = `2`。见 <see cref="AddTriggerOp"/>。</summary>
        static readonly System.Text.RegularExpressions.Regex ReTriggerHead =
            new System.Text.RegularExpressions.Regex(@"^([a-z][a-z ]*?)\s+(\d+)$");

        /// <summary>
        /// **本来就带数值参数的触发词**。目前只有 `ecstasy`（`Ecstasy X` 的 X 是规则参数）。
        /// ⚠️ **别随手加** —— 加进去就等于允许 `Rally 2:` 那种**不该有参数**的写法被静默收下。
        /// </summary>
        public static bool IsParamTrigger(string name)
        {
            return name == KeywordTable.Ecstasy;
        }

        /// <summary>`head` 是不是「整词就是一个可路由触发名」（**不**做前缀匹配 —— 见 `AddTriggerOp` 的说明）。</summary>
        static bool IsRoutableTrigger(string head)
        {
            foreach (string t in RoutableTriggers) if (t == head) return true;
            return false;
        }

        /// <summary>
        /// **带正文**的触发关键词 —— 卡面写 `关键词: &lt;效果&gt;` 时正文挂在冒号后。
        /// 这个名单决定「**没有 `关键词:` 前缀**时，整条 `desc` 该算谁的正文」
        /// （见 <see cref="CollectBareKeywordBody"/>）。
        ///
        /// 🔴 **2026-10-10（第十四会话 · `A1398`）：本表 ⊆ <see cref="RoutableTriggers"/>，
        ///    入表判据与 `RoutableTriggers` **同一份**（三条同时成立，逐词依据写在那一份的 doc 里，
        ///    ⛔ 别在这里抄第二份）—— 本表是它的**真子集**，唯一的例外是
        ///    `spiritstone`（可路由，但正文不走 `TriggerOps`，见那一格的注释）。
        ///    ⚠️ **本表比 `RoutableTriggers`【更危险】**：多一个词会连带改
        ///    <see cref="CollectBareKeywordBody"/> 的「带正文关键词**唯一**才敢认」那道闸
        ///    ⇒ 实测只把 `talent` 补进来就会让 4 张卡的 `duty`/`slay`/`agenda`/`strike` 正文**整条消失**，
        ///    47 词全灌进来会翻 **187 张**（读数与逐词结论见 `RoutableTriggers` 的 doc）。
        ///
        /// ⚠️ **`remnant` / `destroyer` / `swarm` / `tide` / `companion` / `synapse` 不在这里** ——
        ///    它们的效果**不是卡面正文**（是规则写死的机制，或者带的是数字/卡名，
        ///    如 `Tide 2` / `Companion 2: Missile Drone`），拿整条 desc 当它们的正文会张冠李戴。
        /// </summary>
        public static readonly string[] BodyKeywords = {
            KeywordTable.Rally, KeywordTable.Strike, KeywordTable.Slay,
            KeywordTable.Backlash, KeywordTable.Penitence, KeywordTable.Mob,
            KeywordTable.Regiment, KeywordTable.Cruelty, KeywordTable.Artifice,
            KeywordTable.Agenda, KeywordTable.Ferocity, KeywordTable.Pray,
            KeywordTable.Duty, KeywordTable.Uprising, KeywordTable.Teleport,
            KeywordTable.Stimulation, KeywordTable.Ambush,
            // 🔴 典籍（2026-09-14 A5）：`Codex` **漏在这儿**了 —— 它 2026-09-14 A4 批 4
            //    刚进 `RoutableTriggers`，但没进 `BodyKeywords` ⇒ **卡面裸写正文的 10 张
            //    Ultramarines**（`Epistolary Librarian` / `Inceptor Sergeant` / `Primaris Chaplain` /
            //    `Primaris Judiciar` / `Primaris Techmarine` / `Sergeant Telion` / `Sergeant Allectius` /
            //    `Redemptor Dreadnought` / `Stormtalon` / `Predator Annihilator`）
            //    `TriggerOps("codex")` **恒为 null** ⇒ 效果静默不发生、`Author of the Codex` 对它们空转。
            //    ✅ 实测口径（不是抄文档）：`cards_engine.json` 里声明 `Codex` 的 20 张中，
            //    `desc` **无前缀**的正好 10 张（其余 10 张写的是 `Codex:` / `[Codex]` 前缀，
            //    走 `AddTriggerOp` 那条路）。⚠️ 文档原写「9 张」**漏了 `Sergeant Allectius`**（已更正）。
            //    🔴 **2026-10-18（`A1976`）现读订正（铁律 5）—— 上面两个数都已过期**：
            //    `desc` 含 `\bCodex\b` 的 **29 张**（现算，判据 = 上面的 grep）；其中 `desc`
            //    **无 `Codex:` / `[Codex]` 前缀**的 **5 张** = `40667e34…` / `UM40` / `UM35` /
            //    `UM113` / `UM73`（其余 24 张带前缀）。⇒ **本条要兜的是这 5 张**（不再是最初那 10 张）；
            //    另 `keywords` 列含 `Codex` 的 31 张（那是 `RoutableTriggers` 那条路，与本条不冲突）。
            //    ⛔ 这两个数别写死成判据 —— 现读口径：`re.search(r'\bCodex\b', desc)` 与
            //    `not re.search(r'(?i)(codex\s*:|\[codex\])', desc)`。
            KeywordTable.Codex,
            // ✅ 狂喜（2026-09-14）：`Chaos Rhino` 那种**正文裸写在 `desc` 里**的写法靠这一条收
            //    （它的 `keywords` 里只有 `Ecstasy 5`，没有 `Ecstasy:` 前缀的正文）。
            KeywordTable.Ecstasy,
            // ✅ **幸存者 / 献祭（2026-10-21 · 第十四会话 · `A1386` / `A1389`）** —— 和 `Ecstasy`
            //    一样是「**裸数值 trait ＋ 可选的 `词: 正文`**」两用词，所以两个名单**都要进**。
            //
            // 🔴 **不进本表的实测后果**（写手当场跑出来的读数，`D:/tmp/wf_sursac/probe`）：
            //    一张 `Desc = "Rally: Deal 3 damage to an enemy. Survivor: Gain +2 Attack"`
            //    的卡，`TriggerText("rally")` 实得
            //    **`"Deal 3 damage to an enemy. Survivor: Gain +2 Attack"`**、
            //    `TriggerOps("rally")` 实得 **[2] `{deal}` `{gain|+2 attack}`**
            //    —— 即 **`Rally` 把 `Survivor:` 那半段静默吞并了**
            //    （`TriggerBodyAt` 往后并句时靠 <see cref="StartsAnotherThing"/> →
            //     `IsBodyKeyword` 决定在哪停；`survivor` 不在本表 ⇒ 它不停）。
            //    ⇒ 那张卡会**白白多拿 +2 攻**，而 `survivor` 自己也未必拿得到（两处各说各话）。
            //    ⚠️ 这不是「修 `A1386` 才引入的」—— 今天就已经这样（`Rally:` 后面跟任何一个
            //       **可路由但不带正文**的词都会漏）；只是因为 `survivor` / `sacrifice`
            //       这两个词今天池里 0 张卡用，才没显形。
            //
            // ⚠️ **代价（如实记）**：本表还喂 <see cref="CollectBareKeywordBody"/> 的
            //    「带正文关键词**唯一**才敢认」那道闸 —— 进了本表之后，一张
            //    `keywords = {"Survivor 3"}` 且 `desc` 是裸写正文的卡，会被认成「`desc` 就是
            //    `survivor` 的正文」。**这是本表所有成员共有的既有取舍**（`Ecstasy` 同理），
            //    今天池里 0 张卡命中；真要收紧得改那道闸本身，⛔ 不在本笔范围。
            KeywordTable.Survivor, KeywordTable.Sacrifice,
            // 🆕 2026-10-21（账 `A1566` ≡ `A1395①`）：**`landing` / `abouttoattack`**
            //   —— 与 `survivor` / `sacrifice` 同族（**触发 id ＋ 可选的 `词: 正文`** 两用词）
            //   ⇒ 两个名单都要进。判据、原版出处、两种拼法 → 各自常量的 doc，别在这里抄第二份。
            //   🔴 **不进本表的实测后果**：`Rally: … . Landing: …` 那种多 ability 卡面，
            //      `Landing:` 那段会被 **`Rally` 静默吞并**（`TriggerBodyAt` 往后并句时靠
            //      `StartsAnotherThing` → `IsBodyKeywordHead` 决定在哪停）。
            //   ⚠️ 全池今天 0 张卡带它们（现扫 0 命中）⇒ 不改动任何现有解析结果。
            KeywordTable.Landing,
            KeywordTable.AboutToAttack, KeywordTable.AboutToAttackSpaced,
            // 🆕 2026-10-21（引擎线 `T03·b`）：**`spentallmana`** —— 与 `landing` / `abouttoattack`
            //   **同一族**（触发 id ＋ 可选的 `词: 正文` 两用词）⇒ 两个名单都进，否则
            //   `Skirmish. SpentAllMana: …` 那种多 ability 卡面会被上一条**静默吞并**。
            //   ⚠️ 全池今天 0 张卡带它 ⇒ 不改动任何现有解析。
            KeywordTable.SpentAllMana, KeywordTable.Requiem,   // 🆕 2026-10-30（`B100_F4`）：安魂（触发 id ＋ 可选的「词: 正文」两用词）⇒ 与 `landing` / `abouttoattack` / `spentallmana` **同族**，两个名单都要进。不进本表 ⇒ `Rally: …. Requiem: …` 那种多 ability 卡面里 `Requiem:` 那段会被上一条**静默吞并**（`TriggerBodyAt` 靠 `StartsAnotherThing` → `IsBodyKeywordHead` 断句）。⚠️ 全池 0 张卡带它 ⇒ 不改动任何现有解析。判据 → `Requiem` 常量的 doc。⚠️ 同一行内追加，⛔ 别拆成多行（插行 = 下游账落点漂移）。
        };

        /// <summary>
        /// 触发关键词 → 正文解析出来的 op。**没有就是 null**（调用方要判）。
        ///
        /// 🔴 **为什么要有这个东西**（2026-09-13 第三十一轮）：原来触发式效果**只**走
        /// <see cref="EffectSpec"/> 那个**封闭文法**（只有 Damage / Heal / Draw），
        /// 而原版卡面写的是 `Rally: Stun an enemy` / `Strike: Return this troop to your hand`
        /// —— 于是**89 张卡**「`keywords` 里登记了触发、正文却解析不出来」：
        /// 卡面标 `*`、打起来**静默不动**。
        ///
        /// 现在正文交给 <see cref="EffectText"/>（**战术卡用的同一个解析器**）——
        /// 卡面本来就是同一套语法，没有理由分两条路。
        /// 两个来源都收：① `Desc`（卡面原文，**优先**）② `keywords` 里带触发前缀的条目
        /// （有 35 张卡只在 `keywords` 里写了正文，`Desc` 里没有）。
        /// </summary>
        readonly Dictionary<string, List<EffectOp>> _triggerOps =
            new Dictionary<string, List<EffectOp>>();

        /// <summary>这个触发关键词的正文 op。**没有返回 null**（不是空列表 —— 调用方要能区分）。</summary>
        public IReadOnlyList<EffectOp> TriggerOps(string keyword)
        {
            List<EffectOp> v;
            return (keyword != null && _triggerOps.TryGetValue(keyword, out v)) ? v : null;
        }

        /// <summary>原版 `CardAbility.priority` 的**默认值** = `1`（`ActionPriority.Instant`）。
        /// 判据：`CardAbility__.ctor.c:5` 写 `+0x18 = 1`（不写就是 Instant）。</summary>
        public const int DefaultTriggerPriority = 1;

        /// <summary>
        /// 触发关键词 → **原版 `CardAbility.priority`**（`ActionPriority`：0 Player / 1 Instant /
        /// 2 Interrupt / 3 DelayedInstant）。**只存 != 1 的**（缺键 = <see cref="DefaultTriggerPriority"/>）。
        ///
        /// 🔴 **为什么是「按关键词」而不是「按 ability」**：原版 priority 是**逐 ability** 的
        /// （`CardAbility.priority` → `AbilityData+0x44` → `BattleManager.AddAutoActionToQueue` 分道），
        /// 而我们引擎今天按**关键词**路由触发正文（<see cref="TriggerOps"/> / `RuleCore.FireTriggerAt`）
        /// ⇒ 数据层把「该关键词那条 ability 的 priority」落成一行
        /// （`cards_engine.json` 的 `triggerPriority: [{keyword, priority}]`，v13 起）。
        ///
        /// 判据：`资料/普查产出_1021/W61_引擎线_T03c批B判据.md` §2.1 / §2.2 / §2.6（第一权威 = 全量反编译）。
        /// ⚠️ **本批只落数据、零行为变化** —— 读点（四道队列）在 `Core/ActionQueue.cs`，接线另批；
        /// 今天全池只有 **4 张卡**有非默认值（`ASH53` spiritstone 3 · `SAU13`/`SAU70` artifice 3 ·
        /// `UM37` codex 3）。
        /// </summary>
        readonly Dictionary<string, int> _triggerPriority =
            new Dictionary<string, int>(System.StringComparer.Ordinal);

        /// <summary>这个触发关键词的**原版 priority**。没有登记 ⇒ <see cref="DefaultTriggerPriority"/>（1 = Instant）。
        /// 🔴 **⛔ 别拿它当「这个触发会不会结算」的判据** —— 那个看 <see cref="TriggerOps"/>。</summary>
        public int TriggerPriority(string keyword)
        {
            int v;
            return (keyword != null && _triggerPriority.TryGetValue(keyword, out v))
                 ? v : DefaultTriggerPriority;
        }

        // ==================================================================
        //  🔴🆕 v18（2026-10-23 · 引擎线 `P1·①`）：原版 `AbilityTrigger` **名** → `CardAbility.priority`
        // ==================================================================
        // **为什么另开一本字典（⛔ 不是把上面那张补几个键）**：上面 `_triggerPriority` 的键 =
        //   **引擎侧触发关键词**（`artifice` / `codex` / `spiritstone` … 21 个，生成器
        //   `ABILITY_TRIGGER_KEYWORD`），只覆盖「引擎按关键词路由正文」的那一族；
        //   而 `WhenEvent`（`When a friendly unit dies, …`）/ `ResolveAtTurn` / 打出族
        //   **没有关键词**（正文走 `Desc` / `ResolveAtTurn`）—— 它们手上唯一的名字是
        //   **原版 `AbilityTrigger` 枚举名**（`OtherUnitDeath` / `TurnStartPlayer` /
        //   `FollowUpResolution` / `OnCollectQuestPoints` …，与 `abilityContext`（v14）同一套主键）。
        //   ⇒ 两套主键**不是一套词**，混进同一列会让 `TriggerPriority(keyword)` 的语义分叉。
        //
        // 判据（与 `_triggerPriority` **共用同一条**，⛔ 不重写一份）：
        //   · 原版 `CardAbility.priority`（`ActionPriority`：0 Player / 1 Instant / 2 Interrupt /
        //     3 DelayedInstant），**默认 1**（`CardAbility__.ctor.c:5`）⇒ 缺键 = 1；
        //   · 分道 / 消费序 → `资料/普查产出_1021/W61_引擎线_T03c批B判据.md` §2.2 / §2.3；
        //   · 补这一半的原因 → `资料/普查产出_1023c/引擎深审A_规则语义.md` P1·1。
        // 数据形状（`cards_engine.json` v18 的 `abilityTriggerPriority` 列）：
        //   `[{"trigger":695, "name":"OnCollectQuestPoints", "priority":2}]`（**只落 != 1 的**）。
        // 现读（2026-10-23 · 池内 1,127 张）：**7 条 / 7 张**，其中 3 条是这一列新增
        //   （`DA12` OnCollectQuestPoints=2 · `BL72` UnitReceivesMarkOfChaos=2 ·
        //    `DA14` FollowUpResolution=0）。
        // 消费点 = `ActionPump.ListenerLane(card, triggerName)`（监听器 / 常驻 / 部署 / 信仰那一族）。

        /// <summary>v18：一行「原版 trigger 名 → priority」。
        /// `Trigger`（数值）与 `Name`（`AbilityTrigger` 枚举名）都由生成器落；
        /// 消费端按 <see cref="Name"/> 查（大小写不敏感）。</summary>
        public sealed class AbilityTriggerPrioritySpec
        {
            /// <summary>原版 `CardAbility.trigger`（`AbilityTrigger` 枚举数值；`-1` = 生成器读不到）。</summary>
            public int Trigger = -1;
            /// <summary>原版 `AbilityTrigger` **枚举名**（唯一按键）。</summary>
            public string Name;
            /// <summary>原版 `CardAbility.priority`（0..3）；`-1` = 缺键/坏值（入口已丢弃，不会走到这）。</summary>
            public int Priority = -1;
        }

        readonly Dictionary<string, int> _abilityTriggerPriority =
            new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);

        /// <summary>这一列**来自 v18 卡表**的正面信号（只有 `CardDatabase.Parse` 知道）。
        /// `false` = 旧表（&lt; v18）⇒ 访问器一律回默认 1（= 改前行为，⛔ 不是「这张卡没有 priority」的新知识）。</summary>
        public bool AbilityTriggerPrioritiesVersioned { get; private set; }

        /// <summary>这个**原版 `AbilityTrigger` 名**的 priority（0 Player / 1 Instant / 2 Interrupt /
        /// 3 DelayedInstant）。没有登记 / 认不出 ⇒ <see cref="DefaultTriggerPriority"/>（1 = Instant，
        /// 与 <see cref="TriggerPriority(string)"/> 同一条缺省契约）。
        /// 🔴 **⛔ 别拿它当「这个触发会不会结算」的判据** —— 那个看 `TriggerOps` / `WhenTriggers`。</summary>
        public int AbilityTriggerPriority(string triggerName)
        {
            int v;
            return (!string.IsNullOrEmpty(triggerName) && _abilityTriggerPriority.TryGetValue(triggerName, out v))
                 ? v : DefaultTriggerPriority;
        }

        /// <summary>这张卡**落下来的**「原版 trigger 名 → priority」条目（**只有 != 1 的**）。
        /// ⚠️ 只读视图；消费一律走 <see cref="AbilityTriggerPriority(string)"/>（那条带缺省契约）。
        /// 自检/对账用它扫全池（例：`RuleEngineTest.W67T1` 的逐条清单）。</summary>
        public IReadOnlyDictionary<string, int> AbilityTriggerPriorities { get { return _abilityTriggerPriority; } }

        // ── 原版 `AbilityTrigger` 枚举名 → 数值（**转写**，判据在下面） ──────────────────────
        // 🔴 **来源 = `d:/2/Warpforge_code/Scripts/Assembly-CSharp/AbilityTrigger.cs`（97 条，逐个照抄）**。
        //   为什么要抄一份：引擎里**没有**这个枚举的 C# 类型可用（那份桩在 `d:/2`，不在 `Assets/`），
        //   而 `EmitCardTrigger` 手上拿的是**名字**、`_abilityTriggers` 里存的是**数值**。
        //   ⚠️ 抄漏 = 那个名字查不到 ⇒ 闸退回「只看动画行」（= 改前行为，静默少发）⇒
        //      `RuleEngineTest.W67T3` 会把引擎真会用到的那批名字逐个钉一遍。
        static readonly Dictionary<string, int> AbilityTriggerNumberOfName =
            new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase)
        {
            {"ThisCardPlayed", 0}, {"OtherCardPlayed", 10}, {"PlayedThirdCardInTurn", 15},
            {"WhileInPlay", 20}, {"TurnStart", 30}, {"TurnStartPlayer", 31},
            {"TurnEnd", 40}, {"TurnBeforeEnd", 41}, {"Courtesy", 43}, {"Resolution", 45},
            {"Talent", 46}, {"UnitAttack", 50}, {"UnitDamaged", 60}, {"UnitHealed", 70},
            {"ThisUnitDeath", 80}, {"Unstable", 81}, {"OtherUnitDeath", 90}, {"Growth", 100},
            {"HeroDefenseBonus", 110}, {"Slay", 120}, {"Rage", 130}, {"Codex", 145},
            {"TurnSetup", 155}, {"TurnStarted", 160}, {"UnitDeathByPoison", 170},
            {"UnitDeathAttacking", 175}, {"UnitDeathByAbility", 180}, {"UnitDamagedByAbility", 185},
            {"UnitDamagedByAttack", 187}, {"OtherUnitSummoned", 190}, {"ThisUnitSummoned", 195},
            {"TriggerOnceIfBoardCriteria", 200}, {"CardCreatedInHand", 210}, {"Sacrifice", 220},
            {"OtherCardSacrifice", 225}, {"Relentless", 230}, {"WhileInPlayVariable", 240},
            {"Pack", 245}, {"ThisCardDrawnAsTrap", 250}, {"OtherCardDrawn", 260},
            {"TrapResolved", 270}, {"AboutToAttack", 280}, {"UnitPoisoned", 290},
            {"UnitStunned", 291}, {"Mob", 300}, {"Regiment", 301}, {"ThisUnitAbilityUsed", 400},
            {"FollowUpResolution", 410}, {"Survivor", 420}, {"SurvivorSpent", 422},
            {"Requiem", 430}, {"OtherCardRequiem", 435}, {"Landing", 440},
            {"OtherCardLanding", 450}, {"OtherCardSpiritStone", 455}, {"Mutated", 460},
            {"CardReturnedToHand", 470}, {"CardReturnedToDeck", 480}, {"QuestTriggered", 490},
            {"TriggerEnchantment", 500}, {"UnitReceivesMarkOfChaos", 510},
            {"UnitReceivesMarkerlight", 515}, {"UnitReceivesHuntMark", 520}, {"Support", 550},
            {"Artifice", 560}, {"Reanimated", 570}, {"Strike", 580}, {"Combo", 590},
            {"UseSpiritStone", 600}, {"UseFaith", 605}, {"OnCollectSpiritStone", 610},
            {"TriggeredSwarm", 620}, {"TriggeredSynapse", 630}, {"EarnedSkull", 640},
            {"SpentAllMana", 641}, {"OtherCardMob", 645}, {"OtherCardRegiment", 646},
            {"UnitLoseStealth", 647}, {"TriggeredCodex", 650}, {"Pray", 655},
            {"TriggeredPray", 660}, {"TriggeredDuty", 661}, {"Duty", 662},
            {"OnCollectFaith", 665}, {"Ambush", 670}, {"Uprising", 680}, {"Teleport", 690},
            {"OnCollectQuestPoints", 695}, {"OnSecretCreated", 700}, {"OnSabotageCreated", 701},
            {"Agenda", 705}, {"Stimulation", 710}, {"Ecstasy", 715}, {"Cruelty", 720},
            {"Ferocity", 725}, {"TriggeredFerocity", 726}, {"Oath", 730},
        };

        /// <summary>原版 `AbilityTrigger` 名 → 数值；认不出 ⇒ `-1`（⛔ 不猜 0 = `ThisCardPlayed`）。</summary>
        public static int AbilityTriggerNumber(string triggerName)
        {
            int n;
            return (!string.IsNullOrEmpty(triggerName) && AbilityTriggerNumberOfName.TryGetValue(triggerName, out n))
                 ? n : -1;
        }

        /// <summary><c>1</c> = 这张卡有 `trigger == <paramref name="triggerName"/>` 的 ability；
        /// <c>0</c> = **明确没有**；<c>-1</c> = **未知**（旧卡表 / 认不出这个名字）。
        ///
        /// <para>🔴🆕 2026-10-23（引擎线 `P1·③`）：它是 `EmitCardTrigger` 那道「有没有东西可播」闸的
        /// **真值判据**（原版 `RawCardScript.HasAbilityType` → `RawCardScript__HasAbilityType.c:16-38`）。
        /// 与 <see cref="HasAnimTrigger"/> 的分工：那个问「**有没有动画行**」，这个问「**有没有这条 ability**」
        /// —— 两者**不等价**（现读 410 缺 6 张、31 缺 4 张、30 缺 2 张：有 ability、没有动画行）。</para>
        /// </summary>
        public int AbilityTriggerPresence(string triggerName)
        {
            int n = AbilityTriggerNumber(triggerName);
            if (n < 0) return -1;                 // 认不出名字 ⇒ 未知（⛔ 不猜）
            return AbilityTriggerPresence(n);
        }

        // ==================================================================
        //  🆕 2026-10-22（引擎线 `W63` · `T03·c/d`）：原版 `CardAbility.abilityContext`
        // ==================================================================
        //
        // **它是什么**：这一条 ability 的**载体（`thisCard`）此刻必须待在哪个区域**。
        //   · 字段 = `CardAbility.abilityContext // +0x14`
        //     （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/CardAbility.cs:10`；
        //      枚举 = 同目录 `AbilityContext.cs:1-9`）；
        //   · 原版只在**一处**判它：`CardAbility__CanTriggerAbility` 里经
        //     `CardAbility__IsRightContext` 判一次（`d:/2/tools/decomp_full/CardAbility__IsRightContext.c`）；
        //   · 时机 = **广播那一刻 / 入队之前**（`RawCardScript__TriggerAbilities.c:108,207`）
        //     ⇒ ⛔ **不是「出队时」判**（出队那道另有一格：
        //     `BattleAction.checkIfCasterStillInPlay // +0xD0`）。
        //
        // **六档取值**（判据 = `CardAbility__IsRightContext.c` 逐句，见
        // <see cref="AbilityContextOfTrigger"/> 的 doc）：
        //   · 0  `Play`              —— 活着在场（`IsInPlay` 且没有待死伤害、且不是残骸）；
        //   · 10 `Hand`              —— 在手；
        //   · 20 `Deck`              —— 在牌库（`inDeck(0)` / `inDeckDrawing(16)`）；
        //   · 30 `Cemetery`          —— 在墓地（`cardState == 6`）；
        //   · 40 `InPlayOrDying`     —— 在棋盘，**含状态 5「待死」**；
        //   · 50 `InPlayOrCementery` —— 在场**或**墓地，🔴 **不含状态 5「待死」**。
        //   ⇒ **40 与 50 不等价**（40 含待死、50 不含），⛔ 别把两档合并成一个判据。
        //
        // **不是所有触发都读它**（`CardAbility__CanTriggerAbility.c:69-95`）：
        //   trigger ∈ **{0 `ThisCardPlayed` · 80 `ThisUnitDeath` · 145 `Codex` · 220 `Sacrifice` ·
        //   500 `TriggerEnchantment`}** 整段**跳过**这一格（这几族**不判上下文**）；
        //   600/605（`UseSpiritStone` / `UseFaith`）在余额判定**之前**显式检查（`:85-124`）；
        //   其余走 `:126` 兜底。⇒ **数据侧全量落，消费端照这张 skip 表** ——
        //   ⛔ 别拿「这一行没有 context」当「这张卡不用判」。
        //
        // **数据形状**（`cards_engine.json` v14，每卡一列数组）：
        //   `[{"trigger":50,"name":"UnitAttack","context":0}]`
        //   `[{"trigger":580,"name":"Strike","keyword":"strike","context":40}]`
        //   · `name` = 原版 `AbilityTrigger` **枚举名**；`trigger` = 同一枚举的**数值**；
        //   · `keyword` = **引擎侧触发关键词**（`KeywordTable.*`，小写），**只在生成器的
        //     `ABILITY_TRIGGER_KEYWORD` 有映射时出现** —— ⛔ 只按 `keyword` 落会漏掉
        //     `UnitAttack` 这一族（恰恰是 `W63` 点名要修的那 5 张卡）；
        //   · **只落 `context != 0` 的行**（0 = 绝大多数，缺行与写 0 语义相同）。
        //
        // 🔴 **`-1` = 未知**（旧表 / 这张卡没有对应 ability / 生成器还没落这一列）——
        //   ⛔ **不是 `Play(0)`**：`0` 是**合法取值**（「必须活着在场」），把「未知」读成 0 会把
        //   **死亡族 / 墓地族**的触发**静默掐死**。消费端拿到 <see cref="AbilityContextUnknown"/>
        //   时**回退旧口径**（`QueuedAction.RequireActorInPlay` 那一套）并出声，⛔ 不许自己挑一档。
        //
        // 🔴🆕 **「缺行 = `Play(0)`」的两个前提**（2026-10-24 · 执行代理 `E8` · 判据
        //   `资料/普查产出_1024c/A2_引擎战斗判据总表.md` Q3 §4）：消费端要补 0 时**必须同时**满足
        //   ① 本列来自 v14（<see cref="AbilityContextsVersioned"/>）；
        //   ② 这张卡**确实有**这条 trigger 的 ability（<see cref="AbilityTriggerPresence(int)"/> == `1`，
        //      v17 列）。少 ② 就是「给一条不存在的 ability 编 `Play(0)`」——
        //      生成器只落非 0 的前提是**那一行本来存在**。
        //   唯一实现 = `RuleCore.AbilityContextOfAbilityV14`（`Core/ActionPump.cs`），⛔ 别在别处另写。
        //
        // 判据报告 → `资料/普查产出_1022/W63_abilityContext_施工简报.md` §1/§3/§4。

        /// <summary>原版 `AbilityContext.Play` = `0`：**载体必须活着在场**
        /// （`IsInPlay` 且没有待死伤害、且不是残骸）。</summary>
        public const int AbilityContextPlay = 0;
        /// <summary>原版 `AbilityContext.Hand` = `10`：载体在**手牌**里。</summary>
        public const int AbilityContextHand = 10;
        /// <summary>原版 `AbilityContext.Deck` = `20`：载体在**牌库**里
        /// （`inDeck(0)` / `inDeckDrawing(16)`）。</summary>
        public const int AbilityContextDeck = 20;
        /// <summary>原版 `AbilityContext.Cemetery` = `30`：载体在**墓地**（`cardState == 6`）。</summary>
        public const int AbilityContextCemetery = 30;
        /// <summary>原版 `AbilityContext.InPlayOrDying` = `40`：载体在**棋盘**，🔴 **含状态 5「待死」**。
        /// ⚠️ 与 <see cref="AbilityContextInPlayOrCemetery"/>（50）**不等价** —— 50 不含待死。</summary>
        public const int AbilityContextInPlayOrDying = 40;
        /// <summary>原版 `AbilityContext.InPlayOrCementery` = `50`：载体**在场或墓地**
        /// （`IsInCemetery || IsInPlay`），🔴 **不含状态 5「待死」**（与 40 的差别就在这一格）。</summary>
        public const int AbilityContextInPlayOrCemetery = 50;
        /// <summary>**未知**（= `-1`）：旧卡表 / 这张卡没有对应 ability / 这一行没落。
        /// ⛔ **别当成 <see cref="AbilityContextPlay"/>（0）** —— 见上面那段注释的最后三条。</summary>
        public const int AbilityContextUnknown = -1;

        /// <summary>🆕 v14（2026-10-22 · 引擎线 `W63` · `T03·c/d`）：**一条 ability 的
        /// `abilityContext`**（原版 `CardAbility.abilityContext // +0x14`）。
        /// 六档语义 / skip 表 / `-1` 契约 → 上面那段注释（本节开头）。
        /// ⚠️ 字段名与 `cards_engine.json` 的列名**逐字一致**（生成器 → DTO → 本类三段同名）。</summary>
        public sealed class AbilityContextSpec
        {
            /// <summary>原版 `CardAbility.trigger`（`AbilityTrigger` 枚举**数值**）。
            /// `-1` = 这一行没落（数据缺陷 ⇒ `CardDatabase.MapAbilityContext` 已出声丢弃）。</summary>
            public int Trigger = -1;
            /// <summary>原版 `AbilityTrigger` **枚举名**（`UnitAttack` / `Strike` / `UseFaith` …）。
            /// 查找**大小写不敏感**（照 <see cref="HasAnimTrigger"/> 的写法）。</summary>
            public string Name;
            /// <summary>引擎侧触发关键词（`KeywordTable.*`，小写）；
            /// **只在生成器的 `ABILITY_TRIGGER_KEYWORD` 有映射时非空**（无映射 = `null`）。</summary>
            public string Keyword;
            /// <summary>原版 `AbilityContext` 数值：0/10/20/30/40/50 之一；
            /// <see cref="AbilityContextUnknown"/>（`-1`）= 未知。</summary>
            public int Context = AbilityContextUnknown;
        }

        /// <summary>这张卡全部**非 0** 的 `abilityContext` 行（原版顺序 = `cardAbilities` 数组序）。
        /// 空表 = 这张卡每条 ability 都是 `Play(0)`，或者生成器还没落这一列（见 <see cref="AbilityContextsVersioned"/>）——
        /// 两者在**本属性**上分不开，要区分就读 <see cref="AbilityContextsVersioned"/>。</summary>
        public IReadOnlyList<AbilityContextSpec> AbilityContexts { get { return _abilityContexts; } }

        /// <summary>🆕 v14：这张卡的 `abilityContext` 列**是不是来自 v14 卡表** ——
        /// `CardDatabase.Parse` 按表 `version` 置的**正面信号**。`false` = 旧表（&lt; v14）/
        /// 解析路径没接这一列。
        /// ⚠️ 它**只回答「表够不够新」**，**不参与** <see cref="AbilityContextOfTrigger"/> /
        /// <see cref="AbilityContextOfKeyword"/> 的判定（那两个是「查不到就是 -1」）。
        /// ⛔ 别把 `false` 读成「全池都是 Play(0)」—— 那正是 `CardDatabase.Parse` 的 `&lt; 14`
        /// 守卫**必须出声**的原因。</summary>
        public bool AbilityContextsVersioned { get; private set; }

        readonly List<AbilityContextSpec> _abilityContexts = new List<AbilityContextSpec>();

        /// <summary>按 `AbilityTrigger` **枚举名**查（**大小写不敏感**）。两本索引都是「后写覆盖」。</summary>
        readonly Dictionary<string, int> _abilityContextByTriggerName =
            new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);

        /// <summary>按**引擎触发关键词**查（`KeywordTable.*`）。⚠️ 只覆盖 53/159 行（有映射的那部分）。</summary>
        readonly Dictionary<string, int> _abilityContextByKeyword =
            new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// 这条触发（`AbilityTrigger` **枚举名**，大小写不敏感）的原版 **`abilityContext`**；
        /// 没登记 ⇒ <see cref="AbilityContextUnknown"/>（`-1`）。
        ///
        /// <para><b>六档</b>（判据 = `d:/2/tools/decomp_full/CardAbility__IsRightContext.c` 逐句）：
        /// <c>0 Play</c> = 活着在场 · <c>10 Hand</c> = 在手 · <c>20 Deck</c> = 在牌库 ·
        /// <c>30 Cemetery</c> = 在墓地（`cardState == 6`）·
        /// <c>40 InPlayOrDying</c> = 在棋盘、<b>含状态 5「待死」</b> ·
        /// <c>50 InPlayOrCementery</c> = 在场或墓地、<b>不含待死</b>。</para>
        ///
        /// <para>⚠️ <b>不是所有触发都该读它</b>：trigger
        /// <c>0 ThisCardPlayed</c> / <c>80 ThisUnitDeath</c> / <c>145 Codex</c> /
        /// <c>220 Sacrifice</c> / <c>500 TriggerEnchantment</c> 在原版 `CanTriggerAbility` 里
        /// <b>整段跳过</b>这一格（`CardAbility__CanTriggerAbility.c:69-95`）—— 消费端照 skip 表，
        /// ⛔ 别对这几族判上下文。</para>
        ///
        /// <para>🔴 <c>-1</c> = **未知**，⛔ 不是 `Play(0)`（0 是合法取值「必须活着在场」）——
        /// 拿到未知必须**回退旧口径**（`QueuedAction.RequireActorInPlay` 那一套）并出声。</para>
        /// </summary>
        public int AbilityContextOfTrigger(string name)
        {
            if (string.IsNullOrEmpty(name)) return AbilityContextUnknown;
            int v;
            return _abilityContextByTriggerName.TryGetValue(name, out v) ? v : AbilityContextUnknown;
        }

        /// <summary>
        /// 这条**引擎触发关键词**（`KeywordTable.*`）对应的原版 `abilityContext`；
        /// 没映射 / 没登记 ⇒ <see cref="AbilityContextUnknown"/>（`-1`）。
        ///
        /// <para>⚠️ 关键词只覆盖**有映射**的那部分 trigger（生成器 `ABILITY_TRIGGER_KEYWORD`，
        /// 2026-10-22 现读 53/159 行）—— **`UnitAttack` 一族没有关键词**，
        /// 必须走 <see cref="AbilityContextOfTrigger"/>，⛔ 别以为「关键词查不到 = 不用判」。</para>
        ///
        /// <para>🔴 `-1` 契约同 <see cref="AbilityContextOfTrigger"/>：未知 ≠ `Play(0)`。</para>
        /// </summary>
        public int AbilityContextOfKeyword(string kw)
        {
            if (string.IsNullOrEmpty(kw)) return AbilityContextUnknown;
            int v;
            return _abilityContextByKeyword.TryGetValue(kw, out v) ? v : AbilityContextUnknown;
        }


        // ==================================================================
        //  🆕 2026-10-22（引擎线 `W64` · 战斗审计 `B-16` 根因条）：原版**结构化条件**
        //  `TargetCriteria.conditionsFilter`（`UnitConditions` 枚举）
        // ==================================================================
        //
        // **它是什么**：原版「这一条能力的**条件从句**」不是文本，而是数据 ——
        //   `TargetCriteria.conditionsFilter`（`d:/2/Warpforge_code/Scripts/Assembly-CSharp/
        //   TargetCriteria.cs:53`）＋ `excludeCondition`（同文件 `:58`）。
        //   求值器 `d:/2/tools/decomp_full/FilterMethods__MeetsConditionCriteria.c`（390 行，逐值 switch），
        //   末段 `:384-389` 的语义是 **`exclude ? !match : match`**（唯一的取反处）。
        //   ⚠️ **桩里的形参名叫 `excludeTrait`，那是错的** —— 调用点
        //   `FilterMethods__CheckIfMeetsCriteria.c:298-300` 传的是 `TargetCriteria.excludeCondition`
        //   （`excludeTrait` 在 `+0x3c`，它给的是 `MeetsTraitCriteria`）。
        //
        // 🔴 **为什么要有这一列**：审计 `资料/普查产出_1022/W64_兜底审计_战斗.md` 的 `B-16` ——
        //   我们的条件判定整层走**文本正则**（`EffectText.ClassifyCondition`），`istype` / `foreach`
        //   直接判不了（`EffectResolver.cs:9768-9772` 那段 `return false`，`B-05` / `B-06`）。
        //   原版是数据，就按数据做。**本波只落数据 + 数据模型 + 探针**，消费端下一波才切；
        //   旧的正则这一波**不删**（行为零变化）。
        //
        // **数据形状**（`cards_engine.json` v15，每卡一列数组，**只落 `cond != 0` 的行**）：
        //   `[{"ab":0,"lg":-1,"role":"target","cond":220,"name":"dealtKillDmg","ex":1}]`
        //   `[{"ab":0,"lg":-1,"role":"count","cond":221,"name":"diedThisTurn","ex":0,
        //      "opt":0,"op":2,"refValue":1}]`
        //   · `ab` = `cardAbilities` 下标；`-1` = `activeAbility`；`-2` = `alternativeAbility`；
        //     **`-3` = 卡级**（`choicesDefinition` / `cardTargetCriteria` / `targetsAvailableCounter` /
        //     `nonTargetScoringCriteria[]` / `cardTargetScoringCriteria[]`）；
        //   · `lg` = 所在子数组下标（`abilityLogic` / 计分 criteria 数组）；`-1` = 直接挂在对象上；
        //   · `role` = 十个位置之一：`target` / `acting` / `count` / `multi` / `mult` /
        //     `avail` / `choice` / `cardtarget` / `nontarget` / `targetscore`
        //     （映射 → `工具/gen_cards_engine.py` 的 `CONDITION_ROLES`，⛔ 别在这里抄第二份）；
        //   · `cond` = `UnitConditions` **数值**（消费端按它判）；`name` = 枚举名（**只给人看**）；
        //   · `ex` = `excludeCondition`（`0/1`），语义是**取反**；
        //   · `count` 那一种另带 `opt`（`CountOptions`）`op`（`StatFilterOptions`）`refValue`（`referenceValue`）
        //     —— 没有这三格，「数出 N 个」在消费端读不出来。`multi` 那一种**没有查清**配套参数 ⇒ 不落。
        //   · 🆕 **v16**：`count` 行再带 **`countSet`**（被数集合 = 原版 `BoardCriteria.countCriteria`
        //     的 36 格 ＋ `BoardCriteria.playerTurn`）—— 没有它，「**数谁**」在消费端读不出来
        //     （`EC58` 的两条 `count` 行就是这么归不了位的）。逐字段语义 → <see cref="CountSetSpec"/>。
        //
        // 🔴 **`-1` = 未知**（旧表 / 生成器还没落这一列）—— **⛔ 不是「没有条件」**：
        //   「没有条件」是 <see cref="ConditionNone"/>（`0` = `UnitConditions.none`）。
        //   两者必须分开：把「未知」读成「没有条件」⇒ 条件从句被静默跳过（正是 `B-16` 的错法）。
        //   消费端拿到 `-1` 时**回退旧文本口径并出声**，⛔ 不许自己挑一档。
        //
        // ⚠️ **枚举名 ≠ 语义**（踩过的坑，判据 `d:/2/tools/decomp_full/`）：
        //   `cond = 220` 的枚举名是 `dealtKillDmg`，但实现是
        //   `FilterMethods__MeetsConditionCriteria.c:253-257` → `CardScript__EnoughPendingDamageToDie(card)`
        //   ⇒ 语义 = **「这条命已经救不回来了」**（不是「本回合造成过击杀伤害」）。
        //   同族语义已有实现可参照：`Data/AiTargets.cs` 的 `MeetsCondition`（**AI 评分那一路**，
        //   ⛔ 不是本列的消费者，别把两者混成一个入口）。

        /// <summary>原版 `UnitConditions.none` = `0`：**这一格没有条件**（无条件的哨兵）。
        /// ⚠️ 与 <see cref="ConditionUnknown"/>（`-1`，缺列/旧表）**不是一回事**。</summary>
        public const int ConditionNone = 0;

        /// <summary>**未知**（`-1`）：旧卡表（&lt; v15）/ 这张卡没有对应 ability / 生成器还没落这一列。
        /// 🔴 **⛔ 别当成 <see cref="ConditionNone"/>** —— 「未知」读成「没有条件」= 条件从句静默失效。</summary>
        public const int ConditionUnknown = -1;

        /// <summary>🆕 v15（2026-10-22 · 引擎线 `W64`）：**一条结构化条件**
        /// （原版 `TargetCriteria.conditionsFilter` ＋ `excludeCondition`）。
        /// 形状 / 十个位置 / `-1` 契约 → 本节开头那段注释（⛔ 别在这里抄第二份）。
        /// ⚠️ 字段名与 `cards_engine.json` 的列名**逐字一致**（生成器 → DTO → 本类三段同名）。</summary>
        public sealed class ConditionSpec
        {
            /// <summary>「JSON 里没有 `ab` / `lg` 这个键」的哨兵值（**唯一的定义处** ——
            /// `CardDatabase.UnitConditionDto.MissingIndex` 与探针 `ruleprobe` 都引它）。
            /// 🔴 取 `-99` 而不是 `-1`：`-1 / -2 / -3` **都是合法位置**（active / alternative / 卡级），
            /// `-1` 还同时是 `lg` 的「不在子数组里」⇒ 拿它们当缺值 = 静默挂到错的位置上。</summary>
            public const int MissingIndex = -99;

            /// <summary>`cardAbilities` 下标；`-1` = `activeAbility`；`-2` = `alternativeAbility`；
            /// `-3` = 卡级（计分 / 选牌）。</summary>
            public int Ability = -1;
            /// <summary>所在子数组下标（`abilityLogic` / 计分 criteria 数组）；
            /// `-1` = 直接挂在 ability / 卡对象上。</summary>
            public int Logic = -1;
            /// <summary>位置（十个之一，见本节开头）。</summary>
            public string Role;
            /// <summary>原版 `UnitConditions` **数值**（消费端按它判）。`0` = none（无条件的哨兵）。
            /// ⚠️ 2026-10-24 订正（铁律 5）：原来写「`0` = none（**本列不落这种行**）」—— **不成立**：
            /// v22 / `G6` 起，**`mult` / `multi` / `avail` / `choice` 四格**的 `conditionsFilter == 0` 行
            /// **照落**（`cond = 0` / `name = null`），因为它们还携带「数谁 / 触发几遍」。
            /// 只落 `targetsAffected != 0` 的那一档（`ta == 0 (any)` 在原版 `GetTargets` 里让其余 35 格
            /// 全部失效 ⇒ 与缺行同义）。判据 → `资料/普查产出_1024/G6_AM18与GOF4根因.md` §1·1 / §1·3。</summary>
            public int Condition = ConditionUnknown;
            /// <summary>`UnitConditions` **枚举名**（**只给人看**；⚠️ 名字 ≠ 语义，见本节开头）。</summary>
            public string Name;
            /// <summary>原版 `TargetCriteria.excludeCondition`：真 = **取反**（`MeetsConditionCriteria.c:384-389`）。</summary>
            public bool Exclude;
            /// <summary>原版 `BoardCriteria.countOptions`（`0 AllTargets` / `10 EnemiesMinusAllies`）；
            /// **只有 `role == "count"` 有**；`-1` = 没落（⛔ 不是 0 —— 0 是合法取值）。</summary>
            public int CountOption = -1;
            /// <summary>原版 `BoardCriteria.triggerIf`（`StatFilterOptions`：1 EqualTo / 2 EqualOrHigher / …）；
            /// **只有 `role == "count"` 有**；`-1` = 没落。</summary>
            public int StatOption = -1;
            /// <summary>原版 `BoardCriteria.referenceValue`（拿来比的那个数）；
            /// **只有 `role == "count"` 有**；`-1` = 没落。</summary>
            public int ReferenceValue = -1;
            /// <summary>🆕 v16：**被数集合**（原版 `BoardCriteria.countCriteria` ＋ `playerTurn`）——
            /// 即「这条 `count` 条件数的是**谁**」。**只有 `role == "count"` 且数据是 v16** 才非 null；
            /// `null` = **没落/未知**（旧表 &lt; v16 / 生成器没落 / 这一格不是 `count`），
            /// ⛔ **不是「默认集合」** —— 消费端拿到 null 必须回退旧口径并出声，⛔ 不许拿全 0 顶
            /// （全 0 的 `TargetsAffected = any` 是一个**具体的**集合选择，不是「不知道」）。
            /// 语义 → <see cref="CountSetSpec"/> 的 doc。</summary>
            public CountSetSpec CountSet;

            // ------------------------------------------------------------------
            //  🆕 v22（2026-10-24 · 引擎线 `新账-95` #2 的残余 8 个 role）
            //  `mult` / `multi` / `avail` / `choice` 四格**各自那条 criteria 的全文**
            //  （一个完整 `TargetCriteria` —— 36 格，与 `CountSet` 同一套字段，⛔ 别各写一份）。
            // ------------------------------------------------------------------
            //  为什么必须落：`Condition` 只回答「条件是什么」，**回答不了「数谁 / 候选池是谁」**。
            //  原版位置 / 判据（第一权威 = 全量反编译）：
            //    · `mult`   = `abilityLogic[].multiplier`（`AbilityLogic__PlayAbility.c:181-236`：
            //                 `GetTargets(multiplier)` 的个数 = `local_178`；`any(0)` ⇒ 1；
            //                 `210/220` ⇒ 累加 `traitsFilter` 的值；最后 `× furtherMultiplier`）；
            //    · `multi`  = `CardAbility.multiCountCriteria`（`+0x40`；`RawCardScript__TriggerAbilities.c:230-250`：
            //                 `targetsAffected != 0` ⇒ **整条 ability 触发 N 遍**，`0` ⇒ 只触发一次）；
            //    · `avail`  = `RawCardScript.targetsAvailableCounter`（`+0x298`；**原版只服务 UI**：
            //                 `BattleCardUI__ShowAvailableTargets.c:42` → `CardScript.GetTargetsAvailable`）；
            //    · `choice` = `RawCardScript.choicesDefinition`（`+0x2A0`；
            //                 `BattleManager__GetChoiceFullPool.c:28-35` 的选牌候选池）。
            //  🔴 **`null` = 没落/未知**（旧表 &lt; v22 / 生成器没落 / 这一格不是那个 role），
            //     ⛔ **不是「默认 criteria」**（全 0 的 `targetsAffected = any` 是一个**具体的**选择）。
            //  ⚠️ 四格都**没有 `BoardCriteria.playerTurn`**（那是 `BoardCriteria` 独有的）⇒
            //     `PlayerTurn` 恒 `-1`，消费端**不许**拿它当闸 —— 所以这四格 ⛔ 不要直接喂
            //     `CountEval.Meets`（它会因 `playerTurn == -1` 返回 null）。用 `CountEval.CountTargets`。

            /// <summary>🆕 v22：`role == "mult"` 行 —— 原版 `abilityLogic[].multiplier` 整条 criteria。
            /// `null` = 没落/未知（⛔ 不是「没有乘数」）。消费端 → `EffectResolver` 的 `repeats` 那一格。</summary>
            public CountSetSpec MultiplierSet;

            /// <summary>🆕 v22：`role == "multi"` 行 —— 原版 `CardAbility.multiCountCriteria` 整条 criteria。
            /// `null` = 没落/未知。语义 = **`targetsAffected != 0` 时整条 ability 触发 N 遍**
            /// （`RawCardScript__TriggerAbilities.c:230-250`）。</summary>
            public CountSetSpec MultiSet;

            /// <summary>🆕 v22：`role == "avail"` 行 —— 原版 `RawCardScript.targetsAvailableCounter` 整条 criteria。
            /// `null` = 没落/未知。**原版唯一消费者是 UI**（`BattleCardUI__ShowAvailableTargets.c:42`）
            /// ⇒ 引擎侧**没有**规则消费点。</summary>
            public CountSetSpec AvailSet;

            /// <summary>🆕 v22：`role == "choice"` 行 —— 原版 `RawCardScript.choicesDefinition` 整条 criteria。
            /// `null` = 没落/未知。原版消费者 = `BattleManager__GetChoiceFullPool.c:28-35`
            /// （`GetTargets(choicesDefinition)` = 选牌候选池）。</summary>
            public CountSetSpec ChoiceSet;
        }

        /// <summary>🆕 v16（2026-10-22 · 引擎线 `W64` · 战斗审计 `B-16` 的明确缺口）：
        /// **被数集合** —— 原版 `BoardCriteria.countCriteria`（一个完整 `TargetCriteria`）
        /// ＋ `BoardCriteria.playerTurn`。
        /// <para>**为什么要有它**：v15 的 `count` 行只落了「条件是什么」（`Condition`）＋
        /// 「数出几个跟谁比」（`CountOption`/`StatOption`/`ReferenceValue`），
        /// **没落「数谁」** ⇒ 消费端读不出这条 `count` 到底遍历哪个集合
        /// （`EC58` 的两条 `count` 行就是这么归不了位的）。</para>
        /// <para>**字段口径**（与 `cards_engine.json` 的 `countSet` 键名**逐字一致**；
        /// 键名 = 原版字段名）：
        /// · `PlayerTurn` ← `BoardCriteria.playerTurn`（`PlayersAffected`：0 Both / 10 Self / 20 Enemy）；
        /// · 其余全部 ← `countCriteria`（`TargetCriteria`）同名字段；
        /// · `ConditionsFilter` / `ExcludeCondition` **不在这一层** —— 它们是这一行的
        ///   <see cref="Condition"/> / <see cref="Exclude"/>。</para>
        /// <para>🔴 **`-1` = 未知/没落**（与 <see cref="ConditionUnknown"/> 同一口径）：
        /// 这些字段全是**非负**的原版枚举/计数，`-1` 不在任何一档的取值域里。
        /// 布尔字段在这一层也落 **0/1 整数**（不是 `bool`）—— 就是为了给「未知」留一个 `-1`；
        /// ⛔ 别把它读成 `false`。两个引用列表 `null` = 未知、`空数组` = 明确的「没有」。</para>
        /// <para>⚠️ 本类**只存值**，不解释语义：哪个字段怎么筛，看
        /// `d:/2/tools/decomp_full/FilterMethods__CheckIfMeetsCriteria.c` 的对应偏移
        /// （判据索引 → 生成器 `工具/gen_cards_engine.py` 的 `COUNT_SET_*` 上面那一段）。</para></summary>
        public sealed class CountSetSpec
        {
            /// <summary>「未知/没落」哨兵（= <see cref="ConditionUnknown"/>，两处必须是同一个数）。</summary>
            public const int Unknown = ConditionUnknown;

            /// <summary>原版 `BoardCriteria.playerTurn`（`PlayersAffected`：0 Both / 10 Self / 20 Enemy）。</summary>
            public int PlayerTurn = Unknown;
            /// <summary>原版 `TargetCriteria.targetsAffected`（`TargetsAffected` 枚举，0 any / 10 allFiltered / …）。</summary>
            public int TargetsAffected = Unknown;
            /// <summary>原版 `TargetCriteria.chosenArmy`（`CardArmy`）。</summary>
            public int ChosenArmy = Unknown;
            /// <summary>原版 `TargetCriteria.armyFilter`（`ArmyFilterOptions`）。</summary>
            public int ArmyFilter = Unknown;
            /// <summary>原版 `TargetCriteria.keywordFilter`（`Keyword`）。</summary>
            public int KeywordFilter = Unknown;
            /// <summary>原版 `TargetCriteria.traitsFilter`（`DefinedTrait`）。</summary>
            public int TraitsFilter = Unknown;
            /// <summary>原版 `TargetCriteria.maxTargets`（`<= 0` = 不限）。</summary>
            public int MaxTargets = Unknown;
            /// <summary>原版 `TargetCriteria.targetSelectMethod`（`TargetSelectMethod`）。</summary>
            public int TargetSelectMethod = Unknown;
            /// <summary>原版 `TargetCriteria.attackFilter` / `attackFilterOption`。</summary>
            public int AttackFilter = Unknown;
            /// <summary>见 <see cref="AttackFilter"/>。</summary>
            public int AttackFilterOption = Unknown;
            /// <summary>原版 `TargetCriteria.currentHealthFilter` / `currentHealthFilterOption`。</summary>
            public int CurrentHealthFilter = Unknown;
            /// <summary>见 <see cref="CurrentHealthFilter"/>。</summary>
            public int CurrentHealthFilterOption = Unknown;
            /// <summary>原版 `TargetCriteria.manaCostFilter` / `manaCostFilterOption`。</summary>
            public int ManaCostFilter = Unknown;
            /// <summary>见 <see cref="ManaCostFilter"/>。</summary>
            public int ManaCostFilterOption = Unknown;
            /// <summary>原版 `TargetCriteria.rarityFilter` / `rarityFilterOption`。</summary>
            public int RarityFilter = Unknown;
            /// <summary>见 <see cref="RarityFilter"/>。</summary>
            public int RarityFilterOption = Unknown;
            /// <summary>原版 `TargetCriteria.spellType`（`SpellType`）。</summary>
            public int SpellType = Unknown;

            /// <summary>原版 `TargetCriteria.friendlyUnits`（0/1；`-1` = 未知）。</summary>
            public int FriendlyUnits = Unknown;
            /// <summary>原版 `TargetCriteria.enemyUnits`（0/1）。</summary>
            public int EnemyUnits = Unknown;
            /// <summary>原版 `TargetCriteria.includeHero`（0/1）。</summary>
            public int IncludeHero = Unknown;
            /// <summary>原版 `TargetCriteria.includeMinions`（0/1）。</summary>
            public int IncludeMinions = Unknown;
            /// <summary>原版 `TargetCriteria.includeSpells`（0/1）。</summary>
            public int IncludeSpells = Unknown;
            /// <summary>原版 `TargetCriteria.includeWhispers`（0/1）。</summary>
            public int IncludeWhispers = Unknown;
            /// <summary>原版 `TargetCriteria.includeWeapons`（0/1）。</summary>
            public int IncludeWeapons = Unknown;
            /// <summary>原版 `TargetCriteria.includeRemnants`（0/1）。</summary>
            public int IncludeRemnants = Unknown;
            /// <summary>原版 `TargetCriteria.includeHeroParts`（0/1）。</summary>
            public int IncludeHeroParts = Unknown;
            /// <summary>原版 `TargetCriteria.includeSelf`（0/1）。</summary>
            public int IncludeSelf = Unknown;
            /// <summary>原版 `TargetCriteria.excludeNotSelf`（0/1）。</summary>
            public int ExcludeNotSelf = Unknown;
            /// <summary>原版 `TargetCriteria.excludeSimilarCards`（0/1）。</summary>
            public int ExcludeSimilarCards = Unknown;
            /// <summary>原版 `TargetCriteria.excludeTargetted`（0/1）。</summary>
            public int ExcludeTargetted = Unknown;
            /// <summary>原版 `TargetCriteria.excludeFriendlyHero`（0/1）。</summary>
            public int ExcludeFriendlyHero = Unknown;
            /// <summary>原版 `TargetCriteria.excludeEnemyHero`（0/1）。</summary>
            public int ExcludeEnemyHero = Unknown;
            /// <summary>原版 `TargetCriteria.excludeRace`（0/1）。</summary>
            public int ExcludeRace = Unknown;
            /// <summary>原版 `TargetCriteria.excludeTrait`（0/1）。</summary>
            public int ExcludeTrait = Unknown;
            /// <summary>原版 `TargetCriteria.selectFromChooseResolution`（0/1）。</summary>
            public int SelectFromChooseResolution = Unknown;

            /// <summary>原版 `TargetCriteria.filterSpecificCards`（`List&lt;RawCardScript&gt;`）按
            /// `m_PathID → uniqueId` 解出来的卡 id；`null` = **未知/没落**，空数组 = **明确为空**。
            /// ⚠️ 与 `CardDef.ChoicesSpecificCardIds` 同一张解引用表；池外的卡**照实落**。</summary>
            public string[] FilterSpecificCardIds;
            /// <summary>原版 `TargetCriteria.excludeEnchantments`（同上）。</summary>
            public string[] ExcludeEnchantmentIds;

            /// <summary>这一份被数集合**是不是完整已知**（没有任何一格是 `-1` / `null`）。
            /// ⚠️ 只是给自检/消费端的一个便利判据 —— **不替代**逐字段检查
            /// （某个字段未知 ≠ 整份不可用，怎么降级由消费端那一波决定）。</summary>
            public bool IsFullyKnown
            {
                get
                {
                    return PlayerTurn != Unknown && TargetsAffected != Unknown && ChosenArmy != Unknown
                        && ArmyFilter != Unknown && KeywordFilter != Unknown && TraitsFilter != Unknown
                        && MaxTargets != Unknown && TargetSelectMethod != Unknown
                        && AttackFilter != Unknown && AttackFilterOption != Unknown
                        && CurrentHealthFilter != Unknown && CurrentHealthFilterOption != Unknown
                        && ManaCostFilter != Unknown && ManaCostFilterOption != Unknown
                        && RarityFilter != Unknown && RarityFilterOption != Unknown
                        && SpellType != Unknown
                        && FriendlyUnits != Unknown && EnemyUnits != Unknown
                        && IncludeHero != Unknown && IncludeMinions != Unknown
                        && IncludeSpells != Unknown && IncludeWhispers != Unknown
                        && IncludeWeapons != Unknown && IncludeRemnants != Unknown
                        && IncludeHeroParts != Unknown && IncludeSelf != Unknown
                        && ExcludeNotSelf != Unknown && ExcludeSimilarCards != Unknown
                        && ExcludeTargetted != Unknown && ExcludeFriendlyHero != Unknown
                        && ExcludeEnemyHero != Unknown && ExcludeRace != Unknown
                        && ExcludeTrait != Unknown && SelectFromChooseResolution != Unknown
                        && FilterSpecificCardIds != null && ExcludeEnchantmentIds != null;
                }
            }
        }

        /// <summary>这张卡全部**非 none** 的结构化条件行（原版位置顺序，同位置按 `cond` 排）。
        /// 空表 = 这张卡没有任何条件，**或者**生成器还没落这一列（见 <see cref="ConditionsVersioned"/>）
        /// —— 两者在**本属性**上分不开，要区分就读 <see cref="ConditionsVersioned"/> 或走
        /// <see cref="ConditionOf"/>（那个会返回 <see cref="ConditionUnknown"/>）。</summary>
        public IReadOnlyList<ConditionSpec> Conditions { get { return _conditions; } }

        /// <summary>🆕 v15：这张卡的 `unitConditions` 列**是不是来自 v15 卡表** ——
        /// `CardDatabase.Parse` 按表 `version` 置的**正面信号**。`false` = 旧表（&lt; v15）/
        /// 解析路径没接这一列。
        /// ⚠️ 它只在 **「这一格没有行」** 时参与判定（决定 `ConditionNone` 还是 `ConditionUnknown`；
        /// 有行时 <see cref="ConditionOf"/> 一律以数据为准）—— 见那个属性的判定次序。
        /// ⛔ 别把 `false` 读成「全池都没有条件」—— 那正是 `CardDatabase.Parse` 的 `&lt; 15`
        /// 守卫**必须出声**的原因。</summary>
        public bool ConditionsVersioned { get; private set; }

        /// <summary>🆕 v16：这张卡的 `unitConditions` **来自 v16 卡表**（`count` 行带 `countSet`）——
        /// `CardDatabase.Parse` 按表 `version` 置的**正面信号**。`false` = 旧表（&lt; v16）。
        /// ⚠️ 它**不替代** <see cref="ConditionSpec.CountSet"/> 的 null 判定：
        /// `true` + `CountSet == null` = **表够新但这张卡的这一格坏了/没落**（数据入口已经出声）。
        /// ⛔ 别把 `false` 读成「被数集合 = 默认集合」。</summary>
        public bool ConditionsCountSetVersioned { get; private set; }

        // ==================================================================
        //  🆕 v17（2026-10-23 · 引擎线 · 战斗审计 `B-16` 的残余 241/242）
        //  **`cardAbilities[].trigger` 的全量集合** —— `UnitConditions.hasUseSpiritStone(241)` /
        //  `hasUseFaith(242)` 的唯一判据。
        // ==================================================================
        // 判据（第一权威 = 全量反编译）：
        //   · `FilterMethods__MeetsConditionCriteria.c:286-289`（241）→
        //     `RawCardScript__HasAbilityType(raw, 600 UseSpiritStone)`；`:290-293`（242）→ 同法 `605 UseFaith`；
        //   · `RawCardScript__HasAbilityType.c:16-38` = 遍历 `rawCardData.cardAbilities`（`+0x290`）、
        //     比 `CardAbility.trigger(+0x10)` —— **只看 trigger，不看 `abilityLogic` 空不空**
        //     （所以 ⛔ 别拿 `abilityContext` 顶替：那一列只落 `context != 0` 的行，会漏掉 Play 那批）。
        // ⚠️ 「未知」与「空表」必须分得开：空表 = **明确没有 ability**（`HasAbilityType` 恒假）；
        //    `-1` = 旧表/缺列（⛔ 不许判假 —— 那会把 241/242 静默读错）。

        /// <summary>这张卡 `cardAbilities[].trigger` 的全量集合（有序去重；生成器 `sorted(set(...))`）。</summary>
        readonly HashSet<int> _abilityTriggers = new HashSet<int>();

        /// <summary>这张卡的 `abilityTriggers` 列**来自 v17 卡表**的正面信号。
        /// `false` = 旧表（&lt; v17）/ 解析路径没接这一列 ⇒ <see cref="AbilityTriggerPresence"/> 一律 `-1`。</summary>
        public bool AbilityTriggersVersioned { get; private set; }

        /// <summary><c>1</c> = 这张卡有 `trigger == <paramref name="trigger"/>` 的 ability；
        /// <c>0</c> = **明确没有**；<c>-1</c> = **未知**（旧表 / 缺列）—— ⛔ 未知不许读成「没有」。</summary>
        public int AbilityTriggerPresence(int trigger)
        {
            if (!AbilityTriggersVersioned) return -1;
            return _abilityTriggers.Contains(trigger) ? 1 : 0;
        }

        /// <summary>🔴🆕 2026-10-25（引擎线 `A3` · `A3-3`）：`abilityTriggers` 列的**条数**
        /// （生成器 `sorted(set(...))` **已去重**）。
        ///
        /// <para>**只给自检/诊断用**（数据一致性：本列与 <see cref="AbilityTargets"/> 同进同出 ——
        /// 判据见构造函数里那条 warning）。⛔ **别拿它当「这张卡有几条 ability」** ——
        /// 同一 `trigger` 可以有多条 ability，这里被去重掉了。</para></summary>
        public int AbilityTriggerCount { get { return _abilityTriggers.Count; } }

        // ==================================================================
        //  🆕 v17（2026-10-23 · 引擎线 · 战斗审计 `B-17`）
        //  **逐 ability / 逐 logic 的 `targetsAffected`**（原版 `AbilityLogic.targetCriteria`）
        // ==================================================================
        // 用途：解「一条**无主语正文**、且结算时**既没有施放者也没有点目标**」（战术卡那条路）
        //   过去一律落「己方全体」的近似 —— 原版是按那条 logic 的 `targetsAffected` 取。
        // 判据（`d:/2/tools/decomp_full/AbilityLogic__GetTargets.c`）：`iVar6 = *(int*)(criteria+0x10)`，
        //   `self(20)` → thisCard（`:184-191`）· `actingCard/attacker(80/40)` → actingCard（`:761-769`）·
        //   `friendlyHero(120)` → 施放方督军（`:721-737`）· `enemyHero(130)` → 对方督军（`:738-746`）·
        //   `any(0)` → 场上全部单位（`:901-908`）· `allFiltered(10)` → 按 criteria 筛。
        // 消费端的**两道闸门**在 `EffectText.AssignAbilityTargets`（块数 == ability 数、
        //   块内 op 数 == logic 数）—— 不过 = 读不到，⛔ 不猜。

        /// <summary>🆕 v17：一条 ability 的 `targetsAffected` 行。
        /// `TargetsAffected[j]` 对应 `cardAbilities[i].abilityLogic[j]`；`-1` = 该格坏值/缺键
        /// （⚠️ `0` 是合法的 `any`，⛔ 别拿它当缺值）。</summary>
        public sealed class AbilityTargetSpec
        {
            /// <summary>原版 `CardAbility.trigger`（只作可读性；消费端按**下标**对齐）。
            /// `-1` = 生成器读不到。</summary>
            public int Trigger = -1;
            /// <summary>逐 `abilityLogic` 的 `targetsAffected`（`TargetsAffected` 枚举数值）。</summary>
            public int[] TargetsAffected;

            /// <summary>🆕 v20（2026-10-24 · 引擎线 `A12`）：逐 `abilityLogic` 的
            /// **`furtherMultiplier`**（原版 `AbilityLogic.furtherMultiplier`，`+0x38`）。
            /// `-1` = 该格坏值/缺键（⛔ 不是 0 —— `0` 是原版**明确「不乘」**）。
            /// <para>**判据**：`AbilityLogic__PlayAbility.c:235-236`
            /// `if (0 < *(int *)(param_1 + 0x38)) local_178 = local_178 * *(int *)(param_1 + 0x38);`
            /// —— `local_178` 是那条 logic 的**次数 / 倍数**（召唤循环上界 / `local_178 * damage` /
            /// `AdjustCardEffect(…, local_178, …)`）。</para>
            /// <para>**消费端**：`EffectText.AssignAbilityTargets`（与 `TargetsAffected` **同一趟**、
            /// 同一道 G1/G2 闸）→ `EffectOp.AbilityFurtherMultiplier` → `EffectResolver` 的 `repeats`。
            /// ⚠️ `null` = **这一列没落 / 旧表** ⇒ 未知。</para>
            /// </summary>
            public int[] FurtherMultiplier;
        }

        /// <summary>🆕 v25（2026-10-24 · 执行代理 `W2` · `A2` Q7 / `C5` Q4）：**logic 级
        /// `targetCriteria` 的一行**（`cards_engine.json` 的 `activeAbilityTargets` /
        /// `abilityTargetCriteria` 两列共用）。
        ///
        /// <para>原版形状 = 一个完整的 `TargetCriteria`（38 格）。其中 `conditionsFilter` /
        /// `excludeCondition` 两格已由 v15 的 `unitConditions` 落成那一行的 `cond`/`ex`，
        /// 本类只带**其余 36 格**（`CountSetSpec` 的字段表，**同一份**，⛔ 别另写一份）。</para>
        ///
        /// <para>🔴 `lg` = 该能力对象里 `abilityLogic` / `activeAbilityLogic` 的下标（`>= 0`）；
        /// `activeAbilityTargets` 的 `Ability` 是 `-1 active` / `-2 alternative`
        /// （见 <see cref="ActiveAbilityObject"/>），`abilityTargetCriteria` 的是 `cardAbilities` 下标（`>= 0`）。
        /// ⚠️ `unitConditions` 里 `lg == -1` 的那 27 行是 **ability 级** criteria，
        /// **不属于任何 logic 行** ⇒ 那两列里没有它们（⛔ 别硬塞进 logic 行）。</para>
        /// </summary>
        public sealed class TargetCriteriaRowSpec
        {
            /// <summary>`cardAbilities` 下标；主动能力那一路是 `-1` / `-2`。</summary>
            public int Ability = -1;
            /// <summary>该 ability 的 `trigger`（只作可读性；消费端按 `(Ability, Logic)` 对齐）。`-1` = 读不到。</summary>
            public int Trigger = -1;
            /// <summary>`abilityLogic` 下标（`>= 0`；`-1` = 坏行）。</summary>
            public int Logic = -1;
            /// <summary>🆕 v29（2026-10-25 · 执行代理 `X6` · 口径乙）：该行所属 ability 的
            /// **能力种类族名**（`cardAbilities[Ability].abilityLogic[*].chosenAbility` 的家族；
            /// 表 = <see cref="ActiveAbilityKindFamilyNames"/>）。
            ///
            /// <para>🔴 三档，⛔ 别合并：`null` = **这一格没落**（旧表 &lt; v29 / 别的列）·
            /// `""` = **家族判不了**（同一 ability 里混了两种家族 / 一条 logic 都没有；这是
            /// **合法值**）· 其余 = 族名（可判）。</para>
            /// <para>⚠️ 目前只有 `abilityLevelCriteria`（`CardDatabase.MapAbilityLevelCriteria`）会写它。
            /// 消费端 = <see cref="AbilityLevelCriteriaForFamily"/>。</para></summary>
            public string Family; public int ConditionsFilter = -1; public int ExcludeCondition = -1;   // 🆕 2026-11-03（`B121_D1B`）：原版 `TargetCriteria.conditionsFilter(+0x38)` / `excludeCondition(+0x3d)` 的**原值**（`-1` = 没落）。⚠️ 这两个格**不在** `CountSetSpec` 里（那是 `cond`/`ex` 的既有分工，见 `TargetCriteriaEval` 的 `cond` 形参）⇒ 附魔模板那条路（没有 `unitConditions` 列）用这两格自己拼 `ConditionSpec`；卡表路**不读**它们（`-1` = 逐字旧行为）。⚠️ 同一物理行追加（铁律 18·b）：本文件 `:9436` 等处有 A 行账落点。
            /// <summary>这一行的 36 格（原版 `TargetCriteria`，除 `cond`/`ex`）。`null` = 坏行。</summary>
            public CountSetSpec Criteria;
        }

        readonly List<AbilityTargetSpec> _abilityTargets = new List<AbilityTargetSpec>();

        /// <summary>🆕 v17：逐 ability 的 `targetsAffected`（**下标 = `cardAbilities` 下标**）。
        /// 空表 = 旧表（&lt; v17）/ 这张卡没有 ability —— 两者靠
        /// <see cref="AbilityTargetsVersioned"/> 与 <see cref="AbilityTriggersVersioned"/> 分。
        /// ⚠️ 表里可能有 `null`（占位，保持下标不错位）。</summary>
        public IReadOnlyList<AbilityTargetSpec> AbilityTargets { get { return _abilityTargets; } }

        /// <summary>🆕 v17：`abilityTargets` 列**来自 v17 卡表**的正面信号（与
        /// <see cref="AbilityTriggersVersioned"/> 同源 —— v17 一次加的两列）。
        /// 🔴 **两列共用一个版本位**（不是原版语义，是我们数据管线的形状）⇒ 构造函数里
        /// 「只给了一列」时**出声**（判据 / 踩过的坑 / 反方向那一条 → 那一处注释）。</summary>
        public bool AbilityTargetsVersioned { get; private set; }

        /// <summary>🔴🆕 2026-10-25（引擎线 `A3` · `A3-3`）：构造函数里那条
        /// 「`abilityTriggers` / `abilityTargets` 两列只给了一列」的 warning **发过几次**。
        ///
        /// <para>**只给自检用**：那条 warning 走 `UnityEngine.Debug.LogWarning`，离线探针与
        /// `RuleEngineTest` 都抓不到输出流 ⇒ 用这个计数当**灭自证**的判别式（计数没涨 = 那声没发）；
        /// ⛔ 引擎里没有任何生产消费者，⛔ 别拿它当「数据版本状态」。</para></summary>
        public static int AbilityVersionFlagWarningsForTest { get; private set; }

        /// <summary>🆕 v20（2026-10-24 · 引擎线 `A12`）：`abilityMultipliers` 列**来自 v20 卡表**的正面信号。
        /// `false` = 旧表（&lt; v20）/ 解析路径没接这一列 ⇒ <see cref="AbilityTargetSpec.FurtherMultiplier"/>
        /// 一律 `null`（未知），消费端**不乘**、⛔ 不拿 1 顶（1 也是「乘了但没变」，读不出区别）。</summary>
        public bool AbilityMultipliersVersioned { get; private set; }

        // ==================================================================
        //  🆕 v25（2026-10-24 · 执行代理 `W2` · `A2` Q7 / `C5` Q4）：
        //  **logic 级 `targetCriteria` 的其余 36 格**（两条支）
        // ==================================================================
        //  原版只有一个对象 —— `AbilityLogic.targetCriteria`（`AbilityLogic.cs:16-17`，`+0x28`）：
        //    · 普通 ability：`cardAbilities[i].abilityLogic[j].targetCriteria`
        //      → 本类的 `AbilityTargetCriteriaAt(i, j)`；
        //    · 主动能力：`activeAbility/alternativeAbility.activeAbilityLogic[j].targetCriteria`
        //      → `ActiveAbilityTargetCriteriaAt(-1|-2, j)`。
        //  🔴 **合成顺序 / join 规则**（`C5` Q4，判据 = 全量反编译）：
        //    · 原版**只有一个 criteria 对象**，`conditionsFilter(+0x38)` / `excludeCondition(+0x3d)`
        //      就在里面 ⇒ **没有「两列谁先」**；我们拆成两处是**数据形状**，消费端按 `(ab, lg)`
        //      **拼回一个**：cond/ex 取 `unitConditions` 的 `role="target"` 行
        //      （`EffectOp.TargetCondition`），其余 36 格取**本类**（`EffectOp.TargetCriteriaSet`）。
        //    · `unitConditions` 里 `lg == -1` 的 27 行是 **ability 级** criteria
        //      （`CardAbility.targetCriteria +0x30`，在 `CanTriggerAbility` **触发前**判）
        //      ⇒ ⛔ 不许合进任何 logic 行（本类只收 `lg >= 0` 的行）。
        //  ⚠️ **缺行 = 无条件 = 放行**（不是「判不了」）：`conditionsFilter == none(0)` ⇒ 原版
        //    `MeetsConditionCriteria` 默认支返回 1；生成器也只在 `cond != 0` 时落 `role:"target"` 行。
        //    本类 `At(...)` 返回 `null` 的语义因此是 **「这一条 logic 没有 36 格数据」**
        //    （旧表 / 没落 / 该 (ab,lg) 没有行）—— 消费端**不筛**，并**出声**（⛔ 不静默当「筛过了」）。

        readonly Dictionary<long, CountSetSpec> _abilityTargetCriteria = new Dictionary<long, CountSetSpec>();
        readonly Dictionary<long, CountSetSpec> _activeTargetCriteria = new Dictionary<long, CountSetSpec>();

        /// <summary>🆕 v25：`abilityTargetCriteria` 列**来自 v25 卡表**的正面信号。
        /// `false` = 旧表（&lt; 25）/ 解析路径没接这一列 ⇒ <see cref="AbilityTargetCriteriaAt"/> 恒 `null`。</summary>
        public bool AbilityTargetCriteriaVersioned { get; private set; }

        /// <summary>🆕 v25：`activeAbilityTargets` 列**来自 v25 卡表**的正面信号（同上）。</summary>
        public bool ActiveAbilityTargetCriteriaVersioned { get; private set; }

        /// <summary>🆕 v25：普通 ability 第 <paramref name="ability"/> 条、第 <paramref name="logic"/> 条
        /// logic 的 36 格 criteria。`null` = **没有这一行 / 旧表**（消费端不筛、并出声）。
        /// ⚠️ `ability &lt; 0`（active/alternative/卡级）⇒ 恒 `null`（那是另一条支）。</summary>
        public CountSetSpec AbilityTargetCriteriaAt(int ability, int logic)
        {
            if (!AbilityTargetCriteriaVersioned || ability < 0 || logic < 0) return null;
            CountSetSpec s;
            return _abilityTargetCriteria.TryGetValue(CriteriaKey(ability, logic), out s) ? s : null;
        }

        /// <summary>🆕 v25：主动能力对象（<see cref="ActiveAbilityObject"/> / <see cref="AlternativeAbilityObject"/>）
        /// 第 <paramref name="logic"/> 行的 36 格 criteria。`null` = 没有这一行 / 旧表。</summary>
        public CountSetSpec ActiveAbilityTargetCriteriaAt(int abilityObject, int logic)
        {
            if (!ActiveAbilityTargetCriteriaVersioned || logic < 0) return null;
            if (abilityObject != ActiveAbilityObject && abilityObject != AlternativeAbilityObject) return null;
            CountSetSpec s;
            return _activeTargetCriteria.TryGetValue(CriteriaKey(abilityObject, logic), out s) ? s : null;
        }

        // ==================================================================
        //  🆕 v26（2026-10-25 · 执行代理 `E2` · `A3-2`）：
        //  **ability 级 `targetCriteria` 的其余 36 格**（原版 `CardAbility.targetCriteria`）
        // ==================================================================
        //  判据（第一权威 = 全量反编译，逐句读过）：
        //    · 字段 = `CardAbility.targetCriteria`（`CardAbility.cs:16`，**`+0x30`**）——
        //      🔴 与 v25 收的 `AbilityLogic.targetCriteria`（`+0x28`）是**两个同名对象、两层语义**；
        //    · 消费点 = `CardAbility__CanTriggerAbility.c:131-135`（**触发前的第二道闸**）：
        //        `FilterMethods__CheckIfMeetsCriteria(thisCard, targetCard, targetCard, *(ability+0x30), 0)`
        //      形参表 → `d:/2/tools/il2cpp_out/dump.cs:20360`
        //        `(AbilityTrigger trigger, BattleManager manager, CardScript thisCard,
        //          CardScript actingCard, CardScript targetCard, bool ignoreRandomTrigger)`
        //      ⇒ **被筛对象 = `targetCard`**（`CheckIfMeetsCriteria` 的 `param_2`）；
        //        ⛔ **不是 `actingCard`** —— 那是第一道闸（`+0x28 actingCardCriteria`）的候选。
        //        （`FilterMethods__CheckIfMeetsCriteria.c:50` `lVar9+0x10 = param_2`，
        //          `:216-263` 拿它和 `param_1`（thisCard）比阵营/身份 = 「候选」语义。）
        //    · `targetsAffected == 0 (any)` ⇒ `:56-59` **直接 `return 1`** ⇒ 整条 criteria 无信息
        //      ⇒ 生成器**不落那一行**（`criteria_carries_targets`）。
        //  ⚠️ **缺行 = 没有这一格数据**（旧表 / 这条 ability 的 `ta = any`）⇒ 消费端**不筛**，
        //    并**出声**（⛔ 不静默当「筛过了」）。
        //  🔴 **`activeAbility.targetCriteria` 不在这里**：那是 `ActiveAbility` 类自己的字段
        //    （`RawCardScript__IsValidActiveAbilityTarget.c:103-107` 读 `activeAbility(+0x260)` 内部 `+0x38`），
        //    语义 = **主动能力的目标池闸**，不是 `CanTriggerAbility` 那道闸 ⇒ 另账。

        readonly Dictionary<int, CountSetSpec> _abilityLevelCriteria = new Dictionary<int, CountSetSpec>();
        // 🆕 v29（`X6` · 口径乙）：同一批行的 `ca`（能力种类族名）与 `trigger` —— 只服务
        //   `AbilityLevelCriteriaForFamily`（按家族认行），⛔ 别在别处读它们（别的读点要的是 36 格本体）。
        readonly Dictionary<int, string> _abilityLevelRowFamily = new Dictionary<int, string>();
        readonly Dictionary<int, int> _abilityLevelRowTrigger = new Dictionary<int, int>();

        /// <summary>🆕 v29：`abilityLevelCriteria` 各行的 **`ca`（能力种类族名）** 这一格**来自 v29 卡表**
        /// 的正面信号。`false` = 旧表 / 没接这一格 ⇒ <see cref="AbilityLevelCriteriaForFamily"/> 一律
        /// 「判不了」（出声 + 放行，⛔ 不是「没有条件」）。</summary>
        public bool AbilityLevelCriteriaFamilyVersioned { get; private set; }

        /// <summary>🆕 v26：`abilityLevelCriteria` 列**来自 v26 卡表**的正面信号。
        /// `false` = 旧表（&lt; 26）/ 解析路径没接这一列 ⇒ 访问器一律返回 `null`（未知）。</summary>
        public bool AbilityLevelCriteriaVersioned { get; private set; }

        /// <summary>🆕 v26：第 <paramref name="ability"/> 条 `cardAbilities` 的**ability 级** 36 格 criteria
        /// （原版 `CardAbility.targetCriteria` `+0x30`）。`null` = 没有这一行 / 旧表。
        /// <para>⚠️ 语义上它是「**触发前**判 `targetCard` 满不满足」，不是目标池 ——
        /// 消费端 = <see cref="AbilityLevelCriteriaForTrigger"/>（⛔ 别在调用点各写一份定位逻辑）。</para></summary>
        public CountSetSpec AbilityLevelCriteriaAt(int ability)
        {
            if (!AbilityLevelCriteriaVersioned || ability < 0) return null;
            CountSetSpec s;
            return _abilityLevelCriteria.TryGetValue(ability, out s) ? s : null;
        }

        /// <summary>这张卡有没有落这一格（区分「没有条件」与「列没落」）。
        /// 只给自检/诊断用。</summary>
        public int AbilityLevelCriteriaRowCount { get { return _abilityLevelCriteria.Count; } }

        /// <summary>🆕 v26：**触发关键词 → 唯一 ability 下标**。
        ///
        /// <para>`triggerName` 是原版 `AbilityTrigger` **枚举名**（`UnitAttack` / `OtherUnitSummoned` …，
        /// 与 <see cref="AbilityTriggerNumber"/> 同一套词）。返回 `>= 0` = 唯一命中的
        /// `cardAbilities` 下标；`-1` = **定位不了**，且 <paramref name="why"/> 说明是哪一档：</para>
        /// <list type="bullet">
        /// <item>「列没落 / 旧表」—— `abilityTargets` 不是 v17+（拿不到逐 ability 的 trigger）；</item>
        /// <item>「认不出 trigger 名」—— 名字不在 <see cref="AbilityTriggerNumberOfName"/> 里；</item>
        /// <item>「这张卡没有这条 ability」—— 明确 `0`（不是「不知道」）；</item>
        /// <item>🔴「**不唯一**」—— 这张卡有 **N≥2** 条同一 trigger 的 ability
        ///       （实测存在：89 张卡两条 ability 共用一个 trigger）⇒ ⛔ **不猜是第几条**。</item>
        /// </list>
        /// <para>数据来源 = <see cref="AbilityTargets"/>（**下标 = `cardAbilities` 下标**，
        /// 生成器逐 ability 一行；`Trigger` 是原版 `CardAbility.trigger`）⇒ 这是全仓**唯一**的
        /// 「trigger 名 → ability 下标」判据，⛔ 别在别处再扫一遍 `AbilityTargets`。</para>
        /// </summary>
        public int UniqueAbilityIndexForTrigger(string triggerName, out string why)
        {
            bool amb;
            return UniqueAbilityIndexForTrigger(triggerName, out why, out amb);
        }

        /// <summary>🆕 v26：同 <see cref="UniqueAbilityIndexForTrigger(string, out string)"/>，
        /// 另把「**不唯一**」那一档单独标出来（<paramref name="ambiguous"/>）——
        /// 消费端对**歧义**的处置与「列没落 / 认不出」不同（歧义 ⇒ **不触发** + 出声；其余 ⇒ 放行 + 出声）。
        /// ⛔ 别拿 `why` 的文案去 `Contains` 判档（文案会改）。</summary>
        public int UniqueAbilityIndexForTrigger(string triggerName, out string why, out bool ambiguous)
        {
            ambiguous = false;
            why = null;
            if (string.IsNullOrEmpty(triggerName)) { why = "trigger 名为空"; return -1; }
            if (!AbilityTargetsVersioned) { why = "`abilityTargets` 列没落（旧表 < v17）⇒ 拿不到逐 ability 的 trigger"; return -1; }
            int n = AbilityTriggerNumber(triggerName);
            if (n < 0) { why = $"认不出 trigger 名「{triggerName}」（不在 AbilityTrigger 枚举表里）"; return -1; }
            int hit = -1, count = 0, unknown = 0;
            for (int i = 0; i < _abilityTargets.Count; i++)
            {
                var spec = _abilityTargets[i];
                if (spec == null || spec.Trigger < 0) { unknown++; continue; }
                if (spec.Trigger != n) continue;
                count++;
                if (hit < 0) hit = i;
            }
            if (count == 1) return hit;
            if (count == 0)
            {
                why = unknown > 0
                    ? $"这张卡的 `abilityTargets` 有 {unknown} 条 ability 的 `trigger` **未知**（-1）⇒ 判不出「没有」还是「就是它」"
                    : $"这张卡**没有** `trigger = {n}`（{triggerName}）的 ability";
                return -1;
            }
            ambiguous = true;
            why = $"**不唯一**：这张卡有 {count} 条 `trigger = {n}`（{triggerName}）的 ability ⇒ ⛔ 不猜是第几条";
            return -1;
        }

        /// <summary>🆕 v26：**本类唯一的 ability 级 criteria 读取口** ——
        /// 「按 trigger 名定位到那唯一一条 ability，再取它的 36 格」。
        ///
        /// <para>返回值三态（消费端必须分清，⛔ 别把 `null` 一律当「放行」而不出声）：</para>
        /// <list type="bullet">
        /// <item>`set != null` ⇒ 有数据，**要筛**（`TargetCriteriaEval.Matches`）；</item>
        /// <item>`set == null` 且 <paramref name="why"/> 形如「没有这一行」⇒ 这条 ability 的
        ///       `targetsAffected = any` / 没落行 ⇒ **明确没有触发条件**（原版直接 `return 1`）；</item>
        /// <item>`set == null` 且 <paramref name="why"/> 是别的（列没落 / 不唯一 / 认不出）⇒ **判不了**
        ///       ⇒ 消费端**出声并放行**（⛔ 不许当「不满足」把触发掐死）。</item>
        /// </list>
        /// <para>⚠️ 设计取舍：**返回 `null` 时无法从返回值区分上面三类** ⇒ 统一靠
        /// <paramref name="why"/> 判；调用点只该把它转成日志，⛔ 别自己再判一次
        /// （`RuleCore.AbilityLevelCriteriaAllows` 是唯一消费实现）。</para>
        /// </summary>
        public CountSetSpec AbilityLevelCriteriaForTrigger(string triggerName, out string why)
        {
            bool amb;
            return AbilityLevelCriteriaForTrigger(triggerName, out why, out amb);
        }

        /// <summary>🆕 v26：同 <see cref="AbilityLevelCriteriaForTrigger(string, out string)"/>，
        /// 另把「ability 定位**不唯一**」那一档标出来（判档口径 → `UniqueAbilityIndexForTrigger` 的 doc）。</summary>
        public CountSetSpec AbilityLevelCriteriaForTrigger(string triggerName, out string why, out bool ambiguous)
        {
            ambiguous = false;
            if (!AbilityLevelCriteriaVersioned)
            {
                why = "`abilityLevelCriteria` 列没落（旧表 < v26）⇒ **未知**（⛔ 不是「没有条件」）";
                return null;
            }
            int ab = UniqueAbilityIndexForTrigger(triggerName, out why, out ambiguous);
            if (ab < 0) return null;
            var set = AbilityLevelCriteriaAt(ab);
            if (set == null)
            {
                why = null;                       // 明确「这条 ability 没有触发条件」（`ta = any` / 没落行）
                return null;
            }
            why = null;
            return set;
        }

        // =====================================================================================
        //  🆕 v29（2026-10-25 · 执行代理 `X6` · **口径乙**）：
        //  **按能力种类族名认 `abilityLevelCriteria` 的行**（`UniqueAbilityIndexForTrigger` 认不出来时）
        // =====================================================================================
        //  为什么需要它（判据 → `资料/待办判据_引擎_1025b.md` §一 / `J5` §二 F4）：
        //    23 张卡的 `trigger 0` 有**两条** ability（实测 `abilityTargets = [{trigger:0}, {trigger:0}]`）
        //    ⇒ `UniqueAbilityIndexForTrigger` 只能回「不唯一」⇒ 那 **32 行 criteria 一格都没被消费**。
        //    原版**不选**：它逐条 ability 各判各结算（`RawCardScript__TriggerAbilities.c:207/231`，
        //    循环体两支都 `iVar7++` 继续）⇒ 我们的近似只能二选一：
        //      · **甲** = 多 ability 取 OR ⇒ 对这 19 张**恒真空转**（它们的 criteria 行全在 `ab>=1`、
        //        `ab0` 无行 ⇒ OR 恒真）—— **被主对话否掉**；
        //      · **乙** = 按 `chosenAbility` 的**家族**把行认回来（本函数）—— 更接近，且真会筛。
        //  三档（与 <see cref="AbilityLevelCriteriaForTrigger(string, out string, out bool)"/> **同一套契约**，
        //    ⛔ 别合并实现）：
        //    · `set != null` ⇒ 要筛；
        //    · `set == null` 且 `why == null` ⇒ **明确没有这一族的条件**（放行，不出声）；
        //    · `set == null` 且 `why != null` ⇒ **判不了**（旧表 / 这一族 ≥2 行 / 有行家族为空 /
        //      调用点没给族名）⇒ 调用点**出声 + 放行**（⛔ 不许当「不满足」）。
        //  ⚠️ 「同一族 ≥2 行」与「某行家族为空」都归**判不了**：实测正好是
        //    `ASH30`（两行都 damage）· `DA33`（`ab1` 混 damage+resource）· `GSC46`（两行都 damage）·
        //    `SOR31`（两行都 resource）这 4 张 —— 与判据文档的「19 可判 / 4 判不了」逐张一致。

        /// <summary>🆕 v29：**本类唯一的「按能力种类族名认 ability 级 criteria 行」读取口**。
        /// 三态语义 → 上面那一段注释。与 <see cref="AbilityLevelCriteriaForTrigger(string, out string, out bool)"/>
        /// 同一套契约，⛔ 调用点别再自己判一次。
        /// <para><paramref name="ability"/> = 认出来的那条 `cardAbilities` 下标（`set != null` 时 `>= 0`；
        /// 否则 `-1`）—— 调用点用它可以再取同一 `ab` 的 `role="target"` 条件行（那 8 格）。</para>
        /// <para>⚠️ 行只按 **trigger 名**（`triggerName`）+ **族名** 认；`trigger == -1`（真值里 trigger
        /// 是坏值）的行**也参与**（⛔ 不因为可读性那一格坏了就少一道闸）。</para></summary>
        public CountSetSpec AbilityLevelCriteriaForFamily(string triggerName, string family,
                                                          out string why, out bool ambiguous,
                                                          out int ability)
        {
            why = null;
            ambiguous = false;
            ability = -1;
            if (!AbilityLevelCriteriaVersioned)
            {
                why = "`abilityLevelCriteria` 列没落（旧表 < v26）⇒ **未知**（⛔ 不是「没有条件」）";
                return null;
            }
            if (!AbilityLevelCriteriaFamilyVersioned)
            {
                why = "`abilityLevelCriteria` 的 `ca`（能力种类族名）**没落**（旧表 < v29）"
                    + " ⇒ 按家族认行**判不了**（⛔ 不是「没有条件」）";
                return null;
            }
            if (string.IsNullOrEmpty(family))
            {
                why = "调用点没给能力种类族名（这一条 op 的动词对不上任何一族）⇒ 按家族认行**判不了**";
                return null;
            }
            int n = AbilityTriggerNumber(triggerName);
            if (n < 0)
            {
                why = $"认不出 trigger 名「{triggerName}」（不在 AbilityTrigger 枚举表里）";
                return null;
            }
            var abs = new List<int>(_abilityLevelCriteria.Keys);
            abs.Sort();                                       // 输出确定（自检/日志可复现）
            int hit = -1, count = 0, unknown = 0;
            for (int i = 0; i < abs.Count; i++)
            {
                int ab = abs[i];
                int tg;
                if (_abilityLevelRowTrigger.TryGetValue(ab, out tg) && tg != -1 && tg != n) continue;
                string fam;
                if (!_abilityLevelRowFamily.TryGetValue(ab, out fam) || string.IsNullOrEmpty(fam))
                {
                    // `null` / `""` 都是「这一行的家族判不了」⇒ 整张卡按家族认行**都不安全**
                    // （那一行可能正是这次要找的那条 ability 的行）。实测 = 4 张的成因之一。
                    unknown++;
                    continue;
                }
                if (!string.Equals(fam, family, System.StringComparison.Ordinal)) continue;
                count++;
                if (hit < 0) hit = ab;
            }
            if (unknown > 0)
            {
                ambiguous = true;
                why = $"这张卡有 **{unknown} 行** `abilityLevelCriteria` 的家族判不了（`ca` 为空）"
                    + " ⇒ 按家族认行**不唯一**（⛔ 不猜）";
                return null;
            }
            if (count == 0)
            {
                why = null;                                   // 明确「这一族没有触发条件」
                return null;
            }
            if (count > 1)
            {
                ambiguous = true;
                why = $"同一族（`{family}`）有 **{count} 行** `abilityLevelCriteria` ⇒ 按家族认行**不唯一**（⛔ 不猜）";
                return null;
            }
            ability = hit;
            CountSetSpec s;
            return _abilityLevelCriteria.TryGetValue(hit, out s) ? s : null;
        }

        /// <summary>🆕 v29：第 <paramref name="ability"/> 行 `abilityLevelCriteria` 的 **`ca`（能力种类族名）**。
        /// `null` = 这一格没落（旧表 &lt; v29）· `""` = 家族判不了 · 其余 = 族名。
        /// <para>⚠️ 只给自检/诊断用（生产消费走 <see cref="AbilityLevelCriteriaForFamily"/>，
        /// ⛔ 别在调用点自己按 `ab` 取族名再判一次）。</para></summary>
        public string AbilityLevelCriteriaFamilyAt(int ability)
        {
            if (ability < 0) return null;
            string fam;
            return _abilityLevelRowFamily.TryGetValue(ability, out fam) ? fam : null;
        }

        /// <summary>这张卡有没有落这一格（区分「没有条件」与「列没落」）。只给自检/诊断用。</summary>
        public int AbilityLevelCriteriaFamilyKnownRowCount
        {
            get
            {
                int n = 0;
                foreach (var v in _abilityLevelRowFamily.Values)
                    if (!string.IsNullOrEmpty(v)) n++;
                return n;
            }
        }

        /// <summary>🆕 v29：**动词 → 能力种类族名**（0 个 / 1 个 / ≥2 个）。
        /// 判据 = <see cref="ActiveAbilityFamilyHasVerb"/>（**唯一一份** 族↔动词表），⛔ 别在调用点
        /// 另写一张 —— 那正是「两处写同一条规则 = 迟早不一致」。
        /// <para>返回空数组 = 这个动词不属于任何能力种类 ⇒ **不判**。
        /// 返回 ≥2 个 = 同一动词被两族同时认（实测只有 `choosecard`：`create` 与 `handmove`）
        /// ⇒ 调用点必须按**判不了**处置（出声 + 放行，⛔ 不猜）。</para></summary>
        public static string[] FamiliesOfVerb(string verb)
        {
            if (string.IsNullOrEmpty(verb)) return new string[0];
            var hits = new List<string>(2);
            for (int i = 0; i < ActiveAbilityKindFamilyNames.Length; i++)
            {
                string fam = ActiveAbilityKindFamilyNames[i];
                if (ActiveAbilityFamilyHasVerb(fam, verb)) hits.Add(fam);
            }
            return hits.ToArray();
        }

        // ==================================================================
        //  🆕 v27（2026-10-25 · 执行代理 `E3` · `E2` 报告 §六）：
        //  **ability 级 `actingCardCriteria`（`+0x28`）—— 原版触发前的【第一道闸】**
        // ==================================================================
        //  判据（第一权威 = 全量反编译）：
        //    · `CardAbility__CanTriggerAbility.c:127-130`：
        //        `CheckIfMeetsCriteria(thisCard, actingCard, targetCard, *(ability+0x28), 0)`
        //      —— 被筛对象 = **`actingCard`**（形参表 `d:/2/tools/il2cpp_out/dump.cs:20360`）。
        //    · 同一函数 `:131-135` 才是第二道闸（`+0x30`，筛 `targetCard`，= v26 的
        //      `abilityLevelCriteria`）⇒ **短路次序 = acting → target → board**。
        //    · `targetsAffected == 0 (any)` ⇒ `CheckIfMeetsCriteria.c:56-59` **直接 `return 1`**
        //      ⇒ 生成器**不落**那一行（零信息）。
        //  ⚠️ **缺行 = 没有这一格数据**（旧表 / 这张卡没有这条 ability / 这条 ability 的
        //     `ta = any`）⇒ 消费端**不筛**；其中「列没落 / 认不出 / 不唯一」那几档要**出声**
        //     （⛔ 不静默当「筛过了」）。
        // ==================================================================

        readonly Dictionary<int, CountSetSpec> _abilityActingCriteria = new Dictionary<int, CountSetSpec>();

        /// <summary>🆕 v27：`abilityActingCriteria` 列**来自 v27 卡表**的正面信号。
        /// `false` = 旧表（&lt; 27）/ 解析路径没接这一列 ⇒ 访问器一律返回 `null`（未知）。</summary>
        public bool AbilityActingCriteriaVersioned { get; private set; }

        /// <summary>🆕 v27：第 <paramref name="ability"/> 条 `cardAbilities` 的**第一道闸** 36 格 criteria
        /// （原版 `CardAbility.actingCardCriteria` `+0x28`）。`null` = 没有这一行 / 旧表。
        /// <para>⚠️ 语义上它是「**触发前**判 `actingCard` 满不满足」（🔴 **不是** `targetCard` ——
        /// 那是 <see cref="AbilityLevelCriteriaAt"/>）。消费端 = <see cref="ActingLevelCriteriaForTrigger"/>
        /// （⛔ 别在调用点各写一份定位逻辑）。</para></summary>
        public CountSetSpec AbilityActingCriteriaAt(int ability)
        {
            if (!AbilityActingCriteriaVersioned || ability < 0) return null;
            CountSetSpec s;
            return _abilityActingCriteria.TryGetValue(ability, out s) ? s : null;
        }

        /// <summary>这张卡有没有落这一格（区分「没有条件」与「列没落」）。只给自检/诊断用。</summary>
        public int AbilityActingCriteriaRowCount { get { return _abilityActingCriteria.Count; } }

        // =====================================================================================
        //  🆕 v28（2026-10-25 · 执行代理 `E4` · `E4-2`）：**主动能力的目标闸**
        //  （原版 `ActiveAbility.targetCriteria` `+0x38`；消费点
        //   `RawCardScript__IsValidActiveAbilityTarget.c:103-107`）
        // =====================================================================================
        //  🔴 **与 `_activeTargetCriteria`（v25 `activeAbilityTargets`）不是同一格**：
        //     · 那一列 = `activeAbilityLogic[j].targetCriteria`（`AbilityLogic +0x28`，**logic 级**、键 `(ab, lg)`）
        //       —— 回答「**这条 logic 从哪儿取目标**」（结算时建池）；
        //     · 本列 = `ActiveAbility.targetCriteria`（`ActiveAbility +0x38`，**对象级**、键只有 `ab`）
        //       —— 回答「**这个格位能不能被点**」（高亮 / 点选 / 出手前一瞬的复核）。
        //   ⛔ 别合并：键空间与语义都不同。
        //  ⚠️ **缺行 = 没有这一格数据** ⇒ 消费端**不筛**；「列没落 / 取不到对象」要**出声**。

        readonly Dictionary<int, CountSetSpec> _activeAbilityPickCriteria = new Dictionary<int, CountSetSpec>();

        /// <summary>🆕 v28：`activeAbilityPickCriteria` 列**来自 v28 卡表**的正面信号。
        /// `false` = 旧表（&lt; 28）/ 解析路径没接这一列 ⇒ 访问器一律返回 `null`（未知）。</summary>
        public bool ActiveAbilityPickCriteriaVersioned { get; private set; }

        /// <summary>🆕 v28：**本类唯一的「主动能力目标闸」读取口** ——
        /// 按能力对象（<see cref="ActiveAbilityObject"/> `-1` / <see cref="AlternativeAbilityObject"/> `-2`）
        /// 取那 36 格 criteria。三态：
        /// · `set != null` ⇒ 有数据、要筛；
        /// · `set == null` 且 <paramref name="why"/> 为 `null` ⇒ **明确没有这一格条件**
        ///   （原版 `targetsAffected = any` ⇒ `return 1`）；
        /// · `set == null` 且 <paramref name="why"/> 非空 ⇒ **判不了**（列没落 / `ab` 非法）
        ///   ⇒ 消费端**出声并放行**（⛔ 不把「不知道」当「不满足」）。
        /// <para>⚠️ 选哪一档能力对象（普通支 / 替代支）由调用方用
        /// <see cref="UsesAlternativeAbility"/> 判 —— ⛔ 别在这里猜。</para></summary>
        public CountSetSpec ActiveAbilityPickCriteriaFor(int abilityObject, out string why)
        {
            why = null;
            if (!ActiveAbilityPickCriteriaVersioned)
            {
                why = "`activeAbilityPickCriteria` 列没落（旧表 < v28）⇒ **未知**（⛔ 不是「没有条件」）";
                return null;
            }
            if (abilityObject != ActiveAbilityObject && abilityObject != AlternativeAbilityObject)
            {
                why = $"`ab={abilityObject}` 不是主动能力对象（只认 -1 / -2）";
                return null;
            }
            CountSetSpec s;
            return _activeAbilityPickCriteria.TryGetValue(abilityObject, out s) ? s : null;
        }

        /// <summary>这张卡有没有落这一格（区分「没有条件」与「列没落」）。只给自检/诊断用。</summary>
        public int ActiveAbilityPickCriteriaRowCount { get { return _activeAbilityPickCriteria.Count; } }

        /// <summary>🆕 v27：**本类唯一的「第一道闸」读取口** ——
        /// 「按 trigger 名定位到那唯一一条 ability，再取它的 36 格（`actingCardCriteria`）」。
        ///
        /// <para>返回值三态（消费端必须分清，⛔ 别把 `null` 一律当「放行」而不出声）：</para>
        /// <list type="bullet">
        /// <item>`set != null` ⇒ 有数据，**要筛**（`TargetCriteriaEval.Matches`，候选 = `actingCard`）；</item>
        /// <item>`set == null` 且 <paramref name="why"/> 为 `null` ⇒ 这条 ability 的
        ///       `targetsAffected = any` / 没落行 ⇒ **明确没有这一格条件**（原版直接 `return 1`）；</item>
        /// <item>`set == null` 且 <paramref name="why"/> 非空 ⇒ **判不了**（列没落 / 认不出 / 不唯一）
        ///       ⇒ 消费端**出声**；其中**不唯一**（<paramref name="ambiguous"/>）按简报口径
        ///       **不触发**，其余**放行**（⛔ 不许把「不知道」当「不满足」）。</item>
        /// </list>
        /// <para>⚠️ 定位只用 <see cref="UniqueAbilityIndexForTrigger"/>（**全仓唯一**的
        /// 「trigger 名 → `cardAbilities` 下标」判据）—— ⛔ 别在这里再扫一遍 `AbilityTargets`。</para>
        /// </summary>
        public CountSetSpec ActingLevelCriteriaForTrigger(string triggerName, out string why)
        {
            bool amb;
            return ActingLevelCriteriaForTrigger(triggerName, out why, out amb);
        }

        /// <summary>🆕 v27：同 <see cref="ActingLevelCriteriaForTrigger(string, out string)"/>，
        /// 另把「ability 定位**不唯一**」那一档标出来（判档口径 → `UniqueAbilityIndexForTrigger` 的 doc）。</summary>
        public CountSetSpec ActingLevelCriteriaForTrigger(string triggerName, out string why, out bool ambiguous)
        {
            ambiguous = false;
            if (!AbilityActingCriteriaVersioned)
            {
                why = "`abilityActingCriteria` 列没落（旧表 < v27）⇒ **未知**（⛔ 不是「没有条件」）";
                return null;
            }
            int ab = UniqueAbilityIndexForTrigger(triggerName, out why, out ambiguous);
            if (ab < 0) return null;
            var set = AbilityActingCriteriaAt(ab);
            if (set == null)
            {
                why = null;                       // 明确「这条 ability 没有这一格条件」（`ta = any` / 没落行）
                return null;
            }
            why = null;
            return set;
        }

        /// ⛔ 别用 `ab * 100 + lg` 那种「靠位数够用」的写法（`lg` 一超界就静默撞键）。</summary>
        static long CriteriaKey(int ability, int logic)
        {
            return ((long)ability << 32) ^ (uint)logic;
        }

        // ==================================================================
        //  🆕 v23（2026-10-24 · 引擎线 `G12`）：**主动能力整条链**
        //  （原版 `activeAbility` / `alternativeAbility` 的 `activeAbilityLogic[]`）
        // ==================================================================
        //  判据（第一权威 = 全量反编译；逐行读过）：
        //    · `RawCardScript__ResolveActiveAbility.c:18` `hasAlternativeAbility == 0` ⇒ 取 `activeAbility`；
        //      `:26-31` 有替代能力时**按运行期 `MeetsCriteria`** 选 active / alternative（方向：满足 ⇒ 普通支）；
        //    · `:50` `lVar6 = *(lVar6 + 0x48)` = 那个能力对象的 `activeAbilityLogic`（List）；
        //    · `:58-67` **逐行** `AbilityLogic__PlayAbility(…, 400 /* ThisUnitAbilityUsed */, 0)`；
        //    · 每行的目标 = `AbilityLogic__PlayAbility.c:262` `GetTargets(…, logic.targetCriteria, …)`；
        //      倍数 = `:235-236` `if (0 < furtherMultiplier) local_178 *= furtherMultiplier`；
        //    · `hasActiveAbility == 0` 的卡，整条路径被 `CardScript__ResolveActiveAbilityPlayed.c:22` 短路
        //      ⇒ 数据仍在、本 build 不消费（`gate = 0`）。
        //  ⚠️ 数据侧（列的形状 / `ta`·`fm` 的坏值口径 / 132 张·193 行·45 张 gate=0 等读数）→
        //    `资料/普查产出_1024/D11_activeAbility列.md`；本文件只负责**读**与**挂**。
        // ==================================================================

        /// <summary>`ab` 的取值：`activeAbility` 那个对象（与 `unitConditions` 的 `ab` **同词**）。</summary>
        public const int ActiveAbilityObject = -1;
        /// <summary>`ab` 的取值：`alternativeAbility` 那个对象。</summary>
        public const int AlternativeAbilityObject = -2;

        /// <summary>🆕 v23：`activeAbilityLogic` 的一行（= **一个能力对象**；它自己的 `ta` / `fm`
        /// 是**逐 logic** 的数组，长度 = 该对象的 `activeAbilityLogic` 条数）。
        /// 语义 / 判据 → 上面那一段注释；形状 / 坏值口径 → `CardDatabase.ActiveAbilityLogicDto`。</summary>
        public sealed class ActiveAbilityLogicSpec
        {
            /// <summary><see cref="ActiveAbilityObject"/>（-1）或 <see cref="AlternativeAbilityObject"/>（-2）。
            /// ⚠️ **⛔ 别拿 -2 当缺值**（-1/-2 都是合法位置）—— 缺键在数据入口就被丢弃并出声。</summary>
            public int Ability = ConditionSpec.MissingIndex;
            /// <summary>`1` 可达 · `0` 本 build 死数据 · `-1` 闸本身未知（⛔ 不拿 0 顶「已知不消费」）。</summary>
            public int Gate = ConditionSpec.MissingIndex;
            /// <summary>原版逐行传的虚拟时机 —— **恒 400**（`ThisUnitAbilityUsed`，`:65`）。
            /// ⚠️ 行数据里没有 trigger 字段，这里只作可读性。</summary>
            public int Trigger = -1;
            /// <summary>该能力对象的 `needsLoading`（`ActiveAbility.+0x22`）。`-1` = 未知。</summary>
            public int NeedsLoading = -1;
            /// <summary>逐行的 `targetsAffected`（`-1` = 该格未知/坏值；`0` 是合法的 `any`）。
            /// `null` = 未知（整格读不到）。</summary>
            public int[] TargetsAffected;
            /// <summary>逐行的 `furtherMultiplier`（`-1` = 该格未知/坏值；`0` = 原版明确「不乘」）。
            /// `null` = 未知。</summary>
            public int[] FurtherMultiplier;

            /// <summary>🆕 v24（2026-10-24 · 执行代理 `E1`）：逐行的 **`chosenAbility`**
            /// （原版 `AbilityLogic.chosenAbility`，枚举 `AbilityEffect` ——
            /// `d:/2/Warpforge_code/Scripts/Assembly-CSharp/AbilityEffect.cs`：`10 doDamage` /
            /// `20 doHeal` / `30 buffOthers` / `40 buffSelf` / `60 buffMana` / `70 summonUnit` /
            /// `462 triggerPray` …）。**这一行「做什么」的唯一真值**；`-1` = 该格未知/坏值，`null` = 整格未知。
            /// <para>**用途**：按**能力种类**把 logic 行配到卡面正文的 op 上
            /// （v23 只能配「1 对象/1 行/1 op」那 38 张 —— 见 <see cref="ApplyActiveAbilityLogic"/> 的 doc）。</para>
            /// <para>**判据**：`AbilityLogic__PlayAbility.c:266` 等处的 `switch (*(int *)(param_1 + 0x10))`
            /// = 按 `chosenAbility` 分派到不同 handler（伤害族 `:708` 用 `damageCriteria.damage`、召唤族循环
            /// `local_178` 次…）；`AbilityLogic.cs:9` `public AbilityEffect chosenAbility;`。</para></summary>
            public int[] ChosenAbility;

            /// <summary>🆕 v24：逐行的 **`playersAffected`**（原版 `AbilityLogic.playersAffected`）。
            /// `0` = 作用对象是场上的牌/单位 · `10` = 玩家自己（现池 `10` 只出现在
            /// `drawCard` / `buffMana` / `buffHand` 这类行上）。`-1` = 未知，`null` = 整格未知。</summary>
            public int[] PlayersAffected;

            /// <summary>🆕 v24：逐行的 **`damageCriteria`** 原值（`{min,max,opt,type}`）。
            /// `null` = 整格未知；元素 `null` = 该行未知。
            /// ⚠️ **只有 damage 族（`ChosenAbility` ∈ 10/12/13/15）才读** —— 非伤害行里那对
            /// `(1,1,0,0)` 是 SO 的**序列化默认值**，与「1 点伤害」区分不开（判据 → `D11`/`E1` 报告）。</summary>
            public ActiveAbilityDamageSpec[] Damage;

            /// <summary>这个能力对象有**几行 logic**（`ta` 与 `fm` 逐格同长 ⇒ 任一非空即可）。</summary>
            public int LogicCount
            {
                get
                {
                    if (TargetsAffected != null) return TargetsAffected.Length;
                    if (FurtherMultiplier != null) return FurtherMultiplier.Length;
                    if (ChosenAbility != null) return ChosenAbility.Length;
                    return 0;
                }
            }
        }

        /// <summary>🆕 v24：一行 `activeAbilityLogic` 的 `damageCriteria`（原版 `DamageCriteria`）。
        /// 全 `-1` = 未知（缺对象/坏格）。⚠️ 只有 damage 族才有意义（见
        /// <see cref="ActiveAbilityLogicSpec.Damage"/> 的警告）。</summary>
        public sealed class ActiveAbilityDamageSpec
        {
            /// <summary>原版 `damageCriteria.minDamage`。</summary>
            public int Min = -1;
            /// <summary>原版 `damageCriteria.maxDamage`（`min == max` = 固定伤害）。</summary>
            public int Max = -1;
            /// <summary>原版 `damageCriteria.valueOptions`（`0` = 固定；`90` = 区间随机 …）。</summary>
            public int ValueOptions = -1;
            /// <summary>原版 `damageCriteria.damageType`（`0` = 普通；其它值见 `AbilityEffect` 同族的枚举）。</summary>
            public int Type = -1;

            /// <summary>这一格读不到（四个值全 `-1`）？</summary>
            public bool IsUnknown { get { return Min < 0 && Max < 0 && ValueOptions < 0 && Type < 0; } }
        }

        /// <summary>本卡的 `activeAbilityLogic` 行（**一个元素 = 一个能力对象**，按 `ab` 分组用
        /// <see cref="ActiveAbilityLogicGroup"/>）。
        /// <para>🔴 **`null` ≠ `[]`**：`null` = 这一列**没落**（旧表 &lt; v23 / 调用方没给 ⇒ **未知**）；
        /// `[]` = **明确没有主动能力行**（现池 995 张）。两者靠 `ActiveAbilityLogicVersioned` 再分一层
        /// —— 与 `AbilityTargets` / `AbilityTriggers` 同一口径。</para></summary>
        public IReadOnlyList<ActiveAbilityLogicSpec> ActiveAbilityLogic
        {
            get { return _activeAbilityLogic; }
        }

        /// <summary>`activeAbilityLogic` 列**来自 v23 卡表**的正面信号（只有 `CardDatabase.Parse` 知道）。
        /// `false` = 旧表 ⇒ 上面那份是 `null`（未知），⛔ 不是「全池都没有主动能力」。</summary>
        public bool ActiveAbilityLogicVersioned { get; private set; }

        /// <summary>`activeAbilityLogic` 的**挂载结论**（`ApplyActiveAbilityLogic` 写；空串 = 不适用，
        /// 即这张卡没有这一列 / 没有行 / 旧表）。取值表：
        /// `attached` = 已挂到 op · `gate-0` = 有行但全 `gate=0`（本 build 死数据 ⇒ 不挂）·
        /// `gap:gate-unknown` · `gap:groups-differ` · `gap:no-keyword` · `gap:two-keywords` ·
        /// `gap:no-ops` · `gap:multi-object` · `gap:shape`（都不挂，op 保持 `-1 = 读不到`）。
        /// ⚠️ 这不是「错误码」而是**读数**：`gap:*` 是本版**做不到**的档，⛔ 别当缺陷报。</summary>
        public string ActiveAbilityMap { get; private set; } = "";

        /// <summary>按 `ab` 取那个能力对象的行（**按原顺序**；没有 = 空表；整列没落 = `null`）。</summary>
        public IReadOnlyList<ActiveAbilityLogicSpec> ActiveAbilityLogicGroup(int ab)
        {
            if (_activeAbilityLogic == null) return null;
            var list = new List<ActiveAbilityLogicSpec>();
            foreach (var r in _activeAbilityLogic)
                if (r != null && r.Ability == ab) list.Add(r);
            return list;
        }

        /// <summary>🆕 v23：**这次该用哪一组**（`false` = 普通支 `activeAbility` / `true` = 替代支
        /// `alternativeAbility`）—— 只是 <see cref="ActiveAbilityLogicGroup"/> 的命名包装。
        /// 🔴 **怎么判「该用替代支」不在这里**：那是**运行期**闸
        /// （<see cref="UsesAlternativeAbility"/>，判据 `RawCardScript__ResolveActiveAbility.c:26-31`）；
        /// 本方法只把两组数据取出来。</summary>
        public IReadOnlyList<ActiveAbilityLogicSpec> ActiveAbilityGroupFor(bool alternative)
        {
            return ActiveAbilityLogicGroup(alternative ? AlternativeAbilityObject : ActiveAbilityObject);
        }

        readonly List<ActiveAbilityLogicSpec> _activeAbilityLogic;   // null = 列没落（⚠️ 与空表不同）

        /// <summary>替代行动那一族的关键词 —— **`gate=1` 时正文就收在这个键下**：
        /// `duty`/`pray`/`ferocity`/`agenda` 走 `TriggerOps`（`RuleCore.UseAlternative` 读 `u.FxOps(kw)`）、
        /// `oath` 走 `OathOps`（`RuleCore.UseOathAbility` → `EffectResolver.ResolveOathAbility`）。
        /// ⚠️ 这是**唯一一份**名单：`CardDef.RoutableTriggers`（运行期那四条；🔴 2026-10-26 就地订正 —— 原写 `RuleCore.AlternativeKeywords`，**该符号全仓不存在**）＋ `oath`，
        /// 但本表**不能**直接引用它的常量（那个数组在**本类**的 `RoutableTriggers`、语义是「一张卡里可路由的触发关键词」，比替代行动那四条宽）。
        /// 判据 → `RuleCore.cs` 的 `UseAlternative` / `UseOathAbility` 两处读点。</summary>
        static readonly string[] ActiveActionKeywordNames =
        {
            KeywordTable.Duty, KeywordTable.Pray, KeywordTable.Ferocity, KeywordTable.Agenda, KeywordTable.Oath,
        };

        /// <summary>`key` 是不是替代行动那一族的关键词（<see cref="ActiveActionKeywordNames"/> 的**唯一判据**）。
        /// 用途两处（同一条口径，⛔ 别各写一份词表）：
        /// ① `AddTriggerOp` 把「这一段正文是不是替代行动正文」告诉 `EffectText.Parse`
        ///    （⇒ 片段分支**不从 `cardAbilities` 取目标集**，见 `AssignAbilityTargets` 那段注释）；
        /// ② 🆕 2026-10-24（执行代理 `E1`）：`EffectText.AssignAbilityTargets` 的**整条 desc 分支**
        ///    拿它判「这一块的段首是不是替代行动词」（`Duty:` / `Pray:` … 的块同样不贴 `cardAbilities`
        ///    的 `ta` / `fm` —— 那批效果在 `activeAbility/alternativeAbility.activeAbilityLogic` 里）。</summary>
        public static bool IsActiveActionKeyword(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            for (int i = 0; i < ActiveActionKeywordNames.Length; i++)
                if (ActiveActionKeywordNames[i] == key) return true;
            return false;
        }

        /// <summary>两个能力对象（顺序固定：先 `activeAbility`、后 `alternativeAbility`）。</summary>
        static readonly int[] ActiveAbilityObjectPair = { ActiveAbilityObject, AlternativeAbilityObject };

        /// <summary>
        /// 🆕 v23（2026-10-24 · 引擎线 `G12`）：把 `activeAbilityLogic` 的 `ta` / `fm` 挂到
        /// **替代行动正文**那批 op 上（`EffectOp.ActiveAbilityRow` / `SubjectTargetsAffected` /
        /// `AbilityFurtherMultiplier`）。由 `CollectTriggerOps` **末尾**调用（那时 `TriggerOps` /
        /// `OathOps` 都收完了）。
        ///
        /// <para>🔴 **只挂「1 个对象 ↔ 1 行 ↔ 1 条 op」那一档，其余一律留 `-1`（读不到）
        /// 并把原因记进 <see cref="ActiveAbilityMap"/>。为什么不按行号硬配（这是本方法的全部理由）：</para>
        /// <para>原版一行的 `targetCriteria.targetsAffected` 是**一个目标集合**，不是一条卡面从句
        /// （判据 `AbilityLogic__PlayAbility.c:262` → `GetTargets(…, logic.targetCriteria, …)`）。
        /// 现池实测两种形状都常见：
        /// · **1 条 op / 2 行**：`AM23 Bombast Field Gun` `Deal 3-5 damage to an enemy and its adjacent units`
        ///   —— 行0 `ta=30`（玩家点的那一个）、行1 `ta=110`（它的相邻）⇒ **两行都属同一条 op**；
        /// · **1 行 / 2 条 op**：`AM34 Valkyrie` —— 行 `ta=10`（全体敌人）只覆盖 `Deal 2 damage` 那一半。
        /// ⇒ 现池 **87 张** `gate=1` 的卡里，行数 == op 数的 51 张，而「1 ↔ 1」的 **38 张**是
        /// **唯一不需要任何行号假设**的一档。⛔ 别把闸放宽成「数字相等就算对上」——
        /// 那要靠「第 j 行 = 第 j 条 op」这条**没有判据**的假设（本仓红线：宁可读不到，不许猜）。
        /// 要把 87 张全接上**还差一列**：逐行的 `chosenAbility`（判据 / 缺口清单 →
        /// `资料/普查产出_1024/G12_activeAbility消费.md`）。</para>
        ///
        /// <para>**闸门（任一不过 ⇒ 不挂 + 记原因）**：
        /// ① `gate` 必须**全部 = 1**（`0` = 本 build 死数据；`&lt; 0` = 闸未知 ⇒ 不许猜）；
        /// ② 正文关键词必须**恰好一个**（正文就在那个键下；🆕 v24 在没有替代行动关键词时放宽成
        ///    「整卡**只有一个**关键词解析出了正文」，见方法里那段 `SOR66` 的注释）；
        /// ③ 两个能力对象**都存在时必须逐格一致** —— 走哪一组是**运行期**决定
        ///    （<see cref="UsesAlternativeAbility"/>），解析期判不了 ⇒ 不一致就不挂；
        /// ④ 🆕 v24：按 `chosenAbility`（`AbilityEffect`）的**能力种类**把行配到 op 上
        ///    （<see cref="AttachByAbilityKind"/>）；卡表 &lt; v24 没有种类时退回
        ///    「1 个对象、1 行、1 条 op」那一档。</para>
        ///
        /// <para>⚠️ **会覆盖 `AssignAbilityTargets` 从 `cardAbilities` 贴上来的值**（那一档是**错的**）：
        /// 片段解析（`AddTriggerOp` → `Parse(body, card: this)`）在「整卡只有一条 `cardAbilities` ∧
        /// 片段 op 数 == 它的 `ta` 长度」时会把**那条 `cardAbilities` 的 `ta`** 贴到触发正文的 op 上 ——
        /// 而替代行动正文**不属于** `cardAbilities`。实测（2026-10-24 现读）：`AM38 Baneblade Tank`
        /// 的 `Duty: Deal 8 damage` 那条 op 上原来挂的是 `ta=100`（= `cardAbilities[0]` 的
        /// `adjacentToSelf`），真值应为 `ta=30`。
        /// ✅ **v24（`E1`）已从源头修掉**：`EffectText.Parse(..., alternativeActionBody: true)`
        /// 在片段分支里**直接不挂** `cardAbilities` 的 `ta`/`fm`（判据 → `AssignAbilityTargets` 的注释）。
        /// </para>
        /// </summary>
        void ApplyActiveAbilityLogic()
        {
            ActiveAbilityMap = "";
            if (!ActiveAbilityLogicVersioned || _activeAbilityLogic == null) return;   // 旧表 / 没落 ⇒ 守卫已出声
            if (_activeAbilityLogic.Count == 0) return;                                // 明确「没有主动能力行」

            // ---- ① gate：只留 gate=1；gate 未知 ⇒ 整体不挂 ----
            var groups = new List<List<ActiveAbilityLogicSpec>>();
            bool gateUnknown = false;
            foreach (int ab in ActiveAbilityObjectPair)
            {
                var g = new List<ActiveAbilityLogicSpec>();
                foreach (var r in _activeAbilityLogic)
                {
                    if (r == null || r.Ability != ab) continue;
                    if (r.Gate == 1) g.Add(r);
                    else if (r.Gate < 0) gateUnknown = true;
                }
                if (g.Count > 0) groups.Add(g);
            }
            if (gateUnknown) { ActiveAbilityMap = "gap:gate-unknown"; return; }
            if (groups.Count == 0) { ActiveAbilityMap = "gate-0"; return; }            // 全是死数据

            // ---- ③ 两组（active / alternative）必须逐格一致 ----
            if (groups.Count > 1 && !SameActiveRows(groups[0], groups[1]))
            { ActiveAbilityMap = "gap:groups-differ"; return; }

            // ---- ② 正文关键词恰好一个 ----
            string kw = null; int nkw = 0;
            foreach (string k in ActiveActionKeywordNames)
                if (Has(k)) { nkw++; if (kw == null) kw = k; }
            if (nkw > 1) { ActiveAbilityMap = "gap:two-keywords"; return; }
            if (nkw == 0)
            {
                // 🆕 v24（`E1`）：没有替代行动关键词，但**整卡只有一段正文被解析出来**时，
                //   那一段就是这张卡的主动能力正文。现池**只有 1 张**（`SOR66 Armorium Cherub`：
                //   `keywords = Flying / Rally`，`activeAbilityLogic = [ca=30 ta=30, ca=462 ta=20]`，
                //   正文 = `Rally: Give +2 [Ranged] to a friendly unit this turn` ⇒ 1 条 `give` op）。
                //   闸门：`_triggerOps` 里**恰好一个**键有 op（两个以上就判不出是哪一段 ⇒ 不猜）。
                string only = null; int cnt = 0;
                foreach (var kv in _triggerOps)
                    if (kv.Value != null && kv.Value.Count > 0) { cnt++; only = kv.Key; }
                if (cnt != 1) { ActiveAbilityMap = "gap:no-keyword"; return; }
                kw = only;
            }

            var grp = groups[0];
            IReadOnlyList<EffectOp> ops = kw == KeywordTable.Oath ? OathOps : TriggerOps(kw);
            if (ops == null || ops.Count == 0) { ActiveAbilityMap = "gap:no-ops"; return; }

            // ---- ④ 🆕 v24：按 `chosenAbility` 的**能力种类**配 op（不需要任何行号假设）----
            if (RowsHaveChosenAbility(grp))
            {
                string why = AttachByAbilityKind(grp, ops);
                if (why == "attached") { StampActiveRollPerTarget(grp, ops); ActiveAbilityMap = "attached"; return; }
                // 种类配不上时，退回 v23 那一档「1 个对象 / 1 行 / 1 条 op」——
                // 那一档与种类无关，**只有一种配对可能**，永远安全。
                if (grp.Count == 1 && grp[0].LogicCount == 1 && ops.Count == 1
                    && AttachSingleActiveRow(grp[0], ops[0]))
                { StampActiveRollPerTarget(grp, ops); ActiveAbilityMap = "attached"; return; }
                ActiveAbilityMap = why;
                return;
            }

            // ---- ④' v23 旧口径（表里没有 `chosenAbility` ⇒ 只剩这一档）----
            if (grp.Count != 1) { ActiveAbilityMap = "gap:multi-object"; return; }
            var spec = grp[0];
            if (spec.LogicCount != 1 || ops.Count != 1) { ActiveAbilityMap = "gap:shape"; return; }
            if (!AttachSingleActiveRow(spec, ops[0])) { ActiveAbilityMap = "gap:no-ops"; return; }
            StampActiveRollPerTarget(grp, ops);
            ActiveAbilityMap = "attached";
        }

        /// <summary>🆕 v24：这张卡的 `activeAbilityLogic` 行**都带 `chosenAbility`** 吗
        /// （= 卡表 ≥ v24 且该格没坏）。否 ⇒ 只能走 v23 那一档（⛔ 不拿「缺列」当「没有种类」）。</summary>
        static bool RowsHaveChosenAbility(List<ActiveAbilityLogicSpec> grp)
        {
            if (grp == null || grp.Count == 0) return false;
            foreach (var s in grp)
                if (s == null || s.ChosenAbility == null || s.ChosenAbility.Length != s.LogicCount) return false;
            return true;
        }

        /// <summary>一条 op 的某一格（越界/`null` ⇒ `-1` = 未知）。</summary>
        static int ActiveRowInt(int[] arr, int j)
        {
            return (arr != null && j >= 0 && j < arr.Length) ? arr[j] : -1;
        }

        /// <summary>🆕 v24：把「1 对象/1 行」的值贴到 op 上。`ta`/`fm` 都读不到 ⇒ 不挂、返回 `false`。</summary>
        bool AttachSingleActiveRow(ActiveAbilityLogicSpec spec, EffectOp op)
        {
            if (spec == null || op == null) return false;
            int ta = ActiveRowInt(spec.TargetsAffected, 0);
            int fm = ActiveRowInt(spec.FurtherMultiplier, 0);
            if (ta < 0 && fm < 0) return false;
            if (ta >= 0) op.SubjectTargetsAffected = ta;
            if (fm >= 0) op.AbilityFurtherMultiplier = fm;
            op.ActiveAbilityRow = 0;
            // 🆕 v25（`W2` · `C5` Q4）：同一格 `(ab, lg=0)` 的 36 格 criteria（`activeAbilityTargets`）。
            AttachActiveTargetCriteria(op, spec.Ability, 0);
            return true;
        }

        /// <summary>🆕 v25（2026-10-24 · 执行代理 `W2`）：把主动能力 `(ab, lg)` 的 36 格 criteria
        /// 挂到 op 上（`EffectOp.TargetCriteriaSet`）。旧表 / 取不到行 ⇒ 不挂（见 `EffectOp.TargetCriteriaGap`）。
        /// ⚠️ 与普通 ability 那一路**同一个落点** —— 消费端不区分来源（`ResolveTargets` 只看 op 上有没有）。</summary>
        void AttachActiveTargetCriteria(EffectOp op, int abilityObject, int logic)
        {
            if (op == null || !ActiveAbilityTargetCriteriaVersioned) return;
            // 🆕 2026-10-24（`W25`）：坐标先记（日志/排查用；`abilityObject` 是 -1 active / -2 alternative）。
            op.TargetCriteriaAbility = abilityObject;
            op.TargetCriteriaLogic = logic;
            var set = ActiveAbilityTargetCriteriaAt(abilityObject, logic);
            if (set == null) { op.TargetCriteriaGap = "no-row"; return; }
            op.TargetCriteriaSet = set;
        }

        /// <summary>🆕 v24（2026-10-24 · 执行代理 `E1`）：按**能力种类**把 logic 行配到正文 op 上。
        ///
        /// <para>**为什么可以这么做**（判据）：原版每一行的 `chosenAbility`（`AbilityEffect` 枚举）
        /// 就是「这一行做什么」，而 `AbilityLogic__PlayAbility.c` 的第一层 `switch` 正是按它分派
        /// （`switch (*(int *)(param_1 + 0x10))`，`case 10` 伤害族、`case 0x1ce`(=462) 走
        /// `BattleManager__AddTriggerPray` …）。⇒ **同一种能力种类**的行 ↔ **同一族动词**的 op
        /// 是唯一的对应关系，⛔ 不需要「第 j 行 = 第 j 条 op」这条没有判据的假设。</para>
        ///
        /// <para>**两类行不参与配对**（它们的目标集合不是「正文的主目标」，见下面的判据）：
        /// ① `ta` 是**相邻派生集合**（`100 self` / `105 previousTarget` / `106 actingCard` /
        ///    `110 targetIfMeetsCriteria` / `113`·`115` 督军相邻，见 `AdjacentAnchor`）——
        ///    相邻目标已在 op 自己的 `Target.Adjacent/Anchor` 里，再贴一遍会让「主目标」变成相邻格；
        /// ② 种类未知（`null` family）。
        /// ⚠️ **`playersAffected` 不参与配对**：它是 `Both(0)/Self(10)/Enemy(20)`
        /// （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/PlayersAffected.cs`）＝「哪一方玩家受影响」，
        /// 与 `ta`（目标集合）**正交**。实测把它当「玩家行 ⇒ ta 无意义」的闸会**错杀** 9 张
        /// （`AM59` 的 `draw a Stratagem` `ta=65` = 牌库里的谋略牌、`SOR37` 的 `deal … equal to your Faith`
        /// `ta=30` = 一个敌人 —— 两条都是**真目标集**，只是受影响的是自己那一方）。</para>
        ///
        /// <para>**同族有多行时**：全部行的 `(ta, fm)` **逐格相同**才挂（那几行可互换，贴谁都一样），
        /// 否则 `gap:kind-ambiguous`（⛔ 不挑第一行 = 位置假设）。</para>
        ///
        /// <para>返回挂载结论：`attached` / `gap:kind-ambiguous` / `gap:kind-no-op` / `gap:kind-unknown` / `gap:kind-continuation`（后者 = 全组 `ca ∈ {320,325}` 的「后续结算」标记，见 `IsContinuationOnlyGroup`）。</para>
        /// </summary>
        string AttachByAbilityKind(List<ActiveAbilityLogicSpec> grp, IReadOnlyList<EffectOp> ops)
        {
            bool anyAttached = TryAttachEitherOrRow(grp, ops), anyAmbiguous = false, anyNoOp = false, continuationOnly = IsContinuationOnlyGroup(grp);   // 🆕 2026-10-29（B98_G6 · 账 1282(a) 的 `AM22`）：`Give A or B` 折成的 `chooseone + RandomPick` **单条** op 盖着两族分支 ⇒ 按族匹配两边都空。它必须**整体执行一次**，挂到唯一的那条 `ca ∈ {30,31}` 行（判据 + 为什么不能挂在别处 = `CardDefPartial_B98G6.cs` 文件头「执行器耦合」）
            foreach (string fam in ActiveAbilityKindFamilyNames)
            {
                var use = new List<KeyValuePair<ActiveAbilityLogicSpec, int>>();
                bool famPresent = false;
                foreach (var s in grp)
                {
                    if (s == null || s.ChosenAbility == null) continue;
                    for (int j = 0; j < s.ChosenAbility.Length; j++)
                    {
                        if (ActiveAbilityKindFamily(s.ChosenAbility[j]) != fam) continue;
                        famPresent = true;
                        if (IsDerivedTargetSet(ActiveRowInt(s.TargetsAffected, j))) continue;   // ① 相邻派生
                        use.Add(new KeyValuePair<ActiveAbilityLogicSpec, int>(s, j));
                    }
                }
                if (!famPresent || use.Count == 0) continue;

                var fops = new List<EffectOp>();
                foreach (var op in ops)
                    if (op != null && op.ActiveAbilityRow < 0            // ⛔ 已归给别的族 ⇒ 不覆盖
                        && (ActiveAbilityFamilyHasVerb(fam, op.Verb) || ChooseOneBranchHasVerb(fam, op))) fops.Add(op);   // 🆕 2026-10-29（B98_G6）：`chooseone + RandomPick` 的选项是 `Payload` 里的**原文**（没有子 op）⇒ 下潜一层、用同一个解析器解出分支动词再比（⛔ 不另抄动词表）
                if (fops.Count == 0) { anyNoOp = true; continue; }

                int ta0 = ActiveRowInt(use[0].Key.TargetsAffected, use[0].Value);
                int fm0 = ActiveRowInt(use[0].Key.FurtherMultiplier, use[0].Value);
                bool same = true;
                for (int i = 1; i < use.Count; i++)
                    if (ActiveRowInt(use[i].Key.TargetsAffected, use[i].Value) != ta0
                        || ActiveRowInt(use[i].Key.FurtherMultiplier, use[i].Value) != fm0)
                    { same = false; break; }
                if (!same) { if (TryAttachRowsByOpTarget(use, fops)) anyAttached = true; else anyAmbiguous = true; continue; }   // 🆕 2026-10-29（B98_G6 · 账 1282(a) 的 `SOR13`）：同族多行 `ta` 不同 ⇒ 旧口径直接 `gap:kind-ambiguous`；改成**按 op 的目标形逐条配对**（`CardDefPartial_B98G6.cs`）。⚠️ `SOR13` 今天仍落 gap —— 卡在「执行器对 `ca ∈ {30,31}` 的行执行全部已挂 op」那道闸上（文件头「执行器耦合」＋ `报告/B98_G6.md` §三 的补丁）
                if (ta0 < 0 && fm0 < 0) continue;

                foreach (var op in fops)
                {
                    if (ta0 >= 0) op.SubjectTargetsAffected = ta0;
                    if (fm0 >= 0) op.AbilityFurtherMultiplier = fm0;
                    op.ActiveAbilityRow = use[0].Value;
                    // 🆕 v25（`W2` · `C5` Q4）：36 格 criteria 也按 `(ab, lg)` 挂。
                    //   ⚠️ **只有同族恰好一行时**才敢挂：多行的 `ta`/`fm` 虽相同，但 36 格
                    //   criteria **可能不同** ⇒ 挂哪一行都是猜 ⇒ 留 `active-multi-row` 并出声。
                    if (use.Count == 1)
                        AttachActiveTargetCriteria(op, use[0].Key.Ability, use[0].Value);
                    else
                        op.TargetCriteriaGap = "active-multi-row";
                }
                anyAttached = true;
            }
            if (anyAttached) return "attached";
            if (anyAmbiguous) return "gap:kind-ambiguous";
            if (anyNoOp) return "gap:kind-no-op";
            return continuationOnly ? "gap:kind-continuation" : "gap:kind-unknown";   // 🔴 2026-10-29（`B98_K6` · 账 1379/1281 (a)）：全组 `chosenAbility ∈ {320,325}` = 「后续结算」标记，**没有可挂的 op**（机制已在 `EffectResolver.EmitFollowUpResolution` + `RuleCore.cs:12884` 的 410 派发里）⇒ 换一个**说清原因**的结论，⛔ 不硬配
        }

        /// <summary>🆕 v24：`ta` 是不是**相邻派生**集合（`AdjacentAnchor` 那六个数）——
        /// 这种行不是「主目标」，见 <see cref="AttachByAbilityKind"/> ②。</summary>
        static bool IsDerivedTargetSet(int ta)
        {
            return ta == (int)AdjacentAnchor.Self                 // 100
                || ta == (int)AdjacentAnchor.PreviousTarget       // 105
                || ta == (int)AdjacentAnchor.ActingCard           // 106
                || ta == (int)AdjacentAnchor.TargetIfMeetsCriteria// 110
                || ta == (int)AdjacentAnchor.FriendlyWarlord      // 113
                || ta == (int)AdjacentAnchor.EnemyWarlord;        // 115
        }

        /// <summary>🆕 v24：`AbilityEffect`（`chosenAbility`）→ **能力种类族名**；`null` = 不知道
        /// （⛔ 不猜，那一行不参与配对）。数值表 = `d:/2/Warpforge_code/Scripts/Assembly-CSharp/AbilityEffect.cs`；
        /// 族名与动词的对应见 <see cref="ActiveAbilityFamilyHasVerb"/>。
        /// <para>⚠️ 只收**在主动能力正文里真的出现过 / 语义无歧义**的那几族；`followAfterResolution(320)` /
        /// `followResolutionIfPreviousMeetsCriteria(325)` 语义是「跟着上一条结算」（不是一种效果）
        /// ⇒ **故意不映射**（⛔ 硬猜会贴错目标集）。🆕 2026-10-29（`B98_K6` · 账 1379/1281 (a)）：整组的 `ca` **全是** 320/325 时，`AttachByAbilityKind` 返回 `gap:kind-continuation`（不是 `kind-unknown`）—— 它没有 op 可挂，机制已在 `EffectResolver.EmitFollowUpResolution` 那一侧，见类尾 `IsContinuationOnlyGroup`。</para></summary>
        static string ActiveAbilityKindFamily(int chosenAbility)
        {
            switch (chosenAbility)
            {
                case 0:                                   return "draw";      // drawCard
                case 10: case 12: case 13: case 15:       return "damage";    // doDamage 族
                case 20:                                  return "heal";      // doHeal
                case 30: case 31: case 40: case 50:       return "buff";      // buffOthers / buffSelf / buffHand
                case 60:                                  return "resource";  // buffMana（法力/任务点/信仰/能量）
                case 70: case 71: case 72: case 75: case 77: return "summon"; // summonUnit 族
                case 100: case 101:                       return "create";    // createCardInHand（族）
                case 110:                                 return "destroy";
                case 120:                                 return "jam";
                case 130: case 135:                       return "stun";
                case 140: case 150: case 160: case 162: case 165: case 170: case 175:
                case 180: case 185: case 190: case 200: case 210: case 220:
                case 240: case 250: case 270: case 290: case 300: case 301: case 310:
                    return "handmove";                    // 手牌/牌库搬移族（recall / discard / steal / reveal …）
                case 260: case 370: case 375: case 380: case 390: case 400: case 410: case 411:
                case 420: case 430: case 440: case 450: case 460: case 461: case 462:
                case 465: case 466: case 467: case 468:
                    return "trigger";                     // `AddTrigger*` 族（登记一个触发，不是效果本身）
                default:                                  return (chosenAbility == 230 || chosenAbility == 233) ? "forceattack" : null;       // 🆕 2026-10-30（`B103_W5b` · 账 `战斗逻辑驱动:1282`/`:1380`）：`230 forceAttack` / `233 forceAttackFriendly`（判据 `AbilityLogic__PlayAbility.c:2641-2658` / `:2679-2694`；`AbilityEffect.cs:42/44`）—— 执行器 `DoForceAttack` 早已按 `230/231/233` 处理（见它的 doc）；**行数零变化追加**。`231 forceAttackDontCountAttack` **故意不映射**：`DoForceAttack` 今天**没有 `dontCount` 这一位**，映射上去会让「这次强制攻击**不消耗**攻击者的行动」这一半**静默丢失**（比留在 `gap:kind-unknown` 更糟）。⚠️ 池内 `230/233` = 0 张 ⇒ 零行为变化  // 320 / 325 / 470+ / 未列
            }
        }

        /// <summary>族的**固定顺序**（输出稳定、便于自检）—— 与 <see cref="ActiveAbilityKindFamily"/> 一一对应。</summary>
        static readonly string[] ActiveAbilityKindFamilyNames =
        {
            "draw", "damage", "heal", "buff", "resource", "summon", "create",
            "destroy", "jam", "stun", "handmove", "trigger", "forceattack",   // 🆕 2026-10-30（`B103_W5b`）：末位新增 `forceattack`（`230/233`）—— 必须与生成器 `ABILITY_KIND_FAMILY` 同步（`EngineX6.cs:98-99` 跨语言对账）。行数零变化追加
        };

        /// <summary>🆕 v24：这一族的 op **动词**（`EffectOp.Verb` 的取值表）。
        /// 判据 = 解析器实际产出的动词（现池 `gate=1` 的 87 张逐张实测）＋ `AbilityEffect` 枚举语义：
        /// `buffMana` 那一族在原版是「给玩家加资源」（`gainquest` = 任务点 · `gainfaith` = 信仰 ·
        /// `refill`/`gainenergy` = 法力），所以与 `buffSelf`（`gain`/`give`，给**单位**加属性）**分开**。
        /// ⚠️ 一族认多个动词是**故意**的（同一效果的几种写法），但两族之间**不许交叉**
        /// （交叉 ⇒ 一个 op 会被两族同时命中，那就是歧义）。</summary>
        static bool ActiveAbilityFamilyHasVerb(string family, string verb)
        {
            if (verb == null) return false;
            switch (family)
            {
                case "draw":     return verb == "draw" || verb == "drawtype" || verb == "drawref";
                case "damage":   return verb == "deal" || verb == "eachunitdeal";
                case "heal":     return verb == "heal";
                case "buff":     return verb == "give" || verb == "gain" || verb == "lose" || verb == "lowercost";
                case "resource": return verb == "gainquest" || verb == "gainspirit" || verb == "gainfaith"
                                     || verb == "gainenergy" || verb == "gainmana" || verb == "refill";
                case "summon":   return verb == "deploy";
                case "create":   return verb == "choosecard";
                case "destroy":  return verb == "destroy";
                case "jam":      return verb == "jam" || verb == "blind";
                case "stun":     return verb == "stun";
                case "handmove": return verb == "choosecard" || verb == "return" || verb == "discardfromhand" || verb == "discardwholehand" || verb == "disappearunit" || verb == "stealminionself" || verb == "exchange" || verb == "stealhand" || verb == "stealdeck" || verb == "copycemetery";   // 🆕 2026-10-30（`B103_W5b` · 账 `战斗逻辑驱动:1282`/`:1380`）：末四个 = `190 exchangeSelfForMinion` / `170 stealFromHand` / `175 stealFromDeck` / `210 copyUnitInCemetery` 的动词 —— 四个执行器（`DoExchange` / `DoStealFromHand` / `DoStealFromDeck` / `DoCopyUnitInCemetery`）**早就在**（`EffectResolver.cs:1158-1161` 的动词表），缺的只是这一族认不认它们。⚠️ **今天零消费者**：池内这四码 **0 张**（`cards_truth.json` 1,351 张现扫）、`EffectText` 对这四个 verb **0 生产者**（全池卡面正文里 steal/exchange/cemetery 的效果句命中 = 0）⇒ 加完**行为不变**。⚠️ **行数零变化追加**。⚠️ **仍未收录**：`takecontrol`（那是 `stealMinion(180)` 那一族、族名是别的）   // 🆕 2026-10-28（`B91_A4` · 判据 `判据/B91_P1_五族机制判据.md` §七·#6）：后四个 = `B91_A1` 本轮在 `EffectResolver` 动词表里落地的四个 verb（`EffectResolver.cs:1158-1161`）—— 原版 `CardScript` 把 discard 族 / `disappearUnit` / `stealMinion` 都归「手牌·牌库搬移」这一族。⚠️ **今天零消费者，为完整而加**：现池 active ability 落在这五族的行数 = 0，且 `EffectText` 对这四个 verb **0 生产者**（`EffectResolver.cs:1161` 自承休眠件）⇒ 加完**行为不变**（所以本行不加行、不重钉）。⚠️ **仍未收录**（今天同样落到 `gap:kind-no-op`、但**可能有活消费者**、要 `play check` A/B 才敢加）：`takecontrol`（原 `exchange`/`stealhand`/`stealdeck`/`copycemetery` 已于 2026-10-30 `B103_W5b` 收入本族 —— 见本行前半段；当时那句「要 `play check` 才敢加」的口径**已按现状更新**：池内四码 0 张、无生产者 ⇒ 零行为变化）。
                case "trigger":  return verb == "triggerability" || verb == "extratrigger" || verb == "reanimate";
                default:         return family == "forceattack" && verb == "forceattack";   // 🆕 2026-10-30（`B103_W5b`）：`forceattack` 族的唯一动词就是它自己（`EffectResolver.cs:1068` 的动词表；`EffectText` 已有生产者 —— `Murderous Desires` 等四张）。行数零变化追加
            }
        }

        /// <summary>两组行**逐格一致**吗（只比 `ta` / `fm` —— `gate` 已经筛过 1，`trigger` 恒 400，
        /// `needsLoading` 不影响结算）。不一致 ⇒ 解析期判不了走哪一组（运行期才定）。</summary>
        static bool SameActiveRows(List<ActiveAbilityLogicSpec> a, List<ActiveAbilityLogicSpec> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i] == null || b[i] == null) { if (a[i] != b[i]) return false; continue; }
                if (!SameActiveInts(a[i].TargetsAffected, b[i].TargetsAffected)) return false;
                if (!SameActiveInts(a[i].FurtherMultiplier, b[i].FurtherMultiplier)) return false;
            }
            return true;
        }

        static bool SameActiveInts(int[] a, int[] b)
        {
            if (a == null || b == null) return a == b;
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        readonly List<ConditionSpec> _conditions = new List<ConditionSpec>();

        /// <summary>`(ability, logic, role)` → 条件行（同 key 后写覆盖；重复本当在数据入口被丢弃）。</summary>
        readonly Dictionary<string, ConditionSpec> _conditionIndex =
            new Dictionary<string, ConditionSpec>(System.StringComparer.Ordinal);

        /// <summary>🆕 v15：条件可以挂在的**十个位置**（与生成器 `CONDITION_ROLES` **逐字同名**）。
        /// ⚠️ 这是**校验名单**（数据入口用它挡坏值），⛔ 不是消费端的路由表 ——
        /// 哪个位置在结算时算哪一步，由消费端那一波决定。</summary>
        public static readonly string[] ConditionRoleNames =
        {
            "target", "acting", "count", "multi", "mult",
            "avail", "choice", "cardtarget", "nontarget", "targetscore",
        };

        /// <summary>🆕 v15：`UnitConditions` 的**合法数值**（原版
        /// `d:/2/Warpforge_code/Scripts/Assembly-CSharp/UnitConditions.cs` 的 **35** 个成员，含 `none = 0`）。
        /// ⚠️ **这是数据入口的校验名单**，⛔ 不是语义表 —— 每个值到底怎么判，看
        /// `d:/2/tools/decomp_full/FilterMethods__MeetsConditionCriteria.c` 对应 case
        /// （⚠️ **枚举名 ≠ 语义**，见本节开头 `220` 那条）。
        /// 生成器用**同一个枚举桩**（`load_unit_conditions_names`）校验，两边同一份来源。</summary>
        public static readonly int[] UnitConditionValues =
        {
            0, 10, 20, 40, 50, 100, 110, 120, 190, 220, 221, 222, 230, 240, 241, 242, 243, 244,
            245, 250, 260, 270, 275, 276, 277, 280, 290, 300, 310, 320, 330, 331, 340, 341, 342,
        };

        /// <summary>这个数值是不是 `UnitConditions` 的成员。</summary>
        public static bool IsLegalUnitCondition(int v)
        {
            for (int i = 0; i < UnitConditionValues.Length; i++)
                if (UnitConditionValues[i] == v) return true;
            return false;
        }

        /// <summary>这个 `role` 是不是上面那十个之一（**大小写敏感** —— 与生成器逐字对齐）。</summary>
        public static bool IsLegalConditionRole(string role)
        {
            if (string.IsNullOrEmpty(role)) return false;
            for (int i = 0; i < ConditionRoleNames.Length; i++)
                if (string.Equals(ConditionRoleNames[i], role, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>索引键 —— **只此一处**拼（`ab:lg:role`）。</summary>
        static string ConditionKey(int ability, int logic, string role)
        {
            return ability.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":"
                 + logic.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":"
                 + (role ?? "");
        }

        /// <summary>
        /// 查某一格的**结构化条件**。
        /// 返回 <see cref="ConditionNone"/>（`0`）= **这一格没有条件**（列是新的、这一格确实没有）；
        /// 返回 <see cref="ConditionUnknown"/>（`-1`）= **未知**（旧表 / 没这一格的数据）；
        /// 其余 = 原版 `UnitConditions` 数值（取反看 <see cref="TryGetCondition"/> 拿到的 `Exclude`）。
        /// <para>🔴 **`-1` 与 `0` 必须分开处置**：`-1` ⇒ 回退旧文本口径并出声；`0` ⇒ 无条件、直接放行。</para>
        /// <para>判定次序（**别调换**）：① 这一格**真有行** ⇒ 返回它的数值（有数据就以数据为准，
        /// 不看版本位）；② 没有行 + <see cref="ConditionsVersioned"/> ⇒ <see cref="ConditionNone"/>；
        /// ③ 没有行 + 旧表 ⇒ <see cref="ConditionUnknown"/>。</para>
        /// </summary>
        /// <param name="abilityIndex">`cardAbilities` 下标；`-1` activeAbility；`-2` alternativeAbility；`-3` 卡级。</param>
        /// <param name="logicIndex">`abilityLogic` / 计分 criteria 数组下标；`-1` = 直接挂在对象上。</param>
        /// <param name="role">十个位置之一（见本节开头）。</param>
        public int ConditionOf(int abilityIndex, int logicIndex, string role)
        {
            ConditionSpec spec;
            if (_conditionIndex.TryGetValue(ConditionKey(abilityIndex, logicIndex, role), out spec))
                return spec.Condition;                              // ① 有行 ⇒ 以数据为准
            return ConditionsVersioned ? ConditionNone : ConditionUnknown;   // ② / ③
        }

        /// <summary>同 <see cref="ConditionOf"/>，但要拿到整行（含 <see cref="ConditionSpec.Exclude"/> 与
        /// `count` 那三个参数）。**只有真有这一行时才为 true** —— 旧表 / 无条件都返回 false，
        /// 两者的区分仍走 <see cref="ConditionsVersioned"/> / <see cref="ConditionOf"/>。</summary>
        public bool TryGetCondition(int abilityIndex, int logicIndex, string role, out ConditionSpec spec)
        {
            spec = null;
            return _conditionIndex.TryGetValue(ConditionKey(abilityIndex, logicIndex, role), out spec);
        }

        /// <summary>🆕 v15：某一格的条件**要不要取反**（原版 `excludeCondition`）。
        /// 没有这一行 / 旧表 ⇒ `false`（配合 <see cref="ConditionOf"/> 的 `0`/`-1` 一起用）。</summary>
        public bool ConditionExcluded(int abilityIndex, int logicIndex, string role)
        {
            ConditionSpec spec;
            return TryGetCondition(abilityIndex, logicIndex, role, out spec) && spec.Exclude;
        }

        /// <summary>🆕 v16：取某一格的**被数集合**（`role == "count"` 那一行的
        /// <see cref="ConditionSpec.CountSet"/>，原版 `BoardCriteria.countCriteria` ＋ `playerTurn`）。
        /// 返回 `true` = 这一格**真有**一份被数集合；`false` = 没有这一行 / 这一行是旧表落的
        /// （`CountSet == null`）—— 后者**不是**「默认集合」，消费端必须回退旧口径并出声。
        /// <para>⚠️ 判定次序：先查 `count` 行在不在（不在 ⇒ false），再看它带没带 `CountSet`。
        /// 两者的区分若对消费端重要，走 <see cref="TryGetCondition"/> 拿整行 +
        /// <see cref="ConditionsCountSetVersioned"/>。</para>
        /// </summary>
        /// <param name="abilityIndex">`cardAbilities` 下标；`-1` activeAbility；`-2` alternativeAbility。</param>
        /// <param name="logicIndex">`abilityLogic` 下标；`-1` = 直接挂在 ability 对象上。</param>
        /// <param name="set">这一格的被数集合（**可能是 null** 的那一份 `ConditionSpec.CountSet`）。</param>
        public bool TryGetCountSet(int abilityIndex, int logicIndex, out CountSetSpec set)
        {
            set = null;
            ConditionSpec spec;
            if (!_conditionIndex.TryGetValue(ConditionKey(abilityIndex, logicIndex, "count"), out spec))
                return false;
            set = spec.CountSet;
            return set != null;
        }


        /// <summary>触发关键词 → 正文原文（日志与卡面用）</summary>
        readonly Dictionary<string, string> _triggerText = new Dictionary<string, string>();

        /// <summary>🔴 **2026-10-23（`T03` / `D15`）**：每个触发键收过的**正文**（同文去重/多文追加的账）。
        /// 与 <see cref="_triggerOps"/> 同键；`Count &gt; 1` = 这张卡有**多条独立 ability** 走同一个触发词
        /// （原版各发一次，我们把它们的 op 按出现顺序合并）。
        /// ⚠️ 只给排查/自检读（<see cref="TriggerTextsAll"/>），结算一律读 `TriggerOps`。</summary>
        readonly Dictionary<string, List<string>> _triggerBodies =
            new Dictionary<string, List<string>>(System.StringComparer.Ordinal);

        /// <summary>这个触发键收过的**全部**正文（按出现顺序）。没有 ⇒ 空表。</summary>
        public IReadOnlyList<string> TriggerTextsAll(string keyword)
        {
            List<string> v;
            return (keyword != null && _triggerBodies.TryGetValue(keyword, out v))
                 ? (IReadOnlyList<string>)v : null;
        }

        /// <summary>
        /// 这个触发关键词的**正文原文**（`Rally: Stun an enemy` 里冒号后面那段）。
        ///
        /// 🔴 **它和 <see cref="TriggerOps"/> 是两件事，而且可能对不上**：
        /// `TriggerOps` 是**解析出来的 op**（真的会结算），本方法是**卡面/日志要显示的那串字**。
        /// 正文**收下来了、op 解析失败**的时候（卡面标 `*`）—— 一边有、另一边没有。
        /// ⇒ 用它的地方（`RuleCore` 的战斗日志、`BattleDriver` 的行动记录）拿到的是**玩家看到的字**；
        ///    **别拿它当「这条触发会不会生效」的判据**，那个要看 `TriggerOps` / `Effects`。
        ///
        /// **没有返回 null**（不是空串）—— 和 <see cref="TriggerOps"/> 同一口径，调用方必须判。
        ///
        /// ⚠️ 值的来源见 <see cref="CollectTriggerOps"/>：`Desc` 优先，`keywords` 里带触发前缀的条目兜底。
        /// `TriggerTexts` 是同一份字典的公开面（全表，`EffectText` / `CardProbe` / 自检读它）。
        /// </summary>
        /// <param name="keyword">规范化后的触发关键词（`KeywordTable.Rally` 这一族，**小写**）。</param>
        public string TriggerText(string keyword)
        {
            string v;
            return (keyword != null && _triggerText.TryGetValue(keyword, out v)) ? v : null;
        }

        void CollectTriggerOps(IEnumerable<string> keywords)
        {
            // ① 卡面 `Desc` —— 权威来源，先收（同一条触发**先到先得**）
            // 🆕 2026-09-14 A5 批 3：**正文可以跨句** —— 我们上一版 Godot 复刻（`rule_core.gd`，
            //    **旁证、不是原版语义判据**，见文件头）的分段规则是
            //    「关键词前缀 `:` 后文本**到下一前缀为止**（段落内句号不断段）」
            //    （`d:/warpforge/scripts/rule_core.gd:291`），我们原来按句收 ⇒ **42 张卡**的
            //    正文**尾句被丢掉**（实测：其中 **18 条尾句今天就解析得出**）。见 `TriggerBodyAt`。
            //    ⚠️ 2026-10-18 更正：本段原来把那句 `.gd` 注释当**判据**（「参考实现的分段规则是……」）；
            //    gd 是我们自己的复刻、不是原版 ⇒ 这条只算**旁证**（现在的正面判据仍是卡面
            //    确实跨句印刷，见下面那句 `Rally: Deal 3 damage to an enemy. If it has Flying…`）。
            var segs = EffectText.Split(Desc);
            for (int i = 0; i < segs.Count; i++)
            {
                string body = TriggerBodyAt(segs, i);
                if (body != null) AddTriggerOp(body);
            }
            // ② `keywords` 里带触发前缀的条目（`Rally: …` 这种）—— 那是**单条**，不跨句
            if (keywords != null) foreach (string item in keywords) AddTriggerOp(item);
            // ③ **事件层**（`When <事件>, …`）—— 第三十二轮新增，见 <see cref="WhenTrigger"/>。
            //    ⚠️ 它和上面那条**不是同一族**：上面是「时机在代码里」，这一族是「时机在卡面文字里」。
            CollectWhenTriggers(keywords);
            // ④ **天赋名**（`Talent: <名字>`）—— 第三十四轮。见 <see cref="TalentName"/>。
            CollectTalent(keywords);
            // ④-bis 🆕 **开局上手**（`Start the game with <卡名> in hand.`）—— 2026-09-14 A5 批 4。
            //    见 <see cref="StartWithInHand"/>：它是**开局长效**，不是一条 op。
            CollectStartWith();
            // ④-ter 🆕 **静态改战斗规则**（`This troop's Melee is always equal to its Health` 等 4 句）
            //    —— 2026-09-14 A5 批 4。不是 op，只在各自那一个读点上现判，见各字段的注释。
            CollectStaticBattleRules(keywords);
            // ⑤ 🆕 **裸写正文**（卡面没有 `关键词:` 前缀时，整条 `desc` 就是那个关键词的正文）
            //    —— 2026-09-13 A2。见 <see cref="CollectBareKeywordBody"/>。
            CollectBareKeywordBody(keywords);
            // ⑥ **伴生部队的名字**（`Companion 2: Missile Drone`）—— 2026-09-13 A2。
            CollectCompanionName(keywords);
            // ⑥-bis 🔴 **2026-10-18（`W4` 整改 · 输入侧）：把 `keywords` 数组里漏掉 / 写残的
            //    `Companion` 从 `desc` 补回来。** 见 <see cref="CollectCompanionKeyword"/>：
            //    实测三张卡在输入侧就是死的（`TAU38 Coldstar` / `TAU28 Strike Team` 的 `keywords`
            //    里**没有** `Companion` 条目、`TAU13 Pathfinder` 的是**裸词没数字**），
            //    而卡面逐张印着 `Companion 2: Marker Drone` / `Companion: DS8 Support Turret`。
            CollectCompanionKeyword(keywords);
            // ⑦ 🆕 **静态条件降费**（`This costs N less if you control a unit with Stealth`）
            //    —— 2026-09-13 A4 批 1。见 <see cref="CostIfControl"/>。
            CollectCostIfControl(keywords);
            // ⑧ 🆕 **事件型手牌陷阱**（`When you play a Stratagem, …`，非单位卡）
            //    —— 2026-09-14 A4 批 4。见 <see cref="HandTrapWhens"/>。
            CollectHandTrapWhens();
            // ⑨ 🆕 **「被这一下打到的那个」**（`Destroy any troop attacked by this unit`）
            //    —— 2026-09-14 A5 批 3。见 <see cref="CollectAttackedBody"/>。
            CollectAttackedBody();
            // ⑩ 🆕 **光环**（`Adjacent units have Armour 1` 那一族，30 张）—— 2026-09-14 A7。
            //    见 <see cref="AuraSpecs"/>：不是 op（常驻层维护，没有触发时机）。
            CollectAuras(keywords);
            // ⑪ 🆕 **灵魂石能力**（`N [Spirit Stone]: …`，全池灵族 28 张 + 1 张「获得」）—— 2026-09-14。
            //    见 <see cref="SpiritOps"/>：和光环同一个形状 —— 「解析得出来」但**要有人来触发**
            //    （触发时机 = **打出这张卡时**，证据见那边的注释）。
            CollectSpiritOps();
            // ⑫ 🆕 **誓约能力**（`Oath N: …`）—— 2026-09-16。
            //    见 <see cref="OathOps"/>：与灵魂石同一形状（解析得出、要有人来激活），
            //    但**激活方式不同** —— 它是玩家/AI 主动激活的一次行动（`RuleCore.UseOathAbility`）。
            CollectOathOps();
            // ⑬ 🆕 **信仰能力**（`N ☀: …` / `N [Faith]: …`，Sororitas 一族）—— 2026-10-11（`A1452`）。
            //    见 <see cref="FaithOps"/>：**与灵魂石同一形状**（打出/入场那一步自动结算），
            //    但 N 是**【阈值】不是开销**（`A1453`）—— 判据全写在那个属性的 doc 里。
            CollectFaithOps();
            // ⑭ 🆕 v23（2026-10-24 · 引擎线 `G12`）：**主动能力链**（`activeAbilityLogic` 列）的
            //    `ta` / `fm` 挂到替代行动正文那批 op 上 —— **必须在最后**（它读 `TriggerOps` / `OathOps`，
            //    那两本字典上面 ①②⑤⑫ 才填满）。闸门与理由 → `ApplyActiveAbilityLogic` 的 doc。
            ApplyActiveAbilityLogic();
        }

        /// <summary>
        /// **「被这一下打到的那个」那一族**的正文 —— 卡面 `&lt;动词> … attacked [by this unit]`。
        /// 全池 **6 张，且一个关键词都没有**：`Venomthrope`（`Destroy any troop attacked by this unit`）·
        /// `Blastmaster Noise Marine`（`… with Armour …`）· `Sonic Blaster Noise Marine`
        /// （`Stun enemy troops attacked and give them -1 [armor] and -1 [attack]`）·
        /// `Stikkbomb Boy`（`Stun enemies attacked`）· `Snakebite Grot`（`Tide 1. Stun troops attacked.`）·
        /// `Arjac Rockfist`（`Destroys any enemy troop with Hunt Mark attacked.`）。
        ///
        /// **为什么不走 `TriggerOps` 那个字典**：那本字典是**按关键词**存的（`Strike:` / `Rally:` …），
        /// 而这 6 张卡面**没有任何关键词** —— 触发点是照原版反编译认出来的
        /// （`AbilityTrigger.UnitAttack = 50`，`CardScript__ResolveUnitAttacked.c:30` 传 `0x32`，
        /// 和 Slay/Strike/Mob/Regiment 在**同一个函数**里），不是卡面写的。
        /// 硬塞一个假关键词进去，会让「按触发点统计」那张报表多出一个不存在的关键词（假数据）。
        ///
        /// ⚠️ **必须至少有一条 op 带着 `Target.AttackedBySelf`** 才收 —— 卡池里还有别的句子
        ///    带 `attacked` 字样（`When a friendly unit is attacked, …` 是**事件短语**），
        ///    没有这道门会把它们误收进来。
        /// </summary>
        void CollectAttackedBody()
        {
            if (string.IsNullOrWhiteSpace(Desc)) return;
            foreach (string seg in EffectText.Split(Desc))
            {
                if (string.IsNullOrEmpty(seg)) continue;
                if (seg.IndexOf(" attacked", System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                var ops = EffectText.Parse(seg, out _, out _);
                if (ops == null || ops.Count == 0) continue;

                bool hit = false;
                foreach (var o in ops)
                    if (o.Target != null && o.Target.AttackedBySelf) { hit = true; break; }
                if (!hit) continue;

                foreach (var o in ops) if (o.Source == null) o.Source = Name + "：" + seg;
                foreach (var o in ops) _attackedOps.Add(o);
                if (_attackedText == null) _attackedText = seg.Trim();
            }
        }

        /// <summary>「被这一下打到的那个」那一族的正文 op（没有返回 null）。见 <see cref="CollectAttackedBody"/>。</summary>
        public IReadOnlyList<EffectOp> AttackedOps
        {
            get { return _attackedOps.Count == 0 ? null : _attackedOps; }
        }

        /// <summary>上面那一族的**卡面原文**（日志用）。没有返回 null。</summary>
        public string AttackedText { get { return _attackedText; } }

        readonly List<EffectOp> _attackedOps = new List<EffectOp>();
        string _attackedText;

        /// <summary>
        /// **卡面没写 `关键词:` 前缀时，整条 `desc` 就是那个关键词的正文**（2026-09-13 A2）。
        ///
        /// **为什么需要它**：实测全卡池 **200 张**卡的触发/行动关键词**只在 `keywords` 数组里**、
        /// 正文里**没有前缀** —— 例如
        ///   · `Dark Apostle`（`kw=['Artifice']`，`desc='Give a random Dark Pact to each friendly troop'`）
        ///   · `Blood Claw`（`kw=['Ferocity']`，`desc='Deal 3 damage to an enemy'`）
        ///   · `Hybrid Metamorph`（`kw=['Blast 1','Uprising']`，`desc='Gain +2 Attack and +1 Health'`）
        /// 而 `AddTriggerOp` **要求冒号** ⇒ 这些卡的正文**一条都收不到**
        /// ⇒ 效果**静默不发生**（卡面还打着 `*`，玩家只看到「这卡有关键词但没反应」）。
        ///
        /// **判据（两条，都从严）**：
        ///   ① 正文里**已经有**任何一个带正文关键词的 `X:` 前缀 ⇒ 不归这条管（`AddTriggerOp` 收过了）；
        ///   ② 本卡声明的带正文关键词**必须唯一**（见 <see cref="BodyKeywords"/>）——
        ///      两个以上就是「这句正文归谁」有歧义（`Morkai Eliminator` = `Rally` + `Ferocity`
        ///      两个都带正文），**宁可不动**：猜错 = 在错的时机放效果，比不触发更难查。
        /// 不满足就**什么都不做**（如实：那几张卡的效果仍然收不到，由覆盖率报告看着）。
        /// </summary>
        void CollectBareKeywordBody(IEnumerable<string> keywords)
        {
            if (string.IsNullOrWhiteSpace(Desc) || keywords == null) return;

            // ①②①-bis 判据（「这段 desc 归哪个带正文关键词的裸写正文」）**只此一份** ——
            //   🆕 2026-10-24（执行代理 `E1`）抽成 `BareBodyKeyword()`：`EffectText.AssignAbilityTargets`
            //   的整条 desc 分支也要问「这张卡是不是某个**替代行动**词的裸写正文」，
            //   ⛔ 各写一份会迟早不一致（这里挪一条、那边不挪 = 静默）。
            string only = BareBodyKeyword();
            if (only == null) return;
            if (_triggerOps.ContainsKey(only)) return;   // 前面几支已经收过了

            // 🔴 **`A1450`（2026-10-10）：正文原文里不许留别层的尾巴。**
            //   原来这里直接用**整条 `Desc`** ⇒ 一张「带正文关键词 ＋ `Talent: <天赋名>`」的卡
            //   （实测 4 张：`AM_Hektor_Thenmann` / `DA40 Sammael` / `DA3 Azrael` /
            //   `UM65 Chaplain Letharius`）收到的正文原文**拖着一条天赋尾巴**
            //   （例：`duty` 实得 `Deal 2 damage to an enemy and Stun it. Talent: Efficiency and Excellence.`）
            //   —— `op` 数是对的，只有**文本**不干净（日志与卡面多印半句）。
            //   ⛔ **不能靠把 `talent` 补进 `BodyKeywords` 治** —— 那会让上面 ② 那道
            //      「带正文关键词**唯一**才敢认」的闸判歧义 ⇒ 这 4 张的
            //      `duty`/`slay`/`agenda`/`strike` 正文**整条消失**（实测：改前 `duty=2/…` → 改后空）。
            //   ✅ 换法：**判据转调现成的那两份**（不新写词表）——
            //      ① <see cref="StartsAnotherThing"/>（`TriggerBodyAt` 停句用的**同一份**，
            //         别让「带前缀」与「裸写」两条路打架）；
            //      ② <see cref="HandledByOtherLayer"/>（**认卡**的那一份：`Talent:` 前缀与
            //         **裸写天赋名**都归它，`StartsAnotherThing` 结构上认不出后者 —— `DA3` 靠它）。
            //   段口径 = `EffectText.Split`；**只从第 2 段起截**（第 1 段永远留，正文不会变空）。
            string bare = BareBodyText();

            // 正文交给战术卡那个解析器；解析不出来就**不收**（保持「卡面标 `*`」的诚实）
            // 🆕 2026-10-19（`A1960`）：`card: this` —— 与触发前缀那一路同口径（见 `AddTriggerOp` 那段）。
            // 🔴 **2026-10-24（执行代理 `E1`）**：`alternativeActionBody` 与 `AddTriggerOp` **同一条判据**
            //    （`IsActiveActionKeyword(only)`）—— 裸写正文同样**不是** `cardAbilities` 的正文，
            //    ⇒ `AssignAbilityTargets` **整条 desc 分支**也不许把它的 `ta`/`fm` 贴上来
            //    （实测：`SOR13` 从 `cardAbilities[0].ta` 抄到 `20`；合成探针 `25`）。
            //    ⚠️ 这条开关**只关「贴 ta/fm」这一件事**，正文解析本身一字不变。
            var ops = EffectText.Parse(bare ?? Desc, out _, out _, card: this,
                                       alternativeActionBody: IsActiveActionKeyword(only));
            if (ops == null || ops.Count == 0) return;
            // 🔴 **`codex` 的正文必须带上「你的能量为 0」那个条件**（2026-09-14 A5）——
            //    判据**转调** `EffectText.MarkCodexCondition`（全仓只此一处），
            //    和带 `Codex:` 前缀那条路**同一份**。不挂的话：等能量归零才该触发的东西
            //    会变成「随时触发」，而且**没有任何报错**（静默打错时机）。
            if (only == KeywordTable.Codex) EffectText.MarkCodexCondition(ops, Desc.Trim());
            _triggerOps[only] = ops;
            _triggerText[only] = bare ?? Desc.Trim();
        }

        /// <summary>
        /// **本卡的整条 `Desc` 归哪个「带正文关键词」的裸写正文**（判不了返回 `null`）——
        /// `CollectBareKeywordBody` 的 ①/①-bis/② 三道闸，**唯一一份**
        /// （🆕 2026-10-24 执行代理 `E1` 从 `CollectBareKeywordBody` 抽出来；别在各处再写一遍）。
        ///
        /// <para>① 任何一段都**没有** `<带正文关键词>:` 头（`IsBodyKeywordHead`，含 `[Codex] …` 那种图标写法、
        /// `Ecstasy N:` 那种带参数的写法）；
        /// ①-bis 引号里的 `"<关键词>: 正文"` 是**授予别人**的 ⇒ 不算本卡的裸写正文；
        /// ② 带正文的关键词**唯一**才敢认（两个以上 = 歧义 ⇒ `null`）。</para>
        /// </summary>
        string BareBodyKeyword()
        {
            // ① 已经有 `X:` 前缀（X 是带正文的关键词）⇒ 不归这条管
            // ⚠️ 判据要走 `EffectText.NormalizeIconPrefix`：`[Codex] …` 那种**图标写法**
            //    语义等于 `Codex:`（`Death from Above`），不归一就看不见它 ⇒
            //    会把整条 desc（含不属于 Codex 的正文）当成 Codex 的正文（实测撞到过）。
            // 🔴 **2026-10-11（`A1469`）：判据从 `IsBodyKeyword` 换成 `IsBodyKeywordHead`** ——
            //    前者是**整词精确等值**，看不见 `Ecstasy N:` 这种**带参数的头**。
            foreach (string seg in EffectText.Split(Desc))
            {
                string s = EffectText.NormalizeIconPrefix(seg);
                int c = s.IndexOf(':');
                if (c > 0 && IsBodyKeywordHead(s.Substring(0, c))) return null;
            }

            // ①-bis 🆕 2026-09-16：**引号里的 `"<关键词>: 正文"` 是「授予**别人**的」**，
            //    不是本卡的裸写正文 —— 跳过。
            //    卡面实证：`Friendly Beasts cost 1 less and have "Slay: Gain Blood Thirst this turn"`
            //    （`Beastboss on Squigosaur`）—— 那半句属于**野兽**，光环层（`CollectAuras`）
            //    **已经收对了**；而这里原来把**整条 desc** 当成了它自己的 `Slay` 正文 ⇒
            //    **它一杀人就静默给某个野兽加嗜血**（实测 op：`gain 载荷「blood thirst "」
            //    目标[own/beast ×1 …]`，而且载荷里还粘着半个引号）。
            //    ⚠️ **引号是承重的**（与 `EffectText.TryGiveInner` 那条折叠判据同一个道理）：
            //       带引号 = 授予那一项能力；不带引号才是「本卡的裸写正文」。
            foreach (string seg in EffectText.Split(Desc))
                foreach (System.Text.RegularExpressions.Match qm
                         in System.Text.RegularExpressions.Regex.Matches(seg, "[\"']([^\"']+)[\"']"))
                {
                    string inner = qm.Groups[1].Value.Trim();
                    int cc = inner.IndexOf(':');
                    if (cc > 0 && IsBodyKeywordHead(inner.Substring(0, cc))) return null;
                }

            // ② 带正文的关键词**唯一**才敢认
            // ⚠️ 遍历**规范键表**（`_keywords` 的键 = `KeywordTable.Parse(raw)` 归一过的，
            //    与 `CollectBareKeywordBody` 之前那版遍历 `NormalizeKeywordName(raw)` 同集合）。
            string only = null;
            foreach (var kv in _keywords)
            {
                if (!IsBodyKeyword(kv.Key)) continue;
                if (only == null) only = kv.Key;
                else if (only != kv.Key) return null;    // 歧义 ⇒ 不动
            }
            return only;
        }

        /// <summary>
        /// 🆕 **2026-10-24（执行代理 `E1` · `E6` §3·4 那笔账）**：这张卡的整条 `Desc` 是不是
        /// **某个替代行动关键词**（`Duty` / `Pray` / `Ferocity` / `Agenda` / `Oath`）的**裸写正文**。
        ///
        /// <para>判据 = `IsActiveActionKeyword(BareBodyKeyword())` —— 两条都是**唯一一份**
        /// （词表在 <see cref="ActiveActionKeywordNames"/>，裸写判据在 <see cref="BareBodyKeyword"/>）。
        /// 语义：**替代行动的效果在 `activeAbility/alternativeAbility.activeAbilityLogic` 里**，
        /// **不是** `cardAbilities` 的正文 ⇒ `EffectText.AssignAbilityTargets` 的整条 desc 分支
        /// 不许把 `cardAbilities` 的 `ta` / `fm` 贴到这批 op 上（留 `-1` 等 `ApplyActiveAbilityLogic`
        /// 按 `chosenAbility` 挂）。</para>
        ///
        /// <para>⚠️ 只在 `desc == Desc`（整条）时才有意义 —— 片段解析由
        /// `EffectText.Parse(..., alternativeActionBody: true)` 那条开关负责。</para>
        /// </summary>
        public bool IsBareAlternativeActionBody()
        {
            return IsActiveActionKeyword(BareBodyKeyword());
        }

        /// <summary>裸写正文的**正文原文**（`A1450`，2026-10-10）：
        /// `Desc` 从**第 1 段起**拼到**第一个「不属于本条」的段**为止。一段都没截掉时返回 `null`。
        ///
        /// <para>**为什么要截**：卡面把另一层的东西印在同一条 `desc` 里
        /// （`Deal 2 damage to an enemy and Stun it. Talent: Efficiency and Excellence.`），
        /// 不截的话那一层的**名字**会跟着正文一起进日志 / 卡面（静默多印）。</para>
        ///
        /// <para>**判据 = 转调现成的两份**，不新写词表：
        /// ① <see cref="StartsAnotherThing"/>（带前缀那条路用的**同一份**，`TriggerBodyAt` 里的停句判据）；
        /// ② <see cref="HandledByOtherLayer"/>（**认卡**那一份：`Talent:` 前缀、**裸写天赋名**、`Companion`、
        /// 事件层、光环、开局上手都归它。`StartsAnotherThing` 是**只看一段的静态判据**，
        /// 结构上认不出「这一段恰好等于本卡的天赋名」—— `DA3 Azrael` 靠的就是它）。</para>
        ///
        /// <para>⚠️ **一段都没被截掉时返回 `null`** —— 调用方照旧用整条 `Desc`。
        /// 这是**故意**的：本方法拼段用 `". "`（与 `TriggerBodyAt` 同一个拼法），
        /// 而 `Desc` 里原本可能是换行、句尾可能带句号 ⇒ 没必要的话**别去改全池的正文原文**
        /// （实测：裸写那条路今天 **93 张**卡，其中 **4 张**真被截、
        /// 剩下 89 张里还有 **8 张**只要用拼出来的串就会**顺带**被归一化
        /// —— 换行 `\n` 变 `". "` / 句尾句号被吃掉 ⇒ 那 8 张会白进 diff）。</para>
        ///
        /// <para>⚠️ **只从第 2 段起看** —— 第 1 段永远留在正文里
        /// （裸写正文本来就是「整条 `desc` 都是它的」，截到空的话就什么都没了）。</para>
        /// </summary>
        string BareBodyText()
        {
            var segs = EffectText.Split(Desc);
            if (segs.Count <= 1) return null;
            var sb = new System.Text.StringBuilder(segs[0].Trim());
            for (int i = 1; i < segs.Count; i++)
            {
                string nx = (segs[i] ?? "").Trim();
                if (nx.Length == 0) continue;
                // 这一段**不属于本条**（判据只此两份，别另写词表）⇒ 到它为止
                if (StartsAnotherThing(nx) || HandledByOtherLayer(this, nx) != null)
                    return sb.ToString();
                sb.Append(". ").Append(nx);
            }
            return null;          // 一段都没截到 ⇒ 调用方照旧用整条 `Desc`
        }

        /// <summary>关键词条目 → 规范名：`"Teleport: Gain Vanguard and attack by itself"` → `teleport` ·
        /// `"Tide 2"` → `tide` · `"Remnant."` → `remnant`。</summary>
        static string NormalizeKeywordName(string item)
        {
            string k = (item ?? "").Trim().ToLowerInvariant();
            int cut = k.IndexOfAny(new[] { ':', ' ' });
            if (cut > 0) k = k.Substring(0, cut);
            return k.TrimEnd('.').Trim();
        }

        /// <summary>这个（**规范键**）是不是**带正文**的触发关键词（判据表 = <see cref="BodyKeywords"/>）。
        ///
        /// 🔴 **2026-10-10（第十四会话 · `A1404`）：本方法由 `private` 开成 `public`** ——
        /// 表现层 `CardPresentation/Core/CardText.cs` 的 `KeywordSegment` 要判**同一个概念**
        /// （收尾符印 `.` 还是 `:`），原来因为取不到它**自己遍历了一遍同一张表**
        /// （两处写同一条规则 = 迟早不一致）⇒ 现在那边**直接调本方法**，判据只此一份。
        /// ⚠️ **匹配口径 = 精确等值**（`ecstasy` 是、`ecstasy 5` 不是）—— 调用方传的必须是
        /// `KeywordTable.Normalize` / `KeywordTable.Parse` 出来的**规范键**（全小写）。
        /// </summary>
        public static bool IsBodyKeyword(string k)
        {
            foreach (string t in BodyKeywords) if (t == k) return true;
            return false;
        }

        /// <summary>触发头 → **剥掉数值后缀之后的规范名**（`Ecstasy 2` → `ecstasy`；`Rally` → `rally`）。
        /// `num` = 剥下来的那个数字（没剥 = `null`）。
        ///
        /// 🔑 **判据只此一处**（2026-10-11 · `A1469`）：`AddTriggerOp`（**登记**那一步）与三处
        /// 「这一段是不是**另一件事的开头**」的守卫（<see cref="IsBodyKeywordHead"/> 的调用点）都转调它。
        /// 原来登记侧自己剥数字、守卫侧各自写「整词精确等值」⇒ **两侧口径不一致**，
        /// 守卫**看不见带参数的触发头**。后果见 <see cref="IsBodyKeywordHead"/> 的注释。
        /// ⚠️ **只剥「本来就带参数」的触发词**（<see cref="IsParamTrigger"/>，今天只有 `ecstasy`）——
        /// 放开会让 `Rally 2:` 这种**不该有参数**的写法被静默收下（那是在掩盖数据问题）。
        /// </summary>
        static string StripParamSuffix(string head, out string num)
        {
            num = null;
            string h = (head ?? "").Trim().ToLowerInvariant();
            if (h.Length == 0) return h;
            var m = ReTriggerHead.Match(h);
            if (m.Success && IsParamTrigger(m.Groups[1].Value))
            {
                num = m.Groups[2].Value;
                return m.Groups[1].Value;
            }
            return h;
        }

        /// <summary>这个头是不是「某个 **带正文的关键词** 的头」——**带参数的头也算**
        /// （`Ecstasy 2:` 算，`ecstasy` 的整词精确等值口径认不出它）。
        ///
        /// 🔴 **为什么要有它**（2026-10-11 · `A1469` + 同一根因的 `EC28`）：
        /// `CollectBareKeywordBody` 的门 ①（「正文里已经有 `X:` 前缀了 ⇒ 不归裸写那条管」）、
        /// 门 ①-bis（引号里那种）与 <see cref="StartsAnotherThing"/> 的 ①（断句）
        /// 原来都直接问 <see cref="IsBodyKeyword"/>，而那个口径**明写是整词精确等值**
        /// （`ecstasy` 是、`ecstasy 5` 不是）⇒ **`Ecstasy N:` 这种带数字的头一律看不见**。
        /// · 门 ① 漏 ⇒ 那 5 张（`EC12` / `EC14` / `EC22` / `EC23` / `EC39`）**走到了裸写路的门口**，
        ///   今天全靠 <see cref="CollectBareKeywordBody"/> 里那句 `_triggerOps.ContainsKey(only)`
        ///   （**先到先得**，在 `BareBodyText()` 之前）兜住 —— **是结构性兜住、不是巧合**
        ///   （`AddTriggerOp` 认得到 `Ecstasy N:`，一定先登记），
        ///   但守卫本身是坏的：**只要那张卡的正文解析不出来**（`_triggerOps` 里没有它），
        ///   裸写路就会把**整条 `desc`** 当成它 `keywords` 里那个唯一关键词的正文（静默、错时机）。
        /// · 断句那处漏 ⇒ **`EC28 Flawless Blade Champion` 当场中招**：卡面印的是两条独立能力
        ///   （`Slay: Give +1 [Might] to all friendly troops` ⏎ `Ecstasy 3: Attack a random enemy`，
        ///   成品卡图 `d:/2/Warpforge部队卡片/Emperor_s Children/3部队/Warpforge_28_Flawless-Blade-Champion.png`），
        ///   而 `StartsAnotherThing` 不停句 ⇒ `Ecstasy 3:` 那半被**并进 `Slay` 的正文**
        ///   （`Slay` 一杀人就白打一次随机攻击）。
        ///
        /// ⚠️ **不动 <see cref="IsBodyKeyword"/> 本身** —— 它被表现层
        /// （`CardPresentation/Core/CardText.cs` 的 `KeywordSegment`，判「收尾符印 `.` 还是 `:`」）
        /// 按「整词精确等值」调用，放宽它会让卡面那半跟着变（那是另一件事，也不在本笔范围）。
        /// </summary>
        static bool IsBodyKeywordHead(string head)
        {
            string ignored;
            return IsBodyKeyword(StripParamSuffix(head, out ignored));
        }

        /// <summary>
        /// **伴生部队的名字** —— `Companion 2: Missile Drone` 里的 `Missile Drone`。
        /// 没有 = null。
        ///
        /// ⚠️ **两个来源都要扫**（和 <see cref="TalentName"/> 同一个道理）：
        ///   · `keywords` 里带全的：`Companion 2: Missile Drone`（`Broadside Battlesuit`）
        ///   · **只有裸 `Companion`、名字在 `desc` 里**：`Enforcer Battlesuit` 的
        ///     `keywords` 是 `['Vanguard','Companion']`，而名字写在 `desc` 的
        ///     `Companion 2: Guardian Drone` 那一段
        /// ⚠️ 名字到 `.` 为止（有的卡后面还接着别的关键词）。
        /// </summary>
        public string CompanionName
        {
            get { return _companionName; }
        }

        /// <summary>`CollectTriggerOps` 里从 `keywords` 原文里抽出来的伴生名（`desc` 优先）</summary>
        string _companionName;

        static string ExtractCompanionName(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var m = System.Text.RegularExpressions.Regex.Match(
                text, @"companion\s*\d*\s*:\s*([^.,]+)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            string name = m.Success ? m.Groups[1].Value.Trim() : null;
            return string.IsNullOrEmpty(name) ? null : name;
        }

        void CollectCompanionName(IEnumerable<string> keywords)
        {
            _companionName = ExtractCompanionName(Desc);
            if (_companionName != null) return;
            if (keywords == null) return;
            foreach (string item in keywords)
            {
                _companionName = ExtractCompanionName(item);
                if (_companionName != null) return;
            }
        }

        /// <summary>
        /// 🔴 **2026-10-18（`W4` 整改 · 输入侧）：`Companion` 关键词本身也要能从 `desc` 补回来。**
        ///
        /// **为什么需要它**（实测三张卡在**输入侧**就是死的 —— 不是规则错）：
        ///   · `TAU38 Coldstar Battlesuit`：`keywords = ['Flying','Armour 1']`（**没有** `Companion`），
        ///     而卡面印着 `Companion 2: Marker Drone` ⇒ `Has(Companion)` **恒假**
        ///     ⇒ `RuleCore.PlayCompanions` 走 `else return;`，**连日志都没有**（红线）；
        ///   · `TAU28 Strike Team`：`keywords = []`，卡面印 `Companion: DS8 Support Turret` —— 同上；
        ///   · `TAU13 Pathfinder`：`keywords = ['Rally','Companion']`（**裸词、没数字**），
        ///     卡面印 `Companion 2: Marker Drone` ⇒ `KeywordTable.Parse` 的 `FirstNumber` 兜底 **1**
        ///     ⇒ 链长读成 1，而卡面是 **2**。
        /// ⚠️ 三张都**逐张看过成品卡图**（铁律 7）：
        ///   `d:/2/Warpforge部队卡片/Tau/3部队/Warpforge_{38_Coldstar-Battlesuit,28_Strike-Team,13_Pathfinder}.png`
        ///   —— `Companion 2: Marker Drone` / `Companion: DS8 Support Turret` / `Companion 2: Marker Drone`。
        ///
        /// **同族先例**（照抄它的做法）：`CollectBareKeywordBody` 里给 `Ecstasy` 补的那一条
        /// （`Maulerfiend` 的 `keywords` 数组里也没有 `Ecstasy`，而 `desc` 就是
        /// `Ecstasy 5: …` ⇒ `Has("ecstasy")` 恒假、机制静默不跑）。
        /// ⚠️ **2026-10-11 就地订正（铁律 5）**：括号里那句说的是**写下它当时**的卡表；
        /// **现核 `cards_engine.json`：`EC39 Maulerfiend` 的 `keywords` 是 `['Ecstasy 5']`**
        /// —— 它今天**有** `Ecstasy`，上面那个「`Has` 恒假」的场景不再成立
        /// （⚠️ **它是什么时候变的不清楚**，没查到 —— 别当成「一直有」）。
        /// **先例本身仍然有效**（「`desc` 里写了 `词 N: 正文`、`keywords` 里漏了那个词 ⇒
        /// 机制静默不跑」这条形状没变），今天仍拿得到实例的是 `Companion` 那三张
        /// （`TAU38` / `TAU28` / `TAU13`，见上面）。
        ///
        /// **只补「认得出 + 值对」这一层**：`N` 取 `desc` 里 `Companion` **冒号前**那个数字；
        /// 冒号前没数字（`Companion: DS8 Support Turret`）⇒ **记 1** —— 那时
        /// `RuleCore.PlayCompanions` 算出的 `n = 1 − 1 = 0` ⇒ **只造一张**，正是原版的行为
        /// （原版这一支的闸门在词条 + `relatedCard1`，不看计数，新卡计数 = −1）。
        /// ⚠️ **别拿 `KeywordTable.FirstNumber(整串)` 取 N** —— 它会抓到伴生名里的数字
        /// （`Companion: DS8 Support Turret` 会读成 **8**）；判据必须只扫**冒号之前**那半段。
        ///
        /// ⚠️ **不动 `_numericKeywords`**（卡面角标那一列）：那个是**卡面**的事，
        /// 由表现层那一族管；这一条只修引擎读得到的 `_keywords`。两边的口径要不要对齐，
        /// 见本轮交件报告的「顺手发现」。
        /// </summary>
        void CollectCompanionKeyword(IEnumerable<string> keywords)
        {
            // ---- ① `desc` 里那一处 `Companion N?:`（只扫冒号之前，别抓到伴生名里的数字）----
            bool inDesc = false;
            int descN = 0;
            if (!string.IsNullOrEmpty(Desc))
            {
                var m = System.Text.RegularExpressions.Regex.Match(
                    Desc, @"companion\s*(\d*)\s*:",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    inDesc = true;
                    int.TryParse(m.Groups[1].Value, out descN);
                }
            }

            // ---- ② `keywords` 里那条 `Companion` 原文：在不在、写没写数字 ----
            bool inKw = false, kwHasNumber = false;
            if (keywords != null)
                foreach (string item in keywords)
                {
                    if (KeywordTable.Normalize(item) != KeywordTable.Companion) continue;
                    inKw = true;
                    if (KeywordTable.HasNumber(item)) kwHasNumber = true;
                    break;
                }

            if (!inDesc && !inKw) return;
            int value = descN >= 1 ? descN : 1;
            if (!inKw)
            {
                // `keywords` 里根本没有它 ⇒ 从 `desc` 登记（= `Ecstasy` 那条先例）
                _keywords[KeywordTable.Companion] = value;
            }
            else if (!kwHasNumber && descN >= 1)
            {
                // 裸词（`keywords` 里写的是没数字的 `Companion`）而 `desc` 有数字 ⇒ 以 `desc` 为准
                // （`TAU13 Pathfinder`：裸 `Companion` + `Companion 2: Marker Drone` ⇒ **2**）
                _keywords[KeywordTable.Companion] = descN;
            }
        }

        /// <summary>
        /// 本卡的**天赋名** —— `Talent: Witchfire` 里的那个 `Witchfire`。没有就是 null。
        ///
        /// **为什么要单独存它**：`talent` 和别的关键词不一样 —— 它的效果**不是卡面正文**，
        /// 而是「**去卡池里找一张同名的战术卡**，回合开始时塞进手牌」（规则书 `:218`
        /// 「回合开始时在手牌中生成临时战术」）。实测 **80 个天赋名里 72 个在卡池里查得到同名卡，
        /// 而且**全是 `tactic`**（`Witchfire` / `Path of the Seer` / `Flickerjump` …）。
        ///
        /// ⚠️ **名字到 `.` 或 `,` 为止**：实测 `Mekboy Gazmek` 的卡面是
        ///    `Talent: Mekaniak. Mob: Lower the cost…`（后面还接着别的关键词），
        ///    不切的话整串取下来会带上 `Mob:` 那一段。
        /// ⚠️ **查不到同名卡的 8 个**（遇上了**如实打日志**，不静默）：
        ///    `Duelist's Hubris` · `Excessive Vigour` · `Dok's Toolz` · `Da Bigger Dey Iz` ·
        ///    `Waaagh! Energy` · `'Uge Choppa` · `Euphoric Strike` —— 这 **7 个是真名字**，池里没有同名卡；
        ///    第 8 个**性质完全不同**，单独说：
        /// 🔴 `A random Black Legion Psychic Power`（挂在 `BL36 Sorcerer` / `BL5 Sylar Hexcorn` 上）——
        ///    ⛔ 原来这里写「**短语**不是名字，**正则误抓**的」：**那个定性错了**（2026-09-26 订正）。
        ///    它是**一条真形式** = 「**随机**从 `BlackLegion` × `subtype=Psychic Power` 的池子里抽一张」；
        ///    同族还有**玩家选**的那一种：`Choose an Ultramarines Psychic Power and put it in your hand`
        ///    （`Master of Arcana`）· `… choose a Codicil and put it in your hand`（`Author of the Codex`）。
        ///    ⇒ 那两个「选」我们**做了**（`CreatePool` 的 `psychic power → subtype` / `codicil → subtype`
        ///      + `EffectResolver.TakePickCard`）；但**「随机」这一支没人接到天赋这条路上**
        ///      ⇒ ~~`SpawnTalents` 查不到同名卡就只打日志 ⇒ **这两个督军的天赋现在是哑的**~~。
        ///      🔴 **2026-10-14 就地订正（铁律 5 · 账 `A1873`）**：**口径已换** —— `SpawnTalents` 现在
        ///         **先读真值表** `RuleEngine/Resources/talent_cards.json`（原版那条是**对象引用**，
        ///         `工具/gen_talent_cards.py` 产出、**85 张落表**），**查不到才退回按名字查池子**（老路没删）
        ///         ⇒ 上面那句「只打日志 / 天赋是哑的」**要按新口径重读**：真值 97 张里 **12 张落不下**，
        ///         其中 **10 张 = 我们池子里那张卡【名字与真值对不上】**（病根同 `A970`，门票在等远端 `allcards`）。
        ///      📌 **待办**（`项目任务.md`）；判据 = 用户 2026-09-26 拿着卡面指出来的。
        ///    📌 同轮还更正了一个数：第 5 个是 `Waaagh! Energy`（**不是** `Waaagh`）。
        /// </summary>
        public string TalentName;

        // ==================================================================
        //  「静态改战斗规则」（2026-09-14 A5 批 4）
        //
        //  这一族**不是效果**：没有 op、也不登记任何东西，只在**各自那一个读点**上现判一次。
        //  实测 5 句，4 句落在这里；第 5 句（`This troop attacks it`，`Hunta Rig`）是**一条 op**，
        //  归 `EffectText.TryForceAttack`。
        //
        //  ⚠️ 字段全部**从 `desc` 文本里识别**（我们上一版 Godot 复刻同一做法 —— `rule_core.gd:200-205`
        //     写着那张卡的 `keywords` 数组是空的，只能从 desc 认；**那是旁证、不是判据**）。
        //     **两个来源都扫**
        //     （`Desc` + `keywords`），理由同 `CollectWhenTriggers`：有卡把正文写在 `keywords` 里。
        // ==================================================================

        /// <summary>`This troop's Melee is always equal to its Health`（`Scarab Swarm`，Sautekh）。
        /// **读点**🔴 **2026-10-25（`E1` · 第三段）就地订正（铁律 5）：不再是 `RuleCore.FieldAttack`** ——
        /// 现在由 `Auras.Recompose` 的 ①·b 每趟重挂一条 **`IsSet`** 近战修饰
        /// （`Auras.MeleeEqualsHealthSource`，值 = 当时的 `Health`）；`UnitState.CurrentMeleeAttack`
        /// **命中即 `return`** ⇒ `addStats` 的近战加成一概不计（原版 `get_CurrentMeleeAttack` 的
        /// `buffType==70` 那一支，判据 `判据/战斗逻辑驱动_Stage2前置_第2轮.md` §1·7）。
        /// ⛔ 以前那句「换基础值、加值照常叠」**已作废**；`RuleCore.FieldAttack` 里那条特判**已删**。
        /// 后面那些加值（`Pack` 的 +N）**照常叠上去**。
        /// ⚠️ 「换掉基础值」而不是「换掉最终值」是**我们挑的**（规则书查不到这句的结算细则）——
        ///    卡面只说「always equal to its Health」，没说加值算不算。</summary>
        public bool MeleeEqualsHealth;

        /// <summary>`Any attack against your Warlord targets this troop instead.`（`Vargard Obyron`，Sautekh）。
        /// **读点**：`RuleCore.TryRedirectAttackToBodyguard`（由 `RuleCore.DeclareAttack` 调，
        /// 位置 = `IsValidTarget` **之后**、`Emit(EvtKind.Attack)` 之前）——
        /// 打督军时把目标改到**防御方场上槽号最小**的那个带它的单位身上。
        /// 🔴 **2026-10-10（`A1154`）起这一格的判据已查实**：原版是一条 `AbilityTrigger.AboutToAttack(280)`
        /// 的 ability（`_ResolveAttack` → `CheckUnitsCancellingAttack` → `HasCancelAttackAbility`
        /// → `CanTriggerAbility` → `ResolveCancelAttack` → `AbilityLogic.PlayAbility` 的
        /// `case 0xec` → `AddRedirectedAttack` → `BattleActionType.redirectedAttack(74)`），
        /// 四道闸 + 两条「别顺手改回去」的判据**全写在那个方法的注释里**（⛔ 别在这儿抄第二份）。
        /// ⚠️ **只剩两格还是旁证**（代码里如实标着，别当已查实读）：
        ///   ① 同方有 2 个以上替身时原版落在哪一个（我们取槽号最小 —— `rule_core.gd:4267` 同口径，非权威）；
        ///   ② `BattleManager.unitsInPlay` 里含不含督军（我们跳过督军）。
        ///   两格都要跑原版实况才能坐实：那张卡的 ability 资产在原版**远端 CCD、本地没有**。
        /// ⚠️ 我们上一版 Godot 复刻把它叫 `bodyguard`（`rule_core.gd:202` 从 desc 识别、`:4267` 做重定向）——
        ///   **那仍然只是旁证**；名字这里用卡面原话的意思（「替身」）。</summary>
        public bool Bodyguard;

        /// <summary>`This troop can ignore enemy units with Vanguard when attacking`（`Canoptek Wraith`，Sautekh）。
        /// **读点**：`RuleCore.IsValidTarget` 里 Vanguard 那一段 —— 有这个标记时**跳过**「只能打先锋」的限制。</summary>
        public bool IgnoresVanguard;

        /// <summary>`Costs 1 less for each card in enemy hand`（`Patriarch`，Genestealers），值是那个 N。
        /// **读点**：`RuleCore.CostOf` —— **每次现算**、**不登记 `ctx.CostMods`**
        /// （对手手牌一直在变，登记成快照当场就错了），和 `CostIfControls` 走同一条路。</summary>
        public int CostPerEnemyHandCard;

        // ==================================================================
        //  🆕 2026-09-16 **誓约（Oath）能力的三个开关** —— 全池各一张
        //
        //  卡面（三句，逐字）：
        //    · `Friendly [Oath] abilities apply an additional time.`（`UM84 Chaplain Cassius`）
        //    · `Oath abilities of friendly troops can be activated up to 3 times each turn.`（`UM106 Ferren Areios`）
        //    · `Oath abilities of friendly troops may be activated on later turns.`（`UM93`）
        //
        //  **原版出处**：三个 `DefinedTrait` —— `oathDouble = 1277`(0x4fd) ·
        //  `oathTripleActivation = 1278`(0x4fe) · `oathInAllTurns = 1276`(0x4fc)
        //  （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:132-135`）。
        //  读点：`BattleManager__IsThereDoubleOathEffect.c:33`（**扫同方场上、数带该 trait 的牌数**，
        //  消费在 `CardScript__ResolveActiveAbilityPlayed.c:66-72` = 基础 1 次 + 再来 N 次）·
        //  `CardScript__CanUseOathAbility.c:8`（跨回合豁免）与 `:16-20`（次数上限）。
        //
        //  ✅ **2026-10-19（`D28` 施工单 H）已改成照原版** —— 原来是「扫同方、找到源牌就用」
        //     （R2 子代理的建议，如实记成我们挑的），现在建了**授予层**：
        //     源牌在场 ⇒ 把这两个 trait 授予**同方友方部队**（督军不收，卡面写的是 `troops`），
        //     落在收件人自己的 `UnitState.OathTripleGranted` / `OathAllTurnsGranted` 上
        //     （写点 = `Auras.Recompose` 的「②·b 誓约授予层」，与光环同生命周期：
        //      来源离场由 `ClearAuraGrants` 整份收回 ⇒ 读点仍是**被激活那张牌自己**
        //      = 原版 `CardScript__CanUseOathAbility.c:8` / `:16` 的
        //      `EntityScript__HasCurrentTrait(param_1, …)`）。
        //     ⚠️ `oathDouble`（第三句）**不参与**这次改动 —— 原版
        //        `BattleManager__IsThereDoubleOathEffect.c:33` 本来就是扫同方数张数，那份照抄。
        //  ⚠️ 读点仍是两处：`RuleCore.OathActivationCap` / `OathAllTurns`（都读**收件人**那一格）
        //     与 `EffectResolver.ResolveOathAbility`（只读 `OathExtraReplays`）。
        // ==================================================================

        /// <summary>`Friendly [Oath] abilities apply an additional time` —— 友方誓约能力**多结算几次**。🔴 2026-11-02（`B117_F1`/`B117_F8`）就地订正：本 bool 由**正文文本**落值（`case "誓约加倍"`），而原版那一条（`BattleManager__IsThereDoubleOathEffect.c:33`）读的是 **trait 表**（`HasCurrentTrait(0x4fd)`）⇒ `RuleCore.OathExtraReplays` **不再读本字段**，改走 `HasOathDouble`（= `HasCurrentTrait("oathdouble")`，归一化见 `KeywordTable.Prefixes` 那三条 oath 变体）；本字段**保留**（数据/展示还认它），⛔ 别拿它当判据。</summary>
        // （本注释块**刻意保持两行**：`CardDef.cs` 有账按 `文件:行号` 引用，插行会让下面全部漂移 —— 铁律 18·b）
        public bool OathDouble;

        /// <summary>`Oath abilities of friendly troops can be activated up to 3 times each turn` ——
        /// 每回合激活上限 1 → **3**（`RuleCore.OathActivationCap`）。</summary>
        public bool OathTripleActivation;

        /// <summary>`Oath abilities of friendly troops may be activated on later turns` ——
        /// 豁免「**必须本回合部署**」与「每回合已激活过」两条默认限制
        /// （原版 `CardScript__CanUseOathAbility.c:8` / `:11-13`）。</summary>
        public bool OathInAllTurns;

        /// <summary>
        /// 识别「静态改战斗规则」那一族，返回**规则名**（`null` = 不是这一族）。
        ///
        /// **判据只此一处** —— `CollectStaticBattleRules`（真正填字段）与
        /// <see cref="HandledByOtherLayer"/>（让报表不再把它算成「不认识的句子」）都调它。
        /// </summary>
        static string MatchStaticBattleRule(string seg)
        {
            if (string.IsNullOrEmpty(seg)) return null;
            string t = seg.Trim().TrimEnd('.').Trim().ToLowerInvariant();
            if (t == "this troop's melee is always equal to its health") return "近战=生命";
            if (t.StartsWith("any attack against your warlord")
                && t.Contains("targets this troop instead")) return "替身";
            if (t == "this troop can ignore enemy units with vanguard when attacking") return "无视先锋";
            if (System.Text.RegularExpressions.Regex.IsMatch(
                    t, @"^costs\s+\d+\s+less\s+for\s+each\s+card\s+in\s+enemy\s+hand$"))
                return "按对手手牌数降费";
            // 🆕 2026-09-16 **誓约（Oath）的三条修饰句**（全池各一张，见各自字段的注释）——
            //    三句都是「改别的机制的规则」那一族（`资料/单位卡desc与光环_批次划分.md:167`），
            //    所以走这张表，**不进 `EffectText`**（那里一行都不用动）。
            //    ⚠️ 卡面把 `Oath` 印成一个图标，OCR 出来是 `[Oath]` —— 比较前**一律去掉方括号**。
            string tb = t.Replace("[", "").Replace("]", "");
            if (tb == "friendly oath abilities apply an additional time") return "誓约加倍";
            if (tb == "oath abilities of friendly troops can be activated up to 3 times each turn")
                return "誓约三次";
            if (tb == "oath abilities of friendly troops may be activated on later turns")
                return "誓约跨回合";
            return null;
        }

        void CollectStaticBattleRules(IEnumerable<string> keywords)
        {
            foreach (string seg in EffectText.Split(Desc)) AddStaticBattleRule(seg);
            if (keywords != null)
                foreach (string item in keywords)
                    foreach (string seg in EffectText.Split(item)) AddStaticBattleRule(seg);
        }

        void AddStaticBattleRule(string seg)
        {
            string what = MatchStaticBattleRule(seg);
            if (what == null) return;
            switch (what)
            {
                case "近战=生命": MeleeEqualsHealth = true; break;
                case "替身": Bodyguard = true; break;
                case "无视先锋": IgnoresVanguard = true; break;
                case "按对手手牌数降费": CostPerEnemyHandCard = ParseLeadingAmount(seg); break;
                // 🆕 2026-09-16 誓约三条（读点全在 `RuleCore` 的誓约那一段，**只此一处**）
                case "誓约加倍": OathDouble = true; break;
                case "誓约三次": OathTripleActivation = true; break;
                case "誓约跨回合": OathInAllTurns = true; break;
            }
        }

        static int ParseLeadingAmount(string seg)
        {
            var m = System.Text.RegularExpressions.Regex.Match(seg.Trim(),
                @"^costs\s+(\d+)\s+less", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return m.Success ? int.Parse(m.Groups[1].Value) : 0;
        }

        // ==================================================================
        //  🆕 2026-09-14 A7：**光环**（`X have Y` 那一族，全池 30 张）
        // ==================================================================
        //
        // **它是什么 / 语义权威**：`资料/常驻效果_数据与设计.md` §八（**别在这儿抄第二份**）。
        // **认句判据**：`Core/Aura.cs` 的 `Auras.TryParse`（全仓只此一处）。
        //
        // ⚠️ **为什么挂在 `CardDef` 上、而不是做成一条 op**：
        //   · 光环**没有触发时机** —— 它是**状态的生命周期**（来源在场就有效、离场就收回），
        //     做成 op 就会在「打出这张牌」时被结算一次，那是把常驻当成一次性的（设计稿 §8.4）。
        //   · 和 <see cref="WhenTriggers"/>（事件层）、<see cref="MeleeEqualsHealth"/>（静态改战斗规则）
        //     同一个形状：**卡表共享、一局里同一张卡可以有多份**，挂在 `CardDef` 上天然一致。
        //   · 全池实测这一族**只在单位卡 / 督军卡上**（`[tactic]` / `[defence]` **0 张**），
        //     而单位卡**不经过 `IsFullyParsed` 那三道闸**（三处消费点都带 `c.Type == "tactic"`）
        //     ⇒ **没有「必须让它解析得出来」的压力**，不必像 `costwhen` 那样造一条标记 op。
        //
        // 🔴 **读点还没接**（A7 第 3 步）：这一轮只做到「认出来 + 存下来」。
        //    在此之前，光环**不会生效** —— 这是**如实**的（不是静默失败），
        //    逐卡清单与「认了几张」在 `_tmp_view/adjacent_report.md` 与 `unit_desc_unparsed.txt` 里。

        readonly List<AuraSpec> _auras = new List<AuraSpec>();

        /// <summary>本卡登记的**光环**（可能为空表 —— 调用方别假设一定有）</summary>
        public IReadOnlyList<AuraSpec> AuraSpecs { get { return _auras; } }

        /// <summary>
        /// 扫 `desc` + `keywords`（理由同 <see cref="CollectWhenTriggers"/>：有卡把正文写在 `keywords` 里），
        /// 认得出的收进 <see cref="_auras"/>。
        /// ⚠️ **认不出的一句都不收** —— 判据全在 `Auras.TryParse`，这里只负责「认了才收」，
        /// 与 <see cref="AddWhenTrigger"/> 同一条纪律（**注册一条永远不会被消费的效果 = 骗玩家**）。
        /// </summary>
        void CollectAuras(IEnumerable<string> keywords)
        {
            foreach (string seg in EffectText.Split(Desc)) AddAura(seg);
            if (keywords != null)
                foreach (string item in keywords)
                    foreach (string seg in EffectText.Split(item)) AddAura(seg);
            // 🔴 **2026-10-19（第五十五会话 E10 · `SW38 Land Raider` · `E9` 的 β「判据冲突」）**：
            //    `desc` 源的缺口补丁（**只喂光环层**，不改解析输入 `Desc`，因而不动 `PinnedParseMd5`）。
            //    判据（两处独立、互相印证）：
            //      ① **官方本地化**（`资料/普查产出_1018/allcards_1350/localization_2026_decoded.json`
            //         `Card_Description/SW38` 的**英文列**）= `[[vanguard]]. Your Warlord has [[armour]] 2`
            //         （13 种语言逐列都在，中文 = `[[vanguard]]。你的战将有 [[armour]] 2`）；
            //         我们的 `descZh` 也早就是这一句 —— 只有**英文 `desc`** 是 `Vanguard` 一句
            //         （它走 PnP/OCR 那一层，`gen_cards_engine.py` 的口径是「只换 descZh、desc 不动」）。
            //      ② **SO** `cardAbilities[0]`：`trigger = 20 (WhileInPlay)` + `chosenAbility = 30 (buffOthers)` +
            //         `targetCriteria{ friendlyUnits, includeHero }` + `buffEffect{ buffType 1, armourChange 2 }`
            //         ⇒ 「友方英雄（= 督军）+2 护甲、来源在场期间持续」。
            //    ⇒ **E9 当时判「隐藏效果还是数据残留，未定」的那一格结案：是活数据**，
            //      PnP 卡面漏印了这一句。
            //    ⚠️ **数据侧的干净修法**（属卡牌/数据线）：把这句话加进
            //      `cardface_fixes.json` 的 `desc["Land Raider"]` 并重生成 —— 那会改解析输入、
            //      需要重钉 `PinnedParseMd5`/`play` 基线；本会话白名单只允许那两笔 ε 补丁 ⇒
            //      先在这里搭桥。等数据侧补上后，这张表**应当删空**（`AddAura` 按 `Source` 去重，
            //      重复也不会双算，但留着就是两份判据）。
            if (!string.IsNullOrEmpty(Id))
            {
                string[] extra;
                if (OfficialAuraSupplements.TryGetValue(Id, out extra))
                    foreach (string seg in extra) AddAura(seg);
            }
        }

        /// <summary>
        /// **官方本地化表里有、我们的 `desc`（PnP/OCR 那一层）里没有**的光环句。
        /// 键 = **卡 id**（不是一个卡名 —— 同名的跨阵营卡不少；现读 `Land Raider` 与
        /// `EC28 Chaos Land Raider` 是两张不同的卡）。
        /// ⚠️ 只喂 <see cref="CollectAuras"/>（光环层），**不**参与 `EffectText.Parse`。
        /// 每条都必须带出处，见上面那段注释（`SW38` = 官方 `Card_Description/SW38` + SO 的 WhileInPlay 能力）。
        /// </summary>
        static readonly Dictionary<string, string[]> OfficialAuraSupplements =
            new Dictionary<string, string[]>(System.StringComparer.Ordinal)
        {
            { "SW38", new[] { "Your Warlord has Armour 2" } },
        };

        void AddAura(string seg)
        {
            AuraSpec a;
            if (!Auras.TryParse(seg, out a)) return;
            // 同一句**别因为 desc 与 keywords 都写了就收两遍**（`CollectStaticBattleRules` 那边是 bool 幂等的，
            // 这里收的是列表，得自己去重）
            foreach (var old in _auras)
                if (old.Source == a.Source) return;
            _auras.Add(a);
        }

        // ==================================================================
        //  🆕 2026-09-14：**灵魂石能力**（`N [Spirit Stone]: …`）—— 灵族的阵营货币
        // ==================================================================
        //
        // **它是什么**：卡面「绿六边形 + 白数字」= **花 N 颗灵魂石激活它后面那一句**。
        //   原版 `AbilityTrigger.UseSpiritStone = 600`；代价 = 那张卡 600 能力的 `triggerValue`
        //   （`CardScript__CanUseSpiritStone.c:52` 读 `ability+0x20`），余额 = `GetCurrentSpiritStone()`
        //   （同文件 `:30-36`：要求 `余额 >= 代价` 且 `余额 >= 1`）。
        //
        // 🔴 **触发时机 = 打出这张卡时**（**不是**「回合内随时点」）。证据：`CanUseSpiritStone` 在
        //   dump 里**唯一**的调用点是打出牌协程
        //   （`BattleManager._ResolvePlayCardFromHand_d__447__MoveNext.c:719-731`），
        //   它在「从池中选一个」那一步当闸门。
        //   ✅ **2026-10-07 加固（A121）**：反编译里 **600 的发起源只有两处** ——
        //     `RawCardScript__OnCardPlayedWithTarget.c:66`（「打出一张带目标的牌」时，全库**唯一**
        //     一处 `TriggerAbilities(…, 600, …)` 调用点）· `CardScript__TriggerSpiritStone.c:16-18`
        //     （77 号动作那条）；**而扣石就在那个 600 分支里**（`RawCardScript__TriggerAbility.c:42-53`）
        //     ⇒ **正面支持「打出时」**（比上面那条更直接）。
        //   ⚠️ **口径来源 = 用户口径（2026-09-19）＋ 反编译有据；【实况未核】** —— 原版已关服 +
        //     手牌注入 `inj FAIL: empty Data`，本地核不了 ⇒ 别当成「实况验证过」。
        //     判据全文 → `资料/普查产出_1007/波7判据核查.md` §A121。
        //   ⚠️ **别和 `useWaystone` 混了** —— 那个（`BattleActionType = 76`）是**收集**：
        //      点场上那枚**灵族残骸／灵魂石**、把石头收进池子，
        //      而 `CanUseWaystone` **既不查余额、也不查这卡有没有 600 能力**，两条链互不调用。
        //      ⚠️ **2026-10-07 更正：原来这段写「『收集』那一半本版没做（要给单位加『翻面』
        //      这个棋盘状态，是独立一轮）」—— 旧闻，两句都已不成立**：
        //      ① 「收集」**2026-09-25 就做完了**（`RuleCore.CanCollectWaystone` `:3081` /
        //         `CollectWaystone` `:3103`：带 `Waystone.` 的单位死亡先留一具残骸体，**玩家点它才 +1**）；
        //      ② 「**翻面**」这个词**是错的** —— **不是翻面、更不是卡背**（原版卡牌族里没有
        //         flip/faceDown 字段、`ShowCardBack` 只给手牌用），实际是「**原卡变残骸体**」，
        //         见 `资料/查证_useWaystone_语义.md:19-29`。
        //      语义与出处见 `资料/查证_useWaystone_语义.md`。
        //   ⇒ 落到我们引擎：**单位卡在部署时结算**（`RuleCore.PlayCard`，排在 `Rally` 之前）；
        //     战术卡 / 天赋卡走 `PlayTactic` → `EffectText.Parse(card.Desc)`，**本来就会结算**。
        //
        // ⚠️ **为什么单独收一份、而不是让调用方自己 `Parse(Desc)`**：这和那 27 句
        //   「裸写效果、没有触发点」是同一个坑 —— **解析得出来 ≠ 有人消费**。
        //   把「这张卡有没有灵魂石能力、代价几颗」收成**一个读点**，
        //   激活那一步（`EffectResolver.ResolveSpiritAbility`）只问它 ——
        //   免得「谁算灵魂石能力」在两处各写一份（本工程的老坑）。
        //
        // ⚠️ **实测 2026-09-14**：全池 **28 张**带 `N [Spirit Stone]:` 前缀（全是 SaimHann：
        //   天赋 3 / 部队 16 / 计策 9），另有 1 张（`Path of the Seer`）是**句尾的「获得 1 颗」**
        //   —— 那是**名词不是费用**，不在这一族里。逐卡清单见 `资料/查证_裸写触发点_四批.md` §丙 文末「附录 · 灵魂石卡逐张核」
        //   （⚠️ 更正：原来指 `资料/灵魂石卡_逐张核.md`，2026-10-16 已并入）。

        readonly List<EffectOp> _spiritOps = new List<EffectOp>();

        /// <summary>
        /// 本卡「花 N 颗灵魂石激活」的那条 op（**没有就是空表**）。
        /// 代价在 <see cref="EffectOp.Cost"/>，货币恒为 `spirit`。
        /// </summary>
        public IReadOnlyList<EffectOp> SpiritOps { get { return _spiritOps; } }

        /// <summary>激活它要几颗灵魂石。**0 = 这张卡没有灵魂石能力**。</summary>
        public int SpiritCost { get; private set; }

        void CollectSpiritOps()
        {
            if (string.IsNullOrWhiteSpace(Desc)) return;
            // 🔴 **2026-10-11（`A1439`）：这一路收下来的 op，`EffectOp.Source` 与别处【逐字不同】。**
            //    · 本条走的是 `EffectText.Parse(Desc)`，挑 `CostKind == "spirit"` 的 op；
            //    · `1 [Spirit Stone]: Give +1 [Melee], …` 在 `ParseSegment` 里命中的是
            //      **付费前缀**那一支（`EffectText.cs` 的 `RePaid`），那一条把 `s` 换成
            //      **剥掉前缀之后的小写正文**（`s = low`）⇒ `Source` = `give +1 melee, …`
            //      （**小写**、无前缀、方括号已剥）。
            //    · `AddTriggerOp` 那一类（`Rally:` / `Slay:` …）走的是 `Parse(body)`，
            //      `Source` **保留原文大小写**（只剥方括号）。
            //    ⚠️ **2026-10-11 就地订正（铁律 5）**：账上原来写「本路 `Source` = **整句**
            //      （`1 [Spirit Stone]: Give +1 …`）」—— **按代码读不成立**：前缀在
            //      `ParseSegment` 里就被剥掉了，`Source` 里**没有**那段头。两条路真正不一致的
            //      是**大小写/归一化**（见上）。⚠️ 本条**没跑仪器复核**（本笔不跑），记成「按代码读」。
            //    ⇒ 不变的那条结论：**`Source` 不是身份键**，对账要比语义四样
            //      （先例 `工具/ruleprobe/WillRun.cs` 的 `Sig()`）。
            var ops = EffectText.Parse(Desc, out _, out _);
            if (ops == null || ops.Count == 0) return;
            foreach (var op in ops)
            {
                if (op.Cost <= 0) continue;
                // 判据**转** `EffectText.CostKindOf`（全仓唯一的货币名判据）—— 这里不自己认字符串
                if (EffectText.CostKindOf(op.CostKind) != "spirit") continue;
                _spiritOps.Add(op);
            }
            // 一张卡实测至多一条；取最大值纯粹是防呆（别让后来的数据静默只认第一条）
            foreach (var op in _spiritOps)
                if (op.Cost > SpiritCost) SpiritCost = op.Cost;
        }

        // ==================================================================
        //  🆕 2026-09-16 **誓约能力**（`Oath N: …`）
        //
        //  卡面形如 `Oath 1: Deal 1 damage` / `Oath 2: Gain Flank`（Ultramarines 一族）。
        //  `EffectText` 早就把 `Oath N:` 认成**付费前缀**（`ReOathPaid`，`CostKind = "oath"`），
        //  战术卡那一支也早就结算（`ResolveOne` 开头的付费分支）—— **唯独单位卡收不到正文**：
        //  正文靠 `AddTriggerOp` 按**触发名**（`Rally:` / `Strike:` …）登记，
        //  而 `oath` 既不在 `RoutableTriggers` 也不在 `BodyKeywords`
        //  ⇒ `TriggerOps("oath")` 恒为 null、那 22 张 Oath 单位的能力**一直是死的**
        //    （不报错、卡面也不打 `*` —— 静默）。
        //  这里照 `CollectSpiritOps` 的形状补上收集，**激活那一步**在
        //  `RuleCore.UseOathAbility` / `EffectResolver.ResolveOathAbility`。
        // ==================================================================

        readonly List<EffectOp> _oathOps = new List<EffectOp>();

        /// <summary>本卡「花 N 费激活」的誓约 op（**没有就是空表**）。代价在 `EffectOp.Cost`，货币恒为 `oath`。</summary>
        public IReadOnlyList<EffectOp> OathOps { get { return _oathOps; } }

        /// <summary>激活它要几费。**0 = 这张卡没有誓约能力**。</summary>
        public int OathCost { get; private set; }

        void CollectOathOps()
        {
            if (string.IsNullOrWhiteSpace(Desc)) return;
            var ops = EffectText.Parse(Desc, out _, out _);
            if (ops == null || ops.Count == 0) return;
            foreach (var op in ops)
            {
                if (op.Cost <= 0) continue;
                // 判据**转** `EffectText.CostKindOf`（全仓唯一的货币名判据）—— 和灵魂石那一段同一份
                if (EffectText.CostKindOf(op.CostKind) != "oath") continue;
                _oathOps.Add(op);
            }
            foreach (var op in _oathOps)
                if (op.Cost > OathCost) OathCost = op.Cost;
        }

        // ==================================================================
        //  🆕 2026-10-11 **信仰能力**（`N ☀: …` / `N [Faith]: …`）—— `A1452` ＋ `A1453`
        //
        //  卡面形如 `2 ☀: Gain Armour 1` / `8 [faith]: Deal 5 damage to all enemies`
        //  （Sororitas 一族）。`EffectText` 早就把它认成**付费前缀**
        //  （`RePaid` / `RePaidBare`，`PaidKind = "faith"`），**战术卡**那一支也照旧结算
        //  —— **唯独单位卡收不到正文**：正文靠 `AddTriggerOp` 按**触发名**登记，
        //  而 `☀` / `[faith]` 既不在 `RoutableTriggers` 也不在 `BodyKeywords`
        //  ⇒ `TriggerOps("faith")` 恒为 null、这批能力**一直是死的**
        //    （不报错、卡面也不打 `*` —— 静默）。
        //  这里照 `CollectSpiritOps` / `CollectOathOps` 的形状补上收集，**结算那一步**在
        //  `RuleCore.PlayCard` → `EffectResolver.ResolveFaithAbility`。
        // ==================================================================

        readonly List<EffectOp> _faithOps = new List<EffectOp>();

        /// <summary>
        /// 本卡「信仰达到 N 就能发动」的那几条 op（**没有就是空表**）。
        ///
        /// 🔴 **N 在 `EffectOp.Cost` 上是【阈值】，不是开销**（`A1453`）：结算层**一分信仰都不扣**
        /// （判据见 `EffectResolver.ResolveOneCore` 的 `kind == "faith"` 那一支）。
        ///
        /// 🔴 **为什么没有 `FaithCost` 这种「一个数」的属性**（对比 <see cref="OathCost"/> /
        ///    <see cref="SpiritCost"/>）：**一张卡可以有两条门槛不同的信仰段** ——
        ///    实测 `SOR27 Canoness` 是 `2 ☀:` ＋ `4 ☀:`、`SOR68 Sacred Rose Sister` 是 `2 ☀:` ＋ `4 ☀:`。
        ///    合成一个数（不管取 max 还是 min）都会**静默答错另一半**，所以这一族只有**逐条**的
        ///    `EffectOp.Cost`，谁要问门槛就问具体那一条。原版也是这个形状
        ///    （`CardAbility.triggerValue` 是**每条 ability 一个**，见下面那段判据）。
        ///
        /// **发起源（原版反编译，2026-10-11 逐条核过）** —— `AbilityTrigger.UseFaith = 605`
        /// 在全量反编译里只有**两处**被 `RawCardScript.TriggerAbilities` 发起：
        ///   · `RawCardScript__OnCardPlayedWithTarget.c:73` —— **打出一张卡时**，
        ///     且**只对 `cardType == 20 /*Tactic*/` 或 `== 40 /*Whispers*/`** 发（同处 `:66` 的
        ///     600 就在旁边，两者相邻 ⇒ 同族同形）；
        ///   · `CardScript__ResolveUnitSummoned.c:51` —— **一个部队入场时**，
        ///     且只对 `cardType == 0 /*Minion*/`、且「被召唤的就是这张卡自己」发。
        ///   ⇒ **它和灵魂石能力是同一形状**（打出/入场那一步自动结算，玩家不点按钮）。
        ///
        /// **门槛怎么判（原版）**：`CardAbility__CanTriggerAbility.c` 的 605 支 ——
        /// `iVar2 = PlayerManager__GetCurrentFaith(pm)`，再 `if (iVar2 < 1) return 0;`
        /// `if (iVar2 < *(int *)(ability + 0x20)) return 0;`（`+0x20` = `CardAbility.triggerValue`
        /// = 卡面那个 N，字段序 `trigger@0x10 / abilityContext@0x14 / priority@0x18 /
        /// playIcon@0x1c / triggerValue@0x20`，与 `CardAbility.cs` 的字段顺序逐一吻合）。
        /// ⇒ **`faith &gt;= N` 的阈值判定**，**没有任何扣除点**（`A1453`：`AddFaithMana` 全库
        /// 两个调用点全是「加」；`HasEnoughMana` 的四个池是 `0x4C/0x74/0x88/0x9C`，信仰在 `0xB0`
        /// 不在池里；`CardScript` 上**没有** `CanUseFaith` / 与 `CanUseSpiritStone` 对应的那一半）。
        ///
        /// ⚠️ **没有「本回合部署」「每回合 1 次」这两条限制** —— 那是 `CanUseOathAbility`
        /// （`CardScript__CanUseOathAbility.c:8` / `:16-20`）**誓约专属**的东西，604/605 那条路上没有。
        /// </summary>
        public IReadOnlyList<EffectOp> FaithOps { get { return _faithOps; } }

        void CollectFaithOps()
        {
            if (string.IsNullOrWhiteSpace(Desc)) return;
            var ops = EffectText.Parse(Desc, out _, out _);
            if (ops == null || ops.Count == 0) return;
            foreach (var op in ops)
            {
                if (op.Cost <= 0) continue;
                // 判据**转** `EffectText.CostKindOf`（全仓唯一的货币名判据）—— 和灵魂石/誓约那两段同一份
                if (EffectText.CostKindOf(op.CostKind) != "faith") continue;
                _faithOps.Add(op);
            }
        }

        /// <summary>
        /// **开局上手** —— 卡面 `Start the game with &lt;卡名&gt; in hand.`（2026-09-14 A5 批 4）。
        ///
        /// 实测**只 2 张督军**：`Logan Grimnar`（`Start the game with Tyrnak and Fenrir in hand.`）·
        /// `Sylar Hexcorn`（`Start the game with an Abaddon's Chosen in hand.`）。
        ///
        /// **它是开局长效，不是「结算得了的效果」** —— 解析层只负责把名字抽出来
        /// （<see cref="ExtractStartWith"/>），真正发牌在 `RuleCore.NewBattle` → `SetupStartWith`。
        /// ⚠️ 别把它做成一条 op：开局那一刻还没有「结算」这件事（那时连回合都没开始）。
        /// </summary>
        public readonly List<string> StartWithInHand = new List<string>();

        static readonly System.Text.RegularExpressions.Regex ReStartWith =
            new System.Text.RegularExpressions.Regex(
                @"^start\s+the\s+game\s+with\s+(?:an?\s+|the\s+)?(.+?)\s+in\s+hand\.?$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>`Start the game with an Abaddon's Chosen in hand.` → `Abaddon's Chosen`。
        /// 冠词 `a/an/the` 剥掉、句号剥掉。见 <see cref="StartWithInHand"/>。</summary>
        static string ExtractStartWith(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var m = ReStartWith.Match(text.Trim());
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        void CollectStartWith()
        {
            foreach (string seg in EffectText.Split(Desc))
            {
                string n = ExtractStartWith(seg);
                if (n != null && !StartWithInHand.Contains(n)) StartWithInHand.Add(n);
            }
        }

        void CollectTalent(IEnumerable<string> keywords)
        {
            TalentName = ExtractTalent(Desc);
            if (TalentName != null) return;

            // ---- 🆕 裸名写法之一：**正文里只有名字**（2026-09-14 A5 批 4）----
            //   实测 `Aun'Va`（`keywords:["Talent"]`，desc 就是 `Ethereal Supreme`）·
            //   `Azrael`（`keywords:["Agenda","Talent"]`，desc 第二段才是 `Supreme Grand Master`）。
            //   🔑 **卡面确实印着** `[Talent 图标] Talent: <名>` —— 2026-09-14 照成品卡图逐张核过
            //      （铁律 7），是**数据管线把图标和 `Talent:` 前缀剥掉了**。
            //   ⚠️ 闸门是「本卡**确实有** `Talent` 这个关键词」—— 没有这个闸，`Deal 3 damage`
            //      这类正文也可能被当成名字（那是**静默**地把整句效果吃掉）。
            if (HasTalentWord(keywords))
            {
                foreach (string seg in EffectText.Split(Desc))
                {
                    string n = ExtractBareTalentName(seg);
                    if (n != null) { TalentName = n; return; }
                }
            }

            if (keywords == null) return;
            foreach (string item in keywords)
            {
                TalentName = ExtractTalent(item);
                if (TalentName != null) return;
                // ---- 🆕 裸名写法之二：**名字只在 `keywords` 数组里** ----
                //   `Preacher`（`keywords:["Talent","Hymn of Battle"]`，desc 是 `5 [faith]: Gain Shield`）·
                //   `Abaddon the Despoiler`（`keywords:["Chosen of the Four"]`，desc 与这一项**一字不差**；
                //   它连 `Talent` 这个词都没有 ⇒ 判据退一步：**这一项等于整条 desc**）。
                string bare = ExtractBareTalentName(item);
                if (bare == null) continue;
                // 🔴 **已知关键词必须排掉**（2026-09-14 实测踩到）：`Psychophage` 的
                //    `keywords:["Rally","Talent"]` —— 那两个词**本身也「像名字」**
                //    （首词大写、无数字、一个词），不排的话天赋名会变成 `Rally` 这种**关键词词形**，
                //    然后 `SpawnTalents` 每回合去找一张叫 `Rally` 的卡（永远找不到、还天天报错）。
                //    判据转调 `KeywordTable.Normalize`（**只此一份**）。
                if (KeywordTable.Normalize(item) != null) continue;
                if (HasTalentWord(keywords)
                    || string.Equals(item.Trim(), (Desc ?? "").Trim(), System.StringComparison.Ordinal))
                {
                    // ⚠️ 这一项 `Normalize` 认不出（它不是关键词），但**天赋层认领了它** ⇒
                    //    从「被丢掉」名单里撤掉，否则自检会把它当成静默丢弃、**误判红**（2026-09-15 实测）。
                    KeywordTable.ClearDropped(item);
                    TalentName = bare;
                    return;
                }
            }
        }

        static bool HasTalentWord(IEnumerable<string> keywords)
        {
            if (keywords == null) return false;
            foreach (string k in keywords)
                if (k != null && k.Trim().Equals("Talent", System.StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        /// <summary>动词开头的一律**不是名字**（`Deploy a Shock Trooper` / `Gain Shield` …）。
        /// 见 <see cref="ExtractBareTalentName"/>。</summary>
        static readonly string[] NotANameFirstWord =
        {
            "deal", "give", "gain", "draw", "destroy", "heal", "deploy", "return", "create",
            "lower", "reduce", "attack", "costs", "cost", "have", "has", "is", "are", "was",
            "can", "take", "takes", "spend", "discard", "choose", "target", "make", "put",
            "remove", "set", "double", "stun", "trigger", "add", "roll", "reveal", "shuffle",
        };

        /// <summary>
        /// 这一段像不像**一个天赋名**（裸名写法）。
        ///
        /// 判据**收得很紧**（宁可漏也不要认错 —— 认错会把一整句效果正文当成天赋名，是静默错）：
        ///   · 不含 `:`（`Duty: …` / `Rally: …` 是**别的**关键词，各有各的层）
        ///   · 不含方括号（图标残留）
        ///   · **不含数字**（`Blast 2` / `Armour 1` 是关键词，不是名字）
        ///   · **1~4 个词**、首词**大写**、且首词**不是动词**（见 <see cref="NotANameFirstWord"/>）
        ///
        /// 实测能过的就这三个：`Ethereal Supreme` · `Supreme Grand Master` · `Chosen of the Four`。
        /// ⚠️ 它只是**候选**，调用方还要过「本卡确实有 `Talent` 关键词」或「与整条 desc 一字不差」
        ///    这两道闸之一（见 `CollectTalent`）。
        ///
        /// 🔴 **2026-10-18（`A1078`）：可见性从 `private` 放到 `internal`** —— 同一个程序集里的
        ///    `CreatePool.StripTalentSegments`（规则② 剥天赋段）要**转调这一份**，别在那边另写一份
        ///    「像不像天赋名」的判据（两处写同一条规则 = 迟早不一致，工程红线）。
        ///    ⚠️ **调用方仍然要自己上第二道闸** —— 这个函数只答「像不像名字」，
        ///    不答「是不是**本卡**的天赋名」（`CreatePool` 那边用的是 `== self.TalentName`）。
        ///    ⛔ 不放到 `public`：`internal` 足了（`RuleEngine/Core/` 无 asmdef ⇒ 同一程序集），
        ///    对外少一个会把整句效果正文吃掉的启发式入口。
        /// </summary>
        internal static string ExtractBareTalentName(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string t = text.Trim().TrimEnd('.', ' ').Trim();
            if (t.Length == 0) return null;
            if (t.IndexOf(':') >= 0) return null;
            if (t.IndexOf('[') >= 0 || t.IndexOf(']') >= 0) return null;
            foreach (char ch in t) if (char.IsDigit(ch)) return null;
            string[] w = t.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (w.Length == 0 || w.Length > 4) return null;
            if (!char.IsUpper(w[0][0])) return null;
            string first = w[0].ToLowerInvariant();
            foreach (string bad in NotANameFirstWord) if (first == bad) return null;
            return t;
        }

        /// <summary>`Talent: &lt;名&gt;` 里那个名字（切到 `.` / `,` 为止）。没有就是 null。
        ///
        /// <para>⚠️ **2026-10-14（账 `A1873`）由 `private` 改成 `internal`** —— 现在有**两个**调用点，
        /// 两处必须是**同一份抽法**（否则 `EffectOp.Payload` 与 <see cref="TalentName"/> 会各切一份）：
        /// ① `CollectTalent`（认卡那一路）；② `EffectText.TryTalent`（`Talent:` 那一行的**标记 op**）。</para>
        /// </summary>
        internal static string ExtractTalent(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            // ⚠️ **方括号写法要认**（2026-09-14 A5 批 3）：`[Talent]: Catechism of Death`
            //    （`Chaplain Cassius`）—— 卡面把关键词印成图标，OCR 出来就是方括号。
            //    不归一的话 `IndexOf("Talent:")` 找不到（中间隔着 `]`）⇒ 这一句一直挂在
            //    「完全不认识」里，而 `Talent:` 本来是**已经实现**过的一族（`TalentName`）。
            string t2 = System.Text.RegularExpressions.Regex.Replace(
                text, @"\[\s*talent\s*\]", "Talent",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            int i = t2.IndexOf("Talent:", System.StringComparison.OrdinalIgnoreCase);
            if (i < 0) return null;
            string rest = t2.Substring(i + 7);
            int end = rest.Length;
            for (int k = 0; k < rest.Length; k++)
                if (rest[k] == '.' || rest[k] == ',') { end = k; break; }
            string name = rest.Substring(0, end).Trim();
            return name.Length == 0 ? null : name;
        }

        /// <summary>
        /// 第 <paramref name="i"/> 段连同它的**后继分句**拼成的那条触发正文（不是触发前缀开头就原样返回）。
        ///
        /// 🔑 **为什么要跨句**（2026-09-14 A5 批 3）：我们上一版 Godot 复刻（**旁证**）的
        /// 分段规则写着（`d:/warpforge/scripts/rule_core.gd:291`，⚠️ 2026-10-18 更正：原来这里写
        /// 「**参考实现**的分段规则写得明明白白」= 把 gd 当判据，错 —— 它只是我们自己的复刻）：
        ///   &gt; `## 分段规则: 关键词前缀 ":" 后文本到下一前缀为止 (段落内句号不断段)`
        /// **真判据是卡面** —— 卡面确实这么印：`Rally: Deal 3 damage to an enemy. **If it has Flying, deal 6 damage instead**`
        /// 是**一条**正文。我们原来按句收 ⇒ **42 张卡**的尾句被整段丢掉
        /// （实测其中 **18 条今天就解析得出**，等于白丢）。
        ///
        /// ⚠️ **但不能照搬上一版复刻的「一直到 desc 结尾」** —— 那 42 张里有 **12 张**的尾句
        /// 根本不是这条正文：`Talent:` / `Companion N:` / `When …` / **回合起止句** / 光环句 /
        /// **付费激活前缀**（`Oath 2:` / `6☀:` / `2 :`）。照抄的后果是**双重触发**
        /// （`Grot Orderly` 的回合起止句会被 Rally 和回合段各放一次）与**乱扣费**
        /// （`Chapter Champion` 的 `Oath 2:` 会被 Codex 触发顺带付掉）。
        /// ⇒ 遇到 <see cref="StartsAnotherThing"/> 认出来的「另一件事的开头」就**停**。
        /// </summary>
        static string TriggerBodyAt(List<string> segs, int i)
        {
            string first = segs[i];
            if (first == null) return null;
            if (first.IndexOf(':') <= 0) return first;      // 没有前缀 ⇒ 原样交回（`AddTriggerOp` 自己会拒）
            var sb = new System.Text.StringBuilder(first.Trim());
            for (int j = i + 1; j < segs.Count; j++)
            {
                string nx = (segs[j] ?? "").Trim();
                if (nx.Length == 0) continue;
                if (StartsAnotherThing(nx)) break;
                // ⚠️ **分隔符要补回来**：`EffectText.Split` 是**吃掉句号**的（按 `.`/换行切完再 `Trim`）
                //    ⇒ 用空格拼会把这几个分句**粘成一句连写**（`… an enemy If it has Flying, deal 6 …`），
                //    解析结果整个变样（2026-09-14 实测撞到：普查里 rally/duty/slay 各差 1~2 张）。
                //    卡面这两种分隔（句号 / 换行）在解析层是等价的（`Split` 两种都切），统一补成 `. `。
                sb.Append(". ").Append(nx);
            }
            return sb.ToString();
        }

        /// <summary>
        /// `When &lt;事件&gt;, &lt;正文&gt;` 那条路的**跨句并接** —— 第 <paramref name="i"/> 段连同它的
        /// **后继分句**拼成一条正文（不是 `When …` 开头就**原样返回**，与从前一字不差）。
        ///
        /// 🔑 **为什么要跨句**（2026-10-11 · `A1471`）：卡面把一条能力**印成两句**，判据 = 成品卡图
        /// （铁律 7）：`DA25 Techmarine` 的
        ///   `When a friendly Vehicle attacks, gain 1 [Quest Point]. If it survives, heal 3 to it`
        /// （`d:/2/Warpforge部队卡片/Dark Angels/3部队/Warpforge_25_Techmarine.png`，逐字核过）
        /// —— 那个 `If it survives, heal 3 to it` 是**同一条 `When` 的尾句**，不是另一件事。
        /// 原来这里**一段一段单独送**进 `AddWhenTrigger` ⇒ 尾句落进 ② 的降费句式就 `return`
        /// ⇒ `DA25` 的 `heal 3`（`condKind=targetsurvives`）**一条 op 都没进卡表**
        /// （卡面印着、机制静默不发生 = 本工程红线）。
        /// ⚠️ **同族的先例**：`TriggerBodyAt`（带正文关键词那条路）**早就**这么并句，
        /// 本方法只是把**同一份停句判据**（<see cref="StartsAnotherThing"/>）搬到 `When` 这条路上，
        /// ⛔ 不另写一套「哪一句属于上一条」的规则。
        ///
        /// ⚠️ **实测面（静态扫全池 1126 张）**：会因此多并到一句的**只有 `DA25` 一张**
        /// （`Desc` 里 `When …` 段之后还有没被 <see cref="StartsAnotherThing"/> 拦下的段的卡，
        /// 全池就这一张）⇒ 本改动**动不到别的卡**。
        /// ⚠️ **只在 `Desc` 那一侧并**（`keywords` 数组里的条目是「一条一条」的，照旧单独送）。
        /// </summary>
        static string WhenBodyAt(List<string> segs, int i)
        {
            string first = segs[i];
            if (first == null) return null;
            string s = first.Trim();
            // 不是 `When …` / `Whenever …` 就**原样交回**（别的段的行为与改动前完全相同）
            if (!s.StartsWith("When ", System.StringComparison.OrdinalIgnoreCase)
                && !s.StartsWith("Whenever ", System.StringComparison.OrdinalIgnoreCase)) return s;

            var sb = new System.Text.StringBuilder(s);
            for (int j = i + 1; j < segs.Count; j++)
            {
                string nx = (segs[j] ?? "").Trim();
                if (nx.Length == 0) continue;
                // 停句判据**转调** `StartsAnotherThing`（`TriggerBodyAt` 用的是同一份）
                if (StartsAnotherThing(nx)) break;
                // ⚠️ 分隔符要补回来：`EffectText.Split` 是**吃掉句号**的（与 `TriggerBodyAt` 同一个坑、
                //    同一个拼法 `. `），用空格拼会把两句**粘成一句连写**、解析结果整个变样。
                sb.Append(". ").Append(nx);
            }
            return sb.ToString();
        }

        /// <summary>
        /// 这一句是不是「**另一件事的开头**」—— 触发正文到它为止（判据只此一处，
        /// 见 <see cref="TriggerBodyAt"/> **与** <see cref="WhenBodyAt"/>）。
        ///
        /// 停的六种情形，每一种都有实测卡当依据：
        ///   ① **另一个触发前缀**（`Rally:` / `Strike:` …）—— `Incursor` 的 `Rally: … . Oath 2: …`
        ///   ② **付费激活前缀**（`Oath 2:` / `6☀:` / `2 :` / `(1) …`）—— `Dominion Superior` / `Celestian Superior`
        ///   ③ **`When …` / `Whenever …`** —— 那是**事件层**的地盘（`Ravenwing Champion`）
        ///   ④ **`Talent:` / `Companion N:`** —— 另两层（`Biophagus` / `Pathfinder`）
        ///   ⑤ **回合起止从句** —— `Grot Orderly`（不停就是**双重触发**）
        ///   ⑥ `For the rest of this battle|match, …` —— 常驻效果那一族
        /// </summary>
        static bool StartsAnotherThing(string seg)
        {
            string low = (seg ?? "").Trim().ToLowerInvariant();
            if (low.Length == 0) return true;

            // ① 触发前缀（用**同一份** `BodyKeywords` 判，别另写一份词表）
            string t = EffectText.NormalizeIconPrefix(low);
            int c = t.IndexOf(':');
            if (c > 0)
            {
                string head = t.Substring(0, c).Trim();
                // 🔴 **2026-10-11（`A1469` 同一根因）：改用 `IsBodyKeywordHead`** ——
                //    `IsBodyKeyword` 是整词精确等值、**看不见带参数的头**（`Ecstasy N:`），
                //    于是 `Slay: … . Ecstasy 3: …` 那种卡面（`EC28`，照成品卡图核过）
                //    会把 `Ecstasy` 那半**并进 `Slay` 的正文**。
                if (IsBodyKeywordHead(head)) return true;
                // ② 付费激活：`oath 2` / `2` / `6☀` / `(1)`
                if (head.StartsWith("oath ")) return true;
                if (head.Length > 0 && (char.IsDigit(head[0]) || head[0] == '(')) return true;
            }

            // ③④⑥ 别的层 / 别的族的地盘
            if (low.StartsWith("when ") || low.StartsWith("whenever ")) return true;
            // ④ `Talent:` / `Companion N:` —— 另两层（`Biophagus` / `Pathfinder`）
            //   ⚠️ **`Companion` 卡面上有两种写法，两种都要认**（`A1449`，2026-10-10）：
            //      · 带数字 `Companion 2: Missile Drone`（`TAU13 Pathfinder`）
            //      · **不带数字** `Companion: DS8 Support Turret`（`TAU28 Strike Team`，照成品卡图核过）
            //   原来只判 `companion `（**带一个空格**）⇒ 无数字那种**不停句**：
            //   `Rally: … . Companion: …` 会被 `Rally` 的正文**静默吞并**（`TriggerBodyAt` 往后并句）。
            //   `Talent` 同族，一并把两种形式收全（今天池里 0 张 `Talent N:`，但同族要有）。
            if (low.StartsWith("talent:") || low.StartsWith("talent ")
                || low.StartsWith("companion:") || low.StartsWith("companion ")) return true;
            if (low.StartsWith("for the rest of")) return true;

            // ⑤ 回合起止从句（判据转调 `EffectText.AtTurnClauses`，不另写正则）
            if (EffectText.AtTurnClauses(seg).Count > 0) return true;

            return false;
        }

        void AddTriggerOp(string seg)
        {
            if (string.IsNullOrEmpty(seg)) return;

            // 🔴 **2026-09-14 修**：句首那个**图标字形**必须先剥掉 —— 卡面把触发关键词印成图标、
            //    OCR 出来就是那个符号（`Hrolf the Ironhowl` 的
            //    `Friendly Beasts cost 1 less.⚡ Rally: Stratagems in your hand become …`）。
            //    不剥的话 `head` = `⚡ rally`，和 `Rally` **永远对不上** ⇒ 触发正文一条都登记不上、
            //    整张卡的效果**静默不发生**（卡面明印着 —— 本工程的静默失败红线）。
            //    判据**转调** `EffectText.StripLeadingIcons`（`ParseSegment` 句首用的是同一份，别另写）。
            // ⚠️ **`[Codex] …` 那种方括号写法故意不在这儿归一** —— 它不是「一条触发正文」，
            //    是**主效果的附加条件**（`Death from Above`：`Deal 4 damage. [Codex] Deal 1 additional damage.`），
            //    归一会把 `codex: deal 1 additional damage` 当成独立触发**登记两次**。
            //    实测：加上 `NormalizeIconPrefix` 之后，`TestCodex` 那条反例立刻变红
            //    （「`[Codex] …` 不算裸写正文」）—— 所以这里**只剥字形、不认方括号**。
            seg = EffectText.StripLeadingIcons(seg);
            if (string.IsNullOrEmpty(seg)) return;

            int c = seg.IndexOf(':');
            if (c <= 0) return;

            // ⚠️ 这里**只小写后直接比**，不借 `KeywordTable.Normalize` ——
            //    那个是**前缀匹配**，`Pray: …` 会被它当地图炮；而且我们要的是「整词就是触发名」。
            //
            // 🆕 2026-09-14：**带数值后缀的触发名**（`Ecstasy 2:` / `Ecstasy 5:`）。
            //   原来这里是**整词严格相等**，`"ecstasy 2"` 对不上 `"ecstasy"`
            //   ⇒ 卡面上那 9 条 `Ecstasy N:` 的正文**一条都收不到**（而卡面照旧打 `*`，静默）。
            //   ⇒ 尾巴上的数字**剥掉再比**。
            // 🔴 **2026-10-11（`A1469`）：那两行抽成了 `StripParamSuffix`（判据只此一份）** ——
            //   三处「这一段是不是**另一件事的开头**」的守卫原来各写一份「整词精确等值」，
            //   于是**守卫那一方**看不见 `Ecstasy N:`（后果见 `IsBodyKeywordHead` 的注释）。
            //   本处行为**一字不变**（`num` = 剥下来的那个数，没剥 = null）。
            string headNum;
            string head = StripParamSuffix(seg.Substring(0, c), out headNum);
            if (!IsRoutableTrigger(head)) return;
            // 🔴🆕 **2026-10-21（账 `A1566`）：存进 `_triggerOps` 的键必须是【规范键】。**
            //    `head` 是**卡面原文**（小写），而本表**所有读点**传的都是**规范键**：
            //    `TriggerOps(kw)` / `TriggerText(kw)` / `FireTriggerAt(ctx, u, KeywordTable.X, …)` /
            //    `WhenEvent` / `UnitState.FxOps` / `SceneSig(EvtKind.Trigger, "landing")` 那一族。
            //    ⇒ 卡面用**第二种拼法**时（`About To Attack: …` vs 连写 `AboutToAttack: …`）
            //    键对不上 ⇒ 正文**收下来了却读不到** —— `TriggerOps` 返回 null、`FxOps` 恒 null，
            //    **静默**（正是本工程红线那一类：卡面印着、机制不发生）。
            //    🔑 **判据复用 `KeywordTable.Normalize`（《前缀表》那一份，⛔ 别在这儿再写一张拼法表）**，
            //    但**只用来算键、不用来判「这算不算一个可路由触发」** —— 后者仍是上面那句
            //    `IsRoutableTrigger(head)` 的**整词精确等值**（`Normalize` 是**前缀匹配**，
            //    `Rally 2:` 那种会被它放行 ⇒ 拿它当路由判据会把不该收的收下来）。
            //    ⚠️ **影响面已量**：对**今天每一个单词路由词**它都是**恒等**
            //    （`Normalize("rally") == "rally"` … 逐条列在报告里），只有
            //    `about to attack` 这种**多词变体**才真的换键 ⇒ **对现有卡池零影响**
            //    （`cards_engine.json` 1126 张里 `about to attack` 出现 **0** 次）。
            string key = KeywordTable.Normalize(head) ?? head;
            // 🔴 **2026-10-23（`T03` / `D15`）：「先到先得」改成【同文去重 + 不同文全收】。**
            //   判据 = 原版触发是**逐 `CardAbility`** 判的（`RawCardScript__TriggerAbilities.c:108,207`
            //   遍历 `cardAbilities` 列表、每条各判各发，**同一 trigger 有多条就多条全触发**）。
            //   我们按**关键词**路由（一张卡一个键）⇒ 同一个词出现两次时，
            //     · **正文逐字相同的**（`desc` 与 `keywords` 数组里各存一份的同一条）⇒ 去重
            //       （否则会结算两遍，那是静默翻倍 —— 这也是原来「先到先得」真正在挡的东西）；
            //       🔴 **2026-10-23 追加**：「逐字相同」改由 <see cref="SameTriggerBody"/> 判 ——
            //       同一句的**两种截法**（`desc` 跨句收、`keywords` 只印第一句）也算同文，
            //       否则 `EC33 Alluress` 的 Rally `-2/-2` 会结算两遍（见那个方法的 doc）。
            //     · **正文不同的**（原版两条独立 ability）⇒ **追加**到同一个键（都触发，按出现顺序）。
            //   ⚠️ **如实标着的已知简化**：原版每条 ability 有自己的 `priority`（分道），
            //     我们 `_triggerPriority` 是**按键**存的 ⇒ 追加进来的第二条沿用同一个道。
            //     今天全池没有一张卡同时带两条不同正文的同名触发（见报告），这条简化暂不可观测。

            // 剥下来的那个数交给 `EcstasyX` 当**第二档**来源（第一档是正文里的正则）
            if (headNum != null && key == KeywordTable.Ecstasy)
            {
                int n0;
                if (int.TryParse(headNum, out n0) && n0 > 0 && _ecstasyN <= 0) _ecstasyN = n0;
                // 🔴 **顺手把关键词本身也登记上**（2026-09-14）。实测 `Maulerfiend` 的
                //    `keywords` 数组里**根本没有 `Ecstasy`**（只有 `Armour 1` / `Strike`），
                //    而它的 `desc` 就是 `Ecstasy 5: Double this troop's …` ⇒
                //    `Has("ecstasy")` 恒为假 ⇒ **机制静默不跑**。
                //    收下正文的同时登记关键词，别让结算层再去各判各的。
                //    ⚠️ **2026-10-11 就地订正（铁律 5）**：这句说的是**写它当时**的卡表 ——
                //    现核 `cards_engine.json`，`EC39 Maulerfiend` 的 `keywords` 是 `['Ecstasy 5']`
                //    （**有** `Ecstasy`）⇒ 那个「恒假」的场景今天不复现。
                //    这一行**照旧保留**（它是「输入侧缺词」的兜底，不是只为那一张写的）。
                if (!_keywords.ContainsKey(key)) _keywords[key] = _ecstasyN > 0 ? _ecstasyN : 1;
            }

            string body = seg.Substring(c + 1).Trim();
            if (body.Length == 0) return;

            // 正文交给**战术卡那个解析器**；解析不出来就**不收**（保持「卡面标 *」的诚实）
            //
            // 🔴 **2026-10-11（`A1439`）：`EffectOp.Source` 的**口径**在这里写明（别拿它当身份键）**
            //    —— 本路存的是 `Parse(body)`，而 `body` = **冒号后那半句**（触发头不在里面）；
            //    `ParseSegment` 还会**把方括号剥掉、大小写照原文留**
            //    （`EffectText.ParseSegment` 里 `s = s0.Replace("[","").Replace("]","")`）。
            //    同族另一路（`CollectSpiritOps`）的 `Source` **不是同一个字符串**：那张卡走的是
            //    **付费前缀**分支，而那一条会把整串**转成小写**（同函数里 `s = low`）。
            //    ⇒ **同一个 `EffectOp` 概念，两条路的 `Source` 逐字对不上**。
            //    ⚠️ **2026-10-11 就地订正（铁律 5）**：账上原来写「本路 `Source` = 正文半句、
            //    `CollectSpiritOps` 那路 = **整句**（`1 [Spirit Stone]: Give +1 …`）」——
            //    **后半句按代码读不成立**（那一路也把前缀剥掉了，见 `CollectSpiritOps` 的同名注释），
            //    两条路真正**逐字不同**的是**大小写/归一化**（本路留原文大小写、那一路被转成小写）。
            //    ⚠️ **本条的实测复核还没做**（要跑探针；本笔不跑仪器）⇒ 记成「按代码读」，
            //    ⛔ 别当成「跑出来的」。**结论不变**：`Source` 不能当身份键。
            //    ⇒ 拿 `Source` 逐字对账的探针一定会误报「收漏」：**先例**
            //    `工具/ruleprobe/WillRun.cs:97-104` 的 `Sig()` 就**故意不把 `Source` 算进 op 身份**
            //    （只比 `verb / amount / payload / target`）。
            //    ⛔ 新写对账工具照它办，别自己发明第三种口径。
            // 🔴 **2026-10-21（账 `A1631`）：这两个出参原来【两个都丢】** ——
            //    `EffectText.Parse(body, out _, out _)` ⇒ 同一段正文里
            //    **解得出的那几句被收下、解不出的那几句不留痕**。
            //    后果（假绿）：任何「`TriggerOps(kw) != null` ⇒ 这条正文没问题」的判据
            //    （含 `BodyResolves` 与 `UnitState.FxOps` / `EffectUnparsed` 那一族）
            //    在**半懂**那一档一律报「没问题」。**实测面**（全池 `TriggerTexts` 370 条）：
            //    `EC8 Alluress` 的 `rally` —— 正文
            //    `Give -2 [Attack] and -2 [Ranged] to an enemy troop. Friendly Daemonette have Flank`
            //    里第二句**整句认不出**（`un=1`），而 `BodyResolves(rally)` 照旧 `true`。
            //    ⇒ 现在**留痕**（账目见 <see cref="TriggerBodyGap"/> / <see cref="TriggerBodyGaps"/>），
            //    并给「这条正文**全懂**了吗」单开一个判据 <see cref="BodyFullyResolves"/>。
            //    ⚠️ **只对「收下来了」的正文留痕**（`ops.Count > 0` 那一档）——
            //    「整条都不懂」（`ops` 为空 ⇒ 本函数直接 return、`_triggerOps` 里没有这一格）
            //    是**另一档**，它本来就被 `TriggerOps(...) == null` 如实反映（卡面打 `*`）。
            List<string> unparsedSegs, partialSegs;
            // 🆕 2026-10-19（`A1960`）：`card: this` —— 触发正文这一路和整条 `desc` 那一路
            //   （`EffectResolver.PlayerChooseOps` / 结算）必须用**同一份注入判据**，否则
            //   「面板问了 / 结算没消费」或反过来。注入的 `choosecard` 的 `Source` 是固定串
            //   （`EffectText.ChoiceResolutionSource`）⇒ 两路的 `AskKey` 逐字相同，`AskOwners` 认领得上。
            // 同文去重（见上面 `D15` 那段）：同一段正文只收一次
            List<string> bodies;
            if (!_triggerBodies.TryGetValue(key, out bodies))
            {
                bodies = new List<string>();
                _triggerBodies[key] = bodies;
            }
            // 🔴 **2026-10-23（`EC33` 双结算）：去重键从「整串相等」放宽到「同一条正文的
            //   两种截法」（`SameTriggerBody`）。** 整串相等挡不住「`desc` 跨句收、`keywords`
            //   只印第一句」这两份**长度不同**的同一段正文（实测 `EC33 Alluress` 的 `rally`
            //   `-2/-2` 因此结算了两遍）。判据与反例全写在 `SameTriggerBody` 的 doc 里。
            for (int i = 0; i < bodies.Count; i++)
                if (SameTriggerBody(bodies[i], body)) return;

            var ops = EffectText.Parse(body, out unparsedSegs, out partialSegs, card: this,
                                       alternativeActionBody: IsActiveActionKeyword(key)); ApplyUniformTriggerTa(ops, key);   // 🔴 2026-11-02（`B116_W39` · `ENG-16`①）：**触发正文的 op 也挂 `abilityTargets` 的 `ta`** —— `EffectText.AssignAbilityTargets` 的片段支只在「`ta` 条数 == op 条数」时才挂（`taOk`），而 `TL30 Tyrannofex`（`Strike: Deal 1 damage to a random enemy, 8 times`）的正文塌成 **1 条 op + `repeatTimes=8`**、`ta` 有 **8 格** ⇒ 一格都挂不上 ⇒ `op.SubjectTargetsAffected = -1` ⇒ `EffectResolver.ResolveTargetsCore` 的 `chosen` 兜底（`EffectResolver.cs:1966` 的 `op.SubjectTargetsAffected < 0`）会把整张目标表换成调用方给的 `chosen`。本方法只在「**该 trigger 唯一一条 ability ∧ 各 logic 的 `ta` 全相等 ∧ `ta` 比 op 多**」时补（见它的 doc，⛔ 不按位置猜）。同一物理行追加 ⇒ 行数零变化（本文件下游有账落点）
            if (ops == null || ops.Count == 0) return;

            bodies.Add(body);
            List<EffectOp> have;
            if (_triggerOps.TryGetValue(key, out have) && have != null)
                have.AddRange(ops);        // 第二条独立 ability：追加（原版两条都触发）
            else
                _triggerOps[key] = ops;    // 🆕 `A1566`：**规范键**（见上面那一段），不是 `head`
            // `TriggerText` 只保留**第一条**正文（读它是「这张卡的这一族触发长什么样」的展示/排查口，
            // 不是结算口；结算走 `TriggerOps` 的合并表）。多条正文的全貌见 `TriggerTextsAll`。
            if (!_triggerText.ContainsKey(key)) _triggerText[key] = body;
            if (unparsedSegs.Count > 0 || partialSegs.Count > 0)
                NoteTriggerBodyGap(key, body, unparsedSegs, partialSegs, ops.Count);
        }

        /// <summary>
        /// 两段**触发正文**是不是**同一条能力** —— <see cref="AddTriggerOp"/> 的去重键
        /// （2026-10-23 · `EC33` 双结算那份回归）。
        ///
        /// **为什么「整串相等」不够**（`D15` 原来那一版去重键）：
        /// 同一条触发正文在卡表里**可能有两份、而且一份是另一份的截短副本** ——
        ///   · `desc` 那一路按「正文可以跨句」收（<see cref="TriggerBodyAt"/>，跨到下一个
        ///     「另一件事的开头」为止，`StartsAnotherThing`）；
        ///   · `keywords` 数组里那条同文的条目**往往只印第一句**。
        /// 实测（`cards_engine.json` / 全池 1127 张现读）：**只有 `EC33 Alluress` 撞上** ——
        /// `desc` = `Rally: Give -2 [Attack] and -2 [Ranged] to an enemy troop. Friendly Daemonette have Flank.`
        /// 的 Rally 正文跨到第二句（`Friendly Daemonette have Flank` 不是「另一件事的开头」），
        /// 而 `keywords` = 只有第一句 ⇒ 两份**字符串不等** ⇒ 整串去重挡不住 ⇒
        /// `have.AddRange(ops)` 把同一段 Rally **又追加一次** ⇒ `-2/-2` 结算两遍
        /// （`play` 基线读数 `FIX_E1 2/0/0/6 → -2/-4`；卡面只印一次；
        /// 原版真值 `cards_truth.json` 的 `EC33.cardTraits` 只有**一条** `rally`）。
        ///
        /// **判据（四条，按顺序；都是纯文本、不看 op）**：
        ///   ① 归一化（空白折叠成一个空格、去首尾空白）后**整串相等** ⇒ 同一条；
        ///   ①-bis **剥掉图标方括号**（`[Attack]` → `Attack`，解析器自己的口径）后相等 ⇒ 同一条
        ///      （全池唯一命中 = `GOF17 Killa Kan` 的 `mob`：desc 带方括号、keywords 不带）；
        ///   ② **去掉句末句号**后相等 ⇒ 同一条（同一个句子的两种截法）；
        ///   ③ 一份是另一份的**严格前缀**，且**断点正好落在句子边界上**
        ///      （`.` `;` `!` `?` `。` `；`）⇒ 同一条 ——
        ///      这正是「跨句收」与「只印第一句」两种截法撞在一起的那个形状。
        /// ⛔ **不是「前缀一律去重」**：`Deal 1 damage` 与 `Deal 1 damage to an enemy` 断点在**空格**上
        ///   ⇒ 第 ③ 条**不成立**、两条照旧各触发一次（`D15` 的「异文追加」，⛔ 别把那条推翻）。
        /// ⚠️ **如实标着的已知边界**：一张卡若**真的**把同一句能力印两遍（同一个 trigger 下
        ///   两条逐字相同的 ability），第 ② ③ 条会把它并成一条 —— 那与原版「两条都触发」不符。
        ///   全池今天 **0 张**这种形状（现扫），而且它与「数据重复」在文本层**分不开**，
        ///   真要支持得回到原版 `cardAbilities` 条数那一层判（不在本函数能看到的输入里）。
        ///
        /// 🧨 **什么改动会让它退回去**：把第 ③ 条删掉（改回 `string.Equals`）⇒ `EC33` 的 `rally`
        ///   会收下两条正文、`TriggerOps("rally")` 的 op 翻倍 ⇒ 自检 `TestT02DuplicateTriggerBodyDedup`
        ///   的两条（单卡「`-2/-2` 只结算一次」＋ 全池「同一触发不许有『整句前缀』的两条正文」）同时变红。
        /// </summary>
        static bool SameTriggerBody(string a, string b)
        {
            a = CollapseBodyWhitespace(a);
            b = CollapseBodyWhitespace(b);
            if (string.Equals(a, b, System.StringComparison.Ordinal)) return true;   // ①

            // ①-bis **方括号是图标记法**（`[Attack]` 与 `Attack` 是同一个词）——
            //   解析器自己也把方括号当装饰（`EffectText.ParseSegment` 里
            //   `s0.Replace("[", "").Replace("]", "")`）⇒ 剥掉后相等 = 同一段正文。
            //   实测（2026-10-23 全池现扫）：只有 `GOF17 Killa Kan` 撞上 ——
            //   `mob` 的两条正文 = `Gain +1 [Attack] this turn`（desc）与 `Gain +1 Attack this turn`
            //   （keywords）；原版 `cards_truth.json` 的 `GOF17` 只有**一条** trigger 300 ability
            //   ⇒ 它是同一段能力的两种写法，⛔ 不是两条独立 ability。
            //   ⚠️ 剥方括号后**解析出的 op 完全相同** ⇒ 这一条只去掉重复登记，不改变任何结算。
            a = StripBodyBrackets(a);
            b = StripBodyBrackets(b);
            if (string.Equals(a, b, System.StringComparison.Ordinal)) return true;

            string ap = TrimTrailingPeriod(a), bp = TrimTrailingPeriod(b);
            if (string.Equals(ap, bp, System.StringComparison.Ordinal)) return true; // ②

            // ③ 严格前缀 + 断点在句界
            //   ⚠️ 这里比较的是**去过句末句号的那两份**（`ap`/`bp`）—— 拿原文比的话，
            //      一句带句号、一句不带时 `StartsWith` 会假失败（同一条正文的两种截法漏判）。
            bool aLonger = ap.Length > bp.Length;
            string longer = aLonger ? ap : bp;
            string shorter = aLonger ? bp : ap;
            if (shorter.Length == 0 || longer.Length <= shorter.Length) return false;
            if (!longer.StartsWith(shorter, System.StringComparison.Ordinal)) return false;
            char edge = longer[shorter.Length];
            return edge == '.' || edge == ';' || edge == '!' || edge == '?'
                || edge == '。' || edge == '；';
        }

        /// <summary>`SameTriggerBody` 的归一化：连续空白折成一个空格、去首尾空白。
        /// ⚠️ 只做**空白**，⛔ 不改大小写、⛔ 不动标点 —— 归一是为了「同一个句子换个排版还认得出」，
        ///    不是为了把不同句子混成一条（扩宽它等于放宽上面那条去重判据）。</summary>
        static string CollapseBodyWhitespace(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var buf = new char[s.Length];
            int n = 0;
            bool pendingSpace = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c)) { pendingSpace = n > 0; continue; }
                if (pendingSpace) { buf[n++] = ' '; pendingSpace = false; }
                buf[n++] = c;
            }
            return new string(buf, 0, n);
        }

        /// <summary>`SameTriggerBody` 的 ①-bis：剥掉**属性图标**的方括号（`[Attack]` → `Attack`）。
        /// ⚠️ 判据**转调**解析器那一份口径（`EffectText.ParseSegment` 把 `[`/`]` 当装饰直接删掉），
        ///    ⛔ 不在这里另立一套「哪些方括号算图标」的表 —— 那会与解析层分家。</summary>
        static string StripBodyBrackets(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOf('[') < 0 && s.IndexOf(']') < 0) return s;
            return s.Replace("[", "").Replace("]", "");
        }

        /// <summary>`SameTriggerBody` 的 ②：去掉**句末的**句号（一个或多个）。中间的句号不动。</summary>
        static string TrimTrailingPeriod(string s)
        {
            int n = s.Length;
            while (n > 0 && s[n - 1] == '.') n--;
            return n == s.Length ? s : s.Substring(0, n);
        }

        /// <summary>
        /// 一条「**半懂**」的触发正文 —— 卡面那半句里**既有解得出的话、也有解不出的**
        /// （账 `A1631`）。
        ///
        /// **为什么要有它**：`AddTriggerOp` 收正文时把 `EffectText.Parse` 的两个出参丢掉了，
        /// 于是「这句里有一半我没看懂」这件事在引擎里**没有任何痕迹** ⇒
        /// `TriggerOps(kw) != null` 被当成「这条正文没问题」（**假绿**）。
        /// 本类就是那条痕迹：**谁读**（<see cref="CardId"/> + <see cref="Keyword"/>）·
        /// **读到什么**（<see cref="Body"/>）· **读不懂哪几句**（<see cref="Unparsed"/> /
        /// <see cref="Partial"/>）。
        ///
        /// ⚠️ **它只记「半懂」**（收下来的 op 数 > 0）：整条都不懂时正文**根本没被登记**
        /// （`TriggerTexts` 里没有那一格、`TriggerOps` 返回 null）—— 那是另一档、
        /// 由 `BodyResolves` 如实报 false。
        /// </summary>
        public class TriggerBodyGap
        {
            /// <summary>卡的稳定 id（`AM12` / `EC8` …；夹具卡就是它的名字）</summary>
            public string CardId;
            /// <summary>触发关键词的**规范键**（`_triggerOps` 那一份，见 `AddTriggerOp` 的 `key`）</summary>
            public string Keyword;
            /// <summary>正文原文（冒号后那半句，可能含多句）</summary>
            public string Body;
            /// <summary>**整句**没认出来的那几句（`EffectText.Parse` 的 `unparsed` 出参）</summary>
            public List<string> Unparsed = new List<string>();
            /// <summary>句型认了、**目标/载荷词表里没有**的那几句（`Parse` 的 `partial` 出参）</summary>
            public List<string> Partial = new List<string>();
            /// <summary>这段正文**收下来的 op 数**（> 0 —— 否则不会有这条账）</summary>
            public int OpCount;

            public override string ToString()
            {
                return CardId + "/" + Keyword + "  un=" + Unparsed.Count + " pa=" + Partial.Count
                     + " ops=" + OpCount + "  body=`" + Body + "`";
            }
        }

        /// <summary>本卡「半懂」的触发正文，键 = <see cref="AddTriggerOp"/> 里那个**规范键**。</summary>
        readonly Dictionary<string, TriggerBodyGap> _triggerGaps =
            new Dictionary<string, TriggerBodyGap>();

        /// <summary>
        /// **全进程的「半懂」总账**（`A1631`）—— 每收下一条半懂的触发正文就追加一条
        /// （**同一张卡的同一个关键词只留最后一条**，防重复构造时堆重复项）。
        ///
        /// 用途（三件，别发明第四件）：
        ///   ① 自检/报表**逐条对账**：「全池 `TriggerTexts` 里 Parse 出来 un/pa 非空的处数」
        ///      必须**等于**本表条数 —— 不等就是有正文**静默半懂**（`RuleEngineTest` 那条断言）；
        ///   ② 排查「这张卡为什么效果只发生一半」—— 先 `grep` 卡 id；
        ///   ③ 覆盖率账（`EffectText` 的报表那一族）。
        /// ⚠️ 它**跨卡池装载累积**（`CardDef` 一构造就记）—— 要干净读数就先
        /// <see cref="ClearTriggerBodyGaps"/> 再装池，或者只比**条数与内容**。
        /// </summary>
        public static readonly List<TriggerBodyGap> TriggerBodyGaps = new List<TriggerBodyGap>();

        /// <summary>清空 <see cref="TriggerBodyGaps"/>（唯一清点 —— 只有自检/诊断该调它）。</summary>
        public static void ClearTriggerBodyGaps() { TriggerBodyGaps.Clear(); }

        /// <summary>把一条「半懂」记账（`AddTriggerOp` 的唯一调用点）。</summary>
        void NoteTriggerBodyGap(string key, string body, List<string> unparsed, List<string> partial,
                                int opCount)
        {
            var g = new TriggerBodyGap
            {
                CardId = Id, Keyword = key, Body = body, OpCount = opCount,
            };
            if (unparsed != null) g.Unparsed.AddRange(unparsed);
            if (partial != null) g.Partial.AddRange(partial);
            _triggerGaps[key] = g;
            // 同一个 (卡, 关键词) 只留最后一条 —— `CardDef` 在自检里会被反复构造（同一张卡多次装池）。
            for (int i = TriggerBodyGaps.Count - 1; i >= 0; i--)
                if (TriggerBodyGaps[i].CardId == g.CardId && TriggerBodyGaps[i].Keyword == g.Keyword)
                    TriggerBodyGaps.RemoveAt(i);
            TriggerBodyGaps.Add(g);
        }

        /// <summary>本卡这个关键词的正文**有没有「半懂」**；没有（含压根没有正文）返回 null。
        /// 判据全文见 <see cref="TriggerBodyGap"/>。</summary>
        public TriggerBodyGap TriggerGap(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return null;
            TriggerBodyGap g;
            return _triggerGaps.TryGetValue(keyword, out g) ? g : null;
        }

        /// <summary>
        /// **这条关键词的正文【全懂】了吗** —— `A1631` 加的判据，`BodyResolves` 的**严格版**。
        ///
        ///   `BodyResolves(kw)` 只回答「**有没有**正文可跑」；
        ///   `BodyFullyResolves(kw)` 再要求「**那整段正文没有半懂**」（<see cref="TriggerGap"/> 为 null）。
        ///
        /// 🔴 **两个问题必须分开问，别拿前者替后者**：`TriggerOps(kw) != null` 在
        /// `EC8/alluress` 的 `rally` 上为真，而那段正文里第二句（`Friendly Daemonette have Flank`）
        /// **一个字都没认出来** ⇒ 拿 `BodyResolves` 当「这条正文没问题」就是**假绿**。
        /// 要问「会不会跑」用前者，要问「跑得全不全」用本方法。
        /// </summary>
        public bool BodyFullyResolves(string keyword)
        {
            if (!BodyResolves(keyword)) return false;
            return TriggerGap(keyword) == null;
        }

        /// <summary>本卡**收到正文**的触发（自检与卡面用）——
        /// 全表就是 <see cref="TriggerText"/> 读的那份字典（键 = 触发关键词，值 = 正文原文）。
        /// 用途 = 逐条对账（`EffectText` 的覆盖报表、`CardProbe`、自检的「触发头收漏了没有」）。</summary>
        public IReadOnlyDictionary<string, string> TriggerTexts { get { return _triggerText; } }

        // ==================================================================
        //  🆕 事件层：`When <事件>, <效果>`（2026-09-13 第三十二轮）
        // ==================================================================
        //
        // 和上面那一族的**根本区别**：
        //   · 上面（Rally/Strike/…）的「时机」是**代码里的固定调用点**（`FireTriggerAt`），
        //     卡面只是给那个时机配的正文 —— 所以要的只是一个存放位置。
        //   · 这一族的「时机」是**卡面文字本身**（`When <事件>`），
        //     引擎得先认得出那个事件短语（<see cref="WhenEvents.Parse"/>），
        //     再在**那件事真的发生时**判它符不符合（<see cref="WhenEvents.Matches"/>）。
        //
        // 两族**都挂在 `CardDef` 上**（不是挂在棋子上）：卡表是共享的、一局里同一张卡可以有多份，
        // 挂在 `CardDef` 上天然一致；棋子上那份状态由 `UnitState` 管，事件监听不需要它。
        // ⚠️ 代价：**同名同卡的两份**会各触发一次 —— 这是对的（场上就是有两个），
        //    但**换人要注意**：`foreach (var u in 场上)` 会把同一张卡的监听器跑两遍。
        //    所以下面用 <see cref="FireWhen"/> 而不是直接遍历 <see cref="_whenTriggers"/>。

        /// <summary>
        /// 一条「事件 → 效果」监听器：**什么事**（<see cref="Ev"/>）+ **发生时要结算什么**（<see cref="Ops"/>）。
        /// </summary>
        public class WhenTrigger
        {
            /// <summary>事件种类 + 筛选条件（见 <see cref="WhenEvents.Parse"/>）</summary>
            public WhenEvent Ev;
            /// <summary>事件发生时要结算的 op（**解析一次存下来**，和 `TriggerOps` 同一套）</summary>
            public List<EffectOp> Ops;
            /// <summary>正文原文（日志与卡面用 —— 卡面上那半句就是这么写的）</summary>
            public string Body;

            public override string ToString() { return Ev + " → " + Body; }
        }

        readonly List<WhenTrigger> _whenTriggers = new List<WhenTrigger>();

        /// <summary>本卡登记的**事件监听器**（可能为空表 —— 调用方别假设一定有）</summary>
        public IReadOnlyList<WhenTrigger> WhenTriggers { get { return _whenTriggers; } }

        /// <summary>
        /// **本卡在「手里」就要监听的事件** —— `Lower cost by 1 when &lt;事件>` 那一族。
        ///
        /// 和 <see cref="WhenTriggers"/> 分开，是因为**挂的地方不一样**：
        /// 那一族挂在**场上那张牌**上（牌不在场就不该触发），
        /// 这一族挂在**玩家身上**、且**牌离手之后还留着** —— 原版 `PlayerHand.SetupCardInHand`
        /// （`PlayerHand__SetupCardInHand.c:60-73`）在**牌入手牌那一刻**把效果挂到那张牌上，
        /// 而费用修正一旦登记就跟着对局走（我们把修正挪到 `ctx.CostMods`，见 `EffectResolver.DoCostMore`）。
        /// </summary>
        public class CostWhen
        {
            /// <summary>监听哪个事件（判据同 <see cref="WhenTrigger.Ev"/>，靠 `WhenEvents.Matches` 逐条比）。</summary>
            public WhenEvent Ev;
            /// <summary>降多少（卡面 `Lower cost by N` 的 N）</summary>
            public int Delta;
            /// <summary>卡面的触发子句原文（`when &lt;事件&gt;` 那半句，对账/日志用）。</summary>
            public string Body;
            /// <summary>
            /// 🆕 **2026-10-12（`A1446`）：卡面句尾有没有那个 ` instead`**（`Lower cost by 2 when
            /// &lt;事件&gt; instead`）。**摘下来如实记着，⛔ 不替它发明结算** —— 登记出来的降价仍按
            /// <see cref="Delta"/> 原样生效。
            ///
            /// ⚠️ **它的原版语义【判据空缺】**（铁律 2 / 3）：全池 1126 张 `desc`/`descZh` **0 张**
            /// 是这个形状；原版 `CardEffect` / `HandEffect` / `ChooseValueOptions` 里**没有**
            /// 「替换 / instead」这一栏；全量反编译 26,282 个方法体里**没有 `instead` 这个字面**
            /// （卡面文字在远端 CCD）。复现步骤与出处 → `EffectText.TryCostWhen` 的 doc。
            /// </summary>
            public bool Instead;
            public override string ToString() { return Ev + " → 费用 " + Delta; }
        }

        readonly List<CostWhen> _costWhens = new List<CostWhen>();
        /// <summary>本卡登记的**事件触发式降费**（`Lower cost by N when &lt;事件&gt;`）。
        /// 消费点是 <see cref="FireCostWhen"/>（由 `EffectResolver` 在事件发生时调）；
        /// ⚠️ 与常驻条件降费的 <see cref="CostIfControls"/> **不是一件事**，别合并。</summary>
        public IReadOnlyList<CostWhen> CostWhens { get { return _costWhens; } }

        /// <summary>
        /// **本卡在「手里」就要监听的事件** —— **事件型手牌陷阱**（2026-09-14 A4 批 4）。
        ///
        /// 出处：`Jammed Communications`（Genestealers 的破坏卡）：`When you play a Stratagem,
        /// your Warlord takes 1 damage`（卡图 `Genestealer Cult/6破坏卡/IMG_3817.jpg`，
        /// 橙字兵种行就是 `Sabotage`）。**「你」= 持有者** —— 破坏卡是塞进**对手**手牌的
        /// （规则书 `:204`），和同族 `Poisoned Supplies` 的口径一致。
        ///
        /// 和 <see cref="WhenTriggers"/> **分开**，为什么：
        ///   · 那一族挂在**场上那张牌**上（`CanListenForEvents => IsUnit`），广播器只扫棋盘；
        ///   · 这一族挂着的是**一张躺在手牌里的非单位卡** —— 它**根本不在棋盘上**。
        ///     ⇒ 判据不同（<see cref="EffectText.SplitHandTrapWhen"/> 要 `CardDef` 才知道卡类）、
        ///       消费点不同（`EffectResolver.BroadcastHandTrapWhen` 扫双方手牌）。
        /// ⚠️ 和 <see cref="CostWhens"/> 同为「手里监听」那一类，但那一个是**降费**、
        ///    这个真的**结算效果**，所以是两个列表不是一个。
        /// </summary>
        readonly List<WhenTrigger> _handTrapWhens = new List<WhenTrigger>();
        /// <summary>本卡的**事件型手牌陷阱**（非单位卡 + 整句 `When &lt;事件&gt;, &lt;正文&gt;`）。
        /// 消费点是 <see cref="FireHandTrapWhen"/>（由 `EffectResolver.BroadcastHandTrapWhen` 扫双方手牌时调）。
        /// ⚠️ **不要拿 <see cref="WhenTriggers"/> 判它** —— 那一族只扫棋盘上的单位，这一族根本不在棋盘上。</summary>
        public IReadOnlyList<WhenTrigger> HandTrapWhens { get { return _handTrapWhens; } }

        /// <summary>
        /// 扫 `desc`：非单位卡 + 整条就是一句 `When &lt;事件&gt;, &lt;正文&gt;` ⇒ 收成手牌陷阱监听器。
        /// 两条判据（卡类 / 形状 / 事件认得 / 正文解得出来）**全在 `EffectText` 那一处**，
        /// 这里只负责「两边都成功才收」，与 <see cref="AddWhenTrigger"/> 同一条纪律。
        /// </summary>
        void CollectHandTrapWhens()
        {
            var split = EffectText.SplitHandTrapWhen(this);
            if (split == null) return;

            var evs = WhenEvents.ParseAll(split[0]);
            // 🔴 2026-10-19（`A1690`）：`evHasTarget` 走共用判据；`whenBody: true` 同
            // `FinishWhenSentence`（这是一条已认领的 `When …` 正文）。
            bool evHasTarget = WhenEvents.AnyHasTarget(evs);
            var ops = EffectText.Parse(split[1], out _, out _, evHasTarget, whenBody: true);
            // ⚠️ **两边都要成功才收**（理由同 `WhenEvent.cs` 文件头 ⚠️①）：
            //    注册一条永远不会被消费、或者认错时机的效果 = 骗玩家。
            if (evs.Count == 0 || ops == null || ops.Count == 0) return;

            foreach (var o in ops) if (o.Source == null) o.Source = Name + "：" + split[1];
            foreach (var e in evs)
                _handTrapWhens.Add(new WhenTrigger { Ev = e, Ops = ops, Body = split[1] });
        }

        /// <summary>
        /// 这张卡**在持有者手里**时，<paramref name="kind"/> 这一类事件命中的 op。没有就是 null。
        ///
        /// ⚠️ **`listenerUnit` 一律传 `null`**：手牌里的牌**没有 `UnitState`**（它不在棋盘上）
        ///    ⇒ `WhenEvent.SelfOnly` / `ActorSelf` 那两族**天然不触发** —— 这正是要的
        ///    （「收不到」比「乱触发」安全，见 `WhenEvents.Matches` 那两条守卫）。
        /// </summary>
        public List<EffectOp> FireHandTrapWhen(string kind, int listener, int who, CardDef card,
                                               UnitState subject = null, UnitState actor = null,
                                               UnitState target = null, int targetWho = -1)
        {
            if (kind == null || _handTrapWhens.Count == 0) return null;
            List<EffectOp> acc = null;
            foreach (var t in _handTrapWhens)
            {
                if (t.Ev == null || t.Ev.Kind != kind) continue;
                if (!WhenEvents.Matches(t.Ev, listener, who, card, null, subject, actor, target, targetWho))
                    continue;
                if (acc == null) acc = new List<EffectOp>();
                acc.AddRange(t.Ops);
            }
            return acc;
        }

        /// <summary>
        /// `This costs N less if you control a unit with &lt;关键词&gt;` —— **静态条件降费**（2026-09-13 A4 批 1）。
        ///
        /// 出处：`Fate Inescapable`（SaimHann）· 上一版复刻 `rule_core.gd:2112`（**旁证，非判据**）。
        /// ⚠️ 2026-10-18 更正：这里原来把 `rule_core.gd:2112` 称作「**规格书**」—— 那是错的，
        /// 那份 `.gd` 是我们自己的上一版 Godot 复刻、不是原版规格（出处 = `CLAUDE.md` 铁律 2）。
        /// 和 <see cref="CostWhen"/> **不是一件事**：那个是**事件**触发的一次性降价，
        /// 这个是**常驻条件** —— 场上还站着那样的单位就便宜，人一没价就回去。
        /// ⇒ 它不登记 `ctx.CostMods`（那是「一次性、可过期」的语义），
        ///    由 <see cref="RuleCore.CostOf"/> **每次现算**。**判据只有那一处。**
        /// ⚠️ 解析那半边在 `EffectText.TryCostIfControl`（**两处各管一半**，同 `CostWhens`）。
        /// </summary>
        public class CostIfControl
        {
            /// <summary>降多少（卡面 `This costs N less` 的 N，负数 = 降价）</summary>
            public int Delta;
            /// <summary>要控制的关键词（`stealth`）</summary>
            public string Keyword;
            /// <summary>**整句**原文（`This costs N less if you control a unit with X`，对账/日志用 ——
            /// 注意不是只留 `if` 那半句）。</summary>
            public string Body;
            public override string ToString() { return "控制 " + Keyword + " → 费用 " + Delta; }
        }

        readonly List<CostIfControl> _costIfControls = new List<CostIfControl>();
        /// <summary>本卡的**常驻条件降费**（`This costs N less if you control a unit with &lt;关键词&gt;`）。
        /// ⚠️ 它**不登记在 `ctx.CostMods` 里**（那里是「一次性、可过期」的语义）——
        /// 真正的判据是 <see cref="RuleCore.CostOf"/> **每次现算**（场上没那样的单位了，价自己就回去了）。</summary>
        public IReadOnlyList<CostIfControl> CostIfControls { get { return _costIfControls; } }

        /// <summary>
        /// 扫描卡面里的 `This costs N less if you control a unit with &lt;关键词&gt;`。
        ///
        /// ⚠️ **必须能在**「这句话解析得出来」**之外独立成立** —— 两边都扫（`Desc` + `keywords`），
        ///    理由同 <see cref="CollectWhenTriggers"/>：有卡把正文写在 `keywords` 数组里。
        /// </summary>
        void CollectCostIfControl(IEnumerable<string> keywords)
        {
            foreach (string seg in EffectText.Split(Desc)) AddCostIfControl(seg);
            if (keywords != null)
                foreach (string item in keywords)
                    foreach (string seg in EffectText.Split(item)) AddCostIfControl(seg);
        }

        void AddCostIfControl(string seg)
        {
            if (string.IsNullOrEmpty(seg)) return;
            var m = System.Text.RegularExpressions.Regex.Match(seg.Trim(),
                @"^this\s+costs?\s+(\d+)\s+less\s+if\s+you\s+control\s+(?:a|an)?\s*(?:unit|troop|card)?\s*with\s+([a-z][a-z0-9' \-]*)$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!m.Success) return;
            _costIfControls.Add(new CostIfControl
            {
                Delta = -int.Parse(m.Groups[1].Value),
                Keyword = m.Groups[2].Value.Trim().ToLowerInvariant(),
                Body = seg.Trim(),
            });
        }

        void CollectWhenTriggers(IEnumerable<string> keywords)
        {
            // ⚠️ **两个来源都扫**，理由和 `CollectTriggerOps` 一样：
            //    有 35 张卡把正文写在 `keywords` 数组里、`Desc` 里没有。
            //    两边都**按 `Split` 切分句**再送进 `AddWhenTrigger` ——
            //    `keywords` 的条目也可能是多句拼在一起的
            //    （实测 `Jain Zar`：`"… Talent: Storm of Silence"`），
            //    整条送进去会因为**最后一个逗号**在别处而切出错误的「事件短语」。
            // 🔴 **2026-10-11（`A1471`）：`Desc` 那一路要先过 `WhenBodyAt` 跨句并接** ——
            //    `When <事件>, <正文>` 的**尾句**（`DA25` 的 `If it survives, heal 3 to it`）
            //    原来**单独成段**送进来 ⇒ 落进 ② 的降费句式就 `return` ⇒ 整句静默丢掉。
            //    判据与实测面（全池只有这一张）见 <see cref="WhenBodyAt"/>。
            //    ⚠️ `keywords` 那一路**照旧一段一段送**（条目本来就是「一条一条」的）。
            var whenSegs = EffectText.Split(Desc);
            for (int k = 0; k < whenSegs.Count; k++) AddWhenTrigger(WhenBodyAt(whenSegs, k));
            if (keywords != null)
                foreach (string item in keywords)
                    foreach (string seg in EffectText.Split(item)) AddWhenTrigger(seg);
        }

        /// <summary>🆕 2026-09-16 `triggers:mob` → `mob`（别的种类返回 null）。
        /// 判据转调 `WhenEvent.TriggersPrefix` —— **只有那一处知道前缀长什么样**。
        /// 用途：把「再触发一次」的额度绑到事件里的那个机制上（见 `AddWhenTrigger` ①）。</summary>
        static string TriggerKeywordOfKind(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return null;
            if (!kind.StartsWith(WhenEventKind.TriggersPrefix)) return null;
            string kw = kind.Substring(WhenEventKind.TriggersPrefix.Length);
            return kw.Length == 0 ? null : kw;
        }

        /// <summary>
        /// 一段卡面文字 → 事件监听器（`When …`）**和/或** 事件触发式降费（`… when …`）。
        ///
        /// ⚠️ 一段里**两种都可能有**（`Draw 3 cards. Lower cost by 1 when an enemy dies` 是两段，
        ///    但 `When X, Y` 只有一种）。所以这里不是 if/else，是**两次独立的尝试**。
        /// </summary>
        void AddWhenTrigger(string seg)
        {
            if (string.IsNullOrEmpty(seg)) return;
            string s = seg.Trim();

            // ---- ① `When <事件>, <正文>`（`Whenever …` 是同一条，见 `TryParseWhenSentence`）----
            if ((s.StartsWith("When ", System.StringComparison.OrdinalIgnoreCase)
                 || s.StartsWith("Whenever ", System.StringComparison.OrdinalIgnoreCase))
                && CanListenForEvents)
            {
                if (TryParseWhenSentence(s, out var evs, out var body, out var ops))
                {
                    foreach (var o in ops) if (o.Source == null) o.Source = Name + "：" + body;
                    // 🆕 2026-09-16 **「再触发一次」的额度要在这儿填** —— 正文
                    //   `it triggers an additional time` / `it applies the effect twice`
                    //   解析成 `extratrigger` op 时**不知道自己说的是哪个机制**（那在事件那半句里），
                    //   而这里两半都在手上 ⇒ 从 `triggers:<关键词>` 里把关键词填进 `Payload`。
                    //   ⚠️ **只在「一句话一条事件」时填**：两条事件时 `ops` 是**共用**的
                    //      （见下面那句注释），一个 op 只能记一个关键词 ⇒ 那种情况留空，
                    //      结算层遇到空 Payload 会**如实报**「不知道是哪个机制」（不静默）。
                    if (evs.Count == 1)
                        foreach (var o in ops)
                            if (o.Verb == "extratrigger" && string.IsNullOrEmpty(o.Payload))
                                o.Payload = TriggerKeywordOfKind(evs[0].Kind);
                    // 一句话两条事件时：**共用一个 `ops` 列表** —— 结算层只读它、
                    // 要改数值时**一律 `Clone()`**（见 `EffectResolver.ResolveOps` 那两条注释），
                    // 所以共享是安全的（不共享反而要解析两遍、两份可能漂移）。
                    foreach (var e in evs)
                        _whenTriggers.Add(new WhenTrigger { Ev = e, Ops = ops, Body = body });
                }
                return;     // `When …` 开头的那段**不会再是降费句式**，收完就走
            }
            // 🔴 **`When …` 开头、但这张卡不是单位**（2026-09-13 候选 E）：
            //    **不注册监听器**（判据与理由见 `CanListenForEvents`）——
            //    一句话：`BroadcastWhen` 只扫**棋盘上的单位**，非单位卡的监听器**没人消费**，
            //    而它照样会把短语写进报告桶 ⇒ 自检的「认不出的短语」里多出一条**根本不该有的**项
            //    （实测就是 `played`）。
            //    ⚠️ 这里**故意不 `return`**，让它落到下面 ② 再试一次降费句式 ——
            //      `When …` 开头的那段本来不会是降费句式，但**万一以后有，丢了就是静默漏**，
            //      而多试一次的代价是零。

            // ---- ①-b 🆕 `After receiving a Dark Pact, <正文>`（**没有 `When` 前缀**）----
            //   2026-09-14 A5 批 2。真卡 3 张：`Chaos Legionary`（deal 2 damage to a random enemy）·
            //   `Meltagun Legionary`（deal 3）· `Aspiring Champion`（gain +1 Ranged Attack and +1 Health）。
            //   语义 = **这张卡自己**收到黑暗契约时触发 ⇒ 走事件层那条 `GetsDarkPact` +
            //   `WhenEvent.SelfOnly`（自指判据在 `WhenEvents.Matches`：`listenerUnit == subject`）。
            //   广播方（`EffectResolver` 里发契约那处）**传了 `subject`**，所以这条挂得上。
            if (CanListenForEvents)
            {
                WhenEvent dpEv; string dpBody; List<EffectOp> dpOps;
                if (TryParseAfterDarkPact(s, out dpEv, out dpBody, out dpOps))
                {
                    foreach (var o in dpOps) if (o.Source == null) o.Source = Name + "：" + dpBody;
                    _whenTriggers.Add(new WhenTrigger { Ev = dpEv, Ops = dpOps, Body = dpBody });
                    return;
                }
            }

            // ---- ①-c 🆕 `<效果> when <事件>`（**后缀形**，`A1461` / `A1575`，2026-10-12）----
            //   真卡 **1 张**：`TAU20 Sniper Drone` 的
            //   `Gains Long Range when an enemy gains Markerlight`（卡面亲读 → 见
            //   `资料/普查产出_第二十二会话/W10_引擎TAU20.md` §一）。
            //   语义 = **这张卡自己**在某件事发生之后得到效果 ⇒ 和 ① 是同一层
            //   （`_whenTriggers` + `BroadcastWhen`），只是卡面把**效果写在前面**。
            //   ⚠️ **判据转调 `EffectText.TryWhenSuffix`，绝不在这儿另写一套切分** ——
            //      解析层（`EffectText.TryWhenSuffixStub`）转调的是**同一个函数**；
            //      写两份就会出现「解析器认了、卡面不生效」（`costwhen` 那条注释点名的老坑）。
            //   ⚠️ **位置必须在 ② 之前**：② 支对任何含 `" when "` 的句子都 `return`
            //      （它的正则不匹配也 return），排在它后面等于这段死代码。
            //      抢占是安全的：降费族那半句（`Lower cost by 1`）**解析不出 op** ⇒
            //      `TryWhenSuffix` 第 ② 道闸自己挡住，② 支照旧收得到。
            if (CanListenForEvents)
            {
                string wSufEv; string wSufBody; List<EffectOp> wSufOps;
                if (EffectText.TryWhenSuffix(s, out wSufEv, out wSufBody, out wSufOps))
                {
                    // ⚠️ 用 `ParseAll` 不用 `Parse`（同 ① 支）：只接半边 = 打得比卡面窄，而且不报错。
                    var wSufEvs = WhenEvents.ParseAll(wSufEv);
                    if (wSufEvs.Count > 0)
                    {
                        foreach (var o in wSufOps) if (o.Source == null) o.Source = Name + "：" + wSufBody;
                        foreach (var e in wSufEvs)
                            _whenTriggers.Add(new WhenTrigger { Ev = e, Ops = wSufOps, Body = s });
                        return;
                    }
                }
            }

            // ---- ② `… Lower cost by N when <事件>`（句尾）----
            //    🆕 2026-09-16：`every time` 与 `when` **同义**，一起收 —— 卡面只有一种写法用它：
            //       `TL70 Norn Emissary` 的 `Lower cost by 2 every time a friendly unit triggers Synapse`
            //       （中文「每当一个友方单位触发突触时，费用降低 2」）。原来只认 `when` ⇒
            //       这句**整条收不进来**，而它是**单位卡**、不走 `IsFullyParsed` 那三道闸
            //       ⇒ 既不拒打也不报错，是**静默不生效**型（自检里挂在「单位卡 ① 栏」）。
            //    🔴 **2026-10-12（`A1446`）：这一支的【抽取】转调 `EffectText.TryCostWhen`** ——
            //       **判据只此一处**，解析层 `EffectText.TryCostWhenStub` 转调的是**同一个函数**。
            //       改前这里自己写了一份（`LastIndexOf(" when ")` ＋ 它自己的头正则），
            //       于是两半对 `… when <事件> instead` 给出**不同结论**：解析层那条 `(.+)$`
            //       把 `instead` 一起吃下去 ⇒ 报「认了」；而这里把 `instead` 当成事件短语的尾巴
            //       ⇒ `WhenEvents.ParsePredicate`（**串尾匹配**）认不出 ⇒ **监听器一条都没挂**
            //       （`CostWhens.Count` = 0）、卡面还不打 `*` —— 正是上面那句注释点名的老坑。
            //       ⇒ 现在两半都先走**同一个剥离口**（`EffectText.PeelInstead`），实测 `Count` 0 → 1。
            //       ⚠️ 对**不带 `instead`** 的写法**行为逐字不变**（真池 5 张全走这条：
            //          `AM60` / `AM61` / `TAU66` / `TL70` / `UM40`）。
            //       ⚠️ 入口顺带**剥方括号**（`TryCostWhen` 内做）—— 对下游**行为不变**：
            //          `WhenEvents.Clean` 本来就剥 `[` `]`（`UM_Avenging_Zeal` 的 `[Codex icon]`）。
            //       ⚠️ `instead` 的**结算语义【判据空缺】**（全池 0 张卡、原版无该字段/字面）
            //          ⇒ 只记进 `CostWhen.Instead`，**不据此改结算**（口径与出处 → `EffectText.TryCostWhen` 的 doc）。
            int costWhenAmount; string costWhenEv; bool costWhenInstead;
            if (!EffectText.TryCostWhen(s, out costWhenAmount, out costWhenEv, out costWhenInstead)) return;

            var cwev = WhenEvents.Parse(costWhenEv);
            if (cwev == null) return;   // 事件认不出 → 不收（同 ⚠️①）
            _costWhens.Add(new CostWhen
            {
                Ev = cwev,
                Delta = costWhenAmount,
                Instead = costWhenInstead,
                Body = s,
            });
        }

        /// <summary>
        /// `When &lt;事件&gt;, &lt;正文&gt;` → 事件表 + 正文原文 + 正文 op。**两边都成功才算**（否则 false）。
        ///
        /// **抽出来只有一个理由**（2026-09-14 A5 批 1）：`EffectText.Coverage` 要问
        /// 「这一句是不是已经由**事件层**接手了」—— 那必须用**同一个判据**，
        /// 不能在那儿写第二份（写两份 = 报告说「不认识」而机制其实在跑，正是 A5 那个坑）。
        ///
        /// ⚠️ 与 <see cref="AddWhenTrigger"/> 的调用方约定一致：
        /// **事件认不出（`evs` 空）或正文解析不出（`ops` 为 null/空）都算没收** ——
        /// 理由见 `WhenEvent.cs` 文件头 ⚠️①：注册一条永远不会被消费（或认错时机）的效果 = 骗玩家。
        ///
        /// 🔴 **2026-10-12（`A1686`）：可见性从 `private` 放到 `internal`** —— **解析层**
        ///    （`EffectText.TryWhenPrefixStub`，`Dispatch` 的 8c-ter）要**转调这一份**，
        ///    好让前缀形 `When &lt;事件&gt;, &lt;效果&gt;` 与后缀形落在**同一条路**上
        ///    （⛔ 不许在 `EffectText` 里另写一套切句 —— 那样迟早两处不一致，工程红线）。
        ///    ⛔ 不放到 `public`：`internal` 足了（`RuleEngine/Core/` 无 asmdef ⇒ 同一程序集）。
        ///
        /// 🆕 **2026-10-12（`F1`）多一个 `recordUnknown`** —— 「认不出的**事件短语**要不要写
        ///    `WhenEvents.UnknownPhrases`」：
        ///    · **注册层**（`AddWhenTrigger` / `CollectHandTrapWhens`）**缺省 `true`**：那是真的在
        ///      登记监听器，认不出就该报出来（行为一字不变）。
        ///    · **解析层**（`EffectText.TryWhenPrefixStub`，8c-ter 的标记 op）**必须传 `false`**：
        ///      它只是问一句「这句话认不认得」，**判据函数不许有副作用**（本仓红线）。
        ///      不传的后果**实测**过：战术卡 `DA47 Reconnaissance Mission` 的 `When played`
        ///      ⇒ `played` 灌进全局桶 ⇒ 报表把「**按卡面文字不分卡类地数**」那条错路又开了回来
        ///      （`RuleEngineTest.TestListenerCardType` 红）。
        /// </summary>
        internal static bool TryParseWhenSentence(string seg, out List<WhenEvent> evs,
                                         out string body, out List<EffectOp> ops,
                                         bool recordUnknown = true)
        {
            evs = null; body = null; ops = null;
            if (string.IsNullOrEmpty(seg)) return false;
            string s = seg.Trim();

            // ⚠️ **`Whenever` 就是 `When`**（2026-09-14 A5 批 2）：卡面两种写法都有，
            //    `Neurotyrant` 用的就是 `Whenever you play a non-Ephemeral Stratagem, …`。
            //    我们上一版复刻的 `WHEN_CONDS` 也是同一个正则里 `when(ever)?` 一起收的
            //    （⚠️ **旁证、非原版判据**；2026-10-18 更正：原写「参考实现的」）。
            int off;
            if (s.StartsWith("Whenever ", System.StringComparison.OrdinalIgnoreCase)) off = 9;
            else if (s.StartsWith("When ", System.StringComparison.OrdinalIgnoreCase)) off = 5;
            else return false;

            // ---- ① 正常形状：`When <事件>, <正文>` ----
            int comma = s.IndexOf(',');
            if (comma > off)
                return FinishWhenSentence(s.Substring(off, comma - off), s.Substring(comma + 1).Trim(),
                                          out evs, out body, out ops, recordUnknown);

            // ---- ② 🆕 **缺逗号**的形状（2026-09-14 A5 批 2）----
            // 全池只有 1 条：`Eliminator Sergeant` 的 `When you deploy an Eliminator give it Stealth`
            // （OCR/排版丢了那个逗号）。没有分隔符就只能**试切点**：从左往右在每个词边界切一刀，
            // **事件短语与正文两边都解析得出**才认 —— 判据交给两个现成解析器
            // （`WhenEvents.ParseAll` / `EffectText.Parse`），**一行新文法都不写**。
            // ⚠️ 先切出来的那些（`you` / `you deploy`…）会各有一边解析失败，所以不会误收；
            //    都切不出来就照旧判不认识（诚实优先）。
            for (int i = off + 1; i < s.Length - 1; i++)
            {
                if (s[i] != ' ') continue;
                if (FinishWhenSentence(s.Substring(off, i - off), s.Substring(i + 1).Trim(),
                                       out evs, out body, out ops, recordUnknown)) return true;
            }
            evs = null; body = null; ops = null;
            return false;
        }

        /// <summary>
        /// `TryParseWhenSentence` 的后半段：**事件短语与正文两边都解析得出**才算成立。
        /// 抽出来只为一件事：<see cref="TryParseWhenSentence"/> 的「正常形状」与「缺逗号试切点」
        /// 两条路要**共用同一份判据**（写两份必然漂移）。
        /// </summary>
        static bool FinishWhenSentence(string evPhrase, string bodyText,
                                       out List<WhenEvent> evs, out string body, out List<EffectOp> ops,
                                       bool recordUnknown = true)
        {
            evs = null; body = null; ops = null;
            body = bodyText;
            // ⚠️ **用 `ParseAll`，不用 `Parse`**：卡面有一句话点名两件事的写法
            //    （`When you create **or play** a Secret, …`），`Parse` 只回第一条 ⇒ 只接半边。
            // 🔴 **`recordUnknown` 一路透传**（2026-10-12 `F1`）：注册层缺省 `true`，
            //    解析层的**试探**（`EffectText.TryWhenPrefixStub`）传 `false` ——
            //    否则「认不出」会**从卡类盲的解析层灌进全局桶**（实据：战术卡 `DA47` 的
            //    `When played` 把 `played` 灌进 `WhenEvents.UnknownPhrases`，
            //    而改前它只从卡类感知的注册层调、根本到不了这里）。
            evs = WhenEvents.ParseAll(evPhrase, recordUnknown);
            if (evs == null) { body = null; return false; }
            // 🆕 2026-09-13 A3：事件**带宾语**时告诉解析器一句 —— 正文里**裸写的 `adjacent`**
            //    锚点要定成**那个宾语**（`Long Fang` 的 `deal 3 damage to adjacent enemies`），
            //    不是「自己」。不传的话它会走 `FillAdjacentAnchors` 的 ④ = 相对自己 ⇒ **静默错打**。
            // 🔴 **2026-10-19（`A1690`）**：`whenBody: true` 也一起传 —— 这段**确认**是
            //    `When …` 正文 ⇒ 事件**不带宾语**时锚点按原版 100 = `Self`、**不再降级成「认不出」**
            //    （判据与「原版没有第三种事件参数锚点」→ `EffectText.Parse` 的 `whenBody` 参数 doc）。
            //    ⚠️ `evHasTarget` 的算式**收进 `WhenEvents.AnyHasTarget` 一处**（别在这里再抄一份）。
            bool evHasTarget = WhenEvents.AnyHasTarget(evs);
            ops = body.Length > 0 ? EffectText.Parse(body, out _, out _, evHasTarget, whenBody: true) : null;

            if (evs.Count == 0 || ops == null || ops.Count == 0) { evs = null; body = null; ops = null; return false; }
            return true;
        }

        /// <summary>
        /// `After receiving a Dark Pact, &lt;正文&gt;`（**没有 `When` 前缀**）→ 事件条件 + 正文 + op。
        /// 2026-09-14 A5 批 2。**只此一处**：`AddWhenTrigger`（注册）与 <see cref="HandledByOtherLayer"/>
        /// （覆盖率判据）都转调它，免得写两份、报告和机制打架。
        ///
        /// **为什么这族要单开一个抽取函数**：它不是 `When &lt;事件&gt;, …` 形状 ——
        /// 卡面把事件写成了**介词短语**（`After receiving a Dark Pact`），主语省略。
        /// 省略的主语在卡面上就是**这张卡自己** ⇒ `SelfOnly`（和 `When deployed, …` 同一条路）。
        ///
        /// ⚠️ **事件名必须仍然是「解析得出」的那一个**（`GetsDarkPact`）——
        ///    `EffectResolver` 发契约那处已经在广播它了，这里只是**换个写法挂上去**。
        ///    认不出的（正文解析失败）一律 `return false`，保持「认不出就认不出」的诚实。
        /// </summary>
        static bool TryParseAfterDarkPact(string seg, out WhenEvent ev, out string body,
                                          out List<EffectOp> ops)
        {
            const string head = "after receiving a dark pact";
            ev = null; body = null; ops = null;
            if (string.IsNullOrEmpty(seg)) return false;
            string s = seg.Trim();
            if (s.Length <= head.Length) return false;
            if (!s.StartsWith(head, System.StringComparison.OrdinalIgnoreCase)) return false;

            string rest = s.Substring(head.Length).TrimStart();
            if (rest.StartsWith(",")) rest = rest.Substring(1).TrimStart();
            if (rest.Length == 0) return false;

            body = rest;
            // 🔴 2026-10-19（`A1690`）：这也是「事件层已认领的正文」（`After receiving a Dark Pact, …`），
            //   事件没有单位宾语 ⇒ 裸 `adjacent` 按原版 100 = `Self`（见 `EffectText.Parse` 的 `whenBody`）。
            ops = EffectText.Parse(body, out _, out _, whenBody: true);
            if (ops == null || ops.Count == 0) { ev = null; body = null; ops = null; return false; }
            ev = new WhenEvent { Kind = WhenEvent.GetsDarkPact, SelfOnly = true };
            return true;
        }

        /// <summary>
        /// 这一句**是不是已经由另一个层接手了** —— 所以 `EffectText` 的覆盖率**不该**把它报成
        /// 「完全不认识 / 半懂」。返回接手的那个层的名字（报告里要显示），没有则 null。
        ///
        /// 🆕 2026-09-14 A5 批 1。**为什么需要它**：单位卡有三族句子**机制一直在跑**，
        /// 而 `EffectText` 认不出「那句壳」，于是它们一直挂在
        /// `_tmp_view/unit_desc_unparsed.txt` 的 ① 栏里 ⇒ **报表虚低、下一个人会去做已经做完的事**：
        ///   · `When &lt;事件&gt;, &lt;正文&gt;` —— 走**事件层**（`AddWhenTrigger` → `WhenTriggers` →
        ///     `BroadcastWhen`）。⚠️ 它**只看正文那半句**，从不看 `When` 这个壳。
        ///   · `Talent: &lt;名&gt;` —— 走 `TalentName` + `RuleCore.SpawnTalents`（规则书 `:218`）。
        ///   · `Companion N: &lt;卡名&gt;` —— 走 `CompanionName` + `RuleCore.PlayCard`。
        ///
        /// ⚠️ **判据全部转调现有的抽取函数**（`TryParseWhenSentence` / `ExtractTalent` /
        ///    `ExtractCompanionName`），**一行新文法都不写** —— 否则又是「两处写同一条规则」。
        /// ⚠️ 事件那一族**只对单位卡成立**（`CanListenForEvents => IsUnit`）；非单位卡的那句
        ///    `When …` 是**手牌陷阱**，走 `EffectText.SplitHandTrapWhen` 那条路（另一层）。
        /// </summary>
        public static string HandledByOtherLayer(CardDef c, string seg)
        {
            if (c == null || string.IsNullOrEmpty(seg)) return null;

            if (c.CanListenForEvents)
            {
                List<WhenEvent> evs; string body; List<EffectOp> ops;
                if (TryParseWhenSentence(seg, out evs, out body, out ops)) return "事件层（WhenTriggers）";
                // 🆕 `After receiving a Dark Pact, …`（无 `When` 前缀，2026-09-14 A5 批 2）——
                //    同一层（`WhenTriggers`），只是卡面把事件写成介词短语。判据转调同一个抽取函数。
                WhenEvent dpEv; string dpBody; List<EffectOp> dpOps;
                if (TryParseAfterDarkPact(seg, out dpEv, out dpBody, out dpOps)) return "事件层（WhenTriggers）";
                // 🆕 `<效果> when <事件>`（**后缀形**，`A1461` / `A1575`，2026-10-12）—— 同一层
                //    （`AddWhenTrigger` 的 ①-c 支），只是卡面把效果写在前面。
                //    判据**转调注册侧用的那一个函数**，不在报表里另写一份切分。
                string wSufEv; string wSufBody; List<EffectOp> wSufOps;
                if (EffectText.TryWhenSuffix(seg, out wSufEv, out wSufBody, out wSufOps))
                    return "事件层（WhenTriggers）";
            }
            if (ExtractTalent(seg) != null) return "天赋（TalentName）";
            // 🆕 2026-09-14 A5 批 4：**天赋的裸名写法** —— 卡面印的是 `[Talent 图标] Talent: <名>`，
            //   数据管线把图标和 `Talent:` 前缀**一起剥掉了**（照成品卡图核过，铁律 7），
            //   所以 `ExtractTalent` 找不到它，这几段一直挂在「完全不认识」里。
            //   判据**转调同一个抽取函数**，再要求「这一段**恰好等于**本卡已抽出来的天赋名」——
            //   两道闸都在，不会把效果正文误判成名字。
            //   实测 3 张：`Aun'Va` 的 `Ethereal Supreme` · `Azrael` 的 `Supreme Grand Master` ·
            //   `Abaddon the Despoiler` 的 `Chosen of the Four`（它的名字是从 `keywords` 里抽的）。
            if (c.TalentName != null && ExtractBareTalentName(seg) == c.TalentName) return "天赋（TalentName）";
            if (ExtractCompanionName(seg) != null) return "伴生（CompanionName）";
            // 🆕 2026-09-14 A5 批 4：**开局上手**（`Start the game with <卡名> in hand.`）——
            //    走 `CardDef.StartWithInHand` + `RuleCore.NewBattle` 里的 `SetupStartWith`。
            //    实测 2 张督军（`Logan Grimnar` / `Sylar Hexcorn`），判据转调同一个抽取函数。
            if (ExtractStartWith(seg) != null) return "开局上手（StartWithInHand）";
            // 🆕 2026-09-14 A7：**光环**（`Adjacent units have Armour 1` 那一族）——
            //    走 `AuraSpecs` + `Core/Aura.cs`，**不是 op**（没有触发时机，由常驻层维护生命周期）。
            //    ⚠️ 这一族**只在单位卡 / 督军卡上**（`[tactic]`/`[defence]` 实测 0 张），
            //       所以这一条只影响那张单位卡报表的 ① 栏，不改变「战术卡能不能打出去」。
            AuraSpec au;
            if (Auras.TryParse(seg, out au)) return "光环（AuraSpecs）";
            // 🆕 2026-09-14 A5 批 4：**静态改战斗规则** —— 不是 op、不登记任何东西，
            //    只在各自那一个读点上现判（`FieldAttack` / `DeclareAttack` / `IsValidTarget` / `CostOf`）。
            //    报表要不认这一族的话，这 4 句会一直挂在「完全不认识的句子」里（报表虚低）。
            if (MatchStaticBattleRule(seg) != null) return "静态改战斗规则";
            return null;
        }

        /// <summary>
        /// 本卡**当某件事发生时**该结算的那串 op。没有就是 null。
        ///
        /// <paramref name="who"/> = 发生事件的那个单位归谁（`-1` 无归属）；
        /// <paramref name="card"/> = 那个单位的卡。
        /// <paramref name="listenerUnit"/> / <paramref name="subject"/> = 判**自指**
        /// （`When deployed, …`）用的两头，见 <see cref="WhenEvent.SelfOnly"/>。
        /// 判据全在 <see cref="WhenEvents.Matches"/>（**只此一份**，见那个文件的文件头 ⚠️②）。
        /// </summary>
        public List<EffectOp> FireWhen(string kind, int listener, int who, CardDef card,
                                       UnitState listenerUnit = null, UnitState subject = null,
                                       UnitState actor = null, UnitState target = null, int targetWho = -1)
        {
            if (kind == null || _whenTriggers.Count == 0) return null;
            List<EffectOp> acc = null;
            foreach (var t in _whenTriggers)
            {
                if (t.Ev == null || t.Ev.Kind != kind) continue;
                if (!WhenEvents.Matches(t.Ev, listener, who, card, listenerUnit, subject,
                                        actor, target, targetWho)) continue;
                if (acc == null) acc = new List<EffectOp>();
                acc.AddRange(t.Ops);
            }
            return acc;
        }

        /// <summary>
        /// 本卡在**手里时**监听的事件里，<paramref name="kind"/> 这一类命中的那些（降费族）。
        /// 没有就是 null。
        /// </summary>
        public List<CostWhen> FireCostWhen(string kind, int listener, int who, CardDef card)
        {
            if (kind == null || _costWhens.Count == 0) return null;
            List<CostWhen> acc = null;
            foreach (var t in _costWhens)
            {
                if (t.Ev == null || t.Ev.Kind != kind) continue;
                if (!WhenEvents.Matches(t.Ev, listener, who, card)) continue;
                if (acc == null) acc = new List<CostWhen>();
                acc.Add(t);
            }
            return acc;
        }

        // ---- ICardProvider ----
        /// <summary>**显示名** —— 就是 <see cref="Name"/> 的别名（`ICardProvider.Title` 那一格）。
        /// ⚠️ 中文名在 <see cref="NameZh"/>（可能为空串），要不要回退到英文由表现层决定。</summary>
        public string Title { get { return Name; } }

        /// <summary>`unit` 或 `hero`（督军）—— **会作为 <see cref="UnitState"/> 出现在棋盘上**的那两类。
        ///
        /// 🔴 **打字的分流口就是它**（现核全仓 31 处读它），典型几处：
        /// `RuleCore.PlayCard` 开头那句 `if (!card.IsUnit) return CanPlayTactic(…)` ·
        /// `EffectResolver.PlayTactic` 反过来的那句守卫 · `CreatePool` 造牌候选池的 `unitsOnly` ·
        /// `EffectText.SplitHandTrapWhen` 用 `c.IsUnit` 把单位卡挡在手牌陷阱之外。
        /// ⇒ 改 `Type` 的取值 / 改本属性 = **成片改行为**，且是静默的。
        /// </summary>
        public bool IsUnit { get { return Type == "unit" || Type == "hero"; } }

        /// <summary>
        /// 🆕 **2026-10-25（引擎线 `X20`）：这是一张「隐藏附魔模板」**（`Type == "enchantment"`，
        /// 原版 `cardType 20` 的附魔卡；判据/语义 → <see cref="Type"/> 的 doc）。
        ///
        /// <para>它**不是可打出的卡**：`IsUnit` 恒假、不进卡组/手牌/收藏、不能被 `create` 造出来。
        /// 唯一存在形式 = 挂在某个 `CardInstance` 上（`Core/Enchantment.cs`）。
        /// ⛔ **判据只此一处**（原来那些「按 `Type` 逐个字符串相等」的地方不要各写一份）。</para>
        /// </summary>
        public bool IsEnchantment { get { return Type == "enchantment"; } }

        /// <summary>
        /// 这张卡**能不能当事件监听者** —— 也就是 `When &lt;事件&gt;, …` 收下来的监听器**有没有人会消费它**。
        ///
        /// 🔴 **2026-09-13 候选 E 加**。判据不是「卡面写没写 `When`」，而是
        /// **「它会不会作为 <see cref="UnitState"/> 出现在棋盘上」** —— 因为
        /// <c>EffectResolver.BroadcastWhen</c> 收集监听者时**只扫棋盘上的单位**
        /// （`ctx.Players[p].Board[s]`），别处一概不看。
        /// ⇒ **战术卡 / 防御卡 / 督军以外的一切非单位卡**，它的 `WhenTriggers` 是**一条永远没人消费的监听器**。
        ///
        /// 后果不只是浪费：它会进 <see cref="WhenEvents.UnknownPhrases"/> 那个报告桶，
        /// 于是**自检的「认不出的短语」清单里多出一条根本不该存在的项** ——
        /// 实测就是 `played`（`Reconnaissance Mission`，DarkAngels **战术卡**）：
        /// 它的卡面是 `Choose a card in your opponent's hand. When played, gain 3 Quest Points`，
        /// 而那句 `When played, …` **本来就已经会被结算**（`EffectText` 按 `.` 切句 →
        /// `Re gain` 认得「gain 3 Quest Points」→ 主语 `when played,` 根本不参与）。
        /// ⇒ 它**不是漏做，是误报**：报告让我们去补一条根本不该有的监听器。
        ///
        /// ⚠️ **为什么不给 `played` 单独开一个解析分支**：那会**正中陷阱** ——
        ///   认出来了、监听器也注册了，而这张卡永远不在棋盘上 ⇒ 又是一条永远不响的监听器，
        ///   而且**卡面不打 `*`、不报错**（正是本工程红线里的静默失效）。
        ///   `WhenEvent.SelfOnly` 的注释里早就把这条坑写死过。
        /// ⚠️ 所以正确的做法是**在源头判卡类**（本属性），让它**既不注册、也不进报告桶** ——
        ///   这是**结构性**的修，不是一个会随时间失效的白名单。
        /// </summary>
        public bool CanListenForEvents { get { return IsUnit; } }
        /// <summary>
        /// 规范化后的**关键词 → X 值**（`ICardProvider.Keywords`）。键是小写规范名
        /// （`"flying"` / `"armour"`），值是 `KeywordTable.Parse` 算出来的数。
        ///
        /// 🔴 **值 `1` 不等于「卡面印了 1」** —— 没写数字的词由 `KeywordTable.FirstNumber` **兜底成 1**（「存在即真」）· 🔶 自己设计（非原版）：这个兜底值**是我们挑的** —— 原版 `CardTraitData._traitValue` 对「只写了词、没写数字」的 trait 存的是 **0**（`traits SW21`：`pack`/`ferocity` 的 `GetDefaultTraitValue` 都是 0，而我们的 `Keywords` 是 1）· 判据拿不到原版运行时那一格（`GetCurrentTraitValue` 读的是 `+0x128` 的 `_traitValue`，我们只从卡表落 `cardTraits` 的 value）⇒ 只有「有没有」这一侧能与原版逐值对齐，**取数**那一侧本池没有消费者依赖它（数值词 `armour`/`blast` 全部印了数字）· 调度台 B8_AM 2026-10-26 裁定.
        /// （「卡面到底有没有印数字」是**另一个集合**：<see cref="NumericKeywords"/>）。
        /// ⚠️ 所以：**判「有没有这个词」用 <see cref="Has"/>，取数用 <see cref="KwValue"/>，
        /// 判「要不要画角标」用 `NumericKeywords`/`KeywordTable.HasNumber`** —— 三件事，别混用。
        /// </summary>
        public IReadOnlyDictionary<string, int> Keywords { get { return _keywords; } }

        /// <summary>
        /// 🆕 2026-09-29 **卡面原文里写了数字**的关键词（规范化键）—— 徽标角标画不画看它。
        ///
        /// 与 `Keywords` 的**值**是两件事：`Keywords["flying"] = 1` 是「有这个关键词」的兜底值
        /// （`KeywordTable.FirstNumber` 对没有数字的返回 1），而本集合回答的是
        /// **「原版眼里这个词条有没有数值」**（`CardTrait.GetNewTrait(..., defaultValue = 0)`）。
        /// 判据与用途 → `KeywordTable.HasNumber` / `Badges.For`。
        /// </summary>
        public IReadOnlyCollection<string> NumericKeywords { get { return _numericKeywords; } }

        /// <summary>
        /// 关键词 → 效果（**只有「我们自己设计的卡」那一族**才有 —— 见 `A1618` 那一段）。
        /// 判据 = `EffectSpec.Parse`（封闭文法），**原版卡恒为空表**。
        /// </summary>
        public IReadOnlyDictionary<string, EffectSpec> Effects { get { return _effects; } }

        /// <summary>
        /// 带了效果文字但**我们自定的封闭文法解不出来**的那些（`EffectSpec.Parse` 返回 null）。
        ///
        /// 🔴🔴 **2026-10-12（`A1618`）就地订正（铁律 5）**：本条原来写
        ///   「（卡面标 `*`，别装作能跑）」—— **那一句今天不成立**：
        ///   · **原版卡的卡面 `*` 不走这里**。真正判它的是
        ///     `BattleDriver.UnimplementedNotes` → `EffectText.WillRunOps` + `EffectText.OpHasMechanism`
        ///     （**按卡类型问对的层**）。拿本属性去解释卡面那个 `*` 会得到一个**反的**结论：
        ///     改前全池 **122 处**触发正文（带 `rally` 86 / `strike` 23 / `slay` 9 /
        ///     `backlash` 3 / `penitence` 1）**这 122 处标着 `*`、而正文真的会跑**
        ///     （`TriggerOps` 122/122 命中）。
        ///   · **原版卡恒为空**（构造函数里那道 `if (FromOriginalPool)`）：`EffectSpec` 是
        ///     给**我们自己设计的卡**写的极小封闭文法（只认 `Damage`/`Heal`/`Draw`），
        ///     拿它去判原版卡面英文 = **问错了层**。原版卡的「正文会不会跑」在
        ///     <see cref="TriggerOps"/>（机制侧）与 `EffectText.WillRunOps`（卡面/报表侧）。
        /// ⇒ **判据只此一份、按层问**：⛔ 别再加第三台解析器，也⛔ 别把本属性当原版卡的体检表。
        /// </summary>
        public IReadOnlyList<string> UnparsedEffects { get { return _unparsed; } }

        /// <summary>
        /// 这张卡有没有**解析成功的主动技能**（`Ability: &lt;正文&gt;` 那一条，见 <see cref="Ability"/>）。
        ///
        /// ⚠️ 判据是 `Ability != null`，**不是「卡面上写没写 `Ability:`」**：
        /// 写了但 <see cref="EffectSpec.Parse"/> 解不出来的，那条会进
        /// <see cref="UnparsedEffects"/>，这里**仍然是 false**。
        /// ⇒ 拿它当「这张卡没有主动技能」用之前，先看 `UnparsedEffects` 有没有那一条。
        ///
        /// 🔴 **2026-10-12（`A1618`）实测口径**：`Ability:` 这一档是**我们自己设计的卡**用的
        ///   （`EffectSpec` 封闭文法）。**现扫全池 1126 张：`keywords` 里带 `Ability` 的 0 张、
        ///   `desc` 里写 `Ability:` 的也是 0 张** ⇒ 原版卡这一档恒 false，与「原版怎么表达主动能力」
        ///   （替代行动 `Pray:`/`Duty:`… 与 `Oath N:` 各自那条路）**不冲突、也不互相代言**。
        /// </summary>
        public bool HasAbility { get { return Ability != null; } }

        /// <summary>这个关键词对应的效果。没有返回 null —— 调用方必须判。
        /// ⚠️ 只覆盖**我们自己设计的卡**那一族（见 <see cref="Effects"/> 的说明）。</summary>
        public EffectSpec Effect(string keyword)
        {
            EffectSpec s;
            return (keyword != null && _effects.TryGetValue(keyword, out s)) ? s : null;
        }

        /// <summary>
        /// 🔴 **「这条关键词的正文会不会真的跑」—— 全类【唯一】判据**（`A1618` 立的账）。
        ///
        /// **为什么要有它**：同一句卡面正文原来有**两条解析路径**（`EffectSpec` 与 `EffectText`），
        /// 对同一句给出**相反的结论**（本工程点名的红线：两处写同一条规则 = 迟早不一致）。
        /// 本方法把「哪条路径算数」按**卡的来源**一次定死，调用方只问这一处：
        ///
        /// | 卡的来源 | 正文由谁解析 | 「会不会跑」的判据 |
        /// |---|---|---|
        /// | **我们自己设计的卡**（`FromOriginalPool == false`） | `EffectSpec` 封闭文法 | `Effect(kw)` 非空 |
        /// | **原版卡**（`FromOriginalPool == true`） | `EffectText`（`TriggerOps`） | `TriggerOps(kw)` 非空 |
        ///
        /// ⛔ **两条都不许「两个都试、有一个算一个」** —— 那正是原来的病：
        ///   反过来问「`EffectSpec` 解不出就算跑不了」会把**全池 122 处真会跑**的触发正文判死。
        ///
        /// ⚠️ **它不管**「结算层有没有机制」（解析得出来、载荷没机制那一族）—— 那一份判据在
        ///   `EffectText.OpHasMechanism`（卡面 `*` 与覆盖率报表共用），⛔ 别在这儿抄第二份。
        /// 🔴 **它也不管「正文是不是【全懂】」**（`A1631`，2026-10-21 就地补的这一句）——
        ///   `body` 里**解得出的话被收下、解不出的那几句原来不留痕** ⇒ 本方法在半懂那一档
        ///   **照样返回 true**（假绿）。要问「跑得全不全」问 <see cref="BodyFullyResolves"/>
        ///   （或直接看 <see cref="TriggerGap"/>）。**两个问题分开问**。
        /// ⚠️ `Ability` 那一档两条路共用一个字段（见 <see cref="HasAbility"/>），单独问。
        /// </summary>
        /// <param name="keyword">规范键（小写，见 `KeywordTable`）。传 null / 空返回 false。</param>
        public bool BodyResolves(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return false;
            if (keyword == KeywordTable.Ability) return Ability != null;
            // 原版卡：正文在触发层那本账上（`CollectTriggerOps` 收的，结算器读的也是它）
            if (FromOriginalPool) return TriggerOps(keyword) != null;
            // 我们自己设计的卡：封闭文法那一栏
            return Effect(keyword) != null;
        }

        /// <summary>
        /// **这张卡上有没有这个关键词** —— 判据就是**规范化后的键在不在 <see cref="_keywords"/> 里**。
        ///
        /// 🔴 **改它 / 用它之前必须知道的三件事**（三条都踩过）：
        ///   ① **它是 [静态的卡面事实]，不是 [场上的实时状态]**。牌离场/被 `gain`/`lose` 关键词那类效果
        ///      改过之后，正确答案在 **<see cref="UnitState.Has"/>**（同一形状的另一份）。
        ///      对局中判「它现在还有没有 Stealth」用的是后者 —— **别拿本方法去顶**。
        ///   ② **它说不出「有没有机制」**。`Has("waystone") == true` 只说明**卡面写了这个词**；
        ///      「这一版引擎会不会结算它」在 `KeywordTable.Implemented` —— **另一张表**
        ///      （它的注释写着「其余关键词会被解析出来但并不参与结算」）。两个问题分开问，
        ///      ⛔ 别拿本方法当「已实现」的判据（`RoutableTriggers` 上面那段实测反证过一次）。
        ///   ③ **认不出的词根本不在这里**。`KeywordTable.Parse` 对 `Normalize` 认不出的词是
        ///      `continue` 丢掉的（**静默失败**，靠 `KeywordTable.NoteDropped` 留痕）⇒
        ///      卡面明明写了、`Has` 却是 false。加卡表之后自检里出现「丢弃」那一行就是它。
        ///
        /// ⚠️ 键是**小写规范名**（`"flying"` / `"cantattack"`）—— `Has("Flying")` 恒 false。
        /// 常量都在 `KeywordTable` 里，**别手打字符串**。
        /// </summary>
        /// <param name="keyword">规范化后的关键词名（`KeywordTable` 里那些常量，小写）。</param>
        public bool Has(string keyword)
        {
            return _keywords.ContainsKey(keyword);
        }

        /// <summary>关键词的 X 值。无数字的关键词（Shield/Flying…）按「存在即真」取 1</summary>
        public int KwValue(string keyword)
        {
            int v;
            return _keywords.TryGetValue(keyword, out v) ? v : 0;
        }

        public override string ToString()
        {
            return IsUnit ? $"{Name}({Cost}费 {Attack}/{Health})" : $"{Name}({Cost}费 {Type})";
        }

        // ==================================================================
        //  🆕 2026-10-25（E1 · 属性模型 Stage 2 · ②）—— `extrinsic` 的两个 trigger
        // ==================================================================

        /// <summary>
        /// 原版 `AbilityTrigger.WhileInPlay(20)` / `WhileInPlayVariable(240)` —— **只有这两个**会产生
        /// `CardEffect.extrinsic = true`（判据 §7·1）：
        /// 写点 `RawCardScript.TriggerAbility`（`RawCardScript.cs:1770-1781`，`whileInPlay` / `whileInPlayVariable` 两格）
        /// → 落点 `AbilityLogic__PlayAbility.c:1193-1199`（`effect.extrinsic(+0x30) = whileInPlay || whileInPlayVariable`）
        /// 与 `:1352-1356`（`extrinsicVariable(+0x31) = whileInPlayVariable`）；
        /// 枚举值 `AbilityTrigger.cs:6`=20 · `:39`=240。
        /// ⚠️ **⛔ 别读 SO 里那两列**（`cards_raw.json` 的 `extrinsic`/`extrinsicVariable`）—— 运行时要被覆盖的序列化残留
        /// （实测 `trigger==20` 的 17 个效果里只有 5 个 SO `extrinsic=1`）。
        /// </summary>
        public static bool IsExtrinsicAbilityTrigger(int trigger)
        {
            return trigger == 20 || trigger == 240;
        }

        /// <summary>
        /// 这张卡有没有**带 extrinsic 的 ability**。三档同 <see cref="AbilityTriggerPresence"/>：
        /// <c>1</c> 有 / <c>0</c> 明确没有 / <c>-1</c> **未知**（旧表 / 缺列 —— ⛔ 未知不许读成「没有」）。
        /// <para>⚠️ **卡级近似**：同一张卡可以同时有 `Rally(30)` 与 `WhileInPlay(20)`，而我们的效果**按正文句子**结算、
        /// 不记「这句话来自哪条 ability」⇒ 卡级 flag **不能**逐句判 extrinsic。运行时的判据是
        /// `UnitState.IsExtrinsicSource`（`Auras.GrantTag` ⇒ extrinsic），它覆盖 trigger 20/240 里**所有光环形状**的效果
        /// （实测 2026-10-25：trigger 20 的 13 张卡 19 段里 11 段、trigger 240 的 33 张卡 42 段里 27 段被
        /// `Auras.TryParse` 收下；其余是印刷关键词或同卡其它 trigger 的一次性效果）。</para>
        /// </summary>
        public int ExtrinsicAbilityPresence
        {
            get
            {
                if (!AbilityTriggersVersioned) return -1;
                return (_abilityTriggers.Contains(20) || _abilityTriggers.Contains(240)) ? 1 : 0;
            }
        }

        // =====================================================================================
        //  🆕 **2026-10-26（执行代理 `G17` · 批次 6 · 第三道闸 ③）：
        //  【按 trigger 遍历 ability 级 criteria 行】的入口**
        // =====================================================================================
        //  为什么需要它：`AbilityLevelCriteriaForTrigger` 的契约是「**唯一**定位到一条 ability」——
        //  trigger 撞车（同卡两条同 trigger 的 ability，实测 89 张）时它只能回「不唯一」，
        //  而有一类**存在性**判定（「这张卡**有没有**某类 ability 级条件」）不需要唯一定位，
        //  只需要**逐行扫**。判据实例 = 原版 `CardScript__HasWhileInPlayAdjacentEffect.c`：
        //    `HasWhileInPlayAbility()` ∧ `∃ cardAbilities[i].targetCriteria.targetsAffected(+0x10) == 100`
        //  （🔴 读的是 **ability 级** `CardAbility.targetCriteria(+0x30)`，逐字现读 ·
        //    cpp2il `CardScript.cs:6865-6919` 与 `decomp_full` 两份一致；
        //    ⚠️ **不是** `AbilityLogic.targetCriteria(+0x28)` —— 那是另一层的同名对象）。
        //  ⚠️ **数据现状（如实记录，⛔ 别当「已覆盖」）**：现读 v30 卡池
        //    `abilityLevelCriteria` 共 86 行 / `targetsAffected ∈ {10:62, 30:8, 20:8, 90:7, 55:1}`，
        //    **`ta == 100` 的行 = 0**；而 `ta == 100` 的 18 行全在 **logic 级**
        //    （`abilityTargetCriteria`，`AbilityLogic.targetCriteria`）。⇒ 拿本入口照原版判
        //    `HasWhileInPlayAdjacentEffect` 会得到 **0 张**；是否改用 logic 级那一列是**另一个裁定**
        //    （已写进 `报告/G17_第6轮.md` §④ 与本入口的交接），⛔ 本入口不改口径。
        // =====================================================================================

        /// <summary>🆕 2026-10-26（`G17`）：**按 trigger 名遍历这条卡的 ability 级 criteria 行**
        /// （原版 `CardAbility.targetCriteria` `+0x30`，逐行 = `cardAbilities` 下标）。
        ///
        /// <para>返回 `List&lt;KeyValuePair&lt;int, CountSetSpec&gt;&gt;`：`Key` = `cardAbilities` 下标
        /// （可直接喂 <see cref="AbilityLevelCriteriaAt"/>），`Value` = 那一行的 36 格
        /// （`null` = 坏行/没落，今天数据里没有）。</para>
        ///
        /// <para><paramref name="why"/> 的契约（**与 <see cref="AbilityLevelCriteriaForTrigger"/> 同一套**）：</para>
        /// <list type="bullet">
        /// <item>空列表 + `why == null` ⇒ **明确没有**这一类的行（这条 trigger 下没有 ability，
        ///   或者它的 criteria 是 `ta = any` ⇒ 生成器不落行）；</item>
        /// <item>非空列表 + `why == null` ⇒ 正常（**有多少行全在这儿**；⛔ 与「唯一定位」不同，
        ///   这里**允许**同 trigger 多行）；</item>
        /// <item>空列表 + `why != null` ⇒ **判不了**（列没落 / 认不出 trigger 名 /
        ///   有行的 `trigger` 未知）⇒ 调用点**出声并放行**（⛔ 不许当「没有」）。</item>
        /// </list>
        /// <para>⚠️ 行的 `trigger` 取自生成器那一列（`abilityLevelCriteria[].trigger`）；
        /// `-1`（读不到）的行**不参与**任何 trigger 的匹配，但只要存在这样的行，
        /// 本方法会把 `why` 置成「有 N 行 trigger 未知」——因为**不能排除**它本来属于被查的那个
        /// trigger（现读全池 `trigger = -1` 的行 **0** 条）。</para>
        /// <para>⚠️ 纯读取、无副作用；顺序 = `cardAbilities` 下标升序（可复现）。</para>
        /// </summary>
        public System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<int, CountSetSpec>>
            AbilityLevelCriteriaRowsForTrigger(string triggerName, out string why)
        {
            why = null;
            var rows = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<int, CountSetSpec>>();
            if (!AbilityLevelCriteriaVersioned)
            {
                why = "`abilityLevelCriteria` 列没落（旧表 < v26）⇒ **未知**（⛔ 不是「没有条件」）";
                return rows;
            }
            int n = AbilityTriggerNumber(triggerName);
            if (n < 0)
            {
                why = $"认不出 trigger 名「{triggerName}」（不在 AbilityTrigger 枚举表里）";
                return rows;
            }
            var abs = new System.Collections.Generic.List<int>(_abilityLevelCriteria.Keys);
            abs.Sort();
            int unknown = 0;
            for (int i = 0; i < abs.Count; i++)
            {
                int ab = abs[i];
                int tg;
                if (!_abilityLevelRowTrigger.TryGetValue(ab, out tg) || tg == -1) { unknown++; continue; }
                if (tg != n) continue;
                rows.Add(new System.Collections.Generic.KeyValuePair<int, CountSetSpec>(ab, _abilityLevelCriteria[ab]));
            }
            if (unknown > 0 && rows.Count == 0)
                why = $"这张卡有 {unknown} 行 `abilityLevelCriteria` 的 `trigger` **未知**（-1）"
                    + $"⇒ 判不出「没有 trigger = {n}（{triggerName}）的行」还是「就是它」";
            return rows;
        }

        // =====================================================================================
        //  🆕 **2026-10-26（执行代理 `B8_D` · 任务 3）：原版
        //  `CardScript.HasWhileInPlayAdjacentEffect` 的第 ③ 支（ability 级 `targetsAffected`）**
        // =====================================================================================
        //  判据（🥇 `D:/2/tools/decomp_full/CardScript__HasWhileInPlayAdjacentEffect.c:28-43` ·
        //  与 🥈 `cpp2il/out_cpp2il_dev_ilspy/CardScript.cs:6865-6919` 逐句一致）：
        //    遍历 `rawCardScript.cardAbilities(+0x290)`，只要某一条
        //    `ability.targetCriteria(+0x30)` 非空、且 `targetCriteria.targetsAffected(+0x10) == 100`
        //    ⇒ **返回 true**；扫完没有 ⇒ false。
        //  🔴 **读的是 ability 级 `+0x30`，不是 logic 级 `AbilityLogic.targetCriteria(+0x28)`**
        //    —— 那是另一层的同名对象（`ta == 100` 的 17 行**全在 logic 级**）。
        //
        //  ⚠️ **数据现状（2026-10-26 现读，⛔ 别当「已覆盖」）**：全池 `abilityLevelCriteria` 86 行，
        //    `targetsAffected ∈ {10:62, 30:8, 20:8, 90:7, 55:1}` —— **`== 100` 的行 = 0**
        //    ⇒ 照原版逐字判，全池 **0 张**命中（这正是调度台 2026-10-26 裁定「照原版、恒 false」的依据）。
        // =====================================================================================

        /// <summary>
        /// 🆕 2026-10-26（`B8_D`）：**这张卡的 ability 级 criteria 行里，有没有
        /// `targetsAffected == <paramref name="targetsAffected"/>` 的那一条**。
        ///
        /// <para>语义/判据 → 上面那一段（原版 `CardScript__HasWhileInPlayAdjacentEffect.c:28-43`）。
        /// ⛔ 注意它**不按 trigger 过滤** —— 原版是「逐条 `cardAbilities`、只看 `targetCriteria`」，
        /// 与那一条 ability 的 trigger 无关。</para>
        ///
        /// <para><paramref name="why"/> 的契约（与 <see cref="AbilityLevelCriteriaForTrigger"/> 同一套）：
        /// `null` = 判得出（返回 false 就是**明确没有**）；非空 = **判不了**（列没落 / 有行的
        /// `targetsAffected` 是 `-1` 未知）⇒ 调用点**出声**，⛔ 不许当「没有」。</para>
        /// </summary>
        public bool AnyAbilityLevelCriteriaTargetsAffected(int targetsAffected, out string why)
        {
            why = null;
            if (!AbilityLevelCriteriaVersioned)
            {
                why = "`abilityLevelCriteria` 列没落（旧表 < v26）⇒ **未知**（⛔ 不是「没有」）";
                return false;
            }
            int hit = 0, unknown = 0;
            foreach (var kv in _abilityLevelCriteria)
            {
                CountSetSpec s = kv.Value;
                if (s == null || s.TargetsAffected == CountSetSpec.Unknown) { unknown++; continue; }
                if (s.TargetsAffected == targetsAffected) hit++;
            }
            if (hit > 0) return true;
            if (unknown > 0)
                why = $"这张卡有 {unknown} 行 `abilityLevelCriteria` 的 `targetsAffected` **未知**"
                    + $"（-1）⇒ 判不出「没有 == {targetsAffected} 的行」";
            return false;
        }

        // =====================================================================================
        //  🆕 2026-10-26（执行代理 `B8_Q` · 任务 1/2）：**原版 trait 清单模型（`defaultTraits`）+ `keyword` 字段**
        // =====================================================================================
        //  【一 · `armour` 到底算不算 trait —— 定案：不算，它是【字段】】
        //  原版 `RawCardScript` 把「trait 清单」与「三围 / 护甲」分成两组字段（`il2cpp_out/dump.cs:23264` 的
        //    `public int armour; // 0xA0` 与 `:23325` 的 `public List<CardTraitData> CardTraits; // 0x230`）：
        //    · `armour` = **独立 int，`+0xA0`**。运行时由 `CardScript.CardSetup` 读进
        //      `EntityScript.currentArmourValue(+0xB8)`，与 `currentMaxHealth` / `currentBaseMeleeAttack` /
        //      `currentBaseRangedAttack` **四兄弟并列**、逐个从 raw 的四个字段读
        //      （🥈 `cpp2il/out_cpp2il_dev_ilspy/CardScript.cs:6465-6481`）；`AddArmour` 只动那一格
        //      （`.c:21-59`，负值夹 0）。
        //    · `CardTraits` = **`List<CardTraitData>`，`+0x230`**。`CountTraits` / `HasDefaultTrait` /
        //      `GetDefaultTraitValue` / `FindTraitInList` / `CheckIfTraitIsInList` **只扫这一张**
        //      （`decomp_full/RawCardScript__*.c` 五份方法体逐句读过 ⇒ 账 `战斗逻辑驱动.tsv` 那 5 行）。
        //    ⇒ **`armour` 不是 trait 家族的一员**（`DefinedTrait.armour = 1020` 只说明「护甲也占一个枚举位」，
        //      好让 `CardEffect.trait` 指得到它）。数据层面它**极少**进 `CardTraits`：
        //      现读 `cards_truth.json` 1,351 张 ⇒ `_trait == 1020` 的 **只有 5 张**
        //      （`BL27` · `GOF61` · `GSC28` · `GSC32` · `TL70`，`_traitValue` 全 = 1），
        //      而 `armour` 字段 `> 0` 的有 **81 张**。`ASH34 Avatar of Khaine` 是典型：
        //      `CardTraits = [talent]`、`armour = 2`。
        //  ⇒ 🔴 **我们原来那条等价映射（`Has` / `KwValue` / `Keywords.Count` ≡ 原版 trait 家族）不成立**：
        //      `_keywords` 里那条 `Armour N` 是**卡面关键词行**（PnP 印的），语义上对应原版的
        //      **`armour` 字段**（`_keywords[armour]` 正是 `UnitState.Armor` 的来源），
        //      **不是 `defaultTraits` 里的一条**。trait 家族一律读下面这四个方法。
        //      ⚠️ 现读全池 **81 张**带 `Armour N` 关键词（62×`Armour 1` · 17×`Armour 2` ·
        //      1×`Armour 2.` · 1×`Armour 3`），与 `armour` 字段 **81/81 逐张相等** ⇒
        //      `CountTraits` 会**逐张差 1**（那 5 张除外 —— 它们的 `armour` 本来就在 `CardTraits` 里）。
        //
        //  【二 · `keyword`（`+0x98`）是【另一件事】，同样别拿卡面那行橙字顶替】
        //    `RawCardScript.IsKeyword(Keyword)` = `*(int*)(raw+0x98) == param`（`RawCardScript__IsKeyword.c:5`），
        //    取值只有 9 档（`Keyword` 枚举：`none 0 / Infantry 5 / Vehicle 10 / Monster 15 / Building 20 /
        //    Battlesuit 25 / Drone 30 / Beast 35 / Daemon 40`，`dump.cs:45899-45912`），**没有 `Warlord`**。
        //    而 <see cref="Subtype"/> 是**卡面下部那行橙字**（PnP 判据）—— 两者在 4 张上不一致：
        //      · `BL1 Chaos Spawn`：卡面印 `Infantry`（亲读
        //        `d:/2/Warpforge部队卡片/Chaos/3部队/Warpforge_9_Chaos-Spawn.png`），
        //        SO `keyword = 40 Daemon` ⇒ **原版印刷与数据自相矛盾**，按数据记
        //      · `EC55 Lucius the Eternal` / `EC56 Lord Kaphrael` / `EC57 Xarahan Daemon Prince`：
        //        卡面印 `Warlord`（亲读
        //        `d:/2/Warpforge部队卡片/Emperor_s Children/1督军/Warpforge_03_Lucius-The-Eternal.png`），
        //        SO `keyword = 5 Infantry` ⇒ 同上
        //    ⇒ 全池 `keyword != 0` 的 589 张里 **585 一致、4 不一致**。`Subtype` 继续只当**显示**用；
        //      `IsKeyword` 的判据走下面的 <see cref="KeywordId"/>。
        //
        //  【三 · 为什么不在构造参数里加（行数纪律）】
        //    `CardDef.cs` 有 40 处账落点按 **行号** 引用，构造函数在 `:839-1000` ⇒ 在那里加一行会让它们
        //    整体漂移。⇒ 走「构造后挂载」（<see cref="AttachCardTraits"/> / <see cref="AttachKeywordId"/>），
        //    两个挂载点都在**类尾**，不挪任何既有行。
        //    ✅ **接线已经做完**（2026-11-02 就地订正 · 铁律 5 —— 原文写「接线不属于本代理白名单、要加
        //    `cardTraits: c.cardTraits`」，那是 `B8_Q` 当时的施工边界，**后来已经落了**）：
        //    `Data/CardDatabase.cs:1734-1735` 现读就是 `def.AttachCardTraits(c.cardTraits);` +
        //    `def.AttachKeywordId(c.keyword);` ⇒ 生产路径上 `CardTraitsKnown == true`、`KeywordId != -1`。
        //    只有**夹具 / 旧表**才可能没喂（那时查询返回「判不了」+ `why`，⛔ 不许静默当成「没有」）。
        // =====================================================================================

        /// <summary>原版一条 `CardTraitData`：`_trait`(`+0x18`) 的规范化名 + `_traitValue`(`+0x1c`)。</summary>
        public sealed class CardTraitEntry
        {
            /// <summary>规范化名（`KeywordTable.Normalize` 认得就用它；否则 = 去空白、去数字的小写原文）。
            /// ⚠️ `Normalize` 认不出 `Frenzied` / `Rage` / `Unstoppable` 三个真值 trait（`Prefixes` 没登记）
            /// ⇒ 本字段**不丢它们**（会丢的只是关键词那一层）。</summary>
            public string Name;
            /// <summary>原版 `_traitValue`。🔴 **没印数字的 trait 是 `0`**（`Talent` / `Ephemeral` / `Pack`），
            /// ⛔ **不是** `KeywordTable.Parse` 的兜底 `1` —— 那个兜底只服务「存在即真」的关键词判定；
            /// 原版 `CardTrait.GetNewTrait(..., int defaultValue = 0)` 的默认值是 0。</summary>
            public int Value;
            /// <summary>卡表原始写法（`Armour 1` / `Talent` / `Long Range`）。报表与出声用。</summary>
            public string Raw;
            public override string ToString() { return Raw ?? Name; }
        }

        /// <summary>原版 `RawCardScript.CardTraits`（`+0x230`）。`null` = **没喂**（≠「没有 trait」）。</summary>
        List<CardTraitEntry> _cardTraits;

        /// <summary>`defaultTraits` 这一列到底喂进来没有。`false` ⇒ 四个查询全部「判不了」。</summary>
        public bool CardTraitsKnown { get { return _cardTraits != null; } }

        /// <summary>原版 `CardTraits` 的只读视图（没喂 = `null`）。</summary>
        public IReadOnlyList<CardTraitEntry> CardTraits { get { return _cardTraits; } }

        /// <summary>
        /// 挂上原版 `CardTraits` 的**显示写法**（`cards_engine.json` 的 `cardTraits` 列，形如
        /// `["Armour 1", "Long Range"]`）。**`null` = 没喂**（什么都不做，保持 `CardTraitsKnown == false`）。
        ///
        /// ⚠️ **重复项照收**（原版是一张 `List`、`CountTraits()` 数的就是 `List.Count`）——
        ///   现读 1,351 张**没有一张有重复 trait**（1,138 条 / 750 张带 trait / 601 张没有），
        ///   但结构上别去重：去重就与 `CountTraits` 不等价了。
        /// </summary>
        public void AttachCardTraits(IEnumerable<string> raw)
        {
            if (raw == null) return;
            var list = new List<CardTraitEntry>();
            foreach (var item in raw)
            {
                string key = TraitKeyOf(item);
                if (key == null) continue;
                string head = KeywordTable.HeadOf(item);
                list.Add(new CardTraitEntry
                {
                    Name = key,
                    Raw = item,
                    Value = KeywordTable.HasNumber(head) ? KeywordTable.FirstNumber(head) : 0,
                });
            }
            _cardTraits = list;
        }

        /// <summary>
        /// 原版 `RawCardScript.CountTraits()`（`decomp_full/RawCardScript__CountTraits.c:9-12`：
        /// `+0x230 == null ⇒ 0`，否则 `List.Count`）。
        /// <para><paramref name="why"/>：`null` = 判得出；非空 = **没喂数据**（那时返回 `-1`，⛔ 不是 0）。</para>
        /// </summary>
        public int CountTraits(out string why)
        {
            why = null;
            if (_cardTraits == null) { why = CardTraitsWhy; return -1; }
            return _cardTraits.Count;
        }

        /// <summary>
        /// 原版 `RawCardScript.HasDefaultTrait(DefinedTrait)`（`.c:10-34`：遍历 `defaultTraits`、
        /// 命中 `_trait(+0x18) == param` ⇒ true）；`CheckIfTraitIsInList` 是**同一次线性扫**。
        /// <para>🔴 **`_keywords` 的 `Has` 不能顶它** —— 见类尾那段【一】。</para>
        /// </summary>
        public bool HasDefaultTrait(string trait, out string why)
        {
            why = null;
            if (trait == null) return false;
            if (_cardTraits == null) { why = CardTraitsWhy; return false; }
            string key = TraitKeyOf(trait);
            for (int i = 0; i < _cardTraits.Count; i++)
                if (_cardTraits[i].Name == key) return true;
            return false;
        }

        /// <summary>
        /// 原版 `RawCardScript.GetDefaultTraitValue(DefinedTrait)`（`.c:21-34`：找到就返回 `_traitValue`，
        /// 扫完没有 ⇒ `0`）。**「没有」与「值是 0」在原版里也分不开** ⇒ 我们照旧返回 0，
        /// 要分清先问 <see cref="HasDefaultTrait"/>。
        /// </summary>
        public int GetDefaultTraitValue(string trait, out string why)
        {
            CardTraitEntry e = FindDefaultTrait(trait, out why);
            return e != null ? e.Value : 0;
        }

        /// <summary>原版 `RawCardScript.FindTraitInList` 在「这张卡自己的 `defaultTraits`」上的那一支：
        /// 返回**命中的那条**；未命中 ⇒ `null` 且 `why == null`；没喂 ⇒ `null` 且 `why` 非空。</summary>
        public CardTraitEntry FindDefaultTrait(string trait, out string why)
        {
            why = null;
            if (trait == null) return null;
            if (_cardTraits == null) { why = CardTraitsWhy; return null; }
            string key = TraitKeyOf(trait);
            for (int i = 0; i < _cardTraits.Count; i++)
                if (_cardTraits[i].Name == key) return _cardTraits[i];
            return null;
        }

        const string CardTraitsWhy =
            "`cardTraits`（原版 `RawCardScript.CardTraits +0x230`）**没挂到 CardDef 上**"
            + "（`CardDatabase` 的 `new CardDef(...)` 还没传 `cardTraits:`）⇒ trait 家族**判不了**";

        /// <summary>trait 名归一化：先走 `KeywordTable.Normalize`（它认得那 51 个名字），认不出就退化成
        /// 「去空白、去数字的小写原文」（`Frenzied` / `Rage` / `Unstoppable` / `Long Range` 走这一支）。</summary>
        static string TraitKeyOf(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            string norm = KeywordTable.Normalize(raw);
            if (norm != null) return norm;
            string head = KeywordTable.HeadOf(raw).Trim().ToLowerInvariant();
            var sb = new System.Text.StringBuilder(head.Length);
            for (int i = 0; i < head.Length; i++)
            {
                char c = head[i];
                if (char.IsWhiteSpace(c) || char.IsDigit(c)) continue;
                sb.Append(c);
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        // ---- 原版 `RawCardScript.keyword`（`+0x98`）—— 与 `Subtype` 是两件事（见类尾【二】）------------

        int _keywordId = -1;

        /// <summary>原版 `RawCardScript.keyword`（`+0x98`，`Keyword` 枚举原值）。
        /// **`-1` = 没喂**（≠ `none(0)`）。</summary>
        public int KeywordId { get { return _keywordId; } }

        /// <summary>挂上原版 `keyword` 字段（`cards_engine.json` 还没有这一列；真值 = `cards_truth.json.keyword`）。</summary>
        public void AttachKeywordId(int keywordId) { _keywordId = keywordId; }

        /// <summary>
        /// 原版 `RawCardScript.IsKeyword(Keyword)` —— `RawCardScript__IsKeyword.c:5`：`*(int*)(raw+0x98) == param`。
        ///
        /// <para>🔴 **别拿 <see cref="Subtype"/> 顶它**：`Subtype` 是卡面那行橙字（PnP 判据），原版这里读的是
        /// SO 的 `keyword` 字段，两者在 **4 张**上不一致（`BL1` · `EC55` · `EC56` · `EC57`，逐张出处见类尾【二】）。
        /// 全池 `keyword != 0` 的 589 张里 585 张一致。</para>
        ///
        /// <para><paramref name="why"/>：`null` = 判得出；非空 = 没喂 `keyword` ⇒ 返回 `null`（**判不了**）。</para>
        /// </summary>
        public bool? IsKeyword(int keyword, out string why)
        {
            why = null;
            if (_keywordId < 0)
            {
                why = "`keyword`（原版 `RawCardScript +0x98`）**没挂到 CardDef 上** ⇒ `IsKeyword` 判不了";
                return null;
            }
            return _keywordId == keyword;
        }

        /// <summary>
        /// 原版 `GameStaticData.IsWarlordEquivalent(RawCardScript)` = **`cardType`（`rawCard +0x94`）== 10**。
        ///
        /// <para>**判据（🥇 `decomp_full/`，逐句）**：
        /// · 真体 = `decomp_full/GameStaticData__IsWarlordEquivalent.c:1-11`（11 行全文）：
        ///   `return *(int *)(param_1 + 0x94) == 10;`；
        /// · 调用方 `CardScript.IsWarlordEquivalent()` = `decomp_full/CardScript__IsWarlordEquivalent.c`
        ///   —— 一句转调、**不判空**（`param_1` 为 0 时走 `FUN_1803f47a0` 抛出），实参是 `*(card + 0x28)`
        ///   （= 卡 SO）；同一格 `rawCard +0x94` 就是 `EntityScript.get_cardType`
        ///   （`decomp_full/EntityScript__get_cardType.c:18-21`）⇒ **是 `cardType`，不是 cardState**。</para>
        ///
        /// <para>**我们这一侧** = <see cref="Type"/> 是字符串 `"hero"`，由 `CardDatabase` 从**同一个**
        /// `cardType` 映射而来（`10 → "hero"`）⇒ 判据同源，只换了表示。</para>
        ///
        /// <para>**数据侧等价已逐张核**（`cards_truth.json` 1,351 张现扫）：`cardType == 10` 的 **66 张**里
        /// **56 张在池内、56/56** 的 `cards_engine.type == "hero"`；另 10 张是池外 GUID 卡（非可玩）。
        /// 反方向也查了：池内 `type == "hero"` 恰好 **56** 张
        /// （`Counter({unit:586, tactic:446, hero:56, defence:39, enchantment:1})`）⇒ **双向同集合**。</para>
        ///
        /// <para>⚠️ **别拿 <see cref="IsUnit"/> 顶替**：那一格是 `unit ∨ hero`（两档、语义更宽），
        /// 本属性只认督军那一档 —— 「能不能当单位上场」与「是不是督军卡」是两件事。</para>
        /// </summary>
        public bool IsWarlordEquivalent { get { return Type == "hero"; } }

        // ================================================================================================
        //  🆕 2026-10-27（批次 9 · 执行代理 `E7ENG` · 账 532 的 1a）—— **追加在类尾**
        //  （⛔ 别插到中间的成员之间：`账/*.tsv` 按 `文件:行号` 引，插一行就漂；
        //   同 `AttachKeywordId` / `AttachCardTraits` 那两条「构造后挂载」的口径 —— 见类尾【一】）
        // ================================================================================================

        string _enchantTrait;

        /// <summary>
        /// 🆕 **原版 `CardEffect.trait`（`+0x3C`）的数据来源** —— 这张卡**附带魔效果**
        /// （`buffEffect{buffType ∈ {12 enchantment, 15 singleUse, 16 choice}}`）自带的
        /// `DefinedTrait` **关键词名**（今天只有 `"pray"` / `"vulnerable"`）。
        ///
        /// <para>🔴 **不是附魔卡自己的 trait**：`Pray Enchantment` 模板 `cardTraits = []`，
        /// 而 `trait 1185` 写在**挂它的那张卡**（23 张 SOR 卡）的 buff 上 ⇒ 本列落在**载体卡**身上，
        /// `Enchantments.Attach` 先读载体卡、再退附魔卡（判据 →
        /// `判据/T4_532与PremiumCampaign_判据.md` §1a；生成器 → `工具/gen_cards_engine.py` 的
        /// `enchant_trait_of`，数字→名字只认 `DefinedTrait.cs`）。</para>
        ///
        /// <para>三态（本仓既有契约）：`null` = **未知**（卡表 &lt; v33 整列没落 / 这张卡不在真值快照里）·
        /// `""` = **明确没有** · 其它 = 关键词名。⛔ 别把前两者混成一档。</para>
        ///
        /// <para>消费链：`Enchantments.Attach` → `ActiveCardEffect.Trait`
        /// → `EvtKind.EnchantmentRemoved`（`CardId` 放 trait 名、`Amount` 放 buffType）
        /// → 表现层 `BattleDriver.RemoveDestroyableAnims`（原版 `BattleManager__RemoveDestroyableAnims`）。</para>
        /// </summary>
        public string EnchantTrait { get { return _enchantTrait; } }

        /// <summary>构造后挂载（`cards_engine.json` 的 `enchantTrait` 列，v33 起）。
        /// `null` = 没喂（= 未知）—— ⛔ 别在这里把 `null` 补成 `""`（那是「明确没有」）。</summary>
        public void AttachEnchantTrait(string enchantTrait) { _enchantTrait = enchantTrait; }

        // ================================================================================================
        //  🆕 2026-10-27（批次 9 · 执行代理 `E7ENG` · 第三批：`OnTrapDrawn(250)` 的两格数据位之一）
        //  —— **追加在类尾**（同 `AttachKeywordId` / `AttachEnchantTrait` 那条「构造后挂载」的口径）
        // ================================================================================================

        /// <summary>`CardTypeOptions`（`d:/2/Warpforge_code/Scripts/Assembly-CSharp/CardTypeOptions.cs` 现读）：
        /// **`Minion = 0` · `Hero = 10` · `Tactic = 20` · `Whispers = 40`**。
        /// ⚠️ **它和我们卡表的 `Type` 字符串不是一回事**：`Type` 是 `unit/tactic/hero/defence/enchantment`
        /// 那套**我们自己的**映射（`Pray Enchantment` 真值 `cardType = 20` 而我们的 `type = "enchantment"`
        /// ⇒ 反推会错）⇒ 判 cardType 只认本格。</summary>
        public const int CardTypeMinion = 0;
        /// <inheritdoc cref="CardTypeMinion"/>
        public const int CardTypeHero = 10;
        /// <inheritdoc cref="CardTypeMinion"/>
        public const int CardTypeTactic = 20;
        /// <inheritdoc cref="CardTypeMinion"/>
        public const int CardTypeWhispers = 40;

        /// <summary>`SpellType.Trap = 70`（`SpellType.cs` 现读）。</summary>
        public const int SpellTypeTrap = 70;

        int _cardType = GateUnknown;

        /// <summary>🆕 原版 `RawCardScript.cardType`（`int @+0x94`，`CardTypeOptions`）。
        /// `-1` = **未知**（卡表 &lt; v34 整列没落 / 这张卡不在真值快照里）—— ⛔ 别当成 `Minion(0)`。
        /// 今天唯一的消费者 = <see cref="IsTrapCard"/>（原版 `EntityScript__get_isTrapCard.c` 读的正是这一格）。</summary>
        public int CardType { get { return _cardType; } }

        /// <summary>构造后挂载（`cards_engine.json` 的 `cardType` 列，v34 起）。
        /// `-1` = 没喂（= 未知）—— ⛔ 别在这里补 0。</summary>
        public void AttachCardType(int cardType) { _cardType = cardType; }

        /// <summary>
        /// 🆕 **原版 `EntityScript.get_isTrapCard()`**（`decomp_full/EntityScript__get_isTrapCard.c`，全文 11 行亲读）：
        /// ```csharp
        /// RawCardScript raw = self.rawCard(+0x28);
        /// return raw.cardType(+0x94) == 0x14 /*20 = Tactic*/ && raw.spellType(+0x90) == 0x46 /*70 = Trap*/;
        /// ```
        /// ⇒ **`isTrapCard` = 战术卡里 `spellType == Trap(70)` 的那些**（⚠️ `cardType 20` 是 `Tactic`，
        /// **不是** Whispers(40)：`gen_cards_engine.py:3954` 自己写着「`cardType 20` 不是附魔专用型，
        /// 全表 680 张都是 20」）。
        ///
        /// <para>返回值三态（本仓既有口径）：`true` = 是陷阱卡 · `false` = **判得出不是** ·
        /// `null` = **判不了**（`why` 给出为什么 —— `cardType` 或 `spellType` 未知）。</para>
        ///
        /// <para>⚠️ **原版那一格是纯函数**（每次现算，不缓存）：本方法也是现算，⛔ 别在别处再存一份
        /// （两处写同一条规则 = 迟早不一致）。</para>
        /// <para>⚠️ **原版靠 `rawCard == null` 会 NRE**（`FUN_1803f47a0`）⇒ 我们不复制崩溃语义。</para>
        /// <para>📌 **今天全池 0 张命中**（`cards_raw.json` 1,351 张 `spellType == 70` = **0 张**）⇒ 这是**休眠机制**；
        /// 但它不是「原版没有」（原版有活调用点 `BroadcastCardDrawn` → `CardScript.CardDrawn:23`）
        /// ⇒ 按铁律 11 要做，只是排在陷阱机制出现之后。</para>
        /// </summary>
        public bool? IsTrapCard(out string why)
        {
            why = null;
            if (_cardType < 0)
            {
                why = "`cardType`（原版 `RawCardScript +0x94`）**没挂到 CardDef 上**（卡表 < v34 / 这张卡不在真值快照里）"
                    + " ⇒ `isTrapCard` **判不了**";
                return null;
            }
            if (SpellType < 0)
            {
                why = "`spellType` 未知（卡表 < v19 / 真值里没这张卡）⇒ `isTrapCard` **判不了**";
                return null;
            }
            return _cardType == CardTypeTactic && SpellType == SpellTypeTrap;
        }

        // ==========================================================================================
        //  异画副本（Alternate Art）—— **卡表那一列的唯一读侧**（账 `HUD:92` / `HUD:93`）
        // ==========================================================================================
        //  判据链（逐条现读，⛔ 别按我们的 `#` 口径反推原版）：
        //    · 原版 `RawCardScript.alternateArts : AlternateArtCard[]`（**+0x80**）是 **PPtr 数组**
        //      （`d:/2/tools/il2cpp_out/dump.cs:23244-23310`）；每一条指向一个 `AlternateArtCard`，
        //      那个对象才有 `uniqueId = "#HB_<原卡 id>"`。落到我们卡表那一列的过程见
        //      `工具/gen_cards_engine.py` 的 `alt_ids_of`（7 条真值 = `数据/索引/altart_index.json`）。
        //    · 那 7 条现读 = `#HB_AM2` / `#HB_BL34` / `#HB_DA1` / `#HB_SAU35` / `#HB_GOF28` /
        //      `#HB_SW1` / `#HB_UM76`，宿主卡 **7 张全是督军**（`type == hero`）
        //      ⇒ 今天它们只可能住在 `PlayerDeck.WarlordId`，不会出现在 `CardIds` 里。
        //    · 卡表 `cards_engine.json.alternateArts` 现读 **1128 行全有这一列**、其中 **7 行非空**。
        //      生成器契约（`gen_cards_engine.py:1193`）：**`[]` = 这张卡没有异画 · `null` = 整列缺席**。
        //
        //  【本格是干什么用的】把「任意 `#HB_<合法 id>` 都被接受」**收紧成「必须在卡表里」**的
        //    **唯一判据**（<see cref="HasAlternateArt"/>）。卡组条目那个 `#` 前缀口径
        //    （🔶 自己设计 · 调度台 2026-10-27 裁定）只写在 `RuleEngine/Core/DeckRules.cs` 的
        //    `PlayerDeck` 类尾那段注里，⛔ 别在这里重述、也别在这里解析卡组条目。
        //
        //  ⚠️ **三态**（本仓既有口径，与 `UseOverDraw` / `Initiative` 那几列同一套）：
        //    表里**列了**它 ⇒ 有；表里**明确没有**（`AlternateArtsKnown == true` 且没列）⇒ 没有；
        //    表里**没有这一列**（旧表 / 夹具直接 `new CardDef(...)`）⇒ **判不了**
        //    ⇒ 调用方**判不了就不许静默变严**（按「接受」处置，⛔ 别把「缺列」读成「没有异画」）。
        //  🔴 与构造函数那 40 处账落点有关：所以本格走「构造后挂载」（`AttachAlternateArts`），
        //    **不新增构造参数** —— 先例 = `AttachCardTraits` / `AttachKeywordId` /
        //    `AttachEnchantTrait` / `AttachCardType`（`CardDatabase.Parse` 里那段 v31 注）。

        /// <summary>这张卡在原版卡表里登记的异画副本 id（形如 `#HB_SW1`；空表 = 没有 / 未知）。
        /// <para>🔴 **由 <see cref="CardDatabase.Parse"/> 建完卡之后置上**（同构造后挂载那一族）；
        /// 夹具直接 `new CardDef(...)` 时是 `null` ⇒ 那是「**判不了**」，见 <see cref="AlternateArtsKnown"/>。</para></summary>
        public IReadOnlyList<string> AlternateArts { get; private set; }

        /// <summary>`cards_engine.json` 那一行**到底有没有 `alternateArts` 键**
        /// （`false` = 整列缺席 = 旧表 ⇒ **判不了**；`true` + 空表 = **明确没有异画**）。
        /// ⚠️ 生成器契约见上面那段注，⛔ 别把两者混成一档。</summary>
        public bool AlternateArtsKnown { get; private set; }

        /// <summary>构造后挂载那一族的口（`CardDatabase.Parse` 调；⛔ 别在别处调）。
        /// <para><paramref name="ids"/> == `null` ⇒ 「这一列缺席」(= 判不了)；非 null（含空数组）⇒
        /// 「表里**说了**」—— 见 <see cref="AlternateArtsKnown"/>。</para></summary>
        public void AttachAlternateArts(IEnumerable<string> ids)
        {
            AlternateArtsKnown = ids != null;
            var buf = new List<string>();
            if (ids != null)
                foreach (var s in ids) if (!string.IsNullOrEmpty(s)) buf.Add(s);
            AlternateArts = buf;
        }

        /// <summary>「**这张卡有没有这一份异画**」—— 收紧后的唯一判据（「必须在卡表里」）。
        /// <para><paramref name="altEntryId"/> 收两种写法：`#HB_SW1`（我们的卡组条目）与
        /// `HB_SW1`（原版分享串里的克隆 id，判据 = `AlternateArtCard.GetIdForClonedCard()` =
        /// `uniqueId.Replace("#","")`）。比较前**只去掉一个前导 `#`**，其余按序号逐字比。</para>
        /// <para>⚠️ 这是「**整条克隆 id**」的比较，与 `PlayerDeck.AltArtBaseIdOf`（取最后一个 `_` 之后
        /// ⇒ 原卡 id）**不是同一个变换** ⇒ ⛔ 别以为这里又造了一套「剥前缀」。</para>
        /// <para>🔴 `AlternateArtsKnown == false`（旧表 / 夹具）⇒ **恒 `false`** —— 那个 `false` 的语义是
        /// 「表里没写」，**不是**「这张卡没有异画」。要看「判不了」请先读 <see cref="AlternateArtsKnown"/>，
        /// 两格合用的标准写法 = `c.AlternateArtsKnown &amp;&amp; !c.HasAlternateArt(id)`（= 收紧口径下「不合法」）。</para></summary>
        public bool HasAlternateArt(string altEntryId)
        {
            if (string.IsNullOrEmpty(altEntryId) || AlternateArts == null) return false;
            string want = altEntryId[0] == '#' ? altEntryId.Substring(1) : altEntryId;
            for (int i = 0; i < AlternateArts.Count; i++)
            {
                string s = AlternateArts[i];
                if (string.IsNullOrEmpty(s)) continue;
                string have = s[0] == '#' ? s.Substring(1) : s;
                if (string.CompareOrdinal(have, want) == 0) return true;
            }
            return false;
        }

        // ==================================================================
        //  🆕 2026-10-27（执行代理 `A4` · 第八十七会话）：**选目标提示的文案引用 id**
        // ==================================================================
        //  判据 = 原版 `RawCardScript.targetingTextReferenceId`（`EntityScript`/卡 SO 上的那个字段），
        //  消费点 = `RawCardScript.GetLocalizedTargetted()`（`RawCardScript.cs:2450-2451`，逐字）：
        //    `"Card_Targeted/" + (targetingTextReferenceId 非空 ? 它 : uniqueId)`。
        //  数据 = `cards_engine.json` 的 `targetingTextReferenceId` 列（**v35 起**；现读 1,129 张全有该键，
        //    其中 **51 张非空** —— 池内「单位卡 ∧ targeted」50 张）；生成器 → `工具/gen_cards_engine.py`。
        //  🔴 **属性 + 构造后挂载**（同 `AttachAlternateArts` 那一族）：⛔ 不新增构造参数 ——
        //    构造函数那 40 处是账的落点，加一格会让它们整体漂移。
        //  ⚠️ 三态：`null` = **表里没有这一列 / 夹具直建**（判不了）；`""` = 表里**明确写了空**
        //    （⇒ 原版回退到 `uniqueId` 那一支）。消费端两者同样落到「回退」，但**别把它当成同一个事实**。

        /// <summary>原版 `RawCardScript.targetingTextReferenceId` —— 选目标提示词条的引用 id
        /// （`null` = 判不了 / `""` = 没有 ref、回退 `uniqueId`）。
        /// <para>由 <see cref="CardDatabase.Parse"/> 建完卡之后挂上（<see cref="AttachTargetingTextReference"/>）。</para></summary>
        public string TargetingTextReferenceId { get; private set; }

        /// <summary>构造后挂载口（**只许 `CardDatabase.Parse` 调**；夹具直建时保持 `null` = 判不了）。
        /// <para>⛔ **不要在这里把 `null` 归一成空串** —— 三态要分开（见上面那段注）。</para></summary>
        public void AttachTargetingTextReference(string refId)
        {
            TargetingTextReferenceId = refId;
        }


        // ==================================================================
        //  🆕 2026-10-27（执行代理 `A8` · 第八十七会话 · `调度台日志.md` §12·94）：**卡面正文的文案引用 id**
        // ==================================================================
        //  判据 = 原版 `RawCardScript.cardDescriptionTextReferenceId`（卡 SO 上的那个字段）：
        //    `RawCardScript.GetLocalizedCardDesc()` —— `cpp2il/out_cpp2il_dev_ilspy/RawCardScript.cs:2334-2349`
        //    （逐句；`.c` = `decomp_full/RawCardScript__GetLocalizedCardDesc.c`）：
        //      ref 非空 ⇒ 键 = `"Card_Description/" + ref`
        //      ref 为空 ⇒ 键 = `"Card_Description/" + uniqueId`（= 我们这颗 `Id`）
        //    ⛔ **没有**「ref 缺键 ⇒ 退回自己 id」这一支（§12·94 明令）。
        //  ⚠️ 原版还有一支「ref 含 `((" ⇒ 正文就是 ref 本身、不走本地化键」—— **我们没实现**：
        //    现池 15 张 ref 全是 `ASH48_new` 这种形状、0 例含 `(("`（`A8` 报告 §④）。
        //  数据 = `cards_engine.json` 的 `cardDescriptionTextReferenceId` 列（**v35 起**；现读 1,129 张
        //    全有该键、**15 张非空**）；生成器 → `工具/gen_cards_engine.py`。
        //  消费点 = `BattleDriver.FaceTextFull` 的 4 处取键 → `BattleDriver.OfficialDescKey(id, ref)`。
        //  🔴 **属性 + 构造后挂载**（同 `AttachTargetingTextReference` 那一族）：⛔ 不新增构造参数 ——
        //    构造函数那 40 处是账的落点，加一格会让它们整体漂移。
        //  ⚠️ 三态：`null` = 表里没有这一列 / 夹具直建（判不了）；`""` = 表里**明确写了空**
        //    （⇒ 原版回退 `uniqueId` 那一支）。消费端两者同样落到「回退」，但别把它们当成同一个事实。

        /// <summary>原版 `RawCardScript.cardDescriptionTextReferenceId` —— 卡面正文的文案引用 id
        /// （`null` = 判不了 / `""` = 没有 ref、回退 `Id`）。
        /// <para>由 <see cref="CardDatabase.Parse"/> 建完卡之后挂上（<see cref="AttachCardDescriptionTextReference"/>）。</para></summary>
        public string CardDescriptionTextReferenceId { get; private set; }

        /// <summary>构造后挂载口（**只许 `CardDatabase.Parse` 调**；夹具直建时保持 `null` = 判不了）。
        /// <para>⛔ **不要在这里把 `null` 归一成空串** —— 三态要分开（见上面那段注）。</para></summary>
        public void AttachCardDescriptionTextReference(string refId)
        {
            CardDescriptionTextReferenceId = refId;
        }

        // ==================================================================
        //  🆕 v36（2026-10-28 · 执行代理 `A1c`）：**逐行 `damageCriteria`**
        // ==================================================================
        //  判据 → `资料/完全复刻/判据/B88_R1_90档_逐卡施工单.md` §二·3 / §三·4。
        //  用途只有一件：`valueOptions == 90 (RandomizedOnResolution)` 且 `damageType ∈ {5,10,12}`
        //  ⇒ **逐目标掷**（原版掷点 = `CardScript__GetAdjustedDamage.c:23-30`，由
        //  `BattleManager._ResolveMultiDamage_d__456__MoveNext.c:136` 在**逐目标循环**里调）。
        //  ⚠️ 本类只**存**；判定只在 `RuleCore.StampRollPerTarget`（唯一判据，⛔ 别在别处再写一份）。

        /// <summary>一行 `abilityLogic[].damageCriteria`（原版 `DamageCriteria`）。
        /// 四格 `-1` = 缺键/坏值 —— ⛔ 不是 `0`（`0` 是合法取值：`valueOptions = Normal` /
        /// `damageType = Normal` / `minDamage = 0`）。</summary>
        public sealed class AbilityDamageSpec
        {
            /// <summary>`cardAbilities` 下标。</summary>
            public int Ab = -1;
            /// <summary>`abilityLogic` 下标。</summary>
            public int Lg = -1;
            /// <summary>原版 `damageCriteria.minDamage`。</summary>
            public int Min = -1;
            /// <summary>原版 `damageCriteria.maxDamage`。</summary>
            public int Max = -1;
            /// <summary>原版 `damageCriteria.valueOptions`（`0` 固定 / `80` `min+max×mult` / `90` 区间逐目标）。</summary>
            public int ValueOptions = -1;
            /// <summary>原版 `damageCriteria.damageType`（`5` / `10` / `12` = 随机三档，见 `GetAdjustedDamage.c:26` 的 `0x1420` 掩码）。</summary>
            public int Type = -1;
        }

        AbilityDamageSpec[] _abilityDamage;

        /// <summary>`abilityDamage` 列**来自 v36 卡表**的正面信号。`false` ⇒ 整列未知（旧表 / 手写夹具）
        /// ⇒ 消费端一律**不**逐目标掷（= 与加这一列之前逐字相同）。</summary>
        public bool HasAbilityDamage { get { return _abilityDamage != null; } }

        /// <summary>由 `CardDatabase.Parse` 在**构造之后**挂载（与 `AttachCardTraits` 同族；
        /// 理由 = `CardDef` 构造函数那 40 处账落点，⛔ 不往它上面加形参）。
        /// `null` = 旧表（未知）⇒ 整列判不了。</summary>
        public void AttachAbilityDamage(AbilityDamageSpec[] rows)
        {
            _abilityDamage = rows;      // 🔴 2026-10-28（`B89_E6b` 就地订正，铁律 5）：原来是 `rows ?? new AbilityDamageSpec[0]` —— 那会把「整列未知（旧表 / 手写夹具）」折成「**明确没有行**」⇒ `HasAbilityDamage` **恒真**，与上面那句 doc 正好相反。现在 `null` 保留（= 未知），`[]` 才是「明确没有行」。⛔ 别改回去；断言见 `Editor/EnchantmentTemplateCheck.cs` §A。
        }

        /// <summary>第 <paramref name="ability"/> 条 ability 第 <paramref name="logic"/> 行的
        /// `damageCriteria`。`null` = 没有这一行 / 旧表 / 坏格 —— 消费端**不掷**（= 保持旧口径）。
        /// ⚠️ 只有 `op.AbilityIndex/LogicIndex >= 0` 的 op 才查得到（见 `EffectOp.AbilityMap`）。</summary>
        public AbilityDamageSpec AbilityDamageAt(int ability, int logic)
        {
            if (_abilityDamage == null || ability < 0 || logic < 0) return null;
            for (int i = 0; i < _abilityDamage.Length; i++)
            {
                var s = _abilityDamage[i];
                if (s != null && s.Ab == ability && s.Lg == logic) return s;
            }
            return null;
        } public bool SoleAbilityDamageIs80() { if (_abilityDamage == null || _abilityDamage.Length != 1) return false; var only = _abilityDamage[0]; return only != null && only.ValueOptions == 80; }   // 🔴🆕 2026-10-31（执行代理 `B108_A1` · N08 第一步）：op **未归位**（`AbilityIndex < 0`）时 80 档的唯一可用判据 —— 「全卡恰好一行 `abilityDamage` 且它是 80」才算，与 `RuleCore.FindSoleMultiplierRow` **同一纪律**（多于一行就分不清哪行属这条 op ⇒ 不猜）；判据 → `判据/B108_N08_valueOptions80.md` §四·1。⚠️ 零行数变化：本文件 `:6880` 起有 11 处账落点在其下游，插行会让它们整体漂移（铁律 18·b）⇒ 与 `AbilityDamageAt` 的收尾括号合在一行。

        /// <summary>🆕 2026-10-28（B88 · `A1d`）：把**主动能力**那一行的 `damageCriteria` 的
        /// 「逐目标掷」位标到 op 上（与 `RuleCore.StampRollPerTarget` **同一条判据**：
        /// `valueOptions == 90 ∧ damageType ∈ {5,10,12}`；那边管 `cardAbilities` 的 `abilityDamage` 列，
        /// 这边管 `activeAbilityLogic[].dmg`，因为两支的 `(ab, lg)` 是**两套下标空间**）。
        ///
        /// <para>⚠️ **只在「1 个能力对象 ∧ 1 行 logic」时标** —— 多行时「哪一行对应哪条 op」判不出，
        /// ⛔ 不猜（与 `AttachByAbilityKind` 的 `gap:kind-ambiguous` 同一条纪律）。
        /// 来源 / 闸门 → `判据/B88_R1_90档_逐卡施工单.md` §一·a（多目标 16 行里 3 行在 activeAbility）。</para></summary>
        void StampActiveRollPerTarget(List<ActiveAbilityLogicSpec> grp, IReadOnlyList<EffectOp> ops)
        {
            if (grp == null || grp.Count != 1 || grp[0] == null) return;
            var spec = grp[0];
            if (spec.LogicCount != 1 || ops == null || ops.Count == 0) return;
            var dmgRows = spec.Damage;
            if (dmgRows == null || dmgRows.Length == 0) return;
            var d = dmgRows[0];
            if (d == null || d.IsUnknown) return;
            if (d.ValueOptions != 90) return;
            if (d.Type != 5 && d.Type != 10 && d.Type != 12) return;
            // 只标**伤害** op —— 同一段正文里可能还挂着 `give` / `draw` 之类的 op。
            foreach (var op in ops)
                if (op != null && op.Verb == "deal") op.RollPerTarget = true;
        }

    }

    /// <summary>
    /// 卡面关键词串 → 规范化字典。
    ///
    /// 卡面写法很脏（实测 146 种不同串），元素格式是
    /// `"Waystone"` / `"Shuriken 1"` / `"Rally: 效果文字"` / `"Can't Attack"` / `"Armour 2."`。
    /// 规则（**我们这套实现的来源** = 我们上一版 Godot 复刻的 `rule_core._parse_keywords`；
    /// ⚠️ 2026-10-18 更正：原来写「**照抄** `rule_core._parse_keywords`，**别改**」—— 只对了后半句。
    /// 那份 `.gd` 是**我们自己的复刻、不是原版**，所以这是**旁证**、**不是判据**（见文件头）；
    /// 但**仍然别改** —— 它是卡面关键词解析的入口，改动会静默改变全卡池的解析结果）：
    ///   1. 先按 `:` 切，只取前半段（后半段是效果文本，不是关键词）
    ///   2. 小写后按**前缀**匹配表 → 规范化名（多词变体在表里必须排在前面）
    ///   3. 值 = **整串里第一个数字**；没有数字就是 1（「存在即真」）
    /// </summary>
    public static class KeywordTable
    {
        /// <summary>🔴 **认不出、被丢掉的关键词原文**（去重）。
        ///
        /// 为什么要留这个：`CardDef` 构造时对每个关键词调 <see cref="Normalize"/>，
        /// **认不出就 `continue` 扔掉** —— 这是**静默失败**，违反本项目的红线。
        /// 2026-09-15 实测：卡池里有 **19 个词 / 25 张卡**是这么没的
        /// （天赋名 9 · 兵种标签 3 · 阵营名 5 · 数字版残留 2；根因是 `keywords` 列直接抄了数字版
        /// 那张混装了天赋名/阵营/兵种标签的表，见 `资料/PnP卡图_逐张对账_0915.md` §六·五·A·⑥）。
        ///
        /// ⚠️ **不清空、只累加**：它记的是「这一局跑下来见过哪些丢弃」。
        /// `RuleEngineTest.Run` 会把非空的打出来 —— **加卡表之后自检里出现这一行，就是又有词在静默漏掉**。
        /// ⚠️ 规则引擎不认识 `UnityEngine`，所以这里只记不外报，报由调用方做。</summary>
        public static readonly List<string> Dropped = new List<string>();

        /// <summary>记一条认不出的关键词（去重）。见 <see cref="Dropped"/>。</summary>
        public static void NoteDropped(string item)
        {
            if (string.IsNullOrEmpty(item)) return;
            if (!Dropped.Contains(item)) Dropped.Add(item);
        }

        /// <summary>撤掉一条「被丢掉」的记录 —— **有别的层认领了它**才这么干。
        ///
        /// ⚠️ 实测（2026-09-15）：`keywords` 数组在本工程里**同时是两个东西** ——
        /// 既是**关键词表**，也是**天赋名的存放处**（`CardDef.CollectTalent` 的「裸名写法之二」
        /// 直接从这一列读名字，见 `Chosen of the Four` / `Hymn of Battle`）。
        /// 那些名字 `Normalize` 当然认不出，但它们**不是被丢掉的**。
        /// 不撤的话新加的自检断言会把它们当成静默丢弃、误判红。</summary>
        public static void ClearDropped(string item)
        {
            if (!string.IsNullOrEmpty(item)) Dropped.Remove(item);
        }

        /// <summary>规范化名。哪些算「已实现」见 <see cref="Implemented"/>。</summary>
        public const string Vanguard = "vanguard";

        /// <summary>
        /// 🆕 **2026-10-24（引擎线 `N1` · `AttackGiantKiller` 的 trait 建模）**：
        /// **巨人杀手** —— 原版 `DefinedTrait.giantKiller = **340**`（反编译里写作 `0x154`）。
        ///
        /// <para>**语义（判据 = 第一权威，逐支现读）**：
        /// `BattleManager__IsValidAttackTarget.c:182-190` +
        /// `CardScript__IsDefender.c` —— 带这个词的**攻击者只能打「督军」或「前线单位」**
        /// （`IsDefender` = 在场 ∧ 非隐身 ∧ `HasVanguardTrait` = 非隐身 ∧ 带 `vanguard`）。
        /// 官方本地化把这条规则印成一句人话：
        /// `Battle/Tips/AttackGiantKiller` = `You must attack the Warlord or a Front Line unit` /
        /// **`你必须攻击战将或前线单位`**（`数据/游戏数据/官方本地化_en+zh-CN.json`；
        /// 我们 `CardPresentation/Core/Loc.cs` 同键同值）。</para>
        ///
        /// <para>**落点只有一个**：<see cref="RuleCore.IsValidTarget"/>（
        /// 拒码 = `RuleCodes.ErrAttackGiantKiller`，排在 Flying 那一段之后、召唤病之前 ——
        /// 与原版 `:182` 相对 `:177-181` 的位置逐字对齐）。</para>
        ///
        /// <para>⚠️ **为什么现在才建它**：trait 名与文案早就有了，缺的是**引擎建模**；
        ///   `RuleCodes` 里原来把这一支列在「没建码的三支」里（判据已闭合、成因没建模）。
        /// ⚠️ **池内 0 张卡带它**（`cards_engine.json` 1127 张现扫 `giantkiller` / `giant killer`
        ///   各 0 命中；`cards_raw.json` 1,351 张的 `CardTraits` 也 0 张）
        ///   ⇒ **零行为变化**，补的是「将来写得出」这一层（铁律 11）。</para>
        /// </summary>
        public const string GiantKiller = "giantkiller";

        /// <summary>
        /// **隐身**。三条机制，**判据都在 `RuleCore`，别在别处另写一份**：
        ///   ① **不可被攻击**（攻击校验里直接拒 `ErrAttackBlockStealth` —— 🆕 2026-10-23 `B-31` 拆码，
        ///      此前是笼统的 `ErrTarget`；给单位选目标的主动技能走另一条路、仍拒 `ErrTarget`）；
        ///   ② **自己发起攻击时「揭示」** —— 摘掉这个词，并广播 `LosesStealth`
        ///      （卡面写 `When a friendly unit loses Stealth, …` 的那几张靠它）；
        ///   ③ **回合开始到期** —— 摘掉 + 同一跳广播（判据 = 原版 `CardScript__OnTurnStart.c:110-118`，
        ///      位置紧接在开舱之后；⛔ 别把它挪出那一圈循环）。
        /// ⚠️ 判「场上某个单位现在还有没有隐身」要用 `UnitState.Has`（运行时那份，会随 ②③ 变），
        /// 不是本类的 `Has`（那是**卡面印的**静态事实）。
        /// </summary>
        public const string Stealth = "stealth";

        /// <summary>
        /// **召唤裂隙**（原版 `DefinedTrait.summonRift = 730` ——
        /// `d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:73`；反编译里写作 `0x2da`）。
        ///
        /// <para>**语义（第一权威逐句读过）**：带这个词的单位**不可被交互** ——
        ///   · **主动能力**：`BattleManager__IsValidActiveAbilityTarget.c:55-56` 是**裸闸**
        ///     （`HasCurrentTrait(候选, 0x2da) ⇒ return 0`；**不分侧** ⇒ 连自己人也不能点它）；
        ///   · **攻击**：`BattleManager__IsValidAttackTarget.c:210-213` 是同一形状的裸闸。
        ///   ⇒ 我们的落点 = `RuleCore.CanUseAbilityTarget` 的 ②
        ///     （⛔ 别「对偶地」写成「只在异侧挡」—— 那是 `stealth` / `ward` 的口径，不是它的）。</para>
        ///
        /// <para>⚠️ **全池今天 0 张卡带它**（2026-10-25 现扫：`cards_engine.json` v28 的
        /// `keywords`/`desc`/`descZh` 与 `cards_raw.json` 1,351 张的 `cardTraits` 全 0 命中）
        /// ⇒ **零行为变化**；补的是「原版有、我们缺」这一层（铁律 11）。
        /// ⚠️ `Prefixes` 必须登记（见那一节 `E7` 那段注释）：不登记会被**静默丢弃**。</para>
        /// </summary>
        public const string SummonRift = "summonrift";

        /// <summary>
        /// **飞行**。机制**只有一条**：**近战打不到它** —— `RuleCore` 的攻击校验里
        /// 「目标带 `flying` 且攻击者不带 `flying`」⇒ 拒（`ErrAttackBlockFlying`；
        /// 🆕 2026-10-23 `B-31` 拆码，此前是笼统的 `ErrTarget`）。
        /// ⚠️ 反向**不**成立（飞行单位可以近战打地面），这是原版的方向，别「对偶地」补一条。
        /// </summary>
        public const string Flying = "flying";

        /// <summary>
        /// **护甲**（卡面右起第二个银盾 —— ⚠️ 银盾画的是它，**不是生命**）。
        ///
        /// 值 = **按点数减伤**（`RuleCore.DamageAfterReduction` 那一族读它）。
        /// ⚠️ 它有一份**镜像字段** `UnitState.Armor`，只在三个关键词改动点同步
        /// （`UnitState.SyncKeywordState` 加值 / `UnitState.RemoveAll` 清零 / 光环收回时减值）——
        /// **别在别处直接改 `Armor`**（「同一条判据两处写」正是当年 `HasShield` 脱节的成因）。
        /// 数据侧的坑见 <see cref="RangedAttack"/>：JSON 里的 `armor` 字段**是远程攻击**，不是它。
        ///
        /// 🔴 **2026-10-15（接线批）—— 值的【来源】有两条腿，判据只此一处**：
        ///   `CardDef` 构造函数里「**卡池 v9 的 `armour` 列优先、`keywords` 字符串旧口径兜底**」那一段
        ///   （现读全池 1127 张：**80 张取列 · 1 张取旧口径**（`DA66`，列的缺陷，已立账）·
        ///   两套口径**值不等的 0 张**）。⛔ 别在别处再写第二份「护甲从哪来」。
        /// </summary>
        public const string Armour = "armour";

        /// <summary>
        /// **护盾**（挡下**一次**伤害）。
        ///
        /// 消费方式 = **摘关键词**（`RuleCore` 结算伤害时 `RemoveAll(Shield)`），不是写布尔字段。
        /// 🔴 **`UnitState.HasShield` 是从本关键词派生的只读属性** —— 全仓禁止再写第二份同步
        /// （2026-10-09 `A1106` 修的就是「字段与关键词脱节」：盾用掉了关键词还在，
        /// AI 仍把它当带盾）。**改这里之前先读 `UnitState.HasShield` 的注释。**
        /// </summary>
        public const string Shield = "shield";
        /// <summary>
        /// **闪避**（`Dodge`）—— 原版 `DefinedTrait.dodge = 240`
        /// （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:23`；反编译里写作 `0xf0`）。
        ///
        /// 🆕 2026-10-08（`A1077`）：**这个词原来在我们引擎里整条都没有** ——
        ///   ① `Prefixes` 里没有 ⇒ `Normalize` 返回 null ⇒ `Parse`/构造函数**双双丢弃**
        ///      ⇒ 卡数据写 `Dodge` 会被**静默丢掉**（也正是本工程「不许静默失败」红线）；
        ///   ② 结算侧（`ApplyDamage` → `DamageAfterReduction`）**没有该分支**。
        ///
        /// 🔴 **原版语义（两份反编译逐句读过）**：
        ///   · **挡住一次伤害、并把这条 trait 消耗掉** —— 与 `Shield` **完全同一条分支**：
        ///     挡下判据 `CardScript__GetAdjustedDamage.c:36-48`（`0xf0` 与 `0x50` 并列写进同一个
        ///     `uVar3 = 1`）；消耗判据 `CardScript._ReceiveDamage_d__381__MoveNext.c:320-325`
        ///     （`RemoveBuffedTrait` + `RemoveTrait`），与紧随其后的 `shield` 那一段（`:326-333`）
        ///     **同形**。
        ///   · **致死预览里只跳过第 0 条** ——
        ///     `CardScript__EnoughPendingDamageToDieWithDamageValues.c:115-119`：
        ///     `0xf0`(dodge) 与 `0x50`(shield) 那两个条件**都带 `|| iVar11 != 0`**
        ///     ⇒ 只有第 0 条被跳过；`0x136`(invulnerable) 不在那一组里 ⇒ 任意条目都跳。
        ///     🔴 **「第 0 条」是哪一条 —— 2026-10-09 用户拍板（`A1107`）= `星镖`**
        ///        （照**真实结算**的次序 `[星镖, 主伤害, 标记光]`，原版预览那一套 `[主伤害, …]` 已被裁决弃用）
        ///        ⇒ 详见 `RuleCore.AttackDamageEntries` 的头注释，⛔ 别照原版预览改回去。
        ///     ✅ 预览侧那一半早已落地（2026-10-08 `W8b3`）：`RuleCore.DamageAfterReductionOne`。
        ///     ✅ 结算侧那一半在本次补上：`RuleCore.DamageAfterReduction` + `RuleCore.ApplyDamage`。
        ///
        /// ⚠️ **全池今天 0 张卡带它**（`cards_engine.json` 1126 张逐张扫 `keywords` + 全文扫
        ///    `dodge` 词根，**0 命中**；`数据/游戏数据/trait_textsprites.json` 与
        ///    `数据/本地化/i18n/zh_CN.csv` 也**无词条**）—— 补的是「原版有、我们缺」这一层，
        ///    不是在修一个今天会犯的错。**⛔ 不许因为「没几张卡用」就记成「不做」**。
        /// </summary>
        public const string Dodge = "dodge";
        /// <summary>
        /// **眩晕**（`stun`）—— 原版 `DefinedTrait.stun = 100`
        /// （`d:/2/tools/il2cpp_out/dump.cs:45732`；反编译里写作 `0x64`）。
        ///
        /// 🔴 **2026-10-09（`A1116`）补**：这个常量原来**根本没有** —— `UnitState.SyncKeywordState` /
        ///    `RemoveAll` 里是拿裸字面量 `"stun"` 比对的，而 `EffectResolver.DoStun` 更是
        ///    **只写布尔字段、压根不挂这个关键词**。补上常量 = 「一条规则只有一个名字」那一半。
        /// 语义与判据链见 `UnitState.IsStunned`（**单一份表示**：`stun` 就是一个 trait）
        /// 与 `UnitState.StunnedAtStartOfTurn`（「回合开始时就在这个状态」的闸门，原版 `+0x55`）。
        /// ⚠️ **不进/不出 <see cref="Implemented"/> 的问题不存在** —— 它在那一栏里**早就有**了
        ///    （下面那个 `"stun"` 条目），本常量只是给代码一个名字。
        /// </summary>
        public const string Stun = "stun";
        /// <summary>
        /// **失明**（`blind`）—— 原版 `DefinedTrait.blind = 975`
        /// （`d:/2/tools/il2cpp_out/dump.cs:45816`；反编译里写作 `0x3cf`）。
        ///
        /// 🔴 **2026-10-09（`A1116`）补**：和 <see cref="Stun"/> 同批（原来也只有裸字面量）。
        /// 语义见 `UnitState.IsBlind`（**单一份表示**）与 `UnitState.BlindedAtStartOfTurn`（原版 `+0x56`）。
        /// 施加点 = `EffectResolver.DoBlind`（原版 `CardScript__AddEffect.c:475-487`）；
        /// 读点 = `RuleCore.FieldAttack`（失明期间**远程攻击力视为 0**，原版
        /// `EntityScript__get_CurrentRangeAttack.c:25-27`）。
        /// ⚠️ **它顺带把当前攻击型改成近战**（`+0x120`，原版同一处 `:479-483`）—— 那是**另一维**，
        ///    落在 `UnitState.SyncKeywordState`，见那里的注释。
        /// </summary>
        public const string Blind = "blind";

        // ---- 🆕 2026-10-11（第十三会话 · `A1159` / `A1218②` / `A1168`）：**伤害模型上的
        //      「第二条命」与「毒」那四个关键词** ------------------------------------------
        // 这四个词原来**连 `Prefixes` 都不在** ⇒ `Normalize` 返回 null ⇒ 卡数据 / 卡面正文里
        // 写它们会被 `CardDef` 构造函数**静默丢掉**（`NoteDropped` 那条），正是本工程
        // 「不许静默失败」的红线（与 `noncombatant` / `unstunnable` / `dodge` 当年同形）。
        //
        // 🔴 **为什么是【关键词】而不是 `UnitState` 上的新字段**：原版这四个全是
        //    **`DefinedTrait`**，读法一律走 `EntityScript.GetCurrentTraitValueWithModifiers` ——
        //      · `survivor`  → `EntityScript__get_CurrentSurvivor.c:5`（trait `0x1ae` = 430）
        //      · `bastion`   → `EntityScript__get_CurrentBastion.c:5`（trait `0x352` = 850）
        //      · `poisoned`  → `OnTurnEnd` 直接 `HasCurrentTrait(card, 200)`
        //      · `resistant` → 同上（trait `600`）
        //    我们的 `UnitState.KwValue` 就是那个读法（`_keywords` 一份表示）⇒ 再立一个字段 =
        //    **同一条规则的第二个表示**，那正是 `A1116` 当年把 `stun` / `blind` 从布尔字段
        //    改成派生属性时铲掉的东西（`UnitState.RemoveAll` 的注释点过名）。⛔ 别加字段。

        /// <summary>
        /// **幸存者 X**（`Survivor X`）—— 原版 `DefinedTrait.survivor = 430`
        /// （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:42`；反编译里写作 `0x1ae`）。
        ///
        /// **语义**：**第二条命**。这一击会把它打到 ≤ 0 时，改为「消耗掉 `survivor`、
        /// 把生命设成 `Min(X, 最大生命)`、留在场上」—— 既不进坟场、也不翻面。
        /// 判据 = `CardScript__CheckIfDead.c:111-165`（`CurrentSurvivor >= 1` 那一支：
        /// `:158-165` 打日志 + `CardScript__UseSurvivor`）；消耗口 = `CardScript__UseSurvivor.c:29-42`
        /// （`Min(CurrentSurvivor, CurrentMaxHealthProcessed)` 写回生命，
        /// `RemoveBuffedTrait(0x1ae)` + `RemoveTrait(0x1ae)`，随后 `AddTraitSilently(0x1b8 /*survivorSpent*/)`）。
        ///
        /// **我们这边的落点**：`UnitState.UseSurvivor()`（消耗）·
        /// `RuleCore.CleanupDeaths` 的第一条支路（**只走伤害路** —— ⛔ 见那里的注释）·
        /// `RuleCore.EnoughPendingDamageToDie`（= 原版那道判死闸）·
        /// `RuleCore.WouldKillByEntries`（预览那一半）。
        ///
        /// ⚠️ **全池今天 0 张卡带它**（`RuleEngine/Resources/cards_engine.json` 1126 张逐张扫
        ///    `keywords` + 整条记录文本，`survivor` / `幸存` / `存活者` **0 命中**）——
        ///    补的是「原版有、我们缺」这一层，不是在修一个今天会犯的错。
        ///    ⛔ **不许因为「今天没卡用」就记成「不做」**（铁律 11）。
        ///    ⚠️ 残留不确定性如实标着：原版那条 ability **资产在远端 CCD**、本地读不到
        ///    ⇒ 这是**卡面口径**的结论，不是逐资产核过的。
        /// </summary>
        public const string Survivor = "survivor";

        /// <summary>
        /// **幸存者已消耗**（`survivorSpent`）—— 原版 `DefinedTrait.survivorSpent = 440`
        /// （`DefinedTrait.cs:43`；反编译里写作 `0x1b8`）。
        ///
        /// 原版 `CardScript__UseSurvivor.c:71` 在消耗幸存者之后**悄悄加上它**
        /// （`AddTraitSilently`，`AddTraitSilently(param_1, 0x1b8, …)`）。
        ///
        /// 🔴 **2026-10-11（第十三会话 · `W4` · 铁律 5 就地订正）：本段原来写着
        ///    「它同时也是**触发 id**（`_ResolveAttack…:379` 与 `OnTurnStart.c:266` 各发一次
        ///    `OnTrigger(0x1b8, …)`）」—— 【错】**。那两处的 `0x1b8` 是 **`AbilityTrigger.Landing = 440`**
        ///    （`dump.cs` 的 `AbilityTrigger` 枚举），与 `DefinedTrait.survivorSpent = 440`
        ///    **只是两个不同枚举里数值相同**。实据：
        ///      · `_ResolveAttack…:359-379` = `RemoveDropPod(card, 0)` 之后紧接着
        ///        `HasDefaultTrait(0x302)` 与 `CancelAttack`/`ClearPendingDamage` ⇒ 是「空投舱打开、
        ///        单位**落地**」那条；
        ///      · `OnTurnStart.c:102` `bVar3 = false` → `:108` **只在 `RemoveDropPod(param_1, 0)`
        ///        那一格**置 `true` → `:263-266` `if (bVar3) OnTrigger(0x1b8, …)` ⇒ 同上。
        ///    ⇒ `survivorSpent` **作为触发 id** 的那一半**在原版里根本不存在**：
        ///      `AbilityTrigger.SurvivorSpent = 422 = 0x1a6`，全量反编译里 `grep "0x1a6,"` = **0 命中**。
        ///    ⇒ **本笔不再为它留「触发时机没做」的欠账**（那是照一个假象记的账）。
        ///    ⚠️ 而**真的**那条 survivor 触发是 `UseSurvivor.c:73`
        ///      `OnTrigger(raw, 0x1a4 /* = `AbilityTrigger.Survivor = 420` */, …)`
        ///      （同一文件 `:49` 的 `LogActivatedTrigger(…, 0x1a4)` 可作旁证）——
        ///      由 <see cref="Survivor"/> 那一条落点（`RuleCore.CleanupDeaths`）接线。
        /// ⚠️ **它不进 `Prefixes`**（与上面那三个词不同）：它是**引擎运行时授予**的词，
        ///    **不是卡面词** —— 卡面写 `Survivor Spent` 也会被 `survivor` 那条前缀先吃满，
        ///    登记进前缀表只是多一条永远命中不到的条目。
        /// ⛔ **不进 `Implemented`** —— 它不是卡面词，登记了会让「未实现关键词」那张单多出一条噪声。
        /// </summary>
        public const string SurvivorSpent = "survivorspent";

        /// <summary>
        /// **堡垒 X**（`Bastion X`）—— 原版 `DefinedTrait.bastion = 850`
        /// （`DefinedTrait.cs:83`；反编译里写作 `0x352`）。
        ///
        /// **原版怎么用**（两处，形状**不一样**，别混）：
        ///   · **预览 / 判死**（`CardScript__EnoughPendingDamageToDieWithDamageValues.c:177/222/241/248`）：
        ///     当作**额外血量**与生命相加（`health + CurrentBastion`）。
        ///   · **结算**（`CardScript._ReceiveDamage_d__381__MoveNext.c:62-160`）：堡垒 ≥ 1 时走
        ///     `CardScript__RemoveBastionDamage.c` 那条支路 —— **整份伤害被堡垒吃掉**、
        ///     存量按伤害量扣减（扣到 0 就整个摘掉）。
        ///
        /// 🔴 **2026-10-11（`W4`）：结算那一半做掉了** —— 落点 = `RuleCore.ApplyDamage`
        ///    （dodge / 无敌 / 护盾挡下之后、扣血之前那一段）。形状照
        ///    `CardScript__RemoveBastionDamage.c`：
        ///      · 堡垒 ≥ 1 时**整份伤害进堡垒**、生命**一点不动**（`_ReceiveDamage…:126-156`）；
        ///      · 堡垒的存量按伤害量扣减，**打穿了才把溢出量打到生命**
        ///        （`RemoveBastionDamage` 返回**扣减之后**的 `CurrentBastion`，可为负 =
        ///        溢出量；`:131-153` 就是 `health + 那个负数`）。
        ///    ⚠️ **两条细节的现状**（都在 `ApplyDamage` 那一段的注释里带逐行判据）：
        ///      ① 原版 `:63` 的守卫是 `bastion < 1 \|\| deathType == combatAttacker(10)` ——
        ///        **攻击方挨的那一下反击不吃堡垒**。我们的 `deathType` 是**靠调用点映射**的
        ///        （见 `RuleCore.TryCreditKill` 的注释），本笔只把那**一处**（反击，
        ///        `RuleCore` 里 `Hurt(ctx, attacker, counterAtk, …)`）接上；
        ///      ② 原版这两条支路**在护甲扣减之外**（`:64-98` 整段在 `bastion < 1` 那一支里）
        ///        ⇒ 我们照它用**原始伤害**；
        ///        🔴 **2026-10-14（账 `A1335①`）就地订正**：本行原来接着写
        ///        「『打穿且血还 > 0』那一档原版会补一次易伤、我们**没补**」—— **现在补上了**：
        ///        `ApplyDamage` 的堡垒那一段改成 `溢出量 + max(1, 易伤 − 护甲)`，
        ///        闸 = 原版 `:210-211`（**主伤害落完之后血还 > 0 ∧ 不是残骸**）∧ `!bVar17`
        ///        （= 打穿，本支天然成立）∧ `:200` 进伤 > 0。判别式：堡垒 3 / 这一下 5 /
        ///        易伤 2 / 护甲 1 ⇒ 原版掉 **3**，改前我们只掉 **2**。
        ///        🆕 **2026-10-14（账 `A1335①` 第三档 = 本批 `N7`）就地订正**：本行原来接着写
        ///        「仍开着的那一档是**普通档**（既无堡垒也无空投舱）的 `:210-211` 闸」——
        ///        **那一档也补上了**：落点 = `RuleCore.DamageAfterReduction` 的最后两行
        ///        （闸 = 主伤害落完之后**血还 > 0 ∧ 不是残骸**（原版 `:210-211`）∧
        ///        **这一下的量 > 0**（原版 `:200`））。
        ///        ⇒ `A1335①` 三档全部落地，见 `RuleCore.VulnerableDamagePart` 的 doc。
        ///        ⚠️ **预览侧不加这道闸**（原版预览 `…WithDamageValues.c:183-205` 本来就每条各加一次、
        ///        不看血）⇒ 两边各照自己的原版，⛔ 别去「对齐」。
        /// ⚠️ **全池今天 0 张卡带它**（`cards_engine.json` 1126 张现读 0 命中）。
        ///
        /// ✅ **2026-10-11（`W4`）已进 `Implemented`** —— 预览侧与结算侧都有了机制；
        ///    （原来「⛔ 不进」的理由是「结算侧没有机制」，那条理由现在不成立。）
        /// </summary>
        public const string Bastion = "bastion";

        /// <summary>
        /// **献祭**（`sacrifice`）—— 原版 `DefinedTrait.sacrifice = 470`
        /// （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:47`；反编译里写作 `0x1d6`）。
        ///
        /// **语义**：**被幸存者救回来的那一瞬间**多挂一条触发 —— 原版 `CardScript__CheckIfDead.c`：
        ///   · `:108-112` `health < 1` ∧ `cardState ∈ {2,0xf,3,0x11}`（`IsInPlay`）∧ **`CurrentSurvivor >= 1`**
        ///     （`if (iVar3 < 1)` 那个**为假**的分支 —— 即「这一击本来要打死它，但幸存者把它救回来」）；
        ///   · `:152-158` `HasCurrentTrait(0x1d6)` ∧ `BattleManager.IsPlayerTurn(bm) == card.isPlayer`
        ///     （= **是本方回合**）⇒ `CardScript.TriggerSacrifice(card)`；
        ///   · `:160-165` 紧接着才 `LogWarning` + `CardScript.UseSurvivor`。
        ///   ⚠️ **位置**：它在 `:151` 那个 `}`（= `if (CurrentSurvivor < 1)` 的收尾）**之后**
        ///      ⇒ 与「真死 / 变残骸」那两支**互斥**，⛔ 别读成「谁死了谁献祭」。
        ///
        /// `TriggerSacrifice`（`CardScript__TriggerSacrifice.c`）本体三件事：
        ///   · `:19` `BattleCardUI.DisplayTriggerAnim(ui, 0x1d6, 1)`（表现：状态框，见下）；
        ///   · `:37-39` `SoundAssetCollection.activateSacrifice` 那条 cue（⚠️ **原版那格是空引用**，见下）；
        ///   · `:41-43` `RawCardScript.OnTrigger(raw, 0xdc /* = `AbilityTrigger.Sacrifice = 220` */, …)`
        ///     ⇒ **这才是「触发 id」那一半**，随后 `:45` `BattleManager.BroadcastSacrificeResolved`
        ///     → `BattleManagerSupport__BroadcastUnitUsedSacrifice.c` 对**场上所有卡 + 两手牌**
        ///     （除被献祭那张自己）各发一次 `OnTrigger(0xe1 /* OtherCardSacrifice = 225 */)`。
        ///
        /// **我们的落点**：`RuleCore.CleanupDeaths` 的幸存者支路（`TriggerSacrifice` 那一跳，
        /// 逐句注释写在那里）。⚠️ `OtherCardSacrifice`（225）那条**广播**我们**没有**独立实现 ——
        /// 如实记在报告里（今天全池 0 张卡能碰到它）。
        ///
        /// ⚠️ **原版那格音效是空引用**：`素材/Warpforge原版/游戏数据/去重定义/MonoBehaviour/
        ///    SoundAssetCollection.json` 的 `activateSacrifice` = `{m_AssetGUID: ""}`（同表里
        ///    `activateSurvivor` 有 GUID `f5b94c43ec9a188449541c6f6057f649`）⇒ **原版本身就没有这条音效**
        ///    ⇒ 按铁律 11「原版本身判据是空的」那一档，这条不做、理由留档。
        ///
        /// **可达性**：全池 1126 张**0 张**带它（`cards_engine.json` 整条记录文本扫
        /// `sacrific` / 献祭 **0 命中**；`TAU65 Valued Sacrifice` 只是卡名里带这个词）。
        /// 补的是「原版有、我们缺」这一层（铁律 11），不是在修一个今天会犯的错。
        /// </summary>
        public const string Sacrifice = "sacrifice";

        /// <summary>
        /// **空投舱**（`dropPod`）—— 原版 `DefinedTrait.dropPod = 230`
        /// （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:22`；反编译里写作 `0xe6`）。
        ///
        /// **语义（本笔做的那一半）：一个独立的血池** ——
        ///   · `CardScript._ReceiveDamage_d__381__MoveNext.c:60-61`：**有 `dropPod` 就走它**（优先于堡垒）；
        ///   · `:159-183`：`lVar2 + 0xcc..0xdc`（= `EntityScript.currentDropPodHealth`，见
        ///     `EntityScript__get_currentDropPodHealth.c:8-12`）**减掉这一击的伤害**，
        ///     **生命（`+0x68..0x78`）一点不动**；
        ///   · `CardScript__CheckIfDead.c:76-96`：`HasCurrentTrait(0xe6)` ∧ 在场上 ∧ **池 < 1**
        ///     ⇒ `CardScript__RemoveDropPod(card, 1)` 然后 `return`（**这一下不会死**）。
        ///   `CardScript__RemoveDropPod.c:7-8` = `RemoveBuffedTrait(0xe6)` + `RemoveTrait(0xe6)`
        ///   （再加镜头抖 + `BattleCardUI.RemoveStatusAnim(0xe6)` + `UpdateFigures`）。
        ///   ⚠️ **池的初值不在 trait 值上**：`CardScript__ActivateTraitsOnSummonOrEnchantment.c:105-120`
        ///   把 `+0xcc..0xdc` 写成 `GameStaticData` 的**一个全局常量**（`+0x1fc`）——
        ///   我们引擎里没有那份全局表 ⇒ 池的**初值取卡面写的那个数字**
        ///   （`KwValue(DropPod)`），如实标着（这是我们的口径，不是原版证的）。
        ///   🔴 **2026-10-14（账 `A1335①`）**：池子还吃**易伤那一发（第二发）** ——
        ///   原版易伤是**另一条独立的 `DealMultiDamage`**（`_ReceiveDamage…:252-254`），
        ///   它**自己再走一遍**整条管线 ⇒ 池子还剩（`after >= 1`）时第二发**也落进池子**
        ///   （不减护甲、生命一点不动）；池子已被这一发打碎时第二发走**普通路**（真掉血）。
        ///   落点 = `RuleCore.ApplyDamage` 的空投舱那一段（含逐行判据与触发闸）。
        ///
        /// ✅ **那「两半」都做了**（第二十二会话 · `A1395` 就地订正 · 铁律 5 —— 本段原来写着
        ///   「**没有做的两半**」，**已过期**，⛔ 别再照着它判「没做」）：
        ///   ① **`Landing` 触发**（`AbilityTrigger.Landing = 440`）—— 落点 = `RuleCore.OpenDropPod`；
        ///   ② 「**回合开始自动开舱** / **攻击后自动开舱**」那两条时机 —— 同一个 `OpenDropPod` 的
        ///      两个调用点（`BeginTurn` / `DeclareAttack`，`A1354`，已收口）。
        ///   ⚠️ 池被打空那一条路（`CardScript__CheckIfDead.c:94`）**不发 `Landing`** —— 这条照旧。
        ///
        /// ✅ **2026-10-12（账 `A1617`）：出手那一处「带 `landing` ⇒ 取消这一记」也已做完** ——
        ///   位置 = **开舱之后** · 闸 = **这一次真的开了舱**（`OpenDropPod` 返回 `bool`，
        ///   原版那两跳在同一个 `has dropPod` 分支里）· 「取消」的含义见下面那半句
        ///   （🔴 **2026-10-26 订正（B9 `A1`）**：原版 `:428` 取消之后紧接着压了一条 `AddAttackContinuationAction` ⇒ **不是「最小档」**：不再早退、照常打出去，净效果 = **一次攻击**）。
        ///   判据全文 → `KeywordTable.Landing` 的 doc 与 `RuleCore.DeclareAttack`。
        ///
        /// ⚠️ **出手那一处的次序也要一起读**（本段原来没写，容易读成「开舱就一定会打」）：
        ///   `BattleManager._ResolveAttack…:359-379` = `RemoveDropPod(card, 0)` → 判
        ///   `HasDefaultTrait(0x302)`（= `landing`）：**不带** ⇒ 协程挂起一帧（等开舱动画）后
        ///   **照常打**；**带** ⇒ `CancelAttack` ＋ 两次 `ClearPendingDamage`（双方）＋
        ///   `OnTrigger(0x1b8)`（= `AbilityTrigger.Landing = 440`）⇒ **这一下不打**。
        ///
        /// **可达性**：全池 1126 张 **0 张**带它（`SW23 Fenrisian Drop Pod` 只是卡名里带 `Drop Pod`，
        /// 它的 `keywords` 是 `Flying` / `Armour 1`）⇒ 同上，铁律 11 补课。
        /// </summary>
        public const string DropPod = "droppod";

        /// <summary>
        /// **中毒**（`poisoned`）—— 原版 `DefinedTrait.poisoned = 200`
        /// （`DefinedTrait.cs:20`；反编译里写作 `0xc8`）。
        ///
        /// **语义**：带它的单位在**它自己这一方的回合结束**时被**摧毁**
        /// （`deathType = poison(40)`、`actingCard` = 施加毒的那张牌），
        /// 而 <see cref="Resistant"/> 是它的**豁免**。
        /// 判据 = `CardScript__OnTurnEnd.c:110-113`（三道守卫 = `poisoned != 0` ∧ 本回合就是它那一方 ∧
        /// `resistant == 0`）+ `:229-262`（扫 `activeEffects` 里 `buffType == addTrait(3)` 且
        /// `trait == 200` 那一条，取 `enchantingCard` ⇒ `BattleManager.DestroyUnit(那张, 它, 1, 40)`）。
        /// ⚠️ 那三道守卫**不跳** `ShouldRemnantDestroyOnTurnEnd` / 摘闸门那两块 ——
        /// 机器码里毒支是**直落**到标签的（`R3_A1168与A1312查证.md` §`A1168` 的三条机器码证据）。
        /// **我们的落点** = `RuleCore.EndTurn`（再生段之后、残骸摧毁之前，照原版次序）。
        ///
        /// ⚠️ **全池今天 0 张卡带它**（1126 张逐张扫过；提到 `poison` 的只有 `GSC14 Biophagus`
        /// 与 `GSC15 Poisoned Supplies` 两张，且都在**卡名 / 文案**里）。
        /// </summary>
        public const string Poisoned = "poisoned";

        /// <summary>
        /// **抗毒**（`resistant`）—— 原版 `DefinedTrait.resistant = 600`
        /// （`DefinedTrait.cs:59`；反编译里写作 `0x258`）。
        ///
        /// **语义**：`poisoned` 那条回合末摧毁的**豁免**（<see cref="Poisoned"/> 的注释里那三道守卫之一）。
        /// ⚠️ 它**只**豁免毒 —— 别把它当成通用的「免疫 debuff」。
        /// </summary>
        public const string Resistant = "resistant";

        /// <summary>
        /// **不能攻击**。判据 = `RuleCore.AttackBannedByTraits`（**那一处同时管 `noncombatant`** ——
        /// 两个词在这里是**同一道闸门**，改一个别忘了另一个）；命中 ⇒ 攻击请求直接拒 `ErrNoAttack`。
        /// ⚠️ 它**不是**「攻击力为 0」：值照旧印在卡上，只是不许打。
        /// ⚠️ 卡面写法很脏（`Can't Attack` / `Cant Attack` ……），认它靠 `KeywordTable.Prefixes` 的
        /// **前缀表**，往表里加词会**整池**改变解析结果。
        /// </summary>
        public const string CantAttack = "cantattack";

        /// <summary>
        /// **远程射击不受反击**。判据 = 攻击结算里 `ranged &amp;&amp; attacker.Has(LongRange)`
        /// ⇒ 这一次**免掉目标的反击**（近战时**不生效** —— 它只对远程那一档说话）。
        /// ⚠️ 与它并列的另一道免反击闸是 `sniper`（目标被这一击打死时），**两个是独立的**，
        /// 别合并成一条。
        /// </summary>
        public const string LongRange = "longrange";

        /// <summary>
        /// 🆕 **2026-10-23（引擎线 `新账-97` ①）**：**潜行攻击**（原版 `DefinedTrait.sneakAttack = 20`）
        /// —— **无条件免反击**（`BattleManager._ResolveAttack_d__438__MoveNext.c:871`：
        /// `!HasCurrentTrait(攻方, 0x14)` 是四道豁免里的**第一道**）。
        /// 卡面写法 = `Sneak Attack`（官方本地化 `Card_Trait/sneak` = ["Sneak Attack","潜行攻击"]）。
        /// ⚠️ 判据只写在 `CounterAttack.NoCounter` 一处；⛔ 别在 `RuleCore`/`SimpleAI` 再写一份。
        /// </summary>
        public const string SneakAttack = "sneakattack";

        /// <summary>
        /// 🆕 **2026-10-23（引擎线 `新账-97` ①）**：**恐惧**（原版 `DefinedTrait.terror = 520`）——
        /// 攻方带它、且**守方**（Minion，不含 Hero）的 `currentCombatAttack` 严格小于攻方 ⇒ 免反击
        /// （`EntityScript__ActivatesTerror.c` 全文）。官方本地化 `Card_Trait/terror` **0 条**
        /// （它是隐藏 trait，不印在卡面）⇒ 这个词只可能来自数据侧/效果挂载，不是卡面解析的主力。
        /// 判据只写在 `CounterAttack.NoCounter` 一处。
        /// </summary>
        public const string Terror = "terror";

        /// <summary>🆕 2026-10-23：**狙击手**（原版 `DefinedTrait.sniper = 990`）—— 远程击杀且守方
        /// **未被保护/无 survivor** 时免反击（`EntityScript__ActivatesNoReturnSniperAttack.c`）。
        /// 原先代码里用字面量 `"sniper"`；本批收成常量，判据仍只在 `CounterAttack.NoCounter` 一处。</summary>
        public const string Sniper = "sniper";
        /// <summary>黑暗契约：可带变体（`of blood` / `of excess` / `of fate` / `of resilience`），
        /// 四种效果不同 —— 变体记在载荷里，见 <see cref="GivePayload"/> 的 `Variant`</summary>
        public const string DarkPact = "darkpact";

        /// <summary>
        /// 🆕 **2026-10-25（完全复刻 · `K7` · 执行代理 N11）：混沌印记** ——
        /// 原版 `DefinedTrait.markOfChaos = **330**`（`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:30`）。
        ///
        /// <para>**一份印记一层**：原版 `CardScript__AddEffect.c:776-792`（case 8）经
        /// `Enchantments.GetMarkOfChaos(markOfChaosType)` 取到那张附魔卡、`TriggerEnchantment` 它，
        /// 而四张 `Mark of X (enchantment)` 的 **500 能力第一条全是 `addTrait(330)`**
        /// （`cards_truth.json`：Khorne/Nurgle/Slaanesh/Tzeentch 各一条）。
        /// ⇒ 每落一份印记 +1；`BL48 Skeins of Fate` 的 `for each Dark Pact on it`、
        /// `Data/AiTargets.cs:1029`（`case 330 → "markofchaos"`）都读它。</para>
        ///
        /// <para>🔴 **⛔ 千万别放进下面的 `Implemented`**：330 **没有「每关键词一条机制」** ——
        /// 它只是个**计数/标记**（`HasCurrentTrait(330)` 的世界里，它既不免伤也不触发任何东西）。
        /// 放进 `Implemented` 会让「本版会不会结算它」那张表撒谎，而且
        /// `CardPresentation/Battle/BattleDriver.cs:27102/27111` 正是**按 `Implemented` 过滤关键词外观**的
        /// ⇒ 战斗界面会给每张带印记的卡渲染一个**假徽章**（330 在原版是隐藏 trait，不印在卡面）。</para>
        ///
        /// <para>⚠️ 与 <see cref="DarkPact"/> 的关系：`darkpact` 是**我们的层数代理**（`CountFor` 的
        /// `darkpact` 分支读 `KwValue`）；`markofchaos` 是**原版的真表示**。两者**每份印记同时 +1**
        /// （写点只一处：`EffectResolver.ApplyMarkBody`）。</para>
        /// </summary>
        public const string MarkOfChaos = "markofchaos";

        // ---- 2026-09-12 新增：触发类 + 主动技能（都靠 `EffectSpec` 那个封闭文法结算）----
        //
        // 时机全部照抄规则书 :161 那张 61 关键词表（`资料/规则书/…_中文翻译.md`）：
        /// <summary>**集结** —— **从手牌部署到场上之后**触发（不是「打出时」）。
        /// 触发点在 `RuleCore` 的部署链里，位置在 `ResolveSpiritAbility` **之后**
        /// ⇒ 正文里的 `Self` 指向的已经是场上那个单位，而且看得见刚给出的关键词。
        /// 🔶 自己设计（非原版）：`Rally` 的触发先后（部署到场上之后） · 规则书只写「部署到场上之后」，与原版方法体的先后无据可查（原版判据拿不到） · 原始拍板人未记（`工具/selfdesign_census.py` 自动打标时的占位）· 补标人：执行代理 `B121_WC`，2026-11-03（只补标记，⛔ 未改语义）｜原注：出处：规则书 `:200`。⚠️ 那一跳的**先后是我们挑的**（原版无据可查，如实标着）。</summary>
        public const string Rally = "rally";

        /// <summary>**猛击** —— **攻击结算之后**触发，**打没打死都算**。
        /// 闸门 = 攻击者没被打死、且仍站在原格（原版 `!EnoughPendingDamageToDie(attacker)`）。
        /// ⚠️ 与它只差一个字的 `Mob` 是「**近战**攻击后触发」（远程不算），别把两者当同一个。</summary>
        public const string Strike = "strike";

        /// <summary>**斩杀** —— 攻击**并摧毁**了单位之后触发（本单位存活那一档由调用点把关）。
        /// 卡面 `When this unit kills an enemy, …` 是**同一件事的另一种写法**，
        /// 两者共用 `RuleCore` 里**同一个发射口**（原版也只有一个 `AbilityTrigger.Slay`）。
        /// ⚠️ 传参时 `subject` = **被击杀的那个**（正文里的 `it` 指它）、`actor` = **凶手** —— 两个槽别混。</summary>
        public const string Slay = "slay";

        /// <summary>**反噬** —— 这个单位**被摧毁时**触发。
        /// ⚠️ 触发时它**已经不在棋盘上**了，所以调用点必须**显式把格位传进去**
        /// （格位既是特效位置，也是「这张卡死在哪」的唯一记录）。
        /// 出处：规则书 `:169`（「被摧毁时的触发效果立即结算」）。</summary>
        public const string Backlash = "backlash";

        /// <summary>**忏悔** —— **受到伤害但没死**时触发。
        /// 判据 = **真掉了血**（`dealt > 0`）**且**扣完之后还活着：护盾全挡 = 没受伤 ⇒ **不触发**；
        /// ⚠️ 别把它放宽成「只要掉血就触发」—— 那样**被这一下打死的也会触发**（多算）。
        /// 出处：规则书 `:196`。</summary>
        public const string Penitence = "penitence";
        /// <summary>
        /// **双重忏悔**（`DefinedTrait.doubleRage = 300` —— `il2cpp_out/dump.cs:45749`）——
        /// 原版语义 = **本单位那一次「受到伤害」的触发【再发生一次】**。
        ///
        /// 🔴 **判据（原版反编译逐行现读，2026-10-16）** = `decomp_full/CardScript__ResolveDamageDealt.c`：
        ///   · `:87` `UnityEngine.Object__op_Equality(param_2, param_1)` —— `param_1` = `this`、
        ///     `param_2` = 形参 `damagedCard`（签名见 `Assembly-CSharp/CardScript.cs:2514`）
        ///     ⇒ **「受伤那张卡就是自己」**（与 `isPraying` 那条用的是同一道闸，见 `RuleCore.Hurt` 里
        ///     `A1155②` 那一段）；
        ///   · `:98` `RawCardScript__OnTrigger(raw, 0x82, …)` —— 发**触发 `0x82`
        ///     = `AbilityTrigger.Rage = 130`**（`dump.cs:20259`）；它对应的 trait 是
        ///     `0x118 = 280 = DefinedTrait.rage`（`dump.cs:45748`）⇒ **就是我们这份表里的
        ///     <see cref="Penitence"/>**（`rage` ⇄ `penitence` 的归并判据见本表 `Prefixes` 里
        ///     `new[] { "rage", Penitence }` 那一整段）；
        ///   · `:101` `EntityScript__HasCurrentTrait(param_1, 300)` —— **读的就是本 trait**
        ///     （`HasCurrentTrait` = **运行时当前** trait、含被授予的那一份 ⇒ 与我们
        ///     `UnitState.Has` 同一档，⛔ 不是 `CardDef.Has` 那种「印刷的那一份」）；
        ///   · `:104` **再发一次逐字相同的 `OnTrigger(0x82, …)`**（四个实参完全相同）
        ///     ⇒ 结论 = 「**那一次「受到伤害」触发发生两次**」。
        ///
        /// 🔴 **它没有卡面字、也没有官方本地化键**（与 `RuleCore.Unstoppable` 同一档）：
        ///   官方本地化表 9,441 条里 **`Card_Trait/doubleRage` 不存在**
        ///   （2026-10-16 现扫：**含 `double` 的键 0 条**，含 `rage` 的只有 `Card_Trait/rage`
        ///   = `Penitence` 那一条）⇒ **不能归并到任何现有词**，单独一个常量。
        ///
        /// ⚠️ **登记 ≠ 有机制（本笔只做「认得出」这一层）**：`Prefixes` 里那一条保证它
        ///   不被 `Normalize` 返回 null 而**静默丢弃**（本项目红线），但**我们没有
        ///   「把那次触发发两次」的实现** ⇒ 它**不进 <see cref="Implemented"/>**
        ///   ⇒ 带它的卡会**如实**被报成未实现关键词、卡面打 `*`（与 `talent` / `ferocity` / `quest`
        ///   那三个词同一处置，见本表里那三行）——**这才是对的**，
        ///   ⛔ **别为了「看起来做完了」把它塞进 `Implemented`**（那一栏的判据 = 「那个时机真的有代码在读它」）。
        ///   🔴 **机制那一半【没做】、判据与两种候选形状 → 见报告
        ///   `资料/普查产出_1016并行/引擎线T01_报告.md` 的「顺手发现」**（本笔没写代码，
        ///   因为「怎么发第二次」这个形状**没有任何判据**：原版是硬编码第二次调用，
        ///   而我们引擎里另有一条 `UnitState.ExtraTriggers` / `RuleCore.FireExtraTriggers`
        ///   的「再触发一次」原语 —— 两者选哪个要主对话裁，⛔ 别自己发明）。
        /// ⚠️ **全池今天 0 张卡带它**（`cards_engine.json` 现读 1127 张，整条记录文本按
        ///   大小写不敏感扫 `doubleRage` ⇒ **0 命中**）⇒ 加这一条**不改动任何现有解析结果**。
        /// ⚠️ **前缀撞车已现核**（`Normalize` = `StartsWith` + **先到先得**，见它的实现）：
        ///   既有条目里以 `d` 开头的只有 `dodge` / `dark pact` / `destroyer` / `droppod` / `duty` ——
        ///   `"doublerage".StartsWith("dodge") == false`（`d-o-u` vs `d-o-d`）、`"droppod"` 在第二个字母
        ///   就分开（`d-o` vs `d-r`）、`duty` 同（`d-u` vs `d-o`）；**反向**也不成立
        ///   （既有条目里**没有任何**以 `double` 开头的）⇒ 加它不抢先、也不被抢先。
        /// </summary>
        public const string DoubleRage = "doublerage";
        /// <summary>
        /// **群体**（兽人 Goff 一族，2026-09-13 第三十四轮）：**本单位执行近战攻击后**触发。
        ///
        /// 规则书 `:193`「友方部队执行近战攻击后触发效果」。实测卡面全是 `Mob: &lt;效果&gt;` 挂在
        /// **近战单位自己身上**（`Skarboy Nob` = `Mob: Gain +1 Attack` ·
        /// `Shoota Boy` = `Mob: Deal 1-2 damage to a random enemy`，Goff 一族 15 张），
        /// 语义就是「**这张卡出手打人之后**做一件事」—— 和 <see cref="Strike"/> 同形，
        /// 差别只在**限定近战**（远程不算）。
        ///
        /// **原版出处**：`CardScript__ResolveUnitAttacked`（`param_4 == AttackTypes.Melee`）——
        /// 攻击者有 trait **920**(mob) 时 ①对**攻击者自身**发触发 **300**(Mob)；
        /// ② `BroadcastUnitMob` 再通知**除攻击者外**的所有卡（发触发 **645** OtherCardMob）。
        /// ⚠️ **第 ② 支（`BroadcastUnitMob` → 645）我们没有照抄广播机制**：它的听众实测只有一张
        ///    （`Big Choppa Nob` 的 `When a friendly unit triggers Mob, it triggers an additional time`），
        ///    而 「**再触发一次**」那种语义原版**没有通用原语**（反编译里只是把信号递给监听卡）。
        ///    ✅ **2026-09-16 起这句话做掉了**：正文 → `extratrigger` 额度
        ///    （`UnitState.ExtraTriggers`）+ 就地消费（`RuleCore.TakeExtraTrigger` /
        ///    `DeclareAttack` 的 Mob 那一段，带重入守卫 `ctx.ExtraTriggerDepth`）。
        ///    ⇒ 语义等价、**机制不同** —— 别照着原版 645 那支去改。
        /// </summary>
        public const string Mob = "mob";

        /// <summary>
        /// **团**（星界军 AstraMilitarum，2026-09-13 第三十四轮）：**本单位执行远程攻击后**触发。
        ///
        /// 规则书 `:202`「友方单位执行**远程**攻击时触发效果」—— 和 <see cref="Mob"/>（`:193`，
        /// 「友方部队执行**近战**攻击后触发效果」）**是成对的两条**，差别只在近战 / 远程。
        /// 实测卡面同样是 `Regiment: &lt;效果&gt;` 挂在自己身上（`Kasrkin` =
        /// `Regiment: Deal 1 damage to a random enemy. If it dies, draw a card` ·
        /// `Autocannon Squad` = `Regiment: Gain +1 Ranged Attack`，AstraMilitarum 一族 14 张）。
        ///
        /// ⚠️ **规则书一条写「后」一条写「时」**（`:193` 是「后」、`:202` 是「时」）——
        ///    我们没有能分辨这个差别的依据 ⇒ **两条都放在同一个位置**（伤害结算完、`Slay`/`Strike` 之后）。
        /// 🔶 自己设计（非原版）：`Regiment` 的触发先后（伤害结算完、`Slay`/`Strike` 之后） · 规则书一条写「后」一条写「时」，我们分不出差别（原版判据拿不到） · 原始拍板人未记（`工具/selfdesign_census.py` 自动打标时的占位）· 补标人：执行代理 `B121_WC`，2026-11-03（只补标记，⛔ 未改语义）｜原注：这是**我们挑的**，如实标着。
        /// </summary>
        public const string Regiment = "regiment";

        /// <summary>
        /// **不稳定**（兽人 Goff 一族，2026-09-13 第三十四轮）：**本单位死亡时对随机单位造成 1-3 伤害**。
        ///
        /// 规则书 `:221`「本单位死亡时：对随机单位造成 1-3 伤害」。
        /// ⚠️ **它没有卡面正文** —— 实测卡面只写裸关键词（`Unstable. Blast 3` / `kw=['Unstable']`），
        ///    所以**效果完全由规则定义**，不进 `RoutableTriggers`（没有 `Unstable:` 那种正文可收）。
        /// 目标池与伤害范围**照我们上一版 Godot 复刻** `rule_core.gd:4578 _unstable_blast`：
        /// **场上随机单位（含双方）**、`randi_range(1,3)`（⚠️ **旁证、非判据**，见文件头）。
        /// 结算在 `RuleCore.CleanupDeaths`，**排在 `Backlash` 之后**。
        /// 🔴 **2026-10-20（`W58`）就地订正（铁律 5）**：本行原来写「**排在 `Backlash` 之前**（上一版复刻
        /// `rule_core.gd:4529` 就是这个顺序 —— 同属**旁证**）」—— **已过期**：`W58` 的 **D5** 按原版
        /// `BattleManager._ResolveBacklash_d__451__MoveNext.c:88`（80 `ThisUnitDeath` = Backlash）
        /// `< :144`（81 `Unstable`）改成 **Backlash 先、Unstable 后**（见 `CleanupDeaths` 里那段）。
        /// 旧文案里的 `rule_core.gd:4529` 一直是**旁证、非判据**（文件头已写明）。
        /// </summary>
        public const string Unstable = "unstable";

        /// <summary>
        /// **狂喜 X**（帝皇之子 / 极限战士）—— ✅ **2026-09-14 做掉了**（用户点名要求）。
        ///
        /// 规则书 `:182`「狂喜 X：本单位生命降至 X 或以下未死亡时触发效果」，
        /// 卡面写法是 `Ecstasy N: &lt;效果&gt;`（`Terminator` = `Ecstasy 2: Gain +2 Attack`）。
        /// 时机点 = <see cref="RuleCore.Hurt"/> 里（`Penitence` 与 `Cruelty` 之间）。
        ///
        /// **原来卡住的两条，2026-09-14 都解了**：
        ///   ① **阈值 X** —— 改从 **`desc` 的正则 `Ecstasy (\d+)`** 取（**卡面印的就是它**），
        ///      卡表 `keywords` 里的值只当兜底。见 <see cref="CardDef.EcstasyX"/>。
        ///   ② **收不下 `Ecstasy N:` 的正文** —— `AddTriggerOp` 改成认「**名字 + 可选数字后缀**」
        ///      （见那个方法里的 `ReTriggerHead`）。
        ///
        /// 🔴 **2026-10-19（`D26`）就地订正（铁律 5）—— 「防重复」那条【已经回反编译核过了，
        ///    而且核出来的答案是：原版根本没有防重复】**：
        ///    `decomp_full/CardScript__ShouldTriggerEcastasy.c` 的守卫 =
        ///      `HasDefaultTrait(raw, 0x4e2)` ∧ `!EnoughPendingDamageToDie(card)`
        ///      ∧ **`traitValue(0x4e2) &lt; healthBefore`** ∧ **`healthAfter &lt;= traitValue(0x4e2)`**
        ///    ⇒ 判的是「**从 &gt; X 掉到 ≤ X**」这个**跨越**，**没有**任何一次性置位 ⇒
        ///      治回 X 以上再被打下去会**再触发**。
        ///    （下面那句原写「触发判据是『首次越线、一辈子一次』…出处 = gd 的 `_ecstasy_fired`」
        ///      —— **作废**：那是**我们上一版复刻**的做法，不是原版。）
        ///    我们对应的实现 = `RuleCore.Hurt` 里的 `hpBefore &gt; ex &amp;&amp; u.Health &lt;= ex`；
        ///    ⛔ `UnitState.EcstasyFired` **已删**、别加回来。
        /// </summary>
        public const string Ecstasy = "ecstasy";

        /// <summary>
        /// **毁灭者**（索泰克 Necron）—— ✅ **2026-09-14 做掉了**（用户点名要求）。
        ///
        /// 规则书 `:180`「总是优先攻击可被摧毁的单位」（⚠️ 粉丝实体版，**旁证**）。
        /// 🔴 **判据不在 `WouldKill`**（那句注释原来写「`WouldKill` 已现成」是**错的**）——
        ///    ⚠️ **2026-10-18 更正**：这句原来写「**真正的判据**在参考实现 `rule_core.gd:4136-4147`」——
        ///    把那份 `.gd` 当判据是错的（它是**我们自己的上一版 Godot 复刻**，见文件头）。
        ///    **判据应回原版判据链取**（① 反编译 `D:/2/tools/decomp_full/` → ② 解包字段 →
        ///    ③ 卡面）；下面这条硬约束**目前的旁证**是 `rule_core.gd:4136-4147`
        ///    —— **还没回反编译核过**（这是本节留下的缺口，如实记着）。它与 **Vanguard 同构**：
        ///    「攻击者带 `destroyer`、且敌方场上存在另一个**可被摧毁**的单位
        ///    （**不是 invulnerable、也不是 remnant**）⇒ 这一下**不能打 invulnerable 的目标**」。
        ///    ⚠️ 「可被摧毁」**不等于**「这一下能打死」—— 那是另一条规则，别混。
        ///
        /// 落点 = <see cref="RuleCore.IsValidTarget"/>（Vanguard 那一段之后、Flying 之前）。
        /// ⚠️ 卡面**没有正文**（只有图标 + `Destroyer.`）⇒ **不进** `RoutableTriggers` / `BodyKeywords`。
        /// </summary>
        public const string Destroyer = "destroyer";

        /// <summary>
        /// **破坏**（基因窃取者 Genestealer Cults）—— ✅ **2026-09-14 登记**（用户点名要求）。
        ///
        /// 规则书 `:204`「破坏：创造 1 张破坏卡放入对手手牌」。
        ///
        /// 🔴 **这个关键词的机制不走 `keywords`，走 `subtype`** —— 卡面那行**橙字兵种行**
        ///    印的就是 `Sabotage`，原版数据里它是 `subtype`（我们 `cards_engine.json` 实测
        ///    4 张：`Cult Propaganda` / `Improvised Barricade` / `Poisoned Supplies` /
        ///    `Jammed Communications`）。整条造牌/手牌陷阱链路读的都是
        ///    `CreatePool.MatchesKind(c, "sabotage")`（**subtype 那一列**），以及
        ///    `EffectResolver.ResolveAtTurn` 按 desc 形状扫。
        ///    ⇒ 按本工程「判据 = 代码在那个时机真的读了它」的规矩，
        ///      **登记成已实现的那条依据是 subtype 那一列真的被读了**，不是 `keywords`。
        ///
        /// ✅ **卡表里的 `Sabotage` 关键词已清干净（2026-09-21）**，一共 5 条、两个形状：
        ///    · **2 条是「卡类行根本不是它」**（`Atalan Jackal` 卡类行是 `Vehicle`、
        ///      `Neophyte Specialist` 是 `Infantry`，`Sabotage` 只出现在效果句里）—— 见 `资料/关键词三列对账.md`。
        ///    · **3 条是「把兵种行的橙字当成了关键词」**（`Poisoned Supplies` / `Cult Propaganda` /
        ///      `Improvised Barricade`，它们的 `subtype` 本来就是 `Sabotage`，效果区里没有这个词）
        ///      —— 见 `资料/关键词图标_现状与总表.md` §六 第 7 条（含逐张开图 + 逐行像素扫描的判据）。
        ///    ⚠️ **原来是「没有清数据」，理由是「那一列是死的」—— 那条不成立**：
        ///      `CardHighlight.OutlineOf` 当时就在读它（`card.Has("sabotage")`），改高亮颜色。
        ///      清完之后那处判据已改到 **`CardType` 这一侧**（`CreatePool.MatchesKind(c, "sabotage")`），
        ///      与原版 `spellType == 230` 对齐。
        /// </summary>
        public const string Sabotage = "sabotage";

        /// <summary>
        /// 这个词**有没有「被触发」这个时机** —— ⚠️ 和「有没有实现」（<see cref="Implemented"/>）
        /// **是两件事**，2026-09-14 做掉 `destroyer` / `sabotage` 时才分出来的。
        ///
        /// **判据**：那件事**有没有代码会广播/触发**它（`RuleCore.FireTriggerAt` /
        /// `BroadcastKeywordEvent` / `EffectResolver` 那边的广播点）。
        ///   · `destroyer` —— ✅ 实现了，但机制是**目标选择限制**（`RuleCore.IsValidTarget`）：
        ///     **没有任何地方会广播「某单位触发了毁灭者」**
        ///   · `sabotage` —— ✅ 登记了，但机制是**卡类标记**（走 `subtype` + 造牌广播）：
        ///     「触发破坏」这件事不存在（有的是「**造出**破坏卡」，那是另一条事件）
        ///   ⇒ 这两个若被 `When … triggers X` 收下，就是**一条永远不响的监听器**：
        ///     卡面不打 `*`、玩家却什么都看不到 —— 正是本工程红线里的**静默失效**。
        ///
        /// ⚠️ **黑白名单方向**：这里用的是**黑名单**（默认「能触发」）。理由 ——
        ///    白名单要枚举全部可触发词，漏一个就会让**本来能响**的监听器**变成认不出**
        ///    （那是有代价的退步）。黑名单只挡「确认没有触发点」的两个。
        /// </summary>
        public static bool HasTriggerMoment(string kw)
        {
            return kw != Destroyer && kw != Sabotage;
        }


        /// <summary>
        /// **残忍**（帝皇之子 EmperorsChildren，2026-09-13 第三十四轮）：
        /// **你的回合里、敌方单位受到伤害但未死亡时**激活效果。
        ///
        /// 规则书 `:178`「你的回合敌方单位受伤害未死亡时激活效果」。
        /// 卡面写法 `Cruelty: &lt;效果&gt;`（`Slaanesh's Spawn` = `Cruelty: Gain +1 and Flank`）。
        /// ⚠️ 触发的是**己方**带 `Cruelty` 的牌（挨打的是对面那个），所以它**不是**
        ///    挨打单位自己的触发 —— 和 `Penitence`（挨打那个自己触发）是**两条**，别合并。
        /// </summary>
        public const string Cruelty = "cruelty";
        /// <summary>
        /// 主动技能：**消耗本单位的一次行动**发动效果。
        /// 🔶 自己设计（非原版）：`Ability` 关键词（花一次行动换一个效果） · 原版「替代行动」（Duty/Ferocity/Pray/Agenda）用法各异，v1 收成一条（原版判据拿不到） · 原始拍板人未记（`工具/selfdesign_census.py` 自动打标时的占位）· 补标人：执行代理 `B121_WC`，2026-11-03（只补标记，⛔ 未改语义）｜原注：这是本工程自己定的关键词 —— 原版的「替代行动」（职责 Duty / 狂暴 Ferocity / 祈祷 Pray /
        /// 议程 Agenda）是一族用法各异的东西，v1 先收成一条：「花一次行动换一个效果」。
        /// 不是原版关键词，所以卡面上按本工程的名字显示。
        /// </summary>
        public const string Ability = "ability";

        /// <summary>
        /// **路标石**（灵族）：本单位死亡时**在原位留下一枚可收集的灵魂石**，
        /// 玩家**点它**才 +1 灵魂石。
        /// 出处：规则书 `:225`「本单位死亡时翻面表示生成 1 颗灵魂石」+ `:210`
        /// 「携带路标石的灵族单位**被摧毁时生成**；控制者回合可收集」。
        ///
        /// ✅ **2026-09-25：两段式已做完，「一死就直接 +1」那段简化删掉了。**
        ///    产残骸 = `RuleCore.CleanupDeaths` 里 `Remnant || Waystone` 那一支；
        ///    收集 = `RuleCore.CanCollectWaystone` / `CollectWaystone`（原版 `PlayerActions.clickWaystone = 6`
        ///    → `BattleActionType.useWaystone = 76` → 协程 `ResolveUseWaystone` → `+1` 后销毁残骸）。
        ///    **形态上也照原版**：舞台上盖一具 `RemnantBody3D Aeldari`（漂浮的灵魂石），
        ///    并关掉原卡卡身（`CardView.SetRemnantBody`）。
        /// </summary>
        public const string Waystone = "waystone";

        /// <summary>
        /// **巧技**（`Artifice`，2026-09-13 A2）：**每次你打出战术卡时**触发额外效果。
        ///
        /// 规则书 `:168`「每次打出战术时触发额外效果」。听众是**你那一排**带该关键词的单位
        /// ⇒ 走 `FireTriggerOnSide`（和 <see cref="Cruelty"/> 同一支）。
        ///
        /// 卡面**两种写法都有**（实测 15 张：`Artifice: …` 6 张、**正文裸写** 9 张）：
        ///   · 有前缀：`Nexos` = `Artifice: Your units gain +1 Attack until your next turn`
        ///   · 裸写：`Dark Apostle` = `Give a random Dark Pact to each friendly troop`（`kw=['Artifice']`）
        /// ⇒ 「没有前缀时整条 desc 就是正文」那条规则（<see cref="CollectBareKeywordBody"/>）
        ///    就是为这一族加的。
        ///
        /// ⚠️ **触发点在我们这边是挑的**：原版反编译里 `BroadcastTacticPlayed` 在效果**之前**、
        ///    `BroadcastUnitSynapse` 在之后，而巧技该挂哪一处**没有依据** ⇒ 我们排在
        ///    「效果结算 + 进弃牌堆」**之后**，如实标着。
        /// </summary>
        public const string Artifice = "artifice";

        // ---- 2026-09-13 A2：**一整族「替代行动 / 别处触发」的关键词** ----
        // 名字先集中在这里（卡面写法是 `关键词: 正文`，或者**裸写正文**），机制逐个做。
        // 「已实现」以 `Implemented` 为准 —— 这几个常量存在**不代表机制做完**。

        /// <summary>**议程**（暗黑天使）：`以触发效果代替攻击`（规则书 `:165`）。</summary>
        public const string Agenda = "agenda";
        /// <summary>**狂暴**（太空野狼）：`快速非战斗行动；执行时触发效果，然后洗回牌库`（规则书 `:186`）。
        /// ⚠️ 卡面核对：13 张里**只有 9 张真带这个词**，另 4 张只是正文里提到它（见 §一之三·候选 E）。</summary>
        public const string Ferocity = "ferocity";
        /// <summary>🆕 2026-10-18（`W5` · `K3` 账）：**誓约**。原来这个规范名只以**字面量**
        /// `"oath"` 出现在别名表（本文件 `new[] { "oath", "oath" }`）与 `EffectText` 的付费前缀
        /// （`CostKind = "oath"`）里，没有常量 —— 加它是因为 `K3` 那条链（原版
        /// `CardScript__ActivateMinion.c:43-47` / `OnTurnEnd.c:214` / `ResolveActiveAbilityPlayed.c:34`
        /// 读的 `0x4fb` = `DefinedTrait.oath`）要在 `RuleCore` 里按名字判它，
        /// 而**字面量散在多处**正是本工程反复踩的坑（两处写同一条规则 = 迟早不一致）。
        /// 原版 trait id = **`0x4fb` (1275)**（`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:132`）。
        /// ⚠️ **纯新增常量**：不改任何现有解析（`KeywordTable.Prefixes` 那一行**不动**）。</summary>
        public const string Oath = "oath";
        /// <summary>🆕 2026-09-30：**嗜血**。原来只以字面量 `"bloodthirst"` 出现在规范化表与配额判定里，
        /// 没有常量 —— 加它是为了让「触发点」能按规范键发事件（见 `RuleCore.EmitBloodThirst`）。
        /// 原版 trait id = **`0xdc` (220)**（`DefinedTrait.cs:21`）。</summary>
        public const string BloodThirst = "bloodthirst";
        /// <summary>**祈祷**（修女会）：`缓慢非战斗行动`（规则书 `:198`）。
        /// ⚠️ 规则书对「缓慢」**没有定义段**（全书没有），唯一已知差别是「本回合能不能动」那条（`:98`）。</summary>
        public const string Pray = "pray";
        /// <summary>**职责**（星界军）：`一次性能力；可由其他卡牌效果"装填"再次使用`（规则书 `:181`）。
        /// ⚠️ 规则书**没说是本局一次还是每回合一次**（这一条**仍然没查清**）。
        ///
        /// <para>🔴 **2026-10-14 就地订正（铁律 5，账 `A1774`）**：本行原来后半句写着
        /// 「**`Duty:` 在卡池里 0 张**（方括号是我们数据层的占位）」—— **两个口径都不是 0**，
        /// 而且那句话把**两种写法**混成了一句（铁律 5·c：一个值 ≠ 全部情况）。现读三个口径：
        ///   · 🔴 **原版真值 24 张**：`d:/2/远端缓存_旧profile_1013/导出/cards_1195_2022时代.json`
        ///     （1195 张卡 SO 的 `CardTraits`）里挂 `duty`（`_trait`=1220）的**恰好 24 张**
        ///     —— 判据 → `资料/普查产出_第二十七会话/A1748_原版trait真值.md` §1⑤/§5；
        ///   · **我们卡池 `keywords` 带 `duty` 的 23 张**（现读 `cards_engine.json` 1126 张）；
        ///   · **`desc` 里印着 `Duty:` 前缀的 18 张**（那 23 张里有 5 张卡面正文没带前缀 ——
        ///     `AM5` / `AM11` / `AM16` / `AM23` / `AM_Hektor_Thenmann`）。
        /// ⚠️ **唯一成立的那半句**是「**方括号形态 `[Duty]` 在卡池里 0 张**」—— 那是**本工程数据层的
        ///     图标占位写法**，原版卡面不存在（出处 → `资料/历史/阵营推进_批次记录_0913-14.md:279`），
        ///     ⇒ 「`[Duty]` 0 张」**不是缺陷**，⛔ 别拿它推「Duty 没卡用」。
        /// **错因没查清**（一句话被压缩成了另一种写法）；可确定的是**不是数据侧漏抄** ——
        /// 那 18 张的 `Duty:` 正文一直就在 `desc` 里。</para></summary>
        public const string Duty = "duty";
        /// <summary>**典籍**（极限战士）：`你的能量为 0 时触发效果`（规则书 `:175`）。
        ///
        /// 🆕 2026-09-14 A4 批 4 补上这个常量 —— 原来它**只作为一个字面量**住在
        /// <see cref="Implemented"/> 里（`"codex"`），<see cref="CardDef.RoutableTriggers"/> 里
        /// **没有它** ⇒ `TriggerOps("codex")` **恒为 null**（正文压根没被收）。
        /// 见 `资料/战术卡剩余7条_语义查证.md` §八。</summary>
        public const string Codex = "codex";
        /// <summary>**灵魂石能力**（灵族 SaimHann）：卡面 `N [Spirit Stone]: 正文`。
        ///
        /// 🆕 2026-09-16 立这个常量：原来这个规范名只以**字面量** `"spiritstone"` 出现在别名表里
        /// （`KeywordTable.Parse` 那张表），判据散着写。现在收成一处。
        /// **原版出处**：`AbilityTrigger.UseSpiritStone = 600`（`AbilityTrigger.cs:71`）+
        /// 判据方法 `RawCardScript.UsesSpiritStone()`（`:668`）；卡面这一族收在
        /// `CardDef.SpiritOps`（`CollectSpiritOps`），**不进 `TriggerOps`**（它没有 `关键词:` 那种头）。
        /// ⚠️ 触发这一族**不付费**（原版触发路径不查余额、不扣石），见 `EffectResolver.ResolveSpiritAbilityForced`。
        /// ⚠️ 它**不是**「已实现关键词」表里的成员（`Implemented` 只管卡面裸写那种）。</summary>
        public const string SpiritStone = "spiritstone";
        /// <summary>**起义**（基因窃取者）：`本单位之后部署的部队，在其部署当回合触发能力`（规则书 `:222`）。</summary>
        public const string Uprising = "uprising";
        /// <summary>**传送**（暗黑天使）：`当回合从牌库抽到即打出时触发能力`（规则书 `:219`）。</summary>
        public const string Teleport = "teleport";
        /// <summary>**激励**（帝皇之子）：`被战术选中时、结算前：触发能力`（规则书 `:212`）。</summary>
        public const string Stimulation = "stimulation";
        /// <summary>**伏击**（基因窃取者）：`面朝下打出；下次回合前若被伤害：翻开无效果；若未被伤害：翻开并触发效果`（规则书 `:166`）。</summary>
        public const string Ambush = "ambush";

        /// <summary>🔴 🆕 2026-10-21（引擎线 `T03·b` · 回合流程残余）：**「花光法力」触发**
        /// （原版 `AbilityTrigger.SpentAllMana = 641`，`Assembly-CSharp/AbilityTrigger.cs:77`）。
        ///
        /// **判据（全量反编译，逐句）**：
        ///   · **触发点** = `PlayerManager__UseNormalEnergy.c:100-124` —— **任何**一次
        ///     「正常法力」支出（`amount &gt; 0`）之后，若 `unusedMana` **恰好变成 0**，
        ///     就对**双方督军**各调一次 `CardScript__TriggerSpentAllMana`；
        ///     `actingCard` = **花钱那一方的督军**（见下面 `RuleCore.SpendNormalMana` 的实现）。
        ///   · **唯一的法力出口** = `PlayerManager__UseMana.c:97`（`ManaType.Normal` 那一支）
        ///     ⇒ 出牌（`BattleManager__PayCardCost.c:27`）· 主动技能 / 誓约
        ///     （`PayActiveAbilityCostOath.c:27` / `PayCardPlayedCostOath.c:22`）· 维护费
        ///     （`PlayerManager__TurnStart.c:110`）**全部**经过它。
        ///     ⚠️ 灵魂石（`ManaType.SpiritStone = 5`）**不走**这条路 ⇒ **花光灵魂石不触发**。
        ///   · **投递** = `CardScript__TriggerSpentAllMana.c:24-28` → `RawCardScript.OnTrigger(0x281 = 641)`。
        ///
        /// ⚠️ 今天**全池 0 张卡**有这条触发（`cards_raw.json` 1,351 张里 `trigger == 641` 只有
        ///    `Factories Overdrive` 两张 ability，而它是**战役附魔**、不在我们 1127 张池内）
        /// ⇒ **休眠机制**；照铁律 11 先做完（卡池张数只决定先后，不决定做不做）。
        /// ⚠️ 卡面写法按原版枚举名 `SpentAllMana:`（无空格）。⛔ 别加 `Spent all mana:` 之类
        /// 「看着更自然」的别名 —— 没有任何卡面证据，那就是发明一个词。
        /// </summary>
        public const string SpentAllMana = "spentallmana";

        /// <summary>🆕 2026-10-19（战斗线 `T21` 缺口 B）：**附魔卡被触发**
        /// （原版 `AbilityTrigger.TriggerEnchantment = 500`，`dump.cs:20298`）。
        ///
        /// **它不是卡面 trait** —— 是原版 `RawCardScript.TriggerAbilities` 的 **trigger id 名**
        /// （`CardScript__AddEffect.c:776-792` 的 case 8 → `Enchantments.GetMarkOfChaos(...)`
        /// → `RawCardScript__TriggerEnchantment.c:7-13` → `TriggerAbilities(附魔卡, 500)`）。
        /// 放进这张表是因为 `BattleEvent.Keyword` 那一格装的就是「触发这一下的是哪条 trigger」
        /// （`FireTriggerAt` 的 `ctx.Emit(..., keyword: keyword, …)`），而表现层 `VfxMap` 要按它
        /// 做 keyword-aware 归口 —— 比对的另一侧是 `CardDef.CardAnimTime.TriggerName`（**同一套枚举名**）。
        ///
        /// ⚠️ `PlayTraitPulse` / `PlayTraitParticles` 会把它当 trait 键查一次 —— 查不到是**预期**的
        /// （单位身上没有这条 trait），只会在日志里说一次，不是静默失败。</summary>
        public const string TriggerEnchantment = "TriggerEnchantment";

        /// <summary>
        /// **伴生 X**（`Companion X`，2026-09-13 A2）：**从手牌打出时，可打出至多 X 张其伴生部队**
        /// （规则书 `:176`）。
        ///
        /// 卡面写法是 `Companion N: &lt;部队名&gt;`（`Companion 2: Missile Drone` /
        /// `Companion 1: Gun Drone` / `Companion 2: Guardian Drone` …），
        /// ⚠️ **名字有时只在 `desc` 里**（`Enforcer Battlesuit` 的 `keywords` 只有裸 `Companion`，
        ///    数字和名字都在 `desc`）⇒ <see cref="CompanionName"/> 两个来源都扫。
        /// ⚠️ 实测只有 7 张（TauEmpire 一族）。
        /// </summary>
        public const string Companion = "companion";

        /// <summary>
        /// 🆕 2026-10-18（`W4` 整改 · 审查问题 6）：**`jam`（干扰）** ——
        /// 原版 `DefinedTrait.jam = 130`（`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:13`，
        /// 十进制 **130** = 反编译里那个 `0x82`）。同一句也早已记在 `BattleContext` 里那条 `jam = 130` 的注
        /// （「`jam` = `DefinedTrait.jam = 130`。**不建模**：全池 0 张卡提到它」）。
        ///
        /// **为什么现在要认它**：`RuleCore.HandEffectExpired` 那条**原版判据**
        /// （`PlayerHand__UpdateCardEffects.c:235`：`extrinsic &amp;&amp; HasCurrentTrait(施放者, 0x82)` ⇒ 摘）
        /// 没有这个词就**恒假 = 死代码**（不认 = 不说实话）。⇒ 照 `Ecstasy` / `Talent` 那两族先例，
        /// 先把「认得出」这一层补上（`KeywordTable.Prefixes` 里登记），**机制那一半**在
        /// `HandEffectExpired`。
        ///
        /// ⚠️ **前缀撞车已核（审查列的那条存疑）**：`Prefixes` 表里**没有任何**以 `j` 开头的条目
        /// ⇒ 不会抢先吃掉别人；反过来查了卡池（1126 张全文扫 `jam` 词根，只有一张战术卡
        /// **名字**叫 `Jammed Communications`，**没有任何一张**卡带 `jam` 词条）
        /// ⇒ 加它**不改动任何现有解析结果**。
        /// ⚠️ **没有进 `Implemented`**：全池 0 张卡带着它 ⇒ 不把它报成「已实现关键词」。🆕 2026-10-26（第 4 轮 `F3` · 任务 R3）**状态侧的整个组合口已补**：`UnitState.ApplyJam()`（照 `CardScript.ReactToUnitJammed` 的 ①②③④⑤ 逐句搬）+ `UnitState.RemoveAllAppliedEffectsForJam()` + `UnitState.RemoveExtrinsicEffectsFrom(卡名)`；
        /// 驱动侧（`ResolveJamUnit` / `BroadcastUnitJammed`）属 `F2`，已写改动请求（R3-F2）。
        /// </summary>
        public const string Jam = "jam"; public const string Courtesy = "courtesy"; public const string Relentless = "relentless"; public const string TriggerOnceIfBoardCriteria = "triggeronceifboardcriteria";

        /// <summary>
        /// 🆕 **2026-10-26（完全复刻 · 第 4 轮 · 执行代理 `F3` · 任务 R4）：**安魂**（`requiem`）
        /// —— 原版 `DefinedTrait.requiem = 760`**（`dump.cs` 的 `DefinedTrait` 段；
        /// 反编译里写作 `0x2f8`；消费者 `CardScript.HasCurrentTrait(requiem)`，见 `Data/SimpleAI.cs:167` 那条注）。
        ///
        /// **为什么这一格以前不存在**：`requiem` 的**触发号**早就有了
        /// （`CardDef` 那张 `trigger 名 → 号` 表里 `{"Requiem", 430}` / `{"OtherCardRequiem", 435}`，
        /// 见 `RuleCore` 的 `UseAlternative` 族），但**卡面词**一直没登记 ⇒ 卡数据里写 `Requiem`
        /// 会被 `Normalize` 判成 null、被构造函数**静默丢弃**（本工程红线：
        /// 与 `noncombatant` / `unstunnable` / `dropPod` 当年那个缺口**逐字同形**）。
        ///
        /// **语义（两层，别混）**：
        ///   · **卡面词**（本常量）= 「这张牌带 `requiem` 这个 trait」—— 它**只是资格**；
        ///   · **触发**（`AbilityTrigger.Requiem = 430`）= **自己**被 `ResolveTriggerRequiem` 触发时的号；
        ///     别的单位被触发时发给全场（含双方手牌、除自己）的是 **435 `OtherCardRequiem`**
        ///     （`BattleManagerSupport__BroadcastUnitRequiem.c:25/:31-34` + `CardScript__TriggerOtherCardRequiem.c:14`）。
        ///     🔴 **430 ≠ 435**（与 `220 Sacrifice` / `225 OtherCardSacrifice` 同一族、同一坑）。
        ///
        /// **入口那条闸**（`BattleManager__ResolveTriggerRequiem.c:29` 现读）：
        /// `if (targetCard != null &amp;&amp; !CardScript.IsInPlayOrDying(targetCard)) ⇒ FinishResolvingAction; return`
        /// —— **不满足 `IsInPlayOrDying` 就什么都不做**（`ResolveTriggerSacrifice.c` 同一句）。
        /// ✅ **2026-10-30（`B100_F4`）就地订正（铁律 5）**：这条闸**早就搬进来了** —— 原文「我们那一侧（`RuleCore.UseAlternative` 族）**尚未搬这条闸** ⇒ 属 `F1`」**已过期**：入口 = `RuleCore.ResolveTriggerRequiem`（`RuleCore.cs:14340`，函数体第一句就是上面那条 `IsUnitInPlayOrDying` 闸），接线 = `RuleCorePartial_B99E8.cs:76`。
        ///
        /// **可达性（如实记）**：全池 **0 张**卡带它（`cards_engine.json` 全文扫 `requiem` 0 命中；
        /// `Data/SimpleAI.cs:174-175` 也记着同一读数）⇒ 休眠机制，按铁律 11 先补「认得出」这一层。
        /// ✅ **2026-10-30（`B100_F4`）：本词现已在 <see cref="Implemented"/> 里**（那一栏的判据 =「那个时机**真的有人读它**」—— 入口已接，见上），
        /// 同时进了 <see cref="RoutableTriggers"/> / <see cref="BodyKeywords"/>（否则 `Requiem:` 的正文**永远收不下来**、430 支只发事件不结算）—— 原文「入口还没接 ⇒ 今天不冒充已实现」**已过期**。
        /// </summary>
        public const string Requiem = "requiem";

        /// <summary>
        /// **虫群**（`Swarm`，2026-09-13 A2）：**打出在同名部队左侧时合并**（置于其下、攻击生命相加）。
        ///
        /// 规则书 `:216`。语义照原版反编译 `decomp_out/CardScript__ResolveCardPlayed.c`：
        ///   · 只看**右边的紧邻格**（`BattleManager.GetAdjacentUnitRight`）—— 不是全盘找同名；
        ///   · 判据是**卡名全等**（`System_String__op_Equality`）；
        ///   · 合并走 `BattleManager.AddExecuteSwarm`，**位置在召唤触发之后**
        ///     （同一个函数里 `ResolveUnitSummoned` 在前）⇒ 新来那张自己的 `Rally` 照常触发。
        /// 🔴 **卡面核对：真带这个关键词的是 11 张**（另 2 张只是在正文里提到它 ——
        ///    `Norn Emissary` 卡面只印 `Armour 1. Blast 3.`；`Swarming Masses` 是战术卡。
        ///    OCR 把「提到」当成了「拥有」，见 §一之三·候选 E）。
        /// </summary>
        public const string Swarm = "swarm";

        /// <summary>
        /// **突触**（`Synapse`，2026-09-13 A2）：**被友方战术选中时，对相邻部队/单位重复效果**。
        ///
        /// 规则书 `:217`。五条语义照原版反编译
        /// （`decomp_out/CardScript__TargetedSpellPlayed.c:55-75`），逐条写在
        /// `EffectResolver.PlayTactic` 的调用点 + `RepeatTacticOnAdjacent` 上。
        /// 要点：**只有友方战术**（施放者与目标同一方）· 相邻用 `BoardSpec.AdjacentSlots` ·
        /// 邻居要**再过一次这张战术自己的目标筛选**（`IsLegalPick`）· 然后**把这张战术再跑一遍**。
        ///
        /// 🔴 **原版没有 `CardTraitSynapse`** —— 它走的是硬编码机制路线
        /// （`DefinedTrait:113` + `AbilityTrigger:74-75` + `CardScript.synapseCard`），
        /// 和 `swarm` 一样（`CardTrait` 的子类只有 Duty/Ferocity/Oath 三个）。
        /// 🔴 **卡面核对：真带这个关键词的是 13 张**（OCR 多算 1 张，见 §一之三·候选 E）。
        /// </summary>
        public const string Synapse = "synapse";

        /// <summary>
        /// **潮涌 X**（`Tide X`，2026-09-13 A2）：**从手牌打出时，本回合可再打出 X 张复制**
        /// （费用与首张相同）。
        ///
        /// 规则书 `:220` + 英文原版 `:369`。⚠️ **复制品是临时卡** —— 规则书 `:229` 把
        /// 「带潮涌的复制」与天赋/伴生**并列**，回合结束未打出即从游戏中移除 ⇒ 每张都要
        /// `MarkEphemeral`（**卡面没印 `Ephemeral`**，不标就会赖在手里）。
        /// ⚠️ 它**没有卡面正文**（卡上只印 `Tide 2` 这种）⇒ 不进 `RoutableTriggers`。
        /// 🔴 **取值口径**：X 在关键词后面（`Tide 1` / `Tide 2` …），用 `KwValue` 读。
        /// </summary>
        public const string Tide = "tide";

        /// <summary>
        /// **残骸**（`Remnant`，2026-09-13 A2）：**本部队死亡时翻面表示残骸；残骸受伤害或
        /// 控制者回合结束时被摧毁**（规则书 `:203`）。
        ///
        /// 原版出处：残骸在场上是一个**独立的 3D 体**
        /// （`BattleCardUI.CreateRemnantBody` / `DestroyRemnantBody` / `RemnantBody3D`、
        /// `BattleManager.AddTransformIntoRemnant` / `AddTransformFromRemnant`），
        /// 而且**算「场上」** —— `BattleManager.GetEnemyMinionsAndRemnantInPlay` 拿它当目标候选。
        ///
        /// 我们这边 = `UnitState.IsRemnant`（留在格位、攻 0、1 血、挨一下就碎）。
        /// 配套：`RuleCore.CleanupDeaths`（翻面 / 残骸被摧毁）、`RuleCore.EndTurn`（回合结束摧毁）、
        /// `EffectResolver.DoReanimate`（**从场上的残骸翻回来** —— 卡面全写
        /// `Reanimate a friendly Remnant`，见那 16 张）。
        /// 🔴 卡面核对：**28 张**真带这个词（OCR 表把「提到」也算上了，见关键词频次表的口径）。
        /// </summary>
        public const string Remnant = "remnant";

        // ==================================================================
        //  🆕 2026-10-21（账 `A1566` ≡ `A1395①`）：**两个「触发 id」关键词搬进本表**
        // ==================================================================
        //  这两件原来**暂住在 `RuleCore`**（写手当时拿不到本文件）⇒ 本笔按 `A1395` 的
        //  hand-off「整笔一次做完，⛔ 别只挪一半（会留下两份定义，铁律 6）」搬过来：
        //    · `RuleCore.LandingKeyword`（`const string = "landing"`）—— **已删**；
        //    · `RuleCore.AboutToAttackKeyword`（`const string = "abouttoattack"`）—— **已删**。
        //  所有读点（`RuleCore.OpenDropPod` / `TryCancelAttackByOwnAboutToAttack` /
        //  `DeclareAttack`）现在一律引用本表的常量。

        /// <summary>
        /// **`landing`（空投舱「开舱」）** —— **原版是【两个】东西，数值也不同，⛔ 别混**：
        ///   · **触发 id** = `AbilityTrigger.Landing = 440`
        ///     （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/AbilityTrigger.cs:55`；反编译里写作 `0x1b8`）；
        ///   · **trait** = `DefinedTrait.landing = 770`
        ///     （`DefinedTrait.cs:77`；反编译里写作 `0x302`）—— 卡面印的那个**裸词**。
        ///   我们引擎里**只有一份表示**（`UnitState` 的 `_keywords`）⇒ 两者共用这一个常量。
        ///
        /// **原版在哪读它**（`BattleManager._ResolveAttack_d__438__MoveNext.c:339-379`，VA 逐条读过）：
        ///   出手之后 `RemoveDropPod(card, 0)`，然后 **`HasDefaultTrait(0x302)`**：
        ///     · **不带** `landing` ⇒ 协程挂起一帧（等开舱动画）后**照常打**；
        ///     · **带** `landing` ⇒ `CancelAttack` + 两次 `ClearPendingDamage`（双方）
        ///       + `OnTrigger(0x1b8)` ⇒ `FinishResolvingAction`，**这一下不打**。
        ///   另一处 = `CardScript__OnTurnStart.c:102/108/263-266`（本方回合开始开舱）。
        ///
        /// **我们这边的落点**：<see cref="RuleCore.OpenDropPod"/> —— 它摘掉 `DropPod` 之后
        ///   调 `FireTriggerAlways(…, Landing, …)`（原版 `OnTrigger(0x1b8)` 是**直接调**的，
        ///   「这张卡有没有那条 ability」不影响它被发出来）。
        ///   ✅ **2026-10-12（账 `A1617`）「取消这一记」也做完了**（`W2` 落地 · `RuleEngineTest.Run` 5246/5246 全绿）：
        ///   · **位置** = **扣配额 / 现身 / 失去伪装之后**（原版那一跳在协程 `yield` 之后 ⇒
        ///     与 `abouttoabouttoattack` 那条**相反**）；
        ///   · **闸 = 「这一次真的开了舱没有」**（`RuleCore.OpenDropPod` 改返回 `bool`）——
        ///     原版那两跳在**同一个 `has dropPod` 分支**里 ⇒ **只带 `landing`、不带 `dropPod` 的卡照常打**；
        ///   · 🔴 **「取消」不是终点**（**2026-10-26 订正（B9 `A1`）**）：原版 `:428` 紧接着压了一条
        ///     `AddAttackContinuationAction`（`BattleActionType.attack`）⇒ **这一记会补打**。
        ///     ⛔ 旧口径「最小档 = `return RuleCodes.OK`、不落任何伤害」**已作废**；
        ///     现在**不早退**、照常把这一记打出去（净效果 = **一次攻击**，不是零次）。
        ///   落点 = `RuleCore.DeclareAttack` 里 `openedPod` 那一段（判据全文在那儿）；
        ///   ⚠️ 今天全池 **0 张**卡带 `landing` ⇒ 不可观测（铁律 11：不是「不做」）。
        ///
        /// **为什么必须登记进 `Prefixes` / `RoutableTriggers` / `BodyKeywords` / `Implemented`**：
        ///   · `Prefixes` 没有 ⇒ `Normalize` 返回 null ⇒ `CardDef` 构造函数**静默丢弃**
        ///     卡面写的 `Landing`（本工程「不许静默失败」红线）；
        ///   · `RoutableTriggers` 没有 ⇒ `AddTriggerOp` 拒收 ⇒ `Landing: &lt;正文&gt;` 的正文
        ///     **一条都收不到**，`FireTriggerAlways` **必走「没正文」那一支**；
        ///   · `BodyKeywords` 没有 ⇒ `StartsAnotherThing` 不停句 ⇒
        ///     `Rally: … . Landing: …` 那种卡面会被 `Rally` **静默吞并**；
        ///   · `Implemented` 没有 ⇒ `When a friendly unit triggers Landing, …` 这类
        ///     **监听卡注册不上**（`Core/WhenEvent.cs` 那道 Requires-`Implemented` 闸）
        ///     —— 那正是 `A1395` 追加要求的那一条。
        /// ⚠️ **可达性**：全池 1126 张 **0 张**卡提到它（`cards_engine.json` 整条记录文本扫
        ///   `landing` **0 命中**，2026-10-21 现读）⇒ 补的是「原版有、我们缺」这一层（铁律 11）。
        /// </summary>
        public const string Landing = "landing";

        /// <summary>
        /// **`abouttoattack`（「即将攻击」那一刻触发的那条能力）** —— 原版
        /// `AbilityTrigger.AboutToAttack = 280`
        /// （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/AbilityTrigger.cs:44`；反编译里写作 `0x118`）。
        ///
        /// **原版在哪读它**：`BattleManager._ResolveAttack_d__438__MoveNext.c:1310`
        ///   → `CheckIfAbilityCancelsAttack.c:7` → `HasCancelAttackEffect(攻方, 攻方, 原目标)`
        ///   ⇒ 命中就 `:1313-1368` 取消这一记、**一个伤害点都不出**。
        ///   ⚠️ **原版那一族真正的载体是「攻方身上的【附魔卡】」**，而我们引擎**没有附魔层**
        ///   ⇒ 我们落的是**语义等价的那一半**（攻方自己的 `AboutToAttack` 能力 ⇒ 取消），
        ///   如实标着（全文 → <see cref="RuleCore.TryCancelAttackByOwnAboutToAttack"/>）。
        ///
        /// **我们这边的落点**：`RuleCore.DeclareAttack` 里那句
        ///   `if (!forced &amp;&amp; TryCancelAttackByOwnAboutToAttack(…)) return RuleCodes.OK;`
        ///   （位置 = `IsValidTarget` 之后、**消耗攻击那两行之前**）。
        ///
        /// ⚠️ **卡面有【两种拼法】，两个都要登记**（漏一个 ⇒ 那一种写法被静默丢掉）：
        ///   · 连写 `AboutToAttack: &lt;正文&gt;` —— **本常量**；
        ///   · 带空格 `About To Attack: &lt;正文&gt;` —— <see cref="AboutToAttackSpaced"/>。
        ///   `Normalize`（前缀匹配）把两种都归到本常量（`Prefixes` 两条），
        ///   而 `AddTriggerOp` 的 head 是**原文**、`IsBodyKeywordHead` 也**不归一**
        ///   ⇒ `RoutableTriggers` / `BodyKeywords` 里**两种拼法都得列**。
        /// ⚠️ **可达性**：全池 1126 张 **0 张**卡提到它（扫 `abouttoattack` / `about to attack`
        ///   各 **0 命中**，2026-10-21 现读）⇒ 同 <see cref="Landing"/>，补的是缺的那一层。
        /// </summary>
        public const string AboutToAttack = "abouttoattack";

        /// <summary>
        /// **`abouttoattack` 的另一种拼法** —— 卡面那种**带空格**的写法
        /// （`About To Attack: &lt;正文&gt;`，见 <see cref="AboutToAttack"/> 的 doc）。
        ///
        /// 🔴 **它不是一个独立关键词**，只是同一个词的第二种拼法 —— `Normalize` 会把它
        ///   归并到 <see cref="AboutToAttack"/>（`Prefixes` 里那两条指向同一个常量）。
        ///   它**必须也出现在 `RoutableTriggers` / `BodyKeywords`** 的原因：
        ///   `CardDef.AddTriggerOp` 拿的是**原文小写**的 head（不走 `Normalize`），
        ///   `IsBodyKeywordHead` 也是**整词精确等值** ⇒ 只登记连写那一种的话，
        ///   带空格的卡面**收不到正文、也不会断句**（两条都是静默的）。
        /// ⚠️ **不进 `Implemented`**：`Implemented` 那一栏存的是 `Normalize` 出来的
        ///   **规范键**（`_keywords` 的键），两种拼法到那一层都已经是
        ///   <see cref="AboutToAttack"/> ⇒ 多列一个只会让「未实现关键词」那张单多出噪声。
        /// </summary>
        public const string AboutToAttackSpaced = "about to attack";

        /// <summary>本版**真正生效**的关键词。其余关键词会被解析出来但并不参与结算 —— 见 <see cref="RuleCore.UnimplementedKeywords"/>。</summary>
        public static readonly HashSet<string> Implemented = new HashSet<string>
        {
            Vanguard, Stealth, Flying, Armour, Shield, Dodge,
            // 🆕 2026-10-24（引擎线 `N1`）：**`giantkiller`（`DefinedTrait.giantKiller = 340`）**
            //   —— 机制本笔建（落点 = `RuleCore.IsValidTarget`，拒码 = `ErrAttackGiantKiller`；
            //   语义/判据/池内 0 张 → `GiantKiller` 常量的 doc，⛔ 别在这里抄第二份）。
            //   进这一栏的判据 = 「那个时机**真的有人读它**」（同 `unstoppable` / `noncombatant`）。
            GiantKiller,
            // 🆕 2026-10-08（`A1077`）：**`Dodge` 也进了这一栏** —— 结算侧真读了它
            //   （`RuleCore.DamageAfterReduction` + `RuleCore.ApplyDamage`，与 `Shield` 同形）。
            //   语义、判据、全池张数见 <see cref="KeywordTable.Dodge"/> 的注释，别在这里抄第二份。
            // 这两个也有真实结算，只是不体现在 UnitState 的字段上：
            //   CantAttack → IsValidTarget / DeclareAttack 里直接拒绝
            //   LongRange  → 远程攻击免反击
            CantAttack, LongRange,
            // 🆕 2026-10-20（`A947` 收口）：**非战斗人员（trait 880）**
            //   —— 与 `CantAttack` **走同一个查询口**（`RuleCore.AttackBannedByTraits`，
            //   判据 = 原版 `CanAttackNow.c:25/:27` 两道禁令在同一个方法体里）
            //   ⇒ 机制上等价于 `CantAttack`，所以一并算「已实现」（否则带它的卡会被
            //   误报成未实现关键词、卡面白打一个 `*`）。全池今天 0 张卡带它。
            RuleCore.Noncombatant,
            // 🆕 2026-10-09（第九会话）：**`unstunnable`（晕不了，trait 250）** —— 机制由 `A1134` 建起来
            //   （共用判定口 `RuleCore.StunBlockedByTraits`，判据 = 原版 `CardScript__Stun.c:46-47`）。
            //   ⚠️ 不登记在这一栏 ⇒ 卡面会白打一个 `*`、`UnimplementedKeywords` 会多报一条。
            //   判据与全池张数见 `RuleCore.Unstunnable` 的注释。全池今天 **0 张卡**带它。
            RuleCore.Unstunnable,
            // 🆕 2026-10-20（`W58` · 审查 `P2-6` 收口）：**`sentinel`（哨兵，trait 670）·
            //   `berzerk`（狂暴，trait 360）· `maintenance`（维护费，trait 370）**。
            //   机制本批已建（三个常量的判据与落点 → `RuleCore.Sentinel` / `Berzerk` / `Maintenance`
            //   的 doc，⛔ 别在这里抄第二份），进这一栏的判据 = 「**那个时机真的有人读它**」
            //   （与 `Sacrifice` / `DropPod` / `Unstoppable` 同一把尺子，⛔ 不是承诺书）：
            //     · `sentinel`    → `RuleCore.HasSentinelInPlay`（`u.Has(Sentinel)`）→ 回合开始抽牌闸；
            //     · `berzerk`     → `RuleCore.PendingBerzerkUnits`（`u.Has(Berzerk)`）→ 回合结束强制攻击；
            //     · `maintenance` → `RuleCore.BeginTurn`（`mu.KwValue(Maintenance)`）→ 回合开始扣能量。
            //   ⚠️ **不登记在这一栏的代价**：卡面白打一个 `*`、`UnimplementedKeywords` 多报一条
            //      （同 `unstunnable`）；而 `Prefixes` 不登记则是**静默丢弃**（更糟，见那一节）。
            //   ⚠️ 今天全池 **0 张卡**在 `keywords` / `cardTraits` 里带这三个词
            //      （`cards_engine.json` 1127 张现扫；名字里含 `Sentinel` / `Berzerker` 的卡不算 ——
            //       卡名不走 `Normalize`）⇒ **不改动任何现有解析结果**。
            RuleCore.Sentinel, RuleCore.Berzerk, RuleCore.Maintenance,
            // 🆕 2026-10-15（接线批）：**`unstoppable`（不可阻挡，trait 180）** —— 机制本笔接上
            //   （`RuleCore.IsValidTarget` 里「无视 Vanguard」那句 `&&` 的第二个入口，
            //  判据 = 原版 `BattleManager__IsValidAttackTarget.c:149`）。
            //  ⚠️ 不登记在这一栏 ⇒ 卡面会白打一个 `*`、`UnimplementedKeywords` 会多报一条 ——
            //    而那个时机**真的有人读它**（判据成立），所以该进。全池今天 **0 张卡**带它。
            RuleCore.Unstoppable,
            // 触发类 + 主动技能：结算全部走 `RuleCore.FireUnitTrigger` / `UseAbility`。
            // ⚠️ 「关键词已实现」≠「这张卡的效果能跑」。
            // 🔴🔴 **2026-10-12（`A1618`）就地订正（铁律 5）**：本句原来写
            //    「效果文字解析不出来的，由 `CardDef.UnparsedEffects` 单独标出来（卡面照旧打 `*`）」
            //    —— **两头都不成立**：
            //      · **卡面那半**：原版卡的 `*` 走 `BattleDriver.UnimplementedNotes` →
            //        `EffectText.WillRunOps` + `OpHasMechanism`（**按卡类型问对的层**），
            //        **不是** `UnparsedEffects`（后者对原版卡恒为空，见它的 doc）。
            //      · **`UnparsedEffects` 那半**：它记的是「`EffectSpec`（**我们自定卡的封闭文法**）
            //        解不出」，拿它判原版卡 = **问错了层**（全池 122 处假阳性，见
            //        构造函数里 `A1618` 那一段的实测）。
            //    ⇒ 现在问「这一族关键词的正文会不会跑」用 `CardDef.BodyResolves`（唯一判据）。
            Rally, Strike, Slay, Backlash, Penitence, Ability,
            // 群体（2026-09-13 第三十四轮）：**近战攻击后**触发自己那条 `Mob:` 正文。
            // ⚠️ 原版还有「通知除攻击者外的所有卡」那一支（触发 645），**没做** —— 见 `Mob` 的注释。
            Mob,
            // 团（2026-09-13 第三十四轮）：和 `Mob` **成对**，差别只在**远程**。
            Regiment,
            // 不稳定 / 残忍（2026-09-13 第三十四轮）—— 都是「**在已有的时机点读一个关键词**」：
            //   · `Unstable` → `RuleCore.CleanupDeaths`（死亡时 1-3 随机伤害；**卡面没有正文**，纯规则）
            //   · `Cruelty`  → `RuleCore.Hurt`（**己方回合**、**敌方**挨打未死 → **己方**带该词的牌触发）
            // ⚠️ **`Ecstasy` 从这一栏搬走了** —— 2026-09-14 做掉，见下面那一段。
            Unstable, Cruelty,
            // ✅ **狂喜 X（2026-09-14 做掉，用户点名要求）**：`RuleCore.Hurt` 里读它 ——
            //    生命**降至 X 或以下且未死亡**时触发自己的 `Ecstasy:` 正文，**一辈子一次**
            //    （出处 `rule_core.gd:4438-4449` 的 `_ecstasy_fired` —— ⚠️ **那份 `.gd` 是我们自己的
            //    上一版复刻、旁证**）。阈值取自 `CardDef.EcstasyX`。
            Ecstasy,
            // ✅ **毁灭者（2026-09-14 做掉，用户点名要求）**：`RuleCore.IsValidTarget` 里读它 ——
            //    带 `destroyer` 的攻击者，在敌方还有**可被摧毁**的单位时**不能打 invulnerable 的目标**。
            //    出处 `rule_core.gd:4136-4147`（**旁证、非判据**；与 Vanguard 同构）。
            //    ⚠️ **不是** `WouldKill`（旧注释写「判据已现成」是错的）。
            Destroyer,
            // 🆕 2026-10-11（第十三会话）：**伤害模型上的三个 trait**
            //   —— 判据是「代码在那个时机真的读了/做了那件事」：
            //   · `Survivor`  → `RuleCore.EnoughPendingDamageToDie`（判死闸）·
            //     `RuleCore.CleanupDeaths` 的幸存者支路（消耗、留场、不进坟场）·
            //     `RuleCore.WouldKillByEntries`（预览）。判据全文见常量 doc。
            //   · `Poisoned`  → `RuleCore.EndTurn` 的毒支（自己这方回合末被摧毁）。
            //   · `Resistant` → 上面那条毒支的豁免（**只豁免毒**）。
            //   🔴 **2026-10-11（`W4`）`Bastion` 补进来了** —— 结算侧（`RuleCore.ApplyDamage`
            //     里「堡垒整份吃掉伤害 + 溢出打到生命」那一段）已落地 ⇒ 原来那句
            //     「⛔ 它不在这里：结算侧没做」的理由**不成立**了。判据与两条如实标着的细节
            //     （`deathType == combatAttacker` 的绕过、易伤那一份）见 <see cref="Bastion"/> 的 doc。
            //   · `Sacrifice` → `RuleCore.CleanupDeaths` 的幸存者支路（`TriggerSacrifice` 那一跳）。
            //   · `DropPod`   → `RuleCore.ApplyDamage` 的独立血池那一段。
            //     ⚠️ 后两个词的 **0xe6 / 470 两个 trait 今天全池 0 张卡带**（现扫）；
            //        登记依据 = 「那个时机真的有人读它」（铁律：`Implemented` 不是承诺书，
            //        是「有没有代码会读它」）—— 两个词**各自都有一条上面的落点**。
            Survivor, Poisoned, Resistant, Bastion, Sacrifice, DropPod, ConditionEval.Ward, ConditionEval.WardWb, ConditionEval.Tainted, KeywordTable.SummonRift, RuleCore.Coward, RuleCore.Precognition, Requiem,   // 🆕 2026-10-30（`B99_B1` · 调度台裁定）：末两词 = `coward`(190) · `precognition`(640)，判据与落点见 `Prefixes` 那一条 + `RuleCore.Coward` / `RuleCore.Precognition` 的 doc（`BattleManager__IsValidAttackTarget.c:203-211` / `:136-141`）。⚠️ 它们**有真执行分支**（两条攻击闸）⇒ 按 `B98_N3` 「原版有真执行分支就必须登记」的先例进本清单；`:8660` 那句「不补的 45 个」里原本列着这两词，已于同日划掉并注明理由。   // 🆕 2026-10-29（执行代理 `B98_N3`）：**末四词 = `ward`(140) · `wardWb`(145) · `tainted`(160) · `summonRift`(730)**。判据 = 原版**有真执行分支**（⛔ 原版**没有** `Implemented` 这种清单，它只是我们的脚手架）：① `ward`/`wardWb` = `EntityScript__get_isCurrentlyWarded.c`（`0x8c`∨`0x91`，全量只有 **4 个 `IsValid*Target`** 调用方）→ 落点 `EffectResolver.AddSide(stealthGate)` ＋ `RuleCore.CanUseAbilityTarget` ①；② `tainted` = `RawCardScript__IsValidActiveAbilityTarget.c:94-102` → 同函数 ③；③ `summonRift` = `BattleManager__IsValidActiveAbilityTarget.c:55-56`(0x2da) **＋ 攻击** `BattleManager__IsValidAttackTarget.c:211-213` → 同函数 ② ＋ `RuleCore.IsValidTarget` 的返回表达式（**本批补的攻击侧闸**）。⚠️ **结算层不挡是对的**（原版也不挡）：`AbilityLogic__GetTargets.c`（1,427 行）**0 处** `IsValidTarget` / `isCurrentlyWarded` ⇒ ward 只是「能否被点选」的谓词，效果池按 criteria 直取 —— 与 `ResolveTargets → AddSide(stealthGate:false)` **同形**。⚠️ 池内 **0 张**（`cards_engine.json` 1129 张现扫 `keywords`/`cardTraits`/`desc`/`descZh` 各 0 命中）⇒ 零行为变化。全文论证 → `资料/完全复刻/判据/B98_N2_ward与resolution.md` ＋ 报告 `B98_N3.md` §二/§三。⚠️ 写成行内块（铁律 18·b）：本文件在账里被引 70+ 处（多为「次要落点」、`--fix` 不管），⛔ 别新增行 ｜ 🆕 2026-10-30（`B100_F4`）：本行同时新增 `Requiem`（安魂 430）—— 判据 = 「那个时机**真的有人读它**」（入口 `RuleCore.ResolveTriggerRequiem`，`RuleCore.cs:14340`，第一句就是原版 `IsInPlayOrDying` 闸；接线 `RuleCorePartial_B99E8.cs:76`），与 `Sacrifice` / `DropPod` / `Unstoppable` 同一把尺子、⛔ 不是承诺书。⚠️ 全池 **0 张卡**带它（`cards_engine.json` v44 / 1129 张扫 `requiem` 0 命中）⇒ **零行为变化**，只是把「将来一有卡就白打一个 `*`」这个缺口提前堵上（铁律 11）。
            // ✅ **破坏（2026-09-14 登记，用户点名要求）**：机制**早就在跑**，只是判据走的是
            //    `subtype` 那一列（`CreatePool.MatchesKind(c,"sabotage")` + `ResolveAtTurn`），
            //    不是 `keywords`。⚠️ **登记依据 = subtype 那一列在那个时机真的被读了**，
            //    见 `Sabotage` 那个常量的注释。
            Sabotage,
            // 巧技（2026-09-13 A2）：**每次你打出战术时**触发自己那条正文。
            // 时机点在 `EffectResolver.PlayTactic` 末尾（效果结算 + 进弃牌堆之后，**我们挑的**）。
            Artifice,
            // 替代行动那一族（2026-09-13 A2）：`Duty` / `Pray` / `Ferocity` / `Agenda` ——
            // **花掉本单位一次行动**换一个效果（规则书 `:150`），走 `RuleCore.UseAlternative`。
            // 逐关键词的差别（部署当回合能不能动 / 一次性 / 洗回牌库）写在 `AlternativeActions` 上面那张表。
            // ⚠️ 以前这四条是**用自定的 `Ability:` 关键词近似的** —— 那条近似会让
            //    `When a friendly unit prays` 在放 Duty 时也响。现在拆开了，`Ability` 仍保留
            //    （有卡在用），但**两者不再互相冒充**。
            Duty, Pray, Ferocity, Agenda,
            // 虫群（2026-09-13 A2）：**打出在右侧同名部队旁边时合并**（攻击生命相加、新来的压在下面）。
            // 时机点在 `RuleCore.PlayCard` 末尾（召唤触发之后 —— 照原版同一函数里的先后）。
            // ⚠️ 它**没有卡面正文**（卡上只印裸关键词），所以不进 `RoutableTriggers`；
            //    但会广播 `When a friendly unit triggers Swarm`（那一族卡要它）。
            // 🔴 **第二十二会话（`A1395` 顺手订正 · 铁律 5）**：本句原来写着
            //    「广播走 `BroadcastKeywordEvent`（体无正文也能发），**不是** `FireTriggerAt`」——
            //    **已过期**。真值（现读 `RuleCore.TrySwarmMerge` 尾部那一段）：那一跳现在只调
            //    **一次** `RuleCore.FireTriggerAlways(Swarm)`，两支都在那一个口里 ——
            //    **没正文** ⇒ 发 `EvtKind.Trigger` ＋ `BroadcastWhen(Triggers(kw))`；
            //    **有正文** ⇒ 转发 `FireTriggerAt`（它有正文时**两件事都做**）。
            //    ⇒ **「不是 `FireTriggerAt`」这半句不成立**；「会广播」那一半**照旧成立**
            //    （那正是 `FireTriggerAlways` 存在的理由，判据 → 它的 doc，出处 `A1356`）。
            Swarm,
            // 突触（2026-09-13 A2）：**被友方战术选中时，对相邻单位把那张战术再跑一遍**。
            // 时机点在 `EffectResolver.PlayTactic`（效果之后、进弃牌堆之前 —— 照原版同一函数里的先后）。
            Synapse,
            // 起义（2026-09-13 A2）：**之后每部署一个部队时**触发自己那条 `Uprising:` 正文。
            // 时机点在 `RuleCore.PlayCard` —— 🔴 2026-10-29（B95_WRE 批 3）：原文「`ResolveDeploy` 之后、`Rally` 之前」**已作废**；按原版次序（`_ResolvePlayCardFromHand_d__447__MoveNext.c:1081` Rally → `:1426` 广播轮）本跳现在排在**最后的广播轮**（`ResolveFaithAbility`(605) 之后，与 `190/550` 同轮 —— 判据 `判据/B95_Rally闸_核查.md` §八·1 的 7d）。
            // ⚠️ 卡面**两种写法都有**：带前缀（`Neophyte Initiate` = `Uprising: Deal 1 damage…`，
            //    卡图核对过）和正文裸写（`Hybrid Metamorph` 的 OCR 掉了前缀）—— 后者走
            //    `CollectBareKeywordBody`。**裸写那种的正文归属是「本卡唯一的带正文关键词」**，
            //    所以 `Uprising` 必须在 `BodyKeywords` 里。
            Uprising,
            // 激励（2026-09-13 A2）：**被战术选中时、结算前**触发自己那条正文。
            // 时机点在 `EffectResolver.PlayTactic`（效果结算**之前** —— 规则书 `:212` 写死了「结算前」）。
            Stimulation,
            // 潮涌（2026-09-13 A2）：**从手牌打出时往手里塞 X 张复制**（本回合可打、回合末消失）。
            // 时机点在 `RuleCore.PlayCard`（部署之后、和别的部署钩子排在一起）。
            Tide,
            // 残骸（2026-09-13 A2）：**死亡时翻面留在格位上**；受伤害或控制者回合结束时被摧毁；
            // `reanimate` 从**场上的残骸**翻回来。落点：`RuleCore.CleanupDeaths`（翻面 / 被摧毁）·
            // `RuleCore.DestroyRemnants`（回合结束）· `EffectResolver.DoReanimate`（翻回来）。
            Remnant,
            // 🆕 2026-10-21（账 `A1566` ≡ `A1395①`）：**两个「触发 id」关键词** ——
            //   登记依据 = 「代码在那个时机真的读了/做了那件事」（与 `Sacrifice` / `DropPod`
            //   同一把尺子，⛔ 不是承诺书）：
            //     · `Landing`       → `RuleCore.OpenDropPod` 真的发那一跳（`FireTriggerAlways`）
            //                          + 它同时是 `DefinedTrait.landing = 770` 那个**卡面词**；
            //     · `AboutToAttack` → `RuleCore.TryCancelAttackByOwnAboutToAttack` 真的读它
            //                          （`DeclareAttack` 里那一句早就在跑，见 `A1258`）。
            //   ⚠️ **不进这一栏的代价**：`When a friendly unit triggers <词>, …` 这类监听卡
            //      **注册不上**（`WhenEvent.cs` 那道 `Implemented.Contains` 闸）——
            //      那是 `A1395` 追加要求的那一条。判据全文 → 两个常量的 doc。
            //   ⚠️ 全池今天 **0 张卡**带这两个词 ⇒ **不改动任何现有解析结果**（现读 0 命中）；
            //      ⛔ 别因为「今天没卡用」把它删掉（铁律 11）。
            Landing, AboutToAttack,
            // 传送（2026-09-13 A2）：**当回合从牌库抽到的**那张，打出来时触发自己那条 `Teleport:` 正文。
            // 判据 = `PlayerState.DrawnThisTurn`（`Draw` 记账、`PlayCard` 扣一份、`BeginTurn` 清零）。
            // ⚠️ 卡面**两种写法都有**：带前缀（`Teleport: Gain Vanguard and attack by itself`）和
            //    关键词条目里自带正文（`Deathwing Knight` 的 `keywords` 就是 `Teleport: …`）—— 后者
            //    `AddTriggerOp` 收得到（它扫 `keywords` 每一条）。裸写那种走 `CollectBareKeywordBody`。
            Teleport,
            // 伏击（2026-09-13 A2）：**面朝下打出**；挨到伤害就翻开（无效果），
            // 撑到控制者下个回合就翻开**并触发**自己那条 `Ambush:` 正文。
            Ambush,
            // 伴生（2026-09-13 A2）：**打出带 `Companion` 的卡时，按卡定义造一张伴生卡进手牌**
            // （`RuleCore.PlayCompanions`）。
            // 🔴 **2026-10-18（`W4` · 铁律 5 就地订正）**：这一格原来写的是
            //    「**从手牌打出时带出至多 X 张同名伴生部队**」+「原版是「**可**打出」（玩家选），
            //     我们**自动带满** —— 近似」—— **两句都不成立**：
            //    · 「从手牌带出」= 粉丝实体版规则书 `:176` 的说法，**那份不是官方文档**；
            //    · 原版（反编译）是**无条件造一张**（手牌满时 `SendToCemetery` 且**仍发**
            //      `BroadcastCardCreated`），**没有「玩家选」这一步**。
            //    **新判据** = 打出带 `Companion` 词条的卡（或 `companionCounter > 0` 的卡）时：
            //      按**卡定义**造一张新卡（带词条 ⇒ `rawCardData.relatedCard1`；不带 ⇒ 它自己的
            //      `rawCardData`）**放进手牌**，并把 `companionCounter = 源 − 1` 回填到新卡上
            //      形成**递归链**；**全程零移除、不上场、不读手牌**。
            //    出处：`CardScript__ProcessCompanion.c:26/29/35/70/74/85/88-89` ·
            //      `CardScript__ShouldTriggerCompanion.c:12-29` ·
            //      `BattleManager__AddNewCardToHand.c:65/:97` ·
            //      `BattleManager._ResolveCreateHandCard_d__512:135` ·
            //      `BattleManager__BroadcastCardCreated.c`。
            //    ⚠️ `N` 是**链长**不是张数（打一次给一张），见 `RuleCore.PlayCompanions` 的头注释。
            // ⚠️ 它**没有卡面正文**（`Companion 2: Missile Drone` 只是个名字）⇒ 不进 `RoutableTriggers`。
            Companion,

            // ---- 2026-09-13 第三十四轮：**名字挂在「未实现」名单上、其实早就有机制**的三个 ----
            // 派子代理逐条核了那 23 个「未实现」关键词的代码，查出这三个是**误报** ——
            // 机制一直在，只是**没登记进这个集合** ⇒ 名单多报 3 个、卡面还白打 `*`。
            // ⚠️ 判据是「**代码在那个时机真的读了/做了那件事**」——
            //    「`Prefixes` 认得出」和「`GivePayload` 能把它写进单位」**都不算**。
            /// <summary>典籍：**你的能量为 0 时**触发效果（规则书 `:175`）。
            /// 机制在 `EffectText` 的 `Codex:` 前缀分支（给后续 op 挂 `EnergyZero` 条件）
            /// + `EffectResolver` 的消费点（判结算瞬间能量 == 0）。自检里一直有一条在过。
            /// ⚠️ 2026-09-14 A4 批 4：常量搬去 <see cref="Codex"/>（`RoutableTriggers` 要引用它）。</summary>
            Codex,
            /// <summary>誓言：**部署时支付 X 能量以触发效果**（规则书 `:194`）。
            /// 实现成**付费前缀** `Oath N:`（`EffectText` 认它并记 `CostKind="oath"`，
            /// 结算层判够不够 —— 不够**整条不生效**、够则扣能量）。
            /// ⚠️ **只管效果句那一半**；单位「部署时」那一半没接。</summary>
            "oath",
            /// <summary>眩晕：**无法行动**。两条路都在 ——
            /// ① **效果** `Stun an enemy` → `EffectResolver.DoStun`（**挂 `stun` trait** + 广播）；
            /// ② **关键词授予**（`give X Stun` / 光环）→ `UnitState.AddKeyword`。**两处落到同一份表示**。
            /// 🔴 **2026-10-09（`A1116`）就地订正**：这一格原来写「①…（置 `IsStunned` + 广播）」
            ///    「②…`UnitState.AddKeyword("stun")` 里同步状态位（`:144`）」——
            ///    **两半都作废**：`IsStunned` 已改成 `stun` 关键词的**派生只读属性**，
            ///    没有什么「状态位」要同步（`DoStun` 当年**只写字段不挂关键词**，正是本件修的偏离）。
            /// 禁行动判在 `RuleCore.CanAttackNow` / `CanUseAbility` / `CanUseOathAbility` /
            /// `CanUseKeyword`（四道 `ErrStunned`）。
            /// ⚠️ **卡面上那 5 个 `Stun` 关键词是数据误抽**（从 `Deal 3 damage to an enemy and Stun it`
            ///    里抽出来的）：`Banshee Mask` / `Hektor Thenmann` / `Malicious Volleys` /
            ///    `Snakebite Grot` / `Toxic Bonfire`。见 `资料/阵营推进_清单与交接.md` §五。
            ///    🔴 **2026-10-09（`A1116`）现核（数据 + 危险性质都变了，别照旧读）**：
            ///      ① **数据那一半已经干净了** —— `cards_engine.json` 1126 张逐张扫 `keywords`，
            ///         带 `stun`/`blind` 的 **0 张**（上面这 5 张现在分别是 `[]` / `['Duty','Talent']`
            ///         / `[]` / `['Tide 1']` / `[]`）；
            ///      ② **「那个本身是死的」这句已经作废** —— 当年它死是因为结算读的是 `IsStunned`
            ///         **字段**、而卡面关键词只进 `_keywords`；现在 `IsStunned` **就是** `Has("stun")`
            ///         ⇒ 一旦数据再出现这种误抽，那个单位**真的会一上场就动不了**
            ///         （要到它自己回合末才被闸门摘掉，见 `UnitState.StunnedAtStartOfTurn`）。
            ///         ⇒ 这才是「单一表示」的代价，也是为什么数据侧要盯着这几张卡。</summary>
            Stun,
            /// <summary>天赋：**回合开始时在手牌中生成临时战术**（规则书 `:218`）。
            /// 实测 **80 个天赋名里 72 个在卡池里查得到同名卡**（全是 `tactic`，如 `Witchfire` /
            /// `Path of the Seer` / `Flickerjump`）⇒ 机制 = **去卡池找同名卡塞进手牌 + `MarkEphemeral`**，
            /// 结算在 `RuleCore.SpawnTalents`。
            /// ⚠️ 查不到同名卡的那 8 个会**如实打日志**（名单见 `CardDef.TalentName` 的注释），不静默。</summary>
            "talent",
            // 路标石（2026-09-13 第三十三轮）：死亡时给控制者 +1 灵魂石
            // —— 结算在 `RuleCore.KillUnit` 里（和 `Backlash` 同一个时机点上）。
            Waystone,

            // 🆕 **2026-10-26（执行代理 `B8_D` · 任务 2「关键词全集对账」）：`jam`（130）·
            //    `sneakattack`（20 `sneakAttack`）** —— 两个词**早就认得出**（`Prefixes` 里有）、
            //    机制**也早就在读**，只是**没登记进这一栏** ⇒ `UnimplementedKeywords()` 会多报两条
            //    （那正是本栏存在的意义：**这一栏 = 「本版会不会结算它」**）。
            //    判据 = 「**那个时机真的有人读它**」（与 `Sacrifice` / `DropPod` / `Unstoppable`
            //    同一把尺子，⛔ 不是承诺书）：
            //      · `jam`    → `ConditionEval.cs:501`（`u.Has(Jam)` ⇒ 该单位不能当主动能力目标）·
            //                   `EffectResolver.cs:11327`（带 jam 的施法者跳过）·
            //                   `RuleCore.cs:6022`（布场扫描跳过）· `RuleCore.cs:10458`
            //                   （`RemoveExtrinsicEffectsFrom` 那族按 jam 判来源）；
            //      · `sneakattack` → `CounterAttack.cs:49`（免反击）。
            //    ⚠️ **为什么这两个可以进、`terror` / `markOfChaos` 不行**：这一栏还被
            //      `BattleDriver` 拿去**过滤关键词外观**（`:27102/27111`）⇒ 隐藏 trait 放进来了
            //      会渲染一个**假徽章**。`Card_Trait/jam` = 「Jam」、`Card_Trait/sneak` =
            //      「Sneak Attack」**都有官方本地化条目**（= 卡面印得出）；而 `Card_Trait/terror`
            //      与 `markOfChaos` 在官方表里**不是这两张脸**（见各自 doc）⇒ 那两个仍然不进。
            //    ⚠️ 今天全池 **0 张卡**在 `keywords` 里带这两个词（`cards_engine.json` 1128 张现扫）
            //      ⇒ 本笔**不改动任何现有对局**，只是把「诊断单多报两条」关掉。
            Jam, SneakAttack,

            // ---- 2026-09-12 补的四个（都是战术卡高频载荷）----
            // 出处：**卡面 + 规则书**（⚠️ 规则书 = 粉丝实体版，只算**旁证**）；下面的**结算细节**
            // 照我们上一版 Godot 复刻：`rule_core.gd` 的 `_damage_unit:4406` / 部署段 `:2248`
            // —— ⚠️ **那是旁证、不是原版判据**（那份 `.gd` 是我们自己的复刻，见文件头）。
            // 🔑 **本段以下凡「裸引」`:NNNN` / `_函数名:NNNN` 的，都指那份 `.gd`** ——
            // 一律按「**我们当时是怎么写的**」读，**别当原版结论**。
            // ⚠️ 2026-10-18：那一批「**原版** `:NNNN`」字样已**逐处**改成「上一版复刻 `:NNNN`」
            //   （只在上述这个「行号 = gd 行号」的语境里改；对局里真·原版的引用不在此列）。
            // ⚠️ 2026-10-18 更正：本段原来把那些行号标成「**原版** `:2248`」—— 错因同文件头。
            /// <summary>侧翼：**打出当回合可以行动**（规则书 :187「打出当回合可攻击任意敌方部队」；
            /// :98「部署当回合不能行动，除非注明，如迅捷/侧翼/狂暴」）。
            /// 结算在 `UnitState` 构造里（部署时不解疲劳）。</summary>
            "flank",
            /// <summary>迅捷：同侧翼 —— 部署当回合不疲劳（上一版复刻 `:2248` 把两者写在一起）</summary>
            "fast",
            /// <summary>无敌：**免疫伤害，也不能被摧毁**（规则书 :190「无法被伤害或摧毁」；
            /// 上一版复刻 `_damage_unit:4414` 返回 0、摧毁分支 `:2833` 直接忽略）。</summary>
            "invulnerable",
            /// <summary>易伤 X：**受到伤害 +X**（上一版复刻 `_damage_unit:4418`：`actual += kw_val("vulnerable")`）。
            /// ⚠️ 名字容易看反 —— 它是**加伤**，不是减伤。</summary>
            "vulnerable",

            // ---- 2026-09-12 第二批：攻击时机上的五个（全是战术卡 `give` 的载荷）----
            // 都在 `RuleCore.DeclareAttack` 里，顺序照我们上一版复刻 `rule_core.gd` 的攻击段
            // （⚠️ **旁证、非原版判据**；⚠️ 2026-10-18 更正：原来写「照**原版** `rule_core.gd`」）
            /// <summary>星镖 X：**攻击伤害之前**先对目标追加 X 点（规则书 :207；上一版复刻 `:4285`）；
            /// 目标被这 X 点打死就跳过攻击伤害</summary>
            "shuriken",
            /// <summary>爆裂 X：攻击时对目标**相邻的敌方部队**造成 X 伤害（规则书 :170；上一版复刻 `:4348`）。
            /// 不溅射督军</summary>
            "blast",
            /// <summary>震荡：被本单位攻击的单位获得**眩晕**（规则书 :177；上一版复刻 `:4363`）</summary>
            "concussion",
            /// <summary>嗜血：每回合可攻击**至多 2 次**（规则书 :172；上一版复刻 `:4205`）。
            /// 实现在攻击配额那两处 —— **达到上限才疲劳**</summary>
            "bloodthirst",
            /// <summary>标记光 X：受到**远程**攻击伤害 +X，受远程伤害后移除全部标记光
            /// （规则书 :192；上一版复刻 `:4296` 一带）</summary>
            "markerlight",
            /// <summary>伪装：**攻击前**不能被敌方战术/效果选中（规则书 :173）。
            /// 选中拦截在 `EffectResolver.AddSide`；攻击后失去（`DeclareAttack`）</summary>
            "camouflage",

            // ---- 2026-09-12 第三批：战场事件系（每条都有规则书明文 + 原版实现位置）----
            /// <summary>猎杀标记：**可叠加**。带标记的敌方部队被摧毁时，对敌方督军造成 X 伤害、
            /// 治疗击杀者督军 X（X = 标记数）。规则书 :189；上一版复刻 `rule_core.gd:4562`（**旁证，非原版**）。</summary>
            "huntmark",
            /// <summary>黑暗契约：四种（鲜血/纵欲/命运/韧性），效果见规则书 :179（⚠️ 粉丝版，**旁证**）与
            /// 上一版复刻 `rule_core.gd:1655` 的 `DARK_PACT_FX`（**旁证，非原版**）。**变体记在 `PayloadOp.Variant`**</summary>
            DarkPact,
            /// <summary>兽群：场上每有 1 个友方部队 +1 近战 +1 远程（规则书 :195；
            /// 上一版复刻 `:4172` `field_attack`）。实现在 `RuleCore.FieldAttack`</summary>
            "pack",
            /// <summary>哨戒 X：被攻击时对攻击者先造成 X 伤害，「然后照常结算攻击」
            /// （规则书 :205；上一版复刻 `:4280`）。实现在 `DeclareAttack` 第 0 步</summary>
            "sentry",
            /// <summary>狙击：**远程**攻击会摧毁目标时，不承受反击伤害（规则书 :209；上一版复刻 `:4312`）</summary>
            "sniper",
            /// <summary>再生 X：每回合结束时治疗 X（规则书 :201；上一版复刻 `:4478`）。
            /// 实现在 `RuleCore.EndTurn`</summary>
            "regeneration",
            /// <summary>失明：期间**远程攻击力设为 0**（规则书 :166；上一版复刻 `:4212` 直接拒绝远程攻击）。
            /// 实现在 `RuleCore.FieldAttack`（数值层，原版 `EntityScript__get_CurrentRangeAttack.c:25-27`）
            /// + `RuleCore.EndTurn`（到期清）。
            /// 🔴 **2026-10-09（`A1116`/`A1121`）就地订正**：`IsBlind` 已改成本关键词的**派生只读属性**
            ///    （原版只有 trait `0x3cf` 一份表示），所以「到期清」现在有**两条**（都照原版）：
            ///    ① `UnitState.BlindedAtStartOfTurn` 那个闸门（原版 `OnTurnEnd.c:130-134`，**只废一个回合**）——
            ///       **这才是原版的机制**；② `UnitState.BlindTurnEnd`/`BlindOwner`（我们按卡面
            ///       `until your next turn` 实现的到期点，和①在正常局面下等价、保留着，见那两个字段的注释）。</summary>
            Blind,
            /// <summary>压制：无法执行**近战**攻击（规则书 :194；上一版复刻 `:4209` 直接拒绝近战）。
            /// ⚠️ 只禁近战 —— 远程照常</summary>
            "pindown",
            /// <summary>践踏：**溢出伤害**对目标相邻随机一个敌方单位造成（规则书 :213；
            /// 上一版复刻 `:4372` + `_stomp_splash:4489`）。实现在 `RuleCore.DeclareAttack`
            /// ⚠️ 只在**目标被打死**时才算「溢出」—— 没死就没有溢出</summary>
            "stomp",

            // ---- 🆕 2026-09-13 第三十二轮：临时（Ephemeral），98 张 ----
            /// <summary>
            /// 临时：**回合结束时若在手牌则移除**（规则书 `:183`），而且
            /// **「从游戏中移除（非弃置）」**（`:229`）—— 不进弃牌堆，进 `ctx.Removed`。
            ///
            /// ⚠️ **本关键词的机制和别人不一样**：它不是「一个单位身上的一条属性」，
            ///    而是**手牌里那张牌的处置规则** —— 所以结算**不在 `UnitState` 上**，
            ///    在 `RuleCore.EndTurn` 的 `SweepEphemeral` 段。
            ///
            /// ⚠️ **判据不只看这个关键词**：规则书 `:229` 点名的三族里，
            ///    伴生生成的部队与潮涌的复制**卡面并没有印 `Ephemeral`**
            ///    —— 它们靠**对局上的标记**（原版是 `BuffType.ephemeralCopy = 25`）。
            ///    ⇒ 两边都算，判据**只有一处**：`BattleContext.IsEphemeral`。
            ///
            /// ⚠️ **这个关键词只管自己**：`Talent`（生成临时战术）/ `Companion` / `Tide X`
            ///    三个**来源**还没做，它们生成的牌要自己调 `MarkEphemeral`。
            /// </summary>
            "ephemeral",
        };

        // 前缀匹配表 —— 顺序有意义：**多词变体必须排在单词前面**
        // （"can't attack" 要排在……其实前缀匹配下 "vanguard" 之类不会互相吃掉，
        //   但 "long range"/"longrange" 和将来的扩展要保持这个约定）
        public static readonly string[][] Prefixes =   // ✅ 已复刻（2026-11-04 · B141 · 只加 `public`、零行数变化：`RuleCore.KeywordFromTriggerName`（`ActionPump.cs` 类尾 §十二）把本表的 **target 列**当「引擎关键词总表」逐条喂 `TriggerNameOfKeyword` 反推出 trigger 名 → 关键词，⛔ 不另造一份名字映射；`Prefixes` 本来就是 `Normalize` 的唯一注册表（`CardDef.cs` 的 `Normalize` 读它），所以反查表与关键词表**同源**、不会各维护一份）
        {
            new[] { "can't attack", CantAttack }, new[] { "cant attack", CantAttack },
            new[] { "blood thirst", "bloodthirst" }, new[] { "long range", LongRange },
            // 🆕 2026-10-23（`新账-97` ①）：反击豁免的另外两道。卡面写法 = `Sneak Attack`；
            //   `Terror` 是隐藏 trait（官方 `Card_Trait/terror` 0 条），池内现读 0 张 ——
            //   登记它是为了「卡面/数据一出现就自动生效」，⛔ 不是今天有卡在用。
            new[] { "sneak attack", SneakAttack }, new[] { "sneakattack", SneakAttack },
            new[] { "terror", Terror },
            new[] { "hunt mark", "huntmark" }, new[] { "dark pact", "darkpact" },
            new[] { "vanguard", Vanguard }, new[] { "stealth", Stealth }, new[] { "flying", Flying },
            new[] { "rally", Rally }, new[] { "backlash", Backlash }, new[] { "slay", Slay },
            new[] { "blast", "blast" }, new[] { "armour", Armour }, new[] { "armor", Armour },
            new[] { "shield", Shield }, new[] { "dodge", Dodge },
            new[] { "regeneration", "regeneration" }, new[] { "stun", "stun" },
            new[] { "fast", "fast" }, new[] { "flank", "flank" },
            new[] { "ambush", "ambush" }, new[] { "artifice", "artifice" }, new[] { "ephemeral", "ephemeral" },
            new[] { "concussive", "concussion" }, new[] { "concussion", "concussion" },
            new[] { "remnant", "remnant" }, new[] { "longrange", LongRange },
            new[] { "invulnerable", "invulnerable" }, new[] { "pindown", "pindown" },
            new[] { "blind", "blind" }, new[] { "camouflage", "camouflage" },
            new[] { "vulnerable", "vulnerable" }, new[] { "strike", Strike }, new[] { "stomp", "stomp" },
            new[] { "unstable", "unstable" }, new[] { "bloodthirst", "bloodthirst" },
            new[] { "cruelty", "cruelty" },
            new[] { "shuriken", "shuriken" }, new[] { "sniper", "sniper" }, new[] { "waystone", "waystone" }, new[] { "oathinallturns", "oathinallturns" }, new[] { "oathdouble", "oathdouble" }, new[] { "oathtripleactivation", "oathtripleactivation" },   /* 🆕 2026-11-02（执行代理 `B117_F8` · 活状态表 `B117-26`）：**`oath` 家族三个变体（`oathInAllTurns` 1276 / `oathDouble` 1277 / `oathTripleActivation` 1278）必须有自己的一条**，且**必须排在本行下一行的 `"oath"` 之前** —— `Normalize` 是 `StartsWith` + **先到先得**（`CardDef.cs` 的 `Normalize(item, out matchedLength)`），排在 `"oath"` 之后等于没写。**改之前的行为**：`oathDouble` 被前缀折成 `oath` ⇒ 全池 28 张 `cardTraits=["oath 1..8"]` 与 `UM100` 的 `oathDouble` 归一化后**同名** ⇒ 任何 `HasCurrentTrait("oathdouble")` / `HasCurrentTrait("oath")` 对那 29 张卡**都为真**（原版 `HasCurrentTrait(0x4fb oath)` 与 `HasCurrentTrait(0x4fd oathDouble)` 是**两条不同的闸**）。**改之后**：只有 `UM100` 的归一化结果变（`oath` → `oathdouble`），其余 28 张不变（实测见 `报告/B117_F8_oathdouble与剩余trait.md` §一）。⚠️ **⛔ 不进 `Implemented`**（同 `massive` / `transient` / `firststrike` 先例）：那三兄弟在 `Card_Trait/*` 里**没有名字**（隐藏 trait），进 `Implemented` 会让 `BattleDriver` 的外观过滤给它们多显示一枚原版没有的徽标（`CardDef.cs` 下面那张 45 词清单里已就地订正）。⚠️ **前缀撞车已现核**：以 `oa` 开头的既有条目只有 `"oath"` 一条，反向（`"oath".StartsWith("oathdouble")`）不成立 ⇒ 三条新词只影响「本来就是它们自己」的写法。⚠️ **字面量拼法与 `cards_raw.json` 的 `cardTraits` 一致**（`oathInAllTurns` / `oathDouble` / `oathTripleActivation` → 小写连写）。 */
            new[] { "oath", "oath" }, new[] { "codex", "codex" }, new[] { "uprising", "uprising" },
            new[] { "teleport", "teleport" }, new[] { "pack", "pack" }, new[] { "tide", "tide" },
            new[] { "swarm", "swarm" }, new[] { "agenda", "agenda" }, new[] { "destroyer", "destroyer" },
            new[] { "duty", "duty" }, new[] { "mob", "mob" }, new[] { "synapse", "synapse" },
            new[] { "regiment", "regiment" },
            new[] { "pray", "pray" }, new[] { "penitence", Penitence }, new[] { "ecstasy", "ecstasy" },
            new[] { "sentry", "sentry" }, new[] { "markerlight", "markerlight" },
            new[] { "companion", "companion" },
            // 🆕 2026-10-18（`W4` 整改）：**`jam`（干扰）** —— 原版 `DefinedTrait.jam = 130`
            //    （`d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs:13` = 反编译里的 `0x82`）。
            //    判据出处与影响面（前缀不撞车、全池 0 张卡带它）见 <see cref="KeywordTable.Jam"/>。
            new[] { "jam", KeywordTable.Jam },
            // 🆕 **2026-10-26（第 4 轮 · `F3` · 任务 R4）：`requiem`（安魂，trait 760）** ——
            //    不登记 ⇒ `Normalize` 返回 null ⇒ `CardDef` 构造函数**静默丢弃**
            //    （与 `noncombatant` / `unstunnable` / `jam` 当年同形，踩「不许静默失败」红线）。
            //    前缀撞车已核：`Prefixes` 里**没有任何**以 `r` 开头的条目，反向也不成立
            //    （`"requiem".StartsWith("…")` 不会吃掉 `regiment` / `rally` / `remnant` —— 首字母后即分岔）。
            //    ⚠️ 全池 **0 张**卡带它；判据与两层语义见 <see cref="KeywordTable.Requiem"/>。
            new[] { "requiem", KeywordTable.Requiem },
            new[] { "stimulation", "stimulation" },
            // 🆕 2026-10-20（`A947` 收口）：**`noncombatant`（非战斗人员，trait 880）**。
            //    判据 = 原版 `CanAttackNow.c:25/:27`（`cantAttack`(150) 与 `noncombatant`(880)
            //    **在同一个查询口里读两道禁令**）；常量与共用判定口
            //    `RuleCore.AttackBannedByTraits` 见 `RuleCore.Noncombatant` 的注释。
            //    ⚠️ **为什么必须登记在这里**：不登记 ⇒ `Normalize` 返回 null ⇒
            //    `KeywordTable.Parse` 与构造函数**双双丢弃** ⇒ 卡数据写它会被**静默丢掉**
            //    （卡面既不报「未实现」、也不打 `*`）—— 正是本工程「不许静默失败」红线。
            //    ⚠️ 今天全池 **0 张卡**带它（现状无行为缺口），补的是「将来写得出」这一层。
            new[] { "noncombatant", RuleCore.Noncombatant },
            // 🆕 2026-10-09（第九会话 · 收 `A1134` 的连锁缺口 / `P3` 顺手发现）：
            //    **`unstunnable`（晕不了，`DefinedTrait.unstunnable = 250`）**。
            //    判据 = 原版 `CardScript__Stun.c:46-47` 在**施加 `stun` 之前**先读它
            //    （`HasCurrentTrait(0xfa)` 非假 ⇒ 整个施加段跳过、只出声）；共用判定口
            //    `RuleCore.StunBlockedByTraits`；常量与判据全文见 `RuleCore.Unstunnable` 的注释
            //    （⛔ 别在这里抄第二份）。
            //    ⚠️ **为什么必须登记在这里**：不登记 ⇒ `Normalize` 返回 null ⇒ `KeywordTable.Parse`
            //    与构造函数**双双丢弃** ⇒ 卡数据 / 卡面正文写它会被**静默丢掉**（既不报「未实现」、
            //    卡面也不打 `*`）—— 与 `noncombatant` 当年那个缺口**同形**，踩的是同一条
            //    「不许静默失败」红线。
            //    ⚠️ 今天全池 **0 张卡**带它（`RuleEngine/Resources/cards_engine.json` 1126 张现读命中 0）
            //    ⇒ 补的是「将来写得出」这一层；⚠️ 也一并进了 `Implemented`（机制已由 `A1134` 建起来）。
            new[] { "unstunnable", RuleCore.Unstunnable },
            // 🆕 2026-10-11（第十三会话 · `A1159` / `A1218②` / `A1168`）：**伤害模型上那四个 trait**。
            //    不登记 ⇒ `Normalize` 返回 null ⇒ `CardDef` 构造函数**静默丢弃**
            //    （与 `noncombatant` / `unstunnable` / `dodge` 当年同形，踩「不许静默失败」红线）。
            //    语义、判据、我们这边的落点 → 各自常量的 doc（别在这里抄第二份）。
            //    ⚠️ **前缀撞车已核**：`Prefixes` 里**没有任何**以 `s`/`b`/`p`/`r` 开头会抢先吃掉
            //    这四个词的条目（`survivor` / `survivorspent` 不冲突是因为后者根本没进这张表；
            //    `stun`/`shield`/`stealth`/`stomp`/`swarm`/`sniper`/`strike`/`syphon` 都以
            //    `su`/`sh`/`st`/`sw`/`sn` 开头，与 `survivor` 的第一个音节就分开了）。
            //    ⚠️ 全池今天 **0 张卡**带这四个词 ⇒ 加它们**不改动任何现有解析结果**。
            new[] { "poisoned", Poisoned },
            new[] { "resistant", Resistant },
            new[] { "survivor", Survivor },
            new[] { "bastion", Bastion },
            // 🆕 2026-10-11（第十三会话 · `W4` · `A1336①` / `A1335`）：`sacrifice`（trait 470）与
            //    `dropPod`（trait `0xe6` = 230）。不登记 ⇒ `Normalize` 返回 null ⇒ 构造函数
            //    **静默丢弃**（同上面那四个，踩「不许静默失败」红线）。
            //    ⚠️ **前缀撞车已现核**（`Normalize` 是 `StartsWith` + **先到先得**，见它的实现）：
            //      · `"sacrifice".StartsWith("sabotage") == false`（`s-a-b` vs `s-a-c`）⇒ 不会被它抢先；
            //      · `"droppod".StartsWith("dodge") == false`（`d-o-p` vs `d-o-d`）⇒ 同上。
            //      反向（新词抢先吃掉老词）也不成立：`Prefixes` 里没有任何以 `sacrifice` / `droppod`
            //      开头的既有条目。⇒ **加这两个词不改动任何现有解析结果**。
            //    ⚠️ 全池今天 0 张卡带它们（1126 张现扫）。
            new[] { "sacrifice", Sacrifice },
            new[] { "droppod", DropPod },
            // 🔴 **2026-10-19（第五十五会话 · 续工；E6 报告 §三·4 的存疑项）**：
            //    **`drop pod`（带空格）那一格原来【漏了】** —— 连写 `droppod` 上面那条**早就在**
            //    （E6 报告写「`drop pod` / `droppod` 都没登记」，**前半句对、后半句对不上现读**）。
            //
            //    **卡面英文原文 = `Drop Pod`（带空格）—— 判据明确，所以登记**：
            //      · 官方本地化表 `d:/4/Unity/数据/游戏数据/官方本地化_en+zh-CN.json` 的
            //        **`Card_Trait/dropPod` = `["Drop Pod", "空降舱"]`** —— 这正是卡面印 trait 名时用的键
            //        （同一张表里 `Card_Trait/rage` / `Card_Trait/frenzied` 的用法一致，见下面 `rage` 那段）；
            //      · `Normalize` 是**前缀匹配**（`CardDef.cs` 那个实现），
            //        `"drop pod".StartsWith("droppod") == false`（第 5 个字符 **空格 vs `p`**）——
            //        ⇒ 卡数据 / 卡面写 `Drop Pod` 会**静默丢掉**（踩「不许静默失败」红线）。
            //    ⚠️ **前缀撞车已现核**（`Normalize` = `StartsWith` + **先到先得**）：
            //      · 既有以 `d` 开头的条目：`dark pact` / `destroyer` / `dodge` / `droppod` / `doublerage`，
            //        与 `drop pod` **第二个字母前后就分开**（`d-o-d` / `d-a` / `d-e` / `d-o-u` vs `d-r`）；
            //      · 反向（新词抢先吃掉老词）不成立：既有输入里没有任何以 `drop pod` 开头的；
            //      · 全池 1127 张现扫 `drop pod`（含空格）**只有 1 处** = `SW23 Fenrisian Drop Pod`
            //        的**卡名**（不是关键词/正文行）⇒ **加这条不改动任何现有解析结果**。
            //    ⚠️ 今天全池仍 **0 张**卡带这个 trait（`cards_raw.json` 1,351 张逐张看过 `CardTraits`）
            //      ⇒ 补的是「将来写得出」这一层（与 `noncombatant` / `unstunnable` 同形）。
            new[] { "drop pod", DropPod },
            // 🆕 2026-10-21（账 `A1566` ≡ `A1395①`）：**`landing` / `abouttoattack`** ——
            //    不登记 ⇒ `Normalize` 返回 null ⇒ `Parse` / 构造函数**双双丢弃**
            //    （与 `noncombatant` / `unstunnable` / `dodge` 当年同形，
            //     踩本工程「不许静默失败」红线）。
            //    ⚠️ **`about to attack` 那一条是【第二种拼法】，不是第三个词** ——
            //       `Normalize` 是**前缀匹配**、只认**逐字**的写法 ⇒ 卡面印带空格那种
            //       （`About To Attack: …`）时，连写那条**吃不到**它。两条指向**同一个常量**，
            //       所以进 `_keywords` 的键是**同一个**（`abouttoattack`）。
            //    ⚠️ **前缀撞车已现核**（`Normalize` = `StartsWith` + **先到先得**）：
            //      · 以 `l` 开头的既有条目只有 `long range` / `longrange` ——
            //        `"landing".StartsWith("long range") == false`（`l-a` vs `l-o`）⇒ 互不抢先；
            //      · 以 `a` 开头的既有条目是 `armour` / `armor` / `ambush` / `artifice` /
            //        `agenda` / `ability` —— `"about to attack"` 与它们**第二个字母就分开**；
            //      · 反向（新词抢先吃掉老词）也不成立：既有条目里**没有任何**以
            //        `landing` / `about` 开头的。
            //    ⚠️ 全池今天 **0 张卡**带它们（`cards_engine.json` 整条记录文本扫
            //      `landing` / `about to attack` / `abouttoattack` 各 **0 命中**，2026-10-21 现读）
            //      ⇒ **加这三条不改动任何现有解析结果**。
            new[] { "landing", Landing },
            new[] { "about to attack", AboutToAttack },
            new[] { "abouttoattack", AboutToAttack },
            // 🆕 2026-10-15（接线批 · 卡牌线 P2/P3 交回）：**`rage` / `frenzied` / `unstoppable`** ——
            //    这三个是**原版 trait 的【枚举名】**，P2 那批把它们落进了 `cardTraits` 列
            //    （现读 16 张：`Frenzied` 10 · `Rage` 5 · `Unstoppable` 1）。
            //    🔴 不登记 ⇒ `Normalize` 返回 null ⇒ 写进 `keywords` 会被**静默丢弃**
            //    （2026-10-15 实测改前：`Dropped` 记 **3 个** = `Rage` / `Frenzied` / `Unstoppable`），
            //    正是本工程「不许静默失败」红线。
            //
            // 🔴 **`rage` 与 `frenzied` 不是新词，是同一个 trait 的【第二种拼法】**（三条判据都现核）：
            //      · 官方本地化表：`Card_Trait/rage` = `Penitence`/忏悔 · `Card_Trait/frenzied` = `Destroyer`/毁灭者
            //        （另有一条化石键 `Card_Trait/frenzied_old` = `Frenzied` ⇒ 改名史的实据）；
            //      · 卡面（**亲开 PnP 成品图**，铁律 7）：`SOR10 Sisters Repentia` 印
            //        `[骷髅图标] Penitence: …` · `SAU18 Skorpekh Destroyer` 印 `[爪拳图标] Destroyer.`
            //        ⇒ **卡面字是 `Penitence` / `Destroyer`**；
            //      · 全池 10 张 `cardTraits=Frenzied` 的卡，`keywords` **全部**带 `Destroyer`。
            //        🔴 **2026-10-15（`AG` 波）就地订正（铁律 5）**：这半句里的**列名**已经过期
            //        —— **原写「全池 10 张 `cardTraits=Frenzied` 的卡」⇒ 实际那 10 张的 `cardTraits`
            //        写的是 `Destroyer`（`Frenzied` 这个字面量在 `cardTraits` 列里已经【一张都没有】）**。
            //        错因 = 生成器同一天把 `TRAIT_DISPLAY` 的 `frenzied` 从枚举名 `Frenzied`
            //        改成**卡面字** `Destroyer`（`工具/gen_cards_engine.py`；判据 = 官方 `Card_Trait/frenzied`
            //        的 en 列就是 `Destroyer`，卡面也印 `Destroyer.`），**这一列变了、`keywords` 一张没动**
            //        ⇒ **结论（10 张、`keywords` 全带 `Destroyer`）一字不变**，只是列名那一格要照现值读。
            //        ⚠️ 10 张逐 id 现核 = `SAU3` / `SAU9` / `SAU18` / `SAU22` / `SAU25` /
            //        `SAU32` / `SAU66` / `SAU68` / `SAU70` / `SAU72`（`cardTraits` 与 `keywords` 两列**逐张**核对过）。
            //    ⇒ 两条都指向**已存在的常量**（`Penitence` / `Destroyer`，两者都在 `Implemented`，
            //      结算点分别 = `RuleCore.Hurt`（受伤触发）与 `RuleCore.IsValidTarget`（只能打打得死的））
            //      ⇒ **只多一个入口、不多一条规则**（与 `armour`/`armor`、`about to attack`/`abouttoattack`
            //        那两条「同词第二种拼法」同形）。⛔ **别为它们新建 `Rage`/`Frenzied` 常量** ——
            //      那就是同一个 trait 两份表示（本工程点名的红线）。
            new[] { "rage", Penitence },
            new[] { "frenzied", Destroyer },
            // 🆕 2026-10-24（引擎线 `N1`）：**`giantkiller`（trait 340）** —— 两种拼法都要登记
            //   （同 `drop pod` / `droppod` 那一档：`Normalize` 是**前缀匹配**，带空格那种吃不到连写）。
            //   ⚠️ **前缀撞车已现核**：`Prefixes` 里以 `g` 开头的条目**一条都没有**（现读 `grep 'new[] { "g'` = 0）
            //   ⇒ 加这两条**不改动任何现有解析结果**；反向也不成立（既有输入里没有以 `giant` 开头的）。
            //   ⚠️ 全池今天 **0 张卡**带它 ⇒ 零行为变化（判据与语义 → `GiantKiller` 常量的 doc）。
            new[] { "giant killer", GiantKiller },
            new[] { "giantkiller", GiantKiller },
            // 🔴 `unstoppable`（`DefinedTrait.unstoppable = 180`，`DefinedTrait.cs:18`）**与前两个不同**：
            //    它是**独立 trait**，而且**卡面上没有字** —— 亲开 `SAU7 Canoptek Wraith` 的 PnP 图，
            //    关键词行只有 `Remnant. This troop can ignore enemy units with Vanguard when attacking`；
            //    官方表里也**没有** `Card_Trait/unstoppable` 这个键（全 9441 条里只有成就标题等命中）
            //    ⇒ **不能归并到任何现有词**，单独一个常量（`RuleCore.Unstoppable`）。
            //    它的机制我们**早就实现了**，只是入口是**卡面英文句**
            //    （`CardDef.IgnoresVanguard`，由 `MatchStaticBattleRule` 认那句
            //     `this troop can ignore enemy units with vanguard when attacking`）
            //    ⇒ 登记之后**接进同一个判定口**（`RuleCore.IsValidTarget` 里 `IgnoresVanguard` 那一句 `&&`），
            //      做法同 `noncombatant` ≡ `CantAttack`（**一条规则、两个入口**）。
            //    判据 = 原版 `BattleManager__IsValidAttackTarget.c:149`（攻击者带 `0xb4` ⇒
            //    **跳过**「敌方场上有 Vanguard 就只能打 Vanguard」那道硬闸）；
            //    旁证两条 = `FilterMethods__MeetsConditionCriteria.c:39`（卡组筛选里与 `flying` 同族）
            //    · `TraitDefinitionDisplay__GetAbilityList.c:124`（图标展示时与 `flying` 互相去重，
            //    这也是它没有自己的卡面文字的原因）。
            //    ⚠️ **全池今天 0 张卡在 `keywords` 里带它**（`SAU7` 走的是上面那个卡面句）
            //      ⇒ 加这一条**不改动任何现有解析结果**（实测见下）。
            new[] { "unstoppable", RuleCore.Unstoppable },
            // 🆕 2026-10-16（账 `A2014`）：**`doubleRage`（`DefinedTrait.doubleRage = 300`，
            //    `dump.cs:45749`）** —— 与本表上面那三个词**同族的保险**（详见 `AB_接线批.md` §六·4：
            //    那批只点了 `rage`/`frenzied`/`unstoppable` 三个词，本词**留给了本笔**）。
            //    原版读点 = `decomp_full/CardScript__ResolveDamageDealt.c:101`
            //    （`HasCurrentTrait(param_1, 300)` —— **十进制 `300`** 写的），
            //    语义 = 「受伤触发（`OnTrigger(0x82)` = `AbilityTrigger.Rage = 130`）**再发一次**」
            //    （`:104` 那第二个 `OnTrigger`，四个实参逐字相同）——
            //    完整判据、为什么是**独立常量**、以及「机制那一半没做」的处置 → 见
            //    <see cref="DoubleRage"/> 的 doc。
            //    ⚠️ **全池今天 0 张卡带它** ⇒ **加这一条不改动任何现有解析结果**。
            //    ⚠️ **前缀撞车已现核**（`Normalize` = `StartsWith` + **先到先得**）：`doublerage`
            //      与既有 `dodge`/`droppod`/`duty`/`destroyer`/`dark pact` **互不抢先**（见
            //      <see cref="DoubleRage"/> 的 doc 那一段）。
            new[] { "doublerage", DoubleRage },
            // ⚠️ **前缀撞车已现核**（`Normalize` = `StartsWith` + **先到先得**）：
            //   · 以 `r` 开头的既有条目 `rally` / `regeneration` / `remnant` / `regiment` 与 `rage`
            //     在**第二个字母**就分开（`r-a-g` vs `r-a-l` / `r-e…`）；
            //   · 以 `f` 开头的既有条目 `fast` / `flank` / `ferocity` / `flying` 与 `frenzied`
            //     第一个字母之后就分开（`f-r` vs `f-a` / `f-l`）；
            //   · `unstoppable` 与既有 `unstable` **不撞**（`unst` 之后是 `o` vs `a`）；
            //   · **反向（新词抢先吃掉老词）也不成立**：既有条目里没有任何一个以
            //     `rage` / `frenzied` / `unstoppable` 开头。
            //   · 🔴 **影响面实测（2026-10-15，拿真编译出来的 `KeywordTable` 扫全池三条文本列** ——
            //     `keywords` 每一项 / `desc` / `descZh`，按 `[.:;。！？\n]` 切成句）：
            //     **以这三个词开头的串 = 0 条** ⇒ 加这三条**不改动任何现有解析结果**。
            //     现池读数（改前 == 改后）：`Has(penitence)` **1** 张 · `Has(destroyer)` **10** 张 ·
            //     `Has(unstoppable)` **0** 张。
            //   ⚠️ **另有一笔挂给生成器**（不在本笔白名单）：`工具/gen_cards_engine.py` 里那张
            //     `TRAIT_ENGINE_UNREGISTERED = {"frenzied","rage","unstoppable"}` 排除表**现在过期了**
            //     （这三个词引擎已经认得出）—— 改它属生成器那一侧，本笔只报（见报告 §③）。
            // 🔴 2026-09-13 补（派子代理做「关键词三列对账」时查出）：这三个词**根本不在表里**，
            //    于是 `Normalize` 返回 null → `Parse`/构造函数**双双丢弃**
            //    ⇒ 它们既不出现在 `UnimplementedKeywords()` 单上，**卡面也不打 `*`**
            //    —— 两张诊断单都看不见，正好踩本工程「静默失败」红线。
            //    实测命中：`Talent` **91 张**（SaimHann 一族的关键词，`Avatar of Khaine` 的
            //    `Talent: Wrath of Khaine`、`Wave Serpent` 的 `Talent: Skyborne Deployment` …）·
            //    `Ferocity` **13 张**（SpaceWolves 的替代行动族）。`Quest` 本卡池 0 张，但规则书收了
            //    （`:199`）、原版 `DefinedTrait.quest :74` 有 —— 一起补上，免得以后撞见又要查一遍。
            //    ⚠️ **补的只是「认得出」这一层**，三者仍然**没有机制**（`Implemented` 里没有）——
            //    现在的行为是「如实报成未实现 + 卡面打 `*`」，这才是对的。
            //    出处：`资料/关键词三列对账.md` §不一致·3。
            new[] { "talent", "talent" }, new[] { "ferocity", "ferocity" },
            new[] { "quest", "quest" },
            // 🆕 2026-09-13 第三十二轮：**临时（Ephemeral）** —— 卡池里出现**最多**的关键词（98 张）。
            //    规则书 `:183`「回合结束时若在手牌则移除」、`:229`「**从游戏中移除（非弃置）**」。
            //    ⚠️ 补这里只是「认得出」；机制在 `RuleCore.EndTurn` 的清扫段 +
            //      `BattleContext.IsEphemeral`（判据只此一处），见 `资料/临时卡Ephemeral_设计与实现计划.md`。
            new[] { "ephemeral", "ephemeral" },
            // 🔴 2026-09-13 A3 补（`资料/关键词三列对账.md` §三 查出来的漏网）：
            //    规则书有、原版 `DefinedTrait` 里**没有**同名的三个词（`:204` 破坏 / `:210` 灵魂石 /
            //    `:184` 信仰）—— 它们**连 `Prefixes` 都不在**，于是 `Normalize` 返回 null
            //    ⇒ `KeywordTable.Parse` 丢弃（`:1178`）、构造函数也丢弃 ⇒ **两张诊断单都看不见**
            //    （`UnimplementedKeywords` 报不出、卡面也不打 `*`），正是本工程红线里的静默失败。
            //    ⚠️ **这次补的只是「认得出 + 报得出」**，三个词**仍然没有机制**（`Implemented` 里没有）——
            //      现在的行为是「如实报成未实现关键词」，这才是对的。
            //    ⚠️ **量过影响面才加的**（2026-09-13）：卡表里**只有 5 条 `keywords` 条目**会新命中
            //      （`Neophyte Specialist` / `Cult Propaganda` / `Improvised Barricade` /
            //       `Poisoned Supplies` / `Atalan Jackal`，全是 `Sabotage`），
            //      **卡面 `desc` 分句 0 条**会因此被当成「纯关键词声明」跳过 —— 即不改动任何现有解析。
            //      （`spirit stone` / `faith` 目前 0 命中，是**保险**：它们主要是**付费前缀**，
            //        由 `EffectText.CostKindOf` 认，不靠这张表。）
            new[] { "sabotage", "sabotage" },
            new[] { "spirit stone", KeywordTable.SpiritStone },
            new[] { "spiritstone", KeywordTable.SpiritStone },
            new[] { "faith", "faith" },
            // 🆕 2026-10-20（`W58` · 审查 `P2-6`）：**`sentinel`（哨兵，trait 670）·
            //    `berzerk`（狂暴，trait 360）· `maintenance`（维护费，trait 370）**。
            //    机制本批已建（判据/落点 → `RuleCore.Sentinel` / `Berzerk` / `Maintenance` 的 doc），
            //    ⚠️ **为什么必须登记在这里**（与 `noncombatant` / `unstunnable` 同一条先例）：
            //    不登记 ⇒ `Normalize` 返回 null ⇒ `KeywordTable.Parse` 与构造函数**双双丢弃**
            //    ⇒ 卡数据 `keywords` 列写 `Sentinel` / `Berzerk` / `Maintenance 2` 会被
            //    `NoteDropped` + `continue` **静默丢掉**（卡面既不报「未实现」、也不打 `*`）
            //    —— 正是本工程「不许静默失败」红线。三个词也一并进了 `Implemented`（那里才有判据）。
            //    ⚠️ **前缀撞车已现核**（`Normalize` = `StartsWith` + **先到先得**）：
            //      · `sentinel` 与既有 `sentry` 在**第 5 个字符**分开（`s-e-n-t-i` vs `s-e-n-t-r`），
            //        两个方向都**不互为前缀**；以 `s` 开头的其余条目（`stealth` / `slay` / `shield` /
            //        `stun` / `strike` / `stomp` / `shuriken` / `sniper` / `swarm` / `synapse` /
            //        `stimulation` / `sacrifice` / `survivor` / `sabotage` / `spirit stone`）
            //        第 2 个字符就分开；
            //      · `berzerk` 与既有 `backlash` / `bastion` / `blast` / `blind` / `blood thirst` /
            //        `bloodthirst` 第 2 个字符就分开（`b-e` vs `b-a` / `b-l`）；
            //      · `maintenance` 与既有 `mob`（第 2 个字符）· `markerlight`（第 3 个字符）分开；
            //      · **反向（新词抢先吃掉老词）也不成立**：既有条目里没有任何一个以
            //        `sentinel` / `berzerk` / `maintenance` 开头。
            //    ⚠️ **影响面实测（2026-10-20，拿全池文本现扫）**：`cards_engine.json` 1127 张的
            //      `keywords` / `desc` / `descZh` 三列命中 **0 条**；`cards_raw.json` 1,351 张的
            //      `cardTraits` 命中 **0 条**（唯一命中是**卡名**里的 `Armoured Sentinel` /
            //      `Khorne Berzerker` —— 卡名不过 `Normalize`）⇒ 加这三条**不改动任何现有解析结果**。
            //    ⚠️ `maintenance` 是**裸数值 trait**（原版 `CurrentMaintenance =
            //      GetCurrentTraitValueWithModifiers(0x172)`）⇒ 卡面写 `Maintenance 2` 时
            //      `Parse` 的 `FirstNumber`（`':'` 之前那半段）会给它 **2**，与 `Survivor 3` 同形；
            //      `RuleCore.BeginTurn` 读的就是 `KwValue(Maintenance)`。
            //    ⚠️ 拼写照原版枚举名 **`berzerk`**（`DefinedTrait.berzerk = 360`）；
            //      ⛔ **别顺手加 `berserk`** —— 全池 / `cards_raw.json` / 本地化表都 **0** 命中，
            //      没有判据的别名就是发明一个词。
            new[] { "sentinel", RuleCore.Sentinel },
            new[] { "berzerk", RuleCore.Berzerk },
            new[] { "maintenance", RuleCore.Maintenance },
            // 🆕 2026-10-21（引擎线 `T03·b`）：**`spentallmana`（花光法力触发，原版
            //   `AbilityTrigger.SpentAllMana = 641`）**。判据与「今天 0 张卡」那一格 →
            //   <see cref="SpentAllMana"/> 的 doc。
            //   ⚠️ **前缀撞车已现核**：以 `sp` 开头的既有条目只有 `spirit stone` / `spiritstone`，
            //     第 3 个字符就分开（`s-p-e` vs `s-p-i`）；反向也不成立（没有条目以
            //     `spentallmana` 开头）。
            //   ⚠️ **影响面实测（2026-10-21，拿全池现扫）**：`cards_engine.json` 1127 张的
            //     `keywords` / `desc` / `descZh` 三列命中 **0 条**
            //     ⇒ 加这一条**不改动任何现有解析结果**。
            new[] { "spentallmana", SpentAllMana },
            // 🆕 2026-10-25（执行代理 `E7` · 四道候选闸）：**`ward`(140) · `wardWb`(145) ·
            //    `tainted`(160) · `summonRift`(730)** —— 机制本批建在
            //    `RuleCore.CanUseAbilityTarget`（语义/判据 → 那边的 ①–④，以及
            //    `ConditionEval.Ward` / `WardWb` / `Tainted` 与 `KeywordTable.SummonRift` 的 doc）。
            //    ⚠️ **为什么必须登记在这里**（与 `noncombatant` / `unstunnable` 同一条先例）：
            //    不登记 ⇒ `Normalize` 返回 null ⇒ `KeywordTable.Parse` 与构造函数**双双丢弃**
            //    ⇒ 卡数据 `keywords` 列 / 卡面正文写这四个词会被**静默吃掉**
            //    （卡面既不报「未实现」、也不打 `*`），正是本工程「不许静默失败」红线。
            //    🔴 **`wardwb` 必须排在 `ward` 前面**：`Normalize` = `StartsWith` + **先到先得**
            //    ⇒ 反过来 `wardWb` 会被 `ward` 抢先吃成 `"ward"`（145 静默变成 140，两族混成一个）。
            //    ⚠️ **前缀撞车已现核**：`ward`/`wardwb` 与既有 `waystone` 在第 2 个字符分开
            //    （`wa-r` vs `wa-y`）；`tainted` 与 `talent`/`terror`/`teleport`/`tide` 第 2 个字符分开
            //    （`ta-i` vs `ta-l` / `te-*`）；`summonrift` 与任何 `s*` 条目都不互为前缀
            //    （以 `su` 开头的既有条目只有 `survivor*`，第 3 个字符分开 `su-m` vs `su-r`）；
            //    反向（新词抢先吃掉老词）也不成立（没有既有条目以这四个词开头）。
            //    ⚠️ **影响面实测（2026-10-25，拿全池文本现扫）**：`cards_engine.json` v28 1127 张的
            //    `keywords` / `desc` / `descZh` 命中 **0 条**；`cards_raw.json` 1,351 张的 `cardTraits`
            //    命中 **0 条**（唯三命中是**卡名** `Royal Warden` / `Forward Deployment` /
            //    `Iconward Malak Vorenth` —— 卡名不过 `Normalize`）⇒ 加这四条**不改动任何现有解析结果**。
            //    🔴 **2026-10-29 就地订正（铁律 5 · 执行代理 `B98_N3`）：四词【已全部进 `Implemented`】。**
            //    旧文（2026-10-25 `X3`）写「仍不进」的理由 =「`ward` 还有别的入口没逐条核过」，该理由**已核销**：
            //      · 战术卡 / 通用目标 = `BattleManager__IsValidSpellTarget.c:51-53` · `RawCardScript__IsValidTarget.c:23-28`
            //        ⇒ 落点 `EffectResolver.AddSide(stealthGate)`（已接）；主动能力 `IsValidActiveAbilityTarget.c:51-54` ⇒ `CanUseAbilityTarget` ①（已接）；
            //      · 「其余动词若绕过 `AddSide` 就挡不住」= **伪缺口**（结算层结论见下）。
            //    判据（原版结算层**也不挡**）= `AbilityLogic__GetTargets.c`（1,427 行）**0 处** `IsValidTarget` / `isCurrentlyWarded` 调用；
            //    且 `isCurrentlyWarded` 全量只有 **4 个 `IsValid*Target`** 调用方 ⇒ ward 只是「能否被点选」的谓词，
            //    效果池按 criteria 直取 —— 与 `ResolveTargets` 不传 `stealthGate` **同形**。
            //    ⛔ 别因为它「池内 0 张」就把它从 `Implemented` 拿掉（铁律 11：原版有的都要有）。
            new[] { "wardwb", ConditionEval.WardWb },
            new[] { "ward", ConditionEval.Ward },
            new[] { "tainted", ConditionEval.Tainted },
            new[] { "summonrift", KeywordTable.SummonRift },
            // 🆕 **2026-10-26（执行代理 `B8_D` · 任务 2「关键词全集对账」）：
            //    `firstStrike` / `large` / `relentless` / `resolution` / `combo` / `support` / `chooseOne`**
            //
            //  **为什么补这七个**：把原版 `DefinedTrait` 的**全集**（133 个，`dump.cs:45721-45868`）
            //  拿 `Card_Trait/*`（官方本地化 83 条，= **卡面印得出名字的那些**）过滤，
            //  再与我们的 `Prefixes` 逐词对账 ⇒ 只剩这七个**印得出、却认不出**的词
            //  ⇒ `Normalize` 返回 null ⇒ `Parse` / 构造函数**双双丢弃**（本工程「不许静默失败」红线，
            //  与 `noncombatant` / `unstunnable` / `landing` 那条先例同形）。
            //  ⚠️ 补的**只是「认得出」这一层**：这七个词**都没有机制**（不进 `Implemented`）⇒
            //  真出现时如实报成「未实现关键词」+ 卡面打 `*`，这才是对的。
            //  🔴 **为什么不补另外 45 个**（现读逐条核过，别再来一遍）：
            //   · 原版枚举里有、但 `Card_Trait/*` **没有名字** ⇒ 是**隐藏 trait / 内部标记**
            //     （`syphon` `corrupt` `poisonous` `activeAbility` `passiveAbility`
            //      `whileInPlayAbility` `survivorSpent` `transient` `reload` `notCollectable`
            //      `secret` `trap` `secretOrder` `secretIdentity` `fear` `meltdown` `massive` `psyker`
            //      `reactor` `psychicPower` `plasmaPower` `spikes` `horns` `daemonhost` …｜🔴 **2026-10-30（调度台裁定 · 铁律 5 就地订正）：`coward` 与 `precognition` 已【从本名单划掉】并同时进了 `Prefixes` + `Implemented`** —— 理由是「闸已建 ⇒ 必须登记」：不登记则 `Normalize` 丢掉这两个词 ⇒ `UnitState._keywords` 灌不进 ⇒ 刚建的两条攻击闸（`RuleCore.IsValidTarget`）从卡数据永远不可达 = 死代码（违反铁律 11）。上面那句「登记它们只会加噪声」的旧理由，在 `ward`/`wardWb`/`tainted`/`summonRift`（`B98_N3`，2026-10-29）那批落进 `Implemented` 之后**已经不成立**
            //      `questCompleted` `mutation` `chaosOnly` `mekaniak` `piercing` `daemonicAllegiance`
            //      `notDestroyRemnant` `dontReturnFerocity` ~~`oathInAllTurns` `oathDouble`~~
            //      ~~`oathTripleActivation`~~（🔴 **2026-11-02 执行代理 `B117_F8` 就地订正：这三个词已【划出】** —— 理由是「**归一化撞车会污染别的词**」：`oathDouble` 被 `"oath"` 前缀折成 `oath` ⇒ 全池 28 张 `oath N` 与 `UM100` 的 `oathDouble` 同名 ⇒ 原版两条独立的闸（`HasCurrentTrait(0x4fb)` / `(0x4fd)`）在我们这儿合并成一条。⇒ 三条已进 `Prefixes`（排 `"oath"` 之前）、**仍不进 `Implemented`**，同 `massive` / `transient` 那一档）`markOfChaos` …）—— 登记它们会给「未实现关键词」那张单
            //      与卡面徽章**加噪声**（`Implemented` 被 `BattleDriver` 用来过滤外观，
            //      见 `MarkOfChaos` 的 doc 那段血案）；
            //   · `markOfKhorne` / `markOfNurgle` / `markOfSlaanesh` / `markOfTzeentch` 的卡面名是
            //      `Dark Pact of …`，**已由 `"dark pact"` 一条统一收下**（变体走 `GivePayload.Variant`）
            //      ⇒ 再登记会变成「一个 trait 两份表示」；
            //   · `rage` / `frenzied` / `concussive` 是**同义拼法**，早已登记（指 `Penitence` /
            //      `Destroyer` / `concussion`）。
            //  ⚠️ **前缀撞车已现核**（`Normalize` = `StartsWith` + **先到先得**）：七个词与既有
            //  `f*`（`fast`/`flank`/`ferocity`/`flying`/`frenzied`）· `l*`（`long range`/`longrange`/
            //  `landing`）· `r*`（`rally`/`regeneration`/`remnant`/`regiment`/`requiem`/`rage`）·
            //  `c*`（`can't attack`/`cruelty`/`codex`/`concussion`/`camouflage`/`companion`）·
            //  `s*`（`survivor`/`summonrift`/`sabotage`/`sentry`/…）**第二个字母前后就分岔**；
            //  反向（新词抢先吃掉老词）也不成立 —— 既有条目里**没有任何**以这七个词开头的。
            //  ⚠️ **影响面实测（2026-10-26，全池 1128 张现扫）**：`cards_engine.json` 的
            //  `keywords` / `cardTraits` 两列**静默丢弃 = 0**（改前改后同）；`desc` 分句里
            //  以这七个词开头的 **0 条** ⇒ `IsKeywordOnly`（要求**吃满整句**）也不会误判。
            //  改后 `ruleprobe check` 仍是「解析差异 0 行 · 哨兵合计 0」（见报告 §五）。
            new[] { "first strike", "firststrike" }, new[] { "firststrike", "firststrike" },
            new[] { "large", "large" }, new[] { "relentless", "relentless" }, new[] { "courtesy", "courtesy" }, new[] { "triggeronceifboardcriteria", "triggeronceifboardcriteria" },
            new[] { "resolution", "resolution" }, new[] { "combo", "combo" },
            new[] { "support", "support" },
            new[] { "choose one", "chooseone" }, new[] { "chooseone", "chooseone" },
            new[] { "coward", RuleCore.Coward }, new[] { "precognition", RuleCore.Precognition }, new[] { "massive", "massive" }, new[] { "transient", "transient" },   /* 🆕 2026-11-02（执行代理 `B116_W35` · 账 `B-319`）：**`transient`（原版 `DefinedTrait.transient = 455` / 反编译 `0x1c7`）**。⚠️ **只进 `Prefixes`、⛔ 绝不进 `Implemented`** —— `trait_collection.json`（`TraitsCollection`，77 条，`generated` 2026-11-02 现读）里**没有 `transient` 的 SO**，进 `Implemented` 会让 `BattleDriver` 的外观过滤给它多显示一枚原版没有的徽标（同 `massive` 的教训）。补这条的理由 = 「闸已建 ⇒ 必须登记」（`B98_N3` / `B99_B1` 先例）：机制那一半**早已落地**（`RuleCore.cs:2312` 回合开始摧毁；判据 `CardScript__OnTurnStart.c:255-261`：`cardState ∈ {2, 0xf, 3, 0x11}` ∧ `HasCurrentTrait(0x1c7)` ⇒ `DestroyUnit(…, 0x14)`），但 `Prefixes` 不登记 ⇒ `Normalize` 返回 null ⇒ `keywords` 列被构造函数 `:1385` `NoteDropped` **静默丢弃** ⇒ 机制从卡数据**永远不可达**（死代码，违反铁律 11）。⚠️ `cardTraits` 列**本来就可达**（`TraitKeyOf` 回退「小写净名」）—— 本笔补的只是 `keywords` 列那一半。⚠️ 前缀撞车已现核（`Normalize` = `StartsWith` + 先到先得）：`t` 开头既有条目 `tainted`/`talent`/`teleport`/`terror`/`tide`/`triggeronceifboardcriteria` 第 2 字符即分岔，反向也无任何条目以 `transient` 开头。⚠️ 池内 **0 张卡**带它（`cards_engine.json` 1129 张 + `cards_truth.json` 1351 张现扫各 0 命中）⇒ **零行为变化**，只是把「将来一有卡就静默失效」这个缺口提前堵上。 */   // 🆕 2026-11-02（执行代理 `B116_W23` · 账 `ENG-07`）：**`massive`（原版 `DefinedTrait.massive = 590` / 反编译 `0x24e`）**。⚠️ **只进 `Prefixes`、⛔ 绝不进 `Implemented`** —— 它在 `trait_collection.json` 里**没有 SO**，进 `Implemented` 会让 `BattleDriver` 的外观过滤给它多显示一枚原版没有的徽标（那正是上面 `markOfChaos` 那条血案的形状）。补这条的理由同 `ward`/`coward` 那一族：不登记 ⇒ `Normalize` 返回 null ⇒ `CardDef` 构造函数把它 `NoteDropped` + `continue` **静默丢掉** ⇒ 表现层那条 `massive` 镜像（`BattleDriver.ApplyMassiveMirror`，判据 `CardScript__CardSetup.c:198-210`）从卡数据**永远不可达** = 死代码（违反铁律 11）。⚠️ 前缀撞车已现核：以 `ma` 开头的既有条目只有 `maintenance` / `markerlight` / `mark of chaos`（第 3 字符分岔），反向也没有任何条目以 `massive` 开头。⚠️ 池内 **0 张卡**带它（`cards_engine.json` 1127 / `cards_truth.json` / `cards_raw.json` 现扫 `massive` 各 **0** 命中）⇒ **零行为变化**，只是把「将来一有卡就静默失效」这个缺口提前堵上。⚠️ 同值 `0x24e` 另有 `AbilityTrigger.Combo = 590` —— 那是**另一个枚举**，⛔ 别混。   // 🆕 2026-10-30（`B99_B1` · 调度台裁定）：两条**攻击目标** trait，常量在 `RuleCore`（照 `Noncombatant`/`Unstoppable` 先例）。判据 = `BattleManager__IsValidAttackTarget.c:136-141`（precognition=640）/ `:203-211`（coward=190）。🔴 裁定理由 = **闸已建 ⇒ 必须登记**：不登记 `Normalize` 就丢掉这两个词 ⇒ `UnitState._keywords` 灌不进 ⇒ 闸从卡数据永远不可达（死代码，违反铁律 11）。⚠️ 前缀撞车已现核：`coward` vs `c*` 第 2 字符分岔、`precognition` vs `pray` 第 3 字符分岔（`pindown`/`pack`/`penitence`/`poisoned` 第 2 字符分岔）
            // ⚠️ 本工程自定（原版 61 个里没有）—— 放最后，免得吃掉将来可能加进来的同前缀词
            new[] { "ability", Ability },
        };

        /// <summary>
        /// 一条卡面关键词串 → 规范名。**认不出来返回 null**（不是空串 —— 空串会被误当成一个关键词）。
        /// 规矩**照我们上一版 Godot 复刻实现过的那一版走**（`rule_core._parse_keywords`，
        /// ⚠️ 那是**旁证**、**不是原版语义判据**，见本类文件头），**仍别改**。
        /// </summary>
        public static string Normalize(string item)
        {
            int ignored;
            return Normalize(item, out ignored);
        }

        /// <summary>
        /// 同 <see cref="Normalize(string)"/>，但**把命中的前缀长度带出来**。
        ///
        /// 为什么要它：`Normalize` 是**前缀**匹配，`"Stun a random enemy"` 也会命中 `stun`。
        /// `EffectText` 判「这一句是不是**纯**关键词声明」时必须知道前缀有没有吃满整句 ——
        /// 只看返回非 null 的话，**整句眩晕效果会被当成关键词声明跳过**（静默失效）。
        /// </summary>
        public static string Normalize(string item, out int matchedLength)
        {
            matchedLength = 0;
            if (string.IsNullOrEmpty(item)) return null;

            // 1) 按 ':' 切，只取前半段（后半段是效果文本，不是关键词）
            string s = HeadOf(item);
            s = s.Trim().ToLowerInvariant();
            if (s.Length == 0) return null;

            // 2) 前缀匹配
            foreach (var pair in Prefixes)
                if (s.StartsWith(pair[0])) { matchedLength = pair[0].Length; return pair[1]; }

            return null;
        }

        /// <summary>`':'` **前面**那半段（关键词名与它的数字，例 `"Oath 4"`）。没有 `':'` 就整串返回。</summary>
        public static string HeadOf(string item)
        {
            if (string.IsNullOrEmpty(item)) return item;
            int colon = item.IndexOf(':');
            return colon >= 0 ? item.Substring(0, colon) : item;
        }

        /// <summary>`':'` **后面**那半段（效果原文，例 `"Damage 2 EnemyUnit"`）。没有或为空返回 null。</summary>
        public static string EffectText(string item)
        {
            if (string.IsNullOrEmpty(item)) return null;
            int colon = item.IndexOf(':');
            if (colon < 0) return null;
            string s = item.Substring(colon + 1).Trim();
            return s.Length == 0 ? null : s;
        }

        /// <summary>
        /// 卡表 `keywords` 那一列 → **规范化字典**。这是关键词进引擎的**唯一入口**
        /// （<see cref="CardDef"/> 构造函数调的，结果就是 `CardDef._keywords` ⇒
        /// `Has` / `KwValue` / `Keywords` 读的那一份）。
        ///
        /// **输入**：原始卡面串的列表 —— **很脏**，元素形如
        /// `"Waystone"` / `"Shuriken 1"` / `"Rally: 效果文字"` / `"Can't Attack"` / `"Armour 2."`
        /// （同一张卡的写法在 1126 张里就没统一过）。逐项按 `Normalize(item)` 的头半段
        /// （`':'` 之前）认名字、`FirstNumber` 取数。
        ///
        /// **输出 / 谁在用**：`键(小写规范名) → 值`。`null` 入参**返回空表**（不是 null）。
        ///
        /// 🔴 **坏输入是【静默跳过】的** —— `Normalize` 返回 null 就 `continue`，
        /// **本方法自己不报**（留痕归调用方：`CardDef` 构造函数另有一个循环调
        /// `KeywordTable.NoteDropped`）。⇒ **别在别处直接调它当「解析得干净」的证据**：
        /// 走这条路会**绕过丢弃留痕**，丢掉多少词都不会有人知道。
        ///
        /// 🔴 **同名多次出现时不是「相加」**：① **印了数字的那一条压过没印数字的**（判据复用
        /// `HasNumber`，2026-10-11 `A1387` 那笔 —— 否则 `Survivor 3` 会被 `Survivor: …` 冲成 1）；
        /// ② 两条都印了（或都没印）⇒ **后写覆盖**。原版是「一条 trait 一个 value、Find 第一条」，
        /// 本来就没有累加这回事。
        /// </summary>
        /// <param name="raw">卡表里的原始关键词串。`null` / 空表都合法（返回空表）。</param>
        /// <returns>规范化键 → 值（**认不出的项被丢掉，不在返回表里**）。</returns>
        public static Dictionary<string, int> Parse(IEnumerable<string> raw)
        {
            var kws = new Dictionary<string, int>();
            if (raw == null) return kws;
            // 🔴 **已经收到过「印了数字」那一条**的名字（`A1387`，见下面那段）。
            var numSeen = new HashSet<string>();
            foreach (var item in raw)
            {
                string name = Normalize(item);
                if (name == null) continue;

                // 值 = **`':'` 之前**那半段里第一个数字；没有就是 1（兜底 1 是红线，见 `HasNumber`）
                //
                // 🔴 **2026-10-11（第十三会话 · `A1342`）就地更正**：原来取的是**整串（含冒号后的
                //    效果正文）**里第一个数字，理由写的是「我们上一版 Godot 复刻就是这么做的」
                //    —— 那条**旁证不成立**（同级另有 `Normalize` / `HasNumber` 都只认 `':'` 之前那半段，
                //    三处口径本就不一致）。形是危险的：任一张卡把关键词项写成
                //    `Rally: Deal 2 damage to an enemy` ⇒ `kv.Value = 2` ⇒ 卡面会印
                //    **`Rally 2`**（那个 2 是正文里的伤害值，根本不是 `Rally` 的参数）。
                //    ⚠️ 当时**全池 0 张受影响**（5 个候选项第一个数字恰好都是 1）⇒ 改前/改后逐
                //    (卡,键) 同值 —— 这是**收口**，不是行为改动。
                //
                // 🔴 **2026-10-21（第十四会话 · `A1387`，本段新增「印了数字的才说话」）**：
                //    这里是**同名后写覆盖**，而「兜底 1」和「真的印了 1」在结果里分不开
                //    ⇒ 一张卡**同时**写 `Survivor 3` 与 `Survivor: Gain +2 Attack` 时，
                //    后者的头（`HeadOf` = `Survivor`）**一个数字都没有**、`FirstNumber` 兜底 **1**
                //    ⇒ 把 `survivor` **冲成 1**（实测：救回后生命 **1** 而不是 **3**）。
                //    ⚠️ 这是**输入侧**的缺陷：`survivor` / `sacrifice` 是「**裸数值 trait ＋
                //       可选的 `词: 正文`**」两用词（与 `Ecstasy` 同形），两种写法**本来就该
                //       共存**，正文那一条**不该**参与「值几」的表决。
                //    ⇒ 判据（**只此一处**，判据复用 <see cref="HasNumber"/>，别另写一份）：
                //       **同一个名字里，印了数字的那一条压过没印数字的**；
                //       两条都印了（或都没印）⇒ 照旧**后写覆盖**（不改既有行为）。
                //    ⚠️ 与 `A1342` 一样量过影响面：全池 **1126** 张、逐 (卡, 键) 比
                //       「旧口径 vs 新口径」= **0 处不同**（现扫）⇒ 这也是**收口**，不是行为改动。
                //    ⚠️ **仍然不是「相加」**：同名多次出现取**一条**的值（原版 `CardTrait` 是
                //       一条 trait 一个 `value` 字段，`EntityScript.GetCurrentTraitValueWithModifiers`
                //       在列表里 **Find 第一条**命中 —— 没有累加这回事）。
                bool printed = HasNumber(item);
                if (!printed && numSeen.Contains(name)) continue;   // 已有一条印了数字的 ⇒ 这条没有发言权
                kws[name] = FirstNumber(HeadOf(item));
                if (printed) numSeen.Add(name);
            }
            return kws;
        }

        internal static int FirstNumber(string s)
        {
            int i = 0;
            while (i < s.Length)
            {
                if (char.IsDigit(s[i]))
                {
                    int v = 0;
                    while (i < s.Length && char.IsDigit(s[i]))
                    {
                        v = v * 10 + (s[i] - '0');
                        i++;
                    }
                    return v;
                }
                i++;
            }
            return 1;
        }

        /// <summary>
        /// 🆕 2026-09-29 **这一行关键词原文里到底写没写数字**（`FirstNumber` 的伴生判据）。
        ///
        /// 为什么需要它：`FirstNumber` 对「没有数字」的关键词**兜底返回 1**，
        /// 于是「真的写了 1」和「什么都没写」在解析结果里**无法区分**。
        /// 而原版是分得开的 —— `CardTrait.GetNewTrait(..., int defaultValue = 0)` 的默认值是 **0**，
        /// 角标只在「值 ≥ 1」时才画（`BoardTraitIcon__Initialize.c`：`value &lt; 1` ⇒ 换 `Without counter` 那一支）。
        ///
        /// 🔴 **判据用在哪儿**：徽标角标（`Badges.For` 的 `numericKeys`）。**别用它改 `Parse` 的返回值** ——
        /// 引擎里几十处都把「值 ≥ 1」当「有这个关键词」用，把兜底 1 改成 0 会大面积静默失效。
        /// ⚠️ 判的是 **`':'` 之前**那半段（`: ` 后面是效果正文，正文里的数字不算）。
        /// </summary>
        public static bool HasNumber(string item)
        {
            if (string.IsNullOrEmpty(item)) return false;
            foreach (char c in HeadOf(item)) if (char.IsDigit(c)) return true;
            return false;
        }

    }

    /// <summary>
    /// 🔴🆕 **2026-10-25（执行代理 `X3` · 台账 `C5·Q1 ③`）：「这个 trait 在原版里【永远演不出触发动画】」的名单。**
    ///
    /// <para>**判据三支**（任一成立即**可达**；判据全文 → `资料/待办判据_引擎_1025b.md` §六）：
    /// **(a)** 有一条**会被真发射**的 `AbilityTrigger` ↔ `DefinedTrait` 映射
    /// （`CardTraitCollection__GetTraitFromAbilityTrigger.c` 的 32 条）；
    /// **(b)** `traitEffect.triggerType ∈ {0, 2}`（`BattleCardUI__DisplayStatusAnim` **只处理这两档**）；
    /// **(c)** 有专属的 `DisplayTriggerAnim(traitId)` 调用点。</para>
    ///
    /// <para>🔴 **本表 = 三支全 ✗ 的那 5 条。`resolution` ⛔ 不许回来** —— 旧名单把它算成不可达，
    /// 2026-10-25 现核**推翻**：`AbilityTrigger.Resolution = 45`（`dump.cs:20249`）→
    /// `resolution = 840`，而且它**真的会被发射**：`CardScript__OnTurnEnd.c:81`
    /// `OnTrigger(0x2d = 45, …, thisCard, thisCard, …)`（**卡主自己的回合末**）。
    /// ⛔ 同理**不属于**本表的还有：`bloodThirst`（(c) `CardScript__HighlightBloodThirst.c:8` 直接传 220）·
    /// `huntMark`（(b) TriggerType 0/2 ⇒ `ActivateTraitsOnSummonOrEnchantment.c:67` 走 `DisplayStatusAnim`；
    /// 旧名单把它算成不可达 = 错）· `stomp`（(c) `BattleManager__ShouldTriggerStompDamage` `0x4d8`）。</para>
    ///
    /// <para>⚠️ **「不可达」≠「我们没做」**：这是**原版本身没有那个触发事件**（铁律 11 例外①）⇒
    /// 我们 `TraitFrames` 里没有它们的帧是**忠实**的，⛔ 别为它们造触发、也别拿它当「欠账」。
    /// 钉住它的断言 → `Editor/RuleEngineTest_EngineX1.cs`（`X1T2TraitReachabilityTable`；
    /// 灭自证 = 把 `resolution` 加回本表 ⇒ 立刻红）。</para>
    /// </summary>
    public static class TraitReachability
    {
        /// <summary>一条不可达 trait：引擎规范化名 · 原版 `DefinedTrait` 数值 · 三支各为什么 ✗。</summary>
        public sealed class Entry
        {
            /// <summary>引擎侧的规范化名（小写；与 `KeywordTable.Normalize` 那一套同形）。</summary>
            public string Trait;
            /// <summary>原版 `DefinedTrait` 的数值（判据 `d:/2/Warpforge_code/Scripts/Assembly-CSharp/DefinedTrait.cs`）。</summary>
            public int TraitValue;
            /// <summary>为什么不可达（三支逐条，必须带出处）。</summary>
            public string Why;
        }

        /// <summary>三支全 ✗ 的 **5 条**（逐条判据 → 类头 doc）。⛔ 顺序固定，断言逐字比。</summary>
        public static readonly Entry[] UnreachableForTriggerDisplay =
        {
            new Entry
            {
                Trait = "regeneration", TraitValue = 1030,
                Why = "(a) `AbilityTrigger` 枚举里没有 `Regeneration`（`GetTraitFromAbilityTrigger` 永远解不出 1030）·"
                    + " (b) `traitEffect.triggerType` 只有 `Trigger(3)`、不是 0/2 ·"
                    + " (c) `DisplayTriggerAnim` 全 build 9 个调用点**没有一处**传 1030。"
                    + " ★ 原版那条路是**直接回血**：`CardScript__OnTurnEnd.c:96-118` 调 `HealOneCharacter`、"
                    + "全程没有 `OnTrigger`。",
            },
            new Entry
            {
                Trait = "concussive", TraitValue = 930,
                Why = "(a) 无 `AbilityTrigger` 枚举项 · (b) `triggerType` 只有 `Trigger(3)`（不是 0/2）·"
                    + " (c) 无专属 `DisplayTriggerAnim(930)` 调用点 ⇒ 原版没有任何发射点。",
            },
            new Entry
            {
                Trait = "frenzied", TraitValue = 680,
                Why = "(a) 无 `AbilityTrigger` 枚举项 · (b) `triggerType` 只有 `Trigger(3)` ·"
                    + " (c) 无专属 `DisplayTriggerAnim(680)` 调用点。"
                    + " ⚠️ 卡面解析层把 `frenzied` 归成 `Destroyer`（`CardDef` 的 `Prefixes`）—— 那是**我们的**"
                    + " 规范化，与「原版有没有这条触发事件」无关。",
            },
            new Entry
            {
                Trait = "large", TraitValue = 940,
                Why = "(a) 无 `AbilityTrigger` 枚举项 · (b) `traitEffect.effectAnim` **本身就是 null**"
                    + "（连 `Trigger(3)` 都没有）· (c) 无 `DisplayTriggerAnim(940)` 调用点。",
            },
            new Entry
            {
                Trait = "mekaniak", TraitValue = 950,
                Why = "(a) 无 `AbilityTrigger` 枚举项 · (b) `traitEffect.effectAnim` 为 null ·"
                    + " (c) 无 `DisplayTriggerAnim(950)` 调用点。",
            },
        };

        /// <summary>这个名字在不在「原版永远演不出触发动画」那张表里（⛔ 大小写按引擎规范化名精确比）。</summary>
        public static bool IsUnreachableForTriggerDisplay(string trait)
        {
            if (string.IsNullOrEmpty(trait)) return false;
            for (int i = 0; i < UnreachableForTriggerDisplay.Length; i++)
                if (string.Equals(UnreachableForTriggerDisplay[i].Trait, trait, System.StringComparison.Ordinal))
                    return true;
            return false;
        }

        /// <summary>「原版**有**发射点 ⇒ 必须有动画」的那 4 条反例（判据见类头 doc）。
        /// 断言用它挡「把 `resolution` 之类又塞回不可达名单」那笔已知的错。</summary>
        public static readonly string[] ReachableCounterExamples =
        {
            "resolution",     // (a) `AbilityTrigger.Resolution = 45` → 840；`CardScript__OnTurnEnd.c:81` 真发
            "bloodThirst",    // (c) `CardScript__HighlightBloodThirst.c:8` → 220
            "huntMark",       // (b) triggerType ∈ {0,2} ⇒ `ActivateTraitsOnSummonOrEnchantment.c:67`
            "stomp",          // (c) `BattleManager__ShouldTriggerStompDamage`（`0x4d8`）
        };


    }

    // ==================================================================================================
    //  🆕 v37（2026-10-28 · 第八十九会话 · 执行代理 `E6` · 账 `战斗逻辑驱动.tsv` L1044 / L847）
    //     —— `CardDef` 的**另一半**：`whileInPlayAnim` 与 `permanentBuff` 两族数据。
    //
    //  🔴 **为什么另起一个 `partial class CardDef` 块、写在文件最末**：
    //     `CardDef` 类体（`:48`–`:6879`）与它后面的 `KeywordTable`（`:6880`+）里共有 **8 处账落点按【行号】引用**
    //     （现读最大 `CardDef.cs:8520`）⇒ 在类尾插成员会让它们**整体漂移**
    //     （同族教训 → `资料/完全复刻/报告/B8_Q_trait口径与卡定义.md` §⑥）。
    //     追加在**文件最末**只增加尾部行号，上面一处都不动（＝预期零漂移）。
    //
    //  📌 本块**只加字段 + 解析口**（白名单：`CardDef.cs` 只加字段与解析）。两处**消费端接线**不在本代理：
    //     ① `Data/CardDatabase.cs` —— DTO 两格（`whileInPlayAnim` / `permanentBuffs`）+ 两个 `Attach*` 调用；
    //     ② `Core/Enchantment.cs` —— `Attach` 的缺省改成读 `CardDef.WhileInPlayAnim`
    //        （文件头 `:160` 那条 P-07 待办）。
    //     ⛔ 别把这两件当成「已经接了」——今天卡表有了值，但**没有任何 `.cs` 读它们**。
    // ==================================================================================================
    public partial class CardDef
    {
        /// <summary>🆕 v37（2026-10-28 · `E6` · 账 **L1044**）：原版 `RawCardScript.whileInPlayAnim`
        /// （`+0x288`，`dump.cs:23338`）—— 附魔卡自己的「在场期间演出」开关。
        ///
        /// <para>**原版唯一读点** = `EntityScript__HasEnchantmentWhileInPlay()`（`EntityScript.cs:1843-1882`）：
        /// 逐件扫 `activeEnchantments(+0x110)`，**任意一件的附魔卡** `whileInPlayAnim` 为真 ⇒ 真。
        /// ⚠️ 判的是**附魔卡自己**这一格，**不是**「身上有没有附魔」（那个是 `Enchantments.HasAny`，账 L1044 的差异列）。
        /// 📌 可达性：`decomp_full` / `out_cpp2il_dev_ilspy` / `out_il2csharp` 全树 **0 调用点**
        /// （`assets_full` 也 0 引用）⇒ 原版自己也不调它（死 API）⇒ 我们跟着不接线是**忠实**的。</para>
        ///
        /// <para>三态：`1` = 真 · `0` = 假 · `-1` = **未知**（旧卡表 &lt; v37 / 真值快照里没这张卡）。
        /// ⛔ 别把 `-1` 当 `0` —— 「原版就是 false」与「我们不知道」必须分得开
        /// （消费端要查「判不了几件」请用 `Enchantments.CountUnknownWhileInPlayAnim`）。</para>
        ///
        /// <para>数据现读（v37 卡表，1,129 张）：`1` = **35** 张（真值全表 1,351 张里 `1` = 41 张）。
        /// ⚠️ **真正被这条 API 观察的那 3 张附魔卡（`Undying Legions` / `Hive Fleet Leviathan` / `Everstorm`
        /// 的 `_enchantment` 模板）都不在池里**（v30 入池闸 = `cardType == 20` ∧ 名字含 `enchant`，
        /// 它们的名字里没有 `enchant`）⇒ 接上消费端**也不会**对它们生效。见报告 §3-1。</para></summary>
        public int WhileInPlayAnim { get; private set; } = -1;

        /// <summary>`WhileInPlayAnim` 这一格是否**可判**（`>= 0`）。`false` = 旧表 / 真值里没这张卡 / 手写夹具。</summary>
        public bool WhileInPlayAnimKnown { get { return WhileInPlayAnim >= 0; } }

        /// <summary>由 `CardDatabase.Parse` 在**构造之后**挂载（与 `AttachAbilityDamage` / `AttachCardTraits` 同族；
        /// 理由 = `CardDef` 构造函数上那 40 处账落点，⛔ 不往它加形参）。
        /// <para>`-1` / 任何 `&lt; 0` 的值 = **未知**（⛔ 不折成 0）。</para></summary>
        public void AttachWhileInPlayAnim(int value)
        {
            WhileInPlayAnim = (value == 0 || value == 1) ? value : -1;
        }

        /// <summary>🆕 v37（2026-10-28 · `E6` · 账 **L847**）：原版 `CardEffect.permanentBuff`（`+0x74`）为真的
        /// 那些**效果行** —— 「这条效果**摘不掉**」。
        ///
        /// <para>**原版两条闸**（第一权威）：
        /// `CardScript__RemoveEffect.c:1-279` 第一句 `if (*(char*)(effect + 0x74) != 0) return;`；
        /// `CardScript__RemoveBuffHandCostEffects.c:35`（倒序扫 `activeEffects`）同样是**最外层**那一条。</para>
        ///
        /// <para>🔶 **自己设计（非原版的数据形状）**：原版是**逐 `CardEffect` 对象**的 bool，没有「一张卡有哪几条」
        /// 这种列；我们的卡表只到 `cardAbilities[].abilityLogic[]` 这一层（我们**没有** `activeEffects` 列表，
        /// 见 `UnitState.EffectRecord` 与 `ActiveCardEffect` 的 doc）⇒ 只能按 `(at, ab, lg)` 落。
        /// ⛔ 别拿这个形状去反推原版结构；也⛔ 别把它当「语义等价」—— 它只是「哪一行带了这个标志」的**索引**。</para>
        ///
        /// <para>数据现读（v37 卡表，1,129 张）：**非空 1 张** = `GSC51 Living Icon`（2 行）；
        /// 真值全表 1,351 张里 `permanentBuff != 0` 也只 **1 条**（`Living Icon` 挂的那张附魔模板
        /// `0474b16360827b6408fb02b6820e7e63`：`buffType 2 changeCost` · `costChange -1` · `permanentBuff 1`）。</para></summary>
        public sealed class PermanentBuffSpec
        {
            /// <summary>标志出现在哪一处：`"buffEffect"`（本卡自己的 buffEffect）·
            /// `"handBuff"`（本卡自己的 `handBuff.cardEffect`）·
            /// `"enchantment"`（本卡挂上去的**附魔模板**自己身上 —— `Living Icon` 就是这一档）。</summary>
            public string At;
            /// <summary>`cardAbilities` 下标（`-1` = 坏格）。</summary>
            public int Ab = -1;
            /// <summary>`abilityLogic` 下标（`-1` = 坏格）。</summary>
            public int Lg = -1;
            /// <summary>那一行的 `CardEffect.buffType`（`+0x38`）；`-1` = 坏值。</summary>
            public int BuffType = -1;
            /// <summary>`At == "enchantment"` 时 = 被挂上去那张模板的 `uniqueId`（其余为 `null`）。</summary>
            public string TokenCardId;
        }

        PermanentBuffSpec[] _permanentBuffs;

        /// <summary>`permanentBuffs` 列**来自 v37 卡表**的正面信号。`false` ⇒ 整列**未知**
        /// （旧表 / 手写夹具 / 真值里没这张卡）—— ⛔ 与「明确没有（`[]`）」不是一回事。
        /// <para>⚠️ 这里**与 v36 的 `HasAbilityDamage` 有一处刻意的不同**：那个把 `null` 折成空数组
        /// ⇒ `Has*` 恒真；本块**保留 `null`**（`AttachPermanentBuffs(null)` 之后 `HasPermanentBuffs == false`）。</para></summary>
        public bool HasPermanentBuffs { get { return _permanentBuffs != null; } }

        /// <summary>由 `CardDatabase.Parse` 在**构造之后**挂载（同 `AttachAbilityDamage`）。
        /// `null` = 旧表（未知）⇒ 整列判不了。</summary>
        public void AttachPermanentBuffs(PermanentBuffSpec[] rows)
        {
            _permanentBuffs = rows;
        }

        /// <summary>全部行（`null` = 未知）。消费端一般只要 <see cref="PermanentBuffAt"/> 或
        /// <see cref="HasPermanentHandCostBuff"/>。</summary>
        public PermanentBuffSpec[] PermanentBuffs { get { return _permanentBuffs; } }

        /// <summary>第 <paramref name="ability"/> 条第 <paramref name="logic"/> 行带不带 `permanentBuff`
        /// （任一 `At` 算命中）。`null` = 没有这一行 / 旧表 / 坏格。</summary>
        public PermanentBuffSpec PermanentBuffAt(int ability, int logic)
        {
            if (_permanentBuffs == null || ability < 0 || logic < 0) return null;
            for (int i = 0; i < _permanentBuffs.Length; i++)
            {
                var s = _permanentBuffs[i];
                if (s != null && s.Ab == ability && s.Lg == logic) return s;
            }
            return null;
        }

        /// <summary>🔶 **自己设计（非原版）**：`permanentBuff` 的**卡级汇总** ——
        /// 「这张卡至少有一条 `buffType == 2 (changeCost)` ∧ `permanentBuff` 的效果」。
        /// <para>为什么需要它：账 **L847** 的消费点是 `RuleCore` 的手牌费用清扫（原版
        /// `CardScript.RemoveBuffHandCostEffects` 摘「来源是英雄的 `changeCost`」那族），
        /// 而我们的手牌效果记录（`CardInstance.HandEffect`）**不带** `(ab, lg)` 下标
        /// （它是从**卡面文本**解析出来的 op）⇒ 逐行版 `PermanentBuffAt` 在那个消费点用不上，
        /// 只有卡级这一格能判。用户 2026-10-28 授权「之后有需要决策的地方由你决策」＝本条自设计的裁定。</para>
        /// <para>三态：`null` = 判不了（`HasPermanentBuffs == false`）· `false` = 明确没有 · `true` = 有。</para></summary>
        public bool? HasPermanentHandCostBuff
        {
            get
            {
                if (_permanentBuffs == null) return null;
                for (int i = 0; i < _permanentBuffs.Length; i++)
                {
                    var s = _permanentBuffs[i];
                    if (s != null && s.BuffType == 2) return true;      // buffType 2 = changeCost（`BuffType` 枚举）
                }
                return false;
            }
        }

        // ==========================================================================================
        //  🆕 2026-10-28（B90 · B1 · 账行 `RawCardScript.TriggerAbility(...)` 缺口 ①）
        //  **`randomAbilityChoice` 的数据面** —— 原版 `CardAbility.randomAbilityChoice`（`+0x48`）
        // ==========================================================================================
        //  判据：`RawCardScript__TriggerAbility.c`（第一权威，逐句现读）——
        //    取 `abilityLogic(+0x50)` 之后判 `ability+0x48`：**为真 ∧ 条数 > 1 ⇒ `GetRandomInt` 抽一条只跑它**；
        //    否则逐条 `PlayAbility(logic, mgr, abilityData, trigger)`。`ignoreRandomTrigger` 那一跳跳过它。
        //  我们能拿到的那一格 = `animTimes[].rc`（生成器已落：`CardDatabase.MapAnimTimes` 的
        //    `RandomChoice = a.rc != 0`，同一条 `CardAnim` 属于哪一个原版 trigger 也一起落成 `TriggerName`）。
        //  ⚠️ 现读全池只有 `GOF12 Spanner` 的 5 行 `Mob(300)` 是 `rc=1`；它的正文解析成**一条**
        //    `chooseone + RandomPick` op（`EffectText.EmitEitherOr`），`LogicIndex` 读不到 ⇒ 本闸会
        //    **主动放行**（见 `RuleCore.RandomAbilityChoiceOps` 的第三道拒绝），不会与它打架。
        // ==========================================================================================
        /// <summary>这张卡的<paramref name="triggerName"/>（原版 `AbilityTrigger` 枚举名，如 `Mob`）
        /// 有没有 `randomAbilityChoice`（原版 `CardAbility.randomAbilityChoice // +0x48`）。</summary>
        public bool TriggerRandomChoice(string triggerName)
        {
            if (string.IsNullOrEmpty(triggerName)) return false;
            for (int i = 0; i < _animTimes.Count; i++)
            {
                var a = _animTimes[i];
                if (a != null && a.RandomChoice
                    && string.Equals(a.TriggerName, triggerName, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }


    // ==================================================================================================
    //  🆕 v39（2026-10-28 · 执行代理 `A4` · 判据 `资料/完全复刻/判据/B91_P3_战斗数据列缺口.md` §二·1 / §二·8）
    //     —— `CardDef` 的**又一半**：`abilitySummon`（原版 `SummonCriteria` 的 7 格）
    //
    //  🔴 **为什么另起 `partial class CardDef` 块、写在【文件最末】**：完全同上面 `E6` 那段的理由 ——
    //     本文件里已有 **81 处账落点按【行号】引用**（现读最大 `CardDef.cs:9100`）⇒ 在类尾插成员会让它们
    //     整体漂移。追加在**文件最末**只增加尾部行号，上面一处都不动（＝预期零漂移）。
    //
    //  📌 本块**只加字段 + 解析口**（白名单：`CardDef.cs` 只加字段与解析）。
    //     ✅ **2026-11-03 就地订正（铁律 5 · `B123_E2`）：本段原来写「今天没有任何消费者 / 落点算法 0 调用点」，已过期** ——
    //        现读：`createAtPos` 的落点算法由 `EffectResolver.cs:4095` → `SummonRequestSlotFor` 调用；`keep` 被
    //        `EffectResolver.cs:19503` / `RuleCorePartial_B103W5.cs:642` 读；`unitsToSummon` 被 `EnchantmentExecutor_B115.cs:1696/1704` 读。
    //     ⛔ 别把「卡表有值」当成「已经接了」；也⛔ 别把「有消费者」当成「全接了」（`ids` 在卡表主路仍 0 消费者 = `B123 对账 A` §7）。
    //
    //  📌 原版分支表（逐行读过；⛔ 别在这里抄第二份 → `工具/gen_cards_engine.py` 的 `ability_summon_of` 上面那段）：
    //     `createAtPos` 只认 `{0 self, 1 cardTarget, 3 friendlyHero}`；**其余（含 `14 nextFriendlyMinionSpot`）
    //     走 `AddMinionOccupation(area, 0)` + `LogWarning`，落点 = 默认落点** —— 一键之差，⛔ 别按枚举名实现。
    // ==================================================================================================
    public partial class CardDef
    {
        /// <summary>🆕 v39：一行 `abilityLogic[].summonCriteria`（原版 `SummonCriteria`）。
        /// 七格 `-1` = 缺键/坏值 —— ⛔ 不是 `0`（`0` 是合法取值：`CreateAtPos = self`）。</summary>
        public sealed class AbilitySummonSpec
        {
            /// <summary>`cardAbilities` 下标。</summary>
            public int Ab = -1;
            /// <summary>`abilityLogic` 下标。</summary>
            public int Lg = -1;
            /// <summary>原版 `SummonCriteria.createAtPos (+0x20)`。
            /// 消费端口径（`PlayAbility.c:759-793`）：`0` ⇒ 贴**施放者**那张卡；`1` ⇒ 贴**卡目标**；
            /// `3` ⇒ 贴**自己督军**（而 `GetNextSlotToCard` 见 `cardType == 10` 直接返默认 ⇒ 与默认等价）；
            /// **其余全部** ⇒ `LogWarning` + **默认落点**（`14 nextFriendlyMinionSpot` 就在这一档）。</summary>
            public int CreateAtPos = -1;
            /// <summary>原版 `SummonCriteria.moveToPos (+0x24)` —— **只供演出取起点**（`PlayAbility.c:2590`），盘面不读。</summary>
            public int MoveToPos = -1;
            /// <summary>原版 `SummonCriteria.summonAllTargets (+0x28)`：真 ⇒ 候选表**整表全给**；
            /// 否则**随机取一张**。⚠️ 「目标数」= 候选表长度，**与 `furtherMultiplier` 无关**
            /// （后者是 `PlayAbility` 的 `do{}while` 重复次数，另一件事）—— 判据 `GetCardToSummon.c:150-186`。</summary>
            public int SummonAllTargets = -1;
            /// <summary>原版 `SummonCriteria.chooseCardInPlay (+0x29)`：`unitsToSummon` 空时
            /// 真 ⇒ 取 `GetTargets(...)` 的目标集；假 ⇒ 扫**整个收藏**按 criteria 过滤（`GetCardToSummon.c:47-149`）。</summary>
            public int ChooseCardInPlay = -1;
            /// <summary>原版 `SummonCriteria.keepEffects (+0x2A)`（`PlayAbility.c:903/939/977` 的 `AddSummonUnit` 实参）。</summary>
            public int KeepEffects = -1;
            /// <summary>原版 `SummonCriteria.shouldRemoveFromCemetery (+0x2B)`：造完把候选从墓地移除（`GetCardToSummon.c:138`）。</summary>
            public int ShouldRemoveFromCemetery = -1;
            /// <summary>原版 `SummonCriteria.isForEnemy (+0x10)`：决定喂哪个 `MinionArea`（`PlayAbility.c:745`）。</summary>
            public int IsForEnemy = -1;   public string[] UnitsToSummon = null;   // 🆕 v48（`B121-D4` · `B121-D5` 报告 §四·1）：原版 `SummonCriteria.unitsToSummon`（PPtr 列表）解出的**卡 id**。三态：`null` = 没导出/桥不可用（⛔ 别当「空表」；旧表 / 手写夹具就是这个）· `[]` = 明确没有引用（`GetCardToSummon.c:47-149` 的「扫整个收藏」那一支）· 非空 = 候选表（`SummonAllTargets` 决定全给 / 随机取一张）。⚠️ 追加在同一物理行（铁律 18·b：本类下游有账落点）。
        }

        AbilitySummonSpec[] _abilitySummons;

        /// <summary>`abilitySummon` 列**来自 v39 卡表**的正面信号。`false` ⇒ 整列**未知**
        /// （旧表 / 手写夹具 / 真值里没这张卡）—— ⛔ 与「明确没有（`[]`）」不是一回事。</summary>
        public bool HasAbilitySummon { get { return _abilitySummons != null; } }

        /// <summary>由 `CardDatabase.Parse` 在**构造之后**挂载（与 `AttachAbilityDamage` / `AttachPermanentBuffs` 同族；
        /// 理由 = `CardDef` 构造函数上那四十处账落点，⛔ 不往它加形参）。
        /// `null` = 旧表（未知）⇒ 整列判不了。</summary>
        public void AttachAbilitySummon(AbilitySummonSpec[] rows)
        {
            _abilitySummons = rows;
        }

        /// <summary>全部行（`null` = 未知）。消费端一般只要 <see cref="AbilitySummonAt"/>。</summary>
        public AbilitySummonSpec[] AbilitySummons { get { return _abilitySummons; } }

        /// <summary>第 <paramref name="ability"/> 条第 <paramref name="logic"/> 行的 `summonCriteria`。
        /// `null` = 没有这一行 / 旧表 / 坏格 —— 消费端**按默认落点**（= 与加这一列之前逐字相同）。
        /// ⚠️ 只有 `op.AbilityIndex/LogicIndex >= 0` 的 op 才查得到（同 `AbilityDamageAt`）。</summary>
        public AbilitySummonSpec AbilitySummonAt(int ability, int logic)
        {
            if (_abilitySummons == null || ability < 0 || logic < 0) return null;
            for (int i = 0; i < _abilitySummons.Length; i++)
            {
                var s = _abilitySummons[i];
                if (s != null && s.Ab == ability && s.Lg == logic) return s;
            }
            return null;
        }
    }


    // ==================================================================================================
    //  🆕 v42（2026-10-29 · 执行代理 `B96_GEN` · 账 `战斗逻辑驱动:1288`）
    //     —— `CardDef` 的**数据半**：`triggerAbilityIndices`（原版 `GetAbilitiesForTriggerRawcard` 的输入）
    //
    //  🔴 **为什么另起 `partial class CardDef` 块、写在【文件最末】**：完全同上面 `A4` / `E6` 那两段的理由 ——
    //     本文件里已有大量账落点按【行号】引用（现读最大 `CardDef.cs:9100` 一带）⇒ 在类尾插成员会让它们
    //     整体漂移。追加在**文件最末**只增加尾部行号，上面一处都不动（＝预期零漂移）。
    //
    //  📌 **本块只加字段 + 访问口**（白名单：`CardDef.cs` 只加字段与解析）。
    //     ⚠️ **今天没有任何消费者** ⇒ 接上之前**零行为变化**：
    //        「按 trigger 收 op」那半（`CollectTriggerOps` / `FireTriggerOnce`）由 `B96_CR` 做，
    //        与 `CardAbility.trigger` 对应的 **ability 下标** 正是它缺的那一格（判据 `B92_战斗判据_B6.md` §4 U1）。
    //     ⛔ 别把「卡表有值」当成「已经接了」（同 `E6` 那段对 `whileInPlayAnim` 的提醒）。
    //
    //  📌 数据口径（逐行读过；⛔ 别在这里抄第二份 → `工具/gen_cards_engine.py` 的 `trigger_ability_indices_of` 上面那段）：
    //     只扫 `cardAbilities(+0x290)`（不含 `activeAbility(+0x260)`）；同一 trigger 可多条 ability；
    //     含 `abilityLogic` 为空的那条（原版只按 trigger 过滤，不看 logic 条数）。
    //     池内现读：`trigger == 200(TriggerOnceIfBoardCriteria)` 的卡 **0 张** ⇒ `UpdateTriggerOnce` 仍是休眠件。
    // ==================================================================================================
    public partial class CardDef
    {
        /// <summary>🆕 v42：一行「一条 `abilityLogic` 的 trigger」（= 原版 `TriggerAbilities` 的选 ability 那一跳）。
        /// <para>`Trigger = -1` = 坏值/缺键（⛔ 不是 `0 ThisCardPlayed`）；`Lg = -1` = 这条 ability 没有 logic 行。｜🆕 v47（2026-11-01 · 写手 `W-B` · 账 `B-211`）：`Ca` = 原版 **`AbilityLogic.chosenAbility`**（`AbilityEffect`）逐 `(ab, lg)` 行一个值；`-1` = 未知（旧表 `version < 47` / `lg == -1` 无 logic 实例 / 键缺失），`0 drawCard` 是**合法真值** ⇒ ⛔ 别把 `-1` 折成 `0`。</para></summary>
        public sealed class TriggerAbilityIndexSpec
        {
            /// <summary>`cardAbilities` 下标。</summary>
            public int Ab = -1;
            /// <summary>`abilityLogic` 下标；`-1` = 这条 ability 没有任何 logic 行。</summary>
            public int Lg = -1;
            /// <summary>原版 `AbilityTrigger` 数值。</summary>
            public int Trigger = -1; public int TriggerValue = -1; public int Ca = -1; public int Ta = -1; public int Pa = -1; public int Fm = -1; public int Mult = -1;   // 🆕 2026-11-03（`B121_D1B` · 账补丁 `账/_parts/B121_D1B.tsv`）：`Pa` = 原版 `AbilityLogic.playersAffected`（`+0x20`）；`Fm` = `AbilityLogic.furtherMultiplier`（`+0x38`）；`Mult` = `AbilityLogic.multiplier.targetsAffected`（`+0x30` → `+0x10`；`0 any` ⇒ 乘数 = 1；`-1` = 未知）。判据 = `AbilityLogic__PlayAbility.c:180-236`（`local_178`）/ `:1440-1451`（`ca 0 drawCard` 按 `pa` 分两侧各来一遍）。⚠️ `-1` = 未知（旧表 / 手写夹具），⛔ 不是 `0`（`0 Both` 是合法真值）。装载口 = `CardDatabase.FillEnchantmentIndexPayload`（`Data/CardDatabase.cs` 文件末）。   // 🆕 2026-11-01（`B115_S5` · 波 1）：`Ta` = 原版 `AbilityLogic.targetCriteria.targetsAffected`（`+0x18`；`AbilityLogic__GetTargets.c` 的 `iVar6`）—— **只有 `ta = 30 (target) / 220` 两档读调用方点的那个目标**（`.c:192-207`），其余档自己派生载体。`-1` = 未知（旧表 / `Lg == -1` / 手写夹具），⛔ 不是 `0`（`0 any` 是合法真值）。今天唯一消费者 = `Core/EnchantmentExecutor_B115.cs`（附魔模板那条路）；卡表主路 `MapTriggerAbilityIndices` **还没写这一格**（`-1` = 未知，逐字旧行为）。⚠️ 同一物理行追加（铁律 18·b）：本文件 `:9436` 等处有 A 行账落点。   // 🆕 v47（`W-B` · `B-211`）：`Ca` = 原版 `AbilityLogic.chosenAbility`（`Assembly-CSharp/AbilityLogic.cs:9`）—— 逐 `(ab, lg)` 行；`-1` = 未知（旧表 / `Lg == -1` 无 logic 实例 / 键缺失），`0 drawCard` 是合法真值 ⇒ ⛔ 别折成 0。  // 🆕 B109/C8（2026-10-31 · 判据 `判据/B109_R18_附魔三判据.md` §2）：原版 `CardAbility.triggerValue // +0x20`（`dump.cs:20340`：`{trigger @0x10; abilityContext @0x14; priority @0x18; playIcon @0x1C; triggerValue @0x20; …}`；`.c` 里 `*(int*)(lVar2+0x20) == 1` 就是它）。⚠️ **`-1` = 缺键/未知**（旧表 —— 现读 `cards_engine.json` **v45 没有这一列**，要重跑生成器；手写夹具同理），⛔ **不是 0**。今天唯一消费者 = 410 去重闩（`Enchantments.ApplyFollowUpResolutionDedup`）；真值里 `trigger==410 ∧ triggerValue==1` 全库只有 1 条（`Hallowed Martyrs`，且它在 abilities 末位 ⇒ 零可观测）。⚠️ 同一物理行追加（铁律 18·b）：本文件 `:9436` 等处有 A 行账落点。
        }

        TriggerAbilityIndexSpec[] _triggerAbilityIndices;

        /// <summary>`triggerAbilityIndices` 列**来自卡表**的正面信号（`false` = 整列**未知** / 旧表 &lt; v42 / 手写夹具）。
        /// ⛔ 与「明确没有（`[]`）」不是一回事 —— 同 <see cref="HasAbilitySummon"/> 的口径。</summary>
        public bool HasTriggerAbilityIndices { get { return _triggerAbilityIndices != null; } }

        /// <summary>由 `CardDatabase.Parse` 在**构造之后**挂载（与 `AttachAbilitySummon` /
        /// `AttachAbilityMutations` 同族；理由 = `CardDef` 构造函数上那四十处账落点，⛔ 不往它加形参）。
        /// `null` = 旧表（未知）。</summary>
        public void AttachTriggerAbilityIndices(TriggerAbilityIndexSpec[] rows)
        {
            _triggerAbilityIndices = rows;
        }

        /// <summary>全部行（`null` = 未知）。消费端一般只要 <see cref="AbilityIndicesForTrigger"/> /
        /// <see cref="TriggerAbilityRowsOf"/>。</summary>
        public TriggerAbilityIndexSpec[] TriggerAbilityIndices { get { return _triggerAbilityIndices; } }

        /// <summary>带 <paramref name="trigger"/> 的那些行（含 `Lg`；原版 `GetAbilitiesForTriggerRawcard` 的列表）。
        /// <para>🔴 **三态**：<c>null</c> = **列未知**（旧表 &lt; v42，判不了）；
        /// 空数组 = **明确没有**这条 trigger；非空 = 这些行。</para>
        /// <para>⚠️ 同一条 ability 有 N 条 logic ⇒ 这里就是 **N 行**（同一 `Ab`）。**⛔ 别去重、别只取第一条**。</para></summary>
        public TriggerAbilityIndexSpec[] TriggerAbilityRowsOf(int trigger)
        {
            if (_triggerAbilityIndices == null) return null;
            List<TriggerAbilityIndexSpec> hit = null;
            for (int i = 0; i < _triggerAbilityIndices.Length; i++)
            {
                var s = _triggerAbilityIndices[i];
                if (s == null || s.Trigger != trigger) continue;
                if (hit == null) hit = new List<TriggerAbilityIndexSpec>(2);
                hit.Add(s);
            }
            return hit == null ? EmptyTriggerRows : hit.ToArray();
        }

        /// <summary>带 <paramref name="trigger"/> 的 **`cardAbilities` 下标**（**去重升序** —— 同一 ability 的
        /// 多条 logic 只算一次；「该跑哪一条 ability」用它，「该取哪一行 logic 的 op」用
        /// <see cref="TriggerAbilityRowsOf"/>）。
        /// <para>三态同 <see cref="TriggerAbilityRowsOf"/>：`null` = 列未知 · 空数组 = 明确没有。</para></summary>
        public int[] AbilityIndicesForTrigger(int trigger)
        {
            var rows = TriggerAbilityRowsOf(trigger);
            if (rows == null) return null;
            if (rows.Length == 0) return EmptyInts;
            // 表按 (ab, lg) 排好序，但**不靠顺序去重**（手工改表 / 老表都可能乱序）。
            var ab = new List<int>(rows.Length);
            var seen = new HashSet<int>();
            for (int i = 0; i < rows.Length; i++)
            {
                if (seen.Add(rows[i].Ab)) ab.Add(rows[i].Ab);
            }
            ab.Sort();
            return ab.ToArray();
        }

        static readonly int[] EmptyInts = new int[0];
        static readonly TriggerAbilityIndexSpec[] EmptyTriggerRows = new TriggerAbilityIndexSpec[0];
    }

    // ============================================================================================
    //  🆕 2026-10-29（第九十八会话 · 波 10 · 执行代理 `B98_K6` · 账 1379 / 1281 的 (a) 格）
    //    「后续结算」行（`chosenAbility ∈ {320 followAfterResolution, 325 followResolutionIfPreviousMeetsCriteria}`）
    //  ⛔ 追加在文件尾（新 partial 块）：`CardDef.cs` 有账落点（现读 86 处，最大 `:9100`）⇒ 只有文件尾零漂移（铁律 18·b）。
    // ============================================================================================
    public partial class CardDef
    {
        /// <summary>这一组 `activeAbilityLogic` 行的 `chosenAbility` **全是「后续结算」标记**吗。
        ///
        /// <para>**为什么这一档没有 op 可挂**：`320` / `325` 不是「这一行做什么」，而是「这次结算完之后
        /// **再跑一次**别处那条 ability」—— 原版 `AbilityLogic__PlayAbility.c:2474` 走
        /// `BattleManager__AddFollowAfterResolution`（`BattleAction` 类型 `0x3a = 58`）→
        /// `BattleManager__ResolveFollowAfterResolution.c:380` → `CardScript__FollowUpResolutionPlayed.c:7`
        /// → `OnTrigger(0x19a = 410)`。我们这一半**已经在别处实现**（`EffectResolver.EmitFollowUpResolution`
        /// ＋ `RuleCore.cs:12884` 的 410 派发，账 517 ② `B97_W28`）⇒ 把它硬配到某条正文 op 上，
        /// 只会把 `ta`/`fm` 贴到一条它并不拥有的 op 上（= 位置假设，本项目红线）。</para>
        ///
        /// <para>**现池唯一命中 = `SW9 Fenrisian Wolf`**（`activeAbilityLogic[0].ca = [320]`，2026-10-29 现扫
        /// `cards_engine.json` v43：全池 `ca ⊆ {320,325}` 的组 **1 个**）。而且**原版自己也不调度它** ——
        /// `EffectResolver.FollowUpSchedulerOf` 的 doc 把 `SW9` 列在「5 张在表外、且原版本身不触发」里
        /// （它的 410 能力在当前 build 的 `abilityLogic` 里找不到任何 320/325）⇒ **没有行为要复刻**，
        /// 本档只把结论从「读不到（`kind-unknown`）」改成一个**说清原因**的值。</para>
        ///
        /// <para>⚠️ 空组 / 某行没有 `chosenAbility` / 出现任何别的 `ca` ⇒ **false**（⛔ 不把「不知道」当「后续结算」）。</para></summary>
        static bool IsContinuationOnlyGroup(List<ActiveAbilityLogicSpec> grp)
        {
            if (grp == null || grp.Count == 0) return false;
            for (int i = 0; i < grp.Count; i++)
            {
                var s = grp[i];
                if (s == null || s.ChosenAbility == null || s.ChosenAbility.Length == 0) return false;
                for (int j = 0; j < s.ChosenAbility.Length; j++)
                {
                    int ca = s.ChosenAbility[j];
                    if (ca != 320 && ca != 325) return false;
                }
            }
            return true;
        }

        // ==================================================================
        //  🆕 2026-10-29（执行代理 `B98_P1` · 判据 卡-16）：**主动能力文本的文案引用 id**
        // ==================================================================
        //  判据 = 原版 `RawCardScript.GetLocalizedAbilityDesc(suffix)`
        //    （`cpp2il/out_cpp2il_dev_ilspy/RawCardScript.cs:2374-2446` ·
        //     `decomp_full/RawCardScript__GetLocalizedAbilityDesc.c:19-27`）：
        //    键 = `"Card_Abilities/" + (activeAbilityTextReferenceId 非空 ? 它 : uniqueId) + suffix`。
        //  消费点 = `SkillPanel.AbilityKeyId`（`Battle/SkillPanel.cs` 类尾，**已落**）⇒ 由
        //    `BattleDriver.ShowSkillPanel` 把本属性传进 `SkillPanel.Show(..., abilityTextReferenceId:)`。
        //  数据 = `cards_engine.json` 的 `activeAbilityTextReferenceId`（现读 2 行非空：SOR30/SOR25）。
        //  🔴 **属性 + 构造后挂载**（同 `AttachCardDescriptionTextReference` 那一族）：⛔ 不新增构造参数
        //    —— 构造函数那 40 处是账的落点，加一格会让它们整体漂移。
        //  ⚠️ 三态：`null` = 列缺席/夹具直建（判不了）；`""` = 明确写了空（⇒ 回退 `Id`）。

        /// <summary>原版 `RawCardScript.activeAbilityTextReferenceId`（`null` = 判不了 / `""` = 没有 ref、回退 `Id`）。
        /// <para>由 <see cref="CardDatabase.Parse"/> 建完卡之后挂上（<see cref="AttachActiveAbilityTextReference"/>）。</para></summary>
        public string ActiveAbilityTextReferenceId { get; private set; }

        /// <summary>构造后挂载口（**只许 `CardDatabase.Parse` 调**；夹具直建时保持 `null` = 判不了）。
        /// <para>⛔ **不要在这里把 `null` 归一成空串** —— 三态要分开（见上面那段注）。</para></summary>
        public void AttachActiveAbilityTextReference(string refId)
        {
            ActiveAbilityTextReferenceId = refId;
        }
    }

    // ==================================================================================================
    //  🆕 v44（2026-10-29 · 执行代理 `B99_W3` · 卡牌 `#11` / 卡-17）
    //     —— `CardDef` 的**数据半**：`abilityEffectTexts`（原版 `CardEffect.effectText` `+0x28`）
    //
    //  🔴 **为什么另起 `partial class CardDef` 块、写在【文件最末】**：完全同 `A4` / `E6` / `v42` 那三段的理由 ——
    //     本文件里已有大量账落点按【行号】引用（现读最大 `CardDef.cs:9100` 一带）⇒ 在类尾插成员会让它们
    //     整体漂移；追加在**文件最末**只增加尾部行号，上面一处都不动（＝预期零漂移，铁律 18·b）。
    //
    //  📌 **判据链**（🥇 = `资料/完全复刻/判据/activeAbilityTextReferenceId_真值.md` §三·2，2026-10-27 实读）：
    //     卡 SO `abilityLogic[].buffEffect.effectText` / `abilityLogic[].handBuff.cardEffect.effectText`
    //       → `CardEffect.effectText`（`d:/2/Warpforge_code/Scripts/Assembly-CSharp/CardEffect.cs:12`）
    //       → `GameStaticData.GetEffectDesc(effect)`（`GameStaticData.cs:1639`）
    //       → term = `"Card_Abilities/" + effectText`（`:1772`）
    //       → `LocalizationManager.GetTranslation(term)` → `ModifyLocalization`
    //       → 🔴 **缺键时【原样返回 `effectText` 本身】**（`:1778-1782`）—— 不是回空串、也不是回键名。
    //     ⇒ 所以这个类只带**原文**（`Src`），拼键与「缺键印原文」都由消费端按上面那条链走
    //       （拼键口 = <see cref="EffectTextTermOf"/>，全仓只此一处，⛔ 别在消费点各写一遍）。
    //
    //  📌 **数据口径**（⛔ 别在这里抄第二份 → `工具/gen_cards_engine.py` 的 `ability_effect_texts_of` 上面那段）：
    //     只扫 `cardAbilities(+0x290)`（不含 `activeAbility(+0x260)` / `alternativeAbility`）；按 `(ab, lg, 挂点)` 出行；
    //     只有 `effectText` **非空**才落行。卡表现读 = **38 行 / 31 个不同值 / 31 张卡**（`cards_truth.json` 逐条对得上）。
    //
    //  ⚠️ **今天没有任何消费者**（消费端 = 技能面板 / 卡面两处，2026-10-29 尚未接线）⇒ **接上之前零行为变化**。
    //     ⛔ 别把「卡表有值」当成「已经接了」。
    //     ⚠️ 数据只有 `--write` 重生成 `cards_engine.json` 之后才在盘上（本代理**不跑**生成器）。
    // ==================================================================================================
    public partial class CardDef
    {
        /// <summary>🆕 v44：一格「效果标题」（= 原版 `CardEffect.effectText`，`Card_Abilities/` 之后的那个 id）。
        /// <para>⚠️ 同一个 `(Ab, Lg)` 可以**两行**（`buffEffect` 与 `handBuff.cardEffect` 各一格）⇒ 查表键是三元组。</para></summary>
        public sealed class AbilityEffectTextSpec
        {
            /// <summary>`cardAbilities` 下标（`-1` = 坏格；本列**不会**出现主动能力那两个哨兵 `-1/-2`）。</summary>
            public int Ab = -1;
            /// <summary>`abilityLogic` 下标。</summary>
            public int Lg = -1;
            /// <summary>`true` = `abilityLogic[].handBuff.cardEffect`；`false` = `abilityLogic[].buffEffect`。</summary>
            public bool IsHand;
            /// <summary>原始挂点名（`"buffEffect"` / `"handBuff"`）—— 诊断用，判据只看 <see cref="IsHand"/>。</summary>
            public string At = "";
            /// <summary>原版 `CardEffect.effectText` **原文**（恒非空：空的那一格不落行）。</summary>
            public string Src = "";
        }

        AbilityEffectTextSpec[] _abilityEffectTexts;

        /// <summary>`abilityEffectTexts` 列**来自卡表**的正面信号（`false` = 整列**未知** / 旧表 &lt; v44 / 手写夹具）。
        /// ⛔ 与「明确没有（`[]`）」不是一回事 —— 同 <see cref="HasTriggerAbilityIndices"/> 的口径。</summary>
        public bool HasAbilityEffectTexts { get { return _abilityEffectTexts != null; } }

        /// <summary>由 `CardDatabase.Parse` 在**构造之后**挂载（与 `AttachTriggerAbilityIndices` /
        /// `AttachAbilityMutations` 同族；理由 = `CardDef` 构造函数上那四十处账落点，⛔ 不往它加形参）。
        /// `null` = 旧表（未知）。</summary>
        public void AttachAbilityEffectTexts(AbilityEffectTextSpec[] rows)
        {
            _abilityEffectTexts = rows;
        }

        /// <summary>全部行（`null` = 未知）。消费端一般只要 <see cref="EffectTextOf"/>。</summary>
        public AbilityEffectTextSpec[] AbilityEffectTexts { get { return _abilityEffectTexts; } }

        /// <summary>三元组查一行；`null` = 没有这一格（或整列未知 —— 先看 <see cref="HasAbilityEffectTexts"/>）。</summary>
        public AbilityEffectTextSpec AbilityEffectTextAt(int ability, int logic, bool isHand)
        {
            if (_abilityEffectTexts == null || ability < 0 || logic < 0) return null;
            for (int i = 0; i < _abilityEffectTexts.Length; i++)
            {
                var s = _abilityEffectTexts[i];
                if (s != null && s.Ab == ability && s.Lg == logic && s.IsHand == isHand) return s;
            }
            return null;
        }

        /// <summary>原版 `CardEffect.effectText` 原文（**三态**）。
        /// <para>· 非空串 = 这一格有标题（键 = `Card_Abilities/` + 它）；</para>
        /// <para>· `""` = **明确没有**（整列在、这一格空 ⇒ 原版不会去取词）；</para>
        /// <para>· `null` = **判不了**（整列未知：旧表 / 夹具直建）。</para>
        /// <para>⚠️ 缺键时**原版原样印这段原文**（`GameStaticData.cs:1778-1782`）⇒ 消费端⛔ 别把 `null`/`""` 当成同一件。</para></summary>
        public string EffectTextOf(int ability, int logic, bool isHand)
        {
            if (_abilityEffectTexts == null) return null;
            var s = AbilityEffectTextAt(ability, logic, isHand);
            return s == null ? "" : (s.Src ?? "");
        }

        /// <summary>`Card_Abilities/&lt;effectText&gt;` 这条**取词键**（判据 `GameStaticData.cs:1772`；全仓唯一拼接口）。
        /// <para>`null`/`""` ⇒ 返回 `null`（没有标题可拼）；否则回 `"Card_Abilities/" + src`。</para>
        /// <para>⚠️ 取不到该键时原版**印 `effectText` 本身**（`:1778-1782`）⇒ 消费端拿 <see cref="EffectTextOf"/>
        /// 的原文做兜底，⛔ 别把整条键名印到屏幕上。</para></summary>
        public string EffectTextTermOf(int ability, int logic, bool isHand)
        {
            var src = EffectTextOf(ability, logic, isHand);
            return string.IsNullOrEmpty(src) ? null : "Card_Abilities/" + src;
        }
    }

    // ==================================================================================================
    //  🆕 v46（2026-11-01 · 第一百一十三会话 · 执行代理 `B113W11` · 反向对账 `B-177`）
    //     —— `CardDef` 的**数据半**：卡级 `cardTargetCriteria`（原版 `RawCardScript.cardTargetCriteria +0x280`）
    //
    //  🔴 **为什么另起 `partial class CardDef` 块、写在【文件最末】**：完全同上面 `B96_GEN` / `A4` / `E6` 那几段 ——
    //     本文件里已有大量账落点按【行号】引用 ⇒ 在类尾插成员会让它们整体漂移；追加在**文件最末**
    //     只增加尾部行号，上面一处都不动。
    //
    //  📌 **本块只加字段 + 挂载口**（白名单：`CardDef.cs` 只加字段与解析）。
    //     ⚠️ **今天没有任何消费者** ⇒ 接上之前**零行为变化**：点选路
    //     （`EffectText.AssignCardTargetFallback` 的「36 格」那半 / `RawCardScript.IsValidTarget` 的等价物）
    //     **另立账**。⛔ 别把「卡表有值」当成「已经接了」。
    //
    //  📌 数据口径（逐行读过；⛔ 别在这里抄第二份 → `工具/gen_cards_engine.py` 的
    //     `card_target_criteria_set_of` 上面那段）：`conditionsFilter` / `excludeCondition` **不在本列**
    //     （它们已经在 `unitConditions` 的 `role="cardtarget"` 行 = `cond`/`ex`，`ab=-3 / lg=-1`）；
    //     本列只装**其余 36 格**（与 v25/v26/v27 那几列同一分工）。
    // ==================================================================================================
    public partial class CardDef
    {
        /// <summary>🆕 v46：卡级 `cardTargetCriteria` 的**其余 36 格**（`null` = 列未知 / 旧表 &lt; v46）。
        /// <para>判据 = `RawCardScript.cardTargetCriteria`（`+0x280`，`TargetCriteria`）；唯一消费者 =
        /// `RawCardScript__IsValidTarget.c:8-44`（`:44` 的 `CheckIfMeetsCriteria(…, cardTargetCriteria, …)`）
        /// ⇒ 语义 = 「**这张卡打出时能点谁**」。⚠️ 与 ability 级 `targetCriteria`（`cardAbilities[].targetCriteria`
        /// / `CardAbility.targetCriteria`）是**两个落点**，⛔ 别混成一个来源。</para>
        /// <para>🔴 三态同其它 criteria 列：`null` = **未知**（旧表 / 手写夹具）；非 null 的
        /// `TargetsAffected == 0`（`any`）是一个**具体的**选择（原版 `GetTargets` 对它直接 `return 1`），
        /// ⛔ 不是「不知道」。逐字段语义 → <see cref="CountSetSpec"/> 的 doc（⛔ 别在这里抄第二份）。</para>
        /// <para>⚠️ `PlayerTurn` 在本格恒 `-1` —— `playerTurn` 属于 `BoardCriteria`，纯 `TargetCriteria`
        /// 结构上没有那一格；消费端⛔ 别拿它当闸。</para></summary>
        public CountSetSpec CardTargetCriteria { get; private set; }

        /// <summary>🆕 v46：这一列**来自卡表**的正面信号（`false` = 整列**未知**：旧表 &lt; v46 / 手写夹具）。
        /// ⛔ 与「明确有一份全 `any` 的 criteria」不是一回事 —— 后者仍是**具体**选择。</summary>
        public bool CardTargetCriteriaVersioned { get; private set; }

        /// <summary>由 `CardDatabase.Parse` 在**构造之后**挂载（与 `AttachTriggerAbilityIndices` 同族；
        /// 理由 = `CardDef` 构造函数上那四十处账落点，⛔ 不往它加形参）。
        /// <c>null</c> = 旧表（未知）。</summary>
        public void AttachCardTargetCriteria(CountSetSpec set, bool versioned)
        {
            CardTargetCriteria = set;
            CardTargetCriteriaVersioned = versioned;
        }

        /// <summary>🆕 2026-11-01（执行代理 `B115_S5` · 波 0）：`cardAbilities[].trigger` 的全量集合 —— **构造之后挂载**的口。
        ///
        /// <para>**为什么需要它**：`LoadEnchantmentTemplates` 造模板 `CardDef` 时走的是不带
        /// `abilityTriggers` 的那个构造重载 ⇒ `AbilityTriggersVersioned` 恒 `false` ⇒
        /// <see cref="AbilityTriggerPresence(int)"/> 恒返回 `-1`（= 未知）⇒ `EffectResolver.HasTriggerSource`
        /// 回落到 `HasAnimTrigger`，而模板的 `_animTimes` 是空表 ⇒ **`EmitCardTrigger` 恒返回 null**
        /// ⇒ `FireEnchantmentAbilitiesByNumber` 在派发前就 `continue`（`EffectResolverPartial_B109E6.cs:108-116`）。
        /// 现读面：86 张模板里 **84 张**落这一档（⚠️ 2026-11-02 `B116_W28` 并集闸订正：原写「85 张模板里 83 张」= 旧分母；新收的 `Z-Sororitas-Raging Storm_enchantment1` 同样落这一档 ⇒ 84/86。池内的 `Pray Enchantment` / DA42 模板走 `Parse()`，不受影响）。</para>
        ///
        /// <para>🔴 **只置 `AbilityTriggersVersioned`，⛔ 不碰 `AbilityTargetsVersioned`**：
        /// 构造形参 `abilityTriggersVersioned` 会把**两列共用那一个版本位**一起置真（见构造函数里那条
        /// 「共用版本位」的警告）⇒ 模板的 `AbilityTargets` 会从「未知（`null`）」变成「**明确空表**」，
        /// 那是**另一处行为变化**（`AbilityTargetsOf` / `TargetsAffected` 的 `-1` 三态会被改写）。
        /// 本方法的语义 = 原版「这张卡恒有 `cardAbilities`」这一列**单独**到位。</para>
        ///
        /// <para><paramref name="triggers"/> 为 `null` ⇒ **不写**（= 未知，⛔ 别把「不知道」折成「没有」）；
        /// 空集合 ⇒ 置版本位但集合为空（= 明确没有 ability，与 `TriggerAbilityRowsOf` 的空数组同口径）。</para>
        /// </summary>
        public void AttachAbilityTriggers(IEnumerable<int> triggers)
        {
            if (triggers == null) return;
            foreach (int _tg in triggers) _abilityTriggers.Add(_tg);
            AbilityTriggersVersioned = true;
        }

        /// <summary>🔴 2026-11-02（执行代理 `B116_W39` · 活状态表 `ENG-16`① 的前置）：**给触发正文的 op 补 `ta`
        /// （`abilityTargets` 那条 `targetsAffected`）**。
        ///
        /// <para>**为什么需要它**：`EffectText.AssignAbilityTargets` 的**片段支**只在
        /// `ta != null && ta.Length == ops.Count`（`taOk`）时按位置挂 `SubjectTargetsAffected`。
        /// 而「同一条 logic 重复 N 次」的正文会被解析器塌成**一条 op + `repeatTimes`**
        /// （实测 `TL30 Tyrannofex`：`ta = [10×8]`、`op.Count == 1`）⇒ 一格都挂不上 ⇒
        /// `op.SubjectTargetsAffected` 留 `-1`。</para>
        ///
        /// <para>**留 `-1` 的后果**（就是 `ENG-16`① 卡住的那一跳）：`EffectResolver.ResolveTargetsCore`
        /// 末尾那条兜底 —— `if (chosen != null && (op == null || op.SubjectTargetsAffected < 0 || …) …)
        /// { list.Clear(); list.Add(chosen); }`（`EffectResolver.cs:1966`）⇒ 只要调用方给了 `chosen`，
        /// **整张目标表就被换成它**。`RuleCore.cs:7058` 的 `Strike` 按原版
        /// `CardScript__ResolveUnitAttacked.c:99-101`（`OnTrigger(0x244, …, actingCard=param_1, targetCard=param_2)`）
        /// 应当传 `chosen: 被打者` —— 改前传了就会把「随机敌人 ×8」换成一个固定目标
        /// （实测净伤 25 → 0，见 `报告/B115_W14_拒支回滚与Tactic判据.md` §三）。</para>
        ///
        /// <para>🔴 **补值的四道闸（缺一条就不补 —— ⛔ 不按位置猜）**：
        /// ① `abilityTargets` 列**已落**（`AbilityTargetsVersioned`）；
        /// ② 这个 trigger 在 `_abilityTargets` 里**恰好一条**（两条 ⇒ 归不到某一行，原版 `CanTriggerAbility`
        ///    逐条各判，我们这一条正文分不出是谁的）；
        /// ③ `ta` **每格全相等且 ≥ 0**（各处一致 ⇒ 「这一条 op 属于哪一行」不影响结论）；
        /// ④ **`ta.Length > ops.Count`**（数据里的 logic 行比解析出的 op 多 —— 就是「塌成一条 + repeat」那一档）。
        ///    反方向（`ta.Length < ops.Count`）**不补**：多出来的 op 在数据里没有对应的 logic 行，
        ///    给它贴一个 `ta` 就是发明。
        /// 只补 `SubjectTargetsAffected < 0` 的 op（已按位置挂上的**一格都不动**）。
        /// ⚠️ **只挂 `ta`，不挂 `TargetCriteriaSet`（36 格）** —— 后者会启
        /// `EffectResolver.ApplyTargetCriteriaFilter` 的整道筛，而「这一条塌进去的 op 该用哪一行的 36 格」
        /// 在数据里同样对不上；本方法只解决 `chosen` 兜底那一格。</para>
        ///
        /// <para>**判据**：原版 `AbilityLogic.GetTargets` 的建池 switch 按**每一条** `abilityLogic` 的
        /// `targetCriteria.targetsAffected` 取池（`d:/2/tools/decomp_full/AbilityLogic__GetTargets.c:184-1079`）；
        /// `TL30` 那 8 行的 `ta` 逐格现读全是 `10`（`cards_engine.json` 的 `abilityTargets` +
        /// `abilityTargetCriteria` 两列）。</para></summary>
        void ApplyUniformTriggerTa(List<EffectOp> ops, string keyword)
        {
            if (ops == null || ops.Count == 0) return;
            if (!AbilityTargetsVersioned || _abilityTargets.Count == 0) return;
            int trg = AbilityTriggerNumber(keyword);
            if (trg < 0) return;
            int[] ta = null; int rows = 0;
            for (int i = 0; i < _abilityTargets.Count; i++)
            {
                var at = _abilityTargets[i];
                if (at == null || at.Trigger != trg) continue;
                if (++rows > 1) return;                       // ② 同一 trigger 有两条 ability ⇒ 不猜
                ta = at.TargetsAffected;
            }
            if (rows != 1 || ta == null || ta.Length <= ops.Count) return;   // ④（含 ta 为空）
            int v = ta[0];
            if (v < 0) return;
            for (int i = 1; i < ta.Length; i++) if (ta[i] != v) return;      // ③ 各行不一致 ⇒ 不猜
            for (int i = 0; i < ops.Count; i++)
                if (ops[i] != null && ops[i].SubjectTargetsAffected < 0) ops[i].SubjectTargetsAffected = v;
        }

        // ================================================================================================
        //  🆕 2026-11-02（执行代理 `B117_W1` · 活状态表 `B117-01`）：**`cardTraits` 的便捷只读口**
        //
        //  背景：原版 `MeetsTraitCriteria` 读的是「当前 trait 表」`+0x128`，而 `CardScript__SetBaseCardTraits.c:37-42`
        //  把 **`cardTraits(+0x230)` 整表**灌进 `+0x128` ⇒ 有两条 trait **只写在 `cardTraits` 列、卡面不印**：
        //    · `SAU7 Canoptek Wraith`：`keywords=["Remnant"]` / `cardTraits=["Unstoppable","Remnant"]`
        //    · `Daemonbreaker`（`e01f4d54…`）：`keywords=[]` / `cardTraits=["Ephemeral"]`
        //  我们的 `CardDef.Has` 只读 `keywords` 列 ⇒ 这两条在原版判得到、在我们这里**静默判不到**（`B117-01` 的病灶）。
        //
        //  ⚠️ **规则仍然只有一处**：本方法是 `HasDefaultTrait` 的**薄封装**（⛔ 别在这里再写一份归一化）。
        //     多出来的只有「数据没喂 ⇒ **出声一次**」这一位（原版那条 `null` 分支根本不存在 ⇒ 我们不许静默）。
        //  🔴 **场上单位请用 `UnitState.HasCurrentTrait`**（= `keywords` ∪ 运行期 ∪ `cardTraits`，且带
        //     残骸档 / 已摘除两道闸）；本方法只是**卡面事实**，⛔ 别拿它顶那个。
        //
        //  ⚠️ 追加在**类尾**（`账/*.tsv` 按 `文件:行号` 引 —— 现读最大落点 `CardDef.cs:9436`，本段在其后）。
        // ================================================================================================
        /// <summary>`cardTraits` 列里有没有这条 trait（**卡面事实**，⛔ 不是场上当前状态）。
        /// <para>判据 = 原版 `RawCardScript.HasDefaultTrait(DefinedTrait)`（见 <see cref="HasDefaultTrait"/>）。
        /// 这里只是加「没喂就出声一次」的薄口。</para></summary>
        public bool HasTrait(string name)
        {
            string why;
            bool hit = HasDefaultTrait(name, out why);
            if (why == null) return hit;
            if (!_warnedNoCardTraits)
            {
                _warnedNoCardTraits = true;
                UnityEngine.Debug.LogWarning("[CardDef] `HasTrait(" + name + ")` 读不到 `cardTraits`：" + why);
            }
            return false;
        }

        /// <summary>见 <see cref="HasTrait"/>：`cardTraits` 没喂时**全进程只吼一次**（夹具会批量造这种卡）。</summary>
        static bool _warnedNoCardTraits;
    }

    // ==================================================================================================
    //  🆕 2026-11-03（执行代理 `B121_WC` · 账 `B120-E03b` · 第 121/122 会话）
    //     —— **督军变身两列**（`transformedWarlordId` / `deckCriteria`）的载体 + `notDeckable` 标记
    //
    //  🔴 为什么另起 `partial class CardDef` 块、写在【文件最末】：同上面 `v46` / `B96_GEN` / `A4` / `E6` 那几段 ——
    //     本文件已有 125 处账落点按【行号】引用 ⇒ 在类尾插成员会让它们整体漂移；追加在**文件最末**只增加尾部行号。
    //     ⛔ **也不往构造函数加形参**（那四十处账落点都在构造函数上）—— 走「构造后挂载」口，
    //     与 <see cref="AttachCardTargetCriteria"/> / <see cref="AttachAbilityTriggers"/> 同族。
    //
    //  📌 判据（第一权威，逐句现读 `d:/2/tools/decomp_full/`）：
    //     · `BattleManager__CheckForHeroDeckTransform.c`（101 行全文）· `BoardAnalysis__DeckMeetsCriteria.c`（101 行全文）
    //     · 字段：`RawCardScript.transformedWarlordId // 0x200` · `RawCardScript.deckCriteria // 0x1F8`
    //       （`d:/2/tools/il2cpp_out/dump.cs:23244`）；`DeckCriteria { TargetCriteria countCriteria +0x10;
    //        StatFilterOptions triggerIf +0x18; int referenceValue +0x1C }`（同 `dump.cs:21785`）
    //     · 语义 / 谁读它 / 为什么今天休眠 → `Core/RuleCorePartial_B96CB.cs` 的「变身」集中注释（⛔ 此处不抄第二份）
    //
    //  🔴 **数据现状 = 本 build 休眠（数据事实，不是缺口）**：原始 SO 1,351 张**两列全空**
    //     （`资料/普查产出_1018/allcards_1350/cards_raw.json` 的 `full_raw` 现扫：
    //      `transformedWarlordId` 非空 **0/1,351**；`deckCriteria` 全部是默认档
    //      `countCriteria.targetsAffected = 0` ⇒ 原版「无条件即满足」那一支）。
    //     ⇒ 生成器**今天一个键都不落**（`工具/gen_cards_engine.py` 的 `transform_of`：两列**成对**落盘，
    //     空 ⇒ 两个键都不出现）⇒ `CardDef` 上恒 `null` / `false`。数据一旦出现，这条链**不改一行**就能跑。
    // ==================================================================================================
    public partial class CardDef
    {
        /// <summary>🆕 原版 `RawCardScript.transformedWarlordId`（`+0x200`）：**要变身成的那位督军**的 `uniqueId`。
        /// `null` / 空 = **这张卡不会让督军变身**（= 今天全池那一档，⛔ 不是「查不到」——两列成对落盘，
        /// 没有目标就等于原版那一格为空）。
        /// <para>⚠️ 它与 <see cref="DeckCriteria"/> **成对**来自数据：真出现「有目标 id、没有 criteria」
        /// 说明数据坏了，`CardDatabase` 会出声。</para></summary>
        public string TransformedWarlordId { get; private set; }

        /// <summary>🆕 原版 `RawCardScript.deckCriteria`（`+0x1F8`）：这张卡当督军时，
        /// 「**这副牌本身**要满足什么构筑条件才变身」。`null` = 这一列没落（数据缺席）。
        /// 🔴 **三态**：`null` = **查不到**（⛔ 不是「不满足」）；非 null 且
        /// `DeckCriteria.CountCriteria.TargetsAffected == 0` = 原版「`any` ⇒ 无条件即满足」
        /// （`BoardAnalysis__DeckMeetsCriteria.c:44-46` 直接 `return 1`）。
        /// ⚠️ 消费端只此一处 = `RuleCore.CampaignHeroTransformDeckMeets`。</summary>
        public DeckCriteriaSpec DeckCriteria { get; private set; }

        /// <summary>🆕 2026-11-03（账 `B120-E03g`）：**这张卡看得见、但进不了任何卡组**。
        /// <para>它是「效果生成的卡 / 变身战术卡」这一类**数据侧标记**：卡池照列（原版对这类卡的表现是
        /// **显示 + 变灰**，见 `Deck/DeckEditorState.cs` 的 `VisibleCards` 头注释）、`CanAdd` 给**独立错误码**
        /// （`DeckError.InvalidCard` → 官方词条 `MenuDeck/Error/InvalidCard`：
        /// 「尝试向卡组添加无效的张牌。」）。
        /// 判据 / 落点 / **为什么不能拿既有的 `inventoryOptions = 5` 顶替** → `DeckRules.IsNotDeckable` 的 doc。</para>
        /// <para>⚠️ `false` 是**绝大多数卡**的常态（含「这一列没落」）—— 它与「明确可进卡组」在行为上不可分，
        /// 所以**不需要** `Versioned` 正面信号（与 <see cref="TransformedWarlordId"/> 同一条口径）。</para></summary>
        public bool NotDeckable { get; private set; }

        /// <summary>由 `CardDatabase.Parse` 在**构造之后**挂载（见本块头「为什么不往构造函数加形参」）。
        /// <paramref name="transformedWarlordId"/> 空 ⇒ 两格一起落空（原版这两列只对「会变身的督军」有意义）。</summary>
        public void AttachTransformData(string transformedWarlordId, DeckCriteriaSpec deckCriteria)
        {
            TransformedWarlordId = string.IsNullOrEmpty(transformedWarlordId) ? null : transformedWarlordId;
            DeckCriteria = TransformedWarlordId == null ? null : deckCriteria;
        }

        /// <summary>由 `CardDatabase.Parse` 在构造之后挂载（`false` = 不拦，与「没这一列」同行为）。</summary>
        public void AttachNotDeckable(bool notDeckable) { NotDeckable = notDeckable; }  public int[] ChosenAbilities { get { return _chosenAbilities; } }  int[] _chosenAbilities;  public void AttachChosenAbilities(int[] chosenAbilities) { _chosenAbilities = chosenAbilities; }  /* 🔶 2026-12-27（会话457）：自己设计（非原版）扩展卡标记 —— `cards_engine.json` 的 `selfDesigned=1`（只 13 张 `TRANSFORM_*`），`CardDatabase.Parse` 构造后挂载；原版 1,129 张恒 false。消费点 = `DeckEditorState.PassesShowInCollection`（官方收藏/编辑卡池不入；引擎/数据库仍保留）。*/ public bool SelfDesigned { get; private set; } public void AttachSelfDesigned(bool selfDesigned) { SelfDesigned = selfDesigned; }   // 🆕 2026-11-03（执行写手 `B121_E03F_DATA` · 账 `B121-E03F` · 用户 2026-11-03 裁定）：卡表 **v32 `chosenAbility` 列**（逐卡 `sorted(set(cardAbilities[].abilityLogic[].chosenAbility))`，`null` = 列缺失/未知）挂进 `CardDef` —— 原版就是这一列的**真值**，我们此前只有 `Data/ForcedAttackRefundMap.cs` 用瘦 DTO 读过它。**加进 `CardDef` 的唯一动机** = 🔶 自设计的 13 张变身战术卡拿它当**效果码**（`RuleCore.WarlordTransformAbilityCode = 900`，落在原版 `AbilityEffect` 枚举 `0..480` 之外）；判据 / 为什么是 900 / 三件东西的分工 → `Core/RuleCorePartial_B96CB.cs` 文件末那一大段（⛔ 此处不抄第二份）。⚠️ 同一物理行追加（铁律 18·b）：本文件账按行号引用 92 处、最深 `:9436`

        // ======================================================================================
        //  🆕 2026-11-03（执行写手 `B121-D4` · 账 `B121-04` / `B121-05`）：
        //    `abilityHeal` / `abilityManaBuff` 的**「唯一一行」取法**
        // ======================================================================================
        //  为什么要它：`EffectOp.AbilityIndex / LogicIndex` 是 `EffectText.AssignAbilityIndices`
        //  按 **`unitConditions` 的 `role="target"` 行**归位的结果 —— 那张卡没有那种行时它**恒 -1**
        //  （实测：`Sawbonez` 这类只有一条 `healCriteria` 的卡就是这样，消费端因此一条都读不到）。
        //  原版没有「哪条 op 属于哪行 logic」这个问题（每条 logic 自己 `PlayAbility`），我们这层是
        //  数据形状的近似 ⇒ 与 `SoleAbilityDamageIs80` **同一条纪律**：**全卡恰好一行**才敢认
        //  （多于一行就分不清哪行属这条 op，⛔ 不猜）。

        /// <summary>全卡**恰好一行** `abilityHeal` ⇒ 返回它；否则 `null`（含整列未知 / 多行）。</summary>
        public AbilityHealSpec AbilityHealSole()
        {
            if (_abilityHeals == null || _abilityHeals.Length != 1) return null;
            return _abilityHeals[0];
        }

        /// <summary>全卡**恰好一行** `abilityManaBuff` ⇒ 返回它；否则 `null`（含整列未知 / 多行）。</summary>
        public AbilityManaBuffSpec AbilityManaBuffSole()
        {
            if (_abilityManaBuffs == null || _abilityManaBuffs.Length != 1) return null;
            return _abilityManaBuffs[0];
        }

        // ======================================================================================
        //  🆕 2026-11-03（执行写手 `B121-D4` · `B121-D5` 报告 §四·1 ③）：
        //    **`Core` 拿「全卡池」的唯一入口**（`Core` 不引用 `Data` ⇒ 只能注入）
        // ======================================================================================
        //  为什么需要：原版 `AbilityLogic.GetCardToSummon.c:47-149` 的「`unitsToSummon` 空 ∧
        //  `chooseCardInPlay` 假」那一支要**扫整个收藏**、按 `CheckIfRawCardMeetsCriteria` 过滤
        //  （= 我们的 `TargetCriteriaEval.MatchesRawCard`）。那张表在 `Data/CardDatabase`，而 `Core`
        //  不能反向引用 `Data` ⇒ 照 `Enchantments.GrantedEnchantmentsProvider` 的先例开一个静态钩子，
        //  由 `CardDatabase` 的静态构造登记（现读那一行：`CardDatabase.cs` 的
        //  `BattleContext.EnchantmentTemplatesProvider = …` 同一句）。
        //  ⚠️ `ruleprobe` 里没人登记（它手读 JSON、不走 `CardDatabase`）⇒ `null` = **未知**，
        //     消费端必须**出声**，⛔ 不许把 `null` 当「空池」（那会把「判不了」静默变成「没有候选」）。

        /// <summary>卡池提供者（`Data/CardDatabase` 登记）。`null` = 没人登记 ⇒ 调用方**出声**，⛔ 不许当空池。
        /// 返回的是数据源自己的列表（⛔ 调用方不许改）。</summary>
        public static System.Func<System.Collections.Generic.IReadOnlyList<CardDef>> RawCardPoolProvider;

        /// <summary>全池快照；`Provider` 没登记 ⇒ `null`（**未知**，不是「空池」）。</summary>
        public static System.Collections.Generic.IReadOnlyList<CardDef> RawCardPool
        {
            get
            {
                var p = RawCardPoolProvider;
                return p != null ? p() : null;
            }
        }
    }

    /// <summary>🆕 2026-11-03（`B121_WC` · 账 `B120-E03b`）：原版 `DeckCriteria`（`dump.cs:21785`）的等价物 ——
    /// 督军变身那道「**这副牌**满不满足」的构筑闸。
    /// <para>形状：`{ TargetCriteria countCriteria; StatFilterOptions triggerIf; int referenceValue; }`
    /// ⇒ <see cref="CountCriteria"/>（36 格，**复用** <see cref="CardDef.CountSetSpec"/> 那一份字段表，
    /// ⛔ 不另写一份）+ <see cref="TriggerIf"/>（`1` 相等 / `2` ≥ / `3` ≤，见 `BoardAnalysis.Mode*`）+
    /// <see cref="ReferenceValue"/>。</para>
    /// <para>⚠️ 与 `CardDef.BoardGateSpec` **不是同一格**：那个是 `BoardCriteria`（有 `countOptions` / `playerTurn`），
    /// 本类只是纯 `TargetCriteria` + 比较档 ⇒ `PlayerTurn` 恒 `-1`（结构上没有，不适用）。</para></summary>
    public sealed class DeckCriteriaSpec
    {
        /// <summary>原版 `DeckCriteria.countCriteria`（`+0x10`，`TargetCriteria`）。
        /// `null` ⇒ 原版 `DeckMeetsCriteria.c:37-39` **return 0**（⛔ 不是「无条件满足」——
        /// 「无条件」那一档是 `TargetsAffected == 0`，这一点别读反）。</summary>
        public CardDef.CountSetSpec CountCriteria;
        /// <summary>原版 `DeckCriteria.triggerIf`（`+0x18`，`StatFilterOptions`：1 `EqualTo` / 2 `EqualOrHigher` / 3 `EqualOrLower`）。</summary>
        public int TriggerIf = CardDef.CountSetSpec.Unknown;
        /// <summary>原版 `DeckCriteria.referenceValue`（`+0x1c`）：要比的**张数**。</summary>
        public int ReferenceValue = CardDef.CountSetSpec.Unknown;
    }

}
