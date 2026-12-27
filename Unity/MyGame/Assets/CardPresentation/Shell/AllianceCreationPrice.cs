// AllianceCreationPrice.cs — 建盟费用（原版 `AlliancesConfig.createAlliancePrice`）的**离线价格模型**（会话451 · 社交域收口）
//
// ============================ 原版机制（静态真值，逐处可读） ============================
//   · 配置形状：`AlliancesConfig`（ilspy `AlliancesConfig.cs:5-28`）= `maxMemberCount`(默认 20) / `createAlliancePrice`(`Price`) / `trophies`。
//     `Price`（`Price.cs:5-9`）= `currency`（`LoadableReference<Currency>` ⇒ JSON 是 Currency 的 `code`）+ `amount`(int)。
//   · 显示：`CreateAllianceMenu.Initialize`（ilspy `CreateAllianceMenu.cs:152-153`）→ `createButton.Setup(config.createAlliancePrice)`
//     → `PriceDisplayButton.Setup(Price)`（`PriceDisplayButton.cs:152-164`）：`Interactable = currencyValue.HasEnoughCurrency()`，
//     然后 `priceDisplay.Setup(currencyValue)`。
//     → Ghidra `d:/2/tools/decomp_full/PriceDisplay__Setup.c` + `PriceDisplay__SetupFree.c`：`CurrencyValue.Currency == 0x28 (GameCurrency.free)`
//       或货币解析不到 ⇒ **显示官方词条 `MainMenu/Free`（Free / 免费）且隐藏货币图标**；其余货币才显示「图标 + 数额」。
//     ⇒ prefab 里静态那个 `1000` + 水晶图标只是**未初始化前的样例**，运行期 `Initialize` 会按运行时配置整格重写。我们照运行期。
//   · 扣费：`AlliancesManager.CreateGroup` 成功回调（decomp `AlliancesManager.__c__DisplayClass41_0___CreateGroup_b__0.c`）：
//     `InventoryManager.Add(price.currency.Reference, -price.amount)`；`price = config.createAlliancePrice` 在发请求前捕获。
//     建盟前客户端不比较余额（只靠上面的按钮 Interactable 置灰）—— 离线本地权威要保证「不扣成负数/不白建盟」，所以
//     在本地提交前用同一 `Price` 复核一次余额（🔶 离线补的原子性闸，见 `TryCharge`）。
//
// ============================ 离线取值从哪来（🔶 自己设计，非官方服务端原值） ============================
//   官方运行值（真实建盟价/币种）在已关的 LiveOps 后台，原版资产/`d:/2` 反编译里查不到。
//   会话450 取证 + `E:/warpforge/05_工具/server/tools/add_all_configs.py:743-812`、`responses/fragments/playfab_profile.json`
//   的 `UserReadOnlyData.AlliancesConfig` 是**离线假服务器自设计**：`{"maxMemberCount":20,"createAlliancePrice":{"currency":"C1","amount":0},...}`，
//   其中 `C1` 是该离线配置里 `type=40 (GameCurrency.free)` 的免费货币（空图标，`:1770-1792`）。
//   ⇒ 本模型默认值**照这份离线设计**：`{ currency: "C1", type: 40 free, amount: 0 }`。它带来两个与假服务器驱动原版一致的后果：
//      ① 建盟钮运行期显示 `MainMenu/Free`（Free / 免费），不显示水晶图标、也不显示 prefab 样例 `1000`；
//      ② 建盟成功扣 `-0`（免费）⇒ 真实钱包余额不变（原版 `InventoryManager.Add(C1, -0)` 的本地等价 = 不对任何钱包落账）。
//   ⚠️ 这是离线占位经济，**不是官方原价**；官方真实建盟价仍标「查不到」。但「显示读 Price / 成功后按 Price 扣」的机制是照原版的，
//      用 `SetPriceForTest(非零)` 注入一个测试价即可验证真扣款/余额不足拒绝（测试完 `ResetForTest` 回默认占位）。
// ============================
using System;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 离线价格模型（默认值 = 离线假服务器的占位 `C1×0`，非官方原价；机制照原版 `PriceDisplay` / `AlliancesManager.CreateGroup`）。</summary>
    public static class AllianceCreationPrice
    {
        /// <summary>离线假服务器 `AlliancesConfig.createAlliancePrice.currency` 的占位值（其 `CurrencyConfig` 里那条 free 货币的 `code`）。</summary>
        public const string OfflineCurrencyCode = "C1";
        /// <summary>离线假服务器 `CurrencyConfig` 里 `C1` 的 `type` = `GameCurrency.free`(40)。</summary>
        public const int OfflineCurrencyType = 40;
        /// <summary>离线假服务器 `AlliancesConfig.createAlliancePrice.amount` = 0（免费）。</summary>
        public const int OfflineAmount = 0;
        /// <summary>取值出处（日志 / 交付说明引用）。</summary>
        public const string OfflineConfigSource = "🔶 离线自设计（非原版官方值）：E:/warpforge/05_工具/server 假服务器 AlliancesConfig 占位 {currency:C1(free,type=40), amount:0}";

        static bool _testOverride;
        static string _code = OfflineCurrencyCode;
        static int _type = OfflineCurrencyType;
        static int _amount = OfflineAmount;

        /// <summary>当前价格币种 code（`Price.currency` 的 `LoadableReference` 目标 id）。</summary>
        public static string CurrencyCode { get { return _testOverride ? _code : OfflineCurrencyCode; } }
        /// <summary>当前价格币种枚举值（`GameCurrency` 数值；`40` = free）。</summary>
        public static int CurrencyType { get { return _testOverride ? _type : OfflineCurrencyType; } }
        /// <summary>当前价格数额（`Price.amount`）。</summary>
        public static int Amount { get { return _testOverride ? _amount : OfflineAmount; } }
        /// <summary>现在用的是不是默认的离线占位配置（false = 自检注入了测试价）。</summary>
        public static bool IsOfflinePlaceholderInUse { get { return !_testOverride; } }

        /// <summary>最近一次 `TryCharge` 实际记到账上的数额（0 = 免费/未扣；>0 = 自检注入测试价时真扣了这么多）。</summary>
        public static int LastChargedAmount { get; private set; }
        /// <summary>`TryCharge` 累计被调用的次数（证明「成功建盟才走到扣费」；校验失败的建盟不该 +1）。</summary>
        public static int ChargeCount { get; private set; }

        /// <summary>= `GameCurrency.free`(40)：原版 `PriceDisplay.Setup` 见这一档走 `SetupFree`（显示 `MainMenu/Free`、隐藏图标）。</summary>
        public static bool IsFreeCurrency { get { return CurrencyType == (int)GameCurrency.free; } }

        /// <summary>建盟钮 `Price Display/text` 的运行期文案：免费货币 ⇒ `Loc.T("MainMenu/Free")`；否则 = 数额的十进制串（原版 `CurrencyValue.ToString`：非真钱档 `Int32.ToString()`）。</summary>
        public static string ButtonText
        {
            get
            {
                if (IsFreeCurrency) return Loc.T("MainMenu/Free");
                return Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        /// <summary>货币图标此刻该不该显示（原版 `PriceDisplay.Setup(string text, Sprite iconSprite=null)`：`icon.gameObject.SetActive(iconSprite != null)`）。</summary>
        public static bool ShowsCurrencyIcon { get { return !IsFreeCurrency; } }

        /// <summary>原版 `PriceDisplayButton.Setup(Price)` 第一句：`Interactable = currencyValue.HasEnoughCurrency()`。
        /// 免费/0 价恒 true；其余货币走 `CurrencyExtensions.GetOwnedCount(type)`（与顶栏/商店同一钱本文钱包）。</summary>
        public static bool HasEnoughCurrency()
        {
            if (Amount <= 0) return true;
            return CurrencyExtensions.GetOwnedCount((GameCurrency)CurrencyType) >= Amount;
        }

        /// <summary>与 `HasEnoughCurrency` 同源的拥有数（自检读口；免费/未知币种按 0，不假装有钱包）。</summary>
        public static int OwnedCountForFee()
        {
            if (Amount <= 0) return 0;
            return CurrencyExtensions.GetOwnedCount((GameCurrency)CurrencyType);
        }

        /// <summary>= 原版 `AlliancesManager.CreateGroup` 成功回调的 `InventoryManager.Add(price.currency.Reference, -price.amount)`。
        /// <para>🔶 离线边界（非原版）：① 数额 0/免费 ⇒ **不碰任何钱包**，只记 `LastChargedAmount=0`（等价于原版对 C1 free 扣 0 的净效果）；
        /// ② 非零价（只会在自检注入测试价时出现）⇒ 先按同一 `Price` 复核余额（原版这一步在按钮 `Interactable` 上，本地提交前再原子复核一次），
        /// 再经 `CurrencyExtensions.AddCurrency(currency, -amount)` 扣同一本 `Wallet` 账（与顶栏/商店同一口）。</para>
        /// 返回 false 时带 `error`（给 UI/调用方出提示），且**没有扣任何钱**。</summary>
        public static bool TryCharge(out string error)
        {
            error = null;
            int amt = Amount;
            if (amt <= 0 || IsFreeCurrency)
            {
                // 免费货币（C1 free）或 0 价：原版 `InventoryManager.Add(freeCurrency, -0)` 的净效果 = 不变。
                // ⚠️ 不拿「0 元」去对该货币调 GetOwnedCount/AddCurrency：本地货币名册里没有 free 这一档（只播了 C2/C3/C5），
                //    硬调只会刷 `cur-nosrc` 噪声，且没有任何账可动。
                LastChargedAmount = 0;
                ChargeCount++;
                return true;
            }
            var type = (GameCurrency)CurrencyType;
            ICurrency currency = CurrencyExtensions.ToCurrency(type);
            if (currency == null)
            {
                error = "建盟费用币种不可用（" + (CurrencyCode ?? "?") + " / type=" + CurrencyType + "）：本地货币名册里没有这一种。";
                return false;
            }
            int owned = CurrencyExtensions.GetOwnedCount(type);
            if (owned < amt)
            {
                error = "货币不足，无法支付建盟费用（需要 " + amt + "，现有 " + owned + "）。";
                return false;
            }
            CurrencyExtensions.AddCurrency(currency, -amt);
            LastChargedAmount = amt;
            ChargeCount++;
            return true;
        }

        /// <summary>自检专用：注入一个非默认测试价（🔶 不是官方值，只为验证显示/扣费/余额不足三条机制）。用完必须 `ResetForTest()`。</summary>
        public static void SetPriceForTest(string currencyCode, int currencyType, int amount)
        {
            _testOverride = true;
            _code = currencyCode ?? "";
            _type = currencyType;
            _amount = amount < 0 ? 0 : amount;
        }

        /// <summary>恢复离线默认占位 `{C1(40 free), 0}` 并清掉扣费读口。</summary>
        public static void ResetForTest()
        {
            _testOverride = false;
            _code = OfflineCurrencyCode;
            _type = OfflineCurrencyType;
            _amount = OfflineAmount;
            LastChargedAmount = 0;
            ChargeCount = 0;
        }
    }
}
