// ForgeData.cs — 锻造厂页的**本地数据源**（单机版）
//
// ============================ 这是**我们自建**的，不是原版的做法 ============================
// 🔴 原版这一整套是**服务端**的：反编译实证 `ForgeWindowTab.SelectArmy` 取的是
//    `LiveOpsManager.GetHandler<ForgeHandler>()` 里的 Forge 存档，`currentPoints` / `rewardsCollected` /
//    每级所需 `Points` / 奖励物品 `RewardInfo` **全在远端**；`Debug Set Forge` 走的是
//    PlayFab 云脚本 `"SetForgeLevel"`。原版已关服 ⇒ **本地一条都取不到**。
//    ⇒ 照「日常」那一层的先例（`Shell/DailyData.cs`）：**数据由我们自建，并在这里逐条标明「我们挑的」**。
//
// ✅ **照原版的**：底层的**状态机语义** —— 四态 `Locked(0) / InProgress(1) / ToCollect(2) / Collected(4)`
//    （枚举出处 `d:/2/tools/il2cpp_out/dump.cs:68148-68157`，判定公式出处
//    `d:/2/tools/decomp_full/ForgeRewardItemContainer__Initialize.c:57-75` 与 `__GetLevelState.c:6-15`）：
//      · `rewardsCollected == index`（这格是下一个该领的）且 `currentPoints >= 本格 Points` → **ToCollect**
//      · `currentPoints < 本格 Points` → **InProgress**
//      · 前一格还没达标 → **Locked**
//      · `index < rewardsCollected` → **Collected**
//    ⇒ **经验是累计的、领取只把 `rewardsCollected` 加一**（不扣经验）—— 这条照原版。
//    · 升级文案 `"{0} {1}/{2}"` + 本地化键 `"MainMenu/Level"`（出处 `ForgeWindowTab__RefreshLevel.c:40-50`，
//      三个字面量地址已解析）⇒ 显示成 `Level 3/50`。
//
// ❌ **我们挑的**：阵营列表的初值、每级所需经验的曲线、每级奖励的图标与数量、起始等级与经验。
//
// ⏭ **接线点**：以后若做 P2P / 存档，这里是唯一要换掉的地方（调用方只认下面这几个静态入口）。
//
// ============================ 🆕 2026-12-27 · N-07「离线闭环」补缺（全部 🔶 自己设计（非原版））============================
//  用户已授权：原版锻造依赖服务器的部分，离线版用我们自己的本地规则补成真闭环。仍然照原版的是上面那条状态机
//   与「经验累计、领取不扣经验」；**下面三件事原版都在服务端、本地没有对应物，规则是我们自定的**：
//    ① 存档：SaveCenter key `_ours_ForgeLocal`（`_ours_` 前缀天然放行；不进 SaveKeys.All ⇒ 原版 51 条键表不变）。
//       payload = 每阵营 `level`（= rewardsCollected，已领格数）/ `points`（= currentPoints，累计经验）/ `grantedLevels`
//       （已经**真发过奖**的格号，幂等账）。第一次在真落盘环境跑 ⇒ 用本文件既有的自设计演示初值起账并立即落盘；
//       之后从盘上恢复。`SaveCenter.StoreOn == false`（批处理 / 编辑器且没设临时 OverrideRoot）⇒ 只改内存、一个字节都不碰，
//       `ResetForTest` 回演示初值、不删盘；`ReloadFromDiskForTest` 模拟重开进程。⚠️ 演示初值里「已领」的那些格子是
//       旧占位夹具，**不追溯发奖**；`grantedLevels` 从真正的 Claim 成功那一刻开始记账。
//    ② 真发奖：`Claim` 成功时把该格奖励真发进玩家本地万能卡正本 `CardProgress`（按 army|rarity 分桶，合成/扣减都读它）
//       —— 复用 RewardService 发万能卡走的同一个口 `CardProgress.GrantWildcards`（`Wildcard{army}{1..4}` 对应四档）。
//       发奖在 `ForgeData.Claim` 这个权威口里做一次；`RewardWindow.ShowCollected` 只是展示，不再发第二次。
//       发放失败 ⇒ 本次领取不生效（进度回滚，出声）；进度落盘失败 ⇒ 尽力用 `CardProgress.TrySpendWildcard` 退回并回滚内存。
//    ③ 本地点数来源：`AddPointsLocal`（正向）· `CampaignRewardClaimPoints = 10` · 每完成一次本地战役节点领奖
//       （`CampaignTab.GrantCampaignRewards` 末尾）给 `ForgeData.Selected` 记 +10 锻造点，落盘并刷 `ForgeBadge`。
//       ⛔ 战斗结算里不自造点数（仍守 2026-10-31 的原版口径）；只挂本地领奖这一条既有非战斗动作。
using System.Collections.Generic;

namespace CardPresentation
{
    /// <summary>单机版的「锻造厂」状态（演示初值可复现；真落盘环境从 `_ours_ForgeLocal` 恢复）。</summary>
    public static class ForgeData
    {
        /// 🔶 自己设计（非原版）：锻造轨道格数 50 · 唯一依据是 prefab 占位文案 `Level 1/50`，原版真实格数在服务端 · TODO(谁定的)｜原注：<summary>轨道格数（= `LevelText` 的分母）。⚠️ **我们挑的 50** ——
        /// 唯一的依据是 prefab 里那句占位文案 `Level 1/50`（`l3_rect_full.txt:229` 那一格，
        /// 原版真实格数在服务端）。**别把它当成原版数字。**</summary>
        public const int MaxLevel = 50;

        /// <summary>13 个阵营。**顺序照卡池实测**（`Assets/RuleEngine/Resources/cards_engine.json` 里 faction 的出现频次序）。
        /// ⚠️ 图标**不在这里写死** —— 走 `DeckRuntime.FactionIcon`（那条映射是全工程唯一一份，别抄第二份）。</summary>
        public static readonly string[] Armies =
        {
            "Ultramarines", "Goff", "SaimHann", "BlackLegion", "DarkAngels", "Genestealers", "TauEmpire",
            "Sautekh", "AstraMilitarum", "Leviathan", "Sororitas", "EmperorsChildren", "SpaceWolves",
        };

        /// <summary>一格奖励。⚠️ **「哪一级给什么」是我们挑的**（原版 `RewardInfo` 在服务端）。
        /// <para>🔴 **2026-10-12（A401）就地订正**：原来这个结构里只有 `Text`（显示用的**字符串**），
        /// 于是「领到多少」这件事**在数据侧不是一个数** —— 接领奖窗时要再 `int.Parse` 一次字符串
        /// （两个地方各认一次同一个数 = 迟早不一致）。现在数量就是 `Qty` 一个 `int`，
        /// `Text` 由它派生。</para>
        /// <para>🔴 **2026-10-17（界面线 T21）**：加 `WildcardRarity` —— 原版锻造奖励不是「一张图标」，
        /// 而是**野牌 / 增强包**（实拍 `奖励—锻造厂的参考图.png`：紫/绿野牌 + 一包卡），由
        /// `ItemDrawer.Draw` 整层画出来（卡面图 + 品阶 + 阵营名 + 数量 + 阵营小徽）。
        /// ⇒ 我们的奖励改成**真野牌**（`40k_general_wildcard_*` 四档图本地都在），
        /// 「哪一级给哪档」仍是我们挑的（服务端数据本地没有）。</para></summary>
        public struct Reward
        {
            /// <summary>奖励图名（野牌 = `40k_general_wildcard_{common,rare,epic,legendary}`；
            /// 领奖窗也读它）。</summary>
            public string Art;
            /// <summary>发多少（原版 `RewardInfo.quantity` 那一格）。**领奖窗与卡面下方那行字都读它**。</summary>
            public int Qty;
            /// <summary>野牌稀有度 **1..4**（`cardRarity` 那一档）；`0` = 不是野牌（走旧那条裸图）。
            /// ⚠️ 渲染时拼成 `Wildcard<阵营><稀有度>` 交给 `ItemDrawer.Spec` —— 阵营取**当前选中的阵营**。</summary>
            public int WildcardRarity;
            /// <summary>兜底短名（抽屉取不到图时占位板上用；野牌那两档用不到）。</summary>
            public string Label;
            /// <summary>显示在奖励下方的数量。**由 `Qty` 派生** —— ⛔ 别在 `Palette` 里再手写一个数字。</summary>
            public string Text { get { return Qty.ToString(); } }
        }

        // 🔶 自己设计（非原版）：锻造奖励表（哪一级给哪档） · 原版在服务端 · TODO(谁定的)｜原注：⚠️ **我们挑的奖励表**：按「每级轮换」编。🔴 **2026-10-17（T21）**：从四张货币图标
        //    改成**四档真野牌**（图 = 原版 `40k_general_wildcard_*`，判据 = 实拍那三张卡 + `ItemDrawer`
        //    的 `Wildcard` 抽屉）。**「哪一级给哪档」仍是我们挑的**（原版在服务端）—— 如实标。
        static readonly Reward[] Palette =
        {
            new Reward { Art = "40k_general_wildcard_epic",      Qty = 1, WildcardRarity = 3 }, // 史诗通用牌（实拍紫色那张）
            new Reward { Art = "40k_general_wildcard_rare",      Qty = 1, WildcardRarity = 2 }, // 稀有通用牌（实拍绿色那张）
            new Reward { Art = "40k_general_wildcard_legendary", Qty = 1, WildcardRarity = 4 }, // 传说通用牌
            new Reward { Art = "40k_general_wildcard_common",    Qty = 1, WildcardRarity = 1 }, // 普通通用牌
        };

        /// <summary>第 `level` 格（0 基）的奖励。⚠️ 我们挑的。</summary>
        public static Reward RewardAt(int level) { return Palette[((level % Palette.Length) + Palette.Length) % Palette.Length]; }

        /// <summary>第 `level` 格（0 基）**累计**需要的经验。⚠️ **我们挑的曲线**（原版曲线在服务端）：
        /// 每级 +100，每满 5 级再叠一个 20·n·(n/5) 的台阶 —— **单调递增**、好读。
        /// **累计**语义照原版（判据是 `currentPoints >= 本格 Points`，本格 Points 就是累计门槛 —— 见文件头）。</summary>
        public static int NeededAt(int level)
        {
            int n = level + 1;
            return 100 * n + 20 * n * (n / 5);
        }

        // 🔶 自己设计（非原版）：每阵营的锻造进度初值 · 原版在服务端存档 · TODO(谁定的)｜原注：---- 每个阵营的进度。⚠️ **初值全是我们挑的**（原版在服务端存档里）。
        //      故意造出四种状态都出现的情况，好让四种格子都能在画面上验到：
        //        第 1 个：已满级（全 Collected）· 第 2 个：正好可领（ToCollect）
        //        第 3 个：差一点（InProgress）· 其余：按索引错开
        static readonly Dictionary<string, int> _level = new Dictionary<string, int>();
        static readonly Dictionary<string, int> _points = new Dictionary<string, int>();

        // 🔶 自己设计（非原版）：离线落盘 / 幂等发奖 / 本地点数来源 —— 原版锻造与发奖都在服务器，详见文件头。
        /// <summary>存档 key（`_ours_` 前缀 = 原版没有这个 key；由 `SaveKeys.IsKnown` 放行，不进 51 条原版键表）。</summary>
        public const string SaveKey = "_ours_ForgeLocal";
        /// <summary>内存态的伪 root 标记（`StoreOn == false` 时不读不写任何盘）。</summary>
        const string MemoryRoot = "<memory>";
        /// <summary>每完成一次本地战役节点领奖给当前锻造阵营的锻造点。🔶 自己设计（非原版）：原版点数只由服务端奖励项发。</summary>
        public const int CampaignRewardClaimPoints = 10;

        /// <summary>每阵营「已经真发过奖」的格号（0 基）。演示初值里已领的格不追溯，所以新建时全 false。
        /// ⚠️ 这是幂等账：同一格哪怕被自检把等级拨回去再领，也不会二次往库存里加万能卡。</summary>
        static readonly Dictionary<string, bool[]> _granted = new Dictionary<string, bool[]>();

        static bool _loaded;                 // 当前 _loadedRoot 对应的内存态是否已经初始化
        static string _loadedRoot;           // 这份内存态是为哪个存档根（或 MemoryRoot）起的
        static string _memoryNoticeRoot;     // 「只在内存」这条日志对哪个 root 已经说过

        static ForgeData()
        {
            ResetMemoryToDemo();
            EnsureLoaded();
        }

        static void Init(string army, int i)
        {
            // ⚠️ 我们挑的初值。`NeededAt` 是累计门槛，所以「正好可领」= points 恰好等于 NeededAt(level)。
            switch (i)
            {
                case 0: _level[army] = MaxLevel; _points[army] = NeededAt(MaxLevel - 1); break;          // 满级
                case 1: _level[army] = 3;        _points[army] = NeededAt(3); break;                     // **正好可领**
                case 2: _level[army] = 3;        _points[army] = NeededAt(3) - 40; break;                // 差 40
                default: _level[army] = 1 + (i % 6); _points[army] = NeededAt(_level[army]) - 30 * (i % 5); break;
            }
        }

        // ============================================================ 🔶 自己设计（非原版）：离线存档 / 幂等发奖 / 本地点数
        //  原版 `ForgeHandler` / `ForgePersistence` 在服务器（见文件头）；本地没有可对照的持久层 ⇒ 规则自定、逐条标注。

        static void ResetMemoryToDemo()
        {
            _level.Clear(); _points.Clear(); _granted.Clear();
            for (int i = 0; i < Armies.Length; i++)
            {
                Init(Armies[i], i);
                _granted[Armies[i]] = new bool[MaxLevel];      // 演示初值里已领的格 = 旧占位夹具，不追溯发奖
            }
        }

        static bool IsKnownArmy(string army) { return !string.IsNullOrEmpty(army) && System.Array.IndexOf(Armies, army) >= 0; }

        static bool[] GrantedBits(string army)
        {
            bool[] bits;
            if (!_granted.TryGetValue(army, out bits) || bits == null || bits.Length != MaxLevel)
            {
                bits = new bool[MaxLevel];
                if (!string.IsNullOrEmpty(army)) _granted[army] = bits;
            }
            return bits;
        }

        /// <summary>把内存对齐到当前存档根：`StoreOn == false` ⇒ 演示初值只在内存；`StoreOn == true` ⇒ 首次用演示初值并立即落盘，
        /// 以后从 `_ours_ForgeLocal` 恢复。⚠️ 内存态是按 root 绑定的：`OverrideRoot` 换到另一个临时目录 ⇒ 视为「重开一局」重新加载。</summary>
        static void EnsureLoaded()
        {
            string root = SaveCenter.StoreOn ? SaveCenter.RootDir : MemoryRoot;
            if (_loaded && string.Equals(_loadedRoot, root, System.StringComparison.Ordinal)) return;
            _loaded = true;
            _loadedRoot = root;
            LoadedFromDisk = false;
            ResetMemoryToDemo();
            if (!SaveCenter.StoreOn)
            {
                // 红线：不静默。说清是「仅在内存」，并且一个字节都没碰盘。
                if (_memoryNoticeRoot != root)
                {
                    _memoryNoticeRoot = root;
                    UnityEngine.Debug.LogWarning("[Forge] 🔶 自己设计（非原版）：SaveCenter.StoreOn=false（批处理 / 编辑器且没设临时 OverrideRoot）"
                        + " ⇒ 锻造进度**只在内存**（演示初值 + 本次领取），不读盘、不写盘，玩家存档一个字节都不碰。");
                }
                return;
            }
            if (!SaveCenter.Exists(SaveKey))
            {
                // 第一次落盘跑：演示初值起账。真机（非批处理）当场把初值固化成存档；批处理自检**只读不落盘**，
                // 等第一次真正的写（Claim / AddPoints）才建文件（免得某个不相干的测试刚切了 OverrideRoot 就被写一份 Forge 档）。
                if (!SaveSandbox.BatchNow)
                {
                    UnityEngine.Debug.Log("[Forge] 🔶 自己设计（非原版）：第一次使用本地锻造存档 `" + SaveKey + "` ⇒ 用自设计演示初值起账并立即落盘：`"
                                        + SaveCenter.PathOf(SaveKey) + "`");
                    SaveLocal();
                }
                else
                {
                    UnityEngine.Debug.Log("[Forge] 🔶 自己设计（非原版）：存档根 `" + root + "` 还没有 `" + SaveKey + "` ⇒ 本次用自设计演示初值起账（批处理：等第一次写入时才落盘）。");
                }
                return;
            }
            ForgeLocalSave dto = SaveCenter.Get<ForgeLocalSave>(SaveKey);
            if (dto == null)
            {
                // 坏档（SaveCenter 已隔离/回退）或未来版本（已锁）：保留内存演示初值，⛔ 不写盘覆盖。
                UnityEngine.Debug.LogError("[Forge] 本地锻造存档 `" + SaveKey + "` 读不出来（坏档 / 未来版本，原因见上一条 SaveCenter 日志）"
                                         + " ⇒ 本次仅在内存使用演示初值，不覆盖盘上那份。");
                return;
            }
            if (!ApplySave(dto))
            {
                ResetMemoryToDemo();
                UnityEngine.Debug.LogError("[Forge] 本地锻造存档 `" + SaveKey + "` 内容不认识（没有可用阵营条目 / 结构不符）⇒ 本次仅在内存使用演示初值，不覆盖盘上那份。");
                return;
            }
            LoadedFromDisk = true;
            string summary = "";
            for (int i = 0; i < Armies.Length; i++) summary += (i == 0 ? "" : " · ") + Armies[i] + "=" + LevelOf(Armies[i]) + "/" + PointsOf(Armies[i]);
            UnityEngine.Debug.Log("[Forge] 已从 `" + SaveKey + "` 恢复本地锻造进度（" + summary + "）");
            UiBadgeNotificationManager.Refresh(typeof(ForgeBadge));
        }

        /// <summary>最近一次 <see cref="EnsureLoaded"/> 是不是真的从盘上恢复了进度（只读诊断）。</summary>
        public static bool LoadedFromDisk { get; private set; }

        static bool ApplySave(ForgeLocalSave dto)
        {
            if (dto == null || dto.factions == null || dto.factions.Length == 0) return false;
            var seen = new HashSet<string>();
            int applied = 0;
            for (int i = 0; i < dto.factions.Length; i++)
            {
                ForgeLocalFaction e = dto.factions[i];
                if (e == null || !IsKnownArmy(e.army)) { UnityEngine.Debug.LogWarning("[Forge] `_ours_ForgeLocal` 第 " + i + " 条阵营不合法 ⇒ 跳过该条"); continue; }
                if (!seen.Add(e.army)) { UnityEngine.Debug.LogWarning("[Forge] `_ours_ForgeLocal` 里阵营 `" + e.army + "` 重复 ⇒ 只认第一条"); continue; }
                int lv = e.level < 0 ? 0 : (e.level > MaxLevel ? MaxLevel : e.level);
                if (lv != e.level) UnityEngine.Debug.LogWarning("[Forge] `_ours_ForgeLocal` 阵营 `" + e.army + "` 的 level=" + e.level + " 越界 ⇒ 夹到 " + lv);
                int pts = e.points < 0 ? 0 : e.points;
                if (pts != e.points) UnityEngine.Debug.LogWarning("[Forge] `_ours_ForgeLocal` 阵营 `" + e.army + "` 的 points=" + e.points + " 为负 ⇒ 归 0");
                _level[e.army] = lv;
                _points[e.army] = pts;
                bool[] bits = GrantedBits(e.army);
                for (int j = 0; j < MaxLevel; j++) bits[j] = false;
                if (e.grantedLevels != null)
                {
                    for (int j = 0; j < e.grantedLevels.Length; j++)
                    {
                        int g = e.grantedLevels[j];
                        if (g < 0 || g >= MaxLevel) { UnityEngine.Debug.LogWarning("[Forge] `_ours_ForgeLocal` 阵营 `" + e.army + "` 的已发奖格号 " + g + " 越界 ⇒ 忽略"); continue; }
                        bits[g] = true;
                    }
                }
                applied++;
            }
            if (applied < Armies.Length)
                UnityEngine.Debug.LogWarning("[Forge] `_ours_ForgeLocal` 只恢复了 " + applied + "/" + Armies.Length + " 个阵营，缺的阵营保留演示初值");
            return applied > 0;
        }

        static ForgeLocalSave BuildSave()
        {
            var list = new List<ForgeLocalFaction>(Armies.Length);
            for (int i = 0; i < Armies.Length; i++)
            {
                string a = Armies[i];
                var levels = new List<int>();
                bool[] bits = GrantedBits(a);
                for (int lv = 0; lv < MaxLevel; lv++) if (bits[lv]) levels.Add(lv);
                int l, p;
                _level.TryGetValue(a, out l); _points.TryGetValue(a, out p);
                list.Add(new ForgeLocalFaction { army = a, level = l, points = p, grantedLevels = levels.ToArray() });
            }
            return new ForgeLocalSave { factions = list.ToArray() };
        }

        /// <summary>把当前内存态整份写进 `_ours_ForgeLocal`。返回 false = 真落盘失败（已出声，调用方必须回滚内存）。
        /// `StoreOn == false` ⇒ 设计上的「仅内存」：不调 `SaveCenter.Set`，直接算成功（第一次进内存态时已出声说明）。</summary>
        static bool SaveLocal()
        {
            if (!SaveCenter.StoreOn) return true;
            bool ok = SaveCenter.Set(SaveKey, BuildSave());
            if (!ok)
                UnityEngine.Debug.LogError("[Forge] 本地锻造进度**没能落盘**（`SaveCenter.Set('" + SaveKey + "')` 返回 false，原因见上一条）"
                                         + " ⇒ 本次改动已回滚（或只在内存）；关掉游戏不会保留。");
            return ok;
        }

        /// <summary>自检用：清内存 + 复位懒加载闩，模拟「重开进程后从 `_ours_ForgeLocal` 重读」。
        /// ⛔ 不删盘、不改盘；只有 `SaveCenter.StoreOn == true`（一般是 `OverrideRoot` 指到临时目录）才会真读到东西。
        /// 没有这个口时，`ResetForTest` 会把内存**钉在演示初值**（同一 root 不再自动读盘），保证既有自检看到的初值不变。</summary>
        public static bool ReloadFromDiskForTest()
        {
            _loaded = false; _loadedRoot = null; LoadedFromDisk = false;
            Selected = Armies[1];
            ResetMemoryToDemo();
            EnsureLoaded();
            return LoadedFromDisk;
        }

        /// <summary>这一格（0 基）的奖励是不是已经**真发进库存**了（只读；演示初值里已领的旧格子为 false）。</summary>
        public static bool GrantedAt(string army, int level)
        {
            EnsureLoaded();
            if (!IsKnownArmy(army) || level < 0 || level >= MaxLevel) return false;
            bool[] bits;
            return _granted.TryGetValue(army, out bits) && bits != null && bits[level];
        }

        /// <summary>只读：该阵营经锻造厂**实际发进本地万能卡库存**的某档（`WildcardRarity` 1..4）张数合计（历史账，不是当前余额；
        /// 当前余额读 `CardProgress.Wildcards(army, rarity)`，两边同一本正本）。</summary>
        public static int WildcardsGranted(string army, int wildcardRarity)
        {
            EnsureLoaded();
            if (!IsKnownArmy(army) || wildcardRarity <= 0) return 0;
            bool[] bits = GrantedBits(army);
            int n = 0;
            for (int lv = 0; lv < MaxLevel; lv++)
            {
                if (!bits[lv]) continue;
                Reward rw = RewardAt(lv);
                if (rw.WildcardRarity == wildcardRarity && rw.Qty > 0) n += rw.Qty;
            }
            return n;
        }

        /// <summary>只读：该阵营经锻造厂实际发过奖的格数（幂等账 `grantedLevels` 的条数）。</summary>
        public static int GrantedLevelCount(string army)
        {
            EnsureLoaded();
            if (!IsKnownArmy(army)) return 0;
            bool[] bits = GrantedBits(army);
            int n = 0;
            for (int lv = 0; lv < MaxLevel; lv++) if (bits[lv]) n++;
            return n;
        }

        /// <summary>当前选中的阵营（照原版：开窗时从战役/存档取，我们给个固定的起点）。</summary>
        public static string Selected { get; private set; } = Armies[1];

        public static void Select(string army)
        {
            if (string.IsNullOrEmpty(army)) return;
            foreach (var a in Armies) if (a == army) { Selected = a; return; }
        }

        /// <summary>已领格数（原版 `rewardsCollected`）。</summary>
        public static int LevelOf(string army) { EnsureLoaded(); int v; return _level.TryGetValue(army, out v) ? v : 0; }

        /// <summary>自检用：把某个阵营的「已领格数」直接置成 <paramref name="level"/>。
        /// <para>🔴 **2026-10-13（`A1088`）新增** —— 防御池那道 `forgeLevel` 闸的**右值**就是这个数
        /// （原版 `GetEnvCardList(…, currentForgeLevelObtained)` → `ForgePersistence.rewardsCollected`），
        /// 而初值里**没有 20 / 40**（见 `Init`）⇒ 不置一下，闸的边界**测不出来**，
        /// 面板那条路的接线（面板到底用没用闸过那份）也**没法判别**。</para>
        /// <para>⚠️ <see cref="ForgeData"/> 是**全局静态** ⇒ 用完**必须还原**（`SetLevelForTest(army, 原值)`
        /// 或 <see cref="ResetForTest"/>），否则会漏到后面的自检格。</para></summary>
        public static void SetLevelForTest(string army, int level)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(army)) return;
            if (level < 0) level = 0;
            if (level > MaxLevel) level = MaxLevel;
            _level[army] = level;
            // 只动内存的已领格数：⛔ 不落盘、也不动 `_granted` 幂等账（同一格就算被自检拨回去再领也不会二次发奖；ResetForTest 才整份清）。
        }

        /// <summary>累计经验（原版 `currentPoints`）。</summary>
        public static int PointsOf(string army) { EnsureLoaded(); int v; return _points.TryGetValue(army, out v) ? v : 0; }

        /// <summary>第 `level` 格（0 基）的状态 —— **逐句照原版**
        /// `ForgeRewardItemContainer__GetLevelState.c`（签名 = `dump.cs:68144`：
        /// `GetLevelState(int previousNeededPoints, int currentPoints, int currentLevelPointsToLevelUp,
        /// int numberOfCollectedRewards, int currentRewardIndex)`）：
        /// <code>
        /// if (collected >= index + 1)                              return Collected;                            // 4
        /// if (previousNeeded &lt;= points) {
        ///     if (thisLevelNeeded &lt;= points) return (collected != index) ? ToCollectButFirstRedeemThePrevious : ToCollect;  // 3 / 2
        ///     return InProgress;                                                                                    // 1
        /// }
        /// return Locked;                                                                                            // 0
        /// </code>
        /// 🔴 **2026-10-27（B88-E7 · 铁律 5）**：原来这一格只有**四态**，把「经验够到某格、但前面还有没领的」
        /// 那一档当成 `Locked` —— 原版那一档是 **`3 = ToCollectButFirstRedeemThePrevious`**（真差异）。</summary>
        public static int StateAt(string army, int level)
        {
            int collected = LevelOf(army), points = PointsOf(army);
            int prev = level <= 0 ? 0 : NeededAt(level - 1);          // `previousNeededPoints`
            if (level + 1 <= collected) return Collected;
            if (prev <= points)
            {
                if (NeededAt(level) <= points)
                    return collected != level ? ToCollectButFirstRedeemThePrevious : ToCollect;
                return InProgress;
            }
            return Locked;
        }

        /// <summary>五态（**值照原版** `ForgeRewardItemContainer.LevelState`，`dump.cs:68096-68104`）。</summary>
        public const int Locked = 0, InProgress = 1, ToCollect = 2, ToCollectButFirstRedeemThePrevious = 3, Collected = 4;

        /// <summary>现在有没有「可领」的格子（原版 `ForgeRewardSelector.hasToCollectReward`）——
        /// **`Ready for level up` 那团光效的判据就是它**（出处 `ForgeRewardSelector__CreateRewards.c:83-87`
        /// + `__FinishedSnapping.c:5`）。</summary>
        public static bool HasToCollect(string army)
        {
            int lv = LevelOf(army);
            return lv < MaxLevel && PointsOf(army) >= NeededAt(lv);
        }

        /// <summary>领第 `level` 格。**照原版语义：只把 `rewardsCollected` 加一，不扣经验**。
        /// 返回「真的领到了吗」（领不到时**出声**，不静默）。
        /// <para>🔶 自己设计（非原版）· 2026-12-27 离线闭环：这是领奖的**唯一权威口**（`ClaimAll` / `ForgeTab.ClaimCell` 都逐格走这里）：
        /// ① 先把该格奖励按自设计奖励表 `RewardAt(level)` 真发进本地万能卡正本 `CardProgress.GrantWildcards(army, rarity, Qty)`
        ///    （与 RewardService 发 `Wildcard…` 同一个口袋；`RewardWindow.ShowCollected` 只展示、不发第二次）；
        /// ② 发放成功才把 `level+1` 与幂等账 `grantedLevels[level]=true` 写进内存并落盘 `_ours_ForgeLocal`；
        /// ③ 写盘失败 ⇒ 回滚内存，并尽力 `CardProgress.TrySpendWildcard` 把刚发的万能卡退回（出声）；发放失败 ⇒ 进度不动。
        /// ④ 同一格已有发放记录（例如自检把等级拨回去再领）⇒ 跳过发放，只推进已领格数（每格至多入账一次）。</para></summary>
        public static bool Claim(string army, int level, out string why)
        {
            EnsureLoaded();
            why = null;
            if (!IsKnownArmy(army)) { why = "未知阵营"; return false; }
            if (level < 0 || level >= MaxLevel) { why = "格号越界"; return false; }
            int st = StateAt(army, level);
            if (st == Collected) { why = "这一格已经领过了"; return false; }
            if (st == Locked) { why = "前面还有没领的格"; return false; }
            if (st == InProgress) { why = "经验还不够"; return false; }

            bool alreadyGranted = GrantedAt(army, level);
            Reward rw = RewardAt(level);
            string rarity = null;
            if (!alreadyGranted && rw.WildcardRarity > 0 && rw.Qty > 0)
            {
                int idx = rw.WildcardRarity - 1;
                if (idx < 0 || idx >= CardDetailPopup.WildcardRarities.Length)
                {
                    why = "奖励档位不合法（万能卡稀有度 " + rw.WildcardRarity + "）";
                    UnityEngine.Debug.LogError("[Forge] 🔶 自己设计（非原版）：" + army + " 第 " + (level + 1) + " 格的奖励档位 "
                                             + rw.WildcardRarity + " 不在 `CardDetailPopup.WildcardRarities` 里 ⇒ 本次不领、不发。");
                    return false;
                }
                rarity = CardDetailPopup.WildcardRarities[idx];
            }

            // ① 发放：直接走本地万能卡正本（与 RewardService 的 Wildcard 支同一落点）；失败 ⇒ 整笔领取不生效。
            if (!alreadyGranted && !string.IsNullOrEmpty(rarity))
            {
                if (!CardProgress.GrantWildcards(army, rarity, rw.Qty))
                {
                    why = "奖励没能发进本地库存（已回滚，进度不变）";
                    UnityEngine.Debug.LogError("[Forge] 🔶 自己设计（非原版）：" + army + " 第 " + (level + 1) + " 格的万能卡奖励发放失败"
                                             + "（`CardProgress.GrantWildcards(" + army + ", " + rarity + ", " + rw.Qty + ")` 返回 false，原因见上一条 CardProgress 日志）"
                                             + " ⇒ 本次领取不生效、已领格数不变。");
                    return false;
                }
            }
            else if (!alreadyGranted && (rw.WildcardRarity <= 0 || rw.Qty <= 0))
            {
                // 自设计奖励表今天四档全是真野牌（WildcardRarity 1..4、Qty 1）；走到这里说明表被改坏了 ⇒ 出声但不假装发过。
                UnityEngine.Debug.LogWarning("[Forge] 🔶 自己设计（非原版）：" + army + " 第 " + (level + 1) + " 格的奖励不是可发的万能卡"
                                           + "（WildcardRarity=" + rw.WildcardRarity + "，Qty=" + rw.Qty + "）⇒ 本格只推进进度、没有库存入账。");
            }

            // ② 推进进度 + 幂等账，整份原子落盘；写失败就把内存退回并尽力把刚发的万能卡要回来。
            int oldLevel;
            if (!_level.TryGetValue(army, out oldLevel)) oldLevel = 0;
            bool[] bits = GrantedBits(army);
            bool oldBit = bits[level];
            _level[army] = level + 1;
            bits[level] = true;
            if (!SaveLocal())
            {
                _level[army] = oldLevel;
                bits[level] = oldBit;
                bool rolledBack = true;
                if (!alreadyGranted && !string.IsNullOrEmpty(rarity))
                {
                    for (int q = 0; q < rw.Qty; q++)
                        if (!CardProgress.TrySpendWildcard(army, rarity)) { rolledBack = false; break; }
                }
                why = "进度没能落盘，本次领取未生效";
                UnityEngine.Debug.LogError("[Forge] 🔶 自己设计（非原版）：" + army + " 第 " + (level + 1) + " 格进度写盘失败 ⇒ 内存已回滚；"
                    + (alreadyGranted ? "本格此前已发过奖，无库存改动。"
                        : rolledBack ? "刚发的 " + rw.Qty + " 张万能卡（" + army + "/" + rarity + "）已用 `CardProgress.TrySpendWildcard` 退回。"
                        : "⚠️ 刚发的万能卡**退回失败**（见上一条 CardProgress 日志）：库存里可能多出 " + rw.Qty + " 张（" + army + "/" + rarity + "），需要人工核对。"));
                return false;
            }

            if (!alreadyGranted && !string.IsNullOrEmpty(rarity))
            {
                UnityEngine.Debug.Log("[Forge] 🔶 自己设计（非原版）：领取 " + army + " 第 " + (level + 1) + " 格 ⇒ 奖励已真发进本地万能卡正本"
                    + "：`Wildcard" + army + rw.WildcardRarity + "`（" + army + "/" + rarity + "）×" + rw.Qty
                    + " → `CardProgress.Wildcards` 现为 " + CardProgress.Wildcards(army, rarity)
                    + "（与 RewardService 的 Wildcard 支同一个口袋 `CardProgress.GrantWildcards`；`RewardWindow.ShowCollected` 只展示）。");
            }
            else if (alreadyGranted)
            {
                UnityEngine.Debug.LogWarning("[Forge] " + army + " 第 " + (level + 1) + " 格的奖励早先已发过（幂等账 grantedLevels 命中）"
                                           + " ⇒ 本次只推进已领格数、⛔ 不重复往库存加万能卡。");
            }

            RaiseRewardsCollected(army);   // = 原版 `Signal.Raise(UpgradeForgeSignal)`（见 `RewardsCollected` 的 doc）
            UiBadgeNotificationManager.Refresh(typeof(ForgeBadge));   // 原版 CollectPoints 的可领红点；领取后可能刚好还有下一格可领 ⇒ 每次都重算
            return true;
        }

        /// <summary>升级文案。**照原版**：`"{0} {1}/{2}"` 套本地化键 `"MainMenu/Level"`（我们这里直接用英文词 `Level`，
        /// 原版那句是本地化词条）⇒ `Level 3/50`。</summary>
        public static string LevelText(string army) { return "Level " + LevelOf(army) + "/" + MaxLevel; }

        /// <summary>阵营 → **锻造点图标**（原版 `ForgePointIconDrawer.DrawForArmy` 换的那张）。
        /// 🔴 切片名里有**空格**，导入器把空格换成下划线 ⇒ 这里给的已经是**工程里的文件名**。
        /// ⚠️ 与 `DeckRuntime.FactionIcon`（**阵营徽记**，另一族图）**不是一回事** —— 那个是 `40k_DeckSelection_icon_*`。
        /// 两族图各自的映射**各留一份**，别互相抄。</summary>
        public static string ForgePointIcon(string army)
        {
            // 🔴 **2026-10-28（B88_B2）：收口到 `Core/ArmyIcons.ForgeIconName`** ——
            //   原来这里内联了一张 13 条的 `case` 表，与 `Core/ArmyIcons.cs` 的 `ForgeTable` **是同一份映射**
            //   （两张表逐条相同：`Ultramarines→…_Ultramarines` … `SpaceWolves→…_SpaceWolves`）。
            //   铁律「两处写同一条规则 = 迟早不一致」＋用户 2026-10-28 点名 ⇒ **只留 `ArmyIcons` 那一份**。
            //
            // 🔴 **同时删掉原来那条兜底** `default: return "40K_general_icon_Forge_points";`
            //   （= 不带阵营后缀的那张通用图标）：
            //   原版 `ArmyUtilities.GetForgeIconForArmy` **查不到就返回 null sprite**（判据 → `ArmyIcons.ForgeIconName`
            //   的 doc：`ArmyIconsSO.TryGetItem` 没命中 ⇒ null），**没有**「退回通用图标」这一档；
            //   那条兜底是**我们自己加的**，而且当时**没打 `🔶 自己设计`** ⇒ 按「一切照原版复刻」的口径删掉。
            //   ⇒ 认不出的阵营现在返回 **null**：调用方（`ForgeTab` 的 `Points/Army` 那一格）按「取不到图就不画」处理
            //     —— 原版那一档也是「没有图」，⛔ 不拿别的阵营的图标顶替（同 `ArmyIcons` 里那几条 doc 的口径）。
            //
            // ⚠️ `Neutral(0)` / 空串 / 未知名 ⇒ 一律 `null`（原版同形）；本方法的 13 个生产调用点传的都是
            //   `ForgeData.Armies` 里的合法阵营名 ⇒ 生产路径**逐像素不变**（13 条映射与旧表逐条相同）。
            //   ⚠️ 行号纪律（§18·b）：本块与旧块**同为 19 行** —— `AddPoints` 的账落点 `:300` 才不漂。
            return ArmyIcons.ForgeIconName(army);
        }

        /// <summary>一格的经验文案。**照原版** `"{currentPoints}/{neededPoints}"`（`ForgeRewardItemContainer__Initialize.c:200-202`）。</summary>
        public static string PointsText(string army, int level) { return PointsOf(army) + "/" + NeededAt(level); }

        /// <summary>格内进度条比例。**照原版公式**（`__Initialize.c:213-215`）：
        /// `(currentPoints − 上一格 Points) / (本格 Points − 上一格 Points)`，夹到 0..1。</summary>
        public static float Bar01(string army, int level)
        {
            float lo = level == 0 ? 0f : NeededAt(level - 1);
            float hi = NeededAt(level);
            if (hi - lo <= 0f) return 1f;
            float v = (PointsOf(army) - lo) / (hi - lo);
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        /// <summary>自检用：把状态推回演示初值（自检之间互不影响）。
        /// 🔶 自己设计（非原版）离线存档接入后：同时清幂等发奖账 `_granted`、**不读不写不删盘**；并把内存态钉在当前存档根
        /// （同一进程里接下来即使 `StoreOn == true` 也不再自动从旧档覆盖 → 既有自检仍看到演示初值，直到下一次真正写入/`ReloadFromDiskForTest`）。</summary>
        public static void ResetForTest()
        {
            ResetMemoryToDemo();
            Selected = Armies[1];
            _loaded = true;
            _loadedRoot = SaveCenter.StoreOn ? SaveCenter.RootDir : MemoryRoot;   // 钉住：不因 StoreOn 变真而立刻用盘上旧档盖掉演示初值
            LoadedFromDisk = false;
        }

        // ============================================================ 🆕 2026-10-27（B88-E7）
        /// <summary>**一次领掉全部可领的格子** —— 原版 `Forge.CollectRewards` 的等价物
        /// （`out_cpp2il_dev_ilspy/Everguild/LiveOps/Forge.cs:54-61`：
        ///  `GetRewardsToCollect() = rewards.Skip(rewardsCollected).Where(r =&gt; currentPoints &gt;= r.Points)`
        ///  ⇒ **经验够几档就一次领几档**，⛔ 不是「一次只领一格」）。
        /// <para>我们这一版每格的门槛是**累计值**（`NeededAt`，判据见文件头），而 `rewardsCollected` 就是
        /// <see cref="LevelOf"/> ⇒ 那条 `Skip(collected).Where(points &gt;= 本格 Points)` 等价于
        /// 「从 `collected` 起，只要够门槛就连续领」—— 逐格调 <see cref="Claim"/> 走同一个状态闸（不另写一套）。</para>
        /// <para>返回**真的领到几格**；一格都领不到时 <paramref name="why"/> 说明原因（⛔ 不静默）。</para></summary>
        public static int ClaimAll(string army, out string why)
        {
            why = null;
            int n = 0;
            while (true)
            {
                int lv = LevelOf(army);
                if (lv >= MaxLevel) { why = "已经满级"; break; }
                if (PointsOf(army) < NeededAt(lv)) { why = "经验还不够下一格"; break; }
                string cellWhy;
                if (!Claim(army, lv, out cellWhy)) { why = cellWhy; break; }
                n++;
            }
            if (n == 0 && why == null) why = "没有可领的格";
            return n;
        }

        /// <summary>**领奖成功的信号** —— 原版 `UpgradeForgeSignal` 的等价物：
        /// `Forge.CollectRewards` 的成功回调 `Signal.Raise(new UpgradeForgeSignal { army })`
        /// （`Everguild/LiveOps/Forge.cs:121-122`，全树唯一 Raise 点），消费者 = `UpgradeForgeLevel.OnTrigger`
        /// （`MissionChallenge.UpdateProgress(this, 1, false)` ⇒ **成就「锻造升级」进度 +1**）。
        /// <para>⚠️ **消费者还没接**：`UpgradeForgeLevel` 这个组件在本地 build 里**0 实例**
        /// （`grep -rl UpgradeForgeLevel assets_full` 只命中 `MonoScript_4027.json`），
        /// 102 条成就里也**没有锻造相关的那条**（判据 → `Resources/profile_cosmetics.json` 的 `c` 列全表）
        /// ⇒ 拿不到 `Ach_&lt;锻造升级&gt;` 的 id 与阈值 ⇒ **不编一个 id 去写进度**（铁律 2）。
        /// 接线条件：拿到那条成就的 id 后，在这里挂一个 `AddAchievementValue(id, 1)` 即可。</para></summary>
        public static event System.Action<string> RewardsCollected;
        static void RaiseRewardsCollected(string army)
        {
            var h = RewardsCollected;
            if (h != null) h(army);
        }

        /// <summary>给锻造点（原版 `ForgeHandler.CollectPoints(Points point, int amount)`，`Everguild/LiveOps/ForgeHandler.cs:324`）。
        /// 🔴 **2026-10-31（B104_P1 · 铁律 5 就地订正）**：原版这条**点上账的唯一来源是服务器奖励项** ——
        /// `ForgePoints : Points&lt;ForgeHandler&gt;` → `Points&lt;T&gt;.Collect` → `CollectPoints`；奖励由 `RewardService.Collect` 发
        /// （`RewardService.cs:681-694` 的 `typeof(Points)` 支），而 `ForgePoints` 只出现在服务端奖励表（`CSVReader.cs:202`）⇒ 本地没有该来源。
        /// **判 D（服务器侧 ⇒ 不接生产调用点）**：`AddPoints` 保持零调用入口，⛔ 别在结算里自造「打赢给几点」。
        /// <para>🆕 **2026-12-27（N-07 · 用户授权本地优先自设计）就地续记**：上面那条「原版没有客户端来源」仍成立；现在**离线版**
        /// 由我们自己补一条本地来源 —— 见 <see cref="AddPointsLocal"/>（正向、落盘、刷红点）与 <see cref="AwardCampaignRewardClaimPoints"/>。
        /// ⛔ 战斗结算仍不加点。旧入口 <see cref="AddPoints"/> 保留给自检 / 既有调用（可传负数额还原），与正向来源共用同一套夹取与落盘。</para></summary>
        public static void AddPoints(string army, int amount)
        {
            AddPointsCore(army, amount, "AddPoints");   // 旧入口保持 void；amount 可负（自检还原用）
        }

        /// <summary>🔶 自己设计（非原版）：**本地赚取锻造点**（正向）。原版只由服务端奖励项发，这条规则是我们定的：
        /// 累计加、不扣经验；结果夹在 `[0, int.MaxValue]`（`long` 防溢出）；写入 `_ours_ForgeLocal` 成功后刷 `ForgeBadge`。
        /// 返回 true = 已记入内存并落盘（或 `StoreOn == false` 时按设计只记内存）；false = 参数不合法 / 写盘失败已回滚。</summary>
        public static bool AddPointsLocal(string army, int amount) { return AddPointsLocal(army, amount, "local"); }

        /// <inheritdoc cref="AddPointsLocal(string,int)"/>
        /// <param name="source">来源标记（写日志用，例：`campaign-reward-claim`）。</param>
        public static bool AddPointsLocal(string army, int amount, string source)
        {
            if (amount <= 0)
            {
                UnityEngine.Debug.LogWarning("[Forge] `AddPointsLocal(" + army + ", " + amount + ")`：本地点数来源只加正数（负数是自检还原用的 `AddPoints` 的事）⇒ 不记。");
                return false;
            }
            return AddPointsCore(army, amount, string.IsNullOrEmpty(source) ? "local" : source);
        }

        /// <summary>🔶 自己设计（非原版）：**生产本地点数来源** —— 每完成一次本地战役节点领奖，给「锻造厂当前选中的阵营」
        /// （<see cref="Selected"/>，⛔ 不是奖励条目的阵营，也不是战役页选中阵营）记 <see cref="CampaignRewardClaimPoints"/>（+10）点。
        /// 挂点 = `Shell/CampaignTabPartial_C9.cs` 的 `GrantCampaignRewards` 末尾（一次节点领奖调一次；教程首节点自动领取同一条路）。
        /// 为什么挂这儿：它是既有的、非战斗的、本地已兑现的领奖动作；原版锻造点由服务端奖励项发，本地没有那种回包，只能自定。</summary>
        public static bool AwardCampaignRewardClaimPoints()
        {
            return AddPointsLocal(Selected, CampaignRewardClaimPoints, "campaign-reward-claim");
        }

        static bool AddPointsCore(string army, int amount, string source)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(army) || amount == 0) return false;
            if (!IsKnownArmy(army))
            {
                UnityEngine.Debug.LogWarning("[Forge] 给锻造点：`" + army + "` 不在 13 个阵营里 ⇒ 不记（不建孤儿桶）");
                return false;
            }
            int cur = PointsOf(army);
            long sum = (long)cur + (long)amount;
            if (sum < 0L) sum = 0L;
            if (sum > int.MaxValue) sum = int.MaxValue;
            int next = (int)sum;
            if (next == cur) return true;
            _points[army] = next;                                // 原版是累计加（封的是显示档）
            if (!SaveLocal())
            {
                _points[army] = cur;                             // 真落盘失败 ⇒ 内存撤回，⛔ 不假装加了
                return false;
            }
            if (amount > 0)
                UnityEngine.Debug.Log("[Forge] 🔶 自己设计（非原版）：本地锻造点 +" + amount + " → `" + army + "`（来源 " + source
                                    + "）· " + cur + " → " + next + " · " + (SaveCenter.StoreOn ? "已写 `" + SaveKey + "`" : "仅内存（StoreOn=false）"));
            // 原版 `CollectPoints` 的**第二半**（`out_cpp2il_dev_ilspy/Everguild.LiveOps/ForgeHandler.cs:324` 现读）：
            //   `if (forge.GetRewardsToCollect().Any()) UiBadgeNotificationManager.Refresh<ForgeBadge>();`
            //   ⇒ 加完之后刷一次锻造红点。我们的 `HasToCollect` = `GetRewardsToCollect().Any()`。这里每次改动都重算（负数还原也把红点刷回真值）。
            UiBadgeNotificationManager.Refresh(typeof(ForgeBadge));
            return true;
        }
        // 🆕 2026-11-02（`B118_W24` · 账 #211/#212）：**调用链已探到底，确认 D 无误** —— `ForgeHandler.CollectPoints` 的
        //   唯一上游是 `Points<ForgeHandler>.Collect`（`decomp_generic_trial/out/Points_object___Collect__112cd30.c`：先
        //   `LiveOpsManager.GetHandler<T>()` 再接口分派），而 `Points.Collect` 只被 `RewardService.Collect` 的
        //   `typeof(Points)` 支调用（`RewardService.cs:681-694`）；`ForgePoints` 全库只在**服务端奖励表**出现
        //   （`CSVReader.cs:202` 的 `== "ForgePoints"`）+ 一个 Debug 钮（`ForgeWindowTab.GiveForgePointsButtonOnClick` → 云脚本
        //   `CloudHandle.GiveForgePointsTest = 881`）⇒ **客户端没有「打赢给锻造点」这条路**，⛔ 别在结算里自造。
        //   🆕 2026-12-27：离线版的自设计本地来源见上面 `AddPointsLocal` / `AwardCampaignRewardClaimPoints`（仍不碰战斗结算）。
    }

    /// <summary>🔶 自己设计（非原版）：`_ours_ForgeLocal` 里**一个阵营**的离线锻造进度。文件级、非 `MonoBehaviour`（同 `SaveVersionProbe` 的理由）。</summary>
    [System.Serializable]
    public class ForgeLocalFaction
    {
        /// <summary>阵营名（`ForgeData.Armies` 之一）。</summary>
        public string army;
        /// <summary>已领格数（原版语义 `rewardsCollected`，0..`ForgeData.MaxLevel`）。</summary>
        public int level;
        /// <summary>累计锻造点（原版语义 `currentPoints`；只增不减，领取不扣）。</summary>
        public int points;
        /// <summary>已真发过万能卡奖励的格号（0 基、升序；幂等账 —— 每格至多入账一次）。</summary>
        public int[] grantedLevels;
    }

    /// <summary>🔶 自己设计（非原版）：SaveCenter `_ours_ForgeLocal` 的 payload（外面由 SaveCenter 套 `_v` 信封）。
    /// 原版锻造进度在服务端 `ForgeHandler` / `ForgePersistence`，本地没有对应存档；形状由我们定成「每阵营一条」的数组。</summary>
    [System.Serializable]
    public class ForgeLocalSave
    {
        public ForgeLocalFaction[] factions;
    }
}
