// MatchLogTypeface.cs — 对局历史行（`Match Log`）的**逐材质字效**（SHELL-D4-010 · 会话446）
//
// ============================ 原版真值（不是调参） ============================
// 原版 `BattleLogItem.Initialize` 给 `Result` 按结果切 `result.fontMaterial`；其余几颗 TMP 的
// `m_sharedMaterial` 在根 prefab `GameObject/Match Log.prefab` 里序列化死。逐字段读自
//   `d:/2/新解包资源/assets_full/bundle_fonts_assets_all/Material/Material_*.json`
//   （m_Name 命中；原版原始 YAML 同值，见 `d:/2/tools/assetripper_out/.../Material/`）：
//
//   材质                                      _FaceColor RGBA                     Dilate Outline Grad  ScaleRatioA  ScaleRatioB=C
//   Asar-Regular Green                         (0,1,0,1)                           .18    .15     6     .83333331    .62083334
//   Asar-Regular Red                           (2.9960785,.0627451,0,1) HDR        .18    .12     6     .83333331    .62083334
//   Asar-Regular Cream                         (1,.80784315,.51372552,1)           0      0       6     .83333331    .77083331
//   Asar-Regular Cream light outline           (1,.84723985,.74056602,1)           .15    .20     6     .83333331    .64583331
//   Pragati-Regular Light Cream                (.99215686,.86758709,.73333335,1)   .05    .05     21    .95238096    .84523809
//   Pragati-Regular Atlas Material             (1,1,1,1)                           0      0       21    .95238096    .89285713（工程默认材质）
// 六份的 `_OutlineColor` 都是黑 (0,0,0,1)、`_OutlineSoftness` 0、`_UnderlayColor` 黑 a=.5、`_Underlay*` 全 0、
// `_GlowColor` (0,1,0,.5)；原版 `m_ValidKeywords` 为空。`_ScaleRatioB/C = 默认值 − _FaceDilate × _ScaleRatioA`
// （逐份代入上表吻合），换膨胀量时**必须**一起换，否则 TMP 的 SDF 比例还停在默认材质的数值。
// 出处：`取证/会话440/D4_p2/原版P2静态取证.md` §C.3.1–C.3.2；本文件写的是同一批原始材质值。
//
// ============================ 复刻侧怎么落地 ============================
// 工程里**已有**原版档：
//   · `Resources/Fonts/Pragati-Regular Light Cream.mat`（原版 Pragati Light Cream，逐值与上表同）
//   · `WarpforgeVFX/Materials/{Pragati,Asar}-Regular Atlas Material.mat`（两份原版默认材质，被
//     `Resources/Fonts/{Pragati,Asar}-Regular SDF.asset` 当作 m_Material 引用）
// 其余四种（Asar Green / Red / Cream / Cream light outline）工程没有成品 .mat 文件，也**不在本任务白名单**
// 里新增 Resources 资产 ⇒ 运行时以「该 Label 当前的字体材质」为模板克隆一份私有实例，按上表写
// `_FaceColor / _FaceDilate / _OutlineWidth / _GradientScale / _ScaleRatioA/B/C` 等原版数值，再交给
// `Label.SetFontMaterial`（它自己再 `new Material`，不污染共享资产；renderQueue 由它重放）。
// 拉丁字形（Asar/Pragati 两面）的图集就是原版图集（同一 guid a998…/1f88…）⇒ 字体/字形/SDF 参数与原版材质同源。
//
// ⚠️ 诚实边界（查不到 / 做不到的，如实留账）：
//   1. **汉字回退**：Label 遇到汉字会把整颗翻到 Noto CJK 面（`Label.ActualFace`；Noto 图集与原版 Asar/Pragati
//      不同）。此时**不能**把 Asar/Pragati 材质套上去（图集不符会取错字形）。本类改为克隆 Noto 自己的材质、
//      写入原版材质的面色/膨胀/描边宽/描边色/发光/底影参数，并把材质名标 ` [CJK-fallback approx]`。
//      Noto 的 `_GradientScale`/`_ScaleRatio*`/SDF 位图是它自己的，**不冒充**原版拉丁材质的逐位光栅结果；
//      原版中文实际用哪份 fallback 材质（及是否继承面色）本轮没有查到运行期证据。中文档下 Result/Hero 名/
//      中文玩家名/联盟名走这一档近似，拉丁字符走精确参数档。
//   2. **字重**：原版 `m_FontStyle=400/Normal`（Result 也不加粗，粗厚来自材质膨胀）；本类不改 fontStyle，
//      只有 Player Name 的下划线由调用方 `Label.SetFontStyle(Underline)` 另加。
//   3. **HDR 红**：`_FaceColor=(2.9960785,.0627451,0,1)` 原样写进材质（Unity Material Color 不夹 1）。它是否在
//      本工程 LDR 后处理下呈现与 `orig/12` 逐像素相同的高亮，需要实拍复核；不再用顶点色近似代替。
//   4. **自检**只证明「材质名/参数/字体面/字形样式写进了 TMP」；像素级观感（描边粗细/光栅）须宿主实跑或实拍。
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>对局历史行的逐材质字效（见文件头原版材质表）。</summary>
    public static class MatchLogTypeface
    {
        /// <summary>汉字回退近似材质名的后缀（拉丁面精确参数档不带）。自检靠它区分两档。</summary>
        public const string CjkApproxSuffix = " [CJK-fallback approx]";

        public enum Style
        {
            /// <summary>不动材质（原版 `Pragati-Regular Atlas Material` 白：Mode / Score；字体自带默认材质即是它）。</summary>
            Default = 0,
            /// <summary>Result = Victory：`Asar-Regular Green`。</summary>
            ResultVictory,
            /// <summary>Result = Defeat：`Asar-Regular Red`。</summary>
            ResultDefeat,
            /// <summary>Result = Draw：`Asar-Regular Cream`。</summary>
            ResultDraw,
            /// <summary>Hero Name / skullCounter：`Pragati-Regular Light Cream`。</summary>
            PragatiLightCream,
            /// <summary>Player Name / Alliance Name：`Asar-Regular Cream light outline`。</summary>
            AsarCreamOutline,
        }

        /// <summary>原版材质的逐字段快照（不是调参；出处见文件头表）。</summary>
        struct Spec
        {
            public string Name;
            public Color Face;
            public float Dilate, Outline, Gradient, RatioA, RatioB;
            public bool Asar;
            public bool UseProjectAsset;     // Pragati Light Cream：工程已有原版成品材质
        }

        // 数值逐字来自 d:/2 原始材质 JSON（float 原值，不是四舍五入后的展示值）。
        static readonly Spec Green = new Spec
        {
            Name = "Asar-Regular Green", Asar = true,
            Face = new Color(0f, 1f, 0f, 1f),
            Dilate = 0.18000000715255737f, Outline = 0.15000000596046448f, Gradient = 6f,
            RatioA = 0.8333333134651184f, RatioB = 0.6208333373069763f,
        };
        static readonly Spec Red = new Spec
        {
            Name = "Asar-Regular Red", Asar = true,
            Face = new Color(2.9960784912109375f, 0.062745101749897f, 0f, 1f),
            Dilate = 0.18000000715255737f, Outline = 0.11999999731779099f, Gradient = 6f,
            RatioA = 0.8333333134651184f, RatioB = 0.6208333373069763f,
        };
        static readonly Spec Cream = new Spec
        {
            Name = "Asar-Regular Cream", Asar = true,
            Face = new Color(1f, 0.8078431487083435f, 0.5137255191802979f, 1f),
            Dilate = 0f, Outline = 0f, Gradient = 6f,
            RatioA = 0.8333333134651184f, RatioB = 0.7708333134651184f,
        };
        static readonly Spec CreamOutline = new Spec
        {
            Name = "Asar-Regular Cream light outline", Asar = true,
            Face = new Color(1f, 0.8472398519515991f, 0.7405660152435303f, 1f),
            Dilate = 0.15000000596046448f, Outline = 0.20000000298023224f, Gradient = 6f,
            RatioA = 0.8333333134651184f, RatioB = 0.6458333134651184f,
        };
        static readonly Spec PragatiCream = new Spec
        {
            Name = "Pragati-Regular Light Cream", Asar = false, UseProjectAsset = true,
            Face = new Color(0.9921568632125854f, 0.8675870895385742f, 0.7333333492279053f, 1f),
            Dilate = 0.05000000074505806f, Outline = 0.05000000074505806f, Gradient = 21f,
            RatioA = 0.9523809552192688f, RatioB = 0.8452380895614624f,
        };

        /// <summary>工程里已有的原版 Pragati Light Cream 成品材质（`Resources/Fonts/…`）。</summary>
        public const string PragatiCreamResource = "Fonts/Pragati-Regular Light Cream";

        public static Style StyleForResult(BattleLogData.Outcome outcome)
        {
            switch (outcome)
            {
                case BattleLogData.Outcome.Victory: return Style.ResultVictory;
                case BattleLogData.Outcome.Defeat: return Style.ResultDefeat;
                default: return Style.ResultDraw;
            }
        }

        static bool TrySpec(Style s, out Spec spec)
        {
            switch (s)
            {
                case Style.ResultVictory: spec = Green; return true;
                case Style.ResultDefeat: spec = Red; return true;
                case Style.ResultDraw: spec = Cream; return true;
                case Style.PragatiLightCream: spec = PragatiCream; return true;
                case Style.AsarCreamOutline: spec = CreamOutline; return true;
                default: spec = default(Spec); return false;
            }
        }

        /// <summary>原版那份材质的基名（不带实例/近似后缀）。自检用。</summary>
        public static string OriginalName(Style s)
        {
            Spec spec;
            return TrySpec(s, out spec) ? spec.Name : "";
        }

        /// <summary>
        /// 把 <paramref name="lb"/> 做成原版那一档字效。返回 true = 私有 TMP 材质已换好且顶点色已归白
        /// （面色由材质 `_FaceColor` 出，与原版顶点色全白同构）；false = 没换成，此时会退回
        /// <paramref name="fallbackInk"/> 顶点色（= 会话440 的面色近似，⛔ 不静默变白）。
        /// <para>`Style.Default` 不动材质（Mode/Score 的 Pragati 默认材质就是原版 Atlas Material）。</para>
        /// </summary>
        public static bool Apply(Label lb, Style style, Color fallbackInk)
        {
            if (style == Style.Default) return true;
            if (lb == null) return false;
            Spec spec;
            if (!TrySpec(style, out spec)) return false;

            // 点阵后端（无 TMP 字体资产）：没有材质层 ⇒ 退回顶点色。
            var tmp = lb.GetComponentInChildren<TMP_Text>(true);
            if (tmp == null) { lb.SetColor(fallbackInk); return false; }

            var actual = lb.ActualFace;
            bool onTargetFace = spec.Asar ? actual == TmpFont.Face.LatinUi : actual == TmpFont.Face.LatinCardBody;

            if (onTargetFace && spec.UseProjectAsset)
            {
                // 工程已有原版成品材质：直接用（Label 会克隆成私有实例；不写共享资产）。
                var orig = Resources.Load<Material>(PragatiCreamResource);
                if (orig != null)
                {
                    lb.SetFontMaterial(orig);
                    lb.SetColor(Color.white);
                    tmp.UpdateMeshPadding();
                    lb.ForceRelayout();
                    return true;
                }
            }

            var src = lb.FontMaterialNow;      // 当前字体面自带的那份（可能还是共享材质）
            if (src == null) { lb.SetColor(fallbackInk); return false; }

            var m = new Material(src);
            m.name = onTargetFace ? spec.Name : spec.Name + CjkApproxSuffix;
            // 面色：原版顶点色全白、由材质 _FaceColor 上色（Label 用 SetColor(white) 归零顶点色）。
            m.SetColor("_FaceColor", spec.Face);
            m.SetFloat("_FaceDilate", spec.Dilate);
            m.SetFloat("_OutlineWidth", spec.Outline);
            m.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 1f));
            m.SetFloat("_OutlineSoftness", 0f);
            m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.5f));
            m.SetFloat("_UnderlayDilate", 0f);
            m.SetFloat("_UnderlayOffsetX", 0f);
            m.SetFloat("_UnderlayOffsetY", 0f);
            m.SetFloat("_UnderlaySoftness", 0f);
            m.SetColor("_GlowColor", new Color(0f, 1f, 0f, 0.5f));
            if (spec.Outline > 0f) m.EnableKeyword("OUTLINE_ON"); else m.DisableKeyword("OUTLINE_ON");
            // 原版 m_ValidKeywords 为空 ⇒ 不替它开 UNDERLAY_ON / GLOW_ON（绿材质的 GlowColor 只是数据，没启用）。
            if (onTargetFace)
            {
                // 拉丁面 = 原版图集 + 原版 SDF 比例（ScaleRatioB/C 跟着 _FaceDilate 走，见文件头）。
                m.SetFloat("_GradientScale", spec.Gradient);
                m.SetFloat("_ScaleRatioA", spec.RatioA);
                m.SetFloat("_ScaleRatioB", spec.RatioB);
                m.SetFloat("_ScaleRatioC", spec.RatioB);
                m.SetFloat("_TextureWidth", 1024f);
                m.SetFloat("_TextureHeight", spec.Asar ? 1024f : 2048f);
            }
            // 汉字回退（Noto 图集）：保留 Noto 自己的 _GradientScale/_ScaleRatio*/图集尺寸，只叠面色与描边类参数。

            lb.SetFontMaterial(m);            // Label 内部再克隆一份并重放渲染队列
            lb.SetColor(Color.white);         // 顶点色白 × 材质面色（原版 m_fontColor=(1,1,1,1)）
            tmp.UpdateMeshPadding();          // 描边/膨胀会画出原 quad ⇒ 重算留白（同 TmpFont.ApplyOutline）
            lb.ForceRelayout();               // 让新材质参数与留白落到网格/文字框
            if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m);
            return true;
        }

        /// <summary>自检/诊断：材质名是不是「汉字回退近似档」。</summary>
        public static bool IsCjkApprox(string materialName)
        {
            return !string.IsNullOrEmpty(materialName)
                && materialName.EndsWith(CjkApproxSuffix, System.StringComparison.Ordinal);
        }
    }
}
