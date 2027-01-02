// Program.cs — ownerprobe 宿主入口（会话484）
//   反射调用 `Editor/B*_Assert.cs` 里 public static void Run()；收集 UnityEngine.Debug 输出；解析汇总行；判红绿并给退出码。
//   退出码：0 = 全绿（且命中已验证基线）· 1 = 断言 FAIL/GAP 或与基线不符 · 2 = 编译失败/宿主异常/无汇总行 · 64 = 用法错。
//   ⚠️ 不是正式验收：Unity Editor/Player 仍是权威；本工具用于子代理交回前抓红（首跑红、夹具错、形状闸误杀）。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace OwnerProbeHost
{
    public static class Program
    {
        // 已验证基线：与 Unity Editor 实跑日志逐项一致（会话482/483 的 _tmp_view/s483_runs/*.log）。
        // 对齐后才登记；不一致/没登记的断言只按「fail=0 且 gap=0」判绿（仍会在输出里标 baseline=none）。
        sealed class Baseline { public int Pass, Fail, Gap; public string Src; }
        static readonly Dictionary<string, Baseline> Baselines = new Dictionary<string, Baseline>(StringComparer.Ordinal)
        {
            { "B485_Gof79_Assert", new Baseline { Pass = 209, Fail = 0, Gap = 0, Src = "Unity s485 main (2026-12-30): [B485GOF79] PASS=209 FAIL=0 GAP=0 TOTAL=209" } },
            { "B485_Unstable81_Assert", new Baseline { Pass = 271, Fail = 0, Gap = 0, Src = "Unity s485 main (2026-12-30): [B485UNSTABLE81] PASS=271 FAIL=0 GAP=0 TOTAL=271" } },
            { "B486_Pray655_Assert", new Baseline { Pass = 300, Fail = 0, Gap = 0, Src = "Unity s486 main (2026-12-31): [B486PRAY655] PASS=300 FAIL=0 GAP=0 TOTAL=300" } },
            { "B492_AtomEngine_Assert", new Baseline { Pass = 125, Fail = 0, Gap = 0, Src = "Unity s492 main (2026-12-31): [B492ATOM] PASS=125 FAIL=0 GAP=0 TOTAL=125" } },
            { "B493_AtomCompose_Assert", new Baseline { Pass = 43, Fail = 0, Gap = 0, Src = "Unity s493 main (2026-12-31): [B493ATOMCOMPOSE] PASS=43 FAIL=0 GAP=0 TOTAL=43" } },
            { "B494_AtomAddStats_Assert", new Baseline { Pass = 87, Fail = 0, Gap = 0, Src = "Unity s494 main (2026-12-31): [B494ATOMSTATS] PASS=87 FAIL=0 GAP=0 TOTAL=87" } },
            { "B495_AtomBuffOthers_Assert", new Baseline { Pass = 191, Fail = 0, Gap = 0, Src = "Unity s495 main (2026-12-31): [B495ATOMBUFF] PASS=191 FAIL=0 GAP=0 TOTAL=191" } },
            { "B496_AtomEc7Bl73_Assert", new Baseline { Pass = 253, Fail = 0, Gap = 0, Src = "Unity s495 main (2026-12-31): [B496ATOMX] PASS=253 FAIL=0 GAP=0 TOTAL=253" } },
            { "B497_AtomBuffOnly_Assert", new Baseline { Pass = 464, Fail = 0, Gap = 0, Src = "Unity s495 main (2026-12-31): [B497ATOMBO] PASS=464 FAIL=0 GAP=0 TOTAL=464" } },
            { "B498_AtomBuffOnlyTimed_Assert", new Baseline { Pass = 731, Fail = 0, Gap = 0, Src = "Unity s495 main (2026-12-31): [B498ATOMT] PASS=731 FAIL=0 GAP=0 TOTAL=731" } },
            { "B499_AtomUnitAddTrait_Assert", new Baseline { Pass = 625, Fail = 0, Gap = 0, Src = "Unity s496 main (2026-12-31): [B499ATOMUT] PASS=625 FAIL=0 GAP=0 TOTAL=625" } },
            { "B500_AtomTruthPick_Assert", new Baseline { Pass = 62, Fail = 0, Gap = 0, Src = "Unity s496 main (2026-12-31): [B500ATOMTP] PASS=62 FAIL=0 GAP=0 TOTAL=62" } },
            { "B501_ConcussiveAlias_Assert", new Baseline { Pass = 119, Fail = 0, Gap = 0, Src = "Unity s496 main (2026-12-31): [B501CONCUSS] PASS=119 FAIL=0 GAP=0 TOTAL=119" } },
            { "B502_AtomTacticDamageRows_Assert", new Baseline { Pass = 1233, Fail = 0, Gap = 0, Src = "Unity s496 main (2026-12-31): [B502ATOMDMG] PASS=1233 FAIL=0 GAP=0 TOTAL=1233" } },
            { "B503_AtomPositiveStats_Assert", new Baseline { Pass = 2231, Fail = 0, Gap = 0, Src = "Unity s497 main (2026-12-31): [B503ATOMPS] PASS=2231 FAIL=0 GAP=0 TOTAL=2231" } },
            { "B504_TargetContracts_Assert", new Baseline { Pass = 253, Fail = 0, Gap = 0, Src = "Unity s498 main (2026-12-31): [B504CONTRACT] PASS=253 FAIL=0 GAP=0 TOTAL=253" } },
            { "B505_AtomFixedDamage_Assert", new Baseline { Pass = 3156, Fail = 0, Gap = 0, Src = "Unity s498 main (2026-12-31): [B505ATOMFD] PASS=3156 FAIL=0 GAP=0 TOTAL=3156" } },
            { "B506_AtomKeywordUnitPositiveStats_Assert", new Baseline { Pass = 1699, Fail = 0, Gap = 0, Src = "Unity s498 main (2026-12-31): [B506ATOMKWPS] PASS=1699 FAIL=0 GAP=0 TOTAL=1699" } },
            { "B507_TargetResolver_Assert", new Baseline { Pass = 125, Fail = 0, Gap = 0, Src = "Unity s498 main (2026-12-31): [B507RESOLVER] PASS=125 FAIL=0 GAP=0 TOTAL=125" } },
            { "B508_AtomSingleAddTrait_Assert", new Baseline { Pass = 2505, Fail = 0, Gap = 0, Src = "Unity s499 main (2026-12-31): [B508ATOMSAT] PASS=2505 FAIL=0 GAP=0 TOTAL=2505" } },
            { "B509_AtomEcUnits_Assert", new Baseline { Pass = 153, Fail = 0, Gap = 0, Src = "Unity s499 main (2026-12-31): [B509ATOMEC] PASS=153 FAIL=0 GAP=0 TOTAL=153" } },
            { "B510_AtomHealFixed_Assert", new Baseline { Pass = 215, Fail = 0, Gap = 0, Src = "Unity s500 main (2027-01-01): [B510ATOMHEAL] PASS=215 FAIL=0 GAP=0 TOTAL=215" } },
            { "B511_AtomEc21_Assert", new Baseline { Pass = 270, Fail = 0, Gap = 0, Src = "Unity s500 main (2027-01-01): [B511ATOMEC21] PASS=270 FAIL=0 GAP=0 TOTAL=270" } },
            { "B512_AtomSummonFixed_Assert", new Baseline { Pass = 324, Fail = 0, Gap = 0, Src = "Unity s500 main (2027-01-01): [B512ATOMSUMMON] PASS=324 FAIL=0 GAP=0 TOTAL=324" } },
            { "B513_AtomCostReduce_Assert", new Baseline { Pass = 520, Fail = 0, Gap = 0, Src = "Unity s501 main (2027-01-01): [B513ATOMCOST] PASS=520 FAIL=0 GAP=0 TOTAL=520" } },
            { "B514_AtomControl_Assert", new Baseline { Pass = 466, Fail = 0, Gap = 0, Src = "Unity s501 main (2027-01-01): [B514ATOMCTL] PASS=466 FAIL=0 GAP=0 TOTAL=466" } },
            { "B515_AtomV4Resolver_Assert", new Baseline { Pass = 183, Fail = 0, Gap = 0, Src = "Unity s501 main (2027-01-01): [B515ATOMV4R] PASS=183 FAIL=0 GAP=0 TOTAL=183" } },
            { "B516_AtomCodex145_Assert", new Baseline { Pass = 390, Fail = 0, Gap = 0, Src = "Unity s502 main (2027-01-01): [B516ATOMCODEX] PASS=390 FAIL=0 GAP=0 TOTAL=390" } },
            { "B517_AtomHealBuffTactics_Assert", new Baseline { Pass = 1678, Fail = 0, Gap = 0, Src = "Unity s503 main (2027-01-01): [B517ATOMHBT] PASS=1678 FAIL=0 GAP=0 TOTAL=1678" } },

            { "B518_AtomV6V7Resolver_Assert", new Baseline { Pass = 410, Fail = 0, Gap = 0, Src = "Unity s502 main (2027-01-01): [B518ATOMV67R] PASS=410 FAIL=0 GAP=0 TOTAL=410" } },
            { "B519_AtomEc19_Assert", new Baseline { Pass = 500, Fail = 0, Gap = 0, Src = "Unity s503 main (2027-01-01): [B519ATOMEC19] PASS=500 FAIL=0 GAP=0 TOTAL=500" } },
            { "B520_AtomRowComposer_Assert", new Baseline { Pass = 1746, Fail = 0, Gap = 0, Src = "Unity s504 main (2027-01-01): [B520ATOMROWC] PASS=1746 FAIL=0 GAP=0 TOTAL=1746" } },
            { "B521_AtomRowComposerLineA_Assert", new Baseline { Pass = 142, Fail = 0, Gap = 0, Src = "Unity s505 main (2027-01-01): [B521AROWA] PASS=142 FAIL=0 GAP=0 TOTAL=142" } },
            { "B522_AtomRowComposerLineB_Assert", new Baseline { Pass = 168, Fail = 0, Gap = 0, Src = "Unity s505 main (2027-01-01): [B522AROWB] PASS=168 FAIL=0 GAP=0 TOTAL=168" } },
            { "B523_AtomRowComposerLineBConditions_Assert", new Baseline { Pass = 226, Fail = 0, Gap = 0, Src = "Unity s506 main (2027-01-01): [B523AROWBC] PASS=226 FAIL=0 GAP=0 TOTAL=226" } },
            { "B524_AtomRowComposerLineC_PaidFrames_Assert", new Baseline { Pass = 335, Fail = 0, Gap = 0, Src = "Unity s506 main (2027-01-01): [B524AROWC] PASS=335 FAIL=0 GAP=0 TOTAL=335" } },
            { "B525_AtomRowComposerLineA2_Assert", new Baseline { Pass = 226, Fail = 0, Gap = 0, Src = "Unity s506 main (2027-01-01): [B525AROWA2] PASS=226 FAIL=0 GAP=0 TOTAL=226" } },
            { "B526_AtomRowComposerDormantPolicy_Assert", new Baseline { Pass = 157, Fail = 0, Gap = 0, Src = "Unity s507 main (2027-01-01): [B526AROWDP] PASS=157 FAIL=0 GAP=0 TOTAL=157" } },
            { "B527_AtomRowComposerLineC_PaidDamage_Assert", new Baseline { Pass = 332, Fail = 0, Gap = 0, Src = "Unity s507 main (2027-01-01): [B527AROWCD] PASS=332 FAIL=0 GAP=0 TOTAL=332" } },
            { "B528_ChoiceD2aMultiTemplate_Assert", new Baseline { Pass = 398, Fail = 0, Gap = 0, Src = "Unity s507 main (2027-01-01): [B528CHD2A] PASS=398 FAIL=0 GAP=0 TOTAL=398" } },
            { "B529_AtomAddStatsScaling_Assert", new Baseline { Pass = 59, Fail = 0, Gap = 0, Src = "Unity s508 main (2027-01-01): [B529ATOMSCALE] PASS=59 FAIL=0 GAP=0 TOTAL=59" } },
            { "B530_AtomTargetSurfaceTa90Ta110_Assert", new Baseline { Pass = 223, Fail = 0, Gap = 0, Src = "Unity s508 main (2027-01-01): [B530ATSURF] PASS=223 FAIL=0 GAP=0 TOTAL=223" } },
            { "B531_AtomDestroy_Assert", new Baseline { Pass = 135, Fail = 0, Gap = 0, Src = "Unity s509 main (2027-01-01): [B531ATOMDESTROY] PASS=135 FAIL=0 GAP=0 TOTAL=135" } },
            { "B532_AtomBuffMana_Assert", new Baseline { Pass = 218, Fail = 0, Gap = 0, Src = "Unity s509 main (2027-01-01): [B532ATOMBUFFMANA] PASS=218 FAIL=0 GAP=0 TOTAL=218" } },
            { "B533_AtomLineATargetSurface_Assert", new Baseline { Pass = 261, Fail = 0, Gap = 0, Src = "Unity s509 main (2027-01-01): [B533ALINATGT] PASS=261 FAIL=0 GAP=0 TOTAL=261" } },
            { "B534_StructuredChoiceDynamicPool_Assert", new Baseline { Pass = 409, Fail = 0, Gap = 0, Src = "Unity s509 main (2027-01-01): [B534DYPOOL] PASS=409 FAIL=0 GAP=0 TOTAL=409" } },
            { "B535_PaidTacticFrame_Assert", new Baseline { Pass = 227, Fail = 0, Gap = 0, Src = "Unity s510 main (2027-01-01): [B535PTAC] PASS=227 FAIL=0 GAP=0 TOTAL=227" } },
            { "B536_TargetResolverParity_Assert", new Baseline { Pass = 102, Fail = 0, Gap = 0, Src = "Unity s510 main (2027-01-01): [B536PARITY] PASS=102 FAIL=0 GAP=0 TOTAL=102" } },
            { "B537_TargetFilterSurface_Assert", new Baseline { Pass = 859, Fail = 0, Gap = 0, Src = "Unity s510 main (2027-01-01): [B537TGTFILTER] PASS=859 FAIL=0 GAP=0 TOTAL=859" } },
            { "B538_AtomCreateFixed_Assert", new Baseline { Pass = 221, Fail = 0, Gap = 0, Src = "Unity s510 main (2027-01-01): [B538ATOMCREFIX] PASS=221 FAIL=0 GAP=0 TOTAL=221" } },
            // ── 会话511 · Wave3/Wave4 新增断言（Unity Editor 权威实跑值；B543 例外见下）──
            { "B539_AtomGateStackCriteria_Assert", new Baseline { Pass = 138, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B539GATESTK] PASS=138 FAIL=0 GAP=0 TOTAL=138" } },
            { "B540_AtomGateBoardCriteria_Assert", new Baseline { Pass = 218, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B540GATEBC] PASS=218 FAIL=0 GAP=0 TOTAL=218" } },
            { "B541_AtomTriggerFrames_Assert", new Baseline { Pass = 125, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B541ATOMTRIG] PASS=125 FAIL=0 GAP=0 TOTAL=125" } },
            { "B542_AtomBuffManaPrimitive_Assert", new Baseline { Pass = 74, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B542MANAPRIM] PASS=74 FAIL=0 GAP=0 TOTAL=74" } },
            { "B545_AtomRecall_Assert", new Baseline { Pass = 208, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B545ATOMRECALL] PASS=208 FAIL=0 GAP=0 TOTAL=208" } },
            { "B546_AtomReanimate_Assert", new Baseline { Pass = 131, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B546ATOMREANIM] PASS=131 FAIL=0 GAP=0 TOTAL=131" } },
            { "B547_AtomAutoPlay_Assert", new Baseline { Pass = 202, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B547ATOMAUTOPLAY] PASS=202 FAIL=0 GAP=0 TOTAL=202" } },
            { "B548_AtomEnchantBuff_Assert", new Baseline { Pass = 182, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B548ENCHBUF] PASS=182 FAIL=0 GAP=0 TOTAL=182 (after prod gate off; rerun pending)" } },
            { "B549_TargetSurfaceII_Assert", new Baseline { Pass = 293, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B549TGTSURF2] PASS=293 FAIL=0 GAP=0 TOTAL=293" } },
            { "B550_D2bParityFix_Assert", new Baseline { Pass = 70, Fail = 0, Gap = 0, Src = "Unity s511 main (2027-01-01): [B550D2BFIX] PASS=70 FAIL=0 GAP=0 TOTAL=70" } },
            // ── 会话512 新增断言（Unity Editor 权威实跑值）──
            { "B551_AtomCarrierScopeAdapter_Assert", new Baseline { Pass = 63, Fail = 0, Gap = 0, Src = "Unity s512 main (2027-01-01): [B551CARRIER] PASS=63 FAIL=0 GAP=0 TOTAL=63" } },
            { "B552_AtomReanimateUnit_Assert", new Baseline { Pass = 39, Fail = 0, Gap = 0, Src = "Unity s512 main (2027-01-01): [B552REANIMUNIT] PASS=39 FAIL=0 GAP=0 TOTAL=39" } },
            { "B553_AtomSummonVariant_Assert", new Baseline { Pass = 150, Fail = 0, Gap = 0, Src = "Unity s512 main (2027-01-01): [B553SUMMONVAR] PASS=150 FAIL=0 GAP=0 TOTAL=150" } },
            { "B554_ChoiceS0OfferedModel_Assert", new Baseline { Pass = 274, Fail = 0, Gap = 0, Src = "Unity s512 main (2027-01-01): [B554S0] PASS=274 FAIL=0 GAP=0 TOTAL=274" } },
            { "B557_AtomDrawExpanded_Assert", new Baseline { Pass = 198, Fail = 0, Gap = 0, Src = "Unity s512 main (2027-01-01): [B557DRAWX] PASS=198 FAIL=0 GAP=0 TOTAL=198" } },
            // ── 会话513 新增断言（Unity Editor 权威实跑值，待权威后如需以一致为准）──
            { "B558_AtomBuffOthersBulk_Assert", new Baseline { Pass = 126, Fail = 0, Gap = 0, Src = "Unity s513 main (2027-01-01): [B558BUFFO2] PASS=126 FAIL=0 GAP=0 TOTAL=126" } },
            { "B559_AtomDamageBulk_Assert", new Baseline { Pass = 113, Fail = 0, Gap = 0, Src = "Unity s513 main (2027-01-01): [B559DMGBULK] PASS=113 FAIL=0 GAP=0 TOTAL=113" } },
            { "B560_AtomUtilityBulk_Assert", new Baseline { Pass = 73, Fail = 0, Gap = 0, Src = "Unity s513 main (2027-01-01): [B560UTILITY] PASS=73 FAIL=0 GAP=0 TOTAL=73" } },
            { "B561_AtomCostChange_Assert", new Baseline { Pass = 87, Fail = 0, Gap = 0, Src = "Unity s514 main (2027-01-01): [B561COSTCHG] PASS=87 FAIL=0 GAP=0 TOTAL=87" } },
            { "B562_AtomDamageBulk2_Assert", new Baseline { Pass = 111, Fail = 0, Gap = 0, Src = "Unity s514 main (2027-01-01): [B562MIX] PASS=111 FAIL=0 GAP=0 TOTAL=111" } },
            { "B563_EnchantDownstream_Assert", new Baseline { Pass = 50, Fail = 0, Gap = 0, Src = "Unity s515 main (2027-01-02): [B563ENCHDS] PASS=50 FAIL=0 GAP=0 TOTAL=50" } },
            { "B565_HandBuffUsesFix_Assert", new Baseline { Pass = 59, Fail = 0, Gap = 0, Src = "Unity s515 main (2027-01-02): [B565HB] PASS=59 FAIL=0 GAP=0 TOTAL=59" } },
            { "B566_AtomBuffOthers3_Assert", new Baseline { Pass = 122, Fail = 0, Gap = 0, Src = "Unity s515 main (2027-01-02): [B566BUFFO3] PASS=122 FAIL=0 GAP=0 TOTAL=122" } },
            { "B567_AtomCostChange2_Assert", new Baseline { Pass = 73, Fail = 0, Gap = 0, Src = "Unity s516 main (2027-01-02): [B567CC2] PASS=73 FAIL=0 GAP=0 TOTAL=73" } },
            { "B568_AtomBuffOthers3B_Assert", new Baseline { Pass = 117, Fail = 0, Gap = 0, Src = "Unity s516 main (2027-01-02): [B568BO3B] PASS=117 FAIL=0 GAP=0 TOTAL=117" } },
            { "B572_AtomActiveDuty_Assert", new Baseline { Pass = 137, Fail = 0, Gap = 0, Src = "Unity s516 main (2027-01-02): [B572ACTDUTY] TOTAL pass=137 fail=0 gap=0 (记录行渲染为 PASS=137)" } },
            { "B573_AtomRegistryManifest_Assert", new Baseline { Pass = 100, Fail = 0, Gap = 0, Src = "Unity s517 main (2027-01-02): [B573REG] PASS=100 FAIL=0 GAP=0 TOTAL=100 (unity_rc=0)" } },
            { "B575_AtomUnifiedBody_Assert", new Baseline { Pass = 43, Fail = 0, Gap = 0, Src = "Unity s517 main (2027-01-02): [B575UNIFIED] PASS=43 FAIL=0 GAP=0 TOTAL=43 (unity_rc=0)" } },
            { "B576_AtomDraw_Assert", new Baseline { Pass = 130, Fail = 0, Gap = 0, Src = "Unity s517 main (2027-01-02) wave2 merged: [B576DRAW] PASS=130 FAIL=0 GAP=0 TOTAL=130 (unity_rc=0)" } },
            { "B577_AtomEffectSelf_Assert", new Baseline { Pass = 119, Fail = 0, Gap = 0, Src = "Unity s517 main (2027-01-02) wave2 merged: [[B577SELF]] PASS=119 FAIL=0 GAP=0 TOTAL=119 (unity_rc=0)" } },
            { "B578_AtomDamageStun_Assert", new Baseline { Pass = 158, Fail = 0, Gap = 0, Src = "Unity s517 main (2027-01-02) wave2 merged: [[B578DMGSTUN]] PASS=158 FAIL=0 GAP=0 TOTAL=158 (unity_rc=0)" } },
            { "B571_AtomFollowUp410_Assert", new Baseline { Pass = 129, Fail = 0, Gap = 0, Src = "Unity s516 main (2027-01-02): [B571FUP410] PASS=129 FAIL=0 GAP=0 TOTAL=129" } },
            // B543_ChoiceS0_Assert 不登记单一基线：ownerprobe net8 走 RAW oracle 分支 133 条，Unity Editor 无 cards_raw.json 走 ENGINE/SIDE/TRUTH 核对分支 109 条（均 fail=0 gap=0）；两端条数不同，登记任一会让另一端 baseline-mismatch，故保留 baseline=none（详见交接511）。
            { "B482_Rally97_Assert", new Baseline { Pass = 101, Fail = 0, Gap = 0, Src = "Unity s483 final: [B482RALLY97] TOTAL pass=101 fail=0 gap=0 (expectedDrift=68)" } },
            { "B483_Ash73_Assert", new Baseline { Pass = 67, Fail = 0, Gap = 0, Src = "Unity s483 run3: [B483ASH73] PASS=67 FAIL=0 GAP=0 TOTAL=67" } },
            { "B482_Gsc45_Assert", new Baseline { Pass = 94, Fail = 0, Gap = 0, Src = "Unity s483 final: [B482GSC45] TOTAL pass=94 fail=0 gap=0" } },
            { "B481_FollowUp410_Assert", new Baseline { Pass = 154, Fail = 0, Gap = 0, Src = "Unity s481 final: [B481FU410] TOTAL pass=154 fail=0 gap=0" } },
            { "B480_Mob97_Assert", new Baseline { Pass = 107, Fail = 0, Gap = 0, Src = "Unity s483 final: [B480MOB97] TOTAL pass=107 fail=0 gap=0 (expectedDrift=46)" } },
            { "B480_SelfDestruct52_Assert", new Baseline { Pass = 89, Fail = 0, Gap = 0, Src = "Unity s483 final: [B480SAUSELF] TOTAL pass=89 fail=0 gap=0" } },
            { "B479_TriggerEffects_Assert", new Baseline { Pass = 73, Fail = 0, Gap = 0, Src = "Unity s480_pilot2_final_logs: [B479TEIC] TOTAL pass=73 fail=0 gap=0" } },
            { "B479_Mob300_Assert", new Baseline { Pass = 81, Fail = 0, Gap = 0, Src = "Unity s480_pilot2_final_logs: [B479MOB300] TOTAL pass=81 fail=0 gap=0 (expectedDrift=36)" } },
            { "B480_Codex145_Assert", new Baseline { Pass = 49, Fail = 0, Gap = 0, Src = "Unity s480_pilot2_final_logs: [B480CODEX145] TOTAL pass=49 fail=0 gap=0" } },
            { "B476_TraitBuff_Assert", new Baseline { Pass = 221, Fail = 0, Gap = 0, Src = "Unity 报告/会话476: [B476TRAIT] TOTAL pass=221 fail=0 gap=0" } },
            { "B477_GatedTrait_Assert", new Baseline { Pass = 132, Fail = 0, Gap = 0, Src = "Unity 报告/会话477: [B477GT] TOTAL pass=132 fail=0 gap=0" } },
            { "B477_Control_Assert", new Baseline { Pass = 82, Fail = 0, Gap = 0, Src = "Unity 报告/会话477: [B477CTL] TOTAL pass=82 fail=0 gap=0" } },
            { "B477_TraitAura_Assert", new Baseline { Pass = 90, Fail = 0, Gap = 0, Src = "Unity 报告/会话477: [B477TRA] TOTAL pass=90 fail=0 gap=0" } },
            { "B478_AdjacentUnits_Assert", new Baseline { Pass = 67, Fail = 0, Gap = 0, Src = "Unity s478_main/logs B478_AdjacentUnits_Assert_r3.log: [B478ADJ] TOTAL pass=67 fail=0" } },
        };

        const int RC_GREEN = 0, RC_RED = 1, RC_HOST_ERROR = 2, RC_USAGE = 64;

        static void Usage()
        {
            Console.Out.WriteLine("ownerprobe — net8 RuleEngine owner 行为断言快测宿主（不是正式验收；Unity 仍权威）");
            Console.Out.WriteLine("用法: bash Unity/工具/ownerprobe/ownerprobe.sh [选项] <AssertClass|all>...");
            Console.Out.WriteLine("  AssertClass 例: B483_Ash73_Assert（或省略 _Assert 后缀 B483_Ash73）");
            Console.Out.WriteLine("选项: -v|--verbose  打印全部 Debug.Log（含每条 PASS）");
            Console.Out.WriteLine("      -q|--quiet    只打印断言 Tag 行与宿主结果（压掉产品普通 Log）");
            Console.Out.WriteLine("      --list        列出本构建里编进来的 *_Assert 及已验证基线");
            Console.Out.WriteLine("      --diag        打印 JsonUtility 兼容层诊断（物化/宽松数值/类型不符计数）");
            Console.Out.WriteLine("      --no-baseline 不核对已验证基线（只按 fail=0&&gap=0 判绿）");
            Console.Out.WriteLine("      --expect pass=N,fail=N,gap=N   对未登记断言指定期望计数");
            Console.Out.WriteLine("      --resources <dir> 覆盖 Resources 根目录（默认 Unity/MyGame/Assets/RuleEngine/Resources）");
            Console.Out.WriteLine("退出码: 0 全绿 · 1 断言 FAIL/GAP/基线不符 · 2 编译失败或宿主异常/无汇总行 · 64 用法错");
        }

        static bool HasRun(Type t)
        {
            if (t == null || !t.IsClass || !t.IsAbstract || !t.IsSealed) return false; // static class
            var m = t.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            return m != null && m.ReturnType == typeof(void);
        }

        static List<Type> AllAssertTypes()
        {
            var asm = Assembly.GetExecutingAssembly();
            var list = new List<Type>();
            Type[] types;
            try { types = asm.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x != null).ToArray(); }
            foreach (var t in types) if (HasRun(t)) list.Add(t);
            list.Sort((a, b) => StringComparer.Ordinal.Compare(a.Name, b.Name));
            return list;
        }

        static int List()
        {
            var types = AllAssertTypes();
            Console.Out.WriteLine("compiled asserts (" + types.Count + "):");
            foreach (var t in types)
            {
                Baseline b;
                if (Baselines.TryGetValue(t.Name, out b))
                    Console.Out.WriteLine("  " + t.Name + "  baseline(unity)=pass=" + b.Pass + " fail=" + b.Fail + " gap=" + b.Gap);
                else
                    Console.Out.WriteLine("  " + t.Name + "  baseline=none");
            }
            return RC_GREEN;
        }

        static Type Resolve(string name)
        {
            var asm = Assembly.GetExecutingAssembly();
            var t = asm.GetType(name, false, false);
            if (t == null) t = asm.GetType(name + "_Assert", false, false);
            return t;
        }

        static readonly Regex ReLower = new Regex(@"\bpass=(\d+)\s+fail=(\d+)(?:\s+gap=(\d+))?", RegexOptions.Compiled);
        static readonly Regex ReUpper = new Regex(@"\bPASS=(\d+)\s+FAIL=(\d+)\s+GAP=(\d+)", RegexOptions.Compiled);

        sealed class Summary { public int Pass = -1, Fail = -1, Gap = -1; public string Line; }

        static Summary ParseSummary(List<string> lines)
        {
            Summary best = null;
            foreach (var raw in lines)
            {
                var line = raw;
                Match m = ReUpper.Match(line);
                if (m.Success)
                {
                    best = new Summary { Pass = int.Parse(m.Groups[1].Value), Fail = int.Parse(m.Groups[2].Value), Gap = int.Parse(m.Groups[3].Value), Line = line };
                    continue;
                }
                m = ReLower.Match(line);
                if (m.Success)
                {
                    // 只认「汇总行」样式的（TOTAL / 带 FAIL 大写），避免 INFO 行里顺带提 pass= 被误判
                    if (line.IndexOf("TOTAL", StringComparison.Ordinal) < 0 && line.IndexOf("FAIL", StringComparison.Ordinal) < 0) continue;
                    int gap = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
                    best = new Summary { Pass = int.Parse(m.Groups[1].Value), Fail = int.Parse(m.Groups[2].Value), Gap = gap, Line = line };
                }
            }
            return best;
        }

        static void InitUtf8()
        {
            // Windows 中文控制台默认 GBK；Git Bash / 管道 / 报告按 UTF-8 读 ⇒ 统一 UTF-8 写 stdout/stderr（无 BOM）
            try
            {
                var utf8 = new UTF8Encoding(false);
                Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), utf8) { AutoFlush = true });
                Console.SetError(new StreamWriter(Console.OpenStandardError(), utf8) { AutoFlush = true });
            }
            catch { }
        }

        static int Main(string[] args)
        {
            InitUtf8();
            bool verbose = false, quiet = false, diag = false, noBaseline = false, list = false;
            string expect = null; string resDir = null;
            var targets = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                var a = args[i];
                switch (a)
                {
                    case "-v": case "--verbose": verbose = true; break;
                    case "-q": case "--quiet": quiet = true; break;
                    case "--diag": diag = true; break;
                    case "--no-baseline": noBaseline = true; break;
                    case "--list": list = true; break;
                    case "-h": case "--help": case "/?": Usage(); return RC_GREEN;
                    case "--expect": if (i + 1 >= args.Length) { Console.Error.WriteLine("ownerprobe: --expect 缺参数"); return RC_USAGE; } expect = args[++i]; break;
                    case "--resources": if (i + 1 >= args.Length) { Console.Error.WriteLine("ownerprobe: --resources 缺参数"); return RC_USAGE; } resDir = args[++i]; break;
                    default:
                        if (a.StartsWith("--expect=", StringComparison.Ordinal)) { expect = a.Substring("--expect=".Length); break; }
                        if (a.StartsWith("--resources=", StringComparison.Ordinal)) { resDir = a.Substring("--resources=".Length); break; }
                        if (a.StartsWith("-", StringComparison.Ordinal)) { Console.Error.WriteLine("ownerprobe: 未知选项 " + a); return RC_USAGE; }
                        targets.Add(a); break;
                }
            }
            if (list) return List();
            if (targets.Count == 0) { Usage(); return RC_USAGE; }
            if (targets.Count > 1) { Console.Error.WriteLine("ownerprobe: 一次只跑一个 AssertClass（每个断言要独立进程，避免静态缓存串味）；多个请用 ownerprobe.sh A B 或 all"); return RC_USAGE; }

            if (!string.IsNullOrEmpty(resDir)) Host.ResourceRoot = System.IO.Path.GetFullPath(resDir);
            if (Environment.GetEnvironmentVariable("OWNERPROBE_DIAG") == "1") diag = true;
            UnityJson.Trace = diag;
            Host.Verbose = verbose;
            Host.Quiet = quiet;

            string target = targets[0];
            Type type = Resolve(target);
            if (type == null || !HasRun(type))
            {
                Console.Error.WriteLine("ownerprobe: 找不到断言类 '" + target + "'（或没有 public static void Run()）");
                Console.Error.WriteLine("  已编进来的断言：" + string.Join(", ", AllAssertTypes().Select(t => t.Name)));
                Console.Error.WriteLine("  新断言要先在 Unity/工具/ownerprobe/ownerprobe.csproj 的「被测断言」组加 <Compile Include=.../> 再构建");
                return RC_HOST_ERROR;
            }
            string typeName = type.Name;
            var runMethod = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);

            try { Host.EnsureResourceRoot(); }
            catch (Exception e) { Console.Error.WriteLine("ownerprobe: " + e.Message); return RC_HOST_ERROR; }

            Console.Out.WriteLine("[ownerprobe] RUN " + typeName + " | resources=" + string.Join(" ; ", Host.ResourceRoots) + " | unity=NOT-run(此工具不是正式验收)");
            Host.Begin();
            var sw = Stopwatch.StartNew();
            Exception thrown = null;
            try { runMethod.Invoke(null, null); }
            catch (TargetInvocationException tie) { thrown = tie.InnerException ?? tie; }
            catch (Exception e) { thrown = e; }
            sw.Stop();

            if (thrown != null)
            {
                Host.RecordException(thrown);
                Console.Error.WriteLine("[ownerprobe] EXCEPTION " + typeName + ".Run: " + thrown.GetType().Name + ": " + thrown.Message);
                Console.Error.WriteLine(thrown.StackTrace);
            }

            var summary = ParseSummary(Host.LogLines);
            Process proc = Process.GetCurrentProcess();
            double wsMb = proc.PeakWorkingSet64 / 1048576.0;
            double managedMb = GC.GetTotalMemory(false) / 1048576.0;
            Console.Out.WriteLine("[ownerprobe] METRICS run_wall_ms=" + sw.ElapsedMilliseconds + " peak_working_set_mb=" + wsMb.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + " managed_heap_mb=" + managedMb.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + " log_lines=" + Host.LogLines.Count + " pass_lines=" + Host.LinePass + " fail_lines=" + Host.LineFail + " gap_lines=" + Host.LineGap + " warn=" + Host.WarnCount + " error=" + Host.ErrorCount);
            if (Host.PlainErrorSuppressed > 0) Console.Error.WriteLine("[ownerprobe] NOTE 已隐藏 " + Host.PlainErrorSuppressed + " 条产品 LogError 明细（非断言 FAIL/GAP；多为卡表缺键逐卡提示，Unity 日志同样有）。--verbose 可全看");
            if (diag)
            {
                Console.Out.WriteLine("[ownerprobe] DIAG " + UnityJson.DiagnosticsSummary());
                Console.Out.WriteLine("[ownerprobe] DIAG unity_random_calls=" + UnityEngine.Random.Calls + " resources_load_requests=" + UnityEngine.Resources.LoadCount + " resources_loaded=[" + string.Join(", ", UnityEngine.Resources.LoadedNames) + "]");
                if (UnityJson.Diagnostics.Count > 0) Console.Out.WriteLine("  " + string.Join("\n  ", UnityJson.Diagnostics.Take(40)));
            }

            // ---- 判红绿 ----
            if (thrown != null)
            {
                Console.Out.WriteLine("[ownerprobe] RED " + typeName + " rc=" + RC_HOST_ERROR + " reason=exception");
                return RC_HOST_ERROR;
            }
            if (summary == null)
            {
                Console.Out.WriteLine("[ownerprobe] RED " + typeName + " rc=" + RC_HOST_ERROR + " reason=no-summary-line (断言没打 TOTAL pass=.. fail=.. gap=.. / PASS=.. FAIL=.. GAP=.. 汇总；无法判绿)");
                return RC_HOST_ERROR;
            }
            Console.Out.WriteLine("[ownerprobe] SUMMARY " + typeName + " pass=" + summary.Pass + " fail=" + summary.Fail + " gap=" + summary.Gap + " | " + summary.Line.Trim());

            // 交叉校验：汇总说 0 红但日志里有 FAIL/GAP 行 ⇒ 不信汇总
            if ((summary.Fail == 0 && Host.LineFail > 0) || (summary.Gap == 0 && Host.LineGap > 0))
            {
                Console.Error.WriteLine("[ownerprobe] INCONSISTENT: 汇总 fail=" + summary.Fail + " gap=" + summary.Gap + " 但日志里有 fail_lines=" + Host.LineFail + " gap_lines=" + Host.LineGap);
                Console.Out.WriteLine("[ownerprobe] RED " + typeName + " rc=" + RC_RED + " reason=summary-vs-lines-mismatch");
                return RC_RED;
            }

            int rc;
            string reason;
            if (summary.Fail > 0 || summary.Gap > 0 || Host.LineFail > 0 || Host.LineGap > 0)
            {
                rc = RC_RED; reason = "assertion-fail(fail=" + summary.Fail + " gap=" + summary.Gap + ")";
                // FAIL/GAP 行在 Host.OnLog 收到时已原样打到 stderr（不重复打；--verbose 可见全部上下文）
            }
            else
            {
                rc = RC_GREEN; reason = "green";
            }

            // 基线核对
            Baseline b;
            bool customExpect = !string.IsNullOrEmpty(expect);
            if (customExpect)
            {
                Match em = Regex.Match(expect, @"^pass=(\d+),fail=(\d+),gap=(\d+)$");
                if (!em.Success) { Console.Error.WriteLine("ownerprobe: --expect 格式应为 pass=N,fail=N,gap=N"); return RC_USAGE; }
                int ep = int.Parse(em.Groups[1].Value), ef = int.Parse(em.Groups[2].Value), eg = int.Parse(em.Groups[3].Value);
                if (summary.Pass != ep || summary.Fail != ef || summary.Gap != eg)
                {
                    if (rc == RC_GREEN) { rc = RC_RED; reason = "expect-mismatch"; }
                    Console.Error.WriteLine("[ownerprobe] EXPECT MISMATCH " + typeName + ": expected pass=" + ep + " fail=" + ef + " gap=" + eg + " got pass=" + summary.Pass + " fail=" + summary.Fail + " gap=" + summary.Gap);
                }
                else Console.Out.WriteLine("[ownerprobe] expect " + typeName + " = MATCH (pass=" + ep + " fail=" + ef + " gap=" + eg + ")");
            }
            else if (Baselines.TryGetValue(typeName, out b))
            {
                if (noBaseline) Console.Out.WriteLine("[ownerprobe] baseline " + typeName + " = skipped (--no-baseline; unity pass=" + b.Pass + " fail=" + b.Fail + " gap=" + b.Gap + ")");
                else if (b.Pass != summary.Pass || b.Fail != summary.Fail || b.Gap != summary.Gap)
                {
                    if (rc == RC_GREEN) { rc = RC_RED; reason = "baseline-mismatch"; }
                    Console.Error.WriteLine("[ownerprobe] BASELINE MISMATCH " + typeName + ": expected(unity) pass=" + b.Pass + " fail=" + b.Fail + " gap=" + b.Gap + " got pass=" + summary.Pass + " fail=" + summary.Fail + " gap=" + summary.Gap);
                }
                else Console.Out.WriteLine("[ownerprobe] baseline " + typeName + " = MATCH unity(pass=" + b.Pass + " fail=" + b.Fail + " gap=" + b.Gap + ")");
            }
            else
            {
                Console.Out.WriteLine("[ownerprobe] baseline " + typeName + " = none (未登记 Unity 基线；只按 fail=0&&gap=0 判绿；对齐后请登记)");
            }

            Console.Out.WriteLine("[ownerprobe] " + (rc == RC_GREEN ? "GREEN " : "RED ") + typeName + " pass=" + summary.Pass + " fail=" + summary.Fail + " gap=" + summary.Gap + " rc=" + rc + " reason=" + reason);
            return rc;
        }
    }
}
