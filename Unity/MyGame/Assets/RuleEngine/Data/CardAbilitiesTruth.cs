// CardAbilitiesTruth.cs — 原版结构化能力的强类型只读旁表（会话 462 最小竖切）
//
// 数据源 = Resources/cards_truth.json（由 gen_cards_truth.py 从当前 build 的 RawCardScript 真值生成）。
// 这里只做「读一次 → 缓存」：热路径按卡 id 查内存字典，不重新解析 JSON，也不回读 cards_engine 投影。
// 尚未迁移的卡/通道仍走原路；本表只为显式白名单（Core/StructuredAbilityPilot.cs）提供第一来源。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RuleEngine
{
    public static class CardAbilitiesTruth
    {
        public const string ResourcePath = "cards_truth";

        [Serializable]
        public class FileDto
        {
            public int count;
            public CardDto[] cards;
        }

        /// <summary>🆕 会话476 · B11-A：truth 里 `cardTraits[]` 的只读原样（`_trait` = 原版 DefinedTrait 数值，`_traitValue` 原值）。
        /// <para>本批只用于 active 车道形状闸复核（如 duty 1220 / ferocity 1265 是否仍在真值里）；不参与任何结算数值推导。</para></summary>
        [Serializable]
        public class CardTraitDto
        {
            public string name;
            public int _trait;
            public int _traitValue;
        }

        [Serializable]
        public class CardDto
        {
            public string id;
            public string name;
            /// <summary>🆕 会话476 · B11-A：以下六个标量/数组是 truth 里原本就有、此 DTO 以前没声明的字段（JsonUtility 只认声明过的字段）；
            /// 追加后老调用方不读它们 = 零行为变化，只供新 active owner 的 live-truth 形状闸重读。</summary>
            public int hasActiveAbility;
            public int hasAlternativeAbility;
            public int cardType;
            public int keyword;
            public int targeted;
            public int maxTargets;
            public CardTraitDto[] cardTraits;
            public AbilityDto[] abilities;
            public ActiveAbilityDto activeAbility;
            public ActiveAbilityDto alternativeAbility;
        }

        [Serializable]
        public class AbilityDto
        {
            public int trigger;
            public int triggerValue;
            public int priority;
            public int abilityContext;
            public int randomAbilityChoice;
            public CriteriaDto actingCardCriteria;
            public CriteriaDto targetCriteria;
            public CriteriaDto boardCriteria;
            public CriteriaDto multiCountCriteria;
            public LogicDto[] logic;
        }

        [Serializable]
        public class ActiveAbilityDto
        {
            public int manaCost;
            public int plasmaCost;
            public int psychicCost;
            public int targeted;
            public int playAnim;
            public int needsLoading;
            public CriteriaDto targetCriteria;
            public LogicDto[] logic;
        }

        [Serializable]
        public class LogicDto
        {
            public int chosenAbility;
            public int playersAffected;
            public int furtherMultiplier;
            public CriteriaDto targetCriteria;
            public CriteriaDto multiplier;
            public DamageDto damage;
            public HealDto heal;
            public BuffDto buff;
            public SummonDto summon;
            public HandBuffDto handBuff;
            public ManaBuffDto manaBuff;
            public int chanceOfHappening;
            public int checkIfCasterInPlay;
        }

        /// <summary>🆕 会话477 · W8：原版 `BoardCriteria.countCriteria` 的独立 DTO（与 TargetCriteria 同 36 格 + 2 数组）。
        /// 🔴 为什么单独一类而不是让 `CriteriaDto` 递归持有自己：Unity JsonUtility 实测（会话477主树首跑）**不装载自引用字段**——
        /// `CriteriaDto.countCriteria` 类型为 CriteriaDto 时运行时为 null（live=[boardCriteria=triggerIf=1] 丢整组 countCriteria）；拆成非递归嵌套类后照常装载。
        /// 只出现在 `AbilityDto.boardCriteria` 的 `countCriteria` 位置；其它 36 格位置不用它。</summary>
        [Serializable]
        public class CountCriteriaDto
        {
            public int targetsAffected;
            public int friendlyUnits;
            public int enemyUnits;
            public int includeHero;
            public int includeMinions;
            public int includeSpells;
            public int includeWhispers;
            public int includeWeapons;
            public int includeRemnants;
            public int includeHeroParts;
            public int includeSelf;
            public int excludeNotSelf;
            public int excludeSimilarCards;
            public int excludeTargetted;
            public int excludeFriendlyHero;
            public int excludeEnemyHero;
            public int chosenArmy;
            public int armyFilter;
            public int keywordFilter;
            public int excludeRace;
            public int traitsFilter;
            public int conditionsFilter;
            public int excludeTrait;
            public int excludeCondition;
            public int maxTargets;
            public int targetSelectMethod;
            public int attackFilter;
            public int attackFilterOption;
            public int currentHealthFilter;
            public int currentHealthFilterOption;
            public int manaCostFilter;
            public int manaCostFilterOption;
            public int rarityFilter;
            public int rarityFilterOption;
            public int spellType;
            public string[] filterSpecificCards;
            public int[] excludeEnchantments;
            public int selectFromChooseResolution;

            /// <summary>转成共享的 CriteriaDto 视图（值拷贝；供 RuleCore.EnvActingCriteriaFromTruth / TruthCriteriaAbsent 复用唯一映射）。</summary>
            public CriteriaDto ToCriteriaDto()
            {
                return new CriteriaDto
                {
                    targetsAffected = targetsAffected,
                    friendlyUnits = friendlyUnits,
                    enemyUnits = enemyUnits,
                    includeHero = includeHero,
                    includeMinions = includeMinions,
                    includeSpells = includeSpells,
                    includeWhispers = includeWhispers,
                    includeWeapons = includeWeapons,
                    includeRemnants = includeRemnants,
                    includeHeroParts = includeHeroParts,
                    includeSelf = includeSelf,
                    excludeNotSelf = excludeNotSelf,
                    excludeSimilarCards = excludeSimilarCards,
                    excludeTargetted = excludeTargetted,
                    excludeFriendlyHero = excludeFriendlyHero,
                    excludeEnemyHero = excludeEnemyHero,
                    chosenArmy = chosenArmy,
                    armyFilter = armyFilter,
                    keywordFilter = keywordFilter,
                    excludeRace = excludeRace,
                    traitsFilter = traitsFilter,
                    conditionsFilter = conditionsFilter,
                    excludeTrait = excludeTrait,
                    excludeCondition = excludeCondition,
                    maxTargets = maxTargets,
                    targetSelectMethod = targetSelectMethod,
                    attackFilter = attackFilter,
                    attackFilterOption = attackFilterOption,
                    currentHealthFilter = currentHealthFilter,
                    currentHealthFilterOption = currentHealthFilterOption,
                    manaCostFilter = manaCostFilter,
                    manaCostFilterOption = manaCostFilterOption,
                    rarityFilter = rarityFilter,
                    rarityFilterOption = rarityFilterOption,
                    spellType = spellType,
                    filterSpecificCards = filterSpecificCards,
                    excludeEnchantments = excludeEnchantments,
                    selectFromChooseResolution = selectFromChooseResolution
                };
            }
        }

        /// <summary>原版 TargetCriteria（36 格 + 两张引用表）。字段全按 truth 的紧凑原名；缺键 = 默认值 0/null。
        /// 会话477 W8：本类也是 `AbilityDto.boardCriteria` 的声明类型，末尾追加了 BoardCriteria 自有标量；`countCriteria` 用独立的非递归 `CountCriteriaDto`（Unity JsonUtility 不装载自引用字段）。</summary>
        [Serializable]
        public class CriteriaDto
        {
            public int targetsAffected;
            public int friendlyUnits;
            public int enemyUnits;
            public int includeHero;
            public int includeMinions;
            public int includeSpells;
            public int includeWhispers;
            public int includeWeapons;
            public int includeRemnants;
            public int includeHeroParts;
            public int includeSelf;
            public int excludeNotSelf;
            public int excludeSimilarCards;
            public int excludeTargetted;
            public int excludeFriendlyHero;
            public int excludeEnemyHero;
            public int chosenArmy;
            public int armyFilter;
            public int keywordFilter;
            public int excludeRace;
            public int traitsFilter;
            public int conditionsFilter;
            public int excludeTrait;
            public int excludeCondition;
            public int maxTargets;
            public int targetSelectMethod;
            public int attackFilter;
            public int attackFilterOption;
            public int currentHealthFilter;
            public int currentHealthFilterOption;
            public int manaCostFilter;
            public int manaCostFilterOption;
            public int rarityFilter;
            public int rarityFilterOption;
            public int spellType;
            public string[] filterSpecificCards;
            public int[] excludeEnchantments;
            public int selectFromChooseResolution;
            /// <summary>🆕 会话477 · W8：原版 `BoardCriteria`（truth 里 `abilities[].boardCriteria`）的自有字段。
            /// `AbilityDto.boardCriteria` 的声明类型是本类（共享同一 DTO）；旧 DTO 没声明后四格 ⇒ JsonUtility 丢值、`playerTurn` 恒读成 0。
            /// 只在 boardCriteria 位置可能有值；acting/target/multiplier 等其它 criteria 位置恒 0，不影响既有消费者。</summary>
            public int playerTurn;
            public int countOptions;
            public int triggerIf;
            public int referenceValue;
            /// <summary>原版 `BoardCriteria.countCriteria`（`AbilityDto.boardCriteria` 位置才有；其余位置为 null）。</summary>
            public CountCriteriaDto countCriteria;
        }

        [Serializable]
        public class DamageDto
        {
            public int valueOptions;
            public int minDamage;
            public int maxDamage;
            public int damageType;
        }

        [Serializable]
        public class HealDto
        {
            public int valueOptions;
            public int minValue;
            public int maxValue;
        }

        /// <summary>原版 CardEffect（buffEffect）；字段名 = truth 紧凑导出名。</summary>
        [Serializable]
        public class BuffDto
        {
            public int triggerEnchantAnim;
            public int extrinsic;
            public int extrinsicVariable;
            public int untilEndOfTurn;
            public int untilPlayerTurnStart;
            public int untilEnemyTurnStart;
            public int untilFollowingPlayerTurnStart;
            public int untilNextAttack;
            public int buffType;
            public int trait;
            public int traitValue;
            public int newRace;
            public int meleeAttackChange;
            public int meleeAttackValueOptions;
            public int rangeAttackChange;
            public int rangeAttackValueOptions;
            public int armourChange;
            public int armourValueOptions;
            public int healthChange;
            public int healthValueOptions;
            public int costChange;
            public int costValueOptions;
            public int randomValueChange;
            public int permanentBuff;
            public int doNotStack;
            public int markOfChaosType;
            public int daemonHostType;
            public int mutationType;
            public string effectName;
            public string effectText;
            public PPtrDto enchantment;
        }

        [Serializable]
        public class PPtrDto { public int m_FileID; public long m_PathID; }

        [Serializable]
        public class SummonDto
        {
            public int isForEnemy;
            public string[] unitsToSummon;
            public int createAtPos;
            public int moveToPos;
            public int summonAllTargets;
            public int chooseCardInPlay;
            public int keepEffects;
            public int shouldRemoveFromCemetery;
        }

        [Serializable]
        public class HandBuffDto
        {
            public BuffDto cardEffect;
            public int playersAffected;
            public CriteriaDto targetCriteria;
            public int limitedUses;
            public int numberOfUses;
        }

        [Serializable]
        public class ManaBuffDto
        {
            public int manaAmount;
            public int friendlyPlayer;
            public int enemyPlayer;
            public int createMana;
            public int refillMana;
            public int untilEndOfTurn;
            public int psychicMana;
            public int plasmaMana;
            public int spiritStoneMana;
            public int faithMana;
            public int questPoints;
        }

        static Dictionary<string, CardDto> _byId;
        static bool _tried;
        static bool _failedLogged;

        public static bool IsLoaded { get { return _byId != null; } }
        public static int Count { get { return _byId == null ? 0 : _byId.Count; } }

        /// <summary>启动时读一次并缓存。失败只出声一次并让调用方走旧路；⛔ 不把缺表当空规则表继续执行。</summary>
        public static bool WarmUp()
        {
            if (_byId != null) return true;
            if (_tried) return false;
            _tried = true;
            try
            {
                var asset = Resources.Load<TextAsset>(ResourcePath);
                if (asset == null || string.IsNullOrEmpty(asset.text))
                {
                    if (!_failedLogged) { _failedLogged = true; Debug.LogError("[RuleEngine] 读不到 cards_truth 真值旁表；结构化迁移通道不会启用。"); }
                    return false;
                }
                return InstallFromJson(asset.text);
            }
            catch (Exception e)
            {
                if (!_failedLogged) { _failedLogged = true; Debug.LogError("[RuleEngine] cards_truth 真值旁表读取失败；结构化迁移通道不会启用：" + e.Message); }
                return false;
            }
        }

        /// <summary>从 JSON 文本装载并整体替换缓存（Unity 由 WarmUp 调用；无头自检直接喂同一份 Resources 文件）。</summary>
        public static bool InstallFromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            try
            {
                var dto = JsonUtility.FromJson<FileDto>(json);
                if (dto == null || dto.cards == null) return false;
                var map = new Dictionary<string, CardDto>(dto.cards.Length, StringComparer.Ordinal);
                for (int i = 0; i < dto.cards.Length; i++)
                {
                    var c = dto.cards[i];
                    if (c == null || string.IsNullOrEmpty(c.id)) continue;
                    if (!map.ContainsKey(c.id)) map.Add(c.id, c);
                }
                if (map.Count == 0) return false;
                _byId = map; _tried = true;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[RuleEngine] cards_truth 真值旁表解析失败：" + e.Message);
                return false;
            }
        }

        /// <summary>按原版 uniqueId 取原始规范化 DTO；没装表/没这张卡返回 null。只读，不改 DTO。</summary>
        public static CardDto Find(string id)
        {
            if (!WarmUp() || string.IsNullOrEmpty(id)) return null;
            CardDto c;
            return _byId.TryGetValue(id, out c) ? c : null;
        }

        /// <summary>只供无头/Editor 自检隔离缓存：正常产品路径不调用。</summary>
        public static void ResetForTest() { _byId = null; _tried = false; _failedLogged = false; }
    }
}
