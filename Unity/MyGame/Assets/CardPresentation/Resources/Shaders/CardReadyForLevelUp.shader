// CardReadyForLevelUp.shader —— 原版 `Everguild/UI/Card Ready for level up`（可升级整卡流光）的逐式搬运。
//
// ============================ 判据从哪来（全是直读，⛔ 不是照截图猜）============================
//  原版 shader 名 : `Shader "Everguild/UI/Card Ready for level up"`（`ruri_out_1020_rootshaders/ExportedProject/Assets/
//                   119980b11454544b89807856ebde5f06.shader:1`；`_0.shader` 同内容）。
//  原版顶点真源码 : 同目录 `119980b11454544b89807856ebde5f06/Sub0_Pass0_Vertex_b1.hlsl`（catch-all；b2..b4 只差 UI 裁切关键字）。
//  原版片元真源码 : 同目录 `Sub0_Pass0_Fragment_b7.hlsl`（catch-all；b8..b10 只多 ALPHACLIP / CLIP_RECT 的 UI 裁切）。
//                   本工程这条链是 `ImageQuad` + `MeshRenderer`（没有 CanvasRenderer / RectMask2D），走的就是 catch-all 这一档。
//  原版材质       : `d:/2/tools/assetripper_out/ExportedProject/Assets/UI Card Ready For Level Up.mat`
//                   （`_MainTex` 空 = 运行期由 Image 的 sprite 赋；`m_ValidKeywords: []`；`m_CustomRenderQueue: -1` ⇒ 走 Tag 的 Transparent）。
//                   参数实测值全部收在 `CollectionWindow.cs` 的 `UpgradeReady*` 常量 + `CreateUpgradeReadyMaterial()`。
//  原版贴图       : `Card Ready For Level Up.png` 256×256 RGBA（四通道是**四张稀疏掩码**：R 4200 / G 1319 / B 2264 / A 474 个非零像素）。
//                   工程内同一张（逐像素相同）在 `Resources/Art/ui_menu/Card_Ready_For_Level_Up.png`，本 shader 的 `_MainTex` 就是它。
//
// ============================ 顶点（Vertex_b1.hlsl:72-118 逐式）============================
//   · `gl_Position` = 标准 object → world → VP（b1:74-90）⇒ `UnityObjectToClipPos(v.vertex)`。
//   · `COLOR_1 = COLOR * _Color`（b1:91-98 四道 mul；`_Color` 是原版材质的 HDR Tint 3.953349）⇒ `o.color = v.color * _Color`。
//   · `TEXCOORD_1 = mad(TEXCOORD, _MainTex_ST.xy, _MainTex_ST.zw)`（b1:99-102）⇒ `o.uv = TRANSFORM_TEX(v.uv, _MainTex)`。
//       它有两个消费者：① 片元拿 `.y` 做纵向 fade（**原始 uv**，不随层滚动）；② 各层滚动采样的基数。
//   · `TEXCOORD_1_1.xy/.zw` = R / G 层的采样 uv；`TEXCOORD_2.xy/.zw` = B / A 层的采样 uv（b1:103-118）：
//         `u = uv.x * Speed.z + frac(Speed.x * _Time.x)`（`_Time.x = t/20`）
//         `v = uv.y * Speed.w + frac(Speed.y * _Time.y)`（`_Time.y = t`）
//       原版就是「横向速度吃 `_Time.x`、纵向速度吃 `_Time.y`」—— 四个 Speed 的 x 全是 0（材质实测），所以横向没有滚动、只有缩放；
//       纵向 y = 0/-0.2/-0.4/-1/-0.5 各自以不同速度向上滚。⛔ 别把两路时间都写成 `_Time.y`。
//   · `TEXCOORD_3 = POSITION` 与 `TEXCOORD_4 = UI 裁切插值器`（b1:119-134）：片元 `frag_main` **一条都没读** ⇒ 不搬。
//
// ============================ 片元（Fragment_b7.hlsl:41-148 逐式；`_NNN` = 原版 SSA 变量名）============================
//  ① 四次独立采样（**不是**一次采样的四个分量；四个 uv 各不同）：
//        G 层 ← `_MainTex.sample(TEXCOORD_1.zw).y`（b7:43-44；绿色通道在 `.y`）
//        R 层 ← `_MainTex.sample(TEXCOORD_1.xy).x`（b7:82-83）
//        B 层 ← `_MainTex.sample(TEXCOORD_2.xy).z`（b7:93-94）
//        A 层 ← `_MainTex.sample(TEXCOORD_2.zw).w`（b7:120-121）
//  ② 每层先乘自己的 HDR 通道色 `_ColorX`，再乘 `_ColorX.a`（b7:45-53 / :84-92 / :95-103 / :122-130）：
//        `lay = (texCh * _ColorX) * _ColorX.a`
//      逐分量写开 = rgb：`texCh * _ColorX.rgb * _ColorX.a`（`_78.._80`）· a：`texCh * _ColorX.a²`（`_77` = `_59 * _ColorG.w` 即 w²，`_81` = `_49 * _77`）。
//      ⚠️ 原版 alpha 分量确实是 **w 的平方**（`asfloat(asuint(x))` 只是按位重解释 = 恒等）；⛔ 别「顺手化简」成一个 w。
//  ③ 纵向 fade（b7:54-81 / :104-119）：原版是手写的 Hermite `s(t) = t²·(3 − 2t)`，t = `clamp((y − lo)/(hi − lo), 0, 1)`：
//        `_144 = s(t_bottom)`，`t_bottom = clamp((uv.y − _BottomFade.x)/(_BottomFade.y − _BottomFade.x))` —— **底边渐显**，四层都乘。
//        `_145 = _144 * (1 − s(t_R))`，`t_R = clamp((uv.y − RedGreen.x)/(RedGreen.y − RedGreen.x))` —— R 层（xy）
//        `_146 = _144 * (1 − s(t_G))`，`t_G = clamp((uv.y − RedGreen.z)/(RedGreen.w − RedGreen.z))` —— G 层（zw）
//        `_267 = _144 * (1 − s(t_B))`，`t_B = clamp((uv.y − BlueAlpha.x)/(BlueAlpha.y − BlueAlpha.x))` —— B 层（xy）
//        `_268 = _144 * (1 − s(t_A))`，`t_A = clamp((uv.y − BlueAlpha.z)/(BlueAlpha.w − BlueAlpha.z))` —— A 层（zw）
//      ⇒ 每层是「底部从 0 渐显到 1，再往上从 1 渐隐到 0」的一条带（smoothstep 形状）。`uv.y = 0` 是卡的**底边**（ImageQuad 网格 BL/BR 的 v=0）。
//  ④ 相加（b7:131-134，`mad` 只是融合乘加，展开就是四项和）：
//        `sum = layR*_145 + layG*_146 + layB*_267 + layA*_268 + _TextureSampleAdd`
//      （`_325.._328`；`.rgb` 与 `.a` 用的是**同一组 fade** —— `_147.._150` = G 层 rgb*`_146`，`.a` 侧 `_150` = `_81 * _146`）。
//  ⑤ 末跳（b7:135-147）：
//        `aQ = round(COLOR.w * 255) / 255`（`_331/_334`，顶点 alpha 量化到 8 bit）
//        `outA = sum.a * aQ`（`_345`）
//        `out.rgb = sum.rgb * COLOR.rgb * outA`（`_342.._348`：`_345 * _342` 等）
//      ⇒ **预乘后纯加法**：rgb 出射还再乘一次合计 alpha；Blend `One One, One One` 把 rgb 与 a 两路都加到目标上。
//      ⚠️ `round()` 在 Cg target 3.0 下不保证可用 ⇒ 用 `floor(x + 0.5)`；原版 `COLOR.w ≥ 0`（顶点 alpha × `_Color.a` 均非负），两者逐位同值。
//
// ============================ 工程口径（与 D4 的接法，不是原版公式的一部分）============================
//  · 渲染件是 `ImageQuad`（`MeshRenderer` + 单 quad Mesh）：只有 `POSITION / COLOR / TEXCOORD0(uv)` 三路顶点输入。
//    原版这颗 shader **不读 uv1**（片元只读 TEXCOORD_1 / TEXCOORD_2 = 顶点算出的滚动 uv），所以 `ImageQuad` 不需要补任何通道。
//    顶点色 `Mesh.colors` 出厂四角全白 ⇒ `COLOR_1 = white * _Color` = 原版材质 `_Color`（3.953349,3.953349,3.953349,1）。
//  · 全部 HDR 颜色/向量都是**材质属性**（Material.SetColor / SetVector），默认值照原版 Properties 块；实际数值由运行时材质写入。
//  · `_TextureSampleAdd` 在原版 `Properties` 里没有（uGUI 内部写；普通 RGBA sprite 恒 0）。我们这条链没有 uGUI 那一跳 ⇒
//    像 `WildcardShine.shader` 一样声明成隐藏属性、默认 0、运行时写 0（🔶 工程侧必要声明，数值 = 原版默认）。
//  · 原版还有 Stencil / ColorMask / ZTest[unity_GUIZTestMode] 等 uGUI 画布状态：原版材质全是默认值（stencil 8/0、ColorMask 15 = RGBA 全写、
//    ZWrite Off、Cull Off、QUEUE Transparent）。ImageQuad 自带队列（调用方设 3034）与 ZWrite Off/Cull Off 的常规透明态 ⇒ 这里只保留
//    与画面有关的那几条。原版材质实测四个 Speed 的 x 分量全是 0 ⇒ 横向 `frac(0 * _Time.x)` 恒 0，没有横向漂移，只有缩放。
Shader "CardPresentation/CardReadyForLevelUp"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HDR] _ColorR ("Color Red channel", Color) = (1, 0, 0, 1)
        _SpeedScaleLayerR ("Red Speed (XY) Scale (ZW)", Vector) = (1, 1, 1, 1)
        [HDR] _ColorG ("Color Green channel", Color) = (0, 1, 0, 1)
        _SpeedScaleLayerG ("Green Speed (X,Y) Scale (ZW)", Vector) = (1, 1, 1, 1)
        [HDR] _ColorB ("Color Blue channel", Color) = (0, 0, 1, 1)
        _SpeedScaleLayerB ("Blue Speed (X,Y) Scale (ZW)", Vector) = (1, 1, 1, 1)
        [HDR] _ColorA ("Color Alpha channel", Color) = (0, 1, 1, 1)
        _SpeedScaleLayerA ("Alpha Speed (X,Y) Scale (ZW)", Vector) = (1, 1, 1, 1)
        _VerticalFadeRedGreen ("Vertical fade R (XY) G(ZW)", Vector) = (0, 1, 0, 1)
        _VerticalFadeBlueAlpha ("Vertical fade B (XY) Alpha (ZW)", Vector) = (0, 1, 0, 0)
        _BottomFade ("Bottom Fade (XY)", Vector) = (0, 1, 0, 0)
        // 🔶 工程侧声明（原版由 uGUI 喂，不在原版 Properties 里）；原版普通 RGBA sprite 恒 0 ⇒ 默认 0。
        [HideInInspector] _TextureSampleAdd ("TextureSampleAdd", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags
        {
            "CanUseSpriteAtlas"="true"
            "IGNOREPROJECTOR"="true"
            "PreviewType"="Plane"
            "QUEUE"="Transparent"
            "RenderType"="Transparent"
        }
        Pass
        {
            Name "Default"
            // 原版 `.shader:34`：`Blend One One, One One` —— RGB 与 A 两路都是纯加法（预乘后叠加，见文件头片元 ⑤）。
            Blend One One, One One
            ZWrite Off
            Cull Off
            Lighting Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;          // Unity 自动填（材质默认 (1,1,0,0) ⇒ TRANSFORM_TEX 为恒等）

            // 原版顶点 cbuffer `type_Globals` c2 / 片元 c11..c14：HDR 颜色（float4，不压缩精度）。
            float4 _Color;
            float4 _ColorR;
            float4 _ColorG;
            float4 _ColorB;
            float4 _ColorA;

            // 原版顶点 cbuffer c7..c10：xy = 速度（x 吃 _Time.x、y 吃 _Time.y），zw = 缩放。
            float4 _SpeedScaleLayerR;
            float4 _SpeedScaleLayerG;
            float4 _SpeedScaleLayerB;
            float4 _SpeedScaleLayerA;

            // 原版片元 cbuffer c15 / c16 / c17。
            float4 _VerticalFadeRedGreen;
            float4 _VerticalFadeBlueAlpha;
            float4 _BottomFade;

            // 原版片元 `type_Globals` c3（uGUI 写；这里由材质属性给 0）。
            float4 _TextureSampleAdd;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos    : SV_POSITION;
                float4 color  : COLOR;       // 原版 `COLOR_1` = 顶点色 × _Color（b1:91-98）
                float2 uv     : TEXCOORD0;   // 原版 `TEXCOORD_1`（b1:99-102）—— 片元拿它做纵向 fade
                float4 uvRG   : TEXCOORD1;   // 原版 `TEXCOORD_1_1`（b1:103-110）：xy = R 层 uv，zw = G 层 uv
                float4 uvBA   : TEXCOORD2;   // 原版 `TEXCOORD_2`（b1:111-118）：xy = B 层 uv，zw = A 层 uv
            };

            v2f vert(appdata v)
            {
                v2f o;
                // b1:74-90：POSITION → unity_ObjectToWorld → unity_MatrixVP。
                o.pos = UnityObjectToClipPos(v.vertex);

                // b1:91-98：COLOR_1 = COLOR * _Color。
                o.color = v.color * _Color;

                // b1:99-102：uv = mad(TEXCOORD, _MainTex_ST.xy, _MainTex_ST.zw)。
                float2 uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv = uv;

                // b1:103-106（R，`_229/_230` = Speed.x*_Time.x、Speed.y*_Time.y）。
                o.uvRG.x = uv.x * _SpeedScaleLayerR.z + frac(_SpeedScaleLayerR.x * _Time.x);
                o.uvRG.y = uv.y * _SpeedScaleLayerR.w + frac(_SpeedScaleLayerR.y * _Time.y);
                // b1:107-110（G，`_249/_250`）。
                o.uvRG.z = uv.x * _SpeedScaleLayerG.z + frac(_SpeedScaleLayerG.x * _Time.x);
                o.uvRG.w = uv.y * _SpeedScaleLayerG.w + frac(_SpeedScaleLayerG.y * _Time.y);
                // b1:111-114（B，`_269/_270`）。
                o.uvBA.x = uv.x * _SpeedScaleLayerB.z + frac(_SpeedScaleLayerB.x * _Time.x);
                o.uvBA.y = uv.y * _SpeedScaleLayerB.w + frac(_SpeedScaleLayerB.y * _Time.y);
                // b1:115-118（A，`_289/_290`）。
                o.uvBA.z = uv.x * _SpeedScaleLayerA.z + frac(_SpeedScaleLayerA.x * _Time.x);
                o.uvBA.w = uv.y * _SpeedScaleLayerA.w + frac(_SpeedScaleLayerA.y * _Time.y);
                return o;
            }

            // 原版手写的 Hermite 段 `t²·(3 − 2t)`，`t = clamp((y − lo)/(hi − lo), 0, 1)`。
            // 对应 b7 的 `_102.._122` / `_137.._143` / `_249.._262`（那里把 `1/(hi−lo)` 先取倒数再乘）。
            float WfReadyBand(float y, float lo, float hi)
            {
                float t = clamp((y - lo) / (hi - lo), 0.0, 1.0);
                return t * t * (3.0 - 2.0 * t);
            }

            float4 frag(v2f i) : SV_Target
            {
                // ---------------- ① 四层各自采样（b7:43 / :82 / :93 / :120）
                float4 sG = tex2D(_MainTex, i.uvRG.zw);   // `_46`：G 层看绿色通道 `.y`
                float4 sR = tex2D(_MainTex, i.uvRG.xy);   // `_156`：R 层看红色通道 `.x`
                float4 sB = tex2D(_MainTex, i.uvBA.xy);   // `_197`：B 层看蓝色通道 `.z`
                float4 sA = tex2D(_MainTex, i.uvBA.zw);   // `_278`：A 层看 alpha 通道 `.w`

                // ---------------- ② 层色 = (通道采样 * _ColorX) * _ColorX.a
                // b7:45-53（G：`_74.._81`）· :84-92（R：`_180.._187`）· :95-103（B：`_221.._228`）· :122-130（A：`_302.._309`）。
                float4 layG = (sG.y * _ColorG) * _ColorG.a;
                float4 layR = (sR.x * _ColorR) * _ColorR.a;
                float4 layB = (sB.z * _ColorB) * _ColorB.a;
                float4 layA = (sA.w * _ColorA) * _ColorA.a;

                // ---------------- ③ 纵向 fade：底边统一渐显 `_144`，每层再乘自己的「自下而上 1→0」
                // 片元里的 `TEXCOORD.y`（b7:60 等）= 顶点透传的变换后 uv.y（未滚动）。
                float y = i.uv.y;
                float bottom = WfReadyBand(y, _BottomFade.x, _BottomFade.y);                                                   // `_144`
                float fadeR = bottom * (1.0 - WfReadyBand(y, _VerticalFadeRedGreen.x, _VerticalFadeRedGreen.y));               // `_145`
                float fadeG = bottom * (1.0 - WfReadyBand(y, _VerticalFadeRedGreen.z, _VerticalFadeRedGreen.w));               // `_146`
                float fadeB = bottom * (1.0 - WfReadyBand(y, _VerticalFadeBlueAlpha.x, _VerticalFadeBlueAlpha.y));             // `_267`
                float fadeA = bottom * (1.0 - WfReadyBand(y, _VerticalFadeBlueAlpha.z, _VerticalFadeBlueAlpha.w));             // `_268`

                // ---------------- ④ 四层相加 + _TextureSampleAdd（b7:131-134 = `_325.._328`）
                // 原版融合乘加链的顺序：A*fadeA + B*fadeB + (R*fadeR + G*fadeG) + add。
                float4 sum = layA * fadeA + layB * fadeB + layR * fadeR + layG * fadeG + _TextureSampleAdd;

                // ---------------- ⑤ 顶点 alpha 量化 → 预乘 → 出射（b7:135-147）
                // `_331 = COLOR.w * 255`，`_334 = round(_331) / 255`；非负 ⇒ floor(x+0.5) 等价。
                float aQ = floor(i.color.w * 255.0 + 0.5) * 0.0039215688593685626983642578125;
                float outA = sum.a * aQ;                                       // `_345`
                float3 outRGB = sum.rgb * i.color.rgb * outA;                  // `_342.._348`
                return float4(outRGB, outA);
            }
            ENDCG
        }
    }
    Fallback Off
}
