// StructuredChoice_S0Offered.cs — 会话512 · Wave4 · D1 选择窗竖切 S1：**offered 生成模型**（只读 S0 → 局部只读快照）
//
// ── 这是什么 / 不是什么 ────────────────────────────────────────────────────────────────────────────────
//   原版出牌选择窗的**生产端**分两步（`d:/2/tools/decomp_full/`，本文件头注逐条给锚点）：
//     ① `BattleManager.GetChoiceFullPool(actingCard, …)`：从父卡 `RawCardScript.choicesDefinition` 取全池；
//     ② `BattleManager.GetChoiceOptions(actingCard, …, isBotAndNotReplay)`：对全池无放回随机抽
//        `n = min(choicesDefinition.maxTargets, full.Count)` 张 → **offered（随机序）**。
//   本文件只做 ①②：吃会话511 d1s0 导出的只读资源 `Resources/choice_definition_s0.json`（cards[].choicesDefinition 的
//   `targetsAffected / maxTargets / filterSpecificCards[].resolvedId`），用**真实 `ctx.GetRandomInt`** 生成 offered，
//   把 `fullPool / offered / RNG 消耗` 装进**局部只读快照** `ChoiceS0OfferedSnapshot` 返回。
//   ⛔ 不弹窗、不排序展示候选、不写 `ctx.CardChosenInSelection` / `ChoiceOptions` / `ChooseCardIds`、不执行任何选项载荷、
//      不碰 ca360 / ca100 / ca70 结算、不碰旧 D2a/D2b/StructuredChoice/EffectResolver —— 本会话**零调用点**，旧行为不变。
//   ⛔ 不预报未证形状：`ta==180 ∧ filterSpecificCards 空` 的动态池（`fullCardCollection` 域/序未对拍）→ `DynamicPoolUnresolved`
//      零 RNG；`ta!=180` 的原版 `GetTargets(choicesDefinition)` 支（单位目标 → raw 列表，不是本表直接给池）→ `NotTa180` 零 RNG；
//      specific 表里出现解不出的 PPtr → `SpecificEntryUnresolved` 零 RNG（封闭解码，不猜、不半执行）。
//
// ── 原版锚点（本次实读；行号 = d:/2/tools/decomp_full 当前文件）──────────────────────────────────────────
//   · `BattleManager__GetChoiceFullPool.c:33` `AbilityLogic__GetTargets(param_1,uVar8,param_2,param_2,param_3,0,0)`（先为其它 ta 备表）；
//     `:37` `lVar6 = *(longlong *)(lVar6 + 0x70)`（`filterSpecificCards`）；`:47-50` `if (iVar1 == 0xb4)`（ta==180）且表 null/Count==0
//     ⇒ `lVar6 = *(longlong *)(param_1 + 0x308)`（动态池 `cardsTargetedInChosenResolution`）；ta==180 且表非空 ⇒ **直接就是这张 PPtr 表**；
//     `:98` `Enumerable.Where`（lambdas `BattleManager.__c___GetChoiceFullPool_b__488_0.c:14,19`：`op_Inequality(x,null)` 且 `*(+0x38) != 0`
//     = uniqueId 非空）；`:113-114` `OrderBy`（`b__488_1.c:6` 键 `*(+0x38)` = uniqueId）+ `ToList`。
//     ⇒ fullPool = 声明表里 resolvedId 非空者，按 uniqueId **Ordinal 升序**（稳定；本模型同键重复保留声明序，字符串等值不可分辨）。
//   · `BattleManager__GetChoiceOptions.c:36` 先取全池并 `ToList` 留一份副本；`:42-44` `iVar1 = maxTargets(+0x40)`，`if (full.Count <= iVar1) iVar1 = full.Count`
//     ⇒ `n = min(maxTargets, full.Count)`；`:52-66` 每轮 `if (full.Count != 0)` → **一次** `BattleManager__GetRandomInt(param_1, 0, full.Count)`
//     （`:53`）→ `if (full.Count <= pick) pick = 0`（`:54-55`）→ `options.Add(full[pick])` → `full.RemoveAll(x => x == 被选)`（`:66`，按对象同一性，等价于同 raw 的 uniqueId 全删）；
//     `:72-106` 补足支：仅当 `options.Count < n` 且 `n - options.Count <= 副本.Count`：先从副本按 `LastIndexOf` 移除已入选项（按对象同一性），
//     再**不耗 RNG** 从副本头部逐张补到 n 张；正常唯一池（每轮只删 1 张）结构上不进此支 —— 本模型照样实现（重复 uniqueId 的真实行为）。
//   · `BattleManager__GetRandomInt` 转发到 `MatchData__GetRandomInt.c:19-25`：表空 ⇒ 0；`:20-22` `maxExcl <= minIncl + 1` ⇒ 返回 min、**不消耗**；
//     `:21-25` `idx = 游标 % 表长` → `v = 表[idx]` → 游标++ → 返回 `min + v % (maxExcl - minIncl)`。
//     ⇒ 池 P 取 K（K = min(maxTargets,P)，互异）：轮次剩余数 P, P-1, …, P-K+1；**只有剩余数 ≥ 2 的轮才耗 1 格**。
//        池3取3：调用 3 次、耗 2 格（最后一轮 GetRandomInt(0,1) 直接返回 0）；池4取3：调用 3 次、耗 3 格；K=0：0 次 0 耗；空池：0 次 0 耗。
//   · `BattleManager__GetChoiceOptions.c:110-113` 之后对 `options.Count <= n && !isBotAndNotReplay` 做 `Sort(SortByCostAndName)`；
//     本 S1 快照是**排序前的随机序**（= d1s0 探针读数口径；AI 档 `options[0]` 即随机序第一张）。展示排序 / 玩家点选 / 写回槽属 S2/S3，不在本文件。
//
// ── 写边界 / 存储 ────────────────────────────────────────────────────────────────────────────────────
//   · 唯一副作用：`ctx.GetRandomInt(0, remaining.Count)` 按原版次数推进 `ctx.RandomNumbersIndex`（`RngCalls` 次调用、`Draws` 格真实消耗）。
//     不写 `ctx.Events` / `ctx.RandomNumbers` 内容 / 棋盘 / 手牌 / 法力 / `Choice*` 任何格；不建 Player、不建 Unit。
//   · 快照是**局部返回值**（构造时拷贝数组）；无新增持久化/存档/ctx 字段。静态只有一份只读 S0 解码索引（装载半页在 `Data/StructuredChoiceS0Map.cs`）。
//   · 本文件在 `Core/` ⇒ 不碰 UnityEngine（仅 System）；离屏探针只编 Core 时 `LoadFromUnity` 的声明与调用一起被抹掉，
//     调用方仍可用 `Generate(ctx, file, parentId, out snap)` 或先 `InstallDecoded(file)`（与 RelatedCardData / TalentCardData 同一先例）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    /// <summary>S0 `choicesDefinition.filterSpecificCards[]` 的 PPtr 只读项（字段名 = 导出 JSON 键名）。</summary>
    [Serializable]
    public sealed class ChoiceS0PPtrDef
    {
        public int m_FileID;
        public long m_PathID;
        public string resolvedId;
    }

    /// <summary>S0 `cards[]` 中 offered 模型实际读取的列（JSON 里其它列未声明，JsonUtility 忽略）。</summary>
    [Serializable]
    public sealed class ChoiceS0CardDef
    {
        public string id;
        public string name;
        public int targetsAffected;
        public int maxTargets;
        public ChoiceS0PPtrDef[] filterSpecificCards;
    }

    /// <summary>`choice_definition_s0.json` 的封闭解码视图：只收 schema/version/cards（options 载荷属 S3，不在 S1）。</summary>
    [Serializable]
    public sealed class ChoiceS0FileDef
    {
        public string schema;
        public int version;
        public ChoiceS0CardDef[] cards;
    }

    /// <summary>offered 模型的结果状态。只有 <see cref="Resolved"/> 表示形状已证、快照里的池/抽取是原版口径。</summary>
    public enum ChoiceS0OfferStatus
    {
        /// <summary>封闭形状 `ta==180 ∧ filterSpecificCards 非空且全部解出`：已按原版生成 fullPool/offered（含 K=0 或空池的合法空结果）。</summary>
        Resolved = 0,
        /// <summary>S0 未装载（资源缺失 / 解码失败 / schema 不符）——不预报。</summary>
        TableNotLoaded,
        /// <summary>需要 RNG 但调用方没给 ctx —— 不预报、不消耗。</summary>
        NoContext,
        /// <summary>父卡 id 不在 S0 cards[]。</summary>
        ParentNotFound,
        /// <summary>`targetsAffected != 180`：原版走 `GetTargets(choicesDefinition)` 等别的池来源，不是本模型封闭形。</summary>
        NotTa180,
        /// <summary>`targetsAffected == 180` 且 `filterSpecificCards` 空/缺：动态池（`fullCardCollection` 域序未证）——不预报。</summary>
        DynamicPoolUnresolved,
        /// <summary>声明表非空但有 PPtr 解不出（resolvedId 空/null 或项为 null）：无法确定原版池成员——不预报。</summary>
        SpecificEntryUnresolved,
    }

    /// <summary>
    /// offered 生成的一次性**只读快照**（局部返回值；数组均在构造时拷贝，对外只暴露 IReadOnlyList）。
    /// 未决状态下 `FullPool`/`Offered`/`TableValuesUsed` 为空、`RngCalls = Draws = 0`、`CursorAfter == StartCursor`、`PlannedCount = -1`。
    /// </summary>
    public sealed class ChoiceS0OfferedSnapshot
    {
        readonly string[] _fullPool;
        readonly string[] _offered;
        readonly int[] _tableValuesUsed;

        ChoiceS0OfferedSnapshot(string parentCardId, ChoiceS0OfferStatus status, int targetsAffected, int maxTargets, int plannedCount,
                                string[] fullPool, string[] offered, int startCursor, int rngCalls, int draws, int cursorAfter, int[] tableValuesUsed)
        {
            ParentCardId = parentCardId;
            Status = status;
            TargetsAffected = targetsAffected;
            MaxTargets = maxTargets;
            PlannedCount = plannedCount;
            _fullPool = fullPool;
            _offered = offered;
            StartCursor = startCursor;
            RngCalls = rngCalls;
            Draws = draws;
            CursorAfter = cursorAfter;
            _tableValuesUsed = tableValuesUsed;
        }

        /// <summary>请求的父卡 id（原样回显）。</summary>
        public string ParentCardId { get; private set; }
        public ChoiceS0OfferStatus Status { get; private set; }
        /// <summary>真 = 封闭形状已解；此时 `FullPool` 是 Ordinal 升序全池、`Offered` 是随机抽取序。</summary>
        public bool IsResolved { get { return Status == ChoiceS0OfferStatus.Resolved; } }
        /// <summary>父卡 `choicesDefinition.targetsAffected`（父卡未找到时 0）。</summary>
        public int TargetsAffected { get; private set; }
        /// <summary>父卡 `choicesDefinition.maxTargets` 原值（未夹取；父卡未找到时 0）。</summary>
        public int MaxTargets { get; private set; }
        /// <summary>`n = min(maxTargets, fullPool.Count)`（已夹到 ≥0）；未决状态 = -1（未规划）。</summary>
        public int PlannedCount { get; private set; }
        /// <summary>全池：按 uniqueId Ordinal 升序（原版 `GetChoiceFullPool` 的 Where+OrderBy）。未决 = 空。</summary>
        public IReadOnlyList<string> FullPool { get { return _fullPool; } }
        /// <summary>offered：无放回随机抽取序（原版 `GetChoiceOptions` 排序前；AI 档取 [0]）。未决 = 空。</summary>
        public IReadOnlyList<string> Offered { get { return _offered; } }
        /// <summary>调用前 `ctx.RandomNumbersIndex`。</summary>
        public int StartCursor { get; private set; }
        /// <summary>实际调用 `ctx.GetRandomInt` 的次数（含剩余池=1 时不消耗的那次原版调用）。</summary>
        public int RngCalls { get; private set; }
        /// <summary>真实消耗的随机表格数 = `CursorAfter - StartCursor`（= `TableValuesUsed.Count`）。</summary>
        public int Draws { get; private set; }
        /// <summary>调用后 `ctx.RandomNumbersIndex`。</summary>
        public int CursorAfter { get; private set; }
        /// <summary>本次真实读到的预烧表值（按消耗顺序；即 `ctx.RandomNumbers[(StartCursor + j) % len]`）。</summary>
        public IReadOnlyList<int> TableValuesUsed { get { return _tableValuesUsed; } }

        internal static ChoiceS0OfferedSnapshot Unresolved(string parentCardId, ChoiceS0OfferStatus status, int targetsAffected, int maxTargets, int cursor)
        {
            return new ChoiceS0OfferedSnapshot(parentCardId, status, targetsAffected, maxTargets, -1,
                                               new string[0], new string[0], cursor, 0, 0, cursor, new int[0]);
        }

        internal static ChoiceS0OfferedSnapshot Resolved(string parentCardId, int targetsAffected, int maxTargets, int plannedCount,
                                                         List<string> fullPool, List<string> offered, int startCursor, int rngCalls, int cursorAfter, List<int> tableValuesUsed)
        {
            return new ChoiceS0OfferedSnapshot(parentCardId, ChoiceS0OfferStatus.Resolved, targetsAffected, maxTargets, plannedCount,
                                               fullPool.ToArray(), offered.ToArray(), startCursor, rngCalls, cursorAfter - startCursor, cursorAfter, tableValuesUsed.ToArray());
        }
    }

    /// <summary>
    /// D1 · S1 offered 生成模型（纯查询；无卡号白名单；唯一副作用 = 经 `ctx.GetRandomInt` 的真实 RNG 消耗）。
    /// </summary>
    public static partial class StructuredChoiceS0Offered
    {
        /// <summary>唯一接受的 S0 资源 schema / version（`choice_definition_s0.json`）。</summary>
        public const string Schema = "wf-choice-definition-s0-v1";
        public const int SchemaVersion = 1;
        /// <summary>原版 `TargetsAffected` 里「从卡池/点名表」那一档（`0xb4`）。</summary>
        public const int TargetsAffectedPool = 180;

        /// <summary>Unity 装载半页（`Data/StructuredChoiceS0Map.cs`：Resources + JsonUtility）；离屏只编 Core 时被抹掉。</summary>
        static partial void LoadFromUnity();

        // 只读 S0 解码索引（进程级；由 Data 半页懒装或 InstallDecoded 显式装）。不存任何对局/快照状态。
        static Dictionary<string, ChoiceS0CardDef> _installed;

        static void EnsureInstalled()
        {
            if (_installed != null) return;
            LoadFromUnity();
        }

        /// <summary>S0 是否已装载（会触发一次懒装）。</summary>
        public static bool IsInstalled { get { EnsureInstalled(); return _installed != null; } }

        /// <summary>已装载的父卡条数（S0 全量应为 1351）；未装载 = 0。</summary>
        public static int InstalledCardCount { get { EnsureInstalled(); return _installed == null ? 0 : _installed.Count; } }

        static bool IsSupported(ChoiceS0FileDef file)
        {
            return file != null && string.Equals(file.schema, Schema, StringComparison.Ordinal) && file.version == SchemaVersion
                   && file.cards != null && file.cards.Length > 0;
        }

        /// <summary>
        /// 装入一份已解码的 S0 视图（Data 半页调用；离屏测试也可直接把资源解成 <see cref="ChoiceS0FileDef"/> 后调用）。
        /// 只接受 `schema=="wf-choice-definition-s0-v1" ∧ version==1 ∧ cards 非空`；否则**不替换**已有表并返回 false。
        /// </summary>
        public static bool InstallDecoded(ChoiceS0FileDef file)
        {
            if (!IsSupported(file)) return false;
            var idx = new Dictionary<string, ChoiceS0CardDef>(StringComparer.Ordinal);
            for (int i = 0; i < file.cards.Length; i++)
            {
                ChoiceS0CardDef c = file.cards[i];
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                idx[c.id] = c;
            }
            if (idx.Count == 0) return false;
            _installed = idx;
            return true;
        }

        /// <summary>
        /// **生产入口（读已装载的 S0）**：按父卡 id 生成 offered 快照。
        /// S0 未装载 → `TableNotLoaded`；父卡不在表 → `ParentNotFound`；非封闭形状 → 对应未决状态（均零 RNG）。
        /// 封闭形状 → 经 <see cref="DrawOfferedFromPool"/> 真实消耗 `ctx.GetRandomInt`。
        /// </summary>
        public static ChoiceS0OfferStatus TryGenerate(BattleContext ctx, string parentCardId, out ChoiceS0OfferedSnapshot snapshot)
        {
            EnsureInstalled();
            Dictionary<string, ChoiceS0CardDef> idx = _installed;
            if (idx == null)
            {
                snapshot = ChoiceS0OfferedSnapshot.Unresolved(parentCardId, ChoiceS0OfferStatus.TableNotLoaded, 0, 0, ctx != null ? ctx.RandomNumbersIndex : 0);
                return ChoiceS0OfferStatus.TableNotLoaded;
            }
            ChoiceS0CardDef def = null;
            if (!string.IsNullOrEmpty(parentCardId)) idx.TryGetValue(parentCardId, out def);
            return Build(ctx, parentCardId, def, false, out snapshot);
        }

        /// <summary>
        /// **纯函数入口（显式给一份解码视图，不依赖静态装载）**：同一套封闭形状闸 + 排序 + 真实 RNG 抽取。
        /// `file` 为 null / schema 不符 → `TableNotLoaded`（零 RNG）。
        /// </summary>
        public static ChoiceS0OfferStatus Generate(BattleContext ctx, ChoiceS0FileDef file, string parentCardId, out ChoiceS0OfferedSnapshot snapshot)
        {
            bool supported = IsSupported(file);
            ChoiceS0CardDef def = null;
            if (supported && !string.IsNullOrEmpty(parentCardId))
            {
                for (int i = 0; i < file.cards.Length; i++)
                {
                    ChoiceS0CardDef c = file.cards[i];
                    if (c != null && string.Equals(c.id, parentCardId, StringComparison.Ordinal)) { def = c; break; }
                }
            }
            return Build(ctx, parentCardId, def, !supported, out snapshot);
        }

        static ChoiceS0OfferStatus Build(BattleContext ctx, string parentCardId, ChoiceS0CardDef def, bool tableMissing, out ChoiceS0OfferedSnapshot snapshot)
        {
            int cursor = ctx != null ? ctx.RandomNumbersIndex : 0;
            if (tableMissing || def == null)
            {
                ChoiceS0OfferStatus st = tableMissing ? ChoiceS0OfferStatus.TableNotLoaded : ChoiceS0OfferStatus.ParentNotFound;
                snapshot = ChoiceS0OfferedSnapshot.Unresolved(parentCardId, st, 0, 0, cursor);
                return st;
            }
            int ta = def.targetsAffected, maxTargets = def.maxTargets;
            // 原版 GetChoiceFullPool：只有 ta==180 才直接读这张 specific PPtr 表；ta==0(any) 的 11 张带表卡也不开窗（NeedsToChooseFromPool 首判 ta==0 ⇒ false）。
            if (ta != TargetsAffectedPool)
            {
                snapshot = ChoiceS0OfferedSnapshot.Unresolved(parentCardId, ChoiceS0OfferStatus.NotTa180, ta, maxTargets, cursor);
                return ChoiceS0OfferStatus.NotTa180;
            }
            ChoiceS0PPtrDef[] spec = def.filterSpecificCards;
            if (spec == null || spec.Length == 0)
            {
                snapshot = ChoiceS0OfferedSnapshot.Unresolved(parentCardId, ChoiceS0OfferStatus.DynamicPoolUnresolved, ta, maxTargets, cursor);
                return ChoiceS0OfferStatus.DynamicPoolUnresolved;
            }
            var declared = new List<string>(spec.Length);
            for (int i = 0; i < spec.Length; i++)
            {
                ChoiceS0PPtrDef p = spec[i];
                if (p == null || string.IsNullOrEmpty(p.resolvedId))
                {
                    snapshot = ChoiceS0OfferedSnapshot.Unresolved(parentCardId, ChoiceS0OfferStatus.SpecificEntryUnresolved, ta, maxTargets, cursor);
                    return ChoiceS0OfferStatus.SpecificEntryUnresolved;
                }
                declared.Add(p.resolvedId);
            }
            if (ctx == null)
            {
                snapshot = ChoiceS0OfferedSnapshot.Unresolved(parentCardId, ChoiceS0OfferStatus.NoContext, ta, maxTargets, 0);
                return ChoiceS0OfferStatus.NoContext;
            }
            // 原版 Where(non-null ∧ uniqueId != null) 已由「全部 resolvedId 非空」闸表达；OrderBy(uniqueId) = Ordinal 升序（稳定）。
            declared.Sort(StringComparer.Ordinal);
            return DrawOrdered(ctx, parentCardId, ta, maxTargets, declared, out snapshot);
        }

        /// <summary>
        /// **低层原语**：对一份**已经解析好、已排好序**的 fullPool（= 原版 `GetChoiceOptions` 入口拿到的那个表）做无放回随机抽取。
        /// 不读 S0、不做 ta/动态池形状判断 —— 生产请走 <see cref="TryGenerate"/> / <see cref="Generate"/>；
        /// 只有调用方已用原版证据证成「这份 fullPool 就是 GetChoiceFullPool 的返回」时才可直接调用（例如后续动态池对拍）。
        /// `fullPool == null` 视作空池。空池 / maxTargets≤0 合法：0 次调用、0 消耗、offered 空。
        /// </summary>
        public static ChoiceS0OfferStatus DrawOfferedFromPool(BattleContext ctx, string parentCardId, int targetsAffected, int maxTargets,
                                                               IReadOnlyList<string> fullPoolOrdered, out ChoiceS0OfferedSnapshot snapshot)
        {
            if (ctx == null)
            {
                snapshot = ChoiceS0OfferedSnapshot.Unresolved(parentCardId, ChoiceS0OfferStatus.NoContext, targetsAffected, maxTargets, 0);
                return ChoiceS0OfferStatus.NoContext;
            }
            var pool = new List<string>();
            if (fullPoolOrdered != null) for (int i = 0; i < fullPoolOrdered.Count; i++) pool.Add(fullPoolOrdered[i]);
            return DrawOrdered(ctx, parentCardId, targetsAffected, maxTargets, pool, out snapshot);
        }

        // 原版 GetChoiceOptions.c:36-106 的逐句模型（消费/补足）；池序 = 传入的 fullPoolOrdered（Generate 已 Ordinal 升序）。
        static ChoiceS0OfferStatus DrawOrdered(BattleContext ctx, string parentCardId, int targetsAffected, int maxTargets,
                                               List<string> fullPoolOrdered, out ChoiceS0OfferedSnapshot snapshot)
        {
            int start = ctx.RandomNumbersIndex;
            var remaining = new List<string>(fullPoolOrdered); // 原版 lVar5：被 RemoveAll 的 full
            var copy = new List<string>(remaining);            // 原版 lVar6：GetChoiceOptions.c:36-37 ToList 留下的副本（只给补足支用）
            int n = maxTargets;
            if (remaining.Count <= n) n = remaining.Count;     // :43-45 min(maxTargets, full.Count)
            if (n < 0) n = 0;
            var offered = new List<string>();
            var used = new List<int>();
            int calls = 0;
            int[] table = ctx.RandomNumbers;

            for (int round = 0; round < n; round++)            // :50-67 do { … } while (++iVar10 < iVar1)
            {
                if (remaining.Count == 0) continue;            // :52 if (full.Count != 0)
                int before = ctx.RandomNumbersIndex;
                int tableIndex = (table != null && table.Length > 0) ? before % table.Length : -1;
                // :53 恰好一次 GetRandomInt(0, full.Count) —— 剩余=1 时原版 MatchData 早退不耗格；这里照常调用，由 ctx.GetRandomInt 自己决定是否推进游标。
                calls++;
                int pick = ctx.GetRandomInt(0, remaining.Count);
                if (remaining.Count <= pick) pick = 0;         // :54-55 越界兜底（GetRandomInt 正常不会给出）
                if (tableIndex >= 0 && before != ctx.RandomNumbersIndex) used.Add(table[tableIndex]); // 只读：记录真实被消耗的那格表值
                string chosen = remaining[pick];
                offered.Add(chosen);                           // :64-65 options.Add
                remaining.RemoveAll(delegate(string x) { return string.Equals(x, chosen, StringComparison.Ordinal); }); // :66 RemoveAll 同 raw
            }

            // :72-106 补足支（正常互异池不可达；重复 uniqueId 时 RemoveAll 多删导致 options.Count<n 才进）：不耗 RNG。
            if (offered.Count < n)
            {
                if (n - offered.Count <= copy.Count)           // :74
                {
                    for (int i = 0; i < offered.Count; i++)   // :75-80 副本移除已入选项（LastIndexOf）
                    {
                        int last = copy.LastIndexOf(offered[i]);
                        if (last >= 0) copy.RemoveAt(last);
                    }
                    if (copy.Count > 0)                        // :81-106 从副本头逐张补到 n
                    {
                        for (int i = offered.Count; i < n; i++)
                        {
                            string item = copy[0];
                            offered.Add(item);
                            copy.RemoveAt(0);
                        }
                    }
                }
            }

            int after = ctx.RandomNumbersIndex;
            snapshot = ChoiceS0OfferedSnapshot.Resolved(parentCardId, targetsAffected, maxTargets, n, fullPoolOrdered, offered, start, calls, after, used);
            return ChoiceS0OfferStatus.Resolved;
        }
    }
}
