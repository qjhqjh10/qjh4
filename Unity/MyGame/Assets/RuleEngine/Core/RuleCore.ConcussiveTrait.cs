// RuleCore.ConcussiveTrait.cs — 会话496续 · trait 930（Concussive / 震荡）消费端别名统一
//
// 背景：同一个关键词在引擎里有两种键拼法——
//   · 规范键 `concussive`：TbApplyTrait（StructuredAbility_TraitBuff.cs TbTraitKeyOfNumber case 930）写 _keywords["concussive"] 与 TraitEffects 记录；
//     原版 DefinedTrait 号 930（CardDefPartial_B94B16.cs 的 trait 号表 "concussive" → 930）。
//   · 遗留键 `concussion`：卡面静态 trait（cards_engine.json 写 "Concussive"）经 CardDef.Normalize 的别名表 "concussive"→"concussion" 归一后存进 Card.Keywords；
//     效果文字 `Give … Concussive` 走 GivePayload.GiveKw 也归一成 "concussion"；旧引擎读点一直只认这个键。
// UnitState.Has(keyword) 是 _keywords 的 Ordinal 存在判定（无大小写/别名归一；残骸只读 _remnantTraits）⇒ 两种键互不命中。
//
// 修复口径（会话496续主对话裁定）：消费端统一识别两键，而不是让写入方镜像第二份状态。
//   · 本文件只提供唯一判定口 HasConcussiveTrait(UnitState)：任一键存在即为真；对 null 安全。
//   · 两个行为消费点原地改为调用它：RuleCore.cs 主攻击震荡（DeclareAttack，约 :7459）与 ApplyConcussionOnAttackDamage 反击口（约 :17614）。
//   · 写入方不变：TbApplyTrait 只写规范键 concussive（B497 仍断言旧键 concussion 不出现在施加面）；静态卡 / 旧存档 / Give 载荷继续写遗留键 concussion，照旧生效。
//   · 只读：不 AddKeyword / 不 RemoveKeyword / 不写记录、不碰 RNG、不改计数；两键并存也只算一个「有 Concussive」的布尔事实，眩晕施加仍由调用点原有的 !IsStunned 闸把成一次。
//   · ⚠️ 源码形状（Unity 权威全量 2026-12-31 反馈后订正）：函数体**直接写字面量实参** `u.Has("concussion")` / `u.Has("concussive")`，
//     ⛔ 不要改成自定义名常量或别名表间接取值。`RuleEngineTest` 的静态检查 A1337「Implemented 每词要有判据落点」里的 KeywordSiteScan
//     只认「字面量出现在取值语法位」或「与词同名常量标识符」；曾用自定义名常量 ConcussiveLegacyKey 时 A1337 找不到 `concussion` 落点
//     （全量 17366/17368）。这里两个字面量是有意留给 A1337 的判据落点，行为与常量版逐字等价；自定义名常量已删，避免再被误用。

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>
        /// **这个单位当前带不带 Concussive（震荡）** —— 攻击眩晕的唯一判定口（原版 `CardScript.ResolveDamageDealt` `HasCurrentTrait(actingCard, 0x3a2)` 的两个落点共用）。
        /// 两键任一存在即真（见 UnitState.Has：按存在判、残骸走 _remnantTraits；不读层数）。
        /// ⚠️ 下面 `"concussion"` / `"concussive"` 必须保持字面量实参：既是判定口，也是 A1337 KeywordSiteScan 认的 `concussion` 判据落点（自定义名常量不算；缘由见文件头）。
        /// ⛔ 别在调用点再写第二份裸 Has —— 两个行为消费点统一走本方法。
        /// </summary>
        public static bool HasConcussiveTrait(UnitState u)
        {
            if (u == null) return false;
            return u.Has("concussion") || u.Has("concussive");
        }
    }
}
