// MenuTutorialFlow.cs — **菜单侧新手引导（FTUE）状态机**：`FlowTutorialStage` 链 + 指针 + 聚光灯。
// ⚠️ 原版有 **7 个 `FlowTutorialStage` 子类**，但**本地这一版原版的 `stages[]` 只挂 5 个**
//    （`LevelUpCard` / `ClaimForgeFirstLevel` 的 SO 本地不存在；顺序与证据 → `MenuTutorialStageDef.cs` 文件头）。
//
// ============================ 出处（第一权威 = 反编译，全部本地现读）============================
// · 执行器 = 原版 `TutorialManager`（`SingletonInitializableBehaviour<TutorialManager>`）：
//     `TutorialManager__Initialize.c`：
//       ① 每个 stage `Object.Instantiate`（编辑器调试档除外）→ `Reset()`
//          （`FlowTutorialStage__Reset.c`：`completed = 0` + `ResetTutorialMessageData()`）
//       ② `FlowTutorialStage[] stages` 从存档 `TutorialV2SaveData.LoadAllStages()` 回填 `completed`
//       ③ 若 `SegmentationController.CheckTag()` 为真 ⇒ 从**第一个未完成**的 stage 起把之后全部标 `completed`
//       ④ 找**第一个** `completed == false` 的 stage ⇒ `tutorialEnabled = true` + 订阅
//          `SceneTransitionStarted` / `WindowChange` / `MenuActions`；否则 `enabled = false`（整条链没开始）
//     `TutorialManager._DelayedPLayTutorial_d__13__MoveNext.c`（`PlayTutorial` 起的协程）：
//       `DisablePointer()` → 逐 stage：**`completed == false` 且 `CheckForCompletion() == false`** ⇒
//       `MainTutorialManager.currentStage = it` → `Execute()` → **停**（只跑一个阶段）。
//     `FlowTutorialStage__TryExecute.c`：`completed == false && !CheckForCompletion()` ⇒
//       `currentStage = this` + `Execute()` + 返回 true。
//     `FlowTutorialStage__Complete.c`：`completed = true` → `TutorialV2SaveData.SaveStage(this)` →
//       `StopAllCoroutines` → 重启 `DelayedPLayTutorial`（= **推进到下一个阶段**）。
//     `FlowTutorialStage__TryForceComplete.c`：`isFUTE` 为真时置 `completed = true`（**跳过**）。
//     `TutorialManager__Update.c`：遍历 `stagesToUpdate` 调 `DoUpdate()`（基类空实现）。
//     `TutorialManager__WindowChange.c`：`DisablePointer()` + `currentStage.WindowsChange(isTab, window, tab)`。
//     `FlowTutorialStage__WindowsChange.c`：把 `currentWindow / currentTab` 记下来（基类只做这一件事）。
//   每个 stage 的 `WindowsChange` 会先判「当前窗是不是本阶段已经处理过的那扇」——
//     是 ⇒ 直接 return；不是 ⇒ `if (!CheckForCompletion()) DoMenuActions()`（= **按当前窗重新决定指针**）。
//   `DoMenuActions` 的形状（7 个 stage 一致）：
//     ① 若本阶段的 `TutorialMessageData.alreadyShown == false` ⇒ `ShowTutorialMessageWindow(data)`（整屏简报）
//     ② 否则按「当前窗/页签」选一颗 `TutorialPointerData` ⇒ `TutorialManager.AddPointer(data)`
//        （`AddPointerAction`：清旧指针 → `Instantiate(tutorialPointerMenu)` → 挂到目标下 → `StartPointer`）
//
// · 指针 prefab 映射 / 实读参数 / 气泡几何 → **`TutorialPointerUi.cs`** 文件头（⛔ 不在这里抄第二份）。
// · 聚光灯参数 → **`MenuTutorialHighlight.cs`** 文件头。
// · 🔴 **阶段次序 = 原版 `TutorialManager.stages[]` 序列化数组序**（2026-10-19 从 `level0` 原始字节解出，
//   不再是推断）：`SelectArmy → PlayRanked → GetMission → GetCampaignNode → (LevelUpCard → ClaimForgeFirstLevel
//   ※ 本地原版没有这两份 SO，位置是推断) → TutorialFinished`。逐条证据 → `MenuTutorialStageDef.cs` 文件头。
// · 进度存档：原版是 `TutorialV2SaveData.StageSaveData { string stageId; bool isCompleted; }` 数组，
//   随 `PlayerDataManager.UploadTutorialV2SaveData` 上传到**远端 profile**（`TutorialV2SaveData__SaveStage.c`）。
//   🔴 **2026-10-29（B94_B7）起改存 `DemoData.tutorialsCompleted`**（原版就是那个实体，见 `Shell/DemoData.cs`）——键仍是 stageID；旧 `PlayerPrefs["WfMenuTutorial.Done.<stageID>"]` **只读兜底**（迁移用，⛔ 不再写）
//   **形状照原版**（原版本来就是「按 stageId 记完成」，不是「记一个当前下标」）。
//   🔴 存储位置不是原版的 —— 必须出声（见 `StartFlow` 的 `Debug.Log`）。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CardPresentation
{
    /// <summary>菜单侧 FTUE 状态机（原版 `TutorialManager` + `FlowTutorialStage` 链）。
    /// <para>只在**运行时**挂（`Attach` 里判 `Application.isPlaying`）—— 自检树一个节点都不多。</para></summary>
    public class MenuTutorialFlow : MonoBehaviour
    {
        // ============================================================ 存档键
        // 🔴 **形状照原版 `TutorialV2SaveData.StageSaveData { stageId, isCompleted }`**：
        //   每个 stage **按 stageId 记一个完成位**。原版把它上传到远端 profile；我们落 `PlayerPrefs`
        //   （= 本地等价物，见文件头）。键里用**原版 stageID 字符串**（`MenuTutorialStageDef.StageId`，逐字节实读）；
        // 🔶 自己设计（非原版）：无本地 SO 的两个 stage 用 `#<类名>` 当存档键 · 原版 stageID 取不到 · 第五十六会话 2026-10-19 E01 收尾时实现定（出处 `资料/普查产出_1019/W_新手引导E01_1019b.md` §5「本地没有 SO 的两阶段没有原版 stageID ⇒ 用 `#<类名>` 当键」；⛔ 非用户拍板）· 调度台 2026-10-31 追认（原 `TODO(谁定的)` 由第八十一会话 2026-10-26 打标批留下）｜原注：本地没有 SO 的两个 stage 没有原版 stageID ⇒ 用 `#<类名>` 当键（**我们的键，不是原版值**）。
        public const string PrefDonePrefix = "WfMenuTutorial.Done.";
        public const string PrefSkip = "WfMenuTutorial.Skipped";     // 1 = 玩家/调试口整链跳过（我们自己的标记）
        /// <summary>v1 的存档键（按「当前下标 + 位图」存）。**只用于 `ResetProgress` 清旧档**，⛔ 别再写。</summary>
        public const string PrefStageLegacy = "WfMenuTutorial.Stage";
        /// <summary>v1 的存档键（位图）。**只用于 `ResetProgress` 清旧档**，⛔ 别再写。</summary>
        public const string PrefDoneLegacy = "WfMenuTutorial.DoneMask";

        /// <summary>某一阶段的完成位键（= 原版 `StageSaveData.stageId` 那一格）。</summary>
        static string DoneKey(MenuTutorialStageDef d)
        {
            if (d == null) return null;
            return PrefDonePrefix + (string.IsNullOrEmpty(d.StageId) ? "#" + d.ClassName : d.StageId);
        }

        static bool IsCompleted(int i)
        {
            return ReadDoneKey(DoneKey(MenuTutorialStages.At(i)));
        }

        /// <summary>完成位读口（<c>IsCompleted</c> 与 <see cref="IsStageCompleted"/> 共用这一条，⛔ 别在调用点另写一份）。
        /// 新档 <c>DemoData.tutorialsCompleted</c> 优先（随 <c>profiles/&lt;activeKey&gt;</c> 档走，写口恒为 <see cref="MarkCompleted"/>；**显式 false 也优先于旧 Prefs 兜底**）；
        /// 旧 PlayerPrefs 兜底自会话469 起按活动产品档隔离（<see cref="TutorialPrefScope"/>）：guest 首次读且分档键不存在时把旧全局键一次性迁入 guest 分档键；
        /// 账号档只读自己的分档键，绝不继承旧全局键/游客档/其他账号。</summary>
        static bool ReadDoneKey(string k)
        {
            if (k == null) return false;
            // ⚠️ `DemoDataStore.TryGetTutorial(k, out found)` 的**返回值 = 这一格的值**，`out` 才是「有没有这一格（found）」。
            //   会话469 r1（B469 D12 红）实测订正：此前写 `if (TryGetTutorial(k, out done)) return done;` 把 out 当值、返回值当 found ⇒
            //   随档 DemoData 里**显式 false** 的格子（found=true, value=false）被当成「没有」而回落旧 PlayerPrefs（=1）⇒ 已完成。
            //   正确口径：只要随档 DemoData 有这一格，就由它说了算（true/false 都优先，⛔ 显式 false 不再回落 Prefs）；真的没有这一格（found=false）才走旧 Prefs 分档兜底。
            bool found;
            bool value = DemoDataStore.TryGetTutorial(k, out found);
            if (found) return value;
            bool migrated; string usedKey;
            return TutorialPrefScope.GetIntWithGuestLegacyMigration(k, 0, out migrated, out usedKey) != 0;
        }

        static void MarkCompleted(int i)
        {
            var k = DoneKey(MenuTutorialStages.At(i));
            if (k == null) return;
            DemoDataStore.SetTutorial(k, true);   // = 原版 `DemoData.tutorialsCompleted[key] = true`（唯一写口；账 497）
            PlayerPrefs.Save();
        }

        /// <summary>轮询间隔（原版靠事件；我们这套没有 `WindowsManager` 的窗变更事件 ⇒ 每 0.2s 比一次）。</summary>
        public const float PollInterval = 0.2f;

        /// <summary>🆕 **2026-10-24（真机 F17）：把某一阶段**当场**标成完成（= 原版 `OnSuccess` 里那句
        /// `AddTag(CollectedFirstDeck)` 的本地等价物）。
        /// <para>🔴 **为什么必须在【发放那一刻】写**：状态机自己那条完成链是**每 0.2s 轮询**的
        /// （`Tick` → `CheckCompletion(SelectArmy)`），而 `MenuTutorialManager.Update` 是**每帧**按
        /// 「最上面那扇窗变了」重算 `GetState()` 的。FTUE 窗 `Continue` ⇒ `Close()` 那一拍，
        /// 窗先没、完成位还没写 ⇒ `GetState()` 仍返回 `Start(1)` ⇒ `ChangedWindowState` 里的
        /// **`state == Start ⇒ WindowsManager.OpenChooseArmyDeck()`** 立刻把窗**重新开一遍**
        /// （= 真机 F17 的「点继续后窗被重建、回到选军页」，选择状态当然也没了）。
        /// 原版不存在这个竞态：`AddTag` 与 `CloseWindow` 是同一个回调里的先后两句。</para>
        /// <para>🔶 自己设计（非原版）：`MarkStageDone` 在非播放态**直接返回 false、一个字节都不写**（`Application.isPlaying` 门槛）
        /// · 为什么必须自定：原版 `TutorialManager` 是运行时类、**不存在「编辑器里调它」这一说**，而本工程的自检是**编辑器非播放**跑同一份代码 ⇒ 不设闸就会把自检写进玩家存档 · 同 `Attach` 那条门槛的口径 · 唯一例外 = 类尾 `MarkStageDoneForTest`（自检专用口）· 调度台 2026-10-31 裁定（由 `B106_W29` 提出补标）</para>
        /// <para>⚠️ 不改运行中状态机的下标：它自己下一拍 `CheckCompletion` 照样会 `Advance()`（`MarkCompleted` 幂等）。</para></summary>
        public static bool MarkStageDone(MenuTutorialStageId id)
        {
            if (!Application.isPlaying && !_allowNonPlayWrite)
            {
                Debug.Log("[MenuTutorial] `MarkStageDone(" + id + ")`：编辑器/批处理里**不写**教程进度（自检不动玩家存档）");
                return false;
            }
            for (int i = 0; i < MenuTutorialStages.Count; i++)
            {
                var d = MenuTutorialStages.At(i);
                if (d == null || d.Id != id) continue;
                MarkCompleted(i);
                Debug.Log("[MenuTutorial] 阶段完成位已写：`" + (d.StageId ?? d.ClassName) + "`"
                        + "（= 原版 `AddTag` 的本地等价物；调用点 = 发放 / 领取那一刻，不是轮询）");
                return true;
            }
            Debug.LogWarning("[MenuTutorial] `MarkStageDone(" + id + ")`：阶段表里没有这一条 ⇒ 没写");
            return false;
        }

        static MenuTutorialFlow _instance;
        public static MenuTutorialFlow Instance { get { return _instance; } }

        MainMenuRuntime _menu;
        TutorialPointerUi _pointer;
        MenuTutorialHighlight _highlight;

        int _index = -1;
        float _poll;
        bool _active;
        bool _wantMessage;        // 本阶段那条整屏简报还没弹（延到第一帧再弹，见 Enter 的注释）
        bool _explainShown;       // 本阶段的第二个简报（原版 `explain…`）已经弹过
        int _messageShownStage = -1;   // 哪一阶段的**第一条**简报已经弹过（= 原版 `TutorialMessageData.alreadyShown`）
        int _explainShownStage = -1;   // 哪一阶段的**第二条**简报已经弹过

        GameWindow _lastTop;
        WindowTabType _lastTab = WindowTabType.None;
        Vector2 _lastPoint = new Vector2(-1f, -1f);

        // 阶段内的观测状态（原版对应的是服务器字段，我们这些是本地等价物 —— 逐条见 CheckCompletion）
        FTUESelectDeckWindow _selectWindow;
        bool _selectSeen;
        bool _rankedSeen, _rankedPlayed;
        bool _cardDetailSeen;
        /// <summary>进入 Forge 阶段那一刻的 `ForgeData.LevelOf` 快照 —— 「领过没有」只能靠**变化**判，
        /// 因为我们的锻造进度**初值故意造得非零**（`ForgeData.Init` 里第 1 个阵营直接满级、
        /// 第 2 个正好可领），直接问 `LevelOf > 0` 会**恒真**。</summary>
        readonly Dictionary<string, int> _forgeAtEnter = new Dictionary<string, int>();

        /// <summary>缺图（= 指针那几张原版图没进 `Resources/`；自检 / 诊断读口）。</summary>
        public List<string> MissingArt { get { return _pointer != null ? _pointer.MissingArt : _empty; } }
        static readonly List<string> _empty = new List<string>();

        // ---- 自检 / 诊断读口
        public bool IsActive { get { return _active; } }
        public int StageIndex { get { return _index; } }
        public MenuTutorialStageDef CurrentStage { get { return MenuTutorialStages.At(_index); } }
        public Vector2 LastPointPx { get { return _lastPoint; } }
        public TutorialPointerUi Pointer { get { return _pointer; } }
        public MenuTutorialHighlight Highlight { get { return _highlight; } }

        // ============================================================ 入口
        /// <summary>🔴 **2026-10-18（用户口径）**：初次进入游戏**不再自动启动**菜单侧引导 ——
        /// 玩家自己会去点对应的地方学习。保留给调试/回归的显式开关 `-wfftue`（命令行，⛔ 不是 UI）。
        /// <para>⚠️ 原版行为（首次进菜单自动播）在 `MenuTutorialStages` 里仍完整保留，改回 true 即恢复。</para></summary>
        public static bool AutoStart = false;

        static bool HasForceStartFlag()
        {
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (string.Equals(a, "-wfftue", System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>菜单侧引导**要不要跑**（E01 的 5 阶段链与 `MenuTutorialManager` 共用这一条判断）。
        /// <para>🔴 2026-10-18 用户口径：初次进入**不自动启动**；只有 `-wfftue` 显式启动。改回 `AutoStart=true` 即恢复原版行为。</para></summary>
        public static bool MenuTutorialRequested { get { return AutoStart || HasForceStartFlag(); } }

        /// <summary>主菜单建完之后调一次（`MainMenuRuntime.Build()` 末尾那一跳）。
        /// <para>🔴 **只运行时挂**：本工程的自检是**编辑器非播放**跑同一份 `Build()`，
        /// 挂上去会往自检树里多塞指针/聚光灯节点、并写 `PlayerPrefs` ⇒ 一律不挂（`Application.isPlaying` 判）。</para></summary>
        public static MenuTutorialFlow Attach(MainMenuRuntime menu)
        {
            if (!Application.isPlaying && !_allowNonPlayWrite) return null;   // 🔴 2026-11-01（B111_R3W · 账 N128）：自检口 `AttachForTest` 可绕过（同 `MarkStageDone` 的 `_allowNonPlayWrite` 手法）；生产该标志恒 false
            if (menu == null) return null;
            bool start = MenuTutorialRequested;
            // 🔴 **复用跨场景存活的那一份**（`Awake` 里 `DontDestroyOnLoad`）：
            //   `_rankedPlayed` 这类「本进程内观测过的事」必须留着（否则从战斗场景回来就丢了 → 阶段死锁）。
            //   ⚠️ **不挂到主菜单下面**：`DontDestroyOnLoad` 只对根对象生效，挂上去就跟着场景一起没了。
            if (_instance != null)
            {
                _instance._menu = menu;
                if (start) _instance.StartFlow(); else _instance._active = false;
                return _instance;
            }
            var go = new GameObject("Menu Tutorial Flow");
            var f = go.AddComponent<MenuTutorialFlow>();
            f._menu = menu;
            _instance = f;
            if (start) f.StartFlow(); else f._active = false;
            return f;
        }

        void Awake()
        {
            _instance = this;
            // 🔴 **跨场景存活**：`TutorialStagePlayRanked` 的完成信号是「打了一场」（原版读服务器计数）——
            //    我们只能观察「**离开过主菜单场景**」⇒ 必须活过那一次 `LoadScene`，否则回到主菜单时
            //    这个类会重新建一份、把那条观测丢掉（= 阶段死锁）。`DontDestroyOnLoad` 只对**根**对象生效
            //    ⇒ 本对象**不挂到主菜单下面**（`Attach` 也不挂，见那里的注释）。
            DontDestroyOnLoad(gameObject);
            _pointer = TutorialPointerUi.Create(transform, TutorialPointerUi.Tier.Menu);
            _highlight = MenuTutorialHighlight.Create(transform);
            _pointer.Hide();
            if (_highlight != null) _highlight.HideImmediate();
        }

        void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

        /// <summary>读存档并进入第一个「未完成且条件未满足」的阶段（= 原版 `_DelayedPLayTutorial_d__13__MoveNext`）。</summary>
        public void StartFlow()
        {
            bool skipMigrated; string skipKey;
            if (TutorialPrefScope.GetIntWithGuestLegacyMigration(PrefSkip, 0, out skipMigrated, out skipKey) != 0)
            {
                _active = false;
                Debug.Log("[MenuTutorial] 整条链已被标记为跳过（`" + skipKey + "`）⇒ 不启动"
                        + (skipMigrated ? "（本次由旧全局键一次性迁入 guest 分档键）" : ""));
                return;
            }
            int first = FirstPlayableStage();
            if (first < 0)
            {
                _active = false;
                Debug.Log("[MenuTutorial] 所有 stage 都已完成（或条件已满足）⇒ 整条链不启动");
                return;
            }

            _active = true;
            Enter(first);

            // 🔴 出声，不静默：存档位置是我们的等价物，不是原版的远端 profile。
            Debug.Log("[MenuTutorial] 菜单侧 FTUE 已启动（原版 `TutorialManager` 的 `FlowTutorialStage` 链，"
                    + "顺序 = `stages[]` 序列化数组序）。完成位主存 `DemoData.tutorialsCompleted`（键 = `" + PrefDonePrefix
                    + "<stageID>`，随活动档存档走）；旧 `PlayerPrefs` 兜底键在当前作用域 = `"
                    + TutorialPrefScope.KeyForActiveProfile(PrefDonePrefix) + "<stageID>`（活动档 = " + TutorialPrefScope.ActiveProfileKey()
                    + "；原版落**远端 profile** `PlayerDataManager.UploadTutorialV2SaveData`，本仓没有后端 ⇒ "
                    + "存储位置是**本地等价物**（行为一样：按 stageId 记住哪些做完了）。");
        }

        /// <summary>= 原版 `TutorialManager.ToggleTutorial(bool)`：`tutorialEnabled = option; enabled = option;`
        /// —— 即**运行期总开关**（关 ⇒ 不再推阶段、收掉指针/聚光灯；开 ⇒ 从第一个可玩 stage 重新开始）。
        /// <para>⚠️ 原版只改两个 bool、**不写存档**（下次启动仍按存档里的完成位走）；我们照做（不落 `PlayerPrefs`）。</para>
        /// <para>⚠️ 我们的 `_active` 同时承担「整链跳过」的守卫（`StartFlow` 里 `PrefSkip` 那一支）——
        /// 所以**关掉之后再开**不会绕过跳过标记：`ToggleTutorial(true)` 只看 `FirstPlayableStage()`，
        /// 而它不看 `PrefSkip`。需要「永久跳过」请用 `SkipAll()`（那是原版 `ForceCompleteAll` 的等价物）。</para></summary>
        public void ToggleTutorial(bool option)
        {
            if (_active == option)
            {
                Debug.Log("[MenuTutorial] `ToggleTutorial(" + option + ")`：已经是这个状态 ⇒ 不变");
                return;
            }
            _active = option;
            if (!option)
            {
                if (_pointer != null) _pointer.Hide();
                if (_highlight != null) _highlight.HideImmediate();
                _lastPoint = new Vector2(-1f, -1f);
                Debug.Log("[MenuTutorial] 教程已**关闭**（= 原版 `TutorialManager.ToggleTutorial(false)`：`tutorialEnabled=false; enabled=false`）");
                return;
            }
            int first = FirstPlayableStage();
            if (first < 0)
            {
                FinishAll();
                Debug.Log("[MenuTutorial] 教程已开启，但没有可玩 stage（全完成/条件满足）⇒ 直接收尾");
                return;
            }
            Enter(first);
            Debug.Log("[MenuTutorial] 教程已**开启**（= 原版 `ToggleTutorial(true)`）⇒ 进阶段 " + (first + 1));
        }

        /// <summary>= 原版 `_DelayedPLayTutorial` 的「找第一个 `completed == false` 且 `CheckForCompletion() == false`」。
        /// <para>⚠️ `TutorialFinished` 例外：它的本地等价判据（「当前在主菜单」）在开局那一刻恒真，
        /// 拿它跳过会把通关那段悄悄吞掉 ⇒ 这一阶段只要没完成就**一定**选中（判据见 `CheckCompletion`）。</para></summary>
        int FirstPlayableStage()
        {
            for (int i = 0; i < MenuTutorialStages.Count; i++)
            {
                if (IsCompleted(i)) continue;
                var def = MenuTutorialStages.At(i);
                if (def != null && def.Id == MenuTutorialStageId.TutorialFinished) return i;
                if (CheckCompletion(i)) continue;      // 条件已满足 ⇒ 跳过但**不标完成**（原版就是这样）
                return i;
            }
            return -1;
        }

        // ============================================================ 阶段推进
        void Enter(int i)
        {
            _index = i;
            _poll = 0f;

            var def = MenuTutorialStages.At(i);
            if (def == null) { FinishAll(); return; }
            Debug.Log("[MenuTutorial] 进入阶段 " + (i + 1) + "/" + MenuTutorialStages.Count
                    + " `" + def.ClassName + "`（原版 stageID = " + (def.StageId ?? "<本地没有该 SO>")
                    + " · 指针 tier = " + (def.PointerTier ?? "<none>") + "）");

            if (def.OnEnter == MenuTutorialActionKind.OpenSelectArmyWindow)
            {
                _selectWindow = WindowsManager.OpenChooseArmyDeck();
                _selectSeen = true;
                if (_selectWindow == null)
                    Debug.LogWarning("[MenuTutorial] `OpenChooseArmyDeck()` 没返回窗（宿主没建起来？）⇒ 本阶段只剩「等它被关掉」那一半，"
                                   + "会卡住 —— 可按 `SkipCurrent()` 跳过");
                else
                    Debug.Log("[MenuTutorial] `TutorialStageSelectArmy.Execute` 的等价物：打开 `Choose Army Deck FTUE Window`");
            }

            // 原版 `DoMenuActions`：`TutorialMessageData.alreadyShown == false` ⇒ 先弹整屏简报，**这一帧不挂指针**。
            // ⚠️ 本方法会在 `MainMenuRuntime.Build()` 里被调到（主菜单还在建）⇒ **延到第一帧再弹**，
            //   避免在建树过程中开窗（`EnsureHost` 会建 WindowsManager，时序上更脏）。
            // `alreadyShown` 按**阶段**记（本对象跨场景存活，见 `Awake` 的 `DontDestroyOnLoad`）——
            // 否则「进战斗再回菜单」会把同一条简报重弹一遍。
            _wantMessage = def.HasMessage && _messageShownStage != i;
            if (_wantMessage) _messageShownStage = i;
            _explainShown = def.HasExplain && _explainShownStage == i;
            if (_highlight != null) _highlight.HideImmediate();
            _pointer.Hide();

            // Forge 阶段：记下进场那一刻的进度（见 `_forgeAtEnter` 的注释）
            _forgeAtEnter.Clear();
            if (def.Id == MenuTutorialStageId.ClaimForgeFirstLevel)
            {
                var armies = ForgeData.Armies;
                for (int k = 0; k < armies.Length; k++) _forgeAtEnter[armies[k]] = ForgeData.LevelOf(armies[k]);
            }

            _lastTop = null;
            _lastTab = WindowTabType.None;
            _lastPoint = new Vector2(-1f, -1f);
        }

        /// <summary>当前阶段完成（= `FlowTutorialStage.Complete`）：按 stageId 置完成位 → 从数组头找下一个。</summary>
        public void Advance()
        {
            if (!_active) return;
            var def = MenuTutorialStages.At(_index);
            if (def != null)
            {
                MarkCompleted(_index);
                Debug.Log("[MenuTutorial] 阶段完成 `" + def.ClassName + "`（stageID = "
                        + (def.StageId ?? "#" + def.ClassName) + "）⇒ `Complete()`（原版：`SaveStage` + 重启 `DelayedPLayTutorial`）");
            }
            // = 原版 `Complete()` 重启 `DelayedPLayTutorial`：**从数组头**再找第一个未完成/未满足的，
            //   ⛔ 不是简单 `_index + 1`（`SkipAll` / 条件已满足的 stage 会让后面出现空洞）。
            int next = FirstPlayableStage();
            if (next < 0) { FinishAll(); return; }
            Enter(next);
        }

        /// <summary>跳过**当前**阶段（= 原版 `FlowTutorialStage.TryForceComplete`：`isFUTE` ⇒ 置 completed）。
        /// <para>⚠️ 原版这个方法**在可读语料里 0 调用点**（只有定义）；这里接的是我们的跳过入口（见 `Update`）。</para></summary>
        public void SkipCurrent()
        {
            if (!_active) return;
            Debug.LogWarning("[MenuTutorial] 跳过当前阶段 `" + (CurrentStage != null ? CurrentStage.ClassName : "-") + "`"
                           + "（= 原版 `TryForceComplete` 的等价物）");
            Advance();
        }

        /// <summary>跳过**整条链**（= 原版 `TutorialManager.ForceCompleteAll`：全部置 completed + `SaveAllStages`）。
        /// <para>⚠️ 原版那个入口只由设置/测试触发，**可读语料里 0 调用点**；我们的入口见 `Update` 的快捷键。</para></summary>
        public void SkipAll()
        {
            TutorialPrefScope.SetInt(PrefSkip, 1);   // 会话469：按活动产品档写（WfProfile.<activeKey>.WfMenuTutorial.Skipped；Editor 旧宿主仍是原逻辑键）
            Debug.LogWarning("[MenuTutorial] 整条 FTUE 被跳过（= 原版 `TutorialManager.ForceCompleteAll` 的等价物；跳过位键 `" + TutorialPrefScope.KeyForActiveProfile(PrefSkip) + "`）");
            FinishAll();
        }

        /// <summary>清空本地进度（等价于原版「重播教程」那条链：`TutorialStage*` 全部 `Reset()`）。</summary>
        public static void ResetProgress()
        {
            DeleteAllProgress();
            Debug.Log("[MenuTutorial] 本地 FTUE 进度已清空（原版：设置里的 `Replay tutorial`）");
        }

        static void DeleteAllProgress()
        {
            // 会话469：完成位/跳过位的 PlayerPrefs 键按活动产品档隔离（见 TutorialPrefScope）。
            //   · Editor 旧宿主：删原逻辑键（=旧行为）
            //   · 产品 guest 档：删 guest 分档键 + 旧全局键（旧全局键是历史单档数据，归 guest 所有；一并清掉才不会「重置后又被迁移回来」）
            //   · 产品账号档：只删该账号自己的分档键，⛔ 不碰设备级旧键（可能是 guest / 其他档尚未迁移的历史值）
            for (int i = 0; i < MenuTutorialStages.Count; i++)
            {
                var k = DoneKey(MenuTutorialStages.At(i));
                if (k != null) TutorialPrefScope.DeleteForActiveProfile(k);
            }
            TutorialPrefScope.DeleteForActiveProfile(PrefSkip);
            DemoDataStore.ResetTutorial();   // = 原版 `DemoData.ResetTutorial`（换新字典 + gameAfterTutorialPlayed=false；账 511）
            // v1 旧键（PrefStageLegacy / PrefDoneLegacy）只读于历史清档、无读者：仅旧宿主或 guest 档清；账号档不碰
            if (TutorialPrefScope.ShouldTouchLegacyGlobals)
            {
                PlayerPrefs.DeleteKey(TutorialPrefScope.LegacyKey(PrefStageLegacy));
                PlayerPrefs.DeleteKey(TutorialPrefScope.LegacyKey(PrefDoneLegacy));
            }
            PlayerPrefs.Save();
        }

        /// <summary>🆕 **2026-10-18（调试口，⛔ 不是原版件）**：给 player 命令行用 ——
        /// `-wfskipftue` = 整链标记为已完成/已跳过 · `-wfresetftue` = 清空进度、下次进主菜单从第 1 段重来。
        /// <para>⛔ **不做成原版式设置按钮**：原版 `ForceCompleteAll` / `TryForceComplete` 的调用方
        /// **不在可读语料里**（`d:/2/tools/decomp_full/` 只有定义、0 引用），而唯一的候选 UI 词条
        /// `MainMenu/Settings/ButtonLabel/ReplayTutorial` 在**本地所有预制体里 0 使用**（只有词条本身）
        /// ⇒ 按铁律 11 例外① **不凭空发明一个原版没有的设置项**。玩家侧入口 = `Update` 里的快捷键（等价实现）。</para></summary>
        public static void SetSkippedForDebug(bool skip)
        {
            if (skip)
            {
                TutorialPrefScope.SetInt(PrefSkip, 1);   // 会话469：按活动产品档写（同 SkipAll）
                PlayerPrefs.Save();
                Debug.LogWarning("[MenuTutorial] （调试口 `-wfskipftue`）整条 FTUE 标记为已跳过（键 `" + TutorialPrefScope.KeyForActiveProfile(PrefSkip) + "`）—— 以后进主菜单都不再启动。");
            }
            else
            {
                DeleteAllProgress();
                Debug.LogWarning("[MenuTutorial] （调试口 `-wfresetftue`）进度已清空 —— 下次进主菜单从第 1 段重来。");
            }
            if (_instance == null) return;
            if (skip) { _instance._active = false; _instance.FinishAll(); }
            else _instance.StartFlow();
        }

        void FinishAll()
        {
            _active = false;
            // = 原版 `ForceCompleteAll` / `SaveAllStages`：**每个 stage 单独记完成**（不是「存一个终点下标」）
            for (int i = 0; i < MenuTutorialStages.Count; i++)
            {
                var k = DoneKey(MenuTutorialStages.At(i));
                if (k != null) DemoDataStore.SetTutorial(k, true);
            }
            PlayerPrefs.Save();
            if (_pointer != null) _pointer.Hide();
            if (_highlight != null) _highlight.HideImmediate();
        }

        // ============================================================ 每帧
        void Update()
        {
            HandleSkipShortcut(); RecordClickPosition();
            Tick(Time.deltaTime);
        }

        /// <summary>🆕 **2026-10-19（E01 收尾）跳过入口** —— `F9` = 跳过当前阶段 · `Shift+F9` = 跳过整条链。
        /// <para>🔴 **这是【等价实现，非原版直证】**：原版菜单侧**没有可读的跳过 UI** ——
        /// `FlowTutorialStage.TryForceComplete` / `TutorialManager.ForceCompleteAll` 在
        /// `d:/2/tools/decomp_full/` 里**只有定义、0 调用点**；唯一沾边的设置词条
        /// `MainMenu/Settings/ButtonLabel/ReplayTutorial` 在**本地全部预制体里 0 使用**（只导出了词条）；
        /// 战斗侧那个 `Battle/Settings/SkipTutorial` + `BattleSettingsWindow.SkipTutorialButtonOnClick`
        /// 是**战斗内教程**的，不是本链。⇒ 不发明原版 UI，改走**引擎已有的输入路径**
        /// （✅ 2026-11-05 `B144-A`：已迁旧 Input Manager，与 `BattleDriver` 的 ESC/Enter 同一条；批处理里 `Input.GetKeyDown` 恒 false ⇒ 自动跳过）。</para></summary>
        void HandleSkipShortcut()
        {
            if (!_active) return;
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager）：`f9Key` → `KeyCode.F9`、`shiftKey` → 左/右 Shift，1:1
            //    （旧输入下没有「键盘设备为空」这一档；原来那句 `kb == null` 守卫随之删除）
            if (!Input.GetKeyDown(KeyCode.F9)) return;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) SkipAll();
            else SkipCurrent();
        }

        /// <summary>批处理 / 自检可直调（本文件没有帧循环也能推进）。</summary>
        public void Tick(float dt)
        {
            // #230：整条链停掉（完成 / 跳过 / 关教程）⇒ **允许表必须清掉**，否则整层菜单从此点不动。
            //   放在 `!_active` 这一支上：`FinishAll` / `SkipAll` / `ToggleTutorial(false)` 三条路各自最后都把
            //   `_active` 置 false 且**没有**再调 `RefreshPointer` 的机会 ⇒ 这里是它们在运行期唯一的收口。
            if (!_active) { RaycastFilter.ClearRaycastFilters(); RestoreMenuScroll(); return; }
            // 🔴 本对象**跨场景存活**（`DontDestroyOnLoad`，为的是 `PlayRanked` 那条观测）——
            //   离开主菜单之后 `_menu` 会被销毁（Unity 假 null）⇒ 这里直接停手。
            //   ⛔ **不能省这一句**：下面第一件事就是 `WindowsManager.Get()`，而它会在**没有宿主**的场景里
            //   走 `EnsureHost()` **建一个**（战斗场景凭空多出一套窗口管理器 = 静默污染）。
            if (_menu == null) { RaycastFilter.ClearRaycastFilters(); return; }   // #230：同上（允许表里指着别的场景的件）
            if (_wantMessage)
            {
                _wantMessage = false;
                var d = MenuTutorialStages.At(_index);
                // 🔴 **2026-10-27（B88-E7）**：`TutorialStageGetCampaignNode` 的第一条简报**带战役点数抽屉**
                //   （判据 = `TutorialStageGetCampaignNode__DoMenuActions.c`：`ShowTutorialMessageWindow` 之后
                //   `set_enabled(warlordImage, 0)` + `campaignPointDrawer.SetActive(1)` + `DrawForArmy(当前阵营)`；
                //   当前阵营 = `CampaignHandler.SelectedArmy` ≈ 我们的 `CampaignData.Selected`）。
                //   ⚠️ 原版**只有这一支**（`alreadyShown == false` 那条）挂抽屉，第二条简报（`explain…`）不挂。
                if (d != null)
                    ShowMessage(d.TitleKey, d.BodyKey,
                                d.Id == MenuTutorialStageId.GetCampaignNode);
            }
            var wm = WindowsManager.Get();
            var top = wm != null ? wm.TopWindow : null;
            var tab = TabOf(top);
            if (top != _lastTop || tab != _lastTab)
            {
                _lastTop = top;
                _lastTab = tab;
                OnWindowChanged(top, tab);
            }

            // 指针动画（原版是协程 + WaitForSeconds；本仓按 dt 累计 —— 见 TutorialPointerUi.Tick）
            if (_pointer != null) _pointer.Tick(dt);
            if (_highlight != null) _highlight.Tick(dt);

            _poll += dt;
            if (_poll < PollInterval) return;
            _poll = 0f;

            TrackObservations(top);
            if (CheckCompletion(_index)) { Advance(); return; }
            // 目标窗可能动（滚动 / 换页 / 窗被重新摆位）⇒ 每次轮询重算一次手指尖
            RefreshPointer();
        }

        void OnWindowChanged(GameWindow top, WindowTabType tab)
        {
            // = 原版 `TutorialManager.WindowChange`：先撤旧指针，再交给当前 stage 的 `WindowsChange`
            if (_pointer != null) _pointer.Hide();
            if (_highlight != null) _highlight.HideImmediate();
            _lastPoint = new Vector2(-1f, -1f);
            RefreshPointer();
        }

        // ============================================================ 观测（本地等价物）
        void TrackObservations(GameWindow top)
        {
            if (top is FTUESelectDeckWindow) _selectSeen = true;
            if (top is RankedEventWindow) _rankedSeen = true;
            if (top is CardDetailPopup) _cardDetailSeen = true;
        }

        void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            // 本对象跨场景存活 ⇒ 进战斗场景时先把指针/聚光灯关掉（它们是给菜单那一套相机画的）
            if (_pointer != null) _pointer.Hide();
            if (_highlight != null) _highlight.HideImmediate();
            _lastTop = null; _lastTab = WindowTabType.None; _lastPoint = new Vector2(-1f, -1f);
            // #230：指针被收 ⇒ 允许表同拍清掉（原版 `SceneHasChanged` 那条链也是「清指针」+ `ClearRaycastFilters`）。
            //   ⛔ 不清的话表里指着**上一个场景**的件 ⇒ 新场景里一颗都判不中 ⇒ 整层点不动。
            RaycastFilter.ClearRaycastFilters();
            RestoreMenuScroll();
            if (!_active) return;

            // 原版：`TutorialStagePlayRanked.CheckForCompletion` 读 `PlayerData` 的排位计数（服务器）。
            // 我们：从**排位模式窗那一侧**进战斗场景 = 等价信号（没有排位存档）。
            if (_rankedSeen && s.IsValid() && !string.IsNullOrEmpty(s.name) && s.name != "MainMenu")
            {
                _rankedPlayed = true;
                Debug.Log("[MenuTutorial] 观测到离开主菜单进入场景 `" + s.name + "`（排位入口已打开过）"
                        + " ⇒ `TutorialStagePlayRanked` 的本地等价信号成立");
            }
        }

        // ============================================================ 完成条件（逐条对原版，见阶段表）
        bool CheckCompletion(int i)
        {
            var def = MenuTutorialStages.At(i);
            if (def == null) return true;
            switch (def.Id)
            {
                case MenuTutorialStageId.SelectArmy:
                    // 原版：`Inventory.DistinctCount > 0`（已拿到起始卡组）。
                    // 🔴 我们这一版 `FTUESelectDeckWindow` 的 `Continue` **不发卡**（没有后端，只出声 + 关窗，
                    //    见该窗文件头）⇒ 「卡库里有卡」这条**永远验不了**；也不拿 `DeckCount > 0` 顶
                    //    （存档为空时那会让阶段**死锁**）⇒ 等价物 = **那扇窗开过、并且已经被玩家关掉**。
                    return _selectSeen
                        && (_selectWindow == null || _selectWindow.CurrentState == WindowState.Closed);

                case MenuTutorialStageId.GetMission:
                    // 原版：`HasCampaignPoints()`（任一战役 `AvailablePoints > 0`）**且当前窗不是 `RewardWindow`**
                    //   （`TutorialStageGetMission__CheckForCompletion.c` 的 `DAT_184284328` = `RewardWindow_TypeInfo`）。
                    // 🔴 我们这一版战役点固定 9999（`CampaignData.Points`）⇒ 原判据恒真 ⇒ 等价物 = 真领过一个任务。
                    if (TopIs<RewardWindow>()) return false;
                    return AnyMissionClaimed();

                case MenuTutorialStageId.GetCampaignNode:
                    // 原版：`HasTwoNodesCompleted()`（`1 < count`）**且当前窗不是
                    //   `CampaignRewardsWindow` / `RewardWindow`**（同一份 .c 里两个 typeinfo 实读）。
                    //   方法名与官方文案「first reward node」的口径见阶段表。
                    if (TopIs<CampaignRewardWindow>() || TopIs<RewardWindow>()) return false;
                    return CampaignData.ClaimedCount >= 1;

                case MenuTutorialStageId.PlayRanked:
                    // 原版：`PlayerData` 排位计数 Sum > 0 **且当前窗是 `MainMenuWindow`** 才 `Complete()`
                    //   （`TutorialStagePlayRanked__CheckForCompletion.c` 的 `DAT_1842365f8` = `MainMenuWindow_TypeInfo`）
                    // ⇒ 打完那一局回到主菜单才置完成（⛔ 不是「一离开主菜单就算」）。
                    if (!(_rankedPlayed && topIsMainMenu)) return false;
                    // 🔴 **2026-10-27（B88-E7）**：原版在 `Complete()` **之前**那一句是
                    //   `MainMenuWindow.ToggleScroll(true)`（`…__CheckForCompletion.c`，typeinfo 检查通过之后）
                    //   —— 与 `ShowCursor` 的 `ToggleScroll(false)` 是一对（指针挂上去时禁滚、阶段结束恢复）。
                    //   ⚠️ 原版那一句在**类型检查通过**时才调 ⇒ 我们只在顶窗真是 `MainMenuWindow` 时调
                    //   （`topIsMainMenu` 把 `null` 也算主菜单，那是我们这条分支的宽松口径，别拿它当类型判据）。
                    if (TopWindowOrNull() is MainMenuWindow) RestoreMenuScroll();
                    return true;

                case MenuTutorialStageId.LevelUpCard:
                    // 原版：任一卡 `CardTier > 1`，或 `HasNoCardToUpgrade()`（所有卡都不可升级）。
                    //   我们这一版升级钮被停用（`CardProgress.Level` 恒 MaxLevel）⇒ 两条原判据一条恒假、一条恒真
                    //   ⇒ 等价物 = 打开过卡牌详情窗（玩家能走到的最接近的一步）。
                    return _cardDetailSeen;

                case MenuTutorialStageId.ClaimForgeFirstLevel:
                    // 原版：`HasUsedForge()`（且当前窗不是 `RewardWindow`）；另有 `HasNoForgeableRewards()` ⇒ 直接 Complete。
                    // 🔴 我们的 `ForgeData` 初值**故意非零**（第 1 个阵营满级、第 2 个正好可领）⇒
                    //   `LevelOf > 0` 恒真、不能用；改成「**本阶段内** `LevelOf` 涨了」（快照见 `_forgeAtEnter`）。
                    if (TopIs<RewardWindow>()) return false;
                    return ForgeClaimedSinceEnter() || NoForgeableRewards();

                case MenuTutorialStageId.TutorialFinished:
                    // 原版：`CheckForCompletion` = `SegmentationController.CheckTag(0x14)`；
                    //   `Execute` 判「已在主菜单」⇒ `ShowMainMenu()` + 开完成简报 + `Complete()`。
                    // 我们：只要玩家回到主菜单（或一开始就在）就算完成 —— 这一步没有别的状态可等。
                    return topIsMainMenu;
            }
            return false;
        }

        /// <summary>当前最上面那扇窗（没有 `WindowsManager` 时 = null）。</summary>
        static GameWindow TopWindowOrNull()
        {
            var wm = WindowsManager.Get();
            return wm != null ? wm.TopWindow : null;
        }

        /// <summary>原版那几处「`if (currentWindow is X) return;`」的等价物（typeinfo 判据见各 case 注释）。</summary>
        static bool TopIs<T>() where T : GameWindow
        {
            var t = TopWindowOrNull();
            return t != null && t is T;
        }

        bool topIsMainMenu
        {
            get
            {
                var wm = WindowsManager.Get();
                var t = wm != null ? wm.TopWindow : null;
                return t == null || t is MainMenuWindow;
            }
        }

        /// <summary>「领过任一任务」= 原版 `HasCampaignPoints()` 的本地等价物（我们的战役点固定 9999 ⇒ 原判据恒真）。
        /// <para>🔴 **2026-10-19（MainTutorialManager 实现）起公开** —— E01 的 `GetMission` 与
        /// `MenuTutorialManager.GetState` 的 `ClaimedCampaignPoints` 判据**共用这一份**（⛔ 别各写一份）。</para></summary>
        public static bool HasAnyClaimedMission()
        {
            // 三条日/周/登录取其一，再扫日任务表。
            if (DailyData.LoginClaimed() || DailyData.WeeklyClaimed() || DailyData.SkullsClaimed()) return true;
            for (int i = 0; i < 10; i++) if (DailyData.DailyClaimed(i)) return true;
            return false;
        }

        static bool AnyMissionClaimed() { return HasAnyClaimedMission(); }

        /// <summary>进入 Forge 阶段之后，任一军团的已领格数**涨了**没有。</summary>
        bool ForgeClaimedSinceEnter()
        {
            foreach (var kv in _forgeAtEnter)
                if (ForgeData.LevelOf(kv.Key) > kv.Value) return true;
            return false;
        }

        static bool NoForgeableRewards()
        {
            var armies = ForgeData.Armies;
            for (int i = 0; i < armies.Length; i++)
                if (ForgeData.HasToCollect(armies[i])) return false;
            return true;
        }

        // ============================================================ 指针 / 聚光灯
        void RefreshPointer()
        {
            // 🆕 2026-10-25（账 #230 · `CustomRaycaster.Raycast`）：**先把射线过滤表清空，目标定下来再按档注册**。
            //   = 原版 `TutorialManager.AddPointerAction` 的形状（`cpp2il/.../TutorialManager.cs:1389-1397`：
            //   `if (!filterRaycast) ClearRaycastFilters(); else { ClearRaycastFilters(); RegisterObjectAndChildrenGraphics(target); }`）
            //   ⇒ 本函数里**注册之前**的每一条 early return（简报盖住 / 目标不在 / `def == null`）自动落到
            //   「表是空的 = 不过滤」，正好等于原版那三处 `ClearRaycastFilters()`
            //   （`DestroyPointer` / `DisablePointer` / `TutorialMessageWindowPopUp.cs:133`）。
            //   ⚠️ 注册**之后**那条 `(p - _lastPoint)` 的提前返回**不算**（那时表已经按档建好了，正确）。
            //   ⚠️ 每 0.2s 轮询会重建一次表（原版每次 `AddPointer` 也只重建一次）—— 代价 = 一次小数组扫描，可忽略。
            RaycastFilter.ClearRaycastFilters();
            var def = MenuTutorialStages.At(_index);
            if (def == null || _pointer == null) return;
            var wm = WindowsManager.Get();
            var top = wm != null ? wm.TopWindow : null;

            // 整屏简报开着的时候**不挂指针** —— 原版 `DoMenuActions` 在 `ShowTutorialMessageWindow(...)` 之后
            // 直接 `return`（下一跳由窗关掉之后的 `WindowsChange` 触发）。
            if (top is TutorialMessagePopup)
            {
                _pointer.Hide();
                if (_highlight != null) _highlight.Hide();
                _lastPoint = new Vector2(-1f, -1f);
                return;
            }

            Transform target = null;
            Vector2 off = def.PointerOffset;
            // #230：这一拍**最终用的是哪一档目标** —— 它决定「要不要开射线过滤」（见 `FiltersRaycast` 那张表）。
            MenuTutorialTargetKind usedKind = MenuTutorialTargetKind.None;

            // = 原版 `DoMenuActions` 的三步：① explain 简报 → ② 窗里那颗（`TargetInWindow`）→ ③ 页里那颗钮（`DeepTarget`）。
            if (top != null)
            {
                // 第三步（原版 `explain…` 的 `alreadyShown == true` 之后那一路）：
                //   指针从「页签」换成「页里那颗钮」（任务 Collect / 锻造 Claim / 战役 Unlock Button）。
                if (_explainShown && def.DeepTarget != MenuTutorialTargetKind.None)
                {
                    target = Resolve(def.DeepTarget, top);
                    if (target != null) { off = DeepPointerOffsetFor(def); usedKind = def.DeepTarget; }
                }
                // 第三步**另一支**（同一步在不同上下文指不同件，例：GetCampaignNode 的战役页签 ↔ 战役窗）
                if (target == null && _explainShown && def.DeepTarget2 != MenuTutorialTargetKind.None)
                {
                    target = Resolve(def.DeepTarget2, top);
                    if (target != null) { off = def.DeepOffset2; usedKind = def.DeepTarget2; }
                }
                // 第二步：窗里那一颗（`TargetInWindow`），没有再看菜单上那一颗（`Target`）。
                if (target == null && def.TargetInWindow != MenuTutorialTargetKind.None)
                {
                    target = Resolve(def.TargetInWindow, top);
                    if (target != null) { off = def.PointerOffset; usedKind = def.TargetInWindow; }
                    // 进了窗 ⇒ 弹第二份简报（原版 `explain…`，每阶段只弹一次）。
                    // 🔴 **2026-10-19（E01 收尾）**：原版这一步是**认页签/认窗类型**的 ——
                    //   `GetMission/GetCampaignNode/ClaimForge` 的 `explain…` 只在**对应页签是当前页**时才弹
                    //   （`DoMenuActions` 里先比 `currentTab` 的类型，如 `CampaignWindowTab_TypeInfo`）。
                    //   原来我们只要页签按钮**存在**就弹 ⇒ 在别的页签上也会弹错简报。这里补上那道闸。
                    if (target != null && def.HasExplain && !_explainShown
                        && IsInWindowContext(def.TargetInWindow, top))
                    {
                        _explainShown = true;
                        _explainShownStage = _index;
                        ShowMessage(def.ExplainTitleKey, def.ExplainBodyKey);
                        _pointer.Hide();
                        if (_highlight != null) _highlight.Hide();
                        _lastPoint = new Vector2(-1f, -1f);
                        return;      // 简报盖在上面这一拍不挂指针（下一拍由窗关掉后的 `OnWindowChanged` 接手）
                    }
                }
            }
            if (target == null)
            {
                target = Resolve(def.Target, top);
                off = def.PointerOffset; usedKind = def.Target;
            }

            if (target == null)
            {
                // 目标控件还没建/不在（例：窗还没开）⇒ 只撤指针，**不出声**（这是正常中间态，不是失败）
                _pointer.Hide();
                if (_highlight != null) _highlight.Hide();
                _lastPoint = new Vector2(-1f, -1f);
                return;
            }

            // 🆕 2026-10-25（账 #230）：**指针真的要画出来了 ⇒ 按原版的 `filterRaycast` 注册允许表**。
            //   判据 = 三处 `AddPointer(..., filterRaycast: true)` 调用点 + `GetMission` 那两颗 SO 指针
            //   （逐条列在 `FiltersRaycast` 那张表里）⇒ 其余档一律**不过滤**（表留在上面那句清空的状态）。
            //   🔴 「只在指针真的挂上时才过滤」= 原版 `AddPointerAction` 的语义；⛔ 别把它挪到 `Enter()` 或每帧开头
            //   —— 简报窗盖住 / 目标不在时原版是**没有指针**、也就**没有过滤**（否则玩家点不动简报的 Continue ⇒ 软卡死）。
            if (FiltersRaycast(def.Id, usedKind))
                RaycastFilter.RegisterObjectAndChildrenGraphics(target.gameObject);

            var p = CenterPx(target);
            // 🔴 原版 `TutorialPointerData.offset`：指针根 `SetParent(target)` + `localPosition = offset`
            //   （`TutorialManager__AddPointerAction.c`）⇒ 指尖 = 目标 pivot + offset。offset 是目标本地像素、
            //   **y 向上**；我们的设计像素 **y 向下** ⇒ y 取反。⛔ 不从截图量，值照阶段表（序列化实读）。
            //   `off` = 当前用的是哪一颗目标就取哪一份（第二步 = `PointerOffset`、第三步 = `DeepOffset`）。
            if (off != Vector2.zero)
                p = PxPlusOffset(p, off);
            if ((p - _lastPoint).sqrMagnitude < 0.25f) return;      // 没动就别重建（重建会打断点击动画）
            _lastPoint = p;
            // 🔴 原版菜单链**不挂气泡**（`AddPointerAction` 里没有 `SetTutorialText`），文案走整屏简报。
            //   兜底仍然保留：万一指针手形图取不到（`Resources/` 缺图），把**同一条官方正文**放进气泡，
            //   别让玩家面对一个只有聚光灯的空屏（如实标注为偏离）。
            string bubble = CardArt.MenuUi(TutorialPointerUi.ArtPointer) == null ? Official(def.BodyKey) : null;
            _pointer.Show(p, bubble, true);
            // 🔴 **2026-10-27（B88-E7）**：原版 `TutorialStagePlayRanked__ShowCursor.c` 的主菜单那一支 =
            //   `AddPointer(模式卡)` **之后紧接** `MainMenuWindow.ToggleScroll(false)`（禁滚，逼玩家点那颗模式卡）。
            //   与 `CheckCompletion` 里那句 `ToggleScroll(true)` 配对。
            if (usedKind == MenuTutorialTargetKind.ModeCardRanked) LockMenuScroll();
            ApplyCampaignPointerFade(top);
            if (_highlight != null) _highlight.ShowAt(p.x, p.y);
        }

        // ============================================================ 战役页指针淡出（= 原版 `TutorialHidePointerInCampaign`）
        /// <summary>`alphaMultiplier` 的**实读值**：`TutorialHidePointerInCampaign` 的 `.ctor` 把 `+0x28` 写成
        /// `0x41480000` = **12.5f**（`decomp_full/TutorialHidePointerInCampaign___ctor.c` 现读）。</summary>
        public const float CampaignPointerFadeMultiplier = 12.5f;

        /// <summary>战役页里指针随**横向轨道滚动**淡出。公式**逐句**照原版 `Update`：
        /// `t = Clamp01(normalizedPosition * 12.5f)` → `alpha = Clamp01(t * -1f + 1f)`（两个浮点常量
        /// `DAT_1834b2bc8 = -1.0` / `DAT_1834b2bb8 = 1.0` 已从 `GameAssembly.dll` 按 RVA 读出）。
        /// <para>⚠️ 我们的滚动不是 uGUI `ScrollRect`（是 `MenuScroll`）⇒ `normalizedPosition` 的等价物 =
        /// `(Offset − ClampLo) / (ClampHi − ClampLo)`（夹 0..1）。原版那份 ScrollRect 在
        /// `TutorialHidePointerInCampaign` 的序列化字段里，而**该组件只在 Intro 场景**里挂着
        /// （`assetripper_out/…/Scenes/Intro.unity` 现读，三个 offset 也在那里：Filter(0,−10) · Owned(−20,0) · Fixed(−270,690)）
        /// ⇒ 它对应的是**战役页那条横向轨道**，不是竖向阵营条。</para>
        /// <para>不是战役页 / 没有滚动 ⇒ `alpha = 1`（原版组件不在场上时指针不淡）。</para></summary>
        void ApplyCampaignPointerFade(GameWindow top)
        {
            if (_pointer == null) return;
            bool have = false;
            float norm = 0f;
            if (top != null)
            {
                var ct = TabOfType<CampaignTab>(top);
                if (ct != null)
                {
                    var sc = ct.TrackScroll != null ? ct.TrackScroll : ct.ArmyScroll;
                    if (sc != null)
                    {
                        float lo = sc.ClampLo, hi = sc.ClampHi;
                        norm = hi > lo ? Mathf.Clamp01((sc.Offset - lo) / (hi - lo)) : 0f;
                        have = true;
                    }
                }
            }
            float alpha = have
                ? Mathf.Clamp01(1f - Mathf.Clamp01(norm * CampaignPointerFadeMultiplier))
                : 1f;
            _pointer.SetFade(alpha);
        }

        /// <summary>弹一扇整屏简报（= 原版 `TutorialManager.ShowTutorialMessageWindow`）。
        /// <para>⚠️ `TutorialMessagePopup` 的 `Event image` 会**空着**（原版优先用 `TutorialMessageData.image`、
        /// 退化到活动督军的 `fullHeroSprite`；那两个 AssetReference 都在远端）—— 该窗自己会出声一次。</para></summary>
        static void ShowMessage(string titleKey, string bodyKey, bool campaignPoints = false)
        {
            if (string.IsNullOrEmpty(titleKey) && string.IsNullOrEmpty(bodyKey)) return;
            var ctx = TutorialMessagePopup.DefContext();
            ctx.TitleTerm = titleKey;
            ctx.DescTerm = bodyKey;
            if (campaignPoints)
            {
                // = 原版 `ShowCampaignPointsDrawer(army)`：关 `Event image`、开点数抽屉、画当前阵营徽记
                //   （`TutorialMessagePopup.Build` 里 `PointsMode` 那一支：`imageOn = !PointsMode && …`）。
                ctx.PointsMode = true;
                ctx.ArmyIcon = CardArt.MenuUi(DeckRuntime.FactionIcon(CampaignData.Selected));
                Debug.Log("[MenuTutorial] 整屏简报走**战役点数抽屉**那一支（原版 `ShowCampaignPointsDrawer`）"
                        + "· 阵营 = " + CampaignData.Selected);
            }
            WindowsManager.OpenTutorialMessage(ctx);
            Debug.Log("[MenuTutorial] 整屏简报：`" + (titleKey ?? "-") + "` / `" + (bodyKey ?? "-") + "`");
        }

        /// <summary>官方词条取值：`Loc.Table` 优先，其次 13 语言表（`official_loc_13lang.json`）；闸用三档宽谓词。
        /// 取不到 ⇒ `null`（⛔ 不印键名、不编文案）。</summary>
        static string Official(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (Loc.HasAnyTerm(key)) return Loc.T(key);
            return Loc.Lang13Of(key, Loc.Current == AvailableLanguages.Chinese ? "zh" : "en");
        }

        /// <summary>把 `TargetKind` 解成一颗**控件节点**。⛔ 一律按名字/窗类型找，不存坐标。</summary>
        Transform Resolve(MenuTutorialTargetKind kind, GameWindow top)
        {
            switch (kind)
            {
                case MenuTutorialTargetKind.NavRewards: return FindNode("Main Menu Navigation Button - Rewards");
                case MenuTutorialTargetKind.NavCollection: return FindNode("Main Menu Navigation Button - Collection");
                case MenuTutorialTargetKind.NavHome: return FindNode("Main Menu Navigation Button - Home");
                case MenuTutorialTargetKind.ModeCardRanked: return FindNode("Base Game Mode Container 1x2 - Ranked");
                case MenuTutorialTargetKind.RankedPlayButton:
                {
                    // 原版 `playRankedButton.id = PlayRankedButton` → GO `To Battle Button`（menus 包实读）。
                    //   只在排位窗上找（遭遇战窗也有同名钮，但原版那一路只认 `RankedEventWindow(V2)`）。
                    var toBattle = FindUnder(top != null ? top.transform : null, "To Battle Button");
                    // 🆕 **2026-10-29（B94_B18）**：原版那颗 id 就挂在 `To Battle Button` 上（实例 6 份，全在模式窗）。
                    //   建它的是 `Shell/LiveOpsEventWindow.cs`（**不在本批白名单**）⇒ 在解析点补登记。
                    RegisterUnique("PlayRankedButton", toBattle);
                    return toBattle;
                }
                case MenuTutorialTargetKind.MissionClaimButton:
                {
                    // 原版第三步 id = `CollectMissionTutorial_Challenge_0`（按唯一 id 找任务行的 Collect）。
                    // 本地等价物 = MissionsTab 记的第一条可领/未领行的 `Collect`（见该属性的注释）。
                    var w = top as GameWindowWithTabs;
                    if (w == null || w.CurrentTab != WindowTabType.Missions) return null;
                    var tab = TabOfType<MissionsTab>(w);
                    return tab != null ? tab.TutorialClaimButton : null;
                }
                case MenuTutorialTargetKind.ForgeClaimButton:
                {
                    // 原版第三步 = `ForgeWindowTab.GetForgeItem(...)` 那颗可领格的 `Generic UI Button`。
                    var w = top as GameWindowWithTabs;
                    if (w == null || w.CurrentTab != WindowTabType.Forge) return null;
                    var tab = TabOfType<ForgeTab>(w);
                    if (tab == null) return null;
                    // 🔴 **2026-10-27（B88-E7）**：原版在取那颗钮**之前**先切阵营 ——
                    //   `TutorialStageClaimForgeFirstLevel__DoMenuActions.c`：
                    //   `LiveOps.Forge.items → First(...)` → `Forge.GetArmy(item)` → **`ForgeWindowTab.SelectArmy(army)`**
                    //   → `GetForgeItem(...)` → `AddPointer(item, 鼠标位置, filterRaycast: 1)`。
                    //   ⚠️ 我们原来只读 `ForgeData.Selected`（缺省 = 第 2 个阵营、正好可领 ⇒ 平时看不出），
                    //   玩家若先切到别的阵营再触发本阶段 ⇒ 指针会指回页签、而**原版会切回可领那个阵营**。
                    string first = FirstClaimableForgeArmy();
                    if (first != null && first != ForgeData.Selected)
                    {
                        tab.SelectArmy(first);
                        Debug.Log("[MenuTutorial] 锻造阶段：`ForgeData.Selected` 切到**第一个可领**的阵营 `"
                                + first + "`（原版 `ForgeWindowTab.SelectArmy` 同一步）");
                    }
                    return tab.TutorialClaimButton;
                }
                case MenuTutorialTargetKind.CampaignClaimButton:
                {
                    // 原版 id `CampaignRewardUnlockBaseReward` → 基础列 `Unlock Button`（offset (0,20)）。
                    var cw = top as CampaignRewardWindow;
                    var unlock = cw != null ? cw.TutorialClaimButton : null;
                    // 🆕 **2026-10-29（B94_B18）**：建它的是 `Shell/CampaignRewardWindow.cs`（**不在本批白名单**）
                    //   ⇒ 在解析点补登记（对象 = 指针要指的那一颗 `Unlock Button`）。
                    RegisterUnique("CampaignRewardUnlockBaseReward", unlock);
                    return unlock;
                }
                case MenuTutorialTargetKind.CampaignTrackNode:
                {
                    // 原版 `CampaignWindowTab.GetTutorialTrackArmyNode(tab, 2)` —— 战役页签里的教程轨道节点。
                    var w = top as GameWindowWithTabs;
                    if (w == null || w.CurrentTab != WindowTabType.Campaign) return null;
                    var tab = TabOfType<CampaignTab>(w);
                    // 🆕 2026-10-25：原版 `TutorialStageGetCampaignNode.DoMenuActions` 在解析这颗节点时
                    //   还会调 `CampaignWindowTab.SetFirstTutorialTrackArmyNodeDone()`（首节点已解锁 ⇒ 直接领）。
                    //   幂等：领过之后状态变 20，不再满足 `unlocked`。
                    if (tab != null) tab.SetFirstTutorialTrackArmyNodeDone();
                    return tab != null ? tab.TutorialTrackNode : null;
                }
                case MenuTutorialTargetKind.RewardsTabMissions: return TabButton(top, WindowTabType.Missions);
                case MenuTutorialTargetKind.RewardsTabCampaign: return TabButton(top, WindowTabType.Campaign);
                case MenuTutorialTargetKind.RewardsTabForge: return TabButton(top, WindowTabType.Forge);
                case MenuTutorialTargetKind.CollectionTabCards: return TabButton(top, WindowTabType.CollectionCards);
                case MenuTutorialTargetKind.CurrentWindow: return top != null ? top.transform : null;
            }
            return null;
        }

        public static Transform TabButton(GameWindow top, WindowTabType type)
        {
            var tabs = top as GameWindowWithTabs;
            if (tabs == null || tabs.tabButtons == null) return null;
            var opts = tabs.tabButtons.options;
            for (int i = 0; i < opts.Count; i++)
            {
                var o = opts[i];
                if (o == null || o.type != type || o.button == null) continue;
                // 🆕 **2026-10-29（B94_B18）**：这四颗页签钮在原版各挂一颗 `GameObjectUniqueIdentifier`
                //   （`RewardsMenu_MissionsButton` / `RewardsMenu_CampaignButton` / `RewardsMenu_ForgeButton` /
                //   `CollectionCardsButton`；判据 → `判据/B94_B6_判据补全.md` §6，GO 名实读 =
                //   `MissionsRewardsButton` / `CampaignRewardsButton` / `Forge Button` / `Cards`）。
                //   ⚠️ **与原版的一处差异（如实标）**：原版是组件 `Awake` 自注册；建这四颗的是
                //   `GameWindowWithTabs.CreateTabButton`（**不在本批白名单**）⇒ 本仓只能在这个「解析点」补登记。
                //   登记的对象就是**指针要指的那一颗** ⇒ 对唯一消费者 `TutorialPointerData.Target` 等价。
                RegisterUnique(TabUniqueIdOf(type), o.button.transform);
                return o.button.transform;
            }
            return null;
        }

        Transform FindNode(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            // ① 先在本棵树里找（`MainMenuRuntime.Find` 是递归的；运行期左栏可能挂在壳的安全区下 ⇒ 会落空）
            if (_menu != null)
            {
                var t = _menu.Find(name);
                if (t != null) return t;
            }
            // ② 再全场景按名字找（= 本工程既有的取件口径，同 `GameObject.Find`）
            var go = GameObject.Find(name);
            return go != null ? go.transform : null;
        }

        /// <summary>那一颗「窗里/页里的第二步目标」现在**在不在正确的上下文**里 ——
        /// 原版 `DoMenuActions` 先比 `currentTab` 的**类型**（如 `MissionsTab` / `CampaignWindowTab` /
        /// `ForgeWindowTab`，typeinfo 见各 stage 的实现）再决定弹不弹 `explain…`。
        /// <para>⚠️ `TargetInWindow` 本身（页签按钮）在**任何页签**都找得到 ⇒ 弹简报必须另加这道闸，
        /// 否则在别的页签上也会弹错那一份。</para></summary>
        static bool IsInWindowContext(MenuTutorialTargetKind kind, GameWindow top)
        {
            if (top == null) return false;
            var w = top as GameWindowWithTabs;
            switch (kind)
            {
                case MenuTutorialTargetKind.RewardsTabMissions: return w != null && w.CurrentTab == WindowTabType.Missions;
                case MenuTutorialTargetKind.RewardsTabCampaign: return w != null && w.CurrentTab == WindowTabType.Campaign;
                case MenuTutorialTargetKind.RewardsTabForge: return w != null && w.CurrentTab == WindowTabType.Forge;
                case MenuTutorialTargetKind.CollectionTabCards: return w != null && w.CurrentTab == WindowTabType.CollectionCards;
                case MenuTutorialTargetKind.RankedPlayButton: return top is RankedEventWindow;
                default: return true;
            }
        }

        /// <summary>在 `GameWindowWithTabs.tabs` 里找某一类页签实例（原版 `GetOpenWindow<MissionsTab>()` 的等价）。
        /// 页签对象**在非当前页时是 `SetActive(false)` 的** ⇒ 调用点必须先判 `CurrentTab`。</summary>
        public static T TabOfType<T>(GameWindow top) where T : WindowTabBase
        {
            var w = top as GameWindowWithTabs;
            if (w == null) return null;
            for (int i = 0; i < w.tabs.Count; i++)
                if (w.tabs[i] is T) return (T)w.tabs[i];
            return null;
        }

        /// <summary>只在**给定根**下面递归找（原版 `GameObjectUniqueIdentifier.Find(id)` 是「按唯一 id 全场景找」；
        /// 我们没有那套 id 组件 ⇒ 窗口内那一颗按子树找，避免撞上同名的别家族件）。</summary>
        public static Transform FindUnder(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var t = FindUnder(root.GetChild(i), name);
                if (t != null) return t;
            }
            return null;
        }

        /// <summary>节点中心 → 设计像素（左上原点）。判据 = `MenuDraw.PosInDesignSpace`（全壳唯一一份换算）。</summary>
        public static Vector2 CenterPx(Transform t)
        {
            float k = LayoutSpace.DesignPxH / LayoutSpace.DesignHeight;   // = 108 px / 世界单位
            var p = MenuDraw.PosInDesignSpace(t);
            return new Vector2(LayoutSpace.DesignPxW * 0.5f + p.x * k,
                               LayoutSpace.DesignPxH * 0.5f - p.y * k);
        }

        static WindowTabType TabOf(GameWindow w)
        {
            var tabs = w as GameWindowWithTabs;
            return tabs != null ? tabs.CurrentTab : WindowTabType.None;
        }

        // ============================================================ 🆕 2026-10-25（账 #230）：射线过滤判据
        //
        // 原版哪些 `AddPointer` 带 `filterRaycast: true` —— **逐调用点实读**（⛔ 不是「整个 stage 一律过滤」）：
        //   · `TutorialStageGetMission.cs:246`：`tutorialPointerData.filterRaycast = true`
        //         ⇒ 第三步（任务行的 `Collect`，原版 id `CollectMissionTutorial_Challenge_0`）。
        //     同一 stage 的两颗 SO 指针**也是 1**（`MenuTutorialStageDef.cs:229-233` 逐字节实读：
        //     `RewardsMenuButton` / `RewardsMenu_MissionsButton`，offset 均 (0,0)、filterRaycast=1）。
        //   · `TutorialStageGetCampaignNode.cs:361`：`AddPointer(node, offset, filterRaycast: true)`
        //         ⇒ **只有**战役页签里那颗轨道节点（`GetTutorialTrackArmyNode(2)`）。
        //     同一 stage 的另一颗 `claimRewardNodeButton`（`:503-506` `AddPointer(pointerData)`）走的是 SO 的
        //     `TutorialPointerData`，而那张表（`MenuTutorialStageDef.cs:39-51`）**没有**把它记成 1 ⇒ **不过滤**。
        //   · `TutorialStageClaimForgeFirstLevel.cs:299`：`AddPointer(claimButton, 鼠标位置, filterRaycast: true)`
        //         ⇒ **只有**锻造格那颗 `Claim`。
        //     同一 stage 的 `AddPointer(pointerData)`（`:186`）走 SO ⇒ 不过滤。
        // ⇒ 结论：**过滤是「某一档目标」的属性，不是「整个阶段」的属性**。
        //   ⛔ 别把它简化成「这三个 stage 一律过滤」：那会把 `GetCampaignNode` 的 `Unlock Button` / 页签、
        //      `ClaimForgeFirstLevel` 的导航钮也一并禁掉 —— 一旦当拍那颗目标**不可点**（例：战役节点还没解锁），
        //      玩家就**什么都点不了**（软卡死，且没有任何报错）。
        //   ⚠️ 反过来「漏过滤」只是回到 #230 之前的行为（教程期能点到别的件），**不会卡死** ⇒ 拿不准时选漏。
        static bool FiltersRaycast(MenuTutorialStageId stage, MenuTutorialTargetKind kind)
        {
            switch (stage)
            {
                case MenuTutorialStageId.GetMission:
                    return kind == MenuTutorialTargetKind.NavRewards          // SO `RewardsMenuButton`（=1）
                        || kind == MenuTutorialTargetKind.RewardsTabMissions  // SO `RewardsMenu_MissionsButton`（=1）
                        || kind == MenuTutorialTargetKind.MissionClaimButton; // 代码常量（`TutorialStageGetMission.cs:246`）
                case MenuTutorialStageId.GetCampaignNode:
                    return kind == MenuTutorialTargetKind.CampaignTrackNode;  // `:361` filterRaycast: true
                case MenuTutorialStageId.ClaimForgeFirstLevel:
                    return kind == MenuTutorialTargetKind.ForgeClaimButton;   // `:299` filterRaycast: true
            }
            return false;
        }

        // ============================================================ 🆕 2026-10-27（B88-E7）主菜单滚动锁
        /// <summary>禁滚（= 原版 `TutorialStagePlayRanked.ShowCursor` 主菜单那一支的 `ToggleScroll(false)`）。
        /// ⚠️ 只在**本链真的改过**之后才置位 ⇒ <see cref="RestoreMenuScroll"/> 不会每帧去写一次。</summary>
        internal bool ScrollLockedByUs { get { return _scrollLocked; } }
        bool _scrollLocked;

        void LockMenuScroll()
        {
            if (_scrollLocked) return;
            _scrollLocked = true;
            if (_menu != null) _menu.ToggleScroll(false);
        }

        /// <summary>恢复滚动的**唯一收口** —— 阶段完成（`CheckCompletion`）· 教程停掉（`Tick` 的空闲支）·
        /// 换场景（`OnSceneLoaded`）三条路都走这里。
        /// <para>🔶 自己设计（非原版）：原版**只有** `CheckForCompletion` 那一处恢复，
        /// 「跳过 / 整链关闭 / 换场景」三路不恢复 ⇒ 玩家会留在「主菜单滚不动」且**没有任何提示**。
        /// 我们补这一句只为防软锁（同 `#230`「教程停掉必须把副作用清干净」）。调度台 2026-10-27 裁定。</para></summary>
        void RestoreMenuScroll()
        {
            if (!_scrollLocked) return;
            _scrollLocked = false;
            if (_menu != null) _menu.ToggleScroll(true);
        }

        /// <summary>第一个「有可领奖励」的锻造阵营 —— 原版 `TutorialStageClaimForgeFirstLevel.DoMenuActions`
        /// 里 `LiveOps.Forge.items → First(...) → ForgeWindowTab.SelectArmy(army)` 那一步的等价物
        /// （`ForgeData.HasToCollect` = `GetLevelState == ToCollect` 那一支）。没有 ⇒ null（原版那一刻不挂指针）。</summary>
        public static string FirstClaimableForgeArmy()
        {
            var armies = ForgeData.Armies;
            for (int i = 0; i < armies.Length; i++)
                if (ForgeData.HasToCollect(armies[i])) return armies[i];
            return null;
        }

        // ============================================================ 原版 `PlayerDataManager` 的教程完成谓词族（账 348 / 379 / 424）
        // 判据（🥇 现读 2026-10-28）：
        //   · `PlayerDataManager__IsTutorialIndexCompleted.c` = 从「活跃活动数据字典」(`GetActiveEvent().Data+0x70`)
        //     里 `ContainsKey(index.ToString())` ⇒ 返回其 bool（键 = 教程下标字符串，值 = 是否完成）。
        //   · `PlayerDataManager__FirstTwoTutorialCompleted.c` = `IsTutorialIndexCompleted(0) && IsTutorialIndexCompleted(1)`。
        //   · `PlayerDataManager__AllTutorialsCompleted.c` = `*(int*)(*(this+0xF8)+0x18) == 活动数据字典.Count`（**数 key、不看 value**）。
        // 我们的等价物：原版把「按 stageId/index 记完成」存进远端 profile；本仓**同一形状**落在
        //   `PlayerPrefs["WfMenuTutorial.Done.<stageId>"]`（见文件头）；下标 = 菜单 FTUE 阶段序（`MenuTutorialStages`）。
        // 🔴 2026-10-28 B91_R2 就地订正（铁律 5）：原版 index 是**战斗教程**的下标 —— `PlayerDataManager.tutorialStages`（`+0xF8`）
        //   元素类型 = `TutorialStage`（dump.cs:42050，脚本战斗场景），与菜单 FTUE 的 `FlowTutorialStage`（dump.cs:89835）是**两个类**。

        /// <summary>第 `tutorialIndex` 个教程阶段是否完成（= 原版 `PlayerDataManager.IsTutorialIndexCompleted(int)`）。
        /// 原版读活跃活动数据字典；我们读同一形状的 `PlayerPrefs` 完成位（`IsCompleted` 的 public 读口）。</summary>
        public static bool IsTutorialIndexCompleted(int tutorialIndex) => IsCompleted(tutorialIndex);

        /// <summary>所有教程阶段都完成（= 原版 `PlayerDataManager.AllTutorialsCompleted()`：`tutorialStages.Length == 活动数据字典.Count` —— **数 key、不看 value**；本仓 Done 位 set 即 true ⇒ 数 Done 位 ≡ 数 key）。</summary>
        public static bool AllTutorialsCompleted()
        {
            int done = 0;
            for (int i = 0; i < MenuTutorialStages.Count; i++) if (IsCompleted(i)) done++;   // 数 key、不看 value（原版 dict.Count）
            return done == MenuTutorialStages.Count;                                          // 原版 = tutorialStages.Length == dict.Count
        }

        /// <summary>前两个教程阶段都完成（= 原版 `PlayerDataManager.FirstTwoTutorialCompleted()`：
        /// `IsTutorialIndexCompleted(0) &amp;&amp; IsTutorialIndexCompleted(1)` —— 原版体逐句现读）。</summary>
        public static bool FirstTwoTutorialCompleted()
            => IsTutorialIndexCompleted(0) && IsTutorialIndexCompleted(1);

        // ============================================================ 2026-10-29（B94_B7）追加在类尾
        /// <summary>某一阶段（按 <see cref="MenuTutorialStageDef"/>）完成了吗 —— **公开读口**，
        /// 给 `Shell/MenuTutorialManager.cs` 的 `HasFirstDeck()` 用（它原来直接读 `PlayerPrefs`，
        /// 而完成位自 2026-10-29 起住在 `DemoData.tutorialsCompleted` ⇒ 直接读 Prefs 会**读不到新档**）。
        /// <para>语义 = 私有 <c>IsCompleted(i)</c>：新档优先、旧档兜底。⛔ 别在调用点自己再判一遍（两处写同一条规则）。</para></summary>
        public static bool IsStageCompleted(MenuTutorialStageDef d)
        {
            // 会话469：旧 Prefs 兜底改走 ReadDoneKey → TutorialPrefScope（按活动产品档隔离；DemoData 仍是最先读的随档真源）。
            return ReadDoneKey(DoneKey(d));
        }

        // ============================================================ 2026-10-29（B94_B18）追加在类尾
        /// <summary>= 原版 `GameObjectUniqueIdentifier.Awake` 的**自注册那一跳**，给「建节点的人」显式调
        /// （原版组件自己 `Awake`；本仓没有能挂的 `MonoBehaviour`，见 `MenuDraw.cs` 的 `MenuUniqueIds` 段）。
        /// <para>🔴 **为什么先摘旧的**：原版那颗组件 `OnDestroy` 自己会 `Unregister`；我们的节点是**裸 `Transform`**
        /// ⇒ 销毁时**没人替它摘**。而运行期的销毁是**延迟**的（`MainMenuRuntime.DestroySafe` 走 `Destroy`），
        /// 重建那一瞬旧的还 `activeAndEnabled` ⇒ 直接 `Register` 会打一条 `Duplicate Id` 的 **`LogError`**
        /// （左栏 / 模式卡每次滚动重排都会来一条）。这里先把旧那条摘掉 —— 净效果与「旧组件 `OnDestroy` 先跑」相同。</para>
        /// <para>⚠️ `<paramref name="id"/>` 为空 / <paramref name="node"/> 为 null ⇒ **什么都不做**（原版 `Awake`
        /// 对空 id 只打一条告警、不登记；那条告警仍由 `MenuUniqueIds.Register` 负责，这里不重复打）。</para>
        /// <para>🔴 **与 `MenuUniqueIds.Find` 那处「命中但值 null」差异的结论（B6 顺带发现 · B18 现核，⛔ 别改行为）**：
        /// 原版 `Find` 在「表里命中了、但那个值已是 null/已销毁」时落到 `((Component)v).gameObject` ⇒ **NRE**；
        /// 我们 `Find` 回 null（全工程「出声不崩」口径）。**这一支在本仓不可观测**，理由两条：
        /// ① 原版那颗组件 `OnDestroy` **总会先把自己摘掉** ⇒ 表里根本不会留着已销毁的条目，那一支在原版里也进不去；
        /// ② 我们这边即使留了 stale 条目（没有 `OnDestroy` 那一跳），`Find` 回 null 与「原版先摘掉 ⇒ 查不到」**净效果相同**。
        /// ⇒ 保持现状（回 null），只在文档里写死，⛔ 别为了「照抄 NRE」去抛。</para></summary>
        public static void RegisterUnique(string id, Component node)
        {
            if (string.IsNullOrEmpty(id) || node == null) return;
            var prev = MenuUniqueIds.FindComponent(id);
            if (prev != null && !ReferenceEquals(prev, node)) MenuUniqueIds.Unregister(id, prev);
            MenuUniqueIds.Register(id, node);
        }

        /// <summary>页签 → 原版唯一 id（判据 → `判据/B94_B6_判据补全.md` §6：那四颗页签钮上的
        /// `GameObjectUniqueIdentifier.id` 逐条实读）。没有对应 id 的页签 ⇒ `null`（`RegisterUnique` 会跳过）。</summary>
        public static string TabUniqueIdOf(WindowTabType type)
        {
            switch (type)
            {
                case WindowTabType.Missions: return "RewardsMenu_MissionsButton";
                case WindowTabType.Campaign: return "RewardsMenu_CampaignButton";
                case WindowTabType.Forge: return "RewardsMenu_ForgeButton";
                case WindowTabType.CollectionCards: return "CollectionCardsButton";
                default: return null;
            }
        }

        // ============================================================ 2026-10-31（B106_W38）追加在类尾
        // 🔶 自己设计（非原版）：`MarkStageDone` 的 `isPlaying` 闸**可以被自检口临时绕过**（`_allowNonPlayWrite`）
        //   · 为什么必须自定：`FP-TUT-05` 要在编辑器批处理里验「完成位真的写进档」，而批处理 `Application.isPlaying == false`
        //     ⇒ `B106_W29` 只能绕道反射 + `DemoDataStore.SetTutorial`（其报告 §2·3）；这里补一个**只许自检调**的显式口
        //   · 谁定的：调度台 2026-10-31 裁定（`B106_W29` §4·2 提出）
        //   · ⛔ 生产代码不许调 `MarkStageDoneForTest`（它会写玩家存档）；唯一设置点 = 那个方法的 `try/finally`
        static bool _allowNonPlayWrite;

#if UNITY_EDITOR   // 🔶 自己设计（非原版）：测试口**只在编辑器程序集里存在**（player 构建编不进去 ⇒ 不可能被生产误用）· 调度台 2026-10-31 裁定
        /// <summary>自检专用口（⛔ 非原版件、⛔ 生产代码不许调）：**绕过 `isPlaying` 闸**，但**仍走真实的
        /// <see cref="MarkStageDone"/> 逻辑**（同一条 `for` → `MarkCompleted(i)` → 同一把键 / 同一读口 / 同一条成功日志）。
        /// <para>实现 = 置一次 <c>_allowNonPlayWrite</c>（`try/finally` 还原）⇒ `MarkStageDone` 只多一条 `&amp;&amp; !_allowNonPlayWrite`，
        /// 方法体其余**逐句不变**（⛔ 不是复制一份循环逻辑 —— 两处写同一条规则迟早不一致）。</para>
        /// <para>⚠️ 非播放态先打一条**标明「测试口」**的日志，再走 `MarkStageDone` ⇒ 产物里一眼分得清
        /// 「这是自检写的」与「玩家真进度」。</para></summary>
        public static bool MarkStageDoneForTest(MenuTutorialStageId id)
        {
            bool prev = _allowNonPlayWrite;
            _allowNonPlayWrite = true;
            try
            {
                if (!Application.isPlaying)
                    Debug.Log("[MenuTutorial] ［测试口］`MarkStageDoneForTest(" + id + ")`：非播放态、**绕过 `isPlaying` 闸**，"
                            + "仍走真实的 `MarkStageDone` 逻辑（会写存档 —— 只许自检调用）");
                return MarkStageDone(id);
            }
            finally { _allowNonPlayWrite = prev; }
        }

        /// <summary>自检专用口（⛔ 非原版件、⛔ 生产代码不许调）：**绕过 `Attach` 的 `isPlaying` 闸**，
        /// 仍走真实的 <see cref="Attach"/> 逻辑（同一份实例复用 / `_menu` 绑 / `StartFlow` 判定）。
        /// <para>实现 = 置一次 <c>_allowNonPlayWrite</c>（`try/finally` 还原）⇒ 与 <see cref="MarkStageDoneForTest"/> 同一套绕过手法；
        /// `Attach` 只多一条 `&amp;&amp; !_allowNonPlayWrite`，方法体其余**逐句不变**。</para>
        /// <para>⚠️ 返回的实例会写静态 `_instance`（`Attach` 的既定行为）⇒ 收尾必须调 <see cref="ResetInstanceForTest"/>，
        /// 否则下一条自检会复用到已被销毁的实例。</para></summary>
        public static MenuTutorialFlow AttachForTest(MainMenuRuntime menu)
        {
            bool prev = _allowNonPlayWrite;
            _allowNonPlayWrite = true;
            try
            {
                var f = Attach(menu);
                if (f != null) { f._active = false; f._index = -1; }   // 测试自己推进（⛔ 不自动 StartFlow ⇒ 不写 PlayerPrefs）
                return f;
            }
            finally { _allowNonPlayWrite = prev; }
        }

        /// <summary>自检专用口：清掉静态 `_instance`（`Attach` 写进去的那一份）。收尾调 <see cref="AttachForTest"/> 之后用它。</summary>
        public static void ResetInstanceForTest() { _instance = null; }

        /// <summary>自检专用口：注入一次「点击位置」（= 原版 `MousePositionDebug.GetMouseClickPosition()` 的返回值）。</summary>
        public static void SetClickPositionForTest(Vector2 px) { _lastClickPx = px; _hasClickPx = true; _warnedNoClickPx = false; }
        /// <summary>自检专用口：清掉「点击位置」（模拟「一次都没点过 / 无鼠标设备」）。</summary>
        public static void ClearClickPositionForTest() { _lastClickPx = Vector2.zero; _hasClickPx = false; _warnedNoClickPx = false; }
#endif

        // ============================================================ 点击位置（= 原版 `MousePositionDebug.GetMouseClickPosition()`）
        //
        // 【判据】`d:/2/tools/decomp_full/TutorialStageClaimForgeFirstLevel__DoMenuActions.c:148-150`：
        //   `uVar8 = UnityEngine_Rendering_MousePositionDebug__GetMouseClickPosition(); … AddPointer(item, uVar8, filterRaycast: 1)`
        //   ⇒ 锻造首级领取那一步的指针 `position` 传的是**运行时鼠标点击位置**，不是阶段表里的常量 offset
        //   （我们原来取 (0,0) 当等价实现）。`TutorialManager__AddPointerAction.c` 里那个参数的去向 =
        //   `Transform.set_parentInternal(target)` + `set_localPosition(position)`（**不保持世界位置**）
        //   ⇒ 它是**目标本地的像素偏移**，原版把屏幕坐标直接当它用 —— 这里**逐字照抄**，⛔ 不替原版「修好」。
        // ⚠️ 同一 API 的另两侧也在用（`AiScripted__ExecuteAction.c` / `CardCollider2D__SetColliderInHand.c`），
        //   语义都是「最近一次左键按下的屏幕位置」（y 向上）；y 轴在我们这一侧由 `PxPlusOffset` 取反。
        // ⚠️ 为什么记在 `Update`：原版读的是「**最后一次点击**」的位置 —— 玩家点页签 → 窗变化 → 指针重算，
        //   两者至少隔一帧 ⇒ 每帧记按下沿就等价。`Mouse.current == null`（批处理 / 无鼠标设备）⇒ 保持「没有」。
        // ⚠️ 新成员一律追加在**类尾**（本文件账落点最深到 :1220，插在中间会让整片行号漂）。

        static Vector2 _lastClickPx;
        static bool _hasClickPx;
        static bool _warnedNoClickPx;

        /// <summary>最近一次左键按下的屏幕位置（= 原版 `GetMouseClickPosition()`；没有 ⇒ `(0,0)`，用 <see cref="HasLastClickPosition"/> 区分）。</summary>
        public static Vector2 LastClickPositionPx { get { return _lastClickPx; } }
        /// <summary>这一趟**记到过**点击位置没有（批处理 / 无鼠标设备恒 false）。</summary>
        public static bool HasLastClickPosition { get { return _hasClickPx; } }
        /// <summary>「没有点击位置 ⇒ 退回 (0,0)」那条警告打过没有（自检读口；只打一次）。</summary>
        public static bool MissingClickPositionWarned { get { return _warnedNoClickPx; } }

        void RecordClickPosition()
        {
            // ✅ 已复刻（2026-11-05 · B144-A · 迁旧 Input Manager）：`Mouse.current`/`position` → `Input.mousePresent`/`Input.mousePosition`，1:1
            if (!Input.mousePresent) return;
            if (!Input.GetMouseButtonDown(0)) return;
            _lastClickPx = Input.mousePosition; _hasClickPx = true; _warnedNoClickPx = false;
        }

        /// <summary>深目标（第三步那一路）用的 offset：锻造首级领取 = **点击位置**，其余 = 阶段表里的 `DeepOffset`。
        /// <para>判据 = `TutorialStageClaimForgeFirstLevel__DoMenuActions.c:148-150`（`AddPointer(item, GetMouseClickPosition(), 1)`）。
        /// ⛔ 只有 `ClaimForgeFirstLevel` 的那一颗是点击位置 —— 别把这条推广到别的阶段（那会把常量 offset 全废掉）。</para></summary>
        public static Vector2 DeepPointerOffsetFor(MenuTutorialStageDef def)
        {
            if (def == null) return Vector2.zero;
            if (def.DeepTarget == MenuTutorialTargetKind.ForgeClaimButton
                && def.Id == MenuTutorialStageId.ClaimForgeFirstLevel)
                return ForgeClaimPointerOffset();
            return def.DeepOffset;
        }

        /// <summary>锻造首级领取的指针 offset = 点击位置；没有记录 ⇒ `(0,0)` + **出声一次**（⛔ 不静默）。</summary>
        static Vector2 ForgeClaimPointerOffset()
        {
            if (_hasClickPx) return _lastClickPx;
            if (!_warnedNoClickPx)
            {
                _warnedNoClickPx = true;
                Debug.LogWarning("[MenuTutorial] 锻造首级领取阶段：**没有**记录到鼠标点击位置 ⇒ 指针 offset 退回 (0,0)"
                               + "（原版 `MousePositionDebug.GetMouseClickPosition()` 在无鼠标/批处理下同样返零；本警告只打一次）");
            }
            return Vector2.zero;
        }

        /// <summary>指针指尖 = 目标中心 + offset。**y 取反**：原版 `TutorialPointerData.offset` 是目标本地 y 向上，
        /// 我们的设计像素 y 向下（`RefreshPointer` 里原来那句 `new Vector2(off.x, -off.y)`）。</summary>
        public static Vector2 PxPlusOffset(Vector2 p, Vector2 off) { return new Vector2(p.x + off.x, p.y - off.y); }
    }

    /// <summary>会话469 · 教程进度 PlayerPrefs 键的「活动产品档」作用域（<see cref="MenuTutorialFlow"/> 与 <see cref="WildcardTutorial"/> 的唯一键规则）。
    /// <para>根因（真缺）：<c>WfMenuTutorial.Skipped</c> / <c>WfMenuTutorial.Done.*</c> / <c>WfWildcardTutorial.Done</c> 原来都是设备级全局键 ⇒
    /// 账号 A 跳过/完成后回游客或换账号 B 会继承。产品档模式（<see cref="SaveRoot.ProfileModeActive"/>：真实 Player 恒真；Editor 自检仅 <c>ProductProfilesForTest</c> 强制）
    /// 下，PlayerPrefs 键改为 <c>WfProfile.&lt;activeKey&gt;.&lt;逻辑键&gt;</c>。<c>activeKey</c> 的唯一真源 = <see cref="AccountIdentityStore.ActiveKey"/>
    /// （<c>guest</c> / <c>acct-OFFLINE##########</c>，与 <c>profiles/&lt;activeKey&gt;</c> 目录同一把键，见 SaveRoot.Path → AccountIdentityStore.EnsureBoot）。
    /// Editor 旧宿主（产品档模式关）仍用原逻辑键，既有自检/旧宿主行为不变。</para>
    /// <para>迁移语义：旧全局键只在**活动档 = guest** 且分档键不存在、旧全局键存在时读一次：读出 → 写 guest 分档键 → 删旧全局键 → PlayerPrefs.Save + 一行日志。
    /// 账号档从不读旧全局键、不删旧全局键（不继承游客/其他账号的历史设备级值；旧键留给 guest 自己来迁）。</para>
    /// <para>🔶 自己设计（非原版 · 本地存储适配）：原版进度在远端 profile；两档 PlayerPrefs 键名是本仓适配。⛔ 生产代码不许碰 *OverrideForTest；仅自检把它们指到独立测试命名空间并在 finally 还原 null + 清测试键。</para></summary>
    public static class TutorialPrefScope
    {
        /// <summary>产品档键前缀（最终键 = <c>WfProfile.</c> + activeKey + <c>.</c> + 原逻辑键）。</summary>
        public const string ProfilePrefix = "WfProfile.";

        /// <summary>仅自检：分档键前缀改写（null = 生产 <see cref="ProfilePrefix"/>）。</summary>
        public static string ScopedPrefixOverrideForTest;
        /// <summary>仅自检：旧全局键前缀改写（null = 生产空串，即原键名逐字不变）。</summary>
        public static string LegacyPrefixOverrideForTest;

        /// <summary>是否按产品档隔离键（真实 Player 恒真；Editor 旧宿主默认假 ⇒ 旧逻辑键）。</summary>
        public static bool IsProductScoped { get { try { return SaveRoot.ProfileModeActive; } catch { return false; } } }

        /// <summary>当前活动产品档键：<c>guest</c> 或 <c>acct-OFFLINE##########</c>（AccountIdentityStore.ActiveKey 已校验；异常/空回落 guest）。</summary>
        public static string ActiveProfileKey()
        {
            string k = null;
            try { k = AccountIdentityStore.ActiveKey; } catch { }
            if (string.IsNullOrEmpty(k)) return AccountIdentityStore.GuestKey;
            if (k == AccountIdentityStore.GuestKey) return k;
            if (k.StartsWith("acct-", System.StringComparison.Ordinal) && AccountIdentityStore.ValidPid(k.Substring(5))) return k;
            return AccountIdentityStore.GuestKey;
        }

        /// <summary>旧设备级全局键名（生产 = 原逻辑键；仅自检可加测试前缀）。</summary>
        public static string LegacyKey(string logicalKey) { return (LegacyPrefixOverrideForTest ?? "") + logicalKey; }

        /// <summary>某档的 PlayerPrefs 键名（生产 = <c>WfProfile.&lt;activeKey&gt;.&lt;logicalKey&gt;</c>）。</summary>
        public static string ScopedKey(string logicalKey, string activeKey) { return (ScopedPrefixOverrideForTest ?? ProfilePrefix) + activeKey + "." + logicalKey; }

        /// <summary>活动档实际读写用的键（产品档 = 分档键；Editor 旧宿主 = 旧逻辑键）。</summary>
        public static string KeyForActiveProfile(string logicalKey) { return IsProductScoped ? ScopedKey(logicalKey, ActiveProfileKey()) : LegacyKey(logicalKey); }

        /// <summary>清旧全局键（DeleteAllProgress）是否该动设备级 v1 旧键：旧宿主或 guest 档才动；账号档不动。</summary>
        public static bool ShouldTouchLegacyGlobals { get { return !IsProductScoped || ActiveProfileKey() == AccountIdentityStore.GuestKey; } }

        /// <summary>写活动档的键（写路径：SkipAll / SetSkippedForDebug / WildcardTutorial 完成位）。调用方自行 PlayerPrefs.Save。</summary>
        public static void SetInt(string logicalKey, int value) { PlayerPrefs.SetInt(KeyForActiveProfile(logicalKey), value); }

        /// <summary>读活动档整数（只读兜底 + guest 一次性迁移旧全局键）。<paramref name="usedKey"/> 回传实际读的键，<paramref name="migrated"/> = 本次是否做了旧→guest 迁移。</summary>
        public static int GetIntWithGuestLegacyMigration(string logicalKey, int fallback, out bool migrated, out string usedKey)
        {
            migrated = false;
            if (string.IsNullOrEmpty(logicalKey)) { usedKey = ""; return fallback; }
            if (!IsProductScoped) { usedKey = LegacyKey(logicalKey); return PlayerPrefs.GetInt(usedKey, fallback); }
            string active = ActiveProfileKey();
            string scoped = ScopedKey(logicalKey, active);
            usedKey = scoped;
            if (PlayerPrefs.HasKey(scoped)) return PlayerPrefs.GetInt(scoped, fallback);
            if (active != AccountIdentityStore.GuestKey) return fallback;        // 账号档：⛔ 绝不读旧全局键（不继承）
            string legacy = LegacyKey(logicalKey);
            if (!PlayerPrefs.HasKey(legacy)) return fallback;                     // 没有历史单档值 ⇒ 不建键、不写盘
            int v = PlayerPrefs.GetInt(legacy, fallback);
            PlayerPrefs.SetInt(scoped, v);
            PlayerPrefs.DeleteKey(legacy);                                        // 只迁一次：旧键移除，后续只认 guest 分档键
            PlayerPrefs.Save();
            migrated = true;
            Debug.Log("[TutorialPrefs] 旧全局键一次性迁移 → 档 guest：`" + logicalKey + "` = " + v + "（`" + legacy + "` → `" + scoped + "`；旧键已移除）");
            return v;
        }

        /// <summary>删活动档的键：旧宿主删旧逻辑键；产品 guest 删 guest 分档键 + 旧全局键（旧键归 guest）；产品账号只删该账号分档键。调用方自行 Save。</summary>
        public static void DeleteForActiveProfile(string logicalKey)
        {
            if (string.IsNullOrEmpty(logicalKey)) return;
            if (!IsProductScoped) { PlayerPrefs.DeleteKey(LegacyKey(logicalKey)); return; }
            string active = ActiveProfileKey();
            PlayerPrefs.DeleteKey(ScopedKey(logicalKey, active));
            if (active == AccountIdentityStore.GuestKey) PlayerPrefs.DeleteKey(LegacyKey(logicalKey));
        }
    }
}
