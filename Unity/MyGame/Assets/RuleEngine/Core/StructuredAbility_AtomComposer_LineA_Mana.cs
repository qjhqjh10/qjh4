// StructuredAbility_AtomComposer_LineA_Mana.cs — 会话509 · 原子引擎 v23–v24 线 A「正文原子」：ca60 buffMana 固定资源增量（Kind = "LineA.BuffMana"）
//
// ── 范围（只注册进 LineA 槽；⛔ 不改内核调度 / BuiltinAtoms / V23 / AtomEngine / truth / 旧 lane / 旧 owner）────────────────
//   普通打出的单 ability trigger0 战术（≥2 行）里的 ca60 buffMana 行；不认卡号，不读 row.Dormant 施加。
//   · 原版 AbilityLogic.PlayAbility ca60 支（Ghidra `d:/2/tools/decomp_full/AbilityLogic__PlayAbility.c:685-721`；clean 旁证
//     `d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/AbilityLogic.cs:1473-1493`、ManaBuff.cs）：
//       只读同行 `EffectLogic +0x68` = manaBuff（11 格）；逐格复制 truth 后 `manaAmount = local_178(num23) * truth.manaAmount`
//       （`:706`/clean :1488；num23 = multiplier 命中数基准 × fm>0?fm:1，见 AddStatsScaling 头注）；然后
//       `BattleManager.AddManaBuff(thisCard.isPlayer, thisCard, manaBuff1, priority, blockPlayerActions)`。
//       ⛔ 逻辑级 playersAffected / targetCriteria / multiplier / damage / heal / buff / handBuff / summon 一概不读（与 ca60 分支无关）。
//       本原语封闭形：multiplier 严格缺席/any ⇒ 基准 1；furtherMultiplier==0 ⇒ 固定增量 = truth manaBuff.manaAmount（正整数）。
//       fm≠0 或 multiplier 非中性 = 动态数量 ⇒ Rejected 整卡不认领。
//   · ResolveManaBuff（`BattleManager__ResolveManaBuff.c:88-104`）：friendlyPlayer≠0 → ProcessManaBuff(action.isPlayer…)（= 施放方 owner）；
//       enemyPlayer≠0 → ProcessManaBuff(!action.isPlayer…)（= 1-owner）；两旗同时置位按此序各跑一次；两旗全 0 ⇒ 一条都不跑。
//   · ProcessManaBuff（`BattleManager__ProcessManaBuff.c`）的 else-if 链就是语义（资源优先级）：
//       ① spiritStoneMana(+0x1b) → PlayerManager.AddSpiritStoneMana(amount) + CollectSpiritStoneSignal + Signal.Raise；完（不读 ②③④）
//       ② faithMana(+0x1c)       → AddFaithMana(amount) + CollectFaithSignal + BroadcastCollectFaith；完（不读 ③④）
//       ③ questPoints(+0x1d)     → AddQuestPoints(amount) + 每点 BroadcastCollectQuestPoints；完（不读 ④）
//       ④ 否则普通法力逐点（i<amount）：createMana(+0x16) ? AddNewMana(filledMana=refillMana(+0x17), untilEndOfTurn(+0x18)) : (refillMana ? RefillOneMana() : 空转)。
//          PlayerManager.AddNewMana（`PlayerManager__AddNewMana.c`）：totalMana(+0x38)++ 无条件；untilEndOfTurn 才动 untilEndOfTurnMana(+0x60)；
//          filledMana 才 `if (unusedMana(+0x4c) < totalMana) unusedMana++`。RefillOneMana（`:1-`）`if (unusedMana != totalMana) unusedMana++`（逐点）。
//          psychicMana(+0x19) / plasmaMana(+0x1a) 全函数一次都不读（死位）。
//       ⇒ 本 composer 封闭的资源分支（payload.Branch）：
//          spirit-dominant / faith-dominant / quest-dominant：低位旗标（create/refill/untilEot）原版既不读，随 truth 原样存档但不施加；
//          energy create（create=1；refill∈{0,1}；untilEot∈{0,1} 全放开，🆕 会话511 manaprim/B542）：每点 AddNewMana(filledMana=refill, untilEndOfTurn=untilEot)
//              · 上限（totalMana）必 +amount；refill=1 ⇒ 当前（unusedMana）在「当前 < 新上限」时也 +1（filled=true 同时抬当前与上限）；refill=0 ⇒ 当前不动；
//              · untilEot=0 ⇒ 永久：进 Vars.ManaBonus，跨回合保留；untilEot=1 ⇒ 记 PlayerState.UntilEndOfTurnMana（限时槽，不进 ManaBonus），
//                未到期时由 BeginTurnCore 的 + p.UntilEndOfTurnMana 带入（对方回合给的留到本方回合），于**持有方自己的回合末** ExpireUntilEndOfTurnMana 收回（上限逐点 −1 至 0、当前夹到新上限、槽清 0）。
//                （Ghidra PlayerManager__AddNewMana.c:25-66 / OnTurnEnd.c:40-186 / ProcessManaBuff.c:45；见 EffectResolver.DoAddNewMana）
//          energy refill-only（create=0, refill=1，untilEot∈{0,1}）：等价 RefillOneMana × amount（正常不变式 0≤当前≤上限 ⇒ 补到上限封顶）；untilEot 该支原版不读（RefillOneMana 全文无 +0x60）⇒ 惰性接受、不建槽。
//       ⛔ Rejected（整卡不认领、零计数零状态）：manaBuff 缺席/全中性；manaAmount≤0（零空转；负数是 DestroyManaSlot/UseMana 第二循环，本固定正增量原子不做）；
//          friendly/enemy 全 0；任一旗标非 0/1；psychicMana/plasmaMana≠0（原版不读=死位，未映射到任何资源 ⇒ 保守拒认，仍冻结）；
//          create/refill 皆 0 且无 spirit/faith/quest（原版空转，无生效位，untilEot 单独置位也无人读）。
//   · 🆕 同行休眠残键（ca60 不读；照会话507 ca20/ca30 口径只入闸/投影、⛔ 绝不施加、不写 row.Dormant）：
//       damage  ：中性 或 固定正等值 Normal vo0（既有 AtomBuiltinDormantDamageWhy；如 DA59 两行 damage 2）；
//       heal    ：中性 或 固定正等值 vo0（既有 AtomBuiltinDormantHealWhy；如 DA41 lg1 heal 2）；
//       buff    ：中性 或 严格可解码为 AddStats(bt1)/AddTrait(bt3) 残形（既有 AtomRowComposerDecodeDormantBuff；DA52 的 bt1 traitValue=1 解不出 ⇒ Rejected）；
//       handBuff：中性 或 既有「手牌减费残形」（AtomBuiltinDormantHandBuffWhy；如 DA59 两行）；
//       summon  ：只收中性（不放开）。
//       运行期镜像：abilityDamage/abilityHeal/abilityBuffs(含 handBuff 行)/abilitySummon 仍由内置帧通用核对 + 本 handler.RuntimeProjectionWhy + 内置 AddStats 整卡钩审计。
//   · 目标适配器 LineACa60ManaAdapter（Shape="linea_ca60_mana"）：chosenAbility==60 的行登记为 Subject=Player 非单位行（不调 ResolveUnitTargets；Resolve 直接 Ok+空表），
//       比线 B/线 C 的按 ta 形状适配器先注册（线 A 在槽内追加在列尾，仍早于线 B/C）。真收件人由 manaBuff.friendlyPlayer/enemyPlayer 决定，见上。
//       truth targetCriteria：ca60 不读；本形只收「严格缺席/中性」或「纯 ta20」（既有 AtomOnlyTaWhy(c,20)==null；DA41/DA52/DA59/SOR74 等 ta20，DA58/SOR59/SOR60/e8cf 缺席）；其它形状 Rejected。
//       truth playersAffected：ca60 不读；本形只收 {0,10,20}（现池 ca60 行只出现这三值），其余 Rejected。
//   · 执行：⛔ 不另造扣加资源状态机。逐行直接转调既有唯一已验 ca60 行原语
//       `RuleCore.RunManaBuffRowOfEnchantment(ctx, ec.Owner, carrier:null, ec.Card, rowSpec{Ab,Lg,Ca=60,Fm=0}, ec.By)`（EnchantmentExecutor_B115.cs；附魔模板/环境卡 ca60 同一实现）
//       → `ProcessManaBuffForSide` → spirit/faith/quest：`DoFactionResource`；create（含 refill/untilEot 任意 0/1）：`DoAddNewMana`（AddNewMana 逐点唯一原语：MaxEnergy+n；(refill=1 且 E<Max) Energy++；untilEot=0 才 Vars.AddManaBonus+n，=1 记 PlayerState.UntilEndOfTurnMana）；refill-only：`DoRefill`（Min(Max,E+n)、不动上限）。
//       金额由原语从运行期投影 mb.ManaAmount × 1 取；运行期投影已在编译期逐格等于 truth（Drift 零半执行），故 = payload.Amount。
//       本文件只做「truth 封闭形判定 + 运行期 mana 列核对 + 日志/独立计数」。0 RNG。新存储只有 `PlayerState.UntilEndOfTurnMana`（原版 +0x60 等价物）+ 到期钩 `RuleCore.ExpireUntilEndOfTurnMana`（EndTurnCore 同步段，复用既有回合末时机）。
//   · 运行期投影列分派（会话509 最小接线）：内置帧原先对整卡任何 abilityMana 行直接 Drift（`AbilityManaBuffSole()!=null` 与逐行 `AbilityManaBuffAt!=null`）。
//       现改由 AtomRowHandler.RuntimeManaProjectionWhy(pc) 行级钩统一核对：默认实现保持旧口径（非能量原子行 runtime mana 非空 ⇒ Drift）；
//       本 handler 覆盖为「truth 该行 ca60 且 manaBuff 非中性 ⇔ runtime abilityMana(ai,li) 恰一行 11 格逐格相等」；缺失/多出/任一格不符 ⇒ Drift（内核整卡 false、零计数零状态零 RNG、不调原语）。
//       卡级「恰一行」早退闸删除（它会被合法的 ca60 整卡命中）；其职责由逐行钩 + 既有非 truth 行检查覆盖，非 ca60 卡行为逐字不变。
//   · 计数（独立于旧 _atomKit / v21 / 旧 B115/B07 计数，也不占用内核 heals/healActual/statHits/traitHits 字段）：
//       manaRows（ExecuteRow 进入次数）/ manaApplied（原语返回的已结算侧数合计）/ manaLanded[spirit|faith|quest|create|refill]（按生效支累计的已结算侧数）。
//       handler 返回 fired = 原语返回 applied 侧数；内核 Dispatch 照通用口径把它计入 runs/steps/hits（总命中，不区分原子）。直接 ForTest 调 ExecuteRow 只动本组独立计数。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineAManaKindBuffMana = "LineA.BuffMana";
        internal const string LineAManaShapeCa60 = "linea_ca60_mana";
        internal const string LineAManaBranchSpirit = "spirit";
        internal const string LineAManaBranchFaith = "faith";
        internal const string LineAManaBranchQuest = "quest";
        internal const string LineAManaBranchCreate = "create";
        internal const string LineAManaBranchRefill = "refill";

        // ── 载荷（handler 私有只读视图；不写回 truth/CardDef）────────────────────────────────────────────────
        sealed class LineAManaBuffPayload : AtomRowPayload
        {
            internal int Amount;                                  // truth manaBuff.manaAmount（固定正增量；fm=0/multiplier any ⇒ ×1）
            internal int Friendly, Enemy, Create, Refill, UntilEot, Psychic, Plasma, Spirit, Faith, Quest;
            internal string Branch;                               // 原版 else-if 链生效支：spirit/faith/quest/create/refill
            internal int DormantDamage, DormantHeal, DormantHandBuff, DormantBuff;   // 同行不读残键只读诊断（⛔ 不施加）
        }

        // ── 独立计数（本原子自有；不读写内核九计数 / 旧 lane 计数）──────────────────────────────────────────────
        static int _atomRowComposerManaRows;
        static int _atomRowComposerManaApplied;
        static int _atomRowComposerManaSpiritSides;
        static int _atomRowComposerManaFaithSides;
        static int _atomRowComposerManaQuestSides;
        static int _atomRowComposerManaCreateSides;
        static int _atomRowComposerManaRefillSides;
        public static int StructuredAtomRowComposerManaRowsForTest { get { return _atomRowComposerManaRows; } }
        public static int StructuredAtomRowComposerManaAppliedForTest { get { return _atomRowComposerManaApplied; } }
        public static int StructuredAtomRowComposerManaSpiritSidesForTest { get { return _atomRowComposerManaSpiritSides; } }
        public static int StructuredAtomRowComposerManaFaithSidesForTest { get { return _atomRowComposerManaFaithSides; } }
        public static int StructuredAtomRowComposerManaQuestSidesForTest { get { return _atomRowComposerManaQuestSides; } }
        public static int StructuredAtomRowComposerManaCreateSidesForTest { get { return _atomRowComposerManaCreateSides; } }
        public static int StructuredAtomRowComposerManaRefillSidesForTest { get { return _atomRowComposerManaRefillSides; } }
        internal static void ResetLineAManaBuffCounters()
        {
            _atomRowComposerManaRows = 0; _atomRowComposerManaApplied = 0;
            _atomRowComposerManaSpiritSides = 0; _atomRowComposerManaFaithSides = 0; _atomRowComposerManaQuestSides = 0; _atomRowComposerManaCreateSides = 0; _atomRowComposerManaRefillSides = 0;
        }
        public static void ResetStructuredAtomRowComposerManaForTest() { ResetLineAManaBuffCounters(); }
        static string LineAManaCountersText()
        {
            return "manaRows=" + _atomRowComposerManaRows + " manaApplied=" + _atomRowComposerManaApplied
                + " manaLanded[spirit=" + _atomRowComposerManaSpiritSides + " faith=" + _atomRowComposerManaFaithSides + " quest=" + _atomRowComposerManaQuestSides
                + " create=" + _atomRowComposerManaCreateSides + " refill=" + _atomRowComposerManaRefillSides + "]";
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 非单位目标适配器 · linea_ca60_mana（ca60 buffMana 行的 truth 目标形状：chosenAbility==60）
        //    · 原版 ca60 分支不调用 GetTargets / 不读 targetCriteria / playersAffected；收件人只看 manaBuff.friendlyPlayer/enemyPlayer。
        //    · Resolve 不调 ResolveUnitTargets：直接 Ok + 空表。只认 ca60；其它 ca 一律 NotMine（不抢内置/线 B/线 C 任何行）。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineACa60ManaAdapter : AtomRowTargetAdapter
        {
            internal static readonly LineACa60ManaAdapter Instance = new LineACa60ManaAdapter();
            LineACa60ManaAdapter() { }

            internal override string Shape { get { return LineAManaShapeCa60; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 60) return false;
                var c = lg.targetCriteria;
                spec = new AtomRowTargetSpec { Shape = LineAManaShapeCa60, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  truth 封闭形解码（纯函数；只读 DTO，不写回）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static bool LineAManaIsFlag01(int v) { return v == 0 || v == 1; }

        /// <summary>ca60 行 manaBuff 固定增量封闭形解码。返回 null=Accepted（payload 已填）；非 null=Rejected 原因。</summary>
        static string LineAManaDecodeBuff(CardAbilitiesTruth.ManaBuffDto m, LineAManaBuffPayload p)
        {
            if (m == null || PilotTruthManaNeutral(m)) return "ca60 manaBuff 缺席/全中性（无活性固定增量，不归 LineA.BuffMana）";
            if (m.manaAmount <= 0) return "ca60 manaBuff.manaAmount=" + m.manaAmount + "≤0（零空转/负数 DestroyManaSlot·UseMana 不归固定正增量原子）";
            if (!LineAManaIsFlag01(m.friendlyPlayer) || !LineAManaIsFlag01(m.enemyPlayer)) return "ca60 manaBuff friendlyPlayer/enemyPlayer=" + m.friendlyPlayer + "/" + m.enemyPlayer + "∉{0,1}";
            if (!LineAManaIsFlag01(m.createMana) || !LineAManaIsFlag01(m.refillMana) || !LineAManaIsFlag01(m.untilEndOfTurn)) return "ca60 manaBuff createMana/refillMana/untilEndOfTurn=" + m.createMana + "/" + m.refillMana + "/" + m.untilEndOfTurn + "∉{0,1}";
            if (!LineAManaIsFlag01(m.psychicMana) || !LineAManaIsFlag01(m.plasmaMana) || !LineAManaIsFlag01(m.spiritStoneMana) || !LineAManaIsFlag01(m.faithMana) || !LineAManaIsFlag01(m.questPoints)) return "ca60 manaBuff psychic/plasma/spirit/faith/quest 旗标∉{0,1}";
            if (m.friendlyPlayer == 0 && m.enemyPlayer == 0) return "ca60 manaBuff friendlyPlayer=enemyPlayer=0（原版 ResolveManaBuff 两侧都不跑，无收件方）";
            // 🆕 会话511 · manaprim/B542：untilEndOfTurn 不再全局拒绝——原版只在普通法力 createMana≠0 支把它当 AddNewMana 第三实参读（ProcessManaBuff.c:45）；
            // spirit/faith/quest 先判完即返回、refill-only 的 RefillOneMana 不读它 ⇒ 这些支里 untilEot 是惰性位，随 truth 存档、不施加、不建槽。
            if (m.psychicMana != 0 || m.plasmaMana != 0) return "ca60 manaBuff psychicMana/plasmaMana=" + m.psychicMana + "/" + m.plasmaMana + "≠0（原版 ProcessManaBuff 从不读=死位；未映射到任何资源原语 ⇒ 保守拒认）";
            string branch;
            if (m.spiritStoneMana != 0) branch = LineAManaBranchSpirit;          // ① 原版最先判；create/refill/faith/quest/untilEot 同置亦不读
            else if (m.faithMana != 0) branch = LineAManaBranchFaith;            // ② 次判；create/refill/quest/untilEot 同置亦不读
            else if (m.questPoints != 0) branch = LineAManaBranchQuest;          // ③ 再次；create/refill/untilEot 同置亦不读
            else if (m.createMana != 0) branch = LineAManaBranchCreate;          // ④ create：AddNewMana(filledMana=refillMana, untilEndOfTurn=untilEot)，refill/untilEot 皆该支真实实参（0/1 均已封闭）
            else if (m.refillMana != 0) branch = LineAManaBranchRefill;          // ④ refill-only：RefillOneMana × amount（不读 untilEot）
            else return "ca60 manaBuff createMana=refillMana=0 且无 spirit/faith/quest（原版正常法力支空转，无生效位；untilEot 单独置位也无人读）";
            p.Amount = m.manaAmount; p.Friendly = m.friendlyPlayer; p.Enemy = m.enemyPlayer;
            p.Create = m.createMana; p.Refill = m.refillMana; p.UntilEot = m.untilEndOfTurn;
            p.Psychic = m.psychicMana; p.Plasma = m.plasmaMana; p.Spirit = m.spiritStoneMana; p.Faith = m.faithMana; p.Quest = m.questPoints;
            p.Branch = branch;
            return null;
        }

        /// <summary>ca60 同行「原版不读」的兄弟载荷封闭闸（休眠残键只入闸/投影，⛔ 不存储不施加）。返回 null=中性/封闭残形；非 null=Rejected 原因。</summary>
        static string LineAManaDormantSiblingsWhy(CardAbilitiesTruth.LogicDto lg, LineAManaBuffPayload p)
        {
            string dw = AtomBuiltinDormantDamageWhy(lg.damage);
            if (dw != null) return "同行休眠 damage 不在封闭残形：" + dw;
            if (!PilotTruthDamageNeutral(lg.damage)) p.DormantDamage = lg.damage.minDamage;
            int dh;
            string hw = AtomBuiltinDormantHealWhy(lg, out dh);
            if (hw != null) return "同行休眠 heal 不在封闭残形：" + hw;
            p.DormantHeal = dh;
            string bw = AtomBuiltinDormantHandBuffWhy(lg.handBuff);
            if (bw != null) return "同行休眠 handBuff 不在封闭残形：" + bw;
            if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) p.DormantHandBuff = 1;
            if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff))
            {
                int bt, tn, tv, dm, dr, da, dhp, dex;
                string fw = AtomRowComposerDecodeDormantBuff(lg.buff, out bt, out tn, out tv, out dm, out dr, out da, out dhp, out dex);
                if (fw != null) return "同行休眠 buff 不在封闭残形：" + fw;
                p.DormantBuff = 1;
            }
            if (!PilotTruthSummonNeutral(lg.summon)) return "同行休眠 summon 非中性（ca60 不读；本形不收非中性 summon）";
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 A 原子 4 · BuffMana（ca60 buffMana · 非单位 Player 行 · 固定正增量 → 唯一原语 RunManaBuffRowOfEnchantment）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineAManaBuffHandler : AtomRowHandler
        {
            internal static readonly LineAManaBuffHandler Instance = new LineAManaBuffHandler();
            LineAManaBuffHandler() { }

            internal override string Kind { get { return LineAManaKindBuffMana; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row.Logic;
                if (lg == null || lg.chosenAbility != 60) return AtomRowDecodeOutcome.NotMine;
                var t = dc.Target;
                if (t == null || t.Subject != AtomRowTargetSubject.Player || !string.Equals(t.Shape, LineAManaShapeCa60, StringComparison.Ordinal))
                { why = "LineA.BuffMana ca60 只收本模块非单位玩家行（当前 " + (t != null ? t.Subject + "/" + t.Shape + "/ta" + t.Ta : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                // 1) 修饰：数量固定形 = multiplier 严格缺席/any（基准 1）且 furtherMultiplier==0；概率/宫主在场闸不收。
                if (lg.playersAffected != 0 && lg.playersAffected != 10 && lg.playersAffected != 20) { why = "LineA.BuffMana ca60 playersAffected=" + lg.playersAffected + "∉{0,10,20}（ca60 不读 playersAffected，只收现池三值）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.furtherMultiplier != 0) { why = "LineA.BuffMana ca60 furtherMultiplier=" + lg.furtherMultiplier + "≠0（原版 :706 manaAmount *= num23 动态倍率不归固定增量形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "LineA.BuffMana ca60 chanceOfHappening=" + lg.chanceOfHappening + "≠0（概率不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "LineA.BuffMana ca60 checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0（宫主在场条件闸不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "LineA.BuffMana ca60 multiplier 非缺席/any（原版 local_178=GetTargets(multiplier) 命中数 ⇒ 动态数量不归固定增量形）"; return AtomRowDecodeOutcome.Rejected; }
                // 2) 逻辑级 targetCriteria：原版 ca60 不读；本形只收严格缺席/中性 或 纯 ta20；其余形状 Rejected。
                if (!AtomRowComposerCriteriaStrictNeutral(lg.targetCriteria))
                {
                    string tw = AtomOnlyTaWhy(lg.targetCriteria, 20);
                    if (tw != null) { why = "LineA.BuffMana ca60 targetCriteria 不在 {严格缺席/中性, 纯ta20}（" + tw + "）"; return AtomRowDecodeOutcome.Rejected; }
                }
                // 3) 活性载荷：manaBuff 固定正增量封闭形。
                var p = new LineAManaBuffPayload();
                string mw = LineAManaDecodeBuff(lg.manaBuff, p);
                if (mw != null) { why = "LineA.BuffMana " + mw; return AtomRowDecodeOutcome.Rejected; }
                // 4) 同行休眠残键封闭闸（不读、不施加）。
                string sw = LineAManaDormantSiblingsWhy(lg, p);
                if (sw != null) { why = "LineA.BuffMana ca60 " + sw; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = p;
                return AtomRowDecodeOutcome.Accepted;
            }

            /// <summary>行级投影（既有钩）：ca60 不是 ca20 固定治疗读点 ⇒ 运行期 abilityHeal(ai,li) 必须为空（DA41 lg1 的休眠 heal 运行期不落行）。</summary>
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return LineARuntimeRowHealColumnWhy(pc);
            }

            /// <summary>行级投影（会话509 新钩）：truth 该行 ca20… 不，ca60 活性 manaBuff ⇔ runtime abilityMana(ai,li) 恰一行且 11 格逐格相等。返回 null=吻合；否则 Drift 原因。</summary>
            internal override string RuntimeManaProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null || pc.Truth.abilities == null) return "runtime abilityMana 核对上下文为空";
                int ai = pc.AbilityIndex, li = pc.LogicIndex;
                var tc = pc.Truth;
                var lg = tc.abilities != null && ai >= 0 && ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li >= 0 && li < tc.abilities[ai].logic.Length ? tc.abilities[ai].logic[li] : null;
                if (lg == null || lg.chosenAbility != 60) return "runtime abilityMana(" + ai + "," + li + ") 非空（truth 该行非 ca60 buffMana）";
                var t = lg.manaBuff;
                if (t == null || PilotTruthManaNeutral(t)) return "runtime abilityMana(" + ai + "," + li + ") 非空（truth 该行 manaBuff 中性）";
                var rt = pc.Card.AbilityManaBuffAt(ai, li);
                if (rt == null) return "runtime abilityMana(" + ai + "," + li + ") 缺失（truth 该行 ca60 manaBuff 非中性）";
                if (rt.Ab != ai || rt.Lg != li) return "runtime abilityMana(" + ai + "," + li + ") Ab/Lg=" + rt.Ab + "/" + rt.Lg + " 不符";
                if (rt.ManaAmount != t.manaAmount) return "runtime abilityMana(" + ai + "," + li + ") amount=" + rt.ManaAmount + "≠truth " + t.manaAmount;
                if (rt.FriendlyPlayer != t.friendlyPlayer || rt.EnemyPlayer != t.enemyPlayer) return "runtime abilityMana(" + ai + "," + li + ") friendly/enemy=" + rt.FriendlyPlayer + "/" + rt.EnemyPlayer + "≠truth " + t.friendlyPlayer + "/" + t.enemyPlayer;
                if (rt.CreateMana != t.createMana || rt.RefillMana != t.refillMana || rt.UntilEndOfTurn != t.untilEndOfTurn) return "runtime abilityMana(" + ai + "," + li + ") create/refill/untilEndOfTurn=" + rt.CreateMana + "/" + rt.RefillMana + "/" + rt.UntilEndOfTurn + "≠truth " + t.createMana + "/" + t.refillMana + "/" + t.untilEndOfTurn;
                if (rt.PsychicMana != t.psychicMana || rt.PlasmaMana != t.plasmaMana) return "runtime abilityMana(" + ai + "," + li + ") psychic/plasma=" + rt.PsychicMana + "/" + rt.PlasmaMana + "≠truth " + t.psychicMana + "/" + t.plasmaMana;
                if (rt.SpiritStoneMana != t.spiritStoneMana || rt.FaithMana != t.faithMana || rt.QuestPoints != t.questPoints) return "runtime abilityMana(" + ai + "," + li + ") spirit/faith/quest=" + rt.SpiritStoneMana + "/" + rt.FaithMana + "/" + rt.QuestPoints + "≠truth " + t.spiritStoneMana + "/" + t.faithMana + "/" + t.questPoints;
                return null;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as LineAManaBuffPayload : null;
                if (p == null || ec.Ctx == null || ec.Card == null) return 0;
                var ctx = ec.Ctx; string by = ec.By;
                _atomRowComposerManaRows++;
                // 唯一已验 ca60 原语（B115）：读运行期投影 mb（编译期已逐格 == truth），amount = mb.ManaAmount × (Fm>0?Fm:1)；本形 Fm=0。
                var spec = new CardDef.TriggerAbilityIndexSpec
                {
                    Ab = ec.Step.AbilityIndex, Lg = ec.Step.LogicIndex, Trigger = 0, TriggerValue = 0, Ca = 60,
                    Ta = ec.Step.Logic != null && ec.Step.Logic.targetCriteria != null ? ec.Step.Logic.targetCriteria.targetsAffected : 0,
                    Pa = ec.Step.Logic != null ? ec.Step.Logic.playersAffected : 0, Fm = 0, Mult = 0,
                };
                int applied = RunManaBuffRowOfEnchantment(ctx, ec.Owner, null, ec.Card, spec, by);
                _atomRowComposerManaApplied += applied;
                if (applied > 0)
                {
                    if (p.Branch == LineAManaBranchSpirit) _atomRowComposerManaSpiritSides += applied;
                    else if (p.Branch == LineAManaBranchFaith) _atomRowComposerManaFaithSides += applied;
                    else if (p.Branch == LineAManaBranchQuest) _atomRowComposerManaQuestSides += applied;
                    else if (p.Branch == LineAManaBranchCreate) _atomRowComposerManaCreateSides += applied;
                    else if (p.Branch == LineAManaBranchRefill) _atomRowComposerManaRefillSides += applied;
                }
                ctx.Log(by + "：ca60 buffMana（LineA.BuffMana · 固定增量 " + p.Amount + " · friendly=" + p.Friendly + " enemy=" + p.Enemy + " create=" + p.Create + " refill=" + p.Refill + " untilEot=" + p.UntilEot + " spirit=" + p.Spirit + " faith=" + p.Faith + " quest=" + p.Quest
                    + " → 生效支=" + p.Branch + "（原版 ProcessManaBuff 次序 spirit>faith>quest>create>refill；低位旗标不读；create 支 refill=filledMana、untilEot=AddNewMana 第三实参）· 同行休眠残键 damage=" + p.DormantDamage + " heal=" + p.DormantHeal + " handBuff=" + p.DormantHandBuff + " buff=" + p.DormantBuff + " 只入闸/投影、⛔不施加）"
                    + " ⇒ 唯一原语 RunManaBuffRowOfEnchantment（B115）结算 " + applied + " 侧；施放方 seat=" + ec.Owner + "；计数[" + LineAManaCountersText() + "]");
                return applied;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  只读/合成 ForTest 诊断口（仅供 B532；⛔ 生产侧别调；不改变旧计数含义）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>合成/真读 truth 行只读解码：直接用同一 LineAManaBuffHandler.TryDecodeRow 判一行。
        /// 返回 "NotMine" / "Rejected"（why=原因） / "Accepted|amount=..;friendly=..;…;branch=..;dormantDamage=..;…"。零计数零状态。</summary>
        public static string StructuredAtomRowComposerManaDecodeForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            LineACa60ManaAdapter.Instance.TryClassify(null, 0, 0, lg, out spec, out aw);
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B532_SYNTH", DisplayName = "B532_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineAManaBuffHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            var p = (LineAManaBuffPayload)row.Payload;
            return "Accepted|amount=" + p.Amount + ";friendly=" + p.Friendly + ";enemy=" + p.Enemy + ";create=" + p.Create + ";refill=" + p.Refill + ";eot=" + p.UntilEot + ";psychic=" + p.Psychic + ";plasma=" + p.Plasma
                + ";spirit=" + p.Spirit + ";faith=" + p.Faith + ";quest=" + p.Quest + ";branch=" + p.Branch + ";dormantDamage=" + p.DormantDamage + ";dormantHeal=" + p.DormantHeal + ";dormantHandBuff=" + p.DormantHandBuff + ";dormantBuff=" + p.DormantBuff;
        }

        /// <summary>合成直调：对真实 live truth 行 (ab,lg) 走同一 handler 解码 + 同一 ExecuteRow（不经内核 Dispatch ⇒ 只动本原子独立计数；runs/steps/hits 不动）。
        /// 运行期投影须已与 truth 吻合（真实卡表卡 AbilityManaBuffAt 提供原语要读的 mb）。返回 fired = 原语返回 applied 侧数；why=非 Accepted 原因。</summary>
        public static int StructuredAtomRowComposerManaExecuteTruthRowForTest(BattleContext ctx, int owner, CardDef card, int abilityIndex, int logicIndex, out string why)
        {
            why = null;
            if (ctx == null || card == null) { why = "ctx/card=null"; return 0; }
            AtomComposerEnsureKernel();
            var tc = CardAbilitiesTruth.Find(card.Id);
            var lg = tc != null && tc.abilities != null && abilityIndex >= 0 && abilityIndex < tc.abilities.Length && tc.abilities[abilityIndex] != null && tc.abilities[abilityIndex].logic != null && logicIndex >= 0 && logicIndex < tc.abilities[abilityIndex].logic.Length ? tc.abilities[abilityIndex].logic[logicIndex] : null;
            if (lg == null) { why = "truth 行不存在"; return 0; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = logicIndex, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            AtomRowTargetSpec spec = null; string aw;
            LineACa60ManaAdapter.Instance.TryClassify(tc, abilityIndex, logicIndex, lg, out spec, out aw);
            var dc = new AtomRowDecodeContext { Card = card, Truth = tc, Ability = tc.abilities[abilityIndex], AbilityIndex = abilityIndex, LogicIndex = logicIndex, CardId = tc.id ?? card.Id, DisplayName = string.IsNullOrEmpty(tc.name) ? card.Id : tc.name, Target = spec };
            AtomRowDecodeOutcome oc = LineAManaBuffHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = "NotMine"; return 0; }
            row.Handler = LineAManaBuffHandler.Instance; row.Kind = LineAManaKindBuffMana; row.Target = spec; row.TargetAdapter = LineACa60ManaAdapter.Instance;
            string by = "B532合成·" + card.Id + "·row(" + abilityIndex + "," + logicIndex + ")";
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Card = card, Step = row, StepIndex = logicIndex, Targets = new List<UnitState>(), By = by, ByRoot = "B532合成", SourceName = string.IsNullOrEmpty(card.Name) ? card.Id : card.Name, CastToken = "b532:synth",
            };
            return LineAManaBuffHandler.Instance.ExecuteRow(ec);
        }
    }
}
