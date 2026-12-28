// CardDefHiddenVariantLookup.cs — 会话462 · 显式 id 查隐藏 SO 的 Core 侧钩子。
//
// 为什么单独开一个钩子、而不是改 RawCardPool：
//   · `CardDef.RawCardPool` 是**主可玩池 1,142 张**的快照 —— 它同时被 `ScanCollectionForSummon`
//     （unitsToSummon 为空时「扫整个收藏」随机取候选）使用。把隐藏变体混进 RawCardPool 会让它们
//     进入「扫收藏」随机池，污染原版「隐藏卡不进随机收藏」的语义，也会改主池基数。
//   · 原版 `summonCriteria.unitsToSummon` 是一条**显式对象引用**（PPtr 直接点名某张 RawCardScript），
//     被点名的 SO 即使是隐藏变体也照样取得到。因此这里只提供「按稳定 id 查一张隐藏变体」的兜底：
//     `MapSummonIds` 先在主池按 id 找，找不到才问这个 Provider；`ScanCollectionForSummon` 不碰它。
//   · `Data/CardDatabase` 在静态字段初始化时登记 `FindHiddenCardVariant`（Core 不反向引用 Data）。
//   · Provider 约定：null = 没有登记（探针/旧夹具）或查不到。调用方把「主池与已登记隐藏表都查不到」计为 outside，
//     与既有行为一致；没登记时外面查不到仍照旧出声。⛔ 不按名字、不按阵营猜。
namespace RuleEngine
{
    public partial class CardDef
    {
        /// <summary>隐藏 SO 变体的显式 id 查询口（由 Data/CardDatabase 登记）。返回 null = 无此隐藏变体 / 未登记。</summary>
        public static System.Func<string, CardDef> HiddenCardVariantProvider;

        /// <summary>按稳定 id 取隐藏变体；未登记 / 空 id / 查不到返回 null。只读、不改任何池。</summary>
        public static CardDef FindHiddenVariantById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var p = HiddenCardVariantProvider;
            return p != null ? p(id) : null;
        }
    }
}
