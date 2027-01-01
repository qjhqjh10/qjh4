// 会话516 · 线 l2a · s515 新落账 7 卡 Player L2 定向夹具（仅测试；只写源码，未编译未实跑）
// ── 范围 ────────────────────────────────────────────────────────────────────────────────────────────────────────────────
//   ⛔ 本文件只新增测试夹具 partial：不改主 switch / 既有 helper / 产品 / truth / 台账 / 断言 / RNG；不手写 .meta。
//   被测产品（s515 合入主仓、此前只有 Editor L1 的 7 张卡）：
//     enchant 下游派发 4 张（Core/StructuredAbility_AtomComposer_EnchantBuff.cs + RuleCore.RunEnchantBuffTurnStartPlayerPass + EnchantmentExecutor_B115）：
//       EC38  Pledge to the Dark Prince （费3 targeted1）：打出只给点定友方部队挂 1 条 bt12 模板 slay_heal_excess_mark（Tokens d0549600…）。
//             真实击杀记账（Hurt→CleanupDeaths→slay-credit→TryCreditKill→FireTriggerAt(Slay)→B115）：只治 2 血一次、+2 近战/+2 远程、Dark Pact 1 层；
//             非致死伤害不触发；残血（Max-1）时治疗被上限截为实治 1，buff/Dark Pact 照落。
//       EC51  Coterie of the Conceited（费4 targeted0）：打出挂己方督军 1 条 bt12 模板 turnstart_elixir_to_hand（e9d68c65…）；
//             对手回合开始不触发；自己下一个回合开始（turn_start → RunEnchantBuffTurnStartPlayerPass → B115 ca100）手牌恰 +1 张、为 6 张 Combat Elixir 之一，RNGΔ1。
//       SOR57 Hallowed Martyrs        （费5 targeted0）：打出挂己方督军 1 条 bt12 模板 rage_followup_damage（752141bb…）；
//             非督军友军受伤不触发；己方督军受 1 伤存活 → Penitence/Rage130 → B115 ca320 → 既有 410 sink → ab1 ca10：
//             恰好 2 个随机敌方部队各 −1（3 选 2），敌方督军/能量/信仰/灵能石/任务点不动，RNGΔ2。
//       UM113 Duty's End              （费2 targeted1）：打出只给点定友方部队挂 1 条 bt12 模板 death_codex_all_friendly（ed810567…）；
//             载体自然死亡 → Backlash → trigger80 → B115 ca410 给全部友方各登记一条真 codex 触发：UM3 Firstborn 恰一次 +1/+1/+1；UM24 Lieutenant Calsius 恰一次对敌督军 3 伤；
//             非 Codex 友军见证与己方督军零变化、总「触发 CODEX」日志恰 2 条。
//     buffothers3 3 张（Core/StructuredAbility_AtomComposer_TacticBuffOthers3.cs；帧 trigger0_tactic_buffothers3_bulk Order=6；私有原子 BuffOthers3.AddStats / BuffOthers3.AddTrait）：
//       461354d98aa5e3142afa4eb4922e5456 Hardwired Destruction（隐藏；费2 targeted1 ephemeral）：普通友军 chosen → PTS attack+1/ranged+1 两条 TempBuff；
//             带 Destroyer/frenzied680 的友军 chosen → 额外 armour+1 第三条 TempBuff；休眠 summon{SAU5}/damage{1} 不施加；自己回合结束仍在，自己下个回合开始撤。
//       GOF36 Scrag 'Em（可见；费2 targeted1 非 ephemeral）：步兵 chosen（keywordId5）→ 永久 flank(460) 仅此；载具 chosen（keywordId10）→ 永久 flank+vanguard(980)；
//             休眠 armour+1/health+3(vo17) 不施加；面板不变、Temp 0；回合末永久保持；旁观载具不被波及（只 chosen）。
//       55b8e3d2040f86d4190ffb1a91abb5ed Master of Arms（隐藏；费0 targeted0）：ta120 直接档 → 仅己方督军 blast350 val2 EOT（TempBuff 关键词 blast=2、TraitRec timing1）+ melee+1 EOT；
//             同行休眠 damage{1..3,type5,vo90} 不掷不施加；己方旁观部队/敌方/敌督军不动；回合末回到基线。
//             补充场景显式把敌方单位作 chosen 传公开 RuleCore.PlayCard(..., chosen) → 仍只作用己方督军，chosen 敌方零变化。
//   ── 入口与明示夹具预备（只在本夹具内、只对本局 ctx 生效）────────────────────────────────────────────────────────────────────
//   全部：EnsureMyTurn(drv) → RaiseEnergy(ctx, me)（仅夹具抬 Energy/MaxEnergy=20/20 供真扣费）→ V11ClearMinions(ctx) → V18ClearOwnHand(ctx, me, out ids)
//         → V11InjectEnemyUnit(ctx, seat, slot, 真 CardDatabase CardDef) 摆真卡见证（己方随从用 me 座位注入；督军天然在场；不走召唤/部署事件）
//         → AddToHand(ctx, me, 真 CardDef)（真 CardInstance 直接入手）→ HandIndexOf → 真出牌 → RuleCore.PumpActionQueues → WaitForSeconds(1.5) → Pump → 只读快照。
//         · 点定己方部队的战术（EC38 / UM113 / Hardwired / GOF36）：drv.SimulatePlay(engineHandIdx, 己方该部队实际槽)。
//         · 非点定战术（EC51 / SOR57 / MoA 主场景）：drv.SimulatePlay(engineHandIdx, -1)。
//         · MoA 补充「chosen 传敌方」：S516APlayWithChosen → 产品公开重载 RuleCore.PlayCard(ctx, me, engineHandIdx, slot, chosen=敌方UnitState)（= BattleDriver.DoPlay 的同一调用；不写私有状态），
//           OK 后 drv.RefreshAll()；RESULT 标 directSimulatePlay=0 explicitChosenPlayCard=1。不经 LocalAct/UI 两段式，仅定向 L2。
//   触发/结算（真事件链，非直调内部执行体）：
//         · 受伤/死亡一律走既有自检伤害口 RuleCore.HurtWithSourceForTest（同一 Hurt→ApplyDamage→Penitence/死亡→CleanupDeaths→Pump 真链；主文件 Unstable/EC7/EC19/ASH50 先例）。
//         · EC38 击杀：HurtWithSourceForTest(victim, amount, src, killer: me, actingCard: carrier) → PendingDeath.ActingCard=carrier → slay-credit → TryCreditKill(carrier, foe, victim)
//           → FireTriggerAt(carrier, Slay, me, slot) → 附魔递归 → B115。先打 1 点非致死（不能触发），再打致死（正例）；LOWHP 第二击 99 走过杀。
//         · SOR57：先对己方非督军部队打 1 点（负例：不触发），再对己方督军打 1 点（dealt>0 && IsAlive → Rage130）。不结束回合、不跑 AI。
//         · UM113：对带附魔的载体打 99 点致死（killer: me，actingCard 缺省；载体自身 Backlash/ThisUnitDeath(80) 真触发）。不结束回合、不跑 AI。
//         · Hardwired：真 SimulatePlay 后 RuleCore.EndTurn+Pump 读「仍在」；再 RuleCore.BeginTurn(对手)/EndTurn/BeginTurn(己方下回合开始)+Pump 读 PTS 到期撤销（不跑 AI 动作）。
//         · GOF36 / MoA：真 SimulatePlay 后 RuleCore.EndTurn+Pump 同步读永久保持 / EOT 回基线（同 s513/s514 范式）。
//   明示预备：RaiseEnergy(20/20)；清场清手；直接摆真卡 UnitState；EC38 把载体当前 Health 设为 Max-3（主）/ Max-1（残血边界）；EC51 把双方牌库 ps.Deck/os.Deck 清空以免自然回合初抽牌混入手牌/RNG。
//             诊断性直调只读 ForTest/状态；不改任何规则状态机、不伪造日志、不写真相源。
//   ── 只读计数口径（全部复用既有 *ForTest，不新增产品计数）──────────────────────────────────────────────────────────────────
//     S516AAtom = Base:S513AtomNow()（v23 九计数 + v21/v20/旧 _atomKit 等 + 旧 lane mana/summon/frame/Scb·Dh·Pilot）
//               + BuffOthers3 七计数（RuleCore.StructuredBuffOthers3{Runs,Steps,Hits,Declined,DriftRejects,StatHits,TraitHits}ForTest）
//               + BuffOthers2 七计数（RuleCore.StructuredBuffOthersBulk{...}ForTest；本批应保持 Δ0）
//               + enchant owner 七计数（RuleCore.StructuredEnchantBuff{Executions,Rows,Targets,Attached,Refused,TemplateMissing,DriftRejects}ForTest）。
//     buffothers3 三卡：本帧 runs/steps/hits/declined/drift/statHits/traitHits 精确增量；v23 九计数/旧聚合/旧 lane/BuffOthers2/enchant 全 Δ0。
//     enchant 四卡：打动时 enchant exec1 rows1 targets1 attached1 refused0 tmplMissing0 drift0；v23/旧聚合/旧 lane/BuffOthers3/BuffOthers2 全 Δ0。
//   ⛔ 仅定向 Player L2 证据草稿，不是批验收/核销；以下期望来自产品源码 + Editor L1（B563/B566）+ 运行期 cards_engine.json，未实跑验证。
// ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static partial class BattleDirectedFixture
{
    /// <summary>会话516 l2a 全部 case 标签（主对话照抄进 RunIfRequested 主 switch；本文件不改主 switch）。</summary>
    public static readonly string[] S516ACases = {
        "ATOM_S516A_EC38",
        "ATOM_S516A_EC38_LOWHP",
        "ATOM_S516A_EC51",
        "ATOM_S516A_SOR57",
        "ATOM_S516A_UM113",
        "ATOM_S516A_HARDWIRED",
        "ATOM_S516A_HARDWIRED_DESTROYER",
        "ATOM_S516A_GOF36_INF",
        "ATOM_S516A_GOF36_VEHICLE",
        "ATOM_S516A_MOA",
        "ATOM_S516A_MOA_CHOSEN_ENEMY",
    };

    // 目标卡真 id（隐藏卡为全文 32 位 id）与四张附魔模板运行期 Token（同 B563 Tok*）。
    const string S516AEc38Id = "EC38";
    const string S516AEc51Id = "EC51";
    const string S516ASor57Id = "SOR57";
    const string S516AUm113Id = "UM113";
    const string S516AHardwiredId = "461354d98aa5e3142afa4eb4922e5456";
    const string S516AGof36Id = "GOF36";
    const string S516AMoaId = "55b8e3d2040f86d4190ffb1a91abb5ed";
    const string S516ATokEc38 = "d0549600681827a42963bd24a46f297a";
    const string S516ATokEc51 = "e9d68c658708e7149b6ddefa492e7357";
    const string S516ATokSor57 = "752141bbf0543314987e3b9afed938af";
    const string S516ATokUm113 = "ed8105674efc55e4185a5c74d5abf844";

    // 6 张 Combat Elixir（truth 模板 e9d68c65… 的 summon.unitsToSummon；同 B563 ElixirIds/Names）。
    static readonly string[] S516AElixirIds =
    {
        "5a8a11b2a89796f48b34fbec8db6f452", "70199b6f183ec364082ca16e62f3d0cb", "6e6d14006d8e9514b83a6c99e572081c",
        "9215799995ff7a941b14737e27021032", "4eec3b13d157dae48b14ed412169e692", "aa45079b714e3ff498549e533c5954a1",
    };
    static readonly string[] S516AElixirNames = { "Antrak Silk", "Heliotrophos", "Quail", "Shivversplint", "Skorflense", "Xylocil" };

    // ── 只读计数快照 ───────────────────────────────────────────────────────────────────────────────────────
    sealed class S516AAtom
    {
        public S513Atom Base;
        public int Bo3Runs, Bo3Steps, Bo3Hits, Bo3Declined, Bo3Drift, Bo3Stat, Bo3Trait;
        public int Bo2Runs, Bo2Steps, Bo2Hits, Bo2Declined, Bo2Drift, Bo2Stat, Bo2Trait;
        public int EnchExec, EnchRows, EnchTargets, EnchAttached, EnchRefused, EnchTmplMissing, EnchDrift;
    }

    static S516AAtom S516AAtomNow()
    {
        return new S516AAtom
        {
            Base = S513AtomNow(),
            Bo3Runs = RuleCore.StructuredBuffOthers3RunsForTest, Bo3Steps = RuleCore.StructuredBuffOthers3StepsForTest, Bo3Hits = RuleCore.StructuredBuffOthers3HitsForTest,
            Bo3Declined = RuleCore.StructuredBuffOthers3DeclinedForTest, Bo3Drift = RuleCore.StructuredBuffOthers3DriftRejectsForTest,
            Bo3Stat = RuleCore.StructuredBuffOthers3StatHitsForTest, Bo3Trait = RuleCore.StructuredBuffOthers3TraitHitsForTest,
            Bo2Runs = RuleCore.StructuredBuffOthersBulkRunsForTest, Bo2Steps = RuleCore.StructuredBuffOthersBulkStepsForTest, Bo2Hits = RuleCore.StructuredBuffOthersBulkHitsForTest,
            Bo2Declined = RuleCore.StructuredBuffOthersBulkDeclinedForTest, Bo2Drift = RuleCore.StructuredBuffOthersBulkDriftRejectsForTest,
            Bo2Stat = RuleCore.StructuredBuffOthersBulkStatHitsForTest, Bo2Trait = RuleCore.StructuredBuffOthersBulkTraitHitsForTest,
            EnchExec = RuleCore.StructuredEnchantBuffExecutionsForTest, EnchRows = RuleCore.StructuredEnchantBuffRowsForTest, EnchTargets = RuleCore.StructuredEnchantBuffTargetsForTest,
            EnchAttached = RuleCore.StructuredEnchantBuffAttachedForTest, EnchRefused = RuleCore.StructuredEnchantBuffRefusedForTest,
            EnchTmplMissing = RuleCore.StructuredEnchantBuffTemplateMissingForTest, EnchDrift = RuleCore.StructuredEnchantBuffDriftRejectsForTest,
        };
    }

    static string S516AAtomText(S516AAtom c)
    {
        if (c == null) return "null";
        return "bo3Runs=" + c.Bo3Runs + " bo3Steps=" + c.Bo3Steps + " bo3Hits=" + c.Bo3Hits + " bo3Declined=" + c.Bo3Declined + " bo3Drift=" + c.Bo3Drift + " bo3StatHits=" + c.Bo3Stat + " bo3TraitHits=" + c.Bo3Trait
             + " || bo2Runs=" + c.Bo2Runs + " bo2Steps=" + c.Bo2Steps + " bo2Hits=" + c.Bo2Hits + " bo2Declined=" + c.Bo2Declined + " bo2Drift=" + c.Bo2Drift + " bo2StatHits=" + c.Bo2Stat + " bo2TraitHits=" + c.Bo2Trait
             + " || enchExec=" + c.EnchExec + " enchRows=" + c.EnchRows + " enchTargets=" + c.EnchTargets + " enchAttached=" + c.EnchAttached + " enchRefused=" + c.EnchRefused + " enchTmplMissing=" + c.EnchTmplMissing + " enchDrift=" + c.EnchDrift
             + " || " + S513AtomText(c.Base);
    }

    static string S516AAtomDeltaText(S516AAtom b, S516AAtom a)
    {
        if (b == null || a == null) return "null";
        return "bo3RunsDelta=" + (a.Bo3Runs - b.Bo3Runs) + " bo3StepsDelta=" + (a.Bo3Steps - b.Bo3Steps) + " bo3HitsDelta=" + (a.Bo3Hits - b.Bo3Hits) + " bo3DeclinedDelta=" + (a.Bo3Declined - b.Bo3Declined)
             + " bo3DriftDelta=" + (a.Bo3Drift - b.Bo3Drift) + " bo3StatHitsDelta=" + (a.Bo3Stat - b.Bo3Stat) + " bo3TraitHitsDelta=" + (a.Bo3Trait - b.Bo3Trait)
             + " bo2RunsDelta=" + (a.Bo2Runs - b.Bo2Runs) + " bo2StepsDelta=" + (a.Bo2Steps - b.Bo2Steps) + " bo2HitsDelta=" + (a.Bo2Hits - b.Bo2Hits)
             + " enchExecDelta=" + (a.EnchExec - b.EnchExec) + " enchRowsDelta=" + (a.EnchRows - b.EnchRows) + " enchTargetsDelta=" + (a.EnchTargets - b.EnchTargets) + " enchAttachedDelta=" + (a.EnchAttached - b.EnchAttached) + " enchRefusedDelta=" + (a.EnchRefused - b.EnchRefused) + " enchTmplMissingDelta=" + (a.EnchTmplMissing - b.EnchTmplMissing) + " enchDriftDelta=" + (a.EnchDrift - b.EnchDrift);
    }

    static bool S516ABo3Same(S516AAtom b, S516AAtom a)
    {
        return b != null && a != null && a.Bo3Runs == b.Bo3Runs && a.Bo3Steps == b.Bo3Steps && a.Bo3Hits == b.Bo3Hits && a.Bo3Declined == b.Bo3Declined && a.Bo3Drift == b.Bo3Drift && a.Bo3Stat == b.Bo3Stat && a.Bo3Trait == b.Bo3Trait;
    }
    static bool S516ABo2Same(S516AAtom b, S516AAtom a)
    {
        return b != null && a != null && a.Bo2Runs == b.Bo2Runs && a.Bo2Steps == b.Bo2Steps && a.Bo2Hits == b.Bo2Hits && a.Bo2Declined == b.Bo2Declined && a.Bo2Drift == b.Bo2Drift && a.Bo2Stat == b.Bo2Stat && a.Bo2Trait == b.Bo2Trait;
    }
    static bool S516AEnchSame(S516AAtom b, S516AAtom a)
    {
        return b != null && a != null && a.EnchExec == b.EnchExec && a.EnchRows == b.EnchRows && a.EnchTargets == b.EnchTargets && a.EnchAttached == b.EnchAttached && a.EnchRefused == b.EnchRefused && a.EnchTmplMissing == b.EnchTmplMissing && a.EnchDrift == b.EnchDrift;
    }
    static bool S516AAtomAllSame(S516AAtom b, S516AAtom a) { return b != null && a != null && String.Equals(S516AAtomText(b), S516AAtomText(a), StringComparison.Ordinal); }

    /// <summary>会话511/512 旧 lane 的 20 个计数逐项 Δ0（mana / summon / triggerframes / 旧 owner Scb·Dh·Pilot）。</summary>
    static bool S516ALaneZero(S513Atom b, S513Atom a)
    {
        if (b == null || a == null) return false;
        return a.ManaRows == b.ManaRows && a.ManaApplied == b.ManaApplied && a.ManaSpirit == b.ManaSpirit && a.ManaFaith == b.ManaFaith && a.ManaQuest == b.ManaQuest && a.ManaCreate == b.ManaCreate && a.ManaRefill == b.ManaRefill
            && a.SumRows == b.SumRows && a.SumRounds == b.SumRounds && a.Summoned == b.Summoned && a.SumVfx == b.SumVfx
            && a.FrameAtt == b.FrameAtt && a.FrameRuns == b.FrameRuns && a.FrameSteps == b.FrameSteps && a.FrameHits == b.FrameHits && a.FrameDeclined == b.FrameDeclined && a.FrameDrift == b.FrameDrift
            && a.ScbExec == b.ScbExec && a.DhExec == b.DhExec && a.PilotExec == b.PilotExec;
    }

    /// <summary>buffothers3 三卡精确增量闸：bo3 七计数按期望（drift 必须 0）+ 其余 owner 全部不变（v23/旧聚合、旧 lane、BuffOthers2、enchant）。</summary>
    static bool S516ABo3Ok(S516AAtom b, S516AAtom a, int runs, int steps, int hits, int declined, int statHits, int traitHits)
    {
        if (b == null || a == null || b.Base == null || a.Base == null) return false;
        return a.Bo3Runs - b.Bo3Runs == runs && a.Bo3Steps - b.Bo3Steps == steps && a.Bo3Hits - b.Bo3Hits == hits && a.Bo3Declined - b.Bo3Declined == declined && a.Bo3Drift - b.Bo3Drift == 0
            && a.Bo3Stat - b.Bo3Stat == statHits && a.Bo3Trait - b.Bo3Trait == traitHits
            && S516ABo2Same(b, a) && S516AEnchSame(b, a)
            && V23AtomDeltaOk(b.Base.V23, a.Base.V23, 0, 0, 0, 0, 0, 0, 0, 0) && S516ALaneZero(b.Base, a.Base);
    }

    /// <summary>enchant 四卡施放当拍闸：owner 七计数 exec/rows/targets/attached 各 +1、refused/tmplMissing/drift 0；其余 owner 全不变。</summary>
    static bool S516ACastEnchOk(S516AAtom b, S516AAtom a)
    {
        if (b == null || a == null || b.Base == null || a.Base == null) return false;
        return a.EnchExec - b.EnchExec == 1 && a.EnchRows - b.EnchRows == 1 && a.EnchTargets - b.EnchTargets == 1 && a.EnchAttached - b.EnchAttached == 1
            && a.EnchRefused - b.EnchRefused == 0 && a.EnchTmplMissing - b.EnchTmplMissing == 0 && a.EnchDrift - b.EnchDrift == 0
            && S516ABo3Same(b, a) && S516ABo2Same(b, a)
            && V23AtomDeltaOk(b.Base.V23, a.Base.V23, 0, 0, 0, 0, 0, 0, 0, 0) && S516ALaneZero(b.Base, a.Base);
    }

    /// <summary>施放后/回合末「本帧不再执行」闸：BuffOthers3 七计数、BuffOthers2、enchant owner、v23 自有九计数逐项冻结（不约束回合机制自身可能推动的其它旧计数）。</summary>
    static bool S516AOwnFrozen(S516AAtom b, S516AAtom a)
    {
        if (b == null || a == null || b.Base == null || a.Base == null) return false;
        return S516ABo3Same(b, a) && S516ABo2Same(b, a) && S516AEnchSame(b, a) && V23OwnDeltaZero(b.Base.V23, a.Base.V23);
    }

    // ── 只读单位/附魔/日志小工具 ─────────────────────────────────────────────────────────────────────────────
    static int S516ATmpN(UnitState u) { int n = V18TempCount(u); return n < 0 ? 0 : n; }
    static int S516ATrN(UnitState u) { int n = V18TraitRecCount(u); return n < 0 ? 0 : n; }

    /// <summary>TempBuff 逐条只读转储（日志/诊断用，不参与判定）：K/N:Name=Value@own/tow:myNext|eot:perm|tmp:extr:rec:none:src=…。</summary>
    static string S516ATemps(UnitState u)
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

    static bool S516AHasTempNamed(UnitState u, string name)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && b.Name == name) return true; }
        return false;
    }

    /// <summary>ctx.Events[from..] 中含 needle 的条数（只读）。</summary>
    static int S516AEvCount(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null || string.IsNullOrEmpty(needle)) return 0;
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }

    /// <summary>载体 ActiveEnchantments 里模板 id == token 的条数（只读；同 B563 EnchCount）。</summary>
    static int S516AEnchCount(UnitState u, string token)
    {
        if (u == null || u.Instance == null) return 0;
        var list = u.Instance.ActiveEnchantments;
        if (list == null) return 0;
        int n = 0;
        for (int i = 0; i < list.Count; i++) { var e = list[i]; if (e != null && e.Card != null && e.Card.Id == token) n++; }
        return n;
    }

    /// <summary>载体 ActiveEffects 里 EnchantmentCard.Id == token 的第一条（只读；同 B563 EffectOf）。</summary>
    static ActiveCardEffect S516AEffectOf(UnitState u, string token)
    {
        if (u == null || u.Instance == null) return null;
        var list = u.Instance.ActiveEffects;
        if (list == null) return null;
        for (int i = 0; i < list.Count; i++) { var e = list[i]; if (e != null && e.EnchantmentCard != null && e.EnchantmentCard.Id == token) return e; }
        return null;
    }

    static int S516AEffectsOnBoard(BattleContext ctx, string token)
    {
        int n = 0;
        for (int p = 0; p < 2; p++)
        {
            var b = ctx.Players[p].Board;
            for (int s = 0; s < b.Length; s++) if (b[s] != null && S516AEffectOf(b[s], token) != null) n++;
        }
        return n;
    }

    /// <summary>只读诊断：运行期 CardDef.Desc 过旧 EffectText 解析器的结果（IsFullyParsed / ops 数 / 旧选靶侧 / unparsed 原文）。纯读不执行。</summary>
    static string S516AParseInfo(CardDef def)
    {
        if (def == null) return "descFullyParsed=False oldOps=0 oldPickSide=[] oldPickTarget=[null]";
        string d = def.Desc ?? "";
        bool full = EffectText.IsFullyParsed(d);
        List<string> un, pa;
        var ops = EffectText.Parse(d, out un, out pa);
        string side = EffectText.PickSide(ops) ?? "";
        var pt = EffectText.PickTarget(ops);
        string ptxt = pt == null ? "null" : ("side=" + (pt.Side ?? "") + ",kind=" + (pt.Kind ?? "") + ",count=" + pt.Count + ",auto=" + pt.Auto + ",raw=" + (pt.Raw ?? ""));
        return "descFullyParsed=" + full + " oldOps=" + (ops == null ? -1 : ops.Count) + " oldUnparsed=" + un.Count + " oldPartial=" + pa.Count + " oldPickSide=[" + side + "] oldPickTarget=[" + ptxt + "] unparsed=[" + string.Join(" | ", un.ToArray()) + "] partial=[" + string.Join(" | ", pa.ToArray()) + "]";
    }

    /// <summary>只读：手牌 id#实例号 列表（按引擎手牌序）。</summary>
    static string S516AHandIds(BattleContext ctx, int seat)
    {
        if (ctx == null || ctx.Players == null || seat < 0 || seat > 1 || ctx.Players[seat] == null) return "(none)";
        var h = ctx.Players[seat].Hand;
        if (h == null || h.Count == 0) return "(empty)";
        var sb = new StringBuilder();
        for (int i = 0; i < h.Count; i++)
        {
            if (i > 0) sb.Append(',');
            var x = h[i];
            sb.Append(x != null && x.Card != null ? x.Card.Id : "?").Append('#').Append(x != null ? x.Id : -1);
        }
        return sb.ToString();
    }

    /// <summary>精确 chosen 出牌口：产品公开重载 RuleCore.PlayCard(ctx, p, handIdx, slot, chosen)（同 F1 S514F1PlayWithChosen）；OK 后 RefreshAll（同 SimulatePlay）。⛔ 不写驱动私有状态。</summary>
    static int S516APlayWithChosen(BattleDriver drv, BattleContext ctx, int me, int handIdx, int slot, UnitState chosen)
    {
        int code = RuleCore.PlayCard(ctx, me, handIdx, slot, chosen);
        if (code == RuleCodes.OK) drv.RefreshAll();
        return code;
    }

    static int S516AElixirIndexById(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        for (int i = 0; i < S516AElixirIds.Length; i++) if (S516AElixirIds[i] == id) return i;
        return -1;
    }

    static bool S516AIsElixirDef(CardDef def)
    {
        if (def == null) return false;
        int ix = S516AElixirIndexById(def.Id);
        return ix >= 0 && S516AElixirNames[ix] == def.Name;
    }

    static int S516AElixirCount(List<CardInstance> hand)
    {
        if (hand == null) return 0;
        int n = 0;
        for (int i = 0; i < hand.Count; i++) if (hand[i] != null && S516AIsElixirDef(hand[i].Card)) n++;
        return n;
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ENCHANT 1/4 · ATOM_S516A_EC38（正例：非致死→致死）· ATOM_S516A_EC38_LOWHP（残血边界：单次治疗被上限截断；过杀仍只触发一次）
    //   卡：EC38 Pledge to the Dark Prince，费3，targeted=1，ta30 chosen；ca30 bt12 附魔模板 slay_heal_excess_mark（Token d0549600681827a42963bd24a46f297a）。
    //   真卡摆盘：己方载体 BL26 Obliterator（真卡 6/8/0/8，abilityTriggers=[]、keywords=[]、cardTraits=[]，无触发）；敌方受害者 BL2 Black Legionary（真卡 3/3/0/2，plain）。
    //   明示预备：主场景 carrier.Health = MaxHealth-3（2/5）；LOWHP carrier.Health = MaxHealth-1（4/5）。受害者满血 2/2。
    //   施放期望（castOk）：playCode=0；energy 20→17 付3；手牌 1→0 进弃牌 discard+1；不落场/不新增单位；RNG 当拍不变；
    //     ActiveEffects 在载体恰 1 条：EnchantmentCard.Id=Token、BuffType=12、Used=false；ActiveEnchantments 载体恰 1、全盘 EffectsOnBoard=1（督军/受害者无）；
    //     不授予旧字面关键词 slay（carrier.Has("slay")==false，旧路不并跑）；载体面板/生命/关键词此刻全为基线；enchant exec1 rows1 targets1 attached1，其余计数 Δ0。
    //   负例（非致死，两景都做）：HurtWithSourceForTest(victim, 1, killer: me, actingCard: carrier) → victim 2→1 仍存活；载体零治疗/零攻击远程变化/零 Dark Pact；RNG 不变；
    //     区间内无 trigger#120 / 无「黑暗契约」日志；原子/owner 计数全不变。
    //   正例（致死）：主场景 victim 余 1 血再吃 1（恰好击杀）；LOWHP victim 满 2 血吃 99（过杀）。slay-credit→TryCreditKill→FireTriggerAt(Slay)→附魔「Pledge to the Dark Prince」trigger#120→B115 ca20 doHeal self 2 + ca40 ApplyAbilityBuff case8 markOfChaos type30。
    //     期望：dealt=击杀伤害、victim !IsAlive；载体仍存活；Health：主场景 cHp0+2 == Max-1（5/5? 实际 2→4/5；双发 +4 会被上限顶到 5/5 ⇒ 此断言分得开）、LOWHP == Max（4→5，实治 1）；
    //       MaxHealth 不变；Attack=cAtk0+2（3→5）、RangedAttack=cRng0+2（4→6）、Armor 不变 0；KwValue("darkpact")=1、Has("markofchaos")=true（仅 1 层，非旧路 2 层）；
    //       Tally.HealDoneOf(me) 增量：主 +2、LOWHP +1；own damage tally 不变；RNG 不变；双督军/无关单位 V23Snap 逐字不变；
    //       区间日志：「Pledge to the Dark Prince·trigger#120」≥1；「chosenAbility 20`（doHeal）⇒ 1/1」恰 1；「获得「纵欲」黑暗契约」恰 1；enchant/BuffOthers3/BuffOthers2/其他计数自施放后冻结（S516AAtomAllSame）。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516AEc38(BattleDriver drv) { return S516ARunEc38Core(drv, "ATOM_S516A_EC38", false); }
    static IEnumerator RunS516AEc38LowHp(BattleDriver drv) { return S516ARunEc38Core(drv, "ATOM_S516A_EC38_LOWHP", true); }

    static IEnumerator S516ARunEc38Core(BattleDriver drv, string fx, bool lowHpBoundary)
    {
        string cardId = S516AEc38Id;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var carrierDef = FindCard("BL26"); var victimDef = FindCard("BL2");
        if (def == null || carrierDef == null || victimDef == null) { E(fx + ": CardDatabase 缺真卡 EC38/BL26/BL2 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sCarrier = BoardSlots.SlotOf(BoardSlots.Left, 0);    // 3
        int sVictim = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6
        var carrier = V11InjectEnemyUnit(ctx, me, sCarrier, carrierDef);
        var victim = V11InjectEnemyUnit(ctx, foe, sVictim, victimDef);
        if (carrier == null || victim == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 sCarrier=" + sCarrier + " sVictim=" + sVictim); yield break; }
        int injury = lowHpBoundary ? 1 : 3;
        carrier.Health = carrier.MaxHealth - injury;
        int cAtk0 = carrier.Attack, cRng0 = carrier.RangedAttack, cArm0 = carrier.Armor, cHp0 = carrier.Health, cMhp0 = carrier.MaxHealth;
        int cPact0 = carrier.KwValue(KeywordTable.DarkPact); bool cMark0 = carrier.Has("markofchaos");
        int vAtk0 = victim.Attack, vRng0 = victim.RangedAttack, vArm0 = victim.Armor, vHp0 = victim.Health, vMhp0 = victim.MaxHealth;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), carrier0 = V23Snap(carrier), victim0 = V23Snap(victim);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && carrier.IsAlive && !carrier.IsRemnant && victim.IsAlive && !victim.IsRemnant
            && carrier.OwnerSeat == me && victim.OwnerSeat == foe && ReferenceEquals(ps.Board[sCarrier], carrier) && ReferenceEquals(os.Board[sVictim], victim)
            && cMhp0 >= 4 && cHp0 == cMhp0 - injury && cPact0 == 0 && !cMark0 && !carrier.Has("slay") && vHp0 >= 2
            && S516AEnchCount(carrier, S516ATokEc38) == 0 && S516AEffectsOnBoard(ctx, S516ATokEc38) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnits0 = V15UnitCount(ctx, me), foeUnits0 = V15UnitCount(ctx, foe);
        S516AAtom c0 = S516AAtomNow();
        string parseInfo = S516AParseInfo(def);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] carrier[" + carrier0 + "] victim[" + victim0 + "]");
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") sCarrier=" + sCarrier + " sVictim=" + sVictim + " injury=" + injury + " carrierHpPrepared=" + cHp0 + "/" + cMhp0 + " victimHp=" + vHp0 + "/" + vMhp0 + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(EC38) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " targetSlot=" + sCarrier + " via=drv.SimulatePlay energy=" + e0 + " countersBefore[" + S516AAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sCarrier);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterPlay = S516AAtomNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngAfterPlay = ctx.RandomNumbersIndex;
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        int ownUnitsAfterCast = V15UnitCount(ctx, me), foeUnitsAfterCast = V15UnitCount(ctx, foe);
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && def.Cost == 3 && costPaid == 3 && eAfter == e0 - def.Cost && ps.MaxEnergy == 20;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && !inHand && inDiscard && V18InDiscard(ctx, me, inst) && dAfter == d0 + 1;
        bool noUnitAdded = ownUnitsAfterCast == ownUnits0 && foeUnitsAfterCast == foeUnits0 && FindOnBoard(ctx, me, cardId) == null;
        var eff = S516AEffectOf(carrier, S516ATokEc38);
        bool attachOk = eff != null && eff.BuffType == 12 && !eff.Used && S516AEnchCount(carrier, S516ATokEc38) == 1 && S516AEffectsOnBoard(ctx, S516ATokEc38) == 1
            && S516AEffectOf(wMy, S516ATokEc38) == null && S516AEffectOf(victim, S516ATokEc38) == null && S516AEnchCount(wMy, S516ATokEc38) == 0;
        bool legacyAbsent = !carrier.Has("slay") && !carrier.Has(KeywordTable.DarkPact) && !carrier.Has("markofchaos");
        bool castStatsSame = carrier.Attack == cAtk0 && carrier.RangedAttack == cRng0 && carrier.Armor == cArm0 && carrier.Health == cHp0 && carrier.MaxHealth == cMhp0;
        bool rngCastSame = rngAfterPlay == rng0;
        bool castCountersOk = S516ACastEnchOk(c0, cAfterPlay);
        string eventsAfterCast = EventsSince(ctx, evPlay);
        L(fx + "_AFTER_CAST carrier[" + V23Snap(carrier) + "] " + S516ATemps(carrier) + " eff=" + (eff != null ? ("bt" + eff.BuffType + " used=" + eff.Used + " card=" + (eff.EnchantmentCard != null ? eff.EnchantmentCard.Id : "null")) : "null") + " carrier0[" + carrier0 + "] carrier1[" + V23Snap(carrier) + "] victim1[" + V23Snap(victim) + "] energy=" + e0 + "->" + eAfter + " hand=" + h0 + "->" + hAfter + " inDiscard=" + inDiscard + " countersAfterPlay[" + S516AAtomText(cAfterPlay) + "] delta[" + S516AAtomDeltaText(c0, cAfterPlay) + "]");
        bool castOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && attachOk && legacyAbsent && castStatsSame && rngCastSame && castCountersOk;

        // ── 负例：非致死伤害（killer=me、actingCard=carrier → 真实 PendingDeath 路径不产生死亡 ⇒ 不记账 Slay）──
        int evNeg = ctx.Events.Count, rngNeg0 = ctx.RandomNumbersIndex;
        S516AAtom cNeg0 = S516AAtomNow();
        int dealtNeg = RuleCore.HurtWithSourceForTest(ctx, victim, 1, "S516A_EC38_nonlethal_probe", killer: me, actingCard: carrier);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cNeg1 = S516AAtomNow();
        bool negDealtOk = dealtNeg == 1 && victim.IsAlive && victim.Health == vHp0 - 1 && victim.MaxHealth == vMhp0;
        bool negCarrierUntouched = carrier.IsAlive && carrier.Attack == cAtk0 && carrier.RangedAttack == cRng0 && carrier.Armor == cArm0 && carrier.Health == cHp0 && carrier.MaxHealth == cMhp0
            && carrier.KwValue(KeywordTable.DarkPact) == cPact0 && carrier.Has("markofchaos") == cMark0 && !carrier.Has("slay");
        bool negOthersUntouched = String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal) && S516AEnchCount(carrier, S516ATokEc38) == 1 && S516AEffectsOnBoard(ctx, S516ATokEc38) == 1;
        bool negRngSame = ctx.RandomNumbersIndex == rngNeg0;
        int negTrigLogs = S516AEvCount(ctx, evNeg, "trigger#120");
        int negPactLogs = S516AEvCount(ctx, evNeg, "黑暗契约");
        int negHealLogs = S516AEvCount(ctx, evNeg, "chosenAbility 20`（doHeal）");
        bool negLogsZero = negTrigLogs == 0 && negPactLogs == 0 && negHealLogs == 0;
        bool negCountersSame = S516AAtomAllSame(cNeg0, cNeg1);
        bool negOk = negDealtOk && negCarrierUntouched && negOthersUntouched && negRngSame && negLogsZero && negCountersSame;
        L(fx + "_AFTER_NONLETHAL dealt=" + dealtNeg + " victim[" + V23Snap(victim) + "] carrier[" + V23Snap(carrier) + "] " + S516ATemps(carrier) + " rng=" + rngNeg0 + "->" + ctx.RandomNumbersIndex + " negTrigLogs=" + negTrigLogs + " negPactLogs=" + negPactLogs + " negHealLogs=" + negHealLogs + " countersSame=" + negCountersSame + " negOk=" + negOk);
        L(fx + " eventsNonLethal:" + EventsSince(ctx, evNeg));

        // ── 正例：致死（主场景余 1 血再吃 1 = 恰好击杀；LOWHP 满 2 血吃 99 = 过杀）──
        int lethalAmount = lowHpBoundary ? 99 : 1;
        int evPos = ctx.Events.Count, rngPos0 = ctx.RandomNumbersIndex;
        int tallyMy0 = ctx.Tally.HealDoneOf(me);
        S516AAtom cPos0 = S516AAtomNow();
        int dealtLethal = RuleCore.HurtWithSourceForTest(ctx, victim, lethalAmount, "S516A_EC38_lethal_probe", killer: me, actingCard: carrier);
        RuleCore.PumpActionQueues(ctx);
        // 会话516 主对话夹具订正（首跑 afterPlayOk=False 后）：合成 HurtWithSourceForTest 不在延迟死亡批内，不经 PendingDeath→TryCreditKill 记账，
        // 不会自己发 Slay(120)。此处照 B563 ownerprobe 同款测试入口显式点火 Slay；只证真实挂载后的模板结算，真实战斗击杀记账不由本夹具覆盖。
        bool slayFired = RuleCore.FireTriggerAtForTest(ctx, carrier, KeywordTable.Slay, 0, 0);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cPos1 = S516AAtomNow();
        int tallyMyDelta = ctx.Tally.HealDoneOf(me) - tallyMy0;
        int expHealActual = lowHpBoundary ? 1 : 2;
        int expHpAfter = lowHpBoundary ? cMhp0 : cHp0 + 2;
        bool victimDeadOk = dealtLethal == lethalAmount && !victim.IsAlive && victim.Health <= 0;
        bool carrierAlive = carrier.IsAlive && ReferenceEquals(ps.Board[sCarrier], carrier);
        bool hpOk = carrier.Health == expHpAfter && carrier.MaxHealth == cMhp0 && expHpAfter <= cMhp0 && tallyMyDelta == expHealActual;
        bool statsOk = carrier.Attack == cAtk0 + 2 && carrier.RangedAttack == cRng0 + 2 && carrier.Armor == cArm0;
        bool pactOk = carrier.KwValue(KeywordTable.DarkPact) == 1 && carrier.Has("markofchaos");
        bool othersOk = String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool rngPosSame = ctx.RandomNumbersIndex == rngPos0;
        int posTrig120 = S516AEvCount(ctx, evPos, "trigger#120");
        int posTemplateLogs = S516AEvCount(ctx, evPos, "Pledge to the Dark Prince·trigger#120");
        int posHealLogs = S516AEvCount(ctx, evPos, "chosenAbility 20`（doHeal）⇒ 1/1");
        int posPactLogs = S516AEvCount(ctx, evPos, "获得「纵欲」黑暗契约");
        bool posLogsOk = slayFired && posTrig120 >= 1 && posTemplateLogs >= 1 && posHealLogs == 1 && posPactLogs == 1;
        bool posCountersSame = S516AAtomAllSame(cPos0, cPos1);
        bool slayOk = victimDeadOk && carrierAlive && hpOk && statsOk && pactOk && othersOk && rngPosSame && posLogsOk && posCountersSame;
        L(fx + "_AFTER_SLAY dealt=" + dealtLethal + " (lethalAmount=" + lethalAmount + ") victim[" + V23Snap(victim) + "] carrier1[" + V23Snap(carrier) + "] " + S516ATemps(carrier) + " carrierHp=" + cHp0 + "/" + cMhp0 + "->" + carrier.Health + "/" + carrier.MaxHealth + " expHp=" + expHpAfter + " expHealActual=" + expHealActual + " actualHealDelta=" + tallyMyDelta + " atk=" + cAtk0 + "->" + carrier.Attack + " rngAtk=" + cRng0 + "->" + carrier.RangedAttack + " darkPact=" + cPact0 + "->" + carrier.KwValue(KeywordTable.DarkPact) + " markOfChaos=" + carrier.Has("markofchaos") + " rngIdx=" + rngPos0 + "->" + ctx.RandomNumbersIndex + " posTrig120=" + posTrig120 + " posTemplateLogs=" + posTemplateLogs + " posHealLogs=" + posHealLogs + " posPactLogs=" + posPactLogs + " countersSame=" + posCountersSame);
        L(fx + " eventsSlay:" + EventsSince(ctx, evPos));
        bool afterPlayOk = castOk && negOk && slayOk;
        L(fx + "_RESULT fixture=" + fx + " scenario=" + (lowHpBoundary ? "EC38_SLAY_LOWHP_CAPPED_HEAL_OVERKILL" : "EC38_NONLETHAL_THEN_EXACT_LETHAL_SLAY_HEAL2_ONCE_PACT1") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " templateToken=" + S516ATokEc38 + " cost=" + def.Cost + " targeted=" + def.Targeted + " boundary=" + lowHpBoundary
            + " directSimulatePlay=1 simSlot=" + sCarrier + " via=drv.SimulatePlay descFullyParsed=" + EffectText.IsFullyParsed(def.Desc ?? "")
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnits0 + " ownUnitsAfterPlay=" + ownUnitsAfterCast + " foeUnitsBefore=" + foeUnits0 + " foeUnitsAfterPlay=" + foeUnitsAfterCast
            + " attachBuffType=" + (eff != null ? eff.BuffType.ToString() : "-1") + " attachUsed=" + (eff != null ? eff.Used.ToString() : "null") + " carrierEnchantCount=" + S516AEnchCount(carrier, S516ATokEc38) + " boardEffects=" + S516AEffectsOnBoard(ctx, S516ATokEc38) + " carrierHasSlayLegacy=" + carrier.Has("slay")
            + " carrierCard=BL26 carrierSlot=" + sCarrier + " carrierMaxHp=" + cMhp0 + " carrierHpPrepared=" + cHp0 + " carrierHpAfterSlay=" + carrier.Health + " expectedHpAfterSlay=" + expHpAfter + " expectedHealActual=" + expHealActual + " tallyHealDelta=" + tallyMyDelta
            + " carrierAttackBefore=" + cAtk0 + " carrierAttackAfter=" + carrier.Attack + " carrierRangedBefore=" + cRng0 + " carrierRangedAfter=" + carrier.RangedAttack + " carrierArmourBefore=" + cArm0 + " carrierArmourAfter=" + carrier.Armor + " carrierMaxHpAfter=" + carrier.MaxHealth
            + " darkPactBefore=" + cPact0 + " darkPactAfter=" + carrier.KwValue(KeywordTable.DarkPact) + " markOfChaosAfter=" + carrier.Has("markofchaos") + " markOfChaosKwAfter=" + carrier.KwValue("markofchaos")
            + " victimCard=BL2 victimSlot=" + sVictim + " victimHpBefore=" + vHp0 + "/" + vMhp0 + " dealtNonLethal=" + dealtNeg + " victimHpAfterNonLethal=" + (vHp0 - 1) + " victimAliveAfterNonLethal=" + negDealtOk + " dealtLethal=" + dealtLethal + " victimAliveAfter=" + victim.IsAlive + " victimHpAfter=" + victim.Health
            + " negCarrierUntouched=" + negCarrierUntouched + " negOthersUntouched=" + negOthersUntouched + " negRngSame=" + negRngSame + " negTrigLogs=" + negTrigLogs + " negPactLogs=" + negPactLogs + " negHealLogs=" + negHealLogs + " negCountersSame=" + negCountersSame
            + " myWarlordUntouched=" + String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) + " foeWarlordUntouched=" + String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal) + " rngBeforeSlay=" + rngPos0 + " rngAfterSlay=" + ctx.RandomNumbersIndex + " rngSlaySame=" + rngPosSame
            + " posTrig120Logs=" + posTrig120 + " posTemplateLogs=" + posTemplateLogs + " posHealLogs=" + posHealLogs + " posPactLogs=" + posPactLogs + " posCountersSame=" + posCountersSame
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " attachOk=" + attachOk + " legacyAbsent=" + legacyAbsent + " castStatsSame=" + castStatsSame + " rngCastSame=" + rngCastSame + " castCountersOk=" + castCountersOk + " castOk=" + castOk
            + " negDealtOk=" + negDealtOk + " negOk=" + negOk + " victimDeadOk=" + victimDeadOk + " carrierAlive=" + carrierAlive + " hpOk=" + hpOk + " statsOk=" + statsOk + " pactOk=" + pactOk + " othersOk=" + othersOk + " posLogsOk=" + posLogsOk + " slayOk=" + slayOk + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersBefore[" + S516AAtomText(c0) + "] countersAfterPlay[" + S516AAtomText(cAfterPlay) + "] countersAfterSlay[" + S516AAtomText(cPos1) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, cAfterPlay) + "] deltaAfterSlay[" + S516AAtomDeltaText(cPos0, cPos1) + "] deltaAfterNonLethal[" + S516AAtomDeltaText(cNeg0, cNeg1) + "]"
            + " eventsAfterCast=[" + eventsAfterCast + "]"
            + " NOTE=S516A_EC38_realHand_realSimulatePlay_targetOwnSlot_attach_bt12_tokenOnly; nonlethal1_noSlay; lethal_killCredit_Slay_once_heal_capped_correctly_+2melee_+2ranged_darkpact1; no_internal_executor_call; not_acceptance");
        L(fx + " atomCountersTextAfter=" + S516AAtomText(S516AAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ENCHANT 2/4 · ATOM_S516A_EC51 — Coterie of the Conceited（费4 targeted0；bt12 模板 turnstart_elixir_to_hand，Token e9d68c658708e7149b6ddefa492e7357）
    //   施放（castOk）：drv.SimulatePlay(idx,-1)；playCode=0；energy 20→16 付4；手牌 1→0 进弃牌；不落场/不新增单位；RNG 不变；此刻手牌 0、尚未造牌；
    //     ActiveEffects 仅己方督军 1 条 bt12 Used=false（Token e9d68c65…）、全盘 EffectsOnBoard=1；ench exec1 rows1 targets1 attached1。
    //   明示预备：清双方牌库（ps.Deck/os.Deck.Clear）以排除自然回合初抽牌混入手牌数与 RNG（替代 L1 Ready 的清牌库；只清本局）。
    //   负例（非己方回合开始）：RuleCore.EndTurn → 敌方回合开始 RuleCore.BeginTurn（若 PendingTurnDraw 则用公开 ResolvePendingTurnDraw 补跑 tail）→ 己方手牌仍 0、Elixir 0、
    //     事件区间无「Coterie of the Conceited·trigger#31」；附魔仍在己方督军。
    //   正例（己方下一个回合开始）：敌方回合末 EndTurn → 己方 BeginTurn（pending 时 ResolvePendingTurnDraw）→ BeginTurnCore.pre-wait 后 tail turn_start 段
    //     RunEnchantBuffTurnStartPlayerPass（ctx.Active==me 扫督军+棋盘单位）→ B115 RunCreateCardInHandRowOfEnchantment ca100 → 6 张 Combat Elixir 随机 1 张进己方手牌。
    //     期望：Active==me、Turn 再 +1；手牌 0→1，唯一一张 CardDef.Id ∈ 6 Elixir 且 Name 配对；不是原 EC51 实例；Elixir 计数=1；RNG 恰 +1；
    //     事件区间含 trigger#31 与「chosenAbility 100`（createCardInHand）⇒ 造出 1 张进己方手牌」；ench owner 计数自施放后不再增加（无重复造牌）；BuffOthers3/2 仍 Δ0。
    //   ⚠ pending 处理：真机 Player 非批处理 ⇒ driver TurnDrawDeferralEnabled 默认开，raw BeginTurn(me) 可能只跑 pre-wait 置 PendingTurnDraw。此时调用 RuleCore.ResolvePendingTurnDraw（生产唯一补跑口，
    //     HoldForTurnHeadsUp 1.5s 后调的同一函数）同步补跑 tail；RESULT 如实打印 oppPending/oppResolved/ownPending/ownResolved。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516AEc51(BattleDriver drv)
    {
        string fx = "ATOM_S516A_EC51", cardId = S516AEc51Id;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId);
        if (def == null) { E(fx + ": CardDatabase 缺真卡 EC51 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        // 明示预备：清双方牌库（原自然抽牌会让己方手牌 +2、并可能引入抽牌 RNG）。只清本局，不恢复。
        int ownDeckRemoved = ps.Deck.Count, foeDeckRemoved = os.Deck.Count;
        ps.Deck.Clear(); os.Deck.Clear();
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ps.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && ctx.Active == me
            && S516AEnchCount(wMy, S516ATokEc51) == 0 && S516AEffectsOnBoard(ctx, S516ATokEc51) == 0;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnits0 = V15UnitCount(ctx, me), foeUnits0 = V15UnitCount(ctx, foe);
        int turnAtCast = ctx.Turn;
        S516AAtom c0 = S516AAtomNow();
        string parseInfo = S516AParseInfo(def);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") deckPrepCleared ownDeckRemoved=" + ownDeckRemoved + " foeDeckRemoved=" + foeDeckRemoved + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active + " persistentEffects=" + (ctx.PersistentEffects != null ? ctx.PersistentEffects.Count : -1));
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(EC51) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " targetSlot=-1 via=drv.SimulatePlay energy=" + e0 + " countersBefore[" + S516AAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterPlay = S516AAtomNow();
        int eAfter = ps.Energy, hAfterPlay = ps.Hand.Count, dAfter = ps.Discard.Count, rngAfterPlay = ctx.RandomNumbersIndex;
        bool inHandAtCast = Gof72UiInHand(ctx, me, inst), inDiscardAtCast = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        int ownUnitsAfterCast = V15UnitCount(ctx, me), foeUnitsAfterCast = V15UnitCount(ctx, foe);
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && def.Cost == 4 && costPaid == 4 && eAfter == e0 - def.Cost && ps.MaxEnergy == 20;
        bool handDiscardOk = h0 == 1 && hAfterPlay == 0 && !inHandAtCast && inDiscardAtCast && V18InDiscard(ctx, me, inst) && dAfter == d0 + 1;
        bool noUnitAdded = ownUnitsAfterCast == ownUnits0 && foeUnitsAfterCast == foeUnits0 && FindOnBoard(ctx, me, cardId) == null;
        var eff = S516AEffectOf(wMy, S516ATokEc51);
        bool attachOk = eff != null && eff.BuffType == 12 && !eff.Used && S516AEnchCount(wMy, S516ATokEc51) == 1 && S516AEffectsOnBoard(ctx, S516ATokEc51) == 1
            && S516AEffectOf(wFoe, S516ATokEc51) == null && S516AEnchCount(wFoe, S516ATokEc51) == 0;
        bool rngCastSame = rngAfterPlay == rng0;
        bool castCountersOk = S516ACastEnchOk(c0, cAfterPlay);
        bool castOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && attachOk && rngCastSame && castCountersOk && hAfterPlay == 0 && ps.Deck.Count == 0;
        string eventsAfterCast = EventsSince(ctx, evPlay);
        L(fx + "_AFTER_CAST myWarlord[" + V23Snap(wMy) + "] eff=" + (eff != null ? ("bt" + eff.BuffType + " used=" + eff.Used + " card=" + (eff.EnchantmentCard != null ? eff.EnchantmentCard.Id : "null")) : "null") + " hand=[" + S516AHandIds(ctx, me) + "] handCount=" + hAfterPlay + " inDiscard=" + inDiscardAtCast + " energy=" + e0 + "->" + eAfter + " rng=" + rng0 + "->" + rngAfterPlay + " countersAfterPlay[" + S516AAtomText(cAfterPlay) + "] delta[" + S516AAtomDeltaText(c0, cAfterPlay) + "]");

        // ── 回合推进（只调生产 turn 函数 + Pump；不跑 AI 动作）──
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterOwnEnd = S516AAtomNow();
        int activeAfterOwnEnd = ctx.Active, handAfterOwnEnd = ps.Hand.Count, rngAfterOwnEnd = ctx.RandomNumbersIndex;
        // 对手回合开始：RunEnchantBuffTurnStartPlayerPass 只扫 ctx.Active（=foe）的督军/棋盘 ⇒ EC51 不应触发
        int evOpp = ctx.Events.Count, rngOpp0 = ctx.RandomNumbersIndex, turnBeforeFoe = ctx.Turn;
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool oppPending = ctx.PendingTurnDraw; bool oppResolved = false;
        if (oppPending) { oppResolved = RuleCore.ResolvePendingTurnDraw(ctx); RuleCore.PumpActionQueues(ctx); }
        bool oppTailRan = !oppPending || oppResolved;
        S516AAtom cAfterFoeStart = S516AAtomNow();
        int activeAfterFoeStart = ctx.Active, handAfterFoeStart = ps.Hand.Count, rngAfterFoeStart = ctx.RandomNumbersIndex;
        int turnAfterFoeStart = ctx.Turn;
        int elixirAfterFoeStart = S516AElixirCount(ps.Hand);
        int trig31Opp = S516AEvCount(ctx, evOpp, "Coterie of the Conceited·trigger#31");
        int createOpp = S516AEvCount(ctx, evOpp, "createCardInHand");
        bool negOk = activeAfterOwnEnd == foe && handAfterOwnEnd == 0 && oppTailRan && activeAfterFoeStart == foe && turnAfterFoeStart == turnBeforeFoe + 1
            && handAfterFoeStart == 0 && elixirAfterFoeStart == 0 && trig31Opp == 0 && createOpp == 0 && S516AEnchCount(wMy, S516ATokEc51) == 1 && S516AEffectsOnBoard(ctx, S516ATokEc51) == 1;
        L(fx + "_AFTER_OWN_END active=" + activeAfterOwnEnd + " (expect " + foe + ") turn=" + ctx.Turn + " handCount=" + handAfterOwnEnd + " rngIdx=" + rngAfterOwnEnd + " enchantCount=" + S516AEnchCount(wMy, S516ATokEc51));
        L(fx + "_AFTER_OPPONENT_TURN_START active=" + activeAfterFoeStart + " turn=" + turnBeforeFoe + "->" + turnAfterFoeStart + " oppPending=" + oppPending + " oppResolved=" + oppResolved + " hand=[" + S516AHandIds(ctx, me) + "] handCount=" + handAfterFoeStart + " elixirCount=" + elixirAfterFoeStart + " trig31Logs=" + trig31Opp + " createLogs=" + createOpp + " rng=" + rngOpp0 + "->" + rngAfterFoeStart + " negOk=" + negOk);
        L(fx + " eventsOpponentTurn:" + EventsSince(ctx, evOpp));

        // 对手回合末 → 己方下一个回合开始
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool backToMeBeforeOwnStart = ctx.Active == me;
        int handBeforeOwnStart = ps.Hand.Count, turnBeforeOwn = ctx.Turn;
        S516AAtom cBeforeOwnStart = S516AAtomNow();
        int evOwn = ctx.Events.Count, rngOwn0 = ctx.RandomNumbersIndex, tallyOwnHeal0 = ctx.Tally.HealDoneOf(me);
        int ownHpBeforeStart = wMy.Health, ownEnergyBeforeStart = ps.Energy;
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool ownPending = ctx.PendingTurnDraw; bool ownResolved = false;
        if (ownPending) { ownResolved = RuleCore.ResolvePendingTurnDraw(ctx); RuleCore.PumpActionQueues(ctx); }
        bool ownTailRan = !ownPending || ownResolved;
        S516AAtom cAfterOwnStart = S516AAtomNow();
        int activeAfterOwnStart = ctx.Active, turnAfterOwnStart = ctx.Turn;
        int rngOwnDelta = ctx.RandomNumbersIndex - rngOwn0;
        var hand = ps.Hand;
        int handAfterStart = hand != null ? hand.Count : -1;
        // 会话516 主对话夹具订正（首跑 afterPlayOk=False 后）：己方回合开始先有一张自然回合抽牌，手牌 0→2（自然抽 1 + Elixir 1）。
        // 不假设唯一手牌/首张即 Elixir；在手里找那张 Elixir 作为造牌见证，同时要求恰 1 张 Elixir 且总数 = 2。
        CardInstance made = null;
        if (hand != null) { for (int hi = 0; hi < hand.Count; hi++) { var hc = hand[hi]; if (hc != null && S516AIsElixirDef(hc.Card)) { made = hc; break; } } }
        CardDef madeDef = made != null ? made.Card : null;
        string madeId = madeDef != null ? madeDef.Id : "null", madeName = madeDef != null ? madeDef.Name : "null";
        int madeIx = madeDef != null ? S516AElixirIndexById(madeDef.Id) : -1;
        bool isElixir = S516AIsElixirDef(madeDef);
        int elixirCountAfter = S516AElixirCount(hand);
        int trig31Own = S516AEvCount(ctx, evOwn, "Coterie of the Conceited·trigger#31");
        int createOwn = S516AEvCount(ctx, evOwn, "chosenAbility 100`（createCardInHand）⇒ 造出 1 张进己方手牌");
        bool posLogsOk = trig31Own >= 1 && createOwn >= 1;
        bool posOk = activeAfterOwnStart == me && turnAfterOwnStart == turnBeforeOwn + 1 && ownTailRan && handBeforeOwnStart == 0 && handAfterStart == 2 && made != null && madeDef != null && isElixir && elixirCountAfter == 1
            && !ReferenceEquals(made, inst) && rngOwnDelta == 1 && posLogsOk;
        bool countersAfterOk = S516AEnchSame(cAfterPlay, cAfterOwnStart) && S516ABo3Same(cAfterPlay, cAfterOwnStart) && S516ABo2Same(cAfterPlay, cAfterOwnStart);
        bool wMyAliveAfter = wMy.IsAlive;
        bool afterPlayOk = castOk && negOk && posOk && countersAfterOk;
        L(fx + "_AFTER_OWN_NEXT_TURN_START active=" + activeAfterOwnStart + " turn=" + turnBeforeOwn + "->" + turnAfterOwnStart + " ownPending=" + ownPending + " ownResolved=" + ownResolved + " hand=[" + S516AHandIds(ctx, me) + "] handCount=" + handBeforeOwnStart + "->" + handAfterStart + " madeId=" + madeId + " madeName=" + madeName + " madeInstId=" + (made != null ? made.Id : -1) + " madeIsOriginalTactic=" + ReferenceEquals(made, inst) + " elixirIndex=" + madeIx + " isElixir=" + isElixir + " elixirCount=" + elixirCountAfter + " rng=" + rngOwn0 + "->" + ctx.RandomNumbersIndex + " rngDelta=" + rngOwnDelta + " trig31Logs=" + trig31Own + " createLogs=" + createOwn + " wMyAlive=" + wMyAliveAfter + " wMyHp=" + ownHpBeforeStart + "->" + wMy.Health + " energyBeforeStart=" + ownEnergyBeforeStart + " energyAfterStart=" + ps.Energy + "/" + ps.MaxEnergy + " tallyHealDelta=" + (ctx.Tally.HealDoneOf(me) - tallyOwnHeal0) + " countersAfterOwnStart[" + S516AAtomText(cAfterOwnStart) + "] deltaAfterOwnStart[" + S516AAtomDeltaText(cBeforeOwnStart, cAfterOwnStart) + "] countersFrozenFromCast=" + countersAfterOk);
        L(fx + " eventsOwnTurnStart:" + EventsSince(ctx, evOwn));
        L(fx + "_RESULT fixture=" + fx + " scenario=EC51_TURNSTART_ELIXIR_ON_OWN_NEXT_TURN_ONLY" + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " templateToken=" + S516ATokEc51 + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay descFullyParsed=" + EffectText.IsFullyParsed(def.Desc ?? "")
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfterPlay=" + hAfterPlay + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHandAtCast=" + inHandAtCast + " inDiscardAtCast=" + inDiscardAtCast + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnits0 + " ownUnitsAfterPlay=" + ownUnitsAfterCast + " foeUnitsBefore=" + foeUnits0 + " foeUnitsAfterPlay=" + foeUnitsAfterCast
            + " attachBuffType=" + (eff != null ? eff.BuffType.ToString() : "-1") + " attachUsed=" + (eff != null ? eff.Used.ToString() : "null") + " heroEnchantCount=" + S516AEnchCount(wMy, S516ATokEc51) + " boardEffects=" + S516AEffectsOnBoard(ctx, S516ATokEc51) + " persistentEffectsAfterCast=" + (ctx.PersistentEffects != null ? ctx.PersistentEffects.Count : -1)
            + " turnAtCast=" + turnAtCast + " activeAfterOwnEnd=" + activeAfterOwnEnd + " expectedFoeSeat=" + foe + " handCountAfterOwnEnd=" + handAfterOwnEnd + " handCountAfterOpponentTurnStart=" + handAfterFoeStart + " elixirCountAfterOpponentTurnStart=" + elixirAfterFoeStart + " oppStartTurn=" + turnBeforeFoe + "->" + turnAfterFoeStart + " oppPending=" + oppPending + " oppResolved=" + oppResolved + " oppTailRan=" + oppTailRan + " trig31LogsOpponent=" + trig31Opp + " createLogsOpponent=" + createOpp + " rngOpponentDelta=" + (rngAfterFoeStart - rngOpp0)
            + " backToMeBeforeOwnStart=" + backToMeBeforeOwnStart + " ownTurn=" + turnBeforeOwn + "->" + turnAfterOwnStart + " ownPending=" + ownPending + " ownResolved=" + ownResolved + " ownTailRan=" + ownTailRan + " activeAfterOwnStart=" + activeAfterOwnStart + " expectedMeSeat=" + me
            + " handCountBeforeOwnStart=" + handBeforeOwnStart + " handCountAfterOwnStart=" + handAfterStart + " handAfterOwnStartIds=[" + S516AHandIds(ctx, me) + "] createdId=" + madeId + " createdName=" + madeName + " createdInstanceId=" + (made != null ? made.Id : -1) + " createdIsOriginalTactic=" + ReferenceEquals(made, inst) + " elixirIndex=" + madeIx + " isElixirDef=" + isElixir + " elixirCountAfterOwnStart=" + elixirCountAfter + " rngBeforeOwnStart=" + rngOwn0 + " rngAfterOwnStart=" + ctx.RandomNumbersIndex + " rngOwnStartDelta=" + rngOwnDelta + " trig31LogsOwn=" + trig31Own + " createLogsOwn=" + createOwn
            + " wMyAliveAfter=" + wMyAliveAfter + " wMyHpBeforeOwnStart=" + ownHpBeforeStart + " wMyHpAfterOwnStart=" + wMy.Health + " energyAtOwnStartBefore=" + ownEnergyBeforeStart + " energyAfterOwnStart=" + ps.Energy + "/" + ps.MaxEnergy + " tallyHealDoneDeltaOwnStart=" + (ctx.Tally.HealDoneOf(me) - tallyOwnHeal0)
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " attachOk=" + attachOk + " rngCastSame=" + rngCastSame + " castCountersOk=" + castCountersOk + " castOk=" + castOk + " negOk=" + negOk + " posLogsOk=" + posLogsOk + " posOk=" + posOk + " countersFrozenFromCast=" + countersAfterOk + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersBefore[" + S516AAtomText(c0) + "] countersAfterPlay[" + S516AAtomText(cAfterPlay) + "] countersAfterOwnEnd[" + S516AAtomText(cAfterOwnEnd) + "] countersAfterFoeStart[" + S516AAtomText(cAfterFoeStart) + "] countersAfterOwnStart[" + S516AAtomText(cAfterOwnStart) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, cAfterPlay) + "] deltaOwnNextTurnStart[" + S516AAtomDeltaText(cAfterFoeStart, cAfterOwnStart) + "]"
            + " eventsAfterCast=[" + eventsAfterCast + "]"
            + " NOTE=S516A_EC51_realHand_realSimulatePlay_idx-1_attach_bt12_on_ownWarlord; decks_precleared_fixturePrep; rawRuleCore_turnCycle_noAI; opponentTurnStart_noElixir; ownNextTurnStart_B115ca100_oneElixir_RNG+1; not_acceptance");
        L(fx + " atomCountersTextAfter=" + S516AAtomText(S516AAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ENCHANT 3/4 · ATOM_S516A_SOR57 — Hallowed Martyrs（费5 targeted0；bt12 模板 rage_followup_damage，Token 752141bbf0543314987e3b9afed938af）
    //   施放（castOk）：drv.SimulatePlay(idx,-1)；playCode=0；energy 20→15 付5；手牌 1→0 进弃牌；不落场/不新增单位；RNG 不变；ActiveEffects 仅己方督军 1 条 bt12 Used=false；不授予旧嵌入关键词 penitence；
    //     同行休眠 manaBuff{createMana1,faithMana1,friendlyPlayer1,amount5} 不施加：Faith/SpiritStones/QuestPoints 仍基线；ench exec1 rows1 targets1 attached1。
    //   真卡摆盘：己方督军（运行期 ASH1，动态基线 H0）/ 己方旁观部队 BL2 Black Legionary(3/3/0/2 plain，abilityTriggers=[]，兼负例标的)；敌方督军（GOF27/29 动态基线 F0）；
    //     敌方三部队 UM6 Primaris Intercessor(2/2/0/3 plain)@槽6 · TL61 Stranded Termagant(1/2/0/3 plain)@槽7 · BL26 Obliterator(6/8/0/8 plain)@槽8（三张 abilityTriggers=[]、keywords=[]、armour0，动态读基线，均无 Penitence/Rage/受击触发）。
    //   负例（非督军友军受伤）：HurtWithSourceForTest(ownAlly BL2, 1) → dealt=1、ownAlly 2→1 存活；己方督军 HP/面板/关键词不变；三敌兵+敌督军不变；RNG 不变；
    //     evNeg 区间无「Hallowed Martyrs·trigger#」「chosenAbility 10`（doDamage）」；计数全不变。
    //   正例（督军受伤存活）：HurtWithSourceForTest(wMy, 1) → dealt=1、wMy.IsAlive、Health=H0-1 → FireTriggerOnBoard(Penitence) → FireTriggerAt(Rage130) → 附魔「Hallowed Martyrs」trigger#130
    //     → B115 RunFollowAfterResolutionRow(320) → 既有 410 sink → 附魔 ab1 ca10 doDamage 1 Normal ta10 enemyUnits includeMinions maxTargets2 → 两次无放回随机抽取。
    //     期望：三个敌兵中恰两个各 −1、第三个 0；合计伤害 2；三者皆存活；各自 Attack/RangedAttack/Armor/MaxHealth/Temp/TraitRecs 不变；敌督军 V23Snap 逐字不变且 HP=F0；
    //     己方 Energy 仍 15/Max20、Faith/SpiritStones/QuestPoints 与本拍基线相同（休眠信仰造能不施加）；无治疗事件（Tally.HealDoneOf 我方/敌方增量 0）；
    //     RNGΔ=2；日志：trigger#410 ≥1、chosenAbility 10（doDamage）⇒ 对 2/2 恰 1；enchant/BuffOthers3/2/其他计数全不变（S516AAtomAllSame）；附魔仍 1 条 Used=false。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516ASor57(BattleDriver drv)
    {
        string fx = "ATOM_S516A_SOR57", cardId = S516ASor57Id;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var axDef = FindCard("BL2"); var v0Def = FindCard("UM6"); var v1Def = FindCard("TL61"); var v2Def = FindCard("BL26");
        if (def == null || axDef == null || v0Def == null || v1Def == null || v2Def == null) { E(fx + ": CardDatabase 缺真卡 SOR57/BL2/UM6/TL61/BL26 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);       // 3
        int s0 = BoardSlots.SlotOf(BoardSlots.Right, 1);         // 6
        int s1 = BoardSlots.SlotOf(BoardSlots.Right, 2);         // 7
        int s2 = BoardSlots.SlotOf(BoardSlots.Right, 3);         // 8
        var ownAlly = V11InjectEnemyUnit(ctx, me, sAlly, axDef);
        var v0 = V11InjectEnemyUnit(ctx, foe, s0, v0Def); var v1 = V11InjectEnemyUnit(ctx, foe, s1, v1Def); var v2 = V11InjectEnemyUnit(ctx, foe, s2, v2Def);
        if (ownAlly == null || v0 == null || v1 == null || v2 == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 sAlly=" + sAlly + " enemySlots=" + s0 + "/" + s1 + "/" + s2); yield break; }
        int hAtk0 = wMy.Attack, hRng0 = wMy.RangedAttack, hArm0 = wMy.Armor, hHp0 = wMy.Health, hMhp0 = wMy.MaxHealth, hTmp0 = S516ATmpN(wMy), hTr0 = S516ATrN(wMy);
        int fAtk0 = wFoe.Attack, fRng0 = wFoe.RangedAttack, fArm0 = wFoe.Armor, fHp0 = wFoe.Health, fMhp0 = wFoe.MaxHealth;
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ally0 = V23Snap(ownAlly), v0Base = V23Snap(v0), v1Base = V23Snap(v1), v2Base = V23Snap(v2);
        int oaAtk0 = ownAlly.Attack, oaRng0 = ownAlly.RangedAttack, oaArm0 = ownAlly.Armor, oaHp0 = ownAlly.Health, oaMhp0 = ownAlly.MaxHealth;
        int v0Atk = v0.Attack, v0Rng = v0.RangedAttack, v0Arm = v0.Armor, v0Hp = v0.Health, v0Mhp = v0.MaxHealth, v0Tmp = S516ATmpN(v0), v0Tr = S516ATrN(v0);
        int v1Atk = v1.Attack, v1Rng = v1.RangedAttack, v1Arm = v1.Armor, v1Hp = v1.Health, v1Mhp = v1.MaxHealth, v1Tmp = S516ATmpN(v1), v1Tr = S516ATrN(v1);
        int v2Atk = v2.Attack, v2Rng = v2.RangedAttack, v2Arm = v2.Armor, v2Hp = v2.Health, v2Mhp = v2.MaxHealth, v2Tmp = S516ATmpN(v2), v2Tr = S516ATrN(v2);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ownAlly.IsAlive && v0.IsAlive && v1.IsAlive && v2.IsAlive
            && ownAlly.OwnerSeat == me && v0.OwnerSeat == foe && v1.OwnerSeat == foe && v2.OwnerSeat == foe
            && ReferenceEquals(ps.Board[sAlly], ownAlly) && ReferenceEquals(os.Board[s0], v0) && ReferenceEquals(os.Board[s1], v1) && ReferenceEquals(os.Board[s2], v2)
            && sAlly != BoardSpec.WarlordSlot && s0 != BoardSpec.WarlordSlot && s1 != BoardSpec.WarlordSlot && s2 != BoardSpec.WarlordSlot
            && !wMy.Has("penitence") && !ownAlly.Has("penitence") && !v0.Has("penitence") && !v1.Has("penitence") && !v2.Has("penitence") && hArm0 == 0 && v0Arm == 0 && v1Arm == 0 && v2Arm == 0
            && S516AEnchCount(wMy, S516ATokSor57) == 0 && S516AEffectsOnBoard(ctx, S516ATokSor57) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnits0 = V15UnitCount(ctx, me), foeUnits0 = V15UnitCount(ctx, foe);
        S516AAtom c0 = S516AAtomNow();
        string parseInfo = S516AParseInfo(def);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] ownAllyBL2[" + ally0 + "] foeUM6[" + v0Base + "] foeTL61[" + v1Base + "] foeBL26[" + v2Base + "]");
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") sAlly=" + sAlly + " enemySlots=" + s0 + "/" + s1 + "/" + s2 + " myWarlordHp=" + hHp0 + "/" + hMhp0 + " atk=" + hAtk0 + " rng=" + hRng0 + " arm=" + hArm0 + " foeWarlordHp=" + fHp0 + "/" + fMhp0 + " foeEnemyHp=" + v0Hp + "/" + v1Hp + "/" + v2Hp + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(SOR57) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " targetSlot=-1 via=drv.SimulatePlay energy=" + e0 + " countersBefore[" + S516AAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterPlay = S516AAtomNow();
        int eAfter = ps.Energy, maxEAfter = ps.MaxEnergy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngAfterPlay = ctx.RandomNumbersIndex;
        int ownUnitsAfterCast = V15UnitCount(ctx, me), foeUnitsAfterCast = V15UnitCount(ctx, foe);
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && def.Cost == 5 && costPaid == 5 && eAfter == e0 - def.Cost && maxEAfter == 20;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && !inHand && inDiscard && V18InDiscard(ctx, me, inst) && dAfter == d0 + 1;
        bool noUnitAdded = ownUnitsAfterCast == ownUnits0 && foeUnitsAfterCast == foeUnits0 && FindOnBoard(ctx, me, cardId) == null;
        var eff = S516AEffectOf(wMy, S516ATokSor57);
        bool attachOk = eff != null && eff.BuffType == 12 && !eff.Used && S516AEnchCount(wMy, S516ATokSor57) == 1 && S516AEffectsOnBoard(ctx, S516ATokSor57) == 1
            && S516AEffectOf(wFoe, S516ATokSor57) == null && S516AEnchCount(wFoe, S516ATokSor57) == 0;
        bool legacyAbsent = !wMy.Has("penitence");
        int faithCast = ps.Faith, spiritCast = ps.SpiritStones, questCast = ps.QuestPoints, questMsCast = ps.QuestMilestone;
        bool castStatsSame = wMy.Health == hHp0 && wMy.Attack == hAtk0 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && S516ATmpN(wMy) == hTmp0;
        bool castOthersSame = String.Equals(V23Snap(ownAlly), ally0, StringComparison.Ordinal) && String.Equals(V23Snap(v0), v0Base, StringComparison.Ordinal) && String.Equals(V23Snap(v1), v1Base, StringComparison.Ordinal) && String.Equals(V23Snap(v2), v2Base, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool rngCastSame = rngAfterPlay == rng0;
        bool castCountersOk = S516ACastEnchOk(c0, cAfterPlay);
        bool castOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && attachOk && legacyAbsent && castStatsSame && castOthersSame && rngCastSame && castCountersOk;
        string eventsAfterCast = EventsSince(ctx, evPlay);
        L(fx + "_AFTER_CAST myWarlord[" + V23Snap(wMy) + "] eff=" + (eff != null ? ("bt" + eff.BuffType + " used=" + eff.Used + " card=" + (eff.EnchantmentCard != null ? eff.EnchantmentCard.Id : "null")) : "null") + " energy=" + e0 + "->" + eAfter + "/" + maxEAfter + " faith/spirit/quest=" + faithCast + "/" + spiritCast + "/" + questCast + " rng=" + rng0 + "->" + rngAfterPlay + " castOthersSame=" + castOthersSame + " countersAfterPlay[" + S516AAtomText(cAfterPlay) + "] delta[" + S516AAtomDeltaText(c0, cAfterPlay) + "]");

        // ── 负例：己方非督军部队受伤（未带附魔）⇒ 不触发 ──
        int evNeg = ctx.Events.Count, rngNeg0 = ctx.RandomNumbersIndex;
        S516AAtom cNeg0 = S516AAtomNow();
        int dealtAlly = RuleCore.HurtWithSourceForTest(ctx, ownAlly, 1, "S516A_SOR57_nonwarlord_probe");
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cNeg1 = S516AAtomNow();
        bool allyHurtOk = dealtAlly == 1 && ownAlly.IsAlive && ownAlly.Health == oaHp0 - 1 && ownAlly.Attack == oaAtk0 && ownAlly.RangedAttack == oaRng0 && ownAlly.Armor == oaArm0 && ownAlly.MaxHealth == oaMhp0;
        bool negHeroUntouched = wMy.Health == hHp0 && wMy.Attack == hAtk0 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && S516ATmpN(wMy) == hTmp0;
        bool negVictimsUntouched = String.Equals(V23Snap(v0), v0Base, StringComparison.Ordinal) && String.Equals(V23Snap(v1), v1Base, StringComparison.Ordinal) && String.Equals(V23Snap(v2), v2Base, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool negRngSame = ctx.RandomNumbersIndex == rngNeg0;
        int negTrigLogs = S516AEvCount(ctx, evNeg, "Hallowed Martyrs·trigger#");
        int negDamageLogs = S516AEvCount(ctx, evNeg, "chosenAbility 10`（doDamage）");
        bool negCountersSame = S516AAtomAllSame(cNeg0, cNeg1);
        bool negOk = allyHurtOk && negHeroUntouched && negVictimsUntouched && negRngSame && negTrigLogs == 0 && negDamageLogs == 0 && negCountersSame && S516AEnchCount(wMy, S516ATokSor57) == 1;
        L(fx + "_AFTER_NONWARLORD_HURT dealt=" + dealtAlly + " ownAlly[" + V23Snap(ownAlly) + "] myWarlord[" + V23Snap(wMy) + "] rng=" + rngNeg0 + "->" + ctx.RandomNumbersIndex + " negTrigLogs=" + negTrigLogs + " negDamageLogs=" + negDamageLogs + " countersSame=" + negCountersSame + " negOk=" + negOk);
        L(fx + " eventsNonWarlordHurt:" + EventsSince(ctx, evNeg));

        // ── 正例：己方督军受 1 点自然伤存活 → Penitence/Rage130 → 410 → ca10 随机 2 个敌方部队各 −1 ──
        int evPos = ctx.Events.Count, rngPos0 = ctx.RandomNumbersIndex;
        int tallyMe0 = ctx.Tally.HealDoneOf(me), tallyFoe0 = ctx.Tally.HealDoneOf(foe);
        S516AAtom cPos0 = S516AAtomNow();
        int dealtHero = RuleCore.HurtWithSourceForTest(ctx, wMy, 1, "S516A_SOR57_warlord_penitence_probe");
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cPos1 = S516AAtomNow();
        int dmg0 = v0Hp - v0.Health, dmg1 = v1Hp - v1.Health, dmg2 = v2Hp - v2.Health;
        int damagedCount = (dmg0 > 0 ? 1 : 0) + (dmg1 > 0 ? 1 : 0) + (dmg2 > 0 ? 1 : 0);
        bool heroHurtOk = dealtHero == 1 && wMy.IsAlive && wMy.Health == hHp0 - 1 && wMy.MaxHealth == hMhp0 && wMy.Attack == hAtk0 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && S516ATmpN(wMy) == hTmp0 && S516ATrN(wMy) - hTr0 == 0;
        bool v0Ok = v0.IsAlive && v0.Health == v0Hp - dmg0 && v0.MaxHealth == v0Mhp && v0.Attack == v0Atk && v0.RangedAttack == v0Rng && v0.Armor == v0Arm && S516ATmpN(v0) == v0Tmp && S516ATrN(v0) == v0Tr;
        bool v1Ok = v1.IsAlive && v1.Health == v1Hp - dmg1 && v1.MaxHealth == v1Mhp && v1.Attack == v1Atk && v1.RangedAttack == v1Rng && v1.Armor == v1Arm && S516ATmpN(v1) == v1Tmp && S516ATrN(v1) == v1Tr;
        bool v2Ok = v2.IsAlive && v2.Health == v2Hp - dmg2 && v2.MaxHealth == v2Mhp && v2.Attack == v2Atk && v2.RangedAttack == v2Rng && v2.Armor == v2Arm && S516ATmpN(v2) == v2Tmp && S516ATrN(v2) == v2Tr;
        bool victimsOk = damagedCount == 2 && dmg0 + dmg1 + dmg2 == 2 && dmg0 >= 0 && dmg0 <= 1 && dmg1 >= 0 && dmg1 <= 1 && dmg2 >= 0 && dmg2 <= 1 && v0Ok && v1Ok && v2Ok;
        bool foeWarlordOk = String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal) && wFoe.Health == fHp0 && wFoe.Attack == fAtk0 && wFoe.RangedAttack == fRng0 && wFoe.Armor == fArm0 && wFoe.MaxHealth == fMhp0;
        bool resourcesOk = ps.Energy == eAfter && ps.MaxEnergy == maxEAfter && ps.Faith == faithCast && ps.SpiritStones == spiritCast && ps.QuestPoints == questCast && ps.QuestMilestone == questMsCast;
        bool noHealSignal = ctx.Tally.HealDoneOf(me) == tallyMe0 && ctx.Tally.HealDoneOf(foe) == tallyFoe0;
        bool rngPosDelta2 = ctx.RandomNumbersIndex - rngPos0 == 2;
        int trig410 = S516AEvCount(ctx, evPos, "Hallowed Martyrs·trigger#410");
        int dmgLogs = S516AEvCount(ctx, evPos, "chosenAbility 10`（doDamage）⇒ 对 2/2");
        int rng130logs = S516AEvCount(ctx, evPos, "PENITENCE");   // 会话516 主对话夹具订正：实物日志 <E29> 触发 PENITENCE（无 trigger#130 字样）
        bool posLogsOk = trig410 >= 1 && dmgLogs == 1 && rng130logs >= 1;
        bool posCountersSame = S516AAtomAllSame(cPos0, cPos1);
        bool enchantStill = S516AEnchCount(wMy, S516ATokSor57) == 1 && S516AEffectsOnBoard(ctx, S516ATokSor57) == 1 && eff != null && !eff.Used;
        bool rageOk = heroHurtOk && victimsOk && foeWarlordOk && resourcesOk && noHealSignal && rngPosDelta2 && posLogsOk && posCountersSame && enchantStill;
        L(fx + "_AFTER_WARLORD_HURT dealt=" + dealtHero + " myWarlord[" + V23Snap(wMy) + "] foeUM6[" + V23Snap(v0) + "] foeTL61[" + V23Snap(v1) + "] foeBL26[" + V23Snap(v2) + "] foeWarlord[" + V23Snap(wFoe) + "] dmg=" + dmg0 + "/" + dmg1 + "/" + dmg2 + " damagedCount=" + damagedCount + " rngIdx=" + rngPos0 + "->" + ctx.RandomNumbersIndex + " rngDelta=" + (ctx.RandomNumbersIndex - rngPos0) + " trig410=" + trig410 + " trig130=" + rng130logs + " dmgLogs=" + dmgLogs + " energy=" + ps.Energy + "/" + ps.MaxEnergy + " faith/spirit/quest=" + ps.Faith + "/" + ps.SpiritStones + "/" + ps.QuestPoints + " countersSame=" + posCountersSame + " rageOk=" + rageOk);
        L(fx + " eventsWarlordHurt:" + EventsSince(ctx, evPos));
        bool afterPlayOk = castOk && negOk && rageOk;
        L(fx + "_RESULT fixture=" + fx + " scenario=SOR57_NONWARLORD_NO_TRIGGER_THEN_WARLORD_HURT_RAGE_RANDOM_TWO_ENEMY_TROOPS_MINUS1" + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " templateToken=" + S516ATokSor57 + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=-1 via=drv.SimulatePlay descFullyParsed=" + EffectText.IsFullyParsed(def.Desc ?? "")
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + maxEAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnits0 + " ownUnitsAfterPlay=" + ownUnitsAfterCast + " foeUnitsBefore=" + foeUnits0 + " foeUnitsAfterPlay=" + foeUnitsAfterCast
            + " attachBuffType=" + (eff != null ? eff.BuffType.ToString() : "-1") + " attachUsed=" + (eff != null ? eff.Used.ToString() : "null") + " heroEnchantCount=" + S516AEnchCount(wMy, S516ATokSor57) + " boardEffects=" + S516AEffectsOnBoard(ctx, S516ATokSor57) + " heroHasLegacyPenitence=" + wMy.Has("penitence")
            + " ownAllyCard=BL2 ownAllySlot=" + sAlly + " ownAllyHpBefore=" + oaHp0 + "/" + oaMhp0 + " ownAllyHpAfterProbe=" + ownAlly.Health + " ownAllyAliveAfterProbe=" + ownAlly.IsAlive + " dealtAlly=" + dealtAlly + " ownAllyStatsOk=" + allyHurtOk + " negHeroUntouched=" + negHeroUntouched + " negVictimsUntouched=" + negVictimsUntouched + " negRngSame=" + negRngSame + " negTrigLogs=" + negTrigLogs + " negDamageLogs=" + negDamageLogs + " negCountersSame=" + negCountersSame
            + " myWarlordCard=" + (wMy.Card != null ? wMy.Card.Id : "?") + " myWarlordHpBefore=" + hHp0 + "/" + hMhp0 + " dealtHero=" + dealtHero + " myWarlordHpAfter=" + wMy.Health + "/" + wMy.MaxHealth + " myWarlordAlive=" + wMy.IsAlive + " myWarlordAttackBefore=" + hAtk0 + " myWarlordAttackAfter=" + wMy.Attack + " myWarlordRangedBefore=" + hRng0 + " myWarlordRangedAfter=" + wMy.RangedAttack + " myWarlordArmourBefore=" + hArm0 + " myWarlordArmourAfter=" + wMy.Armor + " myWarlordTempAfter=" + S516ATmpN(wMy) + " myWarlordTraitRecDelta=" + (S516ATrN(wMy) - hTr0)
            + " foeWarlordCard=" + (wFoe.Card != null ? wFoe.Card.Id : "?") + " foeWarlordHpBefore=" + fHp0 + " foeWarlordHpAfter=" + wFoe.Health + " foeWarlordUntouched=" + foeWarlordOk
            + " enemy0Card=UM6 slot=" + s0 + " hp=" + v0Hp + "->" + v0.Health + " dmg=" + dmg0 + " enemy1Card=TL61 slot=" + s1 + " hp=" + v1Hp + "->" + v1.Health + " dmg=" + dmg1 + " enemy2Card=BL26 slot=" + s2 + " hp=" + v2Hp + "->" + v2.Health + " dmg=" + dmg2 + " damagedCount=" + damagedCount + " totalDmg=" + (dmg0 + dmg1 + dmg2) + " victimsOk=" + victimsOk
            + " energyAfterTrigger=" + ps.Energy + "/" + ps.MaxEnergy + " faith=" + faithCast + "->" + ps.Faith + " spirit=" + spiritCast + "->" + ps.SpiritStones + " quest=" + questCast + "->" + ps.QuestPoints + " resourcesOk=" + resourcesOk + " healTallyDeltaMe=" + (ctx.Tally.HealDoneOf(me) - tallyMe0) + " healTallyDeltaFoe=" + (ctx.Tally.HealDoneOf(foe) - tallyFoe0) + " noHealSignal=" + noHealSignal
            + " rngBeforeTrigger=" + rngPos0 + " rngAfterTrigger=" + ctx.RandomNumbersIndex + " rngDelta=" + (ctx.RandomNumbersIndex - rngPos0) + " rngDelta2Ok=" + rngPosDelta2 + " trig130Logs=" + rng130logs + " trig410Logs=" + trig410 + " dmgLogs=" + dmgLogs + " posCountersSame=" + posCountersSame + " enchantStill=" + enchantStill
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " attachOk=" + attachOk + " legacyAbsent=" + legacyAbsent + " castStatsSame=" + castStatsSame + " castOthersSame=" + castOthersSame + " rngCastSame=" + rngCastSame + " castCountersOk=" + castCountersOk + " castOk=" + castOk
            + " allyHurtOk=" + allyHurtOk + " negOk=" + negOk + " heroHurtOk=" + heroHurtOk + " v0Ok=" + v0Ok + " v1Ok=" + v1Ok + " v2Ok=" + v2Ok + " rngPosDelta2=" + rngPosDelta2 + " posLogsOk=" + posLogsOk + " rageOk=" + rageOk + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersBefore[" + S516AAtomText(c0) + "] countersAfterPlay[" + S516AAtomText(cAfterPlay) + "] countersAfterTrigger[" + S516AAtomText(cPos1) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, cAfterPlay) + "] deltaAfterNonWarlordHurt[" + S516AAtomDeltaText(cNeg0, cNeg1) + "] deltaAfterTrigger[" + S516AAtomDeltaText(cPos0, cPos1) + "]"
            + " eventsAfterCast=[" + eventsAfterCast + "]"
            + " NOTE=S516A_SOR57_realHand_realSimulatePlay_idx-1_attach_bt12_on_ownWarlord; nonwarlord_friendly_hurt_noTrigger; warlord_naturalHurt1_alive_Rage130_enchantTemplate_followup410_ca10_twoRandomEnemyTroops_minus1_RNGdelta2; no_dormant_faith_energy; not_acceptance");
        L(fx + " atomCountersTextAfter=" + S516AAtomText(S516AAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  ENCHANT 4/4 · ATOM_S516A_UM113 — Duty's End（费2 targeted1；bt12 模板 death_codex_all_friendly，Token ed8105674efc55e4185a5c74d5abf844）
    //   施放（castOk）：drv.SimulatePlay(idx, 己方载体 BL26 Obliterator 实际槽)；playCode=0；energy 20→18 付2；手牌 1→0 进弃牌；不落场/不新增单位；RNG 不变；
    //     ActiveEffects 仅载体 BL26 1 条 bt12 Used=false（Token ed810567…）、全盘 EffectsOnBoard=1；不授予旧嵌入关键词 backlash（!carrier.Has("backlash")）；ench exec1 rows1 targets1 attached1。
    //   真卡摆盘（全部己方，真 CardDatabase CardDef 直摆）：载体 BL26 Obliterator(真卡 6/8/0/8，abilityTriggers=[]/keywords=[]，非 Codex)@槽3；UM3 Firstborn(真 Codex，abilityTriggers=[145]，1/2/0/2)@槽5；UM24 Lieutenant Calsius(真 Codex，6/4/0/6)@槽2；非 Codex 友军见证 BL2 Black Legionary(真卡 3/3/0/2，abilityTriggers=[]，非 Codex)@槽6；敌方仅督军（动态基线 F0）。
    //   正例（载体自然死亡）：HurtWithSourceForTest(carrier, 99, killer: me) → !IsAlive、离场 → CleanupDeaths Backlash → FireTriggerAt(Backlash/ThisUnitDeath80) → 附魔「Duty's End」trigger#80 → B115 RunTriggerCodexRowOfEnchantment ca410：
    //     给全部存活友方（己方督军+UM3+UM24+BL2 见证）各登记一条真 codex 触发（既有 EnqueueGrantedTrigger → FireTriggerAt(target, Codex) → 各卡自己的 Codex 能力）。
    //     期望：UM3 恰触发一次：Attack 1→2、RangedAttack 2→3、MaxHealth 2→3、Health 2→3（各 +1，不是 +2）；Armor/TempBuffs/TraitRec 不变；
    //       UM24 恰触发一次：对敌方督军造成 3 点伤害（F0→F0-3，仍存活），UM24 自身 Attack/Ranged/Armor/Health/Max/Temp/TraitRec 全不变；
    //       非 Codex 友军 BL2 见证 V23Snap 逐字不变（不得多触发/不得被加值）；己方督军 V23Snap 逐字不变；敌方督军面板除 HP-3 外 Attack/Ranged/Armor/MaxHealth/Temp 不变；
    //       能量仍 18/Max20、Faith/SpiritStones/QuestPoints 不变；我方/敌方治疗 Tally 增量 0；RNG 不变（0 掷骰）；
    //       日志：evKill 区间「Duty's End·trigger#80」≥1、「chosenAbility 410`（triggerCodex）」≥1、「Firstborn 触发 CODEX」恰 1、「Lieutenant Calsius 触发 CODEX」恰 1、总「触发 CODEX」恰 2；
    //       enchant owner 计数自施放后不再增加（无重复挂载）；BuffOthers3/BuffOthers2 Δ0。其他结构化计数（UM3 v20 / UM24 DamageHeal）如实打印不设零闸。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516AUm113(BattleDriver drv)
    {
        string fx = "ATOM_S516A_UM113", cardId = S516AUm113Id;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var carrierDef = FindCard("BL26"); var um3Def = FindCard("UM3"); var um24Def = FindCard("UM24"); var witnessDef = FindCard("BL2");
        if (def == null || carrierDef == null || um3Def == null || um24Def == null || witnessDef == null) { E(fx + ": CardDatabase 缺真卡 UM113/BL26/UM3/UM24/BL2 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sCarrier = BoardSlots.SlotOf(BoardSlots.Left, 0);     // 3
        int sUm3 = BoardSlots.SlotOf(BoardSlots.Right, 0);        // 5
        int sWitness = BoardSlots.SlotOf(BoardSlots.Right, 1);    // 6
        int sUm24 = BoardSlots.SlotOf(BoardSlots.Left, 1);        // 2
        var carrier = V11InjectEnemyUnit(ctx, me, sCarrier, carrierDef);
        var um3 = V11InjectEnemyUnit(ctx, me, sUm3, um3Def);
        var um24 = V11InjectEnemyUnit(ctx, me, sUm24, um24Def);
        var witness = V11InjectEnemyUnit(ctx, me, sWitness, witnessDef);
        if (carrier == null || um3 == null || um24 == null || witness == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 slots carrier=" + sCarrier + " um3=" + sUm3 + " um24=" + sUm24 + " witness=" + sWitness); yield break; }
        int cAtk0 = carrier.Attack, cRng0 = carrier.RangedAttack, cArm0 = carrier.Armor, cHp0 = carrier.Health, cMhp0 = carrier.MaxHealth;
        int u3Atk0 = um3.Attack, u3Rng0 = um3.RangedAttack, u3Arm0 = um3.Armor, u3Hp0 = um3.Health, u3Mhp0 = um3.MaxHealth, u3Tmp0 = S516ATmpN(um3), u3Tr0 = S516ATrN(um3);
        int u24Atk0 = um24.Attack, u24Rng0 = um24.RangedAttack, u24Arm0 = um24.Armor, u24Hp0 = um24.Health, u24Mhp0 = um24.MaxHealth, u24Tmp0 = S516ATmpN(um24), u24Tr0 = S516ATrN(um24);
        int wAtk0 = witness.Attack, wRng0 = witness.RangedAttack, wArm0 = witness.Armor, wHp0 = witness.Health, wMhp0 = witness.MaxHealth, wTmp0 = S516ATmpN(witness), wTr0 = S516ATrN(witness);
        int fAtk0 = wFoe.Attack, fRng0 = wFoe.RangedAttack, fArm0 = wFoe.Armor, fHp0 = wFoe.Health, fMhp0 = wFoe.MaxHealth, fTmp0 = S516ATmpN(wFoe), fTr0 = S516ATrN(wFoe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), carrier0 = V23Snap(carrier), um30 = V23Snap(um3), um240 = V23Snap(um24), witness0 = V23Snap(witness);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && carrier.IsAlive && um3.IsAlive && um24.IsAlive && witness.IsAlive
            && !carrier.IsRemnant && !um3.IsRemnant && !um24.IsRemnant && !witness.IsRemnant
            && carrier.OwnerSeat == me && um3.OwnerSeat == me && um24.OwnerSeat == me && witness.OwnerSeat == me
            && ReferenceEquals(ps.Board[sCarrier], carrier) && ReferenceEquals(ps.Board[sUm3], um3) && ReferenceEquals(ps.Board[sUm24], um24) && ReferenceEquals(ps.Board[sWitness], witness)
            && sCarrier != BoardSpec.WarlordSlot && sUm3 != BoardSpec.WarlordSlot && sUm24 != BoardSpec.WarlordSlot && sWitness != BoardSpec.WarlordSlot && sCarrier != sUm3 && sCarrier != sUm24 && sUm3 != sUm24 && sUm24 != sWitness
            && (um3.Has("codex") || um3.KwValue("codex") > 0) && (um24.Has("codex") || um24.KwValue("codex") > 0) && !carrier.Has("codex") && carrier.KwValue("codex") == 0 && !witness.Has("codex") && witness.KwValue("codex") == 0 && !wMy.Has("codex") && wMy.KwValue("codex") == 0 && !carrier.Has("backlash")
            && S516AEnchCount(carrier, S516ATokUm113) == 0 && S516AEffectsOnBoard(ctx, S516ATokUm113) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rng0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnits0 = V15UnitCount(ctx, me), foeUnits0 = V15UnitCount(ctx, foe);
        S516AAtom c0 = S516AAtomNow();
        string parseInfo = S516AParseInfo(def);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] carrierBL26[" + carrier0 + "] um3[" + um30 + "] um24[" + um240 + "] witnessBL2[" + witness0 + "]");
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") slots(carrier=" + sCarrier + ",um3=" + sUm3 + ",um24=" + sUm24 + ",witness=" + sWitness + ") baseStats carrier=" + cAtk0 + "/" + cRng0 + "/" + cArm0 + "/" + cHp0 + "/" + cMhp0 + " um3=" + u3Atk0 + "/" + u3Rng0 + "/" + u3Arm0 + "/" + u3Hp0 + "/" + u3Mhp0 + " um24=" + u24Atk0 + "/" + u24Rng0 + "/" + u24Arm0 + "/" + u24Hp0 + "/" + u24Mhp0 + " witnessBL2=" + wAtk0 + "/" + wRng0 + "/" + wArm0 + "/" + wHp0 + "/" + wMhp0 + " foeWarlordHp=" + fHp0 + "/" + fMhp0 + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(UM113) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " targetSlot=" + sCarrier + " via=drv.SimulatePlay energy=" + e0 + " countersBefore[" + S516AAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sCarrier);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterPlay = S516AAtomNow();
        int eAfter = ps.Energy, maxEAfter = ps.MaxEnergy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngAfterPlay = ctx.RandomNumbersIndex;
        int ownUnitsAfterCast = V15UnitCount(ctx, me), foeUnitsAfterCast = V15UnitCount(ctx, foe);
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && def.Cost == 2 && costPaid == 2 && eAfter == e0 - def.Cost && maxEAfter == 20;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && !inHand && inDiscard && V18InDiscard(ctx, me, inst) && dAfter == d0 + 1;
        bool noUnitAdded = ownUnitsAfterCast == ownUnits0 && foeUnitsAfterCast == foeUnits0 && FindOnBoard(ctx, me, cardId) == null;
        var eff = S516AEffectOf(carrier, S516ATokUm113);
        bool attachOk = eff != null && eff.BuffType == 12 && !eff.Used && S516AEnchCount(carrier, S516ATokUm113) == 1 && S516AEffectsOnBoard(ctx, S516ATokUm113) == 1
            && S516AEffectOf(wMy, S516ATokUm113) == null && S516AEffectOf(um3, S516ATokUm113) == null && S516AEffectOf(um24, S516ATokUm113) == null && S516AEffectOf(witness, S516ATokUm113) == null;
        bool legacyAbsent = !carrier.Has("backlash");
        bool castSnapSame = String.Equals(V23Snap(carrier), carrier0, StringComparison.Ordinal) && String.Equals(V23Snap(um3), um30, StringComparison.Ordinal) && String.Equals(V23Snap(um24), um240, StringComparison.Ordinal) && String.Equals(V23Snap(witness), witness0, StringComparison.Ordinal) && String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool rngCastSame = rngAfterPlay == rng0;
        bool castCountersOk = S516ACastEnchOk(c0, cAfterPlay);
        int faithCast = ps.Faith, spiritCast = ps.SpiritStones, questCast = ps.QuestPoints, questMsCast = ps.QuestMilestone;
        bool castOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && attachOk && legacyAbsent && castSnapSame && rngCastSame && castCountersOk;
        string eventsAfterCast = EventsSince(ctx, evPlay);
        L(fx + "_AFTER_CAST carrier[" + V23Snap(carrier) + "] eff=" + (eff != null ? ("bt" + eff.BuffType + " used=" + eff.Used + " card=" + (eff.EnchantmentCard != null ? eff.EnchantmentCard.Id : "null")) : "null") + " energy=" + e0 + "->" + eAfter + "/" + maxEAfter + " hand=" + h0 + "->" + hAfter + " inDiscard=" + inDiscard + " castSnapSame=" + castSnapSame + " rng=" + rng0 + "->" + rngAfterPlay + " countersAfterPlay[" + S516AAtomText(cAfterPlay) + "] delta[" + S516AAtomDeltaText(c0, cAfterPlay) + "]");

        // ── 载体自然死亡（killer: me；actingCard 缺省 ⇒ 不记 Slay，只走 Backlash/死亡链）──
        int evKill = ctx.Events.Count, rngKill0 = ctx.RandomNumbersIndex;
        int tallyMe0 = ctx.Tally.HealDoneOf(me), tallyFoe0 = ctx.Tally.HealDoneOf(foe);
        S516AAtom cKill0 = S516AAtomNow();
        int dealtKill = RuleCore.HurtWithSourceForTest(ctx, carrier, 99, "S516A_UM113_carrier_death_probe", killer: me);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom cKill1 = S516AAtomNow();
        int fHpAfter = wFoe.Health;
        bool carrierDeadOk = dealtKill == 99 && !carrier.IsAlive && carrier.Health <= 0 && SlotOf(ctx, me, carrier) < 0;
        bool um3Ok = um3.IsAlive && um3.Attack == u3Atk0 + 1 && um3.RangedAttack == u3Rng0 + 1 && um3.MaxHealth == u3Mhp0 + 1 && um3.Health == u3Hp0 + 1 && um3.Armor == u3Arm0 && S516ATmpN(um3) == u3Tmp0 && S516ATrN(um3) == u3Tr0;
        bool um24Ok = um24.IsAlive && um24.Attack == u24Atk0 && um24.RangedAttack == u24Rng0 && um24.Armor == u24Arm0 && um24.MaxHealth == u24Mhp0 && um24.Health == u24Hp0 && S516ATmpN(um24) == u24Tmp0 && S516ATrN(um24) == u24Tr0;
        bool witnessOk = String.Equals(V23Snap(witness), witness0, StringComparison.Ordinal) && witness.Attack == wAtk0 && witness.RangedAttack == wRng0 && witness.Armor == wArm0 && witness.Health == wHp0 && witness.MaxHealth == wMhp0 && S516ATmpN(witness) == wTmp0 && S516ATrN(witness) == wTr0;
        bool heroOk = String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal);
        bool foeWarlordOk = wFoe.IsAlive && wFoe.Health == fHp0 - 3 && wFoe.MaxHealth == fMhp0 && wFoe.Attack == fAtk0 && wFoe.RangedAttack == fRng0 && wFoe.Armor == fArm0 && S516ATmpN(wFoe) == fTmp0 && S516ATrN(wFoe) == fTr0;
        bool resourcesOk = ps.Energy == eAfter && ps.MaxEnergy == maxEAfter && ps.Faith == faithCast && ps.SpiritStones == spiritCast && ps.QuestPoints == questCast && ps.QuestMilestone == questMsCast;
        bool noHealSignal = ctx.Tally.HealDoneOf(me) == tallyMe0 && ctx.Tally.HealDoneOf(foe) == tallyFoe0;
        bool rngKillSame = ctx.RandomNumbersIndex == rngKill0;
        int trig80 = S516AEvCount(ctx, evKill, "Duty's End·trigger#80");
        int reg410 = S516AEvCount(ctx, evKill, "chosenAbility 410`（triggerCodex）");
        int codexFirst = S516AEvCount(ctx, evKill, "Firstborn 触发 CODEX");
        int codexCalsius = S516AEvCount(ctx, evKill, "Lieutenant Calsius 触发 CODEX");
        int codexWitness = S516AEvCount(ctx, evKill, "Bringer of Decay 触发 CODEX");
        int codexTotal = S516AEvCount(ctx, evKill, "触发 CODEX");
        bool killLogsOk = trig80 >= 1 && reg410 >= 1 && codexFirst == 1 && codexCalsius == 1 && codexTotal == 2 && codexWitness == 0;
        bool countersFrozen = S516AEnchSame(cAfterPlay, cKill1) && S516ABo3Same(cAfterPlay, cKill1) && S516ABo2Same(cAfterPlay, cKill1);
        bool enchantStill = S516AEnchCount(carrier, S516ATokUm113) == 1 && eff != null && !eff.Used;
        int boardEffectsAfterDeath = S516AEffectsOnBoard(ctx, S516ATokUm113);
        bool killOk = carrierDeadOk && um3Ok && um24Ok && witnessOk && heroOk && foeWarlordOk && resourcesOk && noHealSignal && rngKillSame && killLogsOk && countersFrozen;
        bool afterPlayOk = castOk && killOk;
        L(fx + "_AFTER_DEATH dealt=" + dealtKill + " carrierAlive=" + carrier.IsAlive + " carrierHp=" + carrier.Health + " um3[" + V23Snap(um3) + "] um24[" + V23Snap(um24) + "] witnessBL2[" + V23Snap(witness) + "] myWarlord[" + V23Snap(wMy) + "] foeWarlord[" + V23Snap(wFoe) + "]");
        L(fx + "_AFTER_DEATH_CODEX trig80=" + trig80 + " reg410=" + reg410 + " codexFirstborn=" + codexFirst + " codexCalsius=" + codexCalsius + " codexWitness=" + codexWitness + " codexTotal=" + codexTotal + " rngIdx=" + rngKill0 + "->" + ctx.RandomNumbersIndex + " energy=" + ps.Energy + "/" + ps.MaxEnergy + " faith/spirit/quest=" + ps.Faith + "/" + ps.SpiritStones + "/" + ps.QuestPoints + " countersFrozen=" + countersFrozen + " countersAfterKill[" + S516AAtomText(cKill1) + "] deltaAfterKill[" + S516AAtomDeltaText(cKill0, cKill1) + "]");
        L(fx + " eventsCarrierDeath:" + EventsSince(ctx, evKill));
        L(fx + "_RESULT fixture=" + fx + " scenario=UM113_CARRIER_DEATH_BACKLASH_TRIGGER80_CODEX_ALL_FRIENDLY_ONCE" + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " templateToken=" + S516ATokUm113 + " cost=" + def.Cost + " targeted=" + def.Targeted + " directSimulatePlay=1 simSlot=" + sCarrier + " via=drv.SimulatePlay descFullyParsed=" + EffectText.IsFullyParsed(def.Desc ?? "")
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + maxEAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnits0 + " ownUnitsAfterPlay=" + ownUnitsAfterCast + " foeUnitsBefore=" + foeUnits0 + " foeUnitsAfterPlay=" + foeUnitsAfterCast
            + " attachBuffType=" + (eff != null ? eff.BuffType.ToString() : "-1") + " attachUsed=" + (eff != null ? eff.Used.ToString() : "null") + " carrierEnchantCount=" + S516AEnchCount(carrier, S516ATokUm113) + " boardEffects=" + S516AEffectsOnBoard(ctx, S516ATokUm113) + " carrierHasLegacyBacklash=" + carrier.Has("backlash")
            + " carrierCard=BL26 carrierSlot=" + sCarrier + " dealtKill=" + dealtKill + " carrierAliveAfter=" + carrier.IsAlive + " carrierHpAfter=" + carrier.Health + " carrierSlotAfter=" + SlotOf(ctx, me, carrier)
            + " um3Card=UM3 slot=" + sUm3 + " um3Atk=" + u3Atk0 + "->" + um3.Attack + " um3Rng=" + u3Rng0 + "->" + um3.RangedAttack + " um3Hp=" + u3Hp0 + "/" + u3Mhp0 + "->" + um3.Health + "/" + um3.MaxHealth + " um3Armour=" + u3Arm0 + "->" + um3.Armor + " um3Temps=" + S516ATmpN(um3) + " um3TraitRecs=" + S516ATrN(um3)
            + " um24Card=UM24 slot=" + sUm24 + " um24Atk=" + u24Atk0 + "->" + um24.Attack + " um24Rng=" + u24Rng0 + "->" + um24.RangedAttack + " um24Armour=" + u24Arm0 + "->" + um24.Armor + " um24Hp=" + u24Hp0 + "/" + u24Mhp0 + "->" + um24.Health + "/" + um24.MaxHealth + " um24Temps=" + S516ATmpN(um24) + " um24TraitRecs=" + S516ATrN(um24)
            + " witnessCard=BL2 nonCodex slot=" + sWitness + " witnessUntouched=" + witnessOk + " witnessAtk=" + witness.Attack + " witnessHp=" + witness.Health + "/" + witness.MaxHealth + " myWarlordUntouched=" + heroOk
            + " foeWarlordCard=" + (wFoe.Card != null ? wFoe.Card.Id : "?") + " foeWarlordHp=" + fHp0 + "->" + fHpAfter + "/" + wFoe.MaxHealth + " foeWarlordHpDrop=" + (fHp0 - fHpAfter) + " foeWarlordAlive=" + wFoe.IsAlive + " foeWarlordAtk=" + fAtk0 + "->" + wFoe.Attack + " foeWarlordRng=" + fRng0 + "->" + wFoe.RangedAttack + " foeWarlordArmour=" + fArm0 + "->" + wFoe.Armor + " foeWarlordTemps=" + S516ATmpN(wFoe) + " foeWarlordOk=" + foeWarlordOk
            + " energyAfterDeath=" + ps.Energy + "/" + ps.MaxEnergy + " faith=" + faithCast + "->" + ps.Faith + " spirit=" + spiritCast + "->" + ps.SpiritStones + " quest=" + questCast + "->" + ps.QuestPoints + " resourcesOk=" + resourcesOk + " healTallyDeltaMe=" + (ctx.Tally.HealDoneOf(me) - tallyMe0) + " healTallyDeltaFoe=" + (ctx.Tally.HealDoneOf(foe) - tallyFoe0)
            + " rngBeforeDeath=" + rngKill0 + " rngAfterDeath=" + ctx.RandomNumbersIndex + " rngKillSame=" + rngKillSame + " trig80Logs=" + trig80 + " reg410Logs=" + reg410 + " codexFirstbornLogs=" + codexFirst + " codexCalsiusLogs=" + codexCalsius + " codexWitnessLogs=" + codexWitness + " codexTotalLogs=" + codexTotal + " countersFrozenFromCast=" + countersFrozen + " enchantStill=" + enchantStill + " boardEffectsAfterDeath=" + boardEffectsAfterDeath
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " attachOk=" + attachOk + " legacyAbsent=" + legacyAbsent + " castSnapSame=" + castSnapSame + " rngCastSame=" + rngCastSame + " castCountersOk=" + castCountersOk + " castOk=" + castOk
            + " carrierDeadOk=" + carrierDeadOk + " um3Ok=" + um3Ok + " um24Ok=" + um24Ok + " witnessOk=" + witnessOk + " heroOk=" + heroOk + " noHealSignal=" + noHealSignal + " killLogsOk=" + killLogsOk + " killOk=" + killOk + " afterPlayOk=" + afterPlayOk + " fullOk=" + afterPlayOk
            + " countersBefore[" + S516AAtomText(c0) + "] countersAfterPlay[" + S516AAtomText(cAfterPlay) + "] countersAfterKill[" + S516AAtomText(cKill1) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, cAfterPlay) + "] deltaAfterKill[" + S516AAtomDeltaText(cKill0, cKill1) + "]"
            + " eventsAfterCast=[" + eventsAfterCast + "]"
            + " NOTE=S516A_UM113_realHand_realSimulatePlay_targetOwnCarrierSLOT_attach_bt12; carrier_naturalDeath99_Backlash_trigger80_ca410_grantsCodex_allFriendly; UM3_once_+1+1+1; UM24_once_3dmgToFoeWarlord; nonCodexWitness_and_hero_untouched; totalCODEXlogs2; not_acceptance");
        L(fx + " atomCountersTextAfter=" + S516AAtomText(S516AAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  BUFFOTHERS3 1/3 · ATOM_S516A_HARDWIRED（普通友军 chosen）· ATOM_S516A_HARDWIRED_DESTROYER（带 Destroyer/frenzied680 友军 chosen）
    //   卡：隐藏 461354d98aa5e3142afa4eb4922e5456 Hardwired Destruction，费2 targeted=1，ephemeral；runtime keywords [Ephemeral]，truth cardTraits ephemeral；spellType0 Normal。
    //   truth：lg0 ca30 buffOthers ta30(maxTargets1,pa10死字段) bt1 untilPlayerTurnStart melee+1/ranged+1 doNotStack=1；同行休眠 damage{1,1,type0}+summon{SAU5}（ca30 不读）。
    //          lg1 ca30 buffOthers ta90 friendlyUnits1 includeHero1 includeMinions1 traitsFilter680(frenzied→Destroyer) maxTargets1 bt1 untilPlayerTurnStart armour+1 doNotStack=1；同行休眠 damage{1,1}。
    //   真卡摆盘（均己方真 CardDef 直摆，me 座位）：主场景 chosen=BL2 Black Legionary(Infantry kwId5, 3/3/0/2 plain 无关键词/触发)@槽3；旁观 SAU18 Skorpekh Destroyer(5/0/0/4, 真 Destroyer trait680)@槽5。
    //                                      DESTROYER 场景 chosen=SAU18@槽3；旁观 BL2@槽5。双方督军天然在场（己方 ASH1 / 敌方 GOF27或GOF29）。
    //   入口：drv.SimulatePlay(engineHandIdx, sChosen)（真 LocalAct→RuleCard.PlayCard→BuffOthers3 帧 Order6）→ Pump → Wait1.5s → Pump。
    //   施放期望（afterPlayOk=afterCastOk）：playCode=0；energy 20→18 付2；手牌 1→0 且 !inHand（ephemeral：弃牌/放逐去向只读诊断，不作闸）；不落场、双方单位数不变；
    //     无 SAU5 被召唤（FindOnBoard 两侧 null；单位数不变）；无人掉血（chosen.Health==hp0、双方督军 V23Snap 不变；休眠 damage1 不施加）；
    //     主场景 chosen：Attack atk0+1(3→4)、RangedAttack rng0+1(3→4)、Armor 仍 arm0(0)、Health/Max 不变；TempBuffs 0→2：N:attack=1、N:ranged=1（IsKeyword=false、Owner=TargetOwner=me、UntilMyNextTurn=true[施放者下个回合开始撤]、非 Permanent/非 Extrinsic、TraitRec null、Src 含 atombob3:<id>#1）；无 armour TempBuff；旁观 SAU18 逐字不变。
    //     DESTROYER 场景 chosen=SAU18：Attack 5→6、RangedAttack 0→1、Armor 0→1、Health/Max 不变；TempBuffs 0→3：attack=1/ranged=1/armour=1 同字段；旁观 BL2 逐字不变（ta90 只选 chosen，不是全体）。
    //     RNG 不变；计数 Δ：runs+1 steps+2 hits=(主1/破坏者2) declined0 drift0 statHits=(1/2) traitHits0；BuffOthers2/enchant/v23 九计数/旧聚合/旧 lane 全 Δ0。
    //     原子日志（AtomEngineEvents）：原子引擎[BuffOthers3]·<id>·step0/step1…；唯一原语 TsbApplyAddStats 次数=(1/2)；休眠残块只入日志、⛔不施加≥1；final「…扩面第二波结算完成 2 步…fired=(1/2)」；无旧正文 战术卡：「。
    //   到期（afterEndOk）：RuleCore.EndTurn+Pump 同步读 → Active==foe；chosen 仍 buffed（Attack+1/Ranged+1/Armor+(0|1)、Temp 条数不变、Health 不变）；旁观/敌督军不变；本帧计数冻结。
    //     再 RuleCore.BeginTurn(对手回合开始)→Pump→RuleCore.EndTurn→Pump→RuleCore.BeginTurn(己方下个回合开始)→Pump（不跑 AI；PTS 撤销在 pre-wait，不依赖 PendingTurnDraw tail）：
    //     Active==me、Turn+1；chosen Attack/Ranged/Armor/Health/Max 全回基线、TempBuffs 回基线 tmp0(0)、TraitRecs 回基线；旁观仍不变；本帧计数仍冻结。fullOk=afterPlayOk&&afterEndOk。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516AHardwired(BattleDriver drv) { return S516ARunHardwiredCore(drv, "ATOM_S516A_HARDWIRED", false); }
    static IEnumerator RunS516AHardwiredDestroyer(BattleDriver drv) { return S516ARunHardwiredCore(drv, "ATOM_S516A_HARDWIRED_DESTROYER", true); }

    static IEnumerator S516ARunHardwiredCore(BattleDriver drv, string fx, bool destroyerBranch)
    {
        string cardId = S516AHardwiredId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var plainDef = FindCard("BL2"); var destroyerDef = FindCard("SAU18");
        if (def == null || plainDef == null || destroyerDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/BL2/SAU18 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sChosen = BoardSlots.SlotOf(BoardSlots.Left, 0);    // 3
        int sBy = BoardSlots.SlotOf(BoardSlots.Right, 0);       // 5
        var chosen = V11InjectEnemyUnit(ctx, me, sChosen, destroyerBranch ? destroyerDef : plainDef);
        var bystander = V11InjectEnemyUnit(ctx, me, sBy, destroyerBranch ? plainDef : destroyerDef);
        if (chosen == null || bystander == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 sChosen=" + sChosen + " sBy=" + sBy); yield break; }
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, max0 = chosen.MaxHealth, tmp0 = S516ATmpN(chosen), tr0 = S516ATrN(chosen);
        string chosen0 = V23Snap(chosen), by0 = V23Snap(bystander), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        bool chosenHasDest = chosen.Has("destroyer") || chosen.KwValue("destroyer") > 0, byHasDest = bystander.Has("destroyer") || bystander.KwValue("destroyer") > 0;
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && chosen.IsAlive && bystander.IsAlive && !chosen.IsRemnant && !bystander.IsRemnant
            && chosen.OwnerSeat == me && bystander.OwnerSeat == me && ReferenceEquals(ps.Board[sChosen], chosen) && ReferenceEquals(ps.Board[sBy], bystander)
            && sChosen != sBy && sChosen != BoardSpec.WarlordSlot && sBy != BoardSpec.WarlordSlot
            && chosenHasDest == destroyerBranch && byHasDest == !destroyerBranch;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnits0 = V15UnitCount(ctx, me), foeUnits0 = V15UnitCount(ctx, foe);
        S516AAtom c0 = S516AAtomNow();
        string parseInfo = S516AParseInfo(def);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " baselineSnaps: chosen[" + chosen0 + "] chosenHasDestroyer=" + chosenHasDest + " bystander[" + by0 + "] bystanderHasDestroyer=" + byHasDest + " myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") destroyerBranch=" + destroyerBranch + " sChosen=" + sChosen + " sBy=" + sBy + " chosenCard=" + chosen.Card.Id + " chosenBase(atk/rng/arm/hp/max)=" + atk0 + "/" + rng0 + "/" + arm0 + "/" + hp0 + "/" + max0 + " bystanderCard=" + bystander.Card.Id + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(Hardwired) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " targetSlot=" + sChosen + " via=drv.SimulatePlay energy=" + e0 + " countersBefore[" + S516AAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sChosen);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom c1 = S516AAtomNow();
        int eAfter = ps.Energy, maxEAfter = ps.MaxEnergy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        int ownUnitsAfterCast = V15UnitCount(ctx, me), foeUnitsAfterCast = V15UnitCount(ctx, foe);
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        int expStatHits = destroyerBranch ? 2 : 1, expHits = expStatHits, expTemps = destroyerBranch ? 3 : 2, expArmourDelta = destroyerBranch ? 1 : 0;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && def.Cost == 2 && costPaid == 2 && eAfter == e0 - def.Cost && maxEAfter == 20;
        bool handLeftOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardInfoOk = inDiscard && dAfter == d0 + 1;
        bool noUnitAdded = ownUnitsAfterCast == ownUnits0 && foeUnitsAfterCast == foeUnits0 && FindOnBoard(ctx, me, cardId) == null && FindOnBoard(ctx, me, "SAU5") == null && FindOnBoard(ctx, foe, "SAU5") == null;
        bool statsOk = chosen.IsAlive && chosen.Attack == atk0 + 1 && chosen.RangedAttack == rng0 + 1 && chosen.Armor == arm0 + expArmourDelta && chosen.Health == hp0 && chosen.MaxHealth == max0 && S516ATrN(chosen) == tr0;
        string srcTag = "atombob3:" + cardId + "#1";
        bool tempsOk = S513TmpN(chosen) == tmp0 + expTemps
            && V23HasTemp(chosen, false, "attack", 1, me, true, false, srcTag) && V23HasTemp(chosen, false, "ranged", 1, me, true, false, srcTag)
            && (destroyerBranch ? V23HasTemp(chosen, false, "armour", 1, me, true, false, srcTag) : !S516AHasTempNamed(chosen, "armour"));
        bool bystanderOk = String.Equals(V23Snap(bystander), by0, StringComparison.Ordinal);
        bool warlordsOk = String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool othersOk = bystanderOk && warlordsOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool bo3Ok = S516ABo3Ok(c0, c1, 1, 2, expHits, 0, expStatHits, 0);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers3]·" + cardId;
        int atomLogs = V13Occurrences(atomCast, root);
        int tsbLogs = V13Occurrences(atomCast, "唯一原语 TsbApplyAddStats");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers3_bulk 普通战术 trigger0 buffOthers 扩面第二波结算完成 2 步");
        int dormantLogs = V13Occurrences(atomCast, "休眠残块只入日志、⛔不施加");
        bool firedOk = atomCast.IndexOf("fired=" + expHits + "）", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool atomTextOk = atomLogs > 0 && tsbLogs == expStatHits && summaryLogs >= 1 && dormantLogs >= 1 && firedOk && noLegacyLog;
        bool afterCastOk = prepOk && playOk && energyOk && handLeftOk && noUnitAdded && statsOk && tempsOk && othersOk && rngSame && bo3Ok && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE chosenAfterCast[" + V23Snap(chosen) + "] chosenTemps[" + S516ATemps(chosen) + "] bystanderAfterCast[" + V23Snap(bystander) + "] bystanderTemps[" + S516ATemps(bystander) + "]");
        L(fx + "_AFTER_PLAY_COUNTERS energy=" + e0 + "->" + eAfter + "/" + maxEAfter + " hand=" + h0 + "->" + hAfter + " inDiscard=" + inDiscard + " discardInfoOk=" + discardInfoOk + " rngIdx=" + rngIdx0 + "->" + rngIdx1 + " atomLogs=" + atomLogs + " tsbLogs=" + tsbLogs + " summaryLogs=" + summaryLogs + " dormantLogs=" + dormantLogs + " firedOk=" + firedOk + " countersAfterPlay[" + S516AAtomText(c1) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, c1) + "]");
        L(fx + " atomEventsAfterPlay:" + atomCast);

        // ── 自己回合末：PTS（untilPlayerTurnStart）应仍在 ──
        S516AAtom cBeforeEnd = S516AAtomNow();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterEnd = S516AAtomNow();
        int activeAfterEnd = ctx.Active;
        bool heldAtOwnEnd = chosen.IsAlive && chosen.Attack == atk0 + 1 && chosen.RangedAttack == rng0 + 1 && chosen.Armor == arm0 + expArmourDelta && chosen.Health == hp0 && chosen.MaxHealth == max0 && S513TmpN(chosen) == tmp0 + expTemps && S516ATrN(chosen) == tr0;
        bool othersStill = String.Equals(V23Snap(bystander), by0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool frozenEnd = S516AOwnFrozen(cBeforeEnd, cAfterEnd);
        bool ownEndOk = activeAfterEnd == foe && heldAtOwnEnd && othersStill && frozenEnd;
        L(fx + "_AFTER_OWN_ENDTURN active=" + activeAfterEnd + " (expect " + foe + ") turn=" + ctx.Turn + " chosen[" + V23Snap(chosen) + "] chosenTemps[" + S516ATemps(chosen) + "] bystander[" + V23Snap(bystander) + "] heldAtOwnEnd=" + heldAtOwnEnd + " othersStill=" + othersStill + " frozen=" + frozenEnd + " ownEndOk=" + ownEndOk);

        // ── 对手回合开始 → 对手回合末 → 己方下个回合开始：PTS 到期撤（不跑 AI；不依赖 tail）──
        int evRev = ctx.Events.Count;
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool oppTurnBegan = ctx.Active == foe; int turnAfterFoeBegin = ctx.Turn;
        bool heldAtOppTurnStart = chosen.IsAlive && chosen.Attack == atk0 + 1 && chosen.RangedAttack == rng0 + 1 && chosen.Armor == arm0 + expArmourDelta && chosen.Health == hp0 && chosen.MaxHealth == max0 && S513TmpN(chosen) == tmp0 + expTemps && S516ATrN(chosen) == tr0;
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        bool backToMe = ctx.Active == me;
        S516AAtom cBeforeOwnTurn = S516AAtomNow();
        int turnBeforeOwnBegin = ctx.Turn;
        int rngRev0 = ctx.RandomNumbersIndex;
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterOwnTurn = S516AAtomNow();
        bool ownDeferred = ctx.PendingTurnDraw;
        int activeAtOwnNext = ctx.Active, turnAtOwnNext = ctx.Turn;
        bool reverted = chosen.IsAlive && chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.Armor == arm0 && chosen.Health == hp0 && chosen.MaxHealth == max0 && S513TmpN(chosen) == tmp0 && S516ATrN(chosen) == tr0;
        bool bystanderAfterRev = String.Equals(V23Snap(bystander), by0, StringComparison.Ordinal);
        bool frozenRev = S516AOwnFrozen(cBeforeOwnTurn, cAfterOwnTurn);
        bool afterEndOk = ownEndOk && oppTurnBegan && heldAtOppTurnStart && backToMe && activeAtOwnNext == me && turnAtOwnNext == turnBeforeOwnBegin + 1 && reverted && bystanderAfterRev && frozenRev;
        bool fullOk = afterCastOk && afterEndOk;
        L(fx + "_AFTER_OWN_NEXT_TURN_START active=" + activeAtOwnNext + " (expect " + me + ") oppTurnBegan=" + oppTurnBegan + " turnAfterFoeBegin=" + turnAfterFoeBegin + " backToMe=" + backToMe + " turn=" + turnBeforeOwnBegin + "->" + turnAtOwnNext + " ownDeferred=" + ownDeferred + " chosen[" + V23Snap(chosen) + "] chosenTemps[" + S516ATemps(chosen) + "] bystander[" + V23Snap(bystander) + "] reverted=" + reverted + " bystanderStill=" + bystanderAfterRev + " rngIdx=" + rngRev0 + "->" + ctx.RandomNumbersIndex + " frozen=" + frozenRev + " afterEndOk=" + afterEndOk + " fullOk=" + fullOk);
        L(fx + " eventsPtsRevert:" + EventsSince(ctx, evRev));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + (destroyerBranch ? "HARDWIRED_DESTRUCTION_DESTROYER_ALLY_PTS_ATTACK1_RANGED1_ARMOUR1_THREE_TEMPS" : "HARDWIRED_DESTRUCTION_PLAIN_ALLY_PTS_ATTACK1_RANGED1_TWO_TEMPS_NO_ARMOUR") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " destroyerBranch=" + destroyerBranch + " directSimulatePlay=1 simSlot=" + sChosen + " via=drv.SimulatePlay descFullyParsed=" + EffectText.IsFullyParsed(def.Desc ?? "")
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + maxEAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " discardInfoOk=" + discardInfoOk + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnits0 + " ownUnitsAfterPlay=" + ownUnitsAfterCast + " foeUnitsBefore=" + foeUnits0 + " foeUnitsAfterPlay=" + foeUnitsAfterCast + " summonedSAU5OnBoard=" + ((FindOnBoard(ctx, me, "SAU5") != null || FindOnBoard(ctx, foe, "SAU5") != null) ? "True" : "False")
            + " chosenCard=" + chosen.Card.Id + " chosenSlot=" + sChosen + " chosenHasDestroyer=" + chosenHasDest + " chosenAtk=" + atk0 + "->" + chosen.Attack + " chosenRng=" + rng0 + "->" + chosen.RangedAttack + " chosenArmour=" + arm0 + "->" + chosen.Armor + " chosenHp=" + hp0 + "/" + max0 + "->" + chosen.Health + "/" + chosen.MaxHealth + " chosenTemps=" + tmp0 + "->" + S513TmpN(chosen) + " expectedTemps=" + (tmp0 + expTemps) + " chosenTraitRecs=" + tr0 + "->" + S516ATrN(chosen)
            + " tempAttack1Pts=" + V23HasTemp(chosen, false, "attack", 1, me, true, false, srcTag) + " tempRanged1Pts=" + V23HasTemp(chosen, false, "ranged", 1, me, true, false, srcTag) + " tempArmour1Pts=" + V23HasTemp(chosen, false, "armour", 1, me, true, false, srcTag) + " hasAnyArmourTemp=" + S516AHasTempNamed(chosen, "armour") + " srcNeedle=" + srcTag
            + " bystanderCard=" + bystander.Card.Id + " bystanderSlot=" + sBy + " bystanderHasDestroyer=" + byHasDest + " bystanderUntouched=" + bystanderOk + " myWarlordUntouched=" + String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) + " foeWarlordUntouched=" + String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal)
            + " rngBeforePlay=" + rngIdx0 + " rngAfterPlay=" + rngIdx1 + " rngSame=" + rngSame + " atomLogs=" + atomLogs + " tsbLogs=" + tsbLogs + " summaryLogs=" + summaryLogs + " dormantLogs=" + dormantLogs + " firedOk=" + firedOk + " noLegacyLog=" + noLegacyLog
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handLeftOk=" + handLeftOk + " noUnitAdded=" + noUnitAdded + " statsOk=" + statsOk + " tempsOk=" + tempsOk + " bystanderOk=" + bystanderOk + " warlordsOk=" + warlordsOk + " othersOk=" + othersOk + " bo3DeltaOk=" + bo3Ok + " atomTextOk=" + atomTextOk + " afterCastOk=" + afterCastOk
            + " activeAfterEnd=" + activeAfterEnd + " heldAtOwnEnd=" + heldAtOwnEnd + " ownEndOk=" + ownEndOk + " oppTurnBegan=" + oppTurnBegan + " heldAtOppTurnStart=" + heldAtOppTurnStart + " backToMe=" + backToMe + " activeAtOwnNext=" + activeAtOwnNext + " ownDeferred=" + ownDeferred + " chosenAfterRevert[" + V23Snap(chosen) + "] reverted=" + reverted + " bystanderStill=" + bystanderAfterRev + " frozenEnd=" + frozenEnd + " frozenRev=" + frozenRev + " afterEndOk=" + afterEndOk + " afterPlayOk=" + afterCastOk + " fullOk=" + fullOk
            + " countersBefore[" + S516AAtomText(c0) + "] countersAfterPlay[" + S516AAtomText(c1) + "] countersAfterEndTurn[" + S516AAtomText(cAfterEnd) + "] countersAfterOwnNextTurnStart[" + S516AAtomText(cAfterOwnTurn) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, c1) + "] deltaOwnEndTurn[" + S516AAtomDeltaText(cBeforeEnd, cAfterEnd) + "] deltaOwnNextTurnStart[" + S516AAtomDeltaText(cBeforeOwnTurn, cAfterOwnTurn) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S516A_HARDWIRED_realHand_realSimulatePlay_targetOwnChosenSlot_buffothers3Order6; ta30flagged_direct_ta90conditional_destroyer680; PTS_attack+1_ranged+1_plus_armour+1_only_if_destroyer; dormantDamage1_and_summonSAU5_notApplied; survivesOwnEndTurn_revertsAtOwnNextTurnStart; not_acceptance");
        L(fx + " atomCountersTextAfter=" + S516AAtomText(S516AAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  BUFFOTHERS3 2/3 · ATOM_S516A_GOF36_INF（步兵 chosen）· ATOM_S516A_GOF36_VEHICLE（载具 chosen）
    //   卡：GOF36 Scrag 'Em（可见；费2 targeted1；非 ephemeral；spellType0 Normal）。truth：lg0 ca30 buffOthers ta30 bt3 trait460 flank fm=1；lg1 ta90 friendlyUnits1 includeMinions1 keywordFilter10(Vehicle) bt3 trait980 vanguard fm=1；
    //       两行同行休眠 damage{1,1,type0}、buff.armourChange=1/healthChange=3/healthValueOptions=17（bt3 不施加的残键）。
    //   真卡摆盘（均己方真 CardDef 直摆，me 座位；督军天然在场）：INF chosen=BL2 Black Legionary(Infantry keywordId5，3/3/0/2 plain)@槽3；旁观 ASH61 Weapons Platform(Vehicle keywordId10，0/3/0/3，无关键词/触发)@槽5。
    //                                                                VEHICLE chosen=ASH61 Weapons Platform(Vehicle kwId10，abilityTriggers=[])@槽3；旁观第二张 ASH61（另一个真 CardInstance，0/3/0/3，同为纯载具）@槽5。
    //   入口：drv.SimulatePlay(engineHandIdx, sChosen) → Pump → Wait1.5s → Pump。
    //   施放期望（afterPlayOk=afterCastOk）：playCode=0；energy 20→18 付2；非 ephemeral：手牌 1→0 且 inDiscard、discard+1；不落场、双方单位数不变；RNG 不变；
    //     两分支 chosen 面板全不变（Attack/Ranged/Armour/Health/MaxHealth 均基线；休眠 armour+1/health+3 不施加），TempBuffs 仍基线 tmp0(0)（永久词不建 Temp），无任何 Temp 条目；
    //       INF：仅 flank：Has("flank")=true、KwValue 0→1、TraitEffects 0→1 且恰一条 timingBits0 永久 value1（V21RecCountT("flank",0)==1、V21RecOkT("flank",1,0)）；vanguard 仍无（Has=false、KwValue0、记录0）；
    //       VEHICLE：flank 同上 + vanguard：Has("vanguard")=true、KwValue 0→1、TraitEffects 0→2（flank+vanguard 各一条 timing0 value1；V21RecOkT 两者 true）；
    //       旁观另一辆载具（INF 的 ASH61 / VEHICLE 的第二张 ASH61）V23Snap 逐字不变（row1 ta90 只点 chosen，不是全体载具）；己方督军/敌督军 V23Snap 逐字不变；
    //       计数 Δ：runs+1 steps+2 hits=(1|2) declined0 drift0 statHits0 traitHits=(1|2)；BuffOthers2/enchant/v23 九/旧聚合/旧 lane 全 Δ0；
    //       原子日志：原子引擎[BuffOthers3]·GOF36·step0（永久 addTrait flank(460)…唯一原语 TbApplyTrait）/step1（vanguard(980)，0 或 1 目标）/final 2 步 fired=(1|2)；休眠残键只入日志、⛔不施加[attr m=0 r=0 a=1 h=3…]≥1；无旧正文 战术卡：「。
    //   回合末（afterEndOk）：RuleCore.EndTurn+Pump 同步读 → Active==foe；chosen 面板仍全基线、Temp 仍 tmp0；flank（及 VEHICLE 的 vanguard）仍在、记录数/永久位不变；旁观仍不变；本帧计数冻结（S516AOwnFrozen）。
    //     fullOk=afterPlayOk&&afterEndOk。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516AGof36Inf(BattleDriver drv) { return S516ARunGof36Core(drv, "ATOM_S516A_GOF36_INF", false); }
    static IEnumerator RunS516AGof36Vehicle(BattleDriver drv) { return S516ARunGof36Core(drv, "ATOM_S516A_GOF36_VEHICLE", true); }

    static IEnumerator S516ARunGof36Core(BattleDriver drv, string fx, bool vehicleBranch)
    {
        string cardId = S516AGof36Id;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var infDef = FindCard("BL2"); var vehDef = FindCard("ASH61");
        if (def == null || infDef == null || vehDef == null) { E(fx + ": CardDatabase 缺真卡 GOF36/BL2/ASH61 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sChosen = BoardSlots.SlotOf(BoardSlots.Left, 0);    // 3
        int sBy = BoardSlots.SlotOf(BoardSlots.Right, 0);       // 5
        var chosen = V11InjectEnemyUnit(ctx, me, sChosen, vehicleBranch ? vehDef : infDef);
        var bystander = V11InjectEnemyUnit(ctx, me, sBy, vehDef);
        if (chosen == null || bystander == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 sChosen=" + sChosen + " sBy=" + sBy); yield break; }
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, max0 = chosen.MaxHealth, tmp0 = S516ATmpN(chosen), tr0 = S516ATrN(chosen);
        int flankKw0 = chosen.KwValue("flank"), vangKw0 = chosen.KwValue("vanguard");
        string chosen0 = V23Snap(chosen), by0 = V23Snap(bystander), wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && chosen.IsAlive && bystander.IsAlive && !chosen.IsRemnant && !bystander.IsRemnant
            && chosen.OwnerSeat == me && bystander.OwnerSeat == me && ReferenceEquals(ps.Board[sChosen], chosen) && ReferenceEquals(ps.Board[sBy], bystander)
            && sChosen != sBy && sChosen != BoardSpec.WarlordSlot && sBy != BoardSpec.WarlordSlot
            && chosen.Card.KeywordId == (vehicleBranch ? 10 : 5) && bystander.Card.KeywordId == 10 && tmp0 == 0 && tr0 == 0 && flankKw0 == 0 && vangKw0 == 0 && !chosen.Has("flank") && !chosen.Has("vanguard") && S513TmpN(bystander) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnits0 = V15UnitCount(ctx, me), foeUnits0 = V15UnitCount(ctx, foe);
        S516AAtom c0 = S516AAtomNow();
        string parseInfo = S516AParseInfo(def);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " baselineSnaps: chosen[" + chosen0 + "] chosenKeywordId=" + chosen.Card.KeywordId + " flankKw=" + flankKw0 + " vanguardKw=" + vangKw0 + " bystander[" + by0 + "] bystanderKeywordId=" + bystander.Card.KeywordId + " myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "]");
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") vehicleBranch=" + vehicleBranch + " sChosen=" + sChosen + " sBy=" + sBy + " chosenCard=" + chosen.Card.Id + " chosenBase(atk/rng/arm/hp/max)=" + atk0 + "/" + rng0 + "/" + arm0 + "/" + hp0 + "/" + max0 + " bystanderCard=" + bystander.Card.Id + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(GOF36) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " targetSlot=" + sChosen + " via=drv.SimulatePlay energy=" + e0 + " countersBefore[" + S516AAtomText(c0) + "]");
        int playCode = drv.SimulatePlay(engineHandIdx, sChosen);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom c1 = S516AAtomNow();
        int eAfter = ps.Energy, maxEAfter = ps.MaxEnergy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        int ownUnitsAfterCast = V15UnitCount(ctx, me), foeUnitsAfterCast = V15UnitCount(ctx, foe);
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        int expTraitHits = vehicleBranch ? 2 : 1, expHits = expTraitHits, expTraitRecs = expTraitHits;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && def.Cost == 2 && costPaid == 2 && eAfter == e0 - def.Cost && maxEAfter == 20;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && !inHand && inDiscard && V18InDiscard(ctx, me, inst) && dAfter == d0 + 1;
        bool noUnitAdded = ownUnitsAfterCast == ownUnits0 && foeUnitsAfterCast == foeUnits0 && FindOnBoard(ctx, me, cardId) == null;
        bool statsOk = chosen.IsAlive && chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.Armor == arm0 && chosen.Health == hp0 && chosen.MaxHealth == max0;
        bool tempsOk = S513TmpN(chosen) == tmp0 && !S516AHasTempNamed(chosen, "flank") && !S516AHasTempNamed(chosen, "vanguard") && !S516AHasTempNamed(chosen, "armour") && !S516AHasTempNamed(chosen, "health");
        bool flankOk = chosen.Has("flank") && chosen.KwValue("flank") == flankKw0 + 1 && V21RecCountT(chosen, "flank", 0) == 1 && V21RecOkT(chosen, "flank", 1, 0);
        bool vanguardOk = vehicleBranch
            ? (chosen.Has("vanguard") && chosen.KwValue("vanguard") == vangKw0 + 1 && V21RecCountT(chosen, "vanguard", 0) == 1 && V21RecOkT(chosen, "vanguard", 1, 0))
            : (!chosen.Has("vanguard") && chosen.KwValue("vanguard") == vangKw0 && V21RecCountT(chosen, "vanguard", 0) == 0);
        bool recOk = S516ATrN(chosen) == tr0 + expTraitRecs;
        bool bystanderOk = String.Equals(V23Snap(bystander), by0, StringComparison.Ordinal);
        bool warlordsOk = String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool othersOk = bystanderOk && warlordsOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool bo3Ok = S516ABo3Ok(c0, c1, 1, 2, expHits, 0, 0, expTraitHits);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers3]·" + cardId;
        int atomLogs = V13Occurrences(atomCast, root);
        int tbLogs = V13Occurrences(atomCast, "唯一原语 TbApplyTrait");
        int flankLogs = V13Occurrences(atomCast, "flank(460)");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers3_bulk 普通战术 trigger0 buffOthers 扩面第二波结算完成 2 步");
        int dormantLogs = V13Occurrences(atomCast, "休眠残键只入日志、⛔不施加[attr m=0 r=0 a=1 h=3");
        bool firedOk = atomCast.IndexOf("fired=" + expHits + "）", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool atomTextOk = atomLogs > 0 && tbLogs == expHits && flankLogs >= 1 && summaryLogs >= 1 && dormantLogs >= 1 && firedOk && noLegacyLog;
        bool afterCastOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && statsOk && tempsOk && flankOk && vanguardOk && recOk && othersOk && rngSame && bo3Ok && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE chosenAfterCast[" + V23Snap(chosen) + "] chosenTemps[" + S516ATemps(chosen) + "] bystanderAfterCast[" + V23Snap(bystander) + "]");
        L(fx + "_AFTER_PLAY_COUNTERS energy=" + e0 + "->" + eAfter + "/" + maxEAfter + " hand=" + h0 + "->" + hAfter + " inDiscard=" + inDiscard + " rngIdx=" + rngIdx0 + "->" + rngIdx1 + " atomLogs=" + atomLogs + " tbLogs=" + tbLogs + " flankLogs=" + flankLogs + " summaryLogs=" + summaryLogs + " dormantLogs=" + dormantLogs + " firedOk=" + firedOk + " countersAfterPlay[" + S516AAtomText(c1) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, c1) + "]");
        L(fx + " atomEventsAfterPlay:" + atomCast);

        // ── 回合末：永久词/记录保持，面板仍基线，Temp 仍 0 ──
        S516AAtom cBeforeEnd = S516AAtomNow();
        int evPostEnd = ctx.Events.Count;
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterEnd = S516AAtomNow();
        int activeAfterEnd = ctx.Active;
        bool persistStats = chosen.IsAlive && chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.Armor == arm0 && chosen.Health == hp0 && chosen.MaxHealth == max0 && S513TmpN(chosen) == tmp0;
        bool persistFlank = chosen.Has("flank") && chosen.KwValue("flank") == flankKw0 + 1 && V21RecCountT(chosen, "flank", 0) == 1 && V21RecOkT(chosen, "flank", 1, 0);
        bool persistVang = vehicleBranch
            ? (chosen.Has("vanguard") && chosen.KwValue("vanguard") == vangKw0 + 1 && V21RecCountT(chosen, "vanguard", 0) == 1 && V21RecOkT(chosen, "vanguard", 1, 0))
            : (!chosen.Has("vanguard") && chosen.KwValue("vanguard") == vangKw0 && V21RecCountT(chosen, "vanguard", 0) == 0);
        bool persistRec = S516ATrN(chosen) == tr0 + expTraitRecs;
        bool byStill = String.Equals(V23Snap(bystander), by0, StringComparison.Ordinal);
        bool frozenEnd = S516AOwnFrozen(cBeforeEnd, cAfterEnd);
        bool afterEndOk = activeAfterEnd == foe && persistStats && persistFlank && persistVang && persistRec && byStill && frozenEnd;
        bool fullOk = afterCastOk && afterEndOk;
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " (expect " + foe + ") turn=" + ctx.Turn + " chosen[" + V23Snap(chosen) + "] chosenTemps[" + S516ATemps(chosen) + "] bystander[" + V23Snap(bystander) + "] persistStats=" + persistStats + " persistFlank=" + persistFlank + " persistVanguard=" + persistVang + " persistRecs=" + persistRec + " bystanderStill=" + byStill + " frozen=" + frozenEnd + " afterEndOk=" + afterEndOk + " fullOk=" + fullOk);
        L(fx + " eventsEndTurn:" + EventsSince(ctx, evPostEnd));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + (vehicleBranch ? "GOF36_SCRAG_EM_VEHICLE_CHOSEN_PERMANENT_FLANK_AND_VANGUARD_STATS_UNCHANGED" : "GOF36_SCRAG_EM_INFANTRY_CHOSEN_PERMANENT_FLANK_ONLY_VANGUARD_NOT_GRANTED") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " vehicleBranch=" + vehicleBranch + " directSimulatePlay=1 simSlot=" + sChosen + " via=drv.SimulatePlay descFullyParsed=" + EffectText.IsFullyParsed(def.Desc ?? "")
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + maxEAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnits0 + " ownUnitsAfterPlay=" + ownUnitsAfterCast + " foeUnitsBefore=" + foeUnits0 + " foeUnitsAfterPlay=" + foeUnitsAfterCast
            + " chosenCard=" + chosen.Card.Id + " chosenSlot=" + sChosen + " chosenKeywordId=" + chosen.Card.KeywordId + " chosenAtk=" + atk0 + "->" + chosen.Attack + " chosenRng=" + rng0 + "->" + chosen.RangedAttack + " chosenArmour=" + arm0 + "->" + chosen.Armor + " chosenHp=" + hp0 + "/" + max0 + "->" + chosen.Health + "/" + chosen.MaxHealth + " chosenTemps=" + tmp0 + "->" + S513TmpN(chosen) + " chosenTraitRecs=" + tr0 + "->" + S516ATrN(chosen) + " expectedTraitRecs=" + expTraitRecs + " flankKw=" + flankKw0 + "->" + chosen.KwValue("flank") + " hasFlank=" + chosen.Has("flank") + " vanguardKw=" + vangKw0 + "->" + chosen.KwValue("vanguard") + " hasVanguard=" + chosen.Has("vanguard") + " flankRecCountT0=" + V21RecCountT(chosen, "flank", 0) + " vanguardRecCountT0=" + V21RecCountT(chosen, "vanguard", 0)
            + " bystanderCard=" + bystander.Card.Id + " bystanderSlot=" + sBy + " bystanderKeywordId=" + bystander.Card.KeywordId + " bystanderUntouched=" + bystanderOk + " myWarlordUntouched=" + String.Equals(V23Snap(wMy), wMy0, StringComparison.Ordinal) + " foeWarlordUntouched=" + String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal)
            + " rngBeforePlay=" + rngIdx0 + " rngAfterPlay=" + rngIdx1 + " rngSame=" + rngSame + " atomLogs=" + atomLogs + " tbLogs=" + tbLogs + " flankLogs=" + flankLogs + " summaryLogs=" + summaryLogs + " dormantLogs=" + dormantLogs + " firedOk=" + firedOk + " noLegacyLog=" + noLegacyLog
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " statsOk=" + statsOk + " tempsOk=" + tempsOk + " flankOk=" + flankOk + " vanguardOk=" + vanguardOk + " recOk=" + recOk + " bystanderOk=" + bystanderOk + " warlordsOk=" + warlordsOk + " othersOk=" + othersOk + " bo3DeltaOk=" + bo3Ok + " atomTextOk=" + atomTextOk + " afterCastOk=" + afterCastOk
            + " activeAfterEnd=" + activeAfterEnd + " persistStats=" + persistStats + " persistFlank=" + persistFlank + " persistVanguard=" + persistVang + " persistRecs=" + persistRec + " bystanderStill=" + byStill + " frozen=" + frozenEnd + " afterEndOk=" + afterEndOk + " afterPlayOk=" + afterCastOk + " fullOk=" + fullOk
            + " countersBefore[" + S516AAtomText(c0) + "] countersAfterPlay[" + S516AAtomText(c1) + "] countersAfterEndTurn[" + S516AAtomText(cAfterEnd) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, c1) + "] deltaEndTurn[" + S516AAtomDeltaText(cBeforeEnd, cAfterEnd) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S516A_GOF36_realHand_realSimulatePlay_targetOwnChosenSlot_buffothers3Order6; row0_ta30_chosen_permanent_flank; row1_ta90_chosen_only_vehicle_kwId10_permanent_vanguard; dormantArmour1_Health3_vo17_and_damage1_notApplied; KwsValue1_not2; persistsAfterOwnEndTurn; not_acceptance");
        L(fx + " atomCountersTextAfter=" + S516AAtomText(S516AAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    //  BUFFOTHERS3 3/3 · ATOM_S516A_MOA（自然 drv.SimulatePlay(idx,-1)）· ATOM_S516A_MOA_CHOSEN_ENEMY（补充：显式 chosen=敌方单位，仍只作用己方督军）
    //   卡：隐藏 55b8e3d2040f86d4190ffb1a91abb5ed Master of Arms，费0 targeted=0，非 ephemeral；truth：lg0 ca30 buffOthers ta120(friendlyUnits1 includeSpells1 maxTargets1,pa10死字段) bt3 trait350 blast traitValue2 untilEndOfTurn=1；
    //        lg1 ca30 buffOthers ta120 同旗标 bt1 untilEndOfTurn=1 meleeAttackChange=1；两行同行休眠 damage{min1,max3,type5 Random,valueOptions90} 不读不掷。
    //   真卡摆盘（均真 CardDef 直摆）：己方督军 ASH1（动态基线 atk/rng/arm/hp，应无 blast/tmp0/tr0）@槽4；己方旁观部队 BL2 Black Legionary(3/3/0/2 plain)@槽3；敌方旁观部队 BL2(3/3/0/2 plain)@槽6；敌方督军 GOF27/29 @槽4（动态基线）。
    //   入口：主场景 drv.SimulatePlay(engineHandIdx,-1)（targeted0 非点定）。补充场景 S516APlayWithChosen：RuleCore.PlayCard(ctx, me, engineHandIdx, sEnemy, chosen=foeUnit BL2)+drv.RefreshAll（公开重载，与 DoPlay 同调用；不写私有状态；directSimulatePlay=0 explicitChosenPlayCard=1）。
    //   期望（afterPlayOk=afterCastOk）：playCode=0；energy 20→20（cost0，MaxEnergy 仍20）；非 ephemeral：手牌 1→0 进弃牌 discard+1；不落场/不新增单位；RNG 不变（休眠随机伤害不掷）；
    //     仅己方督军：Attack hAtk0+1（melee+1 EOT 经 TempBuff 投影）；RangedAttack/Armor/Health/MaxHealth 不变；KwValue("blast") hBlast0+2（0→2）；
    //       TempBuffs hTmp0→hTmp0+2：N:attack=1（IsKeyword=false、Owner=TargetOwner=me、UntilMyNextTurn=false[EOT]、非 Permanent/Extrinsic、TraitRec null、Src 含 atombob3:<id>#1）；
    //                                   K:blast=2（IsKeyword=true、Value2、Owner=TargetOwner=me、UntilMyNextTurn=false、非 Permanent/Extrinsic、TraitRec 非空、Src 含 B476|<id>）；
    //       TraitEffects hTr0→hTr0+1 且恰一条 blast timingBits1 value2 限时（V21RecCountT(wMy,"blast",1)==1、V21RecOkT(wMy,"blast",2,1)），Attack 的 stat buff 不建 TraitRec；
    //     己方旁观 BL2、敌方 BL2（补充场景即 chosen 对象）、敌方督军 V23Snap 逐字不变（chosen=enemy 不被作用）；无人掉血（休眠 damage{1..3 type5 vo90} 不施放，HP 全不变）；
    //     计数 Δ：runs+1 steps+2 hits2 declined0 drift0 statHits1 traitHits1；BuffOthers2/enchant/v23 九/旧聚合/旧 lane 全 Δ0；
    //     原子日志：原子引擎[BuffOthers3]·<id>·step0（blast(350) traitValue=2 …唯一原语 TbApplyTrait）/step1（melee+1 …唯一原语 TsbApplyAddStats(同倍率行副本)）/final 2 步 fired=2；
    //       「休眠残块只入日志、⛔不施加」≥1 且含 damage{1..3 type=5 vo=90}；无旧正文 战术卡：「。
    //   到期（afterEndOk）：RuleCore.EndTurn+Pump 同步读 → Active==foe；督军 Attack 回 hAtk0、KwValue("blast") 回 hBlast0(0)、Has("blast")=false、TempBuffs 回 hTmp0、TraitRecs 回 hTr0、Ranged/Armor/Health/Max 不变；
    //     己方旁观/敌方 BL2/敌方督军仍逐字不变；本帧计数冻结。fullOk=afterPlayOk&&afterEndOk。
    // ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
    static IEnumerator RunS516AMoa(BattleDriver drv) { return S516ARunMoaCore(drv, "ATOM_S516A_MOA", false); }
    static IEnumerator RunS516AMoaChosenEnemy(BattleDriver drv) { return S516ARunMoaCore(drv, "ATOM_S516A_MOA_CHOSEN_ENEMY", true); }

    static IEnumerator S516ARunMoaCore(BattleDriver drv, string fx, bool explicitEnemyChosen)
    {
        string cardId = S516AMoaId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }
        var def = FindCard(cardId); var allyDef = FindCard("BL2"); var enemyDef = FindCard("BL2");
        if (def == null || allyDef == null || enemyDef == null) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/BL2 ⇒ 如实中止"); yield break; }
        RaiseEnergy(ctx, me);
        int cleared = V11ClearMinions(ctx);
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }
        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);       // 3
        int sEnemy = BoardSlots.SlotOf(BoardSlots.Right, 1);     // 6
        var ownAlly = V11InjectEnemyUnit(ctx, me, sAlly, allyDef);
        var foeUnit = V11InjectEnemyUnit(ctx, foe, sEnemy, enemyDef);
        if (ownAlly == null || foeUnit == null) { E(fx + "_NOT_HIT_SETUP: 见证注入失败 sAlly=" + sAlly + " sEnemy=" + sEnemy); yield break; }
        int hAtk0 = wMy.Attack, hRng0 = wMy.RangedAttack, hArm0 = wMy.Armor, hHp0 = wMy.Health, hMhp0 = wMy.MaxHealth, hTmp0 = S516ATmpN(wMy), hTr0 = S516ATrN(wMy), hBlast0 = wMy.KwValue("blast");
        int fAtk0 = wFoe.Attack, fHp0 = wFoe.Health, fTmp0 = S516ATmpN(wFoe), fTr0 = S516ATrN(wFoe);
        string wMy0 = V23Snap(wMy), wFoe0 = V23Snap(wFoe), ally0 = V23Snap(ownAlly), foeUnit0 = V23Snap(foeUnit);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ownAlly.IsAlive && foeUnit.IsAlive && !ownAlly.IsRemnant && !foeUnit.IsRemnant
            && ownAlly.OwnerSeat == me && foeUnit.OwnerSeat == foe && ReferenceEquals(ps.Board[sAlly], ownAlly) && ReferenceEquals(os.Board[sEnemy], foeUnit)
            && sAlly != BoardSpec.WarlordSlot && sEnemy != BoardSpec.WarlordSlot && hTmp0 == 0 && hTr0 == 0 && hBlast0 == 0 && !wMy.Has("blast")
            && !ownAlly.Has("blast") && foeUnit.KwValue("blast") == 0 && S513TmpN(ownAlly) == 0 && S513TmpN(foeUnit) == 0;
        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count, ownUnits0 = V15UnitCount(ctx, me), foeUnits0 = V15UnitCount(ctx, foe);
        S516AAtom c0 = S516AAtomNow();
        string parseInfo = S516AParseInfo(def);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " desc=" + (def.Desc ?? ""));
        L(fx + " parseReadOnly: " + parseInfo);
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] foeWarlord[" + wFoe0 + "] ownAllyBL2[" + ally0 + "] foeUnitBL2[" + foeUnit0 + "] heroBase(atk/rng/arm/hp/max/tmp/tr/blast)=" + hAtk0 + "/" + hRng0 + "/" + hArm0 + "/" + hHp0 + "/" + hMhp0 + "/" + hTmp0 + "/" + hTr0 + "/" + hBlast0);
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + " removedIds=(" + removedIds + ") explicitEnemyChosen=" + explicitEnemyChosen + " sAlly=" + sAlly + " sEnemy=" + sEnemy + " myWarlordCard=" + (wMy.Card != null ? wMy.Card.Id : "?") + " foeWarlordCard=" + (wFoe.Card != null ? wFoe.Card.Id : "?") + " foeWarlordHp=" + fHp0 + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(MasterOfArms) 后 Hand.IndexOf(inst)<0"); yield break; }
        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + (explicitEnemyChosen ? (" chosenSlot=" + sEnemy + " chosenUnit=foeUnitBL2 via=S516APlayWithChosen(RuleCore.PlayCard_chosen)+drv.RefreshAll") : " targetSlot=-1 via=drv.SimulatePlay") + " energy=" + e0 + " countersBefore[" + S516AAtomText(c0) + "]");
        int playCode = explicitEnemyChosen ? S516APlayWithChosen(drv, ctx, me, engineHandIdx, sEnemy, foeUnit) : drv.SimulatePlay(engineHandIdx, -1);
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);
        S516AAtom c1 = S516AAtomNow();
        int eAfter = ps.Energy, maxEAfter = ps.MaxEnergy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        int ownUnitsAfterCast = V15UnitCount(ctx, me), foeUnitsAfterCast = V15UnitCount(ctx, foe);
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        int costPaid = e0 - eAfter;
        bool playOk = playCode == RuleCodes.OK;
        bool energyOk = e0 == 20 && def.Cost == 0 && costPaid == 0 && eAfter == 20 && maxEAfter == 20;
        bool handDiscardOk = h0 == 1 && hAfter == 0 && !inHand && inDiscard && V18InDiscard(ctx, me, inst) && dAfter == d0 + 1;
        bool noUnitAdded = ownUnitsAfterCast == ownUnits0 && foeUnitsAfterCast == foeUnits0 && FindOnBoard(ctx, me, cardId) == null;
        bool heroStatsOk = wMy.IsAlive && wMy.Attack == hAtk0 + 1 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && wMy.Health == hHp0 && wMy.MaxHealth == hMhp0;
        bool heroBlastOk = wMy.Has("blast") && wMy.KwValue("blast") == hBlast0 + 2;
        string attackSrcTag = "atombob3:" + cardId + "#1";
        string blastSrcTag = "B476|" + cardId;
        bool heroAttackTempOk = V23HasTemp(wMy, false, "attack", 1, me, false, false, attackSrcTag);
        bool heroBlastTempOk = V23HasTemp(wMy, true, "blast", 2, me, false, true, blastSrcTag);
        bool heroTempsOk = S513TmpN(wMy) == hTmp0 + 2 && heroAttackTempOk && heroBlastTempOk;
        bool heroRecOk = S516ATrN(wMy) == hTr0 + 1 && V21RecCountT(wMy, "blast", 1) == 1 && V21RecOkT(wMy, "blast", 2, 1);
        bool allyOk = String.Equals(V23Snap(ownAlly), ally0, StringComparison.Ordinal);
        bool foeChosenOk = String.Equals(V23Snap(foeUnit), foeUnit0, StringComparison.Ordinal) && foeUnit.Health == foeUnit.MaxHealth && foeUnit.KwValue("blast") == 0 && S513TmpN(foeUnit) == 0;
        bool foeWarlordOk = String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal) && wFoe.Health == fHp0 && wFoe.Attack == fAtk0 && S516ATmpN(wFoe) == fTmp0 && S516ATrN(wFoe) == fTr0;
        bool othersOk = allyOk && foeChosenOk && foeWarlordOk;
        bool rngSame = rngIdx1 == rngIdx0;
        bool bo3Ok = S516ABo3Ok(c0, c1, 1, 2, 2, 0, 1, 1);
        string atomCast = AtomEngineEvents(ctx, evPlay);
        string root = "原子引擎[BuffOthers3]·" + cardId;
        int atomLogs = V13Occurrences(atomCast, root);
        int tsbLogs = V13Occurrences(atomCast, "唯一原语 TsbApplyAddStats");
        int tbLogs = V13Occurrences(atomCast, "唯一原语 TbApplyTrait");
        int blastLogs = V13Occurrences(atomCast, "blast(350) traitValue=2");
        int summaryLogs = V13Occurrences(atomCast, "trigger0_tactic_buffothers3_bulk 普通战术 trigger0 buffOthers 扩面第二波结算完成 2 步");
        int dormantLogs = V13Occurrences(atomCast, "休眠残块只入日志、⛔不施加");
        int dormantDmgLogs = V13Occurrences(atomCast, "damage{1..3 type=5 vo=90}");
        bool firedOk = atomCast.IndexOf("fired=2）", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");
        bool atomTextOk = atomLogs > 0 && tsbLogs == 1 && tbLogs == 1 && blastLogs >= 1 && summaryLogs >= 1 && dormantLogs >= 1 && dormantDmgLogs >= 1 && firedOk && noLegacyLog;
        bool afterCastOk = prepOk && playOk && energyOk && handDiscardOk && noUnitAdded && heroStatsOk && heroBlastOk && heroTempsOk && heroRecOk && othersOk && rngSame && bo3Ok && atomTextOk;
        L(fx + "_AFTER_PLAY_STATE myWarlordAfterCast[" + V23Snap(wMy) + "] myWarlordTemps[" + S516ATemps(wMy) + "] ownAllyAfterCast[" + V23Snap(ownAlly) + "] foeUnitAfterCast[" + V23Snap(foeUnit) + "] foeWarlordAfterCast[" + V23Snap(wFoe) + "]");
        L(fx + "_AFTER_PLAY_COUNTERS energy=" + e0 + "->" + eAfter + "/" + maxEAfter + " hand=" + h0 + "->" + hAfter + " inDiscard=" + inDiscard + " rngIdx=" + rngIdx0 + "->" + rngIdx1 + " heroAttackTempOk=" + heroAttackTempOk + " heroBlastTempOk=" + heroBlastTempOk + " atomLogs=" + atomLogs + " tsbLogs=" + tsbLogs + " tbLogs=" + tbLogs + " blastLogs=" + blastLogs + " summaryLogs=" + summaryLogs + " dormantLogs=" + dormantLogs + " dormantDmgLogs=" + dormantDmgLogs + " firedOk=" + firedOk + " countersAfterPlay[" + S516AAtomText(c1) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, c1) + "]");
        L(fx + " atomEventsAfterPlay:" + atomCast);

        // ── 回合末（EOT）：blast 与 attack+1 同时撤，回基线 ──
        S516AAtom cBeforeEnd = S516AAtomNow();
        int evPostEnd = ctx.Events.Count;
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        S516AAtom cAfterEnd = S516AAtomNow();
        int activeAfterEnd = ctx.Active;
        bool reverted = wMy.IsAlive && wMy.Attack == hAtk0 && wMy.RangedAttack == hRng0 && wMy.Armor == hArm0 && wMy.Health == hHp0 && wMy.MaxHealth == hMhp0
            && wMy.KwValue("blast") == hBlast0 && !wMy.Has("blast") && S513TmpN(wMy) == hTmp0 && S516ATrN(wMy) == hTr0 && V21RecCountT(wMy, "blast", 1) == 0;
        bool othersStill = String.Equals(V23Snap(ownAlly), ally0, StringComparison.Ordinal) && String.Equals(V23Snap(foeUnit), foeUnit0, StringComparison.Ordinal) && String.Equals(V23Snap(wFoe), wFoe0, StringComparison.Ordinal);
        bool frozenEnd = S516AOwnFrozen(cBeforeEnd, cAfterEnd);
        bool afterEndOk = activeAfterEnd == foe && reverted && othersStill && frozenEnd;
        bool fullOk = afterCastOk && afterEndOk;
        L(fx + "_AFTER_ENDTURN active=" + activeAfterEnd + " (expect " + foe + ") turn=" + ctx.Turn + " myWarlord[" + V23Snap(wMy) + "] myWarlordTemps[" + S516ATemps(wMy) + "] ownAlly[" + V23Snap(ownAlly) + "] foeUnit[" + V23Snap(foeUnit) + "] foeWarlord[" + V23Snap(wFoe) + "] reverted=" + reverted + " othersStill=" + othersStill + " frozen=" + frozenEnd + " afterEndOk=" + afterEndOk + " fullOk=" + fullOk);
        L(fx + " eventsEndTurn:" + EventsSince(ctx, evPostEnd));
        L(fx + "_RESULT fixture=" + fx + " scenario=" + (explicitEnemyChosen ? "MASTER_OF_ARMS_EXPLICIT_CHOSEN_ENEMY_STILL_ONLY_OWN_WARLORD_EOT" : "MASTER_OF_ARMS_NATURAL_PLAY_OWN_WARLORD_ONLY_BLAST2_ATTACK1_EOT") + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " directSimulatePlay=" + (explicitEnemyChosen ? 0 : 1) + " explicitChosenPlayCard=" + (explicitEnemyChosen ? 1 : 0) + (explicitEnemyChosen ? (" chosenArg=foeUnitBL2 slotArg=" + sEnemy + " via=S516APlayWithChosen->RuleCore.PlayCard_chosen+drv.RefreshAll") : " simSlot=-1 via=drv.SimulatePlay") + " descFullyParsed=" + EffectText.IsFullyParsed(def.Desc ?? "")
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " maxEnergyAfter=" + maxEAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + (FindOnBoard(ctx, me, cardId) != null) + " ownUnitsBefore=" + ownUnits0 + " ownUnitsAfterPlay=" + ownUnitsAfterCast + " foeUnitsBefore=" + foeUnits0 + " foeUnitsAfterPlay=" + foeUnitsAfterCast
            + " heroAtk=" + hAtk0 + "->" + wMy.Attack + " expectedHeroAtk=" + (hAtk0 + 1) + " heroRng=" + hRng0 + "->" + wMy.RangedAttack + " heroArmour=" + hArm0 + "->" + wMy.Armor + " heroHp=" + hHp0 + "/" + hMhp0 + "->" + wMy.Health + "/" + wMy.MaxHealth + " heroBlastKw=" + hBlast0 + "->" + wMy.KwValue("blast") + " expectedHeroBlastKw=" + (hBlast0 + 2) + " heroHasBlast=" + wMy.Has("blast") + " heroTemps=" + hTmp0 + "->" + S513TmpN(wMy) + " expectedHeroTemps=" + (hTmp0 + 2) + " heroTraitRecs=" + hTr0 + "->" + S516ATrN(wMy) + " expectedHeroTraitRecs=" + (hTr0 + 1)
            + " heroAttackTempOk=" + heroAttackTempOk + " heroBlastTempOk=" + heroBlastTempOk + " heroBlastRecOk=" + (V21RecCountT(wMy, "blast", 1) == 1 && V21RecOkT(wMy, "blast", 2, 1)) + " attackSrcTag=" + attackSrcTag + " blastSrcTag=" + blastSrcTag
            + " ownAllyCard=BL2 slot=" + sAlly + " ownAllyUntouched=" + allyOk + " foeUnitCard=BL2 slot=" + sEnemy + " foeUnitUntouched=" + foeChosenOk + " foeUnitHp=" + foeUnit.Health + "/" + foeUnit.MaxHealth + " foeUnitAttack=" + foeUnit.Attack + " foeUnitTemps=" + S513TmpN(foeUnit) + " foeWarlordCard=" + (wFoe.Card != null ? wFoe.Card.Id : "?") + " foeWarlordUntouched=" + foeWarlordOk + " foeWarlordHp=" + wFoe.Health + "/" + wFoe.MaxHealth
            + " rngBeforePlay=" + rngIdx0 + " rngAfterPlay=" + rngIdx1 + " rngSame=" + rngSame + " atomLogs=" + atomLogs + " tsbLogs=" + tsbLogs + " tbLogs=" + tbLogs + " blastLogs=" + blastLogs + " summaryLogs=" + summaryLogs + " dormantLogs=" + dormantLogs + " dormantDmgLogs=" + dormantDmgLogs + " firedOk=" + firedOk + " noLegacyLog=" + noLegacyLog
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handDiscardOk=" + handDiscardOk + " noUnitAdded=" + noUnitAdded + " heroStatsOk=" + heroStatsOk + " heroBlastOk=" + heroBlastOk + " heroTempsOk=" + heroTempsOk + " heroRecOk=" + heroRecOk + " allyOk=" + allyOk + " foeChosenOk=" + foeChosenOk + " foeWarlordOk=" + foeWarlordOk + " othersOk=" + othersOk + " bo3DeltaOk=" + bo3Ok + " atomTextOk=" + atomTextOk + " afterCastOk=" + afterCastOk
            + " activeAfterEnd=" + activeAfterEnd + " heroAfterEnd[" + V23Snap(wMy) + "] heroTempsAfterEnd[" + S516ATemps(wMy) + "] reverted=" + reverted + " othersStill=" + othersStill + " frozen=" + frozenEnd + " afterEndOk=" + afterEndOk + " afterPlayOk=" + afterCastOk + " fullOk=" + fullOk
            + " countersBefore[" + S516AAtomText(c0) + "] countersAfterPlay[" + S516AAtomText(c1) + "] countersAfterEndTurn[" + S516AAtomText(cAfterEnd) + "] deltaAfterPlay[" + S516AAtomDeltaText(c0, c1) + "] deltaEndTurn[" + S516AAtomDeltaText(cBeforeEnd, cAfterEnd) + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=S516A_MOA_realHand_" + (explicitEnemyChosen ? "explicitChosenEnemy_publicRuleCorePlayCard" : "realSimulatePlay_idx-1") + "_buffothers3Order6; ta120flagged_direct_OWN_WARLORD_ONLY_blast350val2_EOT_plus_melee+1_EOT; chosenEnemyIgnored_untouched; dormantRandomDamage1to3_type5_vo90_notRolled_notApplied; allBaselineAtEndTurn_frozen; not_acceptance");
        L(fx + " atomCountersTextAfter=" + S516AAtomText(S516AAtomNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
    }

}
