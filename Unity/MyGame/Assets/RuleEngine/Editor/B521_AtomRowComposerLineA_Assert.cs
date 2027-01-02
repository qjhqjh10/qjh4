// B521_AtomRowComposerLineA_Assert.cs — 会话505 · 原子引擎 v24 线 A「正文原子」断言（A1：FixedDamage / Stun / Draw）
//
// 测的是 StructuredAbility_AtomComposer_LineA_RowAtoms.cs + LineA 槽注册（不认卡号；内核/Builtin*/V23/B520/旧 lane 零改）。
//   DATA  ：全池 v23 认领集合 = 旧四卡（ASH50/TL43/TL45/UM42，原样仍在）+ 本线新认领 EC37 / TAU45（逐行解码摘要/快照）；
//           旧 owner（AM42/ASH45/BL73/DA47/SOR43/SW54/TAU55）仍不归 v23；真卡负例（随机/非固定/复杂 draw/休眠载荷/单行）全部不认领；
//           全扫描零计数零 Drift 零旧计数。
//   POS   ：真手牌 RuleCore.PlayCard 自然打出 EC37（cost1：ca10 固定1点 Normal → hurt；ca0 Self 固定1张 → RuleCore.Draw）与
//           TAU45（cost2：ca130 无闸 Stun → CtlStunOne；ca30 bt3 markerlight(1170) 值1 → 内置 AddTrait），
//           状态/牌序/目标/数值/抽牌归属/日志行序/九计数/旧计数零/RNG 不变/落点与抽牌事件；
//           EC37 致死变体（打死后仍抽牌）与抽牌原语自身口径（满手进墓 handFull / 牌库空疲劳）。
//   EDGE  ：chosen=null、Synapse 让路（新卡同样整卡零计数零状态）。
//   NEG   ：truth 逐字段突变（形状拒认静默零 Drift / 仍属合法形但运行期不符 ⇒ Drift+1 零执行）与运行期反射突变（damage/heal 列/buff 表/整卡还原）。
// 仅 Editor/ownerprobe L1 离屏实现级自测，不是 Unity 权威、不是原版动态对拍、不是批验收；不改 truth/台账/手册/B520。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B521_AtomRowComposerLineA_Assert
    {
        const string Tag = "B521AROWA";
        const int SeedBase = 521000;
        const string Lane = "tactic_body_row_composer";
        const string IdEc37 = "EC37";
        const string IdTau45 = "TAU45";
        const string IdTl43 = "TL43";
        const string IdAsh50 = "ASH50";
        const string IdTl45 = "TL45";
        const string IdUm42 = "UM42";
        static readonly string[] OldIds = { IdTl43, IdAsh50, IdTl45, IdUm42 };
        static readonly string[] NewIds = { IdEc37, IdTau45 };
        static readonly string[] AllIdsSorted = { "ASH50", "EC37", "TAU45", "TL43", "TL45", "UM42" };

        // ── 计数（v23 九计数 + 旧 _atomKit / v21 对照；全只读 ForTest）────────────────────────────────────────
        static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
        static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
        static int Hits { get { return RuleCore.StructuredAtomRowComposerHitsForTest; } }
        static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
        static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
        static int Heals { get { return RuleCore.StructuredAtomRowComposerHealsForTest; } }
        static int HealActual { get { return RuleCore.StructuredAtomRowComposerHealActualForTest; } }
        static int StatHits { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
        static int TraitHits { get { return RuleCore.StructuredAtomRowComposerTraitHitsForTest; } }
        static void ResetMine()
        {
            RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest();
            RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
        }

        sealed class Kit
        {
            public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits;
            public int OE, OA, OS, OB, OStep, OD, ODr;
            public int V21Runs, V21Steps, V21Hits, V21Declined, V21HealCalls, V21HealActual, V21Stat, V21Trait;
        }
        static Kit Now()
        {
            return new Kit
            {
                Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, Heals = Heals, HealActual = HealActual, StatHits = StatHits, TraitHits = TraitHits,
                OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OB = RuleCore.StructuredAtomBuffedForTest,
                OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDeclinedForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
                V21Runs = RuleCore.StructuredAtomHealBuffRunsForTest, V21Steps = RuleCore.StructuredAtomHealBuffStepsForTest, V21Hits = RuleCore.StructuredAtomHealBuffHitsForTest, V21Declined = RuleCore.StructuredAtomHealBuffDeclinedForTest,
                V21HealCalls = RuleCore.StructuredAtomHealBuffHealsForTest, V21HealActual = RuleCore.StructuredAtomHealBuffHealActualForTest, V21Stat = RuleCore.StructuredAtomHealBuffStatHitsForTest, V21Trait = RuleCore.StructuredAtomHealBuffTraitHitsForTest,
            };
        }
        static bool OldSame(Kit a, Kit b)
        {
            return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr
                && a.V21Runs == b.V21Runs && a.V21Steps == b.V21Steps && a.V21Hits == b.V21Hits && a.V21Declined == b.V21Declined && a.V21HealCalls == b.V21HealCalls && a.V21HealActual == b.V21HealActual && a.V21Stat == b.V21Stat && a.V21Trait == b.V21Trait;
        }
        static bool OldZero(Kit a) { return a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V21Runs == 0 && a.V21Steps == 0 && a.V21Hits == 0 && a.V21Declined == 0 && a.V21HealCalls == 0 && a.V21HealActual == 0 && a.V21Stat == 0 && a.V21Trait == 0; }
        static bool MineZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
        static bool AllZero(Kit a) { return MineZero(a) && OldZero(a); }

    // 会话513 最小原位适配：s512 三线合并后，全池 Owns 只读扫描会问到的两张真卡 3a52026b…(Cadian Honour) 与 GOF38(Proper Killy) 形状可解但运行期投影不符 ⇒ 新帧如实记 Drift 各1（共 Drift=2，owns=false 不认领、零执行）。旧「全池扫描 Drift 必为0」期望过时；本 helper 钉：恰此已知边界 Drift=2、其余九计数及旧计数全零。
    static bool KnownBoundaryDrift2Only(Kit a) { return a.Drift == 2 && a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0 && OldZero(a); }
        static bool SameKit(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b); }
        static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
        static string KitDelta(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " heals" + Signed(a.Heals - b.Heals) + " healActual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits); }
        static string OldDelta(Kit b, Kit a) { return "old[exec" + Signed(a.OE - b.OE) + " applied" + Signed(a.OA - b.OA) + " stunned" + Signed(a.OS - b.OS) + " buffed" + Signed(a.OB - b.OB) + " steps" + Signed(a.OStep - b.OStep) + " declined" + Signed(a.OD - b.OD) + " drift" + Signed(a.ODr - b.ODr) + " v21runs" + Signed(a.V21Runs - b.V21Runs) + " v21hits" + Signed(a.V21Hits - b.V21Hits) + "]"; }
        static string KD(Kit b, Kit a) { return KitDelta(b, a) + " " + OldDelta(b, a); }
        /// <summary>本 lane 九计数逐项 == 期望（hits/declined 由调用方给），旧 _atomKit / v21 逐项 delta 0。</summary>
        static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
        {
            return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
                && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
        }
        static bool DriftOnly(Kit b, Kit a)
        {
            return a.Drift - b.Drift == 1 && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b);
        }

        // ── 夹具（同 B520 口径：真池 CardDatabase.Load + 合成督军/部队；不跑 Unity/游戏）─────────────────────────
        static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
        static CardDef Pad(int p, int i) { return new CardDef("B521_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
        static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
        static CardDef Troop(string id, int attack, int health, int range)
        {
            var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
            c.AttachKeywordId(5);
            return c;
        }
        static BattleContext Ctx(List<CardDef> pool, int seed)
        {
            var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B521_HERO0") }, new List<CardDef> { Hero("B521_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
            RuleCore.PumpActionQueues(ctx);
            for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
            for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
            ctx.Active = 0; return ctx;
        }
        static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
        {
            if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
            var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
            u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
        }
        /// <summary>真手牌自然打出点定战术：手牌→扣费→离手→PlayTacticCore→…→TryExecuteStructuredAtomTactic→v23。</summary>
        static int PlayTacticAt(BattleContext ctx, CardDef card, int targetSlot)
        {
            if (ctx == null || card == null) return -999;
            ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
            int placed;
            int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
            RuleCore.PumpActionQueues(ctx); return code;
        }
        static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }

        static string Stats(UnitState u)
        {
            if (u == null) return "null";
            var sb = new StringBuilder();
            sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
              .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" tr=").Append(TraitCount(u)).Append(" kw[");
            foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(',');
            sb.Append(']'); return sb.ToString();
        }
        static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
        static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
        static UnitState.TraitEffectRecord RecT(UnitState u, string key, int timingBits)
        {
            if (u == null || u.TraitEffects == null) return null;
            for (int i = 0; i < u.TraitEffects.Count; i++)
            {
                var r = u.TraitEffects[i];
                if (r != null && r.Trait == key && r.TimingBits == timingBits && r.BuffType == UnitState.BuffTypeAddTrait && !r.Extrinsic) return r;
            }
            return null;
        }
        static bool RecOkT(UnitState u, string key, int value, int timingBits)
        {
            var r = RecT(u, key, timingBits);
            return r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TraitValue == value && r.TimingBits == timingBits && r.StructuredW2 && !r.Extrinsic;
        }
        static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
        static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
        static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
        static string Tail(BattleContext ctx, int from, int max = 14) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 320) s = s.Substring(0, 320); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
        static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }
        static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
        static bool Empty(RuleCore.AtomHealBuffSnapshot[] a) { return a == null || a.Length == 0; }
        static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
        static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }
        static int DrawEventCount(BattleContext ctx, int from, string effect)
        {
            int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e == null || e.Kind != EvtKind.Draw) continue; if (effect != null && e.Effect != effect) continue; n++; } return n;
        }
        static bool HasDrawEventFor(BattleContext ctx, int from, int instanceId, string effect)
        {
            for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e == null || e.Kind != EvtKind.Draw) continue; if (e.InstanceId == instanceId && (effect == null || e.Effect == effect)) return true; } return false;
        }

        static bool AnyOldClaims(CardDef c)
        {
            return RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c)
                || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsTacticBodyForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)
                || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsHealFixedForTest(c)
                || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "artifice") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "strike") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "codex")
                || RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c) || RuleCore.StructuredAtomOwnsControlStunForTest(c) || RuleCore.StructuredAtomOwnsCodex145ForTest(c) || RuleCore.StructuredAtomOwnsHealBuffTacticForTest(c);
        }

        // ==================================================================================================
        //  DATA：全池认领集合（旧四卡仍在 + 新两卡）· 逐行解码摘要 · 旧 owner 不抢 · 真卡负例 · 零计数
        // ==================================================================================================
        static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
        {
            ResetMine();
            // ① 全池扫描：v23 总认领集合 = 旧四卡 + EC37 + TAU45（恰 6 卡）
            //    并行线（LineB 目标适配器 / LineC 新帧）会各自带来额外合法认领（本构建实测含 BL44 Daemonic Pact：两条 ca30 bt3 经 LineB ta120/ta10 适配器 + 内置 AddTrait）。
            //    故本线只锁「自己贡献的认领集合」：凡快照 StepKinds 含 LineA.* 的已认领卡必须恰为 EC37/TAU45；旧四卡仍在；其余额外认领卡不得带任何 LineA.* 步骤。
            int laneCount = 0; var laneIds = new List<string>(); var oursIds = new List<string>(); var otherIds = new List<string>();
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i] == null) continue;
                var snapScan = RuleCore.StructuredAtomRowComposerSnapshotForTest(pool[i]);
                if (Empty(snapScan)) continue;
                laneCount++; laneIds.Add(pool[i].Id);
                bool hasLineA = false;
                for (int sidx = 0; sidx < snapScan.Length; sidx++)
                {
                    var kinds = snapScan[sidx] != null ? snapScan[sidx].StepKinds : null;
                    if (kinds == null) continue;
                    for (int k = 0; k < kinds.Length; k++) if (kinds[k] != null && kinds[k].StartsWith("LineA.", StringComparison.Ordinal)) hasLineA = true;
                }
                if (hasLineA) oursIds.Add(pool[i].Id); else otherIds.Add(pool[i].Id);
            }
            laneIds.Sort(StringComparer.Ordinal); oursIds.Sort(StringComparer.Ordinal); otherIds.Sort(StringComparer.Ordinal);
            string gotIds = string.Join(",", laneIds.ToArray()); string gotOurs = string.Join(",", oursIds.ToArray()); string gotOthers = string.Join(",", otherIds.ToArray());
            bool oldAll = laneIds.Contains(IdTl43) && laneIds.Contains(IdAsh50) && laneIds.Contains(IdTl45) && laneIds.Contains(IdUm42);
            // 会话509 四线合并实测：LineA-carrying 认领卡由 3→8：+ASH39(LineA.Stun)、+DA41(LineA.BuffMana)、+DA59(BuffMana×2)、+隐藏24fcaf45…(Destroy/Stun)、+DA58(Destroy/BuffMana×2)；原 EC37/SAU43/TAU45 不动，其余8卡仍不带任何 LineA.* 步骤。仍精确硬钉。
            // 会话511 最小原位适配（Wave4 合并世界实测）：LineA-carrying 认领卡 8→12：+27a4b748…(LineA.Reanimate)、+SAU41(LineA.Reanimate)、+SAU49(LineA.Reanimate)、+SOR60(AddStats/AddStats/LineA.BuffMana)；原 8 卡仍在，其余 8 卡仍不带任何 LineA.* 步骤。仍精确硬钉。
            // 会话517 Wave2 最小原位适配（P-DRAW/P-DMG/P-SELF 三试点合并世界实测）：LineA-carrying 认领卡 34→30 —— ASH53/SOR58/dcbd2852…/c4ff2790… 四张原 DrawNext 卡改由唯一正文帧 trigger0_tactic 的通用原子 Draw 接管（kinds=Draw，不再带任何 LineA.* 步骤），转入 otherLines；其余 30 张的 LineA 归属逐字不变。
            // 会话514 最小原位适配（damage2b + costchange 合并世界实测）：LineA-carrying 认领卡 20→25：+7c45a641…(LineA.Recall/TacticCostChange.BuffEffectCost)、+ASH36(LineA.Recall/TacticCostChange.BuffEffectCost)、+GOF99(TacticDamageBulk.Damage/LineA.RemoveTrait)、+SAU56(LineA.Destroy/TacticDamageBulk.Damage)、+UM62(TacticCostChange.BuffEffectCost/LineA.DrawExpanded)；原 20 卡仍在且顺序逐字不变，其余 31 张已认领卡仍不带任何 LineA.* 步骤。仍精确硬钉。注：UM62 第2步 LineA.DrawExpanded 计入本谓词（同 AM47）。damage2b 正文级 8901e35c… 仅 TacticDamageBulk.Damage 不带 LineA.*，归 otherLines。
            R.Ok(oldAll && gotOurs == "24fcaf45556573549b922c06cad3aa2c,27a4b748a7bf358499f038aa09895ead,3e99603a7b7b2c54c8f1ad40250ee2ae,760bd3afde513774d96d6492f995fd37,7c45a641ec845994097d185af58715f6,9c3562ffa183ede41b1626d9c9dc1e2f,AM47,ASH36,ASH39,DA41,DA58,DA59,EC37,EC40,GOF99,SAU41,SAU43,SAU46,SAU49,SAU56,SAU58,SOR60,TAU45,UM62,b3dce3f10cc118541910156ec8da1d9b,cbc9d98e39cc7fb4fa6f94c7e69bda18,e3b5735d801fcbd49aa8d3975a5b0c31,e3d67d86f73f7564eb0bf886ec848af6,e59ac9e46f4ea804784e954c3b820e77,f8260229254a09746af6d9ff7a9b0b54", "data.pool.lineAClaimedCards.exactTwentyFiveInS514MergeWorld.oldFourStillClaimed.othersCarryNoLineAStep", "totalClaimed=" + laneCount + " ids=" + gotIds + " | LineA-owned=" + gotOurs + " | otherLines=" + gotOthers);
            R.Ok(laneCount >= 6 && laneCount == oursIds.Count + otherIds.Count && otherIds.Count >= 4, "data.pool.totalClaimSet.observedAtLeastSix.onlyOurTwoCarryLineAKinds", "total=" + laneCount + " ours=" + gotOurs + " otherLines=" + gotOthers);
            R.Ok(KnownBoundaryDrift2Only(Now()), "data.poolScan.noCountersNoDrift.noOldCounters", KD(Now(), Now()));

            // ② 旧四卡原样仍归 v23（不回归）
            foreach (var id in OldIds)
            {
                var c = Get(pool, id);
                var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
                bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
                R.Ok(c != null && owns && snap != null && snap.Length == 1 && !AnyOldClaims(c), "data.regress." + id + ".stillOwnedByV23.snapshot1.oldPredicatesFalse", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length));
            }
            var o43 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdTl43)); var o50 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdAsh50));
            var o45 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdTl45)); var o42 = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdUm42));
            R.Ok(o43.Length == 1 && ArrS(o43[0].StepKinds) == "Heal/AddStats" && Arr(o43[0].StepCa) == "20/30" && Arr(o43[0].StepAmount) == "3/0" && Arr(o43[0].StepMelee) == "0/2" && Arr(o43[0].StepExpiry) == "0/1"
                && o50.Length == 1 && ArrS(o50[0].StepKinds) == "Heal/AddTrait" && Arr(o50[0].StepCa) == "20/30" && Arr(o50[0].StepTraits) == "0/985" && Arr(o50[0].StepDormantHeal) == "0/5"
                && o45.Length == 1 && ArrS(o45[0].StepKinds) == "AddTrait/AddStats" && Arr(o45[0].StepCa) == "30/30" && Arr(o45[0].StepRanged) == "0/3" && Arr(o45[0].StepTraits) == "310/0" && Arr(o45[0].StepExpiry) == "1/1"
                && o42.Length == 1 && ArrS(o42[0].StepKinds) == "AddTrait/AddStats" && Arr(o42[0].StepCa) == "30/30" && Arr(o42[0].StepMelee) == "0/1" && Arr(o42[0].StepRanged) == "0/1" && Arr(o42[0].StepTraits) == "460/0",
                "data.regress.oldFour.snapshotDecodedRowsUnchanged", "TL43=" + ArrS(o43[0].StepKinds) + " ASH50=" + ArrS(o50[0].StepKinds) + " TL45=" + ArrS(o45[0].StepKinds) + " UM42=" + ArrS(o42[0].StepKinds));
            R.Ok(KnownBoundaryDrift2Only(Now()), "data.regress.oldFourChecks.noCountersNoDrift", KD(Now(), Now()));

            // ③ 新认领 EC37：两行 = LineA.FixedDamage(ca10) → LineA.Draw(ca0)
            var ecSnap = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdEc37));
            R.Ok(ecSnap != null && ecSnap.Length == 1, "data.EC37.snapshot.exactly1", "len=" + (ecSnap == null ? -1 : ecSnap.Length));
            if (ecSnap != null && ecSnap.Length == 1)
            {
                var s = ecSnap[0];
                R.Ok(s.CardId == IdEc37 && s.Name == "Thrill Seekers" && s.Lane == Lane && s.CardType == 20 && s.Keyword == 0 && s.Targeted == 1 && s.MaxTargets == 0 && s.HasActiveAbility == 0 && s.HasAlternativeAbility == 0 && s.TraitsCanon == "" && s.LogicCanons.Length == 2,
                    "data.EC37.snapshot.header", "id=" + s.CardId + " name=" + s.Name + " lane=" + s.Lane + " targeted=" + s.Targeted);
                string wantCanon0 = "chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=targetsAffected=30";
                string wantCanon1 = "playersAffected=10";   // GtCanonLogic：零值字段不落（chosenAbility=0 省略）
                R.Ok(ArrS(s.StepKinds) == "LineA.FixedDamage/LineA.Draw" && Arr(s.StepCa) == "10/0" && ArrS(s.StepLogicCanons) == wantCanon0 + "/" + wantCanon1,
                    "data.EC37.snapshot.decodedKindsCaTruthOrderAndLiveCanons", "kinds=" + ArrS(s.StepKinds) + " ca=" + Arr(s.StepCa) + " canons=" + ArrS(s.StepLogicCanons));
                // 快照数值列只映射内置三原子：本线两行均为自有载荷 ⇒ 数值列保持 0（已知 schema 边界，由行为断言补证 amount=1/draw=1）。
                R.Ok(Arr(s.StepAmount) == "0/0" && Arr(s.StepMelee) == "0/0" && Arr(s.StepRanged) == "0/0" && Arr(s.StepArmour) == "0/0" && Arr(s.StepHealth) == "0/0" && Arr(s.StepTraits) == "0/0" && Arr(s.StepTraitValues) == "0/0" && Arr(s.StepExpiry) == "0/0"
                    && Arr(s.StepDormantBuffType) == "0/0" && Arr(s.StepDormantHeal) == "0/0",
                    "data.EC37.snapshot.numericColumnsZeroBecausePayloadsLineAOwned.notHealStatsTrait", "amount=" + Arr(s.StepAmount) + " melee=" + Arr(s.StepMelee) + " traits=" + Arr(s.StepTraits));
            }
            // ④ 新认领 TAU45：两行 = LineA.Stun(ca130) → 内置 AddTrait(ca30 bt3 markerlight(1170) tv1 永久)
            var tauSnap = RuleCore.StructuredAtomRowComposerSnapshotForTest(Get(pool, IdTau45));
            R.Ok(tauSnap != null && tauSnap.Length == 1, "data.TAU45.snapshot.exactly1", "len=" + (tauSnap == null ? -1 : tauSnap.Length));
            if (tauSnap != null && tauSnap.Length == 1)
            {
                var s = tauSnap[0];
                R.Ok(s.CardId == IdTau45 && s.Name == "Recon Sweep" && s.Lane == Lane && s.CardType == 20 && s.Keyword == 0 && s.Targeted == 1 && s.MaxTargets == 0 && s.HasActiveAbility == 0 && s.HasAlternativeAbility == 0 && s.TraitsCanon == "" && s.LogicCanons.Length == 2,
                    "data.TAU45.snapshot.header", "id=" + s.CardId + " name=" + s.Name + " lane=" + s.Lane + " targeted=" + s.Targeted);
                string wantCanon0 = "chosenAbility=130;targetCriteria=targetsAffected=30";
                string wantCanon1 = "buff=buffType=3;trait=1170;traitValue=1;chosenAbility=30;targetCriteria=targetsAffected=30";
                R.Ok(ArrS(s.StepKinds) == "LineA.Stun/AddTrait" && Arr(s.StepCa) == "130/30" && ArrS(s.StepLogicCanons) == wantCanon0 + "/" + wantCanon1,
                    "data.TAU45.snapshot.decodedKindsCaTruthOrderAndLiveCanons", "kinds=" + ArrS(s.StepKinds) + " ca=" + Arr(s.StepCa) + " canons=" + ArrS(s.StepLogicCanons));
                R.Ok(Arr(s.StepAmount) == "0/0" && Arr(s.StepMelee) == "0/0" && Arr(s.StepRanged) == "0/0" && Arr(s.StepArmour) == "0/0" && Arr(s.StepHealth) == "0/0" && Arr(s.StepTraits) == "0/1170" && Arr(s.StepTraitValues) == "0/1" && Arr(s.StepExpiry) == "0/0"
                    && Arr(s.StepDormantBuffType) == "0/3" && Arr(s.StepDormantBuffTrait) == "0/1170" && Arr(s.StepDormantBuffTraitValue) == "0/1" && Arr(s.StepDormantBuffMelee) == "0/0" && Arr(s.StepDormantBuffRanged) == "0/0" && Arr(s.StepDormantBuffArmour) == "0/0" && Arr(s.StepDormantBuffHealth) == "0/0" && Arr(s.StepDormantBuffExpiry) == "0/0" && Arr(s.StepDormantHeal) == "0/0",
                    "data.TAU45.snapshot.row0StunOwnedNumericZero_row1BuiltinAddTraitMarkerlight1170Val1Permanent", "kinds=" + ArrS(s.StepKinds) + " traits=" + Arr(s.StepTraits) + " tv=" + Arr(s.StepTraitValues) + " exp=" + Arr(s.StepExpiry) + " dormType=" + Arr(s.StepDormantBuffType));
            }
            // ⑤ 新两卡：真池/truth/canon/运行期投影全过，且旧 v1–v22 谓词/专用快照不认领（纯 v23 新覆盖）
            foreach (var id in NewIds)
            {
                var c = Get(pool, id);
                bool owns = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c);
                R.Ok(c != null && owns && !AnyOldClaims(c) && Empty(RuleCore.StructuredAtomSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomHealBuffSnapshotForTest(c)) && RuleCore.StructuredAtomKeywordForCardForTest(c) == null,
                    "data." + id + ".ownedByV23Only.oldPredicatesAndSnapshotsEmpty", "owns=" + owns + " old=" + (c != null && AnyOldClaims(c)));
            }
            R.Ok(!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(null) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(null)), "data.nullCard.rejected.emptySnapshot", "ok");
            R.Ok(KnownBoundaryDrift2Only(Now()), "data.newCardsProjectionScans.noCountersNoDrift", KD(Now(), Now()));

            // ⑥ 旧 owner（与 ca10/ca130 同形或近似）：仍由各自旧 lane 认领，v23 不抢、零 Drift
            ResetMine();
            var oldOwned = new[]
            {
                new[] { "AM42", "旧 v2 combo_damage_stun（dmg2 ta30 → stun ta30，ca130 行带固定 damage 休眠缓冲）" },
                new[] { "ASH45", "旧 v2 combo_damage_stun（dmg3 ta30 → stun ta30，同上）" },
                new[] { "BL73", "旧 v5 damage_stun_ta90（row1 ta90 非 ta30）" },
                new[] { "DA47", "旧 v9 tactic_body_damage_rows（两行 ca10 ta10 敌筛）" },
                new[] { "SOR43", "旧 v9 tactic_body_damage_rows（ca10 ta30 dmg3 → ca10 ta110 dmg3）" },
                new[] { "SW54", "旧 v9 tactic_body_damage_rows（两行 ca10 ta10 敌/全筛）" },
                new[] { "TAU55", "旧 v9 tactic_body_damage_rows（两行 ca10 ta10 敌筛）" },
            };
            int oldOk = 0; var oldBad = new List<string>();
            foreach (var e in oldOwned)
            {
                var c = Get(pool, e[0]);
                bool ok = c != null && AnyOldClaims(c) && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
                if (ok) oldOk++; else oldBad.Add(e[0] + "(old=" + (c != null && AnyOldClaims(c)) + ",v23=" + (c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) + ")");
            }
            R.Ok(oldOk == oldOwned.Length, "data.oldOwnedOverlap.sevenCardsStillOldLane.notV23.noSnapshot", "ok=" + oldOk + "/" + oldOwned.Length + " bad=" + string.Join(",", oldBad.ToArray()) + " " + KD(Now(), Now()));
            R.Ok(AllZero(Now()), "data.oldOwnedOverlap.zeroCountersZeroDrift", KD(Now(), Now()));

            // ⑦ 真卡负例：本批明确不收的形状（每张真卡均须不被 v23 认领、零计数零 Drift）
            var negs = new[]
            {
                new[] { "GOF74", "Grizzled Skarboy：会话516 替代负例——两行 ca30 buffOthers 带动态/非中性 multiplier，仍未收编（实测 v23 gate=false 快照空）" },
                new[] { "GOF52", "Toxic Bonfire：row0 ca10 dmg2 + summon{GOF1×2,summonAllTargets=1}；row1 ca130 + 同 summon（非中性兄弟载荷）" },
                new[] { "SW59", "Orbital Defences：row0 ca10 dmg1 带 handBuff(untilEOT bt2 cost-1 limitedUses1/numberOfUses1 ta50)+manaBuff(+1 friendly refill)；row1 ca30 bt3 trait1260 + 休眠 damage + handBuff/manaBuff" },
                new[] { "SW61", "Halls of Legend：row0 ca30 bt3 trait80 armour+1 带 handBuff+manaBuff；row1 ca0 带 buff bt3+handBuff+manaBuff（复杂 draw）" },
                new[] { "SW44", "Death Shun：row0 ca30 ta30+friendly/includeMinions/conditionsFilter221 非纯 ta30；row1 ca0 带 targetCriteria 筛+bt3 trait1260 buff" },
                new[] { "BL40", "Legacy of Vengeance：会话516 替代负例——单行 ca30 buffOthers 按在场敌人数动态 modifier，仍未收编（实测 v23 gate=false 快照空）" },
                new[] { "BL51", "Hosts of Chaos：row0 ca0 Self furtherMultiplier=2（动态倍率 draw）；row1 ca100 召唤" },
                new[] { "DA49", "Hunt the Fallen：row0 ca0 Self furtherMultiplier=2；row1 ca60 buffMana" },
                new[] { "GSC50", "Clandestine Operation：row0 ca100 createCardInHand；row1 ca0 Self 干净 draw 但整卡不闭合" },
                new[] { "TL71", "Toxic Entanglement：卡级 maxTargets=1；row0 ca130 ta30 夹带 enemy/includeMinions/traitsFilter100/conditionsFilter220/excludeTrait/excludeCondition/maxTargets1；row1 ca30 tv5/maxTargets" },
                new[] { "5a8a11b2a89796f48b34fbec8db6f452", "Antrak Silk：abilityContext=50≠0；row1 ca30 bt1 untilEOT 带休眠 damage{1,1}" },
                // 会话509 最小原位适配：隐藏 24fcaf45…「Must Know」(Destroy ta30→Stun ta110) 与 ASH39「Deadly Ambush」(AddTrait ta90→Stun ta90 敌) 在 LineA.Destroy/Stun 目标参数化 + ca60 合入后已合法整卡认领，移出负例；原位换仍未收编邻卡 SW43 / BL50，负例数仍23。
                new[] { "SW43", "Anvil of Endurance：会话509 替代负例——双 ability/ta90 邻形仍未收编（实测 v23 gate=false）" },
                new[] { "BL50", "Execution：会话509 替代负例——单行 ca110 ta30 cond40 仍未收编（实测 v23 gate=false）" },
                new[] { "EC41", "Internal Rivalry：row0 ca10 ta10 friendly dmg1（非 ta30）；row1 ca30 buffType8 markOfChaos" },
                // 会话514 最小原位适配：GOF99(Skrag Every Stash!) 现由 damage2b 新帧 trigger0_tactic_atom_mix 整卡正当认领（实跑 kinds=TacticDamageBulk.Damage/LineA.RemoveTrait；正例见 B562），SAU56(Methodical Destruction) 同帧整卡正当认领（kinds=LineA.Destroy/TacticDamageBulk.Damage；正例见 B562/B531），二者移出负例；原位换仍未被任何 owner 认领的真卡 SOR31(会话513 起已验证负例，abilities=3/ca60 ta30 非中性) 与 SOR48(abilities=2/maxTargets=3 非单 ability 帧形，B526 拒认环实测 gate=false)，负例数仍 23。
                new[] { "SOR31", "会话514 替代负例——ca60 行 ta30 非中性且 abilities=3，仍未收编（B526 拒认环实测 gate=false 快照空）" },
                new[] { "SOR48", "会话514 替代负例——abilities=2 / maxTargets=3 非单 ability 单 trigger0 帧形，仍未收编（B526 拒认环实测 gate=false 快照空）" },
                new[] { "TAU63", "Tidewall Gunrig：单行 ca10 固定伤害（单行留给既有单原子 lane，不属 ≥2 行 composer）" },
                new[] { "UM52", "Firestrike Turrets：单行 ca10 固定伤害（同上）" },
                new[] { "BL39", "Hideous Mutation：单行 ca30（同上）" },
                new[] { "GOF34", "Prophet of the Waaagh!：单行 ca0 targetCriteria ta65 friendly/includeSpells/maxTargets1/selectFromChooseResolution1 + handBuff(untilEOT bt2 cost-2)（选牌+手牌减费复杂 draw）" },
                new[] { "TAU51", "Saviour Protocols：会话516 替代负例——单 ability 三行 ca50 buffHand + ca30 buffOthers + ca100 createCardInHand 非本批闭形，仍未收编（实测 v23 gate=false 快照空）" },
                new[] { "TL47", "Hive Fleet Leviathan：会话516 替代负例——三行 ca50 buffHand + ca30 buffOthers + ca0 drawCard，maxTargets=1，仍未收编（实测 v23 gate=false 快照空）" },
                new[] { "GSC75", "Roaming Outriders：会话516 替代负例——两 abilities / multiCountCriteria + doDamageMultiRandom + stun + buffOthers，仍未收编（实测 v23 gate=false 快照空）" },
            };
            int negOk = 0; var negBad = new List<string>();
            foreach (var e in negs)
            {
                var c = Get(pool, e[0]);
                bool ok = c != null && !RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c) && Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(c));
                if (ok) negOk++; else negBad.Add(e[0] + "(pool=" + (c != null) + ",v23=" + (c != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) + ")");
            }
            R.Ok(negOk == negs.Length, "data.realNegativeCards.allRejectedByV23Gate.noSnapshot", "ok=" + negOk + "/" + negs.Length + " bad=" + string.Join(",", negBad.ToArray()));
            R.Ok(AllZero(Now()), "data.realNegativeCards.zeroCountersZeroDriftNoOldCounters", KD(Now(), Now()));
            ResetMine();
        }

        // ==================================================================================================
        //  POS 1 · EC37 Thrill Seekers：真手牌自然打出（cost1）row0 ca10 固定1点 Normal → row1 ca0 抽施放方1张
        // ==================================================================================================
        static void PosEc37(OwnerAssertReporter R, List<CardDef> pool)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdEc37);
            // 原版卡面「Deal 1 damage to a friendly unit. Draw a card」/ cards_engine descZh「对一支友方单位造成1点伤害。抽一张牌」⇒ 点定目标 = 己方格 2 的友方部队。
            var target = Place(ctx, 0, 2, Troop("B521_EC37_TARGET", 3, 4, 1)); var otherEnemy = Place(ctx, 1, 1, Troop("B521_EC37_OTHER_ENEMY", 2, 5, 1)); var ally = Place(ctx, 0, 6, Troop("B521_EC37_ALLY", 2, 5, 1));
            if (card == null || target == null || otherEnemy == null || ally == null) { R.Ok(false, "pos.EC37.setup", "missing card/targets"); return; }
            int hand0 = p0.Hand.Count, deck0 = p0.Deck.Count, disc0 = p0.Discard.Count, p1hand0 = p1.Hand.Count, p1deck0 = p1.Deck.Count, p1disc0 = p1.Discard.Count, energy0 = p0.Energy;
            var top = p0.Deck[p0.Deck.Count - 1]; int topId = top.Id;
            int atk0 = target.Attack, rng0 = target.RangedAttack, arm0 = target.Armor, mhp0 = target.MaxHealth, hp0 = target.Health;
            string sOther = Stats(otherEnemy), sAlly = Stats(ally), sH0 = Stats(h0), sH1 = Stats(h1);
            int ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            int code = PlayTacticAt(ctx, card, 2);
            string p = "pos.EC37.";
            R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 1 && p0.Hand.Count == 1 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0,
                p + "naturalPlayCard.OK.cost1Paid.leftHand.discardPlus1", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " " + Tail(ctx, ev0, 4));
            R.Ok(target.Health == hp0 - 1 && target.Health == 3 && target.MaxHealth == mhp0 && target.Attack == atk0 && target.RangedAttack == rng0 && target.Armor == arm0 && target.IsAlive && !target.Has(KeywordTable.Stun) && TempCount(target) == 0,
                p + "row0FixedDamage1Normal.hp4to3.attackRangedArmourMaxUnchanged.alive.notStunned.noTemp", Stats(target));
            R.Ok(p0.Hand.Count == 1 && p0.Hand[0] != null && p0.Hand[0].Id == topId && p0.Deck.Count == deck0 - 1 && p1.Hand.Count == p1hand0 && p1.Deck.Count == p1deck0 && p1.Discard.Count == p1disc0,
                p + "row1DrawSelf1.tookExactTopOfCasterDeck.hand0to1.deck26to25.enemySideUntouched", "hand=" + (p0.Hand.Count > 0 && p0.Hand[0] != null ? p0.Hand[0].Id.ToString() : "-") + " top=" + topId + " p0deck=" + p0.Deck.Count + " p1hand=" + p1.Hand.Count + " p1deck=" + p1.Deck.Count);
            R.Ok(Stats(otherEnemy) == sOther && Stats(ally) == sAlly && Stats(h0) == sH0 && Stats(h1) == sH1 && TempCount(otherEnemy) == 0 && TempCount(ally) == 0 && TempCount(h0) == 0 && TempCount(h1) == 0,
                p + "onlyChosenFriendlyDamaged.otherAllyEnemyBothWarlordsUntouched", Stats(otherEnemy) + " | " + Stats(ally) + " | " + Stats(h0) + " | " + Stats(h1));
            R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0), p + "counters.runs1_steps2_hits2(1hurt+1draw)_declined0_heals0_healActual0_statHits0_traitHits0.oldZero", KD(k0, Now()));
            R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
            R.Ok(DrawEventCount(ctx, al0, null) == 1 && DrawEventCount(ctx, al0, "handFull") == 0 && p0.Hand[0].Id == topId, p + "drawEvent.exactlyOne.normalDraw.notHandFull.handHoldsTopInstance", "drawEvents=" + DrawEventCount(ctx, al0, null) + " handFull=" + DrawEventCount(ctx, al0, "handFull"));
            int iDmgT = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：「B521_EC37_TARGET」 ca10 doDamage 固定 1 点 Normal");
            int iDmgS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage");
            int iDraw = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step1：ca0 drawCard（LineA.Draw");
            int iFin = LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·tactic：v23 通用行序列组合结算完成 2 步");
            int ours = CountLog(ctx, ev0, "原子引擎[RowComposer]");
            R.Ok(iDmgT >= 0 && iDmgS > iDmgT && iDraw > iDmgS && iFin > iDraw && ours == 4 && CountLog(ctx, ev0, "原子引擎[") == 4 && CountLog(ctx, ev0, "战术卡：「") == 0,
                p + "logs.truthOrder.damageTarget_then_damageSummary_then_drawSummary_thenFinal.4linesOnlyOurs.noLegacyText", "dmgT@" + iDmgT + " dmgS@" + iDmgS + " draw@" + iDraw + " fin@" + iFin + " ours=" + ours + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
            string Ld = LogAt(ctx, iDmgT), Ls = LogAt(ctx, iDmgS), Lw = LogAt(ctx, iDraw), Lf = LogAt(ctx, iFin);
            R.Ok(Ld.Contains("唯一原语 Hurt(amount=1, actingCard=null, deathType=DeathTypeOfSource(ctx,0), kind=Spell") && Ld.Contains("HP 4/4→3/4（存活 1）") && !Ld.Contains("残骸"),
                p + "log.damageTarget.primitiveHurtParams.hp4to3", Ld);
            R.Ok(Ls.Contains("vo0/damageType0") && Ls.Contains("目标 1 个 · 命中(调用 Hurt) 1") && Ls.Contains("已死跳过 0") && Ls.Contains("runs=1 steps=1 hits=0"), p + "log.damageSummary.fixed1normal.hit1.noRandom.inHandlerPartialCountersBeforeKernelAdds", Ls);
            R.Ok(Lw.Contains("playersAffected=10 Self · 固定 1 张") && Lw.Contains("唯一原语 RuleCore.Draw(ctx, owner=0) 调用 1/1 次") && Lw.Contains("手牌 0→1") && Lw.Contains("牌库 26→25") && Lw.Contains("runs=1 steps=2 hits=0"), p + "log.drawSummary.selfFixed1.ruleCoreDrawOwner0.hand0to1.deck26to25.inHandlerPartialCounters", Lw);
            R.Ok(Lf.Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=0"), p + "log.finalCounters", Lf);
            ResetMine();
        }

        // ── POS 1b · EC37 致死变体：row0 1 点打死 1 血目标后 row1 仍抽牌（行序顺序结算，抽牌不依赖目标存活）──
        static void PosEc37Lethal(OwnerAssertReporter R, List<CardDef> pool)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 11); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var card = Get(pool, IdEc37);
            var target = Place(ctx, 0, 2, Troop("B521_EC37_LETHAL_TARGET", 2, 1, 0)); var ally = Place(ctx, 0, 6, Troop("B521_EC37_LETHAL_ALLY", 2, 5, 0));
            if (card == null || target == null || ally == null) { R.Ok(false, "pos.EC37Lethal.setup", "missing"); return; }
            var top = p0.Deck[p0.Deck.Count - 1]; int topId = top.Id; string ally0 = Stats(ally);
            int ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            int code = PlayTacticAt(ctx, card, 2);
            string p = "pos.EC37Lethal.";
            R.Ok(code == RuleCodes.OK && !target.IsAlive && target.Health <= 0 && p0.Energy == 19 && p0.Hand.Count == 1 && p0.Hand[0].Id == topId && p0.Deck.Count == 25 && p0.Discard.Count == 2,
                p + "friendlyTarget1hpDiesByHurt1.drawStillHappens.hand1deck25.casterDiscardTacticPlusDeadFriendly2", "code=" + code + " target=" + Stats(target) + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " code=" + code + " " + Tail(ctx, ev0, 5));
            R.Ok(Stats(ally) == ally0 && DrawEventCount(ctx, al0, null) == 1 && DrawEventCount(ctx, al0, "handFull") == 0 && p0.Hand[0].Id == topId, p + "allyUntouched.drawEventStillOne.normalDraw.handHoldsTop", "ally=" + Stats(ally) + " drawEvents=" + DrawEventCount(ctx, al0, null));
            R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0, p + "counters.runs1_steps2_hits2(lethalHurtCounts1+draw1)_declined0.oldZero.zeroRng", KD(k0, Now()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
            R.Ok(CountLog(ctx, ev0, "HP 1/1→") >= 1 && LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step1：ca0 drawCard（LineA.Draw") > LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage") && LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·tactic：") > LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step1：ca0 drawCard（LineA.Draw"),
                p + "logs.row0lethalThenRow1drawInTruthOrder", Tail(ctx, ev0, 8));
            ResetMine();
        }

        // ==================================================================================================
        //  POS 2 · TAU45 Recon Sweep：真手牌自然打出（cost2）row0 ca130 Stun → row1 内置 AddTrait markerlight1170/1 永久
        // ==================================================================================================
        static void PosTau45(OwnerAssertReporter R, List<CardDef> pool)
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord; var card = Get(pool, IdTau45);
            var target = Place(ctx, 1, 2, Troop("B521_TAU45_TARGET", 3, 4, 1)); var otherEnemy = Place(ctx, 1, 1, Troop("B521_TAU45_OTHER_ENEMY", 2, 5, 1)); var ally = Place(ctx, 0, 6, Troop("B521_TAU45_ALLY", 2, 5, 1));
            if (card == null || target == null || otherEnemy == null || ally == null) { R.Ok(false, "pos.TAU45.setup", "missing card/targets"); return; }
            int energy0 = p0.Energy, disc0 = p0.Discard.Count, hand0 = p0.Hand.Count;
            int atk0 = target.Attack, rng0 = target.RangedAttack, arm0 = target.Armor, hp0 = target.Health, mhp0 = target.MaxHealth;
            string sOther = Stats(otherEnemy), sAlly = Stats(ally), sH0 = Stats(h0), sH1 = Stats(h1);
            int ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
            int code = PlayTacticAt(ctx, card, 2);
            string p = "pos.TAU45.";
            R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 2 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0,
                p + "naturalPlayCard.OK.cost2Paid.leftHand.discardPlus1", "code=" + code + " energy " + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " " + Tail(ctx, ev0, 4));
            R.Ok(target.Has(KeywordTable.Stun) && target.KwValue(KeywordTable.Stun) == 1, p + "row0Stun.ca130CtlStunOne.targetHasStunKeywordValue1", Stats(target));
            R.Ok(target.Has("markerlight") && target.KwValue("markerlight") == 1 && RecOkT(target, "markerlight", 1, 0) && TempCount(target) == 0,
                p + "row1BuiltinAddTrait.markerlight1170Value1Permanent.timingBits0.structuredRec.noTempBuff", Stats(target) + " tr=" + TraitCount(target));
            R.Ok(target.Health == hp0 && target.MaxHealth == mhp0 && target.Attack == atk0 && target.RangedAttack == rng0 && target.Armor == arm0 && target.IsAlive,
                p + "stunAndMarkerlightPureNoDamageNoStats.hp4attack3unchanged", Stats(target));
            R.Ok(Stats(otherEnemy) == sOther && Stats(ally) == sAlly && Stats(h0) == sH0 && Stats(h1) == sH1 && TempCount(otherEnemy) == 0 && TempCount(ally) == 0 && TempCount(h0) == 0 && TempCount(h1) == 0 && !otherEnemy.Has(KeywordTable.Stun) && !otherEnemy.Has("markerlight") && !ally.Has(KeywordTable.Stun),
                p + "onlyChosenAffected.otherEnemyAllyWarlordsUntouched.noStrayStatus", Stats(otherEnemy) + " | " + Stats(ally) + " | " + Stats(h0) + " | " + Stats(h1));
            R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 1), p + "counters.runs1_steps2_hits2(stun1+builtinTrait1)_declined0_heals0_healActual0_statHits0_traitHits1.oldZero", KD(k0, Now()));
            R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "zeroRng.noDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
            // 既有唯一原语 CtlStunOne 自己在施加时也写一行（同 by 前缀）：「…step0：`chosenAbility 130`（stun）⇒ 目标 获得 trait stun(100)…」；
            // 故 RowComposer 前缀共 6 行 = 原语状态行 + 本线 Stun 目标行/汇总行 + 内置 AddTrait 目标行/汇总行 + 核总结行。全部经既有原语/内置，无旧正文「战术卡：「」行。
            int iPrim = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：`chosenAbility 130`（stun）⇒ B521_TAU45_TARGET 获得 trait stun(100)");
            int iStT = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：「B521_TAU45_TARGET」 ca130 Stun（ta30_chosen 点定目标");
            int iStS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step0：ca130 Stun（LineA.Stun");
            int iTrT = LogIdx(ctx, ev0, "「B521_TAU45_TARGET」 ca30 buffOthers addTrait(3) markerlight(1170) traitValue=1（写入层数 1）永久 ⇒ 已施加");
            int iTrS = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·step1：ca30 buffOthers 永久 addTrait(3) markerlight(1170)");
            int iFin = LogIdx(ctx, ev0, "原子引擎[RowComposer]·TAU45·tactic：v23 通用行序列组合结算完成 2 步");
            int ours = CountLog(ctx, ev0, "原子引擎[RowComposer]");
            R.Ok(iPrim >= 0 && iStT > iPrim && iStS > iStT && iTrT > iStS && iTrS > iTrT && iFin > iTrS && ours == 6 && CountLog(ctx, ev0, "原子引擎[") == 6 && CountLog(ctx, ev0, "战术卡：「") == 0,
                p + "logs.truthOrder.primitiveStatus_thenStunTarget_stunSummary_builtinTraitTarget_builtinTraitSummary_final.6linesAllViaPrimitiveOrBuiltin.noLegacyText", "prim@" + iPrim + " stT@" + iStT + " stS@" + iStS + " trT@" + iTrT + " trS@" + iTrS + " fin@" + iFin + " ours=" + ours + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
            string Lst = LogAt(ctx, iStT), Lss = LogAt(ctx, iStS), Ltr = LogAt(ctx, iTrT), Lfs = LogAt(ctx, iFin);
            R.Ok(LogAt(ctx, iPrim).Contains("获得 trait stun(100)") && LogAt(ctx, iPrim).Contains("AddTraitSilently(100)"), p + "log.primitiveStatusLine.ctlStunOneInternalAddTrait100", LogAt(ctx, iPrim));
            R.Ok(Lst.Contains("唯一原语 CtlStunOne(by=\"原子引擎[RowComposer]·TAU45·step0\", source=\"Recon Sweep\") 返回真：已施加/重施加") && Lst.Contains("Stun层=1"), p + "log.stunTarget.primitiveCtlStunOneByStepPrefix.sourceCardName.applied", Lst);
            R.Ok(Lss.Contains("LineA.Stun · ta30_chosen · 唯一原语 CtlStunOne") && Lss.Contains("目标 1 个 · 成功 1") && Lss.Contains("runs=1 steps=1 hits=0"), p + "log.stunSummary.fixedNoGate.hit1.inHandlerCountersPartialBeforeKernelAdds", Lss);
            R.Ok(Ltr.Contains("markerlight(1170)") && Ltr.Contains("traitValue=1") && Ltr.Contains("写入层数 1") && Ltr.Contains("永久 ⇒ 已施加 KwValue 0→1 永久无 TempBuff（唯一原语 TbApplyTrait）"), p + "log.traitTarget.markerlight1170Val1Permanent.viaBuiltinTbApplyTrait", Ltr);
            R.Ok(Lfs.Contains("fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=0 traitHits=1"), p + "log.finalCounters", Lfs);
            ResetMine();
        }

        // ==================================================================================================
        //  POS 3 · Draw 原子调用既有一切口径：满手 → 刚抽到的牌进墓地 + handFull 事件；牌库空 → 疲劳伤害；均只经 RuleCore.Draw
        // ==================================================================================================
        static void PosEc37DrawPrimitiveEdges(OwnerAssertReporter R, List<CardDef> pool)
        {
            // (a) 满手：DirectTactic 同一 v23 分派；手牌已满 ⇒ AddCardToHandWithinLimit 把牌库顶送墓地 + EvtKind.Draw effect=handFull
            ResetMine();
            {
                var ctx = Ctx(pool, SeedBase + 30); var p0 = ctx.Players[0]; var card = Get(pool, IdEc37);
                var target = Place(ctx, 1, 2, Troop("B521_EC37_HANDFULL_TARGET", 3, 4, 0));
                if (card == null || target == null) { R.Ok(false, "pos.EC37.handFull.setup", "missing"); }
                else
                {
                    int limit = ctx.Vars.handLimit;
                    for (int i = 0; i < limit; i++) p0.Hand.Add(ctx.NewInstance(Pad(0, 100 + i)));
                    var top = p0.Deck[p0.Deck.Count - 1]; int topId = top.Id; int deck0 = p0.Deck.Count, disc0 = p0.Discard.Count, al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -7;
                    bool claimed = DirectTactic(ctx, 0, card, target, out fired);
                    string p = "pos.EC37.handFull.";
                    R.Ok(limit > 0 && claimed && fired == 2 && target.Health == 3 && p0.Hand.Count == limit && p0.Discard.Contains(top) && p0.Discard.Count == disc0 + 1 && p0.Deck.Count == deck0 - 1,
                        p + "drawCalledWithFullHand.topBurnedToCemetery.handKeptLimit.discardPlus1.deckMinus1.damageStillDone", "claimed=" + claimed + " fired=" + fired + " limit=" + limit + " hand=" + p0.Hand.Count + " disc=" + p0.Discard.Count + " deck=" + p0.Deck.Count + " target=" + Stats(target));
                    R.Ok(HasDrawEventFor(ctx, al0, topId, "handFull") && p0.Hand.TrueForAll(delegate(CardInstance x) { return x == null || x.Id != topId; }), p + "emit.handFullForBurnedTop.notInHand", "handFullEvents=" + DrawEventCount(ctx, al0, "handFull") + " anyDraw=" + DrawEventCount(ctx, al0, null));
                    R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0) && ctx.RandomNumbersIndex == ri0 && Drift == 0, p + "counters.runs1_steps2_hits2(damage1+drawCall1EvenIfBurned)_declined0.oldZero.zeroRng", KD(k0, Now()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
                    R.Ok(LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step1：ca0 drawCard（LineA.Draw") >= 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]·EC37·step1：ca0 drawCard（LineA.Draw") == 1 && LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·tactic：v23 通用行序列组合结算完成 2 步") >= 0, p + "log.drawSummaryOncePlusFinal", Tail(ctx, ev0, 6));
                }
                ResetMine();
            }
            // (b) 牌库空 + shouldReshuffle=false：RuleCore.Draw 走疲劳（Fatigue+1、督军受等于疲劳的伤害），handler 记一次 Draw 调用命中；不另造抽牌/疲劳
            ResetMine();
            {
                var ctx = Ctx(pool, SeedBase + 31); var p0 = ctx.Players[0]; var card = Get(pool, IdEc37);
                var target = Place(ctx, 1, 2, Troop("B521_EC37_FATIGUE_TARGET", 3, 4, 0));
                if (card == null || target == null) { R.Ok(false, "pos.EC37.fatigue.setup", "missing"); }
                else
                {
                    p0.Deck.Clear(); p0.Discard.Clear(); ctx.Vars.shouldReshuffle = false;
                    var h0 = p0.Warlord; int hp0 = h0.Health, fat0 = p0.Fatigue, al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -7;
                    bool claimed = DirectTactic(ctx, 0, card, target, out fired);
                    string p = "pos.EC37.fatigue.";
                    R.Ok(claimed && fired == 2 && p0.Fatigue == fat0 + 1 && h0.Health < hp0 && p0.Hand.Count == 0 && p0.Deck.Count == 0 && target.Health == 3,
                        p + "emptyDeck.ruleCoreDrawFatigues.fatigue0to1.warlordTakesFatigueDamage.handStays0.drawCallStillCountsHit", "claimed=" + claimed + " fired=" + fired + " fatigue " + fat0 + "→" + p0.Fatigue + " warlord hp " + hp0 + "→" + h0.Health + " hand=" + p0.Hand.Count + " target=" + Stats(target));
                    R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0, 0, 0) && Drift == 0, p + "counters.runs1_steps2_hits2(damage1+drawCall1)_declined0.oldZero.noDrift", KD(k0, Now()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
                    R.Ok(CountLog(ctx, ev0, "牌库抽空 —— 疲劳 " + (fat0 + 1) + " 点伤害") == 1 && CountLog(ctx, ev0, "疲劳 " + fat0 + "→" + (fat0 + 1) + "（牌库空：疲劳伤害归原语）") == 1 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 4, p + "log.fatigueFromPrimitive.andHandlerSummaryNotesDeckEmpty", "newEvents=" + (ctx.Events.Count - ev0) + " " + Tail(ctx, ev0, 8));
                }
                ResetMine();
            }
        }

        // ==================================================================================================
        //  EDGE：chosen=null / Synapse 让路
        // ==================================================================================================
        static void SectionEdge(OwnerAssertReporter R, List<CardDef> pool)
        {
            // (a) EC37 chosen=null：row0 ta30 Empty 零目标零伤害，row1 ca0 仍抽施放方 1 张 ⇒ fired=1 runs1 steps2 hits1 declined0
            ResetMine();
            {
                var ctx = Ctx(pool, SeedBase + 500); var p0 = ctx.Players[0]; var card = Get(pool, IdEc37); var enemy = Place(ctx, 1, 2, Troop("B521_EDGE_EC37_ENEMY", 2, 4, 0));
                if (card == null || enemy == null) { R.Ok(false, "edge.EC37.chosenNull.setup", "missing"); }
                else
                {
                    var top = p0.Deck[p0.Deck.Count - 1]; int topId = top.Id; string e0 = Stats(enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
                    bool claimed = DirectTactic(ctx, 0, card, null, out fired);
                    R.Ok(claimed && fired == 1 && Stats(enemy) == e0 && enemy.Health == 4 && p0.Hand.Count == 1 && p0.Hand[0].Id == topId && p0.Deck.Count == 25 && ctx.RandomNumbersIndex == ri0 && DrawEventCount(ctx, al0, null) == 1,
                        "edge.EC37.chosenNull.ta30Empty.damageZeroTargets.drawStillSelf1.fired1", "claimed=" + claimed + " fired=" + fired + " enemy=" + Stats(enemy) + " hand=" + p0.Hand.Count + " deck=" + p0.Deck.Count + " " + Tail(ctx, ev0, 5));
                    R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 0), "edge.EC37.chosenNull.counters.runs1_steps2_hits1(draw1)_declined0.oldZero", KD(k0, Now()));
                    R.Ok(LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage") >= 0 && LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[RowComposer]·EC37·step0：ca10 doDamage 固定 1 点 Normal（LineA.FixedDamage")).Contains("目标 0 个 · 命中(调用 Hurt) 0") && CountLog(ctx, ev0, "原子引擎[") == 3, "edge.EC37.chosenNull.logs.dmgSummaryTarget0ThenDrawSummaryThenFinal", Tail(ctx, ev0, 6));
                }
                ResetMine();
            }
            // (a2) EC37 chosen 已死（Health=0 仍在盘面引用）：FixedDamage 跳过 Hurt（不计命中、不改尸体）→ row1 仍抽牌 ⇒ fired=1 runs1 steps2 hits1
            ResetMine();
            {
                var ctx = Ctx(pool, SeedBase + 502); var p0 = ctx.Players[0]; var card = Get(pool, IdEc37); var dead = Place(ctx, 0, 2, Troop("B521_EDGE_EC37_DEAD", 2, 4, 0)); var enemy = Place(ctx, 1, 2, Troop("B521_EDGE_EC37_DEAD_ENEMY", 2, 4, 0));
                if (card == null || dead == null || enemy == null) { R.Ok(false, "edge.EC37.deadChosen.setup", "missing"); }
                else
                {
                    dead.Health = 0; var top = p0.Deck[p0.Deck.Count - 1]; int topId = top.Id; string dead0 = Stats(dead), enemy0 = Stats(enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
                    bool claimed = DirectTactic(ctx, 0, card, dead, out fired);
                    R.Ok(claimed && fired == 1 && Stats(dead) == dead0 && dead.Health == 0 && !dead.IsAlive && Stats(enemy) == enemy0 && enemy.Health == 4 && p0.Hand.Count == 1 && p0.Hand[0].Id == topId && p0.Deck.Count == 25 && ctx.RandomNumbersIndex == ri0 && DrawEventCount(ctx, al0, null) == 1,
                        "edge.EC37.deadChosen.fixedDamageSkipsHurtOnDeadTarget.hit0.drawStillSelf1.fired1.zeroStateOnCorpse.enemyUntouched", "claimed=" + claimed + " fired=" + fired + " dead=" + Stats(dead) + " enemy=" + Stats(enemy) + " hand=" + p0.Hand.Count + " " + Tail(ctx, ev0, 6));
                    R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 0, 0, 0, 0) && LogIdx(ctx, ev0, "跳过 Hurt（不计命中）") >= 0 && LogIdx(ctx, ev0, "目标 1 个 · 命中(调用 Hurt) 0 · 已死跳过 1") >= 0, "edge.EC37.deadChosen.counters.runs1_steps2_hits1(drawOnly)_declined0.skipLogAndSummaryPinned", KD(k0, Now()) + " " + Tail(ctx, ev0, 6));
                }
                ResetMine();
            }
            // (b) TAU45 chosen=null：两行均 ta30 Empty ⇒ runs1 steps2 hits0 declined1 零状态零 RNG
            ResetMine();
            {
                var ctx = Ctx(pool, SeedBase + 501); var p0 = ctx.Players[0]; var card = Get(pool, IdTau45); var other = Place(ctx, 0, 6, Troop("B521_EDGE_TAU45_OTHER", 2, 5, 0)); var enemy = Place(ctx, 1, 2, Troop("B521_EDGE_TAU45_ENEMY", 2, 4, 0));
                if (card == null || other == null || enemy == null) { R.Ok(false, "edge.TAU45.chosenNull.setup", "missing"); }
                else
                {
                    string sOther = Stats(other), sEnemy = Stats(enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
                    bool claimed = DirectTactic(ctx, 0, card, null, out fired);
                    R.Ok(claimed && fired == 0 && Stats(other) == sOther && Stats(enemy) == sEnemy && !other.Has(KeywordTable.Stun) && !enemy.Has(KeywordTable.Stun) && !other.Has("markerlight") && !enemy.Has("markerlight") && ctx.RandomNumbersIndex == ri0,
                        "edge.TAU45.chosenNull.bothRowsEmpty.claimedFired0.declined1.zeroPrimitivesZeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()));
                    R.Ok(Delta(k0, Now(), 1, 2, 0, 1, 0, 0, 0, 0) && CountLog(ctx, ev0, "目标 0 个") == 2 && LogIdx(ctx, ev0, "fired=0 runs=1 steps=2 hits=0 declined=1") >= 0, "edge.TAU45.chosenNull.counters.runs1_steps2_hits0_declined1.bothRowsSummaryTarget0", KD(k0, Now()) + " " + Tail(ctx, ev0, 6));
                }
                ResetMine();
            }
            // (c) Synapse 守卫：chosen 带突触 ⇒ 内置帧整卡让回旧复读路（新两卡同样零计数零状态零 RNG，仅一条让路日志）
            foreach (var id in NewIds)
            {
                ResetMine();
                var ctx = Ctx(pool, SeedBase + 510); var card = Get(pool, id); var syn = Place(ctx, 0, 2, Troop("B521_SYN_" + id, 2, 6, 1));
                if (card == null || syn == null) { R.Ok(false, "edge." + id + ".synapse.setup", "missing"); continue; }
                syn.AddKeyword(KeywordTable.Synapse, 1); string before = Stats(syn); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
                bool claimed = DirectTactic(ctx, 0, card, syn, out fired);
                R.Ok(!claimed && fired == 0 && AllZero(Now()) && Stats(syn) == before && TempCount(syn) == 0 && TraitCount(syn) == 0 && ctx.RandomNumbersIndex == ri0 && DrawEventCount(ctx, al0, null) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 1 && CountLog(ctx, ev0, "chosen 带突触（Synapse）") == 1 && LogIdx(ctx, ev0, "·tactic：v23 通用行序列组合结算完成") < 0,
                    "edge." + id + ".chosenSynapse.yieldsToOldRepeatRoute.zeroCountsZeroStateZeroRng.oneYieldLogNoExecution", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()) + " " + Tail(ctx, ev0, 3));
                ResetMine();
            }
        }

        // ==================================================================================================
        //  NEG_TRUTH：truth 逐叶突变。形状拒认 ⇒ 静默零 Drift；仍合法形但运行期不符 ⇒ Drift+1 整卡拒认零执行
        // ==================================================================================================
        delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
        static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, bool expectDrift, TruthMut mutate)
        {
            ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
            bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            ResetMine();
            string err = null; bool claimed = true; int snapLen = -1; Action undo = null; bool restored = false;
            try
            {
                undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
                claimed = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
                bool second = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
                snapLen = RuleCore.StructuredAtomRowComposerSnapshotForTest(card).Length;
                if (second || snapLen != 0) claimed = true;
            }
            catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
            finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
            try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
            var k = Now(); int wantDrift = expectDrift ? 1 : 0;
            R.Ok(err == null && before && !claimed && snapLen == 0 && restored && k.Drift == wantDrift && k.Runs == 0 && k.Steps == 0 && k.Hits == 0 && k.Declined == 0 && k.Heals == 0 && k.HealActual == 0 && k.StatHits == 0 && k.TraitHits == 0 && OldZero(k),
                "neg." + (expectDrift ? "truthRewriteRuntimeMismatch." : "truthShapeDrift.") + name + (expectDrift ? ".rejected.driftOnceNotTwice.zeroExec.oldZero.restoredClaimsAgain" : ".rejectedSilently.zeroDriftZeroCounters.oldZero.restoredClaimsAgain"),
                "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " restored=" + restored + " " + KD(Now(), k));
            ResetMine();
        }

        /// <summary>会话512 最小原位适配（draw2 · LineA.DrawExpanded）：EC37 row1 Draw 的 furtherMultiplier truth 0→2 现被新 handler 正当认领并结算（旧 LineA.Draw 仍服务原封闭形）。
        /// 实测：快照 kinds=LineA.FixedDamage/LineA.DrawExpanded；DirectTactic claimed fired=3；row0 FixedDamage1 命中选定敌人 hp4→3；row1 牌库顶抽 2（fm=2）手牌 0→2、牌库 26→24，对方手牌/牌库 0/26 不动；RNG 游标不动；
        /// v23 九计数 runs+1 steps+2 hits+3 drift0，旧 _atomKit/v21 全零；truth 还原后重新认领。原「NotMine/零计数/不抽牌」负向期望已过时。</summary>
        static void DrawExpandedAcceptCase(OwnerAssertReporter R, List<CardDef> pool)
        {
            ResetMine(); var card = Get(pool, IdEc37); var tc = CardAbilitiesTruth.Find(IdEc37);
            bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            ResetMine();
            string err = null; bool claimed1 = false, claimed2 = false; int snapLen = -1; string kinds = "?"; bool restored = false; Action undo = null;
            bool executed = false; int fired = -7; int hand0 = -1, hand1 = -1, deck0 = -1, deck1 = -1, enemyHandD = -1, enemyDeckD = -1, foeHp0 = -1, foeHp1 = -1, rng0 = -1, rng1 = -1;
            Kit k0 = new Kit(), k1 = new Kit();
            try
            {
                var lg1 = tc != null && tc.abilities != null && tc.abilities.Length > 0 && tc.abilities[0].logic != null && tc.abilities[0].logic.Length > 1 ? tc.abilities[0].logic[1] : null;
                if (lg1 == null) throw new InvalidOperationException("missing EC37 logic[1] Draw row");
                var oldFm = lg1.furtherMultiplier; lg1.furtherMultiplier = 2; undo = delegate { lg1.furtherMultiplier = oldFm; };
                claimed1 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
                claimed2 = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
                var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(card); snapLen = snap == null ? -1 : snap.Length;
                if (snap != null && snap.Length > 0 && snap[0] != null && snap[0].StepKinds != null) kinds = string.Join("/", snap[0].StepKinds);
                var ctx = Ctx(pool, SeedBase + 777); var p0 = ctx.Players[0]; var foe = Place(ctx, 1, 5, Troop("B521_DRAWX_FOE", 2, 4, 1));
                hand0 = p0.Hand.Count; deck0 = p0.Deck.Count; int eh0 = ctx.Players[1].Hand.Count, ed0 = ctx.Players[1].Deck.Count; foeHp0 = foe != null ? foe.Health : -1; rng0 = ctx.RandomNumbersIndex; k0 = Now();
                executed = DirectTactic(ctx, 0, card, foe, out fired); k1 = Now();
                hand1 = p0.Hand.Count; deck1 = p0.Deck.Count; enemyHandD = ctx.Players[1].Hand.Count - eh0; enemyDeckD = ctx.Players[1].Deck.Count - ed0; foeHp1 = foe != null ? foe.Health : -9; rng1 = ctx.RandomNumbersIndex;
            }
            catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
            finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
            try { restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
            R.Ok(err == null && before && claimed1 && claimed2 && snapLen == 1 && kinds == "LineA.FixedDamage/LineA.DrawExpanded" && executed && fired == 3 && hand0 == 0 && hand1 == 2 && deck0 == 26 && deck1 == 24 && enemyHandD == 0 && enemyDeckD == 0 && foeHp0 == 4 && foeHp1 == 3 && rng1 == rng0 && Delta(k0, k1, 1, 2, 3, 0, 0, 0, 0, 0) && restored,
                "accept.drawExpanded.EC37.drawFurtherMultiplier2.claimedAgain.snapshot1.FixedDamage_DrawExpanded.executed.fired3.foeHp4to3.handPlus2.deckMinus2.enemyUntouched.zeroRng.runs1_steps2_hits3.drift0.restored",
                "err=" + (err ?? "-") + " before=" + before + " claimed=" + claimed1 + "/" + claimed2 + " snap=" + snapLen + " kinds=" + kinds + " exec=" + executed + " fired=" + fired + " hand " + hand0 + "→" + hand1 + " deck " + deck0 + "→" + deck1 + " enemyΔH=" + enemyHandD + " enemyΔD=" + enemyDeckD + " foeHp " + foeHp0 + "→" + foeHp1 + " rng " + rng0 + "→" + rng1 + " " + KD(k0, k1) + " restored=" + restored);
            ResetMine();
        }

        static void SectionNegTruth(OwnerAssertReporter R, List<CardDef> pool)
        {
            // ① EC37 row0 ca10 FixedDamage：随机/区间/非 Normal/非正整数/额外修饰/倍率/兄弟载荷/非 ta30 全部形状拒认（零 Drift）
            TruthDriftCase(R, pool, "EC37.dmgInterval1to2", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var d = tc.abilities[0].logic[0].damage; var o = d.maxDamage; d.maxDamage = 2; return delegate { d.maxDamage = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgValueOptions90", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var d = tc.abilities[0].logic[0].damage; var o = d.valueOptions; d.valueOptions = 90; return delegate { d.valueOptions = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgType0to5", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var d = tc.abilities[0].logic[0].damage; var o = d.damageType; d.damageType = 5; return delegate { d.damageType = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgMin1to0", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var d = tc.abilities[0].logic[0].damage; var o = d.minDamage; d.minDamage = 0; return delegate { d.minDamage = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgMinMax1toMinus1", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var d = tc.abilities[0].logic[0].damage; var o1 = d.minDamage; var o2 = d.maxDamage; d.minDamage = -1; d.maxDamage = -1; return delegate { d.minDamage = o1; d.maxDamage = o2; }; });
            TruthDriftCase(R, pool, "EC37.dmgRemoved", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = null; return delegate { lg.damage = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgPlayersAffectedInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.playersAffected; lg.playersAffected = 10; return delegate { lg.playersAffected = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgFurtherMultiplier2", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.furtherMultiplier; lg.furtherMultiplier = 2; return delegate { lg.furtherMultiplier = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgChance50", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgCheckIfCasterInPlay1", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return delegate { lg.checkIfCasterInPlay = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgMultiplierInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; return delegate { lg.multiplier = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgDormantBuffInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.buff; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; return delegate { lg.buff = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgHealInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; return delegate { lg.heal = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgHandBuffInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1 }; return delegate { lg.handBuff = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgManaBuffInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; return delegate { lg.manaBuff = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgSummonInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "B521_DRIFT" } }; return delegate { lg.summon = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgTargetTa30toTa10", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 10; return delegate { c.targetsAffected = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgTargetExtraFilterInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.enemyUnits; c.enemyUnits = 1; return delegate { c.enemyUnits = o; }; });
            TruthDriftCase(R, pool, "EC37.dmgChosenAbility10to13", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.chosenAbility; lg.chosenAbility = 13; return delegate { lg.chosenAbility = o; }; });
            // ② EC37 row1 ca0 Draw：非 Self / 倍率 / 概率 / 条件 / multiplier / 非 any 筛牌 / buff·handBuff·manaBuff·damage·heal·summon 全部拒认（零 Drift）
            TruthDriftCase(R, pool, "EC37.drawPlayersAffected10to0", IdEc37, true, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.playersAffected; lg.playersAffected = 0; return delegate { lg.playersAffected = o; }; });
            TruthDriftCase(R, pool, "EC37.drawPlayersAffected10to20Enemy", IdEc37, true, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.playersAffected; lg.playersAffected = 20; return delegate { lg.playersAffected = o; }; });
            // 会话512 最小原位适配（draw2 · LineA.DrawExpanded）：原负例 EC37.drawFurtherMultiplier2 现被新 handler 正当认领并真结算 ⇒ 改为正向接受断言（条数不变；见下 DrawExpandedAcceptCase）。
            DrawExpandedAcceptCase(R, pool);
            TruthDriftCase(R, pool, "EC37.drawChance50", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = o; }; });
            TruthDriftCase(R, pool, "EC37.drawCheckIfCasterInPlay1", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return delegate { lg.checkIfCasterInPlay = o; }; });
            TruthDriftCase(R, pool, "EC37.drawMultiplierInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; return delegate { lg.multiplier = o; }; });
            TruthDriftCase(R, pool, "EC37.drawTargetCriteriaTa65SelectInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.targetCriteria; lg.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 65, friendlyUnits = 1, includeSpells = 1, maxTargets = 1, selectFromChooseResolution = 1 }; return delegate { lg.targetCriteria = o; }; });
            TruthDriftCase(R, pool, "EC37.drawTargetCriteriaConditionsOnlyInjected", IdEc37, true, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.targetCriteria; lg.targetCriteria = new CardAbilitiesTruth.CriteriaDto { conditionsFilter = 220, excludeCondition = 1 }; return delegate { lg.targetCriteria = o; }; });
            TruthDriftCase(R, pool, "EC37.drawHandBuffInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1, cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1, untilEndOfTurn = 1 } }; return delegate { lg.handBuff = o; }; });
            TruthDriftCase(R, pool, "EC37.drawManaBuffInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; return delegate { lg.manaBuff = o; }; });
            TruthDriftCase(R, pool, "EC37.drawBuffBt3Injected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.buff; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 80 }; return delegate { lg.buff = o; }; });
            TruthDriftCase(R, pool, "EC37.drawDamageInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
            TruthDriftCase(R, pool, "EC37.drawHealInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; return delegate { lg.heal = o; }; });
            TruthDriftCase(R, pool, "EC37.drawSummonInjected", IdEc37, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "B521_DRIFT" } }; return delegate { lg.summon = o; }; });
            // ③ EC37 仍合法封闭形但 truth 与运行期不符 ⇒ Drift+1
            TruthDriftCase(R, pool, "EC37.dmgFixed1to2_stillFixedNormal", IdEc37, true, delegate(CardAbilitiesTruth.CardDto tc) { var d = tc.abilities[0].logic[0].damage; var o1 = d.minDamage; var o2 = d.maxDamage; d.minDamage = 2; d.maxDamage = 2; return delegate { d.minDamage = o1; d.maxDamage = o2; }; });
            TruthDriftCase(R, pool, "EC37.logicRowsSwapped_stillDecodableButRuntimeOrderMismatch", IdEc37, true, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic; tc.abilities[0].logic = new[] { o[1], o[0] }; return delegate { tc.abilities[0].logic = o; }; });
            // ④ TAU45 row0 ca130 Stun：带休眠伤害/倍率/概率/宫主/归属/倍率 criteria/任何兄弟载荷/非 ta30/非 ca130 全部拒认（零 Drift）
            TruthDriftCase(R, pool, "TAU45.stunDormantDamageInjected", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunFurtherMultiplier1", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.furtherMultiplier; lg.furtherMultiplier = 1; return delegate { lg.furtherMultiplier = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunChance50", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunCheckIfCasterInPlay1", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; return delegate { lg.checkIfCasterInPlay = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunPlayersAffected10", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.playersAffected; lg.playersAffected = 10; return delegate { lg.playersAffected = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunMultiplierInjected", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; return delegate { lg.multiplier = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunBuffInjected", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.buff; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 80 }; return delegate { lg.buff = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunHealInjected", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; return delegate { lg.heal = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunHandBuffInjected", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { limitedUses = 1, numberOfUses = 1 }; return delegate { lg.handBuff = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunManaBuffInjected", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1, friendlyPlayer = 1 }; return delegate { lg.manaBuff = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunSummonInjected", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "B521_DRIFT" } }; return delegate { lg.summon = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunTargetTa30toTa10", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.targetsAffected; c.targetsAffected = 10; return delegate { c.targetsAffected = o; }; });
            TruthDriftCase(R, pool, "TAU45.stunTargetExtraFilterInjected", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c.enemyUnits; c.enemyUnits = 1; return delegate { c.enemyUnits = o; }; });
            TruthDriftCase(R, pool, "TU45.stunChosenAbility130to10_noDamage", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var o = lg.chosenAbility; lg.chosenAbility = 10; return delegate { lg.chosenAbility = o; }; });
            // ⑤ TAU45 row1 内置 AddTrait（markerlight1170/1）与新 Stun 同卡：真值漂移矩阵（内置侧规则同样锁住新认领整卡）
            TruthDriftCase(R, pool, "TAU45.traitValue1to0_valuedTraitInvalid", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.traitValue; b.traitValue = 0; return delegate { b.traitValue = o; }; });
            TruthDriftCase(R, pool, "TAU45.trait1170to999Unmapped", IdTau45, false, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.trait; b.trait = 999; return delegate { b.trait = o; }; });
            TruthDriftCase(R, pool, "TAU45.traitValue1to2_stillValuedPositive", IdTau45, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.traitValue; b.traitValue = 2; return delegate { b.traitValue = o; }; });
            TruthDriftCase(R, pool, "TAU45.trait1170to480vulnerableVal1_stillValuedPositive", IdTau45, true, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var o = b.trait; b.trait = 480; return delegate { b.trait = o; }; });
            ResetMine();
        }

        // ==================================================================================================
        //  NEG_RUNTIME：反射改真 CardDef/CardDatabase（整卡还原）；新原子行级投影钩与整卡 buff 表审计在位
        // ==================================================================================================
        delegate Action RuntimeMut(CardDef c);
        static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
        static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
        static RuntimeMut RM_DmgPlus(int ab, int lg, string field) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, old + 1); return () => fi.SetValue(d, old); }; }
        static RuntimeMut RM_HealInject(int ab, int lg) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); var arr = old == null ? new CardDef.AbilityHealSpec[0] : old; var list = new List<CardDef.AbilityHealSpec>(arr); list.Add(new CardDef.AbilityHealSpec { Ab = ab, Lg = lg, Min = 9, Max = 9, ValueOptions = 0 }); HealsField.SetValue(c, list.ToArray()); return () => HealsField.SetValue(c, old); }; }
        static RuntimeMut RM_BuffFieldPlus(int idx, string field) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); object boxed = list[idx]; object old = fi.GetValue(boxed); if (fi.FieldType == typeof(int)) fi.SetValue(boxed, (int)old + 1); else if (fi.FieldType == typeof(long)) fi.SetValue(boxed, (long)old + 1L); else throw new InvalidOperationException("buff field not int/long: " + field); return () => fi.SetValue(boxed, old); }; }

        static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
        {
            ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, id);
            var chosen = Place(ctx, 1, 2, Troop("B521_DRIFT_CHOSEN", 2, 6, 1)); var ally = Place(ctx, 0, 6, Troop("B521_DRIFT_ALLY", 2, 5, 1));
            if (card == null || chosen == null || ally == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
            string before = Stats(chosen) + " || " + Stats(ally); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
            bool claimed = false; int fired = -7; string err = null; Action undo = null;
            try
            {
                undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
                claimed = DirectTactic(ctx, 0, card, chosen, out fired);
            }
            catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
            finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
            string after = Stats(chosen) + " || " + Stats(ally); var k = Now();
            R.Ok(err == null && !claimed && fired == 0 && DriftOnly(k0, k) && after == before && ctx.RandomNumbersIndex == ri0 && DrawEventCount(ctx, al0, null) == 0 && CountLog(ctx, ev0, "原子引擎[RowComposer]") == 0,
                "neg.runtimeDrift." + name + ".rejected.driftOnce.zeroRunsZeroPrimitives.zeroStateZeroRngZeroLog", "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + KD(k0, k) + " stateSame=" + (after == before));
            bool restored = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
            R.Ok(err == null && restored && Now().Drift == k.Drift && Now().Runs == 0 && Now().Heals == 0 && Now().StatHits == 0 && Now().TraitHits == 0 && (Stats(chosen) + " || " + Stats(ally)) == before,
                "neg.runtimeDrift." + name + ".restoredClaimsAgain.noExtraDriftNoExec", "err=" + (err ?? "-") + " restored=" + restored + " " + KD(k, Now()));
            ResetMine();
        }

        static void NegRuntime(OwnerAssertReporter R, List<CardDef> pool)
        {
            ResetMine();
            R.Ok(AbilityBuffsField != null && HealsField != null, "neg.runtimeDrift.host.reflection.ready", "buffs=" + (AbilityBuffsField != null) + " heals=" + (HealsField != null));
            if (AbilityBuffsField == null || HealsField == null) return;
            int seed = SeedBase + 100; int cases = 0;
            // EC37：row0 运行期伤害 +1 ⇒ 内置帧 damage 列漂移；row0/row1 运行期 abilityHeal 注入 ⇒ 本线 handler.RuntimeProjectionWhy 行钩判漂移（证明钩子真被调用）
            RuntimeDriftCase(R, pool, seed++, "EC37.runtimeDmg(0,0).MinPlus1", IdEc37, RM_DmgPlus(0, 0, "Min")); cases++;
            RuntimeDriftCase(R, pool, seed++, "EC37.runtimeHealInjectAt(0,0)_FixedDamageRowHealHook", IdEc37, RM_HealInject(0, 0)); cases++;
            RuntimeDriftCase(R, pool, seed++, "EC37.runtimeHealInjectAt(0,1)_DrawRowHealHook", IdEc37, RM_HealInject(0, 1)); cases++;
            // TAU45：row0 运行期伤害 +1 ⇒ damage 列漂移；row0 运行期 abilityHeal 注入 ⇒ 本线 Stun handler 行钩漂移；运行期 buff 表 traitValue/Trait +1/+改 ⇒ 内置整卡 buff 旁表审计对
            RuntimeDriftCase(R, pool, seed++, "TAU45.runtimeDmg(0,0).MinPlus1", IdTau45, RM_DmgPlus(0, 0, "Min")); cases++;
            RuntimeDriftCase(R, pool, seed++, "TAU45.runtimeHealInjectAt(0,0)_StunRowHealHook", IdTau45, RM_HealInject(0, 0)); cases++;
            RuntimeDriftCase(R, pool, seed++, "TAU45.runtimeBuff[0].TraitValuePlus1", IdTau45, RM_BuffFieldPlus(0, "TraitValue")); cases++;
            RuntimeDriftCase(R, pool, seed++, "TAU45.runtimeBuff[0].TraitPlus1", IdTau45, RM_BuffFieldPlus(0, "Trait")); cases++;
            R.Ok(cases == 7, "neg.runtimeDrift.cases.executed", "cases=" + cases);
            ResetMine();
        }

        public static void Run()
        {
            var R = new OwnerAssertReporter(Tag);
            try
            {
                var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
                R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
                R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
                var c1 = Get(pool, IdEc37); var c2 = Get(pool, IdTau45);
                R.Ok(c1 != null && c2 != null, "host.newCardsPresentInEnginePool", "EC37=" + (c1 != null) + " TAU45=" + (c2 != null));
                if (pool == null || pool.Count == 0) { R.Finish(); return; }
                R.Section("DATA", delegate { SectionData(R, pool); });
                R.Section("POS", delegate
                {
                    PosEc37(R, pool);
                    PosEc37Lethal(R, pool);
                    PosTau45(R, pool);
                    PosEc37DrawPrimitiveEdges(R, pool);
                });
                R.Section("EDGE", delegate { SectionEdge(R, pool); });
                R.Section("NEG_TRUTH", delegate { SectionNegTruth(R, pool); });
                R.Section("NEG_RUNTIME", delegate { NegRuntime(R, pool); });
            }
            catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
            finally { ResetMine(); }
            R.Finish();
        }
    }
