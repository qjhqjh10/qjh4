// B477_SpecialBuff_Assert.cs — 会话477 · B04 W5「buffType 12 enchantment 附魔挂接」Editor 断言
//
// 覆盖 Core/StructuredAbility_SpecialBuff.cs 的 `_structuredSpecialBuffRows` 10 行 / 10 卡（全为战术 ca30 trigger0）：
//   永久 9：AM51 BL75 DA55 EC51 EC38 GOF106 TAU42 UM44 UM113；untilEndOfTurn 1：GOF71。
// 真实入口：全部真 `RuleCore.PlayCard(ctx,0,idx,-1,chosen)`（手牌→CanPlayTactic→扣费→离队→正文队列体→W5 owner→PumpActionQueues）。
//   ta120 行 chosen=null（truth 取施放方督军）；ta30 行 chosen=合成友方部队；老正文选靶合法性若拒绝合成目标以实跑日志为准。
// 每行正例：code OK / 扣 10-cost 费 / 离手 / W5 计数恰 1 且既有全部 owner 计数 0；目标恰好 +1 条 ActiveEnchantment +1 条 ActiveCardEffect：
//   模板 token、模板名、BuffType12、Permanent=false、UntilEndOfTurn==(GOF71)、EnchantmentCardId==旧 EnchantmentsUsed、流水号+1、
//   Trait==""、ActingUnit==null、Source==卡名、ench/eff 互指；目标与全部旁观（友军/敌军/双方督军）属性+关键词+TempBuff 数量不变。
// 边界：同源重复（AM51×2 两条独立记录不改属性）；异源同载体（EC38+UM113 两条模板并存）；永久+限时同载体（AM51+GOF71：回合末只摘 GOF71，
//   AM51 跨敌方回合/下个己方回合保留；目标只准记录数增长，stats/kw/TempBuff 仍逐格等于基线）；模板查不到（照原版 LogWarning 不挂）；selectFromChooseResolution（TAU42：选中督军名下保留 / 无关卡清空）；
//   显式 Enchantments.Remove 两本账同清；未取 bt12 8 行与非 bt12 行不被本 owner 认领；旧 W2 owner ASH42 真 PlayCard 仍归 Trait。
// 漂移：只改内存 truth 副本（InstallFromJson，finally 还原原文）逐项改值/旗标/判据/触发/PPtr/夹带字段 → owner false；还原后10行重新 owned；
//   漂移态 AM51 真 PlayCard 回落旧路（W5 计数 0）。
// 本代理只跑 Roslyn typecheck（运行时0/编辑器0）与 Python 静态自检，**未运行 Unity/Editor/Player/原版**；以主对话实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B477_SpecialBuff_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B477_SpecialBuff_Assert
{
    const string Tag = "[B477SB]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Mat
    {
        public string Id, Name, TemplateId, EffectText, Expiry;
        public long PathId;
        public int Cost, Ta, Friendly, Minions, ChosenArmy, ArmyFilter, KeywordFilter, Select, Melee;
        public bool UntilEnd { get { return Expiry == "end"; } }
        public bool AutoAll { get { return Ta == 120; } }
    }

    // id, name, cost, template token, m_PathID, effectText, expiry(perm|end), ta, friendly, includeMinions, chosenArmy, armyFilter, keywordFilter, selectFromChooseResolution, meleeAttackChange
    static readonly string[][] RawMatrix =
    {
        new[] { "AM51", "Cadia Stands", "4", "44761bc257d1f1243ac5f6058459ede6", "2111494787056346657", "EffectCadiaStands", "perm", "120", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "BL75", "Idolatrous Despoilers", "4", "b15f2dbd58f65b5468f4e0e483cf500a", "-7460075879893859663", "EffectIdolatrous", "perm", "120", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "DA55", "Wages of Retribution", "3", "41642ef512a2dbf42889c51fff3a8aaa", "5500860342435260374", "EffectWagesRetribution", "perm", "120", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "EC51", "Coterie of the Conceited", "4", "e9d68c658708e7149b6ddefa492e7357", "8795495282455636680", "EffectCoetrie", "perm", "120", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "EC38", "Pledge to the Dark Prince", "3", "d0549600681827a42963bd24a46f297a", "-1927601967869394851", "EffectPledge", "perm", "30", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "GOF106", "Power of the Waaagh!", "3", "0094e6b79ffe12e4c8d9fd70beb02b5e", "-7417439527454242714", "EffectPowerWaaagh", "perm", "120", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "GOF71", "Krump da Gitz", "2", "91fed153a7ef8734b89b7892c67201ef", "1721673706669784449", "EffectKrump", "end", "120", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TAU42", "Experimental Drones", "4", "bfd9797b5365aa0429914f12ec4d6df2", "-6317540647689107148", "ExperimentalDronesEffect", "perm", "120", "0", "0", "0", "0", "0", "1", "0" },
        new[] { "UM44", "Armoured Support", "4", "3d012092ba60a2f49acbf766ab556600", "396766327380317720", "EffectArmouredSupport", "perm", "120", "1", "1", "10", "1", "10", "1", "2" },
        new[] { "UM113", "Duty's End", "2", "ed8105674efc55e4185a5c74d5abf844", "2304711816199256642", "EffectDutysEnd", "perm", "30", "0", "0", "0", "0", "0", "0", "0" },
    };
    static Mat[] _rows;
    static Mat[] Rows
    {
        get
        {
            if (_rows != null) return _rows;
            var list = new List<Mat>();
            foreach (var r in RawMatrix)
                list.Add(new Mat
                {
                    Id = r[0], Name = r[1], Cost = int.Parse(r[2]), TemplateId = r[3], PathId = long.Parse(r[4]), EffectText = r[5], Expiry = r[6], Ta = int.Parse(r[7]),
                    Friendly = int.Parse(r[8]), Minions = int.Parse(r[9]), ChosenArmy = int.Parse(r[10]), ArmyFilter = int.Parse(r[11]), KeywordFilter = int.Parse(r[12]), Select = int.Parse(r[13]), Melee = int.Parse(r[14]),
                });
            _rows = list.ToArray();
            return _rows;
        }
    }
    static readonly string[] ExcludedBt12 = { "DA74", "GSC53", "GSC51", "SOR57", "TAU51", "TL47", "UM73", "SAU53" };
    static readonly string[] NotTakenOtherBuffTypes = { "BL37", "BL38", "141c5ed661a9e42bd9a793f0d2a1c682", "BL57", "BL25", "BL21", "EC20", "DA42", "SW46", "SAU27", "ASH42" };

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError(Tag + " FAIL " + name + " | " + detail); }
    }

    static void Try(Action a, string section)
    {
        try { a(); }
        catch (Exception e) { Ok(false, section + ".exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
    }

    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Body(string id, int atk, int rng, int hp, int armour = 0)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng, armour: armour);
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B477SB_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B477SB_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            // 防空牌库疲劳（W2 首跑教训）：两侧各垫 6 张白板，回合推进抽牌不撞空。
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B477SB_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
        }
        ctx.Active = 0;
        return ctx;
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDamageHealWave3ForTest();
        RuleCore.ResetStructuredDamageHealWave4ForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredTraitBuffForTest();
        RuleCore.ResetStructuredActiveDamageForTest();
        RuleCore.ResetStructuredManaHandBuffForTest();
        RuleCore.ResetStructuredSpecialBuffForTest();
    }
    static int SbExec { get { return RuleCore.StructuredSpecialBuffExecutionsForTest; } }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int W4Exec { get { return RuleCore.StructuredDamageHealWave4ExecutionsForTest; } }
    static int ActiveExec { get { return RuleCore.StructuredActiveDamageExecutionsForTest; } }
    static int ManaExec { get { return RuleCore.StructuredManaHandBuffExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static bool OthersZero() { return TraitExec == 0 && TimedExec == 0 && ScbExec == 0 && CostExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && ActiveExec == 0 && ManaExec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0; }
    static bool OnlySb(int n) { return SbExec == n && OthersZero(); }
    static string Counters() { return "w5sb=" + SbExec + " trait=" + TraitExec + " timed=" + TimedExec + " scb=" + ScbExec + " cost=" + CostExec + " dh=" + DhExec + " w3=" + W3Exec + " w4=" + W4Exec + " active=" + ActiveExec + " mana=" + ManaExec + " pilot=" + PilotExec + " draw=" + DrawExec + " tg=" + TgExec; }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    static Dictionary<string, int> KwMap(UnitState u)
    {
        var d = new Dictionary<string, int>(StringComparer.Ordinal);
        if (u == null) return d;
        foreach (var kv in u.Keywords) d[kv.Key] = kv.Value;
        return d;
    }
    static bool KwEq(Dictionary<string, int> a, Dictionary<string, int> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        foreach (var kv in a) { int v; if (!b.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
        return true;
    }

    sealed class Obs
    {
        public string Role; public UnitState U;
        public int Enc, Eff, Temp, Atk, Rng, Arm, Hp, Max; public Dictionary<string, int> Kw;
    }
    static Obs Observ(string role, UnitState u)
    {
        if (u == null) return null;
        var inst = u.Instance;
        return new Obs
        {
            Role = role, U = u,
            Enc = inst != null && inst.ActiveEnchantments != null ? inst.ActiveEnchantments.Count : -1,
            Eff = inst != null && inst.ActiveEffects != null ? inst.ActiveEffects.Count : -1,
            Temp = u.TempBuffs != null ? u.TempBuffs.Count : 0,
            Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, Max = u.MaxHealth, Kw = KwMap(u),
        };
    }
    static Obs[] ObserveAll(params object[] roleUnitPairs)
    {
        var list = new List<Obs>();
        for (int i = 0; i + 1 < roleUnitPairs.Length; i += 2) list.Add(Observ((string)roleUnitPairs[i], (UnitState)roleUnitPairs[i + 1]));
        return list.ToArray();
    }
    /// <summary>目标身上「应新增附魔记录」的用例只准 ActiveEnchantments/ActiveEffects 计数增长；战斗数值、关键词、TempBuff 必须逐格等于基线（B477 首跑教训：目标不能用连记录数一起比的 BaseSame）。</summary>
    static bool StatsKwTempSame(Obs o)
    {
        if (o == null || o.U == null || o.U.Instance == null) return false;
        return (o.U.TempBuffs != null ? o.U.TempBuffs.Count : 0) == o.Temp
            && o.U.Attack == o.Atk && o.U.RangedAttack == o.Rng && o.U.Armor == o.Arm && o.U.Health == o.Hp && o.U.MaxHealth == o.Max
            && KwEq(o.Kw, KwMap(o.U));
    }
    /// <summary>完全未受影响者（旁观/应回基线的目标）：连 ActiveEnchantments/ActiveEffects 记录数也等于基线。</summary>
    static bool BaseSame(Obs o)
    {
        if (o == null || o.U == null || o.U.Instance == null) return false;
        return o.U.Instance.ActiveEnchantments.Count == o.Enc && o.U.Instance.ActiveEffects.Count == o.Eff && StatsKwTempSame(o);
    }
    static bool BystandersSame(Obs[] all)
    {
        if (all == null || all.Length < 2) return false;
        for (int i = 1; i < all.Length; i++) if (!BaseSame(all[i])) return false;
        return true;
    }
    static string ObsDetail(Obs[] all)
    {
        if (all == null) return "[null]";
        var sb = new System.Text.StringBuilder();
        foreach (var o in all)
        {
            if (o == null || o.U == null) { sb.Append(" [null]"); continue; }
            sb.Append(" | " + o.Role + " base(enc=" + o.Enc + ",eff=" + o.Eff + ",tmp=" + o.Temp + ",atk=" + o.Atk + ",rng=" + o.Rng + ",arm=" + o.Arm + ",hp=" + o.Hp + "/" + o.Max + ",kwN=" + o.Kw.Count + ")"
                + " now(enc=" + o.U.Instance.ActiveEnchantments.Count + ",eff=" + o.U.Instance.ActiveEffects.Count + ",tmp=" + (o.U.TempBuffs != null ? o.U.TempBuffs.Count : 0) + ",atk=" + o.U.Attack + ",rng=" + o.U.RangedAttack + ",arm=" + o.U.Armor + ",hp=" + o.U.Health + "/" + o.U.MaxHealth + ",kwN=" + o.U.Keywords.Count + ") baseSame=" + BaseSame(o));
        }
        return sb.ToString();
    }

    /// <summary>新挂上的那一条（追加在尾部，索引 = 基线 Count）逐字段检查：ench/eff 两条 list + 全局流水号 + 不改属性/关键词/TempBuff。</summary>
    static bool CheckAttached(Obs target, int oldUsed, BattleContext ctx, Mat m, out string why)
    {
        why = "";
        if (target == null || target.U == null || target.U.Instance == null) { why = "target null"; return false; }
        var inst = target.U.Instance; var u = target.U;
        if (inst.ActiveEnchantments.Count != target.Enc + 1) { why = "ench count " + inst.ActiveEnchantments.Count + "≠" + (target.Enc + 1); return false; }
        if (inst.ActiveEffects.Count != target.Eff + 1) { why = "eff count " + inst.ActiveEffects.Count + "≠" + (target.Eff + 1); return false; }
        if (u.Attack != target.Atk || u.RangedAttack != target.Rng || u.Armor != target.Arm || u.Health != target.Hp || u.MaxHealth != target.Max || !KwEq(target.Kw, KwMap(u)) || (u.TempBuffs != null ? u.TempBuffs.Count : 0) != target.Temp)
        { why = "stats/kw/temp changed"; return false; }
        var ench = inst.ActiveEnchantments[target.Enc];
        var eff = inst.ActiveEffects[target.Eff];
        if (ench == null || eff == null) { why = "new record null"; return false; }
        if (ench.Card == null || ench.Card.Id != m.TemplateId) { why = "ench.Card.Id=" + (ench.Card == null ? "null" : ench.Card.Id); return false; }
        if (ench.Card.Name != m.Name) { why = "template name=" + ench.Card.Name + "≠" + m.Name; return false; }
        if (ench.SpellType != 0) { why = "ench.SpellType=" + ench.SpellType; return false; }
        if (ench.EnchantmentCardId != oldUsed) { why = "ench id=" + ench.EnchantmentCardId + "≠旧 used " + oldUsed; return false; }
        if (!ReferenceEquals(ench.Effect, eff)) { why = "ench.Effect not eff"; return false; }
        if (!ReferenceEquals(eff.EnchantmentCard, ench.Card)) { why = "eff.EnchantmentCard not template"; return false; }
        if (!ReferenceEquals(eff.Enchantment, ench)) { why = "eff.Enchantment not ench"; return false; }
        if (eff.BuffType != 12) { why = "BuffType=" + eff.BuffType; return false; }
        if (eff.Permanent) { why = "Permanent true"; return false; }
        if (eff.UntilEndOfTurn != m.UntilEnd) { why = "UntilEndOfTurn=" + eff.UntilEndOfTurn + "≠" + m.UntilEnd; return false; }
        if (eff.Source != m.Name) { why = "Source=" + (eff.Source ?? "null"); return false; }
        if (eff.ActingUnit != null) { why = "ActingUnit not null"; return false; }
        if (eff.Trait != "") { why = "Trait=" + (eff.Trait ?? "null"); return false; }
        if (eff.EnchantmentCardId != oldUsed) { why = "eff.EnchantmentCardId=" + eff.EnchantmentCardId + "≠" + oldUsed; return false; }
        if (ctx.EnchantmentsUsed != oldUsed + 1) { why = "ctx.EnchantmentsUsed=" + ctx.EnchantmentsUsed + "≠" + (oldUsed + 1); return false; }
        int wantPending = m.UntilEnd ? 1 : 0;
        int pending = RuleCore.StructuredSpecialBuffPendingUntilEndForTest(u);
        if (pending != wantPending) { why = "pendingUntilEnd=" + pending + "≠" + wantPending; return false; }
        return true;
    }

    static int AddAndPlay(BattleContext ctx, List<CardDef> pool, string id, UnitState chosen, out CardDef card, out CardInstance inst)
    {
        var ps = ctx.Players[0];
        card = Get(pool, id); inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int idx = ps.Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, chosen);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static bool Paid(BattleContext ctx, CardDef card, CardInstance inst, int code, int energyBefore = 10)
    {
        var ps = ctx.Players[0];
        return code == RuleCodes.OK && card != null && inst != null && ps.Energy == energyBefore - card.Cost && !ps.Hand.Contains(inst);
    }

    // ==================================================================
    //  DATA：池/真值/模板/白名单逐行一致
    // ==================================================================
    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        Ok(!string.IsNullOrEmpty(originalTruth), "DATA.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
        Ok(Rows.Length == 10 && RuleCore.StructuredSpecialBuffCountForTest == 10, "DATA.whitelist.count10", "rows=" + Rows.Length + " owner=" + RuleCore.StructuredSpecialBuffCountForTest);
        string ids = string.Join(",", RuleCore.StructuredSpecialBuffIdsForTest());
        Ok(ids == "AM51,BL75,DA55,EC51,EC38,GOF106,GOF71,TAU42,UM44,UM113", "DATA.whitelist.ids.exactOrder", ids);
        var ctx0 = Ctx(pool, 477);
        foreach (var m in Rows)
        {
            var card = Get(pool, m.Id);
            bool owned = card != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(card);
            bool auto = card != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(card, null);
            bool body = card != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(card, null);
            string token = RuleCore.StructuredSpecialBuffTemplateIdForTest(m.Id);
            var tmpl = ctx0.FindEnchantmentTemplate(token);
            bool ok = owned && auto == m.AutoAll && body && token == m.TemplateId && tmpl != null && tmpl.Id == m.TemplateId && tmpl.Name == m.Name && tmpl.SpellType == 0 && card.Cost == m.Cost;
            Ok(ok, "DATA." + m.Id + ".shape_template", "owned=" + owned + " autoAll=" + auto + " body=" + body + " token=" + token + " tmpl=" + (tmpl == null ? "null" : tmpl.Name + "/spellType" + tmpl.SpellType) + " cost=" + (card == null ? -1 : card.Cost));
        }
        Ok(ctx0.EnchantmentsUsed == 0, "DATA.ctx.freshEnchantmentsUsed0", "used=" + ctx0.EnchantmentsUsed);
    }

    // ==================================================================
    //  正例：每行一卡，真 RuleCore.PlayCard → 正文队列体 → W5 owner
    // ==================================================================
    static void Positive(List<CardDef> pool, Mat m)
    {
        ResetCounters();
        bool friendlyTarget = m.Ta == 30;
        var ctx = Ctx(pool, 1500 + Array.IndexOf(Rows, m));
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var tgt = friendlyTarget ? PlaceReady(ctx, 0, 2, Body("B477SB_" + m.Id + "_TGT", 4, 2, 20)) : ps.Warlord;
        var ally = PlaceReady(ctx, 0, 3, Body("B477SB_" + m.Id + "_ALLY", 5, 2, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B477SB_" + m.Id + "_FOE", 3, 6, 20));
        if (tgt == null || ally == null || foe == null) { Ok(false, "POS." + m.Id + ".fixture", "PlaceReady null"); return; }
        var all = friendlyTarget
            ? ObserveAll("target", tgt, "ally", ally, "foe", foe, "ownW", ps.Warlord, "foeW", os.Warlord)
            : ObserveAll("targetOwnWarlord", tgt, "ally", ally, "foe", foe, "foeW", os.Warlord);
        int oldUsed = ctx.EnchantmentsUsed;
        CardDef card; CardInstance inst;
        int code = AddAndPlay(ctx, pool, m.Id, friendlyTarget ? tgt : null, out card, out inst);
        bool paid = Paid(ctx, card, inst, code);
        string why; bool attached = CheckAttached(all[0], oldUsed, ctx, m, out why);
        bool bystanders = BystandersSame(all);
        bool only = OnlySb(1);
        bool ok = paid && attached && bystanders && only;
        string detail = "code=" + code + " paid=" + paid + " energy=" + ps.Energy + " used=" + ctx.EnchantmentsUsed + " attach=" + attached + (why == "" ? "" : "(" + why + ")") + " bystanders=" + bystanders + " counters[" + Counters() + "]" + ObsDetail(all);
        if (ok)
        {
            // 翻牌自证：只有目标身上多挂在两条真表里；既有结构化 owner 全 0。
            Covered.Add(m.Id);
            Ok(true, "POS." + m.Id + ".PlayCard.attaches." + m.Expiry, "hit=" + attached + " used=" + oldUsed + "->" + ctx.EnchantmentsUsed + " " + Counters());
        }
        else Ok(false, "POS." + m.Id + ".PlayCard.attaches." + m.Expiry, detail);
    }

    // ==================================================================
    //  边界
    // ==================================================================
    static void BoundarySameSourceRepeat(List<CardDef> pool)
    {
        ResetCounters();
        var m = Rows[0]; // AM51
        var ctx = Ctx(pool, 1601); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B477SB_REP_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B477SB_REP_FOE", 4, 4, 20));
        var all = ObserveAll("ownW", ps.Warlord, "ally", ally, "foe", foe, "foeW", os.Warlord);
        int oldUsed = ctx.EnchantmentsUsed;
        CardDef c1, c2; CardInstance i1, i2;
        int eBefore = ps.Energy;
        int code1 = AddAndPlay(ctx, pool, "AM51", null, out c1, out i1);
        bool paid1 = Paid(ctx, c1, i1, code1, eBefore);
        eBefore = ps.Energy;
        int code2 = AddAndPlay(ctx, pool, "AM51", null, out c2, out i2);
        bool paid2 = Paid(ctx, c2, i2, code2, eBefore);
        var w = ps.Warlord.Instance;
        bool counts = w.ActiveEnchantments.Count == oldUsed + 2 && w.ActiveEffects.Count == oldUsed + 2 && ctx.EnchantmentsUsed == oldUsed + 2;
        bool records = w.ActiveEnchantments.Count >= 2 && w.ActiveEffects.Count >= 2
            && w.ActiveEnchantments[oldUsed].EnchantmentCardId == oldUsed && w.ActiveEnchantments[oldUsed + 1].EnchantmentCardId == oldUsed + 1
            && w.ActiveEffects[oldUsed].EnchantmentCardId == oldUsed && w.ActiveEffects[oldUsed + 1].EnchantmentCardId == oldUsed + 1
            && !ReferenceEquals(w.ActiveEffects[oldUsed], w.ActiveEffects[oldUsed + 1]) && !ReferenceEquals(w.ActiveEnchantments[oldUsed], w.ActiveEnchantments[oldUsed + 1])
            && w.ActiveEffects[oldUsed].UntilEndOfTurn == false && w.ActiveEffects[oldUsed + 1].UntilEndOfTurn == false
            && w.ActiveEffects[oldUsed].BuffType == 12 && w.ActiveEffects[oldUsed + 1].BuffType == 12
            && w.ActiveEnchantments[oldUsed].Card.Id == m.TemplateId && w.ActiveEnchantments[oldUsed + 1].Card.Id == m.TemplateId;
        bool baseOk = StatsKwTempSame(all[0]) && BystandersSame(all);
        bool ok = paid1 && paid2 && counts && records && baseOk && OnlySb(2);
        Ok(ok, "EDGE.sameSourceRepeat.AM51x2.twoIndependentRecords.noStatChange", "paid=" + paid1 + "/" + paid2 + " enc=" + w.ActiveEnchantments.Count + " eff=" + w.ActiveEffects.Count + " used=" + ctx.EnchantmentsUsed + " records=" + records + " base=" + baseOk + " " + Counters() + ObsDetail(all));
        if (ok) Covered.Add("AM51");
    }

    static void BoundaryDifferentSources(List<CardDef> pool)
    {
        ResetCounters();
        var m1 = Rows[4]; var m2 = Rows[9]; // EC38, UM113
        var ctx = Ctx(pool, 1602); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var tgt = PlaceReady(ctx, 0, 2, Body("B477SB_DIFF_TGT", 4, 1, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("B477SB_DIFF_ALLY", 5, 2, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B477SB_DIFF_FOE", 3, 6, 20));
        var all = ObserveAll("target", tgt, "ownW", ps.Warlord, "ally", ally, "foe", foe, "foeW", os.Warlord);
        int oldUsed = ctx.EnchantmentsUsed;
        CardDef c1, c2; CardInstance i1, i2;
        int eBefore = ps.Energy;
        int code1 = AddAndPlay(ctx, pool, "EC38", tgt, out c1, out i1); bool paid1 = Paid(ctx, c1, i1, code1, eBefore);
        eBefore = ps.Energy;
        int code2 = AddAndPlay(ctx, pool, "UM113", tgt, out c2, out i2); bool paid2 = Paid(ctx, c2, i2, code2, eBefore);
        var inst = tgt.Instance;
        bool counts = inst.ActiveEnchantments.Count == oldUsed + 2 && inst.ActiveEffects.Count == oldUsed + 2 && ctx.EnchantmentsUsed == oldUsed + 2;
        bool records = counts
            && inst.ActiveEnchantments[oldUsed].Card.Id == m1.TemplateId && inst.ActiveEnchantments[oldUsed + 1].Card.Id == m2.TemplateId
            && inst.ActiveEffects[oldUsed].EnchantmentCard != null && inst.ActiveEffects[oldUsed].EnchantmentCard.Id == m1.TemplateId
            && inst.ActiveEffects[oldUsed + 1].EnchantmentCard != null && inst.ActiveEffects[oldUsed + 1].EnchantmentCard.Id == m2.TemplateId
            && inst.ActiveEffects[oldUsed].Source == "Pledge to the Dark Prince" && inst.ActiveEffects[oldUsed + 1].Source == "Duty's End"
            && !inst.ActiveEffects[oldUsed].UntilEndOfTurn && !inst.ActiveEffects[oldUsed + 1].UntilEndOfTurn
            && inst.ActiveEnchantments[oldUsed].EnchantmentCardId == oldUsed && inst.ActiveEnchantments[oldUsed + 1].EnchantmentCardId == oldUsed + 1;
        bool baseOk = StatsKwTempSame(all[0]) && BystandersSame(all);
        bool ok = paid1 && paid2 && counts && records && baseOk && OnlySb(2);
        Ok(ok, "EDGE.differentSources.EC38plusUM113.sameTroop.twoTemplates", "paid=" + paid1 + "/" + paid2 + " enc=" + inst.ActiveEnchantments.Count + " eff=" + inst.ActiveEffects.Count + " records=" + records + " base=" + baseOk + " " + Counters() + ObsDetail(all));
        if (ok) { Covered.Add("EC38"); Covered.Add("UM113"); }
    }

    static void BoundaryPermanentPlusTimedAndExpiry(List<CardDef> pool)
    {
        ResetCounters();
        var mPerm = Rows[0]; var mEnd = Rows[6]; // AM51, GOF71
        var ctx = Ctx(pool, 1603); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B477SB_MIX_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B477SB_MIX_FOE", 4, 4, 20));
        var all = ObserveAll("ownW", ps.Warlord, "ally", ally, "foe", foe, "foeW", os.Warlord);
        int oldUsed = ctx.EnchantmentsUsed;
        CardDef c1, c2; CardInstance i1, i2;
        int eBefore = ps.Energy;
        int code1 = AddAndPlay(ctx, pool, "AM51", null, out c1, out i1); bool paid1 = Paid(ctx, c1, i1, code1, eBefore);
        eBefore = ps.Energy;
        int code2 = AddAndPlay(ctx, pool, "GOF71", null, out c2, out i2); bool paid2 = Paid(ctx, c2, i2, code2, eBefore);
        var w = ps.Warlord.Instance;
        bool both = w.ActiveEnchantments.Count == oldUsed + 2 && w.ActiveEffects.Count == oldUsed + 2 && ctx.EnchantmentsUsed == oldUsed + 2
            && w.ActiveEffects[oldUsed].EnchantmentCard.Id == mPerm.TemplateId && w.ActiveEffects[oldUsed].UntilEndOfTurn == false
            && w.ActiveEffects[oldUsed + 1].EnchantmentCard.Id == mEnd.TemplateId && w.ActiveEffects[oldUsed + 1].UntilEndOfTurn == true
            && RuleCore.StructuredSpecialBuffPendingUntilEndForTest(ps.Warlord) == 1;
        bool beforeStats = StatsKwTempSame(all[0]) && BystandersSame(all) && paid1 && paid2;
        EndAndPump(ctx); // P0 回合末：action61 → EnqueueEndOfTurnEffectRemovals → W5 只入队 UntilEndOfTurn=true 的 GOF71；引擎 EndTurn 把 Active 翻到 1（P1）
        bool afterEnd = ctx.Active == 1 && ctx.EnchantmentsUsed == oldUsed + 2
            && w.ActiveEnchantments.Count == oldUsed + 1 && w.ActiveEffects.Count == oldUsed + 1
            && w.ActiveEnchantments[oldUsed].EnchantmentCardId == oldUsed && w.ActiveEnchantments[oldUsed].Card.Id == mPerm.TemplateId
            && w.ActiveEffects[oldUsed].EnchantmentCardId == oldUsed && w.ActiveEffects[oldUsed].EnchantmentCard != null && w.ActiveEffects[oldUsed].EnchantmentCard.Id == mPerm.TemplateId
            && w.ActiveEffects[oldUsed].UntilEndOfTurn == false
            && RuleCore.StructuredSpecialBuffPendingUntilEndForTest(ps.Warlord) == 0;
        bool afterStats = StatsKwTempSame(all[0]) && BystandersSame(all);
        BeginAndPump(ctx); // P1（敌方）回合开始：引擎 BeginTurn 处理当前 Active=1，不翻 Active；GOF71 已在上个回合末摘掉，AM51 仍留
        bool atEnemyStart = ctx.Active == 1 && ctx.EnchantmentsUsed == oldUsed + 2
            && w.ActiveEnchantments.Count == oldUsed + 1 && w.ActiveEffects.Count == oldUsed + 1
            && w.ActiveEnchantments[oldUsed].Card.Id == mPerm.TemplateId && w.ActiveEffects[oldUsed].EnchantmentCard.Id == mPerm.TemplateId && w.ActiveEffects[oldUsed].UntilEndOfTurn == false
            && RuleCore.StructuredSpecialBuffPendingUntilEndForTest(ps.Warlord) == 0;
        EndAndPump(ctx); // P1 回合末：永久 AM51 不受影响；Active 翻回 0（P0）
        bool afterEnemyEnd = ctx.Active == 0 && w.ActiveEnchantments.Count == oldUsed + 1 && w.ActiveEffects.Count == oldUsed + 1 && w.ActiveEnchantments[oldUsed].Card.Id == mPerm.TemplateId && w.ActiveEffects[oldUsed].UntilEndOfTurn == false && StatsKwTempSame(all[0]) && BystandersSame(all);
        BeginAndPump(ctx); // P0 下个回合开始：仍在
        bool nextOwn = ctx.Active == 0 && w.ActiveEnchantments.Count == oldUsed + 1 && w.ActiveEffects.Count == oldUsed + 1 && w.ActiveEnchantments[oldUsed].EnchantmentCardId == oldUsed && w.ActiveEffects[oldUsed].EnchantmentCardId == oldUsed && w.ActiveEnchantments[oldUsed].Card.Id == mPerm.TemplateId && w.ActiveEffects[oldUsed].UntilEndOfTurn == false;
        bool ok = both && beforeStats && afterEnd && afterStats && atEnemyStart && afterEnemyEnd && nextOwn && OnlySb(2);
        Ok(ok, "EDGE.permanentPlusTimed.AM51stays.GOF71expiresAtOwnEndTurn", "both=" + both + " paid=" + paid1 + "/" + paid2 + " afterEnd(" + afterEnd + ") afterStats=" + afterStats + " active=" + ctx.Active + " atEnemyStart=" + atEnemyStart + " afterEnemyEnd=" + afterEnemyEnd + " nextOwn=" + nextOwn + " enc=" + w.ActiveEnchantments.Count + " eff=" + w.ActiveEffects.Count + " used=" + ctx.EnchantmentsUsed + " " + Counters() + ObsDetail(all));
        if (ok) { Covered.Add("AM51"); Covered.Add("GOF71"); }
    }

    static void BoundaryTemplateMissing(List<CardDef> pool)
    {
        ResetCounters();
        var m = Rows[0]; // AM51
        var ctx = Ctx(pool, 1604); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("B477SB_MISS_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B477SB_MISS_FOE", 4, 4, 20));
        var all = ObserveAll("ownW", ps.Warlord, "ally", ally, "foe", foe, "foeW", os.Warlord);
        int oldUsed = ctx.EnchantmentsUsed;
        ctx.EnsureEnchantmentTemplates();
        var saved = ctx.EnchantmentTemplates;
        bool removedOne = false;
        try
        {
            var filtered = new List<CardDef>();
            for (int i = 0; i < saved.Count; i++) { if (saved[i] != null && saved[i].Id == m.TemplateId) { removedOne = true; continue; } filtered.Add(saved[i]); }
            ctx.EnchantmentTemplates = filtered;
            CardDef card; CardInstance inst;
            int code = AddAndPlay(ctx, pool, m.Id, null, out card, out inst);
            bool paid = Paid(ctx, card, inst, code);
            bool untouched = BaseSame(all[0]) && BystandersSame(all) && ctx.EnchantmentsUsed == oldUsed;
            bool ok = removedOne && paid && untouched && OnlySb(1);
            Ok(ok, "EDGE.templateMissing.AddEnchantment.c25.warnAndAttachNothing", "removedFromTemplates=" + removedOne + " code=" + code + " paid=" + paid + " untouched=" + untouched + " used=" + ctx.EnchantmentsUsed + " " + Counters() + ObsDetail(all));
            if (ok) Covered.Add("AM51");
        }
        finally { ctx.EnchantmentTemplates = saved; }
    }

    static void BoundarySelectFromChooseResolution(List<CardDef> pool)
    {
        // A：cardChosenInSelection = 施放方督军本人 ⇒ ta120 候选池 [督军] 过筛选后保留，旗标清空，附魔挂上。
        ResetCounters();
        var m = Rows[7]; // TAU42
        var ctx = Ctx(pool, 1605); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var all = ObserveAll("ownW", ps.Warlord, "foeW", os.Warlord);
        int oldUsed = ctx.EnchantmentsUsed;
        ctx.CardChosenInSelection = ps.Warlord.Card;
        CardDef card; CardInstance inst;
        int code = AddAndPlay(ctx, pool, "TAU42", null, out card, out inst);
        bool paid = Paid(ctx, card, inst, code);
        string why; bool att = CheckAttached(all[0], oldUsed, ctx, m, out why);
        bool okA = paid && att && ctx.CardChosenInSelection == null && BystandersSame(all) && OnlySb(1);
        Ok(okA, "EDGE.selectFromChooseResolution.TAU42.chosenHero.keepsAndClears", "code=" + code + " paid=" + paid + " attached=" + att + (why == "" ? "" : "(" + why + ")") + " flagCleared=" + (ctx.CardChosenInSelection == null) + " " + Counters() + ObsDetail(all));
        if (okA) Covered.Add("TAU42");

        // B：cardChosenInSelection = 无关卡 ⇒ 督军被筛掉、池空、旗标清空、0 目标（原版 GetTargets:1101-1140）。
        ResetCounters();
        var ctxB = Ctx(pool, 1606); var psB = ctxB.Players[0]; var osB = ctxB.Players[1];
        var allB = ObserveAll("ownW", psB.Warlord, "foeW", osB.Warlord);
        int oldUsedB = ctxB.EnchantmentsUsed;
        ctxB.CardChosenInSelection = Body("B477SB_UNRELATED_CHOSEN", 1, 1, 1);
        CardDef cardB; CardInstance instB;
        int codeB = AddAndPlay(ctxB, pool, "TAU42", null, out cardB, out instB);
        bool paidB = Paid(ctxB, cardB, instB, codeB);
        bool okB = paidB && BaseSame(allB[0]) && BystandersSame(allB) && ctxB.EnchantmentsUsed == oldUsedB && ctxB.CardChosenInSelection == null && OnlySb(1);
        Ok(okB, "EDGE.selectFromChooseResolution.TAU42.unrelatedChosen.emptiesPool.noAttach", "code=" + codeB + " paid=" + paidB + " used=" + ctxB.EnchantmentsUsed + " flagCleared=" + (ctxB.CardChosenInSelection == null) + " " + Counters() + ObsDetail(allB));
    }

    static void BoundaryExplicitRemove(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1607); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var tgt = PlaceReady(ctx, 0, 2, Body("B477SB_REM_TGT", 4, 1, 20));
        var all = ObserveAll("target", tgt, "ownW", ps.Warlord, "foeW", os.Warlord);
        int oldUsed = ctx.EnchantmentsUsed;
        CardDef card; CardInstance inst;
        int code = AddAndPlay(ctx, pool, "EC38", tgt, out card, out inst);
        bool paid = Paid(ctx, card, inst, code);
        bool attached = tgt.Instance.ActiveEnchantments.Count == oldUsed + 1 && tgt.Instance.ActiveEffects.Count == oldUsed + 1;
        var eff = tgt.Instance.ActiveEffects[oldUsed];
        bool removed = attached && Enchantments.Remove(ctx, tgt.Instance, eff);
        bool cleared = BaseSame(all[0]) && BystandersSame(all) && ctx.EnchantmentsUsed == oldUsed + 1;
        bool only = OnlySb(1);
        bool ok = paid && attached && removed && cleared && only;
        Ok(ok, "EDGE.explicitRemove.EC38.bothListsCleared.usedCounterKept", "paid=" + paid + " attached=" + attached + " removed=" + removed + " cleared=" + cleared + " used=" + ctx.EnchantmentsUsed + " " + Counters() + ObsDetail(all));
        if (ok) Covered.Add("EC38");
    }

    // ==================================================================
    //  负例 / 旧 owner 回归
    // ==================================================================
    static void SectionNegativesAndRegression(List<CardDef> pool)
    {
        int exHit = 0; var exD = new System.Text.StringBuilder();
        foreach (var id in ExcludedBt12)
        {
            var c = Get(pool, id);
            bool bad = c != null && (RuleCore.StructuredSpecialBuffOwnsTacticForTest(c) || RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(c, null) || RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(c, null));
            if (bad) exHit++;
            exD.Append(id + ":" + (bad ? "OWNED!" : "notOwned") + " ");
        }
        Ok(exHit == 0, "NEG.excludedBt12.8rows.notOwned", exD.ToString());
        int otherHit = 0; var otherD = new System.Text.StringBuilder();
        foreach (var id in NotTakenOtherBuffTypes)
        {
            var c = Get(pool, id);
            bool bad = c != null && (RuleCore.StructuredSpecialBuffOwnsTacticForTest(c) || RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(c, null) || RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(c, null));
            if (bad) otherHit++;
            if (c == null) otherD.Append(id + ":MISSING ");
            else if (bad) otherD.Append(id + ":OWNED! ");
        }
        Ok(otherHit == 0, "NEG.otherBuffTypesAndW2Row.notOwned", "ids=" + NotTakenOtherBuffTypes.Length + " bad=" + otherHit + " " + otherD.ToString());

        // 旧 W2 owner 真入口仍工作：ASH42 Dance of Death（buffType3 trait shuriken）真 PlayCard → TraitExec==1，W5==0。
        ResetCounters();
        var ctx = Ctx(pool, 1608); var ps = ctx.Players[0];
        var tgt = PlaceReady(ctx, 0, 2, Body("B477SB_REG_ASH42_TGT", 4, 2, 20));
        CardDef card; CardInstance inst;
        int code = AddAndPlay(ctx, pool, "ASH42", tgt, out card, out inst);
        bool paid = Paid(ctx, card, inst, code);
        bool ok = paid && TraitExec == 1 && SbExec == 0 && TimedExec == 0 && ScbExec == 0 && CostExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && ActiveExec == 0 && ManaExec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0;
        Ok(ok, "REG.W2.ASH42.realPlay.stillTraitOwner.notW5", "code=" + code + " paid=" + paid + " " + Counters());
    }

    // ==================================================================
    //  漂移：只改内存 truth 副本；owner 必须 false；finally 还原
    // ==================================================================
    static string ReplaceInCard(string json, string id, string find, string replace)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(find)) return null;
        string key = "{\"id\":\"" + id + "\"";
        int start = json.IndexOf(key, StringComparison.Ordinal);
        if (start < 0) return null;
        int end = json.IndexOf("{\"id\":\"", start + key.Length, StringComparison.Ordinal);
        if (end < 0) end = json.Length;
        int k = json.IndexOf(find, start, end - start, StringComparison.Ordinal);
        if (k < 0 || k + find.Length > end) return null;
        return json.Substring(0, k) + replace + json.Substring(k + find.Length);
    }

    static bool DriftRejected(List<CardDef> pool, string original, string id, string find, string replace, string label, out string detail)
    {
        detail = "";
        string mutated = ReplaceInCard(original, id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { detail = "fixture mutation not found: " + find; return false; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, id);
            bool owned = card != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(card);
            bool auto = card != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(card, null);
            bool body = card != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(card, null);
            detail = "installed=" + installed + " owned=" + owned + " auto=" + auto + " body=" + body + " label=" + label;
            return installed && card != null && !owned && !auto && !body;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void D(List<CardDef> pool, string original, string id, string find, string replace, string label, string name)
    {
        string d;
        Ok(DriftRejected(pool, original, id, find, replace, label, out d), "DRIFT." + id + "." + name, d);
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        D(pool, original, "AM51", "\"m_PathID\":2111494787056346657", "\"m_PathID\":2111494787056346658", "pathId+1", "pathIdChanged");
        D(pool, original, "AM51", "\"buffType\":12", "\"buffType\":3", "buffType12->3", "buffTypeChanged");
        D(pool, original, "AM51", "\"EffectCadiaStands\"", "\"EffectOther\"", "effectText", "effectTextChanged");
        D(pool, original, "AM51", "\"buffType\":12", "\"untilEndOfTurn\":1,\"buffType\":12", "perm + untilEnd", "untilEndAdded");
        D(pool, original, "AM51", "\"targetsAffected\":120", "\"targetsAffected\":30", "ta120->30", "criteriaTaChanged");
        D(pool, original, "AM51", "\"buffType\":12", "\"extrinsic\":1,\"buffType\":12", "extrinsic", "extrinsicAdded");
        D(pool, original, "AM51", "\"buffType\":12", "\"permanentBuff\":1,\"buffType\":12", "permanentBuff", "permanentAdded");
        D(pool, original, "AM51", "\"buffType\":12", "\"meleeAttackValueOptions\":50,\"buffType\":12", "melee valueOptions", "valueOptionsAdded");
        D(pool, original, "BL75", "\"buffType\":12", "\"buffType\":15", "buffType12->15", "buffTypeChanged");
        D(pool, original, "BL75", "\"buffType\":12,\"enchantment\"", "\"buffType\":12,\"meleeAttackChange\":2,\"enchantment\"", "stray melee", "meleeAdded");
        D(pool, original, "EC51", "\"buffType\":12", "\"trait\":80,\"buffType\":12", "trait sibling", "traitAdded");
        D(pool, original, "EC38", "\"chosenAbility\":30", "\"chosenAbility\":30,\"manaBuff\":{\"manaAmount\":1}", "manaBuff sibling at logic level", "manaAdded");
        D(pool, original, "EC38", "\"chosenAbility\":30", "\"chosenAbility\":40", "ca30->40", "caChanged");
        D(pool, original, "EC38", "\"chosenAbility\":30,\"targetCriteria\":{\"targetsAffected\":30}", "\"chosenAbility\":30,\"targetCriteria\":{\"targetsAffected\":120}", "ta30->120", "criteriaTaChanged");
        D(pool, original, "GOF106", "\"buffType\":12", "\"untilEndOfTurn\":1,\"buffType\":12", "perm + untilEnd", "untilEndAdded");
        D(pool, original, "GOF106", "\"chosenAbility\":30", "\"playersAffected\":10,\"chosenAbility\":30", "playersAffected", "paChanged");
        D(pool, original, "GOF71", "\"untilEndOfTurn\":1,\"buffType\":12", "\"buffType\":12", "timed -> perm", "untilEndDropped");
        D(pool, original, "GOF71", "\"untilEndOfTurn\":1", "\"untilEndOfTurn\":2", "untilEnd value 1->2", "untilEndValueChanged");
        D(pool, original, "GOF71", "\"untilEndOfTurn\":1", "\"untilEndOfTurn\":1,\"untilPlayerTurnStart\":1", "extra untilStart", "untilPlayerStartAdded");
        D(pool, original, "TAU42", "\"targetsAffected\":120,\"selectFromChooseResolution\":1", "\"targetsAffected\":120", "select flag dropped", "selectFlagDropped");
        D(pool, original, "TAU42", "\"targetsAffected\":120,\"selectFromChooseResolution\":1", "\"targetsAffected\":30,\"selectFromChooseResolution\":1", "ta120->30", "criteriaTaChanged");
        D(pool, original, "UM44", "\"meleeAttackChange\":2,\"enchantment\"", "\"meleeAttackChange\":0,\"enchantment\"", "melee 2->0", "meleeZeroed");
        D(pool, original, "UM44", "\"meleeAttackChange\":2,\"enchantment\"", "\"meleeAttackChange\":3,\"enchantment\"", "melee 2->3", "meleeChanged");
        D(pool, original, "UM44", "\"keywordFilter\":10", "\"keywordFilter\":0", "keywordFilter 10->0", "keywordFilterZeroed");
        D(pool, original, "UM44", "\"selectFromChooseResolution\":1", "\"selectFromChooseResolution\":0", "select flag 1->0", "selectFlagZeroed");
        D(pool, original, "UM113", "\"buffType\":12", "\"buffType\":16", "buffType12->16", "buffTypeChanged");
        D(pool, original, "UM113", "\"trigger\":0,\"logic\"", "\"trigger\":80,\"logic\"", "trigger0->80", "triggerChanged");
        D(pool, original, "DA55", "\"targetsAffected\":120", "\"targetsAffected\":10", "ta120->10", "criteriaTaChanged");
        D(pool, original, "EC51", "\"m_PathID\":8795495282455636680", "\"m_PathID\":8795495282455636681", "pathId+1", "pathIdChanged");

        // 还原后：白名单 10 行重新全部 owned。
        int back = 0;
        foreach (var r in Rows) { var c = Get(pool, r.Id); if (c != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(c)) back++; }
        Ok(back == 10, "DRIFT.restored.all10RowsOwnedAgain", "owned=" + back);

        // 漂移态真入口回落旧路：AM51 改 enchantment PPtr（仍是一张合法可打的旧正文战术卡 Cadia Stands）⇒ 非本 owner；真 PlayCard 仍过旧路消耗手牌/费用，W5 计数 0（旧路结果不归本波判定）。
        ResetCounters();
        string mutated = ReplaceInCard(original, "AM51", "\"m_PathID\":2111494787056346657", "\"m_PathID\":2111494787056346658");
        bool fixture = !string.IsNullOrEmpty(mutated) && mutated != original;
        try
        {
            bool installed = fixture && CardAbilitiesTruth.InstallFromJson(mutated);
            var ctx = Ctx(pool, 1609); var ps = ctx.Players[0];
            var g = Get(pool, "AM51");
            bool owned = g != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(g);
            var inst = g != null ? ctx.NewInstance(g) : null;
            if (inst != null) ps.Hand.Add(inst);
            int code = inst != null ? RuleCore.PlayCard(ctx, 0, 0, -1, null) : -99;
            RuleCore.PumpActionQueues(ctx);
            bool paid = inst != null && Paid(ctx, g, inst, code);
            bool ok = installed && !owned && paid && SbExec == 0 && TraitExec == 0 && TimedExec == 0 && ScbExec == 0 && CostExec == 0 && DhExec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0;
            Ok(ok, "DRIFT.AM51.fallback.realPlay.oldPath.w5Zero", "fixture=" + fixture + " installed=" + installed + " owned=" + owned + " code=" + code + " paid=" + paid + " " + Counters());
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear(); _rows = null;
        string originalTruth = null;
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth))
            {
                Ok(false, "host.data.missing", "pool=" + (pool == null ? -1 : pool.Count) + " truthLen=" + (originalTruth == null ? -1 : originalTruth.Length));
                return;
            }
            ResetCounters();
            Try(delegate { SectionData(pool, originalTruth); }, "DATA");
            foreach (var m in Rows)
            {
                var mm = m;
                Try(delegate { Positive(pool, mm); }, "POS_" + mm.Id);
            }
            Try(delegate { BoundarySameSourceRepeat(pool); }, "EDGE_REPEAT");
            Try(delegate { BoundaryDifferentSources(pool); }, "EDGE_DIFF_SOURCE");
            Try(delegate { BoundaryPermanentPlusTimedAndExpiry(pool); }, "EDGE_PERM_TIMED");
            Try(delegate { BoundaryTemplateMissing(pool); }, "EDGE_TEMPLATE_MISSING");
            Try(delegate { BoundarySelectFromChooseResolution(pool); }, "EDGE_SELECT_FROM_CHOICE");
            Try(delegate { BoundaryExplicitRemove(pool); }, "EDGE_EXPLICIT_REMOVE");
            Try(delegate { SectionNegativesAndRegression(pool); }, "NEG_REG");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            int missing = 0;
            foreach (var r in Rows) if (!Covered.Contains(r.Id)) { missing++; Debug.LogError(Tag + " GAP " + r.Id + " | 真实入口正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }
}
