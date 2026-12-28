// ProfileData.cs — 玩家档案窗要用的两张清单（**称号**与**头像**）
//
// ============================ 这是什么、不是什么 ============================
// 🔴 **这是【原版资产的清单】，不是【玩家存档】**。
//    · 原版这两页的列表来自**服务器**（`PlayerDataManager.fullCosmeticCollection.OfType<CosmeticItemTitle>()` /
//      `PlayerAvatarDataManager.GetAllItems<T>()`），本地**没有存档**；
//    · 但**定义数据（ScriptableObject）在本地是全的** —— 470 个头像 SO + 462 个称号 SO
//      （`素材/Warpforge原版/装饰品/定义数据/MonoBehaviour/`，那是游戏自己的资产，不是存档）。
//    · ⇒ 由 `工具/gen_profile_cosmetics.py` 抽成 `Resources/profile_cosmetics.json` 给运行时读。
//    用户 2026-09-27 拍板：**列表照填**（配合他定的「资源 2000（用户 2026-10-24 从 9999 改） / 卡池与头像全解锁」那条边界）。
//
// 🔴 **显示名是我们拼的**（原版真名在远端 I2 语言表，本地只有 key）：
//    · 头像：`nameTextReference`（形如 `Avatar_UM_Attack Bike`）去掉 `Avatar_<阵营>_` 前缀 ⇒ `Attack Bike`；
//      变体头像的 `nameTextReference` 是**底图名**（原版就这么设计的，用于去重显示）。
//    · 称号：462 条的 `nameTextReference` **全是空串** ⇒ 只能拿 `m_Name`（`Title_UM_Premium_1`）
//      去掉 `Title_`、下划线换空格 ⇒ `UM Premium 1`。
//    ⚠️ **所以界面上那些名字不是原版文案**，是从资源名反推的 —— 这一点在代码注释与 `_note` 字段里都写着。
//
// 🔴 **2026-10-14（第二十八会话 · `A1803`）就地更正上面那句「不是原版文案」**：
//    官方 zh-CN 词条表 2026-10-14 已解开 ⇒ **上面那个「资源名反推」现在只是【兜底】** ——
//    取值改成先走 `Loc.BulkOr("Titles/" + <32hex id>, 反推名)` / `Loc.BulkOr("Avatars/" + <反推名>, 反推名)`
//    （键的拼法 = 原版 `GetTranslation("…")` 的拼法，见 `工具/_loc_official/gen_official_names.py` 文件头）。
//    现读命中：**Titles 459/462 · Avatars 468/469 · 成就名 102/102 · 成就描述 102/102**
//    （2026-10-22 P1 现读复核：成就那两列从 95 涨到 102 —— 上一批把官方表接全了；
//     Titles 459 是官方表本身的条数，余额 3 条**官方没有**。⚠️ 引用这些数一律现读，别抄。）
//    🔴 **2026-10-18（W18）就地订正**：上面那个 **Avatars 234/469** 是「**只拿反推显示名当键**」时的数 ——
//       原版的键其实是 `Avatars/<nameTextReference 原文>`：老一批 SO 的原文**不带前缀**
//       （`Aggressor Sergeant`）、新一批**带**（`Avatar_UM_Attack Bike`）⇒ 拿原文当键才两批都命中。
//       `gen_profile_cosmetics.py` 已把原文存成 `r` 字段，本文件按 `r → n → art` 的顺序取键
//       ⇒ **现读 Avatars 468/469**（只剩 `Terminator Sergeant`——官方表里确实没有，**保持英文原文**）。
//       ⚠️ 这个 234 不是「官方表缺 235 条」，是**键拼错**；这行旧读数留着只当更正痕迹。
//    ⚠️ **反推名仍是兜底**，别整段删掉（剩下那些要靠它）。
//    （为什么走 `Loc.BulkOr` 而不是手写进 `Loc.cs` 那张表：键是 368 个 GUID，见 `Loc.BulkOr` 的 doc。）
//
// ⚠️ **`Avatar_WF_*` 两张是占位图不是可选头像**（`Warpforge Empty` / `Warpforge Splash`）⇒ 生成器已排除。
using System;
using System.Collections.Generic;
using RuleEngine;              // 🆕 2026-10-25（`X2`）：`AchievementTally` / `GameMode` / `TargetCriteriaEval`
using UnityEngine;

namespace CardPresentation
{
    /// <summary>称号 / 头像的清单（从 `Resources/profile_cosmetics.json` 读，只读一次）。</summary>
    public static class ProfileData
    {
        /// <summary>`Assets/CardPresentation/Resources/profile_cosmetics.json`</summary>
        public const string ResourcePath = "profile_cosmetics";

        [Serializable]
        public class FileDto
        {
            public CosmeticDto[] avatars;
            public CosmeticDto[] titles;
            public AchievementDto[] achievements;
            public string _note;
        }

        /// <summary>一条成就。字段名 = 生成器 `工具/gen_profile_cosmetics.py` 的输出（脚本里逐条标了出处）。</summary>
        [Serializable]
        public class AchievementDto
        {
            public string id;   // `eventId`（形如 `Ach_1`）
            public string n;    // 显示名 —— **资产里的真字符串**（`ACH1 Slay the Warlord` → `Slay the Warlord`）
            public string c;    // `challenge` 的 `id`（如 `Damage To Warlord`）—— **也是资产里的真字符串**
            public int t;       // `achievementType`（位标志：1 Battle / 2 Collection / 4 Victories / 8 Account）
            public int[] v;     // 各档阈值（`rewards[].targetValue`）
            public int[] q;     // 各档奖励数量（`rewards[].rewards[0].quantity` ⇒ `Achievements/Points` 那个数）
            /// <summary>🆕 **2026-10-25（`X2`）**：`challenge` 的 **`type.class`** ——
            /// **原版触发源的类名**（`DamageDeltToEnemyUnit` / `GamesPlayed` / `UpgradeCard` / `TriggerAbility` …）。
            /// 判据 = 成就定义 SO（`bundle_staticgeneralassets_assets_all/MonoBehaviour/ACH<n> <名>.json`
            /// 的 `challenge` 是 `SerializeReference`，`references.RefIds[].type.class` 就是它）。
            /// 🔴 有了它，27 条升级 / 30 条对局 / 17 条触发才**分得开**（它们的 challenge 原文有重名，见 §F5）。</summary>
            public string k;
            /// <summary>🆕 2026-10-25（`X2`）：过滤位 —— `data` **去掉 `id` / `rewards`** 之后的**原样 JSON 字符串**
            /// （`JsonUtility` 吃不了 `Dictionary`，所以原样存、消费侧按 <see cref="Filters"/> 这个固定 DTO 再解一次）。</summary>
            public string f;
            /// <summary>🆕 2026-10-25（`X2`）：`allowOnTutorials`（0/1）。现读：**42 条 1 / 60 条 0**。</summary>
            public int tut;
            /// <summary>🆕 2026-10-25（`X2`）：`allowOnDuels`（0/1）。现读：**102 条全 0**（决斗一条都不计）。</summary>
            public int duel;
        }

        /// <summary>🆕 **2026-10-25（`X2`）**：成就 `challenge.data` 的**过滤位**（只列**消费端真的会读**的那些格；
        /// 其余格子 `JsonUtility` 直接忽略）。字段名 = 原版 JSON 的键名（⛔ 别改成驼峰/中文）。
        /// <para>判据 = 成就定义 SO 逐条现读；每一项在消费点（<see cref="ApplyAchievementTally"/>）都注了出处。</para>
        /// <para>⚠️ **0 与 1 是两个意思**（`anyArmy=1` = 不过滤阵营、`anyArmy=0` = 按 `army` 筛），
        /// 所以生成器把 0 也一起写出去了 —— ⛔ 别把 0 当「字段没写」。</para></summary>
        [Serializable]
        public class Filters
        {
            public int army;                  // 阵营 id（`CardArmy`：10 UM / 20 Goff / 40 Sautekh …）
            public int anyArmy;               // 1 = 不过滤阵营
            public int tier;                  // `UpgradeCard`：目标档（**0 基**：1 = Tier2 · 2 = Tier3）
            public int anyTier;               // 1 = 不过滤档（`Ach_23` 的「任意档」）
            public int onlyRanked;            // `GamesPlayed`：1 = 排位
            public int onlyAccountWins;       // 1 = 只算胜场
            public int anyGameMode;           // 1 = 不过滤模式（现读 0 条是 1）
            public GameModeRef[] gameModes;   // 运行期类型（`IRankedEvent` / `IDraftEvent`）—— **原版判的就是它**
            public int attackType;            // `DamageDeltToEnemyUnit`：`AttackTypes`（1 近战 / 2 远程 / 3 计谋）
            public int anyAttackType;
            public int damageType;            // `DamageType`（11 = `Stomp`）
            public int anyDamageType;
            public int onlyDamageByShuriken;      // `Ach_7`
            public int onlyDamageByMarkerlight;   // `Ach_53`
            public int triggerAbility;        // `TriggerAbility`：`AbilityTrigger` 数值（145 Codex / 300 Mob …）
            public int anyTrait;
            public int[] withTrait;           // `DefinedTrait` 数值表（5 = ephemeral · 610 = pack）
            public int anyKeyword;
            public int keyword;               // `Keyword` 枚举（35 = Beast）
            public int anySpellType;
            public int spellType;             // 260 = `CombatElixir`
            public int anyCardType; public int attackingType;   // `anyCardType=0` 时按 `attackingType` 筛卡型（原版 `CardPlayedCount.attackingType : CardTypeOptions`，`[HideIf("anyCardType")]`；0 Minion / 10 Hero / **20 Tactic** / 40 Whispers）—— `Ach_89` 用的就是 20（🆕 2026-11-01 `B115_W9` · `UI-08`：生成器早就把这一列写进 `f` 了，只是本 DTO 没声明 ⇒ `JsonUtility` 一直丢它；与 `anyCardType` 写在同一物理行 = 零行数漂移）
            public int onlyCountCompanions;   // `Ach_54`
            public int[] playModeBlocklist, playModeAllowlist;   // 102 条**全空** ⇒ 全模式放行
        }

        /// <summary>🆕 2026-10-25（`X2`）：`gameModes[]` 里那一格 —— 原版 `GamesPlayed` 只读
        /// `TypeReference` 的**运行时类型名**（`GamesPlayed__OnTrigger.c` 那段 `Type.IsAssignableFrom`）。</summary>
        [Serializable]
        public class GameModeRef { public string _typeNameAndAssembly; }


        [Serializable]
        public class CosmeticDto
        {
            public string id;      // `uniqueId`（32 位 hex）
            public string n;       // 显示名（**我们拼的**，见文件头）
            public int a;          // `cardArmy`（0 = 全阵营通用；其余是阵营 id，与 `FactionId` 同一套）
            public string art;     // 头像图名 = SO 的 `m_Name`，原样交给 `CardArt.Cosmetics`（**含空格**）
            /// <summary>🆕 **2026-10-18（W18）**：头像 SO 的 `nameTextReference` **原文**
            /// —— 原版的本地化键就是 `Avatars/&lt;它>`（`GetTranslation("Avatars/" + nameTextReference)`）。
            /// 老一批 SO 的这个值**不带** `Avatar_&lt;阵营>_` 前缀（`Aggressor Sergeant`），
            /// 新一批**带**（`Avatar_UM_Attack Bike`）⇒ 拿它当键才两批都命中。
            /// 现读：**469/469 条都有值**、命中官方表 **468/469**（只剩 `Terminator Sergeant`）。</summary>
            public string r;
            // 🆕 2026-12-26（会话440 · D4 排序取证）：生成器 `gen_profile_cosmetics.py` 新抽的原版 SO 字段。
            //   `rar`=cardRarity · `exp`=expansionPack · `inv`=inInventory · `show`=showInCollectionOptions(Hide0/Show5/OnlyIfOwned10)；
            //   `ord`= 原版 Addressables `cosmetics` 桶内同类型源序号（0 基，= uniqueId 升序，取证 §一/§五）。
            //   ⚠️ JSON 数组本身仍是**旧版存档下标兼容序**（阵营→英文名）；原版显示顺序由下面的视图函数现排。
            public int rar;
            public int exp;
            public int inv;
            public int show;
            public int ord;
        }

        /// <summary>一条装饰品。`Art` 只有头像有（称号的 `imageReference` 是空的）。</summary>
        public class Item
        {
            public string Id;
            public string Name;
            public int Army;
            public string Art;
            /// <summary>头像的 `nameTextReference` 原文（= 本地化键 `Avatars/&lt;NameRef>`）。
            /// 称号这条恒空（它们的键是 32 位 GUID，走 `Id`）。</summary>
            public string NameRef;
            // 🆕 会话440：原版 SO 字段 + catalog 源序号（见 `CosmeticDto`）。存档下标仍指 `_avatars/_titles` 的本表位置。
            public int Rarity, Expansion, InInventory, Show, Ord;
            public override string ToString() { return Name; }
        }

        /// <summary>一条成就（`Trophies` 页用）。**字段全是原版资产里真有的** —— 判据 → `资料/普查产出_0927/档案窗_Trophies页.md` §C3。</summary>
        public class Achievement
        {
            /// <summary>`eventId`（形如 `Ach_1`）。</summary>
            public string Id;
            /// <summary>显示名 —— **资产里的真字符串**（`ACH1 Slay the Warlord` 的 `m_Name` 去掉 `ACH&lt;n> ` 前缀）。</summary>
            public string Name;
            /// <summary>`challenge` 的 `id` 的**显示文本**（如 `Damage To Warlord`）。
            /// ⚠️ 原版那一格装的是 `LocalizedText`（I2 词条），**译文本地查不到** ⇒ 我们拿它顶，
            /// 并在界面上如实标着（`Shell/AchievementsMenu.cs` 的文件头）。
            /// 🔴 **这是给人看的**（可能被官方词条替换成中文）⇒ ⛔ 别拿它当匹配键。</summary>
            public string Challenge;
            /// <summary>🆕 **2026-10-24（E13）**：`challenge` 的 `id` **原文**（资产里的真字符串，如
            /// `Damage To Warlord`）—— 它**不过本地化**，是全表稳定的匹配键
            /// （判据 = `Resources/profile_cosmetics.json` 的 `achievements[].c`，由 `工具/gen_profile_cosmetics.py` 抽出）。
            /// <para>用途 = 成就进度写点按原版 challenge 名找成就（<see cref="FindIdByChallenge"/>）——
            /// 拿 `Id`（`Ach_N`）硬编码也能跑，但那样「这个 id 是哪条挑战」只能靠注释对，改不了资产。</para>
            /// <para>⚠️ **challenge id 不是唯一的**：`Upgrade Sautekh Cards T2` 在 Ach_27 / Ach_29 各有一条
            /// （2026-10-24 现读）。⇒ 只有「确认唯一」的那几条才走 <see cref="FindIdByChallenge"/></para></summary>
            public string ChallengeId;
            /// <summary>位标志：见 `TypeBattle` 那几个常量。</summary>
            public int Type;
            /// <summary>各档阈值（`rewards[].targetValue`）。</summary>
            public int[] Thresholds;
            /// <summary>各档奖励数量（就是 `Achievements/Points` 那个数）。</summary>
            public int[] Quantities;
            /// <summary>🆕 **2026-10-25（`X2`）**：原版触发源的**类名**（`DamageDeltToEnemyUnit` /
            /// `GamesPlayed` / `UpgradeCard` / `TriggerAbility` / `ConstantChallenge` …）。
            /// 结算时按它分流（判据 = 成就定义 SO 的 `challenge.type.class`）。</summary>
            public string Class;
            /// <summary>🆕 2026-10-25（`X2`）：过滤位的**原样 JSON**（解析结果缓存见 <see cref="FiltersOf"/>）。</summary>
            public string FiltersJson;
            /// <summary>🆕 2026-10-25（`X2`）：`allowOnTutorials` —— **教程局这一条计不计**
            /// （判据 = `MissionChallenge__ValidateMatchConditions.c`：`IsTutorialMatch` ⇒ 直接回它）。</summary>
            public bool TutorialOk;
            /// <summary>🆕 2026-10-25（`X2`）：`allowOnDuels` —— **决斗局这一条计不计**（现读 102 条全 false）。</summary>
            public bool DuelOk;
            public int TierCount { get { return Thresholds != null ? Thresholds.Length : 0; } }
            public override string ToString() { return Name; }
        }

        // ---- 分类（位标志）**值照原版** `Achievement.AchievementType`（`dump.cs:124729`-`124736`）----
        public const int TypeBattle = 1, TypeCollection = 2, TypeVictories = 4, TypeAccount = 8;
        /// <summary>四个分类的**运行期顺序** —— 原版 `AchievementsMenu.Awake` 走 `Enum.GetValues`（**按值升序**）⇒ Battle→Collection→Victories→Account。</summary>
        public static readonly int[] TypeOrder = { TypeBattle, TypeCollection, TypeVictories, TypeAccount };
        /// <summary>分类名。🔴 **2026-10-14（`A1803`）改成先取官方词条**
        /// （`Achievements/Types/{枚举名}`，官方有 `Battle`/`Collection`/`Victories`/`Account` 四条 + `Secret`），
        /// 取不到才回枚举名本身（改前的行为）。
        /// <para>⚠️ 改前的注写「原版真文案是 I2 词条 `Achievements/Types/{枚举名}`，译文在远端查不到」——
        /// 那个「查不到」**作废**（官方 zh-CN 表已到手），今天是**真取得到**。⛔ 预制体里那 4 个 `'Secret'` 仍别用（占位）。</para></summary>
        public static string TypeName(int t)
        {
            string name;
            switch (t)
            {
                case TypeBattle: name = "Battle"; break;
                case TypeCollection: name = "Collection"; break;
                case TypeVictories: name = "Victories"; break;
                case TypeAccount: name = "Account"; break;
                default: return "?";
            }
            return Loc.BulkOr("Achievements/Types/" + name, name);
        }
        /// <summary>按分类筛（`0` = 不筛）。</summary>
        public static List<Achievement> OfType(int type)
        {
            var all = Achievements;
            if (type == 0) return all;
            var r = new List<Achievement>();
            for (int i = 0; i < all.Count; i++) if (all[i].Type == type) r.Add(all[i]);
            return r;
        }

        static List<Item> _avatars, _titles;
        static List<Achievement> _ach;        static bool _loaded, _failed;
        static string _nameOverride;
        /// <summary>🆕 2026-10-18（W18）：官方表里**没有中文名**的头像条数 / 前 10 个例子
        /// （`Fill` 里记账，`EnsureLoad` 末尾**汇总出声一次** —— 逐条 warning 会刷 235 行）。</summary>
        static int _nameFallback;
        static readonly List<string> _nameFallbackSample = new List<string>();

        /// <summary>🔴 **玩家显示名 —— 全工程唯一一份**（档案窗的 `Player Name` 与联机层握手报的名字读的都是它）。
        /// · **原版这个名字来自服务器**（`PlayerInfo` 的玩家名），本地没有 ⇒ **默认取机器名**，
        ///   这是**我们的选择**（2026-09-26 联机那次定的口径：「我们没有玩家名那套数据源，用机器名当显示名，
        ///   并在界面/日志里说明」）；
        /// · 档案窗的 `ChooseNameWindow` 改名写的就是这里 —— **只在本次会话里有效**（我们**没有存档**，
        ///   原版那一步会上传服务器并扣改名费）；
        /// · **别再在别处写第二份**（`NetSession.PlayerName()` 原来自己取机器名，2026-09-27 已收口到这里）。</summary>
        public static string PlayerName
        {
            get { EnsureSave(); return string.IsNullOrEmpty(_nameOverride) ? DefaultPlayerName : _nameOverride; }
            set { _nameOverride = value; SaveIfAuto(); }
        }

        /// <summary>🔴 **默认显示名 —— 用户 2026-09-28 拍板：「暂时显示『玩家123』之类的」**。
        /// 原来这里是**机器名**（2026-09-26 联机那次定的，理由是「我们没有玩家名那套数据源」）——
        /// 现在改成这个固定占位名（界面上一眼看得出是占位，不会把 `DESKTOP-XXXX` 当成昵称）。
        /// ⚠️ **联机时两边若都没改过名就会同名** —— 玩家档案窗的改名窗可以改（`ProfileData.PlayerName` setter）。
        /// ⚠️ 原版这个名字来自服务器，本地没有 ⇒ **这是我们的选择**。
        /// <para>🆕 **2026-10-18（波 1b · `A1047` 裁定「翻」· 表 B2）**：字面量改走语言表
        /// （键 `MainMenu/Profile/DefaultPlayerName` —— ZH 逐字 = 原来那句 `玩家123`、EN `Player123`）。
        /// 🔴 **`const` 必须改成【属性】**：`Loc.T` **不是编译期常量**（`const` 编不过）；
        /// ⚠️ **也不能用 `static readonly`** —— 那在**类型初始化那一刻**就定死（换语言后**新弹的窗会停旧值**）；
        /// 属性每次都现取 ⇒ 跟着 `Loc.Current` 走。全仓消费点只有 `PlayerName` 那个 getter 一处。</para></summary>
        public static string DefaultPlayerName
        {
            get { return Loc.T("MainMenu/Profile/DefaultPlayerName"); }
        }

        /// <summary>469 张可选头像。⚠️ **本表的数组顺序 = 旧版存档下标兼容序（冻结的 v1：阵营 → 英文名）**，
        /// `AvatarIndex` 指的就是这里的下标；⛔ 不是原版显示顺序。档案页显示顺序用 <see cref="AvatarViewIndices"/>。</summary>
        public static List<Item> Avatars { get { EnsureLoad(); return _avatars; } }
        /// <summary>462 个称号。⚠️ 同 `Avatars`：本表顺序 = 冻结的旧存档下标兼容序，`TitleIndex` 指这里；显示顺序用 <see cref="TitleViewIndices"/>。</summary>
        public static List<Item> Titles { get { EnsureLoad(); return _titles; } }

        // ============================================================ 🆕 2026-12-26（会话440）原版头像/头衔显示视图
        // 判据（静态取证 `取证/会话440/D4_order/原版排序取证.md` §六 §七）：
        //   源集合 = `FullCosmeticCollection` = 原版 Addressables 标签 `cosmetics` 的定义全表；源顺序 = catalog 桶序
        //            = primary key = SO `uniqueId` 升序 → 生成器写成每条 `ord`（0 基）。
        //   头像 `AvatarTab.InitializeGameObjects`：
        //     Where(inInventory && !IsHidden) → Where(show!=OnlyIfOwned || IsUnlocked || id==当前已装备) →
        //     OrderBy(!IsUnlocked)（已解锁先）→ ThenBy(cardArmy)（稳定）。
        //     `IsUnlocked`：`uniqueId == DefaultAvatarId` 恒真，否则 InventoryManager.HasItem。
        //   头衔 `TitleTab.Initialize`（RAW `TitleTab__Initialize.c:169-174`，上一轮「无过滤」已订正）：
        //     Where(!IsHidden && inInventory && (show!=OnlyIfOwned || IsUnlocked)) →
        //     OrderByDescending(IsUnlocked)（已解锁先）→ ThenBy(cardArmy)（稳定）。
        //     `IsUnlocked`：`uniqueId == StarterTitleId` 恒真，否则 HasItem。
        //   ⇒ 本文件用显式三键 `(未解锁在前?, cardArmy, ord)` 排（等价于稳定两键；ord 唯一）。
        // 🔶 自己设计（非原版 · 仅离线夹具口径，服务器相关）：账号背包 `RawInventory` 由服务器下发、离线拿不到 ⇒
        //   按用户 2026-09-17 拍板「头像/头衔全解锁」：`isUnlocked == null` 时全部视为已解锁。
        //   `FeatureConfig.expansionsHidden/armiesHidden` 是远端配置、静态资产查不到实际表 ⇒ `isHidden == null` 取「无隐藏」。
        //   两参数只在将来做「部分拥有」夹具时传入；全员解锁下过滤 469/462 条全部放行，只剩 `cardArmy` 升序 + 同阵营 `ord` 升序。

        /// <summary>原版默认头像 SO id（`PlayerAvatarDataManager.DEFAULT_AVATAR_ID`；`Avatar_UM_Starter_Intercessor`＝仲裁者）。</summary>
        public const string DefaultAvatarId = "d151b0956783643be93696e46e711de6";
        /// <summary>原版初始头衔 id（`GameStaticData.starterTitleId`；`Title_All_Starter_Recruit`＝招募）。</summary>
        public const string StarterTitleId = "370bd66e623781d42a1e39cad3563a7f";

        // 🆕 2026-12-26（会话445 · 用户拍板 SHELL-D4-006：新档默认照原版「仲裁者＋招募」）
        //   原版新档 = DEFAULT_AVATAR_ID / starterTitleId；旧复刻新档落到清单第 0 条（侵略者士官／重型支援）。
        //   ⇒ 新档（无档 / SaveDto 哨兵 −1）才解析成原版默认；**旧档已有 0..n−1 下标（含旧默认 0）原样保留**，不覆盖既有选择。
        //   下标仍用规范表（AvatarIndex/TitleIndex 旧存档兼容序），不是显示序。
        public static int IndexOfAvatarId(string id)
        {
            var list = Avatars;
            if (list == null || string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return i;
            return -1;
        }
        public static int IndexOfTitleId(string id)
        {
            var list = Titles;
            if (list == null || string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return i;
            return -1;
        }
        /// <summary>原版新档默认头像下标（Avatar_UM_Starter_Intercessor「仲裁者」）；清单缺项回 −1 并出声。</summary>
        public static int OriginalDefaultAvatarIndex
        {
            get
            {
                int i = IndexOfAvatarId(DefaultAvatarId);
                if (i < 0) Debug.LogWarning("[Profile] 头像规范表缺原版默认 " + DefaultAvatarId + "（仲裁者）⇒ 无法解析原版默认");
                return i;
            }
        }
        /// <summary>原版新档默认头衔下标（Title_All_Starter_Recruit「招募」）；清单缺项回 −1 并出声。</summary>
        public static int OriginalDefaultTitleIndex
        {
            get
            {
                int i = IndexOfTitleId(StarterTitleId);
                if (i < 0) Debug.LogWarning("[Profile] 头衔规范表缺原版初始 " + StarterTitleId + "（招募）⇒ 无法解析原版默认");
                return i;
            }
        }
        /// <summary>新档头像哨兵（−1 = 没存过）；旧档已有合法下标一律不动（含旧默认 0＝侵略者士官）。</summary>
        public static int ResolveNewSaveAvatarIndex(int stored)
        {
            var list = Avatars;
            if (list != null && stored >= 0 && stored < list.Count) return stored;
            int d = OriginalDefaultAvatarIndex;
            return d >= 0 ? d : 0;
        }
        /// <summary>新档头衔：只把未选哨兵 −1 解析为原版「招募」；旧档任何合法下标原样保留。</summary>
        public static int ResolveNewSaveTitleIndex(int stored)
        {
            var list = Titles;
            if (list != null && stored >= 0 && stored < list.Count) return stored;
            int d = OriginalDefaultTitleIndex;
            return d >= 0 ? d : (list != null && list.Count > 0 ? 0 : -1);
        }
        static void ResolveNewSaveAvatarDefaultOnce()
        {
            int r = ResolveNewSaveAvatarIndex(_avatarIndex);
            if (r != _avatarIndex)
            {
                _avatarIndex = r;
                string nm = (Avatars != null && r >= 0 && r < Avatars.Count) ? Avatars[r].Name : "?";
                Debug.Log("[Profile] 新档默认头像 = 原版 DEFAULT_AVATAR_ID「" + nm + "」（下标 " + r + "）；旧档既有下标不覆盖");
            }
        }
        /// <summary>原版 `ShowInCollectionOptions.OnlyIfOwned`。</summary>
        public const int ShowOnlyIfOwned = 10;

        /// <summary>🆕 会话440：头像页显示顺序（每个元素 = `Avatars` 里的**规范下标**；下标与旧存档兼容，不随显示重排而变）。
        /// <paramref name="isUnlocked"/> = null ⇒ 🔶离线全解锁夹具；<paramref name="isHidden"/> = null ⇒ 无隐藏（离线夹具）；
        /// <paramref name="equippedId"/> = 当前已装备的 uniqueId（原版 OnlyIfOwned 过滤对「当前装备」放行）。</summary>
        public static List<int> AvatarViewIndices(System.Func<Item, bool> isUnlocked = null, string equippedId = null,
                                                  System.Func<Item, bool> isHidden = null)
        {
            var all = Avatars;
            var keys = new List<int>();
            for (int i = 0; i < all.Count; i++)
            {
                var it = all[i];
                bool unlocked = it.Id == DefaultAvatarId || isUnlocked == null || isUnlocked(it);
                if (it.InInventory == 0) continue;                                // inInventory（469/469 原值 =1）
                if (isHidden != null && isHidden(it)) continue;                   // !IsHidden()
                if (it.Show == ShowOnlyIfOwned && !unlocked && !(equippedId != null && it.Id == equippedId)) continue;
                keys.Add(i);
            }
            keys.Sort((x, y) =>
            {
                var a = all[x]; var b = all[y];
                int c = UnlockedRank(a, isUnlocked, DefaultAvatarId).CompareTo(UnlockedRank(b, isUnlocked, DefaultAvatarId));
                if (c != 0) return c;
                c = a.Army.CompareTo(b.Army);
                if (c != 0) return c;
                c = a.Ord.CompareTo(b.Ord);
                return c != 0 ? c : x.CompareTo(y);
            });
            return keys;
        }

        /// <summary>🆕 会话440：头衔页显示顺序（元素 = `Titles` 的规范下标）。参数口径同 <see cref="AvatarViewIndices"/>；
        /// 原版头衔过滤没有「当前已装备」例外（只 starter 或 HasItem 算解锁）。</summary>
        public static List<int> TitleViewIndices(System.Func<Item, bool> isUnlocked = null,
                                                 System.Func<Item, bool> isHidden = null)
        {
            var all = Titles;
            var keys = new List<int>();
            for (int i = 0; i < all.Count; i++)
            {
                var it = all[i];
                bool unlocked = it.Id == StarterTitleId || isUnlocked == null || isUnlocked(it);
                if (it.InInventory == 0) continue;                                // inInventory
                if (isHidden != null && isHidden(it)) continue;                   // !IsHidden()
                if (it.Show == ShowOnlyIfOwned && !unlocked) continue;
                keys.Add(i);
            }
            keys.Sort((x, y) =>
            {
                var a = all[x]; var b = all[y];
                int c = UnlockedRank(a, isUnlocked, StarterTitleId).CompareTo(UnlockedRank(b, isUnlocked, StarterTitleId));
                if (c != 0) return c;
                c = a.Army.CompareTo(b.Army);
                if (c != 0) return c;
                c = a.Ord.CompareTo(b.Ord);
                return c != 0 ? c : x.CompareTo(y);
            });
            return keys;
        }

        // 排序键：0 = 已解锁（排前） / 1 = 未解锁。默认（isUnlocked == null）= 离线全解锁 ⇒ 全 0。
        static int UnlockedRank(Item it, System.Func<Item, bool> isUnlocked, string alwaysId)
        {
            if (isUnlocked == null || it.Id == alwaysId) return 0;
            return isUnlocked(it) ? 0 : 1;
        }

        // ============================================================ 🆕 会话445 · SHELL-D4-007：部分拥有/未解锁态的「解锁探针」
        // 原版：`PlayerItem.IsUnlocked` = `InventoryManager.Instance.HasItem(this)`（账号背包 `RawInventory`，服务器下发）；
        //   `PlayerAvatar.IsUnlocked` 仅 `uniqueId==d151…`（DefaultAvatarId）恒真；`CosmeticItemTitle.IsUnlocked` 仅
        //   `uniqueId==370b…`（StarterTitleId）恒真（`取证/会话440/D4_order/原版排序取证.md` §一 第 8 条、§四）。
        // 🔶 离线口径（服务器相关，自设计）：没有账号背包 ⇒ 用户 2026-09-17 定「头像/头衔全解锁」，`UnlockProbeOverrideForTest == null`
        //   ⇒ 全部视为已解锁（生产默认，首屏不出现任何锁格）。该静态探针**只给 Editor 自检夹具**注入「部分拥有」，
        //   与 `AvatarViewIndices/TitleViewIndices` 的 `isUnlocked` 形参共用同一判定（`UnlockedRank` 已对默认/初始项恒真）。
        // 改坏法：把 AvatarTab/TitleTab 里的视图调用改回 `AvatarViewIndices(null, …)` ⇒ 夹具下所有格解锁、B 段锁格断言红。
        public static System.Func<Item, bool> UnlockProbeOverrideForTest;

        /// <summary>头像 `PlayerAvatar.IsUnlocked` 的离线等价物（默认头像恒真；探针 null = 全解锁）。</summary>
        public static bool IsAvatarUnlocked(Item it)
        {
            if (it == null) return false;
            if (it.Id == DefaultAvatarId) return true;
            var f = UnlockProbeOverrideForTest;
            return f == null || f(it);
        }

        /// <summary>头衔 `CosmeticItemTitle.IsUnlocked` 的离线等价物（初始头衔恒真；探针 null = 全解锁）。</summary>
        public static bool IsTitleUnlocked(Item it)
        {
            if (it == null) return false;
            if (it.Id == StarterTitleId) return true;
            var f = UnlockProbeOverrideForTest;
            return f == null || f(it);
        }

        // ---- 🔴 **当前选中的头像 —— 全工程唯一一份**（2026-09-27 收口）----
        //
        // 【为什么收到这儿】原来这个选择只存在 `AvatarTab.Selected`（**那个页签实例上的字段**）——
        //   ⇒ 关掉档案窗就没了，而**主菜单顶栏那块头像根本读不到它**（顶栏比档案窗先建）。
        //   与 `PlayerName` 同一个路子：**两处各存一份 = 迟早不一致**。
        //
        // ⚠️ **原版这个选择来自服务器**（`PlayerAvatarDataManager` 的存档），我们**没有存档**
        //   ⇒ 只在本次会话里有效（重开游戏回默认）。这一点与 `PlayerName` 完全同性质。
        //
        // ⚠️ **默认「第 0 张」是我们挑的**：原版没选过时回落到
        //   `PlayerAvatarDataManager.get_DefaultAvatarItem()`（一个**真·默认头像**，靠某字段等于一个常量来挑），
        //   而那个常量字符串在 `.rdata` 里**没解出来** ⇒ 本地复刻不了那一条。
        //   列表是按「阵营 → 名字」排好序的 ⇒ 第 0 张 = 第一个阵营的第一张。**别当成原版行为。**

        /// <summary>当前选中头像的**下标**（档案窗 `Avatar` 页写、顶栏/`Profile` 页/`Ranked` 页读）。
        ///
        /// <para>🔴 **2026-10-19（`A1519`）就地硬化**：这里原来是一个 **`public static` 可变字段**
        /// `public static int AvatarIndex = 0;` —— 任何自检都能改它，而改了不还原就会**漏到后面每一节**
        /// （本类是全工程唯一一份选中态：`TopBar` / `BattleDriver` / `DeckRuntime` 全读它）。
        /// 现在收成**属性 + 私有后备字段**：写口只剩这一个，将来要加审计 / 夹取只改这一处。</para>
        ///
        /// <para>🔴 **「谁改谁还原」—— 已知写点逐个列在这里**（新加写点请补进来，铁律 6：清单只留一处）：
        /// · **生产**：`Shell/AvatarTab.cs` 的 `Selected` setter（玩家在档案窗真选头像）——
        ///   这是**正常状态变更**，⛔ 别把它当成「漏状态」去治。
        /// · **自检**：`Editor/MainMenuScene.cs`（顶栏立绘跟着换那一格）、
        ///   `Editor/BattleScene.cs`（`A1502②` 立绘跟随 + 同 seed 引擎输出）。
        ///   ⇒ 自检一律用 <see cref="SetAvatarIndexForTest"/>(返回原值) + <see cref="RestoreAvatarIndexForTest"/>，
        ///   ⛔ 别直接 `AvatarIndex = x`（那样「改完漏没漏」只能靠人记，正是 `A1519` 的病灶）。</para>
        ///
        /// <para>⚠️ 为什么 setter 还留 **public**（⛔ 别改成 `private` / `internal`）：生产侧 `Shell/AvatarTab.cs`
        /// 与 `Editor/*` 的自检分属两个程序集，而它们**都要写**；C# 做不到「这个 setter 只给自检可见」。
        /// ⇒ 硬化落在「**唯一写口 + 成对的测试 API + 写点清单**」这三件上。</para>
        /// <para>⚠️ setter **不夹取**（与原来的字段逐位同语义）：越界值由下面两个读口各自 `Mathf.Clamp`。</para></summary>
        public static int AvatarIndex
        {
            get { EnsureSave(); return _avatarIndex; }
            set { _avatarIndex = value; SaveIfAuto(); }
        }
        static int _avatarIndex = 0;

        /// <summary>🆕 **2026-10-19（`A1519`）自检专用** —— 改头像下标并**返回原值**。
        /// 收尾必须把返回值交给 <see cref="RestoreAvatarIndexForTest"/>。
        /// <para>为什么要有这个口：`AvatarIndex` 是全工程唯一一份选中态，自检改了不还原会**跨节漏状态**
        /// （`A1519`）。返回值把「原值是什么」固定成**一次数据传递** ⇒ 调用方不用自己再存一份
        /// （省掉「存了但存错了时机」那一类坑）。</para></summary>
        public static int SetAvatarIndexForTest(int index)
        {
            EnsureSave();                 // 先读盘，别让「加载」在测试写完之后把值盖掉
            int prev = _avatarIndex;
            _avatarIndex = index;
            return prev;
        }

        /// <summary>🆕 **2026-10-19（`A1519`）自检专用** —— 把 <see cref="SetAvatarIndexForTest"/> 交回的原值放回去。
        /// ⚠️ 只做赋值、**不夹取**（原值本来就来自这个字段）。</summary>
        public static void RestoreAvatarIndexForTest(int saved) { EnsureSave(); _avatarIndex = saved; }

        /// <summary>当前选中头像的**图名**（喂给 `CardArt.Cosmetics`）。清单没读进来时返回 null。</summary>
        public static string AvatarArt
        {
            get
            {
                var list = Avatars;
                if (list == null || list.Count == 0) return null;
                return list[Mathf.Clamp(AvatarIndex, 0, list.Count - 1)].Art;
            }
        }

        /// <summary>当前选中头像的**显示名**。</summary>
        public static string AvatarName
        {
            get
            {
                var list = Avatars;
                if (list == null || list.Count == 0) return "";
                return list[Mathf.Clamp(AvatarIndex, 0, list.Count - 1)].Name;
            }
        }

        // ---- 🔴 **当前选中的称号 —— 全工程唯一一份**（2026-10-17 · `T20` / `A2118`）----
        //
        // 【为什么收到这儿】原来这个选择只存在 `TitleTab.Selected`（**那个页签实例上的字段**）——
        //   ⇒ 关掉档案窗就没了，而**战斗 HUD 名牌更读不到它**（`BattleDriver.BuildHudExtras` 当年
        //   只能恒 `SetTitle(null, null)`，称号那一块永远不显示）。与 `AvatarIndex` 完全同性质：
        //   **两处各存一份 = 迟早不一致**（同 `CLAUDE.md` §三 那条）。
        //
        // ⚠️ **原版这个选择来自服务器存档**（`PlayerDataManager.set_PlayerTitle` + `UploadOnlineDemoData`，
        //   见 `Shell/TitleTab.OnSelectClicked` 原来那条日志），我们**没有存档**
        //   ⇒ 只在本次会话里有效（重开游戏回到「没选」）。与 `AvatarIndex` / `PlayerName` 同一条边界。
        //
        // ⚠️ **默认 −1 = 没选**（**不是 0**）：原版没选过时 `PlayerDataManager.get_PlayerTitle` 是空的
        //   ⇒ 名牌上**整块不显示**（判据 = `PlayerProfileUIController__SetProfileTitle.c` 的
        //   `!IsNullOrEmpty`）。⛔ 别学头像那样给个默认下标 —— 那等于凭空给玩家一个他从没选过的称号。

        /// <summary>当前选中称号的**下标**（**−1 = 没选**）。档案窗 `Title` 页写；战斗 HUD 名牌读。
        /// <para>🆕 **2026-10-22（P1 · 账户界面批次）**：从裸字段改成**属性** —— 写口加一层 `SaveIfAuto()`
        /// （落盘层见本文件末尾「本地存档」那一节）。读口 `EnsureSave()` 保证先读盘再返回；
        /// ⛔ 语义不变（setter 仍**不夹取**，越界由读口 `TitleName` 挡）。</para></summary>
        public static int TitleIndex
        {
            get { EnsureSave(); return _titleIndex; }   // ⛔ 纯读、无副作用（2026-10-27 B1UI 改回）—— 「默认称号」那条兜底已挪到装载期（`EnsureSave` 里 `LoadFromDisk()` 之后，只跑一次）
            set { _titleIndex = value; SaveIfAuto(); }
        }
        static int _titleIndex = -1;

        /// <summary>当前选中称号的**显示名**。没选（`TitleIndex &lt; 0`）/ 越界 / 清单为空 ⇒ **`""`**
        /// （空串 = 没有称号 ⇒ HUD 那一块整块关，判据见 `BattleDriver.SetTitle`）。</summary>
        public static string TitleName
        {
            get
            {
                var list = Titles;
                if (list == null || list.Count == 0) return "";
                if (TitleIndex < 0 || TitleIndex >= list.Count) return "";
                return list[TitleIndex].Name;
            }
        }
        /// <summary>102 条成就（`Trophies` 页）。</summary>
        public static List<Achievement> Achievements { get { EnsureLoad(); return _ach; } }

        // ============================================================ 🆕 2026-10-24（E13）：成就进度写点要用的键
        //
        // 🔴 **下面是【资产真数】里的 challenge 原文**（`Resources/profile_cosmetics.json` 的
        //    `achievements[].c`，⛔ 别改这个文件）—— 每个常量后面注着落到哪一条成就、阈值是多少。
        // ⚠️ 用 `FindIdByChallenge` 而不是把 `Ach_N` 硬编码进调用点：id 是生成器抽出来的，
        //    challenge 名是**卡面/资产里的原话** ⇒ 后者可读、也能由本表的常量逐条对上。
        // ⛔ 别加「看着像」的键：challege 名重复的（`Upgrade Sautekh Cards T2` = Ach_27 / Ach_29）
        //    一律不进这张表（`FindIdByChallenge` 会返回第一个并出声）。

        /// <summary>`Damage To Warlord` ⇒ `Ach_1`（阈值 1000/10000/50000/250000/999999）——
        /// 数据源 = `Ctx.DamageToEnemyWarlord[seat]`（`RuleCore.ApplyDamage` 督军那一格）。</summary>
        public const string ChallengeDamageToWarlord = "Damage To Warlord";
        /// <summary>`Collect Skulls` ⇒ `Ach_19`（阈值 50/500/2000/10000/50000）——
        /// 数据源 = 结算那一刻的骷髅数（`BattleDriver._foeSkullCount`，与 HUD 那个 `x N` 同源）。</summary>
        public const string ChallengeCollectSkulls = "Collect Skulls";
        /// <summary>`Gain Faith` ⇒ `Ach_63`（阈值 10/100/400/1000/2000）——
        /// 数据源 = `PlayerState.Faith`（引擎里**只增不减**的信仰，见那个字段的注释）。</summary>
        public const string ChallengeGainFaith = "Gain Faith";
        /// <summary>`Play Ranked Multiplayer Matches` ⇒ `Ach_37`（阈值 25/100/1000/5000/10000）。</summary>
        public const string ChallengeRankedPlayed = "Play Ranked Multiplayer Matches";
        /// <summary>`Win Ranked Multiplayer Matches` ⇒ `Ach_38`（阈值 10/50/500/5000/10000）。</summary>
        public const string ChallengeRankedWon = "Win Ranked Multiplayer Matches";

        /// <summary>🆕 **2026-10-24（E13）**：按**原版 challenge 原文**找成就 id（= 写点用的键）。
        /// <para>返回 `null` = 资产里没有这一条（**调用方必须如实出声**，⛔ 别静默当 0 写）。</para>
        /// <para>⚠️ challenge 原文**不保证唯一**（`Upgrade Sautekh Cards T2` 两条）⇒ 命中多条时返回第一条
        /// 并 `LogWarning`。要用它，先确认那条 challenge 在 102 条里唯一（本类上面那几个常量都是核过的）。</para></summary>
        public static string FindIdByChallenge(string challengeId)
        {
            if (string.IsNullOrEmpty(challengeId)) return null;
            var all = Achievements;
            string hit = null; int n = 0;
            for (int i = 0; i < all.Count; i++)
                if (string.Equals(all[i].ChallengeId, challengeId, StringComparison.Ordinal))
                { if (hit == null) hit = all[i].Id; n++; }
            if (n > 1)
                Debug.LogWarning("[Profile] challenge「" + challengeId + "」在成就表里出现了 " + n
                               + " 次（第一条 = " + hit + "）⇒ 按第一条写；要用这条请先确认它唯一");
            return hit;
        }

        // ============================================================================
        //  🆕 2026-10-25（执行代理 `X2`）：成就的「原版触发源」那一半
        //  —— 过滤位 / 教程·决斗·回放闸 / 按 `Ach_N` 写入 / 结算那一句
        //
        //  判据与施工单 = `资料/待办判据_成就计数器_1025b.md`（§B-0 数据层 · §B-1 存哪 ·
        //  §B-4 结算统一成一处 · §二① 教程闸）。
        //  🔴 **为什么要有这一节**：97 条成就的触发源在引擎里**没有计数器**（近战/远程伤害拆分、
        //     关键词触发次数、升级卡、对局胜负…），E13 只接了 5 条。用户 2026-10-25 拍板**要补**。
        //  🔴 **两条硬口径**：
        //     ① **一律按 `Ach_N` 写**（⛔ 不再走 `FindIdByChallenge`）—— challenge 原文**有重名**
        //        （`Upgrade Sautekh Cards T2` = `Ach_27`/`Ach_29` 等三组，判据 §F5）⇒ 按原文找会串台；
        //     ② **闸在写之前**（回放一律不计 / 教程按 `TutorialOk` / 决斗按 `DuelOk`）——
        //        原来完全没有这道闸（判据 §F1：`Ach_63` 在教程局会**误涨**）。
        // ============================================================================

        /// <summary>`Ach_17`（`ConstantChallenge`：累计登录天数）—— 由 `DailyData.RecordLogin` 写。</summary>
        public const string IdAchLoginTotalDays = "Ach_17";
        /// <summary>`Ach_18`（`ConstantChallenge`：连续登录天数）—— 同上。</summary>
        public const string IdAchLoginStreakDays = "Ach_18";
        /// <summary>`Ach_15`（`ContainersOpen`：开卡包）—— 由 `Shell/BoosterPackOpenWindow.Open` 写。</summary>
        public const string IdAchContainersOpen = "Ach_15";
        /// <summary>`Ach_20`（`DraftWins`：一次轮抽 run 内的胜场）—— 由 `Shell/DraftModeWindow` 收尾那一拍写。</summary>
        public const string IdAchDraftWins = "Ach_20";
        /// <summary>`Ach_24`（`RewardCollected`：收集不同的牌）—— 由 <see cref="RecordCardPoolCollectedOnce"/> 写。</summary>
        public const string IdAchCardPool = "Ach_24";
        /// <summary>`Ach_16`（`CompleteCampaign`：完成战役）—— 由
        /// `Shell/CampaignData.NotifyCampaignCompletionIfAllClaimed` 写（唯一写点，`checkAlreadyCompleted=1` 语义）。</summary>
        public const string IdAchCompleteCampaign = "Ach_16";

        static Dictionary<string, Filters> _filters;

        /// <summary>一条成就的**过滤位**（`f` 那一格解出来的固定形状）。解析一次后缓存。
        /// <para>返回 `null` = 这一份 json **没有那三格**（旧生成的 `profile_cosmetics.json`）
        /// 或解析失败 —— 调用方必须**当作「判不了」放行还是拦下要自己说清**（本类一律**不写**，
        /// 因为写错进度比不写更糟；`EnsureLoad` 会汇总出声一次）。</para></summary>
        public static Filters FiltersOf(Achievement a)
        {
            if (a == null || string.IsNullOrEmpty(a.Id)) return null;
            EnsureLoad();
            if (_filters == null) _filters = new Dictionary<string, Filters>();
            Filters f;
            if (_filters.TryGetValue(a.Id, out f)) return f;
            if (string.IsNullOrEmpty(a.FiltersJson)) { _filters[a.Id] = null; return null; }
            try { f = JsonUtility.FromJson<Filters>(a.FiltersJson); }
            catch (Exception e)
            {
                Debug.LogWarning("[Profile] 成就「" + a.Id + "」的过滤位解析失败：" + e.Message
                               + " ⇒ 这一条按「判不了」处理（不写进度）");
                f = null;
            }
            _filters[a.Id] = f;
            return f;
        }

        /// <summary>按 `Ach_N` 找那一条成就（102 条线性扫，够快）。找不到 ⇒ `null`。</summary>
        public static Achievement AchievementById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var all = Achievements;
            for (int i = 0; i < all.Count; i++)
                if (string.Equals(all[i].Id, id, StringComparison.Ordinal)) return all[i];
            return null;
        }

        /// <summary>
        /// **这一条成就在这个模式下计不计** —— 逐句照原版
        /// `MissionChallenge__ValidateMatchConditions.c`：
        /// <list type="number">
        ///   <item>`IsReplayMatch` ⇒ **false**（**回放一律不计**）；</item>
        ///   <item>matchType `== 1`（**决斗**）⇒ 返回 `allowOnDuels`（现读 102 条**全 false**）；</item>
        ///   <item>`IsTutorialMatch` ⇒ 返回 `allowOnTutorials`（现读 **42 条 true / 60 条 false**）；</item>
        ///   <item>否则走 `playModeAllowlist` / `playModeBlocklist`（102 条**两格全空** ⇒ 全放行）。</item>
        /// </list>
        /// <para>⚠️ 我们的 `GameMode.Replay` / `TutorialReplay` 也算「回放」（原版是 `IsReplayMatch` 一个布尔，
        /// 本地那两种局都不该涨成就 —— 与「回放不记账」同一条口径）。</para>
        /// </summary>
        public static bool AchievementAllowed(Achievement a, GameMode mode, bool replay)
        {
            if (a == null) return false;
            if (replay || mode == GameMode.Replay || mode == GameMode.TutorialReplay) return false;
            if (mode == GameMode.Duel) return a.DuelOk;
            if (mode == GameMode.Tutorial) return a.TutorialOk;
            var f = FiltersOf(a);
            if (f != null)
            {
                if (ContainsMode(f.playModeBlocklist, mode)) return false;
                if (f.playModeAllowlist != null && f.playModeAllowlist.Length > 0
                    && !ContainsMode(f.playModeAllowlist, mode)) return false;
            }
            return true;
        }

        static bool ContainsMode(int[] list, GameMode mode)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Length; i++) if (list[i] == (int)mode) return true;
            return false;
        }

        /// <summary>**带闸**地按 `Ach_N` 累加一条成就。返回 `true` = 真写了。
        /// <para>闸不过 / delta ≤ 0 / 找不到那条 id ⇒ 不写（找不到那条会**出声**，⛔ 不静默）。
        /// 纪律同 <see cref="AddAchievementValue"/>（累加、不封顶）。</para></summary>
        public static bool GainAchievement(string id, int delta, GameMode mode, bool replay)
        {
            if (delta <= 0) return false;
            var a = AchievementById(id);
            if (a == null)
            {
                Debug.LogWarning("[Profile] 成就进度写点：成就表里**没有** id「" + id + "」⇒ 这一项没写"
                               + "（⛔ 不编 id / 不拿别的数顶上）");
                return false;
            }
            if (!AchievementAllowed(a, mode, replay)) return false;
            AddAchievementValue(id, delta);
            return true;
        }

        /// <summary>**不带模式闸**地按 `Ach_N` 累加（**对局之外**的动作专用：升级卡 / 登录）。
        /// <para>为什么不带闸：教程 / 决斗 / 回放闸是**对局条件**（原版 `ValidateMatchConditions`），
        /// 升级卡、登录这些动作根本不在一局里 ⇒ 没有模式可判。102 条的 `playModeAllow/Blocklist`
        /// 又全空 ⇒ 「对局外」这一档在原版也没有额外限制。</para></summary>
        public static bool GainAchievementOutsideMatch(string id, int delta)
        {
            if (delta <= 0) return false;
            if (AchievementById(id) == null)
            {
                Debug.LogWarning("[Profile] 成就进度写点（对局外）：成就表里**没有** id「" + id + "」⇒ 没写");
                return false;
            }
            AddAchievementValue(id, delta);
            return true;
        }

        /// <summary>🆕 **2026-10-25（`X2`）**：把进度**抬到至少** `value`（原版 `AchievementPersistence.highestValue`
        /// 的语义 —— **进度只涨不落**）。
        /// <para>用途 = `ConstantChallenge` 那两条（`Ach_17` 累计登录 / `Ach_18` 连登）：它们记的是
        /// **当前状态**（连登断了会归 1），而原版存档带 `highestValue` ⇒ **连登断签不该让成就进度倒退**。</para>
        /// <para>🆕 会话450（账号域收口）：这是**真实进度上报直写口**，与累加口 <see cref="AddAchievementValue"/>
        /// 一致 —— 进度从 before **真实抬到** after 时调 <see cref="AchievementMilestoneToast.OnValueChanged"/>（每跨一档弹一条）。
        /// `value &lt;= cur` 不写、不落盘、不弹；下调从不弹；id 无对应成就 / 无阈值表时 Toast 自带守卫（不抛）。
        /// ⛔ 启动播种/全解锁补记（<see cref="RecordCardPoolCollectedOnce"/>）走静默核心口 `notify=false`，不误弹。</para></summary>
        public static void SetAchievementValueAtLeast(string id, int value)
        {
            SetAchievementValueAtLeastCore(id, value, true);
        }

        /// <summary>`SetAchievementValueAtLeast` 的实现。<paramref name="notify"/>=false 仅供「状态播种」（卡池全解锁补记）：
        /// 只把值写进去、不弹跨档 Toast（原版启动不因补记弹成就；真实进度上报才弹）。</summary>
        static void SetAchievementValueAtLeastCore(string id, int value, bool notify)
        {
            if (string.IsNullOrEmpty(id)) return;
            EnsureSave();
            int cur;
            if (!_achProgress.TryGetValue(id, out cur)) cur = 0;
            if (value <= cur) return;                                  // 同值 / 更小（只涨不落）⇒ 不写不弹
            int before = Mathf.Max(0, cur), after = Mathf.Max(0, value);
            _achProgress[id] = value; RaiseAchievementHighest(id, value);
            if (notify && after > before) AchievementMilestoneToast.OnValueChanged(id, before, after);   // 与累加口同口径：每跨一档一条；只在写口弹一次（Raise 不弹）
            SaveIfAuto();
        }

        /// <summary>🆕 **2026-10-25（执行代理 `X18`）**：`Ach_24`（`RewardCollected`：**收集不同的牌**）
        /// —— 把进度对齐到「官方可见卡池张数」（新档一次抬到 n；旧档高于 n 的人工虚增值回落到 n；幂等）。
        /// <para>🆕 **会话462**：基数从「引擎全池 `Load().Count`」改为逐张过 <see cref="RuleEngine.CardDatabase.IsOfficialVisible"/>。
        /// 引擎池 1,142 = 官方 1,129（其中 `show=0` 隐藏 124）+ 自设 `TRANSFORM_*` 13；成就只算玩家可见的官方/可获得卡
        /// （现读 1,005），不再拿自设/隐藏行灌水。阈值 60/120/180/270/348 五档仍全达到；⛔ 不写死 1005。</para>
        /// <para>🔴 **口径 = 我们挑的「全解锁」，不是原版口径**（判据 §五最后一段）：
        /// 原版这条在**领卡牌奖励**时按卡去重累加（`RewardCollected__OnTrigger.c` 的
        /// `ignoreDuplicates=1` + `checkAlreadyCollected=1`）；本项目「卡池全解锁」⇒ **没有领取动作**
        /// ⇒ 本地零信号。用户 2026-09-17 定的边界②（卡池全解锁）与 2026-10-25 的「补计数器」一起
        /// 逼出这个折中：**首次加载档案时把卡池张数记一次**。</para>
        /// <para>🔴 **取哪个数**：逐张过 `CardDatabase.IsOfficialVisible` 现算（旧实现取 `Load().Count` 全池，含
        /// 13 张自设 + 124 张官方隐藏，不是收藏窗能看到的集合）；⛔ **不写死张数**，
        /// ⛔ 也不取 `cards_truth.json` 的 1351（含 222 张未进引擎的隐藏 SO，收藏窗看不到）。
        /// 原版五档阈值 60·120·180·270·348 ⇒ 这个数一开局就把 5 档全打满（如实标）。</para>
        /// <para>**为什么用 `SetAchievementValueAtLeast` 而不是累加**：这条的语义是「**一共收集了多少种**」，
        /// 是个**状态量**（原版档案的 `highestValue`）⇒ 同一个玩家每次启动不能越加越多。</para></summary>
        /// <returns>这次改变的差值（0 = 已经记过 / 卡池读不到）。</returns>
        public static int RecordCardPoolCollectedOnce()
        {
            EnsureSave();
            int n;
            try
            {
                var pool = RuleEngine.CardDatabase.Load();
                n = 0;
                if (pool != null) for (int i = 0; i < pool.Count; i++) if (RuleEngine.CardDatabase.IsOfficialVisible(pool[i])) n++;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Profile] `Ach_24` 取卡池张数失败：" + e.Message + " ⇒ 这一项没写");
                return 0;
            }
            if (n <= 0)
            {
                Debug.LogWarning("[Profile] `Ach_24` 取到的卡池张数是 0（`cards_engine` 没读进来？）⇒ 这一项没写");
                return 0;
            }
            int cur;
            if (!_achProgress.TryGetValue(IdAchCardPool, out cur)) cur = 0;
            // 会话462：旧版本把全池 1,142 直接播进过 `Ach_24`（含 13 自设 + 124 隐藏）。唯一卡收集进度不可能超过
            //   当前官方可见卡数 ⇒ 旧档里高于 n 的人工虚增值只此一处回落到 n（同时回落 highest，静默不弹 Toast）。
            if (cur > n)
            {
                _achProgress[IdAchCardPool] = n;
                int high;
                if (_achHighest != null && _achHighest.TryGetValue(IdAchCardPool, out high) && high > n) _achHighest[IdAchCardPool] = n;
                SaveIfAuto();
                return 0;
            }
            if (cur == n) return 0;
            // 新档/低于 n 仍走 `SetAchievementValueAtLeast` 同一条语义（只涨）；仅上面“旧自设虚增值 > n”被回落。
            // 🆕 会话450：本处是**启动/首次加载的全解锁播种**（`EnsureSave` 装载期调；卡池张数一步跨满 5 档）——
            //   不是玩家真实进度上报 ⇒ 走静默核心口 `notify=false`：值照写、⛔ 不弹跨档 Toast（否则新档一启动就误弹 5 条）。
            SetAchievementValueAtLeastCore(IdAchCardPool, n, false);
            return n - cur;
        }

        /// <summary>
        /// **结算那一句**（唯一调用点 = `BattleDriver.AwardAchievements`）：把本局的
        /// <see cref="AchievementTally"/> + 结算那一刻的几个量，按 102 条各自的 `Class` / 过滤位
        /// 算出每条的增量，**带闸**写下去。
        ///
        /// <para>🔴 **口径三条**（判据 §二 / §B-4）：</para>
        /// <list type="number">
        ///   <item>**按 `Ach_N` 写**（⛔ 不走 challenge 原文，原文有重名）；</item>
        ///   <item>**模式口径按原版**（`GamesPlayed__OnTrigger.c`：看的是**模式**，**不是「对手是不是真人」**）
        ///         —— 2026-10-25 主对话裁断（判据 §F2）：`Classic` = 排位、`ClosedDeck` = 轮抽，
        ///         E13 当初加的 `_net != null` 条件**已去掉**（单机排位 / 单机轮抽照样计）；</item>
        ///   <item>**阵营**按我方督军的 `CardDef.Faction` 比 `Filters.army`（映射唯一一处 =
        ///         `TargetCriteriaEval.FactionOfArmy`）。</item>
        /// </list>
        /// </summary>
        /// <param name="tally">本局计数（`Ctx.Tally`；自检可以自己 new 一个喂数）。</param>
        /// <param name="me">我方座位（0/1）—— tally 里按它取自己那一份。</param>
        /// <param name="damageToEnemyWarlord">`Ach_1` 用：打敌方**督军**的实际伤害。</param>
        /// <param name="skullsCollected">`Ach_19`。</param>
        /// <param name="faithGained">`Ach_63`。</param>
        /// <param name="faction">我方督军的阵营名（`CardDef.Faction`；不知道就传 `null` ⇒ 带阵营过滤的那几条**不写**）。</param>
        /// <param name="won">我方赢（平局/输 = false）。</param>
        /// <param name="replay">这一局是**回放**（一律不计）。</param>
        public static void ApplyAchievementTally(AchievementTally tally, int me,
                                                 int damageToEnemyWarlord, int skullsCollected,
                                                 int faithGained, GameMode mode, string faction,
                                                 bool won, bool replay, int spiritStonesGained = 0)
        {
            if (tally == null) return;
            var all = Achievements;
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i];
                int delta = TallyDeltaOf(a, tally, me, damageToEnemyWarlord, skullsCollected,
                                         faithGained, mode, faction, won, spiritStonesGained);
                if (delta > 0) GainAchievement(a.Id, delta, mode, replay);
            }
        }

        /// <summary>一条成就在这一局的增量（纯函数 —— 自检可以直接喂它，不必真打一局）。
        /// 认不出 / 数不到 ⇒ **0**（⛔ 不猜）。每个 `case` 都注了判据出处。</summary>
        public static int TallyDeltaOf(Achievement a, AchievementTally tally, int me,
                                       int damageToEnemyWarlord, int skullsCollected,
                                       int faithGained, GameMode mode, string faction, bool won, int spiritStonesGained = 0)
        {
            if (a == null || tally == null || (me != 0 && me != 1)) return 0;
            var f = FiltersOf(a);
            switch (a.Class)
            {
                // ---- 伤害（`OnDamageDelt`）：按类别取本局实际伤害 ----
                case "DamageDeltToEnemyUnit":
                    // `Ach_1` = `enemyType=10`（**督军**）+ 不过滤类/型 ⇒ 用结算那一刻的督军伤害。
                    if (string.Equals(a.Id, "Ach_1", StringComparison.Ordinal)) return damageToEnemyWarlord;
                    if (f == null) return 0;
                    return tally.DamageRawOf(me, DamageKindOf(f));   // 🔴 2026-10-29（执行代理 `B97_W12` · 账 `战斗逻辑驱动:1004`）：原版 `DamageDeltToEnemyUnit__OnDamageDelt.c:81` 记的是 `DamageInfo.damageValue(+0x18)` = **扣甲前**（absorbed 也计），我们原来读的是**扣甲后**的 `DamageOf`（`DamageByKind`）⇒ 换成 raw 那一格（`AchievementTally.DamageByKindRaw`，写点 `RuleCore.ApplyDamageCore:8485`）。🔴 两个格子是**二选一**：本分支里只许出现 `DamageRawOf`（同时读会双计）。

                // ---- 能力触发（`TriggerAbility`）：按 `triggerAbility` 数值取次数 ----
                case "TriggerAbility":
                    if (f == null || f.triggerAbility <= 0) return 0;
                    return tally.TriggerOf(me, f.triggerAbility);

                // ---- 出牌（`CardPlayedCount`）：按过滤位挑一个标签 ----
                case "CardPlayedCount":
                    {
                        int tag = CardPlayedTagOf(f);
                        return tag < 0 ? 0 : tally.CardsPlayedOf(me, tag);
                    }

                // ---- 骷髅 / 信仰（E13 已有）----
                case "SkullsCount":   return skullsCollected;
                case "CollectFaith":  return faithGained;   case "CollectSpiritStone": return spiritStonesGained;   // 🆕 B89-E30（账 `L165`，⛔ 与上一格写在同一物理行 = 为零行数变化）：原版 `CollectSpiritStone.OnCollectSpiritStone`（`CollectSpiritStone.cs:21`）= 收到收集信号就 `UpdateProgress(obj.Amount)` 累加；我们的等价物 = 结算口传进来的本局「真收了路基石」累计（`BattleDriver._waystonesCollected`，读口 `WaystonesCollectedForTest`）。⚠️ 现读 102 条成就里 **0 条**用它 ⇒ 今天零可见后果（接的是「这条通道在」，不是改数字）。`spiritStonesGained` 是**末尾可选形参** ⇒ `Editor/**` 那些既有调用点一字不用改。

                // ---- 隐秘 / 破坏（判据 §B-3 #14）----
                // 写点 = `EffectResolver` 里**三处造隐秘**（`DoCreate` 手牌支 · `DA44` 的 `todeck` 支 ·
                // 任务点满阈值入牌库）与**一处造破坏**（`DoCreate` 的 `enemyhand` 支）——
                // 都是原版 `BroadcastSecretCreated` / `BroadcastSabotageCreated` 的同一批落点。
                // 归属 = 造牌的施放者（`Tally` 里就按那个座位记）。
                case "CreateSecret":    return tally.SecretsOf(me);      // `Ach_78` `Create Secrets`
                case "AddSabotageCard": return tally.SabotageOf(me);     // `Ach_65` `Add Sabotage cards to the enemy hand`

                // ---- 授予 / 再造 / 暴群（判据 §B-3 #12 / #13 / #15）----
                // 四条都按**施放者座位**记（`Tally` 里就是那个座位），读我方那一份。
                // · `GiveHuntsMark`   = `ApplyOneGain` 的 huntmark 授予点（原版 `GiveHuntsMark__OnAddCardEffect.c`：每次 +1）
                // · `GiveMarkOfChaos` = `GrantDarkPactCore` 的 `AddKeyword(DarkPact,1)`（原版 `GiveMarkOfChaos__OnAddCardEffect.c`）
                // · `UnitReanimated`  = `DoReanimate` 的两条支（原版那格 `unit+0x40` 过滤语义没解出来 ⇒ **近似**）
                // · `UnitSwarmCount`  = `RuleCore.SwarmMergeNow`（原版方法体撞名丢失 ⇒ 取「真合并了才算」，**近似**）
                case "GiveHuntsMark":   return tally.HuntMarksOf(me);     // `Ach_96` `Give Hunt Marks`
                case "GiveMarkOfChaos": return tally.MarksOfChaosOf(me);  // `Ach_6`  `Give a Dark Pact`
                case "UnitReanimated":  return tally.ReanimatedOf(me);    // `Ach_14` `Reanimate Remnant`
                case "UnitSwarmCount":  return tally.SwarmMergesOf(me);   // `Ach_10` `Trigger Swarm`

                // ---- 对局（`GamesPlayed`，30 条）----
                case "GamesPlayed":   return GamesPlayedDelta(f, mode, faction, won);

                // ---- 战役全通（`CompleteCampaign`，`Ach_16`）**不在本方法里算** ----
                // 它是**对局外**动作：唯一写点 = `Shell/CampaignData.Claim` →
                // `NotifyCampaignCompletionIfAllClaimed`（`checkAlreadyCompleted=1` ⇒ `SetAtLeast(…,1)`）。
                // 这里显式回 0（⛔ 别让它落进 `default` 里、看起来像「没接」）。
                case "CompleteCampaign": return 0;

                // 其余 12 类（升级卡 / 登录 / 开包 / 战役 / 轮抽战绩 / 再造 / 暴群 / 授予…）
                // **不在本方法里算** —— 它们各有自己的写点（见 `ApplyAchievementUpgrade` /
                // `DailyData.RecordLogin` / 判据 §B-3 #7~#15）。
                default: return 0;
            }
        }

        /// <summary>伤害类的过滤位 → <see cref="DamageKind"/>（判据 = 成就定义 SO 的 `data`，逐条现读）。
        /// 认不出 ⇒ `Unknown`（= 不计）。</summary>
        static DamageKind DamageKindOf(Filters f)
        {
            if (f.onlyDamageByShuriken == 1) return DamageKind.Shuriken;         // `Ach_7`
            if (f.onlyDamageByMarkerlight == 1) return DamageKind.Markerlight;   // `Ach_53`
            if (f.anyDamageType == 0 && f.damageType == 11) return DamageKind.Stomp;   // `Ach_86`（`DamageType.Stomp`）
            if (f.anyAttackType == 0)
            {
                // `AttackTypes`：1 Melee / 2 Ranged / 3 Spell（`Ach_2/3/4`）
                if (f.attackType == 1) return DamageKind.Melee;
                if (f.attackType == 2) return DamageKind.Ranged;
                if (f.attackType == 3) return DamageKind.Spell;
            }
            return DamageKind.Unknown;
        }

        /// <summary>出牌类的过滤位 → <see cref="CardPlayedTag"/> 槽位。认不出 ⇒ `-1`（= 不计）。
        /// （五条各一格闸，判据见 `AchievementTally.CardPlayedTag` 每个常量的 doc。🔴 **2026-11-01 `B115_W9`（`UI-08`）**：原版 `CardPlayedCount__OnCardPlayed.c` 的六道闸是**合取** —— ① `anyCardType=0` 才比卡型（比的是 **`attackingType`**，`.c:24-29`）· ② `anyTrait=0` 才比 `withTrait`（`.c:30-39`）· ③ `anyKeyword=0` 才比关键词 · ④ 费用 · ⑤ `onlyCountCompanions` · ⑥ `anySpellType=0` 才比法术类型。⇒ **`anyTrait=1` 时 trait 闸整支跳过**，剩下几道全开的那条（现读只有 `Ach_97`）就是「**每张打出的卡都算**」；`Ach_89` 的卡型闸比的是 `attackingType == 20`（`CardTypeOptions.Tactic`），⛔ 不是「`anyCardType==0` 就等于计谋」。</summary>
        static int CardPlayedTagOf(Filters f)
        {
            if (f == null) return -1;
            if (f.onlyCountCompanions == 1) return CardPlayedTag.Companion;      // `Ach_54`
            if (f.anyTrait == 0 && TraitListed(f, 5)) return CardPlayedTag.Ephemeral;   // `Ach_12`（`DefinedTrait.ephemeral`）
            if (f.anyKeyword == 0 && f.keyword == 35) return CardPlayedTag.Beast;       // `Ach_87`（`Keyword.Beast`）
            if (f.anySpellType == 0 && f.spellType == 260)
                return f.anyCardType == 0 ? (f.attackingType == CardDef.CardTypeTactic ? CardPlayedTag.ElixirTactic : -1) : CardPlayedTag.Elixir;   // `Ach_89`
            if (f.anyTrait == 0 && TraitListed(f, 610)) return CardPlayedTag.Pack;   // `Ach_97`（`DefinedTrait.pack`）
            return f.anyTrait == 1 ? CardPlayedTag.AnyCard : -1;                 // `Ach_97` 的真口径
        }

        static bool TraitListed(Filters f, int trait)
        {
            if (f.withTrait == null) return false;
            for (int i = 0; i < f.withTrait.Length; i++) if (f.withTrait[i] == trait) return true;
            return false;
        }

        /// <summary>我方模式 → 原版那两种**事件类型**（`GamesPlayed` 只认它）。
        /// <para>🔴 **`Classic` = 排位（`IRankedEvent`）· `ClosedDeck` = 轮抽（`IDraftEvent`）** ——
        /// 主对话 2026-10-25 裁断（判据 §F2），⛔ 别再夹「对手是不是真人」那条。
        /// 其余模式（`OfflinePractice` / `Skirmish` / `Campaign`…）**两种都不算**。</para></summary>
        static string ModeClassOf(GameMode mode)
        {
            if (mode == GameMode.Classic) return "ranked";
            if (mode == GameMode.ClosedDeck) return "draft";
            return null;
        }

        /// <summary>那一条 `GamesPlayed` 要的是哪一种模式（判据 = `gameModes[0]._typeNameAndAssembly`，
        /// 原版 `GamesPlayed__OnTrigger.c` 拿它做 `Type.IsAssignableFrom`）。认不出 ⇒ `null`。</summary>
        static string ModeClassWanted(Filters f)
        {
            if (f == null) return null;
            if (f.gameModes != null && f.gameModes.Length > 0)
            {
                string n = f.gameModes[0] != null ? (f.gameModes[0]._typeNameAndAssembly ?? "") : "";
                if (n.IndexOf("IRankedEvent", StringComparison.Ordinal) >= 0) return "ranked";
                if (n.IndexOf("IDraftEvent", StringComparison.Ordinal) >= 0) return "draft";
            }
            if (f.anyGameMode == 1) return null;           // 不筛模式（现读 0 条）
            if (f.onlyRanked == 1) return "ranked";        // 退路：`onlyRanked`
            return null;
        }

        /// <summary>`GamesPlayed` 那一条在这一局的增量（0 或 1）。</summary>
        static int GamesPlayedDelta(Filters f, GameMode mode, string faction, bool won)
        {
            string want = ModeClassWanted(f);
            if (want == null || want != ModeClassOf(mode)) return 0;
            if (f.onlyAccountWins == 1 && !won) return 0;
            if (f.anyArmy == 0 && !ArmyIcons.IsNeutral(f.army))
            {
                string wantFaction = TargetCriteriaEval.FactionOfArmy(f.army);
                if (wantFaction == null) return 0;                       // 认不出阵营 id ⇒ 不写（⛔ 不猜）
                if (faction == null) return 0;                           // 不知道我方阵营 ⇒ 不写
                if (!string.Equals(wantFaction, faction, StringComparison.OrdinalIgnoreCase)) return 0;
            }
            return 1;
        }

        /// <summary>
        /// **升级卡**（`Ach_23` / `25-36` / `55,56,59,60,68,69,74,75,82,83,92,93,99,100` —— 27 条）。
        /// 唯一调用点 = `Shell/CardDetailPopup.DoUpgrade` 的**成功点**（`CardProgress.SetLevel` 之后）。
        /// <para>过滤位：`anyTier == 1` ⇒ 任意档（`Ach_23`）；否则原版 `tier` 是 **0 基**
        /// （`CardTier.cs`：Tier1=0 … Tier4=3；`cards_engine` 的 `army` 表同一个 id 域）⇒
        /// **`tier + 1 == levelAfter`**（我们 `CardProgress.Level` 是 **1 基**）。
        /// 阵营同理比 `Filters.army`（映射唯一一处 = `TargetCriteriaEval.FactionOfArmy`）。</para>
        /// <para>⚠️ **已知偏离（判据 §F7）**：原版 `checkAlreadyUpgraded=1` 的口径是「**同一张卡只算第一次**」，
        /// 我们的 `Level` **单调** ⇒ 每次成功 +1（降级再升会重复）。如实记着，未修。</para>
        /// </summary>
        /// <param name="faction">升级的那张卡的 `CardDef.Faction`（空/null ⇒ 只记「不过滤阵营」的那几条）。</param>
        /// <param name="levelAfter">升级之后的等级（`CardProgress.Level`，**1 基**）。</param>
        /// <returns>这一跳写了几条成就（给自检用）。</returns>
        public static int ApplyAchievementUpgrade(string faction, int levelAfter)
        {
            int wrote = 0;
            var all = Achievements;
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i];
                if (!string.Equals(a.Class, "UpgradeCard", StringComparison.Ordinal)) continue;
                var f = FiltersOf(a);
                if (f == null) continue;
                if (f.anyTier != 1 && f.tier + 1 != levelAfter) continue;
                if (f.anyArmy == 1 || ArmyIcons.IsNeutral(f.army))
                {
                    if (GainAchievementOutsideMatch(a.Id, 1)) wrote++;
                    continue;
                }
                string want = TargetCriteriaEval.FactionOfArmy(f.army);
                if (want == null || faction == null) continue;
                if (!string.Equals(want, faction, StringComparison.OrdinalIgnoreCase)) continue;
                if (GainAchievementOutsideMatch(a.Id, 1)) wrote++;
            }
            return wrote;
        }

        /// <summary>给自检用的：清单是不是真的读进来了（没读进来时会**出声一次**，不静默）。</summary>
        public static bool Loaded { get { EnsureLoad(); return _loaded; } }
        static void EnsureLoad()
        {
            if (_loaded || _failed) return;
            _avatars = new List<Item>();
            _titles = new List<Item>();
            _ach = new List<Achievement>();
            var ta = Resources.Load<TextAsset>(ResourcePath);
            if (ta == null)
            {
                _failed = true;
                // 🔴 **不许静默失败**：缺了它，Title/Avatar/Trophies 三页会变成空列表，而空列表**看着像「没数据」**
                Debug.LogError("[Profile] 读不到 `Resources/" + ResourcePath + ".json` ⇒ "
                             + "称号/头像/成就三页会是**空列表**。生成器：`工具/gen_profile_cosmetics.py`");
                return;
            }
            FileDto d = null;
            try { d = JsonUtility.FromJson<FileDto>(ta.text); }
            catch (Exception e) { Debug.LogError("[Profile] `" + ResourcePath + "` 解析失败：" + e.Message); }
            if (d == null) { _failed = true; return; }
            Fill(d.avatars, _avatars, "Avatars/", true);
            Fill(d.titles, _titles, "Titles/", false);
            // 🆕 2026-10-18（W18）：**汇总出声一次**（不逐条刷屏）。⛔ 不静默 ——
            //    玩家看到的英文条目必须有出处可查（是「官方表没有」而不是「我们没接」）。
            if (_nameFallback > 0)
                Debug.LogWarning("[Profile] 头像名：**官方中文名缺 " + _nameFallback + " 条**（共 "
                               + _avatars.Count + " 条）⇒ 这些**保留英文原文**（⛔ 我们不自译）。前 "
                               + _nameFallbackSample.Count + " 条："
                               + string.Join(" / ", _nameFallbackSample.ToArray())
                               + "。搜过：`Avatars/<nameTextReference>` → `Avatars/<显示名>` → `Avatars/<图名>`"
                               + "（表 = `Resources/official_names.json`，由生成器 `工具/_loc_official/gen_official_names.py` 产出）");
            if (d.achievements != null)
                for (int i = 0; i < d.achievements.Length; i++)
                {
                    var a = d.achievements[i];
                    // 🔴 2026-10-14（`A1803`）：名与描述都先取官方词条（键拼法见文件头），取不到回资产里的真字符串。
                    //   官方 **名** = `Achievements/Title/<Ach_N>` · **描述/挑战** = `Achievements/<Ach_N>`（现读各命中 95/102）。
                    //   🆕 **2026-12-26（会话440 · D4-LOC-001..005）照原版 `Achievement.LocalizedText`**：
                    //      `string.Format(GetTranslation("Achievements/<id>"), NextMilestone.targetValue)`。
                    //      旧码把带 `{0}` 的官方译文（Ach_17/18/20）整条丢掉、退回资产里的原始 challenge id
                    //      （`Log in counter` 等英文），是复刻回退错、不是官方漏译（取证 `取证/会话439/D4/` §四）。
                    //      ⇒ `Challenge` 存**官方原文模板**（可含 `{0}`），上屏前由 `AchievementDescriptionOf`
                    //        用下一档阈值填；无占位符的原样返回；官方缺键才回资产原串。⛔ 不许把 `{0}` 原样印上屏。
                    string desc = Loc.BulkOr("Achievements/" + a.id, a.c);
                    // 🆕 2026-10-25（`X2`）：`Class` / `FiltersJson` / `TutorialOk` / `DuelOk` 是这一批新加的
                    //   四格（判据 §B-0）—— 没有它们，27 条升级 / 30 条对局 / 17 条触发在运行时**分不开**。
                    _ach.Add(new Achievement { Id = a.id,
                                               Name = Loc.BulkOr("Achievements/Title/" + a.id, a.n),
                                               Challenge = desc, ChallengeId = a.c, Type = a.t,
                                               Thresholds = a.v, Quantities = a.q,
                                               Class = a.k, FiltersJson = a.f,
                                               TutorialOk = a.tut != 0, DuelOk = a.duel != 0 });
                }
            _loaded = true;
        }

        /// <summary>把 DTO 灌成清单。`prefix` = 官方词条键的前缀；`keyFromName` = true 时是**头像那一族**
        /// （键 = `nameTextReference` 原文，见下面 🆕 那段），false 时是**称号那一族**（键 = 32 位 GUID，与 `id` 同源）。
        ///
        /// <para>🆕 **2026-10-18（W18）头像的键改按【原文】取**：原版是
        /// `GetTranslation("Avatars/" + nameTextReference)`；老一批 SO 的原文不带 `Avatar_<阵营>_`
        /// （`Aggressor Sergeant`）、新一批**带**（`Avatar_UM_Attack Bike`）。
        /// 以前我们拿「剥掉前缀的显示名」当键 ⇒ 新一批 **235 条全部落空**（界面上就是中英混排）。
        /// 现在三级兜底：**`r`（原文）→ `n`（显示名）→ `art`（图名）**，每级都先 `Loc.HasBulk` 探一下
        /// （⛔ 不用「先 BulkOr 再看返回值」—— 那会给每条缺键都打一条 warning，235 条刷屏）。
        /// 三级都没有 ⇒ **保留英文原文**（⛔ 不自己译），并在 `EnsureLoad` 末尾**汇总出声一次**。</para></summary>
        static void Fill(CosmeticDto[] src, List<Item> dst, string prefix, bool keyFromName)
        {
            if (src == null) return;
            for (int i = 0; i < src.Length; i++)
            {
                string key, name;
                if (keyFromName)
                {
                    key = prefix + (string.IsNullOrEmpty(src[i].r) ? src[i].n : src[i].r);
                    if (!Loc.HasBulk(key))
                    {
                        string k2 = prefix + src[i].n;
                        string k3 = string.IsNullOrEmpty(src[i].art) ? null : prefix + src[i].art;
                        if (Loc.HasBulk(k2)) key = k2;
                        else if (k3 != null && Loc.HasBulk(k3)) key = k3;
                    }
                    bool hasZh = Loc.HasBulk(key);
                    if (!hasZh)
                    {
                        // 官方表三级都没命中 ⇒ 保留英文原文（⛔ 不自己译）；这里只记账，汇总在 `EnsureLoad` 末尾出声一次
                        _nameFallback++;
                        if (_nameFallbackSample.Count < 10) _nameFallbackSample.Add(src[i].n);
                    }
                    name = hasZh ? Loc.BulkOr(key, src[i].n) : src[i].n;
                }
                else
                {
                    key = prefix + src[i].id;
                    name = Loc.BulkOr(key, src[i].n);
                }
                dst.Add(new Item { Id = src[i].id, Name = name, Army = src[i].a,
                                   Art = src[i].art, NameRef = src[i].r,
                                   Rarity = src[i].rar, Expansion = src[i].exp, InInventory = src[i].inv,
                                   Show = src[i].show, Ord = src[i].ord });
            }
        }

        /// <summary>按阵营筛（`0` = 全阵营通用，**任何阵营都算它**；`army &lt;= 0` = 不筛）。</summary>
        public static List<Item> OfArmy(List<Item> src, int army)
        {
            if (army <= 0) return src;
            var r = new List<Item>();
            for (int i = 0; i < src.Count; i++)
                if (src[i].Army == army || ArmyIcons.IsNeutral(src[i].Army)) r.Add(src[i]);
            return r;
        }

        // ============================================================ 本地存档（唯一一份）
        //
        // 🔴 **这一层是【我们自建】的等价物，不是原版行为**。原版这五样全在服务器（PlayFab）：
        //    玩家名 · 已装备头像 · 已装备头衔 · 头像边框 · 成就进度/积分
        //    （`PlayerDataManager.set_PlayerTitle` · `PlayerAvatarDataManager` 存档 ·
        //     `AchievementsManager.achievementsSave` + `UploadPooledProgress`）。
        //    关服 ⇒ 本地没有来源 ⇒ 这里只做到「**关掉游戏再打开还在**」（跨设备同步做不到）。
        //
        // · 路径照既有先例（`Battle/ReplayStore` = `SaveRoot.Path/WarpforgeReplays/` ·
        //   `Shell/DailyData` = `SaveRoot.Path/WarpforgeDaily/daily.json`）：
        //   **`SaveRoot.Path/WarpforgeProfile/profile.json`**（🆕 2026-11-03 B128：根 = `C:\warpforgesave`）。
        // · 形状 = 一个 JSON（`JsonUtility`），字段见 <see cref="SaveDto"/>。
        // · 🆕 **2026-10-25（执行代理 `R10` · 切换单 C8）：这份档已经进中央存档的双写期**。
        //   中央 key = `SaveKeys.CosmeticData`（**整份** payload，7 个字段一个不少），旧档 = 本文件那份
        //   `profile.json`（**同一份 payload、不带 `_v` 信封**，旧客户端照旧读得懂）。
        //   写：`SaveCenter.SaveThroughLegacy` · 读：`SaveCenter.ReadThroughLegacy`（先中央后旧档）。
        //   🔴 **6 个字段各归谁**（原版出处 → 我们的落点）：
        //     ┌ `playerName`      → 原版在 **PlayFab 玩家档案**（`PlayerDataManager.SetPlayfabDisplayName`
        //     │                     → `UpdateUserTitleDisplayName`），**不是** `PlayerDataKey` 里的任何一个
        //     │                     ⇒ 我们放 `CosmeticData`（本地没有「玩家档案」这一层）。
        //     │                     ⚠️ **不是 `NameChanges`** —— 那个 key 装的是改名历史
        //     │                     （`NameChangeRecord { originalName, changes[] }`）。
        //     ├ `avatarIndex` / `titleIndex` / `avatarBorderOn`
        //     │                   → 原版 `CosmeticData`（key 13）✅ 同一个 key。
        //     └ `achIds` / `achValues`
        //                         → 原版 `AchievementsData`（key 10），形状 = `Dictionary<string, AchievementPersistence>`
        //                           ⇒ `LegacySaveReader.BuildAchievementsPayload` 从同一份 `_achProgress` 投影。
        //                           ⚠️ **读口仍走 `CosmeticData`/`profile.json`**（见 `SaveNow` 那段注释：
        //                           旧客户端回滚时不至于读到过期的投影）。
        // · 🔴 **批处理（`-batchmode`）默认不读也不写真存档**：自检会把 `TitleIndex` 写成 7 / 9999、
        //   把 `AvatarIndex` 拨来拨去（`SetAvatarIndexForTest` 那一族）—— 若照写，测试状态会污染玩家存档、
        //   下次跑又读到脏值（自检不幂等）。自检验落盘走 `SaveNowForTest()` / `ReloadSaveForTest()`。
        // · ⚠️ **迁移**：`ver` 只是记号；读到不认识的版本 ⇒ 缺的字段保持默认值（`JsonUtility` 的语义），
        //   ⛔ 不做破坏性迁移（这份文件里没有不可重建的数据）。

        /// <summary>存档文件内容（`JsonUtility` 只认 public 字段）。</summary>
        [Serializable]
        public class SaveDto
        {
            /// <summary>格式版本（`1` = 2026-10-22 首版）。</summary>
            public int ver = 1;
            /// <summary>`PlayerName` 的**覆盖值**（空串 = 用默认占位名）。</summary>
            public string playerName = "";
            public int avatarIndex = -1;   // 会话445 D4-006：−1 = 新档未存过 ⇒ 解析为原版默认「仲裁者」；旧档 JSON 里的 0（含旧默认侵略者士官）原样保留
            /// <summary>−1 = 没选（与 `TitleIndex` 同义）。</summary>
            public int titleIndex = -1;
            public bool avatarBorderOn = true; public int equippedBorderIndex = 0;   // 🆕 2026-10-28（B90-N1 · FP-PROFILE-02）：已装备边框下标（`borders[]`；0 = `Default`，越界由读口按 0 处理）。⚠️ 与 `avatarBorderOn` 同一行是为了**零行数变化**（`SaveDto` 在文件中段，加行会让下游 ~45 处账落点整体下移）
            /// <summary>成就进度：与 <see cref="achValues"/> 同下标配对（`Ach_N`）。</summary>
            public string[] achIds = new string[0];
            public int[] achValues = new int[0]; public int[] achHighest = new int[0];   // 🆕 2026-11-04（B142_E66 · 账 `个人资料_成就_排行#L37`）：原版 `AchievementPersistence` 的第二格 `highestValue`（判据 `AchievementsManager__GetHighestValue.c` = `Math.Max(current, highest, 0)`），与 `achIds` 同下标、与 `achValues` 等长。⚠️ 与 `achValues` **同一行**是为了**零行数变化**（`SaveDto` 在文件中段，加行会让下游几十处账落点整体下移）。旧档没有这个键 ⇒ `LoadFromDisk` 按 `achValues` 初始化（⛔ 不清零）
        }

        public const string SaveDirName = "WarpforgeProfile";
        public const string SaveFileName = "profile.json";

        /// <summary>🆕 **自检专用**：把存档路径改到临时文件（`null` = 正常路径）。
        /// 🔴 为什么要有它：自检会改 `AvatarIndex`/`TitleIndex` 再验「落盘后读回还是那一个」——
        /// 若直接写 `persistentDataPath`，**测试状态会污染玩家真存档**，下次启动就带着脏值。
        /// 用完必须置回 `null` 并删掉临时文件（自检那边负责）。</summary>
        public static string SavePathOverrideForTest;

        /// <summary>存档完整路径（`SaveRoot.Path/WarpforgeProfile/profile.json`，🆕 2026-11-03 B128：根 = `C:\warpforgesave`；
        /// 自检可用 <see cref="SavePathOverrideForTest"/> 改道）。</summary>
        public static string SavePath
        {
            get
            {
                if (!string.IsNullOrEmpty(SavePathOverrideForTest)) return SavePathOverrideForTest;
                var dir = SaveSandbox.Dir(SaveDirName); return dir == null ? null : System.IO.Path.Combine(dir, SaveFileName);   // 🆕 2026-11-04（`B140_V4b`）批处理 ⇒ 沙箱（`Core/SaveSandbox.cs`）；非批处理 ⇒ `SaveRoot.Path`，逐字节不变
            }
        }

        static SaveDto _save;
        static Dictionary<string, int> _achProgress; static Dictionary<string, int> _achHighest;   // 🆕 2026-11-04（B142_E66）：`highestValue` 那一格的内存表（键集 = `_achProgress`；**只涨不落**）。⚠️ 与 `_achProgress` **同一行**是为了**零行数变化**（加行会让下游十几条账落点整体下移）
        static bool _saveTried;

        /// <summary>头像边框显隐（`Avatar Tab/Toggle borde`）。**读写都落盘**（原版在 `PlayerAvatarDataManager`）。</summary>
        public static bool AvatarBorderOn
        {
            get { EnsureSave(); return _save.avatarBorderOn; }
            set { EnsureSave(); _save.avatarBorderOn = value; SaveIfAuto(); }
        }

        /// <summary>第一次用存档时读盘（批处理下跳过 —— 见本节头）。</summary>
        static void EnsureSave()
        {
            if (_saveTried) return;
            _saveTried = true;
            _save = new SaveDto();
            _achProgress = new Dictionary<string, int>(); _achHighest = new Dictionary<string, int>();
            if (Application.isBatchMode) return;      // 自检不碰真存档
            LoadFromDisk(); ResolveNewSaveAvatarDefaultOnce(); EnsureLocalDefaultTitleOnce();   // 会话445 D4-006 用户拍板：新档默认照原版「仲裁者＋招募」；旧档已有合法下标原样保留（不覆盖既有选择）026-10-27 裁定。⚠️ 只在**非批处理**装载期跑一次（自检那一路在同一行前面 return ⇒「没选」这个状态对断言仍可达）
            // 🆕 **2026-10-25（执行代理 `X18`）**：`Ach_24` 的**唯一写点** —— 真实档案加载完之后
            //   把「卡池张数」记一次（幂等，见 `RecordCardPoolCollectedOnce`）。
            //   ⚠️ **只在这一支（非批处理）调**：自检不碰真存档、也不该被这个「全解锁口径」污染
            //   （要自检它请显式调 `RecordCardPoolCollectedOnce()`，见 `RuleEngineTest_EngineX18`）。
            RecordCardPoolCollectedOnce();
        }

        static void LoadFromDisk()
        {
            try
            {
                // 🆕 2026-10-25（执行代理 `R10` · 切换单 C8）：**先中央档、再旧档**（同 `DailyData` 那一族的双写期读法）。
                //   · 落盘开着（真 Play）⇒ `CosmeticData` 在就用它，不在/读不出来才退回 `profile.json`；
                //   · 落盘关着（批处理 / 自检）⇒ `ReadThroughLegacy` **根本不看中央档**，只读 `SavePath`
                //     —— 与切换前逐字节同（自检注入的是 `SavePathOverrideForTest`，它算「旧档路径」这一侧）。
                // ⚠️ 为什么不直接调 `ReadThroughLegacy`：两边都没有时它会走 `SafeRead` 打一条「读不到」的
                //    warning，而「第一次跑、什么都还没有」是**正常状态** ⇒ 这里先探一下存在性，别刷假警告。
                bool hasLegacy = System.IO.File.Exists(SavePath);
                bool hasCentral = SaveCenter.StoreOn && SaveCenter.Exists(SaveKeys.CosmeticData);
                if (!hasLegacy && !hasCentral) return;                 // 第一次跑

                string text = SaveCenter.ReadThroughLegacy(SaveKeys.CosmeticData, SavePath);
                if (text == null)
                {
                    // 两边都在、但都读不出来（坏档 / 未来版本）—— `SaveCenter` 已经逐条出过声了，这里再点一次名
                    Debug.LogWarning("[Profile] 存档读不出来（中央档 `" + SaveKeys.CosmeticData + "` 与旧档 `"
                                   + SavePath + "` 都不行）⇒ 用默认值。⛔ 别当成「没存过」：查上面 `[SaveCenter]` 的日志");
                    return;
                }
                var d = JsonUtility.FromJson<SaveDto>(text);
                if (d == null) return;
                _save = d; EquippedBorderIndex = d.equippedBorderIndex;   // 🆕 2026-10-28（B90-N1 · FP-PROFILE-02）：旧档没有这个键 ⇒ `JsonUtility` 给 0 = `Default`（= 原版「没拿到过边框」那一档），⛔ 不清档
                _nameOverride = string.IsNullOrEmpty(d.playerName) ? null : d.playerName;
                _avatarIndex = d.avatarIndex;
                _titleIndex = d.titleIndex;
                if (d.achIds != null && d.achValues != null)
                    for (int i = 0; i < d.achIds.Length && i < d.achValues.Length; i++)
                        if (!string.IsNullOrEmpty(d.achIds[i])) { _achProgress[d.achIds[i]] = d.achValues[i]; _achHighest[d.achIds[i]] = (d.achHighest != null && i < d.achHighest.Length) ? d.achHighest[i] : d.achValues[i]; }   // 🆕 2026-11-04（B142_E66）：旧档没有 `achHighest`（或数组短了）⇒ **用 currentValue 初始化**（⛔ 不清零，那会把历史最高丢掉）
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Profile] 读存档失败（" + SavePath + "）：" + e.Message + " ⇒ 用默认值");
            }
        }

        /// <summary>写盘（正式入口；内部会先做「越界值不落盘」的净化）。批处理下由 <see cref="SaveIfAuto"/> 挡掉。
        /// <para>🆕 **2026-10-25（执行代理 `R10` · 切换单 C8）**：改走 `SaveCenter.SaveThroughLegacy` ——
        /// 真 Play 里「中央档 `CosmeticData` + 旧档 `profile.json`」各写一份（两边是**同一份 payload**），
        /// 批处理 / 自检（`SaveCenter.StoreOn == false`）只写旧档、**一个字节都不碰玩家中央档**。
        /// 🔴 **payload 必须是 `SaveDto` 的整份**（7 个字段）：双写是「1 个 key ↔ 1 份旧档」，
        /// 少写一个字段 = 用少字段覆盖多字段 = 抹掉玩家名/成就（E3/R4 点名的地雷）。</para></summary>
        public static void SaveNow()
        {
            EnsureSave();
            // 净化：自检会把 TitleIndex 写成 9999 之类 —— 那种值**不写进玩家存档**
            if (_titles != null && _titles.Count > 0)
            {
                if (_titleIndex < -1 || _titleIndex >= _titles.Count) _save.titleIndex = -1;
                else _save.titleIndex = _titleIndex;
                if (_avatarIndex < 0 || _avatarIndex >= _avatars.Count) { int nd = ResolveNewSaveAvatarIndex(-1); _save.avatarIndex = nd; }
                else _save.avatarIndex = _avatarIndex;
            }
            _save.playerName = _nameOverride ?? ""; _save.equippedBorderIndex = EquippedBorderIndex;   // 🆕 2026-10-28（B90-N1 · FP-PROFILE-02）：边框下标随整份 payload 一起写（双写中央档 + `profile.json`）
            var ids = new List<string>(); var vals = new List<int>(); var hivals = new List<int>();
            foreach (var kv in _achProgress) { ids.Add(kv.Key); vals.Add(kv.Value); int hv; hivals.Add(_achHighest != null && _achHighest.TryGetValue(kv.Key, out hv) ? Mathf.Max(hv, kv.Value) : kv.Value); }
            _save.achIds = ids.ToArray(); _save.achValues = vals.ToArray(); _save.achHighest = hivals.ToArray();

            string json;
            try { json = JsonUtility.ToJson(_save, true); }
            catch (Exception e)
            {
                Debug.LogError("[Profile] 存档序列化失败：" + e.Message + " ⇒ **没写盘**（红线：不许静默失败）");
                return;
            }

            // 🔴 **写盘前的最后一道闸**（2026-10-25 · `R10`）：payload 必须含 `profile.json` 该有的**每一个**顶层键。
            //   为什么要它：双写是「同一份 payload 写两份」，**少一个字段 = 用少字段覆盖多字段** ——
            //   就是 E3/R4 点名的那颗地雷（当年中央档只有 2 个字段、旧档有 6 个）。有了这道闸，
            //   以后谁改 `SaveDto`（改名 / 删字段）会**当场拒绝写盘并出声**，而不是静默抹掉玩家数据。
            string missing = LegacySaveReader.MissingProfileFields(json);
            if (missing != null)
            {
                Debug.LogError("[Profile] 存档 payload **字段不全**（缺 " + missing + "）⇒ **不写盘**。"
                             + "`Shell/ProfileData.cs` 的 `SaveDto` 与 `LegacySaveReader.ProfileFields` 必须一一对应；"
                             + "这份档（含 `profile.json`）原地不动，玩家数据没被动过（红线：不许静默失败）");
                return;
            }

            string werr;
            if (!SaveCenter.SaveThroughLegacy(SaveKeys.CosmeticData, SavePath, json, out werr))
            {
                // 不许静默：写不进去要说出来（原版这一步是上传服务器）
                Debug.LogError("[Profile] 存档写盘失败（" + SavePath + "）：" + werr
                             + " ⇒ 这一份状态**只在内存里**，重启会丢（红线：不许静默失败）");
                return;
            }

            // ---- 成就进度的中央投影（原版 `AchievementsData`，key 10）------------------------------
            // 🔴 **只在落盘开着时写**：关着时 `SaveThroughLegacy` 那支只写旧档（自检常态），
            //    再调 `SetRaw` 只会换来一条「落盘关着」的噪声（而且自检本来就不该有中央档）。
            // ⚠️ 这份是**投影**（只写、暂时没人读）：读口仍然走 `CosmeticData`/`profile.json` 那份
            //    —— 那样「用户回滚旧客户端玩过一轮」时读到的还是最新的（旧档里有 achIds/achValues）。
            if (SaveCenter.StoreOn)
            {
                string ap = LegacySaveReader.BuildAchievementsPayload(ids.ToArray(), vals.ToArray(), hivals.ToArray());   // ✅ 2026-11-05（B143-W6 · 账 B142-ACHDATA-PROJ）：第三参 = 历史最高（`hivals` 上面 :1102-1104 已算好，与 `_save.achHighest` 同源）⇒ 投影的 `highestValue` 不再等于 current
                if (!SaveCenter.SetRaw(SaveKeys.AchievementsData, ap))
                    Debug.LogError("[Profile] 成就投影写盘失败（`" + SaveKeys.AchievementsData + "`）："
                                 + SaveCenter.LastWriteError + " ⇒ 中央档里成就进度是旧的"
                                 + "（`profile.json` 那一份仍是新的，玩家进度没丢）");
            }
        }

        static void SaveIfAuto() { if (!Application.isBatchMode) SaveNow(); }

        /// <summary>🆕 自检专用：强制写盘（批处理下也能验落盘）。</summary>
        public static void SaveNowForTest() { EnsureSave(); SaveNow(); }

        /// <summary>🆕 自检专用：强制从盘上重读（批处理下也能验「落盘后读回还是那一个」）。
        /// ⚠️ 只改「已装备」三样与成就进度；**不**重读清单（清单是只读资产）。</summary>
        public static void ReloadSaveForTest()
        {
            EnsureSave();
            _achProgress = new Dictionary<string, int>(); _achHighest = new Dictionary<string, int>();
            LoadFromDisk();
        }

        // ---- 成就进度（原版 `Achievement.CurrentValue` / `CurrentPoints`，服务器；这里 = 本机存档）----

        /// <summary>一条成就的当前进度值（没记录 ⇒ 0）。</summary>
        public static int AchievementValue(string id)
        {
            EnsureSave();
            int v;
            return !string.IsNullOrEmpty(id) && _achProgress.TryGetValue(id, out v) ? v : 0;
        }

        /// <summary>写一条成就的进度值（负数按 0 收）。原版这条走 `AchievementsManager` + 批量上传。
        /// <para>🆕 会话450：本口也能把 current 从 before 抬到 after（直接设值）。与累加口/AtLeast 口一致：
        /// **真实增长**（after &gt; before）时调 <see cref="AchievementMilestoneToast.OnValueChanged"/>（每跨一档一条，只弹这一次）；
        /// 同值 / 下调（before → 更小）不弹；highest 仍只涨不落（下调只改 current，不回退 highest）。</para></summary>
        public static void SetAchievementValue(string id, int value)
        {
            if (string.IsNullOrEmpty(id)) return;
            EnsureSave();
            int cur;
            if (!_achProgress.TryGetValue(id, out cur)) cur = 0;
            int before = Mathf.Max(0, cur), after = Mathf.Max(0, value);
            _achProgress[id] = after; RaiseAchievementHighest(id, after);
            if (after > before) AchievementMilestoneToast.OnValueChanged(id, before, after);   // 只在真实增长时弹；每跨一档一条；Raise 不弹
            SaveIfAuto();
        }

        /// <summary>🆕 **2026-10-24（E13）**：**累加**一条成就的进度（战果写点用）。
        /// <para>🆕 为什么要它：原版成就是**跨对局累计**的（`Achievement.CurrentValue` 由 challenge 一路加上去，
        /// 判据 = `Achievement__OnChallengeUpdate` + `AchievementsManager__UpdateSave`；
        /// 阈值表见资产真数）⇒ 每打完一局应当 `+= 本局战果`，⛔ 不是每局 `= 本局战果`（那会**把历史清掉**）。</para>
        /// <para>`delta &lt;= 0` ⇒ 不写（也不落盘）——「这一局这项是 0」不该产生一次写盘。
        /// ⚠️ 这里**不做封顶**（原版也不封）：超过最高阈值之后只剩 `TargetTier == 总档数` 这一档，
        /// 界面按「已达档数 + 1、封顶总档数」展示（<see cref="AchievementTierOf"/>）。</para></summary>
        public static void AddAchievementValue(string id, int delta)
        {
            if (string.IsNullOrEmpty(id) || delta <= 0) return;
            EnsureSave();
            int cur;
            if (!_achProgress.TryGetValue(id, out cur)) cur = 0;
            _achProgress[id] = Mathf.Max(0, cur) + delta; RaiseAchievementHighest(id, _achProgress[id]); AchievementMilestoneToast.OnValueChanged(id, Mathf.Max(0, cur), _achProgress[id]);   // 原版 `Achievement.OnReachMilestone`（账 `个人资料_成就_排行:29`；实现在 `Shell/AchievementMilestoneToast.cs`）
            SaveIfAuto();
        }

        /// <summary>一条成就**当前在第几档**（1 起；已达满档则 = 总档数）。照原版 `Achievement.TargetTier`：
        /// 档 n 的判定是「进度 ≥ 第 n 档阈值」，展示用 `{已达档数 + 1}`，封顶总档数。</summary>
        public static int AchievementTierOf(Achievement a)
        {
            int total = a != null && a.Thresholds != null ? a.Thresholds.Length : 0;
            if (total <= 0) return 1;
            // 会话440：原版 `TargetTier = IndexOf(NextMilestone)+1`，而 NextMilestone 用 **HighestValue** 找
            // （`Achievement.NextMilestone/TargetTier`）；旧码用 Current 数已达档数，最高≠当前时会偏。
            return Mathf.Clamp(AchievementNextMilestoneIndex(a) + 1, 1, total);
        }

        /// <summary>🆕 会话440：原版 `Achievement.NextMilestone` 在 `Thresholds` 里的下标 ——
        /// **第一个 `targetValue > HighestValue` 的档**；全达则取最后一档；无阈值 ⇒ `-1`。
        /// <para>判据：`Achievement.cs:38-52`（`FirstOrDefault(x =&gt; x.targetValue &gt; HighestValue) ?? Last(rewards)`），
        /// `HighestValue = Math.Max(value, highestValue)` = 本类 <see cref="AchievementHighestValue"/>。</para></summary>
        public static int AchievementNextMilestoneIndex(Achievement a)
        {
            if (a == null || a.Thresholds == null || a.Thresholds.Length == 0) return -1;
            int h = AchievementHighestValue(a.Id);
            for (int i = 0; i < a.Thresholds.Length; i++) if (a.Thresholds[i] > h) return i;
            return a.Thresholds.Length - 1;
        }

        /// <summary>🆕 会话440：成就描述上屏文本 = 原版 `Achievement.LocalizedText` ——
        /// 官方模板（<see cref="Achievement.Challenge"/>，`Achievements/&lt;id&gt;`）里的 `{0}` 用
        /// **下一档阈值 `NextMilestone.targetValue`** 填；无占位符原样返回；官方缺键时 `Challenge` 是资产原串，原样返回。
        /// <para>现读官方表带 `{0}` 的只有三条：Ach_17 `连续登录{0}天`（首档 30）/ Ach_18 `连续登录{0}天`（首档 7）/
        /// Ach_20 `在选秀比赛中达到{0}胜利`（首档 3）。全达后取最后一档（365/180/12），与 `AchievementTierOf` 同一档。</para></summary>
        public static string AchievementDescriptionOf(Achievement a)
        {
            if (a == null) return "";
            string tpl = a.Challenge ?? "";
            if (tpl.IndexOf("{0}", System.StringComparison.Ordinal) < 0) return tpl;
            int idx = AchievementNextMilestoneIndex(a);
            int target = idx >= 0 && a.Thresholds != null ? a.Thresholds[idx] : 0;
            return tpl.Replace("{0}", target.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>那一档的目标阈值（`0` = 没有数据）。</summary>
        public static int AchievementTargetOf(Achievement a, int tier)
        {
            if (a == null || a.Thresholds == null || a.Thresholds.Length == 0) return 0;
            return a.Thresholds[Mathf.Clamp(tier - 1, 0, a.Thresholds.Length - 1)];
        }

        /// <summary>那一档的积分奖励（`Achievements/Points` 的那个数；`0` = 没有数据）。</summary>
        public static int AchievementRewardOf(Achievement a, int tier)
        {
            if (a == null || a.Quantities == null || a.Quantities.Length == 0) return 0;
            return a.Quantities[Mathf.Clamp(tier - 1, 0, a.Quantities.Length - 1)];
        }

        /// <summary>一条成就**已拿到的积分** = 所有「已达档」的 `quantity` 之和
        /// （原版 `Achievement.CurrentPoints`；本地按存档推）。</summary>
        public static int AchievementPointsOf(Achievement a)
        {
            if (a == null || a.Thresholds == null || a.Quantities == null) return 0;
            int v = AchievementValue(a.Id), sum = 0;
            for (int i = 0; i < a.Thresholds.Length && i < a.Quantities.Length; i++)
                if (v >= a.Thresholds[i]) sum += a.Quantities[i];
            return sum;
        }

        /// <summary>全量成就积分之和（`Trophies` 页右上那个计数器；不受分类筛选影响）。</summary>
        public static int AchievementPointsTotal()
        {
            var all = Achievements;
            int sum = 0;
            for (int i = 0; i < all.Count; i++) sum += AchievementPointsOf(all[i]);
            return sum;
        }

        /// <summary>当前这一档的进度比例（0..1）。上一档阈值 = 起点，本档阈值 = 终点。</summary>
        public static float AchievementProgress01(Achievement a, int tier)
        {
            if (a == null || a.Thresholds == null || a.Thresholds.Length == 0) return 0f;
            // 🆕 会话440（D4-ACH-003）：原版 `AchievementContainer.OnInitialize` 是
            // `slider.maxValue = NextMilestone.targetValue; slider.value = CurrentValue`（**0 → 本档总阈值**，
            // 可超 max 视觉封顶）。旧码按「上一档阈值→本档阈值」段内归一 ⇒ 未满档时填充偏短；改为 Current/target。
            int idx = AchievementNextMilestoneIndex(a);
            if (idx < 0) return 0f;
            int target = a.Thresholds[idx];
            if (target <= 0) return 1f;
            int v = AchievementValue(a.Id);
            return Mathf.Clamp01((float)v / target);
        }

        /// <summary>🔶 自己设计（非原版）：**装载期一次性**兜底 —— 从没选过称号（`_titleIndex &lt; 0`）时默认装**清单第 1 条**。
        /// <para>为什么必须自己定：原版那条「已装备称号」是**服务器下发**（`PlayerDataManager.get_PlayerTitle`），
        /// 本地拿不到；不兜底则玩家**没开过档案窗就进战斗**时 HUD 名牌是空的（假空态）。
        /// 判据 → `资料/普查产出_1024c/U2_账户窗多余按钮复查.md` §5·2 V1 · 调度台 2026-10-27 裁定。</para>
        /// <para>⚠️ **只在装载期跑一次**（`EnsureSave` 的非批处理支），⛔ 读口保持纯读 —— 否则「没选」这个状态**外部不可达**：
        /// 2026-10-27 第一版把兜底写在 `TitleIndex` 的 getter 里，就把 `BattleScene` 两条「没选 ⇒ 整块关」的断言吃红了。</para>
        /// <para>⚠️ 内存内兜底（⛔ 不走 setter ⇒ 不写盘）；与 `ProfileTab.EnsureLocalDefaultTitle()` 并存不冲突（那边会顺手落盘）。</para></summary>
        static void EnsureLocalDefaultTitleOnce()
        {
            if (_titleIndex >= 0) return;          // 已有装备（含旧默认 0）⇒ 一个字节都不动
            EnsureLoad();                          // 清单是懒加载的（`_titles` 可能还没读）
            int d = ResolveNewSaveTitleIndex(_titleIndex);
            if (d != _titleIndex) { _titleIndex = d; Debug.Log("[Profile] 新档默认头衔 = 原版 starterTitleId「" + (Titles != null && d >= 0 && d < Titles.Count ? Titles[d].Name : "?") + "」（下标 " + d + "）；旧档既有下标不覆盖"); }
        }

        // ============================================================ 头像边框（`borders` 键）
        //
        // 【判据链】原版 `Avatar Border*.json`（`素材/Warpforge原版/装饰品/定义数据/MonoBehaviour/`，现读 5 条）
        //   → `工具/gen_profile_cosmetics.py` 的 `load_borders()` → `Resources/profile_cosmetics.json` 的
        //   `borders[]`（字段 `id`/`n`/`art`/`g`/`aa`/`pe`）。
        // · 运行期消费者 = `AvatarTab`（大图那一层）与 `ProfileTab`（`Player Info` 那一层）——
        //   原来是写死常量 `AvatarTab.ArtBorder`；现在读「已装备的那一条」。
        // · 🔴 **「哪几条是我的」在原版是服务器背包**（`PlayerAvatarDataManager` / `FullCosmeticCollection`）；
        //   本工程按用户 **2026-09-17「卡池/锻造厂/卡牌/头像全解锁」** 的口径 ⇒ 5 条**全视为已拥有**
        //   （与 `Avatars`/`Titles` 同一条口径，⛔ 别为边框单开一套）。
        // · `pe` = 父活动 id（`ECReleaseScoring` 等）：活动态那一层（活动线 P1）没做 ⇒ 见 `FindActiveAvatarBorder`。

        /// <summary>一条头像边框。**字段名必须与 JSON 键逐字一致**（`JsonUtility` 按字段名映射）。</summary>
        [Serializable]
        public class BorderItem
        {
            /// <summary>`uniqueId`（32 位 hex）。</summary>
            public string id;
            /// <summary>显示名（资产名去掉 `Avatar Border ` 前缀）。</summary>
            public string n;
            /// <summary>图名（**含空格**，原版 Sprite 名）：`Player Profile Border` / `Player Profile Border Gold`。</summary>
            public string art;
            /// <summary>`imageReference` 的 AssetGUID（复查用，运行期不读）。</summary>
            public string g;
            /// <summary>`autoAssign`（1 = 拿到即自动装备；`Default` 那条 = 0）。</summary>
            public int aa;
            /// <summary>`parentEvent.targetId`（**空串 = 无父活动 = 恒可用**）。</summary>
            public string pe;
            public override string ToString() { return n; }
        }

        /// <summary>`borders` 键那一份（⛔ **不塞进 `FileDto`**：那个类在文件中部，加字段会让本文件下游账落点整体下移）。</summary>
        [Serializable]
        public class BorderFileDto { public BorderItem[] borders; }

        static List<BorderItem> _borders;

        /// <summary>全部 5 条边框定义（懒加载；与 `Avatars`/`Titles` 同一份 `profile_cosmetics.json`）。</summary>
        public static List<BorderItem> Borders { get { EnsureBorders(); return _borders; } }

        static void EnsureBorders()
        {
            if (_borders != null) return;
            _borders = new List<BorderItem>();
            var ta = Resources.Load<TextAsset>(ResourcePath);
            if (ta == null) return;      // `EnsureLoad` 那边已经为同一个文件出过声（⛔ 不重复刷屏）
            try
            {
                var d = JsonUtility.FromJson<BorderFileDto>(ta.text);
                if (d != null && d.borders != null)
                    for (int i = 0; i < d.borders.Length; i++)
                        if (d.borders[i] != null) _borders.Add(d.borders[i]);
            }
            catch (Exception e) { Debug.LogError("[Profile] `profile_cosmetics.json` 的 `borders` 解析失败：" + e.Message); }
            if (_borders.Count == 0)
                Debug.LogWarning("[Profile] `profile_cosmetics.json` 里没有 `borders` ⇒ 边框层回落写死常量。"
                               + "生成器：`工具/gen_profile_cosmetics.py` 的 `load_borders()`");
        }

        /// <summary>离线策略开关：**四条限时活动边框是否全部可选**（默认 `true`）。
        /// <para>🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选（加上 `Default` 共 5 条：
        /// EC Release / Expansion pass / Expansion pass UM Guilliman / SW Release 全部可选）。原版在限时活动过期后会把已装备的那条
        /// 卸回 `Default`（`PlayerAvatarDataManager.RefreshExpiredBorders`）；离线版按用户裁定把过期限时边框视为可选可用。</para>
        /// <para>`true`（默认）：<see cref="EquippedBorder"/> 读口**不跑**到期卸下扫描（已装备的 1–4 号原样保留、不会被重置回 `Default`）；
        /// <see cref="NextSelectableBorderIndex"/> 循环取 `(current + 1) % Count`；`AvatarTab.ToggleBorder` 5 条循环切换、
        /// `AvatarTab.ApplyBorderLayer` 只要 `Borders` 非空就显示那颗钮。</para>
        /// <para>`false`：逐字回到原版语义 —— 读口每次 `RefreshExpiredBorders(NowUtc)`（过期就卸回 `Default` 并落盘）；
        /// `ToggleBorder` 仍在 `Default` ↔ `FindActiveAvatarBorder()` 间换装；钮显隐 = `FindActiveAvatarBorder() != null`。</para>
        /// <para>⚠️ 三个原版口径函数 <see cref="IsBorderUsable"/> / <see cref="RefreshExpiredBorders"/> / <see cref="UsableBorderCountForTest"/>
        /// **不受本开关影响**（始终按活动期窗判 —— 既有断言与诊断靠它们验原版到期扫描）；开关只在生产路径分流。</para></summary>
        public static bool OfflineAllBordersSelectable = true;

        /// <summary>已装备边框的下标（0 = `Default`）。🆕 **2026-10-28（B90-N1 · FP-PROFILE-02）起【落盘】**。
        /// <para>🔶 自己设计（非原版）：原版「当前边框」在**服务器背包**里（`PlayerAvatarDataManager.SetCurrentItem`，
        /// 判据 → `CosmeticItemAvatarBorder__HandleOnCollect.c:12-20`），本地那份背包**不存在**（⇒ 领取链只装备、不入背包）；🆕 2026-10-29 起「获得边框」这个动作**已接**（`RewardService.HandleOnCollectEquivalent`，`aa != 0` ⇒ 调本文件的 `SetEquippedBorderById`）；
        /// **存哪儿也是我们挑的** = `SaveDto.equippedBorderIndex`（跟 `profile.json` 双写走），唯一写口 = `SetEquippedBorder`。
        /// 默认 0 = 原版那条 `Default`（`autoAssign=0`、无父活动）· 调度台 2026-10-28 裁定；越界由读口按 0 处理。</para></summary>
        public static int EquippedBorderIndex;

        /// <summary>已装备的那一条（越界/清单空 ⇒ `null`，调用方回落常量）。</summary>
        public static BorderItem EquippedBorder
        {
            get
            {
                EnsureSave(); var list = Borders;   // 🆕 B90-N1：下标现在住在存档里（`LoadFromDisk` 才写进字段）⇒ 读口必须先保证已读盘
                if (list == null || list.Count == 0) return null;
                // 🆕 B89-E30（账 `L141`）：读到就扫一次（原版在登录/开窗时扫；那两个调用点不在本批白名单 ⇒ 挂在唯一读口上，见类尾那段说明）。
                // 🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选 ⇒ 默认（开关打开）**不跑到期卸下扫描**，
                //   已装备的 1–4 号即使父活动已过期也原样返回、不重置回 Default；只有关掉开关才走原版「读到就扫、过期就卸」。
                if (!OfflineAllBordersSelectable) RefreshExpiredBorders(LiveOpsLocalCatalog.NowUtc);
                int i = EquippedBorderIndex;
                if (i < 0 || i >= list.Count) i = 0;
                return list[i];
            }
        }

        /// <summary>边框图名（**已归一成资源文件名**：空格 → 下划线；取不到 ⇒ `null`）。</summary>
        public static string EquippedBorderArtName
        {
            get
            {
                var b = EquippedBorder;
                if (b == null || string.IsNullOrEmpty(b.art)) return null;
                return b.art.Replace(' ', '_');
            }
        }

        /// <summary>原版 `AvatarTab.FindActiveAvatarBorder()` 的等价物（🥇 `decomp_full/AvatarTab__FindActiveAvatarBorder.c`
        /// 全文现读 2026-10-28）：遍历**背包**里的 `CosmeticItemAvatarBorder`，返回**第一条 `IsParentEventActive()` 为真的**；
        /// 一条都没有 ⇒ **返回 null**（`.c` 尾部 `return 0`）。本机没有「背包拥有态」（用户 2026-09-17 全解锁口径
        /// ⇒ `borders` 5 条全视为拥有，与 `Avatars`/`Titles` 同一条口径）。
        /// <para>我们这侧 = 遍历 <see cref="Borders"/>：**先**找「父活动此刻开着」的那条
        /// （`LiveOpsLocalCatalog.Find(pe)` + `LiveOpsLocalEvent.IsCurrentlyActive`），**再**兜底「无父活动」那条（`Default`）。</para>
        /// <para>🔶 自己设计（非原版）：**两遍的顺序**（活动优先、`Default` 兜底）。为什么必须自己定 ——
        /// 原版 `Default` 那一条的 `parentEvent` 为空，`IsParentEventActive()` 对它**会抛空引用**
        /// （`CosmeticItemAvatarBorder__IsParentEventActive.c:14-27`；对照 `…__get_ParentEvent.c` 是 null 安全的）
        /// ⇒ 「原版在没有活动边框时到底返回 null、还是把「边框钮」留在 prefab 态」这半条判据读不到。
        /// 「活动优先」那半有实据（`B88_E10`：原版返回事件边框、我们原来恒返回 `Default`）。
        /// ⇒ 取「活动优先 + `Default` 兜底」这一档，⛔ 不凭半条判据把可见的「边框钮」藏掉（那会造出原版未必有的行为）。
        /// · B90-N1 2026-10-28，**待调度台复核**。</para>
        /// <para>⚠️ 今天可观测值**不变**（本地那 4 条限时边框的父活动都在 2025 / 2026-01
        /// ⇒ 第 1 遍一条都不中 ⇒ 仍返回 `Default`）；活动线落地后这里会自动开始返回事件边框
        /// （= 原版 `AvatarBorderController` 画的那张金框，4 条活动边框共用同一张图）。</para></summary>
        public static BorderItem FindActiveAvatarBorder()
        {
            var list = Borders;
            if (list == null || list.Count == 0) return null;
            var now = LiveOpsLocalCatalog.NowUtc;
            // pass 0 = 父活动此刻开着的那条（原版语义）；pass 1 = 无父活动的那条（`Default`）兜底
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (b == null) continue;
                    bool noParent = string.IsNullOrEmpty(b.pe);
                    if (pass == 1) { if (noParent) return b; continue; }
                    if (noParent) continue;                       // 活动那一遍跳过 `Default`（它没有父活动）
                    var ev = LiveOpsLocalCatalog.Find(b.pe);
                    if (ev != null && ev.IsCurrentlyActive(now)) return b;
                }
            return null;                                          // 原版尾部 `return 0`
        }

        // ============================================================================================
        //  🆕 B89-E30（账 `L141` `PlayerAvatarDataManager.RefreshExpiredBorders`）：**限时边框到期 ⇒ 卸下**
        //
        //  原版（`CardPresentation` 的判据源 = `PlayerAvatarDataManager.cs:1767` + `:1830` 那个 lambda）：
        //  登录 / 开个人资料时把背包里所有 `CosmeticItemAvatarBorder` 过一遍，**父活动已过期的**从
        //  「当前装备」里摘掉（`_003CRefreshExpiredBorders_003Eb__33_0` 就是那个谓词）。
        //
        //  我们这侧的原料（都在本地，⛔ 不用等远端）：
        //    · 哪个边框属于哪场活动 = `profile_cosmetics.json` 的 `borders[].pe`（= 原版 `parentEvent.targetId`；
        //      空串 = 无父活动 ⇒ **恒可用**，`Default` 就是这一档）；
        //    · 那场活动的起止时刻 = `Shell/LiveOpsLocalCatalog` 那 13 份事件 SO（`Find(pe)` + `GetState(utc)`）。
        //  ⇒ 「过期」一律按 **`GetState(utc) == LiveOpState.Expired`** 判（⛔ 别用 `EndUtc` 自己比 ——
        //    `Expirable == true` 时原版用的是 `FinalDate = expireDate`，`GetState` 已经照抄了那条）。
        //
        //  🔴 **调用点（本批口径，如实记）**：挂在 <see cref="EquippedBorder"/> 的读口上（**首次读到就扫**）。
        //    原版的「登录 / 开窗」两个调用点分别落在 `PlayerDataManager` 与 `AvatarTab`，
        //    **两个都不在本批白名单**（`Editor/**` 与 `Shell/AvatarTab.cs`）⇒ 与其留一个没人调的公开方法，
        //    不如把它挂在**唯一会被读的那一处**：任何一处画边框的代码都要先过 `EquippedBorder`，
        //    读到的就一定是扫过的结果（不会出现「窗口画完了才发现过期」那一档）。
        //    ⚠️ 代价：每次读都扫一遍（5 条 × 13 场事件的整数比较，可忽略）；`Borders` 本身是懒加载的。
        //  ⚠️ **查不到父活动 ⇒ 按可用处理 + 出声一次**（⛔ 不判过期：判据缺失时把玩家的边框卸掉，比不卸更糟）。
        //  ⚠️ **存档格（原报告 ②）没做**：`EquippedBorderIndex` 今天**没有任何写入点**（全仓只在本文件里被读），
        //    而「落盘的那一格」要动 `SaveDto`（本文件中段）+ `LegacySaveReader.ProfileFields/LegacyProfile`
        //    （白名单外，且那条导入路径会按旧 DTO 重新序列化 ⇒ 新字段会被丢）⇒ 等那两份能一起改时再做，
        //    详细理由与改法写在 `报告/B89_E30_只差接线13条.md` §L141。**本批只做 ①（到期扫描）**。
        // ============================================================================================

        static readonly HashSet<string> _borderUnknownEvents = new HashSet<string>();

        /// <summary>某个边框在 `utc` 这一刻**可不可用**（无父活动 = 恒可用；父活动查不到 = 可用 + 出声一次）。
        /// <paramref name="why"/> 只会给出「为什么不可用」那一档的说明（给日志用）。</summary>
        public static bool IsBorderUsable(BorderItem b, System.DateTime utc, out string why)
        {
            why = null;
            if (b == null) { why = "边框是 null"; return false; }
            if (string.IsNullOrEmpty(b.pe)) return true;                 // 无父活动 ⇒ 恒可用（`Default` 那一档）
            var ev = LiveOpsLocalCatalog.Find(b.pe);
            if (ev == null)
            {
                if (_borderUnknownEvents.Add(b.pe))
                    Debug.LogWarning("[Profile] 边框 `" + b.n + "` 的父活动 `" + b.pe + "` 在本地活动目录里**查不到**"
                                   + " ⇒ 判不了到期，按**可用**处理（⛔ 不当过期；红线：不许静默失败）");
                return true;
            }
            var st = ev.GetState(utc);
            if (st != LiveOpState.Expired) return true;
            why = "父活动 `" + b.pe + "` 已过期（`GetState` = Expired，终期 " + ev.ExpireUtc.ToString("u") + "）";
            return false;
        }

        /// <summary>原版 `PlayerAvatarDataManager.RefreshExpiredBorders()` 的等价物：
        /// 把**已装备**的那条限时边框在过期后卸下（回到 `Default`）。
        /// <para>返回这一刻**已过期**的边框条数（诊断用；今天 = 4 —— 本地那 4 条限时边框的父活动都在 2025 / 2026-01）。</para>
        /// <para>⚠️ 只卸「已装备」那一条：原版这里也只是把当前项换成默认，**不删定义**
        /// （`borders` 清单是不变的，`GetAllItems` 那一族照样列得出来）。</para></summary>
        public static int RefreshExpiredBorders(System.DateTime utc)
        {
            var list = Borders;
            if (list == null || list.Count == 0) return 0;
            int expired = 0;
            for (int i = 0; i < list.Count; i++)
            {
                string why;
                if (IsBorderUsable(list[i], utc, out why)) continue;
                expired++;
                if (EquippedBorderIndex != i) continue;
                EquippedBorderIndex = 0; SaveIfAuto();                   // `Default`（原版同样回默认项）｜🆕 B90-N1：卸下要**落盘**（否则重启又装回那条过期边框）
                Debug.Log("[Profile] 限时边框 `" + list[i].n + "` 已不可用 ⇒ **卸下**、回到 `Default`（" + why
                        + "；原版 `PlayerAvatarDataManager.RefreshExpiredBorders`）");
            }
            return expired;
        }

        /// <summary>自检读口：`utc` 这一刻**可用**的边框条数（本机今天 = 1，只有 `Default`）。
        /// <para>灭自证用法：传**活动期内**的时刻（例：`ExpansionOrks1Scoring` 的 2025-04-15）⇒ 必须变大，
        /// 传今天 ⇒ 回到 1。⛔ 别只断一个数（那样「扫描恒返回 1」也能过）。</para></summary>
        public static int UsableBorderCountForTest(System.DateTime utc)
        {
            var list = Borders;
            int n = 0;
            for (int i = 0; i < list.Count; i++)
            {
                string why;
                if (IsBorderUsable(list[i], utc, out why)) n++;
            }
            return n;
        }

        /// <summary>`Toggle borde` 下一拍该装备的边框下标（**纯计算**：不改内存、不写盘、不调 `RefreshExpiredBorders`）。
        /// <para>🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选 ⇒ <see cref="OfflineAllBordersSelectable"/> 打开（默认）时
        /// 走**循环切换**：`current` 为合法下标 ⇒ `(current + 1) % Borders.Count`（0→1→2→3→4→0……）。</para>
        /// <para>开关关着 ⇒ 按原版 `AvatarTab.ToggleAvatarBorder` 的「`Default` ↔ 当前在期活动边框」规则给结果：
        /// ① `FindActiveAvatarBorder()` 为 null 或不在清单里 ⇒ 不变（返回当前有效下标，同原版早退）；
        /// ② 当前装备的不是 `Default`（且此刻可用）⇒ 回 `Default`（0）；
        /// ③ 当前是 `Default`（或原本那条已过期 —— 原版读口会先把它卸回 `Default`）⇒ 有在期活动边框就换到它（`activeIdx`），
        ///    否则留在 `Default`。副作用（过期卸下并落盘）仍归原版读口 / `RefreshExpiredBorders`，本函数不碰。</para>
        /// <para>⚠️ `current` 越界（&lt; 0 或 ≥ Count）⇒ **夹回 0**（视同 `Default`）再按上面的规则算：开关开 ⇒ 清单 &gt; 1 条时得 `1`；
        /// 开关关 ⇒ 按 ③ 走（今天在期边框只有 `Default` 兜底 ⇒ 得 `0`）。清单空 ⇒ 返回 `0`（调用方不应写盘）。</para></summary>
        public static int NextSelectableBorderIndex(int current)
        {
            var list = Borders;
            int count = list != null ? list.Count : 0;
            if (count <= 0) return 0;
            if (current < 0 || current >= count) current = 0;          // 越界夹回 0（= Default）
            if (OfflineAllBordersSelectable) return (current + 1) % count;   // 🔶 自己设计（非原版）：用户 2026-12-27 裁定四条限时活动边框全部可选 ⇒ 5 条循环 0→1→2→3→4→0
            // —— 以下 = 开关关着：原版 `AvatarTab.ToggleAvatarBorder` 的 Default ↔ 在期活动边框（纯函数版，不落盘）——
            var active = FindActiveAvatarBorder();
            int activeIdx = active == null ? -1 : list.IndexOf(active);
            if (activeIdx < 0) return current;                         // 原版 `if (active == null) return;` / `if (activeIdx < 0) return;`
            bool defaultEquipped = current == 0 || !IsBorderUsable(list[current], LiveOpsLocalCatalog.NowUtc, out _);   // 原版 IsDefaultBorderEquipped（过期那条会被读口先卸回 Default）
            if (!defaultEquipped) return 0;                            // 原版 equip DefaultAvatarBorderItem
            if (activeIdx != 0) return activeIdx;                      // 原版 equip 当前活动边框
            return 0;                                                  // activeIdx == 0（只有 Default 兜底）⇒ 换装目标仍是 Default，无变化
        }

        // ============================================================================================
        //  🆕 2026-10-28（B90-N1 · FP-PROFILE-02）：**装备边框 + 落盘**这最后一格
        //
        //  判据（第一权威）→ `CosmeticItemAvatarBorder__HandleOnCollect.c:12-20`：原版收到边框奖励后
        //    `PlayerAvatarDataManager.SetCurrentItem(this, …)` —— 「当前那一件」是**持久化**的（`CosmeticData` key 13）。
        //  账里的残差是「`EquippedBorderIndex` 全仓零写入点 ⇒ 换边框后重进游戏回 `Default`」。
        //  ⇒ 本笔：① 下标搬进 `SaveDto.equippedBorderIndex`（跟着 `profile.json` + 中央档 `CosmeticData` 双写走）
        //          ② 唯一写口 = 下面这个 `SetEquippedBorder`（越界/未知 id ⇒ 拒绝并出声，⛔ 不静默回落）
        //          ③ `AvatarTab.ConfirmSelect()` 里调一次（原版 `SetCurrentItem` 那一路会顺带整份写回）。
        //  ⚠️ 旧档没有这个键 ⇒ `JsonUtility` 给默认 0 = `Default`，**正好是原版「没拿到过边框」那一档**；
        //     ⛔ **别把它加进 `LegacySaveReader.ProfileFields`**：那 7 个键是「少一个就不许写盘」的闸，
        //     加进去会把**这批老档**判成「字段不全」⇒ 触发 `ImportProfile` 的补缺重序列化路径
        //     （那条路按 `LegacyProfileFields` 重建 payload，会把本键丢掉）。
        // ============================================================================================

        /// <summary>装备一条边框（按 `borders[]` 下标）并**落盘**。返回是否真的写进去了。
        /// <para>`index` 越界 / 清单为空 ⇒ **拒绝 + 出声**（⛔ 不静默回落成 `Default`：那会让「没装上」看起来像「装上了」）。</para>
        /// <para>⚠️ 批处理（`-batchmode`）下 `SaveIfAuto` 被挡 ⇒ 只改内存；自检要验落盘请接
        /// <see cref="SaveNowForTest"/> + <see cref="ReloadSaveForTest"/>（与 `AvatarIndex`/`TitleIndex` 同一套）。</para></summary>
        public static bool SetEquippedBorder(int index)
        {
            EnsureSave();
            var list = Borders;
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("[Profile] `SetEquippedBorder(" + index + ")`：`borders` 清单是空的 ⇒ 什么都没做。");
                return false;
            }
            if (index < 0 || index >= list.Count)
            {
                Debug.LogWarning("[Profile] `SetEquippedBorder(" + index + ")` 越界（清单 " + list.Count
                               + " 条）⇒ 拒绝，当前仍是 `" + (list[Mathf.Clamp(EquippedBorderIndex, 0, list.Count - 1)].n) + "`");
                return false;
            }
            EquippedBorderIndex = index;      // 唯一写口（`SaveNow` 会把它抄进 `SaveDto.equippedBorderIndex`）
            SaveIfAuto();
            Debug.Log("[Profile] 已装备头像边框 = `" + list[index].n + "`（# " + index + "）⇒ 已写入 `SaveDto.equippedBorderIndex`"
                    + (Application.isBatchMode ? "（批处理：只在内存里，没写盘）" : "（`profile.json` + 中央档 `CosmeticData`）"));
            return true;
        }

        /// <summary>按 id（= 原版 `uniqueId`）装备；找不到 ⇒ 拒绝 + 出声。给「活动发了哪个边框」那条链用。</summary>
        public static bool SetEquippedBorderById(string borderId)
        {
            var list = Borders;
            if (list != null)
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null && list[i].id == borderId) return SetEquippedBorder(i);
            Debug.LogWarning("[Profile] `SetEquippedBorderById(\"" + borderId + "\")`：清单里没有这条 ⇒ 什么都没做。");
            return false;
        }

        // ============================================================ 387 GetCosmeticItem（B91_R2 追加在类尾 —— 不挪前面成员的行号）
        /// <summary>原版 `PlayerDataManager.GetCosmeticItem(string cosmeticId)`（账 387）。
        /// <para>逐句判据 = `decomp_full/PlayerDataManager__GetCosmeticItem.c`（全文现读 2026-10-28）：
        /// 取 `PlayerCosmeticsDataManager` 单例的**装饰品总表**（单例 `+0x38`），
        /// 造一个闭包（捕获 `cosmeticId`）→ `List&lt;CosmeticItem&gt;.Find(x =&gt; x.id == cosmeticId)` —— **线性找第一命中**。
        /// 找不到 ⇒ `Find` 返回 null（不抛）；单例/表为空 ⇒ 原版 NRE（`FUN_1803f47a0`）。</para>
        /// <para>⚠️ 我们的等价：装饰品在二分清单里 —— <see cref="Avatars"/>（头像）与 <see cref="Titles"/>（称号），
        /// 每条的 <see cref="Item.Id"/> 就是原版 `uniqueId`（现读 `Fill` 里 `Id = src[i].id`）。
        /// 原版是一张**总表**、我们是两张分表 ⇒ 这里**按原版次序先扫头像再扫称号**、返回第一命中。
        /// ⛔ **不返回边框 / 卡背**：它们不是 <see cref="Item"/>（`BorderItem` 另一套字段），
        /// 且原版 `GetCosmeticItem` 的消费方（`BattleManager.GetCardback`）要的是 `CardBack` 那种装饰品，不在本法范围内。</para>
        /// <para>⚠️ 与原版的唯一差异：`cosmeticId` 为 null/空、或两张表都没命中 ⇒ 返回 `null`（原版单例缺失时抛 NRE —— 我们**不崩宿主**）。
        /// 全仓**今天 0 个消费方**（界面都按索引取），留着是把账落地（铁律 11：不因「没人用」就判不做）。</para></summary>
        public static Item GetCosmeticItem(string cosmeticId)
        {
            if (string.IsNullOrEmpty(cosmeticId)) return null;
            var avatars = Avatars;
            if (avatars != null)
                for (int i = 0; i < avatars.Count; i++)
                    if (avatars[i] != null && avatars[i].Id == cosmeticId) return avatars[i];
            var titles = Titles;
            if (titles != null)
                for (int i = 0; i < titles.Count; i++)
                    if (titles[i] != null && titles[i].Id == cosmeticId) return titles[i];
            return null;
        }

        // ============================================================ 486 SetCosmeticTitle（B91_R2 追加在类尾）
        /// <summary>原版 `PlayerDataManager.SetCosmeticTitle(CosmeticItemTitle title)`（账 486）。
        /// <para>逐句判据 = `decomp_full/PlayerDataManager__SetCosmeticTitle.c`（全文现读 2026-10-28）：
        /// ① `demoData(+0x250).playerTitle(+0x30) = LoadableReference.op_Implicit(title)`（写选中称号）
        /// ② `UploadOnlineDemoData()`（上传 —— **P3，本地没有服务器**）。
        /// 无返回值；`demoData` 为 null 时原版 NRE。</para>
        /// <para>我们的等价 = 把 <see cref="TitleIndex"/> 指到 <paramref name="title"/> 在 <see cref="Titles"/> 里的下标并落盘
        /// （选中态的唯一写口，见 <see cref="TitleIndex"/> 的注释）；上传那半是 P3 ⇒ **出声不做**（⛔ 不静默成功）。
        /// 找不到该称号 / 清单为空 ⇒ 拒绝 + 出声（⛔ 不回落成「装上了」，同 <see cref="SetEquippedBorder"/> 口径）。</para></summary>
        public static bool SetCosmeticTitle(Item title)
        {
            if (title == null)
            {
                Debug.LogWarning("[Profile] `SetCosmeticTitle(null)`：原版这里写一个空 LoadableReference（= 卸下称号？语义存疑）"
                               + " ⇒ 我们拒绝，什么都不做。");
                return false;
            }
            var list = Titles;
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("[Profile] `SetCosmeticTitle`：称号清单是空的 ⇒ 没装。");
                return false;
            }
            int idx = -1;
            for (int i = 0; i < list.Count; i++)
                if (list[i] == title || (list[i] != null && list[i].Id == title.Id)) { idx = i; break; }
            if (idx < 0)
            {
                Debug.LogWarning("[Profile] `SetCosmeticTitle(\"" + title.Name + "\")`：清单里没有这条 ⇒ 没装。");
                return false;
            }
            TitleIndex = idx;                             // 原版：demoData.playerTitle = title（唯一写口）
            SaveIfAuto();
            Debug.Log("[Profile] 已装备称号 = `" + list[idx].Name + "`（# " + idx + "）"
                    + "；原版随后 `UploadOnlineDemoData()` 上传（P3，本地无服务器）");
            return true;
        }

        // ============================================================ 🆕 2026-10-28（B92-N4 批）
        // 🔴 纪律：追加在类尾（本文件被账按行号引用 —— 既有落点最高到 `:1474` 一带，本段全在其后 ⇒ 零漂）。

        /// <summary>= 原版 `CosmeticItem.GetLocalizedDescription()`（**逐句**，判据
        /// `decomp_full/CosmeticItem__GetLocalizedDescription.c` 全文）。
        /// <para>原版体三支：① `descriptionTextReference`（`+0x50`）**空** ⇒ 用 `uniqueId`（`+0x38`）；
        /// ② 非空且**同时含 `((` 与 `))`** ⇒ 去掉那两对括号 → 按 `,` 切 → `&gt;1` 段时取
        /// `LocalizationManager.GetTranslation("Modular_Description/" + 段0)` 与 `GetTranslation(段1)`，
        /// 再 `string.Format(前者, 后者)`；③ 其余（非空但不带模板括号，或模板段数 ≤1）⇒
        /// **把那个引用串本身当 id**。最后一步一律 `GetTranslation("Cosmetic_Description/" + id)`。</para>
        /// <para>我们的等价：`Loc.T` 取代 `I2.Loc.LocalizationManager.GetTranslation`（同一个「查不到就回键名」
        /// 语义 —— 这是 I2 的兜底行为，⛔ 不是我方发明）；`descriptionTextReference` 在本地数据里**全空**
        /// （1,195 条装饰品逐条实读）⇒ 今天恒走第 ① 支、`Cosmetic_Description/*` 官方表 **0 条**
        /// ⇒ 返回值 = `"Cosmetic_Description/&lt;uniqueId&gt;"`（**这是原版 I2 的兜底，不是我们印键名**）。
        /// ⚠️ 本方法今天**零消费者**（我们没有任何界面显示装饰品描述）；真接线时若不想印键名，
        /// 由调用方先 `Loc.HasEntry(...)` 判一次 —— 判据留在调用点，⛔ 不在这里偷偷改成空串。</para></summary>
        public static string GetLocalizedDescription(string descriptionTextReference, string uniqueId)
        {
            string id;
            if (!string.IsNullOrEmpty(descriptionTextReference))
            {
                // ② `((模板,参数))` 那一支（原版两个 Contains 是**与**关系）
                if (descriptionTextReference.Contains("((") && descriptionTextReference.Contains("))"))
                {
                    string s = descriptionTextReference.Replace("((", "").Replace("))", "");
                    var parts = s.Split(',');
                    if (parts.Length > 1)
                    {
                        string fmt = LocalizedText("Modular_Description/" + parts[0]);   // 原版：模板那条
                        string arg = LocalizedText(parts[1]);                            // 原版：参数那条（也是一次 GetTranslation）
                        return string.Format(fmt, arg);
                    }
                }
                id = descriptionTextReference;    // ③ 原版：引用串本身当 id
            }
            else
            {
                id = uniqueId;                    // ① 原版：`uniqueId`
            }
            return LocalizedText("Cosmetic_Description/" + id);
        }

        /// <summary>`I2.Loc.LocalizationManager.GetTranslation(term)` 的等价读口（**同一个兜底**：
        /// **三档（手写 `Table` / bulk / 官方 13 语言全表）都没有** ⇒ 返回 `term` 本身，并**出声一次**（原版 I2 也会打一条 missing-translation 日志，
        /// 只是那一条不在我们的日志体系里）。⛔ 这里**不改返回值** —— 改了就与原版不同。</summary>
        static string LocalizedText(string term)
        {
            if (Loc.HasAnyTerm(term)) return Loc.T(term);
            if (_descKeyWarned.Add(term))
                Debug.LogWarning("[Profile] 词条缺键 `" + term + "` ⇒ 退回键名本身"
                               + "（= 原版 `I2.Loc.LocalizationManager.GetTranslation` 的兜底行为）");
            return term;
        }
        static readonly HashSet<string> _descKeyWarned = new HashSet<string>();

        // ============================================================ 成就「历史最高」（`AchievementPersistence.highestValue`）
        // 🆕 2026-11-04（B142_E66 · 账 `个人资料_成就_排行#L37`）—— 新成员一律**追加在类尾**（本文件账落点最深到 :1619，
        //   插进中间会让下游整片行号漂）。
        // 【判据】原版 `AchievementsManager.GetSave(ach)` 返回 `AchievementPersistence`，两格：
        //   `CurrentValue`（`set_CurrentValue.c` → 偏移 0x3c）与 `highestValue`（0x38）；
        //   读口 `AchievementsManager__GetHighestValue.c` = `Math.Max(current, highest, 0)`（**两个都夹 0**）。
        //   ⇒ 我们这一侧：写点每写一次 current 就把 highest 抬到 `max(highest, current)`；
        //     读口再取一次 `max(current, highest, 0)`（与 `GetHighestValue` 逐字同形）。
        //   ⚠️ **只涨不落**：`SetAchievementValue` 可以调小 current（自检 / 修档），但 ⛔ 不许把 highest 拉下来。
        // ⚠️ 已知残差（如实记）：中央档的 `AchievementsData` **投影**（`SaveKeys.AchievementsData`）仍由
        //   `LegacySaveReader.BuildAchievementsPayload(ids, vals)` 生成，**只有 currentValue** —— 那份是**只写没人读**
        //   的投影（读口走 `CosmeticData`／`profile.json` 那两份，都带 `achHighest`），而改它要动
        //   `Shell/LegacySaveReader.cs`（本批白名单外）⇒ 留给后续。

        /// <summary>把 `id` 的历史最高抬到至少 <paramref name="value"/>（⛔ 从不写小）。</summary>
        static void RaiseAchievementHighest(string id, int value)
        {
            if (string.IsNullOrEmpty(id)) return;
            EnsureSave();
            int h;
            if (_achHighest.TryGetValue(id, out h) && h >= value) return;
            _achHighest[id] = value;
        }

        /// <summary>一条成就的**历史最高**进度（原版 `AchievementsManager.GetHighestValue(ach)`）：
        /// `Math.Max(current, highest, 0)` —— 与 `AchievementsManager__GetHighestValue.c` 同形。
        /// <para>⚠️ 为什么不直接返回 `_achHighest`：原版读口自己就做这个 `Math.Max`，所以即便
        /// `highestValue` 那一格当天没人写过（= 0），读出来也不会低于 current。</para></summary>
        public static int AchievementHighestValue(string id)
        {
            EnsureSave();
            if (string.IsNullOrEmpty(id)) return 0;
            int h, cur = AchievementValue(id);
            return _achHighest.TryGetValue(id, out h) ? Mathf.Max(0, Mathf.Max(h, cur)) : Mathf.Max(0, cur);
        }

        /// <summary>原版 `AchievementPersistence` 的两格（= `AchievementsManager.GetSave(ach)` 的返回形状）。</summary>
        public struct AchievementPersistenceView
        {
            /// <summary>`AchievementPersistence.CurrentValue`（偏移 0x3c）。</summary>
            public int currentValue;
            /// <summary>`AchievementPersistence.highestValue`（偏移 0x38；读口口径 = `Math.Max(current, highest, 0)`）。</summary>
            public int highestValue;
        }

        /// <summary>原版 `AchievementsManager.GetSave(ach)` 的等价物：**两格一起返回**
        /// （查不到那条 ⇒ 原版会 `new AchievementPersistence` 再塞回；我们这里 = 两格都是 0，语义同「还没记过」）。</summary>
        public static AchievementPersistenceView AchievementPersistenceOf(string id)
        {
            AchievementPersistenceView v;
            v.currentValue = AchievementValue(id);
            v.highestValue = AchievementHighestValue(id);
            return v;
        }

        // ============================================================ 会话453 · N-07b：离线本地 Player ID（类尾追加）
        //
        // 🔶 自己设计（非原版）：**离线本地 Player ID**（`LOCAL-` + 12 位 Crockford Base32）。
        //   · 原版这一格 = `PlayerDataManager.PlayfabId`（服务器下发的 PlayFab 账户 id，32 位 hex）；本仓离线形态没有那条
        //     账户域 ⇒ 那一串**本地不存在**，⛔ 不伪造、⛔ 不拿玩家名 / 硬件 / 账号 / 密码派生它；
        //   · local-first 补缺口径：每一份 D4 存档 / 安装有一个**稳定**、**一眼看得出是离线本地**的 id，只用于档案页显示与
        //     「点击复制」；它**不是官方账户 id**，不代表任何 PlayFab 身份；
        //   · 存在哪儿 = `SaveCenter` 的独立自定键 `_ours_LocalPlayerId`（⛔ 不进 `SaveDto` / `LegacySaveReader.ProfileFields`，
        //     ⛔ 不动 `profile.json` 与 `CosmeticData` 的既有形状 ⇒ 零迁移、老档一个字节不变）；
        //     真 Play：`SaveRoot.Path/WarpforgeSave/_ours_LocalPlayerId.json`（= `SaveCenter.PathOf(LocalPlayerIdKey)`；
        //     env `WF_REPLICA_SAVE_ROOT` 启用时跟随隔离根 / 自检 `SaveCenter.OverrideRoot` 跟随临时根）；
        //     批处理且没设 `OverrideRoot` ⇒ `SaveCenter.StoreOn == false` ⇒ **只在内存里**，⛔ 绝不碰玩家真存档；
        //   · 生成时机 = 第一次读 `LocalPlayerId`（档案窗建 `PlayerId` 行 / 点复制）。生成一次后缓存；落盘成功后再读只回缓存，
        //     **不重复生成**；重启后从 `_ours_LocalPlayerId` 读回同一条。键缺失 / 值不合法 ⇒ 生成新的并尝试写回一次；
        //     写盘失败（无落盘 / 磁盘错误 / 未来版本被拒）⇒ 本次运行仍稳定用内存里那一条，出声说明重启会变；
        //   · ⛔ 与 `SettingsWindow.AccountState.PlayerId`（账户页本地夹具 / 云账户 pid）**没有任何关系**，互不读写。

        /// <summary>🔶 自己设计（非原版）：离线本地 Player ID 在 `SaveCenter` 的存档键（`_ours_` 前缀由 `SaveKeys.IsKnown` 放行 ⇒ 不改 51 条键表）。</summary>
        public const string LocalPlayerIdKey = "_ours_LocalPlayerId";

        /// <summary>🔶 自己设计（非原版）：离线本地 Player ID 的可见前缀 —— 一眼区别于 PlayFab 的 32 位 hex。</summary>
        public const string LocalPlayerIdPrefix = "LOCAL-";

        /// <summary>🔶 自己设计（非原版）：前缀之后的随机字符数（12 × 5 bit = 60 bit 熵）。</summary>
        public const int LocalPlayerIdChars = 12;

        /// <summary>Crockford Base32 字母表（去掉易混的 I / L / O / U；只出大写，格式校验大小写敏感）。</summary>
        const string LocalPlayerIdAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        /// <summary>`_ours_LocalPlayerId` 的 payload 形状（`JsonUtility` 只认 public 字段；`_v` 信封由 `SaveCenter` 套）。</summary>
        [Serializable]
        public class LocalPlayerIdDto
        {
            public string localPlayerId = "";
        }

        static readonly object _localPlayerIdGate = new object();
        static string _localPlayerId;          // null = 还没解析过（懒生成一次后一直有值）

        /// <summary>🔶 自己设计（非原版）：本存档 / 安装的**离线本地 Player ID**（形如 `LOCAL-7K3M9Q2XW4RT`，**不是 PlayFabId**）。
        /// <para>**全工程唯一来源**：档案页 `PlayerId` 那一行的值（<see cref="ProfileTab.IdLine"/>）与点击复制
        /// （`ProfileTab.PlayerIdForCopy`）都读这里；⛔ 别在别处另生成 / 另存一份。</para>
        /// <para>第一次读时解析：存档里有合法值 ⇒ 原样返回；没有 ⇒ 用密码学随机数生成并落盘一次。之后只读缓存。</para></summary>
        public static string LocalPlayerId
        {
            get
            {
                string id = _localPlayerId;
                if (id != null) return id;
                lock (_localPlayerIdGate)
                {
                    if (_localPlayerId == null) _localPlayerId = ResolveOrCreateLocalPlayerId();
                    return _localPlayerId;
                }
            }
        }

        /// <summary>🔶 自己设计（非原版）：新生成一条离线本地 ID（**纯函数，不读不写存档**；生产只由 <see cref="ResolveOrCreateLocalPlayerId"/> 调，自检可直接验格式）。
        /// 熵源 = `System.Security.Cryptography.RandomNumberGenerator`（密码学随机，⛔ 非 `UnityEngine.Random` / 时间种子 / 硬件 id），
        /// 取 8 字节（64 bit）编成 12 个 Crockford Base32 字符（高 4 bit 不参与 ⇒ 60 bit 熵）；与账户 / 密码无关。</summary>
        public static string NewLocalPlayerId()
        {
            var bytes = new byte[8];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
                rng.GetBytes(bytes);
            ulong v = 0;
            for (int i = 0; i < bytes.Length; i++) v = (v << 8) | bytes[i];
            var sb = new System.Text.StringBuilder(LocalPlayerIdPrefix.Length + LocalPlayerIdChars);
            sb.Append(LocalPlayerIdPrefix);
            for (int i = 0; i < LocalPlayerIdChars; i++)
            {
                sb.Append(LocalPlayerIdAlphabet[(int)(v & 31UL)]);
                v >>= 5;
            }
            return sb.ToString();
        }

        /// <summary>🔶 自己设计（非原版）：离线本地 ID 的纯格式校验 —— `LOCAL-` 前缀 + 恰好 12 位 Crockford Base32 大写字符
        /// （`0-9` / `A-Z` 去掉 `I L O U`；总长 18）。⚠️ 只验形状、不碰盘，不代替存档读取的合法性判断。</summary>
        public static bool IsValidLocalPlayerId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id.Length != LocalPlayerIdPrefix.Length + LocalPlayerIdChars) return false;
            if (!id.StartsWith(LocalPlayerIdPrefix, StringComparison.Ordinal)) return false;
            for (int i = LocalPlayerIdPrefix.Length; i < id.Length; i++)
                if (LocalPlayerIdAlphabet.IndexOf(id[i]) < 0) return false;
            return true;
        }

        /// <summary>第一次读 <see cref="LocalPlayerId"/> 时走这里：先读 `_ours_LocalPlayerId`，没有 / 不合法才生成并落盘一次。
        /// 🔶 自己设计（非原版）：离线本地 ID 的生成 / 读取 / 落盘（原版从服务器拿 `PlayfabId`）。</summary>
        static string ResolveOrCreateLocalPlayerId()
        {
            string why = "首次运行（存档里没有 `" + LocalPlayerIdKey + "`）";
            if (SaveCenter.Exists(LocalPlayerIdKey))   // 先探存在性：键缺失是正常首跑，⛔ 别让 GetRaw 刷一条「缺 key」日志
            {
                string raw = SaveCenter.GetRaw(LocalPlayerIdKey);   // 坏档 / 未来版本 ⇒ null（SaveCenter 已出声；未来版本写回也会被它拒绝）
                if (!string.IsNullOrEmpty(raw))
                {
                    string stored = null;
                    try
                    {
                        var dto = JsonUtility.FromJson<LocalPlayerIdDto>(raw);
                        stored = dto != null ? dto.localPlayerId : null;
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[Profile] 离线本地 Player ID 存档解析失败（`" + LocalPlayerIdKey + "`）：" + e.Message + " ⇒ 重新生成");
                    }
                    if (IsValidLocalPlayerId(stored))
                    {
                        Debug.Log("[Profile] 离线本地 Player ID 从存档读回（🔶 自己设计（非原版）：离线本地 ID，不是 PlayfabId；长度 " + stored.Length
                                + " · key `" + LocalPlayerIdKey + "`）");
                        return stored;
                    }
                    if (stored != null) why = "存档里的值不合法（长度 " + stored.Length + "）";
                    else why = "存档 payload 里没有 localPlayerId";
                }
                else why = "存档读不出来（坏档 / 未来版本；见上面 `[SaveCenter]` 日志）";
            }

            string fresh = NewLocalPlayerId();
            if (!SaveCenter.StoreOn)
            {
                // 批处理 / 没设 OverrideRoot：按 SaveCenter 的落盘门**不写盘**（⛔ 不碰玩家真档）⇒ 只在内存里，本进程内稳定
                Debug.Log("[Profile] 已生成离线本地 Player ID（🔶 自己设计（非原版）：离线本地 ID，不是 PlayfabId；" + why
                        + "；长度 " + fresh.Length + "）⇒ 落盘关着（批处理 / 无落盘）⇒ **只在内存里**，本进程内稳定、不碰真存档");
                return fresh;
            }

            bool ok = false;
            try
            {
                var dto = new LocalPlayerIdDto { localPlayerId = fresh };
                ok = SaveCenter.SetRaw(LocalPlayerIdKey, JsonUtility.ToJson(dto));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Profile] 离线本地 Player ID 写盘抛异常（`" + LocalPlayerIdKey + "`）：" + e.Message);
            }
            if (ok)
                Debug.Log("[Profile] 已生成并落盘离线本地 Player ID（🔶 自己设计（非原版）：离线本地 ID，不是 PlayfabId；" + why
                        + "；长度 " + fresh.Length + " · `" + SaveCenter.PathOf(LocalPlayerIdKey) + "`）");
            else
                Debug.LogWarning("[Profile] 离线本地 Player ID 已生成但**没能落盘**（`" + LocalPlayerIdKey + "`："
                               + (SaveCenter.LastWriteError ?? "未知原因") + "；" + why + "）⇒ 本次运行只在内存里，重启会变（⛔ 不是账户 id，不影响云账户）");
            return fresh;
        }

        /// <summary>🔶 仅 Editor 自检：把内存缓存清掉，让下一次读 <see cref="LocalPlayerId"/> 重新走「读盘 / 生成」。
        /// ⚠️ **不删盘上任何东西**（⛔ 生产路径别调）；自检配合 `SaveCenter.OverrideRoot = 临时目录` 验重启稳定。</summary>
        public static void ResetLocalPlayerIdCacheForTest()
        {
            lock (_localPlayerIdGate) { _localPlayerId = null; }
        }
    }
}
