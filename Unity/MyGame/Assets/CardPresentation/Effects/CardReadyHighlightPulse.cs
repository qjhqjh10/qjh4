// CardReadyHighlightPulse.cs — 卡面「可升级」高亮（收藏窗卡格）的本地近似流光驱动。会话452 续。
//
// 原版真值：`CollectionCard.CheckUpgradeHighlight` → `BasicCardUI.ToggleUpgradeHighlight(CanUpgrade)` → 子物体
//   `Card Ready for level up`（整卡大小覆盖层，`Image` + 材质 `UI Card Ready For Level Up`；shader 名
//   `Everguild/UI/Card Ready for level up`，用 R/G/B/A 四层不同速度/缩放 + vertical fade 做彩色流光）。
//   `d:/2` 的 AssetRipper 导出把该 shader 导成了 `DummyShaderTextExporter` 桩（只有 `_MainTex * _Color`），
//   拿不到真实逐层公式；D4 工程里同名材质是 URP/Unlit 占位。⇒ 无法在本轮完整还原原版 shader。
//
// 🔶 自己设计（非原版）：用**原版卡面素材** `Card_Ready_For_Level_Up.png` 的 alpha 轮廓做成纯白着色蒙版
//   （`Card_Ready_For_Level_Up_GlowMask.png`，RGB 全 255、alpha 照抄原图，由 `Resources/Art/ui_menu/` 内嵌），
//   叠在原版 `cardUpgradeHighlight` 的同一归一化几何上；颜色取**原版材质** `UI Card Ready For Level Up.mat`
//   里的 `_ColorG / _ColorB / _ColorA` 三个通道色做循环渐变，alpha 呼吸。只给 `CardProgress.CanUpgrade` 为真的卡叠。
//   ⚠️ 这是本地近似，不是原版 shader 的逐像素复刻；参数全部收在本类，待日后拿到原版 shader 指令/动态帧可替换。
using UnityEngine;
using CardPresentation;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）：可升级卡面着色轮廓的呼吸流光。只改 `ImageQuad` 的 tint（20 Hz 节流），不动卡框/卡面。</summary>
    public sealed class CardReadyHighlightPulse : MonoBehaviour
    {
        // 原版材质 `UI Card Ready For Level Up.mat` 的通道色（sRGB 近似；原版是 HDR 线性值，这里收到 [0,1]）。
        static readonly Color MatColorA = new Color(0.03239003f, 0.39375192f, 0.7490196f, 1f);     // 蓝
        static readonly Color MatColorB = new Color(0.7619512f, 0.09803921f, 1f, 1f);               // 紫
        static readonly Color MatColorG = new Color(0.93691725f, 0.36405307f, 0.9528302f, 1f);    // 粉紫

        public const float CycleSeconds = 2.4f;      // 🔶 一轮 RGB 色循环
        public const float PulseSeconds = 1.2f;      // 🔶 alpha 呼吸周期
        public const float AlphaMin = 0.34f, AlphaMax = 0.78f;   // 🔶 原始 sprite 很细（474 像素），alpha 给足才看得见，又不过分盖住卡图
        public const float UpdateInterval = 0.05f;   // 20 Hz：`SetTint` 会重建 quad 网格，节流降低每帧开销

        ImageQuad _quad;
        float _t, _acc, _phase; int _phaseIndex;
        int _applied;

        /// <summary>已施加 tint 的次数（自检：证明动画真的在驱动这个 quad）。</summary>
        public int AppliedCount { get { return _applied; } }
        /// <summary>最近一次施加的颜色。</summary>
        public Color CurrentTint { get; private set; }
        /// <summary>驱动的 quad 是否还在。</summary>
        public bool Alive { get { return _quad != null; } }

        public void Init(ImageQuad quad, int cardIndex)
        {
            _quad = quad;
            _t = 0f; _acc = 0f; _applied = 0;
            // 逐格错相（原版每格独立材质实例/独立时间轴；这里 6 格一轮错开，相邻卡不同步闪）。
            _phase = PhaseOf(cardIndex); _phaseIndex = cardIndex;
            ApplyNow();
        }

        void Update()
        {
            if (_quad == null) return;
            float dt = Time.unscaledDeltaTime;
            _t += dt; _acc += dt;
            if (_acc >= UpdateInterval) { _acc = 0f; ApplyNow(); }
        }

        /// <summary>自检口：直接推进到 t 秒并立刻施加（批处理没有帧循环）。</summary>
        public Color EvaluateAt(float t)
        {
            _t = t;
            ApplyNow();
            return CurrentTint;
        }

        static float PhaseOf(int cardIndex)
        {
            return Mathf.Abs(cardIndex % 6) / 6f + (Mathf.Abs(cardIndex) % 2) * 0.07f;
        }

        /// <summary>纯函数（自检用）：第 cardIndex 张卡在 t 秒时的 tint。三通道色循环 + alpha 呼吸；RGB ∈[0,1]，alpha ∈[AlphaMin,AlphaMax]。</summary>
        public static Color TintAt(float t, int cardIndex)
        {
            float phase = PhaseOf(cardIndex);
            float w = Mathf.Repeat(t / CycleSeconds + phase, 1f);
            Color c;
            if (w < 1f / 3f) c = Color.Lerp(MatColorA, MatColorB, w * 3f);
            else if (w < 2f / 3f) c = Color.Lerp(MatColorB, MatColorG, (w - 1f / 3f) * 3f);
            else c = Color.Lerp(MatColorG, MatColorA, (w - 2f / 3f) * 3f);
            float pulse = 0.5f + 0.5f * Mathf.Sin((t / PulseSeconds + phase * 0.5f) * Mathf.PI * 2f);
            float a = Mathf.Lerp(AlphaMin, AlphaMax, pulse);
            return new Color(c.r, c.g, c.b, a);
        }

        void ApplyNow()
        {
            if (_quad == null) return;
            CurrentTint = TintAt(_t, _phaseIndex);
            _quad.SetTint(CurrentTint);
            _applied++;
        }
    }
}
