// CampaignLocalTracks.cs — 🔶 自己设计（非原版）：其余 12 个阵营的**本地自设计**战役轨道
//
// ============================ 这是什么 / 不是什么 ============================
//  ✅ 原版（本地可读）：`Shell/CampaignData.cs` 里的 Ultramarines 47 节点（`UM0`…`UM47`，缺 `UM14`）与 89 条奖励。
//    本地导出的 `Campaign Node Data*.json` 只有 `UM` 前缀这一套（见 `CampaignData.cs` 文件头）。
//  🔶 自己设计（非原版）：Goff / SaimHann / Sautekh / BlackLegion / Leviathan / TauEmpire / Sororitas /
//    Genestealers / AstraMilitarum / DarkAngels / EmperorsChildren / SpaceWolves 这 12 个阵营的战役：
//      · **节点图**逐项复用 UM 的拓扑：同样的 47 格、同样的下标、同样的 `(x,y)`、同样的 `Cost` / `IsRepeatable` /
//        `HasPremium` / `Next`；只把节点 id 换成「该阵营短前缀 + UM 的数字后缀」（例：Goff `GOF0`…`GOF47`，同样缺 14）。
//      · **奖励分布**同样 1:1 复用 UM 的 47 节点 × 89 条（基础 70 / 高级 19）：每个 UM 奖励槽映射成「同类型、该阵营的」
//        本地现有物品 id（见下「映射规则」）。**这不是官方数值 / 官方掉落 / 官方排期**——只是离线可玩的本地分配。
//      · **运行时状态**（基础/高级已领、会话内解锁）保存在本文件的 `Track` 里；由 `CampaignData` 统一调度并落盘
//        `SaveKeys.ActiveCampaign`（节点 id 作为已领条目的键）。本文件**不写盘、不读盘、不联网**。
//
// ============================ 映射规则（UM 官方奖励槽 → 本阵营本地奖励）============================
//  ① `UM_SK_Starter`                         → 该阵营官方新手预组 id（`prebuilt_deck_lists.json` 里 13 个 `*_SK_Starter` 都在）。
//  ② `DT Ultramarines All / R3 / R4`         → 该阵营卡包掉落表：
//        · Goff / EmperorsChildren / SpaceWolves：用**官方** `booster_tables.json` 里的该阵营表（官方 SO 实读）。
//        · 其余 9 个：官方表里没有它们的卡包/掉落表 ⇒ 用仓库里**既有的**离线 mod 自设计 overlay
//          `Resources/offline_mod_booster_tables.json` 的 `offline_mod::DT <Army> All/R3/R4`（同为 🔶 自设计数据，不新造资产）。
//  ③ `Booster Pack Ultramarines`             → 同上：Goff / EC / SW 用官方 `Booster Pack …`；其余 9 个用 overlay 的
//        `offline_mod::Booster Pack <Army>`。
//  ④ `WildcardUltramarines1..4`              → `Wildcard<Army>1..4`。⚠️ 本地只导出过 UM 的 4 份 Wildcard SO；其余阵营的
//        id 是按同一条被 `ItemDrawer.Spec` / `RewardService.CollectWildcardRewardById` 认得的命名模式推广（自设计）。
//  ⑤ `C2`（水晶，8 条）                       → 原样 `C2`；数量照 UM（400 / 500）。
//  ⑥ 15 个 UM 卡奖励（`UM34` … `UM18`，全是稀有/史诗 单位/战术）→ 该阵营官方卡池 `cards_engine.json` 里
//        **同稀有度、同类型、常规 `<前缀><数字>` id** 的卡；在同一 (稀有度,类型) 桶里按「法力费最接近 UM 那张 →
//        费低优先 → id 字典序」贪心取，不重复。只取数据、不新造卡。
//  ⑦ 7 个 32 位 hex 外观奖励：全部取官方 `profile_cosmetics.json` / `Cardbacks.json` 里**属于该阵营**的现有 id：
//        · `UM Campaign 1/2` 头衔 → 该国 `* Campaign 1/2` 头衔（13 阵营各两条，官方表现读）；
//        · 三个头像（官方 UM 用的是 Bladeguard / Reiver / Chaplain 三槽）→ 该国官方头像表里 `rar == 0` 的三张
//          （优先同名兵种：DA 的 Bladeguard Veteran / Reiver / Chaplain、SW 的 Thunderwolf Cavalry / Blackmane Reiver /
//          Wolf Priest 等；具体见下表注释）；
//        · 卡背 Free / Premium → 该国官方 `Cardback_*_Campaign_Free/Premium`（GSC / AM / DA / EC 没有名为 Campaign 的
//          卡背对，取该国官方卡背各一张：GSC Dawn of Uprising / Purestrain；AM Shield of Humanity / Hammer of the Emperor；
//          DA The First Legion / Knights of Caliban；EC Emperors Children / Genesis of Perfection）。
//      ⚠️ 这些外观在本地按「全解锁」口径本来就拥有（`RewardService.CollectCosmeticRewardById` 净零、出声）——
//         把它们摆上奖励槽只是沿用 UM 的槽位结构，不是「本地独占解锁」。
//  ⑧ 任何未映射的官方奖励 id → `Debug.LogError` 出声并退回 `C2` 同数量（⛔ 不静默）。当前官方表 32 个唯一 id 全部有映射。
using System;
using System.Collections.Generic;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）：12 个非 UM 阵营的本地战役轨道（懒生成、确定性、无外部运行时数据）。</summary>
    public static class CampaignLocalTracks
    {
        /// <summary>该阵营的一条本地轨道（节点表 + 奖励表 + 三个进度数组）。</summary>
        public sealed class Track
        {
            public readonly string Army;
            public readonly string Prefix;
            public readonly CampaignData.NodeSpec[] Nodes;
            public readonly CampaignData.RewardSpec[][] Rewards;
            /// <summary>基础档已领（对应 `CampaignData._base`，按节点下标）。</summary>
            public readonly bool[] Base;
            /// <summary>高级档已领（对应 `CampaignData._prem`）。</summary>
            public readonly bool[] Prem;
            /// <summary>会话内被 Collect 当场解锁的后继（对应 `CampaignData._sessionUnlocked`）。</summary>
            public readonly bool[] SessionUnlocked;
            /// <summary>任一前驱已领基础档即解锁（对应 `CampaignData._prev`）。</summary>
            public readonly int[][] Prev;

            internal Track(string army, string prefix, CampaignData.NodeSpec[] nodes, CampaignData.RewardSpec[][] rewards)
            {
                Army = army; Prefix = prefix; Nodes = nodes; Rewards = rewards;
                Base = new bool[nodes.Length];
                Prem = new bool[nodes.Length];
                SessionUnlocked = new bool[nodes.Length];
                var tmp = new List<int>[nodes.Length];
                for (int i = 0; i < nodes.Length; i++) tmp[i] = new List<int>();
                for (int i = 0; i < nodes.Length; i++)
                    foreach (int n in nodes[i].Next) if (n >= 0 && n < nodes.Length) tmp[n].Add(i);
                Prev = new int[nodes.Length][];
                for (int i = 0; i < nodes.Length; i++) Prev[i] = tmp[i].ToArray();
            }

            public int IndexOf(string nodeId)
            {
                for (int i = 0; i < Nodes.Length; i++) if (Nodes[i].Id == nodeId) return i;
                return -1;
            }
        }

        /// <summary>一个阵营的奖励映射调色板（全部是现有本地物品 id；选择规则见文件头）。</summary>
        sealed class Palette
        {
            public string Army, Prefix;
            public string StarterDeckId;
            public string BoosterId, DropAll, DropR3, DropR4;
            /// <summary>官方容器行的 `previewSprite` 为空时给节点图标用的既有 booster 图名（null = 走 BoosterTables 行自己的 previewSprite）。</summary>
            public string BoosterIconFallback;
            public string Title1, Title2;
            public string AvatarA, AvatarR, AvatarC;       // UM13 高级 / UM25 基础 / UM43 高级 三槽
            public string CardbackFree, CardbackPremium;
            /// <summary>15 个卡奖励槽，顺序 = <see cref="UmCardOrder"/>。</summary>
            public string[] Cards;
        }

        /// <summary>UM 官方奖励表里 15 个卡奖励，按官方表里出现的先后（= 本地调色板 `Cards` 的下标序）。</summary>
        static readonly string[] UmCardOrder =
        {
            "UM34", "UM2", "UM3", "UM27", "UM39", "UM8", "UM13", "UM17",
            "UM24", "UM44", "UM22", "UM55", "UM28", "UM37", "UM18",
        };

        // ============================================================ 12 套调色板（全部来自本地既有官方表 / 既有 offline_mod overlay）
        static readonly Palette[] PaletteTable =
        {
            new Palette
            {
                Army = "Goff", Prefix = "GOF", StarterDeckId = "ORK_SK_Starter",
                BoosterId = "Booster Pack Goff Expansion", BoosterIconFallback = "40K_shop_offer_booster_Goff",   // 官方表；该行 previewSprite 为空 ⇒ 退官方 Legendary Goff 的同款包图
                DropAll = "DT Goff All", DropR3 = "DT Goff R3", DropR4 = "DT Goff R4",
                Title1 = "1f8e6335dfca7dc4898fdab021496ba6", Title2 = "f0d4432d241d5ad40a23154af07c7f77",       // GOF Campaign 1 / 2
                AvatarA = "51dd251f8f95a4e018249b84cbe5a6ff",                                                    // Nob
                AvatarR = "a4c4a8ba760f448718319278f17236da",                                                    // Stormboy
                AvatarC = "6daac2ef7975dca43b4af1caaa86d192",                                                    // Wurrboy
                CardbackFree = "7a504f07fd985ef489440b8d11180057", CardbackPremium = "5bdf38728ec08844083751ea725dde5a",
                Cards = new[]
                {
                    "GOF101", "GOF78", "GOF4", "GOF24", "GOF105", "GOF65", "GOF13", "GOF17",
                    "GOF19", "GOF40", "GOF61", "GOF12", "GOF70", "GOF41", "GOF20",
                },
            },
            new Palette
            {
                Army = "SaimHann", Prefix = "ASH", StarterDeckId = "ASH_SK_Starter",
                BoosterId = "offline_mod::Booster Pack SaimHann",                                               // 官方表无此阵营 ⇒ 既有 offline_mod overlay
                DropAll = "offline_mod::DT SaimHann All", DropR3 = "offline_mod::DT SaimHann R3", DropR4 = "offline_mod::DT SaimHann R4",
                Title1 = "a53dd41d79e85c7418f7d7ff45a37b17", Title2 = "1ef1de47894b85446b0893497db6884b",       // ASH Campaign 1 / 2
                AvatarA = "ec7040eeb443348fa9f03aae2638e38e",                                                    // Howling Banshee
                AvatarR = "0c1a678fd386f449db1c0015a171a773",                                                    // Death Spinner Warp Spider
                AvatarC = "93c95e2c5f3f444c6a6c159fe668f61f",                                                    // Warlock
                CardbackFree = "00346e3d75a0542caad6ce7c2e39cbad", CardbackPremium = "28f4d27a61ec48141a605c4f31fd578a",
                Cards = new[]
                {
                    "ASH40", "ASH4", "ASH6", "ASH30", "ASH73", "ASH10", "ASH19", "ASH25",
                    "ASH69", "ASH47", "ASH21", "ASH11", "ASH33", "ASH48", "ASH31",
                },
            },
            new Palette
            {
                Army = "Sautekh", Prefix = "SAU", StarterDeckId = "SAU_SK_Starter",
                BoosterId = "offline_mod::Booster Pack Sautekh",
                DropAll = "offline_mod::DT Sautekh All", DropR3 = "offline_mod::DT Sautekh R3", DropR4 = "offline_mod::DT Sautekh R4",
                Title1 = "1512bb5fad44e9b439b72b40dcccfbb7", Title2 = "570192c9c87481945991f7fbaa041324",       // SAU Campaign 1 / 2
                AvatarA = "414447bcdb0284434baaee1620003ff8",                                                    // Immortals Phalanx
                AvatarR = "3549b8471bba5405fb68e8a0a1ca05a8",                                                    // Flayed One
                AvatarC = "c6849da20fab24771a6733da8d730af3",                                                    // Royal Warden
                CardbackFree = "7aa743e46193140b99ce2d208cf9a070", CardbackPremium = "a226d246e95c7e74cbdd440328f4d359",
                Cards = new[]
                {
                    "SAU40", "SAU2", "SAU4", "SAU32", "SAU52", "SAU12", "SAU13", "SAU23",
                    "SAU26", "SAU47", "SAU25", "SAU11", "SAU30", "SAU74", "SAU70",
                },
            },
            new Palette
            {
                Army = "BlackLegion", Prefix = "BL", StarterDeckId = "BL_SK_Starter",
                BoosterId = "offline_mod::Booster Pack BlackLegion",
                DropAll = "offline_mod::DT BlackLegion All", DropR3 = "offline_mod::DT BlackLegion R3", DropR4 = "offline_mod::DT BlackLegion R4",
                Title1 = "861ff17d738034f4ea25372ac440de7b", Title2 = "b8d6e0e6db867cd429db5c7716c0fc32",       // BL Campaign 1 / 2
                AvatarA = "73981995784b94157946a395283630b8",                                                    // Maulerfiend
                AvatarR = "1cc862adb1ca94fb29e84805895cfa8a",                                                    // Child of Torment
                AvatarC = "d35fd599b9f3e47f38ff230d75623a7e",                                                    // Sorcerer
                CardbackFree = "01544685e30e1404f848876965c9f238", CardbackPremium = "a6130240daaaf4af7b079763c5435a16",
                Cards = new[]
                {
                    "BL42", "BL1", "BL4", "BL30", "BL75", "BL10", "BL12", "BL22",
                    "BL27", "BL48", "BL20", "BL8", "BL31", "BL64", "BL69",
                },
            },
            new Palette
            {
                Army = "Leviathan", Prefix = "TL", StarterDeckId = "TL_SK_Starter",
                BoosterId = "offline_mod::Booster Pack Leviathan",
                DropAll = "offline_mod::DT Leviathan All", DropR3 = "offline_mod::DT Leviathan R3", DropR4 = "offline_mod::DT Leviathan R4",
                Title1 = "281a4a4e65493d642a216fa258866a06", Title2 = "842000c5e7903d9459f299561c578c10",       // TL Campaign 1 / 2
                AvatarA = "e0d7eafb817ef4ac190583ced2ad0a43",                                                    // Tyranid Warrior
                AvatarR = "b55b03c1c4f6c482c958d78cfd8b42c4",                                                    // Deathleaper
                AvatarC = "ed82702717e3f470b834577a6e4d87d2",                                                    // Broodlord
                CardbackFree = "d496acee924da9b43a4b8465c35f7f7c", CardbackPremium = "93c67074ca82af6479e076c0dc4fd7b9",
                Cards = new[]
                {
                    "TL33", "TL37", "TL3", "TL27", "TL71", "TL5", "TL10", "TL16",
                    "TL18", "TL51", "TL21", "TL6", "TL26", "TL45", "TL68",
                },
            },
            new Palette
            {
                Army = "TauEmpire", Prefix = "TAU", StarterDeckId = "TAU_SK_Starter",
                BoosterId = "offline_mod::Booster Pack TauEmpire",
                DropAll = "offline_mod::DT TauEmpire All", DropR3 = "offline_mod::DT TauEmpire R3", DropR4 = "offline_mod::DT TauEmpire R4",
                Title1 = "6fffdefe261a2584c8e8e49b81db24dd", Title2 = "15e5068f3d2902e42830a0d573bc8802",       // TAU Campaign 1 / 2
                AvatarA = "c0703187c2424455f825431065ea7d9e",                                                    // Riptide Battlesuit
                AvatarR = "722d5ba190a294d27bda36a008a7574a",                                                    // Stealth Battlesuit
                AvatarC = "9df6ce979028f469295ee99c7e723320",                                                    // Pathfinder Shas'ui
                CardbackFree = "93a7273d14f2d344f90326aec15ad574", CardbackPremium = "7dc7ec31bbde93c46b1d3ca1760a2166",
                Cards = new[]
                {
                    "TAU40", "TAU10", "TAU7", "TAU36", "TAU53", "TAU15", "TAU21", "TAU25",
                    "TAU28", "TAU75", "TAU29", "TAU16", "TAU34", "TAU51", "TAU71",
                },
            },
            new Palette
            {
                Army = "Sororitas", Prefix = "SOR", StarterDeckId = "SOR_SK_Starter",
                BoosterId = "offline_mod::Booster Pack Sororitas",
                DropAll = "offline_mod::DT Sororitas All", DropR3 = "offline_mod::DT Sororitas R3", DropR4 = "offline_mod::DT Sororitas R4",
                Title1 = "8b908ccb129a6a545af0618c9b932670", Title2 = "ca970569d07abb54394a417e942d96cb",       // SOR Campaign 1 / 2
                AvatarA = "7d6fa5829d67b4f4c89952a1f54e1b4e",                                                    // Celestian Sacresant Aveline
                AvatarR = "cc6b9262df24347a78a50077473c31f3",                                                    // Sister Superior
                AvatarC = "0f0d4e999f4fb42378296907ba44dd9d",                                                    // Ministorum Priest
                CardbackFree = "20b8d9bd938ca416e9be525def18787c", CardbackPremium = "62d30ba80bf9740ffa8ac1f638508c84",
                Cards = new[]
                {
                    "SOR39", "SOR4", "SOR6", "SOR38", "SOR52", "SOR15", "SOR18", "SOR24",
                    "SOR29", "SOR53", "SOR30", "SOR21", "SOR34", "SOR43", "SOR25",
                },
            },
            new Palette
            {
                Army = "Genestealers", Prefix = "GSC", StarterDeckId = "GSC_SK_Starter",
                BoosterId = "offline_mod::Booster Pack Genestealers",
                DropAll = "offline_mod::DT Genestealers All", DropR3 = "offline_mod::DT Genestealers R3", DropR4 = "offline_mod::DT Genestealers R4",
                Title1 = "bdb3a8a90a4c34437810155b371f311e", Title2 = "787faaa6fb61e4be4b1d5acc5fadeecd",       // GSC Campaign 1 / 2
                AvatarA = "36798e952f6b84384a24c9d62d3270bd",                                                    // Hulking Aberrant
                AvatarR = "18d446d967f814ed6847ac6d3269435d",                                                    // Sanctus
                AvatarC = "448c3736c2b554fa5af16395fe8ac923",                                                    // Magus
                CardbackFree = "a9e3cc532f23540b382d22b2b519c94f", CardbackPremium = "e4bcfea580c6f4e0c964a9e0021ee8e0",   // Dawn of Uprising / Purestrain
                Cards = new[]
                {
                    "GSC39", "GSC5", "GSC8", "GSC33", "GSC75", "GSC17", "GSC24", "GSC21",
                    "GSC30", "GSC44", "GSC27", "GSC10", "GSC34", "GSC41", "GSC12",
                },
            },
            new Palette
            {
                Army = "AstraMilitarum", Prefix = "AM", StarterDeckId = "AM_SK_Starter",
                BoosterId = "offline_mod::Booster Pack AstraMilitarum",
                DropAll = "offline_mod::DT AstraMilitarum All", DropR3 = "offline_mod::DT AstraMilitarum R3", DropR4 = "offline_mod::DT AstraMilitarum R4",
                Title1 = "092d69aa3a6d04a1badaf586eea7f5f9", Title2 = "97651b29c414c4542b46690a3d8e6422",       // AM Campaign 1 / 2
                AvatarA = "ddaf1d47c32f0402eba93fda5c32f65d",                                                    // Bullgryn Bone'ead
                AvatarR = "bc6ccfbbe1c6a944fa1d498a171704e8",                                                    // Ratling
                AvatarC = "775cd6a4271c241069ac7d342da0d3f7",                                                    // Commissar
                CardbackFree = "6edc0c2f2e1c64dfe92a272bab138646", CardbackPremium = "94cae131318c741d191eacd4a9bc64b4",   // Shield of Humanity / Hammer of the Emperor
                Cards = new[]
                {
                    "AM43", "AM6", "AM68", "AM35", "AM53", "AM12", "AM10", "AM23",
                    "AM31", "AM49", "AM29", "AM18", "AM34", "AM52", "AM69",
                },
            },
            new Palette
            {
                Army = "DarkAngels", Prefix = "DA", StarterDeckId = "DA_SK_Starter",
                BoosterId = "offline_mod::Booster Pack DarkAngels",
                DropAll = "offline_mod::DT DarkAngels All", DropR3 = "offline_mod::DT DarkAngels R3", DropR4 = "offline_mod::DT DarkAngels R4",
                Title1 = "52932f46087f846abaf79f771167d84a", Title2 = "0931ea9f23b514e4e842ebf74b579bbe",       // DA Campaign 1 / 2
                AvatarA = "d8b636469d2584aeababf2a9e6b06fcb",                                                    // Bladeguard Veteran
                AvatarR = "36be25e8dfde24c00a6e64c050a1742b",                                                    // Reiver
                AvatarC = "21c37b6fc85354355a0fbe95a3580763",                                                    // Chaplain
                CardbackFree = "ac8bf09615211453c9a95d6ad90341b1", CardbackPremium = "382a1e9de704a43ebb338c1497bcb9d8",   // The First Legion / Knights of Caliban
                Cards = new[]
                {
                    "DA44", "DA5", "DA7", "DA66", "DA56", "DA10", "DA18", "DA26",
                    "DA32", "DA52", "DA28", "DA13", "DA37", "DA54", "DA68",
                },
            },
            new Palette
            {
                Army = "EmperorsChildren", Prefix = "EC", StarterDeckId = "EC_SK_Starter",
                BoosterId = "Booster Pack Emperors Children", BoosterIconFallback = "40K_shop_offer_booster_Emperors_Children",   // 官方表；previewSprite 为空 ⇒ 退既有 offline_mod 同阵营包图
                DropAll = "DT EmperorsChildren All", DropR3 = "DT EmperorsChildren R3", DropR4 = "DT EmperorsChildren R4",
                Title1 = "14ed00b5a32dd9b44a3c5c5495a15d1e", Title2 = "6c017d4e27fdde6479478bfee64e1a69",       // EC Campaign 1 / 2
                AvatarA = "ecc49b412ee05ab489b3a52ac0f5e88d",                                                    // Flawless Blade Champion
                AvatarR = "3476c23a004e24f209b7d3edee5eb12c",                                                    // Infractor
                AvatarC = "6777536f69525455a8a1a491da133d8d",                                                    // Slaanesh Sorcerer
                CardbackFree = "325fc8c467671664eab5b5e7896811f4", CardbackPremium = "10aa4a5f577a64c48a8d829d9f9b4f03",   // Emperors Children / Genesis of Perfection
                Cards = new[]
                {
                    "EC40", "EC17", "EC33", "EC29", "EC46", "EC1", "EC10", "EC12",
                    "EC26", "EC38", "EC23", "EC19", "EC13", "EC49", "EC15",
                },
            },
            new Palette
            {
                Army = "SpaceWolves", Prefix = "SW", StarterDeckId = "SW_SK_Starter",
                BoosterId = "Booster Pack Space Wolves", BoosterIconFallback = "40K_shop_offer_booster_Space_Wolves",   // 官方表；previewSprite 为空 ⇒ 退既有 offline_mod 同阵营包图
                DropAll = "DT SpaceWolves All", DropR3 = "DT SpaceWolves R3", DropR4 = "DT SpaceWolves R4",
                Title1 = "0e403fdff06e0024092b4370a995f13e", Title2 = "63825c38af027c345b2a42b665d00ca4",       // SW Campaign 1 / 2
                AvatarA = "30a61f52468b6294882a1432777f390c",                                                    // Thunderwolf Cavalry
                AvatarR = "f7fe2742b7cb1f345848e516361ecbce",                                                    // Blackmane Reiver
                AvatarC = "1ad1c92a7796d479cb58965b254b7afd",                                                    // Wolf Priest
                CardbackFree = "07b44a359d4e74a87aa0ba04070c4079", CardbackPremium = "84b39adf4d0d74d59b78e5afffccde59",
                Cards = new[]
                {
                    "SW48", "SW4", "SW6", "SW35", "SW50", "SW11", "SW19", "SW25",
                    "SW29", "SW52", "SW30", "SW14", "SW34", "SW49", "SW20",
                },
            },
        };

        static readonly Dictionary<string, Palette> _paletteByArmy = BuildPaletteMap();
        static readonly Dictionary<string, Track> _byArmy = new Dictionary<string, Track>(StringComparer.Ordinal);
        static readonly object _gate = new object();

        static Dictionary<string, Palette> BuildPaletteMap()
        {
            var m = new Dictionary<string, Palette>(StringComparer.Ordinal);
            for (int i = 0; i < PaletteTable.Length; i++) m[PaletteTable[i].Army] = PaletteTable[i];
            return m;
        }

        /// <summary>12 个有本地自设计战役的阵营（顺序见 <see cref="PaletteTable"/>；不含 Ultramarines）。</summary>
        public static string[] Armies
        {
            get
            {
                var o = new string[PaletteTable.Length];
                for (int i = 0; i < o.Length; i++) o[i] = PaletteTable[i].Army;
                return o;
            }
        }

        /// <summary>该阵营是不是本表里的 12 个本地自设计轨道之一（Ultramarines 走官方表 ⇒ false）。</summary>
        public static bool IsLocalArmy(string army)
        {
            return !string.IsNullOrEmpty(army) && _paletteByArmy.ContainsKey(army);
        }

        /// <summary>取该阵营的轨道（懒生成一次，之后同一实例带状态）。不是这 12 个之一 ⇒ null（Ultramarines 不归本表管）。</summary>
        public static Track ForArmy(string army)
        {
            if (string.IsNullOrEmpty(army)) return null;
            Palette p;
            if (!_paletteByArmy.TryGetValue(army, out p)) return null;
            lock (_gate)
            {
                Track t;
                if (_byArmy.TryGetValue(army, out t) && t != null) return t;
                t = Generate(p);
                _byArmy[army] = t;
                return t;
            }
        }

        /// <summary>已经生成过实体的轨道数（只读诊断：不触发懒生成）。</summary>
        public static int BuiltTrackCount { get { return _byArmy.Count; } }

        /// <summary>自检用：把已生成的 12 套轨道进度清空（未生成的不用清，下次生成本来就是空态）。不碰盘。</summary>
        public static void ResetAllForTest()
        {
            lock (_gate)
            {
                foreach (var kv in _byArmy)
                {
                    Track t = kv.Value;
                    if (t == null) continue;
                    for (int i = 0; i < t.Nodes.Length; i++) { t.Base[i] = false; t.Prem[i] = false; t.SessionUnlocked[i] = false; }
                }
            }
        }

        /// <summary>从存档恢复一条已领记录（按节点 id 找主人；找不到 ⇒ false）。只改内存。</summary>
        public static bool MarkClaimedFromSave(string nodeId, bool premium)
        {
            if (string.IsNullOrEmpty(nodeId)) return false;
            for (int i = 0; i < PaletteTable.Length; i++)
            {
                Track t = ForArmy(PaletteTable[i].Army);
                int idx = t.IndexOf(nodeId);
                if (idx < 0) continue;
                if (premium) t.Prem[idx] = true; else t.Base[idx] = true;
                return true;
            }
            return false;
        }

        /// <summary>节点前缀 → 所属阵营（只读诊断 / 自检用）；找不到 ⇒ null。</summary>
        public static string ArmyOfNodeId(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return null;
            for (int i = 0; i < PaletteTable.Length; i++)
            {
                Palette p = PaletteTable[i];
                if (nodeId.StartsWith(p.Prefix, StringComparison.Ordinal)) return p.Army;
            }
            return null;
        }

        // ============================================================ 生成（确定性：无随机、无时间、无外部 I/O）

        static Track Generate(Palette p)
        {
            var srcNodes = CampaignData.OfficialNodes;
            var srcRewards = CampaignData.OfficialRewards;
            int n = srcNodes.Length;
            var nodes = new CampaignData.NodeSpec[n];
            for (int i = 0; i < n; i++)
            {
                var s = srcNodes[i];
                string suffix = s.Id.StartsWith("UM", StringComparison.Ordinal) ? s.Id.Substring(2) : s.Id;
                int[] next = s.Next == null ? new int[0] : (int[])s.Next.Clone();
                nodes[i] = new CampaignData.NodeSpec(p.Prefix + suffix, s.X, s.Y, s.Cost, s.Repeatable, s.HasPremium, next);
            }
            var rewards = new CampaignData.RewardSpec[n][];
            int unmapped = 0;
            for (int i = 0; i < n; i++)
            {
                var src = (i < srcRewards.Length && srcRewards[i] != null) ? srcRewards[i] : new CampaignData.RewardSpec[0];
                var dst = new CampaignData.RewardSpec[src.Length];
                for (int k = 0; k < src.Length; k++) dst[k] = MapReward(p, src[k], ref unmapped);
                rewards[i] = dst;
            }
            if (unmapped > 0)
                UnityEngine.Debug.LogError("[CampaignLocalTracks] 🔶 自设计轨道 `" + p.Army + "` 有 " + unmapped
                    + " 条官方奖励没有映射（已退回 C2）—— 官方奖励表变了就回来补 CampaignLocalTracks.MapReward");
            return new Track(p.Army, p.Prefix, nodes, rewards);
        }

        static CampaignData.RewardSpec MapReward(Palette p, CampaignData.RewardSpec r, ref int unmapped)
        {
            string id = r.Id ?? "";
            string mapped = null;
            if (id == "UM_SK_Starter") mapped = p.StarterDeckId;
            else if (id == "Booster Pack Ultramarines") mapped = p.BoosterId;
            else if (id == "DT Ultramarines All") mapped = p.DropAll;
            else if (id == "DT Ultramarines R3") mapped = p.DropR3;
            else if (id == "DT Ultramarines R4") mapped = p.DropR4;
            else if (id == "C2") mapped = id;
            else if (id.StartsWith("WildcardUltramarines", StringComparison.Ordinal))
                mapped = "Wildcard" + p.Army + id.Substring("WildcardUltramarines".Length);
            else if (id == "643ee10a8aeb99a4990e3bb9a2a0faf8") mapped = p.Title1;
            else if (id == "c79939c3d8c97438980edf66e212c412") mapped = p.AvatarA;
            else if (id == "d139f53f941ce40f88bd07adf20c08ad") mapped = p.AvatarR;
            else if (id == "10a1e3f4c77c0491196b655ad4d7d72d") mapped = p.CardbackFree;
            else if (id == "3a65e0454212c48d0a1c03a500b83262") mapped = p.AvatarC;
            else if (id == "dd590709eb8591e4c997d3079221294c") mapped = p.Title2;
            else if (id == "8c4524d276408314bb4af76ff397c62f") mapped = p.CardbackPremium;
            else
            {
                int slot = Array.IndexOf(UmCardOrder, id);
                if (slot >= 0 && p.Cards != null && slot < p.Cards.Length) mapped = p.Cards[slot];
            }
            if (string.IsNullOrEmpty(mapped))
            {
                unmapped++;
                UnityEngine.Debug.LogError("[CampaignLocalTracks] 🔶 自设计轨道 `" + p.Army + "`：官方奖励 id `" + id + "` 没有映射");
                mapped = "C2";
            }
            return new CampaignData.RewardSpec(mapped, r.Quantity, r.Tier, r.IsEphemeral, r.EphemeralMs, r.ConvertedInto);
        }

        /// <summary>只读自检：12 套 × 47 节点 × 89 条奖励；`HasPremium` 与奖励表逐格一致；返回不一致条数。</summary>
        public static void SelfCheck(out int tracks, out int nodes, out int rewards, out int mismatch)
        {
            tracks = PaletteTable.Length; nodes = 0; rewards = 0; mismatch = 0;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int a = 0; a < PaletteTable.Length; a++)
            {
                Track t = ForArmy(PaletteTable[a].Army);
                if (t == null) { mismatch++; continue; }
                if (t.Nodes.Length != 47) mismatch++;
                if (t.Rewards.Length != t.Nodes.Length) mismatch++;
                for (int i = 0; i < t.Nodes.Length; i++)
                {
                    nodes++;
                    if (!ids.Add(t.Nodes[i].Id)) mismatch++;
                    var rw = t.Rewards[i] ?? new CampaignData.RewardSpec[0];
                    rewards += rw.Length;
                    bool anyPrem = false;
                    for (int k = 0; k < rw.Length; k++) if (rw[k].Tier == CampaignData.TierPremium) anyPrem = true;
                    if (anyPrem != t.Nodes[i].HasPremium) mismatch++;
                    if (rw.Length == 0) mismatch++;
                }
            }
        }
    }
}
