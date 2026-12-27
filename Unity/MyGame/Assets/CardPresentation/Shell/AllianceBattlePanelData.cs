// AllianceBattlePanelData.cs — 会话451 · 战斗内「联盟面板」（原版 `BattleAlliancePanel`，点敌方名牌打开）的**本地供数**。
//
// ============================ 原版消费点（只读证据） ============================
//   · `BattleHud__AlliancePanelOpenButton.c`（`d:/2/tools/decomp_full/`）：取 `BattleManager.matchData`（对手的
//     `DeckAndWarlordData`）的 `+0x10` 名字 / 称号 / `+0x38` eloRating / `+0x40,+0x48` 头像+头像框 / `+0x68` 联盟名 /
//     `+0x7C` 联盟评级 / `+0x80` GroupBadge → `BattleAlliancePanel.Open(name, title, playerRating, avatar, avatarBorder, allianceName, allianceRating, badge, 0)`。
//   · `BattleAlliancePanel__Open.c`：称号空 ⇒ `TitleHolder` 关；联盟名空 ⇒ `Alliance` 组关 + `NotInAnAlliance` 开；
//     否则填 `Alliance Name` / `Alliance Rating Display`（无活动资产 ⇒ `score.ToString()`，见 `decomp_full/AllianceRatingDisplay__Initialize.c`）
//     并 `AllianceBadgeDrawer.Draw(badge)`（`GroupBadge.tierLevel` 取 TIER1..4 框、`featuredTrophy.reward` 取徽章图）。
//   · D4 对应物：`Battle/BattleDriver.ClickAllianceHud` 原先只传 `(AlliancePanelName, "", "", null, 0, -1, -1, foeAvatarArt, null)`
//     ⇒ 玩家的每一局离线人机都恒走「无联盟」空态；而 HUD 上对手的**名字/称号/头像**其实本地都有（`FoeDisplayName` / `BotTitleName` /
//     `ProfileData.Avatars[BotAvatarIndex()]`，后两者是会话 2026-10 已落地的本局种子确定性近似，和名牌上印的是同一份值）。
//
// ============================ 离线本地供数（🔶 自己设计（非原版）） ============================
//   本复刻是本地离线版：没有 PlayFab 对战服务，人机对手没有真实账号/联盟档案，P2P 对端也不带社交字段。
//   按用户 2026-12-27 口径「能本地自洽就用本地实际数据 / 可解释的本地模拟，并标 🔶；只有真实跨账号才需要云」：
//     ① **单机 / 人机对手**（`opponentIsOnlinePeer == false`）：
//        · 名字 = 敌方名牌上真实显示的那一串（`BattleDriver.AlliancePanelName`，⛔ 不改写、不编新名字）；
//        · 称号 / 头像 = HUD 上对手当前实际显示的值（`BotTitleName` / `BotAvatarIndex()`，本身已标 🔶 种子近似）；
//        · 联盟身份 = **📌 本地可解释的模拟身份**（`AllianceSimulated = true`，不是对端真账号数据）：
//            - 对手阵营（`_foeFaction`，来自本局实际对手卡组/督军）→ `ArmyIcons.Id` = `CardArmy` 数值（10 无畏/极限战士 … 130 太空野狼）；
//            - 先查**本地权威联盟快照**（`SocialData.AllianceAllGroupsSnapshot()`：`_ours_AllianceState` 的当前联盟 + 目录 + 邀请）：
//              只取「有成员」「不是玩家自己的当前联盟（成员里没有 IsPlayer）」「徽章属于该阵营」「名字不等于玩家自己的联盟」的真实本地组，
//              用它的 **Name / Rating / BadgeId / BadgeTier / Members.Count**（与联盟页同一份权威数据，所以两边对拍一致）；
//              候选多于一个时按本局 `_seed` 确定性挑（不碰 `Ctx.Rng`，同 `BotAvatarIndex` 的写法）；
//            - 本地快照里没有该阵营的可用组（未入盟且无目录 / 该组恰好是玩家自己的盟 / 该阵营不在目录）⇒ 用本文件内置的
//              **13 阵营离线模拟联盟名册**（名字/评级/档位全是 🔶 自设计占位，量级沿用本地种子：数百~一千五、TIER1..3；
//              徽章取本地 `AllianceBadgeArt` 真有的 `<ARMY>_Forge_Badge`）；若撞上玩家自己联盟名则换同阵营备用名；
//            - 个人分（`PlayerScore`）= 🔶 本局种子 + 阵营哈希出的 **1..120** 确定性模拟值（量级与假服务器 `players_roster.json`
//              2026-11-25 改后的 0..120 荣誉标尺一致；不是该 bot 的真实段位——AI 没有真实排位分）；
//            - 联盟分来自所选本地快照组或备用名册；档位与徽章同源 ⇒ 名字/评级/徽章/档位彼此自洽，且与本地联盟页所见一致。
//     ② **真实在线 P2P 对端**（`_net != null && NetMatchmaking.FoeName` 非空 ⇒ `opponentIsOnlinePeer == true`）：
//        名字 = 对端真名（真实）；称号/头像 = 现有 HUD 同源的种子近似（🔶，与改前 HUD/面板头像口径一致）；
//        对手联盟名/联盟评级/徽章/个人分/联盟分 = 现有 P2P 握手不带这些字段（`NetBattle.MsgStart` 只有 MyName/FoeName）
//        ⇒ **不拿模拟值冒充真人**：仍传空联盟名 + -1/-1 ⇒ 原版 `NotInAnAlliance` 空态；日志明示缺哪几格。
//        要显示真人的联盟资料必须扩联机握手/账号云（见交付说明 §云端接口清单；本轮不做、不引入外网依赖）。
//
//   观感/机制不改：仍调原版等价的 `AlliancePanelWindow.Open(...)`；面板的显隐三支、评级空值哨兵、徽章回落全由它自己按原版处理。
// ============================
using System;
using System.Collections.Generic;
using UnityEngine;
using CardPresentation.Net;

namespace CardPresentation
{
    /// <summary>战斗内联盟面板的供数（🔶 离线人机对手的联盟身份/个人分为本地模拟；真实字段优先用真实）。</summary>
    public static class AllianceBattlePanelData
    {
        /// <summary>`BattleDriver.ClickAllianceHud` → `AlliancePanelWindow.Open(...)` 的九格实参（字段名对应面板形参）。</summary>
        public struct View
        {
            public string PlayerName;
            public string Title;
            public string AllianceName;
            public string BadgeId;
            public int BadgeTier;
            /// <summary>个人分（原版 `matchData.eloRating`）：离线人机 = 🔶 模拟 1..120；真实在线 P2P = -1（不知道，不编）。</summary>
            public int PlayerScore;
            /// <summary>联盟分（原版 `allianceRating`）：离线人机 = 本地快照组或备用名册的实际值；真实在线 P2P = -1。</summary>
            public int AllianceScore;
            public string AvatarArt;
            public string AvatarBorderArt;
            /// <summary>true = 真实在线 P2P 对端（名字为真名；联盟/评级无跨端数据）。</summary>
            public bool OpponentIsOnlinePeer;
            /// <summary>true = 联盟名/联盟评级/徽章档位/个人分是 🔶 离线本地模拟（不是对端账号真值）。</summary>
            public bool AllianceSimulated;
            /// <summary>供数来源（日志/自检读口）：`local_snapshot:<groupId>` / `local_sim_roster:<army>` / `online_p2p_no_social_payload`。</summary>
            public string Source;
            /// <summary>所选本地快照组的成员数（来自快照实际数据；备用名册为 0）。</summary>
            public int SourceMembers;
        }

        public const int SimulatedScoreMin = 1;
        public const int SimulatedScoreMax = 120;
        public const string SourceLocalSnapshotPrefix = "local_snapshot:";
        public const string SourceLocalRosterPrefix = "local_sim_roster:";
        public const string SourceOnlineNoPayload = "online_p2p_no_social_payload";

        struct RosterEntry
        {
            public int Army;
            public string Name;
            public string AlternativeName;   // 与玩家自己的联盟同名时换成这一条（🔶 自设计）
            public string BadgeId;
            public int Tier;
            public int Rating;
        }

        // 🔶 自己设计（非原版）：13 阵营离线模拟联盟名册（人机对手用；不是任何官方/线上联盟真值）。
        //   · 前 4 个名字/评级/档位与本地联盟种子（SocialData.AllianceRuntime.SeedAllianceDemoState）一致，方便本地快照缺失时也保持同世界观；
        //   · 徽章 id 全部是本地 `AllianceBadgeArt.Entries` 真有的 `<ARMY>_Forge_Badge`（按 `CardArmy` 对齐）；档位 1..3（`AllianceTrophyArt` TIER1..4）。
        static readonly RosterEntry[] OfflineRoster =
        {
            new RosterEntry { Army =  10, Name = "Dawn Sentinels",     AlternativeName = "Ultramar Vanguard",        BadgeId = "UM_Forge_Badge",   Tier = 2, Rating = 1040 },   // Ultramarines
            new RosterEntry { Army =  20, Name = "Skullmaw Waaagh",    AlternativeName = "Goff Red Tide",            BadgeId = "GOFF_Forge_Badge", Tier = 2, Rating =  760 },   // Goff / Orks
            new RosterEntry { Army =  30, Name = "Windrider Host",     AlternativeName = "Saim-Hann Sky Host",       BadgeId = "SH_Forge_Badge",   Tier = 2, Rating =  640 },   // SaimHann
            new RosterEntry { Army =  40, Name = "Sautekh Phalanx",    AlternativeName = "Sautekh Silver Host",      BadgeId = "SAU_Forge_Badge",  Tier = 2, Rating = 1180 },   // Sautekh
            new RosterEntry { Army =  50, Name = "Crimson Legion",     AlternativeName = "Black Legion Red Hand",    BadgeId = "BL_Forge_Badge",   Tier = 3, Rating = 1500 },   // BlackLegion
            new RosterEntry { Army =  60, Name = "Leviathan Tendril",  AlternativeName = "Hive Fleet Tendril",       BadgeId = "LEV_Forge_Badge",  Tier = 3, Rating = 1320 },   // Leviathan
            new RosterEntry { Army =  70, Name = "Silent Watchers",    AlternativeName = "Tau Silent Cadre",         BadgeId = "TAU_Forge_Badge",  Tier = 1, Rating =  300 },   // TauEmpire
            new RosterEntry { Army =  80, Name = "Iron Tide",          AlternativeName = "Sororitas Iron Choir",     BadgeId = "SOR_Forge_Badge",  Tier = 2, Rating =  820 },   // Sororitas
            new RosterEntry { Army =  90, Name = "Cult Ascendant",     AlternativeName = "Genestealer Broodcult",    BadgeId = "GSC_Forge_Badge",  Tier = 1, Rating =  520 },   // Genestealers
            new RosterEntry { Army = 100, Name = "Cadian 501st",       AlternativeName = "Astra 501st Reserve",      BadgeId = "AM_Forge_Badge",   Tier = 2, Rating =  930 },   // AstraMilitarum
            new RosterEntry { Army = 110, Name = "Ravenwing Vigil",    AlternativeName = "Dark Angels Vigil",        BadgeId = "DA_Forge_Badge",   Tier = 2, Rating = 1110 },   // DarkAngels
            new RosterEntry { Army = 120, Name = "Sonic Choir",        AlternativeName = "Emperors Children Choir",  BadgeId = "EC_Forge_Badge",   Tier = 2, Rating =  880 },   // EmperorsChildren
            new RosterEntry { Army = 130, Name = "Fenris Pack",        AlternativeName = "Space Wolves Pack",        BadgeId = "SW_Forge_Badge",   Tier = 3, Rating = 1250 },   // SpaceWolves
        };

        /// <summary>离线性确定性位混合（不碰任何 RNG；同 `BattleDriver.BotAvatarIndex` 的写法，独立盐避免和头像/称号联动）。</summary>
        static uint Mix(uint x)
        {
            x += 0x9E3779B9u;
            x ^= x >> 16; x *= 0x85EBCA6Bu;
            x ^= x >> 13; x *= 0xC2B2AE35u;
            return x ^ (x >> 16);
        }

        static RosterEntry RosterFor(int army)
        {
            for (int i = 0; i < OfflineRoster.Length; i++) if (OfflineRoster[i].Army == army) return OfflineRoster[i];
            return OfflineRoster[0];
        }

        /// <summary>🔶 离线人机对手的模拟个人分：`hash(seed, army)` → 1..120（确定性；不是真实段位）。</summary>
        public static int SimulatedPersonalScore(int army, int seed)
        {
            uint h = Mix(unchecked((uint)seed) ^ unchecked((uint)army * 2654435761u) ^ 0xA5A5A5A5u);
            return SimulatedScoreMin + (int)(h % (uint)(SimulatedScoreMax - SimulatedScoreMin + 1));
        }

        /// <summary>该阵营在本地 `AllianceBadgeArt` 里真有的 Forge 徽章 id（找不到 ⇒ `Default_Badge`）。</summary>
        static string ForgeBadgeOf(int army)
        {
            var entries = AllianceBadgeArt.Entries;
            string fallback = null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].Army != army) continue;
                if (entries[i].Id != null && entries[i].Id.EndsWith("_Forge_Badge", StringComparison.Ordinal)) return entries[i].Id;
                if (fallback == null) fallback = entries[i].Id;
            }
            return fallback ?? AllianceBadgeArt.DefaultBadgeId;
        }

        /// <summary>本地联盟组的徽章 id → `CardArmy` 数值（`AllianceBadgeArt.Entries` 里有 Army 的卡面字段；`Default_Badge` 等 0 ⇒ 不可判阵营）。</summary>
        static int ArmyOfBadge(string badgeId)
        {
            if (string.IsNullOrEmpty(badgeId)) return 0;
            var entries = AllianceBadgeArt.Entries;
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].Id == badgeId) return entries[i].Army;
            return 0;
        }

        static int ClampTier(int tier)
        {
            if (tier < 1) return 1;
            if (tier > AllianceTrophyArt.MaxTierFrame) return AllianceTrophyArt.MaxTierFrame;
            return tier;
        }

        /// <summary>从本地权威联盟快照里挑一个能当「该阵营人机对手的联盟」的组（🔶 选法自设计，组本身是本地真实权威数据）。
        /// 排除：玩家自己的当前联盟 / 任何成员带 `IsPlayer` 的组 / 无成员空壳 / 徽章不属于该阵营 / 与玩家联盟同名。</summary>
        static SocialData.AllianceGroupDto PickLocalAlliance(List<SocialData.AllianceGroupDto> world, int army, string ownId, string ownName, int seed)
        {
            if (world == null || world.Count == 0) return null;
            var hits = new List<SocialData.AllianceGroupDto>();
            for (int i = 0; i < world.Count; i++)
            {
                var g = world[i];
                if (g == null || string.IsNullOrEmpty(g.Name) || g.Members == null || g.Members.Count == 0) continue;
                if (!string.IsNullOrEmpty(ownId) && string.Equals(g.Id, ownId, StringComparison.Ordinal)) continue;
                if (!string.IsNullOrEmpty(ownName) && string.Equals((g.Name ?? "").Trim(), ownName, StringComparison.OrdinalIgnoreCase)) continue;
                bool mine = false;
                for (int m = 0; m < g.Members.Count; m++) if (g.Members[m] != null && g.Members[m].IsPlayer) { mine = true; break; }
                if (mine) continue;
                if (ArmyOfBadge(g.BadgeId) != army) continue;
                hits.Add(g);
            }
            if (hits.Count == 0) return null;
            int pick = (int)(Mix(unchecked((uint)seed) ^ unchecked((uint)army * 2654435761u)) % (uint)hits.Count);
            return hits[pick];
        }

        /// <summary>战斗内联盟面板供数（唯一生产入口 = `BattleDriver.ClickAllianceHud`；自检直接调本口再喂 `AlliancePanelWindow.Open`）。
        /// 🔶 离线人机：真实名字/显示称号/头像 + 本地权威快照（或内置模拟名册）联盟身份 + 模拟个人分；真实在线 P2P：只给真实可得字段，联盟仍空态。详见文件头。</summary>
        /// <param name="displayedName">敌方名牌实际显示的名字（`BattleDriver.AlliancePanelName`）。</param>
        /// <param name="opponentIsOnlinePeer">真实在线 P2P 对端（`_net != null && NetMatchmaking.FoeName` 非空）。false = 离线人机。</param>
        /// <param name="displayedTitle">HUD 上对手实际显示的称号（`BotTitleName`；空/null ⇒ 面板同样不显示 Title 组）。</param>
        /// <param name="avatarArt">HUD 上对手实际用的头像美术键（`ProfileData.Avatars[BotAvatarIndex()].Art`）。</param>
        /// <param name="foeFaction">本局对手阵营名（`BattleDriver._foeFaction`，如 `Goff` / `Ultramarines`）。</param>
        /// <param name="seed">本局种子（`BattleDriver._seed`），用于确定性地选择/生成模拟值。</param>
        /// <param name="peerProfile">🔶 自己设计（非原版）· 可选：真实在线 P2P 对端在握手成功后自报的公开外观档案
        /// （`NetMatchmaking.FoeProfile` / `NetSession.PeerProfile`，schema v1）。**只在 `opponentIsOnlinePeer == true` 时生效**，
        /// 且只用来把 `titleId/avatarId/borderId` 在**本机**外观表里查成真实展示值（称号名/头像美术键/头像框美术键）；
        /// 缺省 / null / 查不到的格子保持原行为（HUD 同源近似 / 无边框）。名字仍用 `displayedName`（握手名，档案不改身份）；
        /// 联盟/评级/个人分不在档案里 ⇒ 仍是空联盟 + -1 哨兵，`Source` 语义不变。离线人机调用方不传 ⇒ 行为逐字不变。</param>
        public static View Resolve(string displayedName, bool opponentIsOnlinePeer, string displayedTitle, string avatarArt, string foeFaction, int seed, NetPeerProfile peerProfile = null)
        {
            string name = displayedName ?? "";
            string title = displayedTitle ?? "";
            var view = new View
            {
                PlayerName = name,
                Title = title,
                AvatarArt = string.IsNullOrEmpty(avatarArt) ? null : avatarArt,
                AvatarBorderArt = null,
                OpponentIsOnlinePeer = opponentIsOnlinePeer,
            };

            if (opponentIsOnlinePeer)
            {
                // 真实在线 P2P 对端：名字是真名；称号/头像默认沿用 HUD 现有种子近似（🔶，与本局名牌实际显示一致）；
                // 联盟/评级/个人分 P2P 握手不带 ⇒ 不模拟真人资料，保留原版「无联盟」空态 + -1 哨兵。
                view.Title = title;
                view.AllianceName = "";
                view.BadgeId = null;
                view.BadgeTier = 0;
                view.PlayerScore = -1;
                view.AllianceScore = -1;
                view.AllianceSimulated = false;
                view.Source = SourceOnlineNoPayload;
                view.SourceMembers = 0;

                // 🔶 自己设计（非原版）· 可选公开外观档案（对端自报、纯展示装饰、不可信）：只把 id 拿到**本机**外观表里查，
                //   查到才替换；⛔ 不把 id/名字直接印到面板上，⛔ 不改 PlayerName（握手名）/联盟/评级/个人分/模拟旗标/Source。
                //   没有档案 / 档案是别的版本 / 查不到 ⇒ 保持上面的原行为（HUD 近似、无边框）。传给离线人机分支也不会被用到。
                bool titleFilled = false, avatarFilled = false, borderFilled = false;
                if (peerProfile != null)
                {
                    string tid = peerProfile.titleId;
                    if (!string.IsNullOrEmpty(tid))
                    {
                        int ti = ProfileData.IndexOfTitleId(tid);
                        var titles = ProfileData.Titles;
                        if (ti >= 0 && titles != null && ti < titles.Count && titles[ti] != null && !string.IsNullOrEmpty(titles[ti].Name))
                        { view.Title = titles[ti].Name; titleFilled = true; }
                    }
                    string aid = peerProfile.avatarId;
                    if (!string.IsNullOrEmpty(aid))
                    {
                        int ai = ProfileData.IndexOfAvatarId(aid);
                        var avatars = ProfileData.Avatars;
                        if (ai >= 0 && avatars != null && ai < avatars.Count && avatars[ai] != null && !string.IsNullOrEmpty(avatars[ai].Art))
                        { view.AvatarArt = avatars[ai].Art; avatarFilled = true; }
                    }
                    string bid = peerProfile.borderId;
                    if (!string.IsNullOrEmpty(bid))
                    {
                        var borders = ProfileData.Borders;
                        if (borders != null)
                        {
                            for (int i = 0; i < borders.Count; i++)
                            {
                                var b = borders[i];
                                if (b == null || !string.Equals(b.id, bid, StringComparison.Ordinal)) continue;
                                // 与 `ProfileData.EquippedBorderArtName` 同一条归一（原版美术名含空格，资源键用下划线）。
                                if (!string.IsNullOrEmpty(b.art)) { view.AvatarBorderArt = b.art.Replace(' ', '_'); borderFilled = true; }
                                break;
                            }
                        }
                    }
                }
                bool anyFromProfile = titleFilled || avatarFilled || borderFilled;
                Debug.Log("[AllianceBattlePanel] 真实在线 P2P 对端「" + name + "」：只给真实可得字段（名字；称号/头像"
                        + (anyFromProfile ? "优先用对端公开外观档案（schema v1）在本机外观表查到的真实选择" : "沿用 HUD 同源近似「" + title + "」") + "）；"
                        + (anyFromProfile ? "（档案命中：称号=" + (titleFilled ? "是" : "否") + " · 头像=" + (avatarFilled ? "是" : "否") + " · 头像框=" + (borderFilled ? "是" : "否")
                                          + "；档案没给的格子保持原行为）" : "")
                        + "对手联盟/联盟评级/徽章/个人分不在 P2P 握手/公开外观档案里 ⇒ 保持原版 NotInAnAlliance 空态（不拿模拟值冒充真人；接云端/扩协议见交付说明接口清单）。");
                return view;
            }

            int army = ArmyIcons.Id(foeFaction ?? "");
            if (army <= 0) army = OfflineRoster[(int)(Mix(unchecked((uint)seed) ^ 0x5BD1E995u) % (uint)OfflineRoster.Length)].Army;

            // 本地权威联盟快照（仅已载入时读；不因点一下面板就触发播种/写盘）。生产里 MainMenuRuntime.Build 已 EnsureLoaded。
            string ownId = null, ownName = null;
            List<SocialData.AllianceGroupDto> world = null;
            if (SocialData.AllianceLoaded)
            {
                try
                {
                    var own = SocialData.AllianceCurrentGroupSnapshot();
                    if (own != null) { ownId = own.Id; ownName = (own.Name ?? "").Trim(); }
                    world = SocialData.AllianceAllGroupsSnapshot();
                }
                catch (Exception e) { Debug.LogWarning("[AllianceBattlePanel] 读取本地联盟快照失败 ⇒ 走内置模拟名册：" + e.Message); world = null; }
            }

            var local = PickLocalAlliance(world, army, ownId, ownName, seed);
            if (local != null)
            {
                view.AllianceName = (local.Name ?? "").Trim();
                view.BadgeId = !string.IsNullOrEmpty(local.BadgeId) ? local.BadgeId : ForgeBadgeOf(army);
                view.BadgeTier = ClampTier(local.BadgeTier);
                view.AllianceScore = Mathf.Max(0, local.Rating);
                view.Source = SourceLocalSnapshotPrefix + (local.Id ?? "");
                view.SourceMembers = local.Members != null ? local.Members.Count : 0;
            }
            else
            {
                var r = RosterFor(army);
                string nm = r.Name;
                if (!string.IsNullOrEmpty(ownName) && string.Equals(nm, ownName, StringComparison.OrdinalIgnoreCase)) nm = r.AlternativeName;
                if (!string.IsNullOrEmpty(ownName) && string.Equals(nm, ownName, StringComparison.OrdinalIgnoreCase)) nm = r.AlternativeName + " II";
                view.AllianceName = nm;
                view.BadgeId = r.BadgeId;
                view.BadgeTier = ClampTier(r.Tier);
                view.AllianceScore = r.Rating;
                view.Source = SourceLocalRosterPrefix + army;
                view.SourceMembers = 0;
            }
            view.PlayerScore = SimulatedPersonalScore(army, seed);
            view.AllianceSimulated = true;

            Debug.Log("[AllianceBattlePanel] 🔶 离线人机对手「" + name + "」阵营=" + (foeFaction ?? "<空>") + "(army=" + army + ")"
                    + " · 称号/HUD同源「" + title + "」· 头像「" + (view.AvatarArt ?? "<无>") + "」"
                    + " · 模拟联盟「" + view.AllianceName + "」 徽章=" + (view.BadgeId ?? "<null>") + "×TIER" + view.BadgeTier
                    + " 联盟分=" + view.AllianceScore + " 来源=" + view.Source + (view.SourceMembers > 0 ? "（本地快照成员 " + view.SourceMembers + " 人）" : "（内置模拟名册）")
                    + " · 个人分=" + view.PlayerScore + "（🔶 本地模拟 1..120，非真实段位；不冒充对端真账号）");
            return view;
        }
    }
}
