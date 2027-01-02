// StructuredAbility_AtomExecLedger.cs — 会话517 · 基础框架 M1-02：统一执行上下文（唯一计数台账 + 唯一令牌分配器）
//
// ── 这是什么 ─────────────────────────────────────────────────────────────────────────────────────────────────
//   内核唯一的一份执行台账 `AtomExecLedger`：每条「执行通道 Channel」= 一个时机/入口帧作用域（内核通用行调度器 + 各正文分族帧 + 主动/后续时机）。
//   通道只由 `AtomExecLedger` 内的静态声明表创建（Id / 历史令牌前缀 / 时机 / 令牌序号归属），运行期不可增删。
//     · 令牌：一次施放的 castToken 只由 `AtomExecRun`（BeginRun）或 `AtomExecLedger.NextToken/NextSeq` 分配；
//       格式沿用历史：`<历史前缀>:<CardId>#<seq>`（seq 按通道自增；FollowUp410 与 LineA.Reanimate 部队行历史上借用内核 atomv23 序号，照旧）。
//     · 计数：每次 BeginRun ⇒ 通道 Runs+1；每步 ⇒ 通道 Steps+1 且按原子名（row.Kind / handler.Kind）记该原子的 Runs/Steps；
//       逐步命中 ⇒ 原子 Hits += stepHits、stepHits==0 时原子 Declined+1；整次结束 Finish(totalHits) ⇒ 通道 Hits += totalHits、totalHits==0 时通道 Declined+1。
//     · Drift：`NoteDrift(cardId, why)` 同卡同因去重后通道 Drift+1，返回 true=首次（调用方据此出一次 Warning）。
//     · 扩展计数（heals/healActual/statHits/traitHits/rolls/cardsPinned/resetDutyHits/… 旧帧自有口径）：统一存进通道的命名扩展槽 Extras，
//       不再由各帧各自持有 static 字段；Reset 清空本通道全部计数/扩展槽/逐原子表/去重集/序号。
//   旧 `*ForTest` 属性与各帧私有 Reset 函数一律改为读取/清空对应通道 —— 数值与原语义逐字一致（只读兼容投影）。
//
// ── 哪些已纳管（会话517 现状）────────────────────────────────────────────────────────────────────────────────
//   已纳管：内核 AtomComposerDispatchRows（通道 kernel.v23，前缀 atomv23）；TacticSelfBuff(atomtsb)；BuffOthersBulk(atombob)；
//     BuffOthers3(atombob3)；TacticCostChange(atomcc)；TacticAtomMix(atommix)；TacticDamageBulk(atomtdb)；TacticDamageNext(atomtdn)；
//     TacticDrawNext(atomdrn)；TacticUtilityBulk(atomtub)；ActiveAbility(atomact，只读投影，不随内核 Reset 归零——与旧行为一致)；
//     EventCtxFollowUp410（令牌借内核 atomv23；自有计数通道 frame.eventctx_followup410）。
//   未纳管（阶段2 迁移）：LineC 付费帧（LineC_PaidFrames/PaidTactics）、EntryFrames_EventTriggers、EnchantBuff、
//     以及 LineA 各原子自己的细分诊断计数（Rows/Rounds/Landed/…：属原子的参数化统计，不是帧级 runs/steps/hits/declined/drift）。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    /// <summary>通道 Id 常量（= 对应模块描述符 Id；内核调度器单列）。</summary>
    internal static class AtomExecChannels
    {
        internal const string Kernel = "kernel.v23";
        internal const string TacticSelfBuff = "frame.tactic_selfbuff";
        internal const string BuffOthersBulk = "frame.buffothers_bulk";
        internal const string BuffOthers3 = "frame.buffothers3";
        internal const string TacticUtilityBulk = "frame.tactic_utility_bulk";
        internal const string TacticCostChange = "frame.tactic_costchange";
        internal const string TacticAtomMix = "frame.tactic_atom_mix";
        internal const string TacticDrawNext = "frame.tactic_draw_next";
        internal const string TacticDamageNext = "frame.tactic_damage_next";
        internal const string TacticDamageBulk = "frame.tactic_damage_bulk";
        internal const string ActiveAbility = "frame.active_ability";
        internal const string EventCtxFollowUp410 = "frame.eventctx_followup410";
    }

    /// <summary>逐原子计数（按时机通道 + 原子名）。Runs = 本通道中至少执行过该原子一步的施放次数。</summary>
    internal sealed class AtomExecAtomCounters
    {
        internal readonly string Atom;
        internal int Runs, Steps, Hits, Declined, Drift;
        internal AtomExecAtomCounters(string atom) { Atom = atom; }
        internal void Reset() { Runs = 0; Steps = 0; Hits = 0; Declined = 0; Drift = 0; }
    }

    /// <summary>一条执行通道：一个时机/入口帧作用域的全部计数与令牌序号（唯一存储；旧 ForTest 只读投影读这里）。</summary>
    internal sealed class AtomExecChannel
    {
        internal readonly string Id;              // 通道 Id（描述符 Id 或 kernel.v23）
        internal readonly string TokenPrefix;     // 历史 castToken 前缀（atomv23/atomtsb/…；只读）
        internal readonly string Timing;          // 归一化时机标签（C01/C09/C10；仅自省）
        internal readonly string TokenSeqOwner;   // 令牌序号归属通道（null=自己；FollowUp410=kernel.v23）
        internal int Runs, Steps, Hits, Declined, Drift, CastSeq;

        readonly Dictionary<string, int> _extras = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly HashSet<string> _driftNoted = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, AtomExecAtomCounters> _atoms = new Dictionary<string, AtomExecAtomCounters>(StringComparer.Ordinal);
        readonly List<AtomExecAtomCounters> _atomOrder = new List<AtomExecAtomCounters>();

        internal AtomExecChannel(string id, string tokenPrefix, string timing, string tokenSeqOwner)
        {
            Id = id; TokenPrefix = tokenPrefix; Timing = timing; TokenSeqOwner = tokenSeqOwner;
        }

        // ── 令牌 ──
        /// <summary>分配一个新令牌：&lt;本通道前缀&gt;:&lt;cardId&gt;#&lt;seq&gt;。seq 取自序号归属通道（默认本通道；FollowUp410 借内核）。</summary>
        internal string NextToken(string cardId)
        {
            AtomExecChannel owner = string.IsNullOrEmpty(TokenSeqOwner) || TokenSeqOwner == Id ? this : AtomExecLedger.Channel(TokenSeqOwner);
            int seq = ++owner.CastSeq;
            return TokenPrefix + ":" + (cardId ?? "?") + "#" + seq;
        }

        // ── 扩展计数（旧帧自有诊断口径，统一落台账）──
        internal int Extra(string name)
        {
            int v; return _extras.TryGetValue(name, out v) ? v : 0;
        }
        internal void SetExtra(string name, int value) { _extras[name] = value; }
        internal void AddExtra(string name, int delta) { _extras[name] = Extra(name) + delta; }

        // ── Drift（同卡同因去重）──
        internal bool NoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_driftNoted.Add(key)) return false;
            Drift++;
            return true;
        }

        // ── 逐原子统计 ──
        internal AtomExecAtomCounters Atom(string atomKind)
        {
            string k = string.IsNullOrEmpty(atomKind) ? "?" : atomKind;
            AtomExecAtomCounters a;
            if (!_atoms.TryGetValue(k, out a))
            {
                a = new AtomExecAtomCounters(k);
                _atoms.Add(k, a);
                _atomOrder.Add(a);
            }
            return a;
        }

        /// <summary>不经 BeginRun 的直接步骤（如 FollowUp410 出队重放走内核行原子）：通道 Steps+1；原子 Steps+1、Hits+=stepHits、stepHits==0 时原子 Declined+1。
        /// 不改通道 Runs / Hits / Declined（沿用旧 FollowUp 只累加内核 steps/hits 的口径）。</summary>
        internal void NoteDirectStep(string atomKind, int stepHits)
        {
            Steps++;
            var a = Atom(atomKind);
            a.Steps++;
            a.Hits += stepHits;
            if (stepHits == 0) a.Declined++;
        }

        internal string AtomsText()
        {
            if (_atomOrder.Count == 0) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < _atomOrder.Count; i++)
            {
                var a = _atomOrder[i];
                if (i > 0) sb.Append("; ");
                sb.Append(a.Atom).Append("(runs=").Append(a.Runs).Append(" steps=").Append(a.Steps).Append(" hits=").Append(a.Hits).Append(" declined=").Append(a.Declined).Append(" drift=").Append(a.Drift).Append(")");
            }
            return sb.ToString();
        }

        internal void Reset()
        {
            Runs = 0; Steps = 0; Hits = 0; Declined = 0; Drift = 0; CastSeq = 0;
            _extras.Clear();
            _driftNoted.Clear();
            for (int i = 0; i < _atomOrder.Count; i++) _atomOrder[i].Reset();
            _atomOrder.Clear();
            _atoms.Clear();
        }

        // ── 只读快照（供公共 ForTest 门面 StructuredAbility_AtomKernelForTest.cs 导出；不改任何状态）──
        internal AtomExecAtomCounters[] AtomsSnapshot() { return _atomOrder.ToArray(); }
        internal KeyValuePair<string, int>[] ExtrasSnapshot()
        {
            var list = new List<KeyValuePair<string, int>>(_extras.Count);
            foreach (var kv in _extras) list.Add(kv);
            return list.ToArray();
        }
    }

    /// <summary>一次施放（一次 Dispatch 进入）的执行上下文：发一个令牌，记本通道 Runs+1，并逐步记入通道与逐原子台账。</summary>
    internal sealed class AtomExecRun
    {
        internal readonly AtomExecChannel Channel;
        internal readonly string CastToken;
        readonly HashSet<string> _atomsSeen = new HashSet<string>(StringComparer.Ordinal);

        internal AtomExecRun(AtomExecChannel channel, string cardId)
        {
            Channel = channel;
            Channel.Runs++;
            CastToken = Channel.NextToken(cardId);
        }

        /// <summary>进入一步（在调用 handler.ExecuteRow 之前）：通道 Steps+1；该原子本施放首次出现 ⇒ 原子 Runs+1；原子 Steps+1。返回规范化原子名。</summary>
        internal string Step(string atomKind)
        {
            string k = string.IsNullOrEmpty(atomKind) ? "?" : atomKind;
            Channel.Steps++;
            var a = Channel.Atom(k);
            if (_atomsSeen.Add(k)) a.Runs++;
            a.Steps++;
            return k;
        }

        /// <summary>该步命中数（ExecuteRow 返回后）：原子 Hits += stepHits；stepHits==0 ⇒ 原子 Declined+1。</summary>
        internal void StepDone(string atomKind, int stepHits)
        {
            var a = Channel.Atom(atomKind);
            a.Hits += stepHits;
            if (stepHits == 0) a.Declined++;
        }

        bool _hitsAccumulated;

        /// <summary>逐步把命中数计入通道 Hits（ActiveAbilityFrame 历史口径：step 日志要看到本步之后的累计 hits；其余帧在 Finish 一次计入）。</summary>
        internal void AccumulateHits(int stepHits)
        {
            Channel.Hits += stepHits;
            _hitsAccumulated = true;
        }

        /// <summary>整次施放收尾：通道 Hits += totalHits（若逐步已累计则不重复加）；totalHits==0 ⇒ 通道 Declined+1。</summary>
        internal void Finish(int totalHits)
        {
            if (!_hitsAccumulated) Channel.Hits += totalHits;
            if (totalHits == 0) Channel.Declined++;
        }
    }

    /// <summary>统一执行台账（唯一存储 + 唯一令牌分配器；通道声明表只读）。</summary>
    internal static class AtomExecLedger
    {
        static readonly object Gate = new object();
        static readonly Dictionary<string, AtomExecChannel> ById = new Dictionary<string, AtomExecChannel>(StringComparer.Ordinal);
        static readonly List<AtomExecChannel> All = new List<AtomExecChannel>();

        static AtomExecLedger()
        {
            Define(AtomExecChannels.Kernel, "atomv23", "C01", null);
            Define(AtomExecChannels.TacticSelfBuff, "atomtsb", "C01", null);
            Define(AtomExecChannels.BuffOthersBulk, "atombob", "C01", null);
            Define(AtomExecChannels.BuffOthers3, "atombob3", "C01", null);
            Define(AtomExecChannels.TacticUtilityBulk, "atomtub", "C01", null);
            Define(AtomExecChannels.TacticCostChange, "atomcc", "C01", null);
            Define(AtomExecChannels.TacticAtomMix, "atommix", "C01", null);
            Define(AtomExecChannels.TacticDrawNext, "atomdrn", "C01", null);
            Define(AtomExecChannels.TacticDamageNext, "atomtdn", "C01", null);
            Define(AtomExecChannels.TacticDamageBulk, "atomtdb", "C01", null);
            Define(AtomExecChannels.ActiveAbility, "atomact", "C10", null);
            Define(AtomExecChannels.EventCtxFollowUp410, "atomv23", "C09", AtomExecChannels.Kernel);   // 令牌借内核 atomv23 序号（历史口径）
        }

        static AtomExecChannel Define(string id, string prefix, string timing, string seqOwner)
        {
            var ch = new AtomExecChannel(id, prefix, timing, seqOwner);
            ById.Add(id, ch);
            All.Add(ch);
            return ch;
        }

        /// <summary>取通道（未声明的 Id 一律按「前缀=Id、时机空、序号自有」建唯一通道；声明表内的通道不受影响）。</summary>
        internal static AtomExecChannel Channel(string id)
        {
            if (string.IsNullOrEmpty(id)) id = "?";
            lock (Gate)
            {
                AtomExecChannel ch;
                if (ById.TryGetValue(id, out ch)) return ch;
                ch = new AtomExecChannel(id, id, "", null);
                ById.Add(id, ch);
                All.Add(ch);
                return ch;
            }
        }

        internal static AtomExecChannel TryChannel(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            lock (Gate) { AtomExecChannel ch; return ById.TryGetValue(id, out ch) ? ch : null; }
        }

        internal static AtomExecChannel[] SnapshotChannels()
        {
            lock (Gate) return All.ToArray();
        }

        /// <summary>内核调度通道（快捷入口）。</summary>
        internal static AtomExecChannel Kernel { get { return Channel(AtomExecChannels.Kernel); } }

        /// <summary>开始一次施放执行上下文：通道 Runs+1，并分配一个本通道新令牌。</summary>
        internal static AtomExecRun BeginRun(string channelId, string cardId)
        {
            return new AtomExecRun(Channel(channelId), cardId);
        }

        /// <summary>只分配令牌不自增 Runs（供非 Dispatch 的令牌借用点使用，如 LineA.Reanimate 部队行借内核序号）。</summary>
        internal static string NextToken(string channelId, string cardId)
        {
            return Channel(channelId).NextToken(cardId);
        }

        /// <summary>只取一个序号（沿用历史 `++_atomRowComposerCastSeq` 口径；不增 Runs/Steps）。</summary>
        internal static int NextSeq(string channelId)
        {
            return ++Channel(channelId).CastSeq;
        }

        internal static void Reset(string channelId)
        {
            Channel(channelId).Reset();
        }
    }
}
