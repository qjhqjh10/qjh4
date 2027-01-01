// 会话514 F2：damage2 整卡三卡 Player L2 定向夹具（仅测试）
//
// ── 范围（只新增本 partial 文件；⛔ 不改主文件 switch / 产品 / truth / 台账 / 断言 / 工具）────────────────────────────────────
//   产品：RuleCore 的入口帧 trigger0_tactic_damage_bulk（TacticDamageBulkTrigger0Frame，Order=5）+ 私有行原子 TacticDamageBulk.Damage
//         + 私有目标形 ta10_enemy_all_random_crop（ResolveUnitTargets 随机无放回裁剪）。三卡运行期（cards_engine.json）：
//     1) ATOM_S514_F2_INFERNAL     453b0e8f88e094a17866a6979f389ef5 Infernal Gaze（隐藏战术；tactic/cardType20/spellType90；cost1；targeted0；
//         cardTraits=[ephemeral(5,0)]；ability[0] trigger0 单行 ca10：ta10 敌方全池(督军+随从+残骸) maxTargets1；vo90/type5 区间 [1,2]；休眠 bt3 buff(trait330) 只入闸不施加）。
//     2) ATOM_S514_F2_GROTBOMB     GOF32 Grot Bomb（可见战术；tactic/cardType20/spellType0；cost1；targeted0；cardTraits=[]；单行 ca10：ta10 敌方全池 maxTargets1；vo0/type0 固定 3；fm1；休眠 bt1 EOT buff 甲+1/血+3 只入闸不施加）。
//     3) ATOM_S514_F2_SKORCHA      GOF44 Skorcha Assault（可见战术；tactic/cardType20/spellType0；cost4；targeted0；cardTraits=[]；单行 ca10：ta10 敌方全池 maxTargets3；vo90/type5 区间 [2,4]；fm1；休眠 bt1 EOT melee+2 只入闸不施加）。
//     4) ATOM_S514_F2_SKORCHA_SMALL 同上 GOF44 的「敌池恰 3 = maxTargets3 ⇒ 不裁剪」分支。
//
// ── 真入口（四景同一套）────────────────────────────────────────────────────────────────────────────────────────────
//   EnsureMyTurn → RaiseEnergy(20/20，仅夹具给足费用) → V11ClearMinions（清双方非督军格）→ V18ClearOwnHand（清本机引擎手牌）
//   → V11InjectEnemyUnit 摆真 CardDatabase 真卡：己方 SW5 旁观（己方 slot3）+ 敌方多张高血真卡随从 + 敌方督军天然在场
//   → AddToHand(真 CardDef → 真 CardInstance) → HandIndexOf → drv.SimulatePlay(engineHandIdx, -1)（三卡运行期 targeted=0，无指定目标）
//   → RuleCore.PumpActionQueues → WaitForSeconds(1.5) → RuleCore.PumpActionQueues → 只读快照。不结束回合、不跑 AI、不再点任何东西。
//   ⛔ 不直调任何 TryExecute*ForTest / TacticDamageBulkTryExecuteForTest / 内部执行体；只调公开只读 ForTest 计数与诊断文本。
//
// ── 摆盘明示（夹具预备/非自然）──────────────────────────────────────────────────────────────────────────────────────
//   · RaiseEnergy / V11ClearMinions / V18ClearOwnHand / V11InjectEnemyUnit / AddToHand 均为既有夹具注入口（同 S513 四夹具口径）。
//   · 敌方随从卡（全部为 cards_engine.json 实存、armour=0、abilityTriggers=[]、hasActiveAbility=0 的高血真单位，避免受伤触发反伤/狂怒等噪声）：
//       BL33 Vex Machinator(hp12) · BL26 Obliterator(hp8) · ASH68 Night Spinner(hp8) · ASH27 Falcon(hp7) ·
//       TAU23 Breacher Shas'ui(hp6) · BL19 Chaos Terminator(hp6) · AM33 Basilisk(hp8) · TL38 Hive Guard(hp6)
//   · armorOrNeg=1 是 V11InjectEnemyUnit 既有参数「直接覆盖 Armor 字段（模拟带护甲）」，属夹具预备；被覆盖的真卡印刷护甲均为 0。
//     Infernal：前 4 张 Armor=1、后 4 张自然 Armor=0（混合）；Grot Bomb / Skorcha 两景：注入的 8 或 2 张随从全部 Armor=1。
//   · 敌方督军为真 Player 开局天然在场者（未改其任何字段）；己方督军 + 己方 SW5 旁观均应逐字不动。
//
// ── 期望读数来源（详见 _tmp_view/s514_agents/f2/报告.md）────────────────────────────────────────────────────────────
//   · 产品源码 StructuredAbility_AtomComposer_TacticDamageBulk.cs：Dispatch runs+1；每步 steps+1；ExecuteRow 逐存活目标（区间时 ctx.GetRandomInt(min,max+1) 后）
//     调唯一原语 Hurt，stepHits++ → hits+=fired，totalHits==0 才 declined++；Rolls += 每个存活目标实掷次数。
//   · TargetContractsApplyTrim（RuleCore.TargetContracts.cs:723-751）：只有 maxTargets≥1 且 pool.Count>maxTargets 才随机无放回抽 maxTargets 次，
//     每次 ctx.GetRandomInt(0,copy.Count) 消耗一格游标（copy.Count≤1 不耗）。ta10 池 = 敌方督军 + 在场存活随从（PlayOrder 升序）。
//   · BattleContextRandom.GetRandomInt：区间掷骰 maxExcl = max+1 > min+1 ⇒ 每目标消耗一格；固定伤害不掷。
//     ⇒ Infernal：敌池 9>1 ⇒ 裁 1 耗 1 格 + 命中恰 1 个存活目标掷 1 格 = 游标 Δ2，rollsΔ1，hitsΔ1，fired1。
//     ⇒ Grot Bomb：敌池 9>1 ⇒ 裁 1 耗 1 格；固定 3 不掷 ⇒ 游标 Δ1，rollsΔ0，hitsΔ1，fired1。
//     ⇒ Skorcha：敌池 9>3 ⇒ 裁 3 耗 3 格 + 3 个存活目标各掷 1 格 = 游标 Δ6，rollsΔ3，hitsΔ3，fired3（同 s513 damage2 报告 POS_LIVE「敌池 5>max3 ⇒ 游标+6、rollsΔ3、fired3」）。
//     ⇒ Skorcha_SMALL：敌池 3(督军+2 随从) ≤ max3 ⇒ 不裁剪耗 0 格 + 3 个目标各掷 1 格 = 游标 Δ3，rollsΔ3，hitsΔ3，fired3。
//   · 伤害落点：Hurt → ApplyDamage → DamageAfterReduction：非残骸且有 Armor A 时实扣 max(1, 掷出值 − A)，护甲不消耗；无护甲实扣掷出值；固定 3 同式。
//     ⇒ Armor=1 的随从：Infernal 区间[1,2] 实扣恒为 1（掷 1 或 2 都被减到下限 1，无法反推点数）；Grot Bomb 固定 3 实扣 2（护甲减伤实证）；
//        Skorcha 区间[2,4] 实扣 1/2/3 ⇒ 反推掷出 2/3/4（与点数一一对应）。
//   · 休眠残键不施加：所有单位除命中目标的 Health 外，Attack/Ranged/Armour/MaxHealth/TempBuffs 条数与内容/TraitEffects/关键词/markOfChaos 逐字不变。
//   · v23 内置九计数与旧 lane（v21/v20/_atomKit/v14–v20/旧 Scb·Dh·Pilot/Mana/Summon/Frame）增量全 0：本帧自有 Dispatch 不调 base。
//
// ── 随机性口径（如实、不过度承诺）──────────────────────────────────────────────────────────────────────────────────
//   ta10_enemy_all_random_crop 的目标是随机无放回抽出的；敌池含敌方督军（includeHero=1）⇒ 单抽场景命中督军或随从皆合法。
//   断言按「结果自适应」：命中的目标数必须恰为 min(池大小, maxTargets)，每个命中目标实扣必须落在按掷骰区间+护甲规则允许的集合内，
//   其余全部敌方（含督军）与全部己方逐字不动。命中督军/随从各自计数如实写 RESULT（hitWarlord/hitMinionCount/rolledInferred），不伪造具体落点。
//   ⛔ 本夹具不改 RNG、不预读 RandomNumbers、不假定命中哪一个；只读 RandomNumbersIndex 前后差与产品 Rolls 计数。
// ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static partial class BattleDirectedFixture
{
    /// <summary>会话514 F2 全部 case 标签（主对话照抄进 RunIfRequested 的 switch；本文件不改 switch）。</summary>
    public static readonly string[] S514F2Cases = { "ATOM_S514_F2_INFERNAL", "ATOM_S514_F2_GROTBOMB", "ATOM_S514_F2_SKORCHA", "ATOM_S514_F2_SKORCHA_SMALL" };

    // ── 私有只读快照类型/helper（全部 S514F2* 前缀；不改任何状态）──────────────────────────────────────────────────────

    sealed class S514F2Bulk
    {
        public int Runs, Steps, Hits, Declined, Drift, Rolls;
    }

    sealed class S514F2Counters
    {
        public S514F2Bulk Bulk;
        public S513Atom Lane;   // 既有 S513 聚合：V23AtomNow() + Mana/Summon/Frame/旧 Scb·Dh·Pilot
    }

    static S514F2Bulk S514F2BulkNow()
    {
        return new S514F2Bulk
        {
            Runs = RuleCore.StructuredTacticDamageBulkRunsForTest,
            Steps = RuleCore.StructuredTacticDamageBulkStepsForTest,
            Hits = RuleCore.StructuredTacticDamageBulkHitsForTest,
            Declined = RuleCore.StructuredTacticDamageBulkDeclinedForTest,
            Drift = RuleCore.StructuredTacticDamageBulkDriftRejectsForTest,
            Rolls = RuleCore.StructuredTacticDamageBulkRollsForTest,
        };
    }

    static S514F2Counters S514F2CountersNow()
    {
        return new S514F2Counters { Bulk = S514F2BulkNow(), Lane = S513AtomNow() };
    }

    static string S514F2BulkText(S514F2Bulk c)
    {
        if (c == null) return "null";
        return "bulkRuns=" + c.Runs + " bulkSteps=" + c.Steps + " bulkHits=" + c.Hits + " bulkDeclined=" + c.Declined + " bulkDrift=" + c.Drift + " bulkRolls=" + c.Rolls;
    }

    static string S514F2CountersText(S514F2Counters c)
    {
        if (c == null) return "null";
        return S514F2BulkText(c.Bulk) + " || " + S513AtomText(c.Lane);
    }

    static string S514F2BulkDeltaText(S514F2Bulk b, S514F2Bulk a)
    {
        if (b == null || a == null) return "null";
        return "bulkRuns" + Gof72UiSigned(a.Runs - b.Runs) + " bulkSteps" + Gof72UiSigned(a.Steps - b.Steps) + " bulkHits" + Gof72UiSigned(a.Hits - b.Hits)
             + " bulkDeclined" + Gof72UiSigned(a.Declined - b.Declined) + " bulkDrift" + Gof72UiSigned(a.Drift - b.Drift) + " bulkRolls" + Gof72UiSigned(a.Rolls - b.Rolls);
    }

    /// <summary>旧 lane（Mana/Summon/TriggerFrames/旧 Scb·Dh·Pilot）逐计数相等。v23 九计数另由 V23AtomDeltaOk 精确闸零。</summary>
    static bool S514F2LaneOthersZero(S513Atom b, S513Atom a)
    {
        if (b == null || a == null) return false;
        return a.ManaRows == b.ManaRows && a.ManaApplied == b.ManaApplied && a.ManaSpirit == b.ManaSpirit && a.ManaFaith == b.ManaFaith && a.ManaQuest == b.ManaQuest && a.ManaCreate == b.ManaCreate && a.ManaRefill == b.ManaRefill
            && a.SumRows == b.SumRows && a.SumRounds == b.SumRounds && a.Summoned == b.Summoned && a.SumVfx == b.SumVfx
            && a.FrameAtt == b.FrameAtt && a.FrameRuns == b.FrameRuns && a.FrameSteps == b.FrameSteps && a.FrameHits == b.FrameHits && a.FrameDeclined == b.FrameDeclined && a.FrameDrift == b.FrameDrift
            && a.ScbExec == b.ScbExec && a.DhExec == b.DhExec && a.PilotExec == b.PilotExec;
    }

    /// <summary>单位的「非伤害面」快照：刻意不含 Health（伤害只许改这一格），其余面板/上限/护甲/残骸/存活/TempBuffs 条数与逐格内容/TraitEffects/关键词/markOfChaos 全收。
    /// 休眠残键（GOF32 甲+1 血+3、GOF44 EOT melee+2、Infernal bt3 trait330）若被误施加，必在此快照显形。只读。</summary>
    static string S514F2CoreSnap(UnitState u)
    {
        if (u == null) return "unit=null";
        return "instanceId=" + u.InstanceId + " id=" + (u.Card != null ? u.Card.Id : "?") + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " mhp=" + u.MaxHealth
            + " rem=" + (u.IsRemnant ? 1 : 0) + " alive=" + (u.IsAlive ? 1 : 0) + " tmpN=" + V18TempCount(u) + " trN=" + V18TraitRecCount(u) + " moc=" + u.KwValue("markOfChaos")
            + " kw[" + V21Kws(u) + "] temps{" + V21TmpDump(u) + "} recs{" + V21RecDump(u) + "}";
    }

    sealed class S514F2Enemy
    {
        public string Role, CardId;
        public int Slot;
        public UnitState U;
        public int Hp0, Hp1, Mhp0, Mhp1, Arm0, Arm1, Tmp0, Tmp1, Tr0, Tr1;
        public bool Alive0, Alive1, Rem0, Rem1, Shield0, Shield1, Invuln0, Invuln1, Dodge0, Dodge1, Vuln0;
        public string Core0, Core1, Full0, Full1;
        public bool Hit, LossOk;
        public int Loss, RolledInferred;
    }

    static S514F2Enemy S514F2EnemyBefore(string role, int slot, UnitState u)
    {
        var e = new S514F2Enemy { Role = role, Slot = slot, U = u, RolledInferred = -1 };
        if (u == null) { e.CardId = "null"; e.Core0 = "unit=null"; e.Full0 = "unit=null"; return e; }
        e.CardId = u.Card != null ? u.Card.Id : "?";
        e.Hp0 = u.Health; e.Mhp0 = u.MaxHealth; e.Arm0 = u.Armor; e.Tmp0 = S513TmpN(u); e.Tr0 = V18TraitRecCount(u);
        e.Alive0 = u.IsAlive; e.Rem0 = u.IsRemnant; e.Shield0 = u.HasShield; e.Invuln0 = u.Has("invulnerable"); e.Dodge0 = u.Has("dodge"); e.Vuln0 = u.Has("vulnerable");
        e.Core0 = S514F2CoreSnap(u); e.Full0 = V23Snap(u);
        return e;
    }

    /// <summary>打出后逐目标读数 + 实扣合法性判定（只读）。伤害经唯一原语 Hurt：护盾/闪避/无敌挡下实扣 0（盾/闪避消耗）；残骸不减甲；否则 Armor&gt;0 实扣 max(1, 原值−Armor)。</summary>
    static void S514F2EnemyAfter(S514F2Enemy e, int dmin, int dmax)
    {
        e.Hit = false; e.LossOk = false; e.RolledInferred = -1;
        var u = e.U;
        if (u == null) return;
        e.Hp1 = u.Health; e.Mhp1 = u.MaxHealth; e.Arm1 = u.Armor; e.Tmp1 = S513TmpN(u); e.Tr1 = V18TraitRecCount(u);
        e.Alive1 = u.IsAlive; e.Rem1 = u.IsRemnant; e.Shield1 = u.HasShield; e.Invuln1 = u.Has("invulnerable"); e.Dodge1 = u.Has("dodge");
        e.Core1 = S514F2CoreSnap(u); e.Full1 = V23Snap(u);
        e.Loss = e.Hp0 - e.Hp1;
        e.Hit = e.Hp1 < e.Hp0 || (e.Shield0 && !e.Shield1) || (e.Dodge0 && !e.Dodge1);
        if (!e.Hit) return;
        if (e.Shield0 || e.Dodge0 || e.Invuln0)
        {
            bool noHp = e.Hp1 == e.Hp0;
            bool consumed = (!e.Shield0 || !e.Shield1) && (!e.Dodge0 || !e.Dodge1);
            e.LossOk = noHp && (e.Invuln0 || consumed);
            e.RolledInferred = -1;
            return;
        }
        int hits = 0, only = -1;
        for (int d = dmin; d <= dmax; d++)
        {
            int loss = d;
            if (!e.Rem0 && e.Arm0 > 0) loss = Math.Max(1, d - e.Arm0);
            if (loss == e.Loss) { hits++; only = d; }
        }
        e.LossOk = hits > 0 && e.Loss > 0 && !e.Vuln0;   // Vulnerable 加伤不在本批三卡场景（真卡/真督军实测无该关键词时 Vuln0=false）
        if (hits == 1) e.RolledInferred = only;
    }

    sealed class S514F2Cfg
    {
        public string Fx, CardId, Scenario, Dormant, Note;
        public int ExpectedCost, DmgMin, DmgMax, MaxTargets;
        public bool Range;
        public int[] MinionSlots, MinionArmors;
        public string[] MinionIds;
    }

    // ── 四个 case 的薄包装（标签 → 配置 → 共用真手牌路径）───────────────────────────────────────────────────────────────

    static IEnumerator RunS514F2Infernal(BattleDriver drv)
    {
        return S514F2Run(drv, new S514F2Cfg
        {
            Fx = "ATOM_S514_F2_INFERNAL", CardId = "453b0e8f88e094a17866a6979f389ef5", Scenario = "INFERNAL_GAZE_HIDDEN_EPHEMERAL_TA10_CROP1_RANGE_1_2",
            ExpectedCost = 1, DmgMin = 1, DmgMax = 2, MaxTargets = 1, Range = true,
            MinionSlots = new[] { 0, 1, 2, 3, 5, 6, 7, 8 },
            MinionIds = new[] { "BL33", "BL26", "ASH68", "ASH27", "TAU23", "BL19", "AM33", "TL38" },
            MinionArmors = new[] { 1, 1, 1, 1, -1, -1, -1, -1 },
            Dormant = "abilityBuffs[buffType3,trait330,traitValue0,markOfChaosType50]只入闸不施加(allUnitsCoreSame)",
            Note = "S514_F2_INFERNAL_realHand_realSimulatePlay_idx-1_infernalGazeHiddenEphemeral_cost1_ta10enemyAllCrop_max1_vo90type5[1,2]_dmgHurtArmourPassive_cursor+2_rolls+1_fired1_dormantBt3NotApplied_v23AndLaneDelta0",
        });
    }

    static IEnumerator RunS514F2GrotBomb(BattleDriver drv)
    {
        return S514F2Run(drv, new S514F2Cfg
        {
            Fx = "ATOM_S514_F2_GROTBOMB", CardId = "GOF32", Scenario = "GROT_BOMB_TA10_CROP1_FIXED3_FM1",
            ExpectedCost = 1, DmgMin = 3, DmgMax = 3, MaxTargets = 1, Range = false,
            MinionSlots = new[] { 0, 1, 2, 3, 5, 6, 7, 8 },
            MinionIds = new[] { "BL33", "BL26", "ASH68", "ASH27", "TAU23", "BL19", "AM33", "TL38" },
            MinionArmors = new[] { 1, 1, 1, 1, 1, 1, 1, 1 },
            Dormant = "abilityBuffs[buffType1,armour+1,health+3,untilEndOfTurn0]只入闸不施加(allUnitsCoreSame)",
            Note = "S514_F2_GROTBOMB_realHand_realSimulatePlay_idx-1_cost1_ta10enemyAllCrop_max1_fixed3Normal_fm1_oneTargetHit_armouredMinionLoses2_plainWarlordLoses3_cursor+1_rolls+0_fired1_dormantBt1ArmourHpNotApplied_v23AndLaneDelta0",
        });
    }

    static IEnumerator RunS514F2Skorcha(BattleDriver drv)
    {
        return S514F2Run(drv, new S514F2Cfg
        {
            Fx = "ATOM_S514_F2_SKORCHA", CardId = "GOF44", Scenario = "SKORCHA_ASSAULT_TA10_POOL9_GT_MAX3_CROP3_RANGE_2_4_FM1",
            ExpectedCost = 4, DmgMin = 2, DmgMax = 4, MaxTargets = 3, Range = true,
            MinionSlots = new[] { 0, 1, 2, 3, 5, 6, 7, 8 },
            MinionIds = new[] { "BL33", "BL26", "ASH68", "ASH27", "TAU23", "BL19", "AM33", "TL38" },
            MinionArmors = new[] { 1, 1, 1, 1, 1, 1, 1, 1 },
            Dormant = "abilityBuffs[buffType1,meleeAttackChange+2,untilEndOfTurn1]只入闸不施加(allUnitsCoreSame)",
            Note = "S514_F2_SKORCHA_realHand_realSimulatePlay_idx-1_cost4_ta10enemyAllCrop_max3_pool9gt3_keepsExactly3_vo90type5[2,4]_fm1_armouredMinionsLose1to3_rolledInferred2to4_cursor+6_crop3+rolls3_fired3_dormantBt1Melee2EotNotApplied_v23AndLaneDelta0",
        });
    }

    static IEnumerator RunS514F2SkorchaSmall(BattleDriver drv)
    {
        return S514F2Run(drv, new S514F2Cfg
        {
            Fx = "ATOM_S514_F2_SKORCHA_SMALL", CardId = "GOF44", Scenario = "SKORCHA_ASSAULT_TA10_POOL3_EQ_MAX3_NO_CROP_RANGE_2_4_FM1",
            ExpectedCost = 4, DmgMin = 2, DmgMax = 4, MaxTargets = 3, Range = true,
            MinionSlots = new[] { 3, 5 },
            MinionIds = new[] { "BL33", "BL26" },
            MinionArmors = new[] { 1, 1 },
            Dormant = "abilityBuffs[buffType1,meleeAttackChange+2,untilEndOfTurn1]只入闸不施加(allUnitsCoreSame)",
            Note = "S514_F2_SKORCHA_SMALL_realHand_realSimulatePlay_idx-1_cost4_ta10enemyAllCrop_max3_pool3le3_NOcropAll3EnemiesHit_vo90type5[2,4]_fm1_cursor+3_rolls3_fired3_dormantBt1Melee2EotNotApplied_v23AndLaneDelta0",
        });
    }

    // ── 共用真手牌路径（四景唯一入口；只读观测 + 既有夹具注入）────────────────────────────────────────────────────────────

    static IEnumerator S514F2Run(BattleDriver drv, S514F2Cfg cfg)
    {
        string fx = cfg.Fx, cardId = cfg.CardId;
        yield return EnsureMyTurn(drv);
        var ctx = drv.Ctx; int me = drv.MyIndex; int foe = 1 - me;
        if (ctx == null || ctx.IsOver) { E(fx + ": battle over/null ctx before setup"); yield break; }

        var def = FindCard(cardId);
        var allyDef = FindCard("SW5");
        var minionDefs = new CardDef[cfg.MinionIds.Length];
        bool defsOk = def != null && allyDef != null;
        for (int i = 0; i < cfg.MinionIds.Length; i++) { minionDefs[i] = FindCard(cfg.MinionIds[i]); if (minionDefs[i] == null) defsOk = false; }
        if (!defsOk) { E(fx + ": CardDatabase 缺真卡 " + cardId + "/SW5 或见证随从 ⇒ Player 不可自然出牌，如实中止（不造假）"); yield break; }

        RaiseEnergy(ctx, me);                                                                  // 夹具给足费用：20/20
        int cleared = V11ClearMinions(ctx);                                                     // 清双方非督军格（只作确定盘面）
        string removedIds; int removedHand = V18ClearOwnHand(ctx, me, out removedIds);          // 清本机引擎手牌
        var ps = ctx.Players[me]; var os = ctx.Players[foe];
        var wMy = ps.Warlord; var wFoe = os.Warlord;
        if (wMy == null || wFoe == null) { E(fx + "_NOT_HIT_SETUP: 缺督军"); yield break; }

        int sAlly = BoardSlots.SlotOf(BoardSlots.Left, 0);                                      // 3：己方旁观 SW5（贴己方督军左翼）
        var ally = V11InjectEnemyUnit(ctx, me, sAlly, allyDef);
        bool injectOk = ally != null;
        var enemies = new List<S514F2Enemy>();
        enemies.Add(S514F2EnemyBefore("warlord", BoardSpec.WarlordSlot, wFoe));                 // 敌方督军：天然在场，只读登记
        for (int i = 0; i < cfg.MinionIds.Length; i++)
        {
            var u = V11InjectEnemyUnit(ctx, foe, cfg.MinionSlots[i], minionDefs[i], cfg.MinionArmors[i]);
            if (u == null) injectOk = false;
            enemies.Add(S514F2EnemyBefore("minion", cfg.MinionSlots[i], u));
        }
        if (!injectOk)
        {
            E(fx + "_NOT_HIT_SETUP: 见证注入失败 allySlot=" + sAlly + "（或某敌方槽位已占用/非法）⇒ 如实中止");
            yield break;
        }
        int ownUnitsBefore = V15UnitCount(ctx, me), foeUnitsBefore = V15UnitCount(ctx, foe);
        int poolSize = enemies.Count;                                                           // ta10 池 = 敌方督军 + 全部注入随从（皆存活在场）
        bool cropApplied = poolSize > cfg.MaxTargets;
        int expKept = cropApplied ? cfg.MaxTargets : poolSize;
        int expCropDraws = cropApplied ? cfg.MaxTargets : 0;                                    // method0/4 随机无放回：池>max 时循环 max 次，每次一格
        int expRolls = cfg.Range ? expKept : 0;                                                 // 固定不掷；区间每个存活命中目标一格
        int expCursor = expCropDraws + expRolls;
        int expKeptHits = expKept;

        string wMy0 = V23Snap(wMy), ally0 = V23Snap(ally), wMyCore0 = S514F2CoreSnap(wMy), allyCore0 = S514F2CoreSnap(ally);
        bool prepOk = cleared >= 0 && wMy.IsAlive && wFoe.IsAlive && ally != null && ally.IsAlive && !ally.IsRemnant && ally.OwnerSeat == me && ReferenceEquals(ps.Board[sAlly], ally)
            && ownUnitsBefore == 2 && foeUnitsBefore == poolSize
            && def.Targeted == 0 && def.CardType == 20 && !def.IsUnit && string.Equals(def.Type, "tactic", StringComparison.OrdinalIgnoreCase) && def.Cost == cfg.ExpectedCost && string.Equals(def.Id, cardId, StringComparison.Ordinal);
        var injDetail = new StringBuilder();
        for (int i = 0; i < cfg.MinionIds.Length; i++)
        {
            var e = enemies[i + 1];
            bool ok = e.U != null && e.Alive0 && !e.Rem0 && e.U.OwnerSeat == foe && ReferenceEquals(os.Board[cfg.MinionSlots[i]], e.U) && e.CardId == cfg.MinionIds[i];
            if (!ok) prepOk = false;
            injDetail.Append("[").Append(i).Append(" slot=").Append(cfg.MinionSlots[i]).Append(" card=").Append(e.CardId).Append(" hp=").Append(e.Hp0).Append("/").Append(e.Mhp0).Append(" armour=").Append(e.Arm0).Append(" armourInject=").Append(cfg.MinionArmors[i]).Append(" ok=").Append(ok).Append("] ");
        }

        var inst = AddToHand(ctx, me, def); int engineHandIdx = HandIndexOf(ctx, me, inst);
        int e0 = ps.Energy, h0 = ps.Hand.Count, d0 = ps.Discard.Count;
        int rngIdx0 = ctx.RandomNumbersIndex, evPlay = ctx.Events.Count;
        S514F2Counters c0 = S514F2CountersNow();

        string rowWhy; string rowDiag = RuleCore.TacticDamageBulkRowDecodeForTest(def, 0, 0, out rowWhy);
        L(fx + " def: id=" + def.Id + " name=" + def.Name + " cost=" + def.Cost + " type=" + (def.Type ?? "?") + " isUnit=" + def.IsUnit + " cardType=" + def.CardType + " spellType=" + def.SpellType + " subtype=" + (def.Subtype ?? "null") + " targeted=" + def.Targeted + " keywordId=" + def.KeywordId + " desc=" + (def.Desc ?? ""));
        L(fx + " planReadOnly: bulkFrameDiag=" + RuleCore.TacticDamageBulkFrameDiagForTest(def) + " rowDecode=" + rowDiag + " why=" + (rowWhy ?? "null"));
        L(fx + " setup: clearedMinions=" + cleared + " clearedOwnHand=" + removedHand + "(" + removedIds + ") allySlot=" + sAlly + " ownUnitsBefore=" + ownUnitsBefore + " foeUnitsBefore=" + foeUnitsBefore + " poolSize=" + poolSize + " maxTargets=" + cfg.MaxTargets + " cropApplied=" + cropApplied + " expCropDraws=" + expCropDraws + " expKept=" + expKept + " expRolls=" + expRolls + " expCursor=" + expCursor + " prepOk=" + prepOk + " energyBeforePlay=" + e0 + " handIndex=" + engineHandIdx + " handCount=" + h0 + " turn=" + ctx.Turn + " active=" + ctx.Active);
        L(fx + " injectedMinions: " + injDetail.ToString().Trim());
        L(fx + " baselineSnaps: myWarlord[" + wMy0 + "] ally[" + ally0 + "] foeWarlord[" + enemies[0].Full0 + "]");
        L(fx + " baselineTargets: " + S514F2TargetsBefore(enemies));
        if (engineHandIdx < 0) { E(fx + "_NOT_HIT_NO_ENGINE_HAND_INDEX: AddToHand(" + cardId + ") 后 Hand.IndexOf(inst)<0"); yield break; }

        L(fx + " play: card=" + cardId + " handIdx=" + engineHandIdx + " energy=" + e0 + " targetSlot=-1 targeted=" + def.Targeted + " instCard=" + (inst != null && inst.Card != null ? inst.Card.Id : "null"));
        int playCode = drv.SimulatePlay(engineHandIdx, -1);                                       // 真 LocalAct → RuleCore.PlayCard → PlayTacticCore → 原子帧
        RuleCore.PumpActionQueues(ctx);
        yield return new WaitForSeconds(1.5f);
        RuleCore.PumpActionQueues(ctx);

        S514F2Counters c1 = S514F2CountersNow();
        int eAfter = ps.Energy, hAfter = ps.Hand.Count, dAfter = ps.Discard.Count, rngIdx1 = ctx.RandomNumbersIndex;
        int ownUnitsAfter = V15UnitCount(ctx, me), foeUnitsAfter = V15UnitCount(ctx, foe);
        bool inHand = Gof72UiInHand(ctx, me, inst), inDiscard = Gof72UiInDiscard(ctx, me, inst);
        bool noTacticOnBoard = FindOnBoard(ctx, me, cardId) == null;

        // ── 逐目标只读读数 ──
        int hitCount = 0, hitMinionCount = 0, hitWarlord = 0, nonHitEnemyCount = 0;
        bool allEnemiesSurvive = true, allHitLossOk = true, allHitRawInRange = true, nonTargetsUntouchedOk = true, dormantEnemiesOk = true;
        foreach (var e in enemies)
        {
            S514F2EnemyAfter(e, cfg.DmgMin, cfg.DmgMax);
            if (!(e.Alive1 && e.Hp1 > 0)) allEnemiesSurvive = false;
            if (e.Hit)
            {
                hitCount++;
                if (e.Role == "warlord") hitWarlord++; else hitMinionCount++;
                if (!e.LossOk) allHitLossOk = false;
                if (e.RolledInferred != -1 && (e.RolledInferred < cfg.DmgMin || e.RolledInferred > cfg.DmgMax)) allHitRawInRange = false;
            }
            else
            {
                nonHitEnemyCount++;
                if (!string.Equals(e.Full1, e.Full0, StringComparison.Ordinal) || e.Hp1 != e.Hp0) nonTargetsUntouchedOk = false;
            }
            if (!string.Equals(e.Core1, e.Core0, StringComparison.Ordinal)) dormantEnemiesOk = false;
        }
        string wMy1 = V23Snap(wMy), ally1 = V23Snap(ally);
        bool wMySame = string.Equals(wMy1, wMy0, StringComparison.Ordinal), allySame = string.Equals(ally1, ally0, StringComparison.Ordinal);
        bool friendlyUntouchedOk = wMySame && allySame;
        bool dormantFriendlyOk = string.Equals(S514F2CoreSnap(wMy), wMyCore0, StringComparison.Ordinal) && string.Equals(S514F2CoreSnap(ally), allyCore0, StringComparison.Ordinal);
        bool dormantOk = dormantFriendlyOk && dormantEnemiesOk;

        // ── 出牌/费用/手牌/盘面 ──
        bool playOk = playCode == RuleCodes.OK;
        int costPaid = e0 - eAfter;
        bool energyOk = costPaid == def.Cost && eAfter == e0 - def.Cost && eAfter >= 0 && e0 == 20;
        bool handOk = h0 == 1 && hAfter == 0 && !inHand;
        bool discardOk = dAfter == d0 + 1 && inDiscard;
        bool ownUnitsOk = ownUnitsAfter == ownUnitsBefore && noTacticOnBoard;
        bool foeCountOk = foeUnitsAfter == foeUnitsBefore;

        // ── 伤害判定（结果自适应，不假定随机落点）──
        bool targetHitOk = hitCount == expKept && hitCount > 0 && allEnemiesSurvive && foeCountOk && hitCount == hitMinionCount + hitWarlord;
        bool dmgRangeOk = hitCount > 0 && allHitLossOk && allHitRawInRange;
        bool nonTargetsOk = nonTargetsUntouchedOk && friendlyUntouchedOk;
        bool allHitTargetsMinions = hitCount > 0 && hitMinionCount == hitCount && hitWarlord == 0;
        // 护甲减伤实证（只作记录，不作闸；闸是逐目标 LossOk）：仅在「实扣严格小于可能的原始点数」时记 1。
        //   · 固定 3 / Skorcha[2,4]：Armor=1 且 raw 可唯一反推时 loss=raw−1<raw ⇒ 实证减伤；
        //   · Infernal[1,2] Armor=1：raw 可能为 1（本来也只扣 1）⇒ 无法反推，rawInferred=−1 时不宣称减伤实证。
        bool anyArmourMitigatedHit = false;
        foreach (var e in enemies)
        {
            if (!(e.Hit && e.LossOk && e.Arm0 > 0 && !e.Rem0)) continue;
            if (e.RolledInferred >= 0) { if (e.Loss < e.RolledInferred) anyArmourMitigatedHit = true; }
            else if (!cfg.Range) { if (e.Loss < cfg.DmgMax) anyArmourMitigatedHit = true; }
        }

        // ── 计数（产品 ForTest 实读）──
        S514F2Bulk b0 = c0.Bulk, b1 = c1.Bulk;
        int dRuns = b1.Runs - b0.Runs, dSteps = b1.Steps - b0.Steps, dHits = b1.Hits - b0.Hits, dDeclined = b1.Declined - b0.Declined, dDrift = b1.Drift - b0.Drift, dRolls = b1.Rolls - b0.Rolls;
        bool bulkDeltaOk = dRuns == 1 && dSteps == 1 && dHits == expKeptHits && dDeclined == 0 && dDrift == 0;
        bool rollsOk = dRolls == expRolls;
        int rngDelta = rngIdx1 - rngIdx0;
        bool rngOk = rngDelta == expCursor;
        bool v23DeltaOk = V23AtomDeltaOk(c0.Lane.V23, c1.Lane.V23, 0, 0, 0, 0, 0, 0, 0, 0);
        bool laneOthersZero = S514F2LaneOthersZero(c0.Lane, c1.Lane);
        bool laneDeltaOk = laneOthersZero && v23DeltaOk;

        // ── 日志（只读；原文进 RESULT）──
        string atomCast = AtomEngineEvents(ctx, evPlay);
        int bulkLogs = V13Occurrences(atomCast, "原子引擎[TacticDamageBulk]");
        int allAtomLogs = V13Occurrences(atomCast, "原子引擎[");
        int rowComposerLogs = V13Occurrences(atomCast, "原子引擎[RowComposer]");
        int hurtLogs = V13Occurrences(atomCast, "唯一原语 Hurt");
        bool atomTextOk = bulkLogs == expKept + 2 && allAtomLogs == bulkLogs && rowComposerLogs == 0 && hurtLogs == expKept + 1
            && atomCast.IndexOf("原子引擎[TacticDamageBulk]·" + cardId + "·step0", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("ta10_enemy_all_random_crop", StringComparison.Ordinal) >= 0
            && atomCast.IndexOf("fired=" + expKept + "）", StringComparison.Ordinal) >= 0;
        bool noLegacyLog = !V18HasEventText(ctx, evPlay, "战术卡：「");

        bool afterPlayOk = prepOk && playOk && energyOk && handOk && discardOk && ownUnitsOk && targetHitOk && dmgRangeOk && nonTargetsOk && dormantOk && rngOk && rollsOk && bulkDeltaOk && v23DeltaOk && laneDeltaOk && atomTextOk && noLegacyLog;

        string targetsDetail = S514F2TargetsAfter(enemies);
        L(fx + "_AFTER_PLAY_STATE myWarlord[" + wMy1 + "] ally[" + ally1 + "] ownWarlordSame=" + wMySame + " allySame=" + allySame + " targets(" + targetsDetail + ")");
        L(fx + "_RESULT fixture=" + fx + " scenario=" + cfg.Scenario + " card=" + cardId + " cardName=" + (def.Name ?? "?") + " cost=" + def.Cost + " targeted=" + def.Targeted + " cardType=" + def.CardType + " spellType=" + def.SpellType + " directSimulatePlay=1 simSlot=-1"
            + " countersBefore[" + S514F2CountersText(c0) + "]"
            + " playCode=" + playCode + " energyBefore=" + e0 + " energyAfter=" + eAfter + " costPaid=" + costPaid + " handCountBefore=" + h0 + " handCountAfter=" + hAfter + " discardBefore=" + d0 + " discardAfter=" + dAfter + " inHand=" + inHand + " inDiscard=" + inDiscard + " tacticOnBoard=" + !noTacticOnBoard + " ownUnitsBefore=" + ownUnitsBefore + " ownUnitsAfter=" + ownUnitsAfter + " foeUnitsBefore=" + foeUnitsBefore + " foeUnitsAfter=" + foeUnitsAfter
            + " poolMinionCount=" + cfg.MinionIds.Length + " poolSize=" + poolSize + " maxTargets=" + cfg.MaxTargets + " dmgMin=" + cfg.DmgMin + " dmgMax=" + cfg.DmgMax + " rangedRoll=" + cfg.Range + " cropApplied=" + cropApplied + " expectedCropDraws=" + expCropDraws + " expectedKept=" + expKept + " expectedRolls=" + expRolls + " expectedHits=" + expKeptHits + " expectedRngDelta=" + expCursor
            + " targets(" + targetsDetail + ")"
            + " hitCount=" + hitCount + " hitMinionCount=" + hitMinionCount + " hitWarlord=" + hitWarlord + " nonHitEnemyCount=" + nonHitEnemyCount + " allEnemiesSurvive=" + allEnemiesSurvive + " foeCountOk=" + foeCountOk + " allHitTargetsMinions=" + allHitTargetsMinions + " armourMitigatedHitObserved=" + anyArmourMitigatedHit
            + " bulkRunsDelta=" + dRuns + " bulkStepsDelta=" + dSteps + " bulkHitsDelta=" + dHits + " bulkDeclinedDelta=" + dDeclined + " bulkDriftDelta=" + dDrift + " bulkRollsDelta=" + dRolls + " expectedBulkDelta=runs1,steps1,hits" + expKeptHits + ",declined0,drift0,rolls" + expRolls + " firedObservedViaHitsDelta=" + dHits
            + " rngBeforeIdx=" + rngIdx0 + " rngAfterIdx=" + rngIdx1 + " rngDelta=" + rngDelta + " rngExpectedDelta=" + expCursor
            + " bulkLogs=" + bulkLogs + " allAtomLogs=" + allAtomLogs + " rowComposerLogs=" + rowComposerLogs + " hurtLogs=" + hurtLogs
            + " allyCard=SW5 allySlot=" + sAlly + " ownWarlordSame=" + wMySame + " allySame=" + allySame + " dormantExpect=" + cfg.Dormant
            + " prepOk=" + prepOk + " playOk=" + playOk + " energyOk=" + energyOk + " handOk=" + handOk + " discardOk=" + discardOk + " ownUnitsOk=" + ownUnitsOk + " targetHitOk=" + targetHitOk + " dmgRangeOk=" + dmgRangeOk + " nonTargetsUntouchedOk=" + nonTargetsOk + " friendlyUntouchedOk=" + friendlyUntouchedOk + " dormantOk=" + dormantOk + " rngOk=" + rngOk + " rollsOk=" + rollsOk + " bulkDeltaOk=" + bulkDeltaOk + " v23DeltaOk=" + v23DeltaOk + " laneDeltaOk=" + laneDeltaOk + " atomTextOk=" + atomTextOk + " noLegacyLog=" + noLegacyLog + " afterPlayOk=" + afterPlayOk
            + " countersAfterPlay[" + S514F2CountersText(c1) + "] deltaAfterPlay[" + V23AtomDelta(c0.Lane.V23, c1.Lane.V23) + "] bulkDeltaAfterPlay[" + S514F2BulkDeltaText(c0.Bulk, c1.Bulk) + "] laneDeltaAfterPlay[" + S513LaneDeltaText(c0.Lane, c1.Lane) + "]"
            + " allySnapBefore[" + ally0 + "] allySnapAfter[" + ally1 + "] ownWarlordSnapBefore[" + wMy0 + "] ownWarlordSnapAfter[" + wMy1 + "]"
            + " atomEventsAfterPlay=[" + atomCast + "]"
            + " NOTE=" + cfg.Note);
        L(fx + " atomCountersTextAfter=" + S514F2CountersText(S514F2CountersNow()));
        L(fx + " boardAfter:" + AtomBoardSnap(ctx));
        L(fx + " events:" + EventsSince(ctx, evPlay));
    }

    static string S514F2TargetsBefore(List<S514F2Enemy> enemies)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            sb.Append(e.Role).Append("@").Append(e.Slot).Append(":").Append(e.CardId).Append("(hp=").Append(e.Hp0).Append("/").Append(e.Mhp0).Append(" arm=").Append(e.Arm0).Append(" shield=").Append(e.Shield0 ? "1" : "0").Append(" invuln=").Append(e.Invuln0 ? "1" : "0").Append(" dodge=").Append(e.Dodge0 ? "1" : "0").Append(" vuln=").Append(e.Vuln0 ? "1" : "0").Append(") ");
        }
        return sb.ToString().Trim();
    }

    static string S514F2TargetsAfter(List<S514F2Enemy> enemies)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            sb.Append(e.Role).Append("@").Append(e.Slot).Append(":").Append(e.CardId)
              .Append("(hp=").Append(e.Hp0).Append("/").Append(e.Mhp0).Append("->").Append(e.Hp1).Append("/").Append(e.Mhp1)
              .Append(" loss=").Append(e.Loss).Append(" arm=").Append(e.Arm0).Append("->").Append(e.Arm1)
              .Append(" shield=").Append(e.Shield0 ? "1" : "0").Append("->").Append(e.Shield1 ? "1" : "0")
              .Append(" invuln=").Append(e.Invuln0 ? "1" : "0").Append("->").Append(e.Invuln1 ? "1" : "0")
              .Append(" hit=").Append(e.Hit ? "1" : "0").Append(" lossOk=").Append(e.LossOk ? "1" : "0").Append(" rawInferred=").Append(e.RolledInferred)
              .Append(" alive=").Append(e.Alive1 ? "1" : "0").Append(" tmp=").Append(e.Tmp0).Append("->").Append(e.Tmp1).Append(" tr=").Append(e.Tr0).Append("->").Append(e.Tr1)
              .Append(" coreSame=").Append(string.Equals(e.Core1, e.Core0, StringComparison.Ordinal) ? "1" : "0").Append(" fullSame=").Append(string.Equals(e.Full1, e.Full0, StringComparison.Ordinal) ? "1" : "0").Append(") ");
        }
        return sb.ToString().Trim();
    }
}
