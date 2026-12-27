// DeckFix_Assert.cs — 会话452 续 · 卡组编辑域「独立缺口补齐」断言（独立类，入口 Run()；由 DeckScene.RunCore 调用并并账）
//
// ============================ 它盯的是什么 ============================
//  A. **事件禁卡真正进构筑闸**（原版 `CardDeck.CanAddCard/CanAddHero/CanAddDefensive` + `DeckUtility.ValidateDeck`）：
//     · 改前：`DeckRuntime.IsCardBanned` 只喂卡池灰显/ban 徽标；`CanAdd/Validate` 不拦禁卡。
//     · 改后：卡池张数条按「加牌闸」（含禁卡）灰显；右键加牌 / 拖拽起手 / `UiAddCard` / `Drop` 被拒并出
//       `MenuDeck/Error/ThisCardIsBanned`；`State.Validate()`（→ `DeckRules.Validate`）含禁卡 ⇒ `InvalidDeckBannedCards`
//       ⇒ Done 文案「丢弃」、按 Done 弹 `MenuDeck/Error/InvalidDeckBannedCards`、不落盘；旧档里的禁卡**打开时不删**，玩家移除后即可保存。
//     · 作用域照原版：只在注入的 `CurrentEventData` 带禁卡表时生效；清表/无活动 ⇒ 全部放行（灭自证每组都做）。
//     · 闸序照原版：普通卡 同名/阵营/传奇总数在禁卡之前、满编在禁卡之后；英雄/防御卡的阵营闸在禁卡之后。
//  B. **异画进卡组的编辑器 UI**（真窗 `DeckEditingWindow.OpenFrom` → `DeckRuntime` → `CardDetailPopup`）：
//     · 从卡组行点开督军详情 → 真点右箭头按钮（`ArrowHit Right` 的 `WindowButton.ClickForTest`）切到异画档 → 关窗 →
//       `Update()` 尾 `TickCardWindowAltArt`（自检口直调同一私有方法）⇒ 卡组条目换成 `#HB_<id>`、标脏、行名带 `*`、落盘。
//     · `DeckRuntime.InvalidateSharedLibrary()` + `DeckLibrary.Load()`（真读临时盘上的 JSON）重开后仍为异画档；
//       再点卡组行 → 详情起手就是异画档（原版把卡组里那一条 RawCardScript 交给详情）→ 真点左箭头回原画 → 关窗对账回普通 id、星消失、可保存。
//  C. 附带：小冲突传奇总数（4）行为断言（此前只有代码无点名断言）。
//
// ============================ 红线 ============================
//  · 只读写 `MyGame/Temp/_deckfix_452_<tag>.json`（`DeckStore.OverridePath`），⛔ 不碰玩家真档；每组自设自还原、删临时档。
//  · 不启动 Unity 自检本身由主对话跑；本文件只供 `DeckScene.Run` 调。Editor 断言通过 ≠ Player 真机通过。
using System;
using System.Collections.Generic;
using System.IO;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static class DeckFix_Assert
{
    const string P = "[DeckFix452] ";
    static int _pass, _fail;
    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        try { GroupA_BannedAddBlocked(); } catch (Exception e) { Crash("A 禁卡·加牌拦截", e); }
        try { GroupB_BannedValidateAndSave(); } catch (Exception e) { Crash("B 禁卡·校验/保存拒绝与旧档", e); }
        try { GroupC_AltArtEditorUi(); } catch (Exception e) { Crash("C 异画·编辑器 UI", e); }
        try { GroupD_SkirmishLegendaryLimit(); } catch (Exception e) { Crash("D 小冲突传奇总数", e); }
        Summary();
    }

    // ==================================================================
    //  A：禁卡不可加入（右键 / 拖拽起手 / UiAddCard） + 闸序
    // ==================================================================
    static void GroupA_BannedAddBlocked()
    {
        Section("A 事件禁卡 · 加牌拦截（张数条灰 / 右键 / 拖拽 / API）与闸序");
        string keepOverride = DeckStore.OverridePath;
        var keepRet = CollectionData.PendingReturn;
        int keepEdit = CollectionData.PendingEditDeck;
        var keepNew = CollectionData.PendingNewDeck;
        var keepEvt = DeckRuntime.CurrentEventData;
        string tmpPath = TempPath("a");
        DeckEditingWindow win = null;
        try
        {
            DeckStore.OverridePath = tmpPath;
            DeckRuntime.InvalidateSharedLibrary();
            DeckRuntime.CurrentEventData = null;
            var probe = new DeckEditorState(CardDatabase.Load());
            string heroId;
            PlayerDeck full = BuildAnyValidDeck(probe, "禁卡拦截夹具", out heroId);
            CheckTrue(full != null, "（前提）夹具：从 CardDatabase 造出一副合法的 30 张卡组（督军 " + heroId + "）");
            if (full == null) return;
            var partial = full.Clone();
            int drop = Math.Min(8, partial.CardIds.Count);
            partial.CardIds.RemoveRange(partial.CardIds.Count - drop, drop);
            Check(partial.CardIds.Count, 22, "（前提）夹具 = 22/30 张（未满编 ⇒ 正常卡应该加得进，后面「加不进」不是满编挡的）");

            CollectionData.PendingNewDeck = partial; CollectionData.PendingEditDeck = -1;
            var wm = WindowsManager.EnsureHost();
            win = DeckEditingWindow.OpenFrom(wm);
            CheckTrue(win != null && win.Runtime != null, "（前提）真窗 `DeckEditingWindow.OpenFrom` 开着、带 DeckRuntime");
            if (win == null || win.Runtime == null) return;
            var rt = win.Runtime;
            CheckTrue(rt.HostWindow == win, "（前提）这台 Runtime 由宿主窗托管");
            rt.RefreshAll();

            // 找一张**当前可见、现在真的加得进**的普通卡（unit/tactic）。
            int view = -1; CardDef target = null;
            for (int i = 0; i < rt.UiPoolSlotCount; i++)
            {
                var d = rt.UiPoolCardAt(i);
                if (d == null || (d.Type != "unit" && d.Type != "tactic")) continue;
                if (rt.CheckCanAdd(d) == DeckError.None) { view = i; target = d; break; }
            }
            CheckTrue(view >= 0 && target != null, "（前提）卡池里找到一格「可见且现在加得进」的普通卡（屏位 " + view + "）");
            if (view < 0 || target == null) return;
            float sx, sy, sw, sh;
            CheckTrue(rt.UiPoolCellRect(view, out sx, out sy, out sw, out sh), "（前提）那一格的屏幕矩形在");
            float addTextGrey0 = rt.UiPoolCounterGrey(view);
            CheckTrue(addTextGrey0 >= 0f && addTextGrey0 < 0.5f, "【无活动】能加的卡 ⇒ 张数条底板不灰（实测 Grey=" + addTextGrey0.ToString("F3") + "）");

            string keyAdd = DeckRules.ThisCardIsBannedKey;
            string keyDeck = DeckRules.ErrorTextKey(DeckError.InvalidDeckBannedCards);
            string addMsg = Loc.T(keyAdd);
            Check(keyAdd, "MenuDeck/Error/ThisCardIsBanned", "词条键 = 原版加牌被拒那条 `MenuDeck/Error/ThisCardIsBanned`（判据 stringliteral 0x42CFAF0）");
            CheckTrue(!string.IsNullOrEmpty(addMsg) && addMsg != keyAdd, "本地化表取得到「加牌被拒」文案（实得「" + addMsg + "」）");

            // ---- 注入该卡被禁的事件（与 B97_MENU / B121_C3 / B141_W14 同一个写入口）----
            DeckRuntime.CurrentEventData = Event(target.Id);
            rt.RefreshAll();
            Check(rt.CheckCanAdd(target), DeckError.InvalidDeckBannedCards, "★ 禁卡：`DeckRuntime.CheckCanAdd(" + target.Id + ")` = InvalidDeckBannedCards");
            float greyBan = rt.UiPoolCounterGrey(view);
            CheckTrue(greyBan >= 0.5f, "★ 被禁 ⇒ 卡池张数条**变灰**（原版 `CanAddCard` false ⇒ 张数条灰；实测 Grey=" + greyBan.ToString("F3") + "）");

            int before = rt.State.DeckCount; bool dirty0 = rt.DeckDirty;
            bool hit = rt.UiPoolHit(sx, sy, true);      // 右键 = 加牌那条路
            CheckTrue(hit, "（路径）右键点到了那格卡（HandlePoolClick 命中）");
            Check(rt.State.DeckCount, before, "★ 右键加**被禁的卡** ⇒ 卡组张数不变（没加进去）");
            Check(rt.DeckDirty, dirty0, "★ ……而且没标脏（View/数据都未动）");
            Check(rt.UiLastSay, addMsg, "★ 右键被拒的原因 = `MenuDeck/Error/ThisCardIsBanned` 当前语档文案（实得「" + rt.UiLastSay + "」）—— 不是「已加入」");

            // 拖拽起手：原版 `CheckCardDrag` 先问同一个 CanAddCard，禁卡 ⇒ ShowError + 不起拖。
            bool began = rt.UiCardDragBeginAt(view, 40f, 0f);
            CheckTrue(!began, "★ 拖拽起手：被禁的卡**不起拖**（`UiCardDragBeginAt` 返 false）");
            CheckTrue(!rt.UiCardGhostActive, "★ ……拖影也没有出现（`UiCardGhostActive == false`）");
            CheckTrue(rt.UiLastSay != null && rt.UiLastSay.Contains(addMsg), "★ ……屏幕句含 `ThisCardIsBanned` 文案（实得「" + rt.UiLastSay + "」，前缀「拖不进去：」只进日志侧）");
            Check(rt.State.DeckCount, before, "★ ……张数仍不变");

            // API 口（UiAddCard → TryAddCard；Drop(CardDef) 同源）
            rt.UiAddCard(target);
            Check(rt.State.DeckCount, before, "★ API `UiAddCard` 加被禁卡 ⇒ 张数不变");
            Check(rt.UiLastSay, addMsg, "★ ……返回给玩家的话 = ThisCardIsBanned 文案");
            rt.Drop(target);
            Check(rt.State.DeckCount, before, "★ `Drop(CardDef)`（拖拽落点那条路）同样加不进");

            // ---- 闸序（原版 CanAdd*）：用同一台 Runtime 的 CheckCanAdd 直接问 ----
            var curHero = rt.State.Find(rt.State.Deck.WarlordId);
            CardDef otherHeroSame = null, otherHeroDiff = null, otherUnitDiff = null, anyDefence = null;
            foreach (var c in probe.Pool)
            {
                if (c == null) continue;
                if (c.Type == "hero" && c.Id != heroId)
                {
                    if (DeckRules.SameFaction(c.Faction, curHero.Faction)) { if (otherHeroSame == null) otherHeroSame = c; }
                    else if (otherHeroDiff == null) otherHeroDiff = c;
                }
                if (c.Type == "unit" && otherUnitDiff == null && !DeckRules.SameFaction(c.Faction, curHero.Faction)
                    && !DeckRules.IsNeutralFaction(c.Faction) && !DeckRules.IsNotDeckable(c) && !DeckRules.CannotAddToDeck(c)) otherUnitDiff = c;
                if (c.Type == "defence" && anyDefence == null) anyDefence = c;
            }
            // ① 英雄：别的同阵营督军平时可换（基础 None）→ 被禁 ⇒ 禁卡（先于「换」成功）
            if (otherHeroSame != null)
            {
                DeckRuntime.CurrentEventData = Event(otherHeroSame.Id); rt.RefreshAll();
                Check(rt.CheckCanAdd(otherHeroSame), DeckError.InvalidDeckBannedCards, "闸序·英雄：同阵营另一督军被禁 ⇒ InvalidDeckBannedCards（`CanAddHero` 的禁卡闸先于成功）");
                string wl0 = rt.State.Deck.WarlordId;
                rt.UiAddCard(otherHeroSame);
                Check(rt.State.Deck.WarlordId, wl0, "★ 被禁督军经 `UiAddCard` **换不上去**（WarlordId 原样）");
                Check(rt.UiLastSay, addMsg, "★ ……且提示 ThisCardIsBanned");
            }
            else Debug.Log(P + "ⓘ 池里没有第二位同阵营督军，跳过「同阵营英雄被禁」一条");

            // ② 英雄：槽里就是这张 ⇒ CopyLimit 先于禁卡（原版 CanAddHero 首闸）
            DeckRuntime.CurrentEventData = Event(curHero.Id); rt.RefreshAll();
            Check(rt.CheckCanAdd(curHero), DeckError.CopyLimitExceeded, "闸序·英雄：被禁的正是当前督军 ⇒ 仍报 CopyLimitExceeded（`CanAddHero` 先判「槽里就是这张」）");

            // ③ 英雄：异阵营被禁 ⇒ 禁卡先于阵营闸（原版 CanAddHero 的禁卡闸在 cardArmy 比较之前）
            if (otherHeroDiff != null)
            {
                DeckRuntime.CurrentEventData = Event(otherHeroDiff.Id); rt.RefreshAll();
                Check(rt.State.CanAdd(otherHeroDiff), DeckError.InvalidArmy, "（灭自证）异阵营督军的基础判定 = InvalidArmy（阵营闸确实会挡）");
                Check(rt.CheckCanAdd(otherHeroDiff), DeckError.InvalidDeckBannedCards, "闸序·英雄：异阵营督军同时被禁 ⇒ 报 InvalidDeckBannedCards（禁卡闸在阵营之前）");
            }

            // ④ 普通卡：异阵营被禁 ⇒ 仍报 InvalidArmy（CanAddCard 的阵营闸在禁卡之前）
            if (otherUnitDiff != null)
            {
                DeckRuntime.CurrentEventData = Event(otherUnitDiff.Id); rt.RefreshAll();
                Check(rt.State.CanAdd(otherUnitDiff), DeckError.InvalidArmy, "（灭自证）异阵营普通卡的基础判定 = InvalidArmy");
                Check(rt.CheckCanAdd(otherUnitDiff), DeckError.InvalidArmy, "闸序·普通卡：异阵营 + 被禁 ⇒ 仍报 InvalidArmy（阵营闸在禁卡之前）");
            }

            // ⑤ 防御卡：空槽时基础 None ⇒ 被禁 ⇒ 禁卡（原版 CanAddDefensive 在阵营前先问禁卡表）；加了不写槽
            if (anyDefence != null)
            {
                DeckRuntime.CurrentEventData = Event(anyDefence.Id); rt.RefreshAll();
                Check(rt.CheckCanAdd(anyDefence), DeckError.InvalidDeckBannedCards, "★ 防御卡被禁 ⇒ InvalidDeckBannedCards（`CanAddDefensive` 的禁卡闸）");
                rt.UiAddCard(anyDefence);
                CheckTrue(string.IsNullOrEmpty(rt.State.Deck.DefensiveId), "★ 被禁防御卡经 `UiAddCard` 加不进防御槽（DefensiveId 仍空）");
            }

            // ---- 灭自证：摘掉禁卡事件 ⇒ 同一张卡、同一 API 立刻又能加 ----
            DeckRuntime.CurrentEventData = null;
            rt.RefreshAll();
            Check(rt.CheckCanAdd(target), DeckError.None, "灭自证：摘掉禁卡事件 ⇒ `CheckCanAdd` 回到 None");
            float greyBack = rt.UiPoolCounterGrey(view);
            CheckTrue(greyBack >= 0f && greyBack < 0.5f, "灭自证：张数条恢复不灰（实测 Grey=" + greyBack.ToString("F3") + "）");
            rt.UiAddCard(target);
            Check(rt.State.DeckCount, before + 1, "灭自证：同一个 `UiAddCard` 现在真的加进去了一张（22 → 23）");
        }
        finally
        {
            DeckRuntime.CurrentEventData = keepEvt;
            if (win != null)
            {
                try { if (win.Runtime != null && win.Runtime.ModalPopupOpen) CancelPopup(win.Runtime); } catch { }
                win.CloseFromRuntime();
                UnityEngine.Object.DestroyImmediate(win.gameObject);
            }
            CollectionData.PendingReturn = keepRet;
            CollectionData.PendingEditDeck = keepEdit;
            CollectionData.PendingNewDeck = keepNew;
            DeckStore.OverridePath = keepOverride;
            DeckRuntime.InvalidateSharedLibrary();
            TryDeleteTmp(tmpPath);
        }
    }

    // ==================================================================
    //  B：禁卡 ⇒ Validate 非法 / Done 文案「丢弃」/ 保存拒绝并弹窗 / 旧档不静默删 / 移除后可存
    // ==================================================================
    static void GroupB_BannedValidateAndSave()
    {
        Section("B 事件禁卡 · 校验非法 / 保存拒绝（旧档含禁卡不静默删）");
        // 词条/号映射（同源，不是另写一份）
        Check(DeckRuntime.MenuDeckErrorNumber(DeckError.InvalidDeckBannedCards), 3, "映射：原版 `DeckError.InvalidDeckBannedCards = 3`");
        Check(DeckRules.Describe(DeckError.InvalidDeckBannedCards), "MenuDeck/Error/InvalidDeckBannedCards", "映射：Describe → 具名键 `MenuDeck/Error/InvalidDeckBannedCards`");
        CheckTrue(DeckRules.HasOfficialNamedKey(DeckError.InvalidDeckBannedCards), "映射：HasOfficialNamedKey 为真（官方 13 语言表确有）");
        Check(DeckRuntime.MenuDeckErrorKey(DeckError.InvalidDeckBannedCards), "MenuDeck/Error/InvalidDeckBannedCards", "映射：MenuDeckErrorKey 走具名族（不落 InvalidDeck 兜底）");
        Check(DeckRules.DescribeShort(DeckError.InvalidDeckBannedCards), "MenuDeck/Error/InvalidDeckBannedCards/Short", "映射：短档 = 官方 `InvalidDeckBannedCards/Short`");
        string deckMsg = Loc.T("MenuDeck/Error/InvalidDeckBannedCards");
        Check(DeckRuntime.DeckErrorText(DeckError.InvalidDeckBannedCards), deckMsg, "映射：DeckErrorText = 官方校验文案（实得「" + deckMsg + "」）");
        CheckTrue(deckMsg != "MenuDeck/Error/InvalidDeckBannedCards" && !string.IsNullOrEmpty(deckMsg), "映射：本地化表真有这条（不是键名）");

        string keepOverride = DeckStore.OverridePath;
        var keepRet = CollectionData.PendingReturn;
        int keepEdit = CollectionData.PendingEditDeck;
        var keepNew = CollectionData.PendingNewDeck;
        var keepEvt = DeckRuntime.CurrentEventData;
        string tmpPath = TempPath("b");
        DeckEditingWindow win = null;
        try
        {
            DeckStore.OverridePath = tmpPath;
            DeckRuntime.InvalidateSharedLibrary();
            DeckRuntime.CurrentEventData = null;
            var probe = new DeckEditorState(CardDatabase.Load());
            string heroId;
            PlayerDeck valid = BuildAnyValidDeck(probe, "禁卡旧档", out heroId);
            CheckTrue(valid != null, "（前提）夹具：合法 30 张卡组（" + heroId + "）");
            if (valid == null) return;
            string bannedId = valid.CardIds[0];
            CheckTrue(DeckRules.Validate(valid, id => probe.Find(id), false) == DeckError.None, "（前提）无活动时夹具卡组合法");

            // ---- 第一步：无活动 ⇒ 正常保存到临时盘（造出「旧档」）----
            CollectionData.PendingNewDeck = valid.Clone(); CollectionData.PendingEditDeck = -1;
            var wm = WindowsManager.EnsureHost();
            win = DeckEditingWindow.OpenFrom(wm);
            CheckTrue(win != null && win.Runtime != null, "（前提）真窗开出第 1 扇");
            if (win == null || win.Runtime == null) return;
            var rt = win.Runtime;
            Check(rt.UiValidateForTest(), DeckError.None, "（前提）无活动 ⇒ Validate = None");
            Check(rt.UiDoneTextForTest, Loc.T(DeckRuntime.DoneButtonKey), "（前提）合法 ⇒ Done 钮文案 = `MenuDeck/MenuButtons/Done`");
            rt.UiPressDone();
            CheckTrue(!rt.DeckDirty, "（前提）合法保存成功 ⇒ 脏标记清");
            CheckTrue(!win.IsOpen(), "（前提）保存成功 ⇒ 宿主窗关闭");
            win.CloseFromRuntime(); UnityEngine.Object.DestroyImmediate(win.gameObject); win = null; rt = null;
            DeckRuntime.InvalidateSharedLibrary();
            var disk1 = DeckLibrary.Load();
            CheckTrue(disk1.Count == 1, "（前提）临时盘上读回 1 套卡组（实得 " + disk1.Count + "）");
            var saved1 = FindDeckByName(disk1, "禁卡旧档");
            CheckTrue(saved1 != null && saved1.CardIds.Contains(bannedId), "（前提）旧档落盘、含稍后将被禁的那张 `" + bannedId + "`");

            // ---- 第二步：注入禁卡事件（「旧档」原本是在无活动时存的）→ 重新开窗读回同一份临时盘 ----
            DeckRuntime.CurrentEventData = Event(bannedId);
            var diskBefore = DeckLibrary.Load();
            var onDiskBefore = FindDeckByName(diskBefore, "禁卡旧档");
            int diskCount0 = onDiskBefore != null ? onDiskBefore.CardIds.Count : -1;
            string diskName0 = onDiskBefore != null ? onDiskBefore.Name : null;
            CollectionData.PendingNewDeck = null; CollectionData.PendingEditDeck = -1;
            win = DeckEditingWindow.OpenFrom(wm);
            CheckTrue(win != null && win.Runtime != null, "（前提）注入禁卡后重新开出编辑器（从临时盘读库）");
            if (win == null || win.Runtime == null) return;
            rt = win.Runtime;
            int beforeCount = rt.State.DeckCount;
            int haveBanned = 0;
            foreach (var id in rt.State.Deck.CardIds) if (PlayerDeck.SameCardKey(id) == PlayerDeck.SameCardKey(bannedId)) haveBanned++;
            CheckTrue(haveBanned > 0 && beforeCount == 30, "★ 旧档含禁卡：打开后编辑副本仍保留它（张数 " + beforeCount + " / 命中 " + haveBanned + "）—— **不静默删**");
            bool removedBanned = false;
            if (rt.State.LastLoadRemoved != null)
                foreach (var rc in rt.State.LastLoadRemoved) if (PlayerDeck.SameCardKey(rc.Id) == PlayerDeck.SameCardKey(bannedId)) removedBanned = true;
            CheckTrue(!removedBanned, "★ ……`LoadDeck` 的 `RemoveInvalidCards` 没摘它（原版 `TryRemoveInvalidCards` 不查 IsCardBanned）");
            Check(rt.UiValidateForTest(), DeckError.InvalidDeckBannedCards, "★ 含被禁普通卡 ⇒ `Validate` = InvalidDeckBannedCards（原版错码 3）");
            Check(rt.UiDoneTextForTest, Loc.T(DeckRuntime.DiscardButtonKey), "★ 不合法 ⇒ Done 钮文案写成 `MenuDeck/MenuButtons/Discard`（原版 UpdateDoneButton：合法 Done / 不合法 Discard）");

            // ---- 第三步：改名（标脏）→ 按 Done ⇒ 弹出禁卡错误、不落盘 ----
            int leaves0 = rt.LeaveCount;
            rt.UiCommitName("禁卡改名不该落盘");
            CheckTrue(rt.DeckDirty, "（前提）改名后标脏");
            rt.UiPressDone();
            CheckTrue(rt.ModalPopupOpen && rt.ModalPopup != null, "★ 含禁卡按 Done ⇒ 弹出模态错误窗（原版 `TrySaveDeck` ValidateDeck false ⇒ ShowPopUp）");
            var pop = rt.ModalPopup;
            if (pop != null)
            {
                Check(pop.MessageKey, "MenuDeck/Error/InvalidDeckBannedCards", "★ 弹窗正文键 = `MenuDeck/Error/InvalidDeckBannedCards`");
                Check(pop.MessageShown, deckMsg, "★ 弹窗正文画出来 = 本地化「" + deckMsg + "」（不是键名）");
            }
            CheckTrue(rt.UiLastSay != null && rt.UiLastSay.Contains(deckMsg), "★ 页脚/消息通道也念出原因（实得「" + rt.UiLastSay + "」）");
            Check(rt.LeaveCount, leaves0, "★ 被拒不关窗、不离场（`LeaveCount` 未变）");
            var diskAfterFail = DeckLibrary.Load();
            var onDiskAfterFail = FindDeckByName(diskAfterFail, "禁卡旧档");
            CheckTrue(onDiskAfterFail != null && onDiskAfterFail.Name == diskName0, "★ 盘上旧档名字没变（「禁卡改名不该落盘」没写进去）");
            Check(onDiskAfterFail != null ? onDiskAfterFail.CardIds.Count : -1, diskCount0, "★ 盘上旧档内容字节级未动（张数同）");
            CheckTrue(rt.DeckDirty, "★ ……而且仍标脏（失败不清脏，待玩家处理）");

            // 右钮 Cancel：只关弹窗，窗还在、编辑副本还在
            CheckTrue(pop != null && CancelPopup(rt), "（路径）点弹窗右钮 `MainMenu/General/Cancel`");
            CheckTrue(!rt.ModalPopupOpen, "（路径）Cancel 后弹窗关掉");
            CheckTrue(win.IsOpen(), "（路径）Cancel 后编辑器仍开着");
            Check(rt.State.DeckCount, beforeCount, "（路径）Cancel 后编辑副本没丢（还在编辑器里等玩家移除禁卡）");

            // ---- 第四步：玩家移除禁卡（编辑器里删掉那几张）→ **补回同等张数的合法卡凑满 30** → 合法 → Done 才落盘 ----
            //   ⚠️ 会话452 续修（夹具真因）：被禁的 `ASH83` 在这副里是**两张**（同名上限 2）⇒ 只移除禁卡会剩 28 张；
            //   原版/复刻经典规则要求**正好 30 张**（`ValidateDeck` 张数不符 ⇒ IncompleteDeck，我方 `TooFewCards`）⇒ 移除后 Validate=TooFewCards 是**正确产品行为**，
            //   不是移除误多删。玩家在编辑器里的真实恢复路径 = 拖走被禁牌 + 用别的合法牌补满 ⇒ 夹具照做：用真 `UiAddCard`（当前活动仍禁着 `bannedId`，其它合法卡应可加）补齐到 30。
            rt.State.Deck.CardIds.RemoveAll(x => PlayerDeck.SameCardKey(x) == PlayerDeck.SameCardKey(bannedId));
            rt.RefreshAll();
            var fillHero = probe.Find(rt.State.Deck.WarlordId);
            int fillAdded = 0;
            if (fillHero != null)
            {
                while (rt.State.DeckCount < DeckRules.ClassicCards)
                {
                    bool addedOne = false;
                    foreach (var fc in probe.Pool)
                    {
                        if (fc == null || fc.Id == bannedId) continue;
                        if (fc.Type != "unit" && fc.Type != "tactic") continue;
                        if (!DeckRules.SameFaction(fc.Faction, fillHero.Faction)) continue;
                        if (DeckRules.IsNotDeckable(fc) || DeckRules.CannotAddToDeck(fc)) continue;
                        if (rt.CheckCanAdd(fc) != DeckError.None) continue;     // 同名已满 / 被禁 / 其它闸 ⇒ 换下一张
                        int cnt0 = rt.State.DeckCount;
                        rt.UiAddCard(fc);
                        if (rt.State.DeckCount == cnt0 + 1) { addedOne = true; fillAdded++; break; }
                    }
                    if (!addedOne) break;                                   // 找不到可补的 ⇒ 下面断言自然会红，⛔ 不静默
                }
            }
            rt.RefreshAll();
            Check(rt.UiValidateForTest(), DeckError.None, "★ 移除被禁的卡、并用合法卡补回 " + haveBanned + " 张（实补 " + fillAdded + "）凑满 30 后 ⇒ Validate 回 None（移除后未补时 TooFewCards 是原版「正好 30 张」规则的正确行为）");
            Check(rt.UiDoneTextForTest, Loc.T(DeckRuntime.DoneButtonKey), "★ Done 文案回 `MenuDeck/MenuButtons/Done`（同一判据驱动）");
            rt.UiPressDone();
            CheckTrue(!rt.DeckDirty, "★ 再按 Done ⇒ 保存成功（脏清）");
            var diskFinal = DeckLibrary.Load();
            var onDiskFinal = FindDeckByName(diskFinal, "禁卡改名不该落盘");
            CheckTrue(onDiskFinal != null, "★ 落盘后的名字 = 改名后的新名（这次真存进去了）");
            bool stillHasBanned = false;
            if (onDiskFinal != null) foreach (var id in onDiskFinal.CardIds) if (PlayerDeck.SameCardKey(id) == PlayerDeck.SameCardKey(bannedId)) stillHasBanned = true;
            CheckTrue(!stillHasBanned, "★ 盘上那套卡组已不含被禁卡");
            Check(onDiskFinal != null ? onDiskFinal.CardIds.Count : -1, DeckRules.ClassicCards, "★ 移除禁卡并补回合法的牌后，盘上张数 = 30（原版经典满编）");

            // ---- 第五步（原版细节）：Validate 看督军 + cardLibrary，**不读防御卡位**；但 CanAddDefensive 会拦被禁的防御卡 ----
            win.CloseFromRuntime(); UnityEngine.Object.DestroyImmediate(win.gameObject); win = null; rt = null;
            DeckRuntime.InvalidateSharedLibrary();
            DeckRuntime.CurrentEventData = null;
            CollectionData.PendingEditDeck = -1; CollectionData.PendingNewDeck = null;
            win = DeckEditingWindow.OpenFrom(wm);
            if (win != null && win.Runtime != null)
            {
                rt = win.Runtime;
                var defSame = FindDefence(probe, rt.State.Deck.WarlordId, true);
                if (defSame != null)
                {
                    DeckRuntime.CurrentEventData = Event(defSame.Id);
                    rt.State.Deck.DefensiveId = null;
                    rt.RefreshAll();
                    Check(rt.CheckCanAdd(defSame), DeckError.InvalidDeckBannedCards, "防御卡：被禁 ⇒ `CheckCanAdd(defence)` = InvalidDeckBannedCards（CanAddDefensive 禁卡闸）");
                    rt.State.Deck.DefensiveId = defSame.Id;      // 模拟旧档已装这张被禁的防御卡（只改编辑副本，不落盘）
                    rt.RefreshAll();
                    Check(rt.UiValidateForTest(), DeckError.None, "★ 原版细节：被禁的**防御卡**不使 `Validate` 非法（`ValidateDeck` 全文不读防御卡位；照证据，不自己加规则）");
                    rt.State.Deck.DefensiveId = null; rt.RefreshAll();
                }
                // 督军被禁 ⇒ Validate 非法（先于卡表）
                DeckRuntime.CurrentEventData = Event(rt.State.Deck.WarlordId);
                rt.RefreshAll();
                Check(rt.UiValidateForTest(), DeckError.InvalidDeckBannedCards, "★ 被禁的督军 ⇒ `Validate` = InvalidDeckBannedCards（ValidateDeck 先查 hero）");
                Check(rt.UiDoneTextForTest, Loc.T(DeckRuntime.DiscardButtonKey), "★ ……Done 文案同样变「丢弃」");
            }
        }
        finally
        {
            DeckRuntime.CurrentEventData = keepEvt;
            if (win != null)
            {
                try { if (win.Runtime != null && win.Runtime.ModalPopupOpen) CancelPopup(win.Runtime); } catch { }
                win.CloseFromRuntime();
                UnityEngine.Object.DestroyImmediate(win.gameObject);
            }
            CollectionData.PendingReturn = keepRet;
            CollectionData.PendingEditDeck = keepEdit;
            CollectionData.PendingNewDeck = keepNew;
            DeckStore.OverridePath = keepOverride;
            DeckRuntime.InvalidateSharedLibrary();
            TryDeleteTmp(tmpPath);
        }
    }

    // ==================================================================
    //  C：异画进卡组 —— 编辑器真窗 UI：点行开详情 → 真点箭头 → 关窗对账 → 落盘 → 重开起手异画档 → 切回原画
    // ==================================================================
    static void GroupC_AltArtEditorUi()
    {
        Section("C 异画进卡组 · 编辑器 UI（点行开详情 / 箭头钮 / 关窗对账 / 星号 / 落盘重开 / 切回原画）");
        string keepOverride = DeckStore.OverridePath;
        var keepRet = CollectionData.PendingReturn;
        int keepEdit = CollectionData.PendingEditDeck;
        var keepNew = CollectionData.PendingNewDeck;
        var keepEvt = DeckRuntime.CurrentEventData;
        string tmpPath = TempPath("c");
        DeckEditingWindow win = null;
        try
        {
            DeckStore.OverridePath = tmpPath;
            DeckRuntime.InvalidateSharedLibrary();
            DeckRuntime.CurrentEventData = null;
            var probe = new DeckEditorState(CardDatabase.Load());

            // 七张异画都是督军（cards_engine.json alternateArts 实读）；选第一张能凑出合法 30 张的。
            string altId = null, altEntry = null, altStyle = null; PlayerDeck full = null;
            foreach (var a in CollectionWindow.AltArtCards)
            {
                var hero = probe.Find(a.CardId);
                if (hero == null || hero.Type != "hero") continue;
                string got;
                var d = BuildValidDeck(probe, a.CardId, "异画编辑器夹具", out got);
                if (d == null) continue;
                string entry = null;
                if (hero.AlternateArts != null) foreach (var s in hero.AlternateArts) if (PlayerDeck.IsAltArtEntry(s)) { entry = s; break; }
                if (entry == null) continue;
                altId = a.CardId; altEntry = entry; altStyle = a.Style; full = d; break;
            }
            CheckTrue(full != null && altId != null, "（前提）找到一位带异画款式的督军并凑出合法 30 张卡组（实得 " + altId + " / " + altEntry + " / " + altStyle + "）");
            if (full == null || altId == null) return;
            var heroDef = probe.Find(altId);
            string baseName = CardText.Name(heroDef);
            string wantStar = baseName + "*";
            Check(full.WarlordId, altId, "（前提）夹具起手是**原画**条目（WarlordId = 普通 id）");

            CollectionData.PendingNewDeck = full; CollectionData.PendingEditDeck = -1;
            var wm = WindowsManager.EnsureHost();
            win = DeckEditingWindow.OpenFrom(wm);
            CheckTrue(win != null && win.Runtime != null, "（前提）真窗开出（编辑一副尚未入库的新卡组）");
            if (win == null || win.Runtime == null) return;
            var rt = win.Runtime;
            Check(rt.UiDeckRowAt(0) != null ? rt.UiDeckRowAt(0).Id : null, altId, "（前提）卡组列表第 0 行是督军 `" + altId + "`");
            Check(rt.UiDeckRowTextForTest(0), baseName, "★ 原画档 ⇒ 行名**不带** `*`（改前：凡有异画款式的 7 位督军原画也恒带星）");

            // ---- ① 点卡组第 0 行 = 原版打开该卡详情 ----
            CheckTrue(rt.UiClickDeckRow(0), "（路径）点卡组第 0 行（真实现 `UiClickDeckRow` → StartRowDrag/EndDrag → OpenCardWindow(fromDeckRow:true)）");
            CheckTrue(rt.UiCardWindowVisible, "★ 详情窗打开（`CardDetailPopup`）");
            var cd = rt.UiCardWindowForTest;
            CheckTrue(cd != null && cd.Card != null && cd.Card.Id == altId, "（前提）详情窗展示的是 `" + altId + "`（实得 " + (cd != null && cd.Card != null ? cd.Card.Id : "null") + "）");
            if (cd == null) return;
            Check(cd.AltStyleIndex, 0, "★ 原画条目点开 ⇒ 起手在原画档（AltStyleIndex=0）");
            CheckTrue(cd.AltStyleCount >= 1, "★ 这张卡有可选异画款式（AltStyleCount=" + cd.AltStyleCount + "）");
            rt.UiTickCardWindowAltArtForTest();          // 真机每帧 Update 尾那一句：开窗期间记起点（否则关窗时不认「换过档」）
            Check(rt.LastAltArtSwapNote ?? "", "", "（前提）还开着、未关 ⇒ 尚未对账（LastAltArtSwapNote 为空）");

            // ---- ② 真点右箭头（`ArrowHit Right` 上的 WindowButton.OnClick → ChangeAltStyle(+1)）----
            var arrowR = cd.AltArrowHit("Right");
            var wbR = arrowR != null ? arrowR.GetComponent<WindowButton>() : null;
            CheckTrue(wbR != null, "★ 详情窗右箭头命中区 `ArrowHit Right` 上挂着 `WindowButton`（可点）");
            if (wbR != null) wbR.ClickForTest();
            Check(cd.AltStyleIndex, 1, "★ 点右箭头 ⇒ 切到第 1 档异画（AltStyleIndex: 0 → 1）");

            // ---- ③ 关详情窗 → 真机下一帧 Update 尾 Tick 对账 ----
            Check(rt.State.Deck.WarlordId, altId, "（时序）刚关窗、尚未 tick ⇒ 卡组条目还没换（对账在 Update 尾）");
            rt.UiCloseCardWindow();
            CheckTrue(!rt.UiCardWindowVisible, "（路径）关掉详情窗");
            CheckTrue(!rt.DeckDirty, "（时序）尚未 tick ⇒ 还没标脏");
            rt.UiTickCardWindowAltArtForTest();
            Check(rt.State.Deck.WarlordId, altEntry, "★★ 关窗后 Update 尾对账 ⇒ 督军条目换成异画条目 `" + altEntry + "`（原版 RemoveCard(原画)+TryAddCard(异画) 的等价物）");
            CheckTrue(rt.DeckDirty, "★★ 换异画标脏（未落盘，等 Done）");
            CheckTrue(rt.LastAltArtSwapNote != null && rt.LastAltArtSwapNote.StartsWith("已换：") && rt.LastAltArtSwapNote.Contains(altEntry), "★ 对账读数 LastAltArtSwapNote =「" + rt.LastAltArtSwapNote + "」");
            Check(rt.UiDeckRowTextForTest(0), wantStar, "★★ 异画条目 ⇒ 行名带 `*`（原版 `card.IsAlternateArt()` ⇒ 名字 + \"*\"；实得「" + rt.UiDeckRowTextForTest(0) + "」）");
            Check(rt.UiValidateForTest(), DeckError.None, "（前提）换成异画后仍合法（校验按原卡 `" + altId + "` 算）");

            // ---- ④ Done ⇒ 落盘；作废共享库缓存后从临时盘真读回 ----
            rt.UiPressDone();
            CheckTrue(!rt.DeckDirty, "★ Done 保存成功（脏清）");
            CheckTrue(!win.IsOpen(), "★ 保存成功 ⇒ 宿主窗关闭");
            win.CloseFromRuntime(); UnityEngine.Object.DestroyImmediate(win.gameObject); win = null; rt = null;
            DeckRuntime.InvalidateSharedLibrary();
            var disk = DeckLibrary.Load();
            var saved = disk.Count > 0 ? disk.Decks[0] : null;
            CheckTrue(saved != null && saved.WarlordId == altEntry, "★★ 临时盘 JSON 读回：WarlordId = `" + altEntry + "`（实得 " + (saved != null ? saved.WarlordId : "null") + "）");
            CheckTrue(saved != null && DeckRules.Validate(saved, id => probe.Find(id), false) == DeckError.None, "★ 盘上读回的那副仍通过 Validate（异画条目按原卡校验）");

            // ---- ⑤ 重开（新库 = 磁盘内容）：行仍带星；点行打开 ⇒ **起手就在异画档**（原版把卡组那一条交给详情）----
            CollectionData.PendingEditDeck = -1; CollectionData.PendingNewDeck = null;
            win = DeckEditingWindow.OpenFrom(wm);
            CheckTrue(win != null && win.Runtime != null, "（前提）重开真窗（`InvalidateSharedLibrary` 后从临时盘 Load）");
            if (win == null || win.Runtime == null) return;
            rt = win.Runtime;
            Check(rt.State.Deck.WarlordId, altEntry, "★ 重开后编辑副本的督军仍是异画条目（读回保真）");
            Check(rt.UiDeckRowTextForTest(0), wantStar, "★ 重开后行名仍带 `*`");
            CheckTrue(rt.UiClickDeckRow(0), "（路径）重开后点卡组第 0 行开详情");
            cd = rt.UiCardWindowForTest;
            CheckTrue(cd != null && cd.Card != null && cd.Card.Id == altId, "（前提）详情窗展示的还是同一张 `" + altId + "`");
            if (cd == null) return;
            Check(cd.AltStyleIndex, 1, "★★ 卡组里装着异画条目时点行开详情 ⇒ **起手就在第 1 档异画**（改前一律归 0 原画 ⇒ 玩家没法再切回原画）");
            rt.UiTickCardWindowAltArtForTest();          // 开窗帧：记起点 = 1

            // ---- ⑥ 真点左箭头 ⇒ 回原画档；关窗 tick ⇒ 条目回普通 id、星消失 ----
            var arrowL = cd.AltArrowHit("Left");
            var wbL = arrowL != null ? arrowL.GetComponent<WindowButton>() : null;
            CheckTrue(wbL != null, "★ 左箭头命中区 `ArrowHit Left` 上挂着 `WindowButton`（可点）");
            if (wbL != null) wbL.ClickForTest();
            Check(cd.AltStyleIndex, 0, "★ 点左箭头 ⇒ 从异画档回到原画档（1 → 0）");
            rt.UiCloseCardWindow();
            rt.UiTickCardWindowAltArtForTest();
            Check(rt.State.Deck.WarlordId, altId, "★★ 切回原画关窗后 ⇒ 督军条目换回普通 id `" + altId + "`");
            CheckTrue(rt.DeckDirty, "★★ ……标脏");
            Check(rt.UiDeckRowTextForTest(0), baseName, "★★ ……行名的 `*` 消失（原画档）");
            Check(rt.UiValidateForTest(), DeckError.None, "（前提）回原画后仍合法");
            rt.UiPressDone();
            CheckTrue(!rt.DeckDirty, "★ 回原画后 Done 保存成功");
            win.CloseFromRuntime(); UnityEngine.Object.DestroyImmediate(win.gameObject); win = null; rt = null;
            DeckRuntime.InvalidateSharedLibrary();
            var disk2 = DeckLibrary.Load();
            var saved2 = disk2.Count > 0 ? disk2.Decks[0] : null;
            CheckTrue(saved2 != null && saved2.WarlordId == altId, "★★ 临时盘读回：WarlordId 已回普通 id `" + altId + "`（实得 " + (saved2 != null ? saved2.WarlordId : "null") + "）");
        }
        finally
        {
            DeckRuntime.CurrentEventData = keepEvt;
            if (win != null)
            {
                try { if (win.Runtime != null && win.Runtime.ModalPopupOpen) CancelPopup(win.Runtime); } catch { }
                try { if (win.Runtime != null) win.Runtime.UiCloseCardWindow(); } catch { }
                win.CloseFromRuntime();
                UnityEngine.Object.DestroyImmediate(win.gameObject);
            }
            CollectionData.PendingReturn = keepRet;
            CollectionData.PendingEditDeck = keepEdit;
            CollectionData.PendingNewDeck = keepNew;
            DeckStore.OverridePath = keepOverride;
            DeckRuntime.InvalidateSharedLibrary();
            TryDeleteTmp(tmpPath);
        }
    }

    // ==================================================================
    //  D：小冲突「整副最多 4 张传奇」（原版 CanAddCard 的传奇总数闸）—— 已实现但此前无点名行为断言
    // ==================================================================
    static void GroupD_SkirmishLegendaryLimit()
    {
        Section("D 小冲突传奇总数上限 4（DeckEditorState.CanAdd / TryAdd 行为）");
        var pool = new List<CardDef>();
        pool.Add(new CardDef("FX_HERO", "FX Hero", "hero", "", "epic", "SpaceWolves", 2, 1, 20, 0, inventoryOptions: 0, showInCollectionOptions: 5));
        for (int i = 1; i <= 5; i++)
            pool.Add(new CardDef("FX_L" + i, "FX Legend " + i, "unit", "", "legendary", "SpaceWolves", 3, 3, 3, 0, inventoryOptions: 0, showInCollectionOptions: 5));
        pool.Add(new CardDef("FX_C1", "FX Common " + 1, "unit", "", "common", "SpaceWolves", 1, 1, 1, 0, inventoryOptions: 0, showInCollectionOptions: 5));

        var s = new DeckEditorState(pool);
        var hero = s.Find("FX_HERO");
        CheckTrue(hero != null, "（前提）合成卡池里的督军可取");
        if (hero == null) return;
        s.Deck.WarlordId = hero.Id; s.Deck.SetDeckArmyFromCard(hero);
        s.Deck.CardIds.Clear();
        s.Deck.GameMode = (int)RuleEngine.GameMode.Skirmish;
        CheckTrue(s.Skirmish, "（前提）`Deck.GameMode = Skirmish` ⇒ `State.Skirmish` 为真");

        for (int i = 1; i <= 4; i++)
        {
            string why;
            bool ok = s.TryAdd(s.Find("FX_L" + i), out why);
            CheckTrue(ok, "（前提）小冲突第 " + i + " 张传奇加入成功" + (ok ? "" : "（why=" + why + "）"));
        }
        Check(s.CanAdd(s.Find("FX_L5")), DeckError.LegendaryTotalExceeded, "★ 小冲突已有 4 张传奇 ⇒ 第 5 张（不同名）`CanAdd` = LegendaryTotalExceeded");
        string why5; bool added5 = s.TryAdd(s.Find("FX_L5"), out why5);
        CheckTrue(!added5, "★ 第 5 张传奇加入被拒（TryAdd=false）");
        string wantKey = "MenuDeck/Error/MaxLegendayCopiesReached";
        string wantMsg = Loc.T(wantKey);
        Check(DeckRules.Describe(DeckError.LegendaryTotalExceeded), wantKey, "映射：LegendaryTotalExceeded → 原版键 `" + wantKey + "`（官方拼写 Legenday）");
        Check(why5, wantMsg, "★ 被拒原因 = 官方文案「" + wantMsg + "」（实得「" + why5 + "」）");
        Check(s.CanAdd(s.Find("FX_C1")), DeckError.None, "（灭自证）同一副 4 张传奇的小冲突里，**非传奇**普通卡照样能加（不是别的闸在挡）");
        // 经典：无传奇总数上限（官方 Event_Description/Classic/Help = No Legendary card limit）
        s.Deck.GameMode = (int)RuleEngine.GameMode.Classic;
        Check(s.CanAdd(s.Find("FX_L5")), DeckError.None, "★ 灭自证：同一副切回**经典** ⇒ 第 5 张传奇可加（经典无传奇总数上限；说明上一条是小冲突模式专属闸）");
    }

    // ==================================================================
    //  夹具 / 工具
    // ==================================================================
    static PlayEventData Event(string bannedId)
    {
        var evt = new TestEvent();
        evt.SetBannedCards(string.IsNullOrEmpty(bannedId) ? null : new List<string> { bannedId });
        return evt;
    }

    sealed class TestEvent : PlayEventData { }

    /// <summary>从真实卡池挑一位督军凑出合法 30 张经典卡组（只读卡池数据，不落盘）。</summary>
    static PlayerDeck BuildAnyValidDeck(DeckEditorState probe, string name, out string heroId)
    {
        heroId = null;
        if (probe == null) return null;
        foreach (var c in probe.Pool)
        {
            if (c == null || c.Type != "hero") continue;
            string got;
            var d = BuildValidDeck(probe, c.Id, name, out got);
            if (d != null) { heroId = got; return d; }
        }
        return null;
    }

    static PlayerDeck BuildValidDeck(DeckEditorState probe, string heroId, string name, out string resolvedHeroId)
    {
        resolvedHeroId = null;
        if (probe == null || string.IsNullOrEmpty(heroId)) return null;
        var hero = probe.Find(heroId);
        if (hero == null || hero.Type != "hero") return null;
        var deck = new PlayerDeck { Name = name, DeckArmy = PlayerDeck.DeckArmyNeutral };
        deck.WarlordId = hero.Id; deck.SetDeckArmyFromCard(hero);
        foreach (var c in probe.Pool)
        {
            if (deck.CardIds.Count >= DeckRules.ClassicCards) break;
            if (c == null || string.IsNullOrEmpty(c.Id)) continue;
            if (c.Type != "unit" && c.Type != "tactic") continue;
            if (!DeckRules.SameFaction(c.Faction, hero.Faction)) continue;
            if (DeckRules.IsNotDeckable(c) || DeckRules.CannotAddToDeck(c)) continue;
            int cap = DeckRules.CopyLimit(c.Rarity, c.Type);
            for (int i = 0; i < cap && deck.CardIds.Count < DeckRules.ClassicCards; i++) deck.CardIds.Add(c.Id);
        }
        if (deck.CardIds.Count < DeckRules.ClassicCards) return null;
        if (DeckRules.Validate(deck, id => probe.Find(id), false) != DeckError.None) return null;
        resolvedHeroId = hero.Id;
        return deck;
    }

    static CardDef FindDefence(DeckEditorState probe, string heroId, bool sameFaction)
    {
        if (probe == null) return null;
        var hero = probe.Find(heroId);
        if (hero == null) return null;
        foreach (var c in probe.Pool)
        {
            if (c == null || c.Type != "defence") continue;
            if (DeckRules.SameFaction(c.Faction, hero.Faction) == sameFaction) return c;
        }
        return null;
    }

    static PlayerDeck FindDeckByName(DeckLibrary lib, string name)
    {
        if (lib == null || lib.Decks == null) return null;
        foreach (var d in lib.Decks) if (d != null && d.Name == name) return d;
        return null;
    }

    static bool CancelPopup(DeckRuntime rt)
    {
        var pop = rt != null ? rt.ModalPopup : null;
        if (pop == null) return false;
        var node = FindDeep(pop.transform, "ButtonRight");
        var wb = node != null ? node.GetComponentInChildren<WindowButton>(true) : null;
        if (wb == null) return false;
        wb.ClickForTest();
        return true;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindDeep(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static string TempPath(string tag)
    {
        string p = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Temp/_deckfix_452_" + tag + ".json"));
        try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)); } catch { }
        try { if (File.Exists(p)) File.Delete(p); } catch { }
        return p;
    }

    static void TryDeleteTmp(string p)
    {
        try { if (File.Exists(p)) File.Delete(p); } catch { }
        try { if (File.Exists(p + ".tmp")) File.Delete(p + ".tmp"); } catch { }
    }

    // ---- 最小断言框架（独立类；同 B116W36_Assert 口径）----
    static void Section(string title) { Debug.Log(P + "▶ " + title); }

    static void Check<T>(T actual, T expected, string msg)
    {
        bool ok = System.Collections.Generic.EqualityComparer<T>.Default.Equals(actual, expected);
        Report(ok, ok ? msg : msg + "｜实测「" + actual + "」，期望「" + expected + "」");
    }

    static void CheckTrue(bool cond, string msg) { Report(cond, msg); }

    static void Report(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log(P + "✓ " + msg); }
        else { _fail++; Debug.LogError(P + "✗ " + msg); }
    }

    static void Crash(string seg, Exception e)
    {
        _fail++;
        Debug.LogError(P + "✗ 断言段「" + seg + "」抛异常（该组其余条目没跑完）：" + e);
    }

    static void Summary()
    {
        if (_fail == 0) Debug.Log(P + "合计：" + _pass + " 通过 / 0 失败");
        else Debug.LogError(P + "合计：" + _pass + " 通过 / " + _fail + " 失败");
    }
}
