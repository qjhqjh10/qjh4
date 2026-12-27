// PlayerRankDisplay.cs — 账号/个人资料「段位显示」的唯一来源（会话450 · 用户 2026-12-27 拍板）
//
// ============================ 口径 ============================
// 用户口径：**排位暂时都定为传奇（Legend，段位号 7），但留口子以后有需要再接真实数据**。
// 生产默认 = 内置来源恒返回 7；不按 `RankedData.Points` 算。账号相关段位显示全部只读这里的 `Current`：
//   · 个人资料页 `ProfileTab.BuildRanking` —— `Current Rank` / `Highest Rank` 两张卡（徽章 + 段位名 + 布局支）；
//   · 排名页 `RankedTab.BuildCenter` —— `DivisionImage` 徽章；
//   · 排位/小冲突事件窗左列 `RankedDivisionInfo.Build` —— 段位名 + 段位徽章。
// ⇒ 同一账号不会出现「资料页传奇、排名页/事件窗另算一个」的不一致。
//
// ============================ 以后怎么接真实 ============================
// 只改一处来源，UI/断言都不用动：
//   · 已有候选来源（按本地排位分 + 阈值表算；没有阈值表时仍退回 7）：
//         PlayerRankDisplay.UseRankedData();          // Provider = RankedData.DisplayDivisionNumber
//   · 或任意真实对象/委托（返回段位号 1..7；原版 7 大段位 1 Iron … 7 Legendary）：
//         PlayerRankDisplay.Provider = () => 真实对象.CurrentDivisionNumber;
//   · 回内置默认（恒传奇 7）：
//         PlayerRankDisplay.UseDefault();
// `Provider` 每次读取都重新调用（不缓存）⇒ 真实数据变了，下次 `Setup/Build` 直接反映。
// 自检/Editor 断言注入后必须在 `finally` 里 `UseDefault()`（或还原原 Provider）。
// 兼容：`ProfileTab.RankDivisionOverrideForTest` 仍保留，但它只是把测试值装进本 hook 的门面；
// 生产路径（BuildRanking 等）只读 `PlayerRankDisplay.Current`，不读任何测试字段。
using System;

namespace CardPresentation
{
    /// <summary>排位段位号的**唯一显示来源**（可注入）。默认恒传奇 7；未来接真实排位数据只换 <see cref="Provider"/>。</summary>
    public static class PlayerRankDisplay
    {
        /// <summary>传奇段位号（原版 7 大段位：1 Iron … 7 Legendary；`RankedDivisionsSO` 对应 `07-Legend`）。</summary>
        public const int LegendaryDivisionNumber = 7;

        /// <summary>当前生产默认段位号 = 7（传奇）。用户 2026-12-27：排位暂时都定为传奇。</summary>
        public const int DefaultDivisionNumber = LegendaryDivisionNumber;

        static readonly Func<int> DefaultProviderDelegate = DefaultProvider;
        static Func<int> _provider;

        static int DefaultProvider() { return DefaultDivisionNumber; }

        /// <summary>内置默认来源：恒 7。named method ⇒ 便于 <see cref="IsUsingDefault"/> 识别与日志显示。</summary>
        static int RankedDataSource() { return RankedData.DisplayDivisionNumber; }

        /// <summary>段位号来源（返回 1..7 的段位号）。`null` / 未设置 = 内置默认（恒 7）。
        /// 每次读取都重新调用，不缓存 ⇒ 真实来源的数据变了，下一次 Build 直接反映。</summary>
        public static Func<int> Provider
        {
            get { return _provider ?? DefaultProviderDelegate; }
            set { _provider = value; }
        }

        /// <summary>当前是否仍是内置默认来源（恒传奇 7）。只用于日志/自检。</summary>
        public static bool IsUsingDefault
        {
            get { return _provider == null || _provider == DefaultProviderDelegate || _provider.Method == DefaultProviderDelegate.Method; }
        }

        /// <summary>UI 该显示的段位号 —— 账号相关段位显示的唯一读口。默认 7；小于 1 的号按原版 `Math.Max(n,1)` 夹到 1。</summary>
        public static int Current
        {
            get
            {
                int n = Provider();
                return n < 1 ? 1 : n;
            }
        }

        /// <summary>当前段位号对应的段位大图名（走 `RankedDivisionInfo.DivisionArtName` 唯一那张表；默认 = `07-Legend`）。</summary>
        public static string CurrentArtName { get { return RankedDivisionInfo.DivisionArtName(Current); } }

        /// <summary>日志用：当前来源说明（内置默认 / 接入的方法名）。</summary>
        public static string SourceLabel
        {
            get
            {
                var p = _provider;
                if (p == null || IsUsingDefault) return "内置默认（排位暂时都定为传奇 7）";
                var m = p.Method;
                return (m.DeclaringType != null ? m.DeclaringType.Name + "." : "") + m.Name;
            }
        }

        /// <summary>回内置默认：段位显示恒为传奇（7）。</summary>
        public static void UseDefault() { _provider = null; }

        /// <summary>接入真实本地排位数据：段位号 = <see cref="RankedData.DisplayDivisionNumber"/>
        /// （有 `rankedRanks` 阈值表 ⇒ 按 `RankedData.Points` 算；没有表 ⇒ 仍退回 7）。
        /// ⚠️ 这是给「以后接真实」的接入点，现在生产默认**不**调用它。</summary>
        public static void UseRankedData() { _provider = RankedDataSource; }

        /// <summary>接入任意真实来源（例如 `() =&gt; 真实对象.CurrentDivisionNumber`）。传 null 等价 <see cref="UseDefault"/>。</summary>
        public static void UseProvider(Func<int> provider) { _provider = provider; }
    }
}
