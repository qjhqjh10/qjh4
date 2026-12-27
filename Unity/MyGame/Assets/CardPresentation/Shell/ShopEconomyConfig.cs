// ShopEconomyConfig.cs — 会话451续，🆕 会话452 按用户最高优先裁定改口径：**复刻内嵌离线开包模拟器配置（🔶 自己设计，非官方价，不是经济系统）**。
//
// 用户 2026-12-27：「商店开包价格改为0吧，他就是个开包模拟器，用来体验开包的。」
//   ⇒ `Resources/shop_economy.json`（ResourcePath = "shop_economy"）随游戏安装、可手改；正本 **13 包全部 price 0 / defaultBoosterPrice 0**。
//   ⇒ **price == 0 是合法免费价**：价签 `0`＋金币条小图、亮色可点；本地账本 0 金币交易（`needsDebit=false`）不碰钱包，入库存→自动开真五槽→库存回0→可无限重复开包；金币永远不变（新档仍 2000）。
//   ⇒ ⛔ 负数 / 显式行缺失 / JSON坏 / 取不到 / 币种非 gold ⇒ 该件（或全部）**无价** `ShopPrice.Unavailable` → `--` 灰硬禁、不进报价簿、账本拒绝；绝不当免费。
//   ⇒ `defaultBoosterPrice` 仅随配置留档/诊断（正本 0）；**不用于给缺失行兜底**（缺失行必须灰禁）。正本不是经济系统：无官方价、无 IAP、无真钱；购买/发卡/开包全部本地离线模拟，不联网。
//   ⇒ 既有账本对**注入的正整数价**能力保留（合成价/测试内存改价）；生产默认走 0 免费模拟器。
//
// 测试接缝：`ReloadForTest(jsonText)` 可在内存替换配置（不写盘/不改 Resources 正本）验「改价/注入正价/坏配置即生效」；`ResetForTest()` 丢回重新读 Resources。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>配置里一条阵营包价（原始 `containerId` = offline_mod 原始容器名，不含命名空间前缀；`price` 单位 = `currency` 枚）。</summary>
    [Serializable]
    public class ShopBoosterPriceEntry
    {
        public string containerId;
        public int price;
    }

    /// <summary>`Resources/shop_economy.json` DTO（`_comment`/`_design`/`_provenance` 为说明字段，JsonUtility 忽略）。</summary>
    [Serializable]
    public class ShopEconomyData
    {
        public int version;
        public string currency;
        public int defaultBoosterPrice;
        public ShopBoosterPriceEntry[] boosterPrices;
    }

    /// <summary>🔶 自己设计（非原版）· 内嵌经济配置读取/校验（离线唯一可改价源）。</summary>
    public static class ShopEconomyConfig
    {
        public const string ResourcePath = "shop_economy";
        public const string EvidenceTag = "🔶 自己设计（非原版）· 复刻内嵌离线开包模拟器配置（非官方价；0=免费体验开包，不是经济系统）";
        /// <summary>本配置唯一支持的币种（最小实现：金币；其他币种要扩须同时核钱包键/顶栏/断言）。</summary>
        public const string SupportedCurrency = "gold";

        static ShopEconomyData _data;
        static bool _loaded;
        static string _loadError;
        static int _epoch;

        /// <summary>当前配置代次（每次重新自 Resources 装载/测试替换 +1；报价簿据此判断缓存是否失效）。</summary>
        public static int Epoch { get { return _epoch; } }
        public static bool Loaded { get { EnsureLoaded(); return _data != null && _loadError == null; } }
        /// <summary>加载/校验失败原因（null = 成功或尚未加载）。</summary>
        public static string LoadError { get { EnsureLoaded(); return _loadError; } }
        public static ShopEconomyData Data { get { EnsureLoaded(); return _data; } }
        /// <summary>配置里有效价目条数（用于诊断/断言；未加载=0）。</summary>
        public static int EntryCount { get { EnsureLoaded(); return _data != null && _data.boosterPrices != null ? _data.boosterPrices.Length : 0; } }

        static void SetError(string why)
        {
            _loadError = why;
            Debug.LogWarning("[ShopEconomy] " + EvidenceTag + " 配置不可用：" + why + " ⇒ 生产增强包全部按无价 `--` 灰硬禁（⛔ 0 价须为显式合法配置；缺失/坏配置不当免费、不猜价）");
        }

        /// <summary>懒加载一次（幂等；失败只出声 + 记 LoadError；不抛进 UI）。</summary>
        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            _data = null; _loadError = null; _epoch++;
            var ta = Resources.Load<TextAsset>(ResourcePath);
            if (ta == null) { SetError("Resources/" + ResourcePath + ".json 取不到（TextAsset=null）"); return; }
            ParseInto(ta.text, "Resources/" + ResourcePath + ".json");
        }

        static void ParseInto(string json, string origin)
        {
            if (string.IsNullOrWhiteSpace(json)) { SetError(origin + " 为空"); return; }
            ShopEconomyData d = null;
            try { d = JsonUtility.FromJson<ShopEconomyData>(json); }
            catch (Exception e) { SetError(origin + " JSON 解析失败：" + e.Message); return; }
            if (d == null) { SetError(origin + " 解析得到 null"); return; }
            if (!string.Equals((d.currency ?? "").Trim(), SupportedCurrency, StringComparison.OrdinalIgnoreCase))
            { SetError(origin + " currency=`" + (d.currency ?? "<null>") + "` 不是受支持的 `" + SupportedCurrency + "`（开包模拟器只支持金币 0 价/注入正价测试）"); return; }
            if (d.defaultBoosterPrice < 0) { SetError(origin + " defaultBoosterPrice=" + d.defaultBoosterPrice + " 为负数（0=合法免费；负数非法）"); return; }
            _data = d; _loadError = null;
        }

        static string Normalize(string containerId)
        {
            if (string.IsNullOrEmpty(containerId)) return containerId;
            return BoosterTables.IsOfflineModId(containerId) ? BoosterTables.OfflineModOriginalId(containerId) : containerId;
        }

        /// <summary>查一个增强包（`offline_mod::Booster Pack X` 或原始 `Booster Pack X`）的金币价。
        /// 仅当配置加载成功、币种 gold、**有该容器显式行且 price ≥ 0** 时返回 true；`price.Amount == 0` 是合法免费体验价（显示 `0`＋金币条、可点、不扣款）；
        /// 正整数仅用于测试内存注入正价。`price.Source = OfflineSelfDesignedEconomy`，`evidence` 注明内嵌模拟器配置与非官方。
        /// 缺失行 / 负数 / 配置坏时 `why` 非空（调用方据此 `Unavailable` → `--` 灰硬禁；⛔ 不当免费，也**不用 defaultBoosterPrice 给缺失行兜底**）。</summary>
        public static bool TryGetBoosterPrice(string containerId, out ShopPrice price, out string evidence, out string why)
        {
            price = default(ShopPrice); evidence = null; why = null;
            EnsureLoaded();
            if (_data == null || _loadError != null) { why = _loadError ?? "配置未加载"; return false; }
            string id = Normalize(containerId);
            if (string.IsNullOrWhiteSpace(id)) { why = "containerId 为空"; return false; }
            int amount = 0; int rowIndex = -1;
            if (_data.boosterPrices != null)
            {
                for (int i = 0; i < _data.boosterPrices.Length; i++)
                {
                    var e = _data.boosterPrices[i];
                    if (e == null || !string.Equals(Normalize(e.containerId), id, StringComparison.Ordinal)) continue;
                    amount = e.price; rowIndex = i; break;
                }
            }
            if (rowIndex < 0) { why = "boosterPrices 缺少 `" + id + "` 的显式价目 ⇒ 该件无价（缺失按 `--` 灰禁，⛔ 不拿 defaultBoosterPrice 兜底、不当免费）"; return false; }
            if (amount < 0) { why = "boosterPrices[" + rowIndex + "]（" + id + "）price=" + amount + " 为负数（0=合法免费；负数非法）⇒ 该件无价 `--` 硬禁"; return false; }
            price = ShopPrice.Of(GameCurrency.gold, amount, ShopPriceSource.OfflineSelfDesignedEconomy);
            string how = "boosterPrices[" + rowIndex + "].price=" + amount + (amount == 0 ? "（0=用户裁定的免费开包模拟器价）" : "");
            evidence = EvidenceTag + "：" + ResourcePath + ".json · " + how + " · gold · " + id + "（内嵌可手改的非官方离线配置，不是官方报价）";
            return true;
        }

        /// <summary>自检用：用一段 JSON 在内存替换配置（不写盘，不改 Resources 正本；发 Epoch++ 让报价簿重建缓存）。⛔ 生产不调。</summary>
        public static bool ReloadForTest(string jsonText)
        {
            _data = null; _loadError = null; _loaded = true; _epoch++;
            ParseInto(jsonText ?? "", "<ReloadForTest>");
            return _data != null && _loadError == null;
        }

        /// <summary>自检收尾：丢掉缓存，下一次读取重新从 Resources/shop_economy.json 装载（Epoch++）。</summary>
        public static void ResetForTest()
        {
            _data = null; _loadError = null; _loaded = false; _epoch++;
        }
    }
}
