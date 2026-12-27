// DeckRuntimePartial_DeckFix452.cs — 会话452 续 · 卡组编辑缺口补齐（禁卡真拦截 / 异画行标记 / 自检读口）
//
// 🔴 为什么单开 partial：`DeckRuntime.cs` 有上千条账按行号引用；本文件的成员**全部是新增**，
//   `DeckRuntime.cs` 那边只在少数几处做最小接线（见各方法 doc 的「接线」）。
//
// 本件做两件事：
//   A. **事件禁卡真正进构筑闸**（原版 `CardDeck.CanAddCard/CanAddHero/CanAddDefensive` + `DeckUtility.ValidateDeck`）：
//      · `DeckRuntime.IsCardBanned` 原本只喂卡池灰显 / ban 徽标；现在同一张表也进「能不能加」「整副合不合法」。
//      · 闸序与两条官方文案的出处 → `RuleEngine/Core/DeckRulesBanned.cs` 文件头（逐句读自 d:/2）。
//      · 本文件只做「把 `DeckEditorState` 的基础结果叠上禁卡」+「把两条文案分到对的出口」：
//          · 加牌被拒（右键 / 拖拽 / API）⇒ `MenuDeck/Error/ThisCardIsBanned`（「你不能使用被禁止的张牌」）；
//          · 校验 / 保存被拒 ⇒ `MenuDeck/Error/InvalidDeckBannedCards`（「卡组有禁用的张牌」，原版 `DeckError=3`）。
//      · `DeckEditorState.Validate()` → `DeckRules.Validate` 的禁卡检查走 `DeckRules.ActiveBannedCardFilter`；
//        本类静态构造把它接到 `DeckRuntime.IsCardBanned`（⇒ `CurrentEventData` 为 null 时恒放行 = 原版无活动/空表档）。
//      🔶 自己设计（非原版）仅限「数据从哪来」：原版按 `deck.CustomGameModeEvent` 取当下活动；本仓没有 LiveOps 活动装载层，
//        沿用既有静态注入点 `DeckRuntime.CurrentEventData`（B97_MENU / B121_C3 / B141_W14 的同一张表）。⛔ 没有伪造任何禁卡名单。
//   B. **卡组行异画 `*` 标记按「这一行在卡组里实际是不是异画条目」判**：
//      原版 `UICardInfoItem__Initialize.c:116-119`：`if (card.IsAlternateArt()) text = 名 + "*"` —— `card` 是卡组里
//      那一条 `RawCardScript`（异画是另一张 `currentAlternateArt != null` 的资产）。复刻里条目是字符串：
//      异画条目 `#HB_x`（`PlayerDeck.IsAltArtEntry`）才该带星；原画条目（普通 id）不带。
//      改前 `RefreshDeckList` 拿 `IsAltArtCard(def)`（「这张卡有没有异画款式」的表，7 位督军）来判 ⇒ 7 位督军
//      即使装的是**原画**也恒带 `*`。`RowUsesAltArt` 改为读卡组里那一条的原始写法。
//
// ⚠️ 不改 `UpgradeAwareFilter` / 异画详情初始档（另一写手）。
using System;
using RuleEngine;

namespace CardPresentation
{
    public partial class DeckRuntime
    {
        /// <summary>把 RuleEngine 的事件禁卡委托接到本类的 `IsCardBanned`（= `CurrentEventData.IsCardBanned`）。
        /// 静态构造在类型首次被触碰时必跑一次（建窗 / 任何静态读写）⇒ `State.Validate()` 之前钩子一定在。</summary>
        static DeckRuntime()
        {
            DeckRules.ActiveBannedCardFilter = IsCardBanned;
        }

        /// <summary>「加这张卡」这条路的最终判定 = `DeckEditorState.CanAdd` 的基础结果按原版闸序叠上事件禁卡
        /// （见 `DeckRules.ApplyBannedCardGate`）。`DeckEditorState.CanAdd` 本身归另一写手，本件不改它；
        /// 产品里所有加牌出口（右键 / `Drop` / `UiAddCard` → `TryAddCard`、拖拽起手 `BeginCardDragAt`、卡池张数条
        /// `RefreshPool`）都改读这一口。</summary>
        public DeckError CheckCanAdd(CardDef def)
        {
            if (State == null) return def == null ? DeckError.UnknownCard : DeckError.NoWarlord;
            var baseErr = State.CanAdd(def);
            if (def == null) return baseErr;
            return DeckRules.ApplyBannedCardGate(baseErr, def.Type, def.Id);
        }

        /// <summary>原版「加牌被拒」的屏幕句：禁卡这一档走 `MenuDeck/Error/ThisCardIsBanned`（加牌语境），
        /// 其余档仍由 `DeckEditorState.AddErrorText` 给（同一判据，不另写）。</summary>
        string AddErrorTextFor(CardDef def)
        {
            var err = CheckCanAdd(def);
            if (err == DeckError.InvalidDeckBannedCards) return Loc.T(DeckRules.ThisCardIsBannedKey);
            return State.AddErrorText(def);
        }

        /// <summary>自检读口：加这张卡会给玩家的那句话（走真实现 `AddErrorTextFor`，⛔ 不是测试里另拼一份）。</summary>
        public string UiAddErrorTextFor(CardDef def) { return AddErrorTextFor(def); }

        /// <summary>自检读口：Done 那颗钮**此刻**的文字（`_footDoneText.Text`；没建到页脚 ⇒ null）。
        /// 原版 `UpdateDoneButton`：合法 `MenuDeck/MenuButtons/Done`、不合法 `…/Discard`（`RefreshHeader` 每拍写）。</summary>
        public string UiDoneTextForTest { get { return _footDoneText != null ? _footDoneText.Text : null; } }

        /// <summary>自检读口：卡组列表第 <paramref name="viewRow"/> 屏位那颗名字标签此刻的文本（含异画 `*`）。越界 / 未建 ⇒ null。</summary>
        public string UiDeckRowTextForTest(int viewRow)
        {
            if (viewRow < 0 || viewRow >= _deckRowName.Count || _deckRowName[viewRow] == null) return null;
            return _deckRowName[viewRow].Text;
        }

        /// <summary>自检读口：批处理没有帧循环 ⇒ 直接跑 `Update()` 尾那一句 `TickCardWindowAltArt()`（详情窗由开到关那一帧的异画对账）。
        /// 与生产帧循环调用的是**同一个私有方法**，⛔ 不是另写一份。真机上这一句由 `Update()` 每帧调（详情窗开着时记起点、关掉那一帧对账）。</summary>
        public void UiTickCardWindowAltArtForTest() { TickCardWindowAltArt(); }

        /// <summary>自检读口：本窗那扇菜单详情窗（`CardDetailPopup`，没开过 ⇒ null）。只读，⛔ 不拿它改私有状态。</summary>
        public CardDetailPopup UiCardWindowForTest { get { return _cardWindow; } }

        /// <summary>自检读口：走真实现的 `State.Validate()`（含事件禁卡；`DeckRules.ActiveBannedCardFilter` 已在静态构造接好）。</summary>
        public DeckError UiValidateForTest() { return State.Validate(); }

        /// <summary>从**卡组行**点开详情时，这张卡此刻在卡组里装的异画款式名（`CollectionWindow.AltArtCards[].Style`，如 `HammerAndBolter`）；
        /// 原画条目 / 无款式 ⇒ null（⇒ `CardDetailPopup.ResolveInitialAltIndex(null)` = 0 原画档）。
        /// 判据：原版 `UICardInfoItem` 那一行的 `CurrentCard` 是卡组里那一条 `RawCardScript`（异画对象 ⇒ `AlternateArtPanel.Initialize`
        /// 扫 `currentAlternateArt` 得到 1 基档位）；复刻的条目是字符串 `#HB_x`，对应到 `AltArtCards` 同一张卡的款式名。
        /// ⚠️ 若某行同时混装原画与异画副本（数据层允许 `CountOf` 合计），这里只要该卡键下有异画条目就返回该款式 —— 单行聚合下取异画档。</summary>
        string DeckAltStyleForCard(CardDef def)
        {
            if (def == null || !RowUsesAltArt(def)) return null;
            var arr = CollectionWindow.AltArtCards;
            if (arr != null)
                for (int k = 0; k < arr.Length; k++)
                    if (string.Equals(arr[k].CardId, def.Id, StringComparison.Ordinal)) return arr[k].Style;
            return null;
        }

        /// <summary>卡组列表这一行**实际装的条目**是不是异画（`#HB_…`）—— 原版 `card.IsAlternateArt()` 的等价物
        /// （`card` = 卡组里那一条；不是「这张卡有没有异画款式」）。</summary>
        bool RowUsesAltArt(CardDef def)
        {
            if (def == null || State == null || State.Deck == null) return false;
            var d = State.Deck;
            string key = PlayerDeck.SameCardKey(def.Id);
            if (!string.IsNullOrEmpty(d.WarlordId) && PlayerDeck.SameCardKey(d.WarlordId) == key) return PlayerDeck.IsAltArtEntry(d.WarlordId);
            if (!string.IsNullOrEmpty(d.DefensiveId) && PlayerDeck.SameCardKey(d.DefensiveId) == key) return PlayerDeck.IsAltArtEntry(d.DefensiveId);
            if (d.CardIds != null)
                foreach (var raw in d.CardIds)
                    if (!string.IsNullOrEmpty(raw) && PlayerDeck.SameCardKey(raw) == key && PlayerDeck.IsAltArtEntry(raw)) return true;
            return false;
        }
    }
}
