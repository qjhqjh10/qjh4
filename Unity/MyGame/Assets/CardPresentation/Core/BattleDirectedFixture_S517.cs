// 会话517 · Wave2 · 线 L2-W2：三个试点原子（Draw / Damage+Stun / CardEffect-self）的 Player 定向 L2 夹具源码（仅测试）
// ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
// 状态：只写夹具源码 + manifest + 文档；本线未编译、未跑 Player / Unity / 游戏 / ownerprobe / typecheck。以下「期望」来自
//       主仓产品源码（AtomDraw.cs / AtomDamageStun.cs / AtomCardEffectSelf.cs / UnifiedBodyFrame.cs / AtomExecLedger.cs）
//       + 运行期 cards_engine.json / cards_truth.json / choice_option_cards.json + 三线交回的 L2FixturePlan.tsv 与 L1 读数，
//       不是本次实跑结果。⛔ 不宣称已通过。
// 范围：只新增本 partial 文件（public static partial class BattleDirectedFixture）；不改主文件/主 switch/产品/truth/台账/旧断言/工具/RNG；
//       不手写 .meta。命名统一 ATOM_S517_...；每景一条 <fx>_RESULT，含 prepOk / afterPlayOk / expiryOk / fullOk / notHit=k/n / failed=...
//       notHit = 本景门控原子检查里为 False 的条数；n = 本景登记的门控检查总数。全部为真实终态断言，失败如实为 False，无硬编码 True。
//
// ── 入口口径（两种，RESULT 的 route= 字段明示）──────────────────────────────────────────────────────────────────────────────
//  ① 自然手牌真出（Draw 4 张 + SOR58 无候选边界 + Damage/Stun 2 张，共 7 景）：
//       EnsureMyTurn(drv) → RaiseEnergy(ctx, me)（夹具仅抬 own Energy/MaxEnergy=20/20 供真扣费）→ V11ClearMinions（清双方非督军）
//       → V18ClearOwnHand（清 own/foe 手牌）→ 真实例摆盘 V11InjectEnemyUnit / 构造 ps.Deck/os.Deck 牌库序 → AddToHand 真 CardInstance
//       → HandIndexOf → drv.SimulatePlay(engineHandIdx, -1 或 敌方目标槽)（真 LocalAct → RuleCore.PlayCard → 真扣费/离手/正文/结算泵 + RefreshAll）
//       → RuleCore.PumpActionQueues → WaitForSeconds(1.5) → Pump → 只读终态。
//  ② CardEffect-self 专用（可玩池无自然 trigger0 ca40 普通战术；见 P-SELF 报告 §0/§4.1/§7）：
//      · live 3 景（BT1_HEALTH3 / BT3_STEALTH / BT3_VANGUARD）：P-SELF 计划指定生产入口
//          RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, tactic 型 CardDef(id=truth id, Type=tactic, CardType=20), chosen, out fired)
//        先公开调 CardDatabase.LoadChoiceOptionCards() 灌 abilityBuffs 旁表（生产懒加载同一入口；旧 B577 同法）；真 truth 15 张 live 选项 SO 全为永久 buff，
//        无 EOT/PTS live 行 ⇒ 限时/到期必须走合成 DTO。
//      · 合成限时 2 景（BT1_EOT_MELEE2 / BT1_PTS_RANGE2）：P-SELF 计划指定公开 L1 门面
//          RuleCore.AtomCardEffectTryExecuteUnifiedForTest(ctx, owner, tactic 型 CardDef, 合成 CardDto(仅内存), chosen, out fired)
//        （同一唯一正文帧 tryDecodeTruthGeneric → PreExecutionGuard → PreResolveTargets → TryPayGate → Dispatch → 全局 CardEffect → 唯一原语 TsbApplyAddStats；
//          与生产的唯一差别是不调整卡 abilityBuffs 旁表钩，合成 DTO 无卡表行）。两入口均不扣费/不离手/不进弃牌；RESULT 明示 entry=...，不冒充自然打牌。
//  到期推进（仅两张合成限时景）：真生产 RuleCore.EndTurn / BeginTurn + Pump（不跑 AI、不跑驱动 SimulateAiTurn）；EOT 在自己回合末撤；
//      PTS 在己方回合末/对手回合开始仍在，对手回合末后己方下个回合开始（pre-wait，不依赖 PendingTurnDraw tail）撤。
//
// ── 计数口径（只读）─────────────────────────────────────────────────────────────────────────────────────────────────────────
//  新原子全部走唯一内核台账通道 kernel.v23（RuleCore.AtomExecSnapshotForTest("kernel.v23")；逐原子 AtomNames/AtomRuns/...）
//    + 既有 V23AtomNow/S513AtomNow（同读 kernel.v23 九计数 + 旧 v21/v20/_atomKit + 旧 lane）。
//  每景门控：kernel top-level Δ(runs/steps/hits/declined/drift/castSeq) 与逐原子 Δ（runs/steps/hits/declined/drift）精确、
//    旧 v21/v20/_atomKit 与旧 lane（mana/summon/frame/legacyScb·Dh·Pilot）Δ0、旧分族通道 frame.tactic_draw_next / frame.tactic_damage_next /
//    frame.tactic_damage_bulk / frame.tactic_selfbuff Δ0、RNG 游标 Δ0。
//  期望增量（来自产品源码 + P-DRAW/P-DMG/P-SELF L1 读数）：
//    ASH53      kernel(1,1,5,0) atoms=[Draw(runs=1 steps=1 hits=5 declined=0 drift=0)]
//    DCBD       kernel(1,1,1,0) atoms=[Draw(1,1,1,0,0)]        （fm0→1 张；ephemeral 离场去向不断言）
//    SOR58 正   kernel(1,1,1,0) atoms=[Draw(1,1,1,0,0)]        （单候选不掷骰 RNGΔ0）
//    SOR58 无候选 kernel(1,1,0,1) atoms=[Draw(runs=1 steps=1 hits=0 declined=1 drift=0)]（照付费、不抽不疲劳）
//    c4ff       kernel(1,1,1,0) atoms=[Draw(1,1,1,0,0)]        （单法术候选；休眠 damage2/ranged−2 不施加）
//    GSC59      kernel(1,1,4,0) atoms=[Damage(runs=1 steps=1 hits=4 declined=0 drift=0)]（敌手牌2 → 0+1×2=2 点；敌方督军+2单位+1残骸）
//    GOF30      kernel(1,2,2,0) atoms=[Damage(1,1,1,0,0); Stun(1,1,1,0,0)]（行序 Damage 后 Stun）
//    SELF live/synth 施放当拍 kernel(1,1,1,0) atoms=[CardEffect(runs=1 steps=1 hits=1 declined=0 drift=0)]，heals/healActual/statHits/traitHits Δ0
//  仅定向 Player L2 证据草稿，不是批验收/核销。
// ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static partial class BattleDirectedFixture
{
    /// <summary>会话517 Wave2 · L2-W2 全部 case 标签（主对话照抄进 RunIfRequested 主 switch；本文件不改主 switch）。</summary>
    public static readonly string[] S517Cases = new string[]
    {
        "ATOM_S517_DRAW_ASH53",
        "ATOM_S517_DRAW_DCBD",
        "ATOM_S517_DRAW_SOR58",
        "ATOM_S517_DRAW_SOR58_NOCAND",
        "ATOM_S517_DRAW_C4FF",
        "ATOM_S517_DMG_GSC59",
        "ATOM_S517_DMG_GOF30",
        "ATOM_S517_SELF_BT1_HEALTH3",
        "ATOM_S517_SELF_BT3_STEALTH",
        "ATOM_S517_SELF_BT3_VANGUARD",
        "ATOM_S517_SELF_BT1_EOT_MELEE2",
        "ATOM_S517_SELF_BT1_PTS_RANGE2",
    };

    // 自然可玩池真卡 id（FindCard 取真 CardDef）。隐藏/长 id 用全文。
    const string S517Ash53Id = "ASH53";
    const string S517DcbdId = "dcbd28525888ce54aaa93a47ba4de1e6";
    const string S517Sor58Id = "SOR58";
    const string S517C4ffId = "c4ff279078605aa42942c8dd16b77147";
    const string S517Gsc59Id = "GSC59";
    const string S517Gof30Id = "GOF30";
    // P-SELF live 15 张 live truth 选项 SO（不在可玩池；只经公开 LoadChoiceOptionCards 灌旁表 + 生产入口驱动）。
    const string S517SelfHealth3Id = "2882d40f009bf8c46a89e975c37d00ab";   // bt1 health+3 永久（no effectName）
    const string S517SelfStealthId = "59a4d20eed92a624c9512a392b163bf3";    // bt3 stealth(70) tv0 永久 + effectName TL50 + 休眠 armour+1
    const string S517SelfVanguardId = "c69c3f3a38002844ca8e3324850df22a";   // bt3 vanguard(980) tv0 永久 + effectName TL49（纯存在词）
    // 合成 DTO 的夹具 id（只进内存；⛔ 不写 truth / 不加卡表）。
    const string S517SynEotId = "S517_SYN_EOT_MELEE2";
    const string S517SynPtsId = "S517_SYN_PTS_RANGE2";

    // ── 门控收集器（真实布尔；notHit = False 条数 / 登记总数）────────────────────────────────────────────────────────────
    sealed class S517Gate
    {
        public readonly bool ExpiryRequired;
        readonly List<string> _failed = new List<string>();
        int _pT, _pF, _lT, _lF, _eT, _eF;
        public S517Gate(bool expiryRequired) { ExpiryRequired = expiryRequired; }
        public bool Prep(string name, bool ok) { _pT++; if (!ok) { _pF++; _failed.Add("prep:" + name); } return ok; }
        public bool Play(string name, bool ok) { _lT++; if (!ok) { _lF++; _failed.Add("play:" + name); } return ok; }
        public bool Expiry(string name, bool ok) { _eT++; if (!ok) { _eF++; _failed.Add("expiry:" + name); } return ok; }
        public bool PrepOk { get { return _pT > 0 && _pF == 0; } }
        public bool ExpiryOk { get { return ExpiryRequired ? (_eT > 0 && _eF == 0) : (_eF == 0); } }
        public bool AfterPlayOk { get { return PrepOk && _lT > 0 && _lF == 0; } }
        public int NotHit { get { return _pF + _lF + _eF; } }
        public int Total { get { return _pT + _lT + _eT; } }
        public bool FullOk { get { return PrepOk && AfterPlayOk && ExpiryOk && NotHit == 0; } }
        public string FailedText { get { return _failed.Count == 0 ? "none" : string.Join(",", _failed.ToArray()); } }
    }

    static string S517GateTail(S517Gate g)
    {
        return "prepOk=" + g.PrepOk + " afterPlayOk=" + g.AfterPlayOk + " expiryOk=" + g.ExpiryOk + " fullOk=" + g.FullOk + " notHit=" + g.NotHit + "/" + g.Total + " failed=" + g.FailedText;
    }

    /// <summary>早退也必出一条机器可读 _RESULT；有到期要求的景早退记 expiryReached=False，无到期的景 expiryOk 仍为 True。</summary>
    static void S517Abort(string fx, string scenario, string route, string cardId, S517Gate g)
    {
        if (g.ExpiryRequired) g.Expiry("expiryReached", false);
        L(fx + "_RESULT fixture=" + fx + " scenario=" + scenario + " route=" + route + " card=" + cardId + " aborted=1 " + S517GateTail(g));
    }

    // ── 只读台账快照 helpers（kernel.v23 + 旧通道/旧计数）──────────────────────────────────────────────────────────────────
    static RuleCore.AtomExecChannelSnapshotForTest S517Chan(string id) { return RuleCore.AtomExecSnapshotForTest(id); }
    static RuleCore.AtomExecChannelSnapshotForTest S517Kernel() { return RuleCore.AtomExecSnapshotForTest("kernel.v23"); }

    sealed class S517Old
    {
        public RuleCore.AtomExecChannelSnapshotForTest DrawNext, DamageNext, DamageBulk, SelfBuff;
    }

    static S517Old S517OldNow()
    {
        return new S517Old
        {
            DrawNext = S517Chan("frame.tactic_draw_next"), DamageNext = S517Chan("frame.tactic_damage_next"),
            DamageBulk = S517Chan("frame.tactic_damage_bulk"), SelfBuff = S517Chan("frame.tactic_selfbuff"),
        };
    }

    static bool S517ChanSame(RuleCore.AtomExecChannelSnapshotForTest b, RuleCore.AtomExecChannelSnapshotForTest a)
    {
        if (b == null || a == null) return false;
        if (b.Runs != a.Runs || b.Steps != a.Steps || b.Hits != a.Hits || b.Declined != a.Declined || b.Drift != a.Drift || b.CastSeq != a.CastSeq) return false;
        if (!string.Equals(b.AtomsText ?? "", a.AtomsText ?? "", StringComparison.Ordinal)) return false;
        // 逐原子明细也逐项相等（AtomsText 已覆盖；这里再防未来格式变化）。
        int nb = b.AtomNames != null ? b.AtomNames.Length : 0, na = a.AtomNames != null ? a.AtomNames.Length : 0;
        if (nb != na) return false;
        for (int i = 0; i < na; i++)
        {
            if (b.AtomNames[i] != a.AtomNames[i]) return false;
            if (S517Av(b.AtomRuns, i) != S517Av(a.AtomRuns, i) || S517Av(b.AtomSteps, i) != S517Av(a.AtomSteps, i) || S517Av(b.AtomHits, i) != S517Av(a.AtomHits, i) || S517Av(b.AtomDeclined, i) != S517Av(a.AtomDeclined, i) || S517Av(b.AtomDrift, i) != S517Av(a.AtomDrift, i)) return false;
        }
        return true;
    }

    static bool S517OldSame(S517Old b, S517Old a)
    {
        return b != null && a != null && S517ChanSame(b.DrawNext, a.DrawNext) && S517ChanSame(b.DamageNext, a.DamageNext) && S517ChanSame(b.DamageBulk, a.DamageBulk) && S517ChanSame(b.SelfBuff, a.SelfBuff);
    }

    static int S517Av(int[] arr, int i) { return arr != null && i >= 0 && i < arr.Length ? arr[i] : 0; }

    static string S517AtomsFlat(RuleCore.AtomExecChannelSnapshotForTest k)
    {
        if (k == null) return "null";
        string s = k.AtomsText ?? "";
        if (s.Length == 0) return "none";
        return s.Replace(" ", ";");
    }

    static string S517KFlat(RuleCore.AtomExecChannelSnapshotForTest k)
    {
        if (k == null) return "null";
        return "kRuns=" + k.Runs + " kSteps=" + k.Steps + " kHits=" + k.Hits + " kDeclined=" + k.Declined + " kDrift=" + k.Drift + " kSeq=" + k.CastSeq + " kAtoms=" + S517AtomsFlat(k);
    }

    static int S517AtomIdx(RuleCore.AtomExecChannelSnapshotForTest k, string kind)
    {
        if (k == null || k.AtomNames == null) return -1;
        for (int i = 0; i < k.AtomNames.Length; i++) if (k.AtomNames[i] == kind) return i;
        return -1;
    }

    /// <summary>逐原子精确增量：kind 的 runs/steps/hits/declined 增量按期望、drift 增量 0（after 快照必须已有该原子名）。</summary>
    static bool S517AtomExact(RuleCore.AtomExecChannelSnapshotForTest k0, RuleCore.AtomExecChannelSnapshotForTest k1, string kind, int expRuns, int expSteps, int expHits, int expDeclined)
    {
        if (k0 == null || k1 == null) return false;
        int i1 = S517AtomIdx(k1, kind); if (i1 < 0) return false;
        int i0 = S517AtomIdx(k0, kind);
        int r = S517Av(k1.AtomRuns, i1) - S517Av(k0.AtomRuns, i0);
        int s = S517Av(k1.AtomSteps, i1) - S517Av(k0.AtomSteps, i0);
        int h = S517Av(k1.AtomHits, i1) - S517Av(k0.AtomHits, i0);
        int d = S517Av(k1.AtomDeclined, i1) - S517Av(k0.AtomDeclined, i0);
        int g = S517Av(k1.AtomDrift, i1) - S517Av(k0.AtomDrift, i0);
        return r == expRuns && s == expSteps && h == expHits && d == expDeclined && g == 0;
    }

    /// <summary>本拍 kernel.v23 只有 allowed 里的原子计数发生变化（其余逐原子五项增量全 0）。</summary>
    static bool S517AtomsOnly(RuleCore.AtomExecChannelSnapshotForTest k0, RuleCore.AtomExecChannelSnapshotForTest k1, params string[] allowed)
    {
        if (k0 == null || k1 == null || k1.AtomNames == null) return false;
        for (int i = 0; i < k1.AtomNames.Length; i++)
        {
            string nm = k1.AtomNames[i];
            bool ok = false;
            if (allowed != null) for (int a = 0; a < allowed.Length; a++) if (allowed[a] == nm) ok = true;
            if (ok) continue;
            int i0 = S517AtomIdx(k0, nm);
            if (S517Av(k1.AtomRuns, i) != S517Av(k0.AtomRuns, i0) || S517Av(k1.AtomSteps, i) != S517Av(k0.AtomSteps, i0) || S517Av(k1.AtomHits, i) != S517Av(k0.AtomHits, i0) || S517Av(k1.AtomDeclined, i) != S517Av(k0.AtomDeclined, i0) || S517Av(k1.AtomDrift, i) != S517Av(k0.AtomDrift, i0)) return false;
        }
        return true;
    }

    /// <summary>诊断文本：kernel.v23 本拍逐原子增量（无空格，供 RESULT 内嵌）。</summary>
    static string S517AtomsDelta(RuleCore.AtomExecChannelSnapshotForTest k0, RuleCore.AtomExecChannelSnapshotForTest k1)
    {
        if (k0 == null || k1 == null || k1.AtomNames == null) return "none";
        var sb = new StringBuilder();
        for (int i = 0; i < k1.AtomNames.Length; i++)
        {
            int i0 = S517AtomIdx(k0, k1.AtomNames[i]);
            int r = S517Av(k1.AtomRuns, i) - S517Av(k0.AtomRuns, i0), s = S517Av(k1.AtomSteps, i) - S517Av(k0.AtomSteps, i0), h = S517Av(k1.AtomHits, i) - S517Av(k0.AtomHits, i0), d = S517Av(k1.AtomDeclined, i) - S517Av(k0.AtomDeclined, i0), g = S517Av(k1.AtomDrift, i) - S517Av(k0.AtomDrift, i0);
            if (r == 0 && s == 0 && h == 0 && d == 0 && g == 0) continue;
            if (sb.Length > 0) sb.Append('|');
            sb.Append(k1.AtomNames[i]).Append("(runs=").Append(Gof72UiSigned(r)).Append(",steps=").Append(Gof72UiSigned(s)).Append(",hits=").Append(Gof72UiSigned(h)).Append(",declined=").Append(Gof72UiSigned(d)).Append(",drift=").Append(Gof72UiSigned(g)).Append(')');
        }
        return sb.Length == 0 ? "none" : sb.ToString();
    }

    /// <summary>kernel.v23 顶层计数精确增量（drift 必 0、castSeq 必 +1）。</summary>
    static bool S517KernelExact(RuleCore.AtomExecChannelSnapshotForTest k0, RuleCore.AtomExecChannelSnapshotForTest k1, int runs, int steps, int hits, int declined)
    {
        if (k0 == null || k1 == null) return false;
        return k1.Runs - k0.Runs == runs && k1.Steps - k0.Steps == steps && k1.Hits - k0.Hits == hits && k1.Declined - k0.Declined == declined && k1.Drift - k0.Drift == 0 && k1.CastSeq - k0.CastSeq == 1;
    }

    /// <summary>kernel.v23 整通道冻结（跨 EndTurn 不重跑原子的只读闸；同 S516A V23OwnDeltaZero 口径再加逐原子文本）。</summary>
    static bool S517KernelFrozen(RuleCore.AtomExecChannelSnapshotForTest k0, RuleCore.AtomExecChannelSnapshotForTest k1)
    {
        if (k0 == null || k1 == null) return false;
        return k0.Runs == k1.Runs && k0.Steps == k1.Steps && k0.Hits == k1.Hits && k0.Declined == k1.Declined && k0.Drift == k1.Drift && k0.CastSeq == k1.CastSeq && string.Equals(k0.AtomsText ?? "", k1.AtomsText ?? "", StringComparison.Ordinal);
    }

    /// <summary>旧独立 lane（mana/summon/frame）与旧 Scb/Dh/Pilot 二十计数逐项 Δ0。</summary>
    static bool S517LegacyLaneZero(S513Atom b, S513Atom a)
    {
        if (b == null || a == null) return false;
        return a.ManaRows == b.ManaRows && a.ManaApplied == b.ManaApplied && a.ManaSpirit == b.ManaSpirit && a.ManaFaith == b.ManaFaith && a.ManaQuest == b.ManaQuest && a.ManaCreate == b.ManaCreate && a.ManaRefill == b.ManaRefill
            && a.SumRows == b.SumRows && a.SumRounds == b.SumRounds && a.Summoned == b.Summoned && a.SumVfx == b.SumVfx
            && a.FrameAtt == b.FrameAtt && a.FrameRuns == b.FrameRuns && a.FrameSteps == b.FrameSteps && a.FrameHits == b.FrameHits && a.FrameDeclined == b.FrameDeclined && a.FrameDrift == b.FrameDrift
            && a.ScbExec == b.ScbExec && a.DhExec == b.DhExec && a.PilotExec == b.PilotExec;
    }

    static bool S517Quiet(S513Atom b, S513Atom a, S517Old ob, S517Old oa) { return S517LegacyLaneZero(b, a) && S517OldSame(ob, oa); }

    // ── 只读区域/手牌/牌库 helpers ──────────────────────────────────────────────────────────────────────────────────────────
    static string S517ZoneIds(List<CardInstance> zone)
    {
        if (zone == null || zone.Count == 0) return "empty";
        var sb = new StringBuilder();
        for (int i = 0; i < zone.Count; i++)
        {
            if (i > 0) sb.Append(',');
            var c = zone[i];
            sb.Append(c != null && c.Card != null ? c.Card.Id : "?").Append('#').Append(c != null ? c.Id : 0);
        }
        return sb.ToString();
    }

    /// <summary>zone 与期望的实例引用逐位 ReferenceEquals（顺序敏感）。</summary>
    static bool S517RefsEqual(List<CardInstance> zone, params CardInstance[] exp)
    {
        if (zone == null || exp == null) return false;
        if (zone.Count != exp.Length) return false;
        for (int i = 0; i < exp.Length; i++) if (!ReferenceEquals(zone[i], exp[i])) return false;
        return true;
    }

    static bool S517HasInst(List<CardInstance> zone, CardInstance inst)
    {
        if (zone == null || inst == null) return false;
        for (int i = 0; i < zone.Count; i++) if (ReferenceEquals(zone[i], inst)) return true;
        return false;
    }

    /// <summary>TempBuff 逐条只读转储（日志/诊断用，不参与判定；同 S516ATemps 口径但本文件自持）：K/N:Name=Value@own/tow:myNext|eot:perm|tmp:extr:rec:none:src=…。</summary>
    static string S517Temps(UnitState u)
    {
        if (u == null) return "unit=null";
        if (u.TempBuffs == null) return "tempBuffs=null";
        var sb = new StringBuilder();
        sb.Append("tempBuffs=").Append(u.TempBuffs.Count).Append('[');
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (i > 0) sb.Append(';');
            if (b == null) { sb.Append("null"); continue; }
            sb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name ?? "?").Append('=').Append(b.Value)
              .Append("@own").Append(b.Owner).Append("/tow").Append(b.TargetOwner)
              .Append(b.UntilMyNextTurn ? "/myNext" : "/eot").Append(b.Permanent ? "/perm" : "/notperm").Append(b.Extrinsic ? "/extr" : "/nonextr")
              .Append(b.TraitRec != null ? "/rec" : "/norec").Append("/src=").Append(b.Src ?? "null");
        }
        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>TempBuff 逐格核（EOT/PTS bt1 限时）：非关键词、Name/Value/Owner=TargetOwner=owner、UntilMyNextTurn 按期望、UntilOpponentNextTurn=false、非 Permanent、非 Extrinsic、无 TraitRec、Src 同时含 B03W2|cardId|E| 或 |P| 与 atomv23:cardId#。</summary>
    static bool S517TimedTempOk(UnitState u, string name, int value, int owner, bool untilMyNextTurn, string cardId, bool eot)
    {
        if (u == null || u.TempBuffs == null) return false;
        string tag = "B03W2|" + cardId + "|" + (eot ? "E" : "P") + "|";
        string tok = "atomv23:" + cardId + "#";
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword || b.Name != name || b.Value != value || b.Owner != owner || b.TargetOwner != owner || b.UntilMyNextTurn != untilMyNextTurn || b.UntilOpponentNextTurn || b.Permanent || b.Extrinsic || b.TraitRec != null) continue;
            if (b.Src == null || b.Src.IndexOf(tag, StringComparison.Ordinal) < 0 || b.Src.IndexOf(tok, StringComparison.Ordinal) < 0) continue;
            return true;
        }
        return false;
    }

    /// <summary>会话517主对话夹具订正：PTS 场景要跨自然回合（Enemy BeginTurn 会触发环境附魔/Talent 等与本效果无关的事件），
    /// 不可要求旁观者/督军的整份 V23Snap（含环境给的词条/临时修饰）逐字不变。只核本效果该负责的：核心面板(存活/残骸/攻/远攻/甲/血/上限)保持基线，且身上没有任何由本合成卡 Src 产生的 TempBuff。</summary>
    static string S517CoreStats(UnitState u)
    {
        if (u == null) return "null";
        return (u.IsAlive ? "1" : "0") + "/" + (u.IsRemnant ? "1" : "0") + "/" + u.Attack + "/" + u.RangedAttack + "/" + u.Armor + "/" + u.Health + "/" + u.MaxHealth;
    }

    static bool S517NoSynthTemps(UnitState u, string synthId)
    {
        if (u == null || u.TempBuffs == null) return true;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b != null && b.Src != null && synthId != null && b.Src.IndexOf(synthId, StringComparison.Ordinal) >= 0) return false;
        }
        return true;
    }

    // ── P-SELF 公开门面所需最小构造（同 B577 公开 API 口径）─────────────────────────────────────────────────────────────────
    static CardDef S517TacticCard(string id, string name)
    {
        var c = new CardDef(id, string.IsNullOrEmpty(name) ? id : name, "tactic", "", "common", "Test", 0, 0, 0, 0);
        c.AttachCardType(20);
        return c;
    }

    static CardAbilitiesTruth.LogicDto S517SynRow(CardAbilitiesTruth.BuffDto b)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 40, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }, buff = b };
    }

    static CardAbilitiesTruth.CardDto S517SynTc(string id, CardAbilitiesTruth.BuffDto b)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { S517SynRow(b) } } } };
    }

    static int S517TmpN(UnitState u) { int n = V18TempCount(u); return n < 0 ? 0 : n; }
    static int S517TrN(UnitState u) { int n = V18TraitRecCount(u); return n < 0 ? 0 : n; }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DRAW 1/5 · ATOM_S517_DRAW_ASH53 — Reclaim the Stars（真可见战术，费7，targeted0，非 ephemeral）
    //    truth：ability[0].trigger0 logic[0] ca0 drawCard pa10(己方) fm5 ta0(any 顶抽不看牌种) ⇒ Draw atom Mode=top DrawCount=5。
    //    预备：RaiseEnergy(20/20)；清双方随从/手牌；own.Deck 内部(底→顶) = [T5,T4,S2,T3,T2,S1,T1]（顶→底 T1(unit),S1(tactic),T2(unit),T3(unit),S2(tactic),T4(unit),T5(unit)）；
    //          敌方手牌 1 张真卡 + 牌库 1 张真卡作「不受影响」见证。AddToHand(ASH53) 后手牌 [ASH53] idx0。
    //    期望：playCode=0；energy 20→13 付7；hand=[T1,S1,T2,T3,S2] 恰 5 张同一实例（tactics S1/S2 不被滤）；deck=[T5,T4] 原引用（顶 T4）；
    //          ASH53 在弃牌 discard+1；own fatigue/warlord hp 不变；foe 手牌/牌库/疲劳/督军不变；不新增单位；RNGΔ0；
    //          kernel(1,1,5,0) + Draw(1,1,5,0) 仅此原子；旧分族/旧 lane Δ0。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517DrawAsh53(BattleDriver drv)
    {
        string fx = "ATOM_S517_DRAW_ASH53", sc = "ASH53_NATURAL_PLAY_TOP_DRAW_FM5_PA10_SELF_INCLUDES_TACTICS", route = "natural_hand_drv.SimulatePlay";
        string cardId = S517Ash53Id;
        var g = new S517Gate(false);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        var def = FindCard(cardId); var t1d = FindCard("BL2"); var t2d = FindCard("UM6"); var t3d = FindCard("ASH61"); var t4d = FindCard("TL61"); var t5d = FindCard("SW5"); var s1d = FindCard("AM47"); var s2d = FindCard("ASH36");
        bool defsOk = def != null && t1d != null && t2d != null && t3d != null && t4d != null && t5d != null && s1d != null && s2d != null;
        g.Prep("defsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("defAsh53", def.Id == cardId && def.Cost == 7 && def.CardType == 20 && def.Targeted == 0 && !def.IsUnit);
        g.Prep("witnessKinds", t1d.IsUnit && t2d.IsUnit && t3d.IsUnit && t4d.IsUnit && t5d.IsUnit && !s1d.IsUnit && !s2d.IsUnit && s1d.CardType == 20 && s2d.CardType == 20);
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        // 己方牌库：内部列表 index0=底、末尾=顶。顶→底 T1,S1,T2,T3,S2,T4,T5。
        ps.Deck.Clear(); os.Deck.Clear();
        var t1 = ctx.NewInstance(t1d); var t2 = ctx.NewInstance(t2d); var t3 = ctx.NewInstance(t3d); var t4 = ctx.NewInstance(t4d); var t5 = ctx.NewInstance(t5d); var s1 = ctx.NewInstance(s1d); var s2 = ctx.NewInstance(s2d);
        ps.Deck.Add(t5); ps.Deck.Add(t4); ps.Deck.Add(s2); ps.Deck.Add(t3); ps.Deck.Add(t2); ps.Deck.Add(s1); ps.Deck.Add(t1);
        var foeHandW = AddToHand(ctx, foe, t4d); var foeDeckW = ctx.NewInstance(t2d); os.Deck.Add(foeDeckW);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count, pf0 = ps.Fatigue;
        int fh0 = os.Hand.Count, fd0 = os.Deck.Count, ff0 = os.Fatigue;
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int ownU0 = V15UnitCount(ctx, me), foeU0 = V15UnitCount(ctx, foe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe); int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health;
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("handReady", h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst));
        g.Prep("deckPrepared7", deck0 == 7 && ReferenceEquals(ps.Deck[6], t1) && ReferenceEquals(ps.Deck[0], t5));
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("foeWitnessReady", fh0 == 1 && fd0 == 1 && ReferenceEquals(os.Hand[0], foeHandW) && ReferenceEquals(os.Deck[0], foeDeckW));
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " cardType=" + def.CardType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " ownHand=" + h0 + "[" + S517ZoneIds(ps.Hand) + "] ownDeckBottomToTop=[" + S517ZoneIds(ps.Deck) + "] foeHand=" + fh0 + " foeDeck=" + fd0 + " energy=" + e0 + "/" + ps.MaxEnergy + " prepOk=" + g.PrepOk);
        if (!g.PrepOk || engineHandIdx < 0) { S517Abort(fx, sc, route, cardId, g); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " slot=-1 via=drv.SimulatePlay kernelBefore[" + S517KFlat(k0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var k1 = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, deckAfter = ps.Deck.Count, pfAfter = ps.Fatigue;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst) && V18InDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        g.Play("playCodeOk", playCode == RuleCodes.OK);
        g.Play("energyOk", e0 == 20 && def.Cost == 7 && costPaid == 7 && eAfter == 13 && ps.MaxEnergy == 20);
        g.Play("handExact5Refs", S517RefsEqual(ps.Hand, t1, s1, t2, t3, s2));
        g.Play("deckExact2Refs", S517RefsEqual(ps.Deck, t5, t4));
        g.Play("castCardLeftToDiscard", !inHand && inDiscard && dAfter == d0 + 1);
        // 只测 Draw：己方督军只断言疲劳与 HP 不变；整份 V23Snap 是否逐字不变仅写进 RESULT 作旁证（不把其它真实触发误判成 Draw 缺陷）。
        g.Play("ownFatigueAndWarlordHpSame", pfAfter == pf0 && wMy.Health == wMyHp0);
        g.Play("foeUntouched", os.Hand.Count == fh0 && S517RefsEqual(os.Hand, foeHandW) && os.Deck.Count == fd0 && S517RefsEqual(os.Deck, foeDeckW) && os.Fatigue == ff0 && wFoe.Health == wFoeHp0 && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal));
        g.Play("noUnitsAdded", ownU0 == V15UnitCount(ctx, me) && foeU0 == V15UnitCount(ctx, foe) && FindOnBoard(ctx, me, cardId) == null);
        g.Play("rngSame", ctx.RandomNumbersIndex == rng0);
        g.Play("kernelDelta", V23AtomDeltaOk(c0.V23, c1.V23, 1, 1, 5, 0, 0, 0, 0, 0));
        g.Play("atomDrawExact", S517AtomExact(k0, k1, "Draw", 1, 1, 5, 0));
        g.Play("atomsOnlyDraw", S517AtomsOnly(k0, k1, "Draw"));
        g.Play("kernelTopExact", S517KernelExact(k0, k1, 1, 1, 5, 0));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        L(fx + " stageLog:" + EventsSince(ctx, ev0));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " directSimulatePlay=1 simSlot=-1 card=" + cardId + " cardName=" + def.Name + " cost=" + def.Cost
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + ps.MaxEnergy + " costPaid=" + costPaid
            + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfter[" + S517ZoneIds(ps.Hand) + "] deckCountBefore=" + deck0 + " deckCountAfter=" + deckAfter + " deckAfterBottomToTop[" + S517ZoneIds(ps.Deck) + "]"
            + " expectedHand=[BL2,AM47,UM6,ASH61,ASH36] expectedDeckBottomToTop=[SW5,TL61] discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " fatigueBefore=" + pf0 + " fatigueAfter=" + pfAfter + " myWarlordHpBefore=" + wMyHp0 + " myWarlordHpAfter=" + wMy.Health + " foeWarlordHpBefore=" + wFoeHp0 + " foeWarlordHpAfter=" + wFoe.Health
            + " foeHandCountBefore=" + fh0 + " foeHandCountAfter=" + os.Hand.Count + " foeDeckCountBefore=" + fd0 + " foeDeckCountAfter=" + os.Deck.Count + " foeFatigueAfter=" + os.Fatigue
            + " ownUnitsBefore=" + ownU0 + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeU0 + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " rngBefore=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(k1) + "] atomsDelta=" + S517AtomsDelta(k0, k1)
            + " " + S517GateTail(g) + " NOTE=S517_DRAW_ASH53_natural_hand_real_SimulatePlay_top_draw_fm5_pa10_self_tactics_not_filtered_RNG0; not_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DRAW 2/5 · ATOM_S517_DRAW_DCBD — Master Tactician（隐藏长 id 真卡，费2，targeted0，ephemeral）
    //    truth：ability[0].trigger0 logic[0] ca0 drawCard pa10 无 furtherMultiplier(fm=0) ta0 any ⇒ DrawCount = fm>0?fm:1 = 1 张顶抽。
    //    预备：RaiseEnergy；清随从/手牌；own.Deck 底→顶=[T4,S2,T3,T2,S1,T1]（顶→底 T1,S1,T2,T3,S2,T4），含 3 单位 2 战术；敌手牌/牌库见证各1。
    //    期望：playCode0；energy20→18 付2；hand=[T1] 恰1张同一实例（只顶抽1张，非0/2）；deck=[T4,S2,T3,T2,S1] 5张原引用；ephemeral 离手
    //          （弃牌/除外去向不断言，只读）；RNGΔ0；不新增单位；both warlords/foe unchanged；kernel(1,1,1,0) Draw(1,1,1,0) 仅此原子；旧通道 Δ0。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517DrawDcbd(BattleDriver drv)
    {
        string fx = "ATOM_S517_DRAW_DCBD", sc = "DCBD_NATURAL_PLAY_TOP_DRAW_FM0_AS_ONE_EPHEMERAL_DESTINATION_DIAGNOSTIC_ONLY", route = "natural_hand_drv.SimulatePlay";
        string cardId = S517DcbdId;
        var g = new S517Gate(false);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        var def = FindCard(cardId); var t1d = FindCard("BL2"); var t2d = FindCard("UM6"); var t3d = FindCard("ASH61"); var t4d = FindCard("TL61"); var s1d = FindCard("AM47"); var s2d = FindCard("ASH36");
        bool defsOk = def != null && t1d != null && t2d != null && t3d != null && t4d != null && s1d != null && s2d != null;
        g.Prep("defsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("defDcbd", def.Id == cardId && def.Cost == 2 && def.CardType == 20 && def.Targeted == 0 && !def.IsUnit);
        g.Prep("witnessKinds", t1d.IsUnit && t2d.IsUnit && t3d.IsUnit && t4d.IsUnit && !s1d.IsUnit && !s2d.IsUnit);
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        ps.Deck.Clear(); os.Deck.Clear();
        var t1 = ctx.NewInstance(t1d); var t2 = ctx.NewInstance(t2d); var t3 = ctx.NewInstance(t3d); var t4 = ctx.NewInstance(t4d); var s1 = ctx.NewInstance(s1d); var s2 = ctx.NewInstance(s2d);
        // 底→顶 [T4,S2,T3,T2,S1,T1]；顶→底 T1,S1,T2,T3,S2,T4。
        ps.Deck.Add(t4); ps.Deck.Add(s2); ps.Deck.Add(t3); ps.Deck.Add(t2); ps.Deck.Add(s1); ps.Deck.Add(t1);
        var foeHandW = AddToHand(ctx, foe, t4d); var foeDeckW = ctx.NewInstance(t2d); os.Deck.Add(foeDeckW);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count, pf0 = ps.Fatigue;
        int fh0 = os.Hand.Count, fd0 = os.Deck.Count, ff0 = os.Fatigue;
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int ownU0 = V15UnitCount(ctx, me), foeU0 = V15UnitCount(ctx, foe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe); int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health, wMy0_Armor = wMy.Armor;
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("handReady", h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst));
        g.Prep("deckPrepared6", deck0 == 6 && ReferenceEquals(ps.Deck[5], t1) && ReferenceEquals(ps.Deck[0], t4));
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("foeWitnessReady", fh0 == 1 && fd0 == 1 && ReferenceEquals(os.Hand[0], foeHandW) && ReferenceEquals(os.Deck[0], foeDeckW));
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " cardType=" + def.CardType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " ownHand=" + h0 + "[" + S517ZoneIds(ps.Hand) + "] ownDeckBottomToTop=[" + S517ZoneIds(ps.Deck) + "] foeHand=" + fh0 + " foeDeck=" + fd0 + " energy=" + e0 + "/" + ps.MaxEnergy + " prepOk=" + g.PrepOk);
        if (!g.PrepOk || engineHandIdx < 0) { S517Abort(fx, sc, route, cardId, g); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " slot=-1 via=drv.SimulatePlay kernelBefore[" + S517KFlat(k0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var k1 = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, deckAfter = ps.Deck.Count, pfAfter = ps.Fatigue;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst) && V18InDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        g.Play("playCodeOk", playCode == RuleCodes.OK);
        g.Play("energyOk", e0 == 20 && def.Cost == 2 && costPaid == 2 && eAfter == 18 && ps.MaxEnergy == 20);
        g.Play("handExact1Ref", S517RefsEqual(ps.Hand, t1));
        g.Play("deckExact5Refs", S517RefsEqual(ps.Deck, t4, s2, t3, t2, s1));
        g.Play("castCardLeftHand", !inHand && !S517HasInst(ps.Hand, inst));
        // ⚠ DCBD 自带 ability[1] trigger145「Codex: Your Warlord gains Armour 1 this turn」：若 Player 默认督军带 codex 标签，真实打出会合法给己方督军挂 EOT 护甲。
        //    本景只测 Draw 原子：只断言己方督军 HP 不变，不断言督军整份 V23Snap 不变（避免把真实的 Codex 旁支效果误判为 Draw 缺陷）；warlordArmorAfter 只读记录。
        g.Play("ownFatigueAndWarlordHpSame", pfAfter == pf0 && wMy.Health == wMyHp0);
        g.Play("foeUntouched", os.Hand.Count == fh0 && S517RefsEqual(os.Hand, foeHandW) && os.Deck.Count == fd0 && S517RefsEqual(os.Deck, foeDeckW) && os.Fatigue == ff0 && wFoe.Health == wFoeHp0 && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal));
        g.Play("noUnitsAdded", ownU0 == V15UnitCount(ctx, me) && foeU0 == V15UnitCount(ctx, foe) && FindOnBoard(ctx, me, cardId) == null);
        g.Play("rngSame", ctx.RandomNumbersIndex == rng0);
        g.Play("kernelDelta", V23AtomDeltaOk(c0.V23, c1.V23, 1, 1, 1, 0, 0, 0, 0, 0));
        g.Play("atomDrawExact", S517AtomExact(k0, k1, "Draw", 1, 1, 1, 0));
        g.Play("atomsOnlyDraw", S517AtomsOnly(k0, k1, "Draw"));
        g.Play("kernelTopExact", S517KernelExact(k0, k1, 1, 1, 1, 0));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        L(fx + " stageLog:" + EventsSince(ctx, ev0));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " directSimulatePlay=1 simSlot=-1 card=" + cardId + " cardName=" + def.Name + " cost=" + def.Cost
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + ps.MaxEnergy + " costPaid=" + costPaid
            + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfter[" + S517ZoneIds(ps.Hand) + "] deckCountBefore=" + deck0 + " deckCountAfter=" + deckAfter + " deckAfterBottomToTop[" + S517ZoneIds(ps.Deck) + "]"
            + " expectedHand=[BL2] expectedDeckBottomToTop=[TL61,ASH36,ASH61,UM6,AM47] discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " discardDestinationDiagnosticOnly=1 tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " ownWarlordArmorBefore=" + wMy0_Armor + " ownWarlordArmorAfter=" + wMy.Armor + " ownWarlordSnapSame=" + String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) + " codexSideEffectNotGated=1"
            + " fatigueBefore=" + pf0 + " fatigueAfter=" + pfAfter + " myWarlordHpBefore=" + wMyHp0 + " myWarlordHpAfter=" + wMy.Health + " foeWarlordHpBefore=" + wFoeHp0 + " foeWarlordHpAfter=" + wFoe.Health
            + " foeHandCountBefore=" + fh0 + " foeHandCountAfter=" + os.Hand.Count + " foeDeckCountBefore=" + fd0 + " foeDeckCountAfter=" + os.Deck.Count + " foeFatigueAfter=" + os.Fatigue
            + " ownUnitsBefore=" + ownU0 + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeU0 + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " rngBefore=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(k1) + "] atomsDelta=" + S517AtomsDelta(k0, k1)
            + " " + S517GateTail(g) + " NOTE=S517_DRAW_DCBD_natural_hand_real_SimulatePlay_top_draw_fm0_one_card_ephemeral_discard_zone_not_gated_RNG0; not_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DRAW 3/5 · ATOM_S517_DRAW_SOR58 — Devout Warriors（真可见战术，费1，targeted0，非 ephemeral）
    //    truth：ability[0].trigger0 logic[0] ca0 drawCard pa10 ta65(inDeckFiltered) friendlyUnits=1 enemyUnits=0 includeMinions=1(maxTargets=1, includeSpells 缺=0, kw0)。
    //    预备：RaiseEnergy；清随从/手牌；own.Deck 底→顶=[X2(tactic ASH36), U_ONLY(unit UM6), X1(tactic AM47)]（顶→底 X1,U_ONLY,X2）；敌手牌/牌库见证各1。
    //    期望：playCode0；energy20→19 付1；hand=[U_ONLY] 恰1张同一实例（从牌库中间定向取部队，不取顶 X1 战术、不取底 X2）；deck=[X2,X1] 2张原引用（顶仍 X1）；
    //          SOR58 在弃牌 d0+1；单候选≤maxTargets1 不裁剪 ⇒ RNGΔ0；fatigue/own warlord hp 不变；foe 手/库/疲劳/督军不变；不新增单位；
    //          kernel(1,1,1,0) + Draw(1,1,1,0) 仅此原子；旧通道/旧 lane Δ0。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517DrawSor58(BattleDriver drv)
    {
        string fx = "ATOM_S517_DRAW_SOR58", sc = "SOR58_NATURAL_PLAY_TUTOR_TA65_MINIONS_ONLY_SINGLE_CANDIDATE_NO_RNG", route = "natural_hand_drv.SimulatePlay";
        string cardId = S517Sor58Id;
        var g = new S517Gate(false);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        var def = FindCard(cardId); var x1d = FindCard("AM47"); var uOnlyD = FindCard("UM6"); var x2d = FindCard("ASH36"); var fhDef = FindCard("BL2"); var fdDef = FindCard("ASH61");
        bool defsOk = def != null && x1d != null && uOnlyD != null && x2d != null && fhDef != null && fdDef != null;
        g.Prep("defsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("defSor58", def.Id == cardId && def.Cost == 1 && def.CardType == 20 && def.Targeted == 0 && !def.IsUnit);
        g.Prep("witnessKinds", uOnlyD.IsUnit && !x1d.IsUnit && !x2d.IsUnit && x1d.CardType == 20 && x2d.CardType == 20);
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        ps.Deck.Clear(); os.Deck.Clear();
        var x1 = ctx.NewInstance(x1d); var uOnly = ctx.NewInstance(uOnlyD); var x2 = ctx.NewInstance(x2d);
        // 底→顶 [X2, U_ONLY, X1]；顶→底 X1(tactic), U_ONLY(unit), X2(tactic)。
        ps.Deck.Add(x2); ps.Deck.Add(uOnly); ps.Deck.Add(x1);
        var foeHandW = AddToHand(ctx, foe, fhDef); var foeDeckW = ctx.NewInstance(fdDef); os.Deck.Add(foeDeckW);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count, pf0 = ps.Fatigue;
        int fh0 = os.Hand.Count, fd0 = os.Deck.Count, ff0 = os.Fatigue;
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int ownU0 = V15UnitCount(ctx, me), foeU0 = V15UnitCount(ctx, foe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe); int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health;
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("handReady", h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst));
        g.Prep("deckPrepared3TopTactic", deck0 == 3 && ReferenceEquals(ps.Deck[2], x1) && ReferenceEquals(ps.Deck[1], uOnly) && ReferenceEquals(ps.Deck[0], x2));
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("foeWitnessReady", fh0 == 1 && fd0 == 1 && ReferenceEquals(os.Hand[0], foeHandW) && ReferenceEquals(os.Deck[0], foeDeckW));
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " cardType=" + def.CardType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " ownHand=" + h0 + "[" + S517ZoneIds(ps.Hand) + "] ownDeckBottomToTop=[" + S517ZoneIds(ps.Deck) + "] foeHand=" + fh0 + " foeDeck=" + fd0 + " energy=" + e0 + "/" + ps.MaxEnergy + " prepOk=" + g.PrepOk);
        if (!g.PrepOk || engineHandIdx < 0) { S517Abort(fx, sc, route, cardId, g); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " slot=-1 via=drv.SimulatePlay kernelBefore[" + S517KFlat(k0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var k1 = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, deckAfter = ps.Deck.Count, pfAfter = ps.Fatigue;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst) && V18InDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        g.Play("playCodeOk", playCode == RuleCodes.OK);
        g.Play("energyOk", e0 == 20 && def.Cost == 1 && costPaid == 1 && eAfter == 19 && ps.MaxEnergy == 20);
        g.Play("handExactDrawnTutorUnitOnly", S517RefsEqual(ps.Hand, uOnly));
        g.Play("deckExactTwoRemainingTactics", S517RefsEqual(ps.Deck, x2, x1));
        g.Play("castCardLeftToDiscard", !inHand && inDiscard && dAfter == d0 + 1);
        // 只测 Draw：己方督军只断言疲劳与 HP 不变；整份 V23Snap 是否逐字不变仅写进 RESULT 作旁证（不把其它真实触发误判成 Draw 缺陷）。
        g.Play("ownFatigueAndWarlordHpSame", pfAfter == pf0 && wMy.Health == wMyHp0);
        g.Play("foeUntouched", os.Hand.Count == fh0 && S517RefsEqual(os.Hand, foeHandW) && os.Deck.Count == fd0 && S517RefsEqual(os.Deck, foeDeckW) && os.Fatigue == ff0 && wFoe.Health == wFoeHp0 && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal));
        g.Play("noUnitsAdded", ownU0 == V15UnitCount(ctx, me) && foeU0 == V15UnitCount(ctx, foe) && FindOnBoard(ctx, me, cardId) == null);
        g.Play("rngSame", ctx.RandomNumbersIndex == rng0);
        g.Play("kernelDelta", V23AtomDeltaOk(c0.V23, c1.V23, 1, 1, 1, 0, 0, 0, 0, 0));
        g.Play("atomDrawExact", S517AtomExact(k0, k1, "Draw", 1, 1, 1, 0));
        g.Play("atomsOnlyDraw", S517AtomsOnly(k0, k1, "Draw"));
        g.Play("kernelTopExact", S517KernelExact(k0, k1, 1, 1, 1, 0));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        L(fx + " stageLog:" + EventsSince(ctx, ev0));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " directSimulatePlay=1 simSlot=-1 card=" + cardId + " cardName=" + def.Name + " cost=" + def.Cost
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + ps.MaxEnergy + " costPaid=" + costPaid
            + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfter[" + S517ZoneIds(ps.Hand) + "] deckCountBefore=" + deck0 + " deckCountAfter=" + deckAfter + " deckAfterBottomToTop[" + S517ZoneIds(ps.Deck) + "]"
            + " expectedHand=[UM6] expectedDeckBottomToTop=[ASH36,AM47] discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " fatigueBefore=" + pf0 + " fatigueAfter=" + pfAfter + " myWarlordHpBefore=" + wMyHp0 + " myWarlordHpAfter=" + wMy.Health + " foeWarlordHpBefore=" + wFoeHp0 + " foeWarlordHpAfter=" + wFoe.Health
            + " foeHandCountBefore=" + fh0 + " foeHandCountAfter=" + os.Hand.Count + " foeDeckCountBefore=" + fd0 + " foeDeckCountAfter=" + os.Deck.Count + " foeFatigueAfter=" + os.Fatigue
            + " ownUnitsBefore=" + ownU0 + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeU0 + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " rngBefore=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(k1) + "] atomsDelta=" + S517AtomsDelta(k0, k1)
            + " " + S517GateTail(g) + " NOTE=S517_DRAW_SOR58_natural_hand_real_SimulatePlay_tutor_ta65_includeMinions_only_max1_single_candidate_draws_middle_unit_keeps_tactics_RNG0; not_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DRAW 4/5 · ATOM_S517_DRAW_SOR58_NOCAND — 同 SOR58 自然出牌，边界：己方牌库仅 2 张战术（全无部队候选）。
    //    预备：own.Deck 底→顶=[S2(ASH36), S1(AM47)]（顶→底 S1,S2 全战术）；敌手/库见证各1。
    //    期望：照常结算并付费：playCode0；energy20→19 付1；hand 为空（抽0）；deck=[S2,S1] 2张原引用不变（不顶抽替代）；SOR58 进弃牌 d0+1；
    //          own fatigue 不变、warlord hp 不变（定向抽零候选不调用 RuleCore.Draw、不疲劳）；foe 不动；RNGΔ0（零候选不掷骰）；
    //          kernel runs1 steps1 hits0 declined1 + Draw(runs=1 steps=1 hits=0 declined=1 drift=0) 仅此原子；不退费不回滚离手。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517DrawSor58NoCand(BattleDriver drv)
    {
        string fx = "ATOM_S517_DRAW_SOR58_NOCAND", sc = "SOR58_NATURAL_PLAY_TUTOR_NO_MINION_CANDIDATE_PAID_DRAW_ZERO_NO_FATIGUE", route = "natural_hand_drv.SimulatePlay";
        string cardId = S517Sor58Id;
        var g = new S517Gate(false);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        var def = FindCard(cardId); var s1d = FindCard("AM47"); var s2d = FindCard("ASH36"); var fhDef = FindCard("BL2"); var fdDef = FindCard("ASH61");
        bool defsOk = def != null && s1d != null && s2d != null && fhDef != null && fdDef != null;
        g.Prep("defsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("defSor58", def.Id == cardId && def.Cost == 1 && def.CardType == 20 && def.Targeted == 0 && !def.IsUnit);
        g.Prep("witnessKinds", !s1d.IsUnit && !s2d.IsUnit && s1d.CardType == 20 && s2d.CardType == 20);
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        ps.Deck.Clear(); os.Deck.Clear();
        var s1 = ctx.NewInstance(s1d); var s2 = ctx.NewInstance(s2d);
        // 底→顶 [S2, S1]；顶→底 S1(tactic), S2(tactic)。无任何部队候选。
        ps.Deck.Add(s2); ps.Deck.Add(s1);
        var foeHandW = AddToHand(ctx, foe, fhDef); var foeDeckW = ctx.NewInstance(fdDef); os.Deck.Add(foeDeckW);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count, pf0 = ps.Fatigue;
        int fh0 = os.Hand.Count, fd0 = os.Deck.Count, ff0 = os.Fatigue;
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int ownU0 = V15UnitCount(ctx, me), foeU0 = V15UnitCount(ctx, foe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe); int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health;
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("handReady", h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst));
        g.Prep("deckPreparedTwoTacticsOnly", deck0 == 2 && ReferenceEquals(ps.Deck[1], s1) && ReferenceEquals(ps.Deck[0], s2));
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("foeWitnessReady", fh0 == 1 && fd0 == 1 && ReferenceEquals(os.Hand[0], foeHandW) && ReferenceEquals(os.Deck[0], foeDeckW));
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " cardType=" + def.CardType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " ownHand=" + h0 + "[" + S517ZoneIds(ps.Hand) + "] ownDeckBottomToTop=[" + S517ZoneIds(ps.Deck) + "] foeHand=" + fh0 + " foeDeck=" + fd0 + " energy=" + e0 + "/" + ps.MaxEnergy + " prepOk=" + g.PrepOk);
        if (!g.PrepOk || engineHandIdx < 0) { S517Abort(fx, sc, route, cardId, g); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " slot=-1 via=drv.SimulatePlay kernelBefore[" + S517KFlat(k0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var k1 = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, deckAfter = ps.Deck.Count, pfAfter = ps.Fatigue;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst) && V18InDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        g.Play("playCodeOk", playCode == RuleCodes.OK);
        g.Play("energyPaid1NoRefund", e0 == 20 && def.Cost == 1 && costPaid == 1 && eAfter == 19 && ps.MaxEnergy == 20);
        g.Play("handEmptyZeroDrawn", S517RefsEqual(ps.Hand));
        g.Play("deckExactTwoTacticsUnchangedRefs", S517RefsEqual(ps.Deck, s2, s1));
        g.Play("castCardLeftToDiscard", !inHand && inDiscard && dAfter == d0 + 1);
        g.Play("noFatigueNoDamageOwnWarlordHpSame", pfAfter == pf0 && wMy.Health == wMyHp0);
        g.Play("foeUntouched", os.Hand.Count == fh0 && S517RefsEqual(os.Hand, foeHandW) && os.Deck.Count == fd0 && S517RefsEqual(os.Deck, foeDeckW) && os.Fatigue == ff0 && wFoe.Health == wFoeHp0 && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal));
        g.Play("noUnitsAdded", ownU0 == V15UnitCount(ctx, me) && foeU0 == V15UnitCount(ctx, foe) && FindOnBoard(ctx, me, cardId) == null);
        g.Play("rngSame", ctx.RandomNumbersIndex == rng0);
        g.Play("kernelDeltaRuns1Steps1Hits0Declined1", V23AtomDeltaOk(c0.V23, c1.V23, 1, 1, 0, 1, 0, 0, 0, 0));
        g.Play("atomDrawExactZeroHitsDeclined1", S517AtomExact(k0, k1, "Draw", 1, 1, 0, 1));
        g.Play("atomsOnlyDraw", S517AtomsOnly(k0, k1, "Draw"));
        g.Play("kernelTopExactDeclined1", S517KernelExact(k0, k1, 1, 1, 0, 1));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        L(fx + " stageLog:" + EventsSince(ctx, ev0));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " directSimulatePlay=1 simSlot=-1 card=" + cardId + " cardName=" + def.Name + " cost=" + def.Cost
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + ps.MaxEnergy + " costPaid=" + costPaid
            + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfter[" + S517ZoneIds(ps.Hand) + "] deckCountBefore=" + deck0 + " deckCountAfter=" + deckAfter + " deckAfterBottomToTop[" + S517ZoneIds(ps.Deck) + "]"
            + " expectedHand=empty expectedDeckBottomToTop=[ASH36,AM47] discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " fatigueBefore=" + pf0 + " fatigueAfter=" + pfAfter + " myWarlordHpBefore=" + wMyHp0 + " myWarlordHpAfter=" + wMy.Health + " foeWarlordHpBefore=" + wFoeHp0 + " foeWarlordHpAfter=" + wFoe.Health
            + " foeHandCountBefore=" + fh0 + " foeHandCountAfter=" + os.Hand.Count + " foeDeckCountBefore=" + fd0 + " foeDeckCountAfter=" + os.Deck.Count + " foeFatigueAfter=" + os.Fatigue
            + " ownUnitsBefore=" + ownU0 + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeU0 + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " rngBefore=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(k1) + "] atomsDelta=" + S517AtomsDelta(k0, k1)
            + " " + S517GateTail(g) + " NOTE=S517_DRAW_SOR58_NOCAND_natural_hand_real_SimulatePlay_tutor_zero_minion_candidates_paid_still_off_hand_to_discard_draw0_no_fatigue_no_topdraw_RNG0; not_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DRAW 5/5 · ATOM_S517_DRAW_C4FF — Scryer's Gaze（隐藏长 id 真卡，费1，targeted0，ephemeral，spellType90）
    //    truth：ability[0].trigger0 logic[0] ca0 drawCard pa10 ta65 includeSpells=1(minions缺=0,maxTargets=1,kw0) + 同行休眠 damage{2..2 Normal vo0}
    //           + 同行休眠 buff{bt1 untilPlayerTurnStart rangeAttackChange=-2}；ca0 支只读 drawCard，兄弟块只记录不施加。
    //    预备：RaiseEnergy；清随从/手牌；own.Deck 底→顶=[U2(ASH61 unit), S_ONLY(AM47 tactic), U1(UM6 unit)]（顶→底 U1,S_ONLY,U2）；
    //          己方随从 BL26 Obliterator(6/8/0/8 tmp0)@own slot3；敌方随从 BL19 Chaos Terminator(5/6/0/6 tmp0)@foe slot6；双方督军天然在场；敌手/库见证各1。
    //    期望：playCode0；energy20→19 付1；hand=[S_ONLY] 恰1张战术同一实例（不取顶 U1 单位、不取底 U2 单位）；deck=[U2,U1] 2张原引用；
    //          休眠 damage2 不施加：己方 BL26/敌方 BL19/双方督军 V23Snap 逐字不变、HP/攻/远/甲/上限全不变；
    //          休眠 ranged−2 不施加：两随从 TempBuffs 仍 0、RangedAttack 不变；ephemeral 离手（弃牌去向只读不断言）；单候选≤1 不裁剪 RNGΔ0；
    //          kernel(1,1,1,0) + Draw(1,1,1,0) 仅此原子；旧通道/旧 lane Δ0。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517DrawC4ff(BattleDriver drv)
    {
        string fx = "ATOM_S517_DRAW_C4FF", sc = "C4FF_NATURAL_PLAY_TUTOR_TA65_SPELLS_ONLY_DORMANT_DAMAGE2_AND_RANGED_MINUS2_NOT_APPLIED", route = "natural_hand_drv.SimulatePlay";
        string cardId = S517C4ffId;
        var g = new S517Gate(false);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        var def = FindCard(cardId); var u1d = FindCard("UM6"); var sOnlyD = FindCard("AM47"); var u2d = FindCard("ASH61"); var ownDef = FindCard("BL26"); var foeUnitDef = FindCard("BL19"); var fhDef = FindCard("BL2"); var fdDef = FindCard("TL61");
        bool defsOk = def != null && u1d != null && sOnlyD != null && u2d != null && ownDef != null && foeUnitDef != null && fhDef != null && fdDef != null;
        g.Prep("defsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("defC4ff", def.Id == cardId && def.Cost == 1 && def.CardType == 20 && def.Targeted == 0 && !def.IsUnit);
        g.Prep("witnessKinds", u1d.IsUnit && u2d.IsUnit && !sOnlyD.IsUnit && sOnlyD.CardType == 20 && ownDef.IsUnit && foeUnitDef.IsUnit);
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        int sOwn = BoardSlots.SlotOf(BoardSlots.Left, 0);     // 3
        int sFoeUnit = BoardSlots.SlotOf(BoardSlots.Right, 1); // 6
        var ownU = V11InjectEnemyUnit(ctx, me, sOwn, ownDef);
        var foeU = V11InjectEnemyUnit(ctx, foe, sFoeUnit, foeUnitDef);
        if (ownU == null || foeU == null) { g.Prep("witnessUnitsInjected", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("witnessUnitsInjected", ReferenceEquals(ps.Board[sOwn], ownU) && ReferenceEquals(os.Board[sFoeUnit], foeU) && ownU.OwnerSeat == me && foeU.OwnerSeat == foe);
        ps.Deck.Clear(); os.Deck.Clear();
        var u1 = ctx.NewInstance(u1d); var sOnly = ctx.NewInstance(sOnlyD); var u2 = ctx.NewInstance(u2d);
        // 底→顶 [U2(ASH61 unit), S_ONLY(AM47 tactic), U1(UM6 unit)]；顶→底 U1(unit), S_ONLY(tactic), U2(unit)。
        ps.Deck.Add(u2); ps.Deck.Add(sOnly); ps.Deck.Add(u1);
        var foeHandW = AddToHand(ctx, foe, fhDef); var foeDeckW = ctx.NewInstance(fdDef); os.Deck.Add(foeDeckW);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count, pf0 = ps.Fatigue;
        int fh0 = os.Hand.Count, fd0 = os.Deck.Count, ff0 = os.Fatigue;
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int ownU0cnt = V15UnitCount(ctx, me), foeU0cnt = V15UnitCount(ctx, foe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ownSnap0 = V23Snap(ownU), foeSnap0 = V23Snap(foeU);
        int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health, wMyRng0 = wMy.RangedAttack, wFoeRng0 = wFoe.RangedAttack;
        int oAtk0 = ownU.Attack, oRng0 = ownU.RangedAttack, oArm0 = ownU.Armor, oHp0 = ownU.Health, oMhp0 = ownU.MaxHealth, oTmp0 = S517TmpN(ownU);
        int fAtk0 = foeU.Attack, fRng0 = foeU.RangedAttack, fArm0 = foeU.Armor, fHp0 = foeU.Health, fMhp0 = foeU.MaxHealth, fTmp0 = S517TmpN(foeU);
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("handReady", h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst));
        g.Prep("deckPrepared3TopUnitMiddleTactic", deck0 == 3 && ReferenceEquals(ps.Deck[2], u1) && ReferenceEquals(ps.Deck[1], sOnly) && ReferenceEquals(ps.Deck[0], u2));
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("foeWitnessReady", fh0 == 1 && fd0 == 1 && ReferenceEquals(os.Hand[0], foeHandW) && ReferenceEquals(os.Deck[0], foeDeckW));
        g.Prep("ownCarrierBaselineBL26", ownU.IsAlive && !ownU.IsRemnant && oAtk0 == 6 && oRng0 == 8 && oArm0 == 0 && oHp0 == 8 && oMhp0 == 8 && oTmp0 == 0);
        g.Prep("foeWitnessBaselineBL19", foeU.IsAlive && !foeU.IsRemnant && fAtk0 == 5 && fRng0 == 6 && fArm0 == 0 && fHp0 == 6 && fMhp0 == 6 && fTmp0 == 0);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " cardType=" + def.CardType + " spellType=" + def.SpellType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " ownHand=" + h0 + " ownDeckBottomToTop=[" + S517ZoneIds(ps.Deck) + "] ownUnit@slot" + sOwn + "[" + V23Snap(ownU) + "] foeUnit@slot" + sFoeUnit + "[" + V23Snap(foeU) + "] myWarlord[" + V23Snap(wMy) + "] foeWarlord[" + V23Snap(wFoe) + "] energy=" + e0 + "/" + ps.MaxEnergy + " prepOk=" + g.PrepOk);
        if (!g.PrepOk || engineHandIdx < 0) { S517Abort(fx, sc, route, cardId, g); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " slot=-1 via=drv.SimulatePlay kernelBefore[" + S517KFlat(k0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var k1 = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, deckAfter = ps.Deck.Count, pfAfter = ps.Fatigue;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst) && V18InDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        g.Play("playCodeOk", playCode == RuleCodes.OK);
        g.Play("energyOk", e0 == 20 && def.Cost == 1 && costPaid == 1 && eAfter == 19 && ps.MaxEnergy == 20);
        g.Play("handExactDrawnTacticOnly", S517RefsEqual(ps.Hand, sOnly));
        g.Play("deckExactTwoRemainingUnits", S517RefsEqual(ps.Deck, u2, u1));
        g.Play("castCardLeftHand", !inHand && !S517HasInst(ps.Hand, inst));
        g.Play("ownFatigueSame", pfAfter == pf0);
        g.Play("ownWarlordFullyUntouched", String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && wMy.Health == wMyHp0 && wMy.RangedAttack == wMyRng0);
        g.Play("foeWarlordFullyUntouched", String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal) && wFoe.Health == wFoeHp0 && wFoe.RangedAttack == wFoeRng0);
        g.Play("ownUnitFullyUntouchedSnap", String.Equals(V23Snap(ownU), ownSnap0, StringComparison.Ordinal));
        g.Play("ownUnitStatsUnchangedDormantNotApplied", ownU.IsAlive && ReferenceEquals(ps.Board[sOwn], ownU) && ownU.Attack == oAtk0 && ownU.RangedAttack == oRng0 && ownU.Armor == oArm0 && ownU.Health == oHp0 && ownU.MaxHealth == oMhp0 && S517TmpN(ownU) == oTmp0);
        g.Play("foeUnitFullyUntouchedSnap", String.Equals(V23Snap(foeU), foeSnap0, StringComparison.Ordinal));
        g.Play("foeUnitStatsUnchangedDormantNotApplied", foeU.IsAlive && ReferenceEquals(os.Board[sFoeUnit], foeU) && foeU.Attack == fAtk0 && foeU.RangedAttack == fRng0 && foeU.Armor == fArm0 && foeU.Health == fHp0 && foeU.MaxHealth == fMhp0 && S517TmpN(foeU) == fTmp0);
        g.Play("foeHandAndDeckZonesUntouched", os.Hand.Count == fh0 && S517RefsEqual(os.Hand, foeHandW) && os.Deck.Count == fd0 && S517RefsEqual(os.Deck, foeDeckW) && os.Fatigue == ff0);
        g.Play("noUnitsAdded", ownU0cnt == V15UnitCount(ctx, me) && foeU0cnt == V15UnitCount(ctx, foe) && FindOnBoard(ctx, me, cardId) == null);
        g.Play("rngSame", ctx.RandomNumbersIndex == rng0);
        g.Play("kernelDelta", V23AtomDeltaOk(c0.V23, c1.V23, 1, 1, 1, 0, 0, 0, 0, 0));
        g.Play("atomDrawExact", S517AtomExact(k0, k1, "Draw", 1, 1, 1, 0));
        g.Play("atomsOnlyDraw", S517AtomsOnly(k0, k1, "Draw"));
        g.Play("kernelTopExact", S517KernelExact(k0, k1, 1, 1, 1, 0));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        L(fx + " stageLog:" + EventsSince(ctx, ev0));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " directSimulatePlay=1 simSlot=-1 card=" + cardId + " cardName=" + def.Name + " cost=" + def.Cost
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + ps.MaxEnergy + " costPaid=" + costPaid
            + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " handAfter[" + S517ZoneIds(ps.Hand) + "] deckCountBefore=" + deck0 + " deckCountAfter=" + deckAfter + " deckAfterBottomToTop[" + S517ZoneIds(ps.Deck) + "]"
            + " expectedHand=[AM47] expectedDeckBottomToTop=[ASH61,UM6] discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " discardDestinationDiagnosticOnly=1 tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " fatigueBefore=" + pf0 + " fatigueAfter=" + pfAfter + " ownUnitBL26slot=" + sOwn + " ownUnitAtk=" + oAtk0 + "->" + ownU.Attack + " ownUnitRng=" + oRng0 + "->" + ownU.RangedAttack + " ownUnitArm=" + oArm0 + "->" + ownU.Armor + " ownUnitHp=" + oHp0 + "/" + oMhp0 + "->" + ownU.Health + "/" + ownU.MaxHealth + " ownUnitTmp=" + oTmp0 + "->" + S517TmpN(ownU)
            + " foeUnitBL19slot=" + sFoeUnit + " foeUnitAtk=" + fAtk0 + "->" + foeU.Attack + " foeUnitRng=" + fRng0 + "->" + foeU.RangedAttack + " foeUnitArm=" + fArm0 + "->" + foeU.Armor + " foeUnitHp=" + fHp0 + "/" + fMhp0 + "->" + foeU.Health + "/" + foeU.MaxHealth + " foeUnitTmp=" + fTmp0 + "->" + S517TmpN(foeU)
            + " myWarlordHp=" + wMyHp0 + "->" + wMy.Health + " myWarlordRng=" + wMyRng0 + "->" + wMy.RangedAttack + " foeWarlordHp=" + wFoeHp0 + "->" + wFoe.Health + " foeWarlordRng=" + wFoeRng0 + "->" + wFoe.RangedAttack
            + " foeHandCountBefore=" + fh0 + " foeHandCountAfter=" + os.Hand.Count + " foeDeckCountBefore=" + fd0 + " foeDeckCountAfter=" + os.Deck.Count + " foeFatigueAfter=" + os.Fatigue
            + " ownUnitsBefore=" + ownU0cnt + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeU0cnt + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " rngBefore=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(k1) + "] atomsDelta=" + S517AtomsDelta(k0, k1)
            + " " + S517GateTail(g) + " NOTE=S517_DRAW_C4FF_natural_hand_real_SimulatePlay_tutor_ta65_includeSpells_only_takes_middle_tactic_keeps_units_dormant_damage2_and_bt1_PTS_ranged_minus2_not_applied_RNG0; not_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DAMAGE 1/2 · ATOM_S517_DMG_GSC59 — Day of Ascension（GSC59 真可见战术，费10，targeted0）
    //    truth：ability[0].trigger0 logic[0] ca10 doDamage damage{min0,max1,type0 Normal,vo80} ta10 enemyUnits1 includeHero1 includeMinions1 includeRemnants1；
    //           multiplier ta50 enemy hand includeMinions1 includeSpells1（数敌方手牌）。
    //    产品路由：自然 PlayCard → 唯一正文帧 trigger0_tactic → 全局原子 Damage → HandScaled：amount = min + max×(敌手牌数×fm=1) = 0 + 1×2 = 2；每存活目标一次 RuleCore.Hurt(actingCard=null,kind=Spell)。
    //    预备：RaiseEnergy(20/20)；清双方随从/手牌；敌方手牌恰 2 张真卡 [BL2(unit),UM6(unit)]；敌方牌库 3 张真卡见证；
    //          敌方场上：督军天然 + BL26 Obliterator(6/8/0/8 无词条)@右0 + BL19 Chaos Terminator(5/6/0/6 Vanguard)@右1 + 残骸 SAU10 Triarch Praetorian(3/4/0/4, V11Inject remnant=true)@右2；
    //          己方旁观 UM6 Primaris Intercessor(2/3/0/3)@左0 + 己方督军；己方手牌 [GSC59]。
    //    期望：playCode0；energy20→10 付10；own hand1→0、GSC59 进弃牌 d0+1；双方单位数不变、不新增不死亡；
    //          amount=2：敌方督军 hp F→F−2（Max/Alive 保持）；BL26 8→6、BL19 6→4、残骸 SAU10 4→2 且仍 IsRemnant/IsAlive/仍在原槽；四者 Attack/RangedAttack/Armor/MaxHealth/TempBuffs 不变；
    //          己方 UM6 与己方督军 V23Snap 逐字不变；敌方手牌仍 2 张同一引用、敌方牌库 3 张同一引用、敌 fatigue 不变；RNGΔ0（HandScaled 确定值不掷骰）；
    //          kernel(1,1,4,0) + Damage(runs=1 steps=1 hits=4 declined=0 drift=0) 仅此原子；旧通道（含退役 frame.tactic_damage_next / 旧 frame.tactic_damage_bulk）与旧 lane Δ0。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517DmgGsc59(BattleDriver drv)
    {
        string fx = "ATOM_S517_DMG_GSC59", sc = "GSC59_NATURAL_PLAY_HANDSCALED_VO80_MIN0_MAX1_ENEMY_HAND2_AMOUNT2_HITS_FOE_WARLORD_2_UNITS_1_REMNANT", route = "natural_hand_drv.SimulatePlay";
        string cardId = S517Gsc59Id;
        var g = new S517Gate(false);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        var def = FindCard(cardId); var dA = FindCard("BL26"); var dB = FindCard("BL19"); var dRem = FindCard("SAU10"); var dAlly = FindCard("UM6"); var dEH1 = FindCard("BL2"); var dEH2 = FindCard("UM6");
        bool defsOk = def != null && dA != null && dB != null && dRem != null && dAlly != null && dEH1 != null && dEH2 != null;
        g.Prep("defsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("defGsc59", def.Id == cardId && def.Cost == 10 && def.CardType == 20 && def.Targeted == 0 && !def.IsUnit && def.IsUnit == false);
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        int sA = BoardSlots.SlotOf(BoardSlots.Right, 0);   // 5
        int sB = BoardSlots.SlotOf(BoardSlots.Right, 1);   // 6
        int sRem = BoardSlots.SlotOf(BoardSlots.Right, 2); // 7
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0); // 3
        var uA = V11InjectEnemyUnit(ctx, foe, sA, dA);
        var uB = V11InjectEnemyUnit(ctx, foe, sB, dB);
        var uRem = V11InjectEnemyUnit(ctx, foe, sRem, dRem, remnant: true);
        var uAlly = V11InjectEnemyUnit(ctx, me, sAlly, dAlly);
        if (uA == null || uB == null || uRem == null || uAlly == null) { g.Prep("witnessUnitsInjected", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("witnessUnitsInjected", ReferenceEquals(os.Board[sA], uA) && ReferenceEquals(os.Board[sB], uB) && ReferenceEquals(os.Board[sRem], uRem) && ReferenceEquals(ps.Board[sAlly], uAlly) && uA.OwnerSeat == foe && uB.OwnerSeat == foe && uRem.OwnerSeat == foe && uAlly.OwnerSeat == me);
        // 敌方手牌恰 2 张真卡（单位，includeMinions=1 计入）；敌方牌库 3 张真卡只作「不被抽/不被数」见证。
        var eh1 = AddToHand(ctx, foe, dEH1); var eh2 = AddToHand(ctx, foe, dEH2);
        os.Deck.Clear();
        var ed1 = ctx.NewInstance(dA); var ed2 = ctx.NewInstance(dAlly); var ed3 = ctx.NewInstance(dEH1);
        os.Deck.Add(ed1); os.Deck.Add(ed2); os.Deck.Add(ed3);
        ps.Deck.Clear();
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, ownDeck0 = ps.Deck.Count, pf0 = ps.Fatigue;
        int fh0 = os.Hand.Count, fd0 = os.Deck.Count, ff0 = os.Fatigue;
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int ownU0 = V15UnitCount(ctx, me), foeU0 = V15UnitCount(ctx, foe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), uAlly0 = V23Snap(uAlly);
        int wFoeHp0 = wFoe.Health, wFoeMhp0 = wFoe.MaxHealth, wFoeArm0 = wFoe.Armor, wMyHp0 = wMy.Health;
        int aAtk0 = uA.Attack, aRng0 = uA.RangedAttack, aArm0 = uA.Armor, aHp0 = uA.Health, aMhp0 = uA.MaxHealth, aTmp0 = S517TmpN(uA);
        int bAtk0 = uB.Attack, bRng0 = uB.RangedAttack, bArm0 = uB.Armor, bHp0 = uB.Health, bMhp0 = uB.MaxHealth, bTmp0 = S517TmpN(uB);
        int rAtk0 = uRem.Attack, rRng0 = uRem.RangedAttack, rArm0 = uRem.Armor, rHp0 = uRem.Health, rMhp0 = uRem.MaxHealth, rTmp0 = S517TmpN(uRem);
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("handReady", h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst));
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("foeHandExactlyTwoRealCards", fh0 == 2 && ReferenceEquals(os.Hand[0], eh1) && ReferenceEquals(os.Hand[1], eh2));
        g.Prep("foeDeckThreeWitnesses", fd0 == 3 && S517RefsEqual(os.Deck, ed1, ed2, ed3));
        g.Prep("ownDeckEmptyNoDrawExpected", ownDeck0 == 0);
        g.Prep("enemyA_BaselineBL26", uA.IsAlive && !uA.IsRemnant && aAtk0 == 6 && aRng0 == 8 && aArm0 == 0 && aHp0 == 8 && aMhp0 == 8 && aTmp0 == 0);
        g.Prep("enemyB_BaselineBL19", uB.IsAlive && !uB.IsRemnant && bAtk0 == 5 && bRng0 == 6 && bArm0 == 0 && bHp0 == 6 && bMhp0 == 6 && bTmp0 == 0);
        g.Prep("enemyRemnant_BaselineSAU10", uRem.IsAlive && uRem.IsRemnant && rAtk0 == 3 && rRng0 == 3 && rArm0 == 0 && rHp0 == 4 && rMhp0 == 4 && rTmp0 == 0);
        g.Prep("ownAlly_BaselineUM6", uAlly.IsAlive && !uAlly.IsRemnant && uAlly.Attack == 2 && uAlly.RangedAttack == 2 && uAlly.Armor == 0 && uAlly.Health == 3 && uAlly.MaxHealth == 3 && S517TmpN(uAlly) == 0);
        g.Prep("warlordsSurviveExpectedAmount", wFoe.Health > 2 && wMy.Health > 0);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " cardType=" + def.CardType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " ownHand=" + h0 + "[" + S517ZoneIds(ps.Hand) + "] energy=" + e0 + "/" + ps.MaxEnergy + " foeHand=" + fh0 + "[" + S517ZoneIds(os.Hand) + "] foeDeck=" + fd0 + " foeWarlord[" + V23Snap(wFoe) + "] myWarlord[" + V23Snap(wMy) + "] prepOk=" + g.PrepOk);
        L(fx + " witnesses: A@slot" + sA + "[" + V23Snap(uA) + "] B@slot" + sB + "[" + V23Snap(uB) + "] remnant@slot" + sRem + "[" + V23Snap(uRem) + "] ownAlly@slot" + sAlly + "[" + V23Snap(uAlly) + "]");
        if (!g.PrepOk || engineHandIdx < 0) { S517Abort(fx, sc, route, cardId, g); yield break; }
        int expAmount = 1 * fh0;   // min0 + max1 × (敌手牌数 × fm=1)
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " slot=-1 via=drv.SimulatePlay expectAmount=" + expAmount + " kernelBefore[" + S517KFlat(k0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var k1 = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, pfAfter = ps.Fatigue;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst) && V18InDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        g.Play("playCodeOk", playCode == RuleCodes.OK);
        g.Play("energyPaid10", e0 == 20 && def.Cost == 10 && costPaid == 10 && eAfter == 10 && ps.MaxEnergy == 20);
        g.Play("castCardLeftToDiscard", !inHand && inDiscard && dAfter == d0 + 1);
        g.Play("expectedAmountIs2", expAmount == 2);
        g.Play("foeWarlordLostExactly2", wFoe.IsAlive && wFoe.Health == wFoeHp0 - expAmount && wFoe.MaxHealth == wFoeMhp0 && wFoe.Armor == wFoeArm0);
        g.Play("enemyA_BL26_lostExactly2", uA.IsAlive && ReferenceEquals(os.Board[sA], uA) && !uA.IsRemnant && uA.Health == aHp0 - expAmount && uA.MaxHealth == aMhp0 && uA.Attack == aAtk0 && uA.RangedAttack == aRng0 && uA.Armor == aArm0 && S517TmpN(uA) == aTmp0);
        g.Play("enemyB_BL19_lostExactly2", uB.IsAlive && ReferenceEquals(os.Board[sB], uB) && !uB.IsRemnant && uB.Health == bHp0 - expAmount && uB.MaxHealth == bMhp0 && uB.Attack == bAtk0 && uB.RangedAttack == bRng0 && uB.Armor == bArm0 && S517TmpN(uB) == bTmp0);
        g.Play("enemyRemnant_SAU10_lostExactly2_stillRemnantAliveOnBoard", uRem.IsAlive && uRem.IsRemnant && ReferenceEquals(os.Board[sRem], uRem) && uRem.Health == rHp0 - expAmount && uRem.MaxHealth == rMhp0 && uRem.Attack == rAtk0 && uRem.RangedAttack == rRng0 && uRem.Armor == rArm0 && S517TmpN(uRem) == rTmp0);
        g.Play("ownAllyFullyUntouched", String.Equals(V23Snap(uAlly), uAlly0, StringComparison.Ordinal) && ReferenceEquals(ps.Board[sAlly], uAlly));
        g.Play("ownWarlordFullyUntouched", String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && wMy.Health == wMyHp0);
        g.Play("foeHandStillExactlyTwoRefs", os.Hand.Count == fh0 && S517RefsEqual(os.Hand, eh1, eh2));
        g.Play("foeDeckStillThreeRefs", os.Deck.Count == fd0 && S517RefsEqual(os.Deck, ed1, ed2, ed3));
        g.Play("foeFatigueSame", os.Fatigue == ff0);
        g.Play("ownFatigueAndDeckSame", pfAfter == pf0 && ps.Deck.Count == ownDeck0);
        g.Play("unitCountsUnchanged", ownU0 == V15UnitCount(ctx, me) && foeU0 == V15UnitCount(ctx, foe) && FindOnBoard(ctx, me, cardId) == null);
        g.Play("rngSame", ctx.RandomNumbersIndex == rng0);
        g.Play("kernelDelta", V23AtomDeltaOk(c0.V23, c1.V23, 1, 1, 4, 0, 0, 0, 0, 0));
        g.Play("atomDamageExact4Hits", S517AtomExact(k0, k1, "Damage", 1, 1, 4, 0));
        g.Play("atomsOnlyDamage", S517AtomsOnly(k0, k1, "Damage"));
        g.Play("kernelTopExact", S517KernelExact(k0, k1, 1, 1, 4, 0));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        L(fx + " stageLog:" + EventsSince(ctx, ev0));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " directSimulatePlay=1 simSlot=-1 card=" + cardId + " cardName=" + def.Name + " cost=" + def.Cost
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + ps.MaxEnergy + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard
            + " foeHandCountBefore=" + fh0 + " foeHandCountAfter=" + os.Hand.Count + " expectedAmount=" + expAmount + " formula=0+1*enemyHand*fm1"
            + " foeWarlordHp=" + wFoeHp0 + "->" + wFoe.Health + " foeWarlordMaxHp=" + wFoeMhp0 + "->" + wFoe.MaxHealth + " foeWarlordAlive=" + wFoe.IsAlive
            + " enemyA_BL26slot=" + sA + " hp=" + aHp0 + "/" + aMhp0 + "->" + uA.Health + "/" + uA.MaxHealth + " atk=" + aAtk0 + "->" + uA.Attack + " rng=" + aRng0 + "->" + uA.RangedAttack + " arm=" + aArm0 + "->" + uA.Armor + " temp=" + aTmp0 + "->" + S517TmpN(uA) + " alive=" + uA.IsAlive
            + " enemyB_BL19slot=" + sB + " hp=" + bHp0 + "/" + bMhp0 + "->" + uB.Health + "/" + uB.MaxHealth + " atk=" + bAtk0 + "->" + uB.Attack + " rng=" + bRng0 + "->" + uB.RangedAttack + " arm=" + bArm0 + "->" + uB.Armor + " temp=" + bTmp0 + "->" + S517TmpN(uB) + " alive=" + uB.IsAlive
            + " enemyRemnant_SAU10slot=" + sRem + " hp=" + rHp0 + "/" + rMhp0 + "->" + uRem.Health + "/" + uRem.MaxHealth + " atk=" + rAtk0 + "->" + uRem.Attack + " rng=" + rRng0 + "->" + uRem.RangedAttack + " arm=" + rArm0 + "->" + uRem.Armor + " temp=" + rTmp0 + "->" + S517TmpN(uRem) + " alive=" + uRem.IsAlive + " isRemnant=" + uRem.IsRemnant
            + " ownAlly_UM6slot=" + sAlly + " hp=" + uAlly.Health + "/" + uAlly.MaxHealth + " atk=" + uAlly.Attack + " rng=" + uAlly.RangedAttack + " arm=" + uAlly.Armor + " temp=" + S517TmpN(uAlly) + " untouchedSnap=" + String.Equals(V23Snap(uAlly), uAlly0, StringComparison.Ordinal)
            + " myWarlordHp=" + wMyHp0 + "->" + wMy.Health + " myWarlordUntouchedSnap=" + String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal)
            + " foeDeckCountBefore=" + fd0 + " foeDeckCountAfter=" + os.Deck.Count + " foeFatigueBefore=" + ff0 + " foeFatigueAfter=" + os.Fatigue + " ownFatigueBefore=" + pf0 + " ownFatigueAfter=" + pfAfter
            + " ownUnitsBefore=" + ownU0 + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeU0 + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " rngBefore=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(k1) + "] atomsDelta=" + S517AtomsDelta(k0, k1)
            + " " + S517GateTail(g) + " NOTE=S517_DMG_GSC59_natural_hand_real_SimulatePlay_Damage_HandScaled_vo80_min0_max1_enemyHand2_amount2_hits4_foeWarlord_2units_1remnant_friendlyUntouched_RNG0_no_roll; not_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  DAMAGE+STUN 2/2 · ATOM_S517_DMG_GOF30 — Attack Squig（GOF30 真可见战术，费1，targeted1）
    //    truth：ability[0].trigger0 两行：
    //      logic[0] ca10 fm1 doDamage damage{min1,max1,type0 Normal,vo0} ta30 chosen ＋ 同行休眠 buff{bt1 armour+1 health+3 healthValueOptions17}（只记录不施加）；
    //      logic[1] ca130 fm1 stun ta30 chosen ＋ 休眠 damage{1 Normal} 与序列化残块 buff{bt3 trait100 stun untilPlayerTurnStart healthValueOptions17}（只登记，不施加第二份）。
    //    产品路由：唯一正文帧 trigger0_tactic → 全局原子 [step0 Damage(Fixed1) → step1 Stun(仅 CtlStunOne)]，同一 cast token。
    //    预备：RaiseEnergy(20/20)；清随从/手牌；敌方选定目标 BL26 Obliterator(6/8/0/8 无词条)@敌右1=slot6；敌方旁观 BL19 Chaos Terminator(5/6/0/6)@敌右0=slot5；
    //          己方旁观 UM6 Primaris Intercessor(2/3/0/3)@己左0=slot3；双方督军天然在场；己方手牌 [GOF30]。
    //    入口：drv.SimulatePlay(engineHandIdx, sTarget=6)（真点定敌方单位；同 S516_B SAU56 的 enemy chosen slot 入口）。
    //    期望：playCode0；energy20→19 付1；hand1→0、GOF30 进弃牌 d0+1、不落场/不新增单位；
    //          目标存活 hp8→7（−1 Normal）；MaxHealth 仍 8（休眠 health+3 不生效）、Armor 仍 0（休眠 armour+1 不生效）、Attack6/Ranged8 不变、TempBuffs 仍 0；
    //          Has("stun")=true 且 KwValue("stun") 0→1（trait100 单层，休眠 stun buff 不另施加第二份/TempBuff）；
    //          敌方旁观 BL19、己方 UM6、双方督军 V23Snap 逐字不变；RNGΔ0；
    //          kernel runs1 steps2 hits2 declined0 drift0 castSeq+1；逐原子 [Damage(runs=1 steps=1 hits=1 declined=0 drift=0); Stun(runs=1 steps=1 hits=1 declined=0 drift=0)] 且顺序 Damage 先于 Stun；
    //          旧分族通道（含旧 frame.tactic_damage_next）与旧 lane Δ0。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517DmgGof30(BattleDriver drv)
    {
        string fx = "ATOM_S517_DMG_GOF30", sc = "GOF30_NATURAL_PLAY_TARGETED_TWO_ROWS_DAMAGE1_THEN_STUN1_DORMANT_ARMOUR1_HEALTH3_NOT_APPLIED", route = "natural_hand_drv.SimulatePlay";
        string cardId = S517Gof30Id;
        var g = new S517Gate(false);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        var def = FindCard(cardId); var dTarget = FindCard("BL26"); var dBystander = FindCard("BL19"); var dAlly = FindCard("UM6");
        bool defsOk = def != null && dTarget != null && dBystander != null && dAlly != null;
        g.Prep("defsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("defGof30", def.Id == cardId && def.Cost == 1 && def.CardType == 20 && def.Targeted == 1 && !def.IsUnit);
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        int sTarget = BoardSlots.SlotOf(BoardSlots.Right, 1);  // 6
        int sBy = BoardSlots.SlotOf(BoardSlots.Right, 0);      // 5
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);     // 3
        var target = V11InjectEnemyUnit(ctx, foe, sTarget, dTarget);
        var bystander = V11InjectEnemyUnit(ctx, foe, sBy, dBystander);
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, dAlly);
        if (target == null || bystander == null || ally == null) { g.Prep("witnessUnitsInjected", false); S517Abort(fx, sc, route, cardId, g); yield break; }
        g.Prep("witnessUnitsInjected", ReferenceEquals(os.Board[sTarget], target) && ReferenceEquals(os.Board[sBy], bystander) && ReferenceEquals(ps.Board[sAlly], ally) && target.OwnerSeat == foe && bystander.OwnerSeat == foe && ally.OwnerSeat == me);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count, deck0 = ps.Deck.Count, pf0 = ps.Fatigue;
        int foeDeck0 = os.Deck.Count; // 会话517主对话夹具订正：自然起手双方牌库不一定为空，记录战前真实值后比「不变」，不再假设 os.Deck==0
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int ownU0 = V15UnitCount(ctx, me), foeU0 = V15UnitCount(ctx, foe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), by0 = V23Snap(bystander), ally0 = V23Snap(ally);
        int wMyHp0 = wMy.Health, wFoeHp0 = wFoe.Health;
        int tAtk0 = target.Attack, tRng0 = target.RangedAttack, tArm0 = target.Armor, tHp0 = target.Health, tMhp0 = target.MaxHealth, tTmp0 = S517TmpN(target), tTr0 = S517TrN(target);
        int tStunKw0 = target.KwValue(KeywordTable.Stun); bool tHasStun0 = target.Has(KeywordTable.Stun);
        int byHp0 = bystander.Health, byAtk0 = bystander.Attack, byRng0 = bystander.RangedAttack, byArm0 = bystander.Armor, byTmp0 = S517TmpN(bystander);
        int alHp0 = ally.Health, alAtk0 = ally.Attack, alRng0 = ally.RangedAttack, alArm0 = ally.Armor, alTmp0 = S517TmpN(ally);
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("handReady", h0 == 1 && engineHandIdx == 0 && Gof72UiInHand(ctx, me, inst));
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("target_BaselineBL26_NoStun_NoTemps", target.IsAlive && !target.IsRemnant && tAtk0 == 6 && tRng0 == 8 && tArm0 == 0 && tHp0 == 8 && tMhp0 == 8 && tTmp0 == 0 && tStunKw0 == 0 && !tHasStun0);
        g.Prep("bystander_BaselineBL19", bystander.IsAlive && !bystander.IsRemnant && byAtk0 == 5 && byRng0 == 6 && byArm0 == 0 && byHp0 == 6 && byTmp0 == 0);
        g.Prep("ally_BaselineUM6", ally.IsAlive && !ally.IsRemnant && alAtk0 == 2 && alRng0 == 2 && alArm0 == 0 && alHp0 == 3 && alTmp0 == 0);
        g.Prep("foeHandEmptyForNoExtraEffects", os.Hand.Count == 0);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " cardType=" + def.CardType + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " setup: clearedMinions=" + cleared + " ownHand=" + h0 + "[" + S517ZoneIds(ps.Hand) + "] energy=" + e0 + "/" + ps.MaxEnergy + " target@slot" + sTarget + "[" + V23Snap(target) + "] temps[" + S517Temps(target) + "] bystander@slot" + sBy + "[" + V23Snap(bystander) + "] ally@slot" + sAlly + "[" + V23Snap(ally) + "] myWarlord[" + V23Snap(wMy) + "] foeWarlord[" + V23Snap(wFoe) + "] prepOk=" + g.PrepOk);
        if (!g.PrepOk || engineHandIdx < 0) { S517Abort(fx, sc, route, cardId, g); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " targetSlot=" + sTarget + " via=drv.SimulatePlay kernelBefore[" + S517KFlat(k0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sTarget);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var k1 = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, pfAfter = ps.Fatigue;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst) && V18InDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        int tStunKw1 = target.KwValue(KeywordTable.Stun); bool tHasStun1 = target.Has(KeywordTable.Stun); int tTmp1 = S517TmpN(target), tTr1 = S517TrN(target);
        int iDmg = S517AtomIdx(k1, "Damage"), iStun = S517AtomIdx(k1, "Stun");
        g.Play("playCodeOk", playCode == RuleCodes.OK);
        g.Play("energyPaid1", e0 == 20 && def.Cost == 1 && costPaid == 1 && eAfter == 19 && ps.MaxEnergy == 20);
        g.Play("castCardLeftToDiscard", !inHand && inDiscard && dAfter == d0 + 1 && hAfter == 0);
        g.Play("targetAliveOnBoardSameSlot", target.IsAlive && !target.IsRemnant && ReferenceEquals(os.Board[sTarget], target));
        g.Play("targetHpLostExactly1", target.Health == tHp0 - 1 && tHp0 == 8 && target.Health == 7);
        g.Play("targetOtherStatsUnchanged", target.Attack == tAtk0 && target.RangedAttack == tRng0 && target.Armor == tArm0 && target.MaxHealth == tMhp0);
        g.Play("targetDormantHealth3AndArmour1NotApplied", target.MaxHealth == tMhp0 && target.Armor == tArm0 && S517TmpN(target) == tTmp0 && S517TmpN(target) == 0);
        g.Play("targetStunnedKw0To1", !tHasStun0 && tStunKw0 == 0 && tHasStun1 && tStunKw1 == 1);
        g.Play("bystanderEnemyFullyUntouched", bystander.IsAlive && String.Equals(V23Snap(bystander), by0, StringComparison.Ordinal) && ReferenceEquals(os.Board[sBy], bystander) && bystander.Health == byHp0);
        g.Play("friendlyUnitFullyUntouched", ally.IsAlive && String.Equals(V23Snap(ally), ally0, StringComparison.Ordinal) && ReferenceEquals(ps.Board[sAlly], ally) && ally.Health == alHp0);
        g.Play("bothWarlordsUntouched", String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal) && wMy.Health == wMyHp0 && wFoe.Health == wFoeHp0);
        g.Play("foeHandStillEmpty", os.Hand.Count == 0);
        g.Play("ownFatigueAndDeckSame", pfAfter == pf0 && ps.Deck.Count == deck0 && os.Deck.Count == foeDeck0);
        g.Play("unitCountsUnchangedAndTacticNotOnBoard", ownU0 == V15UnitCount(ctx, me) && foeU0 == V15UnitCount(ctx, foe) && FindOnBoard(ctx, me, cardId) == null);
        g.Play("rngSame", ctx.RandomNumbersIndex == rng0);
        g.Play("kernelDeltaRuns1Steps2Hits2", V23AtomDeltaOk(c0.V23, c1.V23, 1, 2, 2, 0, 0, 0, 0, 0));
        g.Play("atomDamageExact", S517AtomExact(k0, k1, "Damage", 1, 1, 1, 0));
        g.Play("atomStunExact", S517AtomExact(k0, k1, "Stun", 1, 1, 1, 0));
        g.Play("atomsOnlyDamageAndStun", S517AtomsOnly(k0, k1, "Damage", "Stun"));
        g.Play("atomOrderDamageBeforeStun", iDmg >= 0 && iStun >= 0 && iDmg < iStun);
        g.Play("kernelTopExact", S517KernelExact(k0, k1, 1, 2, 2, 0));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        L(fx + " stageLog:" + EventsSince(ctx, ev0));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " directSimulatePlay=1 simSlot=" + sTarget + " card=" + cardId + " cardName=" + def.Name + " cost=" + def.Cost + " targeted=" + def.Targeted
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + ps.MaxEnergy + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null)
            + " targetCard=BL26 targetSlot=" + sTarget + " targetAtk=" + tAtk0 + "->" + target.Attack + " targetRng=" + tRng0 + "->" + target.RangedAttack + " targetArmor=" + tArm0 + "->" + target.Armor + " targetHp=" + tHp0 + "/" + tMhp0 + "->" + target.Health + "/" + target.MaxHealth + " targetAlive=" + target.IsAlive + " targetRemnant=" + target.IsRemnant
            + " targetTempBuffs=" + tTmp0 + "->" + tTmp1 + " targetTraitRecs=" + tTr0 + "->" + tTr1 + " targetStunKw=" + tStunKw0 + "->" + tStunKw1 + " targetHasStunBefore=" + tHasStun0 + " targetHasStunAfter=" + tHasStun1
            + " bystanderCard=BL19 slot=" + sBy + " atk=" + byAtk0 + "->" + bystander.Attack + " rng=" + byRng0 + "->" + bystander.RangedAttack + " arm=" + byArm0 + "->" + bystander.Armor + " hp=" + byHp0 + "->" + bystander.Health + "/" + bystander.MaxHealth + " tmp=" + byTmp0 + "->" + S517TmpN(bystander) + " untouchedSnap=" + String.Equals(V23Snap(bystander), by0, StringComparison.Ordinal)
            + " allyCard=UM6 slot=" + sAlly + " atk=" + alAtk0 + "->" + ally.Attack + " rng=" + alRng0 + "->" + ally.RangedAttack + " arm=" + alArm0 + "->" + ally.Armor + " hp=" + alHp0 + "->" + ally.Health + "/" + ally.MaxHealth + " tmp=" + alTmp0 + "->" + S517TmpN(ally) + " untouchedSnap=" + String.Equals(V23Snap(ally), ally0, StringComparison.Ordinal)
            + " myWarlordHp=" + wMyHp0 + "->" + wMy.Health + " foeWarlordHp=" + wFoeHp0 + "->" + wFoe.Health + " myWarlordUntouchedSnap=" + String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) + " foeWarlordUntouchedSnap=" + String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal)
            + " ownFatigueBefore=" + pf0 + " ownFatigueAfter=" + pfAfter + " ownUnitsBefore=" + ownU0 + " ownUnitsAfter=" + V15UnitCount(ctx, me) + " foeUnitsBefore=" + foeU0 + " foeUnitsAfter=" + V15UnitCount(ctx, foe)
            + " rngBefore=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(k1) + "] atomsDelta=" + S517AtomsDelta(k0, k1)
            + " " + S517GateTail(g) + " NOTE=S517_DMG_GOF30_natural_hand_real_SimulatePlay_targetEnemySlot6_Damage_Fixed1_then_Stun_CtlStunOne_HP8to7_stunKw0to1_Temp0_maxHp8_armour0_dormant_buffs_not_applied_bystandersUntouched_RNG0; not_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  CARD EFFECT-SELF live（生产入口）3 景：ATOM_S517_SELF_BT1_HEALTH3 / ATOM_S517_SELF_BT3_STEALTH / ATOM_S517_SELF_BT3_VANGUARD
    //    P-SELF 报告 §4.1：可玩池 1142 张无 trigger0 ca40 普通战术；15 张 live truth 全是 choice_option_cards SO（Type=choiceoption，不在池，自然打出走 TryRunChoiceOptionRows 不经本原子）。
    //    路线：CardDatabase.LoadChoiceOptionCards()（公开，生产懒加载同一入口，灌 abilityBuffs 旁表）→ TacticCard(id=truth id, Type=tactic, CardType=20)
    //          → RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, me, card, carrier, out fired)（同一生产帧/注册表/投影/守卫/调度/原语/台账；不扣费/不离手/不进弃牌）。
    //    盘面（真卡，直接摆盘）：carrier=BL26 Obliterator(6/8/0/8, 无词条/tmp0/tr0)@己左0=slot3；mate=UM6 Primaris Intercessor(2/3/0/3)@己左1=slot4；
    //          foeUnit=BL19 Chaos Terminator(5/6/0/6)@敌右0=slot5；双方督军天然在场；手牌清空；RaiseEnergy(20/20)。
    //    · BT1_HEALTH3（truth id 2882d40f…，Ancient Reliquary）：bt1 health+3 永久。期望 fired1；carrier 8/8→11/11（Health+3 且 MaxHealth+3 满血）；Attack6/Ranged8/Armor0 不变；TempBuffs 仍 0（永久不建 TimedBuff）；TraitEffects 不变；mate/foe/督军不动；RNGΔ0；kernel(1,1,1,0) + CardEffect(1,1,1,0) 仅此原子；旧 channel/lane Δ0。
    //    · BT3_STEALTH（truth id 59a4d20e…，Infinite Biomorphologies）：bt3 stealth(70) tv0 永久 + effectName TL50 + 休眠 armour+1。
    //        期望 fired1；carrier stealth KwValue 0→1 且 Has("stealth")；TraitEffects 计数增长（>0）；Armor 仍 0（休眠 armour+1 只记录不施加）；Attack6/Ranged8/Health8/Max8 不变；TempBuffs 仍 0；vanguard 仍 0； bystanders 不动；RNGΔ0；kernel 同上。
    //    · BT3_VANGUARD（truth id c69c3f3a…，Hyper-adaptation）：bt3 vanguard(980) tv0 永久 + effectName TL49（纯存在词）。
    //        期望 fired1；carrier vanguard KwValue 0→1 且 Has("vanguard")；TraitEffects 增长；四属性 6/8/0/8/8 全不变；TempBuffs 仍 0；stealth 仍 0；bystanders 不动；RNGΔ0；kernel 同上。
    //    ⚠ 本组为公开 ForTest 生产入口定向证据，不冒充自然手牌/UI 两段式；若 Player 未随包 Resources/choice_option_cards.json，LoadChoiceOptionCards 返回空表 → prepOk=False 如实失败。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517SelfHealth3(BattleDriver drv) { return S517RunSelfLive(drv, "ATOM_S517_SELF_BT1_HEALTH3", "LIVE_BT1_HEALTH3_PERMANENT_ANCIENT_RELIQUARY", S517SelfHealth3Id, "health3"); }
    static IEnumerator RunS517SelfStealth(BattleDriver drv) { return S517RunSelfLive(drv, "ATOM_S517_SELF_BT3_STEALTH", "LIVE_BT3_STEALTH70_PERMANENT_DORMANT_ARMOUR1_NOT_APPLIED", S517SelfStealthId, "stealth"); }
    static IEnumerator RunS517SelfVanguard(BattleDriver drv) { return S517RunSelfLive(drv, "ATOM_S517_SELF_BT3_VANGUARD", "LIVE_BT3_VANGUARD980_PERMANENT_EXISTENCE_TRAIT", S517SelfVanguardId, "vanguard"); }

    static IEnumerator S517RunSelfLive(BattleDriver drv, string fx, string sc, string truthId, string kind)
    {
        string route = "production_entry_StructuredAtomTryExecuteTacticForTest";
        var g = new S517Gate(false);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, truthId, g); yield break; }
        var carrierDef = FindCard("BL26"); var mateDef = FindCard("UM6"); var foeDef = FindCard("BL19");
        bool defsOk = carrierDef != null && mateDef != null && foeDef != null;
        g.Prep("carrierAndBystanderDefsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, truthId, g); yield break; }
        // 公开生产懒加载入口：把 choice_option_cards.json 的 abilityBuffs 旁表灌好（旧 B577 同法）。
        var optDefs = CardDatabase.LoadChoiceOptionCards();
        int optCount = optDefs != null ? optDefs.Count : -1;
        var tc = CardAbilitiesTruth.Find(truthId);
        var sideRowsList = CardDatabase.AbilityBuffsOf(truthId);
        int sideRows = sideRowsList != null ? sideRowsList.Count : -1;
        bool tcOk = tc != null && tc.abilities != null && tc.abilities.Length == 1 && tc.abilities[0] != null && tc.abilities[0].trigger == 0 && tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 1;
        var lg = tcOk ? tc.abilities[0].logic[0] : null; var b = lg != null ? lg.buff : null;
        bool shapeOk = tcOk && lg.chosenAbility == 40 && lg.targetCriteria != null && lg.targetCriteria.targetsAffected == 20 && b != null && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0 && b.doNotStack == 0 && b.permanentBuff == 0 && b.extrinsic == 0 && b.costChange == 0 && b.randomValueChange == 0;
        if (kind == "health3") shapeOk = shapeOk && b.buffType == 1 && b.healthChange == 3 && b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && string.IsNullOrEmpty(b.effectName);
        else if (kind == "stealth") shapeOk = shapeOk && b.buffType == 3 && b.trait == 70 && b.traitValue == 0 && b.armourChange == 1 && b.healthChange == 0 && b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.effectName == "TL50";
        else if (kind == "vanguard") shapeOk = shapeOk && b.buffType == 3 && b.trait == 980 && b.traitValue == 0 && b.healthChange == 0 && b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.effectName == "TL49";
        else shapeOk = false;
        g.Prep("truthPresentAndShapeMatch", shapeOk);
        g.Prep("optionSideTableLoadedForAbilityBuffs", optCount > 0 && sideRows > 0);
        if (!shapeOk || optCount <= 0 || sideRows <= 0) { S517Abort(fx, sc, route, truthId, g); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, truthId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        int sCar = BoardSlots.SlotOf(BoardSlots.Left, 0);   // 3
        int sMate = BoardSlots.SlotOf(BoardSlots.Left, 1);  // 4
        int sFoe = BoardSlots.SlotOf(BoardSlots.Right, 0);  // 5
        var carrier = V11InjectEnemyUnit(ctx, me, sCar, carrierDef);
        var mate = V11InjectEnemyUnit(ctx, me, sMate, mateDef);
        var foeUnit = V11InjectEnemyUnit(ctx, foe, sFoe, foeDef);
        if (carrier == null || mate == null || foeUnit == null) { g.Prep("witnessUnitsInjected", false); S517Abort(fx, sc, route, truthId, g); yield break; }
        g.Prep("witnessUnitsInjected", ReferenceEquals(ps.Board[sCar], carrier) && ReferenceEquals(ps.Board[sMate], mate) && ReferenceEquals(os.Board[sFoe], foeUnit) && carrier.OwnerSeat == me && mate.OwnerSeat == me && foeUnit.OwnerSeat == foe);
        int e0 = ps.Energy, h0 = ps.Hand.Count, rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), mate0 = V23Snap(mate), foeUnit0 = V23Snap(foeUnit), carrier0 = V23Snap(carrier);
        int cAtk0 = carrier.Attack, cRng0 = carrier.RangedAttack, cArm0 = carrier.Armor, cHp0 = carrier.Health, cMhp0 = carrier.MaxHealth, cTmp0 = S517TmpN(carrier), cTr0 = S517TrN(carrier);
        int cStealth0 = carrier.KwValue("stealth"), cVang0 = carrier.KwValue("vanguard");
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("ownHandCleared", h0 == 0);
        g.Prep("carrierBaselineBL26", carrier.IsAlive && !carrier.IsRemnant && cAtk0 == 6 && cRng0 == 8 && cArm0 == 0 && cHp0 == 8 && cMhp0 == 8 && cTmp0 == 0 && cTr0 == 0 && cStealth0 == 0 && cVang0 == 0 && !carrier.Has("stealth") && !carrier.Has("vanguard"));
        g.Prep("mateBaselineUM6", mate.IsAlive && !mate.IsRemnant && mate.Attack == 2 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 3 && mate.MaxHealth == 3 && S517TmpN(mate) == 0);
        g.Prep("foeUnitBaselineBL19", foeUnit.IsAlive && !foeUnit.IsRemnant && foeUnit.Attack == 5 && foeUnit.RangedAttack == 6 && foeUnit.Armor == 0 && foeUnit.Health == 6 && foeUnit.MaxHealth == 6 && S517TmpN(foeUnit) == 0);
        L(fx + " truth: id=" + truthId + " name=" + (tc.name ?? "?") + " optDefsCount=" + optCount + " sideRows=" + sideRows + " kind=" + kind + " buffType=" + b.buffType + " melee=" + b.meleeAttackChange + " range=" + b.rangeAttackChange + " armour=" + b.armourChange + " health=" + b.healthChange + " trait=" + b.trait + " traitValue=" + b.traitValue + " effectName=" + (b.effectName ?? "null"));
        L(fx + " setup: clearedMinions=" + cleared + " carrier@slot" + sCar + "[" + carrier0 + "] temps[" + S517Temps(carrier) + "] mate@slot" + sMate + "[" + mate0 + "] foeUnit@slot" + sFoe + "[" + foeUnit0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] energy=" + e0 + "/" + ps.MaxEnergy + " hand=" + h0 + " prepOk=" + g.PrepOk);
        if (!g.PrepOk) { S517Abort(fx, sc, route, truthId, g); yield break; }
        var card = S517TacticCard(truthId, tc.name);
        string decDiag = RuleCore.AtomCardEffectDecodeGenericForTest(card, tc);
        L(fx + " play: truthId=" + truthId + " chosen=carrier@slot" + sCar + " via=RuleCore.StructuredAtomTryExecuteTacticForTest cardType=" + card.CardType + " cardTypeName=" + card.Type + " decodeGenericReadOnly=[" + decDiag + "] kernelBefore[" + S517KFlat(k0) + "]");
        int fired = -1;
        bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, me, card, carrier, out fired);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var k1 = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count;
        int cAtk1 = carrier.Attack, cRng1 = carrier.RangedAttack, cArm1 = carrier.Armor, cHp1 = carrier.Health, cMhp1 = carrier.MaxHealth, cTmp1 = S517TmpN(carrier), cTr1 = S517TrN(carrier);
        int cStealth1 = carrier.KwValue("stealth"), cVang1 = carrier.KwValue("vanguard"); bool cHasStealth1 = carrier.Has("stealth"), cHasVang1 = carrier.Has("vanguard");
        string carrier1 = V23Snap(carrier);
        g.Play("entryOkFired1", ok && fired == 1);
        g.Play("energyUnchangedDirectEntry", eAfter == e0 && ps.MaxEnergy == 20 && hAfter == h0);
        g.Play("rngSame", ctx.RandomNumbersIndex == rng0);
        g.Play("carrierAliveOnBoardSameInstance", carrier.IsAlive && !carrier.IsRemnant && ReferenceEquals(ps.Board[sCar], carrier));
        g.Play("kernelDeltaRuns1Steps1Hits1", V23AtomDeltaOk(c0.V23, c1.V23, 1, 1, 1, 0, 0, 0, 0, 0));
        g.Play("atomCardEffectExact", S517AtomExact(k0, k1, "CardEffect", 1, 1, 1, 0));
        g.Play("atomsOnlyCardEffect", S517AtomsOnly(k0, k1, "CardEffect"));
        g.Play("kernelTopExact", S517KernelExact(k0, k1, 1, 1, 1, 0));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        g.Play("mateFullyUntouched", String.Equals(V23Snap(mate), mate0, StringComparison.Ordinal) && ReferenceEquals(ps.Board[sMate], mate));
        g.Play("foeUnitFullyUntouched", String.Equals(V23Snap(foeUnit), foeUnit0, StringComparison.Ordinal) && ReferenceEquals(os.Board[sFoe], foeUnit));
        g.Play("bothWarlordsUntouched", String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal));
        if (kind == "health3")
        {
            g.Play("carrierHpAndMaxHealthPlus3ToFull", cHp1 == cHp0 + 3 && cMhp1 == cMhp0 + 3 && cHp0 == cMhp0 && cHp1 == cMhp1 && cHp1 == 11 && cMhp1 == 11);
            g.Play("carrierAtkRngArmourUnchanged", cAtk1 == cAtk0 && cRng1 == cRng0 && cArm1 == cArm0 && cAtk1 == 6 && cRng1 == 8 && cArm1 == 0);
            g.Play("permanentNoTempBuff", cTmp1 == cTmp0 && cTmp1 == 0);
            g.Play("traitRecsUnchanged", cTr1 == cTr0);
            g.Play("noTraitsGranted", cStealth1 == cStealth0 && cVang1 == cVang0 && !cHasStealth1 && !cHasVang1);
        }
        else if (kind == "stealth")
        {
            g.Play("stealthKw0To1AndHas", cStealth0 == 0 && cStealth1 == 1 && cHasStealth1);
            g.Play("traitEffectsGrew", cTr1 > cTr0 && cTr1 > 0);
            g.Play("fourStatsUnchangedDormantArmour1NotApplied", cAtk1 == cAtk0 && cRng1 == cRng0 && cArm1 == cArm0 && cArm1 == 0 && cHp1 == cHp0 && cMhp1 == cMhp0 && cAtk1 == 6 && cRng1 == 8 && cHp1 == 8 && cMhp1 == 8);
            g.Play("permanentNoTempBuff", cTmp1 == cTmp0 && cTmp1 == 0);
            g.Play("vanguardUnaffected", cVang1 == cVang0 && !cHasVang1);
        }
        else
        {
            g.Play("vanguardKw0To1AndHas", cVang0 == 0 && cVang1 == 1 && cHasVang1);
            g.Play("traitEffectsGrew", cTr1 > cTr0 && cTr1 > 0);
            g.Play("fourStatsUnchanged", cAtk1 == cAtk0 && cRng1 == cRng0 && cArm1 == cArm0 && cHp1 == cHp0 && cMhp1 == cMhp0 && cAtk1 == 6 && cRng1 == 8 && cArm1 == 0 && cHp1 == 8 && cMhp1 == 8);
            g.Play("permanentNoTempBuff", cTmp1 == cTmp0 && cTmp1 == 0);
            g.Play("stealthUnaffected", cStealth1 == cStealth0 && !cHasStealth1);
        }
        L(fx + " afterCast: carrier[" + carrier1 + "] temps[" + S517Temps(carrier) + "] mate[" + V23Snap(mate) + "] foeUnit[" + V23Snap(foeUnit) + "] decodeDiag=[" + decDiag + "]");
        L(fx + " stageLog:" + EventsSince(ctx, ev0));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " entry=RuleCore.StructuredAtomTryExecuteTacticForTest directProductionEntry=1 naturalHand=0 synthDto=0 kind=" + kind + " truthId=" + truthId + " cardName=" + tc.name + " optDefsCount=" + optCount + " sideRows=" + sideRows + " decodeGeneric=[" + (decDiag ?? "").Replace(" ", "_") + "]"
            + " entryOk=" + ok + " fired=" + fired + " energyBefore=" + e0 + " energyAfter=" + eAfter + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " rngBefore=" + rng0 + " rngAfter=" + ctx.RandomNumbersIndex
            + " carrierCard=BL26 carrierSlot=" + sCar + " carrierAtk=" + cAtk0 + "->" + cAtk1 + " carrierRng=" + cRng0 + "->" + cRng1 + " carrierArmor=" + cArm0 + "->" + cArm1 + " carrierHp=" + cHp0 + "/" + cMhp0 + "->" + cHp1 + "/" + cMhp1 + " carrierAlive=" + carrier.IsAlive + " carrierRemnant=" + carrier.IsRemnant
            + " carrierTemps=" + cTmp0 + "->" + cTmp1 + " carrierTraitRecs=" + cTr0 + "->" + cTr1 + " stealthKw=" + cStealth0 + "->" + cStealth1 + " hasStealthAfter=" + cHasStealth1 + " vanguardKw=" + cVang0 + "->" + cVang1 + " hasVanguardAfter=" + cHasVang1
            + " mateCard=UM6 slot=" + sMate + " untouched=" + String.Equals(V23Snap(mate), mate0, StringComparison.Ordinal) + " foeUnitCard=BL19 slot=" + sFoe + " atk=" + foeUnit.Attack + " rng=" + foeUnit.RangedAttack + " arm=" + foeUnit.Armor + " hp=" + foeUnit.Health + "/" + foeUnit.MaxHealth + " untouched=" + String.Equals(V23Snap(foeUnit), foeUnit0, StringComparison.Ordinal)
            + " myWarlordHp=" + wMy.Health + "/" + wMy.MaxHealth + " foeWarlordHp=" + wFoe.Health + "/" + wFoe.MaxHealth + " warlordsUntouched=" + (String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal))
            + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(k1) + "] atomsDelta=" + S517AtomsDelta(k0, k1) + " " + S517GateTail(g)
            + " NOTE=S517_CARDEFFECT_SELF_LIVE_" + kind + "_production_entry_real_truth_option_SO_tactic_CardDef_chosen_real_BL26_no_natural_hand_no_cost_no_discard_no_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  CARD EFFECT-SELF 合成限时 2 景（公开 L1 门面 AtomCardEffectTryExecuteUnifiedForTest；P-SELF 计划指定的合成路线）：
    //    ATOM_S517_SELF_BT1_EOT_MELEE2（合成 id S517_SYN_EOT_MELEE2）：bt1 addStats meleeAttackChange+2 untilEndOfTurn=1（无 effectName、无休眠兄弟）。
    //      cast（afterPlay）：fired1；carrier BL26 Attack 6→8（+2）、Ranged8/Armor0/Health8/8/8 不变；TempBuffs 0→1 条 N:attack=2 Owner=TargetOwner=me UntilMyNextTurn=false Permanent=false Extrinsic=false 无 TraitRec，
    //        Src 含 B03W2|S517_SYN_EOT_MELEE2|E| 与 atomv23:S517_SYN_EOT_MELEE2#；TraitEffects 不变；mate/foeUnit/双方督军逐字不变；RNGΔ0；kernel(1,1,1,0)+CardEffect(1,1,1,0) 仅此原子；旧通道/旧 lane Δ0。
    //      expiry（expiryOk，要求到期）：RuleCore.EndTurn + Pump → Active=foe；carrier Attack 8→6 回基线、TempBuffs 1→0 条、Ranged/Armor/Health/Max 全回基线；TraitEffects 回基线；bystanders/warlords 仍基线；
    //        kernel.v23 整通道冻结（EndTurn 不重跑 CardEffect、不新增计数/令牌）。
    //    ATOM_S517_SELF_BT1_PTS_RANGE2（合成 id S517_SYN_PTS_RANGE2）：bt1 addStats rangeAttackChange+2 untilPlayerTurnStart=1。
    //      cast（afterPlay）：fired1；carrier RangedAttack 8→10（+2）、Attack6/Armor0/Health8/8/8 不变；TempBuffs 0→1 条 N:ranged=2 Owner=TargetOwner=me UntilMyNextTurn=true Permanent=false Extrinsic=false 无 TraitRec，
    //        Src 含 B03W2|S517_SYN_PTS_RANGE2|P| 与 atomv23:S517_SYN_PTS_RANGE2#；bystanders/warlords 不变；RNGΔ0；kernel 同上。
    //      expiry（expiryOk，要求到期）：own EndTurn 后仍 ranged=10 TempBuffs=1（未在自己回合末撤）；BeginTurn(对手) 后仍保持；
    //        对手 EndTurn → 己方下个 BeginTurn（pre-wait 撤，不依赖 PendingTurnDraw tail）→ Ranged 回 8 基线、TempBuffs 回 0、Attack/Armor/Health/Max 全基线；bystanders/warlords 仍基线；CardEffect 逐原子增量自施放后为 0（到期不重跑原子）。
    //    ⚠ 入口只跳过整卡 abilityBuffs 旁表钩（合成 DTO 无卡表行）；同一统一正文帧/投影/守卫/调度/TsbApplyAddStats/到期原语/台账。合成 DTO 仅内存，不写 truth。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS517SelfEotMelee2(BattleDriver drv) { return S517RunSelfTimed(drv, "ATOM_S517_SELF_BT1_EOT_MELEE2", "SYNTH_BT1_MELEE_PLUS2_UNTIL_END_OF_TURN_REVERTS_AT_OWN_END_TURN", S517SynEotId, true); }
    static IEnumerator RunS517SelfPtsRange2(BattleDriver drv) { return S517RunSelfTimed(drv, "ATOM_S517_SELF_BT1_PTS_RANGE2", "SYNTH_BT1_RANGED_PLUS2_UNTIL_PLAYER_TURN_START_HELD_OWN_END_AND_OPPONENT_TURN_REVERTS_AT_OWN_NEXT_BEGIN", S517SynPtsId, false); }

    static IEnumerator S517RunSelfTimed(BattleDriver drv, string fx, string sc, string synthId, bool eot)
    {
        string route = "public_ForTest_AtomCardEffectTryExecuteUnifiedForTest_synthDto";
        var g = new S517Gate(true);
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { g.Prep("ctxAlive", false); S517Abort(fx, sc, route, synthId, g); yield break; }
        var carrierDef = FindCard("BL26"); var mateDef = FindCard("UM6"); var foeDef = FindCard("BL19");
        bool defsOk = carrierDef != null && mateDef != null && foeDef != null;
        g.Prep("carrierAndBystanderDefsPresent", defsOk);
        if (!defsOk) { S517Abort(fx, sc, route, synthId, g); yield break; }
        // 合成最小 truth DTO（仅内存）：trigger0 / 单行 ca40 / ta20 / buff bt1 +2 固定值 + EOT 或 PTS。
        CardAbilitiesTruth.BuffDto buff;
        if (eot) buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 2, untilEndOfTurn = 1 };
        else buff = new CardAbilitiesTruth.BuffDto { buffType = 1, rangeAttackChange = 2, untilPlayerTurnStart = 1 };
        var tc = S517SynTc(synthId, buff);
        var card = S517TacticCard(synthId, synthId);
        string decDiag = RuleCore.AtomCardEffectDecodeGenericForTest(card, tc);
        bool decodeOk = !string.IsNullOrEmpty(decDiag) && decDiag.StartsWith("OK|", StringComparison.Ordinal) && decDiag.IndexOf("CardEffect", StringComparison.Ordinal) >= 0 && decDiag.IndexOf("ta20_ca40_self", StringComparison.Ordinal) >= 0;
        g.Prep("syntheticDtoDecodeOk", decodeOk);
        if (!decodeOk) { S517Abort(fx, sc, route, synthId, g); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        string foeRemovedIds; int foeRemovedHand = V18ClearOwnHand(ctx, foe, out foeRemovedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { g.Prep("warlordsPresent", false); S517Abort(fx, sc, route, synthId, g); yield break; }
        g.Prep("warlordsAlive", wMy.IsAlive && wFoe.IsAlive);
        g.Prep("cleared", cleared >= 0);
        int sCar = BoardSlots.SlotOf(BoardSlots.Left, 0);   // 3
        int sMate = BoardSlots.SlotOf(BoardSlots.Left, 1);  // 4
        int sFoe = BoardSlots.SlotOf(BoardSlots.Right, 0);  // 5
        var carrier = V11InjectEnemyUnit(ctx, me, sCar, carrierDef);
        var mate = V11InjectEnemyUnit(ctx, me, sMate, mateDef);
        var foeUnit = V11InjectEnemyUnit(ctx, foe, sFoe, foeDef);
        if (carrier == null || mate == null || foeUnit == null) { g.Prep("witnessUnitsInjected", false); S517Abort(fx, sc, route, synthId, g); yield break; }
        g.Prep("witnessUnitsInjected", ReferenceEquals(ps.Board[sCar], carrier) && ReferenceEquals(ps.Board[sMate], mate) && ReferenceEquals(os.Board[sFoe], foeUnit) && carrier.OwnerSeat == me && mate.OwnerSeat == me && foeUnit.OwnerSeat == foe);
        int e0 = ps.Energy, h0 = ps.Hand.Count, rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int turn0 = ctx.Turn, active0 = ctx.Active;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), mate0 = V23Snap(mate), foeUnit0 = V23Snap(foeUnit), carrier0 = V23Snap(carrier);
        string coreWMy0 = S517CoreStats(wMy), coreWFoe0 = S517CoreStats(wFoe), coreMate0 = S517CoreStats(mate), coreFoeU0 = S517CoreStats(foeUnit); // 会话517主对话夹具订正：PTS 跨自然回合只比核心面板+无本效果 Src
        int cAtk0 = carrier.Attack, cRng0 = carrier.RangedAttack, cArm0 = carrier.Armor, cHp0 = carrier.Health, cMhp0 = carrier.MaxHealth, cTmp0 = S517TmpN(carrier), cTr0 = S517TrN(carrier);
        var c0 = S513AtomNow(); var old0 = S517OldNow(); var k0 = S517Kernel();
        g.Prep("energyRaised", e0 == 20 && ps.MaxEnergy == 20);
        g.Prep("ownHandCleared", h0 == 0);
        g.Prep("activeOwnTurn", active0 == me);
        g.Prep("carrierBaselineBL26", carrier.IsAlive && !carrier.IsRemnant && cAtk0 == 6 && cRng0 == 8 && cArm0 == 0 && cHp0 == 8 && cMhp0 == 8 && cTmp0 == 0 && cTr0 == 0);
        g.Prep("mateBaselineUM6", mate.IsAlive && !mate.IsRemnant && mate.Attack == 2 && mate.RangedAttack == 2 && mate.Armor == 0 && mate.Health == 3 && mate.MaxHealth == 3 && S517TmpN(mate) == 0);
        g.Prep("foeUnitBaselineBL19", foeUnit.IsAlive && !foeUnit.IsRemnant && foeUnit.Attack == 5 && foeUnit.RangedAttack == 6 && foeUnit.Armor == 0 && foeUnit.Health == 6 && foeUnit.MaxHealth == 6 && S517TmpN(foeUnit) == 0);
        L(fx + " synthTruth(only in memory): id=" + synthId + " trigger=0 logic[0].chosenAbility=40 targetCriteria.targetsAffected=20 buffType=" + buff.buffType + " melee+" + buff.meleeAttackChange + " ranged+" + buff.rangeAttackChange + " untilEndOfTurn=" + buff.untilEndOfTurn + " untilPlayerTurnStart=" + buff.untilPlayerTurnStart + " decodeGeneric=[" + decDiag + "]");
        L(fx + " setup: turn=" + turn0 + " active=" + active0 + " clearedMinions=" + cleared + " carrier@slot" + sCar + "[" + carrier0 + "] temps[" + S517Temps(carrier) + "] mate@slot" + sMate + "[" + mate0 + "] foeUnit@slot" + sFoe + "[" + foeUnit0 + "] myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] energy=" + e0 + "/" + ps.MaxEnergy + " hand=" + h0 + " prepOk=" + g.PrepOk);
        if (!g.PrepOk) { S517Abort(fx, sc, route, synthId, g); yield break; }
        L(fx + " play: synthId=" + synthId + " chosen=carrier@slot" + sCar + " via=RuleCore.AtomCardEffectTryExecuteUnifiedForTest kernelBefore[" + S517KFlat(k0) + "]");
        int fired = -1;
        bool ok = RuleCore.AtomCardEffectTryExecuteUnifiedForTest(ctx, me, card, tc, carrier, out fired);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        var c1 = S513AtomNow(); var old1 = S517OldNow(); var kCast = S517Kernel();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count;
        int castAtk = carrier.Attack, castRng = carrier.RangedAttack, castArm = carrier.Armor, castHp = carrier.Health, castMhp = carrier.MaxHealth, castTmp = S517TmpN(carrier), castTr = S517TrN(carrier);
        string carrierCast = V23Snap(carrier), tempsCast = S517Temps(carrier);
        bool castTempMatches = eot ? S517TimedTempOk(carrier, "attack", 2, me, false, synthId, true) : S517TimedTempOk(carrier, "ranged", 2, me, true, synthId, false);
        g.Play("entryOkFired1", ok && fired == 1);
        g.Play("energyUnchangedDirectEntry", eAfter == e0 && ps.MaxEnergy == 20 && hAfter == h0);
        g.Play("rngSameAtCast", ctx.RandomNumbersIndex == rng0);
        g.Play("carrierAliveOnBoardSameInstance", carrier.IsAlive && !carrier.IsRemnant && ReferenceEquals(ps.Board[sCar], carrier));
        g.Play("kernelDeltaRuns1Steps1Hits1", V23AtomDeltaOk(c0.V23, c1.V23, 1, 1, 1, 0, 0, 0, 0, 0));
        g.Play("atomCardEffectExact", S517AtomExact(k0, kCast, "CardEffect", 1, 1, 1, 0));
        g.Play("atomsOnlyCardEffect", S517AtomsOnly(k0, kCast, "CardEffect"));
        g.Play("kernelTopExact", S517KernelExact(k0, kCast, 1, 1, 1, 0));
        g.Play("oldChannelsAndLanesQuiet", S517Quiet(c0, c1, old0, old1));
        g.Play("mateFullyUntouched", String.Equals(V23Snap(mate), mate0, StringComparison.Ordinal) && ReferenceEquals(ps.Board[sMate], mate));
        g.Play("foeUnitFullyUntouched", String.Equals(V23Snap(foeUnit), foeUnit0, StringComparison.Ordinal) && ReferenceEquals(os.Board[sFoe], foeUnit));
        g.Play("bothWarlordsUntouched", String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal));
        if (eot)
        {
            g.Play("meleeAttack6To8Plus2", castAtk == cAtk0 + 2 && castAtk == 8 && castRng == cRng0 && castRng == 8 && castArm == cArm0 && castHp == cHp0 && castMhp == cMhp0);
            g.Play("oneTimedTempAttack2EotSrcTagged", castTmp == cTmp0 + 1 && castTmp == 1 && castTempMatches);
            g.Play("traitRecsUnchanged", castTr == cTr0);
        }
        else
        {
            g.Play("rangedAttack8To10Plus2", castRng == cRng0 + 2 && castRng == 10 && castAtk == cAtk0 && castAtk == 6 && castArm == cArm0 && castHp == cHp0 && castMhp == cMhp0);
            g.Play("oneTimedTempRanged2PtsSrcTagged", castTmp == cTmp0 + 1 && castTmp == 1 && castTempMatches);
            g.Play("traitRecsUnchanged", castTr == cTr0);
        }
        L(fx + " afterCast: turn=" + ctx.Turn + " active=" + ctx.Active + " carrier[" + carrierCast + "] temps[" + tempsCast + "] castTempMatches=" + castTempMatches + " mate[" + V23Snap(mate) + "] foeUnit[" + V23Snap(foeUnit) + "]");
        L(fx + " eventsAfterCast:" + EventsSince(ctx, ev0));

        // ── 到期阶段：真生产 EndTurn / BeginTurn + Pump（不跑 AI）──
        var oldCast = old1;
        int endAtk = castAtk, endRng = castRng, endArm = castArm, endHp = castHp, endMhp = castMhp, endTmp = castTmp, endTr = castTr;
        string carrierEnd = carrierCast, tempsEnd = tempsCast;
        int activeAfterOwnEnd = ctx.Active, activeAtOppBegin = -1, activeAfterOppEnd = -1, activeAtOwnNext = -1, turnAfterOwnEnd = ctx.Turn, turnAtOwnNext = -1;
        bool heldOwnEnd = false, heldOppBegin = false, reverted = false, tempGone = false, othersStill = false, atomNotRerun = false, kernelFrozenAfterEnd = false;
        var kFinal = kCast;
        int evRev = ctx.Events.Count;
        if (eot)
        {
            // untilEndOfTurn：自己回合末撤。
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
            kFinal = S517Kernel();
            activeAfterOwnEnd = ctx.Active; turnAfterOwnEnd = ctx.Turn;
            endAtk = carrier.Attack; endRng = carrier.RangedAttack; endArm = carrier.Armor; endHp = carrier.Health; endMhp = carrier.MaxHealth; endTmp = S517TmpN(carrier); endTr = S517TrN(carrier);
            carrierEnd = V23Snap(carrier); tempsEnd = S517Temps(carrier);
            bool activeFlipped = activeAfterOwnEnd == foe;
            bool statsBack = carrier.IsAlive && endAtk == cAtk0 && endRng == cRng0 && endArm == cArm0 && endHp == cHp0 && endMhp == cMhp0;
            bool tGone = endTmp == cTmp0 && endTmp == 0 && !V23HasTemp(carrier, false, "attack", 2, me, false, false, null);
            bool trBack = endTr == cTr0;
            bool othersOk = String.Equals(V23Snap(mate), mate0, StringComparison.Ordinal) && String.Equals(V23Snap(foeUnit), foeUnit0, StringComparison.Ordinal) && String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
            bool kFrozen = S517KernelFrozen(kCast, kFinal);
            bool ceFrozen = S517AtomExact(kCast, kFinal, "CardEffect", 0, 0, 0, 0);
            g.Expiry("activeFlippedToFoe", activeFlipped);
            g.Expiry("carrierStatsBackToBaseline", statsBack);
            g.Expiry("timedTempBuffRemoved", tGone);
            g.Expiry("traitRecsBackBaseline", trBack);
            g.Expiry("bystandersAndWarlordsStillBaseline", othersOk);
            g.Expiry("kernelWholeChannelFrozenAtomNotRerun", kFrozen);
            g.Expiry("cardEffectDeltaZeroAtExpiry", ceFrozen);
            reverted = statsBack; tempGone = tGone; othersStill = othersOk; atomNotRerun = ceFrozen; kernelFrozenAfterEnd = kFrozen;
            L(fx + "_AFTER_EXPIRY_EOT active=" + activeAfterOwnEnd + " turn=" + turnAfterOwnEnd + " carrier[" + carrierEnd + "] temps[" + tempsEnd + "] activeFlipped=" + activeFlipped + " statsBack=" + statsBack + " tempRemoved=" + tGone + " traitRecsBack=" + trBack + " othersStill=" + othersOk + " kernelFrozen=" + kFrozen + " cardEffectNotRerun=" + ceFrozen);
        }
        else
        {
            // untilPlayerTurnStart：自己回合末仍在 → 对手回合开始仍在 → 对手回合末 → 己方下个回合开始（pre-wait）撤。
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
            activeAfterOwnEnd = ctx.Active; turnAfterOwnEnd = ctx.Turn;
            heldOwnEnd = carrier.IsAlive && carrier.Attack == cAtk0 && carrier.RangedAttack == castRng && carrier.Armor == castArm && carrier.Health == castHp && carrier.MaxHealth == castMhp && S517TmpN(carrier) == castTmp && V23HasTemp(carrier, false, "ranged", 2, me, true, false, null);
            var kOwnEnd = S517Kernel();
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
            activeAtOppBegin = ctx.Active;
            heldOppBegin = carrier.IsAlive && carrier.Attack == cAtk0 && carrier.RangedAttack == castRng && carrier.Armor == castArm && carrier.Health == castHp && carrier.MaxHealth == castMhp && S517TmpN(carrier) == castTmp && V23HasTemp(carrier, false, "ranged", 2, me, true, false, null);
            string carrierOppBegin = V23Snap(carrier); string tempsOppBegin = S517Temps(carrier);
            L(fx + "_MID_PTS afterOwnEnd active=" + activeAfterOwnEnd + " turn=" + turnAfterOwnEnd + " kernelFrozenOwnEnd=" + S517KernelFrozen(kCast, kOwnEnd) + " afterOppBegin active=" + activeAtOppBegin + " pending=" + ctx.PendingTurnDraw + " carrier[" + carrierOppBegin + "] temps[" + tempsOppBegin + "] heldOwnEnd=" + heldOwnEnd + " heldOppBegin=" + heldOppBegin);
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
            activeAfterOppEnd = ctx.Active;
            bool backToMeBeforeOwnBegin = activeAfterOppEnd == me;
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
            kFinal = S517Kernel();
            activeAtOwnNext = ctx.Active; turnAtOwnNext = ctx.Turn;
            endAtk = carrier.Attack; endRng = carrier.RangedAttack; endArm = carrier.Armor; endHp = carrier.Health; endMhp = carrier.MaxHealth; endTmp = S517TmpN(carrier); endTr = S517TrN(carrier);
            carrierEnd = V23Snap(carrier); tempsEnd = S517Temps(carrier);
            bool statsBack = carrier.IsAlive && endAtk == cAtk0 && endRng == cRng0 && endArm == cArm0 && endHp == cHp0 && endMhp == cMhp0;
            bool tGone = endTmp == cTmp0 && endTmp == 0 && !V23HasTemp(carrier, false, "ranged", 2, me, true, false, null);
            bool trBack = endTr == cTr0;
            // 会话517主对话夹具订正：跨自然回合的环境事件（Blackout/Talent 等）可给督军加环境词条/临时修饰，不能拿整份 V23Snap 当「本效果没外溢」。
            // 本效果是只点定 carrier 的 CardEffect；严格核旁观者/督军核心面板保持基线，且四者都没有本合成卡 Src 的 TempBuff（外溢的 CardEffect 效果仍会被抓红）。
            bool othersOk = S517CoreStats(mate) == coreMate0 && S517CoreStats(foeUnit) == coreFoeU0 && S517CoreStats(wMy) == coreWMy0 && S517CoreStats(wFoe) == coreWFoe0
                && S517NoSynthTemps(mate, synthId) && S517NoSynthTemps(foeUnit, synthId) && S517NoSynthTemps(wMy, synthId) && S517NoSynthTemps(wFoe, synthId);
            bool ceFrozen = S517AtomExact(kCast, kFinal, "CardEffect", 0, 0, 0, 0);
            g.Expiry("heldAtOwnEndTurn", heldOwnEnd && activeAfterOwnEnd == foe);
            g.Expiry("opponentTurnBeganActiveFoe", activeAtOppBegin == foe);
            g.Expiry("heldAtOpponentTurnStart", heldOppBegin);
            g.Expiry("backToMeAfterOpponentEndTurn", backToMeBeforeOwnBegin);
            g.Expiry("ownNextTurnBeganActiveMe", activeAtOwnNext == me);
            g.Expiry("rangedAndAllStatsBackToBaseline", statsBack);
            g.Expiry("timedTempBuffRemoved", tGone);
            g.Expiry("traitRecsBackBaseline", trBack);
            g.Expiry("bystandersAndWarlordsStillBaseline", othersOk);
            g.Expiry("cardEffectDeltaZeroAtExpiryNotRerun", ceFrozen);
            reverted = statsBack; tempGone = tGone; othersStill = othersOk; atomNotRerun = ceFrozen;
            L(fx + "_AFTER_EXPIRY_PTS active=" + activeAtOwnNext + " turn=" + turnAtOwnNext + " pending=" + ctx.PendingTurnDraw + " carrier[" + carrierEnd + "] temps[" + tempsEnd + "] heldOwnEnd=" + heldOwnEnd + " heldOppBegin=" + heldOppBegin + " backToMe=" + backToMeBeforeOwnBegin + " activeAtOwnNext=" + activeAtOwnNext + " statsBack=" + statsBack + " tempRemoved=" + tGone + " traitRecsBack=" + trBack + " othersStill=" + othersOk + " cardEffectNotRerun=" + ceFrozen);
        }
        L(fx + "_AFTER_EXPIRY oldChannelsSame=" + S517OldSame(oldCast, S517OldNow()) + " eventsAfterExpiry:" + EventsSince(ctx, evRev));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + sc + " route=" + route + " entry=RuleCore.AtomCardEffectTryExecuteUnifiedForTest directProductionEntry=0 publicUnifiedForTestFacade=1 naturalHand=0 synthDto=1 synthTruthId=" + synthId + " truthWrittenToDisk=0 decodeGeneric=[" + (decDiag ?? "").Replace(" ", "_") + "] buffType=1 meleePlus=" + (eot ? 2 : 0) + " rangedPlus=" + (eot ? 0 : 2) + " expiryMode=" + (eot ? "untilEndOfTurn" : "untilPlayerTurnStart")
            + " entryOk=" + ok + " fired=" + fired + " energyBefore=" + e0 + " energyAfter=" + eAfter + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " rngBefore=" + rng0 + " rngAfterCast=" + ctx.RandomNumbersIndex
            + " carrierCard=BL26 carrierSlot=" + sCar + " atkBefore=" + cAtk0 + " atkAfterCast=" + castAtk + " atkAfterExpiry=" + endAtk + " rangedBefore=" + cRng0 + " rangedAfterCast=" + castRng + " rangedAfterExpiry=" + endRng + " armorBefore=" + cArm0 + " armorAfterCast=" + castArm + " armorAfterExpiry=" + endArm + " hpBefore=" + cHp0 + "/" + cMhp0 + " hpAfterCast=" + castHp + "/" + castMhp + " hpAfterExpiry=" + endHp + "/" + endMhp + " carrierAliveAfterExpiry=" + carrier.IsAlive
            + " tempBuffsBefore=" + cTmp0 + " tempBuffsAfterCast=" + castTmp + " tempBuffsAfterExpiry=" + endTmp + " castTempMatchesExpectation=" + castTempMatches + " traitRecsBefore=" + cTr0 + " traitRecsAfterCast=" + castTr + " traitRecsAfterExpiry=" + endTr
            + " turnBefore=" + turn0 + " turnAfterOwnEnd=" + turnAfterOwnEnd + " activeAfterOwnEnd=" + activeAfterOwnEnd + " activeAtOppBegin=" + activeAtOppBegin + " activeAfterOppEnd=" + activeAfterOppEnd + " activeAtOwnNext=" + activeAtOwnNext + " turnAtOwnNext=" + turnAtOwnNext + " pendingTurnDrawAtEnd=" + ctx.PendingTurnDraw
            + " heldAtOwnEnd=" + heldOwnEnd + " heldAtOpponentTurnStart=" + heldOppBegin + " revertedToBaseline=" + reverted + " timedTempRemoved=" + tempGone + " atomNotRerun=" + atomNotRerun + " kernelFrozenAfterOwnEnd=" + kernelFrozenAfterEnd + " bystandersAndWarlordsStillBaseline=" + othersStill
            + " mateCard=UM6 slot=" + sMate + " mateHp=" + mate.Health + "/" + mate.MaxHealth + " mateAtk=" + mate.Attack + " mateTmp=" + S517TmpN(mate) + " foeUnitCard=BL19 slot=" + sFoe + " foeUnitHp=" + foeUnit.Health + "/" + foeUnit.MaxHealth + " foeUnitAtk=" + foeUnit.Attack + " foeUnitTmp=" + S517TmpN(foeUnit) + " myWarlordHp=" + wMy.Health + "/" + wMy.MaxHealth + " foeWarlordHp=" + wFoe.Health + "/" + wFoe.MaxHealth
            + " kernelBefore[" + S517KFlat(k0) + "] kernelAfterPlay[" + S517KFlat(kCast) + "] kernelAfterExpiry[" + S517KFlat(kFinal) + "] atomsDeltaAfterPlay=" + S517AtomsDelta(k0, kCast) + " atomsDeltaAfterExpiry=" + S517AtomsDelta(kCast, kFinal) + " " + S517GateTail(g)
            + " NOTE=S517_CARDEFFECT_SELF_SYNTH_" + (eot ? "BT1_EOT_MELEE2" : "BT1_PTS_RANGE2") + "_public_unified_ForTest_facade_real_TsbApplyAddStats_real_turn_expiry_atom_not_rerun_no_natural_hand_no_cost_no_discard_no_acceptance");
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

}
