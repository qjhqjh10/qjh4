// StructuredChoiceS0Map.cs — `Core/StructuredChoice_S0Offered.cs` 的 **Unity 装载半页**（Data 层）
//
// 🔴 与 `Data/RelatedCardMap.cs` / `Data/TalentCardMap.cs` 同一先例：`Core/` 不许碰 UnityEngine.Resources / JsonUtility
//   （`Editor/RuleEngineTest.cs` 的 `TestCoreLayerPurity` 源文扫描盯着 `Core/*.cs`），装载放 Data 的 partial 实现半边。
//   `Core/StructuredChoice_S0Offered.cs` 里 `static partial void LoadFromUnity();` 只在本文件存在时才有实现；
//   离屏 ownerprobe 若不编本文件 ⇒ 声明与调用一起抹掉 ⇒ 模型保持「未装载」（由显式 `Generate(ctx, file, …)` /
//   `InstallDecoded(file)` 驱动）；Unity 里本文件在 ⇒ 第一次 `TryGenerate` / `IsInstalled` 时懒装一次。
//
// 数据：`Assets/RuleEngine/Resources/choice_definition_s0.json`（会话511 d1s0 只读导出；本半页只读、不重写资源）。
//   只解 `schema / version / cards[].{id,name,targetsAffected,maxTargets,filterSpecificCards[].resolvedId}`；
//   其余列（options 载荷、36 格其它值）由 JsonUtility 忽略，S1 offered 模型不读。
//   ⛔ 不改任何旧 Resources / 旧 owner / 旧行为；本文件只被新模型懒调用，旧路径零调用点。
using System;
using UnityEngine;

namespace RuleEngine
{
    public static partial class StructuredChoiceS0Offered
    {
        /// <summary>`Resources` 路径（无扩展名）。</summary>
        public const string ResourcePath = "choice_definition_s0";

        static bool _loadTried;

        /// <summary>懒装一次；失败不重试（保持未装载 ⇒ 模型返回 `TableNotLoaded` 零 RNG，由调用方决定走旧路）。</summary>
        static partial void LoadFromUnity()
        {
            if (_loadTried) return;
            _loadTried = true;
            try
            {
                TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
                if (asset == null || string.IsNullOrEmpty(asset.text))
                {
                    Debug.LogWarning("[D1-S0] Resources/" + ResourcePath + ".json 没载到 ⇒ offered 模型保持未装载（不预报、零 RNG）。");
                    return;
                }
                ChoiceS0FileDef dto = JsonUtility.FromJson<ChoiceS0FileDef>(asset.text);
                if (!InstallDecoded(dto))
                {
                    Debug.LogWarning("[D1-S0] Resources/" + ResourcePath + ".json schema/version/cards 不符（要 " + Schema + " v" + SchemaVersion + "）⇒ 拒收不预报。");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[D1-S0] Resources/" + ResourcePath + ".json 解码失败：" + e.Message + " ⇒ offered 模型保持未装载。");
            }
        }
    }
}
