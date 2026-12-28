// DeckDefaultStore.cs — 「默认卡组」的存取层（卡组详情窗那颗按钮的后端）
//
// ==================================================================================================
//  🔶 自己设计（非原版）：原版没有「设为默认卡组」这颗按钮，也没有本文件这份表。
//  规格真源（只读）= `E:/warpforge/05_工具/mod/WfOfflineProbe/Probes/OnlineGameProbe.cs`（原版离线版的自设计）：
//    · `DefaultDeckFile = "wf_online_default_deck.txt"`（约 :10195）
//    · `SaveDefaultDeck / LoadDefaultDeckTable / LoadDefaultDeckId`（约 :14792+）
//    · `SetOnlineDefaultDeck`（约 :14595）· `DefaultDeckModeFor`（约 :14894）
//    · `Post_DeckInfoControlsInitialize / OnDefaultDeckButton`（约 :15259+）
//  那边写的是 `Application.persistentDataPath/wf_online_default_deck.txt`，纯文本三列：
//      第 1 行 = 本机 PlayFabId（owner）
//      其余行 = `模式|卡组id|卡组名`（模式 = PlayModes 整数；经典 0 / 冲突 13 …）
//  旧格式（第 1 行 owner，第 2 行 id，第 3 行 name，没有 `|`）读的时候按**经典模式**迁移。
//  读表时 owner 与当前本机不符 ⇒ **整张表不当默认**（换账号隔离）；任一侧为空则不做这道比较。
//
//  ── D4 这边改成了什么（为什么不是照抄文件名）────────────────────────────────────────────────
//  · **落盘走统一中央存档 `SaveCenter`**（key = `_ours_DeckDefaults`）⇒ 文件实际在
//        `SaveRoot.Path/WarpforgeSave/_ours_DeckDefaults.json`
//    `SaveCenter` 自己跟随 `SaveRoot`（`C:\warpforgesave` / `%USERPROFILE%\warpforgesave` / env 隔离根
//    `WF_REPLICA_SAVE_ROOT` / 自检 `SaveCenter.OverrideRoot`）。以后账号存档要按账号换根 / 换 key 前缀时，
//    本文件一个字不用改就会跟着走；⛔ 这里**不直接碰** `Application.persistentDataPath`，也不自己拼目录。
//  · **不复用原文件名 `wf_online_default_deck.txt`**：那是离线版 mod 在它自己的 persistentDataPath 里写的纯文本，
//    与 D4 的中央 JSON 格式互不兼容；D4 从来不写那个名字，新文件也不叫那个名字 ⇒ 零冲突。
//    旧格式兼容 = `ImportLegacyText / ImportLegacyFile`（纯文本 → 本表；D4 不会自动去读别的程序的目录）。
//  · **owner**：原版存 PlayFabId。D4 目前没有登录态的 PlayFabId；这里存 **`ProfileData.LocalPlayerId`**
//    （离线本地 ID，`LOCAL-…`，它自己也在 `SaveCenter` 的 `_ours_LocalPlayerId` 里 —— 同样随存档根/隔离根走）。
//    它**不是** PlayFabId、也**不是**云账号 pid；等账号体系落地后，调用方/接线上层可以把 `OwnerProvider`
//    指到真正的账号身份（置回 `null` 即恢复本地 ID）。⚠️ 与 `ProfileData.LocalPlayerId` 的注释一致：
//    离线本地 ID 不参与云账户；「按账号隔离」目前靠的是将来的**存档根隔离**，owner 列是第二道防线。
//  · **不改原版事件字段 `PlayEventSaveGame.defaultDeckId`**（`Shell/PlayEvent.cs` 的 `GetEventDeck()` 仍读它）：
//    那是原版的「每活动卡组槽」，与这份**按模式分开**的自设计默认卡组是两回事，互不读写。
//
//  ── 语义（逐条照 `OnlineGameProbe.cs`，差异另行标出）───────────────────────────────────────────
//  · 按模式分开存：每个 `PlayModes` 整数一格。点击卡组详情窗的「默认卡组」⇒ 存给哪个模式？
//      原版 `DefaultDeckModeFor`：正在房间里 ⇒ **本局房间模式**；否则 ⇒ **卡组自己的 `GameMode`**（<0 或读不到 ⇒ 经典 0）。
//      D4 没有离线版那套自带房间 UI ⇒ `DeckInfoPopup` 点击时不传房间模式（见 `SetDefault(deck, out why, roomMode = -1)`）；
//      以后若接上房间/匹配层，可在该层调用时把当前房间模式作为 `roomMode` 传入（与 `_roomGameMode` 同义）。
//  · 点击无二次确认、无成功弹窗、**不自动关窗**（原版离线版 PC 的 `OnDefaultDeckButton` 只写盘 + 日志；
//    ⚠️ 安卓 JS 版 `deckdefault.js` 是另一套实现：只写事件、写成功自动关窗 —— 本文件按 PC 规格真源）。
//  · 写入表是「读旧表（owner 过滤后）→ 替换该模式一格 → 整表写回」；换账号后首次点击会把旧 owner 的表整张替换掉
//    （旧 owner 的条目不会保留，与原来的 `SaveDefaultDeck` 一致）。
//  · 读默认 id 的原版读点全在离线版自己的在线房间链里（`ResolveDeckForMatch` / 选卡组 / 房间卡组图…）；
//    那些属于离线版 mod 的房间 UI。D4 没有同名房间层 ⇒ 这里只提供查询/校验 API，不直接改任何对局入口。
//
//  ── 落盘形态（`SaveCenter.Set<DeckDefaultFile>` 自动套 `_v` 信封）───────────────────────────────
//      {"_v":1,"schema":"wf_d4_deck_defaults","format":1,"owner":"LOCAL-…",
//       "entries":[{"mode":0,"deckId":"…","deckName":"…","owner":"LOCAL-…","savedAtUtc":"…"}]}
//    `mode` / `deckId` / `deckName` = 原版三列；`owner` / `savedAtUtc` 为 D4 便于诊断而加的字段。
//    `entries` 按 mode 升序写（只是可读性；读表语义 = 同模式后者覆盖，与原来的 Dictionary 赋值一致）。
//  · ⛔ 不缓存：每次现读 `SaveCenter` ⇒ 换 `OverrideRoot` / 换账号根 / 隔离根后不会拿到旧主人的表。
//
//  ── 给其他流程用的 API（供在线/房间/匹配以后接「该模式优先用默认卡组」）─────────────────────────
//      string id = DeckDefaultStore.DeckIdFor(mode);                       // 原始 id（owner 已过滤）
//      DeckDefaultStore.TryGet(mode, out DeckDefaultEntry e);              // id + name + mode + owner
//      DeckDefaultStore.TryResolve(mode, out PlayerDeck deck, out int idx, out string why);
//          // true = 有默认、属于当前 owner、卡还在库里、卡自己的 GameMode 与 mode 相符、过 `DeckRules.Validate`；
//          // false = 没默认 / 已删 / 不合法 / 换了账号 ⇒ **调用方照旧回落自己原来的选卡组逻辑**（原版就是这么回落的）。
//      DeckDefaultStore.ModeForDeck(deck, roomMode);                       // 存给哪个模式
//      DeckDefaultStore.SetDefault(deck, out why[, roomMode]);             // 卡组详情窗那颗按钮走这里
//      DeckDefaultStore.Changed += (mode, deckId) => { … };                // 可选：以后房间层用来「立刻把本局卡组换成新默认」
//  未接点（如实记）：D4 的 `LiveOpsEventWindow` / `NetMatchmaking` / `PlayEvent.defaultDeckId` 都不在本文件的
//  白名单内、语义也各自是原版活动槽 ⇒ 本批**没有**把它们改成读这里；练习/离线流程一字未动。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using RuleEngine;

namespace CardPresentation
{
    /// <summary>一个模式下的默认卡组记录（字段 = 原版离线版 `模式|卡组id|卡组名` + D4 的 owner / 时间诊断）。</summary>
    [Serializable]
    public class DeckDefaultEntry
    {
        /// <summary>原版 `PlayModes` 整数（经典 0 / 冲突 13 …）。</summary>
        public int mode;
        /// <summary>卡组稳定身份（`PlayerDeck.DeckId`；D4 里由 `DeckLibrary.EnsureDeckId` 发/取）。</summary>
        public string deckId = "";
        /// <summary>设置时那一刻的卡组名（只作显示/诊断；解析一律认 id，⛔ 不按名找卡组）。</summary>
        public string deckName = "";
        /// <summary>保存时的 owner（见文件头：原版是 PlayFabId；D4 默认 = `ProfileData.LocalPlayerId`）。</summary>
        public string owner = "";
        /// <summary>保存时刻（UTC · ISO-8601 · 仅诊断，不参与任何判定）。</summary>
        public string savedAtUtc = "";
    }

    /// <summary>`_ours_DeckDefaults` 的 payload（`SaveCenter` 外层还会套 `_v`）。</summary>
    [Serializable]
    public class DeckDefaultFile
    {
        public string schema = DeckDefaultStore.SchemaId;
        public int format = DeckDefaultStore.FormatVersion;
        /// <summary>本机 owner（原版离线文件第 1 行）。换 owner ⇒ 整张表不当默认。</summary>
        public string owner = "";
        public List<DeckDefaultEntry> entries = new List<DeckDefaultEntry>();
    }

    /// <summary>
    /// 🔶 自己设计（非原版）：「默认卡组」按模式分表的存取层。完整出处 / 语义 / 差异见文件头。
    /// 全部静态、无缓存；写盘走 `SaveCenter`（原子写 + 未来版本保护 + 隔离根）。
    /// </summary>
    public static class DeckDefaultStore
    {
        /// <summary>中央存档 key（`_ours_` 前缀 = 本仓自定数据，`SaveKeys.IsKnown` 放行；形如 `_ours_EventDeckSlot`）。</summary>
        public const string Key = SaveKeys.OursPrefix + "DeckDefaults";
        /// <summary>D4 自己的 schema 标记（与离线版纯文本文件区分开）。</summary>
        public const string SchemaId = "wf_d4_deck_defaults";
        /// <summary>payload 形状版本（`SaveCenter` 的 `_v` 之外的第二重；当前只有 1）。</summary>
        public const int FormatVersion = 1;
        /// <summary>原版离线版的文件名（**只读规格说明 / 旧格式导入用**；D4 的落盘文件不叫这个）。</summary>
        public const string LegacyOfflineFileName = "wf_online_default_deck.txt";
        /// <summary>`roomMode` 缺省哨兵 = 「当前不在房间」⇒ 用卡组自己的 `GameMode`（与离线版 `_roomGameMode = -1` 同义）。</summary>
        public const int NoRoomMode = -1;

        static readonly object _gate = new object();
        static string _mismatchSaidFor;

        /// <summary>
        /// owner 身份来源。`null`（出厂）= <see cref="ProfileData.LocalPlayerId"/>（离线本地 ID，**不是** PlayFabId）。
        /// 账号体系落地后由上层改指真正账号 pid；⛔ 自检用完必须还原成 `null`。
        /// </summary>
        public static Func<string> OwnerProvider;

        /// <summary>最近一次读/写/导入失败的原因（成功或「只是没有默认」时为空串）。</summary>
        public static string LastError { get; private set; } = "";

        /// <summary>成功改变某个模式的默认之后触发（mode, deckId）。回调抛异常只记日志、不影响已落盘的结果。</summary>
        public static event Action<int, string> Changed;

        /// <summary>当前 owner（每次现问；取值异常 ⇒ 空串 + 出声一次性质由调用方日志承接）。</summary>
        public static string CurrentOwner
        {
            get
            {
                try
                {
                    var p = OwnerProvider;
                    if (p != null) { var s = p(); return s == null ? "" : s.Trim(); }
                    var id = ProfileData.LocalPlayerId;
                    return id == null ? "" : id.Trim();
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[DeckDefault] 取当前 owner 失败（按空 owner 处理，与离线版「任一侧为空不比较」同义）：" + e.Message);
                    return "";
                }
            }
        }

        /// <summary>实际落盘路径（`SaveRoot/SaveCenter` 当前的根；只读诊断/自检用）。</summary>
        public static string StoragePath { get { return SaveCenter.PathOf(Key); } }

        // ════════════════════════════════════════════════════════════════════════════════════════
        //  读（全部现读盘；owner 不符 ⇒ 当没有）
        // ════════════════════════════════════════════════════════════════════════════════════════

        /// <summary>读出当前 owner 名下的整张表（mode → 条目副本）。没存过 / owner 不符 ⇒ 空表（不算错误，`LastError` 为空）。</summary>
        public static Dictionary<int, DeckDefaultEntry> LoadAll()
        {
            lock (_gate)
            {
                var t = LoadTable(out bool _, out string problem);
                LastError = problem ?? "";
                return t;
            }
        }

        /// <summary>取某模式的默认记录（不存在 / owner 不符 / 读档坏 ⇒ false）。</summary>
        public static bool TryGet(int mode, out DeckDefaultEntry entry)
        {
            lock (_gate)
            {
                var t = LoadTable(out bool _, out string problem);
                LastError = problem ?? "";
                DeckDefaultEntry e;
                if (t.TryGetValue(mode, out e) && e != null) { entry = CloneOf(e); return true; }
                entry = null;
                return false;
            }
        }

        /// <summary>某模式的默认卡组 id；没有（或不属于当前 owner）⇒ 空串。</summary>
        public static string DeckIdFor(int mode)
        {
            DeckDefaultEntry e;
            return TryGet(mode, out e) ? (e.deckId ?? "") : "";
        }

        /// <summary>某模式默认卡组**保存时**的名字（只作显示/日志；要开打请用 <see cref="TryResolve"/>）。没有 ⇒ 空串。</summary>
        public static string DeckNameFor(int mode)
        {
            DeckDefaultEntry e;
            return TryGet(mode, out e) ? (e.deckName ?? "") : "";
        }

        /// <summary>这个模式下当前 owner 有没有记过默认。</summary>
        public static bool HasDefault(int mode)
        {
            DeckDefaultEntry e;
            return TryGet(mode, out e);
        }

        // ════════════════════════════════════════════════════════════════════════════════════════
        //  写
        // ════════════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// 卡组详情窗那颗「默认卡组」按钮的存入口：把 <paramref name="deck"/> 存为它所属模式的默认。
        /// <paramref name="roomMode"/>：`&gt;= 0` = 当前正处在某模式的房间里 ⇒ 存给那个模式（离线版 `DefaultDeckModeFor` 的第一支）；
        /// 缺省 <see cref="NoRoomMode"/> = 不在房间 ⇒ 用卡组自己的 `GameMode`（负数/缺失 ⇒ 经典 0）。
        /// 卡组还没有 id 时：若它是 `CollectionData` 库里那一个对象，就当场 `EnsureDeckId`（补发 + 落盘，和原版一样认 id 不认名）。
        /// 返回 false ⇒ `why` / <see cref="LastError"/> 有人话原因（调用方负责上屏，⛔ 不许静默）。
        /// </summary>
        public static bool SetDefault(PlayerDeck deck, out string why, int roomMode = NoRoomMode)
        {
            lock (_gate)
            {
                why = "";
                if (deck == null) return Fail("没有可保存的卡组（deck=null）", out why);
                int mode = ModeForDeck(deck, roomMode);
                string id = EnsureDeckId(deck);
                if (string.IsNullOrEmpty(id))
                    return Fail("卡组「" + (deck.Name ?? "") + "」还没有稳定 id（不在卡组库里？）⇒ 未保存", out why);
                return SetEntry(mode, id, deck.Name ?? "", out why);
            }
        }

        /// <summary>按「模式 + id + 名」直接设默认（离线版 `SaveDefaultDeck(mode, deckId, deckName)` 的同位口；也供迁移/测试）。</summary>
        public static bool SetDefault(int mode, string deckId, string deckName, out string why)
        {
            lock (_gate)
            {
                why = "";
                if (mode < 0) return Fail("模式号非法：" + mode, out why);
                string id = (deckId ?? "").Trim();
                if (id.Length == 0) return Fail("卡组 id 为空 ⇒ 未保存（与离线版 `string.IsNullOrEmpty(deckId)` 早退同义）", out why);
                return SetEntry(mode, id, deckName ?? "", out why);
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════
        //  解析（给在线 / 房间 / 匹配层接「该模式优先用默认卡组」用）
        // ════════════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// 「默认卡组」该存给哪个模式（🔶 对应离线版 `DefaultDeckModeFor`）：
        /// ① `roomMode &gt;= 0` ⇒ 房间模式；② 否则 `deck.GameMode &gt;= 0` ⇒ 卡组自己的模式；③ 再退经典 0。
        /// </summary>
        public static int ModeForDeck(PlayerDeck deck, int roomMode = NoRoomMode)
        {
            if (roomMode >= 0) return roomMode;
            if (deck != null && deck.GameMode >= 0) return deck.GameMode;
            return (int)RuleEngine.GameMode.Classic;
        }

        /// <summary>
        /// 该模式有没有一套**现在真能用**的默认卡组（只读）。`true` 当且仅当：
        /// 当前 owner 在该模式下有记录 → 按 id 在 `CollectionData` 找到那套 → 它的 `GameMode` == 查询的 mode →
        /// `DeckRules.Validate`（同 `PlayEventDeckSource.IsPlayableAt` 的那把尺）通过。
        /// `false` 时 `why` 说明原因（没默认 / owner 不符 / 卡组已删 / 模式不符 / 不合法），调用方照旧走原有选卡组回落。
        /// ⚠️ 与原版离线版的差别：多了「卡组自身 GameMode == 查询 mode」这一道闸（原版依赖房主界面保证选对模式；
        ///    D4 没有那层 UI，这里自己挡住跨模式串用 —— 与安卓 `deckdefault.js` 写事件前的模式谓词同向、更保守）。
        /// </summary>
        public static bool TryResolve(int mode, out PlayerDeck deck, out int deckIndex, out string why)
        {
            lock (_gate)
            {
                deck = null; deckIndex = -1; why = "";
                var table = LoadTable(out bool mismatch, out string problem);
                LastError = problem ?? "";
                if (problem != null) { why = problem; return false; }
                if (mismatch) { why = "默认卡组的 owner 与当前玩家不符 ⇒ 不当默认（换账号隔离）"; return false; }
                DeckDefaultEntry e;
                if (!table.TryGetValue(mode, out e) || e == null || string.IsNullOrEmpty(e.deckId))
                { why = "模式 " + mode + " 没有设过默认卡组"; return false; }
                int idx = CollectionData.IndexOfDeckId(e.deckId);
                if (idx < 0)
                { why = "默认卡组 id `" + e.deckId + "` 已不在卡组库（被删 / 旧身份）⇒ 回落原逻辑"; return false; }
                var d = CollectionData.Raw(idx);
                if (d == null) { why = "默认卡组 id `" + e.deckId + "` 取不到卡组对象"; return false; }
                if (d.GameMode != mode)
                { why = "记在模式 " + mode + " 下的默认卡组自身 GameMode=" + d.GameMode + " ⇒ 不拿来用"; return false; }
                try
                {
                    var lookup = CardDatabase.DeckLookup(CardDatabase.Load(), CollectionData.DeckAt(idx).Faction);
                    DeckError err = DeckRules.Validate(d, lookup, d.GameMode == (int)RuleEngine.GameMode.Skirmish);
                    if (err != DeckError.None)
                    { why = "默认卡组不合法：" + Loc.T(DeckRules.Describe(err)); return false; }
                }
                catch (Exception ex)
                { why = "默认卡组校验异常：" + ex.Message; return false; }
                deck = d; deckIndex = idx;
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════
        //  旧格式兼容（原版离线版纯文本 → 本表；D4 没有旧数据，不自动跑，只作手工迁移/自检口）
        // ════════════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// 把离线版 `wf_online_default_deck.txt` 的**文本内容**迁入中央存档（合并：同模式后者覆盖）。
        /// 规则逐条照 `LoadDefaultDeckTable`：第 1 行 owner；同一 owner 才读；`模式|id|名`；一条都解析不出且第 2 行非空
        /// ⇒ 按旧旧格式（第 2 行 id / 第 3 行 name）计入**经典模式 0**。owner 不符 ⇒ 不导入、`why` 说明。
        /// 本方法**只读传入字符串**，不会去猜任何外部路径。
        /// </summary>
        public static bool ImportLegacyText(string legacyText, out int imported, out string why)
        {
            lock (_gate)
            {
                imported = 0; why = "";
                string me = CurrentOwner;
                var legacy = ParseLegacyTable(legacyText, me, out bool mismatch, out string note);
                if (mismatch) return Fail("旧档 owner 与当前玩家不符 ⇒ 不导入（原版「换账号不当默认」）", out why);
                if (legacy.Count == 0)
                    return Fail(string.IsNullOrEmpty(note) ? "旧档里没有可导入的默认卡组" : note, out why);
                var table = LoadTable(out bool _, out string problem);
                if (problem != null) return Fail("当前默认卡组存档读取失败：" + problem, out why);
                foreach (var kv in legacy) table[kv.Key] = CloneOf(kv.Value);
                if (!WriteTable(table, out why)) return false;
                imported = legacy.Count;
                Debug.Log("[DeckDefault] 旧格式迁入 " + imported + " 条 ⇒ " + StoragePath);
                return true;
            }
        }

        /// <summary>读一个离线版旧档文件（纯文本）并走 <see cref="ImportLegacyText"/>。仅供显式的迁移入口 / 自检。</summary>
        public static bool ImportLegacyFile(string path, out int imported, out string why)
        {
            imported = 0; why = "";
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return Fail("旧档不存在：" + (path ?? "<null>"), out why);
            string text;
            try { text = File.ReadAllText(path, Encoding.UTF8); }
            catch (Exception e) { return Fail("读旧档失败：" + e.Message, out why); }
            return ImportLegacyText(text, out imported, out why);
        }

        // ════════════════════════════════════════════════════════════════════════════════════════
        //  内部
        // ════════════════════════════════════════════════════════════════════════════════════════

        static bool Fail(string msg, out string why)
        {
            LastError = msg ?? "";
            why = LastError;
            return false;
        }

        static DeckDefaultEntry CloneOf(DeckDefaultEntry e)
        {
            if (e == null) return null;
            return new DeckDefaultEntry
            {
                mode = e.mode,
                deckId = e.deckId ?? "",
                deckName = e.deckName ?? "",
                owner = e.owner ?? "",
                savedAtUtc = e.savedAtUtc ?? "",
            };
        }

        /// <summary>读中央存档并按 owner 过滤（`LoadDefaultDeckTable` 的 D4 版）。返回的条目全是新对象。</summary>
        static Dictionary<int, DeckDefaultEntry> LoadTable(out bool ownerMismatch, out string problem)
        {
            var table = new Dictionary<int, DeckDefaultEntry>();
            ownerMismatch = false; problem = null;
            try
            {
                if (!SaveCenter.Exists(Key)) return table;        // 正常首跑：没存过 = 空表，不刷「缺 key」日志
                var doc = SaveCenter.Get<DeckDefaultFile>(Key);
                if (doc == null)
                {
                    problem = "默认卡组存档读取失败（key `" + Key + "` · " + StoragePath + "）";
                    return table;
                }
                string storedOwner = (doc.owner ?? "").Trim();
                string me = CurrentOwner;
                if (!string.IsNullOrEmpty(storedOwner) && !string.IsNullOrEmpty(me)
                    && !string.Equals(storedOwner, me, StringComparison.Ordinal))
                {
                    ownerMismatch = true;
                    string sig = storedOwner + "→" + me;
                    if (_mismatchSaidFor != sig)
                    {
                        _mismatchSaidFor = sig;
                        Debug.Log("[DeckDefault] 存档 owner「" + storedOwner + "」≠ 当前「" + me
                                  + "」⇒ 整张表不当默认（原版离线版同款：换账号不继承）");
                    }
                    return table;
                }
                if (doc.entries != null)
                {
                    for (int i = 0; i < doc.entries.Count; i++)
                    {
                        var raw = doc.entries[i];
                        if (raw == null) continue;
                        string id = (raw.deckId ?? "").Trim();
                        if (id.Length == 0) continue;
                        string eo = (raw.owner ?? "").Trim();
                        if (eo.Length == 0) eo = storedOwner;
                        table[raw.mode] = new DeckDefaultEntry
                        {
                            mode = raw.mode,
                            deckId = id,
                            deckName = (raw.deckName ?? "").Trim(),
                            owner = eo,
                            savedAtUtc = raw.savedAtUtc ?? "",
                        };
                    }
                }
            }
            catch (Exception e)
            {
                problem = "读默认卡组存档异常：" + e.GetType().Name + ": " + e.Message;
                table.Clear();
            }
            return table;
        }

        /// <summary>改一格 + 整表写回（调用方已持锁）。</summary>
        static bool SetEntry(int mode, string deckId, string deckName, out string why)
        {
            why = "";
            var table = LoadTable(out bool _, out string problem);
            if (problem != null) Debug.LogWarning("[DeckDefault] 旧表读取有问题（" + problem + "）⇒ 按空表重写；原坏档由 SaveCenter 隔离为 .bak，不销毁");
            table[mode] = new DeckDefaultEntry
            {
                mode = mode,
                deckId = deckId,
                deckName = deckName ?? "",
                owner = CurrentOwner,
                savedAtUtc = DateTime.UtcNow.ToString("o"),
            };
            if (!WriteTable(table, out why)) return false;
            var h = Changed;
            if (h != null)
            {
                try { h(mode, deckId); }
                catch (Exception e) { Debug.LogWarning("[DeckDefault] Changed 订阅方抛异常（不影响已落盘的默认卡组）：" + e.Message); }
            }
            return true;
        }

        /// <summary>把整张表写成 `DeckDefaultFile` 并走 `SaveCenter.Set`（调用方已持锁）。</summary>
        static bool WriteTable(Dictionary<int, DeckDefaultEntry> table, out string why)
        {
            why = "";
            string me = CurrentOwner;
            var doc = new DeckDefaultFile
            {
                schema = SchemaId,
                format = FormatVersion,
                owner = me,
                entries = new List<DeckDefaultEntry>(),
            };
            var modes = new List<int>(table.Keys);
            modes.Sort();
            for (int i = 0; i < modes.Count; i++)
            {
                var e = table[modes[i]];
                if (e == null) continue;
                string id = (e.deckId ?? "").Trim();
                if (id.Length == 0) continue;
                doc.entries.Add(new DeckDefaultEntry
                {
                    mode = modes[i],
                    deckId = id,
                    deckName = e.deckName ?? "",
                    owner = me,                      // 整张表已归当前 owner（换账号后旧条目已被过滤掉）
                    savedAtUtc = e.savedAtUtc ?? "",
                });
            }
            bool ok;
            try { ok = SaveCenter.Set(Key, doc); }
            catch (Exception e) { return Fail("默认卡组存档写入异常：" + e.GetType().Name + ": " + e.Message, out why); }
            if (!ok)
                return Fail("默认卡组存档写入失败：" + (SaveCenter.LastWriteError ?? "未知原因") + "（`" + StoragePath + "`）", out why);
            LastError = "";
            var sb = new StringBuilder();
            for (int i = 0; i < doc.entries.Count; i++)
            {
                if (i > 0) sb.Append(" · ");
                sb.Append(doc.entries[i].mode).Append("→").Append(doc.entries[i].deckId);
            }
            Debug.Log("[DeckDefault] 🔶 已落盘 owner=" + (me.Length == 0 ? "<空>" : me) + " 共 " + doc.entries.Count
                      + " 条 [" + sb + "] ⇒ `" + StoragePath + "`");
            return true;
        }

        /// <summary>卡组还没有 id → 若它是 `CollectionData` 库里那一套就 `EnsureDeckId` 补发（返回最终 id；拿不到 ⇒ 空串）。</summary>
        static string EnsureDeckId(PlayerDeck deck)
        {
            if (deck == null) return "";
            string id = deck.DeckId ?? "";
            if (id.Length > 0) return id;
            int n = CollectionData.DeckCount();
            for (int i = 0; i < n; i++)
            {
                var d = CollectionData.Raw(i);
                if (!ReferenceEquals(d, deck)) continue;
                id = CollectionData.EnsureDeckId(i) ?? "";
                if (id.Length > 0 && string.IsNullOrEmpty(deck.DeckId)) deck.DeckId = id;
                return id;
            }
            return "";
        }

        /// <summary>
        /// 旧文本解析：逐行照 `OnlineGameProbe.LoadDefaultDeckTable`（含 owner 门与旧旧格式 → 经典 0 的迁移）。
        /// 只解析，不写盘。`note` = 诊断（旧格式迁移 / 无内容）。
        /// </summary>
        static Dictionary<int, DeckDefaultEntry> ParseLegacyTable(string text, string currentOwner, out bool ownerMismatch, out string note)
        {
            var outp = new Dictionary<int, DeckDefaultEntry>();
            ownerMismatch = false; note = null;
            if (text == null) return outp;
            string clean = text.TrimStart('\uFEFF');
            if (clean.Length == 0) return outp;
            string[] lines = clean.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
            if (lines.Length < 2) return outp;
            string owner = (lines[0] ?? "").Trim();
            string me = (currentOwner ?? "").Trim();
            if (!string.IsNullOrEmpty(owner) && !string.IsNullOrEmpty(me) && !string.Equals(owner, me, StringComparison.Ordinal))
            {
                ownerMismatch = true;
                note = "旧档 owner 与当前不符";
                return outp;
            }
            for (int i = 1; i < lines.Length; i++)
            {
                string line = (lines[i] ?? "").Trim();
                if (line.Length == 0) continue;
                int bar = line.IndexOf('|');
                if (bar <= 0) continue;
                int bar2 = line.IndexOf('|', bar + 1);
                string ms = line.Substring(0, bar).Trim();
                string id = (bar2 > bar ? line.Substring(bar + 1, bar2 - bar - 1) : line.Substring(bar + 1)).Trim();
                string nm = bar2 > bar ? line.Substring(bar2 + 1).Trim() : "";
                int m;
                if (!int.TryParse(ms, out m) || string.IsNullOrEmpty(id)) continue;
                outp[m] = new DeckDefaultEntry { mode = m, deckId = id, deckName = nm, owner = owner, savedAtUtc = "" };
            }
            if (outp.Count == 0)
            {
                // 旧格式（没有 `|`）：第 2 行 id、第 3 行 name ⇒ 按经典模式 0 迁移（旧版其实不分模式）。
                string legacyId = (lines[1] ?? "").Trim();
                if (legacyId.Length > 0)
                {
                    string legacyName = lines.Length > 2 ? (lines[2] ?? "").Trim() : "";
                    outp[0] = new DeckDefaultEntry { mode = 0, deckId = legacyId, deckName = legacyName, owner = owner, savedAtUtc = "" };
                    note = "默认卡组旧格式 ⇒ 迁移为经典模式 id=" + legacyId + " name=" + legacyName;
                }
            }
            return outp;
        }
    }
}
