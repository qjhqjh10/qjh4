// ArtOverflow.shader — 大图档「原版 CardImage 单层」的等价物（**框下 `_art` 专用**；会话475 现状）。
//
// 会话475 现行分工（大图档 ∧ 单位卡；`Core/CardView.cs` 的 `ArtFullBoardMesh` / `BigArtScreenScale` 上方订正）：
//   · 几何：`_art`（框下）与 `_artFront`（框上）共用**未裁整板**（ArtBoard × BigArtScreenScale、中心 Front 局部 −0.044、全幅 UV 0..1）—— 原版放大后不裁几何。
//   · 材质：框下 `_art` 挂本 shader（`_ClampOn=1` + BIG `_ClampUv`）⇒ 矩形内 α 顶到 1、整幅不透明；
//           框上 `_artFront` 挂 `CardPresentation/CardSprite`（直通贴图真 α，预乘混合）⇒ 只有贴图 α>0 的剑/光环/肩甲/披风剪影压在卡框上
//           （等价原版 CardFrame 上的 SoftMaskScript：MaskArea=CardImage、AlphaMask=sprite.texture、FlipAlphaMask=1 把框在剪影处挖空）。
//   · 原版只有一层 CardImage（先画，在框下），框自己被立绘 alpha 挖空；D4 用「框下 ArtOverflow 填内 + 框上真α剪影」复现同一可见结果。
//   ⚠️ 框下 `_art` 在矩形外也按本算式保留贴图 α（与原版单层一致）；因 `_artFront` 同时画剪影，`_artFront` 真α 叠加处半透明边缘略比单层厚（亚像素级残差，见 notes）。
//
// 判据（一手，原版反编译/反汇编，全文见 CardView.ClampRangeSmall 的 doc 与 资料/普查产出_1024d/X1_三处判据补查.md）：
//   原版 `CardImage`（Image + 材质 `Card Image Overflow`，shader `Everguild/Card ImageUI`）只有**一层** RGBA：
//     · RGB = 整幅插画（含 alpha=0 的底图区域）；
//     · `_Clamp_Range = (x, y, z, w)` 的片元是 `mad_sat r1.w, r0.x, r0.y, r1.w`
//       ⇒ **alpha = saturate(贴图 alpha + 矩形内 ? 1 : 0)**：矩形内把 α 顶到 1（整幅不透明），
//       矩形外**保留贴图自己的抠图 alpha**（剑尖/肩甲等外溢剪影）。它**从不裁画面**。
//   大图档（`CardImageController.ChangeState(Big)`）把 `_Clamp_Range` 换成 BIG、立绘放大 ×bigSizeMultiplier。
//
// 我们原来的近似是「底层 `_art`（ArtOpaque，1.0 倍）+ 前景 `_artFront`（真 alpha 抠图，×1.27，网格被几何裁到 BIG 矩形）」：
//   ⇒ 抠图被矩形硬边切断；且前景只画抠图、窗内底图仍是 1.0 倍的 `_art` ⇒ 同一个人物一大一小两层（重影/错位）。
// 本 shader 把 `_Clamp_Range` 的**原版语义**放回一个可着色、可灰化、可整卡淡出的片元里：
//   `_ClampOn = 1` 时按 `_ClampUv = (u0, u1, v0, v1)`（贴图局部 uv、v 自下往上）把矩形内 α 顶到 1；
//   RGB 永远取整幅贴图（不乘贴图 alpha 之后的残影），最终输出做预乘（与 CardSprite / Sprites/Default 等价）。
//
// 属性契约与 `CardPresentation/CardSprite` 保持同名 `_Color` / `_GreyScale`：
//   · `CardView.ApplyTint` 写 `_Color`（整卡着色 / 淡出 / 2D 档 alpha）；
//   · `CardView.SetGrey` 经 MaterialPropertyBlock 写 `_GreyScale`（去饱和，只动 RGB）。
// `_AAScale` 超采样只服务卡框/卡背（原版 `Custom/SuperSampled Texture`），立绘没有 ⇒ 本 shader 不带。
Shader "CardPresentation/ArtOverflow"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _GreyScale ("Greyscale", Range(0,1)) = 0
        _ClampOn ("Clamp Range Ramp On", Range(0,1)) = 0
        _ClampUv ("Clamp Range UV (u0,u1,v0,v1)", Vector) = (0,1,0,1)
        // 🆕 会话478（SHELL-COLL-003 最后优化）：D4 用「框下 _art + 框上 _artFront」两层等价原版单层时，
        // 矩形外剪影已由框上 _artFront 按贴图真 α 画一次；框下那层若仍保留矩形外贴图 α，半透明抗锯齿边会叠两次略厚。
        // _OutsideKeep=1（默认）保留旧行为；大图框下 _art 由 CardView.SetArtUnderOverflow(true,…) 设 0 ⇒ 框下只画矩形内（α顶到1），
        // 矩形外剪影只由框上那一次贡献 = 原版单层 saturate(tex.a + inside) 的可见结果。矩形内公式不变。
        _OutsideKeep ("Outside Keep Tex Alpha (0=cull outside, front layer draws silhouette)", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f     { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            fixed4 _Color;
            float _GreyScale;
            float _ClampOn;
            float4 _ClampUv;
            float _OutsideKeep;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // ⚠️ 采贴图得到的是**直通 alpha**（RGB 不预乘）；下面的预乘只用「提升后的最终 alpha」做一次。
                fixed4 t = tex2D(_MainTex, i.uv);
                fixed lum = dot(t.rgb, fixed3(0.299, 0.587, 0.114));
                fixed3 rgb = lerp(t.rgb, lum.xxx, saturate(_GreyScale));
                // 原版 `Everguild/Card ImageUI`：`(z < u <= x && w < v <= y)`（BIG=(0.75,0.89,0.25,0.1)）
                // ⇒ u ∈ (u0, u1]、v ∈ (v0, v1]；_ClampUv = (u0, u1, v0, v1)。
                float inside = (i.uv.x > _ClampUv.x && i.uv.x <= _ClampUv.y
                             && i.uv.y > _ClampUv.z && i.uv.y <= _ClampUv.w) ? 1.0 : 0.0;
                // mad_sat：矩形内把 α 顶到 1；矩形外默认保留贴图 alpha（_OutsideKeep=1）。
                // 🆕 会话478：大图框下 _art 设 _OutsideKeep=0 ⇒ 矩形外 α=0（剪影交给框上 _artFront 单次绘制，避免抗锯齿边叠两遍）。
                fixed outsideA = t.a * saturate(_OutsideKeep);
                fixed insideA = t.a;
                fixed baseA = lerp(outsideA, insideA, inside);
                fixed a = saturate(baseA + inside * saturate(_ClampOn));
                a *= i.color.a;
                rgb *= i.color.rgb;
                // 预乘（Blend One OneMinusSrcAlpha）—— 与 `CardSprite` 的 `c.rgb *= c.a` 同口径。
                return fixed4(rgb * a, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
