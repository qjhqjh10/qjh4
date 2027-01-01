// B554_ChoiceS0OfferedModel_Assert.cs — 会话512 · Wave4 · D1 竖切 S1：offered 生成模型（生产代码 Core/StructuredChoice_S0Offered.cs）正/负/边界断言
//
// 期望值来源：会话511 d1s0 只读影子探针读数 `_tmp_view/s511_agents/d1s0/attachments_probe_readings.txt`（seed511/512，每卡每次全新 BattleContext）。
// 本断言只调**生产 API**（StructuredChoiceS0Offered.TryGenerate / Generate / DrawOfferedFromPool / InstallDecoded）拿快照，再与硬编码读数 / 独立算术 oracle 对拍。
// 卡号只出现在本测试夹具；生产模块无卡号白名单。
//   · ownerprobe(net8)：Data 装载半页未编入 ⇒ 本文件在 NET8_0_OR_GREATER 下显式 InstallDecoded(资源解码 DTO)（与 Data 半页同一入口）。
//   · Unity Editor：不显式装 ⇒ 第一次 TryGenerate/IsInstalled 走真实 Data/StructuredChoiceS0Map.cs（Resources.Load + JsonUtility）懒装，顺带验装载半页。
// TAG `[B554S0]`；汇总 `[B554S0] PASS=n FAIL=0 GAP=0 TOTAL=n`。
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RuleEngine;
using UnityEngine;

public static class B554_ChoiceS0OfferedModel_Assert
{
    const string Tag = "B554S0";
    const string ResName = "choice_definition_s0";

    sealed class Rep
    {
        public string Id, Name;
        public int MaxTargets;
        public string[] Declared, FullPool, Offered511, Offered512;
        public int Draws511, Draws512;
        public int[] Used511, Used512;
        public string Ai511, Ai512;
    }

    // 六张实测代表卡的原版读数（d1s0 附件 INFO 行逐字段抄录；seed511 与 seed512 各一份期望）。
    static readonly Rep[] Reps =
    {
        // Carnifex · TL20 · ca360 单位 Rally
        new Rep { Id = "TL20", Name = "Carnifex", MaxTargets = 3,
            Declared = new[] { "aa3b6aa4741556e4998c300975b15230", "51e88ac3d55f7d947bee19f8eb02c06a", "340fad5472405bf4296618152c4f003b" },
            FullPool = new[] { "340fad5472405bf4296618152c4f003b", "51e88ac3d55f7d947bee19f8eb02c06a", "aa3b6aa4741556e4998c300975b15230" },
            Offered511 = new[] { "51e88ac3d55f7d947bee19f8eb02c06a", "340fad5472405bf4296618152c4f003b", "aa3b6aa4741556e4998c300975b15230" },
            Offered512 = new[] { "51e88ac3d55f7d947bee19f8eb02c06a", "aa3b6aa4741556e4998c300975b15230", "340fad5472405bf4296618152c4f003b" },
            Draws511 = 2, Draws512 = 2, Used511 = new[] { 685, 754 }, Used512 = new[] { 208, 47 },
            Ai511 = "51e88ac3d55f7d947bee19f8eb02c06a", Ai512 = "51e88ac3d55f7d947bee19f8eb02c06a" },
        // Craftworld Convergence · ASH71 · ca360 战术
        new Rep { Id = "ASH71", Name = "Craftworld Convergence", MaxTargets = 3,
            Declared = new[] { "e8711efdd74a2a544a3ff12c729c230c", "cd9b6eaafe52865409cbb239abb00525", "98efedc81da043a48ba219d1aaed8965" },
            FullPool = new[] { "98efedc81da043a48ba219d1aaed8965", "cd9b6eaafe52865409cbb239abb00525", "e8711efdd74a2a544a3ff12c729c230c" },
            Offered511 = new[] { "cd9b6eaafe52865409cbb239abb00525", "98efedc81da043a48ba219d1aaed8965", "e8711efdd74a2a544a3ff12c729c230c" },
            Offered512 = new[] { "cd9b6eaafe52865409cbb239abb00525", "e8711efdd74a2a544a3ff12c729c230c", "98efedc81da043a48ba219d1aaed8965" },
            Draws511 = 2, Draws512 = 2, Used511 = new[] { 685, 754 }, Used512 = new[] { 208, 47 },
            Ai511 = "cd9b6eaafe52865409cbb239abb00525", Ai512 = "cd9b6eaafe52865409cbb239abb00525" },
        // The Rock · DA46 · ca360 战术
        new Rep { Id = "DA46", Name = "The Rock", MaxTargets = 3,
            Declared = new[] { "6ffe2680a560aa94496080a025f561a1", "8a028d3771c60014aa35c7269d38159e", "0cc4533fc0bee374196e55fb1569e63b" },
            FullPool = new[] { "0cc4533fc0bee374196e55fb1569e63b", "6ffe2680a560aa94496080a025f561a1", "8a028d3771c60014aa35c7269d38159e" },
            Offered511 = new[] { "6ffe2680a560aa94496080a025f561a1", "0cc4533fc0bee374196e55fb1569e63b", "8a028d3771c60014aa35c7269d38159e" },
            Offered512 = new[] { "6ffe2680a560aa94496080a025f561a1", "8a028d3771c60014aa35c7269d38159e", "0cc4533fc0bee374196e55fb1569e63b" },
            Draws511 = 2, Draws512 = 2, Used511 = new[] { 685, 754 }, Used512 = new[] { 208, 47 },
            Ai511 = "6ffe2680a560aa94496080a025f561a1", Ai512 = "6ffe2680a560aa94496080a025f561a1" },
        // The Fang · SW48 · ca360 战术
        new Rep { Id = "SW48", Name = "The Fang", MaxTargets = 3,
            Declared = new[] { "7210fc3a4509b3649969609a1fa822ea", "c988c599275dcdb449a5d5a46af0d27b", "69bf10fe198146b4bb8aec3f8dd3fe4e" },
            FullPool = new[] { "69bf10fe198146b4bb8aec3f8dd3fe4e", "7210fc3a4509b3649969609a1fa822ea", "c988c599275dcdb449a5d5a46af0d27b" },
            Offered511 = new[] { "7210fc3a4509b3649969609a1fa822ea", "69bf10fe198146b4bb8aec3f8dd3fe4e", "c988c599275dcdb449a5d5a46af0d27b" },
            Offered512 = new[] { "7210fc3a4509b3649969609a1fa822ea", "c988c599275dcdb449a5d5a46af0d27b", "69bf10fe198146b4bb8aec3f8dd3fe4e" },
            Draws511 = 2, Draws512 = 2, Used511 = new[] { 685, 754 }, Used512 = new[] { 208, 47 },
            Ai511 = "7210fc3a4509b3649969609a1fa822ea", Ai512 = "7210fc3a4509b3649969609a1fa822ea" },
        // Neophyte Specialist · GSC13 · ca100 ta180 specific 非空（池4取3）
        new Rep { Id = "GSC13", Name = "Neophyte Specialist", MaxTargets = 3,
            Declared = new[] { "7c666a04c1b9e8b4e9a96247e9fe115a", "334a32d196d46ed4387bf3740cce069b", "68909cf02f472734ea391665e0d28e15", "a7bb23355a30d344e9d2decf976d91e1" },
            FullPool = new[] { "334a32d196d46ed4387bf3740cce069b", "68909cf02f472734ea391665e0d28e15", "7c666a04c1b9e8b4e9a96247e9fe115a", "a7bb23355a30d344e9d2decf976d91e1" },
            Offered511 = new[] { "68909cf02f472734ea391665e0d28e15", "7c666a04c1b9e8b4e9a96247e9fe115a", "334a32d196d46ed4387bf3740cce069b" },
            Offered512 = new[] { "334a32d196d46ed4387bf3740cce069b", "a7bb23355a30d344e9d2decf976d91e1", "7c666a04c1b9e8b4e9a96247e9fe115a" },
            Draws511 = 3, Draws512 = 3, Used511 = new[] { 685, 754, 950 }, Used512 = new[] { 208, 47, 649 },
            Ai511 = "68909cf02f472734ea391665e0d28e15", Ai512 = "334a32d196d46ed4387bf3740cce069b" },
        // Mekaniak · 9dcbe3d0… · ca100 ta180 specific 非空（池3取3）
        new Rep { Id = "9dcbe3d0c04b02f4fbb19974ae0e37b2", Name = "Mekaniak", MaxTargets = 3,
            Declared = new[] { "98d3c65702746b04baf7f5ead1a9e507", "508002f5d7ee54f4686aefa2e6adce41", "9f4e1b7ea9f00da458c6a859a4e958c8" },
            FullPool = new[] { "508002f5d7ee54f4686aefa2e6adce41", "98d3c65702746b04baf7f5ead1a9e507", "9f4e1b7ea9f00da458c6a859a4e958c8" },
            Offered511 = new[] { "98d3c65702746b04baf7f5ead1a9e507", "508002f5d7ee54f4686aefa2e6adce41", "9f4e1b7ea9f00da458c6a859a4e958c8" },
            Offered512 = new[] { "98d3c65702746b04baf7f5ead1a9e507", "9f4e1b7ea9f00da458c6a859a4e958c8", "508002f5d7ee54f4686aefa2e6adce41" },
            Draws511 = 2, Draws512 = 2, Used511 = new[] { 685, 754 }, Used512 = new[] { 208, 47 },
            Ai511 = "98d3c65702746b04baf7f5ead1a9e507", Ai512 = "98d3c65702746b04baf7f5ead1a9e507" },
    };

    static ChoiceS0CardDef FindCard(ChoiceS0FileDef file, string id)
    {
        if (file == null || file.cards == null) return null;
        for (int i = 0; i < file.cards.Length; i++) if (file.cards[i] != null && string.Equals(file.cards[i].id, id, StringComparison.Ordinal)) return file.cards[i];
        return null;
    }

    static string Join(IEnumerable<string> xs)
    {
        return xs == null ? "" : string.Join(",", xs.Select(x => x == null ? "null" : x.Length > 10 ? x.Substring(0, 10) : x).ToArray());
    }

    // 只读的 ctx 指纹（不含 RandomNumbersIndex / RandomNumbers 内容，二者单独比对）：用来证「除真实 RNG 游标外零写」。
    static string CtxState(BattleContext ctx)
    {
        var sb = new StringBuilder();
        sb.Append(ctx.Turn).Append('|').Append(ctx.Active).Append('|').Append(ctx.Winner).Append('|').Append(ctx.ForfeitedBy).Append('|').Append(ctx.EffectChain);
        for (int s = 0; s < 2; s++)
        {
            sb.Append('|').Append(ctx.DamageToEnemy[s]).Append(',').Append(ctx.TroopsPlayed[s]).Append(',').Append(ctx.DamageToEnemyWarlord[s])
              .Append(',').Append(ctx.AttacksDeclared[s]).Append(',').Append(ctx.RangedAttacksDeclared[s]);
        }
        sb.Append('|').Append(ctx.Events.Count).Append('|').Append(ctx.Signals.Count).Append('|').Append(ctx.RandomNumbers.Length);
        return sb.ToString();
    }

    // 测试侧独立算术 oracle（只读预烧表副本；不调 ctx.GetRandomInt、不写 ctx）：按 MatchData.GetRandomInt + GetChoiceOptions 的整数取模口径推期望值。
    static void Oracle(int[] table, int start, int maxTargets, IList<string> poolOrdered, out List<string> offered, out int calls, out int draws, out List<int> used)
    {
        var remaining = new List<string>(poolOrdered);
        var copy = new List<string>(remaining);
        int n = maxTargets;
        if (remaining.Count <= n) n = remaining.Count;
        offered = new List<string>(); used = new List<int>(); calls = 0;
        int cursor = start;
        for (int round = 0; round < n && n > 0; round++)
        {
            if (remaining.Count == 0) continue;
            calls++;
            int pick = 0;
            if (remaining.Count >= 2)
            {
                int v = table[cursor % table.Length];
                used.Add(v); cursor++;
                pick = v % remaining.Count;
            }
            if (pick >= remaining.Count) pick = 0;
            string chosen = remaining[pick];
            offered.Add(chosen);
            remaining.RemoveAll(x => string.Equals(x, chosen, StringComparison.Ordinal));
        }
        if (offered.Count < n && n - offered.Count <= copy.Count)
        {
            for (int i = 0; i < offered.Count; i++) { int last = copy.LastIndexOf(offered[i]); if (last >= 0) copy.RemoveAt(last); }
            if (copy.Count > 0) for (int i = offered.Count; i < n; i++) { string item = copy[0]; offered.Add(item); copy.RemoveAt(0); }
        }
        draws = cursor - start;
    }

    static ChoiceS0PPtrDef Ptr(string resolvedId) { return new ChoiceS0PPtrDef { m_FileID = 0, m_PathID = 0, resolvedId = resolvedId }; }

    static ChoiceS0CardDef Syn(string id, int ta, int maxTargets, params string[] declared)
    {
        var def = new ChoiceS0CardDef { id = id, name = id, targetsAffected = ta, maxTargets = maxTargets, filterSpecificCards = new ChoiceS0PPtrDef[declared.Length] };
        for (int i = 0; i < declared.Length; i++) def.filterSpecificCards[i] = Ptr(declared[i]);
        return def;
    }

    static ChoiceS0FileDef SynFile(params ChoiceS0CardDef[] cards)
    {
        return new ChoiceS0FileDef { schema = StructuredChoiceS0Offered.Schema, version = StructuredChoiceS0Offered.SchemaVersion, cards = cards };
    }

    // ═══════════════════════ 1) 资源回读 + 装载 ═══════════════════════
    static void SectionLoad(OwnerAssertReporter R)
    {
        TextAsset ta = Resources.Load<TextAsset>(ResName);
        R.Ok(ta != null && !string.IsNullOrEmpty(ta.text) && ta.text.Length > 3000000, "LOAD.resources.choice_definition_s0.present", ta == null ? "null" : ("chars=" + ta.text.Length));
        ChoiceS0FileDef file = ta == null ? null : JsonUtility.FromJson<ChoiceS0FileDef>(ta.text);
        R.Ok(file != null && file.cards != null && file.cards.Length == 1351, "LOAD.jsonUtility.decodedCards1351", file == null || file.cards == null ? "null" : ("cards=" + file.cards.Length));
        R.Ok(file != null && file.schema == "wf-choice-definition-s0-v1" && file.version == 1, "LOAD.decodedSchemaVersion", file == null ? "null" : ((file.schema ?? "null") + " v" + file.version));
        if (file == null) return;
        _file = file;
#if NET8_0_OR_GREATER
        // ownerprobe：默认构建不含 Data 半页 ⇒ preInstalled=false，走同一安装入口显式装（与 Unity Data 半页调用的是同一方法）。
        // 若用 --extra 临时把 Data/StructuredChoiceS0Map.cs 编进来，preInstalled 会触发真实懒装（Resources.Load + JsonUtility 桩）并置 true。
        bool preInstalled = StructuredChoiceS0Offered.IsInstalled;
        bool installed = preInstalled || StructuredChoiceS0Offered.InstallDecoded(file);
        R.Ok(installed && StructuredChoiceS0Offered.IsInstalled && StructuredChoiceS0Offered.InstalledCardCount == 1351, "LOAD.net8.installDecoded.installed1351", "preInstalled=" + preInstalled + " installed=" + installed + " count=" + StructuredChoiceS0Offered.InstalledCardCount);
#else
        // Unity：不显式装；这里只探一次懒装（真实 Data/StructuredChoiceS0Map.cs 的 Resources.Load + JsonUtility 半页）。
        R.Ok(StructuredChoiceS0Offered.IsInstalled && StructuredChoiceS0Offered.InstalledCardCount == 1351, "LOAD.unity.lazyDataHalf.installed1351", "installed=" + StructuredChoiceS0Offered.IsInstalled + " count=" + StructuredChoiceS0Offered.InstalledCardCount);
#endif
    }

    static ChoiceS0FileDef _file;

    // ═══════════════════════ 2) 六张代表卡 × seed511/512 逐项对拍 d1s0 实测 ═══════════════════════
    static void SectionRepresentatives(OwnerAssertReporter R)
    {
        int verified = 0;
        foreach (int seed in new[] { 511, 512 })
        {
            foreach (Rep rep in Reps)
            {
                string key = (rep.Name.Replace(' ', '_')) + ".seed" + seed;
                ChoiceS0CardDef raw = FindCard(_file, rep.Id);
                string[] declResolved = raw == null || raw.filterSpecificCards == null ? new string[0] : raw.filterSpecificCards.Select(p => p == null ? null : p.resolvedId).ToArray();
                R.Ok(raw != null && raw.targetsAffected == 180 && raw.maxTargets == rep.MaxTargets && declResolved.SequenceEqual(rep.Declared) && !declResolved.SequenceEqual(rep.FullPool),
                    "REP.source.declaredRawOrderDiffersFromOrdinalSorted." + key, raw == null ? "missing" : ("ta=" + raw.targetsAffected + " max=" + raw.maxTargets + " declared=[" + Join(declResolved) + "]"));

                var ctx = new BattleContext(seed);
                int[] tableBefore = (int[])ctx.RandomNumbers.Clone();
                string stateBefore = CtxState(ctx);
                ChoiceS0OfferedSnapshot s;
                ChoiceS0OfferStatus status = StructuredChoiceS0Offered.TryGenerate(ctx, rep.Id, out s);
                string[] expOff = seed == 511 ? rep.Offered511 : rep.Offered512;
                int expDraws = seed == 511 ? rep.Draws511 : rep.Draws512;
                int[] expUsed = seed == 511 ? rep.Used511 : rep.Used512;
                string expAi = seed == 511 ? rep.Ai511 : rep.Ai512;

                bool resolved = status == ChoiceS0OfferStatus.Resolved && s != null && s.IsResolved && s.ParentCardId == rep.Id;
                R.Ok(resolved, "REP.status.resolved." + key, "status=" + status);
                if (!resolved || s == null) continue;

                R.Ok(s.TargetsAffected == 180 && s.MaxTargets == rep.MaxTargets && s.PlannedCount == expOff.Length, "REP.criteriaEcho.ta180.max3.planned." + key,
                    "ta=" + s.TargetsAffected + " max=" + s.MaxTargets + " planned=" + s.PlannedCount);
                R.Ok(s.FullPool.Count == rep.FullPool.Length && s.FullPool.SequenceEqual(rep.FullPool), "REP.fullPool.ordinalSorted.equalsD1s0." + key,
                    "got=[" + Join(s.FullPool) + "] want=[" + Join(rep.FullPool) + "]");
                R.Ok(s.Offered.SequenceEqual(expOff), "REP.offered.randomDrawOrder.equalsD1s0." + key, "got=[" + Join(s.Offered) + "] want=[" + Join(expOff) + "]");
                R.Ok(s.Draws == expDraws && s.TableValuesUsed.SequenceEqual(expUsed) && s.RngCalls == 3 && s.StartCursor == 0 && s.CursorAfter == expDraws, "REP.rng.drawsAndTableValues.equalsD1s0." + key,
                    "calls=" + s.RngCalls + " draws=" + s.Draws + " used=[" + string.Join(",", s.TableValuesUsed.Select(x => x.ToString()).ToArray()) + "] cursor 0->" + s.CursorAfter);
                R.Ok(s.Offered.Count == expOff.Length && s.Offered.Distinct(StringComparer.Ordinal).Count() == s.Offered.Count && s.Offered.All(x => s.FullPool.Contains(x)) && s.FullPool.Distinct(StringComparer.Ordinal).Count() == s.FullPool.Count, "REP.offered.distinctSubsetOfFullPool." + key,
                    "offered=" + s.Offered.Count + " pool=" + s.FullPool.Count);
                R.Ok(s.Offered[0] == expAi && expAi == expOff[0], "REP.aiDefaultPick.equalsOffered0.equalsD1s0." + key, "aiPick=" + s.Offered[0].Substring(0, 8));

                R.Ok(ctx.RandomNumbersIndex == expDraws && ctx.Events.Count == 0 && ctx.Signals.Count == 0, "REP.ctx.onlyCursorAdvanced.byDraws." + key, "cursor=" + ctx.RandomNumbersIndex + " events=" + ctx.Events.Count + " signals=" + ctx.Signals.Count);
                R.Ok(CtxState(ctx) == stateBefore && ctx.RandomNumbers.SequenceEqual(tableBefore), "REP.ctx.noOtherWrites.tableAndStateUnchanged." + key, "events=" + ctx.Events.Count + " tableLen=" + ctx.RandomNumbers.Length);

                // 重放确定：同 seed 新开一局（重新烧表）→ 全部读数逐位相同。
                var ctx2 = new BattleContext(seed);
                ChoiceS0OfferedSnapshot s2;
                ChoiceS0OfferStatus st2 = StructuredChoiceS0Offered.TryGenerate(ctx2, rep.Id, out s2);
                bool same = st2 == ChoiceS0OfferStatus.Resolved && s2 != null && s2.IsResolved && s2.FullPool.SequenceEqual(s.FullPool) && s2.Offered.SequenceEqual(s.Offered)
                            && s2.TableValuesUsed.SequenceEqual(s.TableValuesUsed) && s2.Draws == s.Draws && s2.RngCalls == s.RngCalls && s2.StartCursor == s.StartCursor && s2.CursorAfter == s.CursorAfter && ctx2.RandomNumbersIndex == ctx.RandomNumbersIndex;
                R.Ok(same, "REP.replay.freshCtxSameSeedDeterministic." + key, same ? ("offered=[" + Join(s2.Offered) + "]") : "mismatch");
                verified++;
            }
        }
        R.Ok(verified == 12, "REP.representativeMatrix.executed12of12(TL20,ASH71,DA46,SW48,GSC13,Mekaniak x seed511,512)", "verified=" + verified);
    }

    // ═══════════════════════ 3) 全量 1351 父卡分域 + 全 42 张封闭形结构不变量（两 seed） ═══════════════════════
    static void SectionClosedSets(OwnerAssertReporter R)
    {
        if (_file == null || _file.cards == null) { R.Ok(false, "CLOSED.fileReady", "file null"); return; }
        int ta180Spec = 0, ta180Dyn = 0, taNot180 = 0;
        foreach (ChoiceS0CardDef c in _file.cards)
        {
            if (c == null) continue;
            if (c.targetsAffected == 180) { if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) ta180Spec++; else ta180Dyn++; }
            else taNot180++;
        }
        R.Ok(ta180Spec == 42 && ta180Dyn == 19 && taNot180 == 1290 && ta180Spec + ta180Dyn + taNot180 == 1351, "CLOSED.domainCounts.ta180specific42.dynamic19.notTa180=1290.total1351",
            ta180Spec + "/" + ta180Dyn + "/" + taNot180);

        foreach (int seed in new[] { 511, 512 })
        {
            int resolvedChecked = 0;
            foreach (ChoiceS0CardDef c in _file.cards)
            {
                if (c == null || c.targetsAffected != 180 || c.filterSpecificCards == null || c.filterSpecificCards.Length == 0) continue;
                string[] declared = c.filterSpecificCards.Select(p => p == null ? null : p.resolvedId).ToArray();
                string[] sorted = (string[])declared.Clone();
                Array.Sort(sorted, StringComparer.Ordinal);
                int P = sorted.Length;
                int K = Math.Min(Math.Max(c.maxTargets, 0), P);
                int expCalls = K;
                int expDraws = K == 0 ? 0 : (P > K ? K : K - 1);

                var ctx = new BattleContext(seed);
                int[] tableBefore = (int[])ctx.RandomNumbers.Clone();
                string stateBefore = CtxState(ctx);
                ChoiceS0OfferedSnapshot s;
                ChoiceS0OfferStatus st = StructuredChoiceS0Offered.TryGenerate(ctx, c.id, out s);
                string key = c.id + ".seed" + seed;
                bool ok = st == ChoiceS0OfferStatus.Resolved && s != null && s.IsResolved && s.ParentCardId == c.id && s.TargetsAffected == 180 && s.MaxTargets == c.maxTargets && s.PlannedCount == K;
                string why = "";
                List<string> oOff = null; int oCalls = -1, oDraws = -1; List<int> oUsed = null;
                if (ok)
                {
                    Oracle(ctx.RandomNumbers, 0, c.maxTargets, sorted, out oOff, out oCalls, out oDraws, out oUsed);
                    if (!s.FullPool.SequenceEqual(sorted)) { ok = false; why = "fullPool"; }
                    else if (s.Offered.Count != oOff.Count || !s.Offered.SequenceEqual(oOff)) { ok = false; why = "offered"; }
                    else if (s.RngCalls != expCalls || oCalls != expCalls || s.Draws != expDraws || oDraws != expDraws) { ok = false; why = "calls/draws got " + s.RngCalls + "/" + s.Draws + " oracle " + oCalls + "/" + oDraws + " want " + expCalls + "/" + expDraws; }
                    else if (s.TableValuesUsed.SequenceEqual(oUsed) == false || s.TableValuesUsed.Count != expDraws) { ok = false; why = "used"; }
                    else if (s.StartCursor != 0 || s.CursorAfter != expDraws || ctx.RandomNumbersIndex != expDraws) { ok = false; why = "cursor"; }
                    else if (ctx.Events.Count != 0 || ctx.Signals.Count != 0 || CtxState(ctx) != stateBefore || !ctx.RandomNumbers.SequenceEqual(tableBefore)) { ok = false; why = "ctxWrites"; }
                    // 语义不变量：offered 互不重复、全在池内；池严格 Ordinal 升序。
                    else
                    {
                        for (int i = 1; i < sorted.Length; i++) if (string.CompareOrdinal(sorted[i - 1], sorted[i]) >= 0) { ok = false; why = "poolNotStrictOrdinal"; break; }
                        if (ok && (s.Offered.Distinct(StringComparer.Ordinal).Count() != s.Offered.Count || !s.Offered.All(x => sorted.Contains(x)))) { ok = false; why = "offeredNotDistinctSubset"; }
                    }
                }
                else why = "status=" + st;
                R.Ok(ok, "CLOSED.card." + key, why.Length > 0 ? why : ("pool=" + P + " max=" + c.maxTargets + " K=" + K + " calls=" + expCalls + " draws=" + expDraws));
                if (ok) resolvedChecked++;
            }
            R.Ok(resolvedChecked == 42, "CLOSED.resolvedAll42." + "seed" + seed, "checked=" + resolvedChecked);

            // 动态池 19 张（含 SAU45 / AM52）：全部 DynamicPoolUnresolved、零 RNG、零伪造池。
            var ctxRej = new BattleContext(seed);
            int[] rejBefore = (int[])ctxRej.RandomNumbers.Clone();
            string rejState = CtxState(ctxRej);
            int dynBad = 0, dynSeen = 0; string dynFirst = null;
            foreach (ChoiceS0CardDef c in _file.cards)
            {
                if (c == null || c.targetsAffected != 180 || (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0)) continue;
                dynSeen++;
                ChoiceS0OfferedSnapshot s;
                ChoiceS0OfferStatus st = StructuredChoiceS0Offered.TryGenerate(ctxRej, c.id, out s);
                bool ok = st == ChoiceS0OfferStatus.DynamicPoolUnresolved && s != null && s.Status == ChoiceS0OfferStatus.DynamicPoolUnresolved && !s.IsResolved
                          && s.TargetsAffected == 180 && s.MaxTargets == c.maxTargets && s.PlannedCount == -1 && s.FullPool.Count == 0 && s.Offered.Count == 0
                          && s.RngCalls == 0 && s.Draws == 0 && s.StartCursor == 0 && s.CursorAfter == 0 && s.TableValuesUsed.Count == 0;
                if (!ok) { dynBad++; if (dynFirst == null) dynFirst = c.id + " status=" + st; }
            }
            R.Ok(dynSeen == 19 && dynBad == 0, "CLOSED.dynamicPool.all19.unresolvedNoForecast.zeroRng.seed" + seed, "seen=" + dynSeen + " bad=" + dynBad + (dynFirst == null ? "" : " first=" + dynFirst));

            // ta != 180（含 11 张 ta==0 但带 filterSpecificCards 的卡）：全部 NotTa180、零 RNG。
            int otherBad = 0, otherSeen = 0; string otherFirst = null;
            foreach (ChoiceS0CardDef c in _file.cards)
            {
                if (c == null || c.targetsAffected == 180) continue;
                otherSeen++;
                ChoiceS0OfferedSnapshot s;
                ChoiceS0OfferStatus st = StructuredChoiceS0Offered.TryGenerate(ctxRej, c.id, out s);
                bool ok = st == ChoiceS0OfferStatus.NotTa180 && s != null && s.Status == ChoiceS0OfferStatus.NotTa180 && !s.IsResolved
                          && s.TargetsAffected == c.targetsAffected && s.MaxTargets == c.maxTargets && s.PlannedCount == -1 && s.FullPool.Count == 0 && s.Offered.Count == 0
                          && s.RngCalls == 0 && s.Draws == 0 && s.StartCursor == 0 && s.CursorAfter == 0 && s.TableValuesUsed.Count == 0;
                if (!ok) { otherBad++; if (otherFirst == null) otherFirst = c.id + "(ta=" + c.targetsAffected + ") status=" + st; }
            }
            R.Ok(otherSeen == 1290 && otherBad == 0, "CLOSED.notTa180.all1290.rejectedZeroRng(contains11 ta0withSpecList).seed" + seed, "seen=" + otherSeen + " bad=" + otherBad + (otherFirst == null ? "" : " first=" + otherFirst));
            R.Ok(ctxRej.RandomNumbersIndex == 0 && ctxRej.Events.Count == 0 && ctxRej.Signals.Count == 0 && CtxState(ctxRej) == rejState && ctxRej.RandomNumbers.SequenceEqual(rejBefore), "CLOSED.rejectedCards.zeroRng.zeroWrites.after1351Sweep.seed" + seed, "cursor=" + ctxRej.RandomNumbersIndex + " tableLen=" + ctxRej.RandomNumbers.Length);
        }

        // 点名两张动态代表：SAU45 / AM52（d1s0 INFO 读数：未决、draws0、游标不动）。
        foreach (string id in new[] { "SAU45", "AM52" })
        {
            ChoiceS0CardDef c = FindCard(_file, id);
            R.Ok(c != null && c.targetsAffected == 180 && c.maxTargets == 3 && c.filterSpecificCards != null && c.filterSpecificCards.Length == 0, "UNRESOLVED.criteriaOnly." + id + ".ta180.max3.specEmpty", c == null ? "missing" : ("ta=" + c.targetsAffected + " max=" + c.maxTargets + " specLen=" + c.filterSpecificCards.Length));
            foreach (int seed in new[] { 511, 512 })
            {
                var ctx = new BattleContext(seed);
                ChoiceS0OfferedSnapshot s; ChoiceS0OfferStatus st = StructuredChoiceS0Offered.TryGenerate(ctx, id, out s);
                R.Ok(st == ChoiceS0OfferStatus.DynamicPoolUnresolved && s != null && !s.IsResolved && s.Offered.Count == 0 && s.FullPool.Count == 0 && s.Draws == 0 && s.RngCalls == 0 && ctx.RandomNumbersIndex == 0 && ctx.Events.Count == 0, "UNRESOLVED.dynamic." + id + ".seed" + seed + ".noForecast.noDraw.noConsume", "status=" + st);
            }
        }
    }

    // ═══════════════════════ 4) 合成边界：池大小 × maxTargets 矩阵 / 空池 / 负数防御 / Ordinal / 重复项补足 ═══════════════════════
    static void SectionBoundaries(OwnerAssertReporter R)
    {
        // [池大小 P, maxTargets 原值]；覆盖 P=1..6、K=0、K>P 夹取、负值防御（S0 真值 maxTargets∈0..4，负值仅防御不冒充原版样本）。
        int[][] cases =
        {
            new[] { 1, 1 }, new[] { 2, 1 }, new[] { 2, 2 }, new[] { 3, 3 }, new[] { 4, 3 }, new[] { 5, 4 }, new[] { 6, 4 },
            new[] { 3, 1 }, new[] { 3, 2 }, new[] { 3, 0 }, new[] { 3, 4 }, new[] { 1, 2 }, new[] { 2, 5 }, new[] { 4, 2 }, new[] { 4, 4 }, new[] { 6, 3 }, new[] { 3, -1 },
        };
        int okCases = 0;
        foreach (int[] cs in cases)
        {
            int P = cs[0], Kraw = cs[1];
            string id = "SYN_P" + P + "_K" + Kraw;
            // 声明序故意倒序（k(P-1) … k0）→ 生产必须先 Ordinal 升序排成 k0..k(P-1)。
            string[] declared = new string[P];
            for (int i = 0; i < P; i++) declared[i] = "k" + (P - 1 - i).ToString();
            string[] sorted = Enumerable.Range(0, P).Select(i => "k" + i.ToString()).ToArray();
            ChoiceS0FileDef f = SynFile(Syn(id, 180, Kraw, declared));
            var ctx = new BattleContext(511);
            int[] tableBefore = (int[])ctx.RandomNumbers.Clone();
            string stateBefore = CtxState(ctx);
            ChoiceS0OfferedSnapshot s;
            ChoiceS0OfferStatus st = StructuredChoiceS0Offered.Generate(ctx, f, id, out s);
            int K = Math.Min(Math.Max(Kraw, 0), P);
            int expCalls = K;
            int expDraws = K == 0 ? 0 : (P > K ? K : K - 1);
            List<string> oOff; int oCalls, oDraws; List<int> oUsed;
            Oracle(ctx.RandomNumbers, 0, Kraw, sorted, out oOff, out oCalls, out oDraws, out oUsed);
            bool ok = st == ChoiceS0OfferStatus.Resolved && s != null && s.IsResolved
                      && s.FullPool.SequenceEqual(sorted) && s.PlannedCount == K && s.MaxTargets == Kraw && s.TargetsAffected == 180
                      && s.Offered.SequenceEqual(oOff) && s.RngCalls == expCalls && oCalls == expCalls && s.Draws == expDraws && oDraws == expDraws
                      && s.TableValuesUsed.SequenceEqual(oUsed) && s.StartCursor == 0 && s.CursorAfter == expDraws && ctx.RandomNumbersIndex == expDraws
                      && ctx.Events.Count == 0 && ctx.Signals.Count == 0 && CtxState(ctx) == stateBefore && ctx.RandomNumbers.SequenceEqual(tableBefore);
            R.Ok(ok, "BOUNDARY.pool" + P + ".maxTargets" + Kraw + ".planned" + K + ".calls" + expCalls + ".draws" + expDraws,
                ok ? ("offered=[" + Join(s.Offered) + "] used=[" + string.Join(",", s.TableValuesUsed.Select(x => x.ToString()).ToArray()) + "]") : ("status=" + st + " got calls/draws=" + (s == null ? "null" : s.RngCalls + "/" + s.Draws) + " offered=[" + (s == null ? "" : Join(s.Offered)) + "] oracle=[" + Join(oOff) + "]"));
            if (ok) okCases++;
        }
        R.Ok(okCases == cases.Length, "BOUNDARY.matrixAllPass", okCases + "/" + cases.Length);

        // 空池（低层原语 DrawOfferedFromPool：调用方已解好的空池）→ Resolved 空结果、0 次调用、0 消耗、不越界。
        foreach (bool useNull in new[] { false, true })
        {
            var ctx = new BattleContext(511);
            int[] tb = (int[])ctx.RandomNumbers.Clone(); string sb = CtxState(ctx);
            ChoiceS0OfferedSnapshot s;
            ChoiceS0OfferStatus st = StructuredChoiceS0Offered.DrawOfferedFromPool(ctx, "SYN_EMPTY", 180, 3, useNull ? null : new string[0], out s);
            bool ok = st == ChoiceS0OfferStatus.Resolved && s != null && s.IsResolved && s.PlannedCount == 0 && s.MaxTargets == 3 && s.FullPool.Count == 0 && s.Offered.Count == 0
                      && s.RngCalls == 0 && s.Draws == 0 && s.TableValuesUsed.Count == 0 && s.StartCursor == 0 && s.CursorAfter == 0 && ctx.RandomNumbersIndex == 0
                      && CtxState(ctx) == sb && ctx.RandomNumbers.SequenceEqual(tb);
            R.Ok(ok, "BOUNDARY.emptyPool." + (useNull ? "null" : "zeroLength") + ".max3.noDraw.noConsume.resolvedEmpty", "status=" + st + " planned=" + (s == null ? -99 : s.PlannedCount));
        }

        // Ordinal 排序：大小写混排必须按 Ordinal（'0'<'A'<'B'<'F'<'a'<'b'），不是声明序、不是文化序。
        string[] ordDecl = { "b", "A", "a", "B", "0", "F" };
        string[] ordSorted = { "0", "A", "B", "F", "a", "b" };
        {
            var ord = Syn("SYN_ORD", 180, 4, ordDecl);
            var ctx = new BattleContext(511);
            ChoiceS0OfferedSnapshot s;
            ChoiceS0OfferStatus st = StructuredChoiceS0Offered.Generate(ctx, SynFile(ord), "SYN_ORD", out s);
            List<string> oOff; int oCalls, oDraws; List<int> oUsed;
            Oracle(ctx.RandomNumbers, 0, 4, ordSorted, out oOff, out oCalls, out oDraws, out oUsed);
            R.Ok(st == ChoiceS0OfferStatus.Resolved && s != null && s.FullPool.SequenceEqual(ordSorted) && !s.FullPool.SequenceEqual(ordDecl) && s.Offered.SequenceEqual(oOff) && s.RngCalls == 4 && s.Draws == 4 && s.CursorAfter == 4 && s.TableValuesUsed.SequenceEqual(oUsed),
                "ORDINAL.mixedCase.ordinalAscending.0<A<B<F<a<b.pool6.max4.calls4.draws4", s == null ? "null" : ("pool=[" + string.Join(",", s.FullPool.ToArray()) + "] draws=" + s.Draws + " offered=[" + Join(s.Offered) + "]"));
        }

        // 重复 uniqueId（真实 S0 42+19 张均无重复；仅按原版 RemoveAll 同 raw 全删 + 补足支推演，未动态对拍）：见报告「未证」。
        {
            var dup3 = Syn("SYN_DUP3", 180, 3, "A", "A", "B");
            var ctx = new BattleContext(511);
            ChoiceS0OfferedSnapshot s;
            ChoiceS0OfferStatus st = StructuredChoiceS0Offered.Generate(ctx, SynFile(dup3), "SYN_DUP3", out s);
            bool ok = st == ChoiceS0OfferStatus.Resolved && s != null && s.FullPool.SequenceEqual(new[] { "A", "A", "B" }) && s.PlannedCount == 3
                      && s.Offered.SequenceEqual(new[] { "A", "B", "A" }) && s.RngCalls == 2 && s.Draws == 1 && s.TableValuesUsed.SequenceEqual(new[] { 685 }) && ctx.RandomNumbersIndex == 1;
            R.Ok(ok, "DUP.tripleAAB.max3.RemoveAllThenTopUpNoRng.offeredABA.calls2.draws1", s == null ? "null" : ("status=" + st + " pool=[" + string.Join(",", s.FullPool.ToArray()) + "] offered=[" + string.Join(",", s.Offered.ToArray()) + "] calls=" + s.RngCalls + " draws=" + s.Draws + " used=[" + string.Join(",", s.TableValuesUsed.Select(x => x.ToString()).ToArray()) + "]"));
        }
        {
            var dup2 = Syn("SYN_DUP2", 180, 2, "A", "A");
            var ctx = new BattleContext(511);
            ChoiceS0OfferedSnapshot s;
            ChoiceS0OfferStatus st = StructuredChoiceS0Offered.Generate(ctx, SynFile(dup2), "SYN_DUP2", out s);
            bool ok = st == ChoiceS0OfferStatus.Resolved && s != null && s.PlannedCount == 2 && s.Offered.SequenceEqual(new[] { "A", "A" }) && s.RngCalls == 1 && s.Draws == 1 && s.TableValuesUsed.SequenceEqual(new[] { 685 }) && ctx.RandomNumbersIndex == 1;
            R.Ok(ok, "DUP.pairAA.max2.exhaustedPoolTopUpNoRng.offeredAA.calls1.draws1", s == null ? "null" : ("status=" + st + " offered=[" + string.Join(",", s.Offered.ToArray()) + "] calls=" + s.RngCalls + " draws=" + s.Draws));
        }
    }

    // ═══════════════════════ 5) 非零 / 绕回 / 连续调用 / 回放复位 的 RNG 游标 ═══════════════════════
    static void SectionCursor(OwnerAssertReporter R)
    {
        Rep tl = Reps[0], gsc = Reps[4];
        string[] tlPool = tl.FullPool;
        string[] gscPool = gsc.FullPool;

        // 非零起点：先用真实 ctx.GetRandomInt(0,2) 推进 5 步 → 从游标 5 开始抽 TL20。
        {
            var ctx = new BattleContext(511);
            for (int i = 0; i < 5; i++) ctx.GetRandomInt(0, 2);
            int[] tb = (int[])ctx.RandomNumbers.Clone(); string sb = CtxState(ctx);
            ChoiceS0OfferedSnapshot s;
            ChoiceS0OfferStatus st = StructuredChoiceS0Offered.TryGenerate(ctx, "TL20", out s);
            List<string> oOff; int oCalls, oDraws; List<int> oUsed;
            Oracle(ctx.RandomNumbers, 5, 3, tlPool, out oOff, out oCalls, out oDraws, out oUsed);
            int[] wantUsed = { ctx.RandomNumbers[5], ctx.RandomNumbers[6] };
            bool ok = st == ChoiceS0OfferStatus.Resolved && s != null && s.StartCursor == 5 && s.CursorAfter == 7 && s.Draws == 2 && s.RngCalls == 3
                      && s.TableValuesUsed.SequenceEqual(wantUsed) && s.TableValuesUsed.SequenceEqual(oUsed) && s.Offered.SequenceEqual(oOff) && ctx.RandomNumbersIndex == 7
                      && CtxState(ctx) == sb && ctx.RandomNumbers.SequenceEqual(tb);
            R.Ok(ok, "CURSOR.nonZeroStart5.TL20.seed511.start5.end7.draws2.calls3.usesTable[5,6]", s == null ? "null" : ("status=" + st + " start=" + s.StartCursor + " end=" + s.CursorAfter + " draws=" + s.Draws + " used=[" + string.Join(",", s.TableValuesUsed.Select(x => x.ToString()).ToArray()) + "] offered=[" + Join(s.Offered) + "] oracle=[" + Join(oOff) + "]"));
        }

        // 绕回：游标 98 起抽 GSC13（池4取3 → 耗 3 格：表[98],表[99],表[0]），结束后游标 101。
        {
            var ctx = new BattleContext(512);
            for (int i = 0; i < 98; i++) ctx.GetRandomInt(0, 2);
            int[] tb = (int[])ctx.RandomNumbers.Clone(); string sb = CtxState(ctx);
            ChoiceS0OfferedSnapshot s;
            ChoiceS0OfferStatus st = StructuredChoiceS0Offered.TryGenerate(ctx, "GSC13", out s);
            List<string> oOff; int oCalls, oDraws; List<int> oUsed;
            Oracle(ctx.RandomNumbers, 98, 3, gscPool, out oOff, out oCalls, out oDraws, out oUsed);
            int[] wantUsed = { ctx.RandomNumbers[98], ctx.RandomNumbers[99], ctx.RandomNumbers[0] };
            bool ok = st == ChoiceS0OfferStatus.Resolved && s != null && s.StartCursor == 98 && s.CursorAfter == 101 && s.Draws == 3 && s.RngCalls == 3
                      && s.TableValuesUsed.SequenceEqual(wantUsed) && s.TableValuesUsed.SequenceEqual(oUsed) && s.Offered.SequenceEqual(oOff) && ctx.RandomNumbersIndex == 101
                      && CtxState(ctx) == sb && ctx.RandomNumbers.SequenceEqual(tb);
            R.Ok(ok, "CURSOR.wrap.start98.GSC13.seed512.end101.draws3.calls3.usesTable[98,99,0]", s == null ? "null" : ("status=" + st + " start=" + s.StartCursor + " end=" + s.CursorAfter + " draws=" + s.Draws + " used=[" + string.Join(",", s.TableValuesUsed.Select(x => x.ToString()).ToArray()) + "] wantUsed=[" + string.Join(",", wantUsed.Select(x => x.ToString()).ToArray()) + "] offered=[" + Join(s.Offered) + "] oracle=[" + Join(oOff) + "]"));
        }

        // 同一 ctx 连续两次：第二次从新游标 2 起、读到表[2],表[3]；与「新开局先推进 2 步」的 ctx 读数逐位相同；再手动复位游标 0 → 结果与首次逐位相同（回放确定）。
        {
            var ctx = new BattleContext(511);
            ChoiceS0OfferedSnapshot first, second, third;
            ChoiceS0OfferStatus st1 = StructuredChoiceS0Offered.TryGenerate(ctx, "TL20", out first);
            ChoiceS0OfferStatus st2 = StructuredChoiceS0Offered.TryGenerate(ctx, "TL20", out second);
            List<string> oOff; int oCalls, oDraws; List<int> oUsed;
            Oracle(ctx.RandomNumbers, 2, 3, tlPool, out oOff, out oCalls, out oDraws, out oUsed);
            int[] wantUsed = { ctx.RandomNumbers[2], ctx.RandomNumbers[3] };
            bool ok2 = st1 == ChoiceS0OfferStatus.Resolved && st2 == ChoiceS0OfferStatus.Resolved && first != null && second != null
                       && first.StartCursor == 0 && first.CursorAfter == 2 && second.StartCursor == 2 && second.CursorAfter == 4 && second.Draws == 2 && second.RngCalls == 3
                       && second.TableValuesUsed.SequenceEqual(wantUsed) && second.TableValuesUsed.SequenceEqual(oUsed) && second.Offered.SequenceEqual(oOff) && ctx.RandomNumbersIndex == 4;
            R.Ok(ok2, "CURSOR.sameCtxSecondCall.startsAtPriorCursor2.usesTable[2,3].end4", second == null ? "null" : ("start=" + second.StartCursor + " end=" + second.CursorAfter + " used=[" + string.Join(",", second.TableValuesUsed.Select(x => x.ToString()).ToArray()) + "] wantUsed=[" + string.Join(",", wantUsed.Select(x => x.ToString()).ToArray()) + "]"));

            var ctxFresh = new BattleContext(511);
            ctxFresh.GetRandomInt(0, 2); ctxFresh.GetRandomInt(0, 2);
            ChoiceS0OfferedSnapshot equivalent;
            ChoiceS0OfferStatus stEq = StructuredChoiceS0Offered.TryGenerate(ctxFresh, "TL20", out equivalent);
            bool eq = ok2 && stEq == ChoiceS0OfferStatus.Resolved && equivalent != null && equivalent.StartCursor == second.StartCursor && equivalent.CursorAfter == second.CursorAfter
                      && equivalent.Offered.SequenceEqual(second.Offered) && equivalent.TableValuesUsed.SequenceEqual(second.TableValuesUsed) && ctxFresh.RandomNumbersIndex == ctx.RandomNumbersIndex;
            R.Ok(eq, "CURSOR.freshCtxAdvanced2.equalsSameCtxSecondCall", eq ? ("offered=[" + Join(second.Offered) + "]") : "mismatch");

            ctx.RandomNumbersIndex = 0; // 回放端按录像游标恢复（公共字段；测试侧写）
            ChoiceS0OfferStatus st3 = StructuredChoiceS0Offered.TryGenerate(ctx, "TL20", out third);
            bool replay = ok2 && st3 == ChoiceS0OfferStatus.Resolved && third != null && third.StartCursor == first.StartCursor && third.CursorAfter == first.CursorAfter && third.RngCalls == first.RngCalls && third.Draws == first.Draws
                          && third.FullPool.SequenceEqual(first.FullPool) && third.Offered.SequenceEqual(first.Offered) && third.TableValuesUsed.SequenceEqual(first.TableValuesUsed) && ctx.RandomNumbersIndex == 2;
            R.Ok(replay, "CURSOR.resetCursor0.replaySameCtx.equalsFirstRunBitwise", replay ? ("offered=[" + Join(third.Offered) + "]") : "mismatch");
        }
    }

    // ═══════════════════════ 6) 负例 / 封闭解码拒绝路径（全部零 RNG） ═══════════════════════
    static void SectionNegative(OwnerAssertReporter R)
    {
        var ctx = new BattleContext(511);
        int[] tb = (int[])ctx.RandomNumbers.Clone(); string sb = CtxState(ctx);
        ChoiceS0OfferedSnapshot s;

        ChoiceS0OfferStatus stMissing = StructuredChoiceS0Offered.TryGenerate(ctx, "B554_NO_SUCH_CARD", out s);
        R.Ok(stMissing == ChoiceS0OfferStatus.ParentNotFound && s != null && s.Status == ChoiceS0OfferStatus.ParentNotFound && !s.IsResolved && s.ParentCardId == "B554_NO_SUCH_CARD"
             && s.TargetsAffected == 0 && s.MaxTargets == 0 && s.PlannedCount == -1 && s.FullPool.Count == 0 && s.Offered.Count == 0 && s.RngCalls == 0 && s.Draws == 0 && s.StartCursor == 0 && s.CursorAfter == 0,
            "NEG.parentNotFound.noForecast.noDraw", "status=" + stMissing);

        ChoiceS0OfferStatus stEmptyId = StructuredChoiceS0Offered.TryGenerate(ctx, "", out s);
        ChoiceS0OfferStatus stNullId = StructuredChoiceS0Offered.TryGenerate(ctx, null, out s);
        R.Ok(stEmptyId == ChoiceS0OfferStatus.ParentNotFound && stNullId == ChoiceS0OfferStatus.ParentNotFound, "NEG.parentId.emptyOrNull.parentNotFound", "empty=" + stEmptyId + " null=" + stNullId);

        ChoiceS0OfferStatus stNullFile = StructuredChoiceS0Offered.Generate(ctx, null, "TL20", out s);
        R.Ok(stNullFile == ChoiceS0OfferStatus.TableNotLoaded && s != null && !s.IsResolved && s.FullPool.Count == 0 && s.Offered.Count == 0 && s.RngCalls == 0 && s.Draws == 0, "NEG.generate.nullFile.tableNotLoaded.noDraw", "status=" + stNullFile);

        var badSchema = new ChoiceS0FileDef { schema = "wf-choice-definition-s0-v0", version = 1, cards = _file.cards };
        var badVersion = new ChoiceS0FileDef { schema = StructuredChoiceS0Offered.Schema, version = 2, cards = _file.cards };
        var noCards = new ChoiceS0FileDef { schema = StructuredChoiceS0Offered.Schema, version = 1, cards = new ChoiceS0CardDef[0] };
        ChoiceS0OfferStatus stSchema = StructuredChoiceS0Offered.Generate(ctx, badSchema, "TL20", out s);
        ChoiceS0OfferStatus stVersion = StructuredChoiceS0Offered.Generate(ctx, badVersion, "TL20", out s);
        ChoiceS0OfferStatus stNoCards = StructuredChoiceS0Offered.Generate(ctx, noCards, "TL20", out s);
        R.Ok(stSchema == ChoiceS0OfferStatus.TableNotLoaded && stVersion == ChoiceS0OfferStatus.TableNotLoaded && stNoCards == ChoiceS0OfferStatus.TableNotLoaded, "NEG.generate.badSchema/badVersion/noCards.tableNotLoaded.noDraw", stSchema + "/" + stVersion + "/" + stNoCards);

        bool instBad1 = StructuredChoiceS0Offered.InstallDecoded(null);
        bool instBad2 = StructuredChoiceS0Offered.InstallDecoded(badSchema);
        bool instBad3 = StructuredChoiceS0Offered.InstallDecoded(noCards);
        R.Ok(!instBad1 && !instBad2 && !instBad3 && StructuredChoiceS0Offered.IsInstalled && StructuredChoiceS0Offered.InstalledCardCount == 1351, "NEG.installDecoded.rejectsNull/badSchema/empty.keepsInstalled1351", "count=" + StructuredChoiceS0Offered.InstalledCardCount);

        ChoiceS0OfferStatus stNoCtx = StructuredChoiceS0Offered.Generate(null, _file, "TL20", out s);
        R.Ok(stNoCtx == ChoiceS0OfferStatus.NoContext && s != null && s.Status == ChoiceS0OfferStatus.NoContext && !s.IsResolved && s.PlannedCount == -1 && s.FullPool.Count == 0 && s.Offered.Count == 0 && s.RngCalls == 0 && s.Draws == 0 && s.StartCursor == 0 && s.CursorAfter == 0, "NEG.nullCtx.resolvedShape.noContext.noThrow.noDraw", "status=" + stNoCtx);
        ChoiceS0OfferStatus stNoCtx2 = StructuredChoiceS0Offered.DrawOfferedFromPool(null, "SYN", 180, 3, new[] { "a", "b" }, out s);
        R.Ok(stNoCtx2 == ChoiceS0OfferStatus.NoContext && s != null && s.Offered.Count == 0 && s.Draws == 0 && s.RngCalls == 0, "NEG.nullCtx.lowLevel.noContext", "status=" + stNoCtx2);

        // 合成：specific 表非空但某项解不出 / 项为 null ⇒ SpecificEntryUnresolved，零 RNG、不静默丢项。
        var partial1 = Syn("SYN_SPEC_PARTIAL", 180, 2, "a", "");
        var partial2 = Syn("SYN_SPEC_NULLITEM", 180, 2, "a", "b", "c");
        partial2.filterSpecificCards[1] = null;
        var nullSpec = new ChoiceS0CardDef { id = "SYN_SPEC_NULLARRAY", name = "SYN_SPEC_NULLARRAY", targetsAffected = 180, maxTargets = 2, filterSpecificCards = null };
        var ta0Spec = Syn("SYN_TA0_WITH_SPEC", 0, 3, "a", "b", "c");
        ChoiceS0FileDef synNeg = SynFile(partial1, partial2, nullSpec, ta0Spec );
        ChoiceS0OfferStatus p1 = StructuredChoiceS0Offered.Generate(ctx, synNeg, "SYN_SPEC_PARTIAL", out s);
        bool okp1 = p1 == ChoiceS0OfferStatus.SpecificEntryUnresolved && s != null && s.Status == ChoiceS0OfferStatus.SpecificEntryUnresolved && !s.IsResolved && s.TargetsAffected == 180 && s.MaxTargets == 2 && s.FullPool.Count == 0 && s.Offered.Count == 0 && s.RngCalls == 0 && s.Draws == 0;
        ChoiceS0OfferStatus p2 = StructuredChoiceS0Offered.Generate(ctx, synNeg, "SYN_SPEC_NULLITEM", out s);
        bool okp2 = p2 == ChoiceS0OfferStatus.SpecificEntryUnresolved && s != null && s.Status == ChoiceS0OfferStatus.SpecificEntryUnresolved && !s.IsResolved && s.RngCalls == 0 && s.Draws == 0;
        R.Ok(okp1 && okp2, "NEG.specificEntry.unresolvedOrNullItem.indeterminateNotDropped.zeroRng", p1 + "/" + p2);

        ChoiceS0OfferStatus n0 = StructuredChoiceS0Offered.Generate(ctx, synNeg, "SYN_SPEC_NULLARRAY", out s);
        bool okn0 = n0 == ChoiceS0OfferStatus.DynamicPoolUnresolved && s != null && !s.IsResolved && s.TargetsAffected == 180 && s.MaxTargets == 2 && s.FullPool.Count == 0 && s.Offered.Count == 0 && s.RngCalls == 0 && s.Draws == 0;
        ChoiceS0OfferStatus t0 = StructuredChoiceS0Offered.Generate(ctx, synNeg, "SYN_TA0_WITH_SPEC", out s);
        bool okt0 = t0 == ChoiceS0OfferStatus.NotTa180 && s != null && !s.IsResolved && s.TargetsAffected == 0 && s.MaxTargets == 3 && s.FullPool.Count == 0 && s.Offered.Count == 0 && s.RngCalls == 0 && s.Draws == 0;
        R.Ok(okn0 && okt0, "NEG.synthetic.nullSpecificArray=>DynamicUnresolved; ta0WithSpecList=>NotTa180.zeroRng", n0 + "/" + t0);

        R.Ok(ctx.RandomNumbersIndex == 0 && ctx.Events.Count == 0 && ctx.Signals.Count == 0 && CtxState(ctx) == sb && ctx.RandomNumbers.SequenceEqual(tb), "NEG.afterAllRejects.ctxPristine.zeroRngConsumed", "cursor=" + ctx.RandomNumbersIndex + " events=" + ctx.Events.Count + " tableLen=" + ctx.RandomNumbers.Length);
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            R.Section("LOAD", delegate { SectionLoad(R); });
            if (_file != null)
            {
                R.Section("REPS", delegate { SectionRepresentatives(R); });
                R.Section("CLOSED_SETS", delegate { SectionClosedSets(R); });
                R.Section("BOUNDARIES", delegate { SectionBoundaries(R); });
                R.Section("CURSOR", delegate { SectionCursor(R); });
                R.Section("NEGATIVE", delegate { SectionNegative(R); });
            }
        }
        catch (Exception e)
        {
            R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            R.Finish();
        }
    }
}
