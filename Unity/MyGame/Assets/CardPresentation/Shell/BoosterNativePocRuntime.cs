// BoosterNativePocRuntime.cs — 会话462 · 原版开包宿主最小原生 PoC 的开关与挂载口（默认关；只读诊断日志）
//
// 这不是“整套原版重写完成”。它只做一件事：开关 `WF_BOOSTER_NATIVE_POC=1` 且当前是 D4 Player 时，
// 让 `BoosterPackOpenWindow.Build()` 把呈现层交给 `BoosterNativePocHost`：
//   · 原版 uGUI 扁平骨架（D4 既有 `WarpforgeBooster/Prefabs/Booster Pack Open Window.prefab` 的 Resources 副本）
//   · 真正的 ScreenSpaceCamera Canvas + CanvasScaler(1920×1080 Expand) + 嵌套 Cards Canvas
//   · 原版 3D 卡包实物原件 + legacy `Booster Open *` Animation（wf_boosters_extra.bundle）
//   · 原版 root `Booster Window Open` / 五格 `Card Idle` legacy Animation（真节点，不再用代理骨架采样）
//   · 原版 Nebula 材质/贴图经 uGUI Image(material)+CanvasRenderer（顶点灰度是 D4 近似件，见 Gradient 文件）
//   · 五格原版 Cardback Image + D4 已导入的原版卡背真图（Sprite 运行时生成）
// 未做：五张正面原版卡面行为（29 类里的 BasicCardUI/Card2DController/…）、翻牌、真实相机抖、点击/悬停/关闭音。
// 任一步失败：打 `[BoosterNativePoC][FAIL]` 并返回 false；调用方继续跑旧的自建开包窗（逐字不动）。
using System;

namespace CardPresentation
{
    public static class BoosterNativePocRuntime
    {
        public const string EnvName = "WF_BOOSTER_NATIVE_POC";
        public const string LogTag = "[BoosterNativePoC]";

        /// <summary>运行期开关：环境变量为 1/true/on/yes 才开；未设置/0/别的一律 false。</summary>
        public static bool Enabled
        {
            get
            {
                try
                {
                    string v = Environment.GetEnvironmentVariable(EnvName);
                    if (string.IsNullOrEmpty(v)) return false;
                    v = v.Trim().ToLowerInvariant();
                    return v == "1" || v == "true" || v == "on" || v == "yes";
                }
                catch { return false; }
            }
        }

        /// <summary>会话462 诊断对照（env `WF_BOOSTER_NATIVE_POC_MODE`）：默认/空 = `camera`（原版式 ScreenSpaceCamera）；`overlay` = Canvas 改 ScreenSpaceOverlay 的对照（只证 uGUI/材质能否上屏；3D 包体被底幕盖住不可当原版路径）。</summary>
        public static string Mode
        {
            get
            {
                try
                {
                    string v = Environment.GetEnvironmentVariable("WF_BOOSTER_NATIVE_POC_MODE");
                    v = string.IsNullOrEmpty(v) ? "camera" : v.Trim().ToLowerInvariant();
                    return v == "overlay" ? "overlay" : "camera";
                }
                catch { return "camera"; }
            }
        }

        /// <summary>env `WF_BOOSTER_NATIVE_POC_RT=1/true/on/yes` 时宿主在包显形段与落定后各做一次相机→临时RT读回采样（黑屏排障用，默认关）。</summary>
        public static bool RtProbeEnabled
        {
            get
            {
                try
                {
                    string v = Environment.GetEnvironmentVariable("WF_BOOSTER_NATIVE_POC_RT");
                    if (string.IsNullOrEmpty(v)) return false;
                    v = v.Trim().ToLowerInvariant();
                    return v == "1" || v == "true" || v == "on" || v == "yes";
                }
                catch { return false; }
            }
        }

        /// <summary>会话462 BN3 后 SDF 修复/降级开关（env `WF_BOOSTER_NATIVE_POC_SDF`）：默认/空/`material`/`1`/`on` = 用 D4 已打包的原版编译 shader
        /// `Everguild/FX/Card Highlight And Shadow`（CardView.CardbackSdfMaterialBase）+ 真 SDF 掩码材质替换掉原生骨架里错误的 URP/ParticlesUnlit `Card Backs SDF`；
        /// `0/false/off/hide/skip` = 不画 Cardback Shadow SDF（明示降级，只留原版卡背 Image，避免白块）。取不到原版 shader/掩码时无论何值都自动隐藏并出声。</summary>
        public static bool SdfMaterialEnabled
        {
            get
            {
                try
                {
                    string v = Environment.GetEnvironmentVariable("WF_BOOSTER_NATIVE_POC_SDF");
                    if (string.IsNullOrEmpty(v)) return true;
                    v = v.Trim().ToLowerInvariant();
                    return !(v == "0" || v == "false" || v == "off" || v == "hide" || v == "skip" || v == "none");
                }
                catch { return true; }
            }
        }

        /// <summary>会话462 BN3 后底幕梯度近似档（env `WF_BOOSTER_NATIVE_POC_GRAD`）：默认 `uniform` = 四角统一乘同一个标定灰度（见 <see cref="DefaultGradientGray"/>）；
        /// `corners` = 更早一版（左下0.7647/其余0.1569，BN3实拍左区仍偏亮偏粉）。只是 D4 对缺失 Gradient2 的明示近似，不改原版 Nebula 材质参数。</summary>
        public static bool GradientCornersMode
        {
            get
            {
                try { string v = Environment.GetEnvironmentVariable("WF_BOOSTER_NATIVE_POC_GRAD"); return !string.IsNullOrEmpty(v) && v.Trim().ToLowerInvariant() == "corners"; }
                catch { return false; }
            }
        }

        /// <summary>uniform 近似档的默认灰度 = **0.32**（2026-12-28 BN5 同构建实拍标定：`WF_BOOSTER_NATIVE_POC_GRAY=0.32` 时 D4 idle 左区(20,250)-(280,800) mean=(45.0,5.5,52.2)，原版直拍(45.5,5.3,55.2)，R/G几乎精确、B略低3）。
        /// 沿革：s461 实测原版 Gradient2 把 CanvasRenderer 网格7顶点灰度烘成6×0.1569+1×0.7647（顶点均值≈0.2437）；BN4 用该均值作 uniform 实拍左区仅(34.9,4.5,37.3)偏暗，故默认改为实拍标定的0.32。
        /// ⚠️ 这是 **D4 自设的近似件常数（4顶点均匀乘色）**，**不是原版 Gradient2 的顶点灰度、不是原版值**；真 Gradient2（7顶点分停点梯度）仍是后续待办。env `WF_BOOSTER_NATIVE_POC_GRAY` 可在 0.05..1 内覆盖。绝不写回原版材质 `_Intensity_Multiplier` 等参数。</summary>
        public static float GradientGray
        {
            get
            {
                try
                {
                    string v = Environment.GetEnvironmentVariable("WF_BOOSTER_NATIVE_POC_GRAY");
                    float f; if (!string.IsNullOrEmpty(v) && float.TryParse(v.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f) && f >= 0.05f && f <= 1f) return f;
                }
                catch { }
                return DefaultGradientGray;
            }
        }

        /// <summary>uniform 近似档默认标定灰度（D4自设近似常数，非原版 Gradient2 值；出处/标定见 <see cref="GradientGray"/>）。</summary>
        public const float DefaultGradientGray = 0.32f;

        /// <summary>由现役 `BoosterPackOpenWindow.Build()` 在选好真实五张卡之后调用。
        /// 成功返回 true（现役窗保留业务 facade，只把呈现交给宿主）；失败返回 false，旧 Build 继续。</summary>
        public static bool TryInstall(BoosterPackOpenWindow window)
        {
            if (window == null) return false;
            if (!UnityEngine.Application.isPlaying)
            {
                // Editor 批处理/自检没有真 Player 帧循环与运行时资源导入；实验路径只在 Player 生效，旧窗测试保持原样。
                UnityEngine.Debug.LogWarning(LogTag + " 非 Play 模式 ⇒ 忽略实验开关，继续旧实现");
                return false;
            }
            var go = new UnityEngine.GameObject("BoosterNativePocHost");
            go.transform.SetParent(window.transform, false);
            // 保持 active 再 Boot：原生粒子/动画的 OnEnable/Awake 才会按 Player 正常触发；Host.Update 在本函数返回后的下一帧才跑（_ready 闸）。
            var host = go.AddComponent<BoosterNativePocHost>();
            bool ok = false;
            try { ok = host.Boot(window); }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError(LogTag + "[FAIL] Boot 抛异常 " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
                ok = false;
            }
            if (!ok)
            {
                try { UnityEngine.Object.Destroy(go); } catch { }
                return false;
            }
            UnityEngine.Debug.Log(LogTag + " installed window='" + window.name + "' cards=" + (window.Cards != null ? window.Cards.Length : 0) + " army=" + (window.Army ?? "<null>"));
            return true;
        }
    }
}
