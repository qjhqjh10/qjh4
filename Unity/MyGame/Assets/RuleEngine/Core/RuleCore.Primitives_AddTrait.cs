// RuleCore.Primitives_AddTrait.cs — M1-06 原语中性化（会话517 · 线E）· addTrait 唯一原语 + Tb 映射 helper
//
// 纯结构搬移：从旧竖切宿主 StructuredAbility_TraitBuff.cs（B04 W2）原样整段迁出（同一 partial 类 RuleCore）。
// 旧名 TbApplyTrait / TbAfterTraitApplied / TbTraitKeyOfNumber / TbIsValuedTrait / TbInternalValue / TbTimingBits /
// TbResolveAdjacentTargetsByCriteria 及常量 TbPerm/TbUntil*/TbSrcPrefix、入参值对象 StructuredTraitBuffRow 全部零改动。
//   · 常量 TbPerm/TbUntilEndOfTurn/TbUntilPlayerTurnStart/TbUntilEnemyTurnStart/TbSrcPrefix ← 原 :106-111（含 :109 注释）
//   · StructuredTraitBuffRow ← 原 :113-123（doc + 类体；TbApplyTrait 入参值对象，新内核也直接构造）
//   · TbTraitKeyOfNumber :226-251 · TbIsValuedTrait :253-257 · TbInternalValue :259-260 · TbTimingBits :262-268（整段 :226-268）
//   · TbResolveAdjacentTargetsByCriteria ← 原 :452-495（doc + 方法体；新内核 AtomEngine/GatedTrait 也调）
//   · 段标题 + TbAfterTraitApplied :540-557 + TbApplyTrait :559-608（整段 :537-608）
// 旧宿主只留指针注释；其白名单表 41 行、形状闸、TbRow/TbCriteriaMatchesRow/TbDefinedEnumNameOfKey/TbKeywordMatchesPlan/
// TbResolveAdjacentTargets/TbResolveTargets/RunStructuredTraitBuffRow/入口/Tw* 光环等旧 lane 逻辑原样不动。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        const int TbPerm = 0;
        const int TbUntilEndOfTurn = 1;
        const int TbUntilPlayerTurnStart = 2;
        // 会话516 buffothers3b：第三档 untilEnemyTurnStart。既有 TempBuff.UntilOpponentNextTurn 位 + 既有 timingBits bit2（=0x04，与 EffectResolver.TimingBitsOfDuration("untilEnemyTurnStart") 同值）⇒ 同 trait 同刻合并键与 EOT/PTS 分开。
        const int TbUntilEnemyTurnStart = 3;
        const string TbSrcPrefix = "B476|";

        /// <summary>B04 W2 一行：truth 形状审计快照 + 所属通道（Tactic=true 战术正文路；Keyword!=null 兵种关键词路；两者皆非 ⇒ 仅数值触发路）。</summary>
        sealed class StructuredTraitBuffRow
        {
            public string CardId;
            public string Name;
            public bool Tactic;
            public string Keyword;
            public int TriggerNumber, Ca, Pa;
            public int TraitNumber, TraitValue, Expiry;
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSelf, KeywordFilter, TraitsFilter, ExcludeTrait, MaxTargets, TargetSelectMethod;
        }

        /// <summary>DefinedTrait 号码 → 本引擎 `_keywords` 规范键（小写，与 KeywordTable.Normalize / legacy give 同字）。本波只列白名单会用到的 13 个。</summary>
        static string TbTraitKeyOfNumber(int traitNumber)
        {
            switch (traitNumber)
            {
                case 70: return "stealth";
                case 80: return "shield";
                case 220: return "bloodthirst";
                case 930: return "concussive";   // 会话495 v6：纯增量补键（原表缺）；TbApplyTrait 按它取规范键。纯存在词，traitValue 0 → 内部层数 1。旧 W2 41 行无 930。
                case 980: return "vanguard";     // 会话495 v6：纯增量补键（原表缺；与 GatedTrait GtTraitKeyOfNumber:166 / KeywordTable.Vanguard 同字）。旧 W2 41 行无 980。
                case 310: return "invulnerable";
                case 390: return "flying";   // 会话499 v13：纯增量补键（原表缺）。flying 是纯存在词（不在 TbIsValuedTrait）⇒等同于 CardDef.Flying / TargetCriteriaEval.TraitNameOf(390) 。
                case 350: return "blast";
                case 460: return "flank";
                case 480: return "vulnerable";
                case 610: return "pack";
                case 975: return "blind";
                case 985: return "camouflage";
                case 1120: return "shuriken";
                case 1160: return "longrange";
                case 1170: return "markerlight";
                case 1240: return "stomp";       // 会话495 v7：纯增量补键（原表缺；与 TargetCriteriaEval.TraitNameOf(1240)="stomp" / KeywordTable.Prefixes "stomp" 同字）。纯存在词，traitValue 0 → 内部层数 1。旧 W2/W7 41+7 行无 1240。
                case 1260: return "huntmark";
                default: return null;
            }
        }

        /// <summary>数值读点（KwValue 有意义）的 trait：truth 侧 traitValue 必为正。其余本波 trait 为纯存在词（原版 traitValue==0，只表达在身上）。</summary>
        static bool TbIsValuedTrait(string traitKey)
        {
            return traitKey == "shuriken" || traitKey == "blast" || traitKey == "vulnerable" || traitKey == "markerlight" || traitKey == "huntmark";
        }

        /// <summary>条目写入 `_keywords`/TraitEffectRecord 的层数：数值词 = 原值；纯存在词（tv==0）= 1 层（既有 AddKeyword 计数模型，见文件头 traitValue 读数）。</summary>
        static int TbInternalValue(int traitValue) { return traitValue > 0 ? traitValue : 1; }

        static int TbTimingBits(int expiry)
        {
            if (expiry == TbUntilEndOfTurn) return 0x01;
            if (expiry == TbUntilPlayerTurnStart) return 0x02;
            if (expiry == TbUntilEnemyTurnStart) return 0x04;   // 会话516：bit2 untilEnemyTurnStart（旧行永不传该值 ⇒ 旧 timingBits 逐字不变）
            return 0;
        }

        /// <summary>🆕 B478：ta100 的**唯一**目标解算（W2 <see cref="TbResolveAdjacentTargets"/> 与 W7 <see cref="TwResolveTargets"/> 共用）。
        /// 候选池 = 双方棋盘（含督军格 4，再去重）+ 督军兜底；逐候选把 **ta=100 原样**交给全局 <see cref="TargetCriteriaEval.Matches"/>：
        /// 常规 36 格（阵营/卡种/includeHero/includeMinions/includeRemnants/关键词…）与相邻尾判 <c>CandidateAdjacentTo</c> 全由那一份判据给出。
        /// 相邻表语义见原版 <c>MinionManager__GetAdjacentUnits.c</c>：载体为督军 ⇒ 两翼各贴督军那格；载体为随从 ⇒ 外侧 i+1 + 内侧 i-1（i==0 时=己方督军）。</summary>
        static List<UnitState> TbResolveAdjacentTargetsByCriteria(BattleContext ctx, int owner, UnitState carrier, CardAbilitiesTruth.CriteriaDto tc, UnitState chosen, string logPrefix)
        {
            if (ctx == null || ctx.Players == null || ctx.Players.Length < 2 || carrier == null) return null;
            if (tc == null) return null;
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { ctx.Log(logPrefix + "：ta100 criteria 映射为空 ⇒ 不结算"); return null; }
            var kept = new List<UnitState>(8);
            var seen = new List<UnitState>(12);
            int[] seats = { owner, 1 - owner };
            bool unable = false; string gap = null;
            for (int si = 0; si < 2 && !unable; si++)
            {
                var ps = ctx.Players[seats[si]];
                var board = ps != null ? ps.Board : null;
                if (board == null) continue;
                for (int s = 0; s < board.Length; s++)
                {
                    var u = board[s];
                    if (u == null || !u.IsAlive || seen.Contains(u)) continue;
                    seen.Add(u);
                    string g;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, u, null, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                    if (ok == null) { unable = true; gap = g; break; }
                    if (ok.Value) kept.Add(u);
                }
            }
            for (int si = 0; si < 2 && !unable; si++)
            {
                var hw = WarlordOfSide(ctx, seats[si]);
                if (hw == null || !hw.IsAlive || seen.Contains(hw)) continue;
                seen.Add(hw);
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, hw, null, carrier, chosen, out g, sideOverride: seats[si], actingCard: null);
                if (ok == null) { unable = true; gap = g; break; }
                if (ok.Value) kept.Add(hw);
            }
            if (unable) { ctx.Log(logPrefix + "：ta100 候选判定不了（" + (gap ?? "null") + "）⇒ 不结算（不半执行）"); return null; }
            StableSortByPlayOrder(kept, u => u.PlayOrder);
            return kept;
        }

        // ==========================================================================================
        //  落状态：原版 CardScript.AddEffect case 3（addTrait）→ 既有 UnitState.ApplyTraitEffect（TraitEffectRecord + _keywords）+ 限时既有 TempBuff
        // ==========================================================================================
        /// <summary>施加后附带信号（同 legacy EffectResolver.ApplyOneGain:12337-12361 的既有口；不改规则读数）。</summary>
        static void TbAfterTraitApplied(BattleContext ctx, UnitState u, string keyword, int owner, bool hadKw)
        {
            EmitStatusApplied(ctx, u, keyword, hadKw);
            if (keyword == "huntmark")
            {
                BroadcastKeywordEvent(ctx, WhenEventKind.GetsHuntMark, u);
                ctx.Tally.AddHuntMark(owner);
            }
            else if (keyword == "markerlight")
            {
                BroadcastKeywordEvent(ctx, WhenEventKind.GetsMarkerlight, u);
            }
            else if (keyword == KeywordTable.Shield)
            {
                BroadcastKeywordEvent(ctx, WhenEventKind.GetsShield, u);
            }
        }

        /// <summary>
        /// 把一行 truth addTrait 落到一个目标：owner = 施放者座位（ca30/ca40 的 thisCard.isPlayer → originalIsPlayer）。
        /// 永久：ApplyTraitEffect(buffType3, timingBits0) 一条记录，同 trait 同刻自动累加（原版 case3 ⑤）。
        /// 限时：ApplyTraitEffect(buffType3, timingBits=bit0/bit1) + AddTempBuff(IsKeyword=true, TraitRec=该记录, Owner=TargetOwner=owner)。
        /// </summary>
        static bool TbApplyTrait(BattleContext ctx, UnitState target, StructuredTraitBuffRow w, int owner, string sourceName, string by, string traitKeyOverride = null)
        {
            if (ctx == null || target == null || target.Card == null || !target.IsAlive || w == null) return false;
            // 会话516：调用方（BuffOthers3）可显式给出规范键（扩展映射 sentry/sniper/fast）；旧调用不传 ⇒ 逐字走 TbTraitKeyOfNumber。
            string keyword = !string.IsNullOrEmpty(traitKeyOverride) ? traitKeyOverride : TbTraitKeyOfNumber(w.TraitNumber);
            if (string.IsNullOrEmpty(keyword)) return false;
            // G CardScript__AddEffect.c:159-170：残骸只收 buffType1+healthChange!=0 或 buffType90；buffType3 对残骸整条不生效。
            if (target.IsRemnant && !target.IsLeavingRemnant)
            {
                ctx.Log(by + "：'" + target.Name + "' 是残骸 —— 原版 CardScript__AddEffect.c:159-170 只放行 buffType90 addTraitRemnant / 带生命增减的 addStats；addTrait(3) 整条不生效");
                return false;
            }
            bool timed = w.Expiry != TbPerm;
            int val = TbInternalValue(w.TraitValue);
            int timingBits = TbTimingBits(w.Expiry);
            bool hadKw = target.KwValue(keyword) > 0;
            // ① 记录账 + 关键词账（既有唯一原语；内部：倒序合并同 trait+timing+非 extrinsic → add → AddKeyword 副作用）。
            var rec = target.ApplyTraitEffect(keyword, val, buffType: UnitState.BuffTypeAddTrait, stackType: -1,
                                              source: sourceName ?? by, extrinsic: false, markOfChaosType: 0, daemonHostType: 0,
                                              timingBits: timingBits, origin: default(UnitState.EffectOrigin), permanent: false);
            if (rec == null) return false;      // AddKeyword 拒收（毒×抗性等）⇒ 不建记录、不登记 TempBuff（原版整支跳过）
            rec.StructuredW2 = true;            // W2 结构化记录标记：原版强制摘词（blind/markerlight/camouflage/stealth 自带回合末/消耗清除）走 UnitState.RemoveAll 时一并收账
            // ② 限时：既有 TempBuff 机器；到期方 = 施放者 originalIsPlayer（OnTurnSetup.c:21-68；B127 校正）。
            if (timed)
            {
                target.AddTempBuff(new UnitState.TempBuff
                {
                    IsKeyword = true,
                    Name = keyword,
                    Value = val,
                    Owner = owner,
                    TargetOwner = owner,                         // +0x33 到期归属方 = 施放者（⛔ 不是持效果方）
                    UntilMyNextTurn = w.Expiry == TbUntilPlayerTurnStart,
                    UntilOpponentNextTurn = w.Expiry == TbUntilEnemyTurnStart,   // 会话516：+0x34（宿敌回合开始撤）；旧两档恒 false ⇒ 逐字原行为
                    Src = TbSrcPrefix + w.CardId,
                    SourceCard = sourceName ?? w.Name,
                    Extrinsic = false,
                    Permanent = false,
                    TraitRec = rec,
                });
            }
            // ③ 既有附带口（展示 StatusApplied / HuntMark·Markerlight 监听广播 / 成就计数）。
            TbAfterTraitApplied(ctx, target, keyword, owner, hadKw);
            return true;
        }

    }
}
