// DeckRulesBanned.cs — 会话452 续 · 禁卡（事件禁牌表）进构筑规则 —— RuleEngine 侧的唯一钩子与闸序
//
// ============================ 原版判据（逐句读自 d:/2，⛔ 不是猜的）============================
//  ① `decomp_full/CardDeck__CanAddCard.c`（普通卡）：
//       … 阵营闸 → 同名上限闸(`GetMaxCopiesInDeck` → MaxCopiesReached) → 持有度闸 → 传奇总数闸 →
//       `CustomGameModeEvent != null && GetBaseData().IsCardBanned(card)` ⇒ 错误串 `MenuDeck/Error/ThisCardIsBanned`
//       → 最后才是 `EmptySlotsCount() > 0`（卡组已满 ⇒ `MenuDeck/Tip/DeckFull`）。
//     ⇒ **可加入**：被禁的普通卡**加不进**，且横幅/`out msg` 是 `ThisCardIsBanned`（「你不能使用被禁止的张牌」）；
//       闸序上它排在「同名 / 持有 / 阵营 / 传奇总数」**之后**、排在「卡组已满」**之前**。
//  ② `decomp_full/CardDeck__CanAddHero.c` / `CardDeck__CanAddDefensive.c`：
//       槽里就是这张(1 张上限) → 持有度 → **`CustomGameModeEvent != null && IsCardBanned(card)` ⇒ `ThisCardIsBanned`** →
//       阵营不合 ⇒ `InvalidArmy`。
//     ⇒ 禁掉的督军 / 防御卡同样**加不进（也换不上去）**；它排在阵营闸**之前**（被禁的异阵营英雄报的是禁卡）。
//  ③ `decomp_full/DeckUtility__ValidateDeck.c` + `DeckUtility__ValidateDeckCards.c`：
//       hero 类型/阵营合法 → `CustomGameModeEvent != null` 时先 `IsCardBanned(deckHero)` ⇒ `DeckError=3`
//       (`InvalidDeckBannedCards`)；逐张卡：类型 → 准入 → 阵营 → **`IsCardBanned(card)` ⇒ 3** → 同名上限；
//       最后张数不对 ⇒ 5。`TrySaveDeck.c:80` 与 `UpdateDoneButton.c:24` 用的都是这一个 `ValidateDeck`。
//     ⇒ **校验**：含被禁的督军或普通卡的卡组**不合法** ⇒ `Done` 灯灭/按钮写「丢弃」，按 `Done`/`ESC` 弹
//       `MenuDeck/Error/InvalidDeckBannedCards`（「卡组有禁用的张牌」），**不落盘**（不进 `UploadDeck`）。
//     ⚠️ 原版 `ValidateDeck` 全文**不读防御卡位**（`+0x48`）；`TryRemoveInvalidCards.c` 也**不摘禁卡**（只看类型/
//       准入/阵营/同名/IsHidden）⇒ 旧档里带着被禁的防御卡/普通卡**打开时原样留着**（不静默删），由校验挡保存，
//        玩家自己删掉/换掉后才能存。本文件的 `Validate` 补丁照这个口径：**只查督军与 cardLibrary，不查防御卡**。
//  ④ 作用域：`CardDeck.CustomGameModeEvent` = `LiveOpsManager.GetHandler<GameModes>().GetActiveEvent(deck.gameMode)`
//     ⇒ 禁卡表是**每个模式当下在跑的那个活动**自己的（`PlayEventData.bannedCards: BannedCardsSO` →
//        `OnAfterRead` 填 `bannedCardsCache`）；**没有活动**(null)或缓存 null ⇒ `IsCardBanned` 恒 false（放行）。
//     ⇒ ⛔ 不是全模式永久禁卡，也不是稀有度/卡框（`CardArt.DisplayTierFor` 的 T4 显示框与禁卡状态无关）。
//
// ============================ 复刻侧怎么接（🔶 自己设计仅限「数据从哪来」）============================
//  本仓没有 LiveOps 活动装载层；`Shell/PlayEvent.cs` 已复刻 `PlayEventData.IsCardBanned` / `SetBannedCards`，
//  `DeckRuntime.CurrentEventData` 是既有注入点（B97_MENU / B121_C3 / B141_W14 已用它点亮徽标）。
//  ⇒ 这里只留一个静态委托 `ActiveBannedCardFilter`；`DeckRuntime` 静态构造时把它接到 `DeckRuntime.IsCardBanned`
//    （= `CurrentEventData != null && CurrentEventData.IsCardBanned(id)`）。委托为 null 或事件为 null ⇒ 全部放行
//    （= 原版无活动/空表那一档，既有断言零变化）。
//  ⇒ 禁卡是否生效**只由这张事件表决定**；本文件不编造任何禁卡名单。
// ============================================================================================
using System;

namespace RuleEngine
{
    public static partial class DeckRules
    {
        /// <summary>当前生效的事件禁卡表（`id → 是否被禁`）。由 `DeckRuntime` 静态构造接到 `IsCardBanned`；
        /// `null` ⇒ 无活动 ⇒ 恒放行。⛔ 不要在这里硬编码卡号。</summary>
        public static Func<string, bool> ActiveBannedCardFilter;

        /// <summary>原版 `CardDeck.CanAddCard` / `CanAddHero` / `CanAddDefensive` 的禁卡消息键
        /// （`DAT_1842cfaf0` → `stringliteral.json` = `MenuDeck/Error/ThisCardIsBanned`；
        /// 官方 13 语言表 en `You can't use banned cards` / zh `你不能使用被禁止的张牌`）。
        /// ⚠️ 与校验用的 `MenuDeck/Error/InvalidDeckBannedCards`（「卡组有禁用的张牌」）是**两条**官方词条，⛔ 别混。</summary>
        public const string ThisCardIsBannedKey = TermPrefix + "ThisCardIsBanned";

        /// <summary>这张卡（卡池里的原卡 id；异画条目先经 `ResolveEntry` 归回原卡）是否被**当前活动**禁掉。
        /// = 原版 `PlayEventData.IsCardBanned(card)` 在本仓的那一跳；无活动/空表 ⇒ false。</summary>
        public static bool IsBannedInActiveEvent(string cardId)
        {
            var f = ActiveBannedCardFilter;
            if (f == null || string.IsNullOrEmpty(cardId)) return false;
            return f(cardId);
        }

        /// <summary>「加一张」这条路的禁卡闸 —— 把 `DeckEditorState.CanAdd`（`CardPresentation` 侧，原版 `CanAdd*` 的复刻）
        /// 算出来的基础结果按**原版的闸序**叠上禁卡判断。
        /// <para>闸序依据（本文件头 ① / ②）：</para>
        /// <list type="bullet">
        /// <item>基础结果 `None` ⇒ 放行到禁卡闸 ⇒ 被禁则 `InvalidDeckBannedCards`（调用方按「加牌」语境出 `ThisCardIsBanned`）。</item>
        /// <item>`TooManyCards`（= 原版最后一道 `EmptySlotsCount` 的「卡组已满」）⇒ 原版禁卡闸排在它**之前** ⇒ 被禁时改报禁卡。</item>
        /// <item>`CopyLimitExceeded` / `LegendaryTotalExceeded` / `InvalidCard` / `EffectOnlyCard` ⇒ 原版这些闸都在禁卡**之前** ⇒ 原样保留。</item>
        /// <item>`InvalidArmy`：普通卡的阵营闸在禁卡之前 ⇒ 保留；督军/防御卡的阵营闸在禁卡**之后** ⇒ 被禁时改报禁卡。</item>
        /// </list>
        /// <para>⛔ 其余基础错误（`UnknownCard` 等我们自己的形状）一律不动。</para></summary>
        public static DeckError ApplyBannedCardGate(DeckError addResult, string cardType, string cardId)
        {
            if (!IsBannedInActiveEvent(cardId)) return addResult;
            if (addResult == DeckError.None) return DeckError.InvalidDeckBannedCards;
            if (addResult == DeckError.TooManyCards) return DeckError.InvalidDeckBannedCards;   // 只有普通卡这条链会产出它（原版 EmptySlotsCount 在禁卡闸之后）
            if (addResult == DeckError.InvalidArmy && (cardType == "hero" || cardType == "defence"))
                return DeckError.InvalidDeckBannedCards;                                       // CanAddHero/CanAddDefensive：禁卡闸先于阵营闸
            return addResult;
        }
    }
}
