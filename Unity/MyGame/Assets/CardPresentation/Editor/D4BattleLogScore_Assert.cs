// D4BattleLogScore_Assert.cs — 会话451 施工子代理：SHELL-D4-013②「战斗记录每行 Score 为空」收口的 Editor 断言。
// 挂法（主对话统一接线，本文件不改宿主）：`MainMenuScene.RunCore` 里紧跟 `D4BorderSelect_Assert.Run()` 之后追加
//     D4BattleLogScore_Assert.Run(); _sink.Pass += D4BattleLogScore_Assert.Pass; _sink.Fail += D4BattleLogScore_Assert.Fail;
//
// ============================ 被测（产品） ============================
//   · `Shell/BattleLogScore.cs`：原版 `BattleLogPlayerDisplay.Initialize` 的格式化直译（数值 / 名称两支、V2/V3、ZeroBasedRank、2500 硬门槛）+
//     `Compute`（各模式本地生产数值表）+ `BuildMatch`（组装 `BattleLogData.Match`）。
//   · `Shell/LocalRankedLedger.cs`：🔶 本地离线排位账本（照原版假服务器 `WfOfflineProbe/Server/Ranked.cs` / `server.py` 移植，反暂停）。
//   · `Shell/RankedData.cs`：`localClassic / localFast` 状态持久化（`Save` 新字段）+ `SettleLocalLedger` / 自检口。
//   · `Shell/BattleLogData.cs`：`Match` 的 8 个新 int 字段（OwnExp/EnemyExp/OwnTotalExp/EnemyTotalExp/OwnGlobalRating/EnemyGlobalRating/Season/MatchType）。
//   · `Battle/BattleDriver.cs`：`RecordBattleLog()` → `BattleLogScore.BuildMatch`（+ `RecordBattleLogForTest` 自检缝，仿 `RecordVictoryForTest`）。
//
// ============================ 期望值来源（⛔ 不拿产品常量当期望） ============================
//   · 格式化：原版 Ghidra `d:/2/tools/decomp_full/BattleLogPlayerDisplay__Initialize.c` :71-79 / :121-186 / :209-268
//     + `all_strings.txt:8139` 字面量 `{0} ({1:+#;-#;0})`；下方真值表**写死字符串**。
//     🔴 零值口径（会话451 施工实测 + 主对话裁定）：严格照原版字面量 —— .NET 自定义数值格式里 0 走第三段 `0` ⇒ 零变化**不带符号**：
//        `1 (0)` / `987 (0)` / `10 (0)` / `13 (0)` / `120 (0)`；只有正数带 `+`（`1 (+1)` / `987 (+12)`）、负数带 `-`（`13 (-1)` / `987 (-12)`）。
//        此前设计稿/拍板稿把零变化误算成带 `+` 的零，已撤销；本表与 `BattleLogScore.FormatNumeric`（`+#;-#;0`）一致。
//   · 账本 12 步向量 / Elo 表 / 楼层表 / bot 哈希 / rollover / normalize：本会话用 `server.py` 的**临时只读副本**
//     （`_tmp_view/s451_agents/score_harness/ref_server_copy.py`）在内存里 `RANKED_PROMOTION_PAUSED=False` 调其源函数 `_ranked_apply_result` 等复算，
//     输出存 `_tmp_view/s451_agents/score_harness/ref_probe_out.txt`；C# 侧用独立控制台对拍（见报告）。本文件里的期望全是那份输出的硬编码。
//   · 各模式生产表：用户 2026-12-27 拍板 D1–D6（方案 `_tmp_view/s451_agents/score_design.md` §4.4）。
//
// ============================ 覆盖 ============================
//   F  纯格式化真值表（含负数 / 0 / EventXp 大者胜 / max(1,·) / 非默认文化下的 InvariantCulture 输出 / 左右不串字段）；
//      division 视图：V2非传奇=名称（en/zh）、V3非传奇=名称、传奇 V2/V3 数值、V3+ZeroBasedRank true 减 2500（含负数型直译）、
//      2500 硬门槛、Legacy/None=数值。
//   L  账本纯算法：12 步向量逐项 old/delta/new/opp/streak + 两侧文本；首局负（Iron）；非排位/平局完全不动；
//      段位阶梯 31 行 / 损失地板表 / Elo 表（含 ±1 下限钳位）/ bot 哈希表（含空名→AI、0 下限）/ 传奇护盾·下限·未知阵营 /
//      rollover 表 + 赛季注入自动滚动 / Normalize 清洗。
//   P  生产接线（经 `BattleDriver.RecordBattleLogForTest` → `BattleLogScore.BuildMatch` → `RankedData.SettleLocalLedger`，落临时档）：
//      Classic 排位三连胜 `1 (+1)`→`2 (+1)`→`4 (+2)` 且旧行快照不回溯；Iron 负 `4 (0)`；注入 14 分负 → `13 (-1)` / `14 (0)`；
//      Classic 非排位 old=13 → `13 (0)` 两边且账本不动；old=0 → `1 (0)`；练习两种模式 90 / 教程·选秀·其它 0；
//      小冲突 bot 默认 fast 账本（210，`1 (+1)`→`2 (+1)`）；平局零输入且 fast/classic 皆不动；联机空串+全 0；回放防御。
//   D  落盘往返（现行 Step 4 中央档，`LegacyMirrorOn` 默认 false）：`SaveCenter.OverrideRoot/BattleLogData.json` / `PlayerSeason.json` 盘上带 `_v` + payload 含新字段，文本+int 原样读回；localClassic/localFast 往返且旧字段不变、继续结算接着走；
//      旧档无新字段 JSON：战斗记录空串保持空、新 int 默认 0；旧 ranked.json（points=100/season=2）不播种新账本（首胜仍 `1 (+1)`）；
//      `ResetForTest` 清两份账本；录像兜底行（空录像目录）仍空。
//   S  源码静态补充：`RecordBattleLog` 走 `BattleLogScore.BuildMatch` 且不再写死空串；`FallbackRows` 仍空串；`ResetForTest` 清账本。
//
// ============================ 鉴别力（改坏哪里会红） ============================
//   · 只把 `""` 换成常量 `"1 (0)"` ⇒ P 段第二/三局、Skirmish 第二局、负分文本红；把 own 值镜像给 enemy ⇒ 除首局外 P 段敌方文本全红。
//   · 反暂停没做（跟假服务器 PromotionPaused=true 归零）⇒ 全部计分行期望 `1 (+1)` 实得 `1 (0)` 红；照抄假服务器 OwnExp=0 ⇒ `1 (0)` 红。
//   · 拿旧 `RankedData.Points`（host 里可能 100/13…）或旧 `_season=2` 播种 ⇒ D-L 段首胜期望 `1 (+1)`/Season=1 红。
//   · 把旧 `LossStreak` 当连胜用 ⇒ 第 3 胜不会 `4 (+2)` 红；连胜阈值写成 >2 而不是 >=2 ⇒ 同红。
//   · 非排位/平局/练习/其它还去改账本 ⇒ L/P 的不可变快照断言红；两本账互相串 ⇒ P-E / L 隔离断言红。
//   · 渲染时按当前分重算而不是存快照 ⇒ D 的往返与 P 旧行断言红。
//
// 会话451 宿主首跑（主对话 `_tmp_view/s451_accept/host_MainMenu_s451b.log`：本段 323 通过 / 7 失败）后的修正：
//   · L3「非排位回显文本」：产品 `Compute` 的 P-B1/B2/B3 全绿；红的是纯断言调用参数写错（把 old 当成了 XPChange）⇒ 已改 `FormatOwn(0, 0, rNoWin.Old)` 并打印实得。
//   · D-I/D-J 共 6 条：产品 SaveNow 日志显示中央档写入成功、其后 ReloadForTest 往返全绿；红的是断言去查 `*OverrideDir` 旧档镜像（`LegacyMirrorOn` 默认 false 不写）⇒ 改为查 `SaveCenter.PathOf(key)` 真实中央档文件 + `GetRaw` payload（并验 `_v` 信封），未放宽任何期望。
//
// ⚠️ 本文件是 Editor 断言（会话451 施工代理只跑过 typecheck，**没有**跑过 Unity 宿主/Player）；真实鼠标整局、真机日志与玩家真档仍需主对话实跑验收。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using CardPresentation;
using RuleEngine;
using UnityEngine;

public static class D4BattleLogScore_Assert
{
    const string P = "[D4-SCORE451] ";
    static readonly DivisionView NoDiv = new DivisionView();

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    // RunHost 拍下的 RankedData 注入态（SectionProduction 的 D-J 断言要用；finally 用局部快照还原）
    static RankedRank[] _savedRanks; static int _savedLegend; static Func<BattleLogData.Outcome, long> _savedDelta;

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话451 · 战斗记录 Score：原版格式化直译 + 🔶 本地离线排位账本（反暂停；非官方数值）· SHELL-D4-013② ===");
        RunSafe("F 格式化真值表", SectionFormat);
        RunSafe("L 账本纯算法", SectionLedger);
        RunHost();
        RunSafe("S 源码静态补充", SectionSource);
        Debug.Log(P + "=== D4BattleLogScore 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    static void RunSafe(string name, Action a)
    {
        try { a(); }
        catch (Exception e) { Ok(false, name + " 抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace); }
    }

    // ====================================================================================================================
    //  F · 原版格式化直译（纯函数）
    // ====================================================================================================================
    static void SectionFormat()
    {
        Debug.Log(P + "--- F · 原版 `BattleLogPlayerDisplay.Initialize` 格式化真值表（数值分支 / division 视图） ---");
        Fmt(0, 0, 0, NoDiv, "1 (0)", "全零输入（原版绝不显示 0 或空）");
        Fmt(0, 987, 12, NoDiv, "987 (+12)", "正数带 +");
        Fmt(0, 987, -12, NoDiv, "987 (-12)", "负数带 ASCII -");
        Fmt(0, 987, 0, NoDiv, "987 (0)", "0 不带符号");
        Fmt(120, 99, 120, NoDiv, "120 (+120)", "EventXp=120 压过 RankedRating=99");
        Fmt(99, 120, 120, NoDiv, "120 (+120)", "RankedRating=120 压过 EventXp=99");
        Fmt(0, 0, -12, NoDiv, "1 (-12)", "base 夹到 1；负 change 原样入括号");
        Fmt(0, 1, 0, NoDiv, "1 (0)", "RankedRating=1");
        Fmt(0, -5, 0, NoDiv, "1 (0)", "负 RankedRating 仍夹到 1");
        Fmt(0, 12345, 1234, NoDiv, "12345 (+1234)", "大数不分组");
        Fmt(0, 987, 1, NoDiv, "987 (+1)", "单枚 delta 带 +");
        Fmt(0, 121, -1, NoDiv, "121 (-1)", "单枚负 delta");

        // ---- 左右各自三元组：FormatOwn / FormatEnemy 的字段映射 ----
        Ok(BattleLogScore.FormatOwn(12, 120, 99, NoDiv) == "120 (+12)", "F own 映射：OwnExp→XPChange=12、OwnTotalExp→EventXp=120、OwnGlobalRating→RankedRating=99 ⇒ 「120 (+12)」 实得「" + BattleLogScore.FormatOwn(12, 120, 99, NoDiv) + "」");
        Ok(BattleLogScore.FormatEnemy(12, 120, 99, NoDiv) == "120 (+12)", "F enemy 同形映射 ⇒ 「120 (+12)」 实得「" + BattleLogScore.FormatEnemy(12, 120, 99, NoDiv) + "」");
        string ownT = BattleLogScore.FormatOwn(7, 0, 150, NoDiv), foeT = BattleLogScore.FormatEnemy(0, 0, 83, NoDiv);
        Ok(ownT == "150 (+7)" && foeT == "83 (0)", "F 左右不串字段：own{exp=7,total=0,rating=150}→「150 (+7)」 enemy{exp=0,total=0,rating=83}→「83 (0)」 实得「" + ownT + "」/「" + foeT + "」");
        Ok(BattleLogScore.FormatOwn(0, 0, 150, NoDiv) == "150 (0)" && BattleLogScore.FormatEnemy(0, 0, 150, NoDiv) == "150 (0)", "F 同值两边各自算出同文（不是一边抄一边）");

        // ---- 非默认文化：输出仍是 InvariantCulture 的 ASCII 符号 / 不分组 ----
        var prevCulture = Thread.CurrentThread.CurrentCulture;
        try
        {
            var weird = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            weird.NumberFormat.NegativeSign = "~";
            weird.NumberFormat.PositiveSign = "!";
            weird.NumberFormat.NumberGroupSeparator = "_";
            weird.NumberFormat.NumberDecimalSeparator = ",";
            Thread.CurrentThread.CurrentCulture = weird;
            string neg = BattleLogScore.FormatNumeric(987, -12), big = BattleLogScore.FormatNumeric(12345, 1234);
            Ok(neg == "987 (-12)", "F InvariantCulture：当前线程 NegativeSign 改成 `~` 后仍输出「987 (-12)」实得「" + neg + "」");
            Ok(big == "12345 (+1234)", "F InvariantCulture：当前线程换分组符后仍输出「12345 (+1234)」实得「" + big + "」");
        }
        finally { Thread.CurrentThread.CurrentCulture = prevCulture; }

        // ---- division 视图（原版 V2/V3 分支直译；生产恒 NoDiv） ----
        var ironEn = BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V2Only, false, "Iron", "I");
        var ironZh = BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V2Only, false, "铁", "I");
        var diaEn = BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V3, false, "Diamond", "V");
        Fmt(0, 87, 1, ironEn, "Iron I", "V2Only 非传奇 → 名称分支（en）");
        Fmt(0, 87, 1, ironZh, "铁 I", "V2Only 非传奇 → 名称分支（zh）");
        Fmt(0, 0, 0, ironZh, "铁 I", "全零输入 + 非传奇 division ⇒ 名称分支（原版离线实拍 `铁 I` 那一支，不是 1 (0)）");
        Fmt(0, 119, 3, diaEn, "Diamond V", "V3 非传奇 rating119（边界）→ 名称分支");
        Fmt(0, 119, 3, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V3, true, "Diamond", "V"), "119 (+3)", "V3 + IsLegendary=true 但 rating119<2500：legendary 支 ⇒ 数值（ZeroBasedRank=false）");
        Fmt(0, 120, 0, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V2Only, true, "Iron", "I"), "120 (0)", "V2Only + IsLegendary=true（0–120 标尺传奇）→ 数值分支");
        Fmt(0, 120, 0, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V3, true, "Iron", "I"), "120 (0)", "V3 + IsLegendary=true + ZeroBasedRank=false → 数值 `120 (0)`（不扣 2500）");
        Fmt(0, 2499, 5, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V2Only, false, "Diamond", "V"), "Diamond V", "V2Only 非传奇 rating2499（边界−1）→ 仍是名称分支");
        Fmt(0, 2500, 5, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V2Only, false, "Diamond", "V"), "2500 (+5)", "rating≥2500 硬门槛：即使 division.IsLegendary=false 也走数值（V2 不减 2500）");
        Fmt(0, 2500, 5, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V3, false, "Diamond", "V"), "2500 (+5)", "V3 + rating2500 + ZeroBasedRank=false → 数值 `2500 (+5)`");
        Fmt(0, 987, 12, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.Legacy, true, "Iron", "I"), "987 (+12)", "Legacy（非 V2 族）即使 IsLegendary → 数值");
        Fmt(0, 987, 12, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.Legacy, false, "Iron", "I"), "987 (+12)", "Legacy 非传奇 → 数值");
        Fmt(0, 300, 1, new DivisionView { Present = false, Shape = BattleLogData.RankDivisionShape.V2Only, IsLegendary = false, DivisionLabel = "Iron", RankLabel = "I" }, "300 (+1)", "Present=false（division==null）⇒ 数值，哪怕残留 shape/labels");
        Fmt(0, 300, 1, new DivisionView { Present = true, Shape = BattleLogData.RankDivisionShape.None, IsLegendary = false, DivisionLabel = "Iron", RankLabel = "I" }, "300 (+1)", "Present=true 但 Shape=None（非 V2 族）⇒ 数值");

        bool savedZeroBased = BattleLogScore.ZeroBasedRank;
        try
        {
            BattleLogScore.ZeroBasedRank = true;
            var v3Leg = BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V3, true, "Iron", "I");
            Fmt(0, 2512, 3, v3Leg, "12 (+3)", "ZeroBasedRank=true · V3 传奇 currentRating=2512 → 显示 2512−2500=12 (+3)");
            Fmt(0, 120, 0, v3Leg, "-2380 (0)", "ZeroBasedRank=true · V3 IsLegendary=true 且 rating120 → 直译 120−2500=-2380（只验直译；原版离线该开关恒 false，生产永不启用）");
            Fmt(0, 2500, 0, v3Leg, "0 (0)", "ZeroBasedRank=true · V3 currentRating=2500 → 0 (0)（硬门槛支）");
            Fmt(0, 300, 1, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V2Only, true, "Iron", "I"), "300 (+1)", "ZeroBasedRank=true 但 V2Only（非 V3）⇒ 不减 2500");
            Fmt(0, 119, 2, BattleLogScore.MakeDivisionView(BattleLogData.RankDivisionShape.V3, false, "Diamond", "V"), "Diamond V", "ZeroBasedRank=true · V3 非传奇 rating119 → 仍名称分支（cVar4=0）");
        }
        finally { BattleLogScore.ZeroBasedRank = savedZeroBased; }
        Ok(!BattleLogScore.ZeroBasedRank, "F finally：ZeroBasedRank 已还原为 false");
    }

    static void Fmt(int totalExp, int ranked, int change, DivisionView div, string want, string what)
    {
        string got = BattleLogScore.FormatScore(totalExp, ranked, change, div);
        Ok(got == want, "F " + what + " → 期望「" + want + "」实得「" + got + "」");
    }

    // ====================================================================================================================
    //  L · 本地离线排位账本纯算法（期望 = server.py 源函数反暂停复算，硬编码）
    // ====================================================================================================================
    static void SectionLedger()
    {
        Debug.Log(P + "--- L · 账本纯算法：12 步向量 / 首局负 / 不可变 / 阶梯·地板·Elo·哈希 / 护盾·下限 / rollover / normalize ---");

        // ---- L1 · 12 步向量（classic 干净账本；isRanked=true；对手名非空不影响非传奇的 opp=old） ----
        // 期望来自 ref_probe_out.txt「12-step vector」。
        bool[] wins = { true, true, true, true, true, true, false, true, true, true, false, false };
        int[] eOld = { 0, 1, 2, 4, 6, 8, 10, 10, 11, 12, 14, 13 };
        int[] eDelta = { 1, 1, 2, 2, 2, 2, 0, 1, 1, 2, -1, 0 };
        int[] eNew = { 1, 2, 4, 6, 8, 10, 10, 11, 12, 14, 13, 13 };
        int[] eOpp = { 0, 1, 2, 4, 6, 8, 10, 10, 11, 12, 14, 13 };
        int[] eStreak = { 1, 2, 3, 4, 5, 6, 0, 1, 2, 3, 0, 0 };
        string[] eOwnTxt = { "1 (+1)", "2 (+1)", "4 (+2)", "6 (+2)", "8 (+2)", "10 (+2)", "10 (0)", "11 (+1)", "12 (+1)", "14 (+2)", "13 (-1)", "13 (0)" };
        string[] eFoeTxt = { "1 (0)", "1 (0)", "2 (0)", "4 (0)", "6 (0)", "8 (0)", "10 (0)", "10 (0)", "11 (0)", "12 (0)", "14 (0)", "13 (0)" };
        var st = LocalRankedLedger.Fresh();
        for (int i = 0; i < 12; i++)
        {
            var oc = wins[i] ? LocalLedgerOutcome.Victory : LocalLedgerOutcome.Defeat;
            var res = LocalRankedLedger.Apply(st, oc, true, "UM46", "Kaelen", "AI", 1);
            string tag = "L1 步" + (i + 1) + (wins[i] ? "胜" : "负");
            Ok(res.Old == eOld[i] && res.Delta == eDelta[i] && res.New == eNew[i] && res.Opp == eOpp[i] && res.Streak == eStreak[i] && res.Changed && res.InLegend == false && res.Season == 1 && !res.RolledOver,
                tag + " 数值：期望 old=" + eOld[i] + " delta=" + eDelta[i] + " new=" + eNew[i] + " opp=" + eOpp[i] + " streak=" + eStreak[i] + " season=1｜实得 old=" + res.Old + " delta=" + res.Delta + " new=" + res.New + " opp=" + res.Opp + " streak=" + res.Streak + " changed=" + res.Changed + " season=" + res.Season);
            string ownTxt = BattleLogScore.FormatOwn(res.Delta, 0, res.New, NoDiv);
            string foeTxt = BattleLogScore.FormatEnemy(0, 0, res.Opp, NoDiv);
            Ok(ownTxt == eOwnTxt[i] && foeTxt == eFoeTxt[i], tag + " 文本：期望 own=「" + eOwnTxt[i] + "」enemy=「" + eFoeTxt[i] + "」｜实得 own=「" + ownTxt + "」enemy=「" + foeTxt + "」");
        }
        Ok(st.rating == 13 && st.maxRating == 14 && st.wins == 9 && st.losses == 3 && st.streak == 0 && st.draws == 0 && st.season == 1,
            "L1 12 步后状态：期望 rating=13 max=14 wins=9 losses=3 streak=0 draws=0 season=1｜实得 rating=" + st.rating + " max=" + st.maxRating + " wins=" + st.wins + " losses=" + st.losses + " streak=" + st.streak + " draws=" + st.draws + " season=" + st.season);
        Ok(Map(st.byArmy, "Ultramarines") == 13 && Map(st.byArmyMax, "Ultramarines") == 14,
            "L1 byArmy/byArmyMax（Ultramarines）：期望 13 / 14｜实得 " + Map(st.byArmy, "Ultramarines") + " / " + Map(st.byArmyMax, "Ultramarines"));

        // ---- L2 · 首局负（Iron：分不动、delta 0；仍计入 losses 且 Changed=true） ----
        var stLoss = LocalRankedLedger.Fresh();
        var resL = LocalRankedLedger.Apply(stLoss, LocalLedgerOutcome.Defeat, true, "UM46", "Kaelen", "AI", 1);
        Ok(resL.Old == 0 && resL.Delta == 0 && resL.New == 0 && resL.Opp == 0 && resL.Streak == 0 && resL.Changed && !resL.ShieldUsed && !resL.InLegend,
            "L2 首局负（Iron @0）：期望 old0 delta0 new0 opp0 streak0 changed=true｜实得 old=" + resL.Old + " delta=" + resL.Delta + " new=" + resL.New + " opp=" + resL.Opp + " streak=" + resL.Streak + " changed=" + resL.Changed);
        Ok(stLoss.rating == 0 && stLoss.wins == 0 && stLoss.losses == 1 && stLoss.streak == 0 && stLoss.maxRating == 0, "L2 首局负后账本：rating0 wins0 losses1 streak0 max0｜实得 rating=" + stLoss.rating + " wins=" + stLoss.wins + " losses=" + stLoss.losses + " streak=" + stLoss.streak + " max=" + stLoss.maxRating);
        Ok(BattleLogScore.FormatOwn(resL.Delta, 0, resL.New, NoDiv) == "1 (0)" && BattleLogScore.FormatEnemy(0, 0, resL.Opp, NoDiv) == "1 (0)", "L2 首局负文本：两边均「1 (0)」（不能只靠胜负变号）");

        // ---- L3 · 非排位 / 平局：完全不动任何字段 ----
        var frozen = SampleState(37, 45, 5, 2, 1, 3, "Ultramarines", 1);
        var beforeF = LocalRankedLedger.Copy(frozen);
        var rNoWin = LocalRankedLedger.Apply(frozen, LocalLedgerOutcome.Victory, false, "UM46", "Kaelen", "AI", 1);
        string whyF = "";
        Ok(rNoWin.Old == 37 && rNoWin.Delta == 0 && rNoWin.New == 37 && rNoWin.Opp == 37 && rNoWin.Streak == 3 && !rNoWin.Changed && rNoWin.Season == 1 && SameState(frozen, beforeF, out whyF),
            "L3 非排位(true opponent) 胜：只回显 old37 delta0 new37 opp37 streak3 changed=false 且状态逐字段不变｜" + whyF);
        var rNoLose = LocalRankedLedger.Apply(frozen, LocalLedgerOutcome.Defeat, false, "UM46", "Kaelen", "AI", 1);
        Ok(rNoLose.Old == 37 && rNoLose.Delta == 0 && rNoLose.New == 37 && rNoLose.Opp == 37 && rNoLose.Streak == 3 && !rNoLose.Changed && SameState(frozen, beforeF, out whyF),
            "L3 非排位 负：同样完全不动｜" + whyF);
        var rDraw = LocalRankedLedger.Apply(frozen, LocalLedgerOutcome.Draw, true, "UM46", "Kaelen", "AI", 1);
        Ok(rDraw.Old == 37 && rDraw.Delta == 0 && rDraw.New == 37 && rDraw.Opp == 37 && rDraw.Streak == 3 && !rDraw.Changed && SameState(frozen, beforeF, out whyF),
            "L3 平局（isRanked=true）：不调账本——分/连胜/胜负场全不动、changed=false｜" + whyF);
        var rDrawUnranked = LocalRankedLedger.Apply(frozen, LocalLedgerOutcome.Draw, false, "UM46", "Kaelen", "AI", 1);
        Ok(!rDrawUnranked.Changed && SameState(frozen, beforeF, out whyF), "L3 平局 + 非排位：不动｜" + whyF);
        // 平局也不触发 rollover（即使赛季已过期）
        var rDrawOldSeason = LocalRankedLedger.Apply(frozen, LocalLedgerOutcome.Draw, true, "UM46", "Kaelen", "AI", 2);
        Ok(!rDrawOldSeason.Changed && frozen.season == 1 && SameState(frozen, beforeF, out whyF), "L3 平局不触发赛季 rollover（season 仍 1）｜" + whyF);
        // 非排位回显的三元组 = (XPChange=0, EventXp=0, RankedRating=old) ⇒ FormatOwn 的实参必须是 (ownExp=0, ownTotalExp=0, ownGlobalRating=rNoWin.Old)。
        // ⚠️ 会话451 首跑修正：原来误写成 FormatOwn(rNoWin.Old, 0, rNoWin.New) = 把 old 当成 XPChange(+37) ⇒ 会算出 `37 (+37)`；Compute 的 P-B1/B3 生产路径本来就是对的。
        string l3Own = BattleLogScore.FormatOwn(0, 0, rNoWin.Old, NoDiv), l3Foe = BattleLogScore.FormatEnemy(0, 0, rNoWin.Opp, NoDiv);
        Ok(l3Own == "37 (0)" && l3Foe == "37 (0)", "L3 非排位回显文本：输入 own{exp=0,total=0,rating=" + rNoWin.Old + "} enemy{exp=0,total=0,rating=" + rNoWin.Opp + "} ⇒ 两边「37 (0)」｜实得「" + l3Own + "」/「" + l3Foe + "」");

        // ---- L4 · 段位阶梯（31 行）与损失地板表 ----
        int[] wantMmr = { 0, 2, 4, 6, 8, 10, 13, 16, 19, 22, 25, 29, 33, 37, 41, 45, 50, 55, 60, 65, 70, 75, 80, 85, 90, 95, 100, 105, 110, 115, 120 };
        int[] gotMmr = LocalRankedLedger.MmrTableForTest();
        bool mmrOk = gotMmr.Length == 31 && wantMmr.Length == 31;
        if (mmrOk) for (int i = 0; i < 31; i++) if (gotMmr[i] != wantMmr[i]) { mmrOk = false; break; }
        Ok(mmrOk, "L4 段位累计荣誉表（30 行 + 传奇行=31）：期望 [" + string.Join(",", wantMmr) + "]｜实得 [" + string.Join(",", gotMmr) + "]");

        int[] fp = { 0, 1, 2, 8, 10, 11, 13, 14, 16, 22, 24, 25, 26, 29, 30, 37, 41, 45, 46, 47, 50, 60, 65, 70, 95, 100, 110, 114, 115, 119, 120, 121, 130 };
        int[] ff = { 0, -1, -1, -1, 10, 10, 13, 13, 16, 22, 22, 25, 25, 25, 25, 25, 25, 45, 45, 45, 45, 45, 45, 70, 95, 95, 95, 95, 95, 95, 120, 120, 120 };
        for (int i = 0; i < fp.Length; i++)
        {
            int got = LocalRankedLedger.LossFloorForTest(fp[i]);
            Ok(got == ff[i], "L4 LossFloor(" + fp[i] + ")：期望 " + ff[i] + "（-1=Iron 本局不掉；0/正=最低可到）｜实得 " + got);
        }
        int div, rank; bool plr;
        int rowMmr = LocalRankedLedger.RankOfForTest(14, out div, out rank, out plr);
        Ok(div == 2 && rank == 2 && rowMmr == 13 && plr, "L4 RowFor(14) 期望 D2-R2 mmr13 preventLosingRank=true｜实得 D" + div + "-R" + rank + " mmr" + rowMmr + " plr=" + plr);
        rowMmr = LocalRankedLedger.RankOfForTest(29, out div, out rank, out plr);
        Ok(div == 3 && rank == 2 && rowMmr == 29 && !plr, "L4 RowFor(29) 期望 D3-R2 mmr29 preventLosingRank=false｜实得 D" + div + "-R" + rank + " mmr" + rowMmr + " plr=" + plr);
        rowMmr = LocalRankedLedger.RankOfForTest(120, out div, out rank, out plr);
        Ok(div == 7 && rank == 1 && rowMmr == 120, "L4 RowFor(120) 取传奇行（mmr120 与 Diamond V 同分，最后一行胜出）｜实得 D" + div + "-R" + rank + " mmr" + rowMmr);

        // 实际「负一局」的结果（floor 语义落到 new/delta）
        int[,] lossCases = { { 0, 0, 0 }, { 1, 1, 0 }, { 8, 8, 0 }, { 10, 10, 0 }, { 11, 10, -1 }, { 13, 13, 0 }, { 14, 13, -1 }, { 16, 16, 0 }, { 24, 23, -1 }, { 26, 25, -1 }, { 29, 28, -1 }, { 46, 45, -1 }, { 47, 46, -1 }, { 50, 49, -1 }, { 100, 99, -1 }, { 110, 109, -1 }, { 115, 114, -1 }, { 119, 118, -1 } };
        for (int i = 0; i < lossCases.GetLength(0); i++)
        {
            int start = lossCases[i, 0];
            var s = LocalRankedLedger.Fresh(); s.rating = start; s.maxRating = start; s.streak = 4; s.wins = 6;
            var rr = LocalRankedLedger.Apply(s, LocalLedgerOutcome.Defeat, true, "UM46", "Kaelen", "AI", 1);
            Ok(rr.Old == start && rr.New == lossCases[i, 1] && rr.Delta == lossCases[i, 2] && rr.Streak == 0 && s.rating == lossCases[i, 1] && s.maxRating == Math.Max(start, lossCases[i, 1]),
                "L4 负局 @rating=" + start + "：期望 new=" + lossCases[i, 1] + " delta=" + lossCases[i, 2] + " streak=0 maxRating≥" + start + "｜实得 new=" + rr.New + " delta=" + rr.Delta + " streak=" + rr.Streak + " maxRating=" + s.maxRating);
        }

        // ---- L5 · 传奇 Elo（K=32；server.py `_elo_delta` 复算表） ----
        int[,] elo = { { 120, 120, 16, -16 }, { 130, 130, 16, -16 }, { 130, 100, 15, -17 }, { 130, 180, 18, -14 }, { 120, 50, 13, -19 }, { 500, 300, 8, -24 }, { 200, 900, 31, -1 }, { 620, 100, 2, -30 }, { 121, 0, 11, -21 }, { 130, 140, 16, -16 } };
        for (int i = 0; i < elo.GetLength(0); i++)
        {
            int my = elo[i, 0], op = elo[i, 1];
            int gw = LocalRankedLedger.EloDeltaForTest(my, op, true), gl = LocalRankedLedger.EloDeltaForTest(my, op, false);
            Ok(gw == elo[i, 2] && gl == elo[i, 3], "L5 EloDelta(my=" + my + ",opp=" + op + ")：期望 胜 " + elo[i, 2] + " / 负 " + elo[i, 3] + "｜实得 胜 " + gw + " / 负 " + gl);
        }
        Ok(LocalRankedLedger.EloDeltaForTest(10000, 0, true) == 1, "L5 Elo 胜至少 +1（my 远高于 opp，raw≈0 ⇒ 钳到 +1）实得 " + LocalRankedLedger.EloDeltaForTest(10000, 0, true));
        Ok(LocalRankedLedger.EloDeltaForTest(0, 10000, false) == -1, "L5 Elo 负至少 −1（my 远低于 opp，raw≈0 ⇒ 钳到 −1）实得 " + LocalRankedLedger.EloDeltaForTest(0, 10000, false));

        // ---- L6 · bot 名哈希（🔶 自设计；server.py `_bot_opponent_rating` 复算表） ----
        string[] hashNames = { "AI", "Kaelen", "Kaelen Vorr", "Ghazghkull Thraka", "Bot", "AA", "BS", "", null, "Kaelen", "Kaelen Vorr", "Kaelen" };
        int[] hashMy = { 120, 120, 120, 120, 120, 120, 120, 120, 120, 130, 130, 200 };
        int[] hashWant = { 130, 167, 151, 11, 142, 122, 0, 130, 130, 177, 161, 247 };
        for (int i = 0; i < hashNames.Length; i++)
        {
            int got = LocalRankedLedger.BotOpponentRatingForTest(hashNames[i], hashMy[i]);
            Ok(got == hashWant[i], "L6 BotOpponentRating(" + (hashNames[i] == null ? "<null>" : "「" + hashNames[i] + "」") + ", my=" + hashMy[i] + ")：期望 " + hashWant[i] + "｜实得 " + got);
        }
        Ok(LocalRankedLedger.BotOpponentRatingForTest("Kaelen", 120) == LocalRankedLedger.BotOpponentRatingForTest("Kaelen", 120), "L6 同对手稳定（两次同值）");

        // ---- L7 · 传奇：护盾 / 下限 / 未知阵营 / 增分 ----
        const string KL = "Kaelen";
        var g0 = LegendState(120, 0);
        var rW = LocalRankedLedger.Apply(g0, LocalLedgerOutcome.Victory, true, "UM46", KL, "AI", 1);
        Ok(rW.Old == 120 && rW.Delta == 18 && rW.New == 138 && rW.Opp == 167 && rW.Streak == 1 && rW.InLegend && rW.Changed && !rW.ShieldUsed && !rW.RolledOver,
            "L7 传奇胜 @120 vs 「Kaelen」：期望 old120 delta+18 new138 opp167 streak1 inLegend true｜实得 old=" + rW.Old + " delta=" + rW.Delta + " new=" + rW.New + " opp=" + rW.Opp + " streak=" + rW.Streak + " inLegend=" + rW.InLegend);
        Ok(g0.rating == 138 && g0.maxRating == 138 && g0.wins == 1 && g0.losses == 0 && g0.streak == 1 && Map(g0.byArmy, "Ultramarines") == 138 && Map(g0.byArmyMax, "Ultramarines") == 138 && g0.shields.Length == 0,
            "L7 传奇胜后状态：rating138 max138 wins1 losses0 streak1 byArmy[UM]138 byArmyMax[UM]138 无盾消耗｜实得 rating=" + g0.rating + " max=" + g0.maxRating + " wins=" + g0.wins + " losses=" + g0.losses + " streak=" + g0.streak + " byArmy[UM]=" + Map(g0.byArmy, "Ultramarines") + " byArmyMax[UM]=" + Map(g0.byArmyMax, "Ultramarines") + " shields=" + g0.shields.Length);
        Ok(BattleLogScore.FormatOwn(rW.Delta, 0, rW.New, NoDiv) == "138 (+18)" && BattleLogScore.FormatEnemy(0, 0, rW.Opp, NoDiv) == "167 (0)", "L7 传奇胜文本：期望own「138 (+18)」enemy「167 (0)」｜实得「" + BattleLogScore.FormatOwn(rW.Delta, 0, rW.New, NoDiv) + "」/「" + BattleLogScore.FormatEnemy(0, 0, rW.Opp, NoDiv) + "」");

        var g1 = LegendState(130, 2);
        var rL1 = LocalRankedLedger.Apply(g1, LocalLedgerOutcome.Defeat, true, "UM46", KL, "AI", 1);
        Ok(rL1.Old == 130 && rL1.Delta == 0 && rL1.New == 130 && rL1.Opp == 177 && rL1.Streak == 0 && rL1.ShieldUsed && rL1.Changed && rL1.InLegend,
            "L7 传奇负#1 @130（护盾 2→1）：期望 old130 delta0 new130 opp177 streak0 shieldUsed true｜实得 old=" + rL1.Old + " delta=" + rL1.Delta + " new=" + rL1.New + " opp=" + rL1.Opp + " streak=" + rL1.Streak + " shieldUsed=" + rL1.ShieldUsed);
        Ok(g1.rating == 130 && g1.maxRating == 130 && g1.losses == 1 && g1.streak == 0 && g1.shieldsSeason == 1 && Map(g1.shields, "Ultramarines") == 1 && Map(g1.byArmy, "Ultramarines") == 130 && Map(g1.byArmyMax, "Ultramarines") == 130,
            "L7 护盾#1 后状态：rating130 losses1 shields[UM]=1 shieldsSeason1 byArmy[UM]130 byArmyMax[UM]130｜实得 rating=" + g1.rating + " losses=" + g1.losses + " shields[UM]=" + Map(g1.shields, "Ultramarines") + " shieldsSeason=" + g1.shieldsSeason + " byArmy[UM]=" + Map(g1.byArmy, "Ultramarines") + " byArmyMax[UM]=" + Map(g1.byArmyMax, "Ultramarines"));
        var rL2 = LocalRankedLedger.Apply(g1, LocalLedgerOutcome.Defeat, true, "UM46", KL, "AI", 1);
        Ok(rL2.Old == 130 && rL2.Delta == 0 && rL2.New == 130 && rL2.Opp == 177 && rL2.Streak == 0 && rL2.ShieldUsed && Map(g1.shields, "Ultramarines") == 0 && g1.losses == 2 && g1.rating == 130,
            "L7 传奇负#2 @130（护盾 1→0）：期望 delta0 new130 opp177 shieldUsed true shields[UM]=0 losses2｜实得 delta=" + rL2.Delta + " new=" + rL2.New + " opp=" + rL2.Opp + " shieldUsed=" + rL2.ShieldUsed + " shields[UM]=" + Map(g1.shields, "Ultramarines") + " losses=" + g1.losses);
        Ok(BattleLogScore.FormatOwn(rL2.Delta, 0, rL2.New, NoDiv) == "130 (0)" && BattleLogScore.FormatEnemy(0, 0, rL2.Opp, NoDiv) == "177 (0)", "L7 护盾局文本：期望「130 (0)」/「177 (0)」｜实得「" + BattleLogScore.FormatOwn(rL2.Delta, 0, rL2.New, NoDiv) + "」/「" + BattleLogScore.FormatEnemy(0, 0, rL2.Opp, NoDiv) + "」");
        var rL3 = LocalRankedLedger.Apply(g1, LocalLedgerOutcome.Defeat, true, "UM46", KL, "AI", 1);
        Ok(rL3.Old == 130 && rL3.Delta == -10 && rL3.New == 120 && rL3.Opp == 177 && rL3.Streak == 0 && !rL3.ShieldUsed && rL3.Changed && g1.rating == 120 && g1.maxRating == 130 && g1.losses == 3 && Map(g1.shields, "Ultramarines") == 0 && Map(g1.byArmy, "Ultramarines") == 120 && Map(g1.byArmyMax, "Ultramarines") == 130,
            "L7 传奇负#3 @130（盾尽）：期望 old130 delta−10 new120 opp177 shieldUsed false maxRating130 byArmy[UM]120 byArmyMax[UM]130 losses3｜实得 old=" + rL3.Old + " delta=" + rL3.Delta + " new=" + rL3.New + " opp=" + rL3.Opp + " shieldUsed=" + rL3.ShieldUsed + " rating=" + g1.rating + " maxRating=" + g1.maxRating + " byArmy[UM]=" + Map(g1.byArmy, "Ultramarines") + " byArmyMax[UM]=" + Map(g1.byArmyMax, "Ultramarines") + " losses=" + g1.losses);
        Ok(BattleLogScore.FormatOwn(rL3.Delta, 0, rL3.New, NoDiv) == "120 (-10)" && BattleLogScore.FormatEnemy(0, 0, rL3.Opp, NoDiv) == "177 (0)", "L7 盾尽负文本：期望「120 (-10)」/「177 (0)」｜实得「" + BattleLogScore.FormatOwn(rL3.Delta, 0, rL3.New, NoDiv) + "」/「" + BattleLogScore.FormatEnemy(0, 0, rL3.Opp, NoDiv) + "」");
        var rL4 = LocalRankedLedger.Apply(g1, LocalLedgerOutcome.Defeat, true, "GOF5", KL, "AI", 1);
        Ok(rL4.Old == 120 && rL4.Delta == 0 && rL4.New == 120 && rL4.Opp == 167 && rL4.ShieldUsed && Map(g1.shields, "Ultramarines") == 0 && Map(g1.shields, "Goff") == 1 && Map(g1.byArmy, "Goff") == 120 && Map(g1.byArmyMax, "Goff") == 120 && Map(g1.byArmy, "Ultramarines") == 120,
            "L7 换阵营 GOF5 @120：新阵营护盾独立（Goff 2→1）⇒ shieldUsed true delta0 new120 opp167；byArmy[Goff]120 max120、UM 保持120｜实得 delta=" + rL4.Delta + " new=" + rL4.New + " opp=" + rL4.Opp + " shieldUsed=" + rL4.ShieldUsed + " shields[UM]=" + Map(g1.shields, "Ultramarines") + " shields[Goff]=" + Map(g1.shields, "Goff") + " byArmy[Goff]=" + Map(g1.byArmy, "Goff") + " byArmyMax[Goff]=" + Map(g1.byArmyMax, "Goff"));

        var g2 = LegendState(121, 0); g2.shields = new[] { new LocalRankedArmyInt { army = "Ultramarines", value = 0 } }; g2.shieldsSeason = 1;
        var rFloor121 = LocalRankedLedger.Apply(g2, LocalLedgerOutcome.Defeat, true, "UM46", KL, "AI", 1);
        Ok(rFloor121.Old == 121 && rFloor121.Delta == -1 && rFloor121.New == 120 && rFloor121.Opp == 168 && !rFloor121.ShieldUsed && rFloor121.Changed && g2.rating == 120 && g2.maxRating == 121 && Map(g2.byArmy, "Ultramarines") == 120 && Map(g2.byArmyMax, "Ultramarines") == 120,
            "L7 传奇下限 @121（盾=0）：Elo −17 → new=max(120,104)=120，delta=new−old=−1；opp=BotOpp(「Kaelen」,121)=168；maxRating 留 121；byArmy[UM]120 max120｜实得 old=" + rFloor121.Old + " delta=" + rFloor121.Delta + " new=" + rFloor121.New + " opp=" + rFloor121.Opp + " shieldUsed=" + rFloor121.ShieldUsed + " rating=" + g2.rating + " maxRating=" + g2.maxRating + " byArmy[UM]=" + Map(g2.byArmy, "Ultramarines") + " byArmyMax[UM]=" + Map(g2.byArmyMax, "Ultramarines"));
        Ok(BattleLogScore.FormatOwn(rFloor121.Delta, 0, rFloor121.New, NoDiv) == "120 (-1)", "L7 下限负文本：期望「120 (-1)」｜实得「" + BattleLogScore.FormatOwn(rFloor121.Delta, 0, rFloor121.New, NoDiv) + "」");

        var g3 = LegendState(120, 0); g3.shields = new[] { new LocalRankedArmyInt { army = "Ultramarines", value = 0 } }; g3.shieldsSeason = 1;
        var rFloor120 = LocalRankedLedger.Apply(g3, LocalLedgerOutcome.Defeat, true, "UM46", KL, "AI", 1);
        Ok(rFloor120.Old == 120 && rFloor120.Delta == 0 && rFloor120.New == 120 && rFloor120.Opp == 167 && !rFloor120.ShieldUsed && rFloor120.Changed && g3.losses == 1,
            "L7 传奇下限 @120（盾=0，不是护盾局）：Elo 负但 new=max(120,·)=120 ⇒ delta=0；opp=167；losses 仍 +1｜实得 delta=" + rFloor120.Delta + " new=" + rFloor120.New + " opp=" + rFloor120.Opp + " shieldUsed=" + rFloor120.ShieldUsed + " losses=" + g3.losses);

        string[] unknownHeroes = { "MECH01", "", null };
        foreach (var uh in unknownHeroes)
        {
            var g4 = LegendState(130, 0);
            var rU = LocalRankedLedger.Apply(g4, LocalLedgerOutcome.Defeat, true, uh, KL, "AI", 1);
            Ok(rU.Old == 130 && rU.Delta == -10 && rU.New == 120 && rU.Opp == 177 && !rU.ShieldUsed && g4.shields.Length == 0 && g4.byArmy.Length == 0 && g4.byArmyMax.Length == 0 && g4.maxRating == 130 && g4.losses == 1,
                "L7 传奇负 @130 认不出阵营的督军 id「" + (uh ?? "<null>") + "」：不享受护盾 ⇒ Elo 直接 −10 → 120；不写 shields/byArmy；maxRating 130｜实得 delta=" + rU.Delta + " new=" + rU.New + " shieldUsed=" + rU.ShieldUsed + " shields=" + g4.shields.Length + " byArmy=" + g4.byArmy.Length + " byArmyMax=" + g4.byArmyMax.Length + " maxRating=" + g4.maxRating);
        }
        var g5 = LegendState(130, 0);
        var rW130 = LocalRankedLedger.Apply(g5, LocalLedgerOutcome.Victory, true, "UM46", KL, "AI", 1);
        Ok(rW130.Old == 130 && rW130.Delta == 18 && rW130.New == 148 && rW130.Opp == 177 && rW130.Streak == 1 && g5.rating == 148 && g5.maxRating == 148 && g5.wins == 1 && Map(g5.byArmy, "Ultramarines") == 148 && Map(g5.byArmyMax, "Ultramarines") == 148,
            "L7 传奇胜 @130（未耗盾）：期望 old130 delta+18 new148 opp177，byArmy[UM]148｜实得 old=" + rW130.Old + " delta=" + rW130.Delta + " new=" + rW130.New + " opp=" + rW130.Opp + " byArmy[UM]=" + Map(g5.byArmy, "Ultramarines"));
        var g6 = LegendState(130, 3);
        var rUnrankedLegend = LocalRankedLedger.Apply(g6, LocalLedgerOutcome.Victory, false, "UM46", KL, "AI", 1);
        var g6b = LegendState(130, 3);
        Ok(!rUnrankedLegend.Changed && rUnrankedLegend.Old == 130 && rUnrankedLegend.Opp == 130 && rUnrankedLegend.Delta == 0 && rUnrankedLegend.New == 130 && rUnrankedLegend.Streak == 3 && SameState(g6, g6b, out whyF),
            "L7 传奇段非排位局：不耗盾、不算 Elo、连胜保留（streak=3）、opp=old=130、完全不动｜" + whyF);

        // ---- L8 · 赛季 rollover（server.py `_ranked_rollover` 复算表） ----
        int[] roOld = { 0, 4, 10, 24, 25, 45, 60, 61, 70, 95, 110, 119, 120, 121, 620, 621, 700 };
        int[] roNew = { 0, 0, 6, 16, 19, 37, 50, 50, 60, 85, 100, 105, 110, 110, 110, 120, 120 };
        for (int i = 0; i < roOld.Length; i++)
        {
            var r = SampleState(roOld[i], roOld[i], 3, 2, 1, 4, "Ultramarines", 1);
            LocalRankedLedger.RolloverForTest(r, 2);
            Ok(r.rating == roNew[i] && r.maxRating == roNew[i] && r.wins == 0 && r.losses == 0 && r.draws == 0 && r.streak == 0 && r.byArmy.Length == 0 && r.byArmyMax.Length == 0 && r.shields.Length == 0 && r.season == 2 && r.shieldsSeason == 2,
                "L8 Rollover(" + roOld[i] + "→赛季2)：期望 rating/max=" + roNew[i] + " 战绩/连胜/阵营分/护盾清空 season=shieldsSeason=2｜实得 rating=" + r.rating + " max=" + r.maxRating + " wins=" + r.wins + " losses=" + r.losses + " streak=" + r.streak + " byArmy=" + r.byArmy.Length + " shields=" + r.shields.Length + " season=" + r.season + " shieldsSeason=" + r.shieldsSeason);
        }

        long? savedNow = LocalRankedLedger.NowMsForTest;
        try
        {
            LocalRankedLedger.NowMsForTest = 1803859200000L;
            Ok(LocalRankedLedger.CurrentSeasonNow() == 2, "L8 时钟注入 2027-03-01T00:00:00Z（1803859200000）⇒ CurrentSeasonNow()=2 实得 " + LocalRankedLedger.CurrentSeasonNow());
            var rs = SampleState(60, 70, 2, 1, 1, 2, "Ultramarines", 1);
            var rr = LocalRankedLedger.Apply(rs, LocalLedgerOutcome.Victory, true, "UM46", KL, "AI", LocalRankedLedger.CurrentSeasonNow());
            Ok(rr.RolledOver && rr.PrevSeason == 1 && rr.Season == 2 && rr.Old == 50 && rr.Delta == 1 && rr.New == 51 && rr.Opp == 50 && rr.Streak == 1 && rs.rating == 51 && rs.maxRating == 51 && rs.wins == 1 && rs.losses == 0 && rs.streak == 1 && rs.season == 2 && rs.shields.Length == 0 && Map(rs.byArmy, "Ultramarines") == 51 && Map(rs.byArmyMax, "Ultramarines") == 51,
                "L8 跨期首场（注入赛季2；旧 rating60/streak2/盾1）：先 rollover 60→50、清连胜/盾，再按新账本胜 +1 → old50 delta+1 new51 opp50 streak1 season2 byArmy[UM]51｜实得 rolled=" + rr.RolledOver + " prev=" + rr.PrevSeason + " old=" + rr.Old + " delta=" + rr.Delta + " new=" + rr.New + " opp=" + rr.Opp + " streak=" + rr.Streak + " season=" + rr.Season + " rating=" + rs.rating + " max=" + rs.maxRating + " wins=" + rs.wins + " streak=" + rs.streak + " shields=" + rs.shields.Length + " byArmy[UM]=" + Map(rs.byArmy, "Ultramarines"));
            Ok(BattleLogScore.FormatOwn(rr.Delta, 0, rr.New, NoDiv) == "51 (+1)" && BattleLogScore.FormatEnemy(0, 0, rr.Opp, NoDiv) == "50 (0)", "L8 跨期首场文本：期望「51 (+1)」/「50 (0)」｜实得「" + BattleLogScore.FormatOwn(rr.Delta, 0, rr.New, NoDiv) + "」/「" + BattleLogScore.FormatEnemy(0, 0, rr.Opp, NoDiv) + "」");

            LocalRankedLedger.NowMsForTest = 1803859199999L;
            Ok(LocalRankedLedger.CurrentSeasonNow() == 1, "L8 结束前一毫秒（1803859199999）⇒ 仍赛季 1 实得 " + LocalRankedLedger.CurrentSeasonNow());
            var rs2 = SampleState(60, 70, 2, 1, 1, 2, "Ultramarines", 1);
            var rr2 = LocalRankedLedger.Apply(rs2, LocalLedgerOutcome.Victory, true, "UM46", KL, "AI", LocalRankedLedger.CurrentSeasonNow());
            Ok(!rr2.RolledOver && rr2.Old == 60 && rr2.Delta == 2 && rr2.New == 62 && rr2.Opp == 60 && rr2.Streak == 3 && rr2.Season == 1 && rs2.rating == 62 && Map(rs2.shields, "Ultramarines") == 1 && rs2.season == 1,
                "L8 未跨期（赛季1；旧 rating60/streak2/盾1）：不滚动；第3连胜 +2 → old60 delta+2 new62 opp60 streak3 season1 盾保留1｜实得 rolled=" + rr2.RolledOver + " old=" + rr2.Old + " delta=" + rr2.Delta + " new=" + rr2.New + " opp=" + rr2.Opp + " streak=" + rr2.Streak + " season=" + rr2.Season + " shields[UM]=" + Map(rs2.shields, "Ultramarines"));
        }
        finally { LocalRankedLedger.NowMsForTest = savedNow; }

        // ---- L9 · Normalize（老档缺键 / 非法值 / 护盾赛季） ----
        var fresh = LocalRankedLedger.Normalize(null);
        Ok(fresh.rating == 0 && fresh.maxRating == 0 && fresh.wins == 0 && fresh.losses == 0 && fresh.draws == 0 && fresh.season == 1 && fresh.streak == 0 && fresh.shieldsSeason == 1 && fresh.shields != null && fresh.shields.Length == 0 && fresh.byArmy != null && fresh.byArmy.Length == 0 && fresh.byArmyMax != null && fresh.byArmyMax.Length == 0,
            "L9 Normalize(null) = 干净初值（rating0 max0 wins0 losses0 draws0 season1 streak0 shieldsSeason1 空表）｜实得 rating=" + fresh.rating + " season=" + fresh.season + " streak=" + fresh.streak + " shieldsSeason=" + fresh.shieldsSeason);
        var dirty = new LocalRankedState
        {
            rating = 50, maxRating = 10, wins = -3, losses = 2, draws = -1, season = 2, streak = -1, shieldsSeason = 1,
            shields = new[] { new LocalRankedArmyInt { army = "Ultramarines", value = 2 } },
            byArmy = new[] { new LocalRankedArmyInt { army = "Ultramarines", value = -5 }, new LocalRankedArmyInt { army = "Goff", value = 20 }, null },
            byArmyMax = new[] { new LocalRankedArmyInt { army = "Goff", value = 30 }, new LocalRankedArmyInt { army = "Goff", value = 31 } },
        };
        var clean = LocalRankedLedger.Normalize(dirty);
        Ok(clean.rating == 50 && clean.maxRating == 50 && clean.wins == 0 && clean.losses == 2 && clean.draws == 0 && clean.season == 2 && clean.streak == 0 && clean.shieldsSeason == 2 && clean.shields.Length == 0,
            "L9 Normalize 清洗：rating50·maxRating 抬到50·wins(-3)→0·draws(-1)→0·streak(-1)→0·season2·shieldsSeason≠season ⇒ 清盾 shieldsSeason=2｜实得 rating=" + clean.rating + " max=" + clean.maxRating + " wins=" + clean.wins + " draws=" + clean.draws + " streak=" + clean.streak + " season=" + clean.season + " shields=" + clean.shields.Length + " shieldsSeason=" + clean.shieldsSeason);
        Ok(clean.byArmy.Length == 1 && Map(clean.byArmy, "Goff") == 20 && !HasMap(clean.byArmy, "Ultramarines") && clean.byArmyMax.Length == 1 && Map(clean.byArmyMax, "Goff") == 31,
            "L9 Normalize 映射：负值阵营分丢弃（Ultramarines −5 无）、Goff=20、同名后者为准 byArmyMax[Goff]=31｜实得 byArmy=" + DumpMap(clean.byArmy) + " byArmyMax=" + DumpMap(clean.byArmyMax));
        var kept = LocalRankedLedger.Normalize(LegendStateWithShield(130, 1));
        Ok(kept.rating == 130 && kept.shields.Length == 1 && Map(kept.shields, "Ultramarines") == 1 && kept.shieldsSeason == 1, "L9 Normalize 合法状态原样：rating130 shields[UM]=1 shieldsSeason1｜实得 rating=" + kept.rating + " shields=" + DumpMap(kept.shields) + " shieldsSeason=" + kept.shieldsSeason);

        // ---- L10 · 阵营前缀认法 ----
        string[,] am = { { "UM46", "Ultramarines" }, { "GOF27", "Goff" }, { "AM5", "AstraMilitarum" }, { "SW1", "SpaceWolves" }, { "TAU1", "TauEmpire" }, { "MECH01", "" }, { "um46", "" }, { " UM46 ", "Ultramarines" }, { "", "" }, { null, "" }, { "XYZ9", "" } };
        for (int i = 0; i < am.GetLength(0); i++)
        {
            string got = LocalRankedLedger.ArmyEnumOf(am[i, 0]), want = am[i, 1];
            Ok(got == want, "L10 ArmyEnumOf(" + (am[i, 0] == null ? "<null>" : "「" + am[i, 0] + "」") + ")：期望「" + want + "」｜实得「" + got + "」");
        }
    }

    // ---- 账本测试小工具 ----
    static LocalRankedState LegendState(int rating, int streak)
    {
        return new LocalRankedState { rating = rating, maxRating = rating, wins = 0, losses = 0, draws = 0, season = 1, streak = streak, shieldsSeason = 1 };
    }

    static LocalRankedState LegendStateWithShield(int rating, int shieldLeft)
    {
        var s = LegendState(rating, 0);
        s.shields = new[] { new LocalRankedArmyInt { army = "Ultramarines", value = shieldLeft } };
        return s;
    }

    static LocalRankedState SampleState(int rating, int maxRating, int wins, int losses, int season, int streak, string army, int shield)
    {
        return new LocalRankedState
        {
            rating = rating, maxRating = maxRating, wins = wins, losses = losses, draws = 0, season = season, streak = streak, shieldsSeason = season,
            shields = new[] { new LocalRankedArmyInt { army = army, value = shield } },
            byArmy = new[] { new LocalRankedArmyInt { army = army, value = rating } },
            byArmyMax = new[] { new LocalRankedArmyInt { army = army, value = maxRating } },
        };
    }

    static bool HasMap(LocalRankedArmyInt[] arr, string key)
    {
        if (arr == null) return false;
        for (int i = 0; i < arr.Length; i++) if (arr[i] != null && arr[i].army == key) return true;
        return false;
    }

    static int Map(LocalRankedArmyInt[] arr, string key)
    {
        if (arr != null) for (int i = 0; i < arr.Length; i++) if (arr[i] != null && arr[i].army == key) return arr[i].value;
        return int.MinValue;
    }

    static string DumpMap(LocalRankedArmyInt[] arr)
    {
        if (arr == null) return "<null>";
        var sb = new System.Text.StringBuilder("{");
        for (int i = 0; i < arr.Length; i++)
        {
            if (i > 0) sb.Append(",");
            sb.Append(arr[i] == null ? "<null>" : arr[i].army + "=" + arr[i].value);
        }
        return sb.Append("}").ToString();
    }

    static bool SameState(LocalRankedState a, LocalRankedState b, out string why)
    {
        why = "";
        if (a == null || b == null) { if (a != b) { why = "一方 null"; return false; } return true; }
        if (a.rating != b.rating || a.maxRating != b.maxRating || a.wins != b.wins || a.losses != b.losses || a.draws != b.draws || a.season != b.season || a.streak != b.streak || a.shieldsSeason != b.shieldsSeason)
        { why = "标量不同：(" + a.rating + "," + a.maxRating + "," + a.wins + "," + a.losses + "," + a.draws + "," + a.season + "," + a.streak + "," + a.shieldsSeason + ") vs (" + b.rating + "," + b.maxRating + "," + b.wins + "," + b.losses + "," + b.draws + "," + b.season + "," + b.streak + "," + b.shieldsSeason + ")"; return false; }
        if (!SameMap(a.shields, b.shields)) { why = "shields " + DumpMap(a.shields) + " vs " + DumpMap(b.shields); return false; }
        if (!SameMap(a.byArmy, b.byArmy)) { why = "byArmy " + DumpMap(a.byArmy) + " vs " + DumpMap(b.byArmy); return false; }
        if (!SameMap(a.byArmyMax, b.byArmyMax)) { why = "byArmyMax " + DumpMap(a.byArmyMax) + " vs " + DumpMap(b.byArmyMax); return false; }
        return true;
    }

    static bool SameMap(LocalRankedArmyInt[] a, LocalRankedArmyInt[] b)
    {
        var da = ToDict(a); var db = ToDict(b);
        if (da.Count != db.Count) return false;
        foreach (var kv in da) { int v; if (!db.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
        return true;
    }

    static Dictionary<string, int> ToDict(LocalRankedArmyInt[] a)
    {
        var d = new Dictionary<string, int>(StringComparer.Ordinal);
        if (a != null) for (int i = 0; i < a.Length; i++) if (a[i] != null && !string.IsNullOrEmpty(a[i].army)) d[a[i].army] = a[i].value;
        return d;
    }

    // ====================================================================================================================
    //  P / D · 生产接线端到端 + 落盘往返（全部在临时目录；finally 还原）
    // ====================================================================================================================
    static void RunHost()
    {
        // ---- 先原样拍下宿主状态（只读 getter 会触发各静态类自己的 EnsureLoaded/Load，与原行为一致） ----
        string oldLogDir = BattleLogData.OverrideDir;
        string oldRankedDir = RankedData.OverrideDir;
        string oldReplayDir = ReplayStore.OverrideDir;
        string oldCenterRoot = SaveCenter.OverrideRoot;
        string oldBlogMirror = MirrorOf(SaveKeys.BattleLogData);
        string oldSeasonMirror = MirrorOf(SaveKeys.PlayerSeason);
        var savedRows = new List<BattleLogData.Match>(BattleLogData.All);

        long sPoints = RankedData.Points;
        bool sIsRanked = RankedData.IsRanked;
        int sLoss = RankedData.LossStreak;
        int sSeason = RankedData.SeasonNumber;
        int sLast = RankedData.LastPlayedSeason;
        int sTier = RankedData.SavedTier;
        var sRanks = RankedData.Ranks;
        int sLegend = RankedData.LegendaryElo;
        var sDelta = RankedData.PointDelta;
        _savedRanks = sRanks; _savedLegend = sLegend; _savedDelta = sDelta;
        var sClassic = RankedData.LocalLedgerSnapshotForTest(false);
        var sFast = RankedData.LocalLedgerSnapshotForTest(true);
        bool sZero = BattleLogScore.ZeroBasedRank;
        long? sNow = LocalRankedLedger.NowMsForTest;

        string tmp = Path.Combine(Path.GetTempPath(), "wf_s451_score_" + Guid.NewGuid().ToString("N"));
        bool touched = false;
        try
        {
            Directory.CreateDirectory(tmp);
            SaveCenter.OverrideRoot = Path.Combine(tmp, "live");
            BattleLogData.OverrideDir = Path.Combine(tmp, "battlelog");
            RankedData.OverrideDir = Path.Combine(tmp, "ranked");
            ReplayStore.OverrideDir = Path.Combine(tmp, "replays");
            Directory.CreateDirectory(SaveCenter.OverrideRoot);
            Directory.CreateDirectory(BattleLogData.OverrideDir);
            Directory.CreateDirectory(RankedData.OverrideDir);
            Directory.CreateDirectory(ReplayStore.OverrideDir);
            touched = true;

            // ---- 清场到干净临时档：BattleLogData 空表；两份本地账本干净；IsRanked=false ----
            BattleLogData.DeleteStoreForTest();
            BattleLogData.ReloadForTest();
            RankedData.ResetLocalLedgersForTest();
            if (RankedData.IsRanked) RankedData.ToggleRankedMode(false);
            BattleLogScore.ZeroBasedRank = false; LocalRankedLedger.NowMsForTest = null;

            SectionProduction(tmp);
        }
        catch (Exception e)
        {
            Ok(false, "P/D 宿主段抛出异常：" + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            try
            {
                if (touched)
                {
                    // 仍在临时档位下把内存状态还原回进宿主前的值（⛔ 不写玩家真档）
                    try
                    {
                        if (RankedData.IsRanked != sIsRanked) RankedData.ToggleRankedMode(sIsRanked);
                        RankedData.SetPointsForTest(sPoints);
                        RankedData.SetLossStreakForTest(sLoss);
                        RankedData.SetSeasonForTest(sSeason, sLast);
                        RankedData.SetSavedTierForTest(sTier);
                        RankedData.SetRanksForTest(sRanks, sLegend);
                        RankedData.PointDelta = sDelta;
                        RankedData.SetLocalLedgerForTest(false, sClassic);
                        RankedData.SetLocalLedgerForTest(true, sFast);
                    }
                    catch (Exception e) { Debug.LogWarning(P + "finally 还原 RankedData 出声：" + e.Message); }
                    try
                    {
                        BattleLogData.ResetForTest();
                        for (int i = 0; i < savedRows.Count; i++) BattleLogData.All.Add(savedRows[i]);
                    }
                    catch (Exception e) { Debug.LogWarning(P + "finally 还原 BattleLogData 出声：" + e.Message); }
                }
            }
            finally
            {
                BattleLogScore.ZeroBasedRank = sZero;
                LocalRankedLedger.NowMsForTest = sNow;
                BattleLogData.OverrideDir = oldLogDir;
                RankedData.OverrideDir = oldRankedDir;
                ReplayStore.OverrideDir = oldReplayDir;
                SaveCenter.OverrideRoot = oldCenterRoot;
                RestoreMirror(SaveKeys.BattleLogData, oldBlogMirror);
                RestoreMirror(SaveKeys.PlayerSeason, oldSeasonMirror);
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (Exception e) { Debug.LogWarning(P + "清理临时档目录出声：" + e.Message); }
                Debug.Log(P + "finally：OverrideDir/SaveCenter.OverrideRoot/双写登记/RankedData(旧字段+两份账本+开关)/BattleLogData 表 已还原，临时目录已清。");
            }
        }
    }

    static void SectionProduction(string tmp)
    {
        Debug.Log(P + "--- P · 生产接线端到端（BattleDriver.RecordBattleLogForTest → BattleLogScore.BuildMatch → RankedData.SettleLocalLedger；临时档 " + tmp + "） ---");
        long p0 = RankedData.Points; int ls0 = RankedData.LossStreak; int sn0 = RankedData.SeasonNumber; int lp0 = RankedData.LastPlayedSeason; int st0 = RankedData.SavedTier;

        // ---- P0 · 初始干净账本 ----
        var c0 = RankedData.LocalLedgerSnapshotForTest(false); var f0 = RankedData.LocalLedgerSnapshotForTest(true);
        var freshRef = LocalRankedLedger.Fresh();
        string why;
        Ok(SameState(c0, freshRef, out why), "P0 初始 localClassic = 干净初值（rating0 streak0 season1…）｜" + why);
        Ok(SameState(f0, freshRef, out why), "P0 初始 localFast = 干净初值｜" + why);
        Ok(RankedData.LocalLedgerRating(false) == 0 && RankedData.LocalLedgerSeason(false) == 1 && RankedData.LocalLedgerRating(true) == 0 && RankedData.LocalLedgerSeason(true) == 1, "P0 只读口：两份账本 rating=0 season=1");
        Ok(!RankedData.IsRanked, "P0 起点 IsRanked=false（已归一）");
        Ok(BattleLogData.Count == 0, "P0 临时 BattleLogData 表已清空（实得 " + BattleLogData.Count + "）");
        Ok(BattleLogData.FallbackRows().Count == 0, "P0 录像兜底行：临时录像目录为空 ⇒ FallbackRows 0 条（依旧为空串来源，不造分）");

        // ======================================================================
        //  P-A · Classic 计分（IsRanked=true）
        // ======================================================================
        Debug.Log(P + "--- P-A · Classic 排位（IsRanked=true）：三连胜 → 1(+1)/2(+1)/4(+2)；Iron 负；负分文本；快照不回溯 ---");
        RankedData.ToggleRankedMode(true);
        Ok(RankedData.IsRanked, "P-A 前提：ToggleRankedMode(true) ⇒ IsRanked=true");

        var a1 = Rec(ClassicIn(BattleLogData.Outcome.Victory, true));
        CheckRow(a1, "P-A1 Classic 胜#1（首胜；旧 Points 在宿主里可能是残留值 " + p0 + "，不得被当起点）", "1 (+1)", "1 (0)", 1, 0, 0, 0, 1, 0, 1, 10);
        Ok(BattleLogData.Count == 1 && ReferenceEquals(BattleLogData.All[0], a1), "P-A1 表头 = 刚写入的那条（Count=1）实得 Count=" + BattleLogData.Count);
        Ok(a1 != null && a1.Mode == "Classic" && a1.Result == BattleLogData.Outcome.Victory && a1.OwnHeroName == "Uriel Ventris" && a1.EnemyHeroName == "Ghazghkull Thraka" && a1.OwnName == "Test Commander" && a1.EnemyName == "Kaelen" && a1.OwnSkulls == 3 && a1.EnemySkulls == 0 && a1.Pinned == false && a1.RecordingIndex == -1 && a1.PlayerClan == "" && a1.EnemyClan == "",
            "P-A1 既有字段保持：Result=Victory Mode=Classic OwnHeroName=Uriel Ventris EnemyHeroName=Ghazghkull Thraka OwnName=Test Commander EnemyName=Kaelen OwnSkulls=3 EnemySkulls=0 Pinned=false RecordingIndex=-1 阵营名空");
        var ca1 = RankedData.LocalLedgerSnapshotForTest(false);
        Ok(ca1.rating == 1 && ca1.maxRating == 1 && ca1.wins == 1 && ca1.losses == 0 && ca1.streak == 1 && ca1.season == 1 && Map(ca1.byArmy, "Ultramarines") == 1 && Map(ca1.byArmyMax, "Ultramarines") == 1, "P-A1 classic 账本：rating1 max1 wins1 losses0 streak1 byArmy[UM]1 byArmyMax[UM]1｜实得 rating=" + ca1.rating + " max=" + ca1.maxRating + " wins=" + ca1.wins + " losses=" + ca1.losses + " streak=" + ca1.streak + " byArmy[UM]=" + Map(ca1.byArmy, "Ultramarines") + " byArmyMax[UM]=" + Map(ca1.byArmyMax, "Ultramarines"));
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(true), freshRef, out why), "P-A1 fast 账本不被 Classic 局触碰｜" + why);
        Ok(RankedData.Points == p0 && RankedData.LossStreak == ls0 && RankedData.SeasonNumber == sn0 && RankedData.LastPlayedSeason == lp0 && RankedData.SavedTier == st0,
            "P-A1 旧 RankedData 字段（Points/LossStreak/SeasonNumber/LastPlayedSeason/SavedTier）未被新账本结算改动：仍 " + p0 + "/" + ls0 + "/" + sn0 + "/" + lp0 + "/" + st0);

        var a2 = Rec(ClassicIn(BattleLogData.Outcome.Victory, true));
        CheckRow(a2, "P-A2 Classic 胜#2（第 2 连胜仍 +1）", "2 (+1)", "1 (0)", 1, 0, 0, 0, 2, 1, 1, 10);
        Ok(BattleLogData.Count == 2 && ReferenceEquals(BattleLogData.All[0], a2) && ReferenceEquals(BattleLogData.All[1], a1), "P-A2 表头=a2、旧行仍是 a1 同一对象（Count=2）");
        CheckRow(BattleLogData.All[1], "P-A2 旧尾行快照不回溯（新局后仍是 `1 (+1)` / `1 (0)`）", "1 (+1)", "1 (0)", 1, 0, 0, 0, 1, 0, 1, 10);
        var ca2 = RankedData.LocalLedgerSnapshotForTest(false);
        Ok(ca2.rating == 2 && ca2.maxRating == 2 && ca2.wins == 2 && ca2.streak == 2 && Map(ca2.byArmy, "Ultramarines") == 2 && Map(ca2.byArmyMax, "Ultramarines") == 2, "P-A2 classic 账本：rating2 max2 wins2 streak2 byArmy[UM]2｜实得 rating=" + ca2.rating + " max=" + ca2.maxRating + " wins=" + ca2.wins + " streak=" + ca2.streak);

        var a3 = Rec(ClassicIn(BattleLogData.Outcome.Victory, true));
        CheckRow(a3, "P-A3 Classic 胜#3（赛前 streak=2 ⇒ 第 3 连胜起 +2）", "4 (+2)", "2 (0)", 2, 0, 0, 0, 4, 2, 1, 10);
        CheckRow(BattleLogData.All[2], "P-A3 更旧行 a1 仍是 `1 (+1)` / `1 (0)`", "1 (+1)", "1 (0)", 1, 0, 0, 0, 1, 0, 1, 10);
        CheckRow(BattleLogData.All[1], "P-A3 上一行 a2 仍是 `2 (+1)` / `1 (0)`", "2 (+1)", "1 (0)", 1, 0, 0, 0, 2, 1, 1, 10);
        var ca3 = RankedData.LocalLedgerSnapshotForTest(false);
        Ok(ca3.rating == 4 && ca3.maxRating == 4 && ca3.wins == 3 && ca3.losses == 0 && ca3.streak == 3 && Map(ca3.byArmy, "Ultramarines") == 4 && Map(ca3.byArmyMax, "Ultramarines") == 4, "P-A3 classic 账本：rating4 max4 wins3 losses0 streak3 byArmy[UM]4｜实得 rating=" + ca3.rating + " max=" + ca3.maxRating + " wins=" + ca3.wins + " losses=" + ca3.losses + " streak=" + ca3.streak);

        var a4 = Rec(ClassicIn(BattleLogData.Outcome.Defeat, true));
        CheckRow(a4, "P-A4 Classic 负 @rating4（Iron 保护：本局不掉，delta=0；enemy opp=old=4）", "4 (0)", "4 (0)", 0, 0, 0, 0, 4, 4, 1, 10);
        var ca4 = RankedData.LocalLedgerSnapshotForTest(false);
        Ok(ca4.rating == 4 && ca4.maxRating == 4 && ca4.wins == 3 && ca4.losses == 1 && ca4.streak == 0, "P-A4 classic 账本：rating4 max4 wins3 losses1 streak0（负清零连胜）｜实得 rating=" + ca4.rating + " wins=" + ca4.wins + " losses=" + ca4.losses + " streak=" + ca4.streak);

        // 注入 14 分（模拟此前真实打到 Bronze II 的账本）→ 生产负局应显示 `13 (-1)` / `14 (0)`
        RankedData.SetLocalLedgerForTest(false, new LocalRankedState { rating = 14, maxRating = 14, wins = 2, losses = 1, draws = 0, season = 1, streak = 1, shieldsSeason = 1 });
        var a5 = Rec(ClassicIn(BattleLogData.Outcome.Defeat, true));
        CheckRow(a5, "P-A5 Classic 负（注入 old=14，Bronze II 地板 13）：delta=−1、new=13、opp=14 ⇒ 负分文本", "13 (-1)", "14 (0)", -1, 0, 0, 0, 13, 14, 1, 10);
        var ca5 = RankedData.LocalLedgerSnapshotForTest(false);
        Ok(ca5.rating == 13 && ca5.maxRating == 14 && ca5.wins == 2 && ca5.losses == 2 && ca5.streak == 0 && Map(ca5.byArmy, "Ultramarines") == 13 && Map(ca5.byArmyMax, "Ultramarines") == 13 && ca5.shields.Length == 0,
            "P-A5 classic 账本：rating13 max14 wins2 losses2 streak0 byArmy[UM]13 max13 无盾消耗（非传奇不耗盾）｜实得 rating=" + ca5.rating + " max=" + ca5.maxRating + " wins=" + ca5.wins + " losses=" + ca5.losses + " streak=" + ca5.streak + " byArmy[UM]=" + Map(ca5.byArmy, "Ultramarines") + " shields=" + ca5.shields.Length);
        Ok(RankedData.Points == p0 && RankedData.LossStreak == ls0 && RankedData.SeasonNumber == sn0, "P-A5 旧 RankedData 字段仍未动（Points=" + RankedData.Points + " LossStreak=" + RankedData.LossStreak + " SeasonNumber=" + RankedData.SeasonNumber + "）");

        // ======================================================================
        //  P-B · Classic 非排位（IsRanked=false）：不动账本，写 (0,0,old) 两边
        // ======================================================================
        Debug.Log(P + "--- P-B · Classic 非排位（IsRanked=false）：不动账本；old=13 → `13 (0)` 两边；old=0 → `1 (0)` ---");
        RankedData.ToggleRankedMode(false);
        Ok(!RankedData.IsRanked, "P-B 前提：ToggleRankedMode(false)");
        var inject13 = new LocalRankedState { rating = 13, maxRating = 13, wins = 1, losses = 0, draws = 0, season = 1, streak = 1, shieldsSeason = 1 };
        RankedData.SetLocalLedgerForTest(false, inject13);
        var bBefore = RankedData.LocalLedgerSnapshotForTest(false);
        var b1 = Rec(ClassicIn(BattleLogData.Outcome.Victory, false));
        CheckRow(b1, "P-B1 Classic 非排位 胜（classic 账本 old=13）：我方(0,0,13)、敌方(0,0,13) ⇒ 两边 `13 (0)`；MatchType 170", "13 (0)", "13 (0)", 0, 0, 0, 0, 13, 13, 1, 170);
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), bBefore, out why), "P-B1 非排位胜后 classic 账本逐字段不变（分/连胜/胜败场都没动）｜" + why);
        var b2 = Rec(ClassicIn(BattleLogData.Outcome.Defeat, false));
        CheckRow(b2, "P-B2 Classic 非排位 负（old=13）：同样两边 `13 (0)`，不减分", "13 (0)", "13 (0)", 0, 0, 0, 0, 13, 13, 1, 170);
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), bBefore, out why), "P-B2 非排位负后 classic 账本仍逐字段不变｜" + why);

        RankedData.SetLocalLedgerForTest(false, LocalRankedLedger.Fresh());
        var bBefore0 = RankedData.LocalLedgerSnapshotForTest(false);
        var b3 = Rec(ClassicIn(BattleLogData.Outcome.Victory, false));
        CheckRow(b3, "P-B3 Classic 非排位 胜（old=0）：(0,0,0) 两边，格式化 max(1,0) ⇒ `1 (0)` 两边；MatchType 170", "1 (0)", "1 (0)", 0, 0, 0, 0, 0, 0, 1, 170);
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), bBefore0, out why), "P-B3 非排位胜后干净 classic 账本仍逐字段不变｜" + why);
        Ok(RankedData.LocalLedgerRating(false) == 0 && RankedData.LocalLedgerRating(true) == 0, "P-B 之后两账本均仍为 0 分（非排位不计分；fast 始终未动）");

        // ======================================================================
        //  P-C · 练习（OfflinePractice / OwnDeckTraining）：不计分，MatchType 90，两边 1 (0)
        // ======================================================================
        Debug.Log(P + "--- P-C · 练习：OfflinePractice / OwnDeckTraining 都算练习 → MatchType 90、两边零输入 `1 (0)`、账本不动 ---");
        RankedData.ToggleRankedMode(true);   // 就算玩家开着排位开关，练习也不计分
        RankedData.SetLocalLedgerForTest(false, new LocalRankedState { rating = 13, maxRating = 13, wins = 1, losses = 0, draws = 0, season = 1, streak = 2, shieldsSeason = 1 });
        var cBeforeC = RankedData.LocalLedgerSnapshotForTest(false); var fBeforeC = RankedData.LocalLedgerSnapshotForTest(true);
        var c1 = Rec(PracticeIn(GameMode.OfflinePractice, BattleLogData.Outcome.Victory));
        CheckRow(c1, "P-C1 练习 OfflinePractice 胜（classic 账本里已有 13 分也按假服务器回落基线）：全零输入 ⇒ `1 (0)` 两边；MatchType 90；Season=本地账本 1", "1 (0)", "1 (0)", 0, 0, 0, 0, 0, 0, 1, 90);
        Ok(c1 != null && c1.Mode == "OfflinePractice", "P-C1 Mode = OfflinePractice（实得 " + (c1 != null ? c1.Mode : "<null>") + "）");
        var c2 = Rec(PracticeIn(GameMode.OwnDeckTraining, BattleLogData.Outcome.Defeat));
        CheckRow(c2, "P-C2 卡组详情练习 OwnDeckTraining 负：同样 `1 (0)` 两边、全零输入、MatchType 90", "1 (0)", "1 (0)", 0, 0, 0, 0, 0, 0, 1, 90);
        Ok(c2 != null && c2.Mode == "OwnDeckTraining" && c2.Result == BattleLogData.Outcome.Defeat, "P-C2 Mode = OwnDeckTraining、Result = Defeat（实得 " + (c2 != null ? c2.Mode : "<null>") + "）");
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), cBeforeC, out why) && SameState(RankedData.LocalLedgerSnapshotForTest(true), fBeforeC, out why), "P-C 两局练习后 classic/fast 账本都逐字段不变｜" + why);

        // ======================================================================
        //  P-D · 教程 / 选秀 / 其它：MatchType 0、两边 1 (0)、全零输入、账本不动
        // ======================================================================
        Debug.Log(P + "--- P-D · 其它模式（Tutorial / ClosedDeck / Duel）：MatchType 0、零输入 `1 (0)` 两边、账本不动 ---");
        GameMode[] others = { GameMode.Tutorial, GameMode.ClosedDeck, GameMode.Duel };
        string[] otherNames = { "Tutorial", "ClosedDeck", "Duel" };
        for (int i = 0; i < others.Length; i++)
        {
            var row = Rec(OtherIn(others[i], BattleLogData.Outcome.Victory));
            CheckRow(row, "P-D" + (i + 1) + " " + otherNames[i] + " 胜：非练习/非 Classic/非 Skirmish ⇒ MatchType 0、Season=本地账本1、全零输入 `1 (0)` 两边", "1 (0)", "1 (0)", 0, 0, 0, 0, 0, 0, 1, 0);
            Ok(row != null && row.Mode == otherNames[i], "P-D" + (i + 1) + " Mode 仍记枚举名「" + otherNames[i] + "」实得「" + (row != null ? row.Mode : "<null>") + "」");
        }
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), cBeforeC, out why) && SameState(RankedData.LocalLedgerSnapshotForTest(true), fBeforeC, out why), "P-D 三局其它模式后两账本仍逐字段不变｜" + why);

        // ======================================================================
        //  P-E · 小冲突 Skirmish 单人 bot：默认计入独立 fast 账本，MatchType 210
        // ======================================================================
        Debug.Log(P + "--- P-E · 小冲突 Skirmish 单人 bot：fast 账本独立（classic 不受影响）；MatchType 210；平局零输入不动 ---");
        RankedData.ResetLocalLedgersForTest();
        RankedData.ToggleRankedMode(false);   // 经典开关关着：小冲突单机 bot 仍默认计入独立 fast 账本（两账本互不影响）
        Ok(!RankedData.IsRanked, "P-E 前提：RankedData.IsRanked=false（经典未排名开关关着）");
        var cleanRef = LocalRankedLedger.Fresh();
        var e1 = Rec(SkirmishIn(BattleLogData.Outcome.Victory));
        CheckRow(e1, "P-E1 Skirmish 胜#1（单机 bot，fast 账本干净）：`1 (+1)` / `1 (0)`；MatchType 210", "1 (+1)", "1 (0)", 1, 0, 0, 0, 1, 0, 1, 210);
        Ok(e1 != null && e1.Mode == "Skirmish", "P-E1 Mode = Skirmish（实得 " + (e1 != null ? e1.Mode : "<null>") + "）");
        var fe1 = RankedData.LocalLedgerSnapshotForTest(true);
        Ok(fe1.rating == 1 && fe1.maxRating == 1 && fe1.wins == 1 && fe1.losses == 0 && fe1.streak == 1 && fe1.season == 1 && Map(fe1.byArmy, "Ultramarines") == 1 && Map(fe1.byArmyMax, "Ultramarines") == 1, "P-E1 fast 账本：rating1 max1 wins1 losses0 streak1 byArmy[UM]1｜实得 rating=" + fe1.rating + " max=" + fe1.maxRating + " wins=" + fe1.wins + " losses=" + fe1.losses + " streak=" + fe1.streak + " byArmy[UM]=" + Map(fe1.byArmy, "Ultramarines"));
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), cleanRef, out why), "P-E1 classic 账本不被小冲突触碰（两账本隔离）｜" + why);

        var e2 = Rec(SkirmishIn(BattleLogData.Outcome.Victory));
        CheckRow(e2, "P-E2 Skirmish 胜#2：`2 (+1)` / `1 (0)`；MatchType 210", "2 (+1)", "1 (0)", 1, 0, 0, 0, 2, 1, 1, 210);
        CheckRow(BattleLogData.All[1], "P-E2 上一行 Skirmish 快照仍 `1 (+1)` / `1 (0)`", "1 (+1)", "1 (0)", 1, 0, 0, 0, 1, 0, 1, 210);
        var fe2 = RankedData.LocalLedgerSnapshotForTest(true);
        Ok(fe2.rating == 2 && fe2.maxRating == 2 && fe2.wins == 2 && fe2.streak == 2 && SameState(RankedData.LocalLedgerSnapshotForTest(false), cleanRef, out why), "P-E2 fast 账本 rating2 max2 wins2 streak2；classic 仍干净｜" + why);

        var fe2BeforeDraw = RankedData.LocalLedgerSnapshotForTest(true);
        var e3 = Rec(SkirmishIn(BattleLogData.Outcome.Draw));
        CheckRow(e3, "P-E3 Skirmish 平局（fast 账本已有 rating2/streak2）：不调账本；零输入 ⇒ `1 (0)` 两边（不回显旧分）；MatchType 210；Season=1", "1 (0)", "1 (0)", 0, 0, 0, 0, 0, 0, 1, 210);
        Ok(e3 != null && e3.Result == BattleLogData.Outcome.Draw, "P-E3 Result = Draw（实得 " + (e3 != null ? e3.Result.ToString() : "<null>") + "）");
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(true), fe2BeforeDraw, out why) && SameState(RankedData.LocalLedgerSnapshotForTest(false), cleanRef, out why),
            "P-E3 平局后 fast 账本逐字段不变（rating2 streak2 wins2 losses0 draws0 仍是2连胜）+ classic 仍干净｜" + why);

        // ======================================================================
        //  P-F · Classic 平局：无论开关都不调账本、零输入；开关只决定 MatchType 10/170
        // ======================================================================
        Debug.Log(P + "--- P-F · Classic 平局（开关开/关）：账本不动（连胜不断、分不动），零输入 `1 (0)` 两边；MatchType 10 / 170 ---");
        RankedData.SetLocalLedgerForTest(false, new LocalRankedState { rating = 8, maxRating = 8, wins = 2, losses = 0, draws = 0, season = 1, streak = 2, shieldsSeason = 1 });
        var fBeforeF = RankedData.LocalLedgerSnapshotForTest(false);
        RankedData.ToggleRankedMode(true);
        var f1 = Rec(ClassicIn(BattleLogData.Outcome.Draw, true));
        CheckRow(f1, "P-F1 Classic 平局（IsRanked=true；classic 账本 rating8/streak2）：零输入 ⇒ `1 (0)` 两边（不是 `8 (0)`）；MatchType 10", "1 (0)", "1 (0)", 0, 0, 0, 0, 0, 0, 1, 10);
        Ok(f1 != null && f1.Result == BattleLogData.Outcome.Draw, "P-F1 Result = Draw（实得 " + (f1 != null ? f1.Result.ToString() : "<null>") + "）");
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), fBeforeF, out why), "P-F1 平局后 classic 账本逐字段不变（rating8 streak2 wins2 losses0）｜" + why);

        RankedData.ToggleRankedMode(false);
        var f2 = Rec(ClassicIn(BattleLogData.Outcome.Draw, false));
        CheckRow(f2, "P-F2 Classic 平局（IsRanked=false）：同样 `1 (0)` 两边、全零输入；MatchType 170", "1 (0)", "1 (0)", 0, 0, 0, 0, 0, 0, 1, 170);
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), fBeforeF, out why) && SameState(RankedData.LocalLedgerSnapshotForTest(true), fe2BeforeDraw, out why), "P-F2 平局后 classic 与 fast 账本都逐字段不变｜" + why);

        // ======================================================================
        //  P-G · 联机行：空串 + 8 个 int 全 0；不碰账本
        // ======================================================================
        Debug.Log(P + "--- P-G · 联机（Online=true）：Score 保持空串、8 个 int 全 0；两账本都不动 ---");
        RankedData.ToggleRankedMode(true);
        var gBeforeC = RankedData.LocalLedgerSnapshotForTest(false); var gBeforeF = RankedData.LocalLedgerSnapshotForTest(true);
        var g1 = Rec(ClassicIn(BattleLogData.Outcome.Victory, true, online: true, enemy: "RealOpponent"));
        CheckRow(g1, "P-G1 联机 Classic 胜（即使 IsRanked=true 且 classic 账本有 8 分）：OwnScore/EnemyScore=\"\"，8 个 int 全 0（含 MatchType/Season=0）", "", "", 0, 0, 0, 0, 0, 0, 0, 0);
        Ok(g1 != null && g1.Mode == "Classic" && g1.EnemyName == "RealOpponent" && g1.Result == BattleLogData.Outcome.Victory, "P-G1 其它字段照写：Mode=Classic EnemyName=RealOpponent Result=Victory");
        var g2 = Rec(SkirmishIn(BattleLogData.Outcome.Victory, online: true));
        CheckRow(g2, "P-G2 联机 Skirmish 胜：同样空串 + 8 个 int 全 0（不按 bot 210 写、不结算 fast）", "", "", 0, 0, 0, 0, 0, 0, 0, 0);
        Ok(SameState(RankedData.LocalLedgerSnapshotForTest(false), gBeforeC, out why) && SameState(RankedData.LocalLedgerSnapshotForTest(true), gBeforeF, out why), "P-G 两局联机后 classic/fast 账本均逐字段不变｜" + why);

        // ======================================================================
        //  P-H · 回放防御（Compute 纯入口；既有行为：回放不调 RecordBattleLog 不落新行）
        // ======================================================================
        Debug.Log(P + "--- P-H · 回放（Replay=true，防御）：不结算、不落串；既有行为回放本就不落新行 ---");
        int countBeforeReplay = BattleLogData.Count;
        var hr = BattleLogScore.Compute(new RecordInput { Outcome = BattleLogData.Outcome.Victory, Mode = GameMode.Classic, ClassicRanked = true, Replay = true, OwnHeroRawId = "UM46", EnemyName = "Kaelen", OwnHeroName = "Uriel Ventris", EnemyHeroName = "Ghazghkull Thraka", OwnName = "Test Commander" });
        Ok(hr.OwnScore == "" && hr.EnemyScore == "" && hr.OwnExp == 0 && hr.EnemyExp == 0 && hr.OwnTotalExp == 0 && hr.EnemyTotalExp == 0 && hr.OwnGlobalRating == 0 && hr.EnemyGlobalRating == 0 && hr.Season == 0 && hr.MatchType == 0 && !hr.Scored && !hr.HasLedger && hr.Ledger == LedgerKind.None && hr.Reason == "replay",
            "P-H 回放 Compute：空串 + 全 0 + scored=false ledger=None reason=replay｜实得 own=`" + hr.OwnScore + "` enemy=`" + hr.EnemyScore + "` ownExp=" + hr.OwnExp + " ownRating=" + hr.OwnGlobalRating + " matchType=" + hr.MatchType + " season=" + hr.Season + " scored=" + hr.Scored + " ledger=" + hr.Ledger + " reason=" + hr.Reason);
        Ok(BattleLogData.Count == countBeforeReplay && SameState(RankedData.LocalLedgerSnapshotForTest(false), gBeforeC, out why) && SameState(RankedData.LocalLedgerSnapshotForTest(true), gBeforeF, out why), "P-H 回放不改行数/不改账本｜" + why);
        // 空名对手的 bot 哈希兜底：EnemyName="" → 用 LocalBotOpponentId("AI") → 与 BotOpponentRating("AI", my) 同值
        Ok(LocalRankedLedger.BotOpponentRatingForTest("AI", 120) == 130, "P-H 前提：空名兜底 id「AI」在 my=120 时哈希分为 130（L6 同一表）");

        // ======================================================================
        //  D-I · BattleLogData 落盘往返
        // ======================================================================
        Debug.Log(P + "--- D-I · battlelog.json 落盘往返：快照串 + 8 个 int + 既有字段原样读回 ---");
        BattleLogData.SaveNowForTest();
        var beforeReload = new List<BattleLogData.Match>(BattleLogData.All);
        // ⚠️ 会话451 首跑修正：现行存档是 Step 4 中央档（`SaveCenter.OverrideRoot/<key>.json`，带 `_v` 信封）；
        //    `LegacyMirrorOn` 默认 false ⇒ `*OverrideDir` 的旧档只在旧路/镜像开着时写。首跑误查了 BattleLogData.StorePath（旧档镜像，未写）⇒ 红的是断言路径，不是产品没落盘（紧随其后的 ReloadForTest 当时就绿）。
        string logCentralPath = SaveCenter.PathOf(SaveKeys.BattleLogData);
        bool logOnDisk = SaveCenter.Exists(SaveKeys.BattleLogData) && File.Exists(logCentralPath);
        Ok(logOnDisk, "D-I 中央档已真实落盘：" + logCentralPath + "（LegacyMirrorOn=" + SaveCenter.LegacyMirrorOn + "；默认只写中央档，ReadThroughLegacy 先读它）");
        string logDiskText = logOnDisk ? File.ReadAllText(logCentralPath) : "";
        string logText = SaveCenter.GetRaw(SaveKeys.BattleLogData) ?? "";
        Ok(logOnDisk && logDiskText.Contains("\"_v\"") && logText.Length > 0, "D-I 盘上文件带 `_v` 信封且 GetRaw 读出非空 payload（" + logText.Length + " 字符；盘上 " + logDiskText.Length + " 字符）");
        Ok(logText.Contains("\"OwnGlobalRating\"") && logText.Contains("\"EnemyGlobalRating\"") && logText.Contains("\"OwnExp\"") && logText.Contains("\"Season\"") && logText.Contains("\"MatchType\""),
            "D-I 中央档 payload 含新字段键 OwnExp/Season/MatchType/OwnGlobalRating/EnemyGlobalRating");
        Ok(logText.Contains("\"version\": 1") || logText.Contains("\"version\":1"), "D-I StoreDto.version 仍为 1（additive，不涨版本；JSON 冒号后有无空格都认）");
        BattleLogData.ReloadForTest();
        string diff = "";
        Ok(BattleLogData.Count == beforeReload.Count && CompareRows(beforeReload, BattleLogData.All, out diff), "D-I ReloadForTest 往返：" + beforeReload.Count + " 条记录的 Score 串/8 个 int/Mode/Result 等原样读回" + (diff.Length > 0 ? "｜差异：" + diff : ""));
        Ok(BattleLogData.All.Count > 0 && BattleLogData.All[BattleLogData.All.Count - 1].OwnExp == 1 && BattleLogData.All[0].MatchType == 0 && BattleLogData.All[0].OwnScore == "", "D-I 往返后仍能区分首行（联机空串 MatchType0）与含负分的旧行（OwnExp=1 的首胜等）");

        // ======================================================================
        //  D-J · RankedData 账本落盘往返 + 继续结算
        // ======================================================================
        Debug.Log(P + "--- D-J · ranked.json 的 localClassic/localFast 落盘往返（旧字段并存不动）+ 重读后继续结算 ---");
        RankedData.ResetLocalLedgersForTest();
        var jc1 = RankedData.SettleLocalLedger(false, BattleLogData.Outcome.Victory, true, "UM46", "Kaelen", "AI");
        var jc2 = RankedData.SettleLocalLedger(false, BattleLogData.Outcome.Victory, true, "UM46", "Kaelen", "AI");
        var jc3 = RankedData.SettleLocalLedger(false, BattleLogData.Outcome.Victory, true, "UM46", "Kaelen", "AI");
        var jf1 = RankedData.SettleLocalLedger(true, BattleLogData.Outcome.Victory, true, "UM46", "Kaelen", "AI");
        var jf2 = RankedData.SettleLocalLedger(true, BattleLogData.Outcome.Victory, true, "UM46", "Kaelen", "AI");
        Ok(jc1.Changed && jc1.New == 1 && jc2.New == 2 && jc3.New == 4 && jc3.Delta == 2 && jf1.New == 1 && jf2.New == 2 && jf2.Delta == 1, "D-J 前提：经 RankedData.SettleLocalLedger 直接结算 classic 三连胜→4、fast 两连胜→2（Changed=true）");
        var jcBefore = RankedData.LocalLedgerSnapshotForTest(false); var jfBefore = RankedData.LocalLedgerSnapshotForTest(true);
        RankedData.SaveNow();
        // ⚠️ 会话451 首跑修正：同 D-I —— 查真实落盘的中央档 `PlayerSeason.json`（LegacyMirrorOn 默认 false，旧档 ranked.json 镜像不写）；ReloadForTest 往返当时已绿。
        string rankedCentralPath = SaveCenter.PathOf(SaveKeys.PlayerSeason);
        bool rankedOnDisk = SaveCenter.Exists(SaveKeys.PlayerSeason) && File.Exists(rankedCentralPath);
        Ok(rankedOnDisk, "D-J 中央档 PlayerSeason 已真实落盘：" + rankedCentralPath + "（LegacyMirrorOn=" + SaveCenter.LegacyMirrorOn + "）");
        string rankedDiskText = rankedOnDisk ? File.ReadAllText(rankedCentralPath) : "";
        string rankedText = SaveCenter.GetRaw(SaveKeys.PlayerSeason) ?? "";
        Ok(rankedOnDisk && rankedDiskText.Contains("\"_v\"") && rankedText.Length > 0, "D-J 盘上文件带 `_v` 信封且 GetRaw 读出非空 payload（" + rankedText.Length + " 字符；盘上 " + rankedDiskText.Length + " 字符）");
        Ok(rankedText.Contains("\"localClassic\"") && rankedText.Contains("\"localFast\"") && rankedText.Contains("\"byArmyMax\"") && rankedText.Contains("\"shieldsSeason\""), "D-J 中央档 payload 含 localClassic/localFast/byArmyMax/shieldsSeason");
        Ok(rankedText.Contains("\"points\"") && rankedText.Contains("\"lossStreak\"") && rankedText.Contains("\"lastPlayedSeason\""), "D-J 旧字段 points/lossStreak/lastPlayedSeason 仍与新账本同一份中央档里（并存）");
        RankedData.ReloadForTest();
        var jcAfter = RankedData.LocalLedgerSnapshotForTest(false); var jfAfter = RankedData.LocalLedgerSnapshotForTest(true);
        Ok(SameState(jcBefore, jcAfter, out why), "D-J ReloadForTest 后 localClassic 往返逐字段一致（rating4 max4 wins3 streak3 byArmy[UM]4 max4）｜" + why);
        Ok(SameState(jfBefore, jfAfter, out why), "D-J ReloadForTest 后 localFast 往返逐字段一致（rating2 max2 wins2 streak2 byArmy[UM]2 max2）｜" + why);
        Ok(jcAfter.rating == 4 && jcAfter.streak == 3 && jcAfter.maxRating == 4 && jcAfter.wins == 3 && jcAfter.losses == 0 && jcAfter.season == 1 && Map(jcAfter.byArmy, "Ultramarines") == 4 && Map(jcAfter.byArmyMax, "Ultramarines") == 4 && jcAfter.shields.Length == 0,
            "D-J 读回 classic 账本硬值：rating4 max4 wins3 losses0 streak3 season1 byArmy[UM]4 max4｜实得 rating=" + jcAfter.rating + " max=" + jcAfter.maxRating + " wins=" + jcAfter.wins + " losses=" + jcAfter.losses + " streak=" + jcAfter.streak + " season=" + jcAfter.season + " byArmy[UM]=" + Map(jcAfter.byArmy, "Ultramarines") + " byArmyMax[UM]=" + Map(jcAfter.byArmyMax, "Ultramarines"));
        Ok(jfAfter.rating == 2 && jfAfter.streak == 2 && jfAfter.maxRating == 2 && jfAfter.wins == 2 && Map(jfAfter.byArmy, "Ultramarines") == 2 && Map(jfAfter.byArmyMax, "Ultramarines") == 2,
            "D-J 读回 fast 账本硬值：rating2 max2 wins2 streak2 byArmy[UM]2 max2｜实得 rating=" + jfAfter.rating + " max=" + jfAfter.maxRating + " wins=" + jfAfter.wins + " streak=" + jfAfter.streak + " byArmy[UM]=" + Map(jfAfter.byArmy, "Ultramarines") + " byArmyMax[UM]=" + Map(jfAfter.byArmyMax, "Ultramarines"));
        Ok(RankedData.Points == p0 && RankedData.LossStreak == ls0 && RankedData.SeasonNumber == sn0 && RankedData.LastPlayedSeason == lp0 && RankedData.SavedTier == st0 && RankedData.Ranks == _savedRanks && RankedData.LegendaryElo == _savedLegend && RankedData.PointDelta == _savedDelta,
            "D-J 旧字段经落盘往返仍是原值（Points=" + RankedData.Points + " LossStreak=" + RankedData.LossStreak + " SeasonNumber=" + RankedData.SeasonNumber + " LastPlayedSeason=" + RankedData.LastPlayedSeason + " SavedTier=" + RankedData.SavedTier + "）；注入的 Ranks/LegendaryElo/PointDelta 未被 ReloadForTest 动");
        var jc4 = RankedData.SettleLocalLedger(false, BattleLogData.Outcome.Victory, true, "UM46", "Kaelen", "AI");
        Ok(jc4.Old == 4 && jc4.Delta == 2 && jc4.New == 6 && jc4.Opp == 4 && jc4.Streak == 4 && jc4.Changed && jc4.Season == 1,
            "D-J 重读后继续结算 classic 胜（第4连胜）：期望 old4 delta+2 new6 opp4 streak4｜实得 old=" + jc4.Old + " delta=" + jc4.Delta + " new=" + jc4.New + " opp=" + jc4.Opp + " streak=" + jc4.Streak);
        var jc4s = RankedData.LocalLedgerSnapshotForTest(false);
        Ok(jc4s.rating == 6 && jc4s.maxRating == 6 && jc4s.wins == 4 && jc4s.streak == 4 && Map(jc4s.byArmy, "Ultramarines") == 6 && Map(jc4s.byArmyMax, "Ultramarines") == 6 && RankedData.LocalLedgerRating(false) == 6 && RankedData.LocalLedgerRating(true) == 2,
            "D-J 续结算后 classic：rating6 max6 wins4 streak4 byArmy[UM]6 max6；fast 仍 2｜实得 rating=" + jc4s.rating + " max=" + jc4s.maxRating + " wins=" + jc4s.wins + " streak=" + jc4s.streak + " fast=" + RankedData.LocalLedgerRating(true));

        // ======================================================================
        //  D-K · 旧档 battlelog.json（无新字段、OwnScore=""）兼容且不追溯
        // ======================================================================
        Debug.Log(P + "--- D-K · 旧档 battlelog.json（旧版无 8 个新键、OwnScore/EnemyScore=\"\"）：读入不抛、默认 0、空串保持空、不追溯 ---");
        BattleLogData.DeleteStoreForTest();
        string legacyLogJson = "{\"version\":1,\"matches\":[{\"Result\":1,\"OwnHeroName\":\"Uriel Ventris\",\"EnemyHeroName\":\"Ghazghkull Thraka\",\"OwnName\":\"Old Commander\",\"EnemyName\":\"Old Bot\",\"PlayerClan\":\"\",\"EnemyClan\":\"\",\"OwnSkulls\":0,\"EnemySkulls\":3,\"OwnScore\":\"\",\"EnemyScore\":\"\",\"Mode\":\"Classic\",\"Pinned\":false,\"RecordingIndex\":-1,\"Army\":10,\"EnemyArmy\":20,\"ReplayFile\":\"\",\"FromDisk\":false,\"Triggers\":null,\"BotAltId\":\"\",\"OwnModernRankArmyGlyph\":false,\"EnemyModernRankArmyGlyph\":false}],\"pinnedFallbackFiles\":[]}";
        Directory.CreateDirectory(Path.GetDirectoryName(BattleLogData.StorePath));
        File.WriteAllText(BattleLogData.StorePath, legacyLogJson, new System.Text.UTF8Encoding(false));
        BattleLogData.ReloadForTest();
        Ok(BattleLogData.Count == 1, "D-K 旧档读回 1 条（version=1、无新字段不拒读）实得 " + BattleLogData.Count);
        if (BattleLogData.Count >= 1)
        {
            var oldRow = BattleLogData.All[0];
            CheckRow(oldRow, "D-K 旧行：OwnScore/EnemyScore 仍空串、8 个新 int 默认 0（不追溯、不按当前分补算）", "", "", 0, 0, 0, 0, 0, 0, 0, 0);
            Ok(oldRow.Result == BattleLogData.Outcome.Defeat && oldRow.OwnHeroName == "Uriel Ventris" && oldRow.EnemyName == "Old Bot" && oldRow.Mode == "Classic" && oldRow.EnemySkulls == 3 && oldRow.OwnSkulls == 0 && oldRow.RecordingIndex == -1,
                "D-K 旧行既有字段原样：Result=Defeat OwnHeroName=Uriel Ventris EnemyName=Old Bot Mode=Classic OwnSkulls=0 EnemySkulls=3 RecordingIndex=-1");
        }
        // 清出一本干净 classic 账本，打一局新的 Classic 计分胜 → 新行正常 `1 (+1)`，旧行不动
        RankedData.SetLocalLedgerForTest(false, LocalRankedLedger.Fresh());
        if (!RankedData.IsRanked) RankedData.ToggleRankedMode(true);
        var k1 = Rec(ClassicIn(BattleLogData.Outcome.Victory, true));
        CheckRow(k1, "D-K 旧档存在时的新局 Classic 胜：新头 `1 (+1)` / `1 (0)`、8 int 到位；旧行不受影响", "1 (+1)", "1 (0)", 1, 0, 0, 0, 1, 0, 1, 10);
        Ok(BattleLogData.Count == 2, "D-K 新头 + 旧尾共 2 条 实得 " + BattleLogData.Count);
        if (BattleLogData.Count == 2)
        {
            CheckRow(BattleLogData.All[1], "D-K 旧尾行仍是空串 + 全 0（新局不回溯改旧行）", "", "", 0, 0, 0, 0, 0, 0, 0, 0);
            Ok(ReferenceEquals(BattleLogData.All[0], k1), "D-K 新行在表头");
        }
        BattleLogData.SaveNowForTest();
        BattleLogData.ReloadForTest();
        Ok(BattleLogData.Count == 2, "D-K 旧+新混存落盘后读回仍 2 条 实得 " + BattleLogData.Count);
        if (BattleLogData.Count == 2)
        {
            CheckRow(BattleLogData.All[0], "D-K 往返后新行仍 `1 (+1)` / `1 (0)` 且 int 保留", "1 (+1)", "1 (0)", 1, 0, 0, 0, 1, 0, 1, 10);
            CheckRow(BattleLogData.All[1], "D-K 往返后旧行仍空串 + 全 0", "", "", 0, 0, 0, 0, 0, 0, 0, 0);
            Ok(BattleLogData.All[1].OwnHeroName == "Uriel Ventris" && BattleLogData.All[1].EnemyName == "Old Bot" && BattleLogData.All[1].Mode == "Classic" && BattleLogData.All[1].Result == BattleLogData.Outcome.Defeat, "D-K 往返后旧行既有字段仍原样");
        }

        // ======================================================================
        //  D-L · 旧档 ranked.json（无 localClassic/localFast；points=100/season=2 残留）不播种新账本
        // ======================================================================
        Debug.Log(P + "--- D-L · 旧档 ranked.json（无 localClassic/localFast，points=100 isRanked=false season=2）：旧字段照读、新账本干净初值、不拿 100 当起点 ---");
        if (SaveCenter.StoreOn && SaveCenter.Exists(SaveKeys.PlayerSeason)) SaveCenter.Delete(SaveKeys.PlayerSeason);
        string legacyRankedJson = "{\"version\":1,\"points\":100,\"isRanked\":false,\"lossStreak\":0,\"season\":2,\"lastPlayedSeason\":0,\"savedTier\":0}";
        Directory.CreateDirectory(Path.GetDirectoryName(RankedData.StorePath));
        File.WriteAllText(RankedData.StorePath, legacyRankedJson, new System.Text.UTF8Encoding(false));
        RankedData.ReloadForTest();
        Ok(RankedData.Points == 100 && RankedData.SeasonNumber == 2 && RankedData.LastPlayedSeason == 0 && RankedData.IsRanked == false && RankedData.LossStreak == 0 && RankedData.SavedTier == 0,
            "D-L 旧 ranked.json 旧字段照读：Points=100 SeasonNumber=2 LastPlayedSeason=0 IsRanked=false LossStreak=0 SavedTier=0｜实得 Points=" + RankedData.Points + " Season=" + RankedData.SeasonNumber + " LastPlayed=" + RankedData.LastPlayedSeason + " IsRanked=" + RankedData.IsRanked + " LossStreak=" + RankedData.LossStreak + " SavedTier=" + RankedData.SavedTier);
        var lc = RankedData.LocalLedgerSnapshotForTest(false); var lf = RankedData.LocalLedgerSnapshotForTest(true);
        Ok(SameState(lc, cleanRef, out why), "D-L 老档无 localClassic ⇒ 干净初值（rating0 streak0 season1…），⛔ 不拿旧 points=100 播种｜" + why);
        Ok(SameState(lf, cleanRef, out why), "D-L 老档无 localFast ⇒ 干净初值｜" + why);
        Ok(RankedData.LocalLedgerRating(false) == 0 && RankedData.LocalLedgerSeason(false) == 1 && RankedData.LocalLedgerRating(true) == 0 && RankedData.LocalLedgerSeason(true) == 1,
            "D-L 只读口：新账本 rating=0 season=1（⛔ 不是旧 Points=100 / SeasonNumber=2）实得 classic " + RankedData.LocalLedgerRating(false) + "/" + RankedData.LocalLedgerSeason(false) + " fast " + RankedData.LocalLedgerRating(true) + "/" + RankedData.LocalLedgerSeason(true));
        RankedData.ToggleRankedMode(true);
        Ok(RankedData.Points == 100 && RankedData.SeasonNumber == 2, "D-L 切排名开关后旧字段仍 points=100 season=2（开关只改 isRanked）");
        var l1 = Rec(ClassicIn(BattleLogData.Outcome.Victory, true));
        CheckRow(l1, "D-L 旧残留 points=100/season=2 下打 Classic 首胜：期望 `1 (+1)` / `1 (0)`、OwnRating1 EnemyRating0 Season1 MatchType10（⛔ 不是 `100 (+1)`、不是 season2）", "1 (+1)", "1 (0)", 1, 0, 0, 0, 1, 0, 1, 10);
        var lc2 = RankedData.LocalLedgerSnapshotForTest(false);
        Ok(lc2.rating == 1 && lc2.streak == 1 && lc2.wins == 1 && lc2.maxRating == 1 && lc2.season == 1 && SameState(RankedData.LocalLedgerSnapshotForTest(true), cleanRef, out why), "D-L 首胜后 classic 账本 rating1 streak1 wins1 max1 season1；fast 仍干净｜" + why);
        Ok(RankedData.Points == 100 && RankedData.SeasonNumber == 2 && RankedData.LossStreak == 0 && RankedData.IsRanked == true,
            "D-L 新账本结算后旧字段仍 Points=100 SeasonNumber=2 LossStreak=0（两套互不影响）｜实得 Points=" + RankedData.Points + " Season=" + RankedData.SeasonNumber + " LossStreak=" + RankedData.LossStreak + " IsRanked=" + RankedData.IsRanked);

        // ======================================================================
        //  D-M · ResetForTest 清两份本地账本
        // ======================================================================
        Debug.Log(P + "--- D-M · RankedData.ResetForTest 清两份本地账本（随后 finally 从快照还原宿主状态） ---");
        var mf = RankedData.SettleLocalLedger(true, BattleLogData.Outcome.Victory, true, "UM46", "Kaelen", "AI");
        Ok(RankedData.LocalLedgerRating(true) == 1 && RankedData.LocalLedgerRating(false) == 1, "D-M 前提：Reset 前两份账本都非零（classic=1 fast=" + RankedData.LocalLedgerRating(true) + "，fast 刚结算 New=" + mf.New + "）");
        RankedData.ResetForTest();
        var rc = RankedData.LocalLedgerSnapshotForTest(false); var rf = RankedData.LocalLedgerSnapshotForTest(true);
        Ok(SameState(rc, cleanRef, out why) && SameState(rf, cleanRef, out why) && RankedData.LocalLedgerRating(false) == 0 && RankedData.LocalLedgerRating(true) == 0 && RankedData.LocalLedgerSeason(false) == 1 && RankedData.LocalLedgerSeason(true) == 1,
            "D-M ResetForTest 后 localClassic/localFast 都回干净初值（rating0 streak0 season1）｜" + why);
        Ok(RankedData.Points == 0 && RankedData.IsRanked == false && RankedData.LossStreak == 0 && RankedData.SeasonNumber == 1, "D-M ResetForTest 旧字段既有语义不变：Points0 IsRanked=false LossStreak0 SeasonNumber1");
        // 退出本段后由 RunHost 的 finally 统一还原宿主原状态（仍在临时档位下）。
    }

    // ---- 生产接线的输入夹具（只填输入；期望值见各断言） ----
    static RecordInput ClassicIn(BattleLogData.Outcome oc, bool ranked, bool online = false, string enemy = "Kaelen", string heroId = "UM46")
    {
        return new RecordInput
        {
            Outcome = oc, Mode = GameMode.Classic, ClassicRanked = ranked, Online = online,
            OwnHeroName = "Uriel Ventris", EnemyHeroName = "Ghazghkull Thraka", OwnName = "Test Commander", EnemyName = enemy,
            OwnSkulls = 3, EnemySkulls = 0, OwnHeroRawId = heroId,
        };
    }

    static RecordInput SkirmishIn(BattleLogData.Outcome oc, bool online = false, string enemy = "Kaelen", string heroId = "UM46")
    {
        return new RecordInput
        {
            Outcome = oc, Mode = GameMode.Skirmish, ClassicRanked = false, Online = online,
            OwnHeroName = "Uriel Ventris", EnemyHeroName = "Ghazghkull Thraka", OwnName = "Test Commander", EnemyName = enemy,
            OwnSkulls = 3, EnemySkulls = 1, OwnHeroRawId = heroId,
        };
    }

    static RecordInput PracticeIn(GameMode mode, BattleLogData.Outcome oc, string enemy = "Kaelen", string heroId = "UM46")
    {
        return new RecordInput
        {
            Outcome = oc, Mode = mode, ClassicRanked = true, Online = false,
            OwnHeroName = "Uriel Ventris", EnemyHeroName = "Ghazghkull Thraka", OwnName = "Test Commander", EnemyName = enemy,
            OwnSkulls = 2, EnemySkulls = 1, OwnHeroRawId = heroId,
        };
    }

    static RecordInput OtherIn(GameMode mode, BattleLogData.Outcome oc, string enemy = "Kaelen", string heroId = "UM46")
    {
        return new RecordInput
        {
            Outcome = oc, Mode = mode, ClassicRanked = true, Online = false,
            OwnHeroName = "Uriel Ventris", EnemyHeroName = "Ghazghkull Thraka", OwnName = "Test Commander", EnemyName = enemy,
            OwnSkulls = 1, EnemySkulls = 0, OwnHeroRawId = heroId,
        };
    }

    static BattleLogData.Match Rec(RecordInput inp)
    {
        return BattleDriver.RecordBattleLogForTest(inp);
    }

    static void CheckRow(BattleLogData.Match m, string tag, string wOwn, string wEnemy,
        int wOwnExp, int wEnemyExp, int wOwnTotal, int wEnemyTotal, int wOwnRating, int wEnemyRating, int wSeason, int wMatchType)
    {
        if (m == null) { Ok(false, tag + "：Match 为 null"); return; }
        bool ok = m.OwnScore == wOwn && m.EnemyScore == wEnemy
               && m.OwnExp == wOwnExp && m.EnemyExp == wEnemyExp && m.OwnTotalExp == wOwnTotal && m.EnemyTotalExp == wEnemyTotal
               && m.OwnGlobalRating == wOwnRating && m.EnemyGlobalRating == wEnemyRating && m.Season == wSeason && m.MatchType == wMatchType;
        Ok(ok, tag + "：期望 own=`" + wOwn + "` enemy=`" + wEnemy + "` {ownExp=" + wOwnExp + ",enemyExp=" + wEnemyExp + ",ownTotal=" + wOwnTotal + ",enemyTotal=" + wEnemyTotal + ",ownRating=" + wOwnRating + ",enemyRating=" + wEnemyRating + ",season=" + wSeason + ",matchType=" + wMatchType + "}｜实得 own=`" + m.OwnScore + "` enemy=`" + m.EnemyScore + "` {ownExp=" + m.OwnExp + ",enemyExp=" + m.EnemyExp + ",ownTotal=" + m.OwnTotalExp + ",enemyTotal=" + m.EnemyTotalExp + ",ownRating=" + m.OwnGlobalRating + ",enemyRating=" + m.EnemyGlobalRating + ",season=" + m.Season + ",matchType=" + m.MatchType + "}");
    }

    static bool CompareRows(List<BattleLogData.Match> a, List<BattleLogData.Match> b, out string diff)
    {
        diff = "";
        if (a == null || b == null) { diff = "null 列表"; return false; }
        if (a.Count != b.Count) { diff = "条数 " + a.Count + " vs " + b.Count; return false; }
        for (int i = 0; i < a.Count; i++)
        {
            var x = a[i]; var y = b[i];
            if (x == null || y == null) { if (x != y) { diff = "[" + i + "] null"; return false; } continue; }
            if (x.Result != y.Result || x.OwnHeroName != y.OwnHeroName || x.EnemyHeroName != y.EnemyHeroName || x.OwnName != y.OwnName || x.EnemyName != y.EnemyName
                || x.OwnSkulls != y.OwnSkulls || x.EnemySkulls != y.EnemySkulls || x.OwnScore != y.OwnScore || x.EnemyScore != y.EnemyScore || x.Mode != y.Mode
                || x.Pinned != y.Pinned || x.RecordingIndex != y.RecordingIndex || (x.ReplayFile ?? "") != (y.ReplayFile ?? "")
                || x.OwnExp != y.OwnExp || x.EnemyExp != y.EnemyExp || x.OwnTotalExp != y.OwnTotalExp || x.EnemyTotalExp != y.EnemyTotalExp
                || x.OwnGlobalRating != y.OwnGlobalRating || x.EnemyGlobalRating != y.EnemyGlobalRating || x.Season != y.Season || x.MatchType != y.MatchType)
            {
                diff = "[" + i + "] 前 own=`" + x.OwnScore + "` enemy=`" + x.EnemyScore + "` exp=" + x.OwnExp + "/" + x.EnemyExp + " total=" + x.OwnTotalExp + "/" + x.EnemyTotalExp + " rating=" + x.OwnGlobalRating + "/" + x.EnemyGlobalRating + " season=" + x.Season + " type=" + x.MatchType + " mode=" + x.Mode
                     + " ‖ 后 own=`" + y.OwnScore + "` enemy=`" + y.EnemyScore + "` exp=" + y.OwnExp + "/" + y.EnemyExp + " total=" + y.OwnTotalExp + "/" + y.EnemyTotalExp + " rating=" + y.OwnGlobalRating + "/" + y.EnemyGlobalRating + " season=" + y.Season + " type=" + y.MatchType + " mode=" + y.Mode;
                return false;
            }
        }
        return true;
    }

    static string MirrorOf(string key)
    {
        try { return SaveCenter.LegacyMirrorPathOf(key); } catch { return null; }
    }

    static void RestoreMirror(string key, string oldPath)
    {
        try
        {
            string now = SaveCenter.LegacyMirrorPathOf(key);
            if (!string.Equals(now, oldPath, StringComparison.OrdinalIgnoreCase))
            {
                SaveCenter.UnregisterLegacyMirror(key);
                if (!string.IsNullOrEmpty(oldPath)) SaveCenter.RegisterLegacyMirror(key, oldPath);
            }
        }
        catch (Exception e) { Debug.LogWarning(P + "RestoreMirror(" + key + ") 出声：" + e.Message); }
    }

    // ====================================================================================================================
    //  S · 源码静态补充（只读；主判据仍是上面的执行结果）
    // ====================================================================================================================
    static void SectionSource()
    {
        Debug.Log(P + "--- S · 源码静态补充（Application.dataPath 下只读） ---");
        string assets = Application.dataPath;
        string driver = ReadOrNull(Path.Combine(assets, "CardPresentation", "Battle", "BattleDriver.cs"));
        string logData = ReadOrNull(Path.Combine(assets, "CardPresentation", "Shell", "BattleLogData.cs"));
        string ranked = ReadOrNull(Path.Combine(assets, "CardPresentation", "Shell", "RankedData.cs"));
        Ok(driver != null, "S0 读到 BattleDriver.cs（" + assets + "）");
        if (driver != null)
        {
            string body = SliceFrom(driver, "void RecordBattleLog()", 3200);
            Ok(body.Length > 0 && body.Contains("BattleLogScore.BuildMatch"), "S1 RecordBattleLog 走生产 builder `BattleLogScore.BuildMatch`");
            Ok(body.Length > 0 && !body.Contains("OwnScore = \"\""), "S2 RecordBattleLog 不再写死 `OwnScore = \"\"`");
            Ok(body.Length > 0 && body.Contains("ClassicRanked = RankedData.IsRanked") && body.Contains("Online = _net != null") && body.Contains("Replay = _replaySession"), "S3 RecordBattleLog 把 IsRanked / _net!=null / _replaySession 交给 builder（模式隔离 + 联机/回放不结算）");
            Ok(SliceFrom(driver, "RecordBattleLogForTest(RecordInput input)", 400).Contains("BattleLogScore.BuildMatch"), "S4 自检缝 RecordBattleLogForTest 与生产共用同一 `BattleLogScore.BuildMatch` + `BattleLogData.Add`");
        }
        Ok(logData != null, "S0 读到 BattleLogData.cs");
        if (logData != null)
        {
            string fb = SliceFrom(logData, "public static List<Match> FallbackRows()", 6000);
            Ok(fb.Length > 0 && fb.Contains("OwnScore = \"\", EnemyScore = \"\""), "S5 FallbackRows（录像兜底行）仍写 `OwnScore = \"\", EnemyScore = \"\"`");
            Ok(fb.Length > 0 && !fb.Contains("OwnGlobalRating") && !fb.Contains("OwnExp ="), "S6 FallbackRows 不填任何新 int 字段（默认 0，不造分）");
            Ok(logData.Contains("public int OwnExp;") && logData.Contains("public int EnemyExp;") && logData.Contains("public int OwnTotalExp;") && logData.Contains("public int EnemyTotalExp;") && logData.Contains("public int OwnGlobalRating;") && logData.Contains("public int EnemyGlobalRating;") && logData.Contains("public int Season;") && logData.Contains("public int MatchType;"), "S7 Match 的 8 个新 int 字段声明都在（OwnExp/EnemyExp/OwnTotalExp/EnemyTotalExp/OwnGlobalRating/EnemyGlobalRating/Season/MatchType）");
            Ok(logData.Contains("public int version = 1;") && logData.Contains("public string[] pinnedFallbackFiles;"), "S8 StoreDto.version 仍 = 1（additive）");
        }
        Ok(ranked != null, "S0 读到 RankedData.cs");
        if (ranked != null)
        {
            string rst = SliceFrom(ranked, "public static void ResetForTest()", 1100);
            Ok(rst.Length > 0 && rst.Contains("_localClassic = LocalRankedLedger.Fresh()") && rst.Contains("_localFast = LocalRankedLedger.Fresh()"), "S9 RankedData.ResetForTest 清两份本地账本");
            Ok(ranked.Contains("public LocalRankedState localClassic;") && ranked.Contains("public LocalRankedState localFast;"), "S10 RankedData.Save 带 localClassic/localFast 新字段（老档缺键 ⇒ null ⇒ 干净初值）");
            Ok(ranked.Contains("if (res.Changed) SaveNow();"), "S11 SettleLocalLedger 只在 Changed（计分非平局）时落盘");
        }
        string ledger = ReadOrNull(Path.Combine(assets, "CardPresentation", "Shell", "LocalRankedLedger.cs"));
        Ok(ledger != null && ledger.Contains("不是官方数值") && ledger.Contains("反暂停"), "S12 LocalRankedLedger.cs 带 🔶 自设计/非官方数值/反暂停 标注");
    }

    static string ReadOrNull(string path)
    {
        try { return File.Exists(path) ? File.ReadAllText(path) : null; }
        catch { return null; }
    }

    static string SliceFrom(string src, string marker, int length)
    {
        if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(marker)) return "";
        int i = src.IndexOf(marker, StringComparison.Ordinal);
        if (i < 0) return "";
        int len = Math.Min(length, src.Length - i);
        return src.Substring(i, len);
    }

    static void Ok(bool cond, string msg)
    {
        if (cond) { Pass++; Debug.Log(P + "OK   " + msg); }
        else { Fail++; Debug.LogError(P + "FAIL " + msg); }
    }
}
