// StructuredMobEvent300.cs — 会话 479 · T10「通用事件广播做厚：trigger300 Mob」统一事件上下文 / 状态快照 / 目标池帮助函数
//
// 性质：纯只读基础设施（快照值 + 入参装配 + 邻接目标池）；不写棋盘、不改 truth、不掷随机、不接游戏。
// 供后续 B02/B03/B04/B08/B09/B12/B13 的 Mob 行复用；本会话实做行在 Core/StructuredAbility_Mob300.cs。
//
// ── 原版第一权威（本轮现读；G = d:/2/tools/decomp_full/）────────────────────────────────────────────
//   · G `BattleManagerSupport__BroadcastUnitAttacked.c:21-88`（BattleManager.BroadcastUnitAttacked 的主体）：
//       参数 (manager=param_1, actingCard/attacker=param_2, targetCard=param_3, attackType=param_4)。
//       顺序固定：① `ResolveUnitAttacked(param_3, param_2, param_3, param_4)`（先预调被打者）；
//                 ② `!ReferenceEquals(param_2,null)` ⇒ `ResolveUnitAttacked(param_2, param_2, param_3, param_4)`（再预调攻击者）；
//                 ③ 扫 `manager+0x470` 的 `unitsInPlay` 列表：非 null 且 `IsInPlay()` ⇒ `ResolveUnitAttacked(unit, param_2, param_3, param_4)`；
//                 ④ ⑤ 双方手牌（`GetCardsInHandRef(IsPlayerTurn())` 再 `GetCardsInHandRef(!IsPlayerTurn())`）逐张同参调用。
//       全库唯一调用点 = 攻击协程 `_ResolveAttack` 的 `:988`（主伤害 `:999` **之前**；它只是同步 OnTrigger 入队，结算在泵点）。
//   · G `CardScript__ResolveUnitAttacked.c`（param_1=thisCard/接收者, param_2=actingCard/攻击者, param_3=targetCard/被宣告目标, param_4=attackType）：
//       `:28` 对所有接收者先 `RawCardScript.OnTrigger(50 UnitAttack, mgr, thisCard=接收者, actingCard=param_2, targetCard=param_3)`；
//       `:31/:34` `param_2 == param_1`（接收者 == 攻击者）⇒ 走 `:79-94` untilNextAttack 到期、`:99-101` `!EnoughPendingDamageToDie(攻击者)` 才 `OnTrigger(580 Strike, thisCard=接收者, actingCard=param_2, targetCard=param_3)`、伏击翻开，然后 **return**（攻击者本人永不进 Mob 分支）；
//       `:120-122` 接收者 ≠ 攻击者：`param_2 == null` 或 `param_2.isPlayer(+0x40) != this.isPlayer(+0x40)` ⇒ return（只认同侧）；
//       `:124-129` `param_4 == 1 (Melee)` ⇒ `RawCardScript.OnTrigger(300 Mob, mgr, thisCard=接收者, actingCard=attacker, targetCard=宣告目标)`；
//       `:131-136` 仅在接收者 `HasCurrentTrait(0x398=mob 920) || HasEnchantment(300)` 时 `BattleManager.BroadcastUnitMob(mgr, 该接收者)`（645 OtherCardMob 的来源闸）；
//       `:131` 的另一支 `param_4 == 2 (Ranged)` ⇒ `OnTrigger(301 Regiment, …)`（不是 Mob）；其余 attackType 不跑。
//   · G `BattleManagerSupport__BroadcastUnitMob.c`：param_2 = 刚触发 Mob 的那张接收者；扫 `unitsInPlay`：`IsInPlay && != param_2` ⇒ `CardScript.TriggerOtherCardMob(那张, param_2)`；
//       再扫双方手牌逐张同调。G `CardScript__TriggerOtherCardMob.c:14-24`：`candidate != param_2` 才 `OnTrigger(0x285=645 OtherCardMob, thisCard=candidate, actingCard=param_2, targetCard=null)`。
//   · `OnTrigger(300)` 的载荷只有 **mgr / 触发号300 / thisCard=接收者 / actingCard=攻击者 / targetCard=被宣告目标**。
//     **没有伤害数值、伤害类型、实际掉血、死亡或来源事件对象**：主伤害还没发生（`BroadcastUnitAttacked` 在 `:988`，主伤害 `:999`）。本快照如实不带这些字段，⛔ 不拿后来血量反推。
//   · 结论（接收矩阵）：自然近战攻击的 trigger300 接收者 = **与攻击者同侧的其他在场单位（含该侧督军；不含攻击者本人；原版 `unitsInPlay` 还含残骸/将死占位，只要 IsInPlay）+ 双方手牌里的卡**。
//     手牌卡也真的收 OnTrigger(300)，但 truth 17 条 trigger300 ability 的 abilityContext 全缺省=Play(0)：TruthAbilityGate/IsRightContext 对手牌(Hand10)判 Reject；因此实际结算只在场的同侧其他单位（含督军，及挂在督军身上的 Mob 附魔/授予能力）。
//     **远程攻击不触发 Mob**（走 301）；只有自然攻击宣言的 `BroadcastUnitAttacked` 广播这一支进 trigger300；原版另有 `BattleManager.AddTriggerMob`（BattleAction 80/81 → `ResolveTriggerMob`）可在非攻击场合点名触发一张卡的 Mob，act卡=入参、target=null——本引擎未建模该 action，见 T10 交付说明。
//
// ── 快照字段（全部在入队/触发那一刻定格，供 TruthAbilityGate 与下游执行体）────────────────────────────
//   Origin           触发来路：UnitAttackedBroadcast=自然攻击广播 / TriggerNumberEntry=数值触发口 / DirectReentry=无上下文重入（如 645 再触发一次）/ Unattributed
//   Receiver         原版 thisCard（谁的 Mob ability 被触发）；ReceiverSeat/ReceiverSlot=其归属与落点快照
//   ActingCard       原版 actingCard（自然攻击支 = 攻击者）；ActingSide=其归属快照（不在场也可判）
//   TargetCard       原版 targetCard（自然攻击支 = 被宣告的防守方，可能为督军）；TargetSide=其归属快照
//   AttackType       1=Melee（唯一进 300 的一档）/ 2=Ranged（只进 301）/ 0=未知或非攻击入口
//   Turn / ActivePlayer / ExtraTriggerDepth / AttackerHealthAtTrigger / TargetHealthAtTrigger  触发刻局面读数（只作快照/诊断，不参与本批两行的形状）
//   TruthAbilityGate 入参：TriggerNumber=300, Keyword="mob", OwnerSeat=ReceiverSeat, Slot=ReceiverSlot, ActingCard/TargetCard 及两侧快照如上；CurrentSpiritStone/Faith 不适用（null）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    /// <summary>trigger300 Mob 的来路。原版三条是真来源；DirectReentry/Unattributed 是本引擎对「没有携带攻击上下文的再次触发」的如实标记。</summary>
    public enum MobEvent300Origin
    {
        Unattributed = 0,
        UnitAttackedBroadcast = 1,
        TriggerNumberEntry = 2,
        DirectReentry = 3,
    }

    /// <summary>一次 `OnTrigger(300 Mob)` 机会的只读快照（值在触发/入队那一刻取）。字段语义见文件头。</summary>
    public sealed class MobEvent300Snapshot
    {
        public const int TriggerNumber = 300;
        public const string TriggerName = "Mob";
        public const string KeywordText = "mob";
        public const int UnitAttackTrigger = 50;
        public const int StrikeTrigger = 580;
        public const int OtherCardMobTrigger = 645;
        public const int MobTraitNumber = 920;
        public const int AttackTypeNone = 0;
        public const int AttackTypeMelee = 1;
        public const int AttackTypeRanged = 2;

        public MobEvent300Origin Origin = MobEvent300Origin.Unattributed;
        public UnitState Receiver;
        public int ReceiverSeat = -1;
        public int ReceiverSlot = -1;
        public UnitState ActingCard;
        public int ActingSide = -1;
        public UnitState TargetCard;
        public int TargetSide = -1;
        public int AttackType = AttackTypeNone;
        public int Turn;
        public int ActivePlayer = -1;
        public int ExtraTriggerDepth;
        public int ReceiverHealthAtTrigger = -1;
        public int AttackerHealthAtTrigger = -1;
        public int TargetHealthAtTrigger = -1;

        public bool ReceiverIsAttacker { get { return Receiver != null && ReferenceEquals(Receiver, ActingCard); } }
        public bool IsSameSideAsAttacker { get { return ActingSide >= 0 && ReceiverSeat >= 0 && ActingSide == ReceiverSeat; } }
        public bool IsNaturalMeleeBroadcast { get { return Origin == MobEvent300Origin.UnitAttackedBroadcast && AttackType == AttackTypeMelee; } }

        /// <summary>装配 `TruthAbilityGate.Evaluate(ctx, carrier, ability, trig)` 的第四参。ownerSeat/slot 取结算时的实读值；acting/target 取快照。</summary>
        public TruthAbilityTriggerContext ToTruthTriggerContext(int ownerSeat, int slot)
        {
            return new TruthAbilityTriggerContext
            {
                TriggerNumber = TriggerNumber,
                Keyword = KeywordText,
                OwnerSeat = ownerSeat,
                Slot = slot,
                ActingCard = ActingCard,
                TargetCard = TargetCard,
                ActingSide = ActingSide >= 0 ? (int?)ActingSide : null,
                TargetSide = TargetSide >= 0 ? (int?)TargetSide : null,
                CurrentSpiritStone = null,
                CurrentFaith = null,
            };
        }

        public override string ToString()
        {
            return "Mob300{" + Origin + " attacker=" + (ActingCard != null ? ActingCard.Name : "null") + "#" + ActingSide
                + " target=" + (TargetCard != null ? TargetCard.Name : "null") + "#" + TargetSide
                + " receiver=" + (Receiver != null ? Receiver.Name : "null") + "#" + ReceiverSeat + "@" + ReceiverSlot
                + " attackType=" + AttackType + " turn=" + Turn + "/active=" + ActivePlayer + " extraDepth=" + ExtraTriggerDepth + "}";
        }
    }

    /// <summary>Mob300 广播语义 / 快照装配 / 邻接目标池的只读帮助函数（供任何 Mob 行 owner 复用）。</summary>
    public static class MobEvent300Rules
    {
        public const int TriggerNumber = MobEvent300Snapshot.TriggerNumber;
        public const string Keyword = MobEvent300Snapshot.KeywordText;

        /// <summary>这个单位此刻属于哪一方：先扫棋盘（在场以棋盘为准），离场回落 `OwnerSeat`；都没有 = -1。</summary>
        public static int SeatOf(BattleContext ctx, UnitState u)
        {
            if (u == null) return -1;
            if (ctx != null && ctx.Players != null)
            {
                int n = Math.Min(2, ctx.Players.Length);
                for (int p = 0; p < n; p++)
                {
                    var ps = ctx.Players[p];
                    var b = ps != null ? ps.Board : null;
                    if (b == null) continue;
                    if (ReferenceEquals(ps.Warlord, u)) return p;
                    for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return p;
                }
            }
            return u.OwnerSeat >= 0 ? u.OwnerSeat : -1;
        }

        /// <summary>该单位当前棋盘格号（0..8；督军=4）；不在棋盘 = -1。</summary>
        public static int SlotOf(BattleContext ctx, UnitState u, int seatHint = -1)
        {
            if (ctx == null || ctx.Players == null || u == null) return -1;
            int n = Math.Min(2, ctx.Players.Length);
            for (int p = 0; p < n; p++)
            {
                var ps = ctx.Players[p];
                var b = ps != null ? ps.Board : null;
                if (b == null) continue;
                for (int s = 0; s < b.Length; s++) if (ReferenceEquals(b[s], u)) return s;
                if (ReferenceEquals(ps.Warlord, u)) return BoardSpec.WarlordSlot;
            }
            return -1;
        }

        /// <summary>原版 `ResolveUnitAttacked` 的 Mob 分支闸（不含 abilityContext/truth 形状）：接收者 ≠ 攻击者、同侧、attackType=Melee。仅用于诊断/断言；真实派发仍由引擎 + TruthAbilityGate 决定。</summary>
        public static bool IsEligibleNaturalMeleeReceiver(BattleContext ctx, UnitState receiver, int receiverSeat, UnitState attacker, int attackType)
        {
            if (receiver == null || attacker == null || attackType != MobEvent300Snapshot.AttackTypeMelee) return false;
            if (ReferenceEquals(receiver, attacker)) return false;
            int actingSeat = SeatOf(ctx, attacker);
            int rSeat = receiverSeat >= 0 ? receiverSeat : SeatOf(ctx, receiver);
            return actingSeat >= 0 && rSeat >= 0 && actingSeat == rSeat;
        }

        /// <summary>原版 `:131-136` 广播 645 OtherCardMob 前的闸：接收者 `HasCurrentTrait(mob 920) || HasEnchantment(300)`。本函数只读；引擎既有 645 模拟不由它接线。</summary>
        public static bool HasOtherCardMobBroadcastGate(UnitState receiver)
        {
            if (receiver == null) return false;
            return receiver.HasCurrentTrait(KeywordTable.Mob) || Enchantments.HasMobGate(receiver);
        }

        public static MobEvent300Snapshot CaptureUnitAttacked(BattleContext ctx, UnitState receiver, int receiverSeat, int receiverSlot,
                                                              UnitState attacker, UnitState declaredTarget, int attackType)
        {
            int rSeat = receiverSeat >= 0 ? receiverSeat : SeatOf(ctx, receiver);
            int rSlot = receiverSlot >= 0 ? receiverSlot : SlotOf(ctx, receiver, rSeat);
            return new MobEvent300Snapshot
            {
                Origin = MobEvent300Origin.UnitAttackedBroadcast,
                Receiver = receiver, ReceiverSeat = rSeat, ReceiverSlot = rSlot,
                ActingCard = attacker, ActingSide = SeatOf(ctx, attacker),
                TargetCard = declaredTarget, TargetSide = SeatOf(ctx, declaredTarget),
                AttackType = attackType,
                Turn = ctx != null ? ctx.Turn : 0, ActivePlayer = ctx != null ? ctx.Active : -1,
                ExtraTriggerDepth = ctx != null ? ctx.ExtraTriggerDepth : 0,
                ReceiverHealthAtTrigger = receiver != null ? receiver.Health : -1,
                AttackerHealthAtTrigger = attacker != null ? attacker.Health : -1,
                TargetHealthAtTrigger = declaredTarget != null ? declaredTarget.Health : -1,
            };
        }

        public static MobEvent300Snapshot CaptureTriggerNumber(BattleContext ctx, UnitState receiver, int receiverSeat, int receiverSlot,
                                                                UnitState actingCard, UnitState targetCard)
        {
            int rSeat = receiverSeat >= 0 ? receiverSeat : SeatOf(ctx, receiver);
            int rSlot = receiverSlot >= 0 ? receiverSlot : SlotOf(ctx, receiver, rSeat);
            return new MobEvent300Snapshot
            {
                Origin = MobEvent300Origin.TriggerNumberEntry,
                Receiver = receiver, ReceiverSeat = rSeat, ReceiverSlot = rSlot,
                ActingCard = actingCard, ActingSide = SeatOf(ctx, actingCard),
                TargetCard = targetCard, TargetSide = SeatOf(ctx, targetCard),
                AttackType = MobEvent300Snapshot.AttackTypeNone,
                Turn = ctx != null ? ctx.Turn : 0, ActivePlayer = ctx != null ? ctx.Active : -1,
                ExtraTriggerDepth = ctx != null ? ctx.ExtraTriggerDepth : 0,
                ReceiverHealthAtTrigger = receiver != null ? receiver.Health : -1,
                AttackerHealthAtTrigger = actingCard != null ? actingCard.Health : -1,
                TargetHealthAtTrigger = targetCard != null ? targetCard.Health : -1,
            };
        }

        public static MobEvent300Snapshot CaptureDirectReentry(BattleContext ctx, UnitState receiver, int receiverSeat, int receiverSlot)
        {
            int rSeat = receiverSeat >= 0 ? receiverSeat : SeatOf(ctx, receiver);
            int rSlot = receiverSlot >= 0 ? receiverSlot : SlotOf(ctx, receiver, rSeat);
            return new MobEvent300Snapshot
            {
                Origin = MobEvent300Origin.DirectReentry,
                Receiver = receiver, ReceiverSeat = rSeat, ReceiverSlot = rSlot,
                ActingCard = null, ActingSide = -1, TargetCard = null, TargetSide = -1,
                AttackType = MobEvent300Snapshot.AttackTypeNone,
                Turn = ctx != null ? ctx.Turn : 0, ActivePlayer = ctx != null ? ctx.Active : -1,
                ExtraTriggerDepth = ctx != null ? ctx.ExtraTriggerDepth : 0,
                ReceiverHealthAtTrigger = receiver != null ? receiver.Health : -1,
                AttackerHealthAtTrigger = -1, TargetHealthAtTrigger = -1,
            };
        }

        // ==========================================================================================
        //  邻接目标池（原版 `MinionManager__GetAdjacentUnits.c:18-115` + `AbilityLogic__GetTargets.c:1001-1009` 的 ta100）
        // ==========================================================================================
        /// <summary>
        /// 原版 `MinionManager.GetAdjacentUnits(mm, card)` 的等价枚举（**保留原版 List 次序与对象**）：
        ///   · card 是督军：左翼列表 `[0]`（贴督军格）在前，右翼 `[0]` 在后；某翼为空则没有那一个；不含自己。
        ///   · card 是随从：先**外侧** `list[i+1]`（若有），再**内侧** `i==0 ? 己方督军 : list[i-1]`。
        ///   · 两条 List 不滤死活/残骸/将死：只要还占着列表下标就出现在结果里（过滤交给 TargetCriteriaEval.Matches）。
        /// 本引擎棋盘用稠密序表达 List（`BoardSlots` 文件头：格 0..3 外侧→内侧左翼 4 督军 5..8 内侧→外侧右翼；有洞的自检夹具按非空计数取第 n 个）。
        /// 返回永不 null；载体不在棋盘/归属不明 ⇒ 空表。
        /// </summary>
        public static List<UnitState> AdjacentUnits(BattleContext ctx, UnitState carrier)
        {
            var res = new List<UnitState>(2);
            if (ctx == null || ctx.Players == null || carrier == null) return res;
            int seat = SeatOf(ctx, carrier);
            if (seat < 0 || seat >= ctx.Players.Length) return res;
            var ps = ctx.Players[seat];
            var board = ps != null ? ps.Board : null;
            if (board == null || board.Length < BoardSpec.Size) return res;
            if (!ReferenceEquals(board[BoardSpec.WarlordSlot], carrier) && !ReferenceEquals(ps.Warlord, carrier))
            {
                // 随从
                int slot = -1;
                for (int s = 0; s < board.Length; s++) if (ReferenceEquals(board[s], carrier)) { slot = s; break; }
                if (slot < 0) return res;
                int side = BoardSlots.SideOf(slot);
                if (side == 0) return res;
                int idx = DenseIndexOf(ps, side, carrier);
                if (idx < 0) return res;
                var outer = DenseAt(ps, side, idx + 1);
                if (outer != null) res.Add(outer);
                UnitState inner;
                if (idx == 0) inner = ps.Warlord != null ? ps.Warlord : board[BoardSpec.WarlordSlot];
                else inner = DenseAt(ps, side, idx - 1);
                if (inner != null) res.Add(inner);
                return res;
            }
            // 督军：左翼 [0]、右翼 [0]
            var l0 = DenseAt(ps, BoardSlots.Left, 0);
            if (l0 != null) res.Add(l0);
            var r0 = DenseAt(ps, BoardSlots.Right, 0);
            if (r0 != null) res.Add(r0);
            return res;
        }

        static int DenseIndexOf(PlayerState ps, int side, UnitState u)
        {
            int dense = 0;
            for (int i = 0; i < BoardSpec.SlotsPerSide; i++)
            {
                var x = ps.Board[BoardSlots.SlotOf(side, i)];
                if (ReferenceEquals(x, u)) return dense;
                if (x != null) dense++;
            }
            return -1;
        }

        static UnitState DenseAt(PlayerState ps, int side, int dense)
        {
            if (dense < 0) return null;
            int n = 0;
            for (int i = 0; i < BoardSpec.SlotsPerSide; i++)
            {
                var x = ps.Board[BoardSlots.SlotOf(side, i)];
                if (x == null) continue;
                if (n == dense) return x;
                n++;
            }
            return null;
        }

        /// <summary>
        /// ta100 相邻目标解算（GOF67 `Mob: Give +1 Health to adjacent units` 起用；后续同形 Mob 行可复用）：
        /// 候选池严格 = `AdjacentUnits(carrier)`（原版 GetTargets ta100 直接 `GetAdjacentUnits(bm, thisCard)`），
        /// 按原序逐候选 `TargetCriteriaEval.Matches`（= CheckIfMeetsCriteria.c:407-425 的 ta100 尾判 + 常规 36 格 + conditions），
        /// 失败者剔除、通过者保持原相邻表次序（= GetTargets.c 倒序 Remove 失败项后的输出序）。
        /// 只收 ca30 无 maxTargets 的形状：truth 带 maxTargets/targetSelectMethod/selectFromChooseResolution 时返回 null（⛔ 不猜裁剪）。
        /// 返回 null = 判不了（gap 给原因）；空表 = 没有合格相邻者。
        /// </summary>
        public static List<UnitState> ResolveAdjacentTargets(BattleContext ctx, int owner, UnitState carrier, CardAbilitiesTruth.LogicDto logic,
                                                             UnitState actingCard, out string gap)
        {
            gap = null;
            if (ctx == null || carrier == null || logic == null) { gap = "缺 ctx/carrier/logic"; return null; }
            if (owner < 0 || owner > 1) { gap = "owner 非法(" + owner + ")"; return null; }
            var tc = logic.targetCriteria;
            if (tc == null) { gap = "targetCriteria 为 null"; return null; }
            if (tc.targetsAffected != 100) { gap = "不是 ta100 相邻档（targetsAffected=" + tc.targetsAffected + "）"; return null; }
            if (tc.maxTargets != 0 || tc.targetSelectMethod != 0 || tc.selectFromChooseResolution != 0)
            { gap = "带 maxTargets/targetSelectMethod/selectFromChooseResolution（本帮助函数不裁剪）"; return null; }
            var raw = AdjacentUnits(ctx, carrier);
            if (raw.Count == 0) return raw;
            var set = RuleCore.EnvActingCriteriaFromTruth(tc);
            if (set == null) { gap = "criteria 映射不出 CountSetSpec"; return null; }
            CardDef.ConditionSpec cond = null;
            if (tc.conditionsFilter != 0 || tc.excludeCondition != 0)
                cond = new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = tc.conditionsFilter, Exclude = tc.excludeCondition != 0 };
            var kept = new List<UnitState>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                var u = raw[i];
                if (u == null) continue;
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, u, cond, carrier, null, out g, sideOverride: owner, actingCard: actingCard);
                if (ok == null) { gap = string.IsNullOrEmpty(g) ? "TargetCriteriaEval.Matches 返回 null" : g; return null; }
                if (ok.Value) kept.Add(u);
            }
            return kept;
        }
    }
}
