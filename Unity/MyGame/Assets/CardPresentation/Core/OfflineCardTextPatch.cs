// OfflineCardTextPatch.cs — 离线版（用户认可的最终游戏）已修改过的 4 张原版老卡中文卡面文本 · D4 复刻显示层唯一覆盖表
//
// ============================ 这是什么 ============================
// 🔶 自己设计（非原版）：原版官方本地化表（I2 Localization）的中文列**写坏了**，用户此前在离线版（PC `E:\warpforge\05_工具\mod\WfOfflineProbe`
//   / 安卓 `E:\warpforge\10_安卓离线重建`）里让它们改成下面的最终文本，并已验收（实拍 GOF27 显示「才能：最差的脾气」）。
//   所以这 4 条**不是原版原始官方表的文本**，也不是我们自拟 —— 是**用户要求离线/复刻沿用的「修改后最终文本」**（用户 2026-12-26 口径：
//   「原版游戏我之前让你修改过（因为之前中文文本有点问题），你这里复刻的是修改后的文本吧？」⇒ D4 必须显示修改后的文本）。
//   ⛔ 不改官方表 `Resources/official_loc_13lang.json` / `cards_engine.json` / 规则 `EffectText.Parse` 输入；只在这里做显示层替换。
//
// ============================ 真相源与逐条原文（只读，不改 E:/） ============================
//   ① 安卓最终判据（较新，2026-12-24 注释）：`E:/warpforge/10_安卓离线重建/src/cardtext.js:46-53`
//        · :47 `SOR_TALENT = "8901e35c5de30eb48804da6651cfb132"`
//        · :48 `SOR_TEXT   = "[[ephemeral]]。<br>((Deal_1_damage))。<br>((Faith_cost_x,3))：额外造成2点伤害。<br>((Faith_cost_x,7))：额外造成眩晕"`
//        · :50 `DESC_FIX["GOF27"] = "[[talent]]：$$8425b809e9e64e24f9035f709f5aaee4$$"`
//        · :51 `DESC_FIX["b4d6d186eb95a3f468013c5be649ee3b"] = "[[ephemeral]]<br>((Deal_x_damage,1-2))。如果目标存活，对其恢复1-5点生命值。"`
//        · :52 `DESC_FIX["GOF62"] = "[[stealth]]。[[strike]]：((Gain_x,[[stealth]]))"`
//        · :53 `DESC_FIX[SOR_TALENT] = SOR_TEXT`
//        · :111-112 修女才能只在 `sorClassicNow()` 为真时改写；:74-82 → `WFSororitas._mode().classic`
//          → `E:/warpforge/10_安卓离线重建/src/sororitas.js:56-58` `CLASSIC = { OfflineClassic, OfflineClassicV3, PracticeEvent, PracticeEventClassic }`
//          （:217-229 模式判定：优先 `matchData.CurrentEvent`，读不到才回落 `GameModes.CurrentPlayingEvent`；不在集合 ⇒ classic=false）
//        · :113-116 命中后用 `SupportMethods.ModifyLocalization`（= 原版 `[[..]]`/`((..))`/`$$..$$` 渲染）转成卡面富文本再返回。
//   ② PC 侧同源（2026-12-07，用户第 2 / 第 11 条 + 第 4 条）：
//        · `E:/warpforge/05_工具/mod/WfOfflineProbe/Probes/CardTextProbe.cs:35-37` GOF27 才能卡 `8425b8…` = Worst Temper / 最差的脾气，
//          :37 `FixedText = "[[talent]]：$$8425b809e9e64e24f9035f709f5aaee4$$"`（全角冒号「：」逐字照抄）；:39-42 GOF62；:44-48 锯骨者。
//        · `…/Probes/SororitasTalentProbe.cs:71-80` 同一串 `FixedText` + `ClassicIds = { OfflineClassic, OfflineClassicV3, PracticeEvent, PracticeEventClassic }`；
//          :220-231 `Post_GetLocalizedCardDesc` 只在 `_classicNow` 时返回修改串（小冲突 OfflineSkirmish / Melee / Draft / Tutorial 保持原版 5 信仰）；
//          :573-576 `IsClassicEventId`；:177-193 模式取自 `GameModes.CurrentPlayingEvent` 的 GetID()。
//        · `E:/warpforge/资料/离线原版/报告/用户11条_机械教_兽人文本_卡组_修女才能_1207.md:15`（A 机实测 GOF27「才能：最差的脾气」）、
//          :37 / :55（GOF62、锯骨者、GOF27 走 `ModifyLocalization`）、:100-103（修女才能只在经典改，离线实测 `MODE event=OfflineSkirmish classic=False`）。
//   ③ 离线对「英文档」的旁证（⚠️ 不改英文，见下）：PC `CardTextProbe.cs:169-170` `SetTermAllLanguages` 把同一串写进**所有语言**；安卓钩子
//      `cardtext.js:100-119` 直接替换 `GetLocalizedCardDesc` 的返回、也不看语种 ⇒ 离线版英文档很可能同样显示这串中文模板。但 D4 的英文档
//      官方值本身是正常的（GOF27 en=`Talent: Worst Temper`、Sawbonez en=英文原句…），用户本次口径针对**中文文本**，主判据安卓最终表只列中文最终串
//      ⇒ 本表**只在中文渲染档生效**（`BattleDriver.FaceTextFull` 的 `zh == CardText.Zh`），英文 / 其余 11 语原样走官方表，不破坏。
//
// ============================ 逐条：D4 官方原值（坏） → 离线最终 raw（好） ============================
//   ① GOF27 Boss Zagstruk（扎格斯查克头目）—— 官方 zh 列串成了践踏者 GOF26 的描述：
//        坏：`[[盔甲]] 2<br>[[震荡的]]<br>[[不稳定]] [[集结]]: ((Stun_a_random_enemy))`
//        好：`[[talent]]：$$8425b809e9e64e24f9035f709f5aaee4$$` → 渲染：才能图标+「才能」+「：」+ 才能卡 `Card_Name/8425…` 官方 zh「最差的脾气」
//        （en 官方本来就正常：`[[talent]]: $$8425…$$` ⇒ `Talent: Worst Temper`，不动）
//   ② b4d6d186eb95a3f468013c5be649ee3b Sawbonez（锯骨者 · 才能卡）—— 官方 zh 列是日语：
//        坏：`[[ephemeral]]<br>((Deal_x_damage,1-2))。対象が生き残った場合、それに1-5回復する`
//        好：`[[ephemeral]]<br>((Deal_x_damage,1-2))。如果目标存活，对其恢复1-5点生命值。`
//   ③ GOF62 Kommando（蛮人特种兵）—— 官方 zh 列开头少一个 `[`（`[stealth]]` 不成 token，卡面会裸印英文 stealth）：
//        坏：`[stealth]]。[[strike]]：((Gain_x,[[stealth]]))`
//        好：`[[stealth]]。[[strike]]：((Gain_x,[[stealth]]))`
//   ④ 8901e35c5de30eb48804da6651cfb132 Fury of the Righteous（正义的怒火 · SOR1 Erika Luminas 的才能卡）—— 经典改值后的文本：
//        官方 zh（非经典仍用）：`[[ephemeral]]。<br>((Deal_1_damage))。<br>((Faith_cost_x,5))：额外造成2点伤害`
//        经典最终：`[[ephemeral]]。<br>((Deal_1_damage))。<br>((Faith_cost_x,3))：额外造成2点伤害。<br>((Faith_cost_x,7))：额外造成眩晕`
//        ⚠️ 只换**卡面文本**（与离线同口径）；SOR1 才能「信仰 3 额外 2 伤 / 7 再眩晕」的规则结算归 RuleEngine，不在本表范围。
//
// ============================ D4 模式映射（修女才能只在经典 → 其余模式官方 5 信仰文案） ============================
//   PC/安卓的真判据是**事件 id**；D4 是复刻工程，没有离线 PC 服务端那串 eventId（全仓搜 `OfflineClassic` 等 0 命中），
//   只有自己的模式号 `RuleEngine.GameMode`（= 原版 `PlayModes` 15 档；`BattleDriver.Ctx.PlayMode`，入口窗 `SetPendingPlayMode` 写入）。
//   按原版类 ↔ 离线事件对照，**只做最保守的一条映射**：
//     · D4 `GameMode.Classic(0)`（排位/经典窗 `RankedEventWindow.cs:430`，原版 `RankedV2Event`）↔ 离线 `OfflineClassic`（`RankedV2Data`）
//       ∈ PC/安卓经典集合 ⇒ **经典模式 = 替换成 3/7 文本**。
//     · D4 `Skirmish(13)`（`SkirmishEventWindow.cs:855`，原版 `FastModeBaseEvent`）↔ 离线 `OfflineSkirmish`（`RankedFastModeData`）∉ 集合 ⇒ 官方 5，不动。
//     · D4 `Tutorial(4)`/`TutorialReplay(9)`/`ClosedDeck(7)` ↔ TutorialEvent/OfflineDraft/Melee 等，PC 明文「其它事件也不动」⇒ 官方 5。
//     · D4 `OfflinePractice(6)`/`OwnDeckTraining(12)`（练习窗 / 卡组详情练习）**不映射成经典**：离线真正分经典练习还是小冲突练习靠事件
//       （安卓 `sororitas.js:41-42,195-197` 注释：小冲突练习 `CPE` 仍是 `PracticeEvent`，但 `matchData.CurrentEvent=RankedFastMode(OfflineSkirmish)`；
//       PC 另有 `PracticeEventClassic`），而 D4 这两档的 `PlayMode` 恒 6/12、`SelectedGameMode` 只是卡组筛选/选牌开关（`PracticeModePopup.cs:1191,1474,2841,3149`），
//       拿不到「经典练习」的可靠信号 ⇒ 按简报「无法可靠映射 ⇒ 最保守」处理：不改，仍官方 5 信仰文案。如实记边界，不猜。
//     · 无对局 / 菜单 / 收藏 / 卡组编辑（`_battleMode == null`）⇒ 不在经典集合，官方 5。
//   模式上下文由 `BattleDriver.Begin` 在 `_playMode = Ctx.PlayMode` 同一拍写入 `SetBattleMode(Ctx.PlayMode)`，`OnDestroy` 首行 `ClearBattleMode()`；
//   新一局 `Begin` 覆写。静态字段不跨进程/不落盘，域重载清零；正常只有一个战斗场景实例。
//
// ============================ 渲染（⛔ 不自己造第二套渲法） ============================
//   `BattleDriver.FaceTextFull` 命中本表（仅 `zh`）⇒ `body = 离线最终 raw; officialHit = true;` 之后仍走
//   `CardIcons.Rewrite(c.Id, "descZh", body)` → `HasOfficialMarks` → `RewriteMarks(body, zh=true)`（原版四支）：
//     `((Deal_x_damage,1-2))` → `Modular_Description/Deal_x_damage` zh「造成 {0} 点伤害」→「造成 1-2 点伤害」；
//     `((Gain_x,[[stealth]]))` → 「获得 <nobr>{0}</nobr>」内嵌 `[[stealth]]` → 「获得 隐身」；`[[stealth]]`→`隐身`、`[[strike]]`→`攻击`、`[[ephemeral]]`→`短暂的`、`[[talent]]`→`才能`（官方 `Card_Trait/*`）；
//     `((Faith_cost_x,3/7))` → `Modular_Description/Faith_cost_x`（`{0}` + 信仰图标）；`$$8425…$$` → `Card_Name/8425…` zh「最差的脾气」。
//   `officialHit = true` 同时保证 443 起「真命中官方正文不再前置 `KeywordSegment` 合成段」——不会再多印复刻旧的 `才能。` 等前缀。
//   `desc`/`descZh` 规则数据、`CardDef`、`CardIcons`/`CardText`/`Tooltip`/`Badges` 一行不动。
using RuleEngine;

namespace CardPresentation
{
    /// <summary>离线版已修改的 4 张原版老卡中文卡面文本（显示层唯一覆盖表；来源与模式映射见文件头）。</summary>
    public static class OfflineCardTextPatch
    {
        // ── 卡 id ──────────────────────────────────────────────────────────────
        public const string Gof27Id = "GOF27";                                             // Boss Zagstruk（兽人战将）
        public const string SawbonezId = "b4d6d186eb95a3f468013c5be649ee3b";               // Sawbonez（兽人才能卡）
        public const string Gof62Id = "GOF62";                                             // Kommando（兽人部队）
        public const string Sor1TalentId = "8901e35c5de30eb48804da6651cfb132";             // Fury of the Righteous（SOR1 才能卡）
        public const string Gof27TalentRefId = "8425b809e9e64e24f9035f709f5aaee4";         // Worst Temper / 最差的脾气（只在 raw 的 $$..$$ 里）

        // ── 离线最终 raw（逐字照抄 E:/warpforge/10_安卓离线重建/src/cardtext.js:47-53；PC 同串） ──
        /// <summary>GOF27 zh 最终 raw；来源 `cardtext.js:50` / `CardTextProbe.cs:37`（全角冒号 U+FF1A）。</summary>
        public const string Gof27ZhFinalRaw = "[[talent]]：$$8425b809e9e64e24f9035f709f5aaee4$$";
        /// <summary>Sawbonez zh 最终 raw；来源 `cardtext.js:51` / `CardTextProbe.cs:48`（官方 zh 列原为日语；`<br>` 保留）。</summary>
        public const string SawbonezZhFinalRaw = "[[ephemeral]]<br>((Deal_x_damage,1-2))。如果目标存活，对其恢复1-5点生命值。";
        /// <summary>GOF62 zh 最终 raw；来源 `cardtext.js:52` / `CardTextProbe.cs:42`（官方 zh 列少一个 `[`）。</summary>
        public const string Gof62ZhFinalRaw = "[[stealth]]。[[strike]]：((Gain_x,[[stealth]]))";
        /// <summary>SOR1 才能 zh 经典模式最终 raw；来源 `cardtext.js:48`（`SOR_TEXT`）/ `SororitasTalentProbe.cs:73-74`（仅在经典集合里返回）。</summary>
        public const string Sor1TalentZhClassicRaw = "[[ephemeral]]。<br>((Deal_1_damage))。<br>((Faith_cost_x,3))：额外造成2点伤害。<br>((Faith_cost_x,7))：额外造成眩晕";

        // ── 当前对局模式（唯一写口：BattleDriver.Begin / OnDestroy；测试可用 Set/Clear 显式摆位） ──────────────
        static GameMode? _battleMode;

        /// <summary>当前进行中的对局模式；`null` = 不在对局里（菜单/收藏/卡组编辑/尚未开局）。</summary>
        public static GameMode? CurrentBattleMode { get { return _battleMode; } }

        /// <summary>开战那一拍由 `BattleDriver.Begin` 写入本局模式号（= `Ctx.PlayMode`）。</summary>
        public static void SetBattleMode(GameMode mode) { _battleMode = mode; }

        /// <summary>离开战场（`BattleDriver.OnDestroy` 首行）清空；新一局 `Begin` 会覆写。</summary>
        public static void ClearBattleMode() { _battleMode = null; }

        /// <summary>当前是否「明确在经典模式对局」—— 修女才能替换文本的唯一开关（映射依据见文件头）。</summary>
        public static bool IsClassicBattle { get { return _battleMode.HasValue && _battleMode.Value == GameMode.Classic; } }

        /// <summary>按**当前对局模式**取中文最终 raw：`true` = 这张卡此刻应显示离线修改后的文本（调用方只在中文渲染档用）。</summary>
        public static bool TryGetZhRaw(string cardId, out string raw)
        {
            return TryGetZhRaw(cardId, IsClassicBattle, out raw);
        }

        /// <summary>显式模式版（自检夹具 / 纯函数复核用）：`classicBattle` = PC `SororitasTalentProbe.IsClassicEventId(当前事件)` 的 D4 等价物。</summary>
        public static bool TryGetZhRaw(string cardId, bool classicBattle, out string raw)
        {
            raw = null;
            if (string.IsNullOrEmpty(cardId)) return false;
            if (string.Equals(cardId, Gof27Id, System.StringComparison.Ordinal)) { raw = Gof27ZhFinalRaw; return true; }
            if (string.Equals(cardId, SawbonezId, System.StringComparison.Ordinal)) { raw = SawbonezZhFinalRaw; return true; }
            if (string.Equals(cardId, Gof62Id, System.StringComparison.Ordinal)) { raw = Gof62ZhFinalRaw; return true; }
            // ④ 修女才能：只在经典模式改写；小冲突/其它/无事件保持官方 5 信仰文案。
            if (string.Equals(cardId, Sor1TalentId, System.StringComparison.Ordinal))
            {
                if (!classicBattle) return false;
                raw = Sor1TalentZhClassicRaw;
                return true;
            }
            return false;
        }

        /// <summary>自检 / 全池回归用：这张卡在当前（或给定）模式下是否属于离线覆盖表。</summary>
        public static bool IsOverridden(string cardId, bool classicBattle)
        {
            string _;
            return TryGetZhRaw(cardId, classicBattle, out _);
        }
    }
}
