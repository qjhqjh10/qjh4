// CardText.cs — 卡面上的中文文案（显示名 / 关键词 / 效果小字）
//
// **只放显示用的字**：规则、存档、测试、美术文件名一律用英文 `CardDef.Id` / `Name`，一个字都不改。
// 和原版一个路子 —— 原版卡上只存 `refNameId`，显示名走 I2 Localization 的 term 表。
//
// 🔴 **2026-10-10（`A1084`）：本文件不再自己存中文表** —— 那几族（`Names` / `KeywordNames` /
//    `KeywordZhNames` / `FactionNames` / `Phrases` / 效果词）**已整体搬进 `Core/Loc.cs`**
//    （键族见下面那段头部注释），本文件一律**转发**（`Term` / `TermOr`）。
//    理由：它们与 `Loc` 是**两条并行的取值路径** —— 工程红线「两处写同一条规则 = 迟早不一致」。
//
// 中文有**两个来源**，别混：
//   1. **我们自己设计的 26 张卡** → `Core/Loc.cs` 的 `Card_Name/<CardDef.Name>` 那一族，
//      名字是我们自己起的。
//   2. **原版 1131 张卡** → 卡表里的 `CardDef.NameZh` / `DescZh`
//      （`数据/卡牌翻译/zh_cards.json` → `工具/gen_cards_engine.py` → `cards_engine.json`）。
//      ⚠️ 那是**原版的文案**，走的是和原版美术一样的口径：**个人使用、不进发布版本**，
//      而且它和 `cards_engine.json` 里的英文 `desc` 一样是**已进仓库的卡牌数据**
//      （红线第 4 条讲的是「原版解包资源与直接衍生物留在本地」，这条数据在 2026-09-12 之前就已经在仓库里了，
//      本次只是把中文和它并到一起，**没有新开口子**）。真要发布，两份一起换掉。
//
// ⚠️ 走中文的前提是**两个**：① **拿得到中文字体资产**（`TmpFont.Available`）—— 自写的 5×7 点阵字库
//    一个汉字也画不出来；② **当前语档就是中文**（`Loc.Current == AvailableLanguages.Chinese`）。
//    两条缺一条就**自动回英文**（不会出现「汉字变方块/空白」，也不会出现「选了 English 卡面还是中文」）。
//    🔴 **2026-10-18 更正（铁律 5）**：原来这里只写第 ① 条、`Zh` 也只判字体 —— 而**中文字体资产早已进仓库**
//      ⇒ `Zh` **恒真** ⇒ **切成 English 之后，卡名/阵营/关键词/效果文字/`Phrases` 兜底那 17 条仍是中文**
//      （只有走 `Loc.T` 的件会变）。原版有语言选择器 ⇒ 选了英文就该是英文，故补上第 ② 条。
//    建字体资产时统计要烘哪些字走 `AllChinese()`（那个**不看当前语言，永远给中文** —— ⛔ 别把它也闸上）。
using System.Collections.Generic;
using RuleEngine;

namespace CardPresentation
{
    public static class CardText
    {
        /// <summary>当前显示中文吗。**两个条件都满足才算**：① 拿得到中文字体资产 ② 当前语档是中文 —— 见文件头。
        /// ⚠️ 改这个属性会**连带**卡名/阵营/关键词/效果文字/短语那一族的行为（它们都走 `Term`/`TermOr`，
        /// 而那两道闸判的就是它）⇒ 改完要并排比（铁律 10⑥）。</summary>
        public static bool Zh
        {
            // 🔴 **2026-10-18 更正（铁律 5）**：原来只有 `TmpFont.Available` 一项 ⇒ 字体资产一进仓库它就**恒真**，
            //   「选了 English」对它毫无影响（**拿字体闸当语言闸**）。补上语档那一项。
            get { return TmpFont.Available && Loc.Current == AvailableLanguages.Chinese; }
        }

        // ==================================================================
        //  🔴 **2026-10-10（`A1084`）：本文件那几张中文表【已整体搬进 `Core/Loc.cs`】**
        //
        //  **搬走的是哪几族**（键名 + 出处逐族写在 `Core/Loc.cs` 那一块的头注释里）：
        //    `Card_Name/<CardDef.Name>`（26 张自造卡）· `Card_Trait/<canonical 键>`（74 个关键词）
        //    · `Armies/<CardDef.Faction>`（16 个阵营）· `Battle/Phrase/*`（12 条 HUD 短语 + `TurnLabel`）
        //    · `CardEffect/*`（效果小字 + 技能卡面板整句的构件）。
        //
        //  **为什么**：它们与 `Loc` 是**两条并行的取值路径**（工程红线：两处写同一条规则 = 迟早不一致）。
        //    搬完 ⇒ **判据只此一份**，本文件一律**转发**（见下面那两个转发口 `Term` / `TermOr`）。
        //
        //  🔴 **搬表【必须】同批处理的两件**（普查 §5.3·1 点名的静默失败面）——
        //    ① **`AllChinese()`**：它是**字体语料**的唯一来源（`Editor/TmpSetup.Corpus()` 读它）。
        //       搬完已改成**内转 `Loc.AllChinese()`**（见文件末尾）⇒ 搬走的这几族**照样进语料**（只多不少）。
        //    ② **`Zh`**：**字体闸 + 语言闸**二合一，转发一律经它（`Term` / `TermOr`）。
        //    ⛔ 少做① ⇒ `TmpSetup` 那条覆盖自检**静默失去覆盖面**（`CheckCoverage` 只会说「全过」）。
        //
        //  ⚠️ **`KeywordZhAliases`（`装甲` / `爆破` + 2026-10-23 `C4` 那批旧词）【留在本文件、没搬】** ——
        //    它**不上屏**，只参与「卡面这一段印过没有」的比对；搬走会让那批卡重复印一遍关键词
        //    （判据见它自己那段注释）。
        //  ⚠️ **本文件里剩下的中文字面量**（🔴 2026-10-23 订正：原来这里写「只剩 `KeywordSegment` 那两个句读符」，
        //    **不成立** —— `KeywordZhAliases` 里一直是中文，只是它**只进不出**）：
        //    ① `KeywordSegment` 的两个句读符 `"。"` / `"："`（跟着语档走，不是词条）；
        //    ② `KeywordZhAliases` 的**旧词别名**（**比对输入**，不是显示字 —— 命中只 `continue`）。
        //    判断「还有没有漏搬的」照这两条查：`grep` 代码位的中文串，应只剩这两处。
        // ==================================================================

        // ---- 键前缀（**只此一份**：本文件的转发与 `Editor/CardBaseDemo.cs` 的断言都读它）----
        //      ⚠️ 断言里**写字面量**跟这些常量对，⛔ 别拿常量去断常量（同义反复，两边一起改照样绿）。

        /// <summary>卡名词条的键前缀。族名照原版（原版那 8 条 `Card_Name/{EC21,EC57,…}` 是异画特例），
        /// 🔶 自己设计（非原版）：自造 26 张卡的卡名词条键名（`Card_Name/` 族下自拟） · 原版两张本地化表都查不到这 26 张卡 · 自造那 26 张卡时一并自拟（`RuleEngine/Data/StarterCards.cs:26`）；执行代理 G4 2026-10-26 打标，原始拍板人未记｜原注：我们自造那 26 张的**键名自拟**（原版两张表都查不到）。</summary>
        public const string CardNameTermPrefix = "Card_Name/";
        /// <summary>关键词词条的键前缀。**族 = 原版**（`GameStaticData.TraitNameToString` 拼的就是它）；值取不到。</summary>
        public const string TraitTermPrefix = "Card_Trait/";
        /// <summary>阵营词条的键前缀。**族 = 原版**（`Armies/<Faction>`，表① 里那 14 条 mTerm 全在）。</summary>
        public const string ArmyTermPrefix = "Armies/";
        /// 🔶 自己设计（非原版）：HUD 短语词条键前缀 `Battle/Phrase/`（自拟族） · 原版两张表里没有这一族键（原版判据拿不到） · 执行代理 G4 2026-10-26 打标（`报告/G4_自设计打标_第5轮.md`）；原始拍板人未记｜原注：<summary>HUD 短语词条的键前缀（**自拟族**；另立键、不复用 `Battle/BattleEnd/*` 与 `Battle/Tips/*`）。</summary>
        public const string PhraseTermPrefix = "Battle/Phrase/";
        /// 🔶 自己设计（非原版）：效果小字 / 技能卡面板整句的键前缀 `CardEffect/`（自拟族） · 原版两张表里没有这一族键（原版判据拿不到） · 执行代理 G4 2026-10-26 打标（`报告/G4_自设计打标_第5轮.md`）；原始拍板人未记｜原注：<summary>效果小字 / 技能卡面板整句的键前缀（**自拟族**）。</summary>
        public const string EffectTermPrefix = "CardEffect/";

        /// <summary>`TurnLabel` 那一条的键（数字在中间 ⇒ 单独一条，值是 `第 {0} 回合` / `TURN {0}`）。</summary>
        public const string TurnLabelTerm = PhraseTermPrefix + "TurnLabel";

        // ==================================================================
        //  🆕 2026-09-15：**关键词段**（卡面上「关键词 + 图标」那一段）
        // ==================================================================
        //
        // **为什么要有它**：原版卡面把关键词**印在效果文字前面**
        // （`〔盾〕Armour 1. 〔箭〕Flank. Rally: Stun an enemy`），而我们的 `desc` 是 OCR 来的、
        // 常常只剩后半段 —— 实测 **1130 张里 306 张**的关键词在 `desc` 里一个字都没有
        // （`资料/PnP卡图_逐张对账_0915.md` §四·E）。补在**表现层**，
        // **不去改 `desc`**：`desc` 是引擎解析效果用的原文，动它会改结算。

        /// <summary>🔴 **2026-10-10（`A1084`）：那张 62 条的 `KeywordZhNames` 表已整体搬进 `Core/Loc.cs`**
        /// （键 = `Card_Trait/&lt;canonical 键&gt;`，族名照原版 `GameStaticData.TraitNameToString` 的拼法）。
        /// ⚠️ 同时**合并掉**了原来那张 12 条的 `KeywordNames`（那 12 个键是这 62 个的**子集**、值逐字相同）
        /// —— 原先两张表并存 ⇒ 同一个词两条路，正是本文件头部那条「两处写同一条规则」。
        /// ⛔ 别在本文件重建任何一张关键词表（加/改词一律去 `Loc.cs` 那一块）。</summary>
        static string TraitTerm(string canonicalKey)
        {
            return TraitTermPrefix + canonicalKey.Trim().ToLowerInvariant();
        }

        /// <summary>关键词 → **中文名**；**查不到返回 null**（调用方不许猜）。
        /// <para>🔴 **恒中文、不看语档**（与改前逐字同口径）—— 调用方自己决定要不要：
        /// `KeywordSegment` 拿它当「中文档那一列」，`TipText.Trait` 拿它当**规则书文案表的键**
        /// （那张表按中文名索引）。⇒ 显示层要跟语档走请用 <see cref="KeywordDisplay"/>。</para>
        /// <para>⚠️ 表里没有这个键 ⇒ **出声一次**（走 `Loc.T` 那条去重通道）后返回 `null` —— ⛔ 不许回键名，
        /// 那会让卡面印出 `Card_Trait/lord commander`（`KeywordSegment` 判「认不出」靠的就是 null）。</para></summary>
        public static string KeywordZh(string canonicalKey)
        {
            if (string.IsNullOrEmpty(canonicalKey)) return null;
            string t = TraitTerm(canonicalKey);
            if (Loc.HasEntry(t)) return Loc.ZhOf(t);
            Loc.T(t);                       // 缺键：出声 + 记账（⛔ 不是静默）
            return null;
        }

        /// <summary>关键词 → **英文名**（`KeywordEn` 的显示那一半）。
        /// <para>🔴 **恒英文、不看语档** —— 与 `KeywordEn` 同口径（`KeywordSegment` 在**中文档**下也拿英文名
        /// 去比「效果正文里已经写过没有」，见那里的 `other`）。⇒ 这里取的是**英文那一列**，不是 `Loc.T`。</para>
        /// <para>👉 **要按语档取显示名**（关键词 tooltip 的标题）请用 <see cref="KeywordDisplay"/>。</para></summary>
        public static string KeywordDisplay(string canonicalKey)
        {
            if (string.IsNullOrEmpty(canonicalKey)) return null;
            string t = TraitTerm(canonicalKey);
            if (Loc.HasAnyTerm(t)) return Term(t);          // 三档一起算（2026-10-31 B105_R6：Card_Trait/* 有 31 条不在手写 Table ⇒ 旧 HasEntry 返 null，卡面印裸名）
            Loc.T(t);
            return null;
        }

        /// <summary>关键词的**英文**显示名。表里那一条的英文列 = 改前 `KeywordEnExceptions` 那 6 条例外
        /// （`Can't Attack` / `Hunt Mark` / `Long Range` / `Blood Thirst` / `Dark Pacts` / `Spirit Stone`）
        /// 与「首字母大写」那套兜底的**合并结果**（两张表已并进 `Loc`，见上）。
        /// <para>⚠️ 表里没有这个键 ⇒ 仍按**首字母大写**还原 —— 那是**兜底、不是原版写法**（与改前逐字相同），
        /// 而且 `Editor/BattleScene.cs` 有一条断言就钉着它（`KeywordZh("lord commander") == null`
        /// 且 `KeywordEn("lord commander") != null`）。</para></summary>
        public static string KeywordEn(string canonicalKey)
        {
            if (string.IsNullOrEmpty(canonicalKey)) return null;
            string s = canonicalKey.Trim();
            string t = TraitTerm(s);
            if (Loc.HasEntry(t)) return Loc.EnOf(t);        // ⚠️ 恒英文（`EnOf` 不跟语档）
            Loc.T(t);
            return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        /// <summary>同一个关键词在我们数据里的**别的中文写法**（判「已经印过没有」时要一起看）。
        /// 只收**确认出现过**的（`grep card_stats.json` 抄出来的），不是同义词大典。</summary>
        static readonly Dictionary<string, string[]> KeywordZhAliases = new Dictionary<string, string[]>
        {
            { "armour", new[] { "装甲", "护甲" } },   // `装甲` = 更早的正文写法；`护甲` = **2026-10-23 前的词条值**（见下面 C4 那段）
            // 🔴 2026-09-15 加（逐张并排验收查出来的）：`Blast` 在 `KeywordZhNames` 里是「**爆裂**」，
            //    而 `descZh` 里写的是「**爆破**」⇒ 判「没出现过」⇒ 卡面印成「爆裂 2。爆破 2。」**重复一遍**。
            //    **影响 5 张**（`AM13/AM28/AM34/AM37/AM54`，逐张开原图核过）。
            //    ⚠️ 这条**必须两个方向都收**：只收「爆裂」会让 `descZh` 写「爆破」的那批重复印，
            //       只收「爆破」会让写「爆裂」的那批重复印 —— 所以两个词都当「已印过」。
            //    🔴 2026-10-23（`C4`）：词条值已换成官方 **爆炸** ⇒ 再补 `爆裂`（换词前的词条值），否则那 12 张又重复印。
            { "blast", new[] { "爆破", "爆裂" } },

            // ==================================================================
            //  🔴🔴 **2026-10-23（`C4`）过渡补丁：`Core/Loc.cs` 42 条换官方值之后，旧词别名**
            //
            //  **病灶**：`KeywordSegment` 判「这一项正文里声明过没有」用的是**当前**词条
            //  （`KeywordZh(key)` → `Loc` 的 `Card_Trait/*` 中文列）。2026-10-23（`C1`）把 42 条中文
            //  换成官方值之后，**卡面 `descZh` 仍是早期自译**（那些字的迁移属卡牌线余额）⇒
            //  正文写「路标石。潜行。」而词条已是「灵魂石 / 隐身」⇒ 判不出「已声明」⇒
            //  卡面印成「**灵魂石。隐身。路标石。潜行。**①…」（同一关键词印两遍）。
            //  实测波及 **77 张卡 / 84 个卡-关键词对**（`C1` 报告 §五·3），本表逐条按「键 → 旧词」补齐。
            //  ⚠️ 本批**现算**（2026-10-23 · 全池 1,127 张 · 判据 = `keywords` 含该键 且 `descZh` 含该旧词）：
            //     **21 个键 / 113 张卡 / 130 个 (卡,旧词) 对** —— 比 `C1` 的 84 大，因为 `C1` 那 17 键的表
            //     **漏了两个确实会重复印的键**（`companion` 伴生 `TAU28` · `tide` 潮涌 7 张）、
            //     以及**两族换了词却没进那 17 键**的（`armour` 护甲 **30** 对 · `blast` 爆裂 **12** 对 ——
            //     这两族原来只有「装甲 / 爆破」那一条**别的**写法，换词后旧词反而没人兜）。
            //     ⛔ **`sentry` 哨戒故意不收**：全池只有 1 对（`UM92`）且那是**效果宾语**（不是声明）⇒
            //        收了也是空转（判据见下面 `AlreadyInHay` 那段）。
            //
            //  **这张表【只参与去重、不上屏】**（先读代码确认过）：唯一消费点 = 下面 `AlreadyInHay`，
            //  而它唯一的调用点在 `KeywordSegment` 里是 `if (zh && AlreadyInHay(hay, key)) continue;`
            //  —— 命中只 **`continue`（跳过这一项）**，**从不产生任何输出字**。⇒ 加词**不会**改变
            //  卡面印出来的字，只改变「这一项印不印」。⛔ 别把它接到显示路径上（那会印出旧词）。
            //
            //  **收词原则（本表老规矩，照旧）**：只收**实测在 `descZh` 里出现过的旧词**
            //  （2026-10-23 全池 1,127 张现算）。⇒ 换过词而**零命中**的那 6 个键
            //  （`blind` 失明 / `fast` 迅捷 / `invulnerable` 无敌 / `markerlight` 标记光 /
            //   `remnant` 残骸 / `vulnerable` 脆弱）**不收** —— 今天没有一张卡的正文写它们，
            //  收了只会扩大「误判成已声明」的面。
            //  ⚠️ 另外**逐卡核过「不会误伤别的键」**：没有一张卡出现「本键的旧词 == 同卡另一键的**新**词条」的
            //     撞车（例：`mob` 旧词 `群体` 恰是 `pack` 的新词条 —— 全池**零张**卡同时带 `mob` 与 `pack`）。
            //  🔴 且 `AlreadyInHay` 已收成「**声明过**才算」（与判据①同一个口）⇒ 旧词只作**效果宾语**的
            //     `ASH78 Warp Spider Exarch`（`…+1 [远程]和潜行。` = 授予的能力，不是声明）**不会**被误当声明
            //     —— 卡面声明行该印的 `隐身。` 照印（这就是上面 `sentry` 不收的同一条道理）。
            //
            //
            //  🔴🔴 **2026-10-23（执行代理 `A2` 现核）：上面「卡面 `descZh` 仍是早期自译 ⇒ 会重复印」这条【前提】，
            //    在【显示路径】上不成立 —— 本表今天**零承载**，留着当**安全网**。**（以下为实测，不是推断）**
            //    · 卡面正文自 `A1945`（2026-10-19）起**优先取官方 `Card_Description/<卡 id>`**（`BattleDriver.FaceTextFull`）；
            //      而官方 `Card_Description` 中文列里那批旧词**命中 0/1127**（2026-10-23 现算：护甲·天赋·爆裂·潜行·
            //      路标石·典籍·护盾·猛击 全 0）⇒ 旧词只活在 `cards_engine.json` 的 `descZh` 列、**不进渲染**。
            //    · 官方正文里的关键词多半是 `[[枚举名]]` 记号 ⇒ 先由 `DeclaredByOfficialMark` 去重。
            //    · 现算：「**只**靠本表的别名才判成已声明」的 (卡,关键词) 对 = **0** ⇒ 拆掉本表今天也不会重复印。
            //    ⛔ 结论不变的两条：本表**只参与去重、不上屏**；`AlreadyInHay` 收成「声明过」那一笔**照旧算数**
            //      （它挡的是「宾语被当声明」那类**另一条**路，与旧词无关）。
            //    📌 同批查出的**真**偏离（⛔ 本批没动，另记账）：官方正文**不提**某些 `keywords` 时 `KeywordSegment` 仍补一枚章
            //      —— 现读 6 个 (卡,关键词) 对；PnP 例证 = `D:/2/Warpforge部队卡片/Genestealer Cult/2天赋/Warpforge_44_Deadliest-Killer.png`
            //      卡面**不印 `Ephemeral`**，而我们补 `短暂的。`。详见 `资料/普查产出_1023e/A2_卡牌三件.md` §3·2。
            //  **这是过渡补丁，根治不在这里**：卡面 `descZh` 迁到官方文本（带 `[[枚举名]]` 记号）之后，
            //  `DeclaredByOfficialMark` 会自动接管去重 ⇒ 本段可以整段删掉（留着也无害：旧词在新文本里不再出现）。
            //  ⛔ 别把「迁移 `descZh`」当成不用做 —— 那正是本补丁要掩盖的那笔账（铁律 11）。
            //
            //  逐条判据 = `资料/普查产出_1023c/官方中文全量收口_执行报告.md` §一·① 的「我们（旧）→ 官方（新）」对照表。
            // ==================================================================
            { "artifice",    new[] { "巧技" } },     // → 工匠
            { "backlash",    new[] { "反噬" } },     // → 反击
            { "codex",       new[] { "典籍" } },     // → 圣典
            { "companion",   new[] { "伴生" } },     // → 伙伴（`TAU28`；`C1` 那 17 个键的表里**漏了**它，本批现算补上）
            { "ephemeral",   new[] { "临时" } },     // → 短暂的（全池 12 张，逐张核过都是段首声明 `临时。…`）
            { "ferocity",    new[] { "狂暴" } },     // → 凶残
            { "longrange",   new[] { "远射" } },     // → 远程
            { "mob",         new[] { "群体" } },     // → 暴群（`GOF9/GOF14/GOF70`，正文 `群体：…`）
            { "pack",        new[] { "兽群" } },     // → 群体
            // ⛔ `sentry` 哨戒**不收**：全池唯一一对（`UM92`）是效果宾语（`获得哨戒 2`），不是声明 ——
            //    收了只会扩大「误判成已声明」的面；那张卡面该印的 `哨兵 2。` 照印。
            { "shield",      new[] { "护盾" } },     // → 盾牌
            { "slay",        new[] { "斩杀" } },     // → 消灭
            { "sniper",      new[] { "狙击" } },     // → 狙击手（新词条含旧词作前缀，两个方向都判得到）
            { "stealth",     new[] { "潜行" } },     // → 隐身
            { "stimulation", new[] { "激励" } },     // → 刺激
            { "strike",      new[] { "猛击" } },     // → 攻击
            { "synapse",     new[] { "突触" } },     // → 突触节点（新词条含旧词作前缀）
            { "talent",      new[] { "天赋" } },     // → 才能
            { "tide",        new[] { "潮涌" } },     // → 潮汐（7 张 `GOF1/4/6/55/79`+`SW9`；`C1` 那 17 个键的表里**漏了**它）
            { "waystone",    new[] { "路标石" } },   // → 灵魂石
        };

        /// <summary>同义词/旧词表里，有没有一条**在正文里声明过**（⇒ 这一段不用再补）。
        /// <para>🔴 **2026-10-23（`C4`）：判据从「出现过」收成「声明过」**（`DeclaredInBody`，与上面判据①**同一个口**）。
        /// 改前是裸 `IndexOf` —— 那会把**效果的宾语**当成声明，正是 `A1345` 修掉的那个病，只是换到别名这条路上。
        /// **实测反例（裸比「出现过」会静默少印一个关键词）**：
        /// · `ASH78 Warp Spider Exarch`（**今天就在表里**）正文 `…获得 +1 [攻击]、+1 [远程]和潜行。`
        ///   —— `潜行` 是**效果的宾语**，而声明行**有** `Stealth`（`keywords` = `Waystone`/`Stealth`）
        ///   ⇒ 裸比会把该印的 `隐身。` 整项吞掉。
        /// · `UM92 Firestrike Servo-Turret` 同族（正文 `誓言 3：获得哨戒 2。` 而声明行有 `〔哨戒〕Sentry 2.`，
        ///   `Editor/CardFaceProbe.cs:92` 逐字转录）—— 这条正是本批**把 `sentry` 排除在表外**的依据。
        /// ⚠️ 收窄**没有丢覆盖**（2026-10-23 全池现算）：22 个键共 **131** 个 (卡,旧词) 命中里
        /// **129** 个是**声明**位置（段首 / 句读符后 / `<br>` 后 / `[…]` 内 / 引号内），只有上面那 2 个是宾语；
        /// 而老别名 `装甲`（今天 0 命中）/`爆破`（1 命中、是声明）**一个都不受影响**。</para></summary>
        static bool AlreadyInHay(string hay, string key)
        {
            string[] alts;
            if (KeywordZhAliases.TryGetValue(key, out alts))
                foreach (var a in alts)
                    if (DeclaredInBody(hay, a)) return true;   // 「声明过」而非「出现过」（`A1345` 同一口径）
            return false;
        }

        /// <summary>
        /// 拼出**卡面那段关键词**（原版印在效果文字**前面**）。`keywords` = 单位/卡的 canonical 键表
        /// （`UnitState.Keywords` 或 `CardDef.Keywords`），`body` = 效果正文（用来判「哪些已经印过了」）。
        ///
        /// 三条判据（**只在这一处**）：
        /// ① 🔴 **只补 `body` 里没【声明】过的** —— `Lychguard` 那种 `desc` 本身就等于关键词列表的，一个字都不补；
        ///    ⚠️ **2026-10-21（`A1345`）：「出现过」已收成「声明过」** —— 改前是「正文里**随便哪儿**出现过这个词就跳过」，
        ///    于是效果的**宾语**也被当成了声明（`UM74` 的 `Gain Sentry 2` 把 `Sentry 2.` 整项压掉）
        ///    ⇒ 判据搬进 <see cref="DeclaredInBody"/> / <see cref="IsDeclarationAt"/>（三种形状 + 量与残差都写在那儿）；
        /// ② **只补有显示名的**（`KeywordZh`/`KeywordEn` 查得到）—— `lord commander` 这类表外词**不补**；
        /// ③ 数值**只有带数值的关键词才印** —— 走**徽标那同一个入口** `Badges.CarriesValue`
        ///    （出处规则书「带数值」列）。
        ///    🔴 **两处传的实参（2026-10-11 `A1332` 接上两档 → `A1341` 补齐第三档）**。
        ///    ⚠️ **下面用的是 `CarriesValue` 那边的档号，与上面本方法自己的 ①②③ 不是一回事**：
        ///    · 徽标那一档（`Badges.For:288`）传 `(kv.Key, kv.Value, numericKeys)`；
        ///    · **卡面关键词行**（本方法，见下面 `:253` 那一行）传 `(key, kv.Value, numericKeys)`
        ///      —— `numericKeys` = **本方法末尾那个带默认值的可选形参**。
        ///    ⇒ **两处今天都接满它那三档**：
        ///    **① 「卡面原文里写了数字」**（来源 = `CardDef.NumericKeywords`；卡面这条路靠**调用方传进来**）
        ///    · **② 「引擎当前值 ≥ 2」** · **③ 「那张硬编码表」**。
        ///    ⛔ **两处必须同批改**（只改一处 = 静默偏一半）——
        ///    本方法**光加形参不够**，`BattleDriver.FaceTextFull` 那一行必须传 `c.NumericKeywords`。
        ///    ✅ **改前后逐张等价**（全池 1126 张现读：三个口径分别 **9 / 9 / 12 键**，
        ///    `①∖③ = ∅`、`②∖③ = ∅` ⇒ 逐张过门槛 **0 处不同**）——
        ///    接上 ① 这一档**今天不会多印一个数字**，它是为了「卡池哪天出现**带数字、又不在 ③ 表里**的词」
        ///    时**这一处不再静默漏印**（`A1332` 立的账）。
        ///    ⛔ **别再照「判据同徽标」去改 `Badges.CarriesValue` 的分支就以为这边跟着变** ——
        ///    真判据**只在 `CarriesValue` 一处**，这边唯一还能和它拉开的就是「调用方忘传 `numericKeys`」
        ///    （`A1332` 的现场；`A1341` 已把生产调用点补上）。
        ///
        /// ④ 🆕 2026-09-21：**每个词前面要加它自己的图标**（原版卡面印的就是「图标 + 词」）。
        ///    ⚠️ 走到这里才补的，全是 `body` 里**一个字都没提过**的关键词 —— 也就是原版卡面
        ///    **只有图标那一行**能体现的（`Aeldari/3部队/Warpforge_20_Howling-Banshee.png` 逐张核过：
        ///    卡面 `◈Waystone.  ⬇Flank.` —— 这两个词 `desc` 里一个都没有，卡面照样带图标印着）。
        ///    认不出图的（`Badges.SpriteOf` 返回 null）**照旧只印词、不猜图**（工程红线）。
        ///    判据转调 `Badges.SpriteOf`（**只此一份**，别名表也在那儿）—— 别在这儿另写一张。
        ///    ⑤ 每一项还包一层 **`&lt;link=规范键>`** —— 原版就是这么干的
        ///    （`GameStaticData__TraitNameToString.c:84-109` 整项套 `&lt;link=&lt;DefinedTrait枚举名>>`，
        ///    由 `TextTooltipController__GetTraitTooltip.c:30,35-36` 命中后弹 trait tooltip）。
        ///    ⇒ 悬停关键词语出解释那条路（`TipText.Trait`）**就靠这层 link**，别删。
        ///    ⚠️ **link id 用我们的规范键**（`armour`/`rally`…），不用原版的枚举名 ——
        ///      原版那串是 `DefinedTrait` 的成员名，我们查的是自己的表（`TipText.Trait`），
        ///      **两套名字一一对应但不必逐字相同**。
        ///
        /// ⑥ 🆕 **2026-10-21（`A1375`）：收尾符按「带不带正文」分** —— 带正文的关键词（判据表 =
        ///    `CardDef.BodyKeywords`）印 **`X:`**（中文档 `X：`），其余仍印 `X.`（中文档 `X。`）。
        ///    **为什么**：原版卡面就是「`图标+词` + 冒号 + 正文」——
        ///    `⟳Flying. ⚡Rally: ⟳Stun an enemy`（`DA39 Dark Talon` 亲读，`A1367` 那一笔的研究对象）。
        ///    改前一律 `. ` 收尾 ⇒ 凡走**裸写正文**那条路（`CardDef.CollectBareKeywordBody`，
        ///    `CardDef.cs:465`；离线复算全池 1126 = **93 张**）的卡都少一个冒号。
        ///    ⚠️ **A 路（`desc` 自带 `Rally: …`）一个字都不变** —— 那个词在 ① 就被剔掉了，走不到这一行。
        ///    ⚠️ **每一项自己带收尾符**，不再由末尾统一补 —— 因为次序是排过的、带正文的词不一定在最后
        ///       （`Maelon Dhrost` 的规范键序 `duty` < `regiment`，卡面却印 `Regiment: … Duty: …`）。
        ///    ⚠️ 判据只有**这一处**（`IsBodyKeyword` + 本方法）；⛔ 别在 `CardView`/`CardIcons` 那边
        ///       另判一次「这个词要不要冒号」（两处写同一条规则 = 迟早不一致）。
        ///
        /// ⚠️ 🔴 **2026-10-11（`A1406`）就地订正（铁律 5）：原来这里写「顺序按 canonical 键排序；
        ///    卡面本来该按卡自己的顺序印，但**数据里没有那个顺序** ⇒ 这是我们挑的」——
        ///    后半句【不成立】：那个顺序**就在卡表 `keywords` 数组的先后**里，实测 69 张可比卡上
        ///    数组序对 **67** 张、字母序只对 **21** 张（**零退步**）。⇒ **本方法现在按枚举顺序输出**
        ///    （= 数组序），⚠️ **别再加 `Sort`**；实据与那条依赖说明写在下面 `parts` 收尾那一段。
        /// </summary>
        public static string KeywordSegment(IEnumerable<KeyValuePair<string, int>> keywords,
                                            bool zh, string body,
                                            IReadOnlyCollection<string> numericKeys = null)
        {
            if (keywords == null) return "";
            string hay = body ?? "";
            // 🆕 2026-10-17（`N42`）：**非中英语档** —— 词取官方 13 语言表的当前那一列（缺 ⇒ 英文名）。
            //   ⚠️ 中/英两档一个字节都不许变（`lang13` 恒 false ⇒ 走改前那两条原路）。
            var cur = Loc.Current;
            bool lang13 = cur != AvailableLanguages.Chinese && cur != AvailableLanguages.English;
            var parts = new List<KeyValuePair<string, string>>();   // (排序键, 印出去的那段)
            var seen = new HashSet<string>();
            foreach (var kv in keywords)
            {
                string key = kv.Key;
                if (string.IsNullOrEmpty(key)) continue;
                // 🔴 2026-10-23（卡牌线 `A8`）：**卡面不印**的那几个词**不参与补印**（判据与逐张表 → `NeverSupplement`）。
                if (NeverSupplement.Contains(CanonicalKey(key))) continue;
                string word = zh ? KeywordZh(key)
                            : (lang13 ? (Loc.Lang13Current(TraitTerm(key)) ?? KeywordEn(key))
                                      : KeywordEn(key));   // ②
                if (string.IsNullOrEmpty(word)) continue;
                if (DeclaredInBody(hay, word)) continue;   // ①
                // 🆕 2026-10-19（`A1945` 方案 A）：**官方 `[[枚举名]]` 也算「声明过」** ——
                //   官方正文写 `[[frenzied]]` / `[[rage]]` / `[[markOfChaos]]`，渲染出来的词是
                //   `Destroyer` / `Penitence` / `Dark Pact`（`Card_Trait/*`），而**规范键**是
                //   `destroyer` / `penitence` / `darkpact`（`Badges.KeyOf` 的四条别名）。
                //   纯文本比对只看得到 `frenzied`、看不到 `Destroyer` ⇒ 会把同一枚关键词**再补一遍**
                //   （卡面印两遍：`Destroyer. … Destroyer. …`）。这里按 `Badges.KeyOf(枚举名)` 归一后比规范键。
                //   ⚠️ 只在 hay 里**真有 `[[`** 时才可能命中（老 `desc` 0 处；官方那一代为 14 张
                //   `[[frenzied]]`/`[[rage]]` 卡）⇒ 对非官方文本零影响。
                if (DeclaredByOfficialMark(hay, key)) continue;
                // 中文卡面里 `Flying` 也可能写成英文（数据里两种都有）—— 两个写法都判一次
                // 🆕 非中英语档的 `other` 仍取**英文名**：正文可能是「官方那一列缺 ⇒ 回退英文 `Desc`」
                //    那一档，那时只比当前语言的词会把英文正文里已经写过的同一个词再补一遍（重复印）。
                string other = zh ? KeywordEn(key) : (lang13 ? KeywordEn(key) : KeywordZh(key));
                if (!string.IsNullOrEmpty(other) && DeclaredInBody(hay, other)) continue;
                // ⚠️ 我们的中文数据里**同一个词有两种写法**（`护甲` / `装甲` 都有，
                //    见 `Lychguard` 的「装甲 2」与 `Heavy Intercessor` 的「护甲 1」）——
                //    只按一种判会在另一种写法上**补出重复的一段**。这里补一张**同义写法**表。
                if (zh && AlreadyInHay(hay, key)) continue;
                // ③ 走徽标那个**同一个入口**（`Badges.CarriesValue`）—— ⛔ 别在这儿另写一张表/另一套分支
                //    （两处写同一条规则 = 迟早不一致，`A1332` 就是这条）。
                //    ⚠️ 实参 `(key, kv.Value, numericKeys)`：`kv.Value` 让「判不判」与「印几」**同源**；
                //    `numericKeys` = 本方法的**可选形参**（`A1341` 接上；生产调用点
                //    `BattleDriver.FaceTextFull` 传 `c.NumericKeywords`）。
                //    ⚠️ **默认值是 `null`** ⇒ 没传的自检调用点仍是老行为（见上面 ③ 那一段）。
                //    **三档全接**（与 `Badges.For` 那一路同口径），且**不动任何一张卡的输出**
                //    （全池 1126 张 0 处不同，离线复算见 `A1332` / `A1341` 报告）。
                if (kv.Value > 0 && CardPresentation.Badges.CarriesValue(key, kv.Value, numericKeys)) word += " " + kv.Value;   // ③ + 「值 ≥ 2」+「原文带数字」三档
                if (!seen.Add(word)) continue;
                string sprite = CardPresentation.Badges.SpriteOf(key);                                // ④
                // 🔴 **每一项要包 `<nobr>`**（原版就是这么写的）：`<nobr><sprite …>词</nobr>`。
                //    不包的话 TMP 会把图标与词**拆到两行**（图标留在上一行行尾、词掉到下一行）。
                //    出处（全量反编译 `d:/2/tools/decomp_full/`）：`GameStaticData__TraitNameToString.c:75-76`
                //    = `<nobr>` + sprite + 本地化词 + `</nobr>`，**图标与词之间不加空格**。
                //    ⚠️ 原版标签写的是**不带引号**的 `<sprite name=Atlas_trait_icon_armour>`
                //       （真值样本 `bundle_menus_assets_all/MonoBehaviour/MonoBehaviour_-9193901185350865183.json`
                //       的 `m_text`：`'<sprite name=Atlas_trait_icon_fast>5d 20h 15m'`）。
                //       我们**保留引号**：图名走的是我们自己的图集（`Art/traits/` 的文件名，不是
                //       `Atlas_trait_icon_*`），而且卡面另一条路 `CardIcons.Rewrite` 也是带引号的写法
                //       —— 两条路写法要一致，别只改一处。
                // 🆕 2026-10-25（`K4`）：**没有图的那一项也要包 `<nobr>`** —— 原版两条分支
                // （`GameStaticData__TraitNameToString.c` 的粗体 / 非粗体）**都**是
                // `Concat("<nobr>…", …, "</nobr>")`，包的是「图标 + 词」整项；我们原来只在有图那支包，
                // 于是「认不出图」的词（`Badges.SpriteOf` 返回 null）可能被 TMP 拆到两行、
                // 和同段里其它的词**不在同一行**（可见的排版不一致）。
                string item = string.IsNullOrEmpty(sprite)
                            ? "<link=" + key + "><nobr>" + word + "</nobr></link>"
                            : "<link=" + key + "><nobr><sprite name=\"" + sprite + "\">" + word + "</nobr></link>";
                // 🔴 **2026-10-21（`A1375`）：收尾符按「这个词带不带正文」分** ——
                //    带正文的印 `X:`（中文档 `X：`），其余仍印 `X.`（中文档 `X。`）。
                //    判据表 = `RuleEngine.CardDef.BodyKeywords`（**只此一份**，走本文件末尾的 `IsBodyKeyword`，
                //    ⛔ 别在这儿另写一张词表）。
                //    · **卡面实证**：`Rally: …`（`DA39 Dark Talon` 亲读）· `Ferocity: …`（`SW4 Blood Claw`）·
                //      **同一个词段里一个带正文、一个不带**：`Armour 1. Strike: …`（`BL46 Maulerfiend`，
                //      `资料/卡表核对_卡图提取/Chaos__1.md:72`）—— 带正文的换冒号、不带的仍是句号。
                //      逐张对卡面 **84/85 张带正文的关键词印的都是 `X:`** → `资料/普查产出_第十四会话/查证_A1355与A1367.md` §二。
                //    · **数据侧旁证**：全池 1126 张里「(卡,词) 对」带 `X:` 前缀 **194** 个 vs 裸写 **95** 个
                //      ⇒ `X:` 是这张卡表自己的**主流写法**，裸写是少数。
                //    · **A 路不受影响**：`desc` 自带 `Rally: …` 的卡，那个词在上面 ①（`:238` 那条
                //      「正文字里已经出现过 ⇒ 跳过」）就被剔掉了，根本走不到这一行 —— ⛔ **别动那条闸**。
                //    ⚠️ **收尾符留在 `</link>` 外面**（与改前同一个位置）⇒ 悬停命中区一个字不变。
                item += IsBodyKeyword(key) ? (zh ? "：" : ":") : (zh ? "。" : ".");
                parts.Add(new KeyValuePair<string, string>(word, item));
            }
            if (parts.Count == 0) return "";
            // 🔴 **2026-10-11（`A1406`）：这里原来按【规范键字母序】排 —— 那是错的，已删。**
            //
            //  **判据（现读实测，逐卡拿卡面转录比对）**：卡面**声明行**的次序 = 卡表 `keywords`
            //  **数组的先后**。实测口径：全池「卡面声明行 ≥2 项、我们也印 ≥2 项」的卡 **69 张**，
            //   · **字母序**与卡面对得上的只有 **21 张**（**48 张错**）；
            //   · **`keywords` 数组序**对得上的 **67 张**（那 2 张「对不上」是**我们自己核对脚本的口径差**：
            //     `ASH82` 卡面印 `Concussive` 而我们规范键是 `Concussion`；`SAU73` 卡面转录漏了
            //     `Regeneration 2` 那一项 —— 两处**次序本身都是对的**）；
            //   · 🔴 **没有任何一张卡是「字母序对、数组序错」** ⇒ **这个改法零退步**。
            //  ⚠️ **卡面出处**：`资料/卡表核对_卡图提取/_还原效果文字.md`（29 个子代理逐张看卡图抄的，
            //     徽记处写成 `Word Word` 双写 ⇒ 次序就在串里）。典型反例：`ASH20 Howling Banshee`
            //     卡面 `Waystone. Flank. Rally: …` 而我们印 `Flank. Waystone. `。
            //
            //  🔑 **「那个顺序」在哪 —— 就是 `keywords` 数组的先后，别再写「数据里没有那个顺序」**
            //     （这句老话在 `A1406` 之前一直挂在下面那段注释里，**已被证伪**）。
            //     它经 `KeywordTable.Parse` 变成 `CardDef._keywords`（`kws[name] = value`，**从不删键**），
            //     而 .NET `Dictionary` 的**枚举顺序 = 条目数组的索引序 = 插入顺序**（无删除时）
            //     ⇒ 这里**按枚举顺序输出**就是数组序。
            //     ⚠️ **这条依赖要钉住**（`IconSetup.Verify` 的 ⑦b：合成卡 `["Vanguard","Shield"]`
            //        —— 字母序会是 `Shield` 在前、数组序才是 `Vanguard` 在前）。
            //     ⛔ **别再往这里加 `Sort`** —— 那正是本笔删掉的那行。
            var outParts = new List<string>(parts.Count);
            foreach (var p in parts) outParts.Add(p.Value);
            // 🔴 **每一项自己带收尾符**、不再由这里统一补 `. `（`A1375`）——
            //    因为次序是**卡面自己的**（上面那一段），**带正文的那个词不一定排在最后**：
            //    `AM41 Maelon Dhrost` 卡面印的是
            //    `RegimentRegiment: Draw a Stratagem. DutyDuty: Lower the cost …`
            //    （`资料/卡表核对_卡图提取/AstraMilitarum__2.md:13`）⇒ 照改前那种「末尾统一补 `. `」
            //    的写法，`Regiment` 会被印成 `Regiment.`（冒号落在没正文的 `Duty` 上 = 印反）。
            //    ⚠️ 形状逐字核对：英文档靠**分隔空格 + 末尾一个空格**还原改前（`Flying. Rally: ⏎`）；
            //       中文档改前就是**无分隔符 + 末尾一个 `。`**（`装甲 1。飞行。`）⇒ 这里也同形。
            return zh ? string.Join("", outParts.ToArray())
                      : string.Join(" ", outParts.ToArray()) + " ";
        }

        // ==================================================================
        //  🔴 **2026-10-23（卡牌线 `A8`）：卡面【不印】的关键词 —— 不参与「补印」**
        // ==================================================================
        //
        // **病灶**：`keywords` 里有、官方正文里没声明 ⇒ 本方法会**补**一段（这正是它的用途：
        //   OCR 的 `desc` 常把声明行整行丢了）。但有四个 (卡, 关键词) 对的原版卡面**根本不印**那个词
        //   ⇒ 我们补出来就是**多印**。
        //
        // **判据 = PnP 成品卡图（铁律 7：印不印只认它）**，逐张亲读（2026-10-23 `A8`）：
        //   · `f45dd537…` **Deadliest Killer**（`Genestealer Cult/2天赋/Warpforge_44_Deadliest-Killer.png`）
        //     —— 正文 `Deal 6 damage to an enemy troop. If it dies, draw a troop`，**无 `Ephemeral`**
        //   · `4959cd9e…` **Experimental Bio-Horrors**（`…/Warpforge_16_Experimental-Bio-Horrors.png`）
        //     —— `Choose a Genomic Enhancement and put it in your hand`，**无 `Ephemeral`**
        //   · `e9952f50…` **Vox-Hacker**（`…/Warpforge_29_Vox-Hacker.png`）
        //     —— `Choose a 〔图〕 Sabotage and add it to the enemy hand`，**无 `Ephemeral`**
        //   · `461354d9…` **Hardwired Destruction**（`Necron/2天赋/Warpforge_02_Hardwired-Destruction.png`）
        //     —— `Give 〔近战+1〕 and 〔远程+1〕 to a friendly unit until your next turn`，**无 `Ephemeral`**
        //   ⇒ **这 4 张是当前池里「`Ephemeral` 没在正文声明、需要补印」的【全部】**（现算：103 张带
        //     `Ephemeral` 的卡，其余 99 张的官方正文自己就印了 —— 要么明文写 `Ephemeral`，
        //     要么写官方记号 `[[ephemeral]]`，见 `DeclaredByOfficialMark`）。
        //     ⇒ 规则落成「**`Ephemeral` 只在正文里声明过时才出现**」，对这 4 张 = 不印、对其余 99 张 = 无影响。
        //
        // 🔴 **⛔ 别把这条扩成「Ephemeral 一律不出现」**：它**确实**会印在卡面上 ——
        //   反例亲读 `Necron/4计策/Warpforge_26_Reanimate.png`：正文就是
        //   `〔图〕Ephemeral. Reanimate a friendly 〔图〕Remnant`。本条只压「**补印**」那一半。
        //
        // ⚠️ **同族的另外两条不能跟着一起压**（卡面**印**，我们补得对 —— 同样是逐张亲读的）：
        //   · `GOF76` **Mozrog Skragbad** 的 `Stomp` —— `Orks/1督军/Warpforge_02_Mozrog-Skragbad.png`
        //     正文 `〔图〕Stomp. 〔图〕Talent: Da Bigger Dey Iz…`（官方正文漏了，我们补得对）
        //   · `GOF27` **Boss Zagstruk** 的 `Talent` —— `Orks/1督军/Warpforge_02_Boss-Zagstruk.png`
        //     正文 `〔图〕Talent: Worst Temper`（官方**英文列**有 `[[talent]]`、中文列整段丢了 ⇒ 补得对）
        //   ⇒ ⛔ **不许一刀切**：按「卡面印不印」分类，不是按「我们补没补」分类。
        //
        // 📌 **灭自证**（断言 → `Editor/IconSetup.cs` 的 ⑰）：`Ephemeral` 被压住的同时，
        //   `stomp` / `talent` **必须仍然补得出来**（否则「凡是没声明就都不补」也会让上面那 4 张变绿）。
        static readonly HashSet<string> NeverSupplement = new HashSet<string>
        {
            "ephemeral",
        };

        /// <summary>关键词 → **规范键**（本文件押「补印白名单」用）。判据只此一处 = `Badges.KeyOf`
        /// （`Ephemeral` → `ephemeral`；别名那几条 `frenzied→destroyer` 等也在那儿）。认不出 ⇒ `null`。</summary>
        static string CanonicalKey(string key)
        {
            return string.IsNullOrEmpty(key) ? null : CardPresentation.Badges.KeyOf(key);
        }

        // ==================================================================
        //  🔴 **2026-10-21（`A1345`）：判据① 从「正文里出现过这个词」收成「正文里【声明】过这个词」**
        //
        //  **病灶**（`A1345` 拆出来的）：`UM74 Firestrike Servo-Turret`（2026-10-18 `W28` 改官方显示名）的卡面是
        //  `〔远射徽〕Long Range. 〔哨戒徽〕Sentry 2. 〔誓约徽〕Oath 3: Gain 〔哨戒徽〕Sentry 2`
        //  —— 而我们的 `desc` 只有效果句 `Oath 3: Gain Sentry 2`（**声明行整行没进 `desc`**，
        //  见 `资料/普查产出_第十三会话/W5a_A1331修Oath前缀.md`）。
        //  改前判据①拿**整条 `desc`** 比词 `Sentry`，而 `Gain Sentry 2` **恰好含它**
        //  ⇒ 判「正文提过了」⇒ **`Sentry 2.` 整项印不出来**（那是效果的**宾语**、不是声明）。
        //  ⚠️ 同族被误压的**实测 20 张卡**（逐张拿成品卡图核过，清单见报告）：
        //  `ASH31`（`Flying.` 整项没印）· `TAU20`（少了 `Long Range.`）· `UM78`（少了 `Armour 1.`）…
        //  ⇒ 卡面那一段**少印一个关键词**，是「与原版不符」，按铁律 11 要做。
        //
        //  **改法**：判据① 改为问「**正文里已经【声明】过这个词吗**」——
        //  这正是**引擎自己那一份口径**（`CardDef.CollectBareKeywordBody` 的门 ①/①-bis
        //  判的就是「正文里有没有 `X:` 声明头」「引号里那种算不算」），
        //  也是**图标链**那一份口径（`工具/gen_icon_plan.py` 的 `KEYWORD_SCAN` / `KEYWORD_SCAN_ZH`
        //  要求「段首 + 可选数字 + `:`/`.`」）。⇒ 三处**同一个概念**，⛔ 别再各写一份。
        //
        //  **三条「算声明」的形状**（`IsDeclarationAt`，逐条都有出处）：
        //    (a) **包在 `[…]` 里** —— 那是**图标记号**（`EffectText.NormalizeIconPrefix` 同一口径，
        //        `[Codex] …` 语义等于 `Codex:`）⇒ 例 `UM_Death_from_Above` / `GOF_Stomp_Em`（`[Mob]`）。
        //    (b) **落在成对引号里** —— 那是「**授予别人的**能力」，不是本卡的声明
        //        （`CardDef.CollectBareKeywordBody` 门 ①-bis 同一口径）⇒ 例 `BL4 Helspear Assault`
        //        的 `Your Warlord gains "Blast 2 and Slay: …"`（`Slay:` 是给战帅的）。
        //        ⚠️ 引号集合 = 引擎那份 `["']` **加**全角 `“`/`”`（我们中文那半用的是全角，
        //        例 `BL4.descZh` = `…获得“爆裂 2 与斩杀：…”`）—— 不加就漏掉中文那一半。
        //    (c) **段首** —— 前导只有空白、且前面是开头或句读符（`. 。 ; ； , ，` 与换行）
        //        ⇒ 例 `Oath 3:` / `Long Range.` / `护甲 1。`。
        //
        //  **量过的面**（离线复算全池 1126 张 × 2 语档，脚本 `D:/tmp/c2a1345/diff.py`）：
        //  改前会补的 (卡,键) 对 **770 → 810**；**真正变的只有 36 个 (卡,语档) / 20 张卡**
        //  ⇒ 逐张拿 `资料/卡表核对_卡图提取/_还原效果文字.md`（**卡面逐张转录、徽记处是双写**）
        //  对过：**17 张是「改前少印了声明行里的词」、改后与卡面逐项吻合**。
        //  🔴 **3 张是残差、已在账里记明**（⛔ 别当成已解）：`SOR72 Adelaide the Serene`（把句中授予的
        //  `Flank.`/`Shield.` 提到了段首）· `UM78 Chapter Champion`（`Vanguard.` 同）·
        //  `AM54 Thermal Weaponry`（`Armour 1.`/`Blast 3.` 同，它是一张**战术卡**、卡面根本没有声明行）。
        //  **根因** = 我们的数据里**没有「哪些词属于声明行」这一列**（`keywords` 那一列是从 OCR 来源表来的、
        //  **同时收了句中出现的记号**，见 `工具/gen_cards_engine.py` 的注释）⇒ 这 3 张要另找判据。
        //  ⚠️ **安全方向**：这三条只会让**该印的词提到段首**（图标是卡面上有的那一枚），**不会给错图标**。
        //
        //  🔴 **2026-10-12 就地订正（铁律 5 · 第二十一会话 · 写手 `C1`）：上面那「3 张残差」**今天只剩 `SOR72` 一张**
        //     —— 另两张已由**数据侧**的改动消除（判据 = 现读 + PnP 成品卡图，出处
        //     `数据/游戏数据/cardface_fixes.json` 的 `_2026-10-12_A1621_A1625_段首词与DA37任务点`，
        //     以及 `资料/历史/A表已收口_第二十会话.md` 的 `A1611`）：
        //     · **`UM78 Chapter Champion`** —— 它的 `keywords` 现读是 **`['Armour 1','Codex']`**
        //       （`Vanguard` 被清掉了；`Armour 1` 在卡面**确实是声明行那一个**：段首
        //       `〔盾〕Armour 1. Codex: …`，本方法补它**是对的**）⇒ 段首不再多印 `Vanguard.`。
        //       ⚠️ 句中那两枚（`Gain 〔盾〕Armour 1 and 〔旗〕Vanguard`）改由**图标计划表**画
        //       （`工具/gen_icon_plan.py` 的 `_A1613_GAP` / `BARE_TOKEN_BY_RULE`）—— 本方法**不管**那两枚。
        //     · **`AM54 Thermal Weaponry`** —— `keywords` 现读是 **`[]`**（无声明行）⇒ 本方法返回空串、
        //       一枚都不补；卡面那两枚（`Give 〔爆炸〕Blast 3 … give it 〔盾〕Armour 1`）同样由计划表画。
        //     · **`SOR72 Adelaide the Serene`**（⛔ **仍开着 = 本类唯一残差**）—— 它的 `keywords`
        //       **必须**留着 `Flank`/`Shield`（`Flank` = 打出当回合即可攻击、`Shield` 要 `RemoveAll(Shield)`
        //       才消耗 ⇒ **从 `keywords` 拿掉会改玩法**，见 `资料/普查产出_第二十会话/C3_卡牌尾巴_数据侧.md` §三·2）
        //       ⇒ 本方法仍会把 `Flank.`/`Shield.` 提到段首，而卡面（`Sorotitas/3部队/Warpforge_08_Adelaide-the-Serene.png`
        //       亲读）段首**只有 `〔翼〕Flying.`**、那两枚在**句中**（`6〔信仰〕 Gain 〔侧翼〕Flank and 〔眼〕Shield.`）。
        //       ⇒ 修它要一个**「这个词属于声明行吗」的逐卡判据**，而**本方法拿不到卡 id**
        //       （签名 `(keywords, zh, body, numericKeys)`、生产调用点 `BattleDriver.FaceTextFull:11869` 手上有 `c.Id`）
        //       ⇒ 两条路都不在本批白名单里：① 加形参 + 改调用点（`BattleDriver.cs`）；② 把判据落进
        //       `cardface_fixes.json` / `gen_cards_engine.py`（**数据侧**）。**如实记在账上**（`A1622`）。
        // ==================================================================
        /// <summary>这个词是不是**已经在正文里声明过**（⇒ 不用再补一遍）。
        /// <para>判据 = <see cref="IsDeclarationAt"/>，⛔ 不是「正文里随便哪儿出现过这个词」——
        /// 那正是 `A1345` 的病（效果的**宾语**被当成了声明）。</para>
        /// <para>⚠️ 同时传 `word` 与 `other`（中英两个写法）时各调一次，与改前同一个调用形状。</para></summary>
        static bool DeclaredInBody(string hay, string word)
        {
            if (string.IsNullOrEmpty(hay) || string.IsNullOrEmpty(word)) return false;
            int i = 0;
            while (i <= hay.Length - word.Length)
            {
                int p = hay.IndexOf(word, i, System.StringComparison.OrdinalIgnoreCase);
                if (p < 0) return false;
                if (IsDeclarationAt(hay, p, word.Length)) return true;
                i = p + 1;
            }
            return false;
        }

        /// <summary>🆕 2026-10-19（`A1945` 方案 A）：hay 里有没有一条官方 `[[枚举名]]`，
        /// 归一后**等于** <paramref name="canonicalKey"/>。
        /// <para>归一走 `Badges.KeyOf` —— **与徽标同一张别名表**（`frenzied→destroyer` ·
        /// `rage→penitence` · `markOfChaos/markOfSlaanesh→darkpact` · `concussive→concussion`）。
        /// 两处写同一条规则迟早不一致 ⇒ ⛔ 别在本文件另抄一张。</para>
        /// <para>`((…))` / `$$…$$` 不参与：本判据只管 `[[关键词枚举名]]` 这一种声明。</para></summary>
        static bool DeclaredByOfficialMark(string hay, string canonicalKey)
        {
            if (string.IsNullOrEmpty(hay) || string.IsNullOrEmpty(canonicalKey)) return false;
            int i = 0;
            while (i < hay.Length - 3)
            {
                int a = hay.IndexOf("[[", i, System.StringComparison.Ordinal);
                if (a < 0) return false;
                int b = hay.IndexOf("]]", a + 2, System.StringComparison.Ordinal);
                if (b < 0) return false;
                string token = hay.Substring(a + 2, b - a - 2).Trim();
                if (token.Length > 0
                    && string.Equals(CardPresentation.Badges.KeyOf(token), canonicalKey.Trim(),
                                     System.StringComparison.OrdinalIgnoreCase))
                    return true;
                i = b + 2;
            }
            return false;
        }

        /// <summary>`hay[pos .. pos+len)` 这一处算不算「关键词声明」。三种形状见上面那一大段的 (a)(b)(c)。
        /// ⚠️ 匹配口径是**区分大小写的 Ordinal** 查引号（引号是标点、与词的大小写无关），
        /// 词本身的比对在 <see cref="DeclaredInBody"/> 里已经是 `OrdinalIgnoreCase`。</summary>
        static bool IsDeclarationAt(string hay, int pos, int len)
        {
            // (a) 包在 `[...]` 里 = 图标记号声明
            if (pos > 0 && hay[pos - 1] == '[' && pos + len < hay.Length && hay[pos + len] == ']')
                return true;
            // (b) 落在成对引号里 = 「授予别人的能力」（引擎门 ①-bis 的口径 + 全角引号）
            foreach (System.Text.RegularExpressions.Match m in QuotedSpan.Matches(hay))
                if (m.Groups[1].Index <= pos && pos + len <= m.Groups[1].Index + m.Groups[1].Length)
                    return true;
            // (c) 段首（前导只有空白，前一个字符是句读符或就是开头）
            int k = pos - 1;
            while (k >= 0 && (hay[k] == ' ' || hay[k] == '\t')) k--;
            if (k < 0) return true;
            if (hay[k] == '.' || hay[k] == '。' || hay[k] == '．' || hay[k] == ';' ||
                hay[k] == '；' || hay[k] == ',' || hay[k] == '，' || hay[k] == '\n' || hay[k] == '\r')
                return true;
            // 🔴 **2026-10-15（第三十二会话）补：`<br>` 收尾也算段首。**
            //   为什么要有它：原版那代文本（官方 `Card_Description/*` 模板）用 `<br>` 断行，
            //   于是「`天赋：凯恩之怒。`」这种**声明**前面那个字符是 `>`、不是句读符
            //   ⇒ 上面那一行判不出来 ⇒ 那个词被当成「正文里没声明过」、
            //   由 `KeywordSegment` **再补一遍** ⇒ 卡面**印两遍**。
            //   实测 `ASH34 Avatar of Khaine`（`keywords:["Armour 2","Talent"]`、正文
            //   `护甲 2。<br>②：获得爆裂 6 和伪装。<br>天赋：凯恩之怒。`）：我们印
            //   `〔天赋〕天赋。 〔护甲〕护甲 2。…〔天赋〕天赋：凯恩之怒。`（`天赋` 两次），
            //   而 PnP 成品卡 `Aeldari/3部队/Warpforge_42_Avatar-of-Khaine.png` 只印一遍。
            //   PnP 是**内容**的尺子（铁律 7 / 铁律 10 第 3 条）⇒ 以卡面为准。
            //   ⚠️ 方向上它只会让 `DeclaredInBody` **更容易**为真 ⇒ 只会**减**关键词段里那些项，不会新增。
            return EndsWithLineBreak(hay, k);
        }

        /// <summary>`hay[..k]`（含下标 `k`）的结尾是不是一个 `<br>` / `<br/>` / `<br />` 标签。
        /// <para>判据：往左找到最近的 `<`，中间那截只允许是 `br` 及其空白与斜杠。</para></summary>
        static bool EndsWithLineBreak(string hay, int k)
        {
            int lt = hay.LastIndexOf('<', k);
            if (lt < 0 || k - lt > 5) return false;      // `<br>`=3 · `<br/>`=4 · `<br />`=5
            string inner = hay.Substring(lt + 1, k - lt - 1).Replace(" ", "").Replace("/", "");
            return string.Equals(inner, "br", System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>成对引号里那段（**含**全角 `“”` —— 我们中文那半用的是全角）。
        /// 形状照 `CardDef.CollectBareKeywordBody` 门 ①-bis 那条 `["']([^"']+)["']`，只多收一对全角引号。</summary>
        static readonly System.Text.RegularExpressions.Regex QuotedSpan =
            new System.Text.RegularExpressions.Regex("[\"“']([^\"”']+)[\"”']");

        /// <summary>这个（**规范键**）是不是**带正文**的触发关键词 —— 判据表 = `CardDef.BodyKeywords`
        /// （**只此一份**，⛔ 别在本文件另写一张词表；表改这里跟着改）。
        /// <para>🔴 **2026-10-10（第十四会话 · `A1404`）：本文件原来自己遍历了一遍
        /// `CardDef.BodyKeywords`**（因为 `CardDef.IsBodyKeyword` 当时是 `private`、跨类取不到）——
        /// 那个方法**已开成 `public`** ⇒ 这里**直接转调它**，一处判据。
        /// ⚠️ 转调后匹配口径 = `CardDef.IsBodyKeyword` 的**精确等值**（`ecstasy` 是、`ecstasy 5` 不是）。
        /// 改前这里用 `OrdinalIgnoreCase`，**对现有输入等价** —— 本方法收到的一律是
        /// `KeywordTable.Normalize` / `KeywordTable.Parse` 出来的规范键（`CardDef._keywords`，全小写，
        /// `CardDef.cs:3033` 那句 `ToLowerInvariant`）。</para>
        /// <para>**用途只此一处**：`KeywordSegment` 决定收尾符印 `.` 还是 `:`（`A1375`）。</para></summary>
        static bool IsBodyKeyword(string canonicalKey)
        {
            if (string.IsNullOrEmpty(canonicalKey)) return false;
            return RuleEngine.CardDef.IsBodyKeyword(canonicalKey);
        }

        // ==================================================================
        //  效果小字 / 技能卡面板整句 —— **词全在 `Core/Loc.cs`**（族 = `CardEffect/*`，`A1084` 搬的）
        //
        //  改前这里是 16 个 `const string`（`伤害`/`治疗`/`对`/`造成`/`点伤害`…），拼句子时**按语序手工串**。
        //  🔴 **为什么整句建键、而不是「一个词一条键 + 代码拼」**：中英**语序不同**
        //  （中文「为{1}回复 {0} 点生命」/ 英文「Restore {0} health to {1}」）⇒ 拿词拼就必然要按语档分支写两套语序。
        //  ⇒ 表里存的是**整句模板**，`{0}` = 数量、`{1}` = 目标词（目标词自己也走 `CardEffect/Target/*`）。
        //  ⚠️ 这 16 个常量的中文**已逐字搬进 `Loc`**（`CardEffect/Short/*` · `CardEffect/Target/*` ·
        //     `CardEffect/Sentence/*`）⇒ 它们的字照样进字体语料（`AllChinese()` 内转 `Loc.AllChinese()`）。
        // ==================================================================

        // ==================================================================
        //  HUD 固定短语
        // ==================================================================
        //
        //  🔴 **2026-10-10（`A1084`）：本文件那张 20 条的 `Phrases` 表【已整体搬进 `Core/Loc.cs`】**
        //     —— 键族 = `Battle/Phrase/*`（**自拟族**；**另立键、⛔ 不复用** `Battle/BattleEnd/*`
        //     与 `Battle/Tips/{MeleeAttack,RangeAttack}`：那两条语义是**结算面板标题**与**数值格标签**，
        //     复用会让「改一处文案另一处跟着变」，铁律 6）。
        //     这里只剩**转发表**（`PhraseTerms`：英文原文 → `Loc` 键）与两个转发口。
        //     ⛔ 别在本文件重建那张表（加/改短语一律去 `Loc.cs` 那一块）。
        //     · 20 条的去向：**16 条有键**（4 条原有 + 11 条另立 + 1 条 `THIS UNIT ALREADY ACTED` 走原版键）；
        //       **4 条（`HAND`/`DECK`/`DISC`/`HP`）零消费点 ⇒ 删掉、不建键**（普查 §5.4 grep 实证）。
        //  ⚠️ HUD 走的是 `Label`，它有 TMP 后端之后才画得出汉字 ——
        //    拿不到字体资产时 `Zh == false`，`Phrase` 一律回英文，行为跟以前一样。

        /// <summary>英文原文 → `Core/Loc.cs` 的键（**这一族的唯一一张映射表**）。
        /// <para>**为什么要有它**：这一族短语的调用点两处都有 —— 战斗侧（窗口/HUD）走 `Loc.T`，
        /// 而另有调用点**在本文件之外**（`Shell/BattleLogData.cs` 的 `DisplayOf` 还在用
        /// `Phrase("VICTORY"/"DEFEAT"/"DRAW")`）。**同一条语义只许有一条权威**（工程红线：
        /// 两处写同一条规则 = 迟早不一致）⇒ 权威在 `Loc`，这里只做**转发**。</para>
        /// <para>🔴 **2026-10-10（`A1084`）**：原来这里查不到时会回落到本文件那张**中文兜底表**
        /// （`Phrases`，20 条）—— 那张表**已删**。现在**没登记的英文原文照原样回英文**
        /// （= 它原来的第一道 `if`，⛔ 不静默变空白）。</para>
        /// <para>⚠️ 键名与逐条判据（谁是原版 `mTerm`、谁自拟）写在 `Loc.cs` 那一块的注释里，⛔ 别在这儿抄第二份。</para>
        /// <para>🧨 **改坏法**：把 `MELEE`/`RANGED` 那两条改成复用近邻 `Battle/Tips/{MeleeAttack,RangeAttack}`
        /// ⇒ 「改一处文案另一处跟着变」（那两条是**数值格标签**、不是打法名）。</para></summary>
        static readonly Dictionary<string, string> PhraseTerms = new Dictionary<string, string>
        {
            { "VICTORY", "Battle/BattleEnd/Victory" },
            { "DEFEAT",  "Battle/BattleEnd/Defeat"  },
            { "DRAW",    "Battle/BattleEnd/Draw"    },
            // 🆕 **2026-10-18（第十三轮 · G2b）**：回合那三条 —— 原版**都有确凿 `mTerm`**
            //   （`Battle/HUD/{EndTurn,YourTurn,EnemyTurn}`，载波 = 代码字面量；逐条判据写在
            //    `Core/Loc.cs` 那一块）。
            { "END TURN",   "Battle/HUD/EndTurn"   },
            { "YOUR TURN",  "Battle/HUD/YourTurn"  },
            { "ENEMY TURN", "Battle/HUD/EnemyTurn" },
            // ---- 🆕 **2026-10-10（`A1084`）**：原 `Phrases` 表里那 11 条（**另立键**，见上面那条判据）----
            //   ⚠️ 这 11 条的 **EN 列 = 原来 `Phrases` 的字典键（这些英文原文）逐字** ⇒ 英文档零变化。
            { "GAME OVER",            PhraseTermPrefix + "GameOver"      },
            { "YOU WIN",              PhraseTermPrefix + "YouWin"        },
            { "YOU LOSE",             PhraseTermPrefix + "YouLose"       },
            { "CHOOSE ACTION",        PhraseTermPrefix + "ChooseAction"  },
            { "PICK A TARGET",        PhraseTermPrefix + "PickTarget"    },
            { "NO LEGAL TARGET",      PhraseTermPrefix + "NoLegalTarget" },
            { "MELEE",                PhraseTermPrefix + "Melee"         },
            { "RANGED",               PhraseTermPrefix + "Ranged"        },
            { "ABILITY",              PhraseTermPrefix + "Ability"       },
            { "STUNNED",              PhraseTermPrefix + "Stunned"       },
            { "THIS UNIT CANNOT ACT", PhraseTermPrefix + "CannotAct"     },
            // ⚠️ 下面这条**今天没有消费点**（`BattleDriver.OpenCommand` 已改走 `Loc.T`），但它**在原版有确凿键**
            //    （`Battle/Tips/UnitNotReady`，判据 → `Loc.cs` 那一段）⇒ 留着转发，⛔ 别照着它再写一处消费点。
            { "THIS UNIT ALREADY ACTED", "Battle/Tips/UnitNotReady" },
            // ⛔ **原 `Phrases` 里 `HAND`/`DECK`/`DISC`/`HP` 那 4 条【已删、不建键】** ——
            //    全仓零消费点（普查 §5.4 grep 实证）⇒ 删它们**不改任何行为**
            //    （`Phrase("HP")` 现在回 `"HP"`、改前回 `"生命"`，但没有任何调用点）。
        };

        /// <summary>**从词条表取字，并守住那道字体闸**（= `Phrase` 的头一道 `if`）。
        /// <para>走 <see cref="Loc.T"/>（按当前语言取；缺键会出声并回键名），但
        /// **拿不到中文字体资产 / 语档不是中文时一律回英文列**（<see cref="Loc.EnOf"/>）——
        /// 直接 `Loc.T` 会绕过这道闸，中文就画成空格/方块（本工程的静默失败红线）。</para>
        /// <para>🔴 **2026-10-10（`A1084`）就地订正**：原来这里写着「⚠️ **只给「原版有对应 `mTerm`」的那一族用**；
        /// 原版没有词条的仍然留在本文件 `Phrases` 那张兜底表里。⛔ 别拿它当通用取值口」——
        /// **那张兜底表已删**（`A1084` 把 `CardText` 那几族中文整体搬进 `Loc`）⇒ 本函数现在是
        /// **本文件取值的主口**（`TermOr` 也走它）。「别乱用」那条规矩**仍然成立**，
        /// 理由变成：**任何取值都必须过这道闸**（绕过它 = 英文档印中文 / 缺字体印方块）。</para></summary>
        public static string Term(string term)
        {
            if (string.IsNullOrEmpty(term)) return "";
            // 🆕 2026-10-17（`N42`）：非中英语档 ⇒ 官方 13 语言表的**当前那一列**（中/英档恒 null ⇒ 下面逐字节不变）。
            //   ⚠️ 这一步要**排在 `HasEntry` 之前**：手写表里有的键（`Card_Trait/*` / `Armies/*` / `CardEffect/*`）
            //   改前在非中英档下**一律回英文列**，正是本笔要修的那一半。
            string v13 = Loc.Lang13Current(term);
            if (!string.IsNullOrEmpty(v13)) return v13;
            if (!Loc.HasEntry(term)) { string vo = (Loc.Current == AvailableLanguages.Chinese && !Zh) ? Loc.OfficialEnglish(term) : Loc.OfficialCurrent(term); if (!string.IsNullOrEmpty(vo)) return vo; return Loc.T(term); }   // 🔴 2026-10-31（Q1）字体闸对齐 TermOr：原来缺键这一档直接 Loc.T ⇒ 只在官方全表/bulk 的键绕过字体闸（中文档 + 缺中文字体 ⇒ 回英文列）；取不到才出声 + 回键名（不静默）
            return Zh ? Loc.T(term) : Loc.EnOf(term);          // 闸：没有中文字体资产 ⇒ 回英文
        }

        /// <summary>取值：**表里有 ⇒ <see cref="Term"/>；表里没有 ⇒ 出声 + 回 `fallback`**。
        /// <para>🔴 **为什么要有这个「带兜底」的版本**（而不是一律用 `Term`）：卡名/关键词/阵营/效果/短语
        /// 这几族的调用点**都有改前就存在的优雅兜底**（卡名回英文 id、关键词回首字母大写、阵营回 key…）
        /// —— 用 `Term` 那条「缺键 ⇒ 印键名本身」会把 `Card_Name/Scavenger` 印到卡面上。
        /// 本工程要的是「**不静默**」，而这里**既出声又保住界面**：出声走 `Loc.T`（`MissingCount` /
        /// `LastMissingKey` 也一起记上、且按键去重不刷屏），界面回改前那句兜底。</para>
        /// <para>🔴 **`fallback` 一律是「英文 / 原值」**，⛔ 不许再写中文兜底 —— 那等于没搬干净
        /// （本文件今天只剩 `KeywordSegment` 那两个句读符 `"。"` / `"："` 两处中文字面量）。</para>
        /// <para>⚠️ **`fallback` 允许为 `null`**（例：`KeywordZh` 那条要的兜底就是「认不出 = `null`」）。</para></summary>
        public static string TermOr(string term, string fallback)
        {
            if (string.IsNullOrEmpty(term)) return fallback;
            if (Loc.HasEntry(term)) return Term(term);
            // 🆕 2026-10-17（`N42`）：表里**没有**这条键时，非中英语档仍可能命中官方 13 语言表
            //   （我们自拟的键在官方表里一般没有）⇒ 命中就返回，否则照旧出声 + 回 `fallback`。
            string v13 = Loc.Lang13Current(term);
            if (!string.IsNullOrEmpty(v13)) return v13;
            // 🆕 **2026-10-18（N71 第二半）**：中/英两档也吃官方全表兜底（`Loc.OfficialCurrent` 按当前语档取列）。
            //   原来中/英档缺 Table 键时直接回 `fallback`（卡名会退回裸 id / 英文原值）——
            //   而官方表里这些键**是有中英文的**（例 `Card_Name/TAU46` = `Sense of Stone` / `石之感`）。
            //   改了之后**唯一翻掉的断言**是 `Editor/CardBaseDemo.cs` 那条钉「英文档回裸 id」的旧基线
            //   （已按官方英文名同步订正，并补了「不许退回裸 id」的判别式）。
            //   ⚠️ `HasEntry` 仍只查手写 Table（⛔ 不动它的语义：自检拿它判「键在不在表里」）。
            //   🔴 **2026-10-18（RV 复核·中）**：**不能**无条件取 `OfficialCurrent` —— 那一口只看
            //   `Loc.Current`、不看字体闸。当「语言=中文、但中文字体资产缺失（`Zh == false`）」时，
            //   Table 有键那一路走 `Term()` 会回**英文**，缺键这一路若返回中文 ⇒ 同一张卡面中英混排 +
            //   中文画方块，违反本文件 `:553-561` 的红线。⇒ 那一种边界态取**官方英文列**。
            string vo = (Loc.Current == AvailableLanguages.Chinese && !Zh)
                        ? Loc.OfficialEnglish(term)
                        : Loc.OfficialCurrent(term);
            if (!string.IsNullOrEmpty(vo)) return vo;
            Loc.T(term);                       // 缺键：出声 + 记账（⛔ 不是静默）
            return fallback;
        }

        /// <summary>固定短语的中文。**没登记的照原样回英文**（⛔ 不静默变空白）。
        /// 映射表 = <see cref="PhraseTerms"/>（权威 = `Loc` 表）。</summary>
        public static string Phrase(string en)
        {
            if (!Zh || string.IsNullOrEmpty(en)) return en;   // 闸：英文档 / 没字体 ⇒ 照原样回英文（同改前）
            string term;
            if (!PhraseTerms.TryGetValue(en, out term)) return en;
            return TermOr(term, en);
        }

        /// <summary>`TURN 3` / `第 3 回合`（数字在中间，所以单列一个）。
        /// 🔴 **2026-10-18（第十三轮 · G2b）就地修一处同族缺陷**：原来写的是
        /// `Zh ? "第 N 回合" : "TURN N"`，而 `Zh` = **拿得到中文字体资产**（不是「玩家选了中文」）
        /// ⇒ **英文档下这一行仍然印中文**（「第 3 回合   YOUR TURN」）。这一行与 `Phrase` 那三条
        /// 一起显示在同一处（`BattleDriver.UpdateHud` 的回合行）⇒ 只改 `Phrase` 会半中半英。
        /// ⇒ 判据补上「**当前语档是中文**」那一半。⚠️ 本串**原版没有对应词条**（`Battle/HUD/*` 那 8 条里
        /// 没有「回合 N」这一条，2026-10-18 逐条核过）⇒ 中文仍是我们自己的写法，如实标着。
        /// 🔴 **2026-10-10（`A1084`）**：这一串也搬进 `Loc` 了（键 = <see cref="TurnLabelTerm"/>，
        /// 值 = `第 {0} 回合` / `TURN {0}`）⇒ 上面那个手写的 `Zh &amp;&amp; Loc.Current == Chinese` 二选一
        /// **已经不需要**（`Term` 里判的就是同一条）。
        /// 🔶 自己设计（非原版）：「回合 N」的中英文串 · 原版 `Battle/HUD/*` 没有这一条词条（原版判据拿不到） · 执行代理 G4 2026-10-26 打标（`报告/G4_自设计打标_第5轮.md`）；原始拍板人未记｜原注：⚠️ 缺键时回 **`TURN N`**（英文；⛔ 不是中文兜底 —— 兜底不许再写中文）。</summary>
        public static string TurnLabel(int n)
        {
            return TermOr(TurnLabelTerm, "TURN " + n).Replace("{0}", n.ToString());
        }

        /// <summary>阵营名（键 = `CardDef.Faction` / `StarterCards.*Faction`）。
        /// <para>🔴 **2026-10-10（`A1084`）：原来那两张表（`FactionNames` 16 条 + `FactionNamesEn` 13 条）
        /// 已合并成【一条词条两列】搬进 `Core/Loc.cs`**（键 = `Armies/&lt;Faction&gt;`）——
        /// 原先两张表并存就是「同一个阵营两条路」（英文那一列还是**另起**的一个函数形状）。</para>
        /// <para>⚠️ **两列不是同一串、别当直译**：`Goff` 中文列 `欧克蛮人`（2026-10-14 官方 zh-CN 表；原「高夫兽人」）/ 英文列 `Orks`；
        /// `Leviathan` 英文列 `Hive Fleet Leviathan`。两列的出处（`factions.json` 的 `cn` 字段 ·
        /// `card_stats.json` `subtitle` 的逐阵营众数 · `Goff` 那个例外）**整段搬在 `Loc.cs` 那一块**，
        /// ⛔ 别在这儿抄第二份。</para>
        /// <para>**表里没有的，回退到 key 本身**（`BlackLegion`）——**不再 `ToUpperInvariant`**：
        /// 那种兜底会印出 `BLACKLEGION` 这种连在一起的全大写串，比原样回 key 难看也难查。</para>
        /// <para>⚠️ 这个函数对**非空 key 永不回退成空串**（`Editor/CardBaseDemo.cs` 有一条注释依赖这一点：
        /// `CardView` 的阵营行挂不挂，判的是它非不非空）。</para></summary>
        public static string Faction(string key)
        {
            if (string.IsNullOrEmpty(key)) return key;
            return TermOr(ArmyTermPrefix + key, key);
        }

        // ==================================================================

        /// <summary>
        /// 卡的显示名。没收录的照原样回英文 —— **不要返回空串**，
        /// 那会变成一张没名字的卡，比英文名难查得多。
        /// <para>🔴 **2026-10-10（`A1084`）**：原来那张 26 条的 `Names` 表已搬进 `Core/Loc.cs`
        /// （键 = `Card_Name/&lt;CardDef.Name&gt;`）。**这条路对「表里没有」不出声**是**有意**的：
        /// `Name(id, nameZh)` 对**原版那 1131 张卡**本来就会落到这个兜底（它们的名字走 `CardDef.NameZh`、
        /// 不在本键族里）⇒ 出声会把日志刷爆。**「新加的起始卡忘了建键」由断言兜** ——
        /// `Editor/CardBaseDemo.cs` 逐张遍历 `StarterCards` 查 `Loc.HasEntry`（🧨 删一条键就红）。</para>
        /// </summary>
        public static string Name(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            return TermOr(CardNameTermPrefix + id, id);
        }

        /// <summary>
        /// 显示名的**带上「卡表里的中文名」**那版 —— 原版卡走这条。
        ///
        /// 两份中文来源分工：
        ///   · **我们自己设计的 26 张** → `Core/Loc.cs` 的 `Card_Name/&lt;CardDef.Name&gt;` 那一族（我们起的名字）
        ///   · **原版 1131 张** → 卡表里的 `CardDef.NameZh`（`数据/卡牌翻译/zh_cards.json`，
        ///     2026-09-12 由 `工具/gen_cards_engine.py` 并进 `cards_engine.json`）
        /// 两边都没有就回英文 id（**不静默**：1131 张里目前有 3 张没有中文名）。
        /// </summary>
        public static string Name(string id, string nameZh)
        {
            // 🔴 **2026-10-18 更正（铁律 5，由 G2b 点名）**：原来这里**无条件**返回 `nameZh` —— 那等于**绕过语言闸**
            //   （英文档下卡名照样印中文）。补上 `Zh` 这一道，与 `Name(id)` 那条路同口径。
            if (Zh && !string.IsNullOrEmpty(nameZh)) return nameZh;
            return Name(id);
        }

        /// <summary>
        /// 🆕 2026-10-17（`N42`）：**按 `CardDef` 取显示名** —— 非中英语档走官方 13 语言的 `Card_Name/&lt;卡 id&gt;`。
        ///
        /// <para>🔴 **为什么单开这一个重载**：`Name(id, nameZh)` 的那个 `id` 在调用点一直是**英文卡名**
        /// （`card.Name`），而官方词条表按**卡的稳定 id**（`ASH83` 这种）建键 ⇒ 拿名字查永远查不到。
        /// 有 `CardDef` 在手上的调用点一律走本口（卡 id 只有这里拿得到）。</para>
        ///
        /// <para>**三档行为**（铁律 5·c：一个值 ≠ 全部情况）：
        /// · **中文档** ⇒ `Name(c.Name, c.NameZh)`（与改前逐字节相同）；
        /// · **英文档** ⇒ 🆕 会话443（`SHELL-CARDTEXT-003`）：原版卡先取官方 `Card_Name/&lt;c.Id&gt;` 的 **en 原值**（逐字节，含官方自带的尾随空格；缺键 / 自建卡才回落 `Name(c.Name, c.NameZh)`）；
        /// · **其余 10 种** ⇒ 官方 `Card_Name/&lt;c.Id&gt;`；**缺键 ⇒ 回退英文卡名**（`c.Name`）并出声一次
        ///   （`Loc.Lang13Current` 那条去重通道，⛔ 不静默、⛔ 不印键名）。</para>
        ///
        /// <para>⚠️ **没有 `CardDef` 的调用点**（只有名字 / 只有 id 的那些）**保持原样**走
        /// <see cref="Name(string,string)"/> / <see cref="Name(string)"/> —— 它们拿不到卡 id，
        /// 换成猜测只会更错。这一半如实记在 `资料/普查产出_1017/UI/W_N42_13lang_cards.md`。</para>
        /// </summary>
        public static string Name(RuleEngine.CardDef c)
        {
            if (c == null) return null;
            var cur = Loc.Current;
            if (cur != AvailableLanguages.Chinese && cur != AvailableLanguages.English)
            {
                // 我们自己设计的那 26 张**没有官方词条**（它们不在原版卡池里）⇒ 直接回英文名，
                // ⛔ 不去查表（查了只会白响 26 声「官方表里没有」）。
                if (!c.FromOriginalPool) return string.IsNullOrEmpty(c.Name) ? c.Id : c.Name;
                string v13 = string.IsNullOrEmpty(c.Id) ? null : Loc.Lang13Current(CardNameTermPrefix + c.Id);
                if (!string.IsNullOrEmpty(v13)) return v13;
                return string.IsNullOrEmpty(c.Name) ? c.Id : c.Name;      // 回退英文（⛔ 不返回空串）
            }
            return NameWithOfficialEnglish(c, cur);
        }

        /// <summary>关键词的中文名。`ARMOUR 2` 那种带数值的由调用方拼（`Keyword(Armour) + " " + n`）。
        /// <para>🔴 **2026-10-10（`A1084`）**：原来读的是本文件那张 **12 条**的 `KeywordNames`；
        /// 那张表**已并入** `KeywordZhNames`、一起搬去 `Loc` 的同一个键族（`Card_Trait/*`）——
        /// 那 12 个键本来就是那 74 个里的**子集**、值逐字相同。⇒ 现在**一个词只有一条词条**。</para>
        /// <para>⚠️ **副作用（有意的、如实记）**：那 12 个之外的词（例：`stun`）在**中文档**下
        /// 从原来的大写英文 `STUN` 变成中文 `眩晕` —— 这正是「一个词只许有一条显示路径」要的结果
        /// （不然同一个词在卡面的两段里一个中文一个英文）。**英文档一个字没变**（仍 `ToUpperInvariant`）。</para>
        /// <para>没收录的照样回大写英文，**行为跟以前一致**。</para></summary>
        public static string Keyword(string norm)
        {
            if (string.IsNullOrEmpty(norm)) return norm;
            if (!Zh)
            {
                // 🆕 2026-10-17（`N42`）：非中英语档 ⇒ 官方 13 语言表的当前那一列
                //   （中/英档 `Lang13Current` 恒 null ⇒ 仍是大写英文，与改前逐字节相同）
                string v13 = Loc.Lang13Current(TraitTerm(norm));
                return string.IsNullOrEmpty(v13) ? norm.ToUpperInvariant() : v13;
            }
            return TermOr(TraitTerm(norm), norm.ToUpperInvariant());
        }

        /// <summary>效果的目标词（`CardEffect/Target/*`）。
        /// **认不出 ⇒ 空串**（`Effect` 那个小字靠这个判「不拼那一段」）。
        /// ⚠️ 它**跟语档**：中文档给 `自身`/`己方战将`…，英文档给 `self`/`your warlord`…
        /// —— 改前那是**两张分开的 `switch`**（`TargetZh` / `TargetEn`），现在一条词条两列。</summary>
        static string TargetWord(string t)
        {
            string k = t == EffectTargets.Self ? "CardEffect/Target/Self"
                     : t == EffectTargets.OwnWarlord ? "CardEffect/Target/OwnWarlord"
                     : t == EffectTargets.EnemyWarlord ? "CardEffect/Target/EnemyWarlord"
                     : t == EffectTargets.EnemyUnit ? "CardEffect/Target/EnemyUnit"
                     : null;
            return k == null ? "" : TermOr(k, "");
        }

        /// <summary>效果的中文小字（`伤害2·敌方单位`）。**字体不在 / 英文档时退回引擎原文**（`DMG2 SELF`）
        /// —— 那条路**一个字没改**（走 `EffectSpec.Short()`）。
        /// <para>🔴 **2026-10-10（`A1084`）**：那 7 个中文词（`伤害`/`治疗`/`抽牌`/`自身`/…）搬进
        /// `Loc` 的 `CardEffect/Short/*` + `CardEffect/Target/*`；`·`（U+00B7）是**分隔符不是词条**，留在这里。</para></summary>
        public static string Effect(EffectSpec spec)
        {
            if (spec == null) return null;
            if (!Zh) return spec.Short();

            string verb = spec.Verb == "damage" ? TermOr("CardEffect/Short/Damage", "DMG")
                        : spec.Verb == "heal" ? TermOr("CardEffect/Short/Heal", "HEAL")
                        : TermOr("CardEffect/Short/Draw", "DRAW");
            string s = verb + spec.Amount;
            string t = TargetWord(spec.Target);
            return t.Length > 0 ? s + "·" + t : s;
        }

        /// <summary>
        /// 效果 → **一整句**（技能卡面板 `ActiveSkillDesc.DescText` 用）。
        /// 和 `Effect()` 的区别：那个是卡面上省地方的小字（`伤害2·敌方单位`），这个是句子。
        /// <para>🔴 **2026-10-10（`A1084`）**：句子的**模板（含语序）**搬进了 `Loc`
        /// （`CardEffect/Sentence/*`）—— 中英语序不同，所以建的是**整句键**、⛔ 不是拿词拼。
        /// `{0}` = 数量、`{1}` = 目标词（目标词自己也走词条）。
        /// ⚠️ 缺键时回**引擎原文** `spec.Short()`（英文；⛔ 不是中文兜底）。</para>
        /// </summary>
        public static string EffectSentence(EffectSpec spec)
        {
            if (spec == null) return "";

            string key = spec.Verb == "draw"
                       ? (spec.Amount > 1 ? "CardEffect/Sentence/DrawMany" : "CardEffect/Sentence/DrawOne")
                       : spec.Verb == "heal" ? "CardEffect/Sentence/Heal"
                       : "CardEffect/Sentence/Damage";
            string tpl = TermOr(key, null);
            if (tpl == null) return spec.Short();        // 缺键：已经出声过了 ⇒ 回引擎原文（⛔ 不编文案）

            tpl = tpl.Replace("{0}", spec.Amount.ToString());
            if (spec.Verb != "draw")
            {
                string who = TargetWord(spec.Target);
                tpl = tpl.Replace("{1}", who.Length > 0 ? who : "?");   // `?` = 认不出目标（同改前 `TargetEn` 的兜底）
            }
            return tpl;
        }

        /// <summary>技能卡面板上的「可选目标数」：原版 `SupportMethods.GetTargetsAvailableText(n)` =
        /// `GetTranslation("Battle/HUD/TargetsAvailable")` 之后 **`String.Replace("{0}", n)`**
        /// （方法体 + 那个 `"{0}"` 字面量都亲读过，出处写在 `Core/Loc.cs` 那一块）⇒ 词条值是**带占位符**的。
        /// <para>🔴 **2026-10-18（第十三轮 · G2b）**：这里原来拼的是 `可选目标 N` / `N available`
        /// （`Zh` 二选一）—— 现在走词条 ⇒ 两档都跟语言走，中文是 `可用 N`（`zh_CN.csv:49` 的同一个模式）。
        /// ⚠️ 那道字体闸照旧（见 <see cref="Term"/>）；占位符**只有这一个口**替换。</para></summary>
        public static string TargetsAvailable(int n)
        {
            string s = Term("Battle/HUD/TargetsAvailable");
            // 词条值 = `{0} available` / `{0} 可用`（2026-10-14 官方 zh-CN 表；原 `可用 {0}`）；表里万一没有 ⇒ `Term` 已回键名（不静默），这里原样返回
            return s.IndexOf("{0}", System.StringComparison.Ordinal) >= 0
                 ? s.Replace("{0}", n.ToString())
                 : s;
        }

        /// <summary>
        /// 表里**所有**中文串。给 `TmpSetup` 建字体资产时统计要烘哪些字用 ——
        /// **不看当前语言**（建资产那会儿字体还不存在，`Zh` 必然是 false）。
        /// 以后加卡/加关键词，字会自动进语料，不会漏（「两处写同一条规则 = 迟早不一致」）。
        ///
        /// <para>🔴 **2026-10-10（`A1084`）**：本文件那几张表已**整体搬进 `Core/Loc.cs`**
        /// ⇒ 语料**只剩一个来源** = `Loc` 的中文列。⛔ 别在这儿再手写第二份（那又是两条路，
        /// 而且搬表这件事的全部风险就在这一条上：**搬走而语料没跟着走 ⇒ 覆盖自检静默失去覆盖面**）。</para>
        /// <para>✅ **覆盖面只多不少（逐条核过）**：改前语料 = `Names`(26) ∪ `KeywordNames`(12) ∪
        /// `Phrases`(20) ∪ `FactionNames`(16) ∪ `Loc.AllChinese()` ∪ 那 16 个效果词常量；
        /// 搬完这些**全在 `Loc` 里** ⇒ `Loc.AllChinese()` 是它的**超集**。
        /// 顺带把改前**漏收**的那一批也收进来了：`KeywordZhNames`（74 个关键词的中文名，
        /// 改前只收了 `KeywordNames` 那 12 个）—— 那是搬表**之前就存在**的一个覆盖缺口。</para>
        /// <para>⚠️ 这条自检**只在建字体资产时跑**（`Editor/TmpSetup.Corpus()`），而字体资产是 TMP
        /// **Dynamic**（运行期按需补字形）⇒ 漏字的后果**不是立刻印方块**，而是**这条自检静默失去覆盖面**
        /// （`CheckCoverage` 只会说「全过」）。⇒ 改完语料要重跑一次 `TmpSetup.BuildCjkFontAsset`。</para>
        /// <para>⚠️ 语料**永远是中文**（建资产那会儿字体还不存在）⇒ ⛔ 别给它加语言闸（见本文件头那条）。</para>
        /// </summary>
        public static IEnumerable<string> AllChinese()
        {
            foreach (var v in Loc.AllChinese()) yield return v;
        }

        /// <summary>会话443（`SHELL-CARDTEXT-003`）：`Name(CardDef)` 在中/英语档的取值 —— 英语档的原版卡改读官方 `Card_Name/&lt;id&gt;` 的 en 原值。
        /// <para>原版判据：`RawCardScript.GetLocalizedCardName`（`d:/2/tools/decomp_full/RawCardScript__GetLocalizedCardName.c:16-46`）
        /// 一律 `GetTranslation("Card_Name/" + GetCardNameTerm(raw))` 并原样返回 I2 串；`CardText.cs` 旧英文支走 `c.Name`
        /// （`cards_engine.name`，生成器已去尾空白）⇒ 全池 1129 × 中英只有 `SAU57 Tomb World` 英文名差官方 1 个尾随 U+0020
        /// （`official_loc_13lang.json` `Card_Name/SAU57` = `"Tomb World "`；审计 `会话441/card_text/out/card_text_diff.tsv` 唯一 P2 卡名）。
        /// 本函数不改官方表、不改 `cards_engine.name`：只在显示层按 id 取官方精确串（英文数字版逐字节同源）。
        /// ⚠️ 只动英语档 + `FromOriginalPool` 且有 `Id`：中文档仍 `Name(c.Name, c.NameZh)`（中文名不动）；其余 11 语走上文 `Lang13Current`；
        /// 英文档缺官方键的两张隐藏附魔（`e8cf1eb5…` / `9218576f…`）与 13 张自建 `TRANSFORM_*` 回落旧路（⛔ 不编名字）。
        /// `CardData.id` 仍 = `c.Name`（配对/搜索/规则按 id 的逻辑不经过这里）。</para></summary>
        static string NameWithOfficialEnglish(RuleEngine.CardDef c, AvailableLanguages cur)
        {
            if (cur == AvailableLanguages.English && c.FromOriginalPool && !string.IsNullOrEmpty(c.Id))
            {
                string en = Loc.OfficialEnglish(CardNameTermPrefix + c.Id);   // `Card_Name/<id>` 的 en 列原值（`Lang13Text`：不 Trim、不回退）
                if (!string.IsNullOrEmpty(en)) return en;
            }
            return Name(c.Name, c.NameZh);
        }
    }
}
