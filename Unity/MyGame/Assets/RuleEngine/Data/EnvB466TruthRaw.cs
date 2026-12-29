// EnvB466TruthRaw.cs — 会话466 · B466 · 环境附魔模板 `boardCriteria` 的 cards_truth **原文**只读旁表（Data 层）
//
// 为什么单独放 Data 层（而不是 Core/EnchantmentExecutor_B466.cs）：
//   · Core 层纯度红线（`RuleEngineTest.TestCoreLayerPurity`）：`Core/*.cs` 的代码里不许直接引用
//     `UnityEngine.Resources.Load` / `TextAsset` / `JsonUtility`（只许 `UnityEngine.Debug` / `Random`）。
//   · `CardAbilitiesTruth.AbilityDto.boardCriteria` 的运行时类型是 `CriteriaDto`（36 格目标筛），而原版 `BoardCriteria`
//     是 `{playerTurn(+0x10), countCriteria(+0x18), countOptions(+0x20), triggerIf(+0x24), referenceValue(+0x28)}`
//     （`dump.cs:20128`）—— JsonUtility 按字段名映射，`CardAbilitiesTruth` 那张 DTO 读不到这五格。
//   ⇒ 本文件（Data 层）懒加载同一份 `Resources/cards_truth.json` 原文到极简强类型 DTO，只保留 B466 用到的键：
//       abilities[].trigger / boardCriteria（五格 + countCriteria 里用到的格）/ logic[].chanceOfHappening；其余键 JsonUtility 忽略。
//     `Core/EnchantmentExecutor_B466.cs` 只经 `EnvB466TruthRaw.Find(id)` 取数据（同 `CardAbilitiesTruth.Find` 的形状）。
//
// ⚠️ JsonUtility 缺键语义：JSON 里缺席的对象键 → **非 null 的全 0 对象**；缺席的数组 → null；缺席的数值 → 0（= SO 默认）。
//    例：Warp Storm truth `boardCriteria={"playerTurn":10}` ⇒ 运行时 countCriteria 非 null 全 0；Orbital truth 无 boardCriteria 键
//    ⇒ 运行时 boardCriteria 非 null 全 0。消费端须按「语义为空（全 0 + 数组空）」判，⛔ 不写 `== null` / `!= null`。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RuleEngine
{
    /// <summary>`cards_truth.json` 原文的极简只读 DTO（仅为 B466 boardCriteria 五格 + logic[].chanceOfHappening）。</summary>
    [Serializable]
    public class EnvB466TruthFileDto { public EnvB466TruthCardDto[] cards; }

    [Serializable]
    public class EnvB466TruthCardDto { public string id; public EnvB466TruthAbilityDto[] abilities; }

    [Serializable]
    public class EnvB466TruthAbilityDto { public int trigger; public EnvB466BoardDto boardCriteria; public EnvB466LogicDto[] logic; public int randomAbilityChoice; }

    [Serializable]
    public class EnvB466LogicDto { public int chosenAbility; public int chanceOfHappening; }

    [Serializable]
    public class EnvB466BoardDto { public int playerTurn; public EnvB466CritDto countCriteria; public int countOptions; public int triggerIf; public int referenceValue; }

    [Serializable]
    public class EnvB466CritDto
    {
        public int targetsAffected; public int friendlyUnits; public int enemyUnits; public int maxTargets;
        public int conditionsFilter; public int excludeCondition; public int selectFromChooseResolution;
        public string[] filterSpecificCards; public int[] excludeEnchantments;
    }

    /// <summary>`Resources/cards_truth.json` 原文的只读缓存（按卡 uniqueId 查）。Data 层唯一持有 Resources/JsonUtility 的地方。</summary>
    public static class EnvB466TruthRaw
    {
        static Dictionary<string, EnvB466TruthCardDto> _cards;
        static bool _tried;
        static bool _missingNoted;

        public static bool IsLoaded { get { return _cards != null; } }

        static void Ensure()
        {
            if (_cards != null || _tried) return;
            _tried = true;
            try
            {
                var asset = Resources.Load<TextAsset>(CardAbilitiesTruth.ResourcePath);
                if (asset == null || string.IsNullOrEmpty(asset.text))
                {
                    if (!_missingNoted) { _missingNoted = true; Debug.LogWarning("[B466-ENV-EVT] 读不到 cards_truth 原文（Data/EnvB466TruthRaw）；带 boardCriteria 的环境模板闸将出声跳过。"); }
                    return;
                }
                var file = JsonUtility.FromJson<EnvB466TruthFileDto>(asset.text);
                if (file == null || file.cards == null) return;
                var map = new Dictionary<string, EnvB466TruthCardDto>(file.cards.Length, StringComparer.Ordinal);
                for (int i = 0; i < file.cards.Length; i++)
                {
                    var c = file.cards[i];
                    if (c == null || string.IsNullOrEmpty(c.id)) continue;
                    if (!map.ContainsKey(c.id)) map.Add(c.id, c);
                }
                _cards = map;
            }
            catch (Exception e)
            {
                if (!_missingNoted) { _missingNoted = true; Debug.LogWarning("[B466-ENV-EVT] cards_truth 原文解析失败（boardCriteria 读不到）：" + e.Message); }
            }
        }

        /// <summary>按原版 uniqueId 取原文卡片 DTO；没装表/没这张卡返回 null（调用方按「判不了 ⇒ 出声不结算」处理）。</summary>
        public static EnvB466TruthCardDto Find(string id)
        {
            Ensure();
            if (_cards == null || string.IsNullOrEmpty(id)) return null;
            EnvB466TruthCardDto hit;
            return _cards.TryGetValue(id, out hit) ? hit : null;
        }

        /// <summary>只供 Editor 自检隔离缓存（与 CardAbilitiesTruth.ResetForTest 同形）。</summary>
        public static void ResetForTest() { _cards = null; _tried = false; _missingNoted = false; }
    }
}
