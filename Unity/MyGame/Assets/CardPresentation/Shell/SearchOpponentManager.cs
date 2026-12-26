// SearchOpponentManager.cs — **常驻**的「找对手」推进器（类名照原版 `SearchOpponentManager`）
//
// ============================ 为什么要有这一件（出处逐条）============================
// 🔴 **原版判据（2026-10-22 现读 `d:/2/tools/decomp_full/`）**：
//   · `SearchingOpponentWindow__*.c` 只有 ctor / CancelButtonClick / CancelMatchMatchmaking / Close /
//     OnEnable / OnDisable / Open / OpponentFound —— **没有 `Update`** ⇒ 那扇窗只负责显示。
//   · 等待与超时在**常驻 manager 的协程**上：`SearchOpponentManager.__c__DisplayClass21_0___SearchOpponent_b__0.c:114/146`
//     起 `WaitForHumanOpponent`；`SearchOpponentManager._WaitForHumanOpponent_d__35__MoveNext.c:159`
//     （`WaitForSeconds` 循环）→ `:219 ChangeToBotBattle`；取消 = `SearchOpponentManager__CancelBattleSearch.c:12`
//     `StopCoroutine(manager)`。
//   ⇒ **窗 active 与否都不影响等待**。
//
// 🔴 我们原来的形状是反的：推进挂在**窗**上（`LiveOpsEventWindow.Update → TickSearch`）⇒
//   2026-10-22 真机缺陷：排位窗点 `Battle!` → 开全屏 `SearchingOpponentWindow` →
//   `WindowsManager.OpenWindow` 的全屏支 `HideAllWindows()`（`Shell/WindowsManager.cs` 的 `OpenWindow`）
//   → `GameWindow.Hide()` 把排位窗整棵 `SetActive(false)` ⇒ Unity **不再给它派 `Update`**
//   ⇒ `SecondsLeft` 冻在 12，等多久都不开打（诊断全文 → `资料/普查产出_1022/W64_排位匹配卡死诊断.md`）。
//
// ⇒ 本类 = 原版那个 manager 的等价物：**每一帧推一次「当前正在搜索」的那一份 `SearchingMatchPopup`**，
//   与任何窗口的 active 状态无关。**窗只负责显示**。
//
// ============================ 单一驱动（⛔ 不许一帧推两次）============================
//   · **注册/注销**只有一处判据 = `SearchingMatchPopup.SyncTicker()`：`_waiting` 为真且
//     `HostDrivesItself == false` ⇒ 注册（`Begin`），否则注销（`End`）。
//   · `LiveOpsEventWindow` **不再有自己的 `Update`**（原来那句 `Update → TickSearch` 已删）⇒
//     排位 / 遭遇战两扇的 12 秒只由这里推。`LiveOpsEventWindow.TickSearch` **留给自检直调**。
//   · 练习窗（`PracticeModePopup`）**仍然自己 `Update → TickSearch`**（它的宿主不会被全屏窗藏起来），
//     它的 `SearchingMatchPopup` 因此**不注册**到这里（`Attach(..., hostDrivesItself: true)`）——
//     否则一帧推两次，12 秒会变成 6 秒。
using UnityEngine;

namespace CardPresentation
{
    /// <summary>常驻的「找对手」推进器。**不挂在任何窗口上** —— 窗口关掉/藏起来它照常每帧推。</summary>
    public class SearchOpponentManager : MonoBehaviour
    {
        static SearchOpponentManager _inst;

        /// <summary>当前正在搜索的那一份（= 原版 manager 手里那一局）。`null` = 没有在搜。</summary>
        SearchingMatchPopup _active;

        /// <summary>常驻宿主那一台（自检读；**不要**拿它开窗）。</summary>
        public static SearchOpponentManager Instance { get { return _inst; } }

        /// <summary>现在手里有没有一份（自检用 —— 「取消之后没有残留」就是断它）。</summary>
        public static bool HasActive { get { return _inst != null && _inst._active != null; } }

        /// <summary>这一份现在是不是由本 ticker 在推（自检用；断「注册生效」与「注销干净」两向）。</summary>
        public static bool IsDriving(SearchingMatchPopup popup)
        {
            return popup != null && _inst != null && _inst._active == popup;
        }

        /// <summary>幂等建宿主（**没建就现建**）。挂在 <paramref name="parent"/> 下；传 null 时建在场景根。
        /// 🔴 **编辑模式（自检）不跑 `Awake`** ⇒ 这里必须**显式登记 `_inst`**（同 `WindowsManager.EnsureHost` 的先例：
        /// 不显式登记的话，再调一次会又建一台，而且 `Instance` 一直是 null）。</summary>
        public static SearchOpponentManager Ensure(Transform parent = null)
        {
            if (_inst != null) return _inst;
            var go = new GameObject("SearchOpponentManager");
            if (parent != null) go.transform.SetParent(parent, false);
            var m = go.AddComponent<SearchOpponentManager>();
            _inst = m;
            Debug.Log("[Searching] 现建常驻推进器 `SearchOpponentManager`（原版同名类：等待/超时在常驻 manager 上，窗只显示）"
                    + (parent != null ? "，挂在 `" + parent.name + "` 下" : "（场上没有 `WindowsManager` ⇒ 建在场景根）"));
            return m;
        }

        /// <summary>**注册**：从这一刻起由本 ticker 每帧推它 —— 原版 `StartCoroutine(WaitForHumanOpponent)` 的等价物。
        /// 只由 `SearchingMatchPopup.SyncTicker()` 调（`BeginSearch` / `BeginNetWait` 那条路）。</summary>
        public static bool Begin(SearchingMatchPopup popup)
        {
            if (popup == null) return false;
            var m = Ensure(WindowsManager.Instance != null ? WindowsManager.Instance.transform : null);
            if (m == null) return false;                 // `AddComponent` 失败只可能是引擎级故障；不静默（下面那台会一直不推）
            var prev = m._active;
            if (prev != null && prev != popup)
            {
                // 原版同一时刻只有一局。两向都如实说出来 —— 静默顶替会让「12 秒不推进」无从分辨。
                if (prev.IsWaiting)
                    Debug.LogWarning("[Searching] 又有一份搜索要注册，而上一份**还在等**（`" + prev.name + "`）—— "
                                   + "原版同一时刻只有一局；照「后来者顶替」处理（上一份从此不再被推）");
                else
                    Debug.Log("[Searching] 上一份搜索已经不在等（`" + prev.name + "`）⇒ 换成新的一份 `" + popup.name + "`");
            }
            m._active = popup;
            return true;
        }

        /// <summary>**注销**：不再推这一份（原版 `CancelBattleSearch → StopCoroutine` 的等价物）。
        /// ⚠️ 只摘注册，**不动** `Searching`/`SecondsLeft` —— 要清状态请走 `SearchingMatchPopup.AbortSearch()`。</summary>
        public static void End(SearchingMatchPopup popup)
        {
            if (_inst == null) return;
            if (popup == null) { _inst._active = null; return; }
            if (_inst._active != popup) return;          // 不是它（可能是更新的那一份）⇒ 不许顺手清掉别人
            _inst._active = null;
        }

        /// <summary>推一帧（**静态口**）：自检用 —— 批处理下没有帧循环。生产那一跳是 `Update → Tick`。
        /// ⚠️ 这是**生产同一条**推进路径（`Tick` 就是 `Update` 每帧调的同一个方法），不是另开一条。</summary>
        public static void Advance(float dt)
        {
            if (_inst != null) _inst.Tick(dt);
        }

        /// <summary>推一帧。**生产**由 `Update` 每帧调一次；自检走静态口 <see cref="Advance"/>。</summary>
        public void Tick(float dt)
        {
            var p = _active;
            if (p == null) { _active = null; return; }   // 已销毁（Unity 假 null）⇒ 当场摘掉，别每帧空转
            p.Tick(dt);
            // `Tick` 里可能把自己注销掉（等满 ⇒ `Hide` ⇒ `End`；取消 ⇒ `AbortSearch` ⇒ `End`）⇒ 这里不再碰 `_active`。
        }

        void Update() { Tick(Time.deltaTime); }

        void Awake()
        {
            // 与 `WindowsManager.Awake` 同形：重了就让后来者自毁（正常只有一台）
            if (_inst != null && _inst != this) { Destroy(gameObject); return; }
            _inst = this;
        }

        void OnDestroy() { if (_inst == this) _inst = null; }
    }

    /// <summary>🆕 会话447：General 页 **Disable Bots**（`SettingsWindow.GeneralFlags.DisableBots`）的消费判据 ——
    /// 原版 `GameStaticData.noBotsModeOn`（+0xeb）在匹配链上的**全部**读取点，逐条静态取证后收在这一份纯函数里。
    ///
    /// <para>🔴 **原版真值**（`d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/` + `d:/2/tools/decomp_full/`）：
    /// <list type="bullet">
    /// <item>`Everguild/MatchMakerManager.cs:438-464 ChangeToBotBattle`：`modTools.CantMatchWithBots || GameStaticData.noBotsModeOn`
    ///   时，**只有 `playMode == Classic &amp;&amp; !GameModes.IsHuman`** 还允许转 bot（`goto IL_0099`）；其余一律
    ///   `CustomDebug.Log("Trying to change to bot battle but NO BOTS MODE ON")` 后 **return**（不 `ShowLoading`、不换房）。
    ///   也就是说 **Classic 且 IsHuman=false 时 Disable Bots 并不拦 bot** —— 不能一刀切。</item>
    /// <item>`SearchOpponentManager.cs:1518-1568 GetTimeToWaitForOpponent` 与 `:189-450 _WaitForHumanOpponent_d__35.MoveNext`：
    ///   ① `!CanMatchWithHumans(matchData)` ⇒ **12.0f**（Classic 且 `!IsHuman`）；
    ///   ② 否则 `modTools.CantMatchWithBots || noBotsModeOn` ⇒ **100000f 秒**（不是立刻取消，也不是 12 秒）；
    ///   ③ 否则才走 `FeatureConfig.GetMatchmakingWaitingTime`（远端配置）。</item>
    /// <item>`WaitForHumanOpponent.MoveNext` 等满（`:333` 起）：`noBotsModeOn`（或 modTools）时，若
    ///   `CanMatchWithHumans(matchData)` 为真 ⇒ 打 `Couldn't find a human opponent and no bots mode is on`，
    ///   调 `OnError(LocalizationManager.GetTranslation("MainMenu/MatchMaking/noPlayers"))`，**不调 `ChangeToBotBattle`**；
    ///   为假（Classic 且 `!IsHuman`）⇒ 照旧 `ChangeToBotBattle` → `FinishedLeavingBattleSearchRoom → StartBotBattle`。</item>
    /// <item>`SearchOpponentManager.cs:69`（`_SearchOpponent_b__0`）：`noBotsModeOn` 只是让「不搜索直接打 bot」
    ///   那条 `FeatureConfig.ShouldMatchBotWithoutSearch` 捷径**不成立**，落到「`MoveToBattleRoom` 找真人 + 起
    ///   `WaitForHumanOpponent`」；复刻本仓没有 `ShouldMatchBotWithoutSearch` 捷径（本来就先等），无需另改。</item>
    /// <item>`SearchOpponentManager._WaitForHumanOpponent_d__35.MoveNext` 的 `OnError("MainMenu/MatchMaking/noPlayers")`
    ///   落到 `Everguild/MatchMakerManager.cs:518+ MatchMakingError(errorText)`：`WindowsManager.ShowPopUp(errorText, …单钮…)`，
    ///   钮文案 = 序列化字段 `SubmitButton`（`assetripper_out/ExportedProject/Assets/Data/Scenes/Intro.unity` &amp;385：
    ///   `mTerm: MainMenu/General/OK`）、`searchState = inactive`、`OnSearchCancelled`。文案由官方 13 语言表给出
    ///   （`Resources/official_loc_13lang.json` 的 `MainMenu/MatchMaking/noPlayers`；英：`Matchmaking Failed.\nYou can turn "Disable Bots" off on the settings to match against a bot.` ·
    ///   官方 zh：`匹配失败。`）—— 本类不抄文案，只留键名。</item>
    /// </list></para>
    ///
    /// <para>⚠️ **复刻仓边界**：本仓没有 `ModTools.CantMatchWithBots` / 远端 `FeatureConfig` 定时；`IsHuman` 读既有
    /// `GameModesHandler.RankedSharedData.isHuman`（原版 `GameModes.IsHuman`）。离线没有 P3 服务器共享数据回包时该格
    /// 保持默认 `false` ⇒ 排位（Classic）走的是原版「Classic 且 !IsHuman 仍允许 bot」那一支；小冲突（Skirmish，非 Classic）
    /// 永远 `CanMatchWithHumans = true` ⇒ Disable Bots 开着一律不转 bot。练习（`OfflinePractice`）走原版 `StartMatch`
    /// 直连 bot，根本不读 `noBotsModeOn` ⇒ 不在本策略内。</para>
    /// </summary>
    public static class SearchFallbackPolicy
    {
        /// <summary>原版 `GetTimeToWaitForOpponent` / `_WaitForHumanOpponent_d__35.MoveNext` 在 `noBotsModeOn` 那一支的等待秒数（`100000f`）。</summary>
        public const float NoBotsWaitSeconds = 100000f;

        /// <summary>等满之后该做什么（= 原版 `_WaitForHumanOpponent_d__35.MoveNext` 的末段分叉）。</summary>
        public enum WaitExpiryAction
        {
            /// <summary>`ChangeToBotBattle` → `FinishedLeavingBattleSearchRoom` → `StartBotBattle`（复刻 = `OnSearchDone`）。</summary>
            BotFallback = 0,
            /// <summary>`OnError(LocalizationManager.GetTranslation("MainMenu/MatchMaking/noPlayers"))` → 原版 MatchMakingError 单钮弹窗，不转 bot。</summary>
            NoPlayersError = 1,
        }

        /// <summary>原版 `MatchMakerManager.CanMatchWithHumans(MatchData)`（`Everguild/MatchMakerManager.cs:466-489`）：
        /// `Classic` ⇒ 返回 `GameModes.IsHuman`；其余模式（Skirmish / ClosedDeck / Duel …）恒 `true`。</summary>
        public static bool CanMatchWithHumans(PlayModes playMode, bool isHuman)
        {
            if (playMode == PlayModes.Classic) return isHuman;
            return true;
        }

        /// <summary>原版 `ChangeToBotBattle` 的闸 + `WaitForHumanOpponent` 末段的分叉合起来：
        /// **Disable Bots 开 且 `CanMatchWithHumans` 为真** ⇒ 禁止静默转人机。其余三组组合都照旧允许。</summary>
        public static bool IsBotFallbackBlocked(PlayModes playMode, bool isHuman, bool disableBots)
        {
            return disableBots && CanMatchWithHumans(playMode, isHuman);
        }

        /// <summary>等太久时该等多少秒：
        /// 被拦 ⇒ `NoBotsWaitSeconds`（100000）；否则保持复刻原有的等待（真值见 <see cref="IsBotFallbackBlocked"/> 的说明——
        /// 原版在没有被拦且非强制等待时走远端 `FeatureConfig`，本仓离线沿用既有的 12 秒）。</summary>
        public static float EffectiveWaitSeconds(PlayModes playMode, bool isHuman, bool disableBots, float existingSeconds)
        {
            return IsBotFallbackBlocked(playMode, isHuman, disableBots) ? NoBotsWaitSeconds : existingSeconds;
        }

        /// <summary>等满那一拍的去向（原版 `_WaitForHumanOpponent_d__35.MoveNext`：`noBotsModeOn` 且 `CanMatchWithHumans` ⇒
        /// `OnError(noPlayers)`；其余 ⇒ `ChangeToBotBattle` → `StartBotBattle`）。</summary>
        public static WaitExpiryAction ActionWhenWaitExpires(PlayModes playMode, bool isHuman, bool disableBots)
        {
            return IsBotFallbackBlocked(playMode, isHuman, disableBots)
                 ? WaitExpiryAction.NoPlayersError
                 : WaitExpiryAction.BotFallback;
        }

        static bool _warnedNoHandler, _warnedNoSharedData;

        /// <summary>复刻仓里原版 `GameModes.IsHuman` 的真源 = `GameModesHandler.RankedSharedData.isHuman`
        /// （`Shell/GameModesHandler.cs`，持久化自共享数据 `Classic`→`Ranked` 回落链）。
        /// 取不到 handler / 共享数据尚未下发（离线没有 P3 服务器回包）⇒ 出声一次并按 `false`（原版此处在 null 上 NRE；不照崩）。
        /// 只有 `Classic` 且 Disable Bots 开时才需要读它。</summary>
        public static bool ReadIsHuman()
        {
            var h = LiveOpsManager.GetHandler<GameModesHandler>();
            if (h == null)
            {
                LiveOpsManager.EnsureStarted();
                h = LiveOpsManager.GetHandler<GameModesHandler>();
            }
            if (h == null)
            {
                if (!_warnedNoHandler)
                {
                    _warnedNoHandler = true;
                    Debug.LogWarning("[Searching] Disable Bots：取不到 `GameModesHandler`（原版 `LiveOpsManager.GetHandler<GameModes>()`）"
                                   + " ⇒ `IsHuman` 按 false 处理");
                }
                return false;
            }
            var d = h.RankedSharedData;
            if (d == null)
            {
                if (!_warnedNoSharedData)
                {
                    _warnedNoSharedData = true;
                    Debug.LogWarning("[Searching] Disable Bots：`GameModesHandler.RankedSharedData` 是 null（本机没有 P3 服务器共享数据回包）"
                                   + " ⇒ 原版 `GameModes.IsHuman` 按 false 处理（原版此处会 NRE）。"
                                   + "影响仅限 Classic/排位：原版 `ChangeToBotBattle` 对「Classic 且 !IsHuman」本来就允许转 bot；"
                                   + "小冲突（Skirmish，非 Classic）不看这一格");
                }
                return false;
            }
            return d.isHuman;
        }

        /// <summary>生产读口：直接读实时开关 `SettingsWindow.GeneralFlags.DisableBots`（= 原版 `GameStaticData.noBotsModeOn` 的复刻真源）。
        /// 非 Classic 不需要读 `IsHuman`；只有 Classic + 开关开着才去读（避免无谓噪音）。</summary>
        public static bool RuntimeIsBotFallbackBlocked(PlayModes playMode)
        {
            if (!SettingsWindow.GeneralFlags.DisableBots) return false;
            if (playMode == PlayModes.Classic) return ReadIsHuman();
            return true;
        }

        /// <summary>生产读口：这一次等待的秒数（被拦 ⇒ 100000；否则沿用 `existingSeconds`）。</summary>
        public static float RuntimeWaitSeconds(PlayModes playMode, float existingSeconds)
        {
            return RuntimeIsBotFallbackBlocked(playMode) ? NoBotsWaitSeconds : existingSeconds;
        }

        /// <summary>生产读口：等满那一拍的去向（在 Tick 到点那一刻实时读开关/IsHuman，照原版协程到点再判一次）。</summary>
        public static WaitExpiryAction RuntimeActionWhenWaitExpires(PlayModes playMode)
        {
            return RuntimeIsBotFallbackBlocked(playMode) ? WaitExpiryAction.NoPlayersError : WaitExpiryAction.BotFallback;
        }
    }
}
