// LocalCollectionXp.cs — 会话453 · N-07「收藏经验飘窗数据源」切片：本地开包真发卡 → 🔶 自拟收藏 XP → 既有增量层落盘 + 原版飘窗词条
//
// ============================ 一、为什么钩在「开包入库」这一跳 ============================
//  · 原版 `PlayerDataManager.ShowGrantedXpToast(int grantedXp)` 的实参来自服务器回包 `RewardInfo.grantedXp`
//    （`RewardService.Collect` 累加）。离线没有那条回包 ⇒ `ToastNotifications.ShowGrantedXpToast` / `ShowCollectionGainXP`
//    虽然早就就绪，却没有任何生产调用方给得出「确定的 XP 数」。本文件补的就是这个数据源。
//  · 全仓现读：本地**真把卡 / 副本发进玩家库存**的批量发放 = `BoosterOpenLedger.TryOpenRealContainer` 的成功支：
//      只读校验 → 扣真实容器库存 1（落盘回读）→ 逐张 `CardProgress.AddOwned(id, rarity, +1)`（= 真发进 `Inventories.Cards` + `CardProgress` 存档）
//      → 保底计数落盘回读 → 全部确认才返回 true / cards。
//    三条路都汇到这一跳：
//      · 在售货架「已拥有 ⇒ Open」：`ShopTabPage.ClickOfferPrice → OpenOwnedOffer → OpenRealOwnedContainer → OpenBoosterPack`
//        → `BoosterPackOpenWindow.ShowOwnedContainer` → `TryTakeOwnedCards` → `TryOpenRealContainer`；
//      · 旧版已购 7 变体入口：`ShopTabPage.OpenLegacyOwnedContainer` → `ShowOwnedLegacyContainer` → 同一条 `TryTakeOwnedCards` → `TryOpenRealContainer`；
//      · 窗口非严格 `Show` 且该容器真有库存时，`Build` 里同样先调 `TryTakeOwnedCards`（有库存 ⇒ 真发卡 ⇒ 该给）。
//    ⛔ `BoosterPackOpenWindow.RollPack(Army, seed)` 是无库存时给旧样例 / 自检看的**展示用假包**，不进库存 ⇒ 不经过本文件、不给 XP。
//  · 钩子只有一处：`TryOpenRealContainer` ⑦ 成功支、所有落盘回读都确认之后。前置拒绝 / 摇表失败 / 发卡失败 / 计数失败回滚各支都不经这里
//    ⇒ 失败不给、回滚不给、一次成功开包恰好给一次。展示窗 Build / 重画 / 翻牌 / 重开同一窗都不再走账本 ⇒ 不会重复给。
//  · ⛔ 不碰网络：纯本地计算 + 既有 `SaveCenter` 落盘。
//
// ============================ 二、🔶 自己设计（非原版）：数值与口径 ============================
//  🔶 自己设计（非原版）：**收藏经验的数值**。原版这个数由服务器按 `RewardInfo.grantedXp` 下发，关服后本地无真源。
//     本地先给一个透明、可复算的规则：对**本次实际入库的每一张卡**按稀有度计分并求和：
//         common 5 · rare 10 · epic 25 · legendary 50
//     · **重复副本同样计数**：离线默认库存是「给足」全解锁口径（`CardProgress.Owned` 出厂 = 卡组上限 + 升满所需，
//       通常 > 0）⇒ 「只算第一次拥有的新卡」在默认账号上一包都不会触发；而每次 `AddOwned(+1)` 确实都让收藏多了一张副本，按张计分与真实发放量一一对账。
//     · `special` / 未知档 = 0 分（出声不静默、不猜档）：官方 `booster_tables.json` 的 11 个容器五槽递归可达卡逐张核对过，
//       只有 common / rare / epic / legendary 四档，`special` 一张都不在掉落池里。
//     · ⚠️ 这 4 个分值 + 「按张计分」是我们定的，**不是原版数值**；将来若拿到官方 grantedXp 真源，只换这一张表 / 这一跳的值，
//       下面的入账 + 飘窗管线不动。
//  🔶 自己设计（非原版）：**入账走既有增量层** `PlayerProfileState.AddLocalCollectorXp` → `CollectorXpGranted`
//     （`SaveCenter` 键 `_ours_CollectorXp`，随档持久化）⇒ `TotalCollectorXp` / `CardTierConfig.PlayerLevel` 立即把它算进去 ——
//     与原版「奖励发的 XP 进 CurrentXp」同一个位置；⛔ 不写第二套 XP 存档。
//     ⚠️ 与库存反推的升级 XP（`CardProgress.XpAward`：5 / 12 / 30，来源 = 卡牌**升级档**）不重复：开包只加拥有数、不改卡牌等级
//     ⇒ `GetTotalPlayerXPFromInventory` 不动，这一笔只在增量层。
//  🔶 自己设计（非原版）：**发放时机 = 开包事务成功的同一拍**（原版本该是服务器回包到达时）；飘窗词条 / 档位 / 格式仍走原版
//     `ToastNotifications.ShowGrantedXpToast`（词条 `MenuCollection/Toast/CollectorPoints` = `+{0} 收藏点数`，档位 `CollectionGainXP`）。
//     批处理 / 编辑模式没有活的 toast 控制器时只记账、不弹（也不会凭空 Build 控制器）—— 见 `PlayerProfileState.AddLocalCollectorXp`。
//
// ============================ 三、只读诊断 ============================
//  `LastLocalXpAwarded`（最近一笔数额）· `LastLocalXpSource`（形如 `booster-open:<容器id>`）· `LastLocalXpRule` · `LastLocalXpBreakdown`
//  （逐档张数 + 算式 + 得数）· `LastLocalXpCardIds`（实际入库的卡，按卡位顺序）· `LastGainToastShown` / `LastLevelUpToastShown` · `LastError`。
//  ⛔ 诊断只读；`ResetDiagnosticsForTest` 只给自检收尾用。
using System;
using System.Text;
using UnityEngine;
using RuleEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）：本地动作产生的收藏 XP（当前 = 真实开包入库的卡按稀有度计分）。规则 / 判据 / 诊断 → 文件头。</summary>
    public static class LocalCollectionXp
    {
        /// <summary>规则版本号（写进日志 / 诊断；改分值或口径请同时升级它）。</summary>
        public const string RuleId = "local-booster-open-rarity-v1";

        // ---- 🔶 自定分值表（不是原版数值；原版由服务器下发的 RewardInfo.grantedXp 决定，本地无真源）----
        public const int XpCommon = 5;
        public const int XpRare = 10;
        public const int XpEpic = 25;
        public const int XpLegendary = 50;
        /// <summary>`special` / 未知档：不计分（官方容器掉落池里不出现；⛔ 不猜一档）。</summary>
        public const int XpUncounted = 0;

        /// <summary>给人看的一句话规则（日志 / 报告引用；数值的唯一出处在上面四个常量）。</summary>
        public const string RuleText = "🔶 自定(非原版)：本次实际入库的每张卡按稀有度计分 — common 5 / rare 10 / epic 25 / legendary 50；重复副本照计；special/未知 = 0";

        /// <summary>一次计分的逐档明细（纯值；<see cref="Explain"/> 产出）。</summary>
        public struct Breakdown
        {
            /// <summary>本次入库的卡张数（= 传入数组长度，含重复副本与未计分档）。</summary>
            public int TotalCards;
            public int Common, Rare, Epic, Legendary;
            /// <summary>稀有度为 `special` / 未知（或卡对象为 null）而未计分的张数。</summary>
            public int Uncounted;
            /// <summary>本包收藏 XP = Common×5 + Rare×10 + Epic×25 + Legendary×50（🔶 自定）。</summary>
            public int Xp;
        }

        /// <summary>单张卡的稀有度分值（🔶 自定表）。大小写 / 两端空白不敏感；`special` / 未知 ⇒ 0。</summary>
        public static int XpForRarity(string rarity)
        {
            switch ((rarity ?? "").Trim().ToLowerInvariant())
            {
                case "common": return XpCommon;
                case "rare": return XpRare;
                case "epic": return XpEpic;
                case "legendary": return XpLegendary;
                default: return XpUncounted;
            }
        }

        /// <summary>纯函数：把「本次实际入库的卡」逐张按稀有度计分并汇总（含重复副本；不改任何状态、不弹窗）。</summary>
        public static Breakdown Explain(CardDef[] grantedCards)
        {
            var b = new Breakdown();
            if (grantedCards == null) return b;
            b.TotalCards = grantedCards.Length;
            for (int i = 0; i < grantedCards.Length; i++)
            {
                var c = grantedCards[i];
                if (c == null) { b.Uncounted++; continue; }
                switch ((c.Rarity ?? "").Trim().ToLowerInvariant())
                {
                    case "common": b.Common++; break;
                    case "rare": b.Rare++; break;
                    case "epic": b.Epic++; break;
                    case "legendary": b.Legendary++; break;
                    default: b.Uncounted++; continue;
                }
                b.Xp += XpForRarity(c.Rarity);
            }
            return b;
        }

        /// <summary>纯函数：本包应记的收藏 XP（= <see cref="Explain"/> 的 <c>Xp</c>；null / 空 ⇒ 0）。</summary>
        public static int XpForCards(CardDef[] grantedCards)
        {
            return grantedCards == null ? 0 : Explain(grantedCards).Xp;
        }

        /// <summary>把逐档明细写成一行可对账的串（日志 / 诊断用；⛔ 不是存档格式）。</summary>
        public static string Describe(Breakdown b)
        {
            var sb = new StringBuilder(160);
            sb.Append("cards=").Append(b.TotalCards);
            sb.Append(" common=").Append(b.Common);
            sb.Append(" rare=").Append(b.Rare);
            sb.Append(" epic=").Append(b.Epic);
            sb.Append(" legendary=").Append(b.Legendary);
            sb.Append(" uncounted=").Append(b.Uncounted);
            sb.Append(" xp=").Append(XpCommon).Append('*').Append(b.Common)
              .Append('+').Append(XpRare).Append('*').Append(b.Rare)
              .Append('+').Append(XpEpic).Append('*').Append(b.Epic)
              .Append('+').Append(XpLegendary).Append('*').Append(b.Legendary)
              .Append('=').Append(b.Xp);
            return sb.ToString();
        }

        // ============================================================ 只读诊断（最近一笔 / 累计）

        /// <summary>最近一笔真正记进增量层的本地收藏 XP（0 = 还没有过）。</summary>
        public static int LastLocalXpAwarded { get; private set; }
        /// <summary>最近一笔的来源（形如 `booster-open:Booster Pack Ultramarines`）。</summary>
        public static string LastLocalXpSource { get; private set; }
        /// <summary>最近一笔的来源容器 id。</summary>
        public static string LastLocalXpContainerId { get; private set; }
        /// <summary>最近一笔的规则版本号（= <see cref="RuleId"/>）。</summary>
        public static string LastLocalXpRule { get { return RuleId; } }
        /// <summary>最近一笔的逐档明细（<see cref="Describe"/> 的串）。</summary>
        public static string LastLocalXpBreakdown { get; private set; }
        /// <summary>最近一笔实际入库的卡 id（按卡位顺序，逗号分隔；重复副本重复出现）。</summary>
        public static string LastLocalXpCardIds { get; private set; }
        /// <summary>最近一笔的「+N 收藏点数」飘窗真被调用了没有（无活 toast 控制器时为 false，XP 仍已记）。</summary>
        public static bool LastGainToastShown { get; private set; }
        /// <summary>最近一笔是否同时触发了升级飘窗（被调用了没有）。</summary>
        public static bool LastLevelUpToastShown { get; private set; }
        /// <summary>最近一笔记完后的收藏等级（= <c>CardTierConfig.PlayerLevel</c> 当时的读数）。</summary>
        public static int LastLevelAfter { get; private set; }
        /// <summary>成功记过收藏 XP 的开包次数。</summary>
        public static int AwardCount { get; private set; }
        /// <summary>累计记过的本地收藏 XP。</summary>
        public static int TotalAwardedXp { get; private set; }
        /// <summary>最近一次异常（已吞掉、不影响已成功的开包事务）；null = 没有。</summary>
        public static string LastError { get; private set; }

        /// <summary>自检收尾：只清本类的诊断读数（⛔ 不动 <c>PlayerProfileState.CollectorXpGranted</c> 或存档）。</summary>
        public static void ResetDiagnosticsForTest()
        {
            LastLocalXpAwarded = 0; LastLocalXpSource = null; LastLocalXpContainerId = null; LastLocalXpBreakdown = null; LastLocalXpCardIds = null;
            LastGainToastShown = false; LastLevelUpToastShown = false; LastLevelAfter = 0; AwardCount = 0; TotalAwardedXp = 0; LastError = null;
        }

        // ============================================================ 生产唯一入口（由 BoosterOpenLedger 成功支调）

        /// <summary>🔶 自己设计（非原版）：一次**真实成功的开包入库**完成后的收藏 XP 入账 + 飘窗。
        /// <para>⛔ 只允许在 `BoosterOpenLedger.TryOpenRealContainer` 的成功支（全部落盘回读确认、无回滚）调用；
        /// 失败 / 回滚 / 仅展示的假包（`RollPack`）都不该调它。</para>
        /// <para>内部全程 try/catch：飘窗 / 记账出任何异常都只记 <see cref="LastError"/> + 出声，**绝不把异常抛回账本**（包已经真开完，不能因此让调用方以为开包失败）。</para>
        /// <param name="grantedCards">本次真正 `CardProgress.AddOwned(+1)` 的卡（`TryOpenRealContainer` 的 `out cards` / `defs`，按卡位顺序）。</param>
        /// <param name="containerId">本次消耗的真实容器 id（只进日志 / 诊断的 Source）。</param>
        /// <returns>实际记进增量层的 XP（0 = 没有可计分的卡 / 异常）。</returns></summary>
        public static int AwardForGrantedBoosterCards(CardDef[] grantedCards, string containerId)
        {
            try
            {
                Breakdown b = Explain(grantedCards);
                if (b.Xp <= 0)
                {
                    if (b.Uncounted > 0)
                        Debug.LogWarning("[LocalCollectionXp] 开包入库 " + b.TotalCards + " 张但没有可计分的卡（uncounted=" + b.Uncounted
                                       + "）⇒ 不记账、不弹：" + Describe(b) + " · 规则 " + RuleId);
                    return 0;
                }
                if (b.Uncounted > 0)
                    Debug.LogWarning("[LocalCollectionXp] 开包入库里有 " + b.Uncounted + " 张稀有度不在自定计分表（special/未知）⇒ 按 0 分计、不猜档："
                                   + Describe(b));

                bool gainShown, levelShown;
                int levelAfter = PlayerProfileState.AddLocalCollectorXp(b.Xp, true, out gainShown, out levelShown);
                string source = "booster-open:" + (containerId ?? "");

                LastLocalXpAwarded = b.Xp;
                LastLocalXpSource = source;
                LastLocalXpContainerId = containerId;
                LastLocalXpBreakdown = Describe(b);
                LastLocalXpCardIds = JoinCardIds(grantedCards);
                LastGainToastShown = gainShown;
                LastLevelUpToastShown = levelShown;
                LastLevelAfter = levelAfter;
                AwardCount++;
                TotalAwardedXp += b.Xp;

                Debug.Log("[LocalCollectionXp] 🔶 本地收藏 XP +" + b.Xp + " ← " + source + " · " + Describe(b)
                        + " · 规则 " + RuleId + "（自定分值，非原版数值）"
                        + " · 已入增量层 CollectorXpGranted=" + PlayerProfileState.CollectorXpGranted
                        + " · TotalCollectorXp=" + PlayerProfileState.TotalCollectorXp + " · 收藏等级=" + levelAfter
                        + " · 经验飘窗=" + (gainShown ? "已弹(+N)" : "未弹(无活 toast 控制器/词条缺失)")
                        + " · 升级飘窗=" + (levelShown ? "已弹" : "未弹"));
                return b.Xp;
            }
            catch (Exception e)
            {
                LastError = e.GetType().Name + "：" + e.Message;
                Debug.LogError("[LocalCollectionXp] 本地收藏 XP 发放异常（已吞掉，不影响已成功的开包事务；LastError=" + LastError + "）");
                return 0;
            }
        }

        static string JoinCardIds(CardDef[] cards)
        {
            if (cards == null || cards.Length == 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < cards.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(cards[i] != null && cards[i].Id != null ? cards[i].Id : "<null>");
            }
            return sb.ToString();
        }
    }
}
